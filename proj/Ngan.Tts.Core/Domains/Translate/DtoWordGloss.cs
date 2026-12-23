namespace Ngan.Tts.Core.Domains.Translate;

using Ngan.Tts.Core.Infra.Json;

[Doc($$"""
逐詞詞表裡的一項：譯文中的一個單詞與它的釋義。

*為何只有兩個欄位*：逐詞模式的用途是「聽到生詞 → 立刻知道意思」。
單詞的表面形式（{{nameof(Word)}}，照譯文原樣、不還原原形）與一句極短的釋義
（{{nameof(Gloss)}}，用釋義語言寫）就是全部必要信息；
詞性、原形之類用戶沒要的欄位一律不加（2026-12-23 用戶明令「不要添油加醋」）。
""")]
public class DtoWordGloss : IAppSerializable{

	[Doc("譯文裡的一個單詞：表面形式，與它在譯文中出現的一模一樣（含變位、不含標點）。")]
	public str Word{get;set;} = "";

	[Doc("這個詞在句中的意思；用釋義語言寫，一兩個詞，不帶解釋。")]
	public str Gloss{get;set;} = "";
}
