using System;
using System.Collections.Generic;
using Outbreak.Simulation;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;

namespace Outbreak
{
    /// <summary>Carries the game's packets through Unity Relay, so that nobody has to open a port or show an address. Order and loss are handled by the game's own channel above it.</summary>
    public sealed class RelayLine : ITransport
    {
        NetworkDriver driver; readonly bool host; readonly Dictionary<int, NetworkConnection> peers = new Dictionary<int, NetworkConnection>(); readonly Dictionary<NetworkConnection, int> ids = new Dictionary<NetworkConnection, int>(); int next = 1; readonly byte[] buffer = new byte[1400]; bool ready; public string Error { get; private set; } = "";

        public RelayLine(RelayServerData relay, bool host)
        {
            this.host = host; var settings = new NetworkSettings(Allocator.Temp); settings.WithRelayParameters(ref relay); settings.WithNetworkConfigParameters(disconnectTimeoutMS: 20000, heartbeatTimeoutMS: 500, receiveQueueCapacity: 1024, sendQueueCapacity: 1024); driver = NetworkDriver.Create(settings);
            if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0) { Error = "The relay could not be reached."; return; } if (host) { if (driver.Listen() != 0) Error = "The relay did not take the lobby."; } else Add(driver.Connect(relay.Endpoint)); ready = true;
        }
        int Add(NetworkConnection c) { int id = next++; peers[id] = c; ids[c] = id; return id; }

        public void Send(int peer, byte[] data, int length)
        {
            if (!ready || !peers.TryGetValue(peer, out NetworkConnection c) || driver.GetConnectionState(c) != NetworkConnection.State.Connected || driver.BeginSend(c, out DataStreamWriter w, length) != 0) return;       // lost, as on any bad line: the channel sends again
            w.WriteBytes(new Span<byte>(data, 0, length)); driver.EndSend(w);
        }
        public void Poll(Action<int, byte[], int> packet)
        {
            if (!ready) return; driver.ScheduleUpdate().Complete(); if (host) for (NetworkConnection c = driver.Accept(); c != default; c = driver.Accept()) Add(c);
            for (NetworkEvent.Type e; (e = driver.PopEvent(out NetworkConnection c, out DataStreamReader r)) != NetworkEvent.Type.Empty;)
            {
                if (!ids.TryGetValue(c, out int id)) continue; if (e == NetworkEvent.Type.Data) { int n = r.Length; if (n > buffer.Length) continue; r.ReadBytes(new Span<byte>(buffer, 0, n)); packet(id, buffer, n); if (!ready) return; } else if (e == NetworkEvent.Type.Disconnect) { ids.Remove(c); peers.Remove(id); if (!host) Error = "The connection to the lobby was lost."; }
            }
            driver.ScheduleFlushSend().Complete();
        }
        public void Forget(int peer) { if (!ready || !peers.TryGetValue(peer, out NetworkConnection c)) return; peers.Remove(peer); ids.Remove(c); driver.Disconnect(c); }
        public string AddressOf(int peer) => null; public int PeerAt(string address) => -1;      // guests never learn each other's addresses
        public void Dispose() { if (!driver.IsCreated) return; ready = false; foreach (NetworkConnection c in peers.Values) driver.Disconnect(c); driver.ScheduleUpdate().Complete(); driver.Dispose(); }
    }
}
