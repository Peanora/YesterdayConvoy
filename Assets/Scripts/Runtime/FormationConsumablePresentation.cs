using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>Packaged 256x256 transparent consumable icons under Resources/UI/FormationSupplies/Items.</summary>
    static class FormationConsumableArt
    {
        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();

        internal static Texture2D RemoverGlyph() => Icon(FormationCampaignRun.RemoverKey);

        public static Texture2D Icon(string key)
        {
            if (icons.TryGetValue(key, out var cached) && cached != null) return cached;
            string asset = key switch
            {
                FormationCampaignRun.CopierKey => "equipment-duplicator",
                FormationCampaignRun.ReforgerKey => "equipment-reforger",
                FormationCampaignRun.RemoverKey => "equipment-remover",
                _ => null
            };
            if (asset == null) return null;
            var icon = Resources.Load<Texture2D>("UI/FormationSupplies/Items/" + asset);
            icons[key] = icon;
            return icon;
        }
    }
    public sealed partial class FormationBattleController
    {
        double consumableUsedAt=-100;
        Rect consumableTarget;
        string consumableUsedKey;
        readonly List<(string Key,int Slot)> consumableFlights=new List<(string,int)>();

        internal ShopTrialModel.Result UseFormationItem(int itemInstance,int pieceInstance,Vector2 origin)
        {
            var item=Campaign?.Inventory.FirstOrDefault(i=>i.Instance==itemInstance);
            string key=item?.Key;
            EnsureOriginalShop();
            var snapshot=approvedShop.CaptureShopFlowSnapshot();
            var removed = key == FormationCampaignRun.RemoverKey
                ? Campaign.Equipment(pieceInstance).Select(gear => gear.Instance).ToHashSet() : null;
            var oldInventory = key == FormationCampaignRun.ReforgerKey
                ? EquipmentRailInventory.Select(gear => gear.Instance).ToHashSet() : null;
            var result=ShopAction(()=>Session.UseItem(itemInstance,pieceInstance),key==FormationCampaignRun.CopierKey,origin);
            if(!result.Success)
                PlayFormationUiSound(FormationUiSound.Reject);
            else if(FormationCampaignRun.IsConsumable(key))
            {
                BeginConsumableFeedback(key, snapshot.Bounds.TryGetValue(pieceInstance, out var bounds)
                    ? bounds : new Rect(origin - Vector2.one * 24, Vector2.one * 48));
                if (key == FormationCampaignRun.CopierKey)
                {
                    if (result.FinalStar >= 3) PlayFormationUiSound(FormationUiSound.StarUp3);
                    else if (result.FinalStar == 2) PlayFormationUiSound(FormationUiSound.StarUp2);
                }
                if (removed != null || oldInventory != null)
                {
                    var inventory = EquipmentRailInventory;
                    for (int slot = 0; slot < inventory.Count; slot++)
                    {
                        var gear = inventory[slot];
                        if (removed?.Contains(gear.Instance) == true || oldInventory?.Contains(gear.Instance) == false)
                            consumableFlights.Add((gear.Key, slot));
                    }
                    if (oldInventory != null && consumableFlights.Count > 0)
                        RevealEquipmentSlot(consumableFlights[^1].Slot);
                }
            }
            return result;
        }

        internal ShopTrialModel.Result UseFormationReforger(int toolInstance, int targetInstance, Vector2 origin)
        {
            var result = Session.UseReforger(toolInstance, targetInstance);
            CampaignAction(result);
            if (!result.Success)
            {
                PlayFormationUiSound(FormationUiSound.Reject);
                return result;
            }

            BeginConsumableFeedback(FormationCampaignRun.ReforgerKey, new Rect(origin - Vector2.one * 20, Vector2.one * 40));
            var inventory = EquipmentRailInventory;
            for (int slot = 0; slot < inventory.Count; slot++)
            {
                var gear = inventory[slot];
                if (gear.Instance != result.Instance) continue;
                RevealEquipmentSlot(slot);
                consumableFlights.Add((gear.Key, slot));
                break;
            }
            return result;
        }

        void BeginConsumableFeedback(string key, Rect target)
        {
            consumableUsedAt = Time.unscaledTimeAsDouble;
            consumableUsedKey = key;
            consumableTarget = target;
            consumableFlights.Clear();
            if (key == FormationCampaignRun.RemoverKey) PlayFormationUiSound(FormationUiSound.ConsumableRemover);
            else if (key == FormationCampaignRun.ReforgerKey) PlayFormationUiSound(FormationUiSound.ConsumableReforger);
            else if (key == FormationCampaignRun.CopierKey) PlayFormationUiSound(FormationUiSound.ConsumableDuplicator);
        }

        void DrawConsumableFeedback()
        {
            float age=(float)(Time.unscaledTimeAsDouble-consumableUsedAt);
            if(age<0||age>.8f)return;
            float t=age/.8f;Color before=GUI.color;
            GUI.color=new Color(1,1,1,1-t);
            Rect frame=consumableTarget;frame.xMin-=6+10*t;frame.xMax+=6+10*t;
            frame.yMin-=6+10*t;frame.yMax+=6+10*t;
            Color accent = consumableUsedKey switch
            {
                FormationCampaignRun.CopierKey => new Color(.35f, .86f, 1),
                FormationCampaignRun.ReforgerKey => new Color(1, .56f, .36f),
                _ => OperationsGold
            };
            ApprovedUi.Border(frame, accent, 2);
            foreach (var flight in consumableFlights)
            {
                Vector2 point = Vector2.Lerp(consumableTarget.center, EquipmentFlightTarget(flight.Slot), Mathf.SmoothStep(0, 1, t));
                point.y -= Mathf.Sin(t * Mathf.PI) * 48;
                DrawSupplyItem(new Rect(point - Vector2.one * 19, Vector2.one * 38), flight.Key);
            }
            GUI.color=before;
        }
    }
}
