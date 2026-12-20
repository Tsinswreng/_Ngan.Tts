using Tsinswreng.CsTreeTest;

namespace Ngan.Tts.Test.Domains.Calculator;

[Doc($$"""
本文件只測 `{{nameof(ICalculator.Add)}}` 這一個被測函數，且只有聲明；
實現見 `TestAdd.Impl.cs`。
""")]
public partial class TestCalculator{
	[Doc("""
	把本分片的用例掛到測試類的節點上。
	""")]
	public partial void RegisterAdd();

	[Doc("""
	兩個正數相加要等於兩者之和。
	""")]
	public partial Task<nil> Add_PositiveNumbers_Sum(obj? O);

	[Doc("""
	正數與負數相加要和為一個正數。
	""")]
	public partial Task<nil> Add_PositiveAndNegative_Sum(obj? O);
}
