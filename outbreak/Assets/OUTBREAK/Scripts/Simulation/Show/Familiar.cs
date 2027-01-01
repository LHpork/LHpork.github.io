using System;

namespace Outbreak.Simulation
{
    /// <summary>What magic calls. They are bodies like any other (Tools/Art/beasts.py), and come after the kinds of Creature in every list of bodies.</summary>
    public enum Wild : byte { Horse = 7, Stag, Wolf, Shade, Phoenix, Raven }
    /// <summary>How the skin of such a body burns or shines: the number that the shader gets.</summary>
    public enum Hide : byte { Plain = 19, Ember = 20, Frost, Silver, Rag, Fire, Storm }

    /// <summary>
    /// An animal at one moment. Nothing is remembered from one frame to the next: where it is, where it goes and the time say how every bone stands.
    /// The four-legged ones move as animators made it (Moves), mixed from running, walking, leaping and standing; on top of that they breathe, pant, and turn their ears and tails.
    /// </summary>
    public sealed class Familiar
    {
        public static readonly string[] Names = { "horse", "stag", "wolf", "shade", "phoenix", "raven" }; public const int First = 7;
        public Wild kind; public Hide hide; public Bone[] bones; public readonly Vec3[] place = new Vec3[BodyShot.Most]; public readonly Quat[] turn = new Quat[BodyShot.Most]; readonly Quat[] local = new Quat[BodyShot.Most];
        public float size = 1, solid = 1; public Vec3 at, tint = Vec3.One, glow; public uint seed; Quat body; Vec3 root; /// <summary>How much the chest is filled with breath.</summary>
        public float breath; Vec3 sway; float mixed;
        const float Deg = Mathx.Pi / 180;

        public void Begin(Wild kind, Bone[] bones, float size, uint seed) { this.kind = kind; this.bones = bones; this.size = size; this.seed = seed; hide = Hide.Plain; solid = 1; tint = Vec3.One; glow = Vec3.Zero; breath = 0; mixed = 0; sway = Vec3.Zero; for (int i = 0; i < local.Length; i++) local[i] = Quat.Identity; }
        public int Index(string n) { for (int i = 0; i < bones.Length; i++) if (bones[i].name == n) return i; return 0; }
        public Vec3 Of(string n) => place[Index(n)]; /// <summary>A place on the resting body, as it is now with this bone.</summary>
        public Vec3 On(string n, Vec3 rest) { int i = Index(n); return place[i] + turn[i] * ((rest - bones[i].rest) * size); }
        void Bend(string n, float pitch, float yaw = 0, float roll = 0) => local[Index(n)] = Quat.Euler(pitch * Deg, yaw * Deg, roll * Deg);
        void Solve() { for (int i = 0; i < bones.Length && i < place.Length; i++) { int p = bones[i].parent; if (p < 0) { turn[i] = body * local[i]; place[i] = root + body * (bones[i].rest * size); } else { turn[i] = turn[p] * local[i]; place[i] = place[p] + turn[p] * ((bones[i].rest - bones[p].rest) * size); } } at = place[0]; }

        void More(string n, float pitch, float yaw = 0, float roll = 0) { int i = Index(n); if (i > 0) local[i] = (local[i] * Quat.Euler(pitch * Deg, yaw * Deg, roll * Deg)).Normalized; }

