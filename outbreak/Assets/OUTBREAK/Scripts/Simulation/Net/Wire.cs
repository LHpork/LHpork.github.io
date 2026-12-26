using System;
using System.Text;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Reads or writes one packet. Every message describes itself once, with ref parameters, and that single description works in both
    /// directions, so what is sent and what is understood can never drift apart. Reading past the end sets Bad instead of throwing: packets come
    /// from the internet.
    /// </summary>
    public sealed class Wire
    {
        public byte[] data; public int pos, end; public bool writing; public bool Bad { get; private set; }

        public static Wire Writer(int capacity = 1400) => new Wire { data = new byte[capacity], end = capacity, writing = true };
        public static Wire Reader(byte[] data, int start, int length) => new Wire { data = data, pos = start, end = start + length };
        public static Wire Reader(byte[] data) => Reader(data, 0, data.Length);
        public void Reset() { pos = 0; Bad = false; if (writing) end = data.Length; }
        public void Open(byte[] d, int start, int length) { data = d; pos = start; end = start + length; writing = false; Bad = false; }
        public byte[] ToArray() { var a = new byte[pos]; Buffer.BlockCopy(data, 0, a, 0, pos); return a; }
        public int Left => end - pos;
        public void Fail() { Bad = true; }

        bool Room(int n)
        {
            if (Bad) return false;
            if (pos + n <= end) return true;
            if (writing) { Array.Resize(ref data, Math.Max(data.Length * 2, pos + n)); end = data.Length; return true; }
            Bad = true; return false;
        }

        public void Byte(ref byte v) { if (!Room(1)) { v = 0; return; } if (writing) data[pos++] = v; else v = data[pos++]; }
        public void Bool(ref bool v) { byte b = v ? (byte)1 : (byte)0; Byte(ref b); if (!writing) v = b != 0; }
        public void UShort(ref ushort v) { byte a = (byte)v, b = (byte)(v >> 8); Byte(ref a); Byte(ref b); if (!writing) v = (ushort)(a | b << 8); }
        public void Short(ref short v) { ushort u = (ushort)v; UShort(ref u); if (!writing) v = (short)u; }
        public void UInt(ref uint v) { ushort a = (ushort)v, b = (ushort)(v >> 16); UShort(ref a); UShort(ref b); if (!writing) v = a | (uint)b << 16; }
        public void Int(ref int v) { uint u = (uint)v; UInt(ref u); if (!writing) v = (int)u; }
        public void Long(ref long v) { uint a = (uint)v, b = (uint)(v >> 32); UInt(ref a); UInt(ref b); if (!writing) v = (long)((ulong)b << 32 | a); }
        public void Float(ref float v) { int i = BitConverter.SingleToInt32Bits(v); Int(ref i); if (!writing) { v = BitConverter.Int32BitsToSingle(i); if (float.IsNaN(v) || float.IsInfinity(v)) { v = 0; Bad = true; } } }

        /// <summary>A small whole number: -1..254.</summary>
        public void Small(ref int v) { byte b = (byte)(v + 1); Byte(ref b); if (!writing) v = b - 1; }
        /// <summary>Whole numbers of any size, small ones in one byte.</summary>
        public void Count(ref int v)
        {
            uint u = (uint)v; if (writing) { while (u >= 128) { byte b = (byte)(u | 128); Byte(ref b); u >>= 7; } byte l = (byte)u; Byte(ref l); return; }
            u = 0; for (int s = 0; s < 35; s += 7) { byte b = 0; Byte(ref b); u |= (uint)(b & 127) << s; if ((b & 128) == 0) { v = (int)u; return; } } Bad = true; v = 0;
        }
        /// <summary>A number between two limits in 8 bits.</summary>
        public void Unit(ref float v, float lo = 0, float hi = 1) { byte b = (byte)(Mathx.InverseLerp(lo, hi, v) * 255 + 0.5f); Byte(ref b); if (!writing) v = lo + (hi - lo) * b / 255f; }
        /// <summary>A number between two limits in 16 bits.</summary>
        public void Fine(ref float v, float lo, float hi) { ushort b = (ushort)(Mathx.InverseLerp(lo, hi, v) * 65535 + 0.5f); UShort(ref b); if (!writing) v = lo + (hi - lo) * b / 65535f; }
        /// <summary>Seconds up to about eleven minutes, to a hundredth.</summary>
        public void Time(ref float v) { ushort u = (ushort)Mathx.Clamp(v * 100 + 0.5f, 0, 65535); UShort(ref u); if (!writing) v = u * 0.01f; }
        /// <summary>A place in the level, to 4 mm.</summary>
        public void Place(ref Vec3 v) { Fine(ref v.x, -128, 128); Fine(ref v.y, -64, 64); Fine(ref v.z, -128, 128); }
        /// <summary>A place near another, to under a millimetre at arm's length.</summary>
        public void Offset(ref Vec3 v, float range) { Fine(ref v.x, -range, range); Fine(ref v.y, -range, range); Fine(ref v.z, -range, range); }
        public void Direction(ref Vec3 v, float range = 1) { Unit(ref v.x, -range, range); Unit(ref v.y, -range, range); Unit(ref v.z, -range, range); }

        /// <summary>A rotation in four bytes: the three smallest parts, ten bits each.</summary>
        public void Rotation(ref Quat q)
        {
            if (writing)
            {
                Quat n = q.Normalized; float[] c = { n.x, n.y, n.z, n.w }; int big = 0; for (int i = 1; i < 4; i++) if (Math.Abs(c[i]) > Math.Abs(c[big])) big = i;
                float s = c[big] < 0 ? -1 : 1; uint u = (uint)big; int shift = 2;
                for (int i = 0; i < 4; i++) if (i != big) { u |= (uint)Mathx.Clamp((int)((c[i] * s * 0.70710678f * 2 + 1) * 0.5f * 1023 + 0.5f), 0, 1023) << shift; shift += 10; }
                UInt(ref u);
            }
            else
            {
                uint u = 0; UInt(ref u); int big = (int)(u & 3), shift = 2; float a = 0, b = 0, c = 0, sum = 0;
                for (int i = 0, k = 0; i < 4; i++) if (i != big) { float v = ((u >> shift & 1023) / 1023f * 2 - 1) * 0.70710678f; shift += 10; sum += v * v; if (k == 0) a = v; else if (k == 1) b = v; else c = v; k++; }
                float w = Mathx.Sqrt(1 - sum);
                q = (big == 0 ? new Quat(w, a, b, c) : big == 1 ? new Quat(a, w, b, c) : big == 2 ? new Quat(a, b, w, c) : new Quat(a, b, c, w)).Normalized;
            }
        }

        public void Text(ref string s, int max = 48)
        {
            if (writing)
            {
                byte[] b = Encoding.UTF8.GetBytes(s ?? ""); int n = Math.Min(b.Length, max * 4); if (n > 0 && n < b.Length) while (n > 0 && (b[n] & 0xC0) == 0x80) n--;
                Count(ref n); if (Room(n)) { Buffer.BlockCopy(b, 0, data, pos, n); pos += n; }
            }
            else { int n = 0; Count(ref n); if (n < 0 || n > max * 4 || !Room(n)) { Bad = true; s = ""; return; } s = Encoding.UTF8.GetString(data, pos, n); pos += n; }
        }
        public void Blob(ref byte[] b, int max = 65536)
        {
            int n = b?.Length ?? 0; Count(ref n); if (n < 0 || n > max || !Room(n)) { Bad = true; b = new byte[0]; return; }
            if (writing) { if (n > 0) Buffer.BlockCopy(b, 0, data, pos, n); } else { b = new byte[n]; Buffer.BlockCopy(data, pos, b, 0, n); }
            pos += n;
        }
    }
}
