using System;
using System.Collections.Generic;
using System.Linq;
using Outbreak.Simulation;

/// <summary>Missions, assignments and arenas without a headset: the understudy plays them, and says where it gets stuck.</summary>
static class Alone
{
    public static (Match m, List<string> log) One(SoloPlan plan, bool brave, float limit, Action<Match> watch = null, float hz = 30, float patience = 150)
    {
        MatchRules rules = MatchRules.For(plan.mode); rules.level = plan.level; rules.botSkill = Hardness.Of(plan.difficulty).skill; var m = new Match(rules, null, plan.seed); plan.Attach(m); Actor a = m.Join(0, "YOU", true); a.connected = true; m.Begin(Array.Empty<int>()); var u = new Understudy(m, a); m.brains[0] = u; u.Placed(a.pose.head, a.pose.headRot.Yaw);
        var log = new List<string>(); string order = ""; int beat = -1; float since = 0; while (!m.Over && m.time < limit)
        {
            if (brave) { a.health = Math.Max(a.health, 60); a.infection = 0; a.immune = 1; } m.Step(1 / hz); watch?.Invoke(m); Solo s = m.solo; int b = s is Story st ? st.At : 0; if (b != beat || s.Order != order) { log.Add($"{s.Time,6:0} s  [{b}] {s.Order}  at {m.level.RoomAt(a.pose.head)?.name}"); since = m.time; if (b != beat) u.Onward(); beat = b; order = s.Order; }
            while (s.speeches.Count > 0) { Speech p = s.speeches.Dequeue(); if (plan.seed == 1) log.Add($"          {p.who}: {p.text}"); } while (s.news.Count > 0) { var n = s.news.Dequeue(); if (plan.seed == 1) log.Add("          * " + n.text); } s.cues.Clear(); m.events.Clear(); if (m.time - since > patience && s.Result == Outcome.None) { log.Add($"STUCK at [{beat}] {order}: {u.Mood} at {m.level.RoomAt(a.pose.head)?.name} {a.pose.head} goal {s.Mark} lost {u.body.stuckAt} " + string.Join(" ", m.state.items.Where(q => q.kind == ItemKind.FuelCell && q.where != ItemWhere.Gone).Select(q => "cell " + q.where + q.position + m.level.RoomAt(q.position)?.name)) + " " + string.Join(" ", new[] { m.state.tasks[0].d0, m.state.tasks[0].d1, m.state.tasks[0].d2 }.Where(q => q != 0xFFFF).Select(q => m.level.devices[q].name + ":" + m.state.devices[q].value.ToString("0.00") + "/" + m.state.devices[q].flags)) ); break; }
        }
        log.Add($"{(m.solo.Result == Outcome.Won ? "WON" : m.solo.Result.ToString())} after {m.solo.Time:0} s, caught {m.solo.Caught}, chases {m.solo.Noticed}, in danger {m.solo.director.TimeInDanger:0} s, creature sightings {string.Join(",", plan.save.met)}, finds {plan.save.FoundCount}, xp {plan.save.xp} {m.solo.Reason}"); return (m, log);
    }

