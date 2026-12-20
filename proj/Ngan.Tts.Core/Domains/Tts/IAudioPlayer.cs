namespace Ngan.Tts.Core.Domains.Tts;
using Ngan.Tts.Core.Infra;

[Doc($$"""
音頻播放器：一次只播一段，播完才返回。

*為何全應用只有一個實現*：播放是獨佔資源（同一張音效卡、同一個進程的 WaveOut），
兩個元件各自 new 一個 WaveOut 就會互相打斷。故它是單例，且由流水線統一排隊。

*為何取消要「Stop 之後再檢查一次」*：`WaveOutEvent.Stop()` 會觸發 `PlaybackStopped`
且不帶例外，於是等待者會以為「正常播完」。取消語義必須由 Token 自己保證，
不能靠回呼的性質。

*為何同時提供時長查詢*：播放超時要按「這段音頻本該多長」算，而不是一個固定值；
固定值要嘛太短（長句被切）、要嘛太長（取消後還要等）。
""")]
public interface IAudioPlayer{

	[Doc($$"""
	把音頻檔播完。
	#Prm[{{nameof(AudioFile)}}][.mp3／.wav 的絕對路徑。]
	#Throw[{{nameof(TypedErr)}}][檔案不存在（{{nameof(KeysErr.Tts.AudioFileNotFound__)}}）時。]
	#Throw[{{nameof(OperationCanceledException)}}][{{nameof(Ct)}} 被取消時；播放會立刻停止。]
	""")]
	public Task<nil> PlayAsync(str AudioFile, CT Ct);

	[Doc($$"""
	取音頻檔的時長；讀不出來回 null（呼叫方據此退回一個默認超時）。
	#Prm[{{nameof(AudioFile)}}][音頻檔路徑。]
	""")]
	public TimeSpan? TryGetDuration(str AudioFile);
}
