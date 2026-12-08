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

            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("wallet-navy-bezel", 208, 172, 4f, 14f, 4f, 14f);
                FormationHudChrome.DrawTinted(wallet, bezel, Color.white);
                if (hovered || marketVisible)
                {
                    var border = FormationHudChrome.ChamferBorder("wallet-navy-border", 208, 172, 4f, 14f, 4f, 14f, 3f);
                    FormationHudChrome.DrawTinted(wallet, border,
                        marketVisible ? FormationHudChrome.WarmGold : FormationHudChrome.TechCyan);
                }
            }

            EconomyLabel(new Rect(interest.x + 8, interest.y + 4, interest.width - 16, interest.height - 3),
                Shop.UnlimitedGold ? "无限金币" : $"利息 +{FormationDisplayedInterest}", 10, FormationHudChrome.MutedText);
            DrawFormationCoin(new Rect(coin.x + 8, coin.y + 9, 18, 18));
            EconomyLabel(new Rect(coin.x + 31, coin.y + 3 - coinJump, coin.width - 38, 30),
                Shop.UnlimitedGold ? "∞" : Shop.Gold.ToString(), 24,
                hovered || marketVisible ? FormationHudChrome.WarmGoldLight : FormationHudChrome.WarmGold, true);

            var togglePill = new Rect(coin.x + 6, coin.y + 38, coin.width - 12, 23);
            if (Event.current.type == EventType.Repaint)
            {
                var ctaMask = FormationHudChrome.Pill("wallet-cta-pill", 184, 46, 8f);
                var ctaFace = FormationHudChrome.CtaFace("wallet-cta-face", 184, 46, 2.4f, 8f, 2.4f, 8f);
                var lipRect = new Rect(togglePill.x, togglePill.y + 2f, togglePill.width, togglePill.height);
                FormationHudChrome.DrawTinted(lipRect, ctaMask, marketVisible
                    ? FormationHudChrome.CrimsonLip
                    : hovered ? new Color32(24, 62, 102, 255) : new Color32(14, 24, 44, 255));
                FormationHudChrome.DrawTinted(togglePill, ctaFace, marketVisible
                    ? (hovered ? FormationHudChrome.CrimsonHoverTop : FormationHudChrome.CrimsonTop)
                    : hovered ? new Color32(58, 130, 204, 255) : new Color32(36, 76, 126, 255));
            }
            EconomyLabel(new Rect(togglePill.x + 7, togglePill.y, togglePill.width - 19, togglePill.height),
                marketVisible ? "收起商店" : "招募商店", 12, FormationHudChrome.IvoryText, true);
            EconomyLabel(new Rect(togglePill.xMax - 15, togglePill.y, 11, togglePill.height),
                marketVisible ? "‹" : "›", 14,
                marketVisible ? FormationHudChrome.WarmGoldLight : FormationHudChrome.TechCyan, true, TextAnchor.MiddleRight);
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

            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("xp-navy-bezel", 208, 172, 14f, 4f, 14f, 4f);
                FormationHudChrome.DrawTinted(xp, bezel, Color.white);
                if (xpHovered || levelFlash > 0.05f)
                {
                    var border = FormationHudChrome.ChamferBorder("xp-navy-border", 208, 172, 14f, 4f, 14f, 4f, 3f);
                    Color borderColor = levelFlash > 0.05f
                        ? Color.Lerp(FormationHudChrome.TechCyan, FormationHudChrome.WarmGold, levelFlash)
                        : FormationHudChrome.TechCyan;
                    FormationHudChrome.DrawTinted(xp, border, borderColor);
                }
            }

            DrawExperienceScan(xp, levelAge - ExperienceLevelBeat);
            EconomyLabel(new Rect(xp.x + 8, xp.y + 5, xp.width - 16, 14), "团队等级", 10, FormationHudChrome.MutedText);
            DrawExperienceLevelNumber(new Rect(xp.x + 8, xp.y + 18, 47, 26), display.Level, levelAge, levelFlash);
            string experienceText = display.ExperienceText;
            if (levelAge >= ExperienceFillSeconds && levelAge < ExperienceLevelBeat)
                experienceText = $"{display.RequiredXP}/{display.RequiredXP}";
            Color ratioColor = Color.Lerp(display.MaxLevel ? FormationHudChrome.WarmGold : FormationHudChrome.TechCyan,
                FormationHudChrome.WarmGoldLight, flash);
            EconomyLabel(new Rect(xp.x + 44, xp.y + 21, xp.width - 52, 22), experienceText,
                11, ratioColor, true, TextAnchor.MiddleRight);

            var track = new Rect(xp.x + 8, xp.y + 47, xp.width - 16, 5);
            Fill(track, new Color(0.04f, 0.06f, 0.11f, 0.94f));
            float progress = FormationExperienceProgress(actual, levelAge, purchaseAge);
            Color trackColor = purchaseAge < ExperienceFillSeconds && levelAge < ExperienceLevelBeat
                ? (Color)FormationHudChrome.WarmGold
                : Color.Lerp(FormationHudChrome.TechCyan, FormationHudChrome.WarmGold, flash);
            Fill(new Rect(track.x, track.y, track.width * progress, track.height), trackColor);

            if (populationIncrease > 0 && levelAge >= ExperienceLevelBeat && levelAge < 1.24f)
            {
                float up = levelAge - ExperienceLevelBeat;
                Color color = FormationHudChrome.WarmGold;
                color.a = FeedbackEaseOut(up / .10f) * (1 - FeedbackEase((up - .50f) / .43f));
                EconomyLabel(new Rect(xp.x, xp.y - 21 - 15 * FeedbackEaseOut(up / .58f), xp.width, 20),
                    $"人口上限 +{populationIncrease}", 14, color, true, TextAnchor.MiddleCenter);
            }

            if (!display.MaxLevel)
            {
                string xpPrice = Shop.UnlimitedGold ? "免费" : "4金";
                var btn = new Rect(xp.x + 6, xp.y + 57 + 1.5f * press, xp.width - 12, 23);
                if (Event.current.type == EventType.Repaint)
                {
                    var ctaMask = FormationHudChrome.Pill("xp-cta-pill", 184, 46, 8f);
                    var ctaFace = FormationHudChrome.CtaFace("xp-cta-face", 184, 46, 2.4f, 8f, 2.4f, 8f);
                    var lip = new Rect(btn.x, btn.y + 2f, btn.width, btn.height);
                    FormationHudChrome.DrawTinted(lip, ctaMask,
                        canBuyExperience ? new Color32(22, 56, 94, 255) : new Color32(16, 21, 32, 255));
                    FormationHudChrome.DrawTinted(btn, ctaFace, canBuyExperience
                        ? (xpHovered ? new Color32(60, 134, 210, 255) : new Color32(38, 82, 134, 255))
                        : new Color32(34, 40, 54, 255));
                }
                EconomyLabel(btn, $"经验 +{Shop.PurchasedXP}  {xpPrice}", 11,
                    canBuyExperience ? FormationHudChrome.IvoryText : FormationHudChrome.DimText,
                    true, TextAnchor.MiddleCenter);
                GUI.enabled = canBuyExperience;
                if (TraitHit(xp, "购买团队经验")) BuyExperience();
            }
            else
            {
                var maxPill = new Rect(xp.x + 6, xp.y + 58, xp.width - 12, 21);
                if (Event.current.type == EventType.Repaint)
                    FormationHudChrome.DrawTinted(maxPill, FormationHudChrome.Pill("xp-cta-pill", 184, 46, 8f),
                        new Color(0.96f, 0.79f, 0.41f, 0.14f));
                EconomyLabel(maxPill, "已达满级", 11, FormationHudChrome.WarmGold, true, TextAnchor.MiddleCenter);
            }
        }

        void DrawExperienceLevelNumber(Rect area, int level, float age, float flash)
        {
            var color = Color.Lerp(FormationHudChrome.IvoryText, FormationHudChrome.WarmGold, flash);
            float t = (age - ExperienceLevelBeat) / ExperienceRollSeconds;
            if (t < 0 || t >= 1)
            {
                EconomyLabel(area, level + "级", 20, color, true);
                return;
            }
            float roll = FeedbackEase(t);
            Color old = FormationHudChrome.IvoryText;
            old.a = 1 - roll;
            color.a = roll;
            GUI.BeginGroup(area);
            EconomyLabel(new Rect(0, -12 * roll, area.width, area.height), experienceBeforeLevel.Level + "级", 20, old, true);
            EconomyLabel(new Rect(0, 12 * (1 - roll), area.width, area.height), level + "级", 22, color, true);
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
            => GUI.Label(rect, value, approvedShop.LoopText(size, alignment, color, bold ? 650 : 400));
    }
}
