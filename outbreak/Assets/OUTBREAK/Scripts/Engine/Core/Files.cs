using System;
using System.Collections.Generic;
using Outbreak.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Outbreak
{
    /// <summary>Fetches what the art and audio tools have made (Assets/OUTBREAK/Resources) and turns it into what the engine draws.</summary>
    public static class Files
    {
        public static readonly string[] BodyNames = { "subject", "stalker", "howler", "brute", "spore", "warden", "origin", "horse", "stag", "wolf", "shade", "phoenix", "raven" };

        public static byte[] Bytes(string path)
        {
            TextAsset t = Resources.Load<TextAsset>(path); if (t == null) return null;
            byte[] b = t.bytes; Resources.UnloadAsset(t); return b;
        }
        public static string Text(string path)
        {
            TextAsset t = Resources.Load<TextAsset>(path); if (t == null) throw new MissingReferenceException("Resources/" + path + " is missing. Tools/Art/all.sh and Tools/Audio/build.py make it.");
            string s = t.text; Resources.UnloadAsset(t); return s;
        }

        static readonly VertexAttributeDescriptor[] modelLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2)
        };
        static readonly VertexAttributeDescriptor[] figureLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4)
        };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        static Mesh Build(string name, VertexAttributeDescriptor[] layout, int points, byte[] vertices, byte[] indices, bool wide, int corners, Vec3 min, Vec3 max)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave }; m.SetVertexBufferParams(points, layout); m.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, Quiet);
            m.SetIndexBufferParams(corners, wide ? IndexFormat.UInt32 : IndexFormat.UInt16); m.SetIndexBufferData(indices, 0, 0, corners * (wide ? 4 : 2), Quiet);
            var b = new Bounds(((min + max) * 0.5f).U(), (max - min).U()); m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, corners) { bounds = b, vertexCount = points }, Quiet); m.bounds = b; m.UploadMeshData(true); return m;
        }

        /// <summary>A piece of the building, or a thing. null if there is none, or nothing in it.</summary>
        public static Mesh Model(string path)
        {
            byte[] b = Bytes(path); if (b == null) return null; ModelFile f = ModelFile.Read(b);
            return f.corners == 0 ? null : Build(path, modelLayout, f.points, f.vertices, f.indices, f.wide, f.corners, f.min, f.max);
        }

        public sealed class Body { public FigureFile file; public Mesh whole, arms; public Texture2D a, b; }
        static readonly Dictionary<Creature, Body> bodies = new Dictionary<Creature, Body>();
        public static Body Figure(Creature k)
        {
            if (bodies.TryGetValue(k, out Body o)) return o; string n = "Bodies/" + BodyNames[(int)k]; FigureFile f = FigureFile.Read(Bytes(n)); o = new Body { file = f, a = Resources.Load<Texture2D>(n + "_a"), b = Resources.Load<Texture2D>(n + "_b") };
            o.whole = Build(n, figureLayout, f.points, f.vertices, f.indices, false, f.corners, f.min, f.max); o.arms = Build(n + " arms", figureLayout, f.points, f.vertices, f.indices, false, f.armCorners, f.min, f.max);
            f.vertices = Array.Empty<byte>(); f.indices = Array.Empty<byte>(); return bodies[k] = o;
        }
        public static Bone[] Bones(Creature k) => Figure(k).file.bones;

        public static Shader Shader(string name) { Shader s = Resources.Load<Shader>("Shaders/" + name); if (s == null) throw new MissingReferenceException("the shader " + name + " is missing"); return s; }
        public static Material Material(string shader) => new Material(Shader(shader)) { name = shader, hideFlags = HideFlags.HideAndDontSave };
        public static T Picture<T>(string path) where T : Texture
        {
            T t = Resources.Load<T>(path); if (t == null) throw new MissingReferenceException($"Resources/{path} is missing, or was not imported as a {typeof(T).Name}. Reimport it (the rules are in Editor/Importers.cs)."); return t;
        }
    }
}
