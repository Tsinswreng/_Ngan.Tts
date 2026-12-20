namespace Ngan.Tts.Core.Infra.Version;

using Tsinswreng.CsCore;
using Ngan.Tts.Core.Infra.Json;

[Doc($$"""
`proj/manifest.json` 的根：建置資訊清單。

*結構*：只有 `GeneratedAt` 與 `Product` 兩段。
相依的本地庫（`TswgLib/` 底下那些）不進這一份——它們與 NuGet 套件的地位相同，
版本由各自的倉庫管，重建清單由 TswgLib 的打包腳本另外產生。

*為什麼不叫 BuildInfo*：它描述的是「這個產品這一版」，不是「這次建置用了什麼工具鏈」。
""")]
public class DtoManifest : IAppSerializable{

	/// 清單產生時刻（本機時區，帶偏移）。
	public str GeneratedAt{get;set;} = "";

	/// 產品版本資訊；清單缺這一段時為 `null`（舊版本或手寫的清單都可能如此）。
	public DtoManifestProduct? Product{get;set;}
}
