using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Outbreak.Simulation;

/// <summary>Writes down a moment of a match between bots, with every bone and every machine, so that the viewer can draw what a headset would show.
/// film &lt;Resources dir&gt; &lt;out dir&gt; &lt;seed&gt; &lt;second,second,...&gt;</summary>
static class Film
{
    static float[] R(Vec3 v) => new[] { (float)Math.Round(v.x, 4), (float)Math.Round(v.y, 4), (float)Math.Round(v.z, 4) }; static float[] R(Quat q) => new[] { (float)Math.Round(q.x, 5), (float)Math.Round(q.y, 5), (float)Math.Round(q.z, 5), (float)Math.Round(q.w, 5) };
    static readonly string[] Names = { "subject", "stalker", "howler", "brute", "spore" };
    public static readonly Dictionary<string, FigureFile> Figures = new Dictionary<string, FigureFile>();
    public static FigureFile Figure(string res, Creature c) { string n = Names[(int)c]; if (!Figures.TryGetValue(n, out var f)) Figures[n] = f = FigureFile.Read(File.ReadAllBytes(Path.Combine(res, "Bodies", n + ".bytes"))); return f; }

    public static void Run(string[] a)
    {
        string res = a[1], dir = a[2]; uint seed = uint.Parse(a[3]); var when = new Queue<float>(a[4].Split(',').Select(float.Parse).OrderBy(x => x)); Directory.CreateDirectory(dir); var probes = ProbeFile.Read(File.ReadAllBytes(Path.Combine(res, "Levels", "site09", "probes.bytes")));
        var rigs = new BodyRig[MatchState.Actors]; var kinds = new Creature[MatchState.Actors]; var rules = MatchRules.For(GameMode.Outbreak); var log = new List<string>(); int k = 0; for (int i = 0; i < 8; i++) { }
        var stop = when.Max();
        Play.One(rules, seed, m =>
        {
            if (when.Count == 0) return; if (m.time > when.Peek() - 2.5f) foreach (Actor q in m.Actors) if (q.InPlay) One(res, m, q, rigs, kinds, 1 / 30f);
            foreach (GameEvent e in m.events) if (e.kind is EventKind.Infected or EventKind.Downed or EventKind.Rescued or EventKind.PounceGo or EventKind.Screamed or EventKind.Slam or EventKind.SporeBurst or EventKind.ClassChosen or EventKind.PowerOut or EventKind.FlareLit or EventKind.ExtractionOpen or EventKind.GrowthUp or EventKind.ChargeGo) log.Add($"{m.time:0.0} {e.kind} {e.actor}>{e.target} {m.level.RoomAt(e.position)?.name}");
            if (m.time < when.Peek()) return; when.Dequeue(); var parts = new List<Part>(); for (int i = 0; i < m.level.devices.Count; i++) ThingShow.Device(m.level, m.state, i, m.place.panels[i]?.center ?? m.level.devices[i].position, m.time, parts);
            foreach (Item it in m.state.items) { if (it.kind == ItemKind.None || it.where == ItemWhere.Gone) continue; Vec3 at = it.position; Quat q = it.rotation; if (it.where == ItemWhere.Held && it.holder >= 0) { Actor h = m.Actors[it.holder]; ThingShow.InHand(it.kind, it.hand, out Vec3 lp, out Quat lq); q = h.pose.HandRot(it.hand); at = h.pose.Hand(it.hand) + q * lp; q = q * lq; } parts.Add(new Part(it.kind.ToString(), at, q, ThingShow.ItemLamp(it, m.time))); }
            var six = new Vec3[6]; float[] Six(Vec3 p) { Room r = m.level.RoomAt(p); probes.Sample(r?.id ?? 0, p, r == null || m.state.Powered(r.zone) ? 1 : 0, six); return six.SelectMany(R).ToArray(); }
            var o = new
            {
                m.time, power = m.level.rooms.Select(r => m.state.Powered(r.zone) ? 1 : 0), parts = parts.Select(p => new { p.mesh, at = R(p.at), turn = R(p.turn), scale = R(p.scale), lamp = R(p.lamp), room = m.level.RoomAt(p.at)?.id ?? 0, light = Six(p.at) }),
                actors = m.Actors.Where(q => q.InPlay && rigs[q.index] != null).Select(q => { BodyRig g = rigs[q.index]; var fit = Cosmetics.Outfit.From(q.look, q.lookHead, q.lookBack); return new { q.index, q.name, team = q.team.ToString(), body = Names[(int)q.creature], act = q.act.ToString(), life = q.life.ToString(), room = m.level.RoomAt(q.pose.head)?.id ?? 0, head = R(q.pose.head), yaw = q.pose.headRot.Yaw, speed = q.pose.velocity.Length, p = g.place.Select(R), q = g.turn.Select(R), s = g.scale.Select(R), g.pulse, infected = q.life == Life.Turning ? 0.9f : q.infection * 0.6f, face = new[] { g.face.open, g.face.wide, g.face.tilt, g.face.lookX, g.face.lookY, g.face.flicker }, pattern = (int)fit.pattern, eyes = (int)fit.eyes, talk = q.pose.Has(128) ? 0.7f : 0, suit = R(ThingShow.Linear(Cosmetics.Get(LookSlot.Suit, fit.suit).color)), trim = R(ThingShow.Linear(Cosmetics.Get(LookSlot.Trim, fit.trim).color)), glow = R(ThingShow.Linear(Cosmetics.Get(LookSlot.Glow, fit.glow).color)), hat = (int)fit.head, pack = (int)fit.back, light = Six(q.pose.head) }; }),
                hazards = m.state.hazards.Where(h => h.kind != HazardKind.None).Select(h => new { kind = h.kind.ToString(), at = R(h.position), h.radius })
            };
            File.WriteAllText(Path.Combine(dir, $"f{k++}.json"), JsonSerializer.Serialize(o, new JsonSerializerOptions { IncludeFields = true })); Console.WriteLine($"{m.time:0.0}: {string.Join(", ", m.Actors.Where(q => q.InPlay).Select(q => $"{q.index}{(q.Infected ? "*" + q.creature : "")}@{m.level.RoomAt(q.pose.head)?.name}{(q.act != Act.None ? "/" + q.act : "")}{(q.life != Life.Active ? "/" + q.life : "")}"))}");
        });
        if (a.Contains("log")) Console.WriteLine(string.Join("\n", log));
    }
    static void One(string res, Match m, Actor q, BodyRig[] rigs, Creature[] kinds, float dt)
    {
        int i = q.index; if (rigs[i] == null || kinds[i] != q.creature) { kinds[i] = q.creature; rigs[i] = new BodyRig(Figure(res, q.creature).bones, q.creature) { floor = (p, down) => m.place.world.Raycast(p, p + Vec3.Down * down, out Hit h, ColliderFlags.Minor) ? h.position.y : float.NaN }; }
        rigs[i].Update(q.pose, new BodyLook { kind = q.creature, life = q.life, act = q.act, actTime = q.actTime, actLength = q.actLength, infection = q.infection, turning = q.life == Life.Turning ? 5 - q.timer : -1, holdsLeft = q.item0 >= 0, holdsRight = q.item1 >= 0, stun = q.act == Act.Stunned ? 1 : 0 }, dt);
    }
}
