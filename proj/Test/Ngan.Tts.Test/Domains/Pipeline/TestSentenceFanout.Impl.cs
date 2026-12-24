using Microsoft.Extensions.Logging.Abstractions;
using Tsinswreng.CsTreeTest;
using Ngan.Tts.Core.Domains.Pipeline;
using Ngan.Tts.Biz.Domains.Pipeline;
using Ngan.Tts.Core.Domains.Translate;
using Ngan.Tts.Core.Domains.Tts;
using Ngan.Tts.Biz.Domains.Translate;

namespace Ngan.Tts.Test.Domains.Pipeline;

public partial class TestSentenceFanout{

	[Doc($$"""
	造一個被測對象：語言清單由測試給；超時給一個「測試裡等得到」的值。
	#Rtn[扇出、假翻譯、假合成、播放隊列本體與假播放器。]
	""")]
	static (SentenceFanout Fanout, Fakes.FakeTranslator Tr, Fakes.FakeTts Tts, AudioPlaylist Playlist, Fakes.FakeAudioPlayer Player) Mk(
		params str[] Langs
	){
		// 語言字串版：全部關逐詞（舊用例的行爲不變）。
		var Profiles = Langs.Select(L => new LanguageProfile{ Language = L }).ToArray();
		return MkWordByWord(new Fakes.FakeAudioJoiner(), Profiles);
	}

	[Doc("Mk 的變體：可以注入假串接器與逐詞設定（逐詞用例用）。")]
	static (SentenceFanout Fanout, Fakes.FakeTranslator Tr, Fakes.FakeTts Tts, AudioPlaylist Playlist, Fakes.FakeAudioPlayer Player) MkWordByWord(
		Fakes.FakeAudioJoiner Joiner, params LanguageProfile[] Profiles
	){
		var Tr = new Fakes.FakeTranslator();
		var Tts = new Fakes.FakeTts();
		var Player = new Fakes.FakeAudioPlayer();
		var OptPipe = new OptPipeline{
			GenerateTimeoutSec = 1,
			MinPlayTimeoutSec = 5,
			PlayGraceSec = 1,
		};
		var Playlist = new AudioPlaylist(Player, OptPipe, NullLogger<AudioPlaylist>.Instance);
		var Speaker = new WordByWordSpeaker(
			OptPipe
			,new OptTts{ OutputDir = "." }
			,Tts
			,Joiner
			,NullLogger<WordByWordSpeaker>.Instance
		);
		var Fanout = new SentenceFanout(
			new OptLanguagePipeline{ Languages = Profiles.ToList() }
			,OptPipe
			,Tr
			,Tts
			,Speaker
			,Playlist
			,NullLogger<SentenceFanout>.Instance
		);
		return (Fanout, Tr, Tts, Playlist, Player);
	}

	public partial void RegisterFanout(){
		this.AddTestCase(nameof(EnqueuesPerLanguage_InConfigOrder), EnqueuesPerLanguage_InConfigOrder!);
		this.AddTestCase(nameof(TranslateFailure_IsolatesItsOwnSlot), TranslateFailure_IsolatesItsOwnSlot!);
		this.AddTestCase(nameof(PerRequestCancel_DoesNotKillPipeline), PerRequestCancel_DoesNotKillPipeline!);
		this.AddTestCase(nameof(GenerateTimeout_AbortsOnlyThatLanguage), GenerateTimeout_AbortsOnlyThatLanguage!);
		this.AddTestCase(nameof(EmptyProfiles_DropsSentence_NoEnFallback), EmptyProfiles_DropsSentence_NoEnFallback!);
		this.AddTestCase(nameof(NormalizesLanguageTags), NormalizesLanguageTags!);
		this.AddTestCase(nameof(WordByWord_ClipsSkipIgnoredWords), WordByWord_ClipsSkipIgnoredWords!);
		this.AddTestCase(nameof(WordByWord_Disabled_KeepsLegacyPath), WordByWord_Disabled_KeepsLegacyPath!);
		this.AddTestCase(nameof(TtsLang_OverridesSpeechLang), TtsLang_OverridesSpeechLang!);
		this.AddTestCase(nameof(TtsLang_Empty_FallsBackToLanguage), TtsLang_Empty_FallsBackToLanguage!);
	}

	[Doc("逐詞用例的詞表：sentirai／questa／cantare——questa 在忽略列表裏。")]
	static IList<Ngan.Tts.Core.Domains.Translate.DtoWordGloss> SampleWords(){
		return [
			new(){ Word = "sentirai", Gloss = "you will hear" },
			new(){ Word = "questa", Gloss = "this" },
			new(){ Word = "cantare", Gloss = "to sing" },
		];
	}

