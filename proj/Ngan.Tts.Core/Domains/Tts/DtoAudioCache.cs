namespace Ngan.Tts.Core.Domains.Tts;

using Ngan.Tts.Core.Infra.Json;

[Doc($$"""
音頻快取索引裡的一條記錄（`tts-output/index.json` 裡的一項）。

*為何要有索引*：音頻檔名是「語言＋文本」的 SHA-256，單向雜湊反查不回文本；
沒有索引，清理、統計、排查都只能瞪著雜湊名（2026-12-23 用戶要求把快取事實存成 JSON）。

*權威仍是檔案本身*：播不播由「音頻檔在不在」決定；索引只是旁掛的元數據。
兩者漂移（例如手動刪了某個 mp3）採懶清理——那個檔案重新生成時索引自然補正。
""")]
public class DtoAudioCacheEntry : IAppSerializable{

	[Doc("生成這個檔的引擎名（gTTS／SystemSpeech）。")]
	public str Engine{get;set;} = "";

	[Doc("語言代碼。")]
	public str Lang{get;set;} = "";

	[Doc("合成的文本（逐詞模式下會是單詞或釋義，其餘是整句）。")]
	public str Text{get;set;} = "";

	[Doc("檔名（相對於音頻輸出目錄）；整個目錄搬走時索引仍然有效。")]
	public str File{get;set;} = "";

	[Doc("檔案大小（字節）；生成時量一次。")]
	public i64 SizeBytes{get;set;}

	[Doc("首次生成的 Unix 毫秒時間戳。")]
	public i64 AddedUnixMs{get;set;}

	[Doc("最近一次播放命中的 Unix 毫秒時間戳。")]
	public i64 LastUsedUnixMs{get;set;}

	[Doc("快取命中次數。")]
	public i32 Hits{get;set;}
}

[Doc("音頻快取索引檔的頂層形狀。")]
public class DtoAudioCacheIndex : IAppSerializable{

	[Doc("全部索引條目。")]
	public IList<DtoAudioCacheEntry> Entries{get;set;} = new List<DtoAudioCacheEntry>();
}
