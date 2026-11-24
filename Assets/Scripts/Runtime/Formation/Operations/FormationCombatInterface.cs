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
            string node = riftbeastTrial ? Campaign.SynergyTrial.Title :
                Campaign?.IsStandaloneBossTrial == true ? "首领试玩" : Campaign?.CurrentNode.Id ?? Model.Round.ToString();
            if (!riftbeastTrial) node += Model.Phase == FormationPhase.Exiting ? " · 前往蓝门" : " · 自动攻坚";

            var phase = new Rect(16, 12, 232, 48);
            Fill(phase, ApprovedUi.Paper);
            ApprovedUi.Border(phase, ApprovedUi.Rule);
            GUI.Label(new Rect(27, 17, 210, 20), node,
                approvedShop.LoopText(15, TextAnchor.MiddleLeft, ApprovedUi.Ink, 700));
            GUI.Label(new Rect(27, 37, 210, 16), riftbeastTrial ? $"{Model.LimitSeconds:0} 秒单靶测伤" : "清空守军后进入蓝门",
                approvedShop.LoopText(11, TextAnchor.MiddleLeft, ApprovedUi.Muted));

            var status = new Rect(ApprovedUi.RecruitList.x, 12, 155, phase.height);
            Fill(status, ApprovedUi.Paper);
            ApprovedUi.Border(status, ApprovedUi.Rule);
            Fill(new Rect(status.x + 55, status.y + 9, 1, 30), ApprovedUi.Rule);
            DrawFormationCombatValue(new Rect(status.x + 10, status.y, 40, status.height), "守军", Model.RemainingDefenders.ToString());
            string time = double.IsPositiveInfinity(Model.TimeRemaining) ? "不限时" : Model.TimeRemaining.ToString("0.0") + " 秒";
            DrawFormationCombatValue(new Rect(status.x + 65, status.y, 80, status.height), "剩余时间", time);
            if (Button(new Rect(1174, 12, 42, 36), Model.Paused ? "继续" : "暂停")) Model.Paused = !Model.Paused;

            DrawFormationRespawnCountdowns(new Color(.055f, .085f, .11f, .91f), new Color(.29f, .38f, .43f, .8f));
        }

        void DrawFormationCombatValue(Rect area, string caption, string value)
        {
            GUI.Label(new Rect(area.x, area.y + 5, area.width, 15), caption,
                approvedShop.LoopText(10, TextAnchor.MiddleLeft, ApprovedUi.Muted));
            GUI.Label(new Rect(area.x, area.y + 19, area.width, 23), value,
                approvedShop.LoopText(17, TextAnchor.MiddleLeft, ApprovedUi.Ink, 700));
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
            if(!Model.Paused)return;
            Fill(new Rect(508,308,264,61),new Color(.90f,.93f,.95f,.94f));
            GUI.Label(new Rect(522,313,236,51),"暂停中",approvedShop.LoopText(24,TextAnchor.MiddleCenter,null,600));
        }
    }
}
