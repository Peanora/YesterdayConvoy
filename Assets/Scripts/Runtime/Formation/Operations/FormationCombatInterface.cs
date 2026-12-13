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
            else
            {
                convoyRankingExpanded = false;
                convoyRankingBounds = Rect.zero;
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
            (12, 600, "秒后可跳过 跳过战斗 全部 收起 总伤害 0123456789"),
            (13, 600, "自动攻坚 前往蓝门 快速进门 双方伤害 +0123456789%"),
            (13, 700, "形态转换 0123456789% 阶段 /"),
            (14, 700, "守军 0123456789,."),
            (15, 700, "接敌 交锋 集火 前哨 · 生命 0123456789% 人锁定 重新接敌 首个突破 击倒了"),
            (16, 700, "伤害统计 0123456789,."),
            (18, 700, "雨幕变电站 地下档案库"),
            (20, 700, "攻坚进度 前往蓝门"),
            (26, 700, "0123456789.%"),
            (28, 700, "0123456789"),
            (38, 700, "0123456789-")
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
                Append(14, 700, unit.Name);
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

        bool convoyRankingExpanded;
        Rect convoyRankingBounds;
        static readonly Rect CombatSkipRect = new(1010, 55, 120, 30);
        Rect CombatResumeRect => new(524, Model.CommanderCountdownFrozen ? 135 : 94, 232, 41);

        bool CombatHudBlocksAim(Vector2 point) =>
            CombatSkipRect.Contains(point) || convoyRankingBounds.Contains(point) ||
            commanderAimSlot != 0 && CommanderAimPromptRect.Contains(point) ||
            Model.CommanderCountdownFrozen && CommanderMaintenanceRect.Contains(point) ||
            Model.Paused && CombatResumeRect.Contains(point);

        void DrawConvoyCombatRanking()
        {
            var rows = FormationDamageRankingRows();
            convoyRankingBounds = ApprovedShopWidgets.CombatRankingRect(rows.Length, convoyRankingExpanded);
            var toggle = new Rect(convoyRankingBounds.x, convoyRankingBounds.y, convoyRankingBounds.width, 34);
            bool canExpand = rows.Length > ApprovedShopWidgets.CompactRankCount;
            TrackFormationUiHover("combat-ranking", toggle, GUI.enabled && canExpand);
            if (canExpand && GUI.Button(toggle, GUIContent.none, GUIStyle.none))
            {
                convoyRankingExpanded = !convoyRankingExpanded;
                formationRankingScroll = Vector2.zero;
                PlayFormationUiSound(convoyRankingExpanded ? FormationUiSound.DrawerOpen : FormationUiSound.DrawerClose);
            }
            ApprovedShopWidgets.DrawCombatRanking(rows, rows.Sum(row => row.Damage), convoyRankingExpanded,
                canExpand && GUI.enabled && toggle.Contains(Event.current.mousePosition), ref formationRankingScroll, ref formationRankingScrollbar);
        }

        void DrawFormationCombatHud()
        {
            if (Event.current.type == EventType.Repaint)
            {
                ConvoyHud.Header(118);
                DrawCombatLocation();
                DrawCombatClock();
            }
            DrawConvoyPauseButton();
            DrawCombatSkip();
            DrawFormationRespawnCountdowns();
            if (Campaign != null && !FormationBattleOpeningActive) DrawFormationBattleSignal();
        }

        void DrawCombatLocation()
        {
            bool boss = Campaign?.IsStandaloneBossTrial == true;
            bool trial = Campaign?.SynergyTrial?.IsRiftbeastTrial == true;
            string node = boss ? "首领" : Campaign?.CurrentNode.Id ?? Model.Round.ToString();
            string map = trial ? Campaign.SynergyTrial.Title : Campaign != null ?
                FormationBattleMaps.DisplayName(Campaign.CurrentBoard) : "矩形攻坚";
            string phase = Model.Phase == FormationPhase.Exiting ? (Model.FastExit ? "快速进门" : "前往蓝门") :
                Model.EscalationPercent > 0 ? $"双方伤害 +{Model.EscalationPercent}%" : "自动攻坚";

            ConvoyHud.Disc(new Rect(28, 14, 52, 52), new Color(.08f, .08f, .16f, .62f), ConvoyHud.Gold);
            ConvoyHud.Disc(new Rect(32, 18, 44, 44), Color.clear, new Color(1, .87f, .63f, .42f));
            ConvoyHud.Icon(new Rect(40, 26, 28, 28), "train", ConvoyHud.Gold);
            ConvoyHud.Icon(new Rect(48, 9, 12, 12), "star", ConvoyHud.Gold);
            GUI.Label(new Rect(86, 9, 82, 59), node, approvedShop.LoopText(boss ? 28 : node.Length > 3 ? 30 : 38,
                TextAnchor.MiddleCenter, ConvoyHud.Text, 700));
            Fill(new Rect(174, 26, 1, 28), new Color(1, 1, 1, .34f));
            GUI.Label(new Rect(192, 15, 220, 28), map,
                approvedShop.LoopText(map.Length > 11 ? 14 : 18, TextAnchor.MiddleLeft, ConvoyHud.Text, 700));
            GUI.Label(new Rect(192, 42, 208, 22), phase,
                approvedShop.LoopText(13, TextAnchor.MiddleLeft, Model.EscalationPercent > 0 ? BattleAlert : ConvoyHud.Soft, 600));
        }

        void DrawCombatClock()
        {
            bool timed = !double.IsPositiveInfinity(Model.TimeRemaining);
            bool urgent = timed && Model.TimeRemaining <= 10;
            string time = timed ? Model.TimeRemaining.ToString("0.0") : "不限时";
            ConvoyHud.Icon(new Rect(951, 25, 21, 21), "shield", ConvoyHud.Text);
            GUI.Label(new Rect(978, 16, 33, 38), "守军", approvedShop.LoopText(15, TextAnchor.MiddleLeft, ConvoyHud.Text, 700));
            GUI.Label(new Rect(1012, 10, 40, 49), Model.RemainingDefenders.ToString(),
                approvedShop.LoopText(28, TextAnchor.MiddleCenter, ConvoyHud.Gold, 700));
            Fill(new Rect(1055, 22, 1, 27), new Color(1, 1, 1, .38f));
            ConvoyHud.Icon(new Rect(1067, 25, 21, 21), "time", urgent ? BattleAlert : ConvoyHud.Text);
            GUI.Label(new Rect(1092, 11, 72, 46), time, approvedShop.LoopText(!timed ? 18 : time.Length > 4 ? 22 : 26,
                TextAnchor.MiddleCenter, urgent ? BattleAlert : ConvoyHud.Text, 700));
        }

        void DrawConvoyPauseButton()
        {
            var pause = new Rect(1169, 16, 38, 38);
            if (ConvoyHud.RoundButton(pause, Model.Paused ? "play" : "pause", Model.Paused ? "继续 [空格]" : "暂停 [空格]"))
                Model.Paused = !Model.Paused;
        }

        void DrawCombatSkip()
        {
            var rect = CombatSkipRect;
            bool unlocked = !FormationBattleOpeningActive && Model.Clock + 1e-6 >= SkipBattleUnlockSeconds;
            TrackFormationUiHover("combat-skip", rect, GUI.enabled && unlocked);
            if (Event.current.type == EventType.Repaint)
            {
                int wait = Mathf.CeilToInt((float)System.Math.Max(0, SkipBattleUnlockSeconds - Model.Clock));
                string text = unlocked ? "跳过战斗" : $"{wait} 秒后可跳过";
                bool hover = unlocked && GUI.enabled && rect.Contains(Event.current.mousePosition);
                Color ink = hover ? ConvoyHud.Text : unlocked ? ConvoyHud.Gold : ConvoyHud.Soft;
                var style = approvedShop.LoopText(unlocked ? 14 : 12, TextAnchor.MiddleRight, ink, unlocked ? 700 : 600);
                float width = style.CalcSize(new GUIContent(text)).x;
                ConvoyHud.Icon(new Rect(rect.xMax - width - 24, rect.y + 7, 16, 16), "next", ink);
                GUI.Label(new Rect(rect.x, rect.y, rect.width - 3, rect.height), text, style);
                if (hover) Fill(new Rect(rect.xMax - width - 4, rect.yMax - 4, width, 1), ConvoyHud.Gold);
            }
            if (unlocked && GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                SkipFormationBattle();
            }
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

        void DrawFormationRespawnCountdowns()
        {
            int row = 0;
            if (Event.current.type != EventType.Repaint) return;
            foreach (var unit in Model.Units)
            {
                if (!unit.Enabled || unit.Alive || unit.RespawnRemaining <= 0) continue;
                if (row == 0)
                    GUI.Label(new Rect(90, 63, 160, 20), "复活中",
                        approvedShop.LoopText(12, TextAnchor.MiddleLeft, FormationHudChrome.WarmGold, 700));
                var panel = new Rect(16, 84 + row * 34, 210, 31);
                ConvoyHud.Fade(panel, new Color(.08f, .08f, .15f, .95f), new Color(.08f, .08f, .15f, .58f), true);
                var portrait = FormationUnitArt.For(unit.ArtId)?.Portrait;
                if (portrait != null) ConvoyHud.Portrait(new Rect(panel.x + 6, panel.y + 2, 27, 27), portrait);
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
            var r = CombatResumeRect;
            TrackFormationUiHover("combat-resume", r, GUI.enabled);
            if (Event.current.type == EventType.Repaint)
            {
                bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
                Color face = new Color(.08f, .08f, .15f, .94f);
                ConvoyHud.Fade(new Rect(r.x, r.y, 52, r.height), Color.clear, face, true);
                Fill(new Rect(r.x + 52, r.y, r.width - 104, r.height), face);
                ConvoyHud.Fade(new Rect(r.xMax - 52, r.y, 52, r.height), face, Color.clear, true);
                ConvoyHud.Icon(new Rect(r.x + 48, r.y + 12, 17, 17), "play", ConvoyHud.Gold);
                GUI.Label(new Rect(r.x + 74, r.y, 115, r.height), "已暂停　继续",
                    approvedShop.LoopText(17, TextAnchor.MiddleCenter, hover ? ConvoyHud.Text : ConvoyHud.Gold, 700));
            }
            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                Model.Paused = false;
            }
        }
    }
}
