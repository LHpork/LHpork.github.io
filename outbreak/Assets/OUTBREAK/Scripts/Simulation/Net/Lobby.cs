using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>A place in the lobby. Its number is also the number of the body in the match.</summary>
    public sealed class Seat
    {
        public int index; public bool taken, connected, ready, host, voiceOff; public string name = "", account = "", address = ""; public uint look; public ushort lookHead, lookBack; public byte level = 1; public int vote = -1; public ushort ping; public int waits; public bool declines, waiting;
        /// <summary>What the player's secret number comes to when it is put through a hash. Whoever is the host can check with it who comes back, even one who has only just taken over, and nobody can work out the secret from it.</summary>
        public long proof; public float lostAt = -1;
        /// <summary>What they know of magic: experience, a byte for each spell (see ArtInfo.Skill) and the wand they show.</summary>
        public int arts; public byte[] skill = new byte[ArtInfo.Count]; public byte wand;
        public void Io(Wire w)
        {
            byte b = (byte)((taken ? 1 : 0) | (connected ? 2 : 0) | (ready ? 4 : 0) | (host ? 8 : 0) | (declines ? 16 : 0) | (waiting ? 32 : 0) | (voiceOff ? 64 : 0)); w.Byte(ref b); if (!w.writing) { taken = (b & 1) != 0; connected = (b & 2) != 0; ready = (b & 4) != 0; host = (b & 8) != 0; declines = (b & 16) != 0; waiting = (b & 32) != 0; voiceOff = (b & 64) != 0; }
            if (!taken) return; w.Text(ref name, 24); w.Text(ref account, 40); w.Text(ref address, 48); w.UInt(ref look); w.UShort(ref lookHead); w.UShort(ref lookBack); w.Byte(ref level); w.Small(ref vote); w.UShort(ref ping); w.Small(ref waits); w.Long(ref proof); Protocol.Magic(w, ref arts, skill, ref wand);
        }
        public void Clear() { taken = connected = ready = host = declines = waiting = voiceOff = false; name = account = address = ""; proof = 0; vote = -1; lostAt = -1; ping = 0; arts = 0; wand = 0; Array.Clear(skill, 0, skill.Length); }
    }

    /// <summary>A lobby that was found on the local network.</summary>
    public sealed class RoomInfo { public string code = "", host = "", address = ""; public int players, version; public bool isPublic, playing; public GameMode mode; public float seen; public void Io(Wire w) { w.Text(ref code, 16); w.Text(ref host, 24); w.Small(ref players); w.Small(ref version); w.Bool(ref isPublic); w.Bool(ref playing); byte m = (byte)mode; w.Byte(ref m); mode = (GameMode)m; } }

    public enum LobbyPhase : byte { Gathering, Countdown, Playing }

    /// <summary>Who is here, what will be played and when it starts. The same for everyone.</summary>
    public sealed class LobbyState
    {
        public readonly Seat[] seats = new Seat[MatchState.Players]; public LobbyPhase phase; public float countdown; public MatchRules rules = new MatchRules(); public bool isPublic; public string code = ""; public readonly AlphaQueue queue = new AlphaQueue(); public byte matches;
        public LobbyState() { for (int i = 0; i < seats.Length; i++) seats[i] = new Seat { index = i }; }
        public int Count { get { int n = 0; foreach (Seat s in seats) if (s.taken) n++; return n; } }
        public void Io(Wire w) { foreach (Seat s in seats) s.Io(w); byte p = (byte)phase; w.Byte(ref p); phase = (LobbyPhase)p; w.Time(ref countdown); rules.Io(w); w.Bool(ref isPublic); w.Text(ref code, 16); queue.Io(w); w.Byte(ref matches); }
        /// <summary>Who takes over if the host disappears: all others who are there, in the order of their seats. Everybody works out the same list.</summary>
        public List<int> Heirs() { var l = new List<int>(); foreach (Seat s in seats) if (s.taken && s.connected && !s.host) l.Add(s.index); return l; }
        public static readonly GameMode[] Votable = { GameMode.Outbreak, GameMode.Hunt, GameMode.Blackout, GameMode.HideSeek };
    }

    /// <summary>Who somebody is, as told to others.</summary>
    public sealed class Identity { public string name = "SUBJECT", account = ""; public uint look; public ushort lookHead, lookBack; public byte level = 1; public long token; public bool declines, voiceOff; public int arts; public byte[] skill = new byte[ArtInfo.Count]; public byte wand; public void Io(Wire w) { w.Text(ref name, 24); w.Text(ref account, 40); w.UInt(ref look); w.UShort(ref lookHead); w.UShort(ref lookBack); w.Byte(ref level); w.Long(ref token); w.Bool(ref declines); w.Bool(ref voiceOff); Protocol.Magic(w, ref arts, skill, ref wand); } }

    public enum Msg : byte { Hello = 1, Welcome, Refused, Lobby, Start, Events, Command, Ready, Vote, Profile, Rules, StartNow, Kick, Bye, Back, Here, Pose = 16, Snapshot, Records, Voice }
    public enum Refusal : byte { None, Full, Version, Kicked, WrongRoom, Closing }

    public static class Protocol
    {
        public const int Version = 10; public const float Tick = 1 / 30f, StateEvery = 1 / 15f, SeatHeld = 60, Silence = 6, Earshot = 28;
        public static byte[] Pack(Msg m, Action<Wire> body = null) { Wire w = Wire.Writer(64); byte k = (byte)m; w.Byte(ref k); body?.Invoke(w); return w.ToArray(); }
        /// <summary>Only spells that have been made better are sent: first which, then how.</summary>
        public static void Magic(Wire w, ref int arts, byte[] skill, ref byte wand) { w.Int(ref arts); w.Byte(ref wand); for (int k = 0; k < ArtInfo.Count; k += 8) { byte any = 0; if (w.writing) for (int i = 0; i < 8 && k + i < ArtInfo.Count; i++) if (skill[k + i] != 0) any |= (byte)(1 << i); w.Byte(ref any); for (int i = 0; i < 8 && k + i < ArtInfo.Count; i++) if ((any & 1 << i) != 0) w.Byte(ref skill[k + i]); else skill[k + i] = 0; } if (arts < 0) arts = 0; }
        public static byte[] Hello(string code, Identity me) => Pack(Msg.Hello, w => { ushort v = Version; string c = code ?? ""; w.UShort(ref v); w.Text(ref c, 16); me.Io(w); });
        public static string Explain(Refusal r) => r switch { Refusal.Full => "This lobby is full.", Refusal.Version => "This lobby runs a different version of OUTBREAK. Update the game and try again.", Refusal.Kicked => "The host removed you from this lobby.", Refusal.WrongRoom => "There is no lobby with that code here.", Refusal.Closing => "The host has closed the lobby.", _ => "The lobby refused the connection." };
        public static long Proof(long token) { using (var sha = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToInt64(sha.ComputeHash(BitConverter.GetBytes(token)), 0); }
        public static long NewToken() { var b = new byte[8]; using (var r = System.Security.Cryptography.RandomNumberGenerator.Create()) r.GetBytes(b); long t = BitConverter.ToInt64(b, 0); return t == 0 ? 1 : t; }
        const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        /// <summary>Six letters that are easy to read out: none that sound or look like another.</summary>
        public static string NewCode() { var b = new byte[6]; using (var r = System.Security.Cryptography.RandomNumberGenerator.Create()) r.GetBytes(b); var c = new char[6]; for (int i = 0; i < 6; i++) c[i] = CodeLetters[b[i] % CodeLetters.Length]; return new string(c); }
        public static string CleanName(string s) { var b = new System.Text.StringBuilder(); foreach (char c in s ?? "") if (b.Length < 16 && (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.')) b.Append(c); string t = b.ToString().Trim(); return t.Length == 0 ? "SUBJECT" : t; }
    }
}
