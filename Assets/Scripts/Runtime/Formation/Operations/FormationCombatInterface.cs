using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        void RefreshFormationOperatingVisibility()
        {
            if(!Ready)return;
            if(CombatViewActive)
            {
                if(marketVisible||shopOddsVisible)SetMarketVisible(false);
                CloseFormationTraitDetails();
                if(campaignInventoryOpen||campaignFormationOpen||campaignRouteOpen||campaignScoutingOpen)CloseCampaignPanels();
                campaignSeaPainting=false;
            }
            var stage=approvedShop?.ModelStage;
            if(stage!=null&&stage.activeSelf!=FormationPreparationUiVisible)
            {
                stage.SetActive(FormationPreparationUiVisible);
                approvedShop.Tick();
            }
        }

        // IMGUI creates size-specific font data lazily. Prepare one style per loading frame
        // under the same viewport transform used for the countdown, signal and ranking.
        readonly List<(int size, int weight, string sample)> combatText = new()
        {
            (12, 600, "跳过 0123456789s"),
            (10, 400, "守军时间"),
            (20, 700, "0123456789."),
            (11, 400, "秒"),
            (13, 700, "暂停继续 跳过战斗 攻坚 0123456789% 阶段 /"),
            (15, 700, "伤害统计 接敌 交锋 集火 前哨 · 生命 0123456789% 人锁定 重新接敌 首个突破 击倒了"),
            (10, 600, "实时统计本场结算"),
            (11, 600, "总伤害 0123456789.,"),
            (11, 700, "0123456789.,"),
            (9, 400, "0123456789 %"),
            (12, 700, "0123456789-"),
            (16, 700, "自动攻坚 快速进门"),
            (14, 700, "前往蓝门 0123456789")
        };

        void QueueCombatName(string artId)
        {
            if (PvpModeActive || Model?.Phase != FormationPhase.Preparation) return;
            // A scout refresh may replace a whole team in one frame. Group names by style.
            void Append(int size, int weight, string name)
            {
                for (int i = 0; i < combatText.Count; ++i)
                {
                    var text = combatText[i];
                    if (text.size != size || text.weight != weight) continue;
                    combatText[i] = (size, weight, text.sample + " " + name);
                    return;
                }
                combatText.Add((size, weight, name));
            }
            var unit = Model.Units.FirstOrDefault(u => u.Enabled && u.ArtId == artId);
            if (unit != null)
            {
                Append(unit.Name.Length > 10 ? 9 : 11, 600, unit.Name);
                Append(15, 700, ShortBattleName(unit));
            }
            var guard = Model.Defenders.Find(d => d.ArtId == artId);
            if (guard != null) Append(15, 700, Model.GuardFormationName + " " + ShortBattleName(guard));
        }

        void WarmCombatText()
        {
            if (combatText.Count == 0 || Event.current.type != EventType.Repaint) return;
            if (Ready && Model?.Phase != FormationPhase.Preparation) return;
            var item = combatText[0];
            combatText.RemoveAt(0);
            var style = ApprovedUi.Text(null, item.size, TextAnchor.MiddleLeft, Color.white, item.weight);
            style.CalcSize(new GUIContent(item.sample));
        }

        void DrawFormationCombatHud()
        {
            bool riftbeastTrial = Campaign?.SynergyTrial?.IsRiftbeastTrial == true;
            var phase = new Rect(16, 12, 224, 42);
            if (Event.current.type == EventType.Repaint)
            {
                var phaseBezel = FormationHudChrome.CombatPhase.Texture;
                FormationHudChrome.DrawTinted(phase, phaseBezel, Color.white);
                Fill(new Rect(phase.x + 1, phase.y + 4, 3, phase.height - 8), FormationHudChrome.CrimsonAccent);
            }
            string phaseTitle = Model.Phase == FormationPhase.Exiting ? (Model.FastExit ? "快速进门" : "前往蓝门") :
                Model.EscalationPercent > 0 ? $"双方伤害 +{Model.EscalationPercent}%" : "自动攻坚";
            if (riftbeastTrial)
                GUI.Label(new Rect(28, 13, 204, 40), Campaign.SynergyTrial.Title,
                    approvedShop.LoopText(15, TextAnchor.MiddleLeft, FormationHudChrome.IvoryText, 700));
            else
            {
                bool boss = Campaign?.IsStandaloneBossTrial == true;
                var stamp = new Rect(28, 22, boss ? 56 : 36, 22);
                if (Event.current.type == EventType.Repaint)
                    FormationHudChrome.DrawTinted(stamp, FormationHudChrome.Pill("combat-stamp-pill", 112, 44, 5f),
                        FormationHudChrome.CrimsonTop);
                GUI.Label(stamp, boss ? "首领" : Campaign?.CurrentNode.Id ?? Model.Round.ToString(),
                    approvedShop.LoopText(12, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 700));
                GUI.Label(new Rect(stamp.xMax + 9, 13, 140, 40), phaseTitle,
                    approvedShop.LoopText(16, TextAnchor.MiddleLeft, FormationHudChrome.IvoryText, 700));
            }

            var skip = new Rect(918, 12, 86, 38);
            bool skipUnlocked = !FormationBattleOpeningActive && Model.Clock + 1e-6 >= SkipBattleUnlockSeconds;
            if (skipUnlocked)
            {
                TrackFormationUiHover("combat-skip", skip, GUI.enabled);
                bool hover = GUI.enabled && skip.Contains(Event.current.mousePosition);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(skip, FormationHudChrome.Pill("combat-skip-pill", 172, 76, 8f),
                        hover ? new Color32(52, 118, 190, 245) : new Color32(30, 68, 116, 238));
                    ApprovedUi.Border(skip, hover ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.TechCyan);
                }
                GUI.Label(skip, "跳过战斗", approvedShop.LoopText(13, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 700));
                if (GUI.Button(skip, GUIContent.none, GUIStyle.none))
                {
                    PlayFormationUiSound(FormationUiSound.Click);
                    SkipFormationBattle();
                }
            }
            else
            {
                int remainingWait = Mathf.CeilToInt((float)System.Math.Max(0, SkipBattleUnlockSeconds - Model.Clock));
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(skip, FormationHudChrome.Pill("combat-skip-pill", 172, 76, 8f),
                        new Color(0.08f, 0.11f, 0.18f, 0.82f));
                    ApprovedUi.Border(skip, new Color(0.32f, 0.40f, 0.54f, 0.55f));
                }
                GUI.Label(skip, $"跳过 {remainingWait}s", approvedShop.LoopText(12, TextAnchor.MiddleCenter, FormationHudChrome.DimText, 600));
            }

            var status = new Rect(ApprovedUi.RecruitList.x, 12, 155, 48);
            if (Event.current.type == EventType.Repaint)
            {
                var statusBezel = FormationHudChrome.CombatStatus.Texture;
                FormationHudChrome.DrawTinted(status, statusBezel, Color.white);
                FormationHudChrome.DrawDivider(status.x + 55, status.y + 9, 1, 30);
            }
            DrawFormationCombatValue(new Rect(status.x + 10, status.y, 40, status.height), "守军",
                Model.RemainingDefenders.ToString(), FormationHudChrome.CrimsonAccent);
            bool timed = !double.IsPositiveInfinity(Model.TimeRemaining);
            bool urgent = timed && Model.TimeRemaining <= 10.0;
            DrawFormationCombatValue(new Rect(status.x + 65, status.y, 82, status.height), "时间",
                timed ? Model.TimeRemaining.ToString("0.0") : "不限时",
                urgent ? (Color)FormationHudChrome.CrimsonAccent : FormationHudChrome.TechCyan, timed);

            var pause = new Rect(1174, 12, 42, 38);
            TrackFormationUiHover("combat-pause", pause, GUI.enabled);
            bool pauseHover = GUI.enabled && pause.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Color pauseFace = Model.Paused
                    ? (pauseHover ? (Color)FormationHudChrome.CrimsonHoverTop : FormationHudChrome.CrimsonTop)
                    : (pauseHover ? new Color32(52, 118, 190, 245) : new Color32(28, 56, 98, 238));
                FormationHudChrome.DrawTinted(pause, FormationHudChrome.Pill("combat-pause-pill", 84, 76, 7f), pauseFace);
                ApprovedUi.Border(pause, Model.Paused ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.TechCyan);
            }
            GUI.Label(pause, Model.Paused ? "继续" : "暂停", approvedShop.LoopText(13, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 700));
            if (GUI.Button(pause, GUIContent.none, GUIStyle.none))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                Model.Paused = !Model.Paused;
            }

            DrawFormationRespawnCountdowns();
            if (Campaign != null && !FormationBattleOpeningActive) DrawFormationBattleSignal();
        }

        internal const double SkipBattleUnlockSeconds = 20.0;

        internal bool SkipFormationBattle()
        {
            if (!CombatViewActive || FormationBattleOpeningActive || Model.Clock + 1e-6 < SkipBattleUnlockSeconds) return false;
            if (!Model.SkipToResolution()) return false;
            TickCampaignSettlement();
            SyncActors();
            return true;
        }

        void DrawFormationCombatValue(Rect area, string caption, string value, Color valueColor, bool seconds = false)
        {
            GUI.Label(new Rect(area.x, area.y + 5, area.width, 14), caption,
                approvedShop.LoopText(10, TextAnchor.MiddleLeft, FormationHudChrome.MutedText));
            var digits = approvedShop.LoopText(20, TextAnchor.MiddleLeft, valueColor, 700);
            var valueRect = new Rect(area.x, area.y + 17, area.width, 28);
            GUI.Label(valueRect, value, digits);
            if (seconds)
            {
                float width = digits.CalcSize(new GUIContent(value)).x;
                GUI.Label(new Rect(valueRect.x + width + 2, valueRect.y + 5, 16, 22), "秒",
                    approvedShop.LoopText(11, TextAnchor.MiddleLeft, FormationHudChrome.MutedText));
            }
        }

        void DrawFormationRespawnCountdowns()
        {
            int row = 0;
            var rowTex = FormationHudChrome.TraitCapsule("respawn-row-capsule", 420, 64);
            foreach (var unit in Model.Units)
            {
                if (!unit.Enabled || unit.Alive || unit.RespawnRemaining <= 0) continue;
                if (row == 0)
                    GUI.Label(new Rect(18, 62, 160, 20), "复活中",
                        approvedShop.LoopText(12, TextAnchor.MiddleLeft, FormationHudChrome.WarmGold, 700));
                var panel = new Rect(16, 84 + row * 34, 210, 31);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(panel, rowTex, new Color(0.08f, 0.11f, 0.19f, 0.92f));
                    Fill(new Rect(panel.x + 1, panel.y + 3, 2.5f, panel.height - 6), FormationHudChrome.WarmGold);
                }
                DrawFormationPortrait(new Rect(panel.x + 6, panel.y + 2, 27, 27), unit.ArtId);
                GUI.Label(new Rect(panel.x + 38, panel.y, 114, 31), unit.Name,
                    approvedShop.LoopText(12, TextAnchor.MiddleLeft, FormationHudChrome.IvoryText, 600));
                GUI.Label(new Rect(panel.x + 152, panel.y, 50, 31), unit.RespawnRemaining.ToString("0.0") + "s",
                    approvedShop.LoopText(14, TextAnchor.MiddleRight, FormationHudChrome.WarmGold, 700));
                row++;
            }
        }

        void DrawFormationPauseOverlay()
        {
            if (!Model.Paused) return;
            var r = new Rect(508, 308, 264, 61);
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("combat-pause-overlay", 264, 61, 6f, 14f, 6f, 14f);
                FormationHudChrome.DrawTinted(r, bezel, Color.white);
                Fill(new Rect(561, 330, 4, 18), FormationHudChrome.WarmGold);
                Fill(new Rect(569, 330, 4, 18), FormationHudChrome.WarmGold);
            }
            GUI.Label(new Rect(580, 310, 118, 57), "暂停中",
                approvedShop.LoopText(24, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 700));
        }
    }
}
