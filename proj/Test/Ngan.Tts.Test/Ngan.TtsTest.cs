using Ngan.Tts.Test.Domains.Calculator;
using Ngan.Tts.Test.Domains.Cfg;
using Ngan.Tts.Test.Domains.Pipeline;
using Ngan.Tts.Test.Domains.Seg;
using Ngan.Tts.Test.Domains.Translate;
using Ngan.Tts.Test.Domains.Tts;
using Ngan.Tts.Test.Domains.Typing;
using Tsinswreng.CsTreeTest;

namespace Ngan.Tts.Test;

[Doc($$"""
本程序集對外的入口：只產出測試樹，不執行測試。

執行入口在 `{{nameof(Program)}}`。
""")]
public static class TtsTest{
	[Doc("""
	建出本程序集的整棵測試樹。

	#Rtn[測試樹的根節點；只建樹，不跑用例]
	""")]
	public static ITestNode MkTree(){
		var Tester = new TtsTester();
		// 根節點名取程序集名，被上層收編時才不會與上層的根重名。
		Tester.TestNode = new TestNode{
			UniqName = "Ngan.Tts.Test",
		};
		// 先把各測試類掛完，再標記已初始化。
		Tester.Init();
		// 根節點由本方法手工建立，框架不會代為設置這個旗標。
		Tester.Inited = true;
		return Tester.TestNode;
	}
}

[Doc("""
本程序集的組裝器：只掛測試類，不寫用例。

一個被測類配一個測試類，用例寫在各自的測試類裏。
""")]
public class TtsTester : Tester{
	[Doc("""
	把本程序集要跑的各測試類掛到根節點下。
	""")]
	public override void Init(){
		// 模板自帶的示例用例：保留，當作「框架還能跑」的煙霧測試。
		this.AddTester<TestCalculator>();

		// 配置：鍵映射、樣例覆蓋率。
		this.AddTester<TestCfg>();

		// 成句、翻譯、合成、編排。
		this.AddTester<TestSentenceBuffer>();
		this.AddTester<TestLlmAnswer>();
		this.AddTester<TestLlmPrompts>();
		this.AddTester<TestFallbackTts>();
		this.AddTester<TestAudioPlaylist>();
		this.AddTester<TestSentenceFanout>();
		this.AddTester<TestTtsPipeline>();
		this.AddTester<TestFastLlmTranslator>();
		this.AddTester<TestFileTypingListener>();
	}
}
