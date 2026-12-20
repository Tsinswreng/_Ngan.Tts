namespace Ngan.Tts.Server;

using Ngan.Tts.Core.Infra;
using Tsinswreng.CsCore;

[Doc($$"""
服務端宿主的應用根目錄：執行檔所在目錄。

*為何不引用 Biz.LocalClient*：那是本地客戶端設施；服務端只需要同一個目錄規則，
故在入口層自己實現 {{nameof(IAppPaths)}}，不讓服務端依賴本地客戶端程序集。
""")]
public class AppPathsServer : IAppPaths {

	[Doc("全局單例；Server 入口註冊或傳給 ServerCfg.Setup。")]
	public static AppPathsServer Inst => field ??= new AppPathsServer();

	[Doc("根目錄本體：執行檔所在目錄。")]
	public str _BaseDir { get; set; } = AppContext.BaseDirectory;

	[Doc("取程式根目錄：執行檔所在目錄。")]
	public str GetBaseDir() {
		return _BaseDir;
	}

	[Doc($$"""
	取用戶資料目錄：程式根目錄下的 `{nameof(IAppPathsExtn.DataDirName)}`。
	#Rtn[用戶資料目錄的絕對路徑。]
	""")]
	public str GetDataDir() {
		return Path.Combine(GetBaseDir(), IAppPathsExtn.DataDirName);
	}
}
