namespace Ngan.Tts.Core.Infra.Version;

using System.Text.Json;
using Tsinswreng.CsCore;
using Ngan.Tts.Core.Infra.Json;

/// `ToolBuildInfo` 的流程實現。
public static partial class ToolBuildInfo{

	/// 資源名稱。*刻意不帶組件名前綴*：`LogicalName` 在建置時就指定成這個名字，
	/// 故換組件名、搬專案都不會讓它對不上。
	const str ResourceName = "manifest.json";

	/// 只解析一次：這份清單在程式生命週期內不會變。
	static readonly Lazy<DtoManifest> Cached = new(Mk, LazyThreadSafetyMode.ExecutionAndPublication);

	public static partial DtoManifest Get(){
		return Cached.Value;
	}

	public static partial DtoManifestProduct GetProduct(){
		return Get().Product ?? new DtoManifestProduct();
	}

	/// 讀資源並反序列化。*任何失敗都吞掉*：版本資訊只是顯示用，
	/// 不該讓「清單沒嵌好」把整個程式拖垮；失敗會留一條警告日誌，方便追。
	static DtoManifest Mk(){
		try{
			using var Stream = typeof(ToolBuildInfo).Assembly.GetManifestResourceStream(ResourceName);
			if(Stream is null){
				AppLog.Warn($"找不到內嵌資源 {ResourceName}；版本資訊將為空。");
				return new DtoManifest();
			}
			using var Reader = new StreamReader(Stream, System.Text.Encoding.UTF8);
			var Text = Reader.ReadToEnd();
			return AppJson.Inst.Deserialize<DtoManifest>(Text) ?? new DtoManifest();
		}catch(Exception Ex){
			AppLog.Warn($"讀取版本清單失敗：{Ex.Message}");
			return new DtoManifest();
		}
	}
}
