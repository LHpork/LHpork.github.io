using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Outbreak.EditorTools
{
    /// <summary>
    /// Makes the APK, from the menu or without a window:
    ///   Unity -batchmode -quit -projectPath outbreak -buildTarget Android -executeMethod Outbreak.EditorTools.Build.Android
    /// Signing and online play are configured by environment variables or, as GameCI does it, on the command line, so that no secret is ever in the
    /// project (docs/BUILD.md).
    /// </summary>
    public static class Build
    {
        [MenuItem("OUTBREAK/Build APK", priority = 20)] public static void Android() => Make(false);
        [MenuItem("OUTBREAK/Build and Run on Headset", priority = 21)] public static void Run() => Make(false, BuildOptions.AutoRunPlayer);
        [MenuItem("OUTBREAK/Build APK for the Profiler", priority = 22)] public static void Profile() => Make(true);

        static void Make(bool profile, BuildOptions more = BuildOptions.None)
        {
            Setup.Run(); Cloud(); Sign(); string[] wrong = Check.Everything().ToArray(); if (wrong.Length > 0) throw new BuildFailedException("Not built:\n" + string.Join("\n", wrong));
            string code = Env("OUTBREAK_VERSION_CODE", "androidVersionCode"); if (int.TryParse(code, out int n)) PlayerSettings.Android.bundleVersionCode = n; string at = Env("OUTBREAK_OUT", "customBuildPath") ?? $"Builds/outbreak-{PlayerSettings.bundleVersion}{(profile ? "-profile" : "")}.apk"; Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(at)));
            EditorUserBuildSettings.buildAppBundle = false; UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Setup.Scenes.Take(1).ToArray(), locationPathName = at, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = more | BuildOptions.CompressWithLz4HC | (profile ? BuildOptions.Development | BuildOptions.ConnectWithProfiler : 0) });
            if (r.summary.result != BuildResult.Succeeded) throw new BuildFailedException($"The build failed with {r.summary.totalErrors} errors."); Debug.Log($"OUTBREAK: {at}, {r.summary.totalSize / 1048576f:0} MB, {r.summary.totalTime.TotalMinutes:0.0} minutes");
        }

        /// <summary>A setting from the environment, or from the command line under the other name.</summary>
        static string Env(string n, string option = null)
        {
            string v = Environment.GetEnvironmentVariable(n); if (string.IsNullOrWhiteSpace(v) && option != null) { string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-" + option); if (i >= 0 && i + 1 < a.Length && !a[i + 1].StartsWith("-", StringComparison.Ordinal)) v = a[i + 1]; } return string.IsNullOrWhiteSpace(v) ? null : v;
        }
        static void Sign()
        {
            string store = Env("OUTBREAK_KEYSTORE", "androidKeystoreName"); PlayerSettings.Android.useCustomKeystore = store != null; if (store == null) { Debug.Log("OUTBREAK: signed with Unity's debug key. That is fine for one's own headset, not for the store."); return; }
            PlayerSettings.Android.keystoreName = Path.GetFullPath(store); PlayerSettings.Android.keystorePass = Env("OUTBREAK_KEYSTORE_PASS", "androidKeystorePass") ?? throw new BuildFailedException("OUTBREAK_KEYSTORE_PASS is not set."); PlayerSettings.Android.keyaliasName = Env("OUTBREAK_KEY_ALIAS", "androidKeyaliasName") ?? throw new BuildFailedException("OUTBREAK_KEY_ALIAS is not set."); PlayerSettings.Android.keyaliasPass = Env("OUTBREAK_KEY_PASS", "androidKeyaliasPass") ?? PlayerSettings.Android.keystorePass;
        }
        /// <summary>Links the build to a Unity Cloud project when the machine that builds it names one. In the editor, Project Settings > Services does the same.</summary>
        static void Cloud()
        {
            string id = Env("OUTBREAK_CLOUD_PROJECT_ID", "outbreakCloudProject"); if (id != null) { var o = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); SerializedProperty p = o.FindProperty("cloudProjectId"), org = o.FindProperty("organizationId"), on = o.FindProperty("cloudEnabled"); if (p != null) p.stringValue = id; if (org != null && Env("OUTBREAK_CLOUD_ORGANISATION", "outbreakCloudOrganisation") is string v) org.stringValue = v; if (on != null) on.boolValue = true; o.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); }
            if (string.IsNullOrEmpty(Application.cloudProjectId)) Debug.LogWarning("OUTBREAK: this build has no Unity Cloud project. It plays alone, with bots and over the local network, but not over the internet (docs/ONLINE.md).");
        }
    }
}
