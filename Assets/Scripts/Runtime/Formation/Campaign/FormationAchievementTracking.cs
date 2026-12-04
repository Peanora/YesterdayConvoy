using System;
using System.Collections.Generic;
using System.Linq;
using static YesterdayConvoy.FormationAchievementId;

namespace YesterdayConvoy
{
    internal sealed partial class FormationAchievementTracker
    {
        sealed class LineupSnapshot
        {
            internal string NodeId;
            internal HashSet<string> Roles;
            internal HashSet<string> ActiveTraits;
            internal HashSet<string> MultiMemberTraits;
            internal Dictionary<int, (int Instance, string Role)> GearOwners;
            internal bool EightDeployed, LastCoinPromotion, BadgeIncreasesTier, HasCraftedGear;
            internal bool HasTransferredGear, HasOneCostStar, HasFiveCostStar, HasFiveCostTalulah;
            internal Dictionary<string, int> Stars;
            internal string IberianOaths;
            internal bool UsedLockedOffer, UsedCopiedPromotion, UsedCraftedPopulationSlot, UsedPrepaidGear;
            internal bool HasEnhancedTalulah, ThreeEquipped, AllCosts, AllTwoStars, LowCost;
        }

        readonly FormationCampaignRun run;
        readonly ShopTrialModel shop;
        readonly FormationAchievementArchive archive;
        readonly HashSet<string> settledNodes = new(StringComparer.Ordinal);
        readonly HashSet<string> defeatedBosses = new(StringComparer.Ordinal);
        readonly HashSet<int> boughtPromotions = new();
        readonly HashSet<int> craftedGear = new();
        readonly Dictionary<int, string> removedGear = new();
        readonly List<FormationAchievementId> preparationUnlocks = new();
        readonly List<FormationAchievementId> settlementUnlocks = new();

        LineupSnapshot currentLineup, previousScoredLineup;
        string promotionNode;
        bool previousScoredBattleWon, spentToImprove, promotedTalulahToFour, promotedTalulahToFive;
        int fullInterestWinStreak;

        internal int BestWinStreak { get; private set; }
        internal int BossWins => defeatedBosses.Count;

        internal FormationAchievementTracker(FormationCampaignRun run, ShopTrialModel shop, FormationAchievementArchive archive)
        {
            this.run = run;
            this.shop = shop;
            this.archive = archive;
        }

        internal IReadOnlyList<FormationAchievementId> TakeUnlocks(bool afterBattle)
        {
            var queue = afterBattle ? settlementUnlocks : preparationUnlocks;
            if (queue.Count == 0) return Array.Empty<FormationAchievementId>();
            var result = queue.ToArray();
            queue.Clear();
            return result;
        }

        internal void RecordPurchase(ShopTrialModel.Result result, int offerIndex = -1, int reserveCountBefore = -1)
        {
            if (result is not { Success: true }) return;
            RecordMarketPurchase(result, offerIndex, reserveCountBefore);
            if (result.FinalStar < 3) return;
            string node = run.CurrentNode.Id;
            if (promotionNode != node)
            {
                promotionNode = node;
                boughtPromotions.Clear();
            }
            boughtPromotions.Add(result.Instance);
            spentToImprove = true;
        }

        internal void RecordExperiencePurchase(ShopTrialModel.Result result)
        {
            if (result is { Success: true, Value: > 0 }) spentToImprove = true;
        }

        internal void RecordRefresh(bool usedCoupon, int miracleEarnedBefore, bool paid = false)
        {
            RecordMarketRefresh(paid);
            if (usedCoupon && run.Economy.MiracleChainReady && run.Economy.EarnedRefreshes > miracleEarnedBefore)
                Award(false, new[] { Miracle });
        }

        internal void ObserveEconomy()
        {
            if (run.Economy.GlobalDiscountReady && archive.Get(Foresight) == null) Award(false, new[] { Foresight });
        }

        internal void RecordTalulahPromotion(int newFee)
        {
            if (newFee == 4) promotedTalulahToFour = true;
            if (newFee == 5 && promotedTalulahToFour) promotedTalulahToFive = true;
        }

        internal void RecordCombination(FormationCampaignRun.ItemInstance item)
        {
            if (item == null) return;
            if (FormationCampaignRun.CrownKeys.Contains(item.Key)) craftedPopulationGear.Add(item.Instance);
            if (FormationCampaignRules.AllItems.Any(rule => rule.Id == item.Key))
                craftedGear.Add(item.Instance);
        }

