//Impl: 聲明見 ServerCfg.cs。
namespace Ngan.Tts.Biz.Server.Infra.Cfg;

using Ngan.Tts.Core.Infra;
using Tsinswreng.CsCfg;
using Tsinswreng.CsCfg.Json;

public partial class ServerCfg{

	public partial void Setup(IAppPaths AppPaths){
		// 門面的名字: 事件負載與日誌裡用它標識「這一層」
		Name = "server";

		// 配置檔放用戶資料目錄；目錄不存在時先建好，讓運維有地方放 ServerCfg.jsonc。
		var Dir = AppPaths.GetDataDir();
		Directory.CreateDirectory(Dir);

		// 檔案源自己負責開關檔與「建構時先讀一次」; 檔案不存在就當空源,
		// 服務端的默認值都寫在鍵上, 沒有配置檔也能起來
		var One = new JsonFileCfgReader(Path.Combine(Dir, CfgFileName), SrcName);
		Cfg = One;
		CfgPath = One.Path;

		// 單源。沒有可寫源, 所以寫入與保存都是 no-op
		SetSrcs([One]);
	}

	public partial str PgConnStr(){
		// 逐項取值而不是拼一條寫死的字符串: 每一項都能被配置檔案單獨覆寫,
		// 缺失時各自退回鍵上宣告的默認值。
		return $"""
			Host={this.Get(KeysServerCfg.Pg.Host)}
			;Port={this.Get(KeysServerCfg.Pg.Port)}
			;Database={this.Get(KeysServerCfg.Pg.Database)}
			;Username={this.Get(KeysServerCfg.Pg.UserId)}
			;Password={this.Get(KeysServerCfg.Pg.Password)}
			""";
	}
}
