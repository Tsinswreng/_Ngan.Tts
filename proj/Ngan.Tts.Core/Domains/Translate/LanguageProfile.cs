namespace Ngan.Tts.Core.Domains.Translate;

using Ngan.Tts.Core.Infra;

[Doc($$"""
語言流水線裡的一個語言：要翻成哪種語言、用什麼提示詞、用哪些 TTS 引擎。

*為何提示詞逐語言配置而不是一份共用的*：翻成日語時用日文寫提示詞、翻成西語時用西語寫，
模型對「用目標語言描述的任務」明顯更穩；而且不同語言要強調的點不一樣
（例如日語要保留敬語語氣、英語要口語化）。所以提示詞的擁有者是語言條目，不是全局。

*為何 TTS 引擎也逐語言*：本機不一定每個語言都有系統語音。英語可以兩條腿都試，
日語可能只有 gTTS 可用；把引擎清單放在語言條目上，就不必為「某語言缺語音」寫特判。
""")]
public class LanguageProfile{

	[Doc("目標語言代碼（BCP-47 的兩字母部分即可，如 `en`／`ja`）。空串＝這條配置無效，會被丟掉。")]
	public str Language{get;set;} = "en";

	[Doc("本語言的翻譯提示詞。空串＝用 OptTranslator.DefaultSystemPrompt。")]
	public str SystemPrompt{get;set;} = "";

	[Doc($$"""
	本語言的 TTS 引擎優先級，越前越優先。
	空清單＝用全局的 `OptTts.Engines`。
	""")]
	public IList<str> TtsEngines{get;set;} = new List<str>();

	[Doc($$"""
	朗讀本語言譯文時用的語音地區變體（BCP-47 完整標籤，如 `es-ES`、`pt-BR`、`en-GB`）。
	空串＝直接用 {{nameof(Language)}}（無地區偏好）。

	*爲何翻譯與語音要分開配*：目標語言決定譯文內容（es 就是西語），
	語音變體只決定口音（es-ES 卡斯蒂利亞、es 拉美）。gTTS 端點對兩者各有一個聲音，
	且實測 `tl=es` 與 `tl=es-419` 逐字節相同（都是拉美音）、`tl=es-ES` 纔是西班牙音
	（2026-12-24 用 cero 一詞實測＋聽感裁決）。把變體塞進 {{nameof(Language)}}
	會連帶改變翻譯提示詞與譯文快取鍵——口音不該有這些副作用。
	*只影響朗讀路徑*：譯文逐詞的單詞段也用這個語音（同一語言當然同一口音）；
	釋義段用 {{nameof(GlossLanguage)}} 自己的。
	""")]
	public str TtsLang{get;set;} = "";

	[Doc($$"""
	解析本條目實際用的 TTS 語音代碼：{{nameof(TtsLang)}} 非空用之（歸一化），
	空則退回 {{nameof(Language)}}。
	*爲何收斂在這裏*：「空則退回」的判斷若散在各調用點，將來規則一變（例如支持
	多候選）就要逐處改；條目自己是這個規則的唯一出處。譯文逐詞的單詞段、整句段
	都經過這裏，釋義段不經過（它用 {{nameof(GlossLanguage)}}）。
	""")]
	public str ResolveTtsLang(){
		return str.IsNullOrWhiteSpace(TtsLang) ? Language : LangTag.Normalize(TtsLang);
	}

	[Doc($$"""
	逐詞模式開關（2026-12-23 需求）：給初學的語言用。

	開啟後這個語言不再只唸整句譯文，而是先把譯文**逐個單詞**朗讀——
	單詞用本語言語音、緊跟其釋義用 {{nameof(GlossLanguage)}} 的語音——
	最後再唸一遍完整譯文。已熟悉的語言（關閉此項）行為完全不變。

	*單詞按句中表面形式唸*：不還原原形（sentirai 就唸 sentirai，不唸 sentire），
	這是需求本身的要求——聽感訓練針對的就是變位形式。
	""")]
	public bool WordByWord{get;set;} = false;

	[Doc($$"""
	逐詞釋義用的語言代碼（如 `en`、`zh`）。空串＝`en`（經 {{nameof(LangTag.Ensure)}} 保底）。

	*為何可配而不寫死*：使用者已掌握的語言就是現成的釋義語言
	（會英語就用英語解釋羅曼語，比繞道中文更近）。
	釋義的朗讀也用這個語言的語音去合成。
	""")]
	public str GlossLanguage{get;set;} = "";

	[Doc($$"""
	逐詞模式要跳過的單詞（最常用的、自己已掌握的詞）。

	*匹配就是字面匹配*：與詞表裡的 {{nameof(DtoWordGloss.Word)}} 按原文比較
	（忽略大小寫），命中即跳過——不做原形還原、不做變位展開、不用正則
	（2026-12-23 用戶明令「提都沒提的別亂加」）。
	*過濾在本地做而不是寫進提示詞*：忽略列表一變就換提示詞的話，
	整個譯文快取會跟著失效——為省幾個詞的輸出賠上全部快取，不值得。
	""")]
	public IList<str> IgnoreWords{get;set;} = new List<str>();
}

[Doc($$"""
語言流水線：一句話要依次翻成哪幾種語言、並依次朗讀。

*順序即播放順序*：列表從上到下就是「先讀英語、再讀日語…」。
把順序寫在資料裡而不是代碼裡，是因為「先英後日」或「只讀英」是使用習慣問題，不是邏輯問題。

*為何不是字典*：字典的鍵序不保證，而這個清單的順序就是語義的一部分。
""")]
public class OptLanguagePipeline{

	[Doc($$"""
	語言條目，順序即翻譯與播放順序。

	*默認清單（英日西義法）的唯一出處是 `KeysAppCfg.LanguagePipeline.Languages`*；
	本屬性中性空清單——原寫法每次構造都會生成五份提示詞長串，而它在生產路徑
	立刻被 `CfgMapper` 的映射結果覆蓋，純屬浪費（2026-11-16 審查 ARCH-2）。
	空清單在啟動驗證（`DiCore`）就會被擋下，不會走到「退化翻譯」。
	""")]
	public IList<LanguageProfile> Languages{get;set;} = new List<LanguageProfile>();
}
