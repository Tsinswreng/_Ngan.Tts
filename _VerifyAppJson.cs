#!/usr/bin/env dotnet
#:package Tsinswreng.CsJsonr@0.0.1-alpha
#:property PublishAot=false
#:property RestoreSources=M:/_/Code/Ngan/Ngan.Tts/_nuget;https://api.nuget.org/v3/index.json
#:include _VerifyAppJson.Core.cs

// 臨時驗證入口：檢查生產配置 App.json（jsonr 合法性＋es 逐詞條目形狀）。用完可刪。
Environment.ExitCode = await Ngan.Tts.Verify.VerifyAppJsonCore.Run(args);
