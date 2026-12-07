using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float SettlementLifeAt = .30f;
        const float SettlementLedgerAt = 2f;
        const float SettlementActionsAt = 2.90f;
        static readonly Color SettlementPaper = new Color32(18, 25, 42, 246);
        static readonly Color SettlementInk = FormationHudChrome.IvoryText;
        static readonly Color SettlementMuted = FormationHudChrome.MutedText;
        static readonly Color SettlementEdge = FormationHudChrome.MutedGold;
        static readonly Color SettlementRule = new Color(0.45f, 0.56f, 0.74f, 0.30f);
        static readonly Color SettlementHealth = FormationHudChrome.TechCyan;
        static readonly Color SettlementTrack = new Color32(10, 14, 24, 240);
        static readonly Color SettlementDebit = FormationHudChrome.CrimsonAccent;
        static readonly Color SettlementIncome = FormationHudChrome.WarmGold;
        static readonly string[] SettlementBallColors = { "白", "蓝", "金", "彩" };

        float campaignSettlementElapsed;
        int campaignSettlementBattleGold;
        bool campaignSettlementHasLootRow;

        internal bool CampaignSettlementResultVisible => Campaign is { IsPractice: false, LastBattleSettlement: { } result } &&
            Model is { Phase: FormationPhase.Won or FormationPhase.Lost } &&
            result.NodeId == Campaign.CurrentNode.Id && !campaignResultSummaryOpen;
        internal float CampaignSettlementElapsed => CampaignSettlementResultVisible ? campaignSettlementElapsed : 0;
        internal bool CampaignSettlementLifeVisible => CampaignSettlementResultVisible && CampaignSettlementElapsed >= SettlementLifeAt;
        internal bool CampaignSettlementLedgerVisible => CampaignSettlementResultVisible && CampaignSettlementElapsed >= SettlementLedgerAt;
        internal bool CampaignSettlementActionsVisible => CampaignSettlementResultVisible && CampaignSettlementElapsed >= SettlementActionsAt;
        internal bool CampaignSettlementKeepsBattleView => CampaignSettlementResultVisible && !CampaignSettlementActionsVisible;
        internal Rect CampaignSettlementPanelRect
        {
            get
            {
                if (!CampaignSettlementResultVisible) return Rect.zero;
                float elapsed = CampaignSettlementElapsed;
                float expand = SettlementMotion(elapsed, 1.80f, 2.20f);
                float appear = SettlementMotion(elapsed, .05f, .30f);
                return new Rect(287, Mathf.Lerp(213, 112, expand) + 8 * (1 - appear),
                    706, Mathf.Lerp(250, campaignSettlementHasLootRow ? 505 : 455, expand));
            }
        }
        internal Rect CampaignSettlementContinueRect
        {
            get
            {
                var panel = CampaignSettlementPanelRect;
                return CampaignSettlementResultVisible ? new Rect(panel.xMax - 210, panel.yMax - 65, 175, 41) : Rect.zero;
            }
        }

        bool CampaignSettlementBlocksPoint(Vector2 point) => CampaignSettlementKeepsBattleView ||
            CampaignSettlementResultVisible && CampaignSettlementPanelRect.Contains(point);

        void StartCampaignSettlementPresentation(int battleGold)
        {
            campaignSettlementElapsed = 0;
            campaignSettlementBattleGold = battleGold;
            campaignSettlementHasLootRow = Campaign.LastBattleSettlement.Drops.Count > 0;
            PlayFormationUiSound(Campaign.LastBattleSettlement.Won ? FormationUiSound.BattleVictory : FormationUiSound.BattleDefeat);
        }

        void TickCampaignSettlementPresentation()
        {
            if (!CampaignSettlementKeepsBattleView) return;
            // A hitch or a suspended window should not skip an entire visible beat.
            campaignSettlementElapsed = Mathf.Min(SettlementActionsAt,
                campaignSettlementElapsed + Mathf.Min(Time.unscaledDeltaTime, .10f));
        }

        static float SettlementMotion(float elapsed, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, elapsed));

        static Color SettlementFade(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);

        static void SettlementText(Rect rect, string text, int size, Color color, float alpha,
            int weight = 400, TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (size >= 20)
            {
                var previous = GUI.color;
                GUI.color = SettlementFade(previous, alpha);
                FormationPrint.Text(rect, text, size, color, weight >= 500, align);
                GUI.color = previous;
            }
            else GUI.Label(rect, text, ApprovedUi.Text(null, size, align, SettlementFade(color, alpha), weight));
        }

        void DrawCampaignResult()
        {
            if (!CampaignSettlementResultVisible) return;
            var result = Campaign.LastBattleSettlement;
            float elapsed = CampaignSettlementElapsed;
            float appear = SettlementMotion(elapsed, .05f, .30f);
            Fill(new Rect(0, 0, 1280, 720), SettlementFade(new Color32(29, 31, 27, 143),
                SettlementMotion(elapsed, 0, .30f)));
            if (appear <= 0) return;

            var r = CampaignSettlementPanelRect;
            Fill(new Rect(r.x + 3, r.y + 6, r.width, r.height), SettlementFade(new Color32(4, 6, 12, 110), appear));
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("settlement-cw-bezel", 706, 505, 6f, 18f, 6f, 18f);
                FormationHudChrome.DrawTinted(r, bezel, new Color(1f, 1f, 1f, appear));
            }
            Fill(new Rect(r.x + 6, r.y, r.width - 12, 3), SettlementFade(result.Won ? SettlementIncome : SettlementDebit, appear));
            float x = r.x + 35, right = r.xMax - 35, y = r.y, width = right - x;
            string kind = Campaign.CurrentNode.Kind == "战斗战备" ? "战斗" : Campaign.CurrentNode.Kind;
            if (kind == "奖励") kind = "奖励战";
            var nodeStamp = new Rect(x, y + 19, 40, 20);
            Fill(nodeStamp, SettlementFade(FormationHudChrome.CrimsonTop, appear));
            SettlementText(nodeStamp, result.NodeId, 13, Color.white, appear, 700, TextAnchor.MiddleCenter);
            SettlementText(new Rect(x + 50, y + 15, width - 50, 27), kind, 15, SettlementHealth, appear, 650);
            SettlementText(new Rect(x, y + 41, width, 49), result.Won ? "蓝门突破" : "挑战失利", 38,
                result.Won ? (Color)FormationHudChrome.WarmGoldLight : SettlementInk, appear, 700);
            string outcome = result.Won ? "胜利" : Model.RemainingDefenders > 0
                ? $"超时 · 剩 {Model.RemainingDefenders}/{Model.InitialDefenderCount} 敌" : "超时 · 未进蓝门";
            if (result.Won)
            {
                var seal = new Rect(right - 80, y + 57, 80, 31);
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-2, seal.center);
                ApprovedUi.Border(seal, SettlementFade(SettlementDebit, appear));
                ApprovedUi.Border(new Rect(seal.x + 3, seal.y + 3, seal.width - 6, seal.height - 6), SettlementFade(SettlementDebit, appear));
                SettlementText(seal, outcome, 16, SettlementDebit, appear, 700, TextAnchor.MiddleCenter);
                GUI.matrix = matrix;
            }
            else SettlementText(new Rect(right - 225, y + 51, 225, 38), outcome, 18, SettlementDebit, appear, 650, TextAnchor.MiddleRight);
            Fill(new Rect(x, y + 101, width, 1), SettlementFade(SettlementRule, appear));

            DrawCampaignSettlementLife(result, x, right, y, elapsed);
            if (CampaignSettlementLedgerVisible)
                DrawCampaignSettlementLedger(result, x, right, y, elapsed);
            DrawCampaignSettlementAction(elapsed);
        }

        void DrawCampaignSettlementLife(FormationCampaignRun.BattleSettlement result, float x, float right, float y, float elapsed)
        {
            float before = SettlementMotion(elapsed, SettlementLifeAt, .46f);
            if (before <= 0) return;
            SettlementText(new Rect(x, y + 119, 250, 32), "队伍生命", 20, SettlementInk, before, 700);
            SettlementText(new Rect(x, y + 173, 84, 48), result.SquadHPBefore.ToString(), 39, SettlementMuted, before);
            float after = SettlementMotion(elapsed, .42f, .60f);
            float debit = SettlementMotion(elapsed, .59f, 1.01f);
            float status = SettlementMotion(elapsed, .67f, 1.03f);
            float health = Mathf.Lerp(result.SquadHPBefore, result.SquadHPAfter, debit);
            int damage = result.SquadHPBefore - result.SquadHPAfter;
            SettlementText(new Rect(x + 84, y + 173, 60, 48), "→", 29, SettlementMuted, after);
            SettlementText(new Rect(x + 145, y + 144 + 5 * (1 - after), 160, 82), Mathf.RoundToInt(health).ToString(),
                72, damage > 0 ? SettlementDebit : SettlementHealth, after, 700);
            float bar = x + 326, width = right - bar;
            Fill(new Rect(bar, y + 178, width, 8), SettlementFade(SettlementTrack, before));
            float current = width * Mathf.Clamp01(health / 100f);
            Fill(new Rect(bar, y + 178, current, 8), SettlementFade(SettlementHealth, before));
            if (damage > 0)
            {
                float original = width * Mathf.Clamp01(result.SquadHPBefore / 100f);
                float mark = 1 - SettlementMotion(elapsed, 1.22f, 1.62f);
                Fill(new Rect(bar + current, y + 178, original - current, 8), SettlementFade(SettlementDebit, mark));
            }
            string caption = result.LastStandTriggered ? "名刀触发 · 保留 1 生命" :
                damage == 0 ? "无损通关" : $"生命 -{damage}";
            var captionColor = result.LastStandTriggered || damage > 0 ? SettlementDebit : SettlementHealth;
            SettlementText(new Rect(bar, y + 191, width, 29), caption, 18, captionColor, status, 500);
        }

        void DrawCampaignSettlementLedger(FormationCampaignRun.BattleSettlement result, float x, float right,
            float y, float elapsed)
        {
            float reveal = SettlementMotion(elapsed, SettlementLedgerAt, 2.26f);
            float width = right - x;
            Fill(new Rect(x, y + 237, width, 1), SettlementFade(SettlementRule, reveal));
            SettlementText(new Rect(x, y + 246, width, 28), "本关收益", 20, SettlementInk, reveal, 500);
            DrawCampaignIncomeColumn(x, y, "基础金币", result.BaseGold, SettlementIncome, elapsed, 2.06f);
            DrawCampaignIncomeColumn(x + 223, y, "利息", result.Interest, SettlementHealth, elapsed, 2.18f);
            DrawCampaignIncomeColumn(x + 445, y, "经验", result.Experience, SettlementHealth, elapsed, 2.30f);
            Fill(new Rect(x + 201, y + 287, 1, 56), SettlementFade(SettlementRule, reveal));
            Fill(new Rect(x + 423, y + 287, 1, 56), SettlementFade(SettlementRule, reveal));

            var extras = new List<string>(5);
            if (result.Streak > 0)
                extras.Add(result.SpecialtyStreakBonus > 0 ? $"连胜 +{result.Streak}（专项 +{result.SpecialtyStreakBonus}）" :
                    $"连胜 +{result.Streak}");
            if (result.DebtPaid > 0) extras.Add($"偿债 −{result.DebtPaid}");
            if (result.BonusGold > 0) extras.Add($"其他金币 +{result.BonusGold}");
            if (campaignSettlementBattleGold > 0) extras.Add($"战斗技能 +{campaignSettlementBattleGold}");
            if (extras.Count > 0) extras.Add($"实收金币 +{result.Gold + campaignSettlementBattleGold}");
            float details = SettlementMotion(elapsed, 2.35f, 2.63f);
            SettlementText(new Rect(x, y + 349, width, 20), string.Join("  ·  ", extras), 15, SettlementMuted, details);
            string progress = Campaign.CurrentNode.Kind == "遭遇" ? $"守军生命削减 {Model.EncounterProgress:P1}" : "";
            if (result.Hope > 0)
            {
                string hopeLine = result.HopeMilestones.Length > 0
                    ? $"希望 +{result.Hope}（里程碑 {string.Join("/", result.HopeMilestones)} 达成）"
                    : $"希望 +{result.Hope}";
                progress = progress.Length > 0 ? $"{hopeLine}  ·  {progress}" : hopeLine;
            }
            if (Campaign.LastRiftbeastGrowthAward > 0)
            {
                if (progress.Length > 0) progress += "  ·  ";
                progress += $"裂兽成长 +{Campaign.LastRiftbeastGrowthAward} 层（{Campaign.RiftbeastGrowthLayers}/12）";
            }
            SettlementText(new Rect(x, y + 369, width, 20), progress, 15,
                result.HopeMilestones.Length > 0 ? SettlementIncome : SettlementMuted, details,
                result.HopeMilestones.Length > 0 ? 600 : 400);

            if (!campaignSettlementHasLootRow)
                return;
            float loot = SettlementMotion(elapsed, 2.51f, 2.80f);
            Fill(new Rect(x, y + 394, width, 1), SettlementFade(SettlementRule, loot));
            SettlementText(new Rect(x, y + 399, width, 29), "战利品", 20, SettlementInk, loot, 500);
            foreach (string color in SettlementBallColors)
            {
                int count = result.Drops.Count(drop => drop.Color == color);
                if (count == 0) continue;
                var art = SupplyOrbArt(color);
                if (art != null)
                {
                    var old = GUI.color;
                    GUI.color = SettlementFade(old, loot);
                    GUI.DrawTexture(new Rect(x, y + 429, 25, 25), art, ScaleMode.ScaleToFit, true);
                    GUI.color = old;
                }
                SettlementText(new Rect(x + 31, y + 426, 58, 30), $"{color}球 ×{count}", 15, SettlementMuted, loot);
                x += 97;
            }
            int components = result.Drops.Count(drop => drop.Component != null);
            if (components > 0)
                SettlementText(new Rect(x, y + 426, 64, 30), $"散件 ×{components}", 15, SettlementMuted, loot);
        }

        static void DrawCampaignIncomeColumn(float x, float y, string title, int value, Color color, float elapsed, float start)
        {
            float alpha = SettlementMotion(elapsed, start, start + .25f);
            float rise = 7 * (1 - alpha);
            SettlementText(new Rect(x, y + 274 + rise, 190, 30), title, 15, SettlementMuted, alpha);
            SettlementText(new Rect(x, y + 301 + rise, 190, 44), value > 0 ? $"+{value}" : value.ToString(), 37, color, alpha, 650);
        }

        void DrawCampaignSettlementAction(float elapsed)
        {
            float alpha = SettlementMotion(elapsed, 2.75f, SettlementActionsAt);
            if (alpha <= 0) return;
            var rect = CampaignSettlementContinueRect;
            string next = Campaign.HasBlockingChoice ? "请先完成选择" : Campaign.Finished ? "查看结算" : "下一关";
            bool wasEnabled = GUI.enabled;
            bool available = wasEnabled && CampaignSettlementActionsVisible && !Campaign.HasBlockingChoice && openingGroundBall == null;
            bool hover = available && rect.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var pill = FormationHudChrome.Pill("settlement-next-pill", 350, 82, 8f);
                Color bg = available
                    ? (hover ? (Color)FormationHudChrome.CrimsonHoverTop : FormationHudChrome.CrimsonTop)
                    : new Color(0.14f, 0.18f, 0.28f, 0.80f);
                FormationHudChrome.DrawTinted(rect, pill, SettlementFade(bg, alpha));
                ApprovedUi.Border(rect, SettlementFade(available ? (Color)FormationHudChrome.WarmGold : SettlementEdge, alpha));
            }
            Color foreground = available ? (Color)FormationHudChrome.IvoryText : SettlementMuted;
            SettlementText(new Rect(rect.x + 16, rect.y, rect.width - 36, rect.height), next, 16, foreground, alpha, 700);
            SettlementText(new Rect(rect.xMax - 28, rect.y, 17, rect.height), "›", 22, available ? (Color)FormationHudChrome.WarmGoldLight : foreground, alpha, 700);
            GUI.enabled = available;
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = wasEnabled;
            if (!pressed) return;
            if (Campaign.Finished) campaignResultSummaryOpen = true;
            else ContinueCampaign();
        }
    }
}
