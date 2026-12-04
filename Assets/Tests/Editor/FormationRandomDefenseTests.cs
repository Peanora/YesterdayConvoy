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
        static readonly Type Catalog = typeof(FormationBattleModel).Assembly.GetType("YesterdayConvoy.FormationAuthoredDefenseCatalog");
        static readonly MethodInfo AuthoredDefense = typeof(FormationCampaignRun).GetMethod("AuthoredDefenseFor", Instance);
        static readonly MethodInfo FutureHealth = typeof(FormationBattleModel).GetMethod("GuardFutureHealth", Instance);
        static readonly MethodInfo IsBoss = typeof(FormationBattleModel).GetMethod("IsBossDefender", Instance);
        static readonly MethodInfo DefenseCount = typeof(FormationCampaignRun).GetMethod("DefenseCount", Instance);
        static readonly Vector2Int[] ChessOffsets =
        {
            Vector2Int.zero, Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up
        };

        [Test]
        public void RewardAndPhasedEliteFormationsStillHaveLegalPlacementsOnEveryCampaignBoard()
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
                if (node.Kind != "奖励" && node.Id != "3-5") continue;

                Assert.That(choices.Sum(choice => Read<int>(choice, "Weight")), Is.EqualTo(100), node.Id);
                Assert.That(choices.Select(choice => Read<string>(choice, "Id")).Distinct().Count(), Is.EqualTo(choices.Length), node.Id);
                foreach (var (board, terrain) in terrains)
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

            Assert.That(formIds, Is.EquivalentTo(new[] { "R1", "R2", "R3", "R4", "P", "Q" }));
            Assert.That(seenGuards, Is.SupersetOf(new[] { "D31", "D36" }));
            TestContext.WriteLine($"Legal placements checked: {evaluated}, campaign forms: {formIds.Count}");
        }

        [Test]
        public void EachSavedBoardHasThreeReachableAuthoredFormationsWithCoveredFronts()
        {
            var ids = new HashSet<string>();
            foreach (FormationBattleMaps.Board board in Enum.GetValues(typeof(FormationBattleMaps.Board)))
            {
                var terrain = FormationCampaignCombatTests.SavedTerrain(board);
                var presets = PresetsFor(board);
                Assert.That(presets, Has.Length.EqualTo(3), board.ToString());
                var arrangements = new HashSet<string>();
                foreach (var preset in presets)
                {
                    string id = Read<string>(preset, "Id");
                    string context = $"{board} / {id}";
                    Assert.That(ids.Add(id), Is.True, context);
                    Assert.That(Read<string>(preset, "Name"), Is.Not.Empty, context);
                    var slots = SlotsFor(preset);
                    var roster = slots.Select(slot => Read<string>(slot, "ArtId")).ToArray();
                    Assert.That(roster.Distinct().Count(), Is.EqualTo(roster.Length), context);
                    Assert.That(roster.Count(art => FormationCampaignRules.DefenderByArtId(art).Rarity == 6),
                        Is.InRange(2, 3), context);
                    Assert.That(roster.Count(art => FormationCampaignRules.DefenderByArtId(art).Rarity == 3),
                        Is.InRange(2, 5), context);
                    Assert.That(roster, Does.Not.Contain("D31").And.Not.Contain("D36"), context);
                    Assert.That(arrangements.Add(string.Join("|", slots.Select(slot => Read<Vector2Int>(slot, "Cell").ToString())
                        .OrderBy(cell => cell))), Is.True, context);
                    ValidateLayout(slots, roster, terrain, context);

                    var front = slots.Where(slot => Read<bool>(slot, "Front")).ToArray();
                    var attackers = slots.Where(slot => !Read<bool>(slot, "Front") && IsRanged(slot)).ToArray();
                    var reliableAttackers = attackers.Where(slot => Read<string>(slot, "ArtId") is not
                        ("D27" or "D28" or "D33" or "D34")).ToArray();
                    Assert.That(front, Is.Not.Empty, context);
                    Assert.That(attackers, Is.Not.Empty, context);
                    foreach (var slot in front)
                    {
                        Vector2 cell = Read<Vector2Int>(slot, "Cell");
                        var contacts = Contacts(cell, terrain).ToArray();
                        Assert.That(contacts, Is.Not.Empty, $"{context} / front {cell}");
                        Assert.That(contacts.All(contact => reliableAttackers.Any(guard => Covers(guard, contact))), Is.True,
                            $"{context} / front {cell} is outside all back-line ranges");
                    }
                    foreach (var attacker in attackers)
                        Assert.That(front.SelectMany(slot => Contacts(Read<Vector2Int>(slot, "Cell"), terrain))
                                .Any(contact => Covers(attacker, contact)),
                            Is.True, $"{context} / {Read<string>(attacker, "ArtId")} has no target at a front contact");
                }
            }
            Assert.That(ids, Has.Count.EqualTo(30));

            static bool IsRanged(object slot)
            {
                string art = Read<string>(slot, "ArtId");
                return art is "D33" or "D34" || FormationCampaignRules.DefenderByArtId(art).Role is 3 or 4 or 6;
            }

            static IEnumerable<Vector2> Contacts(Vector2 cell, FormationBattleTerrainLayout terrain) =>
                Enumerable.Range(-2, 5).Select(step => step * Mathf.PI / 4f)
                    .Select(angle => cell + new Vector2(-Mathf.Cos(angle), Mathf.Sin(angle)) * .8f)
                    .Where(contact => terrain.CanTravel(contact, cell));

            static bool Covers(object slot, Vector2 contact)
            {
                string art = Read<string>(slot, "ArtId");
                float range = art switch
                {
                    "D33" => 3.5f,
                    "D34" => 2.5f,
                    _ => FormationCampaignRules.Defenders[FormationCampaignRules.DefenderByArtId(art).Role].Range
                };
                return ((Vector2)Read<Vector2Int>(slot, "Cell") - contact).sqrMagnitude <= range * range;
            }
        }

        [TestCase(71)]
        [TestCase(20261119)]
        public void FormalPlaneUsesEveryPresetBeforeRepeatingAndSkipsSpecialNodes(int seed)
        {
            var run = FormationCampaignCombatTests.NewDifficultyRun(seed);
            var selectedByPlane = new Dictionary<int, List<string>>();
            foreach (var node in FormationCampaignRules.Nodes)
            {
                FormationCampaignCombatTests.ReachNode(run, node.Id, collectDrops: false);
                var preset = AuthoredDefense.Invoke(run, new object[] { node });
                if (node.Id == "3-5" || node.Kind is "奖励" or "补给" or "首领")
                {
                    Assert.That(preset, Is.Null, node.Id);
                    continue;
                }
                Assert.That(preset, Is.Not.Null, node.Id);
                Assert.That(PresetsFor(run.CurrentBoard), Does.Contain(preset), node.Id);
                if (!selectedByPlane.TryGetValue(node.Plane, out var selected))
                    selectedByPlane.Add(node.Plane, selected = new List<string>());
                selected.Add(Read<string>(preset, "Id"));
            }
            Assert.That(selectedByPlane.Keys, Is.EquivalentTo(new[] { 1, 2, 3 }));
            foreach (var selected in selectedByPlane.Values)
            {
                Assert.That(selected.Take(3).Distinct().Count(), Is.EqualTo(3));
                Assert.That(selected.Skip(3), Is.EqualTo(selected.Take(selected.Count - 3)));
            }
        }

        [Test]
        public void FormalPlaneBossesShuffleWithoutReplacementAndUseOrdinaryFightBudgets()
        {
            var bosses = new[] { "D27", "D31", "D36" };
            var nodes = new[]
            {
                (Id: "1-9", Health: 9634, Seconds: 120, Attack: new[] { 50, 41, 45 }),
                (Id: "2-7", Health: 55158, Seconds: 120, Attack: new[] { 81, 66, 73 }),
                (Id: "3-7", Health: 288132, Seconds: 150, Attack: new[] { 118, 97, 108 })
            };
            var layouts = Enum.GetValues(typeof(FormationBattleMaps.Board)).Cast<FormationBattleMaps.Board>()
                .ToDictionary(board => board, FormationCampaignCombatTests.SavedTerrain);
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
                    FormationCampaignCombatTests.ReachNode(run, node.Id, collectDrops: false);
                    var terrain = layouts[run.CurrentBoard];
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
                    Assert.That(guard.Attack, Is.EqualTo(node.Attack[Array.IndexOf(bosses, guard.ArtId)]), context);
                    Assert.That(guard.MaxHealth + (float)FutureHealth.Invoke(model, new object[] { guard }),
                        Is.EqualTo(node.Health).Within(.1f), context);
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
        public void FormalChallengeVariesBySeedAndUsesTheSelectedMapPreset(string nodeId)
        {
            var node = FormationCampaignRules.Nodes.Single(entry => entry.Id == nodeId);
            var terrains = Enum.GetValues(typeof(FormationBattleMaps.Board)).Cast<FormationBattleMaps.Board>()
                .ToDictionary(board => board, FormationCampaignCombatTests.SavedTerrain);
            var selected = new HashSet<string>();
            var placements = new HashSet<string>();
            for (int seed = 71; seed < 95; seed++)
            {
                var run = FormationCampaignCombatTests.NewDifficultyRun(seed);
                FormationCampaignCombatTests.ReachNode(run, nodeId, collectDrops: false);
                var model = new FormationBattleModel(seed, terrains[run.CurrentBoard]);
                model.BindCampaign(run);
                string id = Read<string>(model, "GuardFormationId");
                var authored = AuthoredDefense.Invoke(run, new object[] { node });
                if (authored != null)
                {
                    Assert.That(id, Is.EqualTo(Read<string>(authored, "Id")), $"seed {seed}");
                    Assert.That(Read<string>(model, "GuardFormationName"), Is.EqualTo(Read<string>(authored, "Name")));
                    var slots = SlotsFor(authored);
                    Assert.That(DefenseCount.Invoke(run, new object[] { node }), Is.EqualTo(slots.Length), nodeId);
                    Assert.That(model.Defenders.Select(guard => (guard.ArtId, guard.Position)),
                        Is.EqualTo(slots.Select(slot => (Read<string>(slot, "ArtId"), (Vector2)Read<Vector2Int>(slot, "Cell")))));
                }
                else
                {
                    Assert.That(nodeId, Is.EqualTo("3-5"));
                    Assert.That(Choices(nodeId).Select(choice => Read<string>(choice, "Id")), Does.Contain(id));
                    Assert.That(model.Defenders.Count(guard => guard.ArtId is "D31" or "D36"), Is.EqualTo(2));
                }
                selected.Add(id);
                placements.Add(string.Join("|", model.Defenders.Select(guard => $"{guard.ArtId}@{guard.Position}")));
            }
            Assert.That(selected.Count, Is.GreaterThan(1), nodeId);
            Assert.That(placements.Count, Is.GreaterThanOrEqualTo(selected.Count), nodeId);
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
            var terrain = FormationCampaignCombatTests.SavedTerrain(run.CurrentBoard);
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

        static object[] PresetsFor(FormationBattleMaps.Board board) =>
            ((IEnumerable)Catalog.GetMethod("ForBoard", Static).Invoke(null, new object[] { board })).Cast<object>().ToArray();

        static object[] SlotsFor(object preset) =>
            ((IEnumerable)Read<object>(Read<object>(preset, "Layout"), "Guards")).Cast<object>().ToArray();

        internal static void AssertBaseBudget(FormationBattleModel model, FormationCampaignRules.NodeDefinition node)
        {
            string id = Read<string>(model, "GuardFormationId");
            var authored = AuthoredDefense.Invoke(model.Campaign, new object[] { node });
            var choice = authored == null ? Choices(node.Id).Single(entry => Read<string>(entry, "Id") == id) : null;
            var baseHealth = (int)Rules.GetMethod("HealthBudget", Static).Invoke(null, new object[] { node.Id });
            decimal healthMultiplier = choice == null ? 1m : (decimal)Read<float>(choice, "HealthScale");
            float health = model.Defenders.Sum(guard => guard.MaxHealth +
                (float)FutureHealth.Invoke(model, new object[] { guard }));
            decimal approvedHealth = Math.Round(baseHealth * healthMultiplier, MidpointRounding.AwayFromZero);
            Assert.That(health, Is.EqualTo((float)approvedHealth).Within(.1f), $"{node.Id} / {id} health");

            decimal formationAttack = choice == null ? 1m : (decimal)Read<float>(choice, "AttackScale");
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
