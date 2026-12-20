namespace Ngan.Tts.Core.Domains.User.Po;

using Tsinswreng.CsCore;
using Tsinswreng.CsSql;
using StronglyTypedIds;
using Ngan.Tts.Core.Infra.Entity;


[StronglyTypedId(ConstStrongTypeIdTemplate.UInt128)]
public partial struct IdPassword {
}

[Doc($$"""
密碼實體：一個用戶可以有多條，取最新一條作為當前密碼。

*為何分表而不是直接把哈希放用戶表*：
改密只需追加一條並把舊的軟刪，不需要改用戶行；日後要加「密碼歷史」「強制改密」也不用遷移表結構。

*為何存算法與迭代次數*：哈希參數會隨硬件升級而上調，
舊記錄必須能用它自己的參數驗證，否則升參數等於讓所有人登不進來。
""")]
public partial class PoPassword : AppPoBase, I_Id<IdPassword> {
	public IdPassword Id { get; set; } = new();

	[Doc("所屬用戶。")]
	public IdUser UserId { get; set; } = new();

	[Doc("哈希算法。目前只有 `Pbkdf2Sha256`；加新算法時只需追加枚舉值與實現分支。")]
	public EAlgo Algo { get; set; } = EAlgo.Pbkdf2Sha256;

	[Doc("哈希結果（Base64）。*不是* 明文密碼，也不是可逆加密。")]
	public str Text { get; set; } = "";

	[Doc("PBKDF2 迭代次數。驗證時用它，而不是用當前配置值。")]
	public i32 Iterations { get; set; }

	[Doc("鹽（Base64）。每條記錄各自一個，防彩虹表。")]
	public str Salt { get; set; } = "";

	[Doc("哈希算法枚舉。值寫進數據庫，故一旦發佈不可改號。")]
	public enum EAlgo : i32 {
		[Doc("PBKDF2-HMAC-SHA256。BCL 內建、AOT 友好、無第三方依賴。")]
		Pbkdf2Sha256 = 1,
	}
}
