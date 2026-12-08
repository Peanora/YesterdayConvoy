using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using UnityEngine;

namespace YesterdayConvoy
{
    [Serializable]
    public sealed class FormationPvpConfig
    {
        public string RoomName = "昨日圆车 · 双人对决";
        public int MapBoard = (int)FormationBattleMaps.Board.Canyon;
        public bool RandomMap = false;
        public int StartingHp = FormationPvpRules.DefaultStartingHp;
        public int PrepSeconds = FormationPvpRules.DefaultPrepSeconds; // 0 = unlimited wait for both ready
        public int StartingGold = FormationPvpRules.DefaultStartingGold;

        public FormationPvpConfig Clone() => new FormationPvpConfig
        {
            RoomName = RoomName,
            MapBoard = MapBoard,
            RandomMap = RandomMap,
            StartingHp = StartingHp,
            PrepSeconds = PrepSeconds,
            StartingGold = StartingGold
        };
    }

    [Serializable]
    public sealed class FormationPvpUnitSnapshot
    {
        public int Instance;
        public string CardId;
        public string ArtId;
        public string Name;
        public int Star = 1;
        public float SpawnX;
        public float SpawnY;
        public string[] Items = Array.Empty<string>();
        public int TalulahCost = 3;
        public bool TalulahEnhanced;
        public int WisadelSkill = 3;
        public int RiftbeastLayers;
        public int ExpeditionStacks;

        public FormationPvpUnitSnapshot Clone() => new FormationPvpUnitSnapshot
        {
            Instance = Instance,
            CardId = CardId,
            ArtId = ArtId,
            Name = Name,
            Star = Star,
            SpawnX = SpawnX,
            SpawnY = SpawnY,
            Items = Items != null ? (string[])Items.Clone() : Array.Empty<string>(),
            TalulahCost = TalulahCost,
            TalulahEnhanced = TalulahEnhanced,
            WisadelSkill = WisadelSkill,
            RiftbeastLayers = RiftbeastLayers,
            ExpeditionStacks = ExpeditionStacks
        };
    }

    [Serializable]
    public sealed class FormationPvpSynergyEntry
    {
        public string Id;
        public int Count;
        public int ActiveTier;
    }

    [Serializable]
    public sealed class FormationPvpRosterSnapshot
    {
        public string PlayerName = "指挥官";
        public int Side; // 0 = Blue (Host), 1 = Red (Guest)
        public int Round = 1;
        public int Level = 3;
        public int Gold = 6;
        public int TacticianHp = 100;
        public int WinStreak;
        public int LossStreak;
        public int MudrockXp;
        public int CarryInstance;
        public string IberiaChoice = "狂信";
        public int SarkazPact;
        public bool SarkazBloodPact = true;
        public int ResonanceLeaderInstance;
        public int ResonancePartnerInstance;
        public int PromptPairA;
        public int PromptPairB;
        public int RelayReceiverInstance;
        public int TheatreLeadInstance;
        public int SuiCentreCell = -1;
        public int[] SeaCellIds = Array.Empty<int>();
        public string[] Augments = Array.Empty<string>();
        public FormationPvpUnitSnapshot[] Units = Array.Empty<FormationPvpUnitSnapshot>();
        public FormationPvpSynergyEntry[] Synergies = Array.Empty<FormationPvpSynergyEntry>();

        public FormationPvpRosterSnapshot Clone()
        {
            var copy = new FormationPvpRosterSnapshot
            {
                PlayerName = PlayerName,
                Side = Side,
                Round = Round,
                Level = Level,
                Gold = Gold,
                TacticianHp = TacticianHp,
                WinStreak = WinStreak,
                LossStreak = LossStreak,
                MudrockXp = MudrockXp,
                CarryInstance = CarryInstance,
                IberiaChoice = IberiaChoice,
                SarkazPact = SarkazPact,
                SarkazBloodPact = SarkazBloodPact,
                ResonanceLeaderInstance = ResonanceLeaderInstance,
                ResonancePartnerInstance = ResonancePartnerInstance,
                PromptPairA = PromptPairA,
                PromptPairB = PromptPairB,
                RelayReceiverInstance = RelayReceiverInstance,
                TheatreLeadInstance = TheatreLeadInstance,
                SuiCentreCell = SuiCentreCell,
                SeaCellIds = SeaCellIds != null ? (int[])SeaCellIds.Clone() : Array.Empty<int>(),
                Augments = Augments != null ? (string[])Augments.Clone() : Array.Empty<string>(),
                Units = new FormationPvpUnitSnapshot[Units?.Length ?? 0],
                Synergies = new FormationPvpSynergyEntry[Synergies?.Length ?? 0]
            };
            for (int i = 0; i < copy.Units.Length; i++) copy.Units[i] = Units[i]?.Clone();
            for (int i = 0; i < copy.Synergies.Length; i++)
            {
                if (Synergies[i] != null)
                    copy.Synergies[i] = new FormationPvpSynergyEntry { Id = Synergies[i].Id, Count = Synergies[i].Count, ActiveTier = Synergies[i].ActiveTier };
            }
            return copy;
        }
    }

    [Serializable]
    public sealed class FormationPvpBattleSummary
    {
        public int Round;
        public int BattleSeed;
        public int WinnerSide; // 0 = Blue, 1 = Red, -1 = Draw
        public int BlueRemaining;
        public int RedRemaining;
        public int DamageToBlue;
        public int DamageToRed;
        public float DurationSeconds;
        public bool OvertimeTriggered;
        public string StateHash;
    }

