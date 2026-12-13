using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    internal sealed class FormationRolledDefense
    {
        internal readonly FormationDefenseChoice Choice;
        internal readonly FormationGuardLayout Layout;
        internal readonly string[] ArtIds;
        internal readonly int[] Health;
        internal readonly int PointIndex;

        internal FormationRolledDefense(FormationDefenseChoice choice, FormationGuardLayout layout, string[] artIds, int[] health, int pointIndex = -1)
        {
            Choice = choice;
            Layout = layout;
            ArtIds = artIds;
            Health = health;
            PointIndex = pointIndex;
        }
    }

    public sealed partial class FormationCampaignRun
    {
        readonly Dictionary<int, (FormationBattleTerrainLayout Terrain, FormationRolledDefense Plan)> rolledDefenses = new();

        internal FormationAuthoredDefense AuthoredDefenseFor(FormationCampaignRules.NodeDefinition node)
        {
            if (IsPractice || !UsesAuthoredDefense(node)) return null;

            var pool = FormationAuthoredDefenseCatalog.ForBoard(campaignBoards[node.Plane - 1]);
            int order = FormationCampaignRules.Nodes.TakeWhile(earlier => earlier.Id != node.Id)
                .Count(earlier => earlier.Plane == node.Plane && UsesAuthoredDefense(earlier));
            var indices = Enumerable.Range(0, pool.Count).ToArray();
            var random = new System.Random(unchecked(DefenseSeed ^ (node.Plane * 0x7f4a7c15)));
            for (int i = indices.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }

            return pool[indices[order % indices.Length]];
        }

        static bool UsesAuthoredDefense(FormationCampaignRules.NodeDefinition node) =>
            node.Id != "3-5" && node.Kind is "战斗" or "战斗战备" or "遭遇";

        internal FormationRolledDefense DefenseFor(FormationBattleTerrainLayout terrain, Func<string, FormationRolledDefense> roll)
        {
            if (rolledDefenses.TryGetValue(NodeIndex, out var saved) && ReferenceEquals(saved.Terrain, terrain))
                return saved.Plan;

            string previous = null;
            for (int index = NodeIndex - 1; index >= 0; index--)
            {
                if (FormationCampaignRules.Nodes[index].Kind is "奖励" or "补给") continue;
                if (rolledDefenses.TryGetValue(index, out var earlier) && earlier.Plan != null)
                    previous = earlier.Plan.Choice.Id;
                break;
            }

            var plan = roll(previous);
            rolledDefenses[NodeIndex] = (terrain, plan);
            return plan;
        }
    }

    public sealed partial class FormationBattleModel
    {
        internal string GuardFormationId { get; private set; }
        internal string GuardFormationName { get; private set; }
        FormationCampaignRules.BossDefinition ActivePlaneBoss { get; set; }

        internal string PlaneBossEffect(FormationDefender guard) => ActivePlaneBoss?.ArtId == guard.ArtId
            ? guard.IsMakotoBoss ? FormationCampaignRules.MakotoBossEffect(MakotoRecoveryPerPulse(guard)) : ActivePlaneBoss.Effect
            : null;

        bool PlaceRolledDefense(FormationCampaignRules.NodeDefinition node, int tier, FormationCampaignRules.BossDefinition boss)
        {
            var plan = Campaign.DefenseFor(Terrain, previous => RollDefense(node, boss, previous));
            if (plan == null) return false;

            GuardFormationId = plan.Choice.Id;
            GuardFormationName = plan.Choice.Name;
            var slots = plan.Layout.Guards;
            for (int index = 0; index < slots.Count; index++)
            {
                var slot = slots[index];
                float? coverage = null;
                if (slot.WatchesApproach)
                {
                    var front = slots.Where(other => other.Front && other.Wing == slot.Wing)
                        .OrderBy(other => other.Cell.x).Select(other => (Vector2?)other.Cell).FirstOrDefault();
                    if (front is Vector2 point)
                    {
                        float distance = Vector2.Distance(slot.Cell, point - Vector2.right * 3.5f);
                        float limit = node.Id is "1-3" or "1-4" ? 4.25f : 5.75f;
                        coverage = Mathf.Min(distance, limit);
                    }
                }

                AddCampaignDefender(node, slot.Wing, plan.ArtIds[index], slot.Cell, tier, boss,
                    rolledHealth: plan.Health[index], formationAttackScale: plan.Choice.AttackScale,
                    frontPost: slot.Front, approachCoverage: coverage);
                Defenders[^1].ExposedPost = index == plan.PointIndex;
            }
            return true;
        }

        FormationRolledDefense RollDefense(FormationCampaignRules.NodeDefinition node,
            FormationCampaignRules.BossDefinition boss, string previous)
        {
            if (Campaign.AuthoredDefenseFor(node) is { } authored)
            {
                var choice = new FormationDefenseChoice(authored.Id, authored.Name, 1, 1f, 1f);
                var artIds = authored.Layout.Guards.Select(guard => guard.ArtId).ToArray();
                var health = artIds.Select(id => GuardBaseHealth(node, FormationCampaignRules.DefenderByArtId(id))).ToArray();
                // Move some durability out of the exposed post. Keep the total, the back line and the
                // roster deterministic, so a flanking start and a central start have different openings.
                var posts = authored.Layout.Guards;
                int point = Enumerable.Range(0, posts.Count).Where(i => posts[i].Front)
                    .OrderBy(i => posts[i].Cell.x).ThenBy(i => health[i]).First();
                int weightPercent = node.Plane == 3 ? 46 : 68;
                health[point] = Math.Max(1, (health[point] * weightPercent + 50) / 100);
                AssignHealthBudget(health, Enumerable.Range(0, health.Length),
                    FormationRandomDefenseRules.HealthBudget(node.Id));
                return new FormationRolledDefense(choice, authored.Layout, artIds, health, point);
            }

            var random = new FormationRandom(unchecked((uint)Campaign.DefenseSeed ^
                ((uint)(Campaign.NodeIndex + 1) * 0x9e3779b9u) ^ 0x75b81e29u));
            bool flex = random.Next(100) < FormationRandomDefenseRules.FlexChance;
            var candidates = new List<(FormationDefenseChoice Choice, IReadOnlyList<FormationGuardLayout> Layouts, int Weight)>();
            int totalWeight = 0;
            foreach (var choice in FormationRandomDefenseRules.Choices(node.Id))
            {
                var roster = FormationRandomDefenseRules.Compose(node, choice.Id, flex);
                var layouts = FormationGuardPlacement.Build(choice.Id, roster.Front, roster.Rear, Terrain);
                if (layouts.Count == 0 && flex)
                {
                    roster = FormationRandomDefenseRules.Compose(node, choice.Id, false);
                    layouts = FormationGuardPlacement.Build(choice.Id, roster.Front, roster.Rear, Terrain);
                }
                if (layouts.Count == 0) continue;

                int weight = choice.Weight * (choice.Id == previous ? 1 : 2);
                candidates.Add((choice, layouts, weight));
                totalWeight += weight;
            }
            if (totalWeight == 0)
            {
                if (Terrain != null) Debug.LogWarning($"{node.Id} has no legal random defense. Using its fixed lineup.");
                return null;
            }

            int roll = random.Next(totalWeight);
            foreach (var candidate in candidates)
            {
                roll -= candidate.Weight;
                if (roll >= 0) continue;
                var layout = candidate.Layouts[random.Next(candidate.Layouts.Count)];
                string[] artIds = DrawGuardIdentities(layout, ref random);
                int flank = -1;
                if (node.Id == "3-5" && AssaultLoadout)
                {
                    // Both dual-elite formations have two wings. Leave a weak frontliner
                    // in front of Supernova, while Makoto anchors the opposite wing.
                    var wing = layout.Guards.First(s => s.ArtId == FormationCampaignRules.SupernovaBoss.ArtId).Wing;
                    flank = Enumerable.Range(0, artIds.Length)
                        .Where(i => layout.Guards[i].Front && layout.Guards[i].Wing == wing &&
                                    FormationCampaignRules.DefenderByArtId(artIds[i]).Rarity != 6)
                        .OrderBy(i => layout.Guards[i].Cell.x).ThenBy(i => i).First();
                }
                return new FormationRolledDefense(candidate.Choice, layout, artIds,
                    AllocateGuardHealth(node, boss, candidate.Choice, artIds, flank), flank);
            }
            throw new InvalidOperationException($"Could not draw a defense for {node.Id}.");
        }

        static string[] DrawGuardIdentities(FormationGuardLayout layout, ref FormationRandom random)
        {
            var available = FormationCampaignRules.OrdinaryGuards.GroupBy(guard => guard.Role)
                .ToDictionary(group => group.Key, group => group.Select(guard => guard.ArtId).ToList());
            var artIds = new string[layout.Guards.Count];
            for (int index = 0; index < artIds.Length; index++)
            {
                string artId = layout.Guards[index].ArtId;
                var guard = FormationCampaignRules.DefenderByArtId(artId);
                if (guard.Rarity == 3)
                {
                    var pool = available[guard.Role];
                    int chosen = random.Next(pool.Count);
                    artId = pool[chosen];
                    pool.RemoveAt(chosen);
                }
                artIds[index] = artId;
            }
            return artIds;
        }

        static int GuardBaseHealth(FormationCampaignRules.NodeDefinition node, FormationCampaignRules.GuardDefinition guard) =>
            (int)FormationCampaignRules.RoundedGuardStat(FormationCampaignRules.Defenders[guard.Role].Health,
                node.HealthScale, guard.Rarity == 6 ? 1.35m : 1m);

        static int[] AllocateGuardHealth(FormationCampaignRules.NodeDefinition node,
            FormationCampaignRules.BossDefinition boss, FormationDefenseChoice choice, string[] artIds, int flank)
        {
            if (node.Kind == "奖励")
                return artIds.Select(artId => Math.Max(1, (int)Math.Round(GuardBaseHealth(node,
                    FormationCampaignRules.DefenderByArtId(artId)) * .01, MidpointRounding.AwayFromZero))).ToArray();
            var health = new int[artIds.Length];
            var ordinary = new List<int>();
            int budget = (int)FormationCampaignRules.RoundedGuardStat(FormationRandomDefenseRules.HealthBudget(node.Id), choice.HealthScale, 1m);
            for (int index = 0; index < artIds.Length; index++)
            {
                var guard = FormationCampaignRules.DefenderByArtId(artIds[index]);
                health[index] = boss?.ArtId == guard.ArtId ? (int)boss.Health : GuardBaseHealth(node, guard);
                if (guard.Rarity == 6) budget -= health[index];
                else ordinary.Add(index);
            }

            // Redistribute only the ordinary guard pool. Neither elite's phased budget changes.
            if (flank >= 0) health[flank] = Math.Max(1, (health[flank] * 40 + 50) / 100);
            AssignHealthBudget(health, ordinary, budget);
            return health;
        }

        static void AssignHealthBudget(int[] health, IEnumerable<int> selected, int budget)
        {
            var indices = selected.ToArray();
            int weight = indices.Sum(index => health[index]);
            int remaining = budget;
            var remainders = new List<(int Index, long Remainder)>();
            foreach (int index in indices)
            {
                long numerator = (long)budget * health[index];
                health[index] = (int)(numerator / weight);
                remaining -= health[index];
                remainders.Add((index, numerator % weight));
            }
            foreach (var entry in remainders.OrderByDescending(entry => entry.Remainder).Take(remaining))
                health[entry.Index]++;
        }
    }
}
