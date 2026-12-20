namespace Ngan.Tts.Biz.Server.Infra.Cfg;

using Tsinswreng.CsCore;
using Tsinswreng.CsKeyNode;

[Doc($$"""
服務端配置鍵族（CsKeyNode）。

*鍵與值分離*：鍵在這裡聲明（有靜態型別、有默認值、可跳轉），值從
{{nameof(ServerCfg)}} 的源裡按路徑取。業務側一律用 `ServerCfg.Inst.Get(KeysServerCfg.Xxx)`，
不得出現字符串鍵名。

*路徑是分段而非字符串*：`TryGet` 收的是 `IReadOnlyList<str>`，所以鍵裡的
{{nameof(MkrKeyNode)}} 分隔符只用於顯示與日誌，不參與取值。

*與 ASP.NET 配置的關係*：沒有關係。本服務端不使用 `Microsoft.Extensions.Configuration`，
`ServerCfg.jsonc` 就是唯一的配置來源。環境變量若要參與，得另外給一個源，不做隱式覆蓋。

*默認值的去處*：靜態型別鍵上的第三個參數就是默認值。配置裡沒有這個鍵時，
`ICfgReaderExtn.Get<T>` 直接回它，呼叫方不必再寫一次。
""")]
public class KeysServerCfg : KeysDeclBase<KeysServerCfg>, IStaticKeysDecl {
	[Doc("本族共用的節點製造器；分隔符只影響顯示，不參與取值。")]
	public static MkrKeyNode _MkrKeyNode { get; } = new() { PathSep = "/" };

	[Doc("PostgreSQL 連線配置。刻意拆成五項而不是一條連接串：改一項只需覆寫一項，也不必轉義分號。")]
	public static class Pg {
		[Doc("本組根節點。")]
		public static KeyNode<obj?> _R = KeysServerCfg.Mk(null, [nameof(Pg)]);

		[Doc("主機名或 IP。默認本機。")]
		public static KeyNode<str> Host = KeysServerCfg.Mk(_R, [nameof(Host)], "localhost");

		[Doc("端口。默認 5432。")]
		public static KeyNode<i32> Port = KeysServerCfg.Mk(_R, [nameof(Port)], 5432);

		[Doc("資料庫名。")]
		public static KeyNode<str> Database = KeysServerCfg.Mk(_R, [nameof(Database)], "tswgcs_tpl");

		[Doc("資料庫用戶。")]
		public static KeyNode<str> UserId = KeysServerCfg.Mk(_R, [nameof(UserId)], "postgres");

		[Doc("資料庫密碼。生產環境應由部署腳本改這份檔案或換一個源，不要進版本庫。")]
		public static KeyNode<str> Password = KeysServerCfg.Mk(_R, [nameof(Password)], "");
	}

	[Doc("HTTP 服務配置。")]
	public static class Http {
		[Doc("本組根節點。")]
		public static KeyNode<obj?> _R = KeysServerCfg.Mk(null, [nameof(Http)]);

		[Doc("監聽端口。默認 5080（避開常見的 5000／8080 佔用）。")]
		public static KeyNode<i32> Port = KeysServerCfg.Mk(_R, [nameof(Port)], 5080);
	}

	[Doc("認證配置。")]
	public static class Auth {
		[Doc("本組根節點。")]
		public static KeyNode<obj?> _R = KeysServerCfg.Mk(null, [nameof(Auth)]);

		[Doc("登錄令牌有效期（天）。默認 14 天。")]
		public static KeyNode<i32> TokenExpireDays = KeysServerCfg.Mk(_R, [nameof(TokenExpireDays)], 14);

		[Doc("PBKDF2 迭代次數。只影響新註冊／改密；舊記錄用它自己存的迭代次數驗證。")]
		public static KeyNode<i32> PasswordIterations = KeysServerCfg.Mk(_R, [nameof(PasswordIterations)], 210_000);
	}
}
