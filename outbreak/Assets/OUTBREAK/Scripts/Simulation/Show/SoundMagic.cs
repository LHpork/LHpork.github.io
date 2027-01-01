using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>What the wand and its spells sound like: power gathers, leaves, lands, stays for a while and goes.</summary>
    public sealed partial class SoundDirector
    {
        static readonly string[] castName = Named("cast_"), hitName = Named("hit_"); static string[] Named(string before) { var n = new string[ArtInfo.Count]; for (int i = 0; i < n.Length; i++) n[i] = before + ((Art)i).ToString().ToLowerInvariant(); return n; }
        /// <summary>What a spell is called for those who cannot hear it. Short ones have none: they would only hide the others.</summary>
        static string Told_(Art a) => a switch { Art.Fireball => "[fire rushes by]", Art.LightningStrike => "[lightning]", Art.ChainLightning => "[lightning]", Art.InfernoWave => "[a wall of fire]", Art.IcePrison => "[ice grows]", Art.MeteorStrike => "[something falls from the sky]", Art.GravityCrush => "[the floor groans]", Art.Thunderstorm => "[thunder]", Art.SoulDrain => "[a long breath, drawn in]", Art.Dragonfire => "[a dragon roars]", Art.FrozenApocalypse => "[everything freezes]", Art.BlackHole => "[the air is pulled away]", Art.Resurrection => "[a choir, and wings of fire]", Art.MeteorShower => "[the sky burns]", Art.ArcaneTornado => "[a storm of voices]", Art.TimeStop => "[clocks slow down and stop]", Art.DivineProtection => "[a great bell]", Art.SolarFlare => "[the sun breaks out]", Art.HeavensWrath => "[thunder and a choir]", Art.VoidCollapse => "[glass tears, far too large]", Art.CelestialWings => "[wings beat]", Art.Supernova => "[a tone that rises and rises]", Art.RealityBreak => "[the world cracks]", Art.DivineJudgment => "[a choir, and heavy bells]", Art.PlanetaryDevastation => "[the whole building trembles]", Art.GodForm => "[a choir and thunder]", _ => null };
        static float Far(ArtInfo k) => 26 + Math.Min(70, k.level * 0.34f); float lastSmall = -9, lastFire = -9;
        bool Often(ref float last, float gap) { if (time - last < gap) return false; last = time; return true; }

        void Cast_(in GameEvent e, int me)
        {
            Vec3 at = e.position; switch (e.kind)
            {
                case EventKind.WandOut: Play("wand_out", at, 0.6f, 12); break; case EventKind.WandAway: Play("wand_away", at, 0.5f, 10); break;
                case EventKind.ArtCharge: { ArtInfo k = ArtInfo.Of((Art)Mathx.Clamp(e.extra, 0, ArtInfo.Count - 1)); if (e.value < 0.13f) break; Play("gather_" + k.element.ToString().ToLowerInvariant(), at, 0.45f + k.level / 500f, 14 + k.level * 0.1f, Mathx.Clamp(1.2f / e.value, 0.6f, 2.2f)); break; }
                case EventKind.ArtCast: { Art a = ArtInfo.Unpack(e.extra, out _); ArtInfo k = ArtInfo.Of(a); Play(castName[(int)a], at, k.level < 11 ? 0.75f : 1, Far(k), rng.Range(0.96f, 1.04f)); string t = Told_(a); if (t != null) Note(t, at, k.level > 100 ? 2.6f : 1.6f); break; }
                case EventKind.ArtHit:
                {
                    Art a = (Art)Mathx.Clamp(e.extra, 0, ArtInfo.Count - 1); ArtInfo k = ArtInfo.Of(a); bool one = e.target >= 0; switch (a)
                    {
                        case Art.Push: case Art.Blink: case Art.MinorHeal: case Art.FrozenApocalypse: case Art.SolarFlare: case Art.IcePrison: if (one && a != Art.Blink && a != Art.MinorHeal && Often(ref lastSmall, 0.07f)) Play(k.element == Element.Frost ? "hit_frostspike" : k.element == Element.Arcane ? "land" : "hit_ember", at, 0.6f, 24); break;
                        case Art.InfernoWave: case Art.Dragonfire: if (Often(ref lastFire, 0.18f)) Play("hit_ember", at, 0.7f, 24, 0.85f); break; case Art.SoulDrain: if (Often(ref lastSmall, 0.4f)) Play("heart", at, 0.5f, 12, 0.8f); break; case Art.ArcaneTornado: if (Often(ref lastSmall, 0.16f)) Play("hit_arcanebolt", at, 0.6f, 24, 0.8f); break;
                        case Art.TimeStop: case Art.CelestialWings: case Art.GodForm: case Art.DivineProtection: break; case Art.LightningStrike: if (Often(ref lastSmall, 0.05f)) Play("zap", at, 0.8f, 40); break;
                        case Art.BlackHole: case Art.VoidCollapse: case Art.RealityBreak: if (one) { if (Often(ref lastSmall, 0.2f)) Play("bone", at, 0.6f, 22, 0.8f); } else Play(hitName[(int)a], at, 1.15f, Far(k) + 15); break;
                        case Art.GravityCrush: case Art.MeteorStrike: case Art.Supernova: case Art.PlanetaryDevastation: if (!one) { Play(hitName[(int)a], at, 1.15f, Far(k) + 25); if (k.level > 50) Note(a == Art.GravityCrush ? "[everything is crushed]" : "[a huge impact]", at, 2); } break;
                        case Art.Resurrection: if (one) Play(hitName[(int)a], at, 1, 30); break; case Art.Thunderstorm: case Art.HeavensWrath: case Art.DivineJudgment: case Art.MeteorShower: if (Often(ref lastFire, 0.10f)) Play(hitName[(int)a], at, 1, Far(k), rng.Range(0.92f, 1.06f)); break;
                        default: Play(hitName[(int)a], at, 0.9f, Far(k)); break;
                    }
                    break;
                }
                case EventKind.ArtFall: Play("cast_meteorstrike", at + Vec3.Up * 2, 0.5f, 40, 1.9f); break;
                case EventKind.ArtReaction: Play("react", at, 1, 44, (Reaction)e.extra == Reaction.Shatter ? 1.25f : (Reaction)e.extra == Reaction.Eclipse ? 0.75f : 1); if ((Reaction)e.extra == Reaction.Shatter) Play("hit_frostspike", at, 1, 40, 0.8f); break;
                case EventKind.ArtOver: if (e.extra == 64 + (int)Art.TimeStop) Play("hit_timestop", at, 1, 50); else if (e.extra >= 64 || e.actor == me || Vec3.Distance(at, ear.head) < 14) Play("art_off", at, 0.6f, 18, e.extra >= 64 ? 0.8f : 1); break;
            }
        }
        void Weaves_(MatchState state)
        {
            foreach (Weave w in state.weaves)
            {
                if (w.code == 0 || w.timer <= 0) continue; string loop = w.Art switch { Art.Dragonfire => "weave_dragonfire", Art.InfernoWave => "weave_dragonfire", Art.MeteorShower => "weave_dragonfire", Art.MeteorStrike => null, Art.GravityCrush => "weave_void", Art.BlackHole => "weave_void", Art.VoidCollapse => "weave_void", Art.Thunderstorm => "weave_storm", Art.ArcaneTornado => "weave_wind", Art.SoulDrain => "weave_soul", Art.RealityBreak => "weave_rift", Art.TimeStop => "weave_time", Art.HeavensWrath => "weave_holy", Art.DivineJudgment => "weave_holy", _ => null };
                if (loop != null) Keep("weave" + w.index, loop, w.position + Vec3.Up, (w.Art == Art.MeteorShower ? 0.6f : 0.95f) * Mathx.Clamp01(w.timer / 0.4f), Far(ArtInfo.Of(w.Art)), w.Art == Art.VoidCollapse ? 0.75f : w.Art == Art.MeteorShower ? 0.8f : 1);
            }
        }
    }
}
