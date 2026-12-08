using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationConsumableTests
    {
        static string Card(string id)=>FormationCampaignRules.Find(id).CardId;
        static FormationCampaignRun Fixture(params (string Id,int Star)[] roster)
        {
            var shop=new ShopTrialModel(FormationCampaignRules.AllUnits.Select(u=>new ShopTrialModel.Role{Id=u.CardId,Name=u.Name,Cost=u.Cost}),871);
            shop.EnableFormationEconomy();shop.Preset(roster.Select(p=>new ShopTrialModel.Piece{Id=Card(p.Id),Star=p.Star}),Array.Empty<string>(),8,0,100);
            var run=new FormationCampaignRun(shop,871);Resolve(run);return run;
        }
        static void Resolve(FormationCampaignRun run)
        {for(int i=0;run.HasBlockingChoice;i++){Assert.That(i,Is.LessThan(20));Assert.That(run.Choose(0).Success,Is.True);}}

        static ShopTrialModel.Result PreviewReforge(FormationCampaignRun run, int tool, int target, bool onPiece = false)
        {
            var method = typeof(FormationCampaignRun).GetMethod(onPiece ? "PreviewReforgePiece" : "PreviewReforge",
                BindingFlags.Instance | BindingFlags.NonPublic);
            return (ShopTrialModel.Result)method.Invoke(run, new object[] { tool, target });
        }

        [Test] public void CopierAddsExactlyOneCurrentOneStarCardWithoutGoldOrEquipmentDuplication()
        {
            var run=Fixture(("M17",2));var shop=run.Shop;var target=shop.Bench.Single();int initialItems=run.AllEquipment.Count;
            var gear=run.AddItem("AA");run.Equip(gear.Instance,target.Instance);var tool=run.AddItem(FormationCampaignRun.CopierKey);
            int gold=shop.Gold,stock=shop.Available(target.Id),copies=shop.Bench.Sum(p=>ShopTrialModel.Copies(p.Star));
            Assert.That(run.UseItem(tool.Instance,target.Instance).Success,Is.True);
            Assert.That(shop.Bench.Sum(p=>ShopTrialModel.Copies(p.Star)),Is.EqualTo(copies+1));Assert.That(shop.Bench.Any(p=>p.Star==1),Is.True);
            Assert.That(shop.Available(target.Id),Is.EqualTo(stock-1));Assert.That(shop.Gold,Is.EqualTo(gold));
            Assert.That(run.AllEquipment.Count,Is.EqualTo(initialItems+1));Assert.That(gear.Owner,Is.EqualTo(target.Instance));
            Assert.That(run.UseCopier(tool.Instance,target.Instance).Success,Is.False);shop.Validate();
        }
        [Test] public void FullBenchCopierCanMergeAndPreservesConsumedBodiesGear()
        {
            var ids=FormationCampaignRules.AllUnits.Where(u=>u.Id!="M17"&&u.Id!="TAL").Take(ShopSeatLayout.ReserveCapacity-2).Select(u=>(u.Id,1));
            var run=Fixture(new[]{("M17",1),("M17",1)}.Concat(ids).ToArray());var shop=run.Shop;
            var targets=shop.Bench.Where(p=>p.Id==Card("M17")).ToArray();var gear=run.AddItem("AA");run.Equip(gear.Instance,targets.Last().Instance);
            var result=run.UseCopier(run.AddItem(FormationCampaignRun.CopierKey).Instance,targets.Last().Instance);
            Assert.That(result.Success,Is.True);Assert.That(shop.Bench.Single(p=>p.Id==Card("M17")).Star,Is.EqualTo(2));
            Assert.That(gear.Owner,Is.EqualTo(result.Instance));Assert.That(shop.Bench.Count,Is.EqualTo(ShopSeatLayout.ReserveCapacity-1));shop.Validate();
        }
        [Test] public void FullBenchNonMergeFailsAtomicallyAndKeepsCopier()
        {
            var run=Fixture(FormationCampaignRules.AllUnits.Where(u=>u.Id!="TAL").Take(ShopSeatLayout.ReserveCapacity).Select(u=>(u.Id,1)).ToArray());var shop=run.Shop;
            var target=shop.Bench.First();var tool=run.AddItem(FormationCampaignRun.CopierKey);int stock=shop.Available(target.Id),gold=shop.Gold;
            var before=shop.Bench.Select(p=>(p.Instance,p.Id,p.Star)).ToArray();
            Assert.That(run.UseCopier(tool.Instance,target.Instance).Success,Is.False);
            Assert.That(shop.Bench.Select(p=>(p.Instance,p.Id,p.Star)),Is.EqualTo(before));Assert.That(shop.Available(target.Id),Is.EqualTo(stock));
            Assert.That(shop.Gold,Is.EqualTo(gold));Assert.That(run.Inventory.Contains(tool),Is.True);shop.Validate();
        }
        [Test] public void ExhaustedStockAndInvalidTargetDoNotConsumeOrQueueCopier()
        {
            var run=Fixture(("M28",1));var shop=run.Shop;var target=shop.Bench.Single();var tool=run.AddItem(FormationCampaignRun.CopierKey);
            while(shop.Available(target.Id)>0)Assert.That(shop.ReserveRewardCandidate(target.Id),Is.Not.Null);
            Assert.That(run.UseCopier(tool.Instance,target.Instance).Success,Is.False);Assert.That(run.PendingDeliveries,Is.Zero);
            Assert.That(run.UseCopier(tool.Instance,-1).Success,Is.False);Assert.That(run.Inventory.Contains(tool),Is.True);shop.Validate();
        }
        [Test] public void HighestStarCannotConsumeCopier()
        {
            var run=Fixture(("M17",4));var tool=run.AddItem(FormationCampaignRun.CopierKey);
            Assert.That(run.UseCopier(tool.Instance,run.Shop.Bench.Single().Instance).Success,Is.False);Assert.That(run.Inventory.Contains(tool),Is.True);
        }
        [TestCase(4)] [TestCase(5)] public void TalulahCopierFollowsCurrentCostAndCopiesOnlyOneBaseCard(int cost)
        {
            var run=Fixture(("TAL",1),("TAL",1));var shop=run.Shop;
            while(shop.Definition(shop.TalulahId).Cost<cost)
            {while(shop.PendingTalulahChoice==0)Assert.That(shop.Grant(shop.TalulahId).Success,Is.True);Assert.That(shop.ResolveTalulah(true).Success,Is.True);}
            var target=shop.Bench.First(p=>p.Id==shop.TalulahId);int before=shop.Bench.Sum(p=>ShopTrialModel.Copies(p.Star));
            Assert.That(run.UseCopier(run.AddItem(FormationCampaignRun.CopierKey).Instance,target.Instance).Success,Is.True);
            Assert.That(shop.Definition(shop.TalulahId).Cost,Is.EqualTo(cost));Assert.That(shop.Bench.Sum(p=>ShopTrialModel.Copies(p.Star)),Is.EqualTo(before+1));shop.Validate();
        }
        [Test] public void RemoverReturnsAllEquipmentIncludingBadgeWithoutChangingIdentityStacksOrRecipes()
        {
            var run=Fixture(("M17",1));var target=run.Shop.Bench.Single();var initial=run.Inventory.ToArray();
            var gear=new[]{run.AddItem("AA"),run.AddItem("EE"),run.AddItem("徽章:海嗣")};gear[1].Stacks=7;
            foreach(var item in gear)Assert.That(run.Equip(item.Instance,target.Instance).Success,Is.True);
            var tool=run.AddItem(FormationCampaignRun.RemoverKey);var result=run.UseItem(tool.Instance,target.Instance);
            Assert.That(result.Success,Is.True);Assert.That(result.Value,Is.EqualTo(3));Assert.That(run.Equipment(target.Instance),Is.Empty);
            Assert.That(run.Inventory,Is.EquivalentTo(initial.Concat(gear)));Assert.That(gear[1].Stacks,Is.EqualTo(7));Assert.That(gear.Select(i=>i.Key),Is.EqualTo(new[]{"AA","EE","徽章:海嗣"}));
            Assert.That(run.UseRemover(tool.Instance,target.Instance).Success,Is.False);
        }
        [Test] public void EmptyOrInvalidRemoverTargetRetainsToolAndCannotEquipConsumables()
        {
            var run=Fixture(("M17",1));int target=run.Shop.Bench.Single().Instance;var tool=run.AddItem(FormationCampaignRun.RemoverKey);
            Assert.That(run.UseRemover(tool.Instance,target).Success,Is.False);Assert.That(run.UseRemover(tool.Instance,-1).Success,Is.False);
            Assert.That(run.Inventory.Contains(tool),Is.True);Assert.That(run.Equip(tool.Instance,target).Success,Is.False);
            Assert.That(run.Equip(run.AddItem(FormationCampaignRun.CopierKey).Instance,target).Success,Is.False);
        }
        [Test] public void FreeUnequipDirectTransfersAndCrossOwnerCombinationCannotBypassRemover()
        {
            var run=Fixture(("M17",1),("M16",1));var a=run.Shop.Bench[0];var b=run.Shop.Bench[1];
            var first=run.AddItem("A");var second=run.AddItem("B");run.Equip(first.Instance,a.Instance);run.Equip(second.Instance,b.Instance);
            Assert.That(run.Unequip(first.Instance).Success,Is.False);Assert.That(run.Equip(first.Instance,b.Instance).Success,Is.False);
            Assert.That(run.Combine(first.Instance,second.Instance).Success,Is.False);Assert.That(first.Owner,Is.EqualTo(a.Instance));
            run.AddItem(FormationCampaignRun.RemoverKey);Assert.That(run.Unequip(first.Instance).Success,Is.True);Assert.That(first.Owner,Is.Zero);
            Assert.That(run.Equip(first.Instance,b.Instance).Success,Is.True);
        }
        [Test] public void SellingReturnsGearWithoutToolAndRemoverReturnsEquippedGear()
        {
            var run=Fixture(("M17",1));int target=run.Shop.Bench.Single().Instance;
            foreach(var key in new[]{"AA","AB","AC"})run.Equip(run.AddItem(key).Instance,target);
            int gold=run.Shop.Gold,population=run.Shop.PopulationCap;
            Assert.That(run.UseRemover(run.AddItem(FormationCampaignRun.RemoverKey).Instance,target).Success,Is.True);
            Assert.That(run.Shop.PopulationCap,Is.EqualTo(population));Assert.That(run.Shop.Gold,Is.EqualTo(gold));
            foreach(var item in run.Inventory.ToArray())run.Equip(item.Instance,target);
            Assert.That(run.Shop.Gold,Is.EqualTo(gold));Assert.That(run.Shop.Sell(target).Success,Is.True);run.OnShopChanged();
            Assert.That(run.AllEquipment.All(i=>i.Owner==0),Is.True);run.Shop.Validate();
        }
        [Test]
        public void SecondPlaneEntryDropsOneOfEachToolEvenWhenOwnedAndFullBenchCanClaimThem()
        {
            var run = Fixture(("M17", 1));
            var toolKeys = new[] { FormationCampaignRun.RemoverKey, FormationCampaignRun.ReforgerKey };
            foreach (string key in toolKeys) run.AddItem(key);

            while (run.CurrentNode.Id != "2-1")
            {
                Resolve(run);
                if (!run.NodeSettled) Assert.That(run.SettleBattle(true, 1, 3, 0, false), Is.Not.Null);
                Assert.That(run.PendingBalls.Any(drop => FormationCampaignRun.IsEquipmentTool(drop.Component)), Is.False);
                Assert.That(run.AdvanceNode(), Is.True);
            }

            int ReserveCount() => run.Shop.Bench.Count(piece => !run.Shop.IsLineupInstance(piece.Instance));
            foreach (var unit in FormationCampaignRules.AllUnits.Where(unit => unit.Id != "TAL"))
            {
                if (ReserveCount() >= ShopSeatLayout.ReserveCapacity) break;
                if (run.Shop.Available(unit.CardId) > 0 && !run.Shop.Bench.Any(piece => piece.Id == unit.CardId))
                    Assert.That(run.Shop.Grant(unit.CardId).Success, Is.True);
            }
            Assert.That(ReserveCount(), Is.EqualTo(ShopSeatLayout.ReserveCapacity));
            Assert.That(run.BeginBall(run.PendingBalls.First(drop => drop.Component == null).Id), Is.Null);
            foreach (string key in toolKeys)
            {
                var drop = run.PendingBalls.Single(item => item.Component == key);
                Assert.That(drop.Node, Is.EqualTo("2-1"));
                Assert.That(run.Inventory.Count(item => item.Key == key), Is.EqualTo(1));
                Assert.That(run.BeginBall(drop.Id)?.Items, Is.EqualTo(new[] { key }));
                Assert.That(run.BeginBall(drop.Id), Is.Null);
                Assert.That(run.CompleteBall(drop.Id)?.Items, Is.EqualTo(new[] { key }));
                Assert.That(run.Inventory.Count(item => item.Key == key), Is.EqualTo(2));
                Assert.That(run.CompleteBall(drop.Id), Is.Null);
            }
            foreach (string id in new[] { "2-6", "3-6" })
            {
                int index = Array.FindIndex(FormationCampaignRules.Nodes, node => node.Id == id);
                typeof(FormationCampaignRun).GetProperty("NodeIndex").SetValue(run, index);
                Assert.That(run.SettleBattle(true, 1, 3, 0, false), Is.Not.Null);
                Assert.That(run.PendingBalls.Any(drop => FormationCampaignRun.IsEquipmentTool(drop.Component)), Is.False);
            }
        }

        [TestCase("A")]
        [TestCase("EE")]
        public void ReforgerReplacesOneUnwornItemWithDifferentEquipmentOfTheSameGrade(string key)
        {
            var run = Fixture(("M17", 1));
            var original = run.AddItem(key);
            original.Stacks = 6;
            var tool = run.AddItem(FormationCampaignRun.ReforgerKey);
            var spare = run.AddItem(FormationCampaignRun.ReforgerKey);
            var inventory = run.Inventory.ToArray();
            var options = original.Key.Length == 1 ? FormationCampaignRules.AllComponents : FormationCampaignRules.AllItems;

            Assert.That(PreviewReforge(run, tool.Instance, original.Instance).Success, Is.True);
            Assert.That(run.Inventory, Is.EqualTo(inventory));

            var result = run.UseReforger(tool.Instance, original.Instance);
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value, Is.EqualTo(1));
            var replacement = run.Inventory.Single(item => item.Instance == result.Instance);
            Assert.That(replacement.Key, Is.Not.EqualTo(original.Key));
            Assert.That(replacement.Key, Is.EqualTo(result.Id));
            Assert.That(options.Select(option => option.Id), Does.Contain(replacement.Key));
            Assert.That(replacement.Stacks, Is.Zero);
            Assert.That(run.Inventory, Is.EquivalentTo(inventory.Except(new[] { original, tool }).Append(replacement)));
            Assert.That(run.UseReforger(spare.Instance, original.Instance).Success, Is.False);
            Assert.That(run.Inventory, Does.Contain(spare));
        }

        [Test]
        public void ReforgerOnRoleReturnsAllReplacementsAndLeavesBadgeAndOtherWearersIntact()
        {
            var run = Fixture(("M17", 1), ("M16", 1));
            var wearer = run.Shop.Bench.First(piece => piece.Id == Card("M17"));
            var other = run.Shop.Bench.First(piece => piece.Id == Card("M16"));
            var component = run.AddItem("A");
            var advanced = run.AddItem("EE");
            var badge = run.AddItem("徽章:海嗣");
            var unrelated = run.AddItem("FF");
            foreach (var item in new[] { component, advanced, badge })
                Assert.That(run.Equip(item.Instance, wearer.Instance).Success, Is.True);
            Assert.That(run.Equip(unrelated.Instance, other.Instance).Success, Is.True);
            var tool = run.AddItem(FormationCampaignRun.ReforgerKey);
            var before = run.Inventory.ToArray();

            Assert.That(PreviewReforge(run, tool.Instance, wearer.Instance, onPiece: true).Success, Is.True);
            Assert.That(run.Equipment(wearer.Instance), Is.EquivalentTo(new[] { component, advanced, badge }));
            var result = run.UseItem(tool.Instance, wearer.Instance);
            Assert.That(result.Success, Is.True);
            Assert.That(result.Value, Is.EqualTo(2));
            Assert.That(result.Instance, Is.EqualTo(wearer.Instance));
            var replacements = run.Inventory.Except(before).ToArray();
            Assert.That(replacements.Select(item => item.Key.Length), Is.EquivalentTo(new[] { 1, 2 }));
            Assert.That(replacements.Single(item => item.Key.Length == 1).Key, Is.Not.EqualTo(component.Key));
            Assert.That(replacements.Single(item => item.Key.Length == 2).Key, Is.Not.EqualTo(advanced.Key));
            Assert.That(run.Equipment(wearer.Instance), Is.EqualTo(new[] { badge }));
            Assert.That(run.Equipment(other.Instance), Is.EqualTo(new[] { unrelated }));
            Assert.That(run.AllEquipment.Intersect(new[] { component, advanced, tool }), Is.Empty);
        }

        [Test]
        public void ReforgerRetainsToolAndGearForInvalidTargetsAndWhileBattleIsLocked()
        {
            var run = Fixture(("M17", 1));
            int wearer = run.Shop.Bench.Single().Instance;
            var tool = run.AddItem(FormationCampaignRun.ReforgerKey);
            var badge = run.AddItem("徽章:海嗣");
            var gem = run.AddItem("赤宝石");
            var crown = run.AddItem("CROWN");
            var pieceComponent = run.AddItem("A");
            var inventoryComponent = run.AddItem("B");
            var items = run.AllEquipment.ToArray();
            Assert.That(run.Equip(badge.Instance, wearer).Success, Is.True);
            Assert.That(run.UseReforgerOnPiece(tool.Instance, wearer).Success, Is.False);
            Assert.That(run.Equip(pieceComponent.Instance, wearer).Success, Is.True);

            foreach (var invalid in new[] { tool, badge, gem, crown, pieceComponent })
            {
                Assert.That(PreviewReforge(run, tool.Instance, invalid.Instance).Success, Is.False);
                Assert.That(run.UseReforger(tool.Instance, invalid.Instance).Success, Is.False);
            }
            Assert.That(run.UseReforgerOnPiece(tool.Instance, -1).Success, Is.False);
            Assert.That(run.Equip(tool.Instance, wearer).Success, Is.False);
            run.LockBattleLineup();
            Assert.That(PreviewReforge(run, tool.Instance, inventoryComponent.Instance).Success, Is.False);
            Assert.That(run.UseReforger(tool.Instance, inventoryComponent.Instance).Success, Is.False);
            Assert.That(PreviewReforge(run, tool.Instance, wearer, onPiece: true).Success, Is.False);
            Assert.That(run.UseReforgerOnPiece(tool.Instance, wearer).Success, Is.False);
            Assert.That(run.AllEquipment, Is.EqualTo(items));
            Assert.That(run.Equipment(wearer), Is.EqualTo(new[] { badge, pieceComponent }));
        }
        [Test]
        public void ReforgingDoesNotChangeSeededRewardRollsOrEquipmentBudget()
        {
            var baseline = Fixture(("M17", 1));
            var reforged = Fixture(("M17", 1));
            var original = reforged.AddItem("A", countBudget: false);
            var tool = reforged.AddItem(FormationCampaignRun.ReforgerKey);
            Assert.That(reforged.UseReforger(tool.Instance, original.Instance).Success, Is.True);

            string[] RewardContents(FormationCampaignRun run)
            {
                Assert.That(run.SettleBattle(true, 1, 3, 0, false), Is.Not.Null);
                Assert.That(run.AdvanceNode(), Is.True);
                Assert.That(run.SettleBattle(true, 1, 3, 0, false), Is.Not.Null);
                return run.PendingBalls.Select(drop =>
                {
                    var payout = run.BeginBall(drop.Id);
                    Assert.That(payout, Is.Not.Null);
                    return $"{drop.Node}/{drop.Color}/{drop.Component}/{payout.Gold}/{payout.Refreshes}/" +
                        string.Join(",", payout.Items) + "/" +
                        string.Join(",", payout.Recruits.Select(recruit => $"{recruit.CardId}:{recruit.Star}"));
                }).ToArray();
            }
            Assert.That(RewardContents(reforged), Is.EqualTo(RewardContents(baseline)));
        }

        [Test] public void CopiedNinthCardPromotesToThreeStarWithoutRemovedForesightLayers()
        {
            FormationBalanceV09.Select(FormationBalanceV09.Variant.B);
            try
            {
                var run=Fixture(("M17",2),("M17",2),("M17",1),("M17",1),("M16",1),("B05",1));
                var target=run.Shop.Bench.First(p=>p.Id==Card("M17"));
                Assert.That(run.UseCopier(run.AddItem(FormationCampaignRun.CopierKey).Instance,target.Instance).Success,Is.True);
                Assert.That(run.Shop.Bench.Single(p=>p.Id==target.Id).Star,Is.EqualTo(3));Assert.That(run.Economy.ForesightLayers,Is.Zero);
            }
            finally{FormationBalanceV09.Select(FormationBalanceV09.Variant.Baseline);}
        }
        [Test] public void DuplicateRecipeOnWearerCombinesDirectlyIntoSecondAdvancedCopy()
        {
            var run=Fixture(("M17",1));int owner=run.Shop.Bench.Single().Instance;
            var a=run.AddItem("A");var b=run.AddItem("A");var advanced=run.AddItem("AA");
            foreach(var item in new[]{a,b,advanced})Assert.That(run.Equip(item.Instance,owner).Success,Is.True);
            Assert.That(run.Combine(a.Instance,b.Instance).Success,Is.True);
            Assert.That(run.Equipment(owner).Count(item=>item.Key=="AA"),Is.EqualTo(2));
        }

        [Test]
        public void ConsumablesLoadPackagedEquipmentStyleTextures()
        {
            var lookup = typeof(FormationBattleController).GetMethod("SupplyItemArt", BindingFlags.Static | BindingFlags.NonPublic);
            var artType = typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.FormationConsumableArt");
            var glyphMethod = artType?.GetMethod("RemoverGlyph", BindingFlags.Static | BindingFlags.NonPublic);

            var remover = (Texture2D)lookup.Invoke(null, new object[] { FormationCampaignRun.RemoverKey });
            var reforger = (Texture2D)lookup.Invoke(null, new object[] { FormationCampaignRun.ReforgerKey });
            var copier = (Texture2D)lookup.Invoke(null, new object[] { FormationCampaignRun.CopierKey });
            var glyph = (Texture2D)glyphMethod?.Invoke(null, null);

            Assert.That(remover, Is.Not.Null);
            Assert.That(reforger, Is.Not.Null);
            Assert.That(copier, Is.Not.Null);
            Assert.That(remover.name, Is.EqualTo("equipment-remover"));
            Assert.That(reforger.name, Is.EqualTo("equipment-reforger"));
            Assert.That(copier.name, Is.EqualTo("equipment-duplicator"));
            Assert.That(remover, Is.SameAs(glyph));
            foreach (var tex in new[] { remover, reforger, copier })
            {
                Assert.That(tex.width, Is.EqualTo(256), tex.name);
                Assert.That(tex.height, Is.EqualTo(256), tex.name);
            }
        }
    }
}