	public partial async Task<nil> WordByWord_ClipsSkipIgnoredWords(obj? O){
		var T = Assert.IsTrue;
		var Joiner = new Fakes.FakeAudioJoiner();
		var Profile = new LanguageProfile{
			Language = "it",
			WordByWord = true,
			GlossLanguage = "en",
			IgnoreWords = ["questa"],
		};
		var (Fanout, Tr, Tts, Playlist, Player) = MkWordByWord(Joiner, Profile);
		Tr.WordsByLang["it"] = SampleWords();

		await Fanout.RunAsync("你将听到", default);
		Playlist.Complete();
		await Playlist.RunAsync(default);

		// 忽略的詞（questa）不產生片段；其餘詞各兩段（單詞 it＋釋義 en），最後整句。
		T(Joiner.Joins.Count == 1, $"逐詞語言應恰好串接一次，實際 {Joiner.Joins.Count}");
		var Clips = Joiner.Joins[0];
		T(Clips.Count == 5, $"應爲 2 詞×2 段＋整句＝5 段，實際 {Clips.Count}");
		// 合成請求按「單詞→釋義」交錯：it.sentirai, en.you will hear, it.cantare, en.to sing, it.整句。
		var Texts = Tts.Calls.Select(C => $"{C.Lang}:{C.Text}").ToList();
		var Expected = new List<str>{
			"it:sentirai", "en:you will hear", "it:cantare", "en:to sing", "it:it:你将听到",
		};
		T(Texts.SequenceEqual(Expected), $"片段順序不符：[{string.Join(" | ", Texts)}]");
		T(Player.Played.Count == 1, $"逐詞語言仍只播一個檔，實際 {Player.Played.Count}");
		return NIL;
	}

	public partial async Task<nil> WordByWord_Disabled_KeepsLegacyPath(obj? O){
		var T = Assert.IsTrue;
		var Joiner = new Fakes.FakeAudioJoiner();
		var Profile = new LanguageProfile{ Language = "it" };
		var (Fanout, Tr, Tts, Playlist, _) = MkWordByWord(Joiner, Profile);
		// 即使翻譯器給了詞表，關閉逐詞的語言也不該用（不請求詞表、不串接）。
		Tr.WordsByLang["it"] = SampleWords();

		await Fanout.RunAsync("你好", default);
		Playlist.Complete();
		await Playlist.RunAsync(default);

		T(Joiner.Joins.Count == 0, "關閉逐詞的語言不該串接");
		T(Tts.Calls.Count == 1 && Tts.Calls[0].Text == "it:你好", "只應合成整句一次");
		return NIL;
	}

	public partial async Task<nil> TtsLang_OverridesSpeechLang(obj? O){
		var T = Assert.IsTrue;
		// TtsLang=es-ES：逐詞的單詞段與整句段都應用 es-ES 的語音；釋義段仍是釋義語言自己的。
		var Joiner = new Fakes.FakeAudioJoiner();
		var Profile = new LanguageProfile{
			Language = "es",
			TtsLang = "es-ES",
			WordByWord = true,
			GlossLanguage = "zh",
		};
		var (Fanout, Tr, Tts, Playlist, _) = MkWordByWord(Joiner, Profile);
		Tr.WordsByLang["es"] = [
			new(){ Word = "cero", Gloss = "零" },
		];

		await Fanout.RunAsync("零", default);
		Playlist.Complete();
		await Playlist.RunAsync(default);

		var Langs = Tts.Calls.Select(C => C.Lang).ToList();
		// 單詞(es-ES) → 釋義(zh) → 整句(es-ES)；任何一段都不得是裸 "es"。
		//（LangTag.Normalize 會轉小寫，es-ES → es-es；gTTS 的 tl 大小寫不敏感，行爲等價。）
		T(Langs.Count == 3, $"應有三段（單詞/釋義/整句），實際 {Langs.Count}");
		T(Langs[0] == "es-es" && Langs[1] == "zh" && Langs[2] == "es-es",
			$"口音分流不符：[{string.Join(",", Langs)}]");
		T(!Langs.Contains("es"), "配置了 TtsLang 就不該再出現裸 Language 的合成請求");
		return NIL;
	}

	public partial async Task<nil> TtsLang_Empty_FallsBackToLanguage(obj? O){
		var T = Assert.IsTrue;
		// TtsLang 留空：行爲與舊版完全一致（語音代碼就是 Language）。
		var Joiner = new Fakes.FakeAudioJoiner();
		var Profile = new LanguageProfile{ Language = "es", WordByWord = true, GlossLanguage = "zh" };
		var (Fanout, Tr, Tts, Playlist, _) = MkWordByWord(Joiner, Profile);
		Tr.WordsByLang["es"] = [
			new(){ Word = "cero", Gloss = "零" },
		];

		await Fanout.RunAsync("零", default);
		Playlist.Complete();
		await Playlist.RunAsync(default);

		var Langs = Tts.Calls.Select(C => C.Lang).ToList();
		T(Langs.Count == 3 && Langs[0] == "es" && Langs[1] == "zh" && Langs[2] == "es",
			$"空 TtsLang 應退回 Language，實際 [{string.Join(",", Langs)}]");
		return NIL;
	}

