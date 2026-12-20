namespace Ngan.Tts.Biz.LocalClient.Infra;

using Ngan.Tts.Core.Infra;

[Doc($$"""
桌面宿主的應用根目錄：可執行檔所在目錄。

*為何不是當前工作目錄*：從 cmd 或捷徑啟動時當前目錄可能是任何地方，
日誌與配置會跟著跑；可執行檔目錄才是這份應用真正「屬於自己」的位置。

故入口在建立容器時就把它註冊成 {nameof(IAppPaths)}，
需要寫檔的元件（例如 Windows 的檔案日誌器）向容器取，而不是自己拼路徑。

#Eg[
	```cs
	var DataDir = Di.GetRSvc<IAppPaths>().GetDataDir();
	var LogPath = Di.GetRSvc<IAppPaths>().CombineData("logs", "app.log");
	```
]
""")]
public class AppPathsDirBase : IAppPaths {
	[Doc("全局單例；入口註冊進容器時用的就是它。")]
	public static AppPathsDirBase Inst => field ??= new AppPathsDirBase();

	[Doc("根目錄本體。默認是可執行檔所在目錄；測試或特殊宿主可以改寫。")]
	public str _BaseDir { get; set; } = AppContext.BaseDirectory;

	[Doc("取程式根目錄：執行檔所在目錄。")]
	public str GetBaseDir() {
		return _BaseDir;
	}

	[Doc($$"""
	取用戶數據目錄：程式根目錄下的 `{nameof(IAppPathsExtn.DataDirName)}`。
	#Rtn[用戶數據目錄的絕對路徑。]
	""")]
	public str GetDataDir() {
		return Path.Combine(GetBaseDir(), IAppPathsExtn.DataDirName);
	}
}
