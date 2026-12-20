namespace Ngan.Tts.Core.Infra.Version;

using System.Text.Json.Serialization;
using Tsinswreng.CsCore;
using Ngan.Tts.Core.Infra.Json;

[Doc($$"""
產品版本清單裡的 `Product` 段：這一版叫什麼、從哪個提交來的。

*為什麼要嵌進程式*：版本資訊若只寫在 `proj/manifest.json` 裡，執行期讀不到
（那個檔案不會跟著二進位走）。建置時把它當資源嵌進去，程式就能自己說明身分，
不必再另外傳參數或讀外部檔。

*`Tag` 與 `Dirty` 省略規則*：沒有標籤、沒有未提交改動時不寫這兩個鍵，
讓清單在常見情況下短一點；讀取端的預設值剛好就是「沒有」。
""")]
public class DtoManifestProduct : IAppSerializable{

	/// 語義版本，例如 `0.1.0`。
	public str SemVer{get;set;} = "";

	/// 發布序號，從 1 起，只在語義版本變更時加一。
	/// Android 的 `versionCode` 直接用它，故它必須單調遞增。
	public i32 VerSeq{get;set;}

	/// 遠端倉庫位址（已去掉結尾的 `.git`）。
	public str GitUrl{get;set;} = "";

	/// 建置當時的分支名；分離頭部時是 `HEAD`。
	public str Branch{get;set;} = "";

	/// 完整提交雜湊（40 位）。
	public str Commit{get;set;} = "";

	/// 該提交的提交時刻，帶時區偏移。
	public str CommittedAt{get;set;} = "";

	/// 指向該提交的標籤；沒有就不寫這個鍵。
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	public str? Tag{get;set;}

	/// 清單產生時工作區是否不乾淨（有未提交改動，或提交尚未推送）。
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
	public bool Dirty{get;set;}
}
