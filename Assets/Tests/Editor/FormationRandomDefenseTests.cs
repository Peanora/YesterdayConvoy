using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationRandomDefenseTests
    {
        const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly Type Rules = typeof(FormationBattleModel).Assembly.GetType("YesterdayConvoy.FormationRandomDefenseRules");
        static readonly Type Placement = typeof(FormationBattleModel).Assembly.GetType("YesterdayConvoy.FormationGuardPlacement");
        static readonly MethodInfo FutureHealth = typeof(FormationBattleModel).GetMethod("GuardFutureHealth", Instance);
        static readonly MethodInfo IsBoss = typeof(FormationBattleModel).GetMethod("IsBossDefender", Instance);
        static readonly MethodInfo DefenseCount = typeof(FormationCampaignRun).GetMethod("DefenseCount", Instance);
        static readonly Vector2Int[] ChessOffsets =
        {
            Vector2Int.zero, Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up
        };

        [Test]
        public void EveryAdvertisedFormationHasLegalPlacementsOnItsCampaignBoard()
        {
            var terrains = Enum.GetValues(typeof(FormationBattleMaps.Board)).Cast<FormationBattleMaps.Board>()
                .ToDictionary(board => board, FormationCampaignCombatTests.SavedTerrain);
            var formIds = new HashSet<string>();
            var seenGuards = new HashSet<string>();
            int evaluated = 0;
            foreach (var node in FormationCampaignRules.Nodes)
            {
                var choices = Choices(node.Id);
                if (node.DefenderCount == 0 || node.Kind == "首领")
                {
                    Assert.That(choices, Is.Empty, node.Id);
                    continue;
                }

                Assert.That(choices.Sum(choice => Read<int>(choice, "Weight")), Is.EqualTo(100), node.Id);
                Assert.That(choices.Select(choice => Read<string>(choice, "Id")).Distinct().Count(), Is.EqualTo(choices.Length), node.Id);
                var board = FormationBattleMaps.ForNode(node.Id, node.Plane);
                var terrain = terrains[board];
                foreach (var choice in choices)
                {
                    string id = Read<string>(choice, "Id");
                    string location = $"{node.Id} / {id} / {board}";
                    Assert.That(Read<string>(choice, "Name"), Is.Not.Empty, location);
                    formIds.Add(id);
                    var standard = Compose(node, id, false);
                    var flexible = Compose(node, id, true);
                    var rosters = standard.Front.SequenceEqual(flexible.Front) && standard.Rear.SequenceEqual(flexible.Rear)
                        ? new[] { standard }
                        : new[] { standard, flexible };
                    foreach (var roster in rosters)
                    {
                        var expected = roster.Front.Concat(roster.Rear).ToArray();
                        Assert.That(expected.Distinct().Count(), Is.EqualTo(node.DefenderCount), location);
                        seenGuards.UnionWith(expected);
                        var candidates = ((IEnumerable)Placement.GetMethod("Build", Static).Invoke(null,
                            new object[] { id, roster.Front, roster.Rear, terrain })).Cast<object>().ToArray();
                        Assert.That(candidates, Is.Not.Empty, location);
                        foreach (var candidate in candidates)
                        {
                            var guards = ((IEnumerable)Read<object>(candidate, "Guards")).Cast<object>().ToArray();
                            ValidateLayout(guards, expected, terrain, location);
                            if (node.Id == "3-5")
                            {
                                var supernova = guards.Single(guard => Read<string>(guard, "ArtId") == "D31");
                                var makoto = guards.Single(guard => Read<string>(guard, "ArtId") == "D36");
                                Assert.That(Read<object>(supernova, "Wing"), Is.Not.SameAs(Read<object>(makoto, "Wing")), location);
                            }
                            evaluated++;
                        }
                    }
                }
            }

            var expectedIds = new[] { "R1", "R2", "R3", "R4" }
                .Concat(Enumerable.Range('A', 17).Select(letter => ((char)letter).ToString()));
            Assert.That(formIds, Is.EquivalentTo(expectedIds));
            var availableElites = Enumerable.Range(21, 16).Where(number => number is not (25 or 29))
                .Select(number => $"D{number}");
            Assert.That(seenGuards, Is.SupersetOf(availableElites));
            TestContext.WriteLine($"Legal placements checked: {evaluated}, campaign forms: {formIds.Count}");
        }

        [Test]
        public void FormalPlaneBossesShuffleWithoutReplacementAndUseAllThreeBoardBudgets()
        {
            var bosses = new[] { "D27", "D31", "D36" };
            var nodes = new[]
            {
                (Id: "1-9", Health: 32976, Seconds: 120, AttackScale: .55m, Board: FormationBattleMaps.Board.Street),
                (Id: "2-7", Health: 245300, Seconds: 120, AttackScale: .85m, Board: FormationBattleMaps.Board.Hall),
                (Id: "3-7", Health: 1000000, Seconds: 150, AttackScale: 1m, Board: FormationBattleMaps.Board.Ice)
            };
            var layouts = nodes.Select(node => FormationCampaignCombatTests.SavedTerrain(node.Board)).ToArray();
            var drawnOrders = new HashSet<string>();
            var validatedPairs = new HashSet<(string Node, string ArtId)>();
            string[] firstOrder = null;
            for (int seed = 71; seed < 199 && drawnOrders.Count < 6; seed++)
            {
                var order = DrawOrder(seed);
                firstOrder ??= order;
                Assert.That(order, Is.EquivalentTo(bosses), $"seed={seed}");
                drawnOrders.Add(string.Join(",", order));
            }

            Assert.That(drawnOrders.Count, Is.EqualTo(6), "All permutations must be reachable.");
            Assert.That(validatedPairs.Count, Is.EqualTo(9), "Every boss must be reachable on every plane.");
            Assert.That(DrawOrder(71), Is.EqualTo(firstOrder), "Recreating a challenge with the same seed must preserve the draw.");
            TestContext.WriteLine($"Formal solo boss orders: {string.Join(" | ", drawnOrders.OrderBy(order => order))}");

            string[] DrawOrder(int seed)
            {
                var run = FormationCampaignCombatTests.NewDifficultyRun(seed);
                var order = new string[nodes.Length];
                for (int plane = 0; plane < nodes.Length; plane++)
                {
                    var node = nodes[plane];
                    var terrain = layouts[plane];
                    FormationCampaignCombatTests.ReachNode(run, node.Id, collectDrops: false);
                    Assert.That(DefenseCount.Invoke(run, new object[] { run.CurrentNode }), Is.EqualTo(1), node.Id);
                    var model = new FormationBattleModel(seed, terrain);
                    model.BindCampaign(run);
                    var guard = model.Defenders.Single();
                    string context = $"{node.Id} / {guard.ArtId} / seed {seed}";
                    order[plane] = guard.ArtId;
                    Assert.That(bosses, Does.Contain(guard.ArtId), context);
                    Assert.That(Read<string>(model, "GuardFormationId"), Is.EqualTo(guard.ArtId), context);
                    Assert.That(Read<string>(model, "GuardFormationName"), Is.EqualTo(guard.Name), context);
                    Assert.That(model.BossAlive && (bool)IsBoss.Invoke(model, new object[] { guard }), Is.True, context);
                    Assert.That(model.LimitSeconds, Is.EqualTo(node.Seconds), context);
                    int authoredAttack = guard.ArtId switch { "D27" => 155, "D31" => 145, _ => 125 };
                    decimal attackScale = node.Id == "1-9" && guard.ArtId == "D31" ? .48m : node.AttackScale;
                    decimal attack = Math.Round(authoredAttack * attackScale, MidpointRounding.AwayFromZero);
                    Assert.That(guard.Attack, Is.EqualTo((float)attack), context);
                    Assert.That(guard.MaxHealth + (float)FutureHealth.Invoke(model, new object[] { guard }),
                        Is.EqualTo(node.Health), context);
                    Assert.That(Read<int>(guard, "BossHealthPhase"), Is.EqualTo(1), context);
                    Assert.That(Read<int>(guard, "BossHealthPhaseCount"), Is.EqualTo(guard.ArtId == "D36" ? 3 : 2), context);
                    var cell = Vector2Int.RoundToInt(guard.Position);
                    Assert.That(terrain.HeightAt(cell), Is.Zero, context);
                    Assert.That(terrain.CanPlaceDefender(cell) && terrain.IsWalkable(cell) && CanApproach(terrain, cell), Is.True, context);

                    var snapshot = (guard.ArtId, guard.Position, guard.MaxHealth, guard.Attack);
                    Assert.That(model.Retry(), Is.True, context);
                    var retry = model.Defenders.Single();
                    Assert.That((retry.ArtId, retry.Position, retry.MaxHealth, retry.Attack), Is.EqualTo(snapshot), context);
                    validatedPairs.Add((node.Id, guard.ArtId));
                }
                return order;
            }
        }

        [TestCase("1-3")]
        [TestCase("1-6")]
        [TestCase("3-4")]
        [TestCase("3-5")]
        public void FormalChallengeVariesBySeedAndUsesOnlyTheNodePool(string nodeId)
        {
            var node = FormationCampaignRules.Nodes.Single(entry => entry.Id == nodeId);
            var terrain = FormationCampaignCombatTests.SavedTerrain(FormationBattleMaps.ForNode(nodeId, node.Plane));
            var eligible = Choices(nodeId).Select(choice => Read<string>(choice, "Id")).ToArray();
            var selected = new HashSet<string>();
            var placements = new HashSet<string>();
            for (int seed = 71; seed < 95; seed++)
            {
                var run = FormationCampaignCombatTests.NewDifficultyRun(seed);
                FormationCampaignCombatTests.ReachNode(run, nodeId, collectDrops: false);
                var model = new FormationBattleModel(seed, terrain);
                model.BindCampaign(run);
                string id = Read<string>(model, "GuardFormationId");
                Assert.That(eligible, Does.Contain(id), $"seed {seed}");
                selected.Add(id);
                placements.Add(string.Join("|", model.Defenders.Select(guard => $"{guard.ArtId}@{guard.Position}")));
            }
            Assert.That(selected.Count, Is.GreaterThan(1), nodeId);
            Assert.That(placements.Count, Is.GreaterThan(selected.Count), nodeId);
        }

        [Test]
        public void ShoppingAndTierChangesKeepTheScoutedEncounter()
        {
            const int seed = 113;
            const string nodeId = "1-7";
            var session = new FormationShopSession(seed, fullCampaign: true);
            Assert.That(FormationCampaignRunTests.CompleteOpeningDelivery(session), Is.True);
            var run = session.Run;
            while (run.HasBlockingChoice) Assert.That(run.Choose(0).Success, Is.True);
            FormationCampaignCombatTests.ReachNode(run, nodeId, collectDrops: false);
            var terrain = FormationCampaignCombatTests.SavedTerrain(FormationBattleMaps.Board.Street);
            var model = new FormationBattleModel(seed, terrain);
            model.BindCampaign(run);
            string id = Read<string>(model, "GuardFormationId");
            var scouted = model.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.SkillCell)).ToArray();

            Assert.That(session.Refresh().Success, Is.True);
            Assert.That(session.Purchase(0).Success, Is.True);
            run.CurrentEncounterTier = 4;
            model.BindCampaign(run);
            Assert.That(model.Retry(), Is.True);
            Assert.That(Read<string>(model, "GuardFormationId"), Is.EqualTo(id));
            Assert.That(model.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.SkillCell)),
                Is.EqualTo(scouted));

            run.CurrentEncounterTier = 1;
            model.BindCampaign(run);
            Assert.That(Read<string>(model, "GuardFormationId"), Is.EqualTo(id));
            Assert.That(model.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.SkillCell)),
                Is.EqualTo(scouted));
        }

        [TestCase(71)]
        [TestCase(20261119)]
        public void DifficultyPracticeKeepsItsOriginalRoster(int seed)
        {
            const string nodeId = "2-1";
            var run = FixedPracticeRun(seed, nodeId);
            var model = new FormationBattleModel(seed, FormationCampaignCombatTests.SavedTerrain(FormationBattleMaps.Board.Hall));
            model.BindCampaign(run);

            Assert.That(run.IsPractice, Is.True);
            Assert.That(Read<string>(model, "GuardFormationId"), Is.Null);
            Assert.That(model.Defenders.Select(guard => guard.ArtId),
                Is.EquivalentTo(new[] { "D01", "D05", "D04", "D24", "D08", "D12" }));
            var scouted = model.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.MaxHealth, guard.Attack)).ToArray();
            Assert.That(model.Retry(), Is.True);
            Assert.That(model.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.MaxHealth, guard.Attack)),
                Is.EqualTo(scouted));
        }

        [TestCase("1-9", "D25", 6, 19000)]
        [TestCase("2-7", "D29", 8, 145000)]
        [TestCase("3-7", "D27", 1, 500000)]
        public void BossNodesInDifficultyPracticeRetainTheirOriginalBossAndEscorts(string nodeId, string bossId,
            int count, int initialHealth)
        {
            const int seed = 71;
            var run = FixedPracticeRun(seed, nodeId);
            var board = FormationBattleMaps.ForNode(nodeId, run.CurrentNode.Plane);
            var model = new FormationBattleModel(seed, FormationCampaignCombatTests.SavedTerrain(board));
            model.BindCampaign(run);
            Assert.That(DefenseCount.Invoke(run, new object[] { run.CurrentNode }), Is.EqualTo(count));
            Assert.That(model.Defenders.Count, Is.EqualTo(count));
            var boss = model.Defenders.Single(guard => (bool)IsBoss.Invoke(model, new object[] { guard }));
            Assert.That(boss.ArtId, Is.EqualTo(bossId));
            Assert.That(boss.MaxHealth, Is.EqualTo(initialHealth));
            Assert.That(Read<string>(model, "GuardFormationId"), Is.Null);
        }

        internal static FormationCampaignRun FixedPracticeRun(int seed, string nodeId)
        {
            var previous = FormationShopSession.Current;
            int node = Array.FindIndex(FormationCampaignRules.Nodes, entry => entry.Id == nodeId);
            try
            {
                var practice = typeof(FormationShopSession).GetMethod("StartPractice", Static);
                var run = ((FormationShopSession)practice.Invoke(null, new object[] { seed, node })).Run;
                while (run.HasBlockingChoice) Assert.That(run.Choose(0).Success, Is.True);
                return run;
            }
            finally
            {
                typeof(FormationShopSession).GetProperty(nameof(FormationShopSession.Current), Static).SetValue(null, previous);
            }
        }

        static void ValidateLayout(object[] guards, string[] expected, FormationBattleTerrainLayout terrain, string location)
        {
            Assert.That(guards.Select(guard => Read<string>(guard, "ArtId")), Is.EquivalentTo(expected), location);
            var occupied = guards.Select(guard => Read<Vector2Int>(guard, "Cell")).ToHashSet();
            Assert.That(occupied.Count, Is.EqualTo(guards.Length), location);
            foreach (var guard in guards)
            {
                string artId = Read<string>(guard, "ArtId");
                Vector2Int cell = Read<Vector2Int>(guard, "Cell");
                string seat = $"{location} / {artId} @ {cell}";
                Assert.That(cell.x, Is.InRange(FormationBattleModel.DeploymentColumns + 2, FormationBattleModel.Width - 2), seat);
                Assert.That(cell.y, Is.InRange(0, FormationBattleModel.Height - 1), seat);
                Assert.That(terrain.CanPlaceDefender(cell), Is.True, seat);
                if (Read<bool>(guard, "Front"))
                    Assert.That(terrain.HeightAt(cell), Is.Zero, seat);
                Assert.That(CanApproach(terrain, cell), Is.True, seat);

                if (artId is not ("D23" or "D28")) continue;
                object wing = Read<object>(guard, "Wing");
                Assert.That(wing, Is.Not.Null, seat);
                var skill = (Vector2Int?)wing.GetType().GetMethod("SkillCell", Instance).Invoke(wing, new object[] { artId });
                Assert.That(skill.HasValue, Is.True, seat);
                foreach (var offset in artId == "D28" ? ChessOffsets : new[] { Vector2Int.zero })
                {
                    Vector2Int effectCell = skill.Value + offset;
                    Assert.That(occupied.Contains(effectCell), Is.False, $"{seat} skill cell {effectCell}");
                    Assert.That(terrain.IsWalkable(effectCell) && terrain.CanPlaceDefender(effectCell) &&
                        terrain.HeightAt(effectCell) == 0, Is.True, $"{seat} skill cell {effectCell}");
                }
                Assert.That(CanApproach(terrain, skill.Value), Is.True, seat);
            }
        }

        static bool CanApproach(FormationBattleTerrainLayout terrain, Vector2Int cell) =>
            Enumerable.Range(0, FormationBattleModel.Height).Any(y => terrain.TryApproach(
                new Vector2(FormationBattleModel.DeploymentColumns + 1, y), cell, .8f, out _, out _));

        static object[] Choices(string nodeId) =>
            ((IEnumerable)Rules.GetMethod("Choices", Static).Invoke(null, new object[] { nodeId })).Cast<object>().ToArray();

        internal static void AssertBaseBudget(FormationBattleModel model, FormationCampaignRules.NodeDefinition node)
        {
            string id = Read<string>(model, "GuardFormationId");
            var choice = Choices(node.Id).Single(entry => Read<string>(entry, "Id") == id);
            var baseHealth = (int)Rules.GetMethod("HealthBudget", Static).Invoke(null, new object[] { node.Id });
            decimal healthMultiplier = (decimal)Read<float>(choice, "HealthScale");
            float health = model.Defenders.Sum(guard => guard.MaxHealth +
                (float)FutureHealth.Invoke(model, new object[] { guard }));
            decimal approvedHealth = Math.Round(baseHealth * healthMultiplier, MidpointRounding.AwayFromZero);
            Assert.That(health, Is.EqualTo((float)approvedHealth).Within(.1f), $"{node.Id} / {id} health");

            decimal formationAttack = (decimal)Read<float>(choice, "AttackScale");
            foreach (var guard in model.Defenders)
            {
                var definition = FormationCampaignRules.DefenderByArtId(guard.ArtId);
                if (definition.Rarity != 3) continue;
                var role = FormationCampaignRules.Defenders[definition.Role];
                decimal baseAttack = Math.Round((decimal)role.Attack * (decimal)node.AttackScale, MidpointRounding.AwayFromZero);
                decimal attack = Math.Round(baseAttack * formationAttack, MidpointRounding.AwayFromZero);
                Assert.That(guard.Attack, Is.EqualTo((float)attack), $"{node.Id} / {id} / {guard.ArtId} attack");
            }
        }

        static (string[] Front, string[] Rear) Compose(FormationCampaignRules.NodeDefinition node, string id, bool flex) =>
            ((string[], string[]))Rules.GetMethod("Compose", Static).Invoke(null, new object[] { node, id, flex });

        static T Read<T>(object data, string member)
        {
            var type = data.GetType();
            return (T)(type.GetProperty(member, Instance) is PropertyInfo property
                ? property.GetValue(data)
                : type.GetField(member, Instance).GetValue(data));
        }
    }
}
