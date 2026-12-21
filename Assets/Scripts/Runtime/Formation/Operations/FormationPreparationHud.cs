using UnityEngine;

namespace YesterdayConvoy
{
    internal static class FormationPreparationPalette
    {
        internal static readonly Color Surface = new Color32(40, 43, 39, 255);
        internal static readonly Color Raised = new Color32(48, 51, 45, 255);
        internal static readonly Color Recess = new Color32(31, 34, 30, 255);
        internal static readonly Color Hover = new Color32(59, 62, 54, 255);
        internal static readonly Color Selected = new Color32(65, 68, 57, 255);
        internal static readonly Color Line = new Color32(83, 87, 76, 255);
        internal static readonly Color Edge = new Color32(119, 118, 106, 255);
        internal static readonly Color Text = new Color32(238, 234, 224, 255);
        internal static readonly Color Muted = new Color32(194, 196, 182, 255);
        internal static readonly Color Amber = new Color32(227, 182, 101, 255);
        internal static readonly Color Rust = new Color32(137, 62, 48, 255);
        internal static readonly Color RustEdge = new Color32(223, 170, 131, 255);
        internal static readonly Color Plate = new Color32(228, 224, 211, 255);
        internal static readonly Color Ink = new Color32(36, 40, 32, 255);
        internal static readonly Color PlateMuted = new Color32(82, 87, 75, 255);
        internal static readonly Color PlateRule = new Color32(181, 180, 165, 255);
        internal static readonly Color PlateInset = new Color32(216, 214, 200, 255);
        internal static readonly Color PlateActive = new Color32(234, 212, 172, 255);
        internal static readonly Color BronzeEdge = new Color32(145, 100, 62, 255);
        internal static readonly Color BronzeInk = new Color32(97, 60, 27, 255);
        internal static readonly Color PaperLight = new Color32(248, 238, 216, 255);
        internal static readonly Color PaperInset = new Color32(232, 219, 192, 255);
        internal static readonly Color PaperCompleted = new Color32(212, 213, 197, 255);
        internal static readonly Color ScoutFace = new Color32(40, 55, 69, 255);
        internal static readonly Color CardPriceInk = new Color32(14, 16, 16, 255);
    }

    public sealed partial class FormationBattleController
    {
        static readonly Color EconomyPanel = new Color32(23, 27, 48, 255);
        static readonly Color EconomyInk = new Color32(242, 246, 255, 255);
        static readonly Color EconomyMuted = new Color32(199, 208, 232, 255);
        static readonly Color EconomyIce = new Color32(167, 217, 255, 255);

        internal static Rect ReunionHopePanelRect => new Rect(FormationExperienceRect.x,
            FormationExperienceRect.yMin - 77, FormationTraitSidebarRect.width + 8, 72);

        internal bool ReunionHopePanelVisible => Campaign != null && Model.Phase == FormationPhase.Preparation &&
            (!Campaign.IsPractice || Campaign.ShowsHopeRewards) &&
            Model.ActiveSynergies.TryGetValue("整合", out int tier) && tier > 0;

        void DrawReunionHopePanel()
        {
            var panel = ReunionHopePanelRect;
            int hope = ReunionDisplayedHope;
            int milestone = ReunionDisplayedMilestone;
            string stageName = FormationCampaignRun.HopeStageName(hope);
            bool selected = formationInspectedTag == "整合";
            bool interactive = GUI.enabled && !(pointerHeld && shopDragInstance > 0);
            TrackFormationUiHover("reunion-hope", panel, interactive);
            bool hovered = interactive && panel.Contains(Event.current.mousePosition);
            var accent = Color.Lerp(FormationHudChrome.CrimsonAccent, FormationHudChrome.WarmGoldLight, reunionPanelFlash * 0.72f);

            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("hope-panel", 318, 144, 4f, 12f, 4f, 12f, goldCorners: false, topGoldFilament: false);
                FormationHudChrome.DrawTinted(panel, bezel, Color.white);
                Fill(new Rect(panel.x + 1, panel.y + 4, 3, panel.height - 8), accent);
                if (selected || hovered)
                {
                    var border = FormationHudChrome.ChamferBorder("hope-border", 318, 144, 4f, 12f, 4f, 12f, 3f);
                    FormationHudChrome.DrawTinted(panel, border, selected ? FormationHudChrome.WarmGold : accent);
                }
            }