    [Serializable]
    public sealed class FormationPvpLobbyStatePayload
    {
        public string HostName;
        public string GuestName;
        public bool GuestConnected;
        public bool GuestReady;
        public FormationPvpConfig Config;
    }

    [Serializable]
    public sealed class FormationPvpStartMatchPayload
    {
        public int MatchSeed;
        public int MapBoard;
        public string HostName;
        public string GuestName;
        public FormationPvpConfig Config;
    }

    [Serializable]
    public sealed class FormationPvpPrepHeartbeatPayload
    {
        public int Round;
        public int TacticianHp;
        public int Level;
        public int Gold;
        public int UnitCount;
        public int WinStreak;
        public int LossStreak;
        public bool Ready;
    }

    [Serializable]
    public sealed class FormationPvpBattleBeginPayload
    {
        public int Round;
        public int BattleSeed;
        public FormationPvpRosterSnapshot Blue;
        public FormationPvpRosterSnapshot Red;
    }

    [Serializable]
    public sealed class FormationPvpPacket
    {
        public int Version = FormationPvpRules.ProtocolVersion;
        public string Type;
        public int Round;
        public string Sender;
        public string Payload;
    }

    [Serializable]
    public sealed class FormationPvpLanBeacon
    {
        public int Version = FormationPvpRules.ProtocolVersion;
        public string RoomName;
        public string HostName;
        public string HostIp;
        public int Port;
        public int MapBoard;
        public int StartingHp;
        public int PrepSeconds;
        public int PlayerCount;
        public long SentUtcTicks;
    }

    public static class FormationPvpPacketType
    {
        public const string Hello = "hello";
        public const string LobbyState = "lobby_state";
        public const string GuestReady = "guest_ready";
        public const string StartMatch = "start_match";
        public const string PrepHeartbeat = "prep_heartbeat";
        public const string CommitLineup = "commit_lineup";
        public const string BattleBegin = "battle_begin";
        public const string BattleAck = "battle_ack";
        public const string RematchRequest = "rematch_request";
        public const string Leave = "leave";
    }

    /// <summary>
    /// Encodes/decodes compact room codes from IPv4 + Port (e.g. "YC-C0A80105-6B44")
    /// and also accepts direct "IP:Port" or plain IP addresses for frictionless friend connections.
    /// </summary>
    public static class FormationPvpRoomCode
    {
        const string Prefix = "YC-";

        public static string Encode(string ipv4, int port)
        {
            if (string.IsNullOrWhiteSpace(ipv4) || !IPAddress.TryParse(ipv4.Trim(), out var ip))
                return $"{ipv4}:{port}";
            byte[] bytes = ip.GetAddressBytes();
            if (bytes.Length != 4) return $"{ipv4}:{port}";
            uint packedIp = ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];
            ushort packedPort = (ushort)Mathf.Clamp(port, 1, 65535);
            return $"{Prefix}{packedIp:X8}-{packedPort:X4}";
        }

        public static bool TryDecode(string input, int defaultPort, out string host, out int port)
        {
            host = null;
            port = defaultPort;
            if (string.IsNullOrWhiteSpace(input)) return false;
            string trimmed = input.Trim();

            if (trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
            {
                string body = trimmed.Substring(Prefix.Length).Trim();
                string[] parts = body.Split('-');
                if (parts.Length >= 1 && parts[0].Length == 8 &&
                    uint.TryParse(parts[0], System.Globalization.NumberStyles.HexNumber, null, out uint packedIp))
                {
                    host = $"{(packedIp >> 24) & 0xFF}.{(packedIp >> 16) & 0xFF}.{(packedIp >> 8) & 0xFF}.{packedIp & 0xFF}";
                    if (parts.Length >= 2 && ushort.TryParse(parts[1], System.Globalization.NumberStyles.HexNumber, null, out ushort parsedPort) && parsedPort > 0)
                        port = parsedPort;
                    return true;
                }
                return false;
            }

            if (trimmed.Contains(":"))
            {
                int colon = trimmed.LastIndexOf(':');
                string h = trimmed.Substring(0, colon).Trim();
                string pStr = trimmed.Substring(colon + 1).Trim();
                if (!string.IsNullOrEmpty(h) && int.TryParse(pStr, out int parsedPort) && parsedPort > 0 && parsedPort <= 65535)
                {
                    host = h;
                    port = parsedPort;
                    return true;
                }
                return false;
            }

            if (IPAddress.TryParse(trimmed, out _) || string.Equals(trimmed, "localhost", StringComparison.OrdinalIgnoreCase))
            {
                host = trimmed;
                port = defaultPort;
                return true;
            }

            return false;
        }

        public static byte[] FramePacket(FormationPvpPacket packet)
        {
            string json = JsonUtility.ToJson(packet);
            byte[] payload = Encoding.UTF8.GetBytes(json);
            byte[] framed = new byte[4 + payload.Length];
            int len = payload.Length;
            framed[0] = (byte)((len >> 24) & 0xFF);
            framed[1] = (byte)((len >> 16) & 0xFF);
            framed[2] = (byte)((len >> 8) & 0xFF);
            framed[3] = (byte)(len & 0xFF);
            Buffer.BlockCopy(payload, 0, framed, 4, payload.Length);
            return framed;
        }
    }
}
