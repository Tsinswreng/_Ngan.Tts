namespace Ngan.Tts.Biz.Infra.Cfg;

using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.Cfg;

using System.Text;
using Ngan.Tts.Core.Domains.Translate;
using Tsinswreng.CsCfg.Jsonr;

[Doc($$"""
配置樣例的生成。

*為何要自動生成*：首次啟動時沒有配置檔，什麼都不能做；
讓程式自己吐一份可編輯的樣例，比讓使用者去讀文檔手寫一份快得多。
（原本的 YAML 樣例是壞的：它用 tab 縮進，而 YAML 不允許 tab —— 首次啟動必然解析失敗。
這裡改用 jsonr，且由本檔的模板產生，故樣例本身一定有測試盯著。）

*為何是模板而不是「把默認值序列化」*：序列化出來的樣例裡，每個字串都會被改寫成
raw string（連 `"gTTS"` 這種一詞值也是），可讀性反而變差。
故樣例是手寫的模板：**短值用普通引號、長文本（提示詞）用 raw string**，
提示詞的內容則直接取自 {{nameof(DfltLanguageProfiles)}}，不另抄一份。

*樣例的值不是默認值*：樣例給的是「常見部署長什麼樣」（例如 Rime 的用戶資料路徑），
默認值在 {{nameof(KeysAppCfg)}}；兩者刻意不同，故樣例不參與默認值計算。
測試只保證「樣例裡宣告的鍵覆蓋了全部鍵」。
""")]
public static class CfgSample{

	[Doc($$"""
	確保出廠配置檔存在；不存在就寫一份樣例。
	#Prm[{{nameof(AppPaths)}}][應用路徑門面；檔案寫在它的用戶資料目錄下。]
	#Prm[{{nameof(FileName)}}][出廠配置檔名。*為何由呼叫方給*：檔名是客戶端裝配的決定
	（`AppCfg.RoCfgFileName`），本層不該反過來認識 `Ngan.Tts.Biz.LocalClient`。]
	#Prm[{{nameof(Path)}}][出廠配置檔的實際路徑。]
	#Rtn[這次是否真的寫了檔案（true＝剛剛才生成）。]
	""")]
	public static bool EnsureExists(IAppPaths AppPaths, str FileName, out str Path){
		Path = AppPaths.CombineData(FileName);
		if(File.Exists(Path)){
			return false;
		}
		JsonrCfg.WriteTextAtomic(Path, MkDefaultText());
		return true;
	}

