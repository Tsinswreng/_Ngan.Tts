namespace Ngan.Tts.Biz.Infra.Log;

using Microsoft.Extensions.Logging;

[Doc($$"""
本應用專用的日誌器製造器：重要日誌到主控台、全部日誌到檔案。

*為何不是模板的 `MkrLoggerFile.ConsoleEtFile`*：那一個是「兩邊都收全部日誌」，
而本工具是邊打字邊聽的常駐程式——HTTP 細節、重試、解碼退讓全灌到主控台，
真正想看的「上屏詞／成句／譯文」就被擠掉了。故這裡用 {{nameof(TieredLogger)}} 分流。

*為何放在 Biz 而不是 Core*：它要用 {{nameof(FileLogger)}}，而那個會碰檔案系統；
Core 必須保持完全平臺無關。

*檔案那一路延遲解析路徑*：{{nameof(FileLogger)}} 在第一次寫入時才向容器取 `IAppPaths`，
因為日誌出口必須早於容器建立（否則「建容器失敗」這件事本身沒有痕跡）。
""")]
public static class MkrLoggerTiered {

	[Doc($$"""
	造「重要→主控台、全部→檔案」的分流日誌器。
	#Prm[{{nameof(Category)}}][分類名；同時決定主控台前綴與檔案名（`logs/<分類名>.log`）。]
	#Rtn[可直接當 {{nameof(Ngan.Tts.Core.AppLog)}}.Inst 內層實現的日誌器。]
	""")]
	public static ILogger TieredEtFile(str Category) {
		// 1: 主控台那一路只收重要事件；顏色與排版由它自己決定。
		var Console = new ConsoleLogger { Category = Category };
		// 2: 檔案那一路收全部；檔名帶分類名，一臺機器上跑兩個工具也分得開。
		var File = new FileLogger { FileName = Category + ".log" };
		return new TieredLogger(Console, File);
	}
}
