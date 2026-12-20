namespace Ngan.Tts.Core.Domains.User.Po;

using Tsinswreng.CsCore;
using Tsinswreng.CsSql;
using StronglyTypedIds;
using Ngan.Tts.Core.Infra.Entity;

[StronglyTypedId(ConstStrongTypeIdTemplate.UInt128)]
public partial struct IdUser {
}

public partial class PoUser : AppPoBase, I_Id<IdUser> {
	public IdUser Id { get; set; } = new();

	public str UniqName { get; set; } = "";

	[Doc("暱稱。可空；空時介面顯示 `UniqName`。")]
	public str NickName { get; set; } = "";
	public str Email { get; set; } = "";
}
