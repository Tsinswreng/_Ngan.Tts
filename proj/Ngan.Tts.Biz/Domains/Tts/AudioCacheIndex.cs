namespace Ngan.Tts.Biz.Domains.Tts;

using Microsoft.Extensions.Logging;
using Ngan.Tts.Biz.Infra.Cache;
using Ngan.Tts.Core.Domains.Tts;
using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.Json;
using Tsinswreng.CsCore;
using Tsinswreng.CsTempus;

[Doc($$"""
音頻快取索引（`tts-output/index.json`）：每個音頻檔的元數據帳本（2026-12-23 需求）。

*為何需要它*：音頻檔名是「語言＋文本」的 SHA-256，單向雜湊反查不回文本；
沒有索引，「這個檔是哪句話」「哪段音頻從沒被用過」都答不上來。

*它是帳本不是權威*：播不播由「音頻檔在不在」決定（各引擎的快取判定不變）。
索引與磁碟漂移（例如手動刪了某個 mp3）採懶清理——那個檔重新生成時索引自然補正；
{{nameof(IAudioCacheIndex.OnHit)}} 在索引缺條目時也會自癒補建。

*由引擎在生成點報告*（見 {{nameof(IAudioCacheIndex)}}）：只有引擎知道「檔名 ↔ 語言文本」
的對應，在生成處順手報一聲，索引就不可能與事實脫節。

*寫盤策略與譯文快取一致*：髒標記 ＋ 去抖 ＋ 原子替換；壞檔改名 `.bad` 從空重建
（它只是帳本，丟了頂多失去統計，不該弄死任何功能）。
""")]
public class AudioCacheIndex : IAudioCacheIndex, IFlushableCache{

	[Doc("索引檔名（放在音頻輸出目錄裡，跟着音頻走）。")]
	const str IndexFileName = "index.json";

	[Doc("去抖窗口：兩次寫盤之間至少隔這麼久。")]
	static readonly TimeSpan Debounce = TimeSpan.FromSeconds(3);

	[Doc("音頻輸出目錄（索引檔放在它下面）。")]
	readonly OptTts Opt;

	[Doc("時間來源；注入後測試才能注入假時鐘。")]
	readonly TimeProvider Clock;

	[Doc("日誌。")]
	readonly ILogger<AudioCacheIndex> Log;

	[Doc("引擎＋語言＋文本 → 條目；與音頻檔名同構的唯一鍵。")]
	readonly Dictionary<str, DtoAudioCacheEntry> ByKey = new();

	[Doc("多條合成鏈並行報告，寫入要上鎖。")]
	readonly Lock Gate = new();

	[Doc("有未寫盤的變更。")]
	bool Dirty;

	[Doc("上次寫盤時間（去抖用）。")]
	UnixMs LastFlush;

	[Doc("索引檔的絕對路徑（構造時算一次）。")]
	readonly str IndexPath;

	[Doc($$"""
	構造即讀入既有索引（存在且完好時）；壞檔改名 `.bad` 從空開始。
	#Prm[{{nameof(Opt)}}][TTS 設定（取其中的輸出目錄）。]
	#Prm[{{nameof(Clock)}}][時間來源。]
	#Prm[{{nameof(Log)}}][日誌。]
	""")]
	public AudioCacheIndex(OptTts Opt, TimeProvider Clock, ILogger<AudioCacheIndex> Log){
		this.Opt = Opt;
		this.Clock = Clock;
		this.Log = Log;
		IndexPath = Path.Combine(Opt.OutputDir, IndexFileName);
		Load();
	}

	[Doc("條目的唯一鍵：引擎、語言、文本三段換行分隔（都不含換行，故無歧義）。")]
	static str MkKey(str Engine, str Lang, str Text){
		return $"{Engine}\n{Lang}\n{Text}";
	}

	[Doc("現在的 Unix 毫秒（走注入的時鐘）。")]
	UnixMs NowMs(){
		return new UnixMs(Clock.GetUtcNow().UtcTicks / TimeSpan.TicksPerMillisecond);
	}

