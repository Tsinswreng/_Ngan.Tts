#import "@preview/tsinswreng-auto-heading:0.1.0": auto-heading
#let H = auto-heading

#H[模板用法][

```sh
dotnet run Init.cs <NewProjectName>
```

Init.cs 會一次完成：

- 把 Ngan.Tts 換成 <NewProjectName>（命名空間與專案名，含目錄/檔案/sln）
- 刪除模板自帶的 .git
- 重新 git init

維護腳本

proj/Ngan.Tts.Scripts 是模板附帶的維護腳本項目：

- dispatcher：`Program.cs` 依首個引數分派到各命令
- 上下文：dispatcher 統一建立 `ISCtx`（`RootDir`、`Tfm`）傳給子命令
- 命令直接跑 `Ngan.Tts.Test` 專案，不依賴專案名

已內建命令

- `Test`：以 `dotnet run` 直接運行 Ngan.Tts.Test（非 AOT 的快速驗證）
- `TestAotWin`：以 win-x64 NativeAOT 發布 Ngan.Tts.Test 後運行發布物
- `GenAppJsonCtx`：掃描 `IAppSerializable` 的實現者，重寫
  `proj/Ngan.Tts/Tsinswreng.SrcGen/Ngan.Tts.Gen.g.cs`（見「JSON 序列化與源碼生成」章）。
  改了 DTO／實體／強類型 Id 之後手動跑一次。
- `StampBuildInfo [--sem-ver <版本>]`：寫出 `proj/manifest.json`（版本、序號、提交、分支、生成時刻），並同步 Android 的 versionCode／versionName。
- `Pack [目標...]`：本地建置並把產物集中到 `dist/<序號>-<版本>/`，不上傳；目標可給 `win`、`linux`、`android`，不給就只出源碼包。
- `Upload`：讀 `dist` 目錄裡的 `release.json` 並上傳到 GitHub Release；`--dry-run` 只印命令。
- `RunWin`：啟動 Windows 端桌面 GUI（`dotnet run`，不接受參數）。

用法（在模板根目錄）：
```sh
dotnet run --project proj/Ngan.Tts.Scripts/Ngan.Tts.Scripts.csproj -- Test
dotnet run --project proj/Ngan.Tts.Scripts/Ngan.Tts.Scripts.csproj -- TestAotWin
dotnet run --project proj/Ngan.Tts.Scripts/Ngan.Tts.Scripts.csproj -- GenAppJsonCtx
dotnet run --project proj/Ngan.Tts.Scripts/Ngan.Tts.Scripts.csproj -- StampBuildInfo --sem-ver 0.1.1
dotnet run --project proj/Ngan.Tts.Scripts/Ngan.Tts.Scripts.csproj -- Pack win
dotnet run --project proj/Ngan.Tts.Scripts/Ngan.Tts.Scripts.csproj -- Upload --dry-run
dotnet run --project proj/Ngan.Tts.Scripts/Ngan.Tts.Scripts.csproj -- RunWin
```

在 Scripts 專案內新增命令時：

- 新增 `Xxx.cs`（一命令一檔，宣告與實現不分離）
- 在 `Program.cs` 的 switch 與 PrintUsage 中加入分派


]

