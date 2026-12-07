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
        public string RoomCode => FormationPvpRoomCode.Encode(LocalLanIp, ListenPort);
        public string StatusText { get; private set; } = "未连接";
        public string LastError { get; private set; }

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
        volatile bool stopRequested;
        volatile bool connected;
        volatile bool connecting;
        volatile bool disposed;

        Func<FormationPvpLanBeacon> beaconProvider;

        public static string DetectLocalLanIpv4()
        {
            try
            {
                string fallback = null;
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    var props = ni.GetIPProperties();
                    foreach (var ua in props.UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("169.254.", StringComparison.Ordinal)) continue;
                        if (ip.StartsWith("192.168.", StringComparison.Ordinal) ||
                            ip.StartsWith("10.", StringComparison.Ordinal) ||
                            ip.StartsWith("172.", StringComparison.Ordinal))
                            return ip;
                        fallback ??= ip;
                    }
                }
                if (!string.IsNullOrEmpty(fallback)) return fallback;
            }
            catch
            {
                // Ignore interface enumeration issues and fall back to loopback.
            }
            return "127.0.0.1";
        }

        public bool StartHost(int preferredPort, Func<FormationPvpLanBeacon> provideBeacon)
        {
            ShutdownTransport();
            stopRequested = false;
            Role = PvpNetworkRole.Host;
            LocalLanIp = DetectLocalLanIpv4();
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
            stopRequested = false;
            Role = PvpNetworkRole.Client;
            LocalLanIp = DetectLocalLanIpv4();
            LastError = null;
            connecting = true;
            StatusText = $"正在连接 {host}:{port}…";

            var thread = new Thread(() => ClientConnectWorker(host, port)) { IsBackground = true, Name = "PvpClientConnect" };
            thread.Start();
            return true;
        }

        void ClientConnectWorker(string host, int port)
        {
            TcpClient client = null;
            try
            {
                client = new TcpClient { NoDelay = true };
                var ar = client.BeginConnect(host, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(ConnectTimeoutMs))
                {
                    client.Close();
                    connecting = false;
                    LastError = $"连接超时（{host}:{port}），请确认房主已开房且在同一局域网";
                    StatusText = LastError;
                    events.Enqueue("connect_failed:" + LastError);
                    return;
                }
                client.EndConnect(ar);
                if (stopRequested || disposed) { client.Close(); return; }

                AttachPeer(client);
                connecting = false;
                StatusText = $"已连接房主 {host}:{port}";
                events.Enqueue("connected");
            }
            catch (Exception ex)
            {
                try { client?.Close(); } catch { }
                connecting = false;
                LastError = $"无法连接到 {host}:{port}：{ex.Message}";
                StatusText = LastError;
                events.Enqueue("connect_failed:" + LastError);
            }
        }

        void HostAcceptLoop()
        {
            while (!stopRequested && !disposed && listener != null)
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
                    if (connected && peerClient != null)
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
                    if (stopRequested || disposed) break;
                    Thread.Sleep(50);
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                    if (stopRequested || disposed) break;
                    Thread.Sleep(50);
                }
            }
        }

        void AttachPeer(TcpClient client)
        {
            lock (sendLock)
            {
                try { peerClient?.Close(); } catch { }
                peerClient = client;
                peerStream = client.GetStream();
                connected = true;
            }
            readThread = new Thread(ReadLoop) { IsBackground = true, Name = "PvpPeerRead" };
            readThread.Start();
        }

        void ReadLoop()
        {
            var header = new byte[4];
            try
            {
                while (!stopRequested && !disposed && connected && peerStream != null)
                {
                    if (!ReadExact(peerStream, header, 4)) break;
                    int len = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
                    if (len <= 0 || len > MaxPacketBytes) break;
                    var body = new byte[len];
                    if (!ReadExact(peerStream, body, len)) break;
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
                bool wasConnected = connected;
                connected = false;
                lock (sendLock)
                {
                    try { peerClient?.Close(); } catch { }
                    peerClient = null;
                    peerStream = null;
                }
                if (wasConnected && !stopRequested && !disposed)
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

        void HostBeaconLoop()
        {
            try
            {
                beaconSender = new UdpClient { EnableBroadcast = true };
                var ep = new IPEndPoint(IPAddress.Broadcast, FormationPvpRules.LanDiscoveryPort);
                while (!stopRequested && !disposed)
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
                            beaconSender.Send(bytes, bytes.Length, ep);
                        }
                    }
                    catch
                    {
                        // Ignore transient broadcast failures (e.g. disconnected adapter).
                    }
                    for (int i = 0; i < 10 && !stopRequested && !disposed; i++) Thread.Sleep(100);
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
            while (!stopRequested && !disposed && discoveryClient != null)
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
            stopRequested = true;
            connected = false;
            connecting = false;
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
            try { discoveryClient?.Close(); } catch { }
            discoveryClient = null;
            while (inbox.TryDequeue(out _)) { }
            while (events.TryDequeue(out _)) { }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            ShutdownTransport();
        }
    }
}