	[Doc($$"""
	報告「剛生成了一個音頻檔」。同鍵舊條目直接覆蓋（重新生成的場景）。
	""")]
	public void OnGenerate(str Engine, str Lang, str Text, str FilePath){
		lock(Gate){
			ByKey[MkKey(Engine, Lang, Text)] = new DtoAudioCacheEntry{
				Engine = Engine,
				Lang = Lang,
				Text = Text,
				File = Path.GetFileName(FilePath),
				SizeBytes = TrySizeBytes(FilePath),
				AddedUnixMs = NowMs(),
				LastUsedUnixMs = NowMs(),
				Hits = 0,
			};
			Dirty = true;
		}
	}

	[Doc($$"""
	報告「快取命中」。索引缺這條時自癒補建（Hits 從 1 起）——
	音頻在而帳目不在，補一筆就是，不必讓兩者強同步。
	""")]
	public void OnHit(str Engine, str Lang, str Text, str FilePath){
		lock(Gate){
			var Key = MkKey(Engine, Lang, Text);
			if(ByKey.TryGetValue(Key, out var Entry)){
				Entry.Hits += 1;
				Entry.LastUsedUnixMs = NowMs();
			}else{
				ByKey[Key] = new DtoAudioCacheEntry{
					Engine = Engine,
					Lang = Lang,
					Text = Text,
					File = Path.GetFileName(FilePath),
					SizeBytes = TrySizeBytes(FilePath),
					AddedUnixMs = NowMs(),
					LastUsedUnixMs = NowMs(),
					Hits = 1,
				};
			}
			Dirty = true;
		}
	}

	[Doc("去抖寫盤：髒且距上次寫入超過窗口才真的寫。")]
	public void FlushDebounced(){
		lock(Gate){
			if(!Dirty){
				return;
			}
			if(NowMs() - LastFlush < (i64)Debounce.TotalMilliseconds){
				return;
			}
		}
		Flush();
	}

	[Doc("立即寫盤；不髒則是空操作。")]
	public void Flush(){
		DtoAudioCacheIndex Dto;
		lock(Gate){
			if(!Dirty){
				return;
			}
			Dto = new DtoAudioCacheIndex{
				Entries = ByKey.Values.OrderBy(E => E.AddedUnixMs).ToList(),
			};
		}
		try{
			Directory.CreateDirectory(Opt.OutputDir);
			var Text = AppJson.Inst.Serialize(Dto, AppJsonCtx.Default.DtoAudioCacheIndex);
			var Tmp = IndexPath + ".tmp";
			File.WriteAllText(Tmp, Text);
			File.Move(Tmp, IndexPath, overwrite: true);
			lock(Gate){
				Dirty = false;
				LastFlush = NowMs();
			}
		}
		catch(Exception Ex){
			// 帳本寫不進去只記警告：音頻快取本身（檔名雜湊）不受影響。
			Log.LogWarning(Ex, "audio cache index flush failed. file={File}", IndexPath);
		}
	}

	[Doc("讀入既有索引。")]
	void Load(){
		if(!File.Exists(IndexPath)){
			return;
		}
		try{
			var Text = File.ReadAllText(IndexPath);
			var Dto = AppJson.Read(Text, AppJsonCtx.Default.DtoAudioCacheIndex);
			if(Dto?.Entries is not { Count: > 0 } Items){
				return;
			}
			foreach(var Item in Items){
				if(Item is null || str.IsNullOrWhiteSpace(Item.Engine)){
					continue;
				}
				ByKey[MkKey(Item.Engine, Item.Lang ?? "", Item.Text ?? "")] = Item;
			}
			Log.LogDebug("audio cache index loaded. file={File}; entries={Count}", IndexPath, ByKey.Count);
		}
		catch(Exception Ex){
			Log.LogWarning(Ex, "audio cache index is unreadable; starting empty. file={File}", IndexPath);
			TryRenameBad();
		}
	}

	[Doc("量檔案大小；量不到記 0（統計欄位，不追求精確到必須拋錯）。")]
	static i64 TrySizeBytes(str FilePath){
		try{
			return new FileInfo(FilePath).Length;
		}
		catch(Exception){
			return 0;
		}
	}

	[Doc("壞檔改名留證據；改不了就算了。")]
	void TryRenameBad(){
		try{
			if(File.Exists(IndexPath)){
				File.Move(IndexPath, IndexPath + ".bad", overwrite: true);
			}
		}
		catch(Exception){
			// 下次啟動還會再試從空讀取，不影響運行。
		}
	}
}
