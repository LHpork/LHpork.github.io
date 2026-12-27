using System;
using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>Shows a place in the editor's scene view, with its baked light, so that it can be looked at without playing. While the game runs it does nothing.</summary>
    [ExecuteAlways]
    public sealed class LevelPreview : MonoBehaviour
    {
        [Tooltip("site09, lobby or training")] public string level = "site09"; [Range(0, 1), Tooltip("1 = the mains are on, 0 = emergency lamps")] public float power = 1; [Range(0.5f, 4)] public float brightness = 1.6f;
#if UNITY_EDITOR
        RoomView[] rooms = Array.Empty<RoomView>(); string shown = "";

        void OnEnable() => shown = ""; void OnDisable() => Free(); void Free() { foreach (RoomView r in rooms) r?.Free(); rooms = Array.Empty<RoomView>(); }
        void Update()
        {
            if (Application.isPlaying) return; if (shown != level) { shown = level; Free(); try { Load(); } catch (Exception e) { Debug.LogWarning("The preview of " + level + " cannot be shown: " + e.Message, this); } }
            if (rooms.Length == 0) return; Shader.SetGlobalFloat("_ObFog", 0.004f); Shader.SetGlobalFloat("_ObExposure", brightness); Shader.SetGlobalInteger("_ObLamps", 0); Shader.SetGlobalVector("_ObFogColor", Vector4.zero); foreach (RoomView r in rooms) r.Draw(power);
        }
        void Load()
        {
            string at = "Levels/" + level + "/"; LevelDef l = Levels.Get(level); LevelInfo info = LevelInfo.Parse(Files.Text(at + "info")); Material a = Files.Material("Facility"), b = Files.Material("FacilityDecal"); var all = new RoomView[l.rooms.Count]; for (int i = 0; i < all.Length; i++) all[i] = RoomView.Fetch(l, info, i, a, b); rooms = all; DestroyImmediate(a); DestroyImmediate(b);
            Shader.SetGlobalTexture("_ObAlbedo", Files.Picture<Texture2DArray>("Look/env_albedo")); Shader.SetGlobalTexture("_ObSurface", Files.Picture<Texture2DArray>("Look/env_surface")); Shader.SetGlobalTexture("_ObDecals", Files.Picture<Texture2D>("Look/decals")); Shader.SetGlobalTexture("_ObLight", Files.Picture<Texture2DArray>(at + "light")); Shader.SetGlobalTexture("_ObReflectMains", Files.Picture<Texture2D>(at + "reflect_mains")); Shader.SetGlobalTexture("_ObReflectEmergency", Files.Picture<Texture2D>(at + "reflect_emergency")); Shader.SetGlobalFloat("_ObPages", info.pages);
        }
#endif
    }
}
