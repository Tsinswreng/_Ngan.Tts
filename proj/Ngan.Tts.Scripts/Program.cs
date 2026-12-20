namespace Ngan.Tts.Core.Scripts;

using System.Runtime.CompilerServices;
using Tsinswreng.CsSh;
using static Tsinswreng.CsSh.ShGlobal;

/// 子命令共用的執行上下文。
/// dispatcher 統一建立並填入項目固定事實，子命令直接取用，不各自解析路徑。
public interface ISCtx{
	/// 模板倉庫根目錄，各命令以此定位 proj/ 下專案。
	public Pth RootDir{get;set;}
	/// 目標框架（TFM），與 proj/Directory.Build.props 的 TargetFramework 同步；
	/// 決定構建/發布輸出目錄名（如 net11.0），升級 TFM 時此處需同步更新。
	public str Tfm{get;set;}
	/// 命令名之後的其餘引數；各命令自行解析，dispatcher 不解釋。
	public IList<str> Args{get;set;}
}

public class SCtx:ISCtx{
	public Pth RootDir{get;set;}
	/// 默認空串，dispatcher 建立時必定覆蓋，故不允許為 null。
	public str Tfm{get;set;} = "";
	/// 預設空清單，dispatcher 建立時必定覆蓋。
	public IList<str> Args{get;set;} = [];
}

/// 模板維護腳本的命令列入口。
/// 第一個引數選擇具體腳本；腳本本身負責完整的一次性流程。
///
/// 本專案（`proj/Ngan.Tts.Core.Scripts`）下的命令一律「一命令一檔」，不拆分 `Xxx.cs` 與 `Xxx.Impl.cs`。
/// 命令的宣告、`[Doc]` 說明與實現均放在同一個檔案裡。
///
/// 理由：這些檔案是開發期維護腳本，不是業務程式碼。拆檔只增加來回跳檔的成本，
/// 並沒有換來可讀性或可測性。
///
/// 其他專案（業務、庫）仍遵守聲明與實現分離。
internal static partial class Program{
	/// 將命令列入口分派至具名腳本。
	internal static async Task Main(str[] Args){
		var Ct = default(CT);
		// Program.cs 位於 <根>/proj/Ngan.Tts.Core.Scripts；上推兩級得到倉庫根。
		var Root = FullPath(DirName(OwnPath())/"../..");

		// step 1: 建立統一的子命令上下文，所有子命令都從中取得 RootDir、Tfm。
		ISCtx Ctx = new SCtx {
			RootDir = Root,
			// 手動與 proj/Directory.Build.props 的 NetTfm 同步；升級 TFM 時兩處一起改。
			Tfm = "net11.0",
			// 首個引數是命令名，其餘交給命令自己解析。
			Args = Args.Skip(1).ToList(),
		};

		if(Args.Length == 0){
			PrintUsage();
			return;
		}

		// step 2: 依首個引數分派；新命令在此與 PrintUsage 各加一行。
		try{
			await Dispatch(Ctx, Ct, Args[0]);
		}catch(Exception Ex){
			// 發版類命令的失敗多數是「哪個倉庫髒了」這種已知情況，
			// 直接把訊息印出來即可；堆疊留給偵錯，不佔畫面。
			Console.Error.WriteLine(Ex.Message);
			Environment.ExitCode = 1;
		}
	}

	/// 依命令名分派；與 Main 分開，讓 Main 只負責建立上下文與錯誤顯示。
	private static async Task Dispatch(ISCtx Ctx, CT Ct, str Name){
		switch(Name){
			case nameof(Test):
				await Test.Main(Ctx, Ct);
				break;
			case nameof(TestAotWin):
				await TestAotWin.Main(Ctx, Ct);
				break;
			case nameof(GenAppJsonCtx):
				await GenAppJsonCtx.Main(Ctx, Ct);
				break;
			case nameof(StampBuildInfo):
				await StampBuildInfo.Main(Ctx, Ct);
				break;
			case nameof(Pack):
				await Pack.Main(Ctx, Ct);
				break;
			case nameof(Upload):
				await Upload.Main(Ctx, Ct);
				break;
			case nameof(RunWin):
				await RunWin.Main(Ctx, Ct);
				break;
			case nameof(RunBrowser):
				await RunBrowser.Main(Ctx, Ct);
				break;
			default:
				throw new ArgumentException($"Unknown Ngan.Tts.Core script: {Name}.");
		}
	}

	/// 列出可由 dotnet run -- <entry> 呼叫的腳本名稱。
	private static void PrintUsage(){
		Console.Error.WriteLine("Usage: dotnet run --project proj/Ngan.Tts.Core.Scripts -- <entry>");
		Console.Error.WriteLine("Entries: Test, TestAotWin, GenAppJsonCtx, StampBuildInfo, Pack, Upload, RunWin, RunBrowser");
		Console.Error.WriteLine("GenAppJsonCtx：改過 DTO／實體／強類型 Id 之後跑一次，重寫 Tsinswreng.SrcGen/Ngan.Tts.Core.Gen.g.cs。");
		Console.Error.WriteLine("StampBuildInfo [--sem-ver <版本>]：寫出 proj/manifest.json（版本、序號、提交、分支、生成時刻），並同步 Android 的 versionCode／versionName。");
		Console.Error.WriteLine("Pack [目標...]：本地建置並把產物集中到 dist/<序號>-<版本>/，不上傳。目標可給 win、linux、android；不給就只出源碼包。");
		Console.Error.WriteLine("Upload：讀 dist 目錄裡的 release.json 並上傳到 GitHub Release；--dry-run 只印命令。");
		Console.Error.WriteLine("RunWin：啟動 Windows 桌面 GUI。");
		Console.Error.WriteLine("RunBrowser：啟動瀏覽器端 Web UI（其餘引數轉給 dotnet run）。");
	}

	/// 讓編譯器提供腳本源文件路徑，故腳本不依賴啟動時的當前目錄。
	private static str OwnPath([CallerFilePath] str CallerPath = ""){
		return CallerPath;
	}
}