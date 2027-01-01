using System;
using System.Collections.Generic;
using System.Text;

namespace Outbreak.Simulation
{
    /// <summary>A mesh as the art tools write it (Tools/Art/kit.py): 36 bytes a point, ready for the graphics card.</summary>
    public sealed class ModelFile
    {
        public const int Stride = 36;
        public int points, corners; public bool wide, lit; public byte[] vertices = new byte[0], indices = new byte[0]; public Vec3 min, max;
        public static ModelFile Read(byte[] b)
        {
            if (b == null || b.Length < 40 || BitConverter.ToUInt32(b, 0) != 0x314D424F) throw new FormatException("not an OBM1 mesh");
            var m = new ModelFile(); int f = BitConverter.ToUInt16(b, 6); m.wide = (f & 1) != 0; m.lit = (f & 2) != 0; m.points = BitConverter.ToInt32(b, 8); m.corners = BitConverter.ToInt32(b, 12); m.min = At(b, 16); m.max = At(b, 28);
            int v = m.points * Stride, i = m.corners * (m.wide ? 4 : 2); if (m.points < 0 || m.corners < 0 || 40L + v + i > b.Length) throw new FormatException("a mesh that ends too soon");
            m.vertices = new byte[v]; Buffer.BlockCopy(b, 40, m.vertices, 0, v); m.indices = new byte[i]; Buffer.BlockCopy(b, 40 + v, m.indices, 0, i); return m;
        }
        internal static Vec3 At(byte[] b, int o) => new Vec3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8));
    }

    public struct Bone { public string name; public int parent; public Vec3 rest; /// <summary>What the whole body can do: on its first bone only, and only for bodies that come with movements.</summary>
        public Moves moves; }

    /// <summary>A body as the art tools write it (Tools/Art/figure.py): 32 bytes a point, and the bones they hang on.</summary>
    public sealed class FigureFile
    {
        public const int Stride = 32;
        /// <summary>The first corners of the index list are forearms and hands: all that one sees of oneself.</summary>
        public int points, corners, armCorners; public byte[] vertices = new byte[0], indices = new byte[0]; public Vec3 min, max; public Bone[] bones = new Bone[0];
        public static FigureFile Read(byte[] b)
        {
            if (b == null || b.Length < 44 || BitConverter.ToUInt32(b, 0) != 0x3146424F) throw new FormatException("not an OBF1 figure");
            var m = new FigureFile { points = BitConverter.ToInt32(b, 4), corners = BitConverter.ToInt32(b, 8), armCorners = BitConverter.ToInt32(b, 16), min = ModelFile.At(b, 20), max = ModelFile.At(b, 32) };
            int n = BitConverter.ToInt32(b, 12), v = m.points * Stride, i = m.corners * 2; if (n < 1 || n > 64 || m.points < 0 || m.corners < 0 || 44L + v + i + n * 32 > b.Length) throw new FormatException("a figure that ends too soon");
            m.vertices = new byte[v]; Buffer.BlockCopy(b, 44, m.vertices, 0, v); m.indices = new byte[i]; Buffer.BlockCopy(b, 44 + v, m.indices, 0, i); m.bones = new Bone[n];
            for (int k = 0; k < n; k++) { int o = 44 + v + i + k * 32, l = 0; while (l < 16 && b[o + l] != 0) l++; m.bones[k] = new Bone { name = Encoding.ASCII.GetString(b, o, l), parent = BitConverter.ToInt32(b, o + 16), rest = ModelFile.At(b, o + 20) }; if (m.bones[k].parent >= k) throw new FormatException("a bone before its parent"); }
            m.bones[0].moves = Moves.Read(b, 44 + v + i + n * 32, n); return m;
        }
    }

    /// <summary>Light for things that move: six colours at every point of a grid in each room, for both states of the mains (Tools/Art/bake.py).</summary>
    public sealed class ProbeFile
    {
        struct Grid { public Vec3 origin, step; public int x, y, z, start; }
        Grid[] grids = new Grid[0]; byte[] data = new byte[0];
        public static ProbeFile Read(byte[] b)
        {
            if (b == null || b.Length < 12 || BitConverter.ToUInt32(b, 0) != 0x3150424F) throw new FormatException("not an OBP1 file");
            int n = BitConverter.ToInt32(b, 4), k = BitConverter.ToInt32(b, 8), o = 12; var f = new ProbeFile { grids = new Grid[n], data = new byte[k * 36] }; if (12L + n * 40L + k * 36L > b.Length) throw new FormatException("probes that end too soon");
            for (int i = 0; i < n; i++, o += 40) f.grids[i] = new Grid { origin = ModelFile.At(b, o), step = ModelFile.At(b, o + 12), x = BitConverter.ToInt32(b, o + 24), y = BitConverter.ToInt32(b, o + 28), z = BitConverter.ToInt32(b, o + 32), start = BitConverter.ToInt32(b, o + 36) };
            Buffer.BlockCopy(b, o, f.data, 0, f.data.Length); return f;
        }
        /// <summary>The light at a place, as six colours: from -x, +x, -y, +y, -z, +z. power: 1 = mains, 0 = emergency lamps.</summary>
        public void Sample(int room, Vec3 p, float power, Vec3[] six)
        {
            for (int i = 0; i < 6; i++) six[i] = Vec3.Zero; if (room < 0 || room >= grids.Length) return; Grid g = grids[room];
            Split((p.x - g.origin.x) / g.step.x, g.x, out int x, out float u); Split((p.y - g.origin.y) / g.step.y, g.y, out int y, out float v); Split((p.z - g.origin.z) / g.step.z, g.z, out int z, out float w);
            for (int c = 0; c < 8; c++)
            {
                int i = x + (c & 1), j = y + (c >> 1 & 1), k = z + (c >> 2); if (i >= g.x || j >= g.y || k >= g.z) continue; float f = ((c & 1) == 0 ? 1 - u : u) * ((c & 2) == 0 ? 1 - v : v) * ((c & 4) == 0 ? 1 - w : w); if (f < 1e-4f) continue;
                int at = (g.start + (i * g.y + j) * g.z + k) * 36; for (int s = 0; s < 2; s++) { float q = f * (s == 0 ? power : 1 - power); if (q <= 0) continue; for (int a = 0; a < 6; a++) { int o = at + s * 18 + a * 3; six[a] += new Vec3(Light(data[o]), Light(data[o + 1]), Light(data[o + 2])) * q; } }
            }
        }
        static float Light(byte v) => v * v * (4f / 65025f);
        static void Split(float t, int n, out int i, out float f) { t = Mathx.Clamp(t, 0, Math.Max(0, n - 1)); i = Math.Min((int)t, Math.Max(0, n - 2)); f = t - i; }
    }
}
