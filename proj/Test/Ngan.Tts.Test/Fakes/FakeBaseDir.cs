namespace Ngan.Tts.Test.Fakes;

using Ngan.Tts.Core.Infra;

[Doc($$"""
假應用路徑：回一個固定的目錄，讓「空輸出目錄解析成預設位置」這條分支可以斷言。

*為何兩個目錄同一個值*：本套用例只關心「拼出來的絕對路徑落在給定的根底下」，
程式根與用戶資料目錄是不是同一個地方不影響那些斷言；設成同一個值讓斷言不必分心。
""")]
public class FakeBaseDir(str Dir) : IAppPaths{

	[Doc("假目錄本體。")]
	public str Dir{get;} = Dir;

	[Doc("程式根目錄：回傳假目錄。")]
	public str GetBaseDir(){
		return Dir;
	}

	[Doc("用戶資料目錄：回傳假目錄。")]
	public str GetDataDir(){
		return Dir;
	}
}