	[Doc($$"""
	造一份完整的樣例文本（jsonr）。
	#Rtn[可以直接寫成出廠配置檔的文本。]
	""")]
	public static str MkDefaultText(){
		var Langs = DfltLanguageProfiles.MkAll();
		var Blocks = string.Join(",\n", Langs.Select(MkLangBlock));
		return $$"""
// Ngan.Tts 配置檔（jsonr 格式：JSON ＋ // 註釋 ＋ R"詞(…)詞" 原生字串）
// 文字值用 R"詞(…)詞" 包起來的話，引號與換行都不必轉義；短值也可以照常用普通引號。
// 改完存檔、重新啟動程式即生效。

{
	// 程式寫的那份配置檔（本工具目前沒有寫入者，保留這個位置給日後記住運行期發現的事實）
	"RwCfgPath": "Ngan.Tts.Rw.jsonr",

	// 服務端基地址。本工具目前不連遠端服務，沿用模板的這兩個鍵以保持配置形狀一致。
	"ServerBaseUrl": "",

	// 界面語言代碼（模板的 i18n 用）；本工具的日誌與命令列文案目前未接 i18n，保留鍵不影響執行。
	"Lang": "zh-Hant",

	"FileInteractor": {
		// Lua 插件把上屏事件寫進這個檔（整份覆寫）
		"ContentFile": R"P(D:/Program Files/Rime/User_Data/Ngan.Tts_content.json)P",
		// 本端監看這個檔；它一變就去讀上面的內容檔
		"SignalFile": R"P(D:/Program Files/Rime/User_Data/Ngan.Tts_signal)P"
	},

	"SentenceSeg": {
		// 最後一次上屏後多少毫秒成句。本工具預設只靠這個間隔斷句，不按標點。
		"NoCommitGapMs": 5000,
		// 可選，預設留空（＝不啟用）：上屏以其中之一結尾就立刻成句，不等那 5 秒。
		// 要的話填例如 ["。", "！", "？", ".", "!", "?"]
		"SentenceTerminators": []
	},

	"Translator": {
		// LLM 接口密鑰；不填程式會在啟動時報錯
		"ApiKey": "",
		"BaseUrl": "https://api.deepseek.com/chat/completions",
		"Model": "deepseek-v4-flash",
		// 單次請求超時（秒）
		"TimeoutSec": 20,
		// 譯文快取條目上限；0＝不快取
		"CacheCapacity": 256,
		// 語言條目沒寫提示詞時用它
		"DefaultSystemPrompt": R"PROMPT({{Langs[0].SystemPrompt}})PROMPT"
	},

	"Tts": {
		// 空字串＝執行檔目錄下的 tts-output
		"OutputDir": "",
		// 全域引擎優先級：gTTS（線上，音質好）→ SystemSpeech（離線，一定有）
		"Engines": ["gTTS", "SystemSpeech"]
	},

	"LanguagePipeline": {
		// 順序即播放順序：先英、再日、再西、義、法
		"Languages": [
{{Blocks}}
		]
	},

	"Pipeline": {
		// 單段音頻生成的超時（秒）；超過就當這個語言失敗
		"GenerateTimeoutSec": 40,
		// 極短音頻也至少給這麼多播放超時（秒）
		"MinPlayTimeoutSec": 20,
		// 播放超時在音頻真實長度之外多給的餘量（秒）
		"PlayGraceSec": 10
	}
}
""";
	}

	[Doc($$"""
	造一個語言條目。
	*為何用 `R"PROMPT(…)PROMPT"` 而不是自動挑詞*：樣例是給人看的，定界詞固定才好讀；
	提示詞裡不可能出現 `)PROMPT"`，故不會碰撞。
	逐詞三鍵（{{nameof(LanguageProfile.WordByWord)}}／{{nameof(LanguageProfile.GlossLanguage)}}／
	{{nameof(LanguageProfile.IgnoreWords)}}）只有義大利語條目帶上（示範「初學語言」的用法），
	其餘條目省略——省略即默認關閉，與舊配置兼容。
	#Prm[{{nameof(Profile)}}][語言條目。]
	""")]
	static str MkLangBlock(LanguageProfile Profile){
		// 逐詞三鍵只有義大利語條目帶上（示範「初學語言」的用法）；
		// 其餘條目省略——省略即默認關閉，與舊配置兼容。
		// TtsLang（口音變體，如 es-ES／pt-BR）是通用鍵，任何語言可用；此處不示範，避免噪音。
		str Extra = "";
		if(Profile.Language == "it"){
			Extra = $$"""
				,
				// 逐詞模式（初學的語言開）：先把譯文逐詞「單詞(義語) → 釋義(英語)」朗讀，最後唸整句
				"WordByWord": true,
				// 釋義用的語言（自己已掌握的語言最順手）
				"GlossLanguage": "en",
				// 這些詞已經認識，逐詞時跳過（字面匹配，忽略大小寫）
				"IgnoreWords": ["e", "che", "non", "questa"]
			""";
		}
		return $$"""
			{
				"Language": "{{Profile.Language}}",
				"SystemPrompt": R"PROMPT({{Profile.SystemPrompt}})PROMPT",
				// 空清單＝用上面的全域引擎順序
				"TtsEngines": []{{Extra}}
			}
""";
	}
}
