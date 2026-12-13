using System;
using System.Collections.Generic;
using System.Linq;

namespace YesterdayConvoy
{
    internal enum FormationCompendiumSection { Characters, Traits, Equipment, Augments, Preplans }

    internal sealed class FormationCompendiumEntry
    {
        static readonly char[] QuerySeparators = { ' ', '\t', '\r', '\n', '　' };
        readonly string searchText;

        public FormationCompendiumSection Section { get; }
        public string Id { get; }
        public string Name { get; }
        public string Filter { get; }
        public string Caption { get; }
        public FormationCampaignRules.UnitDefinition Unit { get; }
        public FormationCampaignRules.DataRecord Record { get; }
        public string ItemKey { get; }
        public IReadOnlyList<string> Ingredients { get; }

        internal FormationCompendiumEntry(FormationCompendiumSection section, string id, string name,
            string filter, string caption, FormationCampaignRules.UnitDefinition unit = null,
            FormationCampaignRules.DataRecord record = null, string itemKey = null,
            IEnumerable<string> ingredients = null, IEnumerable<string> searchTerms = null)
        {
            Section = section;
            Id = id;
            Name = name;
            Filter = filter;
            Caption = caption;
            Unit = unit;
            Record = record;
            ItemKey = itemKey;
            Ingredients = ingredients == null ? Array.Empty<string>() : Array.AsReadOnly(ingredients.ToArray());
            searchText = string.Join("\n", new[] { name, id, filter, caption, unit?.CardId,
                record == null ? null : FormationAssaultTuning.Describe(record.Id, record.Effect) }
                .Concat(searchTerms ?? Array.Empty<string>()));
        }

