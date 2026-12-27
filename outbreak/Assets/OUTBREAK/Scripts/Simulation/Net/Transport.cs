using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace Outbreak.Simulation
{
    /// <summary>Carries small packets that may get lost, doubled or mixed up. Everything else is built on top.</summary>
    public interface ITransport : IDisposable
    {
        void Send(int peer, byte[] data, int length);
        /// <summary>Hands over whatever has arrived since the last call. The array is only valid during the call.</summary>
        void Poll(Action<int, byte[], int> packet);
        void Forget(int peer);
        /// <summary>How others would reach this peer, if that is known.</summary>
        string AddressOf(int peer);
        /// <summary>The peer behind an address, making one if need be. -1 if that is no address.</summary>
        int PeerAt(string address);
    }

    /// <summary>
    /// A line that leads to one place only, but can be turned to another one when the host is gone. Nobody has to say where: everybody works it out
    /// from the code of the lobby and the seat of whoever is next.
    /// </summary>
    public interface ITurningLine : ITransport
    {
        /// <summary>From now on this line leads to whoever sits there. Gives the peer to talk to.</summary>
        int Follow(int seat);
        /// <summary>This device sits there itself: others will arrive on this line. The old host stays reachable for a while, in case it was only this device that was cut off.</summary>
        void Take(int seat);
        /// <summary>It was, and it goes back.</summary>
        void Return();
    }

    /// <summary>A network inside one process: for the host's own player, for solo play, and for tests that need a bad connection on demand.</summary>
    public sealed class MemoryNet
    {
        sealed class Flight { public int from, to; public byte[] data; public float at; }
        sealed class Port : ITransport
        {
            public MemoryNet net; public int id; public bool closed;
            public void Send(int peer, byte[] d, int n) { if (!closed) net.Post(id, peer, d, n); }
            public void Poll(Action<int, byte[], int> packet) { if (closed) return; for (int i = 0; i < net.air.Count; i++) { Flight f = net.air[i]; if (f.to != id || f.at > net.time) continue; net.air.RemoveAt(i--); packet(f.from, f.data, f.data.Length); if (closed) return; } }
            public void Forget(int peer) { } public string AddressOf(int peer) => "mem:" + peer; public int PeerAt(string a) => a != null && a.StartsWith("mem:") && int.TryParse(a.Substring(4), out int p) ? p : -1; public void Dispose() { closed = true; }
        }
        readonly List<Flight> air = new List<Flight>(); int ports; float time; Rng rng = new Rng(77);
        /// <summary>One way, in seconds; how much it varies; and the share of packets that never arrive or arrive twice.</summary>
        public float latency, jitter, loss, doubled; public long bytes, packets;
        /// <summary>Ports that are cut off: nothing goes in or out.</summary>
        public readonly HashSet<int> dead = new HashSet<int>();
        public ITransport Open() => new Port { net = this, id = ports++ };
        public void Step(float dt) => time += dt;
        void Post(int from, int to, byte[] d, int n)
        {
            bytes += n; packets++; if (dead.Contains(from) || dead.Contains(to) || loss > 0 && rng.Chance(loss)) return; int copies = doubled > 0 && rng.Chance(doubled) ? 2 : 1;
            while (copies-- > 0) { var c = new byte[n]; Buffer.BlockCopy(d, 0, c, 0, n); float at = time + latency + (jitter > 0 ? rng.Value() * jitter : 0); int k = air.Count; if (jitter <= 0) air.Add(new Flight { from = from, to = to, data = c, at = at }); else { while (k > 0 && air[k - 1].at > at) k--; air.Insert(k, new Flight { from = from, to = to, data = c, at = at }); } }
        }
    }

    /// <summary>Plain UDP. For a local network, and for tests between real processes.</summary>
    public sealed class UdpTransport : ITransport
    {
        public const int DefaultPort = 47809; readonly Socket socket; readonly Dictionary<EndPoint, int> ids = new Dictionary<EndPoint, int>(); readonly Dictionary<int, EndPoint> ends = new Dictionary<int, EndPoint>(); int next = 1; readonly byte[] buffer = new byte[2048]; readonly EndPoint any = new IPEndPoint(IPAddress.Any, 0);
        public int Port => ((IPEndPoint)socket.LocalEndPoint).Port;

        /// <param name="port">0 = whichever is free.</param>
        public UdpTransport(int port = 0)
        {
            socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, ReceiveBufferSize = 1 << 19, SendBufferSize = 1 << 19, EnableBroadcast = true };
            try { socket.Bind(new IPEndPoint(IPAddress.Any, port)); } catch (SocketException) when (port != 0) { socket.Bind(new IPEndPoint(IPAddress.Any, 0)); }
        }
        int Id(EndPoint e) { if (!ids.TryGetValue(e, out int i)) { if (ids.Count > 512) { ids.Clear(); ends.Clear(); } ids[e] = i = next++; ends[i] = e; } return i; }
        public void Send(int peer, byte[] d, int n) { if (ends.TryGetValue(peer, out EndPoint e)) try { socket.SendTo(d, 0, n, SocketFlags.None, e); } catch (SocketException) { } catch (ObjectDisposedException) { } }
        public void Poll(Action<int, byte[], int> packet)
        {
            for (int k = 0; k < 600; k++) { int n; EndPoint from = any; try { if (socket.Available <= 0) return; n = socket.ReceiveFrom(buffer, ref from); } catch (SocketException) { continue; } catch (ObjectDisposedException) { return; } if (n > 0) packet(Id(from), buffer, n); }
        }
        public void Forget(int peer) { if (ends.TryGetValue(peer, out EndPoint e)) { ends.Remove(peer); ids.Remove(e); } }
        public string AddressOf(int peer) => ends.TryGetValue(peer, out EndPoint e) ? e.ToString() : null;
        public int PeerAt(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return -1; string host = address.Trim(); int port = DefaultPort, c = host.LastIndexOf(':'); if (c > 0) { if (!int.TryParse(host.Substring(c + 1), out port) || port < 1 || port > 65535) return -1; host = host.Substring(0, c); }
            return IPAddress.TryParse(host, out IPAddress ip) && ip.AddressFamily == AddressFamily.InterNetwork ? Id(new IPEndPoint(ip, port)) : -1;
        }
        public void Dispose() => socket.Dispose();

        /// <summary>The address of this device on the local network, to read out to a friend.</summary>
        public static string LocalAddress() { try { using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp)) { s.Connect("192.0.2.1", 9); return ((IPEndPoint)s.LocalEndPoint).Address.ToString(); } } catch (SocketException) { return "127.0.0.1"; } }
    }
}
