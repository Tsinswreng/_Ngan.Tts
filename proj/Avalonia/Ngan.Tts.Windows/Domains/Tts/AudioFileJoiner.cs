namespace Ngan.Tts.Windows.Domains.Tts;

using Microsoft.Extensions.Logging;
using Ngan.Tts.Core.Domains.Tts;
using Ngan.Tts.Core.Infra;

[Doc($$"""
音頻串接器（Windows 實現）：把同格式的多段音頻檔合成一個檔（2026-12-23 逐詞模式用）。

*mp3 ＝ 位元組直拼*：本專案的 mp3 全部來自同一個端點（gTTS，MPEG 音頻幀流），
幀流沒有檔級容器頭尾，前後相接就是合法的連續幀流——
`GttsViaHttpTts` 的長文切片下載早已依賴這一事實（多個 HTTP 響應體直接串接）。
*wav ＝ 改 RIFF 頭*：取第一段的格式與數據，把後續各段的 data 區塊依序接上、
重算 RIFF 長度（SAPI 的輸出是 PCM wav，同語言鏈的各段格式相同）。

*為何不做通用混音*：需求只是「依序唸」——重採樣、時間伸縮、淡入淡出一概用不上；
引入 NAudio 的混合器只會把一件拷貝數據的事變成一堆信號處理代碼。
""")]
public class AudioFileJoiner(
	ILogger<AudioFileJoiner> Log
):IAudioJoiner{

	[Doc($$"""
	串接多段音頻；輸入為空回 null，副檔名混雜或讀取失敗回 null（呼叫方退回只唸整句）。
	#See[{{nameof(IAudioJoiner.TryJoinAsync)}}][契約。]
	""")]
	public async Task<str?> TryJoinAsync(IList<str> Files, str OutPath, CT Ct){
		if(Files is not { Count: > 0 }){
			return null;
		}
		var FirstExt = Path.GetExtension(Files[0]).ToLowerInvariant();
		if(Files.Any(F => !str.Equals(Path.GetExtension(F), FirstExt, StringComparison.OrdinalIgnoreCase))){
			// 引擎換手（mp3＋wav 混雜）時串不了：交回呼叫方降級，不硬拼出壞檔。
			Log.LogWarning("audio join skipped: mixed extensions. count={Count}", Files.Count);
			return null;
		}
		if(File.Exists(OutPath)){
			// 串接結果的快取：同一批片段（檔名集合）已拼過就直接用。
			return OutPath;
		}

		var Dir = Path.GetDirectoryName(OutPath);
		if(!str.IsNullOrEmpty(Dir)){
			Directory.CreateDirectory(Dir);
		}
		var Tmp = OutPath + ".tmp";
		try{
			switch(FirstExt){
				case ".mp3":
					await JoinMp3Async(Files, Tmp, Ct);
					break;
				case ".wav":
					JoinWav(Files, Tmp);
					break;
				default:
					Log.LogWarning("audio join skipped: unsupported extension {Ext}", FirstExt);
					return null;
			}
			File.Move(Tmp, OutPath, overwrite: true);
			Log.LogDebug("audio joined. file={File}; parts={Parts}", OutPath, Files.Count);
			return OutPath;
		}
		catch(Exception Ex){
			// 殘檔必刪：快取以「檔案存在＝已完成」判定（見 TtsCacheFile 的說明）。
			TryDel(Tmp);
			Log.LogWarning(Ex, "audio join failed. out={Out}", OutPath);
			return null;
		}
	}

	[Doc("mp3：位元組直拼（幀流相接即合法）。")]
	static async Task<nil> JoinMp3Async(IList<str> Files, str OutPath, CT Ct){
		await using var Out = new FileStream(OutPath, FileMode.Create, FileAccess.Write, FileShare.Read);
		foreach(var F in Files){
			Ct.ThrowIfCancellationRequested();
			await using var In = File.OpenRead(F);
			await In.CopyToAsync(Out, Ct);
		}
		return NIL;
	}

	[Doc($$"""
	wav：以第一段的 fmt 區塊爲準，串接全部 data 區塊並重算 RIFF 長度。
	*不做重採樣*：同一語言鏈的各段來自同一引擎與格式；真不同也只會被播放器拒播，不會壞數據。
	""")]
	static void JoinWav(IList<str> Files, str OutPath){
		// 逐段讀出 (fmt 區塊原始字節, data 區塊原始字節)；第一段提供頭部模板。
		var Fmts = new List<byte[]>();
		var Datas = new List<byte[]>();
		foreach(var F in Files){
			ReadWavChunks(F, Fmts, Datas);
		}
		if(Fmts.Count == 0 || Datas.Count != Files.Count){
			throw new InvalidDataException("wav chunks unreadable");
		}

		var DataLen = Datas.Sum(D => (i64)D.Length);
		using var Out = new FileStream(OutPath, FileMode.Create, FileAccess.Write, FileShare.Read);
		using var W = new BinaryWriter(Out);
		// RIFF 頭：36 = fmt(8+16) + data 頭 8；最簡 PCM 佈局，fmt 取第一段原樣。
		W.Write("RIFF"u8);
		W.Write((i32)(36 + DataLen));
		W.Write("WAVE"u8);
		W.Write(Fmts[0]);
		W.Write("data"u8);
		W.Write((i32)DataLen);
		foreach(var D in Datas){
			W.Write(D);
		}
	}

	[Doc("讀一個 wav 的 fmt 與 data 區塊（裸字節，含區塊頭）。非 RIFF 檔拋 InvalidDataException。")]
	static void ReadWavChunks(str Path, List<byte[]> Fmts, List<byte[]> Datas){
		using var Fs = File.OpenRead(Path);
		using var R = new BinaryReader(Fs);
		Span<byte> Magic = stackalloc byte[4];
		if(R.Read(Magic) != 4 || !Magic.SequenceEqual("RIFF"u8)){
			throw new InvalidDataException($"not a RIFF file: {Path}");
		}
		_ = R.ReadInt32(); // RIFF 長度（重算，不信任原值）
		if(R.Read(Magic) != 4 || !Magic.SequenceEqual("WAVE"u8)){
			throw new InvalidDataException($"not a WAVE file: {Path}");
		}
		bool HasFmt = false;
		bool HasData = false;
		while(Fs.Position + 8 <= Fs.Length){
			if(R.Read(Magic) != 4){
				break;
			}
			var Size = R.ReadInt32();
			if(!HasFmt && Magic.SequenceEqual("fmt "u8)){
				var Buf = new byte[8 + Size];
				// 連區塊頭一起存：輸出時原樣寫回，避免重組 fmt 的細節。
				"fmt "u8.CopyTo(Buf);
				System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(Buf.AsSpan(4), Size);
				_ = R.Read(Buf, 8, Size);
				Fmts.Add(Buf);
				HasFmt = true;
				// fmt 本體若為奇數長（如帶 cbSize 的 18），RIFF 要求補一字節對齊。
				if((Size & 1) != 0){
					_ = R.ReadByte();
				}
			}else if(!HasData && Magic.SequenceEqual("data"u8)){
				Datas.Add(R.ReadBytes(Size));
				HasData = true;
				if((Size & 1) != 0){
					_ = R.ReadByte();
				}
			}else{
				// 其他區塊（LIST、第二份 fmt／data 等）跳過；奇數尺寸補一字節對齊（RIFF 字對齊規則）。
				if(Size > 0){
					R.BaseStream.Seek(Size + (Size & 1), SeekOrigin.Current);
				}
			}
		}
		if(!HasFmt || !HasData){
			throw new InvalidDataException($"wav has no fmt/data chunk: {Path}");
		}
	}

	[Doc("盡力刪殘檔；語義與 TtsCacheFile.TryDel 相同（快取以「檔案存在＝已完成」判定，殘檔必刪）。")]
	static void TryDel(str Path){
		Ngan.Tts.Biz.Domains.Tts.TtsCacheFile.TryDel(Path);
	}
}
