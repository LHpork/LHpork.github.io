using System.Collections.Generic;
using UnityEngine;

namespace Outbreak
{
    /// <summary>The few shapes that no tool has to make.</summary>
    static class Shapes
    {
        /// <summary>A ball around the head, to be looked at from inside.</summary>
        public static Mesh Bowl(float radius)
        {
            const int A = 24, B = 12; var v = new List<Vector3>(); var t = new List<int>(); for (int i = 0; i <= B; i++) for (int k = 0; k <= A; k++) { float u = Mathf.PI * i / B, w = 2 * Mathf.PI * k / A; v.Add(new Vector3(Mathf.Sin(u) * Mathf.Cos(w), Mathf.Sin(u) * Mathf.Sin(w), Mathf.Cos(u)) * radius); }
            for (int i = 0; i < B; i++) for (int k = 0; k < A; k++) { int a = i * (A + 1) + k; t.Add(a); t.Add(a + 1); t.Add(a + A + 1); t.Add(a + 1); t.Add(a + A + 2); t.Add(a + A + 1); }
            var m = new Mesh { name = "bowl", hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        /// <summary>One metre square, its middle at the origin. The pane of a window.</summary>
        public static Mesh Pane()
        {
            var m = new Mesh { name = "pane", hideFlags = HideFlags.HideAndDontSave }; m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) }; m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.RecalculateBounds(); return m;
        }
        /// <summary>The corners of so many quads, as a list of triangles.</summary>
        public static ushort[] Quads(int n) { var q = new ushort[n * 6]; for (int i = 0; i < n; i++) { int o = i * 6, v = i * 4; q[o] = (ushort)v; q[o + 1] = (ushort)(v + 1); q[o + 2] = (ushort)(v + 2); q[o + 3] = (ushort)v; q[o + 4] = (ushort)(v + 2); q[o + 5] = (ushort)(v + 3); } return q; }
    }
}