        public bool Matches(string query) => string.IsNullOrWhiteSpace(query) ||
            query.Split(QuerySeparators, StringSplitOptions.RemoveEmptyEntries)
                .All(word => searchText.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    internal static class FormationCompendiumCatalog
    {
        static readonly string[] Gems = { "赤宝石", "蓝宝石" };
        static FormationBalanceV09.Variant? cachedVariant;
        static Dictionary<FormationCompendiumSection, IReadOnlyList<FormationCompendiumEntry>> sections;
        static Dictionary<string, IReadOnlyList<FormationCompendiumEntry>> membersByTrait;

        public static IReadOnlyList<FormationCompendiumEntry> For(FormationCompendiumSection section)
        {
            EnsureCatalog();
            return sections.TryGetValue(section, out var entries) ? entries : Array.Empty<FormationCompendiumEntry>();
        }

        public static FormationCompendiumEntry Find(FormationCompendiumSection section, string id) =>
            string.IsNullOrEmpty(id) ? null : For(section).FirstOrDefault(entry =>
                entry.Id == id || entry.Unit?.CardId == id || entry.ItemKey == id);

        public static IReadOnlyList<FormationCompendiumEntry> Members(string traitId)
        {
            EnsureCatalog();
            return traitId != null && membersByTrait.TryGetValue(traitId, out var members)
                ? members : Array.Empty<FormationCompendiumEntry>();
        }

        static void EnsureCatalog()
        {
            var variant = FormationBalanceV09.Active;
            if (variant == cachedVariant) return;

            var characters = FormationCampaignRules.AllUnits.Select(FormationBalanceV09.Tune)
                .OrderBy(unit => unit.Cost).Select(Character).ToArray();
            var traits = FormationCampaignRules.AllFactions.Select(rule => Trait(rule, "阵营"))
                .Concat(FormationCampaignRules.AllStyles.Select(rule => Trait(rule, "流派"))).ToArray();
            var augments = FormationCampaignRules.AllAugments.AsEnumerable();
            if (variant != FormationBalanceV09.Variant.Baseline)
                augments = augments.Concat(FormationBalanceV09.Heroes);

            sections = new Dictionary<FormationCompendiumSection, IReadOnlyList<FormationCompendiumEntry>>
            {
                [FormationCompendiumSection.Characters] = Array.AsReadOnly(characters),
                [FormationCompendiumSection.Traits] = Array.AsReadOnly(traits),
                [FormationCompendiumSection.Equipment] = Array.AsReadOnly(Equipment().ToArray()),
                [FormationCompendiumSection.Augments] = Array.AsReadOnly(augments.Select(Augment).ToArray()),
                [FormationCompendiumSection.Preplans] = Array.AsReadOnly(FormationCampaignRules.AllPreplans
                    .Select(rule => new FormationCompendiumEntry(FormationCompendiumSection.Preplans, rule.Id,
                        rule.Name, rule.Kind, rule.Kind, record: rule, searchTerms: new[] { rule.Extra })).ToArray())
            };
            membersByTrait = traits.ToDictionary(trait => trait.Id, trait =>
                (IReadOnlyList<FormationCompendiumEntry>)Array.AsReadOnly(characters.Where(entry =>
                    entry.Unit.Factions.Contains(trait.Id) || entry.Unit.Styles.Contains(trait.Id)).ToArray()));
            cachedVariant = variant;
        }

        static FormationCompendiumEntry Character(FormationCampaignRules.UnitDefinition unit)
        {
            var searchTerms = unit.Factions.Concat(unit.Styles)
                .SelectMany(trait => new[] { trait, FormationCampaignRules.FindRecord(trait)?.Name })
                .Concat(new[] { FormationAssaultTuning.Describe(unit.Id, unit.Effect), unit.Recovery, unit.DamageType });
            string caption = unit.Id == "TAL" ? unit.Role + " · 可升至 5 费" : unit.Role;
            return new FormationCompendiumEntry(FormationCompendiumSection.Characters, unit.Id, unit.Name,
                $"{unit.Cost}费", caption, unit: unit, searchTerms: searchTerms);
        }

        static FormationCompendiumEntry Trait(FormationCampaignRules.DataRecord rule, string filter) =>
            new FormationCompendiumEntry(FormationCompendiumSection.Traits, rule.Id, rule.Name,
                filter, string.Join(" / ", rule.Levels) + " 人", record: rule, searchTerms: new[] { rule.Extra });

        static FormationCompendiumEntry Augment(FormationCampaignRules.DataRecord rule)
        {
            var hero = rule.Kind == "专属" ? FormationCampaignRules.Find(rule.Extra) : null;
            string caption = hero == null ? rule.Kind : $"{rule.Kind} · {hero.Name}";
            return new FormationCompendiumEntry(FormationCompendiumSection.Augments, rule.Id, rule.Name,
                rule.Tier, caption, record: rule, searchTerms: new[] { rule.Extra, hero?.CardId });
        }

        static IEnumerable<FormationCompendiumEntry> Equipment()
        {
            foreach (var item in FormationCampaignRules.AllComponents)
                yield return Item(item.Id, "基础", item);
            foreach (var item in FormationCampaignRules.AllItems)
                yield return Item(item.Id, "进阶", item, ingredients: item.Recipe.Select(key => key.ToString()).ToArray());
            foreach (var item in FormationCampaignRules.AllPopulationItems)
                yield return Item(item.Id, "人口", item, ingredients: item.Recipe.Split('+'));

            var badgeRecipes = (from gem in Gems
                from component in FormationCampaignRules.AllComponents
                let key = FormationCampaignRun.CombinationKey(gem, component.Id)
                let trait = FormationCampaignRun.BadgeTrait(key)
                where trait != null
                select (Trait: trait, Key: key, Ingredients: new[] { gem, component.Id }))
                .ToDictionary(recipe => recipe.Trait);
            foreach (string trait in FormationCampaignRun.BadgeTraits)
            {
                string id = "徽章:" + trait;
                if (badgeRecipes.TryGetValue(trait, out var recipe))
                    yield return Item(id, "徽章", itemKey: recipe.Key, ingredients: recipe.Ingredients);
                else
                    yield return Item(id, "徽章");
            }

            foreach (string key in Gems.Concat(new[] { FormationCampaignRun.CopierKey, FormationCampaignRun.RemoverKey, FormationCampaignRun.ReforgerKey }))
                yield return Item(key, "道具");
        }

        static FormationCompendiumEntry Item(string id, string filter, FormationCampaignRules.DataRecord record = null,
            string itemKey = null, string[] ingredients = null)
        {
            string[] names = ingredients?.Select(FormationCampaignRun.ItemName).ToArray() ?? Array.Empty<string>();
            string caption = names.Length == 0 ? filter : string.Join(" + ", names);
            return new FormationCompendiumEntry(FormationCompendiumSection.Equipment, id,
                FormationCampaignRun.ItemName(id), filter, caption, record: record, itemKey: itemKey ?? id,
                ingredients: ingredients, searchTerms: names);
        }
    }
}
