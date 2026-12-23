# 当前工程状态

## 新手教程与正式菜单

标题页或单人整备菜单进入「新手教程」，在 1-3 原关卡独立开局，原有单人局保留。按 Tab 买第三只游击队猎犬合成二星，收起商店，拖猎犬和游击队狙击手上阵。点左侧迅攻查看两人效果。钢刃拖到护甲板并确认合成破阵弹，装备后使用右上角拆卸器取回，重新配装后开始进攻。胜负按实际战斗和进门结果判定。菜单可重试或结束教程。

教学关固定商店，暂停刷新、出售和升级。破阵弹首次只能交给猎犬，拆卸后只能交给游击队狙击手，快速合成并装备也遵守这个顺序。编辑器和开发构建的单人整备菜单保留「专项试玩」，可进入关卡、羁绊、首领、守军和地图试玩。正式版隐藏这一入口。双人模式退出直接回大厅。

## 2026-12-21 双人战斗同步

在双人对战和人机对战中，普通开场从当前镜头直接切入，关键施法独占一次运镜。双人血条保留阵营色，普通名称在悬停、暂停或施法时显示。点右侧可切换双方输出，超过三人可展开。回合结算点「战斗复盘」查看双方本体的输出、治疗、承伤、挡伤和施法记录，结算倒计时继续运行。

双人战斗模型同步了通用技能、羁绊和四件成品的调整，具体差异见 [战斗规则](FORMATION_BATTLE.md)。胜负、棋手扣血和加时仍按双人规则。联机协议升至 2，双方需要使用相同版本。

## 2026-12-13 局内界面试改

本地分支 `codex/combat-flow-20261213`，在 `6ac3aef9` 的战斗流程上调整正式挑战的整备、招募和交战界面。保留原来的关卡、镜头、棋盘、角色美术、技能、装备与经济规则。双人模式保留专用战斗栏，共用商店和备战席采用新样式。

- 整备时从顶栏查节点、策略和执棋者，从左侧查羁绊。人数标记移到左上方，保持贴地扫光。右侧可查看守军或整队换边。底部仍为一个十格备战席，左右分别买经验和开店。
- 点击金币或按 Tab 打开顶部商店。五张 164×176 卡面按费用分色，显示羁绊、推荐、持有或可升星提示。开店时六排装备行距从 50 收至 45，图标和命中框仍是 47×44。关店还原行距，镜头保持原位。
- 交战时在顶栏读攻坚进度和下一阶段威胁，清场后读距蓝门的剩余列数。普通名字在悬停或暂停时显示，保留重点目标和施法信息。右侧先列伤害前三名，超过三人时点标题展开或收起，底部保留执棋者能量与 Q、E 操作。
- `FormationBattleInterface` 按状态绘制界面。`FormationBattleReviewInterface` 读取现有战斗事件和阶段快照，`ApprovedShopWidgets` 按全队总伤害画条，`FormationShopRefreshPresentation` 读取实际购买预判。未另建一套运营数据。

图标与顶栏曲线从本次项目外方案中的自绘矢量整理，源稿在 [convoy-hud.svg](art/source-records/convoy-hud.svg)。上部 32 格每格 64×64，下部曲线 512×128，透明栅格图集在 `Assets/Art/UI/FormationSupplies/Resources/UI/ConvoyHud.png`。`ConvoyHud` 使用同一图集和项目已有头像。仅参考《货币战争》的布局与信息层次，未导入其界面贴图。原有角色与地图素材的来源及权利记录不变。

## 2026-12-13 三位面攻坚与战斗复盘

正式挑战沿用局内招募与升星、布阵、自动战斗和本体进门。当前数值为这轮试玩调校，保留原有商店、利息、装备合成配方与星级规则。参见[战斗规则和装备效果](FORMATION_BATTLE.md)、[站位与逐关数值](design/FORMATION_DEFENSE_CURVE.md)及[回归证据](QA.md)。

- **整备时**，打开「守军信息」查看前哨、医疗所在路，或查首领每个阶段的生命和威胁。十张地图的 30 套常规阵型都做了调整，保留原名单。3-5 单独布置双精英与同翼前哨。战前可在「查看守军」下方悬停「整队换边」，预览当前与换边后的棋盘，点击交换上下路，再点一次换回。面对单独驻守的位面首领结城理时，第一阶段由本体贴身接敌，远程队友就可以在自己的射程内停下。
- **开战后**，从当前构图进入近景。顶栏跟随集火、关键技能、首次突破、击破医疗、连续击倒和首领转阶段。大招镜头、分层音效、失血条和伤害数字跟随实际出手与结算。菜单的「关闭运镜」可独立关掉技能镜头。第二、三位面的正式非奖励战交战满 40、60、80 秒时双方增伤。这两个位面常规布防的最后一名守军被三个不同本体直接击伤后触发合围。清场后压缩跑门的观看时间，最后十秒恢复原速，超时仍会输。
- **搭配时**，调整了 7 名角色、雪怪、迅攻、爆破、连击和 4 件成品。搭个便车的步行载具现在会尽量让近战乘客也能攻击。附近队友先受击时盾卫可提前开盾，冰环对已寒冷或冻结的目标伤害更高，4 雪怪可对首领凝霜，凿冰人击碎时给队友回技力，岁可在自动追踪与手选中心之间切换。百科和搭配预览显示当前模式对应的效果。双人对战沿用自己的技能与数值。
- **结算时**，点「战斗复盘」对照有效输出、治疗、承伤、挡伤、首次施法、阵亡和进门者。移到角色行，左右查看装备实效、羁绊和关键时刻。失败时区分守军存活与清场后未进门。

修复远程角色在高台或转角折返、腐蚀同帧击杀多名召唤物时中断战斗的问题、执棋者出现在终局排名时按角色查表引发的结算异常，以及部分守军特效包加载时的失效预加载引用。深池焚毁者按施法方向选择平射、斜上或斜下，连续火焰跟随喷口与目标。没有新增图包或替换模型。

开局时提前准备战报底板、常用字形与光环，避免在首个交战帧集中生成。开场计时前不激活光环。实测交战延迟、实机样本限制和一次 3-7 的异常长帧见 [QA 的首次开战记录](QA.md#第一次开战的卡顿)。

## 2026-12-12 全 50 现役进攻方怪物与召唤物《明日方舟》原作原生 Unity 实时粒子特效全面重做

- **全 50 怪物原作实时特效 100% 接入（603 Prefab / 624 条绑定 / 24 族 Torappu 着色器全覆盖）**：从本机 Windows PC 版《明日方舟》客户端直提现役全部 **50 名进攻方与召唤物**（47 张角色卡 + `GOLEM` / `P14H` / `P26`）的真实 Unity `ParticleSystem / Mesh / Animator / TrailRenderer / LineRenderer / Torappu Shader` 特效；新增并移植补齐最后 5 族 Torappu 着色器（[DisturbDisturbOrigin.shader](../Assets/Art/VFX/Defenders/Native/Resources/NativeDefenders/Shaders/DisturbDisturbOrigin.shader)、[DissolveDissolveABDouble.shader](../Assets/Art/VFX/Defenders/Native/Resources/NativeDefenders/Shaders/DissolveDissolveABDouble.shader)、[DissolveDissolveDouble.shader](../Assets/Art/VFX/Defenders/Native/Resources/NativeDefenders/Shaders/DissolveDissolveDouble.shader)、[RamVertexDisturbCustomData.shader](../Assets/Art/VFX/Defenders/Native/Resources/NativeDefenders/Shaders/RamVertexDisturbCustomData.shader)、[MaskMaskAdd.shader](../Assets/Art/VFX/Defenders/Native/Resources/NativeDefenders/Shaders/MaskMaskAdd.shader)，总计 **24 族**）；升级 [prepare_native_attackers.py](../tools/art/prepare_native_attackers.py) 保留 Windows 原生 `DXT1/DXT5/BC7/RGBA32` 贴图无损零膨胀、复用 15 个 `NativeDefenders` 同版本共享包并对 13 个新版超集包执行确定性 CAB 重映射（实测 `overlap=0`、`internal_dups=0`）、彻底清除孤儿 `MonoBehaviour`（同步移除 `m_Component`、`m_PreloadTable` 与 `sf.objects`），输出 54 个新增包共 `117.68 MB` 及语义绑定清单 [bindings.json](../Assets/Data/ArtCatalogs/NativeAttackers/bindings.json)，来源与权利状态完整登记于 [sources.json](../Assets/Data/ArtCatalogs/NativeAttackers/sources.json)。
- **统一实时运行时管线与既有规则严格保持**：扩展 [OriginalNativeFxCatalog.cs](../Assets/Scripts/Runtime/Combat/Effects/Presentation/OriginalNativeFxCatalog.cs) 加载 `NativeAttackers/Bindings`；将 [FormationAttackerNativeEffects.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationAttackerNativeEffects.cs) 与 [FormationBossEffectPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationBossEffectPresentation.cs) 扩展覆盖全部 50 名现役进攻方（支持 `LineRenderer` 连续喷火/光束、`TrailRenderer` 弹道、地面法阵、多段大招、转阶段/常驻光环、友军强化与退场特效），同时在 [FormationLegacyEffects.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationLegacyEffects.cs) 清理重复旧 2D 兜底并完整保留已认可的塔露拉低位多排火浪、维维美愚人节大头普攻（`WIS_APRIL_G9`）、岁落爪、卡德霍瞬移、易交错光束、王庭/溟痕地形、无震屏与全部 v0.7 数值规则。
- Windows D3D11 全量构建（`BaselineTools.BuildWindows`）**0 错误**（Runtime DLL SHA-256 `CC315CA57CE190A8408F4E616EDD8BBCA4C0FD280E87574B326EC22A7CA90653`）。定向 EditMode **14/14**（`FormationVfxQualityTests;FormationCombatImpactAndSpacingTests;FormationCommanderTests`，校验全部 50 怪物绑定、603 Prefab 与 24 族着色器零报错加载），Unity Editor D3D11 PlayMode **4/4**（`FormationNativeVfxQualityPlayModeTests;FormationCombatImpactPlayModeTests;FormationBattleCameraTests`，实机 `1280×720` 抓拍 7 帧并逐张复核万火归一/圣徒/易与巫王/塔露拉/锏/霜星/深池焚毁者连续喷火/雪怪术师全员大招与 0 报错日志）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe)

## 2026-12-12 战斗特效全局质感升级 × 三位进攻方原生实时粒子样板（B08 万火归一 / B25 圣徒瓦列里奥 / B26 易）× 无震屏打击感六件套重做

- **全局战斗质感与视觉层级升级（无震屏 · 锐利模型 · 大招运镜 · 强显效）**：新增 [FormationCombatPostProcess.shader](../Assets/Art/Materials/Resources/FormationCombatPostProcess.shader) 与 [FormationCombatPostProcess.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatPostProcess.cs)，为战斗镜头接入 `Dual-Kawase` **色度加权选择性泛光 + 3D 场景 CAS 微锐化 + 四五费/三星大招战场压暗（11%–28%）**（保持 `battleCamera.allowHDR = false` 避免 19 族 GLES3 移植粒子在半浮点帧缓冲溢出，`OnGUI` 文字与纸本界面 100% 锐利；系统菜单保留「关闭音效 / 关闭泛光」双开关，彻底移除震屏）；在 [FormationBattleCamera.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleCamera.cs) 新增无抖动的四五费/三星大招平滑推近运镜（FOV 轻推 + 朝爆发点柔移）；升级 [TacticalActor.shader](../Assets/Art/Materials/Resources/TacticalActor.shader)（高分辨率缩小 4× 旋转网格超采样 RGSS + 中低 PPU 线稿自适应锐化 RCAS）与 [ArtMemoryCache.cs](../Assets/Scripts/Runtime/Art/ArtMemoryCache.cs)（中小规格运行时 PNG 保留无损 `RGBA32`），全面提升 47 进攻方与 35 守军模型清晰度。
- **无震屏打击感六件套重做**：
  - **强对比轮廓闪白**：将 [TacticalActor.shader](../Assets/Art/Materials/Resources/TacticalActor.shader) 受击叠加改为真轮廓插值 `lerp(bodyColor, _ContactPulse.rgb * pixel.a, _ContactPulse.a)`，并在 [FormationCombatFeedback.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatFeedback.cs) 实装 2 帧炽白/白金受击闪白（亮色/白发单位受击清晰可见）；
  - **实体受击物理与攻击惯性**：实装受击方向物理击退（`0.11 / 0.21 / 0.32` 格弹性回弹）+ 68ms 仅作用于受击者的局部高频微震（零镜头震屏）+ `FormationImpactRotationDegrees` 受力后仰倾倒（`6.5° / 12.5° / 18°`，接入 [FormationActorPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationActorPresentation.cs)）+ 挤压拉伸回弹，以及近战攻击者前冲压身与远程后坐力反馈；
  - **双向顿帧与击杀微顿帧**：`FormationImpactHitStopTime` 同步冻结攻击者与受击者（`0.028s / 0.064s / 0.088s`），并在守军击杀与四五费大招主爆发时施加 `38–52ms` 纯视觉全局微顿帧；
  - **方向飞溅火花与星芒**：新增 `DrawFormationDirectionalSparks`，沿打击矢量在受击背面炸出 2–3 帧炽白十字星芒与 4–9 道高速定向飞溅火花；
  - **动态层级与全覆盖击杀音效**：在 [FormationCombatAudio.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatAudio.cs) 中扩容并发声道（`8 → 16`）、按伤害档位分级增益与音高（刮痧 `0.65×` / 普攻 `0.92×` / 重击技能 `1.32×` 降调 `0.94×` / 击杀 `1.45×`）、补齐原版兜底命中音效消除静默打击，并新增清脆击杀确认音（`e_imp_blkswd_h` @ `1.18×` 音高）；
  - **血条受击弹跳与伤害数字上移防遮挡**：在 [FormationBattleInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationBattleInterface.cs) 中接入 `FormationHealthBarHitPulse` 受击高光弹跳，并将伤害跳字起点上移至 `0.90` 身位并沿打击方向外抛，避免遮挡胸口火花与闪白。
- **基础卡原版通用受击、分级法阵、强显效我方轨迹与地面残痕**：在 [FormationLegacyEffects.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationLegacyEffects.cs) 中为 10 名原先仅走裸三角形占位的进攻方（`SLUG`、`M03`、`M13`、`M17`、`M18`、`M21`、`M24`、`M27`、`M29`、`M35`）接入《明日方舟》既有原版通用受击/施法特效，并为全部进攻方非地面技能增加朝镜头前推的深度偏置、更高渲染层级与放大尺度；在 [FormationCombatFeedback.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatFeedback.cs) 中升级按费用分级的旋转属性法阵、3–5 费我方技能多目标能量射线/扩散冲击环及 `2.6s` 淡出地面残痕。
- **进攻方原生 Unity 实时粒子管线与 3 位核心样板**：扩展 [OriginalNativeFxCatalog.cs](../Assets/Scripts/Runtime/Combat/Effects/Presentation/OriginalNativeFxCatalog.cs) 支持 `NativeAttackers/Catalog` 与共享依赖包复用，新增打包工具 [prepare_native_attackers.py](../tools/art/prepare_native_attackers.py) 与运行呈现 [FormationAttackerNativeEffects.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationAttackerNativeEffects.cs)，将 **B08 万火归一（26 Prefab）、B25 圣徒瓦列里奥（28 Prefab）、B26 易（12 Prefab）** 共 66 条原版实时 `ParticleSystem / Mesh / Animator / Torappu Shader` 特效接入现役棋盘（复用 28 个共享依赖包，仅新增 5 包约 18.8 MB，同步补齐双形态常驻气场、锁定环、双灼烧裂隙与三段法爆），来源与权限状态登记于 [sources.json](../Assets/Data/ArtCatalogs/NativeAttackers/sources.json)。
- Windows D3D11 全量构建（`BaselineTools.BuildWindows`）**0 错误**（Runtime DLL SHA-256 `B10C65D8A555A718E9A0D120DA493122B1CABBD6D96301F837BAA68E221767F7`）。定向 EditMode **14/14**（`FormationVfxQualityTests;FormationCombatImpactAndSpacingTests;FormationCommanderTests`），Unity Editor D3D11 PlayMode **4/4**（`FormationNativeVfxQualityPlayModeTests;FormationCombatImpactPlayModeTests;FormationBattleCameraTests` + `FormationImpactComparisonCaptureTests` 12 秒 0.000s 帧锁同源 BEFORE/AFTER 对比视频与音轨实录，事件哈希完全一致且音轨动态显著抬升）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe)

## 2026-12-09 六位「执棋者」场外手操指挥官系统实装（封面同风全员重绘 × 银狼 LV.999 替换大黑塔）

- **六位首发执棋者完整实装（纯场外手操、三位面升阶）**：新增 [FormationCommanderCatalog.cs](../Assets/Scripts/Runtime/Formation/Campaign/FormationCommanderCatalog.cs)、[FormationCombatCommander.cs](../Assets/Scripts/Runtime/Formation/Combat/FormationCombatCommander.cs)、[FormationCommanderInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationCommanderInterface.cs) 与 [FormationCommanderPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCommanderPresentation.cs)，接入开始页战前手册「执棋者」独立标签页（支持 `选择难度` / `属性加点` / `执棋者` 互通与难度页快捷切换）、整备顶栏轻量徽记/试玩快捷切换抽屉、战斗期底部极简手操栏（`536×78`，含 `0.35×` 战术慢放瞄准、暂停预瞄解除暂停释放、`0.55s` 侧边轻 Cut-in、3D 棋盘菱形/弹射/金雨特效、世界状态标签与右侧伤害排行独立 `执棋者 · <角色名>` 单列行）。
- **银狼 LV.999 替换大黑塔与六人完整技能落地**：实现 **普瑞赛斯**（解析对象削抗 / `[Q]` 菱形覆写 / `[E]` 绝对权限·信息抹除）、**特蕾西娅**（复活/转阶段被动 / `[Q]` 记忆织网净化免死或缩复活读条 / `[E]` 昨日重现全员拉起与金色虚影重演）、**银狼 LV.999**（隐藏分 MMR 溢出最高 160 转全队暴击终伤 / `[Q]` 顶级盲盒三连不重空投像素大剑、高爆炸弹含单场上限 3 金与搞怪豆子 / `[E]` 神仙模式 ON！30 段像素弹射与免费连开 2~3 盲盒）、**维尔汀**（5 格激情 / `[Q]` 律的调校二/三阶主技升阶 / `[E]` 暴雨将至清积雪护盾与低 SP 回溯）、**法厄同 & Fairy**（右侧守军橙色失衡槽 / `[Q]` 伊埃斯电磁骇入破韧 / `[E]` 极限支援深度失衡与双/三核无耗连携齐射）、**海猫络合物**（默认首发可用：15s 需求排期日志 / `[Q]` 敌我双指向 `HOTFIX` 与 `NERFED` / `[E]` 停服维护暂停关卡倒计时 4s/5s 并发放单场去重 3 金补偿，位面三整备首进赠策划致歉信）。
- **V5 封面同风全员重绘立绘与 12 枚统一技能图标**：全部 6 位执棋者按封面画 [cover.png](../Assets/Art/UI/Title/Resources/UI/Handbook/cover.png)（塔露拉/初雪）暖纸炭墨印染风重绘并保留高辨识度造型，共 36 张无压缩高清 PNG（`cards` / `dossiers` / `hud` / `cutins` / `icons`）接入 `Assets/Art/UI/FormationCommanders/Resources/UI/FormationCommanders/`，来源与权利状态登记于 [formation-commanders-ui.json](art/source-records/formation-commanders-ui.json)。
- Windows D3D11 全量构建（`BaselineTools.BuildWindows`）**0 错误**（Runtime DLL SHA-256 `277EC3A6CCCBE8180AD0A1C98671282ED6AD645BCCD72127BB9CB6A93A29E014`）。定向 EditMode **128/128**（含新增 `FormationCommanderTests` 5 项及既有战斗/UI 回归），Unity Editor D3D11 PlayMode `FormationCommanderPlayModeTests` **1/1**（实拍 `1280×720` 核验选人页、战斗 `0.35×` 慢放瞄准与银狼 `神仙模式 ON！` Cut-in）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-09-六位执棋者场外手操指挥官系统实装封面同风全员重绘-银狼-lv999)

## 2026-12-08 暖纸印刷风全局外页面统一（双人大厅 / PvE 终局结算 / 对局记录）与十图高清全景 `board-index.png` 重绘

- **全十图完整高清全景预览重绘**：新增 [FormationBoardIndexCaptureTools.cs](../Assets/Scripts/Editor/Formation/Board/FormationBoardIndexCaptureTools.cs)，在 Unity D3D11 下按 60° 完整全景机位逐一渲染全十张现役棋盘场景，重建 [board-index.png](../Assets/Art/UI/Title/Resources/UI/Handbook/board-index.png) 为 **`1920×2000`** 无压缩 `RGBA32` 图集（单图 `960×400` 完整 `22×8` 棋盘 + 3D 围景，彻底替代原先模糊的局部角落裁切），同步提升双人大厅、启动加载页及局内地图试玩的预览清晰度。
- **双人大厅、PvE 终局结算与局外对局记录统一为暖纸印刷风（`FormationPrint`）**：[FormationPvpInterface.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpInterface.cs) 局外双人大厅恢复暖纸印刷排版并配 `456×190` 完整全景地图预览；[FormationRunSummaryPresentation.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationRunSummaryPresentation.cs) 将 PvE 三面通关/挑战结束终局结算与局外「对局记录」整体重绘为暖纸印刷档案风格（暖纸肌理底图、朱红/墨黑双线评级印章、印刷体排行与战绩读数、暖纸配装卡与羁绊徽章、红线印刷筛选标签页），与标题页其他局外界面保持视觉一致；并同步 [FormationCampaignTools.cs](../Assets/Scripts/Editor/Formation/FormationCampaignTools.cs) 高阶经验曲线校验至当前生效值 `68 / 92`。
- Windows D3D11 全量构建（`BaselineTools.BuildWindows`）**1,668,478,891 字节、0 错误**。定向 EditMode **26/26**，Unity Editor D3D11 PlayMode **3/3**（实拍 `1280×720` 截图逐张复核双人大厅全景地图、PvE 终局结算与局外对局记录，并修正了对局记录详情页顶栏右侧 `军团等级` 贴边裁切）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-08-暖纸印刷风全局外页面统一双人大厅-pve-终局结算-对局记录与十图高清全景-board-indexpng-重绘)

## 2026-12-08 双人对战实机反馈精修（打击特效音效 / 对称平地竞技场 / 原地野怪 / 同规格动效结算 / 纸本大厅）

- **恢复完整伤害跳字、打击感、特效与原声音效**：在 [FormationPvpBattleModel.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpBattleModel.cs) 与 [FormationPvpCombatSkills.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpCombatSkills.cs) 补齐 `PresentationActions`、完整命中归属与 `IsOutgoingDamage` 标记；在 [FormationCombatFeedback.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatFeedback.cs)、[FormationCombatAudio.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationCombatAudio.cs) 与 [FormationBossEffectPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationBossEffectPresentation.cs) 建立统一的 `ActiveFeedback*` 管线与 `PresentPvpNativeEffects()`，完整恢复三档描边抛物线伤害/治疗跳字、延迟白条防叠血条、受击闪白/微退/挤压回弹/创伤震屏、远程弹道、原生角色技能特效与全 47 卡原声攻击/受击/击杀音效。
- **防线补给战保留 PvE 形态与守军原尺寸，双阵对决切为左右对称无门无地形平地**：防线补给战中守军 `MoveSpeed = 0` 原地固守、完整保留原地图地形与红蓝门，并在 [FormationActorPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationActorPresentation.cs) 中使 `FormationPvpUnit { IsCreep: true }` 复用 PvE 守军 `GuardWorldUnitsPerSourceUnit` 1:1 体型比例；新增 [FormationPvpArenaPresentation.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpArenaPresentation.cs)，在双阵对决回合自动隐藏红蓝门及盘面内高台/水域/木桥/石块等全部非对称地形，铺设 `22×8` 左右完全对称的战术平地棋盘（左蓝石 10 列 / 中立 2 列金线 / 右红石 10 列），切回防线补给战或退出双人对战时无损还原原地图。
- **同规格结算动效、深蓝金边大厅与原创术语统一**：在 [FormationPvpInterface.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpInterface.cs) 中，回合结算与终局结算复用 `FormationCampaignSettlementPresentation` 暗金光晕、扫光、弹落盖章印记、MVP 立绘与伤害占比卡、队伍生命条、4 张滚动计数收益卡及胜负音效；局外双人大厅按用户偏好保留深蓝金边战术框风格（`NavyConsoleBezel` + 左下战场缩略预览卡），去除大段小字说明并全面统一原创术语（战略战备 / 队伍生命 / 防线补给战 / 军械征调 / 对决全胜）。 [设计说明](design/FORMATION_PVP_DUEL.md)
- Windows D3D11 增量构建（`FormationBalanceBuildTools.BuildCodeOnly`）0 错误。全量 EditMode **1,524/1,524**（含新增 `CreepRoundDefendersRemainStationaryLikePve` 与跳字/动作断言），Unity Editor D3D11 PlayMode **5/5**（实机 1280×720 截图逐张复核纸本大厅、原地防线补给战、对称无门平地双阵交锋与动效结算）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-08-双人对战实机反馈精修打击特效音效-对称平地竞技场-原地野怪-同规格动效结算-纸本大厅)

## 2026-12-08 双人对战（局域网联机 / 房间码直连 / AI 演练）初版落地

- **参考《金铲铲之战》的完整双人流程**：新增 `Assets/Scripts/Runtime/Formation/Pvp/`（[FormationPvpRules.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpRules.cs)、[FormationPvpProtocol.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpProtocol.cs)、[FormationPvpBattleModel.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpBattleModel.cs)、[FormationPvpCombatSkills.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpCombatSkills.cs)、[FormationPvpNetwork.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpNetwork.cs)、[FormationPvpAiOpponent.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpAiOpponent.cs)、[FormationPvpMatchSession.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpMatchSession.cs)、[FormationPvpInterface.cs](../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpInterface.cs)），从标题页「双人对战」进入，支持**本机演练（vs AI）**、**创建房间（房主）**与**加入房间（局域网自动发现 / 房间码 `YC-XXXXXXXX-XXXX` / `IP:端口` 直连）**；双方使用独立牌库（不抢卡），按金铲铲节奏依次推进 `1-1~1-3` 野怪发育关、`2-1 / 3-2 / 4-2` 同档海克斯三选一（含 1 次免费重抽）、`2-4 / 3-4 / 4-4` 战备选秀（含低血量 +2 金补贴）及 `2-6 / 3-6 / 4-6 / x-6` 周期野怪关（免扣小小英雄血量、不断连胜/连败）。
- **对称怪物双阵引擎与金铲铲数值重标定**：实现 `0.025s` 确定性固定步长对称双阵战斗引擎，覆盖全 47 张进攻卡技能、全部主要阵营/流派羁绊、全套装备与 18 项双人海克斯；采用金铲铲双曲线防抗公式 `100 / (100 + 防御)`、生命增速高于攻击的星级倍率（`1.0 / 1.8 / 3.24 / 4.86` 血 vs `1.0 / 1.5 / 2.25 / 3.15` 攻）、普攻/承伤回蓝、连胜/连败双轨经济、阶段+存活单位扣血与 `30s` 加时赛（攻速 +150%、伤害 +80%、治疗护盾 -66%），全 `22×8` 对决镜头同屏呈现红蓝双阵交锋、双阵血条/蓝条与可切换双阵输出榜。 [设计说明](design/FORMATION_PVP_DUEL.md)
- Windows D3D11 增量构建（`FormationBalanceBuildTools.BuildCodeOnly`）0 错误。全量 EditMode **1,523/1,523**（含新增 `FormationPvpTests` 7 项，覆盖 47 卡 PvP 身材、星级/TTK/加时平衡、房间码、真实本机回环 TCP 双端多回合哈希一致联机及完整 AI 对局至终局），Unity Editor D3D11 PlayMode **4/4**（含新增 `FormationPvpPlayModeTests` 实机 1280×720 截图逐张复核）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-08-双人对战局域网联机-房间码直连-ai-演练与金铲铲节奏玩法)

## 2026-12-07 货币战争风三面通关终局胜利页与局外「对局记录」

- **三面通关终局结算重绘**：新增 [FormationRunSummaryPresentation.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationRunSummaryPresentation.cs) 并接入 [FormationCampaignInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationCampaignInterface.cs)，将整局三个位面完结后的「挑战通关 / 挑战结束」页面升级为全屏 `1280×720` 货币战争风终局展板：顶部含金框综合评级徽章（`S`/`A`/`B`）、难度/终局节点/首领名与用时、剩余队伍生命/属性点/新难度解锁徽章、放射金光与扫光动效；左侧为**最终关输出排行榜**（MVP 冠军焦点卡 + 可滚动伤害条与占比排行）；右侧为**本局完整上阵阵容与配装**（2×5 费用色头像卡 + 星级 + 3 槽实景装备图标）、实景四档位**激活羁绊**徽章栏与战略预案/战备/负面标签档案。
- **持久化对局记录与局外浏览器**：新增 [FormationMatchHistory.cs](../Assets/Scripts/Runtime/Formation/Campaign/FormationMatchHistory.cs)（`PlayerPrefs` JSON 持久化，按最新优先去重保存最多 40 局正式挑战，完整留存阵容、装备、激活羁绊与最终关输出排行榜），并在 [FormationStartInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationStartInterface.cs) 标题页新增「对局记录」入口与全屏局外历史浏览器（支持 `全部 / 仅通关 / 未通关` 筛选、左侧带缩略头像条的对局列表与右侧完整货币战争战报回看）。
- Windows D3D11 增量构建（`FormationBalanceBuildTools.BuildCodeOnly`）**1,653,475,747 字节、0 错误**。全量 EditMode **1,512/1,512**（含新增 `MatchHistoryArchivePersistsDeduplicatesCapsAndRoundTripsJson`），Unity Editor D3D11 PlayMode **9/9**（含新增 `ThreePlaneCampaignFinishShowsCurrencyWarsSummaryAndOutOfRunMatchHistory` 实机截图与 1280×720 30fps 视频核验）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-07-货币战争风三面通关终局胜利页与局外对局记录)

## 2026-12-07 开始场景加载界面重构与关卡胜利结算视觉升级

- **开始场景加载优化**：新增 [FormationStartupLoadingPresentation.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationStartupLoadingPresentation.cs) 并改造 [FormationBattleMaps.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleMaps.cs)、[FormationBattleController.cs](../Assets/Scripts/Runtime/Formation/Board/FormationBattleController.cs)、[FormationActorPresentation.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationActorPresentation.cs) 与 [FormationBattleInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationBattleInterface.cs)，以复用既有封面插画、十图缩略图与金蓝战术框体的「战场部署档案」替代原先的纯暗底青字加载页；接通十张独立地图加载与初始角色动作预热的真实单调进度条、百分比与旋转菱形指示符，将 `B01`/`D04` 等内部编号统一映射为可读中文单位与地图名，补充首战地形预览卡与可轮播「战术备忘」，并在就绪切入 3D 棋盘展开时加入 `0.42s` 平滑淡出过渡。
- **关卡胜利结算升级**：重绘 [FormationCampaignSettlementPresentation.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationCampaignSettlementPresentation.cs) 并同步升级 [FormationCampaignInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationCampaignInterface.cs) 与 [FormationBattleInterface.cs](../Assets/Scripts/Runtime/Formation/Operations/FormationBattleInterface.cs) 中的正式战役、演练试玩、全三面通关及旧模式胜利结算；在保留原三拍渐进揭示契约（`0.30s` / `2.00s` / `2.90s`）前提下，为胜利态引入暗金放射光晕、开场金光扫束、漂浮微光粒子、金属斜扫高光与弹落盖章式「无损完胜 / 作战胜利」印记；首拍左右分栏展示本场 MVP 头像/星级/伤害占比与用时/阵亡统计，以及翠绿防线生命条与连胜/首领击破徽章；二拍升级为三张带数字滚动计数动画的切角收益卡、实收总金徽章、彩色经济/评级芯片及按白/蓝/金/彩分色描边的战利品筹码，底栏配金色渐变高光主按钮与点击音效。
- Windows D3D11 增量构建（`FormationBalanceBuildTools.BuildCodeOnly`）**1,653,441,099 字节、0 错误**。全量 EditMode **1,511/1,511**（含新增 `FormationStartupAndSettlementUiTests` 3 项），Unity Editor D3D11 PlayMode **8/8**（含新增 `FormationStartupAndSettlementPlayModeTests` 实机多态 1280×720 截图逐张复核）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-07-开始场景加载界面重构与关卡胜利结算视觉升级)

## 2026-12-07 战斗打击感（P1）、防重叠接敌（P2）与起手预警动势（P3.1）

- **P1 打击感与受击表现**：在正式战役中启用分级 `_ContactPulse` 受击闪白（按普攻/技能与高额爆发/护盾吸收/法伤/真伤/击杀分级染色）并放开缺失原生命中特效时的通用斩击与火花反馈；以全局衰减创伤震屏 `CameraTrauma` 统一替代仅蒸汽骑士专属震屏（普攻不震、技能/重击微震、精英首领击杀与转段强震，系统菜单新增「关闭/开启震屏」开关，暂停与准备态严格归零）；在 `FormationDisplayPoint` 与角色缩放接入纯表现受击微退、挤压回弹与高权重局部视觉顿帧（不改逻辑坐标与时间倍率）；血条新增暖白延迟缓冲掉血条与护盾条，伤害跳字按刮痧/常规/技能爆发与击杀三档分级弹出，重击瞬间联动 BGM 轻闪避。
- **P2 防重叠定位与血条排版**：在 [FormationBattleModel.cs](../Assets/Scripts/Runtime/Formation/Combat/FormationBattleModel.cs) 引入防扎堆目标分摊权重、守军八向环绕接敌槽位与高台边缘精确弦长多点分槽、二次方拥挤惩罚、扩大 `PersonalSpace` 至 `0.95`（`2×2` 大体型额外 `+0.24`）、远程单位保行高推进，以及站定攻击期间不穿墙、不推出射程的切向软分离；战斗态头顶血条新增屏幕空间纵向防重叠排版与拥挤场景弱化非关键杂兵名字。
- **P3.1 技能预警与接敌动势**：敌我关键技能施放时绘制地面高对比度双环蓄力预警与目标锁定环并叠加起手亮边；近战进场与转火接敌时触发短促前倾与脚底扬尘，击杀守军与清空防线时触发扩散冲击波与破阵脉动。
- Windows D3D11 增量构建（`FormationBalanceBuildTools.BuildCodeOnly`）**1,653,400,619 字节、0 错误**。全量 EditMode **1,508/1,508**（含新增 `FormationCombatImpactAndSpacingTests` 6 项），Unity Editor D3D11 PlayMode **9/9**（含新增 `FormationCombatImpactPlayModeTests` 实机多近战分流包夹与打击感截图核对）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-07-战斗打击感p1防重叠接敌p2与起手预警动势p31)

## 2026-12-07 十图真三维围景、手绘 UV 贴图集与高度雾精修

- 按用户确认的「盐蚀采掘场 + 高架换乘站」真 3D 定标预览（含 60° 侦察、51°/14° 开场展开斜视角及 1:1 贴图集样张），全面升级全部十张现役棋盘地图的 `Painted surroundings`：保留所有 `22×8` 棋盘地形、连续铺面、纸本障碍、红蓝立体门、守军寻路与 5.5 秒三维折叠展开动画，不改用平面 2D 背景。
- 升级 [PaintedSurroundings.shader](../Assets/Art/Environment/Formation/Backdrops/PaintedSurroundings.shader)（新增全彩顶/侧双贴图分离、抗平铺变化、底部接触阴影 AO、高度大气雾与雨后积水反射）并新增 [PaintedArchitecture.shader](../Assets/Art/Environment/Formation/Backdrops/PaintedArchitecture.shader)（支持 UV 映射全彩手绘建筑/设施贴图集、切线空间法线贴图与暖窗自发光）。
- 通过 [FormationBackdropTools.cs](../Assets/Scripts/Editor/Formation/Board/FormationBackdropTools.cs) 重建十图真 3D 围景并保存场景：盐蚀弧形阶梯矿坑环与碎盐岩堆、高架都市 HVAC/水箱楼群与暮色高度雾、玄岩六棱柱状岩壁与铆接铜管、夜货酒红瓦楞棚与夜轨高杆灯、雨幕积水反光与翅片变压器、档案库红砖券廊与铁卷帘门、石谷层状暖砂岩与木栈道、冰谷结晶蓝冰棱柱、叙拉古古典石灰岩街屋及金饰哥特铅框蓝窗回廊。 [来源记录](art/source-records/formation-preview-map-pool.md#2026-12-07-十图真三维围景手绘-uv-贴图集与高度雾精修)
- Windows D3D11 全量构建 **1,653,338,839 字节、0 错误**。定向 EditMode **31/31**，Unity Editor D3D11 PlayMode 十图三视角图形验收 **2/2**（全十图 30 张 1280×720 侦察/布阵/51°开场截图已逐张核对）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-07-十图真三维围景与手绘-uv-贴图集精修)

## 2026-12-07 音频响度重平衡与全场景原声交互音效接入

- 按用户选型确认结果，保持战斗打击基础音量 **`0.36`** 不变，并将背景音乐整体下调至 **局外 `0.16` / 备战 `0.16` / 常规战 `0.18` / 三首领战 `0.20`**（同步下调首领语音压低系数），解决音效相对 BGM 偏小的问题。
- 从《明日方舟》与自走棋模式《卫戍协议》官方原包提取并接入用户逐项选定的 **26 项真实原声交互音效**（25 个 44.1 kHz 立体声 WAV，`DecompressOnLoad`，统一响度至 `-15 LUFS`），通过 [FormationUiAudio.cs](../Assets/Scripts/Runtime/Formation/Presentation/FormationUiAudio.cs) 4 声道复用池覆盖按钮悬停（带对象去重与 55ms 防连发节流）、点击、取消/Esc、抽屉与羁绊展开收起、无效提示、刷新商店、全费用统一买牌、卖牌、二星/三星合成、锁定/解锁商店、棋子抓起/落盘/撤回、装备穿戴与二合合成、三消耗品使用、战略抉择确认、连捡奖励球递进音阶、常规开战与胜负结算。 [来源记录](art/source-records/formation-ui-sfx-2026-12-07.json)
- Windows 构建对应 `c12d5ba0`，1,634,697,935 字节、零错误。定向 EditMode **21/21**，独立 Windows Player 音频专项 **75/75**（零异常）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-07-音频响度重平衡与全场景原声交互音效接入)

## 2026-12-07 局外、备战选牌与多样化局内战斗背景音乐接入

- 按用户确认的都市潮流二次元歌单接入 7 首 44.1 kHz 立体声 Streaming Ogg Vorbis 音轨（统一线性响度至 `-10.8` 至 `-11.2 LUFS`）：局外开始页/菜单循环 **`60% Daily`**，备战/商店/选牌切换 **`60% Daily - Freedom`**，局内按节点与十张地图气质自动切换 5 首战斗曲（奖励战 **`Meow~`**、遭遇/非常驻首领战 **`Four-Armed Sword`**、工业四图 **`Endless Construction Day - Day`**、都市三图 **`Last Surprise`**、档案/雪谷/峡谷三图 **`Chaos Alpha`**），圣聆初雪、维什戴尔·超新星、结城理三首领战及首领开场仍完整让位于既有专属配乐与开场音效。 [来源记录](art/source-records/formation-background-music-2026-12-07.json)
- Windows 构建对应 `144afa8b`，1,634,043,334 字节、零错误。定向 EditMode **18/18**，独立 Windows Player 音乐专项（`-batchmode -formationBackgroundMusicSmokeTest`）**71/71**（零异常，覆盖 7 轨切换、暂停冻结与恢复、音效静音开关及结城理首领战交接）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-07-局外备战选牌与多样化局内战斗背景音乐接入)

## 2026-12-06 消耗品装备 UI 图标重绘接入

- 按用户确认的预览稿，将**装备拆卸器、重铸炉（炼金炉）、完美复制器**替换为与现役散件／宝石一致的 256×256 RGBA 透明底贴图（`equipment-remover.png`、`equipment-reforger.png`、`equipment-duplicator.png`），统一用于右上固定工具栏、物品栏、地面掉落起飞、开局补给纸本卡、详情顶栏和图鉴。 [规则说明](design/V09_CONSUMABLES.md#表现来源和验证) · [美术来源](art/source-records/formation-supplies-ui.json)
- Windows 构建对应 `9dfa4a02`，1,613,007,183 字节、零错误。定向 EditMode **127/127**，独立 Windows Player 消耗品专项 **94/94**（零异常，已逐张核对 1280×720 实机截图）。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-06-消耗品装备-ui-图标重绘接入)

## 2026-12-06 十三项棋盘战斗、经济、装备与界面修订

- **羁绊与装备清理**：移除远见、奇迹两条经济羁绊及其成员标签与成就项，移除冠冕、护盾、披风三件双宝石人口装备（保留宝石+基础件的 12 种羁绊徽章合成），并同步更新内置推荐攻略文案。
- **同名进阶装备与前期经济**：放开同名进阶装备重复穿戴与合成，被动效果按件数叠加（破阵弹保留非叠加上限规则）。开局金币由 8 调至 4，前两关奖励球数与保底装备减量，1-1/1-2/1-3 基础金币调整为 2/3/4 金，战败扣血曲线调整为第一位面 18–32、第二位面 30–49、第三位面 44–68。
- **战斗与表现**：奖励关守军生命由固定 1 点改为同关正常生命的 1%（1-1 至 3-6 总生命依次为 7/13/48/219/696）；大幅提高我方各费生命及星级生命倍率并缓和第三位面敌方攻击加成；我方攻击目标时须走入目标射程内；修复竖向目标、闪现背刺与召唤物等朝向错误；伤害跳字显示每一次实际伤害；敌我双方头顶血条下方均显示技力条；战斗顶栏新增开战 20 秒解锁的「跳过战斗」按钮。
- **整备界面**：商店推荐阵容星标在已持有角色达到推荐目标星级后自动隐藏；地图上的上阵/上限标识改为专用 `Queue=Overlay (4000)` 顶层着色器渲染，不再被角色遮挡。
- Windows 构建对应 `246777e9`，1,612,222,771 字节、零错误。Unity EditMode 1,448/1,448，D3D11 PlayMode 定向 4/4。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-06-十三项棋盘战斗经济装备与界面修订)

## 2026-12-04 十图守军与位面首领难度

- 正式挑战接入十张地图各三套的 30 套站位。每个位面轮完三套再复用，侦察公开固定名单、坐标和技能预留格，换遭遇档时更新血量与攻击。3-5 双精英、奖励关与固定试玩各走对应流程。
- 正式首领按同位面后段参照战给预算。难度 1 下三个首领关的总生命为 11,560／65,086／211,777，原开场、转段、技能和进门判定继续生效。 [阵型和首领规则](design/FORMATION_DEFENSE_CURVE.md)
- Windows 构建对应 `f724450c`，零错误。定向 EditMode 48/48，Player 正式前三战 148/148、首领开场 169/169，两组零托管异常。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-12-04-十图守军与位面首领难度)

## 2026-12-04 开局补给纸本演出

- 首次进入挑战和重新开始时，「开局补给」用暖纸补给单和费用色卡片展示，棋盘与整备界面保留正常亮度。三张角色卡、一件基础装备和装备拆卸器依次飞到对应栏位，落位时标亮槽位。冷启动卡顿后，补给会接着播放。 [玩法说明](FORMATION_BATTLE.md#正式开局与战略战备) · [实机验证](QA.md#2026-12-04-开局补给纸本演出)

## 2026-12-04 超新星与结城理首领开场

- 维什戴尔·超新星和结城理·见证荣光在独立试玩、正式挑战抽中的首领关使用同一套 3.65 秒演出流程。超新星以原声和炮组、红瞳近景登场，结城理以日语原声、剑柄与眼神近景登场。标题取实际棋盘，过场结束后才进入对局和角色的战斗配乐。
- 初雪沿用已确认的台词与镜头。3-5 的两名精英走普通战斗开场。 [玩法说明](FORMATION_BATTLE.md#首领开场) · [资源来源](art/source-records/formation-remaining-boss-openings-2026-12-04.md) · [实机验证](QA.md#2026-12-04-超新星与结城理首领开场)

## 2026-12-04 圣聆初雪首领开场

- 正式挑战抽到圣聆初雪、或在「首领试玩 · 圣聆初雪」开战时，播放确认稿的 3.65 秒开场。普通话原声「你们只可到此……」配轻风，镜头从圣铃与眼神快闪过渡到立绘和首领名，雪幕退去后回到本关棋盘。
- 演出与暂停共用时钟。结束后才启用战斗时钟和配乐，二阶段继续使用原有战斗语音。 [操作说明](FORMATION_BATTLE.md#圣聆初雪首领试玩) · [资源来源](art/source-records/formation-pramanix-opening-2026-12-04.md)

## 2026-12-04 配方物品详情与预览放大

- 点击配方中的材料或成品可查看其属性和效果。返回时保留原配方列表、滚动位置和可用搭配标记。
- 放大装备详情、合成确认、拖装和重铸反馈，以及羁绊和角色资料的面板与文字。 [操作说明](FORMATION_BATTLE.md#整备羁绊装备与奖励球) · [验证记录](QA.md#2026-12-04-配方物品详情与预览放大)

## 2026-12-04 装备合成预览与羁绊成员资料

- 整备时点击散件或宝石，装备详情显示可搭配的材料和对应成品。装备栏中当前可用的搭配有白框，同名合成需要另一件同名材料。拖放并确认后才合成。
- 羁绊成员和徽章成员都可点开角色详情。已拥有成员显示本局星级、技能和装备，未拥有成员显示一星资料。角色详情与羁绊列表可并排查看。 [操作说明](FORMATION_BATTLE.md#整备羁绊装备与奖励球) · [验证记录](QA.md#2026-12-04-装备合成预览与羁绊成员资料)

## 2026-12-04 十图外围重绘

- 确认稿已接入十张现役地图。暖砂岩河岸、叙拉古小巷、金饰侧廊、雪谷冰脊和六组工业围景保存在各自场景的 Painted surroundings，布阵、侦察、实战及开场展开共用同一套三维场景。
- 沿用原棋盘地形、铺面、守军站位、红蓝门和奖励托架。单图试玩入口为「菜单 → 地图试玩」，正式挑战照常从同一地图池抽取。 [美术来源与编辑入口](art/source-records/formation-preview-map-pool.md#2026-12-04-十图外围重绘) · [验证记录](QA.md#2026-12-04-十图外围重绘)

## 2026-12-04 装备工具栏与位面补给

- 整备装备栏右上方固定显示重铸炉和装备拆卸器，从左到右排列，各显示持有数量。装备和复制器继续使用下方物品格。
- 正式挑战开局发 1 个拆卸器，首次进入 2-1 时掉落拆卸器与重铸炉各 1 个。拾取后数量在对应槽位更新。
- 重铸炉可将单件普通装备换成随机同档装备，也能批量重铸角色的普通装备并退回装备栏。批量操作保留角色的徽章和人口装备。 [现行规则](design/V09_CONSUMABLES.md) · [验证记录](QA.md#2026-12-04-装备工具栏与位面补给)

## 2026-12-04 成就册扩至 54 项

- 标题页成就册加入两轮追加设计的 32 项，正式目录共 54 项。既有 22 项的存档编号继续可读，已有印章随原存档显示。
- 成就接入锁店跨节点商品、复制合成、补给实际入库、进阶训练发放、行商交易、开战阵容与专属技能的实际命中。局内沿用整备与战报的朱印提示。
- 「五城留印」「三案可行」「军械图册」分别按实际获胜地图、获胜预案和获得装备种类去重，新增累计从本版正式挑战开始记录。成就册显示跨局进度。 [验证记录](QA.md#2026-12-04-成就册扩至-54-项)

## 2026-12-04 局外成就册与局内落印

- 标题页「成就」可分组查阅 22 项征程、运营、阵容、招牌打法和挑战成就。锁定时可查条件，解锁后记录难度和首获日期。既有正式通关档案可回填四项通关／评级成就，标记为历史达成。
- 正式挑战取开战阵容、实际交易和唯一关卡结算记成就。奖励关和补给跳过连胜计数，独立试玩不入档。印章跨局保留。
- 整备中的解锁与战报展开后的解锁使用纸本提示，朱印落下后逐渐消退。同一时段获得多项可展开查看。 [验证记录](QA.md#2026-12-04-局外成就册与局内落印) · [视觉对照](art/source-records/formation-opening-title.md#2026-12-04-成就册与解锁朱印)

## 2026-12-03 图鉴全收集预览

- 局外图鉴默认按「已获取」显示全部五类条目，展示角色费用色、战备档位色和预案分类色。名称、插图和效果均可查阅，预览状态与实际收藏记录独立。 [验证记录](QA.md#2026-12-03-图鉴全收集预览)

## 2026-12-03 图鉴默认可查阅

- 首次进入即显示五个分类全部条目的名称、图标和详情，搜索可查到尚未获得的角色、羁绊、装备、战略战备和预案。
- 未获取项沿用灰度，正式挑战中获得后显示彩色。默认查阅只改变图鉴显示，获取记录仍来自本局实际进度并跨局保存。 [验证记录](QA.md#2026-12-03-图鉴默认可查阅)

## 2026-12-03 局外图鉴

- 标题页可查阅 47 名可招募角色、24 条羁绊、51 项装备和道具、45 项战略战备及 16 份战略预案。支持分类、费用或档位、获取状态筛选，以及已发现条目的搜索。角色、羁绊成员、徽章和配方可以互相跳转。
- 未发现的条目保留费用或档位色，只显示占位。已见未得的条目使用灰色底和灰度图。已获取条目显示彩色。战略战备和预案使用现有墨稿及图标加名称的排版，复用纸本手册的版式。
- 正式挑战里显示过的内容记为已见。角色或装备到手、选定预案或战备、羁绊首次激活后记为已获取，记录跨局保存。图鉴从本版开始累计。 [验证记录](QA.md#2026-12-03-局外图鉴) · [界面素材来源](art/source-records/formation-opening-title.md#2026-12-03-局外图鉴)

## 2026-12-03 纸本战令开场

- 点击「开始进攻」后，镜头沿棋盘越过红门，墨蓝刻度随横移推进。纸本战令显示本关编号、地图和「作战开始」，朱印落下后战令退场。
- 开场主段仍为 2.40 秒。暂停冻结镜头与战令，演出完成才推进单位、技力与倒计时。
- Windows D3D11 构建完成。开场和结算专项 **53/53**，两场开场均查看了实机连续帧。 [验证与录像](QA.md#2026-12-03-纸本战令开场) · [美术来源](art/source-records/formation-opening-title.md#2026-12-03-纸质作战令)

## 2026-12-03 十图连续铺面

- 十张地图接入用户确认的地表方向。连续纹理跨格铺设，原有 22×8 格位、高低差、守军配置、路线数据和红蓝门位置经逐对象核对。
- 高架和工业地图保留设备边缘与细格线，盐场的岩台和坑口接回同一盐地，街庭与冰谷格线加深，石谷和回廊保留各自的道路标识，档案库重新分出红褐装货面。布阵人口按地面的明度采用深墨或浅色地漆。
- 从「菜单 → 地图试玩」选择地图。铺面随保存场景加载，开场展开时随格子运动。 [来源与再编辑](art/source-records/formation-preview-map-pool.md#2026-12-03-十图连续铺面) · [实机核对](QA.md#2026-12-03-十图连续铺面)

## 2026-12-02 局内纸本 UI

- 正式棋盘的路线、布阵与侦察、十格备战席和顶部招募抽屉保留原位置。招募、备战与补给卡直接在卡面显示费用，右下金币和利息与备战席共用纸面，保留原点击范围。
- 角色、羁绊、装备、怪物信息、军阵抉择、战略战备、补给、战斗、暂停和战报沿用局外手册的纸纹、墨蓝和朱红。守军情报使用对应的正式头像。地图试玩菜单显示十张实机地表缩略图。
- 正常 Windows 挑战已用鼠标完成招募、收店、守军情报与地图菜单操作。[实机与验证范围](QA.md#2026-12-02-局内纸本-ui)

## 2026-12-02 三图纸本障碍

- 高架换乘站采用格栅检修台和风机设备台。盐蚀采掘场有风蚀盐脊、断裂盐台、分层采坑和落石塌坑。地下档案库采用黄铜抽屉柜和露出卷宗的收纳槽。
- 八处障碍随各自的正式地图场景保存。现役 22×8 棋盘的通行、地形高差和守军站位仍从场景的地形配置读取。可从「菜单 → 地图试玩」分别查看。 [美术来源](art/source-records/formation-preview-map-pool.md#2026-12-02-纸本障碍)
- Windows 试玩已构建。D3D11 PlayMode **1/1**，独立 Player 地图专项 **204/204**、开场展开专项 **24/24**。 [验证与实机录像](QA.md#2026-12-02-三图纸本障碍)

## 2026-12-01 纸本开场与战前手册

- 正式棋盘入口采用已确认的塔露拉与初雪封面。落子手、仪表、编队册分别进入难度、永久属性和阵容攻略。挑战中的标题页提供「继续本局」。
- 难度页可切换同源石谷版画、棋盘全览和战前实机照片，档号、守军倍率和通关记录跟随选档更新。属性页按实际等级显示朱针、当前与下级收益、花费和两个专项目标。
- 战前手册列出全部二十套推荐和本机自编阵容。标题页支持查阅与编辑，战前整备支持选用与取消。三套主将采用确认的木刻插画，其余读取实际主 C 卡面。
- Windows 版本已经从正常入口逐页操作。定向 EditMode 91/91、D3D11 PlayMode 8/8。 [实机与验证范围](QA.md#2026-12-01-纸本开场与战前手册) · [美术来源](art/source-records/formation-opening-title.md#2026-12-01-纸本封面与战前手册)

## 2026-12-01 现役羁绊阵容攻略

- 「远见炉芯四提词队」用传令兵、游击队狙击手和酒神过渡，成型仍有四提词，给出远见两档折扣的持有与星级条件。
- 「奇迹伊比利亚连击队」与「奇迹圣徒赐福队」分别适合八人口与九人口，均从 W 加萨卡兹术师启动。攻略补充了上阵叠层、备战留牌和 325 层续刷条件，另更新深池、裂兽、锏和机甲的对应运营说明。
- 八、九人口仍各十套。专项 EditMode 57/57，正式棋盘 D3D11 PlayMode 7/7。 [检查范围](QA.md#2026-12-01-现役羁绊阵容攻略) · [Windows 构建记录](../Builds/Windows/SOURCE.txt)

## 2026-12-01 六图原作材质与立体门

- 六图重新选用 LS-5、叙拉古街庭、同源石谷和金饰回廊的原作网格与配套材质。侧景分别采用高架城市、分层盐坑、碎岩铜管、湿地配电设备、地下拱廊和楼顶货棚。 [素材选择](art/source-records/formation-preview-map-pool.md#2026-12-01-实机美术返工)
- 恢复现役四层立体红蓝门，每色八格。检查了近景中门体、格线和角色遮挡，六张场景的地形、通行和守军落位数据与上一交付版一致。
- Windows 构建对应 `922e6793`，零错误。EditMode **1380/1380**、D3D11 PlayMode **6/6**、独立 Player 地图专项 **204/204**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [实机验证](QA.md#2026-12-01-六图原作材质与立体门)

## 2026-11-30 六张新地图与位面抽图

- 高架换乘站、盐蚀采掘场、玄岩换热站、雨幕变电站、地下档案库、夜间货运台已保存为可编辑棋盘。它们与四张现役图合成十张地图池。正式挑战开局不放回抽三张，每个位面从第一关到首领沿用其地图。跨位面继承布阵。
- 「菜单 → 地图试玩」可选任一地图，以 1-4 守军和无限金币体验。换图、重试保留试玩阵容、装备和站位。整备显示当前图名。
- Windows 构建对应 `bd8e0bdf`，零错误。EditMode **1380/1380**、D3D11 PlayMode **5/5**、独立 Player 地图专项 **204/204**、正式前三战 **148/148**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-30-六张新地图与位面抽图)

## 2026-11-30 招募商店持有与升星提示

- 正式商店以同费用色斜纹标记已持有角色。橙色、亮蓝色五角星分别标记成型推荐和过渡推荐。能凑齐升星时，参与合成的在售卡同步闪金边，上沿中央用浮动发光的金星显示目标星级。 [卡面规则](FORMATION_BATTLE.md#招募商店卡面)
- Windows 已构建 `e4484b84`，零错误。EditMode **1379/1379**、D3D11 PlayMode **7/7**、正式场景图形用例 **1/1**、独立 Player 前三战 **148/148**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-30-招募商店持有与升星提示)

## 2026-11-30 阵容攻略入口与选用

- 标题页「阵容攻略」用于查看和编辑。正式整备右上角「推荐阵容」取代「记录」和原攻略入口，可选用或取消推荐及自编阵容。商店推荐标记和推荐合成读取已选阵容，选用记录会沿用到后续挑战。 [入口与操作](FORMATION_BATTLE.md#阵容攻略) · [整备画面](../artifacts/formation-guide-entry/captures/03b-preparation-guide-entry.png)
- Windows 已构建 `1c7a0f22`，零错误。独立 Player 实际点按通过，正式前三战 **148/148**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-30-阵容攻略入口与选用)

## 2026-11-30 八九人口攻略与推荐星级

- 推荐攻略为二十套，八人口与九人口各十套交错排列。保留原攻略 ID，新增圣徒赐福连段队。成型与过渡卡用推荐星级替代费用标记，自编攻略可分别调整两阶段星级。 [入口与操作](FORMATION_BATTLE.md#阵容攻略) · [列表与卡面](../artifacts/formation-guide-stars/captures/01d-nine-population.png)
- Windows 构建 `9db863b7`，零错误。EditMode **1369/1369**，D3D11 正式场景 PlayMode **6/6**，图形取证 **1/1**，独立 Player 正式前三战 **148/148**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-30-八九人口攻略与推荐星级)

## 2026-11-30 九五阵容与推荐合成

- 推荐阵容增至十九套，新增炉芯四提词、维维美六连击、万火六接棒、塔露拉整合升费。角色卡下显示配装，点击可看角色属性、技能与装备。标题页自编阵容可编辑每名角色的配装。 [入口与操作](FORMATION_BATTLE.md#阵容攻略)
- 整备选用攻略后，有散件、对应角色和可用装备槽时可确认「合成并装备」。成品直接到角色身上，验收覆盖预览、消耗材料、穿戴与重复确认。Windows 构建 `8e2e68a4`，零错误。独立 Player 正式前三场通过 148 项。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [确认窗画面](../artifacts/formation-guide-loadouts/captures/07-recommended-craft-confirm.png) · [验证记录](QA.md#2026-11-30-九五阵容与推荐合成)

## 2026-11-30 阵容攻略

- 正式整备和标题页共用十五套内置攻略，涵盖成型角色、装备、过渡、运营和站位。标题页可新建、复制和编辑本地攻略，选用记录跨局保留。商店对当前在售角色标金色成型或青色过渡。 [入口与操作](FORMATION_BATTLE.md#阵容攻略)
- Windows 构建对应 `eb260c12`，零错误。EditMode **1354/1354**，D3D11 批处理 PlayMode **6/6**。图形测试采集了标题攻略、自编编辑器、整备和两种商店标记。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [商店画面](../artifacts/formation-lineup-guides/captures/05-shop-two-recommendation-colors.png) · [验证记录](QA.md#2026-11-30-阵容攻略)

## 2026-11-29 位面大型首领随机池

- 1-9、2-7、3-7 各由一名大型首领独守，从圣聆初雪、维什戴尔·超新星、结城理·见证荣光按挑战种子无放回抽取。保留原首领体型、阶段动作和技能，按位面使用正确的总生命、攻击与时限。整备公开当关首领。 [池与数值](design/FORMATION_DEFENSE_CURVE.md#正式位面首领池)
- Windows 构建对应 `d528566f`，零错误。EditMode **1348/1348**、D3D11 PlayMode **5/5**、独立 Player 九种首领与地图开场 **385/385**、正式前三战 **148/148**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [1-9 初雪实机](../artifacts/formation-plane-bosses/player-delivery/1-9-D27-scout.png) · [验证记录](QA.md#2026-11-29-位面大型首领随机池)

## 2026-11-28 正式挑战随机守军

- 三个位面 20 场战斗使用 24 种驻守阵型和逐关权重。每关整备首次生成后锁定名单、格位和技能预留点。「怪物信息 → 本关守军」可看实际阵型与面板，买卡、重试和遭遇调档沿用同一套守军。3-5 双精英分翼，3-7 初雪独守。 [阵型与数值](design/FORMATION_DEFENSE_CURVE.md#正式挑战的随机守军)
- Windows 构建对应 `738ee1e6`，零错误。EditMode **1342/1342**，D3D11 PlayMode **5/5**，独立 Player 正式前三战 **148/148**，切图回归 **76/76**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [1-3 主翼副哨实机](../artifacts/formation-random-defense/player-visible/05-combat-2.png) · [验证记录](QA.md#2026-11-28-正式挑战随机守军)

## 2026-11-28 装备拖放预览与入槽

- 整备时，把右侧装备拖到棋盘或备战席角色身上，青色角标定位目标，半透明图标、数量和主要属性预览实际槽位。松手成功后图标飞到槽位并短闪。满槽或其他装备限制提示原因，拖空和 Esc 都会把图标退回装备栏。
- Windows 构建对应 **6c648741**。完整 EditMode **1334/1334**，正式棋盘 PlayMode **1/1**，独立 Player 装备专项 **64/64**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [棋盘悬停实机](../artifacts/formation-equipment-wear/player-delivery/05-board-equipment-hover.png) · [验证记录](QA.md#2026-11-28-装备拖放预览与入槽)

## 2026-11-28 上阵与备战角色出售

- 出售只处理拖起的卡牌实例。卖出上阵角色后，原站位和人口腾空，同名备战卡留在原席。卖出备战卡时，同名上阵角色留场。
- Windows 构建对应 `a2f31fb3`。完整 EditMode **1334/1334**，正式棋盘拖放 PlayMode **1/1**，独立 Player 备战专项 **54/54**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-28-上阵与备战角色出售)

## 2026-11-28 局外专项

- 标题页「属性加点」加入名刀和连胜奖金。基础实付 50 点可免费选一项，100 点可点亮两项。选择在开新挑战时随基础训练锁定，重置训练会清除专项选择。
- 名刀在非终局致命战败时保留 1 点队伍生命，整局一次。连胜奖金使第六场及以后连胜的真实结算从 3 金提高到 4 金。两项效果由正式战役结算读取并显示。
- Windows 构建对应 `112df04d`。EditMode **1334/1334**，独立 Player 前三战 **142/142**。正常 EXE 已核对启动到标题，专项页的鼠标操作尚未复核。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-28-局外专项)

## 2026-11-28 难度轮盘机械卡点音效

- 「开始游戏 → 选择难度」使用试听确认的 A 版。拖动、松手惯性、滚轮、点选和方向键在选中档位变化时播放卡点声，密集输入限制为每 28 毫秒最多一声。按住、同档内拖动与边界拖动保持静音，轮盘遵循系统音效开关。 [音源记录](art/source-records/formation-opening-title.md#2026-11-28-难度轮盘音效)
- Windows 构建对应 930ba970。实机回录验证单档短拨、惯性过档、边界和音效开关。EditMode 1328/1328，独立 Player 前三战 142/142。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-28-难度轮盘机械卡点音效)

## 2026-11-28 加宽难度轮盘

- 难度页按确认稿加宽右侧档位栏。同源石谷在新的展示区按比例显示，档位越靠上下两端越淡，中央档号和亮条突出。快甩松手最多顺势多滑两档，惯性段为 188 毫秒。新拖动、滚轮或方向键会打断惯性。 [正常 Player 截图](../artifacts/formation-start-wheel/02-normal-wide-wheel.jpg)
- Windows 构建对应 `405662a3`。实机下拖约一档后从 01 滑到 03，锁档显示正确。EditMode **1328/1328**，独立 Player 前三战 **142/142**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-28-加宽难度轮盘)

## 2026-11-28 深蓝难度选择与属性加点

- 接入用户截图确认的深蓝科技稿。难度页展示同源石谷与守军读数，右侧 20 至 01 从上到下排列，支持鼠标连续拖动、滚轮与逐档切换，锁档仍可查看。加点页使用五项图标，选中后显示当前和下一级收益、花费与重置返还点数。两页走同一局外进度，实际难度与训练规则保持原口径。 [难度实机](../artifacts/formation-start-console/04-normal-wheel-locked.jpg) · [加点实机](../artifacts/formation-start-console/07-normal-training-revival.jpg)
- Windows 构建对应 `a025d841`。正常 EXE 已用鼠标验证拖动、滚轮、锁档、加点切换及难度 01 进入 1-1。EditMode **1323/1323**，独立 Player 前三战 **142/142**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-28-深蓝难度选择与属性加点)

## 2026-11-28 游戏标题与局外加点

- Windows 启动先显示确认稿的暖金「昨日圆车」与工业闸门。标题页提供「开始游戏」「属性加点」「退出游戏」。开始游戏进入现有难度选择，属性加点继续读写同一局外存档，加点在下一次挑战开局时生效。局内返回开始页后可继续当前挑战。
- Windows 构建对应 `558fc83e`。EditMode **1319/1319**，独立 Player 前三战 **142/142**。正常启动已点击核验加点及返回、从难度 1 进入 1-1、继续同一局，并分别从冷启动和已加载对局的标题页退出。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [标题实机](../artifacts/formation-opening-title/01-normal-title.jpg) · [验证记录](QA.md#2026-11-28-游戏标题与局外加点)

## 2026-11-28 GitHub交付

用户在经济R5完成后明确要求上传GitHub。当前功能分支一并交付此前本地B版平衡、战斗压力R3、经济R5、复制器／拆卸器与两张原版盟约图标，提交PR供人工审阅，不自动合并main。不上传构建、缓存和本机未跟踪配置。下面各阶段的“仅本地／未上传”是当时的开发状态；本次授权覆盖此前暂停上传的要求。运行时代码及验证结果沿用R5最终版本，发布说明不触发重建；图标来源与实际权利记录见[专用说明](art/ECONOMIC_PACT_ICONS.md)。

## 2026-11-28 经济R5：每费一名与费用叠层

- 两条经济羁绊均1～5费各一名。远见：游击队传令兵、游击队狙击手、酒神、易、阿米娅炉芯终曲；奇迹：W、萨卡兹术师、安纳斯塔西奥赎罪者、圣徒瓦列里奥、圣徒。角色原费用、战斗能力及其他标签保留；汉科移出远见，裂兽／弑君者移出奇迹。主技按费用叠层，每种每关前4次，三星本体每次再+2，首技另+3／6；首次三星按费用32／36／40／44／48层、每种本局一次。首购1／2层、刷新0层、325封顶与成熟条件保留。 [现行表](design/V09_ECONOMIC_PACTS.md)。原版盟约图标、复制器、拆卸器继续保留，仅本地。
- 编辑模式最终 **1416/1416**，另有先前同生产代码的360组整局条件计算通过。中档双经济终关前40/40同时成型，低档35/40；是指定胜负／施法条件下经济计算，不能称实战通关率。
- 最终Windows增量构建0错误；实际经济操作 **4213项**、正式有限开局前三战 **150项**通过，异常0、退出0。工程外R5预览展示成员表、叠层、条件计算和当前EXE原生截图。未上传。

## 2026-11-28 复制器、拆卸器与原版盟约图标

- 完善复制器拖拽／菜单使用，复制当前形态一星牌1张并占库存；满备战席允许腾位合成，缺货／满员不能合成／最高星／无效目标保留道具。新增一次卸下全部装备的拆卸器，普通卸装与装备转交须消耗它，出售仍返还装备；每个奖励关1-1、1-2、1-8、2-6、3-6额外固定掉落1个，已有也掉落，不替换既有战利品。远见／奇迹换用卫戍协议原版132×132图标，325层R4数值保留。 [使用说明](design/V09_CONSUMABLES.md)／[图标来源](art/ECONOMIC_PACT_ICONS.md)。
- 编辑模式广回归1366/1369，三个失败为新消耗品计数与既存预案发装备的测试假设；修正后专项15/15，另含新增复制九卡三星里程碑。PlayMode2/2；最终EXE消耗品41项、正式前三战150项通过，异常0、退出0。完整构建已包含原版图标，随后修正验收坐标、补齐同名成品合成限制并增量编译。仅本地，不上传。

## 2026-11-28 经济R4：远见与奇迹325层

- 远见成员／全局折扣100／325层，保持2／3种二星要求；奇迹10%＋90%×层数/325，无80%上限，325层且2种成员激活即100%，不再要求3种二星。两条层数均封顶325。首次三星均32层；远见每种每关前6次原生主技基础2／3层，奇迹1／2层，三星本体每次再+1，首技额外3／6层；首购1／2层、刷新0层。满层不再叠层返款，保留成型后的差价和免费连锁。 [现行规则](design/V09_ECONOMIC_PACTS.md)。
- 全量EditMode1359项通过（另1项仅计算超时）；最终经济专项 **9/9** 通过，1800局R3/R4配对条件计算；中档双经济同时成型100/100，观测中位节点远见2-7／奇迹3-1；低档77/100，高档100/100。 战斗胜负和施法为外部设定，不是通关率。
- 本机Windows构建0错误；实际经济Player **4283项**通过，正式前三战 **142/142**，均无脚本异常、退出码0。工程外R4预览包含规则与全局比较；仍仅本地，不上传。

## 2026-11-28 经济R3：三星养成与更多施法进度

- 用户要求远见／奇迹更容易成型并按整局计算。远见门槛120/300→100/240，奇迹450→360；二星成员数要求与战斗压力R3保持。每种经济成员首次三星，远见+24／奇迹+36层；同种本局一次，四星／重复买卖不重领。每关每种首个原生主技额外3层，三星为6层；前6次主技的三星本体每次再+1层。[完整规则](design/V09_ECONOMIC_PACTS.md)。
- 1800局配对条件计算包含真实开局、库存、牌费、搜牌和XP支出、席位、奖励及战败结算；战况是固定假设输入，不称为自然玩家胜率。中档双经济达标中位节点为远见2-6／奇迹3-1；低档到终关同时成型72/100。完整回归1358/1358，末次三星奖励1/1；最终EXE4283检查＋正式开局142/142，异常0、退出0，构建0错误。实际九卡合三星后26层且棋盘显示同步；成熟追牌另用明确预设。验证与限制详见QA。仍只保存本地功能分支，不上传、不更新PR，保留两项既存文件。

## 2026-11-28 战斗难度R3：当前本地默认压力版

- 用户明确整体战斗／通关太容易。只调整正式防线强度：前三战和奖励战不变，第一位面后段逐步增加生命／攻击；第二位面生命+15～18%、攻击+15%；第三位面攻击+18～20%，其中3-4／3-5生命只加5%。初雪每阶段161000，两段共322000，仍为150秒且必须实际进蓝门。[完整参数与实现边界](design/V09_COMBAT_PRESSURE.md)。
- 同一B版进攻方、固定合法八人／装备／种子的Windows实机72场，上一轮／压力／强压三档均完整执行、脚本异常0、退出0。排除三星五费大奖预设后的11套阵容：2-7过关10→6→4，3-7过关9→3→2；这些是固定预设样本数，不是自然玩家通关率。保留压力版，强压版仅用于对照。
- 三星五费技能与低费专属、经济R2不改。前三套一费三星终关超时，因此补测一费四星27张占库上限预设12场：雪怪可过3-4和3-5，宿主／裂兽均未过；三套均过2-7和终关。最终EXE正式有限开局142/142、前三战正常；这些是预设阵容测试，完整自然运营仍未验证。
- 完整EditMode1348/1348；新增四星预设后专项50/50。未改场景、Prefab、包与素材，不上传GitHub，继续保留两项既存未跟踪文件。

## 2026-11-28 经济 R2：提高倒转门槛（当前本地版）

- 按用户反馈“倒转太容易”替换同日R1。刷新全部不叠层，同种成员每节点首次购买叠1/2层；每种上阵成员每关前6次原生主技各叠1/2层，战后一次入账。跨节点重访也不能重复买同种刷层。[现行完整规则](design/V09_ECONOMIC_PACTS.md)。
- 远见120层且持有2种二星及以上成员才有成员折扣；300层且3种二星才有全局折扣。奇迹常规概率10%＋层数×0.12%、上限80%；450层且3种二星才解锁100%免费连锁。出售导致练度不足会取消成型效果，层数保留；不再永久保留折扣。
- 远见返款改每20层2金，奇迹每100层10金。成型后的差价赚钱与连续免费刷新保留，无单关交易收益上限；成员、低费专属、库存、费用色与商店概率保持。
- 经济专项14/14，完整EditMode1337/1337。600组生产商店模拟：一星零层、二星零层各200组均未自启动且最高仅4/4层；明确设置300/450层及六名二星的成熟预设199/200追成三星五费，平均348.48次刷新。第三组前提更高，不能与前两组当作等资源胜率，也不证明自然赚到成熟层数。
- 最终EXE实机4268项检查：零层40次刷新后仍0/0层，现金100→30；另开成熟预设后422次刷新、真实九卡合三星、剩1959金，2-7实际进蓝门。正式有限开局前三战142/142，均脚本异常0、退出0。代码增量构建0错误，沿用上一轮已验证且未改的场景与素材。完整自然运营成型时点仍未验证。[实测边界](QA.md#2026-11-28-经济r2提高门槛)
- 本地功能分支继续保存，不上传、不更新PR。两项既存未跟踪文件保留，场景、Prefab、包与素材不变。下方R1仅留历史记录。

## 2026-11-28 远见／奇迹强经济适配（本地未上传）

- 用户选择成型后可持续倒转赚钱。新增远见、奇迹2/3人档经济羁绊，上阵及备战按不同角色共同计数；原有战斗标签与九个低费专属保留。角色、层数、折扣和操作边界见[适配说明](design/V09_ECONOMIC_PACTS.md)。
- 远见每10层返2金，80层本羁绊商品减1金，150层全部商品减1金、最低0；出售仍按原费用。奇迹每100层返20金，18%＋0.3%×层数概率送下一次免费刷新，274层达到100%，可连续触发。没有单关收益上限，刻意保留用户所选强经济玩法。
- 成功手动刷新及购买本羁绊成员叠2/4层，原生主技叠1/2层、战后一次结算。自动刷新、赠牌、失败操作、无限金币试玩不积累；已解锁折扣本局永久，失活则停止叠层返款。商店显示实际价格，费用色与真实库存不变。
- 实际有限商店400组对照：固定9级、100现金、6名经济启动角色与一张一星目标；原经济0/200追成三星五费，新经济199/200，平均运行348.48次手动刷新。升级、取得启动阵容、装备和整局运营成本未计，不是自然通关率，搜牌操作时间仍长。
- 最终Windows EXE经济预设实际421次刷新、4189项检查，真实九张卡合成三星维维美，剩余2564金币，2-7于14.775秒进蓝门；正式有限开局前三战142/142。均退出0、脚本异常0。完整EditMode1331/1331，最终结算专项1/1，构建0错误，仓库静态检查18586文件通过。[证据与边界](QA.md#2026-11-28-远见奇迹经济适配)
- 已吸收main `a9ec50e9`（PR116）；文件树与原本已含的630ebd2b基线相同，逐文件三方重放保留本地B数值。改在本地分支 `codex/v09-economic-pacts-20261128` 保存，未推送、未更新PR。既存 `.vscode/` 和 `ProjectSettings/PackageManagerSettings.asset` 保留。本轮没有新增第三方素材。

## 2026-11-27 正式挑战难度与开始页

- Windows 启动进入难度选择。难度 1 起步，三个位面通关后逐档解锁，最多 20 档，可回选已解锁档位。每档的守军生命、攻击倍率和标签强度可在开始页查看。新局抽取 0 至 5 条标签，开局简报和整备顶栏显示本局实际效果。
- 最终结算读取剩余队伍生命和难度历史，记录评级、补发属性点差额并解锁下一档。可在开始页加点和免费重置，训练效果按开局快照应用。本机保存难度与训练，当前挑战可在同次游戏进程内续玩。 [规则](FORMATION_BATTLE.md#正式挑战难度)
- Windows 构建对应 `e9fd43cb`。EditMode **1319/1319**，D3D11 图形 PlayMode **9/9**，正式前三战 Player 检查 **142/142**。已在实际 EXE 查看难度 20 锁定规则及加点页，从难度 1 进入 1-1。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [开始页实机](../artifacts/formation-difficulty/start-menu.jpg) · [验证记录](QA.md#2026-11-27-正式挑战难度与开始页)

## 2026-11-27 整备人口升级反馈

- 左下角成功购买经验时，按钮轻压、经验条推进并播放短音。买经验使人口上限升高时，左下角滚动显示新等级和结转经验，棋盘头像和数字沿地砖扫过青光，新上限旁浮现上箭头，随后恢复常态漆色。升阶使用确认过的柔和版音效。 [验证记录](QA.md#2026-11-27-整备人口升级反馈)
- Windows 构建对应 `25bf7abe`。同源石谷正常速度升人口 **29/29**，正式入口前三战 **142/142**，四图切换 **76/76**，图形 PlayMode **3/3**。录屏使用实际游戏画面和监听器音轨，由生产购买命令触发。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [有声实机](../artifacts/formation-population-upgrade/population-upgrade-windows.mp4)

## 2026-11-27 整备棋盘人口地漆

- 按确认稿把羁绊风格的侧脸与大号人数印在左侧布阵区中央偏上。漆色略深，沿用地砖的石纹、砖缝、光照和遮挡，冰面使用更深的灰白。上阵人数和实际人口上限随阵容及容量实时更新，侦察和战斗期间隐藏。 [验证记录](QA.md#2026-11-27-整备棋盘人口地漆)
- 当前 Windows 构建对应 `a56b6dcf`。图形 PlayMode **1/1**，正式战役 **142/142**，切图 **76/76**。已查看四图实机。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [正式入口实机](../artifacts/formation-population-paint/final/campaign/03-left-preparation.png)

## 2026-11-27 整备棋盘人口标记

- 左侧布阵区近端地面显示「当前上阵人数 / 实际上限」。上阵、下阵、升级和人口加成实时反映，满编时数字呈琥珀色。侦察、战斗及暂停期间收起。 [验证记录](QA.md#2026-11-27-整备棋盘人口标记)
- 初版运行源码 `cedca565`。图形 PlayMode **1/1**，Windows 正式战役 **142/142**，切图 **76/76**。

## 2026-11-27 本地低费专属与PVE数值预览（未上传）

- 按用户要求试做多版并自行实机比较，保留 B 版最终调校供审阅。沿用当前功能分支；本轮不推送、不更新 PR，不改保存场景、Prefab、包或美术。原有 `.vscode/`、`ProjectSettings/PackageManagerSettings.asset` 保留。
- `FormationBalanceV09` 在不可变 v0.8 生成目录之上提供本地数值层；生成器保留此入口。低费三星成长、部分基础面板及后期守军生命调整。B 版终关为两段各140000生命，仍为150秒，必须实际进入蓝门。五费三星大奖、塔露拉前排阻挡与8秒返场保留。
- 九个专属进入既有同档三选一：1费银档、2/3费金档，3费仅第二位面且已持有时出现；每局最多一个。技能定位不同，三星指定本体攻击额外 +100%/+50%/+10%；普通辅助、额外同名本体、隐藏驾驶员和巨像不复制此收益。未手动指定主C时优先将专属本体作为辅助受益核心。
- 赠送1张实际占库的一星；每5次成功付费刷新最多补卡1次，一费整局上限1次、二三费2次；免费、失败、无限试玩刷新不计数，三星停止补卡。缺货不会凭空造卡。
- 实际 Windows Player 的两轮完整三版对照各88场；最终推荐版22场中，9种低费固定阵容在2-7、3-7均为8胜1负。终关一费雪怪狙击手130.5秒、裂兽136.0秒，二费狙击手147.5秒，三费火焰兵119.2秒；这些是预设阵容结果，不是自然运营通关率。
- 后期多守军12例仅6胜；3-5本轮固定8人口4套均未通过，保留为真实风险，不标已完成通关。该节点按原机制可损失队伍生命并按遭遇进度结算后继续；未证明整局自然运营通关。额外两种布局种子的6场中期复核均胜，正式有限经济前三战142项检查通过。
- 全量 EditMode1320项通过，最终36项规则复核通过；真实有限牌库8000组招募模拟。Windows构建0错误，D3D11。另修复原生关闭窗口时在托管回调中退出的异常，整备/测试关闭均正常退出。[详细证据与边界](QA.md#2026-11-27-本地低费专属与pve数值试验)

## 2026-11-26 v0.8 本地集成与深池档位

- PR #116 集成至本地 codex/v08-local-integration，运行源码 94defb04。现役 47 张招募卡，含蒸汽骑士。保留四张独立地图、目录迁移及裂兽成长和技力调整。正式入口只新增蒸汽卡牌引用，蒸汽特效归入现用加载目录。
- 深池为 **2／4／5／7**。5 人保留每秒 40% 攻击力法伤的燎烧、下一主技伤害 +50% 的余烬和额外 4 SP。7 人沿用 5 人收益，并追加全敌永恒灼烧和受治疗减半。 [v0.8 实施说明](design/V08_IMPLEMENTATION.md)
- **1302/1302** EditMode、**12/12** 图形 PlayMode 通过。Windows D3D11 构建零错误。新版独立 Player 的战役、切图、22 羁绊样板、裂兽和抉择检查通过。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [本地集成验证](QA.md#2026-11-26-v08-本地集成与深池档位)

## 2026-11-25 蒸汽骑士 V2 与五费塔露拉阻挡

- 用户确认工程外原版移植 V2 后，蒸汽骑士商店、备战席与战场改用 `enemy_1533_stmkgt` 专用身体、卡面、待机／行走／普攻／蓄力重拳／高压／三档起降肩炮，替换巨像占位。保留 v0.8 合体和倍率，按原动作接触点延迟重拳、延长完整动作锁。原生分层特效含 V2 爆点、扬尘和短促镜头反馈；Die_A与四层复生特效衔接真实8秒返场，暂停同步冻结。 [来源与覆盖](art/STEAM_KNIGHT_V2.md)
- 五费塔露拉火雨和持续灼烧按每行最前方存活守军拦截，不再越过前排同时打后排；该行前排倒下后，后续段才可命中后排。三四费行为保留。
- 完整 EditMode **1286/1286**；GPU正式场景及蒸汽检查 **5/5**，补全复生后蒸汽专项 **1/1**；Windows构建 **0错误**。最终EXE正式前三战 **142/142**、22羁绊 **152/152**，退出码均0；已实录一档／三档／塔露拉及完整返场。PNG、JSON、挂点与必要meta随源码交付；原包与工具不成为运行依赖。 [本轮验收](QA.md#2026-11-25-蒸汽骑士-v2-与火雨阻挡)
- 原声音效、完整炮弹飞行／历史轨迹网格仍未接入。平衡长局与第二台电脑未验收，原作素材无已核对开放分发许可，真实权利状态保留于来源记录。

## 2026-11-25 v0.8 数值与羁绊接入

- 按确认稿加入三星五费独立面板和主技、五费塔露拉常规收敛、七个阵营彩档、伊比利亚2/4选择、行商／军械库／画中天地、蒸汽单机甲与三种人口装备。47名角色、17种可转职羁绊；普通进阶随机池仍21件。顶部“搭档”进入新战前选择，人口最高14、商店等级仍最高10。
- 蒸汽驾驶员与模块为用户授权补齐的可调初版，已有合体、独立模块栏、隐藏本体、8秒返场、主C重定向及真实进门；专用美术待替换，当前使用巨像原型。7枚新UI图标有原创SVG、PNG及meta。 [实施说明](design/V08_IMPLEMENTATION.md)
- 完整EditMode **1280/1280**，GPU场景 **4/4**，最终EXE共 **25场／294项**战斗检查，菜单驱动 **180/180**，均通过。本机构建0错误、默认D3D11。二星终局全路线平衡、长期自然获取和第二台电脑仍待实测；旧v0.7模型保持历史标签。 [验证范围](QA.md#2026-11-25-v08-数值彩档与单机甲)

## 2026-11-24 Windows 战斗崩溃兼容修复

- 本机默认启动的 Windows Player 在战斗中发生原生访问冲突。14:38 的崩溃用当前 Unity 安装自带 PDB 解析，调用栈落在 `GfxDeviceD3D12Base::SetTextures`，后续为 GPU 纹理参数与 D3D12 着色器绑定。不能把构建成功视为战斗稳定。
- 标准 `Baseline → Build Windows` 构建显式使用 Direct3D 11，直接双击 EXE 即生效；构建结束恢复编辑器原有图形 API 设置。不改棋盘、角色数值或原素材，不升级引擎。
- 修复版重新构建零错误。不加 `-force-d3d11` 的实际 Player：正式前三战 **142/142**，七个守军关卡 **112/112**，共 10 场、零异常，两次退出码均为 0。包含 3-5 两位首领的转段与 3-7。未做所有角色、全流程长局或其他电脑验收，也未重跑完整 EditMode／PlayMode。 [详细记录](QA.md#2026-11-24-windows-战斗崩溃兼容修复)

## 2026-11-24 四张现役地图拆为独立场景

- 同源石谷、叙拉古街庭、金饰回廊、蓝冰雪谷各有一个 `Assets/Scenes/Maps` 下的 Unity 场景。每张可独立打开和保存，并引用共同的红蓝门预制件。`FormationBattle.unity` 是游戏入口，按现有节点选择地图，切换时沿用战役会话和布阵。 [场景与编辑方法](PROJECT_STRUCTURE.md#编辑现役地图)
- 场景校验、EditMode **1248/1248**、棋盘 PlayMode **11/11**。Windows 切图专项 **76/76**、正式前三战 **142/142**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-四张现役地图拆为独立场景)

## 2026-11-24 脚本与美术目录整理

- 将 406 个平铺脚本按职责归位。正式棋盘在 `Runtime/Formation` 下按棋盘、对局战斗、战役、运营、表现和取证组织。地图美术集中到 `Environment/Formation` 与 `Environment/Shared`，特效按进攻方、守军与共享归位。 [工程目录](PROJECT_STRUCTURE.md)
- Unity 素材与场景校验通过，EditMode **1248/1248**、正式棋盘 PlayMode **6/6**、Windows 正式前三战 **142/142**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-脚本与美术目录整理)

## 2026-11-24 裂兽连击补击回技力

- 裂兽在 6 连击和 8 连击时每次补击分别回复 2 点和 3 点自然技力。连击详情和完整构筑提示说明了额外回复。
- Windows 30 秒完整组 14 次起手、13 次完整切割、12 次重斩，裂兽自身伤害 48,430.60，比上一版提升 14.17%。裸卡 3 次完整切割、3,984.32 伤害。EditMode 1248/1248，Windows 测伤 50/50、原羁绊试玩 128/128。 [Windows EXE](../Builds/Windows-RiftbeastComboSP/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-裂兽连击补击回技力)

## 2026-11-24 裂兽取消固定起手间隔

- 狂躁切割按技力、当前动作与合法目标决定下次起手。原普通与成型的固定起手间隔已移除，角色说明和试玩提示已同步。
- Windows 30 秒完整组打完 11 次切割、10 次重斩，最短相邻起手 1.25 秒，平均 1.99 秒。裂兽自身伤害 42,420.80，比上一版提升 32.16%。裸卡打完 3 次切割，自身伤害 3,984.32。EditMode 1244/1244，Windows 测伤 50/50、原羁绊试玩 128/128。 [Windows EXE](../Builds/Windows-RiftbeastNoFixedDelay/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-裂兽取消固定起手间隔)

## 2026-11-24 裂兽满配异响切割节奏

- 裂兽成长达到 8 层，激活至少 6 连击和 2 同频，戴同频徽章领奏且存活的圣徒伴奏时，吃到异响的切割起手间隔下限为 2.75 秒。其他切割按 3.5 秒下限。该配对的异响回复 5 技力。
- Windows 30 秒完整组共打完 8 次切割、7 次重斩，分别比上一版多 2 次，裂兽自身伤害 32,098.71（+15.27%），裸卡自身伤害 3,984.32。EditMode 1244/1244，Windows 测伤 50/50、原羁绊试玩 128/128。 [Windows EXE](../Builds/Windows-RiftbeastTrainedCut/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-裂兽满配异响切割节奏)

## 2026-11-24 裂兽同频徽章回技力

- 裂兽戴同频徽章领奏、圣徒伴奏时，异响共回 5 点自然技力。搭档选项与完整构筑的整备提示说明该条件。两同频的余响上限仍是 4 点，切割起手间隔下限为 3.5 秒。
- Windows 30 秒实测中，完整构筑第二次切割由 12.70 秒提早至 11.70 秒，后续起手均间隔 3.50 秒。7 次起手、6 次有效完成，最后一次在 29.20 秒起手。裂兽自身伤害 27,845.83，裸卡为 3,984.32。EditMode 1244/1244，Windows 测伤 50/50、原羁绊试玩 128/128。 [Windows EXE](../Builds/Windows-RiftbeastResonance/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-裂兽同频徽章回技力)

## 2026-11-24 裂兽 30 秒测伤

- 「菜单 → 羁绊试玩」的完整构筑和裸卡对照均在 30 战斗秒结束。左上关卡说明、右上倒计时、结算用时根据同一个时限显示，右侧排行继续保留。
- Windows 单靶实测完整组裂兽自身 **27,976.49** 伤害，裸卡组 **3,984.32**，约 **7.02 倍**。完整组 6 次切割、10 次补击、5 次重斩，圣徒赐福另列 1,152。运行源码 `55effcf3`，EditMode 1239/1239、Windows 测伤专项 50/50、正式前三战 142/142。 [30 秒 Windows EXE](../Builds/Windows-Riftbeast30s/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-裂兽-30-秒测伤)

## 2026-11-24 战斗顶栏与裂兽伤害排行

- 战斗左上关卡信息、右上守军和计时与右侧伤害排行共用浅灰面板和字体。守军和计时位于排行正上方。裂兽两组测伤共用右侧排行，暂停与结算继续显示；「圣徒 · 赐福」附伤单列。
- Windows 运行源码 `d8b6846f`。EditMode 1239/1239，测伤专项 50/50，正式前三战 142/142。实机复核完整构筑的开战和暂停。 [新版 Windows EXE](../Builds/Windows-RiftbeastGrowth/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-战斗顶栏与裂兽伤害排行)

## 2026-11-24 裂兽本局成长与单靶测伤

- 正式挑战按迅攻、连击和同频的实际战果在结算发放裂兽成长。每层增加 8% 基础攻击力，最高 12 层。8 层起，受异响加速的有效狂躁切割追加单体重斩。主技起手间隔至少 3.5 秒。 [规则与测试入口](FORMATION_BATTLE.md#裂兽成长与单靶试玩)
- 「羁绊试玩」提供完整构筑与裸卡对照。两组四星裂兽从相同位置对阵同一名卡缇，各测 60 秒。完整组带 12 层成长、6 连击、2 同频和一星队友。裸卡组只有裂兽。战斗、结算统计裂兽自身伤害和秒伤。
- Windows 实机 60 秒自身伤害为完整组 **63,782**、裸卡组 **8,931**，完整组打出 12 次异响重斩。运行源码 `15e056f1`。EditMode 1239/1239，测伤专项 38/38。 [新版 Windows EXE](../Builds/Windows-RiftbeastGrowth/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-24-裂兽本局成长与单靶测伤)

## 2026-11-24 裂兽羁绊联动试玩

- 「菜单 → 羁绊试玩」新增同一关的两组预设。联动组为 6 连击＋2 同频，裂兽领奏、圣徒伴奏。对照组将同频徽章放在装备栏。两组使用同源石谷、同一阵容、站位和测试守军。
- 战斗和结算显示裂兽实际触发的补击、拍点、异响、施法次数和动作倍率。Windows 实机中，联动组 7 次异响，第二次狂躁切割在 13.75 秒施放，动作时长 ×0.85。对照组同一技能在 15.25 秒施放，动作时长 ×1.00。两组均经蓝门获胜。
- Windows 运行源码 `5097dcfc`。EditMode 1238/1238，裂兽两组专项 33/33，正式挑战前三战 142/142。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [玩法说明](FORMATION_BATTLE.md#裂兽的连击与同频联动) · [验证记录](QA.md#2026-11-24-裂兽羁绊联动试玩)

## 2026-11-24 守军资源库补齐

- 从旧热交换站和六星守军分支补回初雪与六星的备用特效、动作图页、配套 Shader、来源记录及 .meta。现役 FormationBattle 棋盘继续使用 #115 的原生特效目录和 43 个特效包。旧地图和旧玩法代码可在原 PR 的提交历史中查阅。
- 历史实录与资源来路见[初雪 V5 来源](art/PRAMANIX-APPROVED-V5-2026-11-12.md)、[六星原生特效记录](SIXSTAR_NATIVE_VFX.md)及[本轮核验](QA.md#2026-11-24-守军资源库补齐)。


## 2026-11-23 顶部抉择抽屉

- 塔露拉首次升到 3／4 费二星时，顶部自动展开「待抉择」。先预选升费或强化，再确认。升费变为下一费一星并在原槽同步改价、重算库存。强化保留二星并锁定本局费用。普通必选奖励和奖励球自选也使用该界面。
- 整备期点顶部「搭档」可设置主 C 优先级、同频、提词、接棒、剧场、萨卡兹契约、便车和维维美技能。「海嗣 · 溟痕」从同一入口进入棋盘铺设。战前设置使用当前上阵名单与羁绊人数。
- Windows 运行源码 `ef6a5d80`。实际鼠标和键盘专项 **150/150**，正式挑战前三战 **142/142**，均零异常。EditMode **1236/1236**，定向 PlayMode **1/1**。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [实机短片](../artifacts/formation-decision-drawer/decision-drawer-live.mp4) · [验收记录](QA.md#2026-11-23-顶部抉择抽屉)

## 2026-11-23 放慢开局发牌和战略预案

- 正式开局的四项补给放慢到约 1.95 秒，延长亮相、依次飞行和落位。暖白预案约 1.44 秒完全展开，最后一张翻稳后可以操作。免费重抽的新牌用同一展开节奏。
- 本机 Windows 构建运行源码 `ae11a65d`。EditMode 1236/1236、定向 PlayMode 5/5、开局专项 24/24、正式前三战 142/142。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [重开实机](../artifacts/formation-opening-pacing/opening-pacing-restart.mp4) · [验收记录](QA.md#2026-11-23-放慢开局发牌和战略预案)

## 2026-11-22 正式新局棋盘展开

- 首次启动和「菜单 → 重新开始本次挑战」进入同源石谷时，先播 5.5 秒棋盘展开。中央抬起，两翼各三段带石沿向外翻开，落稳后红蓝门依次亮起。镜头回到左侧整备位，再接三张起手角色、一件装备和暖白战略预案。棋盘展开期间隐藏棋子、备战席及操作界面。
- 本机 Windows 构建运行源码 `dccd0a48`。EditMode 1236/1236、定向 PlayMode 5/5、Windows Player 展板专项 24/24、正式挑战前三战 142/142。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [首次开局实机](../artifacts/formation-opening-unfold/opening-unfold.mp4) · [重开实机](../artifacts/formation-opening-unfold/opening-unfold-restart.mp4) · [验收记录](QA.md#2026-11-22-正式新局棋盘展开)

## 2026-11-22 整合运动激活后显示希望

- 上阵阵容达到整合运动 3 人档时，备战席左侧显示希望面板。降至 2 人立即隐藏，重新激活后显示本局已累积的希望。
- 本地 Windows 构建对应 `5a1f47ae`。实机验证 3 人 → 2 人 → 3 人，面板恢复时仍显示 `32 / 45`。EditMode 1236/1236，羁绊试玩 128/128，正式挑战前三战 142/142。 [新版 EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-22-整合运动激活后显示希望)

## 2026-11-22 整合运动希望面板

- 正式挑战和整合运动试玩在备战席左侧、队伍等级上方显示独立面板。面板显示累计希望和下一奖励门槛，点击接入现有整合羁绊详情。战斗和暂停隐藏面板。
- Windows 构建对应 `cb6d4ce1`。整合运动试玩首战获胜后回到整备，面板从 `0 / 10` 更新到 `32 / 45`。EditMode 1236/1236，Windows Player 羁绊试玩 118/118、正式前三战 142/142。 [新版 EXE](../Builds/Windows/YesterdayConvoy.exe) · [进度截图](../artifacts/formation-reunion-hope/synergy/01-整合-hope-after-retry.png) · [验证记录](QA.md#2026-11-22-整合运动希望面板)

## 2026-11-22 棋盘开场与分段结算

- 「开始进攻」沿实际棋盘从左侧布阵移向右侧守军，停稳后显示「作战开始」。镜头横移 1.38 秒，演出结束后部队和战斗计时开始推进。正式结算用暖灰面板先展示队伍生命，再展开实际收益和战利品，最后出现继续入口。 [棋盘操作](FORMATION_BATTLE.md#当前棋盘与表现)
- 本地 Windows 构建对应 `9a305500`。EditMode 1236/1236，独立 Player 动效专项 50/50、默认前三场 142/142。实机 1-1 进门胜利保持 100 生命，1-3 超时后由 100 降至 94，随后发 5 基础金币、1 利息和 2 XP。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [实机短片](../artifacts/formation-battle-presentation/battle-presentation.mp4) · [回归记录](QA.md#2026-11-22-棋盘开场与分段结算)

## 2026-11-22 结城理首领试玩配乐

- 开战播放《Master of Shadow -Reload-》。塔纳托斯·改的血条开启时切入《It’s Going Down Now》，持续至第三阶段和进门，结算停播。Windows 实机 55/55，实录混音确认切歌一次，第三阶段延续播放。 [新版 EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-22-结城理首领试玩配乐)

## 2026-11-22 结城理攻速与生命调整

- 独立首领三阶段生命为 18 万、24 万、22.5 万，共 64.5 万。塔纳托斯无减速时的实机间隔缩至 0.775 秒，正式 3-5 同步采用新的出手节奏。独立试玩守备阶段为 12% 物法减伤，最多回复 6,400。 [关卡规则](FORMATION_BATTLE.md#结城理见证荣光首领试玩)
- Windows 源码 `f5fd6663`，独立试玩实机 40/40，98.050 秒进门。正式 3-5 一档实机 22/22，36.725 秒进门。EditMode 1236/1236。 [新版 EXE](../Builds/Windows/YesterdayConvoy.exe) · [新版实机](../artifacts/formation-makoto-tempo/makoto-tempo-player.mp4) · [验证记录](QA.md#2026-11-22-结城理攻速与生命调整)


## 2026-11-22 结城理三技能三形态修订

- 独立首领试玩和正式 3-5 都使用「开辟明日的剑刃」的三种形态。结城理本体挥剑，塔纳托斯·改高速打击弱点，最后是俄耳甫斯·改守备。第三段入场即有 12% 物法减伤和限次自疗。使用「见证荣光」的原剑击、换形和对应技能特效。 [关卡规则](FORMATION_BATTLE.md#结城理见证荣光首领试玩) · [原作绑定](art/source-records/formation-makoto-boss.md)
- Windows 源码 `2f5359be`，独立试玩 37/37，八人预设 66.800 秒进蓝门。正式 3-5 一档实机 22/22，36.925 秒通关。完整 EditMode 1236/1236，第三阶段低输出对照 150 秒超时。 [新版 EXE](../Builds/Windows/YesterdayConvoy.exe) · [实机短片](../artifacts/formation-makoto-s3/makoto-s3-player.mp4) · [验证记录](QA.md#2026-11-22-结城理开辟明日的剑刃三形态修订)


## 2026-11-22 正式关卡覆盖现役六星

- 补给的最后一个必选项领完，自动进入下一节点整备。玩家调整阵容后再发起战斗。
- 已完成的 16 名六星守军都在正式路线登场。3-5 遭遇战补入维什戴尔·超新星与结城理·见证荣光，分别驻守两翼，沿用两段／三段的动作与技能。3-7 由圣聆初雪独守。 [守军名单与面板](design/FORMATION_DEFENSE_CURVE.md) · [验证记录](QA.md#2026-11-22-正式关卡覆盖现役六星)

## 2026-11-22 正式棋盘试玩反馈

- 满备战时普通招募和开球受空位限制。购买能合并升星并腾位的卡仍可完成。奖励球造成溢出时备战席标红，溢出角色排列在备战席右端上方。补给确认后直接进入下一节点整备。整合运动在奖励战胜利时也额外获得 2 希望，详情列出三个阶段和八个奖励门槛。
- 奖励关守军统一为 1 HP，1-1 与 1-2 的随机球数由 4／5 调整为 2／3。守军分成南北两翼，后排远程能覆盖常见的前排交战线。提高正式挑战前中段及 3-4、3-5 的防线强度，并在五个节点启用已有六星守军。 [守军配置与平衡假设](design/FORMATION_DEFENSE_CURVE.md)
- 塔露拉五费火雨会继续对场上有效目标结算后续段数，灼烧按实际扣血显示跳字。修复拥挤时移动反复变向，战斗左侧显示我方阵亡单位的复活倒计时，治疗用绿色跳字，失焦继续运行。招募概率在商店下沿，装备每列六格向左扩展，羁绊详情按费用显示成员底色并区分未激活档位。
- 哪些规则说明还应隐藏，等待下一轮明确。 [本轮验证](QA.md#2026-11-22-正式棋盘试玩反馈)

## 2026-11-22 正式挑战补给展开

- 进入 1-5、2-3、3-3 补给节点自动开箱。金光横扫，候选角色卡同排展开，实际装备托盘从各张卡下方滑出。点卡或数字键预选，确认后整组发放。卡底调用招募商店的同一费用渐变。候选数量、军械预付、双倍补给与入库抽检按真实状态显示。 [素材与参考](art/source-records/formation-supply-reveal.md)
- Windows 运行源码为 531fb069，构建零错误。完整 EditMode 1228/1228。1-5 实机 28/28，确认二费绿底、三费蓝底和实际领取，返回棋盘后续至 1-6。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [实机短片](../artifacts/formation-supply/supply-player.mp4) · [验收记录](QA.md#2026-11-22-正式挑战补给展开)

## 2026-11-22 结城理·见证荣光首领试玩

- 「菜单 → 首领试玩 · 结城理」进入同源石谷。三段分别使用俄耳甫斯的竖琴、塔纳托斯的囚锁、开辟明日的剑刃，使用「见证荣光」原作正背面和技能分层特效。末段 45% 血以下换俄耳甫斯守备，物理与法术减伤 12%，每秒回 800，最多 8 次。 [规则](FORMATION_BATTLE.md#结城理见证荣光首领试玩) · [原作来源](art/source-records/formation-makoto-boss.md)
- Windows 源码 `438f9a84`，实机 37/37、零异常，八人预设在 64.925 秒实际进入蓝门。完整 EditMode 1226/1226，第三阶段低输出对照 150 秒超时。 [本轮 EXE](../Builds/MakotoBoss/YesterdayConvoy.exe) · [实机短片](../artifacts/formation-makoto-boss/makoto-boss-player.mp4) · [验证记录](QA.md#2026-11-22-结城理三阶段首领)

## 2026-11-21 地图高台与行军路线

- 修复石谷加号高台和掩体串到其他地图，石谷高台面换为原包砂岩。新图各自显示白石、饰金和冰台。单位接敌或进蓝门时优先走环街、回廊中轴和雪谷的压实冰道，并绕开实体障碍。 [地图说明](FORMATION_BATTLE.md#三个位面的棋盘)
- Windows 源码 `117868dc`，构建零错误。EditMode 1224/1224。新图实机 76/76，默认前三战 163/163，初雪 61/61。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [实机画面](../artifacts/formation-terrain-routes/boards.jpg) · [验证记录](QA.md#2026-11-21-高台与实际行军路线验收)

## 2026-11-21 三张新地图进入正式挑战

- 叙拉古街庭从 1-4 起出现，金饰回廊用于第二位面，蓝冰雪谷用于第三位面。同源石谷保留在 1-1 至 1-3。三张分别使用中央花园与环街、双格中轴与对称高台、斜向冰带与冰脊缓弯。三套地形与守军站位随节点切换，原有布阵跨关保留。可在「菜单 → 难度试玩」直接选 1-4、2-1、3-1。 [地图说明](FORMATION_BATTLE.md#三个位面的棋盘)
- Windows 运行源码 `d43a1946`，构建零错误。EditMode 1223/1223。三张地图实机 73/73，逐张完成自动战斗与实际进蓝门，检查暂停和重试。默认入口前三战 163/163。蓝冰雪谷初雪回归 61/61，预设阵容于 147.450 秒通关。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [三张战斗画面](../artifacts/formation-map-variants/battle-overview.jpg) · [验证记录](QA.md#2026-11-21-三张新地图实机验收)

## 2026-11-21 生命成长与治疗

- 现役 46 张招募卡的一星生命重新分布，一费和五费的平均生命差从约 7.2 倍缩至 2.4 倍。传令兵增加定时单疗，百夫长用近身队疗替换吸血。梅菲斯特和坎诺特在双阶段首领战按友军实际掉血施放主技。初雪和超新星的高压段伤害随新生命面板调整。 [现行数值与技能](FORMATION_BATTLE.md#生命成长与治疗)
- Windows 对应源码 `8aaac282`。EditMode 1223/1223。初雪二阶段的受控对照中，无奶和二星梅菲斯特的第三次阵亡时间为 7.475 和 9.800 秒。初雪与超新星的预设分别于 141.500 和 64.100 秒进入蓝门，正式挑战前三场通过。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [验证记录](QA.md#2026-11-21-生命成长与首领治疗验收)

## 2026-11-21 战斗伤害排行与首领头顶血条

- 开战后右侧显示已上阵角色的本场累计扣血排行，暂停时保留，整备时收起。普通守军使用红色血条。首领头顶显示一条 260×12 的红条，宽度为首轮头顶稿的 2.5 倍。双阶段首领用同一条血条在进入第二阶段时回填。 [界面说明](FORMATION_BATTLE.md#战斗伤害排行与守军血条)
- Windows 对应源码 `760576fa`。EditMode 1220/1220。默认挑战前三战、超新星和 1-6／1-9／2-7 守军实机共 269 项通过，零异常。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [首领回填实机](../artifacts/formation-battle-hud/delivery/supernova/boss-refill.mp4) · [验证记录](QA.md#2026-11-21-战斗伤害排行与首领头顶血条验收)

## 2026-11-21 超新星配乐与两段开场台词

- 超新星首领开战后使用塞壬唱片《Arsonist》演唱版，转阶段继续播放。两段各从超新星皮肤的四句普通话战斗语音中抽一句，同一局不重复。配乐在台词期间降低，和台词一起响应暂停与音效开关，结算时停止。 [配乐和语音来源](art/source-records/formation-supernova-boss-audio-2026-11-21.json)
- Windows 对应源码 `b8c15510`。超新星同版 1080p Player 60/60，初雪回归 61/61，均零异常。超新星预设阵容 63.7 秒通关。EditMode 1220/1220。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [两段有声实机](../artifacts/formation-supernova-audio/arsonist-phase-intros.mp4)

## 2026-11-21 超新星爆裂黎明落点放大

- 对照用户提供的原作炸开帧，将超新星三技能的落点拆为原包贴地扩散、上扬红黑爆花和升起的 WIS 字样。放大三个图层，恢复此前被地面截断的前半圈，让白热爆芯和外缘飞溅在同一炮落点连成一片。伤害半径为 2.2 格。 [原作与适配记录](art/source-records/formation-supernova-boss.md)
- Windows 对应源码 `1530b7dc`。同机位首炮着地后约 0.09 秒，亮红范围由约 2.2 万增至 9.9 万像素。EditMode 1220/1220，1080p Player 41/41、零异常，预设阵容 63.7 秒实际进入蓝门。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [落点对照](../artifacts/formation-supernova-peak/blast-peak-before-after.png) · [有声实机](../artifacts/formation-supernova-peak/supernova-hd.mp4)

## 2026-11-21 超新星爆裂黎明重做与首段提速

- 普通齐射基础间隔从 1.50 秒缩到 1.05 秒，过载四连发每轮基础间隔 0.90 秒。二、三技能的 20 层特效从 `sale#14` 原 prefab 高清重采，运行时保留完整 RGBA。爆裂黎明恢复贴身白粉翼焰、启动子层、原方向炮口及明亮弹芯，落点分别呈现地面爆裂和立体红黑 WIS 字样。 [原作与适配记录](art/source-records/formation-supernova-boss.md)
- Windows 对应源码 `d25a3628`。EditMode 1220/1220，1080p Player 41/41，零异常，预设八人 63.7 秒实际进入蓝门。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [有声实机](../artifacts/formation-supernova-rework/supernova-hd.mp4) · [前后对比](../artifacts/formation-supernova-rework/supernova-before-after.mp4)

## 2026-11-21 超新星高清与攻击特效修订

- 独立首领试玩使用重新渲染的正背面原骨骼动作。二技能的采样密度提高约 2.6 倍，三技能提高约 56%，保持原脚点、体型和动作时长。炮口亮帧与出手同步，三技能保留发射、飞行、受击、落地的分层，地面余波沿棋盘铺开。 [素材和绑定](art/source-records/formation-supernova-boss.md)
- Windows 对应源码 `a600bf71`。同机位 1080p 实机核对二技能炮口和过载命中、三技能炮口、短拖尾和落地爆炸。预设八人 64.9 秒进入蓝门，EditMode 1220/1220，Player 36/36、零异常。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [前后对比](../artifacts/formation-supernova-fidelity/supernova-before-after.mp4) · [有声实机](../artifacts/formation-supernova-fidelity/supernova-hd.mp4)

## 2026-11-21 维什戴尔·超新星双阶段首领

- 右上「菜单 → 首领试玩 · 维什戴尔·超新星」进入独立关卡。八人预设可直接开战，也可先调整并带当前阵容重试。首段「饱和复仇」从三目标齐射进入过载四连发，第二段「爆裂黎明」每轮六发范围炮弹。两段生命各 220,000，时限 150 秒，最终由存活本体实际进蓝门。 [关卡规则](FORMATION_BATTLE.md#维什戴尔超新星首领试玩) · [原作素材与适配](art/source-records/formation-supernova-boss.md)
- Windows 对应源码 `3780261d`。EditMode 1220/1220，同版 Player 35/35，预设阵容用时 64.9 秒获胜。 [Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [同版实机](../artifacts/formation-supernova-boss/supernova-boss.mp4) · [验证记录](QA.md#2026-11-21-超新星双阶段首领实机验收)

## 2026-11-21 同源石谷接入现役棋盘

- 默认地图换成确认稿「同源石谷」：卫戍协议·规程 #02 的原砂岩、裂石、岩壁、木桥和植被。水纹使用同包贴图，随暂停冻结。左 10×8、60°视角、红蓝门、高台、角色和战斗数值不变。为保留旧关战斗结果，浅渠收在原掩体的 2×1 格内；两岸及短桥可走。
- Windows 对应源码 `632bd50c`。全量 EditMode 1219 项、定向 GPU PlayMode 2 项、默认入口三战及奖励流程 175 项通过。[Windows EXE](../Builds/Windows/YesterdayConvoy.exe) · [同版实机](../artifacts/formation-canyon/canyon-combat.mp4) · [原包与差异](art/source-records/formation-canyon.md)

## 2026-11-21 望「天下劫」十字落子、逐颗爆炸

- 望遇到进入预定十字附近的敌人时先落中心子，再按左、右、下、上每 0.25 秒补一颗。五颗落齐后按同序逐颗爆炸，分别结算范围伤害和减速，棋盘与金色辉光在末颗收尾后退去。暂停时落子、爆炸及余波一起冻结。
- Windows 运行源码 `37c7b80c7526c6cd748ce8b6ce8169679c08c1de`。正式 3-4 的南、北站位均通过存档地形验证。连续实机使用固定展示靶，录得完整落子、五次范围命中和原声。 [望实机录像](../artifacts/formation-wang-cross/player/roles/66-D28-望.mp4) · [Windows EXE](../Builds/Windows/YesterdayConvoy.exe)

## 2026-11-21 六星持续攻击与历史守军归队

- 荒芜拉普兰德普通追加狼击和 40 秒持续追猎、凛御银灰 48 秒十格冰域及持续挥砍、玛恩纳 26 秒连续挥砍、火陈 20 秒三连斩及约 1.11 秒普攻间隔均由实际棋盘事件驱动。望一次布置五颗棋子，原版底图保留到五颗实际触发和收尾，每颗分别使用三技能原声。
- 维什戴尔·超新星、予愿安洁莉娜、克莱门莎、凯尔希·思衡托从历史资源恢复并接回当前棋盘。可从「菜单 → 六星守军试玩」单独选择。常规关卡名单沿用现役配置。 [历史角色来源](art/source-records/formation-archived-guards-recovery.md)
- Windows 运行源码 `5d441d79e12a2816472ab21896bfe8848e31da01`。正式入口 3 战 163 条验证通过，四个常规节点的专项技能检视 48 条通过。9 份本轮相关角色的 60 fps 实机单片已配音封装。 [原版与本次录像](../artifacts/formation-guard-combat-recheck/index.html) · [Windows EXE](../Builds/Windows/YesterdayConvoy.exe)

## 2026-11-21 六星旧版特效、火陈与两名怪物高清原包

- 现役棋盘接回荒芜拉普兰德后方狼头与三道追猎狼、八行余火墙及端点、Mon3tr 重构层、斩业星熊蓝色边线、凛御银灰冰域、望的棋盘、玛恩纳金色斩击。Mon3tr 重构后每 1.35 秒出手，使用各源动作自己的时长填好转形接缝和两轮之间的待机。实际声音绑定对照一致。
- 赤刃明霄陈的前后身与旧版红龙、拖尾、范围和三段剑光接回守军资源库。玛恩纳与火陈使用同版 Windows Player 的独立检视，常规关卡沿用既定阵容。旧素材、参照时间及现役接法见[守军来源记录](art/source-records/formation-guard-combat-2026-11-20.md)。
- 霜星和安纳斯塔西奥赎罪者合计从本地原包重新采样 30 段、3629 帧。赎罪者走到目标 1.1 格内才出技能；无合法近身点时继续普攻并保有技力。塔露拉五费火雨的本机原火焰扩大到屏幕左缘，三组对应时点在左侧的橙色像素比上一版多 32%–41%。
- Windows 运行源码 `a66d73d0044858e74e8e1641a294af7f272df8be`。正式入口通过 3 战、163 条检查；另有 71 条 1280×720、60 fps 的逐角色实录。 [实机对照](../artifacts/formation-archived-signatures/index.html) · [Windows EXE](../Builds/Windows/YesterdayConvoy.exe)

## 2026-11-21 早期原声、守军本体与六星特效恢复

早期小怪补回宿主士兵、深池方阵战士、游击队猎犬、壳海狂奔者和雪怪术师的已核实原声事件。整备后的正式棋盘和旧棋盘试玩均使用可确认的声源。原作共用的命中声保持原样，守军音效沿用前一版。

六星守军以 11 月 14 日「六星反馈修正版」为恢复基线，在现役棋盘接回原粒子、模型和独立材质。常规 22 名守军按原包和本作既有怪物比例放大，画面可见高度约为 1.64–2.06 格，脚点和怪物大小保持。塔露拉五费火雨增加原作 `screen_bsnake` 的左侧火苗和余烬，跟随八秒火雨、暂停和清理。

Windows Player 源码 `4542e464c3bf07b338430c10eeeed80b4e9fb077`。[实机和原包对照](../artifacts/formation-presentation-calibration/index.html) · [验证记录](QA.md#2026-11-21-早期原声守军本体与六星特效恢复)

## 2026-11-21 战斗音画原包复核

正式棋盘将战斗原声绑定到可核对的原包事件，按起手、出手和接触区分声源。通用合成命中声和全员受击闪白已退出正式棋盘。深池焚毁者一次喷火只响一次，维维美一技能一次出手只响一次，望的棋子接触播放原棋子命中声。音效保留原文件、事件名、音高范围和同音并发限制。

塔露拉三费用原点燃的起手及命中，四、五费用原龙炎的施法与目标起手层。五费回到原火流纹理、低位八行及按 2× 每秒一波，保留本作六段直伤和八秒灼烧。月见夜、克洛丝、史都华德、梓兰、荒芜拉普兰德、Mon3tr 和新约能天使接通已核实的飞行表现。炎熔恢复独立脚边火苗，斩业星熊两种攻击沿用各自源动作接触帧。

Windows Player 对应运行源码 `0f49929ca3f51e152e569ea0a46bc613ca7b8de0`。逐角色实机与原包对照见下方核对页。塔露拉复生火浪的拦截和关卡光照仍有差异，部分守军还缺附加原动作和特效层，整套尚未达到逐项一致的验收标准。[音画核对入口](../artifacts/formation-original-fidelity/index.html) · [验证记录](QA.md#2026-11-21-战斗音画原包复核)

## 2026-11-20 原作出手、命中反馈与逐角色实机

棋盘按实际出手、弹道发射、命中或治疗事件播放音效。从本机《明日方舟》Windows 客户端核对并接入 169 份原声及 190 条触发绑定，覆盖 43 名进攻方和 22 名守军的已核实动作。缺少对应原声的事件沿用本作接触音。深池焚毁者的连续接触只保留一份喷火声。受击者出现短暂身体反馈，完全吸收使用冷色提示，并随模拟时钟暂停与消退。恢复守军已有的出手、命中和治疗图集，12 名三星守军的普通攻击或治疗回到原动作接触点。影像按现有基础动作 2× 播放规则及原战斗节奏录制。

同一 Windows Player 运行源码 `6145962185d693b83712eff94336221e1731b3e6`。共 70 支逐角色视频，包含 46 名进攻方、22 名守军及两种独立召唤物。塔露拉、维维美、首领等分支合入各自主视频。守军固守、无独立普攻或主动技、程序动作检视、缺少原动作等情况在片内或索引标明。Windows 正常入口、针对性画面测试和逐文件结果见 QA。[逐角色视频](../artifacts/formation-combat-presentations/role-videos-final/index.html) · [验证记录](QA.md#2026-11-20-原作出手命中反馈与逐角色实机)

## 2026-11-20 大伤害红字

正式棋盘只对我方打在守军身上的大额扣血显示粗红字。实际扣血须至少 100 点，且达到同伤害类型的普通伤害估算的 1.5 倍。跳字弹出、上浮后淡去。守军打我方本体或召唤物时以血条、受击特效和声音反馈。Windows EXE 对应源码 `be63f51a`。[实机与验证](QA.md#2026-11-20-大伤害红字)

## 2026-11-20 圣聆初雪命中与积雪辨识

二、三技能的原作直接命中特效按实际受击者定位到身体附近。初雪出手和持续风雪按棋盘的显示色域输出。原作积雪纹理下加了随层数加深的浅蓝格底，方便在工业灰地面上看出雪区。Windows EXE 运行源码 `b9cc8281`，正常首领试玩录到两技命中与晚期积雪。[验证记录](QA.md#2026-11-20-圣聆初雪命中与积雪辨识)

## 2026-11-20 圣聆初雪持续攻击、积雪与原声

3-7 与试玩的二技能每 1.50 秒出手，三技能约每 1.17 秒出手。收势从对应技能待机的起点接续，相邻帧和动作边界做短过渡。第二阶段只开一次「群山俯首」，技能持续至击倒。两阶段在首领周围合法低地生成并加深原作雪格。每个阶段开始时随机播放一句战斗原声，同一场不重复，战斗配乐为「雪山降临1101」的常规战斗曲。Windows EXE 运行源码 `d9f0241`，最终独立版预设 133.650 秒进蓝门。[玩法说明](FORMATION_BATTLE.md#圣聆初雪首领试玩) · [验证记录](QA.md#2026-11-20-圣聆初雪持续攻击积雪与原声)

## 2026-11-20 圣聆初雪高清、攻速与冰壳

3-7 和首领试玩改用默认皮肤原骨骼重采的高清动作，待机本体可见高度从 157 提高到 314 源像素，棋盘体型保持 3.65×。二技能攻击间隔为 2 秒，三技能 +30% 攻速后约 1.54 秒。转段时初雪显示蓝色冰壳，场上被冻结的进攻方显示青绿色地面目标冰壳。独立版预设于 137.300 秒进蓝门。常用 Windows EXE 运行源码 `2f07570`。[玩法说明](FORMATION_BATTLE.md#圣聆初雪首领试玩) · [验证记录](QA.md#2026-11-20-圣聆初雪高清攻速与冰壳)

## 2026-11-20 圣聆初雪双阶段终局

正式 3-7 由单名巨型六星守军圣聆初雪镇守现役棋盘右侧中路。第一阶段「霜涛覆岭」带原动作、施法、命中和积雪，第一段耗尽时冻结场上存活的进攻方本体和召唤物 2 秒，随后回满第二段生命并释放「群山俯首」。右上菜单可直接进入配好装备的八人试玩，结算后可保留阵容、装备与站位重试。Windows EXE 运行源码 `64d9d0c6`。独立版于 129.475 秒完成实际蓝门突破。[操作说明](FORMATION_BATTLE.md#圣聆初雪首领试玩) · [验证记录](QA.md#2026-11-20-圣聆初雪双阶段终局)

## 2026-11-20 奖励球散布与守军落地演出

前沿平台上的奖励球前后错落摆放，领取时其余球留在原位。奖励关守军播完倒地动作后，脚边落下一颗小晶球，触地回弹并泛起短光圈，随后消散。遭遇关沿用严格超过 25% 的奖励门槛。实际奖品仍按关卡结算，在整备平台领取。常用 Windows EXE 运行源码 `514a81d4`。[操作说明](FORMATION_BATTLE.md#整备羁绊装备与奖励球) · [验证记录](QA.md#2026-11-20-奖励球散布与守军落地演出)

## 2026-11-20 备战与战斗同倍率

左侧整备放大至右侧战斗倍率。1280×720 独立版中排地格宽均为 59.44 像素。左侧布阵与右侧守军仍可平滑往返，奖励平台沿棋盘前沿内收并抬高，两排奖励在备战席上方可领取。常用 Windows EXE 运行源码 `1b1fa160`。[验证记录](QA.md#2026-11-20-备战与战斗同倍率)

## 2026-11-20 连通棋盘与守军侦察

正式棋盘由 24×8 收为 22×8，守军阵形和四处地形随右侧向内移两列。左右地块和角色在同一画面内连续显示。整备右侧的箭头和 V 键可横移至守军视角，并从原入口返回布阵。奖励球移到棋盘前沿的双排平台。常用 Windows EXE 运行源码 `0ccf122a`。[棋盘操作](FORMATION_BATTLE.md#当前棋盘与表现) · [验证记录](QA.md#2026-11-20-连通棋盘与守军侦察)

## 2026-11-20 开局自动发放与预案翻牌

正式挑战开局自动抽三名不同的一星角色，逐张费用权重为一费 75%、二费 20%、三费 5%。角色卡依次飞入备战席，一件随机基础装备飞入右侧装备栏。四项补给落位后自动扫光、摊牌并翻开暖白预案。普通启动与菜单重开均走此流程。常用 Windows EXE 运行源码 `422cd611`。[操作说明](FORMATION_BATTLE.md#正式开局与战略战备) · [验证记录](QA.md#2026-11-20-开局自动发放与预案翻牌)

## 2026-11-20 战略战备翻牌与本局策略

正式挑战在 1-3、2-2、3-2 整备时自动扫光、摊牌和翻面。悬停抬起、点选回弹亮边，确认的牌收向关卡进度条中央下方。整备时点该处的「本局策略」，可回看已确认的开局预案和战备及其效果，记录随本局推进。常用 Windows EXE 运行源码 `27dd3c5d`。[棋盘操作](FORMATION_BATTLE.md#正式开局与战略战备) · [实机验证](QA.md#2026-11-20-战略战备翻牌与本局策略)

## 2026-11-20 拖放布阵与备战溢出

点选角色后点空格保留原位，调整站位和上下阵通过拖放。将场上角色拖向备战席时，悬空待机图跨过空档并继续显示在席位前。正式开局三张赠卡和后续新角色优先进入备战席。十格满时标红并暂停购买，装不下的奖励角色排列在右上方，可拖上棋盘或出售。腾位后由最早溢出的角色补位，溢出清空后恢复开战。常用 Windows EXE 运行源码 `01960c74`。[验证记录](QA.md#2026-11-20-拖放布阵与备战溢出)

## 2026-11-20 随机开局补给与战备动画

正式挑战通过蓝球发放一件随机基础装备，通过白球发放三名不同的一费一星角色。领取后角色自动上阵，两球到达后打开战略预案。普通启动和菜单新开都重新抽取。银、金、彩档战略战备加入依次展开、选中确认和重抽动效。常用 Windows EXE 运行源码 `69c7d740`。[验证记录](QA.md#2026-11-20-随机开局补给与战备动画)

## 2026-11-20 商店点卡招募

整备时点击整张商品卡直接招募。商店卡牌取消详情入口和独立购买按钮，角色详情可从棋盘或备战席打开。招募沿用金币、库存、备战容量和即时合成规则。常用 Windows EXE 运行源码 `8e7a3930`。[验证记录](QA.md#2026-11-20-商店点卡招募)

## 2026-11-20 顶栏节点图标

整备顶栏使用新看稿的六种节点图案：奖励用原新稿补给的物资箱，补给用原新稿奖励的切面球。战斗、遭遇、战备和首领沿用各自看稿。底框、配色、位置、连线、名称和点击详情不变。常用 Windows EXE 运行源码 `740a8f1d`。[验证记录](QA.md#2026-11-20-顶栏节点图标)

## 2026-11-20 羁绊试玩

右上「菜单 → 羁绊试玩」可进入现役 18 个羁绊的最高档预设。各关复用正式棋盘和对应守军节点，配齐必要徽章，进入即可开战。右上「换羁绊」直接打开选择页。重试保留阵容、站位和本关羁绊进度。整合实际累计希望与里程碑奖励，泥岩可在一次结算后重试看 IV 阶到 V 阶的变化。Windows 常用 EXE 运行源码 `6e3a9783`。[操作说明](FORMATION_BATTLE.md#羁绊试玩) · [验证记录](QA.md#2026-11-20-羁绊试玩)

## 2026-11-20 转职徽章与红蓝宝石

正式棋盘已接入确认稿的 15 枚转职徽章和赤、蓝宝石。徽章匣、装备栏、合成预览及穿戴位置读取彩色物品图标，徽章图案沿用对应的白色羁绊图案。两颗宝石共用轮廓和切面。常用 Windows EXE 已更新，运行源码 `af2d6e16`。[实机与验证记录](QA.md#2026-11-20-转职徽章与红蓝宝石)

## 2026-11-20 整备拖装与装备详情

右侧装备可直接拖给棋盘怪物或备战席角色。穿戴后，图标分别显示在角色血条旁和备战席格内。右侧装备与角色资料内的已穿戴装备共用羁绊详情的面板样式和滑入过渡，显示装备属性、效果及穿戴者。羁绊达档时角色显示旋转徽记并播放提示音，移除了扫描亮框。Windows EXE 运行源码 `27b011f7`。[操作说明](FORMATION_BATTLE.md#整备羁绊装备与奖励球) · [验证记录](QA.md#2026-11-20-整备拖装与装备详情)

## 2026-11-19 守军难度与紧凑阵

正式挑战与难度试玩按逐关名单生成南北紧凑阵，前排用低地抗伤，后排上高台输出与支援。十二名三星轮换，十名六星带各自棋盘技能出场。1-4 提前检查升星与装备，1-6 的余第一次带精英阵。两组原样开局都卡在 1-4 与 1-6，配装升星样本均通过，四人高质量样本也能过 1-6。遭遇保留四档和原发奖规则。Windows EXE 运行源码 `34c44137`。八人裂兽预设样本未过终局，长局自然运营胜率与三星五费裸卡单刷仍是后续验收项。[守军设计](design/FORMATION_DEFENSE_CURVE.md) · [验证记录](QA.md#2026-11-19-守军难度与紧凑阵)

## 2026-11-19 整备羁绊点选反馈

正式棋盘的羁绊徽记按下短缩下沉，松手回弹并闪边。选中后用暖白亮边标示，底牌颜色和人数圆点分别显示已达档位和实际人数。可以直接切换羁绊，点空白棋盘可收起详情并保留站位。Windows EXE 已更新，运行源码 `ab37e7ea`。[验证记录](QA.md#2026-11-19-整备羁绊点选反馈)

## 2026-11-19 透明羁绊与顶部大招募卡

左侧羁绊恢复透明、点选只亮徽记外沿；暖灰详情保留。商店仍从顶部展开，五张卡恢复旧式大立绘、左上费用和深色信息条，购买仍用独立按钮。底部十格备战席保持原样。常用 Windows EXE 已更新，运行源码 `9e8ebdc6`。[验证记录](QA.md#2026-11-19-透明羁绊与顶部大招募卡)

## 2026-11-19 整备暖灰配色

顶栏、装备槽、备战席、经验金币与羁绊侧栏采用确认稿的炭灰、琥珀与铁锈红；羁绊详情为深标题、暖灰正文，按档位、效果、成员分段。现有徽记、头像、棋盘和战斗界面不变。常用 Windows EXE 已更新，运行源码 `2be2aadb`。[验证记录](QA.md#2026-11-19-整备暖灰配色)

## 2026-11-19 左侧羁绊与详情共用徽记

左侧直接显示详情标题旁原有的羁绊徽记，两处共用档位底牌、图案、人数圆点和显示尺寸。左侧点选只高亮外沿。独立 Windows 版运行源码 `e71af6b1`。[验证记录](QA.md#2026-11-19-左侧羁绊与详情共用徽记)

## 2026-11-19 整备羁绊实心菱形

左侧羁绊的整枚菱形恢复统一实色，按档位显示灰、铜、银、金、青绿。悬停、按下和选中时仅外沿加粗提亮。点击菱形或文字可切换原羁绊详情。已在独立 Windows 版用鼠标确认迅攻的铜色和点选效果。运行源码 `fae3b628`。[验证记录](QA.md#2026-11-19-整备羁绊实心菱形)

## 2026-11-19 正式棋盘整备界面与连续领取

正式棋盘已使用确认稿的明亮工业配色和斜俯视背景。整备顶栏从左到右显示退出、怪物信息、节点进度、生命、搭档、记录和菜单。奖励、战斗、遭遇和首领有独立图标，点击节点可查看详情。右下金币打开顶部商店。卡面可点开角色详情，购买使用独立按钮。底部十格黑色备战席和窄版经验、金币区同高，左侧透明羁绊以倾斜的徽记框显示，点击棋盘角色也会高亮并打开详情。

右侧按获得顺序显示实际装备。拖动两件基础装备时显示成品预览，确认后合成。红门侧常驻拓宽奖励框，可以在前一颗球仍在飞行时点击下一颗，各自在抵达后发放。战斗和暂停继续隐藏整备控件。常用 Windows 试玩运行源码 `c2f17434`，已用正式入口核对前三场战斗和主要交互。 [操作说明](FORMATION_BATTLE.md#整备羁绊装备与奖励球) · [验证记录](QA.md#2026-11-19-正式棋盘整备界面与连续领取)

## 2026-11-19 整备羁绊列表与详情

左侧羁绊以半透明窄行贴在棋盘边缘。点选后，右边的纵向详情约 0.18 秒滑入并淡入，效果和档位在上，成员头像在下。上阵、备战、未拥有及徽章成员均读取本局阵容。正式 Windows 试玩运行源码 `ce3fc012`。 [操作说明](FORMATION_BATTLE.md#整备羁绊装备与奖励球) · [验证记录](QA.md)

## 2026-11-19 整备待机 1×

战前棋盘、备战席与拖动预览以源素材 1× 播放待机。开战后基础动画使用 2×，攻速增益继续作用于攻击动作。Windows 正式路径运行源码 `50f1e7cb`，已在正式棋盘操作宿主士兵下阵并重新部署。[验证记录](QA.md#2026-11-19-整备待机-1)

## 2026-11-19 战略预案与战备卡面

正式棋盘的开局战略预案使用暖白插画三选一，1-3、2-2、3-2 的战略战备整组按实际抽到的银、金、彩档显示。点击卡牌或按数字键 1–3 选中，点击确认或按回车后才应用选项。每轮可免费整组重抽一次，重抽清除选中状态。卡面显示本局实际候选、类别和效果。

Windows 正式路径运行源码 `8acddd42`。四套卡面均在独立 Player 截图核对，开局预案的选中、重抽和确认也通过实际窗口操作。见[验证记录](QA.md)与[美术来源](art/source-records/formation-strategy-choice.md)。

## 2026-11-19 奖励跨关保留与白蓝招募包

红门侧战利品在同一局跨关保留，未开不阻止交易、布阵或开战。白蓝球按确认的新表发多张一星和二星角色；飞行结束才占库发放，缺货和满仓进入待领。1-1／1-2 装备不足直接掉基础件，自选可稍后从右上打开。Windows 正式路径运行源码 `e7705ffc`；见[奖励规则](design/FULL_GAME_v0.7.md#28--奖励节点白球蓝球金球彩球)和 [QA](QA.md)。

## 2026-11-19 红门侧地面奖励球

正常棋盘结算后，直接点击红门右侧框中的 3D 奖励球。白、蓝、金、彩按确认稿递增，金球单圈金环，彩球双层虹彩环。金币飞入右下余额，物品飞入右上对应装备格，飞行结束才领取。原奖池、装备补足、库存待领和自选保留。尚未开完不能继续，难度试玩仍不发奖。正式 Windows 试玩运行源码 `772ecac1`；[操作说明](FORMATION_BATTLE.md#整备羁绊装备与奖励球) · [实机记录](QA.md)。

## 2026-11-19 岁的落爪与撼山河

岁沿用普通棋盘镜头。显现时重拍落地，随后部分全场伤害波使用原三连踏，每次接触独立结算。每次着地停留 6 秒，三星最后一次为 9.25 秒。近战或远程守军可按正常射程从落点对岁造成实际伤害。规则、来源与验证分别见[棋盘说明](FORMATION_BATTLE.md#2026-11-19-岁的落爪与撼山河)和 [QA](QA.md)。

## 2026-11-19 难度试玩

右上「菜单 → 难度试玩 · 无限金币」可直接进入三个位面的 20 个战斗节点。试玩招募、刷新和购买经验免费，仍按正式牌库、招募概率和人口规则组队。换关和重试保留试玩阵容、装备和站位，同关重试沿用原守军布置。可在顶部「防线」调整遭遇档位，结算显示用时、剩余守军和生命削减进度。

试玩保留开局装备和战略预案选择，跳过沿途补给、节点战备和战后发奖。进入试玩或返回正式挑战时会新开一局。

## 2026-11-19 当前：羁绊点亮、装备与奖励球

棋盘整备左侧换为 18 个羁绊徽记，达档按铜、银、金、镀彩显示。对应上阵角色沿用旧版旋转徽记和亮框。右侧显示 27 件装备的多色稿及奖励球格，点击装备进入合成与穿戴，结算按实发奖品依次开球，球格可翻看本局记录。素材来源和适配见[记录](art/source-records/formation-supplies-ui.json)。

本机 Windows 试玩内容源码 `36d347d5d56d281626b56244c9730ef951616535`。两种窗口尺寸均通过前三战 Player 核对，录到重新激活迅攻和首关开球的画面。见[验证记录](QA.md)。

## 2026-11-18 当前：宿主士兵被动回血去除刷屏反馈

宿主士兵受伤后的持续自回原先每个模拟步都触发一次绿色治疗光和青色飘字。被动自回现在直接反映在血条，主动强化攻击实际吸血时仍显示单次反馈。Windows 运行源码 `f99c41ffb1d0635bad2dfc8c3b0d6b6a7ad1d350`，第一关前后截图及实际回血验证见 [QA](QA.md)。

## 2026-11-18 上一轮：按用户实录复核全员战斗特效

维维美三技能按用户视频改为红弹先飞，实际命中后大头在受击点放大、再淡出。正式卡池 46 名都已录制并核对。修正首领互斥特效重叠、施法者特效跟弹头跑、辅助技能误用敌方特效，并接回万火归一灼伤、最后的圣愚国度范围、首言者与萨卡兹术师施法、钵海收割者苏醒、深池逐火战士化烬返场等已有素材。岁爪的落点对齐实际受击者。

本轮 Windows 内容源码 `c354a6dcd326ebae5c0f6cc47e03369c642f566d`。60 段实机含 46 名、12 段技能/形态变体和 2 段羁绊，见 [角色实机审片](../artifacts/formation-vfx-pass/replay/index.html) 和 [验证记录](QA.md)。不死的黑蛇三排火沟的专属地面素材仍缺。战斗数值及守军资源保留。

## 2026-11-18 上一轮：唯一棋盘、完整守军资源库与两项技能表现修订

三个位面使用 `Assets/Scenes/FormationBattle.unity`。旧地图和替换掉的进攻方模型从现役工程移除，46 张正式卡继续可用。全部守军资源按清理前版本完整保留，包括暂未上场的守军、全部六星、正背面动作、立绘、技能特效和配置。三个位面的关底守军已接回已有的星熊、塞雷娅、玛恩纳模型。

塔露拉五费火雨三次起波，源火焰图集以无损纹理入包，施法中复用抬手动作片段，收势后恢复普攻。维维美三技能的大头炮弹在实际受击敌人身上短暂停留。运行源码 `c29719b3100fc11ddcf0e168c363876bc7d033fd`，验证记录见 [QA](QA.md)。

## 2026-11-18 上一轮：火雨、维维美普攻与岁拍地

五费塔露拉的 8 秒火雨有两波较慢横扫，实际直伤加重命中表现，雨停再挥剑。维维美普攻恢复旧 M01 的细黄弹道和漫画爆点。岁采用留存的「不寐」落爪，接触有金橙冲击，贴地保持 1.20 秒后抬起。三项已用同源 Windows Player 验证，运行源码 `925560134c8f8cda5119d0208d7186aecd0fbb2a`，详见 [QA](QA.md)。

## 2026-11-18 上一轮：五项棋盘战斗表现修订

独立 Player 录像确认深池焚毁者的连续火流连接枪口与主目标，塔露拉的旧版横向火浪按地形扫过右侧八排。维维美的步态随步幅播放，三技能大头弹体以 1.1 秒间隔出手，飞行至少 0.5 秒。卡德霍直接瞬移到守军身边的合法落点。岁的爪击有可见下落、地面冲击和约 0.20 秒停留，对右侧守军实际命中。

本机 Windows 运行内容源码 `ab93b0010ddbc71fe230707136e7fbdc24f495e0`。录像和对应测试记录见 [QA](QA.md)。

## 2026-11-18 上一轮：棋盘战斗打击反馈与四个角色专项修复

已有专属特效继续按起手、弹道和真实命中播放。缺少专属素材的攻击按斩击、咬击、弹着、火焰等类型补效果和音效。维维美恢复 19 帧走路和愚人节皮肤的三个技能表现。卡德霍沿合法路线瞬移接敌。岁战备时仍部署爪子，战斗中按实际波次从空中落爪攻击右侧守军。五费塔露拉火雨覆盖整个可见战场，四费火流贴合局部范围。战斗规则速度仍为 1×，动作基础 2×，攻速正常影响动作。

运行内容源码 `0ed405c0444344229582d142ea143672f7a0dd87`。本地 Windows 构建通过。完整 EditMode 1211/1211，相关 D3D11 PlayMode 35/35，独立 Player 前三战及结算 71/71。详见 [QA](QA.md)。

## 2026-11-18 上一轮：原作动作与特效修复版

46名正式角色的棋盘呈现已重新核对并修复。恢复此前塔露拉及旧M角色的专属原FX，改正首领技能/阶段、三段引导与真实弹道，删除统一命中线与任意层数截断。基础动画固定原作2×、攻速正常影响攻击动作，棋盘倍速按钮移除；规则速度仍1×。表现只读实际动作、命中、状态与区域事件，不增加伤害/施法/SP。

维维美采用正确“绝对主角”WIS_APRIL_G9原身体及原FX；B22恢复源体型，B08从原Spine高密度重采。B21限高6并保原比例，B08第二形态使用独立巨物固定构图。已有TacticalActor脚点深度修正身后矮墙切腰；血条读取B08/B21当前动作的可见alpha包络。霜星实际雪区独占范围层；时间0不冒充复生；塔露拉按原Actor为三费Skill_1/ignite、四五费Skill_2/explode，未借此增加原机制。来源、绑定与限制见[审片修复表](art/FORMATION_SHOWCASE_REVIEW.md)、[身体记录](art/FORMATION_SOURCE_SCALE.md)、[愚人节FX](art/WISADEL_APRIL_FX.md)、[原字段对照](art/FORMATION_RANGED_SOURCE_BINDINGS.md)。

最终Windows本机构建内容源码 **db3ab1f1b7f9f8d6a130e40722ac4b8fb23f389d**，BuildReport **1097919645 bytes、0错误、退出0**；运行美术5398文件/164清单/1067346717字节。独立1280×720 Player **71/71、0异常、退出0**，实际选择/有限交易/装备、前三战与结算通过。完整EditMode **1209/1209、24.9291183秒**；相关33个D3D11用例均有通过证据（33项首轮32通过，修正可复用夹具的驱动生命周期后呈现9/9定向复验）。不冒称一次整套33/33；详情见QA。

修复后的[审片页](../artifacts/formation-showcase-final/index.html)及三份合集：[全角色16:08](../artifacts/formation-showcase-final/00-全部怪物.mp4)、[羁绊5:12](../artifacts/formation-showcase-final/01-羁绊联动.mp4)、[逐人步态4:36](../artifacts/formation-showcase-final/02-逐人步态.mp4)。同一最终Player共122片/37344帧，1280×720/24fps/无音轨；122文件、编码、帧数与时长通过，三合集完整解码退出0。46主角色及技能变体、18组合、46源步态均覆盖，44名主动角色实际SkillCasts>0。预设靶与程序输入、跳过等待/程序步态已标注，不当自然构筑或原客户端全机制证据。旧formation-showcase与c610中间版保留为对照。

保留限制：原无Move的B11/B14/WG9/B21仍以Idle移动；B08原纹理软细节与锯齿、少数低姿态血条包络留白、拥挤阵容遮挡尚有观感余量。未宣称原世界/像素1:1、全部原客户端脚本/三向切面/未设计状态、全自然长局平衡、最终人类认可或第二机。已发射源死亡取消规则沿用。本轮仅本地提交/EXE，无推送/PR、ZIP/Releases或启动脚本，原.vscode与PackageManagerSettings本地项保留。后续提交仅补验证记录，不改变本构建内容。
## 2026-11-18 当前：全角色棋盘动作审片视频

已制作离线[审片页](../artifacts/formation-showcase/index.html)和三份带章节MP4：角色战斗/技能58段16:08、18羁绊组合5:12、46名逐人步态4:36。合计122段、37344帧，1280×720/24fps、无音轨；122文件/编码/帧数/时长通过检查，三合集完整解码退出0。46名正式角色全部覆盖；步态程序位移与真实Model施法分开标明，靶场和跳过等待均有说明。44名主动技均产生SkillCasts，囊海实际反击命中已目视。没有借录像修角色动作、技能数值或特效，问题清单见[表现核对](art/FORMATION_SHOWCASE_REVIEW.md)。

录制仅由显式`-formationShowcase`启动，生产Model、当前场景和Renderer复用；默认游戏不会创建录制器。初次GPU默认回归23/23、57.410秒；其后仅修录制工具/夹具并补步态。最终Windows构建源码 **0db04821e41686b1163eb16d8d5f5d8397977113**，**1097817740 bytes、0错误、退出0**，默认完整挑战独立Player **71/71、0异常、退出0**，真实前三战与结算通过。仓库16462文件检查通过；仅本地提交，无推送/PR/ZIP/启动脚本。审片页浏览器交互因本地file策略拒绝未运行；全部原作还原、美术认可及长局平衡未验收。

## 2026-11-18 当前：近景棋盘与纯战斗画面

按用户澄清将镜头拉近放大，保持60°俯视角。左侧布阵由12×8缩至10×8，右侧仍12×8；编辑场景保存24×8、192底格/64外围格、红10/蓝23及原四地形。准备左右固定近景，战斗采用近全屏独立固定镜头，暂停保持；买卡、换位、开关商店不重构镜头。边界检查使用实际可见像素，保留大体型身体完整显示，避免为源图集透明空间退远。

战斗及暂停隐藏羁绊、备战席与对应模型、金币/利息、经验、运营工具栏、角色详情与战绩栏，仅留战场、血条/伤害及简洁战斗HUD；商店和羁绊入口同时锁定。自然结算及下一关准备恢复运营界面。统一由战斗阶段控制显示，交易与布阵限制保持，旧玩法界面不变。

Unity场景作者/验证退出0；完整EditMode **1185/1185、18.251秒、退出0**，相关D3D11 PlayMode含旧商店回归 **23/23、48.032秒、退出0**。覆盖真实拖放、可见身体边缘、战斗格宽放大、暂停时隐藏备战模型/运营入口、真实结算及下一关恢复。仓库 **16456文件检查通过**，已目视准备大体型与近全屏暂停图。

Windows EXE已更新，内容源码 **e7da0874044ead586bdcefe71bf884afd43a2543**，BuildReport **1097785425 bytes、0错误、退出0**。1600×900及1280×720可见独立Player各 **71/71、0异常、退出0**，均完成真实有限购物/直接布阵、前三场战斗与结算；两尺寸截图已核对。普通EXE的真实鼠标/键盘验证开局选择、全屏战斗构图、自然结算及下一关恢复、空格暂停、Tab/Escape不唤出运营界面；日志无异常，测试窗口已正常关闭。本轮仅本地提交与构建，原两项本地配置保留。完整长局平衡、B21至蓝门最外沿专项与第二机仍未验证。

## 2026-11-18 最新：正常大棋盘、金币商店入口与单备战席

按用户新反馈恢复26×8地图、左12×8、红12/蓝25，保存208底格、68外围格、8+8原门和原四地形。经验/等级及购买经验移到左下；金币为右下商店入口，上方小字显示按当前金币与战备规则计算的预计利息。商店默认收拢，点击金币/利息或Tab展开底部抽屉，Escape收起，开关不重构地图镜头。取消顶部开店入口和常驻商店。

底部只绘10格备战席，不再绘独立出战排或场上角色的常驻舞台复制。棋盘本体代表上阵，备战可直接拖入合法格、场上本体可拖回备战；人口、完整占地、同名限制与原子交易保持。场上升星的合成流光落到实际脚点，侦察另一侧时跳过不可见上阵目标，避免左上角重影。既有羁绊详情保留，与商店互斥；店打开时不绘会被盖住的开战/溟痕/角色详情按钮。

Unity作者退出0；完整EditMode **1185/1185、13.316秒、退出0**，原3-7预算见证恢复为145.075秒全清进门，未调数值。随后仅补镜头固定源图集边距和场景验证，最终D3D11 PlayMode含旧商店回归 **23/23、41.131秒、退出0**。真实有限买卡→买经验→直接部署/回备战→首战结算升4级→填第四人口，以及左右视图场上合成、羁绊与输入层级均通过；已目视新大棋盘/抽屉/单备战栏。仓库16454文件检查通过。

Windows EXE已更新，内容源码 **3e358fe84b6d9f50715afeb3b199cfcc4c65bc19**，BuildReport **1097793241 bytes、0错误、退出0**。1600×900与1280×720可见独立Player各 **49/49、0异常、退出0**，完成真实选择/购物/直接布阵、前三场战斗与结算。普通EXE真实OS核对金币和利息入口开店、Escape/Tab收店、买W扣1金、场上宿主回备战腾人口、W直接上阵/回备战/侧边出售、宿主再上阵以及左侧付4金获得4XP均通过；日志无异常，测试窗口已关闭。其后只补验证文档。仅本地提交/构建，无推送或PR，原两项本地配置保留；完整长局平衡、最终观感、长期性能和第二机仍待验证。

## 2026-11-18 最新：紧凑棋盘、常驻招募与羁绊成员详情

战前商店固定在上方，不再提供收拢按钮，Tab/Escape不收店；战斗开始隐藏。固定左右镜头将全部可用格与实际角色完整安排在商店下方。地图由26×8缩为22×7，左10×7、红门col10、蓝门col21，154底格/58外围格/7+7原门；保留工业材质和两高台两掩体，中路row3直通。仍是编辑模式保存的场景，运行不重建。

羁绊栏改为战术蓝灰底、人数与点亮档位；点击查看当前/下一档、全部天然成员头像与费用、上阵/备战/未拥有状态，转职成员单列。完整效果可滚动查看，关闭或Escape返回。成员、档位与费用从本局阵容/装备实时读取，未另存激活状态；详情输入优先拦截被盖住的棋盘和上阵席位，开战关闭、结算不覆盖领奖按钮。旧玩法商店保持原可收拢行为。

已实际保存并校验紧凑场景。完整EditMode **1184/1185、12.728秒、退出2**，未通过项见下方；新增成员/徽章/塔露拉费用3项均通过。最终相关D3D11 PlayMode含旧商店回归 **22/22、39.436秒、退出0**，覆盖真实购买/拖放、两侧全格避让、成员激活/徽章变化、被盖席位输入和真实战斗结算层级。仓库 **16450文件检查通过**。

Windows EXE已更新，内容源码 **e6902c4a7fc98a90d941df31020fcf457fd144ec**，BuildReport **1097740389 bytes、0错误、退出0**。1600×900与1280×720可见独立Player各 **36/36、0异常、退出0**，通过固定商店、真实羁绊详情、前三场战斗及结算；实际准备/守军/成员画面均已目视。普通启动的真实OS点击/按键核对Tab与Escape不收店、点开迅攻成员/当前档位、滚轮查看完整效果、Escape仅关详情均通过，测试窗口已关闭。其后只补验证文档，不改构建内容。本轮仍只本地提交/构建，两项既存本地配置保留。

已知平衡限制：缩图使合法格洗牌消耗改变，固定种子的守军组合随之变化；原3-7预算预置阵容在150秒内未能全清。胜利断言仍保留，未降低守军、提高输出或增加时限以让其通过。该成型见证须继续平衡观察，不能用本轮UI通过结果宣称整局已平衡。

## 2026-11-18 最新：v0.7 棋盘完整挑战

用户采纳的 [v0.7完整设计](design/FULL_GAME_v0.7.md)、Word与参数快照均已进项目，本地AGENTS顶部记录之后以此为准。正常启动改为完整棋盘挑战，旧玩法保留菜单入口；操作和数据连接见 [完整挑战说明](FORMATION_FULL_GAME.md)。本轮只本地提交和构建，无推送/PR。

正式46人、有限经济、独立随机三名一费开局、16预案、23节点/20战斗/3补给、三次战略战备、希望、塔露拉即时抉择与动态牌库、装备合成和真实补给预占均已接入。逐人v0.7技能、全部阵营/流派、叠层、阶段与召唤替代正式模式的六模板；62张兼容卡不等于正式池，旧模式数值引用保留。

暖灰棋盘保存为26×8、208底格/68外围格，红门列12、蓝门列25；右侧扩至与左侧相当。高台21,1/22,5，掩体16,1/19,4。固定左右视图、原A商店和悬空完整占地拖放保留。新增装备、配对、防线、行动记录界面，溟痕可手动点格并检查四连通。

本轮完整EditMode **1180/1180、11.711秒、退出0**；相关D3D11 PlayMode **15/15、29.797秒、退出0**，覆盖新B卡真实购买/原生待机/长片后续页、完整有限开局、地图、站位与交易锁。原作身体/FX源核验及运行清单检查通过，仓库 **16442 tracked files / REPOSITORY_CHECK_PASS**。

Windows EXE已真实更新，内容源码 **b7d609f05902a18aa52438e69e830f97fcbcbacb**，BuildReport **1097768905 bytes、0错误、退出0**。独立打包检查成功读取 **162份清单、4768页、0 PNG回退**；可见D3D11 Player在 **1600×900和1280×720各31/31、0异常、退出0**，均通过生产选择/交易/装备路径和前三场真实战斗。已目视两尺寸开局、预案、扩展右侧和结算画面。Agent普通启动的真实OS点击另行通过开局选择、装备栏、V侦察及菜单返回旧试玩；日志无异常并已关闭测试窗口。此前隐藏窗口黑图不计作视觉证据。详情见[QA](QA.md)与`Builds/Windows/SOURCE.txt`；其后只补验证文档，不改变构建内容。

预设阵容对未改HP/ATK的1-3、2-4、3-7分别32.375/71.25/145.075模拟秒胜；终局1215000初始HP、8次模式阵亡、14装备含3徽章。裂兽完整组合成熟间隔0.925–0.950秒。这些不是自然获卡或整局通关率；自然长局平衡、全部组合、长期性能、人类手感与第二机仍待验证。

## 2026-11-17 最新：悬空抓取、固定独立视图与无限测试金币

按本轮反馈改为连续跟随鼠标的悬空角色，落点格单独吸附，影子留地，松手才提交；去掉“松开放置／交换”等落点文字和备战提示条，选中反馈改米白贴地短角。备战不显示伤害排行。

我方部署区由6×8扩大为12×8，保存地图20×8／160底格／56外围格，红门col12、蓝门col19；右侧守军与四处地形整体右移6列，保留相对布局与材质。左右固定构图按V／顶部按钮直接切换，只显示当前侧地块与角色，无平移／动态缩放。开战显示右侧，重试和下一关准备回左。角色从原锚点按时钟行军进入右区后才接敌，避免隔屏输出；死亡仍按原锚点复活。

新玩法共用商店默认无限测试金币并显示∞，真实库存／人口／等级／合成／交易阶段锁仍执行，旧Journey默认有限经济。规则与连接见[战斗说明](FORMATION_BATTLE.md)。本地AGENTS已增加最高优先级规则：没有用户明确要求不推送、不创建或更新PR；本轮只本地提交／构建。原两个未跟踪本地配置保留。

完整EditMode1083/1083、相关D3D11 PlayMode9/9、最终场景作者与Validate均通过；已核对悬空与左右独立视图GPU截图。本地Windows EXE已更新，1097357209 bytes／0错误，内容源码`5b95b692`；1600×900与1280×720独立Player各63/63、0异常、退出0。仓库9047文件检查通过。证据与范围见[QA](QA.md)，均为生产接口加速重放及真实GPU画面，不冒称OS鼠标或人类试玩。本轮仅本地提交，无推送或PR操作。原作复杂角色能力／羁绊、全员自然运营、第二机和人类手感仍待验证。

## 2026-11-17 历史：动态落点预览、多格布阵与左右战场镜头

当前地图风格按用户意见暂用；新增动态角色拖放、完整占地预览和左右关注区。拖动显示绿色合法／红色非法／金色交换格及落点说明，使用原有idle帧的半透明预览；原位置在松手前不提交，非法落点、取消和侦察切换保持卡牌／席位／金币／站位原样。完整矩形校验同时用于预览、落地、交换和备战入阵；跨关、合成与复活保存锚点并回到占地中心。人口仍按角色数计。

现有43张角色卡配置均已适配显示、原动作源与占地，42种进入正常有限商店；银狼仍沿原规则关闭。爱国者、泥岩、钵海收割者、首言者暂用2×2，其余1×1；巨像只保留支援元数据，不新增招募。岁影B21只有设计稿且无运行资源，用户明确本轮跳过。原生角色在准备阶段播放现有动态idle；维维美静态idle仅加轻微呼吸、无伪造death帧。角色按实际需要预热，不在开局解码全部43套。

正常整备聚焦左半，按 **V** 或顶部按钮查看右半守军，再按V返回；侦察和镜头过渡不提交地图部署。开战自动平滑转右，重试／下一关准备回左，镜头不消耗模拟时间。112底格、右侧高台／掩体、门和材质保持当前版，只将六处遮挡左下部署格的前景构件向外移动。`FormationDeploymentTools.Configure`保存43张原卡引用并幂等执行前景避让。

本轮保存场景校验／编译通过；完整EditMode **1078/1078**，最终相关D3D11 PlayMode **8/8**，Windows x64 Development **1097295472 bytes、0错误**，均退出0。构建内容源码 **a76930987bf0b9dcf982b406a0e605eded0b59d2**，Runtime DLL SHA256 **67FAD767AD4C13AB8321F02522BCA606C38EA397A9E1BAE3EEA12C51D833D350**。1600×900与1280×720独立Player各 **63/63、0异常、退出0**；另有爱国者／泥岩的GPU多格实际拖放与动态idle夹具验证。已目视两种视角、落点预览、大单位、交战和结果图。EXE和SOURCE.txt更新，详情见[QA](QA.md)。

占地目前用于战前排布；战斗碰撞与射程仍按原中心规则。新增角色战斗仅复用六类简化自动技能与本模式试验面板，完整原作机制、羁绊、全卡池自然五关经济／平衡仍未迁移验收。OS鼠标核对遇其他前台窗口遮挡且无法置前而停止，本轮不记为人工鼠标通过；程序输入重放和上述真实GPU画面有独立证据。第二机、长期性能和最终交互手感仍待试玩。

## 2026-11-17 历史：暖灰混凝土工业棋盘与守军地形

用户确认新的工业棋盘概念图后要求“按这个做做看”。当前新玩法地图已改用细颗粒暖灰哑光混凝土、窄格缝与磨边，去掉道路白短线及强交替色差；补齐工业服务走道、侧墙、栏杆和钢结构，保留逐格紧贴的8红／8蓝完整透明门。新地形为两组2×2高台和两道2×1低掩体，保存于 `FormationBattle.unity`，编辑模式可修改，Play不重建整图。纹理复用既有AI运行素材，原工业与门资源、新项目几何分别保留来源，不把概念图贴成地板或称为逐像素复刻。

`FormationBattleTerrainAuthoring.regions` 在开局复制为模型只读布局；守军避开掩体，远程优先高台，角色、血条和命中反馈读取同一高度。固定轮廓绕行同时用于接敌与清场后进门，短射程近战可在台边攻击；没有增加高地免疫、减伤、射程加成、视线遮挡或破坏玩法。原A商店、六种自动技能样板、原位复活和“全清后实际进蓝门”的核心保持，坐标／高度为本轮试玩值。作者入口见[地图说明](art/FORMATION_INDUSTRIAL_MAP.md)。

本轮真实Unity编译与保存场景校验通过；完整EditMode **1054/1054**，相关D3D11 PlayMode **6/6**，Windows x64 Development **1097240285 bytes／0错误**，全部退出0。构建内容源码 **ebf323d05fd06ca6d492e86ac80c9dfa52621223**；Runtime DLL SHA256 **84254CB6F65B500214C21412402A22DB487FB283438A10B32D3E59C2B2E682C1**。1600×900与1280×720可见独立Player各 **56/56、0异常、退出0**，包括真实交易／布阵指针加速重放、保存地形、台上落脚、实际行军无穿透、暂停／复活、清场进门与跨关。已目视实际地图、原A商店、交战／技能、胜利及复活截图；常用EXE与SOURCE.txt已更新。记录见[QA](QA.md)。

本轮没有执行完整OS鼠标操作链，不把程序重放记成人类试玩。概念与实机光影细节仍有差异，最终视觉与自然五关经济／平衡、全角色与完整羁绊、第二机和长期性能未验收。既存.vscode／PackageManagerSettings保持未跟踪；无启动脚本、ZIP／Releases或自动合并。

## 2026-11-17 历史：保留棋盘、接入原模型预览的材质与外围

用户看过项目外原布局模型渲染后，最新明确要求“整体还是要棋盘风格，做进游戏试试”。原窄通道仅用于核对美术，不改变已定矩形布阵机制。当前接入保持 14×8／112 个平地格、左六列布阵、col6 红门和 col13 蓝门各八个；灰金属方格有轻微交替明暗，外围补 28 格白高台和 16 格灰侧台，厂房、脚手架与原背景继续使用源网格。

本模式新增独立 `FormationBoardMaterialTools`／Surface 和 Gate 材质副本，源 UV2 采样 RGBM 环境光、原反射立方图与当前棋盘布局的实时阴影；不复制旧走廊的遮光体或 Shadowmask 到新棋盘。门保留原几何、贴图和透明混合，并按模型预览加入 Tint／乘二显示。旧图与现版本的门顶标识差异仍存在。原 A 商店、角色动作、交易模型和战斗数值不变。

本轮 Unity 编译与保存场景校验通过，相关PlayMode 6/6、完整EditMode 1040/1040均退出0。构建内容源码 `18d2481ea7975182c94ee1dd15a35827e135118a`；Windows x64 Development 1097061293 bytes、0错误／退出0；1600×900与1280×720可见独立Player各53/53、0异常／退出0。已目视实际棋盘、原商店、交战／技能、胜利与复活帧。普通EXE的黄色入口已实点进入新棋盘，后续鼠标购卡核对遇其他窗口遮挡而停止，未将其记为本轮完整OS交互通过；生产交易／指针与战斗闭环已有两尺寸程序重放验证。EXE和SOURCE.txt已更新，后续仅补文档，详见[QA](QA.md)。用户最终观感、完整自然运营、第二机和长期性能仍待验证。

## 2026-11-17 历史：LS-5 原作环境、原 A 商店与显眼入口（画面已被用户否定）

用户在查看《明日方舟》LS-5 原关卡图后明确同意接入。本轮改用原作地砖、台面、工业外围与 `BG_Qcity` 远景的实际网格和贴图，重排为 14×8 开放矩形战场；112 个格对象与外围均保存于 `Assets/Scenes/FormationBattle.unity`，编辑模式可查看和修改。红门放在左侧六列部署区后的 col=6 整列，蓝门放在最右 col=13 整列，各八个；每格保留一个原作全高透明分层门，缩放为 1，相邻格逐个紧贴。先前 AI 绘制庭院与方块式重建已被本轮修订覆盖，来源、坐标与兼容显示边界见[地图说明](art/FORMATION_INDUSTRIAL_MAP.md)。原资源重排和兼容 Shader 不等同原关卡烘焙光照、粒子及后处理的逐像素复刻。

整备界面共用用户指定 A 版“十三关浅色商店”的 `ApprovedShopPresentation`／`ApprovedUi` 实现：五格商品、金币／经验、上阵及十格备战平台、真实角色待机模型与购买／合成表现。原行动也使用这套共享呈现；交易仍读取 `ShopTrialModel`，席位由 `ShopSeatLayout` 管理，`FormationShopSession` 将真实卡实例与站位接入新战斗，不维护额外经济状态。默认行动准备界面新增醒目 **“战前布阵 · 新玩法试玩 ▶”** 按钮，旧右上菜单 **“矩形攻坚 · 新玩法 Demo”** 仍保留；EXE 默认仍进入十二关行动，不新增启动脚本。

战斗规则保持战前布阵与跨关继承、随机递增守军、自动攻击和技能、阵亡后原格复活、限时清场后由存活本体实际进入蓝门获胜。真实金币、有限库存、三合一升星、一费四星、买经验扩人口、刷新／锁店、出售及幂等奖励继续接入。试玩初始 3 级、12 金币、士兵／重装防御者／弩手三人；只开放重装防御者、猎狗、士兵、弩手、术师、传令兵六种样板，技能是本模式简化自动样板，完整羁绊和复杂原作能力仍未迁移。

**本轮验证已完成。** 最终地图编译／保存校验通过；完整 EditMode 1040/1040、新场景 D3D11 PlayMode 6/6、原商店回归 7/7 均退出 0。构建内容源码 `8bf1adda61270b605f4d1398b9dfbec6dbd626af`，Windows x64 Development 1090984461 bytes／0 错误／退出 0；1600×900 与 1280×720 可见独立 Player 各 51/51、0 异常／退出 0。Agent 已实际从默认界面黄色按钮进入新玩法，购买术师、买经验到四人口、快速拖入第四席位、拖头换位、自动通关并领奖到第二关；四人和手调站位保留，金币 3→8。窗口已恢复新挑战首关整备、收店显示完整地图，Tab 开店。EXE／SOURCE.txt 已更新，后续提交仅补文档。详细证据与失败修正见 [QA](QA.md)；下面 `f5aef7a5` 等属于历史。用户最终美术观感、完整自然运营／长期平衡、全部角色与羁绊迁移、第二机验证仍待完成。

## 2026-11-17历史：绘制庭院与真实商店（画面已被本轮修订覆盖）

用户明确否定上一版方块地图。本轮沿用此前批准的工业庭院 PNG，保存为2.5D环境背景、112个水平投影地面格与实时战斗角色，补回厂房、吊机、灯光、前景和城市环境；8红／8蓝门改为低矮、逐行分开的门标。地形与投影资源均保存在原独立场景，旧方块生成菜单退役；不是完整三维建筑还原，用户最终观感仍以本轮试玩反馈为准。

新模式已接原商店的实际交易与席位模型：五格购卡、金币、分费有限库存、三合一升星、一费四星、买经验扩人口、十格备战、锁店／刷新、出售及幂等通关奖励。购买实例进入战前军阵，合成和换关保留站位；战中禁止交易。初始3级、士兵／重装／弩手3人、12金币是短流程试玩初值。目前只开放六种已有自动战斗样板，完整羁绊和复杂原作技能尚未迁移。详细规则与操作见[固定战场布阵](FORMATION_BATTLE.md)。

本轮编译、保存场景校验、完整EditMode1040/1040、最终D3D11相关PlayMode6/6均通过。构建内容源码`f5aef7a5`，Windows1073220177 bytes／0错误／退出0；1600×900与1280×720可见独立Player各42/42、0异常、退出0。Agent真实OS鼠标走通购卡扣金、买经验升人口、备战拖入第四席位、场地换位、自动战斗获胜、领奖进下关和军阵／站位继承，修复了实机发现的快速拖放漏输入。已重开新挑战、收起商店，窗口留首关完整新地图整备；Tab打开真实商店。常用EXE及SOURCE.txt已更新，详见[QA](QA.md)。技术通过不替代用户美术观感、完整自然运营或第二机验收。

## 2026-11-17历史：工业庭院与中线红门（观感已被用户否定）

按人类确认的工业地图看稿接入真实3D静态场景，中线虚线处8个红门、最右8个蓝门。112格、角色站位/复活、随机守军和胜负规则保持；门架无碰撞、不恢复手动发兵。外围厂房、卷闸门、管线、通风设备与货箱保存于场景，材质复用已登记工业素材，未将概念图铺成地板。编辑入口和权利来源见[地图说明](art/FORMATION_INDUSTRIAL_MAP.md)。

实际Unity编译、场景校验通过；最终D3D11相关PlayMode4/4、退出0。构建内容源码`1bd3e438`，Windows1068633173 bytes/0错误/退出0；1600×900和1280×720可见独立Player各37/37、0异常/退出0，包含新场景706个保存网格、原战斗胜负及复活流程。已目视新地图整备与胜利帧，Agent真实OS鼠标另核对新镜头下的角色上半身选择、拖动换位与新挑战，窗口留首关整备。常用EXE和SOURCE.txt已更新。用户最终观感、第二机和长期性能尚待验证。

## 2026-11-17：固定战场布阵基础 Demo

用户确定的新常规战斗基线已写入 GDD 顶部及 [规则与操作](FORMATION_BATTLE.md)：固定矩形地图、左半自由站位并跨关保留、右半公开随机递增守军、自动交战与技能、阵亡后原格自动复活、限时全清后至少一名存活本体进入蓝门才胜。旧行动暂保留运行，不覆盖新规则。

新增独立保存的14×8场景、六种现有怪物动作、五轮守军、真实伤害/治疗/血条与复活状态。初始四人，明示免费扩编到六人和升至三星，用于快速比较成长；不是商店自然获取或完整羁绊迁移。技能采用本模式简化样板，尚非全角色原作能力。时限90秒、复活8秒均为试玩初值。

Unity6000.6.5f1实际编译与112格保存场景校验通过；完整EditMode1031/1031、最终非batch D3D11相关PlayMode3/3通过，真实退出均0。最终运行源码`341a6c9d`，Windows构建1068332685 bytes/0错误/退出0；1600×900、1280×720可见独立Player各37/37、0异常/退出0。Agent真实OS鼠标已走通普通菜单进入、头部单击不误移、拖动换位、暂停冻结、清场后仍须进门、获胜后下关继承，并以新随机守军重开留在首关整备。操作和范围见QA。此为免费样板与加速重放，未完成用户自然试玩、完整运营/全部原作能力迁移、长期平衡或第二机验证。

## 2026-11-10：中期再加强

以`7ee8202`为基线，根据继续试玩反馈将第5关守军生命/攻击提高15%/5%，第6、7关20%/8%，第9关5%/3%。八战总HP现为386/767/2437/3322/5591/9071/12447/14479。第2/3/10/12、六星人数4/5/8及维维美1500/3000/7500HP保持；只改20名守军血攻，不改人数、技能档、地图、路线、波次、DP或经济。源JSON经Author生成Journey和四份StageBattle，其他地图/专项不受影响。

真实模型重跑基线2016场、候选1176场，每个预置42种部署策略。第6六一星混编24→4，第7六一星成型42→23、六二星成型42→42，第9双二星塔露拉＋维维美23→23。成型队仍有多种可行出兵，杂牌压力更大；这些是有限库存预置，不能推广为玩家胜率或自然成型概率。完整EditMode1020/1020、相关D3D11 PlayMode5/5和8192文件仓库检查通过。默认EXE已重建1068133570字节、0错误、退出0；源码绑定见Builds/Windows/SOURCE.txt。新一轮自然运营、独立Player操作与主观手感仍待试玩。详细证据见QA。

## 2026-11-10：难度梯度与缺金币商品置灰

已按“前9关偏易、最终关双二星塔露拉＋维维美仍难突破”的实测修订。前中期逐步增强，第10小调，第12守军生命/攻击相对26310eb改66%/68%；八战总HP386/767/2120/2768/4659/8638/12447/14479。六星人数4/5/8和全部技能机制保留，地图、DP/XP/金币保持。维维美正式v2生命提高至1500/3000/7500，攻击/技能与旧专项保持；逐人值见CAMPAIGN_JOURNEY_V2。

商店金币不足时整张商品和头像变灰并提示“金币不足”，卖卡回款恢复，兼容无限金币，不改变交易规则。关键数据流为journey-authoring→Author生成Journey/StageBattle，玩家规范JSON→一致Resources镜像→CampaignV2Balance；灰色直接读取真实Shop.CanAfford，不维护额外余额状态。

新真实模型复现基线双核末关0/42、维维美死亡中位11.675秒；两轮候选后双核9/10/12为23/25/18（42种部署），终关胜例两核心均实际部署并开技，维维美强化炮结算中位从0.5升为6。前中期混编明显更难，成型羁绊队仍可通过。有限库存预置不是抽卡概率或玩家胜率，单核维维美参考仍无胜例，6条自然搜索未得到全胜见证，人类完整运营待验。

完整EditMode1020/1020通过，19个不同相关PlayMode均取得通过结果（新UI截图布局夹具修正后单项1/1）。默认EXE已重建1068133570字节、0错误；双二星终关独立Player按真实接口108.35模拟秒获胜，2276项逻辑检查通过。隐藏窗口15项截图仍黑图失败，整体passed=false/退出1；商店视觉以真实非batch GameView截图验收，其他战斗视觉用PlayMode，未冒称Player截图通过。源码绑定见Builds/Windows/SOURCE.txt，细节见QA。

## 2026-11-10：后期六星与推荐血攻已接入

已按本轮确认应用正式十二节点防线：第7关五人增强血攻，第9/10/12关六星为4/5/8名，总人数仍8/10/12。终关八名六星为斩业星熊、塞雷娅、新约能天使、凛御银灰、玛恩纳、荒芜拉普兰德、圣聆初雪、望；第7/9/10/12基础生命合计2912/7510/13102/21938。完整逐人参数见CAMPAIGN_JOURNEY_V2。这是已实施的试玩初值，不代表最终平衡定案；玩家怪物、DP/经验/金币、前期、地图和旧专项保持。

同步修正新换入六星部分技能未读取正式T档参数，以及新约能天使开技射程0的问题；重开初始化和弹药显示一致。Author/Validate通过，1016个不同EditMode用例全部获得通过结果（首跑1014/1016，两项测试取错伤害字段，修正后本组26/26）；相关D3D11 PlayMode14/14通过，涵盖三张后期真实地图与旧专项/火雨/混编回归。详细失败、修正和证据见QA。

实际模型显示后期压力提高：六条自然运营搜索首次受挫在第9/10节点，未取得新参数整局全胜见证；首败即停止不等于生命耗尽。756场单关边界中，终关二星塔露拉整合雪怪成型队6/42策略获胜、三星塔露拉核心28/42，普通低投入对照无胜例。阵容为有限库存预置，不能当作自然获取概率或玩家胜率，仍需人类试玩。

默认Windows EXE已重建：1068117283字节、0错误，源码绑定见Builds/Windows/SOURCE.txt。独立Player终关预置三星核心按生产接口自然获胜，62.4模拟秒、1336项逻辑检查通过；隐藏窗口15张ScreenCapture全黑，可见帧检查失败，整体结果仍为false，不能算Player视觉通过。三张后期地图的相机截图及火雨/混编视觉证据来自PlayMode，最终场景夹具重跑1/1通过；人类整局与第二机待验。

## 2026-11-10：恢复正式地图火雨与混编命中特效

已修复两处表现回归：八张正式地图的新地面名称未被火雨投影识别，导致有伤害但整段火雨隐藏；混编命中层错误读取编队首卡，导致低费首卡时维维美爆炸表情和塔露拉目标命中层缺失。现在火雨读取实际保存顶面，命中层按实际来源实体读美术；已命中后来源死亡保留尾段，重开清理立即隐藏。没有改伤害、角色面板、资源、地图或玩法。

修复前两项Unity回归准确失败；修复后16个相关D3D11 PlayMode用例均有通过结果，含八张实际地图GPU开关对照、暂停、结束、重开及正式末图混编。新八图测试曾误包含商店待机预览，收窄到火雨自有Renderer后4/4通过，失败记录保留。截图是相机表现夹具，不冒称正常运营或OS鼠标试玩；详细证据和构建结果见QA。

该次特效修复时第9/10/12节点六星仍为2/0/3名，守军降面板后再加DP使后期明显宽松。当时列出的[候选建议](CAMPAIGN_JOURNEY_V2.md)尚未应用；随后已按用户要求接入，本页顶部为当前4/5/8名六星及强化血攻的状态，下节旧数值仅作历史记录。

相关EditMode37/37、仓库8192文件检查通过。最终Windows构建1068111123字节、0错误；两份最终独立D3D11 Player均退出0，塔露拉火雨GPU/暂停/伤害/结束与维维美14项动作/范围伤害/弹药检查通过。维维美专项曾被默认Journey启动抢占，已补专属驱动启动排除并重建验证；普通启动不变。常用EXE已更新，源码绑定见Builds/Windows/SOURCE.txt；未执行候选难度、第二机或人类整局验收。

## 2026-11-10：递增DP与全部节点固定4经验

正式Journey的第4节点为补给、无部署DP；其后六场战斗目标倍率依次1.5/1.6/1.7/1.8/1.9/2.0。八战总DP改为10/12/21/26/31/36/42/48，分波为10；12；10+11；13+13；15+16；11+12+13；13+14+15；14+16+18，总226。总量先向上取整，再按原权重最大余数分波，同余数后波优先。45名B档守军、地图/路线/时长、每卡次数/CD、换波余DP不结转及无自然回复保持。

每节点结算固定4XP，包括胜利、败局、致命败局和补给。重复结算不重复发放，10级回执仍4XP、内部XP按原封顶归零；旧独立模式保留原语义。终战前自然44XP，全部12节点48XP，10级最低购买24次经验、96金。真实Shop的28项检查、24组经济账本全部通过，现金/库存守恒；账本不模拟战斗与生命。

完整EditMode1003/1003、六组D3D11 PlayMode29/29通过；最终Windows x64 Development构建1068110487字节、0错误。三种子/两政策的六条真实经济与战斗搜索有三条全胜，其余三条在终关未突破。首个见证为73191/formation-funded-pairs，535.90模拟秒、61次部署、末关8级/20金，全部12次回执均4XP。当前扩容显著放宽难度：第7配对42/42对混编38/42，终关37金组双方均28/42；不能沿用旧版杂牌对照全败的结论，亦不把策略分母当玩家胜率。

首轮1280 Player已完成12节点/8战全胜，但两张信息页截图拍到商店素材加载画面而视觉检查失败；验证驱动改为等待素材完成后连续两帧再拍摄，未降低判据或改游戏输入/结算。最终1280×720、1600×900独立Player各11750/11750全部通过、正常退出0，均为full-natural-replay、12节点/8场战斗全胜、生命100/100、末关8级18XP/20金；全部12回执均4XP，终关实际分波14/16/18。已目视核对补给结算经验＋4、终战DP及修正后的信息页。程序调用生产交易/指针/技能接口，不冒称真实OS鼠标或人类胜率。旧7f64d25记录只属于旧DP/2XP参数。

## 2026-11-10：守军逐步增加与难度回调

按最新试玩反馈，八场战斗（节点2/3/5/6/7/9/10/12）改为1/2/3/4/5/8/10/12名守军，共45人；第三场战斗只有3人，第9节点才到8人。保留守军的基础生命相对上版降低55–80%、攻击降低60–78%，终关芙蓉移动到合法高台(12,4)，打破对塞雷娅的双向回奶。基础HP总量为351/639/1462/1786/2329/3880/6184/9660；技能阶段、护盾、治疗另算。原低DP、高费降费、双倍金币、整合成员加成、三赠卡及跨关羁绊/倍速/静音偏好保持。

最终真实Shop与ManualBattle搜索找到seed73191、formation-funded-transition的正常获取全流程胜例：12节点/8战全胜，41次部署、583.70模拟秒，末关9级、一星塔露拉、终关122.30秒/6次部署，生命100、结束21金币。1280×720和1600×900独立Windows Player均重放完整运营和战斗，各12562/12562检查通过、正常退出0；明确为程序调用生产指针/交易/技能接口的固定种子重放，不是真实OS鼠标或人类胜率。

完整EditMode989/989、六组D3D11 PlayMode29/29通过，Windows x64 Development构建1068109871字节、0错误。新配置测试以源/生成一致、合法资源和人数渐进约束代替旧HP与人数镜像表。源码及当前EXE对应提交见Builds/Windows/SOURCE.txt。

同投入11组配对共924场：终关37金二星塔露拉核心7/42种合法出兵策略获胜，混编0/42；第9关同组混编23/42，优于核心7/42。单纯八整合缺少合适输出/部署分配的样板仍0/42。六条自然搜索仅1条全胜，3条止于第9、2条止于第7；搜索遇首败即停，不能当作实际生命耗尽或总体通关率。当前结果支持前期宽松、后期需要阵容和出兵配合，不能承诺任意羁绊队必胜或所有混编都失败。完整参数、对照及复现见QA和CAMPAIGN_JOURNEY_V2。

## 2026-11-10：整合成员生命/攻击强化与塔露拉构筑参考

按人类确认，整合2/4/6/8档在原免费援军之外，为战前编队的整合成员最大生命和攻击＋10/20/30/40%，包含塔露拉等五费。最高档、6需2编制/8需3编制及原援军总星成长保持；与萨卡兹/传令等同类队伍加成相加。援军和派生体不独立再加，复起/重复部署/暂停/重开不重复叠。塔露拉保留整合单标签，手动六波火雨固定基值不变；原本读取攻击倍率的自动雨/技能沿原口径受益，三星v2二阶段生命正确保留一次强化。

完整EditMode1003/1003、六组相关D3D11 PlayMode28/28通过；22项新增用例覆盖真实伤害、五费双阶段、支援边界和UI。首轮21项旧断言按新编队预算逐项推导修正，未放宽容差。Windows x64 Development最终构建1068120111字节/0错误；1600×900及1280×720可见独立Player各2831/2831，检查真实开局及8整合下三星塔露拉强化生命/攻击，终关136.4模拟秒/5次部署自然胜利。该项明确为有限库存高星单关夹具，不是完整正常运营通关。实际范围及早期验证代码空引用修复见QA，常用EXE与SOURCE.txt随本轮更新。

两套全两星八人有限库存终关夹具：8整合/4游击/2雪怪/2感染在42种策略中3种自然胜利；8整合/5雪怪/2游击14种，分别需63/75金基础购买成本，不含搜牌/经验。它们是直接Preset的单关构筑验证，不是正常获卡或完整行动胜率。运营参考写入CAMPAIGN_JOURNEY_V2：前期低费整合过渡、6级小搜质量、8级补四费、9级主搜塔露拉，二星为常规目标；当前整体人类难度和自然运营通关仍待验证。

无新美术、场景/Prefab/包/设置修改、启动器、ZIP或Releases。原本地未跟踪文件保留；源码继续原功能分支/PR #108，人工合并。

## 2026-11-10：跨关偏好、默认静音与低DP强化防线

同一挑战跨场景恢复羁绊观察快照，不重复播放未变化的激活；实际升档、降档后重新激活仍提示。1×/2×及音效选择跨关、重开本关保留；新挑战恢复1×/静音/空快照。六个动态音源均受Muted控制，普通交战音源创建即静音，现有按钮仍可开启。

正式八战DP恢复10/12/14/16/18/20/22/24及原波分配。12种正常四/五费卡部署DP降到4/5/6、5/6/7，低费、次数/CD、招募价及旧试玩保持。守军共60名，各战1/2/8/8/9/10/10/12；原核心生命/攻击按当关×2/2/2.5/3/3/4/4/5，新守军使用已接入基础干员与同关倍率，护甲/技能/原地图保持。关卡情报名单支持滚动、提示改成三行可读文本。基础金币总136，利息/连胜金币也×2；初始5金、买经验/刷新/售价退款不变。

完整EditMode981/981，六组D3D11 GPU PlayMode29/29通过。经济生产Shop/.NET22检查及12组种子交易审计通过；73191在全胜经济前提下29次购XP花116金、28次招募34金、5次刷新10金，终战前10级余61金。自然运营搜索21条未找到整局全胜；定向合法买现店1金币游击战士并调整编队后可过第3节点，当前见证到第4后于首Boss停止，不能宣称已验证整体通关难度。三星塔露拉高星终关夹具12种策略10胜，不代表能正常拿齐高星。

Windows x64 Development构建1068117723字节/0错误/退出0；最终1280×720、1600×900可见独立Player各2965/2965、退出0，先完成真实开局交易/暂停/2×跨关/默认静音/重开，再单独验证有限库存高星夹具的12人终关，143.25模拟秒/5部署自然胜利，实看名单上下滚动、火雨与结算。结果明确mode=saved-stage-fixture、naturalJourneyCompleted=false，并非12关正常运营通关。常用EXE已更新，对应提交见Builds/Windows/SOURCE.txt。

无新美术、场景/Prefab/包/设置修改、启动器、ZIP或Releases；原本地未跟踪文件与16份原meta字节保持。第二机/新克隆、真实OS鼠标、完整PlayMode与自然运营通关尚未通过验证，当前强化参数仍待人类试玩。详见QA。


## 2026-11-09：提高波次DP、三赠卡与可整备奖励开局

按人类反馈删除出发登记，正式行动为12节点（4补给＋8战）；开局直接奖励关，5金/1级/100生命，随机赠3种不同1–2费一星卡并扣真实库存，1张入编、2张备战，首店免费生成。奖励关可正常拖动换位/交换/备战，领取即取消拖动并锁定，奖励幂等。银狼暂不进入任何正常商店，独立角色试玩保留。八战总DP14/18/32/36/40/54/60/66，中后期每波16–22；关号/掉血随遭遇平移。规则见[当前行动](CAMPAIGN_JOURNEY_V2.md)。

Unity Author/Validate通过，16份战斗与波次meta保持GUID；二次Author字节幂等。最终完整EditMode962/962、六组相关D3D11 GPU PlayMode17/17通过。真实有限模型3种子×5政策共15条搜索，14条完整全胜、1条在第9关搜索未过；这不是总体玩家胜率。塔露拉一星八人/二星核心两组在第5/12关各42种出兵政策均自然胜利；三种一星两费无羁绊也在终关42/42获胜，说明本轮DP显著放宽，仍需人类试玩调校。独立经济16项检查/9组库存现金审计通过；10级终战前最少需116金买XP，大于完全不消费上界112金，暂不可达。

最终运行代码`1e764fad51533e99deff3a3a9a3f044481fde0b8`（资源meta的Git缓存漏识别已补齐，交付提交见SOURCE.txt；构建输入字节保持），Windows x64 Development构建1068073043字节/0错误/退出0，常用`Builds/Windows/YesterdayConvoy.exe`与SOURCE.txt已更新。可见独立Player1280×720与1600×900各9638/9638通过、完整12节点自然重放、8战全胜并以100生命结束，终局8级/11金；实际有限交易、三赠卡、奖励换位、42种商店角色、每波DP/次数/CD/技能、跨图结算与源配置只读核验通过。已实看开局“集结采购”、三卡1编队2备战、换位及结算；首轮发现旧赠卡提示与背景地图标题，修正并重建后两尺寸重新全程通过。原两项本地未跟踪文件及SHA256保持，无场景/Prefab/包/工程设置改动、启动脚本、ZIP或Releases。未测完整PlayMode、第二机/新克隆、真实OS鼠标与总体人类难度；详细范围见QA。


## 2026-11-09：逐波白线箭头与跨关玩家生命

按人类确认恢复昨天树海的白色底线、流动亮段和方向箭头，保留当前波唯一显示、红门悬停替换、地道段隐藏及暂停冻结。十三关新挑战100生命；败局按剩余守方防御比例扣血，有生命可继续下一关，归零才结束。按“后期多扣”反馈，第3/4/6/7/8/10/11/13关最大扣血为20/20/30/25/30/45/35/60，向上取整，均为待试玩初值。补给和胜利不扣，跨图/重开本关不回血。末关未突破但存活显示行动结束和真实突破场数；败局基础金/利息保留，XP0、连胜清零。

运行源码`ef90658ceb20474d712120f7907595f020cdbf42`；完整EditMode953/953、相关GPU PlayMode22/22通过。Windows x64 Development构建1068071567字节/0错误/退出0。可见独立Player1600×900完整13节点重放16231/16231通过，末关自然Lost202秒/剩防御2/6、扣20生命并以80生命生还结束；1280×720完整13节点16218/16218通过，八战全胜/末关200.4秒、100生命。已实看白线箭头、生命HUD与两尺寸结算，实际跨图生还/补给/不回血/归零边界由PlayMode覆盖。最初Hidden窗口重放数据一致但34张截图检查失败（黑帧），不当作视觉通过；最终可见窗口重验成功。

常用`Builds/Windows/YesterdayConvoy.exe`与SOURCE.txt已同步。原52份VFX meta按人类本轮要求单独提交`d1ad89b`；`.vscode/`与PackageManagerSettings仍仅本地保留。无场景/Prefab/Packages/ProjectSettings改动、启动器、ZIP或Releases；未测第二机、新克隆、真实OS鼠标、完整PlayMode与总体难度/通关率，具体见QA。

## 2026-11-09：清理试玩启动器，后续直接使用EXE

按人类要求，删除9个跟踪启动器（根目录2、tools下6、浏览器预览1），另清掉本地Builds中12个旧副本，不再创建或分发 `.cmd`，也不改用 `.bat`。直接打开`Builds/Windows/YesterdayConvoy.exe`默认进入十三关，其余试玩从游戏内菜单选择；HTML预览直接打开。README、当前模式说明、共享交付规则与本地AGENTS已同步，仓库检查拦截新增CMD/BAT。下方历史条目中的启动器路径已退役，仅保留当时交付记录。

本轮仅清理启动器、说明和仓库检查，不改Unity资源或运行代码；不重新构建EXE。原56份本地文件以及当前EXE/运行DLL SHA256均保持，真实检查范围见QA本轮条目。

## 2026-11-09：路线指引改为淡色流动虚线

人类确认项目外看稿并要求虚线流动后，十三关、八图自由试玩与树海已共用路线绘制：只显示本波路线，红门悬停/拖入时替换预览，旧波不叠画；取消实线底层、描边和箭头，地道连接段继续隐藏。暂停冻结流动，实际路线与战斗数值保持。设计初值写入GDD顶部。

运行源码`a97ec38d1ce2f9176849099264fad4ad5a0e9ce5`；完整EditMode918/918、相关D3D11 GPU PlayMode28/28通过。Windows x64 Development构建1068065343字节/0错误；最终可见EXE正式流程短测1600×900为68/68、1280×720为40/40，树海1280×720为75/75，均退出0。正式第一战的单路线/悬停/流动/暂停实帧和树海画面已查看，28张真实连续帧另编码为GIF；树海固定策略仍自然Won193.4秒。常用EXE与SOURCE.txt已更新，原十三关启动器直接可用。原56份本地文件SHA256保持，无场景/Prefab/包/工程设置修改。本轮未重跑完整十三关、第二机或真实OS鼠标；具体证据与边界见QA本轮条目。

## 2026-11-09：十三关经济、波次难度与信息界面修订完成

根据人类实玩反馈收紧经济和出兵：开局5金、前两补给3/4金；十三关采用树海波次和长CD，八战总DP初值10–24。正式守军减少为15名并提高单体面板、覆盖实际开放路线。金币/经验统一左下，商店全等级概率查看，羁绊全成员亮暗和逐档描述同时接入。最新设计规则见GDD顶部，原参数与验证留在下方历史条目。

Unity数据生成/校验通过，最终完整EditMode918/918、相关D3D11 GPU PlayMode66/66通过。真实有限经济模型seed73191已找到完整13关合法操作记录：76条运营命令、48次部署，无手动技能/额外资源，8战共767.90模拟秒，终局7级4XP/10金。第11关用当前免费店正常招募的宿主百夫长完成承伤突破，终关重新选择已拥有的雪怪/再生与前排；不借用后续奖励或强制胜负。第10关关键部署提前0.5/1秒仍合法获胜；终关部分时机扰动失败/触发原CD拒绝，未把它们伪称全部通过。

最终运行源码`833ba62ef3eb0951def032785584394e01982968`，Windows x64 Development构建1068063767 bytes/0 errors/退出0；可见D3D11独立Player1600×900、1280×720各 **16197/16197、完整13关自然重放通过、退出0**，实际现金/库存/编队/形态、波次/部署CD、每关伤害/胜负/奖励与模型一致，源Journey/Battle/Waves不回写。已实看两尺寸概率表、成员亮暗/最高档、左下金币经验与最终结算；不透明详情底板、长卡名适配和模态遮住承契标志复验通过。常用EXE与`十三关行动试玩.cmd`已更新，SOURCE.txt绑定最终运行源码。

固定见证/有限构筑对照不代表总体通关率或人类流程时长达标，终关仍偏紧；第二机离线/新克隆、真实OS鼠标与完整PlayMode未执行。原基础HP12840/24人改为14360/15人，平均每人535→957.3；15人均可消灭，原独立模式数值保持。原56个本地文件继续保留、不混入提交。源码沿原PR #108更新，无自动合并、ZIP或Releases。

## 2026-11-09：十三关行动v2接入与本地试玩

人类批准完整流程并要求接入。默认Campaign与怪物选择页进入十三关行动：五次保送补给、八张已有独立地图、24名正式守军，场景不在Play生成；真实金币/库存/商品/编队与培养跨地图保留。本关重开保留运营，正式失败结束整局。正式v2面板/技能/九羁绊/巨像与旧专项隔离，银狼后续数值继续暂缓。操作、数据与规则见[十三关说明](CAMPAIGN_JOURNEY_V2.md)。

Unity Author/配置校验通过；完整EditMode909/909、相关D3D11 GPU PlayMode30/30通过。最终运行源码`f639b17d90734a27106f01a1b29997f711e5ea7f`，Windows x64 Development构建1068037147 bytes/0 errors；可见D3D11独立Player在1600×900、1280×720各6575/6575通过，均完整重放真实十三关。seed73191的164条合法运营、76部署/3技能与实际模型一致，八战共265.40模拟秒、终局32金/9级XP7，实际结算面板和两行通关统计已实看。`十三关行动试玩.cmd`与常用`Builds/Windows/YesterdayConvoy.exe`已更新，SOURCE.txt绑定该运行源码。

该策略允许绕行穿门，第6关0玩家伤害突破，不证明清场、所有随机局通关率或30–50分钟目标达成；第二机离线、真实OS鼠标与人类新手计时未执行。新分支`codex/thirteen-stage-campaign-v2`承接待审八图#107等既有提交，只推功能分支并请求人工合并。原56个本地文件保持；没有ZIP、Releases或自动合并。

## 2026-11-08：V2八张独立战场接入

已批准的八张V2地图保存为八个独立场景，合计1120格、20条固定路线；编辑模式可查看、选择和保存，进入Play不重建地形。怪物选择新增八图入口，封面为实际场景缩略图，构建清单共24个场景。各图独立守军、正常Campaign角色面板、8级自由整备、50DP与6防御；不覆盖原十三关或树海。第4图单向地道1.5模拟秒，第5图三处错峰热泵；第2图按人类最新决定只接坑洞地形，不新增推击/坑杀能力。操作、配置与来源见[八图说明](APPROVED_MAPS_V2.md)。

完整EditMode853/853通过；相关GPU PlayMode旧24项、新图4项通过，保留普通游玩的感染形态提示。最终运行源码`6ee1495bd34bc23ce5b9df8d651f713e92cfbaba`，Windows x64 Development构建1067436139 bytes/0 errors；可见独立Player1600×900、1280×720各289/289，普通选图启动5/5、直达图4启动6/6，均退出0。图4实际41.10秒自然胜利/8次地道通行，图5观察到预警/喷发和热泵扣血，其余只做短观察，不宣称全构筑通关。`八图战场试玩.cmd`打开真实八卡选择页，常用EXE已更新，SOURCE.txt绑定运行源码。首轮浮点断言、感染模态、Hidden黑帧及窗口采集限制如实见QA。未执行第二机、OS鼠标操作与全部构筑平衡。

本轮分支codex/eight-authored-maps-v2由实时main7862d09建立，再快进承接日常工程已提交的a59d673及其待审功能；PR需明确该依赖，不自动合并。原52份VFX meta、.vscode与PackageManagerSettings共56份文件按人类确认原地保留，不暂存、不提交。

## 2026-11-08：全数值v2写入核心文档，运行未接入

人类确认将完整重设计写入核心文档。GDD已确立[v2数值总则](balance/v2/README.md)及字段归属，仓库内保存43怪物/138份逐星面板、22守军/66份阶段面板、九羁绊29档、巨像I–V、十三关守军与经济，并附四份JSON、数学模型及此前测算结果。后续按此版实施/试玩；旧日期条目和proposals保留历史归属，当前运行值与实现状态仍以代码、资产和下列原提交证据为准。

本轮仅改文档及非运行的数值附件，未改Assets、场景、Prefab、运行代码、Packages或ProjectSettings；未启动Unity，EditMode/PlayMode/Windows构建与v2实机试玩均未运行。文档采纳不代表9013有效总伤/120.17有效DPS已在游戏验收；银狼后续制作与数值接入暂缓、正式转职获取未定等边界保留。具体文档/快照检查见QA本轮条目。

## 2026-11-08：独立游击伤害与六星守军反馈修复

游击队追击现在独立排行一行，角色/共享行扣除其中追击，合计不重复，原贡献者账本保留。Mon3tr满技力后在转位点范围内有合法目标才发动，技能态正常索敌主动攻击，原范围/倍率/链疗/三目标真伤/返回保持。斩业星熊我执阶段显示红色负生命条，零负债保留红框；正常血条、SP和债务机制不改。具体规则同步GDD与第五批说明。

运行源码`be0e28134bf37659fc5334e9057f31d66e016860`，完整EditMode825/825，相关GPU PlayMode分组45+2+1共48项通过，独立排行/树海和样板红条实图已查看。Windows x64构建1063735632字节/0 errors，最终两尺寸独立Player各75/75、退出0；255秒超时及固定策略193.4秒自然通关，伤害7302.6001与本次真实模型一致。另最终EXE的D23技能Player11标志全True、退出0，实际转位/真伤画面已实看。1973文件逐文件SHA256同步常用Builds/Windows，SOURCE.txt绑定源码，原“黑流树海波次试玩.cmd”可直接启动。源代码推送原PR #106，无自动合并/ZIP/Releases；原56份本地文件保持。第二机、完整PlayMode、实际OS鼠标和全部构筑长局平衡未测，夹具边界与首轮修正见QA。


## 2026-11-08：路线与排行试玩反馈修复

白线改为实际移动路线的根画布投影，沿折线流动并显示方向，暂停冻结；排行增加总追击和各参与角色追击子项，沿原实际扣血出口归属，不重复加总。地图相机给排行预留右侧空间并包含树海地块边角/守军头脚，模态面板打开时隐藏排行。死亡、撤离或未登场守军不能点击查看，已开的死亡详情立即关闭；负血债务存活和转位守军保持可查看。

最终运行源码`871826f161a28e2eec0293123432b116ab229f0e`，完整EditMode809/809、相关D3D11 PlayMode44/44；Windows x64构建1063731140字节/0 errors，最终1600×900与1280×720可见独立Player各73/73、退出0。真实255秒超时与193.4秒自然通关均复现，未改出兵/守军数值；三波路线、排行避让和正值追击UI已实看。首轮重开截图抢到加载页，修正专项等待后重建并重跑，细节见QA。1973文件逐文件SHA256同步常用Builds/Windows，SOURCE.txt绑定源码，“黑流树海波次试玩.cmd”直达。原56份本地文件保持、未纳入提交；PR #106更新，不自动合并。实际OS鼠标、第二机、完整PlayMode及全部构筑长局平衡未测。


## 2026-11-08：波次机制与黑流树海试玩

已接入可选波次计划与可编辑资产，树海R1/R2/R3各45秒、16/16/18独立DP，随后120秒最终推进，255秒截止；跨波保留双方、次数/CD/SP/羁绊/伤害排行。新CD6/10/16/24/45及四角色例外，仅波次关启用；点击卡松开一次出兵，巨像同门禁，暂停可部署，流动白线和完整波计划已接入。树海沿用九守军/普通八人编队和保存地形，旧关卡保留拖放。

当前分支codex/wave-blackforest，从实时main7862d09建立，承接待审树海#103与伤害排行#104，集成026d255。冲突兼容保留结算几何/树海返回按钮与历史记录；原56份本地文件保留、不混入提交。完整EditMode787/787、首批相关D3D11 PlayMode32/32、树海布局/承契复验11/11、泥岩6/6均通过。三个简单固定策略自然失败；另36组同编队/预算策略产生18组自然胜例，不将固定策略比例当作玩家胜率。

最终运行源码`2bbe5ed741c8e1ce1b7ac4f6cfd65dc796892060`，真实Windows x64 Development构建1063718964字节、0 errors；1600×900与1280×720可见独立Player各63/63、退出0，实际复现255秒超时及默认普通编队193.4秒自然通关（伤害7255.0898、16次部署/6次穿门），与模型时间/伤害一致。已实看整备两行计划、暂停/换波白线、推进禁出兵、排行和胜利结算，修复了承契徽章遮挡及巨像卡交叠。完整1973构建文件已逐文件SHA256同步常用Builds/Windows；SOURCE.txt绑定运行源码，“黑流树海波次试玩.cmd”直达。普通窗口已启动；检测到用户输入后停止OS接管，不冒称鼠标复验成功。第二机、全部构筑/人类操作及最终长局平衡未测；无自动合并、ZIP或Releases。

## 2026-11-08：树海普通预置、放大地图与移除门旁白字

按试玩反馈及后续明确修订，九守军保持V2数值，仅把开局换为M07/M08/M15二星、M16/M10/M05/M04/M38一星；1–3费、无三星/五费，原五雪怪/8名整合成员的强预置移除。当前为四档整合、二档游击/感染，八人首轮25DP，初始8级/50DP/6防御与自由整备保持。仅树海相机扩大到HUD和部署栏间的安全区域，纳入半格地砖边缘，红门白字删除但拖门完整路线箭头保留。

真实ManualBattle工具12组对照复现旧预置93.9秒胜利；普通前三名同路分别测三门，300秒都无穿门；八人各一次剩4防御/25DP；等守军清空再合法补兵可在248.95秒通关，提前耗预算策略126秒失败。是固定策略证据，不是人口胜率。正常预置无手动技能，自动能力保持，不为验收伪造施放。

运行源码`a7d001e`（主要修改1a30778，加测试启动后台准备修正）。完整EditMode755/755、相关D3D11 PlayMode12/12通过，Windows x64构建1063647451 bytes/0 errors；1600×900、1280×720可见独立Player各49/49、退出0，实际普通首轮300秒剩4防御/25DP与模型一致，已实看放大后的地形、门白字消失、三门暂停部署和正常交战。完整1972文件已同步常用Builds/Windows并逐文件SHA256一致，原“树海六星试玩.cmd”继续可用，SOURCE.txt记录本次源码。

本轮未修改守军资产、场景、Prefab、Packages/ProjectSettings或新美术；原52份VFX meta逐文件保持、两个本地项不提交。沿原功能分支与PR #103更新，不合并main、不制作ZIP/Releases。其他构筑/人类实际策略、第二机和长局最终平衡待试玩。

## 2026-11-08：树海九守军、六名六星独立试玩

人类确认项目外V2并要求接入试玩，保存配置现含米格鲁、史都华德、Mon3tr、塞雷娅、望、玛恩纳、新约能天使、斩业星熊、安赛尔。原树海场景/238地块/三红两蓝/固定路线和原素材保持。菜单改“树海交错回廊 · 六星防线”，参数`-blackForest`；8级预置后期编队、自由整备无限金币但真实库存，正常Campaign面板/羁绊、50DP/6共享防御，不套专项倍率。重开/返回整备重新深复制九守军，不启用旧地图源石/传送；Mon3tr转位H09，海嗣适配半格地心，旧图默认整数中心保持。

运行源码`f9449c2`。完整EditMode755/755、相关可见D3D11 PlayMode15/15通过；Windows x64构建1063644138字节、0错误。1600×900与1280×720可见独立Player各47/47、退出0；实际三门指针拖放、暂停扣费/CD冻结、伤害/治疗/技能、库存、重开与保存地图保持均通过，代表画面已实看。默认八人一次部署、自动合法技能的诊断策略自然Won93.9模拟秒，剩余9DP、4次穿门、6次守军技能/3次玩家技能/55次治疗，不注入伤害或强制判胜，也不据此声称其他构筑/自然十三关最终平衡。完整构建同步`Builds/Windows`，`树海六星试玩.cmd`直达；SOURCE.txt记录运行源码。细节和首次编译修正见QA。

同一工程从实时main7862d09建立`codex/blackforest-six-star`并快进承接待审PR #102首轮平衡43a72a1，未直接合并main。52份既存VFX meta SHA256保持，两个本地未跟踪项保留；仅提交本任务脚本/配置/测试/文档/启动脚本，无场景、Prefab、Packages、ProjectSettings或新美术修改，无ZIP/Releases。第二机、全阵容胜率及自然运营仍未验证。

## 2026-11-08：首轮总星级与角色/后期普通关平衡接入

已按人类确认方案实现：整合援军乘√(S/K)、雪怪碎冰/天气乘(S/K)^0.4、深池燎烧/引爆乘(S/K)^(1/3)，S为对应羁绊全部出战成员总星，K为固定档位门槛；支援、备战和重复部署不计，开战锁定。详情显示实际总星/倍率，雪怪与深池说明可滚动。士兵生命205、弩手攻击27、一费四星攻击倍率3.0；战役塔露拉手动火雨80/140/240每波，旧单怪与自动雨保持。第7/8/11关在原第二守军位置增加克洛丝基础普攻样板，保留原近战、原地图和路线。免费游击/泥岩转职仅测试开放；正式徽章来源尚未设计接入。银狼、游击高档和其他未列参数保留。

完整EditMode749/749、相关D3D11 PlayMode30/30通过。首轮Edit746/749的三项失败来自新测试按同卡ID取到技能60的守军塔露拉副本，已固定主场景引用的TalulahTrial→TalulahFireRain48，并保留源资产不变检查，未修改生产规则消除失败。Play首轮batch28/30：一个旧用例仍要求正式免费转职，已按新边界更新；另一个GPU表现用例使用WaitForEndOfFrame不支持batch，改用非batch原用例完整重跑30/30。运行源码685cd45，Windows x64构建1063614574字节、0错误；工程外TEMP启动可见D3D11 Player，1600×900与1280×720各50/50、退出0，已实看代表总星详情及7/8/11关对射画面。完整1972文件同步常用Builds/Windows，运行DLL与SOURCE.txt绑定该源码。首次隐藏窗口虽逻辑通过但截图全黑，未计可见画面验收；改用上述可见窗口完成。仍未验证自然十三关、徽章获取经济或最终长局平衡。现有52份VFX meta及本地文件保留，未修改场景/Prefab/Packages/ProjectSettings。

## 2026-11-07：数值审查边界确认，运行调整待批准

GDD已记录：正式转职依赖较难获得的徽章，免费指定仅为测试便利；游击8/9档按此获取成本保留；银狼后续制作及数值调整暂缓，已接入内容保留。整合援军、雪怪碎冰/天气与深池燎烧/引爆确认改读对应羁绊全体编队成员总星级，换算公式与其余调参方案先报告、待人类确认后实施。徽章获取经济尚未定案，现有运行入口与正式设计的差异待后续核查。

本轮仅更新设计/状态文档并进行方案数学核验，未修改运行代码、角色/场景配置或本地Player；未运行Unity、EditMode、PlayMode或Windows构建。旧平均星级公式及此前数值仍是当前运行事实，下文历史验证不代表本轮候选方案已通过。
## 2026-11-08：右侧伤害排行

右侧重复招募列表已改为本场伤害排行：沿用既有卡面，显示总伤害、名次、角色、伤害条与占比，同名实体合并、实际扣血降序、五行滚动，商店收起后仍显示。普攻、技能、持续伤害、死亡爆炸与支援来源记账；未知单卡来源单列“羁绊 / 场地”。暂停冻结，已退场来源保留，新场/重开清空。顶部五格继续购买；排行不购买、不部署、不接受出售，守军详情/手动技能与结算收入均避让。

`ManualBattle`在实际扣血时记账，排行面板只读取统计，不重新结算伤害。Unity 6000.6.5f1完整EditMode **732/732**、相关D3D11 PlayMode **20/20**；包含12个新增结算用例与真实场景的暂停/重开、购买/出售热区及面板避让回归。最终运行源码`8cc7bab`真实Windows构建1063604449字节、0错误；1280×720与1600×900可见D3D11独立Player各 **19/19**，自然胜利/总伤害22800；已实看五行/尾部滚动/交战/暂停画面，另在普通窗口以OS鼠标验证滚轮与滚动条拖动。完整1974文件同步常用`Builds/Windows/YesterdayConvoy.exe`，SOURCE.txt记录源码，运行DLL一致。分支`codex/damage-ranking`基于实时main `7862d09`；原52份VFX meta修改与两个本地未跟踪项保留，不混入提交。无场景/Prefab/配置资产/包/工程设置/新美术修改，不自动合并main、ZIP或Releases；全量PlayMode、第二机和长局未测，详见QA。

## 2026-11-07：分费用牌库、低费四星与自由席位

已按人类要求接入每种1/2/3/4/5费30/25/18/10/9张；仅1费可四星（27张，售价暂26金币），出售返库、委托、预览和连锁合成守恒。四星HP/攻击/能力4.25/2.8/3.8倍是一版正常递进的试验参数，非最终长局平衡。两排卡实例自由拖放、同排/跨排交换、空位保留、同名只出战一张；开战稳定收拢出战空位，备战不重排。实际战斗与羁绊读取所选实例；合成优先保留出战主卡，卖出不拉回备战同名。旧两关/独立商店保留一星原参数并接共享升星曲线；战役/专项沿当前基表。

`ShopTrialModel`持有库存与交易，`ShopSeatLayout`持有实例席位，控制器统一指针事务并生成出战快照。圣经0.1已追加复杂问题优先查skill并报告人类；本轮使用game-balance-analysis完成一次性数学核验，脚本已清理。完整EditMode720/720；相关D3D11 PlayMode34个不同用例分批均通过（最终席位类3/3），运行源码fc5564d，Windows x64构建1063588065字节、0错误；1280×720和1600×900可见独立Player各16/16，已实看四星/自由空位/跨排交换与收拢部署栏。完整1972文件同步常用`Builds/Windows/YesterdayConvoy.exe`，SOURCE.txt记录源码；详见QA。52份既存自动WebGL VFX meta及4份本地文件原样保留，不混入任务提交；无场景/Prefab/包/设置/新美术变更，无自动合并main或ZIP/Releases。

## 2026-11-07：整合运动跨编制集结

按人类确认接入2/4/6/8：六档至少两编制、八档至少三编制；正常整合卡部署集结，单场最多1/2/4/6援军。四档战前选兵种，六/八档一近一远；生命/攻击按整合均星成长，八档首次有效交战获20%生命盾5模拟秒。复用支援边界、模型及盾条；设施不抢先触发，真伤适配仅限精锐援军盾。侧栏人数/编制、四编制详情、本轮头像/轮数及抵达提示已接；八档复用青绿棱彩，动作区滚动避免多羁绊遮挡卡牌。保存的ReunionTrial配置扩为八人四编制；无场景地形/Prefab/包/工程设置及新美术修改。

完整EditMode682/682、相关D3D11 PlayMode27/27通过，含新增9个集结/星级、12个盾和3个真实场景用例。首轮两份新增测试meta GUID长度有误、被Unity忽略，未把673项首轮称完整覆盖；修正后确认新增用例参与。运行源码139d42a，Windows构建1063565329 bytes、0错误；1600×900与1280×720可见D3D11独立Player各74/74、正常退出，实看棱彩/四编制/集结和盾画面。普通1280×720窗口另外实际OS点击详情并滚动至全文、开始战斗、拖M07后暂停，再拖M08/M09，DP100→98→96→94、集结1→2→清零及援军1/3轮均实际可见，窗口留供试玩。

完整1972个构建文件同步常用Builds/Windows，SOURCE.txt及运行DLL一致；新增“整合运动试玩.cmd”直达保存专项，不自动验收/退出。原56份既存文件逐文件SHA256保持，不提交52份VFX meta或两个本地项；本轮独立codex/reunion-coalition继承待审#94/#98，无main自动合并、ZIP或Releases。未跑完整PlayMode、第二机、所有分辨率和十三关自然成型/长局平衡。规则见[跨编制方案](proposals/REUNION-COALITION-v1.md)，真实证据见QA。

## 2026-11-07：承契改为部署永久生效与萨卡兹徽章拖动

按最新修订取消所有承契主动按钮、CD、限时结束与九档周期补盾。五档数值保持：正常部署立即获得永久攻击强化与一次入场护盾；护盾消耗后不补发，原实体复起不重发。承契者限定当前编队萨卡兹，左上萨卡兹/羁绊区旁新增使用原图标的可拖徽章，拖到编队卡指定，外族精确提示“无法使羁绊外的角色成为承契者”；原选择、库存/金币保留，开战锁定。源徽章已移至顶部空白HUD，避开商店价格，编队/场上均标记承契者。

完整EditMode658/658；相关GPU共15个不同用例全部获得通过（首轮14/15，旧测试补商店转场等待后相关7/7），最终徽章布局交互另3/3。最终运行源码`3740a8d`，Windows构建1063532307 bytes、0错误；1600×900 D3D11可见独立Player64/64、退出0，真实两档伤害与九档受击后跨21秒不补盾通过。另在普通直达EXE中实际OS鼠标拖给M38成功，再拖给新招募M15显示准确外族错误并保留M38；已确认新布局价格无遮挡。窗口留供试玩。

完整1974文件同步常用`Builds/Windows`，SOURCE.txt记录对应源码，运行DLL一致；入口`Builds/Windows/萨卡兹试玩.cmd`。原52份VFX meta逐文件SHA256与开工一致，两个本地未跟踪项保留不提交；继续同功能分支/PR #98，不自动合并main、不发布ZIP/Releases。未跑全量PlayMode、第二机、全部分辨率或十三关自然成型/长局平衡。连接和真实证据见QA、[最新规则](proposals/SYNERGY-EXPANSION-v1.3.md)及[试玩手册](SYNERGY_PLAYTEST_GUIDE.md)。


## 2026-11-07：萨卡兹五档众魂之契

已按人类确认接入2/4/6/8/9档：全体萨卡兹常驻生命+10/20/30/40/60%，取消低血充能和逐实体选择；2—8档开战就绪、20模拟秒CD、不限次数，承契卡全部正常实体受益，六档半额分享、八档完整分享。九档承契者与全体萨卡兹永久攻击+150%，部署及每20秒自动补60%自身最大生命盾。独立紫色盾条、冷却/剩余时间、8/9棱彩及五档真实库存测试预置已接线，原场景初始6档。泥岩破/回法盾保留生命倍率，爱国者复起不空耗强化，支援体排除，暂停和重开同钟。

运行源码`bef9d82`；完整EditMode654/654、补充萨卡兹/徽记回归41/41（含新增原生无敌真伤不耗盾），相关D3D11 PlayMode13/13。最终1600×900可见独立Player70/70、退出0，真实二档/九档攻击129.6/240、扣血125.6/236，九档1792生命/1075.2盾并自然受击后20秒补盾；这是既有专项倍率，未当作正式平衡。已查看详情、五档HUD和补盾截图。首轮验收伙伴M38枷锁遮住受击，69/70；只换验收伙伴M26后通过，未改战斗规则消除失败。

Windows构建1063527732 bytes、0错误，完整1974文件同步到`Builds/Windows`，运行DLL SHA256相同，SOURCE.txt记录对应源码。运行`Builds/Windows/萨卡兹试玩.cmd`直达专项，构筑面板可试五档；正常入口不自动退出。未运行全量PlayMode、第二机、全部分辨率或13关自然成型/长局平衡。原52项VFX meta逐文件SHA256保持不变，两个本地未跟踪项保留不提交。规则与操作见[众魂之契](proposals/SYNERGY-EXPANSION-v1.3.md)、[试玩手册](SYNERGY_PLAYTEST_GUIDE.md)及QA。


## 2026-11-07：泥岩六人档位改为彩色

按人类纠正，将泥岩小队6档从旧的“5档及以上金色”映射改为现有青绿虹彩底牌；5档金、4档银、2档铜保持。侧栏、兼容图标与达档演出共用同一映射，人数、转职、培养和战斗效果不变。更新显示说明及既有测试中的真实5+1转职、六→五→六切换断言；未改场景、Prefab或素材。

相关EditMode19/19、D3D11 PlayMode4/4通过。运行源码7c7ad44，本机Windows x64构建1063504436字节、0错误；常用`Builds/Windows/YesterdayConvoy.exe`已同步。1280×720可见独立Player泥岩专项20/20、正常退出，已实看五人金色与六人彩色截图。隐藏窗口首试黑图且经验动画中间帧检查失败，不计为画面证据；完整记录见QA。保留原52份VFX meta及两个本地项，不混入提交；沿现有集成分支/PR #94更新，未自动合并main。未重跑全量测试、第二机或自然长局平衡。

## 2026-11-07：PR 冲突与本地完整整合

已核实并关闭 13 个早已由 #80/#89/#96 完整进入 main 的重复 PR，保留原分支。以最新 main f6d52bd 整合海嗣 #94（含泥岩 #90、牧群 #91、银狼 #93）及树海地图 #92，保留深池命中燎烧/尾伤、游击自动五斩、最新徽记与反馈；原 PR 提交历史均保留，统一由 #94 待人工审查。未远端合并 main；本地 main 仅快进到最新 GitHub main，当前同一工程在 codex/pr-conflict-integration。

完整 EditMode 619/619；选取的 32 个不同 D3D11 PlayMode 用例均获得通过（首轮31/32、单项复验1/1、游击与泥岩最终整组11/11，非单次32/32）。运行源码 6b02a5900cbcea0045628c306b626ef69b4098b1，Windows x64 构建1063504437字节、0错误。工程外工作目录的1280×720可见独立Player：树海7项全True、海嗣15/15、深池17/17，各正常退出；实际画面已检查。海嗣自然Won、16格/4次神经爆发，地面真实GPU开关差9018像素；深池单种两目标引爆真实360伤害。常用 Builds/Windows/YesterdayConvoy.exe 已同步本次完整构建，SOURCE.txt记录运行源码。具体失败与限制见QA。

原52处自动WebGL导入meta及.vscode/PackageManagerSettings.asset共56文件逐字节保持，不混入提交。没有项目副本、stash、强推、ZIP或Releases。未运行全量PlayMode、第二机、全部分辨率或自然长局平衡；首轮组合测试的游击失败未确定稳定复现原因，后续单项和整类均通过，不宣称已经定位修复其根因。

## 2026-11-07：深池命中燎烧与单火种引爆

已按本轮确认接入2/4深池命中即燎烧（15/25法伤每秒、4秒、同名取高刷新），普通击杀/燎烧击杀有限传火，首击秒杀也留种；四档耗1种引爆180法伤、本场2次，自动绕过无活目标的旧种。原生灼燃/减抗与逐火芦苇条件保持，现有状态/伤害反馈及详情同步，耗尽判负会先结算剩余燎烧。完整EditMode555/555、相关GPU12个不同用例通过；正式原属性一星方阵+逐火对1200血18甲硬目标36.9→26秒，四成员密集六目标30.75→20.6秒。运行源码c4d489d，Windows构建0错误、1280×720 D3D11 Player17/17，已实看燎烧/引爆/原喷火画面。常用Builds/Windows同步完整1938文件，可运行`Builds/Windows/深池试玩.cmd`直接进入专项；未做十三关随机平衡、全量PlayMode、第二机。完整数据和限制见QA、[深池规则](proposals/SYNERGY-EXPANSION-v1.3.md)。

## 2026-11-07：档位变化立即重排，已出现同档不补播

修复演出进行中变档仍排在旧尾之后的问题。任一真实档位变化立即取消旧演出、旧提示音与旧间隔，按最新档位和成员重排；高视觉档优先，同档按内置顺序。人类明确“出现过就算已播”：同档已经开始即不补播，即使尚未结束；Age0仍被菜单/模态/入场挡住的不算已播，尚未开始的条保留。4泥岩演出中加入第五位会立即改播5泥岩，未播4萨卡兹随后播放，已出现的4萨卡兹跳过。萨卡兹人数4→5仍是4档，不因人数变化重复。真实退档/归零后重新达档仍可重播；确认的V4绘制与音源不改。

完整EditMode527/527、相关D3D11 PlayMode26/26通过；运行源码064fb9e4c6daa2e77b2a1c19d0172e86a206d46b，Windows x64构建1050818044字节、0错误。1280×720独立Player中断专项15/15、两次真实OS点击及九张完整OnGUI截图通过，已实看金5替换与银4保留/跳过，正常退出。常用Builds/Windows/YesterdayConvoy.exe已同步完整构建及SOURCE.txt；1937文件无缺失/长度差，运行DLL和关键资源哈希一致。原52处VFX meta及两个本地项保持、不提交；无场景/Prefab/包/设置或美术资源修改。本轮未重跑旧54项Player全流程、1920尺寸、第二机或自然长局；前次V4双尺寸记录按其版本保留。详见[表现与连接](art/SYNERGY-ACTIVATION.md)及QA。沿原功能分支/PR #96交付，不自动合并main，不创建ZIP/Releases。下文为此前版本记录。

## 2026-11-07：V4旋转亮框与高档优先队列

已按人类确认的V4接入：相关编队卡整圈短亮，菱形外框旋入、轻回摆后落定，内部白徽保持正向。多羁绊同触发时按青绿最高阶→金→银→铜排序，同档按系统内置九条顺序；不按原始人数门槛二次排序。每条1.78秒、条间0.27秒净空，每条原版提示音一次，共有角色在下一条重新亮起。新增有效反馈排队追加，失效档位/离队成员及时剪除；菜单、模态、购买到位等待和切战清理保持。已播放的条不会被随后购买同类副本的光流再次隐藏或冻结。连接与确认稿边界见[表现说明](art/SYNERGY-ACTIVATION.md)。

完整EditMode522/522、最终相关D3D11 PlayMode25/25通过，含6项反馈交互与19项界面/感染/商店回归；运行源码b05643edbeebf880162ec7fd12b06072184cb2b5，Windows x64构建1050808480字节、0错误。1280×720与1920×1080可见独立Player各54/54、各7次真实OS点击，均正常退出；已实看旋入早/中/回摆/落定、金档六卡与铜档两卡及净空。常用入口Builds/Windows/YesterdayConvoy.exe已同步全部1937个构建文件，源码标记及运行DLL/关键资源哈希一致。原52处VFX meta字节及两个本地项保持、不提交；未改场景/Prefab/包/设置。未做第二机、自然长局或专项帧时/主观听感验收；IMGUI柔光为确认稿Canvas模糊的近似。源码沿原功能分支与PR #96交付，不自动合并main，不创建ZIP/Releases。下文为此前版本记录。

## 2026-11-07：羁绊达档动效与货币战争原版提示音

已按人类确认的项目外V2接入：整备真实编队向上跨档时，相关卡顶出现玻璃菱形白徽并在约1.8秒内缩淡，新入队卡额外短亮框；同批多羁绊横排、声音一次，同档刷新不重复，降档后重达可再播。复用已确认铜银金与青绿最高阶，不改玩法数值。原版金档羁绊UI提示音1.4905秒、48kHz双声道随源码接入，适配所有达档批次，不声称复制原作每档独立声音；原媒体链及名称推断边界见[来源记录](art/source-records/synergy-activation-original-audio.json)。购买反馈等待原入场到位，感染/构筑模态与整备菜单暂缓或冻结，静音沿用原设置，切战/新挑战/离开清理。连接与看稿边界见[表现说明](art/SYNERGY-ACTIVATION.md)。

完整EditMode518/518、相关D3D11 PlayMode新增5/5及原场景回归19/19通过；最终运行源码ad0ebc6，Windows x64构建1050790156字节、0错误。1280×720与1920×1080可见独立Player各24/24，每轮完成5次真实OS点击，覆盖编队升降重达、原音一次、菜单采样冻结、感染模态关闭后显示和切战清理。六相关卡卡顶实测差异像素720p为187–259、1080p为442–564，无关海嗣均0；两轮正常退出，已实看完整OnGUI峰值和感染画面。已将验证产物同步到通常入口Builds/Windows/YesterdayConvoy.exe，SOURCE.txt记录ad0ebc6；专项构建保留在Windows-SynergyActivation。原52处VFX meta字节及两个本地项保持、不提交；未改场景/Prefab/包/设置。未跑全量PlayMode、第二机或自然长局，主观听感留待用户试听。未创建ZIP/Releases、未合并main。下文为此前记录。

## 2026-11-07：最高阶青绿虹彩与五费粉色预留

人类确认校色V2后，将游击8/9档最高阶底牌改为青绿上部、冰蓝过渡、淡紫下沿及冷白描边，保持原资源GUID与九枚白徽；兼容绘制色阶同步。原粉色PNG/SVG逐字节保留为Resources外的五费专属预留资产，使用独立GUID、未绑定现有羁绊；本轮没有新增五费专属玩法。相关EditMode5/5与D3D11 PlayMode3/3通过；运行源码7cdb33d本机Windows构建1050474618字节、0错误，入口Builds/Windows/YesterdayConvoy.exe。1920×1080与1280×720可见Player各51/51，均实看配色/白徽/人数与完整档位、完成真实点击/滚动并正常退出；新增真实底牌上部青绿色差校验通过，详见QA。未重跑全量测试、第二机或自然长局。下文为此前版本记录，详见[显示与预留说明](art/SYNERGY-BADGES.md)。原52处VFX meta及两个本地项继续保留、不提交。

## 2026-11-07：确认稿菱形金属羁绊侧栏

已按人类确认的侧栏原稿V1接入：金属菱形底牌、白色V3徽记、右下黑色实际人数圆点，右侧完整门槛与当前档高亮。五种灰/铜/银/金/镀彩底牌与圆点使用原稿确定性导出资源，九枚徽记及GUID不变；整合/泥岩/深池继续使用已确认图像。整备九行、战斗四行滚动，构筑与原快捷操作保持可达；感染形态和雪怪动态信息保留。显示连接与来源见[图标说明](art/SYNERGY-BADGES.md)。

Unity6000.6.5f1完整EditMode513/513、最终相关D3D11 PlayMode16/16通过，覆盖新底牌加载/透明上传、人数与档位分离、九条布局及动态副行、滚动后的命中坐标和原交互回归。运行源码1f4967b本机Windows构建1050473302字节、0错误，入口Builds/Windows/YesterdayConvoy.exe，SOURCE.txt记录提交。最终1920×1080与1280×720可见Player各48/48，均完成真实详情开关、滚动到底、末行详情及返回整备；实际彩底各有5种色相族且白徽可见，已检查感染/雪怪副行和九条布局实图，进程正常退出。实机发现的感染副行换行裁切已修复；开发验收回执并发读取增加短暂IO占用重试。原52处VFX meta及两个本地项保留、不提交；未改场景/Prefab/包/设置，未测全量Play、第二机或自然长局。下文为此前版本记录。

## 2026-11-07：九羁绊图标与档位阶色接入

已接入人类确认的V3九枚图标，整合运动、泥岩小队、深池与确认文件一致；其余六枚使用重绘稿。左侧在原有行中显示灰色未激活、铜/银/金和游击8/9档镀彩徽记与色条。显示映射独立于实际羁绊人数/效果；感染主副形态、寒意/天气反馈、滚动、详情输入阻断保留。素材与来源随源码，细节见[图标说明](art/SYNERGY-BADGES.md)。

Unity6000.6.5f1完整EditMode512/512、相关D3D11 PlayMode15/15通过；覆盖九资源GPU透明轮廓、真实编队/转职阶色和详情阻断，以及既有商店、感染、雪怪回归。运行源码689a30e本机Windows构建1048888761字节、0错误，入口Builds/Windows/YesterdayConvoy.exe，SOURCE.txt记录对应提交。可见1920×1080与1280×720独立Player各29/29通过，四次真实鼠标点击打开/关闭详情；实际镀彩图标均采到6种色相族，已查看截图，两轮正常退出。夹具为真实场景中的合法库存/转职准备，不是自然长局通关。分支从实时main b1d55e7建立并快进保留已推送五斩e096351，原52处VFX meta及两个本地项保留、不提交。未测全量Play、第二机和自然长局平衡。

## 2026-11-07：游击满点自动五斩已可试玩

已按确认V2实现满点自动整令、五段真实群攻（15/15/15/15/40）、末击前蓄力与战场震屏，整令UI改为自动状态，六档手动半令保留。演出共3.55秒，独立时钟/逐刀实际Hits，原作头像及出手声保持，纯合成FX另轨接入。完整Edit508/508、相关D3D11 Play38/38、可见独立Player49/49通过；运行源码221c515，Windows构建1046503985字节、0错误，入口Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe。已查看实际五段/蓄力/震屏画面，4守军各21×4+56实际掉血，1×/2×等时等伤，正常退出。基线为实时main b1d55e7；原52处meta字节不变、两个本地项不提交。未测全量Play/第二机/自然长局平衡，详见[表现与绑定](art/GUERRILLA-ORDER-CUT-IN.md)和QA。

## 2026-11-07：海嗣溟痕蔓延已可试玩

海嗣已取消跨关XP与主副适应，改为每场真实接敌落种、原作溟痕四邻扩散和原生神经输出强化。2/4档采用6/4秒、8/16格、神经×1.5/2，地面固定3神经/秒；无普通海嗣存活时休眠，暂停冻结、高台排除、重开清空。左侧提供覆盖查看和扩散/预留根提示，头顶显示真实神经积累/爆发与受益状态。圣经已新增全羁绊可感知交互与表现要求。

完整EditMode最终562/562通过；相关GPU Play共29个不同用例均获通过，末轮溟痕3/3定向复验通过，保留此前UI绑定/清理和边界过弱的失败记录。正式属性1–3星、第6/10/13关共36组战斗预算已执行；不是商店成型率或完整挑战验收。8张原作纹理及Shader/代码/meta随源码交付，原客户端完整粒子/Shader没有宣称复刻。见[规则与数值](proposals/MARINE-TIDE-v1.5.md)、[美术](art/MARINE-TIDE.md)与QA。运行源码8322d2a的Windows构建成功、0错误；1600×900 D3D11独立Player14项全True，自然获胜、16格覆盖与4次神经爆发，已真实鼠标点击范围查看并核对实际画面。入口Builds/Windows/海嗣溟痕.cmd；未做第二机、全分辨率和完整挑战自然运营平衡。

## 2026-11-07：银狼 LV.999 已可试玩

从怪物选择页点「进入银狼测试」，或运行 Builds/Windows/银狼LV999.cmd。常态双向步行与上勾拳、手动墨镜变身及三次独立盲盒已接入；正式战役及羁绊验证卡池增加五费银狼至43种，准备阶段的管理员玩法不在本轮。运行源码 eadffc0，549项 EditMode、22项相关 PlayMode 通过，最终 D3D11 Player 19项通过、取得双向动作和三种命中的实际相机画面。见[角色与资源说明](art/SILVER-WOLF-LV999.md)及QA。

## 2026-11-07：牧群冰蓝灵体与倒下起身

已按人类确认的V1接入统一冰蓝半透明、细青轮廓、脚边散雾和渐淡阴影，保留不同原单位造型。原实体倒下0.7模拟秒后隐藏，灵体原位用0.55秒重组起身；其间通过原复起门禁冻结移动/交战/受击，暂停同钟，有效10/12秒从起身结束后开始。复用原死亡前段逆放，不宣称新增原作复活骨骼动画；到期不复亮、不再转化，重开清理。

完整EditMode544/544、相关D3D11 PlayMode25/25通过，另对新增到期不复亮/阴影归零回归复验3/3。最终运行源码c550c75的Windows构建0错误，可见1600×900 D3D11 Player17项全True并正常结束；已看真实倒下/起身/冰蓝身体画面，另导出91张30fps实际模拟帧作约3秒无声动作预览。入口Builds/Windows/YesterdayConvoy.exe，测试选择→九羁绊专项→牧群。初期仅验收驱动初始化/可选导帧入口问题已修正，记录保留于QA。未做完整PlayMode、第二机或所有怪物逐一人工动作验收。详见QA与[表现说明](art/HERD-SPIRIT.md)。本轮无场景、Prefab、Packages或ProjectSettings修改，原52项VFX meta及两个本地未跟踪项原样保留。

## 2026-11-07：泥岩经验培养与连续试玩

已接入0/6/16/30/48经验升级，人数与总星级控制上限和每场自动经验，移除培养投金币与接敌任务。新增免费一名额泥岩转职，IV保留原强度，V为7500血/2000攻；专项连续培养、真实库存补卡、I-V明示预置及经验增长/升级/封顶反馈已接线。原52项VFX meta与两个未跟踪项沿用此前确认保留，不暂存提交。

完整EditMode538/538、28个不同相关GPU PlayMode用例均获通过；其中实际OnGUI像素用例采用非batch渲染1/1，保留首轮运行器限制记录。aabb23b独立1920×1080 Player20项全True、真实退出0，通过真实招募/合成/7胜从0养到48并实际部署V；已真实点击培养与免费转职，查看经验插值/升级/封顶/自然V结算。随后仅补普通直达入口，c2e568e最终Windows构建1045846309字节、0错误；1600×900普通入口实际进入0XP专项并点击左侧打开培养页，窗口留供试玩。运行Builds/Windows/泥岩培养.cmd；正常玩法不会自动退出。未做正式13关自然成型率、长局平衡、第二机或全分辨率，详见QA。


## 2026-11-07：树海PR与最新素材目录兼容验证

已按用户指定SSH上传`codex/blackforest-crossing`并创建[PR #92](https://github.com/Peanora/YesterdayConvoy/pull/92)。吸收main `b1d55e7`资源分类与运行包生成改动；四份文档顶部冲突保留双方新增内容，未覆盖main的美术或运行机制。

合并后运行源码`83c7833`：全量EditMode510/510，地图/角色加载/菜单GPU PlayMode10/10，仓库7387跟踪文件检查通过。Windows构建0错误；可见1280×720 Direct3D11 Player三路实际部署、固定路线/目标、共享防御、暂停、原素材门/材质和重开全部True，退出0，已查看合并版实际截图。原本地启动入口保持。证据在artifacts/map-draft-20261106/native/merged-*；未自动合并PR或发布Releases，第二机和正式难度仍未验收。下方449项等为吸收新main前的历史结果。

## 2026-11-07 树海原素材正式接入本地试玩

用户确认原素材看稿并再次要求接入。BlackForestCrossing已替换为ro6_t-4/map_flowersea原网格与贴图；三红门/两蓝门改用原tile_start/tile_end网格、顶点色及透明/加色纹理，临时线框移除。238个编辑地块、路线配置和原玩法保持；编辑模式可查看、修改、保存，无运行时建图。原门的装饰粒子/动画及原场景光照后处理未复刻，兼容材质与来源见[地图说明](BLACK_FOREST_CROSSING.md)。

运行源码 `bcd3417`。全量EditMode449/449、地图GPU PlayMode1/1通过，仓库6655跟踪文件校验通过；本机Windows构建0错误。可见1280×720 Direct3D11 Player实际三路拖动部署、固定目标/完整走线、暂停、共享总防御、重开和原门/材质检查全部通过，退出0；已目视核对真实HUD/角色与五门截图。输出 `Builds/Windows/YesterdayConvoy.exe`，同目录“启动树海地图.cmd”可直接进入；正常怪物测试菜单也有入口。证据位于本机artifacts/map-draft-20261106/native。已通过用户指定SSH上传功能分支并创建PR #92；正在吸收main的资源分类整理并重新验证。未合并、发布或第二机验收。

## 2026-11-06 树海交错回廊独立地图

下述为首版程序素材地图的历史验证；用户已否定其外观，现被11月7日原素材版替换，不代表当前地图美术。

基于实时main `b3d947a` 同步后，在独立分支 `codex/blackforest-crossing` 接入用户确认的17×14布局、3红门/2蓝门与三类特殊地面。`Assets/Scenes/BlackForestCrossing.unity` 保存238个可编辑地块、平台、根系、叶片、门及持久网格/材质。菜单“树海交错回廊 · 地形试走”，或Windows参数 `-blackForest` 进入；当前无守军，不替换正式挑战地图。三路固定38/40/42格，交叉不换道，重复从同一蓝门突破仍扣共享总防御。黑流浸染、琥珀树脂、古根脉纹仅为材质，不附加伤害、减速或视线规则。

最终完整449/449 EditMode通过，现有ApprovedUiSceneTests 7/7与新地图GPU场景1/1通过；本机Windows构建0错误，优化后目录约1.36GB。运行源码`9f42275`的可见1280×720 D3D11 Player退出0，真实三红门拖动、完整路线/目标、暂停、共享防御与重开全部通过；已核对实际HUD与部署角色截图。早先隐藏窗口截图为空，不作为画面证据。试走入口与素材来源见[地图说明](BLACK_FOREST_CROSSING.md)，实际失败修正与限制见QA。未进行第二机、全新克隆、正式平衡或低配长时性能验收。当前仅本地提交，未推送/合并或发布ZIP。

## 2026-11-07：StreamingAssets源资源分类迁移

已将原StreamingAssets的1644个资源文件分类移动：PNG在Art的角色/特效/UI目录，117份JSON在Data/ArtCatalogs（103份运行manifest、14份来源/维护记录）。1527张PNG原始字节与1848个既有文件/目录GUID均保留；工程内StreamingAssets仅留说明。ArtSourcePaths统一编辑器/Player路径，PreparedArtTools保留原缓存键并按当前清单生成Player资源；安装器、预览器、塔露拉打包器及素材清单同步新路径。没有删除早期美术或修改玩法、场景、Prefab、Packages、ProjectSettings。

运行源码`b3b7e2b`：完整EditMode504/504、相关D3D11 PlayMode32/32通过；Windows x64构建成功、0错误，本地入口`Builds/Windows/YesterdayConvoy.exe`。独立Player实际上传1551个预处理纹理、验证103份清单及商店PNG，零PNG回退；1655个输出文件与预期/缓存逐文件比对无缺失、多余或字节差异。另有可见初雪8/8、塔露拉自然双倒下/手动火雨13/13通过，已查看截图。未运行全量PlayMode、第二机、全分辨率、长局平衡或人工完整通关；详细数据见QA。目录说明见[工程结构](PROJECT_STRUCTURE.md)及[角色加载](ART_LOADING.md)。

分支`codex/streaming-assets-layout`从实时main `b3d947a`建立并快进承接当前试玩`8ca1c11`（未合并PR #88）；人类确认后将原52项Mandragora/Mephisto .meta修改及两个未跟踪项原样保留、不提交。早期美术已在项目外整理12组/213资源预览，静态优先候选25项等待人类另行确认，本轮未删。以下均为此前历史记录。

## 2026-11-06：塔露拉追击头像读取修复

通用CardDefinition.Portrait补上已有OriginalTalulahArt来源，转职追击读取当前原作头像，避免回退到旧漫画卡面。未替换素材或改GUID；完整Edit501/501、相关D3D11 Play26/26、可见独立Player9/9通过，包含真实九人转职军令的实际Sprite与原作/旧图GPU对照。运行源码728c37d，本地Windows构建2449477554字节、0错误，入口Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe，已查看实际追击截图，正常退出。未测全量Play、第二机或媒体故障注入；下面为此前版本记录。

## 2026-11-06：游击8/9档、无整令次数上限与手动转职

人类认可8档开战2/耗3/180%、9档开战2/耗2/300%，并明确所有档整令上限取消。最多两种非原生持有角色可在构筑面板手动免费转职，入编计档、备战保留、战斗锁定，正常入口可达8/9。规则与界面已接线，转职角色复用原卡面填入两扩展槽，1×/2×恒速和全场真实命中继续沿用。完整Edit501/501、相关D3D11 Play48/48、实际点击独立Player32/32通过。运行源码7747438，本机Windows构建2449462995字节、0错误，入口Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe；实机9档已靠真实收入完成6次整令，余额耗尽拒绝，九肖像/全场伤害/恒速与正常退出通过。未做第二机/全量Play/长局平衡，下面为旧版历史。

## 2026-11-06：游击演出恒速与全场追击

用户明确1×/2×下拼屏等速，且全场守军都实际受伤。新增模型军令群攻记录与0.9演出秒统一命中，保持原档位/参与者倍率和费用；普通战斗仍倍速。拼屏独立时钟、原音固定速度，命中后迅速露战场并用真实扣血展示横扫/目标爆点/合计。完整Edit490/490、最终GPU Play27/27、独立Player28/28通过；运行源码e747ff0，Windows构建2449425852字节、0错误，入口Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe。已查看四守军真实扣血数字和全场扫击，2×捕获保持完整2.6秒，最终进程正常退出。未做第二机/全量Play/长局平衡；下面V2结果为修订前历史，不作为本轮完成证据。

## 2026-11-06：游击队V2独立切面汇聚与碎裂

用户否决V1整图透明度表现后，已实际查看货币战争追击总攻击参考，并认可项目外V2动态视频。当前按该稿接入九个放射切面：七原成员按当前编队快照显示（未部署也显示），缺位固定，底部两槽留给未来转职。各片独立聚拢、短停、分裂成带人物纹理的碎片并逐渐消散；碎裂时播放已核对的原游戏总攻出手音。当前转职玩法仍未做，军令资源与伤害规则不改。原两个本地未跟踪项继续保留。

V2已原生接入，最终完整EditMode485/485、相关D3D11 PlayMode24/24、1920×1080独立Player25/25通过。运行源码a5b844e，本机Windows构建2449412581字节、0错误，入口Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe。已查看满编/缺位/碎裂/清理实图，修复GUI渲染状态导致的顶部裁切；未做第二机、全分辨率和自然难度平衡。以下V1记录仅为历史技术结果。见[表现说明](art/GUERRILLA-ORDER-CUT-IN.md)和QA。

## 2026-11-06：游击队V1历史技术验证（表现已被人类否决）

人类认可项目外V1后接入原稿斜切拼屏。军令成功时按当前编队的游击队种类快照显示，未部署/已离场仍显示；未入编队的对应位置留暗面，不挤动其他人。固定七原成员及左右两转职扩展槽，现阶段扩展槽为空；没有新增转职玩法。0.14秒淡入、0.18秒停留、0.40秒淡出为试验值，和原创0.64秒短促金属shing共享暂停/倍速/静音控制。军令失败不播放，不改伤害、资源、次数或攻击受益者。

Unity6000.6.5f1完整EditMode485/485、相关D3D11 PlayMode23/23通过；最终显示层排序由1920×1080独立Player19/19补验。覆盖真实交战产令、未部署爱国者显示、正常退编缺位、七原成员与两扩展的GPU像素、实际音频暂停、淡入淡出、2倍速、重开与终局表现尾。完整屏幕和生产材质对照确认峰值遮住HUD/血条/卡栏，已实际查看满编、缺位及淡入淡出实图。6fadf6d运行源码Windows构建2449336168字节、0错误，入口`Builds/Windows-GuerrillaOrder/YesterdayConvoy.exe`，保留当前旧试玩；最终仅补文档，不重建相同运行文件。未实际试听、未做第二机/全分辨率及自然难度平衡验收。场景、Prefab、Packages、ProjectSettings无任务修改；[说明](art/GUERRILLA-ORDER-CUT-IN.md)和QA记录真实边界。

## 2026-11-06：感染集群点选与重新达档提示

修复大窗口感染选择的外点误判：DrawLoopInterface已完成坐标换算，DrawCampaignControls不再在GUI矩阵内重复缩放。1920×1080旧Player实际点击集群会关闭窗口且仍保留爆裂；修复使用外层已转换的同一逻辑点。

按人类新要求，整备每次向上跨入感染2/4/6档自动打开原形态窗口，初始6档也弹；降档记录当前档位，再达相应高档重新弹出。同档变动、刷新、形态切换不重复提示；普通换关保留观察值，新挑战重置。选择即时生效并保持面板，战斗快照仍锁定。相关D3D11 PlayMode32/32通过；ff1e84d Windows构建0错误，1920×1080可见Player16/16，实际鼠标确认集群可选且不关窗、初始/重新6档自动弹及战斗锁定。未改数值、地图或新美术；全量、第二机与全分辨率未重验，详见QA。

## 2026-11-06：塔露拉二阶段手动火雨卡帧修复

二阶段点火附着特效原来复用身体抬手保持时间，六秒施法的0.8–5.4秒始终取源第35帧。现仅B点火层独立按模拟经过时间、原速单次播放1.9667秒并自然消散；身体保持施法姿势、六秒橙色地面火雨、伤害/SP/移动锁和A阶段保持。没有新美术或配置/场景变动。

修复前实际GPU回归已在相同第35帧处失败；修复后相关PlayMode11/11、技能与阶段EditMode13/13通过，覆盖自然承伤转B、手动技力施放、换帧与实际像素、暂停恢复、短附着层结束但火雨继续、六秒结束后普攻和重开。843a34e运行源码Windows构建0错误，可见D3D11独立Player13/13，已核对二阶段火焰展开和消散实图并自然走完双倒下/最终死亡；第二机与密集多单位组合未测。新分支codex/talulah-rain-freeze从实时main b3d947a建立，并FF承接当前试玩#84依赖；原两项未跟踪文件隔离保持。详细证据见QA最新条目。

## 2026-11-06：感染形态选择与爆裂反馈

人类采用V1后，整备直接点左侧感染行即可并列选择三种形态，显示主/副与实际档位；副形态6档解锁，开战只读。原构筑按钮打开同一面板，选择事务、其他构筑/商店保持。爆裂增加源实体/只读真实命中与实际扣血，原火命中适配真实直径，补范围薄圈、冲击、目标标记及短命中数量提示；原通用跳字不重复。暂停/倍速、终局表现尾和重开清理沿用同钟。原伤害/范围/次数、固有自爆和场景均不改。

完整EditMode485/485、相关D3D11 PlayMode28/28通过。af5c189运行源码Windows构建0错误，最终可见D3D11 Player13/13：真实鼠标点选三种主形态/不同副形态、4档禁用、战斗锁定，以及真实两目标各85扣血、暂停/终局尾段和重开；已检查实图。爆裂使用明确耐久靶/致死验证夹具，未宣称自然整局平衡，第二机未测。分支codex/infection-feedback从实时main b3d947a建立，FF承接未合并#83的68bbc2b（含#82），原两个未跟踪项继续隔离。说明见[感染反馈](art/INFECTION-FEEDBACK.md)，证据与限制见QA。

## 2026-11-06：暴风雪伤害与5档双触发

人类确认仍需雪怪5档：三次羁绊碎冰，或霜星手动冰封起手，均可发动同一8秒天气；不叠加、不续时，成功新启动清零寒意，期间不积累。每0/2/4/6秒寒潮造成`(60+目标最大生命2%)×[1+0.35×(雪怪平均星级−1)]`法伤，复用法抗与实际伤害跳字。冻结保护只防控制、不免伤；个人冰封伤害/自动冰环保持，自动冰环不触发天气。不足5档的霜星也不会发动暴风雪。此为试玩数值，转职装备尚未实现。

Unity6000.6.5f1完整逻辑477/477、D3D11相关图形17/17通过；运行源码7b8cae9 Windows构建0错误，独立Player16/16通过，确认三次碎冰与5档霜星蓄技开大两条路径、实际全场伤害反馈及天气像素。测试含明确耐久靶/冻结夹具，不作为自然整局平衡证明；第二机未测。继续PR #83和#82依赖，原两个未跟踪项隔离保持，场景、Prefab、包及工程设置不改。

## 2026-11-06：暴风雪改为三次碎冰触发

人类确认后解除霜星冰封绑定：战前雪怪5档每次成功羁绊碎冰积累1点寒意，第三次自动发动原8秒暴风雪并归零。一次范围碎冰只计一次；天气期间不积累、不续时，结束后重新攒。左侧雪怪行在“寒意N/3”和原天气倒计时之间切换。资源预热读取实际战斗雪怪档位，不再按五个美术路径识别。现有静态成员仍是五种，未实现转职装备或替代计数。

完整逻辑468/468、另补部分寒意重开1/1，D3D11相关PlayMode17/17通过。运行源码6a548f9本地Windows构建0错误，独立D3D11 Player14/14通过，已查看寒意2/3及实际天气画面；天气独立开关差81520像素。测试含明确冻结/耐久靶夹具，不宣称整局自然平衡或第二机验收。修改仅触发接线、提示、预热、测试及规则说明，伤害/控制和场景等保持；继续PR #83及原#82依赖，两个既存本地未跟踪项隔离保持。

## 2026-11-06：雪怪第二档暴风雪反馈

已按确认看稿加入原纹理程序组合的8秒全场雪幕/冰雾、四次寒潮加强、开场提示、顶部倒计时与雪怪行高亮，配程序风声；620粒雪由四批网格绘制，覆盖当前地表投影视口。原触发、控制/保护、伤害和地图保持。暂停同钟，终局/重开清理；不是给每个目标重新套一次冻结。

全量逻辑466/466及相关图形交互19项最新结果通过，1f9be45运行源码Windows构建0错误，最终D3D11 Player12/12并查看起手、持续、消退实际画面。修正了提前结算的晚观察尾段，终局不残留。连接、来源及真实边界见[暴风雪接入说明](art/SNOWSTORM-WEATHER.md)。当前分支从实时main承接未合并#82的已测特效依赖，原两个本地未跟踪项继续保留。

## 2026-11-06：原作特效替换接入

已按人类确认清单接入194段独立原素材，覆盖普通命中/生成死亡、霜星、深池、海嗣/束缚及22名已有技能守军；进关只预热当前阵容所需层。特效只读实际事件和表现时钟，终局延续已发射尾段，不继续战斗；原五名导演、塔露拉橙火浪、人物模型与全部玩法保持。维维美本轮朝向和群伤单独按下节验证。

逻辑463项及当前133项场景用例的最新结果全部通过（全量加定向组合，见QA）。已保留实际大地图六人S3和原自然通关方案回归；实机发现的地面特效裁切也已修正。9a113a4运行源码Windows构建0错误，最终初雪/余D3D11 Player各8项通过，已查看实际图像。少数原脚本驱动层仍有明确缺口，不能称完整原客户端复刻；详见[特效清单](art/VFX-ORIGINAL-REPLACEMENT.md)和QA。22人只指已做技能的守军，D13–D20未做技能模型不虚称已完成。

main在开发期间压缩合并#80，本轮已从实时b3d947a重落完全相同的已测增量至codex/vivi-original-vfx（2ca5b7c），旧工作分支保留。日常工程仍为E盘，原两个本地未跟踪项未提交覆盖；本地EXE对应文件树与上述已测源码一致。

## 2026-11-06：维维美朝向与大范围技能修复

维维美原GIF分支现已接入视觉镜像，正常转弯、诱导和恐惧按实际移动方向；撤退累计绝对步行距离，不倒放19帧GIF。暂停与已发射动作的朝向保持，逻辑路线/速度/根缩放不变。源GIF没有背面，本轮未声称新增背向动作。

爆裂黎明六发各按记录落点产生2.2世界单位半径群伤（试验值，主地图约2.2格），每个存活守军独立护甲/真实伤害反馈；原目标先死仍爆炸，施法者死亡仍沿旧取消。原105基础伤害、6弹、3.2秒间隔、SP/DP保持，普通攻击仍原范围。

全量逻辑451/451，20项相关GPU回归的最新结果全部通过。旧失败结算测试原未等待新增跳字尾段，现按已定生命周期等待且验证只推进表现时钟；没有为测试改游戏规则。b385cb9运行源码的独立Windows构建0错误，维维美Player14项检查全部通过：左右行/恐惧/暂停、普攻后自然蓄满技力、真实六弹技能及两近一远守军的群伤边界，已检查实际截图。

其他早期自制特效的完整替换清单已通过人类看稿并获剩余层直接接入授权，正在按原独立层绑定与验证。保留五名已原作导演、望原棋子与塔露拉橙火浪；不把原素材取得或采样成功当全角色实机完成。范围与真实缺口见[替换清单](art/VFX-ORIGINAL-REPLACEMENT.md)。

## 2026-11-06：伤害状态反馈、九羁绊专项与三星塔露拉

已接入真实扣血/治疗/盾吸收跳字与寒冷、冻结等状态提示，暂停和慢速共用模拟时钟；不以相邻帧血量差估算，不把复起显示为治疗。九条羁绊分别保存在Assets/Scenes/SynergyTrials，沿用已保存地图地形，各有初始队伍与独立守军配置，可在整备/Inspector修改。无限金币仍遵守九张库存、DP、部署次数/CD和真实培养条件，原综合验证保留。

三星塔露拉绑定B/复起/最终退场及原特效，保留橙色手动火浪；独立TalulahPhaseTrial靠三名克洛丝真实射击走完两次倒下与最终死亡。一二星保持单阶段。尚未新增点燃引爆、晶体等完整原客户端机制。

真实Unity全量EditMode433/433、受影响GPU PlayMode52/52通过，包含九关载入/重开/配置不回写、自然感染/牧群触发、自然塔露拉全阶段和旧商店/羁绊/动作回归。4379d35独立Windows构建0错误，D3D11 Player53项检查通过，实际伤害/冻结/B形态/死亡画面已复核；其余羁绊逐项自然操作、长期平衡及第二机尚待验收。见[专项手册](DEDICATED_SYNERGY_TRIALS.md)与[跳字说明](COMBAT_FEEDBACK.md)。


## 2026-11-06：已确认V5界面接入

上方五格商店、右侧同源招募清单、连续人物平台与完整费用底色已接入；实际静态字重字体随源码提交。拥有/可合成提示、银金光流与左右拖出出售沿用确认看稿。真实业务与九张库存不改；取景留出底栏和左侧信息区，修复红门被卡栏遮住的问题。

Unity全量EditMode421/421与最终相关GPU PlayMode23/23通过。初次全量PlayMode等待不结束已中止，不记通过；31085d3独立Player构建0错误，11项输入夹具检查通过，并已复核实际合并/出售/暂停画面；头顶取景追加余量将在后续集成回归。连接和来源见[UI接入说明](art/UI-V5-INTEGRATION.md)。


## 2026-11-05：42卡整合与加强版无限羁绊测试

用户确认在同一E盘工程本地整合霍利屹#74（含#69蔓德拉、#71梅菲斯特）与#75塔露拉新版。ManualBattleController逐实体保留塔露拉完整死亡及蔓德拉死亡尾段，GDD/STATUS/QA逐段保留双方记录；没有自动合并GitHub main。原企划41名排除银狼、加两名组长，共42种已入池可玩配置，1–5费数量9/10/11/5/7。完整名单与实际缺口见[角色核对](MONSTER_COMPLETION_AUDIT.md)；塔露拉双阶段等仍未绑定，五费构筑专属未全部实现，不能称每人完整原作复刻。

仅无限金币常规样板：怪物星级属性建立后，生命×4、基础攻击/治疗与SkillAttack预算×2，固有死亡爆炸×2；守军生命×12（11400）、攻击×8（40）。护甲、速度、时序、SP、DP100、次数/CD、九张库存及固定羁绊规则保持。巨像用原培养值，IV终极六星单挑样板整体维持原值。私有CampaignProfile从正式只读数据创建新快照；ConfigureLoopStage每次用新守军数组，不重复叠乘，不修改正式挑战/旧两关/单怪参数。

新增正常游玩启动参数`-synergySandbox`，不执行自动化或自动退出；本地构建目录配套“羁绊测试.cmd”。操作见[试玩手册](SYNERGY_PLAYTEST_GUIDE.md)及[Word版](羁绊试玩测试指南.docx)，已包含九条羁绊的触发、观察、排查和反馈模板。Word13页已渲染检查。

本轮完整EditMode421/421、完整D3D11 GPU PlayMode最终116/116通过、无跳过；加强/重开不叠乘、正常模式隔离、技能/医疗、IV基准均有新场景测试。首轮110/116的六项失败及修正见QA。运行源码d4e6552的Windows构建0错误；工程外启动无限金币/三条扩展/四条扩展/修订羁绊/爱国者商店五组D3D11 Player均通过、退出0。另用正常窗口实际进入∞商店、开始战斗、鼠标拖动士兵扣DP100→98、暂停拖动弩手扣至96且继续暂停，再返回整备。试玩位于Builds/Windows，点击“羁绊测试.cmd”直接进入；目录附Word手册。完整长局人工平衡、所有角色逐个自然阶段及第二机未测。

## 2026-11-05：塔露拉原素材普攻与完整死亡

人类确认普攻及此前动作看稿后，接入A组原普攻三层施法者/真实目标命中、脚部常驻/移动火焰和手动施法手部表现；普通攻击不再读取V8绘制火焰。补原Die完整80帧/2.666667秒，并修正单怪及非主编队卡死亡视图过早删除；终局只延续显示时钟，结算面板等待死亡播完。橙色穿透火雨、伤害/SP/路径和当前角色朝向保持。

新增全部已确认身体和分离特效资源。二阶段/复起/点燃/引爆/晶体等没有现成战斗状态，仅标`IMPORTED_NOT_BOUND`，不称已能在对局触发。只有五组A特效和死亡进入当前运行读取，未加载全部未绑定阶段。具体目录、事件连接、来源及限制见[接入说明](art/TALULAH-NATIVE-VISUALS.md)，真实验证见QA。

完整逻辑409/409与最终相关GPU11/11通过。运行源码09c2c64的Windows构建0错误，工程外独立Direct3D12 Player验证原普攻/死亡及既有交互全部通过、退出0。本机EXE已更新；死亡使用明确自动化夹具，完整人工通关、第二台电脑及未绑定机制尚未验收。

## 2026-11-05：恢复早期橙色火浪与地图自适应

用户看图确认恢复2026-10-21的CC0橙色火焰版，替代下文V12原素材尖头火流；V13原作双阶段仅为项目外未通过看稿，本次没有接入。恢复连续32帧主火浪、尾焰、暖光、碎焰和原暖暗屏幕反馈，火流穿过守军不停下。`FireRainView`只读实际施法与统一时钟，施法期间按当前启用地表完整顶面边界实时投影，动态增加火浪行数、适配宽地图的表现速度，使六秒内覆盖全部地图地面。不是按固定1280×720、六行或旧五行地图铺特效；不改地形、伤害、SP或施法锁定。

倒着走来自V13看稿将默认右向原动作配上负向平移；现有游戏的朝向规则正确，未将其反转。项目外V14另提供A/B两阶段左右方向校验片，游戏仍用既有动作。实际验证及本地EXE状态以QA本轮记录为准。

3/3相关逻辑与9项相关GPU场景获验证覆盖，实际大地图截图见[橙色火浪](art/talulah-fire-orange-actual.png)。运行源码755ac92的Windows构建0错误，工程外启动独立Direct3D12 Player验证passed、退出0。本机EXE已更新，未做完整人工通关或第二机验收。

## 2026-11-05：爱国者加入五费商店

任务[#73](https://github.com/Peanora/YesterdayConvoy/issues/73)，`codex/patriot-five-cost-shop`从最新main a37f0e5开工，保留待审梅菲斯特#71与曼德拉#69成果。原M20进入Campaign、无限羁绊验证与高难度战后商店：五费九张、正常刷新/出售返库、满备战合成、星级数值和模型部署；卡池42种/五费7种，游击样板直接可选。原四连击、60秒复起、自动投矛、灼烧与原版特效保留，无新主动/五费搭档专属。详情及一至三星数值见[M20说明](monsters/M20_PATRIOT_VFX.md)。

完整421/421 EditMode、最终36/36相关GPU通过、零跳过。GPU覆盖真实商店满席购买二星/原模型/暂停拖动，再以明确开发夹具验证混编各阶段、实际像素、暂停和清理；包括梅菲斯特、曼德拉及原有爱国者回归。运行源码ba014335eed5f7de6b3cb7efc7aa75babb47ae51的Windows构建0错误，独立1920×1080 Direct3D12 Player全部16项检查True、退出0；已目视核对商店、二星模型、真实部署及特效截图。本机入口Builds/Windows/YesterdayConvoy.exe；不是第二机/新克隆验收。保留原.vscode，不改场景/Prefab/包/项目设置，不自动合并或ZIP/Releases。

## 2026-11-05：梅菲斯特原版治疗与五费商店

用户确认V1后接入人形M25的原生手部烟羽、受疗光环/亮点和持续回复粒子，替换通用绿线；真实治疗前摇由1.2秒对齐原事件1.1秒，实际受疗者逐个记录，渲染只读。保留自动最多三目标、在场回复×2不叠乘、不普攻、无新主动或牧群专属。Campaign/无限羁绊验证/高难度战后商店正常注册五费九张，牧群样板加入M25；常规卡池41种、五费6种，其他角色和地图保持。4PNG/285帧、清单、挂点与.meta随源码，实际位置适配和真实权利状态见[交付说明](monsters/M25-NATIVE-VFX.md)。

运行源码93eaa20完整416/416 EditMode、33/33相关GPU通过、零跳过；Windows构建0错误，实际目录约1.282GB。1920×1080 Direct3D12独立Player购买、满备战合成、二星拖动、原生像素、暂停、双实例、朝向、死亡取消、重开/返回和自然受伤治疗21项全True、退出0，已核对完整HUD截图。当前本机入口Builds/Windows/YesterdayConvoy.exe；不等于第二机验收或原作逐像素还原，无音效。分支codex/mephisto-native-vfx-preview继续PR #71，保留待人工合并的曼德拉#69依赖，不自动合并main或创建ZIP/Releases。

## 2026-11-05：蔓德拉原作特效与五费商店

经本轮工程外 V1 预览确认，蔓德拉加入 Campaign / 羁绊验证五费卡池与后期两关商店，满席合成、模型备战和暂停部署复用既有流程。“深池样板”现包含蔓德拉，四成员可实际凑齐；旧的“等待入池”提示已移除。基于 main 2c04ba7，任务 [#67](https://github.com/Peanora/YesterdayConvoy/issues/67)，功能分支 codex/mandragora-vfx-preview。

[PR #69](https://github.com/Peanora/YesterdayConvoy/pull/69)建立后已吸收实时main a37f0e5，保留塔露拉火雨V12和爱国者原生特效；入口/文档冲突逐段合并，完整412/412逻辑与27/27相关GPU通过。未自动合并main。

最终整合Windows构建0错误，完整目录约1.28GB；蔓德拉、爱国者、塔露拉火雨三个独立D3D11 Player从工程外工作目录复验均退出0。试玩仍为Builds/Windows/YesterdayConvoy.exe，对应源码见BUILD-INFO，不自动ZIP/Releases。

原生普攻、凝视、石盾、复起、倒柱、封地和死亡接入真实战斗状态与事件，42段 / 2595帧 / 48页PNG及清单/meta随源码，原包留工程外。修正二阶段补盾/倒柱原动作互换，以及混编副卡的复起生命、技能伤害和柱击破盾参数。原复起动作按既有5秒规则适配，二阶段补盾锁定改为完整1.5秒；没有更改伤害结算时点或另行扣血。

定向逻辑56/56，21个不同相关GPU用例通过；Windows构建0错误，独立D3D11游戏的满席升星、暂停拖动、原图集像素、双实例、左右方向和重开全部通过。实际画面在可见独立窗口复查，后台截图为空的文件不作为画面证据。详细记录见[QA](QA.md)与[接入说明](monsters/M32-NATIVE-VFX.md)。倒柱后期使用明确开发夹具，正式地图没有新增支柱；无音效，未做第二机/新克隆、完整自然通关或平衡/长期性能验收。不自动合并、ZIP或Releases。

## 2026-11-05：塔露拉火雨V12已接入

人类确认V12看稿后，接入原素材火流/命中和按实际地砖、高台布置的动态地面燃烧；五排齐头、疏列行进，轻微泛红/短促震屏只作用于世界画面，暂停完全冻结，重开/切换/结算清理。9张图集、534帧、清单、Shader及.meta随源码。原6秒施法与6波伤害保持；每两次伤害组合成一面稀疏火流，离场余焰不增加伤害或锁移动。关键连接/来源/适配边界见[运行说明](art/TALULAH-FIRE-RAIN-V12.md)。

源码a0769a8通过完整409/409 EditMode、最终18/18相关GPU场景及仓库5275文件检查；已在真实BattleShop场景通过关间商店买入塔露拉、第二关拖动施放和大地图覆盖检查。[截图](art/talulah-fire-rain-v12-actual.png)为Unity相机实图。Windows构建0错误；从工程外目录运行独立Direct3D12 Player，原入口施放、118处地面火焰、动态帧/像素、暂停、原施法/伤害及尾段清理全部通过、退出0。最新本机入口仍为Builds/Windows/YesterdayConvoy.exe；未做完整人工关卡试玩或第二机验收，不自动ZIP/Releases。分支codex/talulah-fire-rain-v12保留已在本地整合的爱国者#63依赖，交PR人工审查，不自动合并。

## 2026-11-05：爱国者V2原生特效接入

用户确认预览后，将原生特效离线生成19组/99页运行图集，接入现有爱国者入口：行军四连击、毁灭普攻、投矛标记/出手/命中、复起、灼烧和最终死亡。真实伤害事件按已确认V2原骨骼时点同步；保留伤害数值、攻击间隔、60秒复起和15秒保护。默认Direct3D使用独立兼容Shader，Windows BC7纹理压缩，原PNG与.meta随源码；不修改场景、Prefab、包或项目设置。来源与限制见[角色交付说明](monsters/M20_PATRIOT_VFX.md)。

完整357/357 EditMode、最终复跑88/88 GPU PlayMode通过；Windows纹理压缩后另有最终2/2专属GPU通过。源码 `b0d4b7f` 的Windows构建0错误，目录约980MB；从工程外目录启动独立Player，普通入口和全部阶段开发夹具均passed、退出0。全部阶段不是普通弱守军关自然触发的录像，无音效；原作完整技能前置调度未逐帧核对，不宣称逐像素移植。运行依赖和真实权利记录已提供，未执行第二机/全新克隆构建。详情见[QA](QA.md)。功能分支交PR人工审查，不自动合并或生成ZIP/Releases。

## 2026-11-05：三条羁绊修订可玩交付

已接入感染双爆炸独立结算、雪怪2/5档与冰封八秒风雪、泥岩小队五人成员与2/4/5档培养。巨像进阶同时要求培养、累计投入和编队星级，关间投入上限10；正式胜利实际交战才成长。新增M42/M43原作四段动作及泥岩常规入池，卡池39种（35非五费＋4已完成主动五费），Campaign/SynergyTrial保存三台可争夺装置。培养面板和I–IV测试预置可操作，IV预置使用完整六星防线。其他羁绊、两关商店、独立泥岩试玩保留。规则及关键连接见[v1.4](proposals/SYNERGY-REWORK-v1.4.md)。

实际验证：完整EditMode408/408。完整D3D11场景101项首轮100通过，唯一失败是旧角色总数断言；更新为39后，该完整遍历用例1/1复验通过，加上新增天气用例，102项均获覆盖。终极巨像独立对现有六星配置清场用时28.30秒、1次守军技能实际施放、存活。最终天气3/3及真实相机像素1/1、逻辑15/15复验通过。cfad4a2运行源码Windows构建0错误；正常窗口Player六项全True、真实进程退出0，培养/部署/清场/风雪截图已核对。试玩入口：菜单→返回测试选择→羁绊验证·无限金币→巨像培养→IV终极→开始下一战，拖右侧巨像卡到红门。成型概率、长期平衡及第二机未测；原作素材权利状态见来源记录。


## 2026-11-05：泥岩与可争夺留声机独立试玩

原作动作、屏障/占据/强化普攻特效及留声机动画已接入独立MudrockTrial场景。0/35技力手动夺取最近非本方装置，附近守军可夺回，装置按归属真实攻疗。暂停/施法锁定/死亡取消/重开通过；393/393逻辑、99/99完整GPU通过。本轮不入常规卡池、不开放泥岩3档；不承诺逐像素还原，装置弹道/音效仍有缺口。操作、参数和关键连接见[说明](art/MUDROCK-GRAMOPHONES.md)，最终9/9相关GPU复验通过，bb7db8e本地Windows构建0错误，正常窗口Player检查全部True并已核对真实截图。构建与Player证据见QA。


## 2026-11-04：九条常规羁绊与八种验证样板

牧群/深池/萨卡兹/海嗣已接入现有挑战与独立羁绊验证。准备可选八种样板，并在右侧选择承契卡、海嗣主/副适应；战斗左侧切承契实体/释放爆发，深池4档手动引爆保留未来开放，培养在胜利后跨关保存。正常卡池36种、五费仅三位；其余非五费成员均已在池，不重复造牌。操作和关键连接见[v1.3](proposals/SYNERGY-EXPANSION-v1.3.md)。完整逻辑385/385、完整GPU96/96通过，最后16项边界通过；本地EXE更新至运行源码36808ca，构建0错误、独立五项检查全True；窗口看稿后补修详情点击穿透，最终4项相关GPU通过。真实关闭按钮末次鼠标复验、13关自然平衡及第二机未测，详见QA。

## 2026-11-04：塔露拉普攻V8接入

用户确认V8动态看稿后，以12帧绘制火焰替换旧普攻分层表现；真实出剑命中后才起焰，恢复段跟随本次攻击者的原动作时序，整体按目标方向镜像。实机检查后修正地面裁切；暂停冻结、结束隐藏、重开/切换清理，并发帧独立。人物动作、伤害、0.65秒命中、1.7秒周期与火雨保持；无场景、Prefab、包或工程设置修改。

图集、Shader及.meta随源码，来源/生成过程见[普攻V8说明](art/TALULAH-ATTACK-V8.md)。完整356/356 EditMode和10/10相关GPU场景通过，含商店购买/第二关部署/火雨回归。最终源码d510f65的Windows构建0错误；修正新默认入口覆盖旧塔露拉诊断后，独立Player塔露拉13项/高难度两关9项均全True、退出0。实际证据与验证边界见[QA](QA.md)；未做第二机/全新克隆验证，不自动ZIP/Releases。

## 2026-11-04：羁绊左栏与部署阶段提示

左侧现在按战前编队不同种类显示全部有成员的羁绊：已激活优先，未达门槛仍显示人数/下一门槛，未实现标签标待实现。点击显示具体各档效果和本队成员，窗口关闭后恢复原操作。普通战斗拖动、暂停拖动部署均通过；默认连续两关补给不能部署，点击领取后推进，整备需先点“开始下一次”。已补充明确提示，不改变原规则。关键连接：SynergySummary读取CampaignBalance标签，SynergySidebar绘制详情；ShopMapTrial按阶段提供提示并防止弹窗后方误部署。

## 2026-11-04：五条羁绊构筑与36卡池

人类确认的感染三形态/六档副形态、游击军令/半令、泥岩双人培养及巨像原作四段动作已接入。无限验证准备时可切冰雪/感染/游击/泥岩样板，选形态、战斗点军令、拖动巨像。五费仅霜星/塔露拉/维维美，其他四类标签仍待实现；原单怪/守军/两关闭环保留。

规则、操作与关键连接见[v1.2](proposals/SYNERGY-EXPANSION-v1.2.md)，来源见[巨像记录](art/GOLEM-SUPPORT.md)。完整GPU场景91/91；完整逻辑367/367与12项定向边界通过，合计368个不同逻辑用例有通过记录。Windows EXE已更新至运行源码da9928c，0构建错误；独立Player新羁绊全部检查通过、13关结算流程通过且退出0，具体边界见QA；没有把自动化通过称为全部13关自然通关。本轮保留原两个未跟踪项，不改场景地形/Prefab/包/工程设置。

## 2026-11-04：三阶段挑战、首批羁绊与无限刷牌场景

人类确认范围后接入Campaign与SynergyTrial两个已保存场景，原两关/单怪保持。Campaign共13次结算：1/2/5/9/12为保送补给，6/10/13为分别使用火墙、火墙+风雪、重装爆发的Boss；基础奖230、开局10、十三连胜33，利息后目标累计约300。补给不进战斗、不扣防御，领取幂等；未结算本关可重开，商店随机/金币不重抽，失败终局。

20种首发卡使用新模式独立属性与星级成长，DP每星普通+1/五费+2，部署次数按1–5费8/6/4/3/2，星级不额外加次数。独立10备战、有限低费委托、整合2/4/6援军、雪怪2/4碎冰已接入；其他七条羁绊和五费构筑专属仍分期。SynergyTrial开局8级六卡/整合6雪怪4、无限金币、DP100，可刷牌/买经验/合成/反复整备；仍遵守九张库存。具体数值、操作、未上线内容及追五星抽样见[v1.1实施说明](proposals/CAMPAIGN-SYNERGY-v1.1.md)。

完整355/355 EditMode及86/86 GPU PlayMode通过；末次补充保送Begin保护与冻结来源跨状态隔离后，11/11定向逻辑、6/6定向场景通过；UI计数/入口修正后新四项4/4。羁绊关已实际自然冻结/碎冰/援军并获胜，不以强制结算代替。源码5646935的最终Windows构建0错误、后处理目录约779MB；独立13关结算流程及无限金币样板passed=True/退出0，原高难度Player9项全True。可见原生窗口已核对首关领取、商店、切换测试和∞/整合6雪怪4；详情见QA。尚无十三关完整自然通关/长时平衡结论。缓存/造型/原动作和旧试验数值保持，无ZIP/Releases。

## 2026-11-04：羁绊与数值规划待审稿

新增[羁绊与数值规划企划v1.0](proposals/SYNERGY-BALANCE-v1.0.md)，深化既有九条常规羁绊及八名五费专属方向，给出41种角色的一星候选参数、分费用星级成长、八关经济/DP/经验、七套阵容和实施分期。新增规则均为待确认提案，未改GDD已定规则、Unity代码、角色配置或现有试玩；银狼仍是未来角色，未登记为已接入。

参数附件与纸面脚本核对角色/羁绊成员、星级单调性、三条现金预算，固定种子对12种追牌情景各抽样5000次。九张库存下指定追星成本显著，稿内提出有限低费招募委托及不采纳时的定位备选，并明确升星加DP、正式八关经济、独立备战空间等需人类决定。该结果不证明实战平衡或自然通关；本轮未运行Unity测试/构建，不更新EXE。校验边界见QA。

## 2026-11-04：角色加载四步优化

按人类确认范围，菜单配置/卡面与完整动作分离；实际入口/下一关分帧准备本关角色，商店仅预备当前商品和备战待机；PNG解码/纹理压缩移到编辑器及构建预处理；动作缓存按最近使用回收非活跃资源，保护本关与当前商品。原造型、全部动作帧/时长、技能和玩法保持，不改场景、Prefab、包或工程设置。入口被新操作取代时取消旧加载，避免晚到的启动请求重置新挑战。商店商品也纳入缓存保护，避免加载后立即被回收而反复出现加载页。

同机独立测试进程单次对比：怪物菜单初始化26701→328ms，余全套正面动作1658→205ms；菜单时Unity已分配内存2143578733→409812505 bytes。不是EXE总启动时间或全局帧率承诺。首次离线准备1176个PNG及61个卡面约91.9秒；后续无变化的Play检查198ms，正式EXE直接读取处理结果。全部1176张原PNG已在Git中，缓存/构建为自动生成产物，无手工素材缺口。

完整345/345 EditMode通过；完整PlayMode首79/81，修正霜星技能旧断言与异步入口等待后补测6/6，新商店保护及霜星下一关预加载7/7通过；82个不同场景用例均有通过记录，不称作单次全量82/82。Windows构建0错误，后处理目录约777.7MB；最终基础/高难度两关闭环及霜星商店技能三个独立Player均全True、退出0，详见QA。当前1GiB是动作缓存软目标，活跃完整防线可超过；不硬删正在显示的资源。架构、克隆后操作与限制见[角色加载说明](ART_LOADING.md)。功能分支codex/animation-loading包含未合并#54火墙依赖，不自动合并，不做ZIP/Releases。

## 2026-11-04：余的偏红火墙

人类确认动态方向，并追加偏红颜色后直接接入。DefenderSkillVfxView读取真实墙状态，内部YuFirewallVfx用六层共享纹理网格呈现连续朱红火面、错峰火舌、根部热光、火星和薄烟；原1.6秒起势后点燃，收焰保留短余烬，暂停冻结、重开清理。复用现有CC0火焰/烟雾，没有新增角色图或大型图集；原人物动作、技能逻辑/数值及其他五人特效保持。

最终颜色版4/4定向GPU通过（包含高难度地图完整获胜流程），首轮另覆盖第四批四人原技能场景，合计5个不同GPU用例均通过；相关EditMode 15/15通过。Windows构建1774183498 bytes、0错误，独立Player两关闭环9项全True、退出0。详细证据/未测范围见QA；素材来源、关键连接及实机图见[火墙说明](art/YU-FIREWALL-VFX.md)。从最新main建立codex/yu-firewall-vfx，原未跟踪文件保留；不自动ZIP/Releases，不自动合并。

## 2026-11-03：塔露拉普攻分层特效

用户确认动态看稿后，仅替换EngagementView的私有塔露拉普攻表现，内部TalulahAttackVfx按真实CombatShot/Clock绘制流动火痕、碎焰、火星、薄烟与局部反光。复用现有25帧火焰，烟雾97,452字节原样复制到Resources并保留来源，新私有Shader使用深度测试；没有新角色图或大图集。人物动作、伤害/命中0.65秒/间隔1.7秒、火雨、场景和配置保持。

9/9定向GPU场景通过，检查实际像素、火焰连续变化、暂停、左右目标、重开/切换及原火雨和商店混编回归。Windows1774171185 bytes、0错误；独立Player原高难度两关闭环9项全True、退出0，详细证据见QA。关键连接、来源及实机图见[普攻说明](art/TALULAH-ATTACK-VFX.md)。本轮未跑全量EditMode/其余PlayMode、人工长时试玩、第二机或整体性能优化。继续PR53，资源/meta随源码，不生成ZIP/Releases。

## 2026-11-03：霜星手动冰封与高难度商店

人类批准看稿/具体范围，并追加高难度商店霜星。M14现有单怪入口启用手动“冰封”：20/32SP、1SP/s、原Skill_1原速3秒，1.1秒时范围2.5/基础72法伤，最多两名近处存活守军冻结3.3秒。施法期间锁移动/普攻与SP，目标死去仍播完，施法者倒下取消未命中事件；保留自动冰环及一次复起。全部为试验平衡值，不代表所有五费技能已实现。

高难度卡池正常注册5费/九张霜星，商店购买、备战待机、编队及第二关拖动可用；塔露拉首次进店首格保底/基础卡池保持。混编复起与冰环伤害改读实际实体，避免同队弩手继承。新570帧/24PNG、清单/meta/Shader随源码。功能连接、来源/权利与操作见[霜星说明](art/FROSTNOVA-SKILL.md)。

完整345/345 EditMode、14/14相关GPU通过；另单项实际渲染复验见QA。Windows x64 Development 1,773,111,245 bytes/0错误，独立Player正常种子56买到霜星并带进第二关，手动技能/暂停/动作锁/尾部清理/重开通过且退出0。未做长时人工平衡、全余下PlayMode、性能优化、第二机或全新克隆。继续PR53，不改场景文件、Prefab、包、工程设置，不自动ZIP/Releases。

## 2026-11-03：高难度关间商店进店必出塔露拉

用户确认“进入商店就必出”，继续PR53。仅高难度第一关胜利后的免费刷新：第一格固定5费塔露拉，其余四格正常抽取，后续刷新不保底。塔露拉纳入本演示九张库存，正常扣5金币，备战待机/购买落地、自动编队、第二关拖动部署及原SP/火雨沿用；基础模式卡池保持。新挑战重置一次性保底，锁店或失败不消耗保底。修复混编时原基础角色白名单、主卡技能校验及SP/火雨表现错误读取第一张卡的问题，均改用实际实体的现有配置，没有修改技能数值。

341/341完整EditMode、14/14相关GPU PlayMode通过：真实进店免费保底、正常扣5币、库存守恒、开关商店不再补牌、第二关拖动、4.2秒回满原技力、原火雨施放与实际可见特效、基础模式隔离和新挑战重置。最终Windows构建及独立Player结果见QA/BUILD-INFO；全场景/第二机/人工长时试玩本轮未做。不改场景、Prefab、包或工程设置，无新美术媒体、ZIP或Releases。

## 2026-11-03：单工程目录与两个独立地图场景

按人类确认，将Assets/_Game拆为Assets/Scenes、Art、Audio、Fonts、Data、Prefabs、Scripts和Tests，StreamingAssets继续保存运行图集；原GUID随meta保留。MonsterTrial和BattleShop分别承接原InitialDemo/ShopMap的GUID。旧三图/游击队独立场景、泵站/金叶和旧五行地图入口、生成器及依赖旧场景的回归退役，全部角色素材与共用技能/战斗逻辑保留。日常打开E:/珍贵资料/昨日圆车，具体目录与新增地图规则见[工程规范](PROJECT_STRUCTURE.md)。

BattleShop地形、材质、网格已经保存于场景，运行时直接使用场景实例；测试宿主可复用保存好的地图Prefab，无运行时整图搭建。重开不会覆盖地形修改。菜单能真正往返两个场景；守军单人技能样板复用MonsterTrial场地。霍利屹原商店、两关奖励/购买/继承保留。以后新增地图必须独立建场景，提供New Map Scene菜单；角色、特效、路线提示仍动态表现。

验证：339/339逻辑通过；迁移场景完整68项先67通过，修正静态场地复用断言后三项通过，再增加场景返回回归，最终相关11项全通过，所有保留场景用例均获覆盖。两个独立Player（基础/后期两关）最终退出0；Windows1672761774 bytes、0错误。两个编辑模式相机截图随文档，引用/缺失脚本校验通过。纯旧地图场景测试已按范围退役，不将数量变化当作新功能测试增加。最终本机E盘导入结果及源码见QA/BUILD-INFO；第二机、全新克隆、长期性能未做，不自动ZIP/Releases。

## 2026-11-03：战后商店恢复霍利屹原版

按用户明确要求，关间商店不再用后期UI的大卡片，直接复用霍利屹原来的顶部五横卡、费用渐变、多羁绊、橙色刷新、锁店和金币/等级显示。立体长平台、真实待机、购买落地与升星反馈保留，仅补“开始下一战”；战斗卡栏和两关奖励/购买/继承流程保持。DrawShopMarket为新旧入口共用的私有绘制，交易仍调用原ShopTrialModel与ShopMapTrial。

最终11/11相关GPU场景通过，Windows1677281994 bytes、0错误；最终独立Player后期两关9项全True。修正实机发现的旧卡栏残影及下一战按钮文字对比度。此轮没有重跑完整EditMode、全场景或第二机/长期性能；没有新素材或玩法规则变化。新分支codex/restore-huo-shop，从已合并main dc92829创建，交付功能PR与本地EXE，不自动合并或更新ZIP/Releases。

## 2026-11-03：PR #47 / #51 冲突整合

按人类本轮明确合并指令，PR #47 已合并（0821c2c）；其商店功能已包含在 #50 的 squash 内容中，本轮逐文件核对后补齐历史，内容与此前 main 完全一致。PR #51 再吸收该历史及实时 main，逐段保留两关闭环、新版输入/视口、原商店兼容路径、六人动作/特效、测试结算及费用底色。整合后的运行代码和资源与 cbcdad1 完全一致，没有删除一方功能。

最终完整339/339 EditMode、92/92 GPU PlayMode通过，仓库4619跟踪文件检查通过；Windows构建1677283162 bytes、0错误；后期两关、基础两关、旧商店三个最终独立Player退出0。人工长时试玩、第二台电脑/全新克隆未做；不含性能优化。GitHub合并状态以PR为准，本轮合并后EXE路径与源码由本地BUILD-INFO记录；不更新ZIP/Releases。

## 2026-11-03：恢复新入口的卡牌费用底色

霍利屹在7a4e700的ShopTier与旧商店中已实现1灰/2绿/3蓝/4紫/5金的招募费用配色。闭环新UI漏接，现BattleShopInterface新增私有DrawLoopCostBackground并用于战后商品/底部卡栏，招募费取原模型，部署DP与星级语义保持。相关5项GPU通过，Windows1677288333 bytes/0错误；独立Player实际检查底部灰/蓝/紫/绿及商店2费绿、3费蓝，人物/文字正常。未增加素材、卡池或经济机制。继续PR #51，本地试玩更新至测试结算目录。

## 2026-11-03：两关演示直接测试结算

顶部新增默认关闭的测试结算开关，展开可在准备/战斗/暂停时直接判胜利或失败；复用正常奖励、关间商店及终局，不重复领奖。结算明确标记测试，换关/重开关闭，非Development构建隐藏。未改正常战斗规则、公共签名或场景/Prefab/包/设置；操作与连接见[BATTLE_SHOP_LOOP](BATTLE_SHOP_LOOP.md)。18项相关逻辑、5项GPU场景通过，Windows1677287732 bytes/0错误；实际独立Player点通胜利→商店招募→第二关及失败结算。新本地试玩见本轮交付路径/BUILD-INFO；保留原正在运行的试玩目录，继续PR #51、不自动合并或ZIP。

## 2026-11-03：六名场上干员技能特效接入

人类确认初雪逐次攻击风雪，并明确本轮优化其余五人、一起写进游戏。已接入灰白烟焰追猎狼、连续火墙/火星、初雪每击约0.8秒的前后分层风雪、望棋子墨迹/真实相连反馈、塞雷娅方格钙质化/真实治疗脉冲、玛恩纳宽幅金白扫斩/命中。替代这六人的旧通用圆圈/重复弹道，塞雷娅普通近战仍走原表现。人物原动作、伤害、SP、路线和商店保持。

674帧、49张透明图集（20,671,871字节）与清单/meta随源码。DefenderVfxArt读取2D图集，DefenderSkillVfxView只读真实事件与模拟时间，AdvancedDefenderView保留原棋子和其他角色覆盖层；暂停冻结，重开/换战斗销毁旧显示对象。完整339逻辑/资源、90GPU场景通过；最后纹理复验2项、塞雷娅兼容3项通过；最终Windows1,677,286,421 bytes/0错误，后期两关、基础两关、旧六星挑战三个独立Player退出0。[运行说明与来源](art/DEFENDER-SKILL-VFX.md) · [真实地图相机短片](art/defender-vfx-gameplay.mp4)。

这是参考原作的分层适配重制，未取得原版整套粒子/材质工程，不能记作完全原样还原。狼底图为内置image_gen生成，提示与来源已登记；未修改场景文件、Prefab、包或工程设置。性能优化、人工完整试玩、第二台电脑/新克隆未做。继续codex/battle-shop-loop / PR #51；其与main的既存冲突不在本轮处理，不自动合并或ZIP/Releases。本地完整试玩目录与提交见BUILD-INFO。


## 2026-11-03：六名场上干员动作补齐已接入

经看稿确认，荒芜拉普兰德、余、圣聆初雪、望、塞雷娅、玛恩纳新增正背面入场，初雪S3 A/B/C与望攻击变体轮换、玛恩纳原作小待机接入；望棋子以原作模型落子/待机/触发替代圆圈。共33段、2,755帧、70张PNG及清单/meta随源码。逐片段PPU保持世界比例，暂停冻结、重开清理；技能数值、路线和商店不变。

DefenderArt管读取/尺度/变体与失效缓存恢复，DefenderRosterView按原动作事件选片段，AdvancedDefenderView只表现原棋子状态，不施加伤害。完整327逻辑/88GPU通过，Windows1589837955 bytes、0错误，后期/基础两关及旧六星挑战三个最终Player退出0。实际验证边界见QA及[资源说明](art/FIELD-ANIMATION-COMPLETION.md)。仍缺完整原作独立技能特效；性能优化与人工/第二台电脑试玩未做。

沿用codex/battle-shop-loop / PR #51；已知与最新main的既存冲突尚未整合，未合并main，不制作ZIP/Releases。本地EXE见BUILD-INFO。


## 2026-11-03：红门可重合部署与窗口宽高联动

按用户明确修订，移除红门存在怪物时的部署拒绝与预览隐藏；费用、每卡次数/CD、合法入口、暂停与请求幂等保持。新增场景实际暂停拖动五种怪物至同一红门，五个实体同位置且独立扣费/次数，同卡冷却仍阻止重复出兵。

Windows独立Player新增本进程原生窗口16:9约束：拖横边/竖边/角点会改变另一轴，最大化为工作区内可容纳的16:9客户区，替代旧黑边方案；Unity整个编辑器不被调整，Game视图仍保留任意比例的画布兜底。`WindowAspectGeometry`算尺寸/锚点，`ProportionalPlayerWindow`接Windows消息，原`TacticalViewport`坐标继续复用。

完整318/318 EditMode、86/86 GPU PlayMode通过，Windows1496110308 bytes、0错误；最终5个Player（原生窗口、后期闭环、基础闭环、旧商店、旧六星挑战）退出0。原生消息测试得到1408×792、1550×872、1678×944、最大化2534×1425，比例取整误差不超过1像素、无大片黑边，暂停/DP/时钟保持。启动请求1024×640实际调整为1024×576，后期两关继续通过。此为Windows消息驱动验证，不记为人工鼠标拖边验收。

本轮不改技能实现、素材加载、场景文件、Prefab、包或工程设置。针对用户提问只读检查确认：建怪物菜单时Snapshot/HasFrameAnimation会同步加载大量角色整套PNG图集、创建Sprite并运行时压缩，这是启动负担；尚未做Profiler计时或优化，不能宣称已解决启动慢/卡顿。来源与验证见QA，源码及完整本地试玩目录见BUILD-INFO。继续PR #51，不自动合并或ZIP。


2026-11-03交付：306/306逻辑、85/85完整GPU场景及最后追加1/1关间拖动场景通过；最后重建Windows1496100411 bytes、0错误，5组最终独立Player全部通过。本地EXE更新至E:/珍贵资料/昨日圆车_本地试玩/2026-11-02-两关战后商店闭环/YesterdayConvoy-Stronghold.exe，对应源码见BUILD-INFO；继续PR #51，不自动合并。

## 2026-11-02：后期两关演示、等比例窗口与正式界面

经人类看稿及范围确认，继续codex/battle-shop-loop / PR #51。独立ShopMap试玩默认7级/30金币/24DP、五种混编怪物，对抗六名已有完整技能的六星干员；第二关交换地面/高台支援站位，胜利结算→关间商店购买/编队→带卡出战保持。原1级基础闭环和旧试玩入口保留，正式开局规则不改。UI换为黑灰、正常字重与紧凑顶栏/拖动卡栏；经营保留立体备战平台、棋子待机和购买落地，不再常驻测试按钮和说明段落。

窗口支持自由拖边，1280×720虚拟画布等比例居中留黑；相机、鼠标和世界UI一致换算。1024×640实机验证1024×576内容及上下32黑边，不拉伸。关间备战拖动取消/Esc/Tab不再误关必需商店；暂停部署、原库存/合成/回奖/失败终局保持。操作、关键类与真实限制见[两关闭环说明](BATTLE_SHOP_LOOP.md)，实证见QA。试玩仍只有2关；星级战斗加成、羁绊与完整养成未实现。

[新版战斗](art/late-demo-ready.png) · [战后结算](art/late-demo-settlement.png) · [立体备战商店](art/late-demo-shop.png) · [通关](art/late-demo-complete.png) · [非16:9窗口](art/late-demo-letterbox.png)。本轮无新角色美术/外部依赖，不改场景文件、Prefab、Packages或ProjectSettings；旧E盘原工程未自动切分支，原未跟踪PackageManagerSettings.asset保持。


2026-11-02窗口修正：试玩支持拖边自由调整与最大化，普通启动最多1280×720，保留显式命令行分辨率。窗口变化只重新取景并取消尚未完成的拖拽，不重建战斗或经济。新版本地EXE沿用下方两关闭环目录；对应提交见BUILD-INFO。实际原生缩放和两个分辨率的闭环验证见QA。

## 2026-11-02：两关基础战斗 → 战后商店 → 下一关

默认独立试玩改为1级赠低费卡，第一关胜利结算、商店购买编队、带卡进入第二关，再通关或失败终局。金币/等级/卡牌/九张牌库跨关保持，战斗DP/次数/CD/生命/SP重置。旧商店和六星挑战入口保留。角色接地方向经人类看稿确认后，新增软阴影和克制环境染色，保留原比例/图集/动作。具体参数、类连接、实际截图与缺口见[闭环说明](BATTLE_SHOP_LOOP.md)。

从main c5dd601建立codex/battle-shop-loop，包含未合并#50/#47依赖；不自动合并main。最终299逻辑、84GPU完整通过、Windows0错误，三个独立Player通过。未改主场景/Prefab/包/设置；无ZIP/Releases。EXE位于E:/珍贵资料/昨日圆车_本地试玩/2026-11-02-两关战后商店闭环/YesterdayConvoy-Stronghold.exe，对应提交见目录BUILD-INFO.txt。原E盘工程未自动切换。


2026-11-01显示修订：按用户要求删除守军名字后的“高台/地面”，名牌只显示名字；实际平台高度、索敌和阻挡规则保持。Windows重建0错误，Player12项通过，截图同步更新。

## 2026-11-01：六星双翼挑战、高台与守军详情

默认商店试玩新增[六星挑战扩建版](STRONGHOLD_SIX_STAR_CHALLENGE.md)：盟约#04适配图从5行扩为9行，新增上下区域并使用荒芜拉普兰德、余、圣聆初雪、望、塞雷娅、玛恩纳既有模型与所选技能。三名高台干员站在实际平台上、不阻挡且不能被地面近战攻击；三名地面干员依各自技能阻挡。每个蓝门需突破一次；24准备源石/24DP/每种4次/生命×3.6，原图及原角色asset保持。原5行图和泵站继续可切换。

拖动到两个红门都显示传送前金色/传送后青色完整路线、方向箭头与传送编号；点击守军显示实时血量、攻击、防御、范围、间隔、技能/技力/状态和范围圈。备战显示DP/共享次数/CD。完整292/292逻辑通过，追加提前/延后一秒容错后的挑战11/11通过（总独立逻辑用例294）；GPU场景11/11通过。最终Windows1496063048 bytes、0错误，最终Player12项全True；通过真实备战拖动14次、126.35秒、0剩余DP通关，六名守军均发动技能。5张最终实机截图随源码。

180个受限脚本样本6个通关，不代表人类胜率；单一兵种四次部署/全走一侧均未通关。人类难度、第二机/全新克隆、低配长期性能仍待验收。无新增原作素材、无新远程运行依赖，未改主场景/旧地图asset/Prefab/Packages/ProjectSettings；.vscode保留。继续PR#50，依赖未合并PR#47，不自动合并/ZIP。

## 2026-10-31：活性源石地图材质与动态特效

用户要求补地图相关特效和贴图质量。地面接入既有CC0混凝土，工事/设备使用2K金属图集与匹配法线，增加通风格栅、紧固点、警戒斜纹、管线和深色多面源石。源石地面脉冲/上升碎光、感染单位与守军脚环、传送口呼吸、实际等待光柱、出场扩散和蓝门突破闪光已接入；一张动态网格集中绘制，战斗暂停冻结，结算短暂光效正常结束，重开/切图释放。原格点、路线、数值、商店与备战席保持。[实际预览/操作](STRONGHOLD_MAP_04.md) · [材质作者/许可/哈希](art/STRONGHOLD_MAP_MATERIALS.md)。

9项GPU场景通过；随后补验收后台启动与结算闪光收尾，最终Windows1496034691 bytes、0错误，Player原13项+视觉5项共18项全True，模拟30.89秒获胜。最终5张截图与2段连续实机帧短片随源码交付。完整283逻辑/旧图23项为前版记录，本轮未重跑；低配GPU、长期/第二机/全新克隆未测。新增Shader、显式资源引用asset、脚本和meta跟踪，旧贴图/导入设置不改，无新原作素材或远程运行依赖。继续PR#50，不自动合并/ZIP/Releases。

## 2026-10-31：卫戍协议盟约#04真实格点试玩

用户明确要求选择真实复杂地图并接进当前游戏。新增[活性源石合并战场](STRONGHOLD_MAP_04.md)：原格点5×17、左右两翼、四块源石、两条穿两翼的地面路线和3秒传送，沿用商店/长平台备战席与已有角色。中央出口适配为本作红门，六处原工事位置作为固定路障绕开；非完整原作Boss/寻径/联机复刻。源石攻击/攻速提升20%并持续失血，本作试验伤害1/秒、300秒；本图40DP/2防御/每卡8次/怪物生命4倍，原角色与地图资产不改。

完整283 EditMode、8项商店/地图GPU PlayMode通过；Windows1495965600 bytes、0错误，新图13项实机检查及旧图23项通过。实际编队30.85秒取得2次突破胜利，完成7次传送、9次感染触发；逻辑用例覆盖耗尽失败与重开。四张实际Player准备/商店/战斗/结算图随源码保存。新入口：`D:/游戏开发/YesterdayConvoy-ShopUI/Builds/StrongholdMap/YesterdayConvoy-Stronghold.exe`，默认新图，换图·重置可回泵站。分支codex/stronghold-infection-map依赖未合并PR#47，main基线c5dd601，不自动合并。

来源地块与参数已固定到可核对的客户端数据提交；原JSON仅本地研究，未导入新原作美术/音乐/UI，新增环境由代码和既有纹理生成，meta随源码。原主场景、原地图asset、Prefab、Packages、ProjectSettings保持。未测第二台电脑/全新克隆构建、完整其余PlayMode、长期压力或人类平衡；实机通过不等于接收端已验收。

## 2026-10-31：按用户录屏修订长平台与高位落地

已查看用户提供的42.17秒录屏，以实际购买片段为本轮参考。备战席改为有后沿和前侧厚度的连续工业长平台，保留10个隐形交互位；棋子从右往左排列，模型较上一版放大约19%，数量移至顶部。购买模型在目标位上方约1.5个身高显现，正常配色快速下落，伴随白色光痕；脚底青白闪光、扩散环和碎光后压身站稳，接待机，总计约0.72秒。保留商店上方覆盖、大地图和既定交易规则。无旋转、确认框或成功弹窗。参考观察和本地来源见[录屏记录](ui-previews/shop/REFERENCE-RECORDING.md)。

6/6地图GPU PlayMode通过；Windows构建1495946440 bytes、0错误；最终可见Player23项标志全True，实际高位下落、落地和三星截图已复核，8张截图与4段实机短片已更新。[试玩入口与范围](SHOP_MAP_TRIAL.md)。本轮未改原地图、主场景、Prefab、包或设置；未重复完整测试套件、第二台电脑或全新克隆构建。用户录屏及参考截帧仅留本地，不上传公共仓库。

## 2026-10-31：相连整备格与格内入场

用户明确选择“角色在整备格内显现、落地，再转入待机”。已将分离小台座改成相连地板格，取消从商店飞过地图；购买后角色在目标格上方短距显现、垂直落下、轻微压身落地并衔接待机，约0.72秒。扫描光与脚底落光在本格内播放，落位后二/三星光效保持；无旋转与成功弹窗。连续合成只保留结果格最新入场，入场中出售/拖动清理旧效果。6/6地图GPU PlayMode通过，覆盖格内固定横坐标、显现/下降/待机及快速连买合成出售无残留。构建及实机证据见[QA](QA.md)。

## 2026-10-31：动态模型备战席、购买落位和三星金光

按用户新要求，商店增加0.24秒滑入/0.18秒收起淡出，反向开关从当前进度接续，过渡期间不让移动中的按钮交易或点穿地图。下沿保留10格，改为实际SpriteRenderer模型站在台座上播放战斗待机，拖动也使用动态模型；模型来自既有二维战斗资源。购买成功的模型带青色光迹飞向对应台座，约0.48秒落位；二星银光、三星金色光柱与上浮金屑播放1秒后结束。保持无旋转、无合成确认和成功弹窗。

5/5地图GPU PlayMode复测通过，覆盖暂停/快速反向开关、真实待机帧、落位不生成战斗单位、底边轻点不出售/向下拖动可出售、满席合成与退出清理。之后仅补动态模型跟随拖动的显示，重建Windows并跑最终Player，结果见[QA](QA.md)。本轮新增ShopBenchModels及meta，未改地图、场景、Prefab、Packages或ProjectSettings。

## 2026-10-30：商店和备战席全部取消旋转升星特效

进一步按用户要求删除共用升星绘制中的整段旋转光弧逻辑，商店与备战席均无法播放旋转特效。保留商店固定位置银/金星标闪烁、光晕亮度变化；备战星标全程静态，头像1秒亮起后结束。交易、地图和布局保持。最新构建与实际验证见[QA](QA.md)，预览截图及短片同步更新。

## 2026-10-30：备战星标固定，取消升星瞬间旋转

按用户进一步修订，备战席星标全程静态，包括合成时；备战头像的1秒反馈也取消旋转光弧，只保留亮起和扩散边框。商店预告行为保持。实现由备战调用明确关闭光弧及星标动画，不影响交易模型。最新构建及实机结果见[QA](QA.md)。

## 2026-10-30：备战席升星特效只播放一次

修正二/三星备战棋子升星后一直播放光晕、光弧和闪烁的问题：仅本次合成目标播放1秒，之后恢复静态头像、银/金星级与边框；已有高星材料不播放。使用真实时间，暂停也能结束。商店可升星预告仍持续闪烁，满席直接合成和无成功弹窗保持。4/4地图GPU PlayMode通过，新增断言覆盖二/三星特效启动、暂停1.1秒后结束且星级保留；Windows重建1495931056 bytes、0错误。实际Player结果见[QA](QA.md)。

## 2026-10-30：银金升星反馈，满席直接合成

按最新要求，商店右下预告购买后的最终二星/三星，分别银色/金色；头像周身光晕、轮廓与光弧配固定星标闪烁。绕图标旋转的小星星已移除。备战2/3星使用同色反馈，合成后只强调目标棋子，不再弹中央成功面板或成功文字。满10格可合成时点击直接完成，2星后9格、连锁3星后7格；无法合成/钱不足不扣款。预告与实际购买共用只读合成计划，GDD第7节同步最新人类修订。

完整278 EditMode、4项地图GPU PlayMode通过；此后仅删除绕行小星星，最终Windows1495929844 bytes、0错误，独立Player19项布尔标志全True。已查看最终银/金预告及合成后无弹窗截图，并保存连续实机帧短片。[当前说明与预览](SHOP_MAP_TRIAL.md)，本机EXE入口不变，PR #47更新。保留大地图、开关商店、扁平备战及1920×1080；10基础角色/无星级战斗属性等范围不变。浏览器v12仍是历史展示，无自动合并、ZIP或Releases。

## 2026-10-30：大地图、开关商店与扁平备战席

按最新要求将地图改为屏幕主体（高74.7%），商店默认收起，右上按钮或Tab展开覆盖地图，Esc收起，镜头不随商店开关改变。单个备战卡槽从80压到46虚拟像素（低42.5%），头像/星级/名字横排；拖动棋子自动收起商店，下沿出售距离适配扁平卡槽。卡片样式、地图格局及1920×1080保留。入口与边界见[当前试玩指南](SHOP_MAP_TRIAL.md)，本机EXE路径不变。

4/4地图GPU PlayMode通过，最后仅适配出售距离后重建Windows1495927470 bytes、0错误；独立Player18项布尔标志全True，覆盖开关不重置/不穿透、扁平布局、卡槽底边起拖出售、满席合成、部署和退出。实机收起/展开画面已查看；源代码/截图随PR #47更新。此前完整276/74与浏览器检查为历史结果，不记为本轮重跑；浏览器仍保留v12固定布局，最新v13交互在Unity。仍为10种基础角色，星级不改变战斗属性；无ZIP/Releases或自动合并main。

## 2026-10-30：商店上下布局与泵站回廊试玩

同日镜头补充：中间地图放大1.4倍并按有效路线/守军居中，商店、备战席、1920×1080和地图格局保持。3/3地图交互复测通过，验证所有路线/红门可见、购买不累积缩放、退出恢复视口和FOV；最新Windows1495925555 bytes、0错误，Player16项布尔标志全True、magnification=1.40，实际截图已复核。证据：play-zoom.xml、build-zoom.log、player-zoom.log；下文首版完整276/74结果不记为本次重跑。

商店移至屏幕上方、10格备战席在底部；中央大星标晋升，连锁三星只播最终一次。新增独立 `Assets/_Game/ShopTrials/ShopMap.unity`，招募后可把角色拖到泵站回廊红门部署；准备时支持升级、刷新、锁店和向下出售。满席可确认两星/连锁三星，无法合成不扣钱。入口、操作和边界见[地图试玩说明](SHOP_MAP_TRIAL.md)。

完整276 EditMode、74 GPU PlayMode通过；保留原设计并改1920×1080后，3项地图交互复测通过；Windows重建1495921684 bytes、0错误，独立Player15项标志全部True。浏览器Node7/7、Chrome离线上下布局/满席/出售通过。本机EXE：`D:/游戏开发/YesterdayConvoy-ShopUI/Builds/ShopMap/YesterdayConvoy-Shop.exe`，保留整个目录。当前是10种基础角色的独立测试池，星级未改变战斗属性；原复杂角色保护不放宽，非正式完整商店/羁绊章节。未修改原主场景、地图asset、Prefab、Packages或ProjectSettings。

代码、独立场景、必要meta、源石运行PNG与真实来源记录随功能分支和PR #47交付；任务#48。未测第二台电脑和全新克隆构建，不自动合并main、ZIP或Releases。Unity生成的本地.vscode未提交。

## 2026-10-29：第六批三名六星守军

凛御银灰、圣聆初雪、望的已确认正背面模型及所选S3进入独立试玩。入口：“守军技能测试 · 含六星 → 六星第六批”。当前22名有选定技能，第二/第三批8名仍跳过。[第六批机制、系统连接及未做项](DEFENDER-SKILLS-BATCH6.md)。

基线实时main34ec756，codex/defender-skills-batch6包含未合并第五批#45依赖，不自动合并main。最终完整271 EditMode、71 GPU PlayMode通过，Windows构建及D26/D27/D28/D25/D22/city/ruins七个最终独立Player退出0。99PNG、6清单、meta及来源随源码交付；未改主场景、Prefab、包、设置，无ZIP/Releases。

本地EXE：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-29-六星守军第六批/YesterdayConvoy.exe`；对应源码和校验见同目录BUILD-INFO.txt。原E盘工程未自动切换，Unity体验当前版本需打开本独立工程，或人工合并PR后更新原工程。风雪之眼/棋子/积雪为程序样板，诱导限原路线，费用独立；未包含完整原作部署UI、所有天赋/模组及人类平衡验收。

## 2026-10-29：第五批三名六星守军

Mon3tr、新约能天使、斩业星熊的既有模型与所选S3已接入独立试玩；入口“守军技能测试 · 含六星 → 六星第五批”。当前19名有选定技能，第二/第三批跳过，第六批未实现，剩余11名。[第五批机制、数据流及边界](DEFENDER-SKILLS-BATCH5.md)。

从最新main34ec756创建codex/defender-skills-batch5，吸收未合并#44作为依赖；保留原16名、混合防线及两图。完整263 EditMode/70 GPU通过；最后Mon3tr返回保护修正后8项定向逻辑和1项三人场景通过；Windows最终构建及Player详见QA。本轮没有改主场景、Prefab、包、设置。素材/meta随分支推送、人工审查，不自动合并main，不制作ZIP/Releases。

本地EXE：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-29-六星守军第五批/YesterdayConvoy.exe`，源码提交与验证见同目录BUILD-INFO。原E盘工程不自动切换，Unity体验当前版本需打开本独立工程或由人类合并PR后更新原工程。模型为原生逐帧，外部特效与重构体/投递点为程序样板；不是三人全部天赋/模组/完整召唤与再部署系统。

## 2026-10-28：六星守军第四批可玩

从最新main34ec756建立codex/defender-skills-batch4，接入荒芜拉普兰德、余、塞雷娅、玛恩纳的已确认正背面模型及清单选定S3，新增独立技能试玩。现在共16名守军可测所选技能；第二、第三批按人类要求本轮跳过，剩余14名仍待实现，不删除原候选。完整范围、原文数值和本作适配见[第四批说明](DEFENDER-SKILLS-BATCH4.md)。

入口：主选择页“守军技能测试 · 含六星”→“六星第四批”。守军AI自动用技能，玩家仍拖动怪物进攻，塔露拉主动技能仍手动。新增追猎/恐惧、火墙与灼燃/消弹、治疗减速/法术易伤、蓄力五目标；保留原12人、八人防线、双地图与怪物能力。不改主场景/Prefab/Packages/ProjectSettings，不自动合并main、ZIP或Releases。

最终255 EditMode、69 GPU PlayMode全通过、零跳过。Windows构建1163869074 bytes、0错误；四名新增角色、旧D07/D03/D06与city/ruins共9个最终Player全部退出0，具体见QA。154PNG、8份清单、meta及来源记录随功能分支交付。特效为本作近似表现；未涵盖全角色天赋、模组和完整原作格点范围，仍需人类手感/平衡验收。

本地EXE：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-28-六星守军第四批/YesterdayConvoy.exe`；对应源码与哈希见同目录BUILD-INFO.txt。原工程目录仍未自动切分支，其既存PackageManagerSettings.asset保持原字节；Unity看本轮需打开当前独立工作目录，或人工合并PR后再更新原工程。

## 2026-10-27：#42 / #43 文档冲突已整理

双地图#40已经由人类合入main8dbdd5a；本轮先同步#42，再将其同步记录合入#43。STATUS/QA同时保留新增四人和原八人的功能、测试及试玩路径，旧日期记录按当时状态阅读；当前#43包含12名技能试玩，剩余18名仍待后续。#42/#43继续等待人工审查，Agent没有合并main。

本轮仅接通合并历史和整理两份文档；Assets、Packages、ProjectSettings及其他运行文件与已测试提交7aa26ed逐项一致。原本地EXE继续可用；没有改玩法、素材或重新构建，不把此前240 EditMode/68 GPU记录为本轮重跑。

## 2026-10-27：原8名守军所选技能补齐

完成米格鲁、斑点、玫兰莎、克洛丝、史都华德、炎熔、芙蓉、梓兰的所选技能，并应用到原八人防线和现有双地图；与前批4人共12个独立技能试玩入口。范围、原文/数值、数据流和未做项见[原八人说明](DEFENDER-ORIGINAL-EIGHT-SKILLS.md)。剩余18名尚未实现。

从最新main172dc06建立codex/defender-original-eight-skills，依赖尚未合并的#40/#42。240 EditMode和68项完整GPU PlayMode全部通过、零跳过；最终Windows构建995002061 bytes、0错误，八人独立Player及两图最终Player通过，具体见QA。不改主场景文件/Prefab/包/设置、不自动合并main，不制作ZIP/Releases。

本地试玩交付位置：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-27-原八名守军完整技能/YesterdayConvoy.exe`，对应源码见同目录BUILD-INFO.txt。

## 2026-10-27：#42 同步已合并的双地图历史

PR #40已由人类以压缩方式合入main（8dbdd5a），文件树与原#40最终9314705完全一致。本轮沿用#42功能分支接入main历史，逐文件以#40最终内容作共同依据进行三方核对；清除重复历史导致的冲突，没有丢弃任一方更新。解决后、补本文说明前，完整文件树与#42已测试提交e3e64d4相同；最终只新增STATUS/QA同步说明，代码、配置、图片与meta不变。

本轮仅做文档/历史整合及仓库检查，未重新运行Unity、测试或构建，不把前述228 EditMode/67 GPU结果记为本轮重跑。原八人技能继续由后续#43交付；PR仍待人工审查，Agent未合并main。

## 2026-10-27：守军技能第一批 4 / 22

用户选择22名连同完整技能分批制作；本轮完成卡缇自愈、月见夜攻击转法术、翎羽攻击/攻速强化、安赛尔治疗强化/扩范围与原正背面模型。新增独立守军选择页及4个可玩样板，保留原8人防线、双地图、40怪物。其余18名未接入，六星在后续批次；原8人的完整技能不在本轮。详情、原文来源与本作适配见[本批说明](DEFENDER-SKILLS-BATCH1.md)。

基线main172dc06，新分支codex/defender-skills-batch1依赖PR #40；不合并main。最终228 EditMode与完整67 GPU全部通过；四个独立Player退出0。最终Windows构建990260719 bytes、0错误。技能数值取原作7级，基础数值为试验；安赛尔范围适配为现有圆形距离，不伪称原作格点。新运行素材/meta和源码一并交付，来源/权利记录保留。主场景文件、Prefab、Packages、ProjectSettings未改，无ZIP/Releases。

本地EXE：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-27-守军技能第一批/YesterdayConvoy.exe`，对应提交见同目录BUILD-INFO.txt。

## 2026-10-27 后续交付授权：上传人物显示修正

用户随后明确要求“上传github”，覆盖上一阶段的仅本地限制。已验证的运行修正提交为`4e2c79f`，本轮沿用`codex/tactical-maps-v2`推送并更新PR #40；新增着色器、必要meta、测试与实机截图一并交付。下方“仅本地”记录保留当时执行事实，不再代表当前上传限制。不合并main、不上传EXE/ZIP或更新Releases；本轮仅补交已测试提交和交付说明，没有更改运行代码或重跑Unity。

## 2026-10-27：人物投影、塔露拉左右朝向与战前待机（仅本地）

用户要求本轮只在本地修改，不上传GitHub。继续V3任务分支；本次提交不会推送，PR #40仍保持此前远端版本。原工程main和既存未跟踪设置保持不动。本轮没有改变路线、地形、战斗规则、主场景、Prefab、Packages或ProjectSettings。

两图怪物/守军改为屏幕平行、原图等比例显示，取消世界竖直面和Y×2补偿，解决上方/两侧人物的透视歪斜。新增TacticalActor显示着色器：图像保持屏幕平行，遮挡深度按脚底所在竖直面计算，解决高台从身体中间切开的问题。塔露拉补上左右移动/攻击朝向，暂停出生即朝自己的路线，纵向保留最近横向朝向、施法期间保持朝向；这是镜像朝向，不是新增完整转身/背面动作。

八名守军准备阶段播放已有原作idle；准备显示时间不推进战斗/DP/SP/CD，开始战斗不重置待机相位，开战后随统一模拟时钟暂停/变速。重开与切关重置准备相位。

比例/待机修正后完整66项GPU PlayMode通过；最终深度显示版本5项定向GPU通过。最终Windows构建949,183,473 bytes、0错误、无Shader编译错误；两图最终Player退出0，包含战前待机、七个红门逐一出生截图、混编暂停/技能/胜利/重开。详见QA。本地试玩：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-27-人物比例与待机修正/YesterdayConvoy.exe`，提交见同目录BUILD-INFO.txt。未运行本轮EditMode、第二台电脑或长期性能/平衡测试；没有ZIP/Release或推送。

## 当前：V3迷宫高台、守军朝向与四卡小怪（2026-10-27，PR #40）

人类已确认独立实际几何/动作预演与共享接口范围，继续 `codex/tactical-maps-v2` / PR #40。保留七条固定路线，泵站110格/环庭116格连成高台，约0.72单位高，通道和拐角有明确地形约束。八名守军新增原正背面目标攻击、左右校准、攻击期间朝向锁定；源石虫、猎狗、酸液源石虫与塔露拉同场，四张卡独立拖动、次数/CD/费用，共用24DP。小怪没有主动技能/技力，不继承火雨；酸液破甲按来源结算。原40单怪入口及八人防线保留。

216/216 EditMode、63/63完整GPU PlayMode、后续2项四卡原始鼠标事件/动作回归通过；最终Windows构建0错误。泵站/环庭最终独立Player四卡混编、暂停、正背面、无错误继承技能、真实破甲、0.03×点选施放、胜利、重开、返回全部通过。真实画面与具体测试范围见[QA](QA.md)和[V3说明](art/TACTICAL-MAPS-V3.md)。背面死亡缺失，沿用原正面死亡；其余22名/六星不在本轮。主场景文件/Prefab/包/设置未改，不自动合并main或上传ZIP/Releases。

新版本地EXE：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-27-迷宫高台V3/YesterdayConvoy.exe`；源码提交见同目录BUILD-INFO.txt。原工程仍在main，已有未跟踪设置文件保持，不提交或覆盖。


## 当前：多门 V2 双地图试玩（2026-10-27，功能分支待人工合并）

基线 main `172dc06`，分支 `codex/tactical-maps-v2`。人类已确认多门 V2 美术与精确布局。主选择页新增“泵站回廊 · 4红2蓝”和“金叶环庭 · 3红2蓝”，共7条固定路线、每图两个共享总防御的蓝门。复用原拖动HUD、暂停立即部署、技力/手动技能、胜负重开；红门拖动悬停可看路线。保留原40怪物入口与八人防线。旧三图的6份预览/设施场景和切图/底部诊断按钮退役，特殊能力保留在私有中性回归场景。

三张地图纹理与meta随源码交付；两图使用真实几何层级，保持正向俯角，实机修复地面共面条纹、设备挡人及树冠透明变体问题。主场景文件、Prefab、Packages、ProjectSettings未修改。213 EditMode、完整61 GPU PlayMode、视觉修正后定向2 GPU PlayMode通过；最终Windows构建0错误，两图独立Player的多门拖放/暂停/交战/手动技能/胜利/重开/返回通过。实际证据、限制与本地EXE见[QA](QA.md)本轮及[美术/数据连接说明](art/TACTICAL-MAPS-V2.md)。

原工程目录仍在main，本轮不自动合并或切换正在使用的原工程；既存未跟踪 `ProjectSettings/PackageManagerSettings.asset` 保留且不提交。Unity看新图需打开本轮独立工作目录，或由人类合并PR后再更新原工程。不创建ZIP/Releases。


## 当前：周末 PR 兼容整合（2026-10-27，PR #17 待人工合并）

以最新 main `cbe321b`（已合并 PR #27）为基线，在原 `codex/defender-mixed-map` / PR #17 汇总 PR #14 的九种透明卡面及制作工具、PR #16 的30名守军清单/22名项目外预览记录，以及 PR #17 的八人防线。main、#14、#16 的完整提交历史均保留，没有整文件选一边覆盖。剩余22名守军仍待人类看稿，未导入Unity；商店、羁绊及8人完整技能仍待做。

交叉兼容：独立守军攻击/群攻进入既有统一伤害流程，继续触发怪物护盾、法抗、复活和死亡能力；每人独立生命、护甲、阻挡、攻击范围、医疗与动作前摇保留。神经眩晕/枷锁/冻结、冰环与凝视减速、嘲讽重选继续生效。留声机按每个守军自身最大生命计算伤害和治疗，血条显示各自上限；怪物治疗/冰环表现与8人模型并存。旧位置配置兼容转换时保留法术伤害类型。不改主场景、已有Prefab、Packages、ProjectSettings或确认的玩法。

PR #15、#19、#21、#23、#25 的分支提交都已包含在 #27 最终提交 `7ec2860` 中，且该提交的文件树与 main 完全一致，故关闭重复入口并保留分支/历史。#14、#16 的新增内容由 #17 接续交付；不再次把旧分支合入 main。最新运行源码 `16315a8`，核心战斗209/209 EditMode、最终59/59 GPU PlayMode通过、零跳过；另修复活动试验场景卸载访问已销毁红蓝门、误改新相机的风险，并隐藏正式守军的诊断标签。本机Windows构建0错误。独立Player结果、构建路径及未测项见[QA](QA.md)本轮。**Agent没有合并main；原工程仍保持原版本及既存未跟踪设置文件。**

## 当前：角色卡面统一为干净立绘（2026-10-25）

用户反馈M09/M10仍显示带文字的整张预览海报，要求与M11雪怪狙击手一致。M02至M10现在复用各自待机图集首帧，按透明边界取角色区域，选择页及底部卡牌一起生效；M11以后既有透明立绘保留。无新增/修改PNG或meta，无战斗参数变化。3/3选择页GPU场景通过，Windows构建0错误，选择页、M09、M10三个实机入口全部退出0，原动作/部署/胜负/清理通过。详见QA及[修正画面](monsters/previews/selection-clean-portraits.png)。课堂本地启动脚本另外修复了中文文件名编码错误，改用ASCII导览入口；不影响游戏规则。

## 当前：M20爱国者双阶段（2026-10-25）

M20接行军阻挡四连击、60秒复起、15秒保护、毁灭原动作/献祭/最远高台投枪及不叠加统御，M15/M16可接其命令。198 Edit、56完整GPU Play及最后定向2项通过；默认与机动Windows预设实际通过，完整入口复核见[M20说明](monsters/M20-PATRIOT-EFFECTS.md)。本批已有模型自身效果表已更新，正式阵容/商店/升星/羁绊不包含，银狼暂缓。

## 当前：M18盾卫掩护（2026-10-25）

M18新增射程内高仇恨转火，保留阻挡优先和同级旧目标，死亡恢复。186 Edit、54完整GPU Play通过；独立Windows真实盾卫承伤/战士保血、暂停重开及原完整M18战斗流程均退出0。详见[M18说明](monsters/M18-SHIELD-TAUNT.md)。M20继续。

## 当前：M16命令双目标（2026-10-25）

M16真实命令期间一轮普攻至多两名不同可选目标，来源消失恢复单目标，多指挥不增加第三人。181 Edit/53完整GPU Play通过，独立Sniper和原完整M16 Windows实机通过；双弹道真实命中、一次攻击计数和暂停重开成立。详见[M16说明](monsters/M16-ORDER-SNIPER.md)。M18/M20继续。

## 当前：M15命令移速（2026-10-25）

M15收到真实战术命令时移速固定+0.3，0.8到1.1，多来源只生效一次、指挥离场恢复。177 Edit/52完整GPU Play通过，实际场景/Windows测得半秒0.4到0.55；完整M15入口正常胜负清理。详见[M15说明](monsters/M15-ORDER-RUNNER.md)。M16/M18/M20继续。

## 当前：M17同场战术命令（2026-10-25）

新增受限游击队独立同场试验，6只基础角色读取自己的原卡/参数/造型；M17每名给全场攻击+10%/本作护甲+1、可叠加，死亡/突破即时移除。173 Edit、51完整GPU Play通过，实际三造型/两传令兵自然被守军击倒后命令归零、暂停重开与原M17入口实机通过。最终三套Windows一致构建。详见[M17说明](monsters/M17-TACTICAL-COMMAND.md)。M15移速/M16双目标/M18嘲讽及爱国者仍继续，未冒称正式商店或全角色混编。

## 当前：M19祭坛强化原动作（2026-10-25）

实际祭坛激活后的强化待机/行走/攻击/死亡四段原动作补齐，强化收势完整1.6333秒，无祭坛完整入口保持普通造型。GPU定向1/1、完整50/50 Play通过，设施及完整M19 Windows Player退出0；强化死亡由真实受击GPU配置验证，不冒称设施Player自然死亡。详见[M19强化动作](monsters/M19-ALTAR-ART.md)。继续传令兵/盾卫及爱国者缺项。

## 当前：M38一次性枷锁（2026-10-25）

M38接3格20秒一次枷锁、每秒35%法术伤害、实际停止守军攻击/阻挡，死亡/沉默/眩晕/支柱中断并不再重施。原三段动作、程序锁链和独立工业试验控制按钮可玩。165 Edit/49完整GPU Play通过，三条Windows Player自然/沉默/完整入口均退出0，20次350与中断3次52.5实扣血记录成立。详见[M38说明](monsters/M38-SHACKLER-EFFECTS.md)。M35/M37无个人技能已核验，继续M15–M20游击队缺项，银狼暂缓。

## 当前：M36首言者神经附伤与液泡（2026-10-25）

M36修正物理普攻并接40%神经附伤，10秒首次、5秒保护施放、结束后20秒冷却的液泡，3秒延迟后五次十字范围最少积累目标重选。原三段动作与可见程序液泡已实机复核；155 Edit/48完整GPU Play通过，最终Windows Player命中3名守军/5次神经爆发并完成正常胜负清理，退出0。详见[首言者交付](monsters/M36-FIRST-SPEAKER-EFFECTS.md)。M35/M37无个人技能，分别实机核验并保存；M38继续，银狼暂缓。

## 当前：M34钵海收割者待命与临战（2026-10-25）

M34接入初始30秒自缚、受伤原动作苏醒、6倍临战移动、4%最大生命自耗、20%神经光环和10%近战神经附伤。148 Edit、47完整GPU Play、最终M34场景1/1通过。独立设施自然受击唤醒/神经爆发，完整入口按实际低伤守军顺序唤醒并合法部署三只；自耗持续闪红已修正。详见[M34说明](monsters/M34-HARVESTER-EFFECTS.md)。主场景/共享Prefab/包设置未改，原图集/meta保留，继续其他已有模型角色。

## 当前：M33受伤反击与神经损伤（2026-10-25）

M33保持无普攻，接入严格15%失血节点的半径2反击、法术伤害/神经损伤、满值真实伤害和10秒眩晕，治疗/跨节点/致命伤/控制边界已验证。136 Edit、46完整GPU Play通过，最后迷彩范围判定的场景1/1通过；两条Windows实机均退出0。独立试玩自然5次刺伤/1次神经爆发，无伤害注入。来源、动作缺项、缩放与交接见[M33记录](monsters/M33-CREEPER-NEURAL-EFFECTS.md)。继续M34等，银狼暂缓。

## 当前：M32蔓德拉双阶段与石盾（2026-10-25）

M32接入石盾/破盾恢复、首次5秒重生、第二阶段悬浮与范围伤害、凝视减攻速/续锁封地、支柱5秒预警倒塌。127 Edit、45完整GPU Play通过；设施Player和完整入口M32均退出0，暂停/重开清理正常。来源、实际冷却/缩放与未完细节见[M32交付](monsters/M32-MANDRAGORA-EFFECTS.md)。原图集/meta保留，主场景/Prefab/Packages/ProjectSettings未改。M33等继续，银狼暂缓。

## 当前：M31喷火、灼燃与死亡连锁（2026-10-25）

M31深池焚毁者接入独立喷火、已有9段原动作、被阻挡时物理普攻、灼燃、致命1血保护与死亡爆炸、同类连锁和破碎支柱倒塌。114 Edit、44完整GPU Play通过；完整入口保持守军无阻挡后的37角色回归1/1通过。独立设施Player自然三连爆/倒柱/灼燃，完整入口M31部署交战突破清理均退出0。素材与必要meta随源码保留，主场景/Prefab/Packages/ProjectSettings未改。来源、实际参数与限制见[M31交付记录](monsters/M31-FLAMERAZER-EFFECTS.md)，[PR27](https://github.com/Peanora/YesterdayConvoy/pull/27)供审查。M32等仍待做，不声称全部完成。

## 当前：M29方阵、M30余烬与重生（2026-10-25）

M29暂停前改动完成实机后独立保存为3abac87，PR #21已更新。后续 `codex/monster-deep-pool-effects` 从最新main建立、集成已提交设施与角色依赖，补齐M30一秒转化保护、5次受击的隐匿余烬、10秒后原动作重生、反隐清除与燃烧芦苇条件灼燃，原图集/meta未替换；并纠正上一批误加的M30自动点火，改由地图配置起火点。104 Edit、43完整GPU Play通过，重开预置火焰的定向场景1/1通过。两条M30设施Player路径均退出0，完整入口M29/M30亦通过。详见[M30机制、来源、实际边界和截图](monsters/M30-FLAMECHASER-EFFECTS.md)。M31/M32等仍未完成，不冒称全角色完成。

## 当前：已确认三地图接入设施效果（2026-10-24）

用户确认工业转运站、雪原中继站、芦苇水道后，独立 `codex/map-facility-effects` 分支制作三张设施战斗试玩：祭坛双方真伤/M19免疫与法术化、M14封地、留声机争夺/攻击/治疗与泥岩接管、M26物理普攻和控制区优先索敌、M30靠近点燃芦苇与燃烧/蔓延/灭火。95 Edit、41 GPU Play全通过；独立Windows实际触发与截图交付记录见[设施说明](maps/FACILITY-EFFECTS.md)。原InitialDemo/Prefab/Packages/ProjectSettings未改，守军仍是几何测试靶，尚非正式关卡。旧分支未提交M29原样保留；其余未完成角色继续按表，不声称全角色完成。

## 当前：已有模型角色效果继续补齐（2026-10-24）

续作PR #21已逐只推送M14冰环/首次复起、M21–M23自然回血、M24三目标法术吸血；M25三目标自动治疗已完成本机验证。最新83 Edit、38完整GPU Play全过/零跳过，Windows0错误、M25实际Player退出0，治疗232且不攻击守军，已查看治疗HUD。详细操作、独立参数、模型条件验证和未完成项见下方链接；其他角色继续逐项制作，不声称全角色完成。

用户要求补齐全部已有模型角色的未完效果，银狼暂缓。霍利屹在PR19基础新建codex/monster-existing-effects，[任务#20](https://github.com/Peanora/YesterdayConvoy/issues/20)。先补M14四章霜星：8.5秒冰环150%法术伤害/攻速减半8秒、5秒首次复起与复起后攻击+50%，启用已有Skill_1原动作，所有状态共用模拟时钟。79 Edit、35 GPU Play全通过/零跳过，Windows0错误，实际M14 Player退出0且自然冰环/复起与完整流程全部True。封地和其余角色效果仍待后续；不冒称全角色完成。[逐项进度、参数、失败修正和证据](monsters/EXISTING-MODEL-EFFECTS.md)。未改主场景/Prefab/Packages/ProjectSettings或原PNG/meta，无ZIP/Releases/自动合并。以下为历史。

## 当前：M11/M12/M13自身效果补齐（2026-10-24）

用户明确银狼先不做，继续补已有角色效果。霍利屹基于PR15/3847094独立建立codex/monster-snow-effects：[任务#18](https://github.com/Peanora/YesterdayConvoy/issues/18)、[PR#19](https://github.com/Peanora/YesterdayConvoy/pull/19)。M11冻结命中150%攻击、M13为250%，再扣护甲；M12每第三次普通攻击命中施10秒寒冷，重复寒冷冻结。默认关闭字段保持其他角色；原帧/meta不变，未改场景/Prefab/Packages/ProjectSettings。M12守军生命140→400仅为正常部署可展示叠冻的试验参数。

三只逐项验证提交并推送，运行源码bf44797；最终Edit77/77、GPU Play34/34零跳过，Windows846214302字节/0错误，10组独立Player全通过。M11/M13冻结演示是明确状态靶场，普通关不注入；M12为真实攻击叠冻，不宣称多卡混编或雪怪羁绊已做。[操作、来源、证据与限制](monsters/SNOW-EFFECTS.md)。.vscode保留未提交；main和PR15原作者分支不改，无ZIP/Releases/自动合并。M14及其他首领、治疗、召唤等特殊能力待续；银狼继续暂缓。以下为历史。

## 当前：18位新怪接入，40个可玩样板，银狼暂缓（2026-10-22）

按用户确认继续PR #15，在独立功能目录接入M21–M38：18张卡面、119段10,519帧、312 PNG/26清单及meta随源码交付，新增72份独立配置。正常选择页为40可玩/1待做（银狼），进入后拖卡至红门部署。M25梅菲斯特/M33囊海爬行者为不普攻样板，仍受伤/阻挡/穿门；治疗、神经损伤和首领阶段另做，额外48段仅保留。[范围/逐项来源](art/M21-M38-INTEGRATION.md)。

运行源码`6608c96139dbe544e06e56ab327fe87dea8f0b08`：Unity40份单位/入口校验、72/72 EditMode、32/32 GPU PlayMode、文案修正后3/3菜单Play通过，零跳过。最终Windows构建846218362字节、0错误；18只独立Player及最终6组回归共24进程全部通过。不普攻的attacked=False为预期，独立policy=True；原失败/修正及覆盖时间差见[QA](QA.md)。312PNG/26清单Git跟踪与最终构建哈希匹配。

本地EXE：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-22-M21-M38-6608c96/YesterdayConvoy.exe`；902文件哈希核对通过。Unity需打开本功能目录`C:/Users/31016/.codex/worktrees/m11-m20-art/昨日圆车`的InitialDemo。原`E:/珍贵资料/昨日圆车`仍main，未改其未跟踪设置；[PR #15](https://github.com/Peanora/YesterdayConvoy/pull/15)待人工审查合并，不自动合并。无ZIP/Releases，未做第二机/完整真人/长时性能验收。以下为历史。

## 当前：M11–M20已确认美术接入22个单怪样板（2026-10-22）

用户确认十只项目外预览后，基于实时main `6be1300`建立`codex/m11-m20-art-integration`。新增雪怪狙击手/术师/凿冰人、霜星、游击队战士/狙击手/传令兵/盾卫/萨卡兹战士、爱国者的40份独立配置；正常选择页成为22可玩/19待制作。10张透明卡面、55段/5451帧图集及meta随源码提交，其中40段基础动作实际参与交战，额外15段只保留素材，未实现首领阶段、光环或主动技能。[接入/来源与限制](art/M11-M20-INTEGRATION.md)。

运行源码提交`b74265ddb92342ee953091370262998a2d225a41`：Unity导入与22份单位校验、69/69 Edit、32/32 GPU Play通过、零跳过；菜单长名字号调整后补跑3/3入口Play。Windows最终构建539842988字节、0错误；十只独立Player全通过，最终构建补跑长名M13/M19及四组旧Player回归，共16组均退出0、输出检查全True。新增212 PNG/14清单全部跟踪、哈希匹配构建，最大单PNG约2MB；静态检查1689文件通过。真实完整HUD/菜单截图已查看，范围与环境失败重试见QA。

本地EXE：`E:/珍贵资料/昨日圆车_本地试玩/2026-10-22-M11-M20-b74265d/YesterdayConvoy.exe`，交付副本564文件SHA256逐一匹配构建；也可在本功能工作目录打开InitialDemo并Play。原工程仍在main，既存未跟踪PackageManagerSettings.asset保留；本功能待PR人工合并，不能把原main称为已更新。未改主场景/Prefab/Packages/ProjectSettings、未制作ZIP/Releases；未做真人完整键鼠通关、第二机或长时性能验收。以下为历史状态。

## 当前：已确认的统一卡面接入（2026-10-22）

用户确认项目外V1，基于main6be1300创建codex/unified-card-portraits。M02～M10的九张验稿海报卡面改为干净透明角色图，统一轮廓裁切 / 比例 / 留白；打包工具复用相同规则，运行清单portrait哈希同步。维维美 / 塔露拉 / 源石虫、全部战斗图集、逻辑、场景、Prefab、配置参数与meta保持。没有AI重绘；来源与真实权利记录保留。

最终运行提交a39798d：透明度 / 轮廓 / 4px压缩对齐 / 全清单哈希 / 重复生成幂等检查通过；Unity场景及12配置校验、Windows构建359865248字节 / 0错误。五组旧Player回归与M02/M08/M09可见窗口三组共8组全退出0，所有输出检查True；21张真实1280×720截图中已查看菜单和三种宽高比的部署卡，卡面无验稿文字且角色比例正常，最终日志无纹理压缩失败或缺包。未重跑Edit / Play套件、未完整人工通关 / 第二机，队友原始帧全量重打包未执行；详见QA。后续仅文档记录，不更新ZIP / Releases、不自动合并main。

## 素材上传持续规则补充（2026-10-22，仅文档）

用户追加“以后素材都直接上传”：圣经0.3、CONTRIBUTING与协作指南现明确为三位成员持续执行规则；后续游戏素材和必要meta验证后随源码提交 / 推送功能分支 / PR，不另问上传许可、不默认另传本地包，检查仓库与本机忽略规则。两处现用本地AGENTS同步，仍不入Git；美术先预览后接入、来源记录、人工合并及仅本地EXE保持。本轮仅文档和本地指令修订，无运行逻辑或素材变化，未重跑Unity / 测试 / 构建；差异和仓库静态检查通过后提交，沿用下方原素材交付的真实构建记录。

## 当前：补齐塔露拉与源石虫运行素材交付（2026-10-22）

基于最新main b3455c6，用户明确要求所有运行素材上传。M02～M10已随PR #12入库，本轮补齐塔露拉 / 源石虫21 PNG、2清单及25个原meta，不修改美术、动画、场景、配置或玩法；解除对应历史忽略，更新共享交付规则与历史安装说明。来源和原作许可未确认状态保留，[审计](art/MONSTER-RUNTIME-DELIVERY.md)。

验证提交8be0d18：同机干净Git克隆、无Library或额外素材安装，Unity首次导入 / 场景及12份配置校验通过；Windows构建360329251字节、0错误。14组独立Player全部退出0、所有输出检查True，含九只怪物及塔露拉 / 源石虫、选择 / 原交战 / 交互；Git内77 PNG与11清单共88文件逐一与构建SHA256一致。跟踪文件无导入改动，静态检查1141文件通过。未重跑EditMode / PlayMode、未人工完整通关或第二台电脑验收；验证记录后续为纯文档更新。不上传ZIP / Releases，不自动合并main。

## 当前：九只角色运行素材随源码交付（2026-10-22）

[完整交付PR #12](https://github.com/Peanora/YesterdayConvoy/pull/12) 包含PR #11代码与M02～M10共56 PNG/9清单/75原有meta，同步main的PR #10。仅解除MonsterCombatArt目录两条忽略规则，其他原作预览仍排除；未改场景/Prefab/Packages/ProjectSettings。按用户明确“直接上传，我们是学生作业用”请求提交，未收到权利人授权依据，不标记为已获公开再分发许可。[来源/忽略审计/接收与未交接文件](art/MONSTER-RUNTIME-DELIVERY.md)。以下“本地/缺包”段落为历史状态。

同机干净克隆11444fa首次导入构建0错误，69 Edit通过、26 GPU Play通过/0失败/6项范围外原作包跳过；九只独立Player与四组旧流程全通过，56图片在构建中均与Git清单哈希一致。队友拉取本PR分支无需再装CombatPackages即可运行九只；第二台真实电脑与人类验收尚未执行，不以本机复现代替接收者签收。无ZIP/Releases/自动合并；PR #11代码已包含在#12中，集成时避免重复。

## 当前：M02～M10单怪接入（2026-10-22，待PR人工审查）

霍利屹按当前用户授权先M08，再逐只接入M02/M03/M07/M10/M04/M05/M06/M09，每项独立验证、提交和推送。[任务#8](https://github.com/Peanora/YesterdayConvoy/issues/8)，[首批PR#9（人类已合入）](https://github.com/Peanora/YesterdayConvoy/pull/9) / [后续PR#11](https://github.com/Peanora/YesterdayConvoy/pull/11)，[操作/配置/来源/限制](monsters/M02-M10-combat.md)。正常选择页可进入本机已装媒体的九个新单怪测试；各自参数、卡面、原版待机/移动/攻击/死亡，支持暂停部署/倍速、击杀续行、穿门与重开。术师按法抗结算，酸液命中削甲，高能/冰爆有真实死亡范围伤害，寒冷再叠冻结并停止攻击。

原作媒体仅本地，缺包不开放这些入口；未改主场景/Prefab/Packages/ProjectSettings。当前本机M01缺原作包，仍保持待制作；不将另一成员的工作覆盖或视为本轮完成。A为当前用户造型确认，B为本轮单怪接入/自动验证、仍待主导者审阅集成，C商店/升星/羁绊/混编未做。没有ZIP/Releases或自动合并。最终验证见QA；以下为历史。

## 交付规范更新（2026-10-22，仅文档）

用户要求将配套素材与可玩交付标准写入[圣经第 0.3 节](GDD.md#03-可玩功能交付标准已定2026-10-22)：交齐代码、运行素材、获取 / 安装说明和验证记录，并区分作者本机可玩与接收端验收。同步 CONTRIBUTING 与协作指南，明确默认本地构建 EXE、不自动 ZIP / Releases；纯文档修改不重建。本轮不修改代码、场景或资源，不表示 M02/M03/M07/M08/M10 素材已送达；接收端仍待配套包与实际验收。验证为文档差异、链接及仓库静态检查；未运行 Unity、游戏测试或构建。

## 当前：源石虫第三个单怪测试（2026-10-21）

用户确认源石虫工程外V1美术及共享接口范围后，从已合并PR #4的最新main70b9078创建codex/originium-slug-test。新增独立Resources测试配置：12 DP、单次1 DP、3次部署、1秒CD，源石虫近战、无主动技能，克洛丝仍高台阻挡0；数值均为试玩试验。源石虫原版380帧本地图集，死亡完整播放，最后死亡的显示尾段不推进已结束的逻辑战斗。菜单成为3个可玩/38个待制作（本机有包时）。无包的公开克隆继续显示待制作，不用假技能或其他角色图代替。

[资源、配置与队友安装](art/ORIGINIUM-SLUG-INTEGRATION.md)。64 Edit/25 GPU Play全部通过、零跳过；Windows构建0错误，源石虫及四组旧Player回归全部通过，实际D3D12完整HUD已查看，详见QA本轮记录。未改主场景、Prefab、Packages、ProjectSettings、原维维美和塔露拉试验参数；未做商店/羁绊/混合多卡，不更新ZIP/Releases。原目录六项既存修改保持隔离。

## 当前：启动选择单怪测试（2026-10-21）

正常启动显示“选择测试怪物”：左侧维维美/塔露拉两个可玩样板，右侧39个可搜索的待制作候选。测试中和结算页可返回，清理角色、弹道、技能、拖动与资源；重新进入不继承上一场状态。入口复用已批准资源/字体，不改主场景、Prefab、战斗规则或包。支持后续通过独立Resources/MonsterTests配置注册已完成单怪样板，说明见[MONSTER_TESTS](MONSTER_TESTS.md)。

用户明确确认范围并授权在codex/talulah-fire-rain / PR #4续作；61 Edit/21 GPU Play零跳过、Windows构建和四组Player回归通过；默认D3D12正常窗口完整截图已查看，失败的隐藏窗口截图不计成功。未完成的候选不等于已接入怪物，第三只真实配置注册与完整人工通关待验，详见QA。本轮不更新ZIP/Releases，原目录既存修改继续隔离。以下为历史。

## 当前：已确认火雨预览接入游戏（2026-10-21）

用户确认项目外火雨预览后，加入从左向右的六排更粗火浪、32帧火焰/25帧碎焰、余烬与加色光晕，配合暖色压暗、开场轻闪和衰减震屏。`FireRainView`与视觉专用`FireRainScreenEffect`读取原模拟时钟，后者只偏移最终画面，HUD不跟随，相机/逻辑Transform不动。六秒技能/六波伤害、SP、暂停/移动锁、人物、地图及维维美保持。[接入/来源与限制](art/FIRE-RAIN-INTEGRATION-2026-10-21.md)。

本机61 Edit/18 GPU Play全部通过、零跳过，Windows构建及塔露拉/维维美/交互Player回归通过；实际Player取证覆盖完整六秒火雨，见QA。新增碎焰为明确CC0，可随源码提交；原版人物媒体及实机视频仍只存本地。未更新ZIP/Releases，未自动合并main；最新本地EXE仍在本功能工作目录Builds/Windows/YesterdayConvoy.exe。原目录六项既存修改不动；以下为历史。

## 当前：已确认塔露拉原版动作在本地接入（2026-10-21）

用户确认项目外V4原版模型预览符合预期，已在codex/talulah-fire-rain接入：原版待机、行走、攻击、施法以及卡面/拖动预览，采用762帧透明图集，不新增Spine运行时或Unity包。行走读取路程，其他动作读取模拟时钟，暂停冻结；普攻/六秒施法作显示时间映射，战斗规则、移动锁、地图和原维维美不变。当前火雨仍为既有CC0近似效果，克洛丝仍是原漫画资源。[资源/接入/安装说明](art/TALULAH-ORIGINAL-INTEGRATION.md)。

本机15个媒体文件在Assets/StreamingAssets/TalulahOriginal，被Git忽略，不向公共仓库自动上传。源码会保留缺包回退与明确日志，其他成员克隆后需另行安装可合法使用的本地资源。61 Edit、16 GPU Play（0跳过）、Windows构建及三组Player回归和动作取证通过，范围见QA；人类最终节奏、第二机与长期性能未验。不更新ZIP/Releases，最新本地EXE在本功能工作目录Builds/Windows/YesterdayConvoy.exe，原目录六项既存修改不动。以下为历史状态。

## 当前：美术风格定案；塔露拉预览未通过（2026-10-21）

用户原文已写入[GDD第9.0节](GDD.md)：精致二次元与暗黑工业幻想，覆盖旧漫画大头的全游戏默认方向。塔露拉要求与原版几乎一样，并有流畅自然的动作；2026-10-20项目外概念图/12帧步行草稿未通过，不导入、不作为已批准样板。此前工程样板的代码测试通过不表示人类认可其造型和动作。

先在项目外核对完整参考并提供造型与短动作预览，人类明确确认后才接入；当前仅更新设计/状态/美术规范与文档核对记录，未修改Assets、代码、场景、Prefab、配置或包。未生成新美术、未运行Unity/构建，不更新ZIP或发布。原目录六项既存修改继续隔离；文档在codex/talulah-fire-rain / PR #4供人工审查。以下为历史实现记录。

## 当前：塔露拉按三段视频修订；ZIP改为明确要求才更新（2026-10-20）

继续codex/talulah-fire-rain / PR #4：新版偏分银灰发、冷灰眼、小黑龙角、无呆毛/猫嘴，卡面和战斗同一造型。使用13张归一化部件（独立裙片备用，实际不叠画）、塔露拉专用连续双骨腿部/手臂动作与披风跟随；替代旧8帧行走和两姿势挥剑。普攻有蓄势→挥击→收势，火雨有举剑抬手/手部火焰→维持→收势。没有转身动画，没有安装Unity/Spine插件；靴子和小腿仍同图，非商业级完整骨骼绑定。

按视频改为六排横贯战场的48条火流、残焰/暖光与真实命中特效。实际下载并采用Soluna Software两张明确CC0的32帧火焰/16帧命中图，来源、被排除的资源和实际生成记录见[修订记录](art/TALULAH-VIDEO-REVISION-2026-10-20.md)。地图/相机/路线及射程/伤害/攻击间隔/SP/根节点移动锁均保留，原维维美不变。配置只保存资源引用，DemoSpriteVisual调用TalulahRig，FireRainView/EngagementView只表现，伤害仍由原模型结算。

61/61 EditMode、16/16 GPU PlayMode通过，0跳过；新增连续步态/支撑与摆腿/武器衔接、实际关节和火流暂停验证。独立Windows构建及Player三组回归、真实动作预览见QA。完整人工键鼠试玩、不同路径朝向的自然程度、第二机与低配/长时性能待验；不能把固定视角分层动作称为全方向完整动画。

用户最新约定已同步本地AGENTS、CONTRIBUTING和COLLABORATION：未明确要求时不创建、更新或上传ZIP/Releases。本轮只更新源码/资源/验证与本地测试EXE，不更新旧ZIP。原目录Builds/TalulahTrial-6028b33.zip仍为旧源码6028b33，不能作为本轮最新版；本轮实际EXE在功能分支工作目录Builds/Windows/YesterdayConvoy.exe。原目录六项既存修改继续隔离，源代码经PR人工合入。


## 当前：塔露拉漫画美术与全屏火雨试验（2026-10-20）

已提交源码6028b33并推送[PR #4](https://github.com/Peanora/YesterdayConvoy/pull/4)，GitHub repository-checks成功。原目录Builds/TalulahTrial-6028b33.zip已交付（85789690字节/约81.8MiB）；同名解压目录Game/YesterdayConvoy.exe可直接运行。包内SOURCE.txt绑定6028b33，264个文件SHA256核对通过；解压后的真实Player再次通过塔露拉13项、维维美交战13项/交互8项，均退出0。当前main仍0dec185，待人工审查合入后再统一发布Releases。

本轮一个闭环：切换塔露拉→拖红门部署→满技力点角色/技能→六波全图火雨→击杀继续走→胜负/重开。原维维美关保留，正常启动默认仍为维维美；点击底部左侧“切换：塔露拉火雨试验”进入。三名克洛丝站在原地图高台；地图、镜头、路线不改。塔露拉招募费5仅保存为数据，当前无商店。火雨技能与准备阶段专属“整合运动领袖”分开，本轮不实现后者。

实际生成两张透明PNG，含卡面和12格动作图；八帧行走、站立/挥剑两姿势普攻、两姿势循环施法，不含转身。试验SP8/12、1每秒，手动发动、不耗DP、6秒6波，每波攻击48/全体守军，护甲按既有公式扣除；施法根节点锁定，目标全死仍播完，暂停冻结，结束恢复回SP与移动。DP12/部署2/一次/守方生命1，塔露拉生命180、守军各210均为试验值。

配置快照经ManualBattle持有，EngagementCombat按守军ID结算，DemoSpriteVisual只播姿势；EngagementView显示真实攻击，FireRainView绘制装饰火焰/预警，不额外扣血。TalulahTrial切换时清理旧角色、弹道、SP与UI；原场景只增加一个配置引用。新增资产准备工具重复执行保留已调数值。

60/60 EditMode、15/15 GPU PlayMode，0跳过；Windows构建0错误，Player塔露拉13项、维维美交战13项、交互8项全部True/退出0。图像Alpha/Unity切图/脚底配置已核实；[实际Player相机火雨图](art/previews/talulah-fire-rain-camera.png)不含IMGUI HUD，不当作完整屏幕截图。未做完整人工键鼠试玩、第二台电脑离线、长期性能；AI步态局部比例与两姿势施法流畅度仍待用户反馈。来源见[美术记录](art/GENERATION-TALULAH-2026-10-20.md)，详细验证见QA。

源码位于codex/talulah-fire-rain功能分支，按协作流程提交PR，未经人工审查不自动合并。Windows包供本地审阅，集成后由主导者统一发布Releases；本轮不把feature包替换成公开“最新版”。原目录既存六项修改保持隔离，不提交。任务[#3](https://github.com/Peanora/YesterdayConvoy/issues/3)。


## 当前：羁绊方案登记与文档冲突整理（2026-10-20）

后续内容设计以[羁绊与五费专属方案v0.4](proposals/SYNERGIES-v0.4.md)及[GDD第7节](GDD.md)为准：九条普通羁绊围绕培养、协同、转化和连锁；五费专属作用于准备运营或角色联动。银狼保留升星接入与补丁，并在三星五费后接管本局，包含加队伍经验、加队伍等级；具体增量、是否突破10级等仍待确定。方案已登记，不代表这些玩法、商店或新角色已实现，现有单卡Demo和试玩包不变。

本轮按用户要求，将main已合入的协作规范与设计分支记录并存，整理本文件和QA顶部同位置插入产生的冲突。使用独立工作目录，原工程六项未提交内容保留；不把其他会话的原目录修改混入提交。下方协作规范与历次设计记录均保留，旧候选方案按其历史状态阅读。实际检查范围见[QA](QA.md)。

## 当前：三名开发者的 Codex 协作规范（2026-10-20）

本地AGENTS整合任务前Git/架构检查、模块边界、共享文件修改确认、唯一写入者和冲突保护。新增根目录[CONTRIBUTING](../CONTRIBUTING.md)，集中Git/PR步骤，并为每人本地AGENTS提供读取共享规则的引导；原协作指南改为引用，历史模板增加现行入口。用户进一步明确：所有新功能由Agent自动检查Git、同步最新main、创建独立feature分支，完成验证后自动提交、推送并创建PR；发现既存未提交修改或冲突必须先报告，不得覆盖。人工审查合并main，Agent不得自动合并或绕过保护。本次只改文档；用户随后授权推送，使用基于最新main的独立分支提交并创建PR，不合并或发布试玩包；游戏不变。检查范围见QA本节。

## 当前：纠正为方舟敌方怪物（2026-10-20）

用户澄清：常规进攻招募采用明日方舟敌方怪物，维什戴尔/维维美为特例；防守方仍是干员。v0.2六名干员方案因助手误读撤回，GDD F12与本地AGENTS同步纠正。[v0.3敌方怪物提案](proposals/ROSTER-ENEMIES-v0.3.md)候选为源石虫/猎狗/士兵/弩手/术师/重装防御者，具体名单费用及羁绊仍待用户修改。仅文档修正，不更改当前游戏或重发试玩包；以下v0.2为已作废的误读记录。

## 当前：改用明日方舟角色设计（2026-10-20）

此段已作废：助手将用户“怪物”误读为干员，并提交v0.2六名干员建议；用户未确认该名单，现已撤回。具体以顶部澄清与v0.3为准，无程序或素材曾按该错误方案改动。

## 当前：首批怪物与羁绊提案（2026-10-20）

新增[首批6怪/2羁绊草案](proposals/ROSTER-v0.1.md)，供用户逐项修改，所有暂名/技能/数值/羁绊均未确认、未实现，不覆盖GDD。三只1费适配1—3级商店限制，后续二/三费仍从4级解锁；设计比较追星、掩护推进与技力循环。现有单只维维美关、素材和构建不变。纸面可达性/费用检查记录见QA，不作为实测平衡或创新性结论。

## 当前：三人协作准备（2026-10-20）

已向霍利屹shigaharuki17、宋方壹1164571767发送GitHub写入权限邀请，已核实1164571767接受并为write，接受前不把其他邀请记作已加入。新增[协作指南](COLLABORATION.md)、CODEOWNERS/PR与任务/问题模板及repository-checks工作流，沿用现有Force Text/Visible Meta Files、Unity6000.6.5f1；不改玩法或Unity资源。每人功能分支，经PR由Peanora集成；同一场景/Prefab唯一写入者。自动检查仅为Git/Unity元数据静态检查，不编译Unity。本地检查及缺.meta/重复GUID负例通过，配置提交远端Actions已成功。main已启用1审批/代码负责人/必需检查与最新main、禁止强推/删除和线性历史；管理员应急绕过保留。试玩版仍用demo-2026-10-20，本轮不重复构建相同二进制，未第二机验证。证据见QA。

## 当前：后续开发同步试玩包（2026-10-20）

用户已持续授权：完成可运行开发且验证通过后，同步源码与完整Windows ZIP到既有GitHub仓库，试玩包放Releases附件，无需每轮重复询问。保留现有可见性；实际GitHub API核实Peanora/YesterdayConvoy当前为公开仓库，不将其误报私有。AGENTS.md本地保留，从当前Git索引移除并加入.gitignore；不删除或改写历史。[demo-2026-10-20试玩版](https://github.com/Peanora/YesterdayConvoy/releases/tag/demo-2026-10-20)已上传完整Windows ZIP，约80MiB，非草稿预发布；README已加入下载入口，实际验证范围见QA。以下为历史记录。

## 当前：可玩ZIP已准备（2026-10-20）

源码已推送不等于有可玩包：Builds目录由Git忽略。已将现有清理后Windows版本整理为artifacts/release-2026-10-20/YesterdayConvoy-Windows-x64-2026-10-20.zip，完整解压后运行Game/YesterdayConvoy.exe，无需Unity。解压后的真实Player战斗十三项/交互八项全True；未重新构建、未第二机核验。GitHub Releases附件尚未上传；运行说明/来源与Credits随包保留。

## 当前：Unity空场景运行排查（2026-10-19）

实际编辑器打开的是Untitled空场景，不含战斗对象。通过Yesterday Convoy → Initial Demo → Open Current Scene打开InitialDemo后，编辑器内Play可见当前地图、漫画克洛丝、生命1/1、DP12和维维美卡栏；实际拖卡到红门成功生成角色，DP变10、剩余次数变0/1，观察到角色沿路线移动。本次未修改代码、场景或素材，未重跑测试套件/构建，未完整通关。正常入口仍为Assets/_Game/Scenes/InitialDemo.unity；Build Settings的场景列表不会自动替换编辑器当前打开的空场景。

## 当前：清理旧资源与编辑状态统一（2026-10-19）

按用户要求移除33项旧资产：13张旧图（旧人物/持炮/侧背面/跨步/卡面/克洛丝/炮台/符文门/石板）、17个旧材质、2份未使用单位样本、Bootstrap场景；对应meta同步删除。另删除11个旧纸片/移动/单怪诊断脚本与测试、3个空目录，并清掉主场景旧炮台/范围/射线/地板及停用的旧地图物件、卡牌Prefab隐藏的旧3D内容。删除前检查保留资产依赖，最终扫描47个删除GUID无残留序列化引用。现用漫画帧/克洛丝、地图材质/镜头、关卡数值与战斗模型不变；旧版本由Git恢复，不再留在Assets。

InitialDemo现仅为场景绑定；DemoSpriteVisual只播放现有漫画帧；ManualBattleController只启动当前交战入口。EngagementView直接复用场景内保存的新版克洛丝，漫画部署模板默认隐藏。现在未运行时即可看到新版克洛丝与当前地图；HUD/技力/结算仍在Play运行时绘制。唯一构建场景为InitialDemo，旧demo/deployment/movement命令与生成旧场景的菜单已退役。[未运行场景实际渲染](art/previews/editor-current-only.png)。

57/57 EditMode、最终14/14 GPU PlayMode均通过、0跳过；旧诊断专用用例退役，遮挡用例已迁至漫画角色并保留720/1440真实像素检查（穿透0，正常前景仍遮挡）。Windows构建277913345字节/0错误，真实Player战斗十三项与交互八项全True、退出0。未完整人工键鼠通关、第二机离线或长时性能。资产清单13条旧图标记REMOVED，来源与许可证历史保留。仅本地提交、不推送；外部课程Word未改动，原未跟踪PackageManagerSettings.asset不提交。以下为历史记录。

## 当前：单只维维美与胜负结算（2026-10-19）

按最新要求，正常M01守方生命点由3改为1、本场部署次数由6改为1，角色显示名改为维维美。DP12、部署费2及生命/攻击/技力/弹药不变。一次穿门即可胜利；唯一角色倒下则立即失败，即使仍剩10DP也不能再部署。这是本关演示配置，底层多实体能力与历史炮台6次/3防御诊断保留。

新增居中胜负结算面板、背景遮罩、真实生命/部署/技能统计与重新开始按钮；终局阻断底层拖动和技能输入，按钮完整按下/松开才重开，移出取消。重开复用原完整清理流程。ManualDemo.asset只读参数驱动ManualBattle，ManualBattleController读取终局并绘制，ManualBattleInteraction连接结算按钮；素材内部ID/路径及GUID不改。已同步GDD、AGENTS和课程Markdown说明。

57/57 EditMode、24/24 GPU PlayMode（0跳过）通过；Windows构建341058541字节/0错误/退出0；最终Player交战十三项和交互八项全True。真实窗口确认维维美卡名、1/1生命及1次部署，并实际拖放、观察失败结算、点击按钮完整复位。胜利路径及结算按钮由实际场景测试/Player验证，未人工完成胜利点选；第二机/长期性能未测。隐藏Player截图尝试未产出图片，不作为画面证据。仅本地提交、未推送；此前外部Word报告仍为旧演示参数，验收前需使用更新说明。以下为历史记录。

## 当前：克洛丝轻微待机与画面文字清理（2026-10-19）

克洛丝在准备阶段和战斗中都有平缓上下起伏：2.8秒一周期、最大抬升0.04世界单位（表现试验值）。EngagementView只偏移Sprite视觉节点，不改实际站位/射程；准备阶段累计视觉相位，开战无跳变，战斗使用共享模拟时钟，暂停冻结、倍速/技能慢速同步，重开复位。仍为单张图片的程序化待机，不新增逐帧美术。

ManualBattleController去除头顶名称/高台文字和正常交战左下角全部常驻说明；血条、技力/弹药、顶部数值和右侧卡牌资源显示保留。无效部署/技能失败短暂居中提示，胜负也居中显示；ManualBattleInteraction把失败结果交给该提示显示。历史部署诊断仍保留操作文字。

GPU PlayMode24/24、0跳过；新增准备待机与原暂停/倍速测试扩展通过，Windows构建341056621字节/0错误/退出0，实际Player交战十三项全True/退出0。试玩包已更新。未重跑EditMode，未人工查看最终完整HUD/连续动画、未做第二机与长期性能；幅度是否自然由用户试玩确认。证据见QA，本轮本地提交、未推送。以下为历史记录。

## 当前：克洛丝同系列漫画形象（2026-10-19）

按用户要求重绘并接入kroos-comic.png：粗黑轮廓、更大的头/更短身体、简化服装和弩，保留兔耳/棕发/黑发夹/闭眼笑/橙色细节。实际使用OpenAI内置image_gen生成两轮，选第二轮；最终1153×1364 RGBA/Alpha0–255，原输出字节不改地复制进Assets。旧kroos-battle.png和GUID保留，正常M01配置改为新图。可见高度仍1.8世界单位，Bilinear/固定脚底；高台/阻挡/伤害/射程/全部战斗数值、维什戴尔动画与移动锁不改。

Unity导入/引用检查通过；GPU PlayMode23/23、0跳过，Windows构建341056961字节/0错误，最终真实Player交战十三项全True/退出0。已查看实际战场相机下两角色同屏，[新版克洛丝实机](art/previews/kroos-comic-scene.png)不含HUD。原单姿势射击后坐力/受击闪色/死亡渐隐保留，没有新增克洛丝逐帧/转身动画；本轮未重跑EditMode、未完整人工试玩/第二机/长期性能。

连接：EngagementTools.ApplyKroosComic只导入/替换WisadelVsKroos的kroosSprite，EngagementView继续读取该只读配置。完整Initialize菜单也保留新路径/Bilinear，不会恢复旧图。提示词/源文件/透明边缘与权利范围见[生成记录](art/GENERATION-KROOS-COMIC-2026-10-19.md)。本轮仅本地提交、未推送；风格主观验收待用户反馈。以下为历史记录。

## 当前：技能动作期间实际停止移动（2026-10-19）

按用户最新澄清，已发射的技能攻击动作完整播放期间必须停在原地，覆盖前一版“动作继续播但逻辑前进”的选择。目标死亡、索敌清空或最后一发弹药耗尽均不提前解锁；动作3.2秒结束才按索敌/阻挡恢复行走。暂停冻结动作与移动锁，重开/自身离场清理；1.75倍爆炸大头保留，未改伤害、弹药、技力与移速配置。

EngagementCombat.IsSkillActionPlaying统一提供动作窗口，移动结算和DemoSpriteVisual共同读取；跨过结束时刻的模拟步只移动解锁后的部分，避免边界提前滑动。Windows包已更新：构建341061713字节/0错误；EditMode57/57、GPU PlayMode23/23（0跳过），最终实际Player交战十三项全True/退出0。新逻辑测试覆盖最后一发/目标死亡/暂停和跨步结束；真实场景验证原地推进到第99帧后才恢复位移，未做完整人工试玩、第二机或长期性能。圣经/AGENTS已同步，本地提交、未推送。以下为历史记录。

## 当前：技能动作播完与爆炸大头放大（2026-10-19）

修复目标死亡后技能动画被走路/待机立即打断：DemoSpriteVisual先播放已发射技能的完整3.2秒/100帧动作，再按当前移动状态切换，不再以目标存活作为续播条件。实际移动/伤害/弹药/回技力规则不改；暂停仍冻结，自身离场/重开仍清理。EngagementView的爆炸表情大头放大到原1.75倍，为可调视觉值，未放大人物或攻击范围。

Windows包已更新，构建341061645字节/0错误；本轮GPU PlayMode23/23、0跳过，实际Player交战十三项全True/退出0。新增双单位实战测试验证目标被技能击杀后动作继续推进、逻辑已恢复移动、暂停冻结、播到第99帧后才回走路以及重开清理；已检查实际相机下放大大头与敌人消失后续播画面（不含HUD）。本轮未重跑EditMode，未完整人工连续播放/第二机/长期性能测试；详见QA。[放大大头](art/previews/wisadel-comic-large-head.png)，[目标死亡后续播](art/previews/wisadel-comic-followthrough.png)。仅本地提交、未推送；以下为历史记录。

## 当前：用户四GIF的漫画维什戴尔（2026-10-19）

正常M01已替换为GIF1的19帧走路、GIF2首帧静态卡牌/待机、GIF3的28帧普攻、GIF4的100帧爆裂黎明；停用该入口的旧纸片关节、方向翻转和转身。新增黑边黄白锯齿爆炸及从第四GIF裁出的表情印章，原蓝色技力/六格黄色弹药保留。源GIF均真实透明，155个PNG及Unity meta已导入；使用固定动作Pivot/共同PPU，保留原像素与动作留白，未AI重画。卡面仍5费，全部战斗/部署数值、路线/镜头/地图及克洛丝不改。

当前Windows包已更新：Builds/Windows/YesterdayConvoy.exe。56/56 EditMode、最终22/22 GPU PlayMode（0跳过）、Windows构建341061081字节/0错误；实际Player交互八项、交战十三项全True/退出0。已查看最终GPU场景走路、普攻与技能命中三张相机渲染，含透明边缘/身体翻滚/表情爆炸；不含OnGUI条栏，未声称检查新卡面完整HUD。[技能实机](art/previews/wisadel-comic-skill.png)，[走路实机](art/previews/wisadel-comic-walk.png)。细节与未测见QA。

连接：现有CardDefinition保存静态图与三套只读帧引用；DemoSpriteVisual按距离/统一时钟/目标及最近一发类型选择帧，最后一发耗尽不会误切普攻；EngagementView只呈现漫画爆炸，无新增伤害。走路0.75速度时0.95秒循环，普攻保持源1.4秒，源5秒技能完整适配原3.2秒攻击间隔，开火前保持首帧，不等待动画完成才结算。没有Animator/骨骼/新依赖，显式历史诊断继续旧纸片而非当前美术。

用户固定今后全游戏沿此粗黑轮廓/平涂/夸张漫画Q版，已同步GDD r17、AGENTS、规范、动画计划与来源清单。网上已查皮肤Wiki/展示页/CC0粒子，新增网络下载0；用户供图及派生文件公开权利未确认，仅本地原型/本地提交，不推送。克洛丝/地图/全套UI尚未全量同风格重绘；完整人工连续动画/键鼠通关、第二机、长期性能与压缩预算未验收。新未压缩帧使构建比前版增约86MB，后续可在观感认可后评估图集/压缩；本轮优先保留原帧/透明质量。以下为历史记录。

## 当前：血条下技力/弹药条（2026-10-19）

按用户要求，场上维什戴尔血条下新增蓝色技力条（当前SP/所需SP）；开技能后切换为六格黄色弹药，开火逐格消耗，消耗格变暗，最后一发发射后立即切回蓝条重新回复。直接读取每个实体的原SP/弹药，不另建计时器，不改攻击/回转/暂停规则；未配置主动技能的克洛丝不虚构技力。地图/相机/数值/场景引用不变。

Windows试玩包已更新。EditMode56/56、构建254780693字节/0错误，实际Player交互八项与战斗十三项均True。六发逐次消耗、弹药期间SP保持0、暂停冻结、耗尽后回复/回满由原测试扩展验证；本轮未重跑PlayMode。通过实际鼠标从准备状态拖到红门已成功扣费生成，并看到血条下蓝条与充满提示；黄色六格及完整消耗/回转的最终人工视觉验收未完成，焦点切走后未继续接管桌面。隐藏Player截图失败，无新截图作为交付证据。详见QA。本地提交，未推送；以下为历史记录。

## 当前：拖动部署与角色旁技能选择（2026-10-19）

正常M01入口改为底部卡牌拖到红门松手部署；取消/非法落点/CD中不扣资源，每次松手结束拖动。按用户追问答复，暂停时合法松手立即生成实体、扣费/次数并设置CD，战斗继续暂停，移动/攻击/SP/CD冻结；不能暂停连续绕过CD部署。点击场上维什戴尔或头顶金色就绪标志打开旁侧技能图标，选择时0.03×继续（试验值），图标施放成功或空白/右键/Esc取消后恢复原1×/2×。完全暂停优先0，技能仍恢复后执行。重叠角色重复点击切换，面板标实例编号；死亡/重开/终局/失焦清除选择，失焦仍自动暂停。

当前试玩包：Builds/Windows/YesterdayConvoy.exe；[技能选择实机](art/previews/drag-skill-focus-v1.png)。旧底部实体按钮与点击入口部署退出正常输入，历史诊断接口保留。地图/60°轻透视镜头/卡面/动画/DP12与攻击参数均未改，没有新依赖或外部美术。

最终EditMode56/56（模型改动后）、GPU PlayMode21/21（0跳过，最终输入版）、Windows构建254780509字节/0错误；最终实际Player交互八项、交战十三项均True、退出0。已查看完整技能面板/就绪与暂停部署画面；截图来自事件桥接最后修订前的同布局构建，最后修订只改鼠标事件分发，未声称重新采图。实际鼠标拖动尝试未成功，期间桌面焦点发生切换，不能确定为采样漏接或失焦取消；未完成最终原生鼠标操作/人工技能通关与第二机验收。详见QA，不把自动接口检查冒充人工交互。

连接：ManualBattleInteraction是ManualBattleController的分文件，处理排队鼠标事件、拖放/实体点选/面板和EffectiveSimulationSpeed；ManualBattle通过显式暂停部署标志执行原子扣费/次数/实体事务，其他原验证不变；EngagementCombat区分“技力就绪可显示”和“当前可施放”，保证暂停仍显示标志但不误放。GDD r16/AGENTS与操作说明已同步。本轮仅本地提交，未推送。以下为历史记录。

## 当前：按参照图调整俯角与轻透视（2026-10-19）

用户要求屏幕里的地图倾斜程度/相机位置也接近所给实机截图。旧52°正交虽然俯视，但前后地格完全等大。现在改为60°俯角、垂直FOV24°、距离观察点24的轻透视，观察点(0,0,0.7)，位置约(0,20.785,-11.3)，偏航/滚转0。参考图可见前排略大与更充分的顶面；这些参数是截图估计的视觉试验，不是复原原作相机数据。原图20:9、本项目16:9，保持项目窗口规格，不承诺逐像素裁切一致。

只改相机和四个原有Sprite视觉朝向/排序；地图布局/材质、所有路径/角色/战斗配置不变。TacticalMapTools.ApplyCamera单独保存镜头，地图完整重建也共用ConfigureReferenceCamera，不再覆回52°正交；Bootstrap继续原正交诊断。输入仍由现有ScreenPointToRay投影到地面，无需改部署规则。[新版镜头实机](art/previews/waterworks-camera-v2.png)，本机Windows试玩包已更新。

最终GPU PlayMode15/15、0跳过；场景/相机校验、构建254503296字节/0错误、实际Player十三项全True。新增检查远近地格比例、两门在可点击区内、屏幕投影回地面的准确性，720/1440遮挡回归通过。已查看最终准备实机画面。未重跑EditMode，未执行完整人工键鼠通关/第二机；精确角度与观感待用户反馈。以下为历史记录。

## 当前：参照截图的水闸战术地图迭代（2026-10-19）

用户反馈现有地图观感不适，并提供明日方舟实机截图。实际采用“废弃水闸检修平台”作为本次样板：保留正向52°斜俯视与全画幅，地面从单一蓝灰改为灰绿混凝土；路线稍亮、高台深色，增加分格边框/嵌板/台阶立面，减少黄线；外围水渠、挡墙、桥面、支墩、管线与现有设备形成前后层次。水面为原创静态世界空间Shader，不是把参考截图贴进场景。主题与具体色值是实现选择，不是人类已冻结的全部关卡主题。

已更新InitialDemo场景和Windows试玩包。路线、52°镜头、正交尺寸4.9、维什戴尔步态/卡面、克洛丝站位/高度/阻挡0、DP12/技能/胜负全未改；所有新环境物体无碰撞体。原地图旧物件保留为禁用对象，不删除其资源GUID。[新版完整HUD实机](art/previews/waterworks-map-v1.png)。

实际验证：场景/材质/引用校验退出0；Windows构建254503296字节/0错误，真实Player十三项全True；最终GPU PlayMode15/15、0跳过，720/1440人物穿透像素均0、前景正常遮挡保留。已查看最终Player准备/胜利/失败完整画面。首个明亮样板检查后降低亮度并补水面纹理/外围支墩，最终结果对应refined日志，见QA。本轮没有重跑EditMode，未做第二机、完整人工交互通关或长期性能测试。是否足够接近参考图仍由用户观感验收；建筑造型与细节密度仍低于商业成品。

连接：Editor TacticalMapTools读取原路点，TacticalMapDiorama只创建/复用可视地块和建筑，保存到场景；13份新共享材质复用既有CC0贴图/模型，CanalSurface.shader仅呈现静态水流纹理。未新增下载/AI图片/依赖；没有修改战斗Runtime。以下为历史记录。

## 当前：远程交战、高台干员与每次重新选牌（2026-10-19）

按用户四点反馈：维什戴尔普通射程由0.65调为3.2，与克洛丝相同，约进入其范围便停步开火；技能射程由2.6增为3.8，开启技能不会反而缩短攻击距离。克洛丝移至已有(-1,1)高台，脚底0.35，阻挡0；目标存活且在射程内仍须停步消灭后继续走，和物理阻挡分开。其他干员的通用阻挡能力保留，移速/路线/卡面/技能技力不变。

每次成功部署取消选牌/预览，下次须重新点底栏卡或按1；暂停、错误位置、CD等失败保留选择、不扣费。初始DP8→12，可完整使用六次2费部署；次数6、CD2秒保持。12费、3.2/3.8范围和平台位置为可调试验值，不当作用户锁定的最终平衡。

已更新Windows试玩包。最终55/55 EditMode、15/15 GPU PlayMode（0跳过），构建253842945字节/0错误；真实Player十三项全True，旧部署诊断九项全True。已查看准备/胜利/失败完整HUD，准备图明确12费、高台与“高台远程”；本轮交战截图未生成，不伪称已查看新交战帧。[当前高台布局](art/previews/engagement-ranged-ready.png)。未做完整人工键鼠通关、第二机离线或长期平衡/性能测试。

改动连接：`ManualDemo`/`WisadelVsKroos`只读配置提供费用/范围/站位/阻挡；原`ManualBattle`照常按射程判目标并停走，无需新增“被阻挡才攻击”分支。`ManualBattleController.TryDeployAt`仅在成功时清选牌，`EngagementView`投影高台人物与地面射程线，HUD区别“高台远程”与阻挡。规则已同步GDD r14/AGENTS/README/课程稿；以下为历史记录。


## 当前：M01克洛丝交战与手动爆裂黎明（2026-10-19）

入口仍为`InitialDemo.unity`，本机试玩包已更新：`Builds/Windows/YesterdayConvoy.exe`。当前可玩：选卡/红门分批部署→克洛丝射程攻击与配置化阻挡→维什戴尔停步还击→独立技力满后玩家选实体手动开启六发炮击→干员死亡后继续原路线→穿门获胜或资源耗尽失败→重新开始。本轮保持原卡面、行走姿态、0.75移速与全画幅正向工业地图；原炮形火力点退出正常战斗，仍保留作历史诊断。

**操作：** `1`选牌后点击红门，每次CD好继续部署；底栏`01/02…`选场上实体，技力`12/12`后点技能或按`E`。每个实体各自初始8/所需12、每秒回1，六发强化弹用完后重新回技力；不耗DP、不自动放。空格暂停，暂停可选择但不执行/排队；顶部切1×/2×、静音。普通Player失焦自动暂停，切回后手动继续。“重新开始”恢复初值并清理实体、SP、弹道和旧请求。

试验配置：`ManualDemo.asset`保留DP8/部署2/次数6/CD2/HP100/防御3；`WisadelVsKroos.asset`独立存克洛丝HP180/攻击22/护甲3/范围3.2/阻挡1，以及维什戴尔普攻14、技能攻击105等值。它们是便于观察操作差异的原型值，用户后续试玩调参，不是正式平衡。紧凑四次部署并及时手动技能能胜，逐只送出且不放技能会败；不据此声称已证明所有策略的难度或好玩程度。

Unity6000.6.5f1最终验证：**EditMode55/55、GPU PlayMode14/14（0跳过）；Windows构建253842305字节、0错误；真实Player交战十项全True**。旧部署九项/旧动画五项诊断也通过。已检查准备/交战/胜利/失败四张完整HUD，并实际操作数字选牌、鼠标部署、暂停/恢复、暂停拒绝技能、2倍速、静音与重开；手动按键测试未完成一整局技能通关，完整技能胜负由真实Player自动脚本调用同一接口验证。详见QA，[当前实机图](art/previews/engagement-v1.png)。

数据连接：只读`EngagementDefinition`→不可变`EngagementSettings`→`ManualBattle`独立维护干员、单位SP/弹药/目标和幂等命中→`ManualBattleController`处理输入/HUD→`DemoSpriteVisual`与`EngagementView`只投影表现。统一模拟时钟推进移动、攻击、技力、CD和特效，暂停/2倍速不会修改原始移动配置。

已回填C–F/M01/G01到GDD r13：自动合成、同名限编队一张、最高档羁绊大部分可影响全队、胜负同基础奖/独立利息每10得1最多5；最新失败终结挑战、中途可重新开始覆盖旧失败保留资源无限重试。**商店、金币/利息/连胜/经验、合成/编队/羁绊、群体卡、多门/多关和存档尚未实现。**

限制：新增两张image_gen同人原型并记录来源，攻击是持炮关键姿势+后坐力，克洛丝只有单姿势轻微反馈，非完整逐帧动画。M01仅一名干员，强化爆炸不代表完整多目标范围伤害/原作全部机制。第二机离线、完整人工技能通关、BGM/完整音量设置、多单位长期性能未测。源码仅本地提交，本轮未推送/发布。以下为历史记录，旧炮/无技能状态不代表当前入口。

当前优先事项（2026-10-18）：完成10月20日第5周准备作业，[课程验收稿及剩余清单](course/WEEK5_PREPARATION.md)已按原附件整理。组名自定义编队，干宸骅主导，另两名成员拟试玩/核对待实际完成。已回填X/B组规则，GDD v0.1-r12包含停步交战、干员死亡、固定门路线/共享防御、经济与10格备战；最终目标改为6–10关/30–60分钟。以上规则尚未新增到代码，现有游戏仍为下述单卡部署版本。经济曲线已委托但尚未完成模拟，本轮仅文档，未运行新的Unity测试/构建。

更新：2026-10-18。当前入口为 **InitialDemo**：单种怪物、一座塔、红门和蓝门，正向斜俯视工业战术棋盘。点击底部卡牌 → 点击红门分批部署多个独立实体 → 塔自动攻击 → 蓝门防御归零获胜，资源耗尽且场上清空失败 → 重新挑战。T00–T02 和旧单怪自动进攻保留为历史诊断。

前次规划记录：A组确认和GitHub推送对应170f5fe；本轮X/B答案已覆盖其未定项，见GDD/DECISIONS和[总填写表](PLANNING_CHECKLIST.md)。A01/A08暂定、A09暂不做；最新课程文档若仅本地提交，不据此声称已推送。

## 最新：单卡手动部署与完整关卡闭环（2026-10-18）

用户认可下一步先做可操作的一关。本轮交付选牌、入口预览、合法位置扣费部署、次数与冷却、独立多单位、塔选目标、胜负、暂停及重开；不引入商店或新怪物。正常入口不再自动生成进攻单位，原生命滑块退出正常 HUD。右键/Esc 取消选择，空格/顶部按钮暂停恢复；暂停可选牌预览，确认部署不扣资源、不排队，恢复后需再次点击。

本关配置 `Assets/_Game/Data/Battles/ManualDemo.asset`：初始战斗费用 **8**、部署费 **2**、部署上限 **6**、CD **2 秒**、单位生命 **100**、蓝门防御 **3**。均是可配置的教学关试验值，不是人类确认的最终平衡。原卡牌招募费仍为 **5**，U01 移速 **0.75**、路径、穿门伤害 **1**、塔伤害/范围/攻击间隔和地图方向保留；旧 6 次部署、8 防御的单怪草案不能形成可胜闭环，因此独立关卡资产采用 3 防御。紧凑四连部署可以胜利，逐只送出会失败；费用不自然回复，无倒计时，仍有资源时空场等待输入/CD，资源耗尽时先等待场上单位结算。

配置快照 → `ManualBattle` 管理原子部署、独立实体与共享时钟 → `ManualBattleController` 连接点击、HUD 和视觉克隆 → `DemoSpriteVisual`/`DemoWalkPuppet` 读取各实体运动。配置资产不承载运行时状态；每次重开重置资源、CD、实体、暂停和请求记录，旧局请求被拒绝。场景由幂等 `ManualDeploymentTools` 绑定，原动画和 GPU 遮挡诊断显式使用历史入口。

Unity **6000.6.5f1**：最终 **Edit Mode 46/46、真实 GPU Play Mode 11/11（0 跳过）**；Windows 构建 **241208220 字节、0 错误**，最终真实 Player 九项检查全部 True，旧动画诊断五项也全部 True。已查看首个功能构建的四张完整 HUD 图（准备、多单位、胜利、失败），[功能实机预览](art/previews/manual-deployment-v1.png)；后续轻微视觉/输入修正及最终测试范围见 QA。试玩包 `Builds/Windows/YesterdayConvoy.exe` 已更新。

本轮未完整人工逐项点击鼠标/键盘流程，实机自动检查调用与输入共用的部署接口，不能替代人工交互验收。第二机离线、非 16:9、多种怪物与大量实体性能未测；同人美术权利和裁片接缝限制不变。当前用户试玩窗口保留，未接管输入。以下章节为历史记录，旧 8 点防御/生命滑块不代表当前正常入口。

## 最新：行走时黄色标记/高台穿过人物（2026-10-18）

修复两个实际原因：DemoSpriteVisual 原按屏幕像素计算排序，1440 高度会变成负数、被透明地面标记盖住；改为正值的归一化视口排序，Editor 生成与运行时共用 GetSortingOrder。黄/青地面涂装改用不透明 Unlit/Color 材质，保留深度测试。实机再发现 0.48 高台顶面与纸片角色相交，装饰高台降至 0.30；路线、52° 相机、角色动作和逻辑位置不变。

新增真实 GPU 像素回归，覆盖 720/1440 高度、实际出错路段的后方高台/黄条、前方实体遮挡；最终 **9/9 Play Mode** 全通过、无跳过，两种分辨率的穿透像素均为 0。Windows 构建 **241179083 字节、0 错误**，最终 Player 五项结算全 True；已检查向右、向下与转角实机帧。试玩包已更新，详见 QA。本轮未重跑 Edit Mode、鼠标 HUD 或第二机测试。

## 最新：全画幅地图、顶部防御与底部角色栏（2026-10-18）

按用户反馈调整同一战斗画面：俯角由约 33° 提高为试验值 **52°**（偏航/滚转仍为 0），正交尺寸 4.9；新增周边地面与服务区，让地图延展至画面四边。弱化地面/设备色差，用同一混凝土/钢结构替换原轮廓不合适的墙/栏杆表现，并给现有怪物与塔加接地阴影。旧导入墙/栏杆保留为禁用实例，来源清单注明历史用途，没有新增下载或图片。

顶部为盾形标志及实际防御数，底部为单角色栏（认可卡面、名称、招募费 5）和现有生命滑块/开始/重开操作。左侧旧卡牌 Renderer 隐藏，DemoCardView 改在 InitialDemo 的 OnGUI 中绘制；血条沿相机上方向定位，避免俯角变化压住头部。路线、0.75 移速、伤害与穿门结算不改，也未新增拖拽部署/经济/额外编队槽。

本轮 Edit Mode **34/34**、Play Mode **8/8** 通过；最终 Windows 构建 **241178685 字节、0 错误**。真实 Player 五项结算全 True，并检查含 HUD 的完整画面（防御 8/8→7/8）。实际鼠标拖动生命至 34 后开始，观察死亡/防御 8；再调至 140 并重开，观察突破/防御 7，运行中操作禁用。详细证据与范围见 QA；最新 [布局实机图](art/previews/battle-layout-v2.png)。

风格与精确角度仍待用户观感验收；底栏只有现有一张卡，地图周边是可复用原型模块。第二机离线、非 16:9/超宽屏和多单位性能未测。下面的首版方向记录为历史，不代表本轮之前已获风格认可。

## 最新：固定地图方向与工业场地实机样板（2026-10-18）

用户明确要求地图无论如何都与《明日方舟》风格相近。已写入 GDD 第 9 节、AGENTS 和美术规范，覆盖旧中世纪/地牢/随意混搭地图候选：正向斜俯视 2.5D、清晰方格与高差、低饱和现代工业材质、克制警戒线和醒目红蓝入口。本轮“城区工业检修场地”为实现样板；后续题材仍可变，固定视觉方向不能擅改。

实际检查并下载免费资源，只选用 Quaternius Standard CC0 的六个 FBX、四张共用贴图，ambientCG CC0 的两张混凝土/沥青颜色图。12 个实际使用文件连同必要 meta、原始许可和逐项清单已入工程；未使用不相符的 Kenney 城市套件或锈蚀金属，未购买、未新增 AI 图片。来源与排除理由见 [art/ASSET_SOURCES.md](art/ASSET_SOURCES.md)。

新增 Editor `TacticalMapTools` 只读取现有路点，生成/更新原生方格、高台、排水沟、设备与线框入口，统一 Built-in 材质。场景保留旧资源引用但禁用旧地面/符文门 Renderer；怪物、卡面、纸片关节动画、相机投影、路线、0.75 移速与战斗规则不变。旧 Apply Approved Art 菜单会保留当前地图方向。

本轮 Edit Mode **34/34**、最终 Play Mode **8/8**；最终 Windows 构建 **241116085 字节、0 错误**，真实 Direct3D 12 Player 五项结算检查全部 True。已检查 [实际相机截图](art/previews/tactical-map-v1.png)，更新试玩包 `Builds/Windows/YesterdayConvoy.exe`。详细证据见 QA；截图不是概念图，也不包含 OnGUI 操作栏。

地图技术导入/引用/玩法回归已验证，**是否足够接近目标风格仍待人类观感验收**。完整鼠标操作、第二机离线、多单位性能未测；当前还是短流程地图样板，未完成完整城市远景或全套关卡美术。以下回退记录是本轮之前的历史状态。

## GitHub 源码仓库（2026-10-17）

用户已明确授权创建 GitHub 仓库并上传源码。私有仓库：[Peanora/YesterdayConvoy](https://github.com/Peanora/YesterdayConvoy)，上传分支为 `main`，保留本地 Git 历史及当前回退版本。`Library`、`Temp`、日志、Builds 和 artifacts 不上传，不创建 Release 或公开发布；原未跟踪 PackageManagerSettings.asset 保持不变。README 已补从 GitHub 获取后用 Unity 打开/构建的方法，并修正当前 100/140 生命结果。运行代码和美术没有变化，本轮未重跑 Unity 测试。

## 最新：回退至 e7e88c3（2026-10-17）

用户要求回到本会话“向右行走恢复原三分之四正面”的版本。工程源码、Assets、包清单、配置和 AGENTS 已恢复为 `e7e88c3` 的快照，仅在 STATUS/QA 补本次回退记录。后续四次提交（分层角色/动画预览、漂浮样板及修复）撤出当前工程；完整保留在 `backup/before-rollback-397b4d6`，未重写或删除原提交历史。原未跟踪 PackageManagerSettings.asset 保留。

当前恢复 `InitialDemo/RouteMotion → DemoSpriteVisual → DemoWalkPuppet` 的单怪物表现链路：右向为原正面姿态，实际速度 0.75，保留向下步态修正与转角中间姿势；本版本没有 AnimationLab 入口或分层视觉 Prefab。

本次重新运行 Edit Mode 34/34、Play Mode 8/8；Windows 构建 222722868 字节、0 错误，真实 Player 五项结算检查全 True、退出 0。产物仍为 `Builds/Windows/YesterdayConvoy.exe`，证据 `artifacts/rollback-e7e88c3`，详见 QA。未复核完整鼠标流程、第二机或多单位性能；原有裁片接缝/转身造型差异仍在。

## 前次：向右行走恢复原正面姿态（2026-10-17）

用户要求向右走保持原来的样子，不用侧身。`DemoWalkPuppet` 将右向稳定展示角设为三分之四正面，恢复原正面裁片的横向重心与前后脚站位；向下仍用修正后的共同落点，侧面/斜背面保留在转角中间过程。运动输入经 DemoSpriteVisual 传入的连接不变，速度 0.75、步频、路线与战斗数值不改。

Play Mode 8/8、Windows 构建 222722869 字节、0 错误通过；真实图形 Player 五项结算检查全 True、退出 0，已查看右向正面行走接触图。更新包为 `Builds/Windows/YesterdayConvoy.exe`，实机动图在 `artifacts/right-pose/walk-closeup.gif`，详细结果见 QA。本次未重跑 Edit Mode。未新增图片、包或修改场景/Prefab。自然程度仍待用户试玩；完整鼠标交互、第二机、多单位性能未测。

## 前次：半速、向下步态与方向转身（2026-10-17）

用户确认实际移动和腿部动作都慢一倍：U01 配置速度 **1.5→0.75**，步相仍按距离、Stride=0.64，周期约 **0.853 秒**。没有调整全局时钟、塔攻击伤害/间隔或生命滑块。减速后受攻击更多，默认 100 生命会被击败，现有滑块调到 **140** 可验证突破；30 生命仍用于快速失败。此结果已在 Play Mode 验证，不默改平衡数值补偿。

向下步态缩短纵深步幅并统一左右落地基准，减少短腿反复触达长度限制的跛脚感。新增右侧面和斜背面两个 PNG（来源/许可/提示词见 art/GENERATION-2026-10-17.md），与原正背面形成四套裁片 Rig。转向约 0.38 秒，头部领先、身体跟随、双脚小幅换步，依次使用方向姿势；取消透明叠化，左右只镜像视觉 Rig。卡面和正向斜俯视相机不变。

数据连接仍为 `InitialDemo/RouteMotion → DemoSpriteVisual.PresentMotion → DemoWalkPuppet`。逻辑层只修改 U01 移速配置；转向状态、步态和头身分时选图属于视觉表现，不阻塞移动、不旋转逻辑根节点。Editor 工具绑定两个新方向到原场景，GUID 保留，未新增包或怪物 Prefab。

最终 34/34 Edit Mode、8/8 Play Mode、Windows 构建（222722285 字节、0 错误）通过。实际相机采集：侧向 32 帧、向下 32 帧、两转角 96 帧、起停预览 66 帧；已查看相应接触图。动图在 `artifacts/animation-feedback`，详细 Player 结算结果见 QA。试玩仍为 `Builds/Windows/YesterdayConvoy.exe`。

仍有方向图间的造型跳变、裁片接缝，最终自然程度待用户试玩；未运行完整鼠标流程、第二机离线和多单位性能验证。独立部件与关节遮挡补绘仍属后续目标。

## 前次：动画优化第一阶段（2026-10-17）

用户要求把自然行走目标与分阶段方案写入项目，并先完成低成本过渡修正。目标已写入 GDD，完整计划见 [art/ANIMATION_PLAN.md](art/ANIMATION_PLAN.md)。当前仍是正向斜俯视 2.5D，保留获认可卡面和原 PNG；未新增素材、Animator、Prefab 或依赖。

U01 的纸片步态现在反复起停都按约 0.18 秒平滑进入/退出，停止保留步相逐渐回站姿；正背面约 0.16 秒淡化，去除原来最窄 28% 的压扁转身。步相仍跟随实际距离，腿部伸长限制为 4%，踝点同步限制并校正支撑行程；膝盖保持原关节弯曲方向。暂停不推进过渡，重开重置状态。路线、移速、属性和战斗结算不变。

关键连接：`InitialDemo/RouteMotion` 提供距离、方向和模拟时间；`DemoSpriteVisual.PresentMotion` 接收只读运动输入，`DemoWalkPuppet` 计算视觉子节点姿态。`InitialDemo` 仅在已有烟雾验证分支新增独立美术克隆预览；正常玩法未增加停走规则。当前死亡/穿门仍立即隐藏，起停收脚能力由该预览验证。

34/34 Edit Mode、7/7 Play Mode 通过；Windows 构建 210123301 字节、0 错误；真实 Direct3D 12 Player 四项进攻结算检查全部 True、退出 0。已查看 32 张行走/48 张转角/66 张起停实机帧的接触图与完整相机截图，GIF 在 `artifacts/animation-phase1`。试玩仍双击 `Builds/Windows/YesterdayConvoy.exe`。

限制：淡化时有短暂重影，分区接缝与纵深步态仍受源图限制；未运行完整鼠标流程、第二机或多单位性能测试。机器测试通过不等于观感获认可；第二阶段应补独立部件、关节遮挡区域和方向关键姿势，而非继续堆整图变形。

## 前次：连续关节步态与路线转向（2026-10-17）

用户否决了前版三姿势循环的观感。当前改为原图分区的纸片关节动画：髋、膝、小腿、鞋掌独立运动，支撑/抬脚/回收连续变化，手臂与尾巴跟随；头部沿用原图以减少整图换帧漂移。新增一张背向 PNG；按 RouteMotion.Direction 切换朝向，朝远处走显示背面，转角短暂变窄换面，正向俯视镜头不变。`DemoWalkPuppet` 为该角色定制，不是通用动画框架，没有新增 Unity 包或全局 skill。

最终 34/34 Edit Mode、6/6 Play Mode 通过；支撑脚位置、鞋底水平、细小时间步关节变化、回收抬脚、背向切换、转身/受击暂停与重开均已检查。Windows 构建 210121268 字节、0 错误；实际 Direct3D 12 Player 突破/穿门单次结算/死亡/重开四项 True、退出 0。32 张行走帧、48 张转角帧已查看，实机动图为 `artifacts/puppet-demo/walk-closeup.gif`、`turn-closeup.gif`；试玩入口不变。

仍是单角色的定制分区原型，关节遮挡与切面转身有简化，尚非完整多方向专业骨骼/逐帧动画。接缝、节奏等最终观感待用户试玩；人工完整鼠标操作、第二机验证未运行。社区 skill 推荐见 art/SKILL_RECOMMENDATIONS.md；四个 skill 已按后续用户指令安装至用户技能目录，下一轮对话可用，未增加 Unity 包或依赖。

## 前次：三姿势步态与镜头回正（用户否决步态观感）

InitialDemo 已改为正向斜俯视：相机左右偏航归零、棋盘横边水平，保留下俯角与立体地面。新增 `wisadel-walk-left.png` / `wisadel-walk-right.png`，与原站姿组成左右跨步、收步循环，并加轻微起伏/摆身。DemoSpriteVisual 读取 RouteMotion 实际行走距离驱动步态，暂停不换帧，重开归零；配置、移速和战斗结算不变。原 5 费卡面保持原图。

最终 34/34 Edit Mode、6/6 Play Mode 通过；Windows 构建成功、0 错误、216408485 字节；真实 Direct3D 12 Player 突破/死亡/穿门单次结算/重开全部 True、退出 0。已查看正向棋盘和 12 张连续实际相机帧，动图位于 `artifacts/walk-demo/walk-preview.gif`、`walk-closeup.gif`；试玩入口仍为 `Builds/Windows/YesterdayConvoy.exe`。截图不含 OnGUI 操作栏。

仍为三个姿势的简化走路，前后向专用帧、完整攻击/死亡动画未制作；AI 帧间存在细微造型变化。人工鼠标 UI 完整操作、第二机离线测试未运行。测试与生成提示词见 QA、art/GENERATION-2026-10-17.md。

## 前次可玩画面：5 费卡与同系列美术

2026-10-17 用户认可的蔑视表情卡图已原样保存为维什戴尔卡牌素材，CardDefinition.recruitCost=5。InitialDemo 左侧实际显示卡面/名称/费用；战场怪物、防御炮、红蓝门和石板已替换为同系列 AI 美术，保持原斜视角与进攻逻辑。新增 CardDefinition、DemoCardView、DemoSpriteVisual 与编辑器 DemoArtTools，中文字体已内置接入。保存路径/提示词/来源见 docs/art/GENERATION-2026-10-17.md。

当前 Windows 包已更新，双击 Builds/Windows/YesterdayConvoy.exe 即可试玩。34 项 Edit Mode、5 项 Play Mode、Windows 构建和图形 Player 突破/死亡/重复结算保护/重开通过；已查看包含 5 费卡的真实相机画面 artifacts/art-demo/demo-action.png。尚无购买或部署扣费，5 费已登记为招募费；动画为单帧摇摆/受击闪色，正式技能与平衡未实现。手工点击完整 UI、第二机验证未执行。

## 前次美术资源调查（历史）

用户再次确认斜俯视 2.5D。本轮完成美术 Phase 1–3 和通用资源的少量 Phase 4：实际导入并在 Unity 6000.6.5f1 验证 16 个图标、6 张粒子纹理、8 个音频和 1 个中文 OTF，共 31 个资源，放在 Assets/_Game/Art；来源、许可、SVG 源、完整需求和对比图见 [art/ART_PROGRESS.md](art/ART_PROGRESS.md)。资源库未接到现有 Demo，现有场景、Runtime、包清单和规则没有改动。暂无新角色/地图替换、AI 图、可播放效果 Prefab 或新 UI；未构建新版 Player。下一美术目标为两角色独立预览工作流，之后再扩到 P0。

## 本次可玩交付

- 直接双击 `Builds/Windows/YesterdayConvoy.exe`；或 Unity 打开 `Assets/_Game/Scenes/InitialDemo.unity`，按 Play 后点击“开始进攻”。菜单 `Yesterday Convoy/Initial Demo/Open or Create` 也能打开该场景。
- 默认 100 生命：真实 Player 中挨 4 次攻击，剩 36 生命突破蓝门，防御 8→7。滑块改为 30 后重新开始：挨 2 次攻击死亡，蓝门保持 8。参数为试验值，100 生命突破不等于整关胜利。
- 圣经/AGENTS 已按用户要求修订：前期每次交付玩家可见功能，相关逻辑、场景、镜头、最小 UI 一起做，按风险验证，简短记录后提交。
- Unity 编译与场景校验通过；34/34 Edit Mode、4/4 Play Mode 全通过；Windows 构建成功，0 构建错误；真实图形 Player 验证突破、穿门只扣一次、死亡、重开全部通过，退出 0。
- 已查看 `artifacts/initial-demo/demo-action.png`，确认斜视角、棋盘厚度、怪物、红蓝门和塔攻击可见；图片为主相机渲染，不含 OnGUI。日志和未测项见 QA 最新一节。
- 新增 `InitialDemo` 管理本次进攻与 UI，读取 U01 配置并复用 `RouteMotion` 推进 XZ 路线；按距离触发塔伤害，再结算死亡或进门；`InitialDemoTools` 保存真实场景与引用。旧 Bootstrap 与原移动测试保留。
- 尚未人工点击按钮/滑块或在第二台电脑验证。中文临时使用 Windows 字体，正式美术、字体资源和玩法平衡待定；尚无手动部署、费用、商店或羁绊。

## 已确认

- Windows 离线单机、键鼠、类似《明日方舟》的斜俯视；当前采用 2.5D 棋盘。
- 四条强制开发原则已写入 GDD 与 AGENTS。
- 原准备包五份文档已逐份 SHA256 校验后迁入 docs，保留原始清单。
- 引擎已确认沿用 `6000.6.5f1`；D01–D05 采用本次决定，D06 暂不设累计回费上限。
- 最高 3 星；商店五格、每种九张基础牌、1–5 招募费、等级 1–10。用户追问已确认编队卡槽上限＝等级，战场实体数可超过等级。
- SHOP-P01–P03 已逐项确认：采用十级概率表、未购牌刷新返库、出售 1/2/3 星返库 1/3/9 张；空费用档按剩余合法档原比例归一化，不足五张提示缺货。

## 技术选择与未决问题

- Unity `6000.6.5f1` 已获用户确认，包清单与锁文件本轮不变。
- 已有一怪一塔进攻小闭环；GDD v0.1-r4 仍未达到需要部署/技能策略实验的 v0.2 准入条件。
- 文档任务 R02 已完成三项确认同步；`proposals/SHOP-v0.1.md` 保留原路径，现记录已确认规则，尚未录入运行配置。
- 等级经济、金币数值、备战容量与各星成长待另行设计。
- 第二机验证、正式中文字体、美术与人工键鼠交互尚未进行。

## T01 历史结果

- `UnitDefinition` 包含稳定 ID、显示名、移速和穿门伤害；U01/U02/U03 三份样例已保存，数值仍为试验参数。
- 校验菜单能够定位缺失/重复 ID、空名称、非法数值；所有 Player 构建前执行同一配置检查。
- Unity Test Framework 1.8.0（工程原有包）实际运行 17 项 Edit Mode 测试，17 通过、0 失败、0 跳过。
- 重复生成后 3 个资产与 3 个 meta 的 SHA256 不变；23 个资产/目录的 meta 完整、GUID 唯一，无遗留临时测试资产。
- 本轮 Windows x64 构建成功，0 构建错误；新 Player 的 Direct3D 12 启动与五帧入口烟雾检查通过，退出 0。
- 新增程序集定义用于 Runtime/Editor/Tests 隔离；未改已有场景、BootstrapStatus 源文件/GUID、包清单或 ProjectSettings。
- 操作与接口说明见 `CONFIGURATION.md`，完整证据与限制见 QA / `verification/T01.json`。

## 工程事实与验证

- Unity：`6000.6.5f1 (3ff58d469c8a)`；当前入口：`Assets/_Game/Scenes/InitialDemo.unity`，旧 Bootstrap 仅作历史回归。
- 最终 Windows x64 构建退出 0，0 构建错误，最终无 C# 编译警告。
- T00/T01 已完成基础启动回归；T02 新 Player 在 Direct3D 12 下完整走完 15 世界单位路线并停在 (5,-1.5,0)，退出 0，恰好一条到达日志。
- T02 重复初始化不改变场景、材质及其 meta；40 个唯一 GUID、meta 完整，无遗留测试资产。
- 基线已提交：`11b4bfa`；干净 clone 重新导入、编译、场景检查通过，退出 0。
- 原准备包已在核对迁移清单与 Git 提交后删除，资料保存在 docs。
- 完整原始日志位置、检查限制、类与接口说明见 `docs/QA.md`。

## T02 历史结果

- 单只 U01 读取配置速度 1.5，6 个固定路点、总长 15，约 10 模拟秒到达。运行状态与配置分离，无碰撞或动态寻路。
- 以双精度路线距离推导位置，跨拐点不丢失本步距离，到终点后保持静止；零模拟时间不移动。
- 最终 34 项 Edit Mode（含 T01 回归、数值边界与场景非法引用）和 3 项 Play Mode 全通过；0 失败、0 跳过。
- Windows 构建成功，0 错误；实际 Player 完整移动与三张主相机画面采集通过，已查看起点/中途/终点图片核对可见路线、单位和标记。
- Player 曾发现浮点进度漂移，已复现并修复；失败日志与回归 XML 保留在 artifacts，详见 QA。
- 未改 UnitDefinition 或样例数值、包清单、ProjectSettings；入口场景 GUID 保留。使用说明见 MOVEMENT，机器可读证据见 `verification/T02.json`。
- 未人工点击 Unity/游戏 UI，截图不含 OnGUI；未在第二台电脑验证，尚无蓝门伤害/胜负/战斗测试。

## 下一步

建议下一功能为“手动点击红门部署怪物”：把自动开局改为玩家发起部署，接入费用/次数/CD 与可理解的失败提示，形成能操作的进攻选择。先试玩当前 Demo 确认视角；旧 T03/T04 中本 Demo 所需的穿门、生命和塔攻击已经合并实现，无需再单独启动这些碎片。升级经济、备战容量等后续设计仍未定案。

## 2026-10-23 八人防线与折线工业地图（功能分支）

用户确认8名守军预览直接接入及独立配置/战斗/视图/入口范围后，在codex/defender-mixed-map新增独立八人防线：米格鲁、斑点、玫兰莎、原版三星克洛丝、史都华德、炎熔、芙蓉、梓兰；从初始选择页右上进入。基础阻挡、物理/法术攻击、炎熔范围攻击与医疗可运行；医疗不复活，斑点治疗范围与近战范围分离。原单怪测试和漫画克洛丝保留。完整八人技能、梓兰停顿及正式平衡尚未实现。

新地图15×9模块、折返固定路线、三处地面阻挡点和分组高台，复用原工业材质；退出恢复原地图/红蓝门/相机。20DP、4次塔露拉、900生命、火雨每波60均为试验值；本关以一只穿门为胜。64个运行文件含48PNG、27段2200帧与必要meta随源码提交。玩法见[八人防线](DEFENDER_TRIAL.md)，[素材/接口记录](art/DEFENDERS-FIRST8-INTEGRATION.md)。

最终76 EditMode、34 GPU PlayMode全通过、零跳过；Windows构建415097285字节/0错误，新试验独立Player和四组旧Player回归均通过，实机1280×720截图已查看。未改主场景/Prefab/Packages/ProjectSettings，无ZIP/Releases，不自动合并main。该入口需本功能分支或其本地EXE；原工程main不自动切换。

交付：源码 a576ea0，PR [#17](https://github.com/Peanora/YesterdayConvoy/pull/17) 待人工合并；本地试玩在 E:/珍贵资料/昨日圆车_本地试玩/2026-10-23-八人防线-a576ea0/YesterdayConvoy.exe。401份构建文件SHA匹配，不创建ZIP。

## 2026-10-23：守军清单与首批8名项目外预览

用户要求将已讨论的30名守军写进根目录[TODO_list](../TODO_list.md)，并先做米格鲁、斑点、玫兰莎、克洛丝、史都华德、炎熔、芙蓉、梓兰8名模型。首批项目外原作2D模型/透明卡面/动作图集/MP4/GIF/离线浏览页已存在：24骨骼变体、74段5236帧、154 PNG、8视频与8动图；来源和真实验证见[预览记录](art/DEFENDERS-FIRST8-PREVIEW.md)。A待人类确认，B/C及治疗/技能AI待制作。

本轮新建codex/defender-art-todo文档分支，基于fetch核实的最新main6be1300；沿用前轮已明确的同一未跟踪ProjectSettings/PackageManagerSettings.asset保留方案，原main与既有功能分支保持。只提交清单/进度/QA文档，不改Assets、场景、Prefab、Packages、ProjectSettings或玩法；未运行Unity/测试/构建，不更新EXE/ZIP/Releases。未接入原始加工区和预览不入Git，确认接入后的运行资源仍随源码上传。

## 2026-10-23：剩余22名守军项目外预览完成

用户明确继续制作剩余22名。66默认模型变体、423段38147帧、1091清单PNG、22透明卡面/22 MP4/22 GIF与离线逐帧页实际存在；原曲线输出、未AI改绘。基建纹理声明尺寸不匹配问题已修正并重做全部检查，帧/Alpha/哈希、22视频完整解码、file://22名423段加载/0JS错误通过。待人类确认，本轮未导入Unity、未改代码/场景或EXE。清单更新A/B/C状态和队友交付规则，详见[22名预览记录](art/DEFENDERS-REMAINING22-PREVIEW.md)。首批8人基础交战在独立PR #17，仍待人工合并；本PR只管理文档及预览证据。