	public partial async Task<nil> EnqueuesPerLanguage_InConfigOrder(obj? O){
		var T = Assert.IsTrue;
		var (Fanout, Tr, _, Playlist, _) = Mk("en", "ja", "fr");

		await Fanout.RunAsync("你好", default);

		// 入隊完成即返回：此時翻譯已經被請求（鏈是熱的），順序即配置順序。
		T(Tr.RequestedLangs.Count == 3, $"三個語言都該被請求翻譯，實際 {Tr.RequestedLangs.Count} 個");
		T(string.Join(",", Tr.RequestedLangs) == "en,ja,fr",
			$"翻譯請求順序應為 en,ja,fr，實際 {string.Join(",", Tr.RequestedLangs)}");
		Playlist.Complete();
		await Playlist.RunAsync(default);
		return NIL;
	}

	public partial async Task<nil> TranslateFailure_IsolatesItsOwnSlot(obj? O){
		var T = Assert.IsTrue;
		var (Fanout, Tr, _, Playlist, Player) = Mk("en", "ja");
		// ja 翻譯直接拋異常（例如 HTTP 失敗）。
		Tr.FailByLang["ja"] = new InvalidOperationException("fake http failure");

		await Fanout.RunAsync("你好", default);
		Playlist.Complete();
		await Playlist.RunAsync(default);

		T(Player.Played.Count == 1 && Player.Played[0] == "en.en:你好.mp3",
			$"ja 失敗該被跳過、en 照常播，實際播了 [{string.Join(",", Player.Played)}]");
		return NIL;
	}

	public partial async Task<nil> PerRequestCancel_DoesNotKillPipeline(obj? O){
		var T = Assert.IsTrue;
		var (Fanout, Tr, _, Playlist, Player) = Mk("en", "ja");
		// ja 的翻譯掛在「內部令牌」上懸住，然後內部取消——
		// 模擬翻譯器內部 CTS 到點時 HttpClient 拋的 OCE（外部令牌從未取消）。BUG-1 的場景。
		var InternalCts = new CancellationTokenSource();
		Tr.InternalCancelByLang["ja"] = InternalCts;

		await Fanout.RunAsync("第一句", default);
		// 等到 ja 的翻譯真的進入懸住之後再內部取消它。
		await Task.Delay(50);
		InternalCts.Cancel();
		Playlist.Complete();
		await Playlist.RunAsync(default);

		// 核心斷言：外部令牌從未取消，故這不是關停；en 必須照常播，RunAsync 不得上拋。
		T(Player.Played.Count == 1 && Player.Played[0] == "en.en:第一句.mp3",
			$"ja 的請求級取消不該影響 en，實際播了 [{string.Join(",", Player.Played)}]");
		return NIL;
	}

	public partial async Task<nil> GenerateTimeout_AbortsOnlyThatLanguage(obj? O){
		var T = Assert.IsTrue;
		var (Fanout, _, Tts, Playlist, Player) = Mk("en", "ja");
		// 合成延遲 60 秒（延遲期間會回應取消——兩個真實引擎都如此），
		// 而 GenerateTimeoutSec=1：扇出層應在一秒後放棄這一段（回 null），而不是等足 60 秒。
		Tts.Delay = TimeSpan.FromSeconds(60);

		var Sw = System.Diagnostics.Stopwatch.StartNew();
		await Fanout.RunAsync("你好", default);
		Playlist.Complete();
		await Playlist.RunAsync(default);
		// 播放循環結束＝所有鏈都定型；耗時應接近超時（1s）而不是延遲（60s）。
		T(Sw.Elapsed < TimeSpan.FromSeconds(10),
			$"生成超時應及時放棄（1s 量級），實際等了 {Sw.Elapsed.TotalSeconds:F1}s");
		T(Player.Played.Count == 0, $"超時的段不該被播，實際播了 {Player.Played.Count} 段");
		return NIL;
	}

	public partial async Task<nil> EmptyProfiles_DropsSentence_NoEnFallback(obj? O){
		var T = Assert.IsTrue;
		// 語言條目全部無效（空字串）：歸一化後清單為空。
		var (Fanout, Tr, _, Playlist, Player) = Mk("", "");

		await Fanout.RunAsync("你好", default);
		Playlist.Complete();
		await Playlist.RunAsync(default);

		T(Tr.RequestedLangs.Count == 0,
			$"空清單不該觸發任何翻譯（更不該兜底翻英文），實際被請求 {Tr.RequestedLangs.Count} 次");
		T(Player.Played.Count == 0, "空清單不該有任何播放");
		return NIL;
	}

	public partial async Task<nil> NormalizesLanguageTags(obj? O){
		var T = Assert.IsTrue;
		var (Fanout, Tr, _, Playlist, _) = Mk("JP");

		await Fanout.RunAsync("你好", default);
		Playlist.Complete();
		await Playlist.RunAsync(default);

		T(Tr.RequestedLangs.Count == 1 && Tr.RequestedLangs[0] == "ja",
			$"JP 應歸一化成 ja 再翻譯，實際 {string.Join(",", Tr.RequestedLangs)}");
		return NIL;
	}
}
