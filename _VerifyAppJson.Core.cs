// 臨時驗證的共享邏輯：被 _VerifyAppJson.cs 以 #:include 引入。
// 坑（記憶）：include 進來的檔案不能有頂層語句/頂層函數，一律收進 static class。
namespace Ngan.Tts.Verify;

using System.Text.Json;
using Tsinswreng.CsJsonr;

/// 驗證一份 App.json（jsonr）：轉 JSONC → 解析 → 斷言語言清單形狀。
public static class VerifyAppJsonCore{

	/// 主入口：args[0]＝配置檔路徑（默認生產位置）。回退出碼。
	public static async Task<int> Run(string[] Args){
		var Path = Args.Length > 0 ? Args[0] : @"C:\_\Ngan.Tts\app\Data\App.json";
		var Raw = await File.ReadAllTextAsync(Path);

		// jsonr → JSONC（與產品同一條轉換路徑：Tsinswreng.CsJsonr）。
		using var Input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Raw));
		using var Output = new MemoryStream();
		Jsonr.Inst.ToJson(Input, Output);
		var Jsonc = System.Text.Encoding.UTF8.GetString(Output.ToArray());

		using var Doc = JsonDocument.Parse(Jsonc, new JsonDocumentOptions{
			CommentHandling = JsonCommentHandling.Skip,
			AllowTrailingCommas = true,
		});
		var Langs = Doc.RootElement.GetProperty("LanguagePipeline").GetProperty("Languages");
		Console.WriteLine($"解析 OK；Languages 共 {Langs.GetArrayLength()} 條：");
		foreach(var L in Langs.EnumerateArray()){
			var Name = L.GetProperty("Language").GetString();
			var Wbw = L.TryGetProperty("WordByWord", out var W) && W.GetBoolean();
			var Gloss = L.TryGetProperty("GlossLanguage", out var G) ? G.GetString() : "-";
			Console.WriteLine($"  {Name}: WordByWord={Wbw}, GlossLanguage={Gloss}");
		}

		var Last = Langs[Langs.GetArrayLength() - 1];
		var TtsLang = Last.TryGetProperty("TtsLang", out var TL) ? TL.GetString() : null;
		var Ok = Langs.GetArrayLength() == 3
			&& Last.GetProperty("Language").GetString() == "es"
			&& Last.GetProperty("WordByWord").GetBoolean()
			&& Last.GetProperty("GlossLanguage").GetString() == "zh"
			&& (TtsLang?.Equals("es-ES", StringComparison.OrdinalIgnoreCase) ?? false);
		Console.WriteLine(Ok ? "PASS：es 條目逐詞三鍵＋TtsLang=es-ES 正確" : "FAIL：es 條目形狀不對");
		return Ok ? 0 : 1;
	}
}
