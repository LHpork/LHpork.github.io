using System;

namespace Outbreak.Simulation
{
    /// <summary>A rotation. Same convention as Unity's Quaternion.</summary>
    [Serializable]
    public struct Quat : IEquatable<Quat>
    {
        public float x, y, z, w;

        public Quat(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }

        public static readonly Quat Identity = new Quat(0, 0, 0, 1);

        /// <summary>Itself, or no turn at all if it is not a turn (a controller that has not been seen yet reports zeros).</summary>
        public Quat Safe() => IsFinite && x * x + y * y + z * z + w * w > 0.5f ? this : Identity;
        public Quat Inverse => new Quat(-x, -y, -z, w);
        public Quat Normalized
        {
            get
            {
                float l = (float)Math.Sqrt(x * x + y * y + z * z + w * w);
                return l > 1e-8f ? new Quat(x / l, y / l, z / l, w / l) : Identity;
            }
        }
        public bool IsFinite => !(float.IsNaN(x + y + z + w) || float.IsInfinity(x + y + z + w));

        public Vec3 Forward => this * Vec3.Forward;
        public Vec3 Up => this * Vec3.Up;
        public Vec3 Right => this * Vec3.Right;
        /// <summary>Compass heading in radians. Falls back to the up vector when looking straight up or down.</summary>
        public float Yaw
        {
            get
            {
                Vec3 f = Forward;
                if (f.x * f.x + f.z * f.z < 1e-4f) { Vec3 u = Up; f = f.y > 0 ? -u : u; }
                return (float)Math.Atan2(f.x, f.z);
            }
        }

        public static Quat AxisAngle(Vec3 axis, float radians)
        {
            Vec3 a = axis.Normalized; float h = radians * 0.5f, s = (float)Math.Sin(h);
            return new Quat(a.x * s, a.y * s, a.z * s, (float)Math.Cos(h));
        }
        public static Quat FromYaw(float radians) => new Quat(0, (float)Math.Sin(radians * 0.5f), 0, (float)Math.Cos(radians * 0.5f));
        /// <summary>Pitch about x, yaw about y, roll about z in radians, applied in Unity's order (z, x, y).</summary>
        public static Quat Euler(float pitch, float yaw, float roll) => FromYaw(yaw) * AxisAngle(Vec3.Right, pitch) * AxisAngle(Vec3.Forward, roll);

        public static Quat Look(Vec3 forward, Vec3 up)
        {
            Vec3 f = forward.Normalized; if (f == Vec3.Zero) return Identity;
            Vec3 r = Vec3.Cross(up, f);
            if (r.SqrLength < 1e-8f) r = Vec3.Cross(Math.Abs(f.y) > 0.9f ? Vec3.Forward : Vec3.Up, f);
            r = r.Normalized; Vec3 u = Vec3.Cross(f, r);
            float m00 = r.x, m10 = r.y, m20 = r.z, m01 = u.x, m11 = u.y, m21 = u.z, m02 = f.x, m12 = f.y, m22 = f.z, t = m00 + m11 + m22;
            Quat q;
            if (t > 0) { float s = (float)Math.Sqrt(t + 1) * 2; q = new Quat((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, 0.25f * s); }
            else if (m00 > m11 && m00 > m22) { float s = (float)Math.Sqrt(1 + m00 - m11 - m22) * 2; q = new Quat(0.25f * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            else if (m11 > m22) { float s = (float)Math.Sqrt(1 + m11 - m00 - m22) * 2; q = new Quat((m01 + m10) / s, 0.25f * s, (m12 + m21) / s, (m02 - m20) / s); }
            else { float s = (float)Math.Sqrt(1 + m22 - m00 - m11) * 2; q = new Quat((m02 + m20) / s, (m12 + m21) / s, 0.25f * s, (m10 - m01) / s); }
            return q.Normalized;
        }

        public static Quat operator *(Quat a, Quat b) => new Quat(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
            a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);

        public static Vec3 operator *(Quat q, Vec3 v)
        {
            float tx = 2 * (q.y * v.z - q.z * v.y), ty = 2 * (q.z * v.x - q.x * v.z), tz = 2 * (q.x * v.y - q.y * v.x);
            return new Vec3(v.x + q.w * tx + (q.y * tz - q.z * ty), v.y + q.w * ty + (q.z * tx - q.x * tz), v.z + q.w * tz + (q.x * ty - q.y * tx));
        }

        public static float Dot(Quat a, Quat b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        /// <summary>Angle between two rotations in radians.</summary>
        public static float Angle(Quat a, Quat b) => 2 * (float)Math.Acos(Math.Min(1, Math.Abs(Dot(a, b))));

        public static Quat Slerp(Quat a, Quat b, float t)
        {
            float d = Dot(a, b);
            if (d < 0) { b = new Quat(-b.x, -b.y, -b.z, -b.w); d = -d; }
            float ka = 1 - t, kb = t;
            if (d < 0.9995f)
            {
                float th = (float)Math.Acos(d), s = (float)Math.Sin(th);
                ka = (float)Math.Sin((1 - t) * th) / s; kb = (float)Math.Sin(t * th) / s;
            }
            return new Quat(a.x * ka + b.x * kb, a.y * ka + b.y * kb, a.z * ka + b.z * kb, a.w * ka + b.w * kb).Normalized;
        }

        public bool Equals(Quat o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object o) => o is Quat q && Equals(q);
        public override int GetHashCode() => ((x.GetHashCode() * 397 ^ y.GetHashCode()) * 397 ^ z.GetHashCode()) * 397 ^ w.GetHashCode();
        public override string ToString() => string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:0.###}, {1:0.###}, {2:0.###}, {3:0.###})", x, y, z, w);
    }
}
