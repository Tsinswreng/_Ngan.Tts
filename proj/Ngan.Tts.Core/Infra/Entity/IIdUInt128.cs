namespace Ngan.Tts.Core.Infra.Entity;
using Ngan.Tts.Core.Infra.Json;


[Doc("在UInt128Template.typedid被使用")]
public interface IAppIdU128: Tsinswreng.CsEntity.IIdU128, IAppSerializable{}

[Doc("強類型 Id 使用的源生成模板名常量。寫成常量是為了讓 `[StronglyTypedId(...)]` 不硬編碼字符串。")]
public static class ConstStrongTypeIdTemplate {
	[Doc("對應 `proj/` 根目錄的 `UInt128Template.typedid`（由 `proj/Directory.Build.props` 以 `AdditionalFiles` 提供給所有專案）。")]
	public const str UInt128 = nameof(UInt128) + "Template";
}
