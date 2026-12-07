using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    [Serializable]
    public sealed class FormationMatchUnitRecord
    {
        public string CardId;
        public string ArtId;
        public string Name;
        public int Cost;
        public int Star;
        public string[] EquipmentKeys = Array.Empty<string>();
    }

    [Serializable]
    public sealed class FormationMatchTraitRecord
    {
        public string Id;
        public string Name;
        public int Count;
        public int ActiveLevel;
        public int Grade;
    }

    [Serializable]
    public sealed class FormationMatchDamageRecord
    {
        public string CardId;
        public string ArtId;
        public string Name;
        public int Cost;
        public int Star;
        public float Damage;
        public bool Shared;
    }

    [Serializable]
    public sealed class FormationMatchRecord
    {
        public string Id;
        public string FinishedAt;
        public int Seed;
        public bool Won;
        public int Difficulty = 1;
        public string Grade = "";
        public int SquadHP;
        public int PointsAwarded;
        public int UnlockedDifficulty;
        public string FinalNodeId = "";
        public string FinalNodeKind = "";
        public string FinalBoardName = "";
        public string FinalBossName = "";
        public float FinalBattleSeconds;
        public int Level = 1;
        public int Gold;
        public int Hope;
        public int WinStreak;
        public string PreplanName = "";
        public string[] AugmentNames = Array.Empty<string>();
        public string[] DifficultyTags = Array.Empty<string>();
        public FormationMatchUnitRecord[] Lineup = Array.Empty<FormationMatchUnitRecord>();
        public FormationMatchTraitRecord[] Traits = Array.Empty<FormationMatchTraitRecord>();
        public FormationMatchDamageRecord[] FinalDamageRanking = Array.Empty<FormationMatchDamageRecord>();
        public float TotalFinalDamage;

        internal void Normalize()
        {
            Id ??= "";
            FinishedAt ??= "";
            Grade ??= "";
            FinalNodeId ??= "";
            FinalNodeKind ??= "";
            FinalBoardName ??= "";
            FinalBossName ??= "";
            PreplanName ??= "";
            AugmentNames ??= Array.Empty<string>();
            DifficultyTags ??= Array.Empty<string>();
            Lineup ??= Array.Empty<FormationMatchUnitRecord>();
            Traits ??= Array.Empty<FormationMatchTraitRecord>();
            FinalDamageRanking ??= Array.Empty<FormationMatchDamageRecord>();
            foreach (var unit in Lineup)
            {
                if (unit == null) continue;
                unit.EquipmentKeys ??= Array.Empty<string>();
            }
            if (TotalFinalDamage <= 0f && FinalDamageRanking.Length > 0)
                TotalFinalDamage = FinalDamageRanking.Where(r => r != null).Sum(r => Mathf.Max(0f, r.Damage));
        }
    }

    /// <summary>Persistent local archive of finished formal formation campaign runs.</summary>
    public sealed class FormationMatchHistoryArchive
    {
        const string SaveKey = "formation.match.history.v1";
        public const int MaxRecords = 40;

        [Serializable]
        sealed class SaveData
        {
            public List<FormationMatchRecord> Records = new();
        }

        readonly SaveData data;
        readonly bool persistent;

        public IReadOnlyList<FormationMatchRecord> Records => data.Records;
        public int Count => data.Records.Count;
        public int VictoryCount => data.Records.Count(r => r.Won);

        public FormationMatchHistoryArchive() : this(new SaveData(), false) { }

        FormationMatchHistoryArchive(SaveData data, bool persistent)
        {
            this.data = data ?? new SaveData();
            this.data.Records ??= new List<FormationMatchRecord>();
            this.persistent = persistent;
        }

        public static FormationMatchHistoryArchive Load()
        {
            SaveData saved = null;
            string json = PlayerPrefs.GetString(SaveKey);
            if (!string.IsNullOrEmpty(json))
            {
                try { saved = JsonUtility.FromJson<SaveData>(json); }
                catch (ArgumentException exception)
                {
                    Debug.LogWarning($"无法读取棋盘对局记录存档。{exception.Message}");
                }
            }
            var archive = new FormationMatchHistoryArchive(new SaveData(), true);
            archive.Restore(saved);
            return archive;
        }

        public static FormationMatchHistoryArchive FromJson(string json)
        {
            SaveData saved = null;
            if (!string.IsNullOrEmpty(json))
                saved = JsonUtility.FromJson<SaveData>(json);
            var archive = new FormationMatchHistoryArchive();
            archive.Restore(saved);
            return archive;
        }

        public string ToJson() => JsonUtility.ToJson(data);

        public bool Record(FormationMatchRecord entry)
        {
            if (entry == null) return false;
            entry.Normalize();
            if (string.IsNullOrEmpty(entry.Id))
                entry.Id = Guid.NewGuid().ToString("N");
            if (data.Records.Any(existing => existing.Id == entry.Id))
                return false;

            data.Records.Insert(0, entry);
            if (data.Records.Count > MaxRecords)
                data.Records.RemoveRange(MaxRecords, data.Records.Count - MaxRecords);
            Save();
            return true;
        }

        public void Save()
        {
            if (!persistent) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        void Restore(SaveData saved)
        {
            if (saved?.Records == null) return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var record in saved.Records)
            {
                if (record == null) continue;
                record.Normalize();
                if (string.IsNullOrEmpty(record.Id))
                    record.Id = Guid.NewGuid().ToString("N");
                if (!seen.Add(record.Id)) continue;
                data.Records.Add(record);
                if (data.Records.Count >= MaxRecords) break;
            }
        }
    }
}
