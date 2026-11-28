using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public enum FormationTrainingStat { Attack, Health, Protection, Recovery, Revival }

    [Flags]
    internal enum FormationSpecialty { None = 0, LastStand = 1, StreakBonus = 2 }

    public readonly struct FormationTrainingBonuses
    {
        public float AttackPercent { get; }
        public float HealthPercent { get; }
        public float DamageReduction { get; }
        public float RecoveryPercent { get; }
        public float ReviveSecondsReduction { get; }
        internal bool LastStand { get; }
        internal bool StreakBonus { get; }

        internal FormationTrainingBonuses(int[] ranks, FormationSpecialty specialties)
        {
            AttackPercent = ranks[(int)FormationTrainingStat.Attack] * .02f;
            HealthPercent = ranks[(int)FormationTrainingStat.Health] * .03f;
            DamageReduction = ranks[(int)FormationTrainingStat.Protection] * .015f;
            RecoveryPercent = ranks[(int)FormationTrainingStat.Recovery] * .03f;
            ReviveSecondsReduction = ranks[(int)FormationTrainingStat.Revival] * .25f;
            LastStand = (specialties & FormationSpecialty.LastStand) != 0;
            StreakBonus = (specialties & FormationSpecialty.StreakBonus) != 0;
        }
    }

    public sealed class FormationDifficultyRecord
    {
        public string BestGrade => FormationDifficultyProgress.GradeFor(BestSquadHP);
        public int BestSquadHP { get; }
        public int BestPoints => FormationDifficultyProgress.PointsFor(BestSquadHP);
        public string LastGrade => LastWon ? FormationDifficultyProgress.GradeFor(LastSquadHP) : null;
        public int LastSquadHP { get; }
        public bool LastWon { get; }
        public IReadOnlyList<string> LastTags { get; }

        internal FormationDifficultyRecord(int bestSquadHP, int lastSquadHP, bool lastWon, string[] lastTags)
        {
            BestSquadHP = bestSquadHP;
            LastSquadHP = lastSquadHP;
            LastWon = lastWon;
            LastTags = Array.AsReadOnly(lastTags);
        }
    }

    public sealed class FormationDifficultyResult
    {
        public int Difficulty { get; }
        public bool Won { get; }
        public int SquadHP { get; }
        public string Grade => Won ? FormationDifficultyProgress.GradeFor(SquadHP) : null;
        public int PointsAwarded { get; }
        public int HighestUnlocked { get; }
        public int? UnlockedDifficulty { get; }
        public IReadOnlyList<FormationDifficultyTag> Tags { get; }

        internal FormationDifficultyResult(int difficulty, bool won, int squadHP, int pointsAwarded,
            int highestUnlocked, int? unlockedDifficulty, IReadOnlyList<FormationDifficultyTag> tags)
        {
            Difficulty = difficulty;
            Won = won;
            SquadHP = squadHP;
            PointsAwarded = pointsAwarded;
            HighestUnlocked = highestUnlocked;
            UnlockedDifficulty = unlockedDifficulty;
            Tags = tags;
        }
    }

    /// <summary>Permanent scores and training purchased with the sum of each difficulty's best score.</summary>
    public sealed class FormationDifficultyProgress
    {
        const string SaveKey = "formation.difficulty.progress.v1";
        public const int MaxDifficulty = FormationDifficulty.MaxLevel;
        static readonly int[] RankCosts = { 2, 3, 4, 5, 6 };
        public const int MaxTrainingRank = 5;
        internal const int FirstSpecialtyThreshold = 50;
        internal const int SecondSpecialtyThreshold = 100;
        public static IReadOnlyList<FormationTrainingStat> TrainingStats { get; } = Array.AsReadOnly(new[]
        {
            FormationTrainingStat.Attack, FormationTrainingStat.Health, FormationTrainingStat.Protection,
            FormationTrainingStat.Recovery, FormationTrainingStat.Revival
        });

        [Serializable]
        sealed class SavedRecord
        {
            public bool Attempted;
            public int BestSquadHP;
            public int LastSquadHP;
            public bool LastWon;
            public string[] LastTags = Array.Empty<string>();
        }

        [Serializable]
        sealed class SaveData
        {
            public int[] TrainingRanks = new int[TrainingStats.Count];
            public FormationSpecialty Specialties;
            public SavedRecord[] Records = new SavedRecord[MaxDifficulty];
        }

        readonly SaveData data;
        readonly bool persistent;

        public FormationDifficultyProgress() : this(new SaveData(), false) { }

        FormationDifficultyProgress(SaveData data, bool persistent)
        {
            this.data = data;
            this.persistent = persistent;
        }

        public int HighestUnlocked
        {
            get
            {
                int difficulty = 1;
                while (difficulty < MaxDifficulty && data.Records[difficulty - 1]?.BestSquadHP > 0)
                    difficulty++;
                return difficulty;
            }
        }

        public int AvailablePoints => EarnedPoints - SpentPoints;
        public FormationTrainingBonuses Training => new FormationTrainingBonuses(data.TrainingRanks, data.Specialties);
        int EarnedPoints => data.Records.Sum(record => PointsFor(record?.BestSquadHP ?? 0));
        internal int SpentPoints => data.TrainingRanks.Sum(rank => RankCosts.Take(rank).Sum());
        internal int SpecialtyCapacity => SpentPoints switch
        {
            >= SecondSpecialtyThreshold => 2,
            >= FirstSpecialtyThreshold => 1,
            _ => 0
        };

        public static FormationDifficultyProgress Load()
        {
            SaveData saved = null;
            string json = PlayerPrefs.GetString(SaveKey);
            if (!string.IsNullOrEmpty(json))
            {
                try { saved = JsonUtility.FromJson<SaveData>(json); }
                catch (ArgumentException exception)
                {
                    Debug.LogWarning($"无法读取棋盘难度存档。{exception.Message}");
                }
            }
            var progress = new FormationDifficultyProgress(new SaveData(), true);
            progress.Restore(saved);
            return progress;
        }

        public void Save()
        {
            if (!persistent) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        void Restore(SaveData saved)
        {
            if (saved == null) return;

            var records = saved.Records ?? Array.Empty<SavedRecord>();
            for (int index = 0; index < Math.Min(records.Length, MaxDifficulty); index++)
            {
                var record = records[index];
                if (record == null || !record.Attempted) break;
                record.BestSquadHP = Math.Clamp(record.BestSquadHP, 0, 100);
                record.LastSquadHP = Math.Clamp(record.LastSquadHP, 0, 100);
                record.LastWon &= record.LastSquadHP > 0;
                record.LastTags ??= Array.Empty<string>();
                data.Records[index] = record;
                if (record.BestSquadHP == 0) break;
            }

            var ranks = saved.TrainingRanks ?? Array.Empty<int>();
            for (int index = 0; index < Math.Min(ranks.Length, TrainingStats.Count); index++)
                data.TrainingRanks[index] = Math.Clamp(ranks[index], 0, MaxTrainingRank);
            if (SpentPoints > EarnedPoints) Array.Clear(data.TrainingRanks, 0, data.TrainingRanks.Length);
            var specialties = saved.Specialties & (FormationSpecialty.LastStand | FormationSpecialty.StreakBonus);
            if (CountSpecialties(specialties) <= SpecialtyCapacity)
                data.Specialties = specialties;
        }

        public bool CanPlay(int difficulty) => difficulty >= 1 && difficulty <= HighestUnlocked;

        public FormationDifficultyRecord RecordFor(int difficulty)
        {
            if (difficulty < 1 || difficulty > MaxDifficulty) return null;
            var record = data.Records[difficulty - 1];
            return record == null ? null : new FormationDifficultyRecord(record.BestSquadHP, record.LastSquadHP,
                record.LastWon, record.LastTags);
        }

        public int Ranks(FormationTrainingStat stat) => data.TrainingRanks[(int)stat];

        public bool TryUpgrade(FormationTrainingStat stat)
        {
            int rank = Ranks(stat);
            int cost = TrainingUpgradeCost(rank);
            if (cost == 0 || cost > AvailablePoints) return false;
            data.TrainingRanks[(int)stat] = rank + 1;
            Save();
            return true;
        }

        static int CountSpecialties(FormationSpecialty specialties) => specialties switch
        {
            FormationSpecialty.None => 0,
            FormationSpecialty.LastStand or FormationSpecialty.StreakBonus => 1,
            _ => 2
        };

        internal bool HasSpecialty(FormationSpecialty specialty) => (data.Specialties & specialty) != 0;

        internal bool TryEnableSpecialty(FormationSpecialty specialty)
        {
            if (specialty is not (FormationSpecialty.LastStand or FormationSpecialty.StreakBonus) ||
                HasSpecialty(specialty) || CountSpecialties(data.Specialties) >= SpecialtyCapacity)
                return false;

            data.Specialties |= specialty;
            Save();
            return true;
        }

        public void ResetTraining()
        {
            Array.Clear(data.TrainingRanks, 0, data.TrainingRanks.Length);
            data.Specialties = FormationSpecialty.None;
            Save();
        }

        public static int TrainingUpgradeCost(int currentRank) =>
            currentRank >= 0 && currentRank < MaxTrainingRank ? RankCosts[currentRank] : 0;

        public static string TrainingName(FormationTrainingStat stat) => stat switch
        {
            FormationTrainingStat.Attack => "火力",
            FormationTrainingStat.Health => "体魄",
            FormationTrainingStat.Protection => "防护",
            FormationTrainingStat.Recovery => "救护",
            FormationTrainingStat.Revival => "复归",
            _ => throw new ArgumentOutOfRangeException(nameof(stat))
        };

        public static string TrainingBonusText(FormationTrainingStat stat, int rank) =>
            $"{TrainingBonusLabel(stat)} {TrainingBonusValue(stat, rank)}";

        internal static string TrainingBonusLabel(FormationTrainingStat stat) => stat switch
        {
            FormationTrainingStat.Attack => "攻击力",
            FormationTrainingStat.Health => "本体最大生命",
            FormationTrainingStat.Protection => "受到的最终伤害减少",
            FormationTrainingStat.Recovery => "所受治疗与护盾量",
            FormationTrainingStat.Revival => "常规复活时间缩短",
            _ => throw new ArgumentOutOfRangeException(nameof(stat))
        };

        internal static string TrainingBonusValue(FormationTrainingStat stat, int rank) => stat switch
        {
            FormationTrainingStat.Attack => $"+{rank * 2}%",
            FormationTrainingStat.Health => $"+{rank * 3}%",
            FormationTrainingStat.Protection => $"{rank * 1.5f:0.#}%",
            FormationTrainingStat.Recovery => $"+{rank * 3}%",
            FormationTrainingStat.Revival => $"{rank * .25f:0.##} 秒",
            _ => throw new ArgumentOutOfRangeException(nameof(stat))
        };

        public static string GradeFor(int squadHP) => squadHP switch
        {
            >= 100 => "S",
            >= 85 => "A",
            >= 65 => "B",
            > 0 => "C",
            _ => null
        };

        internal static int PointsFor(int squadHP) => GradeFor(squadHP) switch
        {
            "S" => 5,
            "A" => 4,
            "B" => 3,
            "C" => 2,
            _ => 0
        };

        internal FormationDifficultyResult Finish(int difficulty, bool won, int squadHP,
            IReadOnlyList<FormationDifficultyTag> tags)
        {
            if (!CanPlay(difficulty)) throw new ArgumentOutOfRangeException(nameof(difficulty));

            int previouslyUnlocked = HighestUnlocked;
            var record = data.Records[difficulty - 1] ??= new SavedRecord();
            int previousPoints = PointsFor(record.BestSquadHP);
            squadHP = Math.Clamp(squadHP, 0, 100);
            won &= squadHP > 0;
            record.Attempted = true;
            record.LastWon = won;
            record.LastSquadHP = squadHP;
            record.LastTags = tags.Select(tag => $"{tag.Name}（强度 {tag.Strength}）").ToArray();
            if (won) record.BestSquadHP = Math.Max(record.BestSquadHP, squadHP);
            int highestUnlocked = HighestUnlocked;
            Save();
            return new FormationDifficultyResult(difficulty, won, squadHP, PointsFor(record.BestSquadHP) - previousPoints,
                highestUnlocked, highestUnlocked > previouslyUnlocked ? highestUnlocked : (int?)null, tags);
        }
    }
}