        internal void RecordRemoval(IEnumerable<FormationCampaignRun.ItemInstance> items)
        {
            if (previousScoredLineup == null) return;
            foreach (var item in items)
                if (previousScoredLineup.GearOwners.TryGetValue(item.Instance, out var previousWearer) &&
                    item.Owner == previousWearer.Instance)
                    removedGear[item.Instance] = previousWearer.Role;
        }

        internal void CaptureLineup()
        {
            var node = run.CurrentNode;
            if (currentLineup?.NodeId == node.Id) return;
            if (!IsScoredBattle(node.Kind))
            {
                boughtPromotions.Clear();
                return;
            }

            var pieces = shop.Bench.Where(piece => shop.IsLineupInstance(piece.Instance))
                .GroupBy(piece => piece.Id, StringComparer.Ordinal).Select(group => group.First()).ToArray();
            var owners = pieces.ToDictionary(piece => piece.Instance, piece => piece.Id);
            var equipment = run.AllEquipment.Where(item => owners.ContainsKey(item.Owner)).ToLookup(item => item.Owner);
            var unitRules = pieces.ToDictionary(piece => piece.Instance, piece => FormationCampaignRules.Find(piece.Id));
            var traits = new HashSet<string>(StringComparer.Ordinal);
            var multiMemberTraits = new HashSet<string>(StringComparer.Ordinal);
            bool hasBadgeTier = false;
            foreach (var rule in FormationCampaignRules.AllFactions.Concat(FormationCampaignRules.AllStyles))
            {
                int naturalMembers = 0, badgeMembers = 0;
                foreach (var piece in pieces)
                {
                    var unit = unitRules[piece.Instance];
                    if (unit != null && (unit.Factions.Contains(rule.Id) || unit.Styles.Contains(rule.Id))) naturalMembers++;
                    else if (equipment[piece.Instance].Any(item => FormationCampaignRun.BadgeTrait(item.Key) == rule.Id))
                        badgeMembers++;
                }
                int count = naturalMembers + badgeMembers;
                int tier = TierFor(rule, count);
                if (tier > 0) traits.Add(rule.Id);
                if (tier > 0 && count >= 2) multiMemberTraits.Add(rule.Id);
                if (badgeMembers > 0)
                {
                    // One physical badge must contribute the difference between two active tiers.
                    int unbadgedTier = TierFor(rule, count - 1);
                    if (unbadgedTier > 0 && unbadgedTier < tier) hasBadgeTier = true;
                }
            }

            var advancedGear = equipment.SelectMany(group => group)
                .Where(item => FormationCampaignRules.AllItems.Any(rule => rule.Id == item.Key) ||
                    FormationCampaignRules.AllPopulationItems.Any(rule => rule.Id == item.Key))
                .ToDictionary(item => item.Instance, item => (Instance: item.Owner, Role: owners[item.Owner]));
            currentLineup = new LineupSnapshot
            {
                NodeId = node.Id,
                Roles = pieces.Select(piece => piece.Id).ToHashSet(StringComparer.Ordinal),
                ActiveTraits = traits,
                MultiMemberTraits = multiMemberTraits,
                GearOwners = advancedGear,
                EightDeployed = shop.Level >= 8 && pieces.Length >= 8,
                LastCoinPromotion = shop.Gold <= 1 && promotionNode == node.Id &&
                    pieces.Any(piece => piece.Star >= 3 && boughtPromotions.Contains(piece.Instance)),
                BadgeIncreasesTier = hasBadgeTier,
                HasCraftedGear = advancedGear.Keys.Any(craftedGear.Contains),
                HasTransferredGear = advancedGear.Any(item => removedGear.TryGetValue(item.Key, out string priorOwner) && priorOwner != item.Value.Role),
                HasOneCostStar = pieces.Any(piece => piece.Star >= 3 && shop.Definition(piece.Id).Cost == 1),
                HasFiveCostStar = pieces.Any(piece => piece.Star >= 3 && shop.Definition(piece.Id).Cost == 5),
                HasFiveCostTalulah = promotedTalulahToFive && pieces.Any(piece => piece.Id == shop.TalulahId &&
                    shop.Definition(piece.Id).Cost == 5)
            };
            CaptureExpandedLineup(currentLineup, pieces, equipment);
            boughtPromotions.Clear();
        }

