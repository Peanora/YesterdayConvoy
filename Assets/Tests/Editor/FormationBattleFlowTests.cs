using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationBattleFlowTests
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        FormationBalanceV09.Variant version;
        FormationBalanceV09.DefenseProfile profile;

        [SetUp]
        public void SelectCampaign()
        {
            version = FormationBalanceV09.Active;
            profile = FormationBalanceV09.Defense;
            FormationBalanceV09.Select(FormationBalanceV09.Variant.B);
            FormationBalanceV09.SelectDefense(FormationBalanceV09.DefenseProfile.Pressure);
        }

        [TearDown]
        public void Restore()
        {
            FormationBalanceV09.Select(version);
            FormationBalanceV09.SelectDefense(profile);
        }

        static object Call(object owner, string name, params object[] values) => owner.GetType().GetMethods(Any)
            .Single(m => m.Name == name && m.GetParameters().Length == values.Length).Invoke(owner, values);
        static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Any).GetValue(owner);
        static T Get<T>(object owner, string name) => (T)owner.GetType().GetProperty(name, Any).GetValue(owner);
        static void Set(object owner, string name, object value) => owner.GetType().GetProperty(name, Any).SetValue(owner, value);
        static float Hit(FormationBattleModel m, FormationActor from, FormationActor to, float amount, bool transferred = false) =>
            (float)Call(m, "CombatDamage", from, to, amount, 2, false, false, transferred);

        static FormationBattleModel Fight(string node = "2-4", int seed = 71, bool commander = false,
            string role = "M11", string gear = "")
        {
            var run = FormationCampaignCombatTests.NewDifficultyRun(seed);
            if (commander) run.SetCommander(FormationCommanderId.Priestess);
            FormationCampaignCombatTests.ReachNode(run, node);
            var piece = new ShopTrialModel.Piece { Id = FormationCampaignRules.Find(role).CardId, Star = 2 };
            run.Shop.Preset(new[] { piece }, Array.Empty<string>(), 6, 0, 0);
            foreach (var key in gear.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                Assert.That(run.Equip(run.AddItem(key).Instance, run.Shop.Bench[0].Instance).Success, Is.True);
            var m = new FormationBattleModel(seed);
            m.BindCampaign(run);
            Assert.That(m.ApplyRoster(new[] { new FormationRosterEntry
            {
                Instance = run.Shop.Bench[0].Instance, ArtId = piece.Id, Star = 2, Spawn = new Vector2(8, 3)
            } }, 6), Is.True);
            Assert.That(m.StartBattle(), Is.True);
            return m;
        }

        static FormationBattleModel Party(string node, params string[] roles)
        {
            var run = FormationCampaignCombatTests.NewDifficultyRun(71);
            FormationCampaignCombatTests.ReachNode(run, node);
            var lineup = roles.Select(id =>
                new ShopTrialModel.Piece { Id = FormationCampaignRules.Find(id).CardId, Star = 2 }).ToArray();
            run.Shop.Preset(lineup, Array.Empty<string>(), 6, 0, 0);
            var model = new FormationBattleModel(71);
            model.BindCampaign(run);
            Assert.That(model.ApplyRoster(run.Shop.Bench.Select((p, i) => new FormationRosterEntry
            {
                Instance = p.Instance, ArtId = p.Id, Star = 2, Spawn = new Vector2(8, 1 + i * 2)
            }).ToArray(), 6), Is.True);
            Assert.That(model.StartBattle(), Is.True);
            return model;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RangedApproachKeepsItsDestinationAroundTheFreightPlatform(bool crowded)
        {
            var terrain = new FormationBattleTerrainLayout(new[]
            {
                new FormationBattleTerrainRegion(new RectInt(14, 2, 4, 2), .37f, true)
            }, new[] { new RectInt(11, 0, 10, 2), new RectInt(11, 4, 10, 2) }, .33f);
            var battle = new FormationBattleModel(71, terrain);
            battle.Units.Clear();
            battle.Defenders.Clear();
            var shooter = new FormationFighter
            {
                Id = 1, ArtId = crowded ? "B23" : "M16", Range = 3.5f, MoveSpeed = .65f, Alive = true,
                Enabled = true, Position = crowded ? new Vector2(13.35f, 2.58f) : new Vector2(13.36f, 1.47f)
            };
            battle.Units.Add(shooter);
            var guard = new FormationDefender { Id = 22, Alive = true, Position = new Vector2(17, 4), Range = 1.6f };
            battle.Defenders.Add(guard);
            if (crowded)
                foreach (var (x, y) in new[] { (16.278f, 4.687f), (16.38f, 3.798f), (15.553f, 5.723f),
                    (10.524f, 2f), (13.618f, 4.84f), (14.358f, 5.779f), (15.011f, 6.862f) })
                    battle.Units.Add(new FormationFighter
                    {
                        Id = battle.Units.Count + 1, Alive = true, Enabled = true, ArtId = "M03", Position = new Vector2(x, y)
                    });

            for (int i = 0; i < 200 && Vector2.Distance(shooter.Position, guard.Position) > shooter.Range; i++)
            {
                Vector2 before = shooter.Position;
                Call(battle, "MoveTowardDefender", shooter, guard, .025f, shooter.Range);
                Assert.That(terrain.CanTravel(before, shooter.Position), Is.True);
                Assert.That(Vector2.Distance(before, shooter.Position), Is.LessThanOrEqualTo(shooter.MoveSpeed * .025f + .00001f));
            }
            Assert.That(Vector2.Distance(shooter.Position, guard.Position), Is.LessThanOrEqualTo(shooter.Range));
        }

        [Test]
        public void SidesteppingAtAnInterchangeCannotSendAWalkerBackToTheSameCorner()
        {
            var terrain = new FormationBattleTerrainLayout(Array.Empty<FormationBattleTerrainRegion>(),
                new[] { new RectInt(11, 2, 4, 2), new RectInt(15, 3, 6, 2) }, .33f);
            var battle = new FormationBattleModel(71, terrain);
            battle.Units.Clear();
            battle.Defenders.Clear();
            var walker = new FormationFighter
            {
                Id = 1, ArtId = "B23", Position = new Vector2(14f, 2.5f), MoveSpeed = .65f, Alive = true, Enabled = true
            };
            battle.Units.Add(walker);
            battle.Units.Add(new FormationFighter
            {
                Id = 2, ArtId = "M03", Position = new Vector2(13.9039f, 2.8973f), Alive = true, Enabled = true
            });
            var nextPost = new Vector2(18.198f, 2.538f);
            for (int i = 0; i < 40; i++) Call(battle, "Move", walker, nextPost, .025f, true, .05f);
            Assert.That(walker.Position.x, Is.GreaterThan(14.4f));
            Assert.That(Field<double>(walker, "GroundDistanceTravelled"), Is.InRange(.64d, .66d));
        }

        [Test]
        public void WalkingCarrierClosesForItsRiderButCannotExtendTheRidersReach()
        {
            var battle = Party("3-7", "M18", "M03");
            var guard = battle.Defenders.Single();
            var tank = battle.Units[0];
            var dog = battle.Units[1];
            Assert.That((bool)Call(battle, "IsMountedOnCarrier", dog), Is.True);
            Assert.That(dog.Range, Is.LessThan(tank.Range));
            tank.Position = dog.Position = guard.Position + Vector2.left * .98f;
            Assert.That((float)Call(battle, "EffectiveAttackRange", tank, guard), Is.EqualTo(dog.Range));
            Assert.That(Call(battle, "FighterTarget", dog), Is.Null);
            for (int i = 0; i < 50 && Vector2.Distance(tank.Position, guard.Position) > dog.Range; i++)
                Call(battle, "TickCampaignFighter", tank, .025f, false);
            Call(battle, "UpdateRiders");
            Assert.That(dog.Position, Is.EqualTo(tank.Position));
            Assert.That(Call(battle, "FighterTarget", dog), Is.SameAs(guard));
            dog.Alive = false;
            Assert.That((float)Call(battle, "EffectiveAttackRange", tank, guard), Is.EqualTo(tank.Range));
            dog.Alive = true;
            tank.Alive = false;
            Call(battle, "UpdateRiders");
            Assert.That((bool)Call(battle, "IsMountedOnCarrier", dog), Is.False);
            dog.Position += Vector2.left * 2f;
            Assert.That(Call(battle, "FighterTarget", dog), Is.SameAs(guard), "A dismounted fighter can chase again");
            tank.Alive = true;
            Call(battle, "UpdateRiders");
            Assert.That((bool)Call(battle, "IsMountedOnCarrier", dog), Is.False);
        }

        [Test]
        public void RangedPassengerChoosesALegalTargetEvenWhenItsLastTargetIsOutOfReach()
        {
            var battle = Party("1-6", "M18", "M11");
            var tank = battle.Units[0];
            var sniper = battle.Units[1];
            Assert.That((bool)Call(battle, "IsMountedOnCarrier", sniper), Is.True);
            tank.Position = sniper.Position = new Vector2(12, 4);
            var far = battle.Defenders[0];
            var near = battle.Defenders[1];
            foreach (var guard in battle.Defenders) guard.Alive = guard == near || guard == far;
            sniper.TargetId = far.Id;
            far.Position = new Vector2(19, 4);
            near.Position = new Vector2(15, 4);
            near.Range = 1f;
            Assert.That(Call(battle, "FighterTarget", sniper), Is.SameAs(near));
            Assert.That((float)Call(battle, "EffectiveAttackRange", sniper, near), Is.EqualTo(sniper.Range));
            Assert.That((float)Call(battle, "EffectiveAttackRange", tank, near), Is.EqualTo(tank.Range));
        }

        [Test]
        public void CarrierKeepsItsOwnStoppingDistanceWhenRiderCannotReachElevatedTarget()
        {
            var battle = Party("3-7", "M33", "M03");
            var tank = battle.Units[0];
            var rider = battle.Units[1];
            Assert.That((bool)Call(battle, "IsMountedOnCarrier", rider), Is.True);
            var guard = battle.Defenders.Single();
            tank.Position = rider.Position = new Vector2(14, 4);
            guard.Position = new Vector2(17, 4);
            guard.Range = 3f;
            Set(battle, "Terrain", new FormationBattleTerrainLayout(new[]
            {
                new FormationBattleTerrainRegion(new RectInt(16, 3, 3, 3), .35f, true)
            }));
            Assert.That(battle.Terrain.TryApproach(tank.Position, guard.Position, rider.Range, out _, out _), Is.False);
            Assert.That(battle.Terrain.TryApproach(tank.Position, guard.Position, tank.Range, out _, out _), Is.True);
            Assert.That((float)Call(battle, "EffectiveAttackRange", tank, guard), Is.EqualTo(tank.Range));
        }

        [Test]
        public void OnlyAFrontlinerWithinReachCanHoldOffTheHumanPlaneBoss()
        {
            var battle = Party("3-7", "M13", "M14");
            var boss = battle.Defenders.Single();
            Assert.That(boss.IsMakotoBoss, Is.True);
            Assert.That(boss.Range, Is.EqualTo(1.6f));
            var front = battle.Units[0];
            var mage = battle.Units[1];
            Assert.That(mage.Range, Is.GreaterThan(3f));
            mage.Position = boss.Position + Vector2.left * 2.9f;
            float Reach() => (float)Call(battle, "EffectiveAttackRange", mage, boss);

            front.Position = boss.Position + Vector2.left * 1.65f;
            Assert.That(Reach(), Is.EqualTo(boss.Range));
            front.Position = boss.Position + Vector2.left;
            Assert.That(Reach(), Is.EqualTo(mage.Range));
            Assert.That((float)Call(battle, "EffectiveAttackRange", front, boss), Is.EqualTo(front.Range));
            Vector2 from = mage.Position;
            Call(battle, "TickCampaignFighter", mage, .025f, false);
            Assert.That(mage.Position, Is.EqualTo(from));

            front.Alive = false;
            battle.Summons.Add(new FormationFighter { Id = 2001, Position = front.Position, Alive = true, Enabled = true });
            Assert.That(Reach(), Is.EqualTo(boss.Range), "A summon cannot replace a frontliner");
            front.Alive = true;
            front.Enabled = false;
            Assert.That(Reach(), Is.EqualTo(boss.Range));
            Assert.That(boss.Range, Is.EqualTo(1.6f), "The boss still has to strike at its real contact range");

            var alone = Party("3-7", "M14");
            var exposed = alone.Units.Single();
            var solo = alone.Defenders.Single();
            exposed.Position = solo.Position + Vector2.left * 2.9f;
            float initialDistance = Vector2.Distance(exposed.Position, solo.Position);
            for (int i = 0; i < 20; i++) alone.Advance(.025f);
            Assert.That(Vector2.Distance(exposed.Position, solo.Position), Is.LessThan(initialDistance - .05f));
            Assert.That(exposed.DamageDone, Is.Zero, "A lone shooter must close before opening fire");

            var twins = Party("3-5", "M13", "M14");
            var elite = twins.Defenders.Single(d => d.IsMakotoBoss);
            twins.Units[0].Position = elite.Position + Vector2.left;
            twins.Units[1].Position = elite.Position + Vector2.left * 2.9f;
            Assert.That((float)Call(twins, "EffectiveAttackRange", twins.Units[1], elite), Is.EqualTo(elite.Range));
        }

        [TestCase("Makoto", 1, "命中 4 人")]
        [TestCase("Makoto", 2, "减伤 12%")]
        [TestCase("Supernova", 1, "每轮 6 发")]
        [TestCase("Snow", 1, "冻结 2 秒")]
        public void BossWarningStaysAccurateThroughTheHealthRefill(string kind, int phase, string threat)
        {
            var battle = kind == "Snow" ? Fight("3-7", 18) : Fight("3-5");
            var boss = battle.Defenders.Single(g => Get<bool>(g, $"Is{kind}Boss"));
            Set(boss, $"{kind}BossPhase", phase);
            Assert.That(Call(battle, $"Begin{kind}BossTransition", boss), Is.True);
            var record = Field<object>(battle, "Review");
            var format = typeof(FormationBattleController).GetMethod("BattleSignalText", BindingFlags.Static | BindingFlags.NonPublic);
            string Caption() => ((ValueTuple<string, string, Color>)format.Invoke(null, new[] { record })).Item2;
            Assert.That(Field<int>(record, "IncomingPhase"), Is.EqualTo(phase + 1));
            string cue = Caption();
            Assert.That(cue, Does.Contain(threat));
            Set(boss, $"{kind}BossPhase", phase + 1);
            Assert.That(Caption(), Is.EqualTo(cue));
            Call(record, "Reset");
            Assert.That(Field<int>(record, "IncomingPhase"), Is.Zero);
        }

        [Test]
        public void OnlyThreeDistinctRealBodiesCanBreakTheLastPost()
        {
            var model = Party("2-4", "M11", "M31", "M12");
            var target = model.Defenders.First(d => d.Healer);
            float Strike(int index)
            {
                float old = target.Health;
                Call(model, "NativeSegment", model.Units[index], new[] { target }, 100f, 2, false, 0f, false, true);
                return old - target.Health;
            }
            int Count() => (int)Call(model, "EncirclingCount", target);
            float plain = Strike(0);
            Assert.That(Count(), Is.Zero);
            foreach (var other in model.Defenders.Where(d => d != target)) other.Alive = false;
            Assert.That(Get<FormationDefender>(model, "LastPost"), Is.SameAs(target));
            Assert.That(Strike(0), Is.EqualTo(plain).Within(.01));
            Strike(0);
            Strike(1);
            Assert.That(Count(), Is.EqualTo(2));
            Hit(model, model.Units[2], target, 10);
            Assert.That(Count(), Is.EqualTo(2), "Secondary damage cannot supply the missing attack.");
            Strike(2);
            Assert.That(Count(), Is.EqualTo(3));
            Assert.That(Strike(0), Is.EqualTo(plain * 1.5f).Within(.01));
            Assert.That(Hit(model, model.Units[0], target, 10), Is.EqualTo(10).Within(.01));
            foreach (var node in new[] { "1-4", "2-7", "3-5", "3-7" })
                Assert.That(Get<bool>(Fight(node), "EncirclementEnabled"), Is.False, node);
        }

        [Test]
        public void TwoLargeNumbersInTheSameLaneYieldWithoutCrossingOrMovingSideways()
        {
            var go = new GameObject("Popup lanes");
            try
            {
                var board = go.AddComponent<FormationBattleController>();
                var previous = Field<Dictionary<FormationHit, Vector2>>(board, "popupOffsets");
                var next = Field<Dictionary<FormationHit, Vector2>>(board, "nextPopupOffsets");
                var occupied = Field<List<Rect>>(board, "busyPopupAreas");
                var frame = new Rect(0, 0, 1280, 720);
                var hits = new[] { new FormationHit(), new FormationHit() };
                previous[hits[0]] = new Vector2(640, 280);
                previous[hits[1]] = new Vector2(640, 331);
                for (int tick = 1; tick < 30; ++tick)
                {
                    occupied.Clear();
                    for (int i = 0; i < hits.Length; i++)
                    {
                        object[] args = { new Rect(0, 0, 216, 56), frame, 44f, 5, 3, false, hits[i], tick * (2f + i) };
                        Assert.That((bool)Call(board, "ReservePopupArea", args), Is.True);
                        Assert.That(((Rect)args[0]).center.x, Is.EqualTo(640));
                        previous[hits[i]] = next[hits[i]];
                    }
                    Assert.That(occupied.Count, Is.EqualTo(2));
                    Assert.That(occupied[0].Overlaps(occupied[1]), Is.False);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [TestCase(2, 1.15f, 1.25f)]
        [TestCase(4, 1.30f, 1.35f)]
        [TestCase(6, 1.50f, 1.45f)]
        public void BlastConcentratesOnlyAnIsolatedNativeAreaSkill(int tier, float areaBonus, float isolated)
        {
            float Damage(int level, int targets, bool area = true, bool skill = true)
            {
                var model = Fight(role: "M12");
                var attacker = model.Units[0];
                Field<Dictionary<string, int>>(model, "synergyLevels")["爆破"] = level;
                var first = model.Defenders[0];
                float before = first.Health;
                Call(model, "NativeSegment", attacker, model.Defenders.Take(targets).ToArray(),
                    100f, 2, skill, 0f, area, true);
                Assert.That(model.Hits.Count(h => h.FromId == attacker.Id && h.ToId == first.Id), Is.EqualTo(1));
                return before - first.Health;
            }
            float raw = Damage(0, 1);
            Assert.That(raw, Is.Positive);
            Assert.That(Damage(tier, 1), Is.EqualTo(raw * areaBonus * isolated).Within(.02f));
            Assert.That(Damage(tier, 2), Is.EqualTo(raw * areaBonus).Within(.02f));
            Assert.That(Damage(tier, 1, area: false), Is.EqualTo(raw).Within(.02f));
            Assert.That(Damage(tier, 1, skill: false), Is.EqualTo(Damage(0, 1, skill: false)).Within(.02f));
        }

        [Test]
        public void RimeIsAFourMemberDamageWindowAndNeverFreezesTheBoss()
        {
            var m = Fight("3-7", role: "M13");
            var boss = m.Defenders.Single();
            var frost = Field<Dictionary<string, int>>(m, "synergyLevels");
            float Buff(string id) => (float)Call(m, "Buff", boss, id);
            void Chill() => Call(m, "Cold", boss);
            frost["雪怪"] = 2;
            Chill();
            Chill();
            Assert.That(Buff("cold"), Is.Positive);
            Assert.That(Buff("freeze") + Buff("rime"), Is.Zero);
            Set(m, "Clock", 7d);
            frost["雪怪"] = 4;
            Chill();
            Assert.That(Buff("rime"), Is.Zero);
            float coldHit = Hit(m, m.Units[0], boss, 100f);
            Chill();
            Assert.That(Buff("rime"), Is.Positive);
            Assert.That(Buff("freeze"), Is.Zero);
            Assert.That(Hit(m, m.Units[0], boss, 100f), Is.GreaterThan(coldHit * 1.2f));
            Set(m, "Clock", 10d);
            Chill();
            Set(m, "Clock", 11.1d);
            Assert.That(Buff("rime"), Is.Zero, "The six second lock prevents refresh.");
            Set(m, "Clock", 13.1d);
            Chill();
            Assert.That(Buff("rime"), Is.Positive);
        }

        [Test]
        public void SnowTeamCanSpendRimeForSkillChargeExactlyOnce()
        {
            var run = FormationCampaignCombatTests.NewDifficultyRun(71);
            FormationCampaignCombatTests.ReachNode(run, "3-7");
            var lineup = new[] { "M11", "M12", "M13", "M14" }.Select(id =>
                new ShopTrialModel.Piece { Id = FormationCampaignRules.Find(id).CardId, Star = 2 }).ToArray();
            run.Shop.Preset(lineup, Array.Empty<string>(), 6, 0, 0);
            var m = new FormationBattleModel(71);
            m.BindCampaign(run);
            Assert.That(m.ApplyRoster(run.Shop.Bench.Select((p, i) => new FormationRosterEntry
            {
                Instance = p.Instance, ArtId = p.Id, Star = 2, Spawn = new Vector2(8, 1 + i * 2)
            }).ToArray(), 6), Is.True);
            Assert.That(m.StartBattle(), Is.True);
            Assert.That(m.ActiveSynergies["雪怪"], Is.EqualTo(4));
            var boss = m.Defenders.Single();
            var breaker = m.Units.Single(f => f.ArtId == "M13");
            var mage = m.Units.Single(f => f.ArtId == "M12");
            Call(m, "Cold", boss);
            Call(m, "Cold", boss);
            Assert.That(Call(m, "FrozenForDamage", boss), Is.True);
            mage.SkillCharge = 0;
            breaker.SkillCharge = breaker.SkillRequired;
            Assert.That(Call(m, "CastCampaignSkill", breaker, boss, false), Is.True);
            m.Advance(.025f);
            Assert.That(mage.SkillCharge, Is.InRange(3f, 3.05f));
            Assert.That(Call(m, "FrozenForDamage", boss), Is.False);
            Call(m, "Cold", boss);
            Assert.That(Call(m, "FrozenForDamage", boss), Is.False);
        }

        [Test]
        public void IceRingReadsColdAndFreezeBeforeApplyingItsOwnCold()
        {
            var m = Fight(role: "M12");
            var caster = m.Units[0];
            var guard = m.Defenders.First(d => !Get<bool>(d, "HasBossHealthPhases"));
            guard.MaxHealth = guard.Health = 10000;
            guard.MagicResistance = guard.Shield = 0;
            caster.Attack = 100;
            float HitRing()
            {
                float before = guard.Health;
                Call(m, "FrostRing", caster, guard);
                return before - guard.Health;
            }
            Assert.That(HitRing(), Is.EqualTo(350).Within(.02f));
            Assert.That((float)Call(m, "Buff", guard, "cold"), Is.Positive);
            Assert.That(HitRing(), Is.EqualTo(410).Within(.02f));
            Assert.That((float)Call(m, "Buff", guard, "freeze"), Is.Positive);
            Assert.That(HitRing(), Is.EqualTo(490).Within(.02f));
            Set(m, "Clock", 7d);
            Assert.That(HitRing(), Is.EqualTo(350).Within(.02f));
        }

        [Test]
        public void IlluminationBeginsAfterContactAndOnlyBenefitsNativeHitsForSixSeconds()
        {
            var m = Fight(role: "B05");
            var caster = m.Units[0];
            var guard = m.Defenders[0];
            float Strike(bool skill) => (float)Call(m, "NativeSegment", caster, new[] { guard },
                100f, 2, skill, 0f, true, true);
            Assert.That(Strike(true), Is.EqualTo(100).Within(.01f));
            Assert.That(Strike(false), Is.EqualTo(112).Within(.01f));
            Assert.That(Hit(m, caster, guard, 100), Is.EqualTo(100).Within(.01f));
            Set(m, "Clock", 5.99d);
            Assert.That(Strike(true), Is.EqualTo(112).Within(.01f));
            Set(m, "Clock", 6d);
            Assert.That(Strike(false), Is.EqualTo(112).Within(.01f), "A second cast refreshes the same effect");
            Set(m, "Clock", 12d);
            Assert.That(Strike(false), Is.EqualTo(100).Within(.01f));
        }

        [TestCase(2, .15f)]
        [TestCase(4, .20f)]
        [TestCase(6, .25f)]
        public void RushBenefitsFirstAutoOnlyAndDoesNotErasePassiveSpeed(int tier, float extra)
        {
            var m = Fight(role: "M16");
            var unit = m.Units[0];
            Field<Dictionary<string, int>>(m, "synergyLevels")["迅攻"] = tier;
            float Interval()
            {
                Call(m, "RefreshCampaignStats", unit);
                return unit.Interval;
            }
            float before = Interval();
            Call(m, "TryRushOpening", unit);
            Assert.That((float)Call(m, "Buff", unit, "rush_start"), Is.EqualTo(extra));
            Assert.That(Interval(), Is.LessThan(before));
            Set(m, "Clock", 5d);
            Call(m, "TryRushOpening", unit);
            Set(m, "Clock", 6d);
            Assert.That(Interval(), Is.EqualTo(before).Within(.0001f));
        }

        [TestCase(2, 6, .75f)]
        [TestCase(4, 5, .95f)]
        [TestCase(6, 4, 1.15f)]
        [TestCase(8, 3, 1.45f)]
        public void PhysicalComboCountsSegmentsAndPiercesOnlyPositiveArmor(int level, int required, float ratio)
        {
            foreach (float armor in new[] { 40f, -10f })
            {
                var m = Fight(role: "B25");
                var unit = m.Units[0];
                var guard = m.Defenders[0];
                Field<Dictionary<string, int>>(m, "synergyLevels")["连击"] = level;
                guard.Armor = armor;
                unit.Position = guard.Position - Vector2.right * .9f;
                unit.TargetId = guard.Id;
                unit.Attack = 100;
                void Strike() => Call(m, "NativeSegment", unit, new[] { guard }, 100f, 0, true, 0f, false, true);
                for (int i = 1; i < required; i++) Strike();
                Assert.That((float)Call(m, "Stack", unit, "combo_count"), Is.Zero);
                Strike();
                Assert.That((float)Call(m, "Stack", unit, "combo_count"), Is.EqualTo(1));
                Assert.That((float)Call(m, "Stack", unit, "combo_damage"),
                    Is.EqualTo(100 * ratio - (armor > 0 ? armor * .7f : armor)).Within(.01f));
            }
        }

        [Test]
        public void ActualLossExplainsAHealerSurvivingOrTheDistanceStillMissing()
        {
            var m = Fight();
            var actor = m.Units[0];
            var medic = m.Defenders.First(d => d.Healer);
            var read = typeof(FormationBattleController).GetMethod("BattleLossDetail", BindingFlags.Static | BindingFlags.NonPublic);
            string Message() => (string)read.Invoke(null, new object[] { m });
            medic.HealingDone = 300;
            Assert.That(Message(), Does.Contain("医疗存活").And.Contain("300"));
            var review = Field<object>(m, "Review");
            review.GetType().GetField("ClearedAt", Any).SetValue(review, m.Clock);
            actor.Position = new Vector2(FormationBattleModel.Width - 3, 2);
            Assert.That(Message(), Does.Contain("距蓝门").And.Contain("2"));
            actor.Alive = false;
            Assert.That(Message(), Does.Contain("没有存活本体"));
        }

        [Test]
        public void SuiWarnsOnTheActualGuardAndCanReturnToAutomaticTargeting()
        {
            var run = FormationCampaignCombatTests.NewDifficultyRun(17);
            Assert.That(run.SelectSuiCentre(new Vector2Int(2, 2)), Is.True);
            Assert.That((bool)Call(run, "FollowSuiTarget"), Is.True);
            Assert.That(run.SuiCentre, Is.Null);

            var m = Fight(role: "B21");
            var actor = m.Units[0];
            var guard = m.Defenders[0];
            var cue = Call(m, "PrepareSuiClawStrike", actor, null, 0, guard, 1d, 6d);
            Assert.That(Field<Vector2>(cue, "Center"), Is.EqualTo(guard.Position));
            Assert.That(Field<int>(cue, "AnchorId"), Is.EqualTo(guard.Id));
            guard.Alive = false;
            var substitute = m.Defenders.Where(g => g.Alive).OrderBy(g => (g.Position - guard.Position).sqrMagnitude)
                .ThenBy(g => g.Id).First();
            Assert.That((Vector2)Call(m, "ResolveSuiLanding", cue), Is.EqualTo(substitute.Position));
        }

        [Test]
        public void ArmorCounterDoesNotConsumeTheCrawlersOwnRetaliation()
        {
            var m = Fight(role: "M33", gear: "BD");
            var actor = m.Units[0];
            var guard = m.Defenders[0];
            actor.Position = guard.Position + Vector2.left;
            Hit(m, guard, actor, actor.MaxHealth * .32f);
            Assert.That(Field<float>(actor, "ShieldDamageTaken"), Is.EqualTo(actor.MaxHealth * .14f).Within(.1));
            Assert.That((string)Call(m, "BattleItemResult", actor, "BD"), Does.Contain("反击 1 次"));
            Assert.That(m.Hits.Count(h => h.FromId == actor.Id && h.ToId == guard.Id && h.Amount > 0), Is.EqualTo(2));
        }

        [Test]
        public void ReactiveArmorProtectsOnceAndShieldguardCanCastBeforeMeleeRange()
        {
            var m = Fight(role: "M18", gear: "BD");
            var actor = m.Units[0];
            var guard = m.Defenders.First(d => d.Healer);
            actor.Position = new Vector2(10.75f, 2);
            foreach (var d in m.Defenders) d.Position = new Vector2(18, 2);
            actor.SkillCharge = actor.SkillRequired - 6;
            Hit(m, guard, actor, actor.MaxHealth * .20f);
            Assert.That(Field<float>(actor, "ShieldDamageTaken"), Is.EqualTo(actor.MaxHealth * .14f).Within(.1));
            Assert.That(guard.Health, Is.LessThan(guard.MaxHealth));
            Assert.That(actor.SkillCharge, Is.EqualTo(actor.SkillRequired));
            Assert.That((string)Call(m, "BattleItemResult", actor, "BD"), Does.Contain("反击 1 次"));
            Hit(m, guard, actor, 50);
            Assert.That(Field<float>(actor, "ShieldDamageTaken"), Is.EqualTo(actor.MaxHealth * .14f).Within(.1));
            Call(m, "TickCampaignFighter", actor, .025f, false);
            Assert.That(m.SkillCasts.Count, Is.EqualTo(1));
        }

        [Test]
        public void ShieldguardCoversOnlyNearbyAlliesAndOnlyOnce()
        {
            var m = Fight(role: "M18");
            var guard = m.Units[0];
            guard.SkillCharge = 0;
            var ally = new FormationFighter { Id = 87, Position = guard.Position + new Vector2(3.1f, 0), Alive = true };
            Call(m, "OnGuardHit", ally);
            Assert.That(guard.SkillCharge, Is.Zero);
            ally.Position = guard.Position + new Vector2(0, 3);
            Call(m, "OnGuardHit", ally);
            Assert.That(guard.SkillCharge, Is.EqualTo(6));
            Call(m, "OnGuardHit", guard);
            Assert.That(guard.SkillCharge, Is.EqualTo(6));
        }

        [Test]
        public void CampaignDescriptionsKeepPvpAndHistoricalVariantsSeparate()
        {
            var tuning = typeof(FormationBattleModel).Assembly.GetType("YesterdayConvoy.FormationAssaultTuning");
            var describe = tuning.GetMethod("Describe", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (var (key, fragment) in new[] { ("连击", "75/95/115/145%"), ("迅攻", "15/20/25%"),
                ("FF", "35%"), ("BD", "14%"), ("CD", "12秒"), ("BC", "首次"), ("B05", "照亮"),
                ("便车", "步行载具"), ("M18", "3格内"), ("M12", "140%"), ("M17", "18%") })
            {
                string old = FormationCampaignRules.FindRecord(key)?.Effect ?? FormationCampaignRules.Find(key).Effect;
                Assert.That(describe.Invoke(null, new object[] { key, old, false }), Does.Contain(fragment), key);
                Assert.That(describe.Invoke(null, new object[] { key, old, true }), Does.Contain(fragment), key);
            }
            FormationBalanceV09.Select(FormationBalanceV09.Variant.Baseline);
            Assert.That(describe.Invoke(null, new object[] { "FF", "original", false }), Is.EqualTo("original"));
        }

        [Test]
        public void RoleMomentsDistinguishShieldContactFromLifeDamageAndRecordOnePeak()
        {
            var m = Fight(role: "M30", gear: "BD");
            var actor = m.Units[0];
            var post = m.Defenders.First(d => d.Healer);
            var record = Call(m, "RoleMoments", actor);
            Set(m, "Clock", 8d);
            Hit(m, post, actor, 1);
            Assert.That(Field<double>(record, "FirstThreat"), Is.EqualTo(8));
            Assert.That(actor.Health, Is.EqualTo(actor.MaxHealth));
            Assert.That(Field<double>(record, "FirstHit"), Is.EqualTo(-1));
            Set(m, "Clock", 10d);
            Hit(m, actor, post, 30);
            Set(m, "Clock", 11d);
            float peak = Hit(m, actor, post, 80);
            Set(m, "Clock", 12d);
            Hit(m, actor, post, 20);
            Assert.That(Field<double>(record, "FirstHit"), Is.EqualTo(10));
            Assert.That(Field<float>(record, "Peak"), Is.EqualTo(peak));
            Assert.That(Field<double>(record, "PeakAt"), Is.EqualTo(11));
        }

        [Test]
        public void MirrorUsesSecondCastAndDoesNotMultiplyRecordedDamageAgain()
        {
            var m = Fight(role: "M29", gear: "FF");
            var actor = m.Units[0];
            var guard = m.Defenders.First(d => d.Healer);
            var state = Call(m, "State", actor);
            var casts = state.GetType().GetField("Casts", Any);
            Set(m, "Clock", 80d);
            actor.LastSkillAt = 79;
            Assert.That(Call(m, "Shield", actor, actor, 100f, 8d, "native", false), Is.True);
            Assert.That(Call(m, "Shield", actor, actor, 10f, 8d, "reactive", false), Is.True);
            Field<Dictionary<int, float>>(state, "SkillDamage")[guard.Id] = 100;
            float before = guard.Health;
            casts.SetValue(state, 1);
            Call(m, "ReplayMirror", actor, 1);
            Assert.That(guard.Health, Is.EqualTo(before));
            casts.SetValue(state, 2);
            Call(m, "ReplayMirror", actor, 1);
            Assert.That(guard.Health, Is.EqualTo(before - 35).Within(.01));
            Assert.That(actor.Shield, Is.EqualTo(145).Within(.01));
            Assert.That((string)Call(m, "BattleItemResult", actor, "FF"), Does.Contain("重演 1 次"));
        }

        [Test]
        public void SpringGrantsOpeningChargeOnlyOnceAndGearReportsAppliedCharge()
        {
            var m = Fight(role: "M16", gear: "BC");
            var actor = m.Units[0];
            actor.SkillCharge = 0;
            var state = Call(m, "State", actor);
            for (int i = 1; i <= 3; i++)
            {
                state.GetType().GetField("Autos", Any).SetValue(state, i);
                Call(m, "CompleteAuto", actor, true);
                Assert.That(actor.SkillCharge, Is.EqualTo(new[] { 2, 3, 5 }[i - 1]));
            }
            Assert.That((string)Call(m, "BattleItemResult", actor, "BC"), Does.Contain("回复 2 技力"));
            Assert.That((int)Call(m, "ItemCount", actor, "BC"), Is.EqualTo(1));
        }

        [Test]
        public void CorrosionPulseMayKillTwoSummonsDuringTheSameContact()
        {
            var m = Fight("2-5");
            var guard = m.Defenders.First();
            var u = m.Units.First();
            u.Position = new Vector2(13, 3);
            u.MaxHealth = u.Health = 100000;
            guard.Attack = 200;
            Call(m, "SpawnDog", u);
            Call(m, "SpawnDog", u);
            Assert.That(m.Summons.Count, Is.EqualTo(2));
            foreach (var dog in m.Summons) dog.Health = 1;
            object kit = Call(m, "Kit", guard);
            kit.GetType().GetField("ArchivedAmmo", Any).SetValue(kit, 1);
            Call(m, "AccumulateArchivedCorrosion", guard, kit, u, 1000f);
            Assert.DoesNotThrow(() => m.Advance(.025f));
            Assert.That(m.Summons, Is.Empty);
            Assert.That(u.Alive, Is.True);
        }

        [Test]
        public void DamagePressureIsSymmetricDoesNotRepeatOnTransfersAndSkipsFirstPlane()
        {
            var m = Fight();
            var actor = m.Units[0];
            var post = m.Defenders.First(d => d.Healer);
            float initial = Hit(m, actor, post, 30);
            float incoming = Hit(m, post, actor, 30);
            float share = Hit(m, post, actor, 10, true);
            foreach (var (at, percent) in new[] { (39.975, 0), (40d, 20), (60d, 40), (80d, 60) })
            {
                Set(m, "Clock", at);
                Assert.That(Get<int>(m, "EscalationPercent"), Is.EqualTo(percent));
                float scale = 1 + percent * .01f;
                Assert.That(Hit(m, actor, post, 30), Is.EqualTo(initial * scale).Within(.01));
                Assert.That(Hit(m, post, actor, 30), Is.EqualTo(incoming * scale).Within(.01));
                Assert.That(Hit(m, post, actor, 10, true), Is.EqualTo(share).Within(.01));
            }
            var early = Fight("1-4");
            Set(early, "Clock", 81d);
            Assert.That(Get<int>(early, "EscalationPercent"), Is.Zero);
        }

        [Test]
        public void ReviewSeparatesAbsorbedDamageAndActualHealthLossAndCountsOnlyRealKills()
        {
            var m = Fight();
            var actor = m.Units[0];
            var medic = m.Defenders.First(d => d.Healer);
            object record = Field<object>(m, "Review");
            Assert.That(Call(m, "Shield", actor, actor, 80f, 5d, "test", false), Is.True);
            float previous = actor.Health;
            Hit(m, medic, actor, 115);
            Assert.That(Field<float>(actor, "ShieldDamageTaken"), Is.EqualTo(80).Within(.01));
            Assert.That(Field<float>(actor, "HealthDamageTaken"), Is.EqualTo(previous - actor.Health).Within(.01));
            var other = m.Defenders.First(d => !d.Healer);
            Hit(m, actor, other, 1000000);
            Hit(m, actor, medic, 1000000);
            Assert.That(Field<FormationDefender>(record, "FirstDefeat"), Is.SameAs(other));
            Assert.That(Field<FormationActor>(record, "MedicBreaker"), Is.SameAs(actor));
            Assert.That(Field<int>(record, "LongestChain"), Is.EqualTo(2));
            Assert.That(Field<object>(record, "Current").ToString(), Is.EqualTo("Chain"));
            // A new, isolated defeat can reset the running count while the previous banner is visible.
            Call(record, "Contact", m.Clock + 1.3, actor, m.Defenders.First(d => d.Alive), 1f, true);
            Assert.That(Field<int>(record, "ChainCount"), Is.EqualTo(1));
            Assert.That(Field<int>(record, "SignalCount"), Is.EqualTo(2));
            Call(record, "Reset");
            Assert.That(Field<double>(record, "FirstDefeatAt"), Is.EqualTo(-1));
            Assert.That(Field<FormationDefender>(record, "MedicDefeat"), Is.Null);
            Assert.That(Field<int>(record, "LongestChain"), Is.Zero);
        }

        [Test]
        public void ChainWindowIncludesFortyFourFixedStepsAtAnyPointInTheFight()
        {
            var m = Fight();
            object record = Field<object>(m, "Review");
            foreach (int start in new[] { 200, 497, 832, 3320 })
            foreach (int gap in new[] { 43, 44, 45 })
            {
                Call(record, "Reset");
                double clock = 0;
                for (int i = 0; i < start; i++) clock += .025;
                Call(record, "Contact", clock, m.Units[0], m.Defenders[0], 1f, true);
                for (int i = 0; i < gap; i++) clock += .025;
                Call(record, "Contact", clock, m.Units[0], m.Defenders[1], 1f, true);
                int expected = gap <= 44 ? 2 : 1;
                Assert.That(Field<int>(record, "LongestChain"), Is.EqualTo(expected), $"at {start}, gap {gap}");
                Assert.That(Field<int>(record, "ChainCount"), Is.EqualTo(expected));
            }
        }

        [TestCase(true, 0d, true)]
        [TestCase(false, 1.1, true)]
        [TestCase(false, 2.075, true)]
        [TestCase(true, 2.1, false)]
        public void TwinPhaseWarningsUseBothIncomingFormsAndDropDefeatedGuards(bool makotoFirst, double delay, bool together)
        {
            var battle = Fight("3-5");
            var makoto = battle.Defenders.Single(g => g.IsMakotoBoss);
            var supernova = battle.Defenders.Single(g => g.IsSupernovaBoss);
            var first = makotoFirst ? makoto : supernova;
            var second = makotoFirst ? supernova : makoto;
            Set(makoto, "MakotoBossPhase", 2);
            object record = Field<object>(battle, "Review");
            var format = typeof(FormationBattleController).GetMethod("BattleSignalText", BindingFlags.Static | BindingFlags.NonPublic);
            (string Tag, string Text, Color Color) Caption() =>
                ((string, string, Color))format.Invoke(null, new[] { record });
            void Begin(FormationDefender guard, double at)
            {
                Set(battle, "Clock", at);
                Assert.That(Call(battle, guard == makoto ? "BeginMakotoBossTransition" : "BeginSupernovaBossTransition", guard), Is.True);
            }
            Begin(first, 17.3);
            Begin(second, 17.3 + delay);
            Assert.That(Field<int>(record, "Transitions"), Is.EqualTo(2));
            Assert.That(Field<FormationActor>(record, "SignalSource"), Is.SameAs(second));
            Assert.That(Get<bool>(record, "BothChanging"), Is.EqualTo(together));
            Assert.That(Caption().Text, Does.Contain(makotoFirst ? "维什戴尔" : "结城理"));
            if (together)
            {
                var pair = Caption();
                Assert.That(pair.Tag, Is.EqualTo("双线转阶"));
                Assert.That(pair.Text, Does.Contain("3/3 · 减伤回血").And.Contain("2/2 · 6 发齐射"));
                Set(makoto, "MakotoBossPhase", 3);
                Set(supernova, "SupernovaBossPhase", 2);
                Assert.That(Caption().Text, Is.EqualTo(pair.Text));
                second.Alive = false;
                Assert.That(Get<bool>(record, "BothChanging"), Is.False);
                Assert.That(Get<FormationDefender>(record, "PhaseGuard"), Is.SameAs(first));
                Assert.That(Caption().Text, Does.Contain(makotoFirst ? "减伤 12%" : "每轮 6 发"));
                first.Alive = false;
                Assert.That(Call(record, "SignalVisible", battle.Clock), Is.False);
            }
            else Assert.That(Caption().Text, Does.Not.Contain("结城理"));
            Call(record, "Reset");
            Assert.That(Field<FormationDefender>(record, "ConcurrentGuard"), Is.Null);
            Assert.That(Field<int>(record, "ConcurrentPhase"), Is.Zero);
        }

        [Test]
        public void DirectCommanderDamageSharesPressureAndCanStartTheChain()
        {
            var m = Fight(commander: true);
            var medic = m.Defenders.First(d => d.Healer);
            var record = Field<object>(m, "Review");
            var source = Field<FormationActor>(m, "commanderSourceActor");
            float Command(float raw) => (float)Call(m, "DealCommanderDamage", medic, raw, 2);
            var initial = Command(30);
            Assert.That(Field<FormationActor>(record, "FirstAttacker"), Is.SameAs(source));
            Set(m, "Clock", 60d);
            Assert.That(Command(30), Is.EqualTo(initial * 1.4f).Within(.01));
            Command(1000000);
            Assert.That(Field<FormationActor>(record, "MedicBreaker"), Is.SameAs(source));
            Assert.That(Field<FormationActor>(record, "Breaker"), Is.SameAs(source));
            Assert.That(Field<float>(medic, "HealthDamageTaken"), Is.EqualTo(m.CommanderDamageDone).Within(.01));
            Hit(m, m.Units[0], m.Defenders.First(d => d.Alive), 1000000);
            Assert.That(Field<int>(record, "LongestChain"), Is.EqualTo(2));
        }

        [Test]
        public void PhaseTransitionIsNotAFirstDefeat()
        {
            var m = Fight("3-7");
            var boss = m.Defenders.Single();
            var record = Field<object>(m, "Review");
            Hit(m, m.Units[0], boss, 10000000);
            Assert.That(boss.Alive, Is.True);
            Assert.That(Field<int>(record, "Transitions"), Is.EqualTo(1));
            Assert.That(Field<double>(record, "FirstDefeatAt"), Is.EqualTo(-1));
            Assert.That(Field<object>(record, "Current").ToString(), Is.EqualTo("PhaseChange"));
        }

        [Test]
        public void ExitAcceleratesOnlyPresentationAndKeepsTheClockAndRealGate()
        {
            FormationBattleModel Cleared()
            {
                var m = Fight();
                foreach (var d in m.Defenders) d.Alive = false;
                m.Advance(.025f);
                Assert.That(m.Phase, Is.EqualTo(FormationPhase.Exiting));
                return m;
            }
            var normal = Cleared();
            var fast = Cleared();
            float Frame(float scale = 1f) => (float)Call(fast, "BattleFrameSeconds", .025f, scale);
            Assert.That(Frame(), Is.EqualTo(.025f));
            normal.Advance(90);
            fast.Advance(1.10f);
            Assert.That(Frame(), Is.GreaterThan(.1f));
            Assert.That(Frame(.35f), Is.EqualTo(.025f * .35f));
            fast.Paused = true;
            double at = fast.Clock;
            fast.Advance(Frame());
            Assert.That(fast.Clock, Is.EqualTo(at));
            fast.Paused = false;
            for (int i = 0; i < 3600 && fast.Phase == FormationPhase.Exiting; i++) fast.Advance(Frame());
            Assert.That(fast.Phase, Is.EqualTo(FormationPhase.Won));
            Assert.That(fast.Clock, Is.EqualTo(normal.Clock).Within(.00001));
            Assert.That(Field<FormationFighter>(Field<object>(fast, "Review"), "GateRunner"), Is.SameAs(fast.Units[0]));
            Assert.That(fast.Units[0].Position.x, Is.GreaterThanOrEqualTo(FormationBattleModel.Width - 1.0001f));
            fast = Cleared();
            fast.Advance(1.10f);
            fast.LimitSeconds = fast.Clock + 10.05;
            Assert.That(Frame(), Is.EqualTo(.05f).Within(1e-5));
            fast.Advance(Frame());
            Assert.That(Frame(), Is.EqualTo(.025f));
            fast.LimitSeconds = fast.Clock + .05;
            fast.Advance(.1f);
            Assert.That(fast.Phase, Is.EqualTo(FormationPhase.Lost));
        }

        [Test]
        public void PopupCombinesOnlySameWindowTargetAndKindAndDoesNotChangeHits()
        {
            var type = typeof(FormationBattleController);
            var item = type.GetNestedType("BattlePopup", BindingFlags.NonPublic);
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(item));
            var hits = new[]
            {
                new FormationHit { At = 1.01, ToId = 1, Amount = 12 },
                new FormationHit { At = 1.03, ToId = 1, Amount = 34 },
                new FormationHit { At = 1.05, ToId = 1, Amount = 55, Heal = true },
                new FormationHit { At = 1.08, ToId = 2, Amount = 14 },
                new FormationHit { At = 1.10, ToId = 1, Amount = 16 },
                new FormationHit { At = 1.11, ToId = 1, Amount = 37, Killed = true },
                new FormationHit { At = 1.24, ToId = 1, Amount = 17 }
            };
            Set(hits[4], "DamageType", 1);
            type.GetMethod("GroupBattleHits", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { hits, 1.26, list });
            Assert.That(list.Count, Is.EqualTo(6));
            var combined = list.Cast<object>().Single(x => Field<int>(x, "Count") == 2);
            Assert.That(Field<float>(combined, "Total"), Is.EqualTo(46));
            Assert.That(list.Cast<object>().Sum(x => Field<float>(x, "Total")), Is.EqualTo(hits.Sum(x => x.Amount)));
            Assert.That(hits[0].Amount, Is.EqualTo(12));
            Assert.That(hits[1].Amount, Is.EqualTo(34));
        }

        [Test]
        public void LossBarHoldsOnceThenCatchesUpEvenUnderConstantDamage()
        {
            Type t = typeof(FormationBattleController).GetNestedType("HealthGhostState", BindingFlags.NonPublic);
            var state = Activator.CreateInstance(t);
            float Sample(double time, float hp, double refill = -1) =>
                (float)Call(state, "Sample", time, refill, hp);
            Assert.That(Sample(0, 1), Is.EqualTo(1f));
            Assert.That(Sample(.1, .7f), Is.EqualTo(1f));
            Assert.That(Sample(.24, .7f), Is.EqualTo(1f));
            Assert.That(Sample(.3, .6f), Is.LessThan(1f));
            float held = Sample(.34, .55f);
            Assert.That(Sample(.34, .55f), Is.EqualTo(held), "Pause freezes the trailing bar");
            Assert.That(Sample(.7, .55f), Is.EqualTo(.55f).Within(.001));
            Assert.That(Sample(.8, .2f), Is.EqualTo(.55f));
            Assert.That(Sample(.9, .28f), Is.EqualTo(.28f), "Recovery clears the old loss");
            Assert.That(Sample(1, .05f, .98), Is.EqualTo(.05f), "A new health phase starts clean");
            Assert.That(Sample(0, .01f), Is.EqualTo(.01f), "The next battle starts clean");
        }

        [TestCase("1-9", 20008, 72, 59, 67)]
        [TestCase("2-7", 90119, 108, 88, 100)]
        [TestCase("3-7", 293230, 151, 124, 140)]
        public void DefaultPressureCountsEveryPhaseOnce(string node, int total, int snow, int supernova, int makoto)
        {
            var seen = new HashSet<string>();
            for (int seed = 71; seed < 128 && seen.Count < 3; ++seed)
            {
                var m = Fight(node, seed);
                var guard = m.Defenders.Single();
                if (!seen.Add(guard.ArtId)) continue;
                float remaining = guard.MaxHealth + (float)Call(m, "GuardFutureHealth", guard);
                Assert.That(remaining, Is.EqualTo(total).Within(.1f), guard.ArtId);
                float phases = 0;
                for (int i = 1; i <= Get<int>(guard, "BossHealthPhaseCount"); ++i)
                {
                    phases += (float)Call(m, "ScoutPhaseHealth", guard, i);
                    Assert.That((string)Call(m, "ScoutPhaseThreat", guard, i), Is.Not.Empty);
                }
                Assert.That(phases, Is.EqualTo(remaining), guard.ArtId);
                Assert.That(guard.Attack, Is.EqualTo(guard.ArtId switch
                    { "D27" => snow, "D31" => supernova, "D36" => makoto, _ => -1 }), guard.ArtId);
            }
            Assert.That(seen, Is.EquivalentTo(new[] { "D27", "D31", "D36" }));
        }

        [Test]
        public void BothDualEliteLayoutsKeepTheirStagesAndExposeOnlyTheSupernovaWing()
        {
            var layouts = new HashSet<string>();
            for (int seed = 31; seed <= 55; ++seed)
            {
                var m = Fight("3-5", seed);
                string layout = Get<string>(m, "GuardFormationId");
                layouts.Add(layout);
                var nova = m.Defenders.Single(d => d.IsSupernovaBoss);
                var makoto = m.Defenders.Single(d => d.IsMakotoBoss);
                var point = m.Defenders.Single(d => Field<bool>(d, "ExposedPost"));
                var rolls = Field<IDictionary>(m.Campaign, "rolledDefenses");
                var plan = Field<object>(rolls[m.Campaign.NodeIndex], "Item2");
                var slots = Get<IEnumerable>(Field<object>(plan, "Layout"), "Guards").Cast<object>().ToArray();
                var wing = Get<object>(slots[Array.IndexOf(Field<string[]>(plan, "ArtIds"), "D31")], "Wing");
                var post = slots[Field<int>(plan, "PointIndex")];
                Assert.That(Get<object>(post, "Wing"), Is.SameAs(wing));
                Assert.That(Get<Vector2Int>(post, "Cell"), Is.EqualTo(Vector2Int.RoundToInt(point.Position)));
                Assert.That(Get<bool?>(point, "FrontGuardPost"), Is.True);
                Assert.That(point.IsSupernovaBoss || point.IsMakotoBoss || point.Healer, Is.False);
                Assert.That(Get<int>(nova, "BossHealthPhaseCount"), Is.EqualTo(2));
                Assert.That(Get<int>(makoto, "BossHealthPhaseCount"), Is.EqualTo(3));
                Assert.That(Get<bool>(m, "EncirclementEnabled"), Is.False);
                Assert.That(m.Defenders.Sum(d => d.MaxHealth + (float)Call(m, "GuardFutureHealth", d)),
                    Is.EqualTo(514500 * (layout == "Q" ? .96f : 1) * .43f * 1.05f).Within(10));
            }
            Assert.That(layouts, Is.EquivalentTo(new[] { "P", "Q" }));
        }

        [Test]
        public void AuthoredFormationsExposeTheirClosestFrontlinerAndPlaneBossesDoNot()
        {
            foreach (var node in new[] { "1-3", "1-4", "2-2", "2-5", "3-4" })
            {
                var m = Fight(node);
                var point = m.Defenders.Single(d => Field<bool>(d, "ExposedPost"));
                var front = m.Defenders.Where(d => Get<bool?>(d, "FrontGuardPost") == true);
                Assert.That(point.Position.x, Is.EqualTo(front.Min(d => d.Position.x)), node);
                Assert.That(point.Healer, Is.False);
                Assert.That(m.Defenders.Any(d => d.Healer), Is.True);
            }
            Assert.That(Fight("2-7").Defenders.Any(d => Field<bool>(d, "ExposedPost")), Is.False);
        }
    }
}
