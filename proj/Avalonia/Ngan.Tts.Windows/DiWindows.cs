namespace Ngan.Tts.Windows;

using Microsoft.Extensions.DependencyInjection;

using Ngan.Tts.Biz;
using Ngan.Tts.Biz.Infra.Log;
using Ngan.Tts.Biz.LocalClient;
using Ngan.Tts.Biz.LocalClient.Infra;
using Ngan.Tts.Biz.LocalClient.Infra.Cfg;
using Ngan.Tts.Core;
using Ngan.Tts.Core.Domains.Tts;
using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.Log;
using Ngan.Tts.Core.Infra.Os;
using Ngan.Tts.Ui;
using Ngan.Tts.Windows.Domains.Tts;
using Ngan.Tts.Windows.Infra.Os;

[Doc($$"""
Windows 入口層的依賴注入裝配（程序集 `Ngan.Tts.Windows` → {{nameof(DiWindows)}}）。

*寫法照文檔約定*：`public static class DiXxx` ＋ `SetupXxx(this IServiceCollection z)`。
一個程序集一處裝配，入口的 `MkServices` 只剩「呼叫它」。

*本宿主決定的四件事*（都不屬於業務程序集）：
1. 應用儲存區是執行檔所在目錄；
2. 日誌出口是「重要→主控台、全部→檔案」的分流實現；
3. 配置檔從用戶資料目錄讀；
4. 三項 Windows 專屬實現：音頻播放器（NAudio／MCI）、離線合成引擎（SAPI）、全域 Esc 鉤子（Win32）。

*執行順序有依賴，不可調換*：儲存區 → 日誌（早於任何可能失敗的步驟，才留下痕跡）→
配置 → 業務。配置門面必須在建立容器之前接好，故 `AppCfg.Inst.Setup` 由入口先呼叫。
""")]
public static class DiWindows {

	[Doc($$"""
	註冊本宿主需要的全部服務。
	#Rtn[同一個 {{nameof(IServiceCollection)}}，便於串接。]
	#Throw[{{nameof(TypedErr)}}][配置檔解析失敗或配置缺必要項（見 {{nameof(DiBiz.SetupBiz)}}）時。]
	""")]
	public static IServiceCollection SetupWindows(
		this IServiceCollection z
	) {
		// 1: 應用儲存區。桌面取可執行檔所在目錄。
		z.AddSingleton<IAppPaths>(AppPathsDirBase.Inst);

		// 2: 日誌出口。必須排在配置之前：配置讀失敗時要能看到原因。
		//    「重要→主控台、全部→檔案」的分流見 TieredLogger；判據是 EventId 編號。
		z.AddAppLog(MkrLoggerTiered.TieredEtFile(AppInfo.Name));

		// 3: 本地客戶端的配置門面與服務端基地址。AppCfg.Inst 已在入口先 Setup 過。
		z.SetupLocalClient();

		// 4: 業務程序集（內部會先接上共享層的 SetupCore）。
		z.SetupBiz(AppCfg.Inst, AppPathsDirBase.Inst);

		// 5: 本平臺的實現。註冊在業務裝配之後也無妨——
		//    IEnumerable<ITtsEngine> 是在解析時才收集的，與註冊先後無關。
		z.AddSingleton<IAudioPlayer, AudioPlayer>();
		z.AddSingleton<ITtsEngine, SystemSpeechTts>();
		z.AddSingleton<IGlobalCancelHotkey, GlobalEscHook>();
		// 音頻串接器（逐詞模式的「多段拼一檔」）：純本機操作，屬本宿主。
		z.AddSingleton<IAudioJoiner, AudioFileJoiner>();

		return z;
	}
}
