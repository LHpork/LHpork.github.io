using System;
using System.Collections.Generic;
using System.Globalization;

namespace Outbreak.Simulation
{
    /// <summary>What the light builder wrote down about a place (info.json): where each room was seen from, and how many sheets of light there are.</summary>
    public sealed class LevelInfo
    {
        public Vec3[] eyes = new Vec3[0]; public int pages = 1;
        public static LevelInfo Parse(string json)
        {
            var l = new List<Vec3>(); int at = 0; while ((at = json.IndexOf("\"eye\"", at, StringComparison.Ordinal)) >= 0) { int a = json.IndexOf('[', at), b = json.IndexOf(']', a); string[] f = json.Substring(a + 1, b - a - 1).Split(','); l.Add(new Vec3(F(f[0]), F(f[1]), F(f[2]))); at = b; }
            var i = new LevelInfo { eyes = l.ToArray() }; int p = json.IndexOf("\"pages\"", StringComparison.Ordinal); if (p >= 0) { p = json.IndexOf(':', p) + 1; int e = p; while (e < json.Length && (char.IsDigit(json[e]) || json[e] == ' ')) e++; i.pages = int.Parse(json.Substring(p, e - p).Trim(), CultureInfo.InvariantCulture); } return i;
        }
        static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    /// <summary>A body ready to be drawn: a matrix for every bone, and what the shader wants to know.</summary>
    public sealed class BodyShot
    {
        public const int Most = 40; public bool shown; /// <summary>One's own body: only the arms are drawn.</summary>
        public bool own; public Creature kind; public int room, count; public readonly float[] bones = new float[Most * 12], light = new float[18]; public Vec3 at, suit, trim, glow, gloveL, gloveR; /// <summary>Where it is torn (places on the resting skin, and how large), what shows underneath and whether there is anything, and what is smeared on it.</summary>
        public readonly float[] wounds = new float[32]; public Vec4 inner, smear;
        public Vec4 face, face2; public float pulse, infected, pattern, flash, solid = 1;
    }
    public struct Vec4 { public float x, y, z, w; public Vec4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }

    /// <summary>
    /// One picture of the game, ready to be drawn: which rooms are lit and how, every machine and thing with the light that falls on it, bodies as
    /// bones, the lamps that move, the haze. An engine only has to pass it on to the graphics card.
    /// </summary>
    public sealed class Stage
    {
        public const int Lamps = 6; readonly Game g; ProbeFile probes; public LevelInfo info { get; private set; } = new LevelInfo(); LevelDef level;
        /// <summary>0..1 for every room: 1 = its mains burn, 0 = only the emergency lamps. In between while they flicker.</summary>
        public float[] power = new float[0]; bool[] on = new bool[0]; float[] since = new float[0], dip = new float[0];
        public float exposure = 1, fog = 0.016f; public Vec3 fogColor = Clear; static readonly Vec3 Clear = new Vec3(0.0006f, 0.0010f, 0.0012f);
        /// <summary>Lamps that are carried, thrown or that burst: place and range, and colour.</summary>
        public readonly Vec4[] lampAt = new Vec4[Lamps]; public readonly Vec3[] lampColor = new Vec3[Lamps];
        public readonly List<Part> parts = new List<Part>(256); public int[] partRoom = new int[256]; public float[] partLight = new float[256 * 18];
        /// <summary>So many bodies there can be: everybody, and what magic has called.</summary>
        public const int Bodies = MatchState.Actors + 1 + 9; public readonly BodyShot[] bodies = new BodyShot[Bodies]; public readonly PuffPoint[] puffs = new PuffPoint[(Particles.Most + Remains.Marks) * 4]; public int puffCount;
        public float Vignette => g.body.Vignette; public float Dark => g.Dark; public float time { get; private set; }

        struct Burst { public Vec3 at, color; public float range, age, life; public bool shake; } readonly Burst[] bursts = new Burst[12]; int nextBurst; readonly Vec3[] six = new Vec3[6]; Rng rng = new Rng(4711);
        struct Candle { public Vec3 at, color; public float range, rank; } readonly Candle[] candles = new Candle[48]; int candleCount; readonly Func<int, bool> sees;

