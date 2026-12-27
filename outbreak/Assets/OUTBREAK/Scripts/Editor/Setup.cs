using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Extensions.PerformanceSettings;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// Everything about the project that is a setting. It runs by itself when the project is opened for the first time and before every build, can be
    /// run again at any time (OUTBREAK > Set Up Project), and always ends at the same place.
    /// </summary>
    [InitializeOnLoad]
    public static class Setup
    {
        public const string Folder = "Assets/OUTBREAK/Settings", PipelinePath = Folder + "/Headset.asset", RendererPath = Folder + "/HeadsetRenderer.asset", Package = "com.outbreak.site09", Loader = "UnityEngine.XR.OpenXR.OpenXRLoader";
        public static readonly string[] Scenes = { "Assets/OUTBREAK/Scenes/Boot.unity", "Assets/OUTBREAK/Scenes/Lobby.unity", "Assets/OUTBREAK/Scenes/Training.unity", "Assets/OUTBREAK/Scenes/QuarantineFacility.unity" };

        static Setup() { if (!Application.isBatchMode) EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode && !Ready) Run(); }; }
        /// <summary>Has it run in this project?</summary>
        public static bool Ready => AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath) != null && XRPackageMetadataStore.IsLoaderAssigned(Loader, BuildTargetGroup.Android);

        [MenuItem("OUTBREAK/Set Up Project", priority = 1)]
        public static void Run()
        {
            Player(); Pipeline(); Headsets(BuildTargetGroup.Android); Headsets(BuildTargetGroup.Standalone); Sound(); EditorBuildSettings.scenes = Scenes.Select((s, i) => new EditorBuildSettingsScene(s, i == 0)).ToArray(); AssetDatabase.SaveAssets(); Debug.Log("OUTBREAK: the project is set up for Quest 3 and Quest 3S.");
        }

        static void Player()
        {
            NamedBuildTarget q = NamedBuildTarget.Android; PlayerSettings.companyName = "OUTBREAK"; PlayerSettings.productName = "OUTBREAK"; PlayerSettings.SetApplicationIdentifier(q, Package); PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, Package); PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true; PlayerSettings.gcIncremental = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan }); PlayerSettings.SetMobileMTRendering(q, true); PlayerSettings.SetScriptingBackend(q, ScriptingImplementation.IL2CPP); PlayerSettings.SetIl2CppCompilerConfiguration(q, Il2CppCompilerConfiguration.Release); PlayerSettings.SetIl2CppCodeGeneration(q, Il2CppCodeGeneration.OptimizeSpeed); PlayerSettings.SetManagedStrippingLevel(q, ManagedStrippingLevel.Low); PlayerSettings.SetApiCompatibilityLevel(q, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34; PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto; PlayerSettings.Android.forceInternetPermission = true; PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity; PlayerSettings.Android.optimizedFramePacing = false; PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; PlayerSettings.vulkanEnablePreTransform = false; PlayerSettings.stripUnusedMeshComponents = false; PlayerSettings.SplashScreen.backgroundColor = Color.black;
            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/OUTBREAK/Art/icon.png"); if (icon != null) PlayerSettings.SetIcons(q, Enumerable.Repeat(icon, PlayerSettings.GetIconSizes(q, IconKind.Any).Length).ToArray(), IconKind.Any); EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            // The microphone's reason, for the systems that show one.
            PlayerSettings.iOS.microphoneUsageDescription = "Your voice is sent to the players near you while you play together. It is not recorded.";
        }

        static void Pipeline()
        {
            Directory.CreateDirectory(Folder); var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath); if (renderer == null) { renderer = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(renderer, RendererPath); ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath); }
            var o = new SerializedObject(renderer); Put(o, "m_RenderingMode", 0); Put(o, "m_DepthPrimingMode", 0); Put(o, "m_IntermediateTextureMode", 0); o.ApplyModifiedPropertiesWithoutUndo(); renderer.shadowTransparentReceive = false; renderer.postProcessData = null; EditorUtility.SetDirty(renderer);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath); if (asset == null) { asset = UniversalRenderPipelineAsset.Create(renderer); AssetDatabase.CreateAsset(asset, PipelinePath); }
            // All light is baked or worked out in the game's own shaders, so everything the pipeline could add is switched off.
            asset.supportsCameraDepthTexture = false; asset.supportsCameraOpaqueTexture = false; asset.supportsHDR = false; asset.msaaSampleCount = 4; asset.renderScale = 1; asset.useSRPBatcher = true; asset.shadowDistance = 0; asset.shadowCascadeCount = 1; o = new SerializedObject(asset); foreach (string p in new[] { "m_MainLightRenderingMode", "m_AdditionalLightsRenderingMode", "m_MainLightShadowsSupported", "m_AdditionalLightShadowsSupported", "m_SoftShadowsSupported", "m_MixedLightingSupported", "m_SupportsLightCookies", "m_ReflectionProbeBlending", "m_ReflectionProbeBoxProjection", "m_ReflectionProbeAtlas", "m_EnableLODCrossFade", "m_UseAdaptivePerformance", "m_SupportDataDrivenLensFlare", "m_SupportScreenSpaceLensFlare", "m_SupportsTerrainHoles" }) Put(o, p, 0); o.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset);
            GraphicsSettings.defaultRenderPipeline = asset; int was = QualitySettings.GetQualityLevel(); for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; QualitySettings.vSyncCount = 0; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; QualitySettings.shadows = UnityEngine.ShadowQuality.Disable; } QualitySettings.SetQualityLevel(was, false);
        }
        static void Put(SerializedObject o, string name, int value)
        {
            SerializedProperty p = o.FindProperty(name); if (p == null) { Debug.LogWarning($"{o.targetObject.GetType().Name} has no setting {name} in this version of Unity."); return; } if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = value != 0; else if (p.propertyType == SerializedPropertyType.Enum || p.propertyType == SerializedPropertyType.Integer) p.intValue = value;
        }

        /// <summary>OpenXR with the controllers of Quest 3 and 3S, both eyes in one go, soft edges and a rate of the game's choice.</summary>
        static void Headsets(BuildTargetGroup group)
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget all) || all == null)
            {
                string at = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset"; all = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(at); if (all == null) { Directory.CreateDirectory("Assets/XR"); all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>(); AssetDatabase.CreateAsset(all, at); } EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true);
            }
            if (!all.HasManagerSettingsForBuildTarget(group)) all.CreateDefaultManagerSettingsForBuildTarget(group); XRGeneralSettings general = all.SettingsForBuildTarget(group); general.InitManagerOnStart = true; XRManagerSettings manager = all.ManagerSettingsForBuildTarget(group); manager.automaticLoading = true; manager.automaticRunning = true; if (!XRPackageMetadataStore.AssignLoader(manager, Loader, group)) throw new BuildFailedException("OpenXR could not be switched on for " + group);
            EditorUtility.SetDirty(all); FeatureHelpers.RefreshFeatures(group); OpenXRSettings s = OpenXRSettings.GetSettingsForBuildTargetGroup(group); if (s == null) throw new BuildFailedException("OpenXR has no settings for " + group); s.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced; s.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.None; s.latencyOptimization = OpenXRSettings.LatencyOptimization.PrioritizeRendering;
            bool quest = group == BuildTargetGroup.Android; var wanted = new HashSet<Type> { typeof(OculusTouchControllerProfile), typeof(RefreshRate) }; if (quest) foreach (Type t in new[] { typeof(MetaQuestTouchPlusControllerProfile), typeof(MetaQuestFeature), typeof(FoveatedRenderingFeature), typeof(XrPerformanceSettingsFeature) }) wanted.Add(t);
            foreach (OpenXRFeature f in s.GetFeatures<OpenXRFeature>()) { bool on = wanted.Remove(f.GetType()); if (f.enabled != on) { f.enabled = on; EditorUtility.SetDirty(f); } if (on && f is MetaQuestFeature q) Quest(q); } foreach (Type t in wanted) Debug.LogWarning("OpenXR does not offer " + t.Name + " for " + group); EditorUtility.SetDirty(s); AssetDatabase.SaveAssets();
        }
        static void Quest(MetaQuestFeature f)
        {
            // These switches have no public name yet, so they are set the way the inspector would.
            var o = new SerializedObject(f); Put(o, "m_symmetricProjection", 1); Put(o, "m_foveatedRenderingApi", 1); Put(o, "m_optimizeBufferDiscards", 1); Put(o, "lateLatchingMode", 1); Put(o, "m_multiviewRenderRegionsOptimizationMode", 1); Put(o, "forceRemoveInternetPermission", 0);
            SerializedProperty d = o.FindProperty("targetDevices"); for (int i = 0; d != null && i < d.arraySize; i++) { SerializedProperty x = d.GetArrayElementAtIndex(i); string n = x.FindPropertyRelative("manifestName").stringValue; x.FindPropertyRelative("enabled").boolValue = n == "eureka" || n == "quest3s"; } o.ApplyModifiedPropertiesWithoutUndo(); f.systemSplashScreen = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/OUTBREAK/Art/splash.png"); EditorUtility.SetDirty(f);
        }

        static void Sound()
        {
            UnityEngine.Object a = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset").FirstOrDefault(); if (a == null) return; var o = new SerializedObject(a); Put(o, "m_RequestedDSPBufferSize", 512); Put(o, "m_DSPBufferSize", 512); Put(o, "m_RealVoiceCount", 56); Put(o, "m_VirtualVoiceCount", 64); SerializedProperty rate = o.FindProperty("m_SampleRate"); if (rate != null) rate.intValue = 48000; o.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
