using System;
using System.Collections.Generic;
using System.Linq;
using static YesterdayConvoy.FormationAchievementId;

namespace YesterdayConvoy
{
    internal sealed partial class FormationAchievementTracker
    {
        readonly Dictionary<int, string> retainedMarketOffers = new();
        readonly HashSet<int> boughtLockedPieces = new();
        readonly HashSet<int> copiedThreeStarPieces = new();
        readonly HashSet<int> craftedPopulationGear = new();
        readonly Dictionary<int, HashSet<string>> supplyRolesByPlane = new();
        readonly HashSet<(int Plane, int Option)> militaryTrades = new();
        readonly HashSet<string> winningIberianOaths = new(StringComparer.Ordinal);
        readonly HashSet<string> starterRoles = new(StringComparer.Ordinal);
        readonly HashSet<string> customGuideRoles = new(StringComparer.Ordinal);
        FormationAchievementBattleEvidence winningWisadelSkills;
        string customGuideCarry;
        int prepaidGearInstance, trainingPayouts, loanStartingLineup = -1;
        bool paidRefreshInFirstPlane, enhancedTalulah, consideredLoanBoss, recoveredAfterLoss;

        internal void RecordNodeAdvance(bool retainedShop)
        {
            retainedMarketOffers.Clear();
            if (!retainedShop) return;
            for (int index = 0; index < shop.Offers.Count; index++)
            {
                string offer = shop.Offers[index];
                if (offer != null) retainedMarketOffers.Add(index, offer);
            }
        }

        void RecordMarketPurchase(ShopTrialModel.Result result, int offerIndex, int reserveCountBefore)
        {
            if (retainedMarketOffers.TryGetValue(offerIndex, out string retainedRole))
            {
                retainedMarketOffers.Remove(offerIndex);
                if (retainedRole == result.Id) boughtLockedPieces.Add(result.Instance);
            }
            if (reserveCountBefore == ShopSeatLayout.ReserveCapacity && result.FinalStar > 1 &&
                shop.ReservePieceCount < reserveCountBefore)
                Award(false, new[] { BuyFromFullReserve });
        }

        void RecordMarketRefresh(bool paid)
        {
            retainedMarketOffers.Clear();
            if (paid && run.CurrentNode.Plane == 1) paidRefreshInFirstPlane = true;
        }

        internal void RecordCopier(ShopTrialModel.Result result)
        {
            if (result is { Success: true, FinalStar: 3 }) copiedThreeStarPieces.Add(result.Instance);
        }

        internal void RecordOpeningRoster(IEnumerable<string> roles) => starterRoles.UnionWith(roles.Select(CardId));

        internal void RecordSupply(int plane, string roleId)
        {
            if (plane is < 1 or > 3 || string.IsNullOrEmpty(roleId)) return;
            if (!supplyRolesByPlane.TryGetValue(plane, out var roles))
                supplyRolesByPlane.Add(plane, roles = new HashSet<string>(StringComparer.Ordinal));
            roles.Add(CardId(roleId));
        }

        static string CardId(string role) => FormationCampaignRules.Find(role)?.CardId ?? role;

        internal void RecordPrepaidGear(FormationCampaignRun.ItemInstance item)
        {
            if (item != null) prepaidGearInstance = item.Instance;
        }

        internal void RecordTalulahEnhancement() => enhancedTalulah = true;
        internal void RecordTrainingPayout() => trainingPayouts++;
        internal void RecordLoan() => loanStartingLineup = shop.Bench.Count(piece => shop.IsLineupInstance(piece.Instance));

        internal void RecordMilitaryTrade(int option)
        {
            int plane = run.CurrentNode.Plane;
            if (militaryTrades.Any(trade => trade.Plane == plane)) return;
            militaryTrades.Add((plane, option));
            if (militaryTrades.Any(trade => trade.Plane != plane && trade.Option != option))
                Award(false, new[] { MilitaryTrades });
        }

        internal void RecordCustomGuide(string carryRole, IEnumerable<string> finalRoles)
        {
            if (run.CurrentNode.Plane != 1) return;
            customGuideCarry = string.IsNullOrEmpty(carryRole) ? null : CardId(carryRole);
            customGuideRoles.Clear();
            if (customGuideCarry != null && finalRoles != null)
                customGuideRoles.UnionWith(finalRoles.Where(role => !string.IsNullOrEmpty(role)).Select(CardId));
        }

