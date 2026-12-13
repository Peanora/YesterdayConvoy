using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using PreparationPalette = YesterdayConvoy.FormationPreparationPalette;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Color TraitPanel = new Color(.095f, .145f, .18f, 1);
        static readonly Color TraitCard = new Color(.145f, .205f, .24f, 1);
        static readonly Color TraitInk = new Color(.91f, .94f, .95f, 1);
        static readonly Color TraitMuted = new Color(.60f, .68f, .72f, 1);
        static readonly Color TraitSelectionEdge = new Color(1f, .95f, .86f);
        static readonly Color TraitInactiveTierInk = new Color32(105, 108, 96, 255);
        static readonly Regex TraitTierValues = new Regex(@"(?<![\d./])\d+(?:\.\d+)?(?:/\d+(?:\.\d+)?)+");
        static readonly Regex TraitTierRequirement = new Regex(@"(?<!\d)(?<levels>\d+(?:/\d+)*)人(?:档|起|时|且|[：:])?");
        static readonly Regex TraitTierClause = new Regex(
            @"(?:^|(?<=[。；，]))[^\S\r\n]*(?<level>\d+)人[^。\r\n]*?(?:。|(?=[；，][^\S\r\n]*\d+人)|$)",
            RegexOptions.Multiline);
        static readonly Regex TraitValueColorTags = new Regex(@"</?color(?:=#[0-9A-Fa-f]+)?>");
        const float TraitRowHeight = 45;
        const float TraitBadgeSize = 34;
        const float TraitBadgePressSeconds = .065f;
        const float TraitBadgePulseSeconds = .23f;
        const float TraitBadgePressedScale = .89f;
        const float TraitBadgePressedOffset = 2f;
        internal const float TraitRevealSeconds = .18f;
        const int TraitMemberColumns = 4;
        const float TraitMemberRowHeight = 112;
        const float TraitMemberPortraitHeight = 57;

        static readonly AnimationCurve TraitBadgeReboundScale = new AnimationCurve(
            new Keyframe(0f, TraitBadgePressedScale, 0f, 4.5f), new Keyframe(.086f, 1.08f),
            new Keyframe(.156f, .99f), new Keyframe(.22f, 1f));
        static readonly AnimationCurve TraitBadgeReboundOffset = new AnimationCurve(
            new Keyframe(0f, TraitBadgePressedOffset, 0f, -65f), new Keyframe(.086f, -1f), new Keyframe(.22f, 0f));

        bool formationAllTraits;
        Vector2 formationTraitDetailScroll;
        double formationTraitOpenedAt, formationTraitPressedAt, formationTraitPulsedAt;
        string formationTraitPulsedId;

        public static Rect FormationTraitSidebarRect => new Rect(16, 85, 151, 482);
        public static Rect FormationTraitDetailsRect => new Rect(174, FormationStrategyHistoryAnchor.yMax + 8, 438, 507);
        Rect FormationTraitPanelRect
        {
            get
            {
                var panel = FormationTraitSidebarRect;
                if (ReunionHopePanelVisible)
                    panel.yMax = (FormationSeaControlsVisible ? FormationSeaControlsTop : ReunionHopePanelRect.yMin) - 5;
                return panel;
            }
        }
        public string SelectedFormationTraitId => formationInspectedTag;
        public bool FormationTraitDetailsOpen => Campaign != null && SelectedFormationTrait != null;
        public FormationTraitView SelectedFormationTrait => FormationTraitView.For(Campaign, Shop, formationInspectedTag);
        public FormationTraitView[] FormationTraitRows => FormationTraitView.List(Campaign, Shop, formationAllTraits);

        public bool InspectFormationTrait(string id)
        {
            if (Campaign == null || CombatViewActive || Model.Phase != FormationPhase.Preparation ||
                CampaignInteractionBlocked || formationMenuOpen || shopOddsVisible || FormationTraitView.For(Campaign, Shop, id) == null)
                return false;

            if (formationInspectedTag != id)
            {
                formationTraitDetailScroll = Vector2.zero;
                formationTraitOpenedAt = Time.unscaledTimeAsDouble;
            }
            SetMarketVisible(false);
            CloseFormationInspection();
            CloseFormationRouteDetails();
            CloseFormationEquipmentDetails();
            formationInspectedTag = id;
            return true;
        }

        public bool CloseFormationTraitDetails()
        {
            if (formationInspectedTag == null) return false;
            formationInspectedTag = null;
            formationTraitDetailScroll = Vector2.zero;
            if (formationInspectionFromTrait) CloseFormationInspection();
            CancelFormationDrag();
            return true;
        }

        public bool FormationTraitBlocksPoint(Vector2 point) => Campaign != null &&
            (FormationTraitPanelRect.Contains(point) || FormationTraitDetailsOpen && FormationTraitDetailsRect.Contains(point) ||
                ReunionHopePanelVisible && ReunionHopePanelRect.Contains(point));

        static GUIStyle TraitText(int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var style = ApprovedUi.Text(null, size, align, color, bold ? 650 : 400);
            style.wordWrap = true;
            style.clipping = TextClipping.Clip;
            return style;
        }

        static void TraitLabel(Rect rect, string text, int size = 12, Color? color = null, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
            => GUI.Label(rect, text, TraitText(size, color ?? TraitInk, bold, align));

        static bool TraitHit(Rect rect, string tooltip = null)
        {
            FormationPrint.OnActionHover?.Invoke(rect, GUI.enabled);
            return GUI.Button(rect, new GUIContent(string.Empty, tooltip), GUIStyle.none);
        }

        static Color TraitTint(Color color)
        {
            color.a *= GUI.color.a;
            return color;
        }

        void DrawFormationTraitSidebar()
        {
            var rows = FormationTraitRows;
            var panel = FormationTraitPanelRect;
            var list = Rect.MinMaxRect(panel.xMin, panel.yMin + 24, panel.xMax, panel.yMax);
            float height = rows.Length * TraitRowHeight;
            var heading = new Rect(panel.x, panel.y, panel.width, 22);
            if (Event.current.type == EventType.Repaint)
            {
                var headBg = FormationHudChrome.Pill("trait-header-pill", 302, 44, 7f);
                FormationHudChrome.DrawTinted(heading, headBg, new Color(0.06f, 0.09f, 0.16f, 0.90f));
                FormationHudChrome.DrawDiamond(new Vector2(heading.x + 10f, heading.center.y), 3.4f, FormationHudChrome.WarmGold);
            }
            DrawFloatingTraitLabel(new Rect(heading.x + 18, heading.y, 76, heading.height), "军阵羁绊", 12, FormationHudChrome.IvoryText, true);
            var toggle = new Rect(heading.xMax - 45, heading.y + 2, 42, heading.height - 4);
            bool toggleHover = GUI.enabled && toggle.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var togPill = FormationHudChrome.Pill("trait-toggle-pill", 84, 36, 5f);
                FormationHudChrome.DrawTinted(toggle, togPill, formationAllTraits
                    ? new Color(0.24f, 0.48f, 0.78f, toggleHover ? 0.55f : 0.36f)
                    : new Color(0.18f, 0.24f, 0.36f, toggleHover ? 0.78f : 0.52f));
                ApprovedUi.Border(toggle, formationAllTraits ? (Color)FormationHudChrome.TechCyan : new Color(0.45f, 0.55f, 0.72f, 0.55f));
            }
            TraitLabel(toggle, formationAllTraits ? "本局" : "全部", 10,
                formationAllTraits ? FormationHudChrome.TechCyan : FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
            if (TraitHit(toggle, "切换全部羁绊与本局羁绊"))
            {
                formationAllTraits = !formationAllTraits;
                campaignTraitScroll = Vector2.zero;
                CancelFormationDrag();
            }

            bool pointerInList = list.Contains(Event.current.mousePosition);
            float width = list.width - (height > list.height ? 16 : 0);
            var capsuleTex = FormationHudChrome.TraitCapsule("trait-row-capsule", 302, 84);
            var capsuleBorder = FormationHudChrome.ChamferBorder("trait-row-border", 302, 84, 4f, 14f, 14f, 4f, 2.4f);
            campaignTraitScroll = ApprovedUi.BeginDragScrollView(list, campaignTraitScroll,
                new Rect(0, 0, width, Mathf.Max(list.height, height)));
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                var bounds = new Rect(0, i * TraitRowHeight, width, TraitRowHeight - 4);
                bool selected = formationInspectedTag == row.Id;
                bool hovered = GUI.enabled && pointerInList && bounds.Contains(Event.current.mousePosition);
                TrackFormationUiHover("trait-" + row.Id, bounds, GUI.enabled && pointerInList);
                int control = GUIUtility.GetControlID(row.Id.GetHashCode(), FocusType.Passive, bounds);
                bool clicked = HandleTraitRowClick(control, hovered);
                if (clicked && (selected ? CloseFormationTraitDetails() : InspectFormationTrait(row.Id)))
                {
                    PlayFormationUiSound(selected ? FormationUiSound.DrawerClose : FormationUiSound.DrawerOpen);
                    formationTraitPulsedId = row.Id;
                    formationTraitPulsedAt = Time.unscaledTimeAsDouble;
                    selected = !selected;
                }

                bool pressed = hovered && GUIUtility.hotControl == control;
                if (Event.current.type == EventType.Repaint)
                {
                    Color tierColor = SynergyBadgePresentation.ColorFor(row.Grade);
                    Color baseBg = row.Active
                        ? Color.Lerp(new Color(0.09f, 0.13f, 0.22f, 0.92f), new Color(tierColor.r, tierColor.g, tierColor.b, 0.92f), 0.16f)
                        : new Color(0.06f, 0.09f, 0.15f, 0.84f);
                    if (hovered && !selected) baseBg = Color.Lerp(baseBg, new Color(0.24f, 0.34f, 0.52f, 0.95f), 0.25f);
                    FormationHudChrome.DrawTinted(bounds, capsuleTex, baseBg);

                    if (row.Active)
                        Fill(new Rect(bounds.x + 1, bounds.y + 4, 2.5f, bounds.height - 8), tierColor);

                    Color rim = selected ? (Color)FormationHudChrome.WarmGold
                        : hovered ? FormationHudChrome.TechCyan
                        : row.Active ? new Color(tierColor.r, tierColor.g, tierColor.b, 0.58f)
                        : new Color(0.32f, 0.40f, 0.54f, 0.42f);
                    FormationHudChrome.DrawTinted(bounds, capsuleBorder, rim);
                }

                DrawFloatingTraitEmblem(new Vector2(23, bounds.y + 20), row, selected, hovered, pressed);
                DrawFloatingTraitLabel(new Rect(49, bounds.y + 3, bounds.width - 54, 18), row.Name, 13,
                    row.Active ? FormationHudChrome.IvoryText : FormationHudChrome.MutedText, row.Active);
                DrawFloatingTraitThresholds(new Rect(49, bounds.y + 22, bounds.width - 56, 15), row);
            }
            if (rows.Length == 0)
            {
                var emptyBox = new Rect(0, 2, width, 34);
                if (Event.current.type == EventType.Repaint)
                    FormationHudChrome.DrawTinted(emptyBox, capsuleTex, new Color(0.06f, 0.09f, 0.15f, 0.84f));
                TraitLabel(new Rect(8, 2, width - 16, 34), "上阵角色后显示羁绊", 11, FormationHudChrome.MutedText);
            }
            GUI.EndScrollView();
        }

        bool HandleTraitRowClick(int control, bool hovered)
        {
            var input = Event.current;
            switch (input.GetTypeForControl(control))
            {
                case EventType.MouseDown when hovered && input.button == 0 && GUIUtility.hotControl == 0:
                    GUIUtility.hotControl = control;
                    formationTraitPressedAt = Time.unscaledTimeAsDouble;
                    formationTraitPulsedId = null;
                    input.Use();
                    break;
                case EventType.MouseUp when input.button == 0 && GUIUtility.hotControl == control:
                    GUIUtility.hotControl = 0;
                    input.Use();
                    return hovered;
            }
            return false;
        }

        void DrawFloatingTraitEmblem(Vector2 center, FormationTraitView row, bool selected, bool hovered, bool pressed)
        {
            float scale = 1f, offset = 0f, counterOffset = 0f;
            float pulseElapsed = formationTraitPulsedId == row.Id
                ? (float)(Time.unscaledTimeAsDouble - formationTraitPulsedAt) : TraitBadgePulseSeconds;
            if (pressed)
            {
                float remaining = 1f - Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - formationTraitPressedAt) / TraitBadgePressSeconds);
                float amount = 1f - remaining * remaining * remaining;
                scale = Mathf.Lerp(1f, TraitBadgePressedScale, amount);
                offset = TraitBadgePressedOffset * amount;
                counterOffset = amount;
            }
            else if (pulseElapsed < TraitBadgePulseSeconds)
            {
                scale = TraitBadgeReboundScale.Evaluate(pulseElapsed);
                offset = TraitBadgeReboundOffset.Evaluate(pulseElapsed);
            }

            Vector2 faceCenter = center + Vector2.up * offset;
            if (selected || hovered)
            {
                var edge = TraitSelectionEdge;
                edge.a = pressed ? 1f : selected ? .94f : .65f;
                float stroke = pressed ? 1.6f : selected ? 1.25f : 1f;
                DrawTraitDiamond(faceCenter, TraitBadgeSize * scale + 3f, edge, stroke);
            }
            if (pulseElapsed < TraitBadgePulseSeconds)
            {
                float progress = pulseElapsed / TraitBadgePulseSeconds;
                var flash = TraitSelectionEdge;
                flash.a = .95f * Mathf.Pow(1f - progress, 1.6f);
                float diameter = Mathf.Lerp(33f, 40f, 1f - (1f - progress) * (1f - progress));
                DrawTraitDiamond(faceCenter, diameter, flash, 1.4f);
            }
            if (selected)
                DrawTraitDiamond(center - Vector2.right * 20.5f, 3.4f, TraitSelectionEdge, 0f);

            var badge = new Rect(center.x - TraitBadgeSize * .5f, center.y - TraitBadgeSize * .5f, TraitBadgeSize, TraitBadgeSize);
            SynergyBadgePresentation.DrawBadge(badge, row.Name, row.Grade, row.Count, null, scale, offset, counterOffset);
        }

        static void DrawTraitDiamond(Vector2 center, float diameter, Color tint, float stroke)
        {
            float half = diameter / (2f * Mathf.Sqrt(2f));
            var shape = new Rect(center.x - half, center.y - half, 2f * half, 2f * half);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, center);
            try
            {
                if (stroke > 0f) ApprovedUi.Border(shape, tint, stroke);
                else Fill(shape, tint);
            }
            finally { GUI.matrix = matrix; }
        }

        static void DrawFloatingTraitThresholds(Rect rect, FormationTraitView row)
        {
            var levels = row.Rule.Levels;
            float step = Mathf.Min(19, rect.width / levels.Length);
            float pillWidth = Mathf.Min(rect.width, levels.Length * step + 4f);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(new Rect(rect.x - 2f, rect.y + 1f, pillWidth, rect.height - 2f),
                    FormationHudChrome.Pill("trait-thresh-pill", 140, 26, 4f), new Color(0.03f, 0.05f, 0.09f, 0.72f));
            for (int i = 0; i < levels.Length; i++)
            {
                int level = levels[i];
                bool active = level == row.ActiveLevel;
                Color ink = active ? SynergyBadgePresentation.ColorFor(row.Grade) : level < row.ActiveLevel ? EconomyIce : FormationHudChrome.DimText;
                DrawFloatingTraitLabel(new Rect(rect.x + i * step, rect.y, step - 2, rect.height),
                    level.ToString(), 10, ink, active);
                if (i < levels.Length - 1)
                    DrawFloatingTraitLabel(new Rect(rect.x + (i + 1) * step - 5, rect.y, 5, rect.height),
                        "/", 9, FormationHudChrome.DimText, false);
            }
        }

        static void DrawFloatingTraitLabel(Rect rect, string text, int size, Color ink, bool bold)
        {
            var shadow = rect;
            shadow.y += 1;
            TraitLabel(shadow, text, size, new Color(.02f, .035f, .065f, .9f), bold);
            TraitLabel(rect, text, size, ink, bold);
        }

        void DrawCampaignTraitOverlay()
        {
            if (Model.Phase != FormationPhase.Preparation) { CloseFormationTraitDetails(); return; }
            if (Campaign == null || CampaignInteractionBlocked || formationMenuOpen || shopOddsVisible) return;
            var view = SelectedFormationTrait;
            if (view == null) return;

            var panel = BeginFormationDetailReveal(FormationTraitDetailsRect, formationTraitOpenedAt, -13, out var previous);
            try { DrawFormationTraitDetails(view, panel); }
            finally { EndFormationDetailReveal(previous); }
        }

        static Rect BeginFormationDetailReveal(Rect bounds, double openedAt, float offset, out Color previous)
        {
            float progress = Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - openedAt) / TraitRevealSeconds));
            float reveal = 1 - (1 - progress) * (1 - progress) * (1 - progress);
            previous = GUI.color;
            GUI.BeginGroup(bounds);
            GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * Mathf.Lerp(.20f, 1, progress));
            return new Rect(Mathf.Lerp(offset, 0, reveal), 0, bounds.width, bounds.height);
        }

        static void EndFormationDetailReveal(Color previous)
        {
            GUI.color = previous;
            GUI.EndGroup();
        }

        static void DrawFormationDetailFrame(Rect panel)
        {
            if (Event.current.type != EventType.Repaint) return;
            var bezel = FormationHudChrome.NavyConsoleBezel("detail-drawer-bezel", 450, 507, 4f, 14f, 4f, 14f);
            FormationHudChrome.DrawTinted(panel, bezel, Color.white);
            Fill(new Rect(panel.x + 2, panel.y + 3, panel.width - 4, 56), TraitTint(new Color(0.11f, 0.17f, 0.29f, 0.90f)));
            Fill(new Rect(panel.x + 10, panel.y + 59, panel.width - 20, 1), TraitTint(new Color(0.96f, 0.79f, 0.41f, 0.42f)));
        }

        static bool FormationDetailClosePressed(Rect panel, string tooltip)
        {
            var close = new Rect(panel.xMax - 35, panel.y + 8, 26, 28);
            if (GUI.enabled && close.Contains(Event.current.mousePosition)) Fill(close, TraitTint(FormationHudChrome.CrimsonTop));
            TraitLabel(close, "×", 22, FormationHudChrome.IvoryText, false, TextAnchor.MiddleCenter);
            return TraitHit(close, tooltip);
        }

        void DrawFormationTraitDetails(FormationTraitView view, Rect panel)
        {
            DrawFormationDetailFrame(panel);
            SynergyBadgePresentation.DrawBadge(new Rect(panel.x + 15, panel.y + 11, 38, 38), view.Name, view.Grade, view.Count, null);
            TraitLabel(new Rect(panel.x + 64, panel.y + 8, 180, 26), view.Name, 21, FormationHudChrome.IvoryText, true);
            string countInfo = (view.IsFaction ? "阵营" : "流派") +
                (FormationEconomyV09.IsTrait(view.Id) ? " · 持有 " : " · 上阵 ") + view.Count +
                (view.NextLevel > 0 ? " · 差 " + view.MissingForNext + " 人" : " · 已满档") +
                (view.HighestBadgeRequirement > 0 ? " · 彩需" + view.HighestBadgeRequirement + "徽章" : "");
            TraitLabel(new Rect(panel.x + 64, panel.y + 35, panel.width - 78, 20), countInfo, 12, FormationHudChrome.MutedText);
            TraitLabel(new Rect(panel.xMax - 151, panel.y + 10, 106, 22),
                view.Active ? view.ActiveLevel + "人激活" : "未激活", 13,
                view.Active ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.MutedText, true, TextAnchor.MiddleRight);
            if (FormationDetailClosePressed(panel, "关闭")) { CloseFormationTraitDetails(); return; }

            var body = new Rect(panel.x + 13, panel.y + 69, panel.width - 19, panel.height - 78);
            float width = body.width - 17;
            string ruleText = FormationAssaultTuning.Describe(view.Id, view.Rule.Effect, PvpModeActive);
            var effect = new GUIContent(ColorFormationTraitValues(view, ruleText));
            string extraDescription = view.Rule.Extra;
            if (view.Id == "连击")
                extraDescription += $" 裂兽在6与8人档每次补击额外多回{FormationBattleModel.RiftbeastComboSPBonus}点自然技力。";
            if (FormationEconomyV09.IsTrait(view.Id)) extraDescription += "\n" + Campaign.Economy.Detail(view.Id);
            var extra = new GUIContent(ColorFormationTraitValues(view, extraDescription));
            var effectStyle = TraitText(14, FormationHudChrome.IvoryText, false, TextAnchor.UpperLeft);
            effectStyle.richText = true;
            float effectHeight = effectStyle.CalcHeight(effect, width);
            float extraHeight = string.IsNullOrWhiteSpace(extra.text) ? 0 : 5 + effectStyle.CalcHeight(extra, width);
            float membersHeight = Mathf.Ceil(view.Members.Count / (float)TraitMemberColumns) * TraitMemberRowHeight;
            bool hasBadgeMembers = view.BadgeMembers.Count > 0;
            float badgeHeight = hasBadgeMembers
                ? 30 + Mathf.Ceil(view.BadgeMembers.Count / (float)TraitMemberColumns) * TraitMemberRowHeight
                : 0;
            const float tierHeight = 60;
            const float sectionHeadingHeight = 27;
            float contentHeight = tierHeight + 2 * sectionHeadingHeight + effectHeight + extraHeight + 9 + membersHeight + badgeHeight;
            bool pointerInBody = body.Contains(Event.current.mousePosition);
            formationTraitDetailScroll = ApprovedUi.BeginDragScrollView(body, formationTraitDetailScroll,
                new Rect(0, 0, width, Mathf.Max(body.height, contentHeight)));

            TraitLabel(new Rect(0, 0, width, 22), "档位", 14, FormationHudChrome.WarmGold, true);
            DrawFormationTraitTiers(view, width);
            float y = tierHeight;
            DrawFormationTraitSection(y, width, "效果");
            y += sectionHeadingHeight;
            GUI.Label(new Rect(0, y, width, effectHeight), effect, effectStyle);
            y += effectHeight;
            if (extraHeight > 0)
            {
                GUI.Label(new Rect(0, y + 5, width, extraHeight - 5), extra, effectStyle);
                y += extraHeight;
            }
            y += 9;
            DrawFormationTraitSection(y, width, "成员");
            y += sectionHeadingHeight;
            DrawFormationTraitMembers(view.Members, y, width, pointerInBody);
            if (hasBadgeMembers)
            {
                y += membersHeight;
                DrawFormationTraitSection(y, width, "徽章成员");
                DrawFormationTraitMembers(view.BadgeMembers, y + 30, width, pointerInBody);
            }
            GUI.EndScrollView();
        }

        static string ColorFormationTraitValues(FormationTraitView view, string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var levels = view.Rule.Levels;
            string muted = ColorUtility.ToHtmlStringRGB(FormationHudChrome.DimText);
            string active = ColorUtility.ToHtmlStringRGB(FormationHudChrome.WarmGoldLight);
            string coloredValues = TraitTierValues.Replace(text, match =>
            {
                var values = match.Value.Split('/');
                int chosen = System.Array.IndexOf(levels, view.ActiveLevel);
                var requirement = TraitTierRequirement.Match(text, match.Index);
                // An explicit tier list before a later pair of amounts changes which tiers the pair describes.
                foreach (Match candidate in TraitTierRequirement.Matches(text))
                {
                    if (candidate.Index > match.Index) break;
                    requirement = candidate;
                }
                if (requirement.Success && requirement.Index < match.Index)
                {
                    int start = requirement.Index + requirement.Length;
                    string[] required = requirement.Groups["levels"].Value.Split('/');
                    if (required.Length == values.Length && text.IndexOfAny(new[] { '。', '；', '\n' }, start, match.Index - start) < 0)
                        chosen = System.Array.IndexOf(required, view.ActiveLevel.ToString());
                    else if (values.Length != levels.Length) return match.Value;
                }
                else if (values.Length != levels.Length) return match.Value;

                for (int i = 0; i < values.Length; i++)
                    values[i] = "<color=#" + (i == chosen ? active : muted) + ">" + values[i] + "</color>";
                return string.Join("/", values);
            });
            return TraitTierClause.Replace(coloredValues, clause =>
            {
                if (!int.TryParse(clause.Groups["level"].Value, out int level) ||
                    System.Array.IndexOf(levels, level) < 0 || level <= view.ActiveLevel)
                    return clause.Value;
                // A locked clause is uniformly pale, including any tier values formatted above.
                return "<color=#" + muted + ">" + TraitValueColorTags.Replace(clause.Value, "") + "</color>";
            });
        }

        static void DrawFormationTraitTiers(FormationTraitView view, float width)
        {
            float tierStep = width / view.Rule.Levels.Length;
            for (int i = 0; i < view.Rule.Levels.Length; i++)
            {
                int level = view.Rule.Levels[i];
                var tier = new Rect(i * tierStep, 24, tierStep - 4, 28);
                bool current = level == view.ActiveLevel;
                bool achieved = level <= view.ActiveLevel;
                bool next = level == view.NextLevel;
                Fill(tier, TraitTint(current ? new Color(0.22f, 0.28f, 0.42f, 0.94f)
                    : next ? new Color(0.14f, 0.20f, 0.32f, 0.90f) : new Color(0.08f, 0.11f, 0.19f, 0.86f)));
                Fill(new Rect(tier.x, tier.yMax - 2, tier.width, 2), TraitTint(current ? (Color)FormationHudChrome.WarmGold :
                    next ? (Color)FormationHudChrome.TechCyan : achieved ? new Color(0.41f, 0.79f, 1f, 0.65f) : new Color(0.28f, 0.34f, 0.46f, 0.55f)));
                string status = current ? " · 当前" : achieved ? " · 达成" : "";
                TraitLabel(tier, level + "人" + status, 13, current ? (Color)FormationHudChrome.WarmGoldLight :
                    next ? (Color)FormationHudChrome.TechCyan : achieved ? FormationHudChrome.IvoryText : FormationHudChrome.DimText,
                    current || next, TextAnchor.MiddleCenter);
            }
        }

        static void DrawFormationTraitSection(float y, float width, string title)
        {
            Fill(new Rect(0, y, width - 4, 1), TraitTint(new Color(0.45f, 0.56f, 0.74f, 0.28f)));
            TraitLabel(new Rect(0, y + 3, width, 22), title, 14, FormationHudChrome.WarmGold, true);
        }

        void DrawFormationTraitMembers(IReadOnlyList<FormationTraitMemberView> members, float y, float width, bool pointerInBody)
        {
            float step = width / TraitMemberColumns;
            for (int i = 0; i < members.Count; i++)
            {
                var member = members[i];
                var tile = new Rect(i % TraitMemberColumns * step, y + i / TraitMemberColumns * TraitMemberRowHeight,
                    step - 5, TraitMemberRowHeight - 5);
                bool lineup = member.State == FormationTraitMemberState.Lineup;
                bool owned = member.State != FormationTraitMemberState.Missing;
                bool selected = IsFormationTraitMemberInspected(member);
                bool hovered = GUI.enabled && pointerInBody && tile.Contains(Event.current.mousePosition);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(tile, FormationHudChrome.BenchOccupiedBackdrop(member.Cost, 196, 214),
                        owned ? Color.white : new Color(0.55f, 0.58f, 0.65f, 0.82f));
                    Fill(new Rect(tile.x + 1, tile.y + TraitMemberPortraitHeight, tile.width - 2, tile.height - TraitMemberPortraitHeight - 1),
                        TraitTint(lineup ? new Color(0.11f, 0.22f, 0.36f, 0.94f) : new Color(0.06f, 0.09f, 0.15f, 0.92f)));
                    Fill(new Rect(tile.x + 1, tile.y + TraitMemberPortraitHeight, tile.width - 2, 1.5f),
                        TraitTint(FormationHudChrome.FeeColor(member.Cost)));
                }

                Color previous = GUI.color;
                GUI.color = owned ? previous : TraitTint(new Color(.65f, .68f, .74f, .75f));
                ApprovedShopPresentation.DrawTestPortrait(new Rect(tile.x + 12, tile.y + 3, tile.width - 24, TraitMemberPortraitHeight - 7),
                    FormationUnitArt.For(member.CardId)?.Portrait);
                GUI.color = previous;
                TraitLabel(new Rect(tile.x + 5, tile.y + 2, 18, 18), member.Cost.ToString(), 11, FormationHudChrome.FeeColor(member.Cost), true);
                TraitLabel(new Rect(tile.x + 3, tile.y + TraitMemberPortraitHeight + 1, tile.width - 6, 30), member.Name,
                    12, lineup ? FormationHudChrome.IvoryText : owned ? FormationHudChrome.IvoryText : FormationHudChrome.MutedText, owned, TextAnchor.MiddleCenter);
                TraitLabel(new Rect(tile.x + 2, tile.y + TraitMemberPortraitHeight + 30, tile.width - 4, 17), member.StateText,
                    11, lineup ? (Color)FormationHudChrome.TechCyan : owned ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.DimText, lineup, TextAnchor.MiddleCenter);
                if (selected || hovered)
                    ApprovedUi.Border(tile, TraitTint(selected ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.TechCyan), selected ? 2 : 1);
                if (TraitHit(tile, member.Name) && pointerInBody)
                    ToggleFormationTraitMemberInspection(member);
            }
        }
    }
}
