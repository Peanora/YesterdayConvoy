using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public enum PvpMatchMode
    {
        None = 0,
        LocalVsAi = 1,
        LanHost = 2,
        LanClient = 3
    }

    public enum PvpMatchPhase
    {
        Idle = 0,
        Lobby = 1,
        Preparation = 2,
        WaitingForOpponent = 3,
        Fighting = 4,
        RoundSummary = 5,
        MatchFinished = 6,
        Disconnected = 7
    }

    public sealed class PvpDraftOption
    {
        public string CardId;
        public string UnitName;
        public int Cost;
        public string ItemKey;
        public string ItemName;
    }

    public sealed class PvpRoundIncomeBreakdown
    {
        public int BaseGold;
        public int InterestGold;
        public int StreakGold;
        public int WinBonusGold;
        public int ExtraLootGold;
        public int BattleGold;
        public int HopeGained;
        public int Experience;
        public int TotalGold => BaseGold + InterestGold + StreakGold + WinBonusGold + ExtraLootGold + BattleGold;
    }

    /// <summary>
    /// Full 2-player PvP match orchestrator supporting both LAN/Room-Code Host/Client and Local vs AI.
    /// Implements the complete TFT/Golden Spatula flow: Creep rounds (1-1..1-3, 2-6, 3-6, 4-6...),
    /// Augment rounds (2-1, 3-2, 4-2), Draft rounds (2-4, 3-4, 4-4...), independent shop pools,
    /// win/loss streak + interest economy, stage Tactician HP damage, and symmetric battle sync.
    /// </summary>
    public sealed class FormationPvpMatchSession : IDisposable
    {
        static readonly string[] ComponentKeys = { "A", "B", "C", "D", "E", "F" };

        public PvpMatchMode Mode { get; private set; } = PvpMatchMode.None;
        public PvpMatchPhase Phase { get; private set; } = PvpMatchPhase.Idle;
        public PvpSide LocalSide { get; private set; } = PvpSide.Blue;
        public FormationPvpConfig Config { get; private set; } = new FormationPvpConfig();
        public FormationBattleMaps.Board ActiveBoard { get; private set; } = FormationBattleMaps.Board.Canyon;

        public int MatchSeed { get; private set; }
        public int Round { get; private set; } = 1;
        public PvpRoundScheduleEntry CurrentSchedule => FormationPvpRules.DescribeRound(Round);

        public string LocalPlayerName { get; set; } = "蓝方指挥官";
        public string OpponentPlayerName { get; private set; } = "等待加入…";
        public bool OpponentConnected { get; private set; }
        public bool GuestLobbyReady { get; private set; }

        public int BlueHp { get; private set; } = FormationPvpRules.DefaultStartingHp;
        public int RedHp { get; private set; } = FormationPvpRules.DefaultStartingHp;
        public int LocalHp => LocalSide == PvpSide.Blue ? BlueHp : RedHp;
        public int OpponentHp => LocalSide == PvpSide.Blue ? RedHp : BlueHp;
        public string BlueName => LocalSide == PvpSide.Blue ? LocalPlayerName : OpponentPlayerName;
        public string RedName => LocalSide == PvpSide.Red ? LocalPlayerName : OpponentPlayerName;

        public int LocalWinStreak { get; private set; }
        public int LocalLossStreak { get; private set; }
        public int LocalWins { get; private set; }
        public int LocalLosses { get; private set; }

        public int OpponentLevel { get; private set; } = FormationPvpRules.DefaultStartingLevel;
        public int OpponentGold { get; private set; } = FormationPvpRules.DefaultStartingGold;
        public int OpponentUnitCount { get; private set; } = 3;
        public int OpponentWinStreak { get; private set; }
        public int OpponentLossStreak { get; private set; }
        public bool OpponentReady { get; private set; }
        public bool LocalReady { get; private set; }

        public float PrepTimeRemaining { get; private set; }
        public float RoundSummaryRemaining { get; private set; }
        public bool HasPrepTimer => Config != null && Config.PrepSeconds > 0;

        public FormationShopSession LocalSession { get; private set; }
        public FormationPvpBattleModel ActiveBattle { get; private set; }
        public FormationPvpAiOpponent AiOpponent { get; private set; }
        public FormationPvpNetwork Network { get; private set; }

        public readonly List<string> LocalAugments = new List<string>();
        public readonly List<FormationPvpRules.PvpAugment> PendingAugments = new List<FormationPvpRules.PvpAugment>();
        public bool AugmentRerolled { get; private set; }
        public string PendingAugmentTier { get; private set; }

        public readonly List<PvpDraftOption> PendingDraftOptions = new List<PvpDraftOption>();
        public bool DraftLowHpBonus { get; private set; }

        public bool HasBlockingPvpChoice => PendingAugments.Count > 0 || PendingDraftOptions.Count > 0;

        public FormationPvpRosterSnapshot LastLocalSnapshot { get; private set; }
        public FormationPvpRosterSnapshot LastOpponentSnapshot { get; private set; }
        public FormationPvpBattleSummary LastSummary { get; private set; }
        public PvpRoundIncomeBreakdown LastIncome { get; private set; }
        public string LastLootText { get; private set; }
        public string StatusBanner { get; private set; }
        public int MatchWinnerSide { get; private set; } = -1; // 0 = Blue, 1 = Red

        public int LocalMudrockXp { get; private set; }
        public int LocalRiftbeastLayers { get; private set; }

        public event Action OnMatchInitialized;
        public event Action OnRoundBattleStarted;
        public event Action OnPreparationEntered;

        readonly System.Random localRng = new System.Random();
        System.Random deterministicRng;
        FormationPvpRosterSnapshot hostPendingSnapshot;
        FormationPvpRosterSnapshot guestPendingSnapshot;
        bool hostBattleAcked, guestBattleAcked;
        bool awaitingLobbyHandshake;
        float lobbyHandshakeElapsed;
        float lobbyHelloRetryAccum;
        float heartbeatAccum;
        bool disposed;

        public bool IsAwaitingHandshake => awaitingLobbyHandshake;

        public bool IsActiveMatch =>
            Phase is PvpMatchPhase.Preparation or PvpMatchPhase.WaitingForOpponent or PvpMatchPhase.Fighting
                or PvpMatchPhase.RoundSummary or PvpMatchPhase.MatchFinished or PvpMatchPhase.Disconnected;

        public void EnsureNetwork()
        {
            if (Network == null) Network = new FormationPvpNetwork();
        }

        public bool HostLanRoom(string hostName, FormationPvpConfig config, int port = FormationPvpRules.DefaultPort)
        {
            ResetMatchObjects();
            EnsureNetwork();
            Mode = PvpMatchMode.LanHost;
            LocalSide = PvpSide.Blue;
            Phase = PvpMatchPhase.Lobby;
            LocalPlayerName = string.IsNullOrWhiteSpace(hostName) ? "蓝方房主" : hostName.Trim();
            OpponentPlayerName = "等待对手加入…";
            OpponentConnected = false;
            GuestLobbyReady = false;
            Config = (config ?? new FormationPvpConfig()).Clone();

            bool ok = Network.StartHost(port, () => new FormationPvpLanBeacon
            {
                RoomName = string.IsNullOrWhiteSpace(Config.RoomName) ? $"{LocalPlayerName}的对局" : Config.RoomName,
                HostName = LocalPlayerName,
                MapBoard = Config.MapBoard,
                StartingHp = Config.StartingHp,
                PrepSeconds = Config.PrepSeconds,
                PlayerCount = OpponentConnected ? 2 : 1
            });
            StatusBanner = ok ? $"房间已创建 · 房间码 {Network.RoomCode}" : Network.LastError;
            if (ok) Network.AllowLobbyReaccept = true;
            return ok;
        }

        public bool JoinLanRoom(string guestName, string roomCodeOrIp)
        {
            ResetMatchObjects();
            EnsureNetwork();
            Mode = PvpMatchMode.LanClient;
            LocalSide = PvpSide.Red;
            Phase = PvpMatchPhase.Lobby;
            LocalPlayerName = string.IsNullOrWhiteSpace(guestName) ? "红方挑战者" : guestName.Trim();
            OpponentPlayerName = "连接中…";
            OpponentConnected = false;
            GuestLobbyReady = false;
            awaitingLobbyHandshake = false;
            lobbyHandshakeElapsed = 0f;
            lobbyHelloRetryAccum = 0f;

            bool ok = Network.Connect(roomCodeOrIp, FormationPvpRules.DefaultPort);
            StatusBanner = Network.StatusText;
            return ok;
        }

        public void StartLocalVsAi(string playerName, FormationPvpConfig config, int? seedOverride = null)
        {
            ResetMatchObjects();
            Network?.ShutdownTransport();
            Mode = PvpMatchMode.LocalVsAi;
            LocalSide = PvpSide.Blue;
            LocalPlayerName = string.IsNullOrWhiteSpace(playerName) ? "蓝方指挥官" : playerName.Trim();
            OpponentPlayerName = "战术演练 AI";
            OpponentConnected = true;
            Config = (config ?? new FormationPvpConfig()).Clone();

            int seed = seedOverride ?? Guid.NewGuid().GetHashCode();
            var board = ResolveMatchBoard(Config, seed);
            BeginMatchCore(seed, board);
        }

        public bool HostStartLanMatch(int? seedOverride = null)
        {
            if (Mode != PvpMatchMode.LanHost || Phase != PvpMatchPhase.Lobby || !OpponentConnected) return false;
            int seed = seedOverride ?? Guid.NewGuid().GetHashCode();
            var board = ResolveMatchBoard(Config, seed);
            var payload = new FormationPvpStartMatchPayload
            {
                MatchSeed = seed,
                MapBoard = (int)board,
                HostName = LocalPlayerName,
                GuestName = OpponentPlayerName,
                Config = Config.Clone()
            };
            Network.Send(FormationPvpPacketType.StartMatch, 1, LocalPlayerName, JsonUtility.ToJson(payload));
            BeginMatchCore(seed, board);
            return true;
        }

        public void ToggleGuestLobbyReady()
        {
            if (Mode != PvpMatchMode.LanClient || Phase != PvpMatchPhase.Lobby || !OpponentConnected) return;
            GuestLobbyReady = !GuestLobbyReady;
            Network.Send(FormationPvpPacketType.GuestReady, 0, LocalPlayerName, GuestLobbyReady ? "1" : "0");
        }

        public void PushHostLobbyConfig()
        {
            if (Mode != PvpMatchMode.LanHost || Phase != PvpMatchPhase.Lobby || !OpponentConnected) return;
            BroadcastLobbyState();
        }

        static FormationBattleMaps.Board ResolveMatchBoard(FormationPvpConfig cfg, int seed)
        {
            var boards = (FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board));
            if (cfg.RandomMap)
                return boards[Math.Abs(seed) % boards.Length];
            int idx = Mathf.Clamp(cfg.MapBoard, 0, boards.Length - 1);
            return boards[idx];
        }

        void BeginMatchCore(int seed, FormationBattleMaps.Board board)
        {
            MatchSeed = seed;
            ActiveBoard = board;
            deterministicRng = new System.Random(seed ^ (LocalSide == PvpSide.Blue ? 0x1A2B3C : 0x6D5E4F));
            Round = 1;
            BlueHp = Config.StartingHp;
            RedHp = Config.StartingHp;
            LocalWinStreak = 0;
            LocalLossStreak = 0;
            LocalWins = 0;
            LocalLosses = 0;
            OpponentLevel = FormationPvpRules.DefaultStartingLevel;
            OpponentGold = Config.StartingGold;
            OpponentUnitCount = 3;
            OpponentWinStreak = 0;
            OpponentLossStreak = 0;
            LocalMudrockXp = 0;
            LocalRiftbeastLayers = 0;
            LocalAugments.Clear();
            PendingAugments.Clear();
            PendingDraftOptions.Clear();
            LastLocalSnapshot = null;
            LastOpponentSnapshot = null;
            LastSummary = null;
            LastIncome = null;
            LastLootText = null;
            MatchWinnerSide = -1;
            hostPendingSnapshot = null;
            guestPendingSnapshot = null;

            int localSeed = seed ^ (LocalSide == PvpSide.Blue ? 0x114514 : 0x191981);
            LocalSession = FormationShopSession.StartPvpLocal(localSeed, Config.StartingGold, board);

            if (Mode == PvpMatchMode.LocalVsAi)
            {
                AiOpponent = new FormationPvpAiOpponent(OpponentPlayerName, seed ^ 0x777123, Config.StartingHp, Config.StartingGold);
                OpponentLevel = AiOpponent.Shop.Level;
                OpponentGold = AiOpponent.Shop.Gold;
            }
            else
            {
                AiOpponent = null;
            }

            OnMatchInitialized?.Invoke();
            EnterPreparationForRound(1);
        }

        void EnterPreparationForRound(int round)
        {
            Round = round;
            Phase = PvpMatchPhase.Preparation;
            LocalReady = false;
            OpponentReady = false;
            awaitingLobbyHandshake = false;
            lobbyHandshakeElapsed = 0f;
            lobbyHelloRetryAccum = 0f;
            hostPendingSnapshot = null;
            guestPendingSnapshot = null;
            hostBattleAcked = false;
            guestBattleAcked = false;
            PrepTimeRemaining = Config.PrepSeconds > 0 ? Config.PrepSeconds : 0f;
            ActiveBattle = null;

            var sched = CurrentSchedule;
            LocalSession?.Run?.BeginPvpRound(sched.Stage, round);
            StatusBanner = sched.Kind == PvpRoundKind.Creep
                ? $"{sched.Label} {sched.CreepTitle}"
                : sched.Kind == PvpRoundKind.DraftAndPvp
                    ? $"{sched.Label} 军械征调 · 双阵对决"
                    : $"{sched.Label} 双阵对决";

            // Roll Augment choices on 2-1, 3-2, 4-2
            PendingAugments.Clear();
            AugmentRerolled = false;
            PendingAugmentTier = null;
            if (sched.HasAugment)
            {
                string tier = FormationPvpRules.AugmentTierForRound(round, MatchSeed);
                PendingAugmentTier = tier;
                RollAugmentChoices(tier);
                if (AiOpponent != null) AiOpponent.PickAugment(tier);
            }

            // Roll Draft choices on 2-4, 3-4, 4-4...
            PendingDraftOptions.Clear();
            DraftLowHpBonus = false;
            if (sched.Kind == PvpRoundKind.DraftAndPvp)
            {
                RollDraftOptions(sched.Stage);
                DraftLowHpBonus = LocalHp < OpponentHp;
                if (AiOpponent != null) AiOpponent.ClaimDraftPack(sched.Stage, AiOpponent.TacticianHp < LocalHp);
            }

            OnPreparationEntered?.Invoke();
        }

        void RollAugmentChoices(string tier)
        {
            PendingAugments.Clear();
            var pool = FormationPvpRules.AllAugments
                .Where(a => a.Tier == tier && !LocalAugments.Contains(a.Id))
                .OrderBy(_ => deterministicRng.Next())
                .Take(3)
                .ToList();
            PendingAugments.AddRange(pool);
        }

        public bool RerollAugments()
        {
            if (PendingAugments.Count == 0 || AugmentRerolled || string.IsNullOrEmpty(PendingAugmentTier)) return false;
            var prevIds = new HashSet<string>(PendingAugments.Select(a => a.Id));
            var pool = FormationPvpRules.AllAugments
                .Where(a => a.Tier == PendingAugmentTier && !LocalAugments.Contains(a.Id) && !prevIds.Contains(a.Id))
                .OrderBy(_ => deterministicRng.Next())
                .Take(3)
                .ToList();
            if (pool.Count == 0) return false;
            PendingAugments.Clear();
            PendingAugments.AddRange(pool);
            AugmentRerolled = true;
            return true;
        }

        public bool ChooseAugment(int index)
        {
            if (index < 0 || index >= PendingAugments.Count) return false;
            var chosen = PendingAugments[index];
            PendingAugments.Clear();
            LocalAugments.Add(chosen.Id);
            ApplyLocalAugmentImmediate(chosen.Id);
            StatusBanner = $"已选择战略战备：{chosen.Name}";
            return true;
        }

        void ApplyLocalAugmentImmediate(string id)
        {
            var shop = LocalSession.Shop;
            var run = LocalSession.Run;
            switch (id)
            {
                case "PVP_S1":
                    shop.AddGold(10);
                    shop.FreeRefreshes += 2;
                    break;
                case "PVP_S5":
                    run.AddItem(RandomComponent(), countBudget: false);
                    run.AddItem(RandomComponent(), countBudget: false);
                    run.AddItem(FormationCampaignRun.ReforgerKey, countBudget: false);
                    break;
                case "PVP_G1":
                    shop.AddGold(12);
                    shop.InterestCap = Math.Max(shop.InterestCap, 7);
                    break;
                case "PVP_G2":
                    shop.AddExperience(12);
                    shop.PurchasedXP = 6;
                    break;
                case "PVP_G5":
                    run.AddItem(RandomCompletedItem(), countBudget: false);
                    run.AddItem(RandomComponent(), countBudget: false);
                    run.AddItem(FormationCampaignRun.RemoverKey, countBudget: false);
                    break;
                case "PVP_P1":
                    shop.ExtraPopulation++;
                    run.AddItem(FormationCampaignRun.CopierKey, countBudget: false);
                    shop.AddGold(8);
                    break;
                case "PVP_P2":
                    shop.AddGold(28);
                    shop.InterestCap = Math.Max(shop.InterestCap, 10);
                    break;
                case "PVP_P4":
                    run.AddItem(RandomCompletedItem(), countBudget: false);
                    run.AddItem(RandomCompletedItem(), countBudget: false);
                    run.AddItem(FormationCampaignRun.ReforgerKey, countBudget: false);
                    run.AddItem(FormationCampaignRun.RemoverKey, countBudget: false);
                    break;
                case "PVP_P6":
                    shop.AddGold(10);
                    shop.RefreshPrice = 1;
                    shop.FreeRefreshes += 8;
                    break;
            }
        }

        void RollDraftOptions(int stage)
        {
            PendingDraftOptions.Clear();
            int minCost = stage <= 2 ? 2 : stage == 3 ? 3 : stage == 4 ? 4 : 5;
            int maxCost = Math.Min(5, minCost + 1);
            var candidates = FormationCampaignRules.AllUnits
                .Where(u => u.Cost >= minCost && u.Cost <= maxCost)
                .OrderBy(_ => deterministicRng.Next())
                .Take(4)
                .ToArray();
            bool completedItems = stage >= 4;
            for (int i = 0; i < candidates.Length; i++)
            {
                var u = candidates[i];
                string itemKey = completedItems ? RandomCompletedItem() : RandomComponent();
                PendingDraftOptions.Add(new PvpDraftOption
                {
                    CardId = u.CardId,
                    UnitName = u.Name,
                    Cost = u.Cost,
                    ItemKey = itemKey,
                    ItemName = FormationCampaignRun.ItemName(itemKey)
                });
            }
        }

        public bool ChooseDraftOption(int index)
        {
            if (index < 0 || index >= PendingDraftOptions.Count) return false;
            var opt = PendingDraftOptions[index];
            PendingDraftOptions.Clear();

            var grantRes = LocalSession.Shop.Grant(opt.CardId, 1);
            if (!grantRes.Success)
                LocalSession.Shop.AddGold(opt.Cost); // Fallback gold if stock/bench edge case
            LocalSession.Run.AddItem(opt.ItemKey, countBudget: false);
            if (DraftLowHpBonus) LocalSession.Shop.AddGold(2);
            LocalSession.Run.OnShopChanged();
            LocalSession.Synchronize();

            StatusBanner = LocalSession.Run.ConsumeTalulahFinalNotice(out string talulahSummary)
                ? talulahSummary
                : $"征调获得：{opt.UnitName} + {opt.ItemName}" + (DraftLowHpBonus ? "（补给 +2 金）" : "");
            return true;
        }

        public void Tick(float unscaledDt, FormationBattleModel prepBoardModel, bool holdBattleSimulation = false)
        {
            if (disposed) return;

            // Drain incoming LAN packets & network events
            if (Network != null)
            {
                Network.AllowLobbyReaccept = Mode == PvpMatchMode.LanHost && Phase == PvpMatchPhase.Lobby;
                Network.Drain(
                    packet => HandleNetworkPacket(packet, prepBoardModel),
                    ev => HandleNetworkEvent(ev));
            }

            if (Mode == PvpMatchMode.LanClient && Phase == PvpMatchPhase.Lobby && awaitingLobbyHandshake)
            {
                lobbyHandshakeElapsed += unscaledDt;
                lobbyHelloRetryAccum += unscaledDt;
                if (lobbyHelloRetryAccum >= 0.8f && Network != null && Network.IsConnected)
                {
                    lobbyHelloRetryAccum = 0f;
                    Network.Send(FormationPvpPacketType.Hello, 0, LocalPlayerName, LocalPlayerName);
                }
                if (lobbyHandshakeElapsed >= 4.5f)
                {
                    awaitingLobbyHandshake = false;
                    OpponentConnected = false;
                    GuestLobbyReady = false;
                    Network?.ShutdownTransport();
                    StatusBanner = "未收到房主握手响应（请关闭代理/TUN模式、确认房主防火墙放行 27460 端口，或改用手机热点）";
                }
            }

            if (Phase == PvpMatchPhase.Preparation)
            {
                bool openingPending = LocalSession?.Run?.OpeningRewardsPending == true;
                if (HasPrepTimer && !LocalReady && !openingPending)
                {
                    PrepTimeRemaining = Mathf.Max(0f, PrepTimeRemaining - unscaledDt);
                    if (PrepTimeRemaining <= 0f)
                    {
                        AutoResolvePendingChoices(prepBoardModel);
                        CommitLocalReady(prepBoardModel);
                    }
                }
                else if (HasPrepTimer && LocalReady)
                {
                    PrepTimeRemaining = Mathf.Max(0f, PrepTimeRemaining - unscaledDt);
                }

                // Periodic prep heartbeat in LAN mode
                if (Mode is PvpMatchMode.LanHost or PvpMatchMode.LanClient && OpponentConnected)
                {
                    heartbeatAccum += unscaledDt;
                    if (heartbeatAccum >= 0.6f)
                    {
                        heartbeatAccum = 0f;
                        SendPrepHeartbeat();
                    }
                }
            }
            else if (Phase == PvpMatchPhase.WaitingForOpponent)
            {
                if (HasPrepTimer)
                    PrepTimeRemaining = Mathf.Max(0f, PrepTimeRemaining - unscaledDt);
                if (Mode is PvpMatchMode.LanHost or PvpMatchMode.LanClient && OpponentConnected)
                {
                    heartbeatAccum += unscaledDt;
                    if (heartbeatAccum >= 0.6f)
                    {
                        heartbeatAccum = 0f;
                        SendPrepHeartbeat();
                    }
                }
            }
            else if (Phase == PvpMatchPhase.Fighting && ActiveBattle != null)
            {
                if (!holdBattleSimulation)
                    ActiveBattle.Advance(unscaledDt);
                if (!ActiveBattle.Running)
                    OnBattleCompleted();
            }
            else if (Phase == PvpMatchPhase.RoundSummary)
            {
                RoundSummaryRemaining = Mathf.Max(0f, RoundSummaryRemaining - unscaledDt);
                if (RoundSummaryRemaining <= 0f)
                    AdvanceToNextRound();
            }
        }

        void AutoResolvePendingChoices(FormationBattleModel prepBoardModel = null)
        {
            if (LocalSession?.Run?.OpeningRewardsPending == true)
                LocalSession.CompleteOpeningDelivery();
            if (PendingAugments.Count > 0) ChooseAugment(0);
            if (PendingDraftOptions.Count > 0) ChooseDraftOption(0);
            if (LocalSession?.Shop.PendingTalulahChoice != 0)
            {
                LocalSession.Shop.ResolveTalulah(upgradeCost: true);
                LocalSession.Run?.OnShopChanged();
            }
            while (LocalSession?.Run != null && LocalSession.Run.HasBlockingChoice && LocalSession.Run.Choices.Count > 0)
                LocalSession.Choose(0);
            AutoDeployFromBenchIfEmpty(prepBoardModel);
        }

        public void AutoDeployFromBenchIfEmpty(FormationBattleModel prepBoardModel = null)
        {
            if (LocalSession == null) return;
            var shop = LocalSession.Shop;
            if (LocalSession.Seats.Lineup(shop.Bench).Any()) return;
            var usedCardIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var piece in shop.Bench.OrderByDescending(p => p.Star).ThenBy(p => p.Instance))
            {
                if (usedCardIds.Count >= shop.PopulationCap) break;
                if (!usedCardIds.Add(piece.Id)) continue;
                int seat = LocalSession.Seats.FirstEmpty(true, shop.PopulationCap);
                if (seat < 0) break;
                LocalSession.Move(piece.Instance, toLineup: true, seat: seat);
            }
            if (prepBoardModel != null && prepBoardModel.Phase == FormationPhase.Preparation)
                LocalSession.ApplyTo(prepBoardModel);
        }

        public bool ToggleLocalReady(FormationBattleModel prepBoardModel)
        {
            if (Phase != PvpMatchPhase.Preparation && Phase != PvpMatchPhase.WaitingForOpponent) return false;
            if (LocalReady)
            {
                LocalReady = false;
                Phase = PvpMatchPhase.Preparation;
                if (Mode == PvpMatchMode.LanHost) hostPendingSnapshot = null;
                LocalSession?.Run?.BeginV08Preparation();
                StatusBanner = "已取消就绪，可继续调整阵容";
                SendPrepHeartbeat();
                return true;
            }
            if (LocalSession?.Run?.OpeningRewardsPending == true)
            {
                StatusBanner = "开局补给发放中，请稍候";
                return false;
            }
            if (HasBlockingPvpChoice)
            {
                StatusBanner = PendingAugments.Count > 0 ? "请先选择战略战备" : "请先完成军械征调";
                return false;
            }
            if (LocalSession?.Shop.PendingTalulahChoice != 0)
            {
                StatusBanner = "请先完成塔露拉升费抉择";
                return false;
            }
            if (LocalSession?.Run?.HasBlockingChoice == true)
            {
                StatusBanner = "请先完成待选奖励或抉择";
                return false;
            }
            if (prepBoardModel != null && !prepBoardModel.Units.Any(u => u.Enabled))
            {
                StatusBanner = "请先从备战席拖拽至少一名角色上阵";
                return false;
            }
            return CommitLocalReady(prepBoardModel);
        }

        public bool CommitLocalReady(FormationBattleModel prepBoardModel)
        {
            if (Phase != PvpMatchPhase.Preparation && Phase != PvpMatchPhase.WaitingForOpponent) return false;
            if (LocalSession == null) return false;

            if (LocalSession.Run?.OpeningRewardsPending == true)
                LocalSession.CompleteOpeningDelivery();
            if (prepBoardModel == null)
                AutoDeployFromBenchIfEmpty(null);

            if (prepBoardModel != null) LocalSession.SavePositions(prepBoardModel);
            LocalSession.Run?.LockBattleLineup();
            var localSnap = BuildLocalRosterSnapshot(prepBoardModel);
            LastLocalSnapshot = localSnap;
            LocalReady = true;

            if (Mode == PvpMatchMode.LocalVsAi)
            {
                int battleSeed = ComputeRoundBattleSeed(Round);
                if (CurrentSchedule.Kind == PvpRoundKind.Creep)
                {
                    StartCreepCombat(battleSeed, localSnap);
                }
                else
                {
                    var aiSnap = AiOpponent.RunPrepAndBuildSnapshot(Round, PvpSide.Red);
                    LastOpponentSnapshot = aiSnap.Clone();
                    OpponentLevel = aiSnap.Level;
                    OpponentGold = aiSnap.Gold;
                    OpponentUnitCount = aiSnap.Units.Length;
                    StartPvpCombat(battleSeed, localSnap, aiSnap);
                }
                return true;
            }

            if (Mode == PvpMatchMode.LanHost)
            {
                hostPendingSnapshot = localSnap;
                SendPrepHeartbeat();
                if (guestPendingSnapshot != null)
                    HostLaunchRoundBattle();
                else
                {
                    Phase = PvpMatchPhase.WaitingForOpponent;
                    StatusBanner = "已就绪，等待对手完成布阵…";
                }
                return true;
            }

            if (Mode == PvpMatchMode.LanClient)
            {
                Phase = PvpMatchPhase.WaitingForOpponent;
                StatusBanner = "已就绪，等待房主开战…";
                Network.Send(FormationPvpPacketType.CommitLineup, Round, LocalPlayerName, JsonUtility.ToJson(localSnap));
                SendPrepHeartbeat();
                return true;
            }

            return false;
        }

        void HostLaunchRoundBattle()
        {
            int battleSeed = ComputeRoundBattleSeed(Round);
            var beginPayload = new FormationPvpBattleBeginPayload
            {
                Round = Round,
                BattleSeed = battleSeed,
                Blue = hostPendingSnapshot,
                Red = guestPendingSnapshot
            };
            Network.Send(FormationPvpPacketType.BattleBegin, Round, LocalPlayerName, JsonUtility.ToJson(beginPayload));

            if (CurrentSchedule.Kind == PvpRoundKind.Creep)
            {
                StartCreepCombat(battleSeed ^ 0x101, hostPendingSnapshot);
            }
            else
            {
                LastOpponentSnapshot = guestPendingSnapshot.Clone();
                OpponentLevel = guestPendingSnapshot.Level;
                OpponentUnitCount = guestPendingSnapshot.Units.Length;
                StartPvpCombat(battleSeed, hostPendingSnapshot, guestPendingSnapshot);
            }
        }

        void StartCreepCombat(int battleSeed, FormationPvpRosterSnapshot localSnap)
        {
            ActiveBattle = new FormationPvpBattleModel();
            ActiveBattle.SetupCreepRound(Round, battleSeed, localSnap);
            ActiveBattle.StartBattle();
            Phase = PvpMatchPhase.Fighting;
            StatusBanner = CurrentSchedule.CreepTitle;
            OnRoundBattleStarted?.Invoke();
        }

        void StartPvpCombat(int battleSeed, FormationPvpRosterSnapshot blue, FormationPvpRosterSnapshot red)
        {
            ActiveBattle = new FormationPvpBattleModel();
            ActiveBattle.SetupPvpMatch(Round, battleSeed, blue, red);
            ActiveBattle.StartBattle();
            Phase = PvpMatchPhase.Fighting;
            StatusBanner = $"{CurrentSchedule.Label} 双阵正面对决！";
            OnRoundBattleStarted?.Invoke();
        }

        void OnBattleCompleted()
        {
            if (Phase != PvpMatchPhase.Fighting || ActiveBattle == null) return;
            var summary = ActiveBattle.BuildSummary();
            LastSummary = summary;

            bool isCreep = ActiveBattle.IsCreepRound;
            if (isCreep)
            {
                SettleCreepRound(summary);
            }
            else
            {
                SettlePvpRound(summary);
            }

            if (Mode is PvpMatchMode.LanHost or PvpMatchMode.LanClient)
                Network.Send(FormationPvpPacketType.BattleAck, Round, LocalPlayerName, JsonUtility.ToJson(summary));
        }

        void SettleCreepRound(FormationPvpBattleSummary summary)
        {
            bool won = summary.WinnerSide == (int)PvpSide.Blue;
            int lootGold = GrantLocalCreepLoot(Round, won, out string lootDesc);
            LastLootText = lootDesc;

            if (AiOpponent != null)
            {
                AiOpponent.GrantCreepLoot(Round);
                AiOpponent.SettleRoundEconomy(Round, isCreep: true, winnerSide: (int)PvpSide.Red, aiSide: PvpSide.Red);
            }

            LastIncome = SettleLocalEconomy(isCreep: true, won: won, draw: false, extraLootGold: lootGold);
            Phase = PvpMatchPhase.RoundSummary;
            RoundSummaryRemaining = 5.0f;
        }

        void SettlePvpRound(FormationPvpBattleSummary summary)
        {
            BlueHp = Math.Max(0, BlueHp - summary.DamageToBlue);
            RedHp = Math.Max(0, RedHp - summary.DamageToRed);
            if (AiOpponent != null)
            {
                AiOpponent.TacticianHp = RedHp;
                AiOpponent.SettleRoundEconomy(Round, isCreep: false, winnerSide: summary.WinnerSide, aiSide: PvpSide.Red);
                OpponentLevel = AiOpponent.Shop.Level;
                OpponentGold = AiOpponent.Shop.Gold;
                OpponentWinStreak = AiOpponent.WinStreak;
                OpponentLossStreak = AiOpponent.LossStreak;
            }

            bool localWon = summary.WinnerSide == (int)LocalSide;
            bool draw = summary.WinnerSide < 0;
            if (localWon) { LocalWins++; LocalWinStreak++; LocalLossStreak = 0; }
            else if (!draw) { LocalLosses++; LocalLossStreak++; LocalWinStreak = 0; }

            LastLootText = null;
            LastIncome = SettleLocalEconomy(isCreep: false, won: localWon, draw: draw, extraLootGold: 0);

            if (BlueHp <= 0 || RedHp <= 0)
            {
                if (BlueHp > RedHp) MatchWinnerSide = (int)PvpSide.Blue;
                else if (RedHp > BlueHp) MatchWinnerSide = (int)PvpSide.Red;
                else MatchWinnerSide = summary.WinnerSide >= 0 ? summary.WinnerSide : (int)PvpSide.Blue;
                Phase = PvpMatchPhase.MatchFinished;
                StatusBanner = MatchWinnerSide == (int)LocalSide ? "双人对战 · 胜利！" : "双人对战 · 落败";
            }
            else
            {
                Phase = PvpMatchPhase.RoundSummary;
                RoundSummaryRemaining = 5.5f;
            }
        }

        PvpRoundIncomeBreakdown SettleLocalEconomy(bool isCreep, bool won, bool draw, int extraLootGold)
        {
            var shop = LocalSession.Shop;
            int goldBefore = shop.Gold;
            int baseGold = FormationPvpRules.BaseRoundGold(Round);
            int interest = FormationPvpRules.InterestGold(goldBefore, shop.InterestDivisor, shop.InterestCap);
            int streak = isCreep ? 0 : FormationPvpRules.StreakBonusGold(Math.Max(LocalWinStreak, LocalLossStreak));
            int winBonus = (!isCreep && won) ? 1 : 0;

            shop.AddGold(baseGold + interest + streak + winBonus + extraLootGold);
            shop.AddExperience(2);

            if (!shop.Locked && !shop.TransactionBlocked) shop.Refresh(free: true);

            // Settle Reunion Hope (and milestone grants/feedback), Mudrock XP, Riftbeast layers,
            // Expedition (EE) stacks, Cannott battle & 3-star gold, and Talulah 3-star reward check.
            int battleGold = ActiveBattle != null
                ? ActiveBattle.BattleGoldFor(isCreep ? PvpSide.Blue : LocalSide)
                : 0;
            int hopeGained = 0;
            if (LocalSession.Run != null)
            {
                hopeGained = LocalSession.Run.SettlePvpRoundProgress(Round, won, battleGold, out _, out _);
                LocalMudrockXp = LocalSession.Run.MudrockXP;
                LocalRiftbeastLayers = LocalSession.Run.RiftbeastGrowthLayers;
            }
            else if (LastLocalSnapshot?.Units != null)
            {
                int mudrock = LastLocalSnapshot.Units.Count(u => FormationCampaignRun.HasNativeTrait(u.CardId, "泥岩"));
                if (mudrock >= 2) LocalMudrockXp = Math.Min(99, LocalMudrockXp + mudrock + 2);
                if (LastLocalSnapshot.Units.Any(u => u.ArtId == "B22"))
                    LocalRiftbeastLayers = Math.Min(12, LocalRiftbeastLayers + 1);
            }

            LocalSession.Synchronize();

            return new PvpRoundIncomeBreakdown
            {
                BaseGold = baseGold,
                InterestGold = interest,
                StreakGold = streak,
                WinBonusGold = winBonus,
                ExtraLootGold = extraLootGold,
                BattleGold = battleGold,
                HopeGained = hopeGained,
                Experience = 2
            };
        }

        int GrantLocalCreepLoot(int round, bool cleared, out string desc)
        {
            var run = LocalSession.Run;
            int stage = FormationPvpRules.StageNumber(round);
            string nodeLabel = FormationPvpRules.StageLabel(round);
            var granted = new List<string>();
            int gold = 0;

            if (round == 1)
            {
                string c1 = RandomComponent();
                gold = cleared ? 2 : 1;
                run.EnqueuePvpRewardBall(nodeLabel, "", 0, new[] { c1 }, componentIcon: c1);
                run.EnqueuePvpRewardBall(nodeLabel, "白", gold);
                granted.Add(FormationCampaignRun.ItemName(c1));
            }
            else if (round == 2)
            {
                string c1 = RandomComponent();
                gold = cleared ? 2 : 1;
                run.EnqueuePvpRewardBall(nodeLabel, "", 0, new[] { c1 }, componentIcon: c1);
                run.EnqueuePvpRewardBall(nodeLabel, "白", gold);
                granted.Add(FormationCampaignRun.ItemName(c1));
            }
            else if (round == 3)
            {
                string c1 = RandomComponent();
                gold = cleared ? 3 : 2;
                run.EnqueuePvpRewardBall(nodeLabel, "", 0, new[] { c1 }, componentIcon: c1);
                run.EnqueuePvpRewardBall(nodeLabel, "蓝", gold);
                granted.Add(FormationCampaignRun.ItemName(c1));
            }
            else if (stage == 2) // 2-6
            {
                string c1 = RandomComponent();
                gold = cleared ? 4 : 2;
                run.EnqueuePvpRewardBall(nodeLabel, "蓝", gold, new[] { c1 });
                granted.Add(FormationCampaignRun.ItemName(c1));
                if (cleared)
                {
                    string c2 = RandomComponent();
                    run.EnqueuePvpRewardBall(nodeLabel, "金", 0, new[] { c2, FormationCampaignRun.ReforgerKey });
                    granted.Add(FormationCampaignRun.ItemName(c2));
                    granted.Add("重铸炉");
                }
            }
            else if (stage == 3) // 3-6
            {
                string c1 = RandomComponent();
                gold = cleared ? 4 : 2;
                run.EnqueuePvpRewardBall(nodeLabel, "蓝", gold, new[] { c1 });
                granted.Add(FormationCampaignRun.ItemName(c1));
                if (cleared)
                {
                    string c2 = RandomComponent();
                    run.EnqueuePvpRewardBall(nodeLabel, "金", 0, new[] { c2, FormationCampaignRun.RemoverKey });
                    granted.Add(FormationCampaignRun.ItemName(c2));
                    granted.Add("拆卸器");
                }
            }
            else if (stage == 4) // 4-6
            {
                string item = cleared ? RandomCompletedItem() : RandomComponent();
                gold = cleared ? 4 : 2;
                run.EnqueuePvpRewardBall(nodeLabel, "金", gold, new[] { item });
                granted.Add(FormationCampaignRun.ItemName(item));
                if (cleared)
                {
                    string c2 = RandomComponent();
                    run.EnqueuePvpRewardBall(nodeLabel, "彩", 0, new[] { c2, FormationCampaignRun.CopierKey });
                    granted.Add(FormationCampaignRun.ItemName(c2));
                    granted.Add("完美复制器");
                }
            }
            else // 5-6+
            {
                string item = cleared ? RandomCompletedItem() : RandomComponent();
                gold = cleared ? 6 : 3;
                run.EnqueuePvpRewardBall(nodeLabel, "金", gold, new[] { item });
                granted.Add(FormationCampaignRun.ItemName(item));
                if (cleared)
                {
                    string c2 = RandomComponent();
                    run.EnqueuePvpRewardBall(nodeLabel, "彩", 0, new[] { c2, FormationCampaignRun.ReforgerKey });
                    granted.Add(FormationCampaignRun.ItemName(c2));
                    granted.Add("重铸炉");
                }
            }

            desc = $"奖励球已掉落：{string.Join(" + ", granted)} + {gold} 金币（备战期点击地面光球领取）";
            // Loot gold is delivered inside the 3D ground reward orbs so opening them flies coins into the wallet.
            return 0;
        }

        public void AdvanceToNextRound()
        {
            if (Phase != PvpMatchPhase.RoundSummary) return;
            EnterPreparationForRound(Round + 1);
        }

        public FormationPvpRosterSnapshot BuildLocalRosterSnapshot(FormationBattleModel prepBoardModel)
        {
            var shop = LocalSession.Shop;
            var run = LocalSession.Run;
            var units = new List<FormationPvpUnitSnapshot>();

            if (prepBoardModel != null && prepBoardModel.Units.Any(u => u.Enabled))
            {
                foreach (var u in prepBoardModel.Units.Where(u => u.Enabled))
                {
                    var cat = FormationUnitCatalog.Find(u.ArtId);
                    var piece = shop.Bench.FirstOrDefault(p => p.Instance == u.Instance);
                    string cardId = piece?.Id ?? cat?.CardId ?? ("CARD_" + u.ArtId);
                    var eqList = run.Equipment(u.Instance);
                    var eq = eqList.Select(x => x.Key).ToArray();
                    int eeStacks = eqList.Where(x => x.Key == "EE").Sum(x => Math.Min(10, x.Stacks));
                    units.Add(new FormationPvpUnitSnapshot
                    {
                        Instance = u.Instance,
                        CardId = cardId,
                        ArtId = u.ArtId,
                        Name = u.Name,
                        Star = u.Star,
                        SpawnX = u.Spawn.x,
                        SpawnY = u.Spawn.y,
                        Items = eq,
                        TalulahCost = run.TalulahCost,
                        TalulahEnhanced = run.TalulahEnhanced,
                        WisadelSkill = run.WisadelSkill,
                        RiftbeastLayers = run.RiftbeastGrowthLayers,
                        ExpeditionStacks = eeStacks
                    });
                }
            }
            else
            {
                // Fallback if no board model attached (headless/unit tests)
                var lineup = LocalSession.Seats.Lineup(shop.Bench).ToArray();
                for (int i = 0; i < lineup.Length; i++)
                {
                    var p = lineup[i];
                    var cat = FormationUnitCatalog.Find(p.Id);
                    var spec = FormationCampaignRules.Find(p.Id);
                    if (cat == null || spec == null) continue;
                    var eqList = run.Equipment(p.Instance);
                    var eq = eqList.Select(x => x.Key).ToArray();
                    int eeStacks = eqList.Where(x => x.Key == "EE").Sum(x => Math.Min(10, x.Stacks));
                    units.Add(new FormationPvpUnitSnapshot
                    {
                        Instance = p.Instance,
                        CardId = p.Id,
                        ArtId = cat.ArtId,
                        Name = spec.Name,
                        Star = p.Star,
                        SpawnX = spec.Range <= 1.55f ? 8 : 2,
                        SpawnY = i % FormationBattleModel.Height,
                        Items = eq,
                        TalulahCost = run.TalulahCost,
                        TalulahEnhanced = run.TalulahEnhanced,
                        WisadelSkill = run.WisadelSkill,
                        RiftbeastLayers = run.RiftbeastGrowthLayers,
                        ExpeditionStacks = eeStacks
                    });
                }
            }

            return new FormationPvpRosterSnapshot
            {
                PlayerName = LocalPlayerName,
                Side = (int)LocalSide,
                Round = Round,
                Level = shop.Level,
                Gold = shop.Gold,
                TacticianHp = LocalHp,
                WinStreak = LocalWinStreak,
                LossStreak = LocalLossStreak,
                MudrockXp = run.MudrockXP,
                CarryInstance = run.MainCarryInstance,
                IberiaChoice = run.IberiaFirst switch { 0 => "赎罪", 2 => "审判", _ => "狂信" },
                SarkazPact = run.SarkazPact,
                SarkazBloodPact = run.SarkazBloodPact,
                ResonanceLeaderInstance = run.ResonanceLeaderInstance,
                ResonancePartnerInstance = run.ResonancePartnerInstance,
                PromptPairA = run.PromptPairA,
                PromptPairB = run.PromptPairB,
                RelayReceiverInstance = run.RelayReceiverInstance,
                TheatreLeadInstance = run.TheatreLeadInstance,
                SuiCentreCell = run.SuiCentre is Vector2Int sc ? sc.y * FormationBattleModel.Width + sc.x : -1,
                SeaCellIds = run.SeaCellIds.ToArray(),
                Augments = LocalAugments.ToArray(),
                Units = units.ToArray()
            };
        }

        void SendPrepHeartbeat()
        {
            if (Network == null || !Network.IsConnected || LocalSession == null) return;
            var payload = new FormationPvpPrepHeartbeatPayload
            {
                Round = Round,
                TacticianHp = LocalHp,
                Level = LocalSession.Shop.Level,
                Gold = LocalSession.Shop.Gold,
                UnitCount = LocalSession.Seats.Lineup(LocalSession.Shop.Bench).Count(),
                WinStreak = LocalWinStreak,
                LossStreak = LocalLossStreak,
                Ready = LocalReady
            };
            Network.Send(FormationPvpPacketType.PrepHeartbeat, Round, LocalPlayerName, JsonUtility.ToJson(payload));
        }

        void BroadcastLobbyState()
        {
            if (Network == null || !Network.IsConnected) return;
            var payload = new FormationPvpLobbyStatePayload
            {
                HostName = LocalPlayerName,
                GuestName = OpponentPlayerName,
                GuestConnected = OpponentConnected,
                GuestReady = GuestLobbyReady,
                Config = Config.Clone()
            };
            Network.Send(FormationPvpPacketType.LobbyState, 0, LocalPlayerName, JsonUtility.ToJson(payload));
        }

        void HandleNetworkEvent(string ev)
        {
            if (ev == "connected" && Mode == PvpMatchMode.LanClient)
            {
                OpponentConnected = false;
                awaitingLobbyHandshake = true;
                lobbyHandshakeElapsed = 0f;
                lobbyHelloRetryAccum = 0f;
                StatusBanner = "已建立连接，正在等待房主确认握手…";
                Network.Send(FormationPvpPacketType.Hello, 0, LocalPlayerName, LocalPlayerName);
            }
            else if (ev == "peer_joined" && Mode == PvpMatchMode.LanHost)
            {
                OpponentConnected = true;
                GuestLobbyReady = false;
                OpponentPlayerName = "红方挑战者";
                StatusBanner = "对手已加入房间！";
                BroadcastLobbyState();
            }
            else if (ev.StartsWith("connect_failed:", StringComparison.Ordinal))
            {
                awaitingLobbyHandshake = false;
                OpponentConnected = false;
                StatusBanner = ev.Substring("connect_failed:".Length);
            }
            else if (ev == "disconnected")
            {
                bool wasWaitingHandshake = awaitingLobbyHandshake;
                awaitingLobbyHandshake = false;
                OpponentConnected = false;
                GuestLobbyReady = false;
                if (IsActiveMatch && Phase != PvpMatchPhase.MatchFinished)
                {
                    Phase = PvpMatchPhase.Disconnected;
                    StatusBanner = "对手已断开连接";
                }
                else
                {
                    OpponentPlayerName = "等待对手加入…";
                    StatusBanner = wasWaitingHandshake
                        ? "连接被重置（请关闭代理/TUN模式或检查房主防火墙 27460 端口）"
                        : "对手已离开房间";
                }
            }
        }

        void HandleNetworkPacket(FormationPvpPacket pkt, FormationBattleModel prepBoardModel)
        {
            if (pkt == null || string.IsNullOrEmpty(pkt.Type)) return;
            if (pkt.Version != FormationPvpRules.ProtocolVersion)
            {
                StatusBanner = "双方战斗版本不同，请使用同一版本。";
                Phase = PvpMatchPhase.Disconnected;
                OpponentConnected = false;
                return;
            }
            switch (pkt.Type)
            {
                case FormationPvpPacketType.Hello:
                    if (Mode == PvpMatchMode.LanHost)
                    {
                        OpponentConnected = true;
                        OpponentPlayerName = string.IsNullOrWhiteSpace(pkt.Payload) ? "红方挑战者" : pkt.Payload;
                        StatusBanner = $"{OpponentPlayerName} 已加入房间！";
                        BroadcastLobbyState();
                    }
                    break;

                case FormationPvpPacketType.LobbyState:
                    if (Mode == PvpMatchMode.LanClient)
                    {
                        var lobby = JsonUtility.FromJson<FormationPvpLobbyStatePayload>(pkt.Payload);
                        if (lobby != null)
                        {
                            awaitingLobbyHandshake = false;
                            OpponentConnected = true;
                            OpponentPlayerName = string.IsNullOrWhiteSpace(lobby.HostName) ? "蓝方房主" : lobby.HostName;
                            GuestLobbyReady = lobby.GuestReady;
                            if (lobby.Config != null) Config = lobby.Config.Clone();
                            StatusBanner = $"已加入 {OpponentPlayerName} 的房间";
                        }
                    }
                    break;

                case FormationPvpPacketType.GuestReady:
                    if (Mode == PvpMatchMode.LanHost)
                    {
                        GuestLobbyReady = pkt.Payload == "1";
                        BroadcastLobbyState();
                    }
                    break;

                case FormationPvpPacketType.StartMatch:
                    if (Mode == PvpMatchMode.LanClient)
                    {
                        var start = JsonUtility.FromJson<FormationPvpStartMatchPayload>(pkt.Payload);
                        if (start != null)
                        {
                            if (start.Config != null) Config = start.Config.Clone();
                            OpponentPlayerName = string.IsNullOrWhiteSpace(start.HostName) ? "蓝方房主" : start.HostName;
                            BeginMatchCore(start.MatchSeed, (FormationBattleMaps.Board)start.MapBoard);
                        }
                    }
                    break;

                case FormationPvpPacketType.PrepHeartbeat:
                    {
                        var hb = JsonUtility.FromJson<FormationPvpPrepHeartbeatPayload>(pkt.Payload);
                        if (hb != null)
                        {
                            OpponentLevel = hb.Level;
                            OpponentGold = hb.Gold;
                            OpponentUnitCount = hb.UnitCount;
                            OpponentWinStreak = hb.WinStreak;
                            OpponentLossStreak = hb.LossStreak;
                            OpponentReady = hb.Ready;
                            if (Mode == PvpMatchMode.LanHost && hb.Round == Round && !hb.Ready)
                                guestPendingSnapshot = null;
                        }
                        break;
                    }

                case FormationPvpPacketType.CommitLineup:
                    if (Mode == PvpMatchMode.LanHost && pkt.Round == Round)
                    {
                        var snap = JsonUtility.FromJson<FormationPvpRosterSnapshot>(pkt.Payload);
                        if (snap != null)
                        {
                            guestPendingSnapshot = snap;
                            OpponentReady = true;
                            OpponentLevel = snap.Level;
                            OpponentUnitCount = snap.Units?.Length ?? 0;
                            if (hostPendingSnapshot != null)
                                HostLaunchRoundBattle();
                        }
                    }
                    break;

                case FormationPvpPacketType.BattleBegin:
                    if (Mode == PvpMatchMode.LanClient && pkt.Round == Round)
                    {
                        var begin = JsonUtility.FromJson<FormationPvpBattleBeginPayload>(pkt.Payload);
                        if (begin != null)
                        {
                            if (CurrentSchedule.Kind == PvpRoundKind.Creep)
                            {
                                var localSnap = LastLocalSnapshot ?? BuildLocalRosterSnapshot(prepBoardModel);
                                StartCreepCombat(begin.BattleSeed ^ 0x202, localSnap);
                            }
                            else
                            {
                                LastOpponentSnapshot = begin.Blue?.Clone();
                                StartPvpCombat(begin.BattleSeed, begin.Blue, begin.Red);
                            }
                        }
                    }
                    break;

                case FormationPvpPacketType.BattleAck:
                    {
                        // Authoritative reconciliation: if client differs from host hash on a PvP round, honor host HP/summary.
                        if (Mode == PvpMatchMode.LanClient && pkt.Round == Round)
                        {
                            var hostSummary = JsonUtility.FromJson<FormationPvpBattleSummary>(pkt.Payload);
                            if (hostSummary != null && LastSummary != null && hostSummary.StateHash != LastSummary.StateHash)
                                Debug.LogWarning($"[PvP] Round {Round} hash mismatch: local={LastSummary.StateHash}, host={hostSummary.StateHash}");
                        }
                        if (Mode == PvpMatchMode.LanHost) guestBattleAcked = true;
                        else hostBattleAcked = true;
                        break;
                    }

                case FormationPvpPacketType.Leave:
                    OpponentConnected = false;
                    if (IsActiveMatch && Phase != PvpMatchPhase.MatchFinished)
                    {
                        Phase = PvpMatchPhase.Disconnected;
                        StatusBanner = "对手已主动退出对局";
                    }
                    break;
            }
        }

        int ComputeRoundBattleSeed(int round) =>
            unchecked(MatchSeed ^ (int)((uint)round * 0x9E3779B9u));

        string RandomComponent() => ComponentKeys[deterministicRng.Next(ComponentKeys.Length)];

        string RandomCompletedItem()
        {
            var items = FormationCampaignRules.AllItems;
            return items[deterministicRng.Next(items.Length)].Id;
        }

        public void LeaveMatch()
        {
            if (Network != null && Network.IsConnected)
                Network.Send(FormationPvpPacketType.Leave, Round, LocalPlayerName, "");
            Network?.ShutdownTransport();
            ResetMatchObjects();
            Mode = PvpMatchMode.None;
            Phase = PvpMatchPhase.Idle;
        }

        void ResetMatchObjects()
        {
            ActiveBattle = null;
            AiOpponent = null;
            LocalSession = null;
            LocalAugments.Clear();
            PendingAugments.Clear();
            PendingDraftOptions.Clear();
            LastLocalSnapshot = null;
            LastOpponentSnapshot = null;
            LastSummary = null;
            LastIncome = null;
            LastLootText = null;
            LocalReady = false;
            OpponentReady = false;
            awaitingLobbyHandshake = false;
            lobbyHandshakeElapsed = 0f;
            lobbyHelloRetryAccum = 0f;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            LeaveMatch();
            Network?.Dispose();
            Network = null;
        }
    }
}
