using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public enum PvpSide
    {
        Blue = 0,
        Red = 1
    }

    public enum PvpRoundKind
    {
        Creep = 0,      // 野怪关 (1-1, 1-2, 1-3, 2-6, 3-6, 4-6, 5-6...)
        Pvp = 1,        // 玩家对决
        DraftAndPvp = 2 // 战备选秀 + 玩家对决 (2-4, 3-4, 4-4...)
    }

    public sealed class PvpRoundScheduleEntry
    {
        public int Round;
        public int Stage;
        public int SubRound;
        public string Label;
        public PvpRoundKind Kind;
        public bool HasAugment;
        public string CreepTitle;
        public string LootSummary;
    }

    public sealed class PvpCreepMember
    {
        public string ArtId;
        public string Name;
        public float Health;
        public float Attack;
        public float Armor;
        public float MagicResistance;
        public float Range;
        public float Interval;
        public float Col;
        public float Row;
        public string DamageType;
    }

    /// <summary>
    /// Teamfight Tactics / Golden Spatula referenced balance rules for 2-player symmetric monster PvP.
    /// Keeps PvE campaign rules untouched while giving all 47 recruitable units crisp 15-35s PvP TTK,
    /// win/loss streak economy, stage tactician damage, overtime ramp, and symmetric augments/supplies.
    /// </summary>
    public static class FormationPvpRules
    {
        public const int ProtocolVersion = 1;
        public const int DefaultPort = 27460;
        public const int LanDiscoveryPort = 27461;

        public const int DefaultStartingHp = 100;
        public const int DefaultStartingGold = 6;
        public const int DefaultStartingLevel = 3;
        public const int DefaultPrepSeconds = 45;

        public const double OvertimeStartSeconds = 30.0;
        public const double MaxCombatSeconds = 55.0;
        public const float OvertimeAttackSpeedBonus = 1.50f;
        public const float OvertimeDamageBonus = 0.80f;
        public const float OvertimeMoveSpeedBonus = 1.00f;
        public const float OvertimeHealShieldScale = 0.34f;

        public const float ManaPerAuto = 10f;
        public const float BaseNaturalManaPerSecond = 1.5f;
        public const float DamageTakenManaRatio = 0.05f;
        public const float MaxManaPerHitTaken = 12f;

        public sealed class PvpUnitStats
        {
            public string Id;
            public string CardId;
            public string Name;
            public int Cost;
            public int Star;
            public string DamageType;
            public bool IsTank;
            public bool IsMelee;
            public bool IsSupport;
            public bool IsHealer;
            public float MaxHealth;
            public float Attack;
            public float Armor;
            public float MagicResistance;
            public float AttackInterval;
            public float Range;
            public float MoveSpeed;
            public float InitialMana;
            public float MaxMana;
            public float ActionSeconds;
            public float SkillPowerScalar;
        }

        public sealed class PvpAugment
        {
            public string Id;
            public string Name;
            public string Tier; // "银", "金", "彩"
            public string Category; // "经济", "战力", "装备"
            public string Description;
        }

        public static readonly PvpAugment[] AllAugments =
        {
            // Silver (6)
            new PvpAugment { Id = "PVP_S1", Name = "战前军费", Tier = "银", Category = "经济", Description = "立刻获得 10 金币，下回合再得 2 次免费刷新。" },
            new PvpAugment { Id = "PVP_S2", Name = "列阵固守", Tier = "银", Category = "战力", Description = "全队最大生命 +10%，护甲与法抗各 +8。" },
            new PvpAugment { Id = "PVP_S3", Name = "迅捷装填", Tier = "银", Category = "战力", Description = "全队攻速 +14%，移动速度 +12%。" },
            new PvpAugment { Id = "PVP_S4", Name = "战地急救包", Tier = "银", Category = "战力", Description = "全队开战获得 10% 最大生命护盾 8 秒，受治疗量 +15%。" },
            new PvpAugment { Id = "PVP_S5", Name = "散件补给", Tier = "银", Category = "装备", Description = "立刻获得 2 件随机基础装备与 1 个重铸炉。" },
            new PvpAugment { Id = "PVP_S6", Name = "初阶充能", Tier = "银", Category = "战力", Description = "全队开战立即获得 25% 最大法力值。" },

            // Gold (6)
            new PvpAugment { Id = "PVP_G1", Name = "利滚利", Tier = "金", Category = "经济", Description = "立刻获得 12 金币；利息上限提高至 7 金币（70 金满息）。" },
            new PvpAugment { Id = "PVP_G2", Name = "升级咯！", Tier = "金", Category = "经济", Description = "立刻获得 12 经验；每次购买经验额外获得 +2 经验（4 金换 6 XP）。" },
            new PvpAugment { Id = "PVP_G3", Name = "战争财宝", Tier = "金", Category = "战力", Description = "全队造成伤害 +12%，击杀敌方单位时恢复自身 12% 最大生命。" },
            new PvpAugment { Id = "PVP_G4", Name = "源能过载", Tier = "金", Category = "战力", Description = "全队能力强度 +22%，每秒额外回复 +1.5 法力值。" },
            new PvpAugment { Id = "PVP_G5", Name = "精工军械", Tier = "金", Category = "装备", Description = "立刻获得 1 件随机进阶装备、1 件随机基础装备与 1 个拆卸器。" },
            new PvpAugment { Id = "PVP_G6", Name = "钢铁壁垒", Tier = "金", Category = "战力", Description = "全队最大生命 +16%，前排单位（射程 ≤1.5）额外获得 18 护甲与法抗。" },

            // Prismatic (6)
            new PvpAugment { Id = "PVP_P1", Name = "新人入队", Tier = "彩", Category = "战力", Description = "最大上阵人口 +1，立刻获得 1 个完美复制器与 8 金币。" },
            new PvpAugment { Id = "PVP_P2", Name = "对冲基金", Tier = "彩", Category = "经济", Description = "立刻获得 28 金币；利息上限提高至 10 金币。" },
            new PvpAugment { Id = "PVP_P3", Name = "珠光莲花", Tier = "彩", Category = "战力", Description = "全队攻击力 +25%，能力强度 +30%，攻速 +18%。" },
            new PvpAugment { Id = "PVP_P4", Name = "终极军备", Tier = "彩", Category = "装备", Description = "立刻获得 2 件随机进阶装备、1 个重铸炉与 1 个拆卸器。" },
            new PvpAugment { Id = "PVP_P5", Name = "不屈意志", Tier = "彩", Category = "战力", Description = "全队最大生命 +25%；每个单位每场首次低于 35% 生命时获得 30% 最大生命护盾 6 秒并回 20 法力。" },
            new PvpAugment { Id = "PVP_P6", Name = "黄金门票", Tier = "彩", Category = "经济", Description = "立刻获得 10 金币；付费刷新商店费用降至 1 金币，并额外获得 8 次免费刷新。" },
        };

        public static PvpAugment FindAugment(string id) =>
            AllAugments.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.Ordinal));

        public static bool IsAugmentRound(int round) => round == 4 || round == 11 || round == 17; // 2-1, 3-2, 4-2 (classic TFT!)

        public static string AugmentTierForRound(int round, int matchSeed)
        {
            if (round == 4) // 2-1
                return ((matchSeed & 1) == 0) ? "银" : "金";
            if (round == 11) // 3-2
                return "金";
            if (round == 17) // 4-2
                return "彩";
            return null;
        }

        public static int StageNumber(int round)
        {
            if (round <= 3) return 1;
            return 2 + (round - 4) / 6;
        }

        public static int SubRoundNumber(int round)
        {
            if (round <= 3) return Math.Max(1, round);
            return (round - 4) % 6 + 1;
        }

        public static string StageLabel(int round) => $"{StageNumber(round)}-{SubRoundNumber(round)}";

        public static bool IsCreepRound(int round)
        {
            if (round <= 3) return true; // 1-1, 1-2, 1-3
            return SubRoundNumber(round) == 6; // 2-6, 3-6, 4-6, 5-6...
        }

        public static bool IsDraftRound(int round) =>
            round > 3 && SubRoundNumber(round) == 4; // 2-4, 3-4, 4-4, 5-4...

        public static bool IsSupplyRound(int round) => IsCreepRound(round);

        public static PvpRoundScheduleEntry DescribeRound(int round)
        {
            int r = Math.Max(1, round);
            int stage = StageNumber(r);
            int sub = SubRoundNumber(r);
            bool creep = IsCreepRound(r);
            bool draft = IsDraftRound(r);
            bool aug = IsAugmentRound(r);

            string creepTitle = null;
            string loot = null;
            if (creep)
            {
                if (r == 1) { creepTitle = "野怪关 · 巡逻斥候"; loot = "掉落 1 散件 + 2 金币 + 1 拆卸器"; }
                else if (r == 2) { creepTitle = "野怪关 · 哨戒小队"; loot = "掉落 1 散件 + 2 金币"; }
                else if (r == 3) { creepTitle = "野怪关 · 先锋营地"; loot = "掉落 1 散件 + 3 金币"; }
                else if (stage == 2) { creepTitle = "野怪关 · 重装铁壁"; loot = "掉落 2 散件 + 1 重铸炉 + 4 金币"; }
                else if (stage == 3) { creepTitle = "野怪关 · 高台狙术阵"; loot = "掉落 2 散件 + 1 拆卸器 + 4 金币"; }
                else if (stage == 4) { creepTitle = "野怪关 · 精锐小队"; loot = "掉落 1 成品装备 + 1 散件 + 1 复制器 + 4 金币"; }
                else { creepTitle = "野怪关 · 终局卫队"; loot = "掉落 1 成品装备 + 1 散件 + 1 重铸炉 + 6 金币"; }
            }

            return new PvpRoundScheduleEntry
            {
                Round = r,
                Stage = stage,
                SubRound = sub,
                Label = $"{stage}-{sub}",
                Kind = creep ? PvpRoundKind.Creep : draft ? PvpRoundKind.DraftAndPvp : PvpRoundKind.Pvp,
                HasAugment = aug,
                CreepTitle = creepTitle,
                LootSummary = loot
            };
        }

        /// <summary>Builds the neutral PvE creep squad for TFT-style creep rounds (1-1/1-2/1-3/2-6/3-6/4-6/5-6+).</summary>
        public static PvpCreepMember[] BuildCreepSquad(int round)
        {
            int stage = StageNumber(round);
            if (round == 1)
            {
                return new[]
                {
                    new PvpCreepMember { ArtId = "D06", Name = "巡逻先锋", Health = 360, Attack = 28, Armor = 15, MagicResistance = 10, Range = 1.1f, Interval = 1.45f, Col = 14, Row = 2, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D01", Name = "巡逻护卫", Health = 420, Attack = 24, Armor = 20, MagicResistance = 12, Range = 1.1f, Interval = 1.55f, Col = 14, Row = 5, DamageType = "物" },
                };
            }
            if (round == 2)
            {
                return new[]
                {
                    new PvpCreepMember { ArtId = "D02", Name = "哨戒盾卫", Health = 520, Attack = 30, Armor = 24, MagicResistance = 16, Range = 1.1f, Interval = 1.55f, Col = 13, Row = 3, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D04", Name = "哨戒近卫", Health = 460, Attack = 38, Armor = 18, MagicResistance = 14, Range = 1.2f, Interval = 1.35f, Col = 14, Row = 5, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D07", Name = "哨戒弩手", Health = 380, Attack = 36, Armor = 12, MagicResistance = 12, Range = 3.8f, Interval = 1.40f, Col = 17, Row = 3, DamageType = "物" },
                };
            }
            if (round == 3)
            {
                return new[]
                {
                    new PvpCreepMember { ArtId = "D01", Name = "营地重装", Health = 640, Attack = 34, Armor = 28, MagicResistance = 18, Range = 1.1f, Interval = 1.50f, Col = 13, Row = 2, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D03", Name = "营地护盾", Health = 620, Attack = 34, Armor = 26, MagicResistance = 20, Range = 1.1f, Interval = 1.50f, Col = 13, Row = 5, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D05", Name = "营地近卫", Health = 520, Attack = 44, Armor = 20, MagicResistance = 16, Range = 1.3f, Interval = 1.30f, Col = 15, Row = 4, DamageType = "法" },
                    new PvpCreepMember { ArtId = "D08", Name = "营地术师", Health = 440, Attack = 46, Armor = 14, MagicResistance = 24, Range = 3.6f, Interval = 1.55f, Col = 18, Row = 3, DamageType = "法" },
                };
            }
            if (stage == 2) // 2-6 Heavy Defenders (Krugs equivalent)
            {
                return new[]
                {
                    new PvpCreepMember { ArtId = "D01", Name = "铁壁重装·左", Health = 1280, Attack = 56, Armor = 48, MagicResistance = 36, Range = 1.1f, Interval = 1.55f, Col = 13, Row = 2, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D02", Name = "铁壁重装·中", Health = 1420, Attack = 60, Armor = 52, MagicResistance = 38, Range = 1.1f, Interval = 1.55f, Col = 13, Row = 4, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D03", Name = "铁壁重装·右", Health = 1280, Attack = 56, Armor = 48, MagicResistance = 36, Range = 1.1f, Interval = 1.55f, Col = 13, Row = 6, DamageType = "物" },
                };
            }
            if (stage == 3) // 3-6 Ranged Squad (Raptors equivalent)
            {
                return new[]
                {
                    new PvpCreepMember { ArtId = "D04", Name = "高台护卫", Health = 1650, Attack = 78, Armor = 42, MagicResistance = 38, Range = 1.2f, Interval = 1.30f, Col = 13, Row = 3, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D07", Name = "狙击队长", Health = 1180, Attack = 88, Armor = 28, MagicResistance = 28, Range = 4.2f, Interval = 1.25f, Col = 17, Row = 1, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D08", Name = "高台术师", Health = 1150, Attack = 92, Armor = 26, MagicResistance = 42, Range = 4.0f, Interval = 1.40f, Col = 17, Row = 3, DamageType = "法" },
                    new PvpCreepMember { ArtId = "D09", Name = "爆破术师", Health = 1220, Attack = 96, Armor = 26, MagicResistance = 42, Range = 3.8f, Interval = 1.45f, Col = 17, Row = 5, DamageType = "法" },
                    new PvpCreepMember { ArtId = "D12", Name = "凝滞辅助", Health = 1100, Attack = 76, Armor = 28, MagicResistance = 40, Range = 4.0f, Interval = 1.35f, Col = 18, Row = 6, DamageType = "法" },
                };
            }
            if (stage == 4) // 4-6 Elite Squad (Wolves/Herald equivalent)
            {
                return new[]
                {
                    new PvpCreepMember { ArtId = "D22", Name = "精锐前锋", Health = 2450, Attack = 115, Armor = 56, MagicResistance = 48, Range = 1.3f, Interval = 1.25f, Col = 13, Row = 2, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D25", Name = "精锐重盾", Health = 2850, Attack = 105, Armor = 68, MagicResistance = 56, Range = 1.2f, Interval = 1.45f, Col = 13, Row = 5, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D24", Name = "精锐狙击", Health = 1750, Attack = 132, Armor = 38, MagicResistance = 42, Range = 4.4f, Interval = 1.20f, Col = 17, Row = 2, DamageType = "物" },
                    new PvpCreepMember { ArtId = "D10", Name = "精锐医疗", Health = 1650, Attack = 96, Armor = 34, MagicResistance = 48, Range = 4.0f, Interval = 1.60f, Col = 18, Row = 5, DamageType = "治疗" },
                };
            }
            // Stage 5+ Final Guard Squad (Dragon equivalent)
            float extraScale = 1f + Math.Max(0, stage - 5) * 0.25f;
            return new[]
            {
                new PvpCreepMember { ArtId = "D25", Name = "终局盾卫", Health = Mathf.Round(3400 * extraScale), Attack = Mathf.Round(135 * extraScale), Armor = 76, MagicResistance = 64, Range = 1.2f, Interval = 1.40f, Col = 13, Row = 2, DamageType = "物" },
                new PvpCreepMember { ArtId = "D29", Name = "终局近卫", Health = Mathf.Round(3100 * extraScale), Attack = Mathf.Round(150 * extraScale), Armor = 64, MagicResistance = 54, Range = 1.4f, Interval = 1.20f, Col = 13, Row = 5, DamageType = "物" },
                new PvpCreepMember { ArtId = "D22", Name = "终局突击", Health = Mathf.Round(2800 * extraScale), Attack = Mathf.Round(148 * extraScale), Armor = 58, MagicResistance = 52, Range = 1.3f, Interval = 1.20f, Col = 15, Row = 3, DamageType = "物" },
                new PvpCreepMember { ArtId = "D21", Name = "终局术师", Health = Mathf.Round(2350 * extraScale), Attack = Mathf.Round(162 * extraScale), Armor = 44, MagicResistance = 60, Range = 4.4f, Interval = 1.30f, Col = 17, Row = 2, DamageType = "法" },
                new PvpCreepMember { ArtId = "D23", Name = "终局援护", Health = Mathf.Round(2250 * extraScale), Attack = Mathf.Round(125 * extraScale), Armor = 44, MagicResistance = 60, Range = 4.2f, Interval = 1.45f, Col = 18, Row = 5, DamageType = "治疗" },
            };
        }

        public static bool IsRoundCreepProtected(int round) => IsCreepRound(round);

        /// <summary>TFT-referenced stage base damage when losing a PvP combat round.</summary>
        public static int StageBaseDamage(int round)
        {
            if (IsCreepRound(round)) return 0; // Creep rounds deal 0 Tactician HP damage
            int stage = StageNumber(round);
            return stage switch
            {
                1 => 2,
                2 => 4,
                3 => 6,
                4 => 9,
                5 => 12,
                _ => 15
            };
        }

        /// <summary>TFT-referenced surviving enemy unit damage.</summary>
        public static int SurvivingUnitDamage(int survivors)
        {
            if (survivors <= 0) return 0;
            int firstFive = Math.Min(5, survivors) * 2;
            int extra = Math.Max(0, survivors - 5);
            return firstFive + extra;
        }

        public static int ComputeRoundLossDamage(int round, int enemySurvivors) =>
            IsCreepRound(round) ? 0 : StageBaseDamage(round) + SurvivingUnitDamage(enemySurvivors);

        public static int ComputeDrawDamage(int round) =>
            IsCreepRound(round) ? 0 : Math.Max(2, StageBaseDamage(round) / 2);

        public static int BaseRoundGold(int round) => round <= 2 ? 4 : 5;

        public static int StreakBonusGold(int streak)
        {
            if (streak >= 5) return 3;
            if (streak >= 4) return 2;
            if (streak >= 2) return 1;
            return 0;
        }

        public static int InterestGold(int goldBefore, int divisor = 10, int cap = 5)
        {
            if (goldBefore <= 0 || divisor <= 0 || cap <= 0) return 0;
            return Math.Min(cap, goldBefore / divisor);
        }

        /// <summary>
        /// TFT hyperbolic defense mitigation formula:
        /// positive defense -> 100 / (100 + def), negative defense -> 2 - 100 / (100 - def).
        /// </summary>
        public static float DefenseMultiplier(float defense)
        {
            float clamped = Mathf.Clamp(defense, -45f, 260f);
            return clamped >= 0f ? 100f / (100f + clamped) : 2f - 100f / (100f - clamped);
        }

        public static float StarHealthMultiplier(int cost, int star)
        {
            if (cost >= 5 && star >= 3) return 5.4f;
            return star switch
            {
                1 => 1.0f,
                2 => 1.80f,
                3 => 3.24f,
                _ => 4.86f
            };
        }

        public static float StarAttackMultiplier(int cost, int star)
        {
            if (cost >= 5 && star >= 3) return 3.6f;
            return star switch
            {
                1 => 1.0f,
                2 => 1.50f,
                3 => 2.25f,
                _ => 3.15f
            };
        }

        public static float StarDefenseBonus(int star) => star switch
        {
            1 => 0f,
            2 => 6f,
            3 => 14f,
            _ => 22f
        };

        /// <summary>
        /// Computes TFT-calibrated PvP combat stats for any of the 47 recruitable units.
        /// Preserves role identity (tank / melee bruiser / ranged carry / healer / support) while
        /// ensuring smooth 1-to-5 cost scaling so PvP fights play out over 14-30 seconds.
        /// </summary>
        public static PvpUnitStats StatsForUnit(string artOrCardId, int star, int talulahCost = 3)
        {
            var spec = FormationCampaignRules.Find(artOrCardId);
            if (spec == null)
            {
                var cat = FormationUnitCatalog.Find(artOrCardId);
                if (cat != null) spec = FormationCampaignRules.Find(cat.CardId);
            }
            if (spec == null)
            {
                return new PvpUnitStats
                {
                    Id = artOrCardId ?? "UNKNOWN",
                    CardId = "CARD_" + artOrCardId,
                    Name = artOrCardId ?? "未知单位",
                    Cost = 1,
                    Star = Math.Max(1, star),
                    DamageType = "物",
                    IsMelee = true,
                    MaxHealth = 620f * StarHealthMultiplier(1, Math.Max(1, star)),
                    Attack = 54f * StarAttackMultiplier(1, Math.Max(1, star)),
                    Armor = 28f + StarDefenseBonus(Math.Max(1, star)),
                    MagicResistance = 24f + StarDefenseBonus(Math.Max(1, star)),
                    AttackInterval = 1.25f,
                    Range = 1.0f,
                    MoveSpeed = 1.15f,
                    InitialMana = 15f,
                    MaxMana = 60f,
                    ActionSeconds = 0.9f,
                    SkillPowerScalar = 1.0f
                };
            }

            int cost = spec.Id == "TAL" ? Mathf.Clamp(talulahCost, 3, 5) : Mathf.Clamp(spec.Cost, 1, 5);
            int clampedStar = Mathf.Clamp(star, 1, cost == 1 ? 4 : 3);
            bool isHealer = string.Equals(spec.DamageType, "治疗", StringComparison.Ordinal);
            bool isSupport = string.Equals(spec.Role, "辅助", StringComparison.Ordinal) || isHealer;
            bool isMelee = spec.Range <= 1.55f;
            bool isTank = string.Equals(spec.Size, "重", StringComparison.Ordinal) ||
                          string.Equals(spec.Role, "前排", StringComparison.Ordinal) ||
                          spec.Id is "M18" or "M20" or "M27" or "M28" or "M29" or "M33" or "STEAM";

            // TFT base stat anchors by cost (1-star)
            float baseHp = cost switch
            {
                1 => isTank ? 740f : isMelee ? 640f : 520f,
                2 => isTank ? 880f : isMelee ? 760f : 630f,
                3 => isTank ? 1040f : isMelee ? 900f : 750f,
                4 => isTank ? 1220f : isMelee ? 1040f : 880f,
                _ => isTank ? 1440f : isMelee ? 1200f : 1040f
            };
            float baseAtk = cost switch
            {
                1 => isSupport ? 44f : isMelee ? 54f : 52f,
                2 => isSupport ? 54f : isMelee ? 66f : 64f,
                3 => isSupport ? 64f : isMelee ? 78f : 76f,
                4 => isSupport ? 74f : isMelee ? 92f : 88f,
                _ => isSupport ? 84f : isMelee ? 106f : 102f
            };
            float baseArmor = cost switch
            {
                1 => isTank ? 38f : isMelee ? 28f : 20f,
                2 => isTank ? 44f : isMelee ? 34f : 24f,
                3 => isTank ? 50f : isMelee ? 38f : 28f,
                4 => isTank ? 58f : isMelee ? 44f : 32f,
                _ => isTank ? 66f : isMelee ? 50f : 38f
            };
            float baseMr = cost switch
            {
                1 => isTank ? 34f : isMelee ? 26f : 22f,
                2 => isTank ? 40f : isMelee ? 30f : 26f,
                3 => isTank ? 46f : isMelee ? 36f : 30f,
                4 => isTank ? 52f : isMelee ? 42f : 36f,
                _ => isTank ? 60f : isMelee ? 48f : 42f
            };

            // Preserve unit-specific individuality within ±16% of cost/role baseline
            float refPvEHp = cost switch { 1 => 500f, 2 => 750f, 3 => 1000f, 4 => 1060f, _ => 1220f };
            float refPvEAtk = cost switch { 1 => 50f, 2 => 100f, 3 => 195f, 4 => 250f, _ => 420f };
            float hpTilt = Mathf.Clamp(spec.Health / refPvEHp, 0.85f, 1.18f);
            float atkTilt = Mathf.Clamp(spec.Attack / refPvEAtk, 0.84f, 1.18f);
            float armorTilt = Mathf.Clamp(0.85f + spec.Armor * 0.008f, 0.85f, 1.22f);
            float mrTilt = Mathf.Clamp(0.85f + spec.MagicResistance * 0.008f, 0.85f, 1.22f);

            // Normalized TFT attack cadence (0.90s - 1.75s)
            float interval = spec.Interval <= 0.05f
                ? 0f
                : Mathf.Clamp(spec.Interval * 0.62f, 0.85f, 1.75f);

            // Unified TFT mana pool (40 - 95)
            bool attackRec = string.Equals(spec.Recovery, "攻击", StringComparison.Ordinal);
            float maxMana;
            float initMana;
            if (spec.RequiredSP <= 0.1f)
            {
                maxMana = 0f;
                initMana = 0f;
            }
            else if (attackRec)
            {
                maxMana = Mathf.Clamp(spec.RequiredSP * 11f, 35f, 65f);
                initMana = Mathf.Clamp(spec.InitialSP * 8f, 0f, maxMana * 0.45f);
            }
            else
            {
                maxMana = Mathf.Clamp(spec.RequiredSP * 2.8f, 45f, 95f);
                initMana = Mathf.Clamp(spec.InitialSP * 2.2f, 0f, maxMana * 0.55f);
            }

            float range = Mathf.Clamp(spec.Range <= 0.1f ? 1.0f : spec.Range * 1.15f, 1.0f, 5.2f);
            float moveSpeed = Mathf.Clamp(spec.MoveSpeed * 1.55f, 0.85f, 2.0f);
            float actionSec = Mathf.Clamp(spec.ActionSeconds <= 0.05f ? 0.8f : spec.ActionSeconds * 0.72f, 0.45f, 1.45f);

            float hpMult = StarHealthMultiplier(cost, clampedStar);
            float atkMult = StarAttackMultiplier(cost, clampedStar);
            float defBonus = StarDefenseBonus(clampedStar);

            // Skill power scalar grows subtly with star so 3-star casters feel impactful like TFT
            float skillScalar = clampedStar switch
            {
                1 => 1.0f,
                2 => 1.12f,
                3 => cost >= 5 ? 1.85f : 1.32f,
                _ => 1.50f
            };

            return new PvpUnitStats
            {
                Id = spec.Id,
                CardId = spec.CardId,
                Name = spec.Name,
                Cost = cost,
                Star = clampedStar,
                DamageType = spec.DamageType,
                IsTank = isTank,
                IsMelee = isMelee,
                IsSupport = isSupport,
                IsHealer = isHealer,
                MaxHealth = Mathf.Round(baseHp * hpTilt * hpMult),
                Attack = Mathf.Round(baseAtk * atkTilt * atkMult),
                Armor = Mathf.Round(baseArmor * armorTilt + defBonus),
                MagicResistance = Mathf.Round(baseMr * mrTilt + defBonus),
                AttackInterval = interval,
                Range = range,
                MoveSpeed = moveSpeed,
                InitialMana = Mathf.Round(initMana),
                MaxMana = Mathf.Round(maxMana),
                ActionSeconds = actionSec,
                SkillPowerScalar = skillScalar
            };
        }

        /// <summary>Mirrors a local left-side deployment anchor (0..9) onto the right-side mirrored zone (12..21).</summary>
        public static Vector2 MirrorDeploymentPosition(Vector2 leftAnchor, Vector2Int footprint)
        {
            float mirrorX = (FormationBattleModel.Width - footprint.x) - leftAnchor.x;
            return new Vector2(Mathf.Clamp(mirrorX, FormationBattleModel.DeploymentColumns + 2, FormationBattleModel.Width - footprint.x),
                Mathf.Clamp(leftAnchor.y, 0, FormationBattleModel.Height - footprint.y));
        }

        /// <summary>Converts a deployment anchor + footprint into centered board coordinates.</summary>
        public static Vector2 AnchorToCenter(Vector2 anchor, Vector2Int footprint) =>
            new Vector2(anchor.x + (footprint.x - 1) * 0.5f, anchor.y + (footprint.y - 1) * 0.5f);
    }
}
