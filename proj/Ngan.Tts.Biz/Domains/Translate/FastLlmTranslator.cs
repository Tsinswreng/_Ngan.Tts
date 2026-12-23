namespace Ngan.Tts.Biz.Domains.Translate;

using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Ngan.Tts.Biz.Domains.Tts;
using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.Log;
using Tsinswreng.CsTempus;

[Doc($$"""
「快」的 LLM 翻譯器：一次請求、非流式、按提示詞規定的 jsonr 回覆。

*為何不流式*：這個工具在一次成句時要把整句翻完才拿去合成語音，
流式只能讓「文字先出現」看起來快一點，對音頻沒有幫助，反而要處理增量拼接與半截 JSON。

*為何每次請求各自計時*：{{nameof(OptTranslator.TimeoutSec)}} 是逐請求的；
共用 `HttpClient.Timeout` 會讓某一句超時變成全域故障。

*為何快取在這一層*：同一句話常被重打，快取鍵是「語言 ＋ 提示詞雜湊 ＋ 原文」。
把提示詞算進鍵是刻意的——改了提示詞（含逐詞規則段、釋義語言）就該是一次新的翻譯，
而不是命中舊譯文。快取帶元數據並落盤（見 {{nameof(TranslationCache)}}）。

*快取的定性（2026-11-16 審查 BUG-3 的修復）*：只有*模型給出的確定結論*才進快取——
譯文成功，或模型明確回了 null（翻不了）。*我這端的解析失敗*（回應不是合法 jsonr）
與*目標語言不符*都不進快取：那是模型一次手滑，若也定性成「翻不了」，
同一句＋同一語言在 LRU 淘汰前永遠被跳過、不再重試——一次失誤變成永久跳過。
這兩類只回 null（本次跳過），下一次同句仍會真的再問一次。
""")]
public class FastLlmTranslator(
	OptTranslator Opt,
	HttpClient Http,
	TranslationCache Cache,
	TimeProvider Clock,
	ILogger<FastLlmTranslator> Log
):ITranslator{

	[Doc($$"""
	翻譯一句。
	#Prm[{{nameof(Req)}}][翻譯請求；{{nameof(ReqTranslate.GlossLanguage)}} 非空時附帶逐詞詞表。]
	#Rtn[譯文；模型表明翻不了、或回的目標語言不對時 {{nameof(RespTranslate.TranslatedText)}} 為 null。]
	#Throw[{{nameof(TypedErr)}}][密鑰缺失、HTTP 非成功、回應無內容時。]
	""")]
	public async Task<RespTranslate> Translate(ReqTranslate Req, CT Ct){
		var Source = Req.SourceText;
		var Lang = LangTag.Ensure(Req.TargetLanguage);
		// 逐詞釋義語言非空＝這次要詞表：把詞表規則段追加到基本提示詞後面。
		// 追加發生在雜湊與快取鍵之前——換釋義語言就是換提示詞，快取鍵必須跟着變。
		var WantWords = !str.IsNullOrWhiteSpace(Req.GlossLanguage);
		var Prompt = str.IsNullOrWhiteSpace(Req.SystemPrompt)
			? Opt.DefaultSystemPrompt
			: Req.SystemPrompt.Trim();
		if(WantWords){
			Prompt += LlmPrompts.MkWordRules(LangTag.Ensure(Req.GlossLanguage));
		}

		if(Source.Length == 0){
			return new RespTranslate{ SourceText = "", TargetLanguage = Lang, TranslatedText = "" };
		}
		if(str.IsNullOrWhiteSpace(Opt.ApiKey)){
			throw KeysErr.Cfg.ApiKeyEmpty.ToErr();
		}

		var PromptHash = TtsCacheFile.HashHex(Prompt);
		var CacheKey = TranslationCache.MkKey(Lang, PromptHash, Source);
		if(Cache.TryGet(CacheKey, out var Cached)){
			if(!str.IsNullOrWhiteSpace(Cached?.TranslatedText)){
				Log.LogTranslationCacheText(Lang, Cached.TranslatedText);
			}
			return new RespTranslate{
				SourceText = Source,
				TargetLanguage = Lang,
				TranslatedText = Cached?.TranslatedText,
				Words = WantWords ? Cached?.Words : null,
			};
		}

		var Content = await RequestContentAsync(Source, Prompt, Ct);
		var Answer = LlmAnswerReader.ParseAnswer(Content);
		var (Result, Definitive) = InterpretAnswer(Lang, Source, Answer, Content, WantWords);

		// 只有模型的確定結論才進快取；解析失敗／語言不符是「這一次的意外」，不進
		//（見本類說明——進了就是「一次手滑＝永久跳過」，2026-11-16 審查 BUG-3）。
		if(Definitive){
			var Now = new UnixMs(Clock.GetUtcNow().UtcTicks / TimeSpan.TicksPerMillisecond);
			Cache.Set(new TranslationCache.Entry{
				Key = CacheKey,
				Lang = Lang,
				PromptHash = PromptHash,
				SourceText = Source,
				TranslatedText = Result?.TranslatedText,
				Words = Result?.Words,
				Added = Now,
				LastUsed = Now,
				Hits = 0,
			});
		}
		return Result ?? new RespTranslate{ SourceText = Source, TargetLanguage = Lang, TranslatedText = null };
	}

	[Doc($$"""
	把模型的回覆判成「譯文＋詞表」或「翻不了」，並留下該留的日誌。
	#Prm[{{nameof(Lang)}}][要求的目標語言。]
	#Prm[{{nameof(Source)}}][原文，僅用於日誌。]
	#Prm[{{nameof(Answer)}}][解析結果；null 表示格式沒對上。]
	#Prm[{{nameof(Content)}}][原始正文，僅在失敗時截斷記日誌。]
	#Prm[{{nameof(WantWords)}}][本次是否要求了詞表。]
	#Rtn[回應 DTO（譯文可能為 null），與「這是不是模型的確定結論」——確定結論才可進快取。]
	""")]
	(RespTranslate? Result, bool Definitive) InterpretAnswer(
		str Lang, str Source, ResLlm? Answer, str Content, bool WantWords
	){
		if(Answer is null){
			Log.LogWarning(
				"translator response is not valid jsonr. lang={Lang}; source={Source}; response={Response}",
				Lang, Source, Summarize(Content));
			// 解析失敗是我這端與模型之間的一次性意外：可重試，不進快取。
			return (null, false);
		}
		if(!LangTag.Same(Lang, Answer.TargetLang)){
			Log.LogWarning(
				"translator target lang mismatch. expected={Expected}; actual={Actual}; source={Source}",
				Lang, Answer.TargetLang ?? "", Source);
			// 模型答錯了語言：同樣是意外而非結論，可重試。
			return (null, false);
		}

		var Translated = Answer.Translation?.Trim();
		if(str.IsNullOrWhiteSpace(Translated) || IsNullLiteral(Translated)){
			Log.LogWarning("translation is null; skip speaking. source={Source}; lang={Lang}", Source, Lang);
			// 模型明確回了 null：這是它的結論，可以快取（下次同句不再重問）。
			return (new RespTranslate{ SourceText = Source, TargetLanguage = Lang, TranslatedText = null }, true);
		}
		Log.LogTranslationText(Lang, Translated);
		return (
			new RespTranslate{
				SourceText = Source,
				TargetLanguage = Lang,
				TranslatedText = Translated,
				// 詞表洗過才外流：缺 Word 或 Gloss 的條目對朗讀沒用，留在這裏統一處理。
				Words = WantWords ? SanitizeWords(Answer.Words) : null,
			},
			true
		);
	}

	[Doc($$"""
	洗詞表：去空白、丟掉缺 Word 或 Gloss 的條目；洗完為空就回 null（＝沒有詞表，只唸整句）。
	""")]
	static IList<DtoWordGloss>? SanitizeWords(IList<DtoWordGloss>? Words){
		if(Words is null){
			return null;
		}
		List<DtoWordGloss>? Result = null;
		foreach(var W in Words){
			if(W is null){
				continue;
			}
			var Word = (W.Word ?? "").Trim();
			var Gloss = (W.Gloss ?? "").Trim();
			if(Word.Length == 0 || Gloss.Length == 0){
				continue;
			}
			(Result ??= []).Add(new DtoWordGloss{ Word = Word, Gloss = Gloss });
		}
		return Result;
	}

	[Doc($$"""
	發一次 chat completions 請求，取回助手正文。
	#Prm[{{nameof(Source)}}][原文。]
	#Prm[{{nameof(Prompt)}}][系統提示詞。]
	#Rtn[助手正文。]
	#Throw[{{nameof(TypedErr)}}][HTTP 非成功或回應無內容時。]
	""")]
	async Task<str> RequestContentAsync(str Source, str Prompt, CT Ct){
		using var Cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
		Cts.CancelAfter(TimeSpan.FromSeconds(Math.Max(3, Opt.TimeoutSec)));

		using var Msg = new HttpRequestMessage(HttpMethod.Post, Opt.BaseUrl){
			Content = new StringContent(MkRequestBody(Source, Prompt), Encoding.UTF8, "application/json"),
		};
		Msg.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Opt.ApiKey);

		using var Resp = await Http.SendAsync(Msg, HttpCompletionOption.ResponseHeadersRead, Cts.Token);
		var Body = await Resp.Content.ReadAsStringAsync(Cts.Token);
		if(!Resp.IsSuccessStatusCode){
			Log.LogError(
				"translator http failed. status={Status}; reason={Reason}; body={Body}",
				(int)Resp.StatusCode, Resp.ReasonPhrase, Summarize(Body));
			throw KeysErr.Translate.HttpFailed__.ToErr((i32)Resp.StatusCode);
		}

		var Content = LlmAnswerReader.ReadContent(Body);
		if(str.IsNullOrWhiteSpace(Content)){
			Log.LogError("translator response has no content. body={Body}", Summarize(Body));
			throw KeysErr.Translate.ResponseEmpty.ToErr();
		}
		return Content;
	}

	[Doc($$"""
	組請求體。
	*為何用 {{nameof(Utf8JsonWriter)}} 而不是匿名物件 ＋ 序列化*：只需要三個欄位，
	寫出來就是 AOT 安全的，不必為它登記一個 DTO 進源生成上下文。
	提示詞與原文會被正確轉義——這裡是必須轉義的地方。
	""")]
	str MkRequestBody(str Source, str Prompt){
		using var Buffer = new MemoryStream();
		using(var Writer = new Utf8JsonWriter(Buffer, new JsonWriterOptions{
			Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
		})){
			Writer.WriteStartObject();
			Writer.WriteString("model", Opt.Model);
			Writer.WriteStartArray("messages");
			WriteMessage(Writer, "system", Prompt);
			WriteMessage(Writer, "user", Source);
			Writer.WriteEndArray();
			Writer.WriteEndObject();
		}
		return Encoding.UTF8.GetString(Buffer.ToArray());
	}

	[Doc("寫一條 chat 訊息。")]
	static void WriteMessage(Utf8JsonWriter Writer, str Role, str Content){
		Writer.WriteStartObject();
		Writer.WriteString("role", Role);
		Writer.WriteString("content", Content);
		Writer.WriteEndObject();
	}

	[Doc("模型有時會把 null 寫成字串（`\"null\"` 或 `~`）；這兩種都當「翻不了」。")]
	static bool IsNullLiteral(str Text){
		return str.Equals(Text, "null", StringComparison.OrdinalIgnoreCase) || Text == "~";
	}

	[Doc("日誌用：太長的回應截斷，避免一次日誌把檔案撐爆。")]
	static str Summarize(str Text){
		const i32 Max = 800;
		return Text.Length <= Max ? Text : Text[..Max] + "...";
	}
}
