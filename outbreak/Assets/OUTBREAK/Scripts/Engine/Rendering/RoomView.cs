using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>One room of the building: its walls with what lies about in it, and what sticks to them, each drawn in one go.</summary>
    sealed class RoomView
    {
        static readonly int RoomMin = Shader.PropertyToID("_RoomMin"), RoomMax = Shader.PropertyToID("_RoomMax"), RoomEye = Shader.PropertyToID("_RoomEye"), RoomNo = Shader.PropertyToID("_Room"), Power = Shader.PropertyToID("_Power"); Mesh solid, marks; Material look, stuck;

        public static RoomView Fetch(LevelDef l, LevelInfo info, int i, Material walls, Material decals)
        {
            Room r = l.rooms[i]; string at = "Levels/" + l.id + "/" + r.name; var v = new RoomView { solid = Files.Model(at), marks = Files.Model(at + "_d"), look = new Material(walls) { hideFlags = HideFlags.HideAndDontSave }, stuck = new Material(decals) { hideFlags = HideFlags.HideAndDontSave } };
            foreach (Material m in new[] { v.look, v.stuck }) { m.SetVector(RoomMin, r.box.min.U4()); m.SetVector(RoomMax, r.box.max.U4()); m.SetVector(RoomEye, info.eyes[i].U4()); m.SetFloat(RoomNo, i); } return v;
        }
        /// <summary>power: 1 with the mains on, 0 on the emergency circuit.</summary>
        public void Draw(float power)
        {
            if (solid != null) { look.SetFloat(Power, power); Graphics.RenderMesh(Picture.With(look, null, solid.bounds), solid, 0, Matrix4x4.identity); } if (marks != null) { stuck.SetFloat(Power, power); Graphics.RenderMesh(Picture.With(stuck, null, marks.bounds), marks, 0, Matrix4x4.identity); }
        }
        public void Free() { foreach (Object o in new Object[] { solid, marks, look, stuck }) if (o != null) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); } }
    }
}
