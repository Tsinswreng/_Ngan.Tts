namespace Ngan.Tts.Biz.Infra.Cache;

[Doc($$"""
「有落盤的快取」的共同出口：去抖地寫、明確地收尾。

*為何要有它*：譯文快取與音頻索引都要「元數據落盤」，寫入策略完全相同——
命中計數這種統計不值得每次都寫盤（去抖即可），但退出前必須把髒數據寫掉。
主流水線（`TtsPipeline`）只認這個接口，就不必知道「有哪幾個快取」——
日後再加一個落盤快取，流水線一行不改。
""")]
public interface IFlushableCache{

	[Doc("去抖寫盤：髒且距上次寫入夠久才真的寫。可高頻呼叫（如每個成句週期一次）。")]
	void FlushDebounced();

	[Doc("立即寫盤（進程收尾用）；不髒則是空操作。")]
	void Flush();
}
