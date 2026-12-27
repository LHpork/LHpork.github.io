using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>On the wrist, as soon as somebody stands in front of the player: what one can say to them, and how they stand.</summary>
    public sealed partial class Screens
    {
        Companion speaks; bool Speaks(Solo r) { speaks = r.Result == Outcome.None ? r.Facing_ : null; return speaks != null && (r is Refuge || r.director.Dread <= Dread.Suspicion); }
        static string Callings(Calling c) => c switch { Calling.Guard => "SECURITY", Calling.Doctor => "DOCTOR", Calling.Cook => "KITCHEN", Calling.Child => "NINE YEARS OLD", Calling.Engineer => "MAINTENANCE", Calling.Porter => "PORTER", _ => "" };
        /// <summary>How somebody stands to the player, in words. Never a number: people do not come with numbers.</summary>
        static string Stands(Bond b) => b[Tie.Hostility] > 0.5f ? "cannot stand you" : b[Tie.Suspicion] > 0.5f && b[Tie.Trust] < 0.4f ? "does not believe you" : b[Tie.Trust] > 0.75f ? "would follow you anywhere" : b[Tie.Trust] > 0.55f ? "trusts you" : b[Tie.Gratitude] > 0.5f ? "owes you, and knows it" : b[Tie.Fear] > 0.5f ? "is a little afraid of you" : b[Tie.Familiarity] > 0.25f ? "is used to you" : "does not know you yet";

        void Speaking(Ui u, Solo r)
        {
            Companion c = speaks; Soul s = c.soul; u.Fit(s.name, 18, 8, 30, 270, Ink.White, "title"); u.Text(Callings(s.calling), 412, 14, 17, Ink.Teal, "bold", 1); u.Fit(Stands(s.mind.With(Chronicle.You)), 18, 46, 20, 390, Ink.Cyan); u.Fit(s.mind.temper.Describe(), 18, 70, 17, 390, Ink.Grey); int n = 0; bool on = r.Quiescent == 0;
            bool B(string id, string text, string icon, bool able, int tone = 0) { float x = 12 + n % 2 * 206, y = 100 + n / 2 * 70; n++; bool hit = u.Button(id, x, y, 200, 64, "", tone, null, false, able); u.Icon(icon, x + 30, y + 32, 32, able ? Ink.White : Ink.Dim, 0, Up); u.Fit(text, x + 56, y + 21, 19, 138, able ? Ink.White : Ink.Dim, "bold", 0, Up); return hit; }
            if (B("sp0", "TALK", "people", on, 1)) r.Ask(c); int hand = r.me.item0 >= 0 && !Weapon.Is(g.State.items[r.me.item0].kind) ? 0 : r.me.item1 >= 0 && !Weapon.Is(g.State.items[r.me.item1].kind) ? 1 : -1; if (B("sp1", hand >= 0 ? "GIVE " + ItemName(g.State.items[r.me.Item(hand)].kind) : "GIVE (HOLD IT)", "hand", on && hand >= 0)) { if (r.Offer(c, hand)) g.body.Shake(hand, 0.5f, 0.05f); }
            if (r is Refuge f) { bool vowed = r.Promised(c); if (B("sp2", vowed ? "YOU PROMISED" : "I WILL COME BACK", "heart", on && !vowed)) r.Promise(c); if (B("sp3", s.fate == Fate.Along ? "COMES ALONG" : "COME WITH ME", "run", on && s.fate != Fate.Along && s.calling != Calling.Child && !s.mind.now.Has(Deed.Refused, r.m.time))) r.Invite(c); if (B("sp4", f.May(c) ? "CAN YOU HELP?" : "HAS HELPED", "medkit", on && f.May(c))) f.Help_(c); if (B("sp5", "GO BACK UP", "exit", true)) { r.Leave(); g.Ascend(); } }
            else { bool waits = c.Now == Companion.Aim.Stay; if (B("sp2", waits ? "COME" : "WAIT HERE", waits ? "run" : "lockdown", (waits || c.Now == Companion.Aim.Follow) && c.mayWait)) r.Send(c, !waits); }
        }
    }
}
