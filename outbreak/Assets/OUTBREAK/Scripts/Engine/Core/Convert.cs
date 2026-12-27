using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>Between the game's own numbers and the engine's. Both are left handed, with y up and metres, so nothing has to be turned round.</summary>
    public static class Convert
    {
        public static Vector3 U(this Vec3 v) => new Vector3(v.x, v.y, v.z);
        public static Vec3 G(this Vector3 v) => new Vec3(v.x, v.y, v.z);
        public static Quaternion U(this Quat q) => new Quaternion(q.x, q.y, q.z, q.w);
        public static Quat G(this Quaternion q) => new Quat(q.x, q.y, q.z, q.w);
        public static Vector4 U4(this Vec3 v, float w = 0) => new Vector4(v.x, v.y, v.z, w);
        public static Vector4 U4(this Vec4 v) => new Vector4(v.x, v.y, v.z, v.w);
    }
}
