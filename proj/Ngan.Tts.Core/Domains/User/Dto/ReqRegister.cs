namespace Ngan.Tts.Core.Domains.User.Dto;

using Tsinswreng.CsCore;
using Ngan.Tts.Core.Infra.Json;

[Doc($$"""
註冊請求。

*校驗放在服務端*：客戶端也會先做一遍同樣的校驗以省一次往返，
但唯一性、密碼強度這類必須以服務端為準——客戶端的檢查只是體驗，不是安全邊界。
""")]
public class ReqRegister : IAppSerializable {
	[Doc("登錄名。必填、2–32 字元、全局唯一（未刪行內）。")]
	public str UniqName { get; set; } = "";

	[Doc("郵箱。必填、需符合郵箱格式、全局唯一（未刪行內）。")]
	public str Email { get; set; } = "";

	[Doc("明文密碼。只在此請求體中出現一次，服務端立即哈希，不落庫原文。")]
	public str Password { get; set; } = "";

	[Doc("暱稱。可空。")]
	public str? NickName { get; set; }
}