#H[發版][
	發版相關的設計與取捨見 `_Note/_Doc/VerCtrl.typ`；本節只說怎麼用。



	#H[兩個概念][
		+ *版本定位*：`proj/manifest.json` 記這一版從哪來——遠端位址、分支、提交、提交時刻、是否 Dirty，
		外加生成時刻。清單進版控，建置時以嵌入資源編進程式，執行期讀得到。
		+ *產品語義版本*：清單裡的 `SemVer`，例如 `0.1.0`，由人指定。
		另有 `VerSeq`：從 1 起、只在語義版本變更時加一，供 Android 的 `versionCode` 用。

		兩者分開：語義版本不變時程式碼也可以變；重建時以清單裡的提交為準。
	]

	#H[清單格式][
		根目錄只有兩段：`GeneratedAt` 與 `Product`。
		```json
		{
		  "GeneratedAt": "2026-12-08T20:58:32+08:00",
		  "Product": {
		    "SemVer": "0.1.0",
		    "VerSeq": 1,
		    "GitUrl": "https://github.com/Tsinswreng/Ngan.Tts_App",
		    "Branch": "master",
		    "Commit": "de8b6ca...",
		    "CommittedAt": "2026-11-29T20:31:55+08:00"
		  }
		}
		```
		`Tag` 與 `Dirty` 只在有值時出現；`Dirty` 為真表示「無法只靠提交還原這一版」。
		`GeneratedAt` 一律帶時區；零時區寫 `Z`；沒有毫秒時不補 `.000`。
	]

	#H[怎麼發一版][
		+ 定版本：`StampBuildInfo --sem-ver 0.1.1`。
		它寫清單，並把 Android 的 `ApplicationVersion`（序號）與 `ApplicationDisplayVersion`（語義版本）一起改掉。
		+ 提交並推送這些改動。
		+ 再跑一次 `StampBuildInfo`（不帶參數）：這次清單記下剛推送的提交，`Dirty` 應為假。
		+ 再提交一次清單。清單記的提交會比含清單的提交早一個，這是預期的。
		+ 跑 `Pack win android`：產物集中在 `dist/<序號>-<版本>/`。
		+ 跑 `Upload --dry-run` 看命令，確認後去掉 `--dry-run` 上傳。
	]

	#H[產物目錄][
		```
		dist/0001-0.1.0/
		  <產品名>-0001-0.1.0-win-x64.tar.gz
		  <產品名>-0001-0.1.0-android.apk
		  <產品名>-0001-0.1.0-src.tar.gz
		  manifest.json
		  release.json
		```
		源碼包不分目標，每次都出；目標參數只決定要不要建那幾個平臺的包。
		沒有指定目標就只出源碼包與清單。
	]

	#H[源碼包裡是什麼][
		解開後：
		```
		<產品名>/
		manifest.json          產品自己的版本清單（原封不動）
		TswgLib/<庫目錄>/
		TswgLib/manifest.json  重建清單（各倉的提交）
		```
		只有被 git 追蹤的文件，沒有任何 `.git`。
		重建時照着 `TswgLib/manifest.json` 逐倉切到指定提交即可；版本號看包根那份。
	]

	#H[TswgLib 管理腳本][
		位置由 `proj/TswgLibs.props` 的 `TswgLibsDir` 決定，不在本倉庫裡；產品側只負責轉發。
		子命令：
		+ `check`：逐個庫倉檢查有沒有遠端分支、未提交改動、未推送的提交。
		+ `ver-info [--out <檔案>]`：只寫 TswgLib 的版本清單；不給 `--out` 時印到 stdout。
		+ `archive --out <目錄>`：輸出 TswgLib 的源碼文件夾（不壓縮）。
		+ `bundle --product <產品根> --out <目錄> [--product-manifest <檔案>] [--skip-check]`：
		合成帶產品代碼的完整 tar.gz 與清單。
		+ `submod pull [--dry-run] [--stage]`：補 `.gitmodules`、初始化缺的倉庫、pull 既有倉庫。
		+ `submod add <目錄> [--dry-run] [--no-stage] [--allow-unpushed]`：
		把 TswgLib 第一層既有的 git 倉庫註冊成子模塊。
	]
]


#H[設計說明][
項目一般分成 庫項目 和 業務項目 兩種。
庫項目沒甚麼好說的。
這裏主要說 業務項目

#H[依賴注入][
	#H[全局依賴注入源][
		必須要有一個全局的類 叫 Di。
		見#link("Ngan.Tts/proj/Ngan.Tts.Core/Di.cs")。
		`Di.SvcProvider`即整個項目最源頭的服務提供源。
		設計的理由:
		- 作爲全局的統一`SvcProvider`源
		- 方便在[不方便構造函數注入]的場合使用`Di.GetRSvc<>()`獲取依賴, 寫法簡便
	]

	#H[依賴注入裝配][
		依賴注入裝配統一寫到一處
		
		例:
```cs
namespace Ngan.Tts.Ui;

public static class DiUi{
	public static IServiceCollection SetupUi(
		this IServiceCollection z
	){
		z.AddTransient<VmAddWord>();
		z.AddTransient<VmLearnWords>();
		z.AddTransient<VmLoginRegister>();
		...
	}
}
```
每個需要配DI的程序集都寫。
如 是`Ngan.Tts.Windows`就定義`DiWindows`

		本模板的對應:
		+ `Ngan.Tts`（共享層）→ `DiCore.SetupCore`（I18n 門面、型別元資料）
		+ `Ngan.Tts.Server` → `DiServer.SetupServer`（ORM、倉儲、用戶領域服務）
		+ `Ngan.Tts.Ui` → `DiUi.SetupUi`（內部先呼叫 `SetupCore`）
		+ 四個宿主 → `DiWindows`／`DiLinux`／`DiAndroid`／`DiBrowser`，各自 `SetupXxx`；
		入口的 `MkServices` 只剩「`new ServiceCollection()` ＋ `Svc.SetupXxx()` ＋ `BuildServiceProvider()`」

		寫法就是傳統的 `this IServiceCollection z` 擴展方法, 不是 `extension(...)` 塊;
		回傳同一個集合以便串接。
	]
]

