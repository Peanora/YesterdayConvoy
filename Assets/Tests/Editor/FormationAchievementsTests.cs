using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationAchievementsTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const int Seed = 20261204;
        static readonly Assembly Runtime = typeof(FormationCampaignRun).Assembly;
        static readonly Type CatalogType = Runtime.GetType("YesterdayConvoy.FormationAchievements", true);
        static readonly Type ArchiveType = Runtime.GetType("YesterdayConvoy.FormationAchievementArchive", true);
        static readonly Type AchievementIdType = Runtime.GetType("YesterdayConvoy.FormationAchievementId", true);

        [Test]
        public void CatalogContainsFiftyFourDistinctAchievementsAndPreservesLegacyIds()
        {
            var entries = ((IEnumerable)CatalogType.GetProperty("All", Static).GetValue(null)).Cast<object>().ToArray();
            var removed = new[] { "Foresight", "Miracle", "PopulationGear" }
                .Select(name => Convert.ToInt32(Enum.Parse(AchievementIdType, name))).ToHashSet();
            var expectedIds = Enumerable.Range(1, 54).Where(id => !removed.Contains(id)).ToArray();
            Assert.That(entries, Has.Length.EqualTo(expectedIds.Length));
            Assert.That(entries.Select(item => Convert.ToInt32(State<object>(item, "Id"))).OrderBy(id => id),
                Is.EqualTo(expectedIds));
            Assert.That(entries.Select(item => State<string>(item, "Title")).Distinct().Count(), Is.EqualTo(expectedIds.Length));
            Assert.That(entries.All(item => !string.IsNullOrWhiteSpace(State<string>(item, "Requirement"))), Is.True);
            Assert.That(entries.Select(item => State<string>(item, "Category")).Distinct(),
                Does.Contain("征程").And.Contain("运营").And.Contain("阵容").And.Contain("招牌打法").And.Contain("挑战"));
            var legacyIds = new[]
            {
                "FirstWin", "FirstPlaneBoss", "CampaignClear", "PerfectClear", "FullInterest", "WinningStreak",
                "EightSeats", "SpendAfterSaving", "LastPurchase", "OneCostStar", "ThreeTraits", "BadgeTier",
                "RosterPivot", "CraftedGear", "GearTransfer", "Foresight", "Miracle", "Talulah", "FiveCostStar",
                "AllPlaneBosses", "DifficultyTen", "DifficultyTwenty"
            };
            for (int index = 0; index < legacyIds.Length; index++)
                Assert.That(Convert.ToInt32(Enum.Parse(AchievementIdType, legacyIds[index])), Is.EqualTo(index + 1), legacyIds[index]);
        }

        [Test]
        public void VersionOneArchiveKeepsDatesAndDifficultyAndStartsNewProgressEmpty()
        {
            const long firstWinTime = 638818132800000000L;
            const string originalArchive = "{\"Records\":[{\"id\":1,\"difficulty\":3,\"awardedUtcTicks\":638818132800000000},"
                + "{\"id\":22,\"difficulty\":20,\"awardedUtcTicks\":0}]}";
            var loaded = NewArchive(originalArchive);
            var persisted = NewArchive((string)Call(loaded, "Serialize"));

            Assert.That(State<int>(persisted, "Count"), Is.EqualTo(2));
            var firstWin = ReadRecord(persisted, "FirstWin");
            Assert.That(firstWin, Is.Not.Null);
            Assert.That(State<long>(firstWin, "AwardedUtcTicks"), Is.EqualTo(firstWinTime));
            Assert.That(State<int>(firstWin, "Difficulty"), Is.EqualTo(3));
            Assert.That(State<bool>(firstWin, "Historical"), Is.False);

            var highestDifficulty = ReadRecord(persisted, "DifficultyTwenty");
            Assert.That(highestDifficulty, Is.Not.Null);
            Assert.That(State<int>(highestDifficulty, "Difficulty"), Is.EqualTo(20));
            Assert.That(State<bool>(highestDifficulty, "Historical"), Is.True);

            foreach (string id in new[] { "MapBossWins", "PreplanBossWins", "AdvancedGearCollection" })
            {
                Assert.That(ReadRecord(persisted, id), Is.Null, id);
                Assert.That(Progress(persisted, id), Is.Zero, id);
            }
        }

        [Test]
        public void HistoryBackfillUsesTheEarliestQualifyingDifficultyAndDoesNotInventOtherProgress()
        {
            var progress = new FormationDifficultyProgress();
            var archive = NewArchive();
            for (int difficulty = 1; difficulty <= 20; difficulty++)
            {
                int health = difficulty is 2 or 20 ? 100 : 87;
                Call(progress, "Finish", difficulty, true, health, FormationDifficulty.Roll(difficulty, Seed));
            }

            Call(archive, "Backfill", progress);
            Call(archive, "Backfill", progress);
            var loaded = NewArchive((string)Call(archive, "Serialize"));
            Assert.That(State<int>(loaded, "Count"), Is.EqualTo(4));
            foreach (var (achievement, difficulty) in new[]
            {
                ("CampaignClear", 1), ("PerfectClear", 2), ("DifficultyTen", 10), ("DifficultyTwenty", 20)
            })
            {
                var record = ReadRecord(loaded, achievement);
                Assert.That(record, Is.Not.Null, achievement);
                Assert.That(State<int>(record, "Difficulty"), Is.EqualTo(difficulty), achievement);
                Assert.That(State<bool>(record, "Historical"), Is.True, achievement);
            }
            Assert.That(ReadRecord(loaded, "FirstWin"), Is.Null);
            Assert.That(ReadRecord(loaded, "FirstPlaneBoss"), Is.Null);
            Assert.That(ReadRecord(loaded, "AllPlaneBosses"), Is.Null);
        }

        [Test]
        public void RewardBattlesAndSupplyDoNotAdvanceOrBreakSixScoredWins()
        {
            var previous = FormationShopSession.Current;
            try
            {
                var (session, archive) = StartFormalChallenge();
                var run = session.Run;
                while (run.CurrentNode.Id != "2-1")
                {
                    ResolveChoices(run);
                    if (!run.NodeSettled)
                    {
                        bool reward = run.CurrentNode.Kind == "奖励";
                        var receipt = Settle(session, won: !reward);
                        Assert.That(receipt, Is.Not.Null, run.CurrentNode.Id);
                        Assert.That(session.SettleBattle(!reward, 1, 4, 0, false), Is.Null,
                            "A repeated callback for the same node cannot count twice.");
                        if (run.CurrentNode.Id == "1-1")
                            Assert.That(State<int>(archive, "Count"), Is.Zero);
                    }
                    Assert.That(run.AdvanceNode(), Is.True, run.CurrentNode.Id);
                }
                Assert.That(session.Shop.WinStreak, Is.EqualTo(5));
                Assert.That(ReadRecord(archive, "WinningStreak"), Is.Null);
                Assert.That(ReadRecord(archive, "FirstPlaneBoss"), Is.Not.Null);

                ResolveChoices(run);
                Assert.That(Settle(session, won: true), Is.Not.Null);
                Assert.That(session.Shop.WinStreak, Is.EqualTo(6));
                var sixthWin = ReadRecord(archive, "WinningStreak");
                Assert.That(sixthWin, Is.Not.Null);
                Assert.That(State<int>(sixthWin, "Difficulty"), Is.EqualTo(1));
                Assert.That(State<bool>(sixthWin, "Historical"), Is.False);
                var reloaded = NewArchive((string)Call(archive, "Serialize"));
                Assert.That(ReadRecord(reloaded, "WinningStreak"), Is.Not.Null);
            }
            finally { RestoreSession(previous); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SpendingSavingsRequiresAPaidLevelUpBeforeTheNextScoredBattle(bool buysLevel)
        {
            var previous = FormationShopSession.Current;
            try
            {
                var (session, archive) = StartFormalChallenge();
                var run = session.Run;
                var shop = session.Shop;
                int fullInterestWins = 0;
                while (fullInterestWins < 3)
                {
                    ResolveChoices(run);
                    if (!run.NodeSettled)
                    {
                        bool scored = run.CurrentNode.Kind != "奖励";
                        if (scored) SetGold(shop, shop.InterestCap * shop.InterestDivisor);
                        var receipt = Settle(session, won: true);
                        Assert.That(receipt, Is.Not.Null);
                        if (scored)
                        {
                            Assert.That(receipt.Interest, Is.EqualTo(shop.InterestCap));
                            fullInterestWins++;
                        }
                    }
                    Assert.That(run.AdvanceNode(), Is.True, run.CurrentNode.Id);
                }
                Assert.That(ReadRecord(archive, "FullInterest"), Is.Not.Null);
                Assert.That(ReadRecord(archive, "SpendAfterSaving"), Is.Null);
                Assert.That(run.CurrentNode.Id, Is.EqualTo("1-7"));
                ResolveChoices(run);

                int cap = shop.InterestCap;
                int targetGold = cap * shop.InterestDivisor;
                SetGold(shop, targetGold);
                if (buysLevel)
                {
                    shop.AddExperience(Math.Max(0, shop.NextLevelXP - shop.XP - 4));
                    var experience = session.BuyExperience();
                    Assert.That(experience.Success, Is.True, experience.Message);
                    Assert.That(experience.Value, Is.GreaterThan(0), "The transaction must actually increase the shop level.");
                }
                else
                {
                    // Loss of bankroll by itself is not a qualifying investment.
                    SetGold(shop, targetGold - 4);
                }

                var next = Settle(session, won: true);
                Assert.That(next.Interest, Is.LessThan(cap));
                Assert.That(ReadRecord(archive, "SpendAfterSaving") != null, Is.EqualTo(buysLevel));
            }
            finally { RestoreSession(previous); }
        }

        [TestCase(true, false, true, true)]
        [TestCase(false, false, true, true)]
        [TestCase(true, true, true, true)]
        [TestCase(true, false, false, true)]
        [TestCase(true, false, true, false)]
        public void LockedOfferRequiresCarryOverIntentActualPurchaseDeploymentAndVictory(
            bool lockedBeforeAdvance, bool refreshBeforeBuying, bool deploy, bool win)
        {
            var previous = FormationShopSession.Current;
            try
            {
                var (session, archive) = StartFormalChallenge();
                AdvanceFixtureTo(session, "1-2");
                var oldOffers = session.Shop.Offers.ToArray();
                if (lockedBeforeAdvance) Assert.That(session.SetLocked(true), Is.True);

                AdvanceFixtureTo(session, "1-3");
                if (lockedBeforeAdvance)
                    Assert.That(session.Shop.Offers, Is.EqualTo(oldOffers), "The advance must preserve the reserved offers.");
                else
                    Assert.That(session.SetLocked(true), Is.True, "A lock on this node cannot count as a carried offer.");

                SetGold(session.Shop, 100);
                if (refreshBeforeBuying)
                {
                    Assert.That(session.SetLocked(false), Is.True);
                    Assert.That(session.Refresh().Success, Is.True);
                }
                int slot = Array.FindIndex(session.Shop.Offers.ToArray(), card => card != null);
                Assert.That(slot, Is.GreaterThanOrEqualTo(0));
                var purchase = session.Purchase(slot);
                Assert.That(purchase.Success, Is.True, purchase.Message);
                if (deploy) Deploy(session, purchase.Instance);
                Assert.That(ReadRecord(archive, "LockedOffer"), Is.Null, "Purchase alone cannot award the achievement.");

                Assert.That(Settle(session, win), Is.Not.Null);
                Assert.That(ReadRecord(archive, "LockedOffer") != null,
                    Is.EqualTo(lockedBeforeAdvance && !refreshBeforeBuying && deploy && win));
            }
            finally { RestoreSession(previous); }
        }

        [Test]
        public void FullReserveOnlyAcceptsARealPurchaseThatFreesASlot()
        {
            var previous = FormationShopSession.Current;
            try
            {
                var (session, archive) = StartFormalChallenge();
                AdvanceFixtureTo(session, "1-3");
                var shop = session.Shop;
                string mergeCard = FormationCampaignRules.Find("M17").CardId;
                string[] remaining = FormationCampaignRules.AllUnits.Where(unit => unit.Id != "TAL" && unit.CardId != mergeCard)
                    .Take(9).Select(unit => unit.CardId).ToArray();
                var reserve = new[] { mergeCard, mergeCard }.Concat(remaining.Take(8))
                    .Select(card => new ShopTrialModel.Piece { Id = card, Star = 1 });
                shop.Preset(reserve, new[] { mergeCard, remaining[8] }, level: 4, xp: 0, gold: 100);
                Assert.That(shop.Bench.Count, Is.EqualTo(ShopSeatLayout.ReserveCapacity));

                var before = shop.Bench.Select(piece => (piece.Id, piece.Instance, piece.Star)).ToArray();
                int savedGold = shop.Gold;
                int savedStock = shop.Available(remaining[8]);
                Assert.That(session.Purchase(1).Success, Is.False);
                Assert.That(shop.Gold, Is.EqualTo(savedGold));
                Assert.That(shop.Available(remaining[8]), Is.EqualTo(savedStock));
                Assert.That(shop.Offers[1], Is.EqualTo(remaining[8]));
                Assert.That(shop.Bench.Select(piece => (piece.Id, piece.Instance, piece.Star)), Is.EqualTo(before));
                Assert.That(ReadRecord(archive, "BuyFromFullReserve"), Is.Null);

                var purchased = session.Purchase(0);
                Assert.That(purchased.Success, Is.True, purchased.Message);
                Assert.That(purchased.FinalStar, Is.EqualTo(2));
                Assert.That(shop.Bench.Count, Is.EqualTo(ShopSeatLayout.ReserveCapacity - 1));
                Assert.That(ReadRecord(archive, "BuyFromFullReserve"), Is.Not.Null);
                shop.Validate();
            }
            finally { RestoreSession(previous); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CopierPromotionRequiresTheActualMergedPieceToDeploy(bool deploy)
        {
            var previous = FormationShopSession.Current;
            try
            {
                var (session, archive) = StartFormalChallenge();
                AdvanceFixtureTo(session, "1-3");
                var run = session.Run;
                string card = FormationCampaignRules.Find("M17").CardId;
                session.Shop.Preset(new[] { 2, 2, 1, 1 }.Select(star => new ShopTrialModel.Piece { Id = card, Star = star }),
                    Array.Empty<string>(), level: 4, xp: 0, gold: 12);
                var target = session.Shop.Bench.First(piece => piece.Star == 2);
                var tool = run.AddItem(FormationCampaignRun.CopierKey);
                var promotion = session.UseItem(tool.Instance, target.Instance);
                Assert.That(promotion.Success, Is.True, promotion.Message);
                Assert.That(promotion.FinalStar, Is.EqualTo(3));
                Assert.That(session.Shop.Bench.Single().Instance, Is.EqualTo(promotion.Instance));
                session.Shop.Validate();
                if (deploy) Deploy(session, promotion.Instance);

                Assert.That(Settle(session, won: true), Is.Not.Null);
                Assert.That(ReadRecord(archive, "CopierPromotion") != null, Is.EqualTo(deploy));
                Assert.That(ReadRecord(archive, "LastPurchase"), Is.Null, "A consumable is not a shop purchase.");
            }
            finally { RestoreSession(previous); }
        }

        [Test]
        public void MapBossProgressDeduplicatesAcrossRestartReloadAndDefeat()
        {
            var previous = FormationShopSession.Current;
            try
            {
                var roll = typeof(FormationBattleMaps).GetMethod("RollCampaignBoards", Static);
                int[] distinctMapSeeds = Enumerable.Range(Seed, 128)
                    .GroupBy(seed => ((FormationBattleMaps.Board[])roll.Invoke(null, new object[] { seed }))[0])
                    .Take(5).Select(group => group.First()).ToArray();
                Assert.That(distinctMapSeeds, Has.Length.EqualTo(5));
                var archive = NewArchive();

                FinishFirstPlane(distinctMapSeeds[0], archive, win: true);
                FinishFirstPlane(distinctMapSeeds[0], archive, win: true);
                FinishFirstPlane(distinctMapSeeds[1], archive, win: false);

                archive = NewArchive((string)Call(archive, "Serialize"));
                Assert.That(Progress(archive, "MapBossWins"), Is.EqualTo(1),
                    "A repeat victory on the same map and a defeat on another must leave one recorded map.");
                Assert.That(ReadRecord(archive, "MapBossWins"), Is.Null);
                for (int index = 1; index < distinctMapSeeds.Length; index++)
                {
                    FinishFirstPlane(distinctMapSeeds[index], archive, win: true);
                    Assert.That(Progress(archive, "MapBossWins"), Is.EqualTo(index + 1));
                    Assert.That(ReadRecord(archive, "MapBossWins") != null, Is.EqualTo(index == distinctMapSeeds.Length - 1));
                }
            }
            finally { RestoreSession(previous); }
        }

        [Test]
        public void AdvancedEquipmentCollectionUsesRealAcquisitionsAndDeduplicatesAcrossRuns()
        {
            var previous = FormationShopSession.Current;
            try
            {
                var (session, archive) = StartFormalChallenge();
                var keys = FormationCampaignRules.AllItems.Take(6).Select(item => item.Id).ToArray();
                session.Run.AddItem("CROWN");
                session.Run.AddItem("徽章:雪怪");
                session.Run.AddItem(FormationCampaignRun.CopierKey);
                Assert.That(Progress(archive, "AdvancedGearCollection"), Is.Zero);

                foreach (string key in keys.Take(5))
                    session.Run.AddItem(key);
                session.Run.AddItem(keys[0]);
                Assert.That(Progress(archive, "AdvancedGearCollection"), Is.EqualTo(5));
                Assert.That(ReadRecord(archive, "AdvancedGearCollection"), Is.Null);

                var restored = NewArchive((string)Call(archive, "Serialize"));
                var (next, _) = StartFormalChallenge(Seed + 1, restored);
                next.Run.AddItem(keys[2]);
                Assert.That(Progress(restored, "AdvancedGearCollection"), Is.EqualTo(5));
                next.Run.AddItem(keys[5]);
                Assert.That(Progress(restored, "AdvancedGearCollection"), Is.EqualTo(6));
                Assert.That(ReadRecord(restored, "AdvancedGearCollection"), Is.Not.Null);
            }
            finally { RestoreSession(previous); }
        }

        [Test]
        public void WisadelShellOnlySetsSkillEvidenceAfterRealDamage()
        {
            var previous = FormationShopSession.Current;
            try
            {
                var (session, archive) = StartFormalChallenge();
                AdvanceFixtureTo(session, "1-3");
                Assert.That(session.Run.SelectWisadelMode(3), Is.True);
                var model = BuildScoredBattle(session, "WIS");
                var guard = SingleFixtureGuard(model, 1000000);
                Assert.That(model.StartBattle(), Is.True);
                var fighter = model.Units.Single(unit => unit.Enabled);
                fighter.Position = new Vector2(14.5f, 3);
                fighter.SkillCharge = fighter.SkillRequired;

                model.Advance(.025f);
                Assert.That(fighter.SkillAnimation, Is.EqualTo("Skill_3_Begin"));
                Assert.That(HasBattleEvidence(model, "WisadelSkillThree"), Is.False, "An animation start is not a landed shell.");
                float startingHealth = guard.Health;
                model.Paused = true;
                model.Advance(5);
                Assert.That(guard.Health, Is.EqualTo(startingHealth));
                Assert.That(HasBattleEvidence(model, "WisadelSkillThree"), Is.False);
                model.Paused = false;

                for (int tick = 0; tick < 400 && !HasBattleEvidence(model, "WisadelSkillThree"); tick++)
                    model.Advance(.025f);
                Assert.That(HasBattleEvidence(model, "WisadelSkillThree"), Is.True,
                    "A real projectile impact must report the launched skill.");
                Assert.That(guard.Health, Is.LessThan(startingHealth));
                Assert.That(HasBattleEvidence(model, "WisadelSkillOne"), Is.False);
                Assert.That(HasBattleEvidence(model, "WisadelSkillTwo"), Is.False);
                Assert.That(ReadRecord(archive, "WisadelSkills"), Is.Null, "One strike without three separate victories is insufficient.");
            }
            finally { RestoreSession(previous); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SteamGateRequiresTheCombinedMechToBeTheActualWinner(bool usesMech)
        {
            var previous = FormationShopSession.Current;
            try
            {
                var (session, archive) = StartFormalChallenge();
                AdvanceFixtureTo(session, "1-3");
                string leadingId = usesMech ? "STEAM" : "B08";
                var model = BuildScoredBattle(session, leadingId, usesMech ? null : "STEAM");
                SingleFixtureGuard(model, 1);
                Assert.That(model.StartBattle(), Is.True);

                for (int tick = 0; tick < 800 && model.Phase is FormationPhase.Fighting or FormationPhase.Exiting; tick++)
                    model.Advance(.15f);
                Assert.That(model.Phase, Is.EqualTo(FormationPhase.Won));
                Assert.That(model.RemainingDefenders, Is.Zero);
                Assert.That(model.Units.Any(unit => unit.Enabled && unit.Alive &&
                    unit.Position.x >= FormationBattleModel.Width - 1 - .001f), Is.True);
                Assert.That(HasBattleEvidence(model, "SteamEnteredBlueGate"), Is.EqualTo(usesMech));

                var receipt = session.SettleBattle(true, model.EncounterProgress,
                    model.InitialDefenderCount, model.RemainingDefenders, model.BossAlive);
                Assert.That(receipt, Is.Not.Null);
                Assert.That(ReadRecord(archive, "SteamGate") != null, Is.EqualTo(usesMech));
            }
            finally { RestoreSession(previous); }
        }

        static FormationBattleModel BuildScoredBattle(FormationShopSession session, string deployedId, string reserveId = null)
        {
            string card = FormationCampaignRules.Find(deployedId).CardId;
            var pieces = new[] { new ShopTrialModel.Piece { Id = card, Star = 1 } }.ToList();
            if (reserveId != null)
                pieces.Add(new ShopTrialModel.Piece { Id = FormationCampaignRules.Find(reserveId).CardId, Star = 1 });
            session.Shop.Preset(pieces, Array.Empty<string>(), level: 4, xp: 0, gold: 10);
            var model = new FormationBattleModel(session.Seed);
            session.ApplyTo(model);
            Deploy(session, session.Shop.Bench.Single(piece => piece.Id == card).Instance);
            return model;
        }

        static FormationDefender SingleFixtureGuard(FormationBattleModel model, float hp)
        {
            model.Defenders.RemoveRange(1, model.Defenders.Count - 1);
            var guard = model.Defenders.Single();
            guard.Position = new Vector2(15, 3);
            guard.MaxHealth = hp;
            guard.Attack = guard.Armor = guard.MagicResistance = 0;
            guard.Range = .01f;
            guard.Healer = false;
            return guard;
        }

        static bool HasBattleEvidence(FormationBattleModel model, string fact)
        {
            var evidence = State<Enum>(model, "AchievementBattleEvidence");
            return evidence.HasFlag((Enum)Enum.Parse(evidence.GetType(), fact));
        }

        static void Deploy(FormationShopSession session, int instance)
        {
            int slot = session.Seats.FirstEmpty(true, session.Shop.PopulationCap);
            var move = session.Move(instance, true, slot);
            Assert.That(move.Success, Is.True, move.Message);
        }

        static void FinishFirstPlane(int seed, object archive, bool win)
        {
            var (session, _) = StartFormalChallenge(seed, archive);
            AdvanceFixtureTo(session, "1-9");
            Assert.That(Settle(session, win), Is.Not.Null);
        }

        static void AdvanceFixtureTo(FormationShopSession session, string targetNode)
        {
            var run = session.Run;
            for (int count = 0; run.CurrentNode.Id != targetNode && count < FormationCampaignRules.Nodes.Length; count++)
            {
                ResolveChoices(run);
                if (!run.NodeSettled) Assert.That(Settle(session, won: true), Is.Not.Null, run.CurrentNode.Id);
                Assert.That(run.AdvanceNode(), Is.True, run.CurrentNode.Id);
            }
            Assert.That(run.CurrentNode.Id, Is.EqualTo(targetNode));
            ResolveChoices(run);
        }

        static (FormationShopSession session, object archive) StartFormalChallenge(int seed = Seed, object existingArchive = null)
        {
            var session = (FormationShopSession)typeof(FormationShopSession).GetMethod("StartChallenge", Static)
                .Invoke(null, new object[] { seed, new FormationDifficultyProgress(), 1 });
            var archive = existingArchive ?? NewArchive();
            Call(session.Run, "AttachAchievementArchive", archive);
            Assert.That(Call(session, "CompleteOpeningDelivery"), Is.True);
            ResolveChoices(session.Run);
            return (session, archive);
        }

        static ShopTrialModel.RoundReward Settle(FormationShopSession session, bool won)
        {
            session.Run.LockBattleLineup();
            return session.SettleBattle(won, won ? 1 : 0, 4, won ? 0 : 4, false);
        }

        static void ResolveChoices(FormationCampaignRun run)
        {
            for (int choice = 0; run.HasBlockingChoice && choice < 20; choice++)
            {
                var result = run.Choose(0);
                Assert.That(result.Success, Is.True, result.Message);
            }
            Assert.That(run.HasBlockingChoice, Is.False, run.CurrentNode.Id);
        }

        static void SetGold(ShopTrialModel shop, int gold) => shop.AddGold(gold - shop.Gold);

        static void RestoreSession(FormationShopSession previous) =>
            typeof(FormationShopSession).GetProperty("Current", Static).SetValue(null, previous);

        static object NewArchive(string json = null) =>
            Activator.CreateInstance(ArchiveType, Members, null, new object[] { json }, null);

        static object ReadRecord(object archive, string id) => Call(archive, "Get", Enum.Parse(AchievementIdType, id));

        static int Progress(object archive, string id) => (int)Call(archive, "Progress", Enum.Parse(AchievementIdType, id));

        static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);

        static T State<T>(object target, string property) =>
            (T)target.GetType().GetProperty(property, Members).GetValue(target);
    }
}
