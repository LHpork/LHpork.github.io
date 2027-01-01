using System;

namespace Outbreak.Simulation
{
    /// <summary>What can be done with the wand by keys. Each has a key of its own, and every player can choose another.</summary>
    public enum MagicKey : byte { Wand, Wheel, Book, Cast, Next, Last }

    public static class MagicKeys
    {
        /// <summary>The keys a browser tells about, by its own names for them. The game's own keys (W A S D, E, Q, R, F, G, X, C, Z, V, H and the numbers) are not among them.</summary>
        public static readonly string[] Names = { "", "KeyT", "KeyY", "KeyU", "KeyI", "KeyO", "KeyP", "KeyJ", "KeyK", "KeyL", "KeyB", "KeyN", "KeyM", "BracketLeft", "BracketRight", "Semicolon", "Quote", "Comma", "Period", "Slash", "Backquote", "Minus", "Equal", "CapsLock", "AltLeft", "Mouse1", "Mouse3", "Mouse4", "Backslash", "F2", "F4", "F6" };
        static readonly string[] shown = { "", "T", "Y", "U", "I", "O", "P", "J", "K", "L", "B", "N", "M", "[", "]", ";", "'", ",", ".", "/", "`", "-", "=", "CAPS LOCK", "ALT", "MIDDLE BUTTON", "MOUSE 4", "MOUSE 5", "\\", "F2", "F4", "F6" };
        public static readonly string[] Does = { "Wand out, wand away", "Wheel of spells (hold)", "Spellbook", "Cast at once", "Next spell", "Spell before" };
        public const int Count = 6; public static byte[] Standard() => new byte[] { 1, 2, 8, 10, 14, 13 }; public static string Show(int key) => key > 0 && key < shown.Length ? shown[key] : "-";
        /// <summary>Gives a key to something. Whatever had it before gets the one that is now free.</summary>
        public static void Give(byte[] keys, MagicKey what, int key) { if (key < 1 || key >= Names.Length) return; int old = keys[(int)what]; for (int i = 0; i < keys.Length; i++) if (keys[i] == key) keys[i] = (byte)old; keys[(int)what] = (byte)key; }
        /// <summary>Which of the six are wished for, a bit for each, when these keys are down (a bit for each name).</summary>
        public static int Of(byte[] keys, uint down) { int m = 0; for (int i = 0; i < Count; i++) if ((down & 1u << keys[i]) != 0) m |= 1 << i; return m; }
        public static void Clean(byte[] keys) { bool bad = false; for (int i = 0; i < keys.Length; i++) { bad |= keys[i] < 1 || keys[i] >= Names.Length; for (int k = 0; k < i; k++) bad |= keys[k] == keys[i]; } if (bad) Array.Copy(Standard(), keys, keys.Length); }
    }
}
