namespace Ngan.Tts.Core.Infra;

public interface IAppPaths{

	[Doc(@$"
	表示應用程式所在位置的根目錄（程式檔案，不是用戶資料）。
	適用于非 Browser 之客戶端。
	在 Windows 上為執行檔所在目錄（實現為 `AppContext.BaseDirectory`）
	在 Android 上實現為
	`global::Android.App.Application.Context.GetExternalFilesDir(null).AbsolutePath`
	")]
	public str GetBaseDir();

	[Doc($"""
	用戶數據目錄，
	不包含程式。
	默認爲 {nameof(GetBaseDir)} 下的 `{nameof(IAppPathsExtn.DataDirName)}`。
	""")]
	public str GetDataDir();
}

public static class IAppPathsExtn{

	[Doc("用戶數據目錄在 GetBaseDir() 下的目錄名。")]
	public const str DataDirName = "Data";

	[Doc($$"""
	把相對路徑段拼到程式根目錄（{{nameof(IAppPaths.GetBaseDir)}}）下。
	#Prm[{{nameof(Segs)}}][相對路徑的每一段。]
	#Rtn[拼好的路徑。]
	""")]
	public static str CombineBase(
		this IAppPaths z
		,params IList<str> Segs
	){
		return Path.Combine([z.GetBaseDir(), ..Segs]);
	}

	[Doc($$"""
	把相對路徑段拼到用戶資料目錄（{{nameof(IAppPaths.GetDataDir)}}）下。
	#Prm[{{nameof(Segs)}}][相對路徑的每一段。]
	#Rtn[拼好的路徑。]
	""")]
	public static str CombineData(
		this IAppPaths z
		,params IList<str> Segs
	){
		return Path.Combine([z.GetDataDir(), ..Segs]);
	}
}
