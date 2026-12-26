using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// One end of a connection. Two kinds of messages share the packets: loose ones, which are sent once and may get lost (where bodies are), and
    /// sure ones, which arrive exactly once and in order (what has happened). Lost packets are noticed by the acknowledgements in every header.
    /// </summary>
    public sealed class Channel
    {
        public const int MaxPacket = 1180; const int Fragment = 960; const byte Magic = 0xB7; const byte Sure = 1;
        sealed class Piece { public ushort id; public bool last; public byte[] data; public float sent = -1; public int tries; }
        sealed class Sent { public ushort seq; public bool open; public float at; public readonly List<ushort> pieces = new List<ushort>(); public readonly List<uint> notes = new List<uint>(); }

        readonly LinkedList<Piece> waiting = new LinkedList<Piece>(); readonly Sent[] log = new Sent[256]; ushort nextPiece, nextSeq, wantPiece, newest; uint seenBits; bool any; readonly Dictionary<ushort, Piece> early = new Dictionary<ushort, Piece>(); readonly List<byte[]> parts = new List<byte[]>();
        readonly Wire packet = Wire.Writer(MaxPacket + 200); Sent current; bool owes;
        /// <summary>Smoothed round trip in seconds, and the share of packets that got lost.</summary>
        public float Rtt { get; private set; } = 0.12f; public float Loss { get; private set; } public float LastHeard; public int Backlog => waiting.Count;
        /// <summary>A packet arrived over there: what was noted when it was packed is certain now.</summary>
        public Action<uint> onArrived; public Action<byte[], int> send;
        /// <summary>Names this connection. The one who calls picks it. A packet with another number belongs to an earlier or a later connection between the same two.</summary>
        public ushort Link { get; }
        public static int LinkOf(byte[] d, int n) => n >= 3 && d[0] == Magic ? d[1] | d[2] << 8 : -1;

        public Channel(Action<byte[], int> send, float now, ushort link) { this.send = send; Link = link; LastHeard = now; for (int i = 0; i < log.Length; i++) log[i] = new Sent(); }

        static bool Newer(ushort a, ushort b) => (short)(a - b) > 0;

        /// <summary>Queues a message that has to arrive.</summary>
        public void Queue(byte[] message)
        {
            int at = 0; do { int n = Math.Min(Fragment, message.Length - at); var d = new byte[n]; Buffer.BlockCopy(message, at, d, 0, n); at += n; waiting.AddLast(new Piece { id = nextPiece++, data = d, last = at >= message.Length }); } while (at < message.Length);
        }

        void Open(float now)
        {
            if (current != null) return; packet.Reset(); byte m = Magic; packet.Byte(ref m); ushort link = Link; packet.UShort(ref link); current = log[nextSeq & 255]; current.seq = nextSeq; current.at = now; current.open = true; current.pieces.Clear(); current.notes.Clear(); ushort s = nextSeq++; packet.UShort(ref s); packet.UShort(ref newest); packet.UInt(ref seenBits); packet.Bool(ref any);
        }
        void Close() { if (current == null) return; send(packet.data, packet.pos); current = null; owes = false; }

        /// <summary>Adds a loose message. kind: 16..255. notes: what to report once it is known to have arrived.</summary>
        public void Loose(byte kind, Wire body, float now, List<uint> notes = null)
        {
            Open(now); if (packet.pos + body.pos + 4 > MaxPacket && packet.pos > 14) { Close(); Open(now); } packet.Byte(ref kind); int n = body.pos; packet.Count(ref n); for (int i = 0; i < n; i++) { byte b = body.data[i]; packet.Byte(ref b); } if (notes != null) current.notes.AddRange(notes);
        }

        /// <summary>Sends what is due: loose messages packed since the last time, sure ones that are new or seem lost, and at least an acknowledgement.</summary>
        public void Flush(float now, bool keepAlive = false)
        {
            float again = Mathx.Clamp(Rtt * 1.4f + 0.04f, 0.06f, 0.6f); int budget = 24;
            foreach (Piece p in waiting)
            {
                if ((ushort)(p.id - waiting.First.Value.id) > 180) break; if (p.sent >= 0 && now - p.sent < again * (1 + Math.Min(p.tries, 5) * 0.3f)) continue; if (budget-- <= 0) break; Open(now); if (packet.pos + p.data.Length + 8 > MaxPacket) { Close(); Open(now); }
                byte k = Sure; packet.Byte(ref k); ushort id = (ushort)(p.id << 1 & 0xFFFE | (p.last ? 1 : 0)); byte hi = (byte)(p.id >> 15); packet.UShort(ref id); packet.Byte(ref hi); int n = p.data.Length; packet.Count(ref n); for (int i = 0; i < n; i++) packet.Byte(ref p.data[i]); p.sent = now; p.tries++; current.pieces.Add(p.id);
            }
            if (current == null && (owes || keepAlive)) Open(now); Close();
        }

        /// <summary>Takes a packet apart. sure: messages in order; loose: with the packet's number, so that older news can be ignored.</summary>
        public void Receive(byte[] data, int length, float now, Action<byte[]> sure, Action<byte, Wire, ushort> loose)
        {
            Wire r = Wire.Reader(data, 0, length); byte m = 0; r.Byte(ref m); ushort link = 0; r.UShort(ref link); if (m != Magic || link != Link) return; ushort seq = 0, ack = 0; uint bits = 0; bool valid = false; r.UShort(ref seq); r.UShort(ref ack); r.UInt(ref bits); r.Bool(ref valid); if (r.Bad) return;
            if (any && !Newer(seq, newest)) { int back = (ushort)(newest - seq); if (back == 0 || back > 32 || (seenBits & 1u << (back - 1)) != 0) return; seenBits |= 1u << (back - 1); }
            else { int step = any ? (ushort)(seq - newest) : 0; seenBits = !any ? 0 : step > 32 ? 0 : (step == 32 ? 0 : seenBits << step) | 1u << (step - 1); newest = seq; any = true; }
            LastHeard = now; owes = true; if (valid) { Acknowledge(ack, now); for (int i = 0; i < 32; i++) if ((bits & 1u << i) != 0) Acknowledge((ushort)(ack - 1 - i), now); Missed(ack, now); }
            while (r.Left > 0 && !r.Bad)
            {
                byte kind = 0; r.Byte(ref kind); if (kind == Sure)
                {
                    ushort id = 0; byte hi = 0; int n = 0; r.UShort(ref id); r.Byte(ref hi); r.Count(ref n); if (n < 0 || n > r.Left) return; bool last = (id & 1) != 0; id = (ushort)(id >> 1 | hi << 15); int ahead = (ushort)(id - wantPiece); if (ahead < 512 && !early.ContainsKey(id)) { var d = new byte[n]; Buffer.BlockCopy(r.data, r.pos, d, 0, n); early[id] = new Piece { id = id, last = last, data = d }; } r.pos += n;
                }
                else { int n = 0; r.Count(ref n); if (n < 0 || n > r.Left) return; loose?.Invoke(kind, Wire.Reader(r.data, r.pos, n), seq); r.pos += n; }
            }
            while (early.TryGetValue(wantPiece, out Piece p))
            {
                early.Remove(wantPiece); wantPiece++; parts.Add(p.data); if (parts.Count > 700) { parts.Clear(); continue; } if (!p.last) continue; int total = 0; foreach (byte[] b in parts) total += b.Length; var whole = new byte[total]; int at = 0; foreach (byte[] b in parts) { Buffer.BlockCopy(b, 0, whole, at, b.Length); at += b.Length; } parts.Clear(); sure?.Invoke(whole);
            }
        }

        void Acknowledge(ushort seq, float now)
        {
            Sent s = log[seq & 255]; if (!s.open || s.seq != seq) return; s.open = false; float trip = now - s.at; Rtt += (trip - Rtt) * 0.1f; Loss *= 0.99f;
            foreach (ushort id in s.pieces) for (LinkedListNode<Piece> n = waiting.First; n != null; n = n.Next) if (n.Value.id == id) { waiting.Remove(n); break; } if (onArrived != null) foreach (uint note in s.notes) onArrived(note);
        }
        void Missed(ushort ack, float now) { Sent s = log[(ack - 40) & 255]; if (s.open && s.seq == (ushort)(ack - 40)) { s.open = false; Loss = Loss * 0.99f + 0.01f; } }
    }
}
