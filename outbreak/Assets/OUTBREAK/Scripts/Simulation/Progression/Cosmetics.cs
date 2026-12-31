using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum LookSlot : byte { Suit, Trim, Glow, Pattern, Eyes, Head, Back, Gloves, Skin, Victory, Trail, Title }

    /// <summary>Something to wear. It changes how one looks and nothing else: not size, not sound, not how well one is seen in the dark.</summary>
    public sealed class Cosmetic { public int id, index; public LookSlot slot; public string name; public int level, price; public string feat; public Vec3 color; public bool Free => level == 0 && price == 0 && feat == null; }

    /// <summary>Everything that can be worn, and how a whole outfit is packed into a few bytes.</summary>
    public static class Cosmetics
    {
        public static readonly List<Cosmetic> All = new List<Cosmetic>(); static readonly List<Cosmetic>[] bySlot = new List<Cosmetic>[Slots]; public const int Slots = 12;
        static void Add(LookSlot s, string name, int level = 0, int price = 0, string feat = null, uint rgb = 0xFFFFFF)
        {
            var l = bySlot[(int)s] ??= new List<Cosmetic>(); var c = new Cosmetic { id = (int)s * 32 + l.Count, index = l.Count, slot = s, name = name, level = level, price = price, feat = feat, color = new Vec3((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f) }; l.Add(c); All.Add(c);
        }
        static Cosmetics()
        {
            const LookSlot S = LookSlot.Suit, T = LookSlot.Trim, G = LookSlot.Glow, P = LookSlot.Pattern, E = LookSlot.Eyes, H = LookSlot.Head, B = LookSlot.Back, L = LookSlot.Gloves, K = LookSlot.Skin, V = LookSlot.Victory, R = LookSlot.Trail, N = LookSlot.Title;
            Add(S, "INTAKE WHITE", rgb: 0xC9CDC6); Add(S, "HAZARD ORANGE", rgb: 0xD9702A); Add(S, "RECOVERY BLUE", rgb: 0x4C7FA8); Add(S, "QUARANTINE YELLOW", rgb: 0xD2A92F); Add(S, "SURGICAL GREEN", 3, rgb: 0x5E9A7D); Add(S, "TUNNEL GREY", 5, rgb: 0x6B7277); Add(S, "OXIDE", 7, rgb: 0x9A4A33); Add(S, "MOSS", 0, 300, rgb: 0x66743F); Add(S, "BRUISE", 0, 300, rgb: 0x6C5383); Add(S, "FROST", 12, rgb: 0xA9CBD6); Add(S, "BLACK SITE", 20, rgb: 0x2A2E33); Add(S, "ROSE WARD", 0, 450, rgb: 0xB96B78); Add(S, "SULPHUR", 0, 450, rgb: 0xA9B23A); Add(S, "DEEP WATER", 16, rgb: 0x1F5560); Add(S, "CLAY", 0, 300, rgb: 0xB08562); Add(S, "DIRECTOR", feat: "ARCHIVIST", rgb: 0x7A6A4B);
            Add(T, "RUBBER BLACK", rgb: 0x23272B); Add(T, "TAPE GREY", rgb: 0x80878C); Add(T, "SIGNAL RED", rgb: 0xB63A2E); Add(T, "WARM BRASS", 4, rgb: 0xA9823F); Add(T, "TEAL SEAL", 6, rgb: 0x2C8C86); Add(T, "BONE", 0, 200, rgb: 0xD8CFB8); Add(T, "COPPER", 0, 200, rgb: 0xA65E3A); Add(T, "NIGHT BLUE", 10, rgb: 0x27385A); Add(T, "COLD STEEL", feat: "THE KEEPER", rgb: 0x9FC4D8); Add(T, "PEARL", feat: "RARE SIGHT", rgb: 0xE6DDEB); Add(T, "RED PENCIL", feat: "THE WHOLE FILE", rgb: 0xE0533F);
            Add(G, "COLD CYAN", rgb: 0x7DF0FF); Add(G, "WARM WHITE", rgb: 0xFFE9C0); Add(G, "AMBER", rgb: 0xFFB040); Add(G, "MINT", 2, rgb: 0x86FFC0); Add(G, "VIOLET", 8, rgb: 0xC49BFF); Add(G, "ROSE", 0, 250, rgb: 0xFF9DB4); Add(G, "LIME", 0, 250, rgb: 0xC8FF5A); Add(G, "DEEP BLUE", 14, rgb: 0x5C8CFF); Add(G, "EMBER", feat: "PATIENT ZERO", rgb: 0xFF6A3C); Add(G, "DAYLIGHT", feat: "DAYLIGHT", rgb: 0xFFD27A); Add(G, "ORIGIN", feat: "NOT ALONE", rgb: 0xFF3D6E);
            Add(P, "PLAIN"); Add(P, "HAZARD BANDS"); Add(P, "HALF AND HALF", 2); Add(P, "INSPECTION GRID", 4); Add(P, "SPLASHED", 0, 350); Add(P, "PATCHED", 9); Add(P, "CONTOURS", 0, 350); Add(P, "STATIC", 13); Add(P, "HANDPRINTS", feat: "FIRST AIDER"); Add(P, "TALLY MARKS", feat: "REGULAR");
            Add(E, "ROUND"); Add(E, "TIRED"); Add(E, "SQUARE"); Add(E, "SLITS", 3); Add(E, "RINGS", 6); Add(E, "UNEVEN", 0, 200); Add(E, "CROSSES", 0, 200); Add(E, "ONE", 11); Add(E, "FOUR", feat: "THEY LISTEN");
            Add(H, "NOTHING"); Add(H, "WORK LAMP", 2); Add(H, "EAR DEFENDERS", 5); Add(H, "PLUSH EARS", 0, 400); Add(H, "SPROUT", 0, 350); Add(H, "TRAFFIC CONE", 0, 600); Add(H, "ANTENNA", 9); Add(H, "PAPER CROWN", feat: "WAY OUT"); Add(H, "BANDAGE", feat: "FIRST AIDER"); Add(H, "LAMPSHADE", feat: "GHOST"); Add(H, "SHOWER CAP", 0, 350); Add(H, "THEATRE MASK", feat: "HOUND"); Add(H, "SLEEP MASK", 10);
            Add(B, "NOTHING"); Add(B, "AIR TANK", 3); Add(B, "FIELD KIT", 6); Add(B, "SPOOL", 0, 400); Add(B, "LUNCHBOX", 0, 350); Add(B, "RADIO PACK", 12); Add(B, "SPECIMEN JAR", feat: "ARCHIVIST"); Add(B, "PILLOW", feat: "LONG BREATH"); Add(B, "TEDDY BEAR", 0, 500);
            Add(L, "ISSUE GLOVES", rgb: 0x262A2E); Add(L, "GRIP TAPE", 4, rgb: 0xC9CCC2); Add(L, "WELDER", 0, 300, rgb: 0x9A6632); Add(L, "WINTER", 8, rgb: 0xA6323A); Add(L, "MISMATCHED", 0, 300, rgb: 0x2FA8A0); Add(L, "DEEP CREW", feat: "DEEP CREW", rgb: 0xE0A21C); Add(L, "LAST SHIFT", feat: "LAST SHIFT", rgb: 0x7E1F2B); Add(L, "NINE", feat: "SUBJECT NINE", rgb: 0xF2F4F0); Add(L, "LAUNDRY DAY", 0, 300, rgb: 0x7FB6D6); Add(L, "LIGHT FINGERS", feat: "SLIPPERY", rgb: 0x8A6BC0);
            Add(K, "NATURAL"); Add(K, "MIDNIGHT", 4, rgb: 0x5A6AA8); Add(K, "BONE DRY", 7, rgb: 0xFFF4DA); Add(K, "RUST", 0, 300, rgb: 0xD0693A); Add(K, "ALGAE", 0, 300, rgb: 0x5FA85A); Add(K, "BRUISED", 11, rgb: 0x9A5FC0); Add(K, "INK", feat: "HOUND", rgb: 0x4A4C58); Add(K, "GILDED", feat: "PACK LEADER", rgb: 0xE8B53C); Add(K, "ROSE GARDEN", 0, 450, rgb: 0xE07A94); Add(K, "DEEP FREEZE", feat: "HOUSE SEARCH", rgb: 0x86C8EC);
            Add(V, "WAVE"); Add(V, "HANDS UP"); Add(V, "BOW", 3); Add(V, "BOXER", 0, 250); Add(V, "CHICKEN", 0, 400); Add(V, "ROBOT", 9); Add(V, "PIROUETTE", feat: "RECREATION"); Add(V, "ROAR", feat: "PACK LEADER");
            Add(R, "DUST"); Add(R, "SPARKS", 5, rgb: 0xFFC060); Add(R, "EMBERS", 0, 300, rgb: 0xFF6A2C); Add(R, "FROST", 8, rgb: 0xA8E4FF); Add(R, "CONFETTI", 0, 450); Add(R, "FIREFLIES", feat: "FLOOR PLAN", rgb: 0xC8FF6A); Add(R, "ECTOPLASM", feat: "POLTERGEIST", rgb: 0x7CFFD0); Add(R, "SOAP", 0, 300, rgb: 0xD8ECFF);
            Add(N, "NO TITLE"); Add(N, "NEW HERE"); Add(N, "LIGHT SLEEPER", 2); Add(N, "BED INSPECTOR", 6); Add(N, "PART OF THE FURNITURE", feat: "GHOST"); Add(N, "THE HOUND", feat: "HOUND"); Add(N, "THE DRAUGHT", feat: "SLIPPERY"); Add(N, "NOT IN HERE", 0, 200); Add(N, "DEFINITELY A BASKET", 0, 200); Add(N, "NIGHT SHIFT", 10); Add(N, "POLTERGEIST", feat: "POLTERGEIST"); Add(N, "HOUSEKEEPING", feat: "HOUSE SEARCH"); Add(N, "HOLDS THE PLAN", feat: "FLOOR PLAN"); Add(N, "REGULAR GUEST", feat: "RECREATION"); Add(N, "OLD HAND", 25);
        }
        /// <summary>The colour of a glove. One pair is not a pair.</summary>
        public static Vec3 Glove(int index, int hand) => index == 4 && hand == 1 ? new Vec3(0.85f, 0.53f, 0.17f) : Get(LookSlot.Gloves, index).color;
        public static IReadOnlyList<Cosmetic> Of(LookSlot s) => bySlot[(int)s];
        public static Cosmetic Get(LookSlot s, int index) { var l = bySlot[(int)s]; return l[index >= 0 && index < l.Count ? index : 0]; }
        public static Cosmetic ById(int id) { foreach (Cosmetic c in All) if (c.id == id) return c; return null; }

        /// <summary>An outfit: one choice for each slot, and the number on the collar.</summary>
        public struct Outfit
        {
            public byte suit, trim, glow, pattern, eyes, head, back, gloves, skin, victory, trail, title; public ushort number;
            public int this[LookSlot s] { get => s switch { LookSlot.Suit => suit, LookSlot.Trim => trim, LookSlot.Glow => glow, LookSlot.Pattern => pattern, LookSlot.Eyes => eyes, LookSlot.Head => head, LookSlot.Back => back, LookSlot.Gloves => gloves, LookSlot.Skin => skin, LookSlot.Victory => victory, LookSlot.Trail => trail, _ => title }; set { byte v = (byte)value; switch (s) { case LookSlot.Suit: suit = v; break; case LookSlot.Trim: trim = v; break; case LookSlot.Glow: glow = v; break; case LookSlot.Pattern: pattern = v; break; case LookSlot.Eyes: eyes = v; break; case LookSlot.Head: head = v; break; case LookSlot.Back: back = v; break; case LookSlot.Gloves: gloves = v; break; case LookSlot.Skin: skin = v; break; case LookSlot.Victory: victory = v; break; case LookSlot.Trail: trail = v; break; default: title = v; break; } } }
            public uint Look => (uint)(suit & 15 | (trim & 15) << 4 | (glow & 15) << 8 | (pattern & 15) << 12 | (eyes & 15) << 16 | (number & 0xFFF) << 20);
            public ushort LookHead => (ushort)(head & 31 | (skin & 15) << 5 | (victory & 7) << 9 | (trail & 15) << 12); public ushort LookBack => (ushort)(back & 31 | (gloves & 31) << 5 | (title & 63) << 10);
            /// <summary>Whatever arrives over the network becomes something that exists.</summary>
            public static Outfit From(uint look, ushort head, ushort back) { byte C(LookSlot s, uint v) => (byte)(v < Of(s).Count ? v : 0); return new Outfit { suit = C(LookSlot.Suit, look & 15), trim = C(LookSlot.Trim, look >> 4 & 15), glow = C(LookSlot.Glow, look >> 8 & 15), pattern = C(LookSlot.Pattern, look >> 12 & 15), eyes = C(LookSlot.Eyes, look >> 16 & 15), number = (ushort)((look >> 20) % 1000), head = C(LookSlot.Head, (uint)head & 31), back = C(LookSlot.Back, (uint)back & 31), gloves = C(LookSlot.Gloves, (uint)back >> 5 & 31), skin = C(LookSlot.Skin, (uint)head >> 5 & 15), victory = C(LookSlot.Victory, (uint)head >> 9 & 7), trail = C(LookSlot.Trail, (uint)head >> 12 & 15), title = C(LookSlot.Title, (uint)back >> 10 & 63) }; }
        }
    }
}
