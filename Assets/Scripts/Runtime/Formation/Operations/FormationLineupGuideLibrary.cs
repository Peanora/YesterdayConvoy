using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    [Serializable]
    internal sealed class FormationLineupGuide
    {
        public string Id;
        public string Name;
        public string[] FinalCards = Array.Empty<string>();
        public string[] TransitionCards = Array.Empty<string>();
        public string Equipment;
        public string Transition;
        public string Operation;
        public string NextSteps;
        public string Positioning;
    }

    internal sealed class FormationLineupGuideLibrary
    {
        const string SaveKey = "formation.lineup-guides.v1";
        internal const int MaxCards = 14;
        internal const int MaxNameLength = 48;
        internal const int MaxTextLength = 1600;

        [Serializable]
        sealed class SaveData
        {
            public string SelectedId;
            public FormationLineupGuide[] Custom;
        }

        readonly List<FormationLineupGuide> custom = new();
        readonly Action<string> save;

        public IReadOnlyList<FormationLineupGuide> Custom { get; }
        public string SelectedId { get; private set; } = string.Empty;

        public FormationLineupGuideLibrary() : this(() => PlayerPrefs.GetString(SaveKey), SaveToPreferences) { }

        public FormationLineupGuideLibrary(Func<string> load, Action<string> save)
        {
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            if (load == null) throw new ArgumentNullException(nameof(load));
            Custom = custom.AsReadOnly();
            Restore(load());
        }

        public FormationLineupGuide Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return FindBuiltIn(id) ?? custom.Find(guide => guide.Id == id);
        }

        public bool Select(string id)
        {
            id = id?.Trim() ?? string.Empty;
            if (id == SelectedId) return true;
            if (id.Length > 0 && Find(id) == null) return false;
            if (!TryPersist(id, custom)) return false;
            SelectedId = id;
            return true;
        }

        // Edit a saved custom guide by ID. A built-in guide or a blank draft starts a new custom guide.
        public FormationLineupGuide CreateDraft(FormationLineupGuide source = null)
        {
            string id = source != null && custom.Exists(guide => guide.Id == source.Id)
                ? source.Id : Guid.NewGuid().ToString("N");
            return new FormationLineupGuide
            {
                Id = id,
                Name = source?.Name ?? string.Empty,
                FinalCards = source?.FinalCards?.ToArray() ?? Array.Empty<string>(),
                TransitionCards = source?.TransitionCards?.ToArray() ?? Array.Empty<string>(),
                Equipment = source?.Equipment ?? string.Empty,
                Transition = source?.Transition ?? string.Empty,
                Operation = source?.Operation ?? string.Empty,
                NextSteps = source?.NextSteps ?? string.Empty,
                Positioning = source?.Positioning ?? string.Empty
            };
        }

        public bool SaveCustom(FormationLineupGuide draft)
        {
            var guide = Normalize(draft);
            if (guide == null) return false;

            int index = custom.FindIndex(item => item.Id == guide.Id);
            var updated = new List<FormationLineupGuide>(custom);
            if (index < 0) updated.Add(guide);
            else updated[index] = guide;

            if (!TryPersist(SelectedId, updated)) return false;
            if (index < 0) custom.Add(guide);
            else custom[index] = guide;
            return true;
        }

        public bool DeleteCustom(string id)
        {
            int index = custom.FindIndex(guide => guide.Id == id);
            if (index < 0) return false;

            string selected = SelectedId == id ? string.Empty : SelectedId;
            var updated = new List<FormationLineupGuide>(custom);
            updated.RemoveAt(index);
            if (!TryPersist(selected, updated)) return false;
            custom.RemoveAt(index);
            SelectedId = selected;
            return true;
        }

        public int Recommendation(string shopCardId)
        {
            var guide = Find(SelectedId);
            if (guide == null || string.IsNullOrWhiteSpace(shopCardId)) return 0;
            string id = FormationCampaignRules.Find(shopCardId.Trim())?.Id;
            if (id == null) return 0;
            if (guide.FinalCards?.Contains(id) == true) return 2;
            return guide.TransitionCards?.Contains(id) == true ? 1 : 0;
        }

        void Restore(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(json); }
            catch (ArgumentException exception)
            {
                Debug.LogWarning($"无法读取阵容攻略存档。{exception.Message}");
                return;
            }
            if (data == null) return;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in data.Custom ?? Array.Empty<FormationLineupGuide>())
            {
                var guide = Normalize(entry);
                if (guide != null && ids.Add(guide.Id)) custom.Add(guide);
            }
            string selected = data.SelectedId?.Trim();
            if (Find(selected) != null) SelectedId = selected;
        }

        static FormationLineupGuide Normalize(FormationLineupGuide guide)
        {
            string id = guide?.Id?.Trim();
            if (string.IsNullOrEmpty(id) || id.Length > 64 || FindBuiltIn(id) != null) return null;

            string name = CleanText(guide.Name, MaxNameLength);
            string[] final = NormalizeCards(guide.FinalCards);
            string[] transition = NormalizeCards(guide.TransitionCards);
            if (name.Length == 0 || final.Length == 0 || final.Length > MaxCards || transition.Length > MaxCards)
                return null;

            return new FormationLineupGuide
            {
                Id = id,
                Name = name,
                FinalCards = final,
                TransitionCards = transition,
                Equipment = CleanText(guide.Equipment, MaxTextLength),
                Transition = CleanText(guide.Transition, MaxTextLength),
                Operation = CleanText(guide.Operation, MaxTextLength),
                NextSteps = CleanText(guide.NextSteps, MaxTextLength),
                Positioning = CleanText(guide.Positioning, MaxTextLength)
            };
        }

        static string[] NormalizeCards(string[] cards)
        {
            if (cards == null) return Array.Empty<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<string>();
            foreach (string card in cards)
            {
                if (string.IsNullOrWhiteSpace(card)) continue;
                string id = FormationCampaignRules.Find(card.Trim())?.Id;
                if (id != null && seen.Add(id)) result.Add(id);
            }
            return result.ToArray();
        }

        static string CleanText(string content, int limit)
        {
            string clean = content?.Trim() ?? string.Empty;
            return clean.Length <= limit ? clean : clean.Substring(0, limit);
        }

        static FormationLineupGuide FindBuiltIn(string id) =>
            FormationLineupGuideCatalog.All.FirstOrDefault(guide => guide.Id == id);

        bool TryPersist(string selected, IEnumerable<FormationLineupGuide> guides)
        {
            try
            {
                save(JsonUtility.ToJson(new SaveData { SelectedId = selected, Custom = guides.ToArray() }));
                return true;
            }
            catch (PlayerPrefsException exception)
            {
                Debug.LogWarning($"无法保存阵容攻略。{exception.Message}");
                return false;
            }
        }

        static void SaveToPreferences(string json)
        {
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }
    }
}
