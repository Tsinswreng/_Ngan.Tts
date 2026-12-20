// 本程序集共用的全域 using。
//
// *為何要用全域 using*：`Ngan.Tts.Biz` 的每一個實作類都要同時看到「自己的業務契約」
// 與「契約所在的核心命名空間」。逐檔寫五、六行 using 只會製造遺漏與漂移；
// 收在這裡之後，契約搬家族時只改這一份。
//
// *不引入 `Ngan.Tts.Biz.*` 自身*：同一命名空間內的型別本來就免 using；
// 把 Biz 的每個子命名空間都拉進來，反而讓「這個型別屬於哪一層」看不出來。

global using Ngan.Tts.Core;

global using Ngan.Tts.Core.Infra;

global using Ngan.Tts.Core.Infra.Cfg;

global using Ngan.Tts.Core.Infra.Json;

global using Ngan.Tts.Core.Domains.Pipeline;

global using Ngan.Tts.Core.Domains.Seg;

global using Ngan.Tts.Core.Domains.Tts;

global using Ngan.Tts.Core.Domains.Typing;

global using Ngan.Tts.Core.Domains.Translate;
