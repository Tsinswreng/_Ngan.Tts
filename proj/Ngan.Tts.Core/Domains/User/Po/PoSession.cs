namespace Ngan.Tts.Core.Domains.User.Po;

using Tsinswreng.CsCore;
using Tsinswreng.CsSql;
using StronglyTypedIds;
using Ngan.Tts.Core.Infra.Entity;
using Tsinswreng.CsTempus;

[Doc("登錄會話 Id。一個會話＝一次登錄簽發的令牌；退出登錄即撤銷它。")]
[StronglyTypedId(ConstStrongTypeIdTemplate.UInt128)]
public partial struct IdSession {
}

[Doc($$"""
登錄會話實體：一次登錄簽發一個不透明令牌。

*令牌怎麼存*：只存 SHA-256 摘要，不存原文——
數據庫洩漏時攻擊者拿到的摘要不能直接當令牌用。
驗證時對傳入的令牌算同樣的摘要再查，故仍然是 O(1) 的一次索引查詢。

*退出登錄*：把 `{nameof(RevokeAt)}` 寫成當前時刻；驗證時要求它為 0。
不刪行是為了保留「這個令牌何時被撤銷」這一資訊。
""")]
public partial class PoSession : AppPoBase, I_Id<IdSession> {
	public IdSession Id { get; set; } = new();

	public IdUser UserId { get; set; } = new();

	[Doc("令牌的 SHA-256 摘要（32 位元組）。原文只出現在登錄響應的那一次。")]
	public u8[] TokenHash { get; set; } = [];

	[Doc("過期時間（UTC 毫秒）。驗證時要求 > 現在。")]
	public i64 ExpireAt { get; set; }

	[Doc("撤銷時間（UTC 毫秒）；0 表示仍有效。退出登錄時寫入。")]
	public UnixMs RevokeAt { get; set; }

	[Doc("設備描述。可空，僅用於排錯與「登錄設備」列表。")]
	public str DeviceInfo { get; set; } = "";
}
