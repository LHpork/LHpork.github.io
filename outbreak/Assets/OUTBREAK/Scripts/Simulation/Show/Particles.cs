using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>One corner of the particle mesh: place, place on the sheet, and colour with the light already in it (premultiplied; alpha 0 only adds).</summary>
    public struct PuffPoint { public float x, y, z, u, v; public uint color; public float glow; public const int Stride = 28; }

    /// <summary>
    /// Everything that floats, sprays or flashes: dust under a hand, sparks off steel, spores, smoke, splinters. One mesh, one picture, drawn in
    /// one go. There is a fixed number of them; when they run out, the oldest and faintest give way.
    /// </summary>
    public sealed class Particles
    {
        public const int Most = 640; public int budget = 420; public float flashes = 1;
        struct P { public Vec3 at, v, c; public float age, life, size, grow, turn, spin, alpha, add, fall, drag, stretch, rise; public byte tile, tiles, floor; public float ground; }
        P[] all = new P[Most]; int count; Rng rng = new Rng(9001); float time; public int Count => count; MatchWorld place; Vec3 eye;
        const byte Smoke = 0, Fire = 4, Bolt = 6, Glow = 8, Spark = 9, Ring = 10, Drop = 11, Motes = 12, Splinter = 13, Flare = 14, Splash = 15;
        static readonly Vec3 Dust = new Vec3(0.34f, 0.33f, 0.31f), Steam = new Vec3(0.55f, 0.6f, 0.62f), Water = new Vec3(0.35f, 0.5f, 0.55f), Hot = new Vec3(3.6f, 1.7f, 0.5f), Toxic = new Vec3(0.42f, 0.62f, 0.16f), Violet = new Vec3(0.5f, 0.16f, 0.42f), Electric = new Vec3(1.4f, 2.6f, 4.2f);
        /// <summary>How bright it is at a place, so that dust in a dark room is dark.</summary>
        public Func<Vec3, Vec3> light = _ => new Vec3(0.5f, 0.5f, 0.5f);

        public void Enter(MatchWorld w) { place = w; count = 0; }

        // ---- making them

        Vec3 Any(float r) => new Vec3(rng.Range(-r, r), rng.Range(-r, r), rng.Range(-r, r));
        ref P New() { int i = count; if (count >= Math.Min(budget, Most)) { i = 0; float worst = -1; for (int k = 0; k < 12; k++) { int j = rng.Range(0, count); float w = all[j].age / all[j].life; if (w > worst) { worst = w; i = j; } } } else count++; all[i] = new P { tiles = 1, alpha = 1, floor = 255, turn = rng.Range(0, Mathx.Tau) }; return ref all[i]; }

        public void Puff(Vec3 at, Vec3 v, float size, float life, Vec3 color, float alpha = 0.35f, float grow = 1.6f) { ref P p = ref New(); p.at = at; p.v = v + Any(0.15f); p.size = size * rng.Range(0.75f, 1.25f); p.grow = grow; p.life = life * rng.Range(0.7f, 1.2f); p.c = color.Times(light(at)); p.alpha = alpha; p.drag = 2.2f; p.tile = Smoke; p.tiles = 4; p.spin = rng.Range(-0.6f, 0.6f); p.rise = 0.05f; }
        public void Sparks(Vec3 at, Vec3 way, int n, float speed = 3, Vec3? color = null) { for (int i = 0; i < n; i++) { ref P p = ref New(); p.at = at; p.v = (way + Any(0.8f)) * speed * rng.Range(0.4f, 1.2f); p.size = 0.012f; p.life = rng.Range(0.25f, 0.7f); p.c = color ?? Hot; p.add = 1; p.fall = 9; p.stretch = 0.035f; p.tile = Spark; p.floor = 1; p.turn = 0; } }
        public void Flash(Vec3 at, float size, Vec3 color, float life = 0.12f, byte tile = Flare) { ref P p = ref New(); p.at = at; p.size = size; p.life = life; p.c = color * (0.35f + 0.65f * flashes); p.add = 1; p.tile = tile; }
        void Wave(Vec3 at, float to, float life, Vec3 color, float alpha) { ref P p = ref New(); p.at = at; p.size = 0.1f; p.grow = (to - 0.1f) / life; p.life = life; p.c = color * alpha; p.add = 1; p.tile = Ring; p.turn = 0; }
        void Drops(Vec3 at, Vec3 way, int n, float speed, Vec3 color) { for (int i = 0; i < n; i++) { ref P p = ref New(); p.at = at + Any(0.05f); p.v = (way + Any(0.7f)) * speed * rng.Range(0.4f, 1.1f); p.size = rng.Range(0.008f, 0.02f); p.life = rng.Range(0.4f, 0.8f); p.c = color.Times(light(at)) * 1.6f; p.alpha = 0.7f; p.fall = 9.8f; p.stretch = 0.02f; p.tile = Drop; p.turn = 0; p.floor = 2; } }
        /// <summary>What sprays out of a wound: drops that fly, and what hangs in the air for a moment.</summary>
        public void Spray(Vec3 at, Vec3 way, int n, float speed, Vec3 color, float glow) { Vec3 l = light(at); for (int i = 0; i < n; i++) { ref P p = ref New(); p.at = at + Any(0.03f); p.v = (way + Any(0.55f)) * speed * rng.Range(0.3f, 1.15f); p.size = rng.Range(0.006f, 0.020f); p.life = rng.Range(0.45f, 0.95f); p.c = color.Times(l) * 3.4f + color * (glow * 4); p.alpha = 0.95f; p.fall = 9.8f; p.stretch = 0.022f; p.tile = Drop; p.turn = 0; p.floor = 2; } }
        public void Mist(Vec3 at, Vec3 v, float size, Vec3 color, float glow) { ref P p = ref New(); p.at = at; p.v = v + Any(0.2f); p.size = size; p.grow = 2.6f; p.life = rng.Range(0.30f, 0.5f); p.c = color.Times(light(at)) * 3.4f + color * (glow * 3); p.alpha = 0.6f; p.drag = 3; p.tile = Smoke; p.tiles = 4; p.spin = rng.Range(-1f, 1f); }
        /// <summary>A crumb of light: it glows by itself and drifts. rise: how fast it is carried up; less than nothing falls.</summary>
        public void Mote(Vec3 at, Vec3 v, Vec3 color, float size, float life, float rise, float stretch = 0) { ref P p = ref New(); p.at = at; p.v = v; p.size = size; p.life = life; p.c = color; p.add = 1; p.drag = 1.6f; p.rise = Math.Max(0, rise); p.fall = Math.Max(0, -rise); p.stretch = stretch; p.tile = stretch > 0 ? Spark : Glow; if (stretch > 0) p.turn = 0; }
        /// <summary>A crumb of the ceiling comes down, and its dust after it.</summary>
        public void Crumble(Vec3 at) { Shards(at, Vec3.Down * 0.2f, 1, 0.5f, Dust, 0.012f); Puff(at + Vec3.Down * 0.05f, Vec3.Down * 0.5f, 0.05f, 1.6f, Dust, 0.2f); }
        /// <summary>A foot or a palm in a hurry stirs up what lies there.</summary>
        public void Trod(Vec3 at, Vec3 v, SurfaceType s, float k) { if (s == SurfaceType.WetConcrete || s == SurfaceType.Chemical) { Drops(at, Vec3.Up + v, 2 + (int)(k * 5), 1 + k, s == SurfaceType.Chemical ? Toxic : Water); return; } if (s == SurfaceType.Organic) { Spores(at + Vec3.Up * 0.05f, 0.1f, 1 + (int)(k * 3), Toxic, 1.6f, 0.3f); return; } if (s == SurfaceType.Metal || s == SurfaceType.Grating) k *= 0.5f; Puff(at + Vec3.Up * 0.04f, v + Vec3.Up * 0.25f, 0.06f + 0.1f * k, 0.9f, Dust, 0.12f + 0.2f * k); }
        /// <summary>A drop that falls from the ceiling and is there after this many seconds.</summary>
        public void Drip(Vec3 at, float fall) { ref P p = ref New(); p.at = at; p.v = Vec3.Zero; p.size = 0.014f; p.life = fall; p.c = Water.Times(light(at)) * 2.4f; p.alpha = 0.8f; p.fall = 9.8f; p.stretch = 0.03f; p.tile = Drop; p.turn = 0; }
        /// <summary>One step of a current that runs along a surface.</summary>
        public void Thread(Vec3 a, Vec3 b) { Vec3 v = b - a; float l = v.Length; if (l < 1e-3f) return; for (int i = 0; i < 2; i++) { ref P p = ref New(); p.at = a + v * (0.3f + 0.4f * i); p.v = v * (0.4f / l); p.size = 0.016f; p.stretch = l * 0.8f; p.life = rng.Range(0.09f, 0.16f); p.c = Electric * (1.1f * (0.3f + 0.7f * flashes)); p.add = 1; p.tile = Spark; p.turn = 0; } if (rng.Chance(0.25f)) Lightning(b, 0.02f, 1); }
        /// <summary>Something hard has struck a surface: every one answers in its own way.</summary>
        public void Struck(Vec3 at, Vec3 n, SurfaceType s, float k)
        {
            Vec3 o = at + n * 0.02f; int m = 3 + (int)(k * 8); switch (s)
            {
                case SurfaceType.Metal: case SurfaceType.Grating: Sparks(o, n * 0.7f, 8 + m * 2, 3.6f); Flash(o, 0.16f + 0.1f * k, Hot * 0.5f, 0.07f); break; case SurfaceType.Concrete: Shards(o, n * 0.6f, m, 2.3f, Dust, 0.018f); for (int i = 0; i < 4; i++) Puff(o, n * (0.5f + 0.4f * i), 0.07f + 0.05f * k, 0.9f, Dust, 0.42f); Sparks(o, n * 0.5f, 3, 2.4f); break;
                case SurfaceType.WetConcrete: Drops(o, n * 1.2f, 4 + m, 2.2f, Water); Shards(o, n * 0.6f, m / 2, 2, Dust * 0.6f, 0.016f); break; case SurfaceType.Chemical: Drops(o, n * 1.2f, 4 + m, 2.2f, Toxic); Puff(o, n * 0.5f, 0.12f, 1.2f, Toxic, 0.3f); break;
                case SurfaceType.Wood: Shards(o, n * 0.7f, 4 + m, 2.4f, new Vec3(0.40f, 0.24f, 0.11f), 0.028f); Puff(o, n * 0.4f, 0.08f, 0.8f, new Vec3(0.38f, 0.28f, 0.18f), 0.35f); break; case SurfaceType.Glass: Shards(o, n * 0.5f, 6 + m * 2, 2.2f, new Vec3(0.6f, 0.85f, 0.85f), 0.018f); Sparks(o, n * 0.3f, 4, 1.8f, new Vec3(1, 1.6f, 1.7f)); break;
                case SurfaceType.Ice: Shards(o, n * 0.6f, 4 + m, 2.2f, new Vec3(0.7f, 0.85f, 0.95f), 0.022f); for (int i = 0; i < 3; i++) Puff(o, n * 0.5f, 0.1f, 1, Steam, 0.35f); break; case SurfaceType.Organic: Spray(o, n * 0.8f, 5 + m, 1.9f, new Vec3(0.20f, 0.04f, 0.05f), 0.02f); Spores(o, 0.08f, 6, Toxic, 1.4f, 0.4f); break;
                case SurfaceType.Plastic: Shards(o, n * 0.6f, 2 + m, 2, new Vec3(0.55f, 0.55f, 0.52f), 0.018f); break; case SurfaceType.Rubber: Puff(o, n * 0.3f, 0.05f, 0.5f, Dust * 0.35f, 0.3f); break; case SurfaceType.Fabric: for (int i = 0; i < 4; i++) Puff(o, n * 0.35f, 0.08f, 1.1f, new Vec3(0.45f, 0.42f, 0.38f), 0.32f); break;
            }
        }
        /// <summary>A short circuit: small, and gone at once.</summary>
        public void Short(Vec3 at) { Lightning(at, 0.05f, 1); Sparks(at, Vec3.Up * 0.2f + Any(0.3f), 5, 1.8f, Electric); }
        void Shards(Vec3 at, Vec3 way, int n, float speed, Vec3 color, float size = 0.03f) { for (int i = 0; i < n; i++) { ref P p = ref New(); p.at = at + Any(0.25f); p.v = (way + Any(0.7f)) * speed * rng.Range(0.3f, 1.1f); p.size = size * rng.Range(0.5f, 1.4f); p.life = rng.Range(0.6f, 1.3f); p.c = color.Times(light(at)) * 1.3f; p.alpha = 0.9f; p.fall = 9.8f; p.spin = rng.Range(-12, 12); p.tile = Splinter; p.floor = 1; } }
        void Spores(Vec3 at, float r, int n, Vec3 color, float life = 3, float glow = 0.5f) { for (int i = 0; i < n; i++) { ref P p = ref New(); p.at = at + Any(r); p.v = Any(0.18f); p.size = rng.Range(0.02f, 0.06f); p.life = life * rng.Range(0.5f, 1.2f); p.c = color * 0.8f; p.add = glow; p.alpha = 0.6f; p.drag = 0.6f; p.tile = rng.Chance(0.4f) ? Motes : Glow; p.rise = 0.06f; p.spin = rng.Range(-1, 1); } }
        void Lightning(Vec3 at, float r, int n) { for (int i = 0; i < n; i++) { ref P p = ref New(); p.at = at + Any(r); p.size = rng.Range(0.12f, 0.34f); p.life = rng.Range(0.05f, 0.13f); p.c = Electric * (0.3f + 0.7f * flashes); p.add = 1; p.tile = (byte)(Bolt + rng.Range(0, 2)); } }

        // ---- what one's own hands stir up

        public void Moved(in MoveEvent e)
        {
            float v = Mathx.Clamp01(e.speed / 7); Vec3 at = e.position, up = e.normal; switch (e.kind)
            {
                case MoveEventKind.Touch: case MoveEventKind.Land: case MoveEventKind.Bump: if (e.speed > 1.2f) Hit(at, up, e.surface, v, e.kind == MoveEventKind.Land); break;
                case MoveEventKind.Slip: if (e.surface == SurfaceType.Metal) Sparks(at, up, 2, 1.5f); else if (e.surface == SurfaceType.Ice) Puff(at, up * 0.3f, 0.05f, 0.4f, Steam, 0.25f); break;
                case MoveEventKind.Splash: Splashes(at, v); break; case MoveEventKind.Stroke: Drops(at, Vec3.Up, 3, 1, Water); break;
            }
        }
        void Hit(Vec3 at, Vec3 up, SurfaceType s, float v, bool body)
        {
            int n = (int)(1 + v * (body ? 5 : 2.4f)); float size = body ? 0.12f : 0.055f; switch (s)
            {
                case SurfaceType.Concrete: case SurfaceType.Wood: case SurfaceType.Fabric: for (int i = 0; i < n; i++) Puff(at + up * 0.02f, up * 0.35f + Any(0.4f), size * (0.7f + v), 0.7f, Dust, 0.22f + 0.2f * v); break;
                case SurfaceType.Metal: case SurfaceType.Grating: if (v > 0.55f) Sparks(at, up, (int)(v * 5), 2.2f); else if (body) Puff(at, up * 0.3f, size, 0.5f, Dust, 0.15f); break;
                case SurfaceType.WetConcrete: case SurfaceType.Chemical: Drops(at, up, 2 + (int)(v * 5), 1 + v * 1.6f, s == SurfaceType.Chemical ? Toxic : Water); break;
                case SurfaceType.Organic: Spores(at + up * 0.03f, 0.06f, 2 + (int)(v * 4), Toxic, 1.4f, 0.3f); break; case SurfaceType.Ice: for (int i = 0; i < n; i++) Puff(at, up * 0.5f, size, 0.5f, Steam, 0.3f); break;
            }
        }
        void Splashes(Vec3 at, float v) { ref P p = ref New(); p.at = at + Vec3.Up * (0.1f + 0.2f * v); p.size = 0.25f + 0.5f * v; p.grow = 0.7f; p.life = 0.35f; p.c = Water.Times(light(at)) * 1.6f; p.alpha = 0.6f; p.tile = Splash; p.turn = 0; Drops(at, Vec3.Up * 1.4f, 5 + (int)(v * 12), 2 + v * 2, Water); }

        // ---- what happens in a match

        public void Event(in GameEvent e, MatchState s)
        {
            Vec3 at = e.position; switch (e.kind)
            {
                case EventKind.Strike: Shards(at, Vec3.Up * 0.4f, 4, 1.8f, Dust, 0.016f); Spores(at, 0.08f, 5, Toxic, 0.9f, 0.4f); break; case EventKind.PounceGo: for (int i = 0; i < 4; i++) Puff(at + Vec3.Down * 0.4f, Any(0.8f), 0.12f, 0.6f, Dust, 0.3f); break; case EventKind.PounceHit: Spores(at, 0.2f, 10, Toxic, 1); Puff(at, Vec3.Up * 0.3f, 0.3f, 0.6f, Dust, 0.35f); break;
                case EventKind.Scream: for (int i = 0; i < 4; i++) Wave(at, 1.4f + i * 0.9f, 0.45f + i * 0.13f, new Vec3(0.75f, 0.85f, 0.9f), 0.35f); break; case EventKind.Pulse: Wave(at, 2.6f, 0.7f, new Vec3(0.3f, 0.7f, 0.8f), 0.28f); break; case EventKind.Echo: Wave(at, 0.8f, 0.8f, new Vec3(1, 0.4f, 0.25f), 0.5f); break;
                case EventKind.Slam: Wave(at + Vec3.Up * 0.1f, 2.7f, 0.35f, new Vec3(0.8f, 0.7f, 0.6f), 0.4f); for (int i = 0; i < 12; i++) { Vec3 w = Vec3.FromYaw(i * Mathx.Tau / 12); Puff(at + w * 0.4f + Vec3.Up * 0.06f, w * 3 + Vec3.Up * 0.5f, 0.22f, 0.9f, Dust, 0.42f, 1.9f); } Shards(at, Vec3.Up * 1.2f, 10, 2.6f, Dust, 0.03f); break;
                case EventKind.ChargeCrash: Shards(at, Vec3.Up * 0.5f, 10, 2.4f, Dust); for (int i = 0; i < 5; i++) Puff(at, Any(1), 0.3f, 1, Dust, 0.45f); break;
                case EventKind.SporeBurst: for (int i = 0; i < 10; i++) Puff(at, Any(1.4f), 0.35f, 1.6f, Toxic, 0.45f, 2.2f); Spores(at, 0.5f, 26, Toxic, 2.4f, 0.7f); break; case EventKind.GrowthUp: Spores(at, 0.5f, 18, Violet, 1.8f, 0.6f); break;
                case EventKind.Infected: Spores(at, 0.35f, 22, Toxic, 2, 0.8f); break; case EventKind.Transformed: Spores(at, 0.5f, 34, Toxic, 2.2f, 0.8f); for (int i = 0; i < 6; i++) Puff(at, Any(0.8f), 0.3f, 1.2f, Violet * 0.6f, 0.5f); break; case EventKind.Rescued: Spores(at, 0.3f, 12, new Vec3(0.3f, 1, 0.9f), 1.2f, 1); break; case EventKind.Injected: Spores(at, 0.12f, 8, new Vec3(0.3f, 1, 0.9f), 0.8f, 1); break;
                case EventKind.ItemLanded: Hit(at, Vec3.Up, (SurfaceType)Mathx.Clamp(e.extra, 0, 11), Mathx.Clamp01(e.value / 8), false); break; case EventKind.ItemSpent: Puff(at, Vec3.Up * 0.3f, 0.08f, 0.6f, Steam, 0.3f); break; case EventKind.FlareLit: Sparks(at, Vec3.Up, 14, 2.4f, new Vec3(4, 1.4f, 0.8f)); Flash(at, 0.5f, new Vec3(2.4f, 0.8f, 0.5f)); break;
                case EventKind.FlashBang: Flash(at, 3.6f, new Vec3(5, 5, 4.6f), 0.22f, Glow); Flash(at, 1.8f, new Vec3(4, 4, 4), 0.35f); Wave(at, 4, 0.4f, Vec3.One, 0.5f); Sparks(at, Vec3.Up * 0.3f, 20, 5); for (int i = 0; i < 5; i++) Puff(at, Any(1), 0.3f, 1.4f, Steam, 0.35f); break;
                case EventKind.DoorHit: Sparks(at, Vec3.Up * 0.3f, 7, 2.6f); Puff(at, Any(0.4f), 0.16f, 0.6f, Dust, 0.3f); break; case EventKind.DoorBroken: Sparks(at, Vec3.Up * 0.4f, 22, 4); Shards(at, Vec3.Up * 0.3f, 14, 3, new Vec3(0.25f, 0.27f, 0.28f), 0.045f); for (int i = 0; i < 8; i++) Puff(at + Any(0.7f), Any(0.9f), 0.4f, 1.6f, Dust, 0.45f); break;
                case EventKind.GlassBroken: Shards(at, Vec3.Up * 0.2f, 34, 2.6f, new Vec3(0.6f, 0.85f, 0.85f), 0.03f); Sparks(at, Vec3.Up * 0.2f, 6, 2, new Vec3(1, 1.6f, 1.7f)); break;
                case EventKind.SocketFilled: Sparks(at, Vec3.Up * 0.4f, 6, 1.4f, new Vec3(0.6f, 2.4f, 2.2f)); break; case EventKind.SocketWrong: Sparks(at, Vec3.Up * 0.3f, 14, 2.4f); Puff(at, Vec3.Up * 0.5f, 0.12f, 1, Dust * 0.5f, 0.45f); break; case EventKind.GeneratorOn: Lightning(at, 0.4f, 5); Sparks(at, Vec3.Up, 18, 3); Puff(at, Vec3.Up, 0.3f, 1.6f, Dust * 0.5f, 0.5f); for (int i = 0; i < 7; i++) { Vec3 out_ = Vec3.FromYaw(i * 0.9f); Puff(at + out_ * 0.35f + Vec3.Down * 0.3f, out_ * 1.1f + Vec3.Up * 0.35f, 0.16f, 1.9f, new Vec3(0.5f, 0.53f, 0.55f), 0.38f); } break;      // the steam that has stood in the pipes
                case EventKind.TaskDone: Spores(at, 0.3f, 10, new Vec3(0.3f, 1.2f, 0.9f), 1, 1); break; case EventKind.PowerOut: case EventKind.ElectricFault: Lightning(at, 0.3f, 4); Sparks(at, Vec3.Down * 0.2f, 14, 2.4f); break; case EventKind.ArcFired: Lightning(at, 0.8f, 8); Sparks(at, Vec3.Up * 0.3f, 16, 3.5f, Electric); Flash(at, 1.4f, Electric * 0.6f); break;
                case EventKind.Shot: ItemKind gun = e.target >= 0 && e.target < s.items.Length ? s.items[e.target].kind : ItemKind.None; float cp = Mathx.Cos(e.extra / 10000f); Vec3 way = new Vec3(Mathx.Sin(e.value) * cp, Mathx.Sin(e.extra / 10000f), Mathx.Cos(e.value) * cp); if (gun == ItemKind.FlareGun) { Flash(at + way * 0.05f, 0.42f, new Vec3(6, 2.6f, 1.2f), 0.09f); Flash(at + way * 0.12f, 0.24f, new Vec3(6, 3, 1.5f), 0.07f, Glow); Sparks(at, way * 1.6f, 16, 5, new Vec3(4, 1.6f, 0.7f)); for (int i = 0; i < 5; i++) Puff(at + way * (0.1f + i * 0.1f), way * (2.4f - i * 0.3f), 0.10f, 1.1f, Steam, 0.32f); } else if (gun == ItemKind.BoltGun) { for (int i = 0; i < 5; i++) Puff(at, way * (1.6f + i * 0.5f) + Any(0.3f), 0.07f, 0.6f, Steam, 0.4f); Sparks(at, way, 5, 3); } else if (gun == ItemKind.Disperser) for (int i = 0; i < 4; i++) Puff(at, way * (2.5f + i) + Any(0.4f), 0.08f, 0.5f, Steam, 0.4f); break;
                case EventKind.ShotHit: if ((Ammo)e.extra == Ammo.Shell) { Flash(at, 0.7f, new Vec3(5, 1.8f, 0.8f), 0.16f); Sparks(at, Vec3.Up * 0.5f, 18, 3.6f, new Vec3(4, 1.5f, 0.7f)); } break;
                case EventKind.Vapor: Vec3 tint = ThingShow.TintOf((Ammo)e.extra); for (int i = 0; i < 14; i++) Puff(at + Any(0.5f), Any(1.2f), 0.34f, 1.5f, tint * 0.6f + Steam * 0.3f, 0.34f, 1.7f); break;
                case EventKind.PulseWave: Flash(at, 1.1f, new Vec3(2.4f, 4, 4.6f), 0.2f); Wave(at, e.value * 0.5f, 0.30f, new Vec3(0.7f, 1.4f, 1.6f), 0.7f); Wave(at, e.value * 0.95f, 0.5f, new Vec3(0.5f, 1.0f, 1.3f), 0.5f); Lightning(at, 0.5f, 5); for (int i = 0; i < 14; i++) { Vec3 r = Vec3.FromYaw(i * Mathx.Tau / 14); Puff(at + r * 0.4f, r * 4.5f, 0.12f, 0.7f, Steam, 0.22f, 1.8f); } break;
                case EventKind.Zap: bool on_ = e.target < 0 && e.extra < 1000; Lightning(at, on_ ? 0.05f : 0.16f, on_ ? 2 : 6); Sparks(at, Vec3.Up * 0.3f, on_ ? 5 : 16, on_ ? 1.6f : 3.2f, Electric); if (!on_) Flash(at, 0.5f, Electric * 0.5f, 0.1f); break;
                case EventKind.Recharged: Sparks(at, Vec3.Up * 0.3f, 2, 1, Electric); break; case EventKind.Loaded: Sparks(at, Vec3.Up * 0.2f, 2, 0.8f); break;
                case EventKind.Wounded: Harm by = (Harm)(e.extra >> 4); if (by == Harm.Fire) { Sparks(at, Vec3.Up * 0.7f, 4, 1.8f, new Vec3(3, 1.1f, 0.4f)); Puff(at, Vec3.Up * 0.8f, 0.14f, 1, Dust * 0.4f, 0.4f); } else if (by == Harm.Pulse) Lightning(at, 0.3f, 3); break;
                case EventKind.Ignited: Flash(at, 0.8f, new Vec3(4, 1.6f, 0.6f), 0.2f); Sparks(at, Vec3.Up, 18, 3, new Vec3(3.6f, 1.3f, 0.4f)); break; case EventKind.Interrupted: Wave(at, 0.7f, 0.22f, new Vec3(1, 1, 1), 0.25f); break;
                case EventKind.Enraged: for (int i = 0; i < 5; i++) Puff(at, Any(0.9f) + Vec3.Up * 0.3f, 0.12f, 0.8f, Steam, 0.3f); break;
                case EventKind.Died: Actor dead = e.actor >= 0 && e.actor < s.actors.Length ? s.actors[e.actor] : null; if (dead != null && dead.creature == Creature.Spore) { for (int i = 0; i < 12; i++) Puff(at + Any(0.4f), Any(1.6f), 0.4f, 2.4f, new Vec3(0.3f, 0.5f, 0.36f), 0.4f, 1.6f); Spores(at, 0.7f, 44, new Vec3(0.4f, 1.1f, 0.6f), 4.5f, 0.8f); } break;
                case EventKind.Tagged: Flash(at, 0.5f, new Vec3(1.2f, 3, 1.4f), 0.14f); Wave(at, 1.1f, 0.35f, new Vec3(0.4f, 1.2f, 0.6f), 0.45f); Spores(at, 0.25f, 26, Toxic, 2, 0.8f); if (e.actor >= 0 && e.actor < s.actors.Length) Trail(at, s.actors[e.actor].lookHead >> 12 & 15); break; case EventKind.Phase: if (s.mode == GameMode.HideSeek && s.phase == MatchPhase.Results) cheers = 9; break; case EventKind.Swept: Wave(at, e.value * 0.5f, 0.45f, new Vec3(0.5f, 1.1f, 0.8f), 0.4f); Wave(at, e.value, 0.8f, new Vec3(0.35f, 0.9f, 0.7f), 0.3f); break;
                case EventKind.KnackUsed: if (e.extra == 1 ? e.value < 0.5f : e.value > 0.5f && e.value < 1.5f) { Actor who = e.actor >= 0 && e.actor < s.actors.Length ? s.actors[e.actor] : null; if (who != null) Trail(at + Vec3.Down * 0.4f, who.lookHead >> 12 & 15); } if (e.extra == 1 ? e.value < 0.5f : e.value > 0.5f && e.value < 1.5f) for (int i = 0; i < 5; i++) Puff(at + Vec3.Down * 0.5f, Any(0.9f), 0.14f, 0.7f, Dust, 0.35f); break; case EventKind.Lured: Puff(at, Vec3.Up * 0.2f, 0.1f, 0.5f, Dust, 0.25f); break; case EventKind.Unmasked: Spores(at, 0.4f, 34, Toxic, 2.4f, 0.8f); for (int i = 0; i < 6; i++) Puff(at, Any(0.8f), 0.3f, 1.2f, Violet * 0.6f, 0.5f); break; case EventKind.Secret: if (e.target >= 0) for (int i = 0; i < 9; i++) Puff(at + Any(0.7f), Any(0.5f), 0.35f, 2, Dust, 0.4f); break;
                case EventKind.Cough: Spores(at, 0.06f, 4, Toxic, 0.8f, 0.4f); break; case EventKind.Breach: for (int i = 0; i < 6; i++) Puff(at + Any(0.4f), Any(0.6f), 0.4f, 1.8f, Dust, 0.45f); Shards(at, Vec3.Up * 0.3f, 12, 2, Dust); break;
            }
        }

        /// <summary>What somebody has chosen to leave behind on a leap or a catch. All of them last as long and can be seen as far.</summary>
        public void Trail(Vec3 at, int kind)
        {
            Vec3 c = ThingShow.Linear(Cosmetics.Get(LookSlot.Trail, kind).color); switch (kind)
            {
                case 1: Sparks(at, Vec3.Up * 0.5f, 18, 2.6f, c * 3); break; case 2: Spores(at, 0.2f, 18, c, 1.3f, 1.6f); break; case 3: Spores(at, 0.25f, 14, c, 1.3f, 1); for (int i = 0; i < 3; i++) Puff(at, Any(0.5f), 0.12f, 1, Steam, 0.3f); break;
                case 4: for (int i = 0; i < 6; i++) Shards(at, Vec3.Up * 0.8f, 3, 2.2f, confetti[i], 0.02f); break; case 5: Spores(at, 0.4f, 12, c, 1.6f, 2.2f); break; case 6: for (int i = 0; i < 5; i++) Puff(at, Any(0.6f), 0.13f, 1.3f, c * 0.7f, 0.35f); Spores(at, 0.2f, 8, c, 1.3f, 1); break; case 7: Drops(at, Vec3.Up * 0.8f, 14, 1.4f, c); Puff(at, Any(0.3f), 0.1f, 1, c, 0.25f); break;
            }
        }
        static readonly Vec3[] confetti = { new Vec3(1.4f, 0.3f, 0.3f), new Vec3(1.4f, 1.1f, 0.2f), new Vec3(0.2f, 1.2f, 0.6f), new Vec3(0.3f, 0.7f, 1.5f), new Vec3(1.1f, 0.4f, 1.3f), new Vec3(1.3f, 1.3f, 1.3f) }; float cheers, cheer;
        /// <summary>The winners stand in what they have chosen.</summary>
        void Cheer(MatchState s, float dt) { if (cheers <= 0) return; cheers -= dt; if (s == null || s.phase != MatchPhase.Results) { cheers = 0; return; } if ((cheer -= dt) > 0) return; cheer = 0.45f; Actor a = s.actors[rng.Range(0, MatchState.Players)]; if (a.used && a.Up && (s.finished > 0 ? a.Survivor : a.Infected)) { int k = a.lookHead >> 12 & 15; Trail(a.pose.head + Vec3.Up * 0.35f, k == 0 ? 4 : k); } }

        /// <summary>A body has come down.</summary>
        public void Fell(Vec3 at, Creature c) { bool big = c == Creature.Brute || c == Creature.Warden; int n = big ? 14 : 5; for (int i = 0; i < n; i++) { Vec3 w = Vec3.FromYaw(i * Mathx.Tau / n); Puff(at + w * 0.35f + Vec3.Down * 0.1f, w * (big ? 2.4f : 1) + Vec3.Up * 0.35f, big ? 0.24f : 0.12f, big ? 1.5f : 0.8f, Dust, big ? 0.45f : 0.25f, 1.8f); } if (big) Shards(at, Vec3.Up * 1.1f, 9, 2, Dust, 0.025f); }

        // ---- what goes on all the time

        float dustIn, dripIn; readonly float[] beat = new float[MatchState.MaxHazards + MatchState.MaxItems + MatchState.Actors];
        bool Every(int k, float dt, float each) { if ((beat[k] -= dt) > 0) return false; beat[k] = Math.Max(beat[k] + each, 0) * rng.Range(0.7f, 1.3f); return true; }
        void Around(MatchState s, float dt)
        {
            if (place == null) return; Room r = place.level.RoomAt(eye); if (r != null && (dustIn -= dt) <= 0)
            {
                dustIn = 0.16f; Vec3 at = eye + Any(2.6f); if (r.Contains(at)) { bool wild = r.style == RoomStyle.Overgrown; ref P p = ref New(); p.at = at; p.v = Any(0.04f); p.life = rng.Range(3f, 6f); p.size = rng.Range(0.004f, 0.009f) * (wild ? 2.2f : 1); p.tile = Glow; p.c = wild ? Toxic * 0.8f : light(at) * 0.8f; p.add = 1; p.alpha = 1; p.drag = 0.1f; }
                if (r.style == RoomStyle.Reactor || r.style == RoomStyle.Industrial) { if (rng.Chance(0.12f)) { at = eye + Any(5); if (r.Contains(at)) Puff(new Vec3(at.x, r.box.min.y + 0.2f, at.z), Vec3.Up * 0.7f, 0.3f, 2.4f, Steam, 0.10f, 1.2f); } } else if (r.style == RoomStyle.Cold && rng.Chance(0.4f)) { at = eye + Any(3); Puff(new Vec3(at.x, r.box.min.y + 0.1f, at.z), Any(0.1f), 0.5f, 3, Steam, 0.12f, 0.3f); }
            }
            if (r != null && (r.style == RoomStyle.Tunnel || r.style == RoomStyle.Overgrown) && (dripIn -= dt) <= 0) { dripIn = rng.Range(0.3f, 1.2f); Vec3 at = new Vec3(eye.x + rng.Range(-4, 4), r.box.max.y - 0.1f, eye.z + rng.Range(-4, 4)); if (r.Contains(at + Vec3.Down * 0.2f)) Drops(at, Vec3.Down * 0.1f, 1, 0.2f, Water); }
            if (s == null) return;
            foreach (Hazard h in s.hazards)
            {
                if (h.kind == HazardKind.None || Vec3.Distance(h.position, eye) > 24) continue; switch (h.kind)
                {
                    case HazardKind.SporeCloud: if (Every(h.index, dt, 0.09f)) { Vec3 at = h.position + Any(h.radius * 0.6f); Puff(at, Any(0.1f), 0.5f, 1.4f, Toxic, 0.26f, 0.5f); Spores(at, 0.4f, 1, Toxic, 1.6f, 0.7f); } break; case HazardKind.SporePatch: if (Every(h.index, dt, 0.3f)) Spores(h.position + new Vec3(rng.Range(-1f, 1f) * h.radius * 0.7f, 0.05f, rng.Range(-1f, 1f) * h.radius * 0.7f), 0.05f, 1, Toxic, 2, 0.5f); break;
                    case HazardKind.Vapor: if (Every(h.index, dt, 0.10f)) { Vec3 tint = ThingShow.TintOf((Ammo)h.room); Puff(h.position + Any(h.radius * 0.55f), Any(0.2f), 0.5f, 1.6f, tint * 0.55f + Steam * 0.25f, 0.20f, 0.5f); } break;
                    case HazardKind.Gas: if (Every(h.index, dt, 0.07f)) { Puff(h.position + Any(0.1f), Vec3.Down * 0.6f + Any(0.9f), 0.25f, 1.8f, new Vec3(0.66f, 0.58f, 0.26f), 0.24f, 1.1f); if (h.radius > 1) Puff(h.position + Any(h.radius * 0.5f), Any(0.15f), 0.7f, 2.2f, new Vec3(0.62f, 0.56f, 0.28f), 0.12f, 0.4f); } break;
                    case HazardKind.Fire: if (Every(h.index, dt, 0.05f)) { Vec3 at = h.position + new Vec3(rng.Range(-1f, 1f) * h.radius * 0.8f, rng.Range(-0.2f, 0.4f), rng.Range(-1f, 1f) * h.radius * 0.8f); Sparks(at, Vec3.Up * 0.9f, 3, 2.6f, new Vec3(1f, 0.46f, 0.12f)); Puff(at + Vec3.Up * 0.5f, Vec3.Up * 1.3f + Any(0.3f), 0.4f, 1.3f, new Vec3(0.75f, 0.26f, 0.06f), 0.3f, 0.7f); } break;
                    case HazardKind.Arc: if (h.radius > 0.5f && Every(h.index, dt, 0.06f)) { Lightning(h.position, h.radius * 0.45f, 1); if (rng.Chance(0.4f)) Sparks(h.position + Any(h.radius * 0.4f), Vec3.Up * 0.4f, 3, 2.4f, Electric); } break;
                }
            }
            foreach (Item it in s.items)
            {
                if (!it.active || it.kind != ItemKind.Flare || it.where == ItemWhere.Gone) continue; Vec3 at; if (it.where == ItemWhere.Held && it.holder >= 0) { Pose h = s.actors[it.holder].pose; at = h.Hand(it.hand) + h.HandRot(it.hand) * new Vec3(0, 0.1f, 0.05f); } else at = it.position + it.rotation * new Vec3(0, 0.14f, 0); if (Vec3.Distance(at, eye) > 22 || !Every(MatchState.MaxHazards + it.index, dt, 0.04f)) continue;
                ref P p = ref New(); p.at = at; p.v = Any(0.2f) + Vec3.Up * 0.4f; p.size = 0.09f; p.grow = -0.1f; p.life = 0.22f; p.c = new Vec3(3, 0.8f, 0.35f); p.add = 1; p.tile = Fire; p.tiles = 2; if (rng.Chance(0.6f)) Sparks(at, Vec3.Up * 0.8f, 1, 2, new Vec3(4, 1.6f, 0.8f)); if (rng.Chance(0.5f)) Puff(at + Vec3.Up * 0.1f, Vec3.Up * 0.6f, 0.12f, 1.8f, new Vec3(0.5f, 0.26f, 0.22f), 0.22f, 0.8f);
            }
            foreach (Actor a in s.actors) if (a.InPlay && a.burn > 0 && Vec3.Distance(a.pose.head, eye) < 24 && Every(MatchState.MaxHazards + MatchState.MaxItems + a.index, dt, 0.035f))
            {   // it burns
                Vec3 at = a.pose.Chest + new Vec3(rng.Range(-0.22f, 0.22f), rng.Range(-0.45f, 0.35f), rng.Range(-0.22f, 0.22f)); ref P p = ref New(); p.at = at; p.v = a.pose.velocity * 0.6f + Vec3.Up * 0.9f + Any(0.2f); p.size = rng.Range(0.10f, 0.2f); p.life = 0.34f; p.c = new Vec3(2.6f, 0.95f, 0.25f); p.add = 1; p.tile = Fire; p.tiles = 2; p.turn = 0; if (rng.Chance(0.35f)) Puff(at + Vec3.Up * 0.3f, Vec3.Up * 1.1f, 0.18f, 1.4f, Dust * 0.35f, 0.35f, 1);
            }
            foreach (Item it in s.items) if (it.kind == ItemKind.Baton && it.where == ItemWhere.Held && it.holder >= 0 && (it.mode & Outbreak.Simulation.Match.ModeLive) != 0 && Every(MatchState.MaxHazards + it.index, dt, 0.07f)) { Pose h = s.actors[it.holder].pose; ThingShow.InHand(it.kind, it.hand, out Vec3 lp, out Quat lq); Vec3 at = h.Hand(it.hand) + h.HandRot(it.hand) * (lp + lq * ThingShow.Tip(it.kind)); if (Vec3.Distance(at, eye) < 14) { ref P p = ref New(); p.at = at + Any(0.02f); p.size = rng.Range(0.03f, 0.08f); p.life = 0.06f; p.c = Electric * (0.25f + 0.5f * flashes); p.add = 1; p.tile = (byte)(Bolt + rng.Range(0, 2)); if (rng.Chance(0.3f)) Sparks(at, Vec3.Up * 0.3f, 1, 1.4f, Electric); } }
            foreach (DeviceNow d in s.devices) if (d.Has(DeviceFlags.Jammed) && Vec3.Distance(place.level.devices[d.index].position, eye) < 14 && rng.Chance(dt * 1.5f)) Sparks(place.level.devices[d.index].position + Any(0.5f), Vec3.Up * 0.2f, 4, 1.8f);
        }

        // ---- every frame

        public void Update(Vec3 eye, MatchState s, float dt)
        {
            time += dt; this.eye = eye; Around(s, dt); Cheer(s, dt);
            for (int i = 0; i < count; i++)
            {
                ref P p = ref all[i]; p.age += dt; if (p.age >= p.life) { all[i--] = all[--count]; continue; } p.v += Vec3.Down * p.fall * dt + Vec3.Up * p.rise * dt; p.v *= Math.Max(0, 1 - p.drag * dt); Vec3 to = p.at + p.v * dt; if (p.floor == 1 || p.floor == 2) { if (p.ground == 0 && p.v.y < 0) { p.ground = place != null && place.world.Raycast(p.at, p.at + Vec3.Down * 6, out Hit h, ColliderFlags.Minor) ? h.position.y : -999; } if (p.ground != 0 && to.y < p.ground + 0.01f && p.v.y < 0) { if (p.floor == 2) { p.age = p.life; continue; } to.y = p.ground + 0.01f; p.v = new Vec3(p.v.x * 0.5f, -p.v.y * 0.3f, p.v.z * 0.5f); p.spin *= 0.4f; } }
                p.at = to; p.size = Math.Max(0.001f, p.size + p.grow * dt * (p.tile == Smoke || p.tile < 4 ? p.size : 1)); p.turn += p.spin * dt;
            }
        }

        readonly float[] key = new float[Most]; readonly int[] order = new int[Most];
        /// <summary>Four corners for each, the farthest first. Gives back how many there are.</summary>
        public int Draw(Vec3 eye, Quat view, PuffPoint[] into, int after = 0)
        {
            Vec3 right = view * Vec3.Right, up = view * Vec3.Up; int n = Math.Min(count, into.Length / 4 - after); for (int i = 0; i < n; i++) { key[i] = -Vec3.SqrDistance(all[i].at, eye); order[i] = i; } Array.Sort(key, order, 0, n);
            for (int k = 0; k < n; k++)
            {
                ref P p = ref all[order[k]]; float t = p.age / p.life, d = (float)Math.Sqrt(-key[k]), fade = Mathx.Clamp01((d - p.size * 0.6f - 0.08f) / 0.35f) * (p.tile < 4 || p.add > 0 && p.life > 1 ? Mathx.Clamp01(t * 6) : 1) * (1 - t * t); int tile = p.tile + (p.tiles > 1 ? (order[k] * 7 + (p.tile == Fire ? (int)(time * 14) : 0)) % p.tiles : 0); Vec3 x, y;
                if (p.stretch > 0) { Vec3 to = p.at - eye, v = p.v; y = v.Normalized; x = Vec3.Cross(y, to).Normalized; if (x == Vec3.Zero) x = right; y = y * (p.size + v.Length * p.stretch); x = x * p.size; } else { float s = Mathx.Sin(p.turn), c = Mathx.Cos(p.turn); x = (right * c + up * s) * p.size; y = (up * c - right * s) * p.size; }
                float a = Mathx.Clamp01(p.alpha * fade), top = Math.Max(1, Math.Max(p.c.x, Math.Max(p.c.y, p.c.z))); Vec3 col = p.c * (a / top); uint color = (uint)(a * (1 - p.add) * 255) << 24 | (uint)(Mathx.Clamp01(col.x) * 255) << 16 | (uint)(Mathx.Clamp01(col.y) * 255) << 8 | (uint)(Mathx.Clamp01(col.z) * 255); float u = (tile & 3) * 0.25f, w = (tile >> 2) * 0.125f; const float e = 0.004f;
                for (int c = 0; c < 4; c++) { Vec3 q = p.at + (c == 1 || c == 2 ? x : x * -1) + (c >= 2 ? y : y * -1); into[(after + k) * 4 + c] = new PuffPoint { x = q.x, y = q.y, z = q.z, u = c == 1 || c == 2 ? u + 0.25f - e : u + e, v = c >= 2 ? w + e : w + 0.125f - e, color = color, glow = top }; }
            }
            return n;
        }
    }
}
