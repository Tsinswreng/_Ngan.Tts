namespace Ngan.Tts.Core.Infra.Json;

using System.Text.Json.Serialization.Metadata;
using Tsinswreng.CsCore;
using Tsinswreng.CsJson;

[Doc($$"""
全應用共用的 JSON 序列化門面。

*為何要有它*：業務與界面到處都是靜態類（`HttpRtn`、`GlobalErrHandler` 這類），
沒辦法在建構子注入 {{nameof(IJsonSerializer)}}；若各處自己 `new JsonSerializer(options)`，
配置就散了。故這裡給一個「不方便注入時直接用」的入口，而 DI 容器註冊的是*同一個實例*
（見 `DiCore.SetupCore`），兩條路徑不會拿到兩份不一樣的 options。

*為何不直接調 `System.Text.Json.JsonSerializer` 靜態類*：那條路徑只吃 options，
在 NativeAOT 下必須 options 自帶源生成 resolver 才安全。{nameof(IJsonSerializer)}
把這件事收在庫裡，調用方只要 `AppJson.Inst.Serialize(x)` 就好。

#Eg[
	```cs
	// 靜態場合
	var Json = AppJson.Inst.Serialize(Foo);

	// 能注入的場合：注入 IJsonSerializer，拿到的是同一份
	public class SvcSome(IJsonSerializer Json) { /* … */ }
	```
]
""")]
public static class AppJson {
	[Doc($$"""
	全局唯一的 {nameof(IJsonSerializer)}；選項固定用 {nameof(AppJsonCtx.WireOptions)}。

	*為何延遲建立*：靜態初始化有順序問題（{nameof(AppJsonCtx)} 的選項本身也要先組好），
	用 `field ??=` 讓它第一次被用到時才建，就沒有「誰先誰後」的問題。
	""")]
	public static IJsonSerializer Inst => field ??= new JsonSerializer(AppJsonCtx.WireOptions);

	[Doc($$"""
	用源生成上下文反序列化一段文本。

	*為何收 {{nameof(JsonTypeInfo<T>)}} 而不是 `Type`*：那是 STJ 的 AOT 安全路徑——
	型別資訊由 {{nameof(AppJsonCtx)}} 以生成碼提供，不經過反射。
	業務側的調用寫成像 `AppJson.Read(Json, AppJsonCtx.Default.DtoLuaEvent)`，
	鍵就在生成檔裡，打錯會編譯不過。

	#TPrm[T][目標型別；必須登記在 {{nameof(AppJsonCtx)}}（由生成器掃 {{nameof(IAppSerializable)}}）。]
	#Prm[{{nameof(Text)}}][JSON 文本。]
	#Prm[{{nameof(TypeInfo)}}][源生成的型別資訊。]
	#Rtn[反序列化結果；文本是 `null` 時回 null。]
	""")]
	public static T? Read<T>(str Text, JsonTypeInfo<T> TypeInfo) {
		return Inst.Deserialize(Text, TypeInfo);
	}
}
