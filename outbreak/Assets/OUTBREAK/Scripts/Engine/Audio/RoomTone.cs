using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>At the ears: what all sounds send to the walls comes back as the sound of the room, and nothing gets too loud.</summary>
    public sealed class RoomTone : MonoBehaviour
    {
        readonly Hall hall = new Hall(); readonly Ceiling ceiling = new Ceiling(); float[] basket = new float[4096]; int rate; void Awake() => rate = AudioSettings.outputSampleRate;
        internal void Set(float echo, bool under) => hall.Set(echo, under, rate);
        /// <summary>Called by the sources, which are all read before the listener, on the same thread.</summary>
        internal float[] Basket(int frames) { if (basket.Length < frames) basket = new float[frames * 2]; return basket; }
        void OnAudioFilterRead(float[] data, int channels) { if (rate == 0) return; hall.Run(Basket(data.Length / channels), data, channels); ceiling.Run(data, channels, rate); }
    }
}
