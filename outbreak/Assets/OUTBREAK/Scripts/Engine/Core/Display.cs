using System.Collections.Generic;
using Outbreak.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;

namespace Outbreak
{
    /// <summary>Keeps the picture smooth: pictures a second, sharpness, how much the edges are simplified, and the clock speed that is asked for.</summary>
    public sealed class Display
    {
        readonly Game game; readonly Headset headset; readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>(); byte quality = 255, rate; bool dynamic; float scale = 1, load, look; bool warm; UniversalRenderPipelineAsset pipeline;
        static readonly float[] sharp = { 0.85f, 1.0f, 1.15f, 1.25f }, edges = { 1, 0.67f, 0.34f, 0.2f };

        public Display(Game g, Headset h)
        {
            game = g; headset = h; XrPerformanceSettingsFeature.OnXrPerformanceChangeNotification += Changed;
        }
        void Changed(PerformanceChangeNotification n) { warm = n.toLevel != PerformanceNotificationLevel.Normal; }

        public void Update(float dt)
        {
            if (headset.Flat) return; SubsystemManager.GetSubsystems(displays); if (displays.Count == 0) return; XRDisplaySubsystem d = displays[0]; Settings s = game.settings;
            if (quality != s.quality)
            {
                quality = s.quality; if (pipeline == null) pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (pipeline != null) { pipeline.renderScale = sharp[quality]; pipeline.msaaSampleCount = 4; }
                d.foveatedRenderingFlags = XRDisplaySubsystem.FoveatedRenderingFlags.None; d.foveatedRenderingLevel = edges[quality]; if (quality == 0) Shader.EnableKeyword("OB_CHEAP"); else Shader.DisableKeyword("OB_CHEAP");
                XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Cpu, PerformanceLevelHint.SustainedHigh); XrPerformanceSettingsFeature.SetPerformanceLevelHint(PerformanceDomain.Gpu, PerformanceLevelHint.SustainedHigh);
            }
            if (rate != s.rate && RefreshRate.Ready) { rate = s.rate; if (!RefreshRate.Ask(rate)) Debug.Log("This headset does not offer " + rate + " pictures a second."); }
            // Sharpness gives way before the frame rate does, and comes back slowly.
            if (dynamic != s.dynamicResolution) { dynamic = s.dynamicResolution; scale = 1; d.scaleOfAllViewports = 1; } if (!dynamic) return;
            if (d.TryGetAppGPUTimeLastFrame(out float gpu) && gpu > 0) load = Mathf.Lerp(load, gpu * Mathf.Max(60, rate == 0 ? 72 : rate), 0.08f); if ((look -= dt) > 0) return; look = 0.25f;
            float want = load > 0.90f ? scale - 0.06f : load < 0.74f ? scale + 0.02f : scale; want = Mathf.Clamp(want, 0.7f, warm ? 0.85f : 1); if (Mathf.Abs(want - scale) > 0.005f) { scale = want; d.scaleOfAllViewports = scale; }
        }
    }
}
