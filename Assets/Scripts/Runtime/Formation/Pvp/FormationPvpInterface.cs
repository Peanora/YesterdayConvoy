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

        static Texture2D pvpPrintFieldBg;
        static GUIStyle PvpPrintFieldStyle()
        {
            if (pvpPrintFieldBg == null)
            {
                pvpPrintFieldBg = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                var c = new Color32(248, 243, 232, 255);
                pvpPrintFieldBg.SetPixels32(new[] { c, c, c, c });
                pvpPrintFieldBg.Apply(false, false);
            }
            var style = new GUIStyle(GUI.skin.textField);
            style.font = ApprovedUi.Font(null);
            style.fontSize = 15;
            style.alignment = TextAnchor.MiddleLeft;
            style.padding = new RectOffset(10, 10, 4, 4);
            style.normal.background = pvpPrintFieldBg;
            style.hover.background = pvpPrintFieldBg;
            style.focused.background = pvpPrintFieldBg;
            style.active.background = pvpPrintFieldBg;
            style.normal.textColor = FormationPrint.Ink;
            style.hover.textColor = FormationPrint.Ink;
            style.focused.textColor = FormationPrint.Ink;
            return style;
        }

        enum PvpLobbyTab { LocalAi, HostRoom, JoinRoom }

        FormationPvpMatchSession pvpSession;
        FormationShopSession suspendedSoloSession;
        FormationBattleModel suspendedSoloModel;
        PvpLobbyTab pvpLobbyTab = PvpLobbyTab.LocalAi;
        string pvpNickname = "指挥官";
        string pvpJoinInput = "";
        int pvpSelectedMapIndex = 0;
        bool pvpRandomMap = false;
        int pvpStartingHp = FormationPvpRules.DefaultStartingHp;
        int pvpPrepSeconds = FormationPvpRules.DefaultPrepSeconds;
        bool pvpRankingShowOpponent, pvpRankExpanded, pvpReviewOpen;
        FormationPvpBattleModel pvpRankBattle;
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

        /// <summary>
        /// When the local player is Red (LAN guest) in a PvP duel round, mirror world X across the
        /// board center at the presentation layer so the local player ALWAYS fights from the left
        /// while the underlying deterministic simulation stays bit-for-bit identical with the host.
        /// </summary>
        internal bool PvpMirrorDisplayX => PvpCombatViewActive && pvpSession != null &&
            pvpSession.LocalSide == PvpSide.Red && pvpSession.ActiveBattle != null &&
            !pvpSession.ActiveBattle.IsCreepRound;

        internal Vector2 DisplayBoardCell(Vector2 cell) =>
            PvpMirrorDisplayX ? new Vector2((FormationBattleModel.Width - 1) - cell.x, cell.y) : cell;

        internal Vector2 DisplayBoardDelta(Vector2 delta) =>
            PvpMirrorDisplayX ? new Vector2(-delta.x, delta.y) : delta;

        internal bool IsPvpFriendlyUnit(FormationPvpUnit unit)
        {
            if (unit == null) return false;
            if (pvpSession?.ActiveBattle?.IsCreepRound == true) return unit.Side == PvpSide.Blue;
            return pvpSession != null && unit.Side == pvpSession.LocalSide;
        }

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
            CancelFormationBattleOpening();
            EndFormationBoardUnfold();
            pvpSession?.LeaveMatch();
            pvpScoutPreviewUnits.Clear();
            RestorePvpArenaGeometry();
            OpenFormationPvpLobby();
            if (Campaign?.IsPvpMode != true) return;
            Session = suspendedSoloSession;
            Model = suspendedSoloModel;
            suspendedSoloSession = null;
            suspendedSoloModel = null;
            if (Session != null && Model != null)
            {
                seed = Session.Seed;
                SelectFormationTerrain(Session.Run);
                SetMarketVisible(false);
                approvedShop?.ResetShopPresentation();
                approvedShop?.SyncShopBenchModels();
                EnsureFormationArt();
                SyncActors();
                SetFormationView(CombatViewActive);
            }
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
            // A rematch must not replace the suspended solo game with a PvP round.
            if (Campaign?.IsPvpMode != true)
            {
                suspendedSoloSession = Session;
                suspendedSoloModel = Model;
            }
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
            CancelFormationBattleOpening();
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
            if (pvpSession.Round == 1 && Campaign?.OpeningRewardsPending == true)
                BeginFormationBoardUnfold();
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
            BeginPvpBattleOpening();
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
            if (!pvpSession.LocalReady && OverflowCount > 0)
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
                notice = pvpSession.StatusBanner;
                PlayFormationUiSound(FormationUiSound.Click);
            }
            return ok;
        }

        void TickPvpSession(float unscaledDt)
        {
            if (pvpSession == null) return;
            float effectiveDt = PvpModeActive && (!Ready || FormationBoardUnfoldActive) ? 0f : unscaledDt;
            pvpSession.Tick(effectiveDt, Model, holdBattleSimulation: FormationBattleOpeningActive);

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
                PresentFormationNativeEffects();
            }
            else
            {
                HideFormationCombatEffects();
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

        // ===================== OUT-OF-RUN PVP LOBBY (WARM PAPER PRINT STYLE) =====================

        void DrawFormationPvpLobby()
        {
            pvpSession ??= new FormationPvpMatchSession();
            BindPvpSessionEvents();

            FormationPrint.Page();

            if (FormationPrint.Action(new Rect(68, 9, 105, 36), "‹ 返回标题", 14, FormationPrint.Blue))
            {
                CloseFormationPvpLobby(returnToTitle: true);
                return;
            }

            DrawPvpPrintTab(new Rect(832, 9, 105, 36), PvpLobbyTab.LocalAi, "本机演练");
            DrawPvpPrintTab(new Rect(956, 9, 105, 36), PvpLobbyTab.HostRoom, "创建房间");
            DrawPvpPrintTab(new Rect(1080, 9, 115, 36), PvpLobbyTab.JoinRoom, "加入房间");

            FormationPrint.Text(new Rect(68, 54, 420, 64), "双人对战", 51, FormationPrint.Ink, true);
            FormationPrint.RuleLine(68, 126, 1144, 2f);

            switch (pvpLobbyTab)
            {
                case PvpLobbyTab.LocalAi:
                    DrawPvpPrintConfigColumn(new Rect(68, 144, 710, 514), editable: true);
                    DrawPvpPrintLocalAiLaunch(new Rect(816, 144, 396, 514));
                    break;
                case PvpLobbyTab.HostRoom:
                    bool hosting = pvpSession.Mode == PvpMatchMode.LanHost && pvpSession.Network != null && pvpSession.Network.IsHosting;
                    DrawPvpPrintConfigColumn(new Rect(68, 144, 710, 514), editable: !hosting);
                    DrawPvpPrintHostColumn(new Rect(816, 144, 396, 514), hosting);
                    break;
                case PvpLobbyTab.JoinRoom:
                    DrawPvpPrintJoinPage(new Rect(68, 144, 1144, 514));
                    break;
            }

            FormationPrint.Text(new Rect(68, 676, 260, 26), "昨日圆车", 12, FormationPrint.Muted);
            FormationPrint.Text(new Rect(860, 676, 352, 26), "局域网直连 · 独立牌库", 12, FormationPrint.Muted, align: TextAnchor.MiddleRight);
        }

        void DrawPvpPrintTab(Rect rect, PvpLobbyTab tab, string label)
        {
            bool active = pvpLobbyTab == tab;
            if (FormationPrint.Action(rect, label, 15, active ? FormationPrint.Red : FormationPrint.Blue, align: TextAnchor.MiddleCenter))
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
            if (active && Event.current.type == EventType.Repaint)
                DrawDecisionLine(new Vector2(rect.x + 10, rect.yMax - 3), new Vector2(rect.xMax - 10, rect.yMax - 4), FormationPrint.Red, 2f);
        }

        void DrawPvpPrintConfigColumn(Rect area, bool editable)
        {
            float x = area.x, y = area.y;
            bool prev = GUI.enabled;
            GUI.enabled = prev && editable;

            FormationPrint.Text(new Rect(x, y, 110, 32), "指挥官", 16, FormationPrint.Muted, true);
            var nameRect = new Rect(x + 120, y, 250, 32);
            Fill(nameRect, new Color(0.97f, 0.95f, 0.91f, 0.96f));
            ApprovedUi.Border(nameRect, FormationPrint.Rule);
            pvpNickname = GUI.TextField(nameRect, pvpNickname ?? "指挥官", 16, PvpPrintFieldStyle());

            y += 50;
            FormationPrint.Text(new Rect(x, y, 110, 32), "队伍生命", 16, FormationPrint.Muted, true);
            int[] hps = { 100, 80, 60 };
            for (int i = 0; i < hps.Length; i++)
                DrawPvpPrintOption(new Rect(x + 120 + i * 96, y, 82, 32), $"{hps[i]}", pvpStartingHp == hps[i], () => pvpStartingHp = hps[i]);

            y += 48;
            FormationPrint.Text(new Rect(x, y, 110, 32), "备战时限", 16, FormationPrint.Muted, true);
            int[] timers = { 45, 60, 0 };
            string[] tLabels = { "45 秒", "60 秒", "不限时" };
            for (int i = 0; i < timers.Length; i++)
                DrawPvpPrintOption(new Rect(x + 120 + i * 96, y, 82, 32), tLabels[i], pvpPrepSeconds == timers[i], () => pvpPrepSeconds = timers[i]);

            y += 52;
            FormationPrint.RuleLine(x, y - 8, area.width);
            FormationPrint.Text(new Rect(x, y + 4, 110, 30), "对决战场", 16, FormationPrint.Muted, true);
            DrawPvpPrintOption(new Rect(x + 120, y + 4, 96, 30), "随机地图", pvpRandomMap, () => pvpRandomMap = true);

            var boards = (FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board));
            for (int i = 0; i < boards.Length; i++)
            {
                int col = i % 5;
                int row = i / 5;
                var r = new Rect(x + col * 142, y + 42 + row * 38, 134, 32);
                bool sel = !pvpRandomMap && pvpSelectedMapIndex == i;
                int captured = i;
                DrawPvpPrintOption(r, FormationBattleMaps.DisplayName(boards[i]), sel, () => { pvpRandomMap = false; pvpSelectedMapIndex = captured; });
            }

            // Crisp full-board 2.4:1 map panorama from rebuilt 1920x2000 board-index atlas
            var thumbTex = FormationPrint.Asset("board-index");
            if (thumbTex != null)
            {
                var previewRect = new Rect(x, y + 132, 456, 190);
                int idx = Mathf.Clamp(pvpSelectedMapIndex, 0, 9);
                var uv = new Rect(idx % 2 * .5f, (4 - idx / 2) * .2f, .5f, .2f);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(new Rect(previewRect.x + 2, previewRect.y + 3, previewRect.width, previewRect.height), new Color(0.16f, 0.14f, 0.11f, 0.18f));
                    GUI.DrawTextureWithTexCoords(previewRect, thumbTex, uv);
                    ApprovedUi.Border(previewRect, FormationPrint.Rule, 1.5f);
                }
                string mapName = pvpRandomMap ? "随机抽取" : FormationBattleMaps.DisplayName(boards[idx]);
                FormationPrint.Text(new Rect(previewRect.xMax + 20, previewRect.y + 18, 230, 34), mapName, 24, FormationPrint.Ink, true);
                FormationPrint.RuleLine(previewRect.xMax + 20, previewRect.y + 60, 210);
                FormationPrint.Text(new Rect(previewRect.xMax + 20, previewRect.y + 72, 230, 24), "双阵对决 · 对称平地", 13, FormationPrint.Muted);
                FormationPrint.Text(new Rect(previewRect.xMax + 20, previewRect.y + 98, 230, 24), "防线补给 · 保留原地形", 13, FormationPrint.Muted);
            }

            GUI.enabled = prev;
        }

        void DrawPvpPrintOption(Rect rect, string label, bool selected, Action onSelect)
        {
            if (FormationPrint.Action(rect, label, 15, selected ? FormationPrint.Red : FormationPrint.Ink, align: TextAnchor.MiddleLeft))
                onSelect?.Invoke();
            if (selected && Event.current.type == EventType.Repaint)
                DrawDecisionLine(new Vector2(rect.x, rect.yMax - 2), new Vector2(rect.x + Mathf.Min(rect.width - 8, label.Length * 16 + 8), rect.yMax - 3), FormationPrint.Red, 2f);
        }

        void DrawPvpPrintLocalAiLaunch(Rect area)
        {
            FormationPrint.RuleLine(area.x - 20, area.y, 1, area.height);
            float x = area.x + 12, y = area.y;

            FormationPrint.Text(new Rect(x, y, 360, 38), "本机演练", 28, FormationPrint.Ink, true);
            FormationPrint.RuleLine(x, y + 48, area.width - 20);

            DrawPvpPrintReading(x, y + 72, "对手", "演练编队");
            DrawPvpPrintReading(x, y + 148, "初始生命", $"{pvpStartingHp}");
            DrawPvpPrintReading(x, y + 224, "备战时限", pvpPrepSeconds > 0 ? $"{pvpPrepSeconds} 秒" : "不限时");

            if (FormationPrint.Action(new Rect(x, area.yMax - 76, 260, 56), "开始演练  ›", 30, FormationPrint.Red))
                pvpSession.StartLocalVsAi(pvpNickname, BuildCurrentLobbyConfig());
        }

        void DrawPvpPrintHostColumn(Rect area, bool hosting)
        {
            FormationPrint.RuleLine(area.x - 20, area.y, 1, area.height);
            float x = area.x + 12, y = area.y;

            FormationPrint.Text(new Rect(x, y, 360, 38), hosting ? "房间已就绪" : "创建房间", 28, FormationPrint.Ink, true);
            FormationPrint.RuleLine(x, y + 48, area.width - 20);

            if (!hosting)
            {
                DrawPvpPrintReading(x, y + 72, "身份", "蓝方房主");
                DrawPvpPrintReading(x, y + 148, "端口", $"{FormationPvpRules.DefaultPort}");
                if (FormationPrint.Action(new Rect(x, area.yMax - 76, 260, 56), "创建房间  ›", 30, FormationPrint.Red))
                    pvpSession.HostLanRoom(pvpNickname, BuildCurrentLobbyConfig());
            }
            else
            {
                string code = pvpSession.Network.RoomCode;
                string addr = $"{pvpSession.Network.LocalLanIp}:{pvpSession.Network.ListenPort}";
                DrawPvpPrintReading(x, y + 66, "房间码", code);
                FormationPrint.Text(new Rect(x, y + 126, 360, 22), addr, 13, FormationPrint.Muted);
                if (FormationPrint.Action(new Rect(x, y + 154, 130, 32), "复制房间码", 15, FormationPrint.Blue))
                {
                    GUIUtility.systemCopyBuffer = code;
                    notice = "已复制房间码";
                }
                if (pvpSession.Network.CandidateLanIps != null && pvpSession.Network.CandidateLanIps.Length > 1 &&
                    FormationPrint.Action(new Rect(x + 152, y + 154, 140, 32), "切换网卡 IP", 14, FormationPrint.Muted))
                {
                    pvpSession.Network.CycleLocalLanIp();
                }

                FormationPrint.RuleLine(x, y + 206, area.width - 20);
                FormationPrint.Text(new Rect(x, y + 226, 360, 26), $"蓝方　{pvpSession.LocalPlayerName}　·　就绪", 16, FormationPrint.Blue, true);
                FormationPrint.Text(new Rect(x, y + 266, 360, 26),
                    pvpSession.OpponentConnected
                        ? $"红方　{pvpSession.OpponentPlayerName}　·　{(pvpSession.GuestLobbyReady ? "已准备" : "已加入")}"
                        : "红方　等待对手加入…",
                    16, pvpSession.OpponentConnected ? FormationPrint.Red : FormationPrint.Muted, true);

                if (FormationPrint.Action(new Rect(x, area.yMax - 122, 140, 36), "关闭房间", 15, FormationPrint.Muted))
                    pvpSession.LeaveMatch();

                bool canStart = pvpSession.OpponentConnected;
                if (FormationPrint.Action(new Rect(x, area.yMax - 68, 280, 52),
                    canStart ? "开始对战  ›" : "等待加入…", 28, canStart ? FormationPrint.Red : FormationPrint.Muted))
                {
                    if (canStart) pvpSession.HostStartLanMatch();
                }
            }
        }

        void DrawPvpPrintJoinPage(Rect area)
        {
            pvpSession.EnsureNetwork();
            pvpSession.Network.StartLanDiscovery();

            float x = area.x, y = area.y;
            bool connected = pvpSession.Mode == PvpMatchMode.LanClient && pvpSession.OpponentConnected;
            bool connecting = pvpSession.IsAwaitingHandshake || (pvpSession.Network != null && pvpSession.Network.IsConnecting);

            FormationPrint.Text(new Rect(x, y, 100, 32), "指挥官", 16, FormationPrint.Muted, true);
            var nameRect = new Rect(x + 112, y, 220, 32);
            Fill(nameRect, new Color(0.97f, 0.95f, 0.91f, 0.96f));
            ApprovedUi.Border(nameRect, FormationPrint.Rule);
            pvpNickname = GUI.TextField(nameRect, pvpNickname ?? "挑战者", 16, PvpPrintFieldStyle());

            FormationPrint.Text(new Rect(x + 380, y, 120, 32), "房间码 / 地址", 16, FormationPrint.Muted, true);
            var joinRect = new Rect(x + 506, y, 360, 32);
            Fill(joinRect, new Color(0.97f, 0.95f, 0.91f, 0.96f));
            ApprovedUi.Border(joinRect, FormationPrint.Rule);
            pvpJoinInput = GUI.TextField(joinRect, pvpJoinInput ?? "", 48, PvpPrintFieldStyle());

            if (!connected && FormationPrint.Action(new Rect(x + 888, y, 120, 34), connecting ? "连接中…" : "连接房间 ›", 18, FormationPrint.Red))
            {
                if (!connecting) pvpSession.JoinLanRoom(pvpNickname, pvpJoinInput);
            }
            if (connected && FormationPrint.Action(new Rect(x + 888, y, 120, 34), "断开连接", 16, FormationPrint.Muted))
                pvpSession.LeaveMatch();

            if (!string.IsNullOrEmpty(pvpSession.StatusBanner))
            {
                bool isErr = pvpSession.StatusBanner.Contains("失败") || pvpSession.StatusBanner.Contains("超时") ||
                             pvpSession.StatusBanner.Contains("未收到") || pvpSession.StatusBanner.Contains("重置") ||
                             pvpSession.StatusBanner.Contains("无法") || pvpSession.StatusBanner.Contains("无效");
                FormationPrint.Text(new Rect(x, y + 42, area.width - 20, 36), pvpSession.StatusBanner, 13,
                    isErr ? FormationPrint.Red : FormationPrint.Blue, false, TextAnchor.MiddleLeft, wrap: true);
            }

            FormationPrint.RuleLine(x, y + 86, area.width);
            FormationPrint.Text(new Rect(x, y + 104, 300, 30), "局域网房间", 20, FormationPrint.Ink, true);

            var rooms = pvpSession.Network?.GetDiscoveredRooms() ?? Array.Empty<DiscoveredLanRoom>();
            if (rooms.Length == 0)
            {
                FormationPrint.Text(new Rect(x, y + 150, 600, 26), "暂无可发现房间", 14, FormationPrint.Muted);
            }
            else
            {
                for (int i = 0; i < Math.Min(5, rooms.Length); i++)
                {
                    var r = rooms[i];
                    float ry = y + 146 + i * 48;
                    string boardName = FormationBattleMaps.DisplayName((FormationBattleMaps.Board)Mathf.Clamp(r.Beacon.MapBoard, 0, 9));
                    FormationPrint.Text(new Rect(x, ry, 620, 32),
                        $"{r.Beacon.RoomName}　·　{boardName}　·　{r.Beacon.StartingHp} 生命　({r.RemoteIp}:{r.Beacon.Port})",
                        15, FormationPrint.Ink, true);
                    if (!connected && !connecting && FormationPrint.Action(new Rect(x + 660, ry, 100, 32), "加入 ›", 16, FormationPrint.Red))
                    {
                        pvpJoinInput = $"{r.RemoteIp}:{r.Beacon.Port}";
                        pvpSession.JoinLanRoom(pvpNickname, pvpJoinInput);
                    }
                    FormationPrint.RuleLine(x, ry + 38, 780);
                }
            }

            if (connected)
            {
                FormationPrint.RuleLine(x, area.yMax - 110, area.width);
                string mapText = pvpSession.Config.RandomMap ? "随机地图"
                    : FormationBattleMaps.DisplayName((FormationBattleMaps.Board)Mathf.Clamp(pvpSession.Config.MapBoard, 0, 9));
                FormationPrint.Text(new Rect(x, area.yMax - 86, 620, 30),
                    $"{pvpSession.OpponentPlayerName}　·　{mapText}　·　{pvpSession.Config.StartingHp} 生命", 18, FormationPrint.Ink, true);
                if (FormationPrint.Action(new Rect(area.xMax - 220, area.yMax - 90, 220, 44),
                    pvpSession.GuestLobbyReady ? "取消准备" : "准备就绪  ✓", 24,
                    pvpSession.GuestLobbyReady ? FormationPrint.Muted : FormationPrint.Red, align: TextAnchor.MiddleRight))
                {
                    pvpSession.ToggleGuestLobbyReady();
                }
            }
        }

        static void DrawPvpPrintReading(float x, float y, string label, string value)
        {
            FormationPrint.Text(new Rect(x, y, 220, 22), label, 13, FormationPrint.Muted);
            FormationPrint.Text(new Rect(x, y + 22, 360, 34), value, 24, FormationPrint.Ink, true);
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
            {
                LeavePvpMatchToLobby();
                GUIUtility.ExitGUI();
            }

            // Always render the local player on the LEFT and the opponent on the RIGHT.
            DrawPvpPlayerStrip(new Rect(110, 6, 360, 46), PvpSide.Blue, pvpSession.LocalPlayerName, pvpSession.LocalHp,
                Session.Shop.Level, pvpSession.LocalWinStreak, pvpSession.LocalLossStreak, pvpSession.LocalReady, isLocal: true);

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
                    PvpSide localBattleSide = pvpSession.ActiveBattle.IsCreepRound ? PvpSide.Blue : pvpSession.LocalSide;
                    PvpSide foeBattleSide = localBattleSide == PvpSide.Blue ? PvpSide.Red : PvpSide.Blue;
                    timerText = $"战斗 {pvpSession.ActiveBattle.Clock:0.0}s · {pvpSession.ActiveBattle.LivingCombatantCount(localBattleSide)} vs {pvpSession.ActiveBattle.LivingCombatantCount(foeBattleSide)}";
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

            DrawPvpPlayerStrip(new Rect(810, 6, 356, 46), PvpSide.Red, pvpSession.OpponentPlayerName, pvpSession.OpponentHp,
                pvpSession.OpponentLevel, pvpSession.OpponentWinStreak, pvpSession.OpponentLossStreak, pvpSession.OpponentReady, isLocal: false);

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

            visibleNameAreas.Clear();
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
                bool friendly = IsPvpFriendlyUnit(u);
                Color teamColor = friendly ? PvpBlueAccent : PvpRedAccent;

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
                bool hovered = new Rect(p.x - 25, p.y - 10, 50, 62).Contains(Event.current.mousePosition);
                if (hovered || casting || !entry.Crowded && (battle.Paused || battle.IsCarry(u)))
                {
                    string starStr = !u.IsCreep && !u.IsSummon ? new string('★', u.Star) + " " : "";
                    var nameArea = new Rect(p.x - 68, p.y - 17, 136, 16);
                    visibleNameAreas.Add(nameArea);
                    Label(nameArea, starStr + u.Name, 11,
                        casting ? new Color(1f, 0.93f, 0.62f) : friendly ? new Color(0.84f, 0.96f, 1f) : new Color(1f, 0.84f, 0.84f),
                        TextAnchor.MiddleCenter);
                }
            }

            if (Event.current.type == EventType.Repaint) DrawBattlePopups(labelFrame);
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

            if (pvpRankBattle != battle)
            {
                pvpRankBattle = battle;
                pvpReviewOpen = pvpRankExpanded = pvpRankingShowOpponent = false;
            }
            PvpSide localBattleSide = battle.IsCreepRound ? PvpSide.Blue : pvpSession.LocalSide;
            var panel = new Rect(1056, 72, 210, 36);
            Fill(panel, new Color(0.04f, 0.06f, 0.10f, 0.88f));
            if (Button(new Rect(panel.x + 8, panel.y + 6, 94, 24), "我方输出", true, !pvpRankingShowOpponent))
                pvpRankingShowOpponent = false;
            if (Button(new Rect(panel.x + 108, panel.y + 6, 94, 24), battle.IsCreepRound ? "守军输出" : "对手输出", true, pvpRankingShowOpponent))
                pvpRankingShowOpponent = true;

            var shownSide = pvpRankingShowOpponent ? (localBattleSide == PvpSide.Blue ? PvpSide.Red : PvpSide.Blue) : localBattleSide;
            var ranked = battle.Units.Where(u => u.Side == shownSide && !u.IsSummon)
                .OrderByDescending(u => u.DamageDone).ThenBy(u => u.Id).ToArray();
            float total = Mathf.Max(1, battle.TotalDamageDone(shownSide));
            int rows = pvpRankExpanded ? ranked.Length : Math.Min(3, ranked.Length);
            float step = Mathf.Min(34, 530f / Mathf.Max(1, rows));
            Fill(new Rect(panel.x, panel.yMax, panel.width, rows * step + 6 + (ranked.Length > 3 ? 28 : 0)),
                new Color(.04f, .06f, .10f, .88f));
            if (ranked.Length > 3 && Button(new Rect(panel.x + 8, panel.yMax + rows * step, 194, 24),
                pvpRankExpanded ? "收起" : $"展开全部 · {ranked.Length}人", true, false))
                pvpRankExpanded = !pvpRankExpanded;
            Color barCol = !pvpRankingShowOpponent ? PvpBlueAccent : PvpRedAccent;
            for (int i = 0; i < rows; i++)
            {
                var u = ranked[i];
                var row = new Rect(panel.x + 10, panel.y + 38 + i * step, panel.width - 20, 28);
                PvpLabel(new Rect(row.x, row.y, 126, 16), $"{u.Name}", 11, FormationHudChrome.IvoryText, true);
                PvpLabel(new Rect(row.xMax - 64, row.y, 64, 16), $"{u.DamageDone:N0}", 11, PvpGoldAccent, true, TextAnchor.MiddleRight);
                var bar = new Rect(row.x, row.y + 18, row.width, 6);
                Fill(bar, new Color(0.02f, 0.03f, 0.05f, 0.9f));
                Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(u.DamageDone / total), bar.height), barCol);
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
                // Rendered by the unified PvE Strategy Choice UI (DrawStrategyChoice) with full card deal/flip animations.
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

            bool hasLoot = !string.IsNullOrEmpty(pvpSession.LastLootText) || (inc != null && (inc.HopeGained > 0 || inc.BattleGold > 0));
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
            PvpSide localBattleSide = isCreep ? PvpSide.Blue : pvpSession.LocalSide;
            var mvp = battle?.Units.Where(u => u.Side == localBattleSide && !u.IsSummon)
                .OrderByDescending(u => u.DamageDone).FirstOrDefault();
            float teamTotal = Mathf.Max(1f, battle != null ? battle.TotalDamageDone(localBattleSide) : 1f);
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

            // Loot / Reunion Hope / Battle Gold row
            if (hasLoot && ledgerAlpha > 0.01f)
            {
                var parts = new List<string>();
                if (!string.IsNullOrEmpty(pvpSession.LastLootText)) parts.Add($"战利补给：{pvpSession.LastLootText}");
                if (inc != null && inc.HopeGained > 0) parts.Add($"整合希望 +{inc.HopeGained}（累计 {Campaign?.Hope ?? 0}）");
                if (inc != null && inc.BattleGold > 0) parts.Add($"行商产金 +{inc.BattleGold} 金");
                var lootRect = new Rect(r.x + 26, r.y + 338, r.width - 52, 42);
                Fill(lootRect, new Color(0.08f, 0.11f, 0.17f, 0.94f * ledgerAlpha));
                ApprovedUi.Border(lootRect, new Color(FormationHudChrome.WarmGold.r, FormationHudChrome.WarmGold.g, FormationHudChrome.WarmGold.b, 0.72f * ledgerAlpha));
                SettlementText(new Rect(lootRect.x + 16, lootRect.y, lootRect.width - 32, lootRect.height),
                    string.Join("   ·   ", parts), 14, FormationHudChrome.WarmGoldLight, ledgerAlpha, 700);
            }

            if (battle != null && pvpReviewOpen)
                DrawPvpReview(battle, r, localBattleSide);
            if (battle != null && Button(new Rect(r.x + 26, r.yMax - 62, 150, 42),
                pvpReviewOpen ? "返回结算" : "战斗复盘", true, false))
                pvpReviewOpen = !pvpReviewOpen;

            // Glossy Golden CTA Button
            var cta = new Rect(r.xMax - 224, r.yMax - 62, 198, 42);
            if (Button(cta, $"下一回合 ({Mathf.CeilToInt(pvpSession.RoundSummaryRemaining)}s)  ›", true, true))
                pvpSession.AdvanceToNextRound();
        }

        void DrawPvpReview(FormationPvpBattleModel battle, Rect r, PvpSide local)
        {
            Fill(new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 78), new Color(.04f, .06f, .10f));
            if (Button(new Rect(r.x + 26, r.y + 16, 110, 28), "我方", true, !pvpRankingShowOpponent))
                pvpRankingShowOpponent = false;
            if (Button(new Rect(r.x + 142, r.y + 16, 110, 28), battle.IsCreepRound ? "守军" : "对手", true, pvpRankingShowOpponent))
                pvpRankingShowOpponent = true;
            var side = pvpRankingShowOpponent ? (local == PvpSide.Blue ? PvpSide.Red : PvpSide.Blue) : local;
            string[] titles = { "角色", "输出", "治疗", "承伤", "挡伤", "首施", "施法" };
            void Row(int i, string[] values, Color color)
            {
                for (int j = 0; j < values.Length; j++)
                    PvpLabel(new Rect(r.x + 26 + (j == 0 ? 0 : 168 + (j - 1) * 84), r.y + 49 + i * 23,
                        j == 0 ? 166 : 82, 22), values[j], 13, color, true);
            }
            Row(0, titles, PvpGoldAccent);
            int row = 0;
            foreach (var u in battle.Units.Where(a => a.Side == side && !a.IsSummon).OrderByDescending(a => a.DamageDone))
                Row(++row, new[] { u.Name, $"{u.DamageDone:N0}", $"{u.HealingDone:N0}", $"{u.HealthLost:N0}",
                    $"{u.DamageBlocked:N0}", u.FirstCastAt < 0 ? "—" : $"{u.FirstCastAt:0.0}s", u.SkillUses.ToString() },
                    u.Alive ? FormationHudChrome.IvoryText : Color.gray);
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
            SettlementText(new Rect(scoreBox.x + 24, scoreBox.y + 16, 300, 24), $"我方 · {pvpSession.LocalPlayerName}", 16, PvpBlueAccent, appear, 700);
            SettlementText(new Rect(scoreBox.x + 24, scoreBox.y + 46, 300, 30), $"剩余 {pvpSession.LocalHp} 生命", 20, FormationHudChrome.IvoryText, appear, 700);
            SettlementText(new Rect(scoreBox.xMax - 324, scoreBox.y + 16, 300, 24), $"对手 · {pvpSession.OpponentPlayerName}", 16, PvpRedAccent, appear, 700, TextAnchor.MiddleRight);
            SettlementText(new Rect(scoreBox.xMax - 324, scoreBox.y + 46, 300, 30), $"剩余 {pvpSession.OpponentHp} 生命", 20, FormationHudChrome.IvoryText, appear, 700, TextAnchor.MiddleRight);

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
            {
                LeavePvpMatchToLobby();
                GUIUtility.ExitGUI();
            }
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
            {
                LeavePvpMatchToLobby();
                GUIUtility.ExitGUI();
            }
        }
    }
}
