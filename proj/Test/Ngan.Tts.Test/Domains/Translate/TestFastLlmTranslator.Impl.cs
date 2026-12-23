using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Tsinswreng.CsTreeTest;
using Ngan.Tts.Core.Domains.Translate;
using Ngan.Tts.Biz.Domains.Translate;

namespace Ngan.Tts.Test.Domains.Translate;

public partial class TestFastLlmTranslator{

	[Doc($$"""
	假 HTTP handler：每次都回同一份預設的正文，並計數被請求了幾次。
	""")]
	sealed class FakeHandler(str AssistantContent) : HttpMessageHandler{

		[Doc("被請求次數——快取定性的核心觀察量。")]
		public i32 Hits{get;private set;}

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage Req, CT Ct){
			Hits++;
			// chat completions 的最小回應形狀：choices[0].message.content。
			// content 走 JsonEncodedText 編碼（正文裡可能有引號與非 ASCII）：
			// 它的 ToString() 給的是*不含界定引號*的轉義內容，故外層要自己補一對引號。
			var ContentJson = System.Text.Json.JsonEncodedText.Encode(AssistantContent).ToString();
			var Body = "{\"choices\":[{\"message\":{\"content\":\"" + ContentJson + "\"}}]}";
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){
				Content = new StringContent(Body, System.Text.Encoding.UTF8, "application/json"),
			});
		}
	}

	[Doc($$"""
	造一個被測翻譯器：模型每次都回 {{nameof(AssistantContent)}}。
	#Rtn[翻譯器、假 handler、快取本體。]
	""")]
	static (FastLlmTranslator Tr, FakeHandler Http, TranslationCache Cache) Mk(str AssistantContent){
		var Http = new FakeHandler(AssistantContent);
		// 落盤檔放在系統暫存目錄的唯一路徑（測試用；不清理也不影響判斷——容量 16 的 LRU）。
		var Cache = new TranslationCache(
			16
			,Path.Combine(Path.GetTempPath(), $"ngan-tts-test-{Guid.NewGuid():N}.json")
			,TimeProvider.System
			,NullLogger<TranslationCache>.Instance
		);
		var Opt = new OptTranslator{
			ApiKey = "sk-test",
			BaseUrl = "https://example.test/v1/chat",
			Model = "test-model",
			TimeoutSec = 5,
			CacheCapacity = 16,
			DefaultSystemPrompt = "p",
		};
		var Tr = new FastLlmTranslator(
			Opt, new HttpClient(Http), Cache, TimeProvider.System, NullLogger<FastLlmTranslator>.Instance
		);
		return (Tr, Http, Cache);
	}

	[Doc("造一個翻譯請求（同一句、同一語言、同一提示詞→同一個快取鍵）。")]
	static ReqTranslate MkReq(){
		return new ReqTranslate{ SourceText = "你好", TargetLanguage = "ja", SystemPrompt = "s" };
	}

	[Doc("模型回「翻不了」的 jsonr 正文。")]
	const str NullAnswer = $$"""{"UserInputLang":"zh","TargetLang":"ja","Translation":null}""";

	[Doc("模型回錯語言的 jsonr 正文（要 ja 給 en）。")]
	const str WrongLangAnswer = $$"""{"UserInputLang":"zh","TargetLang":"en","Translation":"hello"}""";

	[Doc("模型回成功譯文的 jsonr 正文。")]
	const str OkAnswer = $$"""{"UserInputLang":"zh","TargetLang":"ja","Translation":"こんにちは"}""";

	public partial void RegisterCacheSemantics(){
		this.AddTestCase(nameof(ModelNull_IsCached), ModelNull_IsCached!);
		this.AddTestCase(nameof(ParseFailure_IsNotCached), ParseFailure_IsNotCached!);
		this.AddTestCase(nameof(LangMismatch_IsNotCached), LangMismatch_IsNotCached!);
		this.AddTestCase(nameof(Success_IsCached), Success_IsCached!);
		this.AddTestCase(nameof(Cache_PersistsAcrossInstances), Cache_PersistsAcrossInstances!);
		this.AddTestCase(nameof(Words_TravelWithTranslation), Words_TravelWithTranslation!);
	}

	[Doc("帶詞表的成功正文（含一項無效條目——翻譯器要洗掉它）。")]
	const str OkAnswerWithWords = $$"""
		{"UserInputLang":"zh","TargetLang":"it","Translation":"sentirai cantare","Words":[
			{"Word":"sentirai","Gloss":"you will hear"},
			{"Word":"","Gloss":"empty word must be dropped"}
		]}
		""";

	public partial async Task<nil> Words_TravelWithTranslation(obj? O){
		var T = Assert.IsTrue;
		var (Tr, _, _) = Mk(OkAnswerWithWords);
		var Req = new ReqTranslate{ SourceText = "你好", TargetLanguage = "it", SystemPrompt = "s", GlossLanguage = "en" };

		var R = await Tr.Translate(Req, default);

		T(R.TranslatedText == "sentirai cantare", "譯文應照常解析");
		T(R.Words is { Count: 1 }, $"無效詞表條目應被洗掉，剩 1 項，實際 {R.Words?.Count}");
		T(R.Words?[0].Word == "sentirai" && R.Words?[0].Gloss == "you will hear", "詞表內容不符");
		return NIL;
	}

	public partial async Task<nil> Cache_PersistsAcrossInstances(obj? O){
		var T = Assert.IsTrue;
		// 同一個落盤檔：第一個實例寫入、第二個實例（模擬重啓）讀回，第二次不該再發請求。
		var Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"ngan-tts-cache-{Guid.NewGuid():N}.json");
		FakeHandler Http2;
		{
			var Http = new FakeHandler(OkAnswer);
			var Cache = new TranslationCache(16, Path, TimeProvider.System, NullLogger<TranslationCache>.Instance);
			var Tr = new FastLlmTranslator(
				MkOpt(), new HttpClient(Http), Cache, TimeProvider.System, NullLogger<FastLlmTranslator>.Instance
			);
			_ = await Tr.Translate(MkReq(), default);
			Cache.Flush();
		}
		{
			Http2 = new FakeHandler(OkAnswer);
			var Cache2 = new TranslationCache(16, Path, TimeProvider.System, NullLogger<TranslationCache>.Instance);
			var Tr2 = new FastLlmTranslator(
				MkOpt(), new HttpClient(Http2), Cache2, TimeProvider.System, NullLogger<FastLlmTranslator>.Instance
			);
			var R = await Tr2.Translate(MkReq(), default);
			T(R.TranslatedText == "こんにちは", "重啓後應從落盤檔命中譯文");
		}
		T(Http2.Hits == 0, $"落盤快取命中則不該再發請求，實際 {Http2.Hits} 次");
		return NIL;
	}

	[Doc("測試用的翻譯選項（與 Mk 一致；單獨抽出供兩個實例共用）。")]
	static OptTranslator MkOpt(){
		return new OptTranslator{
			ApiKey = "sk-test",
			BaseUrl = "https://example.test/v1/chat",
			Model = "test-model",
			TimeoutSec = 5,
			CacheCapacity = 16,
			DefaultSystemPrompt = "p",
		};
	}

	public partial async Task<nil> ModelNull_IsCached(obj? O){
		var T = Assert.IsTrue;
		var (Tr, Http, _) = Mk(NullAnswer);

		var R1 = await Tr.Translate(MkReq(), default);
		var R2 = await Tr.Translate(MkReq(), default);

		T(R1.TranslatedText is null && R2.TranslatedText is null, "兩次都應是「翻不了」");
		T(Http.Hits == 1, $"模型的 null 是確定結論，應只問一次，實際 {Http.Hits} 次");
		return NIL;
	}

	public partial async Task<nil> ParseFailure_IsNotCached(obj? O){
		var T = Assert.IsTrue;
		// 模型回了一段不是 jsonr 的東西（加了自己的花樣）。
		var (Tr, Http, _) = Mk("我想直接用純文本回答你");

		var R1 = await Tr.Translate(MkReq(), default);
		var R2 = await Tr.Translate(MkReq(), default);

		T(R1.TranslatedText is null && R2.TranslatedText is null, "兩次都翻不出");
		// BUG-3 的核心：解析失敗不是結論，第二次要真的再問（可重試）。
		T(Http.Hits == 2, $"解析失敗不進快取，第二次應再發請求，實際 {Http.Hits} 次");
		return NIL;
	}

	public partial async Task<nil> LangMismatch_IsNotCached(obj? O){
		var T = Assert.IsTrue;
		var (Tr, Http, _) = Mk(WrongLangAnswer);

		var R1 = await Tr.Translate(MkReq(), default);
		var R2 = await Tr.Translate(MkReq(), default);

		T(R1.TranslatedText is null && R2.TranslatedText is null, "兩次都翻不出");
		T(Http.Hits == 2, $"答錯語言不是結論，第二次應再發請求，實際 {Http.Hits} 次");
		return NIL;
	}

	public partial async Task<nil> Success_IsCached(obj? O){
		var T = Assert.IsTrue;
		var (Tr, Http, _) = Mk(OkAnswer);

		var R1 = await Tr.Translate(MkReq(), default);
		var R2 = await Tr.Translate(MkReq(), default);

		T(R1.TranslatedText == "こんにちは" && R2.TranslatedText == "こんにちは", "兩次都應命中同一譯文");
		T(Http.Hits == 1, $"成功譯文應進快取，只問一次，實際 {Http.Hits} 次");
		return NIL;
	}
}
