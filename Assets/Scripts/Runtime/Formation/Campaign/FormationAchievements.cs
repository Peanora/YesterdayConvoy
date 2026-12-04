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
        AllPlaneBosses, DifficultyTen, DifficultyTwenty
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
            Entry(FormationAchievementId.DifficultyTwenty, "挑战", "二十号战令", "完成难度 20 的正式挑战。")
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
        }

        readonly Dictionary<FormationAchievementId, FormationAchievementRecord> records = new();
        readonly bool persistent;

        internal FormationAchievementArchive(string json = null) : this(json, false) { }

        FormationAchievementArchive(string json, bool persistent)
        {
            this.persistent = persistent;
            if (string.IsNullOrWhiteSpace(json)) return;
            SaveFile file;
            try { file = JsonUtility.FromJson<SaveFile>(json); }
            catch (ArgumentException) { return; }
            if (file?.Records == null) return;
            foreach (var record in file.Records)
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
            Records = records.Values.OrderBy(record => record.Id).ToArray()
        });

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
