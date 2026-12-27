using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace Outbreak
{
    /// <summary>Asks the headset for 72, 80 or 90 pictures a second (XR_FB_display_refresh_rate).</summary>
#if UNITY_EDITOR
    [UnityEditor.XR.OpenXR.Features.OpenXRFeature(UiName = "OUTBREAK Display Refresh Rate", BuildTargetGroups = new[] { UnityEditor.BuildTargetGroup.Android, UnityEditor.BuildTargetGroup.Standalone }, Company = "OUTBREAK", Desc = "Lets the game choose 72, 80 or 90 Hz.", OpenxrExtensionStrings = Extension, Version = "1.0.0", Priority = 0, FeatureId = Id)]
#endif
    public sealed class RefreshRate : OpenXRFeature
    {
        public const string Id = "com.outbreak.openxr.refreshrate", Extension = "XR_FB_display_refresh_rate";
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int GetProc(ulong instance, [MarshalAs(UnmanagedType.LPStr)] string name, out IntPtr function);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Request(ulong session, float rate);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Current(ulong session, out float rate);
        static Request request; static Current current; static ulong session;
        public static bool Ready => session != 0 && request != null;

        protected override bool OnInstanceCreate(ulong instance)
        {
            request = null; current = null; if (!OpenXRRuntime.IsExtensionEnabled(Extension)) return true;      // without it the game runs at whatever rate the headset has
            var find = Marshal.GetDelegateForFunctionPointer<GetProc>(xrGetInstanceProcAddr); if (find(instance, "xrRequestDisplayRefreshRateFB", out IntPtr f) == 0 && f != IntPtr.Zero) request = Marshal.GetDelegateForFunctionPointer<Request>(f); if (find(instance, "xrGetDisplayRefreshRateFB", out f) == 0 && f != IntPtr.Zero) current = Marshal.GetDelegateForFunctionPointer<Current>(f); return true;
        }
        protected override void OnSessionCreate(ulong s) => session = s;
        protected override void OnSessionDestroy(ulong s) => session = 0;
        protected override void OnInstanceDestroy(ulong i) { request = null; current = null; session = 0; }

        /// <summary>False if the headset does not offer it. It then stays as it was.</summary>
        public static bool Ask(float rate) => Ready && request(session, rate) == 0;
        public static float Now { get { float r = 0; if (session != 0 && current != null) current(session, out r); return r; } }
    }
}
