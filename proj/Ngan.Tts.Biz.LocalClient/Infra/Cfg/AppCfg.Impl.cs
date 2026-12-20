//Impl: 聲明見 AppCfg.cs。
namespace Ngan.Tts.Biz.LocalClient.Infra.Cfg;

using Ngan.Tts.Core.Infra;
using Ngan.Tts.Client.Infra;
using Ngan.Tts.Core.Infra.Cfg;

using System.Text.Json;
using Tsinswreng.CsCfg;
using Tsinswreng.CsCfg.Json;
using Tsinswreng.CsCfg.Jsonr;
using Tsinswreng.CsJsonr;

public partial class AppCfg{

	public partial void Setup(IAppPaths AppPaths, str? RoCfgPath = null){
		// 門面的名字: 事件負載與日誌裡用它標識「這一層」
		Name = "app";
		// 配置是用戶資料，放資料目錄；目錄不存在時先建好，免得第一次存檔失敗。
		var Dir = AppPaths.GetDataDir();
		Directory.CreateDirectory(Dir);

		// 1: 出廠那份。路徑由 --cfg 指定；沒指定就用資料目錄下的默認檔名。
		//    顯式指定的檔案不存在視為部署錯誤：路徑打錯不該靜默變成空配置。
		var Explicit = !str.IsNullOrWhiteSpace(RoCfgPath);
		var RoPath = Explicit
			? Path.GetFullPath(RoCfgPath!)
			: Path.Combine(Dir, RoCfgFileName);
		if(Explicit && !File.Exists(RoPath)){
			throw new FileNotFoundException($"找不到只讀配置檔：{RoPath}", RoPath);
		}
		var Ro = OpenReader(RoPath);
		RoCfg = Ro;
		RoCfgPath = Ro.Path;

		// 2: 日常那份。位置由出廠配置的引導鍵決定, 所以必須先讀過出廠那份。
		//    相對路徑以用戶資料目錄為基準；絕對路徑照用。
		var RwRaw = Ro.Get(KeysAppCfg.RwCfgPath);
		if(str.IsNullOrWhiteSpace(RwRaw)){
			throw new InvalidOperationException(
				$"只讀配置 '{RoCfgPath}' 把 {nameof(KeysAppCfg.RwCfgPath)} 解析成空路徑。");
		}
		var RwPath = Path.IsPathRooted(RwRaw) ? Path.GetFullPath(RwRaw) : Path.Combine(Dir, RwRaw);
		var Rw = OpenAccessor(RwPath);
		RwCfg = Rw;
		RwCfgPath = Rw.Path;

		// 3: 疊起來: 只讀在前、日常在後, 寫入只落日常那份。
		//    同一個鍵兩邊都有時只讀那份贏。
		this.SetRoRw([Ro], Rw);
	}

	public static partial str? ParseRoCfgPath(IList<str> Args){
		for(var I = 0; I < Args.Count; I++){
			var Arg = Args[I];
			if(Arg == "--cfg"){
				if(I + 1 >= Args.Count){
					throw new ArgumentException("--cfg 後面需要一個配置檔路徑。");
				}
				return Args[I + 1];
			}
			if(Arg.StartsWith("--cfg=", StringComparison.Ordinal)){
				var Value = Arg["--cfg=".Length..];
				if(str.IsNullOrWhiteSpace(Value)){
					throw new ArgumentException("--cfg 後面需要一個配置檔路徑。");
				}
				return Value;
			}
		}
		return null;
	}

	private static partial JsonrFileCfgReader OpenReader(str Path){
		try{
			return new JsonrFileCfgReader(Path, RoSrcName);
		}
		catch(JsonrException Ex){
			throw new InvalidOperationException($"{Path} 第 {Ex.Line} 行第 {Ex.Col} 列：{Ex.Message}", Ex);
		}
		catch(JsonException Ex){
			throw new InvalidOperationException($"{Path}：{Ex.Message}", Ex);
		}
	}

	private static partial JsonrFileCfgAccessor OpenAccessor(str Path){
		try{
			return new JsonrFileCfgAccessor(Path, RwSrcName);
		}
		catch(JsonrException Ex){
			throw new InvalidOperationException($"{Path} 第 {Ex.Line} 行第 {Ex.Col} 列：{Ex.Message}", Ex);
		}
		catch(JsonException Ex){
			throw new InvalidOperationException($"{Path}：{Ex.Message}", Ex);
		}
	}
}