            EconomyLabel(new Rect(panel.x + 11, panel.y + 5, 62, 21), "整合运动", 14, FormationHudChrome.IvoryText, true);
            EconomyLabel(new Rect(panel.x + 74, panel.y + 6, 52, 19), $"· {stageName}", 11,
                Color.Lerp(FormationHudChrome.MutedText, FormationHudChrome.WarmGoldLight, reunionPanelFlash), true);
            EconomyLabel(new Rect(panel.xMax - 30, panel.y + 5, 20, 21), selected ? "−" : "›",
                17, selected ? FormationHudChrome.WarmGold : accent, true, TextAnchor.MiddleRight);
            EconomyLabel(new Rect(panel.x + 11, panel.y + 27, 37, 28), "希望", 12, FormationHudChrome.MutedText, true);
            EconomyLabel(new Rect(panel.x + 45, panel.y + 24, 61, 32), hope.ToString(), 25,
                Color.Lerp(FormationHudChrome.WarmGold, FormationHudChrome.WarmGoldLight, reunionPanelFlash), true);
            EconomyLabel(new Rect(panel.x + 106, panel.y + 28, panel.width - 117, 27),
                milestone == 0 ? "已达成" : $"/ {milestone}", 13, FormationHudChrome.TechCyan, false, TextAnchor.MiddleRight);
            var track = new Rect(panel.x + 11, panel.yMax - 12, panel.width - 22, 5);
            Fill(track, new Color(0.05f, 0.07f, 0.12f, 0.92f));
            float progress = milestone == 0 ? 1f : Mathf.Clamp01((float)hope / milestone);
            Fill(new Rect(track.x, track.y, track.width * progress, track.height), accent);
            DrawReunionHopePanelEffects(panel, progress);
            if (interactive && TraitHit(panel, "查看整合运动的希望奖励"))
            {
                PlayFormationUiSound(selected ? FormationUiSound.DrawerClose : FormationUiSound.DrawerOpen);
                if (selected) CloseFormationTraitDetails();
                else InspectFormationTrait("整合");
            }
        }

        internal static Color FormationFeeColor(int cost) => cost switch
        {
            2 => new Color32(44, 132, 124, 255),
            3 => new Color32(83, 111, 209, 255),
            4 => new Color32(129, 99, 217, 255),
            5 => new Color32(211, 168, 80, 255),
            _ => new Color32(128, 134, 151, 255)
        };

        void DrawFormationEconomyHud(bool preparing)
        {
            bool enabled = GUI.enabled;
            DrawFormationExperiencePanel(preparing, enabled);
            GUI.enabled = enabled && preparing;

            var coin = FormationCoinRect;
            var interest = FormationInterestRect;
            var wallet = Rect.MinMaxRect(coin.xMin, interest.yMin, coin.xMax, coin.yMax);
            EnsureFormationShopRedesignTextures();
            TrackFormationUiHover("shop-wallet", wallet, GUI.enabled);
            bool hovered = GUI.enabled && wallet.Contains(Event.current.mousePosition);
            float refreshAge = ShopRefreshElapsedSeconds;
            float coinJump = refreshAge < 0.18f ? Mathf.Sin(refreshAge / 0.18f * Mathf.PI) * 3.2f : 0f;

            var ink = ConvoyHud.Ink;
            ConvoyHud.Fade(wallet, hovered ? Color.white : new Color32(255, 241, 199, 255),
                marketVisible ? new Color32(246, 186, 107, 255) : new Color32(244, 204, 137, 255), true);
            ApprovedUi.Border(wallet, hovered || marketVisible ? Color.white : ConvoyHud.Gold, 1.5f);
            DrawFormationCoin(new Rect(wallet.x + 9, wallet.y + 11 - coinJump, 25, 25));
            string gold = Shop.UnlimitedGold ? "∞" : Shop.Gold.ToString();
            EconomyLabel(new Rect(wallet.x + 36, wallet.y + 3 - coinJump, 52, 39), gold,
                gold.Length >= 4 ? 17 : 23, ink, true);
            EconomyLabel(new Rect(wallet.xMax - 69, wallet.y + 7, 60, 34),
                Shop.UnlimitedGold ? "无限金币" : $"利息 +{FormationDisplayedInterest}", 12, ink, true, TextAnchor.MiddleRight);
            Fill(new Rect(wallet.x + 10, wallet.y + 45, wallet.width - 20, 1), new Color(0.24f, 0.16f, 0.08f, 0.3f));
            EconomyLabel(new Rect(wallet.x + 12, wallet.y + 46, 88, 37),
                marketVisible ? "收起商店" : "招募商店", 16, ink, true);
            var key = new Rect(wallet.xMax - 45, wallet.y + 55, 34, 19);
            ApprovedUi.Border(key, new Color(0.18f, 0.13f, 0.08f, 0.65f), 1);
            EconomyLabel(key, "Tab", 12, ink, true, TextAnchor.MiddleCenter);
            if (GUI.Button(wallet, new GUIContent(string.Empty,
                "招募商店 · 点击或按 Tab 切换"), GUIStyle.none))
                ToggleFormationMarket();
            DrawFormationShopWalletFloaters();
            GUI.enabled = enabled;
        }

