namespace Ngan.Tts.Biz.Infra.Json;

using System.Text;

using Tsinswreng.CsJsonr;

[Doc($$"""
jsonr → 標準 JSONC 文本的便捷寫法。

*為何要這一層*：{{nameof(Jsonr)}} 的介面是流式的（那是它該有的形狀：大檔案不該整份進內存）。
但本專案的兩個調用點——LLM 回應（幾 KB 的字符串）與配置檔——本來就整份在手裡，
每次自己開兩個 `MemoryStream` 只會讓呼叫端多五行樣板。

*為何不用 `Tsinswreng.CsCfg.Jsonr.JsonrExtn`*：那是配置套件內部的輔助類，不對外公開。

#Eg[
	```cs
	var Json = JsonrExtn.ToJsonText(ModelAnswer);
	```
]
""")]
public static class JsonrExtn{

	[Doc($$"""
	把一段 jsonr 文本轉成標準 JSONC 文本。
	#Prm[{{nameof(JsonrText)}}][含註釋／heredoc／raw string 的源文本。]
	#Rtn[等價的標準 JSONC 文本；語法錯誤時拋 {{nameof(JsonrException)}}。]
	""")]
	public static str ToJsonText(str JsonrText){
		// 源文本整份進內存：調用點的輸入都是「剛從網路或檔案拿到的一小段」。
		using var Input = new MemoryStream(Encoding.UTF8.GetBytes(JsonrText));
		using var Output = new MemoryStream();
		Jsonr.Inst.ToJson(Input, Output);
		return Encoding.UTF8.GetString(Output.ToArray());
	}
}
