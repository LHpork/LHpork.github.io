using UnityEngine;

namespace Outbreak
{
    /// <summary>Android's radio drops messages that are meant for everybody on the network unless an app says that it wants them. Lobbies on one's own network are found by such messages.</summary>
    static class Airwaves
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject held;
        public static void Listen(bool on)
        {
            try
            {
                if (!on) { if (held != null && held.Call<bool>("isHeld")) held.Call("release"); return; }
                if (held == null) { using AndroidJavaObject app = UnityEngine.Android.AndroidApplication.currentActivity.Call<AndroidJavaObject>("getApplicationContext"); using AndroidJavaObject wifi = app.Call<AndroidJavaObject>("getSystemService", "wifi"); held = wifi.Call<AndroidJavaObject>("createMulticastLock", "outbreak"); held.Call("setReferenceCounted", false); }
                held.Call("acquire");
            }
            catch (System.Exception e) { Debug.LogWarning("Lobbies on the local network may not be found: " + e.Message); }
        }
#else
        public static void Listen(bool on) { }
#endif
    }
}
