namespace Ngan.Tts.Browser;

using Ngan.Tts.Client.Infra;
using Tsinswreng.CsCore;

[Doc($$"""
Browser 宿主的服務端基地址。

*為何在本宿主實現*：{{nameof(IServerUrl)}} 是 Client 的契約，
實現屬於各客戶端宿主。Browser 不讀本地配置，因此由本宿主直接提供實現，
Ui 只依賴契約、不認識這個型別。

*目前的預設值*：指向模板的本地開發服務端；正式部署時應改成同源位址或部署值。
""")]
public class BrowserBaseUrl : IServerUrl {

	[Doc("全局單例。")]
	public static BrowserBaseUrl Inst => field ??= new BrowserBaseUrl();

	[Doc("基地址本體；不含結尾斜線。")]
	public str _BaseUrl { get; set; } = "http://localhost:5080";

	[Doc("取服務端基地址。")]
	public str GetBaseUrl() {
		return _BaseUrl;
	}
}
