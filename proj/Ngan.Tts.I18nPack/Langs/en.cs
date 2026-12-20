namespace Ngan.Tts.Core.I18nPack;

using Tsinswreng.CsCore;
using Tsinswreng.CsI18n;
using Ngan.Tts.Core.Infra.I18n;
using I = Infra.I18n.KeysI18n;
using E = KeysErr;


public partial class LangPacks{
[Doc($$"""
英文譯文。鍵與 {{nameof(ZhHant)}} 完全對應；缺一條 {{nameof(I18nSet.Verify)}} 會在構建期報出來。
""")]
public class En: ILangPack {
	public ILang Lang{get;set;} = new Lang(Code: "en");
	[Doc("本語言的全部譯文。")]
	public IList<MsgEntry> MsgEntrys { get;set;} = [
		// ── 界面文案 ──
		new(I.AppTitle, "Ngan.Tts.Core"),
		new(I.Login, "Log in"),
		new(I.Register, "Sign up"),
		new(I.Logout, "Log out"),
		new(I.UniqName, "User name"),
		new(I.Email, "Email"),
		new(I.Password, "Password"),
		new(I.ConfirmPassword, "Confirm password"),
		new(I.NickName, "Nickname"),
		new(I.Identity, "User name or email"),
		new(I.LoginSucceeded, "Logged in"),
		new(I.RegisterSucceeded, "Signed up. Please log in."),
		new(I.LogoutSucceeded, "Logged out"),
		new(I.PasswordMismatch, "The two passwords do not match"),
		new(I.EmailInvalid, "Invalid email address"),
		new(I.__CannotBeEmpty, "{0} is required"),
		new(I.Me, "Current user"),
		new(I.NotLogin, "Not logged in"),
		new(I.PleaseRetryLater, "Please try again later"),

		// ── 錯誤文案 ──
		new(E.Common.ArgErr__, "Invalid argument: {0}"),
		new(E.Common.UnknownErr, "The server could not handle the request. Please try again later."),
		new(E.Common.NetWorkErr, "Cannot reach the server. Please check your network."),
		new(E.User.UniqNameTaken, "This user name is already taken"),
		new(E.User.EmailTaken, "This email is already registered"),
		new(E.User.PasswordNotMatch, "User name or password is incorrect"),
		new(E.User.NotLogin, "Please log in first"),
		new(E.User.TokenExpired, "Your session has expired. Please log in again."),
	];
}

}

