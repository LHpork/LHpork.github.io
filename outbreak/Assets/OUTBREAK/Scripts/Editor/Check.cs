using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Outbreak.Simulation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Outbreak.EditorTools
{
    /// <summary>Looks whether everything the game fetches is there and has come in as it should. Runs before every build, so that a missing file is found here and not in the headset.</summary>
    public static class Check
    {
        [MenuItem("OUTBREAK/Check Project", priority = 2)]
        public static void Menu() { string[] w = Everything().ToArray(); if (w.Length == 0) Debug.Log("OUTBREAK: nothing is missing."); else foreach (string s in w) Debug.LogError("OUTBREAK: " + s); }

        public static IEnumerable<string> Everything()
        {
            var wrong = new List<string>(); void Need<T>(string path, Func<T, string> look = null) where T : UnityEngine.Object { T t = Resources.Load<T>(path); if (t == null) wrong.Add($"Resources/{path} is missing or is not a {typeof(T).Name}"); else if (look?.Invoke(t) is string s) wrong.Add($"Resources/{path}: {s}"); }
            string Array(Texture2DArray t, int layers, int size) => t.depth != layers ? $"has {t.depth} layers instead of {layers}" : t.width != size ? $"is {t.width} wide instead of {size}" : null;
            Need<Texture2DArray>("Look/env_albedo", t => Array(t, 16, 1024)); Need<Texture2DArray>("Look/env_surface", t => Array(t, 16, 1024)); Need<Texture2D>("Look/decals", t => t.width != 4096 ? "was made smaller" : null); Need<Texture2D>("Look/puffs"); Need<Texture2D>("Look/letters", t => t.width != 1024 ? "was made smaller" : null); Need<TextAsset>("Look/letters"); Need<TextAsset>("Nav/site09"); Need<TextAsset>("Nav/training");
            foreach (string id in new[] { "lobby", "training", "site09" })
            {
                LevelDef l = Levels.Get(id); string at = "Levels/" + id + "/"; int pages = 1; Need<TextAsset>(at + "info", t => { LevelInfo i = LevelInfo.Parse(t.text); pages = i.pages; return i.eyes.Length != l.rooms.Count ? $"knows {i.eyes.Length} rooms instead of {l.rooms.Count}: bake the level again (Tools/Art/all.sh)" : null; }); Need<TextAsset>(at + "probes");
                Need<Texture2DArray>(at + "light", t => Array(t, pages * 2, 2048)); foreach (string k in new[] { "reflect_mains", "reflect_emergency" }) Need<Texture2D>(at + k, t => t.width != 2048 ? "was made smaller" : null); foreach (Room r in l.rooms) Need<TextAsset>(at + r.name);
            }
            foreach (string b in Files.BodyNames) { Need<TextAsset>("Bodies/" + b); Need<Texture2D>("Bodies/" + b + "_a"); Need<Texture2D>("Bodies/" + b + "_b"); }
            foreach (string s in new[] { "Facility", "FacilityDecal", "Thing", "ThingDecal", "Glass", "Figure", "Puff", "Panel", "Veil" }) Need<Shader>("Shaders/" + s, x => ShaderUtil.ShaderHasError(x) ? "does not compile: " + string.Join("; ", ShaderUtil.GetShaderMessages(x).Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).Select(m => m.message).Take(3)) : null);
            TextAsset bank = Resources.Load<TextAsset>("Sound/bank"); if (bank == null) wrong.Add("Resources/Sound/bank is missing"); else foreach (string line in bank.text.Split('\n').Skip(1)) if (line.Length > 0) Need<AudioClip>("Sound/" + line.Split(' ')[0]);
            foreach (string s in Setup.Scenes) if (!File.Exists(s)) wrong.Add(s + " is missing"); if (GraphicsSettings.defaultRenderPipeline == null) wrong.Add("no render pipeline is set: run OUTBREAK > Set Up Project"); if (!Setup.Ready) wrong.Add("OpenXR is not set up: run OUTBREAK > Set Up Project"); return wrong;
        }
    }
}