        internal void RecordGearAcquired(FormationCampaignRun.ItemInstance item)
        {
            if (item != null && FormationCampaignRules.AllItems.Any(rule => rule.Id == item.Key))
                AdvanceProgress(AdvancedGearCollection, item.Key, run.V08BattleLocked && run.LastBattleSettlement?.NodeId != run.CurrentNode.Id);
        }

        void AdvanceProgress(FormationAchievementId id, string key, bool afterBattle)
        {
            if (archive.AdvanceProgress(id, key, run.Difficulty))
                (afterBattle ? settlementUnlocks : preparationUnlocks).Add(id);
        }

        void CaptureExpandedLineup(LineupSnapshot lineup, IReadOnlyList<ShopTrialModel.Piece> pieces,
            ILookup<int, FormationCampaignRun.ItemInstance> equipment)
        {
            lineup.Stars = pieces.ToDictionary(piece => piece.Id, piece => piece.Star, StringComparer.Ordinal);
            lineup.UsedLockedOffer = pieces.Any(piece => boughtLockedPieces.Contains(piece.Instance));
            lineup.UsedCopiedPromotion = pieces.Any(piece => piece.Star >= 3 && copiedThreeStarPieces.Contains(piece.Instance));
            bool hasCraftedPopulationGear = run.AllEquipment.Any(item => craftedPopulationGear.Contains(item.Instance));
            lineup.UsedCraftedPopulationSlot = hasCraftedPopulationGear && pieces.Count > Math.Min(14, shop.Level + shop.ExtraPopulation - 1);
            lineup.UsedPrepaidGear = lineup.GearOwners.ContainsKey(prepaidGearInstance);
            lineup.HasEnhancedTalulah = enhancedTalulah && pieces.Any(piece => piece.Id == shop.TalulahId && piece.Star >= 3 &&
                shop.Definition(piece.Id).Cost is 3 or 4);
            lineup.ThreeEquipped = pieces.Count(piece => equipment[piece.Instance].Any(item =>
                FormationCampaignRules.AllItems.Any(rule => rule.Id == item.Key))) >= 3;
            var costs = pieces.Select(piece => shop.Definition(piece.Id).Cost).ToArray();
            lineup.AllCosts = Enumerable.Range(1, 5).All(costs.Contains);
            lineup.AllTwoStars = pieces.Count >= 7 && pieces.All(piece => piece.Star >= 2);
            lineup.LowCost = pieces.Count >= 6 && costs.All(cost => cost is >= 1 and <= 3);
            lineup.IberianOaths = ActiveIberianOaths();
        }

        string ActiveIberianOaths()
        {
            int count = run.TraitCount("伊比利亚");
            if (count < 2) return null;
            if (count < 4) return $"{run.IberiaFirst}";
            return $"{Math.Min(run.IberiaFirst, run.IberiaSecond)}/{Math.Max(run.IberiaFirst, run.IberiaSecond)}";
        }

        bool SupplyRosterPresent(HashSet<string> deployed)
        {
            if (!supplyRolesByPlane.TryGetValue(1, out var firstPlane) ||
                !supplyRolesByPlane.TryGetValue(2, out var secondPlane) ||
                !supplyRolesByPlane.TryGetValue(3, out var thirdPlane)) return false;
            // One distinct deployed role must be matched to each plane of supply.
            return firstPlane.Where(deployed.Contains).Any(first => secondPlane.Where(deployed.Contains).Any(second =>
                first != second && thirdPlane.Any(third => first != third && second != third && deployed.Contains(third))));
        }

