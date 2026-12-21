using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        bool battleReviewOpen;
        static readonly Color BattleMint = new Color32(107, 231, 207, 255);
        static readonly Color BattleAlert = new Color32(255, 139, 97, 255);

        void DrawBossScouting(Rect panel, FormationDefender boss)
        {
            // Freeze a frame of the already warmed opening. No playback, audio or model side effects.
            var (_, shot) = ResolveBossOpening();
            var material = shot == null ? null : LoadBossOpening(shot)?.Material;
            var image = new Rect(panel.x + 22, panel.y + 240, 416, 234);
            if (material != null)
            {
                var viewport = TacticalViewport.Current;
                var screen = new Rect(viewport.Offset + image.position * viewport.Scale, image.size * viewport.Scale);
                material.SetFloat(BossOpeningTimeId, 2.35f);
                material.SetFloat(BossOpeningIceLabelId, 0);
                var matrix = GUI.matrix;
                try
                {
                    GUI.matrix = Matrix4x4.identity;
                    Graphics.DrawTexture(screen, Texture2D.whiteTexture, material);
                }
                finally { GUI.matrix = matrix; }
                ApprovedUi.Border(image, new Color(.72f, .82f, .96f, .48f));
            }

            int count = boss.BossHealthPhaseCount;
            float x = material == null ? image.x : image.xMax + 24;
            float width = panel.xMax - x - 40;
            float total = boss.MaxHealth + Model.GuardFutureHealth(boss);
            OperationsLabel(new Rect(x, image.y - 8, width, 27), "阶段生命", 16, FormationHudChrome.IvoryText, true);
            OperationsLabel(new Rect(x, image.y - 8, width, 27), $"共 {count} 个阶段", 12,
                FormationHudChrome.MutedText, true, TextAnchor.MiddleRight);
            float left = x;
            float step = 204f / count;
            for (int i = 1; i <= count; ++i)
            {
                float health = Model.ScoutPhaseHealth(boss, i);
                float span = (width - 4 * (count - 1)) * health / Mathf.Max(1, total);
                Color tone = i == 1 ? (Color)FormationHudChrome.TechCyan : i == count ? BattleAlert : FormationHudChrome.WarmGoldLight;
                Fill(new Rect(left, image.y + 26, span, 8), tone);
                left += span + 4;
                float y = image.y + 40 + (i - 1) * step + (step - 58) / 2;
                Fill(new Rect(x, y + 5, 3, 17), tone);
                OperationsLabel(new Rect(x + 12, y, width - 12, 26), $"第 {i} 阶段", 15, tone, true);
                OperationsLabel(new Rect(x, y, width, 26), health.ToString("N0") + "  HP", 15,
                    FormationHudChrome.IvoryText, true, TextAnchor.MiddleRight);
                OperationsLabel(new Rect(x, y + 26, width, 26), Model.ScoutPhaseThreat(boss, i), 14, FormationHudChrome.IvoryText);
            }
        }

        static string ShortBattleName(FormationActor actor)
        {
            if (actor == null) return "";
            string name = actor.Name ?? "";
            int split = name.IndexOf('·');
            if (split > 0) name = name.Substring(0, split).TrimEnd();
            return name.Length > 10 ? name.Substring(0, 9) + "…" : name;
        }

        static (string tag, string action, Color color) BattleSignalText(FormationBattleReview review)
        {
            string a = ShortBattleName(review.SignalSource);
            string b = ShortBattleName(review.SignalTarget);
            Color gold = FormationHudChrome.WarmGoldLight;
            Color frost = FormationHudChrome.TechCyan;
            if (review.BothChanging)
            {
                string Describe(FormationDefender unit, int phase) =>
                    $"{ShortBattleName(unit)} → {phase}/{unit.BossHealthPhaseCount} · {FormationBattleModel.BriefThreat(unit, phase)}";
                string first = Describe(review.ConcurrentGuard, review.ConcurrentPhase);
                string second = Describe(review.PhaseGuard, review.DisplayPhase);
                return ("双线转阶", $"{first}       {second}", BattleAlert);
            }
            return review.Current switch
            {
                BattleSignal.PhaseChange when review.PhaseGuard is FormationDefender guard =>
                    ("形态转换", $"{ShortBattleName(guard)} → {review.DisplayPhase} / {guard.BossHealthPhaseCount}    {FormationBattleModel.IncomingThreat(guard, review.DisplayPhase)}", gold),
                BattleSignal.Breach => ("首个突破", $"{a} 击倒了 {b}", gold),
                BattleSignal.Chain => ($"{review.SignalCount} 连破", $"防线松动    {a} 击倒了 {b}", gold),
                BattleSignal.Medic => ("医疗退场", $"{a} 击倒了 {b}", gold),
                BattleSignal.CarryCast => ("主力施法", $"{a} 发动技能", gold),
                BattleSignal.Resonance => ("同频", $"{a} 获得下次施法加速", frost),
                BattleSignal.Mirror => ("储能镜", $"{a} 重演了主技效果", frost),
                BattleSignal.Counter => ("反应装甲", $"{a} 格挡后反击 {b}", gold),
                BattleSignal.Illuminate => ("照明轰击", $"{a} 照亮目标    直接伤害 +12%", gold),
                BattleSignal.Combo => ("连击", $"{a} 对 {b} 追加攻击", gold),
                BattleSignal.Ignite => ("灼燃爆发", $"{b} 的法术抗性降低", BattleAlert),
                BattleSignal.Nerve => ("神经损伤", $"{b} 受到真实伤害", frost),
                BattleSignal.Ember => ("深池", $"{a} 获得余烬", gold),
                BattleSignal.Rime => ("凝霜", $"{b} 受到寒冷，仍能行动", frost),
                BattleSignal.Shatter => ("破冰", "凿冰人击碎冰层    雪怪回复技力", frost),
                BattleSignal.Freeze => ("冻结", $"{b} 暂时无法行动", frost),
                BattleSignal.Renewal => ("复苏", $"溢出治疗转为 {b} 的护盾", BattleMint),
                _ => ("", "", frost)
            };
        }

        void DrawFormationBattleSignal()
        {
            if (Event.current.type != EventType.Repaint || PvpModeActive || CampaignSettlementResultVisible) return;
            var review = Model.Review;
            var last = Model.Phase == FormationPhase.Fighting ? Model.LastPost : null;
            var boss = Model.Defenders.Find(d => d.Alive && Model.IsBossDefender(d) && d.HasBossHealthPhases);
            string tag, text, value;
            Color accent = FormationHudChrome.TechCyan;
            float progress;
            float pulse = 0;
            if (Model.Phase == FormationPhase.Exiting)
            {
                var runner = Model.LeadingBody();
                bool urgent = Model.TimeRemaining <= 10;
                bool swept = review.ChainCount >= 2 && review.ClearedAt - review.LastDefeatAt < .1;
                tag = urgent ? "限时冲刺" : swept ? $"{review.ChainCount} 连破" : "防线已破";
                text = runner == null ? "等待本体复活" : $"{ShortBattleName(runner)} 正在前往蓝门";
                accent = urgent ? BattleAlert : BattleMint;
                float left = runner == null ? 0 : Mathf.Max(0, FormationBattleModel.Width - 1 - runner.Position.x);
                progress = runner == null ? 0 : 1 - Mathf.Clamp01(left / (FormationBattleModel.Width - 1));
                value = runner == null ? "等待中" : $"距门 {left:0.0} 列";
                pulse = Mathf.Clamp01(1 - (float)(Model.Clock - review.ClearedAt) * 2);
            }
            else
            {
                progress = Model.EncounterProgress;
                value = boss != null ? $"阶段 {boss.BossHealthPhase} / {boss.BossHealthPhaseCount}" : "";
                double since = Model.Clock - review.SignalAt;
                bool signal = review.SignalVisible(Model.Clock);
                int escalation = Model.EscalationPercent;
                bool encircled = last != null && Model.EncircledAt(last) >= 0;
                double surroundedFor = encircled ? Model.Clock - Model.EncircledAt(last) : -1;
                if (escalation > 0 && Model.Clock - Model.EscalationAt < 2.1 &&
                    !(signal && review.Current is (BattleSignal.PhaseChange or BattleSignal.Medic or BattleSignal.Breach or BattleSignal.Chain)))
                {
                    tag = "决战";
                    text = $"双方伤害提高 {escalation}%";
                    accent = BattleAlert;
                    pulse = Mathf.Clamp01(1 - (float)(Model.Clock - Model.EscalationAt) * 2);
                }
                else if (last != null && Model.TimeRemaining > 10 &&
                    (!signal || encircled && surroundedFor < 2.1 && review.Current is not (BattleSignal.Chain or BattleSignal.Medic or BattleSignal.Breach)))
                {
                    tag = "合围";
                    int health = Mathf.CeilToInt(last.Health / Mathf.Max(last.MaxHealth, 1) * 100);
                    string count = encircled ? $"本体直伤 +{FormationBattleModel.EncirclementBonus}%" :
                        $"{Model.EncirclingCount(last)} / {FormationBattleModel.EncirclementBodies} 人击伤";
                    text = $"{ShortBattleName(last)}    生命 {health}%    {count}";
                    if (encircled)
                    {
                        accent = FormationHudChrome.WarmGoldLight;
                        pulse = Mathf.Clamp01(1 - (float)surroundedFor * 2);
                    }
                }
                else if (signal)
                {
                    (tag, text, accent) = BattleSignalText(review);
                    if (review.BothChanging || review.PhaseGuard != null) value = "";
                    pulse = Mathf.Clamp01(1 - (float)since * 3.2f);
                }
                else if (Model.TimeRemaining <= 10 && !Model.CommanderCountdownFrozen)
                {
                    tag = "限时攻坚";
                    text = $"剩余 {Model.RemainingDefenders} 名守军，清场后还需本体进门";
                    accent = BattleAlert;
                }
                else if (review.FirstDamageAt < 0)
                {
                    var point = Model.Defenders.Find(d => d.Alive && d.ExposedPost);
                    tag = "接敌";
                    text = point != null ? $"{Model.GuardFormationName}    前哨 · {ShortBattleName(point)}" :
                        boss != null ? $"首领 · {ShortBattleName(boss)}" : "突破防线，清场后进入蓝门";
                }
                else
                {
                    // A quiet interval shows an actual target and its actual health, never a scripted hint.
                    FormationDefender focus = null;
                    int most = 0;
                    foreach (var guard in Model.Defenders)
                    {
                        if (!guard.Alive) continue;
                        int attackers = 0;
                        foreach (var unit in Model.Units)
                            if (unit.Enabled && unit.Alive && unit.TargetId == guard.Id) ++attackers;
                        if (attackers <= most) continue;
                        most = attackers;
                        focus = guard;
                    }
                    tag = most > 1 ? "集火" : "交锋";
                    text = focus == null ? "重新接敌" :
                        $"{ShortBattleName(focus)}    生命 {Mathf.CeilToInt(focus.Health / Mathf.Max(1, focus.MaxHealth) * 100)}%" +
                        (most > 1 ? $"    {most} 人锁定" : "");
                }
            }

            bool exiting = Model.Phase == FormationPhase.Exiting;
            DrawConvoyProgress(exiting ? "前往蓝门" : "攻坚进度",
                exiting ? value : $"{Mathf.FloorToInt(progress * 100)}%", progress, pulse);
            DrawConvoySignal(tag, text, exiting ? "" : value, accent, last);
        }

        void DrawConvoyProgress(string title, string value, float progress, float pulse)
        {
            // The number is based on all phases, independent of the target HP in the event line.
            var heading = approvedShop.LoopText(20, TextAnchor.MiddleLeft, ConvoyHud.Text, 700);
            var digits = approvedShop.LoopText(value.Length > 5 ? 20 : 26, TextAnchor.MiddleLeft, ConvoyHud.Gold, 700);
            float labelWidth = heading.CalcSize(new GUIContent(title)).x + 2;
            float valueWidth = digits.CalcSize(new GUIContent(value)).x + 2;
            float side = (labelWidth + valueWidth + 10) / 2;
            float left = 640 - side, right = 640 + side;
            ConvoyHud.Fade(new Rect(left - 104, 25, 66, 1), Color.clear, ConvoyHud.Gold, true);
            ConvoyHud.Icon(new Rect(left - 25, 18, 14, 14), "star", ConvoyHud.Gold);
            GUI.Label(new Rect(left, 5, labelWidth, 40), title, heading);
            GUI.Label(new Rect(right - valueWidth, 4, valueWidth, 41), value, digits);
            ConvoyHud.Icon(new Rect(right + 11, 18, 14, 14), "star", ConvoyHud.Gold);
            ConvoyHud.Fade(new Rect(right + 38, 25, 66, 1), ConvoyHud.Gold, Color.clear, true);

            var track = new Rect(449, 50, 382, 7);
            var rail = new Color(.54f, .54f, .62f, .84f);
            float filled = track.width * Mathf.Clamp01(progress);
            Fill(track, rail);
            Fill(new Rect(track.x, track.y + 1, track.width, track.height - 2), new Color32(32, 34, 56, 255));
            Color glow = new Color(1, .64f, .24f, .15f + .15f * pulse);
            if (filled > 0)
            {
                ConvoyHud.Fade(new Rect(track.x, track.y - 7, filled, 7), Color.clear, glow);
                ConvoyHud.Fade(new Rect(track.x, track.yMax, filled, 7), glow, Color.clear);
                ConvoyHud.Fade(new Rect(track.x, track.y, filled, track.height), new Color32(223, 153, 85, 255),
                    new Color32(255, 226, 161, 255), true);
            }
            float star = 18 + 6 * pulse;
            ConvoyHud.Icon(new Rect(track.x + filled - star / 2, track.center.y - star / 2, star, star), "star",
                new Color32(255, 246, 219, 255));
        }

        void DrawConvoySignal(string tag, string text, string detail, Color accent, FormationDefender last)
        {
            var tagStyle = approvedShop.LoopText(15, TextAnchor.MiddleLeft, accent == BattleAlert ? BattleAlert : ConvoyHud.Gold, 700);
            var mainStyle = approvedShop.LoopText(15, TextAnchor.MiddleLeft, ConvoyHud.Text, 700);
            var detailStyle = approvedShop.LoopText(13, TextAnchor.MiddleLeft, ConvoyHud.Soft, 600);
            float labelWidth = tagStyle.CalcSize(new GUIContent(tag)).x + 2;
            float detailWidth = string.IsNullOrEmpty(detail) ? 0 : detailStyle.CalcSize(new GUIContent(detail)).x + 14;
            const float gap = 24;
            float markers = last == null ? 0 : 66;
            float maxTextWidth = 586 - labelWidth - gap - detailWidth - markers;
            var message = new GUIContent(text);
            while (mainStyle.fontSize > 11 && mainStyle.CalcSize(message).x > maxTextWidth) --mainStyle.fontSize;
            float mainWidth = Mathf.Min(maxTextWidth, mainStyle.CalcSize(message).x + 2);
            float x = 640 - (labelWidth + gap + mainWidth + detailWidth + markers) / 2;
            GUI.Label(new Rect(x, 62, labelWidth, 27), tag, tagStyle);
            Fill(new Rect(x + labelWidth + gap / 2, 69, 1, 14), new Color(1, 1, 1, .35f));
            x += labelWidth + gap;
            GUI.Label(new Rect(x, 62, mainWidth, 27), message, mainStyle);
            x += mainWidth;
            if (detailWidth > 0)
            {
                GUI.Label(new Rect(x + 12, 62, detailWidth - 12, 27), detail, detailStyle);
                x += detailWidth;
            }
            if (last == null) return;
            int marked = Model.EncirclingCount(last);
            for (int i = 0; i < FormationBattleModel.EncirclementBodies; ++i)
                Fill(new Rect(x + 13 + i * 18, 74, 15, 4),
                    i < marked ? ConvoyHud.Gold : new Color(.38f, .37f, .48f));
        }

        internal Rect BattleReviewToggleRect
        {
            get
            {
                Rect next = CampaignSettlementContinueRect;
                return new Rect(next.x - 134, next.y + 2, 120, next.height - 4);
            }
        }

        bool BattleReviewAvailable => CampaignSettlementActionsVisible && Model?.Campaign != null && Model.Clock > 0;
        internal bool BattleReviewVisible => battleReviewOpen && BattleReviewAvailable;

        internal void ToggleBattleReview()
        {
            if (!BattleReviewAvailable || Campaign.HasBlockingChoice || openingGroundBall != null) return;
            PlayFormationUiSound(FormationUiSound.Click);
            battleReviewOpen = !battleReviewOpen;
        }

        void DrawBattleReviewToggle(bool available)
        {
            var rect = BattleReviewToggleRect;
            bool hover = available && rect.Contains(Event.current.mousePosition);
            TrackFormationUiHover("battle-review", rect, available);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(rect, hover ? new Color32(36, 85, 133, 255) : new Color32(19, 45, 75, 255));
                ApprovedUi.Border(rect, hover ? FormationHudChrome.WarmGoldLight : FormationHudChrome.TechCyan);
                string title = battleReviewOpen ? (Campaign.Finished ? "本关收益" : "返回结算") : "战斗复盘";
                SettlementText(rect, title, 15,
                    FormationHudChrome.IvoryText, available ? 1 : .6f, 700, TextAnchor.MiddleCenter);
            }
            if (available && GUI.Button(rect, GUIContent.none, GUIStyle.none)) ToggleBattleReview();
        }

        static string BattleStat(float value) => value >= 1000000 ? $"{value / 10000:0.0}万" : value.ToString("N0");

        readonly List<FormationFighter> reviewRows = new(12);
        int reviewFocusInstance;
        Rect reviewRowBounds;
        float reviewRowHeight;

        FormationFighter ReviewSelectionAt(Vector2 point)
        {
            if (reviewRowHeight > 0 && reviewRowBounds.Contains(point))
            {
                int index = Mathf.FloorToInt((point.y - reviewRowBounds.y) / reviewRowHeight);
                if (index >= 0 && index < reviewRows.Count) return reviewRows[index];
            }
            return null;
        }

        readonly List<(double At, string Label, Color Ink)> reviewMoments = new(14);
        void DrawReviewMoments(Rect panel, FormationFighter fighter)
        {
            var area = new Rect(panel.xMax + 12, panel.y, 238, panel.height);
            var line = new Color32(61, 81, 108, 255);
            var gold = (Color)FormationHudChrome.WarmGoldLight;
            var white = (Color)FormationHudChrome.IvoryText;
            var cyan = (Color)FormationHudChrome.TechCyan;
            Fill(area, new Color32(11, 19, 34, 252));
            ApprovedUi.Border(area, line);
            Fill(new Rect(area.x, area.y, area.width, 3), cyan);
            float x = area.x + 15;
            SettlementText(new Rect(x, area.y + 15, 208, 28), "关键时刻", 17, white, 1, 700);
            SettlementText(new Rect(x, area.y + 44, 208, 23), ShortBattleName(fighter), 14, cyan, 1, 600);
            Fill(new Rect(x, area.y + 78, 208, 1), line);
            var info = Model.RoleMoments(fighter);
            reviewMoments.Clear();
            void Note(double at, string name, Color ink)
            {
                if (at < 0) return;
                int i = reviewMoments.Count;
                while (i > 0 && reviewMoments[i - 1].At > at) --i;
                reviewMoments.Insert(i, (at, name, ink));
            }
            Note(info.FirstThreat, "首次受击", white);
            Note(info.Defend, "盾卫护主", cyan);
            Note(info.FirstHit, "首次造成伤害", white);
            Note(info.FirstHeal, "首次有效治疗", BattleMint);
            foreach (var cast in Model.SkillCasts)
                if (cast.Instance == fighter.Instance)
                {
                    Note(cast.At, "首次施放主技", gold);
                    break;
                }
            Note(info.FirstCounter, "反应装甲反击", cyan);
            Note(info.FirstMirror, "储能镜重演", cyan);
            Note(info.FirstPhase, "转阶段归来", BattleMint);
            Note(info.FirstFall, "首次阵亡", BattleAlert);
            Note(info.FirstReturn, "复活返场", BattleMint);
            Note(info.PeakAt, "单段最高  " + BattleStat(info.Peak), gold);
            if (info.FirstVictim != null)
            {
                string name = ShortBattleName(info.FirstVictim);
                Note(info.FirstBreak, "击倒 " + (name.Length > 7 ? name.Substring(0, 6) + "…" : name), BattleMint);
            }
            if (Model.Review.GateRunner == fighter) Note(Model.Clock, "进入蓝门", BattleMint);
            if (reviewMoments.Count == 0)
                SettlementText(new Rect(x, area.y + 98, 207, 26), "本场还未接敌", 14, SettlementMuted, 1);
            float top = area.y + 109;
            float step = Mathf.Min(50, (area.height - 180) / Mathf.Max(1, reviewMoments.Count - 1));
            if (reviewMoments.Count > 1) Fill(new Rect(x + 5, top, 1, (reviewMoments.Count - 1) * step), line);
            foreach (var moment in reviewMoments)
            {
                Fill(new Rect(x + 2, top - 3, 7, 7), moment.Ink);
                SettlementText(new Rect(x + 13, top - 13, 58, 26), $"{moment.At:0.0}秒", 13, SettlementMuted, 1, 500, TextAnchor.MiddleRight);
                SettlementText(new Rect(x + 82, top - 13, 136, 26), moment.Label, 13, moment.Ink, 1, 600);
                top += step;
            }
            Fill(new Rect(x, area.yMax - 44, 208, 1), line);
            SettlementText(new Rect(x, area.yMax - 40, 208, 32), "同类事件仅列首次，另记峰值", 12, SettlementMuted, 1, 500, TextAnchor.MiddleCenter);
        }

        void DrawReviewLoadout(Rect panel, FormationFighter unit)
        {
            float left = panel.x - 250, y = panel.y + 20;
            var area = new Rect(left, panel.y, 238, panel.height);
            var gold = (Color)FormationHudChrome.WarmGoldLight;
            var white = (Color)FormationHudChrome.IvoryText;
            var line = new Color32(61, 81, 108, 255);
            var inset = new Color32(25, 40, 61, 255);
            Fill(area, new Color32(11, 19, 34, 252));
            ApprovedUi.Border(area, line);
            Fill(new Rect(left, area.y, area.width, 3), gold);
            void Caption(float dy, string caption)
            {
                Fill(new Rect(left + 14, y + dy + 27, 210, 1), line);
                SettlementText(new Rect(left + 14, y + dy, 213, 23), caption, 14, gold, 1, 700);
            }
            Fill(new Rect(left + 13, y, 60, 64), inset);
            var spec = FormationCampaignRules.Find(unit.ArtId);
            DrawFormationPortrait(new Rect(left + 14, y + 1, 58, 62), spec?.CardId ?? "CARD_" + unit.ArtId);
            SettlementText(new Rect(left + 82, y, 151, 27), ShortBattleName(unit), unit.Name.Length > 8 ? 13 : 15, white, 1, 700);
            string star = new string('★', Mathf.Clamp(unit.Star, 1, 4));
            SettlementText(new Rect(left + 82, y + 27, 151, 30), star + (unit.Instance == Campaign.MainCarryInstance ? "    主C" : ""), 14, gold, 1, 700);

            Caption(80, "本场装备");
            int slot = 0;
            foreach (var entry in Model.WornInBattle(unit))
            {
                float top = y + 116 + slot * 66;
                var key = entry.Key;
                Fill(new Rect(left + 12, top, 214, 60), inset);
                DrawSupplyItem(new Rect(left + 18, top + 10, 39, 39), key);
                var name = FormationCampaignRun.ItemName(key);
                if (entry.Value > 1) name += "  × " + entry.Value;
                SettlementText(new Rect(left + 65, top + 4, 157, 24), name, 14, white, 1, 700);
                var result = Model.BattleItemResult(unit, key);
                SettlementText(new Rect(left + 65, top + 28, 159, 26), result,
                    result.Length > 17 ? 11 : 12, new Color32(149, 215, 238, 255), 1, 500);
                slot++;
            }
            if (slot == 0)
                SettlementText(new Rect(left + 14, y + 122, 210, 28), "本场未穿戴装备", 14, SettlementMuted, 1);

            Caption(323, "已激活羁绊");
            int tag = 0;
            foreach (var trait in Model.BattleTraits(unit))
            {
                var chip = new Rect(left + 13 + tag % 2 * 109, y + 363 + tag / 2 * 27, 103, 23);
                Fill(chip, inset);
                SettlementText(chip, trait, 13, white, 1, 600, TextAnchor.MiddleCenter);
                if (++tag == 6) break;
            }
            if (tag == 0)
                SettlementText(new Rect(left + 14, y + 363, 210, 24), "本场未激活羁绊", 13, SettlementMuted, 1);
            Fill(new Rect(left + 14, area.yMax - 44, 210, 1), line);
            SettlementText(new Rect(left + 12, area.yMax - 40, 214, 34), Model.BattleUnitHighlight(unit),
                13, BattleMint, 1, 600, TextAnchor.MiddleCenter);
        }
        static string BattleLossDetail(FormationBattleModel model)
        {
            // Report the actual bottleneck at the buzzer. This also works after skip.
            if (model.Review.ClearedAt >= 0)
            {
                var leader = model.LeadingBody();
                if (leader == null) return "清场后超时，结束时没有存活本体";
                float gap = FormationBattleModel.Width - 1 - leader.Position.x;
                string distance = gap < .1f ? "不足 0.1" : gap.ToString("0.0");
                return $"清场后 {model.Clock - model.Review.ClearedAt:0.0} 秒超时，距蓝门 {distance} 列";
            }
            FormationDefender pressure = null, medic = null;
            foreach (var defender in model.Defenders)
            {
                if (!defender.Alive) continue;
                if (defender.HasBossHealthPhases && model.InitialDefenderCount == 1)
                    return $"首领第 {defender.BossHealthPhase} 阶段，剩余生命 {BattleStat(defender.Health)}";
                if (defender.Healer && defender.HealingDone > (medic?.HealingDone ?? 0)) medic = defender;
                if (defender.DamageDone > (pressure?.DamageDone ?? 0)) pressure = defender;
            }
            if (medic != null)
                return $"{ApproachSide(medic)}医疗存活，已为守军治疗 {BattleStat(medic.HealingDone)}";
            if (pressure != null)
                return $"{ApproachSide(pressure)} {ShortBattleName(pressure)} 造成 {BattleStat(pressure.DamageDone)} 伤害";
            return $"超时时场上还剩 {model.RemainingDefenders} 名守军";
        }

        void DrawFormationBattleReview(Rect panel)
        {
            if (!formationMenuOpen && Event.current.type is EventType.MouseDown or EventType.MouseMove &&
                ReviewSelectionAt(Event.current.mousePosition) is { } chosen)
                reviewFocusInstance = chosen.Instance;
            if (Event.current.type != EventType.Repaint) return;
            var r = Model.Review;
            float left = panel.x + 32, y = panel.y + 121, width = panel.width - 64;
            var gold = (Color)FormationHudChrome.WarmGoldLight;
            var white = (Color)FormationHudChrome.IvoryText;
            string first = r.FirstDefeatAt < 0 ? "未击倒初始守军" :
                $"{r.FirstDefeatAt:0.0} 秒    {ShortBattleName(r.Breaker)} 击倒 {ShortBattleName(r.FirstDefeat)}";
            if (r.Transitions > 0 && Model.InitialDefenderCount == 1)
                first = $"{r.TransitionAt:0.0} 秒    首领第 {r.Transitions} 次转阶段";
            string finish = r.ClearedAt < 0 ? $"未清场    剩余 {Model.RemainingDefenders} 名守军" :
                r.GateRunner == null ? $"{r.ClearedAt:0.0} 秒清场    本体未及时进门" :
                $"{r.ClearedAt:0.0} 秒清场    {Model.Clock:0.0} 秒 {ShortBattleName(r.GateRunner)} 进门";
            Fill(new Rect(left, y, width, 34), new Color32(29, 51, 77, 242));
            Fill(new Rect(left, y, 3, 34), gold);
            SettlementText(new Rect(left + 10, y, 321, 34), first, 13, gold, 1, 700);
            SettlementText(new Rect(left + 332, y, width - 344, 34), finish, 13,
                r.GateRunner != null ? BattleMint : BattleAlert, 1, 700, TextAnchor.MiddleRight);

            reviewRows.Clear();
            foreach (var u in Model.Units)
                if (u.Enabled) reviewRows.Add(u);
            reviewRows.Sort((a, b) => b.DamageDone.CompareTo(a.DamageDone));
            if (reviewRows.Count == 0) return;
            float max = Mathf.Max(1, reviewRows[0].DamageDone);
            y += 38;
            float row = Mathf.Min(32, (panel.yMax - 103 - y - 22) / reviewRows.Count);
            void Cell(float offset, float span, string value, Color ink, int size, float height, bool title = false)
            {
                SettlementText(new Rect(left + offset, y, span, height), value, size, ink, 1, title ? 600 : 500,
                    offset < 12 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            }
            void Columns(string name, string attack, string heal, string taken, string absorb, string cast, string deaths,
                bool title, bool lead)
            {
                int font = title || row < 22 ? 12 : 13;
                float h = title ? 22 : row;
                Cell(9, 162, name, title ? SettlementMuted : lead ? gold : white, font, h, title);
                Cell(172, 82, attack, title ? SettlementMuted : gold, font, h, title);
                Cell(258, 74, heal, title ? SettlementMuted : BattleMint, font, h, title);
                Cell(336, 77, taken, title ? SettlementMuted : white, font, h, title);
                Cell(417, 84, absorb, title ? SettlementMuted : FormationHudChrome.TechCyan, font, h, title);
                Cell(505, 91, cast, title ? SettlementMuted : white, font, h, title);
                Cell(600, 60, deaths, title ? SettlementMuted : white, font, h, title);
            }
            Columns("上阵角色", "输出", "治疗", "承伤", "护盾吸收", "首技 / 次数", "阵亡", true, false);
            y += 22;
            reviewRowBounds = new Rect(left, y, width, reviewRows.Count * row);
            reviewRowHeight = row;
            var hovered = ReviewSelectionAt(Event.current.mousePosition);
            if (hovered != null && !formationMenuOpen) reviewFocusInstance = hovered.Instance;
            var focus = reviewRows.Find(u => u.Instance == reviewFocusInstance)
                ?? reviewRows.Find(u => u.Instance == Campaign.MainCarryInstance) ?? reviewRows[0];
            DrawReviewLoadout(panel, focus);
            DrawReviewMoments(panel, focus);
            int index = 0;
            foreach (var unit in reviewRows)
            {
                if (index++ % 2 == 0) Fill(new Rect(left, y, width, row), new Color(.4f, .61f, .86f, .09f));
                if (unit == focus)
                {
                    Fill(new Rect(left, y, width, row), new Color(.23f, .61f, .91f, .18f));
                    Fill(new Rect(left, y + 1, 3, row - 2), BattleMint);
                }
                int count = 0;
                double at = 0;
                foreach (var cast in Model.SkillCasts)
                {
                    if (cast.Instance != unit.Instance) continue;
                    if (count++ == 0) at = cast.At;
                }
                bool lead = unit.Instance == Campaign.MainCarryInstance;
                string name = ShortBattleName(unit);
                Columns(lead ? "★ " + name : name, BattleStat(unit.DamageDone), BattleStat(unit.HealingDone),
                    BattleStat(unit.HealthDamageTaken), BattleStat(unit.ShieldDamageTaken),
                    count == 0 ? "未施放" : $"{at:0.0}秒 / {count}", unit.Deaths.ToString(), false, lead);
                Fill(new Rect(left + 8, y + row - 2, 146 * unit.DamageDone / max, 2), SettlementFade(gold, .7f));
                y += row;
            }

            string detail = r.MedicDefeatAt >= 0 ?
                $"医疗退场    {r.MedicDefeatAt:0.0} 秒    {ShortBattleName(r.MedicBreaker)} 击倒 {ShortBattleName(r.MedicDefeat)}" :
                r.FirstDamageAt < 0 ? "本场未对初始守军造成生命伤害" :
                $"首次命中    {r.FirstDamageAt:0.0} 秒    {ShortBattleName(r.FirstAttacker)} 攻击 {ShortBattleName(r.FirstTarget)}";
            if (r.LongestChain >= 2) detail += $"    最多 {r.LongestChain} 连破";
            float enemyHeal = 0;
            foreach (var d in Model.Defenders) enemyHeal += d.HealingDone;
            SettlementText(new Rect(left + 6, panel.yMax - 101, 490, 28), detail, 12, SettlementMuted, 1);
            SettlementText(new Rect(left + 497, panel.yMax - 101, 169, 28), $"守军治疗   {BattleStat(enemyHeal)}",
                12, BattleMint, 1, 600, TextAnchor.MiddleRight);
        }
    }
}
