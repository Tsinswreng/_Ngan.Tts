namespace Ngan.Tts.Core.Domains.User.Dto;

using Tsinswreng.CsCore;
using Ngan.Tts.Core.Infra.Json;

[Doc("退出登錄請求。目前不需要任何參數：要撤銷的會話由請求頭裡的令牌決定。")]
public class ReqLogout : IAppSerializable {
}
