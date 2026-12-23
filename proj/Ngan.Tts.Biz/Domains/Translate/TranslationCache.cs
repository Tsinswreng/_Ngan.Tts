namespace Ngan.Tts.Biz.Domains.Translate;

using Microsoft.Extensions.Logging;
using Ngan.Tts.Biz.Infra.Cache;
using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.Json;
using Tsinswreng.CsCore;
using Tsinswreng.CsTempus;

[Doc($$"""
有上限、會落盤、帶元數據的譯文快取（最近最少使用淘汰）。

*為何要有上限*：輸入法常把同一句重打（改字、重新上屏），不快取就每次重付一次延遲；
但只增不減的字典在長駐進程裡就是內存泄漏。上限取 {{nameof(OptTranslator.CacheCapacity)}}，
`0` 表示完全不快取。

*為何連「翻不了」也快取*：那也是模型對這句話的結論；不快取等於每次重問一次。
值是 null 與「沒有這條」必須分得開，故 {{nameof(TryGet)}} 回 bool 而不是看值是否為 null。

*為何落盤（2026-12-23）*：記憶體快取重啟即失，同一句要重付一次 LLM 往返。
落盤檔 `Data/translate-cache.json` 同時承載使用者要的元數據
（添加時間、最近使用、命中次數）——它就是快取本體，不是旁掛的帳本。

*寫盤策略*：髒標記 ＋ 去抖（{{nameof(FlushDebounced)}}，主流水線每個成句週期敲一次）
＋ 收尾強制（{{nameof(Flush)}}）。命中計數不值得每次都寫盤；
崩潰丟幾秒統計無害——它是快取，不是帳本，丟了最壞結果是重問一次。

*壞檔處理*：讀不到／解析失敗就把原檔改名 `.bad` 從空重建。
快取檔壞掉不該讓工具起不來。
""")]
public class TranslationCache : IFlushableCache{

	[Doc($$"""
	一條快取項：快取鍵、值（譯文＋詞表）與元數據。

	*為何是 class 而不是 record*：Hits／LastUsed 會被就地更新
	（命中是高頻路徑，每次 new 一份整體替換沒有意義）。
	""")]
	public sealed class Entry{
		[Doc("快取鍵（語言＋提示詞雜湊＋原文；見 {{nameof(MkKey)}}）。")]
		public str Key{get;set;} = "";

		[Doc("目標語言代碼。元數據用；鍵裡也有，但讀檔時以這份為準重建鍵。")]
		public str Lang{get;set;} = "";

		[Doc("當時的提示詞雜湊（元數據用）。")]
		public str PromptHash{get;set;} = "";

		[Doc("原文（元數據用）。")]
		public str SourceText{get;set;} = "";

		[Doc("譯文；null＝模型的結論是「翻不了」。")]
		public str? TranslatedText{get;set;}

		[Doc("逐詞詞表；當時沒要求或沒拿到為 null。")]
		public IList<DtoWordGloss>? Words{get;set;}

		[Doc("首次加入的 Unix 毫秒時間戳。")]
		public UnixMs Added{get;set;}

		[Doc("最近一次命中的 Unix 毫秒時間戳。")]
		public UnixMs LastUsed{get;set;}

		[Doc("命中次數。")]
		public i32 Hits{get;set;}
	}

	[Doc("去抖窗口：兩次寫盤之間至少隔這麼久（統計類更新不值得更勤地寫）。")]
	static readonly TimeSpan Debounce = TimeSpan.FromSeconds(3);

	[Doc("上限；<=0 表示不快取（Set 直接不做事，也不落盤）。")]
	readonly i32 Capacity;

	[Doc("落盤檔的絕對路徑；由呼叫方（DiBiz）用 IAppPaths 解析。")]
	readonly str FilePath;

	[Doc("時間來源；注入後測試才能注入假時鐘。")]
	readonly TimeProvider Clock;

	[Doc("日誌。")]
	readonly ILogger<TranslationCache> Log;

	[Doc("鍵 → 節點；節點同時掛在 Lru 鏈上。")]
	readonly Dictionary<str, LinkedListNode<Entry>> Map = new();

	[Doc("LRU 鏈：頭部最近用過，尾部最先淘汰。")]
	readonly LinkedList<Entry> Lru = new();

