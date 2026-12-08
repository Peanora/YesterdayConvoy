using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace YesterdayConvoy
{
    public enum PvpNetworkRole
    {
        None = 0,
        Host = 1,
        Client = 2
    }

    public sealed class DiscoveredLanRoom
    {
        public FormationPvpLanBeacon Beacon;
        public string RemoteIp;
        public long LastSeenUtcTicks;
    }

    /// <summary>
    /// Lightweight, dependency-free LAN + Direct-IP/Room-Code TCP transport with UDP LAN room discovery.
    /// All background I/O queues decoded packets onto a ConcurrentQueue drained on Unity's main thread.
    /// </summary>
    public sealed class FormationPvpNetwork : IDisposable
    {
        const int MaxPacketBytes = 1024 * 1024;
        const int ConnectTimeoutMs = 6000;

        public PvpNetworkRole Role { get; private set; } = PvpNetworkRole.None;
        public int ListenPort { get; private set; }
        public string LocalLanIp { get; private set; } = "127.0.0.1";
        public string[] CandidateLanIps { get; private set; } = Array.Empty<string>();
        public string RoomCode => FormationPvpRoomCode.Encode(LocalLanIp, ListenPort);
        public string StatusText { get; private set; } = "未连接";
        public string LastError { get; private set; }
        public volatile bool AllowLobbyReaccept;

        public bool IsConnected => !disposed && connected;
        public bool IsConnecting => !disposed && connecting;
        public bool IsHosting => !disposed && Role == PvpNetworkRole.Host && listener != null;

        readonly ConcurrentQueue<FormationPvpPacket> inbox = new ConcurrentQueue<FormationPvpPacket>();
        readonly ConcurrentQueue<string> events = new ConcurrentQueue<string>();
        readonly ConcurrentDictionary<string, DiscoveredLanRoom> lanRooms = new ConcurrentDictionary<string, DiscoveredLanRoom>(StringComparer.Ordinal);
        readonly object sendLock = new object();

        TcpListener listener;
        TcpClient peerClient;
        NetworkStream peerStream;
        UdpClient discoveryClient;
        UdpClient beaconSender;
        Thread acceptThread;
        Thread readThread;
        Thread discoveryThread;
        Thread beaconThread;
        volatile bool transportStopped;
        volatile bool discoveryStopped;
        volatile bool connected;
        volatile bool connecting;
        volatile bool disposed;
        int connectionGen;

        Func<FormationPvpLanBeacon> beaconProvider;

        static readonly string[] VirtualAdapterHints =
        {
            "wsl", "hyper-v", "vethernet", "vmware", "virtualbox", "vbox",
            "clash", "mihomo", "meta", "sing-box", "singbox", "wintun", "bluetooth", "teredo", "isatap"
        };

        static readonly string[] VpnLanHints =
        {
            "radmin", "zerotier", "tailscale", "wireguard", "hamachi", "easytier", "n2n"
        };

        public static string[] DetectCandidateLanIpv4s()
        {
            var ranked = new List<(int Score, string Ip)>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    string label = ((ni.Name ?? "") + " " + (ni.Description ?? "")).ToLowerInvariant();
                    bool isVirtualNoise = VirtualAdapterHints.Any(h => label.Contains(h));
                    bool isVpnLan = VpnLanHints.Any(h => label.Contains(h));
                    var props = ni.GetIPProperties();
                    bool hasGateway = props.GatewayAddresses != null && props.GatewayAddresses.Any(g =>
                        g?.Address != null && g.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.Any.Equals(g.Address));

                    foreach (var ua in props.UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("127.", StringComparison.Ordinal) ||
                            ip.StartsWith("169.254.", StringComparison.Ordinal) ||
                            ip.StartsWith("198.18.", StringComparison.Ordinal) ||
                            ip.StartsWith("198.19.", StringComparison.Ordinal))
                            continue;

                        int score = 0;
                        bool isPhysical = ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                                          ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet;
                        if (isPhysical && hasGateway && !isVirtualNoise) score += 100;
                        else if (isVpnLan) score += 80;
                        else if (hasGateway && !isVirtualNoise) score += 70;
                        else if (!isVirtualNoise) score += 40;
                        else score += 5;

                        if (ip.StartsWith("192.168.", StringComparison.Ordinal) ||
                            ip.StartsWith("10.", StringComparison.Ordinal) ||
                            ip.StartsWith("172.", StringComparison.Ordinal) ||
                            ip.StartsWith("26.", StringComparison.Ordinal) ||
                            ip.StartsWith("100.", StringComparison.Ordinal))
                            score += 15;

                        ranked.Add((score, ip));
                    }
                }
            }
            catch
            {
                // Ignore interface enumeration issues.
            }

            var ordered = ranked
                .OrderByDescending(x => x.Score)
                .Select(x => x.Ip)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            return ordered.Length > 0 ? ordered : new[] { "127.0.0.1" };
        }

        public static string DetectLocalLanIpv4()
        {
            var candidates = DetectCandidateLanIpv4s();
            return candidates.Length > 0 ? candidates[0] : "127.0.0.1";
        }

        public void SelectLocalLanIp(string ip)
        {
            if (!string.IsNullOrWhiteSpace(ip) && IPAddress.TryParse(ip.Trim(), out _))
                LocalLanIp = ip.Trim();
        }

        public void CycleLocalLanIp()
        {
            if (CandidateLanIps == null || CandidateLanIps.Length <= 1) return;
            int idx = Array.IndexOf(CandidateLanIps, LocalLanIp);
            LocalLanIp = CandidateLanIps[(idx + 1 + CandidateLanIps.Length) % CandidateLanIps.Length];
        }

        public bool StartHost(int preferredPort, Func<FormationPvpLanBeacon> provideBeacon)
        {
            ShutdownTransport();
            transportStopped = false;
            Role = PvpNetworkRole.Host;
            CandidateLanIps = DetectCandidateLanIpv4s();
            LocalLanIp = CandidateLanIps[0];
            beaconProvider = provideBeacon;
            LastError = null;

            int[] candidates = preferredPort > 0
                ? new[] { preferredPort, preferredPort + 1, preferredPort + 2, preferredPort + 3, 0 }
                : new[] { 0 };

            Exception lastEx = null;
            foreach (int p in candidates)
            {
                try
                {
                    var tcp = new TcpListener(IPAddress.Any, p);
                    tcp.Server.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                    tcp.Start(2);
                    listener = tcp;
                    ListenPort = ((IPEndPoint)tcp.LocalEndpoint).Port;
                    lastEx = null;
                    break;
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                }
            }

            if (listener == null)
            {
                LastError = "无法开启房主监听端口：" + (lastEx?.Message ?? "端口被占用");
                StatusText = LastError;
                Role = PvpNetworkRole.None;
                return false;
            }

            StatusText = $"等待对手加入 · 房间码 {RoomCode}";
            acceptThread = new Thread(HostAcceptLoop) { IsBackground = true, Name = "PvpHostAccept" };
            acceptThread.Start();

            if (provideBeacon != null)
            {
                beaconThread = new Thread(HostBeaconLoop) { IsBackground = true, Name = "PvpHostBeacon" };
                beaconThread.Start();
            }
            return true;
        }

        public void StartLanDiscovery()
        {
            if (disposed || discoveryClient != null) return;
            try
            {
                discoveryStopped = false;
                var udp = new UdpClient();
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, FormationPvpRules.LanDiscoveryPort));
                udp.Client.ReceiveTimeout = 500;
                discoveryClient = udp;
                discoveryThread = new Thread(LanDiscoveryLoop) { IsBackground = true, Name = "PvpLanDiscovery" };
                discoveryThread.Start();
            }
            catch
            {
                // Discovery is optional; direct room code / IP connect still works.
            }
        }

        public DiscoveredLanRoom[] GetDiscoveredRooms()
        {
            long cutoff = DateTime.UtcNow.AddSeconds(-4.5).Ticks;
            var result = new List<DiscoveredLanRoom>();
            foreach (var pair in lanRooms.ToArray())
            {
                if (pair.Value.LastSeenUtcTicks < cutoff)
                {
                    lanRooms.TryRemove(pair.Key, out _);
                    continue;
                }
                result.Add(pair.Value);
            }
            result.Sort((a, b) => string.CompareOrdinal(a.RemoteIp, b.RemoteIp));
            return result.ToArray();
        }

        public bool Connect(string roomCodeOrAddress, int defaultPort = FormationPvpRules.DefaultPort)
        {
            if (!FormationPvpRoomCode.TryDecode(roomCodeOrAddress, defaultPort, out string host, out int port))
            {
                LastError = "房间码或 IP 格式无效（示例：192.168.1.5:27460 或 YC-C0A80105-6B44）";
                StatusText = LastError;
                return false;
            }
            ShutdownTransport();
            transportStopped = false;
            Role = PvpNetworkRole.Client;
            CandidateLanIps = DetectCandidateLanIpv4s();
            LocalLanIp = CandidateLanIps[0];
            LastError = null;
            connecting = true;
            StatusText = $"正在连接 {host}:{port}…";

            int attemptGen = Interlocked.Increment(ref connectionGen);
            var thread = new Thread(() => ClientConnectWorker(host, port, attemptGen)) { IsBackground = true, Name = "PvpClientConnect" };
            thread.Start();
            return true;
        }

        void ClientConnectWorker(string host, int port, int attemptGen)
        {
            TcpClient client = null;
            try
            {
                client = new TcpClient { NoDelay = true };
                var ar = client.BeginConnect(host, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(ConnectTimeoutMs))
                {
                    client.Close();
                    if (attemptGen != connectionGen) return;
                    connecting = false;
                    LastError = $"连接超时（{host}:{port}），请确认房主防火墙放行 27460 端口且未开启校园网隔离";
                    StatusText = LastError;
                    events.Enqueue("connect_failed:" + LastError);
                    return;
                }
                client.EndConnect(ar);
                if (transportStopped || disposed || attemptGen != connectionGen) { client.Close(); return; }

                AttachPeer(client);
                connecting = false;
                StatusText = $"已建立 TCP 连接 {host}:{port}，正在等待房主握手…";
                events.Enqueue("connected");
            }
            catch (Exception ex)
            {
                try { client?.Close(); } catch { }
                if (attemptGen != connectionGen) return;
                connecting = false;
                LastError = $"无法连接到 {host}:{port}：{ex.Message}";
                StatusText = LastError;
                events.Enqueue("connect_failed:" + LastError);
            }
        }

        void HostAcceptLoop()
        {
            while (!transportStopped && !disposed && listener != null)
            {
                try
                {
                    if (!listener.Pending())
                    {
                        Thread.Sleep(40);
                        continue;
                    }
                    var incoming = listener.AcceptTcpClient();
                    incoming.NoDelay = true;
                    if (connected && peerClient != null && !AllowLobbyReaccept)
                    {
                        try { incoming.Close(); } catch { }
                        continue;
                    }
                    AttachPeer(incoming);
                    StatusText = "对手已连接";
                    events.Enqueue("peer_joined");
                }
                catch (SocketException)
                {
                    if (transportStopped || disposed) break;
                    Thread.Sleep(50);
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                    if (transportStopped || disposed) break;
                    Thread.Sleep(50);
                }
            }
        }

        void AttachPeer(TcpClient client)
        {
            NetworkStream stream;
            int myGen = Interlocked.Increment(ref connectionGen);
            lock (sendLock)
            {
                try { peerStream?.Close(); } catch { }
                try { peerClient?.Close(); } catch { }
                peerClient = client;
                stream = client.GetStream();
                peerStream = stream;
                connected = true;
            }
            readThread = new Thread(() => ReadLoop(client, stream, myGen)) { IsBackground = true, Name = "PvpPeerRead" };
            readThread.Start();
        }

        void ReadLoop(TcpClient myClient, NetworkStream myStream, int myGen)
        {
            var header = new byte[4];
            try
            {
                while (!transportStopped && !disposed && myGen == connectionGen && connected && myStream != null)
                {
                    if (!ReadExact(myStream, header, 4)) break;
                    int len = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
                    if (len <= 0 || len > MaxPacketBytes) break;
                    var body = new byte[len];
                    if (!ReadExact(myStream, body, len)) break;
                    string json = Encoding.UTF8.GetString(body);
                    var packet = JsonUtility.FromJson<FormationPvpPacket>(json);
                    if (packet != null && !string.IsNullOrEmpty(packet.Type))
                        inbox.Enqueue(packet);
                }
            }
            catch
            {
                // Socket closed or reset.
            }
            finally
            {
                bool isCurrent = myGen == connectionGen;
                bool wasConnected = isCurrent && connected;
                if (isCurrent)
                {
                    connected = false;
                    lock (sendLock)
                    {
                        if (peerClient == myClient)
                        {
                            peerClient = null;
                            peerStream = null;
                        }
                    }
                }
                try { myStream?.Close(); } catch { }
                try { myClient?.Close(); } catch { }
                if (wasConnected && !transportStopped && !disposed)
                {
                    StatusText = "对手已断开连接";
                    events.Enqueue("disconnected");
                }
            }
        }

        static bool ReadExact(NetworkStream stream, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0) return false;
                offset += read;
            }
            return true;
        }

        static IPEndPoint[] CollectSubnetBroadcastEndpoints(int port)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            var list = new List<IPEndPoint> { new IPEndPoint(IPAddress.Broadcast, port) };
            set.Add(IPAddress.Broadcast.ToString());
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork || ua.IPv4Mask == null) continue;
                        byte[] ipBytes = ua.Address.GetAddressBytes();
                        byte[] maskBytes = ua.IPv4Mask.GetAddressBytes();
                        if (ipBytes.Length != 4 || maskBytes.Length != 4) continue;
                        byte[] bcBytes = new byte[4];
                        for (int i = 0; i < 4; i++) bcBytes[i] = (byte)(ipBytes[i] | ~maskBytes[i]);
                        var bcIp = new IPAddress(bcBytes);
                        if (set.Add(bcIp.ToString()))
                            list.Add(new IPEndPoint(bcIp, port));
                    }
                }
            }
            catch
            {
                // Fallback to limited broadcast only.
            }
            return list.ToArray();
        }

        void HostBeaconLoop()
        {
            try
            {
                beaconSender = new UdpClient { EnableBroadcast = true };
                var endpoints = CollectSubnetBroadcastEndpoints(FormationPvpRules.LanDiscoveryPort);
                while (!transportStopped && !disposed)
                {
                    try
                    {
                        var beacon = beaconProvider?.Invoke();
                        if (beacon != null)
                        {
                            beacon.HostIp = LocalLanIp;
                            beacon.Port = ListenPort;
                            beacon.SentUtcTicks = DateTime.UtcNow.Ticks;
                            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(beacon));
                            for (int e = 0; e < endpoints.Length; e++)
                            {
                                try { beaconSender.Send(bytes, bytes.Length, endpoints[e]); } catch { }
                            }
                        }
                    }
                    catch
                    {
                        // Ignore transient broadcast failures (e.g. disconnected adapter).
                    }
                    for (int i = 0; i < 10 && !transportStopped && !disposed; i++) Thread.Sleep(100);
                }
            }
            catch
            {
                // Broadcast socket unavailable.
            }
            finally
            {
                try { beaconSender?.Close(); } catch { }
                beaconSender = null;
            }
        }

        void LanDiscoveryLoop()
        {
            var remote = new IPEndPoint(IPAddress.Any, 0);
            while (!discoveryStopped && !disposed && discoveryClient != null)
            {
                try
                {
                    byte[] data = discoveryClient.Receive(ref remote);
                    if (data == null || data.Length == 0) continue;
                    string json = Encoding.UTF8.GetString(data);
                    var beacon = JsonUtility.FromJson<FormationPvpLanBeacon>(json);
                    if (beacon == null || beacon.Version != FormationPvpRules.ProtocolVersion || beacon.Port <= 0) continue;
                    string ip = remote.Address.ToString();
                    string key = $"{ip}:{beacon.Port}";
                    lanRooms[key] = new DiscoveredLanRoom
                    {
                        Beacon = beacon,
                        RemoteIp = ip,
                        LastSeenUtcTicks = DateTime.UtcNow.Ticks
                    };
                }
                catch (SocketException)
                {
                    // ReceiveTimeout or closed
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                    Thread.Sleep(50);
                }
            }
        }

        public bool Send(string type, int round, string sender, string payloadJson = null) =>
            Send(new FormationPvpPacket
            {
                Version = FormationPvpRules.ProtocolVersion,
                Type = type,
                Round = round,
                Sender = sender,
                Payload = payloadJson ?? string.Empty
            });

        public bool Send(FormationPvpPacket packet)
        {
            if (disposed || !connected || packet == null) return false;
            try
            {
                byte[] framed = FormationPvpRoomCode.FramePacket(packet);
                lock (sendLock)
                {
                    if (!connected || peerStream == null) return false;
                    peerStream.Write(framed, 0, framed.Length);
                    peerStream.Flush();
                }
                return true;
            }
            catch
            {
                connected = false;
                events.Enqueue("disconnected");
                return false;
            }
        }

        public void Drain(Action<FormationPvpPacket> onPacket, Action<string> onEvent = null)
        {
            while (events.TryDequeue(out string ev)) onEvent?.Invoke(ev);
            while (inbox.TryDequeue(out var pkt)) onPacket?.Invoke(pkt);
        }

        public void ShutdownTransport()
        {
            transportStopped = true;
            Interlocked.Increment(ref connectionGen);
            connected = false;
            connecting = false;
            AllowLobbyReaccept = false;
            Role = PvpNetworkRole.None;
            try { listener?.Stop(); } catch { }
            listener = null;
            lock (sendLock)
            {
                try { peerStream?.Close(); } catch { }
                try { peerClient?.Close(); } catch { }
                peerStream = null;
                peerClient = null;
            }
            try { beaconSender?.Close(); } catch { }
            beaconSender = null;
            while (inbox.TryDequeue(out _)) { }
            while (events.TryDequeue(out _)) { }
        }

        public void StopLanDiscovery()
        {
            discoveryStopped = true;
            try { discoveryClient?.Close(); } catch { }
            discoveryClient = null;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            ShutdownTransport();
            StopLanDiscovery();
        }
    }
}
