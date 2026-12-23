namespace Ngan.Tts.Test.Fakes;

using Ngan.Tts.Core.Domains.Tts;

[Doc($$"""
假音頻串接器：不真的拼檔，直接回一個標記路徑，並記錄每次收到的片段序列。
逐詞用例靠它斷言「先逐詞、後整句」的片段順序與忽略詞過濾結果。
""")]
public class FakeAudioJoiner : IAudioJoiner{

	[Doc("每次串接收到的片段清單（按到達順序）。")]
	public IList<IList<str>> Joins{get;} = new List<IList<str>>();

	[Doc("要強制失敗時設爲 true（測「退回只唸整句」的降級）。")]
	public bool Fail{get;set;}

	[Doc("串接：記錄片段；成功回 `joined://n.mp3` 樣式的標記路徑。")]
	public Task<str?> TryJoinAsync(IList<str> Files, str OutPath, CT Ct){
		Joins.Add([.. Files]);
		return Task.FromResult<str?>(Fail ? null : OutPath);
	}
}
