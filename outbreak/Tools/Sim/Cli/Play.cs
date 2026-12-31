using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Outbreak.Simulation;

/// <summary>Whole matches without a headset: bots on both sides, the same rules, thousands of them. This is where the balance numbers come from.</summary>
static class Play
{
    public static Match One(MatchRules rules, uint seed, Action<Match> watch = null, Balance balance = null, float hz = 30)
    {
        var m = new Match(rules, balance, seed); for (int i = 0; i < rules.fill; i++) m.Join(i, "BOT " + (i + 1), true); var r = new Rng(seed); var alphas = new List<int>(); while (alphas.Count < rules.alphas) { int a = r.Range(0, rules.fill); if (!alphas.Contains(a)) alphas.Add(a); }
        m.Begin(alphas); float limit = rules.length + 60; while (!m.Over && m.time < limit) { m.Step(1 / hz); watch?.Invoke(m); m.events.Clear(); } return m;
    }

    public static void Run(string[] a)
    {
        int n = a.Length > 1 ? int.Parse(a[1]) : 20; GameMode mode = a.Length > 2 ? Enum.Parse<GameMode>(a[2], true) : GameMode.Outbreak; int skill = a.Length > 3 ? int.Parse(a[3]) : 1; bool log = a.Contains("log"); var tune = new Balance(); foreach (string kv in a.Where(x => x.Contains('='))) { var f = typeof(Balance).GetField(kv.Split('=')[0]); f.SetValue(tune, Convert.ChangeType(kv.Split('=')[1], f.FieldType, System.Globalization.CultureInfo.InvariantCulture)); }
        var reports = new List<MatchReport>(); var clock = Stopwatch.StartNew(); double simulated = 0; var ends = new List<string>(); int ticks = 0; double worst = 0;
        Levels.Get("site09"); MatchWorld.Graph("site09"); var done = new Match[n]; int[] order = Enumerable.Range(0, n).ToArray();
        System.Threading.Tasks.Parallel.ForEach(order, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = log ? 1 : Math.Max(1, Environment.ProcessorCount - 1) }, i =>
        {
            MatchRules rules = MatchRules.For(mode); rules.botSkill = skill; var tick = new Stopwatch(); Match m = One(rules, (uint)(1000 + i), x => { System.Threading.Interlocked.Increment(ref ticks); if (log) foreach (GameEvent e in x.events) if (Worth(e.kind)) Console.WriteLine($"{x.time,6:0.0} {x.state.clock,5:0} {e.kind,-16} {(e.actor >= 0 ? x.Actors[e.actor].name + "(" + x.Actors[e.actor].creature + ")" : ""),-18} {(e.target >= 0 ? e.target.ToString() : ""),4} {e.value:0.#} {e.position}"); if (log && ticks % 450 == 0) Dump(x); }, tune);
            done[i] = m;
        });
        foreach (Match m in done) { reports.Add(m.report); simulated += m.time; ends.Add($"{m.report.escaped}/{m.report.survivors} t{m.state.finished}/{m.state.goal} {m.report.length:0}s");
        }
        var R = reports; float Avg(Func<MatchReport, float> f, Func<MatchReport, bool> w = null) { var l = R.Where(w ?? (x => true)).ToList(); return l.Count == 0 ? float.NaN : l.Average(f); }
        Console.WriteLine($"{n} matches of {mode}, bots of skill {skill}: {simulated / 60:0} min simulated in {clock.Elapsed.TotalSeconds:0.0} s = {clock.Elapsed.TotalMilliseconds / ticks:0.00} ms per tick, several at once");
        Console.WriteLine($"length {Avg(x => x.length):0} s, first infection at {Avg(x => x.firstInfection, x => x.firstInfection >= 0):0} s, extraction phase from {Avg(x => x.extractionAt, x => x.extractionAt >= 0):0} s in {R.Count(x => x.extractionAt >= 0)} matches");
        Console.WriteLine($"escaped {Avg(x => x.escaped):0.0} of {Avg(x => x.survivors):0.0}; nobody in {R.Count(x => x.outbreak)}; infections {Avg(x => x.infections):0.0}, downs {Avg(x => x.downs):0.0}, rescues {Avg(x => x.rescues):0.0}");
        Console.WriteLine("tasks: " + string.Join(", ", R.SelectMany(x => x.tasks).GroupBy(x => x.kind).Select(g => $"{g.Key} x{g.Count()} at {g.Average(v => v.at):0}s"))); Console.WriteLine("creatures: " + string.Join(", ", Enumerable.Range(1, 4).Select(c => $"{(Creature)c} {R.Sum(x => x.classes[c])}")));
        Console.WriteLine("used: " + string.Join(", ", R.SelectMany(x => x.used).GroupBy(x => x.Key).OrderByDescending(g => g.Sum(v => v.Value)).Select(g => $"{g.Key} {g.Sum(v => v.Value) / (float)n:0.0}"))); Console.WriteLine("events: " + string.Join(", ", R.SelectMany(x => x.eventsRun).GroupBy(x => x).Select(g => $"{g.Key} {g.Count()}"))); Console.WriteLine(string.Join(" | ", ends));
    }
    /// <summary>Rounds of hide and seek between bots: outbreak-cli seek [rounds] [kind] [skill] [log].</summary>
    public static void Seek(string[] a)
    {
        int n = a.Length > 1 ? int.Parse(a[1]) : 12, skill = a.Length > 3 ? int.Parse(a[3]) : 1; SeekKind kind = a.Length > 2 ? Enum.Parse<SeekKind>(a[2], true) : SeekKind.Infection; bool log = a.Contains("log"); var tune = new Balance(); foreach (string kv in a.Where(x => x.Contains('='))) { var f = typeof(SeekBalance).GetField(kv.Split('=')[0]); f.SetValue(tune.seek, Convert.ChangeType(kv.Split('=')[1], f.FieldType, System.Globalization.CultureInfo.InvariantCulture)); }
        MatchWorld.Graph("sector12"); var done = new Match[n]; var tags = new System.Collections.Concurrent.ConcurrentBag<string>(); var merits = new System.Collections.Concurrent.ConcurrentBag<Merit>(); var clock = Stopwatch.StartNew(); int ticks = 0;
        System.Threading.Tasks.Parallel.For(0, n, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = log ? 1 : Math.Max(1, Environment.ProcessorCount - 1) }, i => { MatchRules r = MatchRules.For(kind); r.botSkill = skill; done[i] = One(r, (uint)(500 + i), x => { int t = System.Threading.Interlocked.Increment(ref ticks); foreach (GameEvent e in x.events) { if (e.kind == EventKind.Tagged) tags.Add(e.value >= 0 ? x.level.nooks[(int)e.value].name : "in the open"); if (e.kind == EventKind.Scored) merits.Add((Merit)e.extra); if (log && Worth(e.kind)) Console.WriteLine($"{x.time,6:0.0} {x.state.clock,5:0} {e.kind,-14} {e.actor,3} {e.target,3} {e.value:0.#} {e.position} {(e.kind == EventKind.Tagged && e.value >= 0 ? x.level.nooks[(int)e.value].name : "")}"); } if (log && t % 450 == 0) Dump(x); }, tune); });
        Console.WriteLine($"{n} rounds of {kind}, bots of skill {skill}, {clock.Elapsed.TotalMilliseconds / ticks:0.00} ms per tick, several at once"); Console.WriteLine($"hiders win {done.Count(m => m.report.escaped > 0)} of {n}, {done.Average(m => m.report.escaped):0.0} of {done.Average(m => m.hidersAtFirst):0.0} left, length {done.Average(m => m.report.length):0} s, first caught at {done.Average(m => (float)m.report.firstInfection):0} s");
        Console.WriteLine("caught: " + string.Join(", ", tags.GroupBy(x => x).OrderByDescending(g => g.Count()).Take(24).Select(g => g.Key + " " + g.Count()))); Console.WriteLine("points: " + string.Join(", ", merits.GroupBy(x => x).Select(g => $"{g.Key} {g.Count() / (float)n:0.0}"))); Console.WriteLine("rounds: " + string.Join(" | ", done.Select(m => $"{m.report.escaped}/{m.hidersAtFirst} {m.report.length:0}s")));
    }
    static bool Worth(EventKind k) => k != EventKind.Noise && k != EventKind.DetectorBlip && k != EventKind.DecoyBeep && k != EventKind.Cough && k != EventKind.ItemLanded && k != EventKind.DeviceUsed && k != EventKind.Knocked && k != EventKind.Echo && k != EventKind.DoorHit;
    static void Dump(Match m)
    {
        Console.WriteLine($"-- {m.time:0} clock {m.state.clock:0} {m.state.phase} tasks {string.Join(" ", Enumerable.Range(0, m.state.taskCount).Select(i => m.state.tasks[i].kind + ":" + m.state.tasks[i].progress.ToString("0.00")))} {m.Outlook}");
        foreach (Actor a in m.Actors) if (a.used && a.life != Life.Out) Console.WriteLine($"   {a.index} {a.team} {a.creature} {a.life} hp {a.health:0} at {m.level.RoomAt(a.pose.head)?.name} {a.pose.head} v {a.pose.velocity.Length:0.0} {m.brains[a.index]?.Mood} items {a.item0} {a.item1} stuck {m.brains[a.index]?.body.stuckAt}");
    }
}
