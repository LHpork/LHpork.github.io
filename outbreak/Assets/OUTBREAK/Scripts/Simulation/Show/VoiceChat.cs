using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Speech for the way over the network: 16 kHz, one channel, packets of 20 ms, 4 bits a sample (IMA ADPCM, about 70 kbit/s with everything). Each packet
    /// carries all it needs to be understood, so a lost one costs 20 ms and nothing more. Nothing is ever written to disk.
    /// </summary>
    public static class VoiceCodec
    {
        public const int Rate = 16000, Frame = 320, Bytes = 4 + Frame / 2;
        static readonly int[] step = Steps(); static readonly int[] shift = { -1, -1, -1, -1, 2, 4, 6, 8 };
        static int[] Steps() { var s = new int[89]; double v = 7; for (int i = 0; i < 89; i++) { s[i] = (int)v; v = Math.Max(v + 1, v * 1.1); if (i == 88) s[i] = 32767; } return s; }

        /// <param name="index">Goes with the speaker from packet to packet: how large the steps are.</param>
        public static void Encode(float[] pcm, int from, byte[] into, int at, ref int index)
        {
            int guess = Short(pcm[from]); into[at] = (byte)guess; into[at + 1] = (byte)(guess >> 8); into[at + 2] = (byte)index; into[at + 3] = 0;
            for (int i = 0; i < Frame; i++)
            {
                int d = Short(pcm[from + i]) - guess, st = step[index], code = 0; if (d < 0) { code = 8; d = -d; } int back = st >> 3; if (d >= st) { code |= 4; d -= st; back += st; } if (d >= st >> 1) { code |= 2; d -= st >> 1; back += st >> 1; } if (d >= st >> 2) { code |= 1; back += st >> 2; }
                guess = Mathx.Clamp(guess + ((code & 8) != 0 ? -back : back), -32768, 32767); index = Mathx.Clamp(index + shift[code & 7], 0, 88); int b = at + 4 + (i >> 1); if ((i & 1) == 0) into[b] = (byte)code; else into[b] |= (byte)(code << 4);
            }
        }
        public static void Decode(byte[] from, int at, float[] pcm, int into)
        {
            int guess = (short)(from[at] | from[at + 1] << 8), index = Mathx.Clamp((int)from[at + 2], 0, 88);
            for (int i = 0; i < Frame; i++) { int code = from[at + 4 + (i >> 1)] >> ((i & 1) * 4) & 15, st = step[index], back = st >> 3; if ((code & 4) != 0) back += st; if ((code & 2) != 0) back += st >> 1; if ((code & 1) != 0) back += st >> 2; guess = Mathx.Clamp(guess + ((code & 8) != 0 ? -back : back), -32768, 32767); index = Mathx.Clamp(index + shift[code & 7], 0, 88); pcm[into + i] = guess / 32768f; }
        }
        static int Short(float v) => (int)(Mathx.Clamp(v, -1, 1) * 32767);
    }

    /// <summary>The microphone's side: cuts what comes in into packets, evens out how loud people are, and only sends while somebody speaks.</summary>
    public sealed class VoiceSender
    {
        readonly float[] frame = new float[VoiceCodec.Frame]; int filled, index; ushort number; float gain = 1, hold, floor = 0.004f, hp, last; double phase; float before;
        /// <summary>0..1: how loud the player is right now. This number may be used by the game (and shown on the wrist); the sound itself is only passed on.</summary>
        public float Loudness { get; private set; } public bool Talking => hold > 0;

        /// <param name="open">The key is held, or no key is needed.</param>
        public void Add(float[] pcm, int count, int rate, bool open, Action<byte[]> send)
        {
            double pace = rate / (double)VoiceCodec.Rate; for (int i = 0; i < count; i++) { float x = pcm[i]; while (phase < 1) { float y = before + (x - before) * (float)phase; phase += pace; One(y, open, send); } phase -= 1; before = x; }
        }
        void One(float x, bool open, Action<byte[]> send)
        {
            hp += (x - hp) * 0.03f; frame[filled++] = x - hp; if (filled < frame.Length) return; filled = 0; float sum = 0; foreach (float v in frame) sum += v * v; float rms = (float)Math.Sqrt(sum / frame.Length); floor = rms < floor ? Mathx.Lerp(floor, rms, 0.2f) : Math.Min(0.03f, floor * 1.004f + 1e-6f); bool speech = rms > Math.Max(0.006f, floor * 2.6f);
            if (speech) { float want = Mathx.Clamp(0.12f / rms, 0.6f, 6); gain += (want - gain) * 0.06f; hold = 0.35f; } else hold = Math.Max(0, hold - 0.02f); Loudness += ((open && speech ? Mathx.Clamp01((float)(Math.Log10(rms / 0.006f) / 1.5)) : 0) - Loudness) * 0.35f; if (!open) { hold = 0; return; } if (hold <= 0) { last = 0; return; }
            for (int i = 0; i < frame.Length; i++) { float g = last + (gain - last) * i / frame.Length; float y = frame[i] * g; frame[i] = y / (1 + Math.Abs(y) * 0.35f); } last = gain; var p = new byte[2 + VoiceCodec.Bytes]; p[0] = (byte)number; p[1] = (byte)(number >> 8); number++; VoiceCodec.Encode(frame, 0, p, 2, ref index); send(p);
        }
    }

    /// <summary>The listener's side for one speaker: puts packets in order, waits just long enough for late ones, and covers up what is missing.</summary>
    public sealed class VoicePlayer
    {
        const int Slots = 32; readonly float[][] slot = new float[Slots][]; readonly bool[] full = new bool[Slots]; readonly float[] now = new float[VoiceCodec.Frame], old = new float[VoiceCodec.Frame]; int next = -1, at = VoiceCodec.Frame, missing, newest = -1; bool playing; float fade, tail; readonly object gate = new object();
        public int Lost { get; private set; } public int Played { get; private set; } public float Loudness { get; private set; } /// <summary>Packets to wait for before starting. Grows if they come unevenly.</summary>
        public float Patience { get; private set; } = 3; public bool Talking => playing;
        public VoicePlayer() { for (int i = 0; i < Slots; i++) slot[i] = new float[VoiceCodec.Frame]; }

        public void Receive(byte[] p, int offset, int length)
        {
            if (length < 2 + VoiceCodec.Bytes) return; int n = p[offset] | p[offset + 1] << 8;
            lock (gate)
            {
                if (next >= 0) { int ahead = (short)(n - next); if (ahead < 0 && ahead > -50) { Patience = Math.Min(10, Patience + 0.5f); return; } if (ahead >= Slots || ahead <= -50) { Clear(); next = -1; } }
                if (next < 0) { next = n; newest = n; } VoiceCodec.Decode(p, offset + 2, slot[n % Slots], 0); full[n % Slots] = true; if ((short)(n - newest) > 0) newest = n;
            }
        }
        void Clear() { Array.Clear(full, 0, Slots); playing = false; }

        /// <summary>Fills a buffer. May be called from the thread that makes the sound.</summary>
        public void Read(float[] into, int count, int rate, ref double phase)
        {
            lock (gate)
            {
                double pace = VoiceCodec.Rate / (double)rate; for (int i = 0; i < count; i++) { if (at >= VoiceCodec.Frame) { if (!Turn()) { for (; i < count; i++) { into[i] = tail; tail *= 0.96f; if (Math.Abs(tail) < 1e-4f) tail = 0; } Loudness *= 0.9f; return; } } float a = tail, b = now[at]; into[i] = a + (b - a) * (float)phase; phase += pace; while (phase >= 1) { phase -= 1; tail = now[Math.Min(at, VoiceCodec.Frame - 1)]; at++; } }
            }
        }
        bool Turn()
        {
            if (next < 0) return false; int waiting = (short)(newest - next) + 1; if (!playing) { if (waiting < Patience) return false; playing = true; missing = 0; fade = 0; }
            Array.Copy(now, old, now.Length); int k = next % Slots;
            if (full[k]) { Array.Copy(slot[k], now, now.Length); full[k] = false; missing = 0; Played++; }
            else { missing++; if (waiting <= 0 || missing > 5) { playing = false; next = waiting > 0 ? next : -1; if (missing > 5 && waiting > 0) next = (next + 1) & 0xFFFF; Patience = Math.Max(2, Patience - 0.25f); at = VoiceCodec.Frame; return false; } Lost++; for (int i = 0; i < now.Length; i++) now[i] = old[now.Length - 1 - i] * (0.6f - 0.1f * missing); }      // the last 20 ms once more, backwards and quieter: no gap, no click
            next = (next + 1) & 0xFFFF; at %= VoiceCodec.Frame; if (waiting > Patience + 6) { full[next % Slots] = false; next = (next + 1) & 0xFFFF; } float sum = 0; for (int i = 0; i < now.Length; i++) { fade = Math.Min(1, fade + 0.005f); now[i] *= fade; sum += now[i] * now[i]; } Loudness = Mathx.Clamp01((float)Math.Sqrt(sum / now.Length) * 5); return true;
        }
    }
}
