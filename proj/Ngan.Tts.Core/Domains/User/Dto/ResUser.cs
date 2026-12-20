namespace Ngan.Tts.Core.Domains.User.Dto;

using Tsinswreng.CsCore;
using Ngan.Tts.Core.Infra.Json;

[Doc("當前用戶信息。用於「我」頁面與登錄狀態校驗。")]
public class ResUser : IAppSerializable {
	[Doc("用戶 Id（Low64Base 字符串）。")]
	public str UserId { get; set; } = "";

	[Doc("登錄名。")]
	public str UniqName { get; set; } = "";

	[Doc("暱稱，可空。")]
	public str? NickName { get; set; }

	[Doc("郵箱。")]
	public str Email { get; set; } = "";
}