        void RecordExpandedBattle(List<FormationAchievementId> achievements, LineupSnapshot lineup,
            ShopTrialModel.RoundReward receipt, FormationAchievementBattleEvidence evidence, double timeRemaining)
        {
            AddBattleEvidence(achievements, receipt.Won, evidence);
            var node = run.CurrentNode;
            bool firstBossAfterLoan = node.Kind == "首领" && loanStartingLineup >= 0 && !consideredLoanBoss;
            if (firstBossAfterLoan) consideredLoanBoss = true;
            if (!receipt.Won) return;
            if (node.Kind == "遭遇" && run.CurrentEncounterTier == 4) achievements.Add(MaxEncounter);
            if (node.TimeLimit > 0 && timeRemaining is >= 0 and <= 5) achievements.Add(LastSecondsGate);
            if (node.Kind == "首领")
            {
                AdvanceProgress(MapBossWins, run.CurrentBoard.ToString(), true);
                if (node.Id == "1-9") AdvanceProgress(PreplanBossWins, run.PreplanId, true);
            }
            if (lineup == null) return;
            if (lineup.UsedLockedOffer) achievements.Add(LockedOffer);
            if (lineup.UsedCopiedPromotion) achievements.Add(CopierPromotion);
            if (lineup.ThreeEquipped) achievements.Add(ThreeEquipped);
            if (lineup.IberianOaths != null && winningIberianOaths.Add(lineup.IberianOaths) && winningIberianOaths.Count >= 2)
                achievements.Add(IberianOaths);
            if (firstBossAfterLoan && lineup.Roles.Count > loanStartingLineup && run.LastBattleSettlement?.DebtPaid > 0)
                achievements.Add(LoanBoss);
            if (!previousScoredBattleWon && previousScoredLineup != null &&
                (!lineup.Roles.SetEquals(previousScoredLineup.Roles) || lineup.Stars.Any(unit => unit.Value > previousScoredLineup.Stars[unit.Key])))
                recoveredAfterLoss = true;
            if (node.Id == "1-9")
            {
                if (!paidRefreshInFirstPlane && lineup.Stars.Values.Count(star => star >= 2) >= 2) achievements.Add(UnrolledOpening);
                if (starterRoles.Count == 3 && starterRoles.IsSubsetOf(lineup.Roles)) achievements.Add(StartingRoster);
                if (lineup.UsedPrepaidGear) achievements.Add(PrepaidArms);
            }
            if (node.Kind == "首领")
            {
                if (lineup.UsedCraftedPopulationSlot) achievements.Add(PopulationGear);
                if (lineup.HasEnhancedTalulah) achievements.Add(TalulahEnhancement);
                if (lineup.AllCosts) achievements.Add(AllCosts);
            }
            if (run.Finished && run.Won)
            {
                if (SupplyRosterPresent(lineup.Roles)) achievements.Add(SupplyRoster);
                if (lineup.AllTwoStars) achievements.Add(AllTwoStars);
                if (lineup.LowCost) achievements.Add(LowCostFinale);
                if (customGuideCarry != null && lineup.Roles.Contains(customGuideCarry) &&
                    customGuideRoles.Count(role => role != customGuideCarry && lineup.Roles.Contains(role)) >= 5)
                    achievements.Add(CustomGuide);
            }
        }

        void AddBattleEvidence(List<FormationAchievementId> achievements, bool won, FormationAchievementBattleEvidence evidence)
        {
            if ((evidence & FormationAchievementBattleEvidence.IceBreak) != 0) achievements.Add(IceBreak);
            if ((evidence & FormationAchievementBattleEvidence.EmberSkill) != 0) achievements.Add(EmberSkill);
            if ((evidence & FormationAchievementBattleEvidence.ThirdHandoffSkill) != 0) achievements.Add(ThirdHandoff);
            if ((evidence & FormationAchievementBattleEvidence.SuiChessClaw) != 0) achievements.Add(SuiChessClaw);
            if ((evidence & FormationAchievementBattleEvidence.ResonanceSkill) != 0) achievements.Add(ResonanceStrike);
            if (!won) return;
            if ((evidence & FormationAchievementBattleEvidence.SteamEnteredBlueGate) != 0) achievements.Add(SteamGate);
            const FormationAchievementBattleEvidence modes = FormationAchievementBattleEvidence.WisadelSkillOne |
                FormationAchievementBattleEvidence.WisadelSkillTwo | FormationAchievementBattleEvidence.WisadelSkillThree;
            winningWisadelSkills |= evidence & modes;
            if (winningWisadelSkills == modes) achievements.Add(WisadelSkills);
        }

        void AddExpandedCompletionAwards(List<FormationAchievementId> achievements)
        {
            if (trainingPayouts >= 3) achievements.Add(TrainingPayouts);
            if (recoveredAfterLoss) achievements.Add(RecoverAndClear);
            var training = run.Training;
            if (run.Difficulty >= 5 && training.AttackPercent == 0 && training.HealthPercent == 0 &&
                training.DamageReduction == 0 && training.RecoveryPercent == 0 && training.ReviveSecondsReduction == 0 &&
                !training.LastStand && !training.StreakBonus)
                achievements.Add(NoTrainingClear);
        }
    }
}
