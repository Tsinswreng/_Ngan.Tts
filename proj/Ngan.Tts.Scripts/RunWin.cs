namespace Ngan.Tts.Core.Scripts;

using Tsinswreng.CsCore;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 啟動 Windows 端桌面 GUI。
///
/// 用 `dotnet run` 而不是直接執行發布出來的 exe：
/// 它會先建置，改完代碼直接重跑即可；不必先手動 publish。
/// 這個命令會阻塞到 GUI 關閉為止，這是預期行為。
///
/// 用法：
/// ```sh
/// dotnet run --project proj/Ngan.Tts.Core.Scripts -- RunWin
/// ```
[Doc($$"""
啟動 `proj/Avalonia/Ngan.Tts.Windows` 的 GUI。

不接受參數；只負責啟動，不做發布。要出產物用 `Pack win`。
""")]
internal static partial class RunWin{
	internal static async Task Main(ISCtx Ctx, CT Ct){
		Cd(Ctx.RootDir/"proj/Avalonia/Ngan.Tts.Windows/");
		await Exe("dotnet", ["run"], Ct);
	}
}
