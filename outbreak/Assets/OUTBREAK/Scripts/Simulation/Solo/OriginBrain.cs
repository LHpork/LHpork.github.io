namespace Outbreak.Simulation
{
    /// <summary>What grew out of Subject Nine. Told what to do by the last mission; see there.</summary>
    public sealed partial class OriginBrain : Brain
    {
        public OriginBrain(Match m, Actor a) : base(m, a) { }
        public override string Mood => "Origin";
        protected override void Mind(float dt) { }
        protected override float DoorCost(int device) => float.PositiveInfinity;
    }
}
