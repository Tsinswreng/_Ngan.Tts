namespace Ngan.Tts.Android;

using Microsoft.Extensions.DependencyInjection;
using Tsinswreng.CsCore;
using Ngan.Tts.Biz.LocalClient;
using Ngan.Tts.Biz.LocalClient.Infra.Cfg;
using Ngan.Tts.Biz.LocalClient.Infra.I18n;
using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.I18n;
using Ngan.Tts.Core.Infra.Log;

[Doc($$"""
Android 入口層的依賴注入裝配（程序集 `Ngan.Tts.Core.Android` → {nameof(DiAndroid)}）。

*與桌面兩頭的差異*：儲存區是應用的外部私有目錄（`GetExternalFilesDir`，不需權限、卸載即清），
日誌進 logcat（固定 tag 便於 `adb logcat -s` 單獨過濾）。
""")]
public static class DiAndroid {
	[Doc("註冊本宿主需要的服務：外部私有儲存區、logcat 日誌，以及共用的 UI 層。")]
	public static IServiceCollection SetupAndroid(
		this IServiceCollection z
	) {
		// 1: 儲存區根目錄。Context 由 Application 建構子交給了 AppPathsAndroidExternalFilesDir。
		z.AddSingleton<IAppPaths>(AppPathsAndroidExternalFilesDir.Inst);

		// 2: 日誌出口：logcat。tag 用全名寫出，避免與 Android 的命名空間混淆。
		z.AddAppLog(new AndroidLogger(Ngan.Tts.Ui.App.AppName));

		// 2.5: i18n 來源。語言包落在外部私有目錄下的 Languages（程式資源，不在 Data）；
		//      必須早於 SetupUi。
		AppI18n.Setup(
			new DirLangPackSrc(AppPathsAndroidExternalFilesDir.Inst),
			AppCfg.Inst.Get(KeysAppCfg.Lang)
		);

		// 2.6: 本地客戶端的配置門面與服務端基地址。
		//      AppCfg.Inst 已在 Application.CustomizeAppBuilder 先 Setup 過。
		z.SetupLocalClient();

		// 3: 共用的 UI 層（內部會先接上共享層的 SetupCore）。
		Ngan.Tts.Ui.DiUi.SetupUi(z);

		return z;
	}
}
