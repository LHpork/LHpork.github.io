using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>Every number that decides how a match goes, to be changed in the inspector: Resources/Config/Balance. Whoever opens a lobby decides for everybody in it.</summary>
    [CreateAssetMenu(menuName = "OUTBREAK/Balance", fileName = "Balance")]
    public sealed class BalanceAsset : ScriptableObject { public Balance values = new Balance(); }
}
