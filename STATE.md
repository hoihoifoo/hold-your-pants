# Hold Your Pants! — STATE

- GDD: `docs/hold-your-pants-gdd-v1.1`（v1.1，2026-12-22；Phase 1 原型範圍：3 動作、1 角色、急煞＋鴿子）
- 引擎：Unity 6000.3.30f1，直向，WebGL（Phase 1 原型）；目標平台 iOS / Android
- 目前版本：v0.1.0（Phase 1 原型）
- 玩法核心：`HoldYourPants.Core.State`（`Assets/Core/HoldYourPantsCore.cs`，零引擎依賴）
- 測試：`~/.dotnet/dotnet run --project tests/CoreChecks/CoreChecks.csproj -c Release`（45 項；動作表／下滑／拉褲公式／防連刷／每秒上限／Perfect／連續／急煞／鴿子／公平性）
- Unity：`Assets/Scripts/HoldYourPantsApp.cs`（程序生成 UI：車廂、大叔、褲、Meter、鴿子、失敗頁）；`ProjectSetup.Setup`／`BuildWebGL`
- 出 build：`HP_VERSION=0.1.0 Unity -batchmode -quit -projectPath . -executeMethod ProjectSetup.BuildWebGL -buildTarget WebGL -logFile /tmp/hp_build.log`
- 發佈：`tools/publish_github.sh 0.1.0` → https://hoihoifoo.github.io/hold-your-pants/
- 已實作 GDD：Pants Meter 0-100、4.0%/s 基礎下滑、3 動作（1.00/1.15/1.30，解鎖 0/12/24s，0.8s 過渡，35s 後 1→2→3 每 10 秒輪換）、拉褲公式（r clamp 0.45、4+36r、封頂 18、速度 +2、總上限 20）、280ms 冷卻、連刷 100/70/40%、1.2s 重置、每秒回復 22 上限、Perfect（危險區開始・1.5s 內救返上 65）、連續 5 次 +20（上限 300）、存活分 10×倍率/s、急煞（0.8s 預警、x1.6 兩秒、捱過 +50）、鴿子（0.8s 預警、+1.5%/s、3 秒內點走 +50）、公平規則（Meter<18 唔出新干擾、切換 1.5s 內唔出、同類 20s 冷卻、一次一種）。
- 未做（Phase 1 以外）：角色差異、傾斜、雙指、廣告／經濟／皮膚／排行榜、音效、動作 4-8、其他 4 種干擾、APK。
- 待確認（GDD 內部矛盾）：Perfect 需 1.5 秒內由 18-34 救上 65；單指連刷衰減下令大部分情況要靠「快滑 +2」或雙指才夠，已先照此實作，playtest 再調。
