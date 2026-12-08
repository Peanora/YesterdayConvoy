# 《昨日圆车》双人对战（局域网联机 / AI 演练）设计与规则

> 本文记录 2026-12-08 落地的「双人对战 · 双阵对决」完整玩法、数值参数、场地表现、局域网/房间码联机协议，以及对应源码入口。现役单人三位面 PvE 正式挑战及其数值、关卡和存档保持完全独立、不受影响。

## 1. 模式定位与入口

- **标题页入口与暖纸印刷大厅**：标题页左侧菜单新增「双人对战 · 局域网联机 · AI 演练」，进入后沿用项目统一的暖纸印刷风格（`FormationPrint`），配全十图高清完整全景预览（`1920×2000` 重绘 `board-index.png`），去除冗余说明文字与外部术语，提供三种模式：
  1. **本机演练**：单机即刻开局，内置使用独立卡池与完整运营逻辑的 `FormationPvpAiOpponent`，可随时演练阵容。
  2. **创建房间**：开启本机 TCP 监听（默认端口 `27460`，冲突自动顺延）与 UDP 局域网广播（端口 `27461`），生成可一键复制的房间码（格式 `YC-XXXXXXXX-XXXX`），兼容局域网及 ZeroTier / Tailscale / Radmin 等虚拟局域网直连。
  3. **加入房间**：自动列出同网段发现的房间，或直接粘贴房间码 / `IP:端口` 连入房主。
- **独立牌库、不抢卡**：双方各自持有独立的 `ShopTrialModel` 商店与有限库存，不因对方买牌而互相卡池。

## 2. 阶段流程与场地规则

- **防线补给战（PvE 回合）**：保持正常 PvE 地图形制（保留红门、蓝门与原地形），且防线守军**原地固守不移动**；掉落装备散件/成品与金币，**战败不扣队伍生命**且不中断连胜/连败。
- **双阵对决（PvP 回合）**：自动由 `FormationPvpArenaPresentation` 隐藏红门、蓝门及盘面内高台/水域/木桥/石块等全部非对称地形，铺设 `22×8` **左右完全对称的无地形平地战术棋盘**（左 10 列冷蓝石区 / 中立 2 列金线分界 / 右 10 列暖红石区）；下回合若切回防线补给战或退出双人对战，自动无损还原原地图全部几何与红蓝门。

| 阶段 / 回合 | 类型 | 核心内容 |
| --- | --- | --- |
| `1-1` / `1-2` / `1-3` | 防线补给战 | 分别对阵巡逻斥候（2 守军）、哨戒小队（3 守军）、先锋营地（4 守军），守军原地固守；掉落散件与金币，战败免扣生命。 |
| `2-1` | 战略战备 I + 双阵对决 | 双方获得**同档位**（银或金，由本局种子决定）战略战备三选一（含 1 次免费重抽），随后进入首场对称无地形双阵对决。 |
| `2-2` / `2-3` / `2-5` | 双阵对决 | 双方在左侧 `10×8` 各自布阵，开战后镜像到 `22×8` 对称平地棋盘正面交锋。 |
| `2-4` / `3-4` / `4-4` / `x-4` | 军械征调 + 双阵对决 | 弹出 4 组「干员 + 装备」补给包（随阶段升档至 4/5 费 + 进阶成品装备）；当前生命更低的一方额外获得 **+2 金币低生命补贴**。 |
| `2-6` / `3-6` / `4-6` / `x-6` | 周期防线补给战 | 依次对阵重装铁壁（3 重装）、高台狙术阵（5 远程）、精锐小队（4 六星）、终局卫队（5 六星），保留原地形且守军原地固守；掉落装备/消耗品与金币，免扣生命。 |
| `3-2` / `4-2` | 战略战备 II / III + 双阵对决 | 固定双方同档（`3-2` 金档、`4-2` 彩档）战略战备三选一（各含 1 次免费重抽）。 |

## 3. 经济、扣血与战斗表现

