using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationPolishBatchTests
    {
        const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static ShopTrialModel NewShop(int seed = 71)
        {
            var shop = new ShopTrialModel(FormationCampaignRules.AllUnits.Select(unit =>
                new ShopTrialModel.Role { Id = unit.CardId, Name = unit.Name, Cost = unit.Cost }), seed);
            shop.EnableFormationEconomy();
            return shop;
        }

        static bool CompleteOpeningDelivery(FormationShopSession session) =>
            (bool)typeof(FormationShopSession).GetMethod("CompleteOpeningDelivery", AnyInstance).Invoke(session, null);

        [Test]
        public void RewardNodesUseOnePercentOfScaledStageHealthNotFixedOne()
        {
            var session = new FormationShopSession(71, fullCampaign: true);
            var run = session.Run;
            CompleteOpeningDelivery(session);
            while (run.HasBlockingChoice) run.Choose(0);

            foreach (var (nodeId, expectedTotal) in new[] { ("1-1", 7), ("1-2", 13), ("1-8", 48), ("2-6", 219), ("3-6", 696) })
            {
                while (run.CurrentNode.Id != nodeId)
                {
                    while (run.HasBlockingChoice) run.Choose(0);
                    if (run.CurrentNode.Kind != "补给" && !run.NodeSettled)
                        run.SettleBattle(true, 1, 3, 0, false);
                    run.AdvanceNode();
                }
                var model = new FormationBattleModel(71);
                model.BindCampaign(run);
                Assert.That(model.Defenders.Sum(guard => guard.MaxHealth), Is.EqualTo(expectedTotal).Within(.1f), nodeId);
                Assert.That(model.Defenders.All(guard => guard.MaxHealth > 1), Is.True, nodeId);
            }
        }

        [Test]
        public void EveryDamageHitShowsDamageNumberIncludingSmallAndEnemyHits()
        {
            var showProp = typeof(FormationHit).GetProperty("ShowDamageNumber", AnyInstance);
            var expectedProp = typeof(FormationHit).GetProperty("ExpectedDamage", AnyInstance);
            var outgoingProp = typeof(FormationHit).GetProperty("IsOutgoingDamage", AnyInstance);

            FormationHit MakeHit(float amount, float expected, bool outgoing, bool heal)
            {
                var hit = new FormationHit { Amount = amount, Heal = heal };
                expectedProp.SetValue(hit, expected);
                outgoingProp.SetValue(hit, outgoing);
                return hit;
            }

            Assert.That((bool)showProp.GetValue(MakeHit(12, 50, true, false)), Is.True);
            Assert.That((bool)showProp.GetValue(MakeHit(45, 45, false, false)), Is.True);
            Assert.That((bool)showProp.GetValue(MakeHit(80, 0, false, true)), Is.False);
            Assert.That((bool)showProp.GetValue(MakeHit(0, 0, true, false)), Is.False);
        }

        [Test]
        public void DefeatSquadHealthLossMatchesCurrencyWarsEarlyAndLateCurve()
        {
            int MeasureLoss(string nodeId, int initial, int remaining, bool bossAlive = false)
            {
                var shop = NewShop(42);
                var run = new FormationCampaignRun(shop, 42);
                while (run.HasBlockingChoice) run.Choose(0);
                while (run.CurrentNode.Id != nodeId)
                {
                    while (run.HasBlockingChoice) run.Choose(0);
                    if (run.CurrentNode.Kind != "补给" && !run.NodeSettled)
                        run.SettleBattle(true, 1, 3, 0, false);
                    run.AdvanceNode();
                }
                while (run.HasBlockingChoice) run.Choose(0);
                int before = run.SquadHP;
                run.SettleBattle(false, .3f, initial, remaining, bossAlive);
                return before - run.SquadHP;
            }

            int plane1Loss = MeasureLoss("1-3", 5, 3);
            int plane2Loss = MeasureLoss("2-1", 6, 4);
            int plane3Loss = MeasureLoss("3-4", 9, 6);
            Assert.That(plane1Loss, Is.InRange(20, 30));
            Assert.That(plane2Loss, Is.InRange(35, 45));
            Assert.That(plane3Loss, Is.InRange(50, 62));
        }

        [Test]
        public void RangedAttackerMovesInsideTargetRangeBeforeAttacking()
        {
            var shop = NewShop(19);
            var run = new FormationCampaignRun(shop, 19);
            while (run.HasBlockingChoice) run.Choose(0);
            shop.Preset(new[] { new ShopTrialModel.Piece { Id = FormationCampaignRules.Find("WIS").CardId, Star = 2 } },
                Array.Empty<string>(), 3, 0, 4);
            var piece = shop.Bench.Single();
            shop.SetLineup(new[] { piece.Id }, new[] { piece.Instance });

            var model = new FormationBattleModel(19);
            model.BindCampaign(run);
            model.ApplyRoster(new[] { new FormationRosterEntry { Instance = piece.Instance, ArtId = "WISADEL_APRIL", Star = 2, Spawn = new Vector2(9, 3) } }, 3);
            model.Defenders.RemoveRange(1, model.Defenders.Count - 1);
            var guard = model.Defenders.Single();
            guard.Position = new Vector2(16, 3);
            guard.Range = 1f;
            guard.MaxHealth = guard.Health = 50000;
            guard.Attack = 1;

            model.StartBattle();
            var unit = model.Units.Single();
            unit.Position = new Vector2(13, 3); // distance 3.0 <= WIS range 4.0, but > guard range 1.0
            for (int step = 0; step < 200 && unit.DamageDone <= 0; step++)
            {
                model.Advance(.025f);
                if (unit.DamageDone > 0)
                    Assert.That(Vector2.Distance(unit.Position, guard.Position), Is.LessThanOrEqualTo(guard.Range + .05f));
            }
            Assert.That(unit.DamageDone, Is.GreaterThan(0));
            Assert.That(Vector2.Distance(unit.Position, guard.Position), Is.LessThanOrEqualTo(guard.Range + .05f));
        }

        [Test]
        public void VerticalTargetDoesNotFlipDefenderFacingRightward()
        {
            var model = new FormationBattleModel(17);
            var guard = model.Defenders[0];
            guard.Facing = Vector2.left;
            var face = typeof(FormationBattleModel).GetMethod("Face", BindingFlags.Static | BindingFlags.NonPublic);
            face.Invoke(null, new object[] { guard, guard.Position + Vector2.up * 2f });
            Assert.That(guard.Facing.x, Is.LessThan(-.01f));
        }

        [Test]
        public void SkipToResolutionFinishesRunningBattleDeterministically()
        {
            var model = new FormationBattleModel(17);
            foreach (var guard in model.Defenders) guard.MaxHealth = guard.Health = 100000;
            Assert.That(model.StartBattle(), Is.True);
            model.Advance(20.05f);
            Assert.That(model.Clock, Is.GreaterThanOrEqualTo(20.0));
            Assert.That(model.Phase, Is.EqualTo(FormationPhase.Fighting));
            Assert.That(model.SkipToResolution(), Is.True);
            Assert.That(model.Phase, Is.EqualTo(FormationPhase.Won).Or.EqualTo(FormationPhase.Lost));
        }

        [Test]
        public void LiveBalanceSignificantlyIncreasesAllySurvivabilityInLateGame()
        {
            var previous = FormationBalanceV09.Active;
            FormationBalanceV09.Select(FormationBalanceV09.Variant.B);
            try
            {
                var wis = FormationCampaignRules.Find("WIS");
                var baseHealthMethod = typeof(FormationCampaignRules).GetMethod("BaseHealthAtStar",
                    BindingFlags.Static | BindingFlags.NonPublic);
                float twoStarWis = (float)baseHealthMethod.Invoke(null, new object[] { wis, 2, 3 });
                float twoStarM20 = (float)baseHealthMethod.Invoke(null, new object[] { FormationCampaignRules.Find("M20"), 2, 3 });
                Assert.That(twoStarWis, Is.GreaterThanOrEqualTo(5000f));
                Assert.That(twoStarM20, Is.GreaterThanOrEqualTo(6000f));
            }
            finally
            {
                FormationBalanceV09.Select(previous);
            }
        }

        [Test]
        public void DuplicateAdvancedEquipmentStacksBaseStatsAndCanBeWornThreeTimes()
        {
            var shop = NewShop(23);
            var run = new FormationCampaignRun(shop, 23);
            while (run.HasBlockingChoice) run.Choose(0);
            shop.Preset(new[] { new ShopTrialModel.Piece { Id = FormationCampaignRules.Find("M17").CardId, Star = 1 } },
                Array.Empty<string>(), 3, 0, 4);
            var piece = shop.Bench.Single();
            shop.SetLineup(new[] { piece.Id }, new[] { piece.Instance });

            Assert.That(run.Equip(run.AddItem("AA").Instance, piece.Instance).Success, Is.True);
            Assert.That(run.Equip(run.AddItem("AA").Instance, piece.Instance).Success, Is.True);
            Assert.That(run.Equip(run.AddItem("AA").Instance, piece.Instance).Success, Is.True);
            Assert.That(run.Equipment(piece.Instance).Count(item => item.Key == "AA"), Is.EqualTo(3));

            var model = new FormationBattleModel(23);
            model.BindCampaign(run);
            model.ApplyRoster(new[] { new FormationRosterEntry { Instance = piece.Instance, ArtId = "M17", Star = 1, Spawn = new Vector2(5, 3) } }, 3);
            var unit = model.Units.Single();
            float baseAtk = FormationCampaignRules.Find("M17").Attack;
            Assert.That(unit.Attack, Is.EqualTo(baseAtk * (1 + .36f * 3)).Within(.1f));
        }

        [Test]
        public void LineupGuideShopRecommendationHidesOnceTargetStarReached()
        {
            var assembly = typeof(FormationCampaignRun).Assembly;
            var libraryType = assembly.GetType("YesterdayConvoy.FormationLineupGuideLibrary", true);
            var library = Activator.CreateInstance(libraryType, AnyInstance, null,
                new object[] { (Func<string>)(() => null), (Action<string>)(_ => { }) }, null);

            Assert.That((bool)libraryType.GetMethod("Select", AnyInstance).Invoke(library, new object[] { "snow-control" }), Is.True);
            var guide = libraryType.GetMethod("Find", AnyInstance).Invoke(library, new object[] { "snow-control" });
            var guideType = guide.GetType();
            var finalCards = (string[])guideType.GetField("FinalCards", AnyInstance).GetValue(guide);
            string carryId = finalCards[0];
            string carryCard = FormationCampaignRules.Find(carryId).CardId;
            int targetStar = (int)guideType.GetMethod("RecommendedStars", AnyInstance).Invoke(guide, new object[] { carryId, true });
            var shopRec = libraryType.GetMethod("ShopRecommendation", AnyInstance);

            var underStar = new List<ShopTrialModel.Piece> { new ShopTrialModel.Piece { Id = carryCard, Star = Math.Max(1, targetStar - 1) } };
            if (targetStar > 1)
                Assert.That((int)shopRec.Invoke(library, new object[] { carryCard, underStar }), Is.EqualTo(2));

            var atStar = new List<ShopTrialModel.Piece> { new ShopTrialModel.Piece { Id = carryCard, Star = targetStar } };
            Assert.That((int)shopRec.Invoke(library, new object[] { carryCard, atStar }), Is.Zero);

            var aboveStar = new List<ShopTrialModel.Piece> { new ShopTrialModel.Piece { Id = carryCard, Star = targetStar + 1 } };
            Assert.That((int)shopRec.Invoke(library, new object[] { carryCard, aboveStar }), Is.Zero);
        }

        [Test]
        public void EarlyEconomyAndRewardOrbsFollowCurrencyWarsPacing()
        {
            var session = new FormationShopSession(17, fullCampaign: true);
            var run = session.Run;
            CompleteOpeningDelivery(session);
            while (run.HasBlockingChoice) run.Choose(0);
            Assert.That(session.Shop.Gold, Is.InRange(8, 24)); // 8 base + at most 16 from P04

            var first = run.SettleBattle(true, 1, 3, 0, false);
            Assert.That(first.Base, Is.EqualTo(4));
            Assert.That(run.PendingBalls.Count(drop => drop.Component == null), Is.EqualTo(2));

            run.AdvanceNode();
            var second = run.SettleBattle(true, 1, 4, 0, false);
            Assert.That(second.Base, Is.EqualTo(5));
            Assert.That(run.PendingBalls.Count(drop => drop.Node == "1-2" && drop.Component == null), Is.EqualTo(3));
        }
    }
}
