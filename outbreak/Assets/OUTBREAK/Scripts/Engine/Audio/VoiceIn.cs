using System;
using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>
    /// The player's own voice. The microphone is only open while the player allows it and somebody else is there to talk to. What it hears goes
    /// straight into packets for the others and is written down nowhere.
    /// </summary>
    public sealed class VoiceIn : IDisposable
    {
        const int Rate = 16000; readonly Game game; AudioClip tape; int read; float[] piece = new float[1600]; bool asked, paused; float retry;
        public VoiceIn(Game g) { game = g; }

        public void Update()
        {
            bool want = game.settings.microphone && !game.Alone && !paused; if (want && !Allowed()) want = false; if (!want) { Close(); game.hasMicrophone = false; return; }
            if (tape == null) { if ((retry -= Time.unscaledDeltaTime) > 0) return; retry = 3; if (Microphone.devices.Length == 0) { game.hasMicrophone = false; return; } tape = Microphone.Start(null, true, 1, Rate); read = 0; if (tape == null) return; }
            game.hasMicrophone = true; int at = Microphone.GetPosition(null), n = (at - read + tape.samples) % tape.samples; if (n < Rate / 100) return; if (piece.Length < n) piece = new float[n]; else if (piece.Length != n) piece = new float[n]; tape.GetData(piece, read); read = at; game.Microphone(piece, n, tape.frequency);
        }

        /// <summary>The system asks the player, once, and only when there is somebody to talk to.</summary>
        bool Allowed()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone)) return true; if (!asked) { asked = true; UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone); } return false;
#else
            asked = true; return asked;
#endif
        }
        void Close() { if (tape == null) return; Microphone.End(null); UnityEngine.Object.Destroy(tape); tape = null; }
        public void Pause(bool on) { paused = on; if (on) Close(); }
        public void Dispose() => Close();
    }
}