	[Doc("快取會被多條工作線程同時讀寫（同一句可能被兩個語言同時翻）。")]
	readonly Lock Gate = new();

	[Doc("有未寫盤的變更。")]
	bool Dirty;

	[Doc("上次寫盤時間（去抖用）。")]
	UnixMs LastFlush;

	[Doc($$"""
	建快取並讀入落盤檔（存在且完好時）。
	#Prm[{{nameof(Capacity)}}][最大條目數；<=0 表示關閉快取。]
	#Prm[{{nameof(FilePath)}}][落盤檔絕對路徑。]
	#Prm[{{nameof(Clock)}}][時間來源。]
	#Prm[{{nameof(Log)}}][日誌。]
	""")]
	public TranslationCache(i32 Capacity, str FilePath, TimeProvider Clock, ILogger<TranslationCache> Log){
		this.Capacity = Capacity;
		this.FilePath = FilePath;
		this.Clock = Clock;
		this.Log = Log;
		Load();
	}

	[Doc($$"""
	快取鍵的組成：語言 ＋ 提示詞雜湊 ＋ 原文。

	*為何收雜湊而不是整段提示詞*：提示詞動輒上千字（逐詞規則段還會追加），
	整段進鍵沒有好處；雜湊足以表達「提示詞變了＝另一個鍵」。
	唯一出處在這裡，翻譯器與落盤重建不會各拼各的。
	""")]
	public static str MkKey(str Lang, str PromptHash, str SourceText){
		return $"{Lang}\n{PromptHash}\n{SourceText}";
	}

	[Doc("目前條目數（診斷與測試用）。")]
	public i32 Count{
		get{
			lock(Gate){
				return Map.Count;
			}
		}
	}

	[Doc($$"""
	查一條；命中時把它移到鏈頭並更新元數據（最近使用、命中次數）。
	#Prm[{{nameof(Key)}}][快取鍵。]
	#Prm[{{nameof(Value)}}][命中時寫出值（可能是 null＝上次的結論是「翻不了」）。]
	#Rtn[命中回 true。]
	""")]
	public bool TryGet(str Key, out Entry? Value){
		lock(Gate){
			if(!Map.TryGetValue(Key, out var Node)){
				Value = null;
				return false;
			}
			Lru.Remove(Node);
			Lru.AddFirst(Node);
			Node.Value.Hits += 1;
			Node.Value.LastUsed = new UnixMs(Clock.GetUtcNow().UtcTicks / TimeSpan.TicksPerMillisecond);
			Dirty = true;
			Value = Node.Value;
			return true;
		}
	}

	[Doc($$"""
	寫入一條；超出上限時淘汰鏈尾。
	#Prm[{{nameof(Value)}}][要存的條目（鍵從它身上取）。]
	""")]
	public void Set(Entry Value){
		if(Capacity <= 0){
			return;
		}
		lock(Gate){
			if(Map.TryGetValue(Value.Key, out var Exist)){
				// 已存在：換值並提到鏈頭，長度不變。Added 保留第一次的時間。
				Value.Added = Exist.Value.Added;
				Exist.Value = Value;
				Lru.Remove(Exist);
				Lru.AddFirst(Exist);
				Dirty = true;
				return;
			}
			var Node = Lru.AddFirst(Value);
			Map[Value.Key] = Node;
			// 淘汰：從尾部一次可能不止一條（上限被調小時），故用 while。
			while(Map.Count > Capacity && Lru.Last is { } Last){
				Lru.RemoveLast();
				Map.Remove(Last.Value.Key);
			}
			Dirty = true;
		}
	}

	[Doc("去抖寫盤：髒且距上次寫入超過窗口才真的寫。")]
	public void FlushDebounced(){
		UnixMs Now;
		lock(Gate){
			if(!Dirty){
				return;
			}
			Now = NowMs();
			if(Now - LastFlush < (i64)Debounce.TotalMilliseconds){
				return;
			}
		}
		Flush();
	}

