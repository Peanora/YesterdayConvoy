# 《昨日圆车》双人对战（局域网联机 / AI 演练）设计与规则

> 本文记录 2026-12-08 落地的「双人对战 · 怪物双阵对决」完整玩法、参考《金铲铲之战》的数值与流程参数、局域网/房间码联机协议，以及对应源码入口。现役单人三位面 PvE 正式挑战及其数值、关卡和存档保持完全独立、不受影响。

## 1. 模式定位与入口

- **标题页入口**：标题页左侧菜单新增「双人对战 · 局域网联机 · AI 演练」，进入双人大厅后提供三种模式：
  1. **本机演练 · AI 对手**：单机即刻开局，内置使用独立卡池与金铲铲运营逻辑的 `FormationPvpAiOpponent`，可随时演练阵容或验证数值。
  2. **创建房间（房主）**：开启本机 TCP 监听（默认端口 `27460`，冲突自动顺延）与 UDP 局域网广播（端口 `27461`），生成可一键复制的房间码（格式 `YC-XXXXXXXX-XXXX`），兼容局域网及 ZeroTier / Tailscale / Radmin 等虚拟局域网直连。
  3. **加入房间（挑战者）**：自动列出同网段发现的房间，或直接粘贴房间码 / `IP:端口` 连入房主。
- **独立牌库、不抢卡**：双方各自持有独立的 `ShopTrialModel` 商店与有限库存，不因对方买牌而互相卡池。

## 2. 参考《金铲铲之战》的阶段流程

| 阶段 / 回合 | 类型 | 核心内容 |
| --- | --- | --- |
| `1-1` / `1-2` / `1-3` | 野怪关 | 分别对阵巡逻斥候（2 干员）、哨戒小队（3 干员）、先锋营地（4 干员）；掉落散件与金币，**战败不扣小小英雄血量**且不中断连胜/连败。 |
| `2-1` | 海克斯强化 I + 玩家对决 | 双方获得**同档位**（银或金，由本局种子决定）海克斯三选一（含 1 次免费重抽），随后进入首场怪物双阵对决。 |
| `2-2` / `2-3` / `2-5` | 玩家对决 | 双方在左侧 `10×8` 各自布阵，开战后镜像到 `22×8` 全棋盘正面交锋。 |
| `2-4` / `3-4` / `4-4` / `x-4` | 战备选秀 + 玩家对决 | 弹出 4 组「英雄 + 装备」选秀包（随阶段升档至 4/5 费 + 进阶成品装备）；当前血量更低的一方额外获得 **+2 金币低血量补贴**。 |
| `2-6` / `3-6` / `4-6` / `x-6` | 周期野怪关 | 依次对阵重装铁壁（3 重装）、高台狙术阵（5 远程）、精锐小队（4 六星）、终局卫队（5 六星）；掉落散件/成品装备、重铸炉、拆卸器、复制器与金币，免扣血。 |
| `3-2` / `4-2` | 海克斯强化 II / III + 玩家对决 | 固定双方同档（`3-2` 金档、`4-2` 彩档）海克斯三选一（各含 1 次免费重抽）。 |

## 3. 参考《金铲铲之战》的经济、扣血与数值平衡

- **小小英雄生命**：默认 `100 HP`（大厅可选 `100 / 80 / 60`）。
- **回合经济**：
  - 基础收入：`1-1`/`1-2` 为 `4 金`，`1-3` 及以后每回合 `5 金`。
  - 利息：每 `10 金` 得 `1 息`，默认上限 `5 息`（海克斯「利滚利」提至 `7 息`、「对冲基金」提至 `10 息`）。
  - **连胜与连败双轨奖金**：`2–3` 连为 `+1 金`，`4` 连为 `+2 金`，`5+` 连为 `+3 金`（野怪关不计入也不打断）。
  - 玩家对决胜场奖金：每赢一场 PvP 额外 `+1 金`。
  - 自然经验：每回合 `+2 XP`，付费 `4 金` 买 `4 XP`（海克斯「升级咯！」提至 `6 XP`）。
- **玩家扣血公式**（仅 PvP 回合生效，野怪关 `0` 扣血）：
  - 失利扣血 = 阶段基础伤害（阶段 1/2/3/4/5/6+ 依次为 `2 / 4 / 6 / 9 / 12 / 15`）+ 对手存活单位伤害（前 5 名每名 `+2`，第 6 名起每名 `+1`）。
  - 超时平局双方各扣 `max(2, 阶段基础伤害 / 2)`。
- **对称战斗数值重标定**（[FormationPvpRules.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpRules.cs)）：
  - 全 47 张进攻卡按费用（1–5 费）与定位（坦克 / 近战 / 远程 / 辅助治疗）重标定为金铲铲身材量级，并保留角色个体倾向。
  - **星级倍率**：生命 `1.0× / 1.8× / 3.24× / 4.86×`、攻击 `1.0× / 1.5× / 2.25× / 3.15×`（5 费三星封顶 `5.4× 生命 / 3.6× 攻击`），生命增速高于攻击增速以避免后期瞬间互秒。
  - **防御公式**：采用金铲铲双曲线减伤 `100 / (100 + 防御)`（负防御为 `2 - 100 / (100 - 防御)`），护甲与法抗统一平滑结算。
  - **法力系统**：普攻 `+10` 法力、自然每秒 `+1.5` 法力、承伤折算 `5%`（单次上限 `+12`），保证前排与后排都能稳定开出技能。
  - **30 秒加时赛**：战斗进行到 `30s` 触发加时赛（攻速 `+150%`、伤害 `+80%`、移速 `+100%`、治疗与护盾 `-66%`），`55s` 强制按存活数与血量占比裁决。
  - **无 8 秒无限复活、无进蓝门**：纯清场判胜；霜星、黑蛇、蔓德拉、逐火战士、爱国者等保留各自一次性的二阶段复起机制。

## 4. 联机同步与架构

- **确定性固定步长模拟**：[FormationPvpBattleModel.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpBattleModel.cs) 与 [FormationPvpCombatSkills.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpCombatSkills.cs) 采用 `0.025s`（40Hz）确定性演算与 `PvpRng`，战斗前只同步双方几 KB 的阵容快照 JSON 与权威 `battleSeed`，双端算出一致的战斗结果与 `StateHash`。
- **关键脚本**：
  - 规则与平衡：[FormationPvpRules.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpRules.cs)
  - 协议与房间码：[FormationPvpProtocol.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpProtocol.cs)
  - 对称战斗与 47 卡技能：[FormationPvpBattleModel.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpBattleModel.cs)、[FormationPvpCombatSkills.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpCombatSkills.cs)
  - 局域网 TCP/UDP 传输：[FormationPvpNetwork.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpNetwork.cs)
  - AI 对手：[FormationPvpAiOpponent.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpAiOpponent.cs)
  - 局内会话编排：[FormationPvpMatchSession.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpMatchSession.cs)
  - 大厅与局内 UI：[FormationPvpInterface.cs](../../Assets/Scripts/Runtime/Formation/Pvp/FormationPvpInterface.cs)
