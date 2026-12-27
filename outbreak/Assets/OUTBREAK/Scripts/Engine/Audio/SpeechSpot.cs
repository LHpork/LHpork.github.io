using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>Somebody's voice. It is played from the packets as they come and is kept nowhere.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SpeechSpot : MonoBehaviour
    {
        AudioSource source; VoicePlayer player; readonly EarPath path = new EarPath(); RoomTone room; float[] mono = new float[2048]; int rate; double phase; static AudioClip silence;

        internal static SpeechSpot Make(Transform under, RoomTone room, VoicePlayer player)
        {
            if (silence == null) silence = AudioClip.Create("silence", 48000, 1, 48000, false); var g = new GameObject("speech"); g.transform.SetParent(under, false); AudioSource a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; a.priority = 0; a.loop = true; a.clip = silence; a.bypassReverbZones = true;
            SpeechSpot s = g.AddComponent<SpeechSpot>(); s.source = a; s.room = room; s.player = player; s.rate = AudioSettings.outputSampleRate; s.path.Aim(Vec3.Forward, 0, 0, 0, false, s.rate); return s;
        }
        float still; internal void Aim(bool on, Vec3 way, float gain, float muffle, float wet, bool flat)
        {
            path.Aim(way, on ? gain * 1.6f : 0, muffle, wet, flat, rate); if (on) { still = 1; if (!source.isPlaying) source.Play(); } else if (source.isPlaying && (still -= Time.unscaledDeltaTime) < 0) source.Stop();
        }
        void OnAudioFilterRead(float[] data, int channels)
        {
            if (player == null || room == null) return; int n = data.Length / channels; if (mono.Length < n) mono = new float[n * 2]; player.Read(mono, n, rate, ref phase); for (int i = 0; i < n; i++) for (int c = 0; c < channels; c++) data[i * channels + c] = mono[i]; path.Run(data, channels, rate, room.Basket(n));
        }
    }
}
