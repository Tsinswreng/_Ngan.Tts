namespace Ngan.Tts.Core.Domains.Translate;

using Ngan.Tts.Core.Infra.Json;

[Doc($$"""
譯文快取落盤時的一條記錄（`Data/translate-cache.json` 裡的一項）。

*為何要落盤*：快取原本只在記憶體，重啟即失，同一句要重付一次 LLM 往返。
*為何還要元數據*：使用者要求能看見「內容、添加時間、最近使用、命中次數」
這些快取事實（2026-12-23），排查「這句到底進沒進快取」也有據可查。

*為何存 {{nameof(PromptHash)}} 而不是整段提示詞*：提示詞動輒上千字，
逐條存整段只會讓檔案膨脹；雜湊足以表達「提示詞變了＝另一條快取」的語義。
""")]
public class DtoTranslateCacheEntry : IAppSerializable{

	[Doc("目標語言代碼（歸一化後）。")]
	public str Lang{get;set;} = "";

	[Doc("當時組合後系統提示詞的 SHA-256 十六進制；與 {{nameof(Lang)}}、{{nameof(SourceText)}} 一起構成快取鍵。")]
	public str PromptHash{get;set;} = "";

	[Doc("原文。")]
	public str SourceText{get;set;} = "";

	[Doc("譯文；null＝模型上次的結論是「翻不了」。")]
	public str? TranslatedText{get;set;}

	[Doc("逐詞詞表；當時沒要求或模型沒給時為 null。")]
	public IList<DtoWordGloss>? Words{get;set;}

	[Doc("首次加入快取的 Unix 毫秒時間戳。")]
	public i64 AddedUnixMs{get;set;}

	[Doc("最近一次命中的 Unix 毫秒時間戳。")]
	public i64 LastUsedUnixMs{get;set;}

	[Doc("快取命中次數。")]
	public i32 Hits{get;set;}
}

[Doc($$"""
譯文快取檔的頂層形狀。

*為何頂層再包一層*：日後要加版本號、來源標記這類全局欄位時不必改整個陣列的形狀。
""")]
public class DtoTranslateCacheFile : IAppSerializable{

	[Doc("快取條目，按「最舊 → 最新」的最近使用順序排列（寫出時由快取的 LRU 鏈序決定）。")]
	public IList<DtoTranslateCacheEntry> Entries{get;set;} = new List<DtoTranslateCacheEntry>();
}
