using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>One mesh of a machine or a thing to carry: which, where, how large, and how its own lamps shine.</summary>
    public struct Part { public string mesh; public Vec3 at, scale, lamp; public Quat turn; public Part(string mesh, Vec3 at, Quat turn, Vec3 lamp = default) { this.mesh = mesh; this.at = at; this.turn = turn; this.lamp = lamp; scale = Vec3.One; } }

    /// <summary>What machines and things look like in the state they are in. The same for every engine that draws them.</summary>
    public static class ThingShow
    {
        public static readonly Vec3 Red = Rgb(0xFF3A22), Amber = Rgb(0xFFA030), Green = Rgb(0x4CFF7A), Cyan = Rgb(0x5FE8FF), Teal = Rgb(0x2FE0C8), White = Rgb(0xFFF0DC);
        public static Vec3 Rgb(uint c) { float L(uint v) => (float)Math.Pow((v & 255) / 255f, 2.2); return new Vec3(L(c >> 16), L(c >> 8), L(c)); }
        /// <summary>The colour somebody chose, in linear light.</summary>
        public static Vec3 Linear(Vec3 c) => new Vec3((float)Math.Pow(c.x, 2.2), (float)Math.Pow(c.y, 2.2), (float)Math.Pow(c.z, 2.2));
        static float Beat(float time, float rate, float low = 0.15f) => low + (1 - low) * (0.5f + 0.5f * (float)Math.Sin(time * rate * Mathx.Tau));

        /// <summary>The name of the leaf of a door or a window: its kind and its size in centimetres.</summary>
        public static string Leaf(string kind, Vec3 half) { bool flat = half.y < 0.2f && kind != "raft"; float w = Math.Max(half.x, half.z) * 2, h = (flat ? Math.Min(half.x, half.z) : half.y) * 2; return $"{kind}_{(int)Math.Round(w * 100)}x{(int)Math.Round(h * 100)}"; }
        /// <summary>Every mesh that this door, window or front can need, whole or broken.</summary>
        public static IEnumerable<string> Fronts(DeviceDef d)
        {
            string[] kinds = d.look != "" && (d.kind == DeviceKind.Door || d.kind == DeviceKind.Cabinet) ? new[] { d.look } : d.kind switch { DeviceKind.Door => new[] { "door", "torn" }, DeviceKind.Shutter => new[] { "shutter", "torn" }, DeviceKind.BlastDoor => new[] { "blast" }, DeviceKind.Pane => new[] { "pane", "shards" }, DeviceKind.GrowthNode => new[] { "membrane" }, DeviceKind.Platform => new[] { "raft" }, _ => Array.Empty<string>() };
            foreach (string k in kinds) yield return Leaf(k, d.half);
        }
        static Quat Upright(DeviceDef d) { if (d.half.y < 0.2f && d.kind != DeviceKind.Platform) return Quat.FromYaw(d.half.x < d.half.z ? Mathx.Pi / 2 : 0) * Quat.AxisAngle(Vec3.Right, -Mathx.Pi / 2); return Quat.FromYaw(d.half.x < d.half.z ? Mathx.Pi / 2 : 0); }

        /// <summary>Whether a task wants something of this machine right now, and if so, its kind.</summary>
        public static bool Wanted(MatchState s, LevelDef level, int i, out TaskNow task)
        {
            for (int k = 0; k < s.taskCount; k++) { TaskNow t = s.tasks[k]; if (!t.open || t.done) continue; foreach (int d in new[] { t.d0, t.d1, t.d2 }) if (d != 0xFFFF && d < level.devices.Count && (d == i || level.devices[d].group >= 0 && level.devices[d].group == level.devices[i].group)) { task = t; return true; } } task = null; return false;
        }

        /// <summary>The meshes of one machine. panel: where its solid is at the moment.</summary>
        public static void Device(LevelDef level, MatchState s, int i, Vec3 panel, float time, List<Part> parts, float stir = 0)
        {
            DeviceDef d = level.devices[i]; DeviceNow n = s.devices[i]; Quat q = Upright(d), face = Quat.FromYaw(d.yaw); bool broken = n.Has(DeviceFlags.Broken), done = n.Has(DeviceFlags.Done), power = d.room < 0 || s.Powered(level.rooms[d.room].zone), stuck = n.Has(DeviceFlags.Locked) || n.Has(DeviceFlags.Bolted) || n.Has(DeviceFlags.Jammed); Vec3 off = Vec3.Zero, lamp;
            switch (d.kind)
            {
                case DeviceKind.Door when d.look != "": case DeviceKind.Cabinet when d.look != "": Front(d, n, q, panel, broken, time, i, parts, stir); break;
                case DeviceKind.Door: lamp = n.Has(DeviceFlags.Jammed) ? Red * Beat(time, 1.4f) : stuck ? Red : power ? Teal * 0.7f : off; if (broken) parts.Add(new Part(Leaf("torn", d.half), d.position, q)); else parts.Add(new Part(Leaf("door", d.half), panel, q, lamp)); break;
                case DeviceKind.Shutter: if (broken) parts.Add(new Part(Leaf("torn", d.half), d.position, q)); else parts.Add(new Part(Leaf("shutter", d.half), panel, q)); break;
                case DeviceKind.BlastDoor: parts.Add(new Part(Leaf("blast", d.half), panel, q, n.value > 0.98f ? Green : n.value > 0.01f ? Amber * Beat(time, 2) : Red)); break;
                case DeviceKind.Pane: parts.Add(new Part(Leaf("pane", d.half), d.position, q)); if (!broken) parts.Add(new Part("glass", d.position, q) { scale = new Vec3(Math.Max(d.half.x, d.half.z) * 2 - 0.06f, (d.half.y < 0.2f ? Math.Min(d.half.x, d.half.z) : d.half.y) * 2 - 0.06f, 1) }); if (broken) parts.Add(new Part(Leaf("shards", d.half), d.position, q)); break;
                case DeviceKind.VentCover: if (!broken) parts.Add(new Part("ventcover", d.position, face)); else parts.Add(new Part("ventcover", d.position + face * new Vec3(0.1f, 0, 0.55f) + Vec3.Down * (d.position.y - FloorOf(level, d) - 0.03f), face * Quat.AxisAngle(Vec3.Right, -1.57f))); break;
                case DeviceKind.Cabinet: if (!broken) parts.Add(new Part("cabinet", panel, face)); break;
                case DeviceKind.GrowthNode: if (n.value > 0.02f)
                    {   // it breathes, and faster when somebody stands before it; once it is dense, threads hang from it and reach out
                        float near = 9; foreach (Actor a in s.actors) if (a.InPlay && a.Survivor) near = Math.Min(near, Vec3.Distance(a.pose.head, d.position)); float awake = Mathx.Clamp01((3.5f - near) / 2), v = Mathx.Smooth(n.value), b = 1 + (0.02f + 0.03f * awake) * (float)Math.Sin(time * 2.1f + i) + 0.02f * awake * (float)Math.Sin(time * 5.3f + i);
                        if (n.value > 0.45f) for (int k = -1; k <= 1; k++) { float w = Math.Max(d.half.x, d.half.z), l = (n.value - 0.35f) * (0.8f + 0.25f * ((i + k + 9) % 3)), sway = (0.05f + 0.10f * awake) * (float)Math.Sin(time * (0.9f + 0.2f * k) + i * 2 + k); parts.Add(new Part("hangroot", d.position + q * new Vec3(k * w * 0.62f, d.half.y * 0.92f, (k == 0 ? -1 : 1) * 0.14f), q * Quat.FromYaw(k * 2) * Quat.AxisAngle(Vec3.Right, sway) * Quat.AxisAngle(Vec3.Forward, sway * 0.6f)) { scale = new Vec3(1, Math.Max(0.1f, l), 1) }); }
                        parts.Add(new Part(Leaf("membrane", d.half), d.position, q) { scale = new Vec3(0.35f + 0.65f * v, 0.35f + 0.65f * v, v * b) }); } break;
                case DeviceKind.Platform: parts.Add(new Part(Leaf("raft", d.half), panel + new Vec3((float)Math.Sin(time * 0.7f + i) * 0.01f, (float)Math.Sin(time * 1.1f + i * 2) * 0.012f, 0), Quat.FromYaw(0) * Quat.Euler((float)Math.Sin(time * 0.9f + i) * 0.012f, 0, (float)Math.Sin(time * 0.8f + i * 3) * 0.015f))); break;
                case DeviceKind.Lever: case DeviceKind.Breaker: parts.Add(new Part("lever", d.position, face * Quat.AxisAngle(Vec3.Right, Lever(n.value)))); break;
                case DeviceKind.Valve: parts.Add(new Part("valve", d.position, face * Quat.AxisAngle(Vec3.Forward, -n.value * ValveTurns * Mathx.Tau))); break;
                case DeviceKind.Crank: parts.Add(new Part("crank", d.position, face * Quat.AxisAngle(Vec3.Forward, -n.value * CrankTurns * Mathx.Tau))); break;
                case DeviceKind.Button: bool hot = Wanted(s, level, i, out _) || s.phase == MatchPhase.Lobby; parts.Add(new Part("button", d.position - face * Vec3.Forward * (n.value * 0.02f), face, (hot ? Red * Beat(time, 1.2f, 0.4f) : Red * 0.25f) * (d.half.x > 0.12f ? 1.5f : 1)) { scale = Vec3.One * Math.Max(1, d.half.x / 0.09f) }); break;
                case DeviceKind.HoldPad: parts.Add(new Part("holdpad", d.position, face, done ? Green : Vec3.Lerp(Wanted(s, level, i, out _) ? Cyan * Beat(time, 0.8f, 0.3f) : Cyan * 0.12f, White, n.value))); break;
                case DeviceKind.CardReader: parts.Add(new Part("reader", d.position, face, done ? Green : (d.accepts == ItemKind.KeycardTeal ? Teal : Amber) * (Wanted(s, level, i, out _) ? Beat(time, 1.2f) : 0.3f))); break;
                case DeviceKind.Socket: bool want = Wanted(s, level, i, out TaskNow t); parts.Add(new Part("socket", d.position, face, done || n.holds != ItemKind.None ? Green * 0.8f : want ? Tint(t, i, d) * Beat(time, 0.9f, 0.25f) : Cyan * 0.04f)); break;
            }
        }
        /// <summary>What hides somebody: a curtain gathers at the end it is drawn to, and hangs swaying for a while; everything else slides as it is.</summary>
        static void Front(DeviceDef d, DeviceNow n, Quat q, Vec3 panel, bool broken, float time, int i, List<Part> parts, float stir)
        {
            bool soft = d.look == "curtain" || d.look == "sheet" || d.look == "vines"; string leaf = Leaf(d.look, d.half); if (d.kind == DeviceKind.Cabinet) q = Quat.FromYaw(d.yaw);
            if (!soft) { if (!broken) parts.Add(new Part(leaf, panel, q)); return; }
            float v = Mathx.Clamp01(n.value), s = 1 - 0.82f * v, w = Math.Max(d.half.x, d.half.z); Vec3 way = d.travel.SqrLength > 0 ? d.travel.Normalized : Vec3.Zero; float sway = (0.006f + 0.10f * stir) * (float)Math.Sin(time * 2.6f + i);
            parts.Add(new Part(leaf, d.position + way * (w * (1 - s)), q * Quat.AxisAngle(Vec3.Right, sway)) { scale = new Vec3(s, 1, 1 + v) });
        }
        /// <summary>A synthesizer's sockets glow in the colour of what belongs in them.</summary>
        static Vec3 Tint(TaskNow t, int i, DeviceDef d) => d.accepts switch { ItemKind.SampleA => Rgb(0xFF6A4A), ItemKind.SampleB => Rgb(0x8CFF6A), ItemKind.SampleC => Rgb(0x6AB8FF), ItemKind.FuelCell => Teal, _ => Cyan };
        static float FloorOf(LevelDef l, DeviceDef d) => d.room >= 0 ? l.rooms[d.room].box.min.y : d.position.y - 0.4f;
        public const float ValveTurns = 3, CrankTurns = 6, LeverUp = -0.75f, LeverDown = 0.95f;
        /// <summary>How far a lever is tilted for a value of 0 (up) to 1 (down), in radians.</summary>
        public static float Lever(float v) => Mathx.Lerp(LeverUp + 0.55f, LeverDown + 0.55f, v);

        /// <summary>What shines on a thing to carry.</summary>
        public static Vec3 ItemLamp(Item it, float time) => it.kind switch
        {
            ItemKind.FuelCell => Teal * (0.25f + 0.75f * Math.Max(it.charge, (byte)60) / 255f), ItemKind.Decoy => it.active ? Amber * ((time * 2.2f) % 1 < 0.35f ? 2.2f : 0.1f) : Amber * 0.12f, ItemKind.Flare => it.active ? Rgb(0xFF5030) * (2.2f + 0.5f * (float)Math.Sin(time * 31) + 0.4f * (float)Math.Sin(time * 47)) : Vec3.Zero,
            ItemKind.MotionDetector => it.active ? Rgb(0x7DFFB0) : Rgb(0x7DFFB0) * 0.1f, ItemKind.Lockdown => it.active ? Red * Beat(time, 3) : Red * 0.2f, ItemKind.Distraction => it.active ? White * ((time * 6) % 1 < 0.5f ? 1.6f : 0) : Vec3.Zero, ItemKind.Baton => (it.mode & Match.ModeLive) != 0 ? Rgb(0x7DC8FF) * (1.6f + 0.6f * (float)Math.Sin(time * 53) * (float)Math.Sin(time * 37)) : Vec3.Lerp(Red, Green, it.charge / 100f) * 0.35f,
            ItemKind.Staff => SpellInfo.Of(it.mode).First * (0.5f + 1.6f * it.charge / 100f), ItemKind.FlareGun => it.charge > 0 ? Red * 0.9f : Red * 0.04f, ItemKind.BoltGun => it.charge > 1 ? Green * 0.8f : it.charge > 0 ? Amber * 0.8f : Red * Beat(time, 1.5f), ItemKind.Disperser => TintOf(Weapon.Loaded(it.charge)) * (0.08f + 0.2f * Weapon.Left(it.kind, it.charge)), ItemKind.Pulser => it.active ? Rgb(0xB8F4FF) * Beat(time, 0.8f, 0.05f) * 0.4f : Rgb(0xB8F4FF) * (0.12f + 0.4f * it.charge),
            ItemKind.CartDaze => TintOf(Ammo.Daze), ItemKind.CartSlow => TintOf(Ammo.Slow), ItemKind.CartClean => TintOf(Ammo.Clean), ItemKind.CartBlind => TintOf(Ammo.Blind), ItemKind.Cell => Teal, _ => Vec3.Zero
        };
        /// <summary>Where the head of a weapon is, or its mouth, in the thing itself. Rods stand up along y, whatever fires points along z.</summary>
        public static Vec3 Tip(ItemKind k) { Weapon w = Weapon.Of(k); float l = w?.length ?? 0.1f; return w != null && w.Fires && k != ItemKind.Staff ? new Vec3(0, 0.07f, l) : new Vec3(0, l * 0.92f, 0); }
        /// <summary>The colour of what is in a cartridge.</summary>
        public static Vec3 TintOf(Ammo a) => a switch { Ammo.Daze => Rgb(0xD070FF), Ammo.Slow => Rgb(0x58B0FF), Ammo.Clean => Rgb(0x58FFC0), Ammo.Blind => Rgb(0xFFD050), Ammo.Shell => Red, _ => Teal };
        /// <summary>How a thing lies in the hand: place and turn within the hand (fingers forward, back of the hand up).</summary>
        public static void InHand(ItemKind k, int hand, out Vec3 at, out Quat turn)
        {
            float g = hand == 0 ? -1 : 1; at = new Vec3(0, -0.035f, 0.02f); turn = Quat.AxisAngle(Vec3.Forward, g * 1.35f) * Quat.AxisAngle(Vec3.Right, 0.2f);      // a rod across the palm, its top at the thumb
            switch (k)
            {
                case ItemKind.FlareGun: case ItemKind.BoltGun: case ItemKind.Disperser: case ItemKind.Pulser: turn = Quat.AxisAngle(Vec3.Forward, g * 1.35f); break; case ItemKind.Pipe: case ItemKind.Axe: case ItemKind.Baton: case ItemKind.Staff: turn = Quat.AxisAngle(Vec3.Forward, g * 1.35f) * Quat.AxisAngle(Vec3.Right, 0.5f); break; case ItemKind.Bolts: case ItemKind.Shells: at = new Vec3(0, -0.03f, 0.07f); turn = Quat.AxisAngle(Vec3.Right, 1.4f); break;
                case ItemKind.KeycardAmber: case ItemKind.KeycardTeal: at = new Vec3(0, -0.02f, 0.075f); turn = Quat.Identity; break;
                case ItemKind.Note: at = new Vec3(0, -0.02f, 0.10f); turn = Quat.Identity; break; case ItemKind.Board: at = new Vec3(0, -0.035f, 0.09f); turn = Quat.Identity; break; case ItemKind.Gear: at = new Vec3(0, -0.05f, 0.05f); turn = Quat.Identity; break;
                case ItemKind.Design: at = new Vec3(0, -0.02f, 0.12f); turn = Quat.Identity; break; case ItemKind.Keepsake: at = new Vec3(0, -0.02f, 0.095f); turn = Quat.FromYaw(Mathx.Pi) * Quat.AxisAngle(Vec3.Right, -Mathx.Pi / 2); break;       // a picture is looked at from above
                case ItemKind.MatParts: at = new Vec3(0, -0.03f, 0.075f); turn = Quat.Identity; break; case ItemKind.MatMetal: at = new Vec3(0, -0.045f, 0.03f); turn = Quat.Identity; break; case ItemKind.Module: at = new Vec3(0, -0.065f, 0.05f); turn = Quat.Identity; break; case ItemKind.Specimen: at = new Vec3(0, -0.075f, 0.03f); break;
                case ItemKind.MatBio: case ItemKind.MatChem: case ItemKind.MatCells: at = new Vec3(0, -0.052f, 0.026f); break; case ItemKind.Charge: at = new Vec3(0, -0.06f, 0.025f) - turn * new Vec3(0, -0.10f, 0); break; case ItemKind.Flower: at -= turn * new Vec3(0, -0.10f, 0); break;
                case ItemKind.MotionDetector: at = new Vec3(0, 0.0f, 0.045f); turn = Quat.Identity; break; case ItemKind.Decoy: at = new Vec3(0, -0.055f, 0.03f); turn = Quat.Identity; break;
                case ItemKind.Box: at = new Vec3(0, -0.10f, 0.05f); turn = Quat.Identity; break; case ItemKind.Medkit: at = new Vec3(0, -0.10f, 0.02f); turn = Quat.FromYaw(Mathx.Pi / 2); break; case ItemKind.FuelCell: at = new Vec3(0, -0.19f, 0.02f); turn = Quat.FromYaw(Mathx.Pi / 2); break; case ItemKind.Lockdown: at = new Vec3(0, -0.06f, 0.03f); turn = Quat.AxisAngle(Vec3.Right, 1.57f); break; case ItemKind.Pump: at = new Vec3(0, -0.08f, 0.03f); turn = Quat.FromYaw(Mathx.Pi / 2); break;
            }
        }
    }

    /// <summary>Finds out which rooms can be seen, by looking through doorways and what lies behind them. What cannot be seen is not drawn.</summary>
    public sealed class Sight
    {
        readonly LevelDef level; readonly List<Portal>[] at; public readonly bool[] seen; readonly Func<int, float> shut; int last; Vec3 eye, right, up, ahead;
        /// <summary>A part of the picture, measured on a plane one metre ahead.</summary>
        struct Frame { public float x0, y0, x1, y1; }
        public Sight(LevelDef level, Func<int, float> shut)
        {
            this.level = level; this.shut = shut; seen = new bool[level.rooms.Count]; at = new List<Portal>[level.rooms.Count]; for (int i = 0; i < at.Length; i++) at[i] = new List<Portal>(); foreach (Portal p in level.portals) { if (p.a >= 0) at[p.a].Add(p); if (p.b >= 0) at[p.b].Add(p); }
        }
        public int Room => last;
        /// <summary>half: the widest angle from the middle of the picture to its corner, in radians, with a little to spare.</summary>
        public int Look(Vec3 from, Vec3 forward, float half)
        {
            Array.Clear(seen, 0, seen.Length); Room r = level.RoomAt(from); if (r != null) last = r.id; eye = from; ahead = forward.Normalized; right = Vec3.Cross(Math.Abs(ahead.y) > 0.95f ? Vec3.Forward : Vec3.Up, ahead).Normalized; up = Vec3.Cross(ahead, right);
            float t = (float)Math.Tan(Math.Min(half, 1.45f)); Walk(last, -1, new Frame { x0 = -t, y0 = -t, x1 = t, y1 = t }, 0); int n = 0; foreach (bool b in seen) if (b) n++; return n;
        }
        void Walk(int room, int from, Frame view, int depth)
        {
            seen[room] = true; if (depth > 9) return;
            foreach (Portal p in at[room])
            {
                int to = p.a == room ? p.b : p.a; if (to < 0 || to == from) continue; if (p.device >= 0 && !level.devices[p.device].seeThrough && level.devices[p.device].kind != DeviceKind.VentCover && level.devices[p.device].kind != DeviceKind.GrowthNode && shut != null && shut(p.device) > 0.985f) continue;
                Vec3 h = p.size * 0.5f, d = p.center - eye; Vec3 near = new Vec3(Math.Max(0, Math.Abs(d.x) - h.x), Math.Max(0, Math.Abs(d.y) - h.y), Math.Max(0, Math.Abs(d.z) - h.z)); if (near.SqrLength < 0.36f) { Walk(to, room, view, depth + 1); continue; }       // standing in the doorway
                if (Through(d, h, ref view, out Frame less)) Walk(to, room, less, depth + 1);
            }
        }
        /// <summary>What of the view is left behind an opening. The opening is a box, cut off where it reaches behind the eye.</summary>
        bool Through(Vec3 d, Vec3 h, ref Frame view, out Frame less)
        {
            const float Near = 0.05f, Spare = 0.02f; less = view; float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue; Span<Vec3> c = stackalloc Vec3[8]; for (int i = 0; i < 8; i++) { Vec3 q = d + new Vec3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z); c[i] = new Vec3(Vec3.Dot(q, right), Vec3.Dot(q, up), Vec3.Dot(q, ahead)); }
            void Take(Vec3 q) { float x = q.x / q.z, y = q.y / q.z; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            for (int i = 0; i < 8; i++) { if (c[i].z >= Near) Take(c[i]); for (int k = 1; k < 8; k <<= 1) { int j = i | k; if (j == i || c[i].z >= Near == c[j].z >= Near) continue; Take(Vec3.Lerp(c[i], c[j], (Near - c[i].z) / (c[j].z - c[i].z))); } }
            less.x0 = Math.Max(view.x0, x0 - Spare); less.x1 = Math.Min(view.x1, x1 + Spare); less.y0 = Math.Max(view.y0, y0 - Spare); less.y1 = Math.Min(view.y1, y1 + Spare); return less.x0 < less.x1 && less.y0 < less.y1;
        }
    }
}
