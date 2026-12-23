namespace Ngan.Tts.Core.Domains.Tts;

[Doc($$"""
音頻串接器：把同格式的多段音頻檔合成一個檔。

*為何需要它（逐詞模式）*：一段「逐詞＋整句」的朗讀由十幾個小音頻組成；
把它們串接成一個檔，播放隊列（Biz 的 `IAudioPlaylist`）就完全不用改——
一個語言仍然是一個任務、一段音頻。

*為何是接口*：串接是**格式相關**的純本機操作（mp3 位元組直拼、wav 要改 RIFF 頭），
與翻譯、合成無關；放在 Core 之外實現（Windows 宿主），Biz 只依賴這個契約，
測試也能用假的串接器替身。
""")]
public interface IAudioJoiner{

	[Doc($$"""
	把多段音頻串接成一個檔。
	*為何回可空*：串接失敗（格式混雜、檔案讀不了）不是致命錯——
	呼叫方拿 null 退回「只唸整句」，比讓整個語言啞掉好。
	#Prm[{{nameof(Files)}}][要串接的音頻檔（同副檔名），順序即播放順序。]
	#Prm[{{nameof(OutPath)}}][目標檔路徑（含副檔名；已存在時直接回它）。]
	#Rtn[串接結果的檔路徑；輸入為空回 null，失敗回 null。]
	""")]
	public Task<str?> TryJoinAsync(IList<str> Files, str OutPath, CT Ct);
}
