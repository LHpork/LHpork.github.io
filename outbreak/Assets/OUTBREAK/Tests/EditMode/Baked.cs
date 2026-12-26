using System.IO;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
    /// <summary>The matches in the tests use the baked navigation, as the game does.</summary>
    [SetUpFixture] public sealed class Baked
    {
        public static string File(string id, [System.Runtime.CompilerServices.CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here), "..", "..", "Resources", "Nav", id + ".bytes");
        public static string Resources => Path.Combine(Path.GetDirectoryName(File("x")), "..");
        [OneTimeSetUp] public void Load() { foreach (string id in new[] { "site09", "training" }) if (System.IO.File.Exists(File(id))) using (FileStream f = System.IO.File.OpenRead(File(id))) MatchWorld.Provide(id, NavGraph.Load(f)); }
    }
}
