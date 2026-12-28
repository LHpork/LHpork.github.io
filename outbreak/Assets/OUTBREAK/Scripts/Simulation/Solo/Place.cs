using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>
    /// The place itself remembers. What is broken, burnt, torn out or lit again is written into the chronicle, and whoever comes back finds it so.
    /// Nothing that a mission needs is ever taken away by that: what is locked, scripted, or the only way through stays as it was built.
    /// </summary>
    public abstract partial class Solo
    {
        SiteRecord Site => book.Site(level.id); /// <summary>What was to be seen of earlier visits when this one began.</summary>
        public readonly List<WorldMark> scars = new List<WorldMark>(); public int Visits => Site.visits;
        /// <summary>How far a growth has come: 0 = none, 1 = marks on the wall, 2 = threads, 3 = thick, 4 = shut.</summary>
        public static readonly float[] Stages = { 0, 0.16f, 0.31f, 0.62f, 1 }; public static int StageOf(float value) => value <= 0.02f ? 0 : value < 0.2f ? 1 : value < 0.35f ? 2 : value < 0.85f ? 3 : 4;
        /// <summary>Whether doors, vents and growths of earlier visits count here as well, and not only what is made of glass or tin.</summary>
        protected virtual bool Wild => false; /// <summary>Whether anything would be out of reach if this were shut.</summary>
        protected virtual bool Cuts(int device) => false;

        /// <summary>The place is laid out. Now what was done to it before.</summary>
        public void Return()
        {
            if (!Lasting) return; SiteRecord s = Site; uint now = book.Now; s.marks.RemoveAll(k => k.what != Change.Remains && k.what != Change.Stain && k.what != Change.Burnt && k.what != Change.Powered && k.what != Change.Unpowered && k.which >= level.devices.Count); Restock(s); Overgrow(s);
            foreach (WorldMark k in s.marks)
            {
                if (k.what != Change.Broken) { if (k.what == Change.Remains || k.what == Change.Stain || k.what == Change.Burnt) scars.Add(k); continue; } DeviceDef d = level.devices[k.which]; DeviceNow n = S.devices[k.which]; bool light = d.kind == DeviceKind.Pane || d.kind == DeviceKind.Cabinet; if (!d.breakable || n.Has(DeviceFlags.Locked) || !light && !(Wild && (d.kind == DeviceKind.Door || d.kind == DeviceKind.Shutter || d.kind == DeviceKind.VentCover))) continue;
                n.health = 0; n.Set(DeviceFlags.Broken, true); n.Set(DeviceFlags.Bolted | DeviceFlags.Jammed, false);
            }
            if (Wild) for (int z = 0; z < 6; z++) if (s.Has(Change.Unpowered, z)) { if (S.Powered((Zone)z)) S.Power((Zone)z, false); s.marks.RemoveAll(k => k.what == Change.Unpowered && k.which == z); }
            if (Wild && s.visits > 0 && s.marks.Exists(k => k.what != Change.Grown)) News("Somebody has been here before. You", "note");
            s.visited = now; if (s.visits < 250) s.visits++; m.place.Follow(S, true);
        }
        /// <summary>At least half of the lockers can always be hidden in: somebody has set the oldest ones up again.</summary>
        void Restock(SiteRecord s)
        {
            int all = 0; foreach (DeviceDef d in level.devices) if (d.kind == DeviceKind.Cabinet) all++; var gone = s.marks.FindAll(k => k.what == Change.Broken && level.devices[k.which].kind == DeviceKind.Cabinet); gone.Sort((a, b) => a.when.CompareTo(b.when)); for (int i = 0; i < gone.Count - all / 2; i++) s.marks.Remove(gone[i]);
        }
        /// <summary>What was not torn out has grown. What was torn out begins again. It never closes the only way.</summary>
        void Overgrow(SiteRecord s)
        {
            if (!Wild) return; foreach (DeviceDef d in level.devices)
            {
                if (d.kind != DeviceKind.GrowthNode) continue; DeviceNow n = S.devices[d.id]; if (n.value > 0 || n.Has(DeviceFlags.Locked)) continue; WorldMark was = s.marks.Find(k => k.what == Change.Grown && k.which == d.id); bool torn = s.marks.RemoveAll(k => k.what == Change.Cleared && k.which == d.id) > 0; int stage = torn ? 0 : Math.Min(4, (was?.detail ?? (d.id + (int)(m.state.seed % 2)) % 2) + 1);
                if (stage > 2 && Cuts(d.id)) stage = 2; s.Set(Change.Grown, d.id, d.position, book.Now, stage); if (stage == 0) continue; n.health = (byte)(1 + stage); n.value = n.goal = Stages[stage]; n.timer = 30; n.item = -1;
            }
        }

        /// <summary>Something was done to the place just now that will still be so tomorrow.</summary>
        void Scar(in GameEvent e)
        {
            if (!Lasting) return; switch (e.kind)
            {
                case EventKind.DoorBroken: case EventKind.GlassBroken: if (e.target < 0 || e.target >= level.devices.Count) break; int what = e.target; bool growth = level.devices[what].kind == DeviceKind.GrowthNode; if (growth) Site.marks.RemoveAll(k => k.what == Change.Grown && k.which == what); Site.Set(growth ? Change.Cleared : Change.Broken, e.target, level.devices[e.target].position, book.Now); break;
                case EventKind.ShotHit: if (e.target < 0 && (Ammo)e.extra == Ammo.Shell) Site.Set(Change.Burnt, 0, e.position, book.Now); break;
                case EventKind.Downed: if (e.actor >= 0) Site.Set(Change.Stain, 0, e.position, book.Now, 0); break;
                case EventKind.LimbLost: if (e.actor >= 0) Site.Set(Change.Stain, 1, e.position, book.Now, (int)m.Actors[e.actor].creature); break;
                case EventKind.GeneratorOn: if (Wild && e.target >= 0 && e.target < level.devices.Count && level.devices[e.target].room >= 0) Site.Set(Change.Powered, (int)level.rooms[level.devices[e.target].room].zone, e.position, book.Now); break;
            }
        }
        /// <summary>Somebody has repaired this part of the place for good: it does not fail by itself any more.</summary>
        public bool Repaired(Zone z) => Site.Has(Change.Powered, (int)z);
        /// <summary>The run ends in the dark: next time it will still be dark there.</summary>
        void LeaveDark() { if (!Wild || S.power == 0) return; foreach (Room r in level.rooms) if (r.zone <= Zone.Reactor && !S.Powered(r.zone) && !Repaired(r.zone) && Vec3.Distance(r.box.Center, me.pose.head) < 40) Site.Set(Change.Unpowered, (int)r.zone, r.box.Center, book.Now); }
    }
}
