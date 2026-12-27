using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>One recording that is playing, on its way to the ears.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SoundSpot : MonoBehaviour
    {
        AudioSource source; readonly EarPath path = new EarPath(); RoomTone room; int rate; float ending; public bool Busy { get; private set; }

        internal static SoundSpot Make(Transform under, RoomTone room)
        {
            var g = new GameObject("spot"); g.transform.SetParent(under, false); AudioSource a = g.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0; a.bypassReverbZones = true; a.dopplerLevel = 0; a.volume = 1; SoundSpot s = g.AddComponent<SoundSpot>(); s.source = a; s.room = room; s.rate = AudioSettings.outputSampleRate; return s;
        }
        internal void Begin(AudioClip c, SoundVoice v) { Busy = true; ending = 0; source.clip = c; source.loop = v.loop; source.pitch = v.pitch; if (v.offset > 0.01f && c.length > 0.1f) source.time = v.loop ? Mathf.Repeat(v.offset, c.length) : Mathf.Min(v.offset, c.length - 0.05f); else source.time = 0; source.Play(); }
        internal void Aim(SoundVoice v, Vec3 way) { if (!Busy) path.Reset(); path.Aim(way, v.gain, v.muffle, v.wet, v.flat, rate); if (Busy && Mathf.Abs(source.pitch - v.pitch) > 0.001f) source.pitch = v.pitch; }
        /// <summary>Not cut off, which would click, but gone within a fiftieth of a second.</summary>
        internal void End() { ending = 0.06f; path.Aim(Vec3.Forward, 0, 0, 0, true, rate); }
        void Update() { if (ending > 0 && (ending -= Time.unscaledDeltaTime) <= 0) { source.Stop(); source.clip = null; Busy = false; } }
        void OnAudioFilterRead(float[] data, int channels) { if (room != null) path.Run(data, channels, rate, room.Basket(data.Length / channels)); }
    }
}
