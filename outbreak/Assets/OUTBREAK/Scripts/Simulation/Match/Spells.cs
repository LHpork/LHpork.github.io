using System;

namespace Outbreak.Simulation
{
    /// <summary>What a staff can do.</summary>
    public enum Spell : byte { Missiles, Vortex, Hands, Chains, Barrier }

    /// <summary>The numbers of every spell, and the arithmetic that the host and every display share, so that all of them see the same thing fly.</summary>
    public sealed class SpellInfo
    {
        public Spell spell; public string name, line; /// <summary>What it takes out of the staff, how long the hand needs after it, how far it reaches.</summary>
        public int cost; public float rest, reach, radius, lasts; public uint first, second;
        public static readonly SpellInfo[] All =
        {
            new SpellInfo { spell = Spell.Missiles, name = "ARCANE MISSILES", line = "Three bolts that find their own way.", cost = 12, rest = 0.55f, reach = 24, first = 0x3C8CFF, second = 0xA8E4FF },
            new SpellInfo { spell = Spell.Vortex, name = "FIRE AND ICE", line = "A whirl that pulls them in, burns and freezes, and bursts.", cost = 38, rest = 1.1f, reach = 13, radius = 2.6f, lasts = 4.6f, first = 0xFF6A1E, second = 0x5CD2FF },
            new SpellInfo { spell = Spell.Hands, name = "SPECTRAL HANDS", line = "They come out of the floor and hold on.", cost = 28, rest = 1, reach = 13, radius = 1.9f, lasts = 5, first = 0x32FF8A, second = 0xC4FFD8 },
            new SpellInfo { spell = Spell.Chains, name = "CRIMSON CHAINS", line = "Lightning that jumps from one to the next.", cost = 22, rest = 0.9f, reach = 14, radius = 5.5f, first = 0xFF1E3C, second = 0xFFB0A0 },
            new SpellInfo { spell = Spell.Barrier, name = "SACRED BARRIER", line = "Nothing gets in, as long as it stands.", cost = 40, rest = 1.4f, reach = 0, radius = 2.1f, lasts = 7, first = 0xFFB62E, second = 0xFFF0B8 },
        };
        public const int Count = 5, Missiles = 3, Jumps = 3; public static SpellInfo Of(Spell s) => All[Mathx.Clamp((int)s, 0, Count - 1)]; public static SpellInfo Of(int s) => All[Mathx.Clamp(s, 0, Count - 1)];
        public Vec3 First => ThingShow.Rgb(first); public Vec3 Second => ThingShow.Rgb(second);

        /// <summary>Which spell, and how steeply it was cast, in one number for the way.</summary>
        public static int Pack(Spell s, float pitch) => (int)s * 4000 + 2000 + (int)Math.Round(Mathx.Clamp(pitch, -1.57f, 1.57f) * 1000);
        public static Spell Unpack(int v, out float pitch) { int s = Mathx.Clamp(v / 4000, 0, Count - 1); pitch = (v - s * 4000 - 2000) / 1000f; return (Spell)s; }
        public static Vec3 Way(float yaw, float pitch) => new Vec3((float)(Math.Sin(yaw) * Math.Cos(pitch)), (float)Math.Sin(pitch), (float)(Math.Cos(yaw) * Math.Cos(pitch)));

        /// <summary>How long bolt i is under way: they do not all arrive at once.</summary>
        public static float Flight(Vec3 from, Vec3 to, int i) => 0.16f + Vec3.Distance(from, to) / 17f + i * 0.07f;
        /// <summary>Where it is after a part u of its way: out to its own side first, then in a bow to the aim.</summary>
        public static Vec3 Bow(Vec3 from, Vec3 dir, Vec3 to, int i, float u)
        {
            Vec3 side = Vec3.Cross(Math.Abs(dir.y) > 0.9f ? Vec3.Forward : Vec3.Up, dir).Normalized, up = Vec3.Cross(dir, side); float a = i * Mathx.Tau / Missiles + 1.57f, far = Vec3.Distance(from, to), wide = Math.Min(0.55f, far * 0.14f);
            Vec3 mid = from + dir * (far * 0.4f) + (side * (float)Math.Cos(a) + up * (float)Math.Sin(a)) * wide * 2; float v = 1 - u; return from * (v * v) + mid * (2 * u * v) + to * (u * u);
        }
    }
}
