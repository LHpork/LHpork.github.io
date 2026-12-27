using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>Decides whether there is a service for play over the internet. Without a Unity Cloud project there is none, and the game says so.</summary>
    public static class OnlineSetup
    {
        public const string Missing = "Online play is not set up in this build: it has no Unity Cloud project. Lobbies on your own network work without it.";
        public static IOnline Open() => string.IsNullOrEmpty(Application.cloudProjectId) ? new NoOnline(Missing) : (IOnline)new UnityOnline();
    }
}
