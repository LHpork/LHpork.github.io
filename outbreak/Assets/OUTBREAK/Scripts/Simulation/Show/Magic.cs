using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// What a spell looks like: circles drawn in the air, runes, bolts with their trails, the whirl of fire and ice, hands out of the floor, lightning, a
    /// golden dome. All of it is one mesh of light that is built anew every frame and drawn in one go, by one shader (Magic.shader, and "magic" in the
    /// browser). It only shows what the host has said: nothing here decides whom a spell has met.
    /// </summary>
    public sealed partial class Magic
    {
        /// <summary>How the shader fills a face.</summary>
        enum Look { Circle, Dome, Ribbon, Whirl, Ghost, Rune, Orb, Flame, Ice, Hole, Shock, Crack, Rift, Beam, Feather, Sun, Smoke, Frost, Swirl, Rock, Window, Planet, Hexes, Clock, Petal, Blade, Eye, Aurora, Snow, Wail, Scar, Spirit, Jet, Veil, Page, Bubble }
        /// <summary>How much of a spell falls on the walls. More, and the room is only white.</summary>
        const float Dim = 0.13f;
        public const int Most = 4800; public readonly UiPoint[] points = new UiPoint[Most * 4]; public int count { get; private set; }
        /// <summary>What a spell throws on the walls around it.</summary>
        public readonly List<(Vec3 at, Vec3 color, float range)> lamps = new List<(Vec3, Vec3, float)>();

        sealed class Act { public EventKind kind; public Spell spell; public Vec3 at, dir, to; public float age, life, dust; public int by, target, extra; public uint seed; }
        readonly List<Act> acts = new List<Act>(); readonly float[] born = new float[MatchState.MaxHazards], shook = new float[MatchState.MaxHazards], dust = new float[MatchState.MaxHazards]; readonly HazardKind[] was = new HazardKind[MatchState.MaxHazards];
        readonly Game g; readonly Rng rng = new Rng(811); MatchState s; Vec3 eye; float time, calm = 1; const float Tau = Mathx.Tau;
        public Magic(Game g) { this.g = g; }
        public void Enter() { acts.Clear(); lamps.Clear(); count = called = 0; Array.Clear(was, 0, was.Length); Forget(); }

        // ---- what the host says

        public void Event(in GameEvent e, MatchState state)
        {
            s = state; if (e.kind >= EventKind.WandOut) { Told(e); return; } switch (e.kind)
            {
                case EventKind.Stowed when e.extra == (int)ItemKind.Staff && e.value > 0.5f && e.actor >= 0: Add(new Act { kind = e.kind, at = e.position, by = e.actor, target = e.target, life = 0.6f, seed = (uint)rng.Range(1, 9999) }); break;
                case EventKind.SpellCast:
                {
                    Spell k = SpellInfo.Unpack(e.extra, out float pitch); SpellInfo i = SpellInfo.Of(k); var a = new Act { kind = e.kind, spell = k, at = e.position, dir = SpellInfo.Way(e.value, pitch), by = e.actor, target = e.target, seed = (uint)rng.Range(1, 9999), life = 1.25f };
                    a.to = At(e.target, out Vec3 t) ? t : g.place.world.SphereCast(a.at, a.at + a.dir * i.reach, 0.08f, out Hit h, ColliderFlags.Minor) ? h.position : a.at + a.dir * i.reach; if (k == Spell.Missiles) a.life = Math.Max(a.life, SpellInfo.Flight(a.at, a.to, SpellInfo.Missiles - 1) + 0.25f); Add(a);
                    for (int n = 0; n < 14; n++) g.particles.Mote(a.at + Any(0.06f), a.dir * rng.Range(0.6f, 2.6f) + Any(0.9f), n % 3 == 0 ? i.Second * 3 : i.First * 3.4f, rng.Range(0.012f, 0.03f), rng.Range(0.3f, 0.8f), 0.4f); break;
                }
                case EventKind.SpellHit:
                {
                    Spell k = (Spell)Mathx.Clamp(e.extra, 0, SpellInfo.Count - 1); SpellInfo i = SpellInfo.Of(k); int n = (int)Math.Round(e.value); if ((k == Spell.Barrier || k == Spell.Hands) && n >= 0 && n < shook.Length) shook[n] = 1; var a = new Act { kind = e.kind, spell = k, at = e.position, to = e.position, by = e.actor, target = e.target, extra = n, seed = (uint)rng.Range(1, 9999), life = k == Spell.Chains ? 0.55f : 0.5f };
                    if (k == Spell.Chains) a.at = n >= 0 && At(n, out Vec3 f) ? f : Tip(e.actor, out Vec3 p) ? p : e.position; else if (k == Spell.Barrier && Every(ref lastWard, 0.12f) == false) break; a.dir = (a.to - a.at).SqrLength > 0.01f ? (a.to - a.at).Normalized : (eye - a.to).Normalized; Add(a);
                    if (k == Spell.Hands) break; g.particles.Sparks(e.position, Vec3.Up * 0.3f, k == Spell.Barrier ? 7 : 14, 3.2f, i.Second * 4); for (int m = 0; m < 6; m++) g.particles.Mote(e.position + Any(0.1f), Any(1.6f), i.First * 4, rng.Range(0.02f, 0.05f), rng.Range(0.25f, 0.6f), 0); break;
                }
                case EventKind.SpellOver:
                {
                    HazardKind k = (HazardKind)e.extra; Spell sp = k == HazardKind.Vortex ? Spell.Vortex : k == HazardKind.Grasp ? Spell.Hands : Spell.Barrier; SpellInfo i = SpellInfo.Of(sp); Add(new Act { kind = e.kind, spell = sp, at = e.position, extra = e.target, life = sp == Spell.Vortex ? 0.75f : 0.6f, seed = (uint)rng.Range(1, 9999) }); Vec3 mid = e.position + Vec3.Up * 0.9f;
                    if (sp == Spell.Vortex) { for (int n = 0; n < 46; n++) { Vec3 w = Any(1).Normalized; bool hot = n % 2 == 0; g.particles.Mote(mid + w * 0.3f, w * rng.Range(2, 7), hot ? new Vec3(5, 1.7f, 0.3f) : new Vec3(0.8f, 2.8f, 5), rng.Range(0.015f, 0.05f), rng.Range(0.35f, 0.95f), hot ? 0.8f : -1.6f, 0.03f); } g.particles.Flash(mid, 2.4f, new Vec3(3, 2.2f, 2.4f), 0.16f); }
                    else for (int n = 0; n < 30; n++) { float a = rng.Range(0, Tau); Vec3 w = Vec3.FromYaw(a); float up = sp == Spell.Barrier ? rng.Range(0, 1.57f) : 0; g.particles.Mote(e.position + w * (e.value * (float)Math.Cos(up)) + Vec3.Up * (e.value * (float)Math.Sin(up)), w * 0.4f, i.First * 3, rng.Range(0.012f, 0.035f), rng.Range(0.5f, 1.3f), 0.5f); } break;
                }
            }
        }
        float lastWard; bool Every(ref float last, float gap) { if (time - last < gap && time >= last) return false; last = time; return true; }
        void Add(Act a) { if (acts.Count > 40) acts.RemoveAt(0); acts.Add(a); }
        Vec3 Any(float r) => new Vec3(rng.Range(-r, r), rng.Range(-r, r), rng.Range(-r, r));
        Pose Of(int i) => i == g.Seat ? g.body.pose : s.actors[i].pose;
        bool At(int i, out Vec3 at) { at = default; if (s == null || i < 0 || i >= s.actors.Length || !s.actors[i].used) return false; at = Of(i).Chest; return true; }
        /// <summary>The head of the staff that somebody holds.</summary>
        bool Tip(int i, out Vec3 at) { at = default; if (s == null || i < 0 || i >= s.actors.Length) return false; for (int h = 0; h < 2; h++) { int k = s.actors[i].Item(h); if (k >= 0 && k < s.items.Length && s.items[k].kind == ItemKind.Staff) { at = Head(i, h); return true; } } return At(i, out at); }
        Vec3 Head(int i, int h) { Pose p = Of(i); ThingShow.InHand(ItemKind.Staff, h, out Vec3 lp, out Quat lq); Quat q = i == g.Seat ? g.body.Drawn_(h) : p.HandRot(h); Vec3 at = p.Hand(h) + q * lp, tip = ThingShow.Tip(ItemKind.Staff); q = q * lq; return Outbreak.Simulation.Cast.Clear(g.place, p.Hand(h), at, q, tip) + q * tip; }

        // ---- a frame

        public void Build(MatchState state, in Pose me, float dt)
        {
            s = state; eye = me.head; time += dt; count = called = 0; lamps.Clear(); calm = g.settings.reducedFlashes ? 0.35f : 1; foreach (Item it in s.items) if (it.kind == ItemKind.Staff && it.where != ItemWhere.Gone) Staff(it);
            foreach (Hazard h in s.hazards) { int i = h.index; if (h.kind != was[i]) { was[i] = h.kind; born[i] = 0; shook[i] = 0; } if (h.kind < HazardKind.Vortex) continue; born[i] += dt; shook[i] = Math.Max(0, shook[i] - dt * 2.5f); if (Vec3.Distance(h.position, eye) > 34) continue; float come = Mathx.Clamp01(born[i] / 0.55f), k = come * Mathx.Clamp01(h.timer / 0.45f); if (h.kind == HazardKind.Vortex) Whirl(h, k, come, dt); else if (h.kind == HazardKind.Grasp) Hands(h, k, dt); else Ward(h, k, come, dt); }
            for (int i = acts.Count - 1; i >= 0; i--) { Act a = acts[i]; a.age += dt; if (a.age >= a.life) { acts.RemoveAt(i); continue; } switch (a.kind) { case EventKind.SpellCast: Cast(a, dt); break; case EventKind.SpellHit: Meets(a); break; case EventKind.Stowed: Home(a); break; default: Ends(a); break; } } Arts(dt); for (int i = 0; i < lamps.Count; i++) { var l = lamps[i]; lamps[i] = (l.at, l.color * Dim, l.range); } Temper(me, dt);
        }

        /// <summary>How much of the view may burn at once. A wand at rest is 0.6, a fine large spell 2; 9 would be nothing but white.</summary>
        public const float Bearable = 2.2f;
        /// <summary>How brightly the view burns, before and after it is tempered: for tests.</summary>
        public float flood, tempered; float temper = 1;
        static float Fills(Look how) { switch (how) { case Look.Circle: case Look.Shock: case Look.Dome: case Look.Orb: case Look.Hexes: case Look.Snow: case Look.Clock: return 0.2f; case Look.Crack: case Look.Rune: return 0.12f; case Look.Sun: case Look.Ribbon: case Look.Beam: case Look.Blade: return 0.5f; default: return 0.3f; } }
        /// <summary>One budget for all light of all spells: whatever is cast together, and by however many, the view is never only white. All layers grow softer together, at once, and come back slowly.</summary>
        void Temper(in Pose me, float dt)
        {
            Vec3 ahead = me.headRot.Forward; float sum = 0; for (int i = 0; i < count; i++)
            {
                UiPoint a = points[i * 4], b = points[i * 4 + 1], c = points[i * 4 + 2], d = points[i * 4 + 3]; if (Solid((Look)(int)a.sx)) continue; var at = new Vec3((a.x + c.x) * 0.5f, (a.y + c.y) * 0.5f, (a.z + c.z) * 0.5f) - eye; float r2 = at.SqrLength + 0.12f, r = (float)Math.Sqrt(r2); if (Vec3.Dot(at, ahead) < -0.2f * r) continue;
                Vec3 area = Vec3.Cross(new Vec3(c.x - a.x, c.y - a.y, c.z - a.z), new Vec3(d.x - b.x, d.y - b.y, d.z - b.z)) * 0.5f; sum += Math.Min(2.5f, Math.Abs(Vec3.Dot(area, at)) / (r2 * r)) * a.sy * ((a.color >> 24) + (c.color >> 24)) * (1 / 510f) * Fills((Look)(int)a.sx);
            }
            flood = sum; float may = Bearable * (calm < 1 ? 0.5f : 1), aim = sum > may ? may / sum : 1; temper = aim < temper ? aim : Math.Min(aim, temper + dt * 0.8f); tempered = sum * temper; if (temper > 0.995f) return; for (int i = 0; i < count * 4; i++) if (!Solid((Look)(int)points[i].sx)) points[i].sy *= temper;
        }

        /// <summary>A staff is never quite dark: its stone burns in the colour of the chosen spell, with a small seal round it.</summary>
        void Staff(Item it)
        {
            SpellInfo k = SpellInfo.Of(it.mode); bool held = it.where == ItemWhere.Held && it.holder >= 0; Vec3 at = held ? Head(it.holder, it.hand) : it.position + it.rotation * ThingShow.Tip(ItemKind.Staff); if (Vec3.Distance(at, eye) > 18) return; float full = it.charge / 100f, beat = 0.85f + 0.15f * (float)Math.Sin(time * 3.1f);
            Orb(at, 0.11f + 0.03f * full, k.First, (0.9f + 1.8f * full) * beat, 1, it.index); lamps.Add((at, k.First * ((held ? 0.75f : 0.3f) * (0.35f + full) * beat), 3.4f)); if (!held) return;
            Vec3 up = (at - Of(it.holder).Hand(it.hand)).Normalized; Frame(up, out Vec3 x, out Vec3 y); Ring(at, x, y, 0.085f, time * 1.3f, k.First, 1.5f, 0.8f, 1, it.index + 3); for (int i = 0; i < 3; i++) { float a = time * 1.7f + i * Tau / 3; Rune(at + (x * (float)Math.Cos(a) + y * (float)Math.Sin(a)) * 0.115f + up * (0.02f * (float)Math.Sin(time * 2 + i * 2)), 0.017f, k.Second, 2.2f, i < full * 3 + 0.5f ? 0.9f : 0.15f, it.mode * 7 + i); }
        }

        /// <summary>Circles stand before the hand and lie round the feet, and glyphs go round whoever casts.</summary>
        void Cast(Act a, float dt)
        {
            SpellInfo k = SpellInfo.Of(a.spell); float t = a.age / 1.25f, open = Mathx.Clamp01(a.age / 0.16f), fade = Mathx.Clamp01((1.25f - a.age) / 0.7f); bool own = a.by == g.Seat; if (fade > 0)
            {
                Frame(a.dir, out Vec3 x, out Vec3 y); float big = (own ? 0.24f : 0.42f) * (0.5f + 0.5f * Ease(open)); Vec3 at = a.at + a.dir * 0.12f; Ring(at, x, y, big, time * 1.1f, k.First, 2.6f, fade, open, a.seed); Ring(at + a.dir * (0.16f + 0.25f * t), x, y, big * 0.62f, -time * 1.7f, k.Second, 2.2f, fade * 0.8f, open, a.seed + 5); Ring(at + a.dir * (0.28f + 0.5f * t), x, y, big * 0.34f, time * 2.6f, k.First, 2.4f, fade * 0.7f, open, a.seed + 9);
                if (At(a.by, out Vec3 chest)) { Vec3 feet = Under(chest); Ring(feet, Vec3.Right, Vec3.Forward, 1.05f * Ease(Mathx.Clamp01(a.age / 0.35f)), time * 0.6f, k.First, 1.9f, fade, Mathx.Clamp01(a.age / 0.4f), a.seed + 2); for (int i = 0; i < 9; i++) { float w = time * 1.5f + i * Tau / 9, r = 0.72f + 0.1f * (float)Math.Sin(i * 2.4f); Rune(feet + new Vec3((float)Math.Cos(w) * r, 0.25f + 0.12f * (i % 3) + 0.95f * Ease(t) + 0.1f * (float)Math.Sin(time * 2 + i), (float)Math.Sin(w) * r), own ? 0.05f : 0.075f, i % 2 == 0 ? k.First : k.Second, 2.6f, fade * 0.9f, (int)a.seed + i); } }
                Orb(a.at, 0.30f * (1 - t), k.First, 5 * calm * fade * fade, 1, a.seed); lamps.Add((a.at, k.First * (7 * calm * fade * fade), 7));
            }
            if (a.spell != Spell.Missiles) return; if (At(a.target, out Vec3 to) && Vec3.Distance(to, a.to) < 9 * dt + 0.6f) a.to = to;
            for (int i = 0; i < SpellInfo.Missiles; i++)
            {
                float all = SpellInfo.Flight(a.at, a.to, i), u = a.age / all, back = 0.34f / Math.Max(0.35f, all); if (u - back > 1) continue; float head = Math.Min(1, u); const int Parts = 12; Vec3 last = default; for (int n = 0; n <= Parts; n++) { float v = Math.Max(0, Mathx.Lerp(u - back, u, n / (float)Parts)); Vec3 p = SpellInfo.Bow(a.at, a.dir, a.to, i, Math.Min(1, v)); if (n > 0) Ribbon(last, p, 0.02f + 0.10f * (n - 1) / Parts, 0.02f + 0.10f * n / Parts, k.First, 3.2f, (n - 1f) / Parts, (float)n / Parts, (n - 1f) / Parts, (float)n / Parts, i + a.seed % 50); last = p; }
                if (u > 1) continue; Vec3 here = SpellInfo.Bow(a.at, a.dir, a.to, i, head), on = SpellInfo.Bow(a.at, a.dir, a.to, i, Math.Min(1, head + 0.04f)) - here; if (on.SqrLength < 1e-6f) on = a.dir; Orb(here, 0.17f, k.First, 6, 1, i + a.seed); Orb(here, 0.06f, k.Second, 9, 1, i + a.seed + 3); Frame(on.Normalized, out Vec3 x, out Vec3 y); Ring(here, x, y, 0.15f, time * 7 + i, k.Second, 2.4f, 0.9f, 1, a.seed + (uint)i);
                for (int n = 1; n < 4; n++) { float w = time * 9 + n * 2.1f; Vec3 p = SpellInfo.Bow(a.at, a.dir, a.to, i, Math.Max(0, head - back * 0.22f * n)); Rune(p + (x * (float)Math.Cos(w) + y * (float)Math.Sin(w)) * 0.09f, 0.045f, k.Second, 2.8f, 1 - n * 0.24f, (int)a.seed + n + i * 4); } lamps.Add((here, k.First * 3.4f, 5)); if (rng.Chance(dt * 40)) g.particles.Mote(here, on.Normalized * -0.6f + Any(0.35f), k.First * 4, rng.Range(0.01f, 0.025f), rng.Range(0.2f, 0.6f), 0.1f);
            }
        }

        /// <summary>A staff that was let go flies back to the belt: a streak of light in a bow, and a small seal that closes where it hangs.</summary>
        void Home(Act a)
        {
            if (a.by >= s.actors.Length || !s.actors[a.by].used) return; Pose p = Of(a.by); SpellInfo k = SpellInfo.Of(0); Vec3 to = p.head + Quat.FromYaw(p.headRot.Yaw) * new Vec3(a.target == 0 ? -0.24f : 0.24f, -0.47f, 0.01f), side = Quat.FromYaw(p.headRot.Yaw) * new Vec3(a.target == 0 ? -0.16f : 0.16f, -0.05f, 0.1f); float u = Ease(Mathx.Clamp01(a.age / 0.28f)), fade = Mathx.Clamp01((a.life - a.age) / 0.3f); Vec3 P(float w) => Vec3.Lerp(a.at, to, w) + side * (float)Math.Sin(w * Math.PI);
            Vec3 last = P(Math.Max(0, u - 0.6f)); for (int i = 1; i <= 10; i++) { float w = Mathx.Lerp(Math.Max(0, u - 0.6f), u, i / 10f); Vec3 q = P(w); Ribbon(last, q, 0.004f + 0.02f * (i - 1) / 10f, 0.004f + 0.02f * i / 10f, k.First, 3.4f, fade * (i - 1) / 10f, fade * i / 10f, (i - 1) / 10f, i / 10f, i); last = q; } if (u < 1) { Orb(P(u), 0.09f, k.Second, 4, 1, a.seed); lamps.Add((P(u), k.First * 2, 3)); return; }
            float v = Mathx.Clamp01((a.age - 0.28f) / (a.life - 0.28f)); Ring(to, Vec3.Right, Vec3.Forward, 0.16f - 0.08f * v, time * 4, k.First, 2.2f, 1 - v, 1, a.seed); lamps.Add((to, k.First * (1.5f * (1 - v)), 2.5f));
        }

        void Meets(Act a)
        {
            SpellInfo k = SpellInfo.Of(a.spell); float t = a.age / a.life, fade = (1 - t) * (1 - t); switch (a.spell)
            {
                case Spell.Missiles: { Vec3 to = (eye - a.to).Normalized; Frame(to, out Vec3 x, out Vec3 y); Ring(a.to, x, y, 0.12f + 0.6f * Ease(t), time * 3, k.First, 3, fade, 1, a.seed); Orb(a.to, 0.45f * (1 - 0.5f * t), k.First, 6 * calm * fade, 1, a.seed); lamps.Add((a.to, k.First * (6 * calm * fade), 6)); break; }
                case Spell.Hands: { Vec3 f = At(a.target, out Vec3 c) ? c : a.to; Ring(f + Vec3.Down * 0.35f, Vec3.Right, Vec3.Forward, 0.75f - 0.35f * Ease(t), -time * 3, k.First, 2.4f, fade, 1, a.seed); break; }
                case Spell.Barrier: { Vec3 outward = Vec3.Up; foreach (Hazard h in s.hazards) if (h.kind == HazardKind.Ward && h.index == a.extra) outward = (a.to - h.position).Normalized; Frame(outward, out Vec3 x, out Vec3 y); Ring(a.to, x, y, 0.15f + 0.75f * Ease(t), time, k.Second, 3, fade, 1, a.seed); lamps.Add((a.to, k.First * (3 * calm * fade), 4)); break; }
                case Spell.Chains:
                {
                    Vec3 from = a.extra >= 0 && At(a.extra, out Vec3 b) ? b : a.extra < 0 && Tip(a.by, out Vec3 p) ? p : a.at, to = At(a.target, out Vec3 c) ? c : a.to; uint turn = a.seed + (uint)(a.age * (calm < 1 ? 5 : 19)) * 31; float d = Vec3.Distance(from, to); Jagged(from, to, 0.16f + d * 0.03f, turn, 0.10f, k.First, 6 * fade, 14); Jagged(from, to, 0.09f + d * 0.02f, turn + 7, 0.045f, k.Second, 7 * fade, 12); Jagged(from, to, 0.30f + d * 0.05f, turn + 13, 0.035f, k.First, 4 * fade, 10);
                    var r = new Rng(turn * 7 + 3); for (int i = 0; i < 4; i++) { Vec3 o = Vec3.Lerp(from, to, r.Range(0.2f, 0.95f)); Jagged(o, o + new Vec3(r.Range(-1f, 1f), r.Range(-1f, 1f), r.Range(-1f, 1f)) * 0.6f, 0.1f, turn + 40 + (uint)i, 0.022f, k.First, 4 * fade, 5); }
                    Vec3 see = (eye - to).Normalized; Frame(see, out Vec3 x, out Vec3 y); Ring(to, x, y, 0.42f + 0.1f * t, time * 4, k.First, 2.6f, fade, 1, a.seed); Orb(to, 0.4f, k.First, 4.5f * calm * fade, 1, a.seed); lamps.Add((Vec3.Lerp(from, to, 0.6f), k.First * (9 * calm * fade), 8)); break;
                }
            }
        }

        void Ends(Act a)
        {
            SpellInfo k = SpellInfo.Of(a.spell); float t = a.age / a.life, fade = (1 - t) * (1 - t), wide = k.radius * (0.35f + 1.1f * Ease(t)); Vec3 mid = a.at + Vec3.Up * 0.9f; if (a.spell == Spell.Hands) { Ring(a.at + Vec3.Up * 0.04f, Vec3.Right, Vec3.Forward, k.radius * (1 - 0.5f * t), time, k.First, 2, fade, 1, a.seed); return; }
            if (a.spell == Spell.Barrier) { Dome(a.at, k.radius * (1 + 0.18f * Ease(t)), k.First, 2, fade, time, 1); Ring(a.at + Vec3.Up * 0.04f, Vec3.Right, Vec3.Forward, k.radius * (1 + 0.3f * t), time, k.First, 2, fade, 1, 4); return; }
            Ring(a.at + Vec3.Up * 0.04f, Vec3.Right, Vec3.Forward, wide, time * 2, new Vec3(1, 0.32f, 0.08f), 3.4f, fade, 1, a.seed); Ring(mid, Vec3.Right, Vec3.Forward, wide * 0.8f, -time * 2, new Vec3(0.25f, 0.65f, 1), 3.4f, fade, 1, a.seed + 4); Orb(mid, 1.8f * (1 - 0.4f * t), new Vec3(1, 0.62f, 0.5f), 7 * calm * fade * fade, 1, a.seed);
            for (int i = 0; i < 16; i++) { float w = i * Tau / 16 + (i * 7 % 5) * 0.1f, up = ((i * 5) % 7 - 2) * 0.22f; Vec3 o = new Vec3((float)Math.Cos(w), up, (float)Math.Sin(w)).Normalized; Ribbon(mid + o * (wide * 0.45f), mid + o * wide, 0.05f, 0.015f, i % 2 == 0 ? new Vec3(1, 0.36f, 0.08f) : new Vec3(0.3f, 0.7f, 1), 5, 0, fade, 0, 1, i); } lamps.Add((mid, new Vec3(9, 6, 6) * (calm * fade), 11));
        }

        /// <summary>Two arms, one of fire and one of ice, go round each other from the floor to the ceiling.</summary>
        void Whirl(Hazard h, float k, float come, float dt)
        {
            const int Round = 22, High = 7; float tall = 2.35f * Ease(come); for (int shell = 0; shell < 2; shell++) for (int j = 0; j < High; j++) for (int i = 0; i < Round; i++)
            {
                for (int c = 0; c < 4; c++) { float v = (j + (c >= 2 ? 1 : 0)) / (float)High, a = (i + (c == 1 || c == 2 ? 1 : 0)) / (float)Round, w = a * Tau, r = (shell == 0 ? 0.30f : 0.16f) + (shell == 0 ? 1.45f : 0.8f) * (float)Math.Pow(v, 1.5f) * (h.radius / 2.6f); float lean = 0.12f * (float)Math.Sin(time * 2.1f + v * 3); Vec3 p = h.position + new Vec3((float)Math.Cos(w) * r + lean * v, v * tall, (float)Math.Sin(w) * r + lean * 0.7f * v); Vec3 n = new Vec3((float)Math.Cos(w), -0.4f, (float)Math.Sin(w)); float rim = 1 - Math.Abs(Vec3.Dot(n.Normalized, (eye - p).Normalized)); Put(c, p, a, v, Look.Whirl, shell == 0 ? 2.4f : 3.6f, shell, h.index, Vec3.One, k * (0.55f + 0.45f * rim)); } count++; if (count >= Most) return;
            }
            Ring(h.position + Vec3.Up * 0.03f, Vec3.Right, Vec3.Forward, h.radius * Ease(come), time * 0.9f, new Vec3(1, 0.34f, 0.08f), 2, k, come, h.index + 30); Ring(h.position + Vec3.Up * 0.05f, Vec3.Right, Vec3.Forward, h.radius * 0.72f * Ease(come), -time * 1.4f, new Vec3(0.22f, 0.62f, 1), 2.2f, k, come, h.index + 37);
            for (int i = 0; i < 6; i++) { float w = -time * 1.9f + i * Tau / 6; Rune(h.position + new Vec3((float)Math.Cos(w) * h.radius * 0.85f, 0.4f + 0.3f * (i % 3) + 0.1f * (float)Math.Sin(time * 3 + i), (float)Math.Sin(w) * h.radius * 0.85f), 0.11f, i % 2 == 0 ? new Vec3(1, 0.42f, 0.1f) : new Vec3(0.35f, 0.75f, 1), 2.6f, k, h.index * 9 + i); }
            float flicker = 0.8f + 0.2f * calm * (float)Math.Sin(time * 17) * (float)Math.Sin(time * 11); Vec3 side = Vec3.FromYaw(time * 1.5f) * 0.7f; lamps.Add((h.position + Vec3.Up * 1.1f + side, new Vec3(4.6f, 1.5f, 0.3f) * (k * flicker), 7)); lamps.Add((h.position + Vec3.Up * 1.3f - side, new Vec3(0.5f, 1.7f, 3.8f) * k, 7));
            if ((dust[h.index] -= dt) > 0 || k < 0.4f) return; dust[h.index] = 0.022f; for (int n = 0; n < 2; n++) { float a = rng.Range(0, Tau), r = rng.Range(0.3f, h.radius); Vec3 o = Vec3.FromYaw(a), round = new Vec3(o.z, 0, -o.x); bool hot = n == 0; g.particles.Mote(h.position + o * r + Vec3.Up * rng.Range(0.05f, 1.3f), round * rng.Range(2, 3.6f) - o * 0.7f + Vec3.Up * rng.Range(0.5f, 1.8f), hot ? new Vec3(5, 1.6f, 0.25f) : new Vec3(1.2f, 2.9f, 4.6f), hot ? rng.Range(0.012f, 0.03f) : rng.Range(0.014f, 0.04f), rng.Range(0.4f, 0.9f), hot ? 0.7f : 0, 0.025f); }
        }

        /// <summary>Forearms of light, and fingers that close as they rise.</summary>
        void Hands(Hazard h, float k, float dt)
        {
            SpellInfo f = SpellInfo.Of(Spell.Hands); Ring(h.position + Vec3.Up * 0.03f, Vec3.Right, Vec3.Forward, h.radius * Ease(k), time * 0.35f, f.First, 1.9f, k, k, h.index + 60); Ring(h.position + Vec3.Up * 0.03f, Vec3.Right, Vec3.Forward, h.radius * 0.45f, -time * 0.8f, f.Second, 1.6f, k * 0.8f, k, h.index + 61); Vec3 prey = default; float near = h.radius + 0.4f; foreach (Actor a in s.actors) if (a.Up && a.Infected && Vec3.FlatDistance(a.pose.Chest, h.position) < near) { near = Vec3.FlatDistance(a.pose.Chest, h.position); prey = a.pose.Chest; }
            bool holds = prey != default; const int Arms = 8; for (int i = 0; i < Arms; i++)
            {
                float w = i * 2.399f + h.index, r = h.radius * (float)Math.Sqrt((i + 0.6f) / Arms) * 0.92f, rise = Ease(Mathx.Clamp01(born[h.index] * 1.7f - i * 0.11f)) * Mathx.Clamp01(h.timer / 0.5f); if (rise < 0.03f) continue; Vec3 root = h.position + new Vec3((float)Math.Cos(w) * r, -0.06f, (float)Math.Sin(w) * r), to = holds ? (prey - root) : new Vec3((float)Math.Sin(time * 0.9f + i), 5, (float)Math.Cos(time * 1.1f + i * 2)); if (holds && to.Length > 1.8f) to = to.Normalized + Vec3.Up;
                Vec3 up = (Vec3.Up * 1.1f + to.Normalized * (holds ? 0.95f : 0.35f) + new Vec3((float)Math.Sin(time * 1.7f + i * 1.3f), 0, (float)Math.Cos(time * 1.4f + i)) * 0.12f).Normalized; float size = (0.85f + 0.4f * ((i * 5) % 8) / 8f), curl = holds ? 0.55f + 0.35f * (float)Math.Sin(time * 5 + i) : 0.3f + 0.22f * (float)Math.Sin(time * 1.6f + i); Arm(root, up, (holds ? prey - root : Vec3.FromYaw(w + time * 0.2f)).Flat, size, rise, curl, i % 2 == 0, f, k);
            }
            lamps.Add((h.position + Vec3.Up * 0.6f, f.First * (2.8f * k * (0.9f + 0.1f * (float)Math.Sin(time * 4))), 6)); if ((dust[h.index] -= dt) > 0) return; dust[h.index] = 0.05f; float at = rng.Range(0, Tau), q = h.radius * (float)Math.Sqrt(rng.Range(0, 1f)); g.particles.Mote(h.position + Vec3.FromYaw(at) * q, Vec3.Up * rng.Range(0.3f, 0.9f) + Any(0.1f), f.First * 3, rng.Range(0.012f, 0.03f), rng.Range(0.7f, 1.5f), 0.2f);
        }
        void Arm(Vec3 root, Vec3 up, Vec3 toward, float size, float rise, float curl, bool left, SpellInfo f, float k)
        {
            Vec3 palm = (toward - up * Vec3.Dot(toward, up)); palm = palm.SqrLength > 1e-4f ? palm.Normalized : Vec3.Cross(up, Vec3.Right).Normalized; Vec3 side = Vec3.Cross(up, palm); float l = 0.62f * size * rise; Vec3 elbow = root - up * 0.05f, wrist = root + up * l, mid = Vec3.Lerp(elbow, wrist, 0.5f) - palm * 0.02f; float fat = 0.055f * size; Tube(elbow, mid, fat * 1.25f, fat, side, palm, 1, f, 0.0f, 0.6f * k); Tube(mid, wrist, fat, fat * 0.66f, side, palm, 1, f, 0.6f * k, k); Vec3 knuckles = wrist + (up + palm * (0.25f * curl)).Normalized * (0.13f * size); Tube(wrist, knuckles, fat * 0.8f, fat * 1.15f, side, palm, 0.5f, f, k, k);
            for (int i = 0; i < 5; i++) { bool thumb = i == 4; float o = thumb ? (left ? -1.15f : 1.15f) : (i - 1.5f) * 0.55f * (left ? -1 : 1) * -1, len = (thumb ? 0.075f : 0.085f - 0.008f * Math.Abs(i - 1.4f)) * size, bend = thumb ? curl * 0.5f : curl; Vec3 at = thumb ? Vec3.Lerp(wrist, knuckles, 0.35f) + side * (o * fat) : knuckles + side * (o * fat * 1.2f), way = (up + side * (o * (thumb ? 0.9f : 0.25f)) + palm * 0.15f).Normalized; float thick = 0.0155f * size; for (int n = 0; n < 3; n++) { way = (way + palm * (bend * 0.95f)).Normalized; Vec3 next = at + way * (len * (1 - 0.16f * n)); Tube(at, next, thick * (1 - 0.17f * n), thick * (1 - 0.17f * (n + 1)), side, palm, 1, f, k, k, 5); at = next; } }
        }
        void Tube(Vec3 a, Vec3 b, float ra, float rb, Vec3 x, Vec3 z, float flat, SpellInfo f, float ka, float kb, int sides = 7)
        {
            for (int i = 0; i < sides && count < Most; i++, count++) for (int c = 0; c < 4; c++) { bool top = c >= 2; float w = (i + (c == 1 || c == 2 ? 1 : 0)) * Tau / sides; Vec3 n = x * (float)Math.Cos(w) + z * ((float)Math.Sin(w) * flat); Vec3 p = (top ? b : a) + n * (top ? rb : ra); float rim = 1 - Math.Abs(Vec3.Dot(n.Normalized, (eye - p).Normalized)); Put(c, p, p.x * 3 + p.z * 2, p.y, Look.Ghost, 1.5f, 1, 0, Vec3.Lerp(f.First, f.Second, rim * rim * 0.5f), (top ? kb : ka) * (0.10f + 0.9f * rim * rim)); }
        }

        /// <summary>A dome of lines that all follow from one circle, with seals round it that turn against each other.</summary>
        void Ward(Hazard h, float k, float come, float dt)
        {
            SpellInfo f = SpellInfo.Of(Spell.Barrier); float r = h.radius * (0.4f + 0.6f * Ease(come)), hit = shook[h.index], weak = h.timer < 1.5f ? 0.75f + 0.25f * (float)Math.Sin(h.timer * 14 * (0.4f + 0.6f * calm)) : 1; k *= weak; Dome(h.position, r, f.First, 1.7f + 2.4f * hit, k, time, come); Ring(h.position + Vec3.Up * 0.03f, Vec3.Right, Vec3.Forward, r, time * 0.25f, f.First, 1.1f + hit, k, come, 4); Ring(h.position + Vec3.Up * 0.05f, Vec3.Right, Vec3.Forward, r * 0.62f, -time * 0.4f, f.Second, 0.8f, k * 0.8f, come, 9);
            for (int i = 0; i < 5; i++) { float w = time * 0.5f + i * Tau / 5; Vec3 o = new Vec3((float)Math.Cos(w), 0.34f, (float)Math.Sin(w)).Normalized; Frame(o, out Vec3 x, out Vec3 y); Ring(h.position + o * (r * 1.02f), x, y, 0.34f, -time * 0.9f, f.Second, 1.2f, k, come, (uint)(i + 20)); } for (int i = 0; i < 12; i++) { float w = -time * 0.42f + i * Tau / 12; Rune(h.position + new Vec3((float)Math.Cos(w) * r * 1.08f, 0.28f + 0.05f * (float)Math.Sin(time * 2 + i), (float)Math.Sin(w) * r * 1.08f), 0.085f, f.First, 2.8f, k, i * 3 + 1); }
            lamps.Add((h.position + Vec3.Up * 1.5f, f.First * ((2.3f + 3 * hit * calm) * k), 7)); if ((dust[h.index] -= dt) > 0) return; dust[h.index] = 0.07f; float a = rng.Range(0, Tau); g.particles.Mote(h.position + Vec3.FromYaw(a) * r, Vec3.Up * rng.Range(0.3f, 0.8f), f.First * 3, rng.Range(0.01f, 0.024f), rng.Range(0.8f, 1.7f), 0.1f);
        }
        void Dome(Vec3 at, float r, Vec3 color, float glow, float k, float seed, float come)
        {
            const int Round = 26, High = 8; for (int j = 0; j < High; j++) for (int i = 0; i < Round && count < Most; i++, count++) for (int c = 0; c < 4; c++)
            {
                float down = (j + (c >= 2 ? 0 : 1)) / (float)High * 1.5708f, w = (i + (c == 1 || c == 2 ? 1 : 0)) * Tau / Round, sin = (float)Math.Sin(down); Vec3 n = new Vec3((float)Math.Cos(w) * sin, (float)Math.Cos(down), (float)Math.Sin(w) * sin), p = at + n * r; float rim = 1 - Math.Abs(Vec3.Dot(n, (eye - p).Normalized)), flat = down / 1.5708f; Put(c, p, (float)Math.Cos(w) * flat, (float)Math.Sin(w) * flat, Look.Dome, glow, come, 0, color, k * (0.42f + 0.58f * rim * rim));
            }
        }

        // ---- faces

        static float Ease(float t) { t = 1 - Mathx.Clamp01(t); return 1 - t * t * t; }
        static void Frame(Vec3 n, out Vec3 x, out Vec3 y) { x = Vec3.Cross(Math.Abs(n.y) > 0.95f ? Vec3.Right : Vec3.Up, n).Normalized; y = Vec3.Cross(n, x); }
        Vec3 Under(Vec3 at) => g.place.world.SphereCast(at, at + Vec3.Down * 4, 0.05f, out Hit h, ColliderFlags.Minor) ? h.position + Vec3.Up * 0.03f : at + Vec3.Down;
        void Put(int c, Vec3 p, float u, float v, Look how, float glow, float shape, float seed, Vec3 color, float strength)
        {
            float top = Math.Max(1e-3f, Math.Max(color.x, Math.Max(color.y, color.z))); if (how == Look.Smoke) glow = Math.Min(glow, 1.3f / top); /* lit by its own blast, smoke would be only white */ uint q = (uint)(Mathx.Clamp01(strength) * 255) << 24 | (uint)(Mathx.Clamp01(color.x / top) * 255) << 16 | (uint)(Mathx.Clamp01(color.y / top) * 255) << 8 | (uint)(Mathx.Clamp01(color.z / top) * 255); points[count * 4 + c] = new UiPoint { x = p.x, y = p.y, z = p.z, u = u, v = v, sx = (float)how, sy = glow * top * (hush >= 1 || Solid(how) ? 1 : how == Look.Ribbon || how == Look.Circle ? (float)Math.Sqrt(hush) : hush), r = shape, mode = how == Look.Circle && design > 0 ? design + 16384 * ((int)seed & 3) : seed, color = q };
        }
        static bool Solid(Look how) => how == Look.Hole || how == Look.Rock || how == Look.Planet || how == Look.Smoke || how == Look.Window || how == Look.Eye || how == Look.Veil || how == Look.Page;
        /// <summary>How bright the layers at the tip of a wand are. Great spells lay many over each other, and only softer ones leave their seal to be seen.</summary>
        float hush = 1; void Hush(int level, bool own) => hush = Mathx.Lerp(1, own ? 0.18f : 0.50f, Mathx.Clamp01(level / 250f));
        /// <summary>A face that fills the view must not blind: the larger it stands before the eye, the softer it shines. Solid things (holes, rocks, planets) stay as they are.</summary>
        float Soft(Vec3 at, Vec3 x, Look how) { if (Solid(how)) return 1; float much = x.Length / ((at - eye).Length + 0.4f); return much < 1.1f ? 1 : (float)Math.Pow(1.1f / much, 0.8f); }
        void Face(Vec3 at, Vec3 x, Vec3 y, Look how, Vec3 color, float glow, float strength, float shape, float seed) { if (count >= Most || strength < 0.004f) return; strength *= Soft(at, x, how); for (int c = 0; c < 4; c++) { float u = c == 1 || c == 2 ? 1 : -1, v = c >= 2 ? 1 : -1; Put(c, at + x * u + y * v, u, v, how, glow, shape, seed, color, strength); } count++; }
        void Ring(Vec3 at, Vec3 x, Vec3 y, float r, float turn, Vec3 color, float glow, float strength, float drawn, uint seed) { float c = (float)Math.Cos(turn) * r, s_ = (float)Math.Sin(turn) * r; Face(at, x * c + y * s_, y * c - x * s_, Look.Circle, color, glow, strength, drawn, seed % 64); }
        void Ring(Vec3 at, Vec3 x, Vec3 y, float r, float turn, Vec3 color, float glow, float strength, float drawn, int seed) => Ring(at, x, y, r, turn, color, glow, strength, drawn, (uint)seed);
        void Facing(Vec3 at, float size, Look how, Vec3 color, float glow, float strength, float shape, float seed) { Vec3 n = (eye - at).Normalized; Frame(n, out Vec3 x, out Vec3 y); Face(at, x * -size, y * size, how, color, glow, strength, shape, seed); }
        void Rune(Vec3 at, float size, Vec3 color, float glow, float strength, int seed) => Facing(at, size, Look.Rune, color, glow, strength, 1, Math.Abs(seed) % 64);
        void Orb(Vec3 at, float size, Vec3 color, float glow, float strength, float seed) => Facing(at, size, Look.Orb, color, glow, strength, 1, seed % 64);
        void Ribbon(Vec3 a, Vec3 b, float wa, float wb, Vec3 color, float glow, float ka, float kb, float ua, float ub, float seed)
        {
            if (count >= Most) return; Vec3 d = b - a; if (d.SqrLength < 1e-8f) return; d = d.Normalized; Vec3 sa = Vec3.Cross(d, (eye - a).Normalized), sb = Vec3.Cross(d, (eye - b).Normalized); sa = sa.SqrLength > 1e-6f ? sa.Normalized * wa : Vec3.Up * wa; sb = sb.SqrLength > 1e-6f ? sb.Normalized * wb : Vec3.Up * wb; Put(0, a - sa, ua, -1, Look.Ribbon, glow, 1, seed % 64, color, ka); Put(1, b - sb, ub, -1, Look.Ribbon, glow, 1, seed % 64, color, kb); Put(2, b + sb, ub, 1, Look.Ribbon, glow, 1, seed % 64, color, kb); Put(3, a + sa, ua, 1, Look.Ribbon, glow, 1, seed % 64, color, ka); count++;
        }
        /// <summary>Lightning: a line that is bent anew many times a second, and always ends where it should.</summary>
        void Jagged(Vec3 a, Vec3 b, float wild, uint seed, float wide, Vec3 color, float glow, int parts)
        {
            var r = new Rng(seed * 2654435761u + 1); Frame((b - a).SqrLength > 1e-6f ? (b - a).Normalized : Vec3.Up, out Vec3 x, out Vec3 y); Vec3 last = a; for (int i = 1; i <= parts; i++) { float t = i / (float)parts, k = wild * (float)Math.Sin(t * Math.PI); Vec3 p = Vec3.Lerp(a, b, t) + x * (r.Range(-1f, 1f) * k) + y * (r.Range(-1f, 1f) * k); Ribbon(last, p, wide, wide, color, glow, 1, 1, t, t, seed % 60); last = p; }
        }
    }
}
