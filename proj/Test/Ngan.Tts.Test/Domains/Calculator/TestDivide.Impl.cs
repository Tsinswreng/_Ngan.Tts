using Tsinswreng.CsTreeTest;

namespace Ngan.Tts.Test.Domains.Calculator;

// 實現文件：只放 RegisterTryIntDivide 與其用例的實現，聲明見 TestDivide.cs。

public partial class TestCalculator{
	public partial void RegisterTryIntDivide(){
		this.AddTestCase(nameof(TryIntDivide_Divisible_ReturnsQuotient), TryIntDivide_Divisible_ReturnsQuotient!);
		this.AddTestCase(nameof(TryIntDivide_ZeroDivisor_ReturnsFalse), TryIntDivide_ZeroDivisor_ReturnsFalse!);
	}

	public partial async Task<nil> TryIntDivide_Divisible_ReturnsQuotient(obj? O){
		var T = Assert.IsTrue;
		T(Calculator.TryIntDivide(20, 4, out var Quotient), "20 / 4 應返回真");
		// 商同時驗，否則「返回真」但商錯了也測不出來。
		T(Quotient == 5, $"20 / 4 的商應為 5，實際 {Quotient}");
		return NIL;
	}

	public partial async Task<nil> TryIntDivide_ZeroDivisor_ReturnsFalse(obj? O){
		var T = Assert.IsTrue;
		// 返回假時 out 參數的值不在契約內，故用丟棄符，不拿它作斷言。
		T(!Calculator.TryIntDivide(20, 0, out _), "除數為零應返回假");
		return NIL;
	}
}