#H[日誌][
	在每個項目中定義一個`AppLog`作爲日誌門面
	```cs
	public class AppLog:DelegatingLogger {
		public static AppLog Inst => field??=new AppLog();
	}
	```
	其中`DelegatingLogger`是`ILogger`子類型,
	來自`Tsinswreng.CsLog`
	在程序入口處爲`AppLog.Inst`初始化。
	然後`AddSingleton<ILogger>(AppLog.Inst)`,
	方便依賴注入時就注入ILogger,
	不方便依賴注入時就直接調用全局可用的`AppLog.Inst`。
	優先用便攜的擴展方法 在`AppLogExtn`中,
	不用每次都`.Inst`。

	各宿主的內層實現:
	+ Windows: `MkrLoggerFile.ConsoleEtFile`
	（主控台 ＋ 檔案雙寫，位於 Biz 層，服務端也可用。桌面是 WinExe, 雙擊啟動時沒有終端,
	故從終端跑能當場看到、雙擊啟動則留下 `Data/logs/<應用名>.log` 事後查。
	參照 `Ngan.Dict` 的 Console ＋ File 雙 sink; 本模板不引入 Serilog,
	用 `AddConsole()` ＋ 自製 `FileLoggerProvider` 達到同樣效果）
	+ Android: `AndroidLogger`（logcat, 固定 tag 便於單獨過濾）
	+ Linux／Browser: `MkrLogger.Console`（標準輸出; WASM 下 stdout 被導向開發者工具）

	共用基礎依賴（CsSql／CsKeyNode／CsErr／CsI18n／CsRefl／CsU128Id）與強類型 Id 的
	源生成器、模板, 一律寫在 `proj/Directory.Build.props`, 各 csproj 不再重複聲明。
]

#H[配置][
	客戶端配置是兩份檔案疊起來的：只讀一份在前，可寫一份在後。
	同一個鍵兩邊都有時，只讀那份贏。

	#H[只讀配置][
		由啟動參數指定：

		```sh
		Ngan.Tts.Windows.exe --cfg D:/cfg/app.json
		```

		沒給 `--cfg` 時，用用戶資料目錄（`Data/`）下的 `App.json`。
		顯式給了路徑但檔案不存在，啟動直接失敗；那通常是把路徑打錯了，不該靜默變成空配置。

		檔案內容是 jsonr，副檔名仍是 `.json`。
		所以可以寫 `//` 註釋，也可以把多行文本寫成 raw string 而不必轉義。
	]

	#H[可寫配置][
		位置由只讀配置裡的 `RwCfgPath` 決定，預設是 `Data/App.Rw.json`。
		相對路徑以用戶資料目錄（`Data/`）為基準；絕對路徑照用。

		```json
		{
		  // 相對用戶資料目錄
		  "RwCfgPath": "App.Rw.json",
		  "Lang": "zh-Hant"
		}
		```

		程式保存配置時只寫這一份，不會動只讀那份；
		寫出時會把 JSON 轉回 jsonr，多行文本仍然不需要轉義。
	]

	#H[啟動參數][
		桌面兩頭（Windows、Linux）認 `--cfg <路徑>` 與 `--cfg=<路徑>` 兩種寫法。
		Android 沒有命令列，走預設位置；Browser 沒有檔案系統。
	]
]


#H[異常與標籤約定][
	用 `Tsinswreng.CsErr`庫。
	參見
	- KeysErr
	- AppErrTags

	+ 默認＝公開可見的業務異常：`ErrNode.Mk` 造出的鍵不帶標籤，前端會翻成文案給用戶看
	+ 只有「不可示人」的情況才自己加 `AppErrTags.Private`／`AppErrTags.SysErr`；
	`GlobalErrHandler` 會把帶這兩個標籤的錯換成 `Error/Common/UnknownErr`，詳情只進日誌
	+ 新增錯誤鍵分組時，父節點要用 `ErrRoot.Node`，*不要*用 `KeysErr._Root`：
	分組類初始化時讀外層類的成員會觸發外層類初始化，而外層類初始化又要讀 `KeysErr.All`（內含分組成員），
	CLR 不允許重入，`All` 就會永久帶着 null。根搬到獨立類型 `ErrRoot` 就是為了斷開這個環
]

