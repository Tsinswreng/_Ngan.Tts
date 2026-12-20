namespace Ngan.Tts.Core.Domains.Tts;

[Doc($$"""
TTS 引擎在配置裡的名字。

*為何放在 Core 而不是各引擎類上*：配置鍵的默認值（`KeysAppCfg.Tts.Engines`）要引用這些名字，
而配置鍵所在的 `Ngan.Tts.Client` 只依賴 `Ngan.Tts.Core`——它看不到 `Ngan.Tts.Biz` 與
`Ngan.Tts.Windows` 裡的引擎實現。名字是「契約」而不是「實現細節」，故下沉到這裡。

*各引擎仍以自己的常量別名指向這裡*（`GttsViaHttpTts.EngineName` 等），
故新增引擎時只改引擎本身與本檔兩處，不會出現第二份手抄的名字。

*名字是大小寫不敏感的比對鍵*：使用者改配置時大小寫寫錯不該讓引擎落選。
""")]
public static class EngineNames{

	[Doc("線上引擎（Google 翻譯的 TTS 端點）的配置名。")]
	public const str Gtts = "gTTS";

	[Doc("離線引擎（Windows SAPI，`System.Speech`）的配置名。")]
	public const str SystemSpeech = "SystemSpeech";
}