        static int TierFor(FormationCampaignRules.DataRecord rule, int members) =>
            rule.Levels.Where(level => level <= members).DefaultIfEmpty(0).Max();

        static bool IsScoredBattle(string kind) => kind is "战斗" or "战斗战备" or "遭遇" or "首领";

        internal void RecordBattle(ShopTrialModel.RoundReward receipt, FormationAchievementBattleEvidence evidence = default,
            double timeRemaining = double.PositiveInfinity)
        {
            if (receipt == null || !settledNodes.Add(run.CurrentNode.Id)) return;
            var node = run.CurrentNode;
            var achievements = new List<FormationAchievementId>();
            if (run.Economy.GlobalDiscountReady) achievements.Add(Foresight);
            if (IsScoredBattle(node.Kind))
            {
                var lineup = currentLineup?.NodeId == node.Id ? currentLineup : null;
                bool maxInterest = shop.InterestCap > 0 && receipt.Interest == shop.InterestCap;
                if (receipt.Won)
                    AddBattleAwards(achievements, lineup, maxInterest);
                RecordExpandedBattle(achievements, lineup, receipt, evidence, timeRemaining);
                fullInterestWinStreak = receipt.Won && maxInterest ? fullInterestWinStreak + 1 : 0;
                previousScoredLineup = lineup;
                previousScoredBattleWon = receipt.Won;
                currentLineup = null;
                spentToImprove = false;
                removedGear.Clear();
                boughtLockedPieces.Clear();
            }
            if (run.Finished && run.Won)
            {
                achievements.Add(CampaignClear);
                AddExpandedCompletionAwards(achievements);
                if (run.SquadHP == 100) achievements.Add(PerfectClear);
                if (run.Difficulty >= 10) achievements.Add(DifficultyTen);
                if (run.Difficulty == FormationDifficulty.MaxLevel) achievements.Add(DifficultyTwenty);
            }
            Award(true, achievements);
        }

        void AddBattleAwards(List<FormationAchievementId> achievements, LineupSnapshot lineup, bool maxInterest)
        {
            var node = run.CurrentNode;
            achievements.Add(FirstWin);
            if (maxInterest) achievements.Add(FullInterest);
            if (!maxInterest && fullInterestWinStreak >= 3 && spentToImprove) achievements.Add(SpendAfterSaving);
            BestWinStreak = Math.Max(BestWinStreak, shop.WinStreak);
            if (BestWinStreak >= 6) achievements.Add(WinningStreak);
            if (node.Kind == "首领")
            {
                defeatedBosses.Add(node.Id);
                if (node.Id == "1-9") achievements.Add(FirstPlaneBoss);
                if (defeatedBosses.Count == 3) achievements.Add(AllPlaneBosses);
                if (lineup?.HasOneCostStar == true) achievements.Add(OneCostStar);
                if (lineup?.HasFiveCostTalulah == true) achievements.Add(Talulah);
            }
            if (lineup == null) return;
            if (lineup.EightDeployed) achievements.Add(EightSeats);
            if (lineup.LastCoinPromotion) achievements.Add(LastPurchase);
            if (lineup.MultiMemberTraits.Count >= 3) achievements.Add(ThreeTraits);
            if (lineup.BadgeIncreasesTier) achievements.Add(BadgeTier);
            if (lineup.HasCraftedGear) achievements.Add(CraftedGear);
            if (lineup.HasTransferredGear) achievements.Add(GearTransfer);
            if (lineup.HasFiveCostStar) achievements.Add(FiveCostStar);
            if (previousScoredBattleWon && previousScoredLineup != null &&
                lineup.Roles.Count(role => !previousScoredLineup.Roles.Contains(role)) >= 3 &&
                lineup.MultiMemberTraits.Any(trait => !previousScoredLineup.ActiveTraits.Contains(trait)))
                achievements.Add(RosterPivot);
        }

        void Award(bool afterBattle, IReadOnlyList<FormationAchievementId> achievements)
        {
            if (achievements.Count == 0) return;
            var queue = afterBattle ? settlementUnlocks : preparationUnlocks;
            queue.AddRange(archive.Award(achievements, run.Difficulty));
        }
    }
}