	[Doc("立即寫盤；不髒則是空操作。")]
	public void Flush(){
		if(Capacity <= 0){
			return;
		}
		DtoTranslateCacheFile Dto;
		lock(Gate){
			if(!Dirty){
				return;
			}
			// 按LRU 鏈序（鏈尾最舊）輸出：檔案裡的順序本身就是淘汰順序，人看著也順。
			Dto = new DtoTranslateCacheFile{
				Entries = Lru.Reverse().Select(ToDto).ToList(),
			};
		}
		try{
			WriteAtomic(Dto);
			lock(Gate){
				Dirty = false;
				LastFlush = NowMs();
			}
		}
		catch(Exception Ex){
			// 寫盤失敗只記警告：快取的意義是省請求，不是保數據。
			Log.LogWarning(Ex, "translate cache flush failed. file={File}", FilePath);
		}
	}

	[Doc("現在的 Unix 毫秒（走注入的時鐘）。")]
	UnixMs NowMs(){
		return new UnixMs(Clock.GetUtcNow().UtcTicks / TimeSpan.TicksPerMillisecond);
	}

	[Doc($$"""
	讀入落盤檔。壞檔改名 `{{".bad"}}` 後從空開始；條目數超上限時按「最近使用」保留新的。
	""")]
	void Load(){
		if(Capacity <= 0 || !File.Exists(FilePath)){
			return;
		}
		try{
			var Text = File.ReadAllText(FilePath);
			var Dto = AppJson.Read(Text, AppJsonCtx.Default.DtoTranslateCacheFile);
			if(Dto?.Entries is not { Count: > 0 } Items){
				return;
			}
			// 檔案順序是「最舊 → 最新」：從頭插入，鏈頭自然停在最新那條。
			var Taken = 0;
			foreach(var Item in Items){
				if(Taken >= Capacity){
					break;
				}
				var Entry = FromDto(Item);
				if(Entry is null){
					continue;
				}
				if(Map.ContainsKey(Entry.Key)){
					continue;
				}
				var Node = Lru.AddLast(Entry);
				Map[Entry.Key] = Node;
				Taken += 1;
			}
			Log.LogDebug("translate cache loaded. file={File}; entries={Count}", FilePath, Map.Count);
		}
		catch(Exception Ex){
			Log.LogWarning(Ex, "translate cache file is unreadable; starting empty. file={File}", FilePath);
			TryRenameBad();
		}
	}

	[Doc("條目 → DTO（落盤形狀）。")]
	static DtoTranslateCacheEntry ToDto(Entry E){
		return new DtoTranslateCacheEntry{
			Lang = E.Lang,
			PromptHash = E.PromptHash,
			SourceText = E.SourceText,
			TranslatedText = E.TranslatedText,
			Words = E.Words,
			AddedUnixMs = E.Added,
			LastUsedUnixMs = E.LastUsed,
			Hits = E.Hits,
		};
	}

	[Doc("DTO → 條目；鍵以 DTO 的三個欄位重建，缺譯文語言的項目丟棄（回 null）。")]
	static Entry? FromDto(DtoTranslateCacheEntry D){
		if(D is null || str.IsNullOrWhiteSpace(D.Lang) || D.SourceText is null){
			return null;
		}
		return new Entry{
			Key = MkKey(D.Lang, D.PromptHash ?? "", D.SourceText),
			Lang = D.Lang,
			PromptHash = D.PromptHash ?? "",
			SourceText = D.SourceText,
			TranslatedText = D.TranslatedText,
			Words = D.Words,
			Added = D.AddedUnixMs,
			LastUsed = D.LastUsedUnixMs,
			Hits = D.Hits,
		};
	}

	[Doc("暫存檔 → 原子搬移：中途失敗不會留下半個 JSON 被下次當真。")]
	void WriteAtomic(DtoTranslateCacheFile Dto){
		var Dir = Path.GetDirectoryName(FilePath);
		if(!str.IsNullOrEmpty(Dir)){
			Directory.CreateDirectory(Dir);
		}
		var Tmp = FilePath + ".tmp";
		var Text = AppJson.Inst.Serialize(Dto, AppJsonCtx.Default.DtoTranslateCacheFile);
		File.WriteAllText(Tmp, Text);
		File.Move(Tmp, FilePath, overwrite: true);
	}

	[Doc("壞檔改名留證據；改不了（佔用等）就算了。")]
	void TryRenameBad(){
		try{
			if(File.Exists(FilePath)){
				File.Move(FilePath, FilePath + ".bad", overwrite: true);
			}
		}
		catch(Exception){
			// 連改名都失敗：下次啟動還會再試一次從空讀取，不影響運行。
		}
	}
}
