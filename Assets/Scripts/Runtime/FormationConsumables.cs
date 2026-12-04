using System;
using System.Linq;

namespace YesterdayConvoy
{
    public sealed partial class FormationCampaignRun
    {
        public const string CopierKey = "复制器", RemoverKey = "拆卸器", ReforgerKey = "重铸炉";
        readonly Random reforgeRandom;

        public static bool IsEquipmentTool(string key) => key == RemoverKey || key == ReforgerKey;
        public static bool IsConsumable(string key) => key == CopierKey || IsEquipmentTool(key);

        public ShopTrialModel.Result UseItem(int itemInstance,int pieceInstance)
        {
            var item=items.FirstOrDefault(i=>i.Instance==itemInstance);
            return item?.Key switch
            {
                CopierKey => UseCopier(itemInstance, pieceInstance),
                RemoverKey => UseRemover(itemInstance, pieceInstance),
                ReforgerKey => UseReforgerOnPiece(itemInstance, pieceInstance),
                _ => Equip(itemInstance, pieceInstance)
            };
        }
        public ShopTrialModel.Result UseRemover(int itemInstance,int pieceInstance)
        {
            if(HasBlockingChoice||OpeningRewardsPending)return Fail("请先完成待选事项");
            var item=items.FirstOrDefault(i=>i.Instance==itemInstance&&i.Key==RemoverKey&&i.Owner==0);
            var piece=shop.Bench.FirstOrDefault(p=>p.Instance==pieceInstance);
            if(item==null||piece==null)return Fail("拆卸器或目标不存在");
            var worn=Equipment(pieceInstance).ToArray();
            if(worn.Length==0)return Fail("目标没有装备，拆卸器已保留");
            AchievementTracker?.RecordRemoval(worn);
            foreach(var gear in worn)gear.Owner=0;
            items.Remove(item);OnShopChanged();
            return new ShopTrialModel.Result{Success=true,Instance=pieceInstance,Id=piece.Id,Value=worn.Length,
                Message=$"已卸下{shop.Definition(piece.Id).Name}的{worn.Length}件装备，消耗1个拆卸器"};
        }
        void PreserveCopiedMergeEquipment(int[] oldOwners,int survivor)
        {
            var consumed=oldOwners.Where(owner=>!shop.Bench.Any(p=>p.Instance==owner)).ToArray();
            foreach(var gear in items.Where(i=>consumed.Contains(i.Owner)).ToArray())
            {
                gear.Owner=0;
                // Keep legal equipment on the promoted body; excess/duplicate gear returns to inventory.
                Equip(gear.Instance,survivor);
            }
        }
        static FormationCampaignRules.DataRecord[] ReforgePool(string key)
        {
            if (FormationCampaignRules.AllComponents.Any(component => component.Id == key))
                return FormationCampaignRules.AllComponents;
            return FormationCampaignRules.AllItems.Any(item => item.Id == key)
                ? FormationCampaignRules.AllItems
                : null;
        }

        ShopTrialModel.Result ValidateReforger(int toolInstance, out ItemInstance tool)
        {
            tool = null;
            if (V08BattleLocked || Finished || NodeSettled || CurrentNode.Kind == "补给")
                return Fail("只能在战前整备时重铸");
            if (HasBlockingChoice || OpeningRewardsPending)
                return Fail("请先完成待选事项");
            tool = items.Find(item => item.Instance == toolInstance && item.Key == ReforgerKey && item.Owner == 0);
            return tool == null ? Fail("没有可用的重铸炉") : Ok(null);
        }

        ShopTrialModel.Result ValidateReforge(int toolInstance, int itemInstance, out ItemInstance tool, out ItemInstance target)
        {
            target = null;
            var validation = ValidateReforger(toolInstance, out tool);
            if (!validation.Success) return validation;
            target = items.Find(item => item.Instance == itemInstance);
            if (target == null || target.Owner != 0)
                return Fail("请选择物品栏中的装备");
            if (ReforgePool(target.Key) == null)
                return Fail("只能重铸普通基础或进阶装备");
            return Ok($"将{target.Name}换为不同的同档装备");
        }

