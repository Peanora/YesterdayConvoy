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

        void DrawFormationCombatHud()
        {
            bool riftbeastTrial = Campaign?.SynergyTrial?.IsRiftbeastTrial == true;
            var phase = new Rect(16, 12, 232, 48);
            FormationPrint.Panel(phase);
            Fill(new Rect(phase.x, phase.y, 3, phase.height), FormationPrint.Red);
            string phaseTitle = Model.Phase == FormationPhase.Exiting ? "前往蓝门" : "自动攻坚";
            if (riftbeastTrial)
                FormationPrint.Text(new Rect(27, 16, 211, 22), Campaign.SynergyTrial.Title, 16, FormationPrint.Ink, true);
            else
            {
                bool boss = Campaign?.IsStandaloneBossTrial == true;
                var stamp = new Rect(26, 18, boss ? 64 : 35, 18);
                Fill(stamp, FormationPrint.Red);
                GUI.Label(stamp, boss ? "首领试玩" : Campaign?.CurrentNode.Id ?? Model.Round.ToString(),
                    approvedShop.LoopText(12, TextAnchor.MiddleCenter, Color.white, 700));
                FormationPrint.Text(new Rect(stamp.xMax + 7, 16, 143, 22), phaseTitle, 16, FormationPrint.Ink, true);
            }
            GUI.Label(new Rect(27, 37, 210, 16), riftbeastTrial ? $"{Model.LimitSeconds:0} 秒单靶测伤" : "清空守军后进入蓝门",
                approvedShop.LoopText(11, TextAnchor.MiddleLeft, FormationPrint.Muted));

            var skip = new Rect(918, 12, 86, 36);
            bool skipUnlocked = !FormationBattleOpeningActive && Model.Clock + 1e-6 >= SkipBattleUnlockSeconds;
            if (skipUnlocked)
            {
                TrackFormationUiHover("combat-skip", skip, GUI.enabled);
                Color skipColor = FormationPrint.Blue;
                if (GUI.enabled && skip.Contains(Event.current.mousePosition)) skipColor = Color.Lerp(skipColor, FormationPrint.Ink, .2f);
                Fill(skip, skipColor);
                GUI.Label(skip, "跳过战斗", approvedShop.LoopText(13, TextAnchor.MiddleCenter, Color.white, 700));
                if (GUI.Button(skip, GUIContent.none, GUIStyle.none))
                {
                    PlayFormationUiSound(FormationUiSound.Click);
                    SkipFormationBattle();
                }
            }
            else
            {
                int remainingWait = Mathf.CeilToInt((float)System.Math.Max(0, SkipBattleUnlockSeconds - Model.Clock));
                Fill(skip, FormationPreparationPalette.PaperInset);
                ApprovedUi.Border(skip, FormationPrint.Rule);
                GUI.Label(skip, $"跳过 {remainingWait}s", approvedShop.LoopText(12, TextAnchor.MiddleCenter, FormationPrint.Muted, 700));
            }

            var status = new Rect(ApprovedUi.RecruitList.x, 12, 155, phase.height);
            FormationPrint.Panel(status);
            Fill(new Rect(status.x, status.y, status.width, 2), FormationPrint.Blue);
            Fill(new Rect(status.x + 55, status.y + 9, 1, 30), FormationPrint.Rule);
            DrawFormationCombatValue(new Rect(status.x + 10, status.y, 40, status.height), "守军", Model.RemainingDefenders.ToString());
            bool timed = !double.IsPositiveInfinity(Model.TimeRemaining);
            DrawFormationCombatValue(new Rect(status.x + 65, status.y, 80, status.height), "剩余时间",
                timed ? Model.TimeRemaining.ToString("0.0") : "不限时", timed);
            var pause = new Rect(1174, 12, 42, 36);
            TrackFormationUiHover("combat-pause", pause, GUI.enabled);
            Color pauseColor = Model.Paused ? FormationPrint.Red : FormationPrint.Blue;
            if (GUI.enabled && pause.Contains(Event.current.mousePosition)) pauseColor = Color.Lerp(pauseColor, FormationPrint.Ink, .2f);
            Fill(pause, pauseColor);
            GUI.Label(pause, Model.Paused ? "继续" : "暂停", approvedShop.LoopText(14, TextAnchor.MiddleCenter, Color.white, 700));
            if (GUI.Button(pause, GUIContent.none, GUIStyle.none))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                Model.Paused = !Model.Paused;
            }

            DrawFormationRespawnCountdowns(new Color(.055f, .085f, .11f, .91f), new Color(.29f, .38f, .43f, .8f));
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

        void DrawFormationCombatValue(Rect area, string caption, string value, bool seconds = false)
        {
            GUI.Label(new Rect(area.x, area.y + 5, area.width, 15), caption,
                approvedShop.LoopText(10, TextAnchor.MiddleLeft, FormationPrint.Muted));
            var digits = approvedShop.LoopText(20, TextAnchor.MiddleLeft, FormationPrint.Blue, 700);
            var valueRect = new Rect(area.x, area.y + 17, area.width, 29);
            GUI.Label(valueRect, value, digits);
            if (seconds)
            {
                float width = digits.CalcSize(new GUIContent(value)).x;
                GUI.Label(new Rect(valueRect.x + width + 3, valueRect.y + 5, 16, 23), "秒",
                    approvedShop.LoopText(11, TextAnchor.MiddleLeft, FormationPrint.Blue));
            }
        }

        void DrawFormationRespawnCountdowns(Color surface, Color rule)
        {
            int row = 0;
            foreach (var unit in Model.Units)
            {
                if (!unit.Enabled || unit.Alive || unit.RespawnRemaining <= 0) continue;
                if (row == 0) Label(new Rect(16, 69, 218, 24), "复活倒计时", 15, White);
                var panel = new Rect(16, 95 + row * 34, 218, 32);
                Fill(panel, surface);
                Fill(new Rect(panel.x, panel.y, 2, panel.height), rule);
                DrawFormationPortrait(new Rect(panel.x + 4, panel.y + 2, 28, 28), unit.ArtId);
                Label(new Rect(panel.x + 39, panel.y, 121, 32), unit.Name, 13, White);
                Label(new Rect(panel.x + 160, panel.y, 51, 32), unit.RespawnRemaining.ToString("0.0") + " 秒", 15, Gold, TextAnchor.MiddleRight);
                row++;
            }
        }

        void DrawFormationPauseOverlay()
        {
            if (!Model.Paused) return;
            FormationPrint.Panel(new Rect(508, 308, 264, 61));
            Fill(new Rect(508, 308, 264, 2), FormationPrint.Red);
            Fill(new Rect(561, 331, 4, 17), FormationPrint.Red);
            Fill(new Rect(569, 331, 4, 17), FormationPrint.Red);
            FormationPrint.Text(new Rect(580, 310, 118, 57), "暂停中", 25, FormationPrint.Blue, true, TextAnchor.MiddleCenter);
        }
    }
}
