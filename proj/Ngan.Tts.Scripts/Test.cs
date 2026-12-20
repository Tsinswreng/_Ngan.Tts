namespace Ngan.Tts.Core.Scripts;

using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 以 dotnet run 直接運行 Ngan.Tts.Core.Test 測試專案。
/// Test 命令的流程實現。
internal static partial class Test{
	/// 執行測試；失敗時以非零退出碼結束。
	internal static async Task Main(ISCtx Ctx, CT Ct){
		// dotnet run 會自動還原並建置；輸出必須轉送終端，否則看不到測試結果。
		await Exe("dotnet", ["run", "--project", Ctx.RootDir/"proj/Test/Ngan.Tts.Test/Ngan.Tts.Test.csproj"], Ct);
	}
}
