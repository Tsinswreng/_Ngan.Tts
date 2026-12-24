namespace Ngan.Tts.Biz.Domains.Pipeline;

using Microsoft.Extensions.Logging;
using Ngan.Tts.Biz.Domains.Tts;
using Ngan.Tts.Core.Domains.Pipeline;
using Ngan.Tts.Core.Domains.Translate;
using Ngan.Tts.Core.Domains.Tts;
using Ngan.Tts.Core.Infra;

[Doc($$"""
{{nameof(IWordByWordSpeaker)}} 的實現：一個語言內部「逐詞 → 整句」的朗讀編排（2026-12-23 需求）。

*流程*：按詞表順序逐詞合成（單詞用目標語言、釋義用 {{nameof(LanguageProfile.GlossLanguage)}}），
再合成整句譯文，最後把全部片段串接成**一個**音頻檔交給播放隊列——
隊列與播放器完全不用知道「逐詞模式」存在。

*忽略詞的過濾在本地做*：與詞表的 {{nameof(DtoWordGloss.Word)}} 字面比對
（忽略大小寫），命中即跳過。不進提示詞、不還原原形——
改忽略列表不該讓譯文快取失效，也不做用戶沒要的花樣。

*片段失敗各自跳過*：某個單詞或釋義合成失敗只少那一小段（記警告），
整句合成失敗纔算這個語言失敗（回 null）。串接失敗退回「只唸整句」。

*串接結果也走檔案快取*：輸出路徑由片段檔名決定（見 {{nameof(MkJoinedPath)}}），
同一批片段第二次出現時直接命中已串接的檔，不再重拼。
""")]
public class WordByWordSpeaker(
	OptPipeline Opt,
	OptTts TtsOpt,
	ITts Tts,
	IAudioJoiner Joiner,
	ILogger<WordByWordSpeaker> Log
):IWordByWordSpeaker{

	[Doc($$"""
	逐詞朗讀：詞表（過濾後）逐段合成 → 整句合成 → 串接成一個檔。
	#See[{{nameof(IWordByWordSpeaker.SpeakAsync)}}][契約。]
	""")]
	public async Task<str?> SpeakAsync(str TranslatedText, LanguageProfile Profile, IList<DtoWordGloss>? Words, CT Ct){
		var Ignore = BuildIgnoreSet(Profile.IgnoreWords);
		var GlossLang = LangTag.Ensure(Profile.GlossLanguage);
		// 單詞段與整句段同一口音（都是譯文語言的語音）：TtsLang 空則退回 Language。
		var SpeechLang = Profile.ResolveTtsLang();

		// 片段生成：詞表的每一項兩段（單詞＋釋義），最後補整句。
		// 單段失敗只跳過那一段；全被忽略／沒有詞表時 Clips 只剩整句，等同普通模式。
		var Clips = new List<str>();
		if(Words is not null){
			foreach(var W in Words){
				var Word = W.Word.Trim();
				var Gloss = W.Gloss.Trim();
				// 詞表在翻譯器已洗過一遍；這裏再防禦一次（快取裏的舊數據可能沒洗）。
				if(Word.Length == 0 || Gloss.Length == 0){
					continue;
				}
				if(Ignore.Contains(Word)){
					continue;
				}
				await AppendClipAsync(Clips, Word, SpeechLang, Profile.TtsEngines, Ct);
				await AppendClipAsync(Clips, Gloss, GlossLang, Profile.TtsEngines, Ct);
			}
		}
		var Final = await GenerateSafeAsync(new ReqGenEtPlay{
			Text = TranslatedText,
			Language = SpeechLang,
			PreferredEngines = Profile.TtsEngines,
		}, Ct);
		if(Final is null){
			// 整句都沒了：逐詞段單獨播沒有意義（需求就是「逐詞之後聽整句」）。
			return null;
		}
		if(Clips.Count == 0){
			// 沒有逐詞段（詞全被忽略／模型沒給詞表）：直接唸整句。
			return Final;
		}

		Clips.Add(Final);
		var Joined = await Joiner.TryJoinAsync(Clips, MkJoinedPath(SpeechLang, Clips), Ct);
		if(Joined is null){
			// 串接失敗（格式混雜等）：退回只唸整句，好過整個語言啞掉。
			Log.LogWarning("word-by-word join failed; falling back to whole sentence only. lang={Lang}", Profile.Language);
			return Final;
		}
		return Joined;
	}

	[Doc($$"""
	合成一段並追加進片段清單；失敗（含單段超時）只記警告、不追加。
	超時口徑與 {{nameof(SentenceFanout)}} 的整句合成一致（`Pipeline.GenerateTimeoutSec` 包住這一段的全部生成時間）。
	""")]
	async Task<nil> AppendClipAsync(List<str> Clips, str Text, str Lang, IList<str> Engines, CT Ct){
		var Clip = await GenerateSafeAsync(new ReqGenEtPlay{
			Text = Text,
			Language = Lang,
			PreferredEngines = Engines,
		}, Ct);
		if(Clip is not null){
			Clips.Add(Clip);
		}
		return NIL;
	}

	[Doc($$"""
	合成一段；失敗或超時回 null。與 {{nameof(SentenceFanout)}} 同款邏輯
	（單段計時、全局關停如實上拋），兩處口徑必須一致。
	""")]
	async Task<str?> GenerateSafeAsync(ReqGenEtPlay Req, CT Ct){
		var Timeout = TimeSpan.FromSeconds(Math.Max(1, Opt.GenerateTimeoutSec));
		using var Cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);
		Cts.CancelAfter(Timeout);
		try{
			return await Tts.GenerateAudio(Req, Cts.Token);
		}
		catch(OperationCanceledException) when(!Ct.IsCancellationRequested){
			Log.LogWarning("word-by-word clip timed out. lang={Lang}; text={Text}; timeoutSec={Timeout}",
				Req.Language, Req.Text, Timeout.TotalSeconds);
			return null;
		}
		catch(OperationCanceledException){
			// 全局關停：如實上拋。
			throw;
		}
		catch(Exception Ex){
			Log.LogWarning(Ex, "word-by-word clip failed. lang={Lang}; text={Text}", Req.Language, Req.Text);
			return null;
		}
	}

	[Doc("忽略集合：全部小寫、字面比對（不做原形還原、不用正則——2026-12-23 用戶明令）。")]
	static HashSet<str> BuildIgnoreSet(IList<str>? IgnoreWords){
		var Set = new HashSet<str>(StringComparer.OrdinalIgnoreCase);
		if(IgnoreWords is null){
			return Set;
		}
		foreach(var W in IgnoreWords){
			var T = W?.Trim();
			if(!str.IsNullOrEmpty(T)){
				Set.Add(T);
			}
		}
		return Set;
	}

	[Doc($$"""
	串接檔的路徑：以片段檔名（各自已是「語言＋文本」的雜湊）拼出快取文本。
	片段集合不變 ⇒ 路徑不變 ⇒ 串接結果天然被快取；集合一變（忽略列表改了）路徑就變，各存各的。
	""")]
	str MkJoinedPath(str Lang, List<str> Clips){
		var Text = string.Join("\n", Clips.Select(Path.GetFileName));
		var Ext = Path.GetExtension(Clips[^1]);
		return TtsCacheFile.MkPath(TtsOpt.OutputDir, "joined", Lang, Text, Ext);
	}
}
