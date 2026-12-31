using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Outbreak.Simulation;

static class Program
{
    static float[] A(Vec3 v) => new[] { v.x, v.y, v.z };
    static float[] A(Quat q) => new[] { q.x, q.y, q.z, q.w };

    static int Main(string[] args)
    {
        switch (args.Length > 0 ? args[0] : "")
        {
            case "export": Export(Levels.Get(args[1]), args[2]); return 0;
            case "nav": Probe.Run(args); return 0;
            case "bake": foreach (string id in Levels.Ids.Where(l => l != "lobby" && (args.Length < 3 || args.Skip(2).Contains(l)))) { using var f = File.Create(Path.Combine(args[1], id + ".bytes")); NavGraph g = NavGraph.Build(Levels.Get(id)); g.Save(f); Console.WriteLine($"{id}: {g.Count} nodes, {g.edges.Length} edges, {f.Length / 1024} KB"); } return 0;
            case "net": Net.Run(args); return 0;
            case "play": Play.Run(args); return 0;
            case "seek": Play.Seek(args); return 0;
            case "film": Film.Run(args); return 0;
            case "story": Alone.Run(args); return 0;
            case "run": Alone.Expeditions(args); return 0;
            case "stand": Alone.Stands(args); return 0;
            case "mind": Alone.Minds(args); return 0;
            case "stress": Alone.Stress(args); return 0;
            case "rooms": Alone.Rooms(args[1]); return 0;
            case "reach": Alone.Reach(args[1], args[2], args.Length > 3 && args[3] == "small" ? 0.45f : 0.7f); return 0;
            default: Console.WriteLine("outbreak-cli export <level> <file.json>"); return 1;
        }
    }

    /// <summary>Everything the art tools need to know about a level.</summary>
    static void Export(LevelDef l, string file)
    {
        var data = new
        {
            l.id, l.title, bounds = new[] { A(l.bounds.min), A(l.bounds.max) },
            rooms = l.rooms.Select(r => new { r.id, r.name, r.title, zone = r.zone.ToString(), style = r.style.ToString(), min = A(r.box.min), max = A(r.box.max), floor = r.floor.ToString(), walls = r.walls.ToString(), r.secret, holes = r.holes.Select(h => new { side = h.side.ToString(), min = A(h.box.min), max = A(h.box.max), h.other, h.device }) }),
            solids = l.solids.Select(s => new { s.capsule, center = A(s.center), half = A(s.half), rot = A(s.rot), s.radius, surface = s.surface.ToString(), flags = (int)s.flags, s.device, s.role, s.room }),
            devices = l.devices.Select(d => new { d.id, kind = d.kind.ToString(), d.name, position = A(d.position), d.yaw, half = A(d.half), travel = A(d.travel), d.group, d.room, accepts = d.accepts.ToString(), d.label, d.startsOpen, d.seeThrough, d.look }),
            props = l.props.Select(p => new { p.type, position = A(p.position), p.yaw, p.pitch, p.roll, scale = A(p.scale), p.room, p.seed }),
            lights = l.lights.Select(x => new { kind = x.kind.ToString(), circuit = x.circuit.ToString(), position = A(x.position), direction = A(x.direction), x.yaw, x.length, color = A(x.color), x.power, x.range, x.room, x.flicker }),
            decals = l.decals.Select(d => new { d.type, position = A(d.position), normal = A(d.normal), d.yaw, d.width, d.height, d.text, d.room }),
            spots = l.spots.Select(s => new { kind = s.kind.ToString(), position = A(s.position), s.yaw, s.room, s.tag }),
            water = l.water.Select(w => new { min = A(w.min), max = A(w.max), w.level }),
            extractions = l.extractions.Select(e => new { e.name, e.lever, e.door, min = A(e.inside.min), max = A(e.inside.max), e.room }),
        };
        File.WriteAllText(file, JsonSerializer.Serialize(data, new JsonSerializerOptions { IncludeFields = true }));
        Console.WriteLine($"{l.id}: {l.rooms.Count} rooms, {l.solids.Count} solids, {l.devices.Count} devices, {l.props.Count} props, {l.lights.Count} lights, {l.decals.Count} decals, {l.spots.Count} spots");
    }
}