        public Stage(Game g) { this.g = g; for (int i = 0; i < bodies.Length; i++) bodies[i] = new BodyShot(); g.particles.light = g.remains.light = p => Around(p, -1); g.stage = this; sees = r => r >= 0 && r < g.sight.seen.Length && g.sight.seen[r]; }

        /// <summary>A place has been fetched: the light for things that move in it.</summary>
        public void Enter(string id, ProbeFile probes, LevelInfo info)
        {
            this.probes = probes; this.info = info; level = Levels.Get(id); int n = level.rooms.Count; power = new float[n]; on = new bool[n]; since = new float[n]; dip = new float[n]; for (int i = 0; i < n; i++) { on[i] = g.State == null || g.State.Powered(level.rooms[i].zone); power[i] = on[i] ? 1 : 0; since[i] = 9; } Array.Clear(bursts, 0, bursts.Length);
        }

        void Shine(Vec3 at, Vec3 color, float range, float life, bool shake = false) { bursts[nextBurst] = new Burst { at = at, color = color * (g.settings.reducedFlashes ? 0.35f : 1), range = range, life = life, shake = shake && !g.settings.reducedFlashes }; nextBurst = (nextBurst + 1) % bursts.Length; }
        void Dip(Zone z, float amount) { for (int i = 0; i < dip.Length; i++) if (level.rooms[i].zone == z) dip[i] = Math.Max(dip[i], amount); }
        void DipNear(Vec3 at, float amount) { if (level == null) return; Room r = level.RoomAt(at); if (r != null) Dip(r.zone, amount); }

        public void Event(in GameEvent e)
        {
            Vec3 at = e.position; switch (e.kind)
            {
                case EventKind.Shot: ItemKind k = e.target >= 0 && g.State != null && e.target < g.State.items.Length ? g.State.items[e.target].kind : ItemKind.None; if (k == ItemKind.FlareGun) Shine(at, new Vec3(12, 6, 2.6f), 9, 0.16f); else if (k == ItemKind.BoltGun) Shine(at, new Vec3(1.6f, 1.3f, 0.8f), 4, 0.1f); break; case EventKind.PulseWave: Shine(at, new Vec3(6, 12, 14), 11, 0.4f); DipNear(at, 0.9f); break; case EventKind.Zap: Shine(at, new Vec3(3, 5.5f, 9), e.target >= 0 || e.extra >= 1000 ? 7 : 3, 0.22f, true); break; case EventKind.Ignited: Shine(at, new Vec3(6, 2.4f, 0.7f), 7, 0.5f); break; case EventKind.ShotHit: if ((Ammo)e.extra == Ammo.Shell) Shine(at, new Vec3(7, 2.4f, 1.1f), 8, 0.3f); break;
                case EventKind.FlashBang: Shine(at, new Vec3(26, 26, 24), 14, 0.5f); break; case EventKind.FlareLit: Shine(at, new Vec3(5, 1.6f, 0.9f), 8, 0.3f); break;
                case EventKind.ArcFired: Shine(at, new Vec3(5, 9, 14), 9, 0.45f, true); DipNear(at, 0.7f); Hurt(at, 45); break; case EventKind.ElectricFault: Shine(at, new Vec3(3, 5, 8), 7, 0.6f, true); DipNear(at, 1); Hurt(at, 60); break;
                case EventKind.PowerOut: Shine(at, new Vec3(3, 5, 8), 8, 0.35f, true); break; case EventKind.GeneratorOn: Shine(at, new Vec3(1.2f, 3, 2.6f), 7, 0.9f); break; case EventKind.SocketFilled: Shine(at, new Vec3(0.5f, 2, 1.8f), 3, 0.5f); break; case EventKind.SocketWrong: Shine(at, new Vec3(3, 0.6f, 0.3f), 4, 0.5f, true); break;
                case EventKind.TaskDone: Shine(at, new Vec3(0.6f, 2.6f, 2), 6, 1.3f); break; case EventKind.SporeBurst: Shine(at, new Vec3(0.8f, 1.6f, 0.3f), 5, 0.8f); break; case EventKind.Infected: Shine(at, new Vec3(1.1f, 1.7f, 0.4f), 4, 1.2f); break; case EventKind.Transformed: Shine(at, new Vec3(2.4f, 0.5f, 0.35f), 5, 1.4f); break;
                case EventKind.Screamed: DipNear(at, 0.75f); break; case EventKind.DoorBroken: Shine(at, new Vec3(3, 1.6f, 0.6f), 4, 0.25f); break; case EventKind.Slam: DipNear(at, 0.35f); break; case EventKind.Breach: DipNear(at, 0.6f); break; case EventKind.Rescued: Shine(at, new Vec3(0.5f, 1.9f, 2.2f), 4, 0.9f); break;
            }
        }

