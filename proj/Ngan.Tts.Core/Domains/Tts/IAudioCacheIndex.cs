namespace Ngan.Tts.Core.Domains.Tts;

[Doc($$"""
音頻快取索引的門面：引擎在「生成」與「命中」時向它報告，它負責元數據與落盤。

*為何由引擎報告而不是攔在 FallbackTts*：只有引擎知道「檔名 ↔ 語言文本」的對應
（檔名是雜湊，外面反查不回來）；在生成點順手報告，索引就不可能與事實脫節。
兩個引擎（gTTS、SystemSpeech）報到同一個門面，`tts-output/index.json` 就覆蓋全部音頻。

*落盤細節（去抖、原子寫、壞檔重建）是實現的事*，接口只講「報告」這一件。
""")]
public interface IAudioCacheIndex{

	[Doc($$"""
	報告「剛生成了一個音頻檔」（第一次合成，走了一次網絡或系統語音）。
	#Prm[{{nameof(Engine)}}][引擎名。]
	#Prm[{{nameof(Lang)}}][語言代碼。]
	#Prm[{{nameof(Text)}}][合成的文本。]
	#Prm[{{nameof(FilePath)}}][音頻檔的絕對路徑。]
	""")]
	void OnGenerate(str Engine, str Lang, str Text, str FilePath);

	[Doc($$"""
	報告「快取命中」：檔案已存在、直接拿去播。
	索引裡沒有這條時會自癒補建（例如 JSON 被手刪而音頻還在）。
	#Prm[{{nameof(Engine)}}][引擎名。]
	#Prm[{{nameof(Lang)}}][語言代碼。]
	#Prm[{{nameof(Text)}}][合成的文本。]
	#Prm[{{nameof(FilePath)}}][音頻檔的絕對路徑。]
	""")]
	void OnHit(str Engine, str Lang, str Text, str FilePath);
}