        Moves Can => bones[0].moves;
        /// <summary>How far a body of size 1 comes with one round of its legs at a gallop, and at a walk.</summary>
        public float Stride => Can?["gallop"]?.far ?? 3.15f; public float Step => Can?["walk"]?.far ?? 1;
        /// <summary>How long it takes, in seconds. 0: it cannot do that.</summary>
        public float Takes(string what) => Can?[what]?.seconds ?? 0;
        /// <summary>Mixes a movement in. t: how far through it (1 is once); much: its share. Then it has to Stand.</summary>
        public void Act(string what, float t, float much) { Moves.Clip c = Can?[what]; if (c == null || much <= 0.001f) return; if (mixed <= 0) Array.Clear(local, 0, local.Length); Moves.Add(c, t, much, local, Math.Min(bones.Length, local.Length), ref sway); mixed += much; }
        /// <summary>Puts it on the floor as it was mixed, and lets it live. time: seconds; effort: 0 at rest to 1 when it has run hard; bow: how far it leans into a curve, in degrees.</summary>
        public void Stand(Vec3 floor, Vec3 way, float time, float effort, float bow = 0)
        {
            way = way.Flat; way = way.SqrLength > 1e-6f ? way.Normalized : Vec3.Forward; for (int i = 0; i < bones.Length; i++) local[i] = local[i].Normalized; body = Quat.FromYaw((float)Math.Atan2(way.x, way.z)) * Quat.Euler(0, 0, -bow * 0.45f * Deg); root = floor + body * (sway * (size / Math.Max(mixed, 0.001f)));
            float q = seed % 89 * 0.17f, calm = 1 - effort, rate = Mathx.Lerp(0.34f, 2.1f, effort), air = S(time * rate + q); breath = (0.5f + 0.5f * air) * Mathx.Lerp(0.045f, 0.03f, effort); More("chest", 0.7f * air * (0.4f + calm)); More("neck", -0.9f * air * (0.4f + calm), bow * 0.3f); More("crest", 0, bow * 0.22f); More("head", 0, bow * 0.2f);
            // a wolf pants through its open mouth, the others chew a little or snort
            More("jaw", kind == Wild.Wolf ? 7 + 9 * effort + (2 + 4 * effort) * S(time * Mathx.Lerp(1.1f, 3.3f, effort) + q) : 1.5f + 2.5f * effort + calm * 2.5f * Math.Max(0, S(time * 1.3f + q)) * Math.Max(0, S(time * 0.13f + q)));
            for (int s = -1; s <= 1; s += 2) { string n = s < 0 ? "L" : "R"; float flick = Twitch(time * 0.43f + q + s * 3.3f); More("ear" + n, -20 * effort - 16 * flick, s * (10 * effort + calm * (9 * S(time * 0.11f + q + s * 0.2f) + 26 * flick))); }
            float whisk = Twitch(time * 0.31f + q * 2); int tails = kind == Wild.Stag ? 2 : 3; for (int i = 1; i <= tails; i++) More("tail" + i, 0, calm * (7 * S(time * 0.24f - 0.13f * i + q) + 15 * whisk * S(time * 1.7f - 0.16f * i)) + effort * 5 * S(time * 1.3f - 0.14f * i + q)); if (kind == Wild.Stag) { More("neck", -11 * effort); More("crest", -7 * effort); More("head", 13 * effort); } Solve(); mixed = 0; sway = Vec3.Zero;
            float low = Lowest() - floor.y; if (low < 0) { for (int i = 0; i < bones.Length; i++) place[i].y -= low; at = place[0]; }      // between two movements a leg can come out too long
        }
        static readonly string[] Feet = { "toeL", "toeR", "heelL", "heelR" };
        /// <summary>How high the lowest hoof or paw is.</summary>
        float Lowest() { float low = float.MaxValue; foreach (string n in Feet) { int i = Index(n); float y = bones[i].rest.y; Vec3 p = place[i]; low = Math.Min(low, Math.Min((p + turn[i] * (new Vec3(0, -y, 0.055f) * size)).y, (p + turn[i] * (new Vec3(0, -y, -0.005f) * size)).y)); } return low; }
        /// <summary>Most of the time nothing, and now and then a short, quick move.</summary>
        static float Twitch(float t) { int i = (int)Math.Floor(t); float f = t - i, w = ((uint)(i * 7919 + 101) * 2654435761u >> 8 & 1023) / 1023f * 0.8f, d = (f - w) / 0.11f; return d > 0 && d < 1 ? Mathx.Sin(d * Mathx.Pi) : 0; }

