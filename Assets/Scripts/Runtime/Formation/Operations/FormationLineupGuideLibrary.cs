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
        public string[] OneStarCards = Array.Empty<string>();
        public string[] ThreeStarCards = Array.Empty<string>();
        public string[] TransitionOneStarCards = Array.Empty<string>();
        public string[] TransitionThreeStarCards = Array.Empty<string>();
        public FormationGuideLoadout[] Loadouts = Array.Empty<FormationGuideLoadout>();
        public string Equipment;
        public string Transition;
        public string Operation;
        public string NextSteps;
        public string Positioning;

        internal int RecommendedStars(string cardId, bool final)
        {
            var oneStar = final ? OneStarCards : TransitionOneStarCards;
            var threeStar = final ? ThreeStarCards : TransitionThreeStarCards;
            if (threeStar?.Contains(cardId) == true) return 3;
            return oneStar?.Contains(cardId) == true ? 1 : 2;
        }

        internal void SetRecommendedStars(string cardId, bool final, int stars)
        {
            if (final)
            {
                OneStarCards = UpdateStarGroup(OneStarCards, cardId, stars == 1);
                ThreeStarCards = UpdateStarGroup(ThreeStarCards, cardId, stars == 3);
            }
            else
            {
                TransitionOneStarCards = UpdateStarGroup(TransitionOneStarCards, cardId, stars == 1);
                TransitionThreeStarCards = UpdateStarGroup(TransitionThreeStarCards, cardId, stars == 3);
            }
        }

        static string[] UpdateStarGroup(string[] cards, string cardId, bool include)
        {
            var others = (cards ?? Array.Empty<string>()).Where(id => id != cardId);
            return (include ? others.Append(cardId) : others).ToArray();
        }

        internal FormationGuideLoadout LoadoutFor(string cardId) =>
            Loadouts?.FirstOrDefault(loadout => loadout?.CardId == cardId);
    }

    [Serializable]
    internal sealed class FormationGuideLoadout
    {
        public string CardId;
        public string[] ItemKeys = Array.Empty<string>();
        public string Note;

        internal static string NormalizeItemKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return null;
            key = key.Trim();
            string trait = FormationCampaignRun.BadgeTrait(key);
            if (trait != null)
                return FormationCampaignRun.BadgeTraits.Contains(trait) ? "徽章:" + trait : null;

            return FormationCampaignRules.AllItems.Concat(FormationCampaignRules.AllComponents)
                .Concat(FormationCampaignRules.AllPopulationItems)
                .FirstOrDefault(item => item.Id == key || item.Name == key)?.Id;
        }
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
                OneStarCards = source?.OneStarCards?.ToArray() ?? Array.Empty<string>(),
                ThreeStarCards = source?.ThreeStarCards?.ToArray() ?? Array.Empty<string>(),
                TransitionOneStarCards = source?.TransitionOneStarCards?.ToArray() ?? Array.Empty<string>(),
                TransitionThreeStarCards = source?.TransitionThreeStarCards?.ToArray() ?? Array.Empty<string>(),
                Loadouts = source?.Loadouts?.Where(loadout => loadout != null).Select(loadout => new FormationGuideLoadout
                {
                    CardId = loadout.CardId,
                    ItemKeys = loadout.ItemKeys?.ToArray() ?? Array.Empty<string>(),
                    Note = loadout.Note
                }).ToArray() ?? Array.Empty<FormationGuideLoadout>(),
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

        public int ShopRecommendation(string shopCardId, IReadOnlyList<ShopTrialModel.Piece> owned)
        {
            var guide = Find(SelectedId);
            if (guide == null || string.IsNullOrWhiteSpace(shopCardId)) return 0;
            string id = FormationCampaignRules.Find(shopCardId.Trim())?.Id;
            if (id == null) return 0;
            int rank;
            bool final;
            if (guide.FinalCards?.Contains(id) == true) { rank = 2; final = true; }
            else if (guide.TransitionCards?.Contains(id) == true) { rank = 1; final = false; }
            else return 0;
            int targetStar = guide.RecommendedStars(id, final);
            if (owned != null && owned.Any(piece => FormationCampaignRules.Find(piece.Id)?.Id == id && piece.Star >= targetStar))
                return 0;
            return rank;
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

            var threeStar = NormalizeCards(guide.ThreeStarCards).Intersect(final).ToArray();
            var transitionThreeStar = NormalizeCards(guide.TransitionThreeStarCards).Intersect(transition).ToArray();
            return new FormationLineupGuide
            {
                Id = id,
                Name = name,
                FinalCards = final,
                TransitionCards = transition,
                OneStarCards = NormalizeCards(guide.OneStarCards).Intersect(final).Except(threeStar).ToArray(),
                ThreeStarCards = threeStar,
                TransitionOneStarCards = NormalizeCards(guide.TransitionOneStarCards).Intersect(transition)
                    .Except(transitionThreeStar).ToArray(),
                TransitionThreeStarCards = transitionThreeStar,
                Loadouts = NormalizeLoadouts(guide.Loadouts, final.Concat(transition)),
                Equipment = CleanText(guide.Equipment, MaxTextLength),
                Transition = CleanText(guide.Transition, MaxTextLength),
                Operation = CleanText(guide.Operation, MaxTextLength),
                NextSteps = CleanText(guide.NextSteps, MaxTextLength),
                Positioning = CleanText(guide.Positioning, MaxTextLength)
            };
        }

        static FormationGuideLoadout[] NormalizeLoadouts(FormationGuideLoadout[] loadouts, IEnumerable<string> roster)
        {
            var result = new List<FormationGuideLoadout>();
            var eligible = new HashSet<string>(roster, StringComparer.Ordinal);
            foreach (var loadout in loadouts ?? Array.Empty<FormationGuideLoadout>())
            {
                if (loadout == null || string.IsNullOrWhiteSpace(loadout.CardId)) continue;
                var card = FormationCampaignRules.Find(loadout.CardId.Trim());
                if (card == null || !eligible.Contains(card.Id) || result.Any(entry => entry.CardId == card.Id)) continue;

                var keys = new List<string>(3);
                foreach (var value in loadout.ItemKeys ?? Array.Empty<string>())
                {
                    string key = FormationGuideLoadout.NormalizeItemKey(value);
                    if (key == null) continue;
                    string badge = FormationCampaignRun.BadgeTrait(key);
                    if (badge != null && (card.Factions.Contains(badge) || card.Styles.Contains(badge) ||
                        keys.Any(item => FormationCampaignRun.BadgeTrait(item) != null))) continue;
                    keys.Add(key);
                    if (keys.Count == 3) break;
                }
                string note = CleanText(loadout.Note, MaxTextLength);
                if (keys.Count > 0 || note.Length > 0)
                    result.Add(new FormationGuideLoadout { CardId = card.Id, ItemKeys = keys.ToArray(), Note = note });
            }
            return result.ToArray();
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
