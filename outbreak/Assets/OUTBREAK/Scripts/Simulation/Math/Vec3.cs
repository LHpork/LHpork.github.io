using System;

namespace Outbreak.Simulation
{
    /// <summary>Three floats. Same axes as Unity: x right, y up, z forward, left-handed.</summary>
    [Serializable]
    public struct Vec3 : IEquatable<Vec3>
    {
        public float x, y, z;

        public Vec3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static readonly Vec3 One = new Vec3(1, 1, 1);
        public static readonly Vec3 Up = new Vec3(0, 1, 0);
        public static readonly Vec3 Down = new Vec3(0, -1, 0);
        public static readonly Vec3 Right = new Vec3(1, 0, 0);
        public static readonly Vec3 Forward = new Vec3(0, 0, 1);

        public float SqrLength => x * x + y * y + z * z;
        public float Length => (float)Math.Sqrt(x * x + y * y + z * z);
        /// <summary>Length over the ground, ignoring height.</summary>
        public float FlatLength => (float)Math.Sqrt(x * x + z * z);
        public Vec3 Flat => new Vec3(x, 0, z);
        public bool IsFinite => !(float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z));

        public Vec3 Normalized
        {
            get { float l = Length; return l > 1e-8f ? new Vec3(x / l, y / l, z / l) : Zero; }
        }

        public Vec3 ClampLength(float max)
        {
            float s = SqrLength;
            if (s <= max * max) return this;
            float k = max / (float)Math.Sqrt(s);
            return new Vec3(x * k, y * k, z * k);
        }

        /// <summary>Each part with its own: for colours and light.</summary>
        public Vec3 Times(Vec3 o) => new Vec3(x * o.x, y * o.y, z * o.z);

        public Vec3 WithY(float ny) => new Vec3(x, ny, z);

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vec3 operator -(Vec3 a) => new Vec3(-a.x, -a.y, -a.z);
        public static Vec3 operator *(Vec3 a, float k) => new Vec3(a.x * k, a.y * k, a.z * k);
        public static Vec3 operator *(float k, Vec3 a) => new Vec3(a.x * k, a.y * k, a.z * k);
        /// <summary>Component by component.</summary>
        public Vec3 Mul(Vec3 b) => new Vec3(x * b.x, y * b.y, z * b.z);
        public static Vec3 operator /(Vec3 a, float k) => new Vec3(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vec3 a, Vec3 b) => a.x == b.x && a.y == b.y && a.z == b.z;
        public static bool operator !=(Vec3 a, Vec3 b) => !(a == b);

        public static float Dot(Vec3 a, Vec3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vec3 Cross(Vec3 a, Vec3 b) => new Vec3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vec3 a, Vec3 b) => (a - b).Length;
        public static float SqrDistance(Vec3 a, Vec3 b) => (a - b).SqrLength;
        public static float FlatDistance(Vec3 a, Vec3 b) => (a - b).FlatLength;
        public static Vec3 Lerp(Vec3 a, Vec3 b, float t) => new Vec3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        public static Vec3 Min(Vec3 a, Vec3 b) => new Vec3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
        public static Vec3 Max(Vec3 a, Vec3 b) => new Vec3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
        /// <summary>What is left of v once the part along the unit vector n has been taken out.</summary>
        public static Vec3 Reject(Vec3 v, Vec3 n) => v - n * Dot(v, n);
        public static Vec3 MoveTowards(Vec3 a, Vec3 b, float step)
        {
            Vec3 d = b - a; float l = d.Length;
            return l <= step || l < 1e-7f ? b : a + d * (step / l);
        }
        /// <summary>A flat unit vector for a compass heading in radians (0 = forward, positive = to the right).</summary>
        public static Vec3 FromYaw(float yaw) => new Vec3((float)Math.Sin(yaw), 0, (float)Math.Cos(yaw));

        public bool Equals(Vec3 o) => this == o;
        public override bool Equals(object o) => o is Vec3 v && this == v;
        public override int GetHashCode() => (x.GetHashCode() * 397 ^ y.GetHashCode()) * 397 ^ z.GetHashCode();
        public override string ToString() => string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###}, {2:0.###})", x, y, z);
    }
}
