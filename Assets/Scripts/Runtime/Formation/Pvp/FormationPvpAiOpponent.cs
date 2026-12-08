using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>
    /// Autonomous TFT-style PvP opponent for solo practice ("本机演练 · AI 对手") and automated balance tests.
    /// Runs an independent ShopTrialModel, TFT economy (interest/streaks/leveling), synergy targeting,
    /// item crafting, augments, draft picks, and frontline/backline positioning.
    /// </summary>
    public sealed class FormationPvpAiOpponent
    {
        static readonly string[] TargetFactions = { "雪怪", "泥岩", "深池", "整合", "萨卡兹", "海嗣" };
        static readonly string[] ComponentKeys = { "A", "B", "C", "D", "E", "F" };

        public string Name { get; }
        public ShopTrialModel Shop { get; }
        public int TacticianHp { get; set; }
        public int WinStreak { get; set; }
        public int LossStreak { get; set; }
        public int MudrockXp { get; private set; }
        public string PreferredFaction { get; private set; }
        public readonly List<string> Augments = new List<string>();
        public readonly List<string> UnassignedItems = new List<string>();
        public readonly Dictionary<int, List<string>> EquippedItems = new Dictionary<int, List<string>>();

        readonly System.Random rng;
        int extraPopulation;

        public FormationPvpAiOpponent(string name, int seed, int startingHp, int startingGold)
        {
            Name = string.IsNullOrWhiteSpace(name) ? "战术演练 AI" : name;
            TacticianHp = startingHp;
            rng = new System.Random(seed ^ 0x5A17B93);
            PreferredFaction = TargetFactions[rng.Next(TargetFactions.Length)];

            var roles = FormationCampaignRules.AllUnits.Select(u => new ShopTrialModel.Role
            {
                Id = u.CardId,
                Name = u.Name,
                Cost = u.Cost
            });
            Shop = new ShopTrialModel(roles, seed ^ 0x2F41C);
            Shop.EnableFormationEconomy(unlimited: false);

            var starters = DrawStarterCards();
            var pieces = starters.Select(id => new ShopTrialModel.Piece { Id = id, Star = 1 }).ToArray();
            Shop.Preset(pieces, Array.Empty<string>(), level: FormationPvpRules.DefaultStartingLevel, xp: 0, gold: startingGold);
            Shop.Refresh(free: true);

            // Same opening item budget as human player
            UnassignedItems.Add(ComponentKeys[rng.Next(ComponentKeys.Length)]);
        }

        string[] DrawStarterCards()
        {
            var pool1 = FormationCampaignRules.AllUnits.Where(u => u.Cost == 1).Select(u => u.CardId).ToList();
            var chosen = new List<string>(3);
            for (int i = 0; i < 3 && pool1.Count > 0; i++)
            {
                int idx = rng.Next(pool1.Count);
                chosen.Add(pool1[idx]);
                pool1.RemoveAt(idx);
            }
            return chosen.ToArray();
        }

        public void PickAugment(string tier)
        {
            var candidates = FormationPvpRules.AllAugments
                .Where(a => a.Tier == tier && !Augments.Contains(a.Id))
                .OrderBy(_ => rng.Next())
                .Take(3)
                .ToArray();
            if (candidates.Length == 0) return;
            var picked = candidates[0];
            Augments.Add(picked.Id);
            ApplyAugmentImmediate(picked.Id);
        }

        void ApplyAugmentImmediate(string id)
        {
            switch (id)
            {
                case "PVP_S1": Shop.AddGold(10); Shop.FreeRefreshes += 2; break;
                case "PVP_S5": UnassignedItems.Add(RandomComponent()); UnassignedItems.Add(RandomComponent()); break;
                case "PVP_G1": Shop.AddGold(12); Shop.InterestCap = Math.Max(Shop.InterestCap, 7); break;
                case "PVP_G2": Shop.AddExperience(12); Shop.PurchasedXP = 6; break;
                case "PVP_G5": UnassignedItems.Add(RandomCompletedItem()); UnassignedItems.Add(RandomComponent()); break;
                case "PVP_P1": extraPopulation++; Shop.ExtraPopulation = extraPopulation; Shop.AddGold(8); break;
                case "PVP_P2": Shop.AddGold(28); Shop.InterestCap = Math.Max(Shop.InterestCap, 10); break;
                case "PVP_P4": UnassignedItems.Add(RandomCompletedItem()); UnassignedItems.Add(RandomCompletedItem()); break;
                case "PVP_P6": Shop.AddGold(10); Shop.RefreshPrice = 1; Shop.FreeRefreshes += 8; break;
            }
        }

        public void ClaimDraftPack(int stage, bool hasLowerHp)
        {
            int targetCost = stage <= 2 ? 2 : stage == 3 ? 3 : stage == 4 ? 4 : 5;
            var unit = FormationCampaignRules.AllUnits
                .Where(u => u.Cost == targetCost && Shop.Available(u.CardId) > 0)
                .OrderByDescending(u => u.Factions.Contains(PreferredFaction) ? 1 : 0)
                .ThenBy(_ => rng.Next())
                .FirstOrDefault();
            if (unit != null) Shop.Grant(unit.CardId, 1);
            UnassignedItems.Add(stage >= 4 ? RandomCompletedItem() : RandomComponent());
            if (hasLowerHp) Shop.AddGold(2);
        }

        public void GrantCreepLoot(int round)
        {
            int stage = FormationPvpRules.StageNumber(round);
            if (round <= 3)
            {
                UnassignedItems.Add(RandomComponent());
                Shop.AddGold(round == 3 ? 3 : 2);
            }
            else if (stage <= 3)
            {
                UnassignedItems.Add(RandomComponent());
                UnassignedItems.Add(RandomComponent());
                Shop.AddGold(4);
            }
            else
            {
                UnassignedItems.Add(RandomCompletedItem());
                UnassignedItems.Add(RandomComponent());
                Shop.AddGold(stage >= 5 ? 6 : 4);
            }
        }

        public void SettleRoundEconomy(int round, bool isCreep, int winnerSide, PvpSide aiSide)
        {
            int goldBefore = Shop.Gold;
            bool won = winnerSide == (int)aiSide;
            bool draw = winnerSide < 0;
            if (!isCreep)
            {
                if (won) { WinStreak++; LossStreak = 0; }
                else if (!draw) { LossStreak++; WinStreak = 0; }
            }

            int baseGold = FormationPvpRules.BaseRoundGold(round);
            int interest = FormationPvpRules.InterestGold(goldBefore, Shop.InterestDivisor, Shop.InterestCap);
            int streak = isCreep ? 0 : FormationPvpRules.StreakBonusGold(Math.Max(WinStreak, LossStreak));
            int winBonus = (!isCreep && won) ? 1 : 0;
            Shop.AddGold(baseGold + interest + streak + winBonus);
            Shop.AddExperience(2);

            // Track Mudrock XP if active
            int mudrockCount = Shop.Bench.Count(p => FormationCampaignRun.HasNativeTrait(p.Id, "泥岩"));
            if (mudrockCount >= 2) MudrockXp = Math.Min(99, MudrockXp + mudrockCount + 2);

            Shop.Refresh(free: true);
        }

        public FormationPvpRosterSnapshot RunPrepAndBuildSnapshot(int round, PvpSide side)
        {
            // Resolve pending Talulah choice automatically (upgrade cost early/mid for power)
            if (Shop.PendingTalulahChoice != 0)
                Shop.ResolveTalulah(upgradeCost: round <= 14);

            // TFT leveling targets by round
            int targetLevel = round switch
            {
                <= 3 => 3,
                <= 5 => 4,
                <= 7 => 5,
                <= 10 => 6,
                <= 13 => 7,
                <= 17 => 8,
                _ => 9
            };

            int goldFloor = TacticianHp <= 35 ? 0 : round <= 4 ? 0 : round <= 8 ? 20 : 30;

            // Level up toward target while respecting economy floor
            int safety = 0;
            while (Shop.Level < targetLevel && Shop.Level < 10 && Shop.Gold >= goldFloor + 4 && safety++ < 10)
            {
                if (!Shop.Upgrade().Success) break;
            }

            // Buy desirable units and roll down to goldFloor (max 6 rolls per round)
            int rolls = 0;
            for (int pass = 0; pass < 7; pass++)
            {
                BuyValuableOffers(goldFloor);
                if (Shop.PendingTalulahChoice != 0) Shop.ResolveTalulah(upgradeCost: round <= 14);

                bool shouldRoll = (Shop.FreeRefreshes > 0 || Shop.Gold >= goldFloor + Shop.RefreshPrice + 4) && rolls < (TacticianHp <= 35 ? 6 : 3);
                if (!shouldRoll) break;
                if (!Shop.Refresh(free: false).Success) break;
                rolls++;
            }
            BuyValuableOffers(0);
            if (Shop.PendingTalulahChoice != 0) Shop.ResolveTalulah(upgradeCost: round <= 14);

            // Pick best lineup up to PopulationCap (distinct CardIds)
            var lineup = SelectBestLineup();
            CraftAndAssignItems(lineup);

            return BuildSnapshot(round, side, lineup);
        }

        void BuyValuableOffers(int reserveFloor)
        {
            for (int i = 0; i < 5; i++)
            {
                string id = Shop.Offers[i];
                if (string.IsNullOrEmpty(id)) continue;
                var spec = FormationCampaignRules.Find(id);
                if (spec == null) continue;
                int price = Shop.Price(id);
                bool owned = Shop.Bench.Any(p => p.Id == id);
                bool matchesFaction = spec.Factions.Contains(PreferredFaction);
                bool highTier = spec.Cost >= 4 && Shop.Level >= 7;
                bool needFill = Shop.Bench.Select(p => p.Id).Distinct().Count() < Shop.PopulationCap;
                if (!owned && !matchesFaction && !highTier && !needFill) continue;
                if (Shop.Gold - price < reserveFloor && !owned && !needFill) continue;
                if (Shop.ReserveFull && !owned) continue;

                var res = Shop.Purchase(i);
                if (res.Success && Shop.PendingTalulahChoice != 0)
                    Shop.ResolveTalulah(upgradeCost: true);
            }
        }

        List<ShopTrialModel.Piece> SelectBestLineup()
        {
            var bestByKind = Shop.Bench
                .GroupBy(p => p.Id)
                .Select(g => g.OrderByDescending(p => p.Star).ThenBy(p => p.Instance).First())
                .OrderByDescending(ScorePiece)
                .Take(Shop.PopulationCap)
                .ToList();

            // Clean up equipment on sold/removed instances
            var activeIds = new HashSet<int>(Shop.Bench.Select(p => p.Instance));
            foreach (var k in EquippedItems.Keys.Where(id => !activeIds.Contains(id)).ToArray())
            {
                UnassignedItems.AddRange(EquippedItems[k]);
                EquippedItems.Remove(k);
            }
            return bestByKind;
        }

        float ScorePiece(ShopTrialModel.Piece piece)
        {
            var spec = FormationCampaignRules.Find(piece.Id);
            if (spec == null) return 0f;
            float score = spec.Cost * 12f + piece.Star * 22f;
            if (spec.Factions.Contains(PreferredFaction)) score += 16f;
            if (EquippedItems.TryGetValue(piece.Instance, out var items)) score += items.Count * 10f;
            return score;
        }

        void CraftAndAssignItems(List<ShopTrialModel.Piece> lineup)
        {
            if (lineup.Count == 0) return;

            // Combine component pairs into completed items
            while (UnassignedItems.Count(k => k.Length == 1) >= 2)
            {
                string first = UnassignedItems.First(k => k.Length == 1);
                UnassignedItems.Remove(first);
                string second = UnassignedItems.First(k => k.Length == 1);
                UnassignedItems.Remove(second);
                string combined = string.CompareOrdinal(first, second) <= 0 ? first + second : second + first;
                if (FormationCampaignRules.FindRecord(combined) != null)
                    UnassignedItems.Add(combined);
                else
                {
                    UnassignedItems.Add(first);
                    UnassignedItems.Add(second);
                    break;
                }
            }

            // Equip completed items first onto highest-value carry/tank
            var orderedTargets = lineup.OrderByDescending(ScorePiece).ToList();
            for (int i = UnassignedItems.Count - 1; i >= 0; i--)
            {
                string key = UnassignedItems[i];
                if (key.Length < 2) continue; // Keep single components until paired unless late game
                var receiver = orderedTargets.FirstOrDefault(p => (!EquippedItems.TryGetValue(p.Instance, out var list) || list.Count < 3));
                if (receiver == null) break;
                if (!EquippedItems.TryGetValue(receiver.Instance, out var slotList))
                {
                    slotList = new List<string>();
                    EquippedItems[receiver.Instance] = slotList;
                }
                slotList.Add(key);
                UnassignedItems.RemoveAt(i);
            }
        }

        FormationPvpRosterSnapshot BuildSnapshot(int round, PvpSide side, List<ShopTrialModel.Piece> lineup)
        {
            var occupied = new List<RectInt>();
            var unitSnaps = new List<FormationPvpUnitSnapshot>(lineup.Count);
            int carryInstance = lineup.OrderByDescending(ScorePiece).FirstOrDefault()?.Instance ?? 0;

            foreach (var p in lineup)
            {
                var spec = FormationCampaignRules.Find(p.Id);
                var cat = FormationUnitCatalog.Find(p.Id);
                if (spec == null || cat == null) continue;
                bool front = spec.Range <= 1.55f || spec.Size == "重";
                Vector2 anchor = PickPlacementAnchor(cat.Footprint, front, occupied);
                occupied.Add(FormationDeployment.Cells(anchor, cat.Footprint));

                EquippedItems.TryGetValue(p.Instance, out var items);
                unitSnaps.Add(new FormationPvpUnitSnapshot
                {
                    Instance = p.Instance,
                    CardId = p.Id,
                    ArtId = cat.ArtId,
                    Name = spec.Name,
                    Star = p.Star,
                    SpawnX = anchor.x,
                    SpawnY = anchor.y,
                    Items = items != null ? items.ToArray() : Array.Empty<string>(),
                    TalulahCost = Shop.Definition(p.Id).Cost,
                    TalulahEnhanced = Shop.TalulahEnhanced,
                    WisadelSkill = 3
                });
            }

            return new FormationPvpRosterSnapshot
            {
                PlayerName = Name,
                Side = (int)side,
                Round = round,
                Level = Shop.Level,
                Gold = Shop.Gold,
                TacticianHp = TacticianHp,
                WinStreak = WinStreak,
                LossStreak = LossStreak,
                MudrockXp = MudrockXp,
                CarryInstance = carryInstance,
                IberiaChoice = "狂信",
                Augments = Augments.ToArray(),
                Units = unitSnaps.ToArray()
            };
        }

        static Vector2 PickPlacementAnchor(Vector2Int footprint, bool frontline, List<RectInt> occupied)
        {
            int[] cols = frontline ? new[] { 8, 9, 7, 6, 5, 4, 3, 2, 1, 0 } : new[] { 2, 1, 3, 0, 4, 5, 6, 7, 8, 9 };
            int[] rows = { 3, 4, 2, 5, 1, 6, 0, 7 };
            foreach (int c in cols)
            {
                if (c + footprint.x > FormationBattleModel.DeploymentColumns) continue;
                foreach (int r in rows)
                {
                    if (r + footprint.y > FormationBattleModel.Height) continue;
                    var candidate = new Vector2(c, r);
                    if (FormationDeployment.TryCells(candidate, footprint, out var cells) &&
                        FormationDeployment.IsFree(cells, occupied))
                        return candidate;
                }
            }
            return Vector2.zero;
        }

        string RandomComponent() => ComponentKeys[rng.Next(ComponentKeys.Length)];

        string RandomCompletedItem()
        {
            var items = FormationCampaignRules.AllItems;
            return items[rng.Next(items.Length)].Id;
        }
    }
}