        internal ShopTrialModel.Result PreviewReforge(int toolInstance, int itemInstance) =>
            ValidateReforge(toolInstance, itemInstance, out _, out _);

        public ShopTrialModel.Result UseReforger(int toolInstance, int itemInstance)
        {
            var validation = ValidateReforge(toolInstance, itemInstance, out var tool, out var target);
            if (!validation.Success) return validation;
            var replacement = ReforgeItems(tool, new[] { target }).Single();
            return new ShopTrialModel.Result
            {
                Success = true, Instance = replacement.Instance, Id = replacement.Key, Value = 1,
                Message = $"已将{target.Name}重铸为{replacement.Name}"
            };
        }

        ShopTrialModel.Result ValidateReforgePiece(int toolInstance, int pieceInstance,
            out ItemInstance tool, out ShopTrialModel.Piece piece, out ItemInstance[] targets)
        {
            piece = null;
            targets = Array.Empty<ItemInstance>();
            var validation = ValidateReforger(toolInstance, out tool);
            if (!validation.Success) return validation;
            piece = shop.Bench.FirstOrDefault(entry => entry.Instance == pieceInstance);
            if (piece == null) return Fail("重铸目标不存在");
            targets = Equipment(pieceInstance).Where(item => ReforgePool(item.Key) != null).ToArray();
            return targets.Length == 0
                ? Fail("目标没有可重铸的普通装备")
                : Ok($"重铸{targets.Length}件普通装备，并放回装备栏");
        }

        internal ShopTrialModel.Result PreviewReforgePiece(int toolInstance, int pieceInstance) =>
            ValidateReforgePiece(toolInstance, pieceInstance, out _, out _, out _);

        public ShopTrialModel.Result UseReforgerOnPiece(int toolInstance, int pieceInstance)
        {
            var validation = ValidateReforgePiece(toolInstance, pieceInstance, out var tool, out var piece, out var targets);
            if (!validation.Success) return validation;
            ReforgeItems(tool, targets);
            return new ShopTrialModel.Result
            {
                Success = true, Instance = pieceInstance, Id = piece.Id, Value = targets.Length,
                Message = $"已重铸{shop.Definition(piece.Id).Name}的{targets.Length}件装备，并放回装备栏"
            };
        }

        ItemInstance[] ReforgeItems(ItemInstance tool, ItemInstance[] targets)
        {
            var keys = targets.Select(item =>
            {
                var candidates = ReforgePool(item.Key).Where(candidate => candidate.Id != item.Key).ToArray();
                return candidates[reforgeRandom.Next(candidates.Length)].Id;
            }).ToArray();

            items.Remove(tool);
            foreach (var target in targets) items.Remove(target);
            return keys.Select(key => AddItem(key, countBudget: false)).ToArray();
        }

        void DropEquipmentTool(string key)
        {
            var payout = new BallPayout();
            payout.items.Add(key);
            pendingBalls.Add(new RewardDrop(++ballSequence, CurrentNode.Id, "", payout, key));
        }
    }
    public sealed partial class FormationShopSession
    {
        public ShopTrialModel.Result UseItem(int itemInstance,int pieceInstance)
        {
            if(!CanShop||Run==null)return Unavailable();
            SavePositions(model);
            var result=Run.UseItem(itemInstance,pieceInstance);
            if(result.Success)Synchronize();
            return result;
        }

        public ShopTrialModel.Result UseReforger(int toolInstance, int itemInstance)
        {
            if (!CanShop || Run == null) return Unavailable();
            SavePositions(model);
            var result = Run.UseReforger(toolInstance, itemInstance);
            if (result.Success) Synchronize();
            return result;
        }
    }
}
