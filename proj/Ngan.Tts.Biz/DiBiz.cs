namespace Ngan.Tts.Biz;

using System.Net;
using System.Net.Http;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Ngan.Tts.Biz.Domains.Pipeline;
using Ngan.Tts.Biz.Domains.Seg;
using Ngan.Tts.Biz.Domains.Translate;
using Ngan.Tts.Biz.Domains.Tts;
using Ngan.Tts.Biz.Domains.Typing;
using Ngan.Tts.Biz.Infra.Cache;
using Ngan.Tts.Biz.Infra.Cfg;
using Ngan.Tts.Core;
using Ngan.Tts.Core.Domains.Pipeline;
using Ngan.Tts.Core.Domains.Seg;
using Ngan.Tts.Core.Domains.Tts;
using Ngan.Tts.Core.Domains.Translate;
using Ngan.Tts.Core.Domains.Typing;
using Ngan.Tts.Core.Infra;
using Ngan.Tts.Core.Infra.Json;

using Tsinswreng.CsCfg;
using Tsinswreng.CsJson;

[Doc($$"""
本程序集的依賴注入裝配（程序集 `Ngan.Tts.Biz` → {{nameof(DiBiz)}}）。

*命名與寫法照文檔約定*：每個需要配 DI 的程序集各有 `Di<程序集>` 類，
裡面是 `Setup<程序集>(this IServiceCollection z)`。

*放什麼*：本程序集提供的全部服務——句子緩衝、翻譯、合成、播放隊列、流水線。
平臺專屬的實現（Windows 的播放器、SAPI 引擎、全域 Esc 鉤子）由各宿主自己的
`DiXxx` 註冊，本層只依賴它們的接口。

*選項為何在裝配時就映射好*：配置錯了（缺密鑰、路徑為空）要在啟動時就報，
而不是等到使用者打了第一句話才在背景任務裡拋。故本方法收的是已經接好源的
{{nameof(ICfgReader)}}，並立刻讀出所有選項、逐項驗證。

#Eg[
	```cs
	z.SetupBiz(AppCfg.Inst, AppPathsDirBase.Inst);
	```
]
""")]
public static class DiBiz {

