using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Outbreak.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Outbreak.Tests
{
/// <summary>The whole game in the engine, without a headset: it starts, a match against bots runs, and there is something to be seen. Any error in the log fails the test.</summary>
public class SmokeTests
{
    App app;
    [SetUp] public void Begin() => app = new GameObject("OUTBREAK").AddComponent<App>();
    [TearDown] public void End() { if (app != null) UnityEngine.Object.Destroy(app.gameObject); }

    IEnumerator Until(Func<bool> done, float seconds, string what) { float end = Time.realtimeSinceStartup + seconds; while (!done()) { if (Time.realtimeSinceStartup > end) Assert.Fail("waited in vain for " + what); yield return null; } }

    [UnityTest, Timeout(900000)] public IEnumerator It_Starts_In_The_Lobby_And_Plays_A_Match()
    {
        yield return Until(() => app.game != null && !app.game.loading, 240, "the lobby"); Assert.That(app.game.place.level.id, Is.EqualTo("lobby")); for (float t = 0; t < 3; t += Time.unscaledDeltaTime) yield return null; yield return Look("lobby");
        app.game.Solo(GameMode.Outbreak); yield return Until(() => app.game.InMatch && !app.game.loading, 240, "the match"); Assert.That(app.game.place.level.id, Is.EqualTo("site09")); for (float t = 0; t < 12; t += Time.unscaledDeltaTime) yield return null; yield return Look("match");
        int shown = 0; foreach (Panel p in app.game.screens.panels) if (p.shown) shown++; Assert.That(shown, Is.GreaterThan(0)); Assert.That(app.stage.parts.Count, Is.GreaterThan(0));
    }

    /// <summary>Is the picture neither black nor pink? It is also kept, to be looked at by a person.</summary>
    IEnumerator Look(string name)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break; Camera eye = Camera.main; var to = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); eye.targetTexture = to; yield return null; yield return null; yield return null;
        RenderTexture was = RenderTexture.active; RenderTexture.active = to; var t = new Texture2D(1280, 720, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = was; eye.targetTexture = null; Directory.CreateDirectory("Logs"); File.WriteAllBytes($"Logs/look-{name}.png", t.EncodeToPNG());
        double sum = 0; int pink = 0; Color32[] c = t.GetPixels32(); foreach (Color32 p in c) { sum += p.r + p.g + p.b; if (p.r > 240 && p.b > 240 && p.g < 20) pink++; } UnityEngine.Object.Destroy(t); UnityEngine.Object.Destroy(to); Assert.That(sum / c.Length / 3, Is.GreaterThan(4), name + " is dark"); Assert.That(pink, Is.LessThan(c.Length / 50), "a shader is missing in " + name);
    }
}
}
