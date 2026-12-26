using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Outbreak.Simulation;

/// <summary>A player without a headset, in a process of its own: walks about, picks things up, throws them. For testing the network for real.</summary>
static class Net
{
    public static void Run(string[] a)
    {
        bool host = a[1] == "host"; string name = host ? "HOST" : a[4], code = a[3]; float seconds = float.Parse(a[^1]); var me = new Identity { name = name, account = "acc-" + name }; var line = new UdpTransport(host ? int.Parse(a[2]) : 0); GameSession g = host ? GameSession.Open(line, me, new MatchRules(), false, code) : GameSession.Join(line, a[2], code, me);
        var clock = Stopwatch.StartNew(); double last = 0; Vec3 at = Vec3.Zero; float yaw = 0; bool placed = false; PathFinder finder = null; var path = new List<int>(); int step = 0; var rng = new Rng((uint)name.GetHashCode()); var legs = new PathAgent(); int events = 0, starts = 0, warps = 0; string was = ""; float worst = 0, behind = 0; int frames = 0; NavGraph nav = MatchWorld.Graph("site09"); float say = 5;
        void Log(string s) => Console.WriteLine($"{clock.Elapsed.TotalSeconds,6:0.0} {name,-6} {s}"); g.Client.Happened += e => events++; g.Client.MatchStarted += () => { starts++; Log("match started, seat " + g.Client.Seat); }; g.Client.Warped += (p, y) => { at = p; yaw = y; placed = true; path.Clear(); warps++; };
        while (clock.Elapsed.TotalSeconds < seconds && g.Status != SessionStatus.Ended)
        {
            double now = clock.Elapsed.TotalSeconds; float dt = (float)(now - last); last = now; worst = Math.Max(worst, dt); Actor mine = g.Client.Me; Vec3 v = Vec3.Zero;
            if (mine != null && placed && mine.Up)
            {
                if (step >= path.Count) { finder ??= new PathFinder(nav); int from = nav.Nearest(at, 3, 2, 3), to = rng.Range(0, nav.nodes.Length); path.Clear(); step = 0; if (from >= 0) finder.Find(from, to, legs, path); if (rng.Chance(0.3f)) g.Client.Send(new Command { kind = CommandKind.Noise, target = -1, value = 6 }); }
                if (step < path.Count) { Vec3 goal = nav.nodes[path[step]].position + Vec3.Up * 0.85f; Vec3 d = goal - at; float len = d.Length; if (len < 0.1f) step++; else { v = d * (Math.Min(3.4f, len / Math.Max(dt, 0.001f)) / len); at += v * dt; } }
                foreach (Item i in g.Client.State.items) if (i.where == ItemWhere.World && Vec3.Distance(i.position, at) < 0.8f && mine.item1 < 0 && frames % 40 == 0) { g.Client.Send(new Command { kind = CommandKind.Take, target = i.index, hand = 1 }); break; }
                if (mine.item1 >= 0 && rng.Chance(dt * 0.1f)) g.Client.Send(new Command { kind = CommandKind.Throw, target = -1, hand = 1, direction = new Vec3(0, 3, 3) });
            }
            Pose p = Pose.At(at, yaw); p.velocity = v; g.Update(dt, p); string s = g.Status + (g.IsHost ? " as host" : "") + " with " + g.Client.Lobby.seats.Count(x => x.taken && x.connected); if (s != was) { was = s; Log(s); } if (g.Status == SessionStatus.Online && g.Client.Lobby.phase == LobbyPhase.Gathering && g.Client.Lobby.Count >= 8 && !g.Client.Lobby.seats[g.Client.Seat].ready && frames % 60 == 0) g.Client.SetReady(true); if (g.Client.State != null) behind += (g.Client.Behind - behind) * 0.02f; frames++;
            if (now > say) { say += 10; if (g.Client.State != null) Log($"clock {g.Client.State.clock:0} tasks {g.Client.State.finished} {g.Client.State.phase} me {mine?.life} {mine?.team} at {at} rtt {g.Client.Rtt * 1000:0} ms behind {behind * 1000:0} ms events {events} warps {warps}"); }
            System.Threading.Thread.Sleep(8);
        }
        Log($"end: {g.Status} {g.Ended} starts {starts} events {events} warps {warps} worst frame {worst * 1000:0} ms"); g.Leave();
    }
}
