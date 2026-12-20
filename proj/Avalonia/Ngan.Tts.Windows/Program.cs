namespace Ngan.Tts.Windows;

using Tsinswreng.CsCore;

[Doc($$"""
Windows 入口層的可執行入口。

*為何入口在本專案*：各平臺的啟動方式本質不同，而「本進程是命令列常駐工具」
這件事是 Windows 這一頭的決定。專案本身是 Avalonia 應用模板的 Windows 頭
（介面層 `Ngan.Tts.Ui` 原樣留著，日後要開設定視窗時直接接上），
但 `OutputType` 刻意是 `Exe` 而不是 `WinExe`：它是命令列工具，
要留在終端裡跑、要看得到主控台輸出、要能被 `Ctrl+C` 打斷。

*本類只有五步*：確保配置存在 → 接配置源 → 建容器 → 跑流水線 → 退出碼。
業務邏輯一行都不放這裡：那些屬於 `Ngan.Tts.Biz` 與 {{nameof(DiWindows)}}。

*為何沒有 `Microsoft.Extensions.Hosting`*：本進程只有一條流水線、一個容器，
Hosting 帶來的是「多個背景服務、優雅停止、配置熱重載、DI 作用域」這些機制；
為了它的規矩（例如不能在 StartAsync 裡阻塞）多寫一層殼並不划算。
一條 `RunAsync(CT)` 就是全部的生命週期。
""")]
public static partial class Program{

	[Doc($$"""
	進程入口。
	#Prm[{{nameof(Args)}}][命令列參數；`--cfg <路徑>` 指定出廠配置檔，其餘忽略。]
	#Rtn[退出碼：0＝正常；1＝配置或啟動失敗；2＝非 Windows。]
	""")]
	public static partial i32 Main(str[] Args);

	[Doc($$"""
	組裝依賴注入容器。
	*必須在取出任何服務之前*完成並交給 {{nameof(Di)}}，否則日誌的延遲路徑解析取不到儲存區。
	#Rtn[建好的服務提供源。]
	""")]
	internal static partial IServiceProvider MkServices();

	[Doc($$"""
	真正的異步入口：建容器、跑流水線、把失敗翻譯成一句人話。
	#Prm[{{nameof(Ro)}}][出廠配置檔路徑；null 表示用用戶資料目錄下的默認檔名。]
	#Rtn[退出碼。]
	""")]
	internal static partial Task<i32> RunAsync(str? Ro);

	[Doc($$"""
	把異常印成使用者看得懂的一行。
	*為何要分「可示人」與「不可示人」*：標了 {{nameof(AppErrTags.SysErr)}}／{{nameof(AppErrTags.Private)}}
	的錯，訊息裡是內部細節（路徑、堆棧、HTTP 原文），只留給日誌；畫面上只說「請看日誌」。
	#Prm[{{nameof(Ex)}}][捕獲到的異常。]
	""")]
	internal static partial void PrintErr(Exception Ex);
}
