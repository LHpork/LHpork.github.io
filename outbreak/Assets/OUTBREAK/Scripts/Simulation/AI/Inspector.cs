using System;
using System.Collections.Generic;
using System.Linq;

namespace Outbreak.Simulation
{
    /// <summary>
    /// Looks into a head: what somebody knows just now, what they last noticed, what they remember, how they feel, what they want, and why they chose it
    /// or gave it up. Only for whoever builds or tests the game, and only where the match itself runs; it reads and never changes anything.
    /// </summary>
    public static class Inspector
    {
        /// <summary>Everybody there is a brain for.</summary>
        public static IEnumerable<Actor> Heads(Match m) { foreach (Actor a in m.Actors) if (a.used && m.brains[a.index] != null) yield return a; }
        public static List<string> Of(Match m, Actor a)
        {
            var l = new List<string>(); Brain b = m.brains[a.index]; Room r = m.level.RoomAt(a.pose.head); Soul s = m.solo?.SoulOf(a);
            l.Add($"{(s != null && s.name != "" ? s.name : a.name)}  {(a.Infected ? a.Kin != Variant.None ? a.Kin.ToString() : a.creature.ToString() : "person")}  {a.life}  health {a.health:0}  in {r?.title ?? "nowhere"}"); if (b == null) { l.Add("nobody thinks here"); return l; }
            l.Add("GOAL  " + b.Mood); b.Tell(l); if (s == null) { l.Add("MEMORY  none is kept of this one"); return l; } Mind w = s.mind; uint now = m.solo.book.Now;
            l.Add("NATURE  " + w.temper.Describe() + (s.Beast ? $", met {s.met} times, home {Place(m, s.home)}" : "")); foreach (WorkingMemory.Thought t in w.now.All) if (t.until > m.time) l.Add($"IN MIND  {Plain(t.what)} about {m.solo.book.NameOf(t.about)} {m.time - t.time:0} s ago, {t.until - m.time:0} s left, sure {t.sure:0.0}");
            foreach (Bond k in w.bonds.OrderByDescending(x => x.to == Chronicle.You).Take(3)) { string of = ""; for (Tie t = 0; t < Tie.Count; t++) if (k[t] > 0.04f) of += $" {t.ToString().ToLowerInvariant()} {k[t] * 100:0}"; l.Add($"TOWARDS {m.solo.book.NameOf(k.to)} {of}"); }
            foreach (Episode e in w.episodes.OrderByDescending(x => x.Strength(now)).Take(5)) l.Add($"REMEMBERS  {Plain(e.what)}, {m.solo.book.NameOf(e.who)}{(e.whom == Chronicle.Nobody ? "" : " and " + m.solo.book.NameOf(e.whom))}, {Place(m, e.place)}, {(e.times > 1 ? e.times + " times, " : "")}{(e.told ? "was told by " + m.solo.book.NameOf(e.teller) : "was there")}, strength {e.Strength(now):0}{(e.Lasting ? ", for good" : "")}");
            foreach (Fact f in w.facts.OrderByDescending(x => x.sure).Take(5)) l.Add($"BELIEVES  {Plain(f.what)}, {m.solo.book.NameOf(f.about)}{(f.where != 0 ? ", " + Place(m, f.where) : "")}, sure {f.sure:0.00} from {f.count}{(f.told ? ", hearsay" : "")}"); return l;
        }
        static string Plain(Enum k) { string s = k.ToString(), o = ""; foreach (char c in s) o += char.IsUpper(c) && o != "" ? " " + char.ToLowerInvariant(c) : c.ToString(); return o; }
        static string Place(Match m, ushort p) { if (p == 0) return "no place"; int r = Places.Room(p); if (!Places.In(p, m.level.id) || r < 0 || r >= m.level.rooms.Count) return Places.Describe(p); return m.level.rooms[r].title; }
        public static string Where(Match m, Vec3 at) => (m.level.RoomAt(at)?.title ?? "nowhere") + FormattableString.Invariant($" ({at.x:0.0}, {at.y:0.0}, {at.z:0.0})");
    }

    public sealed partial class HunterBrain
    {
        public override void Tell(List<string> l)
        {
            l.Add($"STATE  {State} for {stateTime:0.0} s, stance {Stance}, frustration {frustration:0.00}, patience {patience:0.0} s{(calmUntil > now ? $", kept calm for {calmUntil - now:0} s" : "")}{(errand != null ? ", sent to " + Inspector.Where(m, errand.Value) : "")}");
            foreach (Actor a in m.Actors) { if (!a.used || a == me) continue; Memory k = minds[a.index]; if (now - k.seen > 90 && now - k.heard > 90 && k.awareness < 0.05f) continue; l.Add($"{(a.index == Target ? "AFTER" : "KNOWS OF")} {a.name}  {(k.visible ? "sees them now" : k.seen > -50 ? $"saw them {now - k.seen:0} s ago" : "never saw them")}{(k.heard > -50 ? $", heard them {now - k.heard:0} s ago" : "")}, thinks they are in {Inspector.Where(m, k.at)}, attention {k.awareness:0.00}"); }
            if (now - leadTime < 60) l.Add($"LEAD  {Inspector.Where(m, lead)} {now - leadTime:0} s old, trust {leadTrust:0.00}, {searchLeft} places left to search"); int n = 0; foreach (Reason r in Reasons) { if (n++ == 6) break; l.Add($"BECAUSE  {r.text}, {now - r.at:0} s ago"); }
        }
    }
    public sealed partial class Companion
    {
        public override void Tell(List<string> l) { l.Add($"STATE  {Now} for {aimFor:0.0} s, stuck {stuck:0.0}, clear for {clearFor:0} s{(startled > 0 ? ", startled" : "")}{(low ? ", ducked or sitting" : "")}{(hands ? ", hands busy" : "")}"); int n = 0; foreach (var r in reasons.Reverse()) { if (n++ == 6) break; l.Add($"BECAUSE  {r.text}, {now - r.at:0} s ago"); } }
    }
}
