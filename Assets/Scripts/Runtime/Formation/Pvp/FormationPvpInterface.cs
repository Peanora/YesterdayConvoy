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

        static Texture2D pvpDarkFieldBg;
        static GUIStyle PvpDarkFieldStyle()
        {
            if (pvpDarkFieldBg == null)
            {
                pvpDarkFieldBg = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var c = new Color32(14, 21, 34, 255);
                pvpDarkFieldBg.SetPixels32(new[] { c, c, c, c });
                pvpDarkFieldBg.Apply(false, false);
            }
            var style = new GUIStyle(GUI.skin.textField);
            style.font = ApprovedUi.Font(null);
            style.fontSize = 14;
            style.alignment = TextAnchor.MiddleLeft;
            style.padding = new RectOffset(10, 10, 4, 4);
            style.normal.background = pvpDarkFieldBg;
            style.hover.background = pvpDarkFieldBg;
            style.focused.background = pvpDarkFieldBg;
            style.active.background = pvpDarkFieldBg;
            style.normal.textColor = FormationHudChrome.IvoryText;
            style.hover.textColor = FormationHudChrome.IvoryText;
            style.focused.textColor = FormationHudChrome.WarmGoldLight;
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
        float pvpSettlementElapsed;
        PvpMatchPhase pvpLastObservedPhase = PvpMatchPhase.Idle;
        int pvpLastSettlementRound = -1;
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
            RestorePvpArenaGeometry();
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
            RestorePvpArenaGeometry();
            if (returnToTitle)
                formationStartPage = FormationStartPage.Title;
        }

        internal void LeavePvpMatchToLobby()
        {
            pvpSession?.LeaveMatch();
            pvpScoutPreviewUnits.Clear();
            RestorePvpArenaGeometry();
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
            pvpSettlementElapsed = 0f;
            pvpLastSettlementRound = -1;
            formationStartPage = FormationStartPage.Closed;
            if (!Ready) return;

            Model = new FormationBattleModel(seed, SelectFormationTerrain(Session.Run));
            Session.ApplyTo(Model);
            ResetFormationPreparation($"双人对战 · {pvpSession.CurrentSchedule.Label}");
            RebuildPvpScoutPreview();
            SyncPvpArenaGeometry();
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
            pvpSettlementElapsed = 0f;
            SetMarketVisible(false);
            CloseCampaignPanels();
            CloseFormationTraitDetails();
            CloseFormationInspection();
            RebuildPvpScoutPreview();
            SyncPvpArenaGeometry();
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
            pvpSettlementElapsed = 0f;
            formationHealthGhost.Clear();
            lastSoundAt = -10;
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
            SyncPvpArenaGeometry();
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

            if (Ready) SyncPvpArenaGeometry();

            if (pvpSession.Phase != pvpLastObservedPhase ||
                (pvpSession.Phase is PvpMatchPhase.RoundSummary or PvpMatchPhase.MatchFinished && pvpLastSettlementRound != pvpSession.Round))
            {
                if (pvpSession.Phase == PvpMatchPhase.RoundSummary || pvpSession.Phase == PvpMatchPhase.MatchFinished)
                {
                    pvpSettlementElapsed = 0f;
                    pvpLastSettlementRound = pvpSession.Round;
                    bool won = pvpSession.Phase == PvpMatchPhase.MatchFinished
                        ? pvpSession.MatchWinnerSide == (int)pvpSession.LocalSide
                        : (pvpSession.ActiveBattle?.IsCreepRound == true
                            ? pvpSession.LastSummary?.WinnerSide == (int)PvpSide.Blue
                            : pvpSession.LastSummary?.WinnerSide == (int)pvpSession.LocalSide);
                    PlayFormationUiSound(won ? FormationUiSound.BattleVictory : FormationUiSound.BattleDefeat);
                }
                pvpLastObservedPhase = pvpSession.Phase;
            }

            if (pvpSession.Phase is PvpMatchPhase.RoundSummary or PvpMatchPhase.MatchFinished)
                pvpSettlementElapsed += Mathf.Min(unscaledDt, 0.1f);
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
            if (pvpSession.AiOpponent != null)
                foreach (var piece in pvpSession.AiOpponent.Shop.Bench)
                {
                    var cat = FormationUnitCatalog.Find(piece.Id);
                    if (cat != null && !string.IsNullOrEmpty(cat.ArtId)) yield return cat.ArtId;
                }
        }

        void SyncPvpActors()
        {
            SyncPvpArenaGeometry();
            CollectFormationContactReactions();
            var current = new HashSet<int>();
            if (PvpCombatViewActive && pvpSession.ActiveBattle != null)
            {
                foreach (var u in pvpSession.ActiveBattle.Units)
                {
                    current.Add(u.Id);
                    Present(u, u.IsCreep);
                }
                PresentPvpNativeEffects();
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

        // ===================== OUT-OF-RUN PVP LOBBY (DARK TACTICAL STYLE) =====================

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

            PvpLabel(new Rect(192, 50, 520, 32), "双人对战 · 双阵对决", 24, FormationHudChrome.WarmGoldLight, true);
            PvpLabel(new Rect(192, 82, 760, 20),
                "防线补给战 · 战略战备 · 军械征调 · 独立牌库 · 对称平地对决",
                12, FormationHudChrome.MutedText);

            // Left mode selector tabs
            var tabRects = new[]
            {
                new Rect(56, 134, 240, 74),
                new Rect(56, 220, 240, 74),
                new Rect(56, 306, 240, 74)
            };
            DrawPvpLobbyTab(tabRects[0], PvpLobbyTab.LocalAi, "本机演练", "单机对抗演练编队");
            DrawPvpLobbyTab(tabRects[1], PvpLobbyTab.HostRoom, "创建房间", "局域网 / 房间码直连");
            DrawPvpLobbyTab(tabRects[2], PvpLobbyTab.JoinRoom, "加入房间", "局域网列表或房间码加入");

            // Concise map preview card on bottom left
            var previewCard = new Rect(56, 404, 240, 248);
            Fill(previewCard, new Color(0.05f, 0.08f, 0.13f, 0.92f));
            ApprovedUi.Border(previewCard, new Color(0.28f, 0.36f, 0.48f, 0.65f));
            var boards = (FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board));
            int previewIdx = Mathf.Clamp(pvpSelectedMapIndex, 0, boards.Length - 1);
            string mapTitle = pvpRandomMap ? "随机战场" : FormationBattleMaps.DisplayName(boards[previewIdx]);
            PvpLabel(new Rect(previewCard.x + 14, previewCard.y + 12, previewCard.width - 28, 22), "当前战场", 13, PvpGoldAccent, true);
            var thumbTex = FormationPrint.Asset("board-index");
            var thumbRect = new Rect(previewCard.x + 14, previewCard.y + 42, previewCard.width - 28, 108);
            if (thumbTex != null && Event.current.type == EventType.Repaint)
            {
                var uv = new Rect(previewIdx % 2 * .5f, (4 - previewIdx / 2) * .2f, .5f, .2f);
                GUI.DrawTextureWithTexCoords(thumbRect, thumbTex, uv);
                ApprovedUi.Border(thumbRect, new Color(0.45f, 0.56f, 0.72f, 0.55f));
            }
            PvpLabel(new Rect(previewCard.x + 14, previewCard.y + 162, previewCard.width - 28, 26), mapTitle, 17, FormationHudChrome.IvoryText, true);
            PvpLabel(new Rect(previewCard.x + 14, previewCard.y + 192, previewCard.width - 28, 20), "双阵对决：对称无地形", 12, FormationHudChrome.MutedText);
            PvpLabel(new Rect(previewCard.x + 14, previewCard.y + 214, previewCard.width - 28, 20), "补给战：保留原地形", 12, FormationHudChrome.MutedText);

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

            PvpLabel(new Rect(x, y, 120, 28), "指挥官昵称", 14, FormationHudChrome.IvoryText, true);
            var nickRect = new Rect(x + 116, y, 220, 28);
            pvpNickname = GUI.TextField(nickRect, pvpNickname ?? "指挥官", 16, PvpDarkFieldStyle());
            ApprovedUi.Border(nickRect, new Color(0.36f, 0.48f, 0.64f, 0.65f));

            // Starting HP
            y += 46;
            PvpLabel(new Rect(x, y, 120, 28), "队伍生命", 14, FormationHudChrome.IvoryText, true);
            int[] hps = { 100, 80, 60 };
            for (int i = 0; i < hps.Length; i++)
                if (Button(new Rect(x + 116 + i * 96, y, 86, 30), $"{hps[i]}", editable, pvpStartingHp == hps[i]))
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

        void DrawPvpLocalAiTab(Rect area)
        {
            DrawPvpMatchConfigControls(area, editable: true);

            var status = new Rect(area.x + 24, area.y + 306, area.width - 48, 108);
            Fill(status, new Color(0.04f, 0.07f, 0.11f, 0.9f));
            ApprovedUi.Border(status, new Color(0.32f, 0.45f, 0.58f, 0.5f));
            PvpLabel(new Rect(status.x + 18, status.y + 18, 220, 24), "对手编队", 13, FormationHudChrome.MutedText);
            PvpLabel(new Rect(status.x + 18, status.y + 46, 240, 32), "演练编队 · 独立牌库", 18, PvpBlueAccent, true);
            PvpLabel(new Rect(status.x + 310, status.y + 18, 160, 24), "初始生命", 13, FormationHudChrome.MutedText);
            PvpLabel(new Rect(status.x + 310, status.y + 46, 160, 32), $"{pvpStartingHp}", 20, FormationHudChrome.WarmGoldLight, true);
            PvpLabel(new Rect(status.x + 510, status.y + 18, 180, 24), "备战时限", 13, FormationHudChrome.MutedText);
            PvpLabel(new Rect(status.x + 510, status.y + 46, 180, 32), pvpPrepSeconds > 0 ? $"{pvpPrepSeconds} 秒" : "不限时", 20, FormationHudChrome.IvoryText, true);

            if (Button(new Rect(area.xMax - 240, area.yMax - 68, 216, 46), "开始本机演练  ▶", true, true))
            {
                pvpSession.StartLocalVsAi(pvpNickname, BuildCurrentLobbyConfig());
            }
        }

        void DrawPvpHostTab(Rect area)
        {
            bool hosting = pvpSession.Mode == PvpMatchMode.LanHost && pvpSession.Network != null && pvpSession.Network.IsHosting;
            DrawPvpMatchConfigControls(area, editable: !hosting);

            var box = new Rect(area.x + 24, area.y + 296, area.width - 48, 126);
            Fill(box, new Color(0.04f, 0.07f, 0.11f, 0.92f));
            ApprovedUi.Border(box, hosting ? PvpGoldAccent : new Color(0.32f, 0.45f, 0.58f, 0.5f));

            if (!hosting)
            {
                PvpLabel(new Rect(box.x + 18, box.y + 20, 220, 24), "房主身份", 13, FormationHudChrome.MutedText);
                PvpLabel(new Rect(box.x + 18, box.y + 48, 260, 30), "蓝方房主 · 局域网广播", 17, FormationHudChrome.WarmGoldLight, true);
                PvpLabel(new Rect(box.x + 340, box.y + 20, 180, 24), "监听端口", 13, FormationHudChrome.MutedText);
                PvpLabel(new Rect(box.x + 340, box.y + 48, 180, 30), $"{FormationPvpRules.DefaultPort}", 18, FormationHudChrome.IvoryText, true);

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

                PvpLabel(new Rect(box.x + 16, box.y + 82, 340, 24),
                    $"蓝方：{pvpSession.LocalPlayerName}   ✓ 就绪", 14, PvpBlueAccent, true);
                string guestText = pvpSession.OpponentConnected
                    ? $"红方：{pvpSession.OpponentPlayerName}   {(pvpSession.GuestLobbyReady ? "✓ 已准备" : "已加入")}"
                    : "红方：等待对手加入…";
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

            PvpLabel(new Rect(x, y, 100, 28), "指挥官昵称", 14, FormationHudChrome.IvoryText, true);
            var nickRect = new Rect(x + 106, y, 220, 28);
            pvpNickname = GUI.TextField(nickRect, pvpNickname ?? "挑战者", 16, PvpDarkFieldStyle());
            ApprovedUi.Border(nickRect, new Color(0.36f, 0.48f, 0.64f, 0.65f));

            y += 46;
            PvpLabel(new Rect(x, y, 120, 28), "房间码 / IP", 14, FormationHudChrome.IvoryText, true);
            var joinRect = new Rect(x + 106, y, 360, 30);
            pvpJoinInput = GUI.TextField(joinRect, pvpJoinInput ?? "", 48, PvpDarkFieldStyle());
            ApprovedUi.Border(joinRect, new Color(0.36f, 0.48f, 0.64f, 0.65f));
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
            PvpLabel(new Rect(listBox.x + 14, listBox.y + 10, 400, 24), "局域网房间", 15, PvpBlueAccent, true);

            var rooms = pvpSession.Network?.GetDiscoveredRooms() ?? Array.Empty<DiscoveredLanRoom>();
            if (rooms.Length == 0)
            {
                PvpLabel(new Rect(listBox.x + 14, listBox.y + 52, listBox.width - 28, 30),
                    "暂未发现房间", 13, FormationHudChrome.MutedText);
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
                        $"{r.Beacon.RoomName}  ·  {boardName}  ·  {r.Beacon.StartingHp} 生命  ({r.RemoteIp}:{r.Beacon.Port})",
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
                    $"已加入 {pvpSession.OpponentPlayerName} 的房间 · {mapText} · {pvpSession.Config.StartingHp} 生命",
                    15, FormationHudChrome.IvoryText, true);
                PvpLabel(new Rect(readyBox.x + 16, readyBox.y + 40, 460, 20),
                    "准备就绪后等待房主开始对战", 12, FormationHudChrome.MutedText);
                if (Button(new Rect(readyBox.xMax - 178, readyBox.y + 14, 162, 44),
                    pvpSession.GuestLobbyReady ? "取消准备" : "准备就绪  ✓", true, !pvpSession.GuestLobbyReady))
                {
                    pvpSession.ToggleGuestLobbyReady();
                }
            }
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

        // ===================== IN-MATCH PVP HUD & WORLD LABELS =====================

        void DrawPvpTopHeader()
        {
            if (pvpSession == null) return;
            var bar = new Rect(0, 0, 1280, 58);
            Fill(bar, new Color(0.04f, 0.06f, 0.10f, 0.94f));
            Fill(new Rect(0, 57, 1280, 1), new Color(0.32f, 0.44f, 0.58f, 0.65f));

            if (Button(new Rect(14, 11, 82, 36), "‹ 退出"))
                LeavePvpMatchToLobby();

            bool blueIsLocal = pvpSession.LocalSide == PvpSide.Blue;
            DrawPvpPlayerStrip(new Rect(110, 6, 360, 46), PvpSide.Blue, pvpSession.BlueName, pvpSession.BlueHp,
                blueIsLocal ? Session.Shop.Level : pvpSession.OpponentLevel,
                blueIsLocal ? pvpSession.LocalWinStreak : pvpSession.OpponentWinStreak,
                blueIsLocal ? pvpSession.LocalLossStreak : pvpSession.OpponentLossStreak,
                blueIsLocal ? pvpSession.LocalReady : pvpSession.OpponentReady,
                blueIsLocal);

            var center = new Rect(484, 5, 312, 48);
            Fill(center, new Color(0.08f, 0.11f, 0.17f, 0.96f));
            ApprovedUi.Border(center, pvpSession.ActiveBattle?.OvertimeActive == true ? PvpRedAccent : PvpGoldAccent);

            var sched = pvpSession.CurrentSchedule;
            string kindTag = sched.Kind == PvpRoundKind.Creep ? "防线补给战" : sched.Kind == PvpRoundKind.DraftAndPvp ? "军械征调 · 对决" : "双阵对决";
            string timerText;
            Color timerColor = PvpGoldAccent;
            if (pvpSession.Phase == PvpMatchPhase.Fighting && pvpSession.ActiveBattle != null)
            {
                if (pvpSession.ActiveBattle.OvertimeActive)
                {
                    timerText = $"⚡ 加时 {pvpSession.ActiveBattle.TimeRemaining:0.0}s";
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
                timerText = $"战果结算 ({Mathf.CeilToInt(pvpSession.RoundSummaryRemaining)}s)";
            }
            else
            {
                timerText = pvpSession.HasPrepTimer ? $"备战 {Mathf.CeilToInt(pvpSession.PrepTimeRemaining)}s" : "备战中";
            }

            PvpLabel(new Rect(center.x, center.y + 3, center.width, 20),
                $"阶段 {sched.Label}  ·  {kindTag}", 13, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
            PvpLabel(new Rect(center.x, center.y + 24, center.width, 20),
                timerText, 14, timerColor, true, TextAnchor.MiddleCenter);

            bool redIsLocal = pvpSession.LocalSide == PvpSide.Red;
            DrawPvpPlayerStrip(new Rect(810, 6, 356, 46), PvpSide.Red, pvpSession.RedName, pvpSession.RedHp,
                redIsLocal ? Session.Shop.Level : pvpSession.OpponentLevel,
                redIsLocal ? pvpSession.LocalWinStreak : pvpSession.OpponentWinStreak,
                redIsLocal ? pvpSession.LocalLossStreak : pvpSession.OpponentLossStreak,
                redIsLocal ? pvpSession.LocalReady : pvpSession.OpponentReady,
                redIsLocal);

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
            string streak = winStreak >= 2 ? $"{winStreak}连胜" : lossStreak >= 2 ? $"{lossStreak}连败" : "";
            string readyTag = pvpSession.Phase is PvpMatchPhase.Preparation or PvpMatchPhase.WaitingForOpponent && ready ? "✓就绪" : "";

            PvpLabel(new Rect(rect.x + 12, rect.y + 4, 210, 20), $"{tag}  Lv.{level}  {streak}", 13,
                isLocal ? FormationHudChrome.IvoryText : FormationHudChrome.MutedText, true);
            PvpLabel(new Rect(rect.xMax - 124, rect.y + 4, 112, 20),
                string.IsNullOrEmpty(readyTag) ? $"{hp} / {pvpSession.Config.StartingHp}" : $"{readyTag}  {hp}",
                13, accent, true, TextAnchor.MiddleRight);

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

            formationWorldLabels.Clear();
            for (int i = 0; i < battle.Units.Count; i++)
            {
                var u = battle.Units[i];
                if (!u.Alive || !FormationActorVisibleInView(u)) continue;
                var p = FormationWorldLabelPoint(u);
                if (p.y < labelFrame.yMin + 4 || p.y > labelFrame.yMax - 4) continue;
                formationWorldLabels.Add(new WorldLabelEntry { Actor = u, Anchor = p, Point = p });
            }

            // Anti-overlap vertical spread identical to PvE combat
            if (formationWorldLabels.Count > 1)
            {
                formationWorldLabels.Sort((a, b) => a.Point.y.CompareTo(b.Point.y));
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < formationWorldLabels.Count; i++)
                    {
                        var a = formationWorldLabels[i];
                        for (int j = i + 1; j < formationWorldLabels.Count; j++)
                        {
                            var b = formationWorldLabels[j];
                            if (Mathf.Abs(a.Point.x - b.Point.x) >= 50f) continue;
                            float dy = b.Point.y - a.Point.y;
                            if (dy >= 13f) continue;
                            a.Crowded = true; b.Crowded = true;
                            float push = (13f - dy) * 0.52f;
                            a.Point.y = Mathf.Clamp(a.Point.y - push, labelFrame.yMin + 8f, labelFrame.yMax - 12f);
                            b.Point.y = Mathf.Clamp(b.Point.y + push, labelFrame.yMin + 8f, labelFrame.yMax - 12f);
                            formationWorldLabels[j] = b;
                        }
                        formationWorldLabels[i] = a;
                    }
                }
            }

            for (int i = 0; i < formationWorldLabels.Count; i++)
            {
                var entry = formationWorldLabels[i];
                var u = (FormationPvpUnit)entry.Actor;
                var p = entry.Point;
                const float w = 48f, h = 5f;
                var bar = new Rect(p.x - w * 0.5f, p.y, w, h);
                float hpFrac = Mathf.Clamp01(u.Health / Mathf.Max(1f, u.MaxHealth));
                float ghostFrac = ResolveDelayedHealthGhost(u, null, hpFrac);
                Color teamColor = u.Side == PvpSide.Blue ? PvpBlueAccent : PvpRedAccent;

                Fill(bar, new Color(0.02f, 0.03f, 0.05f, 0.92f));
                if (ghostFrac > hpFrac + 0.004f)
                    Fill(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * ghostFrac, bar.height - 2), new Color(1f, 0.94f, 0.78f, 0.92f));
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

                bool casting = u.LastSkillAt >= 0 && battle.Clock - u.LastSkillAt < 0.65;
                if (!entry.Crowded || casting)
                {
                    string starStr = !u.IsCreep && !u.IsSummon ? new string('★', u.Star) + " " : "";
                    Label(new Rect(p.x - 68, p.y - 17, 136, 16), starStr + u.Name, 11,
                        casting ? new Color(1f, 0.93f, 0.62f) : u.Side == PvpSide.Blue ? new Color(0.84f, 0.96f, 1f) : new Color(1f, 0.84f, 0.84f),
                        TextAnchor.MiddleCenter);
                }
            }

            // Use the EXACT PvE 3-tier outlined parabolic damage & heal popups!
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < battle.Hits.Count; i++)
            {
                var h = battle.Hits[i];
                double age = battle.Clock - h.At;
                if (age < 0 || age > 0.82) continue;
                if (!FormationPointVisibleInView(h.To)) continue;
                if (h.ShowDamageNumber || h.Heal)
                    DrawFormationHealthPopup(h, (float)age, labelFrame, i);
            }
        }

        void DrawPvpCombatHudAndRanking()
        {
            DrawPvpTopHeader();
            var battle = pvpSession?.ActiveBattle;
            if (battle == null) return;

            if (pvpSession.Phase == PvpMatchPhase.Fighting && battle.OvertimeActive)
            {
                var ot = new Rect(420, 66, 440, 28);
                Fill(ot, new Color(0.55f, 0.10f, 0.12f, 0.92f));
                ApprovedUi.Border(ot, PvpGoldAccent);
                PvpLabel(ot, "⚡ 加时激活 · 攻速+150%  伤害+80%  治疗/护盾-66%", 13, FormationHudChrome.WarmGoldLight, true, TextAnchor.MiddleCenter);
            }

            if (pvpSession.Phase == PvpMatchPhase.RoundSummary) return;

            var panel = new Rect(1056, 72, 210, 286);
            Fill(panel, new Color(0.04f, 0.06f, 0.10f, 0.88f));
            ApprovedUi.Border(panel, new Color(0.30f, 0.42f, 0.56f, 0.6f));
            PvpSide shownSide = pvpRankingShowOpponent ? (pvpSession.LocalSide == PvpSide.Blue ? PvpSide.Red : PvpSide.Blue) : pvpSession.LocalSide;
            if (Button(new Rect(panel.x + 8, panel.y + 6, 94, 24), "我方输出", true, !pvpRankingShowOpponent))
                pvpRankingShowOpponent = false;
            if (Button(new Rect(panel.x + 108, panel.y + 6, 94, 24), battle.IsCreepRound ? "守军输出" : "对手输出", true, pvpRankingShowOpponent))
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

        // ===================== PVP OVERLAYS & PVE-GRADE ANIMATED SETTLEMENT =====================

        void DrawPvpOverlays()
        {
            if (!PvpModeActive || pvpSession == null) return;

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
                DrawPvpAnimatedRoundSettlement();
                return;
            }
            if (pvpSession.Phase == PvpMatchPhase.MatchFinished)
            {
                DrawPvpAnimatedMatchFinished();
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
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(box, FormationHudChrome.NavyConsoleBezel("pvp-aug-bezel", 1000, 444, 6f, 18f, 6f, 18f), Color.white);
            Color tierColor = pvpSession.PendingAugmentTier == "彩" ? PvpPurpleAccent
                : pvpSession.PendingAugmentTier == "金" ? PvpGoldAccent : PvpBlueAccent;

            PvpLabel(new Rect(box.x + 28, box.y + 20, 680, 34),
                $"阶段 {pvpSession.CurrentSchedule.Label}  ·  战略战备三选一（{pvpSession.PendingAugmentTier}档）", 22, tierColor, true);

            if (!pvpSession.AugmentRerolled && Button(new Rect(box.xMax - 178, box.y + 22, 150, 36), "免费重抽"))
                pvpSession.RerollAugments();

            for (int i = 0; i < pvpSession.PendingAugments.Count; i++)
            {
                var aug = pvpSession.PendingAugments[i];
                var card = new Rect(box.x + 28 + i * 320, box.y + 88, 304, 326);
                Fill(card, new Color(0.09f, 0.13f, 0.20f, 0.96f));
                ApprovedUi.Border(card, tierColor);
                PvpLabel(new Rect(card.x + 18, card.y + 18, card.width - 36, 22), $"{aug.Tier} · {aug.Category}", 13, tierColor, true);
                PvpLabel(new Rect(card.x + 18, card.y + 46, card.width - 36, 32), aug.Name, 20, FormationHudChrome.IvoryText, true);
                GUI.Label(new Rect(card.x + 18, card.y + 94, card.width - 36, 148), aug.Description, PvpWrapStyle(14));
                if (Button(new Rect(card.x + 24, card.yMax - 58, card.width - 48, 40), "确认战备", true, true))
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
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(box, FormationHudChrome.NavyConsoleBezel("pvp-draft-bezel", 1060, 412, 6f, 18f, 6f, 18f), Color.white);

            PvpLabel(new Rect(box.x + 28, box.y + 20, 720, 32),
                $"阶段 {pvpSession.CurrentSchedule.Label}  ·  军械征调", 22, PvpGoldAccent, true);
            if (pvpSession.DraftLowHpBonus)
                PvpLabel(new Rect(box.x + 28, box.y + 54, 420, 22), "生命落后补给：额外 +2 金币", 13, PvpBlueAccent, true);

            for (int i = 0; i < pvpSession.PendingDraftOptions.Count; i++)
            {
                var opt = pvpSession.PendingDraftOptions[i];
                var card = new Rect(box.x + 28 + i * 254, box.y + 92, 240, 292);
                Fill(card, new Color(0.09f, 0.13f, 0.20f, 0.96f));
                ApprovedUi.Border(card, PvpGoldAccent);
                DrawFormationPortrait(new Rect(card.x + 56, card.y + 16, 128, 128), opt.CardId);
                PvpLabel(new Rect(card.x + 12, card.y + 152, card.width - 24, 24),
                    $"{opt.UnitName}（{opt.Cost}费）", 15, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                PvpLabel(new Rect(card.x + 12, card.y + 182, card.width - 24, 24),
                    opt.ItemName, 13, PvpGoldAccent, true, TextAnchor.MiddleCenter);
                if (Button(new Rect(card.x + 24, card.yMax - 54, card.width - 48, 38), "确认征调", true, true))
                {
                    pvpSession.ChooseDraftOption(i);
                    RefreshCampaignPreparation();
                    return;
                }
            }
        }

        /// <summary>
        /// Animated PvP Round Settlement matching PvE CampaignSettlementPresentation:
        /// dark-gold radial victory aura, glossy sweep sheen, bouncing stamp seal, MVP portrait & share bar,
        /// vitality bar with HP loss delta, count-up gold ledger cards, loot chips, and glossy golden CTA.
        /// </summary>
        void DrawPvpAnimatedRoundSettlement()
        {
            var s = pvpSession.LastSummary;
            var inc = pvpSession.LastIncome;
            if (s == null) return;

            bool isCreep = pvpSession.ActiveBattle?.IsCreepRound == true;
            bool localWon = isCreep ? s.WinnerSide == (int)PvpSide.Blue : s.WinnerSide == (int)pvpSession.LocalSide;
            bool draw = !isCreep && s.WinnerSide < 0;

            float elapsed = pvpSettlementElapsed;
            float appear = SettlementMotion(elapsed, 0.04f, 0.28f);
            float ledgerAlpha = SettlementMotion(elapsed, 0.45f, 0.85f);
            float countProgress = SettlementMotion(elapsed, 0.55f, 1.30f);

            bool hasLoot = !string.IsNullOrEmpty(pvpSession.LastLootText);
            float panelH = hasLoot ? 488f : 438f;
            var r = new Rect(272, Mathf.Round((720f - panelH) * 0.5f) + 12f * (1f - appear), 736f, panelH);

            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(BattleRect, SettlementBackdropVignette(), new Color(1f, 1f, 1f, 0.82f * appear));
                if (localWon)
                {
                    float pulse = 0.82f + 0.18f * Mathf.Sin(elapsed * 2.6f);
                    FormationHudChrome.DrawTinted(new Rect(r.center.x - 420f, r.y - 84f, 840f, 260f),
                        SettlementVictoryAura(), new Color(1f, 1f, 1f, appear * pulse));
                }
                Fill(new Rect(r.x + 5, r.y + 9, r.width, r.height), new Color(0.01f, 0.02f, 0.05f, 0.66f * appear));
                FormationHudChrome.DrawTinted(r,
                    FormationHudChrome.NavyConsoleBezel("pvp-settle-bezel", 736, 488, 6f, 18f, 6f, 18f),
                    new Color(1f, 1f, 1f, appear));
                FormationHudChrome.DrawTinted(new Rect(r.x + 2, r.y + 2, r.width - 4, 96f),
                    SettlementHeaderBanner(localWon), new Color(1f, 1f, 1f, appear));

                // Diagonal metallic sheen sweeping across header
                float sweep = Mathf.Repeat(elapsed * 0.45f, 1.8f);
                if (sweep <= 1f)
                {
                    float sheenX = Mathf.Lerp(r.x - 120f, r.xMax + 40f, sweep);
                    FormationHudChrome.DrawTinted(new Rect(sheenX, r.y + 4, 150f, 88f),
                        SettlementSheenTexture(), new Color(1f, 1f, 1f, 0.72f * appear));
                }
            }

            string kTag = isCreep ? (localWon ? "SUPPLY CLEARED  ·  防线补给战" : "SUPPLY SECURED  ·  防线补给战")
                : localWon ? "ROUND VICTORY  ·  双阵对决"
                : draw ? "ROUND DRAW  ·  双阵对决"
                : "ROUND DEFEAT  ·  双阵对决";
            string headline = isCreep ? (localWon ? "防线清剿 · 作战胜利" : "防线突围 · 战果结算")
                : localWon ? "作战胜利" : draw ? "势均力敌 · 平局" : "本轮失利";

            SettlementText(new Rect(r.x + 28, r.y + 14, 460, 18), kTag, 11,
                localWon ? FormationHudChrome.WarmGold : PvpRedAccent, appear, 700);
            SettlementText(new Rect(r.x + 28, r.y + 34, 460, 44),
                $"阶段 {pvpSession.CurrentSchedule.Label}  ·  {headline}", 26,
                localWon ? FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText, appear, 700);

            // Bouncing stamp seal identical to PvE victory stamp
            if (Event.current.type == EventType.Repaint)
            {
                float stampScale = Mathf.Lerp(1.85f, 1f, SettlementOvershoot(elapsed, 0.12f, 0.44f));
                var stamp = new Rect(r.xMax - 134f, r.y + 26f, 108f, 38f);
                var prevM = GUI.matrix;
                GUIUtility.ScaleAroundPivot(new Vector2(stampScale, stampScale), stamp.center);
                GUIUtility.RotateAroundPivot(-6f, stamp.center);
                Color stampCol = localWon ? (Color)FormationHudChrome.WarmGold : draw ? PvpBlueAccent : PvpRedAccent;
                Fill(stamp, new Color(stampCol.r * 0.16f, stampCol.g * 0.14f, stampCol.b * 0.12f, 0.90f * appear));
                ApprovedUi.Border(stamp, new Color(stampCol.r, stampCol.g, stampCol.b, 0.95f * appear));
                SettlementText(stamp, localWon ? "作战胜利" : draw ? "回合平局" : "回合失利", 15, stampCol, appear, 700, TextAnchor.MiddleCenter);
                GUI.matrix = prevM;
            }

            // Left Card: MVP Portrait + Damage Share
            var battle = pvpSession.ActiveBattle;
            var mvp = battle?.Units.Where(u => u.Side == pvpSession.LocalSide && !u.IsSummon)
                .OrderByDescending(u => u.DamageDone).FirstOrDefault();
            float teamTotal = Mathf.Max(1f, battle != null ? battle.TotalDamageDone(pvpSession.LocalSide) : 1f);
            var mvpCard = new Rect(r.x + 26, r.y + 114, 332, 112);
            Fill(mvpCard, new Color(0.05f, 0.08f, 0.14f, 0.92f * appear));
            ApprovedUi.Border(mvpCard, new Color(0.32f, 0.44f, 0.62f, 0.50f * appear));
            if (mvp != null)
            {
                string cardId = FormationUnitCatalog.Find(mvp.ArtId)?.CardId ?? ("CARD_" + mvp.ArtId);
                DrawFormationPortrait(new Rect(mvpCard.x + 12, mvpCard.y + 12, 88, 88), cardId);
                SettlementText(new Rect(mvpCard.x + 112, mvpCard.y + 12, 208, 16), "本轮 MVP", 11, FormationHudChrome.WarmGold, appear, 700);
                SettlementText(new Rect(mvpCard.x + 112, mvpCard.y + 30, 208, 26), $"{mvp.Name}  {new string('★', mvp.Star)}", 16, FormationHudChrome.IvoryText, appear, 700);
                float share = Mathf.Clamp01(mvp.DamageDone / teamTotal);
                SettlementText(new Rect(mvpCard.x + 112, mvpCard.y + 58, 208, 20),
                    $"输出 {mvp.DamageDone:N0}（{share * 100f:0}%）", 12, PvpBlueAccent, appear, 600);
                var sBar = new Rect(mvpCard.x + 112, mvpCard.y + 84, 204, 8);
                Fill(sBar, new Color(0.02f, 0.03f, 0.06f, 0.95f * appear));
                Fill(new Rect(sBar.x, sBar.y, sBar.width * share, sBar.height), FormationHudChrome.WarmGold);
            }

            // Right Card: Vitality & Battle Delta
            var vitCard = new Rect(r.x + 378, r.y + 114, 332, 112);
            Fill(vitCard, new Color(0.05f, 0.08f, 0.14f, 0.92f * appear));
            ApprovedUi.Border(vitCard, new Color(0.32f, 0.44f, 0.62f, 0.50f * appear));
            int myLoss = pvpSession.LocalSide == PvpSide.Blue ? s.DamageToBlue : s.DamageToRed;
            int foeLoss = pvpSession.LocalSide == PvpSide.Blue ? s.DamageToRed : s.DamageToBlue;
            string vitSub = isCreep ? "补给战免扣队伍生命"
                : localWon ? $"对手 -{foeLoss} 生命（存活 {(pvpSession.LocalSide == PvpSide.Blue ? s.BlueRemaining : s.RedRemaining)}）"
                : draw ? $"双方各 -{myLoss} 生命"
                : $"我方 -{myLoss} 生命（对手存活 {(pvpSession.LocalSide == PvpSide.Blue ? s.RedRemaining : s.BlueRemaining)}）";
            SettlementText(new Rect(vitCard.x + 16, vitCard.y + 12, 180, 18), "队伍生命", 12, SettlementMuted, appear, 600);
            SettlementText(new Rect(vitCard.xMax - 140, vitCard.y + 10, 124, 24),
                $"{pvpSession.LocalHp} / {pvpSession.Config.StartingHp}", 17,
                myLoss > 0 ? PvpRedAccent : SettlementEmerald, appear, 700, TextAnchor.MiddleRight);
            var hpBar = new Rect(vitCard.x + 16, vitCard.y + 42, vitCard.width - 32, 14);
            Fill(hpBar, SettlementTrack);
            float hpFrac = Mathf.Clamp01((float)pvpSession.LocalHp / Mathf.Max(1, pvpSession.Config.StartingHp));
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(new Rect(hpBar.x + 1, hpBar.y + 1, (hpBar.width - 2) * hpFrac, hpBar.height - 2),
                    SettlementVitalityFill(myLoss == 0), new Color(1f, 1f, 1f, appear));
            SettlementText(new Rect(vitCard.x + 16, vitCard.y + 66, vitCard.width - 32, 20), vitSub, 13, FormationHudChrome.IvoryText, appear, 600);
            string streakNote = pvpSession.LocalWinStreak >= 2 ? $"{pvpSession.LocalWinStreak} 连胜中"
                : pvpSession.LocalLossStreak >= 2 ? $"{pvpSession.LocalLossStreak} 连败补偿中"
                : $"用时 {s.DurationSeconds:0.0} 秒";
            SettlementText(new Rect(vitCard.x + 16, vitCard.y + 86, vitCard.width - 32, 18), streakNote, 11, FormationHudChrome.WarmGold, appear);

            // 3 Animated Count-Up Gold Ledger Cards (same cadence as PvE Beat 2)
            if (inc != null && ledgerAlpha > 0.01f)
            {
                float cardY = r.y + 244;
                int shownBase = Mathf.RoundToInt(inc.BaseGold * countProgress);
                int shownInterest = Mathf.RoundToInt(inc.InterestGold * countProgress);
                int shownBonus = Mathf.RoundToInt((inc.StreakGold + inc.WinBonusGold + inc.ExtraLootGold) * countProgress);
                int shownTotal = Mathf.RoundToInt(inc.TotalGold * countProgress);

                DrawPvpGoldCard(new Rect(r.x + 26, cardY, 166, 78), "回合基础", $"+{shownBase}", FormationHudChrome.IvoryText, ledgerAlpha);
                DrawPvpGoldCard(new Rect(r.x + 202, cardY, 166, 78), "利息结余", $"+{shownInterest}", PvpBlueAccent, ledgerAlpha);
                DrawPvpGoldCard(new Rect(r.x + 378, cardY, 166, 78), isCreep ? "战利金币" : "连胜 / 胜场", $"+{shownBonus}", FormationHudChrome.WarmGold, ledgerAlpha);
                DrawPvpGoldCard(new Rect(r.x + 554, cardY, 156, 78), $"实收 · +{inc.Experience}XP", $"+{shownTotal} 金", FormationHudChrome.WarmGoldLight, ledgerAlpha, highlight: true);
            }

            // Loot row on Creep rounds
            if (hasLoot && ledgerAlpha > 0.01f)
            {
                var lootRect = new Rect(r.x + 26, r.y + 338, r.width - 52, 42);
                Fill(lootRect, new Color(0.08f, 0.11f, 0.17f, 0.94f * ledgerAlpha));
                ApprovedUi.Border(lootRect, new Color(FormationHudChrome.WarmGold.r, FormationHudChrome.WarmGold.g, FormationHudChrome.WarmGold.b, 0.72f * ledgerAlpha));
                SettlementText(new Rect(lootRect.x + 16, lootRect.y, lootRect.width - 32, lootRect.height),
                    $"战利补给：{pvpSession.LastLootText}", 14, FormationHudChrome.WarmGoldLight, ledgerAlpha, 700);
            }

            // Glossy Golden CTA Button
            var cta = new Rect(r.xMax - 224, r.yMax - 62, 198, 42);
            if (Button(cta, $"下一回合 ({Mathf.CeilToInt(pvpSession.RoundSummaryRemaining)}s)  ›", true, true))
                pvpSession.AdvanceToNextRound();
        }

        static void DrawPvpGoldCard(Rect rect, string label, string value, Color valueColor, float alpha, bool highlight = false)
        {
            Fill(rect, highlight ? new Color(0.14f, 0.12f, 0.08f, 0.94f * alpha) : new Color(0.05f, 0.08f, 0.14f, 0.92f * alpha));
            ApprovedUi.Border(rect, highlight ? new Color(FormationHudChrome.WarmGold.r, FormationHudChrome.WarmGold.g, FormationHudChrome.WarmGold.b, 0.85f * alpha)
                : new Color(0.30f, 0.40f, 0.56f, 0.45f * alpha));
            SettlementText(new Rect(rect.x + 12, rect.y + 10, rect.width - 24, 18), label, 11, SettlementMuted, alpha, 600);
            SettlementText(new Rect(rect.x + 12, rect.y + 34, rect.width - 24, 34), value, 22, valueColor, alpha, 700);
        }

        void DrawPvpAnimatedMatchFinished()
        {
            float elapsed = pvpSettlementElapsed;
            float appear = SettlementMotion(elapsed, 0.04f, 0.35f);
            bool localWon = pvpSession.MatchWinnerSide == (int)pvpSession.LocalSide;

            var box = new Rect(220, 96, 840, 528);
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(BattleRect, SettlementBackdropVignette(), new Color(1f, 1f, 1f, 0.88f * appear));
                if (localWon)
                    FormationHudChrome.DrawTinted(new Rect(box.center.x - 460, box.y - 80, 920, 280),
                        SettlementVictoryAura(), new Color(1f, 1f, 1f, appear * (0.85f + 0.15f * Mathf.Sin(elapsed * 2.4f))));
                FormationHudChrome.DrawTinted(box, FormationHudChrome.NavyConsoleBezel("pvp-finish-bezel", 840, 528, 6f, 20f, 6f, 20f), new Color(1f, 1f, 1f, appear));
                FormationHudChrome.DrawTinted(new Rect(box.x + 2, box.y + 2, box.width - 4, 110), SettlementHeaderBanner(localWon), new Color(1f, 1f, 1f, appear));
            }

            Color accent = localWon ? (Color)FormationHudChrome.WarmGoldLight : PvpRedAccent;
            SettlementText(new Rect(box.x, box.y + 16, box.width, 20),
                localWon ? "DUEL COMPLETE  ·  双人对战终局" : "DUEL DEFEAT  ·  双人对战终局",
                12, accent, appear, 700, TextAnchor.MiddleCenter);
            SettlementText(new Rect(box.x, box.y + 40, box.width, 46),
                localWon ? "对决全胜" : "惜败退场", 34, accent, appear, 700, TextAnchor.MiddleCenter);
            SettlementText(new Rect(box.x, box.y + 86, box.width, 22),
                $"阶段 {pvpSession.CurrentSchedule.Label}（共 {pvpSession.Round} 回合）  ·  胜 {pvpSession.LocalWins} / 负 {pvpSession.LocalLosses}",
                13, FormationHudChrome.IvoryText, appear, 600, TextAnchor.MiddleCenter);

            var scoreBox = new Rect(box.x + 36, box.y + 132, box.width - 72, 92);
            Fill(scoreBox, new Color(0.05f, 0.08f, 0.13f, 0.94f * appear));
            ApprovedUi.Border(scoreBox, new Color(0.32f, 0.44f, 0.62f, 0.55f * appear));
            SettlementText(new Rect(scoreBox.x + 24, scoreBox.y + 16, 300, 24), $"蓝方 · {pvpSession.BlueName}", 16, PvpBlueAccent, appear, 700);
            SettlementText(new Rect(scoreBox.x + 24, scoreBox.y + 46, 300, 30), $"剩余 {pvpSession.BlueHp} 生命", 20, FormationHudChrome.IvoryText, appear, 700);
            SettlementText(new Rect(scoreBox.xMax - 324, scoreBox.y + 16, 300, 24), $"红方 · {pvpSession.RedName}", 16, PvpRedAccent, appear, 700, TextAnchor.MiddleRight);
            SettlementText(new Rect(scoreBox.xMax - 324, scoreBox.y + 46, 300, 30), $"剩余 {pvpSession.RedHp} 生命", 20, FormationHudChrome.IvoryText, appear, 700, TextAnchor.MiddleRight);

            var units = pvpSession.LastLocalSnapshot?.Units ?? Array.Empty<FormationPvpUnitSnapshot>();
            SettlementText(new Rect(box.x + 36, box.y + 244, 300, 24), "终局上阵阵容", 15, FormationHudChrome.WarmGold, appear, 700);
            for (int i = 0; i < Math.Min(10, units.Length); i++)
            {
                var u = units[i];
                var slot = new Rect(box.x + 36 + (i % 5) * 155, box.y + 278 + (i / 5) * 74, 146, 64);
                Fill(slot, new Color(0.08f, 0.12f, 0.19f, 0.94f * appear));
                ApprovedUi.Border(slot, new Color(0.30f, 0.40f, 0.56f, 0.5f * appear));
                DrawFormationPortrait(new Rect(slot.x + 6, slot.y + 6, 52, 52), u.CardId);
                SettlementText(new Rect(slot.x + 64, slot.y + 10, 78, 22), u.Name, 12, FormationHudChrome.IvoryText, appear, 700);
                SettlementText(new Rect(slot.x + 64, slot.y + 34, 78, 20), new string('★', u.Star), 12, FormationHudChrome.WarmGold, appear, 700);
            }

            if (pvpSession.Mode == PvpMatchMode.LocalVsAi &&
                Button(new Rect(box.x + 188, box.yMax - 68, 210, 44), "再来一局  ›", true, true))
            {
                pvpSession.StartLocalVsAi(pvpNickname, BuildCurrentLobbyConfig());
                return;
            }
            if (Button(new Rect(box.xMax - 398, box.yMax - 68, 210, 44), "返回双人大厅"))
                LeavePvpMatchToLobby();
        }

        void DrawPvpDisconnectedModal()
        {
            Fill(BattleRect, new Color(0.02f, 0.03f, 0.07f, 0.82f));
            var box = new Rect(390, 230, 500, 220);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(box, FormationHudChrome.NavyConsoleBezel("pvp-disc-bezel", 500, 220, 6f, 16f, 6f, 16f), Color.white);
            PvpLabel(new Rect(box.x, box.y + 34, box.width, 32), "连接中断", 24, PvpRedAccent, true, TextAnchor.MiddleCenter);
            PvpLabel(new Rect(box.x + 28, box.y + 82, box.width - 56, 44),
                pvpSession.StatusBanner ?? "对手已断开连接，本局已中止。", 14, FormationHudChrome.IvoryText, false, TextAnchor.MiddleCenter);
            if (Button(new Rect(box.x + 150, box.yMax - 62, 200, 42), "返回双人大厅", true, true))
                LeavePvpMatchToLobby();
        }
    }
}
