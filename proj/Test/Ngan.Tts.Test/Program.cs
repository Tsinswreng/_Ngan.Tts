using Microsoft.Extensions.DependencyInjection;
using Ngan.Tts.Test.Domains.Calculator;
using Tsinswreng.CsTreeTest;
using Ngan.Tts.Core;

namespace Ngan.Tts.Test;

[Doc($$"""
測試入口：裝配 → 建樹 → 跑 → 退出碼，順序不可調換。

*為何測試自己裝配依賴*：測試只該裝當前用例要用的服務，不必跑整套應用裝配
（配置、日誌、儲存區）——那些東西在測試進程裏既慢又會碰檔案。
被測服務裝好之後賦給 `{{nameof(Di.SvcProvider)}}`，各測試類才取得。

#Eg[
	```sh
	dotnet run --project proj/Ngan.Tts.Test
	```
]
""")]
internal static class Program{
	[Doc("""
	跑完整棵測試樹；有失敗用例時退出碼為 1。
	""")]
	public static async Task<i32> Main(){
		// 1: 裝配被測服務；測試類在欄位初始化時就從 Di 取，故必須排在 MkTree 之前。
		var SvcColct = new ServiceCollection();
		SvcColct.AddSingleton<ICalculator, Calculator>();
		Di.SvcProvider = SvcColct.BuildServiceProvider();

		// 2: 建樹；此時各測試類被實例化，用例掛到樹上。
		var Tree = TtsTest.MkTree();

		// 3: 執行並打印匯總；默認不因失敗而拋，成敗由下面的退出碼表達。
		var Summary = await new TreeTestExecutor().RunEtPrint(Tree);

		// 4: 沒有失敗用例才算成功。
		return Summary.Failed > 0 ? 1 : 0;
	}
}
