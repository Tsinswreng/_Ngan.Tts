using Tsinswreng.CsTreeTest;

namespace Ngan.Tts.Test.Domains.Calculator;

// 實現文件：只放 RegisterAdd 與其用例的實現，聲明見 TestAdd.cs。

public partial class TestCalculator{
	public partial void RegisterAdd(){
		// 用例名即節點名，取函數名保證報告裏的名字與代碼裏的函數是同一個詞。
		this.AddTestCase(nameof(Add_PositiveNumbers_Sum), Add_PositiveNumbers_Sum!);
		this.AddTestCase(nameof(Add_PositiveAndNegative_Sum), Add_PositiveAndNegative_Sum!);
	}

	public partial async Task<nil> Add_PositiveNumbers_Sum(obj? O){
		var T = Assert.IsTrue;
		T(Calculator.Add(5, 3) == 8, "5 + 3 應為 8");
		T(Calculator.Add(6, 4) == 10, "6 + 4 應為 10");
		return NIL;
	}

	public partial async Task<nil> Add_PositiveAndNegative_Sum(obj? O){
		var T = Assert.IsTrue;
		var Sum = Calculator.Add(5, -3);
		// 失敗訊息要帶實際值，否則只看到「不成立」還得自己重跑。
		T(Sum == 2, $"5 + (-3) 應為 2，實際 {Sum}");
		return NIL;
	}
}