- **队伍生命**：默认 `100 HP`（大厅可选 `100 / 80 / 60`）。
- **回合经济**：
  - 基础收入：`1-1`/`1-2` 为 `4 金`，`1-3` 及以后每回合 `5 金`。
  - 利息：每 `10 金` 得 `1 息`，默认上限 `5 息`（战略战备「复利储备」提至 `7 息`、「战时金库」提至 `10 息`）。
  - **连胜与连败双轨奖金**：`2–3` 连为 `+1 金`，`4` 连为 `+2 金`，`5+` 连为 `+3 金`（防线补给战不计入也不打断）。
  - 双阵对决胜场奖金：每赢一场额外 `+1 金`。
  - 自然经验：每回合 `+2 XP`，付费 `4 金` 买 `4 XP`（战略战备「加速升级」提至 `6 XP`）。
- **扣血公式**（仅双阵对决生效，防线补给战 `0` 扣血）：
  - 失利扣血 = 阶段基础伤害（阶段 1/2/3/4/5/6+ 依次为 `2 / 4 / 6 / 9 / 12 / 15`）+ 对手存活单位伤害（前 5 名每名 `+2`，第 6 名起每名 `+1`）。
  - 超时平局双方各扣 `max(2, 阶段基础伤害 / 2)`。
- **对称战斗数值重标定**（[FormationPvpRules.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpRules.cs)）：
  - 全 47 张进攻卡按费用（1–5 费）与定位（坦克 / 近战 / 远程 / 辅助治疗）重标定身材，并保留角色个体倾向。
  - **星级倍率**：生命 `1.0× / 1.8× / 3.24× / 4.86×`、攻击 `1.0× / 1.5× / 2.25× / 3.15×`（5 费三星封顶 `5.4× 生命 / 3.6× 攻击`）。
  - **防御公式**：双曲线减伤 `100 / (100 + 防御)`（负防御为 `2 - 100 / (100 - 防御)`），护甲与法抗统一平滑结算。
  - **技力系统**：普攻 `+10`、自然每秒 `+1.5`、承伤折算 `5%`（单次上限 `+12`）。
  - **30 秒加时赛**：`30s` 触发加时（攻速 `+150%`、伤害 `+80%`、移速 `+100%`、治疗与护盾 `-66%`），`55s` 强制裁决。
  - **完整打击感、特效、音效与结算动效**：接入 `FormationCombatFeedback`、`FormationCombatAudio`、`FormationBossEffectPresentation` 与 `FormationCampaignSettlementPresentation`，完整复现三档抛物线伤害跳字、受击闪白/顿帧/创伤震屏、远程弹道与原声特效/音效，以及带金光扫束、弹落盖章、MVP 立绘卡与数字滚动收益卡的 PvE 同规格结算动画。

## 4. 联机同步与架构

- **确定性固定步长模拟**：[FormationPvpBattleModel.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpBattleModel.cs) 与 [FormationPvpCombatSkills.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpCombatSkills.cs) 采用 `0.025s`（40Hz）确定性演算与 `PvpRng`，战斗前只同步双方阵容快照 JSON 与权威 `battleSeed`，双端算出一致的战斗结果与 `StateHash`。
- **关键脚本**：
  - 规则与平衡：[FormationPvpRules.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpRules.cs)
  - 协议与房间码：[FormationPvpProtocol.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpProtocol.cs)
  - 对称战斗与 47 卡技能：[FormationPvpBattleModel.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpBattleModel.cs)、[FormationPvpCombatSkills.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpCombatSkills.cs)
  - 对称无地形竞技场切换：[FormationPvpArenaPresentation.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpArenaPresentation.cs)
  - 局域网 TCP/UDP 传输：[FormationPvpNetwork.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpNetwork.cs)
  - AI 对手：[FormationPvpAiOpponent.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpAiOpponent.cs)
  - 局内会话编排：[FormationPvpMatchSession.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpMatchSession.cs)
  - 纸本大厅、局内 UI 与动效结算：[FormationPvpInterface.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpInterface.cs)