        /// <summary>The light at a place, as one colour. room: where it is, or -1 if that has to be found out.</summary>
        public Vec3 Around(Vec3 p, int room)
        {
            if (probes == null || level == null) return new Vec3(0.3f, 0.3f, 0.3f); if (room < 0) { Room r = level.RoomAt(p); if (r == null) return new Vec3(0.05f, 0.05f, 0.05f); room = r.id; } probes.Sample(room, p, power[room], six); Vec3 sum = Vec3.Zero; for (int i = 0; i < 6; i++) sum += six[i]; sum *= 1 / 6f;
            for (int i = 0; i < Lamps; i++) { float r = lampAt[i].w; if (r <= 0) continue; float d = Vec3.Distance(new Vec3(lampAt[i].x, lampAt[i].y, lampAt[i].z), p); if (d < r) { float w = 1 - d * d / (r * r); sum += lampColor[i] * (w * w * 0.25f / (d * d + 0.3f)); } } return sum;
        }
        int Lit(Vec3 p, int hint, float[] into, int o)
        {
            Room r = level.RoomAt(p); int room = r != null ? r.id : hint; if (room < 0 || room >= power.Length) room = 0; probes.Sample(room, p, power[room], six); for (int i = 0; i < 6; i++) { into[o + i * 3] = six[i].x; into[o + i * 3 + 1] = six[i].y; into[o + i * 3 + 2] = six[i].z; } return room;
        }

        public void Update(float dt)
        {
            time += dt; if (probes == null || level == null || g.place == null || g.place.level != level || g.State == null) { puffCount = 0; parts.Clear(); foreach (BodyShot b in bodies) b.shown = false; return; }
            MatchState s = g.State; Pose me = g.body.pose; Currents(s, dt); Haze(s, me, dt); Candles(s, me, dt); g.cast.magic = g.InMatch && g.Client.Rules.magic && !g.Seeks; g.cast.Things(g.place, s, g.Seat, me, sees, parts, g.body); g.remains.Parts(sees, parts); g.unrest.Parts(sees, me.head, parts); People(me); g.traces.Update(s, me.head, sees, bodies, g.settings.quality == 0 ? 4 : Traces.Spots, dt); int n = parts.Count; if (partRoom.Length < n) { Array.Resize(ref partRoom, n * 2); Array.Resize(ref partLight, n * 36); }
            for (int i = 0; i < n; i++) partRoom[i] = Lit(parts[i].at, g.sight.Room, partLight, i * 18);
            g.magic.Build(g.State, me, dt); Called(me); puffCount = g.remains.Draw(me.head, puffs, 0, Remains.Marks); puffCount += g.particles.Draw(me.head, me.headRot, puffs, puffCount);
        }

