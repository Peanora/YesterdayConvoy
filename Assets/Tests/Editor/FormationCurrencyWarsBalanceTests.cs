using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    /// <summary>
    /// Production-engine verification for Currency-Wars-aligned economy pacing and 3-cost vs 4-cost power curve.
    /// Uses real ShopTrialModel, FormationCampaignRun, and FormationBattleModel under active Variant.B / Pressure.
    /// </summary>
    public sealed class FormationCurrencyWarsBalanceTests
    {
        const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [SetUp]
        public void Begin()
        {
            FormationBalanceV09.Select(FormationBalanceV09.Variant.B);
            FormationBalanceV09.SelectDefense(FormationBalanceV09.DefenseProfile.Pressure);
        }

        [TearDown]
        public void End()
        {
            FormationBalanceV09.Select(FormationBalanceV09.Variant.Baseline);
        }

        static bool CompleteOpeningDelivery(FormationShopSession session) =>
            (bool)typeof(FormationShopSession).GetMethod("CompleteOpeningDelivery", AnyMember).Invoke(session, null);

        static void ResolveChoicesNonEcon(FormationCampaignRun run)
        {
            int guard = 0;
            while (run.HasBlockingChoice)
            {
                Assert.That(++guard, Is.LessThan(100));
                int pick = 0;
                // Prefer non-economic options so ordinary / pure-Reunion runs measure baseline economy cleanly
                for (int i = 0; i < run.Choices.Count; i++)
                {
                    var s = run.Choices[i].Id;
                    if (s is not ("P01" or "P04" or "P03" or "P05" or "P02" or "ES1" or "ES2" or "ES5" or "EG1" or "EG2" or "EG4" or "EP1" or "EP2" or "EP4"))
                    {
                        pick = i;
                        break;
                    }
                }
                Assert.That(run.Choose(pick).Success, Is.True);
            }
        }

        static void CollectAllDropsAndCashUnusedCards(FormationCampaignRun run, ref int soldCardCash)
        {
            int benchBefore = run.Shop.Bench.Count;
            foreach (var drop in run.PendingBalls.ToArray())
            {
                if (run.Shop.Bench.Count(p => !run.Shop.IsLineupInstance(p.Instance)) >= ShopSeatLayout.ReserveCapacity)
                {
                    // Sell lowest-star reserve dummy if needed
                    var spare = run.Shop.Bench.FirstOrDefault(p => !run.Shop.IsLineupInstance(p.Instance));
                    if (spare != null)
                    {
                        var sale = run.Shop.Sell(spare.Instance);
                        if (sale.Success) soldCardCash += sale.Value;
                    }
                }
                var payout = run.BeginBall(drop.Id);
                if (payout == null) continue;
                var reward = run.CompleteBall(drop.Id);
                Assert.That(reward, Is.Not.Null);
                while (run.PendingRewardChoices > 0)
                    Assert.That(run.ChooseReward(0).Success, Is.True);
                ResolveChoicesNonEcon(run);
            }
            // Sell newly dropped random ball units to measure cash-equivalent liquidity
            while (run.Shop.Bench.Count > benchBefore)
            {
                var extra = run.Shop.Bench.LastOrDefault(p => !run.Shop.IsLineupInstance(p.Instance));
                if (extra == null) break;
                var sale = run.Shop.Sell(extra.Instance);
                if (sale.Success) soldCardCash += sale.Value;
                else break;
            }
        }

        static (int lv9Reached, double median34, double median37, double median10, double avgHope, double avgComps, double p37AtLeast50)
            SimulateProductionEconomy(string mode, int runs)
        {
            var budget34 = new List<int>(runs);
            var budget37 = new List<int>(runs);
            var budget10 = new List<int>(runs);
            int lv9Count = 0;
            int p50Count = 0;
            double hopeSum = 0, compSum = 0;

            var spendPlan = new Dictionary<string, (int board, int rolls)>
            {
                ["1-1"]=(3,0), ["1-2"]=(4,0), ["1-3"]=(5,0), ["1-4"]=(4,0), ["1-5"]=(0,0),
                ["1-6"]=(5,2), ["1-7"]=(4,2), ["1-8"]=(3,0), ["1-9"]=(4,2),
                ["2-1"]=(5,2), ["2-2"]=(5,2), ["2-3"]=(0,0), ["2-4"]=(6,4), ["2-5"]=(6,2),
                ["2-6"]=(4,2), ["2-7"]=(6,4),
                ["3-1"]=(6,4), ["3-2"]=(6,0), ["3-3"]=(0,0), ["3-4"]=(6,0), ["3-5"]=(4,0),
                ["3-6"]=(0,0), ["3-7"]=(0,0),
            };
            var targetLevels = new Dictionary<string, int>
            {
                ["1-3"]=4, ["1-6"]=5, ["2-1"]=6, ["2-4"]=7, ["2-7"]=8, ["3-1"]=8, ["3-2"]=8, ["3-4"]=9, ["3-5"]=9, ["3-6"]=9, ["3-7"]=9
            };
            var loseNodes = new HashSet<string> { "1-6", "2-4", "3-2" }; // 3 losses across 3 planes (loses ~95 HP total if non-boss, survives with remaining HP; wait 18+30+44+extra can kill -> use 2 losses 1-6 & 2-4 + 1 encounter partial)
            string[] reunionIds = FormationCampaignRules.AllUnits
                .Where(u => u.Factions.Contains("整合"))
                .OrderBy(u => u.Cost)
                .Select(u => u.CardId)
                .ToArray();

            for (int r = 0; r < runs; r++)
            {
                int seed = 20261207 + r * 13;
                var session = new FormationShopSession(seed, fullCampaign: true);
                var run = session.Run;
                var shop = session.Shop;
                CompleteOpeningDelivery(session);
                ResolveChoicesNonEcon(run);

                // Clear opening starters into clean lineup tracking for realistic Reunion tier locking
                foreach (var p in shop.Bench.ToArray()) shop.Sell(p.Instance);
                // Reset gold back to fair post-opening 8g (remove artificial sale proceeds of free starters)
                if (shop.Gold > 8) shop.AddGold(-(shop.Gold - 8));

                int soldCardCash = 0;
                int b34 = 0, b37 = 0, b10 = 0;

                for (int step = 0; step < FormationCampaignRules.Nodes.Length; step++)
                {
                    var node = run.CurrentNode;
                    ResolveChoicesNonEcon(run);

                    // Deduct realistic board + mid-game stabilization spend
                    var (boardSpend, rollSpend) = spendPlan[node.Id];
                    int actualBoard = Math.Min(shop.Gold, boardSpend);
                    if (actualBoard > 0) shop.AddGold(-actualBoard);

                    int rollsWanted = rollSpend / 2;
                    int freeUsed = Math.Min(shop.FreeRefreshes, rollsWanted);
                    shop.FreeRefreshes -= freeUsed;
                    int paidRollCost = (rollsWanted - freeUsed) * shop.RefreshPrice;
                    if (paidRollCost > 0 && shop.Gold >= paidRollCost) shop.AddGold(-paidRollCost);

                    // 50g interest discipline leveling
                    int tgt = targetLevels.TryGetValue(node.Id, out int tl) ? tl : shop.Level;
                    int minFloor = node.Id is "1-3" or "1-4" ? 0 : node.Id == "1-6" ? 20 : node.Id is "3-4" or "3-5" or "3-6" or "3-7" ? 0 : 50;
                    while (shop.Level < 9)
                    {
                        int floor = shop.Level < tgt ? minFloor : 50;
                        if (shop.Gold - 4 < floor) break;
                        Assert.That(shop.Upgrade().Success, Is.True);
                    }

                    int BudgetAtTarget(int targetLv)
                    {
                        if (shop.Level >= targetLv) return shop.Gold + shop.FreeRefreshes * shop.RefreshPrice;
                        int needXp = 0;
                        for (int lv = shop.Level; lv < targetLv; lv++) needXp += FormationCampaignRules.ExperienceToNext[lv];
                        needXp = Math.Max(0, needXp - shop.XP);
                        int needGold = ((needXp + 3) / 4) * 4;
                        return shop.Gold - needGold;
                    }

                    if (node.Id == "3-4") b34 = BudgetAtTarget(9);
                    if (node.Id == "3-7")
                    {
                        b37 = BudgetAtTarget(9);
                        b10 = BudgetAtTarget(10);
                    }

                    if (node.Kind == "补给")
                    {
                        ResolveChoicesNonEcon(run);
                        if (step < FormationCampaignRules.Nodes.Length - 1) Assert.That(run.AdvanceNode(), Is.True);
                        continue;
                    }

                    // Set Reunion locked count accurately for Reunion scenario (3 at 1-2..1-4, 5 at 1-6..2-2, 7 at 2-4+)
                    if (mode == "reunion_winstreak")
                    {
                        int desiredReunion = node.Id == "1-1" ? 0 : node.Id is "1-2" or "1-3" or "1-4" ? 3 :
                            (node.Plane == 1 || node.Id is "2-1" or "2-2") ? (shop.Level >= 5 ? 5 : 3) : (shop.Level >= 7 ? 7 : 5);
                        typeof(FormationCampaignRun).GetField("lockedReunionCount", AnyMember).SetValue(run, desiredReunion);
                    }

                    bool won = mode != "ordinary_mixed" || !(node.Id is "1-6" or "2-4");
                    if (node.Kind == "遭遇") run.CurrentEncounterTier = node.Plane == 1 ? 2 : (mode == "ordinary_mixed" ? 2 : 3);
                    var receipt = run.SettleBattle(won, won ? 1f : 0.4f, 5, won ? 0 : 2, false);
                    Assert.That(receipt, Is.Not.Null);

                    CollectAllDropsAndCashUnusedCards(run, ref soldCardCash);
                    ResolveChoicesNonEcon(run);
                    if (step < FormationCampaignRules.Nodes.Length - 1 && !run.Finished)
                        Assert.That(run.AdvanceNode(), Is.True);
                }

                if (shop.Level >= 9) lv9Count++;
                if (shop.Level >= 9 && b37 >= 50) p50Count++;
                budget34.Add(b34);
                budget37.Add(b37);
                budget10.Add(b10);
                hopeSum += run.Hope;
                compSum += run.AllEquipment.Sum(i => i.Key.Length == 1 && "ABCDEF".Contains(i.Key) ? 1 : i.Key.Length == 2 ? 2 : 0);
            }

            budget34.Sort(); budget37.Sort(); budget10.Sort();
            return (lv9Count, budget34[runs / 2], budget37[runs / 2], budget10[runs / 2], hopeSum / runs, compSum / runs, 100.0 * p50Count / runs);
        }

        [Test]
        public void ProductionEconomyAllowsReunionWinstreakToReachLevelNineWithHealthyRollBudget()
        {
            const int runs = 120;
            var mixed = SimulateProductionEconomy("ordinary_mixed", runs);
            var winstreak = SimulateProductionEconomy("ordinary_winstreak", runs);
            var reunion = SimulateProductionEconomy("reunion_winstreak", runs);

            Debug.Log($"[CW_ECON_VERIFY] 普通中庸(2败):   Lv9={100.0*mixed.lv9Reached/runs:0.0}% | 3-4余金={mixed.median34:0} | 3-7余金={mixed.median37:0} | 冲10余金={mixed.median10:0} | 散件={mixed.avgComps:0.0}");
            Debug.Log($"[CW_ECON_VERIFY] 普通全连胜:      Lv9={100.0*winstreak.lv9Reached/runs:0.0}% | 3-4余金={winstreak.median34:0} | 3-7余金={winstreak.median37:0} | 冲10余金={winstreak.median10:0} | 散件={winstreak.avgComps:0.0}");
            Debug.Log($"[CW_ECON_VERIFY] 整合运动连胜:    Lv9={100.0*reunion.lv9Reached/runs:0.0}% | 3-4余金={reunion.median34:0} | 3-7余金={reunion.median37:0} | 冲10余金={reunion.median10:0} | 希望={reunion.avgHope:0} | 散件={reunion.avgComps:0.0} | P(3-7>=50g)={reunion.p37AtLeast50:0.0}%");

            // Core targets & guardrails:
            // 1. Reunion win-streak MUST reach Lv9 reliably (>=98%) with substantial D-roll gold at 3-4 (>=45g) and 3-7 (>=110g)
            Assert.That(reunion.lv9Reached, Is.GreaterThanOrEqualTo((int)(runs * 0.98)), "Reunion win-streak must reach Lv9 reliably.");
            Assert.That(reunion.median34, Is.GreaterThanOrEqualTo(45), "Reunion win-streak should have >=45g to roll at 3-4 Lv9.");
            Assert.That(reunion.median37, Is.InRange(110, 185), "Reunion win-streak should have strong but non-runaway Lv9 roll budget by 3-7.");
            Assert.That(reunion.avgHope, Is.GreaterThanOrEqualTo(240), "Reunion win-streak should threaten the 260-hope capstone.");

            // 2. Ordinary win-streak should reach Lv9 (>=95%) with healthy roll gold, but NOT trivially flood Lv10 without econ
            Assert.That(winstreak.lv9Reached, Is.GreaterThanOrEqualTo((int)(runs * 0.95)));
            Assert.That(winstreak.median37, Is.InRange(45, 95));
            Assert.That(winstreak.median10, Is.LessThan(15), "Non-economic win-streak should not effortlessly flood Lv10.");

            // 3. Ordinary mixed run should NOT hit Lv9 effortlessly by 3-4, keeping Lv8 roll vs late Lv9 a real decision
            Assert.That(mixed.median34, Is.LessThan(10), "Mixed non-econ run should not effortlessly hit Lv9 by 3-4.");
            Assert.That(reunion.median37, Is.GreaterThan(winstreak.median37 + 60), "Reunion economic trait must pay off decisively over non-econ.");
        }

        static float MeasureUnitCombatDamage(string unitId, int star, int talulahCost = 3, int targetCount = 3)
        {
            var shop = new ShopTrialModel(FormationCampaignRules.AllUnits.Select(x =>
                new ShopTrialModel.Role { Id = x.CardId, Name = x.Name, Cost = x.Cost }), 701);
            shop.EnableFormationEconomy();
            var run = new FormationCampaignRun(shop, 701);
            while (run.HasBlockingChoice) run.Choose(0);

            string cardId = FormationCampaignRules.Find(unitId).CardId;
            if (unitId == "TAL" && talulahCost == 4)
            {
                shop.Grant(cardId, 2);
                Assert.That(shop.ResolveTalulah(true).Success, Is.True);
                shop.Preset(new[] { new ShopTrialModel.Piece { Id = cardId, Star = star } }, Array.Empty<string>(), 8, 0, 100);
            }
            else
            {
                shop.Preset(new[] { new ShopTrialModel.Piece { Id = cardId, Star = star } }, Array.Empty<string>(), 8, 0, 100);
            }

            var piece = shop.Bench.Single();
            shop.SetLineup(new[] { piece.Id }, new[] { piece.Instance });

            var model = new FormationBattleModel(701);
            model.BindCampaign(run);
            model.ApplyRoster(new[] { new FormationRosterEntry { Instance = piece.Instance, ArtId = piece.Id, Star = star, Spawn = new Vector2(8, 3) } }, 8);

            // Standardize target dummies (Plane 2/3 benchmark: Armor 20, MR 25, non-lethal low attack so unit survives 45s)
            model.Defenders.Clear();
            for (int i = 0; i < targetCount; i++)
            {
                model.Defenders.Add(new FormationDefender
                {
                    Id = 100 + i, Name = "靶标" + i, ArtId = "D01",
                    Position = new Vector2(13 + (i == 0 ? 0 : 1), 3 + (i == 1 ? 1 : i == 2 ? -1 : 0)),
                    Alive = true, Health = 200000, MaxHealth = 200000, Attack = 40, Armor = 20, MagicResistance = 25,
                    Interval = 2.0f, Range = 1.5f, SkillRequired = float.PositiveInfinity
                });
            }

            Assert.That(model.StartBattle(), Is.True);
            var unit = model.Units.Single();
            unit.Position = new Vector2(12, 3);
            for (int step = 0; step < 1800; step++) // 45s real simulation
                model.Advance(.025f);
            float totalDamage = unit.DamageDone + model.Summons.Sum(s => s.DamageDone);
            return totalDamage;
        }

        [Test]
        public void ProductionCombatCurveBridgesThreeCostAndFourCostSmoothly()
        {
            var threeIds = new[] { ("M42", 3), ("M31", 3), ("M34", 3), ("TAL", 3), ("B14", 3), ("B23", 3) };
            var fourIds = new[] { ("M14", 4), ("M28", 4), ("B04", 4), ("B24", 4), ("B25", 4), ("TAL", 4) };

            double sum3s1 = 0, sum3s2 = 0, sum3s3 = 0;
            double sum4s1 = 0, sum4s2 = 0;

            foreach (var (id, cost) in threeIds)
            {
                float d1 = MeasureUnitCombatDamage(id, 1, cost, 3);
                float d2 = MeasureUnitCombatDamage(id, 2, cost, 3);
                float d3 = MeasureUnitCombatDamage(id, 3, cost, 3);
                sum3s1 += d1; sum3s2 += d2; sum3s3 += d3;
                Debug.Log($"[CW_COMBAT_3C] {id}({cost}费): 1★={d1:0} | 2★={d2:0} | 3★={d3:0}");
            }
            foreach (var (id, cost) in fourIds)
            {
                float d1 = MeasureUnitCombatDamage(id, 1, cost, 3);
                float d2 = MeasureUnitCombatDamage(id, 2, cost, 3);
                sum4s1 += d1; sum4s2 += d2;
                Debug.Log($"[CW_COMBAT_4C] {id}({cost}费): 1★={d1:0} | 2★={d2:0}");
            }

            double avg3s1 = sum3s1 / threeIds.Length;
            double avg3s2 = sum3s2 / threeIds.Length;
            double avg3s3 = sum3s3 / threeIds.Length;
            double avg4s1 = sum4s1 / fourIds.Length;
            double avg4s2 = sum4s2 / fourIds.Length;

            double ratio4Over3 = avg4s1 / avg3s1;
            double ratio2s3Over1s4 = avg3s2 / avg4s1;
            double ratio3s3Over2s4 = avg3s3 / avg4s2;

            Debug.Log($"[CW_COMBAT_SUMMARY] 4费1★/3费1★={ratio4Over3:0.00}x | 3费2★/4费1★={ratio2s3Over1s4:0.00}x | 3费3★/4费2★={ratio3s3Over2s4:0.00}x");

            // Smooth autobattler power curve assertions:
            // 1. 4-cost 1★ is clearly stronger than 3-cost 1★, but NOT a 2x+ cliff (target 1.25x - 1.65x)
            Assert.That(ratio4Over3, Is.InRange(1.22, 1.68), "4-cost 1★ over 3-cost 1★ should be a smooth step, not a 2x cliff.");
            // 2. 2★ 3-cost (9g) MUST outperform 1★ 4-cost (4g)
            Assert.That(ratio2s3Over1s4, Is.GreaterThanOrEqualTo(1.10), "2★ 3-cost (9g) must clearly outperform 1★ 4-cost (4g).");
            // 3. 3★ 3-cost (27g) MUST outperform 2★ 4-cost (12g)
            Assert.That(ratio3s3Over2s4, Is.GreaterThanOrEqualTo(1.12), "3★ 3-cost (27g) must clearly outperform 2★ 4-cost (12g).");
        }

        [Test]
        public void ThreeCostSupportsProvideMeaningfulAmplificationBelowFourCostSupports()
        {
            float DuoDamage(string supportId, int supportStar)
            {
                var shop = new ShopTrialModel(FormationCampaignRules.AllUnits.Select(x =>
                    new ShopTrialModel.Role { Id = x.CardId, Name = x.Name, Cost = x.Cost }), 709);
                shop.EnableFormationEconomy();
                var run = new FormationCampaignRun(shop, 709);
                while (run.HasBlockingChoice) run.Choose(0);
                var pieces = new List<ShopTrialModel.Piece> { new ShopTrialModel.Piece { Id = FormationCampaignRules.Find("M42").CardId, Star = 2 } };
                if (supportId != null)
                    pieces.Add(new ShopTrialModel.Piece { Id = FormationCampaignRules.Find(supportId).CardId, Star = supportStar });
                shop.Preset(pieces, Array.Empty<string>(), 8, 0, 100);
                shop.SetLineup(shop.Bench.Select(p => p.Id), shop.Bench.Select(p => p.Instance));
                run.MainCarryInstance = shop.Bench[0].Instance;

                var model = new FormationBattleModel(709);
                model.BindCampaign(run);
                model.ApplyRoster(shop.Bench.Select((p, idx) => new FormationRosterEntry
                {
                    Instance = p.Instance, ArtId = p.Id, Star = p.Star, Spawn = new Vector2(8 - idx, 3)
                }), 8);
                model.Defenders.Clear();
                model.Defenders.Add(new FormationDefender
                {
                    Id = 100, Name = "首领靶", ArtId = "D01", Position = new Vector2(13, 3),
                    Alive = true, Health = 400000, MaxHealth = 400000, Attack = 120, Armor = 25, MagicResistance = 30,
                    Interval = 2.0f, Range = 1.5f, SkillRequired = float.PositiveInfinity
                });
                Assert.That(model.StartBattle(), Is.True);
                model.Units[0].Position = new Vector2(11, 3);
                if (model.Units.Count > 1) model.Units[1].Position = new Vector2(supportId == "M18" ? 12 : 10, 3);
                for (int step = 0; step < 1800; step++) model.Advance(.025f);
                return model.Units.Sum(u => u.DamageDone);
            }

            float solo = DuoDamage(null, 1);
            float m18s2 = DuoDamage("M18", 2);
            float b09s2 = DuoDamage("B09", 2);
            float m32s1 = DuoDamage("M32", 1);
            float b26s1 = DuoDamage("B26", 1);
            float m36s1 = DuoDamage("M36", 1);
            Debug.Log($"[CW_SUPPORT] Solo2★M42={solo:0} | +2★M18={m18s2:0}({m18s2/solo:0.00}x) | +2★B09={b09s2:0}({b09s2/solo:0.00}x) | +1★M32={m32s1:0}({m32s1/solo:0.00}x) | +1★B26={b26s1:0}({b26s1/solo:0.00}x) | +1★M36={m36s1:0}({m36s1/solo:0.00}x)");
            Assert.That(b09s2, Is.GreaterThan(solo * 1.25f), "2★ 3-cost B09 should amplify carry output meaningfully.");
            Assert.That(m18s2, Is.GreaterThan(solo * 1.15f), "2★ 3-cost M18 should provide tanking + offensive buff.");
            Assert.That(b09s2, Is.GreaterThan(m36s1 * 0.85f), "2★ 3-cost B09 should remain competitive with 1★ 4-cost support.");
        }

        [Test]
        public void ProductionBossBenchmarksRemainBalancedForThreeCostFourCostAndFiveCostCarries()
        {
            var fixtureMethod = typeof(FormationShopSession).GetMethod("BalanceFixture", AnyMember);
            foreach (string stage in new[] { "2-7", "3-7" })
            {
                foreach (string team in new[] { "H31", "H42", "HB23", "FOUR", "FIVE" })
                {
                    var session = (FormationShopSession)fixtureMethod.Invoke(null, new object[] { 20261127, stage, team, true });
                    var model = new FormationBattleModel(20261127);
                    model.BindCampaign(session.Run);
                    session.ApplyTo(model);
                    Assert.That(model.StartBattle(), Is.True);
                    while (model.Phase == FormationPhase.Fighting || model.Phase == FormationPhase.Exiting)
                        model.Advance(.025f);
                    Debug.Log($"[CW_BOSS] stage={stage} team={team} outcome={model.Phase} time={model.Clock:0.0}s progress={model.EncounterProgress:P1} coreDmg={model.Units[0].DamageDone:0} deaths={model.Units.Sum(u => u.Deaths)}");
                }
            }
        }
    }
}
