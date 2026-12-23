namespace Ngan.Tts.Core.Domains.Pipeline;

using Ngan.Tts.Core.Domains.Translate;

[Doc($$"""
逐詞模式的朗讀編排：把「整句譯文 ＋ 詞表」變成一段音頻（詞→釋義→…→整句）。

*為何抽成一個服務而不是長在扇出層（`ISentenceFanout`）裡*：
扇出層的職責是「多語言並行、按序入隊」；逐詞模式的職責是
「一個語言內部：過濾忽略詞 → 逐段合成 → 串接」。
兩件事變化原因不同（一個隨語言配置變、一個隨學習進度變），分開才各自可測。
""")]
public interface IWordByWordSpeaker{

	[Doc($$"""
	逐詞朗讀一個語言：先逐詞（單詞用目標語言、釋義用釋義語言），最後整句。
	#Prm[{{nameof(TranslatedText)}}][整句譯文。]
	#Prm[{{nameof(Profile)}}][語言條目（忽略列表、釋義語言、引擎清單都在它身上）。]
	#Prm[{{nameof(Words)}}][LLM 給的詞表；null（沒要求到）＝跳過逐詞段、只唸整句。]
	#Rtn[最終音頻檔路徑（多段串接後的一個檔）；整句合成也失敗時 null。]
	""")]
	public Task<str?> SpeakAsync(str TranslatedText, LanguageProfile Profile, IList<DtoWordGloss>? Words, CT Ct);
}
