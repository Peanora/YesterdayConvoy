using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        readonly struct GuideCraft
        {
            internal readonly int First, Second, Owner;
            internal readonly string Key, GuideId, OwnerName;

            internal GuideCraft(int first, int second, int owner, string key, string guideId, string ownerName)
            {
                First = first;
                Second = second;
                Owner = owner;
                Key = key;
                GuideId = guideId;
                OwnerName = ownerName;
            }
        }

        // The expanded attack button owns the right corner. Move above the overflow
        // shelf when it is present so its reserve slots remain draggable.
        Rect FormationGuideCraftRect => new Rect(852,
            OverflowCount == 0 ? 569 : FormationOverflowPanel.yMin - 54, 226, 48);
        GuideCraft? equipmentRecommendedCombination, campaignInventoryRecommendedCraft;
        GuideCraft? visibleGuideCraft;
        int guideCraftFrame = -1;

        GuideCraft? FindFormationGuideCraft(int first = 0, int second = 0)
        {
            if (!CanTrade || Campaign == null) return null;
            var guide = LineupGuides.Find(LineupGuides.SelectedId);
            if (guide?.Loadouts == null || guide.Loadouts.Length == 0) return null;

            var recipes = FindFormationGuideRecipes(first, second);
            if (recipes.Count == 0) return null;

            var roster = guide.FinalCards.Concat(guide.TransitionCards).Distinct();
            // A recommendation belongs to a character species. Resolve only one instance for each species.
            var targets = Shop.Bench
                .Select(piece => (Piece: piece, Card: FormationCampaignRules.Find(piece.Id)?.Id))
                .Where(entry => entry.Card != null)
                .OrderByDescending(entry => Session.Seats.InLineup(entry.Piece.Instance))
                .ThenByDescending(entry => entry.Piece.Star)
                .ThenBy(entry => entry.Piece.Instance)
                .GroupBy(entry => entry.Card)
                .ToDictionary(group => group.Key, group => group.First().Piece);
            var ordered = roster.Where(targets.ContainsKey)
                .OrderByDescending(id => Session.Seats.InLineup(targets[id].Instance));
            foreach (string id in ordered)
            {
                var loadout = guide.LoadoutFor(id);
                if (loadout?.ItemKeys == null) continue;
                var piece = targets[id];
                var worn = Campaign.Equipment(piece.Instance);
                foreach (var group in loadout.ItemKeys.GroupBy(key => key, StringComparer.Ordinal))
                {
                    string recommendation = group.Key;
                    if (worn.Count(item => item.Key == recommendation) >= group.Count()) continue;
                    if (!recipes.TryGetValue(recommendation, out var recipe)) continue;
                    if (Campaign.PreviewCombineAndEquip(recipe.First, recipe.Second, piece.Instance, recipe.Key).Success)
                        return new GuideCraft(recipe.First, recipe.Second, piece.Instance, recipe.Key, guide.Id,
                            Shop.Definition(piece.Id).Name);
                }
            }
            return null;
        }

        Dictionary<string, (int First, int Second, string Key)> FindFormationGuideRecipes(int first, int second)
        {
            var recipes = new Dictionary<string, (int, int, string)>(StringComparer.Ordinal);
            if (first > 0 && second > 0)
            {
                AddRecipe(first, second);
                return recipes;
            }

            // Only ordinary parts and the two gems are ingredients. Two copies allow self-pair recipes.
            var ingredients = Campaign.Inventory.Where(item => item.Key.Length == 1 || item.Key.EndsWith("宝石"))
                .GroupBy(item => item.Key).SelectMany(group => group.Take(2)).ToArray();
            for (int i = 0; i < ingredients.Length; i++)
                for (int j = i + 1; j < ingredients.Length; j++)
                    AddRecipe(ingredients[i].Instance, ingredients[j].Instance);
            return recipes;

            void AddRecipe(int firstInstance, int secondInstance)
            {
                if (!Campaign.PreviewCombination(firstInstance, secondInstance, out string produced).Success) return;
                string key = FormationGuideLoadout.NormalizeItemKey(produced);
                if (key != null && !recipes.ContainsKey(key))
                    recipes.Add(key, (firstInstance, secondInstance, produced));
            }
        }

        GuideCraft? FormationGuideCraftHint()
        {
            if (!CanUseEquipmentTiles || EquipmentCombinationPending || equipmentDragging || ViewingDefenders
                || CameraTransitioning || openingGroundBall != null) return null;
            if (guideCraftFrame != Time.frameCount)
            {
                guideCraftFrame = Time.frameCount;
                visibleGuideCraft = FindFormationGuideCraft();
            }
            return visibleGuideCraft;
        }

        bool FormationGuideCraftBlocksPoint(Vector2 point) =>
            FormationGuideCraftRect.Contains(point) && FormationGuideCraftHint().HasValue;

        void DrawFormationGuideCraftHint()
        {
            if (FormationGuideCraftHint() is not { } craft) return;
            var rect = FormationGuideCraftRect;
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            ConvoyHud.Fade(rect, hover ? new Color(.25f, .23f, .37f, .98f) : new Color(.12f, .13f, .23f, .96f),
                new Color(.07f, .08f, .15f, .95f), true);
            ApprovedUi.Border(rect, hover ? ConvoyHud.Text : ConvoyHud.Gold);
            DrawSupplyItem(new Rect(rect.x + 7, rect.y + 6, 35, 35), craft.Key);
            OperationsLabel(new Rect(rect.x + 48, rect.y + 3, rect.width - 57, 18),
                "可合成推荐装备  ›", 12, ConvoyHud.Gold, true);
            OperationsLabel(new Rect(rect.x + 48, rect.y + 23, rect.width - 55, 20),
                $"{FormationCampaignRun.ItemName(craft.Key)} → {craft.OwnerName}", 12, ConvoyHud.Text);
            if (GUI.Button(rect, new GUIContent(string.Empty, "查看两件散件，确认后合成并装备"), GUIStyle.none))
                OpenFormationGuideCraft();
        }

        bool OpenFormationGuideCraft()
        {
            if (!CanUseEquipmentTiles || EquipmentCombinationPending || ViewingDefenders || CameraTransitioning) return false;
            if (FindFormationGuideCraft() is not { } craft) return false;
            CloseFormationTraitDetails();
            CloseFormationInspection();
            CloseFormationRouteDetails();
            CloseFormationEquipmentDetails();
            CancelFormationDrag();
            equipmentCombinationFirst = craft.First;
            equipmentCombinationSecond = craft.Second;
            equipmentRecommendedCombination = craft;
            return true;
        }

        ShopTrialModel.Result ApplyFormationGuideCraft(GuideCraft craft, out int equipped)
        {
            equipped = 0;
            if (LineupGuides.SelectedId != craft.GuideId)
                return new ShopTrialModel.Result { Message = "当前攻略已切换，请重新确认" };
            return Campaign.CombineAndEquip(craft.First, craft.Second, craft.Owner, craft.Key, out equipped);
        }
    }
}
