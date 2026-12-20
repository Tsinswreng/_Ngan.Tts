using Tsinswreng.CsTreeTest;

namespace Ngan.Tts.Test.Domains.Calculator;

[Doc($$"""
本文件只測 `{{nameof(ICalculator.TryIntDivide)}}` 這一個被測函數，且只有聲明；
實現見 `TestDivide.Impl.cs`。
""")]
public partial class TestCalculator{
	[Doc("""
	把本分片的用例掛到測試類的節點上。
	""")]
	public partial void RegisterTryIntDivide();

	[Doc("""
	能整除時返回真，並以商作結果。
	""")]
	public partial Task<nil> TryIntDivide_Divisible_ReturnsQuotient(obj? O);

	[Doc("""
	除數為零時返回假。
	""")]
	public partial Task<nil> TryIntDivide_ZeroDivisor_ReturnsFalse(obj? O);
}