	[Doc($$"""
	註冊本程序集的全部服務。
	#Prm[{{nameof(Cfg)}}][已接好源的配置讀者；選項全部由它映射。]
	#Prm[{{nameof(AppPaths)}}][應用路徑；用來把「空輸出目錄」解析成具體路徑。]
	#Rtn[同一個 {{nameof(IServiceCollection)}}，便於串接。]
	#Throw[{{nameof(TypedErr)}}][配置缺必要項或數值不合法（見方法內各驗證）時。]
	""")]
	public static IServiceCollection SetupBiz(
		this IServiceCollection z
		, ICfgReader Cfg
		, IAppPaths AppPaths
	) {
		// 0: 共享層（I18n 門面、型別元資料、JSON 序列化門面）。
		z.SetupCore();

		// 1: 選項。全部由配置映射而來，默認值在 KeysAppCfg。
		//    先映射、後驗證、再註冊：配置缺東西要在啟動時就報，而不是等第一句話進來。
		//    這幾條驗證都用 WithMsg 附一句人話，因為它們是使用者唯一能自己修好的錯。
		var FileOpt = CfgMapper.MkFileInteractor(Cfg);
		if(str.IsNullOrWhiteSpace(FileOpt.ContentFile) || str.IsNullOrWhiteSpace(FileOpt.SignalFile)){
			throw KeysErr.Common.ArgErr__.WithMsg(
				Todo.I18n("配置缺少 FileInteractor.ContentFile / FileInteractor.SignalFile：那兩個檔要與 Rime 的 Lua 插件約定一致。"));
		}

		var TrOpt = CfgMapper.MkTranslator(Cfg);
		if(str.IsNullOrWhiteSpace(TrOpt.ApiKey)){
			throw KeysErr.Cfg.ApiKeyEmpty.WithMsg(
				Todo.I18n("配置缺少 Translator.ApiKey：請在 App.json 裡填上 LLM 接口密鑰。"));
		}

		var LangOpt = CfgMapper.MkLanguagePipeline(Cfg);
		if(LangOpt.Languages is not { Count: > 0 }){
			throw KeysErr.Cfg.NoLanguage__.WithMsg(
				Todo.I18n("配置裡一個語言條目都沒有：LanguagePipeline.Languages 至少要有一項。"));
		}

		var SegOpt = CfgMapper.MkSentenceSeg(Cfg);
		if(SegOpt.NoCommitGapMs <= 0){
			// 0 或負數的效果是「每 200ms 一成句」——每個字都被當成獨立句子朗讀。那必須在啟動時擋下。
			throw KeysErr.Common.ArgErr__.WithMsg(
				Todo.I18n("配置 SentenceSeg.NoCommitGapMs 必須為正數（毫秒）。"));
		}

		var PipeOpt = CfgMapper.MkPipeline(Cfg);
		if(PipeOpt.GenerateTimeoutSec <= 0 || PipeOpt.MinPlayTimeoutSec <= 0 || PipeOpt.PlayGraceSec < 0){
			// Opt* 不帶默認值（見 KeysAppCfg 說明），超時類配置錯成 0 要在這裡立刻暴露，而不是運行期才卡住。
			throw KeysErr.Common.ArgErr__.WithMsg(
				Todo.I18n("配置 Pipeline.GenerateTimeoutSec / MinPlayTimeoutSec 必須為正數，PlayGraceSec 不得為負。"));
		}

		z.AddSingleton(FileOpt);
		z.AddSingleton(SegOpt);
		z.AddSingleton(TrOpt);
		z.AddSingleton(CfgMapper.MkTts(Cfg, AppPaths));
		z.AddSingleton(LangOpt);
		z.AddSingleton(PipeOpt);

		// 2: 時鐘。成句判斷要用它；注入之後測試才不必真的等五秒。
		z.AddSingleton(TimeProvider.System);

		// 3: HTTP 客戶端。整條流水線共用一條連線池：
		//    每次請求各自計時（見 FastLlmTranslator），故這裡不設 Timeout，
		//    否則某一句超時會變成全域故障。
		z.AddSingleton(_ => MkHttpClient());

		// 4: 譯文快取：容量取自配置；落盤檔與時鐘在這裏接上（元數據見 TranslationCache）。
		z.AddSingleton(sp => new TranslationCache(
			sp.GetRequiredService<OptTranslator>().CacheCapacity
			,AppPaths.CombineData("translate-cache.json")
			,sp.GetRequiredService<TimeProvider>()
			,sp.GetRequiredService<ILogger<TranslationCache>>()
		));

		// 5: 音頻快取索引（tts-output/index.json）；同樣是落盤快取，收尾由主流水線統一 Flush。
		z.AddSingleton<AudioCacheIndex>();
		z.AddSingleton<IAudioCacheIndex>(sp => sp.GetRequiredService<AudioCacheIndex>());
		z.AddSingleton<IFlushableCache>(sp => sp.GetRequiredService<AudioCacheIndex>());

		// 6: 輸入側（Lua 插件 → 檔案 → 事件）。
		z.AddSingleton<ITypingListener, FileTypingListener>();

		// 7: 翻譯與合成。引擎以 ITtsEngine 註冊，FallbackTts 收 IEnumerable<ITtsEngine>：
		//    新增引擎只要多一行 AddSingleton<ITtsEngine, 新引擎>()，不必改 FallbackTts。
		//    離線引擎（SAPI）需要 System.Speech，屬於 Windows，由宿主那一側註冊。
		z.AddSingleton<ITranslator, FastLlmTranslator>();
		z.AddSingleton<ITtsEngine, GttsViaHttpTts>();
		z.AddSingleton<ITts, FallbackTts>();

		// 8: 編排。播放器、熱鍵與音頻串接器是宿主提供的實現，本層只排隊與分派；
		//    串接器（IAudioJoiner）由宿主註冊（Windows 的 AudioFileJoiner），測試給假的。
		z.AddSingleton<IAudioPlaylist, AudioPlaylist>();
		z.AddSingleton<ISentenceBuffer, SentenceBuffer>();
		z.AddSingleton<IWordByWordSpeaker, WordByWordSpeaker>();
		z.AddSingleton<ISentenceFanout, SentenceFanout>();
		z.AddSingleton<ISvcTts, TtsPipeline>();

		return z;
	}

	[Doc($$"""
	造本應用的 HTTP 客戶端。
	*為何不用 `AddHttpClient`*：那套東西是為「每個服務不同基底位址、不同處理器」設計的；
	本專案只有兩個端點、共用一條連線池，故一個單例就夠，也少一個套件依賴。
	*為何 `Timeout` 是無限*：超時逐請求算（見 {{nameof(OptTranslator.TimeoutSec)}}），
	全域超時只會讓「某一句超時」變成「這一分鐘全部失敗」。
	""")]
	static HttpClient MkHttpClient() {
		var Handler = new SocketsHttpHandler {
			// 連線池不永久保留：DNS 變了或對端重啟時，舊連線會一直失敗。
			PooledConnectionLifetime = TimeSpan.FromMinutes(5),
			ConnectTimeout = TimeSpan.FromSeconds(15),
			AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
			UseCookies = false,
		};
		return new HttpClient(Handler, disposeHandler: true) {
			Timeout = Timeout.InfiniteTimeSpan,
		};
	}
}
