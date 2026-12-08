using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    internal enum FormationCompendiumDiscoveryState { Unknown, Seen, Acquired }

    internal sealed class FormationCompendiumDiscovery
    {
        internal const string SaveKey = "YesterdayConvoy.FormationCompendiumDiscovery.v1";

        [Serializable]
        sealed class SaveFile
        {
            public Entry[] Entries;
        }

        [Serializable]
        struct Entry
        {
            public FormationCompendiumSection Section;
            public string Id;
            public FormationCompendiumDiscoveryState State;
        }

        readonly Dictionary<(FormationCompendiumSection Section, string Id), FormationCompendiumDiscoveryState> entries = new();
        readonly List<(int Instance, string Id, bool InLineup)> previousPieces = new();
        readonly List<(string Key, int Owner)> previousEquipment = new();
        FormationCampaignRun previousRun;
        string previousPreplan;
        int previousAugmentCount;

        internal FormationCompendiumDiscovery(string json = null)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            SaveFile file;
            try { file = JsonUtility.FromJson<SaveFile>(json); }
            catch (ArgumentException) { return; }
            if (file?.Entries == null) return;

            foreach (var entry in file.Entries)
                Observe(entry.Section, entry.Id, entry.State);
        }

        internal string Serialize() => JsonUtility.ToJson(new SaveFile
        {
            Entries = entries.OrderBy(entry => entry.Key.Section).ThenBy(entry => entry.Key.Id, StringComparer.Ordinal)
                .Select(entry => new Entry { Section = entry.Key.Section, Id = entry.Key.Id, State = entry.Value }).ToArray()
        });

        internal FormationCompendiumDiscoveryState Get(FormationCompendiumSection section, string id)
        {
            if (entries.TryGetValue((section, id), out var state)) return state;
            string canonical = CanonicalId(section, id);
            return canonical != null && entries.TryGetValue((section, canonical), out state) ? state : FormationCompendiumDiscoveryState.Unknown;
        }

        internal bool Observe(FormationCompendiumSection section, string id, FormationCompendiumDiscoveryState state)
        {
            if (state != FormationCompendiumDiscoveryState.Seen && state != FormationCompendiumDiscoveryState.Acquired)
                return false;
            string canonical = CanonicalId(section, id);
            return canonical != null && Promote(section, canonical, state);
        }

        static string CanonicalId(FormationCompendiumSection section, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var entry = FormationCompendiumCatalog.Find(section, id);
            if (entry != null) return entry.Id;
            // Absence in the baseline balance variant must not discard an entry discovered in the normal variant.
            if (section == FormationCompendiumSection.Augments && FormationBalanceV09.Heroes.Any(hero => hero.Id == id)) return id;
            if (section == FormationCompendiumSection.Traits && FormationEconomyV09.Traits.Any(trait => trait.Id == id)) return id;
            return null;
        }

        bool Promote(FormationCompendiumSection section, string id, FormationCompendiumDiscoveryState state)
        {
            var key = (section, id);
            if (entries.TryGetValue(key, out var previous) && previous >= state) return false;
            entries[key] = state;
            return true;
        }

        internal bool ObserveCharacter(string id, FormationCompendiumDiscoveryState state)
        {
            var entry = FormationCompendiumCatalog.Find(FormationCompendiumSection.Characters, id);
            if (entry == null || !Promote(entry.Section, entry.Id, state)) return false;
            foreach (string trait in entry.Unit.Factions)
                Promote(FormationCompendiumSection.Traits, trait, FormationCompendiumDiscoveryState.Seen);
            foreach (string trait in entry.Unit.Styles)
                Promote(FormationCompendiumSection.Traits, trait, FormationCompendiumDiscoveryState.Seen);
            return true;
        }

        internal bool ObserveEquipment(string key, FormationCompendiumDiscoveryState state)
        {
            const FormationCompendiumSection section = FormationCompendiumSection.Equipment;
            string canonical = CanonicalId(section, key);
            if (canonical == null || !Promote(section, canonical, state)) return false;
            string trait = FormationCampaignRun.BadgeTrait(canonical);
            if (trait != null) Promote(FormationCompendiumSection.Traits, trait, FormationCompendiumDiscoveryState.Seen);
            return true;
        }

        internal bool ObserveChoice(FormationCampaignRun.ChoiceOption option)
        {
            if (option == null) return false;
            if (option.Strategy != null)
            {
                var section = string.IsNullOrEmpty(option.Strategy.Tier)
                    ? FormationCompendiumSection.Preplans : FormationCompendiumSection.Augments;
                return Observe(section, option.Strategy.Id, FormationCompendiumDiscoveryState.Seen);
            }
            return ObserveCharacter(option.Id, FormationCompendiumDiscoveryState.Seen) |
                ObserveEquipment(option.Id, FormationCompendiumDiscoveryState.Seen);
        }

        internal bool ObserveRun(FormationCampaignRun run, ShopTrialModel shop)
        {
            if (run == null || !run.RankedDifficulty || run.IsPractice || shop == null) return false;
            var pieces = shop.Bench;
            var equipment = run.AllEquipment;
            if (ReferenceEquals(previousRun, run) && run.PreplanId == previousPreplan &&
                run.AugmentIds.Count == previousAugmentCount && CollectionUnchanged(shop, pieces, equipment)) return false;

            previousRun = run;
            previousPreplan = run.PreplanId;
            previousAugmentCount = run.AugmentIds.Count;
            previousPieces.Clear();
            previousEquipment.Clear();
            const FormationCompendiumDiscoveryState acquired = FormationCompendiumDiscoveryState.Acquired;
            bool changed = false;
            foreach (var piece in pieces)
            {
                previousPieces.Add((piece.Instance, piece.Id, shop.IsLineupInstance(piece.Instance)));
                changed |= ObserveCharacter(piece.Id, acquired);
            }
            foreach (var item in equipment)
            {
                previousEquipment.Add((item.Key, item.Owner));
                changed |= ObserveEquipment(item.Key, acquired);
            }
            changed |= Observe(FormationCompendiumSection.Preplans, run.PreplanId, acquired);
            foreach (string id in run.AugmentIds)
                changed |= Observe(FormationCompendiumSection.Augments, id, acquired);
            foreach (var trait in FormationCompendiumCatalog.For(FormationCompendiumSection.Traits))
                if (Get(trait.Section, trait.Id) == FormationCompendiumDiscoveryState.Seen &&
                    run.TraitCount(trait.Id) >= trait.Record.Levels[0])
                    changed |= Promote(trait.Section, trait.Id, acquired);
            return changed;
        }

        bool CollectionUnchanged(ShopTrialModel shop, IReadOnlyList<ShopTrialModel.Piece> pieces,
            IReadOnlyList<FormationCampaignRun.ItemInstance> equipment)
        {
            if (previousPieces.Count != pieces.Count || previousEquipment.Count != equipment.Count) return false;
            for (int i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                if (previousPieces[i] != (piece.Instance, piece.Id, shop.IsLineupInstance(piece.Instance))) return false;
            }
            for (int i = 0; i < equipment.Count; i++)
                if (previousEquipment[i] != (equipment[i].Key, equipment[i].Owner)) return false;
            return true;
        }
    }

    public sealed partial class FormationBattleController
    {
        static readonly Lazy<bool> FormationDiscoveryEnabled = new(() => !Application.isBatchMode &&
            !FormationBattleSmokeDriver.Requested && !FormationCampaignEvidence.Requested && !FormationShowcaseRecorder.Requested);
        FormationCompendiumDiscovery formationDiscovery;
        bool formationDiscoveryDirty;

        FormationCompendiumDiscovery FormationDiscovery => formationDiscovery ??=
            new FormationCompendiumDiscovery(PlayerPrefs.GetString(FormationCompendiumDiscovery.SaveKey));

        bool CanRecordFormationDiscovery => Ready && FormationDiscoveryEnabled.Value &&
            Campaign is { RankedDifficulty: true, IsPractice: false };

        internal FormationCompendiumDiscoveryState GetFormationCompendiumDiscovery(FormationCompendiumSection section, string id) =>
            FormationDiscovery.Get(section, id);

        void TickFormationDiscovery()
        {
            if (!FormationStartOverlayVisible && !CombatViewActive) CaptureFormationDiscoveryBeforeLeavingPreparation();
        }

        void CaptureFormationDiscoveryBeforeLeavingPreparation()
        {
            if (CanRecordFormationDiscovery && !FormationStartOverlayVisible)
                formationDiscoveryDirty |= FormationDiscovery.ObserveRun(Campaign, Shop);
            SaveFormationDiscovery();
        }

        void SaveFormationDiscovery()
        {
            if (!formationDiscoveryDirty) return;
            PlayerPrefs.SetString(FormationCompendiumDiscovery.SaveKey, FormationDiscovery.Serialize());
            PlayerPrefs.Save();
            formationDiscoveryDirty = false;
        }

        void SeeFormationDiscoveryCharacter(string id)
        {
            if (CanRecordFormationDiscovery && id != null)
                formationDiscoveryDirty |= FormationDiscovery.ObserveCharacter(id, FormationCompendiumDiscoveryState.Seen);
        }

        void SeeFormationDiscoveryEquipment(string key)
        {
            if (CanRecordFormationDiscovery && key != null)
                formationDiscoveryDirty |= FormationDiscovery.ObserveEquipment(key, FormationCompendiumDiscoveryState.Seen);
        }

        void SeeFormationDiscoveryChoice(FormationCampaignRun.ChoiceOption option)
        {
            if (CanRecordFormationDiscovery && option != null)
                formationDiscoveryDirty |= FormationDiscovery.ObserveChoice(option);
        }
    }
}
