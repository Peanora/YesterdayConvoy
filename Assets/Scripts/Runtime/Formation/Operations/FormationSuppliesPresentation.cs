using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Dictionary<string, Texture2D> SupplyTextures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, string> OrbKeys = new Dictionary<string, string>
        {
            {"白", "white"}, {"蓝", "blue"}, {"金", "gold"}, {"彩", "prismatic"}
        };
        static readonly Rect RewardChoiceRect = new Rect(1104, 88, 94, 22);
        static readonly Rect RewardPageRect = new Rect(1104, 116, 94, 22);
        static readonly Rect EquipmentCombinationRect = new Rect(780, 190, 414, 280);
        static readonly string[] EquipmentRecipeMaterials = FormationCampaignRules.AllComponents
            .Select(component => component.Id).Concat(new[] { "赤宝石", "蓝宝石" }).ToArray();
        const float EquipmentTileWidth = 47, EquipmentTileHeight = 44, EquipmentTilePitch = 50;
        const float EquipmentRecipeRowHeight = 38, EquipmentRecipeHeadingHeight = 29;
        const float EquipmentRailRight = 1253;
        const int EquipmentRows = 6, EquipmentColumnsPerPage = 14, EquipmentPageCapacity = EquipmentRows * EquipmentColumnsPerPage;
        int equipmentPage;
        bool CompactEquipmentRail => MarketVisible || ShopPanelTransitioning;
        float EquipmentRailTop => CompactEquipmentRail ? FormationMarketRect.yMax + 5 : 120;
        float EquipmentRowPitch => CompactEquipmentRail ? EquipmentTileHeight + 1 : EquipmentTilePitch;
        IReadOnlyList<FormationCampaignRun.ItemInstance> EquipmentRailInventory =>
            Campaign?.AllEquipment.Where(IsEquipmentRailItem).ToArray() ?? Array.Empty<FormationCampaignRun.ItemInstance>();
        int EquipmentRailItemCount => Campaign?.AllEquipment.Count(IsEquipmentRailItem) ?? 0;
        int EquipmentCount => EquipmentRailItemCount + PendingGroundRewardItems;
        int EquipmentPageCount => Mathf.Max(1, (EquipmentCount + EquipmentPageCapacity - 1) / EquipmentPageCapacity);
        int EquipmentFirst => Mathf.Min(equipmentPage, EquipmentPageCount - 1) * EquipmentPageCapacity;
        int EquipmentColumnCount => Mathf.Clamp((EquipmentCount - EquipmentFirst + EquipmentRows - 1) / EquipmentRows, 1, EquipmentColumnsPerPage);
        float EquipmentRailLeft => EquipmentRailRight - EquipmentTileWidth - (EquipmentColumnCount - 1) * EquipmentTilePitch;
        Rect EquipmentPageRect => CompactEquipmentRail
            ? new Rect(VisibleScoutRect.x - 142, VisibleScoutRect.center.y - 10, 132, 19)
            : new Rect(EquipmentRailRight - 132, EquipmentRailTop + EquipmentRows * EquipmentTilePitch - 4, 132, 19);
        Vector2 equipmentPointerStart, equipmentPointer;
        int equipmentPressedItem, equipmentCombinationFirst, equipmentCombinationSecond;
        bool equipmentDragging;
        EquipmentTransfer equipmentTransfer;

        const float EquipmentSettleSeconds = .185f, EquipmentReturnSeconds = .19f;
        const float EquipmentConfirmSeconds = .95f, EquipmentRejectSeconds = .65f;
        static readonly Vector2 EquipmentCarryOffset = new Vector2(-35, -21);
        static readonly Color EquipmentReady = new Color(.55f, .93f, .80f);
        static readonly Color EquipmentRejected = new Color(1f, .64f, .54f);
        static readonly Color EquipmentLanded = new Color(1f, .82f, .49f);

        sealed class EquipmentTransfer
        {
            public FormationCampaignRun.ItemInstance Item;
            public int Owner;
            public bool Equipped;
            public string Reason;
            public Vector2 From, ReturnTo;
            public double Started;
            public float Age => (float)(Time.unscaledTimeAsDouble - Started);
        }

        internal (int Item, int Owner, bool Equipped) FormationEquipmentFeedback => equipmentTransfer == null
            ? default : (equipmentTransfer.Item.Instance, equipmentTransfer.Owner, equipmentTransfer.Equipped);

        internal (int Owner, bool Allowed, string Message) FormationEquipmentHover
        {
            get
            {
                if (!equipmentDragging || !CanUseEquipmentTiles || !CanTrade) return default;
                int owner = FormationEquipmentDropTarget(equipmentPointer);
                if (owner == 0) return default;
                var item = Campaign.Inventory.FirstOrDefault(entry => entry.Instance == equipmentPressedItem);
                if (item == null) return default;
                if (item.Key == FormationCampaignRun.ReforgerKey)
                {
                    var reforge = Campaign.PreviewReforgePiece(item.Instance, owner);
                    return (owner, reforge.Success, reforge.Message);
                }
                if (FormationCampaignRun.IsConsumable(item.Key)) return default;
                var result = Campaign.PreviewEquip(equipmentPressedItem, owner);
                return (owner, result.Success, result.Message);
            }
        }
        int inspectedEquipment;
        double equipmentDetailsOpenedAt;
        Rect equipmentDetailsAnchor;
        Vector2 equipmentDetailsScroll;
        string equipmentRecipeItemKey;
        Vector2 equipmentRecipeItemScroll;
        FormationCampaignRun rewardPresentationRun;
        int rewardHistorySelected = -1;
        bool rewardHistoryOpen;

        static bool IsEquipmentRailItem(FormationCampaignRun.ItemInstance item) => item.Owner == 0 &&
            !FormationCampaignRun.IsEquipmentTool(item.Key);

        internal static Rect FormationEquipmentToolRect(string key) => key switch
        {
            FormationCampaignRun.RemoverKey => new Rect(1240, 81, 32, 36),
            FormationCampaignRun.ReforgerKey => new Rect(1204, 81, 32, 36),
            _ => Rect.zero
        };

        static string FixedEquipmentToolAt(Vector2 point)
        {
            if (FormationEquipmentToolRect(FormationCampaignRun.RemoverKey).Contains(point))
                return FormationCampaignRun.RemoverKey;
            return FormationEquipmentToolRect(FormationCampaignRun.ReforgerKey).Contains(point)
                ? FormationCampaignRun.ReforgerKey : null;
        }

        internal int FormationEquipmentToolCount(string key) =>
            Campaign?.AllEquipment.Count(item => item.Owner == 0 && item.Key == key) ?? 0;

        internal static Texture2D SupplyItemArt(string key)
        {
            if(FormationCampaignRun.IsConsumable(key))return FormationConsumableArt.Icon(key);
            string population=key=="CROWN"?"v08-crown":key=="AEGIS"?"v08-shield":key=="CLOAK"?"v08-cloak":null;
            if(population!=null)
            {
                if(!SupplyTextures.TryGetValue(population,out var picture))
                {picture=Resources.Load<Texture2D>("UI/Synergies/"+population);SupplyTextures[population]=picture;}
                return picture;
            }

            string trait = FormationCampaignRun.BadgeTrait(key);
            if (trait != null)
            {
                string name = FormationCampaignRules.FindRecord(trait)?.Name;
                string id = SynergyBadgePresentation.IconId(name);
                return id == null ? null : SupplyArt("Badges/" + id) ?? SynergyBadgePresentation.IconFor(name);
            }

            string item = key switch
            {
                "赤宝石" => "red-gem",
                "蓝宝石" => "blue-gem",
                { Length: <= 2 } => key,
                _ => null
            };
            return item == null ? null : SupplyArt("Items/" + item);
        }

        internal static Texture2D SupplyOrbArt(string color)
            => color != null && OrbKeys.TryGetValue(color, out var id) ? SupplyArt("Orbs/" + id) : null;

        static Texture2D SupplyArt(string path)
        {
            if (!SupplyTextures.TryGetValue(path, out var texture))
            {
                texture = Resources.Load<Texture2D>("UI/FormationSupplies/" + path);
                SupplyTextures[path] = texture;
            }
            return texture;
        }

        void TickFormationRewards(float delta)
        {
            if (!ReferenceEquals(rewardPresentationRun, Campaign))
            {
                rewardPresentationRun = Campaign;
                ClearGroundRewards();
                groundRewardPage = 0;
                rewardHistoryOpen = false;
                rewardHistorySelected = -1;
                equipmentPage = 0;
                CancelFormationEquipmentInteraction();
                CloseFormationEquipmentDetails();
                campaignSelectedItem = campaignCombineItem = campaignSelectedPiece = 0;
            }
            if (!CanUseEquipmentTiles)
            {
                CancelFormationEquipmentInteraction();
                CloseFormationEquipmentDetails();
            }
            else if (inspectedEquipment > 0 && InspectedEquipment == null) CloseFormationEquipmentDetails();
            if (equipmentTransfer is { } transfer && transfer.Age >= (transfer.Equipped
                ? EquipmentSettleSeconds + EquipmentConfirmSeconds : EquipmentReturnSeconds + EquipmentRejectSeconds))
                equipmentTransfer = null;
            TickGroundRewards(delta);
        }

        bool FormationSupplyBlocksPoint(Vector2 point) => Campaign != null &&
            (Campaign.PendingRewardChoices>0 && RewardChoiceRect.Contains(point) ||
             GroundRewardPages>1 && RewardPageRect.Contains(point) ||
             FormationGuideCraftBlocksPoint(point) || EquipmentTileAt(point)!=null || EquipmentPageCount > 1 && EquipmentPageRect.Contains(point) ||
             Model.Phase == FormationPhase.Preparation && FixedEquipmentToolAt(point) != null ||
             FormationEquipmentDetailsRect.Contains(point) ||
             EquipmentCombinationPending && EquipmentCombinationRect.Contains(point) ||
             rewardHistoryOpen && RewardHistoryRect.Contains(point));

        bool CanUseEquipmentTiles => Campaign != null && Model.Phase == FormationPhase.Preparation &&
            !CampaignInteractionBlocked && !formationMenuOpen && !shopOddsVisible && !rewardHistoryOpen;

        internal bool EquipmentCombinationPending => equipmentCombinationFirst > 0;

        FormationCampaignRun.ItemInstance InspectedEquipment => inspectedEquipment == 0 ? null :
            Campaign?.AllEquipment.FirstOrDefault(item => item.Instance == inspectedEquipment);

        internal int FormationInspectedItemId => CanUseEquipmentTiles && InspectedEquipment != null ? inspectedEquipment : 0;

        internal (string Material, string Result, bool Available)[] FormationEquipmentRecipeRows
        {
            get
            {
                var item = InspectedEquipment;
                if (!CanUseEquipmentTiles || item == null || !EquipmentRecipeMaterials.Contains(item.Key))
                    return Array.Empty<(string, string, bool)>();

                var inventory = Campaign.Inventory;
                return EquipmentRecipeMaterials.Select(material =>
                {
                    string result = FormationCampaignRun.CombinationKey(item.Key, material);
                    var partner = inventory.FirstOrDefault(candidate => candidate.Instance != item.Instance && candidate.Key == material);
                    return (Material: material, Result: result,
                        Available: partner != null && FormationEquipmentRecipeHighlights(partner.Instance));
                }).Where(row => row.Result != null).ToArray();
            }
        }

        internal bool FormationEquipmentRecipeHighlights(int itemInstance)
        {
            if (!CanUseEquipmentTiles || !CanTrade || EquipmentCombinationPending) return false;
            int source = equipmentDragging ? equipmentPressedItem : inspectedEquipment;
            return PreviewEquipmentPair(source, itemInstance, out _);
        }

        internal string FormationRecipeInspectedKey => FormationInspectedItemId == 0 ? null : equipmentRecipeItemKey;

        internal bool OpenFormationRecipeItem(string key)
        {
            if (key == null || !FormationEquipmentRecipeRows.Any(recipe => recipe.Material == key || recipe.Result == key))
                return false;
            equipmentRecipeItemKey = key;
            equipmentRecipeItemScroll = Vector2.zero;
            return true;
        }

        bool CloseFormationRecipeItem()
        {
            if (equipmentRecipeItemKey == null) return false;
            equipmentRecipeItemKey = null;
            equipmentRecipeItemScroll = Vector2.zero;
            return true;
        }

        internal Rect FormationEquipmentDetailsRect
        {
            get
            {
                if (!CanUseEquipmentTiles || InspectedEquipment is not { } item) return Rect.zero;
                const float preferredWidth = 450, gap = 8;
                float top = MarketVisible || ShopPanelTransitioning ? FormationMarketRect.yMax + gap : 85;
                float bottom = FormationStartRect.yMin - gap;
                float height = Mathf.Min(EquipmentRecipeMaterials.Contains(item.Key) ? 476 : 232, bottom - top);
                float rightEdge = (FormationCampaignRun.IsEquipmentTool(item.Key) ? equipmentDetailsAnchor.xMin : EquipmentRailLeft) - gap;
                float leftEdge = FormationTraitSidebarRect.xMax + gap;
                float width = item.Owner > 0 ? preferredWidth : Mathf.Min(preferredWidth, rightEdge - leftEdge);
                float x = rightEdge - width;
                if (item.Owner > 0 && FormationInspectionAvailable)
                {
                    var role = FormationInspectionRect;
                    var character = FormationInspectionTarget;
                    float left = Mathf.Min(role.xMin, character.xMin) - gap - width;
                    float right = Mathf.Max(role.xMax, character.xMax) + gap;
                    if (formationInspectionFromTrait)
                        x = role.xMax + gap;
                    else if (left >= leftEdge && (right + width > rightEdge || character.center.x > role.center.x))
                        x = left;
                    else if (role.xMax + gap + width <= rightEdge)
                        x = Mathf.Min(right, rightEdge - width);
                    else x = right;
                }
                return new Rect(Mathf.Clamp(x, leftEdge, 1280 - width - gap),
                    Mathf.Clamp(equipmentDetailsAnchor.y, top, bottom - height), width, height);
            }
        }

        bool CloseFormationEquipmentDetails()
        {
            if (inspectedEquipment == 0) return false;
            inspectedEquipment = 0;
            CloseFormationRecipeItem();
            equipmentDetailsScroll = Vector2.zero;
            return true;
        }

        internal void ToggleFormationEquipmentDetails(int itemInstance, Rect anchor)
        {
            if (!CanUseEquipmentTiles) return;
            int previous = inspectedEquipment;
            CloseFormationEquipmentDetails();
            if (previous == itemInstance) return;
            var item = Campaign.AllEquipment.FirstOrDefault(entry => entry.Instance == itemInstance);
            if (item == null || item.Owner != 0 && item.Owner != formationInspectedInstance) return;
            CancelFormationDrag();
            CloseFormationRouteDetails();
            if (item.Owner == 0) CloseFormationTraitDetails();
            inspectedEquipment = item.Instance;
            equipmentDetailsAnchor = anchor;
            equipmentDetailsOpenedAt = Time.unscaledTimeAsDouble;
        }

        internal bool CancelFormationEquipmentInteraction()
        {
            bool handled = equipmentPressedItem > 0 || EquipmentCombinationPending;
            equipmentPressedItem = equipmentCombinationFirst = equipmentCombinationSecond = 0;
            equipmentRecommendedCombination = null;
            equipmentDragging = false;
            equipmentTransfer = null;
            return handled;
        }

        internal bool CancelFormationEquipmentDrag()
        {
            if (!equipmentDragging || !CanUseEquipmentTiles) return false;
            var item = Campaign.Inventory.FirstOrDefault(entry => entry.Instance == equipmentPressedItem);
            CancelFormationEquipmentInteraction();
            if (item != null) StartEquipmentTransfer(item, 0, false, null);
            return true;
        }

        void StartEquipmentTransfer(FormationCampaignRun.ItemInstance item, int owner, bool equipped, string reason)
        {
            equipmentTransfer = new EquipmentTransfer
            {
                Item = item, Owner = owner, Equipped = equipped, Reason = reason,
                From = equipmentPointer + EquipmentCarryOffset,
                ReturnTo = equipmentPointerStart,
                Started = Time.unscaledTimeAsDouble
            };
        }

        internal bool ProcessFormationEquipmentPointer(EventType type, Vector2 point)
        {
            if (!CanUseEquipmentTiles) return false;
            if (type == EventType.MouseDown)
            {
                if (EquipmentCombinationPending && EquipmentCombinationRect.Contains(point)) return false;
                CancelFormationEquipmentInteraction();
                if (FormationTraitBlocksPoint(point) || FormationInspectionBlocksPoint(point) ||
                    OperationsBlocksPoint(point) || FormationEquipmentDetailsRect.Contains(point)) return false;
                string fixedTool = FixedEquipmentToolAt(point);
                var pressed = fixedTool == null ? EquipmentTileAt(point) :
                    Campaign.AllEquipment.FirstOrDefault(item => item.Owner == 0 && item.Key == fixedTool);
                if (pressed == null)
                {
                    if (fixedTool == null) return false;
                    CancelFormationDrag();
                    notice = "当前没有" + FormationCampaignRun.ItemName(fixedTool);
                    return true;
                }
                CloseFormationInspection();
                CloseFormationRouteDetails();
                CloseFormationTraitDetails();
                equipmentPressedItem = pressed.Instance;
                equipmentPointerStart = equipmentPointer = point;
                CancelFormationDrag();
                return true;
            }
            if (equipmentPressedItem == 0) return false;
            equipmentPointer = point;
            equipmentDragging |= Vector2.Distance(point, equipmentPointerStart) > 6;
            if (equipmentDragging) CloseFormationEquipmentDetails();
            if (type == EventType.MouseUp)
            {
                int source = equipmentPressedItem;
                bool dragged = equipmentDragging;
                equipmentPressedItem = 0;
                equipmentDragging = false;
                var item = Campaign.Inventory.FirstOrDefault(entry => entry.Instance == source);
                if (item == null) return true;
                var target = EquipmentTileAt(point);
                if (!dragged)
                {
                    if (target?.Instance == source)
                        ToggleFormationEquipmentDetails(source, EquipmentTileOnScreen(EquipmentTileIndex(point)));
                    else if (FormationCampaignRun.IsEquipmentTool(item.Key) && FormationEquipmentToolRect(item.Key).Contains(point))
                        ToggleFormationEquipmentDetails(source, FormationEquipmentToolRect(item.Key));
                }
                else if (target != null && item.Key == FormationCampaignRun.ReforgerKey && CanTrade)
                {
                    var result = UseFormationReforger(source, target.Instance, point);
                    if (!result.Success) StartEquipmentTransfer(item, 0, false, result.Message);
                }
                else if (target != null && PreviewEquipmentPair(source, target.Instance, out _))
                {
                    equipmentCombinationFirst = source;
                    equipmentCombinationSecond = target.Instance;
                    equipmentRecommendedCombination = FindFormationGuideCraft(source, target.Instance);
                }
                else if (dragged)
                {
                    int owner = target == null && CanTrade ? FormationEquipmentDropTarget(point) : 0;
                    if (owner > 0)
                    {
                        if (FormationCampaignRun.IsConsumable(item.Key))
                        {
                            var result = UseFormationItem(source, owner, point);
                            if (!result.Success) StartEquipmentTransfer(item, 0, false, result.Message);
                        }
                        else
                        {
                            var result = Campaign.Equip(source, owner);
                            CampaignAction(result);
                            PlayFormationUiSound(result.Success ? FormationUiSound.EquipBase : FormationUiSound.Reject);
                            StartEquipmentTransfer(item, owner, result.Success, result.Success ? null : result.Message);
                        }
                    }
                    else StartEquipmentTransfer(item, 0, false, null);
                }
            }
            return true;
        }

        int FormationEquipmentDropTarget(Vector2 point)
        {
            if (FormationSupplyBlocksPoint(point) || FormationTraitBlocksPoint(point) ||
                FormationInspectionBlocksPoint(point) || OperationsBlocksPoint(point)) return 0;
            if (FindFormationReserveSeat(point, out int seat)) return Session.Seats.At(false, seat);
            int overflow = FormationOverflowSeatAt(point);
            if (overflow >= 0) return Session.Seats.At(false, overflow);
            return FormationUnitAt(point)?.Instance ?? 0;
        }

        bool PreviewEquipmentPair(int first,int second,out string key)
        {
            key = null;
            if (first == second || first <= 0 || second <= 0) return false;
            var equipment = Campaign.AllEquipment;
            return equipment.Any(item => item.Owner == 0 && item.Instance == first) &&
                equipment.Any(item => item.Owner == 0 && item.Instance == second) &&
                Campaign.PreviewCombination(first,second,out key).Success;
        }

        internal bool ConfirmFormationEquipmentCombination()
        {
            if (!CanUseEquipmentTiles || !EquipmentCombinationPending ||
                !PreviewEquipmentPair(equipmentCombinationFirst,equipmentCombinationSecond,out _))
            {
                CancelFormationEquipmentInteraction();
                return false;
            }
            var recommended = equipmentRecommendedCombination;
            int equipped = 0;
            var result = recommended is { } craft
                ? ApplyFormationGuideCraft(craft, out equipped)
                : Campaign.Combine(equipmentCombinationFirst, equipmentCombinationSecond);
            CancelFormationEquipmentInteraction();
            CampaignAction(result);
            PlayFormationUiSound(result.Success ? FormationUiSound.EquipCraft : FormationUiSound.Reject);
            guideCraftFrame = -1;

            if (result.Success && recommended is { } worn)
            {
                var item = Campaign.Equipment(worn.Owner).FirstOrDefault(entry => entry.Instance == equipped);
                if (item != null)
                {
                    equipmentPointer = EquipmentCombinationRect.center - EquipmentCarryOffset;
                    StartEquipmentTransfer(item, worn.Owner, true, null);
                }
            }
            return result.Success;
        }

        Rect EquipmentTileOnScreen(int index)
        {
            int visible = index - EquipmentFirst;
            return new Rect(EquipmentRailRight - EquipmentTileWidth - (visible / EquipmentRows) * EquipmentTilePitch,
                EquipmentRailTop + (visible % EquipmentRows) * EquipmentRowPitch, EquipmentTileWidth, EquipmentTileHeight);
        }

        Vector2 EquipmentFlightTarget(int index)
        {
            int visible = Mathf.Clamp(index, EquipmentFirst, EquipmentFirst + EquipmentPageCapacity - 1);
            return EquipmentTileOnScreen(visible).center;
        }

        int EquipmentTileIndex(Vector2 point)
        {
            int column = Mathf.FloorToInt((EquipmentRailRight - point.x) / EquipmentTilePitch);
            int row = Mathf.FloorToInt((point.y - EquipmentRailTop) / EquipmentRowPitch);
            return column >= 0 && column < EquipmentColumnCount && row >= 0 && row < EquipmentRows
                ? EquipmentFirst + column * EquipmentRows + row : -1;
        }

        FormationCampaignRun.ItemInstance EquipmentTileAt(Vector2 point)
        {
            int index = EquipmentTileIndex(point);
            if (index < 0) return null;
            var inventory = EquipmentRailInventory;
            return index < inventory.Count && EquipmentTileOnScreen(index).Contains(point) ? inventory[index] : null;
        }

        internal bool TryEquipmentTilePoint(int itemInstance,out Vector2 point)
        {
            point = default;
            if (Campaign == null) return false;
            var item = Campaign.AllEquipment.FirstOrDefault(entry => entry.Instance == itemInstance && entry.Owner == 0);
            if (item == null) return false;
            if (FormationCampaignRun.IsEquipmentTool(item.Key))
            {
                point = FormationEquipmentToolRect(item.Key).center;
                return true;
            }
            var inventory = EquipmentRailInventory;
            for (int index = 0; index < inventory.Count; index++)
            {
                if (inventory[index].Instance != itemInstance) continue;
                if (index < EquipmentFirst || index >= EquipmentFirst + EquipmentPageCapacity) return false;
                point = EquipmentTileOnScreen(index).center;
                return true;
            }
            return false;
        }

        internal void RevealEquipmentSlot(int index)
        {
            equipmentPage = Mathf.Max(0, index / EquipmentPageCapacity);
        }

        void OpenFormationInventory()
        {
            if (Model.Phase != FormationPhase.Preparation) return;
            CancelFormationEquipmentInteraction();
            SetMarketVisible(false);
            CloseFormationTraitDetails();
            CloseFormationInspection();
            CloseFormationRouteDetails();
            CloseCampaignPanels();
            campaignInventoryOpen = true;
            campaignItemScroll = Vector2.zero;
            campaignSelectedItem = 0;
            campaignCombineItem = 0;
        }

        bool OpenFormationRewardHistory()
        {
            if (Campaign == null || CombatViewActive || Campaign.HasBlockingChoice || Campaign.BallRewards.Count == 0)
                return false;
            CancelFormationEquipmentInteraction();
            CloseCampaignPanels();
            CloseFormationTraitDetails();
            CloseFormationInspection();
            CloseFormationRouteDetails();
            SetMarketVisible(false);
            rewardHistoryOpen = true;
            rewardHistorySelected = Campaign.BallRewards.Count - 1;
            return true;
        }

        void DrawSupplyItem(Rect rect, string key)
        {
            var art = SupplyItemArt(key);
            if (art != null)
            {
                GUI.DrawTexture(rect, art, ScaleMode.ScaleToFit, true);
                return;
            }
            string symbol = key == "赤宝石" ? "◆" : key == "蓝宝石" ? "◆" : key == "复制器" ? "▣" : "?";
            Color color = key == "赤宝石" ? new Color(.94f, .44f, .43f) :
                key == "蓝宝石" ? new Color(.39f, .76f, 1f) : TraitInk;
            TraitLabel(rect, symbol, Mathf.Clamp(Mathf.RoundToInt(rect.height * .58f), 10, 25), color, true, TextAnchor.MiddleCenter);
        }

        void DrawEquippedItemSlot(Rect slot, FormationCampaignRun.ItemInstance item, bool active = false, bool onPaper = false)
        {
            if (onPaper)
            {
                Fill(slot, new Color32(229, 214, 183, 255));
                ApprovedUi.Border(slot, active ? FormationPrint.Red : FormationPrint.Rule);
            }
            else if (Event.current.type == EventType.Repaint)
            {
                var well = FormationHudChrome.RecessedWell("equip-mini-well", 36, 36, 2f, 5f, 2f, 5f,
                    active ? (Color)FormationHudChrome.WarmGold : new Color(0.45f, 0.56f, 0.74f, 0.75f));
                FormationHudChrome.DrawTinted(slot, well, Color.white);
            }
            if (item != null)
                DrawSupplyItem(new Rect(slot.x + 2, slot.y + 2, slot.width - 4, slot.height - 4), item.Key);
        }

        static (Vector2 Origin, float Size) BoardEquipmentStrip(Vector2 label)
            => (label + new Vector2(27, -6), 18);

        static (Vector2 Origin, float Size) ReserveEquipmentStrip(Rect reserve, int seat)
        {
            bool regular = seat < ShopSeatLayout.ReserveCapacity;
            return (reserve.position + new Vector2(4, regular ? 37 : 33), regular ? 17 : 12);
        }

        static Rect EquipmentStripSlot((Vector2 Origin, float Size) strip, int index)
            => new Rect(strip.Origin.x + (strip.Size + 2) * index, strip.Origin.y, strip.Size, strip.Size);

        void DrawEquippedItemStrip(int owner, (Vector2 Origin, float Size) strip)
        {
            if (Campaign == null || owner == shopDragInstance && DragPreviewVisible) return;
            var equipment = Campaign.Equipment(owner);
            for (int index = 0; index < equipment.Count; index++)
            {
                var item = equipment[index];
                bool incoming = equipmentTransfer is { Equipped: true } transfer && transfer.Item == item &&
                    transfer.Age < EquipmentSettleSeconds;
                DrawEquippedItemSlot(EquipmentStripSlot(strip, index), incoming ? null : item);
            }
        }

        static Color BallAccent(string color) => color switch
        {
            "蓝" => new Color(.37f, .69f, 1),
            "金" => new Color(1, .77f, .36f),
            "彩" => new Color(.65f, .95f, .89f),
            _ => new Color(.87f, .92f, .96f)
        };

        static string BallRewardText(FormationCampaignRun.BallReward ball)
        {
            var rewards = new List<string>();
            if (ball.Gold != 0) rewards.Add("金币 +" + ball.Gold);
            if (ball.Refreshes != 0) rewards.Add("刷新券 +" + ball.Refreshes);
            rewards.AddRange(ball.Items.GroupBy(k => k).Select(group =>
                FormationCampaignRun.ItemName(group.Key) + (group.Count() > 1 ? " ×" + group.Count() : "")));
            if (ball.Recruit != null) rewards.Add(ball.Recruit);
            if (ball.Choice != null) rewards.Add(ball.Choice + "（待选）");
            return string.Join(" · ", rewards);
        }

        static Color SupplySlotRimColor(string key)
        {
            if (FormationCampaignRun.BadgeTrait(key) != null || key == "赤宝石" || key == "蓝宝石")
                return new Color32(158, 120, 232, 255);
            if (FormationCampaignRun.IsConsumable(key) || FormationCampaignRun.IsEquipmentTool(key))
                return FormationHudChrome.TechCyan;
            if (key != null && key.Length == 2)
                return FormationHudChrome.WarmGold;
            return FormationHudChrome.SlateEdge;
        }

        void DrawFormationSupplies()
        {
            if (Campaign == null) return;
            DrawRewardControls();
            if (Model.Phase == FormationPhase.Preparation)
            {
                DrawFormationEquipmentTool(FormationCampaignRun.ReforgerKey);
                DrawFormationEquipmentTool(FormationCampaignRun.RemoverKey);
            }
            var inventory = EquipmentRailInventory;
            equipmentPage = Mathf.Min(equipmentPage, EquipmentPageCount - 1);
            if (EquipmentPageCount > 1)
            {
                var page = EquipmentPageRect;
                bool prevEnabled = GUI.enabled;
                GUI.enabled = prevEnabled && equipmentPage > 0;
                if (EconomyButton(new Rect(page.x, page.y, 25, page.height), "‹", "上一页",
                    new Color32(24, 34, 54, 240), FormationHudChrome.IvoryText, 12))
                    equipmentPage = Mathf.Max(0, equipmentPage - 1);
                GUI.enabled = prevEnabled;
                OperationsLabel(page, $"{equipmentPage + 1}/{EquipmentPageCount}", 11,
                    FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                GUI.enabled = prevEnabled && equipmentPage + 1 < EquipmentPageCount;
                if (EconomyButton(new Rect(page.xMax - 25, page.y, 25, page.height), "›", "下一页",
                    new Color32(24, 34, 54, 240), FormationHudChrome.IvoryText, 12))
                    equipmentPage = Mathf.Min(EquipmentPageCount - 1, equipmentPage + 1);
                GUI.enabled = prevEnabled;
            }
            int first = EquipmentFirst;
            int selected = FormationInspectedItemId;
            var slotWell = FormationHudChrome.RecessedWell("equip-tile-well", 94, 88, 3f, 10f, 3f, 10f);
            var slotBorder = FormationHudChrome.ChamferBorder("equip-tile-border", 94, 88, 3f, 10f, 3f, 10f, 2.8f);
            for (int i = first; i < inventory.Count && i < first + EquipmentPageCapacity; i++)
            {
                var slot = EquipmentTileOnScreen(i);
                var item = inventory[i];
                bool hovered = GUI.enabled && slot.Contains(Event.current.mousePosition);
                bool highlight = item.Instance == equipmentPressedItem || item.Instance == equipmentCombinationFirst ||
                    item.Instance == equipmentCombinationSecond || item.Instance == selected;
                bool compatible = FormationEquipmentRecipeHighlights(item.Instance);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(slot, slotWell, hovered ? new Color(1.15f, 1.22f, 1.35f, 1f) : Color.white);
                    Color rim = highlight ? (Color)FormationHudChrome.CrimsonAccent
                        : compatible ? FormationHudChrome.TechCyan
                        : hovered ? FormationHudChrome.WarmGoldLight
                        : SupplySlotRimColor(item.Key);
                    FormationHudChrome.DrawTinted(slot, slotBorder, rim);
                    if (compatible)
                    {
                        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5.2f);
                        FormationHudChrome.DrawTinted(slot, slotBorder, new Color(0.45f, 0.88f, 1f, pulse));
                    }
                }
                Color previous = GUI.color;
                if ((equipmentDragging && item.Instance == equipmentPressedItem) || equipmentTransfer is { Equipped: false } returning &&
                    returning.Item == item && returning.Age < EquipmentReturnSeconds)
                    GUI.color *= new Color(1, 1, 1, .28f);
                DrawSupplyItem(new Rect(slot.x + 4, slot.y + 3, 39, 38), item.Key);
                GUI.color = previous;
                GUI.Label(slot, new GUIContent(string.Empty, item.Name), GUIStyle.none);
            }
            DrawFormationGuideCraftHint();
        }

        void DrawFormationEquipmentTool(string key)
        {
            var slot = FormationEquipmentToolRect(key);
            int count = FormationEquipmentToolCount(key);
            var pressed = Campaign.AllEquipment.FirstOrDefault(item => item.Instance == equipmentPressedItem);
            var selected = InspectedEquipment;
            bool highlight = pressed?.Key == key || selected?.Key == key;
            bool hovered = GUI.enabled && slot.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var well = FormationHudChrome.RecessedWell("equip-tool-well", 64, 72, 3f, 8f, 3f, 8f);
                var border = FormationHudChrome.ChamferBorder("equip-tool-border", 64, 72, 3f, 8f, 3f, 8f, 2.5f);
                FormationHudChrome.DrawTinted(slot, well, hovered ? new Color(1.16f, 1.22f, 1.34f, 1f) : Color.white);
                Color rim = highlight ? (Color)FormationHudChrome.CrimsonAccent
                    : hovered ? FormationHudChrome.WarmGoldLight
                    : count > 0 ? FormationHudChrome.TechCyan : FormationHudChrome.SlateEdge;
                FormationHudChrome.DrawTinted(slot, border, rim);
            }
            Color previous = GUI.color;
            if (count == 0 || equipmentDragging && pressed?.Key == key && count == 1)
                GUI.color *= new Color(1, 1, 1, .36f);
            DrawSupplyItem(new Rect(slot.x + 3, slot.y + 3, 26, 26), key);
            GUI.color = previous;

            var badge = new Rect(slot.x + 11, slot.yMax - 15, 19, 13);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(badge, FormationHudChrome.Pill("tool-count-pill", 38, 26, 4f),
                    count == 0 ? new Color(0.08f, 0.11f, 0.18f, 0.90f) : new Color(0.14f, 0.42f, 0.72f, 0.96f));
            TraitLabel(badge, count.ToString(), 10,
                count == 0 ? FormationHudChrome.DimText : FormationHudChrome.IvoryText,
                true, TextAnchor.MiddleCenter);
            GUI.Label(slot, new GUIContent(string.Empty, FormationCampaignRun.ItemName(key)), GUIStyle.none);
        }

        void DrawFormationEquipmentOverlay()
        {
            if (!CanUseEquipmentTiles) return;
            DrawConsumableFeedback();
            if (EquipmentCombinationPending)
            {
                if (PreviewEquipmentPair(equipmentCombinationFirst,equipmentCombinationSecond,out string key))
                    DrawEquipmentCombination(key, equipmentCombinationFirst, equipmentCombinationSecond, true,
                        equipmentRecommendedCombination);
                else CancelFormationEquipmentInteraction();
                return;
            }
            DrawFormationEquipmentDetails();
            if (Event.current.type != EventType.Repaint) return;
            if (!equipmentDragging)
            {
                DrawFormationEquipmentTransfer();
                return;
            }

            var source = Campaign.Inventory.FirstOrDefault(item => item.Instance == equipmentPressedItem);
            if (source == null) return;
            var target = EquipmentTileAt(equipmentPointer);
            if (source.Key == FormationCampaignRun.ReforgerKey && CanTrade)
            {
                if (target != null)
                {
                    var preview = Campaign.PreviewReforge(source.Instance, target.Instance);
                    DrawEquipmentReforgePreview(EquipmentTileOnScreen(EquipmentTileIndex(equipmentPointer)),
                        null, preview.Success, preview.Message);
                }
                else
                {
                    var hover = FormationEquipmentHover;
                    if (hover.Owner > 0 && TryEquipmentOwnerLayout(hover.Owner, out var bounds, out var fighter, out _))
                        DrawEquipmentReforgePreview(bounds, fighter, hover.Allowed, hover.Message);
                }
            }
            else if (target != null && PreviewEquipmentPair(source.Instance, target.Instance, out string combined))
                DrawEquipmentCombination(combined, source.Instance, target.Instance, false,
                    FindFormationGuideCraft(source.Instance, target.Instance));
            else
            {
                var hover = FormationEquipmentHover;
                if (hover.Owner > 0)
                    DrawEquipmentWearPreview(source, hover.Owner, hover.Allowed ? null : hover.Message, false);
            }
            DrawEquipmentToken(equipmentPointer + EquipmentCarryOffset, 42, source.Key, EquipmentLanded);
        }

        void DrawEquipmentReforgePreview(Rect bounds, FormationFighter fighter, bool allowed, string message)
        {
            DrawEquipmentTargetCorners(bounds, fighter, allowed ? EquipmentReady : EquipmentRejected);
            const float width = 266, gap = 8;
            float x = Mathf.Clamp(bounds.xMin - width - gap, FormationTraitSidebarRect.xMax + gap,
                EquipmentRailLeft - width - gap);
            float top = MarketVisible || ShopPanelTransitioning ? FormationMarketRect.yMax + gap : BoardInputRect.yMin;
            var body = new GUIContent(message);
            Color accent = allowed ? (Color)FormationHudChrome.TechCyan : FormationHudChrome.CrimsonAccent;
            var style = TraitText(14, FormationHudChrome.IvoryText, false, TextAnchor.UpperLeft);
            style.wordWrap = true;
            float bodyHeight = Mathf.Max(16, style.CalcHeight(body, width - 20));
            float height = bodyHeight + 41;
            float y = bounds.yMin >= FormationBenchRect.yMin ? bounds.yMin - height - gap : bounds.yMin;
            var panel = new Rect(x, Mathf.Clamp(y, top, FormationBenchRect.yMin - height - gap), width, height);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(panel,
                    FormationHudChrome.NavyConsoleBezel("equip-reforge-panel", 266, 96, 4f, 10f, 4f, 10f, goldCorners: false), Color.white);
            Fill(new Rect(panel.x + 1, panel.y + 4, 3, panel.height - 8), accent);
            TraitLabel(new Rect(panel.x + 10, panel.y + 4, width - 20, 25),
                allowed ? "松手重铸" : "无法重铸", 16, accent, true);
            GUI.Label(new Rect(panel.x + 10, panel.y + 32, width - 20, bodyHeight), body, style);
        }

        void DrawFormationEquipmentTransfer()
        {
            var transfer = equipmentTransfer;
            if (transfer == null) return;
            float age = transfer.Age;
            if (!transfer.Equipped)
            {
                if (transfer.Owner > 0)
                    DrawEquipmentWearPreview(transfer.Item, transfer.Owner, transfer.Reason, false);
                if (age < EquipmentReturnSeconds)
                {
                    var destination = TryEquipmentTilePoint(transfer.Item.Instance, out var rail) ? rail : transfer.ReturnTo;
                    float t = Mathf.Clamp01(age / EquipmentReturnSeconds);
                    float ease = 1 - Mathf.Pow(1 - t, 3);
                    DrawEquipmentToken(Vector2.Lerp(transfer.From, destination, ease), Mathf.Lerp(42, 35, ease),
                        transfer.Item.Key, EquipmentLanded);
                }
                return;
            }

            if (!TryEquipmentOwnerLayout(transfer.Owner, out _, out _, out var strip)) return;
            var equipment = Campaign.Equipment(transfer.Owner);
            int index = 0;
            while (index < equipment.Count && equipment[index] != transfer.Item) index++;
            if (index >= equipment.Count) return;
            var slot = EquipmentStripSlot(strip, index);
            if (age < EquipmentSettleSeconds)
            {
                float t = Mathf.Clamp01(age / EquipmentSettleSeconds);
                float ease = 1 - Mathf.Pow(1 - t, 3);
                var point = Vector2.Lerp(transfer.From, slot.center, ease);
                point.y -= 20 * Mathf.Sin(ease * Mathf.PI);
                DrawEquipmentToken(point, Mathf.Lerp(42, slot.width, ease), transfer.Item.Key, EquipmentLanded);
                return;
            }
            DrawEquipmentWearPreview(transfer.Item, transfer.Owner, null, true);
            float burst = Mathf.Clamp01((age - EquipmentSettleSeconds) / .34f);
            if (burst < 1)
            {
                var halo = slot;
                halo.xMin -= 2 + burst * 9; halo.xMax += 2 + burst * 9;
                halo.yMin -= 2 + burst * 9; halo.yMax += 2 + burst * 9;
                var glow = new Color(EquipmentLanded.r, EquipmentLanded.g, EquipmentLanded.b, 1 - burst);
                Fill(slot, new Color(1, .89f, .57f, .40f * (1 - burst)));
                ApprovedUi.Border(halo, glow, 2);
            }
        }

        void DrawEquipmentToken(Vector2 point, float size, string key, Color color)
        {
            var rect = new Rect(point.x - size / 2, point.y - size / 2, size, size);
            if (Event.current.type == EventType.Repaint)
            {
                var well = FormationHudChrome.RecessedWell("equip-token-well", 84, 84, 4f, 10f, 4f, 10f, color);
                FormationHudChrome.DrawTinted(rect, well, Color.white);
            }
            DrawSupplyItem(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), key);
        }

        bool TryEquipmentOwnerLayout(int owner, out Rect bounds, out FormationFighter fighter,
            out (Vector2 Origin, float Size) strip)
        {
            bounds = FormationPieceRect(owner);
            fighter = null;
            strip = default;
            var seat = Session.Seats.For(owner);
            if (!seat.HasValue || bounds.width <= 0) return false;
            if (!seat.Value.Lineup)
            {
                strip = ReserveEquipmentStrip(bounds, seat.Value.Index);
                return true;
            }
            fighter = Model.Units.FirstOrDefault(unit => unit.Instance == owner);
            if (fighter == null) return false;
            strip = BoardEquipmentStrip(FormationWorldLabelPoint(fighter));
            return true;
        }

        void DrawEquipmentWearPreview(FormationCampaignRun.ItemInstance item, int owner, string reason, bool equipped)
        {
            if (!TryEquipmentOwnerLayout(owner, out var bounds, out var fighter, out _)) return;
            var accent = equipped ? EquipmentLanded : reason == null ? EquipmentReady : EquipmentRejected;
            Color panelAccent = reason != null ? (Color)FormationHudChrome.CrimsonAccent : equipped ? FormationHudChrome.WarmGold : FormationHudChrome.TechCyan;
            DrawEquipmentTargetCorners(bounds, fighter, accent);
            bool pending = !equipped && reason == null;
            var equipment = Campaign.EquipmentWithIncoming(owner, pending ? item : null);
            const float width = 284, gap = 8;
            float right = Mathf.Max(FormationTraitSidebarRect.xMax + width + gap, EquipmentRailLeft - gap);
            var explanation = reason ?? CampaignItemDescription(item.Key) ?? string.Empty;
            int newline = explanation.IndexOf('\n');
            if (newline >= 0) explanation = explanation.Substring(0, newline);
            var description = new GUIContent(explanation);
            var style = TraitText(14, reason == null ? (Color)FormationHudChrome.IvoryText : panelAccent, false, TextAnchor.UpperLeft);
            style.wordWrap = true;
            float height = 77 + Mathf.Max(17, style.CalcHeight(description, width - 22));
            float x = fighter == null ? bounds.xMin : bounds.xMax + gap + width <= right
                ? bounds.xMax + gap : bounds.xMin - width - gap;
            float top = MarketVisible || ShopPanelTransitioning ? FormationMarketRect.yMax + gap : BoardInputRect.yMin + gap;
            float y = fighter == null ? bounds.yMin - height - gap : bounds.yMin;
            var panel = new Rect(Mathf.Clamp(x, fighter == null ? FormationBenchRect.xMin : FormationTraitSidebarRect.xMax + gap,
                    right - width), Mathf.Clamp(y, top, FormationBenchRect.yMin - height - gap), width, height);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(panel,
                    FormationHudChrome.NavyConsoleBezel("equip-wear-panel", 284, 128, 4f, 12f, 4f, 12f, goldCorners: false), Color.white);
            Fill(new Rect(panel.x + 1, panel.y + 4, 3, panel.height - 8), panelAccent);
            TraitLabel(new Rect(panel.x + 11, panel.y + 6, 189, 25), CampaignPieceName(owner), 16, FormationHudChrome.IvoryText, true);
            string count = pending ? $"{equipment.Count - 1}/3 → {equipment.Count}/3" : $"{equipment.Count}/3";
            TraitLabel(new Rect(panel.xMax - 83, panel.y + 6, 73, 25), count, 13, FormationHudChrome.MutedText, false, TextAnchor.MiddleRight);

            var slots = (new Vector2(panel.x + 11, panel.y + 34), 32f);
            for (int index = 0; index < 3; index++)
            {
                var slot = EquipmentStripSlot(slots, index);
                var displayed = index < equipment.Count ? equipment[index] : null;
                bool ghost = pending && displayed == item;
                DrawEquippedItemSlot(slot, ghost ? null : displayed, onPaper: false);
                if (displayed == item && (pending || equipped))
                {
                    ApprovedUi.Border(slot, accent);
                    if (ghost)
                    {
                        var color = GUI.color;
                        GUI.color *= new Color(1, 1, 1, .48f);
                        DrawSupplyItem(new Rect(slot.x + 2, slot.y + 2, slot.width - 4, slot.height - 4), item.Key);
                        GUI.color = color;
                    }
                }
            }
            string action = equipped ? "已装备" : reason == null ? "松手装备" :
                reason == "每名角色最多三件装备" ? "装备已满" : "无法装备";
            TraitLabel(new Rect(panel.xMax - 110, panel.y + 34, 100, 32), action, 15, panelAccent, true, TextAnchor.MiddleRight);
            GUI.Label(new Rect(panel.x + 11, panel.y + 72, width - 22, height - 72), description, style);
        }

        void DrawEquipmentTargetCorners(Rect bounds, FormationFighter fighter, Color accent)
        {
            Vector2 a, b, c, d;
            if (fighter == null)
            {
                a = bounds.min;
                b = new Vector2(bounds.xMax, bounds.yMin);
                c = bounds.max;
                d = new Vector2(bounds.xMin, bounds.yMax);
            }
            else
            {
                var foot = ActorWorldPoint(fighter.SpawnCenter) + Vector3.up * .025f;
                float x = fighter.Footprint.x * .5f - .06f, z = fighter.Footprint.y * .5f - .06f;
                Vector2 Project(float dx, float dz) => TacticalViewport.Current.FromScreen(
                    battleCamera.WorldToScreenPoint(foot + new Vector3(dx, 0, dz)));
                a = Project(-x, z); b = Project(x, z);
                c = Project(x, -z); d = Project(-x, -z);
            }

            void Corner(Vector2 origin, Vector2 next, Vector2 previous)
            {
                DrawDecisionLine(origin, Vector2.Lerp(origin, next, .30f), accent, 2);
                DrawDecisionLine(origin, Vector2.Lerp(origin, previous, .30f), accent, 2);
            }
            Corner(a, b, d);
            Corner(b, c, a);
            Corner(c, d, b);
            Corner(d, a, c);
        }

        void DrawFormationEquipmentDetails()
        {
            var bounds = FormationEquipmentDetailsRect;
            if (bounds.width <= 0) return;
            var item = InspectedEquipment;
            string recipeItem = FormationRecipeInspectedKey;
            string key = recipeItem ?? item.Key;
            var panel = BeginFormationDetailReveal(bounds, equipmentDetailsOpenedAt, 13, out var previous);
            try
            {
                DrawFormationDetailFrame(panel);
                DrawSupplyItem(new Rect(panel.x + 14, panel.y + 5, 49, 49), key);
                TraitLabel(new Rect(panel.x + 75, panel.y + 6, panel.width - 118, 30),
                    FormationCampaignRun.ItemName(key), 22, FormationHudChrome.IvoryText, true);
                string category = FormationCampaignRun.BadgeTrait(key) != null ? "羁绊徽章" : key.Length switch
                {
                    1 => "基础装备",
                    2 => "进阶装备",
                    _ when EquipmentRecipeMaterials.Contains(key) => "合成宝石",
                    _ when FormationCampaignRules.AllPopulationItems.Any(population => population.Id == key) => "人口装备",
                    _ => "道具"
                };
                string status = recipeItem != null ? "配方" : item.Owner == 0
                    ? "物品栏" : CampaignPieceName(item.Owner);
                TraitLabel(new Rect(panel.x + 75, panel.y + 36, panel.width - 90, 20),
                    category + " · " + status, 13, FormationHudChrome.MutedText);
                if (FormationDetailClosePressed(panel, "关闭")) { CloseFormationEquipmentDetails(); return; }

                float bodyTop = 74;
                if (recipeItem != null)
                {
                    var back = new Rect(panel.x + 14, panel.y + 70, 112, 30);
                    if (FormationHudChrome.DarkAction(back, "‹ 返回配方", true, false, null, 13))
                    { CloseFormationRecipeItem(); return; }
                    bodyTop = 110;
                }

                var description = new GUIContent(PrintedItemDescription(key));
                var style = TraitText(15, FormationHudChrome.IvoryText, false, TextAnchor.UpperLeft);
                style.richText = true;
                var body = new Rect(panel.x + 14, panel.y + bodyTop, panel.width - 24, panel.height - bodyTop - 11);
                float width = body.width - 17;
                float descriptionHeight = Mathf.Ceil(style.CalcHeight(description, width));
                float recipeTop = descriptionHeight + 11;
                var recipes = recipeItem == null ? FormationEquipmentRecipeRows : Array.Empty<(string, string, bool)>();
                float height = Mathf.Max(body.height, recipes.Length == 0 ? descriptionHeight :
                    recipeTop + EquipmentRecipeHeadingHeight + recipes.Length * EquipmentRecipeRowHeight);
                bool pointerInBody = body.Contains(Event.current.mousePosition);
                ref var scroll = ref (recipeItem == null ? ref equipmentDetailsScroll : ref equipmentRecipeItemScroll);
                scroll = ApprovedUi.BeginDragScrollView(body, scroll, new Rect(0, 0, width, height));
                GUI.Label(new Rect(0, 0, width, descriptionHeight), description, style);
                if (recipes.Length > 0) DrawEquipmentRecipeRows(recipes, recipeTop, width, pointerInBody);
                GUI.EndScrollView();
            }
            finally { EndFormationDetailReveal(previous); }
        }

        void DrawEquipmentRecipeRows((string Material, string Result, bool Available)[] recipes, float top, float width, bool pointerInBody)
        {
            FormationHudChrome.DrawDivider(0, top, width);
            TraitLabel(new Rect(0, top + 4, width - 110, 22), "合成配方", 14, FormationHudChrome.WarmGold, true);
            int available = recipes.Count(row => row.Available);
            if (available > 0)
                TraitLabel(new Rect(width - 108, top + 4, 108, 22), $"{available} 项可合", 13, FormationHudChrome.TechCyan, true, TextAnchor.MiddleRight);
            float split = Mathf.Floor(width * .39f);
            for (int i = 0; i < recipes.Length; i++)
            {
                var recipe = recipes[i];
                float y = top + EquipmentRecipeHeadingHeight + i * EquipmentRecipeRowHeight;
                const float rowHeight = EquipmentRecipeRowHeight - 2;
                Fill(new Rect(0, y, width, rowHeight), recipe.Available
                    ? new Color(0.14f, 0.24f, 0.38f, 0.88f)
                    : new Color(0.08f, 0.11f, 0.19f, 0.72f));
                DrawEquipmentRecipeLink(new Rect(0, y, split, rowHeight), recipe.Material, false, pointerInBody);
                TraitLabel(new Rect(split, y, 26, rowHeight), "→", 16, FormationHudChrome.MutedText, false, TextAnchor.MiddleCenter);
                DrawEquipmentRecipeLink(new Rect(split + 26, y, width - split - 26 - 68, rowHeight),
                    recipe.Result, true, pointerInBody);
                if (recipe.Available)
                    TraitLabel(new Rect(width - 67, y, 60, rowHeight), "可合成", 13, FormationHudChrome.TechCyan, true, TextAnchor.MiddleRight);
            }
        }

        void DrawEquipmentRecipeLink(Rect rect, string key, bool product, bool pointerInBody)
        {
            bool hover = GUI.enabled && pointerInBody && rect.Contains(Event.current.mousePosition);
            if (hover) Fill(rect, new Color(0.41f, 0.79f, 1f, 0.14f));
            DrawSupplyItem(new Rect(rect.x + 5, rect.y + 3, 30, 30), key);
            TraitLabel(new Rect(rect.x + 40, rect.y, rect.width - 42, rect.height), FormationCampaignRun.ItemName(key),
                14, hover ? (Color)FormationHudChrome.WarmGoldLight : product ? FormationHudChrome.IvoryText : FormationHudChrome.MutedText, product);
            if (TraitHit(rect, FormationCampaignRun.ItemName(key)) && pointerInBody)
                OpenFormationRecipeItem(key);
        }

        string PrintedItemDescription(string key)
        {
            string content = CampaignItemDescription(key) ?? string.Empty;
            int line = content.IndexOf('\n');
            if (line < 0 || FormationCampaignRules.FindRecord(key)?.Stats.Count is not > 0) return content;
            return "<b><color=#" + ColorUtility.ToHtmlStringRGB(FormationHudChrome.TechCyan) + ">" +
                content.Substring(0, line) + "</color></b>\n" + content.Substring(line + 1);
        }

        void DrawEquipmentCombination(string key, int first, int second, bool confirm, GuideCraft? recommended)
        {
            var r = EquipmentCombinationRect;
            var inventory = Campaign.Inventory;
            var source = inventory.First(item=>item.Instance==first);
            var target = inventory.First(item=>item.Instance==second);
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("equip-combine-bezel", 414, 280, 4f, 14f, 4f, 14f);
                FormationHudChrome.DrawTinted(r, bezel, Color.white);
                Fill(new Rect(r.x + 1, r.y + 4, 3, r.height - 8), FormationHudChrome.WarmGold);
            }
            DrawSupplyItem(new Rect(r.x + 16, r.y + 13, 50, 50), key);
            TraitLabel(new Rect(r.x + 80, r.y + 10, r.width - 95, 30), FormationCampaignRun.ItemName(key),
                22, FormationHudChrome.WarmGoldLight, true);
            TraitLabel(new Rect(r.x + 80, r.y + 40, r.width - 95, 22), source.Name + " + " + target.Name, 14, FormationHudChrome.MutedText);
            FormationHudChrome.DrawDivider(r.x + 16, r.y + 74, r.width - 32);
            var text = TraitText(15, FormationHudChrome.IvoryText, false, TextAnchor.UpperLeft);
            text.wordWrap = true;
            text.richText = true;
            GUI.Label(new Rect(r.x + 16, r.y + 84, r.width - 32, recommended.HasValue ? 112 : 142), PrintedItemDescription(key), text);
            if (recommended is { } craft)
                TraitLabel(new Rect(r.x + 16, r.y + 199, r.width - 32, 25),
                    "推荐穿戴 · " + craft.OwnerName, 14, FormationHudChrome.TechCyan, true);
            if (!confirm) return;
            FormationHudChrome.DrawDivider(r.x + 16, r.yMax - 51, r.width - 32);
            if (FormationHudChrome.DarkAction(new Rect(r.xMax - 251, r.yMax - 43, 100, 34), "取消"))
                CancelFormationEquipmentInteraction();
            var accept = new Rect(r.xMax - 142, r.yMax - 43, 126, 34);
            if (FormationHudChrome.DarkAction(accept, recommended.HasValue ? "合成并装备" : "确认合成", true, true, FormationHudChrome.CrimsonTop))
                ConfirmFormationEquipmentCombination();
        }

        void DrawRewardControls()
        {
            bool prevEnabled = GUI.enabled;
            if (Campaign.PendingRewardChoices > 0)
            {
                GUI.enabled = prevEnabled && openingGroundBall == null;
                if (EconomyButton(RewardChoiceRect, "待选 " + Campaign.PendingRewardChoices,
                    "开启待选奖励球", new Color32(158, 92, 32, 245), FormationHudChrome.WarmGoldLight, 11))
                    OpenGroundRewardChoices();
                GUI.enabled = prevEnabled;
            }
            if (GroundRewardPages > 1)
            {
                var page = RewardPageRect;
                GUI.enabled = prevEnabled && groundRewardPage > 0;
                if (EconomyButton(new Rect(page.x, page.y, 24, page.height), "‹", "上一页",
                    new Color32(24, 34, 54, 240), FormationHudChrome.IvoryText, 11))
                    groundRewardPage = Mathf.Max(0, groundRewardPage - 1);
                GUI.enabled = prevEnabled;
                TraitLabel(new Rect(page.x + 26, page.y, 42, page.height), (groundRewardPage + 1) + "/" + GroundRewardPages, 11,
                    FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                GUI.enabled = prevEnabled && groundRewardPage + 1 < GroundRewardPages;
                if (EconomyButton(new Rect(page.xMax - 24, page.y, 24, page.height), "›", "下一页",
                    new Color32(24, 34, 54, 240), FormationHudChrome.IvoryText, 11))
                    groundRewardPage = Mathf.Min(GroundRewardPages - 1, groundRewardPage + 1);
                GUI.enabled = prevEnabled;
            }
            if (rewardHistoryOpen) DrawRewardHistory();
        }

        static Rect RewardHistoryRect => new Rect(953, 222, 244, 178);
        void DrawRewardHistory()
        {
            var bounds = RewardHistoryRect;
            var balls = Campaign.BallRewards;
            int index = Mathf.Clamp(rewardHistorySelected, 0, balls.Count - 1);
            var ball = balls[index];
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(bounds,
                    FormationHudChrome.NavyConsoleBezel("reward-history-bezel", 244, 178, 4f, 12f, 4f, 12f), Color.white);
            TraitLabel(new Rect(bounds.x + 12, bounds.y + 8, 180, 24), "战利品记录", 15, FormationHudChrome.IvoryText, true);
            var close = new Rect(bounds.xMax - 32, bounds.y + 8, 22, 22);
            TraitLabel(close, "×", 17, FormationHudChrome.MutedText, false, TextAnchor.MiddleCenter);
            if (TraitHit(close)) rewardHistoryOpen = false;
            var icon = SupplyOrbArt(ball.Color);
            if (icon != null) GUI.DrawTexture(new Rect(bounds.x + 12, bounds.y + 37, 40, 40), icon, ScaleMode.ScaleToFit, true);
            TraitLabel(new Rect(bounds.x + 59, bounds.y + 37, 172, 28), ball.Node + " · " + (ball.Color.Length == 0 ? "装备" : ball.Color + "球"), 13, FormationHudChrome.WarmGold, true);
            TraitLabel(new Rect(bounds.x + 14, bounds.y + 76, 216, 63), BallRewardText(ball), 12, FormationHudChrome.IvoryText);
            if (FormationHudChrome.DarkAction(new Rect(bounds.x + 14, bounds.yMax - 32, 38, 23), "‹", index > 0)) rewardHistorySelected--;
            if (FormationHudChrome.DarkAction(new Rect(bounds.xMax - 52, bounds.yMax - 32, 38, 23), "›", index < balls.Count - 1)) rewardHistorySelected++;
            TraitLabel(new Rect(bounds.x + 62, bounds.yMax - 32, 120, 23), (index + 1) + " / " + balls.Count, 11, FormationHudChrome.MutedText, false, TextAnchor.MiddleCenter);
        }
    }
}
