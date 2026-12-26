using System;
using System.Linq;
using Outbreak.Simulation;
static class Probe
{
    public static void Run(string[] a)
    {
        if (a.Length > 5) { NavGraph h = NavGraph.Build(Levels.Get(a[1]), false); float q(int i) => float.Parse(a[i]); for (int i = 0; i < h.Count; i++) if (Vec3.Distance(h.nodes[i].position, new Vec3(q(2), q(3), q(4))) < q(5)) { Console.Write($"{i} {h.nodes[i].position} clear {h.nodes[i].clear:0.0} head {h.nodes[i].headroom:0.00} ->"); foreach (NavEdge e in h.Edges(i)) if (Vec3.Distance(h.nodes[e.to].position, h.nodes[i].position) > 0.1f) Console.Write($" {e.to}{e.kind.ToString()[0]}"); Console.WriteLine(); } return; }
        if (a.Length > 4) { Column(a); return; }
        LevelDef l = Levels.Get(a[1]); NavGraph g = NavGraph.Build(l); Console.WriteLine($"{g.Count} nodes {g.edges.Length} edges");
        foreach (Room r in l.rooms) { var n = Enumerable.Range(0, g.Count).Where(i => g.nodes[i].room == r.id).ToList(); int links = n.Sum(i => { int c = 0; foreach (NavEdge e in g.Edges(i)) if (g.nodes[e.to].room != r.id) c++; return c; }); Console.WriteLine($"{r.name,-9} {n.Count,5} nodes {links,4} links out  heights {string.Join(" ", n.Select(i => Math.Round(g.nodes[i].position.y, 1)).GroupBy(v => v).Where(v => v.Count() > 3).OrderBy(v => v.Key).Select(v => v.Key + "x" + v.Count()))}"); }
    }

    /// <summary>nav level x z radius: what stands in a column and why a body does not fit there.</summary>
    static void Column(string[] a)
    {
        LevelDef l = Levels.Get(a[1]); CollisionWorld w = l.BuildWorld(out Solid[] panels); foreach (Solid s in panels) if (s != null && s.role != "raft") s.enabled = false;
        float x = float.Parse(a[2]), z = float.Parse(a[3]), y = float.Parse(a[4]);
        for (float h = y + 1.2f; h > y - 1; h -= 0.1f) { var p = new Vec3(x, h, z); bool free = w.Free(p, 0.1f, ColliderFlags.Minor), body = w.Free(p, 0.2f, ColliderFlags.Minor); string by = ""; if (!body) foreach (Solid s in w.Solids) if (s.enabled && s.Distance(p, out _) < 0.2f) by += $" {s.role}/{(s.room >= 0 ? l.rooms[s.room].name : "")}{s.center}"; Console.WriteLine($"{h:0.0} {(free ? "point " : "-     ")}{(body ? "body" : "    ")}{by}"); }
    }
}