#H[界面文案與譯文][
	待完善
]

#H[基本存儲區路徑][
	對于[不運行在瀏覽器環境中]的程序,
	要爲應用程式所在目錄與用戶資料目錄做抽像:
	#link("Ngan.Tts/proj/Ngan.Tts.Core/Infra/IAppPaths.cs")

	`GetBaseDir()` 是程式檔案所在目錄；`GetDataDir()` 是其中的 `Data/`，
	用戶配置、日誌等可寫資料放在後者。語言包是程式資源，仍在 `GetBaseDir()` 下。

	實現參考:
	+ 桌面（可執行檔所在目錄）:
	#link("Ngan.Tts/proj/Ngan.Tts.Biz.LocalClient/Infra/AppPathsDirBase.cs")
	+ Android（應用的外部私有目錄）:
	#link("Ngan.Tts/proj/Avalonia/Ngan.Tts.Android/AppPathsAndroidExternalFilesDir.cs")
	+ Browser（沒有檔案系統）: 不使用 `IAppPaths`，也不註冊任何實現。

	非 Browser 的三個入口都要在建立容器時把自己那一份註冊進容器；
	Browser 只註冊 `IServerUrl` 等它真正需要的契約。
]

#H[基 遠端Api Url][
```cs
public partial interface IServerUrl {
	public str GetBaseUrl();
}
```
見#link("Ngan.Tts/proj/Ngan.Tts.Client/Infra/IServerUrl.cs")。
它與 `IAppPaths` 無關；本地客戶端用 `DfltBaseUrl`，Browser 宿主用 `BrowserBaseUrl`。
]

#H[JSON 序列化與源碼生成][
	`Infra/Json/AppJson.cs`
	+ 可序列化標記：`proj/Ngan.Tts/Common/Json/IAppSerializable.cs`
	實現它 ＝ 這個型別要能被 JSON 源生成器認識。打在公共介面上（`IPoBase`、`IIdUInt128`）比逐個類打更省。
	+ 生成：`proj/Ngan.Tts.Scripts` 的 `GenAppJsonCtx`——用 Roslyn（MSBuildWorkspace）載入
	`proj/Ngan.Tts/Ngan.Tts.csproj`，掃標記接口的實現者，產出
	`proj/Ngan.Tts/Tsinswreng.SrcGen/Ngan.Tts.Gen.g.cs`（`[JsonSerializable]` ＋ 轉換器清單）。
	+ 執行期：`AppJsonCtx`（選項 ＋ 轉換器掛載）、`AppJson`（靜態門面，`AppJson.Inst`）、
	
	#H[怎麼用][
		+ 需要序列化／反序列化：注入 `IJsonSerializer`（`DiCore.SetupCore` 已註冊），
		拿不到注入的場合用 `AppJson.Inst`；兩者是*同一個實例*。
		+ 加了新的 DTO／實體／強類型 Id：先讓它實現 `IAppSerializable`（或掛到已打標記的介面上），
		再跑一次生成器：
		`dotnet run --project proj/Ngan.Tts.Scripts -- GenAppJsonCtx`
	]
 
	#H[兩個踩過的坑][
		+ *靜態初始化順序*：`AppJsonCtx.WireOptions` 不能寫成靜態字段初始化器去讀
		`AppJsonCtx.Default`——生成檔裡的 `Default` 可能還沒初始化，拿到 null 後
		`TypeInfoResolver` 就靜默變 null，JIT 下一切正常（退回反射）、AOT 下才炸。
		現寫法 `=> field ??=` 延遲到第一次使用，並在建構期檢查 resolver 非 null、否則直接拋。
		+ *STJ 有兩份選項表面*：生成期的 `[JsonSourceGenerationOptions]`（在生成檔裡）與
		運行期的 `WireOptions` 是兩份獨立配置，兩邊不一致時同一個型別走不同路徑會寫出不同結果。
		改一處就要同改另一處，生成檔裡那段註釋也寫了同樣的提醒。
	]
]


	#H[全局可用符號][
	確保以下符號不需要額外引用其他命名空間就能直接使用:
	- `Di`
	- `AppLog`
	- `Todo`
	- `KeysErr`
	要麼就置于根命名空間的直接子層(在本項目中即`Ngan.Tts`),
	要麼就用`global using`實現。
	目前 `Tsinswreng.CsErr` 走全域 using（`proj/TypeAlias.cs` 與 `Frontend/GlobalUsing.cs`），故拋錯處只寫 `KeysErr.X.ToErr(...)` 即可。
]
]
