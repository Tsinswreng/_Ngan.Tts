namespace Ngan.Tts.Biz.LocalClient;

using Microsoft.Extensions.DependencyInjection;
using Ngan.Tts.Biz.LocalClient.Infra;
using Ngan.Tts.Biz.LocalClient.Infra.Cfg;
using Ngan.Tts.Client.Infra;
using Ngan.Tts.Core.Infra.Cfg;
using Ngan.Tts.Core.Infra;
using Tsinswreng.CsCfg;
using Tsinswreng.CsCore;

[Doc($$"""
本地客戶端的依賴注入裝配。

*為何配置與服務端基地址不在 Ui*：檔案配置源與 {{nameof(IServerUrl)}} 的實現都是
本地客戶端才有的設施。Browser 沒有檔案系統，不應該被迫註冊一個假的
{{nameof(IAppPaths)}}、也不應該認識 {{nameof(AppCfg)}} 這類本地客戶端具象。

*前置條件*：宿主必須先呼叫 {{nameof(AppCfg)}}.Inst.Setup(...) 接好配置源，
再呼叫本方法把配置門面與基地址註冊進容器。
""")]
public static class DiLocalClient {

	[Doc($$"""
	註冊本地客戶端的配置門面與服務端基地址。
	#Rtn[同一個 {{nameof(IServiceCollection)}}，便於串接。]
	""")]
	public static IServiceCollection SetupLocalClient(this IServiceCollection z) {
		// 1: 配置門面。三個介面寬度都指向同一個 AppCfg.Inst。
		z.SetupCfg(AppCfg.Inst);

		// 2: 服務端基地址。配置裡寫了就聽配置；沒寫就沿用 DfltBaseUrl 的內建預設。
		var BaseUrl = AppCfg.Inst.Get(KeysAppCfg.ServerBaseUrl);
		if (!str.IsNullOrWhiteSpace(BaseUrl)) {
			DfltBaseUrl.Inst._BaseUrl = BaseUrl;
		}

		// 3: 以 Client 的契約寬度註冊，調用方只依賴 IServerUrl。
		z.AddSingleton<IServerUrl>(DfltBaseUrl.Inst);

		return z;
	}
}
