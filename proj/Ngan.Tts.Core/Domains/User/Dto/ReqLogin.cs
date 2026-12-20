namespace Ngan.Tts.Core.Domains.User.Dto;

using Tsinswreng.CsCore;
using Ngan.Tts.Core.Infra.Json;

[Doc($$"""
登錄請求。

*身份用一個字段表達*：`{nameof(Identity)}` 可以是登錄名或郵箱。
不分兩個字段，是為了讓用戶不必記「我當初是用哪個註冊的」，
同時避免「登錄名與郵箱都能登錄」時出現兩條不同的認證路徑。
""")]
public class ReqLogin : IAppSerializable {
	[Doc("登錄名或郵箱。")]
	public str Identity { get; set; } = "";

	[Doc("明文密碼。")]
	public str Password { get; set; } = "";
}
