using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float OpeningFirstDispatch = .64f;
        const float OpeningDispatchGap = .15f;
        const float OpeningFlight = .57f;
        const float OpeningSettle = .29f;
        const int OpeningEquipmentCount = 2;
        static readonly Color OpeningPaperShadow = new Color32(40, 34, 24, 42);
        FormationCampaignRun openingDeliveryRun;
        float openingDeliveryAge;

        void TickFormationOpeningDelivery(float deltaTime)
        {
            if (Campaign?.OpeningRewardsPending != true)
            {
                openingDeliveryRun = null;
                openingDeliveryAge = 0;
                return;
            }
            if (openingDeliveryRun != Campaign)
            {
                openingDeliveryRun = Campaign;
                openingDeliveryAge = 0;
                RevealEquipmentSlot(0);
                return;
            }
            if (formationMenuOpen) return;

            // Initial UI and portrait loading can stall a frame. Let the visible delivery catch up on later frames.
            openingDeliveryAge += Mathf.Min(deltaTime, .05f);
            float duration = OpeningLastDispatch(Campaign.OpeningRecruits.Count) + OpeningFlight + OpeningSettle;
            if (openingDeliveryAge < duration || !Session.CompleteOpeningDelivery()) return;
            notice = "开局补给已发放";
            RefreshCampaignPreparation();
        }

        void DrawFormationOpeningDelivery()
        {
            if (Campaign?.OpeningRewardsPending != true || openingDeliveryRun != Campaign ||
                formationMenuOpen || Event.current.type != EventType.Repaint) return;

            float age = openingDeliveryAge;
            var recruits = Campaign.OpeningRecruits;
            int tokenCount = recruits.Count + OpeningEquipmentCount;
            float lastDispatch = OpeningLastDispatch(recruits.Count);
            float reveal = StrategyEaseOut(StrategyProgress(age, .19f));
            float panelAlpha = reveal * (1 - StrategyEaseOut(StrategyProgress(age - lastDispatch, .25f)));
            float width = Mathf.Max(452, tokenCount * 106 + 28);
            var panel = new Rect((1280 - width) / 2, 239 - 8 * (1 - reveal), width, 171);
            if (panelAlpha > .005f) DrawOpeningPaper(panel, panelAlpha);

            for (int index = 0; index < tokenCount; index++)
            {
                bool equipment = index >= recruits.Count;
                bool remover = index > recruits.Count;
                var recruit = equipment ? null : recruits[index];
                int cost = equipment ? 0 : Shop.Definition(recruit.CardId).Cost;
                var accent = equipment ? FormationPreparationPalette.BronzeEdge : FormationFeeColor(cost);
                var origin = new Rect(panel.center.x - (tokenCount - 1) * 53 - 46 + index * 106, 277, 92, 112);
                var target = remover ? FormationEquipmentToolRect(FormationCampaignRun.RemoverKey) :
                    equipment ? EquipmentTileOnScreen(0) : FormationReserveRect(index);
                float appearance = StrategyEaseOut(StrategyProgress(age - .10f - index * .06f, .22f));
                if (appearance <= .005f) continue;

                float flightAge = age - OpeningFirstDispatch - index * OpeningDispatchGap;
                float travel = StrategyProgress(flightAge, OpeningFlight);
                if (travel >= 1)
                {
                    float pulse = 1 - StrategyProgress(flightAge - OpeningFlight, OpeningSettle);
                    if (pulse > 0)
                    {
                        Fill(target, OpeningAlpha(accent, .14f * pulse));
                        ApprovedUi.Border(target, OpeningAlpha(accent, .87f * pulse), 2);
                    }
                }

                var point = OpeningFlightPoint(origin.center, target.center, travel, equipment);
                if (travel > 0 && travel < 1)
                {
                    var previous = OpeningFlightPoint(origin.center, target.center, Mathf.Max(0, travel - .13f), equipment);
                    DrawLootStreak(previous, point, OpeningAlpha(accent, Mathf.Sin(travel * Mathf.PI) * .75f), 2);
                }
                var landedSize = remover ? target.size : new Vector2(equipment ? 42 : 68, equipment ? 40 : 58);
                var size = Vector2.Lerp(origin.size * Mathf.Lerp(.90f, 1, appearance), landedSize, travel);
                var token = new Rect(point - size / 2, size);
                var component = remover ? FormationCampaignRun.RemoverKey : equipment ? Campaign.OpeningComponent : null;
                DrawOpeningToken(token, recruit, component, cost, accent, appearance, travel);
            }
        }

        static float OpeningLastDispatch(int recruitCount) =>
            OpeningFirstDispatch + (recruitCount + OpeningEquipmentCount - 1) * OpeningDispatchGap;

        static void DrawOpeningPaper(Rect panel, float alpha)
        {
            Fill(new Rect(panel.x + 3, panel.y + 4, panel.width, panel.height), OpeningAlpha(OpeningPaperShadow, alpha));
            var previous = GUI.color;
            GUI.color = OpeningAlpha(previous, alpha);
            try
            {
                FormationPrint.Panel(panel);
                Fill(new Rect(panel.x + 1, panel.y + 1, 3, panel.height - 2), OpeningAlpha(FormationPrint.Red, alpha));
                Fill(new Rect(panel.x + 13, panel.y + 9, 2, 18), OpeningAlpha(FormationPrint.Red, alpha));
                Fill(new Rect(panel.x + 16, panel.y + 35, panel.width - 32, 1), OpeningAlpha(FormationPrint.Hairline, alpha));
                FormationPrint.Text(new Rect(panel.x + 24, panel.y + 4, 133, 29), "开局补给", 20, FormationPrint.Ink, true);
                FormationPrint.Text(new Rect(panel.x + 157, panel.y + 4, panel.width - 175, 29),
                    "角色入备战席  /  道具入装备栏", 13, FormationPrint.Blue, false, TextAnchor.MiddleRight);
            }
            finally { GUI.color = previous; }
        }

        void DrawOpeningToken(Rect rect, FormationCampaignRun.RewardRecruit recruit, string component, int cost,
            Color accent, float alpha, float travel)
        {
            var face = Color.Lerp(FormationPreparationPalette.PaperLight, accent, .16f);
            var rule = Color.Lerp(FormationPrint.Hairline, accent, .5f);
            Fill(rect, OpeningAlpha(face, alpha));
            ApprovedUi.Border(rect, OpeningAlpha(rule, alpha));
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, 2), OpeningAlpha(accent, alpha));
            float labelAlpha = 1 - StrategyEaseOut(StrategyProgress(travel - .05f, .40f));
            var icon = new Rect(rect.x + 5, rect.y + 5, rect.width - 10, rect.height - 10 - 27 * labelAlpha);
            if (alpha >= .6f)
            {
                if (recruit != null) SeeFormationDiscoveryCharacter(recruit.CardId);
                else SeeFormationDiscoveryEquipment(component);
            }
            var previous = GUI.color;
            GUI.color = OpeningAlpha(previous, alpha);
            try
            {
                if (recruit != null) ApprovedShopPresentation.DrawTestPortrait(icon, FormationUnitArt.For(recruit.CardId)?.Portrait);
                else if (component == FormationCampaignRun.RemoverKey)
                    GUI.DrawTexture(icon, FormationConsumableArt.RemoverGlyph(), ScaleMode.ScaleToFit, true);
                else DrawSupplyItem(icon, component);

                if (labelAlpha <= .005f) return;
                float inkAlpha = alpha * labelAlpha;
                GUI.color = OpeningAlpha(previous, inkAlpha);
                var footer = new Rect(rect.x + 1, rect.yMax - 24, rect.width - 2, 23);
                Fill(footer, OpeningAlpha(FormationPrint.PanelPaper, inkAlpha));
                Fill(new Rect(footer.x, footer.y, footer.width, 1), OpeningAlpha(rule, inkAlpha));
                string name = recruit?.Name ?? FormationCampaignRun.ItemName(component);
                int textSize = Mathf.Min(13, Mathf.FloorToInt((footer.width - 6) / Mathf.Max(5, name.Length)));
                FormationPrint.Text(footer, name, textSize, FormationPrint.Ink, true, TextAnchor.MiddleCenter);
                if (recruit != null)
                {
                    var tag = new Rect(rect.x + 4, rect.y + 4, 38, 15);
                    Fill(tag, OpeningAlpha(FormationPrint.Blue, inkAlpha));
                    FormationPrint.Text(tag, $"{cost}费 {recruit.Star}★", 10, FormationPrint.PanelPaper, true, TextAnchor.MiddleCenter);
                }
            }
            finally { GUI.color = previous; }
        }

        static Vector2 OpeningFlightPoint(Vector2 origin, Vector2 target, float progress, bool equipment)
        {
            var point = Vector2.Lerp(origin, target, Mathf.SmoothStep(0, 1, progress));
            point.y -= Mathf.Sin(progress * Mathf.PI) * (equipment ? 64 : 50);
            return point;
        }

        static Color OpeningAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }
    }
}