        readonly float[] hurt = new float[8]; /// <summary>A circuit that has been hurt goes on faltering for a while.</summary>
        void Hurt(Vec3 at, float seconds) { Room r = level?.RoomAt(at); if (r != null) hurt[(int)r.zone] = Math.Max(hurt[(int)r.zone], seconds); }
        void Currents(MatchState s, float dt)
        {
            for (int i = 0; i < hurt.Length; i++) hurt[i] = Math.Max(0, hurt[i] - dt);
            for (int i = 0; i < power.Length; i++)
            {
                Zone z = level.rooms[i].zone; bool now = s.Powered(z); if (now != on[i]) { on[i] = now; since[i] = now ? -Math.Min(1.8f, Vec3.Distance(level.rooms[i].box.Center, g.body.pose.head) * 0.05f) : 0; } since[i] += dt; dip[i] = Math.Max(0, dip[i] - dt * 0.8f); if (hurt[(int)z] > 0) { if (hurt[(int)z] > 0.1f && now && rng.Chance(dt * 0.16f)) dip[i] = Math.Max(dip[i], 0.45f); } float t = since[i], want = t < 0 ? now ? 0 : 1 : now ? 1 : 0;
                if (g.settings.reducedFlashes) { power[i] = Mathx.MoveTowards(power[i], want, dt * 1.4f); continue; } int beat = (int)(time * 15); if (t < 0) { } else if (t < 1.1f) { float back = 0.55f * (1 - t / 1.1f); want = Dice(beat, (int)z) < back ? 1 - want : want; } else if (dip[i] > 0 && now) want = Dice(beat, (int)z + 9) < dip[i] * 0.7f ? 0.25f : 1;
                power[i] = Mathx.MoveTowards(power[i], want, dt * (want > power[i] ? 14 : 20));
            }
        }
        static float Dice(int a, int b) { uint h = (uint)(a * 73856093 ^ b * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xFFFF) / 65536f; }

        /// <summary>Whether eyes should get used to the dark: who hides has to see where. Not in the round that is meant to be black.</summary>
        static bool Peers(MatchState s) => s != null && s.mode == GameMode.HideSeek && s.power != 0;
        void Haze(MatchState s, in Pose me, float dt)
        {
            Room r = level.RoomAt(me.head); float p = r != null ? power[r.id] : 1; Vec3 l = Around(me.head, r?.id ?? -1); float lum = l.x * 0.21f + l.y * 0.72f + l.z * 0.07f, want = Mathx.Lerp(1.6f, 1.0f, p) * (Peers(s) ? 1.25f * Mathx.Clamp((float)Math.Pow(0.09f / (lum + 0.01f), 0.42f), 0.9f, 3.4f) : Mathx.Clamp((float)Math.Pow(0.09f / (lum + 0.01f), 0.12f), 0.9f, 1.22f)) * g.settings.brightness; exposure += (want - exposure) * Mathx.Clamp01(dt * (want > exposure ? Peers(s) ? 1.6f : 0.9f : 2.5f)); if (exposure <= 0 || g.Dark > 0.95f) exposure = want;
            float thick = r == null ? 0.016f : r.style switch { RoomStyle.Overgrown => 0.034f, RoomStyle.Tunnel => 0.030f, RoomStyle.Duct => 0.05f, RoomStyle.Reactor => 0.021f, RoomStyle.Cold => 0.030f, RoomStyle.Freight => 0.019f, RoomStyle.Garden => 0.030f, RoomStyle.Core => 0.020f, RoomStyle.Relay => 0.019f, RoomStyle.Quarters => 0.018f, _ => 0.016f }; if (s.flood > 0.05f) thick += 0.008f; Vec3 color = Clear;
            if (g.Under(me.head)) { thick = 0.42f; color = new Vec3(0.004f, 0.013f, 0.013f); fog = Math.Max(fog, 0.3f); } foreach (Hazard h in s.hazards) if ((h.kind == HazardKind.Gas || h.kind == HazardKind.SporeCloud) && Vec3.Distance(h.position, me.head) < h.radius) { thick = 0.32f; color = new Vec3(0.016f, 0.019f, 0.005f); }
            fog += (thick - fog) * Mathx.Clamp01(dt * 2.2f); fogColor = Vec3.Lerp(fogColor, color, Mathx.Clamp01(dt * 2.2f));
        }

