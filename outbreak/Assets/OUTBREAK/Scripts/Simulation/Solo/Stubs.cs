namespace Outbreak.Simulation
{
    public sealed class Contract { }
    public sealed class Expedition : Solo { public Expedition(Match m, SoloPlan p) : base(m, p) { } protected override void Run(float dt) { } }
    public sealed class LastStand : Solo { public LastStand(Match m, SoloPlan p) : base(m, p) { } protected override void Run(float dt) { } }
    public sealed partial class Story { void NoOneLeft() { } void ContainmentZero() { } void Descent() { } }
    static class Quarters { public static LevelDef Build() => MedicalWard.Build(); } static class CoreShaft { public static LevelDef Build() => MedicalWard.Build(); }
}