        void DrawFormationExperiencePanel(bool preparing, bool enabled)
        {
            var xp = FormationExperienceRect;
            var actual = new ExperienceReadout(Shop);
            float purchaseAge = ExperiencePurchaseAge, levelAge = ExperienceLevelAge;
            var display = levelAge < ExperienceLevelBeat ? experienceBeforeLevel : actual;
            float press = 1 - FeedbackEase(purchaseAge / .16f);
            float levelFlash = levelAge >= ExperienceLevelBeat ? Mathf.Exp(-(levelAge - ExperienceLevelBeat) * 4.7f) : 0;
            float flash = Mathf.Max(press * .63f, levelFlash);
            bool canBuyExperience = enabled && preparing && CanTrade && !actual.MaxLevel && Shop.CanAfford(4);
            TrackFormationUiHover("buy-xp", xp, canBuyExperience);
            bool xpHovered = canBuyExperience && xp.Contains(Event.current.mousePosition);

            ConvoyHud.Fade(xp, xpHovered ? Color.white : new Color32(236, 234, 255, 255),
                new Color32(179, 176, 233, 255), true);
            ApprovedUi.Border(xp, levelFlash > .05f ? ConvoyHud.Gold : xpHovered ? Color.white : ConvoyHud.Lilac, 1.5f);
            DrawExperienceScan(xp, levelAge - ExperienceLevelBeat);
            DrawExperienceLevelNumber(new Rect(xp.x + 10, xp.y + 2, 71, 36), display.Level, levelAge, levelFlash);
            string experienceText = display.ExperienceText;
            if (levelAge >= ExperienceFillSeconds && levelAge < ExperienceLevelBeat)
                experienceText = $"{display.RequiredXP}/{display.RequiredXP}";
            EconomyLabel(new Rect(xp.x + 74, xp.y + 6, xp.width - 84, 30), experienceText,
                13, ConvoyHud.Ink, true, TextAnchor.MiddleRight);

            var track = new Rect(xp.x + 10, xp.y + 39, xp.width - 20, 5);
            Fill(track, new Color(0.14f, 0.12f, 0.33f, 0.22f));
            float progress = FormationExperienceProgress(actual, levelAge, purchaseAge);
            Color trackColor = Color.Lerp(new Color32(78, 63, 172, 255), ConvoyHud.Gold, flash);
            Fill(new Rect(track.x, track.y, track.width * progress, track.height), trackColor);

            if (populationIncrease > 0 && levelAge >= ExperienceLevelBeat && levelAge < 1.24f)
            {
                float up = levelAge - ExperienceLevelBeat;
                Color color = FormationHudChrome.WarmGold;
                color.a = FeedbackEaseOut(up / .10f) * (1 - FeedbackEase((up - .50f) / .43f));
                EconomyLabel(new Rect(xp.x, xp.y - 21 - 15 * FeedbackEaseOut(up / .58f), xp.width, 20),
                    $"人口上限 +{populationIncrease}", 14, color, true, TextAnchor.MiddleCenter);
            }

            var action = new Rect(xp.x + 11, xp.y + 46 + 1.5f * press, xp.width - 22, 37);
            if (!display.MaxLevel)
            {
                Color ink = canBuyExperience ? ConvoyHud.Ink : new Color32(86, 82, 116, 255);
                EconomyLabel(action, $"经验 +{Shop.PurchasedXP}", 16, ink, true);
                if (!Shop.UnlimitedGold)
                    DrawFormationCoin(new Rect(action.xMax - 35, action.y + 8, 21, 21));
                EconomyLabel(action, Shop.UnlimitedGold ? "免费" : "4", 15, ink, true, TextAnchor.MiddleRight);
                GUI.enabled = canBuyExperience;
                if (TraitHit(xp, "购买团队经验")) BuyExperience();
            }
            else EconomyLabel(action, "已达满级", 15, ConvoyHud.Ink, true, TextAnchor.MiddleCenter);
        }

