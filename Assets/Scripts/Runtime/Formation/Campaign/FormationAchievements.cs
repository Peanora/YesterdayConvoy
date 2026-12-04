using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    // Appending IDs preserves existing PlayerPrefs unlocks if the catalog is rearranged.
    internal enum FormationAchievementId
    {
        FirstWin = 1, FirstPlaneBoss, CampaignClear, PerfectClear,
        FullInterest, WinningStreak, EightSeats, SpendAfterSaving, LastPurchase,
        OneCostStar, ThreeTraits, BadgeTier, RosterPivot, CraftedGear, GearTransfer,
        Foresight, Miracle, Talulah, FiveCostStar,
        AllPlaneBosses, DifficultyTen, DifficultyTwenty,
        LockedOffer, CopierPromotion, SupplyRoster, PopulationGear, PrepaidArms,
        IberianOaths, TalulahEnhancement, MaxEncounter,
        BuyFromFullReserve, UnrolledOpening, TrainingPayouts, LoanBoss, MilitaryTrades,
        StartingRoster, AllCosts, AllTwoStars, ThreeEquipped, CustomGuide,
        IceBreak, EmberSkill, ThirdHandoff, WisadelSkills, SteamGate, SuiChessClaw, ResonanceStrike,
        NoTrainingClear, LowCostFinale, LastSecondsGate, RecoverAndClear,
        MapBossWins, PreplanBossWins, AdvancedGearCollection
    }

    internal sealed class FormationAchievementDefinition
    {
        internal FormationAchievementId Id { get; }
        internal string Title { get; }
        internal string Requirement { get; }
        internal string Category { get; }

        internal FormationAchievementDefinition(FormationAchievementId id, string title, string requirement, string category)
        {
            Id = id;
            Title = title;
            Requirement = requirement;
            Category = category;
        }
    }

    internal static class FormationAchievements
    {
        internal static IReadOnlyList<FormationAchievementDefinition> All { get; } = Array.AsReadOnly(new[]
        {
            Entry(FormationAchievementId.FirstWin, "征程", "先下一城", "首次赢下一场计分战斗。"),
            Entry(FormationAchievementId.FirstPlaneBoss, "征程", "第一面战报", "首次赢下第一位面首领战（1-9）。"),
            Entry(FormationAchievementId.CampaignClear, "征程", "铁轮过境", "首次完成正式挑战，赢下第三位面终局。"),
            Entry(FormationAchievementId.PerfectClear, "征程", "满额交卷", "以 100 点队伍生命完成正式挑战，获得 S 评级。"),
            Entry(FormationAchievementId.FullInterest, "运营", "账上有底", "赢下一场计分战斗，并实领该场的满额利息。"),
            Entry(FormationAchievementId.WinningStreak, "运营", "连胜有本钱", "同一局连续赢下六场计分战斗。"),
            Entry(FormationAchievementId.EightSeats, "运营", "八席开张", "以至少 8 级商店和 8 名上阵角色开战，赢下一场计分战斗。"),
            Entry(FormationAchievementId.SpendAfterSaving, "运营", "该花就花", "连赢三场计分战斗并场场吃满利息。下一场计分战斗前，在整备中付费升一级或买牌合成三星及以上角色，再以低于上限的实领利息赢下该场。"),
            Entry(FormationAchievementId.LastPurchase, "运营", "最后一手", "在战前整备买牌合出三星及以上角色，让其上阵，并以 0 或 1 金币开战、赢下该场计分战斗。"),
            Entry(FormationAchievementId.OneCostStar, "阵容", "小将当家", "以一名当前为 1 费、至少三星的角色首发，赢下任一位面首领战。"),
            Entry(FormationAchievementId.ThreeTraits, "阵容", "三路合兵", "开战时，仅靠上阵角色激活至少三条各有两名或以上成员的羁绊，并赢下该场计分战斗。"),
            Entry(FormationAchievementId.BadgeTier, "阵容", "一枚补位", "让一枚已佩戴的徽章将一条已激活的羁绊推高一档，并赢下该场计分战斗。"),
            Entry(FormationAchievementId.RosterPivot, "阵容", "临阵换班", "连续赢下两场计分战斗。第二场上阵至少三种上一场未上阵的角色，并由至少两名上阵角色激活一条新的羁绊。"),
            Entry(FormationAchievementId.CraftedGear, "阵容", "两件成器", "用两件基础装备合成进阶装备，并在同局带着这件成品上阵赢下一场计分战斗。"),
            Entry(FormationAchievementId.GearTransfer, "阵容", "装备交接", "用拆卸器卸下上一场计分战斗上阵角色的进阶装备。把同一件装备交给另一种角色，带着它上阵赢下下一场计分战斗。"),
            Entry(FormationAchievementId.Foresight, "招牌打法", "远见成局", "使远见达到 325 层，同时持有至少三种二星及以上远见成员，开启全店折扣。"),
            Entry(FormationAchievementId.Miracle, "招牌打法", "奇迹续杯", "使奇迹达到 325 层并持有至少两种成员，消耗一次免费刷新，并由奇迹返还一次。"),
            Entry(FormationAchievementId.Talulah, "招牌打法", "黑蛇登场", "同局将塔露拉从三费升至四费，再升至五费，让五费形态上阵赢下任一位面首领战。"),
            Entry(FormationAchievementId.FiveCostStar, "招牌打法", "王牌落子", "带一名当前为 5 费、至少三星的角色上阵，赢下一场计分战斗。"),
            Entry(FormationAchievementId.AllPlaneBosses, "挑战", "三面告捷", "同一局赢下三个首领节点（1-9、2-7 和 3-7）。"),
            Entry(FormationAchievementId.DifficultyTen, "挑战", "十号战令", "完成难度 10 或以上的正式挑战。"),
            Entry(FormationAchievementId.DifficultyTwenty, "挑战", "二十号战令", "完成难度 20 的正式挑战。"),
            Entry(FormationAchievementId.LockedOffer, "运营", "留牌过夜", "锁定商店并跨到下一节点，购买保留下来的原商品。让该角色上阵，赢下购入后的第一场计分战斗。"),
            Entry(FormationAchievementId.CopierPromotion, "阵容", "差这一张", "用完美复制器将一名角色直接合成三星，随后带该角色上阵赢一场计分战斗。"),
            Entry(FormationAchievementId.SupplyRoster, "阵容", "一路补员", "从三个位面各自的补给中实际领到一种不同角色，让这三种角色一同上阵赢下终局。"),
            Entry(FormationAchievementId.PopulationGear, "阵容", "编外一席", "合成一件人口装备，在首领战中用到这件装备增加的人口位，并赢下该战。"),
            Entry(FormationAchievementId.PrepaidArms, "招牌打法", "先发军械", "让一名上阵角色穿戴军械预付发放的那件成品，赢下 1-9。"),
            Entry(FormationAchievementId.IberianOaths, "招牌打法", "临战改誓", "同一局使用两套不同的伊比利亚誓约，各赢一场计分战斗。誓约顺序调换仍算同一套。"),
            Entry(FormationAchievementId.TalulahEnhancement, "招牌打法", "旧火长明", "让塔露拉在三费或四费时选择永久强化，培养到至少三星并上阵赢下一场首领战。"),
            Entry(FormationAchievementId.MaxEncounter, "挑战", "押上筹码", "以四档难度赢下一场遭遇战。"),
            Entry(FormationAchievementId.BuyFromFullReserve, "运营", "挤挤有位", "备战席十格已满时，成功买入一张卡，直接合成并腾出至少一个备战位。"),
            Entry(FormationAchievementId.UnrolledOpening, "运营", "顺牌开局", "第一位面没有付费刷新商店，带至少两名二星及以上角色赢下 1-9。"),
            Entry(FormationAchievementId.TrainingPayouts, "运营", "把经验领完", "选定进阶训练，实际领齐三次各 12 点经验，再完成正式挑战。"),
            Entry(FormationAchievementId.LoanBoss, "运营", "欠条未干", "选定高额授信后，赢下第一场首领战。开战时比选战备时至少多上阵一名角色，且该场实际扣款偿债。"),
            Entry(FormationAchievementId.MilitaryTrades, "运营", "行商两笔账", "同一局在两个不同位面完成行商军需交易，两次选用不同选项。"),
            Entry(FormationAchievementId.StartingRoster, "阵容", "原班人马", "开局领取的三种角色全都上阵并赢下 1-9。升星仍算同一角色。"),
            Entry(FormationAchievementId.AllCosts, "阵容", "五档齐发", "开战阵容覆盖一费至五费五档角色，并赢下任一位面首领战。"),
            Entry(FormationAchievementId.AllTwoStars, "阵容", "全员两星", "至少上阵七名角色，且全员达到二星或更高，赢下终局。"),
            Entry(FormationAchievementId.ThreeEquipped, "阵容", "三人成装", "三名不同上阵角色各穿至少一件普通进阶装备，并赢下一场计分战斗。"),
            Entry(FormationAchievementId.CustomGuide, "阵容", "自己写的阵", "进入第二位面前选定自编攻略，以当时的主 C 和至少五名其他成型角色上阵赢下终局。"),
            Entry(FormationAchievementId.IceBreak, "招牌打法", "破冰号角", "计分战斗中，破冰重锤下的凿冰人用主技实际消耗守军冻结并造成伤害。"),
            Entry(FormationAchievementId.EmberSkill, "招牌打法", "火种过手", "计分战斗中，深池角色实际接收守军死亡掉落的余烬，并用它强化一次实际造成伤害的主技。"),
            Entry(FormationAchievementId.ThirdHandoff, "招牌打法", "接住第三棒", "同一场计分战斗中，接棒者从三种不同队友处获得接力，再用主技造成伤害。"),
            Entry(FormationAchievementId.WisadelSkills, "招牌打法", "三式换弹", "同一局内用维维美的三种技能分别实际造成伤害，并各赢一场计分战斗。"),
            Entry(FormationAchievementId.SteamGate, "招牌打法", "铁足开门", "让合体后的蒸汽骑士首先进入蓝门，赢下一场计分战斗。"),
            Entry(FormationAchievementId.SuiChessClaw, "招牌打法", "落子见岁", "计分战斗中，让一星或二星岁消耗易提供的棋势，并在手选且不同于岁部署格的画境中心落爪造成伤害。"),
            Entry(FormationAchievementId.ResonanceStrike, "招牌打法", "余响落刃", "计分战斗中，至少八层成长的裂兽用同频异响触发重斩，实际扣除守军生命。"),
            Entry(FormationAchievementId.NoTrainingClear, "挑战", "白手通关", "开局没有任何训练或专项，在难度 5 或以上完成正式挑战。"),
            Entry(FormationAchievementId.LowCostFinale, "挑战", "轻装过境", "终局至少上阵六名角色，所有上阵角色均为一至三费，并赢下终局。"),
            Entry(FormationAchievementId.LastSecondsGate, "挑战", "压线过门", "限时计分战斗的最后五秒实际进入蓝门并获胜。"),
            Entry(FormationAchievementId.RecoverAndClear, "挑战", "补阵再战", "失利后，下一场计分战斗更换上阵名单或提高上阵角色星级并获胜，最终完成本局挑战。"),
            Entry(FormationAchievementId.MapBossWins, "征程", "五城留印", "跨局累计在五张不同的地图上赢下对应位面的首领战。"),
            Entry(FormationAchievementId.PreplanBossWins, "征程", "三案可行", "跨局用三份不同的开局战略预案赢下 1-9。"),
            Entry(FormationAchievementId.AdvancedGearCollection, "征程", "军械图册", "在正式挑战中通过合成或奖励实际获得六种普通进阶装备，按种类累计。")
        });

        static readonly Dictionary<FormationAchievementId, FormationAchievementDefinition> byId = All.ToDictionary(entry => entry.Id);

        static FormationAchievementDefinition Entry(FormationAchievementId id, string category, string title, string requirement) =>
            new FormationAchievementDefinition(id, title, requirement, category);

        internal static FormationAchievementDefinition Find(FormationAchievementId id) => byId.GetValueOrDefault(id);
    }

    [Serializable]
    internal sealed class FormationAchievementRecord
    {
        [SerializeField] FormationAchievementId id;
        [SerializeField] int difficulty;
        [SerializeField] long awardedUtcTicks;

        internal FormationAchievementId Id => id;
        internal int Difficulty => difficulty;
        internal long AwardedUtcTicks => awardedUtcTicks;
        internal bool Historical => awardedUtcTicks == 0;
        internal string EarnedDate => Historical ? null : new DateTime(awardedUtcTicks, DateTimeKind.Utc)
            .ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        internal FormationAchievementRecord(FormationAchievementId id, int difficulty, long awardedUtcTicks)
        {
            this.id = id;
            this.difficulty = difficulty;
            this.awardedUtcTicks = awardedUtcTicks;
        }
    }

    internal sealed class FormationAchievementArchive
    {
        internal const string SaveKey = "YesterdayConvoy.FormationAchievements.v1";

        [Serializable]
        sealed class SaveFile
        {
            public FormationAchievementRecord[] Records;
            public string[] Maps, Preplans, AdvancedGear;
        }

        readonly Dictionary<FormationAchievementId, FormationAchievementRecord> records = new();
        readonly HashSet<string> maps = new(StringComparer.Ordinal);
        readonly HashSet<string> preplans = new(StringComparer.Ordinal);
        readonly HashSet<string> advancedGear = new(StringComparer.Ordinal);
        readonly bool persistent;

        internal FormationAchievementArchive(string json = null) : this(json, false) { }

        FormationAchievementArchive(string json, bool persistent)
        {
            this.persistent = persistent;
            if (string.IsNullOrWhiteSpace(json)) return;
            SaveFile file;
            try { file = JsonUtility.FromJson<SaveFile>(json); }
            catch (ArgumentException) { return; }
            if (file == null) return;
            RestoreProgress(maps, file.Maps);
            RestoreProgress(preplans, file.Preplans);
            RestoreProgress(advancedGear, file.AdvancedGear);
            foreach (var record in file.Records ?? Array.Empty<FormationAchievementRecord>())
            {
                if (record != null && FormationAchievements.Find(record.Id) != null &&
                    record.Difficulty >= 1 && record.Difficulty <= FormationDifficulty.MaxLevel &&
                    record.AwardedUtcTicks >= 0 && record.AwardedUtcTicks <= DateTime.MaxValue.Ticks)
                    records.TryAdd(record.Id, record);
            }
        }

        internal int Count => records.Count;
        internal IReadOnlyList<FormationAchievementRecord> Recent => records.Values
            .OrderByDescending(record => record.AwardedUtcTicks).ThenBy(record => record.Id).ToArray();
        internal FormationAchievementRecord Get(FormationAchievementId id) => records.GetValueOrDefault(id);

        internal static FormationAchievementArchive Load(FormationDifficultyProgress progress)
        {
            var archive = new FormationAchievementArchive(PlayerPrefs.GetString(SaveKey), true);
            archive.Backfill(progress);
            return archive;
        }

        internal string Serialize() => JsonUtility.ToJson(new SaveFile
        {
            Records = records.Values.OrderBy(record => record.Id).ToArray(),
            Maps = maps.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            Preplans = preplans.OrderBy(key => key, StringComparer.Ordinal).ToArray(),
            AdvancedGear = advancedGear.OrderBy(key => key, StringComparer.Ordinal).ToArray()
        });

        static void RestoreProgress(HashSet<string> entries, string[] stored)
        {
            if (stored != null) entries.UnionWith(stored.Where(key => !string.IsNullOrWhiteSpace(key)));
        }

        HashSet<string> ProgressEntries(FormationAchievementId id) => id switch
        {
            FormationAchievementId.MapBossWins => maps,
            FormationAchievementId.PreplanBossWins => preplans,
            FormationAchievementId.AdvancedGearCollection => advancedGear,
            _ => null
        };

        internal int Progress(FormationAchievementId id) => ProgressEntries(id)?.Count ?? 0;

        internal bool AdvanceProgress(FormationAchievementId id, string key, int difficulty)
        {
            if (string.IsNullOrEmpty(key) || ProgressEntries(id) is not { } entries || !entries.Add(key)) return false;
            int target = id switch
            {
                FormationAchievementId.MapBossWins => 5,
                FormationAchievementId.PreplanBossWins => 3,
                FormationAchievementId.AdvancedGearCollection => 6,
                _ => throw new ArgumentOutOfRangeException(nameof(id))
            };
            bool unlocked = entries.Count >= target && Add(id, difficulty, DateTime.UtcNow.Ticks);
            Save();
            return unlocked;
        }

        internal void Backfill(FormationDifficultyProgress progress)
        {
            if (progress == null) return;
            bool changed = false;
            for (int difficulty = 1; difficulty <= FormationDifficulty.MaxLevel; difficulty++)
            {
                var record = progress.RecordFor(difficulty);
                if (record == null || record.BestSquadHP <= 0) continue;
                changed |= Add(FormationAchievementId.CampaignClear, difficulty, 0);
                if (record.BestGrade == "S") changed |= Add(FormationAchievementId.PerfectClear, difficulty, 0);
                if (difficulty >= 10) changed |= Add(FormationAchievementId.DifficultyTen, difficulty, 0);
                if (difficulty == FormationDifficulty.MaxLevel) changed |= Add(FormationAchievementId.DifficultyTwenty, difficulty, 0);
            }
            if (changed) Save();
        }

        internal IReadOnlyList<FormationAchievementId> Award(IEnumerable<FormationAchievementId> achievements, int difficulty)
        {
            long earnedAt = DateTime.UtcNow.Ticks;
            var newlyAwarded = new List<FormationAchievementId>();
            foreach (var id in achievements)
                if (Add(id, difficulty, earnedAt)) newlyAwarded.Add(id);
            if (newlyAwarded.Count > 0) Save();
            return newlyAwarded;
        }

        bool Add(FormationAchievementId id, int difficulty, long awardedAt) =>
            !records.ContainsKey(id) && records.TryAdd(id, new FormationAchievementRecord(id, difficulty, awardedAt));

        void Save()
        {
            if (!persistent) return;
            PlayerPrefs.SetString(SaveKey, Serialize());
            PlayerPrefs.Save();
        }
    }
}
