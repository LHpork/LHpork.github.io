using System.Collections.Generic;
using Outbreak.Simulation;
using UnityEngine;
using Pose = Outbreak.Simulation.Pose;

namespace Outbreak
{
    /// <summary>
    /// Plays what the game's SoundDirector says. The engine only reads the recordings; where a sound comes from, what walls do to it and how a room
    /// rings is worked out by Outbreak.Simulation (Ears.cs), the same on every device.
    /// </summary>
    public sealed class SoundOut : MonoBehaviour
    {
        const int Voices = 40; Game game; readonly List<SoundSpot> spots = new List<SoundSpot>(); readonly Dictionary<int, SoundSpot> playing = new Dictionary<int, SoundSpot>(); readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); readonly List<int> over = new List<int>(); readonly SpeechSpot[] speech = new SpeechSpot[MatchState.Players]; RoomTone room; readonly HashSet<int> heard = new HashSet<int>();

        public static SoundOut Make(Game g, GameObject ears) { var o = new GameObject("Sound"); o.transform.SetParent(ears.transform.root, false); SoundOut s = o.AddComponent<SoundOut>(); s.Build(g, ears); return s; }
        void Build(Game g, GameObject ears)
        {
            game = g; room = ears.AddComponent<RoomTone>(); foreach (AudioClip c in Resources.LoadAll<AudioClip>("Sound")) clips[c.name] = c; for (int i = 0; i < Voices; i++) spots.Add(SoundSpot.Make(transform, room)); for (int i = 0; i < speech.Length; i++) speech[i] = SpeechSpot.Make(transform, room, g.Speaker(i));
        }

        public void Follow()
        {
            SoundDirector d = game.sound; Pose me = game.body.pose; Quat inv = me.headRot.Inverse; room.Set(d.Echo, game.Under(me.head)); heard.Clear();
            foreach (SoundVoice v in d.voices)
            {
                if (v.ended || v.delay > 0) continue; heard.Add(v.serial); if (!playing.TryGetValue(v.serial, out SoundSpot s))
                {
                    s = Free(); if (s == null || !clips.TryGetValue(v.clip.name, out AudioClip c)) continue; playing[v.serial] = s; s.Aim(v, inv * (v.seems - me.head)); s.Begin(c, v);
                }
                s.Aim(v, inv * (v.seems - me.head));
            }
            over.Clear(); foreach (KeyValuePair<int, SoundSpot> p in playing) if (!heard.Contains(p.Key)) over.Add(p.Key); foreach (int k in over) { playing[k].End(); playing.Remove(k); }
            for (int i = 0; i < speech.Length; i++) { Mouth m = game.mouths[i]; bool on = i != game.Seat && m.gain > 0.0005f && game.Speaker(i).Talking; speech[i].Aim(on, inv * (m.at - me.head), m.gain, m.muffle, m.flat ? 0 : 0.2f + d.Echo * 0.5f, m.flat); }
        }
        SoundSpot Free() { foreach (SoundSpot s in spots) if (!s.Busy) return s; return null; }
    }
}