        void DrawExperienceLevelNumber(Rect area, int level, float age, float flash)
        {
            var color = Color.Lerp(ConvoyHud.Ink, new Color32(103, 69, 19, 255), flash);
            float t = (age - ExperienceLevelBeat) / ExperienceRollSeconds;
            if (t < 0 || t >= 1)
            {
                EconomyLabel(area, "Lv. " + level, 20, color, true);
                return;
            }
            float roll = FeedbackEase(t);
            Color old = ConvoyHud.Ink;
            old.a = 1 - roll;
            color.a = roll;
            GUI.BeginGroup(area);
            EconomyLabel(new Rect(0, -12 * roll, area.width, area.height), "Lv. " + experienceBeforeLevel.Level, 20, old, true);
            EconomyLabel(new Rect(0, 12 * (1 - roll), area.width, area.height), "Lv. " + level, 22, color, true);
            GUI.EndGroup();
        }

        static void DrawExperienceScan(Rect body, float age)
        {
            if (age < 0 || age >= .27f || Event.current.type != EventType.Repaint) return;
            float progress = age / .27f;
            float y = Mathf.Lerp(body.yMax - 2, body.yMin + 2, FeedbackEase(progress));
            for (int i = -5; i <= 5; i++)
            {
                float top = Mathf.Max(body.yMin + 1, y + 2 * i);
                float bottom = Mathf.Min(body.yMax - 1, y + 2 * i + 2);
                if (bottom <= top) continue;
                var ink = ExperienceCyan;
                ink.a = .23f * Mathf.Sin(Mathf.PI * progress) * (1 - Mathf.Abs(i) / 6f);
                Fill(new Rect(body.x + 1, top, body.width - 2, bottom - top), ink);
            }
        }

        void DrawFormationCoin(Rect rect)
        {
            if (formationCoin != null)
                GUI.DrawTexture(rect, formationCoin, ScaleMode.ScaleToFit, true);
        }

        bool EconomyButton(Rect rect, string text, string tooltip, Color face, Color ink, int size = 12, bool playDefaultClick = false)
        {
            TrackFormationUiHover(rect, GUI.enabled);
            bool hovered = GUI.enabled && Event.current != null && rect.Contains(Event.current.mousePosition);
            Fill(rect, hovered ? Color.Lerp(face, Color.white, .17f) : GUI.enabled ? face : Color.Lerp(face, EconomyPanel, .45f));
            EconomyLabel(rect, text, size, GUI.enabled ? ink : Color.Lerp(ink, EconomyMuted, .54f), true, TextAnchor.MiddleCenter);
            bool pressed = GUI.Button(rect, new GUIContent(string.Empty, tooltip), GUIStyle.none);
            if (pressed && playDefaultClick) PlayFormationPrintActionSound(text);
            return pressed;
        }

        void EconomyLabel(Rect rect, string value, int size, Color color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var style = approvedShop.LoopText(size, alignment, color, bold ? 650 : 400);
            style.hover.textColor = style.active.textColor = style.focused.textColor = color;
            GUI.Label(rect, value, style);
        }
    }
}
