using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal static readonly Rect FormationTitlePvpButtonRect = new Rect(55, 604, 245, 45);

        static readonly Color PvpBlueAccent = new Color32(72, 198, 232, 255);
        static readonly Color PvpRedAccent = new Color32(236, 86, 86, 255);
        static readonly Color PvpGoldAccent = new Color32(236, 192, 102, 255);
        static readonly Color PvpPurpleAccent = new Color32(198, 128, 255, 255);

        static void PvpLabel(Rect rect, string text, int size, Color color, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            StartLabel(rect, text ?? string.Empty, size, color, bold ? 650 : 400, align, wrap);
        }

        static GUIStyle PvpWrapStyle(int size = 13, Color? color = null)
        {
            var style = ApprovedUi.Text(null, size, TextAnchor.UpperLeft, color ?? FormationHudChrome.IvoryText, 400);
            style.wordWrap = true;
            style.clipping = TextClipping.Clip;
            return style;
        }

        enum PvpLobbyTab { LocalAi, HostRoom, JoinRoom }

        FormationPvpMatchSession pvpSession;
        PvpLobbyTab pvpLobbyTab = PvpLobbyTab.LocalAi;
        string pvpNickname = "指挥官";
        string pvpJoinInput = "";
        int pvpSelectedMapIndex = 0;
        bool pvpRandomMap = false;
        int pvpStartingHp = FormationPvpRules.DefaultStartingHp;
        int pvpPrepSeconds = FormationPvpRules.DefaultPrepSeconds;
        bool pvpRankingShowOpponent;
        double pvpLastHitSoundAt = -10;
        readonly List<FormationPvpUnit> pvpScoutPreviewUnits = new List<FormationPvpUnit>();

        public FormationPvpMatchSession PvpSession => pvpSession;
        public bool PvpModeActive => pvpSession != null && pvpSession.IsActiveMatch;
        public bool PvpCombatViewActive => PvpModeActive &&
            (pvpSession.Phase == PvpMatchPhase.Fighting || pvpSession.Phase == PvpMatchPhase.RoundSummary);
        bool PvpBlocksPreparationInput => PvpModeActive &&
            (pvpSession.HasBlockingPvpChoice || pvpSession.Phase is PvpMatchPhase.WaitingForOpponent or PvpMatchPhase.RoundSummary or PvpMatchPhase.MatchFinished or PvpMatchPhase.Disconnected);

        internal void OpenFormationPvpLobby()
        {
            CaptureFormationDiscoveryBeforeLeavingPreparation();
            CloseFormationMenu();
            CancelFormationDrag();
            CancelFormationDifficultyPointer();
            pvpSession ??= new FormationPvpMatchSession();
            pvpSession.EnsureNetwork();
            pvpSession.Network.StartLanDiscovery();
            if (string.IsNullOrWhiteSpace(pvpJoinInput))
                pvpJoinInput = $"127.0.0.1:{FormationPvpRules.DefaultPort}";
            formationStartPage = FormationStartPage.PvpLobby;
        }

        internal void CloseFormationPvpLobby(bool returnToTitle = true)
        {
            if (pvpSession != null && !pvpSession.IsActiveMatch)
                pvpSession.LeaveMatch();
            if (returnToTitle)
                formationStartPage = FormationStartPage.Title;
        }

        internal void LeavePvpMatchToLobby()
        {
            pvpSession?.LeaveMatch();
            pvpScoutPreviewUnits.Clear();
            OpenFormationPvpLobby();
        }

        void BindPvpSessionEvents()
        {
            if (pvpSession == null) return;
            pvpSession.OnMatchInitialized -= HandlePvpMatchInitialized;
            pvpSession.OnMatchInitialized += HandlePvpMatchInitialized;
            pvpSession.OnRoundBattleStarted -= HandlePvpBattleStarted;
            pvpSession.OnRoundBattleStarted += HandlePvpBattleStarted;
            pvpSession.OnPreparationEntered -= HandlePvpPreparationEntered;
            pvpSession.OnPreparationEntered += HandlePvpPreparationEntered;
        }

        void HandlePvpMatchInitialized()
        {
            if (pvpSession?.LocalSession == null) return;
            Session = pvpSession.LocalSession;
            seed = Session.Seed;
            formationStartPage = FormationStartPage.Closed;
            if (!Ready) return;

            Model = new FormationBattleModel(seed, SelectFormationTerrain(Session.Run));
            Session.ApplyTo(Model);
            ResetFormationPreparation($"双人对战开始 · {pvpSession.CurrentSchedule.Label}");
            RebuildPvpScoutPreview();
            EnsureFormationArt();
            SyncActors();
        }

        void HandlePvpPreparationEntered()
        {
            if (!Ready || pvpSession?.LocalSession == null) return;
            Session = pvpSession.LocalSession;
            Model = new FormationBattleModel(seed, SelectFormationTerrain(Session.Run));
            Session.ApplyTo(Model);
            selectedPiece = 0;
            formationInspectedTag = null;
            SetMarketVisible(false);
            CloseCampaignPanels();
            CloseFormationTraitDetails();
            CloseFormationInspection();
            RebuildPvpScoutPreview();
            approvedShop?.SyncShopBenchModels();
            SelectFirstLineup();
            EnsureFormationArt();
            SyncActors();
            SetFormationView(false, immediate: true);
            notice = pvpSession.StatusBanner ?? "";
        }

        void HandlePvpBattleStarted()
        {
            if (!Ready) return;
            pvpLastHitSoundAt = -10;
            campaignSeaPainting = false;
            rewardHistoryOpen = false;
            CloseCampaignPanels();
            CloseFormationTraitDetails();
            CloseFormationInspection();
            CloseFormationRouteDetails();
            CancelFormationEquipmentInteraction();
            CloseFormationEquipmentDetails();
            SetMarketVisible(false);
            CancelFormationDrag();
            RefreshFormationOperatingVisibility();
            EnsureFormationArt();
            SyncActors();
            PlayFormationUiSound(FormationUiSound.BattleStart);
            UpdateFormationBackgroundMusic();
        }

        void RebuildPvpScoutPreview()
        {
            pvpScoutPreviewUnits.Clear();
            if (pvpSession == null) return;

            if (pvpSession.CurrentSchedule.Kind == PvpRoundKind.Creep)
            {
                var squad = FormationPvpRules.BuildCreepSquad(pvpSession.Round);
                for (int i = 0; i < squad.Length; i++)
                {
                    var c = squad[i];
                    pvpScoutPreviewUnits.Add(new FormationPvpUnit
                    {
                        Id = 9000 + i,
                        Side = PvpSide.Red,
                        IsCreep = true,
                        Enabled = true,
                        Alive = true,
                        Name = c.Name,
                        ArtId = c.ArtId,
                        Position = new Vector2(c.Col, c.Row),
                        Spawn = new Vector2(c.Col, c.Row),
                        Facing = Vector2.left,
                        MaxHealth = c.Health,
                        Health = c.Health,
                        Attack = c.Attack,
                        Armor = c.Armor,
                        MagicResistance = c.MagicResistance
                    });
                }
                return;
            }

            var snap = pvpSession.LastOpponentSnapshot;
            if (snap?.Units == null) return;
            for (int i = 0; i < snap.Units.Length; i++)
            {
                var u = snap.Units[i];
                var cat = FormationUnitCatalog.Find(u.ArtId);
                var fp = cat?.Footprint ?? Vector2Int.one;
                Vector2 mirrored = FormationPvpRules.MirrorDeploymentPosition(new Vector2(u.SpawnX, u.SpawnY), fp);
                Vector2 center = FormationPvpRules.AnchorToCenter(mirrored, fp);
                var stats = FormationPvpRules.StatsForUnit(u.ArtId, u.Star, u.TalulahCost);
                pvpScoutPreviewUnits.Add(new FormationPvpUnit
                {
                    Id = 9200 + i,
                    Side = PvpSide.Red,
                    IsCreep = false,
                    Enabled = true,
                    Alive = true,
                    Name = u.Name,
                    ArtId = u.ArtId,
                    Star = u.Star,
                    Position = center,
                    Spawn = mirrored,
                    Facing = Vector2.left,
                    MaxHealth = stats.MaxHealth,
                    Health = stats.MaxHealth,
                    Attack = stats.Attack
                });
            }
        }

        public bool TogglePvpReady()
        {
            if (!PvpModeActive || pvpSession == null) return false;
            if (OverflowCount > 0)
            {
                notice = "备战席还有溢出角色，请先上阵或出售。";
                PlayFormationUiSound(FormationUiSound.Reject);
                return false;
            }
            if (Model != null) Session?.SavePositions(Model);
            bool ok = pvpSession.ToggleLocalReady(Model);
            if (!ok)
            {
                notice = pvpSession.StatusBanner;
                PlayFormationUiSound(FormationUiSound.Reject);
            }
            else
            {
                PlayFormationUiSound(FormationUiSound.Click);
            }
            return ok;
        }

        void TickPvpSession(float unscaledDt)
        {
            if (pvpSession == null) return;
            float effectiveDt = PvpModeActive && (!Ready || FormationBoardUnfoldActive) ? 0f : unscaledDt;
            pvpSession.Tick(effectiveDt, Model);
            if (PvpCombatViewActive && pvpSession.ActiveBattle != null)
            {
                TickPvpCombatSounds();
            }
        }

        void TickPvpCombatSounds()
        {
            if (!soundEnabled || pvpSession?.ActiveBattle == null) return;
            var battle = pvpSession.ActiveBattle;
            for (int i = battle.Hits.Count - 1; i >= 0; i--)
            {
                var h = battle.Hits[i];
                if (h.At <= pvpLastHitSoundAt) break;
                if (battle.Clock - h.At > 0.15) continue;
                pvpLastHitSoundAt = h.At;
                if (h.Killed || h.Skill)
                    PlayFormationUiSound(h.Killed ? FormationUiSound.BattleStart : FormationUiSound.Click);
                break;
            }
        }

        IEnumerable<string> RequiredPvpArtIds()
        {
            if (pvpSession == null) yield break;
            if (pvpSession.ActiveBattle != null)
            {
                foreach (var u in pvpSession.ActiveBattle.Units)
                    if (!string.IsNullOrEmpty(u.ArtId)) yield return u.ArtId;
            }
            foreach (var u in pvpScoutPreviewUnits)
                if (!string.IsNullOrEmpty(u.ArtId)) yield return u.ArtId;
            if (pvpSession.LastOpponentSnapshot?.Units != null)
                foreach (var u in pvpSession.LastOpponentSnapshot.Units)
                    if (!string.IsNullOrEmpty(u.ArtId)) yield return u.ArtId;
        }

        void SyncPvpActors()
        {
            var current = new HashSet<int>();
            if (PvpCombatViewActive && pvpSession.ActiveBattle != null)
            {
                foreach (var u in pvpSession.ActiveBattle.Units)
                {
                    current.Add(u.Id);
                    Present(u, u.IsCreep);
                }
            }
            else
            {
                foreach (var unit in Model.Units)
                {
                    if (!unit.Enabled) continue;
                    current.Add(unit.Id);
                    Present(unit, false);
                }
                foreach (var scout in pvpScoutPreviewUnits)
                {
                    current.Add(scout.Id);
                    Present(scout, scout.IsCreep);
                }
            }

            foreach (var id in bodies.Keys.Where(id => !current.Contains(id)).ToArray())
            {
                Destroy(bodies[id].gameObject);
                bodies.Remove(id);
                formationLabelHeights.Remove(id);
                formationPulsingBodies.Remove(id);
            }
        }

        // ===================== PVP LOBBY UI =====================

        void DrawFormationPvpLobby()
        {
            pvpSession ??= new FormationPvpMatchSession();
            BindPvpSessionEvents();

            // Dark obsidian tactical canvas
            Fill(BattleRect, new Color32(14, 19, 28, 255));
            if (Event.current.type == EventType.Repaint)
            {
                var panelTex = FormationHudChrome.NavyConsoleBezel("pvp-lobby-bg", 1220, 640, 8f, 20f, 8f, 20f);
                FormationHudChrome.DrawTinted(new Rect(30, 40, 1220, 640), panelTex, Color.white);
                FormationHudChrome.DrawDivider(54, 114, 1172);
            }

            if (Button(new Rect(54, 56, 118, 38), "‹ 返回标题"))
            {
                CloseFormationPvpLobby(returnToTitle: true);
                return;
            }

            PvpLabel(new Rect(192, 50, 520, 32), "双人对战 · 怪物双阵对决", 24, FormationHudChrome.WarmGoldLight, true);
            PvpLabel(new Rect(192, 82, 760, 20),
                "参考金铲铲节奏：1-1~1-3 野怪发育 · 2-1/3-2/4-2 海克斯 · 2-4/3-4/4-4 战备选秀 · 独立牌库 · 30秒加时赛",
                12, FormationHudChrome.MutedText);

            // Left mode selector tabs
            var tabRects = new[]
            {
                new Rect(56, 134, 240, 74),
                new Rect(56, 220, 240, 74),
                new Rect(56, 306, 240, 74)
            };
            DrawPvpLobbyTab(tabRects[0], PvpLobbyTab.LocalAi, "本机演练 · AI 对手", "单机直接开打 · 练阵容与试平衡");
            DrawPvpLobbyTab(tabRects[1], PvpLobbyTab.HostRoom, "创建房间（房主）", "开启局域网 / 房间码直连");
            DrawPvpLobbyTab(tabRects[2], PvpLobbyTab.JoinRoom, "加入房间（挑战者）", "搜索局域网或输入房间码加入");

            // Rule cheat-sheet box on bottom left
            var ruleBox = new Rect(56, 404, 240, 248);
            Fill(ruleBox, new Color(0.05f, 0.08f, 0.13f, 0.92f));
            ApprovedUi.Border(ruleBox, new Color(0.28f, 0.36f, 0.48f, 0.65f));
            PvpLabel(new Rect(ruleBox.x + 14, ruleBox.y + 10, ruleBox.width - 28, 22), "双人对战核心规则", 14, PvpGoldAccent, true);
            string rulesText =
                "• 双方独立卡池，不互相卡牌\n" +
                "• 连胜 / 连败均享利息与连胜金\n" +
                "• 野怪关（1-1~1-3, x-6）掉装备且免扣血\n" +
                "• 玩家对决清场判胜，无 8 秒复活\n" +
                "• 30 秒触发加时赛（攻速+150% 治疗-66%）\n" +
                "• 备战按 V 侦察对手上回合阵型";
            var ruleStyle = PvpWrapStyle(12);
            GUI.Label(new Rect(ruleBox.x + 14, ruleBox.y + 38, ruleBox.width - 28, ruleBox.height - 48), rulesText, ruleStyle);

            // Right content area
            var content = new Rect(320, 134, 902, 518);
            Fill(content, new Color(0.06f, 0.09f, 0.15f, 0.88f));
            ApprovedUi.Border(content, new Color(0.32f, 0.42f, 0.56f, 0.55f));

            switch (pvpLobbyTab)
            {
                case PvpLobbyTab.LocalAi:
                    DrawPvpLocalAiTab(content);
                    break;
                case PvpLobbyTab.HostRoom:
                    DrawPvpHostTab(content);
                    break;
                case PvpLobbyTab.JoinRoom:
                    DrawPvpJoinTab(content);
                    break;
            }
        }

        void DrawPvpLobbyTab(Rect rect, PvpLobbyTab tab, string title, string subtitle)
        {
            bool active = pvpLobbyTab == tab;
            if (Button(rect, string.Empty, true, active))
            {
                if (pvpLobbyTab != tab)
                {
                    if (pvpSession != null && !pvpSession.IsActiveMatch) pvpSession.LeaveMatch();
                    pvpLobbyTab = tab;
                    if (tab == PvpLobbyTab.JoinRoom)
                    {
                        pvpSession.EnsureNetwork();
                        pvpSession.Network.StartLanDiscovery();
                    }
                }
            }
            PvpLabel(new Rect(rect.x + 14, rect.y + 12, rect.width - 28, 24), title, 16,
                active ? FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText, true);
            PvpLabel(new Rect(rect.x + 14, rect.y + 40, rect.width - 28, 20), subtitle, 11,
                active ? PvpGoldAccent : FormationHudChrome.MutedText);
        }

        void DrawPvpMatchConfigControls(Rect area, bool editable)
        {
            float x = area.x + 24, y = area.y + 20;
            bool prev = GUI.enabled;
            GUI.enabled = prev && editable;

            PvpLabel(new Rect(x, y, 120, 28), "你的昵称", 14, FormationHudChrome.IvoryText, true);
            pvpNickname = GUI.TextField(new Rect(x + 116, y, 220, 28), pvpNickname ?? "指挥官", 16);

            // Starting HP
            y += 46;
            PvpLabel(new Rect(x, y, 120, 28), "小小英雄血量", 14, FormationHudChrome.IvoryText, true);
            int[] hps = { 100, 80, 60 };
            for (int i = 0; i < hps.Length; i++)
                if (Button(new Rect(x + 116 + i * 96, y, 86, 30), $"{hps[i]} HP", editable, pvpStartingHp == hps[i]))
                    pvpStartingHp = hps[i];

            // Prep timer
            y += 44;
            PvpLabel(new Rect(x, y, 120, 28), "备战时限", 14, FormationHudChrome.IvoryText, true);
            int[] timers = { 45, 60, 0 };
            string[] timerLabels = { "45 秒", "60 秒", "不限时" };
            for (int i = 0; i < timers.Length; i++)
                if (Button(new Rect(x + 116 + i * 96, y, 86, 30), timerLabels[i], editable, pvpPrepSeconds == timers[i]))
                    pvpPrepSeconds = timers[i];

            // Map selector
            y += 46;
            PvpLabel(new Rect(x, y, 120, 28), "对决战场", 14, FormationHudChrome.IvoryText, true);
            if (Button(new Rect(x + 116, y, 118, 30), "随机地图", editable, pvpRandomMap))
                pvpRandomMap = true;
            var boards = (FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board));
            for (int i = 0; i < boards.Length; i++)
            {
                int col = i % 5;
                int row = i / 5;
                var btn = new Rect(x + 116 + col * 148, y + 38 + row * 36, 140, 30);
                bool sel = !pvpRandomMap && pvpSelectedMapIndex == i;
                if (Button(btn, FormationBattleMaps.DisplayName(boards[i]), editable, sel))
                {
                    pvpRandomMap = false;
                    pvpSelectedMapIndex = i;
                }
            }
            GUI.enabled = prev;
        }

        FormationPvpConfig BuildCurrentLobbyConfig() => new FormationPvpConfig
        {
            RoomName = $"{(string.IsNullOrWhiteSpace(pvpNickname) ? "指挥官" : pvpNickname.Trim())}的对决",
            MapBoard = pvpSelectedMapIndex,
            RandomMap = pvpRandomMap,
            StartingHp = pvpStartingHp,
            PrepSeconds = pvpPrepSeconds,
            StartingGold = FormationPvpRules.DefaultStartingGold
        };

        void DrawPvpLocalAiTab(Rect area)
        {
            DrawPvpMatchConfigControls(area, editable: true);

            var info = new Rect(area.x + 24, area.y + 286, area.width - 48, 124);
            Fill(info, new Color(0.04f, 0.07f, 0.11f, 0.9f));
            ApprovedUi.Border(info, new Color(0.32f, 0.45f, 0.58f, 0.5f));
            PvpLabel(new Rect(info.x + 16, info.y + 12, info.width - 32, 24), "本机演练模式说明", 15, PvpBlueAccent, true);
            GUI.Label(new Rect(info.x + 16, info.y + 40, info.width - 32, 76),
                "AI 对手使用完全独立的商店与牌库，按金铲铲节奏自动升人口、吃利息、追羁绊、合成装备并排布前后排。\n" +
                "适合单人体验双人对战节奏，或直接验证各羁绊在怪物互殴中的强度表现。",
                PvpWrapStyle(13));

            if (Button(new Rect(area.xMax - 252, area.yMax - 68, 228, 46), "开始双人演练  ▶", true, true))
            {
                pvpSession.StartLocalVsAi(pvpNickname, BuildCurrentLobbyConfig());
            }
        }

        void DrawPvpHostTab(Rect area)
        {
            bool hosting = pvpSession.Mode == PvpMatchMode.LanHost && pvpSession.Network != null && pvpSession.Network.IsHosting;
            DrawPvpMatchConfigControls(area, editable: !hosting);

            var box = new Rect(area.x + 24, area.y + 286, area.width - 48, 134);
            Fill(box, new Color(0.04f, 0.07f, 0.11f, 0.92f));
            ApprovedUi.Border(box, hosting ? PvpGoldAccent : new Color(0.32f, 0.45f, 0.58f, 0.5f));

            if (!hosting)
            {
                PvpLabel(new Rect(box.x + 16, box.y + 18, box.width - 32, 24), "开启局域网房主", 16, FormationHudChrome.WarmGoldLight, true);
                PvpLabel(new Rect(box.x + 16, box.y + 50, box.width - 32, 48),
                    "创建房间后会自动生成房间码并在局域网广播（兼容 ZeroTier / Tailscale / Radmin 等虚拟局域网）。\n朋友在同一网络下可直接列表一键加入，或粘贴房间码直连。",
                    13, FormationHudChrome.MutedText);
                if (Button(new Rect(area.xMax - 240, area.yMax - 68, 216, 46), "创建对战房间", true, true))
                {
                    pvpSession.HostLanRoom(pvpNickname, BuildCurrentLobbyConfig());
                }
            }
            else
            {
                string code = pvpSession.Network.RoomCode;
                string addr = $"{pvpSession.Network.LocalLanIp}:{pvpSession.Network.ListenPort}";
                PvpLabel(new Rect(box.x + 16, box.y + 12, 420, 26), $"房间码：{code}", 20, PvpGoldAccent, true);
                PvpLabel(new Rect(box.x + 16, box.y + 42, 420, 22), $"直连地址：{addr}", 13, FormationHudChrome.MutedText);

                if (Button(new Rect(box.xMax - 150, box.y + 14, 134, 34), "复制房间码"))
                {
                    GUIUtility.systemCopyBuffer = code;
                    notice = "已复制房间码：" + code;
                }

                // Player slots
                PvpLabel(new Rect(box.x + 16, box.y + 82, 340, 24),
                    $"蓝方（房主）：{pvpSession.LocalPlayerName}   ✓ 就绪", 14, PvpBlueAccent, true);
                string guestText = pvpSession.OpponentConnected
                    ? $"红方（挑战者）：{pvpSession.OpponentPlayerName}   {(pvpSession.GuestLobbyReady ? "✓ 已准备" : "准备中")}"
                    : "红方（挑战者）：等待对手加入房间…";
                PvpLabel(new Rect(box.x + 380, box.y + 82, 440, 24), guestText, 14,
                    pvpSession.OpponentConnected ? PvpRedAccent : FormationHudChrome.MutedText, true);

                if (Button(new Rect(area.x + 24, area.yMax - 68, 148, 44), "关闭房间"))
                    pvpSession.LeaveMatch();

                bool canStart = pvpSession.OpponentConnected;
                if (Button(new Rect(area.xMax - 240, area.yMax - 68, 216, 46),
                    canStart ? "开始双人对战  ▶" : "等待对手加入…", canStart, canStart))
                {
                    pvpSession.HostStartLanMatch();
                }
            }
        }

        void DrawPvpJoinTab(Rect area)
        {
            float x = area.x + 24, y = area.y + 20;
            bool connected = pvpSession.Mode == PvpMatchMode.LanClient && pvpSession.OpponentConnected;
            bool connecting = pvpSession.Network != null && pvpSession.Network.IsConnecting;

            PvpLabel(new Rect(x, y, 100, 28), "你的昵称", 14, FormationHudChrome.IvoryText, true);
            pvpNickname = GUI.TextField(new Rect(x + 106, y, 220, 28), pvpNickname ?? "挑战者", 16);

            y += 46;
            PvpLabel(new Rect(x, y, 120, 28), "房间码 / IP", 14, FormationHudChrome.IvoryText, true);
            pvpJoinInput = GUI.TextField(new Rect(x + 106, y, 360, 30), pvpJoinInput ?? "", 48);
            if (Button(new Rect(x + 480, y, 140, 30), connecting ? "连接中…" : "连接房间", !connecting && !connected, !connected))
            {
                pvpSession.JoinLanRoom(pvpNickname, pvpJoinInput);
            }
            if (connected && Button(new Rect(x + 632, y, 110, 30), "断开连接"))
                pvpSession.LeaveMatch();

            if (!string.IsNullOrEmpty(pvpSession.StatusBanner))
                PvpLabel(new Rect(x, y + 36, area.width - 48, 22), pvpSession.StatusBanner, 13, PvpGoldAccent);

            // LAN discovered room list
            y += 72;
            var listBox = new Rect(x, y, area.width - 48, 220);
            Fill(listBox, new Color(0.04f, 0.06f, 0.10f, 0.92f));
            ApprovedUi.Border(listBox, new Color(0.28f, 0.38f, 0.52f, 0.55f));
            PvpLabel(new Rect(listBox.x + 14, listBox.y + 10, 400, 24), "局域网自动发现房间", 15, PvpBlueAccent, true);

            var rooms = pvpSession.Network?.GetDiscoveredRooms() ?? Array.Empty<DiscoveredLanRoom>();
            if (rooms.Length == 0)
            {
                PvpLabel(new Rect(listBox.x + 14, listBox.y + 52, listBox.width - 28, 30),
                    "暂未搜索到同局域网内的房间，可直接粘贴房主的房间码或 IP:端口 连接。", 13, FormationHudChrome.MutedText);
            }
            else
            {
                for (int i = 0; i < Math.Min(4, rooms.Length); i++)
                {
                    var r = rooms[i];
                    var row = new Rect(listBox.x + 14, listBox.y + 42 + i * 42, listBox.width - 28, 36);
                    Fill(row, new Color(0.09f, 0.13f, 0.20f, 0.92f));
                    string boardName = FormationBattleMaps.DisplayName((FormationBattleMaps.Board)Mathf.Clamp(r.Beacon.MapBoard, 0, 9));
                    PvpLabel(new Rect(row.x + 12, row.y + 6, 460, 24),
                        $"{r.Beacon.RoomName}  ·  {boardName}  ·  {r.Beacon.StartingHp} HP  ({r.RemoteIp}:{r.Beacon.Port})",
                        13, FormationHudChrome.IvoryText, true);
                    if (Button(new Rect(row.xMax - 110, row.y + 3, 100, 30), "加入", !connected && !connecting, true))
                    {
                        pvpJoinInput = $"{r.RemoteIp}:{r.Beacon.Port}";
                        pvpSession.JoinLanRoom(pvpNickname, pvpJoinInput);
                    }
                }
            }

            if (connected)
            {
                var readyBox = new Rect(x, area.yMax - 92, area.width - 48, 72);
                Fill(readyBox, new Color(0.06f, 0.11f, 0.16f, 0.95f));
                ApprovedUi.Border(readyBox, PvpBlueAccent);
                string mapText = pvpSession.Config.RandomMap ? "随机地图"
                    : FormationBattleMaps.DisplayName((FormationBattleMaps.Board)Mathf.Clamp(pvpSession.Config.MapBoard, 0, 9));
                PvpLabel(new Rect(readyBox.x + 16, readyBox.y + 12, 460, 24),
                    $"已加入 {pvpSession.OpponentPlayerName} 的房间 · {mapText} · {pvpSession.Config.StartingHp} HP",
                    15, FormationHudChrome.IvoryText, true);
                PvpLabel(new Rect(readyBox.x + 16, readyBox.y + 40, 460, 20),
                    "请点击右侧准备按钮，等待房主开启对战。", 12, FormationHudChrome.MutedText);
                if (Button(new Rect(readyBox.xMax - 178, readyBox.y + 14, 162, 44),
                    pvpSession.GuestLobbyReady ? "取消准备" : "准备就绪  ✓", true, !pvpSession.GuestLobbyReady))
                {
                    pvpSession.ToggleGuestLobbyReady();
                }
            }
        }

        // ===================== IN-MATCH PVP HUD & OVERLAYS =====================

        void DrawPvpTopHeader()
        {
            if (pvpSession == null) return;
            var bar = new Rect(0, 0, 1280, 58);
            Fill(bar, new Color(0.04f, 0.06f, 0.10f, 0.94f));
            Fill(new Rect(0, 57, 1280, 1), new Color(0.32f, 0.44f, 0.58f, 0.65f));

            // Left: Exit button
            if (Button(new Rect(14, 11, 82, 36), "‹ 退出"))
                LeavePvpMatchToLobby();

            // Blue player status (Left)
            bool blueIsLocal = pvpSession.LocalSide == PvpSide.Blue;
            DrawPvpPlayerStrip(new Rect(110, 6, 360, 46), PvpSide.Blue, pvpSession.BlueName, pvpSession.BlueHp,
                blueIsLocal ? Session.Shop.Level : pvpSession.OpponentLevel,
                blueIsLocal ? pvpSession.LocalWinStreak : pvpSession.OpponentWinStreak,
                blueIsLocal ? pvpSession.LocalLossStreak : pvpSession.OpponentLossStreak,
                blueIsLocal ? pvpSession.LocalReady : pvpSession.OpponentReady,
                blueIsLocal);

            // Center: Stage / Round / Timer / Overtime
            var center = new Rect(484, 5, 312, 48);
            Fill(center, new Color(0.08f, 0.11f, 0.17f, 0.96f));
            ApprovedUi.Border(center, pvpSession.ActiveBattle?.OvertimeActive == true ? PvpRedAccent : PvpGoldAccent);

            var sched = pvpSession.CurrentSchedule;
            string kindTag = sched.Kind == PvpRoundKind.Creep ? "野怪关" : sched.Kind == PvpRoundKind.DraftAndPvp ? "选秀 · 对决" : "玩家对决";
            string timerText;
            Color timerColor = PvpGoldAccent;
            if (pvpSession.Phase == PvpMatchPhase.Fighting && pvpSession.ActiveBattle != null)
            {
                if (pvpSession.ActiveBattle.OvertimeActive)
                {
                    timerText = $"⚡ 加时赛 {pvpSession.ActiveBattle.TimeRemaining:0.0}s";
                    timerColor = PvpRedAccent;
                }
                else
                {
                    timerText = $"战斗 {pvpSession.ActiveBattle.Clock:0.0}s · {pvpSession.ActiveBattle.LivingCombatantCount(PvpSide.Blue)} vs {pvpSession.ActiveBattle.LivingCombatantCount(PvpSide.Red)}";
                }
            }
            else if (pvpSession.Phase == PvpMatchPhase.WaitingForOpponent)
            {
                timerText = "等待对手就绪…";
                timerColor = PvpBlueAccent;
            }
            else if (pvpSession.Phase == PvpMatchPhase.RoundSummary)
            {
                timerText = $"回合结算 ({pvpSession.RoundSummaryRemaining:0}s)";
            }
            else
            {
                timerText = pvpSession.HasPrepTimer ? $"备战倒计时 {Mathf.CeilToInt(pvpSession.PrepTimeRemaining)}s" : "备战中 · 不限时";
            }

            PvpLabel(new Rect(center.x, center.y + 3, center.width, 20),
                $"阶段 {sched.Label}  ·  {kindTag}", 13, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
            PvpLabel(new Rect(center.x, center.y + 24, center.width, 20),
                timerText, 14, timerColor, true, TextAnchor.MiddleCenter);

            // Red player status (Right)
            bool redIsLocal = pvpSession.LocalSide == PvpSide.Red;
            DrawPvpPlayerStrip(new Rect(810, 6, 356, 46), PvpSide.Red, pvpSession.RedName, pvpSession.RedHp,
                redIsLocal ? Session.Shop.Level : pvpSession.OpponentLevel,
                redIsLocal ? pvpSession.LocalWinStreak : pvpSession.OpponentWinStreak,
                redIsLocal ? pvpSession.LocalLossStreak : pvpSession.OpponentLossStreak,
                redIsLocal ? pvpSession.LocalReady : pvpSession.OpponentReady,
                redIsLocal);

            // Pause button during LocalVsAi combat
            if (pvpSession.Phase == PvpMatchPhase.Fighting && pvpSession.Mode == PvpMatchMode.LocalVsAi && pvpSession.ActiveBattle != null)
            {
                if (Button(new Rect(1176, 11, 44, 36), pvpSession.ActiveBattle.Paused ? "继续" : "暂停"))
                    pvpSession.ActiveBattle.Paused = !pvpSession.ActiveBattle.Paused;
            }
        }

        void DrawPvpPlayerStrip(Rect rect, PvpSide side, string name, int hp, int level, int winStreak, int lossStreak, bool ready, bool isLocal)
        {
            Color accent = side == PvpSide.Blue ? PvpBlueAccent : PvpRedAccent;
            Fill(rect, new Color(0.07f, 0.10f, 0.15f, 0.92f));
            Fill(new Rect(side == PvpSide.Blue ? rect.x : rect.xMax - 4, rect.y, 4, rect.height), accent);

            string tag = isLocal ? $"{name}（你）" : name;
            string streak = winStreak >= 2 ? $"🔥{winStreak}连胜" : lossStreak >= 2 ? $"💧{lossStreak}连败" : "";
            string readyTag = pvpSession.Phase is PvpMatchPhase.Preparation or PvpMatchPhase.WaitingForOpponent && ready ? "✓就绪" : "";

            PvpLabel(new Rect(rect.x + 12, rect.y + 4, 210, 20), $"{tag}  Lv.{level}  {streak}", 13,
                isLocal ? FormationHudChrome.IvoryText : FormationHudChrome.MutedText, true);
            PvpLabel(new Rect(rect.xMax - 124, rect.y + 4, 112, 20),
                string.IsNullOrEmpty(readyTag) ? $"{hp} / {pvpSession.Config.StartingHp}" : $"{readyTag}  {hp} HP",
                13, accent, true, TextAnchor.MiddleRight);

            // Tactician HP bar
            var hpBg = new Rect(rect.x + 12, rect.y + 28, rect.width - 24, 11);
            Fill(hpBg, new Color(0.02f, 0.03f, 0.05f, 0.95f));
            float frac = Mathf.Clamp01((float)hp / Mathf.Max(1, pvpSession.Config.StartingHp));
            Fill(new Rect(hpBg.x + 1, hpBg.y + 1, (hpBg.width - 2) * frac, hpBg.height - 2), accent);
        }

        void DrawPvpCombatWorldLabels()
        {
            if (pvpSession?.ActiveBattle == null) return;
            var battle = pvpSession.ActiveBattle;
            var labelFrame = new Rect(0, 62, 1280, 654);

            for (int i = 0; i < battle.Units.Count; i++)
            {
                var u = battle.Units[i];
                if (!u.Alive || !FormationActorVisibleInView(u)) continue;
                var p = FormationWorldLabelPoint(u);
                if (p.y < labelFrame.yMin + 4 || p.y > labelFrame.yMax - 4) continue;

                const float w = 48f, h = 5f;
                var bar = new Rect(p.x - w * 0.5f, p.y, w, h);
                float hpFrac = Mathf.Clamp01(u.Health / Mathf.Max(1f, u.MaxHealth));
                Color teamColor = u.Side == PvpSide.Blue ? PvpBlueAccent : PvpRedAccent;

                Fill(bar, new Color(0.02f, 0.03f, 0.05f, 0.92f));
                Fill(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * hpFrac, bar.height - 2), teamColor);
                if (u.Shield > 0.5f)
                {
                    float sFrac = Mathf.Clamp01(u.Shield / Mathf.Max(1f, u.MaxHealth));
                    Fill(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * sFrac, 2f), new Color(0.76f, 0.94f, 1f, 0.92f));
                }

                if (u.SkillRequired > 0f)
                {
                    var mpBar = new Rect(bar.x, bar.yMax + 1, bar.width, 3f);
                    float mpFrac = Mathf.Clamp01(u.SkillCharge / u.SkillRequired);
                    Fill(mpBar, new Color(0.02f, 0.03f, 0.06f, 0.88f));
                    Fill(new Rect(mpBar.x + 1, mpBar.y + 1, (mpBar.width - 2) * mpFrac, 1.5f),
                        mpFrac >= 0.99f ? PvpGoldAccent : new Color(0.28f, 0.68f, 1f, 0.95f));
                }

                string starStr = !u.IsCreep && !u.IsSummon ? new string('★', u.Star) + " " : "";
                Label(new Rect(p.x - 68, p.y - 17, 136, 16), starStr + u.Name, 11,
                    u.Side == PvpSide.Blue ? new Color(0.84f, 0.96f, 1f) : new Color(1f, 0.84f, 0.84f), TextAnchor.MiddleCenter);
            }

            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < battle.Hits.Count; i++)
            {
                var h = battle.Hits[i];
                double age = battle.Clock - h.At;
                if (age < 0 || age > 0.78) continue;
                if (!FormationPointVisibleInView(h.To)) continue;
                if (h.ShowDamageNumber || h.Heal)
                {
                    var pt = CellScreen(h.To);
                    float rise = 24f + (float)age * 52f;
                    Color c = h.Heal ? new Color(0.45f, 0.96f, 0.58f) : h.DamageType == 2 ? Color.white : h.DamageType == 1 ? PvpPurpleAccent : PvpGoldAccent;
                    c.a = Mathf.Clamp01(1f - (float)(age / 0.78));
                    Label(new Rect(pt.x - 40, pt.y - rise, 80, 22), (h.Heal ? "+" : "") + Mathf.RoundToInt(h.Amount), h.Skill ? 15 : 12, c, TextAnchor.MiddleCenter);
                }
            }
        }

        void DrawPvpCombatHudAndRanking()
        {
            DrawPvpTopHeader();
            var battle = pvpSession?.ActiveBattle;
            if (battle == null) return;

            // Overtime alert banner (only during active combat, never colliding with round summary)
            if (pvpSession.Phase == PvpMatchPhase.Fighting && battle.OvertimeActive)
            {
                var ot = new Rect(420, 66, 440, 28);
                Fill(ot, new Color(0.55f, 0.10f, 0.12f, 0.92f));
                ApprovedUi.Border(ot, PvpGoldAccent);
                PvpLabel(ot, "⚡ 加时赛已激活 · 攻速+150%  伤害+80%  治疗/护盾-66%", 13, FormationHudChrome.WarmGoldLight, true, TextAnchor.MiddleCenter);
            }

            // Dual-side damage ranking on right edge
            var panel = new Rect(1056, 72, 210, 286);
            Fill(panel, new Color(0.04f, 0.06f, 0.10f, 0.88f));
            ApprovedUi.Border(panel, new Color(0.30f, 0.42f, 0.56f, 0.6f));
            PvpSide shownSide = pvpRankingShowOpponent ? (pvpSession.LocalSide == PvpSide.Blue ? PvpSide.Red : PvpSide.Blue) : pvpSession.LocalSide;
            if (Button(new Rect(panel.x + 8, panel.y + 6, 94, 24), "我方输出", true, !pvpRankingShowOpponent))
                pvpRankingShowOpponent = false;
            if (Button(new Rect(panel.x + 108, panel.y + 6, 94, 24), battle.IsCreepRound ? "野怪输出" : "对手输出", true, pvpRankingShowOpponent))
                pvpRankingShowOpponent = true;

            var ranked = battle.Units.Where(u => u.Side == shownSide && !u.IsSummon)
                .OrderByDescending(u => u.DamageDone).ThenBy(u => u.Id).Take(7).ToArray();
            float maxDmg = Mathf.Max(1f, ranked.FirstOrDefault()?.DamageDone ?? 1f);
            Color barCol = shownSide == PvpSide.Blue ? PvpBlueAccent : PvpRedAccent;
            for (int i = 0; i < ranked.Length; i++)
            {
                var u = ranked[i];
                var row = new Rect(panel.x + 10, panel.y + 38 + i * 34, panel.width - 20, 28);
                PvpLabel(new Rect(row.x, row.y, 126, 16), $"{u.Name}", 11, FormationHudChrome.IvoryText, true);
                PvpLabel(new Rect(row.xMax - 64, row.y, 64, 16), $"{u.DamageDone:N0}", 11, PvpGoldAccent, true, TextAnchor.MiddleRight);
                var bar = new Rect(row.x, row.y + 18, row.width, 6);
                Fill(bar, new Color(0.02f, 0.03f, 0.05f, 0.9f));
                Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(u.DamageDone / maxDmg), bar.height), barCol);
            }
        }

        void DrawPvpOverlays()
        {
            if (!PvpModeActive || pvpSession == null) return;

            // Active augment chips strip during prep (below top bar)
            if (pvpSession.Phase == PvpMatchPhase.Preparation && pvpSession.LocalAugments.Count > 0 && !pvpSession.HasBlockingPvpChoice)
            {
                float ax = 436;
                for (int i = 0; i < pvpSession.LocalAugments.Count; i++)
                {
                    var aug = FormationPvpRules.FindAugment(pvpSession.LocalAugments[i]);
                    if (aug == null) continue;
                    var chip = new Rect(ax + i * 138, 62, 130, 24);
                    Fill(chip, new Color(0.08f, 0.11f, 0.18f, 0.90f));
                    ApprovedUi.Border(chip, aug.Tier == "彩" ? PvpPurpleAccent : aug.Tier == "金" ? PvpGoldAccent : FormationHudChrome.SlateEdge);
                    PvpLabel(chip, $"[{aug.Tier}] {aug.Name}", 11, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                }
            }

            if (pvpSession.PendingAugments.Count > 0)
            {
                DrawPvpAugmentChoiceModal();
                return;
            }
            if (pvpSession.PendingDraftOptions.Count > 0)
            {
                DrawPvpDraftModal();
                return;
            }
            if (pvpSession.Phase == PvpMatchPhase.RoundSummary)
            {
                DrawPvpRoundSummaryBanner();
                return;
            }
            if (pvpSession.Phase == PvpMatchPhase.MatchFinished)
            {
                DrawPvpMatchFinishedModal();
                return;
            }
            if (pvpSession.Phase == PvpMatchPhase.Disconnected)
            {
                DrawPvpDisconnectedModal();
            }
        }

        void DrawPvpAugmentChoiceModal()
        {
            Fill(new Rect(0, 58, 1280, 662), new Color(0.02f, 0.03f, 0.07f, 0.78f));
            var box = new Rect(140, 128, 1000, 444);
            Fill(box, new Color(0.06f, 0.09f, 0.14f, 0.98f));
            Color tierColor = pvpSession.PendingAugmentTier == "彩" ? PvpPurpleAccent
                : pvpSession.PendingAugmentTier == "金" ? PvpGoldAccent : PvpBlueAccent;
            ApprovedUi.Border(box, tierColor);

            PvpLabel(new Rect(box.x + 28, box.y + 18, 680, 34),
                $"阶段 {pvpSession.CurrentSchedule.Label}  ·  海克斯强化三选一（{pvpSession.PendingAugmentTier}档）", 22, tierColor, true);
            PvpLabel(new Rect(box.x + 28, box.y + 52, 680, 20),
                "双方本回合获得完全相同的强化品质档位，选定后整局生效。", 13, FormationHudChrome.MutedText);

            if (!pvpSession.AugmentRerolled && Button(new Rect(box.xMax - 178, box.y + 22, 150, 36), "免费重抽（1次）"))
                pvpSession.RerollAugments();

            for (int i = 0; i < pvpSession.PendingAugments.Count; i++)
            {
                var aug = pvpSession.PendingAugments[i];
                var card = new Rect(box.x + 28 + i * 320, box.y + 92, 304, 322);
                Fill(card, new Color(0.09f, 0.13f, 0.20f, 0.96f));
                ApprovedUi.Border(card, tierColor);
                PvpLabel(new Rect(card.x + 18, card.y + 18, card.width - 36, 22), $"{aug.Tier} · {aug.Category}", 13, tierColor, true);
                PvpLabel(new Rect(card.x + 18, card.y + 46, card.width - 36, 32), aug.Name, 20, FormationHudChrome.IvoryText, true);
                GUI.Label(new Rect(card.x + 18, card.y + 92, card.width - 36, 150), aug.Description, PvpWrapStyle(14));
                if (Button(new Rect(card.x + 24, card.yMax - 58, card.width - 48, 40), "选择此强化", true, true))
                {
                    pvpSession.ChooseAugment(i);
                    RefreshCampaignPreparation();
                    return;
                }
            }
        }

        void DrawPvpDraftModal()
        {
            Fill(new Rect(0, 58, 1280, 662), new Color(0.02f, 0.03f, 0.07f, 0.78f));
            var box = new Rect(110, 144, 1060, 412);
            Fill(box, new Color(0.06f, 0.09f, 0.14f, 0.98f));
            ApprovedUi.Border(box, PvpGoldAccent);

            PvpLabel(new Rect(box.x + 28, box.y + 18, 720, 32),
                $"阶段 {pvpSession.CurrentSchedule.Label}  ·  战备选秀（四选一）", 22, PvpGoldAccent, true);
            string sub = pvpSession.DraftLowHpBonus
                ? "当前血量落后，选秀额外获得 +2 金币低血量补贴！"
                : "选择一组「角色 + 装备」立刻加入你的备战席与装备栏。";
            PvpLabel(new Rect(box.x + 28, box.y + 52, 720, 22), sub, 13,
                pvpSession.DraftLowHpBonus ? PvpBlueAccent : FormationHudChrome.MutedText, pvpSession.DraftLowHpBonus);

            for (int i = 0; i < pvpSession.PendingDraftOptions.Count; i++)
            {
                var opt = pvpSession.PendingDraftOptions[i];
                var card = new Rect(box.x + 28 + i * 254, box.y + 94, 240, 290);
                Fill(card, new Color(0.09f, 0.13f, 0.20f, 0.96f));
                ApprovedUi.Border(card, PvpGoldAccent);
                DrawFormationPortrait(new Rect(card.x + 56, card.y + 16, 128, 128), opt.CardId);
                PvpLabel(new Rect(card.x + 12, card.y + 152, card.width - 24, 24),
                    $"{opt.UnitName}（{opt.Cost}费）", 15, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                PvpLabel(new Rect(card.x + 12, card.y + 182, card.width - 24, 24),
                    $"附带装备：{opt.ItemName}", 13, PvpGoldAccent, true, TextAnchor.MiddleCenter);
                if (Button(new Rect(card.x + 24, card.yMax - 54, card.width - 48, 38), "选定补给", true, true))
                {
                    pvpSession.ChooseDraftOption(i);
                    RefreshCampaignPreparation();
                    return;
                }
            }
        }

        void DrawPvpRoundSummaryBanner()
        {
            var s = pvpSession.LastSummary;
            var inc = pvpSession.LastIncome;
            if (s == null) return;

            var box = new Rect(330, 92, 620, 174);
            Fill(box, new Color(0.05f, 0.08f, 0.13f, 0.96f));
            bool isCreep = pvpSession.ActiveBattle?.IsCreepRound == true;
            bool localWon = isCreep ? s.WinnerSide == (int)PvpSide.Blue : s.WinnerSide == (int)pvpSession.LocalSide;
            bool draw = !isCreep && s.WinnerSide < 0;
            Color accent = localWon ? PvpGoldAccent : draw ? PvpBlueAccent : PvpRedAccent;
            ApprovedUi.Border(box, accent);

            string title = isCreep
                ? (localWon ? "野怪清场 · 战利品到手！" : "野怪突围 · 获得保底补给")
                : (localWon ? "回合胜利！" : draw ? "回合平局" : "回合落败");

            string hpLine;
            if (isCreep)
                hpLine = pvpSession.LastLootText ?? "野怪关免扣小小英雄血量";
            else if (localWon)
                hpLine = $"我方存活 {(pvpSession.LocalSide == PvpSide.Blue ? s.BlueRemaining : s.RedRemaining)} 名 · 对手受到 -{(pvpSession.LocalSide == PvpSide.Blue ? s.DamageToRed : s.DamageToBlue)} HP 伤害";
            else if (draw)
                hpLine = $"双方各受到 -{s.DamageToBlue} HP 伤害";
            else
                hpLine = $"对手存活 {(pvpSession.LocalSide == PvpSide.Blue ? s.RedRemaining : s.BlueRemaining)} 名 · 我方受到 -{(pvpSession.LocalSide == PvpSide.Blue ? s.DamageToBlue : s.DamageToRed)} HP 伤害";

            PvpLabel(new Rect(box.x + 22, box.y + 14, 420, 30), title, 22, accent, true);
            PvpLabel(new Rect(box.x + 22, box.y + 50, box.width - 44, 24), hpLine, 14, FormationHudChrome.IvoryText, true);

            if (inc != null)
            {
                string eco = $"本回合收益：基础 +{inc.BaseGold}金  ·  利息 +{inc.InterestGold}金  ·  连胜/连败 +{inc.StreakGold}金" +
                             (inc.WinBonusGold > 0 ? $"  ·  胜场 +{inc.WinBonusGold}金" : "") +
                             $"  ·  经验 +{inc.Experience}";
                PvpLabel(new Rect(box.x + 22, box.y + 82, box.width - 44, 24), eco, 13, PvpGoldAccent);
            }

            if (Button(new Rect(box.xMax - 178, box.yMax - 48, 156, 34),
                $"下一回合 ({Mathf.CeilToInt(pvpSession.RoundSummaryRemaining)}s) ›", true, true))
            {
                pvpSession.AdvanceToNextRound();
            }
        }

        void DrawPvpMatchFinishedModal()
        {
            Fill(BattleRect, new Color(0.02f, 0.03f, 0.07f, 0.86f));
            var box = new Rect(260, 118, 760, 484);
            Fill(box, new Color(0.06f, 0.09f, 0.14f, 0.98f));
            bool localWon = pvpSession.MatchWinnerSide == (int)pvpSession.LocalSide;
            Color accent = localWon ? PvpGoldAccent : PvpRedAccent;
            ApprovedUi.Border(box, accent);

            PvpLabel(new Rect(box.x, box.y + 24, box.width, 44),
                localWon ? "双人对战 · 登顶吃鸡！" : "双人对战 · 惜败出局", 34, accent, true, TextAnchor.MiddleCenter);
            PvpLabel(new Rect(box.x, box.y + 74, box.width, 26),
                $"总计 {pvpSession.Round} 回合（阶段 {pvpSession.CurrentSchedule.Label}）  ·  胜场 {pvpSession.LocalWins} / 败场 {pvpSession.LocalLosses}",
                15, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);

            // Final score comparison
            var scoreBox = new Rect(box.x + 44, box.y + 120, box.width - 88, 92);
            Fill(scoreBox, new Color(0.04f, 0.06f, 0.10f, 0.92f));
            PvpLabel(new Rect(scoreBox.x + 24, scoreBox.y + 18, 280, 26),
                $"蓝方 · {pvpSession.BlueName}", 16, PvpBlueAccent, true);
            PvpLabel(new Rect(scoreBox.x + 24, scoreBox.y + 48, 280, 28),
                $"剩余 {pvpSession.BlueHp} HP", 20, FormationHudChrome.IvoryText, true);

            PvpLabel(new Rect(scoreBox.xMax - 304, scoreBox.y + 18, 280, 26),
                $"红方 · {pvpSession.RedName}", 16, PvpRedAccent, true, TextAnchor.MiddleRight);
            PvpLabel(new Rect(scoreBox.xMax - 304, scoreBox.y + 48, 280, 28),
                $"剩余 {pvpSession.RedHp} HP", 20, FormationHudChrome.IvoryText, true, TextAnchor.MiddleRight);

            // Final local lineup strip
            var units = pvpSession.LastLocalSnapshot?.Units ?? Array.Empty<FormationPvpUnitSnapshot>();
            PvpLabel(new Rect(box.x + 44, box.y + 232, 300, 24), "你的终局阵容", 15, PvpGoldAccent, true);
            for (int i = 0; i < Math.Min(10, units.Length); i++)
            {
                var u = units[i];
                var slot = new Rect(box.x + 44 + (i % 5) * 136, box.y + 264 + (i / 5) * 62, 128, 54);
                Fill(slot, new Color(0.09f, 0.13f, 0.20f, 0.94f));
                DrawFormationPortrait(new Rect(slot.x + 4, slot.y + 4, 46, 46), u.CardId);
                PvpLabel(new Rect(slot.x + 54, slot.y + 6, 70, 20), u.Name, 11, FormationHudChrome.IvoryText, true);
                PvpLabel(new Rect(slot.x + 54, slot.y + 28, 70, 18), new string('★', u.Star), 11, PvpGoldAccent);
            }

            if (pvpSession.Mode == PvpMatchMode.LocalVsAi &&
                Button(new Rect(box.x + 148, box.yMax - 68, 204, 44), "再来一局（vs AI）", true, true))
            {
                pvpSession.StartLocalVsAi(pvpNickname, BuildCurrentLobbyConfig());
                return;
            }
            if (Button(new Rect(box.xMax - 352, box.yMax - 68, 204, 44), "返回双人大厅"))
                LeavePvpMatchToLobby();
        }

        void DrawPvpDisconnectedModal()
        {
            Fill(BattleRect, new Color(0.02f, 0.03f, 0.07f, 0.82f));
            var box = new Rect(390, 230, 500, 220);
            Fill(box, new Color(0.06f, 0.09f, 0.14f, 0.98f));
            ApprovedUi.Border(box, PvpRedAccent);
            PvpLabel(new Rect(box.x, box.y + 34, box.width, 32), "连接中断", 24, PvpRedAccent, true, TextAnchor.MiddleCenter);
            PvpLabel(new Rect(box.x + 28, box.y + 82, box.width - 56, 44),
                pvpSession.StatusBanner ?? "对手已断开连接，本局已中止。", 14, FormationHudChrome.IvoryText, false, TextAnchor.MiddleCenter);
            if (Button(new Rect(box.x + 150, box.yMax - 62, 200, 42), "返回双人大厅", true, true))
                LeavePvpMatchToLobby();
        }
    }
}