        void Light(Vec3 at, Vec3 color, float range, Vec3 eye) { if (candleCount >= candles.Length) return; float d = Vec3.Distance(at, eye); if (d > range + 26) return; candles[candleCount++] = new Candle { at = at, color = color, range = range, rank = (color.x + color.y + color.z) * range / (2 + d) }; }
        void Candles(MatchState s, in Pose me, float dt)
        {
            candleCount = 0; Vec3 eye = me.head; float quiver = g.settings.reducedFlashes ? 0.9f : 0.78f + 0.22f * Dice((int)(time * 22), 3);
            foreach (Item it in s.items) { if (!it.active || it.where == ItemWhere.Gone) continue; Vec3 at = it.position + it.rotation * new Vec3(0, 0.14f, 0); if (it.where == ItemWhere.Held && it.holder >= 0) { Pose h = it.holder == g.Seat ? me : s.actors[it.holder].pose; at = h.Hand(it.hand) + h.HandRot(it.hand) * new Vec3(0, 0.12f, 0.08f); } if (it.kind == ItemKind.Flare) Light(at + Vec3.Up * 0.12f, new Vec3(3.6f, 0.85f, 0.42f) * quiver, 9, eye); else if (it.kind == ItemKind.Decoy) Light(at, new Vec3(0.5f, 0.2f, 0.05f) * (0.4f + 0.6f * Mathx.Clamp01(Mathx.Sin(time * 9))), 2.5f, eye); }
            foreach (var l in g.magic.lamps) Light(l.at, l.color, l.range, eye);
            foreach (Vec3 p in g.remains.Burning()) Light(p, new Vec3(5, 1.5f, 0.8f), 9, eye); foreach (Actor a in s.actors) if (a.InPlay && a.burn > 0) Light(a.pose.Chest, new Vec3(3.2f, 1.2f, 0.3f) * quiver, 6, eye);
            foreach (Hazard h in s.hazards) { if (h.kind == HazardKind.Arc && h.radius > 0.5f) Light(h.position, new Vec3(1.6f, 3.0f, 5.0f) * (g.settings.reducedFlashes ? 0.5f : Dice((int)(time * 26), h.index + 40)), 7, eye); else if (h.kind == HazardKind.Alarm) Light(h.position, new Vec3(2.2f, 0.18f, 0.1f) * (g.settings.reducedFlashes ? 0.5f : 0.5f + 0.5f * Mathx.Sin(time * 5)), 7, eye); else if (h.kind == HazardKind.Fire) Light(h.position + Vec3.Up * 0.6f, new Vec3(3.4f, 1.25f, 0.28f) * (g.settings.reducedFlashes ? 0.8f : 0.75f + 0.25f * Dice((int)(time * 11), h.index + 60)), 8, eye); else if (h.kind == HazardKind.SporeCloud) Light(h.position, new Vec3(0.10f, 0.17f, 0.03f), 4, eye); }
            for (int i = 0; i < bursts.Length; i++) { ref Burst b = ref bursts[i]; if (b.life <= 0) continue; b.age += dt; if (b.age >= b.life) { b.life = 0; continue; } float k = 1 - b.age / b.life; k *= k; if (b.shake) k *= 0.3f + 0.7f * Dice((int)(time * 30), i); Light(b.at, b.color * k, b.range, eye); }
            foreach (Item it in s.items) if (it.kind == ItemKind.Baton && it.where == ItemWhere.Held && it.holder >= 0 && (it.mode & Match.ModeLive) != 0) { Pose h = it.holder == g.Seat ? me : s.actors[it.holder].pose; Light(h.Hand(it.hand) + h.HandRot(it.hand) * new Vec3(0, 0.2f, 0.25f), new Vec3(0.5f, 0.95f, 1.6f) * (g.settings.reducedFlashes ? 0.6f : 0.4f + 0.6f * Dice((int)(time * 24), it.index)), 3.6f, eye); }
            // What glows on a suit lights the hands of whoever wears it, so that nobody loses them in the dark.
            Figure own = null; foreach (Figure f in g.cast.all) if (f.own && f.shown) own = f; if (own != null) { bool beast = own.kind != Creature.None; Light(eye + me.headRot * new Vec3(0, -0.12f, 0.22f), (beast ? new Vec3(0.09f, 0.035f, 0.02f) : own.glow * 0.075f + new Vec3(0.012f, 0.012f, 0.012f)), beast ? 3.2f : 2.4f, eye); }
            for (int i = 0; i < Lamps; i++) { int best = -1; for (int k = 0; k < candleCount; k++) if (candles[k].rank > 0 && (best < 0 || candles[k].rank > candles[best].rank)) best = k; if (best < 0) { lampAt[i] = default; lampColor[i] = Vec3.Zero; continue; } Candle c = candles[best]; candles[best].rank = 0; lampAt[i] = new Vec4(c.at.x, c.at.y, c.at.z, c.range); lampColor[i] = c.color; }
        }

