namespace Ngan.Tts.Core.Scripts;

using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 以 win-x64 NativeAOT 發布 Ngan.Tts.Core.Test 並運行發布物，驗證 AOT 剪裁後測試仍全部通過。
/// TestAotWin 命令的流程實現；NativeAOT 開關由模板的 Directory.Build.props 統一提供。
internal static partial class TestAotWin{
	/// 執行：publish -c Release -r win-x64 → 運行 publish 目錄下之測試 exe。
	internal static async Task Main(ISCtx Ctx, CT Ct){
		var TestProject = Ctx.RootDir/"proj/Test/Ngan.Tts.Test/Ngan.Tts.Test.csproj";

		// step 1: 以 Release 配置發布 win-x64 NativeAOT 測試 executable。
		await Exe("dotnet", ["publish", TestProject, "-c", "Release", "-r", "win-x64"], Ct);

		// step 2: 運行 publish 目錄中的原生測試程式；目錄結構固定為 bin/Release/{Tfm}/{Rid}/publish。
		var PublishExe = Ctx.RootDir/"proj/Test/Ngan.Tts.Test/bin/Release"/Ctx.Tfm/"win-x64/publish/Ngan.Tts.Test.exe";
		await Exe(PublishExe, [], Ct);
	}
}