    public static void Run(string[] a)
    {
        int mission = int.Parse(a[1]); Difficulty d = a.Length > 2 && Enum.TryParse(a[2], true, out Difficulty x) ? x : Difficulty.Normal; int n = a.Length > 3 && int.TryParse(a[3], out int k) ? k : 1; bool brave = a.Contains("brave");
        for (int i = 0; i < n; i++) { var plan = new SoloPlan { mission = mission, level = MissionInfo.Of(mission).level, difficulty = d, seed = (uint)(i + 1), plus = a.Contains("plus") }; if (a.Contains("mara")) plan.save.Decide(Decision.SavedOfficer); foreach (string c in new[] { "burn", "lock", "hand" }) if (a.Contains(c)) Understudy.Wish = c; var (m, log) = One(plan, brave, 3000, a.Contains("trace") ? Trace : null); if (i == 0) foreach (string l in log) Console.WriteLine(l); else Console.WriteLine(log[^1] + (log[^2].StartsWith("STUCK") ? "  " + log[^2] : "")); }
    }
    /// <summary>outbreak-cli run route difficulty runs depths [brave] [trace] [mods=n]</summary>
    public static void Expeditions(string[] a)
    {
        Route route = Enum.Parse<Route>(a[1], true); Difficulty d = Enum.Parse<Difficulty>(a[2], true); int n = int.Parse(a[3]), deep = int.Parse(a[4]); bool brave = a.Contains("brave"); int mods = a.Where(x => x.StartsWith("mods=")).Select(x => int.Parse(x.Substring(5))).FirstOrDefault();
        for (int i = 0; i < n; i++) { var save = new SoloSave(); var c = new Contract { route = route, seed = (uint)(i + 1), difficulty = (byte)d, modifiers = (Modifier)mods }; for (int k = 0; k < deep; k++) { var plan = new SoloPlan { mode = GameMode.Expedition, contract = c, level = c.Where.level, difficulty = d, seed = (uint)(i * 100 + k + 2), save = save }; var (m, log) = One(plan, brave, 1500, a.Contains("trace") ? Trace : null); var x = (Expedition)m.solo; Console.WriteLine($"{i + 1}.{c.depth} {c.Where.name,-14} {string.Join("+", c.Tasks),-20} {log[^1].Split(", creature")[0]} xp {x.Gained} bonus {c.Extra}:{x.BonusDone}" + (log[^2].StartsWith("STUCK") ? "\n     " + log[^2] : "")); if (x.Result != Outcome.Won) break; c = save.contract; } }
    }
    /// <summary>outbreak-cli stand arena difficulty runs [brave] [trace]</summary>
    public static void Stands(string[] a)
    {
        int arena = int.Parse(a[1]); Difficulty d = Enum.Parse<Difficulty>(a[2], true); int n = int.Parse(a[3]); for (int i = 0; i < n; i++) { var plan = new SoloPlan { mode = GameMode.LastStand, arena = arena, level = Arena.All[arena].level, difficulty = d, seed = (uint)(i + 1) }; var (m, log) = One(plan, a.Contains("brave"), a.Contains("brave") ? 900 : 1800, a.Contains("trace") ? Trace : null, 30, 400); var x = (LastStand)m.solo; if (i == 0 && a.Contains("log")) foreach (string l in log) Console.WriteLine(l); Console.WriteLine($"{Arena.All[arena].name} wave {x.Wave}, drove off {x.Beaten}, unhurt {x.Unhurt:0} s, place {x.Place}: {log[^1].Split(", creature")[0]}"); }
    }
    /// <summary>outbreak-cli mind mission seconds [every]: plays a mission and shows what is in every head from time to time.</summary>
    public static void Minds(string[] a)
    {
        int mission = int.Parse(a[1]); float until = float.Parse(a[2]), every = a.Length > 3 ? float.Parse(a[3]) : until / 3, next = every; var plan = new SoloPlan { mission = mission, level = MissionInfo.Of(mission).level, difficulty = Difficulty.Normal, seed = 1 };
        One(plan, true, until, m => { if (m.time < next) return; next += every; Console.WriteLine($"==== {m.time:0} s"); foreach (Actor h in Inspector.Heads(m)) { if (h.life == Life.Out || h.life == Life.Escaped) continue; foreach (string l in Inspector.Of(m, h)) Console.WriteLine("  " + l); Console.WriteLine(); } });
    }
    /// <summary>outbreak-cli stress seconds: everything at once, the same way every time, and what a step of it costs.</summary>
    public static void Stress(string[] a)
    {
        float seconds = a.Length > 1 ? float.Parse(a[1]) : 60; foreach (string level in new[] { "ward", "site09", "under" })
        {
            Match m; if (level == "site09") { m = new Match(new MatchRules { level = level }, null, 9); for (int i = 0; i < 8; i++) m.Join(i, "P" + i, true); m.Begin(new[] { 6, 7 }); } else { var plan = new SoloPlan { mission = level == "ward" ? 0 : 3, level = level, seed = 9 }; MatchRules rules = MatchRules.For(plan.mode); rules.level = level; rules.botSkill = 1; m = new Match(rules, null, 9); plan.Attach(m); m.Join(0, "YOU", true); m.Begin(new int[0]); } var r = new Rng(77); var w = new System.Diagnostics.Stopwatch(); var steps = new List<double>(); var nodes = m.place.nav.nodes; for (float t = 0; t < 12; t += 1 / 30f) { m.Step(1 / 30f); m.events.Clear(); }
            for (int i = 0; i < 60; i++) { NavNode n = nodes[r.Range(0, nodes.Length)]; m.Spawn(i % 9 == 0 ? ItemKind.Crate : i % 4 == 0 ? ItemKind.Trolley : i % 2 == 0 ? ItemKind.Can : ItemKind.Pipe, n.position + Vec3.Up * 0.4f, 0); } int made = 0; foreach (Item it in m.state.items) if (it.where == ItemWhere.World) made++; long before = GC.GetTotalAllocatedBytes();
            for (float t = 0; t < seconds; t += 1 / 60f) { if ((int)(t * 60) % 45 == 0) foreach (Item it in m.state.items) if (it.where == ItemWhere.World && r.Range(0f, 1f) < 0.6f) { it.asleep = false; it.velocity = new Vec3(r.Range(-5f, 5f), r.Range(1f, 4f), r.Range(-5f, 5f)); } w.Restart(); m.Step(1 / 60f); w.Stop(); steps.Add(w.Elapsed.TotalMilliseconds); m.events.Clear(); }
            int lost = 0; foreach (Item it in m.state.items) if (it.where == ItemWhere.World && (!it.position.IsFinite || it.position.y < -30)) lost++; steps.Sort(); Console.WriteLine($"{level,-8} {made} things about, {steps.Count} steps: middle {steps[steps.Count / 2]:0.000} ms, 99 of 100 {steps[steps.Count * 99 / 100]:0.000} ms, worst {steps[^1]:0.00} ms, {(GC.GetTotalAllocatedBytes() - before) / (double)steps.Count / 1024:0.0} KB a step, {lost} lost");
        }
    }
    /// <summary>Which spots and machines somebody on foot gets to from a spot, all doors open, and which not.</summary>
    public static void Reach(string level, string from, float height)
    {
        LevelDef l = Levels.Get(level); NavGraph g = MatchWorld.Graph(level); var f = new PathFinder(g); Spot s = l.spots.Find(x => x.tag == from); var legs = new PathAgent { height = height, device = _ => 0 }; f.Flood(g.Nearest(s.position, 3, 2, 4), legs, 500); var no = new List<string>(); Console.WriteLine($"{level}: {g.Count} nodes");
        foreach (Spot p in l.spots) { int n = g.Nearest(p.position, 1.6f, 1, 3.2f); if (p.kind == SpotKind.Spectate) continue; if (n < 0 || float.IsInfinity(f.CostTo(n))) no.Add($"{p.kind} {p.tag} {l.rooms[p.room].name} {p.position}{(n < 0 ? " (no floor)" : "")}"); } foreach (DeviceDef d in l.devices) if (d.kind != DeviceKind.Pane && d.kind != DeviceKind.Platform && d.kind != DeviceKind.GrowthNode && d.travel == Vec3.Zero) { int n = g.Nearest(d.position + d.Facing * 0.5f, 1.3f, 1, 2.6f); if (n < 0 || float.IsInfinity(f.CostTo(n))) no.Add($"DEVICE {d.name} {d.position}{(n < 0 ? " (no floor)" : "")}"); }
        foreach (Room r in l.rooms) { int all = 0, can = 0; for (int i = 0; i < g.Count; i++) if (g.nodes[i].room == r.id) { all++; if (!float.IsInfinity(f.CostTo(i))) can++; } Console.WriteLine($"  {r.name,-10} {can}/{all}"); } Console.WriteLine(no.Count == 0 ? "everything can be reached" : "OUT OF REACH:\n  " + string.Join("\n  ", no));
    }
    /// <summary>What there is in each room of a level: ways out, machines, places for things.</summary>
    public static void Rooms(string level)
    {
        LevelDef l = Levels.Get(level); foreach (Room r in l.rooms) { var ways = new List<string>(); foreach (Hole h in r.holes) ways.Add((h.other < 0 ? "?" : l.rooms[h.other].name) + (h.device >= 0 ? ":" + l.devices[h.device].name + "/" + l.devices[h.device].kind : "")); Console.WriteLine($"{r.name} \"{r.title}\" {r.zone} {r.style} {r.box.max.x - r.box.min.x:0}x{r.box.max.z - r.box.min.z:0} | {string.Join(" ", ways)} | {string.Join(" ", l.devices.Where(d => d.room == r.id && d.kind != DeviceKind.Pane && d.kind != DeviceKind.Cabinet).Select(d => d.name + "/" + d.kind))} | {string.Join(" ", l.spots.Where(s => s.room == r.id).GroupBy(s => s.kind).Select(g => g.Key + ":" + g.Count()))}"); }
    }
    static float next; static void Trace(Match m) { if (m.time < next && m.time > next - 2.5f) return; next = m.time + 2; foreach (Actor a in m.Actors) if (a.used && a.Up) Console.WriteLine($"   {m.time,6:0.0} {a.name} {a.creature} {m.level.RoomAt(a.pose.head)?.name} {a.pose.head} {m.brains[a.index]?.Mood} [{(a.item0 < 0 ? "" : m.state.items[a.item0].kind.ToString())}|{(a.item1 < 0 ? "" : m.state.items[a.item1].kind.ToString())}] hp {a.health:0} {m.solo.director.Dread} {m.solo.director.Stress:0.00}"); }
}