        /// <summary>What magic has called: bodies like any other, lit by the room they are in.</summary>
        void Called(in Pose me)
        {
            int first = g.cast.all.Length; for (int i = first; i < bodies.Length; i++)
            {
                BodyShot b = bodies[i]; b.shown = false; if (i - first >= g.magic.called) continue; Familiar f = g.magic.Called(i - first); Room at = level.RoomAt(f.at); if (Vec3.SqrDistance(f.at, me.head) > 9 && at != null && !sees(at.id)) continue;
                b.shown = true; b.own = false; b.kind = (Creature)f.kind; b.at = f.at; b.count = Math.Min(f.bones.Length, BodyShot.Most); Vec3 s = Vec3.One * f.size; int chest = f.Index("chest"), belly = f.Index("spine"); for (int k = 0; k < b.count; k++) { float full = f.breath <= 0 || k == 0 ? 0 : k == chest ? f.breath : k == belly ? f.breath * 0.8f : 0; Matrix(f.place[k], f.turn[k], full > 0 ? new Vec3(s.x * (1 + full), s.y * (1 + full * 0.5f), s.z) : s, f.bones[k].rest, b.bones, k * 12); } b.room = Lit(f.at + Vec3.Up * 0.2f, g.sight.Room, b.light, 0); Array.Clear(b.wounds, 0, b.wounds.Length); b.inner = b.smear = b.face = b.face2 = default; b.suit = f.tint; b.glow = f.glow; b.trim = b.gloveL = b.gloveR = Vec3.Zero; b.pulse = b.infected = b.flash = 0; b.pattern = (float)f.hide; b.solid = f.solid;
            }
        }
        void People(in Pose me)
        {
            for (int i = 0; i < g.cast.all.Length; i++)
            {
                Figure f = g.cast.all[i]; BodyShot b = bodies[i]; b.shown = false; if (!f.shown || f.rig == null || f.own && g.body.Spectating) continue; BodyRig r = f.rig; Vec3 head = f.pose.head; Room at = level.RoomAt(head), low = level.RoomAt(r.place[0]); if (!f.own && Vec3.SqrDistance(head, me.head) > 9 && !(at != null && sees(at.id)) && !(low != null && sees(low.id))) continue;
                b.shown = true; b.own = f.own; b.kind = f.kind; b.at = head; b.count = Math.Min(r.bones.Length, BodyShot.Most); for (int k = 0; k < b.count; k++) Matrix(r.place[k], r.turn[k], r.scale[k], r.bones[k].rest, b.bones, k * 12); b.room = Lit(head, g.sight.Room, b.light, 0);
                bool torn = false; Vec4 none = default; for (int k = 0; k < 8; k++) { Vec4 w = g.settings.gore > 0 && f.solid > 0.3f ? f.wounds[k] : none; torn |= w.w > 0; b.wounds[k * 4] = w.x; b.wounds[k * 4 + 1] = w.y; b.wounds[k * 4 + 2] = w.z; b.wounds[k * 4 + 3] = w.w * (g.settings.gore == 1 ? 0.6f : 1); } Vec3 fl = Remains.Fluid(f.kind == Creature.None ? f.whose : f.kind, out float shine), inn = Inner(f.kind); b.inner = new Vec4(inn.x, inn.y, inn.z, torn ? 1 : 0); b.smear = new Vec4(fl.x, fl.y, fl.z, g.settings.gore > 0 ? f.kind == Creature.None ? f.bloody : f.look.dies ? 0.5f : (f.look.maim & Maim.Ragged) != 0 ? 0.55f : (f.look.maim & Maim.Torn) != 0 ? 0.35f : 0 : 0);
                b.suit = f.kind == Creature.None ? f.suit : f.look.variant != 0 ? Breed.Of(f.look.variant).tint : f.rare == 1 ? new Vec3(1.7f, 1.7f, 1.8f) : f.rare == 2 ? new Vec3(0.45f, 0.42f, 0.5f) : f.skin; b.trim = f.trim; b.glow = f.glow; b.gloveL = f.gloveL; b.gloveR = f.gloveR; b.pulse = r.pulse; b.infected = f.kind == Creature.None ? f.infected : 0; b.pattern = (float)f.fit.pattern; b.flash = f.hurtNow * 0.35f; b.solid = f.solid; Face c = r.face; b.face = new Vec4(c.open, c.wide, c.lookX, c.lookY); b.face2 = new Vec4(c.tilt, Math.Max(c.flicker, f.hurtNow * 0.8f), (float)f.fit.eyes, f.talk);
                if (f.own || f.kind != Creature.None || f.infected > 0.85f || f.solid < 0.5f) continue; int id = r.Index("head"), ch = r.Index("chest"); if (f.fit.head > 0) parts.Add(new Part(Named("head", f.fit.head), r.place[id] + r.turn[id] * (new Vec3(0, 0.80f, 0) - r.bones[id].rest), r.turn[id], f.glow)); if (f.fit.back > 0) parts.Add(new Part(Named("back", f.fit.back), r.place[ch] + r.turn[ch] * (new Vec3(0, 0.49f, -0.15f) - r.bones[ch].rest), r.turn[ch] * Quat.FromYaw(Mathx.Pi), f.glow));
            }
        }
        /// <summary>What shows where the skin is torn.</summary>
        static Vec3 Inner(Creature c) => c switch { Creature.Stalker => new Vec3(0.34f, 0.03f, 0.05f), Creature.Brute => new Vec3(0.36f, 0.055f, 0.025f), Creature.Howler => new Vec3(0.30f, 0.075f, 0.025f), Creature.Spore => new Vec3(0.12f, 0.42f, 0.24f), Creature.Warden => new Vec3(0.20f, 0.05f, 0.04f), Creature.Origin => new Vec3(0.36f, 0.10f, 0.42f), _ => new Vec3(0.10f, 0.004f, 0.004f) };
        static readonly Dictionary<int, string> names = new Dictionary<int, string>(); static string Named(string kind, int n) { int k = n + (kind == "head" ? 0 : 1000); if (!names.TryGetValue(k, out string s)) names[k] = s = kind + n; return s; }

        /// <summary>Three rows of four: to a place, turned, stretched, from where it rested.</summary>
        public static void Matrix(Vec3 p, Quat q, Vec3 s, Vec3 rest, float[] m, int o)
        {
            float x = q.x, y = q.y, z = q.z, w = q.w; float a = (1 - 2 * (y * y + z * z)) * s.x, b = 2 * (x * y - z * w) * s.y, c = 2 * (x * z + y * w) * s.z, d = 2 * (x * y + z * w) * s.x, e = (1 - 2 * (x * x + z * z)) * s.y, f = 2 * (y * z - x * w) * s.z, g = 2 * (x * z - y * w) * s.x, h = 2 * (y * z + x * w) * s.y, i = (1 - 2 * (x * x + y * y)) * s.z;
            m[o] = a; m[o + 1] = b; m[o + 2] = c; m[o + 3] = p.x - (a * rest.x + b * rest.y + c * rest.z); m[o + 4] = d; m[o + 5] = e; m[o + 6] = f; m[o + 7] = p.y - (d * rest.x + e * rest.y + f * rest.z); m[o + 8] = g; m[o + 9] = h; m[o + 10] = i; m[o + 11] = p.z - (g * rest.x + h * rest.y + i * rest.z);
        }
    }
}
