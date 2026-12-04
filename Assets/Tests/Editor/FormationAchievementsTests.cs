using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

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
        public void CatalogContainsTwentyTwoDistinctAchievementsInFiveGroups()
        {
            var entries = ((IEnumerable)CatalogType.GetProperty("All", Static).GetValue(null)).Cast<object>().ToArray();
            Assert.That(entries, Has.Length.EqualTo(22));
            Assert.That(entries.Select(item => State<object>(item, "Id")).Distinct().Count(), Is.EqualTo(22));
            Assert.That(entries.Select(item => State<string>(item, "Title")).Distinct().Count(), Is.EqualTo(22));
            Assert.That(entries.All(item => !string.IsNullOrWhiteSpace(State<string>(item, "Requirement"))), Is.True);
            Assert.That(entries.GroupBy(item => State<object>(item, "Category"))
                .Select(group => group.Count()).OrderBy(count => count), Is.EqualTo(new[] { 3, 4, 4, 5, 6 }));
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

        static (FormationShopSession session, object archive) StartFormalChallenge()
        {
            var session = (FormationShopSession)typeof(FormationShopSession).GetMethod("StartChallenge", Static)
                .Invoke(null, new object[] { Seed, new FormationDifficultyProgress(), 1 });
            var archive = NewArchive();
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

        static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);

        static T State<T>(object target, string property) =>
            (T)target.GetType().GetProperty(property, Members).GetValue(target);
    }
}
