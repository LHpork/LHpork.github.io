using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The wand and its 33 spells, as one sees them. Every spell has five moments: it gathers at the tip, it leaves the wand, it travels or stays, it
    /// meets something, and it passes. Shapes are worked out from the age of an effect and a number of its own, so that nothing has to be kept, freed or
    /// sent: what is over is no longer drawn. The higher the rank, the more goes with it.
    /// </summary>
    public sealed partial class Magic
    {
        sealed class Play_ { public EventKind kind; public Art art; public Vec3 at, dir, to, room; public int by, target, tier; public float value, age, life, bright, beat; public uint seed; public bool met; public Reaction extra_; }
        struct Bit { public Vec3 at, v; public float size, age, life, hot, seed; public Vec3 home; public bool hangs; }
        readonly List<Play_> plays = new List<Play_>(); readonly Bit[] bits = new Bit[72]; int nextBit; readonly float[] gather = new float[MatchState.Players], gathers = new float[MatchState.Players], struck = new float[MatchState.Players], beats = new float[MatchState.Players], bondFor = new float[MatchState.Players]; readonly Vec3[] aim = new Vec3[MatchState.Players];
        readonly float[] woven = new float[64], weaveBeat = new float[64]; readonly byte[] wove = new byte[64]; readonly Bound[] bonds = new Bound[MatchState.Players]; readonly Vec3[] above = new Vec3[64]; float lastFlash = -9, trauma, full = 1;
        /// <summary>How far the picture of somebody at a screen is turned by what bursts near them. Never used in a headset.</summary>
        public Quat Tremble { get { float k = trauma * trauma * g.settings.shake * (g.settings.reducedFlashes ? 0.5f : 1); if (k < 1e-4f) return Quat.Identity; float N(float f, float o) => ((float)Math.Sin(time * f + o) + (float)Math.Sin(time * f * 1.71f + o * 2.3f)) * 0.5f; return Quat.AxisAngle(Vec3.Up, 0.030f * k * N(47, 1)) * Quat.AxisAngle(Vec3.Right, 0.034f * k * N(53, 4)) * Quat.AxisAngle(Vec3.Forward, 0.022f * k * N(41, 7)); } }
        void Forget() { plays.Clear(); Array.Clear(bits, 0, bits.Length); Array.Clear(gather, 0, gather.Length); Array.Clear(wove, 0, wove.Length); Array.Clear(bonds, 0, bonds.Length); trauma = 0; }

        // ---- small things everything is made of

        static float Rnd(uint seed, int i) { uint x = seed * 374761393u + (uint)i * 668265263u + 1274126177u; x = (x ^ (x >> 13)) * 1274126177u; return ((x ^ (x >> 16)) & 0xffffff) / 16777216f; }
        static Vec3 Way_(uint seed, int i) { float a = Rnd(seed, i) * Tau, y = Rnd(seed, i + 977) * 2 - 1, r = (float)Math.Sqrt(Math.Max(0, 1 - y * y)); return new Vec3((float)Math.Cos(a) * r, y, (float)Math.Sin(a) * r); }
        static float Sin(float v) => (float)Math.Sin(v); static float Cos(float v) => (float)Math.Cos(v); static Vec3 Round(float a, float r, float y = 0) => new Vec3(Cos(a) * r, y, Sin(a) * r); static float In(float t, float a) => Mathx.Clamp01(t / a); static float Out(float age, float life, float tail) => Mathx.Clamp01((life - age) / tail);
        /// <summary>How many of something: fewer on a weak machine and far away.</summary>
        int N(int n, Vec3 at) => Math.Max(1, (int)(n * full * (Vec3.Distance(at, eye) > 13 ? 0.55f : 1) + 0.5f));
        /// <summary>A face that stands along a line and turns to whoever looks. Along it the picture goes from 0 to "long".</summary>
        void Tall(Vec3 a, Vec3 b, float wa, float wb, Look how, Vec3 color, float glow, float k, float shape, float seed, float to = 1, Vec3 side = default)
        {
            if (count >= Most || k < 0.004f) return; Vec3 d = b - a; float long_ = d.Length; if (long_ < 1e-4f) return; d = d / long_; if (how == Look.Flame) { float near = 0.25f + 0.8f * Math.Max(wa, wb); k *= Mathx.Clamp01((Vec3.Distance(eye, a + d * Mathx.Clamp(Vec3.Dot(eye - a, d), 0, long_)) - near) / (0.35f + 0.5f * near)); if (k < 0.004f) return; } else if (how == Look.Feather) k *= Mathx.Clamp01((Vec3.Distance(eye, (a + b) * 0.5f) - 0.45f) / 0.5f); Vec3 x = side; if (side == default) { x = Vec3.Cross(d, (eye - (a + b) * 0.5f).Normalized); x = x.SqrLength > 1e-5f ? x.Normalized : Vec3.Right; } Put(0, a - x * wa, -1, 0, how, glow, shape, seed, color, k); Put(1, a + x * wa, 1, 0, how, glow, shape, seed, color, k); Put(2, b + x * wb, 1, to, how, glow, shape, seed, color, k); Put(3, b - x * wb, -1, to, how, glow, shape, seed, color, k); count++;
        }
        void Flat(Vec3 at, float r, Look how, Vec3 color, float glow, float k, float shape, float seed, float turn = 0) { float c = Cos(turn) * r, n = Sin(turn) * r; if (how != Look.Smoke) glow *= Mathx.Lerp(1, 0.5f, Mathx.Clamp01((r - 1) / 3)); Face(at, new Vec3(c, 0, n), new Vec3(-n, 0, c), how, color, glow, k, shape, seed % 64); }
        /// <summary>A picture that faces the eye, unless the eye is inside it.</summary>
        void Board(Vec3 at, float size, Look how, Vec3 color, float glow, float k, float shape, float seed) { float d = Vec3.Distance(at, eye), near = how == Look.Shock || how == Look.Hexes ? 0.28f : 0.28f + 0.45f * size; k *= Mathx.Clamp01((d - near) / (0.5f + 0.3f * size)); if (k > 0.004f) Facing(at, size, how, color, glow, k, shape, seed % 64); }
        void Lamp(Vec3 at, Vec3 color, float k, float range) { if (k > 0.02f) lamps.Add((at, color * k, range)); }
        void Bolt(Vec3 a, Vec3 b, uint seed, float wide, Vec3 c, Vec3 hot, float k, int forks = 3) { float d = Vec3.Distance(a, b); int n = Math.Min(16, 6 + (int)(d * 1.6f)); Jagged(a, b, 0.10f + d * 0.035f, seed, wide * 2.4f, c, 5 * k, n); Jagged(a, b, 0.10f + d * 0.035f, seed, wide, hot, 8 * k, n); for (int i = 0; i < forks; i++) { float u = Rnd(seed, i) * 0.8f + 0.1f; Vec3 o = Vec3.Lerp(a, b, u); Jagged(o, o + ((b - a).Normalized * 0.5f + Way_(seed, i * 3)).Normalized * (0.25f + d * 0.11f), 0.10f, seed + 31 + (uint)i, wide * 0.5f, c, 4.5f * k, 5); } }
        uint Turn(uint seed, float every = 17) => seed + (uint)(time * (calm < 1 ? 5 : every)) * 31;

        /// <summary>A bush of flames that stands on a place. way: where it licks to.</summary>
        void Fire(Vec3 at, Vec3 way, float wide, float high, int n, float k, Vec3 c, uint seed, float glow = 2.3f) { for (int i = 0; i < n; i++) { float a = Rnd(seed, i) * Tau, r = (float)Math.Sqrt(Rnd(seed, i + 40)) * wide, h = high * (0.55f + 0.6f * Rnd(seed, i + 80)); Vec3 o = at + Round(a, r); Tall(o, o + (way + Way_(seed, i) * 0.25f).Normalized * h, h * 0.36f, h * 0.30f, Look.Flame, c, glow, k, 1, (seed + (uint)i * 7) % 60); } }
        /// <summary>Smoke that spreads and thins out. It is lit by the room it is in, and covers what is behind it.</summary>
        void Billows(Vec3 at, Vec3 way, float far, float size, int n, float t, float k, Vec3 color, uint seed, float glow = 0) { if (k < 0.01f) return; Vec3 l = glow > 0 ? color * glow : color.Times(g.particles.light(at)) * 1.9f; for (int i = 0; i < n; i++) { Vec3 w = Way_(seed, i); float e = Ease(t) * (0.55f + 0.6f * Rnd(seed, i + 9)); Board(at + w * (far * e) + way * (t * (0.6f + 0.6f * Rnd(seed, i + 5))), size * (0.55f + 0.95f * Ease(t)) * (0.7f + 0.6f * Rnd(seed, i + 3)), Look.Smoke, l, 1.8f, k * (1 - t) * 0.85f, 1, seed + (uint)i * 5); } }
        /// <summary>A six-sided crystal with a point.</summary>
        void Crystal(Vec3 root, Vec3 way, float len, float fat, Vec3 c, float k, uint seed)
        {
            if (len < 0.01f) return; way = way.Normalized; Frame(way, out Vec3 x, out Vec3 y); float turn = Rnd(seed, 1) * Tau; for (int i = 0; i < 6; i++) { float a = turn + i * Tau / 6, b = a + Tau / 6, m = (a + b) / 2; Vec3 n = x * Cos(m) + y * Sin(m), A = x * Cos(a) + y * Sin(a), B = x * Cos(b) + y * Sin(b), mid = root + way * (len * 0.5f); if (Vec3.Dot(n, eye - mid - n * fat) < 0) continue; float lit = Mathx.Clamp01(0.45f + 0.55f * Vec3.Dot(n, new Vec3(0.4f, 0.75f, 0.53f))) * (0.75f + 0.5f * Rnd(seed, i + 20)); Vec3 up = root + way * (len * (0.62f + 0.16f * Rnd(seed, 2))), tip = root + way * len;
                if (count + 2 > Most) return; Put(0, root + A * fat, -1, 0, Look.Ice, 0.85f, lit, seed % 60, c, k); Put(1, root + B * fat, 1, 0, Look.Ice, 0.85f, lit, seed % 60, c, k); Put(2, up + B * (fat * 0.86f), 1, 0.7f, Look.Ice, 0.85f, lit, seed % 60, c, k); Put(3, up + A * (fat * 0.86f), -1, 0.7f, Look.Ice, 0.85f, lit, seed % 60, c, k); count++; lit = Math.Min(1, lit * 1.25f); Put(0, up + A * (fat * 0.86f), -1, 0.7f, Look.Ice, 1.0f, lit, seed % 60, c, k); Put(1, up + B * (fat * 0.86f), 1, 0.7f, Look.Ice, 1.0f, lit, seed % 60, c, k); Put(2, tip, 0.2f, 1, Look.Ice, 1.0f, lit, seed % 60, c, k); Put(3, tip, -0.2f, 1, Look.Ice, 1.0f, lit, seed % 60, c, k); count++; }
        }
        /// <summary>A line that winds round an axis, as bright at one end as it is faint at the other.</summary>
        void Coil(Vec3 a, Vec3 b, float ra, float rb, float turns, float phase, float wide, Vec3 c, float glow, float k, int parts, float seed) { Vec3 d = b - a; if (d.SqrLength < 1e-6f) return; Frame(d.Normalized, out Vec3 x, out Vec3 y); Vec3 last = default; float before = 0; for (int i = 0; i <= parts; i++) { float u = i / (float)parts, w = phase + u * turns * Tau, r = Mathx.Lerp(ra, rb, u); Vec3 p = a + d * u + (x * Cos(w) + y * Sin(w)) * r; float here = k * Mathx.Clamp01((Vec3.Distance(p, eye) - 0.45f) / 0.55f); if (i > 0) Ribbon(last, p, wide * (0.3f + 0.7f * (i - 1) / parts), wide * (0.3f + 0.7f * u), c, glow, before * (i - 1) / parts, here * u, u, u, seed); last = p; before = here; } }
        void Cube(Vec3 at, float size, float hot, float k, float seed, Vec3 stone) { Board(at, size, Look.Rock, stone.Times(g.particles.light(at)) * 2.2f + new Vec3(0.03f, 0.03f, 0.03f), 1.7f, k, hot, seed); }
        static readonly Vec3 Stone = new Vec3(0.46f, 0.42f, 0.39f), Soot_ = new Vec3(0.16f, 0.14f, 0.13f), Dust_ = new Vec3(0.48f, 0.45f, 0.41f), Flame_ = new Vec3(1, 0.34f, 0.07f), Gold = new Vec3(1, 0.74f, 0.30f), Violet = new Vec3(0.50f, 0.20f, 1);
        void Throw(Vec3 at, Vec3 way, int n, float speed, float size, float hot, bool violet = false) { n = N(n, at); for (int i = 0; i < n; i++) { Vec3 v = (way + Any(0.8f)) * (speed * rng.Range(0.4f, 1.2f)); bits[nextBit] = new Bit { at = at + Any(0.15f), v = v, size = size * rng.Range(0.4f, 1.3f), life = rng.Range(1.1f, 2.6f), hot = hot * rng.Range(0.3f, 1.2f), seed = (rng.Range(0, 30) * 2 + (violet ? 1 : 0)) % 64 }; nextBit = (nextBit + 1) % bits.Length; } }
        void Embers(Vec3 at, Vec3 way, int n, float speed, Vec3 c, float rise = 0.7f) { n = N(n, at); for (int i = 0; i < n; i++) g.particles.Mote(at + Any(0.08f), (way + Any(0.9f)) * (speed * rng.Range(0.25f, 1.1f)), c * 4, rng.Range(0.008f, 0.024f), rng.Range(0.4f, 1.2f), rise, i % 2 == 0 ? 0.022f : 0); }
        /// <summary>Never more than three bright flashes in a second, whatever is cast.</summary>
        float Flash() { if (time - lastFlash < 0.36f && time >= lastFlash) return 0.28f * calm; lastFlash = time; return calm; }
        void Quake(Vec3 at, float strong, float far) { trauma = Math.Max(trauma, strong * Mathx.Clamp01(1 - Vec3.Distance(at, eye) / far)); g.unrest.Shake(at, strong, far * 0.7f); }
        Vec3 Roof(Vec3 at) => g.place.world.Raycast(at + Vec3.Up * 0.2f, at + Vec3.Up * 11, out Hit h, 0) ? h.position + Vec3.Down * 0.05f : at + Vec3.Up * 11;
        void Mark(Vec3 at, float soot, float hole = 0) { if (Remains.Surface(g.place, at, out Hit h)) { if (soot > 0) g.remains.Soot(h.position, h.normal, soot); if (hole > 0) g.remains.Hole(h.position, h.normal, hole); } }

        // ---- where they stand

        /// <summary>The tip of somebody's wand.</summary>
        Vec3 Point_(int i) { Actor a = s.actors[i]; Pose p = Of(i); int h = a.wand > 0 ? a.wand - 1 : g.body.Main; return Mage.Tip(p.Hand(h), i == g.Seat ? g.body.Drawn_(h) : p.HandRot(h)); }
        Vec3 Aim(int i) { Actor a = s.actors[i]; int h = a.wand > 0 ? a.wand - 1 : g.body.Main; return (i == g.Seat ? g.body.Drawn_(h) : Of(i).HandRot(h)).Forward; }
        bool Known(int i) => s != null && i >= 0 && i < s.actors.Length && s.actors[i].used; int Tier(int i) => Known(i) ? (int)ArtInfo.RankOf(s.actors[i].mage) : 0; static Vec3 Glow(int tier) => ThingShow.Rgb(Outbreak.Simulation.Cast.RankInk[tier]);

        // ---- what the host says

        void Told(in GameEvent e)
        {
            switch (e.kind)
            {
                case EventKind.WandOut: case EventKind.WandAway: if (Known(e.actor)) { int t = Tier(e.actor); for (int i = 0; i < 5 + t * 2; i++) g.particles.Mote(e.position + Any(0.10f), Any(0.5f) + Vec3.Up * 0.3f, Glow(t) * 3, rng.Range(0.006f, 0.016f), rng.Range(0.3f, 0.8f), 0.2f); } break;
                case EventKind.ArtCharge: if (e.actor >= 0 && e.actor < gather.Length) { gather[e.actor] = 0; gathers[e.actor] = Math.Max(0.05f, e.value); } break;
                case EventKind.ArtCast: { Art k = ArtInfo.Unpack(e.extra, out float pitch); var p = New(e, k, 1.1f); p.dir = SpellInfo.Way(e.value, pitch); if (e.actor >= 0 && e.actor < aim.Length) aim[e.actor] = p.dir; ArtInfo i = ArtInfo.Of(k); p.to = At(e.target, out Vec3 t) ? t : g.place.world.SphereCast(p.at, p.at + p.dir * Math.Max(1, i.reach), 0.08f, out Hit h, ColliderFlags.Minor) ? h.position : p.at + p.dir * Math.Max(1, i.reach); if (i.Speed > 0) p.life = Math.Max(0.6f, i.Flight(p.at, p.to) + 0.4f); Leaves(p, i); break; }
                case EventKind.ArtHit: Meets_(e); break;
                case EventKind.ArtFall: New(e, (Art)Mathx.Clamp(e.extra, 0, ArtInfo.Count - 1), Math.Max(0.1f, e.value)).room = Roof(e.position); break;
                case EventKind.ArtOver: if (e.extra >= 64) Passes(New(e, (Art)Mathx.Clamp(e.extra - 64, 0, ArtInfo.Count - 1), 1.6f)); else Sheds(e.actor, (Guise)e.extra, e.position); break;
                case EventKind.ArtReaction: Reacts(New(e, 0, 0.9f), (Reaction)e.extra); break;
                case EventKind.ArtLevel: { var p = New(e, 0, (e.target & 1) != 0 ? 3.4f : 1.7f); p.value = e.target & 1; p.target = -1; p.tier = (int)ArtInfo.RankOf(Mathx.Clamp(e.extra, 1, ArtInfo.Top)); if (At(e.actor, out Vec3 c)) p.at = Under(c); break; }
            }
        }
        Play_ New(in GameEvent e, Art art, float life) { if (plays.Count > 70) plays.RemoveAt(0); var p = new Play_ { kind = e.kind, art = art, at = e.position, to = e.position, by = e.actor, target = e.target, value = e.value, life = life, seed = (uint)rng.Range(1, 99999), tier = Tier(e.actor), dir = e.actor >= 0 && e.actor < aim.Length && aim[e.actor] != default ? aim[e.actor] : Vec3.Forward }; plays.Add(p); return p; }

        // ---- a frame

        void Arts(float dt)
        {
            int q = g.settings.quality; full = q == 0 ? 0.45f : q == 1 ? 0.75f : q == 2 ? 1 : 1.35f; trauma = Math.Max(0, trauma - dt * 1.7f); if (s.weaves != null) for (int i = 0; i < s.weaves.Length && i < wove.Length; i++) { Weave w = s.weaves[i]; if (w.code != wove[i]) { wove[i] = w.code; woven[i] = 0; weaveBeat[i] = 0; if (w.On) above[i] = Roof(w.position); } if (!w.On) continue; woven[i] += dt; if (Vec3.Distance(w.position, eye) < 46) Lasts_(w, i, dt); }
            for (int i = plays.Count - 1; i >= 0; i--) { Play_ p = plays[i]; p.age += dt; if (p.age >= p.life) { plays.RemoveAt(i); continue; } if (Vec3.Distance(p.at, eye) > 46) continue; switch (p.kind) { case EventKind.ArtCast: Flies(p, ArtInfo.Of(p.art), dt); break; case EventKind.ArtHit: Bursts(p, ArtInfo.Of(p.art), dt); break; case EventKind.ArtFall: Falls(p, dt); break; case EventKind.ArtOver: Fades(p, ArtInfo.Of(p.art)); break; case EventKind.ArtReaction: Reacting(p); break; case EventKind.ArtLevel: Rises(p, dt); break; } }
            Strokes(dt); for (int i = 0; i < s.actors.Length && i < gather.Length; i++) { Actor a = s.actors[i]; if (!a.used || !a.InPlay) { bonds[i] = Bound.None; continue; } Held_(i, a, dt); if (a.Survivor && Vec3.Distance(Of(i).head, eye) < 30) { struck[i] = Math.Max(0, struck[i] - dt * 2.6f); if (a.weaving != 0) { gather[i] += dt; Gathers(i, a, dt); } Wears(i, a, dt); } }
            for (int i = 0; i < bits.Length; i++) { ref Bit b = ref bits[i]; if (b.life <= 0) continue; b.age += dt; if (b.age >= b.life) { b.life = 0; continue; } b.v += Vec3.Down * (9.8f * dt); Vec3 to = b.at + b.v * dt; if (b.v.SqrLength > 0.05f && g.place.world.Raycast(b.at, to + b.v.Normalized * b.size, out Hit h, ColliderFlags.Minor)) { b.v = (b.v - h.normal * (2 * Vec3.Dot(b.v, h.normal))) * 0.34f; if (b.v.Length < 0.5f) b.v = Vec3.Zero; } else if (b.v.SqrLength > 0.01f) b.at = to; else b.v = Vec3.Zero; b.hot = Math.Max(0, b.hot - dt * 0.7f); Cube(b.at, b.size, b.hot * 2, Out(b.age, b.life, 0.5f), b.seed, Stone); }
        }

        // ---- it gathers

        void Gathers(int i, Actor a, float dt)
        {
            ArtInfo k = ArtInfo.Of(a.weaving - 1); float whole = Math.Max(0.06f, gathers[i]), t = Mathx.Clamp01(gather[i] / whole), e = t * t * (3 - 2 * t); Vec3 tip = Point_(i), way = Aim(i); int tier = Tier(i); bool own = i == g.Seat; float big = (own ? 0.55f : 1) * (0.7f + k.level / 180f); Vec3 c = k.First, h = k.Second; uint seed = (uint)(i * 91 + a.weaving * 13); Frame(way, out Vec3 x, out Vec3 y); float beat = beats[i] += dt;
            Lamp(tip, c, (1.5f + 5 * e) * (0.9f + 0.1f * Sin(time * 21)), 3 + 3 * e); int strands = N(4 + tier, tip); for (int n = 0; n < strands; n++)
            {   // it is drawn in from all round, each element in its own way
                float u = (Rnd(seed, n) + time * (1.1f + 0.5f * Rnd(seed, n + 9))) % 1, r = big * 0.42f * (1 - u) * (1 - u * 0.3f), w = Rnd(seed, n + 5) * Tau + u * 3.2f; Vec3 from = tip + (x * Cos(w) + y * Sin(w)) * r + way * (0.10f * big * Sin(w * 2)), to = tip + (x * Cos(w + 0.55f) + y * Sin(w + 0.55f)) * (r * 0.72f); float f = Sin(u * (float)Math.PI) * e;
                switch (k.element) { case Element.Fire: Tall(from, to + Vec3.Up * (0.06f * big), 0.035f * big, 0.02f * big, Look.Flame, c, 2.4f, f, 1, n * 7 % 60); break; case Element.Storm: if (n % 2 == 0) Jagged(from, tip, 0.05f * big, Turn(seed + (uint)n), 0.010f * big, h, 5 * f, 4); else Ribbon(from, to, 0.004f, 0.012f * big, c, 4, 0, f, 0, 1, n); break; case Element.Frost: Ribbon(from, to, 0.003f, 0.010f * big, h, 2.4f, 0, f, 0, 1, n); if (n % 2 == 0) Board(from, 0.035f * big, Look.Frost, h, 2.4f, f, 1, seed + (uint)n); break; case Element.Void: Ribbon(from, to, 0.003f, 0.022f * big, c, 2.8f, 0, f, 0, 1, n); break; case Element.Light: Tall(tip + (from - tip) * 1.5f, tip, 0.006f, 0.02f * big, Look.Beam, c, 2, f * 0.8f, 0.5f, n); break; default: Ribbon(from, to, 0.003f, 0.016f * big, c, 3.6f, 0, f, 0, 1, n); break; }
            }
            switch (k.element)
            {   // and what grows at the tip
                case Element.Arcane: for (int n = 0; n < 3; n++) { float w = time * 6 + n * Tau / 3; Rune(tip + (x * Cos(w) + y * Sin(w)) * (0.11f * big * (1.2f - 0.7f * t)), 0.026f * big, h, 3.4f, e, (int)seed + n); } Orb(tip, 0.16f * big * (0.4f + 0.6f * e), c, 5, e, seed); break;
                case Element.Fire: Board(tip, (0.05f + 0.10f * e) * big, Look.Sun, c, 2.6f, e, 1, seed); Fire(tip, Vec3.Up * 1.2f - way * 0.3f, 0.01f, 0.20f * big * e, N(3, tip), e, c, seed); break;
                case Element.Frost: for (int n = 0; n < 5; n++) { float w = n * Tau / 5 + time * 1.2f; Crystal(tip + way * 0.01f, way * 0.8f + x * Cos(w) + y * Sin(w), 0.10f * big * e * (0.7f + 0.5f * Rnd(seed, n)), 0.010f * big, c, e, seed + (uint)n); } if (beat > 0.05f) g.particles.Mist(tip, Vec3.Down * 0.25f, 0.05f, new Vec3(0.6f, 0.8f, 0.95f), 0.05f); break;
                case Element.Storm: for (int n = 0; n < 3; n++) Jagged(tip + Way_(Turn(seed, 13), n) * (0.13f * big * e), tip + Way_(Turn(seed, 13), n + 7) * (0.13f * big * e), 0.05f * big, Turn(seed + (uint)n * 3), 0.008f * big, h, 6 * e, 5); Orb(tip, 0.13f * big, c, 5 * e, 1, seed); break;
                case Element.Void: Board(tip, (0.07f + 0.13f * e) * big, k.art == Art.TimeStop ? Look.Clock : Look.Hole, c, 2.4f, e, k.art == Art.TimeStop ? time * 2 : 1, seed); break;
                default: Orb(tip, 0.26f * big * e, c, 5, e, seed); for (int n = 0; n < 2; n++) { float w = time * (2.4f - 5 * n); Ring(tip, (x * Cos(w) + way * Sin(w)).Normalized, y, 0.10f * big * e, time, h, 2.2f, e, 1, seed); } break;
            }
            if (k.art == Art.MagicShield) for (int n = 0; n < 6; n++) { float w = n * Tau / 6 + time; Board(tip + (x * Cos(w) + y * Sin(w)) * (0.13f * e), 0.05f, Look.Hexes, c, 2, e, 0, n); } if (k.art == Art.CelestialWings || k.art == Art.Resurrection) for (int n = 0; n < 6; n++) { float w = n * Tau / 6 + time * 2; Vec3 o = x * Cos(w) + y * Sin(w); Tall(tip + o * 0.03f, tip + o * (0.17f * big * e) + way * 0.05f, 0.022f * big, 0.022f * big, Look.Feather, h, 2, e, 1, n); } if (k.art == Art.Push) { float u = time * 2.5f % 1; Ring(tip + way * 0.06f, x, y, 0.20f * big * (1 - u), 0, c, 2.6f, e * u, 1, seed); }
            if (k.art == Art.MeteorStrike || k.art == Art.MeteorShower || k.art == Art.PlanetaryDevastation) for (int n = 0; n < 5; n++) { float w = time * 3 + n * Tau / 5; Cube(tip + (x * Cos(w) + y * Sin(w)) * (0.15f * big), 0.022f * big, 1.6f * e, e, n * 2, Stone); }
            if (tier >= (int)MageRank.Expert || k.level >= 51) { float o = In(t, 0.6f); Ring(tip + way * 0.10f, x, y, 0.20f * big, time * 0.9f, c, 2.1f, e, o, seed); if (tier >= (int)MageRank.Master) Ring(tip + way * 0.19f, x, y, 0.13f * big, -time * 1.6f, h, 2, e, o, seed + 4); if (tier >= (int)MageRank.Grandmaster) Ring(tip - way * 0.08f, x, y, 0.33f * big, -time * 0.5f, c, 1.5f, e * 0.8f, o, seed + 9); }
            if (tier < (int)MageRank.Adept && k.level < 76) return; Vec3 feet = Under(Of(i).Chest); if (k.level >= 26) Ring(feet, Vec3.Right, Vec3.Forward, (0.5f + k.level / 220f) * Ease(t), time * 0.5f, c, 1.5f, e * 0.85f, t, seed + 2);
            if (tier >= (int)MageRank.Demigod) for (int n = 0; n < N(7, feet); n++) { float w = Rnd(seed, n) * Tau + time * 0.5f, r = 0.55f + 0.5f * Rnd(seed, n + 4); Cube(feet + Round(w, r, (0.15f + 0.8f * Rnd(seed, n + 8)) * e + 0.05f * Sin(time * 3 + n)), 0.03f + 0.03f * Rnd(seed, n + 2), 0.5f, e, n * 2 + 1, Stone); }
            if (tier >= (int)MageRank.God && !own) Board(Of(i).head - Of(i).headRot.Forward.Flat.Normalized * 0.5f + Vec3.Up * 0.1f, 0.9f * e, Look.Rift, c, 1.7f, e * 0.8f, e * 0.75f, seed);
        }

        // ---- it leaves the wand, and flies

        void Leaves(Play_ p, ArtInfo k)
        {
            Vec3 tip = Known(p.by) ? Point_(p.by) : p.at; if (Vec3.Distance(tip, p.at) < 1) p.at = tip; p.bright = k.level >= 11 ? Flash() : calm * 0.6f; int n = 8 + p.tier * 3; for (int i = 0; i < N(n, p.at); i++) g.particles.Mote(p.at + Any(0.04f), p.dir * rng.Range(0.8f, 3.4f) + Any(0.9f), i % 3 == 0 ? k.Second * 4 : k.First * 4, rng.Range(0.007f, 0.022f), rng.Range(0.25f, 0.8f), k.element == Element.Fire ? 0.7f : k.element == Element.Frost ? -1.2f : 0.1f, 0.02f); Vec3 chest = Known(p.by) ? Of(p.by).Chest : p.at; if (k.element == Element.Fire && k.level > 10) g.particles.Puff(p.at, p.dir * 0.8f, 0.10f, 0.9f, Soot_, 0.3f);
            switch (k.art)
            {
                case Art.MagicShield: struck[Math.Max(0, p.by)] = 2.6f; break; case Art.InfernoWave: Quake(p.at, 0.35f, 9); break; case Art.Dragonfire: Quake(p.at, 0.3f, 8); break;
                case Art.CelestialWings: p.life = 1.5f; for (int i = 0; i < N(26, chest); i++) g.particles.Mote(chest + Any(0.4f), Any(1.6f) + Vec3.Up, k.First * 3, rng.Range(0.01f, 0.03f), rng.Range(0.8f, 1.8f), -0.3f); break;
                case Art.GodForm: p.life = 2.4f; p.room = Roof(chest); Quake(chest, 0.8f, 20); Embers(chest, Vec3.Up, 60, 4, Gold, 0.4f); break; case Art.TimeStop: p.life = 1.3f; Quake(chest, 0.4f, 18); break; case Art.Supernova: p.life = 1.1f; break;
            }
        }
        void Flies(Play_ p, ArtInfo k, float dt)
        {
            float t = p.age / 0.5f, f = Mathx.Clamp01(1 - t); f *= f; bool own = p.by == g.Seat; float big = (own ? 0.55f : 1) * (0.75f + k.level / 200f); Vec3 c = k.First, h = k.Second; Frame(p.dir, out Vec3 x, out Vec3 y); if (f > 0)
            {   // the stroke of the wand, and what bursts out of its tip
                Vec3 o = p.at - p.dir * 0.10f, last = default; for (int i = 0; i <= 9; i++) { float u = i / 9f, w = Mathx.Lerp(2.6f, 0.2f, u) - p.age * 1.5f, r = 0.24f * big * (1.1f - 0.6f * u); Vec3 q = o + (x * Cos(w) + y * Sin(w)) * r + p.dir * (0.16f * u * big); if (i > 0) Ribbon(last, q, 0.018f * big * (u - 0.1f), 0.018f * big * u, c, 4.2f, f * (u - 0.1f), f * u, u, u, p.seed % 50); last = q; }
                Face(p.at + p.dir * (0.1f + 0.5f * t), x * (0.34f * big * Ease(t) + 0.04f), y * (0.34f * big * Ease(t) + 0.04f), Look.Shock, c, 2.6f, f, 0.4f, p.seed % 60); Orb(p.at, 0.34f * big * (1 - 0.5f * t), c, 6 * p.bright, f, p.seed); Lamp(p.at, c, 8 * p.bright * f, 7);
                switch (k.element) { case Element.Fire: for (int i = 0; i < N(5, p.at); i++) { Vec3 w = (p.dir + Way_(p.seed, i) * 0.55f).Normalized; Tall(p.at, p.at + w * (0.5f * big * Ease(t)), 0.05f * big, 0.12f * big, Look.Flame, c, 2.6f, f, 1, i * 9); } break; case Element.Storm: for (int i = 0; i < 4; i++) Jagged(p.at, p.at + (p.dir * 0.4f + Way_(Turn(p.seed), i)).Normalized * (0.34f * big), 0.06f, Turn(p.seed + (uint)i), 0.010f * big, h, 6 * f, 5); break; case Element.Frost: for (int i = 0; i < N(6, p.at); i++) Crystal(p.at + Way_(p.seed, i) * (0.3f * Ease(t) * big), Way_(p.seed, i) + p.dir, 0.07f * big, 0.008f * big, c, f, p.seed + (uint)i); break; case Element.Void: Board(p.at + p.dir * (0.2f * t), 0.3f * big * (1 - t * 0.6f), Look.Swirl, c, 2.6f, f, 4, p.seed); break; case Element.Light: for (int i = 0; i < 7; i++) { float w = i * Tau / 7 + p.seed; Tall(p.at, p.at + (x * Cos(w) + y * Sin(w) + p.dir * 0.3f).Normalized * (0.55f * big * (0.4f + Ease(t))), 0.015f, 0.05f * big, Look.Beam, c, 2.4f, f, 0.5f, i); } break; default: for (int i = 0; i < 4; i++) { float w = i * Tau / 4 + t * 2; Rune(p.at + (x * Cos(w) + y * Sin(w)) * (0.28f * big * Ease(t)) + p.dir * 0.1f, 0.04f * big, h, 3, f, (int)p.seed + i); } break; }
                if (p.tier >= (int)MageRank.Expert) { Ring(p.at + p.dir * 0.14f, x, y, 0.30f * big * (0.7f + 0.3f * Ease(t)), time * 1.4f, c, 2.3f, f, 1, p.seed); if (p.tier >= (int)MageRank.Master) Ring(p.at + p.dir * (0.24f + 0.4f * t), x, y, 0.20f * big, -time * 2, h, 2.1f, f, 1, p.seed + 5); if (p.tier >= (int)MageRank.Demigod && At(p.by, out Vec3 feet)) Flat(Under(feet), 1.4f * Ease(t * 0.7f), Look.Shock, Glow(p.tier), 1.8f, f, 0.5f, p.seed); }
            }
            switch (k.art)
            {
                case Art.ArcaneBolt: case Art.Ember: case Art.Fireball: case Art.FrostSpike: if (!p.met) Missile(p, k, big, dt); break;
                case Art.Push: { float u = p.age / 0.55f; if (u < 1) for (int i = 0; i < 3; i++) { float v = Mathx.Clamp01(u * 1.5f - i * 0.2f); if (v <= 0 || v >= 1) continue; Vec3 q = p.at + p.dir * (0.3f + 5 * Ease(v)); float r = 0.25f + 1.5f * Ease(v); Face(q, x * r, y * r, Look.Shock, i == 1 ? h : c, 2.2f, (1 - v) * 0.8f, 0.7f, p.seed % 50 + i); if (i == 0) for (int n = 0; n < N(12, q); n++) { float w = n * Tau / 12 + Rnd(p.seed, n); Vec3 o = x * Cos(w) + y * Sin(w); Ribbon(q + o * r * 0.55f - p.dir * (0.9f * v), q + o * r * 0.8f, 0.004f, 0.016f, h, 2.4f, 0, 1 - v, 0, 1, n); } } break; }
                case Art.CelestialWings: { float u = p.age / 1.5f; if (At(p.by, out Vec3 m)) { Coil(Under(m), m + Vec3.Up * 0.8f, 0.7f, 0.25f, 1.6f, time * 3, 0.03f, c, 3, 1 - u, 16, 3); Coil(Under(m), m + Vec3.Up * 0.8f, 0.7f, 0.25f, 1.6f, time * 3 + 3.14f, 0.03f, h, 3, 1 - u, 16, 5); Flat(Under(m), 1.8f * Ease(u), Look.Shock, c, 2, 1 - u, 0.6f, 4); } break; }
                case Art.GodForm: { float u = p.age / 2.4f, v = Out(p.age, 2.4f, 1.2f) * In(p.age, 0.2f); if (At(p.by, out Vec3 m)) { Vec3 feet = Under(m); Tall(feet, p.room, 1.1f * v, 1.5f * v, Look.Beam, Gold, 2, v * 0.8f, 0.5f, 4, 5); Flat(p.room, 2.6f * Ease(u * 2), Look.Window, new Vec3(1, 0.7f, 0.4f), 1.8f, v, Ease(u * 2), 5); for (int i = 0; i < 3; i++) Flat(feet + Vec3.Up * 0.02f, 5 * Ease(Mathx.Clamp01(u * 2 - i * 0.25f)), Look.Shock, i == 1 ? h : Gold, 2.4f, Mathx.Clamp01(1.25f - u * 2 + i * 0.25f) * v, 0.5f, i); Flat(feet, 2.4f, Look.Crack, Gold, 2.4f, v, Ease(u * 1.6f), 8); Lamp(m + Vec3.Up, Gold, 16 * v * calm, 14); } break; }
                case Art.TimeStop: { float u = p.age / 1.3f; if (At(p.by, out Vec3 m)) { Board(m, 14 * Ease(u), Look.Shock, c, 2, (1 - u) * 0.8f, 0.25f, 3); Flat(Under(m), 14 * Ease(u), Look.Shock, h, 2.2f, 1 - u, 0.3f, 7); } break; }
                case Art.SoulDrain: if (p.target < 0 && f > 0) Ribbon(p.at, p.to, 0.03f, 0.005f, c, 2.4f, f, 0, 0, 1, 2); break;
            }
        }
        void Missile(Play_ p, ArtInfo k, float big, float dt)
        {
            if (At(p.target, out Vec3 v) && Vec3.Distance(v, p.to) < 9 * dt + 0.6f) p.to = v; float all = k.Flight(p.at, p.to), u = p.age / all; if (u > 1.1f) return; u = Math.Min(1, u); Vec3 c = k.First, h = k.Second, d = p.to - p.at; float far = d.Length; if (far < 0.05f) return; d /= far; Frame(d, out Vec3 x, out Vec3 y); float bow = 0.10f * Math.Min(1, far / 5) * (Rnd(p.seed, 3) - 0.5f) * 2; Vec3 P(float w) => Vec3.Lerp(p.at, p.to, w) + (x * bow + y * Math.Abs(bow)) * Sin(w * (float)Math.PI); Vec3 at = P(u); float back = Math.Min(u, (k.art == Art.FrostSpike ? 1.5f : 1.1f) / far), rank = p.tier / 7f, size = 0.8f + 0.7f * rank;
            switch (k.art)
            {
                case Art.ArcaneBolt: for (int n = 0; n < (p.tier >= 2 ? 3 : 2); n++) { Vec3 last = default; const int Parts = 11; for (int i = 0; i <= Parts; i++) { float w = i / (float)Parts, q = u - back * (1 - w), turn = (q * far) * 7 + n * Tau / (p.tier >= 2 ? 3 : 2); Vec3 o = P(q) + (x * Cos(turn) + y * Sin(turn)) * (0.035f * size * (1.15f - w)); if (i > 0) Ribbon(last, o, 0.022f * size * (w - 0.09f), 0.022f * size * w, n == 1 ? h : c, 4, w - 0.09f, w, w, w, n + 3); last = o; } } Orb(at, 0.13f * size, c, 6, 1, p.seed); Ring(at, x, y, 0.075f * size, time * 9, h, 2.6f, 0.9f, 1, p.seed); Lamp(at, c, 3, 4); if (rng.Chance(dt * 45 * full)) g.particles.Mote(at, Any(0.4f) - d, c * 4, 0.012f, 0.35f, 0); break;
                case Art.Ember: for (int i = 0; i < 3; i++) Tall(at + d * 0.04f, at - d * (0.30f - 0.07f * i) * size + Way_(p.seed, i) * 0.03f, 0.05f * size, 0.02f, Look.Flame, c, 2.6f, 1, 1, i * 11); Orb(at, 0.10f * size, h, 5, 1, p.seed); Lamp(at, c, 3, 4); if (rng.Chance(dt * 60 * full)) Embers(at, -d, 1, 1, c); if (rng.Chance(dt * 18)) g.particles.Puff(at, Vec3.Up * 0.2f, 0.035f, 0.7f, Soot_, 0.22f); break;
                case Art.Fireball: { float r = 0.15f * size; for (int i = 0; i < N(7, at); i++) { Vec3 o = Way_(p.seed, i) * (r * 0.5f); float l = (0.45f + 0.5f * Rnd(p.seed, i + 3)) * size; Tall(at + o + d * r * 0.4f, at + o * 1.4f - d * l + Vec3.Up * (0.10f * l), r * 0.85f, r * 0.55f, Look.Flame, c, 2.5f, 0.95f, 1, i * 7); } Board(at, r * 1.9f, Look.Sun, c, 2.4f, 1, 1, p.seed); Coil(P(Math.Max(0, u - back)), at, 0.02f, r * 0.9f, 2.4f, -time * 12, 0.020f, h, 3, 0.8f, 12, 4); Lamp(at, c, 7 + Sin(time * 31), 7); if (rng.Chance(dt * 70 * full)) Embers(at, -d * 0.6f, 1, 1.6f, c); p.beat -= dt; if (p.beat < 0) { p.beat = 0.03f; g.particles.Puff(at - d * 0.3f, Vec3.Up * 0.35f - d * 0.5f, 0.10f * size, 1.1f, Soot_, 0.34f); } break; }
                case Art.FrostSpike: { Crystal(at - d * 0.30f * size, d, 0.52f * size, 0.034f * size, c, 1, p.seed); for (int i = 0; i < 3; i++) { float w = time * 14 + i * Tau / 3; Crystal(at - d * 0.18f + (x * Cos(w) + y * Sin(w)) * 0.07f * size, d, 0.16f * size, 0.011f * size, h, 0.9f, p.seed + (uint)i + 1); } Ribbon(P(Math.Max(0, u - back)), at, 0.01f, 0.05f * size, c, 1.9f, 0, 0.8f, 0, 1, 3); Coil(P(Math.Max(0, u - back)), at, 0.09f, 0.03f, 2, time * 9, 0.010f, h, 2.6f, 0.9f, 10, 6); Lamp(at, c, 3, 4.5f); if (rng.Chance(dt * 50 * full)) g.particles.Mote(at + Any(0.05f), Any(0.3f) - d * 0.8f, h * 2.4f, rng.Range(0.006f, 0.014f), 0.8f, -0.7f); p.beat -= dt; if (p.beat < 0) { p.beat = 0.04f; g.particles.Mist(at - d * 0.2f, Vec3.Down * 0.2f, 0.07f, new Vec3(0.6f, 0.8f, 0.95f), 0.05f); } break; }
            }
        }
    }
}
