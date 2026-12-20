namespace Ngan.Tts.Linux;

using Microsoft.Extensions.DependencyInjection;
using Tsinswreng.CsCore;
using Ngan.Tts.Biz.LocalClient;
using Ngan.Tts.Biz.LocalClient.Infra;
using Ngan.Tts.Biz.LocalClient.Infra.Cfg;
using Ngan.Tts.Biz.LocalClient.Infra.I18n;
using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.I18n;
using Ngan.Tts.Core.Infra.Log;
using Ngan.Tts.Ui;

[Doc($$"""
Linux 入口層的依賴注入裝配（程序集 `Ngan.Tts.Core.Linux` → {nameof(DiLinux)}）。

*與 Windows 的差異只有日誌*：Linux 從終端啟動，stdout 就是控制台，故不必另寫檔案。
""")]
public static class DiLinux {
	[Doc("註冊本宿主需要的服務：儲存區、主控台日誌，以及共用的 UI 層。")]
	public static IServiceCollection SetupLinux(
		this IServiceCollection z
	) {
		// 1: 應用儲存區根目錄。桌面取可執行檔所在目錄（與 Windows 同一個實現）。
		z.AddSingleton<IAppPaths>(AppPathsDirBase.Inst);

		// 2: 日誌出口：主控台。
		z.AddAppLog(MkrLogger.Console(App.AppName));

		// 2.5: i18n 來源。排在日誌之後，因為語言包缺失與語言退回都要留痕。
		//      必須早於 SetupUi，界面首次組裝就會取文案。
		AppI18n.Setup(new DirLangPackSrc(AppPathsDirBase.Inst), AppCfg.Inst.Get(KeysAppCfg.Lang));

		// 2.6: 本地客戶端的配置門面與服務端基地址。
		//      容器建立前完成即可；AppCfg.Inst 已在入口先 Setup 過。
		z.SetupLocalClient();

		// 3: 共用的 UI 層（內部會先接上共享層的 SetupCore）。
		z.SetupUi();

		return z;
	}
}
