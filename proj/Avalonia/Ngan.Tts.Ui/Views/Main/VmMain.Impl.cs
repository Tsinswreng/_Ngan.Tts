namespace Ngan.Tts.Ui.Views.Main;

using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.Version;

public partial class VmMain{

	protected partial VmMain(){
		// 版本資訊是靜態的：建立時讀一次內嵌清單，之後不再變。
		var Man = ToolBuildInfo.Get();
		var Product = ToolBuildInfo.GetProduct();
		Version = MkVersion(Product);
		VerDetails = MkVerDetails(Man, Product);
	}

	public static partial VmMain Mk(){
		return new VmMain();
	}

	public partial void AddOne(){
		// step 1: 改狀態。屬性的 setter 會發屬性通知，界面跟著更新。
		Counter = Counter + 1;

		// step 2: 更新狀態文字。
		//         使用者可見的文字走 Todo.I18n（尚未接入真正的 I18n，暫時原樣返回）。
		StatusText = Todo.I18n($"已加一，累計 {Counter} 次");
	}

	/// 版本號；清單沒嵌好時給一個看得出「沒有」的值，而不是空白。
	static str MkVersion(DtoManifestProduct Product){
		var Ver = Product.SemVer.Trim();
		return string.IsNullOrWhiteSpace(Ver) ? "0.0.0" : Ver;
	}

	/// 版本明細：代碼時間、建置時間、倉庫位址、分支、提交，必要時加上標籤與未提交改動。
	/// *空值不加列*：界面上只會多出一條沒有內容的空行。
	static IList<str> MkVerDetails(DtoManifest Man, DtoManifestProduct Product){
		var Ans = new List<str>();
		AddIf(Ans, "代碼時間", Product.CommittedAt);
		AddIf(Ans, "建置時間", Man.GeneratedAt);
		AddIf(Ans, "倉庫位址", Product.GitUrl);
		AddIf(Ans, "分支", MkBranch(Product.Branch));
		AddIf(Ans, "提交", MkShortCommit(Product.Commit));
		AddIf(Ans, "標籤", Product.Tag ?? "");
		if(Product.Dirty){
			AddIf(Ans, "未提交改動", Todo.I18n("有"));
		}
		return Ans;
	}

	/// 只有真的有值才加一列。
	static void AddIf(IList<str> Rows, str Label, str Value){
		if(string.IsNullOrWhiteSpace(Value)){
			return;
		}
		Rows.Add($"{Todo.I18n(Label)}：{Value.Trim()}");
	}

	/// 分離頭部記的是 `HEAD`，顯示時翻成人話。
	static str MkBranch(str Raw){
		if(string.IsNullOrWhiteSpace(Raw)){
			return "";
		}
		return string.Equals(Raw, "HEAD", StringComparison.Ordinal)
			? Todo.I18n("（分離頭部）")
			: Raw;
	}

	/// 提交只顯示前七位：全碼留給清單，界面上不需要。
	static str MkShortCommit(str Raw){
		if(string.IsNullOrWhiteSpace(Raw)){
			return "";
		}
		return Raw.Length <= 7 ? Raw : Raw[..7];
	}
}