        static float S(float turns) => Mathx.Sin(turns * Mathx.Pi * 2);
        // a body that came without movements gallops by these
        /// <summary>A value that comes round again, through eight values a turn.</summary>
        static float Round(float[] k, float t) { t = (t - (float)Math.Floor(t)) * 8; int i = (int)t & 7; float f = t - (int)t, a = k[(i + 7) & 7], b = k[i], c = k[(i + 1) & 7], d = k[(i + 2) & 7]; return b + 0.5f * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a))); }
        // degrees ahead, from the moment a foot comes down (it stays down for the first quarter)
        static readonly float[] Swing = { 29, 0, -29, -34, -8, 24, 44, 47 }, Elbow = { 0, 0, 0, 16, 40, 42, 26, 5 }, Knee = { 0, 1, -2, -45, -92, -88, -50, -8 }, Toe = { 4, 22, -12, -46, -50, -30, -6, 2 };
        static readonly float[] Thigh = { 30, 6, -22, -30, -6, 24, 42, 40 }, Stifle = { -4, -8, 6, -16, -46, -42, -18, -4 }, Hock = { 0, -3, -8, 26, 58, 48, 18, 2 }, Heel = { 4, 20, -14, -46, -46, -22, 0, 5 };
        /// <summary>It gallops. floor: where it is, on the floor; way: where it goes; round: how often its legs have come round; supple: how much its back bends; bow: how far it leans into a curve, in degrees.</summary>
        public void Gallop(Vec3 floor, Vec3 way, float round, float supple, float bow = 0, float time = 0)
        {
            if (Can?["gallop"] != null) { Act("gallop", round + seed * 0.13f, 1); Stand(floor, way, time, 1, bow); return; }
            way = way.Flat.Normalized; float t = round - (float)Math.Floor(round), rock = S(t - 0.06f), back = S(t + 0.20f); body = Quat.FromYaw((float)Math.Atan2(way.x, way.z)) * Quat.Euler((3.2f + 2.2f * supple) * rock * Deg, 0, -bow * 0.45f * Deg); root = floor;
            Bend("pelvis", -5 * supple * back); Bend("spine", 7.5f * supple * back, bow * 0.10f); Bend("chest", 5.5f * supple * back, bow * 0.14f); float nod = S(t - 0.16f); Bend("neck", 7 - 4.5f * nod - 5 * supple * back, bow * 0.25f); Bend("crest", 5 - 3 * nod - 3 * supple * rock, bow * 0.2f); Bend("head", -10 + 6 * nod - 2 * rock, bow * 0.2f); Bend("jaw", kind == Wild.Wolf ? 9 + 4 * S(t * 2) : 3 + 2 * nod);
            for (int s = 0; s < 2; s++)
            {
                string n = s == 0 ? "L" : "R"; float f = t - (s == 0 ? 0.42f : 0.55f), h = t - (s == 0 ? 0 : 0.11f), w = Round(Swing, f), e = Round(Elbow, f), out_ = (s == 0 ? -1 : 1);
                Bend("scap" + n, -w * 0.26f); Bend("arm" + n, -w * 0.22f + e * 0.35f); Bend("fore" + n, -w * 0.52f - e * 1.1f); Bend("mid" + n, -Round(Knee, f)); Bend("toe" + n, -Round(Toe, f));
                Bend("thigh" + n, -Round(Thigh, h) * 0.92f, 0, 0); Bend("shin" + n, -Round(Stifle, h)); Bend("hock" + n, -Round(Hock, h)); Bend("heel" + n, -Round(Heel, h)); Bend("ear" + n, -34 - 6 * nod, out_ * 14);
            }
            int tails = kind == Wild.Stag ? 2 : 3; for (int i = 1; i <= tails; i++) Bend("tail" + i, (kind == Wild.Stag ? 24 : kind == Wild.Wolf ? 15 : 34 - 14 * i) + 9 * S(t - 0.13f * i), 5 * S(round * 0.37f - 0.1f * i)); Solve();
            float low = Lowest();
            float air = t > 0.80f ? Mathx.Sin((t - 0.80f) / 0.20f * Mathx.Pi) * 0.075f * size : 0; Vec3 up = Vec3.Up * (floor.y + air - low); for (int i = 0; i < bones.Length; i++) place[i] += up; at = place[0];
        }

        /// <summary>It flies. beat: rounds of its wings; much: how far they go; pitch: how far it stands up in the air, in degrees; gaze: the head stays level whatever the body does.</summary>
        public void Fly(Vec3 at, Vec3 way, float beat, float much, float pitch, float roll, float sway)
        {
            way = way.Normalized; float yaw = (float)Math.Atan2(way.x, way.z), up = (float)Math.Asin(Mathx.Clamp(way.y, -1, 1)); float b = S(beat), lift = -S(beat + 0.25f) * 0.035f * much; body = Quat.Euler(-up - pitch * Deg, yaw, roll * Deg); root = at + Vec3.Up * (lift * size);
            if (Can?["fly"] != null)
            {   // it beats its wings, and rests on them now and then; in a curve it leans
                float rest = Mathx.SmoothStep(0.35f, 0.85f, S(sway * 0.23f + seed * 0.31f)) * 0.8f, glide = Mathx.Clamp01(1 - much * (1 - rest)), bank = glide * Mathx.Clamp01(Math.Abs(roll) / 40), q = sway * 1.8f; Act("fly", beat, 1 - glide); Act("glide", q / Takes("glide"), glide - bank); Act("bank", q / Takes("bank"), bank); for (int i = 0; i < bones.Length; i++) local[i] = local[i].Normalized; root += body * (this.sway * (size / Math.Max(mixed, 0.001f))); mixed = 0; this.sway = Vec3.Zero;
                More("neck", pitch * 0.30f); More("crest", pitch * 0.34f); More("head", pitch * 0.36f + 5 * Twitch(sway * 0.7f + seed), 14 * S(sway * 0.31f) + 10 * Twitch(sway * 0.9f + seed * 0.7f)); More("tail1", -pitch * 0.22f, 4 * S(sway)); More("tail2", -pitch * 0.16f, 5 * S(sway - 0.14f), roll * 0.3f); More("tail3", 0, 6 * S(sway - 0.28f)); Solve(); return;
            }
            Bend("neck", pitch * 0.30f + 3 * b); Bend("crest", pitch * 0.34f - 2 * b); Bend("head", pitch * 0.36f - 2 * b, 6 * S(sway * 0.31f));
            float late = S(beat - 0.10f), last = S(beat - 0.19f), fold = Math.Max(0, S(beat + 0.22f)) * much;      // on the way up the wings are half closed
            for (int s = -1; s <= 1; s += 2) { string n = s < 0 ? "L" : "R"; Bend("arm" + n, -4 * late * much, s * (20 * fold - 4), s * (12 + 42 * b * much)); Bend("fore" + n, 0, -s * 40 * fold, s * (4 + 17 * late * much - 8 * fold)); Bend("hand" + n, 3 * last, s * 46 * fold, s * (-3 + 24 * last * much - 12 * fold)); Bend("tip" + n, 0, s * 5 * fold, s * 15 * S(beat - 0.27f) * much); }
            Bend("tail1", -pitch * 0.22f + 6 * late, 5 * S(sway)); Bend("tail2", -pitch * 0.16f + 9 * S(beat - 0.3f) * 0.6f, 9 * S(sway - 0.14f)); Bend("tail3", 11 * S(beat - 0.45f) * 0.6f, 13 * S(sway - 0.28f)); Solve();
        }

        /// <summary>It hangs in the air and reaches for somebody. drift: which way it is carried; its rags stay behind.</summary>
        public void Hang(Vec3 head, Vec3 way, Vec3 drift, float t, float wants)
        {
            float q = seed % 97 * 0.13f, yaw = (float)Math.Atan2(way.x, way.z), breath = S(t * 0.31f + q); body = Quat.FromYaw(yaw) * Quat.Euler((9 + 3 * breath) * Deg, 0, 4 * S(t * 0.17f + q) * Deg); root = head - body * (new Vec3(0, 1.60f, 0) * size); Vec3 d = Quat.FromYaw(-yaw) * drift; float back = Mathx.Clamp(-d.z * 16, -22, 30), aside = Mathx.Clamp(d.x * 16, -26, 26);
            Bend("head", 12 + 5 * S(t * 0.23f + q), 7 * S(t * 0.19f + q * 2), 9 * S(t * 0.13f + q)); Bend("hem", 7 + back * 0.25f + 2 * breath, 0, -aside * 0.25f); Bend("low", 6 + back * 0.25f, 0, -aside * 0.25f);
            for (int k = 0; k < 4; k++) for (int i = 1; i <= 3; i++) { float w = t * 0.47f - i * 0.16f + k * 0.31f + q, a = (5 + 5 * i) * S(w) + 2.5f * i * S(w * 2.3f), b = (4 + 5 * i) * S(w * 0.83f + 0.4f); Bend("rag" + "FBLR"[k] + i, back * 0.38f + 4 + a, 0, -aside * 0.38f + b); }
            for (int s = -1; s <= 1; s += 2)
            {
                string n = s < 0 ? "L" : "R"; float r = wants * (0.86f + 0.14f * S(t * 0.4f + q + s * 0.2f)), low = 62 - 34 * r; local[Index("arm" + n)] = Quat.FromYaw(-s * (30 + 34 * r) * Deg) * Quat.AxisAngle(Vec3.Forward, -s * low * Deg); local[Index("fore" + n)] = Quat.AxisAngle(Vec3.Forward, s * (18 + 20 * r + 4 * breath) * Deg) * Quat.FromYaw(-s * (22 + 6 * r) * Deg); local[Index("hand" + n)] = Quat.AxisAngle(Vec3.Forward, s * (10 * r - 24 * (1 - r) + 7 * S(t * 0.52f + q + s * 0.3f)) * Deg);
                for (int f = 0; f < 4; f++) { string m = f == 0 ? "thumb" : f == 1 ? "index" : f == 2 ? "mid" : "ring"; float c = (16 + 15 * S(t * 0.58f - f * 0.09f + q)) * (f == 0 ? 0.7f : 1); local[Index(m + "1" + n)] = Quat.AxisAngle(Vec3.Forward, -s * (c - 16) * Deg); local[Index(m + "2" + n)] = Quat.AxisAngle(Vec3.Forward, -s * (c * 1.3f + 8) * Deg); }
            }
            Solve();
        }
    }
}
