namespace Ngan.Tts.Browser;

using Microsoft.Extensions.DependencyInjection;
using Tsinswreng.CsCore;
using Ngan.Tts.Client.Infra;
using Ngan.Tts.Core.Infra.Log;
using Ngan.Tts.Ui;

[Doc($$"""
Browser 入口層的依賴注入裝配（程序集 `Ngan.Tts.Core.Browser` → {nameof(DiBrowser)}）。

*沒有檔案系統*：本宿主不註冊應用儲存區、也不接檔案配置源——
WASM 上沒有可寫的檔案系統，這些能力屬於本地客戶端。日誌走主控台——
WASM 的 stdout 被導向開發者工具。

*服務端基地址*：由本宿主自己的 {{nameof(BrowserBaseUrl)}} 實現
{{nameof(IServerUrl)}}；Ui 只依賴該契約。
""")]
public static class DiBrowser {
	[Doc("註冊本宿主需要的服務：服務端基地址、主控台日誌，以及共用的 UI 層。")]
	public static IServiceCollection SetupBrowser(
		this IServiceCollection z
	) {
		// 1: Browser 沒有檔案系統，故不註冊 IAppPaths，也不接配置檔案源。
		//    UI 的 HTTP 調用只需要 Client 的 IServerUrl 契約，由本宿主實現。
		z.AddSingleton<IServerUrl>(BrowserBaseUrl.Inst);

		// 2: 日誌出口：主控台（開發者工具的 Console）。
		z.AddAppLog(MkrLogger.Console(App.AppName));

		// 3: 共用的 UI 層（內部會先接上共享層的 SetupCore）。
		z.SetupUi();

		return z;
	}
}
