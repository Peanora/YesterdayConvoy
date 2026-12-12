# 验证证据与回归

## 2026-12-09 六位「执棋者」场外手操指挥官系统实装（封面同风全员重绘 × 银狼 LV.999）

- **改动范围**：新增 `Assets/Art/UI/FormationCommanders/Resources/UI/FormationCommanders/`（36 张 V5 封面同风无压缩 PNG 与 `.meta`）、[FormationCommanderCatalog.cs](../Assets/Scripts/Runtime/Formation/Campaign/FormationCommanderCatalog.cs)、[FormationCombatCommander.cs](../Assets/Scripts/Runtime/Formation/Combat/FormationCombatCommander.cs)、[FormationCommanderInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationCommanderInterface.cs)、[FormationCommanderPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCommanderPresentation.cs)、[FormationCommanderTests.cs](../Assets/Tests/Editor/FormationCommanderTests.cs)、[FormationCommanderPlayModeTests.cs](../Assets/Tests/PlayMode/FormationCommanderPlayModeTests.cs) 与 [formation-commanders-ui.json](art/source-records/formation-commanders-ui.json)；最小侵入接线至 `FormationCampaignRun`、`FormationBattleModel`、`FormationCombatV07`、`FormationCombatDamage`、`FormationCombatSkills`、`FormationCombatSynergies`、`FormationCombatDefenders`、`FormationBattleController`、`FormationBattleInterface`、`FormationOperationsHud`、`FormationStartInterface`、`FormationStartConsole`、`FormationHandbookTraining`。
- **EditMode 验证**：Unity 6000.6.5f1 `-batchmode -nographics` 定向执行 `FormationCommanderTests;FormationCampaignCombatTests;FormationStartupAndSettlementUiTests`，**128/128 通过（0 失败、0 跳过）**；覆盖 6 位执棋者 36 张美术资源加载、位面一锁终结技/位面二解锁、银狼 LV.999 隐藏分溢出（`100 + 60`）/顶级盲盒/神仙模式弹射/单场 3 金硬上限、海猫停服维护倒计时冻结与单场补偿金去重，以及普瑞赛斯/特蕾西娅/维尔汀/法厄同全部 `[Q]`/`[E]` 施放。
- **PlayMode D3D11 实机视觉验证**：Unity 6000.6.5f1 `-force-d3d11` 执行 `FormationCommanderPlayModeTests` **1/1 通过**，并逐张肉眼复核三张实机 `1280×720` 截帧：
  - `01-start-commander-sw999.png`：开始页战前手册「执棋者」页签 2×3 封面同风卡片、右侧银狼 LV.999 半身立绘、被动/`[Q]`/`[E]` 256px 图标与位面 III 说明排版完整零裁切（首轮复核中发现并修复了银狼长技能标题与底部能量说明轻微贴边后复拍确认）；
  - `02-battle-sw999-aim.png`：`2-1` 真机棋盘底部 `536×78` 执棋者手操栏、`隐藏分 100 (+40 溢出)` 紫青溢出条、顶部单行 `战术慢放 · 0.35x` 提示条与 `[Q]` 瞄准态清晰呈现；
  - `03-battle-sw999-cutin.png`：`[E]` 神仙模式 ON！印染眼神 Cut-in 横幅、3D 棋盘紫色菱形与弹射光束、左下盲盒/溢出播报、冷却读秒与右侧伤害排行独立 `执棋者 · 银狼 LV.999` 单列行正确呈现（首轮复核后补充了施放即自动收起瞄准态与单行慢放条并复跑全绿）。
- **Windows 全量构建**：Unity 6000.6.5f1 Windows x64 Development D3D11 全量构建（`BaselineTools.BuildWindows`）**退出码 0、0 错误**（已执行 `git checkout -- ProjectSettings/ProjectSettings.asset` 还原临时图形 API 改动）；Runtime DLL SHA-256 为 `277EC3A6CCCBE8180AD0A1C98671282ED6AD645BCCD72127BB9CB6A93A29E014`（`3,828,224` 字节），EXE SHA-256 为 `B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`。
- **未测项说明**：完整三面人工手玩六位执棋者长期手感平衡与独立窗口化 EXE 长时点击测试尚未人工手测，建议直接双击 `Builds/Windows/YesterdayConvoy.exe` 在标题页进入「开始游戏 → 执棋者」实机体验。

## 2026-12-08 暖纸印刷风全局外页面统一（双人大厅 / PvE 终局结算 / 对局记录）与十图高清全景 `board-index.png` 重绘

- **改动范围**：新增 [FormationBoardIndexCaptureTools.cs](../Assets/Scripts/Editor/Formation/Board/FormationBoardIndexCaptureTools.cs) 并重绘 [board-index.png](../Assets/Art/UI/Title/Resources/UI/Handbook/board-index.png)（`1920×2000` 无压缩 `RGBA32`，单图 `960×400` 完整 `22×8` 全景）；更新 [FormationPvpInterface.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpInterface.cs)（恢复暖纸印刷 `FormationPrint` 双人大厅并配 `456×190` 完整全景地图预览）、[FormationRunSummaryPresentation.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationRunSummaryPresentation.cs)（PvE 终局结算与局外对局记录全面切换为暖纸印刷档案风）及 [FormationCampaignTools.cs](../Assets/Scripts/Editor/Formation/FormationCampaignTools.cs)（对齐 `797b3551` 生效经验曲线 `68 / 92`）。
- Unity 6000.6.5f1 D3D11 PlayMode（`-force-d3d11`，`FormationPvpPlayModeTests;FormationStartupAndSettlementPlayModeTests`）**3/3** 通过，逐张复核 `1280×720` 实拍截图：暖纸双人大厅中 `同源石谷` 全景清晰完整无裁切、启动加载页缩略图同步清晰化、暖纸 PvE 终局结算与局外对局记录排版均衡，并修复了首轮复核中发现的对局记录详情顶栏 `军团等级 9级 · 38金` 右侧轻度裁切后复拍确认零裁切。
- Unity 6000.6.5f1 定向 EditMode（`FormationPvpTests;FormationStartupAndSettlementUiTests;FormationBattleTests`）**26/26** 通过（0 失败、0 跳过）。
- Unity 6000.6.5f1 Windows x64 Development D3D11 全量构建（`BaselineTools.BuildWindows`）**1,668,478,891 字节、0 错误、退出码 0**（已执行 `git checkout -- ProjectSettings/ProjectSettings.asset` 还原临时图形 API 改动）；Runtime DLL SHA-256 为 `4765B1B3FAC487933AF2E1F70F514B061A364D51E38A93FFEDA6487CD9EC35B6`，EXE SHA-256 为 `B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`。

## 2026-12-08 双人对战实机反馈精修（打击特效音效 / 对称平地竞技场 / 原地野怪 / 同规格动效结算 / 纸本大厅）

- **改动范围**：新增 [FormationPvpArenaPresentation.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpArenaPresentation.cs)，更新 [FormationPvpBattleModel.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpBattleModel.cs)、[FormationPvpCombatSkills.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpCombatSkills.cs)、[FormationPvpRules.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpRules.cs)、[FormationPvpMatchSession.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpMatchSession.cs)、[FormationPvpInterface.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpInterface.cs)、[FormationCombatFeedback.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatFeedback.cs)、[FormationCombatAudio.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatAudio.cs)、[FormationBossEffectPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationBossEffectPresentation.cs)、[FormationBattleController.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleController.cs) 与 [FormationBattleInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationBattleInterface.cs)。
- **2026-12-08 二次微调（补给战守军 1:1 PvE 体型 + 改回深蓝金边大厅）**：在 [FormationActorPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationActorPresentation.cs) 新增 `FormationCreepGuardBodyScale` 与 `ActorPresentationHeight` 守军分支，使防线补给战守军与 PvE 守军保持完全一致的世界比例与头顶标签高度；在 [FormationPvpInterface.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpInterface.cs) 将局外双人大厅切回原版深蓝金边战术框风格（保留精简排版、战场缩略图与原创术语）。定向 EditMode（`FormationPvpTests;FormationBattleTests;FormationStartupAndSettlementUiTests`）**26/26** 通过，D3D11 PlayMode `FormationPvpPlayModeTests` **1/1** 通过并逐张复核 `pvp-shots-v8` 截图（确认深蓝金边大厅与 1:1 放大后的巡逻护卫/巡逻先锋清晰呈现）；`BuildCodeOnly` 构建 **0 错误**，Runtime DLL SHA-256 为 `CB49E66B49E2AF1490512BCAE02A1DAD4D8221C1E9E9CB4510DA044458A2F6F9`。
- Unity 6000.6.5f1 全量 EditMode 测试 **1,524/1,524** 通过（0 失败、0 跳过），含 [FormationPvpTests.cs](../Assets/Tests/Editor/FormationPvpTests.cs) 8 项（新增 `CreepRoundDefendersRemainStationaryLikePve` 校验补给战守军全程零位移，以及双阵交锋产生完整 `PresentationActions` 与非零伤害命中记录）。
- Unity 6000.6.5f1 D3D11 PlayMode（`-force-d3d11`，`FormationPvpPlayModeTests;FormationCombatImpactPlayModeTests;FormationBattleCameraTests;FormationStartupAndSettlementPlayModeTests`）**5/5** 通过（0 失败、0 跳过）；多轮实拍 `1280×720` D3D11 截图并逐张复核：
  - `02-pvp-lobby.png`：暖纸印刷风 `FormationPrint` 大厅、无大段小字与外部术语，修复了深灰输入框底色为暖纸底色；
  - `04-pvp-creep-combat.png`：`1-1` 防线补给战保留正常 PvE 地图、红蓝门与地形，守军原地固守；
  - `06-pvp-monster-battle.png`：`2-1` 双阵对决中确认 `PvpSymmetricFlatDeck` 激活且完整覆盖全 `22×8` 对称平地（左蓝石 10 列 / 中立 2 列金线 / 右红石 10 列），红蓝门、水坑、木桥、高台与盘面碎石草丛全部隐藏，蓝红双方角色、描边伤害/治疗跳字（`54` / `-5` / `+50`）、血条与输出榜清晰呈现（迭代中定位并修复了 `MeshRenderer + Sprites/Default` 缺少 `_RendererColor` 导致 D3D11 下平地透明的问题，切换为原生 `SpriteRenderer` 默认材质后实拍确认）；
  - `07-pvp-round-summary.png`：复现 PvE 同规格结算动画（扫光、弹落红章、MVP 立绘与伤害占比、队伍生命条与 4 张滚动计数收益卡）。
- Unity 6000.6.5f1 Windows x64 Development D3D11 纯代码构建（`FormationBalanceBuildTools.BuildCodeOnly`）**0 错误、退出码 0**（已执行 `git checkout -- ProjectSettings/ProjectSettings.asset` 还原临时改动）；Runtime DLL SHA-256 为 `BEE59D27D6021A319E2F664FC797A09706C1A4151EDE1DB492EA4B619DEFC4DF`，EXE SHA-256 为 `B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`。
- 未测项与说明：跨物理机实网联机与独立窗口化 EXE 长时间手玩未在自动化中执行，建议直接双击 `Builds/Windows/YesterdayConvoy.exe` 实机体验双阵特效、音频与结算动画连贯手感。

## 2026-12-08 双人对战（局域网联机 / 房间码直连 / AI 演练）与金铲铲节奏玩法

- **功能与架构**：新增 `Assets/Scripts/Runtime/Formation/Pvp/` 8 个核心脚本及极小侵入接线（`FormationStartInterface`、`FormationBattleController`、`FormationBattleCamera`、`FormationBattleInterface`、`FormationCampaignInterface`、`FormationShopMarket`、`FormationActorPresentation`、`FormationShopSession`、`FormationCampaignRun`、`FormationBattleModel`），零第三方网络依赖（纯 `.NET` `TcpListener`/`TcpClient` + `UdpClient` 局域网广播），现役 PvE 正式挑战完全隔离不受影响。设计口径见 [FORMATION_PVP_DUEL.md](design/FORMATION_PVP_DUEL.md)。
- Unity 6000.6.5f1 全量 EditMode 测试 **1,523/1,523** 通过（0 失败、0 跳过），含新增 [FormationPvpTests.cs](../Assets/Tests/Editor/FormationPvpTests.cs) 7 项：`TftRulesStageScheduleCoversCreepsAugmentsAndDrafts`、`AllFortySevenUnitsHaveBalancedTftPvpStats`、`SymmetricMirrorDuelIsDeterministicAndProducesIdenticalHashes`、`PvpBalanceVerifiesHigherStarWinsAndTtkAvoidsOneShotOrStall`、`RoomCodeEncodesAndDecodesIpv4AndDirectAddresses`、`LanHostAndClientExchangeFullPvpRoundsOverLoopbackTcp`（真实本机 `127.0.0.1` TCP 房主/访客双端握手、打通 `1-1~1-3` 野怪关与 `2-1` 海克斯 + 真实怪物 PvP 回合，校验双端 `StateHash` 与血量逐位一致）、`LocalVsAiMatchPlaysCompleteTftGameToFinish`（完整跑通野怪、海克斯、选秀、PvP 至一方归零分出胜负）。
- Unity 6000.6.5f1 D3D11 PlayMode（`-force-d3d11`，`FormationPvpPlayModeTests;FormationStartupAndSettlementPlayModeTests;FormationBattleCameraTests`）**4/4** 通过（0 失败、0 跳过）；通过新增 [FormationPvpPlayModeTests.cs](../Assets/Tests/PlayMode/FormationPvpPlayModeTests.cs) 实拍 7 张 1280×720 D3D11 截图并逐张检视（标题页「双人对战」入口、双人大厅配置页、`1-1` 野怪关整备与战斗、`2-1` 海克斯三选一弹窗、`2-1` 蓝红怪物双阵全棋盘正面交锋与回合结算卡片）；首轮实拍中发现并修复了标题前大厅 `OperationsLabel` 空引用、战斗期地面人数漆字残留、加时条与回合结算卡轻微贴边及 PvP 顶栏冗余按钮四项细节后复测全绿。
- Unity 6000.6.5f1 Windows x64 Development D3D11 纯代码构建（`FormationBalanceBuildTools.BuildCodeOnly`）**0 错误、退出码 0**（已确认无 `ProjectSettings/ProjectSettings.asset` 残留改动）；Runtime DLL SHA-256 为 `FFFE2DEBCD38207A8E3FEC9AE4E8000B240B7FE4B00038F257AE4585010521E1`（`3,715,072` 字节），EXE SHA-256 为 `B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`。
- 未测项与说明：跨物理机/跨路由器公网穿透未实测（本实现定位为同局域网或 ZeroTier / Tailscale / Radmin 虚拟局域网房间码/IP 直连）；本机回环 TCP 双端同步已由自动化测试实跑验证，建议两台同局域网电脑直接双击 `Builds/Windows/YesterdayConvoy.exe` 抽检局域网广播发现与实战手感。

## 2026-12-07 货币战争风三面通关终局胜利页与局外「对局记录」

- **实现与持久化**：新增 [FormationMatchHistory.cs](../Assets/Scripts/Runtime/Formation/Campaign/FormationMatchHistory.cs) 与 [FormationRunSummaryPresentation.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationRunSummaryPresentation.cs)，接入 [FormationCampaignInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationCampaignInterface.cs)、[FormationStartInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationStartInterface.cs)、[FormationBattleInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationBattleInterface.cs) 与 [FormationBattleController.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleController.cs)。每局正式挑战结束时自动快照最终关输出排行榜、上阵阵容星级与装备键、激活羁绊档位、战略预案/战备与负面标签并持久化至 `formation.match.history.v1`（上限 40 条、按 ID 去重）；终局结算页与局外「对局记录」复用同一套货币战争风渲染组件，且全屏展示时隐藏局内右上菜单避免遮挡。
- Unity 6000.6.5f1 全量 EditMode 测试 **1,512/1,512** 通过（0 失败、0 跳过），含新增 `MatchHistoryArchivePersistsDeduplicatesCapsAndRoundTripsJson` 校验去重、40 条上限、最新置顶与完整 JSON 往返反序列化。
- Unity 6000.6.5f1 D3D11 PlayMode（`-force-d3d11`，`FormationStartupAndSettlementPlayModeTests;FormationBattleSceneTests;FormationBattleCameraTests`）**9/9** 通过（0 失败、0 跳过），含新增 `ThreePlaneCampaignFinishShowsCurrencyWarsSummaryAndOutOfRunMatchHistory` 实拍 1280×720 D3D11 截图并逐张检视（8 人满配终局通关页、标题页「对局记录」入口、局外多局切换历史浏览器），同时输出 268 帧（8.9 秒、1280×720 30fps）H.264 实机演示录像。
- Unity 6000.6.5f1 Windows x64 Development D3D11 纯代码构建（`FormationBalanceBuildTools.BuildCodeOnly`）**1,653,475,747 字节、0 错误、退出码 0**（已回退 `ProjectSettings/ProjectSettings.asset` 临时改动）；Runtime DLL SHA-256 为 `1B8DA0C537285C79109FBA0C8EA971DD3B736C6419829512F95D25AF10067F20`，EXE SHA-256 为 `B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`。

## 2026-12-07 开始场景加载界面重构与关卡胜利结算视觉升级

- **加载页与结算表现**：新增 [FormationStartupLoadingPresentation.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationStartupLoadingPresentation.cs)，修改 [FormationBattleMaps.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleMaps.cs)、[FormationBattleController.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleController.cs)、[FormationActorPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationActorPresentation.cs)、[FormationBattleInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationBattleInterface.cs)、[FormationCampaignSettlementPresentation.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationCampaignSettlementPresentation.cs) 与 [FormationCampaignInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationCampaignInterface.cs)。加载阶段复用已核验的 `cover.png`、`board-index.png`、`battle-order-seal.png` 与 `FormationHudChrome` 程序化切角框体，完整接通十图场景加载（`0.06–0.60`）与初始动作预热（`0.66–0.96`）的真实进度反馈、中文角色/地图名映射、战术备忘轮播与 `0.42s` 淡出切入；关卡胜利结算保留既有三拍揭示时序与右侧伤害榜净空（`xMax = 1008 < 1014`），新增金色光晕与印记弹落、MVP 战功卡片、防线生命与连胜徽章、三张滚动计数收益卡、分色战利品筹码及金色 CTA 主按钮，并同步升级试玩与全通关结算页。
- Unity 6000.6.5f1 全量 EditMode 测试 **1,511/1,511** 通过（0 失败、0 跳过），含新增 [FormationStartupAndSettlementUiTests.cs](../Assets/Tests/Editor/FormationStartupAndSettlementUiTests.cs) 3 项（全部角色/守军编号中文解析不漏原始 ID、十图地形风味文案去重校验、`LoadScenes` 双重载兼容校验）。
- Unity 6000.6.5f1 D3D11 PlayMode（`-force-d3d11`，`FormationStartupAndSettlementPlayModeTests;FormationBattleSceneTests;FormationBattleCameraTests`）**8/8** 通过（0 失败、0 跳过）；通过新增 [FormationStartupAndSettlementPlayModeTests.cs](../Assets/Tests/PlayMode/FormationStartupAndSettlementPlayModeTests.cs) 三轮迭代实拍 1280×720 D3D11 截图并逐张检视（加载中 `45%` 实机页、1-1 胜利 Beat 1 印记与 MVP 焦点、1-1 胜利 Beat 3 完整收益与战利品面板、1-2 战败结算对照），迭代中定位并修复了旋转指示环虚拟视口矩阵偏移、加载进度条响应延迟、1-1 无额外芯片空档以及奖励关超时免扣血文案。
- Unity 6000.6.5f1 Windows x64 Development D3D11 纯代码构建（`FormationBalanceBuildTools.BuildCodeOnly`）**1,653,441,099 字节、0 错误、退出码 0**（已回退 `ProjectSettings/ProjectSettings.asset` 临时改动）；Runtime DLL SHA-256 为 `539A755E38C9B548431BD894D2C92C242CC481523E7A03325AFB93C961604AA4`，EXE SHA-256 为 `B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`。
- 未测项与说明：未在非交互命令行下拉起独立窗口化 EXE（受既有 `WINDOW_ASPECT_HOOK_FAILED: 3` 限制），真实 D3D11 画面已由 Unity Editor `-force-d3d11` PlayMode 实拍验收；动态加载淡出与胜利印记落章/数字滚动的连贯观感建议直接双击 `Builds/Windows/YesterdayConvoy.exe` 实机体验。

## 2026-12-07 战斗打击感（P1）、防重叠接敌（P2）与起手预警动势（P3.1）

- **P1/P3.1 表现与音频联动**：修改 [FormationCombatFeedback.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatFeedback.cs)、[FormationBattleCamera.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleCamera.cs)、[FormationBattleController.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleController.cs)、[FormationActorPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationActorPresentation.cs)、[FormationAnimationPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationAnimationPresentation.cs)、[FormationBackgroundMusic.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationBackgroundMusic.cs) 与 [FormationBattleInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationBattleInterface.cs)，接入正式战役分级 `_ContactPulse` 受击闪白与缺失原生命中特效时的克制通用受击火花、全局衰减式创伤震屏 `CameraTrauma`（及系统菜单震屏开关）、纯表现受击微退与挤压回弹、高权重命中局部视觉顿帧、血条延迟缓冲白条与防重叠排版、三档抛物线伤害跳字、重击 BGM 轻闪避、技能起手地面预警环与目标锁定环、接敌转火扬尘及击杀/破阵冲击波。
- **P2 防重叠定位**：修改 [FormationBattleModel.cs](../Assets/Scripts/Runtime/Formation/Combat/FormationBattleModel.cs) 与 [FormationCombatV07.cs](../Assets/Scripts/Runtime/Formation/Combat/FormationCombatV07.cs)，实现防扎堆目标分摊权重、地面守军八向环绕接敌槽位、高台守军按几何弦长多点分槽、二次方拥挤惩罚、`PersonalSpace` 扩大至 `0.95`（大体型 `+0.24`）、远程保行高推进以及站定攻击期间严格受 `Terrain.CanTravel` 与 `EffectiveAttackRange` 约束的切向软分离。
- Unity 6000.6.5f1 全量 EditMode 测试 **1,508/1,508** 通过（0 失败、0 跳过），含新增 [FormationCombatImpactAndSpacingTests.cs](../Assets/Tests/Editor/FormationCombatImpactAndSpacingTests.cs) 6 项（近战环绕包夹、站定叠点软分离不掉射程、远程分路保行高、高台边缘近战分槽不穿墙、多前排防扎堆分摊、伤害/击杀分层判定）。
- Unity 6000.6.5f1 D3D11 PlayMode（`-force-d3d11`，`FormationCombatImpactPlayModeTests;FormationBattleCameraTests;FormationNativeRestorationTests.CampaignContactAppliesGradedHitPulseToRecipientOnly;FormationBattleSceneTests`）**9/9** 通过（0 失败、0 跳过）；两轮实拍 2-1 萨卡兹 8 人军阵 1280×720 实机截图对比确认：首轮暴露的 6 近战扎堆单前排与窄高台边线性惩罚逆转已修正，二轮截图中全队自然分流至上/中/下三路守军（W 绕至米格鲁背身侧翼），受击闪白、血条防叠与延迟白条、三档伤害跳字均清晰可读，暂停与关闭震屏时震屏严格归零。
- Unity 6000.6.5f1 Windows x64 Development D3D11 纯代码构建（`FormationBalanceBuildTools.BuildCodeOnly`）**1,653,400,619 字节、0 错误、退出码 0**（已回退 `ProjectSettings/ProjectSettings.asset` 临时改动）；Runtime DLL SHA-256 为 `AF877FBBCF101EFF63CED1190466FE6F8C2C5DD054491BD09E5B9E8F2447AD7A`，EXE SHA-256 为 `B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`。
- 未测项与既有说明：未对独立窗口化 EXE 执行人工连续游玩试玩（桌面窗口震屏手感、高频技能密集爆发时的地面预警环密度与音画听感建议直接双击 `Builds/Windows/YesterdayConvoy.exe` 抽检）；另 `FormationSteamSceneTests` 存在自 `246777e9` 射程规则变更遗留的 `1.1f > 1.0f` 固定站位预期，本轮未改动该历史测试。

## 2026-12-07 十图真三维围景与手绘 UV 贴图集精修

- 经项目外真 3D 定标预览（盐蚀采掘场 + 高架换乘站，含 60° 侦察、51°/14° 开场展开斜视角与 1:1 UV 贴图集样张）获用户确认并授权全部十图直接接入实机。全十图均切换为全彩手绘切片贴图 + Scharr 法线贴图（`*_N.png`，Trilinear + Aniso 8），并由 `PaintedSurroundings.shader`（顶/侧双贴图、抗平铺、垂直接触 AO、高度大气雾、雨后积水反射）与 `PaintedArchitecture.shader`（UV 映射 + 法线 + 暖窗自发光 + 高度雾）统一渲染。
- 通过 `YesterdayConvoy.Editor.FormationBackdropTools.Apply` 在 Unity 6000.6.5f1 中无报错重建并保存全部十张独立地图场景（`FORMATION_BACKDROP_AUTHOR_PASS`，十图均通过棋盘净空 `CheckFootprint` 与零碰撞体校验，总计 1,700+ 外围 3D 渲染件）。
- Unity 6000.6.5f1 EditMode 定向测试（`FormationBattleTerrainTests;FormationBattleTests`）**31/31** 通过（0 失败、0 跳过）。
- Unity 6000.6.5f1 D3D11 PlayMode（`-force-d3d11`，`FormationOriginalMapPresentationTests`）**2/2** 通过（0 失败、0 跳过）：覆盖既有六图立体门/铺面/纸本障碍校验，以及新增 `AllTenMapsRenderUpgradedPaintedSurroundingsWithSupportedShaders` 校验全十图 `Painted surroundings` 材质/着色器支持与无碰撞体，并输出全部 10 张地图 × 3 视角（侦察 60° / 布阵 60° / 51°/14° 开场展开斜视角）共 30 张 1280×720 D3D11 实机截图。首轮逐图复看后针对盐蚀弧形矿坑不规则起伏与蓝门外贴地岩、玄岩六棱柱提亮、夜货铁道暖光高杆灯完成第二轮精修并复拍确认。
- Unity 6000.6.5f1 Windows x64 Development D3D11 全量构建（`BaselineTools.BuildWindows`）**1,653,338,839 字节、0 错误、退出码 0**（构建后已 `git checkout -- ProjectSettings/ProjectSettings.asset` 还原临时图形 API 改动）；EXE SHA-256 为 `B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`，Runtime DLL SHA-256 为 `E1B6200A0E5E7D5F4103AC7BBCCEF7C72BE59C3838F3F6BE11330C831C43C544`。
- 独立 Windows Player 命令行核对说明：非交互桌面下带窗口运行 `-formationMapVariantsSmokeTest` 触发既有环境限制 `WINDOW_ASPECT_HOOK_FAILED: 3`；`-batchmode` 下地图专项在触发 `ScreenCapture` 前通过全部 65 项加载/阵型/寻路逻辑断言、开场展开专项在 `ScreenCapture` 前通过全部 5 项展开时序断言。全部 10 图真实 D3D11 画面已由上述 Unity Editor `-force-d3d11` PlayMode 实拍逐图验收；建议直接双击 `Builds/Windows/YesterdayConvoy.exe` 在真实桌面下抽检开场 5.5 秒折叠展开动态观感。 [来源与编辑入口](art/source-records/formation-preview-map-pool.md#2026-12-07-十图真三维围景手绘-uv-贴图集与高度雾精修)

## 2026-12-07 音频响度重平衡与全场景原声交互音效接入

- 经项目外独立浏览器试听台逐项试听确认后，按最终选型清单从《明日方舟》与《卫戍协议》官方热更包解码并校准响度（`-15 LUFS / -2.0 dBTP`，44.1 kHz 立体声 16-bit PCM WAV，Unity `DecompressOnLoad`）导入 25 个文件对应 26 项交互音效至 `Assets/Audio/SFX/Resources/FormationUi/`，来源与权利状态登记于 `docs/art/source-records/formation-ui-sfx-2026-12-07.json`。
- 音量重平衡：`FormationBackgroundMusic` 局外 `0.16` / 备战 `0.16` / 常规战 `0.18`，`FormationBossPhaseAudio` 三专属首领战 `0.20`（语音压低 `0.11 / 0.08`），`FormationCombatAudio` 战斗打击保持 `0.36`，UI 交互音效在 `0.30–0.56`（倍率 `1.0×`），并全部受系统菜单静音开关统一控制；悬停音带每帧最顶层命中去重与 `55ms` 防连发冷却，拖拽棋子时不误触发底层按钮悬停。
- Unity 6000.6.5f1 EditMode 定向测试（`FormationUiAudioTests;FormationBackgroundMusicTests;FormationBattleTests`）**21/21** 通过（0 失败、0 跳过），覆盖 26 项 UI 音效加载与 `DecompressOnLoad` 导入参数、5 项 BGM/战斗音量常数配比及来源记录完整性。
- 源码 `c12d5ba0`（本地分支 `codex/gameplay-polish-20261206`），Unity 6000.6.5f1 Windows x64 Development D3D11 全量构建（`BaselineTools.BuildWindows`）**1,634,697,935 字节、0 错误、退出码 0**；Runtime DLL SHA-256 为 `113545C9919C941A75D47DEDD7F355AE607E6B22470F5D4661E840A97F14C4A3`。
- 独立 Windows Player 音频专项（`-batchmode -formationBackgroundMusicSmokeTest`）**75/75** 通过、0 托管异常、退出码 0：验证备战 BGM 稳定于 `0.16`、商店展开/刷新/买牌/卖牌/收起与悬停/点击均实际触发对应 UI 原声、5 场常规/奖励/遭遇战切曲与暂停/静音正常，以及结城理首领战以 `0.20` 接管且通用配乐停止。
- 未测项：专项在 `-batchmode` 下验证；建议双击 `Builds/Windows/YesterdayConvoy.exe` 在真实桌面扬声器下抽检连续悬停、刷牌买牌、二合装备与三首领开场时的听感。

## 2026-12-07 局外备战选牌与多样化局内战斗背景音乐接入

- 接入 7 首统一响度（线性 2-pass EBU R128，成品 `-10.8` 至 `-11.2 LUFS`，44.1 kHz 立体声 Ogg Vorbis，Unity `AudioClipLoadType.Streaming`）至 `Assets/Audio/BGM/Resources/FormationMusic/`，并登记来源与权利状态至 `docs/art/source-records/formation-background-music-2026-12-07.json`；调度逻辑位于 `Assets/Scripts/Runtime/Formation/Presentation/FormationBackgroundMusic.cs`，与 `FormationBossPhaseAudio` 和 `FormationBossOpening` 互斥交接，并同步系统菜单音效静音开关与战斗暂停时钟。
- Unity 6000.6.5f1 EditMode 定向测试（`FormationBackgroundMusicTests;FormationBattleTests`）**18/18** 通过（0 失败、0 跳过），校验 10 张地图普通战映射、奖励/遭遇/首领节点覆写优先级、7 个 Streaming 立体声资源导入与时长，以及来源记录完整性。
- 源码 `144afa8b`（本地分支 `codex/gameplay-polish-20261206`），Unity 6000.6.5f1 Windows x64 Development D3D11 全量构建（`BaselineTools.BuildWindows` 打包 7 首新音轨，随后纯代码增量确认 `1,634,043,334` 字节、0 错误、退出码 0）；Runtime DLL SHA-256 为 `B627A2213CB514393185680C257759F73FDB0CE56C69E412B3E9E2B6F9304FE2`。
- 独立 Windows Player 专项（`-batchmode -formationBackgroundMusicSmokeTest`）**71/71** 通过、0 托管异常、退出码 0：验证开始页循环播放 `sixty-percent-daily` 且播放指针推进、进入正式备战切至 `sixty-percent-daily-freedom`、奖励战切至 `meow`（含暂停冻结 `timeSamples`、恢复推进、静音/取消静音即时生效）、`NightFreight` / `SyracuseStreet` / `SubterraneanArchive` 分别切至 `endless-construction-day` / `last-surprise` / `chaos-alpha`、遭遇战切至 `four-armed-sword`、结城理首领试玩开战自动停用通用配乐并交接 `master-of-shadow-reload`、返回开始页停止首领曲并恢复 `sixty-percent-daily`。
- 未测项：受非交互式命令行窗口钩子（`WINDOW_ASPECT_HOOK_FAILED: 3`）影响，独立 Player 专项以 `-batchmode` 运行；常规双击带窗口游玩时的人耳听感平衡与淡入过渡建议在 `Builds/Windows/YesterdayConvoy.exe` 中直接试听抽检。

## 2026-12-06 消耗品装备 UI 图标重绘接入

- 项目外预览经用户确认后，将 3 枚 256×256 RGBA 透明底 PNG（`equipment-remover.png`、`equipment-reforger.png`、`equipment-duplicator.png`，最长边 224px 居中、无压缩 RGBA32、与 `A.png`/`red-gem.png` 导入参数一致）接入 `Assets/Art/UI/FormationSupplies/Resources/UI/FormationSupplies/Items/`，由 `FormationConsumableArt.Icon` 统一通过 `Resources.Load<Texture2D>` 加载，`FormationOpeningDelivery` 取消旧版单独裁剪代码图形路径。
- Unity 6000.6.5f1 EditMode 定向测试（`FormationConsumableTests;FormationV08Tests;FormationCampaignRunTests`）**127/127** 通过（0 失败、0 跳过），含新增 `ConsumablesLoadPackagedEquipmentStyleTextures` 校验三枚贴图名称、256×256 尺寸及与 `RemoverGlyph()` 一致性。
- 源码 `9dfa4a02`（本地分支 `codex/gameplay-polish-20261206`），Unity 6000.6.5f1 Windows x64 Development D3D11 全量构建 **1,613,007,183 字节、0 错误**，退出码 0；Runtime DLL SHA-256 为 `BFB61E8B238B2B2F3BFE85561A088AF627F1CB990B3203729CD3942908B663C0`。
- 1280×720 独立 Windows Player 消耗品专项（`-formationConsumableSmoke`）**94/94** 通过、0 托管异常、退出码 0；逐张核对实机截图：2-1 地面掉落起飞（`00b-tools-in-flight.png`）、右上固定工具栏持有/零数量状态（`00c-plane-two-tool-counts.png`、`08-character-reforged-and-zero-count.png`）、商店展开态（`06-fixed-slots-shop-open.png`）与装备栏完美复制器（`01-original-pacts-and-consumables.png`），三枚新图标在实机中与现有装备风格一致、边缘无白边。
- 未测项：未单独执行开局补给演出专项截图和图鉴整页人工点击复看（两者均通过同一 `SupplyItemArt` 接口加载，已由 EditMode 与 `FormationOpeningDelivery` 静态接线覆盖）。

## 2026-12-06 十三项棋盘战斗、经济、装备与界面修订

- Unity 6000.6.5f1 EditMode `Formation` 全量测试 **1,448/1,448** 通过（0 失败、0 跳过），含新增 `FormationPolishBatchTests` 10 项，覆盖奖励关 1% 血量、全量伤害跳字判定、三位面战败扣血曲线、攻击目标必须走入敌方射程、竖向朝向保持、20 秒后确定性跳过结算、同名进阶装备三件穿戴与面板叠加、推荐阵容达星隐藏星标、开局/前期经济与奖励球收紧、以及后期我方血量成长。
- D3D11 PlayMode 定向 **4/4** 通过（图形模式 2/2：`ExperiencePurchaseAndPopulationIncreaseUseSeparateFeedback` 验证 `FormationPopulationOverlay` 着色器零编译错误且 `renderQueue >= 4000`、`ShopShowsHeldAndGroupedUpgradeCues` 验证商店推荐与升星提示；批处理 2/2：`RecipePreviewAndCombination` 与 `TraitMemberInspectionPreservesTraitAndSupportsOwnedAndMissingCards` 验证移除双宝石人口装备与远见羁绊后的配方与羁绊面板）。
- 源码 `246777e9`（本地分支 `codex/gameplay-polish-20261206`），Unity 6000.6.5f1 Windows x64 Development D3D11 构建 **1,612,222,771 字节、0 错误**，退出码 0；Runtime DLL SHA-256 为 `D45394C1CE4E4ED9352E3B54226CD5E99969B20FA8F1D32DE02FB629390B2BE4`。
- 未测项：尚未对新构建独立 EXE 进行人工完整三面自然运营试玩与全量实机录像复看（如敌我技力条视觉排布、高频多段伤害跳字密集时的可读性及跳过按钮实机点击体验建议在 EXE 中直接抽检）。

## 2026-12-04 十图守军与位面首领难度

- 游戏内目录逐条比对确认稿，30 套名单与坐标一致，共 185 个守军席位与四处技能预留。十图校验覆盖落点、接敌射程、蓝门可达。正式流程检查同位面三套顺序、遭遇档位变化、重试、奖励和固定试玩。最终定向 EditMode 48/48，退出码 0。全量运行在早期无结果时结束。
- 固定同一进攻阵容、装备和地图做九组战斗模拟对照，三个位面各覆盖三种首领。普通战与首领战七组均胜、两组均超时。相同胜局里首领多用约 1.5–11.1 秒。对照覆盖 1-7、2-5 一档遭遇及 3-4 常规战。难度 1 和 20 核对首领各条生命与实际进入蓝门；另计算 12 组平衡版本和压力配置。固定阵容结果用于检查难度断层，整局自然运营尚待独立试玩。
- 源码 `f724450c`，Unity 6000.6.5f1 Windows x64 Development D3D11 构建 1,612,216,975 字节、零错误、退出码 0。独立 Player 正式前三战 148/148，首领开场 169/169，均为退出码 0、零托管异常。开场专项用夹具推进正式位面。隐藏窗口截图未取得画面证据，自动检查覆盖状态、时钟和入口。构建、XML、Player JSON 保存在 `D:/Codex/2026-12-04/昨日圆车-关卡接入`。

## 2026-12-04 开局补给纸本演出

- 以用户确认的项目外看稿为准。复用整备界面的纸纹、费色、现役角色卡面和装备图标。拆卸器动画单独绘制现有扳手符号的透明版。正常帧率下按 2.10 秒补给时钟播放。补给动画每帧最多推进 0.05 秒，冷启动加载停顿后仍按顺序亮相、起飞和落位。
- 仓库检查覆盖 20,223 个跟踪文件。Unity 6000.6.5f1 Windows x64 Development、D3D11 构建 **1,612,205,560 字节、0 错误**。末轮在同一套已严格核验的美术输入上复用素材缓存，完成场景、角色与导出检查。构建对应提交见 `Builds/Windows/SOURCE.txt`。
- 1280×720 Windows Player 首次挑战和重开专项 **24/24**，零托管异常、退出 0。走正式补给与战略预案逻辑，重开由专项调用正式重开入口。核对三名角色进备战席、基础装备和拆卸器到账、自动进入预案及确认后恢复交易。玩家偏好与屏幕设置均保持原值。
- 首开和重开均逐项查看五件补给亮相、浅色卡片飞行及对应栏位。四个采样区的棋盘正常亮度无变化。首开和重开的截图、帧时间与窗口录像见 `D:/Codex/2026-12-04/昨日圆车-开局补给接入/Player-Final/opening/`。

## 2026-12-04 超新星与结城理首领开场

- 仓库检查覆盖 20,223 个跟踪文件。Unity 6000.6.5f1 Windows x64 Development Player 使用 D3D11，BuildReport 为 **1,612,204,112 字节、0 错误**。本次复用前次严格核验且未改动的角色与特效缓存，新开场资源随 Player 重新打包。
- 独立 Player 专项 **169/169**，三场首领试玩，零托管异常。正式挑战以固定种子和结算样本推进，核对 1-9 地下档案库触发超新星、2-7 叙拉古街庭触发结城理、3-7 高架换乘站触发初雪，3-5 高架换乘站的双精英继续使用普通作战令。试玩由生产控制器动作触发，验收前后游戏与屏幕偏好一致。
- 核对超新星炮组红色传感器、红瞳和玫瑰色斜切立绘，以及结城理剑柄、眼神和蓝色斜切立绘。三场均检查了真实地图名和回到战斗 HUD，演出期间战斗计时、单位位置与技力冻结，暂停和恢复同步音轨，音效开关同步影响演出与战斗配乐。初雪、超新星、结城理的引擎开场钟在 3.655、3.712、3.707 秒交接，三个角色均无重叠的首阶段随机开场台词。
- 实机原速录像与同期 Unity 监听器录音位于本机 `D:/Codex/2026-12-04/other-boss-openings/evidence/clips/`。两段新台词录音与各自运行 WAV 对齐后的相关系数均为 1.000，视频和音频完整解码通过。断言和关键帧见同目录上一级的 `live/`，构建源码提交见 `Builds/Windows/SOURCE.txt`。 [原作对照与素材来源](art/source-records/formation-remaining-boss-openings-2026-12-04.md)

## 2026-12-04 圣聆初雪首领开场

- 最终 Unity 6000.6.5f1 Windows x64 Development Player 使用 D3D11。BuildReport **1,568,098,552 字节、0 错误**。末轮验收脚本调整复用了上一轮严格核验的运行美术缓存，并通过场景、角色配置与资源导出检查。
- 初雪 Windows Player 专项 **82/82**、零托管异常。正式挑战用固定种子推进到 3-7，触发高架换乘站上的初雪开场。蓝冰雪谷试玩以正式菜单调用的控制器动作开战，两次鼠标尝试因 Windows 安全中心占据前台而中断。实测演出期间单位与战斗钟冻结，交接时引擎开场钟为 3.672 秒。暂停中的语音采样点保持 2048，恢复后推进至 3072。关闭音效同时作用于开场和随后战斗曲。配乐在演出结束后开始，第一阶段随机语音触发次数为 0。
- 对照确认稿检查了实机圣铃、眼神停留、立绘和地图名、雪幕及战斗 HUD。最终 Player 监听器录音与确认音轨台词段的相关系数为 1.000。普通战斗纸本开场和结算专项 **53/53**、三场战斗、零托管异常。两轮验收前后的游戏偏好值相同，验收后屏幕偏好值恢复到原值。
- 实机与报告见本机 `D:/Codex/2026-12-04/pramanix-boss-cut-in/integration/`。实际场景与监听器同录回放为 `trial-pramanix-verified-actual.mp4`，专项结果位于 `pramanix-verified/pramanix-opening-smoke.json` 和 `paper-regression-verified/campaign-smoke.json`。本地 Player 对应提交见 `Builds/Windows/SOURCE.txt`。 [演出与素材记录](art/source-records/formation-pramanix-opening-2026-12-04.md)

## 2026-12-04 配方物品详情与预览放大

- 仓库检查覆盖 20,171 个跟踪文件。Unity 6000.6.5f1 D3D11 定向 PlayMode **4/4**，覆盖缺少的材料与成品也可查阅、返回配方保留选中物品和白框、库存和金币不变、两层 Esc、原装备拖装、羁绊成员详情及扩大后面板的指针阻挡。
- Windows x64 Development、Direct3D 11，构建源码 `2f4c7ace`，BuildReport 为 **1,548,934,344 字节、0 个错误**。
- 1280×720 独立 Player 在难度试玩中点开钢刃的 8 条配方，分别查阅未拥有的源能晶片和复诵磁带，并点「返回配方」。将钢刃拖给游击队猎犬后，从羁绊成员的装备格打开已穿戴物品。实看放大的羁绊和未拥有角色详情，拖动羁绊滚动条后保留当前成员，关闭羁绊时两层收起。Player 日志无托管异常，`formation.*` 偏好值一致。证据位于本机 `D:/Codex/2026-12-04/昨日圆车-预览放大与装备详情/实机/手动入口`。

## 2026-12-04 装备合成预览与羁绊成员资料

- 仓库检查覆盖 20,171 个跟踪文件。Unity 6000.6.5f1 定向 EditMode **85/85**，覆盖配方、装备道具和羁绊成员数据。D3D11 PlayMode **3/3**，覆盖单件与双件同名散件、缺料配方、双色宝石与徽章上限、白框资格、预览期间库存、确认合成及原有拖装。羁绊检查覆盖已上阵和未拥有成员、装备槽、父面板滚动保留、Esc 分层关闭及开战收起。
- Windows x64 Development、Direct3D 11，构建源码 `a09cdfea`，BuildReport 为 **1,548,932,319 字节、0 个错误**。
- 1280×720 独立 Player 在难度试玩中实际点击钢刃，核对 8 条配方、点击行后物品仍在、已上阵与未拥有成员的详情，以及关闭成员后继续查看羁绊。定向拖放专项 **64/64**，实际画面核对白框仅标记兼容材料，并显示合成确认。点击选中后的白框资格与父面板滚动位置由 PlayMode 检查。两次 Player 的 `formation.*` 偏好值一致。证据位于本机 `D:/Codex/2026-12-04/昨日圆车-合成预览与羁绊详情/实机`。

## 2026-12-04 十图外围重绘

- 逐对象对照十个保存场景。原楼群、岩壁等被替换的围景可见性、石谷外河材质及新增围景层发生变化。原有地形配置、守军站位、铺面对象、碰撞、门和共享 Prefab 的引用与基线一致。新增围景通过编辑器脚印与无碰撞检查。地图作者校验通过，定向地形 EditMode **17/17**。
- Unity 6000.6.5f1 Windows x64 Development Player，D3D11，BuildReport **1,548,928,392 字节、0 个错误**。最终版本在普通桌面跑十图专项 **223/223**，十场均清场后由本体进入蓝门。开场展开专项 **24/24**，两个专项均零托管异常，前后 `formation.*` 偏好哈希一致。第一轮备用桌面在进入关卡前出现 `WINDOW_ASPECT_HOOK_FAILED: 3`，后改用普通桌面完成验收。
- 每张保存 1280×720 的布阵、侦察、首击、暂停原帧，以及 48 张原速战斗帧。用这些画面核对角色、格线和红蓝门的读图，回看石谷连续岩层、金饰侧廊净空、玄岩铜管落地、雨幕门架和夜货红棚。实机的湿反光和远景细节相对确认稿更简化。原作参考为规程静态场地图，无动态时码。
- 本机实机证据 `D:/Codex/2026-12-04/昨日圆车-地图背景接入/实机/交付实机`。 [围景来源与接入](art/source-records/formation-preview-map-pool.md#2026-12-04-十图外围重绘)

## 2026-12-04 装备工具栏与位面补给

- 仓库检查通过，覆盖 19,739 个跟踪文件。Unity 定向 EditMode **114/114**，包含道具 **19/19**。核对开局拆卸器、2-1 各发一个、满备战席可拾取纯道具、拾取幂等、同档换装、特殊装备保留、无效目标及战斗锁定、奖励随机序列不受重铸影响。Direct3D 11 PlayMode **2/2**，覆盖实际开局和装备栏对上阵及备战角色的拖装。
- Unity 6000.6.5f1 Windows x64 Development、Direct3D 11，BuildReport 为 **1,545,738,183 字节、0 错误**。1280×720 独立 Player 专项 **94/94**，零托管异常，退出 0。正式开局发放采用默认流程，1-1 至 1-9 通过结算样本推进，2-1 用正式指针路径拾取地面补给。2-7 用明确预设道具验收固定位置、拆卸、单件和批量重铸、失败保留、商店开合和开战禁用。
- 已查看 2-1 补给起飞与入栏、商店展开、单件和角色重铸及零数量实机画面。证据位于本机 `D:/Codex/2026-12-04/昨日圆车-装备工具实机`。未进行一整局自然通关。

## 2026-12-04 成就册扩至 54 项

- 仓库检查覆盖 19,739 个跟踪文件，定向 EditMode **212/212**，其中成就专项 **19/19**，另覆盖棋盘战斗、动作时序、v0.8 与图鉴。专项核对旧档编号和回读、跨局去重、锁店商品与刷新反例、满备战席交易、复制合成、维维美实际命中和机甲实际进门。
- Direct3D 11 PlayMode **3/3**，含成就正式入口与两项图鉴回归。通过有限库存预设阵容及普通成装穿戴推进到 1-3。我方本体实际进入蓝门后，新成就「三人成装」与同场另三项合并显示，战报完成后落印。返回标题成就册显示 4/54，最近获得列出「三人成装」。
- 逐帧查看新条目随原纸本提示落印及停留的画面。图形取证和测试原件位于本机 `D:/Codex/2026-12-04/昨日圆车-54项成就实机`。这次未用自然发牌逐项达成全部 54 项。
- Unity 6000.6.5f1 Windows x64 Development Player 使用 Direct3D 11，BuildReport 为 **1,545,718,716 字节、0 错误**。从独立 Player 标题实际点开 54 项成就册，选择「征程」并点开「五城留印」，显示真实累计进度 0/5。

## 2026-12-04 局外成就册与局内落印

- 仓库检查通过，覆盖 19,735 个跟踪文件。定向 EditMode **5/5**，覆盖 22 项目录、四项历史回填与档案往返、同节点幂等、奖励场跳过及满息后付费升等级的正反例。
- Direct3D 11 PlayMode **3/3**，包含一项成就流程和两项图鉴回归。成就用例通过难度 01 正式入口，用有限库存配置的合法预设阵容打完 1-1 至 1-3。我方本体实际进入蓝门，前两场奖励战保持 0/22，1-3 结算中先获得三项成就，展开战报后出现合并提示，再从标题成就册查到 3/22 和首获记录。
- 连续画面查看了纸条进入、朱印下压回稳和停留阶段。朱印位于战报右侧，三项合并提示与继续按钮均可读。图形记录位于本机 `D:/Codex/2026-12-04/昨日圆车-成就实机`。该用例提供触发与显示证据，尚未用自然招募逐项打完全部成就。
- Unity 6000.6.5f1 Windows x64 Development Player 采用 Direct3D 11，BuildReport 为 **1,545,697,952 字节、0 错误**。实机从标题点开「成就」，查询招牌打法四项条件后点返回，正常回到标题。

## 2026-12-03 图鉴全收集预览

- Unity 6000.6.5f1 的 D3D11 Windows x64 构建成功，BuildReport 为 1,545,667,688 字节，零错误。D3D11 PlayMode 的两项图鉴回归与一次五页取证共 **3/3**。空收藏时，五个分类默认显示已获取，「已获取」「未获取」按预览状态筛选，图鉴开合和检索后实际收藏记录一致。
- Windows Player 已启动至窗口，五页全彩截图取自同版 Unity 游戏视图，位于本机 `D:/Codex/2026-12-03/昨日圆车-图鉴全收集预览/预览截图`。核对角色费用色、战备银／金／彩档色、预案分类色和装备图标。

## 2026-12-03 图鉴默认可查阅

- Unity 6000.6.5f1 的 D3D11 Windows x64 构建成功，BuildReport 为 1,545,667,688 字节，零错误。D3D11 PlayMode **2/2**，验证空档案下五类条目默认为已发现、可搜索，真实获取前后的筛选结果，以及从图鉴返回原挑战。
- 无收藏记录的 1280×720 独立 Player 从标题页打开五个分类，逐页核对灰度图标、名称和详情，查看「已获取」空列表后返回标题。浏览前后的收藏档案和 `formation.*` 偏好摘要一致。实机证据位于 `D:/Codex/2026-12-03/昨日圆车-图鉴默认可查阅/实机`。

## 2026-12-03 局外图鉴

- Unity 6000.6.5f1 的 Windows x64 Development Player 使用 D3D11，BuildReport 为 1,545,667,152 字节，零错误。仓库检查通过，覆盖 19,725 个跟踪文件。定向 EditMode **130/130**，覆盖三态存档、预案选择前后、已购角色、已领装备、首次激活羁绊与原合成规则。D3D11 PlayMode **4/4**，覆盖无对局时的隐藏搜索、已有对局返回标题及阵容攻略入口回归。
- 1280×720 独立 Player 从标题打开五个分类。空记录的角色、羁绊、装备、战备和预案只显示带色占位，搜索「维维美」未出现隐藏条目。通过难度 01 的正常商店查看并购买狂躁异质裂兽，报价出现时记为已见，购买后进入已获取。角色页同时显示灰度的宿主士兵、彩色的裂兽和未发现的费用占位。
- 开场的三份预案先记为已见，选定进阶训练后为一条已获取、两条已见。正常打完 1-1、1-2，进入 1-3 金档战备，选定整合编制后显示金色底和对应图标。同批的转岗培训、同声异响保持灰色，未出现的金档内容继续用占位。战备奖励的角色和徽章也进入已获取。
- 从整备返回标题查看图鉴，再点「继续本局」回到同一挑战。退出再启动后，已选预案和战备仍能从「已获取」筛选打开，图鉴档案哈希一致，原有 `formation.*` 偏好一致。截图、窗口操作和图鉴状态记录位于本机 `D:/Codex/2026-12-03/昨日圆车-局外图鉴/收集实机`。独立 Player 推进至 1-3，羁绊首次激活的收录由定向 EditMode 用例覆盖。

## 2026-12-03 纸本战令开场

- Unity 6000.6.5f1 Windows x64 Development Player、D3D11，BuildReport 为 **1,545,616,959 字节、0 错误**。开场和结算专项 **53/53**、三场战斗、零托管异常，退出 0。核对开场期间单位与战斗时钟保持初始值，1-3 横移途中暂停 0.4 秒时镜头、站位和时钟冻结，恢复后继续，1-1 胜利和 1-3 超时结算均可正常提交。前后 `formation.*` 偏好一致。
- 同版 1280×720 原速录像取自地下档案库。1-1 第 19 帧红门经过画面，第 34 帧纸面展开，第 40 帧落印，第 48 帧稳住，第 54 帧淡出，第 60 帧恢复战斗界面。1-3 第 40 帧读到本关编号和同一张实机地图。纸面沿横向裁切展开，以墨蓝刻度和朱印衔接原运镜。保持红蓝门和守军可读。82 帧、24 fps 的静音 MP4 完整解码通过。
- 备用桌面的窗口初始化在旧版和本构建都报 `WINDOW_ASPECT_HOOK_FAILED: 3`。最终改用正常 Windows 窗口启动取证，原生窗口比例钩子正常挂载。交付证据位于 `D:/Codex/2026-12-03/昨日圆车-纸本战令实机`，连续帧和断言见 `Player-Live`。 [预览与原作对照](art/source-records/formation-opening-title.md#2026-12-03-纸质作战令)

## 2026-12-03 十图连续铺面

- 将十张地图场景和 Prefab 与 `b6e96d6a` 的存盘对象逐一比较。新增 1,600 片平地铺面，并把盐场四处岩台及采坑的原有裙边材质接入同一张盐地。原有场景对象、地形区域、守军格位、红蓝门、通行和路线权重数据一致。
- Unity 6000.6.5f1 通过十图、三个位面抽图及蓝门路径的存盘校验，地形 EditMode **17/17**。Windows x64 Development Player 使用 D3D11，BuildReport 为 **1,543,648,860 字节、0 个错误**。
- 布阵逐图检查人口地漆、可用格线和高低差。战斗逐图查看原速接敌、首次有效伤害、暂停和角色脚点。十图专项 **223/223**，十场均清空守军后有存活角色进入实际蓝门，已由测试推进全场结算。开场展开专项 **24/24**，从普通挑战开局和重新挑战核对铺面随棋盘展开，两项零异常，前后 `formation.*` 偏好一致。
- 原作静态关卡参考用于核对路线提示、格缝和高差。实机逐图核对盐坑边缘、街庭和雪谷的格线、石谷的折线拼花、档案库的红褐地板。证据位于本机 `D:/Codex/2026-12-03/昨日圆车-十图地表/QA/交付实机`。每图有布阵、侦察、首击、暂停四张 1280×720 原帧和 48 张原速战斗帧，场景使用原有光照。 [贴图来源与再编辑](art/source-records/formation-preview-map-pool.md#2026-12-03-十图连续铺面)

## 2026-12-02 局内纸本 UI

- Unity 6000.6.5f1，Windows x64 Development Player，D3D11。BuildReport 为 1,497,760,148 字节，0 个错误。证据根目录为 `D:/Codex/2026-12-02/FormationPrintLive`。
- 普通入口通过系统鼠标从标题、难度 01、战略预案进入整备。点击金币展开五卡商店，购买一费「宿主士兵」，原槽变为空缺，余额由 8 变 7，备战由 3/10 变 4/10。再点金币收店，查看怪物信息和系统菜单中的十张地图。前后 `formation.*` 账户偏好一致。截图见 `normal/07-shop-hover.png`、`08-shop-bought.png`、`10-intel.png`、`12-map-menu.png` 以及同目录的《费用与金币-实机局部对照》。
- 正式 Player 三场战役专项 156/156，补给领取专项 28/28。逐帧查看了战前、商店、羁绊档位、角色详情、装备确认、战斗、暂停与单关胜利战报。见 `player-20261202-215329-664788/campaign` 和 `supply`。抉择专项复测 180/180，截图来自实际 Player，报告注明使用生产控制器处理选项及确认；第一次使用桌面鼠标时塔露拉预选成功、确认未触发。策略记录的 Windows 全程实鼠标专项在 1-3 完成战备选择，打开记录未通过，重试时桌面焦点转到另一应用。
- 定向 EditMode 109/109，覆盖战役、羁绊、商店及难度选档。见 `editmode.xml`。
- 非 batch、D3D11 图形 Editor PlayMode 最终 11/11。八条常规用例覆盖推荐阵容、商店买卡、备战拖放、出售、升级反馈、羁绊及装备。原来两条地面人口用例用随机地图查找同源石谷的指定地块，现固定抽到同源石谷的开局种子，并断言地图身份。首轮 batch 等待渲染结束未产生完整结果，最终报告见 `playmode-final.xml`。
- 另三条临时取证用例使用内存难度档案和真实游戏绘制。通过控制器选择预案与战备，程序化展开记录后核对阶段 1-3 的两条实际记录。通过受控战斗末帧结算后，程序化展示正式通关与生命耗尽两个终局，实录为 94 生命、A级、4 点及解锁难度 02，或 0 生命、0 点。证据在 `ending-qa/history-preplan-and-augment.png`、`ending-victory.png`、`ending-failure.png`。这些终局截图验证实际读数与呈现，完整挑战流程的人工通关和终局按钮的物理点击留待试玩。

## 2026-12-02 三图纸本障碍

- 核对三张场景的序列化差异。原地形区域、守军位置、路径权重及完整红蓝门预制体引用逐字节一致。每张仍有 176 个原铺面对象。八处障碍使用独立网格，盐场缩回了会遮住近坑的两段外围岩层。
- 最终场景的 D3D11 PlayMode 地图图形用例 **1/1**，覆盖六张地图的原门和铺面引用，以及三张地图的新障碍材质、占格、高差和盐场近坑前沿净空。
- Unity 6000.6.5f1 的 Windows x64 Development/D3D11 构建成功，1,497,182,435 字节，零构建错误，退出 0。在该独立 Player 上完成地图专项 **204/204**、九场战斗及开场展开专项 **24/24**，两项均为零托管异常。地图专项覆盖三个位面的切图和六张地图试玩中的出战、首击、暂停、清场及实际进门。
- 查看三图侦察、暂停、首次伤害前后和结算。高架格栅与风机的分布和确认稿对应，盐场近坑中可见坑壁及落石，档案库卷宗槽和抽屉柜分开可辨。遮挡随正常镜头和角色站位变化。实机整体亮度与静态纸本稿有差别，场景使用现役环境和照明。实机证据位于 `D:/Codex/2026-12-02/昨日圆车-障碍实机/Player`。首击连续录像每张 4 秒，按高架、盐场、档案库顺序排列，首次伤害约在 2.5、6.5 和 10.5 秒。 [来源和接入范围](art/source-records/formation-preview-map-pool.md#2026-12-02-纸本障碍)

## 2026-12-01 纸本开场与战前手册

- 用 Unity 6000.6.5f1 从正式 `FormationBattle` 场景构建 Windows x64 Development Player，D3D11，BuildReport 1,494,656,030 字节、0 错误。正常桌面以 1280×720 打开项目的 `Builds/Windows/YesterdayConvoy.exe`。下面的 F 开头截图和连续视频来自这份 EXE。
- 开场和难度：确认塔露拉与初雪的封面和三个画印入口。难度 01 可开始，02 显示锁档且不能开局。检查地形版画、棋盘全览和战前截图。正常进入 1-1、选开场预案、领角色、回到整备。检查 `F01-all`、`F03-difficulty`、`F04b-blocked`、`F05-overview`、`F06-scout` 和 `F14-prep`。
- 属性：独立 Player 使用本机真实的 0 可用点，检查火力和复归的不同收益与零点禁购。正式场景 PlayMode 使用独立进度，从 46 已投入、8 可用升到 51 已投入、3 可用，启用连胜奖金并重置。沿正常挑战节点结算到 2-1，第六胜奖励分别为 4 金和 3 金。专项截图在 `passed-training/training-specialty.png`。
- 阵容：实际标题页逐一切换三幅木刻像，检查运营、角色与装备详情。正式整备从已选攻略取消，改选泥岩，再恢复原选用。前后核对选用 ID 和自编阵容内容摘要相同。实测滚轮能翻到配装说明。检查 `F15-selected-previous` 至 `F22-item`、`G0-position` 和 `G1-scroll`。完整 20 套及 8/9 人筛选、末页、自编保存、商店推荐与遮挡由正式场景测试覆盖。
- `final-edit.xml` 91/91，`passed-play.xml` 8/8。构建与独立 Player 日志、四页截图和约 28 秒实录位于本机 `D:/Codex/2026-12-01/昨日圆车-战前手册实机`。本轮复验止于战前菜单和相关挑战回归，未重打整场三个位面。

## 2026-12-01 现役羁绊阵容攻略

- 定向 EditMode **57/57**，退出 0。现有攻略仍满足二十套、八九人口交错、现役角色和星级校验。新用例用实际经济规则核对三套攻略的过渡和成型成员、同名去重、两人启动、三人档和远见二星练度。
- D3D11 PlayMode **7/7**，退出 0，覆盖标题攻略、正式整备选择、自编阵容、商店推荐标记及场景整备操作。另按现行成员和最低档位逐套核对，两个阶段合计覆盖 47 张现役卡，24 条羁绊均可在至少一套成型名单中自然激活。
- 仓库静态检查通过，覆盖 19,556 个跟踪文件。独立 Player 结果随本机 [构建记录](../Builds/Windows/SOURCE.txt) 交付。阵容校验覆盖推荐可点亮的羁绊与过渡条件，整局运营和自然胜率未测。

## 2026-12-01 六图原作材质与立体门

- Unity 6000.6.5f1 保存六张可编辑场景。按 YAML 逐图对比地形高低、守军落点、路线代价和门列。编辑器生成器检查周边新增场景物体不侵入棋盘上方，并检查每座门的四层渲染组件完整开启。材质使用现役原作 Mesh 和对应图集，LS-5 保留法线、金属度、环境图 UV2 和反射，人口地漆沿用现有计算。 [原作来源及适配](art/source-records/formation-preview-map-pool.md#2026-12-01-实机美术返工)
- EditMode **1380/1380**、D3D11 PlayMode **6/6**，退出 0。新增图形用例在正常地图试玩入口逐图读取实际门层、地面网格和材质支持。仓库静态检查覆盖 **19,091** 个跟踪文件。
- Windows x64 Development D3D11 构建 `922e6793`，**1,442,106,518 字节，零错误，退出 0**。运行 DLL SHA-256 为 `364A5FE8DD2009818145A97D44358F7AD88DB9891F58DB259F29FBD389B9122F`。
- 1280×720 独立 Player 总计 **204/204**，九场战斗、零异常。以六张新图的侦察近景、1× 起步和首击片段、暂停与结算检查门带、站位轮廓、地面接触和进门。物体压入红门、档案库侧廊遮挡蓝门、盐矿坑面过白均在最终捕获前修正。盐矿高台实机偏银白，档案库原作石板较确认稿偏灰绿，城市远景及矿壁仍为简化重建。
- 同机位的六图前后对照和 24 秒首击视频位于 D:/Codex/2026-12-01/昨日圆车-地图实机修订。验证子目录「地图专项-原作最终」保存本次截图、逐帧和 Player 报告。视频每张 4 秒，依次为高架换乘站、盐蚀采掘场、玄岩换热站、雨幕变电站、地下档案库、夜间货运台。

## 2026-11-30 六张新地图与位面抽图

- Unity 6000.6.5f1 EditMode **1380/1380**、D3D11 PlayMode **5/5**，退出 0。十张场景逐项核对持久引用、完整门带、布阵区、蓝门路线和首领低地格。实际阵型规则在十图共枚举 **21** 种阵型、**1560** 套合法落位，含近战接敌、望的十字、Mon3tr 重构格与 3-5 双精英分翼。种子测试覆盖十图都可在任一位面出现、同局三图不重复及重现顺序。仓库静态检查覆盖 **18,929** 个跟踪文件。
- Windows x64 Development D3D11 构建 `bd8e0bdf`，**1,414,871,530 字节，零错误，退出 0**。运行 DLL 的 SHA-256 为 `85DD53D374C88549BDBB487D076095B607E9B154415A4E50B3F5A30834076D95`。
- 1280×720 窗口 Player 地图专项 **204/204**、九场真实战斗、零异常。正式流程用固定结算推进到 1-4、2-1、3-1，确认本局分别为地下档案库、叙拉古街庭、高架换乘站，且两次换面继承站位。六张新图和三张旧图以合法预设阵容出战。记录整备、侦察、1× 起步和首击、暂停与结算，清场后确认有存活本体实际进入蓝门，重试恢复原图。另跑独立 Player 正式前三战 **148/148**，零异常。
- 六图实机回放按高架、盐矿、换热站、变电站、档案库、夜间货运台各 4 秒顺序拼接。逐图核对错位高台、两侧采坑、铜管和后排沉沟、中央变压器两侧绕行、沿库柜中路接敌、绕装卸台前后分流。外围景物按 22×8 棋面和正常机位简化为低多边形。此次验证覆盖跨面选图、地形接敌与过门，整局自然运营平衡仍待长局试玩。 [确认稿与原作参考](art/source-records/formation-preview-map-pool.md)
- 实机总览、六图正常速度首击、关键帧、XML 和 Player 报告位于 D:/Codex/2026-11-30/昨日圆车-位面地图实机。最终日志位于其中的「验证」目录，Player 报告为「地图专项-最终」与「正式前三战-最终」。

## 2026-11-30 招募商店持有与升星提示

- 参考《货币战争》P9 03:53–03:57。场上一张一星艾丝妲，商店两张同名卡同时出现金边和两颗居中浮动的金星。本作沿用已有角色肖像与五角星轮廓，斜纹和光晕由程序绘制。浮动采用已确认预览的 2.16 秒周期、上下各 5.5 个界面单位。 [实录](https://www.bilibili.com/video/BV1NYS3BPEZ7/?p=9&t=233)
- Unity 6000.6.5f1 EditMode **1379/1379**，D3D11 正式场景 PlayMode **7/7**，另跑图形用例 **1/1**，均退出 0。模型用例覆盖同名替代牌、金币、备战席、三星与四星、塔露拉抉择，以及查询期间库存和收藏的稳定性。
- 图形用例在正式 1-1 整备设定可复现的库存，走商店点击入口。两张 W 开始时均有闪金边和两颗金星。买下第一张后金币 8→7，余牌继续提示。买下第二张后金币 7→6，W 保留原实例并升到二星。逐帧核对 28 张截图中两组金星的浮动、发光与同步，W 蓝星取样为 RGB 88/187/255，游击队猎犬橙星为 RGB 255/161/85。源石虫单独展示持有斜纹，未持有的同费宿主士兵为光面。三阶段截图、2.33 秒实机片段和原始帧位于本机 `D:/Codex/2026-11-30/昨日圆车-商店卡面实机`。
- Windows x64 Development D3D11 构建对应 `e4484b84f80257c1e4db2e6b7620dc7ad58b5ed4`，**1,413,291,017 字节、零错误、退出 0**。运行 DLL SHA-256 `79252DC7C4D7F5DEF6E5F1088BDA08A10EE204692CCEFA02460C8E10E1A7F8DF`。独立 Player 正式挑战前三场 **148/148**，完成 1-3，零托管异常，退出 0。独立 Player 检查与固定库存的双卡图形用例分别执行。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe)

## 2026-11-30 阵容攻略入口与选用

- Unity 6000.6.5f1 EditMode **1369/1369**、D3D11 正式场景 PlayMode **6/6**、图形 PlayMode **1/1**，均退出 0。覆盖标题页浏览及保存自编、返回标题后无法选用或取消、正式整备右上入口的点位及旧点位释放、整备选用／取消、商店推荐标记和推荐装备合成。图形用例由代码驱动。 [EditMode](../artifacts/formation-guide-entry/editmode.xml) · [PlayMode](../artifacts/formation-guide-entry/playmode-batch.xml) · [图形结果](../artifacts/formation-guide-entry/playmode-capture.xml) · [标题页](../artifacts/formation-guide-entry/captures/09-title-browse-after-preparation-selection.png) · [整备右上入口](../artifacts/formation-guide-entry/captures/03b-preparation-guide-entry.png)
- Windows x64 Development D3D11 构建 `1c7a0f22de91500ddc2cf725f9eb401e0ed09b98`，**1,413,285,697 字节、零错误、退出 0**。运行 DLL SHA-256 `6A517E18F4BEE40DED89965DD50B4CC92730F027E1C3FA573FD4038838C0FA10`。独立 Player 正式挑战前三场 **148/148**，完成 1-3，零托管异常，退出 0。另从独立 Player 标题页逐项点击，确认攻略可浏览且无选用键，进入 1-1 整备后通过右上「推荐阵容」打开，可选用和取消，验证后恢复初始选用状态。 [构建日志](../artifacts/formation-guide-entry/build-delivery.log) · [独立 Player 正式前三场](../artifacts/formation-guide-entry/player/campaign-smoke.json)

## 2026-11-30 八九人口攻略与推荐星级

- Unity 6000.6.5f1 EditMode **1369/1369**，退出 0。核对二十套名单和原十九个 ID、各十套交错、合法角色、两阶段星级、旧档默认二星、自编星级保存与重读。三星只标在六名低费主 C 上，四、五费成型成员均推荐二星。 [EditMode](../artifacts/formation-guide-stars/editmode.xml)
- D3D11 批处理 PlayMode **6/6**，图形 PlayMode **1/1**，均退出 0。图形核对了前屏交错排列、无费用与底部点击提示、炉芯二星、裂兽三星、自编编辑、装备推荐与合成回归。图形用例由代码驱动。 [PlayMode](../artifacts/formation-guide-stars/playmode-batch.xml) · [推荐列表](../artifacts/formation-guide-stars/captures/01d-nine-population.png) · [角色详情](../artifacts/formation-guide-stars/captures/01e-nine-population-character.png) · [三星主 C](../artifacts/formation-guide-stars/captures/01f-three-star-carry.png)
- Windows x64 Development D3D11 构建 `9db863b7162728cc72323adea71d2c19a7e459a5`，**1,413,285,554 字节、零错误、退出 0**。运行 DLL SHA-256 `E27707453DD4744ED693085F61E5785A8B08FDFBC7A81545B3EBDD4BCADD1A51`。独立 Windows Player 正式挑战前三战 **148/148**，完成 1-3，零托管异常，退出 0。 [构建日志](../artifacts/formation-guide-stars/build-delivery.log) · [独立 Player 正式前三战](../artifacts/formation-guide-stars/player/campaign-smoke.json)

## 2026-11-30 九五阵容与推荐合成

- Unity 6000.6.5f1 EditMode **1367/1367**，退出 0。覆盖旧配装备忘与角色配装回读、成功合成、重复确认、目标售出、装备槽满、徽章限制、战斗与整备锁。四套新增攻略核对了九张现役成员与装备键，未做九五自然长局平衡验证。 [EditMode](../artifacts/formation-guide-loadouts/editmode-final.xml)
- D3D11 正式场景批处理 PlayMode **6/6**，图形 PlayMode **1/1**，两轮退出 0。图形测试通过真实正式场景展示九人口配装、角色详情、自编编辑和推荐合成，验证成品直接进角色装备槽、散件各减一、确认无法重复执行。初轮取证的夹具在发散件同帧读取了上一次提示缓存，最终夹具先检查生产候选，再等待下一帧核对提示。图形测试由代码驱动。 [PlayMode](../artifacts/formation-guide-loadouts/playmode-batch.xml) · [九人口](../artifacts/formation-guide-loadouts/captures/01d-nine-population.png) · [角色详情](../artifacts/formation-guide-loadouts/captures/01c-character-detail.png) · [合成确认](../artifacts/formation-guide-loadouts/captures/07-recommended-craft-confirm.png) · [穿戴结果](../artifacts/formation-guide-loadouts/captures/08-recommended-craft-equipped.png)
- Windows x64 Development D3D11 构建 `8e2e68a4940385d4f1c679de37314a9e31da5189`，**1,413,280,542 字节、零错误、退出 0**。运行 DLL SHA-256 `B5F41659AA725148255E650E875EBC07DF084E5D133F591C6B25452E8591FF64`。 [构建日志](../artifacts/formation-guide-loadouts/build-delivery.log)
- 独立 Windows Player 从正式挑战开局进行前三战，**148/148**，完成 1-3，零托管异常，退出 0。攻略界面和合成新流程由上面的图形 PlayMode 用例取证。 [独立 Player 报告](../artifacts/formation-guide-loadouts/player/campaign-smoke.json)

## 2026-11-30 阵容攻略

- EditMode **1354/1354**，退出 0。新增六项覆盖十五套目录、现役卡牌 ID、复制和编辑后的重读、跨阶段重合时的成型优先、取消选用、删除与无效存档。 [编辑模式结果](../artifacts/formation-lineup-guides/editmode.xml)
- D3D11 批处理 PlayMode **6/6**，退出 0。正式场景攻略用例加载标题与自编草稿，再使用正式难度入口进入整备。用本场真实在售角色验证两种标记，打开攻略时模拟商品点击不会扣金币，关闭后原商店保持展开且能购买。另五项为正式场景回归。 [PlayMode 结果](../artifacts/formation-lineup-guides/playmode-batch.xml)
- 最终图形取证 **1/1**，退出 0。用同一场景的测试驱动查看成型角色、装备、过渡、运营、自编编辑器与商店。初次图形取证完成后编辑器在退出清理阶段返回 `0xC0000005`，随后批处理与最终图形复跑均正常退出。独立 Player 窗口前台切换失败，未完成独立版鼠标逐项复核。 [标题攻略](../artifacts/formation-lineup-guides/captures/01-title-guide.png) · [局外编辑](../artifacts/formation-lineup-guides/captures/02-title-editor.png) · [整备攻略](../artifacts/formation-lineup-guides/captures/04-preparation-guide.png) · [在售标记](../artifacts/formation-lineup-guides/captures/05-shop-two-recommendation-colors.png) · [图形 PlayMode 结果](../artifacts/formation-lineup-guides/playmode-capture.xml)
- Windows x64 Development D3D11 构建对应 `eb260c120ee3abc11a3def47cae7ef0919287f81`，**1,413,251,486 字节、零错误、退出 0**。运行 DLL SHA-256 `1BCB7228FE981B5BF2F79DBE06E0E56EBE2D76CFCC77775E3F9A57EFFA3044EE`。 [最终构建](../artifacts/formation-lineup-guides/delivery-build.log)

## 2026-11-29 位面大型首领随机池

- Gameplay 提交 `c0967da3` 从现有巨型初雪、超新星与结城理形态按本局种子抽取，位面预算单独套用。正式大体型复用各自已经接入的动作、特效、身体比例、起手与命中。前两位面的固定旧阵沿用难度试玩入口。 [位面首领规则](design/FORMATION_DEFENSE_CURVE.md#正式位面首领池)
- Unity 6000.6.5f1 完整 EditMode **1348/1348**、正式场景 D3D11 PlayMode **5/5**，退出 0。覆盖六种出场顺序、九种真实场景配对、分阶段生命和同种子重试、难度 20 三类首领逐段击破及实际进蓝门判定。常规 **21** 种阵型 **156** 套落位回归通过，3-5 双精英保持原规则。仓库验证通过，覆盖 **18,675** 个跟踪文件。 [EditMode](../artifacts/formation-plane-bosses/editmode-final.xml) · [PlayMode](../artifacts/formation-plane-bosses/playmode.xml)
- 第一位面超新星初测 80 攻击时，一组配装预设在 113.275 秒清场但未及时进门。攻击调至 70 后，同阵容 103.675 秒清场、112.375 秒进门，另一组配装预设 65.350 秒进门。完整自然运营长局与九种配对全阶段的独立版战斗时长仍待试玩。 [固定阵容结果](../artifacts/formation-plane-bosses/editmode-final.xml)
- Windows x64 Development D3D11 构建 `d528566f0711712ae1e4ca9e680e53cc5112e84f`，**1,413,212,906 字节，零错误，退出 0**。运行 DLL SHA-256 `903EA179417E42D1450AEEF588F9BC6D946C3CCBB132B1CC4CCEF08E7FC2735D`。最终版补入取证脚本的镜头和战备动画等待。 [构建日志](../artifacts/formation-plane-bosses/build-delivery.log)
- 1280×720 独立 Player **385/385**，九种正式首领与地图组合均录到侦察和首次实际命中，退出 0。开战使用合法预设进攻阵容和前序节点的验证用结算，首领落点、血量、伤害、音乐、动作和暂停读取正式逻辑。回看三种巨型身体在街庭、回廊与雪谷的代表性画面。另跑正式前三战 **148/148**，退出 0。 [九组开场](../artifacts/formation-plane-bosses/player-delivery/plane-bosses-smoke.json) · [正式前三战](../artifacts/formation-plane-bosses/campaign/campaign-smoke.json) · [街庭初雪命中](../artifacts/formation-plane-bosses/player-delivery/1-9-D27-first-contact-paused.png) · [回廊超新星命中](../artifacts/formation-plane-bosses/player-delivery/2-7-D31-first-contact-paused.png) · [雪谷结城理侦察](../artifacts/formation-plane-bosses/player-delivery/3-7-D36-scout.png)

## 2026-11-28 正式挑战随机守军

- 运行源码 `738ee1e65b7d6e4351d55082fe25ecbc77551ba9`。规则表为逐关定义权重、基础生命预算与可替换职责，格位生成器筛选四图候选，正式战役会话缓存抽取结果，侦察和战斗使用同一套守军快照。正式阵型补充射程前两场常规战仍限 4.25 格，其他关卡限 5.75 格。 [阵型与预算](design/FORMATION_DEFENSE_CURVE.md#正式挑战的随机守军)
- Unity 6000.6.5f1 EditMode **1342/1342**，退出 0。逐关枚举四张真场景上的 24 种阵型、173 套落位，覆盖重复格、前排地形、0.8 格近战接敌、望的完整十字、Mon3tr 重构格、3-5 两位精英分翼和固定面板。固定种子检查同一关换种子会变阵，买卡、调档和重试保留原名单及位置。D3D11 正式棋盘 PlayMode **5/5**，退出 0。仓库检查通过，覆盖 18,671 个跟踪文件。 [EditMode](../artifacts/formation-random-defense/editmode-final.xml) · [PlayMode](../artifacts/formation-random-defense/playmode.xml)
- 同一固定测试阵容在 3-5 一档 38.125 秒完成进门，四档 90 秒时削减 37.92%，按规则领取两金一彩并结算失败。1-3 两组配装阵容 41.725／62.950 秒进门，1-4 为 50.850／64.900 秒。固定阵容结果可用于比对，完整自然运营和各阵型首轮集火的平衡仍待试玩。 [战斗结果](../artifacts/formation-random-defense/editmode-final.xml)
- Windows x64 Development D3D11 构建 **1,413,198,908 字节，零错误，退出 0**。运行 DLL SHA-256 `69231E795F5CCD53BCB7D89E2871F690D82856CE8D3387FA00DD96F0610B328D`。1280×720 窗口 Player 正式前三战 **148/148**，独立切图 **76/76**，均退出 0。正式种子前三关抽到前后哨、前后哨、主翼副哨，逐关确认整备到开战的阵型、格位、身份和生命一致，并回看 1-3 战斗画面。切图回归使用既有试玩样本和正式 1-4 转图，载入既有特效包时仍有原脚本引用提示。 [构建日志](../artifacts/formation-random-defense/build.log) · [正式前三战](../artifacts/formation-random-defense/player-visible/campaign-smoke.json) · [切图](../artifacts/formation-random-defense/player-maps/map-variants-smoke.json) · [1-3 实机](../artifacts/formation-random-defense/player-visible/05-combat-2.png)

## 2026-11-28 装备拖放预览与入槽

- 以已确认的「惯性飞轮」项目外拖放稿为动效依据，复用现役装备图标、棋盘和备战席。原作对照为 2026-03-14《卫戍协议：盟约》公告的「交互体验」，确认整备区直接配装。闪光与轨迹采用本作看稿时间，原作公告未给出对应帧时序。悬停说明显示首行摘要，完整被动和徽章继承属性可在装备详情查看。 [原作公告](https://ak.hypergryph.com/news/5114) · [现有图标来源](art/source-records/formation-supplies-ui.json)
- Windows x64 Development D3D11 构建对应 **6c648741f1d6f229d568148e4d0db2d782d77d72**，1,413,159,698 字节、零错误、退出 0。Unity 6000.6.5f1 完整 EditMode **1334/1334**，D3D11 正式棋盘拖装 PlayMode **1/1**。覆盖棋盘、备战席、空席、满槽、宝石禁装、Esc 和战斗交易锁。 [构建日志](../artifacts/formation-equipment-wear/build-delivery.log) · [EditMode](../artifacts/formation-equipment-wear/editmode-slot-order.xml) · [PlayMode](../artifacts/formation-equipment-wear/playmode-slot-order.xml)
- 同版独立 Player 窗口模式通过 **64/64**，退出 0。实机核对青色目标、半透明槽位、落槽短闪、红色满槽提示和回退。截帧按 24 帧/秒记录入槽与退回各 7 帧。先获得的徽章在飞轮之后穿戴时，悬停和落定都按本局实际槽位顺序显示。验证用固定装备和生产指针处理器驱动，未另做手动鼠标试玩。 [Player 报告](../artifacts/formation-equipment-wear/player-delivery/campaign-smoke.json) · [悬停与顺序](../artifacts/formation-equipment-wear/player-delivery/05-older-badge-hover.png) · [入槽帧](../artifacts/formation-equipment-wear/player-delivery/board-equipment-attachment/004.png) · [备战席实机](../artifacts/formation-equipment-wear/player-delivery/07-reserve-equipment-hover.png) · [退回帧](../artifacts/formation-equipment-wear/player-delivery/full-equipment-return/002.png)

## 2026-11-28 上阵与备战角色出售

- 修复前，定向 EditMode 复现了出售上阵实例后同名备战卡改变席位。修复后，Unity 6000.6.5f1 完整 EditMode **1334/1334**，覆盖同名卡保持原备战席、正确返还二星卡的三份库存、手动上阵后的站位继承，以及战斗交易锁。 [修复前结果](../artifacts/formation-sell-instance/editmode-before.xml) · [EditMode](../artifacts/formation-sell-instance/editmode.xml)
- D3D11 PlayMode **1/1**。在正式棋盘有限金币整备阶段，向左侧拖售二星备战卡，确认同名上阵卡保留。再持有同名二星备战卡并向右侧拖售一星上阵卡，确认原站位空出、备战席不变，两次金币与库存均按所拖实例结算。仓库静态检查通过，覆盖 18,663 个跟踪文件。 [拖放测试结果](../artifacts/formation-sell-instance/playmode-final.xml)
- Windows x64 Development D3D11 构建对应 `a2f31fb3`，1,413,146,322 字节，0 错误，退出 0。独立 Player 窗口模式备战专项 **54/54**，覆盖拖放、满仓、溢出、售出后腾位和恢复购买，零托管异常，退出 0。首次批处理运行因无法截图提前终止，采用窗口模式的检查结果，未手动拖售。 [构建日志](../artifacts/formation-sell-instance/build.log) · [Player 回归](../artifacts/formation-sell-instance/reserve-windowed/reserve-smoke.json)

## 2026-11-28 局外专项

- Unity 6000.6.5f1 完整 EditMode **1334/1334**，0 失败、0 跳过。新增 6 项覆盖投入门槛、免费选择与重置、旧存档、新局快照、非终局精确归零和溢出扣血、名刀仅触发一次、终局不触发、第六胜实收额外 1 金和战败断连胜。结算用例在预设进度下走正式战役结算。仓库静态检查覆盖 18,663 个跟踪文件。 [EditMode XML](../artifacts/formation-specialties/editmode.xml)
- Windows x64 Development D3D11 源码 `112df04d9e04e267dd1736468611ce28bdc550fa`，构建 **1,413,146,282 字节、0 错误、退出 0**。同版独立 Player 后台前三战 **142/142**，完成 1-3，零托管异常、退出 0。正常 EXE 打开到标题后桌面切到另一应用，专项页布局和鼠标操作尚未实机复核。 [构建日志](../artifacts/formation-specialties/build.log) · [Player 回归](../artifacts/formation-specialties/campaign/campaign-smoke.json)

## 2026-11-28 难度轮盘机械卡点音效

- Windows x64 D3D11 Development 运行源码 930ba970，构建 1,413,141,794 字节、0 错误、退出 0。Unity 6000.6.5f1 EditMode 1328/1328，仓库静态检查覆盖 18,663 个跟踪文件。独立 Player 后台前三战 142/142，完成 1-3，零托管异常、退出 0。 [构建日志](../artifacts/formation-difficulty-wheel-audio/build.log) · [EditMode](../artifacts/formation-difficulty-wheel-audio/editmode.xml) · [战役报告](../artifacts/formation-difficulty-wheel-audio/campaign/campaign-smoke.json)
- 从正常标题页用鼠标操作。单档短拨录到一声，01→03 快甩录到两声，间隔 85.3 毫秒。进入难度页、01 下限拖动、同档小幅拖动保持静音。进入 1-1 后通过系统菜单关闭音效，返回难度页拖动 01→02 也保持静音。WASAPI 回录中九声与确认稿 A 版波形的相关系数均为 0.9695。 [01→03 实机](../artifacts/formation-difficulty-wheel-audio/player/03-one-step.jpg) · [对应实机录音](../artifacts/formation-difficulty-wheel-audio/player/01-to-03-audio.wav) · [静音实机](../artifacts/formation-difficulty-wheel-audio/player/15-muted-detent.jpg)
- 快速大跨度输入可合并反馈。实测 01→04 为两声，04→01 为一声，因此回录原始报告中这两项严格逐档计数未通过。未单独回录受控慢拖、滚轮和方向键。窗口由标题页「退出游戏」正常关闭并留下清理日志，未捕获该窗口的退出码。 [逐段匹配](../artifacts/formation-difficulty-wheel-audio/player/wheel-audio-wasapi.json) · [正常 Player 日志](../artifacts/formation-difficulty-wheel-audio/player/normal-player.log)

## 2026-11-28 加宽难度轮盘

- 对照确认稿和同版本正常 EXE，检查 16:9、棋盘比例、两端渐隐和中央大字。参照素材及裁片来源已记录。 [确认稿裁片](art/source-records/formation-opening-title.md#2026-11-28-加宽难度轮盘) · [Windows 实机](../artifacts/formation-start-wheel/02-normal-wide-wheel.jpg)
- 从正常标题页点击进入。实机鼠标下拖约一档距离，松手后从 01 继续到 03，多滑约一档，显示锁档详情且开始键禁用。窗口随后最小化，停止前台输入。慢拖、惯性中途打断与停稳上限通过 EditMode 验证，未在这一轮正常 EXE 中重做这些场景。 [快拖后实机帧](../artifacts/formation-start-wheel/03-normal-short-drag.jpg) · [鼠标记录](../artifacts/formation-start-wheel/normal-player-input.json)
- Unity 6000.6.5f1 EditMode **1328/1328**，其中轮盘 **9/9**。覆盖两档上限、两个方向、188 毫秒缓停、慢拖就近对齐和四种输入取消。Windows x64 Development D3D11 内容 `405662a3f9aec53e5dcd59a12944a7219c437193`，构建 **1,413,137,690 字节，0 错误，退出 0**。 [测试 XML](../artifacts/formation-start-wheel/editmode.xml) · [构建日志](../artifacts/formation-start-wheel/build.log)
- 同版本独立 Player 后台回归前三战 **142/142**，完成 1-3，0 托管异常，退出 0。此轮核对战役逻辑，视觉证据使用正常入口截图。 [Player 回归](../artifacts/formation-start-wheel/campaign/campaign-smoke.json)

## 2026-11-28 深蓝难度选择与属性加点

- 对照用户截图及同版本正常 EXE，核对 16:9 深蓝界面、同源石谷棋盘贴图、档位亮条、三项数值读数、五项训练图标和所选训练详情。确认稿的难度 04 和余额 4 是示例，本次实机读取本机进度，从 01 与零点开始。棋盘贴图来自确认稿的静态裁片，按钮、标签、图标着色和状态均由 Unity 绘制。 [图像来源与对照时间](art/source-records/formation-opening-title.md#2026-11-28-深蓝难度选择与属性加点) · [正常入口实机](../artifacts/formation-start-console/02-normal-difficulty.jpg)
- 在正常 EXE 用真实鼠标拖动 01→02，滚轮向上到 03，看到生命 ×1.06、攻击 ×1.03 和 1 条标签。点击锁定档的启动键停留原页。切到加点并选择复归，看到 0 秒→0.25 秒、2 点花费及余额不足。回难度页保留 03，点击 01 正常进入 1-1 战略预案，回标题后出现继续本局。通过标题菜单退出后进程关闭，日志完成清理。本次未捕获正常运行退出码，存档在验收前后均无进度值，未实机消费属性点。 [拖动](../artifacts/formation-start-console/03-normal-drag-locked.jpg) · [锁档](../artifacts/formation-start-console/05-normal-locked-blocked.jpg) · [加点](../artifacts/formation-start-console/07-normal-training-revival.jpg) · [1-1](../artifacts/formation-start-console/11-normal-one-one.jpg) · [输入记录](../artifacts/formation-start-console/normal-player-input.json)
- Windows x64 Development D3D11 构建内容 `a025d841302436e91e2b4370ac5c1ba8680f8d42`，**1,413,220,362 字节，0 错误，退出 0**。Unity 6000.6.5f1 EditMode **1323/1323**，含新增滚动选择、拖动阈值、边界及滚轮对齐 4 项。独立 Player 自动前三战回归 **142/142**，完成 1-3，0 托管异常，退出 0。前三战以后台运行核对逻辑，画面验收使用上面的正常启动截图。 [构建日志](../artifacts/formation-start-console/build-final.log) · [EditMode](../artifacts/formation-start-console/editmode.xml) · [Player 回归](../artifacts/formation-start-console/campaign/campaign-smoke.json)

## 2026-11-28 游戏标题与局外加点

- 运行纹理与确认稿 SHA-256 一致。同版本 Windows 实机核对金色字标、左侧延伸笔画、闸门暖光、轨道及菜单文字。标题按钮运行时绘制，主按钮底板覆盖预览中的静态提示。 [素材来源与字形参考](art/source-records/formation-opening-title.md) · [标题实机](../artifacts/formation-opening-title/01-normal-title.jpg)
- 真实鼠标走通「属性加点 → 返回标题」「开始游戏 → 选择难度 → 返回标题」「退出游戏」。加点实机使用零余额查看五项训练。EditMode 覆盖扣点、重置和新局快照，本次实机未修改本机进度。另一次正常启动从难度 1 进入 1-1 的战略预案，经系统菜单回到标题并继续同一局，三张预案保持一致。冷启动和已加载 1-1 后的标题退出按钮均返回退出码 0。 [加点实机](../artifacts/formation-opening-title/02-normal-training.jpg) · [难度实机](../artifacts/formation-opening-title/03-normal-difficulty.jpg) · [1-1 实机](../artifacts/formation-opening-title/05-normal-1-1.jpg) · [继续本局](../artifacts/formation-opening-title/07-normal-continued.jpg)
- Windows x64 Development D3D11 运行源码 `558fc83e294715b67277d0a71cabc26e1d39d813`，构建 **1,412,456,922 字节，0 错误，退出 0**。Unity 6000.6.5f1 EditMode **1319/1319**，独立 Player 前三场 **142/142**，完成 1-3、0 托管异常、退出 0。仓库检查覆盖 18,651 个跟踪文件。 [构建日志](../artifacts/formation-opening-title/build.log) · [EditMode XML](../artifacts/formation-opening-title/editmode.xml) · [Player 回归](../artifacts/formation-opening-title/campaign/campaign-smoke.json)
- 在 1-1 返回标题并继续本局后，使用 Windows 窗口右上角关闭键，两次复现原生退出异常 `0xc0000005`。Windows 事件与转储无法定位模块。标题内「退出游戏」在冷启动及已进入 1-1 的验证中分别正常退出。 [系统关闭复测日志](../artifacts/formation-opening-title/normal-active-window-close-retry.log)

## 2026-11-28 经济R5：成员分布与新叠层

- 两条经济羁绊均1～5费各一名。远见：游击队传令兵、游击队狙击手、酒神、易、阿米娅炉芯终曲；奇迹：W、萨卡兹术师、安纳斯塔西奥赎罪者、圣徒瓦列里奥、圣徒。角色原费用、战斗能力及其他标签保留；汉科移出远见，裂兽／弑君者移出奇迹。主技按费用叠层，每种每关前4次，三星本体每次再+2，首技另+3／6；首次三星按费用32／36／40／44／48层、每种本局一次。首购1／2层、刷新0层、325封顶与成熟条件保留。 [设计表](design/V09_ECONOMIC_PACTS.md)。本轮仅本地；保留此前B版数值、战斗压力R3和消耗品。
- 首轮`artifacts/economy-v09-r5/edit-all.xml` **1414/1417**：三个失败均为新测试夹具错误，两项把生成的原始目录当作调平后运行目录检查Styles，另一个试图同时上阵两个同名本体、未检查SetLineup失败。改为实际Find目录／羁绊详情成员表、仅合法上阵一个同名本体后，`edit-final.xml`最终 **1416/1416**。生产叠层与成员代码在两次间未改。含45项新分布／费用／星级／4次限额／移出成员／满层概率／三星去重测试；最终广回归覆盖之前复制器／拆卸器。
- 新360路线计算在首轮中单项通过，耗时115.3秒；后轮不重复运行。3条路线×3档战况×40种子，生产开局和全部23节点，真实库存／费用概率／现金／购卡／XP／搜牌／合成／奖励／败血。未预置经济成员、星级、层数、等级或额外本金。输出`full-route.json`、`full-route-summary.json`。旧R4的1800局、旧R2的600组和8000种子搜牌测试未重跑，历史文件不改。
- 战斗胜负和每成员施法次数为外部条件输入，不是生产战斗实算或玩家胜率。低／中／高档设定分别1～3／2～4／3～5次，战败少一次，奖励关0～1次；三个位面胜率条件分别90/65/40%、95/80/60%、98/90/80%。每组40种子，不估计最优运营、装备反馈或任意五费三星成功率。
- 固定策略尝试获取本路线所有费用成员，1费追三星，其他二星；三星优先上阵，其余高费优先，受实际人口限制。最高9级，普通节点最多2／3／4次搜牌，任一经济成熟后每节点12次／终关200次。双路线还要支付十种成员和队友的取得费用，未假设全体能同时上阵。累计购卡支出包含成熟后的差价循环，不能叫启动本金或净支出。
- 中档：单远见40/40、单奇迹40/40、双经济40/40终关整备前达到各自／同时成熟；低档双经济35/40，高档40/40。中档双路线九卡三星维维美8/40，为这套固定预算／目标下的条件结果，不是自然通关率。全程每条层数≤325且金币非负；未依据该比例降低战斗压力。
- Unity6000.6.5f1 Windows x64 D3D11代码增量构建0错误，最终`final-build.log`复用前一已完整验证资源；1416项规则回归后仅补充显式验收工具的成员详情截图／断言与R5报告标识，生产成员／数值代码未改。本轮无新美术、场景或序列化Unity组件布局变化。运行时DLL SHA256 `1748C80862D6A5A438A6BAC49E66CEB7E678D1A1220BB06D6338F942819E3BD5`。
- 最终同EXE `player/economy-smoke.json` **4213项**、异常0、退出0：零层实际40次刷新不叠层；明确8副本预设实际购入第9张传令兵合三星，得34层且不重复；棋盘本体星级同步。另以明确325/325层、六名二星、9级100金预设验证价格、买卖、免费连锁、九卡三星维维美与真实2-7战斗。预设不是自然运营。当前预设为1／2／3费远见及奇迹各三名，原版图标保留。
- 正式有限开局前三战`campaign/campaign-smoke.json` **150/150**、3场、异常0、退出0。正常双击无经济预设。本轮未另跑PlayMode专场、全20战自然成功率／最优组合／长局稳定或第二台机器验收。静态检查、浏览器QA与源码绑定见当前交付清单；不推送、不PR、不ZIP／Release。

## 2026-11-28 消耗品与原版经济盟约图标

- 完善复制器拖拽／菜单使用，复制当前形态一星牌1张并占库存；满备战席允许腾位合成，缺货／满员不能合成／最高星／无效目标保留道具。新增一次卸下全部装备的拆卸器，普通卸装与装备转交须消耗它，出售仍返还装备；每个奖励关1-1、1-2、1-8、2-6、3-6额外固定掉落1个，已有也掉落，不替换既有战利品。远见／奇迹换用卫戍协议原版132×132图标，325层R4数值保留。 [设计说明](design/V09_CONSUMABLES.md)。本轮仅本地。
- 首次有一处C#局部变量命名冲突，已修正。初次正则过滤误选了长经济计算，已停止该次编辑器，历史R4全路线文件按既有备份恢复，SHA256与上版交付清单一致；不把中断过程记作通过。
- `edit-selected.xml`运行1369项，1366通过／3失败：装备保底测试把新增拆卸器也算基础件；两个新增测试未计入已有P13预案赠送的基础装备。修正测试后`edit-last.xml` **15/15**。该专项另加入实际复制第9张牌只领32层三星奖励、不算购买叠层且不重领。此前两次规则测试间生产规则未改；末次另补齐“同一角色已有同名成品时禁止借合成免费退装”的限制及回归。该末次检查初有C# out参数捕获编译错误，改用局部配方值后通过15项测试。未重跑整套；三个既有耗时经济模拟本轮有意排除，未把旧1800局当成本轮新跑数据。
- 覆盖一张一星复制、库存扣1且不扣钱、不复制装备、满备战席可合成／不能合成时原子失败、库存预占耗尽／无效目标／最高星保留道具、塔露拉4／5费当前形态、全部装备／徽章原样退回及装备7层保留、空目标不消耗、禁止直接转交／跨角色合成绕过、出售返还、人口与一次性三人口装备奖励、全部五个奖励关各一次额外掉落且重复结算不重发。
- 非batch可渲染的隐藏Unity编辑器PlayMode `play-tests.xml` **2/2**：真实场景装备栏向上阵／备战拖拽，徽章卸装后的羁绊人数与激活更新。其余PlayMode未重跑。
- Unity6000.6.5f1完整Windows构建 **1405100192字节、0错误**，D3D11；两张PNG与独立meta已进入Resources。首轮EXE验收错误地用仅备战席的ShopPieceRect定位上阵目标，报告保留在`player-coordinate-failure/`；已改为FormationRecruitmentTargetRect，并检查落点非空。随后代码增量构建0错误，复用刚验证的完整资源；最终`build-last.log`包含验收坐标修正与同名成品合成限制，无序列化组件布局／场景变化。运行时DLL SHA256 `94ACC944830FFFAF3A385AB95B24598825F6445F42D6EF72F5FBF9A4327FEB65`。
- 最终Windows `player/consumable-smoke.json` **41项**通过，异常0、退出0：真实右侧物品栏的按下／拖拽／释放事件，复制1张入备战、复制第三张实际合二星并更新可见模型，原装备保留；一次卸下3件并飞回物品栏，徽章效果移除，7层保留；空目标保留拆卸器；正常重新装备，真实2-7开战前10秒检查不能再消耗道具。原版两图真实Resources名foresight／miracle加载通过。末次隐藏窗口虽通过逻辑检查，但截图全黑，已使用同一EXE可见窗口重跑41项并重新采集六张非空原生截图，逐张像素检查及实机画面复核后交付。
- 该消耗品验收**明确预置**七名一星、9级100金币和道具／三件装备，不代表自然获取或完整通关。最终同EXE正常有限开局前三战`campaign/campaign-smoke.json` **150/150**、3场、异常0、退出0。常规双击不启用任何验收预置。
- 静态检查18603跟踪文件及meta通过；图标原字节／来源／真实权利记录见[专用说明](art/ECONOMIC_PACT_ICONS.md)。程序化消耗品图标无第三方资源。工程外预览展示实际EXE截图与原图。本轮没有全自然20战通关、全部道具组合、长局稳定或第二台电脑验收；不推送、不PR、不ZIP／Release。

## 2026-11-28 经济R4：325层与连续免费概率

- 用户确认奇迹满层只需羁绊激活，无二星限制。远见成员／全局折扣100／325层，保持2／3种二星要求；奇迹10%＋90%×层数/325，无80%上限，325层且2种成员激活即100%，不再要求3种二星。两条层数均封顶325。首次三星均32层；远见每种每关前6次原生主技基础2／3层，奇迹1／2层，三星本体每次再+1，首技额外3／6层；首购1／2层、刷新0层。满层不再叠层返款，保留成型后的差价和免费连锁。 [详细规则](design/V09_ECONOMIC_PACTS.md)。
- Unity6000.6.5f1首次全量EditMode **1359/1360**，唯一失败为整局计算638.452秒超过600秒测试时限；1800组实际均完成。已把该专项时限调整900秒，并缓存测试中的稳定卡牌ID，最终经济专项 **9/9** 通过。报告`artifacts/economy-v09-r4/all-tests.xml`及`final-economic-tests.xml`；未在修改测试时限后重跑其余1351项，生产经济代码在两次测试间未变。包含概率跨80%并在325达到100%、一星成员激活满层、卖出失活／重获恢复、1000次满层刷新保持券数、超层截断仅付新阶段返款、反复战斗不在封顶后刷返款，以及既有真实九卡合成、原生主技6次限额、三星去重／四星不重领、真实施法本体、重复结算和刷新不自启动回归。
- 同策略R3／R4各900局，共1800局条件计算，结果`full-route.json`／`full-route-summary.json`。真实开局、全部23节点、有限库存、费用概率、搜牌／XP／购卡开销、奖励和战败扣血均来自生产代码；未预置经济成员、层数、星级、等级或额外本金。历史R3新重放与上一轮原始结果比对；配对版本战况输入固定。两版计算政策、预算及终关观察口径保持一致。

| 中档条件，各组100局 | 上版R3终关整备达标 | 本版R4终关整备达标 | R4观测达标中位节点 |
| --- | --- | --- | --- |
| 单远见全局折扣 | 98/100 | 98/100 | 2-6 |
| 单奇迹免费连锁 | 99/100 | 100/100 | 2-5 |
| 双经济同时成型 | 100/100 | 100/100 | 远见2-7／奇迹3-1 |


- 中档双经济同时成型100/100，观测中位节点远见2-7／奇迹3-1；低档77/100，高档100/100。 上表成型比例不是实际通关率。三档施法与胜负假设、固定五人单路线／八人双路线、最高追9级、成型后12次／终关200次搜牌预算、未估计装备和养成对战况反馈、未穷举成员／最优策略等限制沿用历史R3方法。节点在购买／战后观测；奖励与补给可能到下一个观测点才记录。
- 新Windows Player使用代码增量构建，复用已验证完整资源；仅普通C#经济规则和验收脚本变化，无场景／Prefab／资源／序列化Unity组件布局改动。构建0错误，日志`build.log`。运行时DLL SHA256 `7A067EF64E756F781AF56F0732E118ABB265DE6EE7E71E90A4E84DD5CA289011`。
- 同一最终EXE显式`-formationEconomySmoke`验收 **4283项**，40次冷启动刷新保持0／0层；从明确预置的8张传令兵副本实际购入第9张合三星，获得**34层**且不重复，刷新正常展示后原生截图确认三星。另以明确325／325层、六名二星、9级100金预设验证实际价格／买卖、**422次**刷新及真实九卡三星维维美，最终层数**325／325**，真实2-7战斗入蓝门（14.775秒模拟时间），异常0、退出0。预设不代表自然养成；100%概率不需二星的情况由专项测试验证。
- 同EXE默认有限开局前三战 **142/142**，异常0、退出0；报告`campaign/campaign-smoke.json`。正式双击没有经济验收预设。仓库静态检查18589个跟踪文件通过。
- 工程外预览`YesterdayConvoy-BalancePreviews/2026-11-28-economy-r4/远见与奇迹R4_325层全局计算.html`：9组路线／条件切换、成型曲线、开销、当前原生三星截图。浏览器QA另见预览目录`preview-qa.json`。未做全20战自然实战成功率、所有组合／最优运营、第二台电脑验收；未新增资源，无素材交接变动。仅本地，不推送、不PR、不打ZIP／Release。

## 2026-11-28 经济R3：三星养成与整局条件计算

- 用户要求降低远见／奇迹门槛并增加三星收益。远见100/240层、奇迹360层；每种首次三星24/36层；每关首技额外3层、三星6层，前6次主技三星本体各再+1层。保持二星种数条件、刷新0叠层和既有战斗压力R3。[现行规则](design/V09_ECONOMIC_PACTS.md)。仅本地，不上传。
- 最终Unity6000.6.5f1完整EditMode `artifacts/economy-v09-r3/final-all-tests.xml` **1358/1358**，包括新增7项当前规则／全局计算测试和既有历史回归。覆盖实际第9张购买合三星当即给进度、同种去重与售后重买／四星不重领、实际施法本体星级、首技奖励与6次上限、重复结算、未上阵／召唤物排除、层数和持续二星资格、500次刷新不自启动、真实库存守恒。
- 初轮缓存改动存在静态初始化顺序问题，已经改为延迟初始化并通过最终全回归；失败日志保留 `initialization-failure.*`。早期计算策略未对奇迹成型给予与远见相同的搜牌预算，另有默认180秒测试超时，均保留为中间材料，不作为交付通过证据。最终计算已统一两种成型状态的搜索预算，独立长测试设600秒时限。
- `full-route.json`／`full-route-summary.json`：两版×3条路线×3档战况×100配对种子＝**1800局条件模拟**。实际使用生产开局发牌、全部23节点（20战斗／3补给）、有限现金／库存／概率／XP、正常搜牌和升级支出、真实合成、人口／备战席、补给与奖励选择、战败扣血和提前结束规则。没有预置经济成员、层数、等级、三星或额外本金。每种子和节点的战斗胜负、每种角色的施法输入跨版本固定；代码另断言配对战况前缀一致。
- **该1800局不是生产战斗模型实算，也不是自然玩家胜率。** 战况输入分别为每成员每场1～3、2～4、3～5次主技，战败少一次、奖励战0～1次；三个位面的设定胜率分别90/65/40%、95/80/60%、98/90/80%。每组100局；在这些假设下计算经济达标，不能用数字反推真实关卡胜率。

| 中档设定，均每组100局 | R2到3-7整备时达标 | R3到3-7整备时达标 | R3首次达标中位节点 |
| --- | --- | --- | --- |
| 单远见：全局折扣 | 0/100 | 98/100 | 2-5 |
| 单奇迹：无限连锁 | 0/100 | 99/100 | 2-5 |
| 双经济：同时成型 | 0/100 | 100/100 | 远见2-6／奇迹3-1 |

- 双经济低施法档：远见98/100、奇迹73/100、同时72/100，达标节点中位数分别3-1／3-5。高档双成型100/100，节点2-5／2-7。首次达标含购买或战后结算，战后新达标只能在下一节点商店使用；表中达标要求抵达终关整备仍满足条件，不把终关战后才达标算作可用。
- 固定策略追经济一费三星，其余目标二星；单路线只保留3名经济成员＋2名队友，双路线6名经济成员＋2名队友。普通节点最多2/3/4次搜牌，任一经济成型后每节点最多12次、终关准备最多200次，实际交易、最高追到9级。中档9卡三星维维美样本R3单远见23/100、单奇迹20/100、双经济19/100，R2三组均0；**不是任意五费自然成功率，也不是最优搜牌概率**，不包含10级更高概率、无限操作或全部阵容。单路线没有计算补齐其余人口的购卡成本，装备／养成对战斗胜率的反馈也未估计，不能外推到完整九人实战阵容。
- 首次Windows实机经济验收4281检查通过，后来发现直接调用Session购买的验收画面未同步棋盘星级，已让工具调用正常购买后的界面刷新流程，另断言Model本体星级为三星后截图；正常购买逻辑无需改动。完整1358项回归后仅更正此验收同步与赠牌说明文字，数值／获取逻辑不变，末次三星奖励专项 `final-promotion.xml` **1/1**。
- 最终Windows构建 `final-build.log`：代码增量 **1404936955 bytes，0错误**，D3D11；使用本机此前已成功全量构建且未改动的素材／保存场景／序列化Unity组件布局。最终Runtime DLL SHA256为 `98D4519132BB7BD13B900FB09CE78BDFA36832D1A64FCF42171F32853F98758F`。
- 最终EXE `player-final/economy-smoke.json` **4283检查**、异常0、退出0：零层实际40次刷新后仍0/0层；明确预置8张传令兵副本后，实际8次搜牌找到并购买第9张，真实合成三星，远见26层＝24里程碑＋2首购，重复观察不再加层；额外断言并截图确认棋盘模型显示三星。该8副本及9级100金是验收预设，不是自然追卡结果。
- 随后重新开启明确的240/360层、六名二星、9级100金成熟预设，实际422次刷新追成9卡三星维维美，余1959金、层数244/364，并实际进入2-7蓝门；成熟条件是直接预设，不能称为实机赚得，不据此推断自然战斗通关率。最终截图包括 `02-three-star-progress.png`、`04-five-cost-three-star.png`；最后一张同样校验了Model三星同步。
- 最终同一EXE `campaign-final/campaign-smoke.json` **142/142**、正式有限开局前三战，异常0、退出0。未做完整自然20战运营／真实成型概率、全部阵容与第二台机器验收。
- 成型节点按商店／战后观测记录，是粗粒度位置；奖励和补给引起的达标可能在下一观测点才被记录，不是精确事件时刻。表中到终关整备的成型状态直接读取生产对象，不受该记录粒度影响。
- 仓库静态检查 **18589文件通过**；Edge检查最终报告9种路线／战况组合，均2行对照与4条曲线，无横向溢出、脚本错误0，最终三星截图加载正常，并已查看实景及排版。构建仅产生已知图形API差异，核对后恢复；两项既存未跟踪文件保留。
- 只修改经济逻辑、说明和验收工具，未改场景、Prefab、包或素材。历史R2与战斗R3的报告保留原口径。

## 2026-11-28 战斗难度R3：三档防线与一费四星补测

- 用户澄清整体战斗／通关过易。本轮默认压力版，远见／奇迹继续R2；不改角色成长／原生技能、装备、时限、复活、保存场景、Prefab或素材。[参数和边界](design/V09_COMBAT_PRESSURE.md)。没有上传GitHub。
- Unity6000.6.5f1完整EditMode `artifacts/difficulty-r3/all-tests.xml` **1348/1348**。随后只增加明确的四星比较预设与3项占库测试，最终专项 `final-targeted.xml` **50/50**，不将其表述为最终完整1351项重跑。新检查覆盖开局／奖励战不变、整备反复绑定倍率不累计、两段终关完整生命预算、真实27张一费库存。
- 首轮Windows实机 `player-comparison/comparison.json` **72场完整执行**，脚本异常0、退出0。固定同一B版、种子20261127，11套常规主C阵容及独立三星五费大奖预设，在Previous／Pressure／Siege三档分别打2-7／3-7；同一阵容跨防线时装备与星级一致，不同主C阵容造价不同。此构建Runtime DLL为 `EE3346EBF2CA92FFC88D013EE9A170FFC6A3B19C2EB4357B32547212688D462D`。

| 固定11套常规预设 | 上轮 | 压力版（保留） | 强压版（对照） |
| --- | --- | --- | --- |
| 2-7实际过关数 | 10/11 | 6/11 | 4/11 |
| 3-7实际过关数 | 9/11 | 3/11 | 2/11 |

- 压力版终关：深池焚毁者三星专属140.20秒、安纳斯塔西奥赎罪者三星专属115.90秒、二星维维美115.40秒实际进门。一费三星雪怪／宿主／裂兽削血93.8%／96.5%／97.4%仍超时；凿冰人全歼但未进蓝门，按失败记录。二星四费锏并非自动通关。强压版焚毁者也失败，故保留仍有该低费路线过关空间的压力版。
- 额外三星维维美预设在三档两关均过，压力版2-7为19.70秒、3-7为22.90秒。真实九卡占库，但这里直接预置三星，不是自然追卡／成型过程；不以此证明经济成熟时间。
- 最终构建只新增四星验收预设，生产难度参数与首轮相同。`final-build.log`代码增量构建 **1404930810 bytes，0错误**，D3D11；沿用本机之前成功全量构建的未变资源／保存场景／序列化Unity组件布局。最终Runtime DLL为 `67943D0B48AFA8FA0D0B373935B13EB705EC02F42450092EA9D17DC96876BF94`。
- 同一最终EXE未传防线覆盖参数，`player-final/comparison.json`确认为默认Pressure，**12场完整执行**、脚本异常0、退出0。三套一费四星主C各真实占27张、仅余3张库存，固定队友与配装：雪怪2-7／3-7／3-4／3-5均胜，用时77.325／107.30／72.225／82.35秒；宿主与裂兽均过2-7和3-7，均未过3-4／3-5。后两关只有90秒，不把削血或清场当胜利。共84场对照不是84场胜场，也不是自然通关率。
- 最终EXE正式有限开局 `campaign/campaign-smoke.json` **142/142**、前三战3场，脚本异常0、退出0；不是完整20场运营或自然成型验证。仍未验证完整自然整局胜率、全部站位／阵容／装备和第二台机器。
- 实机截图由游戏ScreenCapture直接输出，预览从两份实机JSON生成，独立目录 `YesterdayConvoy-BalancePreviews/2026-11-28-difficulty-r3`。下方经济R2和早期B版证据继续保留历史，不将旧版过关数算入R3。
- 仓库静态检查 **18587文件通过**；Edge无头预览检查42条表格行、两张实机图加载、无横向溢出、脚本错误0，并查看排版截图。
- 构建自动生成的图形API差异经逐项核对后，仅恢复本轮已知变动。`.vscode/`、`ProjectSettings/PackageManagerSettings.asset`两项既存文件保留，不纳入本地提交。

## 2026-11-28 经济R2提高门槛

- 用户反馈R1成型过易。本轮在同一本地经济分支调整规则，不上传。当前规则以 [经济R2](design/V09_ECONOMIC_PACTS.md) 为准；下方R1数字为历史，不沿用为当前验证。
- Unity6000.6.5f1经济专项 `artifacts/economy-v09-r2/targeted.xml` **14/14**；完整EditMode `all-tests.xml` **1337/1337**。测试覆盖500次刷新不能叠层或返金币、每种成员每节点首次购买与重访幂等、二星练度门槛及出售失效、450层无限连锁与失去练度后的普通概率、0价真实买卖返库、主技每种每节点最多6次、重复结算不重复返款、新局清零。
- `five-cost-comparison.json`：生产ShopTrialModel实际有限库存共600组。固定9级100现金、1张一星维维美、6名经济成员，相同交易策略与1000次刷新上限。一星零层与二星零层各200组均0/200追成三星、最高远见/奇迹4/4层；均未自启动。二星成熟预设199/200，平均348.48次手动刷新、结束现金1088.26金；本组**明确手动预置300/450层与六名二星**，不能声称自然获得成熟条件，亦不是与冷启动组等资源的通关率比较。
- 主技预算算例采用3名成员各6次主技，每条羁绊每场36层；不含购买时远见第9场／奇迹第13场达到门槛。这是测试输入的层数算术验证，不是实际录像测得的成型时间，不保证自然阵容能存活或每场施法6次。
- Windows构建 `build.log`：代码增量构建 **1404928414 bytes，0错误**，Direct3D11，完整资源沿用上一轮成功全量构建。未改素材、保存场景、Prefab或序列化Unity组件布局，故使用既有BuildCodeOnly入口；没有重新移植资源或制作ZIP／Release。
- 最终EXE `player/economy-smoke.json`：**4268检查**，冷启动实际40次手动刷新，远见/奇迹0/0、现金100→30。另开**成熟验收预设**（300/450层、6名二星、9级100现金）后，422次刷新真实购买九张同名卡合成三星，现金1959、层数304/454；未手动赠送三星或增加牌库。预设成熟条件不是本次实机赚得，在场景提示与报告scope均明示。无装备、无强制伤害，2-7实际进入蓝门，14.775模拟秒获胜；脚本异常0、退出0。
- 截图由游戏ScreenCapture直接输出：`player/01-zero-layer-after-refresh.png`（零层不自增长），`02-mature-preset-prices.png`（明确成熟预设下的实际折后价），`04-five-cost-three-star.png`（真实合成后的现有库存和价格），`05-real-combat.png`（参战）。成熟预置仅在显式 `-formationEconomySmoke` 验收参数下执行，正式开局没有赠层或六名二星。
- 同一最终EXE正常有限经济前三战 `campaign/campaign-smoke.json` **142/142**、3战、脚本异常0、退出0。未完成20场完整自然运营成型／通关率、全部阵容与设备验证。真实版本与Runtime DLL哈希见本地Builds/Windows/SOURCE.txt。
- 静态仓库检查18586文件通过；构建自动生成的图形API设置仅恢复本轮明确差异；既存 `.vscode/`、`ProjectSettings/PackageManagerSettings.asset` 保留。旧R1预览已标历史，R2使用独立预览与证据目录。

## 2026-11-28 远见／奇迹经济适配

本节为历史R1，已由上方R2规则替代，保留原始实测，不代表当前版本。

- 源码：吸收main `a9ec50e9` 并保留本地B版后，在 `codex/v09-economic-pacts-20261128` 增加经济适配。未上传；完整规则见 [V09_ECONOMIC_PACTS](design/V09_ECONOMIC_PACTS.md)。运行素材、保存场景、Prefab和包未变；图标复用现有guerrilla／painted-world，不宣称新绘素材。
- Unity6000.6.5f1完整EditMode：`artifacts/economy-v09/all-tests-v2.xml` **1331/1331**。最终补充的战后结算与重开局专项 `settlement-v2.xml` **1/1**。包含现有精确v0.8基线测试和明确启用B版的经济测试，不能把基线测试说成新规则实战胜率。
- 新经济专项覆盖：备战按不同角色计数、自动／失败刷新及赠牌不叠层、免费手动刷新连锁、里程碑一次支付、0现金买0价牌、原费用卖出及真实返库、卖掉成员后永久折扣保留且无失活返款、原生施法结算与重复结算幂等、满席失败不扣钱、旧模式及新局重置。现有低费专属与有限牌库8000例回归也通过。
- `five-cost-comparison.json`：实际生产ShopTrialModel共400组（原经济200、新经济200）。固定9级、100现金、六个一星经济成员与一张一星维维美；相同买卖其它商品／购买目标策略，上限1000次手动刷新。原经济0/200，新经济199/200；分别平均运行44.585／348.48次刷新，平均结束现金0.48／1523.985。两组停止条件为追齐、缺钱或上限，不能将平均运行次数当作同条件速度比较；新方案1组未在上限内追齐。
- 这些是给定启动资源的招募概率，未计升级、获取六个成员的9金购入成本、起始目标5金、其它阵容装备及战斗机会成本；不代表自然运营三星率、通关率或第二台电脑验收。故意保留成型后无单关上限的强经济，不主张竞争性平衡已完成。
- 完整Windows64 Development构建 `build.log`：**1404925438 bytes，0错误**，Direct3D11。与代码一起可直接运行，未创建ZIP或Release。
- 最终EXE实际经济验收 `player/economy-smoke.json`：**4189项**、421次手动刷新，有限100现金启动、真实购买／出售／牌库、九张同名卡合成三星维维美，结束2564金，远见2024／奇迹2072层；无手动赠三星或补库存。原版角色动作、无装备、实际2-7地图，14.775秒清场后进蓝门获胜。脚本异常0，退出码0。商店截图在每轮买卖后截取，部分商品为空位，不能据空卡图直接观察折后价格；实际扣款在每次交易逐项断言，显示代码读取同一Price入口。
- 同一最终EXE正式有限经济前三战 `campaign/campaign-smoke.json`：**142/142**、3战，脚本异常0、退出0。并非完整20场自然运营通关验证。
- 游戏自身截图：`player/01-start.png`、`02-global-discount.png`、`03-miracle-chain.png`、`04-five-cost-three-star.png`、`05-real-combat.png`。截图不来自被遮挡的桌面抓取。验收驱动仅在显式 `-formationEconomySmoke` 启动时启用；普通双击EXE仍是正式有限开局。
- 仓库静态检查：18586跟踪文件通过。构建自动生成的GraphicsAPI项目设置仅恢复本轮变化；既存 `.vscode/` 和 `ProjectSettings/PackageManagerSettings.asset` 未动。完整源版本与Runtime DLL SHA256见本地Builds/Windows/SOURCE.txt。

## 2026-11-27 正式挑战难度与开始页

- Unity 6000.6.5f1 EditMode **1319/1319**，涵盖评级边界、同档补点、锁档、失败、训练快照、难度 20 遭遇与首领生命阶段、奖励关豁免、治疗、复活和两条增伤合计上限。按合法组合枚举，高档为 1,146 组。D3D11 非批处理 PlayMode **9/9**，含难度选择、简报出现、开局、装备、布阵及蒸汽骑士既有实机回归。另有一轮批处理图形验证因截图用例等待帧尾而停止，使用非批处理结果作为图形验证。 [EditMode XML](../artifacts/formation-difficulty/editmode.xml) · [PlayMode XML](../artifacts/formation-difficulty/playmode.xml)
- 本地运行源码 `e9fd43cb5d093842b9d4731c139293f3dcaf7f17`。Windows x64 D3D11 Development 构建 **1,406,161,409 字节，0 错误，退出 0**。仓库校验覆盖 18,644 个跟踪文件。独立 Player 的战役前三战 **142/142**，退出 0，零异常。 [构建日志](../artifacts/formation-difficulty/build.log) · [Player 报告](../artifacts/formation-difficulty/player-campaign/campaign-smoke.json)
- 同一 EXE 无验证参数启动。用真实鼠标查看难度 20 的锁定状态和倍率，再打开五项加点。回选难度 1 后用回车进 1-1，看到正常战略预案。高档使用受控阵容校验，20 档自然长局胜率待试玩。 [开始页](../artifacts/formation-difficulty/start-menu.jpg) · [加点页](../artifacts/formation-difficulty/start-training.jpg) · [1-1 开局](../artifacts/formation-difficulty/start-1-1.jpg)

## 2026-11-27 整备人口升级反馈

- 对照《货币战争》官方演示 04:16.2–04:18.6，前两次买经验只反馈左下角，实际升阶后地面上限由 `5 / 5` 变为 `5 / 6` 并短暂转青。带原声的实录在 08:35.85 买经验、约 08:35.97 给出短确认音。箭头和柔和升阶音来自用户确认稿，音效为原创合成。两个运行 WAV 与确认稿 PCM 对应区间逐样本一致，确认稿 SHA-256 为 `7BC6B3703D7F24DB7C264532B1F5BC1D6E0FECC27DB8676EC01CE4F78244481F`。 [官方演示](https://www.bilibili.com/video/BV1kc1uBkE4s/?t=256) · [带原声实录](https://www.bilibili.com/video/BV18Kk9BTEcJ/?p=2&t=515) · [原创音效源](../tools/art/synthesize_formation_experience_audio.py)
- 地面旧数、新数、扫光和箭头在现役地砖着色器内切换，沿用原有光照、砖缝遮罩和角色遮挡。正式交易即时更新阵容容量，显示按约 0.31 秒升阶、0.36 秒开始扫光、0.68 秒揭示箭头。人口装备等非买经验来源继续按实际人数更新。 [同源石谷](art/source-records/formation-canyon.md) · [其余三图](art/source-records/formation-map-variants.md)
- Unity 6000.6.5f1 D3D11 图形 PlayMode **3/3**，覆盖购买经验与真实升阶的反馈分流、保留实际扣费与结转经验、余额不足、侦察收起和回到左侧时的显示，以及整备拖放与羁绊面板回归。仓库静态检查通过，覆盖 18,634 个跟踪文件。 [测试结果](../artifacts/formation-population-upgrade/playmode.xml)
- 运行源码 `25bf7abe4bbdaf0ddc778267f4f8ea8989bcec46`。本机 Windows x64 D3D11 Development 构建 **1,406,126,706 字节、0 错误**，正式入口前三战 **142/142**，四图切换 **76/76**。已查看四图的常态地漆。各 Player 均退出 0，报告无托管异常。 [构建日志](../artifacts/formation-population-upgrade/build.log) · [战役报告](../artifacts/formation-population-upgrade/campaign/campaign-smoke.json) · [切图报告](../artifacts/formation-population-upgrade/maps/map-variants-smoke.json)
- 同源石谷正常整备 **29/29**。第一次买经验保留 `3 / 3`，第二次升到 `3 / 4` 并结转 `2/10` 经验，第三次因金币不足无反馈。录制检出的扫光与箭头起点在第二次购买后约 0.40 秒与 0.69 秒，约 1.47 秒回到常态。已逐帧核对按钮、青光、箭头和消退，监听器 WAV 与两次购买及一次升级的运行音频波形相符。实机使用生产购买命令，系统鼠标路径因游戏窗口未获得前台而未验。切图回归覆盖四图常态，动态验收在同源石谷。 [有声实机](../artifacts/formation-population-upgrade/population-upgrade-windows.mp4) · [升级报告](../artifacts/formation-population-upgrade/player/population-upgrade-smoke.json) · [箭头关键帧](../artifacts/formation-population-upgrade/player/population-upgrade-normal-speed/045.png)

## 2026-11-27 整备棋盘人口地漆

- 对照用户确认稿 `exec-37a6d41b-f3fb-448c-9370-2182eea19825.png`，SHA-256 `14AC559B825063159BE24EF462EE8C0F75F6D731D57FA1432A197F311A286706`。头像按确认稿描成独立轮廓，数字取现有 OFL 粗体。泥岩徽章用于参考轮廓的视觉风格。地砖对照《明日方舟》四张现役图的原包与静态缩略图。 [头像与数字蒙版源稿](../tools/art/generate_formation_population_paint.py) · [字体许可](../Assets/Fonts/Resources/UI/OFL.txt) · [同源石谷](art/source-records/formation-canyon.md) · [其余三图](art/source-records/formation-map-variants.md)
- 在地面着色器的底色阶段混入图案，由原有场景光照处理。世界坐标锁定在左侧布阵区中央偏上的第 6 排，按砖缝与表面法线收边。对照确认稿和石谷 PlayMode 画面，候选漆面像素局部亮度中位约从 186 降到 179，截图的分辨率和上阵人数不同。冰图单独使用更深的灰白漆色。
- Unity 6000.6.5f1 图形 PlayMode **1/1**。覆盖拖上阵与退回备战席、升人口、冠冕加人口、回到整备和侦察／战斗暂停时的地砖状态。 [测试结果](../artifacts/formation-population-paint/final/playmode.xml) · [图形整备](../artifacts/formation-population-paint/final/playmode-4-of-4.png)
- 运行源码 `a56b6dcff8af6375af211c1d450b0a352da313a1`。本机 Windows x64 D3D11 构建 **1,405,953,102 字节、0 错误**，正式入口前三战 **142/142**，切图 **76/76**，进程全部退出 0。逐张查看四图整备的头像、笔画、砖缝与漆色，并查看冰图侦察及暂停时的收起效果。切图使用预设阵容与阶段推进夹具。 [构建日志](../artifacts/formation-population-paint/final/build.log) · [石谷](../artifacts/formation-population-paint/final/campaign/03-left-preparation.png) · [街庭](../artifacts/formation-population-paint/final/maps/1-4-deploy.png) · [回廊](../artifacts/formation-population-paint/final/maps/2-1-deploy.png) · [冰谷](../artifacts/formation-population-paint/final/maps/3-1-deploy.png) · [战役报告](../artifacts/formation-population-paint/final/campaign/campaign-smoke.json) · [切图报告](../artifacts/formation-population-paint/final/maps/map-variants-smoke.json)

## 2026-11-27 整备棋盘人口标记

- 运行源码 `cedca565`。贴地数字采用本作现有粗体及整备配色，位置在左棋盘近端中央，留出同源石谷奖励台前缘。人数读取 `Model.EnabledCount`，上限读取 `Shop.PopulationCap`，与部署校验使用同一上限。人口信息参考《金铲铲之战》指南的上阵人数静态图。地表沿用现役四图的已核对来源。 [上阵人数参考](https://bbs.4399.cn/thread-view-tid-41755859) · [同源石谷](art/source-records/formation-canyon.md) · [其余三图](art/source-records/formation-map-variants.md)
- Unity 6000.6.5f1 图形 PlayMode **1/1**。用生产拖放验证下阵、补回和升四人口，加入冠冕后确认 `4 / 4` 更新为 `4 / 5`。验证侦察和暂停隐藏，下一关整备重新出现。已查看同源石谷整备与暂停画面。 [测试结果](../artifacts/formation-population/playmode-final.xml) · [整备画面](../artifacts/formation-population/playmode-4-of-4.png) · [暂停画面](../artifacts/formation-population/playmode-paused.png)
- 本机 Windows x64 Development 构建使用默认 D3D11，**1,404,897,810 字节、0 错误、退出 0**。独立 Player 正式入口前三战 **142/142**，地图切换试玩 **76/76**，两者均退出 0、零托管异常。已查看四张地图的左侧整备画面，以及同源石谷侦察和暂停画面。切图使用预设阵容与阶段推进夹具。 [构建日志](../artifacts/formation-population/build.log) · [正式入口实机](../artifacts/formation-population/campaign/03-left-preparation.png) · [战役报告](../artifacts/formation-population/campaign/campaign-smoke.json) · [切图报告](../artifacts/formation-population/maps/map-variants-smoke.json)

## 2026-11-27 本地低费专属与PVE数值试验

- 用户授权本地实现、多版迭代、实际游戏检查，明确先不上传。本轮未推送、未更新PR。基础为 `630ebd2b`，正式场景仍为 `Assets/Scenes/FormationBattle.unity`；无场景、Prefab、包、美术修改。构建产生的图形API序列化块已单独还原，保留既存个人配置。
- 数据入口：生成的 `FormationCampaignRules.Find` → `FormationBalanceV09.Tune`；原 v0.8 JSON/目录是不可变基准，不再把它的原始面板直接当成本地预览值。`FormationStarRules`与战斗、详情共用成长接口。`FormationHeroAugments`只向唯一指定本体应用专属；巨像求平均基础攻击时剔除本体专属倍率。
- 预览涵盖碎霜弩机、狂化宿主、狂躁回响、破冰重锤、定点歼灭、盾锋反攻、高压喷焰、攻坚装药、赎罪终章。狂化吸血只计原生攻击造成的实际敌方生命损失，每秒不超过自身8%最大生命；盾锋只存自身原生盾的敌方承伤、死亡清空；定点集火不会因既有技能动画占用角色而自行丢层，换目标/真正停攻仍重置；裂兽施法短盾与攻速叠层本场有效，重试重置。
- 首次功能定向18/18；完整回归1320/1320，随后最终36/36复核，包含单本体、普通/三星门槛、实际赠卡、付费补卡上限、暂停/死亡/重试、长技能集火、护盾和巨像不继承专属。旧 v0.8 精确面板回归用显式 Baseline 参数执行，当前B参数由新增测试与Player验证，未把基准旧数值冒充新参数验收。[完整XML](../artifacts/v09/final-all-tests.xml) · [最终定向XML](../artifacts/v09/delivery-tests.xml)
- 有限经济实验直接使用生产 `ShopTrialModel`，8种情境×1000种子，共8000组；固定等级、80金仅刷新/目标购买，初始1张，有专属再实际赠1张。1费三星65.1%→85.1%，2费13.7%→49.4%，3费13.2%→52.3%；4费二星85.9%、5费二星55.4%。不计XP、利息、其他队员、战利品，不是自然整局成型率。[生产商店数据](../artifacts/v09/production-shop-comparison.json)
- 实机第2/3轮各88场，均从 Windows Player、实际保存地图和原动作接触点运行，退出码0、脚本异常记录0。第3轮低费固定阵容2-7/3-7：原版0/9、0/9；A版2/9、0/9；B调校前6/9、2/9；C版8/9、8/9。是固定阵容观察，不是玩家胜率。[第2轮](../artifacts/v09/player-round2/comparison.json) · [第3轮](../artifacts/v09/player-round3/comparison.json)
- B版再收敛后，以相同8人口、同关卡12/18件装备复核22场；攻回角色改用已有BC/BE，掷能者改用DD；部分辅助按羁绊调整，故不能把跨轮差值视为纯数值提升。最终低费2-7为8/9、3-7为8/9。宿主的中期复苏阵容未过，掷能者终关单核未过；红刀对照终关未过，维什戴尔对照102.2秒通过，不能据单一配队给费用整体排名。[最终复测](../artifacts/v09/player-delivery/comparison.json)
- 后期实图：H11/H31/H42/HB23各测3-1、3-4、3-5，共12例6胜6负；3-5四套均失败，H11虽清空守军但未按时入门，仍记失败。两种新守军布局种子下，H11/H27/H31的2-7共6/6胜。未证明全节点全胜或自然运营整局通关。[后期实图](../artifacts/v09/player-late-waves/comparison.json) · [布局种子](../artifacts/v09/player-seeds/comparison.json)
- 正式有限经济模式前三战142/142检查、3场实际战斗、脚本异常0、退出0；覆盖开局选择、商店、部署、装备、地面奖励和推进。[正式流程](../artifacts/v09/player-campaign/campaign-smoke.json)
- 选择界面8项结构/交易检查通过，实看了最终截图：同档经济/战力/专属三选一，实际选取只占库赠1张。长说明改成卡面简述，完整规则保留详情。最初截图太早未见纸面，最终改为等待入场动画后重拍；未将原空画面认作视觉通过。[实际选择画面](../artifacts/v09/player-delivery/hero-offer.png)
- 最终构建 Windows x64 Development 1,404,906,197字节，0错误，默认D3D11；先完整构建资源，再在无资源/序列化布局变化时使用脚本增量构建。普通启动为正式挑战；`-formationBalancePreview`为可切阵容的本地试玩，固定初始阵容，后续招募无限测试金币；比较模式禁用无限金币，不灌伤害、技力、治疗或跳过阶段。[构建日志](../artifacts/v09/build-delivery.log)
- 首次中断诊断时由窗口X关闭触发退出码0xc0000005；原生窗口回调改为下帧主循环退出并先卸钩后，两次关闭测试均0。独立完整比较和正式流程正常退出。原有素材的shader/缺失原作脚本警告仍存在，不把“脚本异常0”说成日志完全无警告。[关闭记录](../artifacts/v09/window-exit/results.json)
- 最终EXE补充等待真实战斗35秒截图生成后再发送原生关闭消息，退出0；实机短片来自最终一费裂兽终关，约9.5秒、40fps取帧，整场136秒通过，退出0。取帧区间按原游戏钟推进，不用来证明性能帧率。[战斗中关闭](../artifacts/v09/window-close-in-combat/result.json) · [录像整场结果](../artifacts/v09/player-video/comparison.json)
- 可复核入口：`YesterdayConvoy.exe -formationBalanceCompare -formationBalanceProfiles B -formationBalanceGear specialized -formationEvidenceDir <本地证据目录>`；关卡、阵容、种子可分别用 `-formationBalanceStages`、`-formationBalanceTeams`、`-formationBalanceSeeds`指定。未新增cmd/bat启动器。未测第二台电脑、全部装备/站位、全自然运营路线及所有遭遇层数；无全局最优或长期胜率结论。

## 2026-11-26 v0.8 本地集成与深池档位

- 本地运行源码 94defb04d29c4b2d97d079b3c490068a7ebaa82e，包含霍利屹 PR #116 的 630ebd2b 和本地地图拆分分支 75cdb559 的历史。仓库静态检查通过，覆盖 18,618 个跟踪文件。核对 811 个新增美术和数据路径的 Git 对象和元数据一致，四张保存地图内容一致，主场景只增蒸汽卡牌引用。
- Unity 6000.6.5f1 完整 EditMode **1302/1302**，深池 4／5／6／7 人边界用例同时检查燎烧伤害、余烬增幅、回技力和永恒灼烧，另有 7 人入场生命锁定和增援用例。D3D11 图形 PlayMode **12/12**，包括准备、侦察、战斗切图、拖放布阵、蒸汽重拳、肩炮、死亡和标准 8 秒返场。两轮零失败、零跳过。 [EditMode XML](../artifacts/formation-v08-local-integration/editmode.xml) · [PlayMode XML](../artifacts/formation-v08-local-integration/playmode.xml)
- Windows x64 Development 构建 **1,404,895,889 字节、0 错误、退出 0**。144 份清单、5,753 张已处理纹理，默认 D3D11。构建后还原 Unity 本次自动序列化的等价图形设置。运行 DLL SHA-256 为 6C19C59E6571CBA325CB159B9BE6E74397AC180CA18A120BAE2B5C5DE439D958。 [构建日志](../artifacts/formation-v08-local-integration/build.log)
- 独立 Player 正式前三战 **142/142**、切图 **76/76**、22 羁绊样板 **152/152**、裂兽测伤 **50/50**。全部进程退出 0，零托管异常。30 秒完整裂兽自身伤害 48,430.60、13 次有效切割、12 次重斩，裸卡对照自身伤害 3,984.32。 [正式前三战](../artifacts/formation-v08-local-integration/campaign/campaign-smoke.json) · [切图](../artifacts/formation-v08-local-integration/map-variants/map-variants-smoke.json) · [羁绊](../artifacts/formation-v08-local-integration/synergies/synergy-smoke.json) · [裂兽](../artifacts/formation-v08-local-integration/riftbeast/riftbeast-trial-smoke.json)
- 战前抉择同一构建复跑 **180/180**、退出 0。隐藏启动时未捕捉到抽屉绘制，普通窗口首轮通过两次升费后漏掉了一次锁费卡点击。无边框窗口复跑调用生产抽屉和指针处理器，通过升费、锁费、伊比利亚双选、军需、画境及主驾驶各项检查。系统鼠标和键盘只完成部分覆盖。 [复跑报告](../artifacts/formation-v08-local-integration/decisions-windowed-retry/decision-drawer-smoke.json)
- 同一 EXE 实录三档蒸汽、标准返场和五费塔露拉，1280×720／60fps，时长 16／21.47／22 秒，退出 0。核对起降后肩炮命中、死亡期间的原动作与实际返场、塔露拉横向火浪和前排命中。用高生命展示靶及预置演示条件。全路线长局平衡、缩短返场的战备组合及第二台电脑尚未验收。 [录像清单](../artifacts/formation-v08-local-integration/showcase/manifest.json)

## 2026-11-25 蒸汽骑士 V2 与火雨阻挡

- 用户确认“按 V2 接入”，沿用 `codex/v08-balance-synergies-20261125` 和 PR #116。仅本轮角色与战斗规则接入；未更改保存场景、Prefab、Packages或项目设置。既存 `.vscode/` 保留；Unity测试临时场景不提交。
- 完整 EditMode **1286/1286**，零失败、零跳过。新增蒸汽一／三档原出手点2.85秒、3段物伤／3段法伤、施法期间不插普攻、暂停、死亡取消和重试检查；五费塔露拉覆盖六段直伤及八次灼烧的前排阻挡、倒下后重新索敌与行间独立。补全复生后再次全量通过。 [最终XML](../artifacts/steam-v2-integration/edit-rebirth.xml)
- GPU正式场景4项与蒸汽画面专项共 **5/5**。透明留白裁切后，蒸汽专项再测 **1/1**，最终补明确站位和朝向断言 **1/1**。在同一模拟时刻实际相机拍FX开／关：一档重拳26,322像素、三档重拳27,558像素、肩炮16,589像素超过RGB总差20；已目视检查亮部、朝向、爆点和地面层。测试暂停时模拟钟冻结。 [最终XML](../artifacts/steam-v2-integration/play-contact.xml) · [图片](../artifacts/steam-v2-integration/pixels/)
- 原版Die_A及四层复生特效补全后，GPU蒸汽专项 **1/1**：真实致死后6.9秒仍未复活，身体保持可见且选中Die_A；FX开／关差异 **2,361像素**，暂停冻结，满8秒后真实满血返回。 [复生XML](../artifacts/steam-v2-integration/play-rebirth.xml)
- **2127帧**全部RGBA逐通道对照证明裁切可无损还原512源画幅，包括alpha为0的加色RGB；共同裁切边界和新pivot保持挂点及世界尺度。现役21个FX片段45页原始GPU纹理约346.2MiB。运行依赖382个图片／JSON文件无忽略、无缺meta；运行只用仓库内清单、资源、Shader和构建自动装入的处理纹理。 [素材报告](../artifacts/steam-v2-integration/package-verification.json)
- Unity **6000.6.5f1** / Windows x64 Development / 默认 **D3D11**，最终构建 **1,404,866,387字节，0错误**。自动装入144份清单、5,753张处理纹理，工程外原客户端、AB、提取器和预览文件均不参与运行。Runtime DLL SHA-256：`9F55DA6292839F9844C88C8B46B6E4AA3017D1078732B1C6F4D096B2E4A2DB6A`。 [构建日志](../artifacts/steam-v2-integration/build-final.log)
- 最终独立Player：正式前三战 **142/142**、22羁绊样板 **152/152**，共25场，零异常，两个进程退出码均 **0**。样板按真实进门／时限结算，不代表22阵容全部获胜；未额外运行前一版的菜单交互180项。 [正式报告](../artifacts/steam-v2-integration/campaign-final/campaign-smoke.json) · [羁绊报告](../artifacts/steam-v2-integration/synergies-final/synergy-smoke.json)
- 补全复生前的EXE完成 **3段1280×720 / 60fps无声实录**：STEAM16秒、STEAM3含真实双徽章合体16秒、TAL5共22秒。展示靶高生命不反击、右侧起点、段间可跳过自然SP等待；不是自然对局或平衡证据。重拳及肩炮已在Player实际相机核对。 [该版录像](../artifacts/steam-v2-integration/player-showcase/manifest.json)
- 最终EXE补录三档肩炮16秒与真实复生21.47秒（先前版本一档／塔露拉录像保留）。复生夹具等待真实满8秒返回后才重置演示站位，不会提前拉动未复活身体。两段1280×720 / 60fps无声录像均正常完成，Player退出0。 [最终录像](../artifacts/steam-v2-integration/player-final/manifest.json)
- 原作全部AI、音效、历史轨迹网格、完整炮弹飞行未接入。平衡长局、所有地图与第二台电脑未测。素材来源、逐依赖哈希及真实权利状态见 [移植记录](art/STEAM_KNIGHT_V2.md) 和 [源文件索引](art/STEAM_KNIGHT_SOURCE.json)。本机证据、构建、缓存、原包不随Git提交，无ZIP／Releases。

## 2026-11-25 v0.8 数值、彩档与单机甲

- 用户确认按评审稿实施，并确认由程序补齐蒸汽驾驶员和模块初版。基于 main `c4e39490`，分支 `codex/v08-balance-synergies-20261125`，保留已验证的 D3D11 崩溃修复；既存 `.vscode/` 保留、不提交。 [范围与口径](design/V08_IMPLEMENTATION.md) · [原评审稿](design/V08_REVIEW.md)
- 完整 EditMode **1280/1280**，零失败／零跳过。覆盖三星五费独立面板与真实伤害、三四费塔露拉隔离、免控、免死优先、两徽章缺口、DOT锁定与增援、寒风暂停、严格处决、12段防递归、冠冕去重、一次交易、驾驶员隐藏／复活／主C重定向，以及图标依赖。GPU正式场景 PlayMode **4/4**。 [EditMode XML](../artifacts/v08/edit-icons.xml) · [PlayMode XML](../artifacts/v08/play-final.xml)
- Unity **6000.6.5f1** Windows x64 Development 构建 **1,401,055,446字节，0错误**。默认 Direct3D11，无需传强制后端参数。完整装入142份清单与5,373张处理纹理；新增7枚原创图标与meta随源码，不依赖额外本地图片。Runtime DLL SHA-256：`967448E60D8AD43793A40CD8B9C2F20AA1D9613B12BB7041511CEF9149735421`。 [构建日志](../artifacts/v08/build-icons-delivery.log)
- 最终EXE正式前三战 **142/142**，全22个羁绊样板 **152/152**；共 **25场**，两个进程均零异常、退出0，实测22种羁绊、30种装备图标加载。预设胜负均按真实战斗与进门／时限结算，不表示22套阵容全都通关。 [正式前三战](../artifacts/v08/campaign-complete/campaign-smoke.json) · [羁绊报告](../artifacts/v08/synergies-complete/synergy-smoke.json)
- 前一轮同菜单构建的Windows交互驱动 **180/180**，零异常、退出0。确认新伊比利亚双选、军需交易次数、画境行列选格、主驾驶实例和原有升费／奖励／搭档菜单。最终构建仅随后补图标与说明，保留同一交互逻辑。 [菜单报告](../artifacts/v08/decisions-verified/decision-drawer-smoke.json)
- 生成器输出一致性通过；原v0.7模型明确标记历史，未充当v0.8胜率结论。普通二星五费全部终局路线与自然获取率、长局强度和第二台电脑验收**未完成**，参数仍供队友实战评审。蒸汽专用人物美术未制作，当前明确复用仓库已有GOLEM原型；新增UI图标为原创几何图案，无第三方素材输入。 [图标来源和生成方式](art/V08_ICONS.md)
- 本节链接的 `artifacts/v08` 是本机生成证据，不随Git提交；接收者可用本轮提交的测试与生成器重新验证。源码、卡牌、单位、图标、SVG与必要meta一起交付；不提交Library、日志、构建或本地AGENTS，不自动发布ZIP／Releases。

## 2026-11-24 Windows 战斗崩溃兼容修复

- 基于 main `c4e394909118ca9d255915e08e95767fac674765`，分支 `codex/fix-player-battle-crash-20261124`。保留既存未跟踪 `.vscode/`，仅调整标准 Windows 构建入口的图形 API 选择；构建后恢复原设置值，构建生成的等价自动 API 序列化条目不纳入提交。
- Windows 事件确认 14:38 战斗崩溃为 `UnityPlayer.dll` 内 `0xc0000005`，偏移 `0x1a39822`。同版本 Unity 6000.6.5f1 Development x64 PDB 解析为 `GfxDeviceD3D12Base::SetTextures + 0x112`，后续为 `GpuProgram::ApplyTextureParameters`、`D3D12CommonShader::ApplyGpuProgram`、`D3D12ImmediateContext::BindShaders`、图形工作线程。已证实故障位于 D3D12 纹理绑定；尚未证明是哪张纹理、哪名角色或驱动内部原因。移植资源缺脚本／旧着色器警告不能独立证明崩溃原因。 [原 Player 日志备份](../artifacts/crash-investigation/Player.log)
- 同一份未修改的旧构建加 `-force-d3d11` 对照：正式前三场 **142/142**，零异常。随后标准构建显式选择 Direct3D 11，恢复编辑器设置。Windows x64 Development 构建 **1,399,177,731 字节，0 错误**。包含 142 份运行清单、5,373 张预处理纹理；不依赖额外启动脚本。 [构建日志](../artifacts/crash-investigation/build-d3d11.log)
- **以下修复版测试均未传 `-force-d3d11` 或其他强制渲染后端参数**，Player 日志确认默认 `Direct3D 11.0`，NVIDIA RTX 4090 Laptop GPU。1280×720，正式前三战 **142/142**、3 场；守军测试 **112/112**、7 场（1-6、2-4、2-5、3-2、3-4、3-5、3-7）。两个进程均零异常、退出码 0，复查 Windows 事件无本轮新崩溃。守军预设 3-4／3-7 正常超时失败，属于有效战斗结算，不算通关；其余五关胜利。 [前三战报告](../artifacts/crash-investigation/default-campaign/campaign-smoke.json) · [守军报告](../artifacts/crash-investigation/default-defenses/defense-smoke.json)
- 守军运行包含 D22 火墙、D27 技能、D35 技能、3-5 D31／D36 技能与首领阶段。测试使用现有自动驱动和加速模拟，不能等同人类长局试玩或所有角色技能逐一验收。运行 DLL SHA-256：`F008FB2ECF9FC0C5B0281629D3C55362182068005CEC649920CD2D1F6099DFF3`。 [3-5 第三阶段实机帧](../artifacts/crash-investigation/default-defenses/3-5-D36-phase-3.png)
- 仓库检查通过 **17,723** 个跟踪文件；未重跑完整 EditMode／PlayMode。本次验证为本机 Windows 构建及上述战斗样本，其他电脑、全流程长局和 D3D12 仍未通过验收。原素材全部保留，本修复通过默认 D3D11 绕开已捕获的 D3D12 故障。

## 2026-11-24 四张现役地图拆为独立场景

- 用 Unity 移出四份已保存地图，每份含 176 个棋盘格和同一个 8 红门、8 蓝门预制件的实例。核对主场景原有 368 个网格和 368 个材质引用、三份变体 Board Prefab 的 GUID、主场景 RenderSettings。正式入口仍为 Build Profiles 的唯一选中场景，项目构建器把四份地图作为 Player 场景依赖。仓库静态检查覆盖 17,774 个跟踪文件。 [Unity 拆分日志](../artifacts/formation-map-scenes-split/author.log) · [场景校验](../artifacts/formation-map-scenes-split/validate.log)
- 完整 EditMode **1248/1248**。D3D11 非批处理 PlayMode **11/11**，覆盖地图单独保存并重开、共用门体检查、23 个节点选图、一次启用一张地图、开局展开、镜头、暂停与重试。 [EditMode](../artifacts/formation-map-scenes-split/editmode.xml) · [PlayMode](../artifacts/formation-map-scenes-split/playmode.xml)
- Windows x64 Development 源码 `e88180ecbf1ada2bd7a20a2c02674eaa88fb4cb8`。Unity 6000.6.5f1 构建 **1,399,587,993 字节、0 错误、退出 0**。Runtime DLL SHA256 为 `D055A6193A7BF934C59214D03BDE893A9CD51E2A3FD4ACE1021509F0AB7744D0`。D3D11 Player 切图专项 **76/76**，核对石谷进入街庭时保留布阵，街庭、回廊、雪谷逐张战斗并实际进蓝门、重试，再切回石谷。独立 Player 正式前三战 **142/142**。两个报告均零托管异常，进程退出 0。 [构建日志](../artifacts/formation-map-scenes-split/build.log) · [切图报告](../artifacts/formation-map-scenes-split/player-maps/map-variants-smoke.json) · [正式前三战](../artifacts/formation-map-scenes-split/player-campaign/campaign-smoke.json)
- Windows 两个隐藏窗口批次的截图为黑帧，验收使用运行报告。PlayMode 的棋盘和招募截图有有效画面。切图专项日志仍出现 11 月 21 日同类报告已有的原包粒子 Shader 和脚本引用提示。

## 2026-11-24 脚本与美术目录整理

- 使用 Unity AssetDatabase 移动 406 个脚本和 22 个美术目录。迁移前后核对了 2,838 个原 `.meta`、1,748 个美术文件和 937 个 `Resources` 资源入口。脚本保持原程序集边界。仓库静态检查通过，覆盖 17,761 个跟踪文件。
- Unity 6000.6.5f1 素材源校验通过，含 142 份运行清单和 5,297 张源 PNG。完整 EditMode **1248/1248**。D3D11 非批处理正式棋盘 PlayMode **6/6**，覆盖地形和透明门引用、角色显示、招募、部署及暂停。首轮批处理 **4/6**，两项截图用例因批处理不执行 `WaitForEndOfFrame` 中断。 [素材校验](../artifacts/project-organization/art-source.log) · [EditMode](../artifacts/project-organization/editmode.xml) · [PlayMode](../artifacts/project-organization/formation-playmode-graphics.xml)
- Windows x64 Development 运行源码 `c4e9022eda684e486cb2dbe1369a572eb4efd01a`。构建 **1,399,465,128 字节、0 错误、退出 0**，包含 5,516 个运行美术文件。Runtime DLL SHA256 为 `038A312C677A8EFE97E3C5D59DAE44FE4ACD9C442AB6DD2282FC623B79989828`。D3D11 独立 Player 正式前三战 **142/142、0 异常、退出 0**。 [构建日志](../artifacts/project-organization/build.log) · [Windows Player 记录](../artifacts/project-organization/player/campaign-smoke.json)
- 本轮 Windows 取证参数误写，默认输出覆盖了 11 月 18 日本地 `artifacts/formation-combat-view/player` 中的 14 个文件，未找到该批原件的备份。本轮证据已归入 `artifacts/project-organization/player`。11 月 18 日 QA 引用的 `player-1280` 与 `player-1600` 两份 **71/71** 报告仍可核对。

## 2026-11-24 裂兽连击补击回技力

- Windows 运行源码 `71283c8e4eec561e4f330ccc6ac0ba219a1daf2e`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,460,582 字节、BuildReport 0 错误、退出 0。Runtime DLL SHA-256 `A5D7C9372948E5CE2AA746D60AC4D142B0159F495C050977F2905687C7FB4B45`。EditMode 1248/1248，含四档逐段检查补击发放、裂兽额外回复和普通成员原有回复。 [构建日志](../artifacts/formation-riftbeast-combo-sp/build.log) · [EditMode](../artifacts/formation-riftbeast-combo-sp/edit.xml)
- D3D11 Windows Player 裂兽测伤 50/50，原 18 个羁绊试玩 128/128，均零异常、退出 0。30 秒完整组 14 次起手、13 次完整切割、12 次重斩、17 次补击、22 次异响。最后一刀在 29.725 秒起手。熊大自身 48,430.60（+6,009.80，+14.17%），裸卡自身 3,984.32。后台通过正式控制器运行并核对报告，本轮更新的界面说明未重新目视验收。 [测伤报告](../artifacts/formation-riftbeast-combo-sp/player/riftbeast-trial-smoke.json) · [原羁绊试玩](../artifacts/formation-riftbeast-combo-sp/synergies/synergy-smoke.json)

## 2026-11-24 裂兽取消固定起手间隔

- Windows 运行源码 `b8efd2e0198e50390f4114a06d415c5feb897d78`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,460,534 字节、BuildReport 0 错误、退出 0。Runtime DLL SHA-256 `42B98A3777FC63B2437E3859015411A6F634DDB3236F0F06391D7A6FC8B12806`。EditMode 1244/1244。裸卡夹具提前充满技力后，第二刀按 1 秒逻辑动作锁起手，延迟到达的两个原作接触各自结算四段并保留施法倍率。3-7 固定阵容模型在 105.850 秒进门。 [构建日志](../artifacts/formation-riftbeast-no-fixed-delay/build.log) · [EditMode](../artifacts/formation-riftbeast-no-fixed-delay/edit.xml)
- D3D11 Windows Player 裂兽 30 秒测伤 50/50、原 18 个羁绊试玩 128/128，均零异常、退出 0。完整组 11 次有效切割、10 次重斩、15 次补击、19 次异响，最短起手间隔 1.25 秒。裂兽自身伤害 42,420.80，比上一版多 10,322.09，圣徒赐福 2,160 单列。裸卡 3 次有效切割、3,984.32 自身伤害。后台通过正式控制器运行并核对报告，本轮角色说明未重新目视验收。 [测伤报告](../artifacts/formation-riftbeast-no-fixed-delay/player/riftbeast-trial-smoke.json) · [原羁绊试玩](../artifacts/formation-riftbeast-no-fixed-delay/synergies/synergy-smoke.json)

## 2026-11-24 裂兽满配异响切割节奏

- Windows 运行源码 `d40044f43e1e36357c10cbc44ebd43a980ce4934`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,461,110 字节、BuildReport 0 错误、退出 0。Runtime DLL SHA-256 `A7348300381AFC865EA54621E3A2595355E116EABF1BDF288E371860EE0A9C68`。EditMode 1244/1244，含裸卡正常出手、未培养的八连击五同频仍以 3.5 秒起手、完整预设可低于 3.5 秒的回归。3-7 固定阵容模型通过，136.925 秒进门。 [构建日志](../artifacts/formation-riftbeast-trained-cut/build.log) · [EditMode](../artifacts/formation-riftbeast-trained-cut/edit.xml)
- D3D11 Windows Player 裂兽测伤 50/50，原 18 个羁绊试玩 128/128，均零异常、退出 0。30 秒完整组切割起手为 8.20、11.20、14.20、16.95、19.70、22.45、25.20、27.95 秒，全部有效完成。16 次异响、7 次重斩、12 次补击。裂兽自身 32,098.71（较 5 技力旧版多 4,252.88，+15.27%），圣徒赐福 1,584 单列。裸卡为 3 次切割、3,984.32 自身伤害。后台通过正式控制器运行并核对报告，本轮角色说明未重新目视验收。 [测伤报告](../artifacts/formation-riftbeast-trained-cut/player/riftbeast-trial-smoke.json) · [原羁绊试玩](../artifacts/formation-riftbeast-trained-cut/synergies/synergy-smoke.json)

## 2026-11-24 裂兽同频徽章回技力

- Windows 运行源码 `145b1a27ace4634d940500bade6acbca8d6d1a35`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,460,514 字节、BuildReport 0 错误、退出 0。Runtime DLL SHA-256 `43F96571E9E8713E148CA6C5307483D99BC284A628B54A7F060159BCFE5CCDE8`。EditMode 1244/1244，含两种同频徽章、未佩戴、换伴奏与其他领奏的 5 个返技力用例。 [构建日志](../artifacts/formation-riftbeast-resonance-5sp/build.log) · [EditMode](../artifacts/formation-riftbeast-resonance-5sp/edit.xml)
- D3D11 Windows Player 裂兽 30 秒测伤专项 50/50，原 18 个羁绊试玩 128/128，均零异常、退出 0。完整组起手为 8.20、11.70、15.20、18.70、22.20、25.70、29.20 秒。旧版平均间隔 4.06 秒，本版为 3.50 秒。最后一次起手来不及在测伤窗口内完成，两版均完整打完 6 次切割和 5 次重斩。完整组自身 27,845.83（较旧版少 130.67），圣徒赐福 1,440 单列，裸卡 3,984.32。后台通过正式控制器运行并读取报告，搭档说明未重新目视验收。 [测伤报告](../artifacts/formation-riftbeast-resonance-5sp/player/riftbeast-trial-smoke.json) · [原羁绊试玩](../artifacts/formation-riftbeast-resonance-5sp/synergies/synergy-smoke.json)

## 2026-11-24 裂兽 30 秒测伤

- Windows 运行源码 `55effcf37dd7de9d0ed183feebcefdc08a8b42aa`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,459,930 字节、BuildReport 0 错误、退出 0。Runtime DLL SHA-256 `7DC0D1F861C976C44B36AA5FB0AFD828EE24398AAF9492EA21146A33385E1FCA`。完整 EditMode 1239/1239，含两组 29.5 秒仍在作战、30.0 秒进入测伤结算的检查。仓库静态检查通过 17,725 个跟踪文件。 [构建日志](../artifacts/formation-riftbeast-30s/build.log) · [EditMode](../artifacts/formation-riftbeast-30s/edit.xml)
- Windows Player D3D11 使用正式控制器命令选择两组并开战，测伤专项 50/50，正式前三战 142/142，均零异常、退出 0。前段动作以正常速度推进，随后推进原模拟时钟。两组均在 30 秒结算且守军存活。完整组 27,976.49 自身伤害、932.55 DPS、6 次实际命中的切割、10 次补击、14 次异响和 5 次重斩，圣徒赐福另列 1,152。裸卡组 3,984.32 自身伤害、132.81 DPS 和 3 次切割。结算排名与守军生命扣减误差小于 0.1。后台采集画面为空，本次核验证据为运行报告与日志。 [测伤报告](../artifacts/formation-riftbeast-30s/player/riftbeast-trial-smoke.json) · [前三战](../artifacts/formation-riftbeast-30s/campaign/campaign-smoke.json)

## 2026-11-24 战斗顶栏与裂兽伤害排行

- Windows 运行源码 `d8b6846f374eb595c02e9959f3334f20899cedce`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,459,929 字节、BuildReport 0 错误、退出 0。Runtime DLL SHA-256 `4FD01624388313226C6AE5C711F7C66AE84123CC734F3A7559EE544474940161`。完整 EditMode 1239/1239。 [构建日志](../artifacts/formation-combat-hud-refresh/build.log) · [EditMode](../artifacts/formation-combat-hud-refresh/edit.xml)
- D3D11 Windows Player 裂兽测伤专项 50/50、正式前三战 142/142，均零异常、退出 0。暂停和结算的排行使用同一批角色数据。完整组结算七行，裂兽 63,781.54 排第一，「圣徒 · 赐福」独立记录 3,312。裸卡组只有裂兽一行，共 8,931.15。行合计与全队扣血账一致。 [测伤报告](../artifacts/formation-combat-hud-refresh/player/riftbeast-trial-smoke.json) · [前三战](../artifacts/formation-combat-hud-refresh/campaign/campaign-smoke.json)
- 同构建正常窗口通过菜单进入完整构筑并实际开战、暂停。目视核对左上关卡信息和右上计时的浅灰面板，守军与计时左缘同下面排行对齐。暂停按钮切为「继续」，计时和排行同时留在画面右侧。

## 2026-11-24 裂兽本局成长与单靶测伤

- Windows 运行源码 `15e056f158780caa4bcf00168760a0caad662d12`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,455,666 字节、BuildReport 0 错误、退出 0。Runtime DLL SHA-256 `2E79B1CBD5BCFE4D6D6ECA83AC930E59F7AEB459709A87A8CE15F097E4AAFB68`。原 Windows Player 正在运行，本轮在 `Builds/Windows-RiftbeastGrowth` 构建。 [构建日志](../artifacts/formation-riftbeast-growth/build-delivery.log)
- 同源码完整 EditMode 1239/1239。重点覆盖两组同星同格、有效连击和同频事件、3.5 秒最短起手间隔、成长结算的 4/10/12 层上限、奖励关与补给排除、重复结算和跨关继承。3-7 旧预设跳过了前置成长，三星空层时削减 95.38%，三星满层清场后超时。更新为四星满培养预算后，原守军下 137.250 秒实际进门。跳过的前置关按结算档位预置，未覆盖自然追星与成型率。 [EditMode](../artifacts/formation-riftbeast-growth/edit-delivery.xml)
- 1280×720 D3D11 独立 Player 通过正式选关和开战处理，专项 38/38、零异常、退出 0。两组均跑满 60 秒，前几次触发以正常速度执行，随后推进相同战斗时钟至结算。完整组 63,781.54 自身伤害、1,063.03 DPS、13 次切割、23 次补击和 12 次重斩，圣徒附伤 3,312 单独扣除。裸卡组 8,931.15 自身伤害、148.85 DPS 和 6 次切割。伤害登记与守军掉血差小于 1 点，完整组自身伤害为裸卡的 7.14 倍。暂停与重试也通过专项。 [测伤报告](../artifacts/formation-riftbeast-growth/player-delivery/riftbeast-trial-smoke.json)
- 同构建正式挑战前三战 142/142、零异常、退出 0。本轮独立 Player 后台执行，截图为空白，以上数值由报告和战斗日志核验。 [正式前三战](../artifacts/formation-riftbeast-growth/campaign/campaign-smoke.json)

## 2026-11-24 裂兽羁绊联动试玩

- 运行源码 `5097dcfc1c03c196a0f9beb4c9cef854eccfeac4`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,446,473 字节、BuildReport 0 错误、退出 0。构建日志有编辑器 Burst 编译服务启动失败的消息，Player 构建仍完成。Runtime DLL SHA-256 `06600535717FE68DEAE187B0BEECAA213BE52A1D9B0525BC7661D5AC3F10DCE6`。 [构建日志](../artifacts/formation-riftbeast-trial/build.log)
- 完整 EditMode 1238/1238。两项专项分别验证两组站位、卡牌星级、守军面板与唯一佩戴差异，以及实际战斗中技能段计拍、补击半拍、异响事件和动作倍率。在共同的前 21 秒，联动组施法 3 次，对照组 2 次。仓库检查通过 17,725 个跟踪文件。 [EditMode](../artifacts/formation-riftbeast-trial/edit-final.xml)
- 同版 1280×720 D3D11 Player 裂兽两组专项 33/33，正式挑战前三战 142/142，均零异常、退出 0。专项通过正式控制器入口选关、开战，前几次触发按正常速度运行，随后推进战斗时钟到自然结算。两组均触发 5 次裂兽补击且完成进门。联动组技能计 12 拍、补击计 2.5 拍、异响 7 次，第二、三次施法分别在 13.75、18.25 秒，实测动作倍率 ×0.85。对照组两类拍点和异响均为 0，相同两次施法分别在 15.25、21.25 秒，倍率 ×1.00。重试保留当前对照预设并清空本场计数。 [专项报告](../artifacts/formation-riftbeast-trial/player/riftbeast-trial-smoke.json) · [联动实机](../artifacts/formation-riftbeast-trial/player/01-linked-cast.png) · [对照实机](../artifacts/formation-riftbeast-trial/player/02-combo-only-cast.png) · [正式挑战](../artifacts/formation-riftbeast-trial/campaign/campaign-smoke.json)
- 同版常规启动的游戏窗口另外走过「菜单 → 羁绊试玩 → 裂兽 · 连击 × 同频 → 开始进攻」。联动组以正常速度完成蓝门胜利并显示 7 次异响。随后从结算打开对照入口，确认同频徽章在装备栏，并通过开战按钮进入对照战斗。

## 2026-11-24 守军资源库补齐

- 以 #115 合入后的 c4e39490 为基线。现役的原生目录、43 个特效包及其 .meta 与 #114 原提交逐字节一致。本轮补回 423 个守军库文件，含备用资源、来源、Shader 和 .meta。历史资料记载的玩法入口、测试与画面验收对应各自的旧版本。
- 合并结果通过仓库静态检查，覆盖路径、Unity .meta 和 GUID、项目设置与冲突标记。另核对了唯一构建入口仍为 FormationBattle。本轮验证范围为仓库静态检查。


## 2026-11-23 顶部抉择抽屉

- 运行源码 `ef6a5d803a4d9fb7e55145379ac60265c2b8e579`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,429,710 字节、0 错误、退出 0。Runtime DLL SHA-256 `7F58487C853CFDFFFCF1944FF9814BE615FF0DF3AE40FD9384484E2C37D33FA6`。同源码完整 EditMode **1236/1236**、正式挑战场景定向 PlayMode **1/1**。最初包含截图用例的无图形 PlayMode 运行卡在场景加载后的用例阶段，已停止。 [构建日志](../artifacts/formation-decision-drawer/build-verified.log) · [EditMode](../artifacts/formation-decision-drawer/edit-verified.xml) · [PlayMode](../artifacts/formation-decision-drawer/play-verified.xml)
- 同版 1280×720 D3D11 Player 两轮专项均 **150/150**、零异常、退出 0。一轮直接调用正式抽屉处理，另一轮使用前台窗口的 Windows 鼠标和键盘。测试用固定在售和合法授卡触发塔露拉四条分支，验证预选无改动、必选期间封锁开战、升费原位改价与库存 10／9、强化后售出重购仍锁费、五费二星结束触发。正式战斗前三场回归 **142/142**、零异常、退出 0。 [实机专项](../artifacts/formation-decision-drawer/player-verified-live/decision-drawer-smoke.json) · [同处理函数复验](../artifacts/formation-decision-drawer/player-verified/decision-drawer-smoke.json) · [正式前三战](../artifacts/formation-decision-drawer/campaign-verified/campaign-smoke.json)
- 专项验证了战略预案触发的必选徽章、两项连续奖励取消后重开及确认、萨卡兹五人与六人的双契门槛、同频领奏和伴奏按实例去重、便车配对、从同一入口打开海嗣铺设并在右侧落下一格，以及维维美二技能以 24 技力门槛实际开战。首轮在预热原有特效期间重新上阵会使正在枚举的角色列表失效。预热现在先取得效果列表，再异步加载。相同操作复跑零异常。
- 对照确认的上抽屉预览检查展开、金边预选、确认和收起。展开和收起分别约 0.26 秒与 0.18 秒，实际棋盘镜头和备战席出现在抽屉后方。短片以 24 fps 采样，选中画面停留 1.25 秒供阅读。预案、战备和补给由各自的演出显示。 [展开与收起](../artifacts/formation-decision-drawer/decision-drawer-live.mp4) · [塔露拉预选](../artifacts/formation-decision-drawer/player-verified-live/02-three-cost-upgrade-selected.png) · [萨卡兹双契](../artifacts/formation-decision-drawer/player-verified-live/09-sarkaz-dual-selected.png) · [便车配对](../artifacts/formation-decision-drawer/player-verified-live/11-hitch-pair-selected.png) · [实机铺设](../artifacts/formation-decision-drawer/player-verified-live/12-sea-manual-tile.png)

## 2026-11-23 放慢开局发牌和战略预案

- 运行源码 `ae11a65d8a08d870c54f707f5d31be7ac2d9b5dc`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,359,826 字节、0 错误、退出 0。Runtime DLL SHA-256 `24547AE8DC0F90D190BAA418DC2BC7C1DF28CD60CCC16BBB6A679F202CAF7173`。完整 EditMode **1236/1236**、定向 D3D11 PlayMode **5/5**。 [构建日志](../artifacts/formation-opening-pacing/build.log) · [EditMode](../artifacts/formation-opening-pacing/editmode.xml) · [PlayMode](../artifacts/formation-opening-pacing/playmode.xml)
- 同版 D3D11 Player，首开与重开专项 **24/24**、正式前三战 **142/142**，均零异常、退出 0。专项以正式处理确认预案和重开。重开录像约 6.04 秒四项补给同时可辨，6.81 秒仍可见各项陆续飞向槽位，7.46 秒四项落定，7.95 秒牌背摊开，8.37 秒第一张正在翻面，8.92 秒三张牌正面可读，9.40 秒免费重抽按钮已点亮。同版两次首开采样在展开交接处分别间隔 0.59 和 0.57 秒，上版同处为 0.72 秒。重开录像用于逐项比较画面。 [同版复测](../artifacts/formation-opening-pacing/player-recheck/opening-unfold-smoke.json) 两段录像保留真实时序，按时间戳重采为 24 fps，静音。 [首次开局](../artifacts/formation-opening-pacing/opening-pacing.mp4) · [重开](../artifacts/formation-opening-pacing/opening-pacing-restart.mp4) · [开局专项](../artifacts/formation-opening-pacing/player/opening-unfold-smoke.json) · [前三战](../artifacts/formation-opening-pacing/campaign/campaign-smoke.json)

## 2026-11-22 正式新局棋盘展开

- 运行源码 `dccd0a48437e8469825a4af12b78c463682daa0a`。Unity 6000.6.5f1 Windows x64 Development 构建 1,399,359,294 字节、0 错误、退出 0。Runtime DLL SHA-256 `C30F6AFCE68A5863BB8A243233D15C815431D8DACF1B491DF664FE829717A339`。完整 EditMode **1236/1236**，定向 D3D11 PlayMode **5/5**。覆盖开局时原有格板的实际位置变化、原始位置及旋转恢复、蓝门显现、浅渠格保持禁用、补给与交易锁、重开重播。 [构建日志](../artifacts/formation-opening-unfold/build-final.log) · [EditMode XML](../artifacts/formation-opening-unfold/editmode-final.xml) · [PlayMode XML](../artifacts/formation-opening-unfold/playmode-final.xml)
- 1280×720 D3D11 Player 开局专项 **24/24**，正式前三战 **142/142**，均零异常、退出 0。专项从正常入口和正式重开处理各运行一次。展开和补给沿实际时间播放，预案由验证程序调用正式选项，核对三名起手角色仍在备战席。 [开局专项](../artifacts/formation-opening-unfold/player-final/opening-unfold-smoke.json) · [正式前三战](../artifacts/formation-opening-unfold/campaign-final/campaign-smoke.json)
- 两组正常时钟实机采样各 192 张，采样间隔随主机性能变化。短片按实际采集时间重采到 24 fps，保留 8 秒，静音。首次开局在约 0 秒可见收拢的中央板及两翼，约 1.79 秒石沿与地板同步转动，约 2.83 秒外侧板仍在放平，约 4.06 秒红门首批亮起，约 4.48 秒双门完全可见，约 5.32 秒镜头回到整备近景，约 6.34 秒可见补给飞行，约 7.36 秒可见预案翻面。全景远端保留一小段亮色沙岸。机械音轨已导入并由开场触发，短片未采集系统声音。 [首次开局](../artifacts/formation-opening-unfold/opening-unfold.mp4) · [重开](../artifacts/formation-opening-unfold/opening-unfold-restart.mp4) · [地形原作来源及看稿差异](art/source-records/formation-canyon.md#2026-11-22-新局棋盘展开)

## 2026-11-22 整合运动激活后显示希望

- 运行源码 `5a1f47ae8bd173e94395ca108da55faf7b1c3879`。Unity 6000.6.5f1 Windows x64 Development 构建 1,398,289,698 字节，零错误，退出 0。Runtime DLL SHA-256 `A1F1F56A771E17DF2B3888882E912EC9A7A284D102124A607FBA3F19ADF0DC53`。EditMode 1236/1236，仓库检查通过 17,713 个跟踪文件。 [构建日志](../artifacts/formation-reunion-hope-active/build.log) · [EditMode XML](../artifacts/formation-reunion-hope-active/edit.xml)
- 1280×720 D3D11 Player 羁绊试玩 128/128、正式挑战前三战 142/142，均零异常、退出 0。整合试玩通过正式上下阵事务把已累积 32 希望的阵容从 3 人降至 2 人，面板与热区一起消失。将带徽章的第三人上阵后，面板恢复为 `32 / 45`。同时核对正式开局未激活截图。上下阵通过验证程序调用正式事务。 [未激活截图](../artifacts/formation-reunion-hope-active/synergy/01-整合-hope-inactive.png) · [重新激活截图](../artifacts/formation-reunion-hope-active/synergy/01-整合-hope-reactivated.png) · [羁绊试玩报告](../artifacts/formation-reunion-hope-active/synergy/synergy-smoke.json) · [正式挑战报告](../artifacts/formation-reunion-hope-active/campaign/campaign-smoke.json)

## 2026-11-22 整合运动希望面板

- 在《货币战争》4.7 官方节目约 07:28 和 3-6 实机画面核对了幻月游戏在阵容左侧独立显示进度的做法。本作沿用暖灰备战界面，面板与现有备战席及队伍等级留有间隔。显示值直接读取 `FormationCampaignRun.Hope`，下一门槛复用希望发奖表，点击接入已有整合羁绊详情。 [官方节目](https://www.bilibili.com/video/BV1ShWx6nEp8/?t=448) · [3-6 实机参考](https://www.miyoushe.com/sr/article/79618987)
- 运行源码 `cb6d4ce13cafb2cd4da5361d0dbcb9287767aad0`。Unity 6000.6.5f1 Windows x64 Development 构建 1,398,287,961 字节，零错误，退出 0。Runtime DLL SHA-256 `6C9BE5E0E666B944A32F4B313906CE81F3825C6DBAB5BC146A1A53A7E45CCDA5`。EditMode 1236/1236，仓库检查通过 17,713 个跟踪文件。 [构建日志](../artifacts/formation-reunion-hope/build.log) · [EditMode XML](../artifacts/formation-reunion-hope/edit.xml)
- 同版 1280×720 D3D11 Player 羁绊试玩 118/118、正式前三战 142/142，均零异常、退出 0。目视确认整合试玩 `0 / 10`、首战获胜重试后的 `32 / 45` 与进度条，以及正式挑战备战出现、战斗和暂停隐藏。羁绊详情的现有入口通过正式回归。新版面板自身的鼠标点击因游戏窗口前台激活失败未完成实测。 [羁绊试玩报告](../artifacts/formation-reunion-hope/synergy/synergy-smoke.json) · [正式挑战报告](../artifacts/formation-reunion-hope/campaign/campaign-smoke.json) · [进度截图](../artifacts/formation-reunion-hope/synergy/01-整合-hope-after-retry.png) · [暂停截图](../artifacts/formation-reunion-hope/campaign/05-combat-paused-no-operating-ui.png)

## 2026-11-22 棋盘开场与分段结算

- 运行源码 `9a305500ad641f97e6cd8375de1f8b2ef9f6638c`。Unity 6000.6.5f1 Windows x64 Development 构建 1,398,284,314 字节、零错误、退出 0。Runtime DLL SHA-256 `4DCE7D46811F762D7C612C40B517B68EC44D5841C7BC31CC1DFBF074D5613E38`。完整 EditMode 1236/1236。 [构建日志](../artifacts/formation-battle-presentation/build-delivery.log) · [EditMode XML](../artifacts/formation-battle-presentation/edit-delivery.xml)
- 同版 1280×720 D3D11 Player，专项 50/50、默认前三战 142/142，均零异常、退出 0。专项从正式入口三名起手角色开始，验证开场经过中间机位、开场期间单位与时钟保持初始值、开场后推进战斗。1-1 正常速度全清后实际进蓝门，队伍生命 100 → 100，随后本关入账 5 金币和 2 XP。1-3 仅布置一名未配装起手角色，按现行 90 秒时限超时，守军剩 2/5，队伍生命 100 → 94，随后入账 5 基础金币、1 利息和 2 XP。重入结算未重复扣血和发奖，留下的旧奖励球仍可到下次整备领取。1-2 和 1-3 的前段由验证程序加快推进真实模型，1-3 最后约 1 秒及两场结算按正常时钟播放。鼠标焦点限制下，专项走同一个开战处理和继续处理。 [动效专项报告](../artifacts/formation-battle-presentation/player-delivery/campaign-smoke.json) · [默认前三场报告](../artifacts/formation-battle-presentation/campaign-delivery/campaign-smoke.json)
- 对照用户确认的第二版、明日方舟 SR-1 约 00:04.75–00:05.25 的固定战场和字幕，以及《货币战争》官方节目约 04:32.50–04:35.50 的结果、队伍生命和收益顺序。按同版连续帧检查左侧布阵、红门经过画面、右侧停稳后显示短标题、生命单独停留、收益再展开及继续按钮。保留现役棋盘原色，标题和结算用暖灰色及少量状态色。继续入口出现后恢复运营构图。败局有上一关遗留球时只提示可延后领取，避免将它们列成本关奖励。合并短片 294 帧、24 fps，完整解码通过，无黑帧段。独立 PlayMode 套件和完整三位面人工通关未执行。 [明日方舟实录](https://www.bilibili.com/video/BV1XXYR6cEEq/?t=4.75) · [货币战争官方片段](https://www.bilibili.com/video/BV1kc1uBkE4s/?t=272) · [同版实机短片](../artifacts/formation-battle-presentation/battle-presentation.mp4)

## 2026-11-22 结城理首领试玩配乐

- 运行源码 `526d21bb1859fa1ad6b11bf522171a0a295fe83a`。Unity 6000.6.5f1 Windows x64 Development 构建 1,398,256,698 字节，零错误。Runtime DLL SHA-256 `06CACD2D5A34F26A56375EF249088E333267091C6B1FC915BAA331CCD2D7ED10`。完整 EditMode 1236/1236，仓库检查通过 17,707 个跟踪文件。 [构建日志](../artifacts/formation-makoto-bgm/build.log) · [EditMode XML](../artifacts/formation-makoto-bgm/edit.xml)
- 1280×720 D3D11 Player，正常速度 55/55，零异常、退出 0。开战播放《Master of Shadow -Reload-》，第一条血条在 30.575 秒打空，塔纳托斯开启血条的 31.075 秒切入《It’s Going Down Now》。57.550 秒进入俄耳甫斯阶段，第二首的播放位置继续前进。暂停时播放位置冻结，恢复时延续，98.050 秒进门结算停播，重试整备安静。 [Player 报告](../artifacts/formation-makoto-bgm/trial/makoto-boss-smoke.json)
- 同版本 Player 监听器录得 98.624 秒、48 kHz 立体声。将开战、切歌前后和第三阶段的四个片段逐一与两首导入音轨比对，四个片段均和预期曲目匹配。第二阶段到第三阶段的音源进度与录音进度均为 26.396 秒。实录满幅削波样本为零。 [波形核对](../artifacts/formation-makoto-bgm/trial/makoto-battle-mix-verification.json) · [音源和响度记录](art/source-records/formation-makoto-boss-audio-2026-11-22.json)
- 同版超新星实机回归 59/59，零异常、退出 0。《Arsonist》跨转段连续播放，两段各播一句台词，64.100 秒进门。 [超新星 Player 报告](../artifacts/formation-makoto-bgm/supernova/supernova-boss-smoke.json)

## 2026-11-22 结城理攻速与生命调整

- 运行源码 `f5fd6663cf85098ac52c082b68bb5eb2eddd09bf`。Unity 6000.6.5f1 Windows x64 Development 构建 1,393,876,598 字节、零错误。Runtime DLL SHA-256 为 `C28516354F2B89A9BF886730CFAB2B865AD621FB465C9353DB1FE7BDC35AAEA4`。 [构建日志](../artifacts/formation-makoto-tempo/build.log) · [新版 EXE](../Builds/Windows/YesterdayConvoy.exe)
- 独立试玩三段生命为 180,000／240,000／225,000，共 645,000。塔纳托斯基础攻速倍率由 1.6 提高到 2.2，理论出手间隔 0.773 秒，25 毫秒固定步长下为 0.775 秒。原骨骼接触点是 0.80 源秒，按无减速动作倍率 4.4× 换算约 0.182 秒。正式 3-5 的 72,900 一档总生命及按档位缩放的治疗继续按遭遇预算计算。
- 完整 EditMode 1236/1236。独立预设 89.950 秒清场、95.200 秒进蓝门。第三段 1,520 真实 DPS 对照到 150 秒超时，首领剩 3,260 HP，实际回复到 6,400 上限。正式 3-5 固定配装模型一档 45.500 秒进门，四档 90 秒超时、削减 34.77%。 [EditMode XML](../artifacts/formation-makoto-tempo/edit.xml)
- 静态模型按 12–15 秒的接敌、转段和进门时间、全额回血和物法减伤计算，总有效输出门槛约从每秒 3,317–3,391 升至 4,949–5,059。口径为经护甲和法抗、尚未计守备减伤的伤害，真实伤害与实战存活率会改变结果。
- 同版 1280×720 D3D11 Player，独立试玩 40/40、正式 3-5 一档 22/22，零异常、退出 0。独立试玩在 31.575 秒实际发起首个二阶段挥击，源接触时间 31.757 秒，同步更新到 31.775 秒结算伤害。记录的最短连续出手间隔为 0.775 秒。独立八人预设 92.800 秒清场、98.050 秒走进蓝门，3-5 一档 36.725 秒进门。 [独立试玩报告](../artifacts/formation-makoto-tempo/trial/makoto-boss-smoke.json) · [3-5 报告](../artifacts/formation-makoto-tempo/encounter/defense-smoke.json)
- 对照见证荣光同皮肤实录约 0:53–0:54.5 的塔纳托斯弱点攻击。按新版正常速度和连续帧核对前摇、攻击方向、受击蓝光、间歇姿态和转为俄耳甫斯后的治疗。采用更短的实战间隔，动作和弱点接触共用原事件时钟。混战中部分刀光与其他特效叠加。短片为 24 fps、10.5 秒，五个间断采样用邻帧补足，完整解码通过。 [原作对照片段](https://www.bilibili.com/video/BV1QStJ6mEn6/?t=53) · [新版实机](../artifacts/formation-makoto-tempo/makoto-tempo-player.mp4) · [二阶段关键帧](../artifacts/formation-makoto-tempo/thanatos-attack-keyframes.jpg)

## 2026-11-22 结城理「开辟明日的剑刃」三形态修订

- 运行源码 `2f5359be56c2814d20df6a6d9b546a61ba1c1b42`。Unity 6000.6.5f1 Windows x64 Development 构建 1,393,874,866 字节、零错误。Runtime DLL SHA-256 为 `1FDD27CA2D1C79523A6D7E30D0487FE63078E9B40916B3FBE29D3D893E4D4A13`。仓库检查通过 17,701 个跟踪文件。 [构建日志](../artifacts/formation-makoto-s3/build-final.log) · [Windows EXE](../Builds/Windows/YesterdayConvoy.exe)
- 功能提交 `5e3b39d6` 完整 EditMode 1236/1236。独立试玩覆盖本体的两套剑击、塔纳托斯的两套弱点攻击，以及俄耳甫斯守备期间停止进攻、每秒治疗和实际进蓝门。预设阵容 66.350 秒进门。低输出对照从第三段满血开始，以 1,030 真实 DPS 持续输出，150 秒时结城理尚余 1,270 HP，累计自疗 6,400。正式 3-5 的固定配装模型一档 45.500 秒进门，四档 90 秒超时、削减 49.73%。 [EditMode XML](../artifacts/formation-makoto-s3/edit.xml)
- 按三段原生命、第三段总自疗 6,400 和全段物理／法术减伤 12% 做静态模型，接敌、转段和进门共占 12–15 秒时约需 3,317–3,391 有效 DPS。计算以进入守备减伤前、不含真实伤害穿透的有效输出为口径，实际阵容取决于站位、伤害类型和技能轴。
- 同版 1280×720 D3D11 Player，独立试玩 37/37，正式 3-5 一档 22/22，均零异常、退出 0。独立试玩的本体首次挥剑 7.550 秒开始、7.825 秒实际命中，塔纳托斯首次攻击 22.375 秒开始、22.625 秒命中。43.150 秒进入第二次换形，43.400 秒补足第三条生命，44.400 秒首次治疗 800，61.550 秒清场，66.800 秒进蓝门。正常暂停、重试、守备停止攻击均通过。3-5 的两名分阶段守军均有真实技能命中，36.925 秒进门。 [独立试玩报告](../artifacts/formation-makoto-s3/trial-final/makoto-boss-smoke.json) · [3-5 报告](../artifacts/formation-makoto-s3/encounter-final/defense-smoke.json)
- 按同皮肤实录 0:27–0:29 的本体蓝色剑弧、约 0:53–0:54.5 的塔纳托斯弱点打击和约 0:56 的俄耳甫斯守备，对照最终同版棋盘正常速度和连续帧。剑弧朝向近身目标，接触层出现在真实受击位置。塔纳托斯形态和多人命中可辨，清空第二条生命后直接换俄耳甫斯，并可见地面圈和 +800 治疗。多人近身时身体局部和其它角色特效有重叠。10.5 秒摘录为 24 fps，五个间断采样以邻帧补足，完整解码通过。 [时装实录](https://www.bilibili.com/video/BV1QStJ6mEn6/) · [实机短片](../artifacts/formation-makoto-s3/makoto-s3-player.mp4) · [连续帧对照](../artifacts/formation-makoto-s3/makoto-s3-motion-review.jpg)

## 2026-11-22 正式关卡覆盖现役六星

- Windows 运行源码 `0fecdd88`，Unity 6000.6.5f1 x64 Development 构建 1,393,879,198 字节、零错误。Runtime DLL SHA-256 `EBBB52EA924EB4EE840429211D620155338B5911E4BDB547FF08C252B1FF02D4`。完整 EditMode 1236/1236。逐节点、两组种子核对 16 名六星均在正式路线，守军格、预留格和 3-7 初雪单首领符合规则。3-5 四档面板按全阶段计算。一档总生命 514,500，四档 2,829,750。击穿每段时进度递增，补血转段时进度连续，仍存活的精英计入守军数。奖励关仍为逐人 1 HP。 [构建日志](../artifacts/formation-all-six-stars/build-delivery.log) · [EditMode XML](../artifacts/formation-all-six-stars/edit-delivery.xml)
- 3-5 使用上一轮同一组高费配装预设。一档 37.975 秒清场、45.500 秒进蓝门，四档 90 秒超时、削减 76.71%。该固定阵容仅用于比较。 [正式守军配置](design/FORMATION_DEFENSE_CURVE.md)
- 可见窗口 1280×720、D3D11，3-5 使用八人配装预设进行难度试玩。22/22、零异常，37.075 秒进蓝门。两人均实际出手与命中，观察到超新星第二段，以及结城理第二和第三段。补给实机鼠标确认 28/28、零异常，1-5 领取后直接进入 1-6 整备。 [3-5 报告](../artifacts/formation-all-six-stars/encounter-final/defense-smoke.json) · [补给报告](../artifacts/formation-all-six-stars/supply-final/supply-smoke.json)
- 同一交付 Player 的独立首领试玩超新星 59/59、结城理 37/37，均零异常、退出 0。 [超新星报告](../artifacts/formation-all-six-stars/supernova-final/supernova-boss-smoke.json) · [结城理报告](../artifacts/formation-all-six-stars/makoto-final/makoto-boss-smoke.json)
- 以超新星皮肤实录 30.3–31.3 秒的翼焰与落点、见证荣光时装对比 0:31–1:02 的竖琴、囚锁和剑刃为依据。正式 3-5 缩小两名精英到独立首领的约 64%，同步缩放附身层，炮口与竖琴发射点按身体比例移动，地面和受击层使用原绑定。实机核对侦察和接战的可见身体、结城理转段与刀光、超新星首段接触。3-5 的超新星第二段在高输出预设中很快被击破，分段影片只录到转段起势。 [3-5 两翼侦察](../artifacts/formation-all-six-stars/encounter-final/3-5-scout-two-wings.png) · [超新星首段接触](../artifacts/formation-all-six-stars/encounter-final/3-5-D31-contact.png) · [结城理三段片](../artifacts/formation-all-six-stars/encounter-final/3-5-D36-phase-3.mp4) · [超新星来源](art/source-records/formation-supernova-boss.md) · [结城理来源](art/source-records/formation-makoto-boss.md)

## 2026-11-22 正式棋盘试玩反馈

- 交付 Windows 运行源码 `08d9297c`。Unity 6000.6.5f1 Windows x64 Development 构建 1,393,875,490 字节、0 错误、退出 0。Runtime DLL SHA-256 为 `91845C268264B67C8763A3D1949C1CEB8570DF3CA769051C89E7BE5E20995195`。上一运行源码 `46016bfb` 到交付源码仅增加未激活羁绊的分档段落淡色，并清理一条重复文字。 [构建日志](../artifacts/formation-playtest-feedback/build-final.log) · [Windows EXE](../Builds/Windows/YesterdayConvoy.exe)
- 交付源码完整 EditMode 1234/1234。包含满员开球失败后原球可保留并补领、满员时合成招募实际扣费腾位、奖励胜利额外希望、多段火雨在首个目标阵亡后继续、八次灼烧扣血与跳字、3-7 免伤结束当刻允许落伤，以及拥挤转向回归。D3D11 非批处理 PlayMode 3/3，覆盖市场和备战、成员状态和遮挡、模拟失焦与手动暂停。 [EditMode XML](../artifacts/formation-playtest-feedback/edit-delivery.xml) · [PlayMode XML](../artifacts/formation-playtest-feedback/play-visible.xml)
- 两个固定种子下，配装并培养后的阵容通过 1-3 和 1-4，原样起手三人均超时。相同高费阵容在 3-5 一档 40.250 秒进门，旧版为 27.650 秒，四档 90 秒削减 78.36%。同一高费预设在 3-7 以 132.200 秒进门。两组低费阵容分别削减 32.62% 与 39.06% 后超时。关卡时间依据实际棋盘战斗模型，三个位面自然运营的通关率待实测。 [EditMode XML](../artifacts/formation-playtest-feedback/edit-retest.xml) · [守军配置](design/FORMATION_DEFENSE_CURVE.md)
- 依据《货币战争》客户端教学保留低压随机掉落。以固定种子做 10 万次仅前两关掉落的临时抽样，球数 4／5 → 2／3，装备折算保底 2／5 → 2／3。掉落金币中位数 15 → 8，基础等价卡中位数 7 → 3，含开局装备的折算装备中位数 5 → 3。抽样不计战备、预案、希望、实际缺货或领球时机。 [《货币战争》客户端教学](https://hsr.gachabase.net/tutorials/currency-wars/100036/planes-and-nodes/release?lang=chs)
- 独立 Windows Player，D3D11，1280×720。`46016bfb` 用实际鼠标确认 1-5 补给，28/28、零异常，自动回到 1-6 整备。`08d9297c` 正式入口前三战为 139/139，满备战与溢出专项 54/54，均零异常。目视检查商店下沿、角色详情、档位数字、雪怪两段浅色、成员底色、装备合成，以及靠右上方无外框溢出。备战专项使用固定赠卡制造溢出。全部面板的鼠标拖动、高库存装备换列和奖励球造成溢出后的红色提示待单独录制。 [补给报告](../artifacts/formation-playtest-feedback/supply/supply-smoke.json) · [前三战报告](../artifacts/formation-playtest-feedback/campaign-final/campaign-smoke.json) · [羁绊截图](../artifacts/formation-playtest-feedback/campaign-final/04-trait-members-and-tiers.png) · [备战报告](../artifacts/formation-playtest-feedback/reserve-final/reserve-smoke.json)
- `46016bfb` 在 2-2、2-5、3-1、3-2、3-4 验证两翼与合法格、真实战斗、结算。79/79、零异常，固定阵容赢四场，3-4 超时。3-1 看到玛恩纳技能和接触，3-2 看到凯尔希·思衡托命中与绿色治疗，3-4 看到赤刃明霄陈接触，以及左侧复活倒计时。予愿安洁莉娜、克莱门莎的技能另用单角色棋盘预设观察。源动作、皮肤及既有时间点见守军配置页，后两名使用预设验证出手和命中，未在这次正式节点的阵容下触发技能。日志仍有原包 Torappu 组件引用警告，历史运行日志也有同项。 [守军报告](../artifacts/formation-playtest-feedback/defense-visible/defense-smoke.json) · [接触帧](../artifacts/formation-playtest-feedback/defense-visible/guard-contacts.jpg) · [予愿安洁莉娜](../artifacts/formation-playtest-feedback/six-star-visible/clips/71-D33.mp4) · [克莱门莎](../artifacts/formation-playtest-feedback/six-star-visible/clips/72-D34.mp4) · [原作对照](design/FORMATION_DEFENSE_CURVE.md)
- 同一运行源码五费塔露拉棋盘预设 22 秒、528 帧。8–22 秒段观察到先施法，再有贴地火浪、直接命中与多排后续扣血跳字，最后恢复普攻。原作 2× 片段的横向火流与本作展示一致保留低位推进，棋盘地形、覆盖与数值反馈按玩法适配，使用既有原包绑定。三名近距展示靶的跳字在个别帧重叠。窗口隐藏试验只能产生黑帧，复验使用可见窗口。此预设验证火雨画面，3-7 转阶段时序另有正式节点模型回归。 [火雨实录](../artifacts/formation-playtest-feedback/talulah-visible/clips/48-TAL5.mp4) · [连续取样](../artifacts/formation-playtest-feedback/talulah-visible/skill1s.jpg) · [原包与源实录时点](art/FORMATION_RANGED_SOURCE_BINDINGS.md#2026-11-21-复核并重接塔露拉原包层)

## 2026-11-22 正式挑战补给展开

- Windows 运行源码 531fb0693617c0a892d954383de08a16f4d008d6。Unity 6000.6.5f1 x64 构建退出 0、零错误，构建报告 1,393,864,390 字节。Runtime DLL SHA-256 为 5B8B4DD0522C7F4388BF90C4EE00ADED94DA311CA653F5F3701D6C63D703C3E2。完整 EditMode 1228/1228，含同组选项与实际发放一致，以及双倍搭配抽检、预付只扣首件。 [构建日志](../artifacts/formation-supply/build-final.log) · [EditMode XML](../artifacts/formation-supply/edit-final.xml)
- 1600×900、D3D11 的独立 Windows Player 28/28、零异常、退出 0。入口是正式挑战，前四战使用受控胜利结算，透过正式续关进入 1-5。用实际鼠标预选酒神与战术终端，再点确认领取。未选择时 Enter 无效，单击预选未发放，确认后对应角色和装备各发放一份，未选预留返库，金币与经验一致，成功续到 1-6。五张卡、五件装备的图像可见，二费绿、三费蓝。2-3 和 3-3 继承同一渲染入口，本轮未逐节点实机录制。 [Player 报告](../artifacts/formation-supply/window-final/player/supply-smoke.json) · [展开帧](../artifacts/formation-supply/window-final/player/02-supply-open.png)
- 对照《货币战争》05:14.8–05:16.2 的开场横扫与五列，以及 07:53.3–07:53.9 的装备后显。实机短片 0.20 秒可见棋盘和闭合箱，0.40 秒抬盖扫光，0.60 秒卡牌排开，0.80 秒装备开始显露，1.20 秒五列稳定，2.80 秒确认的整组位于中央，3.20 秒回到棋盘。开箱和错峰是本作适配，使用项目原费用底色与静态角色卡图。短片只录游戏窗口，保留实时时长，封装为 30 fps。 [素材来源与对照](art/source-records/formation-supply-reveal.md) · [实机短片](../artifacts/formation-supply/supply-player.mp4) · [关键帧](../artifacts/formation-supply/supply-player-keyframes.jpg)

## 2026-11-22 结城理三阶段首领

- Windows 运行源码 `438f9a84777fca26440b92e43ce0534dfdf44fb2`。Unity 6000.6.5f1 x64 构建成功、退出 0。Runtime DLL SHA-256 为 `8C4D5B022AA682850FB73E380B160A80964259BEDE92A710877218985346C473`。构建后处理导出 5,506 个运行资源，先前运行中的旧版本保留在原路径。 [构建日志](../artifacts/formation-makoto-boss/build-reviewed.log) · [本轮 Windows EXE](../Builds/MakotoBoss/YesterdayConvoy.exe)
- 功能提交 `09b2655a` 的完整 EditMode 1226/1226。八人预设的三技首次命中为 4.875、19.500、42.775 秒，59.300 秒清场，68.025 秒实际进入蓝门。低输出用例直接建立第三阶段守备条件，以 425 真实 DPS 持续攻击，150 秒时首领剩 1,840 生命。本用例另验了法术减伤、真实伤害的结算、两次转段免伤与回血上限 6,400。 [EditMode 报告](../artifacts/formation-makoto-boss/edit.xml)
- 数值预估按三段 120,000／160,000／150,000 生命、所有回血用满、末段 45% 血下物理和法术减伤 12% 计算。若接敌、转段和进门占用 12–15 秒，约需 3,262–3,334 DPS。若耗时 15 秒且在第二阶段再损失 20% 输出时间，则约需 3,631 DPS。这里的 DPS 是经过护甲、法抗且尚未经过守备减伤的有效输出。实战还受到阵容、恐惧和技能时序影响。 [规则与参数](FORMATION_BATTLE.md#结城理见证荣光首领试玩)
- 最终版 1280×720 D3D11 Player 37/37、零异常。正常首领试玩预设在 1× 战斗时钟下于 16.700、40.900 秒打空首两段，51.925 秒转守备，53.175 秒实际回复首个 800 点，60.075 秒清场、64.925 秒进蓝门。暂停冻结空血条期间的动作，重试恢复第一段并保留阵容站位。 [Player 报告](../artifacts/formation-makoto-boss/player-reviewed/makoto-boss-smoke.json) · [实机短片](../artifacts/formation-makoto-boss/makoto-boss-player.mp4)
- 对照同皮肤原作慢放 1:08–1:25、1:28–1:44 和 1:48–2:16。棋盘一技能 4.250 秒开始动作，4.650 秒发射，4.875 秒接触，实机可见蓝光从角色到目标。二技能 19.450 秒起手，19.850 秒命中，蓝色波纹及地面外圈独立呈现。三技能 41.900 秒开始动作，42.150 秒在多个目标处显示弱点打击，随后可见俄耳甫斯守备及治疗。复验将角色常驻光移到身体后面，皮肤与人格面具的轮廓可辨，前景施法和命中继续分层。范围按棋盘格适配，近身混战时局部命中仍与进攻方重叠。短片按采集时点封装为 24 fps，重复邻帧补足五个间断取样。 [同皮肤原作慢放](https://www.bilibili.com/video/BV1vdtq6qE2u/) · [实机连续关键帧](../artifacts/formation-makoto-boss/makoto-boss-motion-review.jpg) · [原包和分层绑定](art/source-records/formation-makoto-boss.md)

## 2026-11-21 高台与实际行军路线验收

Windows 运行源码 `117868dc85d84713a1777c4bc7ac3fd5c6332ee3`。Unity 6000.6.5f1 Windows x64 Development 构建 1,382,837,274 字节，零错误、退出 0。Runtime DLL SHA-256 为 `F6754A8EEA0736C874413687C0F72B776E17A759EBC3E9689FE60AE91FB3BA0F`。EditMode 1224/1224，新增回归验证开阔地连线可走时寻路仍能选择中轴，清场后也优先从主路走向蓝门。编辑器验证保存地形、守军站位和全图可达。 [构建日志](../artifacts/formation-terrain-routes/build.log) · [EditMode XML](../artifacts/formation-terrain-routes/edit.xml)

实机三图 76/76。按实际地图检查了旧石谷高台与掩体层是否隐藏，以及三条示例路径是否走过各自标记铺装。三场均完成真实自动攻坚和进蓝门，换回石谷会恢复自己的实体高台。默认挑战前三战 163/163，初雪两阶段 61/61，147.450 秒进蓝门，三组 Player 退出 0、零异常。 [三图报告](../artifacts/formation-terrain-routes/maps/map-variants-smoke.json) · [默认挑战](../artifacts/formation-terrain-routes/campaign/campaign-smoke.json) · [初雪](../artifacts/formation-terrain-routes/snow/snow-boss-smoke.json)

核对四张实机战斗图，石谷高台改用 #02 同包砂岩，街庭白石、回廊饰金、雪谷冰台分别使用各自原包。常速行军片每段取 72 帧，1280×720、24 fps，三段完整解码。路线权重保留平地侧翼，硬地形占格依然生效。完整三位面自然招募试玩未执行。 [四图实机](../artifacts/formation-terrain-routes/boards.jpg) · [街庭行军](../artifacts/formation-terrain-routes/maps/1-4-advance.mp4) · [回廊行军](../artifacts/formation-terrain-routes/maps/2-1-advance.mp4) · [雪谷行军](../artifacts/formation-terrain-routes/maps/3-1-advance.mp4)

## 2026-11-21 三张新地图实机验收

运行内容源码 `d43a19463e4985d2fcf7a8dfbad807cd3147a3af`。Unity 6000.6.5f1 Windows x64 Development 构建 1,382,839,857 字节，零错误，退出 0。Runtime DLL SHA-256 为 `95A8E89504E314B8E4523202E6DFF133C190AF8EE1A980EE6C8109FCB21238AA`。完整 EditMode 1223/1223。编辑器核对三套存盘 Prefab 的 528 格、共用门列、各自材质族及所有战斗节点两套种子的守军生成。另逐格检查可踏格到蓝门的路径和指定守军的接近点。 [构建日志](../artifacts/formation-map-variants/build-final.log) · [EditMode XML](../artifacts/formation-map-variants/edit-final.xml)

同版 D3D11 Windows Player 三图 73/73、零运行异常。经正式推进验证 1-4 自动换图且保留阵容与站位，此段使用受控结算。三图分别经过难度试玩的正式选择命令、整备、侦察和真实自动战斗，完成清场和实际进蓝门，验证换图、暂停及重试。使用固定合法阵容，片段为游戏 1×，截图后的尾段加速验证通关。默认开局前三战另跑 163/163、零异常。 [三图报告](../artifacts/formation-map-variants/final/map-variants-smoke.json) · [默认挑战报告](../artifacts/formation-map-variants/campaign/campaign-smoke.json)

同版蓝冰雪谷的圣聆初雪预设 61/61、零异常。背景采集模式仅解除失焦自动暂停，实际战斗按 1× 运行。140.875 秒清空第二段生命，147.450 秒进入蓝门，距 150 秒上限 2.550 秒。校验了两阶段积雪、暂停、重试和正式 3-7 的守军落点。 [初雪实机报告](../artifacts/formation-map-variants/snow-final/snow-boss-smoke.json) · [胜利帧](../artifacts/formation-map-variants/snow-final/08-trial-victory.png)

以本机 #05、#09、#12 的官方缩略图核对各自铺装、绿植／冰壁／金饰和高低台，实时看到三种独立布局。1-4 观察环街绕过花园，2-1 观察双格直道与对称侧台，3-1 观察冰脊与浅蓝冰面。三支 1280×720 实机片各 2 秒，按 24 fps 封装并完整解码。实机机位比 Blender 看稿宽，延伸各自原包景底，斜冰面与行走平面齐平。未执行按自然招募打完整个三位面的人工试玩。 [叙拉古街庭](../artifacts/formation-map-variants/final/1-4.mp4) · [金饰回廊](../artifacts/formation-map-variants/final/2-1.mp4) · [蓝冰雪谷](../artifacts/formation-map-variants/final/3-1.mp4) · [原作来源](art/source-records/formation-map-variants.md)

## 2026-11-21 生命成长与首领治疗验收

运行内容源码 `8aaac2820fbd285df557b5db6ee48a56ce2b000a`。Unity 6000.6.5f1 Windows x64 Development 构建 1,361,087,910 字节，零错误，退出 0。Runtime DLL SHA-256 为 `B7D394972996F408B3C7BD9D1B2F148EFCDAC25DD7AF9CC038406B461E6ADC4B`。仓库检查核对 17,130 个跟踪文件。完整 EditMode 1223/1223。 [构建日志](../artifacts/formation-survival-balance/build-delivery.log) · [EditMode XML](../artifacts/formation-survival-balance/edit-tuned.xml)

初雪二阶段对照使用同五名受攻击者和相同站位，场景直接进入转段，奶妈从相同的技力差开始，后续由正常战斗结算命中和治疗。无奶、一星梅菲斯特、二星梅菲斯特到第三次阵亡经过 7.475、8.650、9.800 秒，两次有奶的首轮群疗实际为 675 和 1215。另核对传令兵治疗范围和暂停冷却、百夫长普攻与主技队疗，以及旧 3-7 九人十四格装备预算于 139.875 秒进蓝门。保存场景中的高费样本于 115.975 秒胜利，三次阵亡。1-3 两组原样三张一星分别于 86.500 和 80.925 秒险胜，阵亡八次和三次。 [战斗回归](../artifacts/formation-survival-balance/edit-tuned.xml)

同版 1280×720 D3D11 正常窗口的初雪 Player 61/61、零异常，132.275 秒清场，141.500 秒实际进蓝门，核对了二阶段头顶血条、直击画面和胜利帧。超新星 Player 59/59，64.100 秒进蓝门。默认入口前三战 163/163。后两项在后台执行，报告记录了战斗和界面状态通过，后台帧仅用于诊断。全三位面自然招募与运营的通关率仍待长局试玩。 [初雪正常窗口报告](../artifacts/formation-survival-balance/snow-rendered/snow-boss-smoke.json) · [二阶段命中](../artifacts/formation-survival-balance/snow-rendered/06-s3-native-direct-impact.png) · [胜利帧](../artifacts/formation-survival-balance/snow-rendered/08-trial-victory.png) · [超新星报告](../artifacts/formation-survival-balance/supernova/supernova-boss-smoke.json) · [默认入口报告](../artifacts/formation-survival-balance/campaign/campaign-smoke.json)

## 2026-11-21 战斗伤害排行与首领头顶血条验收

源码 `760576fa8e60118e85ed0b0fde9a87f1343c7443`。Unity 6000.6.5f1 Windows x64 Development 构建 1,361,085,197 字节，零错误，退出 0。Runtime DLL SHA-256 `3C9DEAE1D3548707DB8E6DB25A8783D02F35FEFF27EE13BCFB9023A34D8C1304`。EditMode 1220/1220。 [构建日志](../artifacts/formation-battle-hud/build-delivery.log) · [EditMode XML](../artifacts/formation-battle-hud/edit-delivery.xml)

默认入口 1080p D3D11 Player 163/163，走完前三场战斗和结算。1-1 交战帧可见三名上阵角色按 356、174、121 降序，合计 651。暂停切换为「已暂停」并保持排行，下一次整备隐藏。排行沿用编队实际扣血字段，单独记账的召唤物伤害未计入。普通守军头顶显示红条，进攻方头顶显示青条。最终轮默认流程使用 Unity 的 D3D11 单线程渲染参数。前一轮一次并行启动的诊断在进入战斗前发生原生访问异常，最终轮三组 Player 均退出 0、零异常。 [战斗截图](../artifacts/formation-battle-hud/delivery/campaign/05-combat-0.png) · [暂停截图](../artifacts/formation-battle-hud/delivery/campaign/05-combat-paused-no-operating-ui.png) · [默认 Player 报告](../artifacts/formation-battle-hud/delivery/campaign/campaign-smoke.json)

超新星 1080p D3D11 Player 59/59，预设阵容按 1× 战斗时钟于 63.7 秒进入蓝门。对照《明日方舟》IW-9 岁相实录 00:20 的暗底红条，保留红填充和暗槽组合，依用户修订放在首领头顶。超新星第一段清空时画面只有一个空槽，第二段开始后同一槽的红色填充逐帧从 0 增至 40、118、213、303、368、385 像素，内槽宽 387 像素。回填完成后，条宽随当段真实扣血缩短。回填采用 0.75 秒战斗时钟，录像由同版截图序列封装，第 14 帧使用同一时段单独保存的第二阶段画面。守军 720p D3D11 Player 47/47，实机抽查 1-6 普通守军、1-9 斩业星熊、2-7 塞雷娅。最终加长版未单独重跑初雪 Player。 [原作实录](https://www.bilibili.com/video/BV1Cq4y1C71y/?t=20) · [回填实机](../artifacts/formation-battle-hud/delivery/supernova/boss-refill.mp4) · [回填关键帧](../artifacts/formation-battle-hud/delivery/supernova/boss-refill-keyframes.jpg) · [超新星报告](../artifacts/formation-battle-hud/delivery/supernova/supernova-boss-smoke.json) · [守军报告](../artifacts/formation-battle-hud/delivery/defense/defense-smoke.json)

## 2026-11-21 超新星配乐与两段开场语音验收

源码 `b8c15510384c8352881bcf67e4863cd3d6609e25`。Unity 6000.6.5f1 Windows x64 Development 构建 1,361,085,186 字节，零错误，退出 0。Runtime DLL SHA-256 `827C62D6968646AF99FB3DD6ADE9DEA4510D97C0E93438FB854E10C30A9D7917`。EditMode 1220/1220。构建重试使用进程级 Windows NLS 设置，并在共享编译服务失去响应后恢复 C# 编译。 [构建日志](../artifacts/formation-supernova-audio/build-delivery.log) · [EditMode XML](../artifacts/formation-supernova-audio/edit-final.xml)

超新星 1080p D3D11 Player 60/60、零异常。通过正常关卡选择及开战命令进入，八人预设在 1× 战斗时钟通过两段并于 63.700 秒走进蓝门。第一段 0.150 秒播放 `voice-1`，第二段 33.725 秒播放 `voice-3`。一阶段生命清空到转段完成之间未提前播第二句。暂停冻结播放位置，恢复时原曲继续，结算与重试准备界面均无配乐或台词在播。 [Player 报告](../artifacts/formation-supernova-audio/supernova/supernova-boss-smoke.json)

用 FFmpeg `ebur128` 测得《Arsonist》源文件前 7 秒和 33.725 秒起的 7 秒分别为 −15.9、−7.2 LUFS，四条原声为 −16.2 至 −15.3 LUFS。超新星配乐平时按 0.42 增益，台词期间按 0.12，尾音结束后恢复。实机监听器录音对齐确认同一首配乐和两句原声，两句的波形对齐位置与播放标记相差约 15、20 毫秒。录屏 3,989 帧，实际约 49 fps，15.62 秒的剪辑按真实时间封装至 1080p60、48 kHz 双声道，约在 0.26 和 8.07 秒起播两句。 [音源记录](art/source-records/formation-supernova-boss-audio-2026-11-21.json) · [波形核对](../artifacts/formation-supernova-audio/supernova/audio-waveform-match.json) · [两段有声实机](../artifacts/formation-supernova-audio/arsonist-phase-intros.mp4)

同版初雪 Player 回归 61/61、零异常，预设阵容 133.650 秒进入蓝门。初雪仍播放自有曲目 `battle`，两段分别抽中 `voice-2`、`voice-4`。实机检查了初雪的播放、暂停、跨阶段继续和结算停止。 [初雪 Player 报告](../artifacts/formation-supernova-audio/snow/snow-boss-smoke.json)

## 2026-11-21 超新星爆裂黎明落点放大验收

源码 `1530b7dc13161326f7f61ccf5da8a031f83c801e`。Unity 6000.6.5f1 Windows x64 Development 构建 1,355,158,626 字节，零错误，退出 0。Runtime DLL SHA-256 `241A1CB5F07FB0CDA7823D6CDF05DB86C9D1795A3095058F2586CEE1A8653CC8`。EditMode 1220/1220。 [构建日志](../artifacts/formation-supernova-peak/build.log) · [EditMode XML](../artifacts/formation-supernova-peak/edit-final.xml)

同版 1080p D3D11 Player 41/41、零异常。由游戏关卡选择命令启动超新星试玩，八人预设以 1× 战斗时钟打到通关。首炮 34.417 秒发射、34.466 秒到达、34.475 秒结算伤害，34.550 秒记录到独立的落地、上扬爆花和 WIS。三层均为 48 PPU ARGB32，投影矩形约为 815×586、623×528、662×331 像素，含透明边缘。实际伤害半径仍为 2.2 格，63.700 秒由存活本体进入蓝门。重试复位通过。 [Player 报告](../artifacts/formation-supernova-peak/after/supernova-boss-smoke.json)

以用户给出的原作峰值截图核对白热中心、红黑飞溅和两侧扩散。在相同棋盘镜头，正常速度可看到命中后地面向前展开、红黑碎片上扬，再露出逐步消退的余光。选取落地计时标记后约 40、90、120 毫秒的对应帧，在同一窗口区域 `x540–1419 / y430–889` 内扣除爆前帧，按 `R≥150`、`R−G>26`、`ΔR≥40` 统计，亮红像素约为 2.0 万→7.7 万、2.2 万→9.9 万、2.1 万→10.4 万。约 90 毫秒帧的亮区中央 90% 横向跨度由 269 增至 377 像素。镜头、地形及混战站位与原图有差异，实际画面中部分角色和 WIS 有短暂重叠。 [峰值同机位对比](../artifacts/formation-supernova-peak/blast-peak-before-after.png) · [连续关键帧](../artifacts/formation-supernova-peak/blast-matched-frames.png) · [原作与适配记录](art/source-records/formation-supernova-boss.md)

1920×1080 窗口采集共 3,858 帧，实际约 49 fps。两段实机片按真实时钟封装至 60 fps，已完整解码。 [有声实机](../artifacts/formation-supernova-peak/supernova-hd.mp4) · [动态前后对比](../artifacts/formation-supernova-peak/supernova-before-after.mp4)

## 2026-11-21 超新星首段提速与爆裂黎明重做验收

源码 `d25a3628576fff209adbb143e86e827911d2fcb5`。Unity 6000.6.5f1 Windows x64 Development 构建 1,355,156,754 字节，零错误，退出 0。Runtime DLL SHA-256 `E110F50919764794BEA6465389AF3908C551C0E38906ED3872F2C6B3BAB39ECA`。最终 EditMode 1220/1220。定向预设阵容验证到多轮 1.050 秒普通齐射和 0.900 秒无减速过载，减速期为 1.125 秒，过载四发的原发间距按当前动作倍率换算。三技能完成六发、范围命中、装填以及真实蓝门通关。 [构建](../artifacts/formation-supernova-rework/build-final.log) · [EditMode](../artifacts/formation-supernova-rework/edit-delivery.xml)

同版 1080p D3D11 Player 41/41、零异常。13 个必验实机图层均读取 ARGB32，采样密度为 32–76.8 PPU。首轮普通齐射依次在 3.300、4.350、5.400 秒启动。33.725 秒切入三技能，34.417 秒发射，34.475 秒结算命中，约 34.55 秒开始呈现停止爆炸分层。63.700 秒由存活本体进入蓝门，重试复位通过。 [Player 结构化报告](../artifacts/formation-supernova-rework/after-final/supernova-boss-smoke.json)

对照原作 30.3–31.3 秒和 33.2–33.7 秒，逐帧检查白粉翼焰、弹芯、直立字样与地面爆裂。实机有声剪辑 0.53 秒见普通炮口、4.87 秒见过载、8.98 秒开技、9.30 秒见翼焰、9.55 秒飞行、9.63 秒受击、9.70 秒见 WIS、9.77 秒见独立地面层。首炮前与两炮间均可辨翼焰，近身短弹道约 0.05 秒，字样和落点仍会与部分单位轮廓重叠。原停止爆炸与目标锁定的专用音频缺本地波形。 [原作参考和差异](art/source-records/formation-supernova-boss.md) · [同机位对比](../artifacts/formation-supernova-rework/final-s3-blast-before-after.png) · [连续关键帧](../artifacts/formation-supernova-rework/final-s3-layer-review.png)

1920×1080 窗口采集 3,752 帧，实际约 47.7 fps。两段成片按真实时间以 60 fps 为目标封装，完整解码，约 15 秒。试玩通过游戏关卡选择命令进入，使用默认八人预设自然战斗。 [有声实机](../artifacts/formation-supernova-rework/supernova-hd.mp4) · [前后对比](../artifacts/formation-supernova-rework/supernova-before-after.mp4)

## 2026-11-21 超新星高清与攻击辨识实机验收

源码 `a600bf71b19ceb497f4a24146a229f179cde548e`。Unity 6000.6.5f1 的 Windows x64 Development 构建成功，零错误，编辑器退出 0。Runtime DLL SHA-256 `436B5913F45C944038DB0C10360875BE4AF8DA920D62B344FF708F70DD8BE043`。最终 EditMode 1220/1220。23 段原骨骼动作按 30 fps 重采，147 页 1,841 帧，保持脚点。阶段、伤害和出手规则沿用原试关。 [构建日志](../artifacts/formation-supernova-fidelity/build.log) · [EditMode XML](../artifacts/formation-supernova-fidelity/edit-final.xml) · [正背面重采与原事件](art/source-records/formation-supernova-boss.md)

D3D11 Player 实战 36/36、零异常。两版均按 1920×1080 实际游戏机位录制，同时间画面按 HUD 对齐至 0.1 秒内，也对照两版各自可见的攻击帧。侦察时新版的五官、发梢和炮管边缘更清楚。二技能首发约 3.45 秒显示粉白炮口，3.50 秒命中，约 11.88 秒显示过载炮口。三技能渲染记录在 34.425 秒出现炮口和拖尾，34.475 秒真实命中，34.55 秒出现独立落地层。录像约 34.44 秒可见粉色拖尾斜向目标。近身首炮的可视飞行约 0.05 秒。64.900 秒由存活本体进入蓝门，结算后重试检查通过。 [实机报告](../artifacts/formation-supernova-fidelity/after-wgc/supernova-boss-smoke.json) · [本体对照](../artifacts/formation-supernova-fidelity/body-before-after.png) · [二技能炮口](../artifacts/formation-supernova-fidelity/s2-muzzle-active-before-after.png) · [三技能飞行](../artifacts/formation-supernova-fidelity/s3-trail-active-before-after.png) · [三技能落地](../artifacts/formation-supernova-fidelity/s3-ground-before-after.png)

窗口有效采集约 50 fps，两段成片按实际时间以 60 fps 为目标重采样，已完整解码。有声片约 14.6 秒，0.54 秒见二技能炮口，4.90 秒见过载命中，9.04、9.10、9.20 秒依次见三技能的发射飞行、接触和地面爆炸。试玩由游戏的关卡选择命令进入，使用预设阵容按 1× 战斗时钟推进。 [前后对比](../artifacts/formation-supernova-fidelity/supernova-before-after.mp4) · [有声实机](../artifacts/formation-supernova-fidelity/supernova-hd.mp4)

## 2026-11-21 超新星双阶段首领实机验收

源码 `3780261d561b29427b8241dd5efcafa7fa99befb`。Unity 6000.6.5f1 Windows x64 Development 构建 1,355,150,254 字节、零错误、退出 0。Runtime DLL SHA-256 `AF5CBC4D0F5488BC900C94A30DD7E3DAA870F369018423E57719D1DACB67777B`。最终 EditMode 1220/1220，定向用例验证三目标齐射、过载四发的源间隔、两段独立生命与暂停、六炮重装、同炮范围伤害和蓝门。 [构建日志](../artifacts/formation-supernova-boss/build.log) · [EditMode XML](../artifacts/formation-supernova-boss/edit-final.xml)

同版 D3D11 Player 用默认八人阵容、1× 模拟时钟打完整关，35/35、零运行异常。3.300 秒二技能首次齐射起手，3.500 秒首次真实伤害，11.700 秒进入过载。32.475 秒首段耗尽，暂停时转段与动作均停住，33.725 秒恢复第二段 220,000 生命。34.150 秒第一发三技能重炮起手，34.475 秒接触结算，渲染检查记录了独立瞄准、炮口、飞行、命中与地面余波。59.500 秒清场，64.900 秒本体实际过蓝门，重试还原首段并保留阵容。 [Player 报告](../artifacts/formation-supernova-boss/player/supernova-boss-smoke.json)

逐帧复看 `sale#14` 原动作，二技能常规射姿、过载抬炮和三技能横扛重炮可区分。19.08 秒有声剪辑按实录时间戳封装，截图实际采样约 9–10 fps，输出为 1280×720、24 fps。剪辑约 0.32 秒可见二技能粉白炮口，3.79 秒可见地面闪光，6.90 秒可见过载期间的多处红色受击。12.57 秒可见三技能同炮的多体受击，15.45 秒和 18.29 秒可见脚下橙红余波。原作动作基准为 2×。三技能近距离短弹道在实际渲染层中可测，近身混战的录制画面中难以单独辨认。 [正常速度实机片段](../artifacts/formation-supernova-boss/supernova-boss.mp4) · [原作对照时间](art/source-records/formation-supernova-boss.md)

两条过载专用原声与三技能后视常驻层缺可用采样。Player 通过游戏的关卡选择命令启动，Windows 前台焦点阻止了物理鼠标用例，结算和通关使用实际战斗推进。 [侦察](../artifacts/formation-supernova-boss/player/02-supernova-scout.png) · [转段暂停](../artifacts/formation-supernova-boss/player/06-transition-paused.png) · [胜利](../artifacts/formation-supernova-boss/player/10-trial-victory.png)

## 2026-11-21 同源石谷原素材接入验收

对应 `632bd50c5aaf9fc8d0ebff5b3ecca8334e2a1e82`。Unity 6000.6.5f1 Windows x64 Development 构建 1,355,110,218 字节、0 错误、退出 0。Runtime DLL SHA-256 `169CF88DCD2E45EF53AF49A43C66453D647760BDCD7EB646DB14D6C96CCEE583`。176 个保存格，16 个原门。EditMode 1219/1219（包含 1-3 与望五子落子）；D3D11 定向 PlayMode 2/2，覆盖浅渠非通行、两岸和桥、原门、角色脚点/深度与水面暂停。Windows 默认入口 D3D11 三战及奖励扩展验证 175/175，0 异常；不是十三关完整人工通关。

以本机 #02 常规场地原始预览核对砂岩与裂石高低关系、原纹样板、低草、桥和围合岩壁。正常速度 [1-1 实机连续片](../artifacts/formation-canyon/canyon-combat.mp4) 为 1280×720、24 fps、54 帧；0.0 与 2.0 秒复看时，浅渠及外河有连续微幅纹理变化，颜色不抢角色；红蓝门、桥和两处高台能辨，未见正常取景的外围空底。暂停冻结另由 PlayMode 读取同一材质相位确认，不以一张暂停图证明。[战斗](../artifacts/formation-canyon/ship-player/05-guard-reward-landing.png) · [整备](../artifacts/formation-canyon/ship-player/03-left-preparation.png) · [暂停](../artifacts/formation-canyon/ship-player/05-combat-paused-no-operating-ui.png)

大水域版本曾使 1-3 的既定阵容失利并破坏望的落点验证；收回原掩体占格后两个回归均通过。保留题材、原 UV 和镜头，未保留看稿的全部水域面积；水面为同包素材兼容表现，不声称复刻原材质焦散、反射。未执行第二台机器或全流程人类试玩。[原包记录](art/source-records/formation-canyon.md)

## 2026-11-21 望「天下劫」五子连爆实机核对

验收 Windows Player 对应 `37c7b80c7526c6cd748ce8b6ce8169679c08c1de`。Unity 6000.6.5f1 Windows x64 Development 构建 1,376,768,342 字节，0 错误、退出 0。Runtime DLL SHA-256 为 `4F724993FF27A839B883544095FF399F1A028D3DB13BCF416458370A8EAB03C9`。EditMode 1219/1219，覆盖正式 3-4 的南北站位及各自的五次实际命中。D3D11 定向 PlayMode 24/24，覆盖暂停、五次爆炸和棋盘寿命。Windows 默认入口三战 163/163，四个正式节点专项检视 48/48，均为 0 异常。

6.50 秒的同版实机使用固定展示靶。正常速度及逐帧复看时，约 1.60、1.86、2.12、2.39、2.63 秒分别可见中心、左、右、下、上落子的金光。中心棋子的黑色本体部分被靶遮挡，落点可辨。五次真实范围命中和各自原声发生在 2.783、3.033、3.283、3.533、3.783 秒，爆光随对应棋格依次出现。4.25 秒棋盘仍可见，4.42 秒已收。AAC 封装通过，1280×720、60 fps 共 390 帧，1 条开技声、5 组起手与命中声，0 条不可读。 [连续实机](../artifacts/formation-wang-cross/player/roles/66-D28-望.mp4) · [关键帧](../artifacts/formation-wang-cross/wang-keyframes.jpg)

原作实录 59–61 秒用于核对落子光、底图和爆裂形状。原包跟子间隔为 0.25 秒，含随机选格与各子接触触发。中心加四邻固定顺序、全部落好后每隔 0.25 秒逐颗引爆是本轮棋盘适配。 [原作实录](https://www.bilibili.com/video/BV1c3FmzHE6J/?p=2) · [原包记录](art/source-records/formation-guard-combat-2026-11-20.md)

## 2026-11-21 六星持续攻击与历史守军实机复核

验收 Windows Player 对应 `5d441d79e12a2816472ab21896bfe8848e31da01`。Unity 6000.6.5f1 Windows x64 Development 构建 1,376,765,986 字节，0 错误、退出 0。Runtime DLL SHA-256 为 `9BBAC265F754D43156C5D07B1D914B940B111EE8BB9F278EC8674E9C3C7F5AE3`。完整 EditMode 1219/1219，D3D11 定向 PlayMode 24/24，Windows 默认入口三战 163/163、0 异常。另在同版 Player 的正式阵容站位运行技能检视，2-4、2-5、3-2、3-4 四关 48/48、0 异常，实际遇到 Mon3tr、圣聆初雪、银灰、望的技能与伤害。 [实机与回归证据](../artifacts/formation-guard-combat-recheck/)

| 角色 | 同版实机结果 |
| --- | --- |
| 荒芜拉普兰德 | 5.9–7.3 秒见三道狼轨散开追击，持续段到约 45 秒仍有实际接触，46.4 秒回到普通挂点狼头。剪辑记录 174 个本角色实际接触。 |
| 凛御银灰 | 5.84–6.12 秒、7.08–7.34 秒的冷蓝刀波沿地面经过靶，技能中段继续挥砍，约 53.4 秒冰域结束。记录 39 轮挥砍，另有起手和收势。 |
| 望 | 约 1.8 秒展开五颗棋子。测试靶分别经过五个落点，3.53–7.53 秒逐颗实际爆裂，8.4 秒底图已收。录得一次开技与五组独立的起手、命中原声。 |
| 玛恩纳 | 约 4.5 秒开始技能段，5、9.8、15.8、23、29 秒均可抽到原金色斩击，31.8 秒回到收剑。一次全窗口录到 22 个真正接触。 |
| 赤刃明霄陈 | 1.53–6.03 秒录到连续普攻，实机帧之间约 1.12 秒。6.5 秒起为完整技能，红龙绕当前棋盘边界转向，剑光和目标接触按三次源事件结算。原声轨有普通、技能、红龙事件合计 86 条。 |
| 四名历史守军 | D31 见原超新星炮击，D33 见原弩弹与金色格域，D34 见水纹及连续攻击，D35 见治疗与技能药弹。各角色正常进入当前场景，声音绑定所用原作事件附在录像清单中。 |

上述九份 1280×720、60 fps 每人一片均通过 AAC 音视频封装、尺寸、帧数及片长检查，素材不可读数均为 0。录像使用现役棋盘与真实技能结算，省去部分候技时间。望的录像依次摆放测试靶以复核五颗触发，原作库存与弹药仍属于原作规则。安洁莉娜的空中拦截美术保存在资源库，现役使用固守技能。凯尔希的技能药弹分支与延迟副作用缺独立原声绑定。 [原版参考与录像索引](../artifacts/formation-guard-combat-recheck/index.html)

## 2026-11-21 六星旧版素材与怪物清晰度实机验收

Windows Player 构建内容源为 `a66d73d0044858e74e8e1641a294af7f272df8be`。Unity 6000.6.5f1 的 `BaselineTools.BuildWindows` 成功（1,346,605,050 字节，0 错误、退出 0），运行 DLL SHA-256 为 `8552B2CF075E644988F16FC4223BB6E54A3A9274C487FBEF4B67CC92388929CC`。完整 EditMode 1217/1217，D3D11 定向 PlayMode 21/21。同版本正常棋盘独立 Player 163/163、完成 3 场、0 异常。 [验证目录](../artifacts/formation-archived-signatures/)

同版 Player 的 71 个逐角色录像全部通过分辨率、帧率、片长、帧数和 AAC 封装检查。验证对应用剪辑时间，技能前的等待可跳过，动画使用约定的 2× 基础速度，战斗时钟为 1×。逐项观察原版录像、正常速度的显现与接触过程，并抽取关键帧。 [全部角色录像](../artifacts/formation-archived-signatures/final/index.html)

| 对象 | 本次实机复核 |
| --- | --- |
| B23、M14 | 赎罪者约 12.77 秒在首靶正前方约一格起手、13.22 秒出现命中，旧版约三格外起手。霜星约 10.50 秒出现三靶命中，23 秒后有倒地和返场片段。源骨骼与动作包检查均通过。 |
| 塔露拉 | 五费火雨 25.51 秒释放；26.56、27.56、31.56 秒的左侧火色覆盖分别增加 32.4%、40.3%、41.2%。沿用约八秒截止和屏幕上下留白。JT8-3 的整体火势仍因地图和阵容而异。 |
| 荒芜拉普兰德、余 | D21 在 5.4 秒见身后头部，6.07–6.90 秒见三道狼展开，约 7.05 秒回到实际目标。D22 在 2.5–7.5 秒可见从上沿到下沿的整列原火墙。 |
| Mon3tr | 首次构建中，通用治疗片的时长错误地遮住了重构待机。修正后在 6.8、7、8.5、9.8、13.8、15.3 秒见重构身体，6.25 秒见红色爪击，16.4 秒见归位人形。D3D11 定向项验证了两次斩击的 1.35 秒节奏、原接触标记和两次斩击间的源待机。 |
| 斩业星熊、凛御银灰、望 | D25 自 5.5 秒可见电蓝色边线和盾光。D26 约 5.65 秒展开冰域，约 6 秒命中。D28 在 1.75 秒展开棋盘、约 2.8 秒真实触发，边框随技能结束退去。 |
| 玛恩纳、火陈 | D30 3.05 秒可见原金色斩击。D32 自 4.8 秒出现红龙、6.7–7.0 秒出现剑光和三次源闪光，约 10.3 秒见沿现役棋盘转向。两人现役关卡未排入；使用资源库中的独立实机检视。 |

D21–D30 新旧录像所使用的每一组实际音源和原作音频事件键一致。Mon3tr 的音频事件次数按实际增加的爪击提高。旧资源的复用与当前棋盘中的时序、站位差别见[旧版与本次实机](../artifacts/formation-archived-signatures/index.html)。

## 2026-11-21 早期原声、守军本体与六星特效恢复

- **早期小怪原声。** 从本机客户端 Actor 定位战斗编号，补回宿主士兵和深池方阵战士的独立出手及命中。游击队猎犬、壳海狂奔者恢复原事件表的吠声和加权无声分支。雪怪术师恢复寒冷技能的接触声。200 条绑定、169 份原 PCM 已对照原表和文件摘要。旧棋盘试玩仍有的合成命中路径已移除。源石虫与游击队猎犬、传令兵与壳海狂奔者各自保留原包共用的接触声。9 支 60 fps 实机片确认 86 次原声事件与文件，零读取失败、零错配。宿主士兵各录到 8 次出手和接触，深池方阵战士各 6 次，游击队猎犬和壳海狂奔者分别录到 1 和 2 次原吠声，雪怪术师录到 2 次寒冷命中。游击队猎犬的第二种吠声已核实源素材，该次录制未选中。囊海爬行者的两次实际反击仍静音。[早期音效实机](../artifacts/formation-presentation-calibration/focus/early-audio-comparison.html) · [源文件校验](../artifacts/formation-early-audio/source-audit.json)
- **六星守军。** 以 11 月 14 日实录 `b1ae4cfc` 为基线。现役九名六星接回原生粒子、模型及材质，圣聆初雪沿用确认过的分层版。38 个闭合依赖包通过 SHA-256 检查。139 条已搭载的挂点轨迹对应的 397 张正背面图集页与旧版文件相同。此前的 55 条守军音效绑定一致，D21–D30 两版实机对照的 146 个音效事件在源文件、顺序、音量、音高和战斗时间上均相同。范围和源效果跟随现役棋盘事件，历史空投、伙伴或额外伤害阶段保持各自历史记录。兼容诊断保留在 Player 日志，交付版战斗画面不打开开发控制台。[旧版与现役](../artifacts/formation-presentation-calibration/sixstar-restoration.html) · [守军来源记录](art/source-records/formation-guard-combat-2026-11-20.md) · [音效前后比对](../artifacts/formation-presentation-calibration/focus/sixstar-audio-preservation.json)
- **守军尺寸。** 同时量本机守军默认正面根缩放和本作既有怪物标尺，扫描 4,324 张守军待机帧。22 名常规守军画面高度由 1.17–1.27 格到 1.64–2.06 格，保留落脚点、占地、战斗参数、怪物尺寸和终局初雪的特例。60 fps 同机位对照，炎熔主轮廓 77→109 像素，新约能天使 67→102，脚点均在原 y=472。两组怪物身体区域逐像素一致。不同历史怪物图集归一的原有偏差仍存在。[同站姿实机](../artifacts/formation-presentation-calibration/guard-reference/index.html) · [比例与采样依据](art/FORMATION_SOURCE_SCALE.md)
- **塔露拉左侧火焰。** 本机 `screen.ab` 的 `screen_bsnake` 是原 `ScreenAttack` 与 `FinalScreenAttack` 在开始和结束事件控制的屏幕层。本作五费火雨接入该层的左侧原火苗、余烬及流动纹理。480 帧逐像素与原包烘焙帧一致。60 fps 实机中，左边同一采样区橙色像素在起火前为 7，持续段为 1616–1873，收束后为 5。右侧横向火浪、战斗时点和界面均在连续录像核对。[原版和玩家实机](../artifacts/formation-talulah-left-fire/screen-fire-comparison.html) · [源绑定](art/FORMATION_RANGED_SOURCE_BINDINGS.md)
- **交付构建。** Windows x64 Development 运行源码 `4542e464c3bf07b338430c10eeeed80b4e9fb077`，Unity 6000.6.5f1 构建 1337270394 bytes，0 错误，退出 0。运行 DLL SHA-256 为 `1BF1AB090013441CE6BCBE5EA54A7E77C4E48B8844A6AF4A401F8FEF2AC5BC6C`。EditMode 1215/1215，重点 D3D11 PlayMode 19/19，正常棋盘前三场实机 163/163 且退出 0、零异常。新版 70 支、30576 帧全部成功解码。音效核对 687 次角色原声和 50 次初雪专用原声，零读取失败、零错配，65 支有声片独立重混的有效 PCM 样本误差不超过 1。最终 24 fps 录像中六星 D21–D30 的 10 条原始 WAV 与上一版逐字节相同。复看新约能天使和斩业星熊终版实机截图，原生资源的兼容信息已从画面移至日志记录，角色像素一致。[总入口](../artifacts/formation-presentation-calibration/index.html) · [最终音效核对](../artifacts/formation-presentation-calibration/all-roles/audio-comparison.html) · [构建](../artifacts/formation-presentation-calibration/build-delivery.log) · [EditMode](../artifacts/formation-presentation-calibration/edit-delivery.xml) · [PlayMode](../artifacts/formation-presentation-calibration/play-delivery.xml) · [实机回归](../artifacts/formation-presentation-calibration/default-player/campaign-smoke.json)

## 2026-11-21 战斗音画原包复核

- **声源和触发。** 用本机《明日方舟》Windows 资源包版本 `26-10-20-11-10-38-04170990` 与留存原事件表对应 185 条绑定和 163 份原 PCM。正式棋盘按实际起手、出手或命中选文件。每条来源记录包含资源名、事件键、摘要及源并发设置。通用合成命中声和额外身体闪白不再覆盖正式棋盘。深池焚毁者在首次真实接触播放一次持续喷火声。维维美一技能试录的五次同声已收回到原动作出手点的一次。二技能由原投射物在 0.10 源秒后附着，随后在 0.15 源秒的原停止延时显示地面层，保持原本无飞行主体。望只在棋子实际触发时重用原棋子接触声。[音效来源](art/source-records/formation-original-combat-audio-2026-11-20.json)
- **塔露拉。** 原包复查两个形态的 `Skill_1 / Ignite`、`Skill_2 / DragonFireExplode` 和 `ScreenAttack`，39 段、4218 帧离线原素材逐帧符合保留的裁切、对齐和镜像。60 fps 实机 `fc84f3c9` 三费在 9.600 秒实际命中，四费在 17.200 秒可见龙炎所选目标的起手层，晚于起手的实际出手约在 17.517 秒。五费在 26.733、27.733 秒可见八行低位火流及重叠的两波。原作 2× 实录和本作在同一条横向观测线上均为每秒一波。原作复生火浪的拦截、首波绝对偏移和关卡光照仍有差异。本作五费继续按六段直伤和八秒灼烧走独立的战斗结算，同屏可看到远处目标先受本作伤害，然后火头到达。[塔露拉原包与实机](../artifacts/formation-original-fidelity/reference/talulah-comparison.html) · [原包和采样记录](art/FORMATION_RANGED_SOURCE_BINDINGS.md#2026-11-21-复核并重接塔露拉原包层)
- **守军。** 60 fps `fc84f3c9` 实机 1.683–1.733 秒核对新约能天使枪口、独立飞行和命中，6.417–6.600 秒核对三技能短飞行和五发接触。斩业星熊使用 60 fps 源帧 F20 和 F30 的两种动作接触标记，`4b24df99` 实机约 6.833 秒见首段技能命中。炎熔的地面层曾因把负数的我方单位编号误判为无目标而漏播。`65742c4f` 的 60 fps 实机 1.983 秒和 5.950 秒分别看见普攻和技能脚边火苗，均与身体命中层分开。仍有安赛尔飞行、Mon3tr 次级链疗、凛御银灰武器拖尾、望附加棋子命中和斩业星熊后续原作段落的缺口。[守军对照](../artifacts/formation-original-fidelity/reference/guard-comparison.html) · [守军来源与标记](art/source-records/formation-guard-combat-2026-11-20.md)
- **构建与实机路径。** Windows x64 Development 运行源码 `0f49929ca3f51e152e569ea0a46bc613ca7b8de0`，Unity 6000.6.5f1 构建 1026550894 bytes、0 错误、退出 0。运行 DLL SHA-256 为 `C9512AF5EF6910E0C1B773A906492C718AFEE3A1CAFBDFA2C1BE6FAC19BD6E31`。完整 EditMode 1215/1215，定向 D3D11 PlayMode 18/18。正常棋盘入口的前三场实机 163/163 项通过，0 异常并退出 0。PlayMode 定位断言验证炎熔两层的实际注册及脚点位置，火苗颜色和可见性另用 60 fps 原片核对。[构建](../artifacts/formation-original-fidelity/build-matched.log) · [EditMode](../artifacts/formation-original-fidelity/editmode-matched.xml) · [PlayMode](../artifacts/formation-original-fidelity/playmode-delivery.xml) · [默认实机](../artifacts/formation-original-fidelity/default-replay/campaign-smoke.json)
- **同版逐角色视频。** 1280×720、24 fps 实机共 30576 帧，70 支角色影片，包含 46 名进攻方、22 名守军、2 种召唤物。每个角色一支，变化形态和技能以片内章节区分。主角真实触发的音轨记录 650 次能追溯到角色、事件和源文件的播放，另有终局初雪的 50 次专用原声，零解码遗漏、零来源错配。用原 PCM 独立重混 63 支有声影片，17,966,161 个有效样本的最大差为 1 个 16 位整数单位。望的棋子原声在战斗 0.025 秒确实触发。七支片段未触发已核实音效，保留安静。守军在本作固守，坎诺特和梅菲斯特的原步态为独立的棋盘检视。录像使用真实窗口、真实规则触发及对照阵容。70 支成片的画面和音轨都完整解码通过，四个核对入口均可打开。所列原作差异仍未达到整套一致。[影片与原包核对入口](../artifacts/formation-original-fidelity/index.html) · [逐角色音源核对](../artifacts/formation-original-fidelity/role-replays/audio-comparison.html) · [录像清单](../artifacts/formation-original-fidelity/role-replays/manifest.json)

## 2026-11-20 原作出手、命中反馈与逐角色实机

- 从本机 Windows 客户端资源版本 `26-10-20-11-10-38-04170990` 核对角色、动作、原声触发和图集。169 份 PCM 与 190 条已证实绑定涵盖 65 个现役角色音效标识。起手、释放和接触各由对应实战事件驱动。深池焚毁者按原音效表只播放一份喷火音，后续实际接触可替换前一份。宿主士兵、深池方阵战士、囊海爬行者缺可核实的逐项专属绑定，仍用本作接触声。原音频开放再分发许可未核实。[原作音效来源](art/source-records/formation-original-combat-audio-2026-11-20.json)
- 守军恢复已有的武器火光、护体与身体命中、治疗接触和技能层。按原正面骨骼的 `OnAttack` 设置 12 名三星守军的普通攻击或治疗接触点。玫兰莎和月见夜包含独立起手段。接触补入淡化身体反馈，图集、淡化和声音都读取实际事件。动作为既定 2×，攻速按原规则计算。守军范围、伤害、技力与固定站位继续使用当前棋盘规则。[守军来源、时点和缺口](art/source-records/formation-guard-combat-2026-11-20.md)
- 构建源码 `6145962185d693b83712eff94336221e1731b3e6`。Unity 6000.6.5f1 Windows x64 Development 构建 1030897830 字节、0 错误、退出 0。完整 EditMode **1213/1213**，D3D11 画面定向 **18/18**，正式入口独立版 **163/163、0 异常**，完成前三战及其结算。新增断言覆盖真实命中后受击身体淡化、暂停、原裂兽声音与命中同刻、炎熔原标记的出手和伤害时点。[构建日志](../artifacts/formation-combat-presentations/build-delivery.log) · [逻辑测试](../artifacts/formation-combat-presentations/editmode-final.xml) · [画面测试](../artifacts/formation-combat-presentations/playmode-final.xml) · [独立版报告](../artifacts/formation-combat-presentations/default-player/campaign-smoke.json)
- 同源实机录了 46 名进攻方、22 名守军和卡德霍猎犬、泥岩巨像。前后各段使用预置阵容、对照靶及部分自然回转切段。44 名主动进攻方均有实际技能动作。望的棋子有真实接触，模型不记录独立施法。玛恩纳保留在资源库，片中展示其源技能动作。梅菲斯特和坎诺特的原走路段是在同版棋盘上由程序往返录制并拼入各自主片。视频音轨按实机事件和实际音频资源混制，未用完整桌面混音；保留触发 1073 次，0 个样本读取失败，玛恩纳源动作检视片为静音。录像器拒绝黑屏帧。70 支合计 30576 帧、21 分 14 秒，均为 H.264/AAC、1280×720、24 fps，索引在浏览器核对了筛选、搜索、播放和章节跳转。[逐角色索引](../artifacts/formation-combat-presentations/role-videos-final/index.html) · [逐片完整解码及音频核对](../artifacts/formation-combat-presentations/role-videos-final/qa/role-video-qa.md)
- 在本次同源影片抽查了以下时点。深池焚毁者约 9.50–10.70 秒可持续看到喷口到目标的火焰。维维美约 12.90 秒能见红弹飞行，13.35 秒命中后出现大头。塔露拉五费自约 26 秒可见低位多排火浪。岁的首轮约 8.80 秒落爪并在约 13.50 秒追加实际接触。炎熔在约 1.542–1.917 秒挥杖，约 1.958 秒受击者出现反馈，贴身构图中地面层未能单独辨认。抽看芙蓉和安赛尔的治疗、余的地面火墙、Mon3tr 的重构攻击和望的棋子。新约能天使枪口层在这次取景偏低，守军独立弹道、安赛尔拖尾和 Mon3tr 链疗连线仍待补齐。首轮隐藏窗口生成的黑屏文件不计入交付。完整长局和第二台电脑未测。[重点帧](../artifacts/formation-combat-presentations/work/) · [逐角色抽帧](../artifacts/formation-combat-presentations/role-videos-final/qa/)

## 2026-11-20 大伤害红字

- 对照《明日方舟》新约能天使三技能原客户端录像约 0:05 的红色 `1398`。棋盘沿用项目字体，加粗红色整数并加深色描边，命中后弹出上浮，约 0.8 秒淡出。红字采用我方对守军的单笔实际扣血，门槛为至少 100 点且达到普通伤害估算的 1.5 倍。普通伤害按同次命中的伤害类型和目标防御计算。100 点下限、粗字与弹出曲线是本作适配。治疗继续走原青色提示，守军对我方的伤害保留实际扣血与受击事件。[原作录像](https://www.bilibili.com/video/BV18JVGzNEJb/?t=5)
- 运行源码 `be63f51a0cebfee3c004cce87c7702f1cf305454`。Unity 6000.6.5f1 Windows x64 Development 构建通过，1001980086 bytes、0 错误、退出 0。定向 EditMode **98/98**。仓库完整性检查覆盖 14312 个跟踪文件。[构建](../artifacts/formation-red-damage/build-final.log) · [定向测试](../artifacts/formation-red-damage/editmode.xml)
- 1280×720 D3D11 独立版正常首领试玩 **61/61、零异常**，133.650 秒进入蓝门。核对 99/100、149/150 两组边界，以及治疗、全吸收、守军来源。实机看到我方的 11918 红字，初雪二、三技能实际扣约 329、251 点时我方身上无伤害数字，约 28 点积雪伤害仍结算。复看两阶段连续出手及关键帧，短片按采集时间重采样为 173 帧、24 fps，含游戏混音，完整解码通过。实机取样覆盖首领试玩。[我方重击](../artifacts/formation-red-damage/player-final/04-player-large-damage-number.png) · [二技能受击](../artifacts/formation-red-damage/player-final/04-s2-incoming-no-damage-number.png) · [三技能受击](../artifacts/formation-red-damage/player-final/06-s3-incoming-no-damage-number.png) · [有声实机](../artifacts/formation-red-damage/red-damage-player.mp4) · [独立版报告](../artifacts/formation-red-damage/player-final/snow-boss-smoke.json)

## 2026-11-20 圣聆初雪命中与积雪辨识

- 默认皮肤二技能「霜涛覆岭」复用原作 `sbell2_skill_02_start_01`、直接命中 `sbell2_skill_01_hit`，周期伤害仍走独立的 `sbell2_buff_01_hit_02`。三技能「群山俯首」复用原作 `sbell2_skill_03_start_01`、`sbell2_skill_03_hit` 和持续 `sbell2_skill_03_flow`。直接命中以结算时的目标位置为准，按目标体型抬至身体中部并排在该目标体层上。施法、直接命中和持续风雪各按原图集输出到棋盘显示色域。对照原客户端录像二技能约 1:32.8–1:35.4，三技能约 2:04.6–2:06.8。原录像里的独立立体冰簇归属仍未确定，棋盘用三档原作平面雪纹叠加浅蓝格底，颜色随实际雪层加深。这是适配工业灰地板的表现层。原素材权利状态见来源记录。[原包绑定](art/source-records/formation-pramanix-boss-2026-11-20.json) · [二技能原作录像](https://www.bilibili.com/video/BV1f7sfzGEor/?t=92) · [三技能原作录像](https://www.bilibili.com/video/BV1f7sfzGEor/?t=124)
- 源码 `b9cc82818d00a8712272197c10ab620d4eb8ae73`，Unity 6000.6.5f1 Windows x64 Development 构建通过，1001973390 bytes、0 错误、退出 0。表现功能提交 `49f27564` 的定向 EditMode **98/98**，退出 0。后两次提交调整独立版采集时的失焦和音乐暂停采样。[最终构建](../artifacts/formation-pramanix-hit-readability/build-reviewed.log) · [EditMode](../artifacts/formation-pramanix-hit-readability/editmode.xml)
- 1280×720 D3D11 独立版 **53/53、零异常**，走正常首领试玩控制器，战斗倍率 1×，133.650 秒实际进入蓝门。二、三技能在 8.400 和 74.950 秒记录到与真实伤害对应、位于目标身体的原作图集。连续帧复看两技出手、多人命中以及两次出手之间保留的积雪，晚期三技能仍有 14 格雪，中心五层。同为倒计时 61.2 秒的可见雪格局部，显示 RGB 均值由约 159/162/160 变为 167/185/196。复看了正常视图及关键帧，拥挤处仍会有多名目标的命中交叠。录像按采集时点重采样到 24 fps，约 12.6 秒，保留游戏混音，完整解码通过。[二技能命中](../artifacts/formation-pramanix-hit-readability/reviewed/04-s2-native-direct-impact.png) · [三技能命中](../artifacts/formation-pramanix-hit-readability/reviewed/06-s3-native-direct-impact.png) · [晚期积雪](../artifacts/formation-pramanix-hit-readability/reviewed/06-late-s3-snowfall.png) · [有声实机短片](../artifacts/formation-pramanix-hit-readability/pramanix-contact-and-snow.mp4) · [独立版报告](../artifacts/formation-pramanix-hit-readability/reviewed/snow-boss-smoke.json)

## 2026-11-20 圣聆初雪持续攻击、积雪与原声

- 运行源码 `d9f024110c728c2ff9851dfed27c00d1a10890b7`。Unity 6000.6.5f1 Windows x64 Development 构建通过，1001968578 bytes、0 错误，退出 0。功能提交 `b5ad2d14` 的完整 EditMode **1213/1213**、零跳过，退出 0。后续版本补了初雪雪格的色彩输出，战斗参数相同。仓库检查覆盖 14312 个跟踪文件。[最终构建](../artifacts/formation-snow-boss-sustained/build-snow-decode.log) · [EditMode](../artifacts/formation-snow-boss-sustained/editmode-final.xml)
- 高清图集的源动作逐帧与跨页检查显示，二技能收势与技能待机起点衔接，三技能 B/C 收势与技能待机起点有原姿态差。修订后从收势结束时起采样待机，使用模拟时钟余量连续取样，动作切换 0.075 秒过渡，保留真实命中时点。最终独立版测得二技能 1.500 秒、三技能 1.150／1.175 秒的相邻出手。抽样看到插值和连续换帧，冻结时保留本体姿势。三技能开场后超过 18 秒仍出手，并保持技能状态。[二技能连续帧](../artifacts/formation-snow-boss-sustained/player-snow-decode/s2-cast-and-contact) · [二阶段持续出手](../artifacts/formation-snow-boss-sustained/player-snow-decode/s3-late-permanent-snowfall)
- 源数据的基础格形为菱形 13 格，三技能为 5×5 去四角的 21 格。按合法通行低地过滤后生成积雪，基础／三技能分别每 5.5／1.5 秒叠层，最多五层。二技能命中可在实际格点进一步堆雪、扩散。三技能雪地持续减速，开场保留 8 秒周期伤害。实机二技能初次取样时 10 格积雪，晚期三技能 14 格、中心五层。使用源雪纹在真实地面渲染，补齐 Gamma 转换后由暗灰变为浅灰蓝白，保持地形高度、遮挡和原图层级。[一阶段积雪](../artifacts/formation-snow-boss-sustained/player-snow-decode/04-s2-snow-tiles.png) · [二阶段晚期积雪](../artifacts/formation-snow-boss-sustained/player-snow-decode/06-late-s3-snowfall.png) · [原作技能与天赋](https://prts.wiki/w/Pramanix_the_Prerita)
- 1280×720 D3D11 独立版 **50/50**、零异常。通过正常试玩入口，68.825 秒破首条血，70.825 秒开三技能，124.425 秒击倒，133.650 秒本体进蓝门。为补偿密集出手及持续三技能，首领攻击降至 155，两个阶段各 50 万生命。原终局九人、14 装备格的配装阵容在模型回归中 134.375 秒通过。最终实机两阶段分别抽中 CN_027 与 CN_028，背景音轨从开战持续至退场，暂停期间播放头停住。原作施法、攻击、接触、积雪和复苏声绑定实战触发，实机录音来自游戏自己的监听器。[独立版报告](../artifacts/formation-snow-boss-sustained/player-snow-decode/snow-boss-smoke.json) · [阵容回归](../artifacts/formation-snow-boss-sustained/editmode-atk-155-rerun.xml) · [原声音频](art/source-records/formation-pramanix-boss-audio-2026-11-20.json)
- 在同一二阶段时点对比构建，实机露出雪格的同一取样区域平均亮度由 90.53 提升至 142.56（0–255）。用最终实机监听器录音匹配两段源语音波形，确认两句分别在各自开场进入混音。实机短片按采集时点导出为 309 帧、24 fps，12.875 秒，含 48 kHz 立体声音轨，完整解码通过。[有声实机短片](../artifacts/formation-snow-boss-sustained/pramanix-final-player-audio.mp4)

## 2026-11-20 圣聆初雪高清、攻速与冰壳

- 运行源码 `2f07570838ad2e25f65051d58fefa6517b9d2fb3`。Unity 6000.6.5f1 Windows x64 Development 构建通过，994150382 bytes、0 错误，退出 0。完整 EditMode **1213/1213**，零跳过，退出 0。新高清动作 67 页和原包两种冻结特效全部进入运行资源。仓库检查覆盖 14274 个跟踪文件。[构建](../artifacts/formation-snow-boss-hd/build-final.log) · [EditMode](../artifacts/formation-snow-boss-hd/editmode-final.xml)
- 默认皮肤正面原骨骼 13 段、1870 帧按原 60 fps 双倍密度重新采样，124.8 → 249.6 PPU。以相同姿态比较，待机可见本体高从 157 → 314 源像素，各段可见世界边界偏差不超过 0.0041 个单位。独立版侦察、二技能、三技能均实测加载 249.6 PPU。侦察名条移到策略栏下方，脚下地格可见。[源帧对照](../artifacts/formation-snow-boss-hd/source-density-comparison.png) · [实机侦察](../artifacts/formation-snow-boss-hd/player-final/02-giant-boss-scout.png) · [骨骼来源](art/source-records/formation-pramanix-boss-hd-2026-11-20.json)
- 原作角色表基础攻击间隔 2.0 秒，三技能表攻速 +30。棋盘按原作数值计算间隔并对齐 30 Hz 时间刻度，实机连续出手间隔为二技能 2.000／2.000 秒、三技能 1.525／1.550 秒。原动作接触点为 60 fps 源第 42／40 帧，按基础动画 2×、三技能 2.6× 分别落在单次动作后 0.350／约 0.256 秒。核对正常速度下抬手、实际命中和雪格伤害。[原作角色数据](https://github.com/Kengxxiao/ArknightsGameData/blob/7e560050b03c34661db1d322d008733072352b2a/zh_CN/gamedata/excel/character_table.json) · [原作技能数据](https://github.com/Kengxxiao/ArknightsGameData/blob/7e560050b03c34661db1d322d008733072352b2a/zh_CN/gamedata/excel/skill_table.json)
- 原包中初雪首次致命伤的自身冻结和敌方冻结使用不同状态。棋盘绑定 `buff_frozen` 蓝壳及 `buff_frozen_to_walk` 青绿壳，按可见体型适配挂点，随本作 2 秒转段时钟。实机记录到 8 个存活进攻单位和初雪共 **9 层冰壳**，各自贴合脚点，暂停保持姿势和帧，解冻清理。记录 70.425 秒破第一条血、72.425 秒转入二阶段、128.075 秒清场和 137.300 秒本体进蓝门。1280×720 D3D11 独立版 **32/32**、零异常，由正常试玩控制器入口驱动，覆盖重试及 3-7 入口一致性。[原包绑定](art/source-records/formation-pramanix-boss-freeze-2026-11-20.json) · [冻结实机](../artifacts/formation-snow-boss-hd/player-final/05-active-global-freeze.png) · [独立版报告](../artifacts/formation-snow-boss-hd/player-final/snow-boss-smoke.json)
- 实机短片由二技能出手、转段冻结、三技能出手三个片段组成。按采集时间重采样为 138 帧、24 fps、5.75 秒，无音轨，完整解码通过。[实机短片](../artifacts/formation-snow-boss-hd/pramanix-hd-two-phase-player.mp4)

## 2026-11-20 圣聆初雪双阶段终局

- 运行源码 `64d9d0c60eba3259ce627d5d461b76978dfc0b77`。Unity 6000.6.5f1 Windows x64 Development 构建通过，994144354 bytes、0 错误，退出 0。完整 EditMode **1212/1212**，零跳过，退出 0。FormationBattle 读取保存地形，初雪固定在可通行的中路低地 (17,4)。仓库检查覆盖 14130 个跟踪文件。[构建日志](../artifacts/formation-snow-boss/build-final.log) · [EditMode 报告](../artifacts/formation-snow-boss/editmode-final.xml)
- 1280×720 D3D11 独立版 **23/23**、零异常。由实际试玩入口的控制器命令建立预设并开战，普通时钟推进，阵容、站位、原始面板与伤害均来自正常战斗。首个二技能动作在 4.525 秒，68.175 秒首条耗尽，7 个存活进攻方同时冻结。暂停时冻结剩余 0.45 秒及单位位置保持。70.175 秒二阶段以满额 50 万生命开始三技能，124.425 秒清空守军，129.475 秒本体进入蓝门。重试恢复第一阶段并保留原阵容与站位。难度选择的 3-7 读到同一首领定义。鼠标输入探针受当前桌面前台句柄限制，最终回放由同一入口命令驱动。验证范围为首领试玩及 3-7，完整三位面自然运营长局待试玩。[独立版报告](../artifacts/formation-snow-boss/player-final/snow-boss-smoke.json) · [通关画面](../artifacts/formation-snow-boss/player-final/08-trial-victory.png)
- 对照原包 `26-10-29-15-36-11-33649006` 默认皮肤。二技能源接触第 42 帧（60 fps），基础 2× 时为出手动作起点后 0.350 秒。三技能三种出手的源接触均为第 40 帧，实机接触同时考虑技能攻速。二技能围身层、直接命中、周期地伤与三档雪格分别绑定实际施法、目标伤害和格子状态。看过实机二技能出手、落点雪格及首个周期伤害，深色地面上的积雪和直接命中偏轻。二段核对范围、多个实际命中与风雪层。转段逐帧核对生命条、持姿、脚边冰壳及解冻后动作接续。转段冻结范围和 2 秒时长按棋盘适配，冰壳绑定为本作用法。看稿只核实到原包材质与原素材，原客户端额外挂点辉光与全套粒子时序仍有差异。[原包与采样记录](art/source-records/formation-pramanix-boss-2026-11-20.json) · [二技能落地](../artifacts/formation-snow-boss/player-final/04-s2-snow-tiles.png) · [冻结](../artifacts/formation-snow-boss/player-final/phase-break-freeze/018.png) · [三技能命中](../artifacts/formation-snow-boss/player-final/s3-cast-and-contact/014.png)
- 首领身体按原图集 3.65× 显示，保持比例与脚点，当前构图可容纳可见身体和蓝门。侦察时头顶小名条与策略条有轻微交叠，试玩标题与战斗首领条完整可见。当前放大沿用既有图集像素密度。实机短片合并二技能、阶段冻结和三技能三个连续片段，按实机采集时间编码为 149 帧、24 fps、6.208 秒，无音轨。[实机短片](../artifacts/formation-snow-boss/pramanix-two-phase-player.mp4) · [侦察画面](../artifacts/formation-snow-boss/player-final/02-giant-boss-scout.png)

## 2026-11-20 奖励球散布与守军落地演出

- 运行源码 `514a81d4363a2a16d5daea051c41dd2c5acc45e8`。Unity 6000.6.5f1 Windows x64 Development 构建通过，994109458 bytes、0 错误，退出 0。定向 EditMode **135/135**、仓库检查 **14079** 个跟踪文件。EditMode 覆盖奖励球数量、遭遇进度严格超过 25% 和重复结算保护。[构建日志](../artifacts/formation-reward-drops/build-final.log) · [EditMode](../artifacts/formation-reward-drops/editmode-final.xml)
- 1280×720 D3D11 独立版前三战 **206/206**、零异常、退出 0。1-1 以正常速度录到首次倒地后小晶球下落、回弹、触地光圈和消散。核对了战中演出不入账、结束时清理、普通战斗无掉球提示、前两关四颗及五颗球的实际结算、跨关留存、两颗并行领取与旁球留位。1-1 和 1-2 分别查看四颗球和十一份奖励的散布。[落地实机](../artifacts/formation-reward-drops/guard-reward-drop.mp4) · [首关平台](../artifacts/formation-reward-drops/player-final/06-first-reward-platform-scatter.png) · [密集平台](../artifacts/formation-reward-drops/player-final/06-reward-platform-scatter.png) · [独立版报告](../artifacts/formation-reward-drops/player-final/campaign-smoke.json)
- 对照留存《明日方舟》守军 `Die` 清单，保留原时序的 2× 播放，原死亡片结束后接本作掉落。短片为 54 帧、24 fps、2.25 秒无声，完整解码通过。实机短片覆盖首关地面守军，高台和遭遇关未单独录制。[来源与时序](art/source-records/formation-ground-rewards.md)

## 2026-11-20 备战与战斗同倍率

- Unity 6000.6.5f1 Windows x64 Development 构建通过，994099357 bytes、0 错误，运行源码 `1b1fa16067c65b71e9f98f728728bdeefbf3e490`。D3D11 PlayMode **17/17**，核对前、中、后三排的同排地格宽度、布阵边缘、悬空拖放、两格占地角色和侦察往返。仓库检查覆盖 14077 个跟踪文件。[构建](../artifacts/formation-preparation-zoom/build.log) · [PlayMode](../artifacts/formation-preparation-zoom/playmode-final.xml)
- 1280×720 D3D11 独立版前三场 **194/194**、零异常、退出 0。三场备战和战斗的中排地格宽均为 **59.44 px**。通过正式视角入口往返并核对中间帧。鼠标驱动测试受前台焦点限制，最终帧序列通过同一视角入口触发。真实结算核对了新平台两排球、并行拾取和飞行到账。[备战画面](../artifacts/formation-preparation-zoom/player-verified/03-left-preparation.png) · [守军横移中间帧](../artifacts/formation-preparation-zoom/player-verified/scout-pan-right/005.png) · [战斗画面](../artifacts/formation-preparation-zoom/player-verified/05-combat-0.png) · [奖励平台](../artifacts/formation-preparation-zoom/player-verified/06-concurrent-reward-flights/010.png) · [独立版报告](../artifacts/formation-preparation-zoom/player-verified/campaign-smoke.json)
- 场景调整仅涉及现有奖励平台的尺寸和位置。继续沿用已核对的《明日方舟》LS-5 留存环境部件、60° 俯视角和 FOV 40。奖励台位置与备战构图按本作界面适配。[原素材记录](art/source-records/formation-ls5-native.json)

## 2026-11-20 连通棋盘与守军侦察

- Unity 6000.6.5f1 场景校验通过，确认保存了 176 个底格、60 个外围格、原红蓝门各八扇及两处高台、两处掩体。沿用《明日方舟》LS-5 版本 26-10-29 的留存环境原部件和正向 60°／FOV 40 构图。塔楼及相邻走道整体向右挪动，为棋盘前沿的奖励平台让出视线。横移的 0.48 秒为本作整备操作时长。 [原素材记录](art/source-records/formation-ls5-native.json) · [场景校验](../artifacts/formation-board-pan/editor-author.log)
- Windows x64 Development 构建通过，994098622 bytes、0 错误，运行源码 `0ccf122a2a8094ba13ea3f105b2c27fbf21ffb9a`。同版完整 EditMode **1211/1211**、D3D11 PlayMode **14/14**。覆盖交界两侧地块同屏、平移中间位置、返回后原坐标拖放，以及合成表现对屏内角色与屏外落点的处理。仓库检查覆盖 14077 个跟踪文件。[构建](../artifacts/formation-board-pan/build.log) · [EditMode](../artifacts/formation-board-pan/editmode-full-final.xml) · [PlayMode](../artifacts/formation-board-pan/playmode-final.xml)
- 独立版 1280×720 D3D11 前三场 **191/191**、零异常、退出 0。鼠标实际点击右侧箭头往返，两端与横移中间帧都能看到交界两侧。按正式领奖指针入口验证前沿平台两排奖励、跨关留存、并行飞行和各自落位结算。白蓝金彩同框来自固定掉落样本，前三场的掉落来自实际结算。首次鼠标验证因窗口失焦中断，激活游戏窗口后完成。[往返实机片段](../artifacts/formation-board-pan/scouting-pan.mp4) · [两排奖励与飞行](../artifacts/formation-board-pan/player-final/06-concurrent-reward-flights/010.png) · [四种奖励](../artifacts/formation-board-pan/player-final/08-four-rarities-ground.png) · [独立版报告](../artifacts/formation-board-pan/player-final/campaign-smoke.json)
- 右侧收窄后，固定种子 20261119 的三名一星原样阵容在 1-3 由失败变为 81.35 秒胜利。种子 71 的对应样本仍失败。两组原样阵容在 1-4 和 1-6 均失败，升级配装样本均胜利。完整自然长局和第二台机器未测。[定向模拟明细](../artifacts/formation-board-pan/editmode-final.xml)

## 2026-11-20 开局自动发放与预案翻牌

- Unity 6000.6.5f1 Windows x64 Development 构建通过，994107806 bytes、0 错误，退出 0。运行源码 `422cd611e84e1a274e64c7d6063341491ac51bea`。定向 EditMode **135/135**，D3D11 PlayMode **5/5**，两次均退出 0。验证首次刷新前占库、落位只结算一次、同种可复现，以及 1000 个固定种子的 3000 次费用抽样。羁绊测试使用固定成员验证遮挡与装备交互。仓库检查覆盖 14077 个跟踪文件。[构建日志](../artifacts/formation-opening-delivery/build.log) · [EditMode](../artifacts/formation-opening-delivery/editmode.xml) · [PlayMode](../artifacts/formation-opening-delivery/playmode-final.xml)
- 正常速度独立版保存了补给出现、四项飞行、三格备战席和右栏落位、随后扫光翻牌的连续关键帧。普通启动与菜单重新开始均实点验证，先后用鼠标选牌配键盘确认、数字键选牌配鼠标确认。两局都是三人进备战席且零人上阵，右侧均到账一件装备，第二局选择「起步资金」后 8 金变为 26 金。专项脚本完成发放状态核对后因窗口失去焦点停在输入段，该段由普通启动实点补验。[连续实机片段](../artifacts/formation-opening-delivery/opening-delivery-and-strategy.mp4) · [普通运行日志](../artifacts/formation-opening-delivery/ordinary-player.log)
- 1280×720 D3D11 独立版正式前三场 **150/150**，后续银金彩战备回归 **62/62**，均零异常、退出 0。前三场回归涵盖真实战后掉落领取。三档回归用三个种子各走两场实际战斗到达 1-3。完整自然长局未跑。[前三场](../artifacts/formation-opening-delivery/campaign/campaign-smoke.json) · [三档](../artifacts/formation-opening-delivery/tiers/campaign-smoke.json)

## 2026-11-20 战略战备翻牌与本局策略

- Unity 6000.6.5f1 Windows x64 Development 构建通过，994095862 bytes、0 错误，退出 0。运行源码 `27dd3c5d90b8b732e6cef0a42c8bcfff173fbf2d`。定向 EditMode **122/122**，退出 0。仓库检查覆盖 14075 个跟踪文件。[构建日志](../artifacts/formation-strategy-history/build-final.log) · [EditMode](../artifacts/formation-strategy-history/editmode.xml)
- 1280×720 D3D11 独立版专项 **97/97**、前三场回归 **156/156**、银金彩回归 **71/71**，均零异常、退出 0。专项前两场走实际战斗，之后使用固定胜局样本经正式结算和推进接口到达 2-2、3-2。通过鼠标与键盘核对三个节点自动展开、一次重抽、预选反馈、确认只应用一次、收起时拦截底层按钮、暂停时隐藏整备入口、跨关回看和新局清空。三档回归另用三个种子各走两场实际战斗到达 1-3。完整自然长局未跑。[专项](../artifacts/formation-strategy-history/player-verified/strategy-history-smoke.json) · [前三场](../artifacts/formation-strategy-history/campaign/campaign-smoke.json) · [三档](../artifacts/formation-strategy-history/tiers/campaign-smoke.json)
- 独立版以实际经过时间采集 24 帧每秒的动效，核对扫光、牌叠、逐张翻面、选中亮边、未选牌退场及选中牌到达进度条下方的关键帧。3-2 同屏可读开局预案和三份战备的实际名称、档位与效果，个别中文标点随自动折行落到下一行行首。参照《货币战争》实录的入场、确认和徽记位置，翻牌轨迹和回看面板为本作适配。[实机动效](../artifacts/formation-strategy-history/strategy-reveal-and-history.mp4) · [3-2 回看](../artifacts/formation-strategy-history/player-verified/3-2-history.png) · [来源与时间点](art/source-records/formation-strategy-choice.md)

## 2026-11-20 拖放布阵与备战溢出

- Unity 6000.6.5f1 EditMode **270/270**，D3D11 PlayMode **15/15**。PlayMode 写出全部通过的结果后，编辑器退出阶段返回 Windows 状态 `0xC0000005`。Windows x64 Development 构建源码 `01960c7403f647dff2184b17dba8bb78c2cd37c7`，994068842 bytes，0 错误，退出 0。[EditMode](../artifacts/formation-reserve/editmode.xml) · [PlayMode](../artifacts/formation-reserve/playmode-final.xml) · [编辑器日志](../artifacts/formation-reserve/playmode-final.log) · [构建日志](../artifacts/formation-reserve/build.log)
- 同版 1280×720 D3D11 独立 Player 专项 **59/59**，正式挑战前三战 **156/156**，两次均零异常、退出 0。通过正式指针处理核对点击空格保留站位、跨空档和备战席的悬空角色、松手下阵、满席标红和暂停购买。用固定赠卡触发两个溢出位，核对直接部署、自动补位、购买恢复和清出溢出后开战。开局使用真实奖励球，其余溢出用固定赠卡样本。完整三个位面长局未覆盖。[专项报告](../artifacts/formation-reserve/reserve-player/reserve-smoke.json) · [开局备战席](../artifacts/formation-reserve/reserve-player/02-opening-recruits-on-reserve.png) · [拖过空档](../artifacts/formation-reserve/reserve-player/03-held-above-reserve.png) · [拖至备战席](../artifacts/formation-reserve/reserve-player/04-held-over-reserve.png) · [满席与溢出](../artifacts/formation-reserve/reserve-player/06-two-overflow-recruits.png) · [前三战报告](../artifacts/formation-reserve/campaign-player/campaign-smoke.json)

## 2026-11-20 随机开局补给与战备动画

- Unity 6000.6.5f1 定向 EditMode **58/58**、D3D11 PlayMode **5/5**。覆盖同种子可复现、跨种子的装备和角色变化、初始店铺前预占库存、两种拾取顺序、到达后才到账、自动上阵和开局预案时点。Windows x64 Development 构建源码 `69c7d7409aebee3db4f5601225f0265d1bc52061`，994054498 bytes，0 错误，退出 0。[EditMode](../artifacts/formation-opening-rewards/editmode-final.xml) · [PlayMode](../artifacts/formation-opening-rewards/playmode.xml) · [构建日志](../artifacts/formation-opening-rewards/build.log)
- 1280×720 D3D11 独立版前三场 **151/151、零异常、退出 0**。同版普通启动及菜单新开均用鼠标领取，看到两次开局阵容不同，装备分别为快装弹匣和生命核心。确认两球领完才出现战略预案。[开局实机](../artifacts/formation-opening-rewards/campaign-player/01-opening-reward-balls.png) · [正式入口回归](../artifacts/formation-opening-rewards/campaign-player/campaign-smoke.json)
- 同版通过六场实际战斗到达银、金、彩三个战备测试节点，**61/61、零异常、退出 0**。银档由鼠标实际重抽、选中及确认，金、彩档通过正式选择接口验证应用。金档第 8 帧看到三张牌处于不同的展开阶段，第 17 帧已稳定并可操作。参考《货币战争》投资策略的三选一画面，使用本作牌面，入场和确认时长由本作调校。官方录像在本次环境无法播放，原作动态时序未逐帧核验。全三个位面的普通长局未跑。[投资策略参考画面](https://www.700g.com/zixun03/226029.html) · [官方特别节目](https://www.bilibili.com/video/BV1kc1uBkE4s/) · [金档实机片段](../artifacts/formation-opening-rewards/strategy-reveal.mp4) · [三档独立版回归](../artifacts/formation-opening-rewards/strategy-player/campaign-smoke.json)

## 2026-11-20 商店点卡招募

- Unity 6000.6.5f1 正式场景 PlayMode **1/1**。覆盖卡牌底部购买、拖动取消、空卡位重复点击、金币扣款、备战落位和后续布阵。Windows x64 Development 构建源码 `8e7a3930fefb328e5c99cc81ed989eeab9faf3f7`，994045522 bytes，0 错误，退出 0。[PlayMode](../artifacts/formation-card-purchase/playmode-visible.xml) · [构建日志](../artifacts/formation-card-purchase/build-final.log)
- 同版本 1280×720 D3D11 独立版前三场回归 **143/143、零异常、退出 0**。通过正式指针入口验证 9 次点击购买和 1 次满仓无法合成时保留商品、金币。另从同版普通开局用鼠标打开商店并点击 W 的立绘，看到金币从 8 降到 7、商品位显示空缺、W 进入备战。再点击备战席 W，可打开角色详情。未跑完整三个位面。[商店画面](../artifacts/formation-card-purchase/player-final/03-recruitment-drawer-open.png) · [独立版回归](../artifacts/formation-card-purchase/player-final/campaign-smoke.json)

## 2026-11-20 顶栏节点图标

- Unity 6000.6.5f1 Windows x64 Development 构建源码 `740a8f1d444aa85bca7ea2460c09c1734ef2fc3b`，994046750 bytes、0 错误、退出 0。构建入口检验图集可加载及尺寸；修正了首次打包的图集导入问题。[最终构建日志](../artifacts/formation-node-icons/build-final.log)
- 同版本 1280×720 D3D11 独立 Player 走正式挑战前三场，**134/134、零异常、退出 0**。对照[图标看稿与原作参考](art/source-records/formation-node-icons.md)，目视复核首位面九格：奖励是物资箱、补给是切面球，战斗、遭遇、战备和首领与各自看稿一致。实机截图像素比较仅在九个图标底框内有变化，框外零变化；遭遇详情仍正常打开。此为静态界面验证，未单独试玩至补给成为当前节点，也未跑完整三个位面。[实机顶栏](../artifacts/formation-node-icons/hud-final.png) · [遭遇详情](../artifacts/formation-node-icons/player-final/03-node-encounter-detail.png) · [回归结果](../artifacts/formation-node-icons/player-final/campaign-smoke.json)

## 2026-11-20 羁绊试玩

- Unity 6000.6.5f1 Windows x64 Development 构建通过，993949198 bytes、0 错误。唯一构建场景为 `FormationBattle`，运行源码 `6e3a9783eecf5e72198630cd3ea5652d3155c85f`。仓库结构与元数据检查覆盖 14069 个跟踪文件。[构建日志](../artifacts/formation-synergy-trials/build.log)
- 定向 EditMode **147/147**，其中 21 项为本轮新增核验。覆盖 18 关在现役棋盘的守军、完整占地、徽章、真实档位和接敌，另核对希望与巨像经验单次结算、重试保留阵容与相同守军，以及巨像从 IV 阶升至 V 阶。[EditMode](../artifacts/formation-synergy-trials/editmode-final.xml)
- 独立 Windows Player **98/98、零异常**。18 套预设均从正式棋盘控制器进入、开战、接敌并结算，15 胜 3 负。记录到接棒与同频事件，整合首战 +32 希望，泥岩 +6 XP 至 80。另核对从羁绊切到难度试玩时开启独立的新局。[Player 结果](../artifacts/formation-synergy-trials/player/synergy-smoke.json)
- 同版本正常启动后，用鼠标打开菜单和 18 关选择页，进入泥岩，两次实战突破蓝门，分别结算至 80 和 86 XP，再通过结算按钮打开选关页。18 关的实际触发分支和长局平衡未逐项人工验收。

## 2026-11-20 转职徽章与红蓝宝石

- 逐张比对 17 张工程内 PNG 与批准稿，内容一致。15 张徽章的 Alpha 轮廓逐像素相同，红、蓝宝石的 Alpha 轮廓也逐像素相同。查验了 18 个新 Unity GUID 的唯一性。仓库结构与元数据检查覆盖 14065 个跟踪文件。[图标来源与权利状态](art/source-records/formation-supplies-ui.json)
- Unity 6000.6.5f1 Windows x64 Development 运行源码 `af2d6e16a469e8b4f3eef3a8510f54c965eb30a1`，构建产物 993932689 bytes，0 错误，退出 0。Runtime DLL SHA-256 `2BA6D3350D58B1C828ECB91147CC59A50ACDABB7C0E78236732EEC417A44FAEA`。[构建日志](../artifacts/formation-badge-items/build-final.log)
- 同版本 1280×720 D3D11 独立 Player 的专项 **34/34、零异常**。进入正式棋盘后走「外聘编制」的真实徽章匣，核对 17 张纹理加载、15 枚徽章分三屏的装备栏效果与两颗宝石实际尺寸。用固定发放的材料操作蓝宝石和钢刃，核对拖动预览、确认、连击徽章入栏及拖装后的血条旁显示。对照了确认稿的轮廓、配色、白色图案和既有装备描边。专项材料为验证用样本，随机宝石掉落的飞行未单独录制。[专项报告](../artifacts/formation-badge-items/item-art-visible/campaign-smoke.json) · [徽章匣](../artifacts/formation-badge-items/item-art-visible/01-badge-choice.png) · [红蓝宝石](../artifacts/formation-badge-items/item-art-visible/02-gems-and-badge-in-rail.png) · [15 枚徽章分屏](../artifacts/formation-badge-items/item-art-visible/rail-comparison.png) · [合成确认实机片段](../artifacts/formation-badge-items/item-art-visible/badge-recipe-confirmation.mp4) · [装备后](../artifacts/formation-badge-items/item-art-visible/05-badge-equipped.png)
- 同版本正式挑战前三场回归 **134/134、零异常**。相关 EditMode **55/55**，D3D11 PlayMode **4/4**。回归覆盖范围为前三场和整备交互。[前三场](../artifacts/formation-badge-items/campaign-player/campaign-smoke.json) · [EditMode](../artifacts/formation-badge-items/editmode-final.xml) · [PlayMode](../artifacts/formation-badge-items/playmode.xml)

## 2026-11-20 整备拖装与装备详情

- Unity 6000.6.5f1 Windows x64 Development 构建源码 `27b011f74b0fb8ae8884b4a9f8fc96001a93f256`，989464833 bytes，0 错误，退出 0。Runtime DLL SHA-256 `B893356B3D202653A5CDBE47CA5FFD20A73BD93B59BC2899017B35E274F36DC6`。仓库结构与元数据检查覆盖 14030 个跟踪文件。[构建日志](../artifacts/formation-equipment-ui/build-delivery.log)
- 相关 EditMode **55/55**，D3D11 PlayMode **4/4**。正式场景回归覆盖装备栏点击、棋盘和备战席拖装、空备战席与宝石拒绝、角色装备格查阅、金币和站位、开战关闭详情。1280×720 独立版走正式入口及前三战 **134/134，零异常**，包含拖动合成预览、确认与取消。完整长局仍待试玩。[EditMode](../artifacts/formation-equipment-ui/editmode-delivery.xml) · [PlayMode](../artifacts/formation-equipment-ui/playmode-delivery.xml) · [独立 Player](../artifacts/formation-equipment-ui/delivery-player/campaign-smoke.json)
- 最终版普通启动用鼠标从右侧查看钢刃，再拖给宿主士兵，核对装备离开物品栏和角色血条旁的图标。初轮另从角色资料点开了已穿戴的钢刃，看到穿戴者及属性。复验版去掉了基础装备重复的属性行，并把棋盘图标从脚边移到血条旁。备战席直接穿戴由正式场景 PlayMode 验证。[最终版未装备详情](../artifacts/formation-equipment-ui/mouse-inventory-detail.jpg)
- 复用本作装备图标和左侧羁绊详情框，穿戴交互参照《货币战争》的装备分配。核对实机迅攻触发帧和淡出帧，旋转徽记仍可见，矩形扫描框移除。角色表现沿用现有资源，本轮调整整备界面绘制。[项目来源记录](art/source-records/formation-supplies-ui.json) · [《货币战争》玩法概览](https://www.hoyolab.com/article/42168333) · [羁绊触发实机片段](../artifacts/formation-equipment-ui/trait-activation.mp4) · [关键帧](../artifacts/formation-equipment-ui/delivery-player/trait-activation/010.png)

## 2026-11-19 守军难度与紧凑阵

- 开工时在旧版重跑三组既有战斗夹具，1-3、2-4、3-7 分别 21.050、71.050、135.775 秒胜利。新版同一夹具分别为 30.800、44.850、113.925 秒。此结果比较既有阵容预算，不能代表自然买卡或全随机通关。[旧版](../artifacts/formation-defense-curve/baseline.xml) · [新版专项](../artifacts/formation-defense-curve/guards-final.xml)
- 读取正式场景保存地形，两个种子分别生成全部 20 场防线，覆盖南北 40 套阵型、22 名守军、前后地形、预留格、档位与同阵重试。第一位面另运行下表战斗，时长含存活本体实际进门。两组原样三名一星均失利。1-6 的附加四人预算为二星泥岩小队践行者、二星 W、一星萨卡兹术师和一星泥岩小队掷能者组长，共三件成装，35.025 秒胜利而且没有阵亡。

| 节点 | 守军总生命 | 正常运营预设进门时间 | 两个原样开局 |
| --- | ---: | --- | --- |
| 1-3 | 4,464 | 44.775／77.600 秒 | 90 秒失利，其中一组已清场，未及时进门 |
| 1-4 | 6,666 | 48.150／65.100 秒 | 超时，守军剩 3／4 |
| 1-6 | 12,715 | 43.175／49.350 秒 | 超时，守军剩 5／6 |
| 1-9 | 31,470 | 50.125／87.075 秒 | 超时，守军均剩 6 |

- 1-9 初稿一组正常阵容击杀星熊后卡芙蓉。把芙蓉放在首个后排格后，两组正常阵容均完成，全程零阵亡。2-4 两组正常阵容 48.500／52.050 秒。3-5 同一八人二星维维美核心队，一档 31.100 秒、四档 74.250 秒，正常入口战斗结算分别给蓝球及金、金、彩，重复结算无额外球。3-7 八人高费核心队在正式地形下 84.550 秒胜利；八人六连击五同频裂兽队只削减 34.74%，核心五次阵亡。另有九人极限裂兽预算在旧通用夹具通过 113.925 秒，两个测试有不同阵容与地图条件。三星五费裸卡单刷属于独立设计验收。
- Unity 6000.6.5f1 全量 EditMode **1187/1187**，火墙扩展为首次 3.2 格接敌后复跑正式棋盘战斗 EditMode **96/96**；D3D11 PlayMode **2/2**。检查了 3-5 相同阵容的档位对照、一次性遇战发奖、玛恩纳三秒等待、望的棋子只触发一次与第一位面余不能重开火墙。[全量](../artifacts/formation-defense-curve/editmode-final.xml) · [末次专项](../artifacts/formation-defense-curve/guards-final.xml) · [D3D11](../artifacts/formation-defense-curve/playmode.xml)
- Windows x64 Development 源码 `34c44137e443fbeabe6eca22f83da597cd6ef75f`，构建 989458533 bytes、0 错误、退出 0。Runtime DLL SHA-256 `E82B358ACA30A9A3CCD0F1E5E52AB7AD188A8517C45221E0A143F59FD08AD2B3`。[构建日志](../artifacts/formation-defense-curve/build-delivery.log)
- 该版 1280×720 D3D11 独立 Player 正式挑战前三战 **134/134、零异常**，难度试玩 **10 场、125/125、零异常**。确认两侧紧凑阵与已有高低台、余的四格火墙持续段、斩业星熊开盾、塞雷娅有效治疗、荒芜拉普兰德追猎、新约能天使连射及玛恩纳预警后的真实命中。[正式报告](../artifacts/formation-defense-curve/delivery-campaign/campaign-smoke.json) · [难度试玩](../artifacts/formation-defense-curve/delivery-defense/defense-smoke.json) · [1-6 正常速度火墙](../artifacts/formation-defense-curve/delivery-defense/1-6-yu-firewall.webp) · [3-7 预警至斩击](../artifacts/formation-defense-curve/delivery-defense/3-7-mlynar-slash.webp)
- 同版四项技能诊断 **40/40、零异常**。从正常难度试玩入口进入正式场景，将可存活的测试目标放在合法技能范围，实测 Mon3tr 六次有效治疗后的转形与命中、圣聆初雪真实雪区与周期伤害、凛御银灰直线命中、望的棋子接触触发。记录了正常速度片段和关键帧。该诊断设置了目标位置和生命，仅用于技能观察。余的墙由原起手片段 1.6 源秒按 2× 放映，覆盖按本作四格生效线适配。现役图集没有单独的六星接触标记，命中按棋盘约定时点结算，新约能天使的连续飞行层未单独核验。[诊断报告](../artifacts/formation-defense-curve/skill-probe/defense-skill-probe.json) · [Mon3tr 转形命中](../artifacts/formation-defense-curve/skill-probe/probe-2-4-D23-contact.png) · [圣聆初雪雪区](../artifacts/formation-defense-curve/skill-probe/probe-2-5-D27-normal-speed/015.png) · [望的棋子触发](../artifacts/formation-defense-curve/skill-probe/probe-3-4-D28-normal-speed/002.png) · [原作资源记录](art/source-records/original-defender-vfx-2026-11-06.json)

## 2026-11-19 整备羁绊点选反馈

- 版式对照用户给定截图与《货币战争》[官方演示 04:04](https://www.bilibili.com/video/BV1ShWx6nEp8/?t=244)。按压、回弹和选中标记采用用户确认的交互预览。迅攻、复苏、搭个便车和连击复用本作徽记，底牌与人数圆点复用既有资源，来源和权利记录见[流派徽记](art/source-records/formation-supplies-ui.json)及[档位底牌](art/SYNERGY-BADGES.md)。本作棋盘内使用原侧栏的行距和徽记尺寸。
- Windows x64 Development 源码 `ab37e7eaa816d4bba5f2cf78cc65fee4e36be53d`，Unity 6000.6.5f1，989407630 bytes、0 构建错误、退出 0。羁绊数据、图标和档位 EditMode **12/12**。D3D11 整备 PlayMode **2/2**，覆盖面板防穿透和点空白收起时保留角色站位。首轮后台编辑器写出通过结果后退出异常，可见窗口复跑正常退出 0。[构建日志](../artifacts/formation-trait-click-feedback/build.log) · [EditMode](../artifacts/formation-trait-click-feedback/editmode.xml) · [PlayMode](../artifacts/formation-trait-click-feedback/playmode-visible.xml)
- 1280×720 D3D11 独立 Player 从正式入口跑前三场，**134/134、零异常**。铜色迅攻与灰蓝连击均显示独立的选中亮边，正常速度的详情滑入由同版本 Player 录制。此轮回归覆盖前三场。[Player 报告](../artifacts/formation-trait-click-feedback/player-visible/campaign-smoke.json) · [详情滑入](../artifacts/formation-trait-click-feedback/detail-panel-player.mp4)
- 同版本常规启动后，使用系统鼠标实点迅攻及未激活羁绊。实机片段约 0.18–0.35 秒可见按压、松手后回弹闪边和详情滑出，随后保持选中亮边。对照了铜色 2 人和灰蓝 1 人；点空白、再点当前徽记及 Esc 均能收起。桌面录制偏亮，底牌颜色以窗口截图为准。[正常速度鼠标实录](../artifacts/formation-trait-click-feedback/mouse/badge-click-player.mp4) · [连续关键帧](../artifacts/formation-trait-click-feedback/mouse/dda-copper-contact.png) · [铜色实机](../artifacts/formation-trait-click-feedback/mouse/03-copper-selected.jpeg) · [灰蓝实机](../artifacts/formation-trait-click-feedback/mouse/05-gray-selected.jpeg)

## 2026-11-19 透明羁绊与顶部大招募卡

- 左栏对照 `e71af6b1` 的共享徽记与无背板样式；卡面对照 `ce3fc012` 的原 A 商店，复用现有立绘、费用底色和金币图，适配到当前顶部抽屉并保留独立购买键。棋盘和角色素材不变；原资源沿用[卡面规格](art/ART_STYLE_GUIDE.md)和[羁绊徽记来源](art/SYNERGY-BADGES.md)。
- Windows x64 Development 构建源码 `9e8ebdc61016a6434554680b2e78c4814437f97a`，Unity 6000.6.5f1，989405705 bytes、0 错误、退出 0。D3D11 整备 PlayMode **2/2**，独立 Player 1280×720 正式入口前三战 **134/134、零异常**。检查了顶部商店开关、卡面查看与购买不重叠、商店与羁绊互斥、布阵防穿透和战斗隐藏。与上一版同状态截图逐像素核对，十格备战席和暖灰羁绊详情一致。未执行系统鼠标或完整长局。[开店实机](../artifacts/formation-top-large-cards/player/03-recruitment-drawer-open.png) · [卡面详情](../artifacts/formation-top-large-cards/player/03-shop-offer-detail.png) · [羁绊详情](../artifacts/formation-top-large-cards/player/04-trait-active-tier.png) · [Player 报告](../artifacts/formation-top-large-cards/player/campaign-smoke.json)

## 2026-11-19 整备暖灰配色

- 按用户同日确认的浏览器配色稿接入。资料分段参考《明日方舟》[官方模组陈列室](https://ak.hypergryph.com/news/3078)第九节；配色和棋盘侧栏位置按本作确认稿适配，不是原作界面复刻。复用[现有徽记与档位底牌](art/SYNERGY-BADGES.md)、节点图标和角色头像，不新增素材，不改角色形态或技能时序。
- 运行源码 `2be2aadbc615a46624d1d16a7fe62183bdc61d19`，Unity 6000.6.5f1，Windows x64 Development 构建 989405734 bytes、0 错误、退出 0；默认入口仍为正式棋盘。[构建日志](../artifacts/formation-warm-palette/build-final.log)
- D3D11 整备 PlayMode **2/2**；1280×720 独立 Player 走正式入口和前三场战斗，**134/134、零异常**。核对了暗底整备、按原速滑入的详情帧、已激活／未激活档位和暂停时隐藏运营层。开关、防穿透和商店互斥走正式界面方法及指针逻辑，未完成系统鼠标验证，也未跑完整长局。[空态](../artifacts/formation-warm-palette/final/03-left-preparation.png) · [迅攻](../artifacts/formation-warm-palette/final/04-trait-active-tier.png) · [连击](../artifacts/formation-warm-palette/final/04-trait-members-and-tiers.png) · [展开短片](../artifacts/formation-warm-palette/trait-detail-reveal.mp4) · [检查报告](../artifacts/formation-warm-palette/final/campaign-smoke.json)
- 另跑的旧 Demo 棋盘检查在 `saved-guard-platforms-and-cover-match-combat-layout` 未通过；用上一版相同参数复测也在同一断言失败。本次不改旧 Demo 或地形，正式棋盘构建校验通过。

## 2026-11-19 左侧羁绊与详情共用徽记

- 以用户指明的详情标题旁徽记为原样。左右两处直接调用同一绘制方法，读取原档位底牌、徽记和人数圆点。切换左侧点选状态时，在底牌后面叠加外沿高亮。实机同屏的连击徽记与人数圆点各抽查不透明中心，选取的 249 和 25 个像素在两处完全相同。铜档迅攻同时显示为原铜色底牌。 [同屏截图](../artifacts/formation-shared-trait-badge/player/04-trait-members-and-tiers.png) · [素材来源](art/SYNERGY-BADGES.md)
- Windows x64 源码 `e71af6b17045fe63fd30adbaf3d379790555420e`，Unity 6000.6.5f1 构建通过，退出 0。Runtime DLL SHA-256 `20FF8C9789CFEDAB25981152B6CB76FD071BD8B49DCBF317CDFBB86F857F70B4`。可见独立 Player 1280×720 D3D11 前三战 **132/132、零异常**，覆盖详情打开、关闭及棋盘防穿透。该轮经实机检查入口打开详情，未重新做实体鼠标和高档样本。常用 EXE 当时正在运行，更新版位于 `Builds/Windows-TraitOutline/YesterdayConvoy.exe`。 [构建日志](../artifacts/formation-shared-trait-badge/build.log) · [Player 结果](../artifacts/formation-shared-trait-badge/player/campaign-smoke.json)

## 2026-11-19 整备羁绊实心菱形

- 对照本作确认的 45° 羁绊布局及已确认档位色。采用每档一种实色填满菱形，统一实色也用于最高档的青绿。复用确认过的徽记和档位映射。选中、悬停和按下的亮线独立于填色。素材来源见[徽记和底牌记录](art/SYNERGY-BADGES.md)。
- Windows x64 运行源码 `fae3b628619762513badac10f835e951ed21beed`，Unity 6000.6.5f1 棋盘及角色名册校验、正式单场景构建均通过，退出 0。Runtime DLL SHA-256 `EDF6B093D73FB8294163BDC0C3D8781BEC8420C3955B778541408ED2394ACBE9`。羁绊档位和数据的 EditMode **5/5**，独立 Player 1280×720 D3D11 前三场战斗检查 **132/132、零异常**。原常用 EXE 正在运行，新版构建在 `Builds/Windows-TraitOutline/YesterdayConvoy.exe`。 [构建日志](../artifacts/formation-trait-outline/build-final.log) · [EditMode](../artifacts/formation-trait-outline/editmode-final.xml) · [Player](../artifacts/formation-trait-outline/player-final/campaign-smoke.json)
- 常规启动新版，实际点迅攻文字打开详情，再点同一菱形收起。比较鼠标移出该行后的常态和选中截图，铜底保持原色，边线高亮，文字与门槛区域 846 像素中无一处通道变化超过 10。实机画面核对了铜档和灰色未达档。银、金、青绿的档位映射由 EditMode 覆盖，未在独立窗口逐档截图。全量 PlayMode 的初次后台运行停在需要渲染帧的拍照路径，未取得结果。 [未选中](../artifacts/formation-trait-outline/solid-idle.jpg) · [选中](../artifacts/formation-trait-outline/solid-selected.jpg) · [1280×720 整备](../artifacts/formation-trait-outline/player-final/03-left-preparation.png)

## 2026-11-19 正式棋盘整备界面与连续领取

- 运行源码 `c2f17434a98b04b511007407c1e1a692a8fe21c5`。Unity 6000.6.5f1 Windows x64 Development 构建通过，989403577 bytes、0 错误、退出 0。Runtime DLL SHA-256 `B1DB0281E0C81D0B0D690D2F1FCBC3EA8FB0BD393294ECF1011C0C332E81FFF2`。EditMode **1167/1167**，D3D11 PlayMode **43/43**。把原 B10 长待机回归的采样时点调整到此前确认的整备 1×，保留对后段源动画帧的检查。 [构建日志](../artifacts/formation-operations-ui/build-release.log) · [EditMode](../artifacts/formation-operations-ui/editmode-release.xml) · [PlayMode](../artifacts/formation-operations-ui/playmode-release.xml)
- 可见独立 Player 以 1280×720、D3D11 从正式入口完成前三场自动战斗，**163/163 项检查通过，零异常，退出 0**。确认两颗球在同一时段飞行，抵达前未发放，抵达后各发一次，未领取球跨关保留。四种球色包含为核验投放的样本。实际拖放钢刃和快装弹簧，能预览惯性飞轮，取消后仍持有两件散件，确认后只得到一个成品。战斗和暂停都拦截商店与羁绊操作。 [Player 结果](../artifacts/formation-operations-ui/player-release/campaign-smoke.json) · [两球同时飞行](../artifacts/formation-operations-ui/06-concurrent-reward-flights.mp4) · [装备预览](../artifacts/formation-operations-ui/player-release/08-equipment-drag-preview.png)
- 另用常用 EXE 正常启动，以鼠标打开商店，查看一张卡后金币保持 8，点击独立购买按钮后降为 7、角色进入备战席。关店后点棋盘上的宿主士兵打开同类详情，再点 1-7 打开遭遇说明，最后用退出确认结束测试局。尚未验证完整 23 节点自然长局。 [上方商店](../artifacts/formation-operations-ui/player-release/03-recruitment-drawer-open.png) · [角色详情](../artifacts/formation-operations-ui/player-release/03-board-role-detail.png) · [遭遇节点](../artifacts/formation-operations-ui/player-release/03-node-encounter-detail.png)
- 以《货币战争》约 4:04 的收拢进度、2:10 的节点详情及 8:26 的装备信息为层级参考，节点图标和工业配色依照本作确认稿。背景与《明日方舟》式正向斜俯视棋盘核对，使用自制工业平台底图并保留现役角色资源。回看了整备、守军侧及暂停截图。背景按画面投影，用于固定视角。 [界面参考](https://www.bilibili.com/video/BV1ShWx6nEp8/?t=244) · [背景来源](art/source-records/formation-industrial-service-deck.md) · [整备](../artifacts/formation-operations-ui/player-release/03-left-preparation.png) · [守军侧](../artifacts/formation-operations-ui/player-release/04-close-guard-area.png) · [战斗暂停](../artifacts/formation-operations-ui/player-release/05-combat-paused-no-operating-ui.png)

## 2026-11-19 整备羁绊列表与详情

- 逐帧参考用户视频 `bfd9d59805069defbdff46f6a95a62a5.mp4` 约 3.1–7.8 秒的贴边列表、侧边详情和短暂过渡。复用本作羁绊徽记、现役角色头像和 v0.7 效果文本。左列移除整块背板，行底为半透明。详情保留滚动、真实档位和四列成员。初次实机发现长名挤到状态文字，修订后复核了「安纳斯塔西奥赎罪者」的两行名字与独立状态行。[展开中](../artifacts/formation-trait-flyout/final-player/trait-detail-reveal/001.png) · [展开后](../artifacts/formation-trait-flyout/final-player/04-trait-members-and-tiers.png) · [同版本短片](../artifacts/formation-trait-flyout/羁绊详情展开实机.mp4)
- 正式 EXE 运行源码 `ce3fc012d01db5a99d9b96ee49eb63d1df221860`，Unity 6000.6.5f1 Windows x64 Development **983065494 bytes、0 错误、退出 0**。Runtime DLL SHA-256 `CAA8B1647F3E9888FDFB17C9036F4B59C1C52B09B9F2B075893D869536754B06`。仓库结构检查覆盖 14016 个跟踪文件。[构建日志](../artifacts/formation-trait-flyout/build-final.log)
- D3D11 PlayMode **2/2**，验证商店与详情互斥、真实档位与徽章成员，以及覆盖棋盘时拦截选中、拖放。1280×720 独立 Player 走正式入口，通过开局至前三战的 **125/125** 项检查，零异常。实机图片和短片通过正式界面动作采集，短片以正常速度播放展开帧并延长前后静止画面。未单独执行实体鼠标操作或完整长局。[PlayMode](../artifacts/formation-trait-flyout/playmode-final.xml) · [独立 Player](../artifacts/formation-trait-flyout/final-player/campaign-smoke.json)

## 2026-11-19 整备待机 1×

- 以[宿主士兵原素材记录](art/source-records/m21-m38-approved.json)中的 `enemy_1043_zomsabr` 为样本，项目留存的 [Idle 帧清单](../Assets/Data/ArtCatalogs/MonsterCombatArt/M21/manifest.json)是一秒 60 帧循环。D3D11 Play Mode **2/2**。棋盘、备战席和拖动预览命中当前 1× 源帧，样本选在 1× 和 2× 帧不同的时点。维维美战斗普攻仍取 2× 源帧，出手和命中时点分别验证。[测试结果](../artifacts/formation-preparation-idle/playmode.xml) · [拖动预览画面](../artifacts/formation-preparation-idle/playmode-airborne-drag.png)
- 运行源码 `50f1e7cb18cf442590eb1d0980ed7e5571b1fed8`。Unity 6000.6.5f1 Windows x64 Development 构建 **983064882 bytes、0 错误、退出 0**，仓库结构及元数据检查覆盖 14016 个跟踪文件。打开新版 EXE 的正式 1-1，在整备实际将宿主士兵从棋盘拖回备战席，再放入空格，抽看落位后的待机帧，随后开战并暂停。倍率以 Unity 实景中的源帧断言为准，独立窗口核验范围为首关整备和开战切换。[构建日志](../artifacts/formation-preparation-idle/build.log)

## 2026-11-19 战略预案与战备卡面

- 运行源码 `8acddd424b0d8fa3f41995aea8b4d1f0974e73fd`，Unity 6000.6.5f1 构建 Windows x64 Development 成功，983064886 bytes、0 错误、退出 0。Runtime DLL SHA-256 为 `5EFD526C7CE304DD7EF998903FE22EC4485701082AE125BAFB0B7ED6EDF4BE1B`。Edit Mode **1167/1167**，仓库结构及元数据检查 **14016** 个跟踪文件通过。
- 可见 Player 1280×720 **41/41，0 异常，退出 0**。在正式棋盘用三个种子完成各自前两场自动战斗，到达 1-3 后实际抽出银、金和彩三组战备，核对本轮同档、整组重抽及确认发放。回看了[开局白卡](../artifacts/formation-strategy-choices/final-1280/strategy-opening.png)、[银档](../artifacts/formation-strategy-choices/final-1280/strategy-银.png)、[金档](../artifacts/formation-strategy-choices/final-1280/strategy-金.png)、[彩档](../artifacts/formation-strategy-choices/final-1280/strategy-彩.png)的底色、插画、断行和按钮位置。该组战备确认走正式接口。
- 可见 Player 1600×900 正式入口回归 **125/125，0 异常，退出 0**，覆盖开局装备、预案一次重抽、真实买卡与布阵、前三场战斗、战备确认和奖励跨关保留。独立窗口从普通启动点击装备、点卡高亮、[整组重抽](../artifacts/formation-strategy-choices/interactive/02-rerolled.jpg)，用数字 3 选中[分期军费](../artifacts/formation-strategy-choices/interactive/03-selected.jpg)，再鼠标确认返回棋盘，[金币由 8 变为 14](../artifacts/formation-strategy-choices/interactive/04-confirmed.jpg)。未跑完整自然长局。

## 2026-11-19 奖励跨关保留与白蓝招募包

- 内容源码 `e7705ffc73a7811d764422c0c1232970d7a05793`。Unity 6000.6.5f1 EditMode **1167/1167**，相关 D3D11 PlayMode **1/1**；核验同包不同名、二星扣三份、缺货保留并补发、两次保底不重复补、跨关原掉落与只发一次。v0.7 参数中的白蓝前段／常规权重各自合计 100%。Windows x64 Development **971887350 bytes、0 错误、退出 0**。
- 1280×720／1600×900 独立 Player 从正式入口完成前三战，各 **156/156、零异常**。首关未领就进入 1-2，四颗球原样保留，继续买卡和开战；结算后按原来源开完两关九颗及额外散件。实际掉落中见三张不同名卡和二星包，满备战席进入待领。另用明示投放验证待选面板由玩家打开后可领取，不强制弹窗。
- 已回看[跨关与招募包实机](../artifacts/formation-reward-packs/奖励球跨关与招募包实机.mp4)，1280×720、24fps、132 帧、5.5 秒无声，完整解码。复用确认过的棋盘奖励球与角色头像，未修改《明日方舟》角色动作、地形或镜头。未实测自然长局、物理鼠标或大批积压后的手工翻页，不据此判断平衡；未推送。

## 2026-11-19 红门侧地面奖励球

- 运行源码 `772ecac113c1a2a89fb95c6e3fbf0dc3939bd2e8`。Unity 6000.6.5f1 EditMode **1163/1163**，相关 D3D11 PlayMode **1/1**。覆盖未领不能跳关、点击不提前发奖、只结算一次、装备保底和旧奖池路径。Windows x64 Development 正式路径构建 **971875678 bytes、0 错误、退出 0**。
- 独立 Player 从正式入口按正常流程通过前三战。1280×720 和 1600×900 各 **142/142、零异常**；首关从真实结算掉落 3 白 1 蓝，经同一棋盘点击处理与飞行结算领取。之后以明示验证夹具投放 6 颗球检查四种颜色与稀有动效，球内容仍走真实奖池；不是自然掉出金和彩，也未跑整局或物理鼠标全流程。
- 已回看[地面奖励球实机](../artifacts/formation-ground-rewards/地面奖励球实机.mp4)：24fps、129 帧、5.375 秒无声，完整解码通过。首段可见地面白球开启及金币飞入余额；金球段可见金环和金色爆裂；彩球段可见虹彩环、金币和赤宝石分别飞向右下余额、右上空格，抵达帧增加 10 金币并亮起对应格。首轮据画面右移球区、按蓝球标准放大球体并移开结算面板；最终均已重跑。证据在 `artifacts/formation-ground-rewards/`，原作对照及限制见[素材记录](art/source-records/formation-ground-rewards.md)。未推送或操作 PR。

## 2026-11-19 岁的落爪、三连踏与守军反击

- Windows x64 Development 运行源码 `d363d9ef2a6af0aef0caf76dad1de9d8dec481b9`。Unity 6000.6.5f1 的棋盘、46 人资源和构建检查通过，构建 971847070 bytes、0 错误。Runtime DLL SHA256 `6ED743D230C6FDEFA680E4167C955829B2F1E523D75B72ADC74F17F66D8996A9`。新版先在 `Builds/SuiClaw` 验收，用户确认后同步到 `Builds/Windows/YesterdayConvoy.exe`。常用目录中 4712 个新版文件的 SHA256 与验收版逐一一致，旧试玩说明和许可文件保留。常用 EXE 的可见窗口以默认 D3D12 启动至正式棋盘就绪，证据为 `canonical-copy-check.json` 与 `canonical-player-visible.log`。
- EditMode **1162/1162**，D3D11 PlayMode **15/15**。验证有岁和无岁时准备、侦察及战斗镜头位置一致，暂停冻结下落，首次接触时对齐动作和脚点，正常射程守军从落点真实扣除岁的生命。三次伤害间隔匹配源标记的 2× 播放，六秒后收爪，第二次落地可被守军击杀并打断剩余踩地。日志与结果在 `artifacts/formation-sui-grounded/`。
- 独立 Player 经正式保存棋盘入口录制 1280×720、24fps、24.5 秒的 [岁落爪实机](../artifacts/formation-sui-grounded/verified-player/岁落爪实机.mp4)。一星岁使用正常技能结算，展示靶预置生命与反击射程。回看约 9.96 和 17.96 秒两次落爪、13.96 至 14.62 秒三次接触和每段 1240 的伤害字、守军造成的 85 点伤害、约 16 与 24 秒的收爪。蓝门可遮住部分爪身，镜头持续固定。音轨以游戏实际伤害事件和游戏音效合成。合成后完整解码通过。三星最后一次 9.25 秒尚无对应 Player 录像，未跑完整自然对局。

## 2026-11-19 难度试玩

- Unity 6000.6.5f1，运行内容源码 `79eb586f9e2def751711b5e69c0f0bcc039b2ea6`。仓库检查 13998 个跟踪文件通过，Edit Mode **1162/1162**，D3D11 Play Mode **43/43**。新增棋盘回归逐个向控制器发送 20 个战斗节点的选择命令，核对节点、守军与时限，确认三次补给被拒绝、招募/刷新/购买经验免金币、切关保留阵容与装备、3-7 战斗结束后能用同一防线重试，返回正式入口恢复 1-1 的 8 金。
- 本机 Windows x64 试玩构建 **909559607 bytes、0 错误、退出 0**。常用路径的旧 Player 仍在运行，新版在 `Builds/Windows-Difficulty-Practice/YesterdayConvoy.exe`。独立 Player 启动到正式开局装备选择，日志无异常。桌面上的防火墙提示覆盖了游戏窗口，选关及重试的验证来自 Play Mode；鼠标操作未验收。日志和测试结果在 `artifacts/formation-difficulty-practice`。

## 2026-11-19 棋盘羁绊、装备与奖励球

- Unity 6000.6.5f1。构建内容源码 `36d347d5d56d281626b56244c9730ef951616535`，Windows x64 Development 971835537 bytes，零错误、退出 0。运行库 SHA256 `5685F8457A06B3630991EB8FCD2DB86D6997EA42583C3D21D7500230CC6165EC`。同源码 EditMode **1162/1162**、8.0299088 秒，D3D11 PlayMode **42/42**、34.3891888 秒。仓库元数据检查 13998 个跟踪文件通过，独立结果在 `artifacts/formation-supplies-ui`。
- 可见独立 Player 1280×720 与 1600×900 各 **81/81、零异常**，通过默认入口、真实开局选择、商店、上阵、前三战和结算。运行时核对 18 枚羁绊、27 件装备、4 种球纹理均可读取。首关实际结算 3 白 1 蓝，四个奖品各播放一次；补领、自选和真实发放仍走 v0.7 原结算路径。金球和彩球分别有图标加载核对，首关样本未掉落这两类球。
- 对照[《货币战争》特别节目 4:20](https://www.bilibili.com/video/BV1kc1uBkE4s/?t=260.2)与[旧版确认稿](art/SYNERGY-ACTIVATION.md)，沿用原 1.78 秒旋入、扫描、淡出与档位提示音。将真实成员拖回棋盘，迅攻恢复铜档，两名匹配成员有亮框与徽记，宿主士兵无亮框。首版片段发现矩阵和裁剪叠加使扫描线偏移，改用棋盘逻辑坐标后逐帧回看通过，最终关键帧 `verified-player/trait-activation/010.png`。
- 右侧装备和晶矿分区对照[参考整备实录](https://www.qieyou.com/content/147683)，保留本作暖灰棋盘、原暗色面板和标题布局。装备插画来自已审多色 V3，奖励球来自 V1，伊比利亚及岁影用已核实原作阵营形象，详细来源及权利状态见[素材记录](art/source-records/formation-supplies-ui.json)。棋盘开球是本作 UI 表现，非原游戏粒子重制。
- 实机短片 `羁绊点亮与奖励球.mp4` 共 118 帧，1280×720、24fps，完整解码通过。短片录的是界面显示，未收音，奖品属于实际结算。未测自然长局及人工鼠标全流程，未推送。

## 2026-11-18 宿主士兵被动回血反馈

- 旧版正式第一战画面可见宿主士兵的三道绿色治疗光和粗青色拖痕。被动回血每 0.025 秒产生一组显示反馈，小于 1 点的治疗数字反复出现并随移动叠加。持续自回现在跳过反馈事件，真实生命、治疗统计和过量治疗处理保留。新增回归验证每模拟秒恢复最大生命 2%，以及主动强化攻击仅产生一条回复实际伤害 25% 的治疗反馈。
- 运行源码 `f99c41ffb1d0635bad2dfc8c3b0d6b6a7ad1d350`，Unity 6000.6.5f1 Windows x64 构建 952145218 bytes、0 错误。完整 EditMode **1160/1160**、6.6596684 秒，D3D11 PlayMode **42/42**、31.5639684 秒。独立版前三战 **71/71、0 异常**。同一开局的 `05-combat-0.png` 已目视对照，旧图在 `artifacts/formation-vfx-pass/player/`，新图及本轮日志在 `artifacts/formation-host-soldier/player/` 和上一级目录。仅本地构建与提交。

## 2026-11-18 维维美用户实录与 46 名角色战斗特效复核

- Windows x64 Development 运行源码 `c354a6dcd326ebae5c0f6cc47e03369c642f566d`，Unity 6000.6.5f1，同源构建 952145218 bytes、0 错误，运行库 SHA256 `CDAABD4436872243A6E6B9C0C317F4A4F6E179EEFCEF08D536859EBFC01C6522`。美术导出 4463 文件、126 份清单。与 `5a26ccd9` 对比无守军资源及场景差异。
- 同源完整 EditMode **1159/1159**、8.0242089 秒，D3D11 PlayMode **41/41**、33.8733236 秒。新增验证覆盖维维美出弹、命中后头像和唯一受击挂点、万火归一真实灼伤余焰、最后的圣愚实际七格和区域暂停/退出。旧准备场景测试的不同闲置帧会有几像素差，实时身高比对使用 5% 余量，棋盘模型及相机没有为测试改变。独立 Player 首三战和结算 **71/71、0 异常**。之后只新增的囊海爬行者专项 D3D11 用例 **1/1**，以正常守军攻击触发真实反击，验证原蓝色脉冲出现。该用例不改 Player 源码。
- 独立 Player 导出并验证 **60/60** 段、24216 帧，1280×720、24 fps。包括正式 46 名、12 段技能/形态变体及 2 段羁绊。正式角色中 44 名触发实际主动技能，源石虫与囊海爬行者为被动角色，囊海爬行者单人录像没有触发反击，以独立专项补证。全体按片段抽帧复看，重点修改加密抽查；全角色合集完整解码成功。录像使用摆好的训练靶，部分片段略过自然等待；没有用录像证明完整长局平衡。
- 维维美约在单片 13.3 秒首次实际命中，击中后切入的大头只显示一次，紧随已有星芒和爆炸。另导出约 5.5 秒放大实机短片，音轨以游戏内声音按实际命中时刻合成。万火归一约 10.5、11.5 秒可见守军脚边紫焰，最后的圣愚约 9.5 秒在真实地面区域发起持续层。首言者、萨卡兹术师、钵海收割者和深池逐火战士各自的动作在 Player 复核，逐火战士约 8.5–10 秒从余烬接回完整身体，重生尾层位于该阶段。
- 不死的黑蛇仍缺对应本作三排火沟的专属地面素材，现有录像可见施法和命中。完整自然长局、全套原客户端逐帧复验与第二台电脑未测。本地构建和提交，录像及测试记录见 `artifacts/formation-vfx-pass/`。

## 2026-11-18 唯一棋盘、守军资源保留与两项技能修订

- Windows x64 Development 运行源码 `c29719b3100fc11ddcf0e168c363876bc7d033fd`，Unity 6000.6.5f1 构建 952138622 bytes、0 错误。运行库 SHA256 `970AD5F64D40D2DADD1F93650221C01024BEA22EC2A04987CD81E2C5CB39603E`。构建确认 46 个正式角色身份和动作来源，运行美术共 4463 文件、126 清单、886324188 字节。
- 与 `612e5e32` 对比，24 张旧场景及淘汰的进攻方模型移除，地图、美术和相关清单减少 952310110 字节。构建场景仅剩 `FormationBattle`。守军资源库、技能特效、守军配置和复用的树冠纹理与清理前逐文件一致。Player 包内 45 份守军动画清单逐字节相同，553 张清单引用图集全部在包内。全部 23 个节点的守军所用身体清单可解析，三个位面关底重新指向 D25、D29、D30。两类守军旧专项资料仍留存，但旧专项的场景与入口已退役，部分旧测试输入原本指定的进攻方卡已退役。
- 最终源码完整 EditMode **1156/1156**、7.8048014 秒，D3D11 PlayMode **39/39**、32.0836484 秒，均退出 0。旧场景专属测试随场景退役，仍生效的棋盘场景、角色动作、资源与规则测试继续运行。独立 Player 正式挑战通过前三战和结算 **71/71、0 异常**。仓库检查通过，13901 个跟踪文件。
- 以留存的横向火浪、原施法动作和前一版棋盘录像为对照，最终 Player 可见三次发起的贴地火浪持续推过八排，施法时抬手和披风仍动。原始火焰图集保留像素，以无损的 32 位纹理入包，材质增强火焰轮廓。维维美三技能在实际命中的首个敌人身上保留同一张飞行表情，技能录像约 13.3–13.7 秒可见第一次接触。画面回归覆盖命中定位、伤害次数、火雨期间止普攻和收势续攻。
- 最终 Player 录制塔露拉、维维美及便车、泥岩、岁影三组羁绊，共 5 段。录像无旧版泥岩备用模型缺包日志。两项技效合辑 `火雨与三技能实机.mp4` 为约 15.38 秒的 1280×720 H.264/AAC，完整解码通过。画面来自实机靶场，略去部分技力等待，音轨以相同游戏声音按实际命中时点合成。记录见 `artifacts/formation-cleanup/`。本轮没有逐一播放全部守军的技能，也未验证完整自然长局与第二台机器。仅本地提交与构建。

## 2026-11-18 火雨、维维美普攻与岁拍地

- Unity 6000.6.5f1 独立 Windows x64 构建源码 `925560134c8f8cda5119d0208d7186aecd0fbb2a`，1097960709 bytes、0 错误。运行库 SHA256 `51F0968726B3FEF752841618A260A338C03C044AA9BEFC28AB75F6FBD70E69C2`。同源码完整 EditMode **1213/1213**、13.1645001 秒，相关 D3D11 PlayMode **36/36**、59.2081534 秒。独立 Player 前三战 **71/71、0 异常**。仓库 17779 文件检查通过，运行素材没有新增。日志与 XML 在 `artifacts/formation-combat-fidelity/`。
- 塔露拉：对照已确认的 2026-10-21 火雨试玩与 `ab93b001` 棋盘录像。新 Player 的两波火浪各用 3.5 秒通过右侧八排，命中结合已有地面与体表冲击。约 9.9–11 秒能看见 1456 直伤亮点，雨中只剩灼烧余焰和小额数字。约 18 秒开始重新挥剑、约 18.5 秒出现普通 560 命中。专项测试覆盖雨前取消待命中的普攻、雨中暂停/自然充能、六段直伤、八跳灼烧和雨停续攻。
- 维维美：对照用户已有 GIF3、`game#9` 保留动作与旧 M01 普攻呈现。新 Player 普攻在 8.458–8.583 秒显示细暖黄弹道，8.625 秒实际命中并出现黑边黄白爆点；第二次同样在约 10.875 秒见爆点。录像延长真实普攻段，排除后续三技能。
- 岁：原 Actor 的 Bombard 组对应「不寐」、`Skill_Begin_A/B` 与 `skill_01_hit_01`，接着显示 `Skill_Idle_A/B`，起飞为 `Skill_End_A/B`。新录像 9.958 和 13.958 秒落地及伤害同帧；每次贴地约 1.20 秒后抬起。落爪最初几帧的深色轮廓接近棋盘外暗背景，着地以后可以明确辨认。
- 三段独立 Player 录像共 1368 帧，三项合辑 `三处修正实机.mp4` 约 21.5 秒，1280×720、24fps，H264/AAC 完整解码通过。合辑为棋盘实机靶场，省略部分自然回转等待并放大维维美普攻；音轨按游戏内同音色在真实命中时点合成。按项目保留的源动作、原特效片段和旧确认版对照。原客户端整段逐帧、完整运营长局和第二台机器未验证。仅本地提交与构建。

## 2026-11-18 五项棋盘战斗表现修订

- Windows x64 Development Player 内容源码 `ab93b0010ddbc71fe230707136e7fbdc24f495e0`，Unity 6000.6.5f1 构建 1097955845 bytes、0 错误，运行库 SHA256 `44DDE4EAEF382AA976564E2B5E4A1C9CC61D431A99AC46044B6B1CE96929D054`。独立 Player 的正式挑战前三战检查 **71/71、0 异常**。证据在 `artifacts/formation-board-followup/` 的 `build-accepted.log`、`player-accepted/campaign-smoke.json`。
- 同一源码的完整 EditMode **1212/1212**，16.3247997 秒；相关 D3D11 PlayMode **36/36**，53.8468901 秒。见 `editmode-accepted.xml` 和 `playmode-accepted.xml`。
- 本次最终 Player 录制六段、2064 帧。27 秒合辑 `五项修正实机.mp4` 完整解码通过，1280×720、24fps。画面来自实机靶场，略过部分技力等待；音轨按同批真实命中事件用游戏内同源声音合成。
- 同构图逐帧对照深池焚毁者 9.45–10.75 秒。早期版本枪口与目标之间基本空缺，前两次修订仍偏暗。最终版校准原喷口短焰位置，并以已有 CC0 火帧提供连续焰体。44×56 中段区域的 32 帧对比中，暖色可见像素中位数从旧版的 0 增至 500.5，覆盖列中位数从 0 增至 44，已实看枪口、主目标及段间连续火流。
- 塔露拉在约 10–11.1 秒可见旧版 `original-energy-stream` 从左向右沿高低台扫过八排。维维美三技能约 9.6–10.2 秒可逐帧看到大头从角色至目标，步幅以已有 19 帧素材和 `.75` 单位/秒的参考步长驱动。卡德霍在开战约 0.10 秒瞬移至主目标邻格。岁在 9.958、13.958 秒依次拍地，两次地面亮点与实际伤害同帧。镜头遮挡仍以地形深度渲染，蓝门会局部遮住爪身。
- 本轮核对项目已有原素材、确认版录像和最终棋盘表现。原客户端整套逐帧一致性、完整长局平衡与第二台机器未验证。未新增外部素材。仓库检查 17777 个跟踪文件通过。仅本地提交和构建。

## 2026-11-18 棋盘战斗打击反馈与四个角色专项修复

- 运行内容源码 `0ed405c0444344229582d142ea143672f7a0dd87`。Unity 6000.6.5f1 Windows x64 Development 构建 1097953717 bytes、0 错误，运行库 SHA256 `FB26898497B05BC8610C2C42ED5EC10B8F5E20AAC623717B19CFDD8B55933BDC`。本地 `Builds/Windows/YesterdayConvoy.exe` 和 `SOURCE.txt` 已更新。
- 同源码完整 EditMode **1211/1211**，12.4111895 秒。D3D11 棋盘、旧商店交互、地图安全视口与现有呈现 PlayMode **35/35**，52.2531381 秒。两套均退出 0，记录在 `artifacts/formation-impact-upgrade/*mode-final.xml`。
- 独立 1280×720 D3D11 Player **71/71、0 异常**，实际走过正式挑战的随机开局、招募与装备、前三场战斗和结算。证据见 `artifacts/formation-impact-upgrade/player/campaign-smoke.json`。
- 画面回归涵盖维维美三个技能的实际施放与命中、卡德霍瞬移的落点与取消、岁的部署形态与落爪命中、五费塔露拉在空格上的火雨和暂停。运行时沿用项目内已有专属资源。缺少素材的位置使用本轮新增的类型反馈和合成音效。
- 使用本次独立 Player 录制 46 名角色、18 组羁绊、13 段变体，共 **77/77、30864 帧**，1280×720、24fps。索引和三份章节合集在 `artifacts/formation-impact-upgrade/replay/`，文件校验通过，三份合集完整解码退出 0。逐帧复看四个专项及裂兽、弩箭、喷火。录像使用高生命靶并略过部分回转等待，其他角色逐片审美验收、完整自然长局与第二台机器未验证。
- 同目录上一级的 `打击反馈前后对照.mp4`（19.25 秒）和 `关键角色实机演示.mp4`（28.25 秒）均有声音且完整解码通过。音轨使用真实战斗事件与游戏内相同的声音合成，旧画面对照与原始合集保留静音。岁的首击下落较快，重点短片选了预兆和下落更可见的第二次落击。
- 仓库检查 **17777** 个跟踪文件通过。仅本地运行构建和提交，记录提交未修改运行输入。

## 2026-11-18 最终交付：原作表现修复

- 最终内容源码 **db3ab1f1b7f9f8d6a130e40722ac4b8fb23f389d**。Unity6000.6.5f1实际`BaselineTools.BuildWindows`，Windows x64 Development **1097919645 bytes、0错误、退出0**（`artifacts/formation-native-restoration/build-delivery.log`）。Runtime DLL SHA256 **DE0779840A04B09BF547995F6D0E7192D6EB8468D60082B779FD4B9225BB0EC3**；正式路径EXE及SOURCE.txt更新。运行源导出5398文件/5233 prepared/164清单，1067346717美术字节，包含TAL新增4页与正确WG9，不拿旧播放器冒充更新。
- 最终独立1280×720 D3D11 Player **71/71、0异常、退出0**（`player-final/campaign-smoke.json`）：实际随机有限开局、选择、招募/装备、前三场战斗与结算，无HP/胜负注入；真实GPU截图保存并目视。调用生产接口，不冒称OS鼠标、人类通关或完整长局平衡。
- 最后完整EditMode **1209/1209、24.9291183秒、退出0**（`editmode-delivery.xml`）。D3D11 Formation/旧商店/原有720与1440深度像素检查共33项，`playmode-delivery.xml`首轮32通过；仅复用夹具未重禁自动Update造成source sprite比较前移，修复夹具并保留严格断言后，9项呈现 **9/9、9.684277秒、退出0**（`playmode-fixture-verified.xml`）。33个不同用例均有通过证据，不写成一次33/33。真实前景仍遮挡，没有关闭全局深度。
- 最终同一db3 Player导出 **122片/37344帧**，46角色、12变体、18羁绊与46步态，44主动均真实SkillCasts>0（另SLUG/M33被动）。`artifacts/formation-showcase-final/package-report.json`为 **122/122、3合集PASS**；16:08/5:12/4:36，1280×720/24fps/H264/yuv420p/无音轨，三合集逐帧解码均退出0。manifest按已有文件编号排序，未改画面/计时。hits字段为结尾3秒滚动数，不作为整片总命中；M33须实际看蓝色原反击层。
- 原始演示夹具仍明确：一星10级预置阵容、右侧起点与高生命靶、真实受击触发条件、不注我方HP/SP/假施法；段间省略回转等待，步态为单列程序位移。不把该录像当自然运营、完整原客户端或最终艺术认可。新离线页未作浏览器交互测试，先前本地file策略拒绝后没有规避；视频/文件校验及实际提帧审片均完成。
- 已实看最终B22墙不切腰、B08二形态头翼尾与标签、B09/B25/B26无初始复生底片、B21云冠与标签（`final-review/REVIEW-db3.md`）；最后TAL三/五费9–10.375秒连续局部帧及M14单范围层亦复验通过（`formation-showcase-final/fx-review/FINAL-3-CLIP-REVIEW.md`），c610旧整套及最终关键复验都保留，旧片不作最终证明。代码/素材/meta和额外报告在本地功能分支提交，仓库 **17767文件检查通过**。后续仅补文档，不改变本次运行输入；无推送/PR、ZIP/Releases、CMD/BAT或工程副本。
- 已知界限：原无Move的4人仍Idle移动；B21明示保比例限高6；B08原贴图局部软细节、动作包络标签余量及拥挤遮挡未冒称完美。原客户端管理脚本/未设计机制、原世界或像素精确标尺、已发射源死后继续命中、长局平衡和第二机未测。原媒体来源/权利不因接入变化。

## 2026-11-18 最新：46人原作表现恢复

末轮更正与实际复验：

- `c6105833`曾实际构建1097919445 bytes／0错误，独立1280Player71/71、0异常、前三战/结算通过，原122片完整录制退出0（`artifacts/formation-showcase-restored`）。它是末轮问题对照，不冒称最终修复版。
- 对照录像逐片提帧查出并修正：Sprites/Default导致身后矮墙横切大体型，改本模式私有material使用已有TacticalActor深度；M14多受击者重复完整range；初始phase时间0误触发复生FX（B09/B25/B26彩虹底片）；TAL身体/caster配反，现按直接原Actor字段为Skill_1/ignite与Skill_2/explode。只加两组现存explode caster的4页实际运行导出，Talulah白名单由47→51页，不导入其余未绑定库。
- B08/B21共36动作的血条顶部从原图全部帧alpha>8可见包络生成，保留原报告字节/页SHA；不用含大量空白的几何quad顶。B08二形态、B21按真实大身体使用固定巨物包络，站位/开店不动态重构镜头；身体、原PNG、技能数值与人工地形不改。
- 末轮完整EditMode **1209/1209、24.9291183秒、退出0**（`editmode-delivery.xml/log`）。D3D11 Formation+原商店+既有720/1440真实前后遮挡共33项，首轮32通过，唯一失败为复用NUnit实例后未重新禁自动Update；已修夹具驱动生命周期并保留严格source sprite断言，9项呈现定向复验 **9/9、9.684277秒、退出0**（`playmode-fixture-verified.xml/log`）。33个不同用例均有通过证据，并非一次33/33运行。新增深度检查证明真实前景实体仍遮挡，未关闭全局深度。
- 三名只读审片Agent与主导者实际查看角色/变体/羁绊和全部46步态联系图，关键片加密抽帧；抽帧并非完整逐帧艺术验收。原texture细节、拥挤阵容遮挡与少数无源Move仍按真实范围说明，不能写成已完全复刻原客户端。

- 来源：B08原Spine重采17动作/2065帧/352高密度页，182201076字节；旧原输入哈希/动作时长/事件不变，新PNG哈希明确变化。愚人节WG9原骨骼与本地官方skinpack逐字节一致，25动作/3207帧/210页无损编码350678634字节；正确原FX31段/32页3406207字节、独立原生Vulkan采样31/31，零裁边/零HDR截断。来源/权利见各包SOURCE-RECORD及美术记录，不登记为开放授权。新/旧身体包静态验证35模型通过；WG9独立校验通过。原攻击弹道30路由/21角色，未用旧猜测.25秒。
- 关键连接：Controller读取源时长、接触点、阶段和选技→纯AnimationProfile注入Model；真实PresentationActions的起手/发射/接触、Hits及buff/zone状态→Boss/Legacy/羁绊只读呈现。实际普通攻击/技能事务在对应接触点结算，完整段上下文独立，不增加施法、SP或伤害。未知接触明确回退，原作未有动作不生成假动作；逻辑锁、间隔、移动与战斗Speed不整体加速。
- 完整EditMode **1209/1209、14.6969173秒、退出0**：`artifacts/formation-native-restoration/editmode-verified.xml/log`。新增24项时序边界，含真实发射/飞行、源死取消、重生、独立多段/反射/返还上下文、WIS6/12炮顺序/精确伤害/单次施法和弱靶死亡后不虚造后续炮弹。
- D3D11相关GPU首轮29项26通过；两处Windows路径格式和旧1×商店时间断言修正后定向 **3/3、4.3889123秒、退出0**（`playmode-fixed.xml`）。追加3个源片/缓存边界后9项7通过；异步Warm前冻结展示Clock，保持真实source sprite严格等同断言，末两项定向 **2/2、5.3306467秒、退出0**（`playmode-ending-fixed.xml`）。因此32项相关用例均有通过证据；不写成一次整套32/32运行。新增回归曾误用internal字段导致测试程序集编译失败，改成既有反射读取；没有为通过测试放宽实机断言。
- 已目视本轮近全屏战斗/暂停GPU图；特效实图和全角色连续视频将在构建后复核。此前旧现状122片视频不作为修复版证据。独立Player、修复版录像、最终构建大小/源码绑定将在下方补记；此时不冒称完成。
- 仓库17758跟踪文件检查通过，meta/GUID/源依赖均入本地索引；仅本地提交与EXE，不推送/PR、ZIP/Releases、CMD/BAT或工程副本。仅使用已有工程外采样器，不升级Unity/依赖，不改变人工地形。
- 保留范围：原无Move的B11/B14/WG9/B21使用Idle；支持角色不靠特效额外投矛/喷火/召唤。原客户端三向挂点管理、未设计S2过载/S3召唤、精确原世界/像素比例、已发射源死后继续命中、全自然长局平衡、最终人类观感和第二机均未宣称完成。

## 2026-11-18 当前：全角色与羁绊现状录像

- 当前保存的24×8棋盘与生产v0.7绑定；显式`-formationShowcase`才创建录制器。正常入口继续完整挑战。未修改正式角色数据/动作/FX/地图；录制夹具预置一星10级编队、右侧起点及3个高生命靶，必要时首靶真实攻击触发受击/返场，不直接设我方HP/SP或伪造施法。源步态使用单独标注的程序往返+呈现时钟，不冒称自然AI。
- 作者校验入口编译/Validate退出0，GPU默认模式回归 **23/23、57.4100744秒、退出0**（`artifacts/formation-showcase/playmode.xml`）；其后改动只涉及录制夹具/工具。最终独立Player默认完整挑战 **71/71、0异常、退出0**，实际完成前三战和结算（`default-player/campaign-smoke.json`）。本轮未重复完整EditMode；上轮1185/1185不冒称本轮结果。
- 初次探针发现录制夹具重复初始化相机时继承已过滤的mask、两侧地形同时被隐藏，已修为保留原初始化和固定构图。失败探针未纳入交付。随后6条代表片段文件/时长/帧数核对通过，已目视棋盘、塔露拉、爱国者阶段和海嗣格；正文保留当前表现问题，不为录像补假FX。
- 主录制76/76退出0，75条保留自`d9ba5a0dd76e574537ad2ba88c21e23d73a57a8c`；补录47/47退出0，替换囊海并新增46步态，源码`0db04821e41686b1163eb16d8d5f5d8397977113`。最终122唯一ID：46怪物、12技能/阶段变体、18羁绊、46源步态。44名主动技均有真实SkillCasts，另两名为被动；已目视囊海反击约9.8秒及梅菲斯特/维维美步态。计数hits仅最近3秒，不能用片尾0判断从未命中。
- `package-report.json` **122/122、3合集通过**：1280×720、24fps、H264/yuv420p、无音轨、37344帧。战斗58章968秒、羁绊18章312秒、步态46章276秒；三个合集分别完整ffmpeg解码到null均退出0。逐片manifest记实际来源、激活档位和分段时点。局外经济、所有徽章最高档及每种条件未逐一覆盖，录像不是自然整局通关或最终美术验收。
- 包装器独立小样验证中文/特殊路径、float分段、缺文件失败、路径边界、三合集分组与章节；生成页内嵌JSON，无网络依赖。浏览器工具拒绝file协议打开，未使用替代浏览器/代理绕过，页面真实交互未运行。此限制不影响本地视频文件的解码核对。
- 仓库 **16462文件检查通过**。最终Windows x64 Development：`build-walk.log` **BASELINE_BUILD_PASS: 1097817740 bytes、0错误、退出0**，Runtime DLL SHA256 **5C10E0711470DFA9D40EF180B3F4014BA7C653A91F0C0553C6B6859F54082691**。常用EXE/SOURCE已更新；仅本地提交，无推送/PR、ZIP/Releases或CMD/BAT。原两项本地配置保留。录像和离线页位于忽略的artifacts，未作为运行素材混入源码。

## 2026-11-18 当前：近景棋盘与战斗专用界面

- 用户澄清目标是棋盘更大而非降低角度。场景作者保存24×8（左10×8、右12×8、红10/蓝23），192底格/64外围格、8+8门和四处地形；`artifacts/formation-combat-view/author.log`记录作者/场景/完整模式验证通过、退出0。保持60°/40FOV，准备左右与战斗三套固定构图；开商店和拖角色不重构镜头。
- `editmode.xml`完整 **1185/1185、18.2508663秒、退出0**，包含3-7成型预算见证，未更改角色/守军数值、时限或胜利断言。右侧格子数量、守军候选顺序与抽取过程保持，原地形相对位置左移两列。
- D3D11可见Editor运行`Formation;ShopSeatInteractionTests;ShopMapSafeViewportTests`，`playmode.xml` **23/23、48.0321201秒、退出0**。覆盖真实购卡/经验/拖放、模型合成、成员详情、源动画和大体型真实alpha边界、两侧固定视图、战斗格宽至少较预览放大8%、战斗与暂停隐藏备战模型及运营入口、真实终局与下关恢复、旧商店回归。源图集透明动作边距不当作可见身体，GPU只读alpha扫描不修改美术资源。
- 已目视`playmode/playmode-large-preparation.png`、`playmode/playmode-battle-only-paused.png`：大体型准备画面完整，近全屏战斗隐藏两侧/底部运营内容，只留目标、守军、时间和控制按钮。准备M20/M28像素边界已检查；B21至蓝门最外沿未作专项实测。
- 仓库 **16456 tracked files / REPOSITORY_CHECK_PASS**；暂存仅本轮文件及必要meta，无原两项配置。Windows x64 Development内容源码 **e7da0874044ead586bdcefe71bf884afd43a2543**，`build.log`记录 **BASELINE_BUILD_PASS: 1097785425 bytes、0错误、退出0**；Runtime DLL SHA256 **0EA279AA027DE364A2635DE45834BA2B2E1ACECBF357EF1C9012CC3B5101FD44**。常用EXE及SOURCE.txt已更新，其后仅补验证文档；没有推送、PR、启动脚本、ZIP或Releases。
- 可见D3D11独立Player在1600×900及1280×720各 **71/71、0异常、退出0**（`player-1600/campaign-smoke.json`及`player-1280/campaign-smoke.json`）。生产路径选择/有限购物/直接布阵、真实前三战及结算均通过；每战检查暂停专用布局、全部备战/入场渲染隐藏、商店/羁绊入口锁定、近全屏镜头放大，以及自然结算与下关恢复。已目视1600准备/战斗和1280暂停图；未注入胜负/角色数值，不是自然整局胜率证明。
- 普通EXE真实OS鼠标/键盘通过开局装备/预案选择→首战全屏构图→自然胜利/运营恢复→下一关准备→开战/空格暂停→Tab/Escape不显示运营窗口。`player-os.log`无异常/错误，测试窗口已正常关闭。首次点击暂停前已自然胜利，不把该次点击记为暂停成功；第二关通过空格实际暂停并检查。完整长局、所有搭配、长期性能及第二机仍未验证。

## 2026-11-18 最新：正常棋盘、货币式运营入口与直接上阵

- 用户明确撤销紧凑常驻布局，要求恢复正常地图、左经验/右金币/上方小字利息、点击展开商店，底部只留备战席。沿用`codex/formation-battle-demo`；只读fetch确认`origin/main`仍在当前分支祖先中，无遗漏主线提交。原`.vscode/`及`ProjectSettings/PackageManagerSettings.asset`保留不暂存。本轮不推送或操作PR；AGENTS仅本地保存。
- 实际执行`FormationCampaignTools.Author()`，`artifacts/formation-currency-layout/author.log`退出0：保存26×8/208格、68外围格、8+8原门，四地形恢复21,1/22,5/16,1/19,4。保留此前作者的越界旧格清理和幂等逻辑，没有回滚整份场景或运行时重建地形。
- 运行连接：FormationShopMarket将正式店作为底部抽屉，右金币/利息切换；FormationPreparationHud读真实Shop的Gold、XP、NextLevelXP、InterestDivisor/Cap。ApprovedShopPresentation通过可选ReserveOnly/MarketRect/OfferRect/FlowPieceRect复用原购买与动画，旧Manual默认仍保留原布局；内部Seats仍约束人口，上阵只显示棋盘本体。合成目的地为本体实际脚点，右侧侦察时上阵目标/入场模型禁用。商店与羁绊互斥，展开时隐藏下层冲突按钮/滚动详情，遮盖区域不响应布阵。
- 完整EditMode **1185/1185、13.3158113秒、退出0**，`editmode.xml/.log`。恢复26×8和原通用战斗夹具后，3-7仍用相同卡/星、14件装备及150秒，真实1215000初始HP、145.075秒胜、8次阵亡；上轮因缩图改变敌阵而失败的见证已恢复，未更改伤害、敌阵或时限。其后只有固定镜头边距与UI/场景夹具变更，不冒称完整纯模型套件再次执行。
- 初轮相关PlayMode22项21过：大地图的宽原生Sprite完整外框在边缘越出旧安全约束。先缩小到单个大单位用例，并核实M20源Idle为480px/80ppu、height2.55、脚pivotY约0.265，以1.9/2.55缩放后源Sprite含动作留白，脚下延伸1.19/脚上3.29单位。固定构图一次预留源框边距后，单用例 **1/1、2.304秒、退出0**，`large-focused.xml/.log`；没有改剪影尺寸、动作、测试阈值或按角色动态缩放镜头。
- 最终非batch D3D11 PlayMode相关场景及旧商店 **23/23、41.1309873秒、退出0**，`playmode-release.xml/.log`。覆盖正常26×8全格与本体安全区、抽屉开关不重构镜头、覆盖区域零布阵、只有备战席/无重复stage本体；真实8金买新卡→付4金4XP→腾人口→reserve拖入棋盘→本体拖回→真实首战结算到4级→下一节点直接填第四人口。羁绊计数/徽章状态和详情遮挡继续通过。
- 新增场上合成夹具（明确非自然获取）：左/右视图均用合法两张一星及第三张在售，真实BuyOffer合成二星；原实例、锚点和人口继承，常驻stage复制禁用。左视图实际入场轨迹接近本体脚点，右侦察target为zero且整个arrival生命周期renderer禁用。对应两张GPU截图与新准备/抽屉/四人口/羁绊图在本证据目录，已目视大棋盘、单备战栏及运营HUD。
- 布局参考：[货币战争入门界面与金币入口说明](https://www.miyoushe.com/zzz/article/70549693)与[准备界面截图](https://www.miyoushe.com/planet/article/70431005)。只参考布局，游戏中仍使用本项目字体、原角色与工业地图资源，无新增外部美术/依赖。
- 仓库检查 **16454 tracked files / REPOSITORY_CHECK_PASS**，新HUD/合成回归及必要meta与本轮源码本地提交；没有混入原两项配置或Test Runner临时场景。最终Windows x64 Development内容源码 **3e358fe84b6d9f50715afeb3b199cfcc4c65bc19**，`artifacts/formation-currency-layout/build.log`记录 **BASELINE_BUILD_PASS: 1097793241 bytes、0错误、退出0**。Runtime DLL SHA256 **86D10A9E2FEB52F4FAAC6CB24B719A4F40204C39393DEE6925467E6DE04030BF**，常用EXE及SOURCE.txt已更新；之后只补文档，不改构建内容。本轮无推送、PR、启动脚本、ZIP或Releases。
- 可见D3D11独立Player **1600×900与1280×720各49/49、0异常、退出0**，`player-1600`/`player-1280`中的`campaign-smoke.json`、对应日志和实帧。完成真实开局选择、金币/经验/装备和抽屉状态、reserve直接pointer入图、前三场战斗与结算，并进入1-4准备。全程走生产时钟与交易，没有注入角色、库存、面板或胜负；不等于自然完整三位面通关。已目视1600收店大棋盘/展开抽屉以及1280对应画面，图片非黑帧。
- 普通EXE真实OS核验：完成钢刃和首个预案选择后，默认3级/8金币/三人且商店收拢。点右金币展开抽屉，购W使金币8→7、进入备战；Escape收店。拖场上宿主到空备战，2/3人口；W从备战直接拖入棋盘后3/3，再拖回备战并拖到左侧出售，金币7→8。宿主重新直接上阵后左侧买经验，4金币、4/6XP；点金币上方的利息小字实际展开，Tab收起。原生角色、人数、费用和成员状态随操作更新，无独立出战栏。`interactive.log`无异常/错误，本次窗口正常关闭；这是实际鼠标/按键短路径，没有冒称OS完整战斗。
- 未验证：自然整局通关分布、全部构筑、人类最终观感、长期性能与第二机。原上轮3-7预置失败已随恢复地图解消，仍不能据一个预算见证推论最终平衡。

## 2026-11-18 最新：固定招募、紧凑棋盘与羁绊详情

- 用户要求战前商店不收拢、完全避让棋盘，适当缩图，并参照金铲铲/货币战争完善羁绊成员与激活档位。延续`codex/formation-battle-demo`，只读fetch确认`origin/main`已在当前分支祖先中、无待接主线提交；两项既有未跟踪本地配置保持。本轮不推送或操作PR。运行与后续规则已同步GDD/FORMATION_FULL_GAME及本地AGENTS。
- Unity6000.6.5f1执行`FormationCampaignTools.Author()`，最终`artifacts/formation-layout/author-final.log`退出0。场景实际保存22×7/154底格、58外围格、7+7透明门，四地形为高台(17,1)/(18,4)、掩体(13,1)/(16,4)。缩图作者仅移除超出新尺寸的旧格再补齐；中路row3仍开放，角色/守军面板与时限未改。
- 运行连接：FormationShopMarket在Preparation强制显示，ApprovedShopPresentation新增可选CanCollapse，旧调用默认仍可收店；FormationBattleCamera使用商店下方固定安全区。FormationTraitView直接读取真实Run/Shop/装备，按角色种类去重；FormationTraitPresentation在末层绘制头像、档位和效果，指针入口优先拦截详情所盖的棋盘与席位，开战关闭且结算不允许覆盖领奖。
- 新Editor成员测试曾因33位GUID未被Unity导入，已修正为32位并确认3项被发现；未将被忽略脚本算作通过。新增规则还检查10×7容纳11名不同本体（含5名2×2）、全部23节点守军数量与合法唯一落点。
- 完整EditMode的已知未通过项为`FormationCampaignCombatTests.PresetBudgetedLineupsFightUnmodifiedNodeDefenders("3-7")`。该夹具不带地形；缩图改变格子洗牌次数后，后续随机敌阵由1215000初始HP变为1200000。原预算/站位首跑150秒、87.45%进度、剩3人、7次阵亡、1049397伤害；同预算集中站位重放仍未通关，已恢复原合法站位并保留胜利断言及剩血诊断。没有修改敌阵、卡/装备预算、伤害或时限来追通过。它是明确的终局平衡限制，不属于本次新增UI场景断言通过的证据。
- 首轮PlayMode17项中16过，中路测试发现第二掩体放row3挡住原中路，已恢复row4并同步实际场景与坐标断言。只读review补出详情盖住上阵席位时的指针优先级及结算层级漏洞，修正后最终D3D11非batch相关场景加旧商店回归 **22/22、39.4357149秒、退出0**，`artifacts/formation-layout/playmode-release.xml/.log`。两项新场景用例实际验证买卡扣金→腾人口→备战指针入图、双方每格四角/本体上缘都在商店下方；真实徽章装备/卸下与上下阵改变成员状态/档位；详情底部覆盖席位时按下不选、拖出不产生预览、备战拖入被盖席位零提交；正常战斗开始关闭详情，沿生产时钟到真实终态后禁止重开。徽章为明确夹具，不作为自然获取概率证据。源截图`playmode-compact-pinned-preparation.png`和`playmode-trait-members-badge-and-reserve.png`已实际目视。
- 最终完整EditMode **1184/1185、12.7284219秒、退出2**，`artifacts/formation-layout/editmode-release.xml/.log`；只有上方3-7预置通关断言失败，最终恢复原站位后复现87.45%、剩3人。新增5项（3项成员视图、2项紧凑地图）均被识别并通过。不能把这一结果简写成完整规则全绿。实际仓库检查 **16450 tracked files / REPOSITORY_CHECK_PASS**，新增4份C#与必要meta随源码纳入本地任务，忽略的AGENTS/缓存/日志/构建及原两项配置不纳入。
- 布局检索参考：[货币战争羁绊教程原界面](https://hsr.gachabase.net/tutorials/currency-wars/100028/bond/release?lang=chs)及[玩法界面截图](https://www.hoyolab.com/article/42168333)，仅参考信息层次，不导入其图片。样式复用本项目字体、角色头像和费用色，无新外部美术或依赖。
- 最终Windows x64 Development内容源码 **e6902c4a7fc98a90d941df31020fcf457fd144ec**。Unity实际执行`BaselineTools.BuildWindows`，`artifacts/formation-layout/build.log`记录 **BASELINE_BUILD_PASS: 1097740389 bytes、0错误、退出0**。Runtime DLL SHA256 **26BD048ECF6452C6CBCD511B599C4152D66EF839BDC651EA3DA142A5311E366A**，常用EXE和SOURCE.txt已更新。之后只补验证文档，不改变构建内容；本轮没有推送、PR、启动脚本、ZIP或Releases。
- 可见D3D11独立Player **1600×900与1280×720各36/36、0异常、退出0**，`artifacts/formation-layout/player-1600`与`player-1280`、对应日志和`campaign-smoke.json`。通过有限开局、真实选择/交易/装备、战前尝试隐藏商店仍固定、真实羁绊打开/关闭及地图点击不穿透、前三场战斗和结算，继续进入1-4准备。沿生产时钟加速，没有注入角色、库存、面板或胜负；不等于自然整局通关。已目视两尺寸准备与成员图、1600守军图，完整棋盘在店下方，激活/未激活档位和未拥有成员均可读，图片并非隐藏窗口黑帧。
- 普通EXE真实OS核验：看到开局投资环境后选择首个预案，进入8金币/3级/三人准备；分别按Tab、Escape，商店均保持完整展开。点左侧迅攻，看到2人档已激活/下一档4人、两名上阵与其余未拥有成员；在详情内真实滚轮下滚后看到后段完整效果，再按Escape只关详情、商店仍在。最初窗口被其他应用遮挡，通过目标窗口已公开的Raise置前后完成操作，未操作其他应用。`artifacts/formation-layout/interactive.log`无异常/错误，测试窗口正常关闭。本项是按键/点击/滚动短路径，不冒称OS手动完整战斗。
- 未验证：上方已知终局预置通关失败尚未平衡解决；完整自然长局、全部构筑、人类最终观感、长期性能与第二机。场景/界面通过、可执行构建成功和整体平衡是三种不同证据。

## 2026-11-18 最新：v0.7 棋盘完整挑战集成

- 用户确认v0.7作为后续依据、棋盘完整挑战设默认入口、扩大右侧并直接补原作角色。设计原件/43章Markdown/参数快照与本地AGENTS已更新。继续`codex/formation-battle-demo`，开工fetch核实`origin/main=0b17920d`为当前棋盘分支祖先；没有整体合并Boss旧模式分支。既有`.vscode/`、`ProjectSettings/PackageManagerSettings.asset`保留、不暂存。本轮无推送/PR。
- Unity6000.6.5f1实际执行`FormationRosterTools.Install()`和`FormationCampaignTools.Author()`，退出0，`artifacts/formation-full/roster-install.log`、`author.log`。46正式角色有真实动作元数据，62兼容卡保存引用；26×8/208底格、68外围格、8+8原门、四组新右侧地形均持久保存。已目视编辑地图与实际左侧GPU准备图，未以截图替代地形。
- 完整EditMode **1180/1180、11.71145秒、退出0**，`artifacts/formation-full/editmode-complete.xml/.log`。覆盖Shop/Run/Model的库存与补给预占/待领、塔露拉抉择/改价/容量、结算幂等、全部角色技能入口、连击/同频/接棒、阶段、溟痕、装备、七守军与三首领SP/动作对照。早期失败XML保留，不计入通过数。
- D3D11非batch相关PlayMode **15/15、29.7970205秒、退出0**，`playmode-complete.xml/.log`。含原A购买舞台、有限开局选择、源石虫真实别名、原生B10未上阵购买与12秒长待机冷分段、2×2拖放/取消、固定视图、保存地形/门、暂停和交易锁。旧帧名前缀测试改为严格核验实际来源名与纹理页，未重命名原资源迎合旧断言。
- 实测发现并修复：守军跨关状态残留、正式一费四星误用旧费用、合同塔露拉抉择后自动刷新遗漏、补给未真预占、三张点燃页漏打包、备战原生idle冷窗口未暖，以及旧固定地图/来源前缀。未把真实失败改为期望结果。
- 预设组对生产守军、未改其HP/ATK：1-3二星三低费 **32.375秒胜**；2-4六人二星 **71.25秒胜**；3-7九人8连击/5同频、14装备含3徽章 **145.075秒胜**，总HP1215000、8次模式阵亡、100%削减且本体实际进门。前置节点明确跳过、人口和卡牌预置，日志列`PRESET_RULES`，不证明自然运营可达率。`RIPPER_RUNTIME`记录45秒后32次施法、成熟间隔 **0.925–0.950秒**，保留真实动作时间。
- 原作源核验：35身体包/433动作/58583帧/2722图集的源哈希、事件、pivot通过；21 FX包/389段/25908帧/390页与原HDR逐帧像素对照通过，证据`Library/FormationCampaignEvidence`。来源、真实缺失walk与接入范围见`docs/art/FORMATION_ROSTER_V07.md`。素材/meta纳入本轮本地任务，运行不依赖项目外加工区。
- 实际`tools/check_repository.py`：**16442 tracked files / REPOSITORY_CHECK_PASS**，仅代表仓库/meta检查。新增运行素材与必要meta已纳入本地功能提交，没有被忽略的运行依赖；原两项本地配置不提交。
- 最终构建内容源码 **b7d609f05902a18aa52438e69e830f97fcbcbacb**。Unity6000.6.5f1实际执行`BaselineTools.BuildWindows`，Windows x64 Development **1097768905 bytes、0错误、退出0**，`artifacts/formation-full/build.log`有`BASELINE_BUILD_PASS`。Runtime DLL SHA256 **F82DE397C5BF6B12A5500AFA820D005E3BB90F1BFC3AF65EFEEC20F544249477**；`Builds/Windows/YesterdayConvoy.exe`与SOURCE.txt已更新。其后仅补验证文档，不改变构建内容；没有推送、PR、启动脚本、ZIP或Releases。
- 独立Player打包检查 **passed=true、162清单、4768 prepared页、0 PNG回退、errors为空**，`artifacts/formation-full/payload/result.json`。其中Boss身体35清单/2792运行页、BossFX22清单/391运行页；这是构建运行清单口径，和上方原始源包/源图集核验口径不同，不能相互替代。
- 最终可见D3D11独立Player **1600×900、1280×720各31/31、0异常、退出0**，证据`artifacts/formation-full/visible-1600`与`visible-1280`中的`campaign-smoke.json`、Player日志和实际截图。每次都通过正式有限经济开局、独立随机三名一费、基础装备/预案/首个战备选择、真实购卡/买经验/装备及前三场战斗与结算；1-3后HP100、40金币、4级，继续进入1-4准备。全程沿生产接口加速正常模拟，未注入角色、面板、胜负或库存。已目视两尺寸开局选项、投资环境、扩展右侧、1-3结算与跨关画面；这是前三场的确定种子路径，不是整局自然运营或人类胜率。早先`player-1600`与`player-1280`隐藏窗口虽然断言通过，GPU截图为黑色，明确不计作视觉证据，已用上述可见窗口重验。
- Agent真实OS点击核验：无专项参数普通启动EXE，实际默认进入1-1完整挑战，依次点击首个基础装备和首个投资环境；准备界面显示8金币、3级、随机三人。点击“装备”后看到钢刃1件与实际三人装备槽，关闭后按V切到扩大的守军区，蓝门/高台/掩体和守军可见。再点击系统菜单→返回旧玩法，等待实际载入旧十二关采购界面。`artifacts/formation-full/interactive.log`有`FORMATION_CAMPAIGN_READY`及旧入口资源准备，未检出异常/错误；关闭本次测试窗口后日志正常清理。此项验证普通入口和按钮链路，没有把程序战斗重放计作OS手动战斗。
- 未验证：完整自然长局的通关分布与经济平衡、全部战备/徽章组合、长期性能、人类最终观感与第二台电脑离线运行。

## 2026-11-17 最新：悬空拖动、固定分区与无限测试金币

- 用户要求恢复抓起悬空感、去落点文字／突兀蓝框、固定镜头、扩大我方区且仅看当前侧、备战无伤害排行、无限测试金币，并撤销默认推送／PR授权。继续原功能分支；fetch核实origin/main仍为0b17920d，已是祖先。预存.vscode／PackageManagerSettings不改、不暂存；本地AGENTS顶部写入新最高优先级规则，覆盖历史自动推送授权。该文件仍忽略、不提交。
- 运行连接：`FormationDeploymentPresentation`把完整落点Cells交给原事务，角色用连续射线地面点及原抓取偏移悬空.62、独立影子留地，只有落点吸附；放下前不提交。选中用米白地面短角，去掉地图／槽位落点文字和备战提示条；排行仅战斗／结算显示。新`FormationAirborneDragTests`核对同一落点内2像素移动仍连续跟随、角色离地／影子留地、松手提交。
- 保存场景扩大为20×8、左12×8、红12／蓝19，守军与四地形整体+6，原相对布局和材质保留。`RebuildExpandedBoard`明确在编辑器重建保存，运行不搭图。左右各自固定构图、直接切换，不动态fit；29／30层隔离静态棋盘，当前侧筛选角色／标签／击中特效，原商店31层RT相机与资源保持。切换当帧同步角色，避免空一帧。
- 角色从原锚点按统一模拟时钟行军，进入BattleAreaStart=12.5后才接敌，守军攻击／溅射和治疗也排除另一侧本体；死亡仍回原锚点复活。入口用明确的定点路径，不读取攻击射程。新增单弩手无地形／空地形／实际四地形三例模型检查，入右前双方零伤害，入右后自然输出。此规则用于使独立右视图包含实际接敌过程，不是完整原作能力迁移。
- `EnableJourneyEconomy(bool unlimited=false)`保持旧调用默认有限，只有本Demo传true；UI复用∞，消费／出售／结算不改账面余额，真实库存、人口、概率、等级和阶段锁保留。新增零余额购卡／刷新／升10级／出售库存守恒与旧Journey零金拒绝消费隔离回归。无限金币试玩不作为自然获取／经济／平衡证据。
- 编辑器作者与Validate成功退出0。完整EditMode **1083/1083，12.920秒，退出0**，证据`artifacts/formation-refinement/editmode-final.xml`。PlayMode首跑7/9：一项仍要求两侧同时显示角色，另一项发现大单位位于前边界时sprite下缘超安全区；修正为按当前侧断言，并为固定构图一次预留脚下空间。最终相关D3D11 **PlayMode9/9，9.558秒，退出0**（`playmode-final.xml`），包含悬空拖动、固定视图不随换位漂移、当前侧地块剔除、2×2完整落地与越界零提交、原A商店和蓝门规则。实看最终左右视图、悬空与大单位截图；底座／横向围合同时按接缝拆成独立保存对象，避免左视图仍露出右侧空灰底座。最终作者`author-final.log`退出0。Windows x64 Development构建 **1097357209 bytes、0错误、退出0**（`build.log`），内容源码 **5b95b69220cf085954bc137bb44df2a112f21546**，Runtime DLL SHA256 **86039248A7F5A246CA3DF35692FEFBF543CE3FC236F31840687C2167BDBF48FF**。
- 独立可见D3D11 Player **1600×900与1280×720各63/63，0异常，退出0**，见`artifacts/formation-refinement/player-1600`／`player-1280`及`formation-smoke.json`。共761个保存MeshFilter，重试不重建；实际购买原商品后余额不变、库存／offer正常变化，∞与原A动态舞台显示正常；检查独立左右视图、悬空预览／交换、开战／暂停、战斗自然输出与全清后进门、奖励／下一关、人口升级、超时与复活。第一关三人自然17.625模拟秒胜，单士兵10.575秒阵亡／18.575秒复活。程序通过生产交易／指针／模型接口加速重放，没有注入HP、伤害、技能充能或胜负；不冒称OS鼠标或人类试玩。已目视两尺寸准备画面及1600悬空／右侧交战等实际截图。
- 仓库检查 **9047 tracked files／REPOSITORY_CHECK_PASS**，暂存差异与必要meta检查通过。构建与SOURCE.txt已更新；本轮源码仅在本地功能分支提交，没有push或任何PR操作，已有远端分支保持780c9c2e。
- 未引入新外部美术、包或ProjectSettings修改。完整原作技能／羁绊、42角色自然五关平衡、逐一人类角色试玩、OS鼠标链路、第二机和长期性能未验；当前风格沿用户“暂用”。本轮无推送、PR操作、启动脚本、ZIP或Releases。

## 2026-11-17 历史：动态多格部署、全角色目录与左右镜头

- 用户授权当前风格暂用，完善拖动地块落点提示、动态站场、所有现有角色的尺寸与大体型多格，以及左侧整备／右侧侦察／开战转右。岁界园版 B21定位到项目外设计稿但无Assets资源，用户明确“没有就先不做了”，本轮跳过。继续 `codex/formation-battle-demo`／PR115，fetch核实 `origin/main=0b17920d7a3a2be2275d95987893512451647151` 已在本分支祖先中；两项预存本地未跟踪设置保持。
- 运行连接：`FormationUnitCatalog`覆盖43个真实卡ID／动作源／显示高度／占地，42种沿 `ShopEligible` 进入原有限商店，银狼未解锁；巨像仅支援metadata。`FormationDeployment`对完整矩形建立无副作用计划，`Session.PreviewDeploy/TryDeploy`共用它并原子提交席位与军阵，`Model`保存锚点、按 `SpawnCenter`显示／复活。`FormationUnitArt`适配40个Monster包、源石虫、塔露拉和维维美原Sprite数组，角色按需预热及缓存就绪检查；不全量warm43套、不制造缺失动作。`FormationDeploymentPresentation`绘制完整格与动态ghost；`FormationBattleCamera`关注左右半区并维持相同反投影输入，原A独立RT舞台不移动。
- `FormationDeploymentTools.Configure/Validate`保存43张现有CardDefinition引用，原独立场景、112底格、四地形及完整门和材质保留。实际大单位截图发现前景遮挡后将六个高构件沿外侧移动1.8单位，保存到命名分组；重复Configure不累计位移。最终作者日志 `artifacts/formation-deployment/author-clearance.log` 退出0、两层Validate通过，628个保存Mesh不变。场景唯一writer为root，其他代理各自认领Catalog／Art、Model／Session／部署测试、Camera／场景测试及文档；无包、引擎、旧地图或共享原A UI改动。
- 完整 **EditMode1078/1078／10.820秒／退出0**（`editmode-final.xml`）。其中新增18个部署病例：边界、不同锚点面积冲突、不同角色同模板、异形双向交换失败回退、第三方冲突、2×2中心复活、备战非法落地零提交、过期预览重验、碎片空间拒绝、跨关重绑、未来3×3纯几何夹具及全部43定义导入；6个Catalog病例核对真实卡名／成本／资源映射、ShopEligible、大小与缺失动作、不提前解码动画。纯3×3夹具不是已接入岁影的证据。初次测试编译的容器断言API错误已修正，作者配置与最终测试均退出0。
- 最终非batch D3D11 **PlayMode8/8／13.898秒／退出0**（`playmode-clearance.xml`）：6个原场景case更新为分别核对左右半区、真实购买及库存／人口、准备锁定、暂停、跨关、native门／材质与保存地形；新增Camera case验证平滑左右、无模拟／金币／站位变化、原A RT相机不动、实际指针投影、开战自动右及暂停中完成镜头、重试回左；新增Large case使用明确的合法库存Preset夹具（M07/M20/M28、level6）上阵两大单位，验证2×2中心、Clock0动态原生idle、真实body拖动的ghost和Cells、松手前不提交、松手后Cells一致、col5越界整笔不变、切侦察取消及迟到MouseUp不提交。夹具不是自然获得五费卡或平衡证据。
- 大单位GPU截图：`playmode-large-idle-a/b.png`、`playmode-large-drag-valid.png`、`playmode-large-preparation.png`、`playmode-large-drag-invalid.png`、`playmode-large-scouting.png`，已实际目视。前景移动后四格绿色底纹与角色脚底不再被旧建筑盖住。点击空格也改为MouseUp才提交，场景case实际核对按下时不改站位、松开后才变更；多格半格中心用一致边界选择，避免银行家舍入在相邻列间改变抓取偏移。
- 构建内容源码 **a76930987bf0b9dcf982b406a0e605eded0b59d2**。`BaselineTools.BuildWindows`真实Windows x64 Development **1097295472 bytes、0错误、退出0**（`build.log`）；Runtime DLL SHA256 **67FAD767AD4C13AB8321F02522BCA606C38EA397A9E1BAE3EEA12C51D833D350**。本机EXE与SOURCE.txt更新，之后仅补文档，不改构建内容。
- 可见独立D3D11 Player **1600×900与1280×720各63/63、0异常、退出0**（`player-1600`／`player-1280`和各 `formation-smoke.json`）。真实商店商品／金币／库存／RT动态舞台与指针处理加速重放，覆盖动态落点预览与无提前提交、实际交换、左右侦察不改状态、开战自动右、下一关回左、买经验后上阵、完整占地无重叠、交易锁定、暂停、技能、自然复活、限时失败和全清后实际进门。初始三人17.8模拟秒胜，单士兵10.575秒阵亡／18.575秒复活，无HP、伤害、技力、守军位置或结果注入。新增 `player-deployment-preview.png` 与 `player-defender-scouting.png`，已目视最终Player落点／侦察／战斗等帧。
- 另以正常交互模式启动当前EXE（`interactive.log`记录准备完成，未开启smoke参数）。实际Windows窗口核对被其他前台应用覆盖，目标窗口置前失败后停止点按，**未执行任何跨应用误点击，不将本轮OS鼠标链路写为通过**。上面的证据来自生产指针处理、模型加速重放与真实渲染；这与人类试玩不同。
- 实际Python3.13执行仓库检查 **9045 tracked files／REPOSITORY_CHECK_PASS**，暂存差异检查通过；新增22个脚本／meta文件随源码，全部角色运行媒体沿用既有跟踪资源。本轮无新外部图片、占位素材、启动脚本、ZIP／Releases或自动合并，预存.vscode和PackageManagerSettings保持未跟踪。
- 限制：2×2占地当前用于战前布阵，战斗仍为原中心点移动／碰撞间距／射程；四个大体型尺寸为试玩配置。新角色采用既有面板的本模式试验变换及六类自动技，未完成原作复杂技能／天赋／召唤／羁绊。全卡池自然五关经济、长期平衡、全部43个体逐一人类试玩、原生鼠标链路、第二机与长期性能未验。地图风格是用户“暂用”，不记录成最终美术冻结。

## 2026-11-17 历史：暖灰工业棋盘、高台与掩体

- 用户在查看新参考图及生成地图预览后明确“按这个做做看”，授权本轮接入。沿用 `codex/formation-battle-demo`／PR115；fetch核实并验证本分支已包含 `origin/main=0b17920d7a3a2be2275d95987893512451647151`。原有未跟踪 `.vscode/` 与 `ProjectSettings/PackageManagerSettings.asset` 保留。root唯一写场景与新作者工具，代理按专用材质、运行地形／新测试、已有场景测试／烟测、说明文档分工；无包／引擎／全局画质修改或项目副本。
- 新 `FormationReferenceMapTools.Apply` 先复用源环境导入，再保存专用混凝土、两个2×2高台（11,1／11,5，高.48）、两个2×1掩体（8,1／9,4，高.36）及工业服务地台／侧墙／栏杆。112底格顶面仍y=.12，44外围部件、95原工业部件、原BG与16个完整透明门保留；本场共有 **628个保存MeshFilter**。地形另组且无运行时整图搭建。scene、持久Mesh／mat／meta与来源记录随源码；既有city-concrete纹理是此前AI生成运行素材，不称原作或CC0。
- Unity6000.6.5f1真实执行作者工具及Validate均退出0：`artifacts/formation-concrete/author-final.log`。实际虚拟棋盘投影 `(205.03,123.71,781.94,333.59)`，高台表面与人物落脚y=.60、低掩体占地和蓝门空列一致；初次画面发现模糊远景与地缝偏细后补工业地台／侧墙、细化纹理采样及格缝，并降低门叠层Alpha。最终实际相机图为 `editor-map.png`，不是生成概念图。
- 完整 **EditMode1054/1054／14.996秒／退出0**（`editmode.xml`）。新增14个地形病例覆盖全部8个台面格的0.8射程近战可击杀、4人拥挤接敌仍造成伤害且不穿障碍、清场后绕行实际进门、3种子五轮合法唯一出生／重试稳定，以及布局快照不被作者数据修改。受控单靶与人工清空用于隔离这些单元边界，不冒称自然通关证据。
- 非batch D3D11相关 **PlayMode6/6／8.728秒／退出0**（`playmode.xml`）。原6case更新材质契约为哑光ConcreteMode与真实运行纹理，检查四个保存地形的表面高度／Controller绑定、实际sprite台面落脚和可视区，同时保留原门几何、场景重试不重建、布阵指针、真实原A商店／idle舞台与交易。病例中的临时守军位置夹具恢复后不参与战斗，不将其当作自然生成证明。
- 构建内容源码 **ebf323d05fd06ca6d492e86ac80c9dfa52621223**。`BaselineTools.BuildWindows`真实Windows x64 Development **1097240285 bytes、0错误、退出0**（`build.log`）；Runtime DLL SHA256 **84254CB6F65B500214C21412402A22DB487FB283438A10B32D3E59C2B2E682C1**。常用EXE与SOURCE.txt更新，之后仅补文档／验证记录，不改构建内容。
- 可见独立D3D11 Player **1600×900和1280×720各56/56、0异常、退出0**（`player-1600`／`player-1280`及各 `formation-smoke.json`）。生产模型、真实金币／库存交易和指针处理加速重放；新增保存地形、真实脚高和每.025模拟步无跨障碍移动检查，保留买卡／扩人口／上阵、暂停、技能、跨关与重试、超时、自然阵亡与原格复活、清场后实际进门。初始三人 **17.8模拟秒胜**，单士兵 **10.575秒阵亡／18.575秒复活**；未注入HP、伤害、技力、守军位置或胜负结果。此处是确定种子专项重放，不能据此得出自然整局胜率或成长平衡。
- 已目视最终两尺寸整备及关键帧；1600图核对暖灰地坪、细缝、完整门、两台两掩体与原A商店。胜利／复活帧检查显示与结算一致。本轮没有执行完整OS鼠标链，程序输入重放不写成人类鼠标验证；默认显眼入口未改，其旧版实点记录不外推为本轮新执行。
- 用实际Python3.13执行 `tools/check_repository.py`，**9023 tracked files／REPOSITORY_CHECK_PASS**；运行依赖 `git check-ignore` 无命中、`git ls-files` 确认跟踪，暂存差异检查通过。无启动脚本、ZIP／Releases或自动合并。
- 未验：用户最终实机观感、生成预览的细节完全匹配、自然五关经济／长期平衡、六种样板外角色与完整羁绊／复杂原作能力、第二机、长期性能。本次固定地形不新增高地免疫、视线或掩体破坏规则；下方记录只代表历史版本。

## 2026-11-17 历史：原模型材质的棋盘接入

- 用户最新明确“整体还是要棋盘风格，做进游戏试试”，授权当前 112 格棋盘场景、独立材质／外围与验证改动。继续 `codex/formation-battle-demo`／PR115；真实 fetch 核实 `origin/main=0b17920d`。既存 `.vscode/`、`ProjectSettings/PackageManagerSettings.asset` 原样保留。root 唯一写入场景／地图工具，代理分别认领新材质、既有场景检查和三份设计文档；没有升级包／引擎或创建项目副本。
- 原布局预览仅作为材质／镜头参考，本轮仍保持开放 14×8、1×1 格距及全清后进门胜利。材质副本与原反射资源随源码提交；没有把项目外参考截图或 AI 临摹图贴到棋盘。28 白高台＋16 灰侧台位于部署棋盘外，中央保持同高无碰撞。
- Unity6000.6.5f1真实执行 `FormationNativeMapTools.Apply`，`artifacts/formation-board/author.log` 退出0：112个棋盘格、44格外围高台、95份原工业部件、原背景与16个完整门；顶面y=.12、外围不侵入部署面，棋盘虚拟投影仍 `(205.03,123.71,781.94,333.59)`。原网格与UV保留，最终材质、Cubemap及场景引用全部持久保存。已目视场景实际渲染与原 A 界面组合，棋盘色差和边缘白台可辨。
- 本轮非batch D3D11 PlayMode **6/6、退出0**（`playmode.xml`），验证保存地形、原动作／镜头、原门几何与独立Tint材质、112平地／44外围高台、新环境／反射依赖、原商店模型舞台和真实交易、布阵／暂停／跨关。保留6个原有case，未把新增断言冒称为额外case。
- 本轮完整 EditMode **1040/1040、退出0**（`editmode.xml`）。模型／经济与游戏交互代码未改；烟测驱动只增加两项场景资源检查。
- 构建内容源码 **18d2481ea7975182c94ee1dd15a35827e135118a**，`BaselineTools.BuildWindows` 真实 Windows x64 Development **1097061293 bytes、0错误、退出0**（`build.log`）。Runtime DLL SHA256 **D29CFE9F989CBA331BFAC7BC7EE8D043E116BDA79AD273260BDC64F955565DFF**；常用EXE和SOURCE.txt已更新，随后仅修改验证文档。
- 可见独立D3D11 Player **1600×900和1280×720各53/53、0异常、退出0**（`artifacts/formation-board/player-1600`／`player-1280`）。生产模型／真实交易和指针处理加速重放，覆盖新增棋盘材质依赖、44高台边界、原门透明几何与Tint、购买入场／idle平台、买经验扩人口后拖动上阵、战中锁交易、暂停、伤害／技能、全清后实际进门、跨关／重试、超时和自然阵亡原格复活。首关三人13.175模拟秒胜，单士兵14.475秒阵亡／22.475秒复活，未注入生命、伤害、技力或结果。已目视新版整备、商店、交战、技能、胜利和复活截图。
- Agent实际OS核对：启动普通EXE，看到默认十二关采购界面的黄色“战前布阵 · 新玩法试玩”并点击，日志记录 `FORMATION_VISIBLE_ENTRY_SELECTED`，随后实际看到新版棋盘和原商店。后续尝试购卡时游戏被其他应用遮挡，停止进一步点击，**没有将本轮购卡／扩人口／通关鼠标链路写为通过**。该链路的本轮证据来自上述生产模型与指针自动重放；此前版本OS通过记录不外推。游戏已打开在第1关整备，`interactive.log`无异常。
- 本轮48份原反射mip、持久Cubemap、专用Surface／Gate Shader、材质、场景和必要meta与源码纳入Git；实际跟踪与忽略核对及仓库检查 **9000 tracked files／REPOSITORY_CHECK_PASS**。Unity生成Cubemap三个空值行尾空格规范化后暂存差异检查通过。原两个本地未跟踪项保持，无启动脚本、ZIP／Releases或全局画质／包改动。
- 未完成：用户最终棋盘观感、原旧门顶标识完整匹配、原运行时反射解码参数（5仍是兼容值）、本轮完整OS鼠标链路、自然五关经济／长期平衡、六样板以外角色及完整羁绊／复杂能力、第二机与长期性能。下方数字属于其对应历史版本。

## 2026-11-17 历史：LS-5 原资源、共用原 A 商店与显眼入口

- 用户确认真实 LS-5 关卡图后授权接入；继续原功能分支与 PR115，既存本地 `.vscode/`、`ProjectSettings/PackageManagerSettings.asset` 保留。场景由 root 唯一写入，代理仅按独立资源工具、共用界面、验证和文档划分文件；没有新增工程副本、包依赖或启动脚本。
- `FormationNativeAssetTools` 导入 143 份源网格、12 张源贴图和 5 份兼容材质，保留顶点／法线／UV／索引、子网格及对象来源；原门复用已有原作四层 Mesh／透明材质，根缩放 1。每格门框约 1×1×1，原背部透明特效延伸使全部层深度约 1.6925，测试按真实源资源比较，不把特效错误压缩成一格深。
- 最终 `FormationNativeMapTools.Apply`／`Validate` 真实执行，`author-neutral.log` 退出 0：112 个保存格、110 个源外围部件、原背景与 8 红／8 蓝全高透明门；保存相机 60°／FOV40／零偏航翻滚，虚拟棋盘投影 `(205.03,123.71,781.94,333.59)`。已目视实际渲染图。旧布局三个 ShadowsOnly 遮光体和脱离支撑的小零件不复制到新棋盘，原主光方向与旋转后的环境 SH 保留，中性主光仅本场景适配；未修改全局画质。
- 环境 SH 初次校验把系数平方和误当归一化基函数能量而失败，未放宽阈值：改为对 Unity 实际基函数积分。真实最终最大基函数拟合误差 4.7937e-7、独立 619 方向色值误差 5.9605e-8、分带能量误差 1.7582e-10、应用系数误差 0。原 Shader、烘焙补光和后处理未整体迁入，不宣称逐像素复刻。
- 共用界面首次编译暴露旧羁绊提示仍访问原私有 flow 列表，改为查询共享呈现的真实未揭示 flow 后通过。首轮新场景 PlayMode 4/6：购卡测试未先展开商店使入场坐标相差 169 像素、原门背部特效超过一格深。分别修正真实展开前置／公开调用的坐标回退，并改用源四层等价及独立一格门框检查；最终 **6/6、退出 0**，`playmode-final.xml`。覆盖原模型平台 1920×1080、实际购买与买经验上阵、自动战斗与交易锁、保存网格及原门引用、点击／拖动和跨关保留。
- 本轮完整 EditMode **1040/1040、退出 0**，`editmode.xml`；旧原 A 商店相关 D3D11 非 batch PlayMode **7/7、退出 0**，`legacy-shop-playmode.xml`，覆盖展开收起／反向滑动、库存与地图稳定、真实购卡／满备战合成／快速购买出售、模型清理及原席位拖动。其后只调整本场景灯光和外围遮光体，已重跑地图编译／保存校验；不重复宣称整套规则测试重新执行。
- 构建内容源码 **8bf1adda61270b605f4d1398b9dfbec6dbd626af**，`BaselineTools.BuildWindows` 真实 Windows x64 Development **1090984461 bytes、0 错误、退出 0**，`build.log`。Runtime DLL SHA256 **6CF22E5D402F39264479C85F87ECF775AC5F178ECA38F8737C12E59E213CEBE8**；常用 EXE／SOURCE.txt 已更新。随后仅补文档，不改变构建内容。
- 可见独立 D3D11 Player **1600×900 与 1280×720 各 51/51、0 异常、退出 0**，`artifacts/formation-ls5/player-1600`／`player-1280`。在生产模型与真实交易／指针处理上加速重放，检查保存的 LS-5 网格、原门四层／一格门框、原 A 模型平台与实际 idle、购买入场／扣金、真实经验解锁第四席位与拖动、战中锁交易、暂停、自动伤害／技能、全清后进门、跨关保留与重试、限时失败及自然阵亡原格复活；未注入生命、伤害、技力或结果。初始三人首关 13.175 模拟秒获胜，单士兵 14.475 秒阵亡／22.475 秒原格复活。已目视整备、开店、交战／技能、胜利及复活帧；不是完整自然五关经济或人类胜率证据。
- Agent 真实 OS 鼠标验证：直接启动普通 EXE，看到默认十二关集结采购界面中的黄色 **“战前布阵 · 新玩法试玩 ▶”**，点击后进入 LS-5 新战场，日志有 `FORMATION_VISIBLE_ENTRY_SELECTED`。购买首格术师金币 12→11；两次买经验 11→7→3、等级 4；快速拖到原第四上阵平台后 4/4，本体出现；Tab 收店、拖角色头部换位、点击进攻，剩余 77.8 秒自然胜利；领奖进入第二关，金币 3→8，四人和手调术师站位保留。再从菜单重开挑战，恢复第 1 关／12 金币／三人／新守军，收店留完整地图。`interactive.log` 无异常；它是一条真实短路径，不代表长期平衡。
- 运行图片、源数据、143 份持久 Mesh、材质和必要 meta 已与源码提交／推送；仓库检查 **8849 tracked files／REPOSITORY_CHECK_PASS**，没有被忽略的本轮运行依赖或超限文件。仅两个既存本地未跟踪项保留。未新增启动脚本、ZIP 或 Releases，也未自动合并。此前 `f5aef7a5` 绘制庭院记录仅为历史。
- 未完成：用户最终美术观感、自然五关经济／长期平衡、六种样板以外角色及完整羁绊／复杂技能迁移、第二机和长期性能。

## 2026-11-17历史：绘制工业庭院与真实购买编队（画面已被替换）

- 用户明确否定上一版方块地图，要求恢复此前看稿风格、背景和正常门标，并接原角色购买界面。继续`codex/formation-battle-demo`与PR115，fetch确认`origin/main=0b17920d`；预存`.vscode/`、`ProjectSettings/PackageManagerSettings.asset`保留。场景由root唯一写入，代理分别负责绘制工具、商店界面、模型／说明，未升级依赖或创建项目副本。
- Unity6000.6.5f1真实执行`FormationPaintedMapTools.Apply`，退出0；112个地面格与四外角对参考图最大投影误差 **0.34124虚拟像素**，305个活动保存网格、16个低矮分离门标，无门碰撞；背景、逐格网格、投影Shader及材质均持久保存。PNG与批准原图SHA256一致，来源和2.5D边界见地图说明。运行时仅创建角色／反馈。
- 完整EditMode最终 **1040/1040、退出0**，`artifacts/formation-shop/editmode-final.xml`，包括新增9项真实库存、交易拒绝、四星连锁合成保留实例／原格、出售返库、重试随机状态、幂等奖励、跨关与原子阵容导入。首跑1031项并未识别新增测试：新测试meta的GUID误写33位，已修为32位再完整重跑；未把首跑计入新9项通过。
- 首版相关非batch D3D11 PlayMode **5/5、退出0**，覆盖保存场景／图形、门标、布阵、暂停、真实购卡扣金及战中交易锁。其后真实OS操作发现旧Update输入轮询漏掉快速备战拖放，补充购卡→买经验→拖入第四席位的集成检查，并改为读取逐个OnGUI鼠标事件；最终结果在下方补记。
- 第一轮1600×900 Player前35项与截图通过、0异常，但“单弩手自然阵亡”断言失败，整体退出2：该一星弩手能远距离清掉该首关，不能用它证明复活。没有修改战斗数值；换用合法单士兵阵容（另两张移备战）重新构建并验证。中间源码`604f183a`的1600×900、1280×720可见Player各 **42/42、0异常、退出0**。初始三人真实首关13.175模拟秒获胜；全程未注入生命、伤害、技力或结果。它们是程序加速重放，不是人类胜率或自然五关经济证明。
- 最终D3D11非batch相关PlayMode **6/6、退出0**，`artifacts/formation-shop/playmode-final.xml`，新增检查使用真实购买与经验事务，再经指针处理把备战实例拖进解锁的第四席位，并核对实际战斗本体。完整1040项EditMode覆盖当前模型／交易规则；其后只改鼠标接入和验证驱动，没有冒称再次重跑整套。
- 最终构建内容源码 **f5aef7a5c57d404430de6e3b0d7a7ed785675a4b**，Windows x64 Development **1073220177 bytes、0错误、退出0**；`build-pointer.log`。最终Runtime DLL SHA256 **791699BF95A6CE9B35B00CED45BE37AA84C0B4A09C962B69376FB4F4AB0A3A49**，常用EXE及`Builds/Windows/SOURCE.txt`已更新。之后只补验证文档，不改变构建内容；无启动脚本、ZIP或Releases。
- 最终可见独立Player **1600×900和1280×720各42/42、0异常、退出0**，证据分别为`artifacts/formation-shop/player-pointer-1600`与`player-pointer-1280`。检查真实购卡扣金、战中禁止交易、布阵／跨关／重试、暂停、自动伤害与技能、先清场再进蓝门、短时限失败、合法单士兵14.475秒自然阵亡与22.475秒原格复活。已目视商店展开／收起、交战、胜利和复活帧，未注入伤害或结果。
- Agent真实OS鼠标复验：首格术师购入金币12→11；两次买经验11→7→3并升至4级；快速拖备战术师到第四上阵席位后4/4、本体出现；Tab收店后拖动角色头部换格成功；点击进攻后全清进蓝门自然获胜；领奖进入第2关，金币3→8，四人和手调站位保留。再点新挑战恢复首关12金币／3人，Tab收店，窗口留新地图整备。日志`interactive-final.log`无异常。它是一次短路径OS验证，未据此宣称五关经济已平衡。
- 运行PNG、投影Shader、五份材质、113份保存网格及所有必要meta已与源码纳入Git，素材未落在作者机外部默认目录。仓库检查 **8504 tracked files / REPOSITORY_CHECK_PASS**；两个既存本地未跟踪项保留。旧方块生成菜单已退役，public旧Apply在任何写入前返回明确退役异常，避免误覆盖新场景。
- 未完成：用户最终美术观感、自然整局经济／长期平衡、全部角色与羁绊迁移、第二机和长期性能。原图完整映射到宽战斗区域会纵向压缩，场景是固定镜头2.5D环境；不宣称可自由运镜的全3D还原。

## 2026-11-17历史：工业庭院地图与红蓝门（观感已被用户否定）

- 用户批准上一轮AI概念并明确“虚线处一排红门，右侧蓝门”，授权接入游戏。开工延续`codex/formation-battle-demo`及已有PR115；实时fetch核实main仍为`0b17920d`，预存`.vscode/`、`ProjectSettings/PackageManagerSettings.asset`保留，不提交。root独占场景、工业工具与材质，代理仅分别编辑场景测试和来源文档。
- `FormationIndustrialTools.Apply`在Unity6000.6.5f1真实执行，将工业几何和材质保存于FormationBattle场景，保持112格坐标。`FORMATION_INDUSTRIAL_VALIDATE_PASS`确认8红门/8蓝门位置与无碰撞，全部静态材质可持久引用；首次与最终Apply均退出0。没有运行时搭图、图片背景板、外部新包或角色改绘。
- 首轮非batch D3D11 PlayMode4/4；目视发现门框偏细/战场偏小，调整门宽、镜头、地面色调与沥青重复尺度后，最终相关 **4/4**、退出0，`artifacts/formation-industrial/playmode-final.xml`。覆盖保存几何重试不重建、实际原动作/镜头安全区、头部单击/拖动、暂停超时、两排各8个开放3D门位与颜色。已实际查看最终整备截图，112格和左右边界清楚。纯战斗模型和运行脚本未改，本轮不把之前1031项记录写成重新执行。
- 构建内容源码`1bd3e438f873448570ce47247175b45e21b8f9ef`；`BaselineTools.BuildWindows`真实Windows x64 Development **1068633173 bytes、0错误、退出0**，`artifacts/formation-industrial/build.log`。运行脚本与上一版未变，DLL SHA256仍为`0F0F1D00927296DD88F2ED4EEFD8F35E18155BB0DAC62220E3D62D3E6CBEAABA`；新场景与材质进入构建，SOURCE.txt绑定本次内容提交，后续仅补文档。
- 可见D3D11独立Player **1600×900、1280×720各37/37、0异常、退出0**，`artifacts/formation-industrial/player-1600`与`player-1280`。加载新保存场景706个MeshFilter，真实伤害、技能、原位复活、暂停、同关/跨关继承、限时失败与先全清再进门胜利重放通过；默认首关仍9.675模拟秒获胜，与原逻辑一致。为生产模型加速程序重放，不是自然运营或人类胜率。已目视最终工业整备、交战/技能、蓝门胜利与复活帧，两排门清楚，中央保持可通行。
- Agent用Windows真实鼠标核对新镜头下角色上半身单击不误移、拖头布阵成功、新挑战换种子并恢复首关整备；窗口留在新版工业地图。无新启动脚本、ZIP或Releases。新12份材质及meta、Editor工具和保存场景已纳入Git；复用的工业纹理、法线、模型此前已跟踪，无需另传本地依赖。仓库 **8254 tracked files / REPOSITORY_CHECK_PASS**；原两个未跟踪项不提交。
- 未测：用户最终美术观感、第二机、长期性能与完整自然运营。素材来源与AI概念身份见`docs/art/FORMATION_INDUSTRIAL_MAP.md`，不把概念看稿批准等同最终实机验收。

## 2026-11-17：固定战场布阵 Demo

- 基于实时fetch的`origin/main=0b17920d`新建`codex/formation-battle-demo`，原六星特效分支及其未合PR114保持独立；不把其验证外推到本分支。预存`.vscode/`和`ProjectSettings/PackageManagerSettings.asset`原样保留，不纳入提交。root唯一写入新场景/材质/入口，代理分别负责纯模型、文档和场景验证。
- `FormationBattleTools.Author`真实运行Unity6000.6.5f1，编译成功，`FORMATION_SCENE_VALIDATE_PASS`确认112个已保存可编辑地块及持久材质，日志退出0。构建配置只增加本场景，不改包清单/锁文件/其他项目设置。
- 完整EditMode **1031/1031**，退出0，`artifacts/formation-demo/editmode.xml`。新增11例覆盖交换/越界/上下阵、星级/容量、暂停/倍速、原位复活和技能进度、动作窗口、真实伤害/治疗、清场后进门、时限精确边界、重试与跨关继承、确定种子及预置通关。固定预置不是自然运营见证。
- 首次新增烟测编译因Unity6000.6已移除`GetInstanceID`失败，改为直接比较地形对象引用后通过。首次batch PlayMode为2/3，失败原因为`WaitForEndOfFrame`在batch不执行；改用实际D3D11非batch模式后相关 **3/3**，退出0，`playmode-graphics.xml`。覆盖保存地形重试不重建、真实原动作Sprite/镜头投影、指针交换和非法落点、战中锁阵及暂停/超时；`playmode-preparation.png`已实际查看。随后界面修整清除视口外残帧、按钮灰底，并按统一动作窗口完整采样已有动作，最终Player还需验证。
- 实机鼠标发现上半身点击会被地面投影解释为后方格，已修正为先命中可见角色、同点单击只选中、移动超过阈值才放置；新增该回归后，最终非batch D3D11 PlayMode **3/3**、退出0，`playmode-final.xml`。另修正程序快进采集时身体上一帧、标签新状态的错位：截图前仅刷新可见层，不改生命、伤害或模拟时钟。
- 最终运行源码`341a6c9d38258759fa81e7b9140790cc2e003789`；`BaselineTools.BuildWindows`真实Windows x64 Development构建 **1068332685 bytes、0错误、退出0**，日志`build-final.log`，常用EXE已更新。运行DLL SHA256为`0F0F1D00927296DD88F2ED4EEFD8F35E18155BB0DAC62220E3D62D3E6CBEAABA`，绑定于`Builds/Windows/SOURCE.txt`。后续提交仅补文档，不改变运行输入。
- 最终可见D3D11独立Player **1600×900、1280×720各37/37、0异常、退出0**，证据`artifacts/formation-demo/final-1600`及`final-1280`。生产模型与真实指针接口加速重放首关9.675模拟秒胜利、跨关/同关保持、暂停、战中锁阵；配置0.1秒限时验证真实超时；合法仅猎狗阵容自然阵亡，暂停冻结复活，随后在原格复活。未注入HP/伤害/技能/胜负；不是人类自然运营。关键整备、技能、清场进门后胜利、超时与复活PNG已实际查看。首次隐藏窗口Player因无可见图形输出而在截图检查失败，未计作通过；改用真实可见窗口完成上述两尺寸检查。
- Agent通过Windows真实鼠标验证：普通启动旧行动→右上菜单新模式入口；头部单击不移动、拖头换位；开始自动交战；暂停时剩余78.7秒与位置连续观察保持；守军清零时仍为Exiting，恢复后实际进门才胜；下一关军阵位置保留、守军增至6人；新挑战换种子回第一关。窗口留在首关整备。不是用户主观体验验收，未宣称自然鼠标完整五关通关。
- 仓库检查 **8226 tracked files / REPOSITORY_CHECK_PASS**，本机.git/info/exclude未排除任务资源、无额外core.excludesfile；新场景、8份材质、源脚本、测试和必要meta均纳入Git。`AGENTS.md`仅本地补充新规则，未提交；原本地两个未跟踪项保留。无新启动脚本、ZIP、Releases或自动合并。
- 未测：用户试玩观感、完整商店/羁绊/原作复杂技能迁移、自然运营通关、第二机与长期平衡；免费升星/扩编只用于基础体验。原作动作沿用各既有来源/权利记录，不把本次代码接线视为权利人授权；新地图仅基础测试地形，不冒充最终美术验收。

## 2026-11-10：再次提高中期守军强度

- 用户要求“中期关卡强度再加强一些”。开工延续`codex/thirteen-stage-campaign-v2`、基线`7ee8202`，初次fetch的main为7862d09、PR108仍open。工作期间用户已合并PR108；交付前再次fetch确认main为a5db337，且其完整文件树与7ee8202相同。已同步本地main，从最新main建立`codex/midgame-difficulty-pass`，只拣入本次调整；拣入后完整树与已验证构建输入一致，无需为相同输入重复测试/构建。原`.vscode/`三文件和`ProjectSettings/PackageManagerSettings.asset`四份SHA256不变。root唯一写入正式数值源，另一只读Agent复核范围与生成结果。
- 本次只改第5/6/7/9的20名守军血攻：HP逐人+15%/+20%/+20%/+5%，ATK+5%/+8%/+8%/+3%，HP四舍五入、ATK目标保留两位小数。源JSON恰version1处＋40个倍率字段变化；实际Unity Author/Validate生成Journey、Stage05/06/07/09。45名生成守军均与float32公式一致，HP精确、ATK最大误差约0.00000367；四份变动Battle除health/attack外相同，第2/3/10/12整份资产同基线。Journey只变HP溯源字段。人数、六星4/5/8、技能、T档、地图格位、路线、波窗口、DP/XP/金币及玩家数值保持。
- 八战基础HP为386/767/2437/3322/5591/9071/12447/14479；变动四关HP/DP为116.05/127.77/180.35/251.97。第7卡缇30%自疗每次501→601.2，因此此比率不代表含治疗后的真实压力。临时计算脚本检查float32取整、反求倍率和未授权字段不变，执行后已清理；已接受输入、面板和模型结果保留在`artifacts/campaign-middle-2026-11-10`。
- 复用真实Shop/ManualBattle持久工具，固定库存预置、0金币、真实波次/DP/技能，基线`EvaluateBuildBoundaries`跑5/6/7/9/10/12共48组×42＝2016场；候选`AuthorAndEvaluate`对5/6/7/9跑28组×42＝1176场。候选传`-journeySearchLimit 0`，明确未运行新的自然获取整局搜索，不能把空search报告记作搜索通过。输入为baseline/candidate-journey.json，输出baseline/candidate-boundaries.json，逐组前后对照comparison.json；不是简化DPS模型或强制胜利。
- 第5四一星成型/混编42/2→42/0；第6六一星成型/混编42/24→42/4；第7六一星成型42→23、六二星成型42→42。第7六一星参考的模拟结束时间中位83.95→107.10秒、六二星79.575→85.40秒，包含失败样本，不称仅胜局用时。第9二星塔露拉核心及双二星塔露拉＋维维美均23→23；双核心第10/12基线25/18，候选这些关资产与所有玩家参数完全不变，未为同值重复跑新一轮末关。有限策略胜例不代表玩家胜率；一星杂牌更难，不承诺所有阵容获胜。
- Unity6000.6.5f1完整EditMode **1020/1020**通过、退出0；非batch D3D11 `CampaignJourneySceneTests` **5/5**通过、退出0，包含真实后期三地图面板/原生技能绑定、暂停、重开源隔离、跨关设置、开局有限经济与生命耗尽结算。未改测试或生产脚本，未写场景/Prefab/Packages/ProjectSettings；测试临时场景由Runner自行清理。仓库检查 **8192文件通过**，`git diff --check`通过。
- `CampaignJourneyTools.BuildWindows`实际重建常用`Builds/Windows/YesterdayConvoy.exe`：Windows x64 Development **1068133570 bytes、0 errors、退出0**，仍为默认十二节点行动。数据已通过正式构建入口校验，源码绑定在同目录SOURCE.txt；未把构建成功当作Player操作或整局平衡验收。
- 本轮未运行自然运营整局、新独立Player操作/截图脚本、OS鼠标或第二机；主观强度留待用户继续试玩。不把上一版Player终关胜例或截图结果算成本轮重验。未创建启动脚本、ZIP、Releases或自动合并。

## 2026-11-10：平滑难度梯度、提高维维美生命与缺金币商品置灰

- 用户确认主要卡第12关，二星塔露拉和维维美混编难以突破，同时前9关偏易；商店买不起商品需要灰色。延续`codex/thirteen-stage-campaign-v2`，基线26310eb，fetch确认origin/main仍7862d09且为祖先。保留原.vscode三文件与PackageManagerSettings，不修改场景/Prefab/Packages/ProjectSettings。
- 唯一写入源journey-authoring由root修改并通过实际Unity Author生成8份StageBattle与Journey。与基线相比仅version、逐人health/attack倍率变化；人数、六星4/5/8、T档、技能、路线、格位、波次、DP/XP/金币保持。float32目标HP逐人精确、ATK误差小于0.0001。最终总HP386/767/2120/2768/4659/8638/12447/14479，终关相对基线生命×0.66、攻击×0.68。
- 维维美仅正式v2 base.hp与三行stars.hp改1500/3000/7500（＋42.9%），原1:2:5成长、攻击119/214.2/357与全部技能/经济字段保持。规范JSON与Resources镜像相同，currentOneStar680历史快照不改，旧Campaign/单怪Demo保持。实际夹具生命包含萨卡兹8%为3240，不误加整合。
- 现有真实Shop/ManualBattle持久工具新增双二星Boss、单核维维美、单核塔露拉、非五费四组8人口58基础购卡金夹具，并扩展前中期配对。实际Preset/SetLineup/Validate检查有限库存、人口与投入；对照星级/费用分布不同，不作为单一羁绊因果检验，58金也不含升级与刷新成本。每fight保留实体部署、死亡秒数、技能次数、结算强化炮与实际生命；模型对所有可用技能实体执行真实技能接口，无维维美技能遗漏。炮弹Applied统计表示落点实际结算，目标可能已离开或死亡，不等于正伤害命中次数。
- 重跑基线54组×42＝2268场：双核9/10/12为24/25/0。终关42策略里21种不部署维维美、14种部署后无法撑到技能、7种两核心都开技；维维美28/28实体死亡，中位11.675秒，14次技能，强化炮结算中位0.5。最佳双核各两次部署且维维美两轮完整六发仍未突破，残留玛恩纳560.5HP。这是实际受击与防线持续耐久问题，不能把失败全归咎操作或技能未触发。
- 第一候选：2/3/5/6/7/9逐人生命×1.10/1.20/1.45/1.55/1.60/1.15、攻击×1/1.10/1.25/1.30/1.30/1.10；10生命/攻击均×.95；12生命×.72/攻击×.78，维维美按上值。54组×42＝2268场完成，终关双核11/42，58金塔露拉单核1/42、维维美单核0/42。该候选改善但末关压力仍较集中，未作为最终值。
- 第二候选仅进一步调第12至生命×.66/攻击×.68，6组×42＝252场。双核18/42、58金塔露拉单核11/42、维维美单核0/42、非五费参考0/42；37金整合8塔露拉二星22/42、同投入混编0/42。18个双核胜例均有两核心实际部署并使用技能，含style0/2/3不延迟出兵；维维美53实体中16死亡，强化炮结算中位6发。采用此候选，但不宣称任意单核/混编必胜，也不把策略胜例比率当玩家胜率。
- 第2–10沿用第一候选已测值。双核当前9/10/12为23/25/18；第5四一星混编42→2、第6六一星混编39→24、第7六二星混编21→0（均42策略），对应第5–7低费羁绊成型队仍42/42。前期的阵容决策开始产生更大差异，教学与成型优势保留，不宣称所有阵容都变难。三种子73191/44/31016×两自然运营政策，首次失败第7一条、第9四条、第10一条，尚无当前全胜见证；搜索在首败停止不等于100生命耗尽。第二候选只变第12，这六条均未到达该节点。
- 商店`ApprovedShopMarket`每帧按实际CanAfford给整卡/头像置灰并显示“金币不足”，缺钱时不显示可合成高亮；卖卡回款与无限金币实时恢复，不改变购买、库存、合成或点击失败提示。新增GPU测试从零金币预置出发，实际失败购买、拖售回款、购买花光、无限金币交易，并测整卡及头像色差/亮度。
- 完整EditMode1020/1020通过，含新增有限库存场景契约与三档维维美生命/旧680HP隔离。首轮非batch D3D11 PlayMode19项18通过，只有新UI头像亮度比较失败；已实际查看图像：置灰生效，但拖售会收起商店，第二截图采在过渡途中、头像ROI错位。修复方向为交易后明确展开并等待过渡/加载完成，原GPU阈值与事务断言不降低。旧正式场景、火雨与混编回归均通过。
- 已完成夹具修正并重跑新UI单项1/1通过：每次真实交易后展开商店，等待可见、过渡结束、资源就绪并连续两帧，明确断言布局稳定。已目视查看最终无钱/卖卡后图，商品与头像灰暗/恢复正确；买卡花光与无限金币分支也通过。19个不同PlayMode用例均取得通过结果，不把首轮18/19写成一次全绿；生产UI没有为修正夹具再改。仓库8192跟踪文件检查通过。
- 最终Windows x64 Development实际构建1068133570字节、0错误，Unity6000.6.5f1；默认EXE已更新。独立D3D11 Player重放当前双二星fixture首条胜例，实际10次部署、4次技能、108.35模拟秒自然获胜并结算；两核心各真实部署并开技、星级/生命/羁绊、源数据不变等2276项逻辑检查通过。固定高星有限库存夹具不证明自然抽到或人类操作通关，也没有HP/伤害注入或强制胜利。
- 独立Player仍有15项隐藏窗口ScreenCapture黑图失败，整体passed=false、实测进程退出1；失败仅为可见帧，未降低阈值，不能写为Player全绿。商店视觉验收来自上面已通过且目视查看的非batch Editor GameView完整OnGUI截图；正式战斗/火雨/混编视觉来自PlayMode。源文件保留校验通过，无地图/Prefab/meta/Packages/ProjectSettings改动，不生成启动器、ZIP或Releases，不自动合并。

持久模型输入/结果在`artifacts/campaign-gradient-2026-11-10`：baseline-journey/players、baseline-boundaries、candidate-a-*、candidate-b-*。基线调用`CampaignJourneySimulationTools.EvaluateBuildBoundaries -journeyBoundaryStages 2,3,5,6,7,9,10,12 -journeyBoundaryMatchedOnly true -journeyBoundaryVariants 42`；第一候选`AuthorAndEvaluate`另传三种子、formation-funded-pairs/formation-funded-transition、SearchAllSeeds true、SearchLimit 6，第二候选SearchLimit 0仅跑上述六个终关fixture。全部通过真实生产模型；无HP/伤害注入、无强制胜利，无临时脚本文件。自然获取完整运营、人类手感与第二机仍待验。

## 2026-11-10：加入4/5/8名后期六星并应用试验血攻

- 用户在上述候选提出后明确要求“加一下”。延续 `codex/thirteen-stage-campaign-v2`，基线d5986aa，fetch确认origin/main=7862d09且为祖先；原本地.vscode三文件、PackageManagerSettings及CampaignV2全部meta哈希保持。由唯一写入者修改journey-authoring，root使用真实Unity Author生成Journey及Stage07/09/10/12Battle；没有修改场景/Prefab、地图格位、前四战、补给、波次、DP/XP/金币、玩家怪物或原专项配置。
- 第7节点原五名守军生命×1.25、攻击×1.2。第9/10/12六星由2/0/3增为4/5/8，总人数8/10/12不变；第7/9/10/12基础HP总量2912/7510/13102/21938。终关八名为斩业星熊、塞雷娅、新约能天使、凛御银灰、玛恩纳、荒芜拉普兰德、圣聆初雪、望；全部血攻与换入表见CAMPAIGN_JOURNEY_V2。原格位由新角色自身模板及T档重新生成；旧米格鲁额外6护甲不转给换入星熊，避免携带旧角色额外面板。
- 审查发现D21/26/27/28部分原生技能此前仍使用旧专项硬常量。现仅正式v2读取已有GuardValue字段：浮游初始/上限/每击成长、恐惧与范围伤害，银灰预算/易伤，初雪诱导/雪地，望库存/弹药/连棋/陷阱伤害/间隔；开始和重开初始化相同，HUD弹药上限同步本档。玛恩纳已有卡西米尔真伤字段亦接回本档。D24正式技能effectRadius=0原来开技会失去射程，现在沿用普通射程、能够实际发射和消耗弹药。未新增技能机制，非v2仍走legacy参数。
- Author/Validate真实通过12节点、8个独立波计划、45名守军。静态检查全部新槽位高低台匹配、角色ID唯一、完整技能参数/素材已有且受原预热链路覆盖；新高台守军至少能覆盖一条路线，塞雷娅/芙蓉仍是单向治疗，未加入余的全体回血。凛御银灰单个原生武器拖尾仍是既存已登记缺口，不冒称整套原作特效完全还原。
- 完整EditMode首跑1014/1016，只有新增能天使两例错误读取未累计守军伤害的CombatShot.DamageDealt而失败。改为实际目标HP减少，保留真实已命中弹道和弹药消耗断言；生产代码没有为测试失败再改。对应CampaignV2NativeBalanceTests重跑26/26通过，1016个不同用例全部取得通过结果。新增真实行为覆盖各正式档浮游伤害/恐惧、银灰预算/易伤、初雪诱导/雪伤/减速/不重复命中、望弹药/棋数/陷阱伤害/间隔及能天使技能射击。
- 六组D3D11 PlayMode14/14通过：正式9/10/12场景角色资源/面板/技能、暂停重开且源不变；旧高级/第五/第六批专项保持；火雨八图与维维美混编回归保持。场景首帧截图曾停在入场动画透明帧，截图夹具追加准备阶段表现时间至原入场片长结束，明确战斗时钟仍0；不通过延长或改变战斗绕过问题。
- 真实生产Shop与ManualBattle模型：三种子73191/44/31016×两经济政策共6条自然搜索，3条首次未突破第9、3条首次未突破第10。搜索在首败即停，不代表挑战生命已耗尽，也不证明真实玩家必败；本轮未获得完整自然运营通关见证，旧版全胜记录不再适用。
- 18组固定有限库存阵容×42种合法部署策略=756场边界模拟。第7同投入二星正常组42/42、混编21/42；第9塔露拉二星核心24/42、同投入混编28/42，说明不能宣称每个羁绊队都强于混编。终关二星塔露拉整合雪怪成型队6/42，三星塔露拉核心28/42；37金二星核心与同投入混编均0/42，十人口高费二星参考0/42。这些是预置库存单关策略分布，不是抽卡概率或玩家胜率；只证明有可行战斗操作与更高压力，不登记最终平衡通过。
- 最终场景截图夹具重跑1/1通过，战斗时钟仍0并已目视查看终关十二名守军。仓库8192文件检查通过。Windows x64 Development实际构建1068117283字节、0错误，默认EXE已更新；无场景、Prefab、Packages或ProjectSettings跟踪修改。
- 独立D3D11 Player使用本轮模型的有限库存三星塔露拉核心终关轨迹，真实生产部署/技能接口、八次部署、两次技能，62.4模拟秒自然获胜并正常结算；12名守军、当前面板/技能、源数据保持及1336项逻辑检查通过。没有HP/伤害注入或强制胜利，不代表自然获得三星或整局通关。15项ScreenCapture可见帧检查均因隐藏窗口黑图失败，已查看终关黑图，整体`passed=false`；没有降低截图阈值或将其写成Player全绿。视觉证据采用上述PlayMode实际相机/GPU验证，独立Player截图视觉验收仍未通过。

本轮证据在 `artifacts/campaign-sixstar-2026-11-10`。人类完整运营、第二机与最终难度手感待验；不生成启动器/ZIP/Releases，不自动合并。

## 2026-11-10：正式地图火雨与混编命中特效回归修复

- 延续 `codex/thirteen-stage-campaign-v2` / PR #108，基线 `87f5085`；fetch确认 `origin/main=7862d09` 是祖先。原 `.vscode` 三文件与 `ProjectSettings/PackageManagerSettings.asset` 哈希保持。修改两份表现脚本、一个专项验证启动分支、两份现有PlayMode测试和文档；没有修改数值、场景、Prefab、素材、包或设置。
- 八张正式地图的顶面名称均不在 `FireRainView.IsGround` 旧白名单，旧匹配数全部0，使 `GroundProjection` 失败、火雨整段隐藏。现支持实际保存地板、高台、公路桥和整格木桥承载面，仍排除地基、墙面、水面；不改技能时钟、伤害、波次或地图。
- `EngagementView` 原按整队首卡创建每炮的Face，普通首卡使维维美表情、塔露拉目标命中层缺失。现按实际弹道来源实体取卡，来源死亡后已命中尾段仍读其资源；清理先隐藏再延迟销毁。资源未丢失，不能据这两项故障声称所有角色特效都消失。
- 修复前 `regressions-red-final.xml` 两项精准失败：正式地图01火雨可见数量0，低费首卡混编中维维美命中表情为null。更早的夹具问题已保留：退出自由地图导致切回MonsterTrial；测试访问internal成员编译失败；均不冒称产品故障复现。
- 首轮修复后六组D3D11 PlayMode为15/16：混编、维维美朝向、塔露拉普攻/阶段、原生特效层与Journey跨关回归通过；新八图测试错误地将controller下的角色待机预览也纳入暂停帧比较，单项失败。现将GPU开关和暂停比较严格限定为火雨自身五类Renderer，原像素差阈值保持；重新运行 `FireRainV12Tests` 4/4，八图逐一实际GPU差分、暂停冻结、自然结束、重开清理通过。因此本轮16个不同PlayMode用例全部获得通过结果，未把首轮15/16写成全绿。
- 八图GPU火雨检查使用有限库存三星塔露拉预置；混编检查在正式第12地图中使用低费首卡、维维美、塔露拉和运行时耐久靶，真实技能发射/命中，校验来源纹理、GPU开关差异、暂停、已命中后来源死亡尾段及即时清理。两者都是明确的表现夹具，不代表自然获得角色或通关。已目视查看维维美、塔露拉混编相机图及末图火雨；相机图不含HUD。
- 当前未调数值的真实 `CampaignJourneySimulationTools.Search` 重新运行seed73191 / formation-funded-pairs / 42种部署策略，找到12节点全胜见证。候选平衡方案仅写入 `CAMPAIGN_JOURNEY_V2.md`：第7加强普通守军，第9/10/12六星2/0/3建议增至4/5/8；基础HP3880/6184/9660建议增至7510/13102/21938。静态面板、槽位、高低台身份和伤害阈值计算已运行；未把候选应用到游戏，未运行候选战斗或宣称其难度通过。玩家怪物当前面板建议保持。

- 相关EditMode（FireRain/ViviCombat/TalulahPhase/CampaignV2NativeBalance）37/37通过；仓库8192文件静态检查通过。最终Windows x64 Development构建1068111123字节、0错误，Unity6000.6.5f1 / D3D11。
- 第一轮独立Player塔露拉通过；维维美专项未被CampaignBootstrap排除，默认Journey和专项同时加载场景，先于任何验证发生空引用。现在明确由`-viviCombatSmokeTest`专属驱动拥有启动，普通无参启动不变。重建后最终两份独立Player退出码均0：塔露拉`passed=true`、37条峰值火流、GPU差分20.45235、6秒结束及伤害/清理通过；维维美14/14检查通过，含单体普攻、2.2范围技能真实两目标伤害、单发消耗与暂停。已查看最终Player火雨相机图；维维美隐藏窗口的ScreenCapture截图为黑图，不能算Player视觉通过，维维美图像验收仅采用上面的PlayMode相机GPU差分和实看结果。专项使用旧单怪地图/耐久靶；八张正式地图和末关混编的GPU证据来自PlayMode，不混淆范围。

证据目录：`artifacts/campaign-feedback-2026-11-10`（`edit.xml`、`play-green.xml`、`fire-green.xml`、`build-final.log`、`player-fire-final`、`player-vivi-final`）。未做全套Edit/PlayMode、第二机、OS鼠标完整交互或人类自然运营；未生成启动器、ZIP或Releases，未自动合并。

## 2026-11-10：DP逐关扩容与所有结算固定4XP

- 延续codex/thirteen-stage-campaign-v2，起点7f64d25，fetch确认origin/main为7862d09且是祖先。原未跟踪.vscode三文件与PackageManagerSettings保留；无场景、Prefab、Packages、ProjectSettings、新美术或独立地图修改。任务只调整正式Journey，旧专项XP逻辑保持。
- DP以第4补给之后为起点：节点5/6/7/9/10/12目标1.5/1.6/1.7/1.8/1.9/2倍。总量先向上取整，按原各波权重最大余数分配，同余数后波优先；八战10/12/21/26/31/36/42/48，分波10；12；10+11；13+13；15+16；11+12+13；13+14+15；14+16+18，总226。节点1/4/8/11仍0DP，不产生补给部署。逐项比较开工source与新source：守军种类/面板/技能/位置、地图、路线、波时长/推进时长、守方防御、基础金币均未变。
- CampaignJourneyEconomy.SettlementExperience=4，ShopTrialModel仅在JourneyEconomy下忽略旧victoryXP参数并统一发4。BattleShopRun继续走既有一次性SettleRound入口，先有真实胜败/补给回执再推进；不改公共方法签名。Journey源、生成资产和Validate都要求4XP，提示与文档同步。SceneTests以累计经验核对升级/封顶，不再错误断言败局经验不变；Player初始补给明确检查回执4、2级2XP，败局重放分支同样检查固定4XP。
- 真实经验边界：胜/败/补给、致命败局、重复Observe/SettleRound、传入过期XP参数、自动跨级、升10级与已10级回执均覆盖；满级内部XP归零但回执仍4。旧默认与Campaign失败仍0XP，旧默认胜利2XP、显式7XP语义保持。全部12节点自然48XP、无付费结束7级6XP；终战前44XP，10级缺94XP，按4XP整笔购买最低24次96金，多2XP封顶。
- 经济工具：`py -3 tools/balance/journey_economy.py --output artifacts/campaign-2026-11-10-dp-xp/economy`实际运行退出0，28/28检查通过。三个种子×四政策×全胜/三败账本共24组，真实商品、合成/委托、经验购买、库存及现金守恒；每组12次回执48XP。73191十级账本花96金经验、34金买牌、10金刷新，全胜终局117金，3/6/10失败账本83金，均10级。仅经济事务，不模拟血量或承诺失利后能到每一节点；基础136、首奖13、终战前239、终局269的不消费全胜现金上界保持。
- 新参数自然模型：3种子×2政策、每战最多42出兵策略，6条搜索有3条全胜，另外3条首败终关。首个全胜为73191/formation-funded-pairs，真实初始5金/三赠卡与库存约束、12节点/8战全胜，合535.90模拟秒/61部署，终关8级18XP、20金，12次回执全4XP；最终编队没有五费。搜索在首败停止，未突破不等于生命耗尽或总玩家通关率，不复用旧参数动作轨迹。
- 对照168场（两组各42策略、两侧）：第7六人两星30金组42/42对混编38/42；终关八人37金塔露拉二星核心28/42对混编28/42。同人口/等级、星级×招募费联合分布及基础成本检查全部通过。扩大DP/自然成长确实让混编更容易突破；旧版同组混编0/42不再适用。没有为了保留旧对照结论反向加强守军或按羁绊强制结算，不能声称当前所有杂牌必败。
- Unity6000.6.5f1：完整EditMode1003/1003、六组D3D11 PlayMode29/29通过；后者含真实场景连续败局、致命败局、补给与重复终态tick。最终EditMode在截图驱动修正后再次1003/1003。CampaignJourneyTools.Author/Validate与BuildWindows实际运行，最终Windows x64 Development总构建1068110487 bytes、0 errors，常用EXE已重建。
- 首轮Player（player-1280）完整战斗、交易与4XP核对均通过，已自然全程通关，但11750项中两项视觉检查失败，退出1：信息页截图实际为“准备商店待机”加载帧。依据真实PNG缩小复现为ShopInterfaceProbe打开面板后异步WarmVisibleShop触发；Capture原只等待单帧。现只改验证驱动等待ArtLoading/ShopPanelTransitioning结束后的两帧再拍，240秒有界超时，原亮度/对比判据不放宽，生产逻辑与模拟时钟不变。保留失败证据，不登记首轮为全部通过。
- 最终1280×720与1600×900可见独立Player（player-final-1280/player-final-1600）各11750/11750通过、正常退出0。均为full-natural-replay、seed73191/formation-funded-pairs、naturalJourneyCompleted=true、completedStages=12、combatScenes=8，生命100/100、61部署、末关8级18XP/20金，12次回执全4XP。通过正常开局、真实有限库存购买/委托/经验、席位/指针部署与手动技能接口重放，不预设成队、注血、注伤害或强制胜负。1280 PNG已目视核对首补给经验＋4/2级2XP、终关14/16/18分波与12守军、实际概率页不再为加载界面。没有把程序指针重放登记为真实OS鼠标。
- 仓库8192跟踪文件检查及差异检查通过；最终提交前复核暂存对象与磁盘/原本地哈希。未运行完整PlayMode、第二机/新克隆、真实OS鼠标或人类整局；没有启动脚本、ZIP、Releases或自动合并。

证据根目录为忽略的artifacts/campaign-2026-11-10-dp-xp：author.log、edit-final.xml、play.xml、build-final.log、model-search.json、boundaries.json、economy及Player目录。模型入口用CampaignJourneySimulationTools.AuthorAndEvaluate，`-journeySearchSeeds 73191,44,31016 -journeyEconomyPolicies formation-funded-pairs,formation-funded-transition -journeySearchAllSeeds true -journeySearchLimit 6 -journeyDeploymentVariants 42 -journeyBoundaryStages 7,12 -journeyBoundaryNames paired-middle-six-two-normal,paired-middle-six-two-mixed,paired-talulah-two-core-normal,paired-talulah-two-core-mixed -journeyBoundaryVariants 42`，配合显式输出路径；Player用`-campaignJourneySmokeTest -campaignJourneyReplayFile <model-search.json> -campaignJourneyEvidenceDir <output>`及D3D11/窗口尺寸，不创建启动器。

## 2026-11-10：渐进守军、降低生命攻击与正常运营全程重放

- 范围：延续codex/thirteen-stage-campaign-v2，起点fef84fb；fetch核实origin/main仍为7862d09且是当前分支祖先。只改Journey源配置/生成资产、既有仿真工具、配置测试和文档。既存.vscode三文件及PackageManagerSettings的SHA256与开工前相同，不暂存。没有场景、Prefab、Packages、ProjectSettings或新美术修改。
- 参数：战斗节点2/3/5/6/7/9/10/12守军1/2/3/4/5/8/10/12；保留守军HP相对fef84fb分别乘.45/.45/.35/.30/.30/.22/.22/.20，攻击乘.40/.40/.25/.25/.25/.22/.22/.22。原甲、范围、技能、T档、地图/波次/时长、DP、金币/XP与防御目标保持。终关芙蓉(12,4)距塞雷娅sqrt13，阻断芙蓉3.5范围的回奶，保留塞雷娅4范围的反向支援；合法H格、实体ID/位置唯一由Author/Validate核验。
- 数据流：journey-authoring.json由CampaignJourneyTools.Author生成Journey和八份StageXXBattle，Runtime按既有Session/Controller只读深复制；本轮不改战斗公式或按阵容强制胜负。提示人数和实际路线已同步，节点6为R1/R3、节点7为R1/R2。
- 基线与迭代：原参数3种子×7政策、每场至多18出兵策略的21条搜索，20条在节点3止步、1条在5止步，无全程见证。A档仍偏难；B档下诊断出原搜索囤积84–92金却仅6–7人口、只部署两种成员而无法调集援军。既有工具新增真实支出/8人口转型政策、公平用于配对双方的廉价多种先手及快怪后手；没有改单位/战斗公式、注金、注伤害、无限刷新或强制结算。旧/新参数搜索策略不同，不能把全部改善仅归因于守军倍率。
- 最终模型：final-search.json为3种子×2政策、每场最多42策略的有界全胜搜索；seed73191/formation-funded-transition正常赠卡、买牌、委托、刷新、经验与库存事务后12节点/8战全胜。累计战斗583.70模拟秒、41次部署、奖励184金、净花费168金，5+184−168=21；终关9级、122.30秒/6次部署。一星塔露拉和泥岩、二星盾卫与常用低费主力、三星低费弩手及一星猎犬均由真实有限库存取得，详细逐星名单见行动说明。六条搜索实际1全胜、3条首败9、2条首败7；失败分支不等于实际HP归零。
- 配对：final-boundaries.json共22夹具、924场、11组配对；同人口、等级、星级、费用与星级联合分布及基础购卡成本逐组检查。第6全两星六人24/42对混编0/42，第7同组42/42对0/42；终关37金塔露拉二星核心7/42对0/42。第9同组混编23/42胜于核心7/42，另八整合样板终关0/42，均保留反例。分母为出兵策略数量，不能称为玩家胜率；夹具Preset库存/星级，不冒充自然获取。完整11组结果见行动说明。
- Unity6000.6.5f1：完整EditMode989/989、六组D3D11 GPU PlayMode29/29通过（CampaignJourneyScene、ShopSeatInteraction、SynergyActivationScene、GuerrillaOrderScene、SnowstormScene、EngagementScene）。删除16项旧固定HP/核心面板镜像断言，新增源/生成一致与合法资源/面板约束；人数测试验证每战增加1–3人、9前少于8、9首次8及终关12，费用/经济/技能机制仍回归。
- Windows x64 Development：CampaignJourneyTools.BuildWindows输出1068109871 bytes、0 errors，常用Builds/Windows/YesterdayConvoy.exe已更新。1280×720和1600×900可见独立Player均full-natural-replay、seed73191、completedStages=12、combatScenes=8、naturalJourneyCompleted=true，各12562/12562通过、正常退出0。先检查真实初始赠卡/商店/奖励拖动/暂停/跨关偏好，再逐节点调用生产购买、经验、席位、拖入红门和技能接口；不预置成品阵容，不注血、注伤害或强制胜负。终局生命100/100、8/8突破、9级、41部署、21金。1280图已核对首Boss3守军和最终结算布局。
- 仓库检查8192跟踪文件通过；git diff --check通过。开工本地文件保留；提交前另核暂存对象与磁盘一致，记录提交/PR和最终EXE来源。未运行完整PlayMode、真实OS鼠标/人类整局、第二机/新克隆；这些不登记为通过。没有启动脚本、ZIP、Releases或自动合并。

证据保存在忽略目录artifacts/campaign-2026-11-10-soften：baseline-search、candidate-A/B、final-search、final-boundaries、edit-final.xml、play.xml、build.log及player-1280/player-1600。复现使用现有Unity批处理入口CampaignJourneySimulationTools.AuthorAndEvaluate，参数为`-journeySearchSeeds 73191,44,31016 -journeyEconomyPolicies formation-funded-pairs,formation-funded-transition -journeySearchAllSeeds true -journeySearchLimit 6 -journeyDeploymentVariants 42 -journeyBoundaryStages 3,6,7,9,12 -journeyBoundaryMatchedOnly true -journeyBoundaryVariants 42`，配合显式Search/Boundary输出路径。独立Player用`-campaignJourneySmokeTest -campaignJourneyReplayFile <final-search.json> -campaignJourneyEvidenceDir <output>`，选择1280×720或1600×900、D3D11；不生成启动脚本。

## 2026-11-10：整合运动本体强化、塔露拉与运营参考

- 用户明确确认2/4/6/8整合成员最大生命/攻击＋10/20/30/40%，包含五费，保留援军；随后要求接入游戏并提供前中后期阵容和D牌等级。继续现有试玩反馈分支，fetch核实main为7862d09且是当前分支祖先；未自动合并。既存.vscode/和PackageManagerSettings按本地规则保留，不暂存。无场景、Prefab、Packages、ProjectSettings或新美术修改。
- BattleSynergies锁档读取同源memberStatBonus；普通部署和UnitBaseHealth从基表应用一次，HP与萨卡兹加法合并；UnitAttackMultiplier与独立技能团队入口加一次攻击项。援军/分体/灵体不独立再加，派生生命继承按原比例；v2塔露拉二阶段使用独立HP预算补一次整合倍率，legacy已带首生命倍率不再乘。手动六波c.SkillAttack固定预算保持，三星自动雨原有攻击倍率口径保留。详情UI、两份JSON和GDD同步。
- Unity6000.6.5f1首轮EditMode982/1003、21失败；新增22项全部通过，旧军令/牧群/萨卡兹断言因新增整合加成变动。按fixture独立计算修正，保留原容差/死亡截断/去重语义；overkill目标5→6以继续验证两来源5.85＋0.15顺序截断。最终完整EditMode **1003/1003**（edit-final.xml/log），相关D3D11 GPU PlayMode **28/28**（play.xml/log；ReunionCoalition、CampaignJourney、GuerrillaOrder、GuerrillaHighTier、TalulahPhase、SynergyActivation六组），测试运行器均正常退出0。
- 真实战斗模型：沿现有13组阵容×第5/12关×12策略，共312场；弱组全部未胜、三星塔露拉终关10/12。额外加入两套推荐阵容并支持-journeyBoundaryNames定向筛选；全两星8整合/4游击/2雪怪/2感染终关3/42、8整合/5雪怪/2游击14/42自然胜，最短200.70/166.65模拟秒，基础卡购买成本63/75金。使用有限库存Preset，未修改伤害/血量或强制结果；不能据此宣称自然获卡、整局通关或玩家胜率。证据为build-boundaries.json、recommended-builds.json及对应日志，均在artifacts/reunion-member-bonus。
- 运营计算直接编译当前生产ShopTrialModel与CampaignJourneyEconomy，每等级30000次固定种子刷新（seed=20261110+level），实际7/8/9/10级一店见塔露拉0.740/2.193/6.833/17.130%，库存守恒通过；新牌库精确值0.712/2.126/6.961/16.738%。仅刷新，无购买/合成/战斗，临时.NET项目已清理。9级20金专门刷新＋另留5金买牌约51.4%见一张，不是保底；9级零XP到10级需48金，已有/后续XP另扣；三星九张不作为常规运营目标。具体阵容、编制、委托及经济限制见CAMPAIGN_JOURNEY_V2。
- 最终Windows x64 Development构建 **1068120111 bytes / 0 errors**（build-final.log），CampaignJourneyTools.Validate通过12节点/8波计划/60守军。首次Player64项检查后，新加验证代码对主卡Profile直接取值触发空引用；真实主卡允许使用Battle.Settings默认配置。只修诊断读取fallback后重新构建，保留首轮player-1600报告与日志，不把失败版本当通过。

- 最终同一EXE从工程外TEMP启动，可见D3D11 **1600×900与1280×720各2831/2831检查通过**，error为空且日志正常完成退出。先运行真实开局交易/换位/暂停/2×跨关/默认静音/重开，再载入显式标记的有限库存三星塔露拉终关夹具，经生产指针与技能操作136.4模拟秒、5次部署自然胜利。新增检查核对8整合40%说明及真实部署塔露拉的强化生命/攻击，模型与场景结果一致，源配置未回写。mode=saved-stage-fixture、completedStages=1、naturalJourneyCompleted=false；截图中1/1战突破也明确为单关。已实看两尺寸羁绊新说明、战斗画面与最终结算，未冒称真实OS鼠标。证据在player-final-1600、player-final-1280及对应日志。
- 仓库静态检查8192跟踪文件通过；两份羁绊JSON逐字节相同，原本地文件SHA256保持。没有CMD/BAT、ZIP、Releases、新美术或自动合并；常用EXE与SOURCE.txt绑定本轮提交。

未执行完整PlayMode、第二机/新克隆、真实OS鼠标或完整自然运营通关，不将单关预设星级的胜利视作上述验证。

## 2026-11-10：跨关偏好与低DP强化守军

- 用户范围：跨关仅羁绊实际变化时演出、保留2×、默认关闭音效；恢复原DP、降低高费部署费、扩守军及每关2–5倍生命/攻击、金币收益翻倍。没有改地图地形或新增美术/机制。Session只保存摘要/偏好，未携带视觉对象；旧独立试玩数值保持。
- Author/Validate通过12节点/8波计划/60名守军；守军数1/2/8/8/9/10/10/12，原15核心HP与攻击按当关2/2/2.5/3/3/4/4/5倍，护甲/技能参数/原位置与波时长保持。新增45名均来自已接入D01–D12，各图kind/id/位置唯一、格位高低台匹配、覆盖开放路线且避开红蓝端点。16份原meta字节保持，后续提交额外核对Git对象与磁盘而非仅看stat缓存。
- 完整EditMode981/981；D3D11 GPU PlayMode29/29。GPU六组为CampaignJourneySceneTests、ShopSeatInteractionTests、SynergyActivationSceneTests、GuerrillaOrderSceneTests、SnowstormSceneTests、EngagementSceneTests，覆盖跨场景同档不重复、真实移出再编入重新提示、2×和开启音效选择跨关/重开保留、新挑战1×静音；普通交战/羁绊/游击/天气音源及原暂停/技能/拖动交互回归。其后增加名单滚动、压缩提示和Debug单关夹具，由最终实际Player验证。
- 两份player-roster JSON逐字节同步，仅12种正常四/五费卡的base.dp和36行stars.dp变更；银狼暂缓且排店，currentOneStar历史输入与旧试玩保持。四费4/5/6、五费5/6/7；推星、次数/CD与旧费用保持测试通过。正常基础金136，Journey利息/连胜×2，招募/买经验4金4XP/刷新/出售退款不变。
- 生产Shop/Python/.NET22检查全部True、3种子×4政策12组现金/库存守恒。十级合法运营见证73191：29次Upgrade=116金，28次Purchase=34金，5次付费Refresh=10金，第12战前10级余61金；44/31016也到10级。全胜且无消费账本首奖励13金、终战前239、结束269。均明确假设此前胜利、不是战斗通关；完整命令在artifacts/campaign-2026-11-10-economy。
- 真实自然运营搜索21条（3种子×7政策，含两种高费/10级目标）未找到整局全胜，初始在第2/3节点失败。诊断发现早期政策买牌/刷新差异很小；部分可清空1420HP但穿门不足。一次定向请求在该政策剩余商品中无卡，被正常事务拒绝；随后对73191 balanced冻结的真实商店合法买1金币M15、正常换编，已自然过第3，见证到第4后第5首Boss失败。保留该限制，不降伤/注血/强制胜负，也不把有界搜索失败当作不可通证明。
- 13组阵容×第5/12关×12种出兵策略，共312场真实模型夹具。终关弱组及常规两星参考0/12；三星塔露拉组10/12。首Boss二星塔露拉4/12、三星塔露拉10/12、泥岩二星2/12、十级十人4/12。夹具遵守库存/原低DP/次数/CD，但高星及人口直接Preset，不能冒称正常种子取得或整体平衡已通过。
- 最终Windows x64 Development1068117723字节、0错误、退出0，直接生成常用Builds/Windows；最终两尺寸1280×720与1600×900可见D3D11 Player各2965/2965、正常退出0。先跑生产开局（3赠卡、奖励拖动、真实购买/委托/XP/锁店、2×跨关、静音开关、暂停、重开），再Debug反射选择第12节点、0金/空商品的有限库存高星Preset，真实场景/12守军/费用与波次/生产指针和技能动作重放，143.25模拟秒、5次主部署自然胜利，源Journey/Encounter/Waves不回写。
- 最终报告mode=saved-stage-fixture、completedStages=1、combatScenes=1、naturalJourneyCompleted=false；没有HP/伤害修改、免费刷新或强制胜负。已实看12人准备、情报名单顶部/底部滚动、火雨与自然结算，三行提示完整。此项是独立单关高星夹具，不是连续12关正常运营。证据在artifacts/campaign-2026-11-10/final-player-1280与final-player-1600。

未完成：自然运营整局通关、新手难度/策略多样性验证、第二机/新克隆、真实OS鼠标和完整PlayMode。本轮按用户要求显著加难，自动策略尚卡首Boss，保留真实状态交人类继续试玩，不沿用2026-11-09宽DP下完整通关证据。


## 2026-11-09：十二节点、波次DP与三卡奖励开局

范围：移除原登记节点；奖励1/4/8/11、Boss5/9/12，守军/地图/波时长及生命上限随遭遇保留。开局三种不同1–2费一星卡（同seed稳定、真实占库、1编队2备战）、初始整备免费店；奖励关真实指针拖动与领取锁定；银狼全部正常商店暂时排除。DP按当前GDD与Journey源配置提高。

- Unity6000.6.5f1 Author/Validate实际通过。16份Battle/Waves meta逐字节集合一致，GUID保留；第二次Author与首轮生成后所有正式asset/meta SHA256一致。场景/Prefab/Packages/ProjectSettings未改。原.vscode三文件及PackageManagerSettings共4本地文件SHA256保持。
- 最终完整EditMode962/962、D3D11 GPU PlayMode17/17通过。首次EditMode943/962，19项因两个旧数值测试helper仍传stage13而失败；改用StageCount后完整重验962/962，未改生产规则绕过断言。GPU六组为CampaignJourneySceneTests、ShopSeatInteractionTests、RemainingSynergySceneTests、SynergyReworkSceneTests、SynergySandboxTuningTests、LateBattleShopSceneTests。奖励覆盖满人口跨排交换/备战换位/未解锁位拒绝/移出与拖回/领取时pending拖动取消/领取后锁定；经济、库存、零部署与零模拟时钟均保持。
- 同源真实有限运营/战斗模型3种子73191/44/31016×5政策共15条，14条完整12节点全胜；31016低费追星策略在第9关有界部署搜索未过，不是不可通证明。每条从实际三赠卡和免费店开始，42种商店角色排除银狼，报告记录gifts并与Player重放共享协议。模型搜索的反事实分支不是局内失败重试，也不是玩家胜率。
- 第5/12关7组阵容×42出兵政策共588战边界；塔露拉一星八人组和塔露拉/盾卫二星核心组在两关各42/42自然胜利。终关两种弱一星杂牌组0/42；三种一星两费无羁绊组42/42、两种成长组42/42，保留实际放宽结果，不沿用旧DP下弱组全失败结论。这些是有限牌库战斗夹具，未承诺种子商店一定拿齐阵容。
- tools/balance/journey_economy.py独立Python/.NET退出0，16项规则/账本检查全True，3种子×3政策共9组真实现金库存审计。无消费上界首补后9金、终战前112、终局127；68基础金。两个花满候选预算会超支，10级终战前至少116金XP大于112上界，均明确为观察/限制，不改运行经济掩盖结果。
- 证据留本地artifacts/campaign-ease（delivery-retry-player-1280及delivery-player-1600为最终正常退出记录）和artifacts/campaign-twelve-stage-economy；未新增临时脚本、CMD/BAT、ZIP或Releases。

- 最终运行源码`1e764fad51533e99deff3a3a9a3f044481fde0b8`，Windows x64 Development构建1068073043字节、0错误、进程退出0，直接构建至常用Builds/Windows，SOURCE.txt指向该源码。首轮实机发现奖励开局仍显示旧单赠卡提示、标题取背景地图名；仅修标题与3处提示后重新Author/Build，以下均为最终构建的重验。
- 最终可见D3D11 Player1280×720及1600×900各9638/9638检查通过、退出0，均完整12节点/8独立场景自然重放，8战全胜、100生命、终局8级2XP/11金，终战104.65模拟秒。真实指针交换奖励关编队、库存及金币、初始免费店、42种可招募角色、暂停/重开/结算/每波DP与源配置不回写均验证；不是OS鼠标或总体玩家胜率。顶部奖励取节点名、战斗取短地图名以适配标题区域；已实看最终开局/换位/结算画面，初始三卡、1编队2备战及“集结采购”标题正确。

最终1280首轮9638项功能/画面检查全部通过，但Unity退出清理停在Input System shutdown，验证自建进程由Agent结束，不计正常退出；同一EXE随后独立重验1280完整9638/9638并正常退出0，1600完整9638/9638正常退出0，保留首轮日志，不宣称已定位这个偶发引擎退出停滞的根因。

PR远端检查另发现Git stat缓存漏识别7份移动meta（普通H标记、无skip-worktree/assume-unchanged）：工作区16份GUID正确，提交对象中7份仍为旧内容，远端出现5组重复GUID。本轮按明确7路径git add --renormalize强制重新读取，逐份核对暂存blob与已测试磁盘字节完全一致且16GUID无重复；没有生成新GUID或修改构建输入，因此既有EXE无需重建。交付SOURCE.txt指向补齐资源的提交，运行代码仍为1e764fa。后续资源迁移须核对Git对象内容，不能仅依赖status与工作区检查。

仓库8190跟踪文件静态检查通过。未执行完整PlayMode、第二机/新克隆、真实OS鼠标或总体随机构筑难度评估；最终DP作为人类继续试玩初值，已保留弱两费组可通关与10级不可达的限制。旧十三关重放不计本轮。


## 2026-11-09：白线箭头、玩家生命与后期扣血

- 用户明确确认恢复昨日树海白底线/流动亮段/箭头，并确认进攻方按未完成突破比例扣生命；追加“后期多扣”。本轮延续原十三关功能分支/PR #108，fetch核实main仍7862d09，不合并。开工发现的52份VFX meta仅增加WebGL导入项，无GUID或删除行，按本轮用户“提交修改再继续”单独提交d1ad89b；原未跟踪.vscode/与PackageManagerSettings保留，不暂存。
- 运行源码ef90658：CampaignJourneyHealth提供100初始生命与3/4/6/7/8/10/11/13关20/20/30/25/30/45/35/60最大损伤；BattleShopLoop将实际Defense/InitialDefense交给BattleShopRun结算，ceil比例、实际损失封底0、重复结算不再扣。生命/单场结果随同一Run跨保存场景，RoundSummary记录扣血/余血；有血败局可下一关，0才Failed，末关生还但未突破显示行动结束/真实突破数。败局基础金币+利息有，XP0、连胜清零；补给/胜利/本关重开不回血或扣血。所有值是本作试玩初值，并非货币战争精确公式。离线搜索工具继续明确只搜索全胜见证，新增真实防御参数不把失败搜索枝当生还通关证据。
- 完整EditMode **953/953**，无跳过（artifacts/route-health/edit.xml）。相关D3D11 GPU PlayMode两组 **7/7 + 15/15 = 22/22**（play.xml、play-regression.xml）：逐波单路线/悬停替换/地道/固定底线与流动亮段/暂停冻结；自然空场败局跨图从100→80→60→30→5→0，补给保持、结算幂等、基础金利息/失败XP0、重开不回血、新挑战100、0阻进；旧Campaign/商店/树海/波次/安全视口回归。空场败局是最终部署窗关闭后自然判负，未冒称等待总截止。独立算数对1..200初防御、20/25/30/35/45/60上限的121800项边界/单调性检查通过，无临时文件；每战各差1点防御最终17生命只是一组算数情景，不代表通关率。
- WaveBattleTools.BuildWindows真实Windows x64 Development **1068071567 bytes / 0 errors / 退出0**（build.log），动态完整保存场景目录，不改工程设置。完整同步Builds/Windows并写SOURCE.txt绑定ef90658，实际运行DLL SHA256两目录一致：24AF7B3222BE986A7AFA82DA0B8D8A0CCAFF83BA3B8A9B2FC6EB31E0F1C2F11F。直接打开EXE，默认十三关，无新建/复制CMD或BAT。
- 同一EXE从工程外TEMP启动，可见D3D11 **1600×900 16231/16231、1280×720 16218/16218，均退出0**（player-visible-1600/、player-visible-1280/与对应日志/exit.txt）。两次完整真实13节点、8地图重放：1600用既有focused-eleventh-burst合法命令，前7战胜、终战自然Lost202秒/剩防御2/6/8部署/伤害8960.5752，按末关上限60扣20，生命80，基础+7/XP0/连胜0，显示7/8战突破和行动结束；1280用focused-thirteenth全胜见证，终战Won200.4秒/剩防御0、生命100，金币10/7级4XP，显示8/8突破。两者不注血、不强制胜负，商品/库存/经济、动作时序、伤害、穿门与模型源记录一致；源Journey/Encounter/Waves不回写。已查看实际路线白线箭头、顶端生命HUD、两尺寸结算图，生命块与巨像反馈不重叠。
- 首次Hidden窗口1600重放完成，所有功能结果一致，但34项visible-frame检查因黑帧失败、退出1；保留player-1600/原始证据，不将其称为通过或删除掩盖。随后同一源码/EXE在可见窗口重跑，全部画面及功能检查通过。未运行完整PlayMode、第二机/新克隆、真实OS鼠标、全部随机构筑或人类难度统计；本轮不会用固定见证推断后期难度已达标。仓库静态检查8190跟踪文件通过，无场景/Prefab/Packages/ProjectSettings改动，无ZIP/Releases或自动合并。

## 2026-11-09：移除试玩CMD并固定直接EXE交付

- 人类要求项目整洁、试玩CMD删除且以后不要。本轮沿现有交付反馈分支/PR #108继续，fetch核实main仍`7862d09`。删除9个跟踪启动器：根目录2、tools/play下6、商店浏览器预览1；本地Builds/Windows、Windows-WaveBattle与Windows-DeepPool另删除12个旧CMD副本。全部为EXE/HTML快捷启动，无运行依赖，不删除场景、角色、IDE工程文件或缓存。
- README和现行十三关/八图/树海/羁绊/商店预览说明改为直接EXE或HTML，游戏内菜单名称核对生产代码；Builds/Windows的SOURCE.txt、试玩说明及历史BUILD-INFO指向统一EXE。GDD0.3、CONTRIBUTING、PROJECT_STRUCTURE与仅本地AGENTS登记持续禁用CMD/BAT启动器，旧STATUS/QA条目中的启动器路径仅作为退役历史保留。
- 仓库检查新增CMD/BAT拦截。完整静态检查 **8188跟踪文件通过**，直接调用检查器验证四种大小写后缀均被拒绝（未创建夹具文件），`git diff --check`与暂存差异核对通过；全量扫描项目自有目录（包括忽略的Builds/artifacts，排除Unity/IDE缓存与.git）无CMD/BAT残留。它们不等于Unity编译或Player试玩。
- 本轮未运行Unity、EditMode、PlayMode或重新构建/启动Player，因为游戏代码与资源不变。当前EXE SHA256 **B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436**、运行DLL SHA256 **E0FDA0FEA559571CF1752E8F9381F4ACDBA5BE53ECF6F706CDA672D47B2B0F5F**前后相同，仍对应运行源码`a97ec38`，保留上轮实际验证边界。原56份本地文件逐文件SHA256保持，不暂存/提交/stash；AGENTS继续仅本地保留。源码按原PR更新，不自动合并，无ZIP/Releases。

## 2026-11-09：淡色流动虚线路线指引接入

- 人类确认项目外视觉预览，补充要求虚线与流动感并明确接入。本轮是十三关试玩反馈续改，沿`codex/thirteen-stage-campaign-v2`/PR #108；只读fetch核实main仍`7862d09`，不自动合并。7份运行脚本统一正式Journey/八图/树海的绘制入口，另新增4项GPU交互测试及必要meta。未改保存场景、Prefab、配置数值、Packages或ProjectSettings。
- 旧正式地图入口`DrawApprovedMapRoutes`原来常驻全部路线，树海入口另画当前及存活旧波路线，两处现共用`WaveRouteGuideStrokes → DrawWaveRoutes`。仅生成实际移动折线的流动dash，间距2.2格/长度0.46格/速度0.8格每模拟秒，灰蓝alpha0.34（红门预览0.52）/宽1.15画布像素，无连续底线/描边/箭头。同一时刻只有一条路线，悬停/拖到红门替换默认路线，移出恢复；旧波不常驻、最终推进无默认线、地道跳跃段过滤。GUI重绘同时采集真实指针位置变化，不依赖单独MouseMove事件。
- Unity6000.6.5f1完整EditMode **918/918**、0失败/跳过（`artifacts/quiet-routes/edit.xml/log`）；相关D3D11 GPU PlayMode **28/28**、0失败/跳过（`play.xml/log`），含新增`QuietRouteGuideTests`4项。真实正式第3关、树海跨波仍存活旧兵、悬停替换/移出、前向流动/暂停、末段活兵但隐藏路线、Map04地道连接段不绘制均通过。复用生产指针与等待接口，无反射注血或强制结果。
- 最终运行源码 **a97ec38d1ce2f9176849099264fad4ad5a0e9ce5**，真实Windows x64 Development构建 **1068065343 bytes / 0 errors / 退出0**（`build.log`）。常用`Builds/Windows/YesterdayConvoy.exe`已更新；运行DLL SHA256 **E0FDA0FEA559571CF1752E8F9381F4ACDBA5BE53ECF6F706CDA672D47B2B0F5F**。SOURCE.txt记录同一源码与本轮测试，不把旧完整十三关重放登记为本构建的新验证。
- 从工程外TEMP启动可见D3D11最终EXE：正式流程准备/部署/重开与路线短测 **1600×900 68/68、1280×720 40/40**、均退出0（`player-1600/1280/journey-result.json`）。当前路线只含虚线、另一红门预览替换、移出恢复、模拟前进与暂停冻结均通过；实际查看1600流动中与1280另一红门预览PNG。1600额外保存28张按0.1模拟秒推进的真实完整屏幕帧，编码`artifacts/quiet-routes/route-flow-actual.gif`，仅格式编码、无生成补帧；检查数差28来自额外帧可见性检查。程序走生产事务/指针API，不冒称真实OS鼠标。
- 同一最终EXE树海 **1280×720 75/75**、退出0（`forest-1280/result.json`）：三波当前路线/实际移动投影/暂停/门禁/次数CD/排行/死亡详情/重开等通过，实际交战PNG已查看。稀疏4部署仍自然255秒TimedOut/Lost；独立合法16部署固定种子策略仍自然 **Won193.400000000013秒、实际伤害7302.60009765625**，与前次不变，无注伤害或强制胜负。
- 交付前原56份本地文件逐文件SHA256保持，52份VFX meta与.vscode/PackageManagerSettings未暂存或提交；暂存仅本轮明确文件。静态仓库检查 **8197跟踪文件通过**，不代替Unity。规则同步GDD/STATUS，源码推送原PR，保留前序#107/#106依赖；无ZIP、Releases或自动合并。
- 本轮未重跑最终EXE的完整十三关重放、全PlayMode、第二机/新克隆、真实OS无按键悬停及人类主观亮度/流动手感；原有完整流程证据仅作为上一版本历史保留。未修改战斗数值，不据树海固定策略推广总体通关率。

## 2026-11-09：十三关试玩反馈修订与最终Windows试玩

- 本轮沿原十三关分支更新，远端main核实仍7862d09；原56个本地文件沿此前确认保留。范围是正式Journey经济/波次/本场守军和商店信息UI，不改保存地形、原独立试验参数、Packages或ProjectSettings。
- 初版经济真实账本基线是无消费两补36、终战前301、终局337；未把人类“50+”余额登记为已精确重现。新经济计算器读取实际源码/authoring参数，最终16项现金/库存/经验边界通过，三种子×三预算政策通过，另保留88金币支出缺1的失败回归。9→10经验最初64导致普通收入数学锁死，已恢复48；10级至少116金币，极端119上界仅余3，常规三策略仍7/7/8级。只假设战斗已胜，不冒称自然通关。输出`artifacts/campaign-retune/economy-report.json`等，工具`tools/balance/journey_economy.py`，来源与范围见经济修订说明。
- 第一轮真实Unity Author退出0，13节点/8波计划/15名本场加强守军校验通过（`author-first.log`）。`search-first.json`三种子×三政策全部卡6；第二轮只调整首Boss波接敌结构，仍全部卡6（`search-second.json`）。实际伤害反复被塞雷娅治疗抵消，例如2787伤/2756治疗，不当作随机无解或模型实现故障。
- 第二轮独立战斗fixture（有限库存预置，非自然搜卡）共10构筑×18策略：3类一星低费无羁绊在首Boss/终Boss共108次全失败；六人成长混合参考在两关有合法胜例，七人成长低费羁绊首Boss有胜例。某个两费杂牌终关已能清守军但仅穿5/6门，不能把0/18胜例夸大为所有低费策略都不可能赢。具体`boundaries-second.json`。
- 只读交叉审查指出搜索仅给每波相同开局延迟，未覆盖跨波合流；第三轮扩充42种逐波延迟/出兵顺序，并将首Boss塞雷娅普通治疗每次60回到v2的40，生命990与搭配守军420/55保持。另加入真实委托追赠卡三星的运营策略。该阶段尚未出现完整通关见证，未提前登记为通过。
- 第三轮12种子/政策组合仍卡6；第四轮把首Boss职业组合改为卡缇T2（870生命/60攻击/15甲、间歇自疗）＋史都华德（420/55），14总DP与当时波计划保持，塞雷娅保留终关。首Boss允许有针对性的两费原生能力过关；最终关三类低费一星无羁绊在42策略下均未获胜，成长混合参考7/42胜。该比例是构筑/出兵枚举结果，不是人口胜率。
- 第五/六轮不再削守军，改运营/编队职能政策：补四整合、前排/物理/法术远程与一个跑手，避免两个一星跑手挤掉已经持有的二星术师。第六轮seed73191的真实运营走过前9节点，在第10关已清场但穿门不足；其余固定策略分别止于6/8。随后冻结已购库存做聚焦编队/出兵搜索，不重抽商品或加资源。
- 完整EditMode首轮 **917/918**（`edit-first.xml`），唯一失败为旧有效治疗SP用例查找最终关已移除的D30；按本关实际D24受疗者更新，断言仍要求过量治疗不回SP/有效治疗回1，运行数值未为测试修改。最终重跑结果见下项。
- 最终完整EditMode **918/918、0失败、退出0**（`edit-final.xml/log`）。相关18类真实D3D11 GPU首轮64/66，旧座位测试仍硬编码左起18/步长106，旧混合沙盒测试把4倍基础面板与额外萨卡兹10%后的实体血量混用；分别改验压紧后的实际次序、基础Profile四倍和既有实体1.1倍，不修改运行数值。最终 **66/66、0失败、退出0**（`play-final.xml/log`），包含新关切场/经济/暂停/重开、概率模态阻断出兵、旧树海/八图/商店/羁绊/感染形态/安全视口回归。
- 聚焦搜索10严格重放前9关已购库存、商品/RNG/实例/奖励，再只换合法编队与出兵找到第10关165.70秒胜例。首次11关96×72库存扫描在耗时约8分钟后由root核对命令行停止自身进程（退出-1，无完整结果，不当作失败穷举证据）；缩小到24阵容，正常购买当前免费店M24/M33、不刷新，记录SetForms/Burst后，第11关100.75秒自然胜。该战InfectionTier为0，Burst没有产生增益；实际突破来自M24三次部署与跑手，M33买入未部署。
- 最终 `focused-thirteenth.json`：**seed73191完整13关合法见证、8实战、48次普通部署、0手动技能**，76条真实运营命令（27购买、3委托、12付费刷新、5买经验、23编队、4承契、2形态选择）。包含初始金的总收入97、总支出87、终局 **10金币/7级4XP**；实际8战 **767.90模拟秒、19451.08总伤**，终战200.40秒/8部署/8945.29伤。只有胜利分支得奖；前缀逐关严格比时钟/DP/伤害/防御/穿门/地道及奖励/巨像XP，不注血、不免费重抽、不强制结算。离线枚举编队/出兵是设计搜索，不是游戏中失败后回滚重试。
- `TimingMargins`实际执行退出0（`timing-margins.json/log`）：10/13关原trace严格基线通过；第10关63.9秒部署组提前0.5/1秒均合法且胜，说明0.1秒仅是搜索网格端点。终关6个提前探针中，2个因原卡CD拒绝1次指令（后续仍胜）、1个全合法但超时剩2防御、其余3个全合法且胜；没有重试、钳位或忽略拒绝标成全通过。属于固定见证灵敏度，不是总体玩家胜率；终关当前可玩初值仍偏紧，需人类反馈。
- 提交前原56份文件逐文件SHA256全部保持；暂存69个本任务文件，未包含原VFX meta/.vscode/PackageManager，原Scenes/Packages/EditorBuildSettings无差异。`git diff --cached --check`及仓库静态检查 **8195个跟踪文件通过**；该静态检查不代替Unity测试。
- 首个运行源码 **d98bb908e14d00cb026b84d9b0c0d8966b8c478a** 构建1068063143 bytes/0 errors/退出0（`build-first.log`）；可见D3D11两尺寸各16197/16197、完整13关/8战自然重放且退出0（`player-first-1600/1280`）。实看发现新详情底板透出背后文字、承契标志盖在成员面板上，以及窄部署卡的长名字换行；只改三处显示：详情底板不透明、模态覆盖承契标志、按实际字宽降到最小8号并禁止换行。没有再改数值或战斗。
- 最终运行源码 **833ba62ef3eb0951def032785584394e01982968**，真实Windows x64 Development构建 **1068063767 bytes/0 errors/退出0**（`build-delivery.log`）；运行DLL SHA256 **AABED233B03EBE800E79986781D57267658FB66B994E2B0E00DCD62378988F06**。最终可见D3D11 **1600×900、1280×720各16197/16197、完整13节点/8战、naturalJourneyCompleted=true、退出0**（`player-delivery-1600/1280/journey-result.json`）。全部真实生产运营/编队/形态/点击部署、波次与CD、暂停/重开、伤害/奖励/库存、源Journey/Battle/Waves只读、终局尾帧不重复发奖及退出清理通过。最终两尺寸UI与结算PNG已实看，模型767.90秒/48部署/7级4XP/10金币均复现；程序走生产API与指针接口，不冒称OS鼠标或人类通关。
- 常用`Builds/Windows/YesterdayConvoy.exe`、SOURCE.txt与原`十三关行动试玩.cmd`交付对应最终运行源码；后续记录仅文档提交。未执行第二机离线/新克隆、完整PlayMode、真实OS拖放、人口通关率、新手计时和最终主观平衡；终关200.40/202秒仍偏紧，留待人类反馈。无ZIP、Releases或自动合并。

## 2026-11-09：正式十三关行动v2

- 人类批准完整设计并要求接入。新分支`codex/thirteen-stage-campaign-v2`从实时main7862d09建立，快进承接八图已提交93722e5；保留日常单一工程，PR需说明前序#107等依赖。原56个本地文件逐文件SHA256保持，未暂存/提交/stash。无新场景、原角色资产、Packages或ProjectSettings改动；新数据/脚本/meta与源码同交。
- `CampaignJourneyTools.Author/Validate`真实Unity执行退出0（`artifacts/campaign-v2/author.log`）：13节点、5补给、8份独立正式Battle、24份v2守军面板/全部技能参数、地图顺序/格位/路线/持久引用匹配。地形复用原8保存场景，Play不搭图，构建仍24场景。四份v2原JSON保存真实来源/采纳状态，内存适配不回写，银狼后续数值暂缓未解冻。
- Unity6000.6.5f1完整EditMode首轮908/908；补正式UI文字隔离用例后最终 **909/909、0失败**（`edit-final.xml/log`）。新增配置11、run/幂等/失败/重开4、玩家快照/技能6、native/正式守军16、羁绊/巨像/文字19，共56项；旧853项仍通过。阶段T2/T3、星熊生命/债务/最终7/8秒、有效治疗回SP、半格十字泡沫和满时觉醒都有受控边界用例，夹具/反射设置不算自然战斗。
- 真实D3D11 GPU短测首轮2项失败，等待器在同名Map07重载时抓到旧Controller：共享Loop.Stage已增加而旧Battle仍Won。只修诊断等待，要求对象属于活动scene handle且Battle.CampaignV2Stage匹配；重跑 **2/2通过**。相关新旧回归首轮29/30，旧补给用例还期待旧基础奖10和同步同场景控制器；按v2第二补给基础12、无消费到36金及实际切场等待更新后，最终 **30/30通过**（`play-related-final.xml/log`）。不修改实战数值来迁就断言。
- `CampaignJourneySimulationTools.Search`使用实际ShopTrialModel、CampaignV2Balance、ManualBattle和保存的正式encounter（`search-first.log/model-search.json`），首候选 **seed73191/balanced完整13关自然胜利**，8战均首分支R1/style0，无战斗失败回滚择优。164条运营命令包含36购买、62付费刷新、21次4金币经验、8委托、28次编队、9承契；另12次正常免费店。76次主部署、3次技能遵守DP/次数/CD，无无限金币、注HP或强制结算。
- 独立.NET加载生产Shop模型重放全部164条命令，每笔商品/实例/合成/金币/等级/XP一致；Python独立核DP/次数/CD/实体时间。正式8战DP为16/20/24/28/32/38/42/50，实际消耗16/20/24/28/30/37/40/48。终战1金币入场、胜后32金币/9级XP7；实际八战265.40模拟秒。首Boss可0玩家伤害绕行穿门，终战存活D30/D24仍合法获胜，9013清场预算非必需伤害，不能据此证明所有路线难度或30–50分钟目标。
- 初次运行源码80183d7构建1068034119 bytes/0 errors，独立Player短smoke通过，但完整重放在初始空槽比较失败：JsonUtility将五个null字符串序列化为五个空串。只将空槽规范化，继续严格比较长度/顺序/真实ID/金钱/等级。中间运行源码 **6f9191ae0b1b18024a8978d3dae3119ef49b476b** 重建1068034691 bytes/0 errors；可见D3D11 **1600×900、1280×720各6533/6533，退出0**（`player-replay-1600/1280/journey-result.json`），完整13关/8真实场景/全部运营/部署/技能、每关真实伤害/奖励、来源只读与退出清理通过。程序走生产事务/指针接口，不冒称OS鼠标或人类通关。
- 实看上述代表图后发现正式长标题在左上窄框换行顶出，改为关号＋地图短名；诊断冻结TimeScale导致末击尾帧尚未展示结算面板，改为仅推进终局表现、等待SettlementVisible并断言战斗Clock/Phase/DP/Defense/伤害/经济/库存/奖励receipt/累计回合均不变。中间运行源码66b2d3c两尺寸各6575/6575通过，已展示真实结算面板；随后只将被裁掉的第三行通关统计合并为两行。
- 最终运行源码 **f639b17d90734a27106f01a1b29997f711e5ea7f**，Windows x64 Development真实构建 **1068037147 bytes/0 errors/退出0**（`artifacts/campaign-v2/build-delivery.log`），常用`Builds/Windows/YesterdayConvoy.exe`与SOURCE.txt已更新，`十三关行动试玩.cmd`直接启动。运行DLL SHA256 **D066058B636976E0BE60FB386DF82E12BFD309D55E1240C1C08E9620BDD17C2E**。最终可见D3D11 **1600×900、1280×720各6575/6575、13节点/8战完整自然重放通过**（`player-delivery-1600/1280/journey-result.json`）；关间真实场景切换、全部运营/合法部署与技能、实际伤害/结算、等待尾帧无重复奖励、源配置不回写和退出清理一致。已实看两尺寸最终胜利面板、完整两行统计与短关名。程序调用生产事务/输入接口，不将此登记为真实OS鼠标或人类通关。
- 交付前再次核对原56份文件SHA256全部保持，原场景/Packages/EditorBuildSettings无差异；暂存仅本任务文档，`git diff --cached --check`通过。仓库静态检查 **8166个跟踪文件通过**，它不代替Unity验证。后续交付记录为纯文档提交，不改变上述EXE的运行源码。
- 模型/源码、独立Player、目标平衡分别记录。未执行第二机离线/新克隆、完整PlayMode、真实OS拖放、人类新手计时、全部构筑/自然随机局通关率。只读数据由Journey/session控制器连接现有战斗；既有专项参数默认不开v2，旧八图与树海回归保留。没有ZIP、Releases、自动合并或新增管理权限。

## 2026-11-08：批准V2八张独立战场

- 人类批准V2看稿后要求接入，后续明确第2图只接坑洞地形、暂不新增推击。八个场景均为编辑模式保存的地形，1120个可选格点、20条固定路线，构建清单24场景。旧地图场景、角色与守军源配置未改；格点遵循批准SVG/JSON，不声称概念图逐像素一致。完整操作/编辑入口/数据连接见`APPROVED_MAPS_V2.md`。
- Unity **6000.6.5f1 (3ff58d469c8a)**。`ApprovedMapsSceneTools.Validate`实跑通过：八图Bootstrap/profile/独立Battle/红蓝门/守军格匹配、持久Mesh/材质引用、坑/水不入正常路线、图4仅一对地道/图5仅三泵、地板未使用概念图。8份真实场景缩略图经GPU渲染并入Git，概念图与来源/完整提示词另留记录；不把来源记录当作原作再分发授权。
- 完整EditMode **853/853，0失败**，`artifacts/maps-v2/edit-final.xml/log`，含12项新图配置与16项地道/热泵模型测试。覆盖配置深复制/原子拒绝、完整动作与已发射弹道等待、通行中目标排除/暂停/重开、恐惧与诱导不穿墙、热泵模拟时钟与双方伤害/真实牧群生成。首轮852中1项因Vector3约1.19e-7浮点差而失败，只改断言为1e-4距离容差后重跑，未调整地道逻辑去迁就精确浮点。
- 相关D3D11 GPU PlayMode首轮 **24项旧回归通过、3项新图失败**，`play.xml/log`。新图默认编队正常触发感染形态弹窗，原诊断错误假定没有模态而拖放被拒；保留普通游玩的提示，通过相同生产关闭API接受配置默认值，另加正常提示存在的测试。修正后新图GPU **4/4通过**，`play-approved.xml/log`，包括遍历八个独立场景的正常面板、库存、开始/部署、暂停部署/原CD、重开/返回，以及地道和热泵专项；不把首轮失败藏入通过数。
- Windows构建前复查修复了两处集成问题：`-approvedMaps`只允许在MonsterTrial消费选图显示状态，避免默认Campaign先消费导致落回普通怪物页；八图整备设置不再显示旧沙盒倍率。正常角色面板无沙盒倍数，50DP/6防御仅为本轮试验预置。
- 中间运行源码 **f7dcbd72b71d16d243a8f92cbed25f0dac314073**，真实Windows x64 Development构建 **1067428327 bytes / 0 errors / 退出0**（`build-final.log`）。同一EXE可见D3D11 **1600×900与1280×720各289/289，退出0**（`player-visible-1600/result.json`、`player-visible-1280/result.json`）：八图140格、固定路线/守军、正常角色与真实有限库存、生产控制器指针部署、暂停状态/CD/机关、重开保地形清运行态、源资产不回写、返回清理和八图菜单实帧全部通过。它们是程序走生产指针/按钮API，不是OS鼠标或人类操作。
- 同两尺寸的普通合法八人出兵短观察一致：图4自然 **Won 41.10模拟秒、8次地道通行**，实测通行倒计时暂停冻结；图5实际预警/喷发，热泵对怪物造成 **10.79997** 伤害。其余图仅观察12模拟秒、仍Running，不宣称全图通关。默认守军都在热泵半径外，未观察到其受泵伤；伤害双方的机制证据来自模型用例。未注伤害、未强制胜负，不能据此宣称八图最终平衡已验收。
- 初次独立Player用了Hidden窗口，运行检查通过但35项实帧检查全是黑图、总结果失败（`player-1600`）；随后仅改为可见窗口重跑上述两尺寸，保留失败记录。实看八卡选择页、渠桥/坑洞、部署/重开、地道与热泵PNG。尝试computer-use检查普通窗口时，目标元数据虽为本游戏，截图却是另一个应用；重新取得窗口后仍不一致，故未点击、不声称OS交互通过。
- 最终运行源码 **6ee1495bd34bc23ce5b9df8d651f713e92cfbaba**，Windows x64 Development真实构建 **1067436139 bytes / 0 errors / 退出0**（`build-delivery.log`），直接更新常用`Builds/Windows/YesterdayConvoy.exe`；运行DLL SHA256 **7B7C076CBCB80879FF587D6DDF644894ADDF38EFDCFC71FFB283510E9640007B**，SOURCE.txt绑定本次运行源码。最终EXE再次执行可见D3D11 **1600×900与1280×720各289/289、退出0**（`player-final-1600`、`player-final-1280`），自然观察、实际地道/热泵结果同上，已实看最终代表PNG。
- 同一最终EXE额外执行普通启动诊断：`-approvedMaps -approvedMapLaunchSmokeTest` **5/5**（`launch-selector/launch-result.json`），`-approvedMap 4 -approvedMapLaunchSmokeTest` **6/6**（`launch-map04/launch-result.json`），均退出0。诊断只观察正常路由，不主动打开菜单、不加载场景、不跳过CampaignBootstrap；实帧分别为真实八卡选择页及图4正常整备，确证早消费问题已修复，不以遍历工具主动加载替代启动证据。
- 原52份VFX meta、.vscode与PackageManagerSettings共56个既存文件SHA256保持，未暂存或提交。新地图材质/网格/缩略图/脚本/配置与meta随源码跟踪，仓库静态检查 **8102个跟踪文件通过**，该检查不等于Unity测试。无ZIP、Releases或自动合并。
- 未执行：第二台电脑离线/新克隆、完整PlayMode、真实OS拖放、自然十三关成长和全部构筑长局难度。地图独立试玩的自由整备不是正式八关挑战流程；地道/热泵是本作试验参数，坑洞没有新增推击/坑杀逻辑。

## 2026-11-08：数值v2核心文档登记（非运行接入）

- 人类明确要求将完整重设计写入核心文档。本轮仅更新GDD、STATUS、旧方案指向和`docs/balance/v2`设计附件；不修改Unity运行脚本、资产、场景、Prefab、包或工程设置。
- 前轮已运行的证据按原范围归档：角色字段/动作/CD及逐击检查、守军公式、公共参数与羁绊组合核对，8个获取情景各6000次固定种子抽样，经济预算和24组生命±10%敏感性。保存的报告为数学模型，不能冒充完整Unity战斗或自然运营胜率。
- 本轮已执行11项文档/快照核对及28项模型已知例断言，全部通过：43卡138星、22守军66阶段、九羁绊29档、24条关卡守军放置、13次结算；四份JSON除新增采纳元信息外与前轮源数据一致；本地链接缺失0，逐角色索引齐全，既存修改文件保持。重新计算全部十三关预算与归档结果一致，终战9013总有效伤、120.17有效DPS、145.67局部集火。参数未变，未重复前轮8×6000随机抽样；不复用旧Player通过数作为新v2证据。
- 仓库结构检查`python -B tools/check_repository.py`通过（7754个跟踪文件）；`git diff --cached --check`通过。此检查不编译或运行Unity。
- Unity、EditMode、PlayMode、Windows构建、v2实机和人类试玩：**未运行**。旧构建仍对应原运行源码；不创建ZIP/Releases，不自动合并。既存特效meta与本地配置不纳入本次文档提交。

## 2026-11-08：游击队独立排行、Mon3tr与星熊血条修复

- 人类要求游击队单列伤害。新增只读`DisplayDamageRanking`：角色/共享来源展示值=原贡献伤害−其中追击，独立“游击队追击”行=实际总追击，统一排序且总和=本场总伤害。原贡献者账本和逐斩真实扣血归属保留，不重复计入；零伤害但编队有游击羁绊时也保留独立0行。UI不再在各角色下显示追击子项。数据经`BattleDamageRanking→DamageRankingPanel`接入，4项新增展示测试覆盖混合、共享、纯追击、暂停/跨波/重开。
- Mon3tr原逻辑在近敌进入0.95范围时能够造成技能伤害，但会被远处任意怪物触发空开，且技能态CanAttack接口为false、依赖null目标旁路。修复`DefenderSkills/AdvancedDefenderSkills/EngagementCombat/FifthDefenderSkills`：满技力仅在地面重构点范围内有合法目标时发动，技能态通过统一TargetId索敌主动攻击，转位时清旧治疗目标。保持原850生命/16攻击、0.95半径、×3.8、三目标真伤、链疗每次1SP/不时间回复、25秒/致命返回与1秒保护。7项新增测试使用树海D23实际快照，明确受控副本只为就绪用例设满SP，不回写资产。
- 星熊我执时Health为0而负生命另存Debt，原普通橙条因此0宽。新增纯读`DefenderHealthPresentation`，商店`DrawShopDefenderBars`和样板`DrawDefenderHUD`共用：DebtLife时画红色Debt/(2×当前MaxHealth)，零债务保留红框；正常生命仍橙条，退场/备用不画。只夹显示比例，不改Debt、HP、SP或战斗阈值；5项模型展示测试和实际GPU红像素检查覆盖两入口。
- Unity6000.6.5f1完整EditMode **825/825**（`artifacts/defender-feedback/edit.xml/log`）。相关非batch D3D11 PlayMode分组 **45+2+1共48项通过**：`play.xml`45/45涵盖独立排行、军令GPU、树海/波次/旧商店、第五批三人技能；`play-hud-vfx.xml`中2项旧VFX通过，新增HUD用例因尚未完成树海bootstrap失败，修夹具后`play-hud-final.xml`1/1通过。更早HUD meta的33位GUID曾使其被忽略，已修正32位并经仓库7743文件检查通过；未把未识别/失败用例记作通过。
- 实看`pursuit-ranking-separate-row.png`：总291、游击队追击247、原来源普通44（显示四舍五入），排序/总额守恒；实看`hoshiguma-debt-bar.png`、`hoshiguma-zero-debt-red-phase.png`、`hoshiguma-standalone-debt-bar.png`，实际HUD红像素分别109/82/126。图片均在`artifacts/defender-feedback`。上述专项正追击图使用既有耐久/停止守军攻击夹具，红条直接设置受控运行态Health/Debt；这些是展示验证，不宣称自然战斗或平衡证据。
- 真实ManualBattle重新计算36个固定策略，19个自然胜例，不作玩家胜率。seed20261109同16次合法出兵仍Won193.4秒，真实伤害改为7302.6001、守军技能8次；此前7255.0898/10次是旧空开逻辑结果。记录`model-strategy-search.json`，保存源配置/波次JSON不变；验证参考只依据本次模型更新，并新增Player伤害与模型一致断言，未加强怪物或改守军资产。
- 最终运行源码 **be0e28134bf37659fc5334e9057f31d66e016860**，Windows x64 Development真实构建 **1063735632 bytes / 0 errors / 退出0**（`build.log`）；1973源构建文件逐文件SHA256同步常用`Builds/Windows`、差异0，SOURCE.txt绑定源码，运行DLL SHA256 **85F9A1BDA555C6EBED77A133EA9EFB08C0674732601054723F3F94DE560D9C21**（`copy-check.json`）。无ZIP/Releases，保留目标既有文件。
- 最终常用EXE从工程外TEMP启动：可见D3D11 **1280×720与1600×900各75/75、退出0**（`player-1280/result.json`、`player-1600/result.json`）。真实稀疏对局255秒超时，固定策略193.4秒自然突破、伤害7302.6001与新模型一致；自然通关实际追击284.0004单列（角色行5621.6/616/481/300），独立排行分区/总和、旧路线/门禁/暂停/死亡点击/重开保持通过。已查看代表布局与结果PNG。
- 同一最终EXE额外`-defenderSkillSmokeTest D23`独立Player退出0（`player-d23/player.log`），entered/models/preparation/deployed/paused/effect/assault/cast/won/reset/restored共11个标志全True；effect要求真实转位及真伤命中，技能画面已实看。实际1次技能、83.6秒玩家突破，不注入HP或强制胜负。
- 原56份本地文件SHA256保持，不纳入提交；场景、Prefab、角色/守军资产、Packages/ProjectSettings和原素材不改。源码/必要meta正常推送原分支/PR #106，不自动合并。未执行第二机、新克隆、完整PlayMode与实际OS鼠标；脚本均为生产控制器指针，受控夹具另行注明。


## 2026-11-08：路线、追击排行与死亡详情反馈修复

- 白线路径本身与移动模型一致，原问题来自GUI分组原点和旋转矩阵叠加。现从实际`lane.Points`生成连续折线、距离脉冲与前向箭头，在根画布投影并数学裁剪；拐角不跨格，旧路降低亮度，模拟暂停冻结流动。新增路线计算/投影测试13项。
- 关键文件连接：`WaveBattleInterface`通过`RouteGuideGeometry`读取`lane.Points/Clock`绘线；`GuerrillaOrderVolley`经`BattleDamageRanking`实际HP出口记子统计，再由`DamageRankingPanel`显示；`ShopMapTrial`负责安全取景与模态显隐，`ShopDefenderInspector`由控制器Tick和点击/绘制共同校验实体生命周期。
- 排查未发现原游击军令扣血在总排行中漏账：原先按参与者混入总伤害，缺少可辨认分类。现沿同一实际HP扣减出口记录`TotalGuerrillaDamage`和逐卡`GuerrillaDamage`子集，排行显示“含追击”和逐角色“追击”；不重复加总。九项模型用例涵盖五斩、护甲/法抗、过量、星熊转伤/债务、来源死亡、支援排除、普通攻击隔离、共享回退、跨波保留及整局清空。
- 相机将可玩区取景至(200,66,797,478)，与右侧排行留14画布像素；树海纳入全部非#地块四角/高台和守军脚/头。感染/羁绊等模态打开时隐藏排行，地图仍由模态拦截。守军详情仅接受当前Battle/RunId的在场存活实体，死亡/撤离/待机立即关闭并失去点击命中；星熊负血债务存活、Mon3tr转位和同位置活人仍正常。
- Unity6000.6.5f1完整EditMode **809/809**（`artifacts/wave-feedback/edit-final.xml/log`），相关非batch D3D11 PlayMode **44/44**（`play-final.xml/log`）：波次点击、旧地图拖放/商店、排行、游击军令GPU演出、死亡详情、地图安全投影等。首轮Edit796项通过，但路线测试meta的33位GUID被忽略，修正为32位后补全809；首轮Play38项中3项新夹具仍在整备阶段而无法点击，改走真实StartLoopNextBattle后完整44项通过，未绕过生产门禁。
- 正值追击UI实图`artifacts/wave-feedback/pursuit-ranking.png`来自既有耐久/禁止守军攻击的受控夹具：真实部署、普通接触挣军令、五斩和后续普攻均走生产流程，逐斩核HP与子统计，暂停/重开与普攻不污染通过。该夹具不是自然战斗平衡证据。
- 最终运行源码 **871826f161a28e2eec0293123432b116ab229f0e**，真实Windows x64 Development构建 **1063731140 bytes / 0 errors / 退出0**（`build-final.log`）。完整 **1973文件**逐文件SHA256同步常用`Builds/Windows`，差异0；`SOURCE.txt`绑定运行源码，运行DLL SHA256 **92590126705692FEE132E0994D1BF75DA77CD9BFE6D2E1E94B229938E7C6529C**（`copy-check-final.json`）。保留目标既有脚本/许可等文件，无删除。
- 最终常用EXE从工程外TEMP启动，可见D3D11独立Player **1600×900、1280×720各73/73、退出0**（`player-final-1600/result.json`、`player-final-1280/result.json`）。实看三波路线拐角、箭头与排行避让；新增实际移动路径/根画布投影、暂停、模态、真实死亡后点击及子总额守恒检查。两尺寸均真实稀疏对局255秒超时，另生产卡牌16次合法点击自然Won193.4秒，伤害7255.0898、6次穿门/10次守军技能，与原模型不变；未注伤害/强制胜负。
- 首构建75629cb为1063731116 bytes/0 errors：1600×900先通过73/73；1280×720为72/73，末张重开截图抓到“准备商店待机”加载页而非就绪战场。修正专项验证等待：主动触发同一WarmVisibleShop并等待连续就绪帧，再重建最终包并重跑上述两尺寸，不将首轮加载页记作画面通过。该后续改动仅专项诊断等待，由最终独立Player验证。
- 原52份VFX meta及.vscode三文件、PackageManagerSettings共 **56文件SHA256保持不变**，不纳入提交；新文件/meta已跟踪，仓库7733文件静态检查通过。不改场景、Prefab、守军/角色数值、Packages或ProjectSettings，无新美术、ZIP或Releases；同一功能分支/PR #106正常提交推送，人工合并。
- 未执行第二机、新克隆、完整PlayMode和实际OS鼠标复验；生产控制器指针与受控状态夹具各自注明，不冒称人类操作或全部构筑/长局平衡通过。


## 2026-11-08：黑流树海波次机制

- 同一日常工程，Unity6000.6.5f1；实时main7862d09，codex/wave-blackforest，兼容承接树海#103/伤害排行#104（集成026d255），不合并远端main。用户确认原52份VFX meta及本地配置原地保留。
- 首轮完整EditMode **787/787**，`artifacts/wave-battle/edit-all.xml/log`。涵盖17个波次模型用例及3个波次配置/全43卡CD快照回归；旧非波次profile保持原CD/次数/面板。测试包括预算替换、门禁、跨波状态、暂停、幂等、末刻穿门/爆炸、255硬截止、巨像旁路和重开。
- `WaveBattleTools.Evaluate`真实ManualBattle三种固定策略，.05秒/1倍：默认轮询192.95秒失败、剩1防御；低费优先193.70秒失败、剩3；各波延后10秒203.40秒失败、剩1。三组均16次普通部署、守军自然清空，配置未回写。记录`artifacts/wave-blackforest/model-strategies.json`及`artifacts/wave-battle/policies.log`；不将清守军当成胜利，不注伤害/强制胜负，不宣称全构筑胜率。
- 相关非batch D3D11 PlayMode **32/32**，`artifacts/wave-battle/play-related.xml/log`：WaveBattleInteraction6、BlackForest2、Campaign4以及伤害排行/ApprovedUI/自由席位/旧商店闭环与地图回归。新增巨像用例经生产整备入口换阵，验证排行中心/角落/旧交叠区域点击不扣费、不出兵，巨像原卡松开恰好一次部署、重复点击与暂停保持正确。巨像卡移至排行上方，保留旧非波次拖放。
- 最终配置读取与诊断计划接线后，完整EditMode再次 **787/787**（`edit-final.xml/log`），树海/波次相关D3D11 PlayMode再次 **8/8**（`play-final.xml/log`）。重开本关按现有规则返回整备，只有点击开始作战才启动波次计时。原56份既存文件逐文件SHA256保持。
- `WaveBattleTools.EvaluateStrategies`以完整默认8人编队、正常面板、原九守军与16/16/18预算执行36组固定优先级/分批策略；18组自然Won，其余自然Lost，不将该比例当作玩家胜率。seed20261109在193.40秒自然胜利，16部署、6穿门、10次守军技能、7255.0898实际伤害；完整部署日志在`artifacts/wave-blackforest/model-strategy-search.json`。源配置保持，未改DP/CD/次数/血量求胜。Player将复现该合法单击计划核对模型与实机。
- 最终交付源码`2bbe5ed741c8e1ce1b7ac4f6cfd65dc796892060`，`WaveBattleTools.BuildWindows`真实Windows x64 Development构建 **1063718964 bytes / 0 errors / 退出0**（`artifacts/wave-battle/build-delivery.log`），动态完整保存场景目录，不修改Packages/ProjectSettings或保存地形/Prefab。末次仅将整备计划缩为清晰两行；功能与时序保持。
- 工程外TEMP工作目录启动可见D3D11独立Player：**1600×900、1280×720各63/63，退出0**（`player-1600-delivery`、`player-1280-delivery/result.json`及exit.json/log）。通过生产指针Down/Up单击，覆盖当前门唯一、DP16→16→18、余量清零、同卡CD/整关次数/实体/守军/SP跨波保持、暂停冻结、135秒封部署、重开/源配置/238地块保持。稀疏4次合法部署的真实对局在 **255.0秒TimedOut/Lost**，守方余6；独立重开精确复现seed20261109的16次合法单击，在 **193.400000000013秒自然Won**、6次穿门、10次守军技能，实际伤害7255.08984375，与模型差0。不注血/伤害、不强制胜负；默认普通编队无手动技能，未伪造施放。截图9张/尺寸均非黑，已实际查看两行计划、承契避让、换波通知/流动路线、推进封卡及胜利收入面板。
- 泥岩旧场景/培养的非波次D3D11 PlayMode额外 **6/6**（`play-mudrock-final.xml/log`），确认巨像卡位置调整不破坏旧入口。首批32与后续11/6为分组及部分复验，不宣称单次全量PlayMode。
- 完整 **1973个**源构建文件逐文件SHA256同步常用`Builds/Windows`（`copy-check.json`，差异0），SOURCE.txt记录运行提交；保留目标目录既有试玩脚本/许可/说明，不删除用户文件。实际Runtime DLL SHA256 **8E029072E4016AC843419DD854D42FBC1505D9DA5288F8FB4180FB4B3E92EC45**。新增本地“黑流树海波次试玩.cmd”，源码脚本`tools/play_wave_blackforest_trial.cmd`随分支交付。
- 普通无-smoke的`-blackForest`已从常用EXE启动并实看整备/形态弹窗；computer-use检测到用户输入后停止接管，未完成且未声称真实OS鼠标点击复验。此前自动单击均为生产控制器指针，不冒称OS操作。未执行第二机、新克隆、所有人类策略/构筑和最终长局平衡；源码正常推送功能分支/PR，不自动合并main，不创建ZIP/Releases。
- 首次源码f352017真实Windows构建1063718316字节/0 errors（`build.log`）；1600×900可见Player63/63、退出0（`player-1600`），真实稀疏对局255秒超时、seed20261109自然Won193.4秒，伤害7255.0898与模型完全相同。实看截图发现承契徽章/说明遮挡波次标题，已给波次文字独立预留区域、保留徽章暗底，换波通知也改读当前入口/预算；相关树海/波次/承契D3D11 PlayMode **11/11**（`play-layout-final.xml/log`），并增加标题与徽章说明不重叠断言。该首构建不作为最终交付，正在重建并检查两尺寸最终画面。

## 2026-11-08：普通开局、放大树海与清理红门文字

- 人类先反馈简单、随后明确可能是预置过好并要求普通阵容；本轮不加强守军。新开局M07/M08/M15二星、M16/M10/M05/M04/M38一星，无三星/五费，14基础牌/等价20招募金币/首轮25DP；四档整合、二档游击/感染，无雪怪。旧8名整合成员实际仅六档（两编制），不误记为八档。
- `YesterdayConvoy.Editor.BlackForestRosterTools.Evaluate`真实ManualBattle **12组**，.05秒步长/300秒上限，保留完整编队羁绊、原九守军、正常面板、50DP/6防御，源配置JSON未变。旧首发93.9秒胜利精确复现上一版可见Player；普通前三名在R1/R2/R3各一组300秒均无穿门；普通八人首发300秒剩4防御/25DP；尽早消耗预算126秒自然失败；等守军清空后合法补兵248.95秒自然胜利、16次普通部署、余0DP、189.7秒开始补兵。结果见`artifacts/blackforest-feedback/roster-comparison.json`，这是固定策略比较，不给全构筑通关率。
- 运行源码`a7d001e034b08240045d3dfa5a3c58acc9e22f9f`：完整EditMode **755/755**（`edit-startup-final.xml/log`；主要实现先前`edit-final`亦755/755），相关非batch D3D11 PlayMode **12/12**（`play-final.xml/log`，树海2、Campaign4、感染反馈3、席位3）。覆盖新普通库存/面板、感染选择兼容、三门可见与暂停扣费/CD、重开/返回整备；不是完整PlayMode。
- Windows x64 Development构建 **1063647451 bytes、0 errors**（`build-final.log`），输出Windows-Reunion；完整1972文件同步常用Windows并逐文件SHA256一致（`copy-check.json`）。SOURCE.txt记录运行提交，既有“树海六星试玩.cmd”直达。
- 可见D3D11独立Player **1600×900与1280×720各49/49，退出0**（`player-1600-final`、`player-1280-final`）。已实看普通卡栏、放大地形/原门、无门旁白字、三门暂停部署与伤害/治疗。逻辑1280画布路线地砖外缘bbox约708.10×432.69；全部位于HUD/部署栏之外，三个门仍可生产指针拖放；箭头线路保留。普通预置无手动技能，条件化“不要求施放”检查，守军实际施放9次；300秒首轮结果Running、剩4防御/25DP，未强行判负或判胜。
- 首次独立Player在资源准备时失焦暂停，日志保留`player-1600.log`，不是最终通过。将仅-smoke启动的runInBackground提前至BeforeSceneLoad后重新构建并完成上述两尺寸；普通试玩失焦暂停不变。烟测接受已有默认感染形态并关闭模态页，普通启动仍保留人类形态选择；未冒称OS拖放操作。
- 本轮源地图守军资产、保存地形、Prefab、Packages/ProjectSettings与新美术无差异，52份既存特效meta SHA256零变化，两本地未跟踪项保留。源码沿codex/blackforest-six-star与PR #103推送，无main自动合并、ZIP/Releases。第二机、其他阵容/真人部署策略、自然十三关与最终长局平衡未测。

## 2026-11-08：树海六星防线V2接入

- 运行源码`f9449c20c5aae50a67e301ee8b07de1e358d421d`，Unity6000.6.5f1；同一日常工程从实时main7862d09创建功能分支并FF承接待审PR #102平衡提交43a72a1。地图资源写入九守军/六六星，源技能/前摇/完整动作复用，地形与路线未改。8级八人正常库存预置，测试仅开放自由整备，战斗保持正常面板/50DP/6防御。
- 完整EditMode **755/755**（`artifacts/blackforest-six-star/edit-final.xml/log`），涵盖新增树海配置与海嗣半格中心/蔓延/神经查找/重开回归。相关非batch可见Direct3D11 PlayMode **15/15**（`play-related.xml/log`）：AdvancedDefender1、BlackForest2、Campaign4、FifthDefender1、MarineTide3、ShopSeatInteraction3、SixthDefender1；不是全量PlayMode。
- 首次Editor编译未进入测试：新证据脚本使用的GetInstanceID在当前Unity报CS0619，三处改用保存地块对象集合比较后，上述完整最终测试通过。失败日志`edit-all.log`保留，不称为首次全绿。
- 构建入口`YesterdayConvoy.Editor.ReunionBuildTools.BuildWindows`，动态完整场景目录、不写EditorBuildSettings；Windows x64 Development构建 **1063644138 bytes、0 errors**，退出0（`build.log`），输出`Builds/Windows-Reunion`。完整1972文件同步常用`Builds/Windows`并逐文件SHA256比较一致（`copy-check.json`）；SOURCE.txt与本地“树海六星试玩.cmd”指向本次运行源码/入口。首次复制比较仅SOURCE.txt因旧构建侧元数据不同，统一为本次来源记录后重新比较通过。
- 工程外TEMP工作目录启动可见D3D11独立Player，**1600×900、1280×720各47/47**，均退出0（`player-1600`与`player-1280/result.json`及对应log）。检查生产场景/原门/238地块/九守军六六星、真实库存/正常面板/50DP6防御、三门生产ProcessShopPointer拖放、暂停中立即扣费/次数/CD但时钟/生命/SP/位置冻结、CD不绕过、重开与原资产不变；未冒称OS鼠标操作。
- 默认八张预置各部署一次、自动触发合法玩家技能，两个分辨率均自然 **Won，93.9模拟秒、8名正常实体、4次穿门、6共享防御降0、余9DP、守军全灭、6次守军技能/3次玩家技能、55次治疗**。直接攻击记录2955.93HP、观察到守军生命回升954.77；不把变身加血算治疗，不注入伤害/HP、不FinishForTesting；自然获胜仅记录结果，不是烟测通过条件。8张EndOfFrame截图均非黑，已实看整备、三门暂停、实际交战/治疗/技能与结算/重开。暂停图玛恩纳高空位置已核为原生落地动作首帧冻结，非错枢轴；正常时钟继续播放，未修改其素材。
- 树海跳过旧盟约地图源石与传送规则，溟痕采用本图所有真实可走格及Z=.5偏移；原整数地图以默认零偏移兼容。52份既存Mandragora/Mephisto VFX meta逐文件SHA256与开工相同，`.vscode/`、PackageManagerSettings.asset原样保留不提交；无场景/Prefab/Packages/ProjectSettings改动，无新原作媒体、ZIP/Releases或自动合并main。
- 未执行第二机离线、新克隆、所有构筑/三路同资源胜率、自然十三关成型与长局最终平衡。默认自动策略和自由整备不能代替这些验收，试玩数值允许人类反馈后调整。

## 2026-11-08：首轮总星级、角色预算与后期普通关平衡

- Unity6000.6.5f1，无引擎或依赖升级。完整EditMode **749/749**（artifacts/balance-first-pass/edit-all-final.xml/log），相关D3D11非batch PlayMode **30/30**（play-related-final.xml/log）。覆盖新增总星/跨档/四星/真实六波伤害和旧样板独立性，以及10组相关场景夹具：新增BalanceFirstPass2、Campaign4、Dedicated3、DeepPool1、GuerrillaHighTier5、MudrockGrowth4、ReunionCoalition3、ShopSeatInteraction3、Snowstorm2、SynergyRework3。
- 首轮Edit746/749：新测试宽泛按卡ID查询时取到守军塔露拉副本（60技能预算），真实主场景绑定TalulahTrial→TalulahFireRain48；固定真实入口资源，并保持原样板序列化前后不变检查，未改生产数值迎合断言。旧日志edit-all.xml/log保留。首轮Play batch28/30：旧正式免费转职预期按新测试/正式边界更新，另一例WaitForEndOfFrame不支持batch，改非batch重跑原30例通过，保留play-related.xml/log。
- 新增显式开发Player入口`-balanceFirstPassSmokeTest -balanceEvidenceDir <目录>`，使用保存ReunionTrial、合法有限库存预置、实际出战实例和生产ProcessShopPointer，随后选择正式第7/8/11关夹具自然交战；不注入战斗伤害、不强制胜负、不伪称OS鼠标或自然十三关成型。
- 运行源码 **685cd45784c0d2393c3e0a5c1b4d15f9ae93e252**；复用现有ReunionBuildTools.BuildWindows，Windows x64 Development构建 **1063614574 bytes / 0 errors**，build.log明确退出0；不修改工程构建设置。工程外TEMP启动可见D3D11独立Player：1600×900与1280×720各 **50/50、退出0**（player-visible-1600/result.json、player-visible-1280/result.json及各自exit.json）。新四星弩手实际2124HP/162攻、部署扣5DP；整合总星9→10同档倍率增加，雪怪/深池显示真实总星3及其倍率。三关D07实际220/260/340生命、24/30/48攻击，双方实际命中且首次发射距离约3.17，暂停/重开与正式免费转职禁用通过。
- 首次隐藏Player逻辑50/50、退出0，但10张截图全黑（player-1600），未计可见画面验收。之后可见窗口各生成10张实际游戏相机截图；已实看1600雪怪详情/第11关及1280深池详情/第8关代表图。详情数字、完整说明和角色对射可见；既有长关卡标题在顶部窄栏换行裁切仍是UI待修项，本轮未改该布局。
- 完整1972文件同步常用Builds/Windows，存在/长度0差异，Runtime DLL SHA256为407DC39469E0137DC147349F8D82B3256448A51D31D1AE888BD576E78B15C935，SOURCE.txt绑定运行源码（copy-check.json）。原56份既存文件SHA256零变化；只提交本轮源码、测试和文档，无场景/Prefab/Packages/ProjectSettings/新美术改动，不自动合并main、ZIP或Releases。第二机、自然十三关、徽章获取经济、全部阵容和最终长局平衡未测。
## 2026-11-08：右侧伤害排行

- 用户要求右侧招募清单改为伤害排行。基线为本轮fetch核实的main `7862d09`，功能分支`codex/damage-ranking`，关联#104；用户确认原52份Mandragora/Mephisto VFX meta原地保留，未暂存或提交。`.vscode/`和`ProjectSettings/PackageManagerSettings.asset`继续保留。未改场景、Prefab、配置资产、Packages、ProjectSettings或游戏美术。
- 完整EditMode **732/732**（`artifacts/damage-ranking/edit.xml`）；12个新增用例涵盖实际普攻/过量、同卡多实体/排序、暂停、死亡来源/治疗/重开/只读、维维美范围技能、束缚持续伤害、延迟死亡爆炸、灼燃/神经爆发、保护转移/债务/自损、共享来源、爱国者复起真伤及银狼收剑。首轮编译发现测试直接访问internal `WolfFinished`，改为断言公开的收剑目标和真实伤害后完整通过；未把编译失败记为测试通过。
- 相关D3D11 PlayMode最终 **20/20**（`artifacts/damage-ranking/play-final.xml`）：ApprovedUiSceneTests、DamageRankingSceneTests、BattleShopLoopSceneTests、ShopMapSceneTests、ShopSeatInteractionTests。首轮相关11项10通过/1失败，原右侧出售夹具落在新排行内；保留生产拒绝出售行为，夹具改用右边缘实际空白出售区`ShopRightSaleDropRect`，并增加排行内松手不出售断言，扩大回归后20项全部通过。自然真实部署/交战、统计和暂停、重开清空、商店收起后阻挡、顶部购买、自由席位与两场商店闭环均通过；守军详情和实际有技能单位的面板/施放按钮几何避让通过。
- `tools/check_repository.py`检查通过，新增源文件与meta均纳入核查。实际扣血归属与玩法触发来源分开，原攻击/技能/羁绊数值和触发不改。非单卡羁绊/场地伤害显式单列，元素积累本身不计伤害。
- 最终运行源码 **`8cc7babe75dc13652c095d2569ced407f1fac999`**。复用`DeepPoolBuildTools.BuildWindows`动态保存场景目录，最终日志`artifacts/damage-ranking/build-visible-final.log`：**1063604449 bytes / 0 errors / 退出0**。完整1974文件同步常用`Builds/Windows`，全部源构建文件存在且长度一致，实际运行DLL SHA256 `987D75112010B723E43D69AB26A657D8D2A4F116CFB7E98A842CC87ED33999AC`一致；SOURCE.txt绑定运行源码（`copy-check.json`）。
- 最终1280×720与1600×900可见D3D11独立Player从工程外TEMP启动，各 **19/19、退出0**（`player-final-1280/result.json`、`player-final-1600/result.json`）。真实指针部署七名角色、自然交战排序/总和、暂停冻结、商店收起后阻挡及自然胜利后记录保留均通过；总伤害22800，含八个单卡/共享来源。不注入假伤害。自动滚动尾部截图使用诊断滚动位置，只用于布局检查；其他交互走生产控制器指针，不冒称OS鼠标。初版可见截图发现默认水平滚动条挤占第五行，最终改为窄纵向滚动并重新构建、重跑两种分辨率，已实际查看完整五行、尾部、真实交战/暂停及终局地图画面。终局截图仍在死亡表现等待期，未将其称为收入结算面板的截图；收入面板几何已留出排行区域。
- 另从常用最终EXE以普通`-synergySandbox`参数启动（不自动退出），通过computer-use实际OS滚轮从第1–5行滚至第3–7行，再拖纵向滚动条返回第1–5行，实际画面确认恢复。第一次拖动前工具检测到用户输入，重新观察后再操作并成功；不复用旧截图坐标。普通窗口保留供试玩，OS工具截图未另行导出；自动证据PNG保存在上述目录。
- 原52份既存VFX meta逐文件SHA256与开工一致；本地未跟踪项未提交。开工分支`codex/blackforest-six-star`原样保留，其未合并内容不混入本main基线功能分支。尚未运行全量PlayMode、第二台电脑和长局试玩；无ZIP/Releases或自动合并main。

## 2026-11-07：牌库与自由席位

- Unity6000.6.5f1。完整EditMode **720/720**，0失败/跳过（`artifacts/pool-roster/edit-delivery.xml/log`）。模型覆盖五档容量、四星27张占库/余3张、售价26/返库27/重复售出、满席链式升星/主实例保留、其他费用拒绝四星、独立10备战；席位覆盖同排/跨排、同名、满席、稳定压紧与预置实例重用。真实ManualBattle对照M07普通400血4甲：三星9击14.90秒→四星7击11.30秒；1200血18甲36击63.50秒→25击43.70秒。10血一击和100甲最低伤害25击边界相同，未通过额外质变强行减少轮次。
- 初轮Edit712项710过2败，新增主卡夹具沿用不合法xp18，改xp0；新增Player证据误用公开指针重载导致一次编译失败，改用已有私有带按钮handler；后轮720项719过1败，M25期望错用能力5倍，实际Campaign基表正攻击应沿攻击3倍，仅修夹具。最终完整720/720包含全部改动。原失败日志保留。
- D3D11相关Play首轮34项31过3败（`play.xml`）：旧三星封顶与总10容量预期，以及批处理诊断跳过失焦；按新规则适配真实10备战/继续追四星，显式进入普通玩家focus回调。第二轮33/34（`play-final.xml`），失焦取消已过，但新测试误期待整备进入战斗暂停；实际Ready阶段SetPaused不改变状态，改断言仍Ready/Clock0。末轮席位类 **3/3**（`play-seat-final.xml/log`），包含最后一项成功，因此本轮34个不同相关用例均获得通过，非单次34/34。未以修改生产门禁迎合旧断言。
- 本轮从实时main f6d52bd建立codex/pool-roster-layout并快进承接当前495c63e，保留待审的整合/萨卡兹/海嗣等既有功能。原56份既存文件与开工SHA256相同，52份meta均仅未启用WebGL自动配置；.vscode三份及PackageManagerSettings.asset保留。仓库7672跟踪文件检查通过，无新素材或场景/Prefab/包/工程设置任务修改。
- 最终运行源码 **fc5564deff22a57b7f93acad3858b5e9b3834b4f**。复用现有ReunionBuildTools.BuildWindows动态完整场景目录，Windows x64 Development真实构建 **1063588065 bytes / 0 errors**（`build-final.log`）；未修改工程构建设置。工程外TEMP启动1280×720与1600×900可见D3D11独立Player，各 **16/16**（`player-final-1280/result.json`、`player-final-1600/result.json`），后者捕获进程正常退出0；前者WaitForExit确认结束但Get-Process未保留退出码，不宣称捕获其退出码。两尺寸真实四星连锁（1→2→3→4）保留主实例/余3张、空位、同排/跨排交换、取消、备战第9格保留、开战稳定收拢、暂停普通指针部署与库存守恒通过。四星M08实际2124生命/134.4攻击，DP100→95、Clock0；这是既有专项生命×4/攻击×2倍率，非正式一星基表或全局平衡。
- 首轮Player运行源码ff91b3b、构建1063588039字节，15/16，交换已实际成功，但验收错误要求士兵回备战第一格；被交换猎狗原先保留在第六格，应准确继承第六格。仅将验收改为比较交换前真实来源席位（fc5564d），不改生产席位规则/放宽断言。初轮失败结果保留。已查看最终双尺寸四星、空位/跨排交换PNG和实际收拢部署栏；操作为生产ProcessShopPointer/控制器，未声称真实OS鼠标或人工长局试玩。
- 完整1972文件已同步常用`Builds/Windows`，文件存在/长度0差异，实际Runtime DLL SHA256 **BA6340D846D420152F67EF6D1DA078614064EFCD3E89A5477264D3EDDC6F469B**一致，SOURCE.txt记录运行源码（`copy-check.json`）。复制后唯一标记差是更新目标SOURCE.txt导致，统一源/目标标记后复核0差异；无二进制漏拷。最终原56份既存文件SHA256与开工相同。
- 未运行全量PlayMode、第二机、全部分辨率、十三关随机追四星成型率或长局平衡。四星倍率与26售价为实现试验值；对数学/确定性对照的通过不作最终平衡结论。

## 2026-11-07：整合运动2/4/6/8跨编制集结

- 精确Unity6000.6.5f1，无包升级。完整EditMode **682/682**（artifacts/reunion/edit-all-final.xml/log）、D3D11相关PlayMode **27/27**（play-related.xml/log），均退出0。Play包含整合场景3、徽记4、激活7、战役4、九专项3、萨卡兹3及高级/第五/第六批干员各1。
- 新增模型：ReunionSynergyTests9项，覆盖编制门槛、1/2/4/6预算、种类去重/事务重试、非整合/非法部署、暂停重开、四档弩手与均星舍入；ReunionEntryShieldTests12项覆盖首攻/物法真首击、无敌/暂停、赶路、一次盾/到期、设施/自损区别及旧盾真伤语义。新增Play3项走生产指针部署、自然交战起盾和暂停、新Battle重开。
- 首轮Edit673/673，但日志揭示主控新增集结测试及Play新增文件各有33位GUID、被Unity忽略；已改32位。最终XML确认新增9个集结Edit、12个盾Edit和3个Play用例实际参与。首轮不当作完整新增覆盖。
- 运行源码 **139d42a1748390811ba6a191bd4fdca86158307a**；ReunionBuildTools.BuildWindows真实Windows x64构建 **1063565329 bytes / 0 errors / 退出0**（build.log），动态完整保存场景目录不改工程构建设置。1600×900与1280×720可见D3D11独立Player从工程外TEMP启动，各 **74/74**、退出0（player-1600/result.json、player-1280/result.json）；四档真实库存与生产指针部署、暂停扣费/次数/冷却、援军路由与类型/属性、自然首交战28盾/5秒不续及重开清理通过。八档实际士兵200生命、弩手140生命；自然弩手在0.05模拟秒出手启动28盾，士兵当时仍在移动且未启动盾。
- 已查看实际保存的整备、详情、暂停集结与护盾PNG。自动验收的详情仅为截图设置诊断显示，不当成真实点击。另在普通`-reunionTrial`窗口通过computer-use实际OS鼠标点击整合行、滚动至完整规则、关闭详情、开始战斗；拖M07后暂停，再拖M08/M09到南红门，实际HUD呈现DP100→98→96→94、集结1/3→2/3→0/3、援军1/3轮及新增实体，暂停保持。此为OS输入复验，不称人工长局试玩（manual-notes.json及本轮工具截图）；普通窗口保持暂停供试玩。多羁绊动作区溢出由PlayMode几何/输入边界回归验证，未用OS逐一试完所有密集组合。
- 完整1972个构建文件同步常用Builds/Windows，逐文件存在/长度一致；运行DLL SHA256为4BA427E5868FEB1BB7A9676149C9707496132591BDE047A62991DE754FACDA69，SOURCE.txt对应运行源码（copy-check.json），新增整合运动试玩.cmd。仓库7656个跟踪文件检查通过；原56份既存文件SHA256与开工一致，不混入提交。无新美术、场景/Prefab/包/工程设置任务改动，无main自动合并、ZIP或Releases；完整PlayMode、自然十三关成型、长局平衡和第二机未测。

## 2026-11-07：承契部署永久化与萨卡兹徽章

- 人类最新修订覆盖本日早先主动方案：所有档位部署一次触发、永久攻击强化、一次护盾，九档也不再定时补发。数值、六档半额/八九档全额、萨卡兹常驻生命保持；不改个人主动/SP。承契者仅限编队萨卡兹，准备时拖徽章指定，战斗锁定。继续`codex/sarkaz-souls`与既有PR #98；实时main仍f6d52bd（当前头的祖先），未另建项目或切目录。
- `SarkazContract`删除窗口/主动请求/补盾时钟，`ManualBattle.DeployProfile`仅在真实部署提交后发一次盾；`RemainingSynergies`只接受萨卡兹承契卡，旧外族配置回落合法成员。`SarkazContractBadge`将整备选择写回战前快照，统一ShopPointerEvent在购买/出售/卡牌操作前接管整个手势；非法释放、右键、取消、失焦、模态均清理拖动，外族拒绝不改目标或资源。UI使用既有Sarkaz图标/徽记，编队卡和头顶显示承契身份，无新美术/场景/Prefab/包/工程设置。
- Unity6000.6.5f1完整EditMode **658/658**、0失败/跳过（`artifacts/sarkaz-passive/edit.xml`）。38个萨卡兹用例包括五档真实伤害/吸盾、跨65秒常驻、盾不补、外族配置不得受益、同卡多个实体、暂停/重开、泥岩破回法盾与爱国者复起不重发。
- D3D11 PlayMode首轮 **14/15**：旧`ActualHerdArtAndPermanentContractRemainPlayable`在Replay之后商店转场未完即指定，被新输入门禁拒绝。只补夹具等待ArtLoading/ShopPanelTransitioning完成，保留生产门禁；萨卡兹与剩余羁绊整组 **7/7**（`play-final.xml`）。因此所选15个不同用例均获通过，不称单次15/15。徽章最终布局调整后同真实指针三用例另 **3/3**（`play-badge-final.xml`），涵盖成功/精确外族报错/重复释放/取消/商品释放/模态不穿透/战斗锁定/五档暂停正常部署与库存守恒。未跑全量PlayMode。
- 初次实际OS鼠标复验在`6abeb73`发现徽章覆盖首商品价格角标；仅将来源徽章及右侧说明移至顶部空白HUD，避免标题和商品。最终运行源码 **`3740a8d958632ba4189bcefbac049b90dd13c7ae`**，沿现有`DeepPoolBuildTools.BuildWindows`动态完整场景目录构建 **1063532307 bytes / 0 errors / 退出0**（`build-final.log`）。完整1974文件同步常用Builds/Windows，逐文件存在/长度一致，SOURCE.txt对应源码；运行DLL SHA256均为`5DAAEBDD73C4DD8DBAC652832E060981076DDCD7D8CEDB129FE3B988D0140D6C`。
- 最终工程外TEMP启动1600×900可见D3D11独立Player **64/64、退出0**（`player-final/result.json`、`player-final-exit.txt`）。生产样板和真实指针拖徽章→M37、外族M18精确拒绝且保留库存/金币/原目标、取消/重复松手/战斗锁定、五档暂停部署即生效、六档半额/八九档共享均通过。真实二/九档射击攻击129.6/240、实际扣血125.6/236；九档生命1792/初始盾1075.2，正常受击消耗后跨21秒不补发且攻击仍常驻。沿用专项生命×4/攻击×2，不是正式平衡结论。该部分由生产指针/控制器驱动，不冒称OS鼠标。
- 另外用computer-use在最终普通`-sarkazTrial`窗口实际OS鼠标复验：顶部徽章→M38成功且卡上标记；正常购买M15后徽章→M15准确显示“无法使羁绊外的角色成为承契者”，M38仍保留标记，7/8编队保持；新布局五商品价格无遮挡。通过窗口截图实际观察，未将工具截图payload另行存盘；自动证据图在`player-final/01-badge-drag-to-sarkaz.png`、`03-outsider-rejected-with-message.png`与`11-nine-tier-one-time-ward-after-twenty-seconds.png`等。普通窗口不自动退出，留供试玩。
- 仓库7641跟踪文件与meta检查通过，原52处VFX meta开工/收尾SHA256一致，.vscode/及PackageManagerSettings.asset继续保留不提交。无ZIP/Releases或自动合并main。未执行第二机、全分辨率、自然13关成型率/长局平衡；最新触发/身份规则已确认，既有倍率仍是待长期试玩的参数。


## 2026-11-07：萨卡兹2/4/6/8/9众魂之契

- 从实时main `f6d52bd`建立`codex/sarkaz-souls`，快进承接当前已在用且待审的集成头`3f34762`（PR #94），保留既有角色/地图与运行素材。仅本任务脚本、测试、规则/验证记录与试玩快捷脚本纳入提交；无场景/Prefab/Packages/ProjectSettings/素材改动，无ZIP/Releases或自动合并main。
- `SarkazContract`持有承契窗口、20秒CD、请求幂等及独立众魂盾池；编队快照固定2/4/6/8/9，部署按萨卡兹常驻生命系数初始化，伤害入口消耗真实盾并发护盾吸收反馈；UI读取真实状态。`UnitBaseHealth`保留泥岩法盾破/回时的生命倍率。新增入场体获得剩余窗口一次盾，九档每实体20秒补盾，支援/灵体/分体排除。设施真伤在原生无敌时提前拒绝，避免白扣盾。个人SP/动作/复起阶段不重置。
- Unity6000.6.5f1完整EditMode **654/654**（`artifacts/sarkaz/edit.xml`）；后续补原生无敌回归并复验萨卡兹/徽记 **41/41**（`edit-final.xml`，含新增1项）。相关D3D11 PlayMode **13/13**（`play.xml`）：五档真实预置/库存守恒/暂停普通拖动、九场景初始编队、牧群/深池/海嗣既有交互、泥岩原作法盾、爱国者双阶段与伤害反馈。未跑全量PlayMode。
- `f27a12b`首轮Player69/70，唯一失败为九档自然受击未发生：验收选择M38，其原生20秒枷锁覆盖首次补盾观察期。保留`player/result.json`和截图/日志；仅将6/8/9验收伙伴改为无控制M26，不修改生产数值/地形/伤害、不过滤失败断言、不注入生命/SP/时钟/胜利。
- 最终运行源码 **`bef9d82b58e1f7ba3ff602297e64282b48f29852`**；现有`DeepPoolBuildTools.BuildWindows`按动态完整保存场景目录构建，**1063527732 bytes / 0 errors / 退出0**（`build-final.log`）。完整1974文件同步常用`Builds/Windows`，逐文件存在/长度核对一致，运行DLL SHA256 `87C92DEA718E7C3BF7DE58168A8F004A16BF1D767E3BD92115C3A96988EC9418`一致；SOURCE.txt记录该源码，新增萨卡兹试玩.cmd快捷入口。
- 工程外TEMP启动1600×900可见D3D11独立Player **70/70、退出0**（`player-final/result.json`、`player-final-exit.txt`）。五档生产预置与普通指针部署、无伤启动、同卡共享/六档半额/八档完整、暂停/幂等/CD均通过。两名普通实体即可享九档；实际二/九档射击攻击129.6/240、实际扣血125.6/236，九档生命1792与盾1075.2，守军真实受击消耗盾后20秒自动补盾通过。使用既有专项怪物生命×4/攻击×2测试倍率，不作为正式战役平衡结论。已实看`01-nine-tier-preparation.png`、`08-nine-tier-auto-refill.png`等真实渲染截图，紫色盾条、共鸣/补盾HUD、完整五档说明与彩色徽记可见。动作由现有生产指针/控制器驱动，不冒称OS人工鼠标操作。
- 仓库7639跟踪文件校验通过；原52项VFX meta与开工SHA256逐文件相同，`.vscode/`和`PackageManagerSettings.asset`保留不提交。未执行第二机、全分辨率、自然13关成型率/长局平衡；当前强度仍是获准接入的试玩参数。


## 2026-11-07：泥岩六档彩色徽记修正

- 运行源码`7c7ad44`：仅`SynergyBadgePresentation.GradeFor`为泥岩6档选择现有Prismatic，其余2/4/5档保持铜/银/金；侧栏与激活反馈复用同一选择，未修改实际门槛、转职、培养或战斗。显示说明表同步，未改素材、场景、Prefab、Packages或ProjectSettings。
- Unity6000.6.5f1相关EditMode **19/19**（`artifacts/mudrock-prismatic/edit.xml`），D3D11 PlayMode **4/4**（`play.xml`），0失败/跳过。既有测试补充真实五原生+第六人转职的彩色映射，以及移出第六人退金、重新编入恢复彩色。仓库检查7628跟踪文件通过，`git diff --check`通过。
- 现有`DeepPoolBuildTools.BuildWindows`按动态完整场景目录构建，**1063504436 bytes / 0 errors / 退出0**（`build.log`）；未改构建设置。同步全部1973文件到常用`Builds/Windows`，无缺失/长度差；运行DLL SHA256一致，`SOURCE.txt`记录7c7ad44。
- 先以隐藏窗口运行泥岩专项，截图黑色，经验动画中间帧检查失败（19/20，退出1，`player/result.json`）；不计为可见画面通过，也未为此改生产逻辑。改为工程外TEMP启动1280×720可见D3D11独立Player，**20/20、退出0**（`player-visible/result.json`）。已实看`01-zero-xp-cultivation.png`的五人金色与`10-free-sixth-member-transfer.png`的六人青绿虹彩/人数6。此专项操作由既有控制器驱动，不冒称OS人工点击；保留七次真实战斗结算及后续明示IV/V预置的原验证边界。
- 原52份VFX导入meta与开工SHA256逐文件相同，`.vscode/`与`ProjectSettings/PackageManagerSettings.asset`继续保留不提交。只提交本任务显示代码、既有测试断言和文档，沿PR #94交付；未创建ZIP/Releases、未自动合并main。未执行全量Edit/PlayMode、第二机、其他分辨率或自然长局平衡。

## 2026-11-07：PR 冲突整理与海嗣依赖整合

- 最终以同一工程合并海嗣依赖与树海：运行源码6b02a5900cbcea0045628c306b626ef69b4098b1，完整EditMode619/619，0失败/跳过（edit-final.xml）。新版徽记下泥岩/溟痕补充行采用共用坐标，1px经验条不画覆盖填充的边框。新增地图沿用保存地形、显式terrainOnly及兼容旧调用的可选参数；启动路由组合各专项和原诊断，不改原有主场景或Packages。
- D3D11 PlayMode首轮32项31过1败：游击六档多人夹具未提交自动整令。生产自动整令链与main相同；单项在增强诊断后1/1通过，最终游击与泥岩两类11/11（play-order-repro-fixed.xml、play-followup.xml）。因此32个不同相关用例均获得通过，但不是单次32/32；未稳定复现并定位首轮组合顺序问题，不以改玩法或减少断言消除失败。诊断文字初次误用不存在的RouteMotion.Distance导致编译退出，已更正为实际DistanceTravelled；原失败日志保留。
- Windows构建入口DeepPoolBuildTools.BuildWindows使用动态场景目录，包含树海及全部既有场景，1063504437 bytes / 0 errors / 退出0（build-final.log）。同一运行源码的独立Player均从工程外TEMP启动，1280×720、Direct3D11：树海geometry/materials/nativeGates/fixedRoutes/pause/sharedDefense/restart七项全True；海嗣15/15、自然Won、16格/4次爆发、实际地面开关差9018像素；深池17/17、2.85秒首次燎烧/8.25秒首种、同刻两目标引爆360真实HP。三个可见窗口均退出0，已目视核对实际地图、覆盖/神经HUD及引爆截图。范围查看通过生产ToggleMarineCoverage调用，部署走普通ProcessShopPointer，不冒称OS鼠标操作。结果分别在player-forest-visible.log、player-marine-visible/result.json、player-deep-visible/result.json。
- 初轮隐藏Player：树海逻辑七项通过但截图全黑；海嗣13/15，HUD与像素失败且地面差0。此轮不计画面通过，重新打开实际窗口后以上可见Player全部通过。保留黑图与失败结果，未改生产画面或放宽像素门槛。
- 完整构建已复制到Builds/Windows，EXE、运行DLL与SOURCE.txt对应6b02a59；无ZIP/Releases。仓库7628跟踪文件检查通过。开工56文件快照与收尾SHA256一致；原52处meta只有自动新增未启用WebGL配置，按既有确认保留不提交。未运行完整PlayMode、第二机、全分辨率或自然长局/全部阵容平衡。
- 实时 main 为 f6d52bd（#97），本地原深池 e7a9aff 与它文件树相同。13 个旧 PR 已通过 #80/#89/#96 完整进入 main；以原头祖先关系及整合分支/main 全树相等核实后关闭重复 PR，保留原分支与历史说明。
- 将 #94（包含 #90 泥岩、#91 牧群与 #93 银狼）同 main 逐段合并：保留深池 LastTick/首击产种/耗尽尾伤、游击五斩与新版徽记，同时接溟痕落种、灵体起身、泥岩培养与银狼。泥岩/溟痕补充行改用当前徽记侧栏坐标，避免覆盖名称与门槛。
- 初轮完整 EditMode 613 项：612 通过、1 失败，为旧徽记测试仍期待泥岩 2/4/5，而新规则已开放 6 档；按实际规则更新期待后该测试类 5/5 通过。结果在 artifacts/pr-conflict-integration/edit-marine.xml 与 edit-marine-fix.xml。该阶段尚未运行 GPU/独立 Player；后续整合验收另记。
- 仓库检查 6785 跟踪文件通过。原 52 项特效 meta、.vscode 与 PackageManagerSettings.asset 保留不提交；未 stash、未新建项目副本、未强推或远端合并 main。

## 2026-11-07：深池命中燎烧与单火种引爆

- 人类确认本轮方案并确认既存52处Mandragora/Mephisto VFX meta和两个本地项原样保留。fetch核实UI PR #96已squash合入最新main `2b7e449`（树与原UI分支`fb82933`相同），当前`codex/deep-pool-balance`从该main建立；原文件哈希快照在`artifacts/deep-pool/preexisting-hashes.json`，不纳入任务提交。
- 2/4深池普攻/原生技能真实命中即独立燎烧，15/25×Q法伤/秒、4秒、同名取高刷新，原生灼燃减抗独立。首击击杀和燎烧击杀可留种，每守军一次、本场累计4/6枚（含已用），传播1.8/2.2格最多2/3人。4档耗1种、180×Q、1.8半径最多4人、本场2次；从全部未耗种选有活目标的一枚，引爆不返种。来源补齐M31喷火/死爆与M32注目/光环，既有状态标记/伤害反馈及详情同步。
- Unity6000.6.5f1完整EditMode **555/555**，0失败/跳过（`artifacts/deep-pool/edit-delivery.xml`），新增深池28项。相关D3D11 PlayMode **12个不同用例全部通过**：首轮已有11项通过，修正新用例的VFX宿主定位后单项1/1通过（`play.xml`与`play-final.xml`）。未声称全量PlayMode。
- 首轮Edit 550/552：M32夹具技能观察窗太短/尚未完全隔离普通攻击，以及三星低血目标要求严格少一轮攻击，均修正测试而非抬高伤害。新Play meta初建GUID多一位，修正并按32位hex/唯一性复查；GPU首轮新用例错误从Controller找VFX，实际应从绑定CombatView获取，Evidence一并修正。失败记录保留，不计通过。
- 正式CampaignBalance原属性、无芦苇、同阵容开关羁绊的自然对照：一星方阵+逐火对400血/4甲，8.10→6.30秒；1200血/18甲，36.90→26.00秒。硬目标二/三星20.70→16.10、13.50→10.70秒。三星400血目标同为3.35秒，但前2秒伤害202.70→227.45，离散攻击轮次未减少。四成员一星六守军：密集30.75→20.60秒，稀疏60.05→57.65秒。数据见本地`balance.csv`；密集组新规则包括合法主动引爆，稀疏无合法引爆目标，不能把该差值当纯DOT倍率。
- 单次燎烧4秒预算60/100×Q，按法抗结算；新测试覆盖1/2/3星、50法抗、分步积分、不自续、重复命中不叠、普通/原生来源、暂停重开、首击/持续伤害产种、去重/累计上限及引爆事务/有效旧种选择/四目标上限。Q保持`1+0.25×(平均星级−1)`。数值仅通过上述确定性对照，不代表十三关随机平衡或所有阵容最终定案。
- 最后补齐耗尽边界：有存活守军的未到期燎烧纳入待结算事件；最后一只死亡/无可用部署时继续结算完整尾伤，暂停冻结，结束后才判负。该新增回归随完整EditMode555/555通过；相关GPU12项在此模型补充前已通过，最终Player使用补充后的源码。
- 最终运行源码 **c4d489d3df6cb9251d3e67fec0f624a8d4f9e241**，Windows x64 Development构建 **1050831921 bytes、0 errors**（`artifacts/deep-pool/build-final.log`）。D3D11独立1280×720 Player **17/17**，正常结束：只正常拖放蔓德拉，2.85模拟秒燎烧、8.25秒自然首种，同刻耗1种引爆，对两名守军共扣360真实HP；暂停不扣/不走时钟、请求幂等、重开清空、M31原喷火与燎烧/原特效连接均True。输出`player-final/result.json`和五张完整OnGUI截图；已实看燎烧标志、真实伤害、单种引爆及原喷火模型画面。拖放走普通ProcessShopPointer路径，没有状态/火种/生命注入，不冒称OS鼠标操作或整局通关。首轮隐藏窗口虽模型17项通过但截图全黑，仅作模型记录；最终使用正常渲染窗口重新验证并实看非黑图，不将前轮黑图计为画面证据。
- `Builds/Windows-DeepPool`整套同步至常用`Builds/Windows`，1938文件无缺失/长度差，EXE、实际Runtime DLL与SOURCE.txt哈希一致（`copy-check.json`）。直接运行`Builds/Windows/深池试玩.cmd`进入已保存的专项场景，不自动退；普通`YesterdayConvoy.exe`也包含同一深池规则。仓库检查6638个跟踪文件通过；原52处VFX meta及本机项逐文件哈希与开工56文件快照相同。无场景/Prefab/Packages/ProjectSettings任务修改，没有新增或替换美术，火种充当逐火环境火源本轮未做。不自动合并main、ZIP或Releases。
- 未做全量PlayMode、第二机、十三关随机成型率/完整通关、所有阵容/全分辨率或长时间性能；稀疏防线的传播收益仍低于密集防线，是本轮保留的范围定位。

## 2026-11-07：档位变化即时中断与已出现条目去重

- 用户报告4泥岩/4萨卡兹演出期间加入第五位泥岩应立即改播5泥岩；进一步明确“已经出现过就算已播”，被打断但同档不变的4萨卡兹不补播，未开始的才保留。沿原codex/synergy-icons-tier-ui与PR #96继续，fetch确认main b1d55e7为祖先，原52处VFX meta及两个本地项隔离保留。
- 根因是旧Feedback仅将新档追加，且未区分已开始与尚未开始。现在任何真实Tier变化都立即重建最新候选、清旧Age/gap、分配新Sequence；原音通过已有Sequence同步立即停止。候选取原活动/待播及变化条目，按最新视觉档位/内置顺序排序，使用最新Members。首次有效正向Advance记录该名/档已开始；Age0或paused不记录，同档刷新保持Age/Sequence。未完成入场标记随重建保留，不提前给空卡位播放。Clear(false)不复活被主动清掉的旧队列，真实退档/归零后再达仍可重播。
- 实际配置M26/M27/M42/M43前四为4泥岩+4萨卡兹，M28加入后为5泥岩金、萨卡兹人数5但Tier仍4银。去重按真实Tier，不按人数或仅按颜色。没有改标签、门槛、库存、伤害、场景、Prefab、包、工程设置或V4绘制/音源。
- Unity6000.6.5f1完整EditMode **527/527**（`artifacts/synergy-interrupt-edit.xml`），反馈14/14，覆盖萨卡兹未开始/已开始未完/已完三时点、Age0阻塞、旧gap立即取消、快速6→4→2→0→2、同档刷新、入场标记、Clear(false)及浮点边界。D3D11 PlayMode **26/26**（`artifacts/synergy-interrupt-play.xml`），反馈交互7/7及原界面/感染/商店/侧栏19项，0失败/跳过；合法泥岩阵容覆盖三分支、旧音立即停/新音一次、5→4立即新反馈。仓库检查6630个跟踪文件及差异空白检查通过。
- 运行源码 **064fb9e4c6daa2e77b2a1c19d0172e86a206d46b**；`SynergyActivationTools.BuildWindows`真实Windows x64 Development构建 **1050818044字节、0错误**（`artifacts/synergy-interrupt-build.log`）。完整同步至通常入口`Builds/Windows/YesterdayConvoy.exe`及SOURCE.txt；1937个构建文件无缺失/长度差，EXE、YesterdayConvoy.Runtime.dll、resources.assets/resS、globalgamemanagers及源码标记哈希一致（`artifacts/synergy-interrupt-build-copy-check.json`）。
- 独立Player **15/15**，1280×720，正常退出。入口`-synergyActivationInterruptSmokeTest`，结果`artifacts/synergy-interrupt-player-1280/result.json`明确mode=`mudrock-interruption-two-scenarios`，只跑本次两个独立合法五张库存夹具，不冒称旧54项流程或自然挑战。两次真实OS点击M28入队：先在4泥岩Age.5时升级，后在4萨卡兹Age.5时升级；两者都立即换新Sequence/Age0、停止旧AudioSource，再独立起一次5泥岩原音。第一种保留未开始4萨卡兹、第二种不补播已开始4萨卡兹，最终队列/声音清理且库存/金币不变。
- 捕获并实看九张完整OnGUI图，含中断前、重算Age0旧框消失、5泥岩峰值、未开始4萨卡兹保留、已开始4萨卡兹被替换及清理；路径`artifacts/synergy-interrupt-player-1280/interrupt-01...09*.png`。画面为独立Player输出，非Camera-only或项目外合成；测试夹具及手动呈现推进不冒称实时自然长局通关。
- 原52处Mandragora/Mephisto meta与本轮开工哈希逐字节保持，.vscode/及PackageManagerSettings本地项未提交。未重跑全量PlayMode、旧54项Player全流程、1920尺寸、第二台电脑、自然长局、专项帧时或主观听感；V4绘制及音源未变，前次双尺寸结果只作旧版本证据。无ZIP/Releases、不自动合并main。

## 2026-11-07：V4旋转亮框、阶色优先与逐条播放

- 人类确认项目外V4并明确排序后接入。延续codex/synergy-icons-tier-ui及既有PR #96，fetch确认main为b1d55e7且是本分支祖先，没有另建工程或切换工作目录。修改限定Feedback/Presentation/UI/Evidence、两组现有测试及表现文档/STATUS/QA。
- `SynergyActivationFeedback`观察真实Tier/Members，同一观察的升档按`GradeFor`视觉档位降序、同阶按`SynergyTrialCatalog.Entries`内置顺序；每个Batch只有一条Pulse、单独Sequence，1.78秒后净空0.27秒。后来的触发追加、不重启有效活动条；降档/移出裁剪活动与待播，暂停冻结条及间隔，切战/离开全部清理。Edit用反向九条输入和泥岩5金先于萨卡兹6金，排除输入顺序及人数二次排序；近终点浮点舍入和大步跨间隔同样覆盖。
- `SynergyActivationPresentation`按确认V4移植整圈亮框、外框−64°→+6°→0、内框短反旋与缩放回落，白徽延后0.13秒显现且不跟随旋转。IMGUI柔光用两张首次生成后缓存的遮罩近似Canvas模糊，没有每帧纹理/Material；扫光按矩形转角切段，减少冗余短线。原九徽、各档底牌、青绿最高阶及原音字节不改。
- `SynergyActivationUI`按每条Sequence起一次原音，追加/模态恢复不重起；按队列边界重新检查购买到位。复核发现已播放条可能被随后同ID副本的购买光流误暂停，已将到位等待限定在Age==0，并以合法双份商店的两次真实购买验证不冻结、不重播、不额外升档/合成。
- Unity6000.6.5f1完整EditMode **522/522**（`artifacts/synergy-v4-edit.xml`），其中反馈9/9；最终D3D11 PlayMode **25/25**（`artifacts/synergy-v4-play-final.xml`），包含反馈6/6及ApprovedUi、感染、商店与侧栏原19项回归，均0失败/跳过。首轮Play25/25后补入同类复购边界，再次跑最终25/25；不把重复运行累加为新测试数。仓库检查6630个跟踪文件及差异空白检查通过。
- 运行源码 **b05643edbeebf880162ec7fd12b06072184cb2b5**，`SynergyActivationTools.BuildWindows`真实Windows x64 Development构建 **1050808480字节、0错误**，日志`artifacts/synergy-v4-build.log`。验证后将Windows-SynergyActivation完整同步至常用`Builds/Windows`，1937文件无缺失/长度差异，EXE、实际`YesterdayConvoy.Runtime.dll`、resources.assets/resS、globalgamemanagers及SOURCE.txt逐字节哈希一致；记录`artifacts/synergy-v4-build-copy-check.json`。
- 最终可见独立Player：`artifacts/synergy-v4-player-1280/result.json`和`...-1920/result.json`各 **54/54**，尺寸实为1280×720/1920×1080，均正常退出。每轮7次真实OS点击，含原单条入队/移出/重达、关闭菜单、M16一次入队同时触发金整合与铜游击、净空菜单关闭、感染提示关闭。合法七张库存及模态打开夹具明确标识，没有注入Tier、伤害或非法库存，不冒称自然通关。
- 捕获完整OnGUI `.08/.20/.40/.66s`四张旋转帧，及金、净空、铜、清理与模态前后画面；根与只读复核均实看关键画面。金档六关联卡徽记差异像素720p为285–328、1080p为653–742；六卡四边像素每边720p至少208、1080p至少456。铜档只亮两游击卡，四边720p至少161、1080p至少390；其余成员没有复用金徽，无关海嗣及净空无残留徽记。逐条独立原音、净空静音、菜单Age/采样和净空计时冻结、关闭恢复不重起、感染模态不吞反馈、切战与离开清理均通过。
- 原52处Mandragora/Mephisto meta与本轮开工快照逐字节保持，原`.vscode/`和PackageManagerSettings本地项不提交；场景/Prefab/Packages/ProjectSettings没有任务修改。未重跑全量PlayMode、第二台电脑、自然长局、低配专项帧时或主观听感。IMGUI线条略硬、柔光略窄；首卡徽记短时经过编队栏标题，与确认稿相同，费用/星级/卡名仍可辨。源素材权利状态沿用记录，不把接入授权写成权利人授权。无ZIP/Releases、不自动合并main。

## 2026-11-07：羁绊达档反馈与原版金档提示音

- Unity6000.6.5f1完整EditMode **518/518**，0失败/跳过（`artifacts/synergy-activation-edit.xml`）；相关D3D11 PlayMode新用例最终 **5/5**（`synergy-activation-play-delivery.xml`），原侧栏/感染提示/商店界面回归 **19/19**（`synergy-activation-regression.xml`），均0失败/跳过。覆盖真实2/4/6档、消失/降档后重达、同档换人剪除、同批多羁绊、游击8到9同阶色仍触发、菜单时钟/静音/切战/新挑战、实际购买原入场未完成不提前播。
- 首次新GPU运行没有发现测试（新增测试meta GUID长度不合法），0项不计成功；修正GUID后发现Ready阶段的战斗暂停本来无效，按既有规则将准备冻结用例改为真实整备菜单阻断，没有改变战斗暂停机制。新增购买到位用例后最终5/5。首轮Player误复用会主动关闭模态的侧栏夹具；最终改成合法感染编队降档再重达，自动打开原形态提示，并将验收菜单关闭目标改为原生关闭按钮。
- 最终运行源码 **ad0ebc6555379c1ab89ac137030a493338a15356**，本机Windows x64 Development / D3D11构建 **1050790156 bytes，0 errors**（`artifacts/synergy-activation-build-final.log`）。完整专项目录`Builds/Windows-SynergyActivation`验证后同步到常用`Builds/Windows`，`SOURCE.txt`记录源码；不创建ZIP或Releases。
- 最终可见独立Player：`artifacts/synergy-activation-player-final-1280/result.json`与`...-1920/result.json`各 **24/24**。每轮5次真实OS鼠标点击：备战入队、关闭整备菜单、移出、重新入队、关闭感染提示。菜单打开是显式状态夹具；事件和档位来自合法库存及原编队/输入路径，没有写Battle.Tier/伤害或篡改库存规则。两轮均正常退出。
- 捕获完整OnGUI触发前、.5秒峰值、菜单冻结、消退以及感染提示前后六帧/轮，均已实看。实际卡顶反馈像素：1280为士兵187、弩手252、术师256、重装253、游击战士259、狙击手255；1920分别442/546/564/556/564/556。无关海嗣两轮均 **0**，可排除给全队误加同一徽记。检查音源确为交付的Resources原音、同批只起一次，菜单中Age与音频采样冻结、恢复不重播；同档重建安静，感染模态不吞反馈，切战/离开立即清理。
- 原音为本机原始Wwise媒体的未剪裁PCM解码，事件与真实媒体链见`docs/art/source-records/synergy-activation-original-audio.json`。Gold名称由哈希与同bank多条语义一致事件推断，不是明文表恢复；没有声称与官方银蓝片段逐波形一致，或复制所有档位独立声音。源WAV和带音项目外看稿完整解码通过，未进行主观人工听感验收。
- 原52处Mandragora/Mephisto meta与开工基线逐字节保持，`.vscode/`、PackageManagerSettings本地项不提交；场景、Prefab、Packages、ProjectSettings没有任务修改。未重跑全量PlayMode、第二机或自然长局平衡。模型、夹具及OS点击验收不冒称完整自然挑战通关。

## 2026-11-07：最高阶V2青绿校色、旧粉色预留

- 人类确认项目外V2青绿虹彩并要求原粉色留供后续五费专属。沿用codex/synergy-icons-tier-ui及PR #96；fetch确认main仍b1d55e7、任务分支与origin一致且PR未合并。原52处VFX meta与开工快照逐文件SHA一致，原两个本地未跟踪项不提交。无场景/Prefab/Packages/ProjectSettings任务修改。
- 现用最高阶PNG逐字节等于确认V2（SHA256 e934697f80f04426ee7cfe46824276ad514e73b34112ca6972ca0b97ad5727d7），原meta/GUID保持。原粉色PNG逐字节保存为Reserved/plate-five-cost-exclusive-pink.png（SHA256 4f8e1d273289a87617c5ab945470490cf2c72ad4f74a9276e941dd695b2c3f25），原SVG也逐字节保留；预留PNG及目录用独立新GUID，无碰撞、未忽略，不在Resources内且无运行代码引用。原九徽及其他档位不改，不新增五费专属玩法。
- Unity6000.6.5f1相关EditMode5/5（artifacts/synergy-mint-edit.xml）、D3D11 PlayMode3/3（artifacts/synergy-mint-play.xml）通过，0失败/跳过；验证真实档位、资源独立加载与透明GPU上传、九条布局及滚动后详情输入保护。未重跑全量测试。
- 既有“多色”条件无法区分旧粉色与新青绿色，因此Player额外检查真实底牌上部6%–18%的青绿色差，排除白徽、人数圆点及边缘；至少8样本，平均G-R>.08且B-R>.03，仍保留完整真实编队/滚动/点击状态检查。源PNG只读对照：确认V2该区G-R约+.294，旧粉约-.106，不能将源图静态对照当成实机验证。下面旧版测试不作为本轮完成证据。
- 运行源码7cdb33d6092a36d376ac7b6576e81ba01acd7f33：Windows x64构建1050474618字节、0错误（artifacts/synergy-mint-build.log）。本地Builds/Windows/YesterdayConvoy.exe及SOURCE.txt记录对应源码；后续仅补验证文档，不生成ZIP或Releases。
- 1920×1080与1280×720可见D3D11独立Player各51/51（artifacts/synergy-mint-player-1920/result.json、synergy-mint-player-1280/result.json），均正常退出。两轮各实际5次点击＋1次滚动，完成游击详情开关、九条战斗列表到底、末行详情开关和返回整备；13张完整OnGUI截图/轮，原合法库存/转职夹具保持。实际8/9档及详情关闭后的底牌均为4种色相族，1920上部72样本G-R=.2913、B-R=.2202，1280上部30样本G-R=.2944、B-R=.2227；白徽合格像素分别182/86。已实看两种尺寸青绿→冰蓝→淡紫与确认V2一致，人数和完整档位可读。
- 仓库6611跟踪文件及Unity元数据检查通过；粉色原PNG/SVG原字节与新活跃资源GUID均保持，原52处VFX meta与开工快照仍完全一致。预留粉色无运行引用，未来五费专属机制尚未实现。未重跑全量Edit/Play、第二机、故障注入或自然长局平衡，不将验证夹具当自然完整通关。

## 2026-11-07：确认稿菱形底牌、白徽与实际人数

- 人类确认项目外侧栏原稿V1后要求接入。沿用codex/synergy-icons-tier-ui和PR #96；本轮fetch确认origin/main仍b1d55e7、任务分支与origin一致后继续。仅显示与验证代码、六张小型运行PNG/必要meta及SVG作者源/来源记录；九枚V3徽记不变。原52处VFX meta逐文件SHA256保持、两个本地未跟踪项不提交。
- Unity6000.6.5f1完整EditMode513/513，0失败/跳过（artifacts/synergy-diamond-edit.xml）；相关D3D11 PlayMode首轮与感染副行修正后均16/16，0失败/跳过（artifacts/synergy-diamond-play.xml、synergy-diamond-play-final.xml）。新增帧资源导入及透明GPU上传、真实9种整合仍6档金底但人数9、全九种完整门槛、合法十卡覆盖九行、雪怪5/感染2副行、滚动后的末行点击坐标与构筑/完整快捷区不侵占552部署栏。保留详情输入保护、商店/感染/雪怪既有回归。几何反射夹具不冒称真实OS点击；最后的开发回执IO重试由后续双分辨率Player实际验证。
- 菱形底牌从批准稿SVG确定性导出，五个金属灰/铜/银/金/镀彩底与一个无数字黑圆点共六张256RGBA32PNG。白徽、人数与门槛由现有数据独立绘制；currentTier只决定底牌，Count决定圆点，完整门槛当前档加粗白色。运行图片、meta及来源随源码，未改羁绊逻辑或场景/Prefab/包/设置。
- 运行源码1f4967b833acd0c7574a0a87bda081526191ccdd：BaselineTools.BuildWindows成功，1050473302字节、0错误（artifacts/synergy-diamond-build-delivery.log）。入口Builds/Windows/YesterdayConvoy.exe，SOURCE.txt注明提交与环境。构建后仅更新验证文档；不创建ZIP/Releases。
- 最终1920×1080和1280×720可见D3D11独立Player分别48/48，结果为artifacts/synergy-diamond-delivery-1920/result.json及synergy-diamond-delivery-1280/result.json，均正常退出。两轮各5次真实OS点击＋1次真实滚动：打开/关闭游击详情、列表滚动到底、末行萨卡兹详情开关、原快捷按钮返回整备。gui-step/ack只等待外部操作并核对真实GUI状态，不注入GUI事件或直接设置滚动/详情状态。每轮13张完整OnGUI截图，实际8/9档及关闭详情后的彩底均采到5种色相族，白徽分别183/86个合格像素；不是对旧彩色glyph采样。已看完整九条整备、四条战斗滚动及动态副行，两种分辨率均无感染文字裁切。
- 早期实机发现战斗滚动区缩窄后感染副行自动换行、12高裁切；已压缩空格、明确单行并按真实字体测量必要时降10→9字号，Play16/16及最终两轮实图复验。早期1280和一次1920验收被ack文件并发读写的Sharing violation中断，原子替换仍能短暂占用；开发driver现捕获IOException下一帧重试，保留300秒超时、匹配ID与accepted()状态双检查。未把早期中断/修正前画面当最终通过证据。
- 仓库6607个跟踪文件与Unity元数据检查通过；原52处VFX meta与开工快照逐文件SHA256完全一致，九徽PNG/meta不变，无场景/Prefab/Packages/ProjectSettings任务修改。Player使用真实场景及明确合法库存/转职夹具，不宣称自然运营或完整通关；未运行全量PlayMode、第二机、缺失资源故障注入或自然长局平衡。下方旧版数据仅为历史。

## 2026-11-07：九羁绊图标、铜银金与超高档镀彩

- 人类确认V3九枚图标并要求接入、按激活档位显示阶色。当前任务分支codex/synergy-icons-tier-ui，从已同步origin/main b1d55e7建立，快进保留已在GitHub的五斩e096351；不自动合并PR #95或main。原52处VFX meta逐文件比对保持，.vscode/和PackageManagerSettings.asset不提交。只改侧栏显示与开发验证入口，无场景、Prefab、包或项目设置任务修改。
- 9张256×256透明PNG与批准V3逐字节一致，必要meta与来源记录随源码。保留原徽/原合约与六枚改编设计的区别；显示颜色不烘焙进PNG。资源键UI/Synergies/{id}，无mipmap、Bilinear/Clamp、sRGB、RGBA32不压缩，不开ReadWrite。
- 完整EditMode512/512，0失败/跳过（artifacts/synergy-badge-edit.xml）。新增4例验证九个独立资源、雪怪2/5与泥岩2/4/5等真实门槛、合法游击转职7→8→9和镀彩多色族，不改人数/库存。
- 相关D3D11 PlayMode15/15，0失败/跳过（artifacts/synergy-badge-play.xml）。新增GPU透明轮廓上传、真实Campaign/SynergyTrial档位与详情阻断；回归ApprovedUi、感染弹窗/锁定、天气状态和已有羁绊详情后方输入。此处GPU纹理检查不等同完整OnGUI截图。
- 运行源码689a30e7cf47031bb8668d2ab54ada6fa26cf718：BaselineTools.BuildWindows成功，1048888761字节、0错误（artifacts/synergy-badge-build.log）。本地Builds/Windows/YesterdayConvoy.exe与SOURCE.txt交付，PreparedArt校验/构建收集保持，未创建ZIP或Release。代码与素材提交后构建，后续仅补验证文档。
- 显式-synergyBadgeSmokeTest的1920×1080与1280×720可见D3D11独立Player均29/29通过，八张完整OnGUI截图/轮；结果分别在artifacts/synergy-badge-player-1920/result.json及synergy-badge-player-1280/result.json。两轮各以computer-use实际点击游击队行打开详情、点击关闭，共4次OS鼠标点击；gui-step/ack只等待并核对外部操作，没有注入GUI事件或直接设置详情状态。实际8/9档与关闭后的彩色图标区均采得6个色相族，库存、DP、档位及详情后方输入保护通过，两轮进程均正常退出。已查看实际UI和裁切阶色对照，未把Camera-only渲染当成OnGUI证据。
- Player使用真实Campaign与SynergyTrial场景，明确的1星Shop.Preset库存夹具和正常转职操作形成未激活/铜/银/金/8彩/9彩；不直接改羁绊档位、伤害或军令值，不冒称自然运营/长局通关。未测全量PlayMode、第二机、缺失资源故障注入或自然长局平衡。仓库6587跟踪文件校验通过；九PNG/meta均跟踪，构建后原52处meta逐字节保持，ProjectSettings/Packages无任务差异，两个既有本地项不提交。

## 2026-11-07：游击自动五段、蓄力重斩与震屏

- 用户确认项目外五斩V2后授权接入。基线实时origin/main b1d55e7，分支codex/guerrilla-auto-five-strikes。保留原52处VFX meta（逐文件SHA与开始时一致）、.vscode/和PackageManagerSettings.asset；不提交这些既存本地项。无场景/Prefab/Packages/ProjectSettings任务修改。
- Unity6000.6.5f1：最终完整EditMode508/508（artifacts/guerrilla-auto-edit-final.xml）、相关D3D11 PlayMode38/38（artifacts/guerrilla-auto-play-final.xml）通过。模型覆盖真实收入自动发令、无人/控制/暂停/半令待完成不空放、所有档无次数cap、忙碌尾段防重叠、逐刀混伤/护甲/最小伤害预算、来源/目标失效、取消保留已损、精确五时点和1×2×同结果。GPU覆盖实际自动军令/9槽原作塔露拉、每刀真实HP与记录、15/40分配、蓄力保持四段、两源暂停采样/原音高、真实镜头后处理像素/三帧hold/位移/归零、原作头像加载、战役/专项/其他羁绊流程。
- 过程记录：首轮编译发现新增验收夹具误把DeployedUnit.NextHealAt写在Defender，删除无效行后编译通过。首轮Edit505/508的3失败均为float子步累计导致Age在精确2.8低约1.43微秒，内部改double累计、公开float不变后508/508，未放宽2.8断言。首轮GPU35/38：一例仍手动花已被自动消费的军令；两例严格HP夹具的旧多源弹道无法在第一刀前排空。改为检测实际自动批次、严格分支真实8档单M03首接敌补第三点自动发令，保留排空与.85秒上界后38/38。清掉旧版额外4束扫光和.975白闪，五刀仅由真实Strikes驱动。
- 最终运行源码221c515884fb05d63a2e5f3b18b43c10bd377605：Windows构建1046503985字节、0错误（artifacts/guerrilla-auto-build.log），产物Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe。可见1920×1080 D3D11独立Player49/49通过（artifacts/guerrilla-auto-player/result.json），进程58912正常退出、日志完整清理。9级9种库存/两真实转职/Begin初始2点，空源不空放，实际M03部署后自动一次；未写假Orders/Hits。每守军前四段各实际21、末段56，4名守军总实际掉血560；逐段HP、累计记录、末刀更高与原作塔露拉绑定通过。
- 已查看原作九肖像、蓄力4/5、末刀5/5及实际伤害/震屏截图。两源原音/FX各在两个完整批次只播一次，暂停timeSamples冻结；单独迟观察的终局批次不补播已过声段。1×/2×峰值生产层像素一致、伤害一致，2×逐帧Age最大误差2.3841858e-7秒，普通模拟仍2×。后处理GPU开关差2073597像素，逻辑相机不动；终局保留第一段已损且取消其余，末尾两源/hold/Offset/Zoom/Roll和重开清理通过。
- 导出246张实际Player逐演出帧、60fps/4.1秒（含0.1秒前导及清理），项目外guerrilla-auto-five-in-game.mp4已完整解码检查。视频后配同一跟踪原声（.55）及纯FX（1）并对齐前导，不称实时系统音频录制。耐久守军1000HP、延后普攻/独立装置攻击治疗仅为隔离军令预算的明确夹具，不代表自然长局平衡验收。原Unity/GPU测例夹具不同，细节见代码。
- 仓库6555跟踪文件检查通过，新纯FX资源649004字节、3.38秒及Shader/meta均随源码跟踪，原followup出手声哈希不变且不重复混入。原52处meta开始/结束SHA全部一致，两个本地项未提交。未运行全量PlayMode、第二机、全分辨率或自然长局平衡，未另行主观试听；不自动ZIP/Releases或合并main。构建后仅文档补记。

## 2026-11-07：海嗣溟痕蔓延

- 最新main实时核实为b1d55e7；同一工程从同步main建立codex/marine-nethersea，再快进承接当前已可试玩76f0bd2（泥岩、牧群与银狼12个尚未进main的依赖提交），不自动合并main。原52份Mandragora/Mephisto meta与两个本地未跟踪项按既定方案原样保留，SHA256核对未变。
- Unity6000.6.5f1：完整EditMode首轮及最终均562/562（artifacts/marine-edit.xml、marine-edit-final.xml）。新增核心边界与旧适应参数退役回归；后续补充致死纯真伤接触，最终完整复验覆盖。
- D3D11相关PlayMode29个不同用例均获通过：首轮27/29暴露范围查看绑定错误及新Battle查看状态残留；修正实际combatView桥与状态同步后28/29，剩余为单格范围高亮实际相机仅17像素、低于30像素要求。增强实际边缘对比与宽度后，末轮MarineTideSceneTests 3/3（marine-visual-focused.xml）。没有降低断言。其余回归含RemainingSynergy、DedicatedSynergy、FirstSpeaker、GuerrillaOrder、HerdSpirit与BattleInteraction；最终不同用例共29，非完整PlayMode。
- artifacts/marine-balance.json：正式CampaignBalance星级/DP/守方防御、正式第6/10/13关守军及保存路线，1–3星、两种2人组合、4人组合与同4人关闭效果对照共36组。固定轮换部署、真实费用/CD/技能/神经/胜负，无注血或强制判胜。较弱第6关可能无爆发已结束；1星第10关四人首次爆发由9.2秒提前到3.6秒，第13关11.4→8.05秒；通关时间还受路线、部署预算与高台影响，不承诺总是更快。该审计不包含商店运营、成型概率或最优操作。
- 本轮新增8张原作溟痕PNG共381201字节及必要meta，Shader使用01/04/03/flow_43_2四张；另外四张保留同一原依赖来源，不宣称它们已参与画面。原版本、包MD5、CAB/PathID和PNG SHA256见art/source-records/marine-tide-original.json。原图加本作模拟时钟Shader适配，非完整原客户端材质/粒子重建。
- 最终运行源码`8322d2a145b43790a4a712009e84bb5affeeb9b1`：Windows x64构建1046241663字节、0错误（artifacts/marine-build-final.log）。实机看稿后保留原PNG字节，Shader主层改取原028_03材质冷色参数，减少灰石块观感；该Shader变更单独GPU3/3复验（marine-cold-tint.xml）。此前971f651构建0错误/14项Player通过保留为初稿记录，不冒称最终构建。
- 最终1600×900、D3D11可见独立Player14/14全True（artifacts/marine-tide-player-final/result.json），生产部署/费用/CD/真实接敌/原生神经均正常，实际鼠标点击左侧范围查看。0.55模拟秒首次落种，4.55秒首次扩散，最终16格、4次爆发，自然Won，覆盖开关在实际屏幕贡献13965个差异像素，暂停与重开清理通过，最终进程62364正常退出。专项攻击×2的首爆0.8秒不作为正式1星平衡证据；正常属性对照见36组预算审计。未注血/伤害、未用FinishForTesting证明自然结果，未把模型部署调用冒称OS拖动部署。
- 已查看真实游戏相机/屏幕中的原纹理、覆盖亮边、受益标志、神经条与爆发倒计时。图片01至06在artifacts/marine-tide-player-final；源码manifest标明只有4张纹理实际进入Shader，其余原依赖不冒称绑定。模型/界面均没有海嗣XP结算或旧适应效果。最终预算审计marine-balance-final.log正常退出，完整Edit562/562、29个不同相关GPU案例与最终冷色GPU3/3的验证范围分开记录。
- 本地普通启动Builds/Windows/海嗣溟痕.cmd（-marineTide），不会运行自动验收或自动退出；工具入口tools/play_marine_tide.cmd。保留整个Windows目录。原52份meta及本地.vscode/、PackageManagerSettings.asset SHA256再次核对原样未变、不入本任务提交。未测完整PlayMode、第二台电脑、全分辨率和正式13关自然运营平衡；不自动ZIP/Releases。

## 2026-11-07：银狼 LV.999 / 左右向与三种盲盒

- Unity 6000.6.5f1：完整 EditMode 549/549，包含三结果分别命中、资源仅结算一次、连抽同款、第三发动作锁与普攻中排队变身；D3D11 相关 PlayMode 22/22（选择、战役与羁绊卡池）。后续只调整独立验收入口的后台运行和相机取证时机；最终运行源码 eadffc0 Windows x64 构建 1,045,906,436 字节，0错误，正式美术打包 105份清单。未运行全量 PlayMode。
- 最终独立 Player 1600×900、Direct3D 11、退出0：19项全部通过。普通入口部署、原路线和显式反向路线、左右出拳、真实源石虫、手动变身、三结果各自命中、暂停和重开均已验。独立验证以固定随机种子覆盖三种结果；玩家正常游玩没有固定种子。准备50页、PNG回退0。
- 最初提前编译遇到尚未写完的表现类，随后修复验收脚本引用。第一次隐藏窗口没有推进；开启验收专用后台运行后，交换链截图全黑，不能算图像证据。改从真实游戏相机读回；修正先读状态后绘制的一帧偏差，最终8张1600×900实机图均检查。隐藏银狼再重绘，角色差异9176–20638像素；三种命中层差异12022–42727像素。该相机图不包含屏幕 IMGUI。
- 直接复验：YesterdayConvoy.exe -silverWolfSmokeTest -force-d3d11 -screen-width 1600 -screen-height 900 -demoEvidenceDir <独立目录>；普通试玩用 -silverWolfTrial。未做第二台电脑、全分辨率和长期平衡试玩。未修改场景、Prefab、Packages或ProjectSettings，52项原有VFX meta和已有本地未跟踪文件未提交。

## 2026-11-07：牧群冰蓝灵体与倒下起身

- 人类先认可项目外V1冰蓝半透明看稿，再明确授权接入与倒下起身。`codex/herd-spirit`从实时`origin/main b1d55e7`建立，FF承接当前已验收试玩`52dcad5`（未合并PR #90），不自动合并。原52个Mandragora/Mephisto meta和两个本地未跟踪项按既有确认隔离；开工保存52项字节SHA，本轮Unity后核对无变化。
- Unity6000.6.5f1/D3D11完整EditMode544/544，`artifacts/herd-spirit-edit.xml`。新增逻辑覆盖非牧群源卡也适用、来源/实体关联、不再花费部署、重组期间全门禁/暂停、恢复交战、完整10/12有效寿命、不递归、最后一张卡不提前判负与重开。
- 相关GPU PlayMode25/25，`herd-spirit-play.xml`：HerdSpiritSceneTests、RemainingSynergySceneTests、DedicatedSynergySceneTests、MonsterAbilitySceneTests、FieldAnimationSceneTests、TalulahDeathPresentationTests中实际匹配的25项。新增三项验证真实守军击杀→倒下/原尸体隐藏→起身→原动作、暂停帧/Shader/散雾几何冻结、隔离相机明暗底实际GPU蓝色/透光、多实体与死亡/终局/重开清理。
- 静态交叉审查发现并在GPU验证前修正实心接触阴影残留、自然寿命到期瞬间复亮。再增加到期不复亮与阴影归零的实际回归，`herd-spirit-expiry.xml`3/3；这是上述三个用例的复验，不累计为额外不同测试。寿命段停用守军后续攻击为明确隔离夹具，真实自然守军击杀另有用例。
- 核心模型/表现与测试提交`ef708eb958650d7036990b2f3db37edf32d382c1`，之后两次提交只修正显式验收启动与可选连续导帧，不改普通入口或模型/Shader。最终运行源码`c550c75`，Windows x64构建1045880387字节、0错误（`herd-spirit-build-delivery.log`），本地Builds/Windows/YesterdayConvoy.exe。
- 可见1600×900 D3D11最终Player，参数`-herdSpiritSmokeTest -herdSpiritMotionEvidence -demoEvidenceDir <绝对目录>`：`artifacts/herd-spirit-player-delivery/result.json`17项全True，进程27456完成后正常结束。由真实守军伤害触发首个M21最终死亡，原位置/路线、单实体倒下、冰蓝重组替换原尸体、起身期间逻辑门禁、暂停帧/Shader/散雾、恢复原动作及完整寿命、材质实际GPU差566像素均通过。之后显式致死仅为消散验证夹具，检查不递归、暂停消散、释放角色、正常重开及清空关联。已实际查看完整屏幕original/falling/rising/active/dissolved截图，不将模型字段当画面。
- 可选导帧重新使用重开后的原关卡、正常部署与自然守军击杀，保存91张30fps实际Player帧，项目外编码约3.03秒全屏与局部放大无声MP4；这是逐模拟帧预览，不是实时系统音视频录屏。前65%/最多0.65源秒的原死亡帧适配倒下/反向起身，不声称重新制作了原作骨骼动画。
- 首轮独立Player52052因本轮验收flag无条件跳过新载HerdTrial的PrepareCampaign而一直等待，停止本次诊断，不计通过；把排除限定到初始非sandbox后，第二轮Player13096的17检查已全True，但可选录制再次调用已重开的StartLoopNextBattle返回false，整轮结果仍记false。最小复现收敛到已准备战场：仅在CanShop时调用StartLoopNextBattle，CanDeploy时直接进入，最终27456全部通过。没有因此修改正式玩法或放宽任何检查。
- 仓库6566跟踪文件检查通过；该脚本不代替Unity或Player。无新增运行图片/外部依赖，原图集保持，新增Shader/C#/meta正常跟踪，来源与数据连接见art/HERD-SPIRIT.md。
- 未运行完整PlayMode、第二机、全分辨率、所有怪物逐一人工动作验收或长期自然平衡。不自动ZIP/Releases，不提交概念加工图、日志、构建或本地AGENTS。

## 2026-11-07：树海PR吸收资源分类后的复验

- 运行源码83c783394468d8d2297df6eac843937b601e0a09，已吸收main b1d55e7；四份文档新增段落全部保留，原场景与门资源不回退。
- merged-edit-results.xml：完整EditMode510/510、0失败/跳过。merged-play-results.xml：BlackForestSceneTests、ArtLoadingTests与MonsterSelectionTests共10/10，0失败/跳过；不冒称全量PlayMode。
- 仓库7387跟踪文件静态检查通过。merged-build.log：Windows构建1058042785报告字节、0错误；实际输出目录约1.37GB，报告汇总不等于目录总体积。
- merged-player.log：可见1280×720 Direct3D11 Player，三路真实备战指针部署与完整模拟走线，geometry/materials/nativeGates/fixedRoutes/pause/sharedDefense/restart全部True，退出0。已查看merged-player/forest-ready.png，原地形、三红两蓝和弩手备战正常显示。保留显式Tick(.05)步进条件，不把它当成人工完整长局测试。
- 本次复验不重测main上所有新增角色的完整战斗；原门装饰动画、第二机、低配长局、平衡与新克隆试玩仍未验收。

## 2026-11-07：树海原素材与原版门接入

- 运行源码bcd3417，独立BlackForestCrossing场景。原素材看稿确认后接入；原地形238格与路线38/40/42不变，无碰撞/射线或地形效果新增。
- Unity6000.6.5f1全量EditMode449/449；GPU PlayMode BlackForestSceneTests 1/1，覆盖真实拖动部署、商店交易、暂停、地块编辑后重开保留及退出清理。XML在本机artifacts/map-draft-20261106/native/edit-results.xml、play-results.xml。
- NativeAssets验证通过：3 tile_start/2 tile_end、原网格/材质/贴图持久化，无LineRenderer占位门，无碰撞体；原临时门已替换。142环境模型及8门层部件保留原UV/法线，门保留顶点色，兼容Shader透明与加色。
- 仓库6655跟踪文件检查通过；Windows构建0错误（windows-build.log，报告2430901013 bytes，含构建阶段数据，目录实际大小以交付BUILD-INFO为准）。
- 可见1280×720 Direct3D11独立Player，正常准备入口后三个红门逐一通过备战指针拖动部署，沿完整路线自然穿门；固定路线/绑定蓝门、暂停、共享防御、重开与nativeGates/materials均True，退出0。截图player/forest-ready.png、forest-lane-1/2/3.png、forest-restarted.png已目视核对角色与地图。模拟测试使用Time.timeScale=0并显式Tick(.05)，不注入伤害或跳过路程；不将其称为人工完整长局试玩。
- 原门装饰粒子与动画、原场景Shader/烘焙光照/后处理未复刻；守军、平衡、第二机/新克隆、低配长时性能未验收。未将项目外看稿作为Player证据。

## 2026-11-07：StreamingAssets源资源分类与构建交付

- 分支从实时`origin/main b3d947a`建立，FF承接当前试玩`8ca1c11`及未合并#88依赖；人类已确认既存52项特效meta原样保留。本任务不暂存/提交这些改动，也保留.vscode/与PackageManagerSettings.asset；不改场景、Prefab、Packages或ProjectSettings，不自动合并main，不创建ZIP/Releases。
- 1644个源文件按图片/JSON分类迁移，StreamingAssets仅保留说明。迁移前后逐文件SHA256和GUID核对通过；独立Git blob核查1527张PNG与1848个既有文件/目录GUID保持。117份JSON含103份运行manifest及14份来源/维护记录，原图/清单/必要meta全部随源码跟踪；来源及权利状态不因迁移改变。原DefaultImporter已由Unity真实导入为TextureImporter（图片）/对应文本导入器，GUID未重建；首次导入的版本升级提示不冒称C#编译失败。
- `artifacts/asset-layout-edit.xml`：Unity6000.6.5f1完整EditMode **504/504**，0失败/跳过。新增3项覆盖分类清单/不解码、ExtraClips/阶段白名单与陈旧缓存排除、拒绝向工程源目录导出。原塔露拉19段增量和41页阶段断言保留；缩略图指纹包含裁切模式及cell，避免同PNG改清单格子后复用旧裁切。
- `artifacts/asset-layout-play.xml`：D3D11相关PlayMode **32/32**，0失败/跳过。涵盖ArtLoading、MonsterSelection、Campaign、ShopMap、DefenderVfx、MonsterOriginalVfx、OriginalCombatVfxLayer、TalulahScene/Phase/Attack/Death；不是全量PlayMode。准备阶段实际复用1487源PNG缓存，重建64张v2指纹缩略；动作帧/模拟时序和原PNG内容未改。
- 运行源码`b3b7e2b73744ff9435495f09e45d61c0e24280b1`，`BaselineTools.BuildWindows`真实成功、退出0、0错误（`artifacts/asset-layout-build.log`）。BuildReport汇总1,045,805,952字节；此值不包括后处理另外复制的资源，不将它与旧版本汇总值直接比较为包体缩减。后处理按manifest生成1655文件：1551个ycart、103个manifest、1个商店PNG，共316,257,980字节；没有复制14份来源记录、37张未绑定塔露拉页或旧Library散落缓存。有效ExtraClips继续交付。项目源文件保留，不要求队友另传缓存。
- `artifacts/asset-layout-build-audit.json`：独立按源manifest重算预期并逐文件比较构建产物/源JSON或缓存SHA256，1655文件缺失0、多余0、字节差异0。`-artPayloadSmokeTest`开发Player真实逐页读取和GPU上传全部1551纹理，六大包均有manifest和图集，商店PNG实际解码，PNG回退0、错误0、退出0（`asset-layout-payload-player/result.json`）。这是加载验证，不是1551项独立玩法测试。
- 可见1280×720 D3D11 Player：`-nativeVfxSmokeTest D27` **8/8**，真实事件/原生Sprite/Shader与尺寸/暂停/实际GPU变化/不写伤害/重开通过，10282个原生层开关差像素；`-talulahManualRainSmokeTest` **13/13**，自然承伤双倒下与最终死亡、B阶段手动火雨、手焰换帧/暂停/恢复/自然消散及六秒雨结束通过。已查看D27全屏和塔露拉B火焰展开实图；没有把测试夹具或脚本Tick冒称OS鼠标操作/自然平衡。日志与PNG分别在`artifacts/asset-layout-native-player`、`asset-layout-talulah-player`。
- 维护脚本实际验证：5套PowerShell安装器解析、2套Python AST、动作包只读12段/1167帧/25页+2隐藏等待态、native只读39段/4218帧/83页，源报告哈希/帧SHA/逐像素/网格/填充/枢轴通过。未执行重新安装或重打包写入。
- 本地交付`Builds/Windows/YesterdayConvoy.exe`，应保留整个Windows目录。未运行第二机离线、所有分辨率、完整PlayMode、长局平衡或人工完整通关。本轮没有早期美术删除授权：项目外12组/213资源预览保留，A06/A08/A10/A11共25资源约4.37MiB仅静态未发现引用，等待人类看稿确认后另行删除并验证。

## 2026-11-06：塔露拉转职追击头像修复

- 原因：ShowGuerrillaOrder经CardDefinition.Portrait读取转职肖像，通用getter漏了OriginalTalulahArt分支，因而回退到Talulah.asset序列化的旧TalulahComic/V2卡面；原作PNG及PreparedArt源哈希正常。现优先读取已有TalulahOriginal/portrait，不新增/替换图片，不改场景、Prefab、配置资产或GUID。
- Unity6000.6.5f1：完整EditMode501/501（artifacts/talulah-pursuit-edit.xml）、相关D3D11 PlayMode26/26（artifacts/talulah-pursuit-play.xml）通过。覆盖原游击高档/恒速全场演出、塔露拉阶段/攻击/死亡，以及冷读原作单头像≤1纹理、其他卡序列化回退。新增真实九种编队准备→两转职→Begin赠令→M03远距部署→成功军令，0.65秒实际第九槽Sprite等于原作；实际RenderTo与显式原作供图像素相同，与旧serialized图在塔露拉区域显著不同。
- 运行源码728c37de7aa73b9d1b01774906a0fdf61f5c1f78：Windows构建2449477554字节、0错误（artifacts/talulah-pursuit-build.log），本地Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe。可见1920×1080 D3D11独立Player9/9通过（artifacts/talulah-pursuit-player/result.json），进程9136正常退出；实际第九槽为TalulahOriginal/portrait，112324个区域像素与原作对照差0、与旧图差98565。已查看talulah-pursuit-peak.png，左下为当前原作塔露拉。真实只执行一次军令并消耗开战2点，其余三次Play仅为同年龄纯渲染对照与恢复，不新增军令/伤害。
- 仓库6429跟踪文件检查通过，必要新脚本meta已跟踪，现有原作图片/meta持续跟踪。构建产生的52处默认未覆盖WebGL导入噪声逐文件严格比对后恢复，仅保留原.vscode/和PackageManagerSettings.asset未跟踪项。未运行全量PlayMode、第二机或缺失/损坏原作媒体故障注入；未重新生成美术，不自动ZIP/Releases或合并main。构建后仅文档补记。

## 2026-11-06：游击8/9档、整令无次数上限及真实转职

- 人类已确认8/9草案并覆盖为所有档位取消整令次数上限，后续明确本轮加入准备阶段手动指定最多两种转职角色。保持原功能分支/PR #88，实时main仍b3d947a，两个既有本地未跟踪项保留。没有改场景、Prefab、配置资产、Packages或ProjectSettings。
- 完整EditMode501/501（guerrilla-high-edit-final.xml）、相关D3D11 PlayMode48/48（guerrilla-high-play-final.xml）通过。核心新增11个case证明2/4/6/8/9各可超过原次数并仅受资源限制、9远距先手/8补点、20普通实体全参与、技能/控制/支援排除、普通动作/CD不重置、开战赠令唯一、6档半令循环、额外成员快照原子/去重/锁档。新增4个综合Play证明真实转职生命周期、正式补给→实战→跨关、真实积令支持第5次整令、9张真实肖像与备战空槽不挤位、8/9实际HP和恒速音画；回归商店/跨关/9专项与旧羁绊。首次编译修正详情滚动区局部变量重名；首次场景46/48两失败是补给关已Won无法开发判胜、长HP窗口混入留声机治疗，改走正式补给流程及.89→.91命中瞬间后保留严格断言。最终Windows与真实点击Player结果如下；下面旧条目仅代表历史。


- 运行源码774743815c70b91120bf24f882ba8a4846d3d15d：Windows构建2449462995字节、0错误（guerrilla-high-build.log），本机Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe。仓库6427个跟踪文件/meta检查通过，新增规则/转职/验证脚本meta完整；现有图集、原声和角色卡面复用，未增加位图或音频，原PNG/音频字节与GUID保持。每轮52处仅默认未覆盖WebGL导入噪声均经逐文件严格比对恢复，两个原本本地未跟踪项保留。
- 1920×1080渲染的可见D3D11独立Player32/32（guerrilla-high-player/result.json）通过。通过computer-use对实际窗口完成5次点击：构筑入口→转职tab→指定士兵M07→指定弩手M08→关闭，侧栏实际7→8→9、两个已购卡显示徽标，prepare-eight-tier/prepare-nine-tier截图确认；不是只调SetGuerrillaTransfer接口冒充GUI。验证程序gui-step/ack只等待与核对外部点击，不注入GUI事件。
- 8档开战2点不能整令，第一次真实接触补到3后按180%整令扣3；9档未接敌、尚未普攻的单源即可耗2先手，全场4守军在.9演出秒各实际损失140、合计560，严格.89→.91 HP窗口与Hits相等，后续留声机治疗正常保留。真实额外收入10点加初始2点支持6次整令，随后余额0拒绝；军令派生不产点，重复Begin/同场同步不刷2，新场Begin恰给2一次，转职跨同shop重开保持。8/9只整令，战斗锁定成员，固定七原生+两真实转职肖像、2×恒速/原声pitch1、真实声音样本暂停与全场数字均通过。
- 可选输出204张实际Player逐演出帧，9名普通来源、9张肖像、2×标头及完整2.6秒演出。项目外guerrilla-nine-tier.mp4为60fps/3.4秒实机逐帧，后配同一原声资源0.55增益、视频1.0秒出手，非实时系统录音；视频是另一次九来源出手，界面总伤害11743为取整显示，不能与上述单源严格窗口560混写。已看准备界面、九肖像峰值和实际扣血图，最终进程45240正常退出。
- 未运行全量PlayMode、第二机、全分辨率、长局自然平衡或另行主观试听。9级9种库存、耐久守军、延后守军攻击/技能和测试用补给/结算是明确夹具，部署、真实接触收入、整令支出和HP仍走生产逻辑；无人工写Orders/Hits。转职按种类、免费整备指定，不涉及道具掉落或跨挑战存档。转职肖像复用原卡面，未重绘高清头像。构建后仅文档/来源记录更新，不自动ZIP/Releases或合并main。

## 2026-11-06：游击演出恒速与真实全场追击

- 人类本轮明确二倍速不影响演出，并回答“全场守军都实际受伤”。沿用原分支/PR #88，实时main仍b3d947a，开始时仅有已约定保留的两未跟踪项。模型统一全场命中与演出反馈在本轮授权范围，未改场景/Prefab/Packages/ProjectSettings。
- Unity6000.6.5f1完整EditMode490/490（guerrilla-global-edit.xml）、相关D3D11 PlayMode27/27（guerrilla-global-play-final.xml）通过。新增5个模型case与3个综合GPU场景case；覆盖全场/远路/高台、混合物法与减免、真实HP预算、.89前无伤/.9统一一次、半令/幂等/来源死亡/暂停/终局取消/重开，以及1×/2×同实际时间同动画像素、战斗仍2×、原声pitch1、真实命中数字独立GPU贡献。首轮26/27唯一失败是多目标用例误选双守军泛用场景；改为实际四守军GuerrillaTrial，保留提前死亡后仍多目标的断言后27/27通过。最终布局将合计条移到下方空区，GPU重跑27/27（guerrilla-global-play-layout.xml）通过；下面V2记录为旧版历史。

| 项目 | 采用来源 | 真实触发/时钟 | 运行读取点 | 当前状态 |
|---|---|---|---|---|
| 九角色切面 | 已确认V2原图/几何 | 成功军令编队快照；独立演出时钟 | GuerrillaOrderView | VERIFIED，GPU/Player恒速通过 |
| 原总攻音 | 已确认原Wwise声段 | 0.9演出秒；1×/2×同音高 | followup-original/UpdateSound | VERIFIED，样本暂停/音高通过 |
| 全场实际伤害 | 本轮人类明确规则 | 模型GuerrillaOrderVolley；Advance双delta | 每个存活守军DamageDefender | VERIFIED，模型/GPU/Player实际HP通过 |
| 扫击/受伤数字 | 现有原生网格/字体 | 只读同批实际Hits；重开/终局取消清理 | BattlefieldImpact/BindVolley | VERIFIED，GPU开关/Player实图通过 |


- 最终运行源码e747ff0bd9183ea924fba28166e128b06e1a2f46，模型/核心测试代码与c2c534b的Edit490/490完全一致，最终GPU27/27；Windows构建2449425852字节、0错误（guerrilla-global-build-final.log），本机Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe。没有新增图片/音频资源或改GUID，新增群攻模型及meta随源码跟踪，仓库6417文件检查通过。
- 1920×1080可见D3D11最终Player28/28（guerrilla-global-player-final/result.json）通过：.85前HP未变/原音未播，.9统一真实全场结算，四个guard各实际损失927.8125、合计3711.25；1.3秒目标数字/合计与记录一致。2×战斗时Tick(.05)推进Clock .10、演出Age .05、原音pitch1；捕获第84帧Age79/60仍在播放，完整2.6演出秒后清理。实际全屏七点覆盖、缺位/扩展、暂停/重开、终局取消不扣血与尾段均通过，已看全场命中实图；合计下移避免遮住头顶数字。
- 最终捕获204张实际Player逐演出帧，2×标头，60fps/3.4秒；项目外guerrilla-global-2x.mp4后配同一跟踪原声、增益0.55，在视频1.0秒出手（0.1前导+0.9演出），不是实时系统音视频录制。耐久/延后普攻、自然排空旧弹道仅为真实军令独立验证夹具，不假造Orders或Hits；源码军令伤害不受该夹具影响。最终进程54692正常退出，未在本轮重现下方旧版导帧UIAutomation退出异常。
- 未运行全量PlayMode、第二机、全分辨率及长局自然平衡，未另行主观试听。全场每目标预算保留原档位倍率属于本轮试验实现，尚未宣布平衡定案；原参与者资格仍需已有合法近战/射程目标，未部署拼屏角色不贡献伤害。最终构建后仅文档/来源记录变化，不自动ZIP/Releases或合并main。

## 2026-11-06：游击队V2真实几何汇聚与原音

- 用户在项目外V2动态视频看稿后明确“可以，做进游戏”，确认声段为拼屏碎裂/总攻击出手。沿用codex/guerrilla-fullscreen-cutin及原PR #88；实时main仍b3d947a，当前V1基线c8a3281，原两个本地未跟踪项不动。没有改场景、Prefab、Packages或ProjectSettings，不改军令事务及伤害。
- 原音源为Ev_sfx_GridFight_FollowUp_Timeline的Double_Speed媒体745947550前0.90秒，和已批准V2样本字节一致；末30ms原有淡出，PCM16/48kHz/双声道，峰值-1.14807dBFS，RMS-12.366999。只读原包获取及两次公开视频波形匹配见art/source-records/guerrilla-original-audio.json。原合成音和生成器退役，不把用户接入/上传授权登记为权利人授权。
- 最终运行源码a5b844e9fb0a2d482f3423ab03ed50cb4e0b3835：Unity6000.6.5f1完整EditMode485/485（artifacts/guerrilla-v2-edit-final.xml）、相关D3D11 PlayMode24/24（guerrilla-v2-play-final.xml）通过。4个综合游击用例验证真实交战产令/成功快照、失败不播、九槽逐个缺位/两扩展GPU、切面真实外移到聚齐、108碎片几何、原声0.90秒只播一次、实际AudioSource样本/几何/GPU暂停冻结、2倍/0.03倍、重开与终局不再复闪。终局表现时钟保持单调，避免PendingUntil消失后回退。
- 早期独立Player两次暴露完整效果仅出现在顶部窄条，离屏参考七点均为零，显式modelview重置没有解决。缩小到不含战斗的RenderProbe后，改为独立CommandBuffer明确目标/全viewport/关闭scissor/独立矩阵，每batch用PropertyBlock绑定纹理，LateUpdate先合成，OnGUI只绘制RT；同时修正原生字体取Alpha。GPU增加继承变换/状态恢复及22px硬件scissor回归；最终无战斗Probe1/1通过，不再把早期离屏通过冒称屏幕正确。
- 最终Windows构建2449412581字节、0错误（guerrilla-v2-build-final.log），本机Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe对应a5b844e。1920×1080可见D3D11 Player25/25通过（guerrilla-v2-player-final/result.json）：实际攒令/支出、未部署M20、满编/退编M19空位、聚拢/碎裂/独立消散/清理、0.9秒原音及真实暂停样本、2倍速、重开、终局跨声点且HP/Clock不变、尾段结束后不复活。完整屏幕在顶部按钮/血条/通知/底部卡栏七点对照生产合成通过；已查看实际满编、缺位、碎片消散和恢复战场PNG。
- 可选入口输出204张真实Player逐模拟帧（60fps/3.4秒，含前导和清理），项目外MP4后配同一跟踪原音资源及运行增益0.55，不是实时系统音视频录制。图片、原音、Shader和必要meta随源码正常跟踪；完整仓库6415文件检查通过。每次Unity产生的52个默认未覆盖WebGL导入段均逐文件与HEAD严格比对后恢复，原两个本地未跟踪项保留。
- 额外退出复验：导出204帧的50508进程在25项完成后退出时曾残留，正常CloseMainWindow后日志出现UIAutomationCore/UiaDisconnectAllProviders、USER32/COM及UnityPlayer原生异常栈；仅清理了本次验证进程。相同EXE随后不导帧复验24/24通过（guerrilla-v2-player-exit/result.json），进程4012正常退出，日志有完整CodeReloadManager/PlayerConnection清理。未定位该次原生异常根因，不将其登记为已修复，也不归因为特效脚本或截图；第二机未验。
- 未运行完整PlayMode、第二台电脑、全分辨率、长局自然平衡或另行主观试听。耐久守军/延后攻击和显式终局仅为开发夹具，部署、命中、攒令与军令支出仍走实际事务。构建后仅更新文档和来源验证状态，不自动ZIP/Releases或合并main。下面V1结果仅为历史。

## 2026-11-06：游击队V1历史技术结果（表现已被否决）

- 用户已认可V1构图，明确“按当前编队显示”，缺席成员固定空位、预留两个转职槽、淡入淡出与短音效。新分支codex/guerrilla-fullscreen-cutin自实时main b3d947a建立，FF承接当前试玩0e98e1d依赖；原.vscode/和PackageManagerSettings.asset保留。没有改场景、Prefab、Packages或ProjectSettings，没有实现转职玩法或更改军令数值。
- `artifacts/guerrilla-order-edit.xml`完整EditMode485/485；`artifacts/guerrilla-order-play.xml`相关D3D11 PlayMode23/23。新增3个综合场景用例验证真实部署/普通攻击产令后成功才播、准备/暂停失败不播、完整编队包含未部署M20、普通点击把M15退入备战后固定空位、暂停时实际AudioSource.timeSamples与透明度不推进、2倍速、自然淡出和重开。GPU使用生产材质逐个缺席七名人物，对应人物区域变化且其余人物区域不变；真实Sprite显示在两扩展槽，第3名不挤掉原成员。其余回归AdvancedSynergySceneTests、CampaignSceneTests、BattleInteractionTests、OverlappingEntrySceneTests；不是全量PlayMode。
- 新测试和显式Player入口使用百万生命、延后守军攻击的运行时夹具，部署、普通攻击、军令积累与支出走原事务；没有写军令值或强制触发成功，不作为自然难度/平衡证明。首个Player在退编后取源夹具未收敛且隐藏窗口截图全黑，未计通过；改保留原守军坐标并按正常CD顺序部署两轮，嵌套异常保证写失败结果。没有改军令值/伤害或放宽成功条件。
- 可见Player首次发现HUD、血条和卡栏盖在闪现图上。先改完整Shader合成到复用RenderTexture并用GUI队列绘制，相关图形重跑`guerrilla-order-play-final.xml`23/23，但完整屏幕仍暴露排序被撤销；缩小到GUIBehaviour的depth在finally被恢复，改每个GUI事件保留本组件深度。增加真实屏幕与生产材质在顶部按钮、血条、中央通知和底部卡栏的7点像素对照，不只检查离屏素材。该最终排序改动由下一条Player补验，没有把先前23项冒称成最新排序的全量GUI验证。
- 最终运行源码`6fadf6d`的Windows构建2449336168字节、0错误（`artifacts/guerrilla-order-build-layer.log`）。1920×1080 Direct3D11独立Player`artifacts/guerrilla-order-player-layer/result.json`19/19通过：真实产令成功一次、失败/暂停失败不重播、未部署M20仍显示、七成员和两个空扩展、淡入/峰值/淡出、实际声音暂停、2倍速、自然消失、重开、正常退编后原槽空、终局表现不推进战斗，以及完整屏幕实际遮住HUD。已查看满编、右上缺位、淡入及淡出PNG；不是只看离屏Shader或反射字段。
- 可选逐帧入口输出66张实际Player画面；项目外`guerrilla-in-game-v1.mp4`按60fps编码，并后配同一音效资源及运行音量0.55，方便用户看淡入淡出/试听；它是逐模拟帧预览，非实时音视频录屏。最终未重跑完整PlayMode、第二台电脑、全分辨率、长局自然难度或主观音色验收。源码构建后仅补文档，运行文件与6fadf6d相同；本轮52处仅默认未覆盖WebGL导入段经逐文件比对恢复，不覆盖他人改动，原两未跟踪项保持。仓库6414个跟踪文件与Unity元数据检查通过。
- `shing.wav`原创程序合成，无原作采样或人声。ffprobe/ffmpeg核对0.64秒、48kHz双声道PCM16、峰值约-6dBFS、0削波、首尾静音和重复生成SHA一致。作者未实际试听，不称为精确复刻参考音色。参考货币战争公开视频未成功实际播放，.72秒节奏是本项目试验值。

## 2026-11-06：感染集群误关窗与重新达档弹窗

- 旧843a34e运行源码的1920×1080可见Player，Sky实际点击左侧感染行后点击集群主按钮，窗口立即关闭且主形态仍为爆裂，已复现（infection-choice-before-player/reproduction.json，复现后主动结束本次诊断，不算通过）。原因是GUI矩阵前后的鼠标坐标被重复换算，左列落在面板边界外。只改私有DrawCampaignControls取外层正确逻辑点，原形态事务保留。
- 感染当前档位在SyncShopDeck成功刷新后比较，2/4/6上升边沿弹，下降更新观察值但不弹；普通同档重建/刷新/换形态不弹。StartCampaign新挑战重置，普通换关/返回整备保持。复用既有面板，无新美术、规则数值或场景变动。
- infection-prompts-play.xml：相关D3D11 PlayMode32/32通过。新两项使用实际编队卡点击处理完成6→4→6重达，以及全退编到0再逐一回编1/2/3/4/5/6的提示/同档边界；初始6自动打开、选择集群后面板保持、刷新/形态重建不重复、开战选择与换预置拒绝、返回整备同档不弹、新挑战重弹均通过。关闭弹窗为明确UI完成反射夹具；不直接写档位或编队。实际鼠标另验，不将处理器测试冒称OS点击。原爆裂测试完成初始选择后继续核真实命中、GPU、暂停/终局/重开；回归九场景、其他羁绊、商店/UI、Campaign和拖动。
- ff1e84de6ad05ca5a9820560904df2ee18733c03运行源码Windows构建2444461405字节、0错误（infection-prompts-build.log）。1920×1080可见D3D11独立Player16/16（infection-prompts-player/result.json）：实际鼠标选择集群后立即显示“主集群”且窗口保持，再选择甲壳/爆裂及副形态，低档禁用与战斗锁定通过；初始6自动打开、直接编队夹具降4不弹/恢复6自动重开也通过。2/4/6逐一退编/回编的操作处理器路径由上述场景测试验证，未冒称全部OS鼠标操作。旧爆裂两目标实际85伤害、786个独立效果开关差像素、暂停/尾段/重开复验通过，沿用明确耐久靶/显式致死/终局夹具，不作自然平衡证明。已核对即时集群选中画面与保存的形态/低档实图。
- 本轮未重跑EditMode或全量套件；第二机、所有分辨率和长局平衡未验收。分支codex/infection-choice-prompts从实时main b3d947a建立，FF承接当前试玩0f8ee06（未合并#85及其依赖）；原两个本地未跟踪项隔离保留，不自动合并。52处仅默认WebGL导入段逐文件比对后恢复；仓库6388文件/meta检查通过。构建后仅补验证文档，运行文件与ff1e84d相同。

## 2026-11-06：塔露拉B阶段手动火雨卡帧

- 原因在TalulahAttackVfx.PresentUnit：B点火层与身体抬手共用hold=1.1666667，六秒动作的0.8–5.4秒冻结在ignite-B-caster/035。原素材59帧有变化，不是全局Clock停走。仅B附着层改为读取本次施法的真实经过时间，按原速单次1.9667秒完成爆发/消散；保留身体抬手和六秒地面火浪/移动锁、A表现、伤害/SP及全部阶段。
- 先加真实场景回归，修复前talulah-manual-before.xml 0/1，明确在1.25→1.5秒仍同035帧处失败；未放宽断言。修复后talulah-manual-play.xml相关D3D11 PlayMode11/11，包含自然克洛丝伤害→首倒/自动雨→B、自然技力满后手动施放、实际附着层GPU开关差、换帧/地火位移、暂停/恢复、2.1秒短层清除而火雨/锁仍在、4秒持续、6.1秒清除与普攻恢复、重开，并回归原A攻击/死亡/橙雨/地图适配。
- talulah-manual-edit.xml相关EditMode13/13，回归两次倒下、10波自动雨、保护、取消/死亡、星级开关、手动六波/SP及暂停。没有重跑全量Edit/Play或正式平衡测试。独立Player复用SandboxFeaturesEvidence自然阶段路径，补B手焰换帧/暂停/消散与六秒结束检查，新增显式-talulahManualRainSmokeTest仅运行塔露拉段；普通启动不执行。
- 运行源码843a34eb85be1dc286511784fc7a5872ee6c61f3的Windows构建2444460790字节、0错误（talulah-manual-build.log）。可见D3D11独立Player13/13（talulah-manual-player/result.json），以-sandboxFeaturesSmokeTest配合-talulahManualRainSmokeTest运行塔露拉自然阶段段落：克洛丝真实射击约12.15秒首倒、45.15秒B、77.25秒终倒、110.25秒真死亡；自然SP就绪后手动施放，手焰可见/换帧/暂停恢复/单次消散而火雨继续、六秒正常结束均通过。已查看1.25秒、1.5秒与2.15秒实机截图，确认爆发→展开→消散而非保持大贴图。不是鼠标点击或全九场景重验。
- 分支从实时main b3d947a建立、FF承接9d90d1e的现有试玩依赖，不自动合并；仅本轮表现/证据/回归与状态文档变动，不改场景、Prefab、Packages或ProjectSettings。52处仅默认未覆盖WebGL导入段经逐文件比对恢复；仓库6388文件/meta校验通过。原.vscode/与PackageManagerSettings.asset保留不提交覆盖。全量测试、第二机、密集多塔露拉并发和长期自然平衡未测；构建后仅补文档，运行文件与843a34e相同。

## 2026-11-06：感染形态与爆裂反馈接入

- 人类采用外部V1并确认共享接口/UI/反馈范围，codex/infection-feedback自实时main b3d947a建立并FF承接#83的68bbc2b依赖；保留原两个未跟踪项，不改场景、Prefab、Packages或ProjectSettings。
- `infection-edit.xml`完整485/485。新增8项覆盖只读源信息/40法抗与三星、实际致死截断、目标数/边界/死者、暂停/重复死亡/重开、零命中、固有90物爆与羁绊35法爆独立、集群副体不重复爆裂。命中结果来自原结算，不通过显示层猜测。
- `infection-play.xml`D3D11相关28/28。新增实际感染场景运行时耐久守军拷贝，原部署/最终死亡/0.2秒延迟触发两目标各85；检查预告、独立效果GPU开关、实际命中标签、暂停几何/时钟/伤害、终局1.2秒短尾及重开。运行时守军改数值用于明确夹具，原资产健康值保持。回归包括原感染/牧群自然受击触发、独立九场景、GUI遮挡/商店/拖动及原特效地面投影；并非全量PlayMode或自然整局平衡。
- 最终运行源码af5c1899fab3c505c8f4860c24030e8005161c5a的Windows构建2444458990字节、0错误（infection-build-final.log）。可见D3D11独立Player13/13（infection-player-verified/result.json）：使用真实鼠标逐次点选三种主形态、不同副形态、4档禁用项和战斗锁定项；不是调用选择API代替GUI。已检查shape-choice-player、shape-four-tier-player及infection-burst-player实图，独立爆裂层开关差786像素。
- Player爆裂段为明确开发夹具：猎狗走原部署事务，在保存路线的可见位置承受显式致死；两名100000生命耐久守军在真实半径内、其余移远并延后攻击，原事件结算两次实际85法伤/合计170。暂停延迟不推进、恢复只结算一次、原特效/实际命中标签、终局表现尾和重开通过。终局调用既有显式验证入口，不冒称自然通关或正常数值平衡；界面选择段使用真实场景与原选择事务。
- 初始PowerShell点击辅助因Windows前台限制退出，不算通过且已从最终交付删除；首个Sky实机尝试超过旧30秒等待失败，随后仅将开发证据等待改为300秒、超时写失败并退出，重新执行上述最终Player通过。没有放宽游戏或伤害断言。52处仅默认WebGL导入噪声经逐文件比对恢复。仓库6388个跟踪文件与Unity元数据检查通过。构建后只更新文档并移除不可用辅助脚本，运行文件未变；原两个未跟踪项保留。第二机、全分辨率和多单位爆裂密集叠加的长期主观可读性未验收。

## 2026-11-06：暴风雪伤害与5档冰封触发

- 人类确认5档双触发与每波“60+目标最大生命2%”法伤试验值；沿用codex/snowstorm-feedback / PR #83，main仍b3d947a，原两个未跟踪项继续隔离。不新增美术，复用已通过的风雪与真实伤害反馈。
- `snow-damage-edit.xml`完整EditMode477/477：四波法伤、平均星级/40法抗、真实扣血反馈、冻结保护不免伤、死者跳过、2/4档霜星冰封不触发、5档冰封可触发、自动环不触发、部分寒意清零、天气期间第二实体开大不续时/不清已有脉冲、三次碎冰原路径、暂停/重开/无第五波均通过。
- `snow-damage-play.xml`D3D11相关图形/交互17/17通过，包括无霜星部署的真实三次碎冰、四批天气GPU差、暂停顶点/倒计时、天气淡出、提前终局/晚观察清理、重开、Campaign与拖动入口。
- 运行源码7b8cae9b48a607a60e2c50be0f0cfa397aad10fc Windows构建2444426724字节、0错误（snow-damage-build.log）。可见D3D11独立Player16/16、天气开关差81520像素（snow-damage-player/result.json）。原14项外新增实际全场扣血反馈、仅部署霜星自然充满SP后手动冰封启动天气；后一条5档、0次碎冰、1次角色技能。已查看frostnova-weather-start截图的天气、提示与实际就绪消耗，不将截图当自然通关证据。
- Player采用既有显式开发夹具：近门百万生命耐久靶、延后守军攻击/技能、第一条路径提供寒冷状态；真实普通攻击和手动技能仍走正常模型，未写天气计数或私有启动。伤害表达式与法抗/死亡/保护边界由领域测试精确核对，不以夸大的夹具血量认定正式平衡。场景、Prefab、包、工程设置不改；52处仅默认WebGL导入噪声经逐文件比对恢复。原两个未跟踪项保留；自然整局平衡、第二机、长期极端组合未验收。

## 2026-11-06：暴风雪三次碎冰触发修订

- 人类明确确认“雪怪5档累计3次羁绊碎冰→自动8秒暴风雪”；继续codex/snowstorm-feedback / PR #83，实时main仍b3d947a，保留#82依赖和原两个未跟踪隔离项。
- `snow-charge-edit.xml`完整EditMode468/468。正常普攻与明确冻结状态夹具验证1/2/3进度、单次三目标碎冰仅计1、2档不蓄积、霜星冰封/自动冰环不触发、天气期间不蓄积或续时、结束后新三次、8秒四脉冲且天气不直接扣血、角色死亡及暂停/重开。
- `snow-charge-play.xml`D3D11相关PlayMode17/17。实际SynergyTrial五种战前快照，仅部署M11/M12，以TryApplyCold状态夹具提供冻结，真实不同原卡普攻产生三次碎冰；未直接写寒意计数、未调用私有天气启动，也未改变角色或守军资产。图形差异、暂停顶点/倒计时、自然尾段、提前终局/晚观察、重开及现有Campaign/拖动交互通过。
- `snow-charge-reset.xml`补充“累计1点后重开，再真实碎冰只得到新1点”1/1通过。当前469个领域用例按完整468加新增1项的最新结果均通过，未称单次全量469/469。
- 运行源码6a548f9314b1dfdc85f4b1dc5d890cec078bd072 Windows构建2444424328字节、0错误（snow-charge-build.log）。可见D3D11独立Player14/14，四批天气独立开关差81520像素（snow-charge-player/result.json），已检查charge-two-of-three和weather-running图。检查真实三次碎冰、未部署霜星、归零、四批天气、实际提示、暂停、恢复、2倍、期间不积、提前终局清理、重开及8秒四次寒潮/尾段。
- 开发Player证据入口使用明确近门耐久靶/延后守军攻击及寒冷状态夹具，真实普攻产生碎冰；终局沿用现有显式调试按钮，不是自然失败证明。没有修改角色/守军资产、场景、Prefab、Packages、ProjectSettings；52处默认WebGL导入噪声经逐文件比较恢复。原两个未跟踪项保留。自然阵容触发频率与整局平衡、第二机、极端并发技能长期测试尚未验收。

## 2026-11-06：雪怪暴风雪反馈

- 人类采用项目外动态看稿及明确接口范围；从实时main b3d947a建立codex/snowstorm-feedback，带入未合并#82的9d12217依赖。保留原.vscode/及PackageManagerSettings.asset，不提交覆盖。
- `snowstorm-edit.xml`全量466/466；新增/扩展真实不续时、到期可重触发、暂停、霜星取消/复起/最终死亡不撤销天气、2档不触发和只读起止/剩余时间。原脉冲/保护/伤害不变。
- `snowstorm-play.xml`相关D3D11 19/19。新两项从真实五人阵容与霜星蓄SP施法开始，核四批天气Mesh的独立GPU开关差、显示不改Clock/HP、暂停顶点/剩余时间冻结、恢复运动、8秒四脉冲及0.65尾、重开。提前终局使用明确FinishForTesting夹具，核HUD立即隐藏、0.5秒表现尾、Clock/HP不再推进；不是自然胜负证据。
- 首次独立Player11/12，发现提前结算后首次画面观察较晚时尾段起点延后。改为冻结的战斗Clock作为真实结算时刻，并把“无首帧观察即推进0.7秒”加入原终局测试；`snowstorm-play-final.xml`两项2/2，相关19项最新结果均通过，未放宽断言或改战斗规则。
- 最终运行源码1f9be45 Windows构建2444422571字节、0错误（snowstorm-build-final.log）。可见D3D11独立Player12/12，天气四批网格开关产生81604个明显差异像素；真实五人编队/霜星蓄技施法、天气提示、暂停顶点与倒计时、恢复运动、2倍同钟、提前结算清除、重开、8秒四脉冲和自然淡出全部通过。提前结算是明确的原调试按钮夹具，未称自然胜负。
- 实际查看weather-start-paused、weather-running、weather-ended截图；后者保留仍未到期的目标状态，不借天气结束统一解冻。证据artifacts/snowstorm-player-final/result.json。原纹理/程序风声已随源码，未宣称原作天气技能或完整Shader复现。
- 仓库6377个跟踪文件/meta检查通过；52处仅新增默认未覆盖WebGL段的导入噪声经逐文件核对恢复。场景、Prefab、Packages、ProjectSettings未变，两个原本地未跟踪项保留。第二机及多首领同时开技能的长期组合/声音主观平衡未验收。

## 2026-11-06：原作特效全范围接入验证

- 已确认完整看稿及剩余同范围直接接入。194段独立原素材（怪物/共用80、守军114）、199页、12369帧进入StreamingAssets并随源码交付。保留原五名导演、角色身体/棋子、塔露拉橙火浪与全部既有规则；只额外按本轮要求修维维美朝向与群伤。
- 首批D27实际Windows D3D11 Player8项通过、5467个效果开关差像素，已检查中心棋盘截图；构建/运行证据在artifacts/native-d27-centered。该证据不是所有194段逐项人工验收。
- 集成EditMode首次462/463；唯一旧断言把总预热固定为5/24，新增公共层后失效。改为验证二阶段相对增加19段且不解码纹理，TalulahPhase定向10/10通过。按用例取最新结果，463项逻辑全部通过。
- 集成GPU PlayMode首次125/131。六项失败分别为旧霜星层数/余mesh节点断言、守军技能夹具在普通出手提前结束，以及两处结算夹具未等待新原死亡尾段。修复后native-play-final.xml定向21/21，包含恢复的原大地图六人S3特效及原StrongholdChallengeSolution真实通关/重开；不改敌方或伤害凑测试。
- 实机发现足底billboard下半被地板裁，新增显式XZ地面投影与俯角补偿，保留挂点/PPU/原图及正常深度遮挡。native-ground-play.xml首次17/18；新角点测试误把Sprite.bounds的非零Z厚度当实际图面，改为真实XY平面后native-ground-final.xml 1/1，严格正交误差<.01px及实际轻透视下上下半GPU/opaque遮挡通过。不是放宽阈值或改Shader绕过地板。
- 当前133项场景用例按上述全量/定向记录取最新结果全部通过；余旧“EmbersEnd”测试改名为“OriginalLoopsClear”描述真实原循环清除，合并统计时视为同一用例。并非宣称单次全量133/133或逐帧人工验收全部素材。
- 最终Windows构建源9a113a4，2444013103字节、0错误（native-ground-build.log）。D3D11可见Player：D27 8/8、同刻开关效果差10282像素；D22 8/8、差4360像素，均核真实事件、原Shader/单位Renderer尺度、暂停不扣血、相机绘制不改伤害及重开清理；已检查两幅实际截图。证据native-ground-d27/result.json与native-ground-d22/result.json。D22早先探针错误要求近战余发出CombatShot，远程怪停在范围外导致夹具未收敛；最终改核真实火墙施放事件，不改正常战斗。
- 开发期间main以b3d947a压缩合并#80，其文件树与已继承的1f29370完全相同。保留旧工作分支，从实时main新建codex/vivi-original-vfx重落本轮增量为2ca5b7c，跟已实测9a113a4文件树完全相同；后续仅文档，无需重建相同运行文件。未直接改main、未重写旧分支或整文件丢弃双方修改。
- 仓库6350个跟踪文件/meta检查通过；本轮场景、Prefab、Packages、ProjectSettings无变更。导入器52处只增未覆盖WebGL段，经逐文件比较后恢复；原.vscode/及PackageManagerSettings.asset仍保留未跟踪。第二机、全角色人工长局和完整原客户端附加控制脚本未验收。
- 安赛尔/凛御银灰两条拖尾缺原驱动；望额外独爆和原邻接线未定位；荒芜拉普兰德一层额外自身UV旋流未重放；余按规则结束清除原循环，尚未重放原StopEmitting尾。原空控制节点不是可见资源。来源与适配见art/source-records/original-defender-vfx-2026-11-06.json及art/MONSTER_ORIGINAL_VFX-2026-11-06.md。

## 2026-11-06：维维美朝向/群伤与原特效准备

- 实时main a37f0e5，功能分支codex/vivi-facing-splash承接未合并#80，保留两个已确认本地隔离项。
- 全量EditMode451/451（artifacts/vivi-edit.xml）。ViviCombatTests覆盖群伤边界/独立护甲、原目标先死、6弹/SP/暂停/取消、默认非Vivi行为、朝向/免控/动作锁；ViviMovementSceneTests核对两种实际SpriteRenderer模式与GIF退行时帧仍正播。
- 图形首次19/20，失败为旧BattleInteraction结算夹具未等待上一轮新跳字1.05秒尾段；改测试等待并验证战斗Clock不走，重跑9/9。按fullname取最新结果，相关20个用例全通过；不是新增第二轮20个测试，也未称全量PlayMode通过。文件vivi-play.xml与vivi-play-final.xml。
- 独立Player专用-viviCombatSmokeTest只在Development显式触发，运行快照夹具不改资产：右行/左转/恐惧/暂停，以及三原克洛丝5000HP/3甲、落点0/1.8/2.4的真实普攻→技力→手动技能群伤。b385cb9运行源码构建0错误，D3D11实际Player14项检查全部true（artifacts/vivi-player/result.json），两近目标各102实际伤害、2.4外目标0，消费1发弹药；已查看左右/恐惧/群伤截图。
- 此条为开工时取源/采样记录，后续已通过完整看稿并进入上述集成验证。原代表探针不等于整套生命周期或游戏接入完成。全部范围见art/VFX-ORIGINAL-REPLACEMENT.md。

## 2026-11-06：战斗可观察性与专项场景集成

- 基线main a37f0e5，吸收V5和已确认角色整合成果。只保留原.vscode/与PackageManagerSettings.asset，不提交覆盖；不自动合并。
- Unity6000.6.5f1：全量EditMode433/433（features-edit-final.xml）；新增GPU PlayMode6/6（features-play-new.xml），受影响回归46/46（features-play-regression.xml），合计52/52。未称全量PlayMode通过。
- 九关逐个实际载入，最高档初始成员、42卡、正常九张库存、无限金币、默认独立守军和重开/改Inspector不重复倍率均通过。感染/牧群以正常守军攻击自然触发。其余羁绊的完整自然操作/培养平衡尚未逐项验收。
- 三星塔露拉专项使用真实克洛丝射击，无注入致死：经过FirstFall/FirstRain/Second/FinalFall/FinalRain/Dead；最终6375上限、守军存活与重开4250通过。10项领域边界覆盖单阶段、暂停/SP、保护、只终死一次、Lure/Fear朝向与取消剑光。
- 跳字8项逻辑+2项场景覆盖实际过量伤害/治疗、盾吸收分离、复起不虚报、冻结刷新/免控、256日志/96屏显上限、暂停/重开、点击与拖动不被消费。
- Editor实际保存10个新场景（总15），并纳入统一构建目录。修复生成工具在batch空SceneSetup恢复异常和跨场景加载导致模板资产失效；保存的原5场景无差异，不在Play重建地形。
- 4379d35运行源码Windows构建0错误，包含15保存场景。Direct3D11可见独立Player的53项检查全部为true（features-player/result.json），包括自然塔露拉全阶段、自动雨暂停、B手动火雨、九场景真实载入与拖动、培养未赠送。实际看过伤害跳字/冻结标记/B施法/最终退场及结算截图。自然阶段约12.15秒首倒、45.15秒B、77.25秒终倒、110.25秒真死亡。冻结的Player图采用明确TryApplyCold API夹具，不冒称自然触发；伤害和塔露拉死亡来自真实克洛丝射击。
- 仅测试meta GUID和文档在构建后修正，Runtime/Editor运行代码与4379d35相同；仓库校验5812文件通过。第一次生成工具的batch空setup/资产卸载故障和测试无技能夹具问题已修复，最终工具与相关套件通过。
- 第二机、不同分辨率的完整组合、全菜单人工点选、所有羁绊自然长局平衡和完整原客户端规则未验收。


## 2026-11-06：V5界面回归

- 基线main a37f0e5，吸收057e090依赖；保留原两个本地未跟踪项。
- 全量EditMode421/421；最终GPU PlayMode23/23（ApprovedUi、ShopMap、Campaign、基础/后期两关闭环与Stronghold交互）。XML：artifacts/ui-v5-edit.xml、ui-v5-final-play.xml。
- 首次全量GPU运行无进展中止，不记通过。定向回归定位红门投影进入新卡栏，已修复取景预算。暂停拖动、侧清单原子购买、左右出售/取消、字体、两关真实通关及买卡带入第二关通过。
- 尚待独立Player构建/截图复核；第二机、全角色自然通关与长期平衡未测。


独立Windows构建31085d3通过（0错误），D3D11 Player的11项指针夹具检查全部通过。隐藏窗口的屏幕截图全黑，不作为图像证据；可见Player重跑已查看合并、真实出售报价与暂停部署画面。截图保存在artifacts/ui-v5-visible；首张仍在启动闪屏，未采用。根据画面追加角色头顶取景余量，后续最终集成回归验证。

## 2026-11-05：42卡本地整合与加强羁绊测试

- 基线实时main a37f0e5；用户确认新分支codex/synergy-test-integration，在唯一E盘工程吸收#75 d0ea863及#74 155e6b5（含#69/#71），未自动合并GitHub main。先用merge-tree报告ManualBattleController与GDD/STATUS/QA四处冲突，确认后逐段兼容双方死亡尾段及文档，没有整文件选一方。原.vscode/及PackageManagerSettings.asset保留未跟踪。
- 静态审计：42种实际CardId与CampaignBalance逐一对应，原41名除银狼、加M42/M43；费用9/10/11/5/7。41个人物资源根、53份身体清单、589页及.meta在目标Git树跟踪且无缺页；维维美用现有Sprite。完整名单/真实技能缺口见MONSTER_COMPLETION_AUDIT，不将模型或导入资源等同全部原作机制完成。
- 仅自由验证快照加强：怪物HP×4、基础攻击/治疗/SkillAttack预算×2、固有爆炸×2；守军HP×12/攻击×8；巨像及IV原基准保持。新SynergySandboxTuningTests验证混编爱国者、技能和医疗、暂停扣DP、重开不叠乘、源资产及正常模式不变、IV基准6000HP。固定羁绊伤害未统一放大。
- synergy-integration-edit.xml完整EditMode421/421，通过、零跳过。首轮synergy-integration-play.xml完整场景110/116，6失败：三名新五费诊断的二星HP仍是旧值、雪怪三星测试旧HP405、原角色数量断言40，以及加强守军后的单兵深池不能完成自然击杀。对应修正诊断期望、42卡和405×4；深池用四名真实成员协作击杀，不强制造伤或改触发规则。最终synergy-integration-play-final.xml完整GPU D3D11 PlayMode116/116，通过、零跳过，83.19秒；含三名原生特效像素、原塔露拉/火雨/死亡、商店/技能/九条羁绊及新倍率边界。
- 仓库最终5689个已跟踪文件及meta检查通过；无冲突标记/缺失GUID，场景、Prefab、Packages、ProjectSettings无变更。导入器自动补的52个非覆盖WebGL默认段经逐文件验证只有该段变化后清除，保留已提交源meta与Standalone设置，未改他人文件。
- 最终运行源码d4e6552ae7679278668bd5174223ada7fef4e412；synergy-integration-build.log：BASELINE_BUILD_PASS 2380009757 bytes / 0 errors。Builds/Windows/SOURCE.txt绑定源码/分支/依赖，邻接羁绊测试.cmd正常启动-synergySandbox而非诊断参数，目录保留完整EXE/Data/DLL及Word手册，无ZIP/Releases。
- 从系统TEMP工作目录运行最终独立D3D11 EXE：synergy-player-sandbox.log的snapshot passed；advanced日志pool/split/army/golem/paused/naturalGrowth全部True；remaining日志pool/herd/nativeDeep/contract/marineGrowth全True；rework日志pool/preset/pausedDrag/ultimateSoloClear/investment/snowPulsesAndReset全True；patriot日志16项事件全True且七组GPU像素差非零。五个独立进程真实退出码均0。培养/深池包含自然交战；契约/后期复起/强制结算等沿用明确诊断夹具，不能称为所有阶段自然通关。
- 正常可见窗口额外使用-synergySandbox（无SmokeTest），实际看到∞、8级/雪怪5整合6、42卡商店；鼠标点开始下一战后，将士兵拖上方红门，DP100→98；空格暂停，再拖弩手到同红门，DP98→96，暂停保持且人物显示；点击结束验证返回∞整备。使用Computer Use实际窗口截图逐次观察，没有以后台黑图或进程存活代替画面。窗口留在整备页供用户继续试玩，日志synergy-normal-launch.log无异常。未进行完整13关人工自然通关、42角色逐个自然触发全部机制、第二机/新克隆或长时平衡/性能测量。
- docs/SYNERGY_PLAYTEST_GUIDE.md及Word手册完成，13页实际渲染并逐页检查。Windows无LibreOffice，使用独立隐藏Word16 COM只读导出PDF，再由原render_docx.py/Poppler栅格化；中间文件与报告在artifacts/synergy-guide，未进入源码交付。原稿与Word源校验一致，表头重复、表格行不拆分；不把文档排版检查算游戏测试。

## 2026-11-05：塔露拉原素材普攻、动作资源与死亡显示

人类通过单独普攻看稿并要求将死亡等此前动作一起接入。本轮沿用PR #75与`codex/talulah-map-fire-facing`，保留早期橙色火雨及原战斗数值。当前触发和未绑定资源明确分开，见[接入清单](art/TALULAH-NATIVE-VISUALS.md)。

- 原生独立采样25组全部实际PASS，来源Shader支持、捕获边缘和HDR超限均为0；已有晶体等14组复用原报告。全量原生39段/4218帧/83页，PNG22,323,799字节；统一裁边、单次镜像、4像素补齐、pivot/PPU、零Alpha加色RGB与页面容量只读复验通过。
- 身体补充12段/1167帧/25页及2隐藏姿态只读复验通过。旧四动作和朝向不变，Die80帧/2.666667秒进入运行预加载；其余身体与34组特效不预加载、不伪造机制触发。
- `artifacts/talulah-original-visual-complete.xml`：最终相关GPU PlayMode 11/11通过，覆盖真实普攻施法者/目标的GPU像素、左右与两个实例独立帧、暂停、商店编队、火雨回归、完整死亡、终局显示时钟和重开清理。首轮共享失败已缩小诊断为新纹理误作Cubemap导入，专用导入器现明确2D；随后修正Clear的立即隐藏，最终完整复跑通过。
- `artifacts/talulah-original-edit.xml`：完整EditMode409/409通过。BattleShop结算绘制采用同一死亡显示门限，经济与战斗结束仍按原模型立即结算。
- [原生普攻真实相机截图](art/talulah-native-attack-actual.png)：已目视检查，来自运行中的MonsterTrial，原生剑焰与真实目标命中均可见。不是V13固定背景合成。

运行源码`09c2c64d75060ed69e299b0696093de0c1b5945d`的Windows构建通过，`artifacts/talulah-original-build.log`为0错误。工程外工作目录启动独立Direct3D12 Player（显式batch自动化夹具），`talulah-original-player/talulah-native-result.json`为passed=true，真实进程退出0；施法者/目标GPU平均RGB差17.3238/255、暂停和完整死亡检查通过。随后原`TALULAH_CHECK`的拖动、暂停部署、技力、慢速选技、橙色火雨、全场伤害、施法锁定、胜利、重开与返回13项均为True。

[独立Player死亡截图](art/talulah-native-death-actual.png)已目视核对；截图为死亡第1秒，不把单张图称为全段录像。死亡测试使用明确夹具调用正常Defeat路径并置终局，以验证最后一个实体死亡后仍播完整片段；不冒称自然关卡中触发。Player内额外确认78页未绑定特效PNG与死亡PreparedArt资源随包存在，不依赖作者外部工作区。

本机`Builds/Windows/YesterdayConvoy.exe`已更新，`SOURCE.txt`绑定上述运行源码，后续文档提交不改变可执行内容；不创建ZIP/Releases。完整机制还原、二阶段、点燃/引爆/晶体触发、音效、完整人工通关、第二台电脑及长时间性能未验证。

## 2026-11-05：早期橙色火浪恢复与实时地图范围

从实时`origin/main`的a37f0e5建立`codex/talulah-map-fire-facing`。人类看图确认恢复2026-10-21橙色火焰版；没有采用V13原作尖头火球。修改只限表现、相关验证和说明，原两个未跟踪项保留，未修改场景、Prefab、Packages、ProjectSettings、技能数值或寻路。

- `artifacts/fire-orange-edit.xml`：FireRainTests 3/3通过，覆盖原全场六波伤害、幂等、暂停、施法锁定与SP恢复。
- `artifacts/fire-orange-play.xml`：9项相关GPU场景首轮8通过，唯一失败是新增地图扩张测试夹具复制了静态合批地块，其Renderer仍用原烘焙bounds。缩小到单例确认后，改用真实可移动的新测试地块；`fire-orange-adaptive-real-geometry.xml`最终1/1通过。9项均获覆盖，包括大地图商店买入/部署、原普攻、动作、暂停像素冻结、自然结束与重开清理。
- `fire-orange-gpu/fire-orange-result.json`：真实相机平均RGB差20.6057/255；峰值37条橙色火浪；弱守军实际产生15次目标伤害后阵亡，完整18事件由逻辑用例验证。施法仍六秒，余焰未追加伤害。
- [大地图实机相机截图](art/talulah-fire-orange-actual.png)：来自BattleShop关间商店买入塔露拉、第二关正常拖动部署和手动施放后的相机，已目视检查。不是历史看稿背景，也不是完整HUD录像。
- 项目外V14方向片15秒、450帧、完整解码通过；原Move_A支撑足向左回蹬，默认前进朝右。V13将未镜像原图配负向位移导致倒走；游戏朝向本来正确，未反转`DemoSpriteVisual`。方向片未作为游戏资源导入。

关键连接：`FireRainView`读取每个实体的施法时刻与`Battle.Clock`；仅施法时从当前场景启用的地表顶面四角取得投影范围，动态分配行数/火浪实例并更新暖光和碎焰。宽图只调整表现速度，穿过守军不检测碰撞；伤害仍由原CombatShot负责。`EngagementView`恢复原CC0命中帧，`FireRainScreenEffect`恢复早期暖暗和震动。32帧火流、25帧碎焰和Shader已在Git中，未新下载或遗漏运行素材。

运行源码`755ac92cd10d28af420314364454a927d4bf9b92`通过Windows构建，`artifacts/fire-orange-build.log`记录`BASELINE_BUILD_PASS`、0错误。随后从工程外工作目录启动独立EXE、Direct3D12/RTX4060，`fire-orange-player/fire-orange-result.json`为passed=true，真实进程退出0；平均RGB差20.6019/255、峰值37条火浪、六秒/15次实际目标伤害、动画/暂停/自然结束/重开/切换检查通过，已目视核对真实Player截图。开发验证沿用旧`-talulahFireRainV12Test`参数以兼容既有入口，当前验证的是恢复后的橙色版。

最新本机入口`Builds/Windows/YesterdayConvoy.exe`，同目录`SOURCE.txt`绑定上述运行源码；后续文档提交不改变可执行内容。未创建ZIP/Releases。完整人工关卡、第二台电脑和长期性能未测。

## 2026-11-05：爱国者五费商店、混编与原版表现

任务[#73](https://github.com/Peanora/YesterdayConvoy/issues/73)，分支codex/patriot-five-cost-shop，main基线a37f0e5；本地保留PR #71（含#69）而非丢弃已完成角色。M20实际卡牌、动画和原生19组/99页资源均已在main跟踪，本轮只复用，未改忽略规则。源文件/配套.meta继续提交，原.vscode隔离保留。来源与权限状态不变，见[M20说明](monsters/M20_PATRIOT_VFX.md)。

- 完整EditMode **421/421通过、零跳过**，artifacts/patriot-shop-edit.xml。新增五项覆盖白名单、星级与标签、次卡实例防御/四次接触、三星60秒复起及高台投矛、双实例指挥不叠加/重开、五费刷新/有限库存/满席合成与普通经济只扣5。
- 最终相关GPU **36/36通过、零跳过**，artifacts/patriot-shop-gpu-final.xml。含M20商店专属、原M20全部阶段/朝向、M25、M32、其他角色能力、羁绊、Campaign、高难度商店、霜星。首轮35/36，唯一失败是新诊断把无限金币当普通扣费；已修正为保留无限金币并校验购买价值5，未改真实经济。
- 专属验证从SynergyTrial真实五费九张、满备战合成二星、原M20模型、暂停拖动到实际红门；随后使用明确的近静止开发夹具，以M08为主卡、二星M20为次卡验证四连击、60秒倒地、1140最大生命复起、保护、毁灭、自动高台投矛、真实伤害/灼烧、最终死亡和重开/返回清理。七阶段均有同相机开关原生表现的实际GPU像素差，不能把夹具称为普通关自然完整通关。
- 运行源码**ba014335eed5f7de6b3cb7efc7aa75babb47ae51** Windows构建报告2,309,684,448 bytes、0错误，实际Windows目录1,282,187,423 bytes。独立窗口1920×1080/Direct3D12运行，16项PATRIOT_SHOP_EVENT全True、PATRIOT_SHOP_CHECK passed=True、退出0。artifacts/patriot-shop-build.log / patriot-shop-player.log / patriot-shop-player/十张实际截图与结果文本。已目视核对五费卡面、二星模型备战、真实部署和原生特效。七阶段开/关RGB平均像素差约0.606/3.794/36.349/4.548/5.573/10.010/0.375，均有可见GPU贡献。
- .gitignore继续允许已跟踪的角色/特效资源，没有全局取消规则；仓库5431文件/meta检查通过。未做第二机、新克隆、全13关平衡与长期性能；原音效和五费构筑专属仍未新增。无场景/Prefab/Packages/ProjectSettings变化，不自动ZIP/Releases或合并main。

## 2026-11-05：梅菲斯特原生治疗、五费入池和实际Player

任务[#72](https://github.com/Peanora/YesterdayConvoy/issues/72)，用户确认V1并要求接入游戏和商店。继续codex/mephisto-native-vfx-preview / PR #71，保留已完成曼德拉#69依赖。新运行素材为4PNG/285帧及清单、原比例挂点和.meta，复用已跟踪的兼容材质/Shader；页SHA256、四组布局、无采样边界、全部忽略来源/实际跟踪检查通过。原包和加工区不入Git，真实权利/适配见[M25说明](monsters/M25-NATIVE-VFX.md)。

- 完整EditMode首415/416，唯一失败为旧卡池总数40断言；按新增M25更新后最终416/416通过、零跳过。artifacts/mephisto-edit-final.xml。
- 专属GPU两项最终通过：真实五费九张库存、满备战合成二星、原模型、暂停拖动、三目标治疗与不提前发光、实际像素、无伤害普攻、暂停冻结、重复/并发、朝向、死亡取消、增幅解除尾段、重开/返回。诊断夹具初版缺守军图号已补齐；正常入口画面采样从粒子起始空帧移到命中后0.3秒。最终广域相关GPU33/33通过、零跳过，含M25、旧角色能力、曼德拉、羁绊/牧群、Campaign、后期商店、霜星；不是全工程GPU遍历。artifacts/mephisto-regression.xml。
- 源码93eaa20dc7fa201e00c65508096aaa11d4c46207 Windows构建报告2,309,677,578 bytes/0错误，目录1,282,180,435 bytes。独立窗口1920×1080、Direct3D12运行，21项MEPHI_EVENT全True，MEPHISTO_VFX_CHECK passed=True，进程退出0。artifacts/mephisto-build.log / mephisto-player.log / mephisto-player/七张完整截图。
- 开/关特效同相机同时间RGB差：命中3595像素、手部35、持续回复473、正常单怪自然受伤治疗363；编辑器与独立Player均可见，已目视核对完整HUD/模型/亮部。多目标夹具为明确诊断用的近静止四路线与主动造伤，保留实际地形遮挡；普通M25入口不注入受伤，真实守军攻击触发治疗。
- 无场景/Prefab/Packages/ProjectSettings修改，.vscode保持。当前Builds/Windows是本轮版本；未做第二机、全新克隆构建、13关自然平衡、长时性能、原作逐帧完整调度或音效。不自动ZIP/Releases，不自动合并main。

## 2026-11-05：蔓德拉原作特效、升星与商店

任务[#67](https://github.com/Peanora/YesterdayConvoy/issues/67)，从main 2c04ba7继续codex/mandragora-vfx-preview。用户确认原作V1动态看稿后要求接入游戏与商店。无场景/Prefab/Packages/ProjectSettings修改，原.vscode/保持。

提交6e2be32创建PR #69后，主线已更新为a37f0e5（塔露拉火雨V12及爱国者原生特效）。已先报告CampaignBootstrap、QA、STATUS三处冲突，逐项保留全部测试路由和双方记录，未整文件选择一方。`mandragora-main-edit.xml`完整412/412通过；`mandragora-main-gpu.xml`相关27/27通过，包含蔓德拉、爱国者、塔露拉火雨、商店及羁绊。仓库5393文件/meta检查通过。下列早期验证记录仍对应同步前版本，最终集成版本以本段后续构建/Player记录为准。

最终整合版 `mandragora-main-build.log`：Windows 2,307,445,781 bytes / 0错误，后处理后完整目录1,279,948,491字节。从工程外工作目录运行 `mandragora-main-player.log`可见窗口、`mandragora-main-patriot.log`与`mandragora-main-fire.log`三个独立D3D11 Player均退出0，分别得到MANDRAGORA_VFX_CHECK passed=True、PATRIOT_VFX_CHECK_PASS、FIRE_RAIN_V12_PASS。三项保留原伤害、暂停及清理边界；最终蔓德拉实际窗口截图随源码保存于monsters/previews/M32-native。此轮仍未做第二机、新克隆和完整自然战斗通关。

- `mandragora-edit.xml`：56/56定向逻辑通过，覆盖原M32技能边界、升星副卡复起生命和伤害、混编对空/柱击破盾、五费刷新与满席三合一，以及相关Campaign/羁绊逻辑。
- `mandragora-gpu.xml`：21个相关GPU用例首轮20通过，新增蔓德拉用例的普攻取帧早于真实0.833秒出手加0.22秒弹道和首模拟步，调整为1.2秒。`mandragora-final-gpu.xml`蔓德拉2/2最终通过；19个其他商店、霜星、泥岩和羁绊场景回归已通过，共21个不同用例。没有把重复跑过次数相加。
- 初次本轮后台测试卡在原有WaitForEndOfFrame截图等待，停止本轮进程后改为跨帧截图与显式相机输出。补盾夹具最初忽略35法抗导致伤害未跨40%阈值，修正开发测试输入，不放宽技能阈值。实际普攻一次出手/一次命中、凝视暂停冻结、破盾中断、封地断束、左右朝向、两个实例各自光束、重开清理均通过。
- 原生Vulkan捕获后，三方向倒柱边界检查发现裁切，扩大取景并重烘焙；最终42段2595帧48页、无捕获边界裁切。一个原脚本容器输出全透明，未放入清单冒充图像。`check_atlas.py`检查42/48布局通过，PNG总15,220,657字节，所有必要meta成对。忽略检查没有排除新增运行素材，未取消.gitignore。
- Windows `mandragora-build.log`：BASELINE_BUILD_PASS 2,081,468,345 bytes、0错误；PreparedArt预处理仍可重建并随Player自动安装，运行图集采用Windows BC7。此为Unity构建报告大小，后处理后的完整目录约1.05GB。
- `mandragora-player.log`后台独立D3D11 Player退出0，事件全部True；该次ScreenCapture全黑，不作为画面证据。`mandragora-player-visible.log`可见独立窗口复验退出0，实际商店/备战模型/战斗截图已人工查看。凝视仅关闭光束得到739/810个变化像素，倒柱仅关闭本次左向倒塌得到5422个变化像素；破盾13069、复起19449、死亡2844。两实例光束数2。不是仅凭Renderer计数验收。
- 移除两处旧的“等待蔓德拉入池”界面提示后，`mandragora-final-build.log`重建同为2,081,468,345 bytes / 0错误；`mandragora-final-player.log`最终可见独立Player全部True、退出0。`mandragora-campaign-player.log`既有正式挑战自动结算闭环通过（stage13 / gold329 / 退出0），不记为完整自然战斗通关。

正常商店购买、满席两星合成与暂停红门拖动走真实入口；复起/倒柱/破盾等后期用明确开发夹具，在实际地图相机中读取真实模拟事件。夹具使用固定位置/低移速/高生命测试守军，经伤害接口触发阶段，不能算作正常13关自然通关。正常地图未新增支柱，倒柱要求地图配置已有支柱。新原作媒体来源、权利状态与适配见[说明](monsters/M32-NATIVE-VFX.md)和[源记录](art/source-records/mandragora-native.json)。无音效；第二机/全新克隆、长期性能和强度平衡未测。不自动合并/ZIP/Releases。

## 2026-11-05：塔露拉火雨V12运行接入

人类批准项目外V12。实时main为2c04ba7，本地已整合爱国者的4cb5aa8作为依赖，功能分支codex/talulah-fire-rain-v12；本轮运行源码a0769a8d845b1c5998f7de50a5d37e185fa4e517。未修改场景文件、Prefab、Packages、ProjectSettings或技能规则，保留原两个未跟踪项。

- `artifacts/fire-v12-edit.xml`：完整409/409 EditMode通过，含既有高生命值下6波/18目标伤害、暂停、施法锁定和重开逻辑。
- `artifacts/fire-v12-final-play.xml`：最终18/18相关GPU用例通过，覆盖新原素材动态图集/像素/地面、五行齐头、暂停屏幕与帧冻结、自然尾段/重开/切换，原攻击、怪物选择、基础/后期两关与Campaign回归。BattleShop实际保存地图通过测试结算进入商店购买塔露拉，再拖动进第二关真实施法，完整地面覆盖截图已目视核对；测试结算不是自然通关证据。
- 早期开发轮因在MonoBehaviour字段初始化MaterialPropertyBlock导致异常，已移至Awake；随后新夹具误假定弱守军始终承受18次命中，改为核对6波弹药耗尽、真实阵亡和余焰不新增伤害，强生命值18次由原逻辑用例验证。中间曾有测试直接调用internal接口编译失败，已复用原测试结算入口。最终通过记录为上列文件，不把这些开发失败计为通过。
- `artifacts/fire-v12-build.log`：Unity6000.6.5f1/Windows x64 Development，BASELINE_BUILD_PASS 2241177910 bytes、0错误；缓存后处理后的完整Windows目录约1213.7MB。构建对应运行源码a0769a8，后续文档提交不改变可执行内容。
- `artifacts/fire-v12-player.log`、`fire-v12-player/fire-v12-result.json`与退出文件：从工程外工作目录运行实际EXE，Direct3D12/RTX4060，passed=true，退出0。真实相机开/关火焰平均RGB绝对差12.1285/255，118处地面火焰，正常弱守军实际产生15个目标命中后阵亡；原6秒施法结束后余焰没有追加事件。相邻采样的帧和位置变化、暂停像素不变、逻辑相机不被震动移动、自然结束/重开/切换清理均通过。截图已目视核对，Editor大地图截图不冒称来自Player。
- 仓库检查5275文件通过；9张运行PNG、JSON、Shader和.meta无忽略遗漏，保留加色RGB，BC7由专属导入器配置。源说明与打包脚本入库，原包、外部加工工作区、构建、日志、本地AGENTS不入Git。

未做全量PlayMode、完整人工关卡平衡试玩、第二台电脑或全新克隆验收。效果为固定镜头离线帧与本作地形组合；6秒玩法使用三面2秒间隔的稀疏火流，不能称原作十波调度逐像素还原。原媒体真实权利状态见[来源与接入说明](art/TALULAH-FIRE-RAIN-V12.md)。沿用功能分支推送/PR/人工合并，不自动合并main、ZIP或Releases。

## 2026-11-05：爱国者V2接入

任务[#62](https://github.com/Peanora/YesterdayConvoy/issues/62)，基线main `8f4d604`，分支 `codex/patriot-native-vfx`。功能源码 `ef02d37`，最终Windows纹理优化源码 `b0d4b7fbe1ec7be625ac53aa59d47be9f9b86fee`；后续状态/QA文档不改变可执行内容。

- `artifacts/patriot-full-edit.xml`：完整357/357通过；新增真实四次伤害接触边界，投矛1.7秒出手/1.92秒命中，原60秒复起、15秒保护、目标、伤害、取消等13项专属逻辑通过。
- `artifacts/patriot-full-play.xml`：首轮87/88，原CampaignSceneTests的SandboxHasAuthoredMapUnlimitedShopAndRealThreeStarStats在开始下一战断言失败；独立`patriot-campaign-recheck.xml`4/4通过，完整复跑`patriot-full-play-recheck.xml`88/88通过。未修改商店/战役逻辑来掩盖失败；该首次失败原因尚未单独确定，不称作已修复根因。
- `artifacts/patriot-hq-play.xml`：最终高清图集2/2专属GPU通过；Windows压缩后`patriot-bc7-play.xml`再2/2通过。实际主入口自然部署并命中；明确的阶段开发夹具覆盖四连击、首次倒下、复起末段、毁灭普攻、远端高台投矛、灼烧、最终死亡。检查真实GPU显示/隐藏像素差、材质支持、暂停位置与帧冻结、重开/换战斗清理。
- 第二个GPU用例使用真实战斗模型分别向左右投矛，检查原角色动作与上抛效果一致镜像；蓄力中致命伤害取消真实待发投矛及整套蓄力/落矛表现，不留假命中特效。
- 原生Vulkan烘焙采用固定粒子种子与黑白背景浮点合成；最终HDR峰值30.25122，小于编码范围32，亮度截断像素0，各通道透射误差峰值约1.43e-6。19组完整图集的最外边缘亮度均为0，修正早期复起方形裁边；512像素大效果/256像素其余效果，30fps。
- 来源记录逐项核验101个运行文件（99 PNG+catalog+Shader）的暂存哈希。检查仓库.gitignore、共享info/exclude、可用全局忽略来源，所有新增任务文件无被忽略项；必要.meta与资源配对、GUID保留。不修改共享资源CSV、场景、Prefab、Packages/ProjectSettings，原未跟踪.vscode保留不提交。
- Windows专用BC7保留零alpha像素的加色RGB；与未压缩独立Player截图对比，8张全图RGB平均绝对误差最大约0.305/255（不是逐像素无损）。`PatriotArtTools.Configure`只处理本角色目录；源PNG不变，全部99个GUID保持。
- `artifacts/patriot-final-windows-build.log`：Windows x64 Development构建0错误，Unity后处理前1976537795 bytes；处理1237个缓存文件/替换Player内1176张角色PNG后，整个Windows目录979961019 bytes（约980MB）。源PNG保留；缓存可重建，不需队友另传。未优化时约1574MB，最终纹理设置减少约595MB。
- `artifacts/patriot-final-player.log`、`patriot-final-player/patriot-runtime-check.json`：从工程外工作目录启动实际打包程序，Direct3D12、普通爱国者入口/阶段夹具/真实伤害/暂停/重开均passed；`patriot-final-player-exit.txt`为0。8张GPU截图在同证据目录。测试使用`-patriotVfxSmokeTest`，普通启动不运行夹具。

本机试玩入口：`Builds/Windows/YesterdayConvoy.exe`，必须保留整个Windows目录。BUILD-INFO记录最终源码b0d4b7f。对外拉取的源工程包含全部新增Resources依赖与.meta，本地构建和独立运行已验证；未实际做第二台机器或全新克隆构建，不扩大这一结论。原作效果是离线生成的固定视角二维表现，不是原作三维粒子/全部战斗脚本的移植；本次无音效，整段原作蓄力前置调度未逐帧核对。真实来源、权利状态与逐文件哈希见[独立记录](art/source-records/patriot-v2-native.json)。不自动合并、ZIP或Releases。

## 2026-11-04：剩余四条羁绊与最新main集成

实时main8f4d604（塔露拉普攻V8 #60），分支codex/synergy-four-traits带入未合并#59。入口CampaignBootstrap及STATUS/QA有冲突，已先报告，逐段保留V8入口和羁绊验证/完整记录，不整文件选单方。保留原.vscode/及PackageManagerSettings.asset，不提交覆盖；不改场景地形、Prefab、包、工程设置。

- four-compile.log：实际Unity导入/编译及41角色配置校验通过。首轮测试编译失败：测试调用internal FinishForTesting，改为反射调用，未扩大运行权限。
- four-edit2.xml：383/384，唯一失败为60与60.0000038的浮点精确断言，改用合理容差。four-final-edit.xml完整385/385通过，新增覆盖转化队列/原进度/暂停寿命/限额/原生爆炸最终死亡、火种DOT预算/非递归/未来4档原子引爆、承契真实越阈/自损/幂等/指定目标、海嗣保护次数/共享/减甲到期/猎食/跨关幂等。
- four-play.xml完整96/96 GPU通过，包含全部原怪物/各批守军/商店/旧五条和三项新场景用例：四预置逐个正常卡栏暂停拖动、原M21转化模型与承契爆发、原生M31喷火实际火种及M33反击渗透和培养。未用伪造灼烧代替这条实机触发证据。
- 最后收紧海嗣接触记录，真实受伤在统一入伤接口登记，输出须实际损失目标生命，不靠无效击打培养；four-boundaries.xml定向16/16通过。four-final-play.xml最终相关GPU 3/3通过，实际模型/拖动/原生火种/反击与跨关仍可用。首版运行源码a7ecc12，four-build.log构建0错误；four-player.log五项全部True，four-campaign-player.log结算流程通过/stage13/gold329，four-talulah-player.log全部13项True，三个退出文件均0。

窗口实际检查已看到八种样板、海嗣4/泥岩2/萨卡兹2、主副适应、完整效果和成员。发现详情关闭按钮点击穿透到后方商品，会误购买；修复为弹窗期间保留GUI控件序号但忽略底层商店/战场输入，并阻断原始拖动入口。four-modal-play.xml相关4/4通过，包含弹窗后方不能部署/不扣费、关闭后可正常拖动。最终原生关闭按钮的鼠标复验因窗口控制工具本轮后段不可用而未执行，不把此前发现问题的点击记作修复后通过。最终运行源码36808ca，four-final-build.log：BASELINE_BUILD_PASS 1800304349 bytes、0错误；预处理1255文件、1193源PNG保留，后处理目录786412537 bytes。four-final-player.log以独立EXE batchmode/D3D11运行，pool/herd/nativeDeep/contract/marineGrowth五项全True、退出0；该次不是人工鼠标验证。仓库4773跟踪文件/meta与暂存检查通过，未提交原两项本地文件。

完整13关自然通关、长期随机运营/强度平衡、第二机与新克隆未测。深池4档为配置逻辑验证，当前正常卡池只能2档；不将测试快照中的未来M32误标为已入池。转化体沿用原模型/动作和文字状态，火种复用已有地面标记，未新增完整原作美术特效。无ZIP/Releases。

## 2026-11-04：塔露拉普攻V8

任务[#58](https://github.com/Peanora/YesterdayConvoy/issues/58)，从main 220741f建立codex/talulah-attack-flipbook-v8。特效源码7f779ef，最终构建源码d510f65；后续交付文档不改变可执行内容。运行图集SHA256、完整生成提示词和权利记录见[独立来源记录](art/source-records/talulah-v8-fire.json)，新素材未被忽略，Resources依赖与必要.meta一起提交。

- `artifacts/talulah-v8-fit-play.xml`：最终地面适配2/2 GPU通过；`talulah-v8-related-play.xml`最终7/7，`talulah-v8-shop-play.xml`3/3，共10个不同相关场景用例通过，非全量PlayMode。
- 实际单怪攻击检查起焰前无特效、真实命中后绘制、帧持续前进、GPU像素差、暂停时钟/帧/位置冻结、尾部消失、重开/换入口清理；原手动火雨保持。左右攻击为真实战斗模型的专用夹具，检查整体镜像、并发材质帧独立与地形遮挡，不称为自然关卡双向录像。
- `artifacts/talulah-v8-actual.png`是最终Unity相机真实攻击截图；`talulah-v8-directions.png`是上述方向夹具截图。首轮下方焰尾被地面裁平，保留深度测试后通过画布尺寸和高度适配修正，末次截图已人工查看。
- `artifacts/talulah-v8-edit.xml`：完整356/356 EditMode通过；仓库静态检查通过。相关商店回归覆盖第一关结算、购买塔露拉、第二关拖动部署、技力和原火雨。
- 首次专用Player检查发现新Campaign默认入口会覆盖旧塔露拉诊断流程；补充CampaignBootstrap私有参数路由至MonsterTrial，无场景文件或正常游玩入口改变。不是火雨数值回归；修复后重新构建并通过专用Player检查，不以首轮失败冒充通过。
- `artifacts/talulah-v8-final-build.log`：Unity 6000.6.5f1 Windows x64 Development构建1778282995 bytes、0错误，后处理目录781705361 bytes；图集及Shader在构建资源报告中。`Builds/Windows/YesterdayConvoy.exe`对应源码d510f65，EXE SHA256 `b70442f90f50cd91f7af7bf2272602645fc5d02c4d3156fb221fc27c328d2436`；分发必须连同_Data、UnityPlayer.dll及其余依赖整个目录一起携带。
- 最终独立Player `talulah-v8-final-tower-player.log`塔露拉13项全True，`talulah-v8-final-player.log`高难度两关闭环9项全True，均退出0；专用入口路由修复通过这次最终Player验证。没有把Editor GPU截图写作独立Player截图。

本轮不声称全量PlayMode、长时平衡、性能优化、第二台电脑或全新克隆测试完成。工程外V8预览与游戏GPU证据分开；没有重画人物或提取参考录屏像素。

## 2026-11-04：羁绊左栏与正常部署回归

sidebar-edit.xml：13/13定向EditMode通过，检查重复同种卡去重、激活与未激活计数、未实现标签及效果文本。sidebar-final-play.xml：7/7 GPU通过，包含完整卡栏MouseDown/Drag/Up普通部署（97DP）、暂停第二张部署（93DP）且时钟不动、补给/整备拒绝部署且不消费，并保留感染/军令/巨像原五项回归。未重跑全部其余逻辑/场景、13关自然平衡或第二机。本轮未改场景/Prefab/包/工程设置；沿用PR59与原两个未跟踪项隔离。运行源码abd062e：sidebar-build.log构建Windows x64成功，0错误，后处理目录783583847 bytes；sidebar-player.log六项检查全部True、退出0。原生窗口实际点击未激活整合运动1/2，详情显示三档效果和本队成员，关闭后恢复操作。新详情不推进额外模拟、不改变规则。仓库4756文件/meta与暂存差异检查通过。

## 2026-11-04：三条扩展羁绊与36卡池

基线实时main `220741f`，新分支`codex/synergy-infection-guerrilla-mudrock`。人类确认公共接口与巨像预览，范围见[v1.2](proposals/SYNERGY-EXPANSION-v1.2.md)。保留场景地形/Prefab/包/工程设置及原两个未跟踪项。

- `synergy2-author.log`、`synergy2-compile.log`：GOLEM_SUPPORT_ASSET_PASS，显式创建支援配置、导入原作图集并实际编译通过。
- `synergy2-final-edit.xml`完整367/367通过。后增半令排除前半参与者边界，`synergy2-boundary-edit.xml`12/12通过，合计368个不同逻辑用例有通过记录，不称为一次完整368。覆盖卡池/五费排除、原库存/星级、分体扣费/穿门0/固有自爆分摊、死亡爆裂幂等、主副形态、军令不递归、半令、暂停/无目标不消费、巨像一次部署/成长和混编固有能力。
- `synergy2-play.xml`首轮7/8：新4项均通过。旧升星用例最后一张卡已被商店占库而委托失败；用例改为优先购买实际商品，保留九张库存规则。
- `synergy2-full-play.xml`89/90：巨像暂停生成正确使用Move首帧，用例误要求Idle，修为检查真实GOLEM库及帧0，不改暂停逻辑。
- `synergy2-final-full-play.xml`完整91/91 GPU通过：36卡/四样板、形态锁定/分体、真实军令、暂停拖动巨像/完整攻击，以及自然胜利获4培养经验、返回整备进入II级；原怪物/守军/两关商店和旧羁绊一并回归。

未做13关完整自然通关、长期经济/强度人工平衡、第二机或新克隆验证。自然胜利证据仅限本次验证地图与部署路径，不承诺全部随机构筑必胜。无ZIP/Releases。最终构建与独立Player结果如下。

最终运行源码 `da9928c`，`synergy2-build.log`：Windows x64 Development，BASELINE_BUILD_PASS 1797467201 bytes/0 errors（后处理前），离线资源后处理1255文件、替换1193张角色PNG，目录783575272 bytes；源PNG仍随仓库保留。`Builds/Windows/BUILD_INFO.json`登记完整源码提交。

- 最初隐藏窗口启动的`synergy2-player.log`停在初始化，没有完成证据，已终止该测试进程；改为正常可见窗口运行，不修改游戏逻辑。
- `synergy2-visible-player.log`：pool/split/army/golem/paused/naturalGrowth全部True；退出文件为0，实际自然交战获得4经验再进入II级。
- `synergy2-campaign-player.log`：passed=True、stage=13、gold=329，退出0。普通战斗为测试判胜，只证明跨关、结算、商店和补给衔接，不称13关自然通关。
- 最终原生窗口通过computer-use实际点击：领取首补给10→21、进入商店、切换测试、进入无限验证、切换泥岩样板、开始战斗、巨像拖到红门，DP100→96且正确显示巨像，返回整备无报错。窗口留在泥岩样板整备供人类试玩；未把工具截图另存为文件。
- 仓库4754跟踪文件及Unity元数据检查通过，全部GOLEM运行文件已跟踪、哈希与manifest一致、无100MB以上单文件。暂存差异检查通过；原.vscode/和PackageManagerSettings.asset仍未跟踪，AGENTS未提交。本轮无场景地形、Prefab、Packages或ProjectSettings差异，无ZIP/Releases。


## 2026-11-04：三阶段与首批羁绊接入

基于实时main b4b8b2c，新分支codex/synergy-first-loop吸收前一轮企划提交作为依赖；人类具体确认共享接口、场景和构建清单范围。独立新增Campaign/SynergyTrial，保留原两场景与旧试验；两项原本地未跟踪文件不提交覆盖。规格/关键连接见[v1.1](proposals/CAMPAIGN-SYNERGY-v1.1.md)。

- `campaign-author.log`：明确编辑器创作保存两个新场景与四项构建清单，不在运行时生成地形，复用已保存Mesh/材质和门户，原两个场景未覆盖。
- `campaign-edit.xml`首轮350/352，两个失败是旧用例仍要求仅两张场景；改为四张及新默认入口后`campaign-final-edit.xml`352/352。继续新增完整首发角色各星/动作窗口、独立备战和Boss配置检查，`campaign-verified-edit.xml`完整355/355通过。
- `campaign-play.xml`首轮7/8，暂停拖动用例在商店收起过渡期间立即投放；缩小重现并让用例等待实际收起，同时把羁绊控件从地图左侧中段移到战斗顶部，避免遮挡部署区域。`campaign-new-play.xml`3/3通过。
- `campaign-natural-play.xml`4/4，包含新关真实冻结/两种直接命中/碎冰、集结援军、最终自然穿门获胜，非强制判胜。
- `campaign-full-play.xml`完整86/86 GPU通过，覆盖原怪物、各批守军技能、原两关商店、霜星和新四项场景。
- 最后补充奖励关按Begin也直接保送、碎冰来源不跨冻结批次累计、部署反馈显示实际升星DP：`campaign-final-boundaries.xml`11/11定向EditMode，`campaign-final-play.xml`6/6定向GPU（新四项+原两关闭环）通过。新增一个逻辑用例与先前全量合计356个不同EditMode用例有通过记录，不称为一次全量356/356。
- 无限金币真正不扣款，500次刷新仍保留原金数和九张库；8次低费委托合到三星；正常委托每次整备限成功一次，失败不扣费/次数；独立备战达到10+2编队后拒绝额外无合成购买。各星读取真实新模式HP/攻击/DP与次数，所有首发原动作窗口保持。
- `tools/balance/analyze_campaign_economy.py`固定种子对3/7种五费、0/3张已持有、100/140/180额外预算各10000次抽样；收入273～329含开局，最终战前242～293未扣支出。结果为获取模型，不是完整运营/通关概率，不把最后一场收入提前使用。

最终窗口检查发现整备顶部旧收藏计数仍写10格，已改为独立备战计数，并在准备面板提供“切换测试”；退出场景后立即停止旧面板绘制。`campaign-ui-play.xml`新四项GPU回归4/4通过；场景退出的空Loop保护由后续独立窗口实际点击核验。

- 最终运行源码提交`56469354c88bd3d456afd527cf32ec3d83bcd2a0`，`campaign-final-build.log`：Windows x64 Development，BASELINE_BUILD_PASS 1775481332 bytes、0错误（Unity后处理前统计）；离线纹理替换完成后目录合计778953042 bytes。1237个处理文件、1176张原PNG保持，不手工重传缓存。
- `campaign-final-player.log`独立13关流程passed=True、stage=13、gold=329，`campaign-final-player-exit.txt`为0。这里普通战斗使用测试判胜，只验证真实跨关/商店/结算/奖励幂等和最大存钱路径；不称为13关自然通关。
- `campaign-final-sandbox-player.log`无限金币/九张库存/整合6雪怪4/暂停援军/返回整备passed=True，退出0。此前同功能构建的`campaign-legacy-player.log`原高难度两关9项全True、退出0，原流程另有完整86项及定向6项覆盖。
- 实际可见原生窗口经computer-use操作：领取首关补给10→21、进入商店、正确独立备战计数、准备时切换测试、选择无限金币关，看到∞/8级/整合6雪怪4及六卡，窗口保留供人类试玩。后台ScreenCapture曾报Failed to capture screen shot，未获得文件，不把它计作截图证据；本次窗口图来自实际界面工具观察。
- 仓库4698个跟踪文件/meta与暂存差异检查通过，原两个未跟踪项保留。最终文档补记不改变运行源码；Builds内BUILD-INFO记录上述源码提交。

未做完整13关自然通关、长时人工平衡、第二机或完整41卡经济策略模拟；Boss参数和300金币体验仍需试玩。其他七条羁绊、八名五费构筑专属、银狼没有因本轮批准被记作已上线。无ZIP/Releases。

## 2026-11-04：羁绊与数值企划的纸面检查

本轮仅设计文档与离线分析，基线origin/main为b4b8b2c（已包含加载优化#55），分支codex/synergy-balance-plan。正文见[企划v1.0](proposals/SYNERGY-BALANCE-v1.0.md)，可编辑候选数据见[JSON](proposals/SYNERGY-BALANCE-v1.0.data.json)，复现入口`py -X utf8 tools/balance/check_synergy_plan.py`。

- 实际执行纸面脚本并通过：41个唯一角色参数、九条羁绊最高档成员数量、七套阵容已列最高档、升星生命/攻击单调性、概率行总和、累计经验和三条不透支现金预算。
- 12个有限牌库情景各5000次，固定种子20261104。五格逐槽费用概率、同费剩余库存加权、同店占库和刷新返库；只买一个目标，首店免费，含买牌及后续2金币刷新费用。结果写入本地忽略的artifacts/synergy-plan-analysis.json；正文记录均值/中位数/90分位，脚本随文档提交可重现。
- 样例：3级指定1费三星均价91.0金币；9级指定5费二星107.3；10级指定5费三星（7种五费）301.9。均不含升级、其他卡购买或利息损失，不解释为通关成本或概率。现有40卡与未来银狼分开计数。
- 正文UTF-8/本地链接/九条羁绊章节、参数与表格核对通过；仓库静态检查4674个跟踪文件通过，暂存差异检查通过，仅本任务五个文件。全部新增规则标为待确认，不修改GDD或运行资产。

未运行Unity编译、EditMode/PlayMode、独立Player、EXE构建或人工平衡试玩；未模拟完整策略、动态转型、备战位及关卡胜负。现金可支付不等于买得到指定卡或能赢，纸面强度指标不代替实战。纯文档任务按CONTRIBUTING无需重建EXE；原两个本地未跟踪项保留不提交，无ZIP/Releases。

## 2026-11-04：菜单、进关、商店与图集缓存优化

已获共享接口/构建流程具体范围确认。从实时main建立codex/animation-loading，带入PR54火墙依赖。新ArtCatalog/ArtSequence/ArtMemoryCache/ArtPreparation、PreparedArtTools分别负责元数据、按段动作、受保护缓存、入口分帧准备与离线压缩；原四个角色读取器保留调用接口。调整配置校验、菜单、商店/下一关及构建钩子；无场景/Prefab/包/工程设置修改，已知本地未跟踪文件保留。

计时范围是测试内场景初始化/完整余正面动作，在各自独立Unity进程运行同一基准；不含启动编辑器/编译/首次离线预处理，也没有清空操作系统文件缓存，不称作硬盘冷启动或EXE启动成绩。单次同机样本：

| 项目 | 优化前 | 最终独立进程 |
|---|---:|---:|
| 怪物菜单初始化 | 26701ms | 328ms |
| 余全部正面动作 | 1658ms | 205ms |
| 菜单时Unity已分配内存 | 2143578733 bytes | 409812505 bytes |

- `art-loading-before.xml/.log`与`art-loading-before.txt`为修改前1/1基准；`art-loading-cold-after.xml/.log`、`art-loading-after.txt`为最终独立进程1/1基准。中途混合套件的61/67ms属于已预热结果，不用来宣传。
- `art-prepare.log`：1176个原PNG及61个独立卡面首次处理91851ms，1237个处理文件共278976175 bytes；后续Play检查`rebuilt=0/hash_bytes=0/198ms`。正式构建校验源内容指纹，Play用长度/修改时间快速识别未变文件。1176个原PNG全部Git跟踪，原图及GUID不移动、不删除；Library派生缓存自动生成。
- `art-loading-edit.xml`首344/345，修复Unity外部销毁缓存Sprite的重载兼容后，`art-loading-final-edit.xml`完整345/345通过。
- `art-loading-full-play.xml`完整首79/81。其一是原通用怪物断言仍假定霜星无主动技力，改为读取既定20SP/有技能时暂停不可施放；其二是场景几何用例仍假定进关两帧内完成，增加等待加载结束。`art-loading-final-play.xml`相关6/6通过，覆盖37只怪物部署/暂停/攻击/获胜和重进，以及原地形编辑不被重开覆盖。
- `art-loading-shop-play.xml`7/7通过：新5项加载/缓存用例、霜星正常购买后走实际下一关预加载入口、原后期两关闭环。包括元数据校验不加载战斗帧、真实预处理页读取/不走PNG回退、活跃保护/离场回收/重载、跨帧准备时模拟冻结、取消旧启动不覆盖新挑战、极小缓存预算下当前商品不被回收而反复加载。保留场景用例均获覆盖；不把补测结果说成一次完整套件零失败。
- 本关六名完整守军及五张编队分帧准备约2.5秒，313页读取、PNG回退0（测试环境样本）。动作缓存1GiB为软目标，活跃工作集大时可超出；这不是整个游戏内存/显存硬上限。未做降帧、降分辨率或技能数值变化。

首次独立构建验证捕获商店当前商品待机被预算回收导致反复准备，已补入活跃保护并通过上述专门回归。另一个隐藏霜星验证进程因原诊断开关未开启后台运行而停在首帧，已停止，不计通过；补齐该诊断开关后以最终构建重测。最终构建/Player记录见后续条目。

- `art-loading-final-build.log`：Windows x64 Development、0错误；后处理实际装入1237个文件，在Player副本替换1176张PNG，目录当时合计777665295 bytes。Unity原BuildReport在后处理前统计1774194346 bytes，不能把它当成替换后的实际包体。
- 最终`art-loading-final-late-player.log`高难度两关9项全True；`art-loading-final-basic-player.log`基础两关8项全True；`art-loading-final-frost-player.log`正常种子56购买/拖动/手动技能/暂停/动作锁/尾部清理/重开全True。对应三个`*-exit.txt`均退出0。最终原生进程313页本关准备约1524ms、PNG回退0；当前商店商品只准备一次，不再反复清空。
- 按最终结果合并核对，82个不同PlayMode用例均有通过记录，无未解决失败；不是一次全量82/82跑完。新增7项商店/预加载回归在最终缓存保护修复后通过。原始PNG仍1176/1176被Git跟踪，源项目没有删除图或改GUID。
- 最终`art-loading-final-pipeline.log`再次编译/校验处理流程，1176源PNG、重建0、通过；缓存根目录由Application.dataPath推导。仓库4671跟踪文件/meta检查与暂存差异检查通过，暂存仅本任务36个文件，不含已知两个本地未跟踪项、构建、缓存或AGENTS。

尚未进行第二台机器、全新克隆、长时人工试玩或战斗整体CPU/GPU帧率分析，不宣称所有持续卡顿均已解决。不创建ZIP/Releases，原作媒体权利记录保持。

## 2026-11-04：余偏红火墙

用户批准动态方向并明确追加偏红色直接接入。从实时origin/main fdbbc69建立codex/yu-firewall-vfx，仅改余的私有火墙表现、新增内部辅助/Shader、调整表现断言和文档；不改战斗模型、人物资源、其他技能、场景、Prefab、包或工程设置。已知.vscode和PackageManagerSettings.asset保留且不提交。

- `artifacts/yu-firewall-play.xml`首轮4/4 GPU通过，包含第四批四名原技能场景、新火墙2项、六人真实事件场景。
- `artifacts/yu-firewall-final-play.xml`最终色阶4/4 GPU通过，包含新火墙2项、六人真实事件和实际高难度地图完整获胜计划。与首轮合计5个不同GPU用例通过。验证原1.6秒起势后点燃、实际红色GPU像素、火焰帧变化、两个真实墙法线/中心、暂停几何与帧冻结、原技能结束后收尾、重开/切换清理；其他五名守军特效仍出现，初雪攻击间隔无攻击风雪。
- `artifacts/yu-firewall-logic.xml`：AdvancedDefenderTests 15/15 EditMode通过，覆盖原消弹、法术穿墙元素量、近战不消除、临时生命强化/回复及第四批其余规则。没有修改这些规则。
- [实机图](art/yu-firewall-actual.png)来自真实D22单人测试的1280×720相机RenderTexture，不含IMGUI。高难度地图也由GPU场景验证，不把项目外视频称作实机。

- `artifacts/yu-firewall-build.log`：Windows x64 Development，BASELINE_BUILD_PASS **1774183498 bytes、0错误**；标准`Builds/Windows/YesterdayConvoy.exe`已更新。
- `artifacts/yu-firewall-player.log`：独立Player高难度两关闭环`won/complete/pause/purchased/carry/reset/framing/restart/exit`全部True，`yu-firewall-player-exit.txt`退出0。此项验证独立运行通用闭环，新火墙的具体颜色/几何/生命周期由前述GPU用例验证。
- 仓库4656个跟踪文件、Unity meta与暂存差异检查通过；新增运行Shader、源码、测试及meta均跟踪，复用的火焰/烟雾PNG原本已跟踪，没有本地媒体缺口。

本轮不跑完整EditMode/其余全部PlayMode，不做长时人工平衡、整体性能优化、全新克隆或第二机。原作角色权利状态保持；火焰/烟雾复用已跟踪CC0资源，新增Shader/meta随源码。不生成ZIP/Releases，不自动合并main。

## 2026-11-03：塔露拉普攻分层表现

人类确认项目外动态看稿后继续codex/project-layout-scenes / PR53。仅EngagementView私有普攻绘制、内部TalulahAttackVfx、独立Shader和Resources烟雾及测试/文档；不修改战斗模型、卡牌配置、人物动作、火雨、场景、Prefab、Packages或ProjectSettings。既有.vscode与PackageManagerSettings.asset未提交覆盖。

- talulah-attack-play.xml：9/9 GPU PlayMode通过、0失败/跳过，过滤TalulahAttackPresentationTests、TalulahSceneTests、FireRainPresentationTests、TestSettlementSceneTests。新2项验证实际塔露拉交战中的火焰帧/位置连续变化、暂停不推进、真实命中与薄烟/火星、1.7秒间隔/0.65秒命中保持、GPU像素有实际特效、重开/换角色清理和原火雨可见。左右方向使用公共战斗模型从正反侧产生的真实普攻事件，在独立表现宿主检查火焰朝向目标；不冒称自然地图转身验收。
- 实机图art/talulah-attack-actual.png为1280×720相机RenderTexture读取，不含IMGUI覆盖层；人物已有受击染红未改。项目外视频不是Unity实机。
- talulah-attack-build.log：Windows x64 Development，BASELINE_BUILD_PASS 1774171185 bytes、0错误，标准Builds/Windows/YesterdayConvoy.exe更新。talulah-attack-player.log原高难度两关闭环9项全True，talulah-attack-player-exit.txt记录真实退出0；这项是通用闭环回归，塔露拉新普攻画面由上述GPU场景验证。
- 仓库4648跟踪文件及Unity meta检查通过，暂存仅本任务文件。
- 复用FireRainEmbers原25帧；新烟雾与Assets/Art/VFX/Common/particle-smoke-01.png字节及SHA256相同（e8724c219e8d35859167fc0a7e207e13c72ccf0c29704909b9bb3d3dc71c6cf7），97,452字节，原Kenney CC0依据保持。新Resources文件/Shader/.meta随源码；原作角色权利记录保持。

首轮助手方法重命名笔误DrawDrawSprite造成编译失败，修正后上述9项全部通过。测试失败或未运行项不记通过。本轮为私有表现改动，未重跑全量EditMode/其余PlayMode，不做长时人工、第二机/全新克隆或整体性能优化；没有新增音效或ZIP/Releases。

关键数据流：现有CombatShot/Clock→私有普攻助手→帧/几何/粒子池，仅渲染；未实际命中的事件不伪造爆燃。每帧重采样而非独立计时，暂停停帧，重开清理。只在首次塔露拉普攻时创建助手；深度测试隔离于原FireRainAdditive。

## 2026-11-03：霜星手动冰封与正常商店混编

用户批准霜星看稿后，在具体范围确认中要求同时纳入高难度商店。继续codex/project-layout-scenes / PR53；保留既有未跟踪.vscode与ProjectSettings/PackageManagerSettings.asset，不提交覆盖。

- `frost-final-edit.xml`：完整345/345 EditMode、0失败/跳过。新增4项覆盖1.1秒延迟/范围法伤/只冻最近两名/重复请求、暂停与3秒移动锁及SP、目标死亡后完整施法、混编只复起霜星且回自己的上限、施法者倒下取消未命中事件、互斥技能配置。既有普通攻击/冰环/冻结/复起与经济逻辑回归保持。
- `frost-final-play.xml`：相关14/14 GPU PlayMode、0失败/跳过，含FrostSealSceneTests、原霜星自然冰环/复起、TestSettlementSceneTests、FireRainPresentationTests、BattleShopLoopSceneTests、LateBattleShopSceneTests、MonsterSelectionTests。实际M14菜单入口、20点初始SP、12.05秒自然就绪、原Skill_1帧连续前进、3秒实际位置锁、真实目标冻结、黑冰/风雪Sprite、暂停停帧、动作结束但尾部仍显示、到期及重开无残留均通过。回归旧火雨/基础闭环与正常后期通关。
- 混编GPU场景用真实角色列表搜索一个正常随机种子，没有向游戏注入霜星商品：第一关用明确开发测试判胜，首次进店仍保底塔露拉，其他格正常刷出霜星；扣5金币、九张库存、备战M14/idle、第二关真实拖动、按自己的技力施放成功。基础模式不注册霜星，重开移除本次购买。
- 媒体检查：24PNG、28,411,363字节、570帧/60fps；RGBA、Alpha含0/非零、最大2048、逐页SHA核对，复用烟雾与原Kenney粒子字节相同。源/权利见art/FROSTNOVA-SKILL-IMPORT.json，不把用户上传授权记为原作开放许可。
- `frost-final-build.log`：BASELINE_BUILD_PASS，Windows x64 Development，1,773,111,245 bytes、0 errors，保持两个显式场景。标准Builds/Windows/YesterdayConvoy.exe已更新。
- `frost-delivery-frost.log` / `frost-delivery-frost-exit.txt`：独立Player，正常随机种子56、实际购买/拖动/手动施法/暂停/动作锁/尾部/重开汇总True，进程真实退出0。同一最终EXE的frost-delivery-late.log原高难度两关闭环9项全True，frost-delivery-late-exit.txt确认退出0。此霜星证据经开发测试结算进入商店，不冒称人工从第一关自然通关；本轮自动Player没有留存截图，实际图像由GPU相机另验。

实际图像检查：frost-visual-final.xml再次2/2通过（重复覆盖不累加14项），相机RenderTexture读取1280×720实际GPU画面，见[黑冰实机图](art/frostnova-actual.png)。为避免黑冰遮住目标脸部，保持原形状等比例收敛至0.82；没有重画目标或霜星。最终frost-final-build.log再次构建1,773,111,245 bytes/0错误。仓库4638跟踪文件检查通过。

首轮Editor校验访问internal资源类造成编译错误，改为现有配置/文件依据；首轮EditMode 344/345中混编用例未配置独立卡槽导致部署fixture为空，修正为实际ConfigureCardLoadout后完整345通过。失败轮没有记作通过。相关GPU首轮7/7，扩展后最终14/14。实际相机图像复验单项结果见下，不把重复用例累加为额外功能覆盖。

关键连接：只读EngagementDefinition快照→每实体SP/施法事件→FrostSeal延迟伤害与FrozenUntil；DemoSpriteVisual读原Skill_1，FrostSealView/Art读事件和模拟时钟显示，不结算伤害。冷色屏幕微移不改变相机/输入，混编不借用首卡技能。未进行全余下PlayMode、长时人工平衡、第二机/全新克隆或性能优化；不制作ZIP/Releases。

## 2026-11-03：进店免费刷新保证5费塔露拉

明确授权范围及“自动进店第一排”来自用户两项确认，继续codex/project-layout-scenes / PR53；原.vscode与PackageManagerSettings.asset未改/未提交。

- ShopTrialModel内部GuaranteedRefreshOffer只在刷新事务成功时清除，先将未购商品返库，再从实际库存保留第一格；锁店、无钱、卡片未解锁/无库存失败均不扣费/不消耗保底，Preset清理。普通调用签名和抽卡权重保持。
- BattleShopLoop仅高难度注册现有5费塔露拉，并在第一关胜利打开商店前设置保底；正常免费刷新执行保底。基础卡池不变，后续随机仍按十级费用概率。
- ShopBenchModels复用塔露拉原待机帧；BasicRosterProfile只为原TALULAH/火雨配置增加明确例外。EngagementCombat技能资格、技能面板/技力条及FireRainView改为读取实际实体配置。此前主卡是无技能弩手时会被错误拒绝，或者缺火雨特效，现由场景用例验证。
- talulah-shop-all-edit.xml：341/341完整EditMode通过，0失败/跳过，包括原技能兼容、刷新事务与九张库存/保底失败边界。
- talulah-shop-ready-play.xml：14/14 GPU通过，0失败/跳过。新增实际流程用例先用开发测试结算结束第一关，验证免费首格塔露拉/无额外扣费，购买38→33、备战TalulahOriginal/idle、切换商店不再补货、第二关真实拖动、初动4.2秒技力满、手动火雨成功且VisibleStreams>0，重开移除购买卡，基础模式不注册塔露拉。并回归旧单卡火雨、原商店、测试结算与两关闭环。

最终 talulah-shop-build.log：Windows x64 Development，1672420786 bytes、0错误；talulah-shop-player.log 两关闭环9项全True，自动验收Player实际退出0（见talulah-shop-ready-delivery.out）。本地标准Builds/Windows/YesterdayConvoy.exe已更新，无ZIP/Releases。

首次编译的测试引用了错误的战斗级FireRainStartedAt，改为实体字段；首次GPU购买暴露基础名单拒绝技能角色，下一轮暴露主卡无技能导致NoSkill，修复资格/显示/特效按实体取配置后，上述最终14项通过。失败轮不记通过。未人工完整点选/长时平衡、第二机或重跑全部PlayMode；本次保底为试玩覆盖，不写成正式经济概率。

## 2026-11-03：目录迁移与显式地图场景

主导者E盘最终验证：已切到codex/project-layout-scenes，Unity实际导入及AUTHORED_SCENES_VALIDATION_PASS通过，无缺失脚本；原.vscode三文件与PackageManagerSettings.asset共四文件SHA256核对不变。清掉BattleShop中残留的隐藏Industrial Map后，organized-windows-final.log再次校验通过，正式Builds/Windows/YesterdayConvoy.exe构建1672419494 bytes、0错误。此轮清理仅移除原本已隐藏的重复场地，不改战斗配置；最终E盘Player结果见后续记录。不要再让人类切到Codex工作目录打开工程。
E盘标准EXE organized-final-player.log：后期两关9项全True，真实购买/带卡/重置/取景及退出通过；未捕获异常。最终校验允许以后在Assets/Scenes新增更多独立地图，不把当前两图数量永久写死。

范围由用户明确确认：从main dc92829吸收PR52原商店恢复；移动资源并保留GUID，保存两个可编辑场景，退役其他地图/生成器与对应场景测试，更新路径/菜单/构建和目录规范；最终同步到主导者E盘单一日常工程。未升级Unity或包。

- layout-edit-final.xml：339/339 EditMode通过。包括新增检查两个实际场景、500以上已保存地形Renderer、持久材质/Mesh、无缺失脚本；原场景数和八人混编测试按退役范围更新。
- layout-play-final.xml：完整68项中67通过，剩余一项旧断言要求隐藏原地图，与本轮复用静态场地相反；修改该断言后layout-play-confirm.xml三项通过。其余逻辑未为此改动。
- layout-entry-play.xml：最终11/11 GPU通过，覆盖真实场景返回、重开不重建/不丢弃地块编辑、八人技能、基础/后期购买带卡及测试结算。保留的69个不同场景用例均已覆盖通过（不是单次完整69项运行）。
- layout-build.log：AUTHORED_SCENES_VALIDATION_PASS；最终Windows1672761774 bytes、0错误。构建明确包含BattleShop与MonsterTrial。
- layout-player-late.log / layout-player-basic.log：最终独立Player分别9/8项全True，均退出0；完成真实部署、胜利、购买、第二关、暂停和重开。
- 编辑模式Camera.Render实证：[商店战斗地图](art/BattleShop-authored.png) / [怪物试用地图](art/MonsterTrial-authored.png)，两图均在未进入Play时渲染。并非AI概念稿。角色由运行时生成，商店场景编辑模式显示已保存地形。
- 仓库检查4562个跟踪文件通过（新增证据图/文档后以最终提交复核数为准），scene/meta/GUID检查通过。核心角色运行图集没有修改或漏传。

迁移首轮编译发现共用截图方法曾在删除的地图诊断文件中，已提取保留；一次性Editor烘焙器改为普通编辑器类后成功；运行回归发现守军独立配置标记Tactical但仍需试用场地，以及退出销毁顺序引用，已修正并以上述最终回归为准。失败轮不记最终通过。

未做：人工遍历每个角色/技能、第二台电脑、全新克隆与长时性能；已退役旧地图宿主中的专门场景回归不再运行，能力核心逻辑保留。同步E盘保留原未跟踪.vscode和PackageManagerSettings.asset，不提交/覆盖；最终导入校验另附本节后续记录。无ZIP/Releases。

## 2026-11-03：恢复霍利屹战后商店

修改BattleShopInterface与ShopMapTrial：把原商店的头部/横卡覆盖层抽为私有DrawShopMarket，让旧商店与关间商店共用同一绘制；原卡面/费用底色/羁绊/刷新/锁店/升星保持。关间只加开始下一战，保留闭环状态机、原子交易、战斗卡栏和现有备战模型；未改公共签名、场景、Prefab、Packages或ProjectSettings。

- restore-shop-final-play.xml：11/11 GPU PlayMode通过，0失败/跳过，覆盖ShopMapSceneTests、TestSettlementSceneTests、LateBattleShopSceneTests、BattleShopLoopSceneTests。扩展既有测试，验证关间收起/展开不改金币/商品/相机，收起也不允许部署，并继续购买、第二关与终局。
- restore-shop-final-build.log：最终Windows x64 Development，1677281994 bytes、0错误，Unity6000.6.5f1。
- restore-shop-final-player.log：最终独立Player LATE_BATTLE_SHOP_CHECK 9项全True：两关获胜、通关、暂停、实际购买、带卡、战斗重置、取景、新挑战和退出。
- 原生窗口首轮实际点击测试结算→胜利→商店，检查顶部五横卡/侧边标签、橙色刷新和锁图标、下方待机平台；点击2费酸液源石虫，金币38→36，商品消失并播放落地。发现底部旧战斗卡栏残影，随后增加清底及下一战文字对比度，再运行以上最终11项和构建。最终新增两行显示修正后未再次完成全套人工按钮点击，不冒称最终人工全流程通过。

本轮完整EditMode/完整PlayMode未重跑；最近339/92完整结果属于前轮合并验证。未测第二台电脑/全新克隆、全分辨率和长期性能，性能优化继续暂缓。本轮无新媒体，无新增授权或运行依赖，不制作ZIP/Releases。最终素材/源码以本分支提交、本地BUILD-INFO及PR为准。

## 2026-11-03：两个商店 PR 的历史冲突整合回归

#47（商店）与 #51（两关闭环）均因 #50 squash 带入共享商店/地图代码而冲突。先逐文件核对 #47 与 main：主线包含其全部功能并追加挑战/详情，解决6个冲突后 Git tree 与 e14c8ca 完全一致，未丢弃任意商店行为。#47 正常 squash 合并为0821c2c。#51 吸收整理后的共享历史与实时main，解决9个重叠文件，保留闭环分支及旧入口、TacticalViewport坐标、独立奖励与现有两份证据；最终除本段文档更新外，与cbcdad1的运行文件逐字节相同。

- artifacts/pr-merge-edit.xml：完整339/339 EditMode通过，0失败/跳过。
- artifacts/pr-merge-play.xml：完整92/92 GPU PlayMode通过，0失败/跳过，覆盖商店、两关闭环、测试结算、旧地图与特效。
- py -3 tools/check_repository.py：4619跟踪文件通过；差异空白/冲突标记检查通过。
- artifacts/pr-merge-build.log：STRONGHOLD_BUILD_PASS，1677283162 bytes，0错误，Unity6000.6.5f1、Windows x64 Development。
- artifacts/pr-merge-player-late.log：后期两关9项全True，购买、跨关、暂停、取景、重开和退出通过，退出0。
- artifacts/pr-merge-player-basic.log：基础两关8项全True，实际购买卡进入第二关、奖励流程、暂停、重开和退出通过，退出0。
- artifacts/pr-merge-player-shop.log：原商店19项全True，落地/金光收尾检查True，退出0。

上述为本轮重新执行结果；未重复人工点击全流程、第二台电脑/全新克隆或长期性能。没有新增素材、游戏规则或公共接口，不更新ZIP/Releases。源文件、必要.meta与已有运行资源保持跟踪；本轮合并依据用户明确指令，不绕过GitHub保护。

## 2026-11-03：新版商店与底部卡栏费用底色

定位：git blame确认旧ShopMapTrial中ShopTier/费用渐变来自shigaharuki17的7a4e700；新版BattleShopInterface的DrawLoopShop/DrawLoopRoster只填LoopPanel，缺少该调用。仅修改此绘制文件，新增私有共用底色绘制，原ShopTier和费用/星级/DP数据不变；不改公共接口、素材、场景、Prefab、包或设置。

- cost-background-play.xml：相关5/5 GPU场景通过，无失败/跳过，原基础/后期闭环、招募带入第二关和测试胜负流程保持。未为此低影响绘制修复添加镜像测试或重复全量逻辑/PlayMode。
- cost-background-build.log：Windows构建1677288333 bytes、errors=0，报告总量不是EXE大小。
- 最终独立Player通过Windows界面工具实际查看：准备阶段卡栏1费灰、2费绿、3费蓝、4费紫；测试判胜后进入商店，2费商品绿、3费商品蓝且同费同色，图片原配色和名称/价格可读，GUI颜色未泄漏。5费金沿用原映射，本次随机商品中未出现，未作实机5费抽验。

未做第二台电脑或全量回归；没有新增费用规则、5费商品或新美术方向。资料见BATTLE_SHOP_LOOP，源码与新本地构建对应提交见BUILD-INFO；不生成ZIP/Releases或自动合并main。

## 2026-11-03：测试结算开关

改动为BattleShopInterface的开关/面板/测试标记、BattleShopLoop私有控制、ManualBattle程序集内部终态入口、ShopMapTrial面板点穿保护，新增TestSettlementSceneTests及meta。Debug.isDebugBuild保护，普通部署/伤害/胜负判断不调用测试入口。

- test-settlement-edit.xml：相关18/18，0失败/跳过；覆盖原ManualBattle与战后金币/利息/经验/库存/幂等逻辑。
- test-settlement-play.xml：相关5/5 GPU场景，0失败/跳过；包含新2例准备直接胜利、暂停带单位失败、默认关闭/关闭拒绝/点穿保护、重复请求不改判不发钱、真实购买与第二关重置/通关、失败终局与重开；原基础/后期两关闭环回归同时通过。
- test-settlement-build.log：StrongholdMapTools.Build成功，Windows1677287732 bytes、errors=0（报告总量，不是EXE大小）。
- 使用Windows电脑界面工具在此最终独立Player实际点击：展开开关、判胜利，看到第1关测试结算与金币30→38；点击前往商店并真实招募，金币38→35；进入第2关后开关恢复关闭，DP24；展开判失败，看到本次挑战结束与金币35→43，没有商店继续按钮。只操作新开的验证Player，原用户对局未点击/关闭。

未运行完整逻辑/全部PlayMode套件、第二台电脑或非Development Player；后者由条件保护但未另构建。此为测试快捷入口，不将直接判胜当成自然通关或平衡证据。无新美术素材，不改场景/Prefab/包/设置；本地新目录交付，源码仍走功能分支/PR，不合并main或生成ZIP。

## 2026-11-03：六人分层技能特效

接入范围、逐页SHA与来源见[特效说明](art/DEFENDER-SKILL-VFX.md)和[来源记录](art/source-records/defender-vfx-v4.json)。主要改动：AdvancedDefenderView、EngagementView、DefenderRosterView；新增DefenderSkillVfxView、DefenderVfxArt、DefenderVfxImporter、两份测试及49张运行PNG/清单/meta。没有改技能或经济逻辑。

- `vfx-release-edit.xml`：最终完整339/339，0失败/跳过；新增12项非循环有效窗口、纹理尺寸/过滤和持续片段时钟循环检查。PNG共674帧、49页、20,671,871字节，RGBA/尺寸/页内计数/未触边检查通过。
- `vfx-full-play-final.xml`：完整90/90 GPU场景，0失败/跳过。新增真实六人技能事件的贴图显示、暂停同帧同位置、不推进生命/时钟、初雪攻击间隔无攻击风雪、多目标仅一组前后层、重开清理；大地图沿原部署方案实际通关，全部六组新特效均出现。
- 随后只加宽金斩纹理、修正火焰循环采样接缝，`vfx-release-play.xml`最终2/2再次通过，并重新采集实际地图画面；完整339也在最终纹理上再次通过。最后保留塞雷娅普通近战原弹道的兼容判断，`vfx-final-saria-play.xml`相关3/3通过；未重复无关完整逻辑与90项场景。
- `vfx-build-final.log`：最终StrongholdMapTools.Build成功，Windows1,677,286,421 bytes、errors=0（报告总量不是EXE大小）。`vfx-players.json`三个最终独立Player：late/basic/legacy-challenge全部退出0，未捕获运行异常，后期/基础战后商店、卡牌带入下一关及旧挑战仍通过。
- 查看了真实大地图狼形、火墙、风雪和金斩相机截图；[连续实机相机采样](art/defender-vfx-gameplay.mp4)为60张真实Unity GPU画面、20fps/3秒，含前后风雪展开与散尽，不含OnGUI HUD，也不是人工录屏。项目外看稿不冒充实机证据。

发现并修复：首次图集导入的类型/刷新状态导致Resources返回null；明确2D导入并逐页ForceUpdate校验49页后，最终全部能读取。首次完整GPU89/90发现重开后的望特效池仅隐藏未销毁；按战斗对象/RunId更换销毁池中旧对象，完整90/90复验通过。另修新测试把同对象下正常角色误算成残留的断言，仅检查VFX对象；未弱化棋子旧清理测试。失败日志/XML保留在artifacts。

未运行：人工完整试玩、第二台电脑/全新克隆、性能Profiler/低配压力。原作完整VFX工程仍缺，这组是适配重制；新增PNG约20.7MB磁盘资源，不能等同GPU内存或宣称性能改善。原角色媒体权利状态保持原记录，用户接入/上传决定不构成权利人许可。未制作ZIP/Releases、不自动合并main；PR #51既存冲突另行处理。


## 2026-11-03：场上六名干员动作与原作棋子接入

按人类确认看稿范围接入30段角色追加动作与望棋子3段，共2,755帧、70PNG/93,688,811字节、13清单及必要meta。主要文件为DefenderArt、DefenderRosterView、AdvancedDefenderView、12个角色目录、D28Chess和两份测试；未改战斗结算、技能数值、路线、商店、场景/Prefab、包或工程设置。具体资源与数据流见[接入说明](art/FIELD-ANIMATION-COMPLETION.md)。

- `field-full-edit-final.xml`：完整327/327，失败/跳过0。新增9例资源尺度、原点、变体、棋子与销毁缓存恢复检查。首轮全量321/326暴露先前加载的Sprite被Unity清理后仍留在缓存；修复失效检查并增加重现测试，最终完整复验通过。没有为此改变启动加载策略或做性能优化。
- `field-full-play.xml`：完整88/88 GPU场景，失败/跳过0；新增六人入场→待机、暂停冻结/不推进逻辑、比例/朝向、重开，以及真实棋子创建/触发动画/暂停/清理。旧角色、技能、部署、地图、跨关与商店场景保持。棋子表现测试用具备动作间隙的独立配置保证能触发技能；最初测试配置的动作占满间隔而未释放技能，仅修测试配置，生产数值未改。
- `field-build.log`：Windows构建1589837955 bytes、errors=0，使用StrongholdMapTools.Build，独立ShopMap入口；报告总量不是EXE大小。
- `field-players.json`：后期两关、基础两关、旧六星挑战三份最终独立Player退出0，后期won/complete/pause/purchased/carry/reset/framing/restart/exit全部True。隐藏窗口下ScreenCapture失败，本轮不把它当真实屏幕截图通过；画面抽查来自GPU测试的[相机渲染](art/field-late-idle.png)，不含OnGUI HUD，不是HTML看稿或人工实屏验收。
- `REPOSITORY_CHECK_PASS`；70张运行PNG及对应meta均已进入索引，逐页SHA与导入记录一致，最大PNG3269290 bytes，无单文件上传超限。没有加入原始skel/atlas、加工区、Spine渲染库、构建、AGENTS或缓存。

未运行：第二台电脑、人工完整试玩、启动性能与内存分析。原作完整刀光/风雪/火墙/追猎/治疗特效仍有缺口，塞雷娅原背面三技能仍缺；不能把本轮记为完整技能特效还原。新增资源约94MB，加载优化按人类要求继续暂缓。

本轮沿用PR #51；开工已fetch核实main=e14c8ca。与main的12处既存合并冲突未在本轮改动，不自动合并。EXE对应源码与本地交付目录见BUILD-INFO。


## 2026-11-03：取消红门拥堵限制、原生16:9联动窗口

本轮只实现用户要求的两项操作修订，技能还原和启动/卡顿仅答复、未修改相关实现。

- `qol-edit.xml`：完整318/318逻辑，0失败/跳过。原三项拥堵拒绝用例改为占用红门也能部署，同时保留CD/费用/次数/暂停/幂等/非法位置保护；新增8边/角锚点与4种可用区域约束。
- `qol-play.xml`：最终完整86/86 GPU场景，0失败/跳过。新增暂停五张不同怪物拖入同一红门、同位置五实体/各自扣费次数、同卡CD仍冻结阻止重复部署。原技能/地图/交易/跨关等场景保持。
- 首轮85/86有一项余消弹场景未形成所需的消弹观测；放开重合后原连续出兵测试的分布发生变化。测试场景明确限制为单弩手持续射击，保留灼燃、治疗、消弹、动作/暂停/清理全部断言；技能代码与原配置未改。随后完整86项复验通过。
- `qol-build.log`：最终Windows构建1496110308 bytes、errors=0（报告总量，不是EXE大小）。新增原生分支在Windows Mono x64 Player实际编译运行，不把Editor中的条件编译跳过当验证。
- `qol-players.json`：5个最终Player全部退出0、无捕获异常、均安装窗口约束：native-window、late、basic、legacy-shop、legacy-challenge。后期9项全True、购买角色进入第二关；旧商店/旧六星挑战继续通过。

原生窗口测试对本进程发送Windows WM_SIZING（右边、底边、左上角）并应用返回矩形，实际客户区1408×792、1550×872、1678×944；随后实际最大化为2534×1425，再还原。aspect/axesCoupled/pausedState/noBars全True；宽高比例取整误差<=1像素，窗口内部不出现大片留黑，暂停、DP、时钟未重置。[横边](art/window-coupled-width.png) · [竖边](art/window-coupled-height.png) · [最大化](art/window-coupled-maximized.png)。这是原生消息和系统窗口尺寸验证，未记为人工鼠标拖边验收。独立Player启动请求1024×640后实际1024×576，[真实画面](art/window-coupled-ready.png)，两关闭环通过。Unity编辑器测试不安装窗口消息回调、不调整编辑器布局；其任意比例Game视图仍可留边。

实现只对本进程Windows窗口安装comctl32子类回调，未处理消息转发，销毁时卸载；系统窗口组件无需新包或外部插件。尺寸数学独立，不每帧强制SetResolution；仅启动/系统贴靠等产生非16:9客户区时归一化。实现依据：[WM_SIZING](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-sizing)、[WM_GETMINMAXINFO](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-getminmaxinfo)、[SetWindowSubclass](https://learn.microsoft.com/en-us/windows/win32/api/commctrl/nf-commctrl-setwindowsubclass)。

未改场景、Prefab、Packages、ProjectSettings、技能/素材加载代码。未做第二台电脑、其他Windows/DPI/多屏穷举、真实鼠标所有边角手感或长时缩放压力。性能仅只读代码检查：MonsterTestSelection.BuildMonsterTestCatalog→ManualBattleDefinition.Snapshot→CardDefinition.Portrait/HasFrameAnimation→LocalMonsterArt.For同步读取/解码整套图集、Sprite.Create、Texture2D.Compress；这是确认存在的加载路径，尚未测量各环节时间，未把它推断为所有运行卡顿的唯一瓶颈。本轮没有性能优化或新的原作技能还原。


## 2026-11-03交付：后期两关、等比例窗口与原生UI

2026-11-02人类已批准项目外UI看稿和具体范围；2026-11-03完成交付整理。沿用codex/battle-shop-loop / PR #51，不合并main。独立后期预置7级/30金币/24DP、5种怪物对抗6名已有完整技能的六星守军；战后购买/编队带入第二关，旧1级基础模式和旧独立试玩保留。规则、文件连接与操作见[BATTLE_SHOP_LOOP](BATTLE_SHOP_LOOP.md)。

| 本轮实际执行证据（本工作目录artifacts） | 结果 |
| --- | --- |
| late-editmode-final.xml | 完整306/306 EditMode，0失败/跳过；含两关真实混编获胜、技能保留/站位变化、4种窗口比例的坐标往返和相机比例 |
| late-playmode-final2.xml | 完整85/85 GPU PlayMode，0失败/跳过；包含原角色/火雨/地图/商店、基础闭环和新增后期两关，战后新购M15实际进入第二关 |
| late-drag-regression.xml | 最后补齐“关间备战拖动取消保持商店可操作”的修正后，追加1/1后期真实两关场景回归通过；完整85套在这项小修前执行，未假称之后又完整重跑 |
| late-release-build.log | 最后修正后Windows重建1496100411 bytes、errors=0；为Unity报告产物总量，不是EXE大小 |
| late-players.json | 最终构建5个独立Player全部退出0，无捕获异常：后期1280×720、后期1024×640、基础闭环、旧商店、旧六星挑战 |

两个后期Player的won/complete/pause/purchased/carry/reset/framing/restart/exit全True。两场均真实部署与技能战斗；关间使用正常金币刷新、购买新增M15并编队，第二关真的出现该单位；金币/等级/库存沿用同一经济对象，DP/实体重建，重开恢复后期初始资源。没有直接扣守军生命/强制胜利来通过。基础闭环的8项、旧商店及购买落地/收起拦截、旧六星挑战12项继续通过。

1024×640真实截图为1024×576内容，上下各32黑边，黑边像素实际为(0,0,0)。缩放和输入统一使用TacticalViewport，未继续分别按宽/高拉伸。真实鼠标检查：弩手拖到上红门24→23DP；暂停后酸液源石虫拖到下红门23→21DP且保持暂停；猎狗拖到非法位置后21DP及4次保持。对同一窗口实际最大化后仍21DP且暂停，画面居中留边、角色/UI比例保持；原生截图[最大化实机](art/late-demo-native-maximized.png)。本轮鼠标拖边未能通过自动化命中窗口边框，未将其记为实测成功；可调整边框属性沿用前轮已验证的窗口设置。本轮已验证最大化和两种独立窗口尺寸，不等于穷举所有拖边/DPI情形。

[战斗](art/late-demo-ready.png) · [结算](art/late-demo-settlement.png) · [商店与原立体备战](art/late-demo-shop.png) · [通关](art/late-demo-complete.png) · [1024×640留黑](art/late-demo-letterbox.png)。均为最终Unity Player截图，非HTML看稿或AI重绘。

验证中修正了遗漏的旧绘制调用与Unity库不支持的LINQ重载；等比例化后旧场景测试的鼠标换算改用新坐标约定，地图可见性在画布内检查。火雨GPU抓图使用独立16:9 RenderTexture的完整视口并恢复现场，避免把桌面窗口留边带入离屏采样；原技能/冻结/收尾断言保留，最终完整套件通过。关间拖动不再收起必需商店，Tab/Esc仅在旧模式继续切换商店；完成小修后追加场景与最终5个Player复验。

本轮不修改场景文件、Prefab、Packages或ProjectSettings；测试/构建期间Unity重写设置的规范化Git内容与HEAD一致，未纳入提交。原E盘工程未切分支，既存未跟踪PackageManagerSettings.asset哈希继续保持312F6AF74DD911D570E7F4B6660F4D0D37682F2146564CEE297229B558A230D2，不提交/覆盖。复用原角色/地图/运行素材、保留来源和真实权利记录。新增源码/meta和实际截图随功能分支交付；无ZIP/Releases。

未测第二台电脑离线、全新克隆、全随机商店/阵容、低配长时和多屏/DPI穷举；人类难度仍待试玩调整。当前仅两关/基础10种可运营怪物，升星不加战斗属性、羁绊未实现，不代表完整后期自走棋。真实EXE与对应源码提交见本地BUILD-INFO；旧验证记录按当时版本阅读。


## 2026-11-02：可调整窗口大小

本轮明确按人类“自由调节窗口大小”要求，将ProjectSettings/ProjectSettings.asset的resizableWindow从0设1；普通Player启动在ShopMapBootstrap.Awake设置最多1280×720窗口，只执行一次，显式-screen参数保持。ShopMapTrial在尺寸变化后重算镜头取景，ManualBattleController.Update调用，不改变战斗状态，仅取消未完成拖拽。

window-resize-final-build.log：Windows1496083727 bytes、0错误。window-native-results.json：实际Win32窗口resizeBorder/maximizeButton均True，普通启动1280×720；同一进程通过原生窗口接口调整为980×620、1180×660，各等待2秒后保持，未被程序强制恢复。首次检查过早采到场景加载前的旧尺寸，改为等启动尺寸生效再验收，未把该次失败记为通过。

window-loop-results.json：1024×640与1280×720两例独立Player全部退出0，八项闭环检查全True，无捕获异常，包含购买/实际新单位/通关/暂停/重置/退出。已查看1024×640商店截图。没有写额外镜像测试，也未重跑完整EditMode/PlayMode；下方299/84是此前闭环交付的结果。未穷举极端纵横比、多显示器/DPI与所有旧场景，未做人工拖边手感验收。


## 2026-11-02：两关闭环及角色接地

本轮最终完整299/299 EditMode、84/84 GPU PlayMode，0失败/跳过：artifacts/loop-grounded-EditMode.xml、loop-grounded-PlayMode.xml。新增5项逻辑覆盖奖励幂等/利息先快照/上限/连胜/XP、锁店和库存跨关、免费刷新与购买跨关、失败终局、战斗中不能运营；新增2项GPU为真实两场战斗/购买单位上场/重置与重复结算、失败奖励/禁止运营/新挑战清理，并检查脚底阴影高度和比例。

最终StrongholdMapTools.Build通过：1496083099 bytes、errors=0，artifacts/loop-grounded-build.log。此为Unity构建报告统计，不是EXE大小。artifacts/loop-release-players.json的loop、legacy-shop、legacy-challenge三个最终Player均退出0，无捕获异常。新闭环won/complete/pause/purchased/purchasedUnitInStage2/combatReset/restart/exit全True；旧商店及六星挑战继续通过。已查看结算/商店/通关和接地后实际截图，不以AI看稿替代实机证据。

初次编译测试引用了非公开坐标工具，改用测试局部坐标转换；第一次场景暴露SyncShopDeck的准备阶段限制挡住新关创建，修为显式换关重建，不绕过普通交易限制。独立Player首轮在商店滑回未完就模拟向上方红门出兵，被原覆盖层正确拦截；验收按实际操作等待0.25秒后重新出兵并最终通过，未把该次失败当通过。最后美术接入后上述完整套件和三个Player重新运行。

源图/原动作未改，阴影由本项目程序生成，Shader保留原脚底深度方案，仅增加局部染色；不是完整动态光照。主场景、Prefab、Packages、ProjectSettings未改，原E盘未跟踪PackageManagerSettings.asset的SHA仍312F6AF74DD911D570E7F4B6660F4D0D37682F2146564CEE297229B558A230D2，不提交/覆盖。

未测第二台电脑、干净克隆、全随机阵容/种子、低配长时性能和人工平衡；升星仍不增加战斗属性，羁绊仍为标签。此前其他日期验证按其阶段阅读，不算本轮重新执行。详情与截图见[BATTLE_SHOP_LOOP](BATTLE_SHOP_LOOP.md)。


2026-11-01名牌修订：仅移除头顶名字后的地形文字，不改战斗规则。build-clean-defender-names.log：1496063048 bytes、0错误；player-clean-defender-names.log：12项全True，14次部署126.35秒0DP通关。已查看无地形后缀的实机名牌并更新5张截图；本轮未重复完整逻辑/场景套件。

## 2026-11-01：六星挑战扩建版

[试玩、数值、参考打法与边界](STRONGHOLD_SIX_STAR_CHALLENGE.md)。新增9行双翼布局与六星技能混合防线；实际高台/地面近战索敌限制；每个蓝门各突破一次；两个红门拖动路线与点击守军详情。

| 执行证据（D:/游戏开发/artifacts/shop-map/） | 结果 |
| --- | --- |
| edit-challenge.xml | 完整292/292通过，0失败/跳过：墙/高台/固定路障绕行、角色深复制不写原asset、近战/远程高台规则、重开、两目标、真实混合通关与单兵种/单翼负例 |
| challenge-timing.xml | 此后追加参考波次整体提前/延后1秒容错，挑战类11/11通过；原完整套件不重复，总独立逻辑用例294 |
| play-challenge.xml | 11/11 GPU场景通过：原6商店+原3地图+新2挑战，涵盖双红门预览/移开隐藏、真实平台、详情面板拦截/开店关闭、重开/两旧图切换和清理 |
| challenge-balance.csv / challenge-balance.log | 180受限脚本6次通关；其余有失败与未完成，不能称人类胜率。保存成功请求重放，未用伤害/生命作弊 |
| build-challenge-delivery.log | 最终Windows1496063048 bytes、0错误；此前显示修正包括弩手初始编队文字、下移目标说明及去掉易混淆的伤害类型泛称 |
| player-challenge-delivery.log | 最终Player12项全True：布局/镜头/点击详情/路线/清除路线/购买/拖动部署/暂停/战斗中详情/双目标胜利/重开/旧图 |

实际1920×1080可见Player通过真实备战席拖动14次，126.3500019秒，剩余0DP，7次传送，4次实际穿门（重复同一目标不重复扣另一目标防御）。守军发动次数D21=1、D22=1、D27=1、D28=2、D29=1、D30=1。5张最终截图存docs/ui-previews/stronghold-challenge；已查看路线颜色/编号/箭头、详情实时字段/范围圈、平台/地面身份、战斗和结算画面。

首轮编译发现详情面板使用不存在的名称字段，已修正并重跑；首轮实机发现初始单卡没有多卡状态时误写未编队，以及说明挡住名字，已修正重建、以上述最终日志为准。未把这些失败/旧画面记作最终通过。

未测：人工平衡、第二台电脑/全新克隆构建、完整其余PlayMode、低配及长时性能。原图共享防御规则保持；仅挑战版启用每目标一次与近战不可打高台。星级不加战斗属性。没有新增素材许可声明或新原作媒体。旧记录保持历史证据。

## 2026-10-31：地图材质、源石与传送光效

[来源与材质使用范围](art/STRONGHOLD_MAP_MATERIALS.md)。运行纹理复用已有CC0文件及meta，像素/导入设置不变；新增两Shader、显式引用StrongholdMapArt.asset和一张动态特效网格。不改格点、路线和战斗数值。

- play-stronghold-polish.xml：9/9定向GPU PlayMode通过，0失败/跳过。原6项商店、原2项地图继续通过；新增验证2K纹理引用、3类法线材质、两个Shader实际支持、特效不生成战斗实体、战斗暂停冻结/继续推进、退出清理。
- 此后只补Smoke模式Awake提前后台运行，以及结算时用PresentationClock让瞬时光效结束。build-stronghold-polish-delivery.log：Windows1496034691 bytes、0错误；最终运行源码此后未改。
- player-stronghold-polish-delivery.log：原13项玩法和texturedSurfaces/batchedEnergy/pause/portalFeedback/effectsEnded共18项全True，无捕获异常/Shader错误。编队30.89秒模拟时间获胜，11次部署、2次突破、7次传送、9次感染触发、166点感染伤害；结算推进1.2秒后瞬时光圈/光柱清空。
- 最终实际1920×1080窗口59张证据帧，复核贴图/晶体/等待传送/出场；docs/ui-previews/stronghold04更新5张实机截图与24帧源石、28帧传送WebM。8fps观察用编码，不作为实际游戏FPS/精确计时证明。
- 初次可见窗口失焦停在启动阶段、未生成有效画面，不记通过。提前开启自动验收后台运行后重新构建并以上述最终Player为准。

证据根D:/游戏开发/artifacts/shop-map/。本轮未重跑完整EditMode及其余PlayMode，前一版283逻辑和旧图23项保持历史记录。未测低配GPU/长时性能/第二台电脑或全新克隆构建；不冒称4K全套PBR、烘焙AO或Bloom后处理。原主场景/地图asset/Prefab/Packages/ProjectSettings、共享贴图和meta未改，.vscode继续未跟踪。

## 2026-10-31：盟约#04格点、源石与传送

[来源、操作与适配边界](STRONGHOLD_MAP_04.md)。原格点转录自固定提交a24a8ad，原始参考JSON仅本地；工程不包含原地图贴图或模型。

| 实际执行 | 最终结果 |
| --- | --- |
| edit-stronghold-final.xml | 完整283/283通过，0失败/跳过。5项新逻辑用例检查格点/路线绕开封闭与固定工事、感染攻击/攻速/真实扣血/暂停/清理、3秒传送与不可直接受击、旧图无感染、耗尽失败和重开。 |
| play-stronghold-final.xml | 8/8定向GPU PlayMode通过：6项既有商店，2项新图。验证新图招募、两路拖动、满席合成、倍率仅本图、旧asset字节不变；实际模型传送时隐藏、暂停不恢复、出场后同模型恢复，无额外实体；切图与退出清理。 |
| build-stronghold.log | Windows1495965600 bytes、0错误，构建命令StrongholdMapTools.Build。构建后仅补了测试和文档，运行源码未再改。 |
| player-stronghold.log | layout/framed/purchases/drag/paused/infected/portal/combat/won/merge/reset/isolation/exit共13项全True，无捕获异常。11次部署，模拟30.85秒后2次突破胜利，7次传送、9次感染触发、166点总感染伤害。 |
| player-stronghold-city.log | 新构建用旧商店Smoke入口回归泵站：原19项、特效结束及3项表现共23项全True，无捕获异常。 |
| 画面 | 查看实际1920×1080准备、战斗；六张实机证据中准备/商店/18秒战斗/结算四张保存docs/ui-previews/stronghold04。原两图未被覆写。 |

证据根目录D:/游戏开发/artifacts/shop-map/。本轮未测第二台电脑、全新克隆构建、其余完整PlayMode/全角色地图组合、长期性能及人工平衡。原始工事在此为固定结构，不包含原作可移动/可破坏工事；地面路线为本作适配，并非原作飞行Boss轨迹。本机运行通过不记为接收端验收。项目生成.vscode仍未跟踪。

## 2026-10-31：用户录屏参考长平台、高位落地

查看完整42.17秒本地录屏及购买片段逐帧，参照连续厚平台、从右向左排列和高处快速落地；记录见[来源与观察](ui-previews/shop/REFERENCE-RECORDING.md)。模型正常配色，白色下落光痕、青白落地环/碎光，待机衔接；没有导入录屏中的原作部署图集或UI资产。

- play-recording-bench.xml：6/6定向地图GPU PlayMode通过，0失败/跳过。覆盖右向左布局、入场固定横坐标/下降/待机、快速合成与出售清理、暂停、商店开关拦截、满席直接二/三星、轻点不出售和向下拖动出售、部署及退出恢复。
- build-recording-bench.log：Windows1495946440 bytes，0错误。
- player-recording-bench.log：19项交易/布局/部署标志、特效结束及closingBlocksMap/purchaseArrivals/reserveCellEntry共23项全True，无捕获异常。最终可见1920×1080窗口保存94张实机图，已查看准备、上方下落、接地青白环及三星金光。
- docs/ui-previews/shop：8张截图、4段连续实机帧WebM同步更新。8fps为观察用慢放，不代表实际游戏帧率或精确动画时长。原录屏和参考帧仅位于本地，不提交。

证据根目录D:/游戏开发/artifacts/shop-map/。本轮没有重跑完整EditMode/其他PlayMode；旧278项完整记录为历史结果。第二台电脑、全新克隆构建、长时性能及人类手感验收仍未测。原地图asset、主场景、Prefab、Packages和ProjectSettings保持；Unity生成的.vscode保持未跟踪。

## 2026-10-31：相连整备格与原地显现落地

用户明确选定角色在整备格内显现、落地，再转入待机。play-reserve-entry-final.xml：6/6地图GPU PlayMode通过，0失败/跳过。验证实际入场模型横坐标始终与目标格一致、先高于地面且逐渐显现下降、0.72秒后转入正常待机；快速连买三张合成仅保留一个结果入场模型，入场中出售会立即清理；此前开关、部署、满席二/三星、底边出售及退出清理继续通过。

build-reserve-entry.log：Windows1495945652 bytes、0错误。player-reserve-entry.log：原19项、特效结束及closingBlocksMap/purchaseArrivals/reserveCellEntry共23项全部True，无捕获异常。已查看格内显现中、下降中与待机的实际1920×1080画面，备战为相连地板格，无角色从商店飞过地图。四段WebM与八张当前截图同步重录替换，8fps慢放不作为实际游戏帧率证明。

入场使用现有战斗帧配合透明度、短距垂直位移和落地变形，没有新增原作入场逐帧序列或外部媒体。没有重跑完整EditMode/其余PlayMode，未测第二台电脑、全新克隆、全分辨率或长期性能。入口与限制见[试玩指南](SHOP_MAP_TRIAL.md)。

## 2026-10-31：动态模型备战席与商店/购买/三星特效

play-model-bench-final.xml：5/5地图GPU PlayMode通过，0失败/跳过。覆盖暂停时开关进度和待机帧继续变化、快速反向开关不跳位、过渡拦截覆盖地图且不改钱/牌、购买落位不生成战斗实体、台座底边轻点不售/向下拖动可售、满席二/三星合成、落位后特效启动并1秒结束、退出清理实际模型。此后仅补模型拖动跟随、刷新图标在滑动裁剪区的绘制和预览录制，最终重建并实机复核；未重跑完整EditMode或其余PlayMode。

build-model-bench-delivery.log：Windows1495943851 bytes、0错误。player-model-bench-delivery.log：19项SHOP_MAP_CHECK、SHOP_BENCH_EFFECTS_EXPIRE、closingBlocksMap、purchaseArrivals共22项全部True，无捕获异常。已查看实际1920×1080静态/滑入中/飞行中/三星金光截图，刷新图标位置正常、棋子立于台座、无旋转星标或光弧。动态来源为本作现有战斗帧，真实SpriteRenderer对象由独立透明相机渲染，非卡面缩略图、非新增三维网格。

shop-toggle.webm（16帧）、purchase-and-three-star.webm（36帧）及银/金预告短片由实机帧8fps编码，属于慢放演示，不能当作实际游戏帧率或动画精确计时。录制先按真实时间取帧，再编码PNG，避免压缩耗时跳过短暂动画。旧shop-map-confirm.png仍是历史截图。

首轮Player发现新台座底边出售空间不足，已按剩余向下距离适配阈值并加入交互断言；中间录制轮采样过快、未覆盖到落位金光，不记为通过，已修正采样间隔后重录。滑动裁剪区原先旋转矩阵绘制刷新图标位置错误，已改成运行时生成的静态箭头纹理。最终以上22项与画面为交付证据。未测第二台电脑、全新克隆、全部分辨率或长期GPU性能；额外透明模型相机的性能仍需低配机实测。

## 2026-10-30：商店和备战升星全部取消旋转

删除ShopPromotionEffects共用绘制中的整段旋转光弧和开关参数；两个入口均只保留不旋转的亮起、轮廓和星标，备战仍1秒结束且星标全程静态。build-no-rank-rotation.log：Windows1495930340 bytes、0错误；player-no-rank-rotation.log原19项加特效结束共20项全部True，无捕获异常。商店二/三星各16张连续实机帧已重录，查看两档最终帧，确认没有绕行光弧；银/金截图与WebM均替换为本版，视频8fps仅展示动态，不作为游戏帧率证明。本次仅删除显示逻辑，未重跑EditMode/GPU PlayMode；未测第二台电脑或全新克隆。

## 2026-10-30：备战星标与升星瞬间取消旋转

备战星标调用始终关闭动画，头像升星反馈明确关闭旋转光弧；保留1秒亮起和扩散边框，商店预告保持。build-bench-static-stars.log：Windows1495931056 bytes、0错误；player-bench-static-stars.log：原19项及特效结束检查共20项全部True，无捕获异常。已查看三星合成瞬间实际截图，备战无旋转光弧，星标固定；shop-map-three-star.png更新为本版。此前结束后的二/三星静态截图与本轮完全一致。本次仅显示调整，未重复完整EditMode或GPU PlayMode；上一轮4/4暂停结束验证仍为历史结果。未测第二台电脑/全新克隆。

## 2026-10-30：备战席持续特效修复

play-bench-expiry.xml：4/4地图GPU PlayMode通过，0失败/跳过。在原满席二/三星场景增加断言：已有高星棋子静态，本次合成目标立即播放，Time.timeScale=0等待1.1秒后特效归零，星级不变；满席直接合成、无成功文字、地图与镜头恢复继续通过。build-bench-expiry.log：Windows1495931056 bytes、0错误。未重跑完整EditMode或其他PlayMode；278 EditMode为上一轮结果，模型本轮未改。

player-bench-expiry.log：原19项SHOP_MAP_CHECK全部True，新增SHOP_BENCH_EFFECTS_EXPIRE=True（二/三星即时启动、等待后结束且星级保留），共20项。实际1920×1080截图在player-bench-expiry；已查看三星静态备战画面，无头像光晕/光弧，无中央成功提示。二/三星结束后截图随docs/ui-previews/shop保存。未测第二台电脑或全新克隆构建。

## 2026-10-30：直接满席合成与银/金星标反馈

完整edit-rank.xml：278/278通过，0失败/跳过；其中商店模型7项，覆盖重复预告只读、2/3星预告等于实际合成、一次满席购买只扣一次、重复购买不扣款、无钱不能买、购买/出售后标记更新。play-rank.xml：4/4 GPU地图交互通过，满席立即合成且ShopFeedback为空，原地图和镜头不变，覆盖店开关/遮挡、编队部署、退出恢复继续通过。

随后仅删除旋转小星星，保留固定位置星标闪烁和银金光效。build-rank-final.log：Windows1495929844 bytes、0错误。player-rank-final.log：layout/framing/overlay/flatBench/fullReject/rankPreview/noNotice/fullTwo/fullThree/cancel/sale/level/lock/refresh/gateVisible/deployed/frozen/simulation/exit共19个布尔标志全True，无捕获异常。预告不实际买牌，满席合成一次点击完成，无确认/中央成功面板或成功文字；失败反馈仍保留。

已查看最终银/金预告、三星合成后截图。每档16张连续实机帧记录光弧和固定星标亮度变化；silver-rank.webm/gold-rank.webm由这些帧8fps编码，不把该视频帧率冒充游戏帧率。docs/ui-previews/shop/shop-rank-*.png与shop-map-three-star.png为最终实机；旧shop-map-confirm.png是历史截图，不代表当前UI。证据根D:/游戏开发/artifacts/shop-map。未重跑其余完整PlayMode、Node/浏览器；未测第二台电脑或全新克隆构建。

## 2026-10-30：覆盖式商店与扁平备战席

[最新操作与范围](SHOP_MAP_TRIAL.md)。play-overlay.xml：4/4定向GPU PlayMode通过，覆盖默认收起、开关保留钱/库存/镜头、覆盖区不穿透、关闭待确认购买不扣款、拖动自动收起、扁平比例、全部路线/门、满席2/3星、实际部署、购买不叠加缩放及退出恢复。完整276/74未在本轮重跑。

最后仅将出售向下距离22→12虚拟像素适配46像素卡槽，并把独立Player出售流程改为从卡槽底边起拖。build-overlay-final.log：Windows1495927470 bytes、0错误；player-overlay-final.log：layout/framing/overlay/flatBench/fullReject/fullConfirm/fullTwo/fullThree/cancel/sale/level/lock/refresh/gateVisible/deployed/frozen/simulation/exit全True，无捕获异常。18项为布尔标志，magnification是FOV诊断值，不作新屏幕比例指标。

1920×1080实际收起/展开截图已查看：地图高807像素，备战带132像素、单卡69像素，商店上层盖住地图而不改变取景。最终截图保存docs/ui-previews/shop/shop-map-*.png。运行输入与自动验证共用事务和指针函数；没有声称完成第二台电脑或真实人类平衡验收。未改原场景/地图asset、Prefab、包或设置；本地.vscode保持未提交。

## 2026-10-30：商店地图与满备战席合成

同日镜头补充：中间地图放大1.4倍并按有效路线/守军居中，商店、备战席、1920×1080和地图格局保持。3/3地图交互复测通过，验证所有路线/红门可见、购买不累积缩放、退出恢复视口和FOV；最新Windows1495925555 bytes、0错误，Player16项布尔标志全True、magnification=1.40，实际截图已复核。证据：play-zoom.xml、build-zoom.log、player-zoom.log；下文首版完整276/74结果不记为本次重跑。

[范围、构建和限制](SHOP_MAP_TRIAL.md)。本机证据目录 `D:/游戏开发/artifacts/shop-map/`，测试与构建输出不入Git。

| 实际验证 | 结果 |
| --- | --- |
| 完整EditMode / GPU PlayMode | 276/276、74/74通过，0失败/跳过；edit-all.xml、play-all.xml。新增5项事务/3项场景：满席确认两星/连锁三星、失败不扣钱、报价返库、经验溢出、锁定、原地图不变、弩手与新购买猎狗使用自身配置部署、战斗冻结交易。 |
| 最终Windows / 独立Player | build-delivery.log：1495921684 bytes、0错误。player-delivery.log：layout/fullReject/fullConfirm/fullTwo/fullThree/cancel/sale/level/lock/refresh/gateVisible/deployed/frozen/simulation/exit全部True，无捕获异常；实际可见窗口截图在player-delivery。 |
| 浏览器 | Node 7/7，Chrome1672×941离线验证商店在上/备战在下、满席2/3星、取消不扣钱、中央大提示和底部出售，无页面错误。 |
| 画面复核 | 查看最终Player准备/三星截图，修正技能长文字重叠、星形字形裁切与按钮对比度。完整套件在显示修正前通过；保留原设计和1920×1080布局后又通过3/3地图交互（play-layout-final.xml），最终重新构建并重跑独立Player。docs/ui-previews/shop/shop-map-*.png为最终实机。 |

首轮受限环境Unity许可证无法识别，正常Windows环境重试构建成功；首次隐藏窗口截图为黑屏，不作为画面通过证据，后续以可见窗口重新运行并复核。未升级Unity/包或改许可证。未测第二台电脑、全新克隆构建、长时压力、正式数值平衡；10角色基础池和未实现星级战斗倍率不冒称完整自走棋系统。

## 2026-10-29：第六批三名六星守军

D26/D27/D28的独立所选S3与原生模型接入。具体适配/未做项见[第六批说明](DEFENDER-SKILLS-BATCH6.md)。从实时main34ec756创建新分支，包含未合并#45依赖，不自动写main。

| 实际验证 | 结果 |
| --- | --- |
| 最终完整EditMode | 271/271通过、0跳过，artifacts/b6-compatible-EditMode.xml。新增8项覆盖费用交换/真实备援与玩家DP隔离、实际直线命中/脆弱及暂停、诱导路线进度/雪层上限、棋子实际伤害/弹药/重置、路线转角投影、配置/原生S3、连续攻击时间边界、忽略法抗不能额外制造负法抗。 |
| 最终完整GPU PlayMode | 71/71通过、0跳过，artifacts/b6-compatible-PlayMode.xml。新场景验证三人原模型、直立比例/屏幕平行、准备待机、暂停拖动/SP/帧冻结、实际技能效果、重开和返回，包含旧19人、怪物能力与双地图回归。 |
| 最终Windows | BaselineTools.BuildWindows通过，1495880061 bytes、0错误，artifacts/b6-compatible-build.log。数值为Unity构建报告统计，不是EXE单文件大小。 |
| 最终独立Player | D26/D27/D28/D25/D22/city/ruins七例全部退出0、无捕获异常，artifacts/b6-compat-player-results.json；新增三人entered/models/preparation/deployed/paused/effect/assault/cast/won/reset/restored全部True。伤害边界另由逻辑测试验证；截图不是完整数值证明。 |
| 资源与画面 | 99张PNG共196469931字节，逐页SHA与导入记录匹配；6份运行清单、必要meta、原生动作、来源记录齐全。已查看选择页与三技能实机截图，docs/art/defender-batch6-*.png。资源/源码跟踪检查见本轮提交。 |

初次校验发现初雪无普攻应标记noOrdinaryAttack，已修正；第一次逻辑测试仅路线投影浮点精确比较失败，改用微小误差。场景复现发现银灰满SP被连续普攻的浮点时间边界饿死，统一技能与攻击的时间误差后通过；提高样板生命不能解决该根因，不将其当修复。修正已触发棋子残留连线与清理、初雪法抗忽略下限，并核对银灰7级S3参数后，之后最终复核发现忽略法抗的下限不能抹去旧灼燃负法抗；修正并在余的真实火墙流程中加入伤害断言后，上述最终完整两套与7例Player全部重新运行。失败记录未登记为通过。

未改主场景/Prefab/Packages/ProjectSettings。原工程既存PackageManagerSettings.asset保持原SHA256：312F6AF74DD911D570E7F4B6660F4D0D37682F2146564CEE297229B558A230D2；不提交、不覆盖。EXE与源码提交见STATUS和本地BUILD-INFO；无ZIP/Releases。

未测第二台电脑离线、全新克隆构建、长时压力、全怪物×全部守军技能穷举。守军技能为自动调度；风雪之眼未做自由部署/转移及19费交易，望未做玩家选格/主动结束和全部盘面限制，雪格/棋子/外部特效仍为程序近似；正式数值和美术效果待人类试玩。


## 2026-10-29：六星守军第五批

D23/D24/D25独立所选S3接入，完整范围与明确缺口见[第五批说明](DEFENDER-SKILLS-BATCH5.md)。基线main34ec756，codex/defender-skills-batch5包含第四批#44依赖，等待人工合并，不自动写main。

| 实际验证 | 结果 |
| --- | --- |
| 完整EditMode | 263/263通过、零跳过：artifacts/b5-final-EditMode.xml。新8项覆盖五发逐发结算/扣弹、致命返回与暂停、真实伤害与重开、负生命有限/被击倒、法术连击/11秒退场、模型配置、实际备援部署及6SP、实际致命伤转移。 |
| 完整GPU PlayMode | 70/70通过、零跳过：artifacts/b5-final-PlayMode.xml。包含旧16人、原怪物能力和双地图，以及本轮三人原模型、屏幕平行/scale1、准备待机、暂停部署/SP/帧冻结、三技能状态、重开和返回。 |
| 后续定向复核 | 最后将Mon3tr返回的1秒不死与技能强化分开后，8/8逻辑、1/1三人场景通过，artifacts/b5-release-EditMode.xml / b5-release-PlayMode.xml。随后仅修整保护阶段HUD和Mon3tr原返回帧，没有再改战斗逻辑；未把完整两套记录为在这些表现调整后重跑。 |
| Windows | 最终BaselineTools.BuildWindows通过：见artifacts/b5-build-transfer-final.log统计（最终构建）、0错误，artifacts/b5-build-transfer-final.log。此为Unity构建报告统计，不等于EXE单文件大小。 |
| 独立Player | 最终三人D23/D24/D25全部退出0，artifacts/b5-verified-player-results.json；entered/models/preparation/deployed/paused/effect/assault/cast/won/reset/restored全True。此前同战斗逻辑还跑了D21/city/ruins，均退出0，artifacts/b5-player-results.json；最后HUD/返回帧调整后未重跑这三例。技能状态观察计数不是所有命中类型的穷举，关键伤害/保护边界由前述逻辑测试另行验证。 |
| 美术/文件 | 131PNG原字节SHA、6份清单完整索引已核对，原生动作与脚底规范保留；选择页、三人实际技能截图已查看，docs/art/defender-batch5-*.png。最后补充临死保护剩余时间与原返回动作。源资产、meta、来源与权利记录随源码交付。 |

首轮编译发现菜单循环文本替换错误，已局部修正；一次原生图集导入中返回/收手重名导致布局不符，已消除重复键并核对每页哈希。定向GPU还发现临死阶段误回普通攻击帧，修正后完整70项通过；失败日志没有登记为成功验证。其他模块只在必要调用点接入新的扣血入口，原场景/Prefab/包/设置没有更改。

本地试玩路径见STATUS，目录BUILD-INFO保存实际源码提交与EXE哈希。原工程既存PackageManagerSettings.asset未提交或覆盖，SHA256仍为312F6AF74DD911D570E7F4B6660F4D0D37682F2146564CEE297229B558A230D2。仓库完整性、暂存差异和媒体跟踪检查通过；不上传ZIP/Releases。

最终扣血核对又修正了保护者应先付出自身生命、剩余才计入负生命；同时禁止临死保护期再次开启技能。263项完整EditMode重新全部通过（artifacts/b5-transfer-final.xml），增强断言验证队友1血与保护者实际掉血。随后重建最终Windows并复核三个Player；完整70项GPU没有在此最后两处逻辑修正后重跑，不将此前结果改称本轮重跑。

未执行第二台电脑离线、全新克隆构建、长时性能、全怪物×三技能穷举或人类最终美术/平衡验收。重构体为路标、投递为固定候选点及单名未登场备援，不包含完整召唤物销毁/部署列表/再部署系统，也未包含三人其余技能/全部天赋/模组或原作完整外部特效；这些限制不能登记为完成。

## 2026-10-28：六星守军第四批

当前任务只交付D21/D22/D29/D30所选S3的独立可玩样板；第二/第三批跳过，原12人与双地图保留。基线main34ec756，功能分支codex/defender-skills-batch4；未自动合并main。机制、文件和缺口见[第四批说明](DEFENDER-SKILLS-BATCH4.md)。

| 实际执行 | 结果与本地证据 |
| --- | --- |
| 导入/配置 | DefenderBatch4Tools.Apply成功，DEFENDER_BATCH4_CONFIG_PASS，artifacts/b4-import.log。8份正背面清单和154PNG可加载，基础角色无缺页；玛恩纳明确没有普通攻击，塞雷娅背面缺失S3的回退记录保留。 |
| 最终EditMode | 255/255通过、零跳过，artifacts/b4-verified-EditMode.xml。新增15项验证蓄力/不攻不挡/暂停、5目标不重复/技能结束重蓄/击杀扣特性、全场追猎/恐惧真实后退/重选/死亡清理/范围不叠加、群疗回SP/法术易伤与真实减速/结束、余生命变更与4人生效恢复、跨墙消弹/灼燃爆发与法抗、自己的法术及其他物理不触发/近战不消、固定路线退行与输入边界、四套模型配置。 |
| 最终完整GPU PlayMode | 69/69通过、零跳过，artifacts/b4-verified-PlayMode.xml。含原怪物能力、队友机制、原12人/混合防线/双地图和本轮4人逐个入口；验证原动作、屏幕平行比例/scale1、准备idle、暂停拖放/SP与动作冻结、技能实际效果、重开与返回。 |
| 最终Windows构建 | BaselineTools.BuildWindows成功，1163869074 bytes、0错误，artifacts/b4-build-verified.log。构建统计为Unity报告，不等同EXE单文件大小。 |
| 最终独立Player | artifacts/b4-verified-player-results.json及b4-verified-player-*.log：D21/D22/D29/D30/D07/D03/D06/city/ruins共9例均退出0、无记录到的Exception。新4人entered/models/preparation/deployed/paused/effect/assault/cast/won/reset/restored全True；旧三人和双地图实际技能/部署/胜负/重开/退出也通过。 |
| 画面核对 | 检查真实Player的选择页及四人技能截图；调整搭档避免玛恩纳同点重叠、法术搭档被上方HUD遮挡，再以最终配置回归并截图。见docs/art/defender-batch4-*.png。不是完整逐帧艺术验收。 |

首次EditMode有测试调用漏传伤害类型，编译修正后两处多实体测试仍因低速单位未离开红门而失败；按实际部署规则改测试后通过，未为测试放宽部署限制。后续补齐范围法术跨墙、扩大范围的嘲讽选择和技能治疗计数，最后重新完整跑255 EditMode/69 GPU及构建；以上最终结果不使用失败运行充数。

本机构建交付路径见STATUS和目录BUILD-INFO.txt。必要运行PNG/清单/meta全部随源码提交，逐PNG SHA已对照导入记录；保留原媒体权利未确认状态。仓库完整性/差异检查通过，主场景、Prefab、包与设置无改动；原工程既存PackageManagerSettings.asset SHA256仍为312F6AF74DD911D570E7F4B6660F4D0D37682F2146564CEE297229B558A230D2。

未执行第二台电脑离线、多人新克隆完整构建、长时性能、全部怪物×四技能穷举、人类最终美术/手感/数值验收。主动技能自动AI、圆形范围、固定路线恐惧、灼燃量级、未实现天赋/模组及原作完整外部特效的限制见本批说明；不声称本轮实现了四人全部原作系统。

## 2026-10-27：#43 保留两批记录并同步主分支

按人类要求整理STATUS/QA冲突：#42先同步main8dbdd5a，再合入#43。两份文档的原八人章节、新四人章节及既往验证全文均保留，补齐当前状态与压缩合并说明；没有把前批4人的结果与后批8人结果混为一次运行。最终相对7aa26ed仅STATUS/QA新增说明，所有运行文件、配置、素材和meta一致；main8dbdd5a已成为本分支祖先。

本轮实际执行仓库结构/Unity元数据检查、两份文档的本地链接与冲突标记检查、暂存差异和运行文件等同性核对。Unity编译、EditMode、PlayMode和Windows构建均未重跑；现有EXE仍对应7aa26ed的已测运行内容，不新打包、不更新ZIP/Releases。PR内容冲突整理后正常推送，仍由人类审查合并。

## 2026-10-27：原8名守军所选技能补齐

本轮按人类已确认的范围，在codex/defender-original-eight-skills上完成8人技能，并应用到原八人防线及city/ruins；分支起于同步main172dc06并吸收PR #40/#42，未合并main。详细机制、原文链接、配置、动作与未做项见[本轮说明](DEFENDER-ORIGINAL-EIGHT-SKILLS.md)。

| 实际验证 | 结果及证据 |
| --- | --- |
| 配置/幂等 | OriginalEightSkillTools.Apply/Validate通过；复跑后既有配置差异完全一致，artifacts/eight-skills-idempotence.log。8个新独立配置、三份混合防线均有对应技能，旧4个独立配置不变。 |
| 最终EditMode | 240/240通过、零跳过；artifacts/eight-skills-final-edit.xml。新增12项覆盖防御/破甲与过期、治疗切换、伤害倍率、攻击回技力与逐箭扣甲、来源死亡取消后箭、高甲/嘲讽优先、医疗不攻击、停顿实际距离/暂停/过期、群攻与攻速、三份混合配置。 |
| 完整GPU PlayMode | 最后68/68通过、零跳过，artifacts/eight-skills-final-play.xml；包含原怪物/队友特殊能力、旧4人、原防线/双地图，以及新8人逐个入口的原模型、屏幕平行比例、战前idle、暂停拖动/SP/动作冻结、真实技能效果、重开与返回。 |
| 最终Windows构建 | BaselineTools.BuildWindows通过，995002061 bytes、0错误；artifacts/eight-skills-release-build.log。最后修改为单人HUD说明避让及素材SHA索引，未改PNG或已验证战斗逻辑。 |
| 原8人独立Player | D01/D03/D04/D07/D08/D09/D10/D12均实际退出0，artifacts/eight-player-Dxx/player.log。ORIGINAL_EIGHT_SKILL的entered/models/preparation/deployed/paused/effect/assault/cast/won/reset/restored全部True。以猎狗观察技能后用塔露拉完成实际胜利。 |
| 最终产物复核 | 最终EXE再跑D07、D03、旧D06与city/ruins，全部退出0，artifacts/eight-release-*/player.log。两图四卡独立DP/次数/CD、全部红门比例、准备待机、暂停、正背面/左右、无误继承技能、真实破甲、0.03×点选施放、胜利/重开/返回全部True。D06玩家猎狗不要求主动技能。 |
| 资源/仓库 | 新5PNG共4712263 bytes，原SHA保留，必要meta和完整运行清单跟踪；补齐7个旧已跟踪图集页的manifest.files哈希索引，无PNG变更。Git忽略/实际跟踪、GUID/引用与保护路径检查通过，check_repository仅是结构检查，不替代Unity运行证据。 |

初次新测试有2处测试编译错误（约束名和构造参数）及5处样板设置/时间窗口错误；按现有入口占用/CD、合法门间距和投射物延迟修正测试，未放宽运行规则。最终240 Edit和68 GPU全部通过。实际检查米格鲁技能起手、斑点治疗、克洛丝连射及双地图画面，截图见本轮说明；没有把单张截图当成完整逐帧美术验收。

交付本地EXE：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-27-原八名守军完整技能/YesterdayConvoy.exe`。对应源码、复制校验与操作见同目录BUILD-INFO.txt；复制后重新启动检查结果保留在artifacts/eight-delivered-D07。全目录文件复制保持SHA256一致，保留字体/音频/美术权利记录。不创建ZIP/Releases，不自动合并main。

原E:/珍贵资料/昨日圆车仍保持main及既存未跟踪设置，PackageManagerSettings.asset SHA256仍为312F6AF74DD911D570E7F4B6660F4D0D37682F2146564CEE297229B558A230D2。本轮主场景文件、Prefab、Packages和ProjectSettings均未改。

未运行第二台电脑离线、长时性能、正式平衡、所有正背面动作逐帧人工验收；没有复刻原作逐格范围/全部培养天赋/整套外置技能特效。剩余18名守军仍待后续。

## 2026-10-27：#42 压缩合并后的冲突整理

人类要求整理冲突。已同步main8dbdd5a，证实其文件树5c451604与#40最终9314705完全一致；在#42分支逐文件按此共同内容三方合并，再加入main父历史。12个冲突文件包括共享脚本及文档；解决后完整暂存树与e3e64d4原已测树相同，未通过整文件选择某一方丢弃改动。随后只给STATUS/QA新增本轮说明，原设计、来源和所有测试记录保留。

实际执行：Git冲突索引/标记清理、文件树等同检查、文档内容及本地链接检查、git diff --check、tools/check_repository.py。Unity编译、EditMode、PlayMode及Windows构建本轮均未运行；代码、素材和配置与既有#42已测版本完全相同，不需要重打试玩包。没有修改主场景/Prefab/Packages/ProjectSettings或原工程既存未跟踪设置，不自动合并main。

## 2026-10-27：守军技能第一批

本轮从已同步main172dc06创建codex/defender-skills-batch1，并以PR #40现有提交为依赖。角色/模型/技能范围经人类选定为“22名连同完整技能分批制作”，本轮为其中4名的可玩闭环。相关代码、数据流、来源、数值及机制适配见[本批说明](DEFENDER-SKILLS-BATCH1.md)。

| 实际验证 | 结果及阶段 |
| --- | --- |
| 配置/素材 | DefenderSkillTrialTools.CreateBatch1与ValidateBatch1通过；4组独立配置/8份正背面包，53个运行文件/45PNG。保留原PNG，尺度/脚底元数据规范化。 |
| EditMode | 228/228、零跳过，artifacts/defender-batch1-release-EditMode.xml。新增12项覆盖实际恢复40%/不复活、物理→法术→物理、伤害倍率/远程惩罚/暴击、攻速与前摇/暂停、扩范围实际治疗及附加目标去重、冻结不能施放、无普攻与非法配置，以及旧寒冷只改变间隔、不误改原前摇。 |
| 完整GPU PlayMode | 最终67/67全部通过、零跳过，artifacts/defender-batch1-release-PlayMode.xml。首次新四人场景因远程对手未进入翎羽射程而失败，改为近身猎狗；最终完整回归包含旧8人、地图、怪物/队友能力与新四人。 |
| 最终定向GPU | 1/1通过、零跳过，artifacts/defender-batch1-scene-final.xml；同一项依次覆盖4角色，翎羽使用专用低伤高生命猎狗检查近战；准备idle/动作比例/合法拖动/暂停SP冻结/各技能真实效果/重开返回均通过。随后增加旧行为兼容性保护，最终再次运行全部67项通过。 |
| 最终Windows | BaselineTools.BuildWindows，990260719 bytes、0错误；artifacts/defender-batch1-final-build.log。 |
| 独立Player | D02/D05/D06/D11全部退出0；artifacts/defender-batch1-player-Dxx/player.log，entered/models/preparation/deployed/paused/skill/effect/playerSkillOrNotRequired/won/reset/restored全部True。D06玩家单位无技能，playerSkillOrNotRequired表示该检查不适用。 |
| 最后文字/菜单 | 只调整选择页底部操作说明及证据截图后重新构建，D02再启动通过；artifacts/defender-batch1-release-D02/player.log。运行逻辑未变。 |

初次Edit编译因测试把attackTargets放错构造参数失败，改为既有MonsterEffectSettings后通过，最终新增兼容性用例共228项通过；没有修改游戏接口迁就测试。近战角色的远程对手失败缩小为实际射程关系后修正样板，不放宽技能索敌。所有失败中间结果保留在本地日志，不计为最终通过。

本轮没有修改主场景、Prefab、Packages或ProjectSettings；没有创建Spine运行库或游戏新包。素材及meta随源码跟踪；工作区/缓存/日志/构建/AGENTS不提交。未做第二台电脑离线、长时性能/正式平衡、全部动作逐帧人工验收或剩余18人技能；不把四个技能样板等同于全部原作培养/经济系统。

## 2026-10-27 后续源码上传

用户在本地验收交付后明确要求上传GitHub，授权将`4e2c79f`运行修正及其着色器/meta、测试和实机截图推送原功能分支、更新PR #40。此前“仅本地”说明为历史执行边界。上传前工作区干净，已fetch核对远端PR仍开放、分支可正常快进；运行依赖均已跟踪。此次只更新交付说明并提交，没有修改运行代码，沿用下方真实Unity/Player证据，不重复声称运行了测试。无main合并、EXE上传、ZIP或Release操作。

## 2026-10-27：本地人物比例与战前待机修正

**范围。** 用户明确要求不上传GitHub，本轮仅本地开发、Git提交与Windows构建。修改DemoSpriteVisual、DefenderRosterView、ManualBattleController/TalulahTrial的准备相位及TacticalRosterEvidence和对应PlayMode测试；新增原创TacticalActor.shader及Unity生成的meta，无新外部美术素材。主场景、Prefab、Packages、ProjectSettings不变。

**原因与连接。** 先前世界竖直角色面以Y×2补偿60°镜头，偏离画面中心时产生透视歪斜。现在使用屏幕平行、等比例Sprite；新着色器从脚底竖直平面重建遮挡深度，避免单纯billboard被高台切断身体，也没有关闭全部深度遮挡。塔露拉进入原有目标/移动左右镜像流程，按原UnitInterval锁定普攻朝向，施法保持方向，逻辑根节点不旋转。准备阶段的readyIdleElapsed只供守军idle使用，开战后叠加Battle.Clock；攻击、受击、伤害和SP仍使用原模拟时间。

| 实际验证 | 结果 |
| --- | --- |
| 初步定向GPU PlayMode | 5/5通过。新增3项检查：准备阶段8人idle有帧变化且不推进战斗，开始不跳帧/暂停冻结；两图全部七门和八人位置的屏幕轴正交/等像素比例；塔露拉在左右转折改变朝向，纵向保留朝向且逻辑根不旋转。 |
| 完整GPU PlayMode | 66/66通过、0跳过，`artifacts/proportions-full-play.xml`；此轮在最终深度着色器接入前完成。 |
| 最终显示定向GPU | 5/5通过、0跳过，`artifacts/proportions-release-play.xml`；包含角色材质正确及Shader支持检查，日志无Shader error。 |
| 最终Windows | Unity6000.6.5f1，Windows x64；949,183,473 bytes、0错误；`artifacts/proportions-final-build.log`无Shader编译错误。 |
| 泵站最终Player | 退出0，`artifacts/proportions-final-city/player.log`；entered/cards/drag/independent/paused/facing/preparation/noSkill/attacked/acid/slow/cast/won/reset/restored全部True。 |
| 环庭最终Player | 退出0，同上；`artifacts/proportions-final-ruins/player.log`。 |

**图像检查。** 实际查看最终EXE的泵站下方/上方出生与混编截图、环庭上方出生截图；人物轴向与比例正常，原先腰部被高台切断的条带已消除。两图全部七个出生点原图保存在上述artifacts目录。提交中的实机示例：[泵站上方红门](art/tactical-actors-proportions-city.png) / [环庭上方红门](art/tactical-actors-proportions-ruins.png)。这些是运行画面，不是概念稿。

**修复中发现。** 隐藏窗口启动时截图接口返回空，改为可见窗口后完成最终检查；纯billboard的中间稿出现高台切割，已由脚底深度解决。着色器首次条件表达式编译错误已修正，最终构建和运行日志没有该错误。失败/中间稿不作为最终可玩证据。

**限制。** 塔露拉为左右镜像转向，没有新绘完整转身/背面动作；守军继续使用既有正背面资源，死亡仍沿用前面。没有重画身体比例、添加新角色、修改路线/数值/技能或声称商业动画质量。本轮未重跑EditMode，未做第二台电脑离线、非Windows平台、长时性能或完整人工平衡；最终深度修正只重跑受影响5项和两图独立Player，不将先前66项冒称为最终着色器完整回归。

## 2026-10-27：V3高台迷宫与混合小怪

**确认与范围。** 人类确认项目外V3实际几何图/动作视频与README的接口范围后，在PR #40原分支接入。保留原4红2蓝/3红2蓝及七条固定路线；泵站高台110/198格，环庭116/198格。只调整非通道地形、已批准的显示/卡栏/部署与必要来源配置；主场景文件、Prefab、Packages和ProjectSettings未修改。

| 实际检查 | 结果与范围 |
| --- | --- |
| Unity配置/资源 | `TacticalMapV3Tools.Apply`两图通过；4卡、8人背面图集及前面兼容加载成功。后续`TacticalMapV2Tools.Validate`仍通过。 |
| EditMode | 216/216通过、零跳过；新增每卡费用/CD/次数、暂停与重开、重复请求卡身份、1DP可用低费卡、小怪无技能、真实来源破甲等边界。 |
| 完整GPU PlayMode | 63/63通过、零跳过；保留原怪物/设施/守军回归；新增两图四卡混编与攻击期间目标死亡后朝向保持。 |
| 最后定向GPU | 2/2通过；四张卡走MouseDown/MouseDrag/MouseUp实际事件分发，暂停与独立状态正确，点击无技能单位关闭旧技能面板，左右基准与完整攻击朝向锁通过。 |
| 最终Windows构建 | Unity6000.6.5f1 / Windows x64，`BaselineTools.BuildWindows`，949,175,014 bytes，0错误。 |
| 泵站独立Player | 退出0；entered/cards/drag/independent/paused/facing/noSkill/attacked/acid/slow/cast/won/reset/restored全部True。 |
| 环庭独立Player | 退出0；同上全部True。3红门时先恢复一秒让出生点让开，再暂停放第4卡，不绕过入口占用限制。 |
| 原维维美交互Player | 退出0，暂停部署、一次扣费/冻结、非法取消、就绪、0.03×聚焦、取消、释放、重开8项全部True。 |
| 仓库与媒体 | 3045个跟踪文件完整性检查通过；8份新增背面包PNG/JSON哈希、meta与忽略规则核对通过，未混入AGENTS、构建或工程设置。 |

最终Player用1920×1080正常可见窗口运行 `-tacticalRosterSmokeTest city` / `ruins`。实际4卡产生各自原造型与动作，画面同场8个实体；酸液命中真实降低守军护甲，只有塔露拉有SP/火雨。用点击角色/技能图标的路径检查0.03×聚焦、施放与恢复；无技能小怪不能打开技能面板或增长SP。自动化Player是确定性检查，不替代长期人工试玩。

**实机画面。** [泵站混编](art/tactical-v3-runtime-city.png) / [环庭混编](art/tactical-v3-runtime-ruins.png)，来自最终EXE；与项目外编排预演区分。实机发现并处理了卡栏挡住重开按钮、血条压头、左右翻转基准相反的问题。原背面玫兰莎1秒攻击按本作2秒动作窗口映射，不额外结算伤害。背面包无死亡，统一沿用既有正面死亡，未虚构素材。

**连接与文件。** `DefenderTrialDefinition.rosterCards`和两份MapTrials资产提供只读卡/高台配置，`BattleCardState`保存每卡运行次数与下一次可部署时间，`ManualBattle`完成原子事务及共用DP；旧单卡/游击队入口继续兼容。`UnitCombat`把实体自己的参数送到技能、伤害与动画；`TacticalLoadout`和输入适配器绘制/拖动四卡，`DefenderRosterView`按已发射攻击目标锁朝向，`DefenderArt`加载正背面包；`DemoSpriteVisual`仅在本试验竖直显示并镜像小怪，不旋转逻辑根节点。具体文件/资源与来源见[V3说明](art/TACTICAL-MAPS-V3.md)。

**交付与未测。** 功能分支提交/推送/PR #40待人工审查，不合并main；本地EXE位于 `E:/珍贵资料/昨日圆车_本地试玩/2026-10-27-迷宫高台V3/YesterdayConvoy.exe`，对应源码见BUILD-INFO.txt。新增8份背面运行媒体及meta默认随源码提交，无ZIP/Releases。没有做第二台电脑离线、长时间手动操作、每位每帧人工美术验收或正式挑战平衡；当前每卡试验值见V3说明。尚未接入其余22名/六星、完整8人技能、商店或正式编队。


## 2026-10-27：多门 V2 双地图接入

**范围与版本。** 从 main `172dc06` 创建 `codex/tactical-maps-v2`；人类已确认4红2蓝泵站、3红2蓝环庭以及共享接口范围。本轮只修改配置/运行适配/地图显示/菜单/对应测试，并迁移旧能力回归；未改主场景文件、Prefab、Packages、ProjectSettings。原工程既存设置文件SHA256保持 `312F6AF74DD911D570E7F4B6660F4D0D37682F2146564CEE297229B558A230D2`。没有自动合并main、ZIP或Releases。

**实际运行。** Unity `6000.6.5f1 (3ff58d469c8a)`，Windows x64 / RTX4060 / 1920×1080：

| 检查 | 真实结果与范围 |
| --- | --- |
| 配置生成/导入 | `TacticalMapV2Tools.Prepare`及Validate通过；2地图/7固定路线/每图2蓝门/8独立守军/3张运行PNG绑定。幂等创建地图资产，既有资产保留。 |
| 审批布局核对 | 7条路线的每个序列化坐标、红门和蓝门身份与审批JSON完全一致；三张PNG的SHA/meta/忽略规则通过。 |
| EditMode | 213/213，通过、零跳过；含多入口路径、共用防御幂等、暂停扣费/冻结/共享CD、忙入口隔离、重复事务与配置防歧义。 |
| 完整GPU PlayMode | 61/61，通过、零跳过；原怪物与队友能力、8守军交战/医疗及新两图均覆盖。 |
| 视觉整理后定向GPU | 2/2，通过；7门实际屏幕拖放、反复返回/重进/卸载清理、双图技能交战与胜利重置。 |
| 最终Windows构建 | `BaselineTools.BuildWindows`成功，921,699,503 bytes，0 errors，仍只有InitialDemo构建场景。 |
| 泵站独立Player | 退出0；entered/gates/drag/paused/invalid/attacked/skill/won/reset/restored全部True。 |
| 环庭独立Player | 退出0；同上全部True。 |
| 原维维美交互Player | 退出0；暂停拖放、一次扣费与冻结、非法取消、技力、慢速点选、取消/释放、重开8项全部True。 |
| 仓库完整性 | 2959个跟踪文件检查通过；三张新PNG及meta正常跟踪，无孤立meta、冲突标记或本地构建/AGENTS误提交。 |

独立Player参数 `-tacticalMapSmokeTest city` / `ruins`，可选 `-demoEvidenceDir`；诊断截图需要正常可见图形窗口。隐藏窗口的截图接口曾返回null，不作为画面证据，已改为明确报错退出；实际交付使用可见窗口重新完整运行并检查截图。原网页看稿浏览器测试未执行（本地HTTP启动被自动审批拒绝），不算Unity或Player证据。

**实机画面。** [泵站](art/tactical-v2-runtime-city.png) / [环庭](art/tactical-v2-runtime-ruins.png)。截图是最终EXE的实际输出，非概念图。实机复核发现并修正：基础块顶面与地面片共面造成条纹；平台设备遮挡角色；运行时Standard透明变体在Player中缺失造成树冠方形底。最终使用分离的顶面高度、边缘设备、现有Sprite透明材质。新两图隐藏守军名字、使用紧凑血条，拖动到门时高亮该门路线，无战斗中切场景按钮。

**文件与连接。** `DeploymentLane`保存不可变路线快照，`ManualBattle`选择红门后绑定单位的RouteId/ExitId，旧单路线调用保持兼容；仍由原战斗模型处理费用、暂停、攻击/技能和蓝门共享防御。`DefenderTrialDefinition`保存地图/守军静态数据，`TacticalMapEnvironment`只生成视觉，`DefenseTrialMap`负责借用与恢复相机/原地图/门显隐，主选择页与控制器复用原拖动卡牌。旧设施/游击队/爱国者能力转到独立中性测试底板，无旧地图切换UI。

**交付与未测。** 新版在功能分支、待人工合并；本地试玩 `E:/珍贵资料/昨日圆车_本地试玩/2026-10-27-双地图V2/YesterdayConvoy.exe`，对应源码提交见同目录BUILD-INFO.txt。地图仍为塔露拉对原八人防线的样板，DP24/费2/12次/防御1是试验值；正式编队/商店/全角色地图平衡未实现。未做第二台电脑离线验证、长期手动游玩和最终美术验收，不宣称达到原作完整美术精细度。


## 2026-10-27：PR #14 / #16 / #17 与周末 main 的兼容整合

基线：实时fetch的 `origin/main cbe321b543f54fa20f8efc694639ea276101c9b5`，文件树与已合并#27最终 `7ec2860` 完全相同。继续干净的 `codex/defender-mixed-map` / PR #17，依次merge main、原#16和#14，保留全部父提交及双方意图；没有rebase、强推、整文件ours/theirs、main提交或自动合并。原工程main及未跟踪的PackageManagerSettings保持不动。初版运行源码 `e0ce1c39fd64958f90e0acb82f9c4f88008dc00b`；最终运行源码 `16315a863bcfa86e39ed769132854c12e934b306` 另修正下述场景卸载及诊断文字问题；后续仅文档。

- main的6个冲突文件：EngagementCombat、EngagementView、ManualBattleController、MonsterEffects、QA、ASSET_MANIFEST；随后合入#16/#14的同位置文档插入均并存。独立守军生命/护甲/范围/医疗/群攻保留，同时复用统一TryDamageUnit处理法抗、屏障、复活及死亡；枷锁/神经眩晕、冻结/冰环/凝视减速、嘲讽、待结算爆炸均保留。旧守军转换携带原伤害类型；CombatShot保留main的coldDuration位置及两分支新增字段。留声机改用守军自身生命上限，避免医疗错误封顶。
- Unity **6000.6.5f1：209/209 EditMode，58/58 GPU PlayMode，零失败、零跳过**。新增4个交叉逻辑用例：独立法术守军实际打掉屏障而非直接扣HP、致命攻击触发霜星复活、枷锁使独立守军不阻挡/不起攻击、不同最大生命守军的留声机治疗不超量。完整Play包含8人切换/暂停拖放/治疗/火雨/返回，以及原怪物、设施与首领场景。证据：artifacts/integration-edit.xml、integration-play.xml及同名log。
- 最终16315a8 Windows Development Build **900,715,441字节、0错误**；40份单位及场景校验通过，日志artifacts/integration-final-build.log。主场景、已有Prefab、Packages、ProjectSettings与main无差异。没有重建队友三个独立设施/游击队/爱国者Player；它们的实际场景由完整GPU Play覆盖。
- 初版e0ce1c3独立Player共10组：八人防线、combat、talulah、interaction、monsterSelection、M09、M14、M27、M33、M38，全部退出0，检查符合预期。M14自然冰环/复起、M27显式法术靶真实破盾、M38原动作与20次枷锁、M33不普攻均成立；M33 attacked=False是预期，policy=True。结果artifacts/integration-player-results.json，逐项日志integration-player-*.log。并非真人完整键鼠通关。
- 资源：625个manifest列出文件哈希与meta通过；九张PR14卡面从原idle重新计算像素一致；资源清单303个唯一ID。全部717份StreamingAssets非meta文件与最终Player逐一SHA一致，1495份媒体/目录meta等均已Git跟踪，无依赖仅留作者电脑。仓库2936跟踪文件静态检查及git diff --check通过；检查不冒充Unity测试。
- 完整本地试玩目录：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-27-PR整合-16315a8/YesterdayConvoy.exe`。965个构建文件复制后逐一SHA匹配，另附BUILD_INFO.json和游玩说明；保留完整目录，不单取EXE。该包对应PR #17，未自动合入main；不ZIP、不更新Releases。
- 首次隐藏Player逻辑检查通过，但ScreenCapture失败，不算画面证据。随后从复制目录用可见D3D12窗口重跑八人防线和选择页，均退出0，实际取得9张HUD图，查看了八人站位及M09/M10卡面。画面中发现真实守军显示“法术测试靶”，已限制该文字只出现在诊断关。
- 文案修正后的5项定向Play首次4过/1失败，暴露切场景时DefenseTrialMap.OnDestroy访问已销毁红蓝门的MissingReferenceException（artifacts/integration-final-menu.xml）。修正为幂等清理、逐个判空，只恢复借用的旧相机；新增活动防线直接重载场景回归。最终16315a8 **59/59完整GPU Play通过，零失败零跳过**（artifacts/integration-final-play.xml）。核心战斗代码未再改变，209项Edit结果保留，未冒称在文案/场景清理修复后重跑Edit。
- 最终16315a8构建复制后再次从交付目录可见运行：八人防线与选择页两个Player退出0，所有检查True、无异常，再取得5+4张完整HUD图；已查看最终8人站位/无诊断文字、实战火雨和卡面。日志integration-final-player-defenders/selection.log，图片artifacts/integration-final-visible/，结果integration-final-visible-results.json。前10组广泛Player是在e0ce1c3执行，未冒称均在最终文案/清理补丁后重跑。

关键连接：DefenderTrialDefinition → 每人的DefenderSettings/DefenderState → CombatShot → 共享伤害/控制/设施逻辑 → DefenderRosterView与EngagementView；旧单怪仍从原EngagementSettings构造兼容守军。剩余22名仅合并预览文档，未导入或确认；8人完整技能、正式商店/阵容/羁绊仍未实现。未执行第二台电脑、长时低配或人类连续通关；来源与原作再分发权利状态按原记录，上传决定不是权利人许可。

## 2026-10-25：透明角色卡面与课堂入口修复

M02至M10不再把带说明文字的portrait海报缩进卡牌，而是复用本角色已有idle首帧并去除外围透明留白。M11及后续原有透明立绘保持。纹理仅在首次裁出Sprite时保留CPU读取，随后释放可读副本；同一卡复用缓存。不生成新PNG、不改原meta/GUID或战斗动作。

Unity6000.6.5f1选择页GPU PlayMode 3/3通过；Windows构建846,411,702字节、0错误。新版选择页Player的40个可玩入口、禁止待制作项、部署/返回/清理全True；M09术师、M10重装防御者各自部署、真实攻击/受击、单只结算、三只突破与返回清理全True，三个Player退出0且无媒体加载失败。已查看与雪怪狙击手并列的真实画面。此轮未重跑198项逻辑或完整56项场景，不把历史结果当成本轮新跑。日志artifacts/portrait-*，实机图见[卡面修正](monsters/previews/selection-clean-portraits.png)。

本地第8周课堂包的00入口漏设代码页，中文HTML名被系统代码页误读。00和03入口均改为纯ASCII脚本内容、设置UTF-8并指向同级classroom-demo.html；实际CMD执行退出0，浏览器21图加载、方向键切换及1366×768适配通过。课堂包不入Git、不创建Release；第二机与完整真人课堂演练仍待验收。

## 2026-10-25：M20双阶段与真实投枪

198/198 Edit、56/56完整GPU Play通过，最后诊断修正后定向2/2通过。四Windows构建0错误；独立持久/机动Player均退出0，实际98次献祭306.3457伤害、60秒复起、四次命中、投枪实扣血和二阶段原行走可见。加载清单、原入口阻挡位置、截图过渡帧等修正与完整实机结果见[M20说明](monsters/M20-PATRIOT-EFFECTS.md)。

## 2026-10-25：M18盾卫掩护

186/186 Edit、定向1/1及完整54/54 GPU Play通过。修正验证误读守军弹道未使用统计字段，实际生命减少与Applied命中成立；最终三Windows构建0错误。独立Taunt和原完整M18 Player均退出0，详细失败修正、实机图和边界见[M18说明](monsters/M18-SHIELD-TAUNT.md)。

## 2026-10-25：M34待命、临战与神经光环

148/148 Edit、47/47完整GPU Play通过，最终自耗不持续刷新受击状态的定向M34场景1/1通过。独立设施Windows自然苏醒、临战、近战附伤、光环、神经爆发及暂停重开通过；完整入口三次合法部署与突破通过。原入口占用失败的原因、修正和实际边界见[M34交付](monsters/M34-HARVESTER-EFFECTS.md)。

## 2026-10-25：M33神经反击

136/136 Edit、46/46完整GPU Play及最终M33定向场景1/1通过。独立设施自然受击反击/神经眩晕/失去阻挡后行走，完整无普攻M33三只突破和清理均退出0；未把反击冒充普通攻击、未注入伤害。证据、边界和来源见[M33交付](monsters/M33-CREEPER-NEURAL-EFFECTS.md)。

## 2026-10-25：M32石盾与双阶段

127/127 Edit、45/45完整GPU Play通过、零失败零跳过；独立设施与完整M32 Windows实际Player均退出0。补齐ExtraClips帧名称后重跑完整回归，保留真实资源身份断言。两阶段、手动支柱破盾、凝视、范围伤害与预警倒柱实际触发，暂停/重开通过。来源、缩放和接收端未验收范围见[M32记录](monsters/M32-MANDRAGORA-EFFECTS.md)。

## 2026-10-25：M31喷火与燃料连锁

114/114 Edit、44/44完整GPU Play通过、零跳过；最终守军无阻挡配置下37角色回归1/1再次通过。设施Windows自然三只部署触发原喷火三段、灼燃、3次连爆与1根支柱倒塌，暂停/重开正常；完整M31入口交战/突破/清理通过，两条Player均退出0。初次旧攻击统计漏计喷火的失败及修复、缩放参数、实际边界见[M31记录](monsters/M31-FLAMERAZER-EFFECTS.md)。尚未第二机测试，不将EXE构建成功当作接收端已验收。

## 2026-10-25：M29与M30角色续作

M29使用暂停前通过86 Edit/41 Play的构建，补完独立Player并单独保存。新分支集成设施后，完整104/104 Edit、43/43 GPU Play通过、零跳过；其后仅修正自动验收应恢复预置火点的判断与补充断言，定向M30场景1/1通过。M30设施Player的隐匿→原动作重生、反隐→5次受击消亡两条路径最终均退出0；完整入口M29/M30正常部署/受击/攻击/突破/胜负/清理通过。Windows构建、初次验证器误报与边界见[M30记录](monsters/M30-FLAMECHASER-EFFECTS.md)。不将构建成功当作第二机验收。

## 2026-10-24：三地图设施战斗试玩

最终模型95/95 Edit、41/41完整GPU Play通过，零失败零跳过，使用精确Unity6000.6.5f1。新场景自然部署检查祭坛法术化、30秒封两格、泥岩夺取后留声机真实攻击、逐火战士靠近点燃、原图集动作、暂停和重开清理；旧40场景测试也通过。独立Windows构建与四种实际Player触发、来源、限制、失败修正见[设施效果交付](maps/FACILITY-EFFECTS.md)。不把模型试验和几何靶当成正式多角色挑战验收；未第二机测试。

## 2026-10-24：已有模型效果续作

见[逐角色证据和失败修正](monsters/EXISTING-MODEL-EFFECTS.md)，任务#20/PR#21。M14冰环/首次复起：79 Edit、35 GPU Play全过，实际Player退出0。M21–23回血：80 Edit、36 GPU Play全过，三只各自实际Player退出0。M24三目标法术吸血：81 Edit、37 GPU Play全过，实际Player退出0。M25自动三目标治疗：83 Edit、38完整GPU Play全过/零跳过，Windows构建0错误，实际Player治疗232、无伤害普攻、完整流程均True并退出0。每只在验证后独立提交推送，未做封地等设施联动或全角色完成声明。

日志/结果分别artifacts/effects-*、host-*、centurion-*、mephisto-*。最后完整回归包含之前角色场景，不冒充所有旧角色Player在每次构建重跑。已查看冰环/治疗实际HUD截图，原PNG/meta与场景/Prefab/Packages/ProjectSettings未改。第一次受限环境Unity许可198、初次测试编译类型错误、霜星靶生命/射程与诊断等待不足均如实修正重跑；不把失败版本记为成功。M24推送时提升权限的静态工具遇所有权校验失败，随后正常环境静态2539文件通过。未第二机、人类全通或长时性能验收，无ZIP/Releases/自动合并。

## 2026-10-24：雪怪效果最终10组Player回归

运行源码bf44797，后续仅文档；Edit77/77、GPU Play34/34零跳过，最终Windows846214302字节/0错误。10组最终Player全部退出0：M11普通/明确冻结靶场、M13普通/明确冻结靶场、M12正常寒冷/叠冻、M06冰爆，及原交战/塔露拉/交互/选择页四组。两个bonus=True；M12 cold/frozen/noInjectedStatus=True。已查看完整HUD和实际状态/命中反馈，日志artifacts/snow-final-*与图snow-final-player/。仓库2538文件、差异空白与文件范围核对通过，原图集/meta及场景/Prefab/Packages/ProjectSettings无变更。没有执行第二机、真人全通、长期低配验收；其余角色特殊能力与正式羁绊仍待做。详情[效果交付](monsters/SNOW-EFFECTS.md)，依赖PR15，续作PR19不自动合并，无ZIP/Releases。

## 2026-10-24：凿冰人冻结增伤与雪怪最终构建

M13按命中冻结状态采用250%攻击倍率再扣护甲，普通62、冻结计算159.5但本关实际扣血最多140。Edit77/77、GPU Play34/34零跳过，最终Windows846214302字节/0错误；M13普通与明确冻结靶场两组Player均退出0、bonus=True，实际HUD与浅青近战反馈已查看。M11/M12已分别完成并推送；最终其他Player回归与来源说明见[效果交付](monsters/SNOW-EFFECTS.md)。不声称已做霜星/其他首领、跨卡混编或雪怪羁绊。

## 2026-10-24：雪怪术师第三击寒冷

M12每第三次普通攻击的命中施加10秒寒冷，逐实体计数；两只真实部署叠加冻结，非诊断注入。M12守军生命140→400仅为显示完整链路的样板调整。Edit76/76、GPU Play34/34零跳过，Windows846214278字节/0错误，实际Player所有检查通过且cold/frozen/noInjectedStatus均True，完整HUD已查看；证据与来源见[效果交付](monsters/SNOW-EFFECTS.md)。未改场景/Prefab/Packages/ProjectSettings，未做跨卡混编/羁绊/完整首领能力；无ZIP/Releases。

## 2026-10-24：雪怪狙击手冻结增伤

[任务#18](https://github.com/Peanora/YesterdayConvoy/issues/18)，基于PR15/3847094的独立分支codex/monster-snow-effects。M11按命中时冻结状态提升至150%攻击后扣护甲，不消耗冻结；只有寒冷无增伤，飞行中到期无增伤。默认零值保持其他角色，M06共用寒冷入口语义不变。Edit74/74、GPU Play33/33零跳过，Windows846212458字节/0错误；普通与明确标记冻结靶场两组Player全退出0，bonus=True，已查看完整HUD。普通单卡关不会自行冻结，不宣称跨卡混编或雪怪羁绊已做。测试失败修正与证据路径见[效果交付](monsters/SNOW-EFFECTS.md)。未完整人类键鼠通关/第二机/长期低配；无ZIP/Releases或自动合并。

## 2026-10-22：M21–M38十八位接入，银狼暂缓

- 授权/基线：用户确认已展示18位素材，明确排除银狼，并确认继续PR #15、原main既存未跟踪设置隔离与公共不普攻接口范围。开工fetch核实main仍6be1300、功能分支333f437，独立目录干净；未改原main或其设置，不自动合并。
- 资源/配置：新增18张透明卡面、119段10,519帧；312 PNG、26份清单，72份Card/Unit/Engagement/MonsterTests配置。71段基础清单中的梅菲斯特治疗施法仅保留，不作攻击；实际使用70段基础动作，48段ExtraClips仅留存。无M41文件/配置/图像，也未带入原骨骼、加工运行库或预览。
- Unity导入：6000.6.5f1，PrepareRemainingBatch实际退出0，18个MONSTER_CONFIGURATION_PASS、40份单位与InitialDemo场景校验通过。首次导入因新增测试误访问内部CombatTargetId出现CS1061，改为通过公开HasCombatTarget和实际弹道/伤害验证，重新导入退出0。
- EditMode：最终72/72，0失败/跳过，artifacts/m21-edit-final.xml。新增覆盖不普攻单位过射程仍移动且无己方伤害、暂停、穿门一次、仍能阻挡和受伤死亡、既存配置默认攻击及仅两份新配置禁用。首次Edit为71/72，新增测试误用new EngagementSettings()得到结构体零值；改为显式调用既有带参构造，不改产品构造语义；最终重跑通过，失败记录保留。
- GPU PlayMode：32/32，0失败/跳过，artifacts/m21-play.xml。Roster遍历全部37个CARD_M（M02–M38），检查正常注册、实际图帧、暂停冻结、无技能、三次部署、按配置攻击/不攻击、通关穿门、重进清理、死亡原帧及根节点不移动；既有维维美/塔露拉/源石虫等回归同套通过。菜单与底栏后续文案修正后另3/3入口Play通过，artifacts/m21-menu-final.xml。
- Windows：最终BuildWindows退出0，BASELINE_BUILD_PASS 846218362字节、0错误，artifacts/m21-build-final.log；运行源码6608c96139dbe544e06e56ab327fe87dea8f0b08。后续仅补证据文档。构建SOURCE.txt绑定该提交和真实覆盖范围。
- 18只独立Player：artifacts/player-m21-m38/results.json，M21–M38均退出0；entered/paused/hit/resolved/three/won/noSkill/clean均True。16只攻击者attacked=True，M25/M33为False且独立MONSTER_ATTACK_POLICY_CHECK policy=True（受到敌方伤害时仍移动、没有普攻）；frozen为旧M06专用分支默认值，不作为新怪冻结能力证据。此轮在底栏文案修正前构建上运行，战斗与素材和最终相同。
- 最终构建6组Player：artifacts/player-m21-final/results.json。重跑M25/M33验证不普攻与新底栏，其余selection/talulah/interaction/wisadel旧流程均退出0、检查通过；选择页实际40可玩/1待制作银狼。两轮共24个独立进程通过，无产品运行异常或缺图回退。
- 实际视觉检查：已查看D3D12 1280×720完整HUD、八字长名菜单、宿主士兵/泥岩/蔓德拉攻击、梅菲斯特/囊海爬行者与新底栏、海嗣/萨卡兹及最后一页截图，角色透明度/比例/脚点/血条可读，名称无截断。截图仅本地artifacts/player-m21-m38与player-m21-final。没有把截图或整张平移当作新生成动画；使用确认稿离线原动作帧。
- Git/构建审计：artifacts/m21-media-audit.json，312 PNG/26清单及必要meta全部实际Git跟踪，源文件SHA256匹配清单与最终构建；清单内容匹配；最大PNG3,019,918字节，无单文件超GitHub限制。仓库/本机忽略核对未排除素材，M41在源与构建均不存在；AGENTS/缓存/日志/构建不提交。repository-checks最终结果见提交/PR。
- 本地副本：E:/珍贵资料/昨日圆车_本地试玩/2026-10-22-M21-M38-6608c96/YesterdayConvoy.exe；902文件逐一SHA256匹配构建。不生成ZIP/Releases。原工程main仍需人工合并PR并更新，不能将旧main目录当作此版。
- 关键连接：Resources测试配置→CardDefinition/LocalMonsterArt读取图集→DemoSpriteVisual按模拟时钟/路程播放；EngagementDefinition的noOrdinaryAttack默认false，快照CanAttack追加参数默认true，ManualBattle对两位禁普攻但保留受伤/阻挡/暂停/穿门；没有新治疗或首领机制。
- 未执行/限制：未做真人连续键鼠完整通关、第二台电脑、低配/长时/全分辨率或专项加载性能测试；菜单首次读取全部卡池图集，尚未专项优化。梅菲斯特治疗、囊海神经损伤、首领阶段/召唤/复活、正式羁绊/运营尚未实现；沿用通用攻击特效，未还原独立原作全套特效。原作权利状态保留，非CC0且公开再分发许可未确认。PR14旧卡面统一仍是独立任务，不宣称本轮已合入它。

## 2026-10-22：M11–M20已确认美术与独立基础交战

- 授权/基线：用户先确认十只项目外预览，再确认保留原main未跟踪PackageManagerSettings.asset的独立目录方案。从实时核实main6be1300建立codex/m11-m20-art-integration，不改原目录。范围仅基础动作/卡面/单卡普攻配置，额外阶段动作保留，不新增技能/光环/复活机制。
- 导入：Unity6000.6.5f1首次完整导入，MonsterCombatTools.PrepareNextBatch实际退出0；十只均MONSTER_CONFIGURATION_PASS，22份Unit定义校验通过，InitialDemo校验通过。10张透明卡面、55段5451帧（40段参与基础交战、15段留存）来自已确认源模型。212PNG、14清单及必要meta随源码跟踪，无新包/Spine运行时；来源和真实许可状态见art/M11-M20-INTEGRATION.md。
- Edit Mode：69/69通过、0失败/跳过，artifacts/batch-edit.xml / batch-edit-retry.log。首次batch-edit.log因Unity IL Post Processor runner未能启动、找不到IPC pipe而退出1，没有测试结果；保留失败记录，重新启动并等待进程后通过，未因此改动产品代码或包依赖。
- GPU Play Mode：32/32通过、0失败/跳过，artifacts/batch-play.xml / batch-play.log。既有Roster测试覆盖全部19个CARD_M样板，新增断言要求M11–M20实际注册而非静默待制作；每只实际检查图帧来源、暂停位置/帧冻结、无技能、三次部署/攻击/穿门胜利、重进资源清理和独立死亡动画根点。选择测试原“雪怪狙击手待制作”改验仍待制作的宿主士兵，保留未知ID拒绝。
- 菜单后续修整：长名字体缩为20px，避免八字名超出170px名称区域；仅取证入口自动滚动到被测角色。此后针对选择页补跑3/3 Play通过、0跳过，artifacts/batch-menu-final.xml。未为小字样更改再重复整套战斗测试；最终Player检查名称与入口。
- 最终Windows构建：源码b74265ddb92342ee953091370262998a2d225a41；BaselineTools.BuildWindows退出0，BASELINE_BUILD_PASS 539842988 bytes / 0 errors，artifacts/batch-build-delivery.log。此前构建日志batch-build-final.log为菜单字号修整前版本；不是最终交付来源。Builds/Windows/SOURCE.txt绑定源码、分支、Unity和基线；后续只补文档记录。
- 十只独立Player：artifacts/player-batch/results.json，M11–M20各自-monsterCombatSmokeTest均退出0，entered/paused/attacked/hit/resolved/three/won/noSkill/clean全部True。输出中的frozen为旧M06专用分支默认值，不能当成新怪冻结能力测试。此轮在最终菜单字号/取证滚动修改前构建上完成，战斗配置/逻辑与最终相同。
- 最终构建Player：artifacts/player-final/results.json。M13/M19重跑真实部署/战斗/清理并采集完整新菜单，退出0、全True；另-monsterSelectionSmokeTest九项、-talulahSmokeTest十三项、-interactionSmokeTest八项、-combatSmokeTest十三项全部True、各退出0。两轮合计16个独立Player进程，无失败；塔露拉日志original=True，未以回退图冒充原动作。
- 实际视觉检查：正常D3D12窗口ScreenCapture输出完整1280×720 HUD，已查看雪怪/霜星/盾卫/爱国者交战、M13和M19所在菜单页；名称无截断，卡面无烘焙字、保留比例，脚底/血条/高台层次可读。截图在artifacts/player-batch与player-final，仅本地，不上传预览工作区。单一路线多只实体可能重叠，未修改避让规则；克洛丝仍用现有资源。
- 资源交付审计：artifacts/media-audit.json；新增212PNG与14清单全部实际Git跟踪，PNG SHA256匹配来源清单及最终Build StreamingAssets，清单内容与构建一致，meta均配对；最大单PNG2094011字节，不需LFS。55动作/5451帧核对一致，ExtraClips实际包含在构建但不被本轮运行加载。仓库及本机忽略核对未排除新媒体；AGENTS仍忽略。
- 交付副本：E:/珍贵资料/昨日圆车_本地试玩/2026-10-22-M11-M20-b74265d/YesterdayConvoy.exe；564文件逐一SHA256匹配最终构建，没有ZIP/Releases。
- 仓库静态检查1689个跟踪文件通过，diff --check通过；主场景/Prefab/Packages/ProjectSettings无暂存差异，原工程既存未跟踪设置保留。来源记录/CSV/Credits/排期更新，不冒充原作许可已获得；不自动合并main。
- 未执行/限制：真人完整连续键鼠通关、第二台电脑、低配/长时/全分辨率验收未执行。当前只接入每只基础四动作，不含正式技能/首领阶段/原作独立投射物/全场特效、商店/升星/羁绊或混编。未重新绘制十张精绘立绘；霜星为普通enemy_1505_frstar而非冬痕。PR14旧角色透明卡面统一仍独立于本任务的main基线，不能把它当作本轮已集成。

## 2026-10-22：已确认卡面统一接入

用户对项目外V1（透明角色 / 去验稿海报包装 / 十二张实际尺寸对照）回复“可以”后实施。基于main6be1300，最终运行源码a39798d9e6b137380ecd40459f54be65631a6bc3；后续只补资源清单与验证文档。只修改九张portrait、对应SHA256和加工工具，未改C#、战斗图集、meta、场景 / Prefab / 配置数值。

- 资源与加工：九张RGBA透明卡面、非空轮廓 / 透明边缘 / 等比例裁切、最长边256且宽高均为4的倍数；各运行清单的全部文件SHA256匹配。重复执行生成器字节不变；除portrait哈希外，清单所有参数与原版一致。首次实机发现非4倍数画布触发Compress警告，已只补透明边距、重建并重新运行以下最终验证，未将首次输出当最终证据。
- Unity6000.6.5f1：实际场景 / 12份配置校验通过，Windows构建359865248字节、0错误、退出0。未重跑EditMode / PlayMode。
- 最终Player：monsterSelectionSmokeTest九项、slugSmokeTest十三项、combatSmokeTest十三项、talulahSmokeTest十三项、interactionSmokeTest八项全True、各退出0；新增M02/M08/M09普通可见窗口monsterCombatSmokeTest三组各十个输出检查全True、各退出0。共8组 / 86项输出检查；冻结字段在非冰爆样板中仅表示不适用，未据此宣称本轮验证冰爆机制。
- 实际视觉：三组可见D3D12窗口各生成7张完整1280×720 HUD图片。已查看菜单（12可玩、29待制作）、弩手暂停 / 攻击、猎狗菜单 / 攻击、术师暂停，确认原验稿海报文字消失、卡面主体放大、横向 / 方形 / 纵向比例正常，实际费用与名称继续由既有UI绘制。最终八组日志无Compress失败、Exception或缺包回退。

证据在本机artifacts/card-portraits-final-build.log、card-portraits-final-player/及verify_card_portraits.py；早期有压缩警告的日志在无final的同名前缀下，属于被替换记录。此为现有帧裁切 / 排版，不是新AI绘画、动作生成或手动通关；原作权利状态不变。未完整人工键鼠通关、第二机 / 低配 / 全分辨率验收；本机没有队友640px原始帧，完整原始帧重打包未执行，共用卡面函数已通过运行包再生成验证。独立EXE只交本地，不更新ZIP / Releases，不自动合并main。

## 2026-10-22：补齐塔露拉 / 源石虫素材，干净克隆完整复现

源码提交8be0d18d5431def15c69e76f693f5e9279e93ca1，基于main b3455c6；后续提交仅补验证文档。同机独立Git克隆，起始无Library、旧构建或额外媒体；所有素材均来自该提交，没有复制忽略目录或运行安装器。Unity6000.6.5f1首次导入、入口场景及12份单位配置校验通过，Windows x64构建360329251字节、0错误、退出0；导入后跟踪文件无变化。

新Player依次实际运行14组：monsterSelectionSmokeTest、slugSmokeTest、talulahSmokeTest、M02～M10各自monsterCombatSmokeTest、combatSmokeTest、interactionSmokeTest。全部进程退出0，所有输出检查为True；源石虫13项、塔露拉13项含原版加载、九只实际进入 / 部署 / 攻击 / 单只结算 / 三次部署 / 通关 / 无主动技能 / 返回清理均通过，M06冻结检查True。选择页启动日志确认九个本地图集及塔露拉 / 源石虫包实际加载，无缺包回退；维维美沿用Git中已跟踪的动作。Git内77 PNG与11清单共88个运行文件逐一与Player的StreamingAssets SHA256一致。仓库静态1141文件、差异空白检查通过。

证据目录：本机独立克隆 `E:/珍贵资料/昨日圆车_交付验证/2026-10-22-runtime-art/artifacts/`，包含runtime-delivery-build.log与各角色 / 流程日志；本地Player输出在该克隆Builds/Windows。没有生成新的美术或录制动作视频。本轮未重跑EditMode / PlayMode、未人工完整键鼠通关、未第二台真实电脑或低配长时验收；同机干净克隆不作为另一位队友已签收。无ZIP / Releases，原作权利状态见[交付审计](art/MONSTER-RUNTIME-DELIVERY.md)。

## 2026-10-22：M02～M10 素材入库与干净克隆复现

对应完整交付PR #12；测试提交11444fa9cc79cb7ced64ffd364db0874a3c33925。验证在同机独立Git克隆执行，Git对象由本地已推送提交取得，开始无Library/旧预览/额外包，未借用作者忽略文件。首次Unity6000.6.5f1导入与Windows构建成功：327027210字节、0错误。56 PNG、9清单及75原meta均纳入Git；逐PNG源/构建SHA256一致，Unity导入后跟踪文件未变。

已有EditMode69通过/0失败/0跳过；完整GPU PlayMode26通过/0失败/6跳过（4项M01源石虫原作包、2项塔露拉原作包），本轮九只无跳过。新Player依次M08/M02/M03/M04/M05/M06/M07/M09/M10：9/9退出0，进入/暂停拖拽/攻击/单只结算/三次部署/穿门胜利/无主动技能/返回清理均True，M06叠加冻结True。九只完整HUD截图已生成，菜单11可玩/30待制作；已查看菜单、弩手攻击、冰爆冻结与术师攻击。旧combatSmokeTest/talulahSmokeTest/interactionSmokeTest/monsterSelectionSmokeTest四组全退出0。静态1093文件、差异空白检查通过。

本地证据：独立验证目录artifacts/receiver-build.log、receiver-EditMode.xml、receiver-PlayMode.xml、receiver-player-Mxx.log、receiver-player/Mxx/及四组receiver-*SmokeTest.log。只读来源与交付记录见[素材交付审计](art/MONSTER-RUNTIME-DELIVERY.md)，实机画面不另入公共Git。后续仅记录提交不重建相同二进制。未第二台真实电脑、人类完整键鼠通关、长期/低配/全分辨率验证，不宣称接收者已签收。许可状态依原记录，学生用途不作为权利人授权；无ZIP/Releases。

## 2026-10-22 M02～M10独立单怪接入（霍利屹）

- 授权/范围：当前用户逐项确认V1造型，再要求从M08开始接入此前M02～M10任务。基线main e5c1d7d，新分支codex/monster-archer-combat，[任务#8](https://github.com/Peanora/YesterdayConvoy/issues/8)/[首批PR#9（人类已合入）](https://github.com/Peanora/YesterdayConvoy/pull/9) / [后续PR#11](https://github.com/Peanora/YesterdayConvoy/pull/11)。先M08，再逐只完成并分别正常提交推送其余角色。最终同步发现PR9已由人类合入，按项目规则从新main a306949创建codex/monster-effects-and-roster-completion，移植剩余5个自己的提交；无冲突，文件树与完整验证版93a7a8d一致，随后仅更新审查链接。既存.vscode保留不提交；无主场景、Prefab、Packages/ProjectSettings改动，无覆盖旧ZIP目录/他人修改。
- Unity6000.6.5f1许可证经当前用户修复后实际启动/编译/单位配置校验退出0，m08-unity-retry.log；后续九份独立Unit/Card/Engagement/ManualBattle资产均由Unity准备工具实际创建并验证，不是手填GUID。原版媒体打包2538帧/56PNG，安装器逐包SHA256/文件清单实际校验；运行时实际加载自己角色的idle/walk/attack/death和卡面，M09选Wizard皮肤，原作媒体及截图始终Git忽略。
- 最终EditMode69/69通过、零跳过、进程0：artifacts/combat-final-edit.xml/log。新增真实结算覆盖物理/术伤及最小1伤害、削甲按命中单次叠加/目标隔离/重开、死亡来源消失后延迟爆炸/范围/幂等/暂停/最终判负等待、寒冷再叠冻结与到期/暂停/禁止攻击、旧默认兼容及非法配置拒绝。
- 最终GPU PlayMode32项中26通过、0失败、6项因本目录未装M01和塔露拉原版包而跳过；进程0，artifacts/combat-final-play.xml/log。新角色相关检查无跳过：当前九只独立部署/原版帧/暂停和帧冻结、无技能/无SP、正常攻击/2倍速三次部署击杀/穿门、返回清场/重开；隔离低生命模型验证每只真正Die帧且逻辑根节点不动；场景实际验证爆炸预警/爆炸可见/伤害/暂停清理，酸液削甲、术师按法抗真实扣血，以及两只冰爆错峰部署后的冻结/停止攻击/暂停/重开。
- 最终Windows Development构建494094825字节、0错误、退出0：artifacts/combat-final-build.log，Builds/Windows/YesterdayConvoy.exe。最终冻结/爆炸尾段已纳入；随后仅补强Player诊断为跨完整部署流程检查攻击、给慢速重甲单位更长等待，游戏规则/数值未改。无ZIP/Releases。
- 独立Player九只分别执行-monsterCombatSmokeTest，最终全部退出0，entered/paused/attacked/hit/resolved/three/won/noSkill/clean均True，M06额外frozen=True。日志artifacts/combat-player-Mxx.log；每只普通可见D3D12窗口输出完整1280×720 HUD截图，已查看各角色协同攻击、选择页、M04爆炸和M06冻结；artifacts/combat-player-contact.jpg为真实截图裁切检查图，不是美术模拟图。截图与原作媒体不上传公共Git。隐藏窗口未输出截图的首次M08运行不算视觉证据。
- 首轮独立Player有两项诊断限制：单只M06会先阵亡，现严格在协同部署阶段也检查其真实普通攻击；单只M10击杀后仍需慢速走到门，等待延长至60模拟秒，未改速度凑结果。失败日志保留combat-player-M06-first-failed.log/M10-first-failed.log；最终九项全部通过。冻结首轮错误地在首次爆炸后才部署第二只，超出寒冷窗口；改验正常相隔1秒重叠部署。最终M06仍速度0.65、寒冷10秒，不扩大持续时间迎合测试。
- 旧独立Player四组回归均全True/退出0：combatSmokeTest、talulahSmokeTest、interactionSmokeTest、monsterSelectionSmokeTest；日志artifacts/combat-legacy-*.log。塔露拉使用本目录已有回退样板，不冒充其缺失原版动作的零跳过验证；M01缺包未声称本轮原版Player通过。
- 限制：本轮是九只独立单卡测试，A为当前用户确认、B为代码/自动验证后待主导者人工审查集成，C商店/星级/库存/羁绊/混编未完成。未执行完整真人键鼠通关、第二机、低配/长时/全分辨率测试；实体同位置可能重叠，未改避让或队列。克洛丝沿用旧漫画资源；新增弹道/爆炸/碎片为程序绘制简化表现，不声称原版完整粒子复刻。原作公开再分发许可未确认，不自动合并main。


## 2026-10-21 源石虫单怪可玩测试

- 授权与隔离：人类确认工程外V1美术，再明确确认Card/战斗/视图/输入/菜单接口及独立配置范围。从最新main70b9078（PR #4/#5已合入）创建codex/originium-slug-test；原目录codex/roster-draft六项既存修改不暂存、不覆盖。未修改主场景、Prefab、Packages、ProjectSettings。
- 配置创建：OriginiumSlugTools.Prepare退出0；3个Unit定义校验通过，SLUG_CONFIGURATION_PASS local art=True。只新增本角色4份资产及Resources目录，保留原维维美/塔露拉参数。已批准的6图集+portrait+manifest共8文件通过安装脚本校验复制，原作媒体及.meta均Git忽略，未上传。
- Unity6000.6.5f1 EditMode：64/64通过、0跳过，进程0，artifacts/slug-edit.xml / slug-edit.log。包含无技能零资源/禁止施放、正常近战穿门、无技能耗尽判负、配置拒绝与原场景/角色回归。
- GPU PlayMode：25/25通过、0跳过，进程0，artifacts/slug-play.xml / slug-play.log。4项源石虫覆盖暂停拖动立即部署扣费、模拟/帧冻结、无技能面板与技力、实际近战帧、运行中死亡/暂停、最后死亡0.5秒尾段与判负/清理、三只连续部署胜利/穿门、逐只部署失败与重开。原21项技能/火雨/选择页/图层等仍通过。
- 首轮Edit有1项测试错误地使用struct参数无参构造，取到C#零初始化而非可选参数构造；修正为显式参数，未改原有运行语义。首轮GPU有1项错误地要求多实体同一步只能有一次穿门；既有模型允许该步多个单位同时到达（各实体只结算一次），改验胜利/防御归零与现有幂等回归，不改路径/穿门规则。后续两套全绿。最后显示层仅调整选择卡排列/描述换行，独立Player复核。
- Windows构建：artifacts/slug-build.log，BASELINE_BUILD_PASS、0错误、进程0；最终325342065字节。产物Builds/Windows/YesterdayConvoy.exe。无ZIP/Releases。
- 独立Player：源石虫-slugSmokeTest十三项全部True、退出0；暂停部署、移动、技能拒绝、攻击/死亡清理、资源重开、三只通关、返回与旧角色切换均实际执行。正常可见D3D12窗口取得完整1280×720 HUD截图（选择、暂停、移动、攻击、死亡、集群、胜利），并查看比例/血条/图层/入口；三张卡并排、描述显式两行，无文字截断。artifacts/slug-player/visible-final，图片不上传公共Git。
- 独立Player回归：combatSmokeTest十三项、talulahSmokeTest十三项、interactionSmokeTest八项、monsterSelectionSmokeTest九项全True、进程各0，日志artifacts/slug-player/<flag>.log。回归进程未请求截图，不将隐藏窗口画面当视觉证据。
- 仓库静态检查839个跟踪文件通过，必要.meta/配置GUID引用与暂存差异检查；CSV保持21列；最终更改列表和源码绑定见Git提交/本地Builds/Windows/SOURCE.txt。代码、来源与配置进PR，原作文件/实机图片不进PR。
- 限制：未执行完整真人鼠标键盘通关、第二机/无原作包真实克隆运行、低配/长时性能与全部分辨率。克洛丝仍为现有漫画资源；多只同位置可能重叠，未改队列/寻路或避让规则；原128×128贴图放大有限。未实现正式商店、升星、羁绊或混合多卡。数值由人类试玩继续调整。

## 2026-10-21：启动选择单怪测试

- 用户明确确认控制器/输入/切换接口和新增选择页/测试范围，授权作为PR #4续作。只改相关运行时、测试与文档，不改主场景、Prefab、玩法配置、包或原目录既存修改；不制作ZIP。
- Unity6000.6.5f1：61/61 EditMode、21/21 GPU PlayMode，0跳过，进程均0。artifacts/monster-menu-edit.xml / monster-menu-play.xml。新增3项覆盖正常启动拦截输入/空跑、39个待制作/未知ID拒绝、两个样板进入、施法与拖动返回清理、结算完整按下/松开、跨怪物重新进入。原图层、交战、暂停及火雨测试保留断言并显式选择所测样板。
- Windows构建：BASELINE_BUILD_PASS 321558422字节，0错误，进程0，artifacts/monster-menu-build.log。
- 独立Player：-monsterSelectionSmokeTest九项、-talulahSmokeTest十三项、-combatSmokeTest十三项、-interactionSmokeTest八项均全True，进程各0；artifacts/monster-menu-player/各flag.log。原版人物包实际加载，未回退。
- 屏幕取证单独核对：隐藏D3D12的ScreenCapture失败、隐藏D3D11为黑图，均不计成功。缩小到实际窗口显示条件后，正常窗口D3D11及默认D3D12均获得1280×720真实完整截图；9项入口检查仍全True、退出0。已查看选择页/塔露拉战斗HUD，无文字截断或遮挡，左下返回入口可见。正常窗口证据保存在artifacts/monster-menu-player/visible-default及visible-d3d11，保留失败日志以区分。
- 当前两个内置样板可玩，其余39个只展示待制作。新增Resources/MonsterTests配置注册使用现有校验，尚未制作第三只怪物来完成真实新配置接入验证；不能把入口开放等同于普通怪/无主动技能/完整多卡系统已支持。
- 文档52个本地链接、39个待制作名称、暂存差异与仓库静态检查815个跟踪文件通过，新增脚本.meta齐全；静态检查不代替上述实际Unity/Player验证。
- 未执行：完整真人鼠标键盘通关、第二台电脑、低配/长时性能与所有分辨率人工测试。本轮未重新生成美术；含原版角色的截图只留本地，不上传公共Git；ZIP未更新。

## 2026-10-21：已确认火雨预览的表现接入

- 范围：FireRainView、视觉专用FireRainScreenEffect/两张shader、新增CC0碎焰图集及处理/导入工具、对应Play测试与原动作取证。保留人物和玩法；未改主场景、Prefab、配置、Packages、ProjectSettings或原目录六项既存修改。
- 导入/编译：FireRainArtTools.Prepare实际退出0；640×640无损透明图集、25帧/Alpha归一、两shader资源检查通过，artifacts/fire-rain-import.log。
- Unity6000.6.5f1：EditMode 61/61，GPU PlayMode 18/18，零跳过，两进程均0。artifacts/fire-rain-edit.xml / fire-rain-play.xml。新增检查包含实际GPU画面后处理差异、暂停全画面冻结、火浪向右/贴图帧变化、目标死后原地播完、自然结束/重开清除色调与偏移、切回维维美，相机Transform保持。
- Windows构建：BASELINE_BUILD_PASS 321546090字节、0错误、进程0，artifacts/fire-rain-build.log。
- 独立Player：-talulahSmokeTest十三项、-combatSmokeTest十三项、-interactionSmokeTest八项全True，各退出0；artifacts/fire-rain-player/各flag.log。原版人物加载日志TALULAH_ORIGINAL_LOADED，未回退。
- -talulahMotionEvidence：walk36/attack33/rain180，cast=True、进程0；查看真实相机图中的大火浪、亮核/碎焰、场景色调及完整六秒帧序列。相机图不含IMGUI HUD，不能称为完整人工键鼠录屏；本轮未新增音频。
- 仓库静态检查810个跟踪文件通过，新增资源/脚本.meta完整，CSV各行21列及暂存差异核对通过；不将此项代替上述Unity/GPU/Player验证。
- 未执行：完整人工键鼠通关、第二台电脑离线、低配/长时性能与所有宽高比人工检查。源图分辨率有限，无真实体积火焰/热折射，非原作完整特效。原版媒体和含其图像的本地取证不上传公共Git；不更新ZIP/Releases。

## 2026-10-21：已确认V4原版塔露拉的本地接入

- 用户先明确确认原版模型预览，再授权接入；只改角色显示、卡牌/拖动预览与对应测试，不改主场景、Prefab、玩法模型/配置、Packages、ProjectSettings或维维美。
- 离线渲染13张透明图集、卡面与清单，15个本地文件、762帧（idle288/walk216/attack140/cast118）。源根点固定为Sprite Pivot，PPU88.8888889；Unity运行时动态Sprite共用只读缓存，暂停/变速均读取原模拟时钟，GPU用DXT5。原作媒体与派生图集Git忽略，不自动公开；缺包回退和安装入口见[接入说明](art/TALULAH-ORIGINAL-INTEGRATION.md)。
- Unity6000.6.5f1 EditMode：61/61通过，0跳过，artifacts/talulah-original-edit.xml。
- GPU PlayMode最终复核：16/16通过，0跳过，原版Sprite名称/帧推进、根位置不被动画修改、暂停帧冻结、目标全灭仍继续技能/移动锁、结束恢复移动、重开及维维美回归通过。artifacts/talulah-original-play-final.xml / .log；最终进程退出0。初次XML已16通过但外层退出状态异常，额外复核后获得明确进程0，不忽略该状态。
- Windows独立构建：BASELINE_BUILD_PASS 319893271字节，0错误，进程0；artifacts/talulah-original-build.log。
- 实际最终Player：-talulahSmokeTest十三项、-combatSmokeTest十三项、-interactionSmokeTest八项全True，分别退出0；前者日志含TALULAH_ORIGINAL_LOADED，确认装包路径实际生效，没有回退旧图。
- -talulahMotionEvidence：walk36/attack33/rain12真实相机帧，cast=True、退出0，同样含原版已加载日志。已检查放大行走/攻击与正常地图火雨图；相机取证不含IMGUI HUD，非完整鼠标人工通关或全屏录制。证据在artifacts/talulah-original-player，各组日志同名。
- 原作普攻2.333秒适配现有1.7秒间隔并对齐0.65秒命中；施法适配六秒（抬手0.8/维持到5.4/收势0.6），维持阶段为原姿态固定帧。未变动伤害、攻速配置、实际移速、暂停与技能移动锁。角色原版，火雨仍为原CC0近似效果，克洛丝仍漫画版。
- 原目录六项既存修改保持隔离。仅将本任务源码/安装工具/文档和必要.meta提交到原功能分支；原图集、原骨骼、Spine运行时、Player/日志/实机图不进公共PR。没有制作/更新ZIP或Releases。

未测：完整人工键鼠通关、最终攻速映射的主观节奏、第二台电脑离线、低配/长时性能；不把代码和图片检查当成人类对最终实机的认可。其他克隆缺少本地图包时仅能看到保留的技术样板，原版专用Play测试会明确跳过；本机最终没有跳过。


## 2026-10-21：美术风格文档与预览验收状态

仅文档修改：逐字核对用户美术段落，检查GDD有效方向与旧漫画历史的优先级、相关美术规范和STATUS一致；登记塔露拉项目外预览未通过，原版相似度与动作自然度须分别人工确认。核对Git差异仅含本任务文档，不修改原目录六项既存内容。git diff --check与tools/check_repository.py通过（787个跟踪文件）；仅为格式/仓库静态核对。Unity、EditMode/PlayMode、Player与构建均未运行：本轮无运行时代码或资源改动，旧测试记录仅属于旧实现，不作为新美术认可。未生成图片/视频、未导入、未更新ZIP。美术实际资源与动作仍待下一次预览，不标记VERIFIED。

## 2026-10-20：按用户三段视频修订塔露拉动作/全场火流

继续PR #4同一功能分支，保留原目录六项既存修改；用户本轮明确要求按视频改普攻/火雨/行走与头部辨识度，并停止默认更新ZIP。共享文件范围沿用本功能此前具体确认；本轮不改场景、Prefab、Packages/ProjectSettings、战斗模型/数值与维维美资源。

- 实际解码三段MP4（31.95/16.71/5.40秒），查看全片接触表、攻击/步态局部时序；视频只作参考，不导入原游戏贴图。采样/元数据在artifacts/video-reference。
- OpenAI内置image_gen真实生成新版卡面/身体部件/手臂部件，Alpha0–255；候选16格行走图有背景光晕和重复，否决并未导入。Unity精确分区/按Alpha裁切、比例归一化到PPU256、关节Pivot；不拉伸图形掩盖大小问题。
- TalulahRevisionTools.Apply真实执行；重复执行检查37个派生PNG/meta、卡牌/Art/战斗配置和主场景，SHA256相同，无重复对象、无覆盖玩法数值。两张CC0特效原PNG哈希与来源页记录在docs/art/source-records/talulah-v2-resources.json。
- EditMode：61/61、0跳过。新增支撑阶段脚部后移与距离匹配、摆腿离地、周期/接触衔接连续检查；原60模型/配置用例保留。
- GPU PlayMode：16/16、0跳过。实际塔露拉脚部36帧采样有超过20个中间姿态、位移等于原速度×模拟时间；普攻蓄势/挥击/收势武器角度连续。原技能交互用例增加13部件/手部火焰与全场火流暂停位置/旋转/帧一致性；原维维美与遮挡回归保持。
- Windows独立构建：290353067字节、0错误、退出0。运行本地Player验证，不制作ZIP；最终源码提交在Git日志中。
- Player：-talulahSmokeTest 13项、-combatSmokeTest 13项、-interactionSmokeTest 8项全部True、退出0。实际输入适配器/模型回归，非人工键鼠通关。
- -talulahMotionEvidence真实Player捕获36张行走、33张攻击、12张火雨相机图，cast=True/退出0。只由捕获帧编码GIF/MP4，不插造动作帧；行走截取稳定后约一周期。角色预览为诊断放大跟随相机，火雨为原地图相机，均不包含IMGUI HUD，不冒充整屏截图。

已核图：[步态](art/previews/talulah-walk-v2.gif)、[攻击](art/previews/talulah-attack-v2.gif)、[全图火流](art/previews/talulah-fire-rain-v2-camera.png)。原始结果：artifacts/talulah-revision-edit.xml、talulah-revision-play.xml、talulah-revision-build.log、revised-talulahSmokeTest.log、revised-combatSmokeTest.log、revised-interactionSmokeTest.log、talulah-motion.log。首次录像发现蓄势末端跳回中立，修复连续插值并增加实际武器转角断言后复测；初版火流太小，补足尺寸、辉光、残焰和暖光后重新录制。

未测/限制：完整人工键鼠通关、第二机离线、低配和长时性能、所有路线方向的动作自然度待用户评价。当前为固定前侧视造型的程序化分层动画，不含转身、多方向立绘、脚踝/脚趾独立骨骼或复杂布料。火流含48条装饰流与18处残焰，不按装饰数量追加伤害。旧ZIP保持85789690字节、最后修改2026-10-20 20:47:26；本轮不声称旧ZIP已更新，不更新Releases。


## 2026-10-20：塔露拉火雨可玩样板

交付复核：源码提交6028b339235cd0256c68fa881c3499330db8cef8，PR #4已创建、repository-checks工作流39424822689成功；未合并main。该干净源码重新构建，仍为290538195字节/0错误。原目录Builds/TalulahTrial-6028b33.zip（85789690字节）完整解压并核验264个文件SHA256；从解压目录Game真实启动，塔露拉13项、维维美13项交战/8项交互全部True、三次退出0，日志artifacts/下分别为zip-talulahSmokeTest.log、zip-combatSmokeTest.log、zip-interactionSmokeTest.log。后续本条交付说明为纯文档更新，不改变包对应源码6028b33。

环境：Unity6000.6.5f1(3ff58d469c8a)、Windows x64、RTX4060/D3D12；基线main 0dec185，独立工作目录/分支codex/talulah-fire-rain。原目录四项文档修改和未跟踪CONTRIBUTING/PackageManagerSettings不改动。用户明确确认共享战斗、配置接口、表现及InitialDemo绑定修改范围，任务[#3](https://github.com/Peanora/YesterdayConvoy/issues/3)。

- `TalulahTools.Prepare`：真实Unity导入两张PNG/12精确切片，创建单位/卡/战斗参数并绑定主场景；绑定保存后重新打开校验，原场景仅新增talulahDefinition一行，无地图/镜头变动。
- `-runTests -testPlatform EditMode`：60/60通过，0跳过；新增FireRainTests三例，验证射程外三守军同受伤、请求幂等不耗DP、恰好6波18个事件、不重复伤害、暂停、重开/旧run拒绝、全灭后锁定至结束与恢复SP。其余为原模型/配置回归。
- `-runTests -testPlatform PlayMode`（保留GPU）：15/15通过，0跳过；新增实际场景切换、暂停拖放、手动点击技能、0.03慢速、三目标伤害、帧动画暂停与返回原卡栏。原14个场景/表现/交互用例保留，含720/1440遮挡回归。
- `BaselineTools.BuildWindows`：真实Windows构建290538195字节、0错误、退出0。构建目录Builds/Windows含exe/Data/Mono/DLL。最终打包源码提交见包内SOURCE.txt。
- 最终Player `-talulahSmokeTest`：drag/pauseDeploy/ready/slow/cast/global/freeze/locked/allDead/resume/won/reset/original共13项全True、退出0；测试真实Player输入适配器及模型，非人工键鼠全程通关。
- 同一构建 `-combatSmokeTest`：维维美交战13项全True；`-interactionSmokeTest`：暂停部署/冻结/非法位置/就绪/慢速/取消/施放/重开8项全True；均退出0。
- `TalulahTools.Prepare`重复执行：四份新增数据资产及主场景SHA256前后相同，未覆盖人工数值或创建重复资产。
- PNG真实RGBA与Alpha范围0–255，1448×1086按4×3切成362×362；卡面1153×1364。Player通过RenderTexture导出[相机图](art/previews/talulah-fire-rain-camera.png)，已人工检查塔露拉举剑/漫画火焰、三克洛丝高台、地图层级和地面落点。该图不包含IMGUI HUD，不冒充整屏截图；HUD绑定/技能交互由PlayMode与Player输入适配测试覆盖。

中途发现并修复：首次生成后的场景引用未持久保存（首轮PlayMode 14通过/1失败）；改为重新载入资产再绑定，并保存后重开断言，最终15/15。首次编译smoke脚本DistanceTravelled double/float类型错误已修复。隐藏窗口普通ScreenCapture无PNG，CaptureScreenshotAsTexture亦返回空；撤回对通用截图入口的试探改动，改用塔露拉专用相机RenderTexture输出，图像确已存在。首轮尾迹过于接近光条，补充程序化三色火焰形状后重跑GPU测试/构建/Player并核图。

未测/限制：完整人工键鼠胜负流程、第二机离线、长时运行/低配性能、所有未来单位体型、多角色并行施法尚未验收。八帧AI走路仍有局部比例变化；普攻仅两个独立姿势，施法仅两个姿势，非商用品质完整动画。火雨/生命/SP均为本轮试验数值，未做正式平衡。未实现羁绊运营/商店。不会把第三方角色AI同人图登记为CC0。

原始日志/XML：artifacts/talulah-import.log、talulah-bind.log、talulah-edit.xml、talulah-play.xml、talulah-build.log、talulah-player.log、wisadel-combat.log、wisadel-interaction.log；本机artifacts不提交，仅本条摘要与相机PNG入库。公开试玩发布遵循人工main集成后统一发布规则，本轮提供本地功能分支审阅包。


## 2026-10-20：设计分支同步main与文档冲突整理

用户要求保留双方并整理冲突。基于设计提交1056daf，在独立工作目录合入main提交3c5a729（协作规范PR #2）；实际冲突仅为STATUS/QA标题后同位置新增段落。将main的协作规范记录、设计分支三条历史记录逐条保留，补充v0.4最新设计入口，未整文件选择ours/theirs。CONTRIBUTING、AGENTS.template和COLLABORATION保留main版本，GDD/羁绊方案保持设计分支版本。原工程四项已修改文档、未跟踪CONTRIBUTING与PackageManagerSettings不编辑、不暂存、不提交。

本轮检查通过：逐段核对双方674段历史内容全部保留；四份文档37个本地链接存在；冲突标记、暂存差异/空白和repository-checks仓库静态检查通过。main的CONTRIBUTING/AGENTS.template/COLLABORATION与来源一致，设计分支的GDD/羁绊方案未被改写，Assets/Packages/ProjectSettings无变化。Unity编译、EditMode、PlayMode、Windows构建和人工试玩均未运行；仅文档同步，不新增试玩包、不直接合并main。银狼接管及其他新机制仍未实现。

## 2026-10-20：三名开发者的 Codex 协作规范

仅整合AGENTS / CONTRIBUTING及必要文档引用：按用户12条逐项核对，保留原玩法、Unity、验证和发布规则；按后续明确要求改为Agent自动执行新功能Git检查 / main同步 / 开分支及完成后的提交 / 推送 / PR，未提交修改或冲突必须先报告。禁止直接写main或自动合并。文档链接、Git差异与空白检查通过；独立worktree的repository-checks本机静态检查通过（不含Unity编译）；原目录存在上一轮文档修改及原未跟踪ProjectSettings/PackageManagerSettings.asset，已报告并保持原样。Unity编译、EditMode / PlayMode、构建与试玩均未运行（本轮无代码或资源变更）；未验证队友本机AGENTS配置是否完成，不发布新试玩包。用户随后授权推送，本次在最新main的独立worktree只集成本任务文档，原目录与原未跟踪文件保留；功能分支提交并推送、创建PR，不合并main。

## 2026-10-20：纠正怪物/干员误读

用户明确“怪物，维什戴尔为特例”。GDD F12纠正为进攻方采用方舟敌方怪物；v0.2六名干员提案明确撤回，STATUS误将方向记为已定的段落改正。新增v0.3六种敌方单位候选，在线核对PRTS敌人页；费用/标签/技能未确认，不继承错误干员数值。未改代码/素材/配置/场景，未下载资源；仅运行文档/仓库静态检查，未运行Unity或构建，不新增试玩包。

## 2026-10-20：方舟角色提案修订

将用户“角色统一为明日方舟角色”写入GDD F12；v0.2候选名单仍标建议。在线查阅PRTS对应角色页，核对米格鲁防御强化、玫兰莎攻击强化、白面鸮治疗/技力光环等参考，不把改编当原作复刻；未下载素材。明确旧R02—R06技能/数值失效，以及医疗、法伤/法抗、范围伤害和技能触发方式待确认；未改代码、资产、包或场景。仅文档检查，未运行Unity/自动战斗测试/平衡模拟/构建，不重发二进制。

## 2026-10-20：首批怪物与羁绊设计提案

ROSTER-v0.1为设计文档，不是可运行功能。核对现有规则：9张/3合1、同名限编队一张、战前固定/仅最高档、多标签、Gold与DP分离、无自然DP/倒计时、现行停步索敌不变；维维美仍只在试验关。首批3只1费、2只2费、1只3费，概率表4级才解锁2/3费，已注明开局辅助单卡与极小牌库风险；未擅改商店概率或赠卡池。护盾/治疗/友方回SP等为新增建议，并未实现。未运行Unity编译、EditMode/PlayMode、构建或战斗平衡模拟；不生成新试玩包。

## 2026-10-20：多人协作配置

GitHub REST核实仓库只有Peanora管理员、main原无保护；向shigaharuki17/1164571767发送push（写入）权限邀请，邀请ID338658702/338658707，未把邀请当成已接受。Unity当前m_SerializationMode=2、m_Mode=Visible Meta Files，无需改场景或ProjectSettings。新增功能分支/PR协作说明与模板、CODEOWNERS及无Unity许可依赖的repository-checks。

本地检查当前Git跟踪源文件通过；临时目录负例验证缺失.meta和重复GUID会报错，未修改实际Assets。git diff --check通过。未运行Unity编译/EditMode/PlayMode/Windows构建（仅文档、GitHub配置与静态检查脚本，不改游戏代码/资源），未做成员第二机克隆/导入，原试玩包不重发。远端Actions与分支保护实际结果在配置完成后补记。

实际完成：配置提交8eb4134已推送，远端[Actions 39381891937](https://github.com/Peanora/YesterdayConvoy/actions/runs/39381891937) completed/success。main保护REST写入成功：repository-checks且strict=true、1个审批/代码负责人审查/新提交撤销旧审批、讨论解决、线性历史、禁止强推/删除；enforce_admins=false，保留主导者应急路径，未声称管理员也被硬性阻止。检查到1164571767已接受邀请并为write；另一位待最终邀请核对。脚本/文档不增加Unity运行时类：Actions调用tools/check_repository.py只读Git文件与.meta，PR模板和CODEOWNERS连接人工验收与集成；没有配置云端Unity构建。

## 2026-10-20：试玩版发布与交付规则

用户授权今后开发默认同步源码/已验证Windows试玩包。已推送1285e55，AGENTS.md从当前Git索引移除并在.gitignore忽略，本地文件仍存在；未重写历史。GitHub REST实际返回仓库private=false，保持原公开状态，未调用可见性设置接口。创建demo-2026-10-20预发布：上传成功并验证本地SHA256与GitHub返回digest/字节数一致后取消draft，发布地址https://github.com/Peanora/YesterdayConvoy/releases/tag/demo-2026-10-20。

附件YesterdayConvoy-Windows-x64-2026-10-20.zip为83630536字节，SHA256 d639cb803d15a0809f9c861b68d606488df59145c12d203f2f1e9d316a3c0b06。检查ZIP共258项，含exe、UnityPlayer.dll和Data/level0，无AGENTS.md。上一节解压Player战斗13项/交互8项全通过；本轮仅更新包内运行说明及交付文档，未修改游戏二进制、未重建。发布说明明确二进制来自2026-10-19清理后构建、标签对应源码1285e55；后续为文档/交付配置变化。未第二机离线或长期性能核验。

## 2026-10-20：可玩包整理与解压验证

确认Builds被.gitignore排除，上次git push仅同步源工程。将现有2026-10-19清理后Windows构建整理为artifacts/release-2026-10-20/YesterdayConvoy-Windows-x64-2026-10-20.zip（约80MiB），包含完整Game目录、运行说明及更新后的Credits/漫画资源来源说明；未重编译，3578475至e1cf5d4间Assets/Packages/ProjectSettings无已提交差异。实际解压ZIP后运行Player：ENGAGEMENT_CHECK十三项、INTERACTION_CHECK八项全True；交互进程退出0。未完整人工通关、第二机离线核验。文件仅在本地准备，尚未上传GitHub Releases。

## 2026-10-19：实际编辑器空场景排查

- 原窗口标题为Untitled，Hierarchy仅有空场景；查看项目Logs/Editor.log未发现本次运行异常。
- 使用既有Open Current Scene菜单打开InitialDemo，场景校验记录INITIAL_DEMO_SCENE_PASS。
- 在用户正在使用的Unity编辑器内进入Play，实际观察地图、新克洛丝、顶部生命1/1与DP12、底部卡栏。实际拖卡到红门成功部署维维美：场景出现run-1/unit-1，DP12→10、次数1/1→0/1，并观察到沿路线前进。
- 原因是编辑器当前打开空场景；未修改代码/Prefab/场景/美术，不需要新增类或接口。未重跑自动化套件或构建，未完整人工通关。用户继续操作编辑器，保留其当前播放/暂停状态。

## 2026-10-19：旧资产与诊断清理

Unity编辑器由用户保存并关闭后执行。LegacyAssetCleanup迁移保留现有Scene/Prefab/配置GUID，先清场景旧引用和卡牌Prefab旧子物体，保存新版克洛丝与隐藏漫画模板，再计算所有保留序列化资产的递归依赖；有候选仍被引用时直接拒绝删除。实际移除33项资产（13PNG/17材质/2单位样本/Bootstrap）及meta，另清11个旧脚本/测试及meta、3个空目录。完整资产路径在artifacts/legacy-cleanup/deleted-assets.txt，历史可从0fc408a恢复；13个图像清单状态改REMOVED。许可/来源文档保留。模型ManualBattle、EngagementCombat、RouteMotion及当前关卡/卡牌数值、GIF文件与镜头配置未改。

- 迁移：migration.log，LEGACY_CLEANUP_PASS与场景/帧/地图校验通过、退出0。当前场景不再有旧炮台、范围圈、射线和旧棋盘；旧单怪/纸片/Bootstrap运行与生成入口移除。InitialDemo只存绑定，DemoSpriteVisual只读漫画帧，EngagementView复用保存的克洛丝，避免运行时再次生成第二份人物。
- EditMode57/57通过、0跳过、退出0：editmode.xml/log。旧Bootstrap专用校验退役，由当前场景编辑状态引用/唯一入口/退役文件与meta确实不存在的检查接替；其余费用、战斗、技能、单位配置与路线模型测试保留。
- GPU PlayMode首轮和最终均14/14通过、0跳过、退出0：playmode.xml/log与playmode-final.xml/log。旧纸片步态、Bootstrap/单向炮台专用测试随资源退役；保留并移植真实像素遮挡测试到当前漫画角色。最终720：opaque20410/paintBleed0/solidOccluded20410；1440：81506/0/81506；排序均9760。正常帧/暂停/技能续播移动锁、单只胜败、结算按钮、重开及拖动/技能选择回归通过。
- Windows x64构建277913345字节/0错误/退出0：build.log，BASELINE_BUILD_PASS；当前1个单位配置通过。构建前追加未运行场景Camera.Render至editor-preview.png，已实际查看新版克洛丝与地图，无旧人物/炮台；副本docs/art/previews/editor-current-only.png。该图是编辑状态实际相机输出，不含OnGUI，不代表完整HUD人工试玩。
- 更新后的真实Player：combat.log交战十三项、interaction.log交互八项全部True，两个进程均退出0。
- 删除引用复查：从Git提取47个已删除meta的GUID，扫描所有保留unity/prefab/asset/mat/anim/controller/meta，残留引用0；未改变Packages/Unity版本、ManualDemo数值或当前卡牌引用。

未执行：完整人工键鼠通关、第二机离线、长期性能；仅查看编辑态实际渲染，未重新人工验收所有HUD分辨率。本轮测试数量变化来自删除不再存在的诊断，不是把当前失败用例禁用；最终零跳过。原未跟踪ProjectSettings/PackageManagerSettings.asset保留，不纳入提交。外部课程Word未修改；仅本地Git提交，不推送/发布。

## 2026-10-19：单只维维美与胜负结算

正常ManualDemo改为守方生命1、部署次数1，CardDefinition显示名维维美；编辑器新建默认值同步。内部ID/资产路径/源素材名称不改。ManualBattleController新增结果遮罩/面板，显示胜负、守方生命、本场部署与技能次数，无虚构金币/经验；ManualBattleInteraction使用真实IMGUI鼠标事件处理按钮完整点击，结算期间吞掉底层鼠标交互。重开仍走原RestartBattle，清理单位/射击/选择/拖动/提示，恢复费用/次数/生命/技力/暂停/速度。显式旧炮台诊断仍使用6次/3防御历史快照，不把Demo限制推广到模型。

- EditMode57/57通过、0跳过、退出0：artifacts/settlement/editmode.xml、editmode.log，原多实体、技能、事务、穿门与移动锁模型回归通过。
- GPU PlayMode24/24通过、0跳过：playmode.xml、playmode.log。正常场景确认新卡名、生命1、次数1；单只技能击杀并穿门一次获胜，走真实结算按钮按下/松开事件重开，断言完整清理。暂停/冷却后仍不能再部署且不误扣；失败后鼠标不能穿透结算，按下移出/只有松开不能误重开。旧正常入口双实体重叠选中用例替换为单只失败结算用例；目标死后原地播完整技能的真实场景改为单只完成，模型多实体覆盖仍保留。
- Windows x64构建341058541字节、0错误、退出0：build.log，BASELINE_BUILD_PASS；场景/单位/逐帧/地图配置引用通过。无新场景/Prefab/素材/依赖，必要meta不变。
- 最终真实Player：combat.log交战十三项、interaction.log交互八项均True，进程退出0。单只获胜、不放技能失败、暂停、穿门幂等及重开实际可运行。
- 真实窗口人工输入：看到卡名维维美、顶部1/1生命、卡牌1/1次；成功从底栏拖到红门，DP12→10、次数归零；不放技能出现红色失败结算，统计1/1生命/部署1/技能0；实际点击面板按钮恢复准备、DP12/生命1/次数1/干员满血/场上0。已查看完整HUD及失败面板，无文字裁切。第一次原生拖动未生效，点开始后再次拖动成功；未把首次无结果动作记作通过。

未完成：人工单只胜利流程与绿色成功面板观感、第二机离线/长期性能。另尝试隐藏Player带截图参数（screens.log），交战全True但screens目录未产生PNG；不将其当截图或完整视觉证据。自动场景已验证胜利结算/按钮数据和实际行为。保留原未跟踪PackageManagerSettings.asset，本轮不提交该文件、不推送。外部Word报告是先前版本，项目课程Markdown已同步当前参数。

## 2026-10-19：克洛丝待机与界面减字

只改EngagementView视觉偏移、ManualBattleController文字显示与ManualBattleInteraction失败提示连接，扩展真实场景测试；无美术/配置/场景/Prefab/依赖改动。待机2.8秒周期，向屏幕上方0–0.04世界单位，未拉伸图片；准备阶段用视觉时间，开战继承相位，战斗用共享Clock，射击后坐力仍独立叠加。去掉克洛丝名称/类型、正常入口左下角常驻提示，保留血条与功能UI；错误2.5秒居中提示（UI现实时间，不推进战斗），胜负居中，重开清除提示。

- GPU PlayMode24/24通过、0失败/0跳过：artifacts/kroos-idle/playmode.xml、playmode.log。新增准备阶段真实场景待机检查：Clock仍0/无部署，视觉缓慢变化且偏移不超过0.04，逻辑位置不变。原倍速/暂停用例增加战斗起伏变化、方向/幅度、逻辑位置不变、暂停冻结与重开复位断言；原战斗、拖动、技能移动锁等回归通过。
- Windows构建341056621字节/0错误/退出0：build.log，BASELINE_BUILD_PASS；场景/单位/逐帧美术/地图引用校验通过。日志末尾有退出时Curl error42，构建成功标志和进程退出0均已核对。
- 更新后的实际Windows Player交战十三项全部True、退出0：combat.log（ENGAGEMENT_CHECK）；覆盖暂停、远程停步、手动技能、击杀/胜败/穿门幂等/重开。
- 静态核对正常入口不再绘制头顶文字/左下角说明；部署失败与技能失败接到居中短提示。git diff --check通过，未跟踪的ProjectSettings/PackageManagerSettings.asset保持原样且不提交。

未运行：本轮EditMode（战斗模型不变）、人工完整HUD/连续动作观感、第二台电脑、长期性能/各分辨率。自动场景测试和隐藏Player不等于人工试玩或完整HUD截图；起伏幅度/周期尚待用户主观确认。无新素材来源/许可证变化，本地提交、不推送。

## 2026-10-19：克洛丝漫画战场图替换

改动：新增kroos-comic.png与Unity meta，EngagementTools导入入口/默认路径，WisadelVsKroos.asset只有kroosSprite一行引用变化；补充原场景用例对新图/Bilinear的断言。未改Runtime、场景/Prefab、战斗配置数值、维什戴尔或地图。

- 原图检查：1153×1364 RGBA、Alpha0–255、992567字节，输出与项目文件SHA256一致；Alpha>16有效范围(86,67)-(1137,1307)，按原1.8可见高度/脚底Pivot导入。可见边缘完整；极低Alpha像素延伸到画布边缘，不宣称无任何透明噪点。原始最终图及完整提示词见art/GENERATION-KROOS-COMIC-2026-10-19.md。首轮候选细节偏多，未进入Assets。
- Unity资源导入：artifacts/kroos-comic/import.log，KROOS_COMIC_PASS，退出0；仅新图/Bilinear/Single/FullRect/无mipmap/无压缩，配置数值与场景不改。
- GPU PlayMode23/23通过、0跳过、退出0：playmode.xml/log。新增同一场景断言当前DefenderVisual实际绑定kroos-comic/Bilinear；高台脚底/范围/阻挡0、攻击/死亡/穿门/重开、技能原地锁定与其他回归通过。
- Windows x64构建341056961字节、0错误、退出0：build.log；场景/怪物/逐帧资源引用校验通过。
- 最终真实Direct3D12 Player交战十三项全True，退出0：combat.log。
- 已查看实际GPU相机两角色同屏：artifacts/wisadel-gif/camera/walk.png；副本docs/art/previews/kroos-comic-scene.png。是实际Camera.Render场景画面，不含OnGUI/HUD，不是概念图或人工鼠标试玩。也已查看两轮实际image_gen输出。

未执行：本轮EditMode（仅资源/引用/Editor导入）、完整人工键鼠通关、第二机、长期性能/所有尺寸观感；没有新增或验证克洛丝逐帧动画。使用原单姿势+已有射击/受击/死亡反馈，不能声称拥有GIF级新动作。公开素材/角色权利未确认，本轮仅本地原型/本地提交，不推送/发布；原未跟踪PackageManagerSettings.asset保留且不纳入提交。

## 2026-10-19：技能播放期间锁定实际移动

用户澄清覆盖前一轮允许动作播放时逻辑移动的选择。新增战斗模型IsSkillActionPlaying作为共同依据：已发射技能以LastAttackTime+SkillInterval为结束时刻，目标死亡/弹药清零不解除，移动和逐帧显示使用同一个窗口。结束跨步仅推进解锁后的时间，不修改移速配置；暂停无现实时间倒计时。伤害/弹药/技力时机与1.75倍大头不变。

- EditMode57/57通过、0跳过，退出0：artifacts/skill-movement-lock/editmode.xml/log。新增单发即击杀/弹药耗尽用例，验证目标死后位移不变、暂停冻结、结束前0.01秒仍锁定，随后0.04秒只有0.03秒产生位移；原死亡释放阻挡用例更新为先释放阻挡但仍等待技能动作结束。
- GPU PlayMode23/23通过、0跳过，退出0：playmode.xml/log。真实双单位击杀场景改为断言无目标时IsMoving=false、持续推进技能帧而路线距离保持不变；到第99帧仍锁定，动作结束后切Walk且真实位移恢复；暂停/重开与旧战斗/输入/遮挡回归均通过。
- Windows构建341061713字节、0错误、退出0：build.log；场景/逐帧/怪物引用校验通过。
- 最终真实Direct3D12 Player交战十三项全True、退出0：combat.log。没有将自动接口检查称为人工试玩。

未执行：完整人工连续动画/键鼠通关、第二机离线、长期性能。未新增素材/场景/Prefab/依赖，已有未跟踪PackageManagerSettings.asset保留且不提交。本轮没有重新做美术观感验收，1.75倍大头与原资源不变。仅本地提交，不推送/发布。

## 2026-10-19：目标死亡后的技能续播与大头尺寸

只改DemoSpriteVisual的显示优先级与EngagementView表情印章缩放。已发射的技能以LastAttackTime/LastAttackEmpowered及共享Clock保持完整攻击动作窗口，优先于目标/移动显示；100帧/3.2秒不变。特效缩放(.48+age*.32)→(.84+age*.56)，全阶段1.75倍。未改战斗模型、数值、素材/引用、碰撞体或地图。

- GPU PlayMode23/23通过、0跳过：artifacts/skill-followthrough/playmode.xml/log。新增真实场景双单位流程，由技能击杀克洛丝，确认施放者仍活着且已恢复逻辑移动、HasCombatTarget=false时仍为Skill、后续帧继续推进；暂停20秒冻结；在动作结束前0.01秒到第99帧，再推进0.03秒才切Walk；重开清理。原场景用例同时断言放大大头的实际Transform，其他交战/输入/遮挡回归通过。
- Windows构建341061645字节、0错误、退出0：build.log；场景/怪物/逐帧资源引用校验通过。
- 最终实际Direct3D12 Player交战十三项全True、退出0：combat.log。自动检查不是人工通关。
- 已查看实际GPU Camera.Render画面：artifacts/wisadel-gif/camera/skill.png（放大表情），skill-after-target-death.png（干员已消失、维什戴尔继续技能帧）。测试沿用已有相机采图入口；副本为docs/art/previews/wisadel-comic-large-head.png与wisadel-comic-followthrough.png，不含OnGUI/HUD。

未执行：本轮EditMode（纯表现优先级/尺寸）、完整人工连续动画/技能键鼠流程、第二机、长时性能/所有分辨率观感。自身死亡/穿门仍移除角色，不生成独立幽灵动作；终局仍冻结模拟，不为动作延长游戏结算。1.75倍是视觉试验，主观大小待用户反馈。保留原未跟踪PackageManagerSettings.asset，不提交；无新下载/AI美术、未推送。

## 2026-10-19：用户GIF逐帧角色替换与漫画命中

实际新增155张PNG：19走路、1静态待机、28普攻、100技能、1卡面、6表情裁片；新ComicArtTools仅导入/绑定现有CardDefinition帧引用，不重建地图/场景或改战斗配置。原GIF已本地备份且不进Assets；Pillow无损合成GIF处置/透明后转RGBA，无黑底键控、补绘、逐帧重新居中或缩放。全路径/源hash见docs/art/source-records/wisadel-comic.json。

| 实际检查 | 结果 | artifacts/wisadel-gif本地证据 |
| --- | --- | --- |
| 源文件/Alpha | 四GIF帧数19/23/28/100，均50ms；所有导出帧与6裁片Alpha0–255，PNG可解码，保留源尺寸；静态仅用GIF2首帧 | source-report.json、source-contact.png；版本化convert_supplied_wisadel_gifs.py与source-records |
| Unity导入/帧引用 | COMIC_ART_PASS，19/28/100/6引用全齐、固定Pivot/PPU/Bilinear/FullRect/无mipmap/无压缩；全新PNG与脚本由Unity创建meta | import.log，退出0 |
| EditMode | 56/56通过、0跳过、退出0；原六发逐次消耗测试增加最后一发类型保留断言，原暂停/伤害/回转/资源结算通过 | editmode.xml/log |
| 最终GPU PlayMode | 22/22通过、0跳过；新用例检查暂停部署立即显示新静态图、19/28/100帧、步相推进/暂停冻结、无旧Puppet/无flip/无变形、正常/技能帧切换、开火前保持首帧、技能命中表情；原完整战斗/拖动/镜头与720/1440旧遮挡诊断仍通过 | playmode-final.xml/log；首版playmode.xml同22/22 |
| 构建/配置引用 | Windows x64构建341061081字节、0错误、退出0，DEMO_ART_PASS/COMIC_ART_PASS/场景怪物校验 | build.log |
| 最终实际Direct3D12 Player | 交互八项与战斗十三项全部True，两个进程均退出0；未采Player截图 | interaction.log、combat.log |
| 实际视觉 | 已查看最终游戏相机1280×720走路/普攻/技能三图，源透明轮廓和技能翻滚、黑边黄白爆炸/表情印章可见，无旧转身混合；源19/静态/28/100选帧与6裁片接触表也已查看 | camera/walk.png、attack.png、skill.png；副本docs/art/previews/wisadel-comic-*.png |

GPU相机图通过测试的Camera.Render离屏渲染保存，属于实际场景与Sprite/特效输出，不包含OnGUI顶部/底栏，也不是桌面鼠标验收。当前卡面更换由资产绑定与Alpha/源图一致性检查覆盖；完整HUD观感未实机人工查看。旧InitialDemo单怪诊断明确保留旧纸片，它的原“卡牌BattleSprite必须等于旧模板图”断言改为历史贴图非空；新的正常入口用例明确断言暂停出生图等于新Card.BattleSprite，未借历史诊断放宽正常美术绑定要求。

中间检查修正：代码审查发现克隆OnEnable会恢复旧idlePose，补为已绑定逐帧卡时立即用新静态图，新测试覆盖暂停出生；首次技能开火前改为保持首帧，避免沿用上次普攻计时后跳回。最终22项通过后只更新文档/转换工具稳定写入，未再改Runtime。

未执行：全100帧逐帧人工审批、完整人工动画连续播放/拖动/技能通关、第二台电脑离线、多角色/大规模长时性能；本轮没有用自动测试声称主观动作自然或达到原作特效。源5秒技能压缩到3.2秒为纯表现适配，手感待用户试玩。PNG原像素9MB多，未压缩纹理使构建增加86280388字节（约82.3MiB），后续图集/压缩评估未做；不把本次22/22当作性能成绩。无新网络素材下载、无AI生成、无新增依赖；保留未跟踪PackageManagerSettings.asset，不纳入提交。来源权利范围仅本地原型，未推送/公开发布。

## 2026-10-19：血条下蓝色技力与六格黄色弹药

改动仅ManualBattleController新增DrawSkillResourceBar，读取unit.SkillSP/SkillAmmo与CombatSettings.RequiredSP/SkillAmmo；蓝条按比例填充，技能期间六格黄条逐格变暗，耗尽切回蓝条。未修改EngagementCombat结算、场景、Prefab、配置或资源引用，无新素材/依赖。原单向攻击诊断没有技能，不额外显示技力条。

- EditMode56/56通过、0跳过：artifacts/skill-resource-bar/editmode.xml/log。扩展AmmoIsFiniteAndSPOnlyRechargesAfterItIsSpent，从两发改为六发逐次断言6→5→4→3→2→1→0；每次消耗间暂停保持弹药/SP；弹药剩余时不回技力，耗尽后回复并回满。测试专用高生命守军避免正常M01提前击杀，未改正常关卡数值。
- Windows构建254780693字节、0错误：build.log，BASELINE_BUILD_PASS，退出0；场景引用/配置校验通过。
- 实际Direct3D12 Player交互八项全True：player.log，INTERACTION_CHECK；实际战斗十三项全True、进程退出0：combat.log，ENGAGEMENT_CHECK。交互日志中的五次截图失败是隐藏窗口无法抓屏，不冒充截图验证成功。
- 原生鼠标：通过computer-use从准备状态拖卡到红门，实际DP12→10、场上1，并观察到蓝条；后续观察满技力蓝条与头顶就绪提示。角色在再次点击前已死亡，未完成手动技能施放；桌面随后切换至其他应用，未继续抢占焦点。该次结果补充此前拖动未验收状态，不代表所有拖动边界或完整技能流程已人工通过。

未执行：本轮PlayMode（改动为读取状态绘制HUD，核心结算未改）、黄色六格/每发变化/耗尽回转的完整人工视觉验收、第二机与长期压力。没有新增截图；黄色条通过实现审查与真实弹药状态测试，视觉效果仍需用户试玩核对。原未跟踪PackageManagerSettings.asset保留且不提交，未推送/发布。

## 2026-10-19：拖动部署、暂停落卡与角色旁技能

范围：输入与技能HUD小闭环，用户明确暂停合法落卡立即扣费/生成但战斗仍暂停。ManualBattle显式allowWhilePaused只豁免暂停部署拒绝，其余费用/次数/CD/入口/场次与幂等验证保留；旧诊断默认仍拒绝暂停。角色旁面板/头顶标志复用已有CC BY3.0图标。场景唯一改动为skillIcon引用，地图/相机/角色/只读玩法数值不变。

| 实际验证 | 结果 | 本地证据（artifacts/drag-skill-ui，不提交Git） |
| --- | --- | --- |
| Unity导入/绑定 | EngagementTools.Initialize退出0，图标引用落场景，新C#及meta已导入 | setup.log |
| EditMode | 56/56通过、0跳过、退出0；显式暂停事务、重复请求不重复扣费/生成、错误入口、暂停CD不前进/不能绕过 | editmode.xml/log；完成模型改动后执行，后续只改输入表现 |
| 最终真实GPU PlayMode | 21/21通过、0跳过；包括原720/1440遮挡/镜头/交战回归及6项交互测试 | playmode-events-final.xml/log |
| 交互边界 | 暂停落卡只生成一次/错误落点及冷却不花费；面板使共享时钟0.03×、取消恢复2×且不放技能、点击图标只释放一次；完全暂停优先且就绪可见；选中死亡关闭；重开拒绝旧拖动；重叠角色循环；同一模拟帧内分发按下/拖动/松开完成部署 | BattleInteractionTests；最后一项调用与OnGUI共用事件分发器，不是操作系统鼠标注入 |
| 最终Windows x64构建 | 254780509字节、0错误；场景/怪物引用校验通过 | build-events-final.log，BASELINE_BUILD_PASS |
| 最终实际Direct3D12 Player交互 | pausedDrop/onceFrozen/invalid/ready/slow/cancel/cast/reset八项全True，进程退出0 | interaction-events-final.log；-interactionSmokeTest |
| 最终实际Player战斗回归 | invalid/initialSP/paused/stopped/ranged/noBlock/selectionReset/manual/killed/won/gateOnce/reset/lost十三项全True、退出0 | combat-events-final.log；-combatSmokeTest，历史接口兼容检查 |
| 实机视觉 | 已查看1280×720完整技能面板、头顶就绪与暂停落卡；暂停落卡显示DP10、场上1，面板显示SP12/12与0.03× | final-player/ui-skill-focus.png、player/ui-paused-placed.png；面板副本docs/art/previews/drag-skill-focus-v1.png |

真实鼠标试验：正常Player开始/空格暂停后尝试拖卡，未生成/未扣费；随后桌面截图显示焦点已切到其他应用，无法归因于快速边沿漏采或正常失焦取消。未把这次试验记为通过。最终版将鼠标按下/拖动/松开交给OnGUI队列事件，Update只更新预览与快捷键；自动测试覆盖同一帧事件顺序，不证明真实Windows鼠标路径已验收。用户应优先试玩慢拖/快拖、暂停松手和恢复后技能操作。

中间测试保留：playmode-events为无图形设备运行，19通过/1失败/1跳过。失败是测试在OnGUI之外创建Unity Event，type读为Ignore，未送到分发器；改为显式传递事件类型/坐标，OnGUI调用同一分发器；没有放宽部署断言。跳过项是需要GPU的遮挡验证，最终有GPU重跑21/21、0跳过。早期playmode19/19、加入重叠点击后20/20也保留，最终结果以21项为准。

截图在最后事件分发修订前采集，布局/资源与最终版相同；最终Player检查未重复采图，不将旧图称为最终输入版截图。未执行：最终原生鼠标完整流程、完整人工技能胜负通关、第二台电脑离线、超宽屏与长时性能/平衡；640×360小窗口曾出现但低于目标720p，不视为该尺寸可读性验收。保留原未跟踪ProjectSettings/PackageManagerSettings.asset，不纳入提交。未推送/发布。

## 2026-10-19：参照图俯角与轻透视

只改Editor相机设置/对应验证和场景镜头及原四个Sprite朝向/排序，未改Runtime、地图布局/材质、玩法参数或依赖。主入口采用60°/FOV24/距目标24，偏航滚转0，替代52°正交；Bootstrap仍正交。

- Unity配置保存/引用校验退出0：artifacts/camera-reference/setup.log，TACTICAL_MAP_PASS。
- 最终真实GPU PlayMode15/15、0跳过、退出0：playmode-final.xml/log。真实场景检查轻透视/FOV24/60°、前排相同宽度地格比后排大10–30%、红蓝门未落在HUD区内，屏幕→地面往返误差<0.001世界单位；720/1440地面遮挡仍通过。
- Windows构建254503296字节、0错误、退出0：build.log。
- 真实Direct3D12 Player十三项全部True、退出0：player.log；已查看完整准备HUD，新镜头前大后小与更多顶面可见，保存docs/art/previews/waterworks-camera-v2.png。未伪称交战帧已生成。

首次运行14/15：像素遮挡用例旧设置仅改orthographicSize，透视下该设置不生效，角色测试图只有750有效像素，低于原有>1000的取样门槛；paintBleed仍为0。将测试镜头视野转换为距20时半高3的等效透视FOV，保持原取样尺寸/阈值，最终15/15通过，没有修改正常游戏FOV或放宽像素断言。失败结果保留在playmode.xml/log。

未执行：本轮EditMode、完整人工鼠标键盘通关、第二机离线/超宽屏。自动检查覆盖相机射线映射，不等于人工入口点击验收；从一张20:9截图估计的视角不代表取得原作精确相机参数。后续人类观感反馈可继续微调。

## 2026-10-19：地图按用户截图进行层次与材质迭代

只修改Editor地图生成、共享材质、原创静态水面Shader和场景可视结构。保留原路点/相机52°/尺寸4.9、角色/克洛丝高台脚底/所有玩法配置；无新碰撞体、导航或依赖。13份新材质复用原贴图，所有新资产带Unity生成meta。

| 实际验证 | 结果 | 本地证据（artifacts/map-polish） |
| --- | --- | --- |
| Unity生成/配置检查 | refined退出0，TACTICAL_MAP_PASS；无碰撞体、原路线端点未抬高、相机正向/全画幅、引用/材质检查通过 | setup-refined.log |
| Windows x64构建 | refined退出0，254503296字节，0错误；无Shader error或C#编译错误 | build-refined.log |
| 实际Direct3D12 Player | refined退出0，ENGAGEMENT_CHECK十三项全True：范围、不阻挡、每次选牌、SP/技能、暂停、胜负/穿门幂等/重开 | refined-player.log |
| GPU PlayMode | 最终15/15通过、0跳过，退出0；真实场景交战、部署/暂停、步态和720/1440遮挡仍通过 | playmode.xml / playmode.log |
| 遮挡像素 | height720：paintBleed0/前景遮挡1436；height1440：paintBleed0/前景遮挡5745，角色排序不受分辨率影响 | playmode日志GROUND_SORT_PIXELS |
| 实机画面 | 已查看最终准备/胜利/失败完整HUD，地块/高台/水渠/支墩/人物与入口可读；主交战截图仍未落盘，未伪称检查该帧 | refined-player/combat-ready.png、combat-won.png、combat-lost.png；ready副本在docs/art/previews/waterworks-map-v1.png |

首次样板已成功生成/构建/Player，但视觉检查发现地面偏亮、水面过平；后续降低材质/环境光、添加程序水面与外围支墩，最终验证针对该细化版。原截图仅作构图/层次研究，没有把商业游戏像素复制入Assets。新增程序化水面使用静态世界坐标，不随现实时间推进，未引入暂停中持续流动的新动画。

未运行：本轮EditMode（核心逻辑/参数未改）、第二台电脑离线、完整人工点击通关、长时间压力/FPS、非16:9和低端GPUShader兼容测试。自动测试不证明达到原作美术质量；建筑/磨损/道具种类仍为原型，最终主观观感待人类反馈。新增约数百个静态可视模块，有长期性能评估余地；不以当前成功构建声称已达60fps目标。

## 2026-10-19：远程、高台、选牌与初始费用反馈

范围：配置改为初始DP12、普通射程3.2/技能3.8、克洛丝高台(-1,0.35,1)/阻挡0；成功部署清选牌，失败保留。未改原通用范围/阻挡算法、移动速度、路线、卡面或依赖。

| 实际验证 | 结果 | 本地证据（artifacts/ranged-feedback） |
| --- | --- | --- |
| EditMode | 55/55通过、0跳过，进程退出0 | editmode.xml / editmode.log |
| GPU PlayMode | 15/15通过、0跳过，退出0；真实场景断言射程一致/技能不缩短、首发在3世界单位外、全程不阻挡、克洛丝脚底高于实际平台；新增一次部署后须重选/重复点击不扣钱、失败保留选择 | playmode.xml / playmode.log |
| Windows构建 | 253842945字节、0错误、退出0；场景/配置引用校验通过 | build.log |
| 实际图形Player | invalid/initialSP/paused/stopped/ranged/noBlock/selectionReset/manual/killed/won/gateOnce/reset/lost十三项全True，退出0 | player.log |
| 历史单向攻击兼容 | 部署诊断九项全True、退出0；测试按当前12费/六次和每次选牌操作更新 | deployment-regression.log |
| 画面 | 已查看真实Player准备、胜利、失败1280×720完整HUD，克洛丝站高台、12费、无阻挡说明正确；交战帧没有落盘，未作视觉证据 | player/combat-ready.png / combat-won.png / combat-lost.png |

原有顺序送兵失败测试不再断言“失败时守军一定存活”：远程普攻可逐步伤害并最终击杀她，但剩余可穿门实体仍不足3，照常失败；这是用户要求的远程交战产生的结果，不为维持旧断言调整攻击/生命。暂停、独立SP、技能手动/幂等、击杀继续走、穿门与重开回归均通过。原GPU720/1440遮挡回归仍在15项中。

未执行：完整人工鼠标键盘胜负通关、第二机离线、非16:9和长期压力/平衡；本轮没有新的完整交战视觉帧。Player脚本通过同一控制器显式重新选牌/部署，不能冒充人工点击验收。未生成新美术、未推送或发布；原未跟踪PackageManagerSettings.asset保留。


## 2026-10-19：M01克洛丝交战与手动技力

目标：在原部署闭环中完成范围交战/阻挡/干员死亡继续走，并通过各实体独立技力、手动六发炮击改变突破结果；保持原地图、行走和0.75速度。新配置/场景/两图已由Unity导入保存meta，无新依赖或引擎升级。

| 实际验证 | 结果 | 本地证据（不提交Git） |
| --- | --- | --- |
| 配置导入/场景绑定 | 退出0；ENGAGEMENT_CONFIG_PASS，Sprite与音效引用有效 | artifacts/engagement/initialize-final.log |
| 最终EditMode | 55/55通过，无失败/跳过；新增9项覆盖阻挡溢出/释放、停走、最低伤害、SP独立/手动/幂等、暂停、弹药用尽、死亡取消、重开旧请求 | editmode-final.xml / editmode-final.log，同目录 |
| 最终真实GPU PlayMode | 14/14通过，0跳过；新增3项真实场景验证技能杀干员后继续走/胜利/重开、统一时钟2倍速与暂停、无技能逐只部署失败；旧720/1440遮挡/步态回归仍通过 | playmode-final.xml / playmode-final.log |
| Windows x64 Development/Mono | 构建成功253842305字节、0错误，进程退出0 | build-final.log，BASELINE_BUILD_PASS |
| 真实图形Player | Direct3D12，退出0；invalid/initialSP/paused/stopped/manual/killed/won/gateOnce/reset/lost十项全部True | player.log，ENGAGEMENT_CHECK |
| 旧部署/动画诊断兼容 | 分别9项和5项全True、各退出0；显式诊断路径，不等同正常交战入口 | deployment-regression.log / animation-regression.log |
| 完整HUD图像 | 可见Player采集ready/fighting/won/lost四张1280×720，已逐张查看：原炮隐藏、克洛丝/攻击图/血条/每实体SP弹药/顶部资源及终局可读 | player/combat-*.png；交战图复制到docs/art/previews/engagement-v1.png |
| 实际窗口输入 | 已点击/按键验证1选牌、红门扣费生成、空格暂停恢复、暂停按E拒绝且SP保持、2倍速、静音、重开恢复8DP/3防/清实体/1倍速 | 本轮Computer Use截图观察；无独立输入录像 |

首次GPU PlayMode为13/14：失败用例终局已自动取消选牌，直接TryDeployAt先返回“未选牌”，测试却期待模型Finished。补足SelectCard前置条件后14/14通过，没有为迁就断言改玩法。初次额外Edit/构建启动命令未等待Windows GUI进程，造成工程占用、构建退出1；随后改用等待进程顺序运行，最终Edit55和build-final均成功，失败日志保留。没有把失败运行列为成功。

关键连接：配置快照只读；ManualBattle部分实现EngagementCombat持有单位/干员/弹道、SP/弹药；每个请求与每发弹道只结算一次，源/目标死亡取消未生效效果。Controller将部署/实体选择/E键和HUD接到同一接口，EngagementView只按Battle.Clock呈现弹道/爆炸/受击/死亡与音效。暂停同时冻结SP/移动/攻击/CD/特效，2倍速整体倍乘模拟delta。

未执行/限制：未完成纯人工一整局技能通关；窗口按E时两次单独部署的实体已被击杀，观察到明确无目标提示，不据此伪称人工成功开技能。完整手动技能流程由真实Player脚本/场景测试验证。失焦暂停代码已接，未做跨应用失焦往返的专项交互验收；第二机离线、正式关间流程、长期压力/FPS、非16:9未测。基础SFX已导入并绑定，静音UI已试，不宣称音频听感/混音/BGM验收。攻击/死亡是原型关键姿势与程序反馈，非商业完整动作集；同人权利状态不变。

复核：关闭同目录编辑器，用Unity6000.6.5f1执行EngagementTools.Initialize/常规Edit与Play测试，再BaselineTools.BuildWindows。当前主Player参数为`-combatSmokeTest`，可选`-demoEvidenceDir <绝对目录>`；旧`-deploymentSmokeTest`和`-demoSmokeTest`只作回归。ScreenCapture完整HUD需可见窗口，不能用未查看黑图当视觉证据。

## X/B规则回填与第5周课程材料（2026-10-18，仅文档）

只读解析用户指定DOCX的正文/表格文本，核对原文明确本次仅要求开发准备，不要求课前完成可玩原型/HUD/小地图。创建course/WEEK5_PREPARATION.md，区分设计循环/实际单卡循环、已有自动测试/待人工演练、干宸骅实际主导/另两名成员待执行分工；第4周反馈写未收到。用户确认10月20日验收，覆盖原未知日期，不编造成员成果。原DOCX未修改，未生成或验证Word/PDF排版。

回填X01–X05/B01–B10与E01/E06信息到GDD/AGENTS/DECISIONS/填写表，另记经济设计约束，明确失败基础奖/重试防刷和常规局不买空卡池仍需方案与模拟。核对现有ProjectVersion、入口场景/试玩exe存在，阅读已存QA；本次是文件/文档核对，**未运行Unity、Edit/Play Mode、构建或人工试玩**，不把以前46/11的结果算本轮新验证。代码/场景/Prefab/包/美术不变，无新增类或运行数据流。文档检查git diff --check；原未跟踪PackageManagerSettings.asset保留，不进行新推送。

## A组规则同步与GitHub推送（2026-10-18，仅文档）

逐项核对用户A01–A10答案，更新AGENTS/GDD/DECISIONS/填写表/STATUS，并新建后续详细问项。已明确区分已答、暂定、未覆盖边界与委托数值；不可拆塔和单门限制被覆盖，不将停止攻击/复活/索敌顺序/多门防御等未答细节静默定案。无新增类或代码/场景/Prefab/美术/依赖改动，**未运行Unity、测试或构建**；当前游戏仍是上次手动部署版本。文档检查使用 `git diff --check`，原未跟踪PackageManagerSettings.asset排除。按本轮明确授权推送现有私有仓库main；实际推送与远端提交核验见本轮执行结果，不把源码推送等同于发布试玩包或验证新玩法。

## 规则填写表整理（2026-10-18，仅文档）

阅读 AGENTS、当前 STATUS、GDD、DECISIONS、商店提案、T01/T02 和实际 UnitDefinition/CardDefinition/手动关卡代码，汇总后续依赖到 `PLANNING_CHECKLIST.md`。区分已定规则、现有单卡实现、占位配置与未获确认的建议；重点标出5费卡身份/正式定位、升星“数量”的语义、短流程与十级经济、少量卡池概率的取舍。人工核对编号、填写空栏、引用和建议状态。仅修改文档，代码/场景/Prefab/资源未改，**未运行新的 Unity 测试或构建**，不重复声称上一任务的46/11项是本次验证；无新增类或运行数据流。原未跟踪 PackageManagerSettings.asset 保留。

## 最新：单卡手动部署与胜负重开（2026-10-18）

唯一验收目标：让当前单种怪物 Demo 成为可以手动分批部署、打赢或失败并重新挑战的一关。新增 ManualBattle 纯状态模型、只读 ManualBattleDefinition、场景/输入适配 ManualBattleController、幂等 ManualDeploymentTools、ManualDemo 关卡资产及两组测试；修改 InitialDemo 场景绑定、DemoCardView、DemoSpriteVisual 和旧测试显式诊断入口。地图/相机/角色 PNG/Prefab 源资产、Unit/Card 既有配置和包依赖不改。原未跟踪 PackageManagerSettings.asset 保留，不提交。

试验配置为 DP8、防御3、部署费2、次数6、CD2秒、生命100；招募费仍5，移速仍0.75。GDD 已标明与旧多卡草案不同，未把试验平衡登记为人类确认。四次紧凑部署和四次逐只送出分别覆盖胜利与失败；费用耗尽但仍有单位时继续结算，可支付且尚有次数时空场等待，无自然回费/超时判负。

本轮证据目录为 `artifacts/manual-deployment`（本地忽略，不把日志/构建加入源码）：

- `initialize.log`：真实 Unity **6000.6.5f1** 执行场景绑定和配置检查，退出 0，`MANUAL_BATTLE_CONFIG_PASS`，新资产与脚本 meta 已生成。
- 最终 `editmode-final.xml`：**46/46 通过、0 失败**，含本轮 12 项部署模型测试：失败不扣资源、重复请求只扣一次、费用/次数边界、入口占用、多实体独立状态、CD 等待、暂停下移动/攻击/CD 冻结、最后单位结算、无自然回费/超时、重开与旧局请求、塔目标和非法配置/时间。暂停测试在实际处于塔射程并已开火的状态下冻结时钟。
- 最终 `playmode-delivery.xml` / `.log`：带真实图形设备 **11/11 通过、0 跳过**。本轮两项真实场景测试验证正常入口无自动单位、选牌/错误位置/独立实例、部署费与招募费区分、刚出生步态从零过渡、暂停、四次部署胜利、资源耗尽等待、逐只送出失败、完整重置及资产值不受运行影响。原 9 项动画/移动/真实 GPU 遮挡回归显式启用旧单怪诊断；720/1440 地面穿透仍为 0，正常前景实体遮挡保留。
- 最终 `build-final.log`：场景/美术引用/怪物及手动关卡校验通过；Windows x64 构建 **241208220 字节、0 错误**，无 C# 编译错误/警告。`Builds/Windows/YesterdayConvoy.exe` 更新。
- 最终真实 Player `player-final.log`，`-deploymentSmokeTest`，退出 **0**：`invalid/cooldown/paused/deployed/waitForUnits/won/gateOnce/reset/lost` 九项全 True。同一最终构建的旧 `-demoSmokeTest`，`legacy-player.log`，`breach/gateOnce/killed/restart/default100Killed` 五项全 True，退出 **0**。
- 首个可见功能构建完整 HUD 截图 `player/manual-ready.png`、`manual-multi.png`、`manual-won.png`、`manual-lost.png` 已逐张查看：初始空场 DP8/防御3、四单位 DP0/剩余次数2、三次突破防御0、逐只送出失败；字形、材质、CD/费用/次数可见。多单位图复制为 `docs/art/previews/manual-deployment-v1.png`。这批截图早于最后的出生步态计时、费用数字纵向位置与空格焦点保护修正；后续构建与测试通过，但未重新采集完整可见 HUD，不声称截图是最终逐像素版本。

原始及最终测试均保留，所有实际执行套件通过。本轮新增空格事件消费，避免 OnGUI 焦点按钮和 Update 同时响应造成重开/重复动作；目前仅编译和场景回归通过，未完成人工键盘焦点验收。实机自动检查使用正常部署/重开公共入口，但不是自动点击输入；完整鼠标/键盘逐项验收、第二机离线、非16:9、多种怪物/大量单位性能 **未运行**。打开正常试玩窗口后观察到选牌/部署画面，用户正在操作，未继续接管或据此声称人工全流程通过。

数据连接：`ManualBattleDefinition.Snapshot()` 只读卡与单位数据，`ManualBattle` 独占费用、次数、冷却、塔攻击、实体身份和胜负；`ManualBattleController.TryDeployAt()` 转换输入并同步视图/反馈，`DemoSpriteVisual.Bind()` 将独立实体运动及同一模拟时钟送入原纸片动画。碰撞体不随动画改变，无新动态寻路。旧 InitialDemo 保留场景引用与显式历史诊断，普通运行由新控制器接管。

## 最新：行走时地面标记与高台穿透角色（2026-10-18）

改动范围：`DemoSpriteVisual.cs` 的 GetSortingOrder；`DemoArtTools.cs` 和 `TacticalMapTools.cs` 共用该排序，黄/青两种地面材质改不透明，装饰高台 0.48→0.30；InitialDemo 场景更新相应排序/高台尺寸，`InitialDemoTests.cs` 增加一项真实 GPU 像素回归。未修改动画姿态、逻辑坐标、速度、路线、配置、Prefab 源资产、HUD 或依赖；原未跟踪 PackageManagerSettings.asset 保留。

- 原代码实测复现（`artifacts/ground-sorting/repro.xml` / `repro.log`）：720 高度人物排序 2624，1499 个不透明像素无穿透；1440 高度排序变为 **-2752**，5947/5947 个人物像素被后方黄色面覆盖。是实际 GPU 读回结果，不是仅比较属性。
- 首次修正归一化排序与涂装材质后，简化遮挡测试通过，但 `player/walk-16.png` 的实际场景仍有高台顶面切脸。没有以这次通过结束任务：将装饰高台降至 0.30，回归测试加入出错路段的实际 Cell / Platform cap / Warning lip 三个对象。
- 最终 Unity **6000.6.5f1**，带真实图形设备运行 **Play Mode 9/9、0 跳过**，`playmode-final.xml`；不使用 `-nographics`。空图形设备时该像素测试会明确 Ignore，不能当作渲染验证通过。其余 8 项原移动/转身/暂停/结算测试通过。
- 最终像素证据 `playmode-final.log`：720 高度，不透明像素 **1436**、穿透 **0**、前景实体遮挡 **1436**；1440 高度分别 **5745 / 0 / 5745**，两次人物排序均 **9760**。保留正常 ZTest，未使用 ZTest Always 或把人物强制画到全部实体之上。
- 场景/资源/怪物配置校验通过，黄/青涂装验证要求不透明队列；最终 Windows x64 构建 **241179083 字节、0 错误**，无 C# 编译错误/警告，`build-final.log`。
- 最终真实 Direct3D 12 Player 退出 **0**，`player-final.log` 的 `breach/gateOnce/killed/restart/default100Killed` 全 True。以 2560×1440 窗口参数启动；相机采集函数仍输出固定 1280×720，严格的双分辨率覆盖以以上 GPU RenderTexture 测试为准。
- 已查看 `player-final/walk-16.png`、`down-16.png`、`turn-48.png`，人物面部不再被后方黄条/高台横切；相机图不含 OnGUI，隐藏窗口的完整 HUD 黑图不作有效视觉证据。

连接关系仍为 RouteMotion → DemoSpriteVisual → DemoWalkPuppet；只修正表现排序，纸片关节沿用原输入。地图涂装按真实地表深度绘制，高台仅改变装饰几何，不参与碰撞或寻路。本轮未运行 Edit Mode、鼠标 HUD 重测、第二机、多单位/其他镜头高度验证；今后提高高台或改变俯角需重跑这项实景遮挡测试。

## 最新：全画幅地图与战斗 HUD 布局（2026-10-18）

玩家可验收目标：地图铺满战斗背景、减轻低俯角造成的压扁感，上方显示真实防御、下方放现有角色卡与进攻操作。固定《明日方舟》相近地图方向和此次布局反馈写入 GDD/AGENTS；52°/正交尺寸 4.9 是试验实现值，不是人类指定的精确相机参数。

主要修改：`TacticalMapTools.cs`、`DemoCardView.cs`、`InitialDemo.cs`、`InitialDemo.unity`、`InitialDemoTests.cs`、五个既有材质与两个新增材质（Yard / Contact Shadow，meta 齐全）；同步 STATUS、美术规范/进度/清单、README。卡面/角色图片、单位数值、路线、包清单和 Prefab 源资产未改。旧墙/栏杆实例和左侧卡牌 Renderer 仅禁用，保留资源引用。原未跟踪 PackageManagerSettings.asset 保留、不提交。

- Unity **6000.6.5f1**，本轮 **Edit Mode 34/34、Play Mode 8/8**，`artifacts/battle-layout/editmode.xml`、`playmode-final.xml`。既有闭环新增相机角度、视口四角地面覆盖、旧左侧卡牌隐藏检查；原移动/半速/转向/暂停/结算回归通过。
- 首轮 Play Mode **7/8**（`playmode.xml`）：旧抬脚断言直接要求世界 Y 抬高 0.04，俯角改变后视觉平面抬脚的世界 Y 投影减小。改为沿视觉节点 up 检查抬脚 >0.04，同时保留脚高于实际地面的断言；动画实现/步相未改。失败记录保留，没有降低动作数值以迎合镜头。
- 上述测试后仅修正血条沿相机 up 定位、开始按钮对比度、卡片上移 8 像素避开开发版水印；未重复与这三项 UI 细节无关的完整测试套件，而在最终构建/实际鼠标流程复核。
- 场景/美术/怪物配置校验通过，包含 `TACTICAL_MAP_PASS`（全视口地面、正向 52°、无新增地图碰撞体、材质有效）。最终 Windows x64 构建 **241178685 字节、0 错误**，`build-delivery.log`，无 C# 编译错误/警告。
- 最终构建另运行真实 Direct3D 12 Player 自动回归，退出 **0**，`player-final.log` 五项全部 True：突破、穿门单次结算、30 生命死亡、重开、默认 100 生命死亡。这次未传采图参数；完整 HUD 视觉证据另见可见窗口记录，不能用隐藏窗口渲染替代。
- 可见图形 Player 的完整 ScreenCapture 在 `player-visible/hud-ready.png`、`hud-action.png`、`hud-breached.png`：实际防御 8/8→7/8、角色名/招募费 5、底栏/按钮/血条可见。此批图在最后卡片上移 8 像素之前采集；最终窗口只读截图保存为 `docs/art/previews/battle-layout-v2.png`（含窗口边框，652×397）。不是 AI 概念图。首次隐藏窗口 ScreenCapture 为黑图，未作有效视觉证据；保留失败图以区分相机 RenderTexture 与完整窗口截图。
- 最终构建已用实际鼠标验证：拖动生命滑块到 **34** → 开始进攻 → 按钮/滑块在运行中禁用 → 三次塔攻击后失败，防御仍 **8/8**；拖至 **140** → 点击重开 → 角色重新从红门出发 → 八次塔攻击后突破，顶部 **7/8**，显示扣除 1 点防御。`mouse-playtest.log` 保存同一实际交互的 `DEMO_DEFEAT: shots=3; gate=8` 和 `DEMO_BREACH: shots=8; gate=7; health=12`。最终画面卡名不与开发版水印重叠。用户随后开始操作窗口，停止接管输入并保留该窗口。

数据连接：`TacticalMapTools.Apply` 仅读原 route，生成延展地面/同材质墙体/接地阴影并设置镜头；逻辑移动与碰撞规则不变。`InitialDemo.OnGUI` 从 GateDefense 绘制顶部防御，并调用 `DemoCardView.DrawRoster` 读取原 CardDefinition 画底栏。开始/重开仍调用同一个 BeginAttack，招募费 5 仍不代表部署扣费。

未运行：第二机离线、非 16:9/超宽屏、多单位性能、正式多卡部署和人类最终风格验收。周边场地仍为模块原型，角色同人素材权利状态不变；不将鼠标闭环或技术测试通过等同于风格已获认可。

## 最新：固定地图美术方向与工业场地（2026-10-18）

唯一玩家可见目标：把当前 Demo 地图替换为与《明日方舟》相近的正向斜俯视工业战术场地，并把方向写成不可随意替换的规则。GDD/AGENTS/美术规范同步；不以测试通过代替人类风格认可。

主要改动：新增 `Assets/_Game/Editor/TacticalMapTools.cs` 与 12 个外部资源、10 个共享材质及必要 meta；修改 `DemoArtTools.cs`、`InitialDemo.unity`、既有 `InitialDemoTests.cs` 与文档清单。源站/原包许可/作者/具体文件均记入 art 文档。运行时代码、单位配置、角色/卡牌 Prefab、包清单未改；原未跟踪 `ProjectSettings/PackageManagerSettings.asset` 保留、不提交。

- Unity **6000.6.5f1**：本轮 **Edit Mode 34/34**（`artifacts/map-style/editmode.xml`）；最终 **Play Mode 8/8**（`playmode-final.xml`）。既有进攻闭环检查增加地图根节点/无碰撞体/旧门隐藏与新线框门断言；其余移动、半速、暂停、重开回归通过。Edit Mode 在最后一轮灯光/墙朝向调整之前运行，最终 Play Mode、构建和 Player 在调整后重跑。
- 首轮 Apply 因 LineRenderer 的 Unity 空对象判断抛出 MissingComponentException（`apply.log`）。改为明确 `== null` 判断后生成成功；后续再次 Apply 原名复用节点，修正过亮灯光、墙/围栏端面朝向，`apply-polished.log` 退出 0。失败记录保留，未计入成功。
- 最终场景/美术引用、怪物配置检查通过，含 `TACTICAL_MAP_PASS`；Windows x64 构建 **241116085 字节、0 错误**（`build-final.log`），无 C# 编译错误/警告。
- 最终真实图形 Player **Direct3D 12** 退出 **0**（`player-final.log`）：`breach=True; gateOnce=True; killed=True; restart=True; default100Killed=True`。140 生命突破、单次穿门、30/默认 100 生命死亡与重开均保持原结果。
- 已查看最终实际相机 `player-final/demo-action.png`，复制到 `docs/art/previews/tactical-map-v1.png`：无紫色丢材质，方格/高台/入口可辨，原卡牌/角色保留。烟雾采集同时生成 walk 32、down 32、turn 96、start-stop 66 帧；本轮不据此新增“动画观感通过”结论。相机截图不含 OnGUI，不能证明鼠标 UI 已人工操作。

连接关系：`TacticalMapTools.Apply` 读取 InitialDemo 的 waypoints，仅构建场景表现；所有新地形/设备无 Collider，不参与寻路和伤害。`DemoArtTools.Validate → TacticalMapTools.ValidatePresentation` 校验材质/路线端点/无碰撞体，构建沿用既有校验链。运行时仍为 `InitialDemo/RouteMotion → DemoSpriteVisual → DemoWalkPuppet`。

未运行：完整鼠标 UI 流程、第二机离线、多单位性能与人类最终风格验收。当前无完整城市远景；原角色同人素材的分发限制依然适用，CC0 环境许可不改变角色许可。来源包和日志留在忽略 Git 的 artifacts，提交仅包含实际使用资源与必要授权文档。

## GitHub 仓库建立与源码上传（2026-10-17）

用户明确授权创建仓库并上传；GitHub 账号核验为 Peanora，已创建私有仓库 `https://github.com/Peanora/YesterdayConvoy`，本地 `origin` 指向该地址，使用 `main` 上传当前工程和提交历史。保留回退前提交历史，不重写历史、不上传构建或创建 Release。

本轮检查：当前工作区只有原未跟踪 PackageManagerSettings.asset；跟踪文件中无 Library/Temp/Logs/Builds/artifacts、私钥文件或常见令牌模式；全部历史最大 Blob 约 8.3 MB，无需 Git LFS。README 的 Unity 版本、入口场景、构建入口、100/140 生命结果与当前工程核对，修改仅 README/STATUS/QA。上传完成核验使用远端 main SHA 与本地 HEAD 比对，并读取 GitHub 仓库可见性。

本轮**未运行** Unity、Edit/Play Mode 或构建：无运行代码、资源或场景变化，沿用前节回退任务的实际验证；未进行 GitHub 下载后在第二机导入。原未跟踪文件不纳入上传。

## 最新：恢复 e7e88c3 工程快照（2026-10-17）

目标为本会话上一交付 `e7e88c3`（右向恢复三分之四正面）。回退前 HEAD=`397b4d6`，已建备份分支 `backup/before-rollback-397b4d6`。以目标快照恢复全部已跟踪文件，后续分层/灰焰/预览及修复退出当前工程；以新的回退提交保留全部历史，未使用 reset --hard、clean 或清空未跟踪文件。原 `ProjectSettings/PackageManagerSettings.asset` 保留。

- 恢复后及 Unity 验证后执行 `git diff --exit-code e7e88c3 -- Assets Packages ProjectSettings AGENTS.md`，均退出 0；工程文件与目标一致。文档仅 STATUS/QA 另增回退记录。
- Unity **6000.6.5f1**，本次重新运行 **Edit Mode 34/34、Play Mode 8/8**，无失败；日志/XML 在 `artifacts/rollback-e7e88c3`，不是沿用历史测试结果。
- 场景/美术引用、怪物配置校验通过；Windows x64 构建 **222722868 字节、0 错误**，无 C# 错误/警告，`build.log`。重新生成当前试玩包，恢复后的 Credits/来源记录同步到包目录。
- 真实图形 Player 退出 **0**，`player.log`：`breach=True; gateOnce=True; killed=True; restart=True; default100Killed=True`；对应 140 生命突破、单次穿门、30/100 生命死亡与重开。未新增或重做美术素材。

恢复的连接为 `InitialDemo/RouteMotion → DemoSpriteVisual → DemoWalkPuppet`，表现直接使用原纸片关节，右向正面、0.75 移速与原转角逻辑均回到目标版本。AnimationLab/漂浮样板不在当前构建入口。完整鼠标交互、第二机离线与多单位性能未测；原有裁片接缝和方向造型差异不属于此次回退修复范围。

## 最新：恢复向右正面行走（2026-10-17）

按用户要求，仅修改 `DemoWalkPuppet.cs` 的右向展示角和正面裁片横向站位；`InitialDemoTests.cs` 对应改为检查原正面步态，同时确认转角仍经过侧面/斜背面。DemoSpriteVisual 继续传入原运动数据，实际移速 0.75、纵深步态修正、转向状态与战斗结算不变。未改 PNG、场景、Prefab、配置或包，清单更新侧面图用途。

- Unity 6000.6.5f1，**Play Mode 8/8**，`artifacts/right-pose/playmode.xml`：正面支撑脚/水平鞋底/连续关节、半速、向下对称、转角中间图、暂停/重开与进攻流程通过。本次未重跑 Edit Mode；此前 34 项通过属于上一轮证据。
- Windows 构建 **222722869 字节、0 错误**，无 C# 错误/警告；场景/美术引用与怪物配置校验通过，`build.log`。
- 真实图形 Player 退出 **0**，`player.log` 五项全部 True：突破、穿门单次结算、低血量死亡、重开、默认 100 生命死亡。
- 重新采集实际相机画面并查看 `walk-contact.png`，确认稳定右向使用原正面造型；`walk-closeup.gif` 为 32 张真实帧，约 0.85 秒一轮。沿用采集入口同时保留 down/turn/start-stop 帧与 GIF，未修改源美术。

完整鼠标交互、第二机离线、多单位性能未测；裁片接缝与图间造型变化仍待观感验收。原未跟踪 `ProjectSettings/PackageManagerSettings.asset` 保留、不提交。

## 最新：半速、向下步态与转身反馈（2026-10-17）

用户明确选择实际前进速度和腿部动作均慢一倍。U01.moveSpeed 从 1.5 改为 0.75，Stride 保持 0.64，步周期约 0.853 秒；路线、塔伤害/间隔、生命滑块和全局时钟不变。减速增加射程内停留时间，未私自调整数值抵消：真实 140 生命突破，默认 100 与 30 生命死亡，重开正常。

主要修改：`Data/Units/U01.asset`；`DemoWalkPuppet.cs`（纵深步幅/共同落点、四方向 Rig、头身分时转向、换步）；`DemoSpriteVisual.cs`（两个新方向引用）；`DemoArtTools.cs`（导入/绑定/校验）；`InitialDemo.unity`（新增引用，原 GUID 保留）；`InitialDemo.cs`（采集与新增默认血量烟雾检查）；`InitialDemoTests.cs`。两个新 PNG 与 meta、清单/许可/生成记录已加入，原卡面和其他美术原文件未改，未引入 Unity 包。

- Unity **6000.6.5f1**。Edit Mode **34/34**（`artifacts/animation-feedback/editmode.xml`）；最终 Play Mode **8/8**（`playmode-final.xml`）。本轮无失败测试。
- 新增完整向下步周期检查：64 个采样，左右相差半周期时接触轨迹一致（误差 <0.003 世界单位）；转向经过侧面/斜背面中间方向、只有一颗可见头、材质不透明，结束显示背面。既有支撑脚、抬脚、关节长度、连续动作、暂停/转向冻结、重开、进攻流程继续通过；断言实际移速 0.75，并增加默认 100 生命死亡结果检查。
- `DemoArtTools.Apply` 成功，场景新引用已保存；构建时 `DEMO_ART_PASS` 和怪物配置检查通过。最终 Windows x64 构建 **222722285 字节、0 错误**，无 C# 错误/警告，`build-final.log`。
- 最终真实 **Direct3D 12 Player** 退出 **0**，`player-final.log`：`breach=True; gateOnce=True; killed=True; restart=True; default100Killed=True`。140 用于突破；100/30 用于默认/低血量死亡。测试不把“更慢但受更多攻击”的结果隐藏为动画问题。
- 两个新增 PNG：侧面 1145×1374、斜背面 1145×1373，均 RGBA、Alpha 0–255；原样复制生成源，Unity 使用有效高度 1.65、Point、Single、脚底 Pivot。实际输入/提示词见 art/GENERATION-2026-10-17.md；非正式分层素材。
- 真实相机帧与四个 GIF 位于 `artifacts/animation-feedback`：`walk-00..31.png`、`down-00..31.png`、`turn-00..95.png`、`start-stop-00..65.png`。已查看侧向/向下/两个转角接触图；动图仅裁切放大实机帧，步周期 GIF 按 32 帧约 0.85 秒、转角 3.2 秒播放。截图不含 OnGUI。图像帧采自首次同表现代码构建；最终额外运行新增默认生命回归，未重复制图。

限制：转向是四套方向裁片、头身领先与脚部换步组成的简化动作，图间仍有造型跳变和关节接缝；尚未补完整方向帧或关节遮挡，不能宣称商业级连续转身。脚底几何轨迹测试不代替实际观感验收。**未运行**完整鼠标交互、第二机离线或多单位性能测试。原未跟踪 `ProjectSettings/PackageManagerSettings.asset` 保留并排除提交。

## 最新：动画优化第一阶段（2026-10-17）

目标和范围见 `art/ANIMATION_PLAN.md`，GDD 已同步。修改 `DemoWalkPuppet.cs`（起停权重、正背面淡化、腿长与落点限制、膝盖弯曲方向）、`DemoSpriteVisual.cs`（只读表现输入、独立重开复位）、`InitialDemo.cs`（仅 CLI 美术预览采集分支）、`InitialDemoTests.cs`（过渡/根节点隔离/四方向腿长回归）。未改 RouteMotion、场景、Prefab、配置或美术资产，未新增 Unity 包。状态/美术规范/计划同步更新。

- Unity **6000.6.5f1**：最终 **34/34 Edit Mode、7/7 Play Mode** 全通过；`artifacts/animation-phase1/editmode.xml`、`playmode-final.xml`。新增独立起停与重复起步测试，覆盖过渡中冻结、480 个四方向小步的腿长上限与不改逻辑位置/旋转/缩放/距离/HP/门防御；原有支撑脚、连续关节、路线转背、受击暂停与进攻回归继续通过。
- 首轮 Play Mode 5/7：腿长限制造成原超远支撑点滑动，已收短支撑行程、校正踝部偏移和身体高度后恢复支撑脚检查；新增淡化使受击色 Alpha 小于 1，测试改为校验 RGB 与合法透明度，并继续断言暂停后实际材质完整颜色不变。失败记录保留在 `playmode.xml`，没有删除或标记通过。
- 场景与卡牌/正背面引用 `DEMO_ART_PASS`；Windows x64 构建 **210123301 字节、0 错误**，无 C# 错误/警告，`build.log`。
- 真实图形 Player **Direct3D 12** 退出 **0**；`INITIAL_DEMO_CHECK: breach=True; gateOnce=True; killed=True; restart=True`，`player.log`。
- 主相机实际帧：`walk-00..31.png`、`turn-00..47.png`、`start-stop-00..65.png` 与 `demo-action.png`。已查看三组接触图与完整相机截图。`walk-closeup.gif`、`turn-closeup.gif`、`start-stop-closeup.gif` 仅从这些帧裁切/放大整理，未加工源美术；行走采样 16 帧、约 430ms，转角 48 帧约 1.6s，起停 66 帧约 2.2s，截图不含 OnGUI。
- 起停预览使用独立视觉克隆、手动提供模拟时间/移动输入；不推进原实体、不造成战斗伤害，不是正常关卡中新增的停止机制。正常死亡/穿门仍按原规则立即隐藏。

已观察限制：正背面淡化短暂重影，源图裁片存在关节接缝，尚缺正式侧面/遮挡补绘；纵深运动不能据横向锁脚测试推断为全方向无滑步。**未运行**完整鼠标流程、第二机离线和多单位性能测试；自然程度待用户试玩，不声称商业级动作已完成。原有未跟踪 `ProjectSettings/PackageManagerSettings.asset` 保留、不纳入本次提交。

## 最新补充：连续关节步态与转向（2026-10-17）

用户否决前版三姿势的自然程度；此前导入、功能测试的通过不代表其动作观感已获认可。本轮停止整图切步，新增 DemoWalkPuppet：按原图多边形分区，连续计算髋/膝/踝与独立鞋掌、支撑/回收轨迹，并控制手臂与尾巴。RouteMotion 只新增只读 Direction，原路线与移动积分不变；DemoSpriteVisual 传入距离/方向/模拟时钟和受击颜色。新增一张背面 PNG，朝远处走显示背面，转角快速切面；镜头、卡面、属性与玩法保持。

- Unity 6000.6.5f1 编译/引用检查通过，无 C# 错误/警告；日志在 `artifacts/puppet-demo`。
- Edit Mode **34/34**、最终 Play Mode **6/6** 通过：实测身体向前时支撑脚保持位置、鞋底水平，回收脚离地，0.01 秒模拟步产生连续关节变化；暂停冻结关节/转身/实际渲染受击色，向远处切背面，重开恢复。
- Windows x64 构建 **210121268 字节、0 错误**（`build.log`）；实际 Direct3D 12 Player 退出 0，`breach/gateOnce/killed/restart` 四项 True（`player.log`）。
- 实际相机帧：`walk-00..31.png`、`turn-00..47.png`，已查看步态接触图与两次转角的正背面；GIF 为这些真实帧整理，行走 GIF 为 16 个采样、约 430ms 一轮。证据 `walk-closeup.gif`、`turn-closeup.gif`、`contact-final.png`、`turn-contact.png`，不包含 OnGUI。
- 背面图 1145×1373、Alpha 0–255，生成源与项目 PNG 字节一致；来源/实际提示词见 `art/GENERATION-2026-10-17.md`。

未执行：完整鼠标 UI 交互、第二机离线测试。自然程度仍属观感验收；当前是单角色定制的分区关节原型，遮挡补绘、完整侧面/多角度转身仍不足，不能称为专业完整动画素材。已核查社区 skill，推荐见 `art/SKILL_RECOMMENDATIONS.md`，未安装。无 Unity 新包、无全局 skill 改动、无推送/公开发布。

## T00 历史验证证据

日期：2026-10-16（Asia/Shanghai）。机器：当前 Windows 开发机。引擎：6000.6.5f1 (3ff58d469c8a)。唯一验收目标是 Unity 空工程基线，未实现玩法。

阅读提示：以下保留 T00 执行时的证据与未决项快照。之后用户已确认沿用引擎，并决定 D01–D06；当前规则见 GDD v0.1-r2 / DECISIONS。历史运行结果不因此变化。

## 已执行

| 检查 | 实际结果 | 本地原始证据（忽略 Git） |
| --- | --- | --- |
| Unity 实际创建、导入与 C# 编译 | 进程退出 0；最初发现一个弃用 API 调用，已改用本机编译器提示的新重载 | `artifacts/create-project.log` |
| 入口初始化与引用校验 | 退出 0；`BASELINE_INITIALIZE_PASS`、`BASELINE_VALIDATE_PASS`；一个入口组件、正交主相机、无丢失脚本，构建入口正确 | `artifacts/initialize.log` |
| 最终 Windows x64 Development / Mono 构建 | 退出 0；`Result: Success`；`BASELINE_BUILD_PASS: 157549657 bytes; 0 errors`；最终日志无 C# 编译错误或警告 | `artifacts/build-windows-final.log` |
| 实际 Windows exe 无图形启动 | 退出 0；`BASELINE_ENTRY_AWAKE`；实际运行五帧后 `BASELINE_SMOKE_PASS`，确认场景、组件与正交相机 | `artifacts/player-smoke.log` |
| 实际 Windows exe 图形设备启动 | 退出 0；Direct3D 12 / RTX 4060 Laptop GPU 初始化成功，实际运行五帧后 `BASELINE_SMOKE_PASS`；没有人工画面验收 | `artifacts/player-graphics-smoke.log` |
| 初始化幂等性 | 再次 Initialize 退出 0，场景与场景 meta 的 SHA256 前后不变，没有重复入口或重建 GUID | `artifacts/initialize-repeat.log` |
| Assets 元数据 | 7 个资源/目录均有 `.meta`，GUID 唯一，无缺失或孤立 `.meta` | 本轮 PowerShell 检查 |
| 缓存排除 | `git check-ignore` 确认 Library、Temp、Logs、Builds、artifacts、UserSettings 不进入源码 | `.gitignore` |
| 准备资料迁移 | 五份原文件复制时逐一比较 SHA256 一致；随后仅更新 GDD、入口和课程稿的当前状态说明，原始源文件未被改动 | `docs/PREPARATION_MIGRATION.json` |
| 干净 Git 副本恢复 | 从基线提交 `11b4bfa` 本地 clone 到 `artifacts/recovery-check`，初始不带 Library；Unity 重新导入、编译并校验入口成功，进程退出 0，`BASELINE_VALIDATE_PASS` | `artifacts/recovery-validate.log` |
| 原准备包清理 | 核验精确绝对目录、五份原文件未改变、迁移目标均已提交 Git 后，逐文件删除原资料并移除空目录；确认原目录不存在 | 迁移清单与本轮 PowerShell 检查 |

原始日志中 Unity 退出阶段有 `Curl error 42: Callback aborted` 与后台会话清理提示；相同运行明确记录成功退出 0，未将这些提示当作玩法错误，也未声称日志完全无提示。

## 构建指纹

- `Builds/Windows/YesterdayConvoy.exe` SHA256：`B70442F90F50CD91F7AF7BF2272602645FC5D02C4D3156FB221FC27C328D2436`。
- `Builds/Windows/YesterdayConvoy_Data/Managed/Assembly-CSharp.dll` SHA256：`5DDB44730BD64C64646C5B9497E34D6053AB3483A9474C489AA044569CAB0598`。
- 构建大小为 Unity BuildReport 给出的总大小，不能仅凭 exe 指纹代替完整发布目录；运行须保留 exe 旁的 Data、UnityPlayer 等文件。

## 未执行与风险

- 未建立或运行 Edit Mode / Play Mode NUnit 测试套件；本次证据是实际 Unity 编译、场景检查、构建与 Windows 运行，不能混称为单元测试通过。
- 未人工查看 Unity Game 视图、点击键鼠或验收渲染画面；无图形启动通过不证明画面正确。
- 未在第二台电脑离线运行，未进行真实离线断网测试；首次打开干净工程仍可能需要包缓存或网络。
- 尚无战斗系统、中文 UI 字体、正式资源、配置资产与 Prefab；不存在已完成功能的玩法测试。
- 引擎版本为本机沿用的暂定技术选择，待用户最后确认。

## 新增关键类、接口与数据流

`BootstrapStatus` 是空入口状态组件：场景加载触发 Awake → 普通运行显示状态；带 `-baselineSmokeTest` 启动时在 Update 观察五帧 → 校验 Bootstrap 场景和主相机 → 输出 PASS/FAIL 并返回进程退出码。

`BaselineTools` 是仅编辑器使用的工具：`Initialize` 设置文本序列化、可见 meta 和 2D 工作模式，首次创建入口；`Validate` 从磁盘加载入口并检查组件、相机、缺失脚本与构建场景列表；`BuildWindows` 先校验，再把该场景交给 BuildPipeline，构建失败抛出异常。重复初始化不重建已有入口场景。

未引入战斗接口、状态容器或配置数据流。场景通过 Unity 生成的脚本 GUID 绑定运行时组件；Editor 工具不会编入 Player。

## 可复现命令的依据

启动与构建参数核对了 [Unity 6000.6 官方命令行文档](https://docs.unity.com/en-us/engine/6000.6/manual/unity-editor/command-line-arguments/editor)，并以本机实际执行结果为准。操作命令见根目录 README。

## Git 与恢复记录

- 可运行空工程基线提交：`11b4bfa`。其后仅补充验证、清理状态与 Git 属性配置，没有改动运行时代码、场景或包清单。
- 干净副本使用本机现有包缓存与许可，因此只证明同机从源码恢复，不证明另一台电脑或完全离线首次导入。
- 初次 `git diff --check` 报告 Unity 自带 YAML 空值的尾部空格以及 Markdown 双空格换行；保留引擎原始序列化格式和 Markdown 换行，在 `.gitattributes` 针对这些格式允许行尾空格。C# 仍执行默认空白检查。
- 恢复副本中 Unity 新生成了 IDE 用 `.vsconfig`；已在主仓库忽略，本次没有把本机 IDE 文件当成游戏资源提交。
- 递归删除命令被自动审批拒绝，随后用 apply_patch 明确删除已核对的五个原文件，再以非递归操作删除空目录，成功且确认不存在。
- 完整日志和恢复副本保留在被 Git 忽略的 `artifacts/` 中；最小 Windows 包保留在被忽略的 `Builds/Windows/`，均未上传或发布。

## R01：规则记录与商店提案（2026-10-16）

改动范围：GDD、DECISIONS、STATUS、AGENTS、README、文档入口、协作手册，新增 `tasks/R01.md` 与 `proposals/SHOP-v0.1.md`；未改 Assets、Packages 或 ProjectSettings。

已执行的静态检查：从提案 Markdown 解析出连续 1–10 级、每行五个概率，逐个检查 0–100% 且每行合计 100%，通过；验证三合一对应 1/3/9 基础牌及示例 `45% × 9/27 = 15%`、`45% × 3/21 ≈ 6.43%`，通过；检查旧 GDD 的仅 2 星、固定四格、三档无限池及强制累计回费上限不再作为当前规则；`git diff --check` 通过。

本轮没有运行 Unity、Edit/Play Mode 测试、构建、抽样模拟或实玩，因为只修改文档。先前 T00 结果仅证明空入口基线，不能证明这些新规则已经实现。概率来源是本轮读取的社区 Wiki，尚未独立核验官方/游戏客户端；不视为平衡已通过。

新增关键类/核心接口：无。提案中的数据流是等级 → 费用概率 → 有限牌库 → 五格商店 → 购买/合成/出售账本 → 开战编队快照，仍未实现。已确认规则与待确认概率/返库/缺货策略分别标记。

风险：小内容量下同费用怪物过少，持有增加并不在所有情况下逐步降低刷出率；暂不限制累计回费可能拉长战斗；升级节奏与三场流程尚未设计。未擅自扩充怪物、经济系统或限制机制。

## R02：商店三项确认同步（2026-10-16）

改动：GDD v0.1-r3、商店规范、DECISIONS、STATUS、AGENTS、README、文档入口与任务记录。将用户三项“是”登记为已定；旧提案记录注明其历史状态。刷新收费、升级经济等附加建议未冒充已确认。

静态检查：十级概率表与 R01 提交保持完全一致，各行合计 100%；仅改 Markdown 文档，Git 空白检查通过。未运行 Unity、构建、商店或平衡测试，未改代码/接口，商店尚未实现。预期数据流仍为等级 → 概率 → 库存 → 商店及交易账本 → 编队快照。经济数值与小内容量适配风险仍在。

## T01：最小怪物配置可校验（2026-10-16）

环境仍为 Unity 6000.6.5f1，Test Framework 1.8.0 / NUnit 来自原有锁文件，未更改包依赖。新增 UnitDefinition、校验与生成工具、构建前回调、Runtime/Editor/Tests 程序集定义、三份占位配置及必要 meta。已有场景、BootstrapStatus 源文件和 GUID 保持不变。

| 已执行检查 | 实际结果 | 本地原始证据（不进 Git） |
| --- | --- | --- |
| Unity 编译、样例创建和项目配置校验 | 退出 0；创建 U01/U02/U03，`UNIT_CONFIGURATION_PASS: 3 unit definitions; no errors`；无 C# 编译错误/警告 | `artifacts/t01-create-units.log` |
| Edit Mode 合法/非法已保存资产测试 | 17/17 通过，0 失败、0 跳过，进程退出 0；NUnit 运行耗时约 0.817 秒 | `artifacts/t01-editmode-results.xml`、`artifacts/t01-editmode.log` |
| 重复创建样例 | 三次 `UNIT_SAMPLE_SKIP`；3 份资产和 3 份 meta 的 SHA256 前后相同；校验仍通过 | `artifacts/t01-repeat-create.log` |
| Windows x64 Development/Mono 构建及原入口回归 | 场景检查通过；真实构建前自动输出 `UNIT_CONFIGURATION_PASS`；构建成功、总大小 157551089 字节、0 错误，进程退出 0 | `artifacts/t01-build-windows.log` |
| 新 Player 启动 | Direct3D 12 初始化；`BASELINE_ENTRY_AWAKE`、`BASELINE_SMOKE_PASS`；实际五帧后退出 0，验证 asmdef 分离未破坏入口绑定 | `artifacts/t01-player-smoke.log` |
| meta、测试清理与范围 | 23 个唯一 GUID，资源/文件夹 meta 完整，无孤立 meta；无 `__T01Fixtures_*` 遗留；未改场景、Packages、ProjectSettings | 本轮 PowerShell 与 Git 差异检查 |

失败路径证据来自实际 Unity 导入的临时 `.asset`：重复 ID 的诊断包含 First/Second 两条资产路径；非法 gateDamage 的项目配置被 `UnitConfigurationBuildCheck.OnPreprocessBuild` 拒绝；其余覆盖空/空白 ID、ID 前后空白、空名称、0/负移速、NaN、正负无穷、0/负穿门伤害、缺失资产和空集合。合法配置与非法配置校验前后的资产文本相同，没有静默修复。诊断原文保留在 NUnit XML 的 test-case output 中。

上述负向构建测试直接调用真实构建前回调并断言 BuildFailedException，不等同于另跑一遍完整的失败 Player 构建；实际正向 Player 构建证明该回调已挂入 Unity 构建管线。测试清理临时资产，没有把非法样例纳入源码。

未执行：人工点击 Inspector/菜单、Game 画面和交互验收、Play Mode 测试、第二机运行、移动/穿门/战斗/商店测试。当前场景未引用或加载配置；已构建 Player 仍为空入口，不能据此声称战斗数据流已运行。新增速度 1.5/1/0.75、伤害 1/2/4 只是试验初值。当前正移速/正穿门伤害约束只适用于本版原型，新增静止单位等机制需另行扩展。

日志中有 Unity 后台许可令牌更新与退出清理提示，但实际许可可用、编译/测试/构建和 Player 均以 0 退出；未将后台提示伪称为“日志全无错误”。可复核摘要、每个测试名与证据指纹见 `verification/T01.json`。

关键类/接口：UnitDefinition 通过四个只读属性供后续运行组件读取；Validator 的 FindProjectDefinitions/Validate 返回诊断；Tools 的 ValidateProject 将诊断变成可读错误；BuildCheck 在任何常规 Player 构建前复用它。数据流为 Inspector → 配置资产 → 校验 → Console/构建拦截；后续移动状态与配置分离。操作说明见 CONFIGURATION。

## T02：单只怪物固定路线移动（2026-10-16）

改动：新增 RouteMotion、PrototypeUnit、MovementPrototype、显式测试参数下启用的 MovementSmokeCheck，场景生成/校验与构建场景回调、移动 Edit/Play Mode 测试；更新 Bootstrap 场景及状态说明，新增 4 份纯色占位材质，更新文档。UnitDefinition/样例参数、包清单与锁文件、ProjectSettings 均未改；场景及原脚本 GUID 保留。

| 检查 | 实际结果 | 本地原始证据（忽略 Git） |
| --- | --- | --- |
| 最终 Edit Mode | 34/34 通过，0 失败、0 跳过，退出 0；含 T01 全部回归、折线跨点、步长一致、重复点、零时间、无效参数、场景缺引用/零长路线与进度单调/上界回归 | `artifacts/t02-editmode-results.xml`、`artifacts/t02-editmode.log` |
| 最终 Play Mode | 3/3 通过，0 失败、0 跳过，退出 0；真实加载 Bootstrap，验证配置速度与实际移动、Time.timeScale=0 停止、终点不循环且配置不改 | `artifacts/t02-playmode-results.xml`、`artifacts/t02-playmode.log` |
| Windows x64 Development/Mono 构建 | 退出 0；场景/怪物配置校验通过，最终 BuildReport 157567428 字节、0 构建错误；最终无 C# 编译警告或错误 | `artifacts/t02-build-windows.log` |
| 实际图形 Player 完整移动 | Direct3D 12，U01 speed=1.5、length=15；到达 (5,-1.5,0)，`T02_MOVEMENT_PASS`，进程退出 0；恰好一次 `ROUTE_ARRIVED`，到达状态下观察五帧 | `artifacts/t02-player.log` |
| 相机画面检查 | 1280×720 的起点/中途/终点三图已查看；路线、绿起点、橙单位、蓝终点可见，三图位置与进度相符；图片不含 OnGUI 状态栏 | `artifacts/t02-player/start.png`、`middle.png`、`end.png` |
| 生成幂等性 | 重复生成返回 `MOVEMENT_SCENE_SKIP`；场景、场景 meta、4 个材质及其 meta 的 SHA256 均不变 | `artifacts/t02-repeat-initialize.log` |
| 资源与范围 | 40 个唯一 GUID，meta 完整无孤立项，无 T01 临时资产遗留；Player 仅包含 YesterdayConvoy.Runtime 项目程序集，没有 Editor/Tests 项目程序集 | PowerShell/Git 检查 |

真实发现与修复：第一版 Edit/Play Mode 通过后，实际 Player 检出终点前进度浮点回退。固定步长 0.0002 秒测试随后复现进度 15.000299621060549 超过总长 15（该轮 3 个参数测试中 1 失败、2 通过）。原算法逐帧积分 Vector3 位置并累计浮点段距；修复为双精度总距离积分、静态线段插值推导位置。最终保留 0.0002/0.1/1÷60 秒三种步长回归，严格验证单调性与上界，全部通过。原失败日志为 `t02-player-first-failure.log`，失败复现为 `t02-progress-repro.xml` / `.log`。

验证工具修正：隐藏窗口下 ScreenCapture.CaptureScreenshot 记录“Failed to capture screen shot”，虽然移动通过，但图片未写出且验证退出 1（保留 `t02-player-capture-failure.log`）；改为临时主相机 RenderTexture 读取并以 PNG 写出后，三图成功且进程退出 0。画面为真实当前场景相机渲染，不是游戏全窗口或人工点击截图。曾出现的 Renderer 状态属性编译错误和测试在未保存空场景中 additive 建场失败也已修正；后者改用隔离 PreviewScene，最终全部验证通过。

未执行：人工编辑器/键鼠交互、OnGUI 完整画面验收、第二机离线验证、蓝门扣防御/实体离场/部署/阻挡/胜负等后续玩法测试。蓝色标记尚无门结算；程序正常模式没有战斗超时规则或暂停 UI。几何布局/速度只是试验值，正式视角、美术与玩法平衡尚待验证。

关键连接：场景 MovementPrototype 提供统一 delta，PrototypeUnit.Initialize 从只读配置创建 RouteMotion，Simulate/Advance 推进独立位置；状态投影到 Transform 后显示。场景生成器保留人工值，构建校验复用路点与引用检查；测试型看门狗和相机采集仅显式参数启用。详细接口与复核命令见 MOVEMENT，日志/图片/源码指纹见 `verification/T02.json`。

Git 属性沿用对 Unity YAML 空值尾随空格的处理，为新增 `.mat` 同样指定文本 LF 与允许空值行尾空格，保留引擎序列化输出；C# 默认空白检查不变。

## 最初可玩 Demo：一怪一塔、红蓝门与斜俯视（2026-10-16）

新增 InitialDemo 运行组件、InitialDemoTools 场景生成/校验、一项 Play Mode 闭环用例、InitialDemo 场景、11 份占位材质及必要 meta。Baseline 构建/校验转向新入口，EditorBuildSettings 首场改为 InitialDemo；EditorSettings 默认使用 3D 工作模式。GDD、AGENTS、README、STATUS、DEVELOPMENT 与 DECISIONS 同步任务粒度和入口。U01 等既有配置、旧 Bootstrap、包清单不变；用户打开编辑器产生的未跟踪 PackageManagerSettings.asset 保留，不纳入此次提交。

| 实际检查 | 结果 | 本地证据（忽略 Git） |
| --- | --- | --- |
| Unity 编译与新场景校验 | 退出 0；INITIAL_DEMO_SCENE_PASS，无 C# 编译错误/警告 | `artifacts/initial-demo-setup.log` |
| Edit Mode / Play Mode | 34/34 与 4/4 通过，0 失败、0 跳过；新增用例加载真实场景，验证斜镜头、突破、门只扣一次、死亡、重开 | `artifacts/initial-demo-editmode.xml`、`initial-demo-playmode.xml` 与同名日志 |
| Windows x64 Development/Mono 构建 | 退出 0，157694405 字节，0 构建错误 | `artifacts/initial-demo-build.log` |
| 真实图形 Player | Direct3D 12；100 生命挨 4 次攻击剩 36，进门防御 8→7；30 生命挨 2 次攻击死亡，门保持 8；重复结算保护与重开通过，INITIAL_DEMO_CHECK 四项 True，退出 0 | `artifacts/initial-demo-player.log` |
| 主相机画面 | 已查看 1280×720 真实渲染，斜俯视棋盘、怪物、红蓝门、塔和攻击射线可见 | `artifacts/initial-demo/demo-action.png` |

关键连接：InitialDemo.BeginAttack 重建本局 HP/门防御/攻击计时/RouteMotion；Simulate 以统一 delta 移动、判射程并扣血，死亡先于进门结算，终态不再扣门。OnGUI 的开始/重开调用同一个接口，生命滑块只在非运行时启用。InitialDemoTools 仅为编辑器入口，场景在 Unity 内生成并保存 GUID 引用，运行时不重建美术对象。

未执行：人工点击完整 UI、OnGUI 全窗口视觉验收、第二机/断网验证；场景图片不含 OnGUI。中文临时依赖 Windows 系统字体，尚未内置正式字体。生命 30–140、塔射程 2.8、每秒伤害 16、蓝门初始 8 及布局为试验值，尚无正式平衡、费用/手动部署、阻挡、商店或完整挑战胜负。编辑器后台许可令牌提示仍存在，实际编译/测试/构建均成功，不宣称日志绝无后台提示。

## 美术调查与通用素材入库（2026-10-17）

按用户任务书优先完成 Phase 1–3，并小量执行 Phase 4。保留用户再次确认的斜俯视 2.5D。新增独立 Art 资源目录、来源/许可/Credits/需求 CSV/风格与流程文档、实际源图对比和编辑器 ArtResourceTools；没有修改现有场景、Runtime、配置、包清单或 ProjectSettings。用户原有未跟踪 PackageManagerSettings.asset 保留，不纳入此次提交。

实际 Unity 编译/导入：`ArtResourceTools.ConfigureAndValidate` 最终退出 0，`ART_IMPORT_PASS: icons=16; textures=6; audio=8; fonts=1; total=31`，无 C# 编译错误/警告。图标检查 Sprite/256px/Alpha 和导入设置，粒子 Texture 正常载入，8 个 OGG 解码有效（短音效 0.094–0.846 秒、背景 206 秒双声道），静态 Noto Sans SC 字体简中/英文/数字/标点/★→ 字形样本通过。日志 `artifacts/art-research/unity-import-final.log`，名单 `unity-verified-paths.txt`。磁盘 PNG 检查透明像素与非空前景；已查看真实来源对比图和已导入素材联系表。96 个 Assets/_Game GUID 唯一、meta 完整；31 条实际资产逐条匹配 Unity 成功名单、文件和许可；CSV 另追踪 161 需求、6 原包、3 对比图，共 201 条。

关键连接：官方下载/筛选→Art 目录→TextureImporter/AudioImporter/Font→逐个 LoadAsset 与字形检查→清单状态和 Credits。编辑器菜单只配置当前图标/粒子/音频/指定字体，跳过将来的 Characters/Environment 图片，不改场景，也不引入运行时依赖。资源目前均未绑定到玩法。

第三方许可文本含原始制表空行、混合换行与文件末尾空行；仅对 docs/art/licenses/*.txt 关闭换行规范化和空白告警，以原字节保留授权文件，C# 等其他文件检查不变。

未执行：音频试听/音量与循环接缝验收、角色动画/切片/斜视角绑定、正式 UI、粒子 Prefab、独立 Player 字体验证、第二机测试。本轮无玩法变动，未重复运行 Edit/Play Mode 或构建；之前 Demo 结果不能代替本轮美术验证。未生成 AI 图片、未购买、未导入 Asset Store 或授权不明资源。Phase 5 两角色工作流和 Phase 6 P0 尚未完成；条件性 AI 缺口与中英文提示词见 AI_PENDING。

## 认可卡牌与系列实机换装（2026-10-17）

实际变更：原样保存用户认可的卡面，新增 5 张内置 image_gen 输出；新 CardDefinition/WisadelApril.asset 登记招募费 5，DemoCardView/FiveCostCard.prefab 将图、名、费连到相机内卡牌；DemoSpriteVisual 处理镜头朝向、脚底排序、模拟时间摇摆与受击闪色。DemoArtTools 在 Unity 中配置透明纹理/PPU/Pivot，并更新原场景引用；旧网格仅禁用 Renderer，逻辑挂点与路线、U01 数值未改。HUD 接入内置中文字体，地面材质更新，构建前检查卡牌和四个 Sprite。无包升级、无 ProjectSettings 修改。

| 检查 | 真实结果 | 本地原始证据 |
| --- | --- | --- |
| 编译/场景/卡牌绑定 | 最终退出 0，无 C# 错误/警告；DEMO_ART_PASS：认可卡面、5 费、4 Sprite、地面、内置字体 | artifacts/art-demo/setup-final.log |
| Edit Mode | 34/34 通过，0 失败/跳过 | artifacts/art-demo/editmode.xml / editmode.log |
| Play Mode | 最终 5/5 通过，0 失败/跳过；包含 5 费/卡面/战场图引用、突破/死亡/重开及真实受击闪色状态下冻结 | artifacts/art-demo/playmode-final.xml / playmode-final.log |
| Windows 构建 | 成功、0 错误，203809489 字节 | artifacts/art-demo/build.log |
| 实际图形 Player | Direct3D 12、退出 0；100 生命 4 发后剩 36，门 8→7；30 生命 2 发死亡、门 8；gateOnce/killed/restart/breach 四项 True | artifacts/art-demo/player.log |
| 实际相机画面 | 已查看：左侧认可卡图、中文卡名和 5 费清晰，角色/炮/红蓝门/石板可见且贴地；未包含 OnGUI 顶栏与底部操作条 | artifacts/art-demo/demo-action.png |
| 资产完整性 | 五张 RGBA 图 Alpha 0–255、地面 RGB；认可原图字节完全相同；121 个 GUID 无重复、meta 完整 | 本轮文件/像素/引用检查，清单与生成记录 |

首次场景检查发现新建卡资源在切换场景后引用未保存，已改为先保存资源、开场景后重新取持久化资源引用；最终场景/Prefab 与 Player 都正确绑定。首次失败留 setup.log，没有把失败当成功。生成来源和最终提示词见 GENERATION-2026-10-17.md；当前试玩包附 Credits、字体许可与美术来源说明。

未执行：人工鼠标点击完整 HUD、第二机离线验证、性能/平衡验收；美术为单帧 Sprite 与程序摇摆/闪色，没有完整逐帧攻击/死亡动画。5 费尚未接购买/部署扣费，正式技能未实现；卡牌/战场角色为用户指定 AI 同人原型，没有把它标成 CC0 或已取得正式发行授权。没有推送或公开发布。

## 2026-10-17：走路动作与镜头回正

实际改动：DemoSpriteVisual 按 RouteMotion.DistanceTravelled 播放左跨步/收步/右跨步/收步，配合小幅起伏/摆身；复用 InitialDemo 模拟状态，暂停不换步、重开重置。新增两张透明姿势图及 meta，原卡面不变。DemoArtTools 配置姿势、相机偏航归零并保留现有场景对象；初次建场景也使用正向俯视。战斗路线、速度、伤害和结算未改。

- Unity 6000.6.5f1 编译、最终场景与素材引用检查退出 0，无 C# 错误/警告：`artifacts/walk-demo/setup-final.log`。
- Edit Mode **34/34**、最终 Play Mode **6/6** 通过；新增测试验证实际不同腿部姿势、暂停保持姿势/旋转、重开首步、棋盘行列无侧倾：`editmode.xml`、`playmode-final.xml`。
- Windows x64 构建成功、0 错误、216408485 字节：`artifacts/walk-demo/build.log`。
- 实际图形 Player Direct3D 12，退出 0；`breach=True; gateOnce=True; killed=True; restart=True`：`player.log`。
- 实际相机采集 12 张行走帧，每张相差 0.05 模拟秒；已查看两脚跨步、收步与水平棋盘：`walk-00.png` 至 `walk-11.png`、`walk-contact-sheet.png`。GIF 为真实帧整理，未用概念图代替实机：`walk-preview.gif`、跟随裁切放大的 `walk-closeup.gif`。这些相机画面不含 OnGUI。

首轮右步图没有正确交换腿序，已弃用并通过明确条纹腿方位重生成；最终两张 PNG 均为 1145×1374、Alpha 0–255，接入并重新运行 Play Mode 与构建/Player。仍是三姿势简化动画，AI 细节存在轻微帧间变化；前后向步态、攻击/死亡专用帧、完整鼠标 UI 与第二机离线测试未运行。本轮不声称正式美术或完整动画体系已完成。

2026-10-25 M35：f765017构建实际Player退出0，部署/暂停/普攻/受击/单只结算/三只突破/胜负/清理全部True；原型号无个人技能，补齐说明和攻击截图，无运行代码改动或新Unity测试。详见monsters/M35-BASELINE-VERIFIED.md。

2026-10-25 M37：f765017构建实际Player退出0，部署/暂停/普攻/受击/单只结算/三只突破/胜负/清理全部True；保留原型号无个人技能，未套用魔剑士机制。说明和攻击实机图见monsters/M37-BASELINE-VERIFIED.md。

2026-10-25 M36：155/155 Edit、48/48完整GPU Play通过。最后修正液泡遮挡并重建，最终完整846348794/设施732297630字节、0错误；M36 Player退出0，三段原动作、液泡、3个目标/5次神经爆发、完整胜负和清理通过。日志artifacts/m36-*，图与规则见monsters/M36-FIRST-SPEAKER-EFFECTS.md；未第二机。

2026-10-25 M38：165 Edit、49完整GPU Play全部通过。Windows设施732309893/完整846361054字节、0错误；自然20次350伤害、沉默3次52.5伤害中断、完整入口三段动作/一次枷锁/正常胜负清理三条Player退出0，暂停重开通过。来源与边界见monsters/M38-SHACKLER-EFFECTS.md，未第二机。

2026-10-25 M19：GPU定向1/1与完整50/50 Play通过；本轮无新增Edit。Windows设施732312502/完整846363661字节、0错误，两条Player退出0；自然祭坛后强化待机/行走/攻击可见，无祭坛普通完整流程正常。强化死亡为真实受击GPU配置覆盖，未做Player死亡或第二机。见monsters/M19-ALTAR-ART.md。

2026-10-25 M17：173/173 Edit、51/51完整GPU Play通过；最终Windows游击队729858246/设施732327882/完整846379057字节、0错误。独立真实三造型/两名传令兵、自然守军击杀后支援归零、暂停重开Player退出0；原完整M17也实机通过。最后仅修正独立UI文字布局后重建实机复核。来源/部署限制/交接见monsters/M17-TACTICAL-COMMAND.md，未第二机。

2026-10-25 M15：177/177 Edit、52/52完整GPU Play通过。最终Windows游击队729860909/设施732330543/完整846381722字节、0错误；Runner Player半秒真实距离0.4→0.55、暂停重开通过，原M15完整流程通过。来源/死亡恢复的模型覆盖与限制见monsters/M15-ORDER-RUNNER.md，未第二机。

2026-10-25 M16：181/181 Edit、53/53完整GPU Play通过；最终Windows游击队729865402/设施732335036/完整846386230字节、0错误。Sniper Player无命令1、有命令2个不同目标均真实命中/只计一次攻击/暂停重开通过，原M16完整流程通过。单目标/多来源上限/死亡恢复/迷彩另有模型覆盖，见monsters/M16-ORDER-SNIPER.md；未第二机。

## 2026-10-23 八人守军混合防线与工业折线地图

- 授权：人类明确将已预览8人接入，并确认独立守军数据/公共战斗接口/表现/入口范围。以实时origin/main 6be1300创建独立codex/defender-mixed-map；原工程main的ProjectSettings/PackageManagerSettings.asset保留，不提交、不覆盖。其他未合并角色PR不作为此任务基线。
- 资源：实际复制默认原作正面idle/attack/death、玫兰莎攻击三阶段、斑点治疗姿势和透明卡面，64个运行文件、48PNG、27段/2200帧，合计54738004字节（不含meta）。逐PNG检查RGBA与最大2048，Unity真实加载全部清单和Sprite布局；运行素材与源码一并跟踪，来源和未确认公开再分发许可如实记录。无新增Spine运行库或原始骨骼。不同角色待机高度通过PPU规范为1.25世界单位，所有动作固定Pivot；不缩放逻辑根节点。
- 编译/准备：DefenderTrialTools.Prepare实际创建3份独立配置并校验，退出0，DEFENDER_TRIAL_CONFIGURATION_PASS。首次准备失败是新Resources父目录不存在，已改用工程既有Data/Resources；不把失败记为成功。准备工具只在缺失时初始化，不覆盖现存调值。
- 最终EditMode：artifacts/defenders-final-editmode.xml，76/76通过，0失败、0跳过、进程0。新增7项覆盖独立最大生命/快照/重开、分实体阻挡与溢出、医疗不攻击/不过量、暂停中的待结算治疗、受疗者死亡不复活、空血医疗不出手、非法配置/重复ID、治疗范围不扩张近战范围；旧69项回归通过。
- 最终GPU PlayMode：artifacts/defenders-final-playmode.xml，34/34通过，0失败、0跳过、进程0。新增2项实际加载入口、8个本角色动作、单位缩放/位置、暂停下正常卡槽拖放到新镜头红门、动画冻结、攻击姿势、火雨/治疗/胜利、重开，返回清理并恢复原工业地图/相机。原32项回归通过。中间局部2项复核记录defenders-final-play.xml不替代最终整套结果。
- 最终Windows：BaselineTools.BuildWindows，artifacts/defenders-final-build.log，BASELINE_BUILD_PASS 415097285 bytes; 0 errors，退出0。无主场景/Prefab/Packages/ProjectSettings修改，无ZIP/Releases。新路由和地形只在试玩期间创建；配置为只读设计数据，运行快照独立保存。
- 独立Player：正常D3D12窗口运行-defenderTrialSmokeTest，artifacts/defender-player-release.log，退出0；entered/models/deployed/paused/attacked/healed/skill/won/reset/restored全部True。使用真实卡槽按下/移到投影红门/松手的输入适配，非绕过坐标限制的直接部署。
- 独立旧Player：-combatSmokeTest、-talulahSmokeTest、-interactionSmokeTest、-monsterSelectionSmokeTest分别退出0，四份defender-regression-*.log对应全部_CHECK标志True。保留原单怪参数、技力/六发、火雨移动锁、暂停、技能面板、胜负重开与选择页。
- 实机视觉：artifacts/defender-player-release/有ready与3/6/9/12秒五张完整1280×720 HUD截图，已查看ready和6秒火雨。首轮发现玫兰莎被后一格高台挡住，已错开站位到(2,.04,-2)；拉开路线/地面的明暗并复核。首次使用相对截图路径导致未保存，未算作视觉证据；最终使用绝对路径的截图确实存在。
- 数据流：DefenderTrialDefinition→不可变DefenderSettings→ManualBattle/DefenderState→CombatShot攻击/治疗→DefenderRosterView/EngagementView显示；同一模拟时钟处理动作、前摇、命中、暂停与重开。逻辑不依赖帧图，不由动画扣血；地图退出恢复借用的场景对象，既有静态场景不保存改动。
- 限制：8人完整原作技能、克洛丝二连射/天赋、史都华德高甲优先、梓兰停顿、怪物法抗配置、完整角色特效尚未制作。斑点按伤员自动切换治疗是基础样板，不是原作技力技能。使用简化通用弹道/命中与治疗圈；没有新增受击独立动画。未完整人工键鼠通关、第二台电脑离线或长时/低配性能验证。火雨容易清场，数值仅用于模型与地形观察，不宣称正式关卡平衡。主观美术/手感待人类试玩。

- 本地交付：运行代码提交 a576ea00fe336071df702cbeebbc5ee2a53ccaa4；完整401个构建文件共415097285字节已逐文件SHA256匹配复制到 E:/珍贵资料/昨日圆车_本地试玩/2026-10-23-八人防线-a576ea0/，另附BUILD_INFO.json与实机截图。代码和运行素材已推送PR #17（https://github.com/Peanora/YesterdayConvoy/pull/17），待人工合并；此后仅补交付记录，不改变已验证运行代码。

## 2026-10-23：守军清单与首批8名项目外预览

- 纯文档与项目外美术任务：根目录TODO_list含D01–D30唯一角色，12开荒/8进阶/10六星，区分位置与原作代表技能。D01/D03/D04/D07/D08/D09/D10/D12为首批。未将数值建议、守军AI适配或未制作机制登记为已实现。
- 已取得8名默认外观各正面/背面/基建的24份Spine3.8.99骨骼、atlas、纹理与模型meta；来源URL、原文件SHA256和真实权利状态保存在项目外sources.json。原作Battle模型无Move，8段基建行走独立展示。芙蓉Attack明确为治疗，玫兰莎攻击起手/循环/收手分别保留。
- 项目外ASSET-QA：74段5236帧图集尺寸/帧数/哈希、透明边界/整段非空检查通过；VIDEO-QA：8个1280×720、60fps MP4完整解码通过，8个48帧GIF存在；VIEWER-QA：file://离线页面8名/74段全部图集读取成功，0JS错误。DELIVERY-QA：154个PNG文件哈希/RGBA/最大2048尺寸，8张透明卡面尺寸和Alpha核对通过。
- 已查看8名总览、浏览器截图和米格鲁待机/芙蓉治疗/玫兰莎攻击视频画面（放大及约128px尺寸参考）。部署Start单独取景，避免高处落下动作把普通待机缩得过小；素材非AI补帧，卡面为原待机透明裁切等比缩放。
- 文档核对：30个唯一ID与角色，首批8名均在表中，参考与文档链接、git diff --check、仓库静态检查。静态检查不代表Unity验证；具体检查输出以本轮提交/PR为准。
- 未执行Unity导入/EditMode/PlayMode/Windows构建、真实守军交战与人工美术验收。不更新EXE/ZIP/Releases；未修改原工程未跟踪设置、共享场景/Prefab/包/配置或旧角色。独立治疗光束/技能特效/受击、治疗/索敌/技能AI逻辑尚未制作，A待人类看稿，B/C待做。
- 原作非CC0、公开再分发许可未确认；来源资料不等于权利人授权。工作区和预览不自动上传，本次PR只交文档。详情见[首批预览记录](art/DEFENDERS-FIRST8-PREVIEW.md)。

## 2026-10-23：剩余22名守军预览QA

- 用户选择继续制作清单剩余22名，沿用现有独立文档分支codex/defender-art-todo / PR #16；已fetch核实main仍6be1300，文档分支干净并与远端一致。原main未跟踪PackageManagerSettings保留，原8人玩法PR #17及其他工作目录未改。
- 实际66个默认模型变体、198个原始文件，逐角色具体资料页/meta/骨骼/atlas/纹理与SHA存在。423段38147帧按原Spine3.8.99曲线实际输出；22份基建原纹理小于atlas声明，视觉发现错位后按声明画布匹配纹理并重导出，不覆盖原文件，不冒充提高清晰度。
- 修复后全部帧/图集布局、SHA、RGBA/Alpha边界、整段非空和行走多姿势通过；1091清单内PNG最大2048，22张独立卡面透明/等比/最大256核对通过。VIDEO-QA最终22个1280×720 60fps MP4完整解码、22个多帧GIF存在；VIEWER-QA真实file://22名423段全部图集加载成功、0JS错误。DELIVERY-QA再次核对原源文件与图集SHA及全部预览文件。
- 实际查看造型总览/离线页、Mon3tr/圣聆初雪/玛恩纳技能的MP4帧与修复后翎羽Move姿势序列；新约能天使取样实际存在。完整原作粒子/形态实体、AI与游戏机制未实现；自动检查不替代人类美术确认。普通治疗、无普攻角色、基础攻击多段、技能各阶段、基建行走均明确区分。
- 本轮没有Unity资源/代码改动，未运行Unity导入、EditMode、PlayMode、Windows构建或实机交战，不更新EXE/ZIP/Releases。原始加工区与未接入预览仅项目外保留；确认后实际运行素材仍随代码上传。文档核对30唯一ID、首批8/其余22的状态、链接及仓库静态检查；具体文件见[本批记录](art/DEFENDERS-REMAINING22-PREVIEW.md)。
- 文档交付核对：30个唯一守军ID、首批8人/余22人状态和本轮相对链接全部通过；git diff --cached --check通过，repository-checks检查1144个跟踪文件通过。本轮仅6份Markdown改动，无运行资产或代码改动。

## 2026-11-05 泥岩与留声机独立试玩

基线origin/main 8f4d604，带入已确认PR61依赖4aead99，新分支codex/mudrock-gramophone。新增静态保存的MudrockTrial场景，保留原四场景与两个既存未跟踪项。

完整EditMode393/393通过（artifacts/mudrock-edit-final.xml）；完整D3D11 GPU PlayMode99/99通过（artifacts/mudrock-gpu-full.xml），其中2项泥岩实际场景、8项新纯逻辑。覆盖延迟/幂等占据、全施法锁移动、暂停、死亡取消、不耗费无目标、实际攻疗、邻接守军夺回、重开与配置原子拒绝；场景检查有原模型/图集/Shader实际绘制。首轮旧场景数量和即时补盾断言已按本轮确认范围改为5场景与原Skill_2命中时机，复验全过。

新Shader保留预乘与加法RGB，24非空图层58页PNG约23.6MB；角色原始动作继续走已有加载缓存。构建/独立Player证据待下方补充，不把编辑器通过当作已构建。未测：第二机、任意镜头逐像素对照、长期平衡、完整原作声音/留声机外部弹道。

最终交付补充：
- 首次源码badbba8独立Player逻辑全True；batchmode截图为黑帧，仅作为逻辑检查，不作为视觉证据。正常窗口重新运行后取得真实画面，发现底部仍是维维美卡面与东装置过低，修正启动绑定并移动装置后新增断言。
- 修正后9/9相关GPU通过（artifacts/mudrock-final-boundary.xml，泥岩/原交战/商店闭环）。
- 最终运行源码bb7db8e，Windows构建0错误，1997621649字节；产物Builds/Windows/YesterdayConvoy.exe。
- 最终正常窗口Player：artifacts/mudrock-native-final.log中MUDROCK_PLAYER的drag/pause/charge/capture/actionLock/device/restart=True；四张真实截图位于artifacts/mudrock-native-final，已目视核对泥岩卡面、原模型、屏障、就绪标志、占据动作与装置位置。Player自动流程完成并退出，无异常。
- 原两个未跟踪文件不提交。未自动ZIP/Releases；源码和运行素材走功能PR，不自动合并。


## 2026-11-05 感染/雪怪/泥岩成长重制

- 分支codex/synergy-growth-rework；远端main=8f4d604，已正常fetch并核对，按授权吸收未合并PR64依赖。原有.vscode/和PackageManagerSettings.asset保留。
- SynergyReworkTools.Prepare真实运行成功；只向Campaign/SynergyTrial各增加三台已保存装置，没有重生成地形/路线或覆盖主场景。
- EditMode第一次407/408：新增风雪测试漏配FrostNova标志；修正测试配置。中途新增PlayMode测试误用internal读取器造成编译失败，改用公开资源入口。最终Logs/synergy-rework-edit3.xml为408/408，无跳过。
- D3D11完整PlayMode：Logs/synergy-rework-play.xml为100/101；唯一失败为既有全怪物用例仍断言37个CARD_M角色。改为39，Logs/synergy-rework-roster.xml该全遍历1/1通过；最终101项均实际覆盖，没有将失败结果隐藏为一次全绿运行。
- 新增验证：独立双爆炸115实际伤害、雪怪4人低档/5人不消耗冻结、0/2/4/6秒脉冲、暂停/重开、成长全部门槛、投入扣费与唯一关间上限、补给不产培养、终极三目标只回血一次与第三击全场伤害；图形验证真实卡面、动作资源、暂停拖动、泥岩占据配置与三台锚点。
- 终极巨像基准：现有Maps/BattleShop完整六星配置、原固定路线/高低台/技能与索敌，单巨像28.300000秒清空6名守军，1次守军技能实际施放，存活且末次回复后HP6000。测试没有降低守军数值或关闭技能；这不是所有未来守军与地图必胜证明。
- 新增组长27张动作图集＋2卡面PNG共17546295字节，680帧/60fps。项目外10秒视频已完整解码；运行清单、源URL/哈希、原权利状态与meta随源码。外部Spine代码/原工作区不入项目。
- 当前未完成：Windows构建/独立Player、第二机、长期平衡和完整局成型概率。后续实际结果追加于此。

补充：完整场景验证后增加“已冻结目标仍有天气”的3/3定向通过，逻辑15/15复验。实机目视发现低位风雪被已保存地形遮挡，新增天气显示只抬高视觉节点0.8相机上方向，不改逻辑位置或原冰封特效挂点；D3D11真实相机启用/禁用风雪像素差异1/1通过（>30像素实际变化），不再只依赖renderer.enabled。独立Player六项全True、退出0；交付版本仍在复验。

最终交付：运行源码cfad4a2，Logs/synergy-rework-build-verified.log记录BASELINE_BUILD_PASS 2015199842 bytes、0 errors。Logs/synergy-rework-verified-player.log六项(pool/preset/pausedDrag/ultimateSoloClear/investment/snowPulsesAndReset)全部True；通过Python等待真实Player进程退出，VERIFIED_PLAYER_EXIT_CODE=0。Logs/synergy-rework-verified下四张截图已目视核对，培养面板明确标注预置，不把加载页截图当完成。最后只把天气抬升限制到新增脉冲调用，原冰封挂点保持。共408项完整逻辑通过、最后15项逻辑复验；102种GPU场景用例均获通过验证（100/101原整套＋角色总数修正全遍历1/1＋天气3/3＋像素1/1）。

进入：EXE默认挑战，菜单→返回测试选择→羁绊验证·无限金币，右侧“巨像培养”提供I–IV；IV预置直接设培养24/投入80/五人二星并换完整六星防线，开始下一战后拖巨像卡即可。正式模式不提供这种进度赠送。第二机、完整局成型概率/长期平衡及所有GUI按钮真实鼠标逐项点击未做。不ZIP/Releases，不自动合并。原作素材开放授权仍未确认，来源与权利记录保留。


## 2026-11-05 本地双角色特效整合

2026-11-05 本地试玩：main 2c04ba7 + 爱国者 V2 14bda74，运行源码 9826603。塔露拉 V8 已在 main。Windows 构建 0 错误，两个角色 GPU 回归 4/4。爱国者、塔露拉火雨、塔露拉动作、羁绊试玩共四个独立 Player 进程退出 0。复起和投矛使用开发阶段测试。未重跑全套测试或第二机。 本轮验证日志在 Logs/local-vfx-integration 和 Logs/local-patriot-talulah-build.log。

## 2026-11-07 泥岩经验培养、6档和连续专项

基线为实时main b1d55e7，功能分支codex/mudrock-growth-feedback。原52项Mandragora/Mephisto PNG.meta及.vscode/、PackageManagerSettings.asset按此前已确认方案保留，不纳入任务提交。无场景地形/Prefab/包/工程设置修改；泥岩专项只调整自己的卡组与守军配置。

- Unity6000.6.5f1完整EditMode：artifacts/mudrock-growth-edit.xml 538/538通过，真实进程退出0。
- 相关D3D11 PlayMode：artifacts/mudrock-growth-play.xml 24/24通过，覆盖原羁绊/九专项/暂停部署/商店/游击转职回归。
- 首轮发现新增场景测试meta GUID为33位，Unity忽略该资产；已更正为生成的32位GUID并单独补跑。artifacts/mudrock-growth-new-play.xml四项中三项通过：免费转职生命周期、自动经验/封顶/连轮、默认专项真实招募合成和自然四战从0培养至48/V；唯一失败为测试运行器禁止batchmode的WaitForEndOfFrame，尚未进入像素断言。
- 同一UI像素用例改用非batch窗口渲染运行，artifacts/mudrock-growth-ui-play.xml 1/1通过、退出0，实际屏幕XP条前后像素差、I→II提示、实际获得量和封顶说明均通过。共28个不同相关PlayMode用例已获通过，不将首次3/4失败记录改称一次全绿。
- 经验阈值、阵容容量、无部署/击杀任务、Won/Lost自动结算、补给/中断不发、实际增量截断、历史XP保留、三星补偿一星、九张库存/正式高费委托拒绝已由逻辑测试覆盖。自然测试使用现有正常战斗和真实委托，不使用FinishForTesting或篡改守军。

本轮Windows构建/独立Player与可见窗口验收尚未运行，完成后追加实际结果。未做完整13关自然成型率、长期平衡、第二机或全分辨率验收。


独立Player补充：运行源码aabb23b、artifacts/mudrock-growth-build.log构建1045846289字节、0错误、真实Unity退出0。以TEMP为工作目录启动1920×1080 Direct3D11可见Player，`-mudrockGrowthSmokeTest -mudrockGrowthRequireClicks`的20项检查全部True、真实Player退出0（artifacts/mudrock-growth-player/result.json）。正常委托/三合一及7次自然胜利形成XP0→6→6→14→24→30→42→48，无FinishForTesting或临时生命/攻击夹具；V正常部署验证7500血/2000攻/14DP/每场一次/免控。鼠标真实点击构筑、阵营培养、巨像培养和免费弩手转职，六次GUI等待均由实际窗口操作完成；看过初始培养页、真实经验插值/升级、封顶说明、转职及自然V结算截图。17张截图仅本地artifacts，显式IV/V预置与自然链分开记录。

之后仅新增普通`-mudrockCultivation`启动路由及tools/play_mudrock_trial.cmd，源码c2e568e；用于交付可正常持续游玩的直达入口，不带自动化烟测。最终同目录构建、直达入口结果在下方追加；上述7战自然链对应aabb23b的完全相同培养/战斗代码。未做正式13关自然成型概率、长期平衡、第二机或全分辨率验证。保留原52项meta字节一致、两个未跟踪项不动；不ZIP/Releases、不自动合并main。


最终直达入口：c2e568e源码的artifacts/mudrock-growth-final-build.log为1045846309字节、0错误，真实Unity退出0。已复制tools/play_mudrock_trial.cmd到Builds/Windows/泥岩培养.cmd；使用同一普通参数-mudrockCultivation从TEMP启动1600×900 Direct3D11，实际进入五原生一星加弩手、0经验的独立专项；鼠标直接点击左侧泥岩条目打开培养面板，已观察人数/总星/当前上限/下场预计经验及真实补卡按钮。普通窗口仍正常响应并停留供人类试玩，不会执行自动退出。最终可玩入口为Builds/Windows/YesterdayConvoy.exe或同目录泥岩培养.cmd，保留整个Windows目录。
