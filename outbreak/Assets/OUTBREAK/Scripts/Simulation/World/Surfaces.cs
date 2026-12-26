using System;

namespace Outbreak.Simulation
{
    public enum SurfaceType : byte { Concrete, Metal, WetConcrete, Glass, Wood, Ice, Rubber, Chemical, Organic, Grating, Plastic, Fabric }

    /// <summary>How a material behaves under a hand. Tunable in the balance asset.</summary>
    [Serializable]
    public class SurfaceInfo
    {
        public SurfaceType type;
        /// <summary>1 = the hand stays where it lands, 0 = it slides away without moving the body.</summary>
        public float traction = 1;
        /// <summary>Multiplies the speed a push gives.</summary>
        public float launch = 1;
        /// <summary>How quickly a sliding body stops, m/s².</summary>
        public float bodyFriction = 7;
        /// <summary>How far a hit on it can be heard, relative to concrete.</summary>
        public float loudness = 1;

        public SurfaceInfo() { }
        public SurfaceInfo(SurfaceType type, float traction, float launch, float bodyFriction, float loudness)
        { this.type = type; this.traction = traction; this.launch = launch; this.bodyFriction = bodyFriction; this.loudness = loudness; }

        public static SurfaceInfo[] Defaults() => new[]
        {
            new SurfaceInfo(SurfaceType.Concrete, 1f, 1f, 8f, 1f),
            new SurfaceInfo(SurfaceType.Metal, 0.97f, 1.02f, 6f, 1.35f),
            new SurfaceInfo(SurfaceType.WetConcrete, 0.78f, 0.97f, 3.2f, 1.2f),
            new SurfaceInfo(SurfaceType.Glass, 0.55f, 0.95f, 2.4f, 0.9f),
            new SurfaceInfo(SurfaceType.Wood, 1f, 1f, 8f, 1.1f),
            new SurfaceInfo(SurfaceType.Ice, 0.34f, 0.92f, 0.7f, 0.8f),
            new SurfaceInfo(SurfaceType.Rubber, 1f, 1.12f, 11f, 0.45f),
            new SurfaceInfo(SurfaceType.Chemical, 0.48f, 0.94f, 1.6f, 0.9f),
            new SurfaceInfo(SurfaceType.Organic, 0.92f, 0.96f, 9f, 0.5f),
            new SurfaceInfo(SurfaceType.Grating, 1f, 1.03f, 7f, 1.5f),
            new SurfaceInfo(SurfaceType.Plastic, 0.9f, 1f, 6f, 0.95f),
            new SurfaceInfo(SurfaceType.Fabric, 1f, 0.98f, 12f, 0.35f),
        };
    }
}
