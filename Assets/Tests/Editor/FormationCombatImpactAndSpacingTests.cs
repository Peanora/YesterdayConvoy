using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationCombatImpactAndSpacingTests
    {
        static FormationDefender SingleTargetGuard(FormationBattleModel model, Vector2 position)
        {
            var guard = model.Defenders[0];
            model.Defenders.RemoveRange(1, model.Defenders.Count - 1);
            guard.Position = position;
            guard.MaxHealth = guard.Health = 500000;
            guard.Attack = 0;
            guard.Armor = 0;
            guard.Range = 1.1f;
            guard.Healer = false;
            guard.SkillRequired = 100000;
            return guard;
        }

        [Test]
        public void MeleeSquadSurroundsGroundGuardWithoutStackingOnOnePoint()
        {
            var terrain = new FormationBattleTerrainLayout(Array.Empty<FormationBattleTerrainRegion>());
            var model = new FormationBattleModel(20261207, terrain);
            Assert.That(model.ApplyRoster(new[]
            {
                new FormationRosterEntry { Instance = 1, ArtId = "M10", Star = 1, Spawn = new Vector2(9, 2) },
                new FormationRosterEntry { Instance = 2, ArtId = "M07", Star = 1, Spawn = new Vector2(9, 3) },
                new FormationRosterEntry { Instance = 3, ArtId = "M02", Star = 1, Spawn = new Vector2(9, 4) },
                new FormationRosterEntry { Instance = 4, ArtId = "M21", Star = 1, Spawn = new Vector2(9, 5) },
            }, 4), Is.True);
            var guard = SingleTargetGuard(model, new Vector2(16, 3.5f));
            Assert.That(model.StartBattle(), Is.True);

            for (int step = 0; step < 360; step++)
                model.Advance(.025f);

            var fighters = model.Units.Where(u => u.Enabled && u.Alive).ToArray();
            Assert.That(fighters.Length, Is.EqualTo(4));
            foreach (var f in fighters)
            {
                Assert.That(f.DamageDone, Is.GreaterThan(0f), $"{f.Name} must reach and attack the guard.");
                Assert.That(Vector2.Distance(f.Position, guard.Position), Is.LessThanOrEqualTo(Mathf.Max(f.Range, 1.1f) + .05f));
            }

            float minPairwise = float.MaxValue;
            for (int i = 0; i < fighters.Length; i++)
                for (int j = i + 1; j < fighters.Length; j++)
                    minPairwise = Mathf.Min(minPairwise, Vector2.Distance(fighters[i].Position, fighters[j].Position));

            Assert.That(minPairwise, Is.GreaterThan(.52f),
                $"Melee squad must surround the guard cleanly instead of stacking (minPairwise={minPairwise:0.000}).");
        }

        [Test]
        public void StandingSoftSeparationUnstacksAlliesWhileKeepingAttackRange()
        {
            var terrain = new FormationBattleTerrainLayout(Array.Empty<FormationBattleTerrainRegion>());
            var model = new FormationBattleModel(20261207, terrain);
            Assert.That(model.ApplyRoster(new[]
            {
                new FormationRosterEntry { Instance = 1, ArtId = "M10", Star = 1, Spawn = new Vector2(9, 2) },
                new FormationRosterEntry { Instance = 2, ArtId = "M07", Star = 1, Spawn = new Vector2(9, 3) },
                new FormationRosterEntry { Instance = 3, ArtId = "M02", Star = 1, Spawn = new Vector2(9, 4) },
            }, 3), Is.True);
            var guard = SingleTargetGuard(model, new Vector2(16, 3));
            Assert.That(model.StartBattle(), Is.True);

            // Artificially stack all three right on the exact same point in melee range.
            foreach (var u in model.Units)
            {
                u.Position = new Vector2(15.22f, 3f);
                u.TargetId = guard.Id;
            }

            for (int step = 0; step < 80; step++)
                model.Advance(.025f);

            var fighters = model.Units.Where(u => u.Enabled && u.Alive).ToArray();
            float minPairwise = float.MaxValue;
            for (int i = 0; i < fighters.Length; i++)
            {
                Assert.That(Vector2.Distance(fighters[i].Position, guard.Position), Is.LessThanOrEqualTo(fighters[i].Range + .02f),
                    "Soft separation must never push an engaged fighter out of attack range.");
                for (int j = i + 1; j < fighters.Length; j++)
                    minPairwise = Mathf.Min(minPairwise, Vector2.Distance(fighters[i].Position, fighters[j].Position));
            }
            Assert.That(minPairwise, Is.GreaterThan(.48f),
                $"Stacked allies must fan out around their target (minPairwise={minPairwise:0.000}).");
        }

        [Test]
        public void RangedAlliesPreserveDistinctLanesInsteadOfClumpingOnCenterline()
        {
            var terrain = new FormationBattleTerrainLayout(Array.Empty<FormationBattleTerrainRegion>());
            var model = new FormationBattleModel(20261207, terrain);
            Assert.That(model.ApplyRoster(new[]
            {
                new FormationRosterEntry { Instance = 1, ArtId = "M08", Star = 1, Spawn = new Vector2(8, 2) },
                new FormationRosterEntry { Instance = 2, ArtId = "M09", Star = 1, Spawn = new Vector2(8, 5) },
            }, 2), Is.True);
            var guard = SingleTargetGuard(model, new Vector2(18, 3.5f));
            guard.Range = 4.5f;
            Assert.That(model.StartBattle(), Is.True);

            for (int step = 0; step < 400; step++)
                model.Advance(.025f);

            var first = model.Units[0];
            var second = model.Units[1];
            Assert.That(first.DamageDone, Is.GreaterThan(0f));
            Assert.That(second.DamageDone, Is.GreaterThan(0f));
            Assert.That(Mathf.Abs(first.Position.y - second.Position.y), Is.GreaterThan(1.5f),
                "Ranged allies deployed in separate lanes should preserve vertical separation.");
        }

        [Test]
        public void MeleeSquadFansOutAlongPlatformEdgeWithoutClimbing()
        {
            var regions = new[]
            {
                new FormationBattleTerrainRegion(new RectInt(FormationBattleModel.Width - 5, 2, 2, 3), .48f, true)
            };
            var terrain = new FormationBattleTerrainLayout(regions);
            var model = new FormationBattleModel(20261207, terrain);
            Assert.That(model.ApplyRoster(new[]
            {
                new FormationRosterEntry { Instance = 1, ArtId = "M10", Star = 1, Spawn = new Vector2(9, 2) },
                new FormationRosterEntry { Instance = 2, ArtId = "M07", Star = 1, Spawn = new Vector2(9, 3) },
                new FormationRosterEntry { Instance = 3, ArtId = "M02", Star = 1, Spawn = new Vector2(9, 4) },
            }, 3), Is.True);
            var guard = SingleTargetGuard(model, new Vector2(FormationBattleModel.Width - 5, 3));
            Assert.That(model.StartBattle(), Is.True);

            var fighters = model.Units.Where(u => u.Enabled).ToArray();
            for (int step = 0; step < 440; step++)
            {
                var before = fighters.Select(u => u.Position).ToArray();
                model.Advance(.025f);
                for (int i = 0; i < fighters.Length; i++)
                {
                    Assert.That(terrain.CanTravel(before[i], fighters[i].Position), Is.True);
                    Assert.That(terrain.HeightAt(fighters[i].Position), Is.Zero);
                }
            }

            foreach (var f in fighters)
                Assert.That(f.DamageDone, Is.GreaterThan(0f), $"{f.Name} must engage platform guard.");

            float minPairwise = float.MaxValue;
            for (int i = 0; i < fighters.Length; i++)
                for (int j = i + 1; j < fighters.Length; j++)
                    minPairwise = Mathf.Min(minPairwise, Vector2.Distance(fighters[i].Position, fighters[j].Position));
            Assert.That(minPairwise, Is.GreaterThan(.42f),
                $"Platform-edge melee fighters should fan out along the edge (minPairwise={minPairwise:0.000}).");
        }

        [Test]
        public void MultiGuardFrontlineSpreadsAlliesAcrossNearbyDefenders()
        {
            var terrain = new FormationBattleTerrainLayout(Array.Empty<FormationBattleTerrainRegion>());
            var model = new FormationBattleModel(20261207, terrain);
            Assert.That(model.ApplyRoster(new[]
            {
                new FormationRosterEntry { Instance = 1, ArtId = "M10", Star = 1, Spawn = new Vector2(9, 2) },
                new FormationRosterEntry { Instance = 2, ArtId = "M07", Star = 1, Spawn = new Vector2(9, 3) },
                new FormationRosterEntry { Instance = 3, ArtId = "M02", Star = 1, Spawn = new Vector2(9, 4) },
                new FormationRosterEntry { Instance = 4, ArtId = "M21", Star = 1, Spawn = new Vector2(9, 5) },
            }, 4), Is.True);
            var firstGuard = model.Defenders[0];
            var secondGuard = model.Defenders[1];
            model.Defenders.RemoveRange(2, model.Defenders.Count - 2);
            foreach (var g in new[] { firstGuard, secondGuard })
            {
                g.MaxHealth = g.Health = 500000;
                g.Attack = 0; g.Armor = 0; g.Range = 1.1f; g.Healer = false; g.SkillRequired = 100000;
            }
            firstGuard.Position = new Vector2(15, 2.5f);
            secondGuard.Position = new Vector2(15, 5f);
            Assert.That(model.StartBattle(), Is.True);

            for (int step = 0; step < 320; step++)
                model.Advance(.025f);

            int onFirst = model.Units.Count(u => u.Enabled && u.TargetId == firstGuard.Id);
            int onSecond = model.Units.Count(u => u.Enabled && u.TargetId == secondGuard.Id);
            Assert.That(onFirst, Is.GreaterThanOrEqualTo(1), "Frontline allies must engage the first guard.");
            Assert.That(onSecond, Is.GreaterThanOrEqualTo(1), "Frontline allies must spread onto the second guard instead of dogpiling one.");
        }

        [Test]
        public void ImpactTierClassifiesOrdinarySkillMajorAndKillCleanly()
        {
            var tierMethod = typeof(FormationBattleController).GetMethod("FormationImpactTier",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(tierMethod, Is.Not.Null);
            int Tier(FormationHit hit) => (int)tierMethod.Invoke(null, new object[] { hit });
            FormationHit MakeHit(float amount, float expected = 0f, bool heal = false, bool skill = false,
                bool killed = false, bool absorbed = false, bool outgoing = false)
            {
                var h = new FormationHit { Amount = amount, Heal = heal, Skill = skill, Killed = killed };
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                typeof(FormationHit).GetProperty("ExpectedDamage", flags).SetValue(h, expected);
                typeof(FormationHit).GetProperty("Absorbed", flags).SetValue(h, absorbed);
                typeof(FormationHit).GetProperty("IsOutgoingDamage", flags).SetValue(h, outgoing);
                return h;
            }

            Assert.That(Tier(MakeHit(200, heal: true)), Is.EqualTo(0));
            Assert.That(Tier(MakeHit(20, expected: 100)), Is.EqualTo(0));
            Assert.That(Tier(MakeHit(80, expected: 80)), Is.EqualTo(1));
            Assert.That(Tier(MakeHit(0, absorbed: true)), Is.EqualTo(1));
            Assert.That(Tier(MakeHit(120, expected: 100, skill: true)), Is.EqualTo(2));
            Assert.That(Tier(MakeHit(200, expected: 100, outgoing: true)), Is.EqualTo(2));
            Assert.That(Tier(MakeHit(80, expected: 80, killed: true)), Is.EqualTo(3));
        }
    }
}
