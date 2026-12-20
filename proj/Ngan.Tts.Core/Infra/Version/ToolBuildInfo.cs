namespace Ngan.Tts.Core.Infra.Version;

using Tsinswreng.CsCore;

[Doc($$"""
讀取建置時嵌進程式的版本清單（`manifest.json`）。

*它是什麼*：`proj/manifest.json` 由 `StampBuildInfo` 命令寫出，
建置時以 `EmbeddedResource` 嵌進本程式集，這裡只負責把它讀出來。

*為什麼走嵌入資源而不是另外一個檔案*：`GetManifestResourceStream` 在 NativeAOT 下安全、
不需要檔案系統，也不會被修剪掉；二進位複製到哪都自帶身分。

*為什麼要快取*：清單在一支程式的生命週期內不會變，解一次就夠；
`Get` 被界面初始化路徑呼叫，重複解析只是浪費。
""")]
public static partial class ToolBuildInfo{

	/// 取整份清單；資源缺失或解析失敗時回傳空殼（`Product` 為空），不拋例外。
	[Doc($$"""
	#Rtn[清單；讀不到時各欄位為空，呼叫方不必再判空。]
	""")]
	public static partial DtoManifest Get();

	/// 取 `Product` 段；清單缺這一段時回傳一個空物件。
	[Doc($$"""
	#Rtn[產品版本資訊；永遠非 null。]
	""")]
	public static partial DtoManifestProduct GetProduct();
}
