using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum Bus : byte { Effects, Music, Voice, Interface }

    /// <summary>One sound that is playing. The engine only has to do what it says: loudness, place and dullness are all worked out here.</summary>
    public sealed class SoundVoice
    {
        public int serial; public SoundBank.Clip clip; public Bus bus; public bool loop, flat, ended;
        /// <summary>Where it really is, and where it seems to come from: the doorway, if it is in another room.</summary>
        public Vec3 at, seems;
        /// <summary>loud: at the source. gain: what reaches the ear, with the player's volume settings.</summary>
        public float loud, range, gain, pitch = 1, muffle, wet, delay, age, offset, fade = 1; internal bool kept, once; internal float nearFor, d, aim, dull; internal string key; internal int beat;
    }

    /// <summary>A line to read for those who cannot hear it.</summary>
    public sealed class Caption { public string text, who = ""; public Vec3 at; public bool placed, speech; public float left; /// <summary>There is no recording of it: these words are all there is, so they are shown to everybody.</summary>
        public bool only; }

    public struct Ear { public Vec3 head, velocity; public Quat turn; public bool under; }

    /// <summary>
    /// Decides what is heard. Listens to the same events and the same state as the picture, sends every noise the way the walls let it go, keeps
    /// the rooms humming, and plays the score to what is happening to the listener. Knows nothing of any engine.
    /// </summary>
    public sealed partial class SoundDirector
    {
        public const int MostVoices = 34;
        public readonly SoundBank bank; public readonly List<SoundVoice> voices = new List<SoundVoice>(); public readonly List<Caption> captions = new List<Caption>(); public Settings settings;
        /// <summary>Of the room the listener is in: how long it rings, 0..1.</summary>
        public float Echo { get; private set; } = 0.3f; public float Tension { get; private set; } public float Chase { get; private set; } public float Fear { get; private set; }
        MatchWorld place; Rng rng; int serial; float time; readonly Dictionary<string, SoundVoice> loops = new Dictionary<string, SoundVoice>(); Ear ear; int me = -1; MatchState state; float duck = 1, deaf, calmFor;

        /// <summary>The run of somebody who plays alone: it decides who speaks, and how bad it is. While it stands still, so does everything that can be heard of the place.</summary>
        public Solo solo; public bool paused;

        public SoundDirector(SoundBank bank, Settings settings, uint seed = 1) { this.bank = bank; this.settings = settings; rng = new Rng(seed); foreach (string s in Score) stems[s] = 0; }

        /// <summary>A new place: everything that belonged to the old one falls silent.</summary>
        public void Enter(MatchWorld w)
        {
            place = w; foreach (SoundVoice v in voices) if (v.bus == Bus.Effects) v.ended = true; loops.Clear(); foreach (SoundVoice v in voices) if (!v.ended && v.key != null) loops[v.key] = v; speech.Clear(); told.Clear(); voice = null; speaking = 0; Tension = Chase = Fear = 0; deaf = 0; doors = new float[w.level.devices.Count]; doorQuiet = new float[doors.Length]; doorsKnown = false; hands.Clear(); lastSting = -99; captions.Clear();
        }

        // ---- the tools

        public SoundVoice Play(string group, Vec3 at, float loud = 1, float range = 26, float pitch = 1, float delay = 0, Bus bus = Bus.Effects) => Start(group, at, false, loud, range, pitch, delay, bus);
        /// <summary>Right at the ear: one's own body, the interface, the score.</summary>
        public SoundVoice Flat(string group, float loud = 1, float pitch = 1, float delay = 0, Bus bus = Bus.Effects) => Start(group, default, true, loud, 1, pitch, delay, bus);
        SoundVoice Start(string group, Vec3 at, bool flat, float loud, float range, float pitch, float delay, Bus bus)
        {
            SoundBank.Clip c = bank.Pick(group, ref rng); if (c == null) { Missing.Add(group); return null; } if (!flat && Vec3.Distance(at, ear.head) > range) return null; if (!flat) { int same = 0; foreach (SoundVoice o in voices) if (!o.ended && o.clip.group == c.group && !o.loop && o.age < 0.05f) same++; if (same > 2) return null; }
            var v = new SoundVoice { serial = ++serial, clip = c, bus = bus, flat = flat, at = at, seems = at, loud = loud, range = range, pitch = pitch * (flat && bus != Bus.Effects ? 1 : rng.Range(0.95f, 1.05f)), delay = delay, once = true }; if (!flat) { Trace(v); if (v.nearFor * loud < 0.004f) return null; } else Trace(v); voices.Add(v); return v;
        }
        /// <summary>Names that were asked for and do not exist. The tests want this empty.</summary>
        public readonly HashSet<string> Missing = new HashSet<string>();

        /// <summary>A sound that goes on for as long as it is asked for every frame. When nobody asks any more, it fades.</summary>
        public SoundVoice Keep(string key, string clip, Vec3 at, float loud, float range = 18, float pitch = 1, bool flat = false, Bus bus = Bus.Effects, float offset = 0)
        {
            if (!loops.TryGetValue(key, out SoundVoice v) || v.ended)
            {
                if (loud < 0.004f || !flat && Vec3.Distance(at, ear.head) > range) return null; SoundBank.Clip c = bank.Pick(clip, ref rng); if (c == null) { Missing.Add(clip); return null; }
                v = new SoundVoice { serial = ++serial, clip = c, bus = bus, flat = flat, loop = true, key = key, fade = 0, offset = offset > 0 ? offset % c.seconds : flat ? 0 : rng.Range(0, c.seconds), at = at, range = range }; Trace(v); loops[key] = v; voices.Add(v);
            }
            v.kept = true; v.at = at; v.loud = loud; v.range = range; v.pitch = pitch; return v;
        }

        /// <summary>How a noise there sounds here: how loud, how dull, and from where.</summary>
        public void Hear(Vec3 at, float range, out float gain, out float muffle, out Vec3 seems)
        {
            float straight = Vec3.Distance(at, ear.head); seems = at; muffle = 0; if (straight > range) { gain = 0; return; } float d = straight; Vec3 via = at; if (place != null) d = place.acoustics.Distance(at, ear.head, range * 1.05f, out via);
            if (float.IsInfinity(d)) { gain = 0; muffle = 1; return; } muffle = Mathx.Clamp01((d - straight - 1.2f) / 15 + (via != at ? 0.1f : 0)); float n = Mathx.Clamp01(1 - d / range); gain = n * n / (1 + 0.10f * Math.Max(0, d - 1)); if (via != at) { Vec3 way = via - ear.head; if (way.SqrLength > 0.05f) seems = ear.head + way.Normalized * d; }
        }
        void Trace(SoundVoice v)
        {
            float g, m; if (v.flat) { g = 1; m = 0; v.seems = ear.head; } else { Hear(v.at, v.range, out g, out m, out Vec3 seems); v.seems = v.beat == 0 ? seems : Vec3.Lerp(v.seems, seems, 0.5f); }
            v.nearFor = g; v.d = m; v.beat++;
        }
        float Volume(Bus b) => settings.master * (b == Bus.Music ? settings.music : b == Bus.Voice ? settings.voice : settings.effects);

        void Mix(float dt)
        {
            int k = 0; float power = 0;
            foreach (SoundVoice v in voices)
            {
                v.aim = 0; if (v.delay > 0) { v.delay -= dt; v.gain = 0; continue; } v.age += dt; k++;
                if (v.loop) { v.fade = Mathx.MoveTowards(v.fade, v.kept ? 1 : 0, dt * (v.bus == Bus.Music ? 0.6f : v.kept ? 5 : 3)); if (!v.kept && v.fade <= 0) { v.ended = true; loops.Remove(v.key); } v.kept = false; } else if (v.age > v.clip.seconds / Math.Max(0.1f, v.pitch) + 0.15f) v.ended = true;
                if (!v.flat && (v.serial + frame) % 3 == 0) Trace(v); v.dull = ear.under && v.bus != Bus.Music && v.bus != Bus.Interface ? 0.85f : 0; bool rung = deaf > 0 && v.bus == Bus.Effects && v.clip.name != "ringing"; if (rung) v.dull = Math.Max(v.dull, Mathx.Clamp01(deaf / 1.5f) * 0.92f);
                v.aim = v.loud * v.nearFor * v.fade * (v.bus == Bus.Music ? duck : rung ? 1 - 0.7f * Mathx.Clamp01(deaf / 1.5f) : 1); power += v.aim * v.aim * v.clip.rms * v.clip.rms * 60;
            }
            float fit = Math.Min(1, (float)Math.Sqrt(1.8f / Math.Max(power, 0.01f))); room = fit < room ? fit : room + (fit - room) * Mathx.Clamp01(dt * 1.5f);      // many loud things at once share what the ear can take
            foreach (SoundVoice v in voices)
            {
                if (v.delay > 0) continue; float target = v.aim * room * Volume(v.bus) * (solo != null && settings.gentle && (v.clip.kind == "voice" || v.clip.kind == "hit") ? 0.5f : 1), quick = v.once && v.age < 0.03f || target < v.gain && room < 0.9f ? 1 : Mathx.Clamp01(dt * 14); v.gain += (target - v.gain) * quick; v.muffle += (Math.Max(v.d, v.dull) - v.muffle) * quick; v.wet = v.flat ? (v.bus == Bus.Effects ? 0.25f : 0) : Mathx.Clamp01(0.25f + Echo * 0.6f + v.d * 0.3f);
            }
            if (k > MostVoices) { voices.Sort((a, b) => (b.gain * (b.flat ? 4 : 1)).CompareTo(a.gain * (a.flat ? 4 : 1))); for (int i = MostVoices; i < voices.Count; i++) if (!voices[i].loop) voices[i].ended = true; }
            voices.RemoveAll(v => v.ended); frame++;
        }
        int frame; float room = 1;

        // ---- the voice from the ceiling

        public static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            ["breach"] = "Attention. Quarantine Site Zero Nine is sealed. One subject is carrying the infection.", ["chamber"] = "Isolation chamber alpha is open. Do not approach.", ["dark"] = "Main power has failed. Emergency lighting only.", ["power"] = "Main power restored.", ["lockdown"] = "Security lockdown in effect. All doors are closed.", ["lockdown_over"] = "Lockdown lifted.",
            ["gas"] = "Toxic gas detected. Leave the area.", ["gas_over"] = "Air quality restored.", ["flood"] = "Flooding on the reactor level. Move to higher ground.", ["flood_over"] = "The water is falling.", ["fault"] = "Electrical fault. Keep away from exposed cables.", ["alarm"] = "Noise alarm triggered. Everything can hear you.", ["wall"] = "Wall breach detected. Something has come through.", ["growth"] = "Biological growth is blocking a corridor.",
            ["done"] = "Task complete.", ["two_left"] = "Two tasks remain.", ["one_left"] = "One task remains.", ["all_done"] = "All systems restored. Extraction is authorised. Call the lift.", ["called"] = "Extraction called. Hold the area.", ["open"] = "Extraction is open. Leave now.", ["closed"] = "Extraction closed.", ["three_minutes"] = "Three minutes until the site is sterilised.", ["sixty"] = "Sixty seconds.", ["thirty"] = "Thirty seconds.", ["ten"] = "Ten seconds.",
            ["last"] = "One uninfected subject remains.", ["contact_lost"] = "Contact lost with a subject.", ["lost"] = "No uninfected life signs. Site Zero Nine is lost.", ["won"] = "Survivors recovered. Decontamination will begin shortly.", ["depart"] = "Subjects, prepare for transfer. The lift departs in ten seconds.",
        };
        readonly Queue<(string line, string text, float asked, bool chime)> speech = new Queue<(string, string, float, bool)>(); float speaking;
        public bool Speaking => speaking > 0;
        /// <summary>The announcer says something as soon as it is its turn. Old news is dropped.</summary>
        public void Say(string line, bool urgent = false) { if (solo != null && !(line == "gas" || line == "gas_over" || line == "flood" || line == "flood_over" || line == "fault" || line == "alarm" || (line == "dark" || line == "power") && !(solo is Story))) return; if (urgent) speech.Clear(); foreach (var q in speech) if (q.line == line) return; speech.Enqueue(("pa_" + line, Lines.TryGetValue(line, out string t) ? t : "", time, true)); }
        public void Lesson(int n, string text) { speech.Clear(); foreach (SoundVoice v in voices) if (v.clip.name.StartsWith("lesson_", StringComparison.Ordinal)) v.ended = true; speaking = 0; speech.Enqueue(("lesson_" + n, text, time, false)); }
        /// <summary>Somebody in the story says something: in its turn, from where they are, or from the radio on the wrist.</summary>
        public void Tell(in Speech s) { if (s.urgent) { told.Clear(); if (voice != null) voice.ended = true; voice = null; speaking = Math.Min(speaking, 0); } told.Enqueue((s, time + s.after)); }
        readonly Queue<(Speech s, float from)> told = new Queue<(Speech, float)>(); SoundVoice voice; Func<Vec3> mouth;
        /// <summary>Whether anybody in the story is speaking or about to.</summary>
        public bool Telling => told.Count > 0 || solo != null && speaking > 0;
        /// <summary>How long somebody needs to read it.</summary>
        public static float ReadTime(string text) => 1.4f + text.Length * 0.052f;
        void Speak(float dt)
        {
            speaking -= dt; if (voice != null && mouth != null && !voice.ended) voice.at = mouth(); if (speaking > 0) return; if (told.Count > 0)
            {
                (Speech s, float from) = told.Peek(); if (time < from) return; told.Dequeue(); mouth = s.at; bool there = s.clip != "" && bank.Has(s.clip); voice = !there ? null : s.at != null ? Play(s.clip, s.at(), 1, 30) : Flat(s.clip, 0.95f); if (voice != null) voice.pitch = 1; float lasts = voice != null ? voice.clip.seconds + 0.45f : ReadTime(s.text); speaking = lasts;
                captions.Add(new Caption { text = s.text, who = s.who ?? "", speech = true, only = voice == null, left = lasts + 0.6f }); if (voice == null && s.at == null) Flat("ui_open", 0.25f, 1.3f, 0, Bus.Interface); return;
            }
            if (speech.Count == 0) return; var q = speech.Dequeue(); if (time - q.asked > 9) return; float wait = 0; if (q.chime && speaking < -4) { Flat("pa_chime", 0.35f); wait = 0.9f; }
            SoundVoice v = Flat(q.line, q.chime ? 0.62f : 0.9f, 1, wait, Bus.Effects); if (v == null) return; v.pitch = 1; speaking = v.clip.seconds + wait + 0.5f; captions.Add(new Caption { text = q.text, speech = true, left = v.clip.seconds + wait + 1.2f });
        }
        /// <summary>A sound the story asks for. What it means is written down for whoever cannot hear it.</summary>
        public void Told(in Cue c)
        {
            Play(c.sound, c.at, c.loud, c.range, c.pitch, c.delay); if (c.delay > 0.1f || Vec3.Distance(c.at, ear.head) > c.range) return; string t = c.sound switch { "mimic" => "[a voice, almost]", "scratch" => "[scratching inside the wall]", "crawl" => "[something crawls overhead]", "breath_near" => "[breathing, close]", "metal_fall" => "[metal falls]", "steps_far" => "[footsteps, somewhere]", "radio_wrong" => "[the radio says something that is not a word]", "wet_move" => "[something wet is dragged]", "far_scream" => "[a scream, far away]", _ => null }; if (t != null) Note(t, c.at, 2.6f);
        }
        void Note(string text, Vec3 at, float seconds = 2.2f) { foreach (Caption c in captions) if (c.text == text && Vec3.Distance(c.at, at) < 6) { c.left = seconds; c.at = at; return; } if (captions.Count < 6) captions.Add(new Caption { text = text, at = at, placed = true, left = seconds }); }

        /// <summary>A dead one comes down; a piece of one lands.</summary>
        public void Fell(Vec3 at, Creature c) { bool big = c == Creature.Brute || c == Creature.Warden; Play("fall_heavy", at, big ? 1.1f : 0.7f, big ? 46 : 26, big ? 0.85f : 1.15f); }
        public void Splat(Vec3 at, float speed) => Play("gore_drop", at, 0.25f + 0.4f * Mathx.Clamp01(speed / 6), 14);

        // ---- what happens

        static string Call(Creature c) => c switch { Creature.Stalker => "stalker", Creature.Howler => "howler", Creature.Brute => "brute", Creature.Warden => "brute", Creature.Origin => "howler", _ => "spore" };
        public static string Hand(SurfaceType s) => s switch { SurfaceType.Metal => "hand_metal", SurfaceType.Grating => "hand_grating", SurfaceType.WetConcrete => "hand_wet", SurfaceType.Glass => "hand_glass", SurfaceType.Ice => "hand_glass", SurfaceType.Wood => "hand_wood", SurfaceType.Rubber => "hand_rubber", SurfaceType.Chemical => "hand_wet", SurfaceType.Organic => "hand_organic", SurfaceType.Plastic => "hand_plastic", SurfaceType.Fabric => "hand_fabric", _ => "hand_concrete" };

        /// <summary>What one's own body does. These come at once, not by way of the host.</summary>
        public void Moved(in MoveEvent e)
        {
            float v = Mathx.Clamp01(e.speed / 6); string hand = Hand(e.surface);
            switch (e.kind)
            {
                case MoveEventKind.Touch: if (e.speed > 0.25f) Play(hand, e.position, 0.16f + 0.84f * v, 20, 0.94f + 0.12f * v); break;
                case MoveEventKind.Push: if (e.speed > 2.5f) Play(hand, e.position, 0.35f * v, 14, 1.15f); break;
                case MoveEventKind.Grab: Play(hand, e.position, 0.42f, 14, 0.86f); break;
                case MoveEventKind.Slip: Play("hand_wet", e.position, 0.3f, 12, 1.2f); break;
                case MoveEventKind.Land: if (e.speed > 1.6f) { Play("land", e.position, 0.25f + 0.75f * v, 24); Play(hand, e.position, 0.4f * v, 20, 0.8f); if (e.speed > 6.5f) Flat("grunt", 0.6f); } break;
                case MoveEventKind.Bump: if (e.speed > 1.5f) Play("hand_fabric", e.position, 0.5f * v + 0.2f, 12, 0.8f); break;
                case MoveEventKind.Splash: Play("splash", e.position, 0.3f + 0.7f * v, 26); break;
                case MoveEventKind.Stroke: Play("stroke", e.position, 0.5f, 16); break;
            }
        }

        public void Event(in GameEvent e)
        {
            Vec3 at = e.position; bool mine = e.actor == me && me >= 0, onMe = e.target == me && me >= 0; Actor a = state != null && e.actor >= 0 && e.actor < state.actors.Length ? state.actors[e.actor] : null; Creature c = a?.creature ?? Creature.Stalker; Actor self = state != null && me >= 0 ? state.actors[me] : null;
            if (solo != null) switch (e.kind)
            {
                case EventKind.Phase: if ((MatchPhase)(int)e.value == MatchPhase.Results) Sting(solo.Result == Outcome.Won ? "victory" : "defeat"); return;
                case EventKind.TaskDone: return; case EventKind.LastSurvivor: case EventKind.TimeWarning: return;
                case EventKind.Awarded: Flat("award", 0.6f); return; case EventKind.Found: Flat("note_found", 0.7f, e.value > 0.5f ? 1 : 0.9f); return;
                case EventKind.Awakened: Flat(e.target switch { 0 => "heart", 1 => "echo", 2 => "pulse", 3 => "mask_breath", _ => "rescued" }, 0.9f, e.target == 0 ? 1.3f : 1); Flat("turning", 0.25f, 1.4f); return;
                case EventKind.GrowthUp: Play("turning", at, 0.7f, 22, 0.75f); return; case EventKind.Echo: Play("echo", at, 0.9f, 60); return;
            }
            switch (e.kind)
            {
                case EventKind.Phase:
                    switch ((MatchPhase)(int)e.value)
                    {
                        case MatchPhase.HeadStart: Sting("start"); if (state?.mode != GameMode.HideSeek) Say("breach", true); break; case MatchPhase.Hunt: Sting("outbreak"); Say("chamber"); break;
                        case MatchPhase.Results: bool out_ = self != null && self.life == Life.Escaped, any = false; if (state != null) foreach (Actor o in state.actors) if (o.used && (o.life == Life.Escaped || state.mode == GameMode.HideSeek && o.Survivor && o.InPlay)) any = true; Sting(self != null && self.team == Team.Infected ? (any ? "defeat" : "hive") : out_ || any ? "victory" : "defeat"); if (state == null || state.mode != GameMode.HideSeek) Say(any ? "won" : "lost", true); break;
                    }
                    break;
                case EventKind.RoleReveal: Flat(e.value > 0.5f ? "downed" : "ui_open", 0.7f); break;
                case EventKind.Strike: Play("strike", at, 1, 24); break;
                case EventKind.PounceHit: Play("strike", at, 1, 26, 0.85f); Play("slam", at, 0.5f, 20, 1.3f); break;
                case EventKind.Hurt: if (mine) { Flat("hurt", 0.9f); Flat("grunt", 0.7f); } else { Play("grunt", at, 0.9f, 22); Note("[a subject is hurt]", at); } break;
                case EventKind.Knocked: Flat("hurt", 0.7f, 0.9f); break;
                case EventKind.Downed: if (mine) Flat("downed", 1); else { Play("grunt", at, 1, 34, 0.86f); Play("land", at, 0.8f, 22); Note("[someone falls]", at); } Say("contact_lost"); break;
                case EventKind.Rescued: if (mine) Flat("rescued", 0.8f); else Play("rescued", at, 0.6f, 16); break;
                case EventKind.Infected: if (mine) { Flat("turning", 1); Flat("downed", 0.6f, 0.8f); } else { Play("turning", at, 1, 28); Note("[bones moving]", at, 3); } break;
                case EventKind.Transformed: if (mine) Flat(Roar(c), 0.7f, 0.95f); else { Play(Roar(c), at, 0.9f, 45); Note("[something new cries out]", at); } break;
                case EventKind.ClassChosen: if (mine) Flat("ui_go", 0.5f, 1, 0, Bus.Interface); break; case EventKind.Upgraded: if (mine) Flat("level_up", 0.6f, 0.75f); break; case EventKind.Awarded: Flat("award", 0.6f); break; case EventKind.Escaped: Play("rescued", at, 0.5f, 18); break;
                case EventKind.PounceReady: Play("stalker_idle", at, 1, 15, 1.35f); Note("[a hiss, close by]", at); break;
                case EventKind.PounceGo: Play("stalker_leap", at, 1, 38); Note("[shriek]", at); break;
                case EventKind.Pulse: if (mine) Flat("pulse", 0.9f); else Play("howler_idle", at, 0.9f, 24, 1.3f); break; case EventKind.Echo: if (e.extra == 0) Play("echo", at, 0.9f, 60); else Flat("echo", 0.5f, 0.8f); break;
                case EventKind.Inhale: if (c == Creature.Spore) Play("spore_idle", at, 1, 20, 1.5f); else if (e.extra == 0) { Play("howler_inhale", at, 1, 34); Note("[it draws breath]", at); } break;
                case EventKind.Scream: Play("howler_scream", at, 1.25f, 75); Note("[SCREAM]", at, 3); break;
                case EventKind.Screamed: if (mine) { deaf = Math.Max(deaf, e.target >= 0 ? 2.6f : 4); Flat("ringing", 0.8f); } break;
                case EventKind.FistsUp: Play("brute_idle", at, 1, 24, 1.15f); Note("[a deep growl]", at); break; case EventKind.Slam: Play("slam", at, 1.2f, 60); Note("[the floor shakes]", at); break; case EventKind.ChargeReady: Play("brute_roar", at, 0.7f, 40, 0.85f); Note("[a deep growl]", at); break; case EventKind.ChargeGo: Play("brute_roar", at, 1.1f, 60); Note("[ROAR]", at); break; case EventKind.ChargeCrash: Play("slam", at, 1, 45, 1.1f); Play("pound", at, 1, 40); break;
                case EventKind.SporeBurst: Play("spore_burst", at, 1, 30); Note("[wet burst]", at); break; case EventKind.SporePatch: Play("hand_organic", at, 1, 16, 0.7f); Play("spore_burst", at, 0.35f, 14, 1.3f); break; case EventKind.GrowthUp: Play("turning", at, 0.7f, 22, 0.75f); Say("growth"); break;
                case EventKind.Stunned: if (c != Creature.None) Play("stunned", at, 0.9f, 30, c == Creature.Brute ? 0.7f : c == Creature.Stalker ? 1.15f : 0.95f); break; case EventKind.DoorJammed: Play("pound", at, 1, 30, 0.8f); Play("groan", at, 0.4f, 22, 1.5f); break;
                case EventKind.ItemTaken: Play("pickup", at, mine ? 0.55f : 0.4f, 9); break; case EventKind.ItemDropped: Play("pickup", at, 0.35f, 9, 0.85f); break; case EventKind.ItemThrown: Play("throw", at, 0.7f, 10); break;
                case EventKind.ItemLanded: float hit = Mathx.Clamp01(e.value / 8); Play("drop", at, 0.25f + 0.75f * hit, 30); Play(Hand((SurfaceType)Mathx.Clamp(e.extra, 0, 11)), at, 0.4f * hit + 0.1f, 22, 1.2f); break;
                case EventKind.ItemUsed: Play("device_ok", at, 0.4f, 12); break; case EventKind.DecoyBeep: Play("decoy_beep", at, 0.9f, 42); Note("[beeping]", at, 0.9f); break; case EventKind.FlareLit: Play("flare_start", at, 0.9f, 24); break; case EventKind.DetectorBlip: Carry(e, a); break;
                case EventKind.FlashBang: Play("flash", at, 1.4f, 80); if (Vec3.Distance(at, ear.head) < 6) { deaf = Math.Max(deaf, 1.6f); Flat("ringing", 0.6f); } Note("[BANG]", at); break;
                case EventKind.Injected: Play("inject", at, 0.8f, 10); break; case EventKind.Bandaged: Play("bandage", at, 0.8f, 10); break;
                case EventKind.DeviceUsed: Used(e); break; case EventKind.DeviceDenied: Play("device_no", at, 0.7f, 12); break; case EventKind.SocketWrong: Play("device_no", at, 0.9f, 18); Play("spark", at, 0.5f, 14); break; case EventKind.SocketFilled: Play("socket_in", at, 0.9f, 18); break;
                case EventKind.DoorHit: Play(Kind(e.target) == DeviceKind.Pane ? "hand_glass" : "pound", at, 0.55f + 0.45f * Mathx.Clamp01(e.value / 3), 42); Note("[pounding on a door]", at); break; case EventKind.DoorBroken: if (Kind(e.target) == DeviceKind.GrowthNode) Play("spore_burst", at, 0.8f, 26, 0.8f); else Play("doorbreak", at, 1.2f, 70); Note("[something gives way]", at); break; case EventKind.GlassBroken: Play("glass", at, 1.1f, 55); Note("[glass breaks]", at); break;
                case EventKind.GeneratorOn: Play("generator_start", at, 1, 40); break; case EventKind.LeverPulled: Play("switch", at, 1, 26); break;
                case EventKind.TaskDone: Sting("task"); if (state != null) { int left = Math.Max(0, state.goal - state.finished); Say(left == 1 ? "one_left" : left == 2 ? "two_left" : "done"); } break; case EventKind.TasksDone: if (state == null || state.mode != GameMode.Training) Say("all_done"); break; case EventKind.TaskOpened: Flat("ui_ok", 0.5f, 1, 0, Bus.Interface); break;
                case EventKind.ExtractionCalled: Play("power_up", at, 0.8f, 50); if (state == null || state.mode != GameMode.Training) Say("called", true); break; case EventKind.ExtractionOpen: Play("door", at, 1, 60, 0.7f); Say("open", true); break; case EventKind.ExtractionClosed: Play("doorbreak", at, 0.4f, 40, 0.7f); Say("closed", true); break;
                case EventKind.PowerOut: Flat("power_down", 0.8f); Say("dark"); break; case EventKind.PowerBack: Flat("power_up", 0.6f); Say("power"); break; case EventKind.Lockdown: if (mine || a != null) Play("door", at, 0.9f, 30, 0.8f); else Say("lockdown"); Play("lockdown_loop", at, 0.5f, 26); break; case EventKind.LockdownOver: if (time - lockSaid > 20) { lockSaid = time; Play("device_ok", at, 0.6f, 20); } break;
                case EventKind.GasLeak: Play("gas_burst", at, 1, 40); Say("gas"); break; case EventKind.GasOver: Say("gas_over"); break; case EventKind.Flood: Flat("groan", 0.6f, 0.8f); Say("flood"); break; case EventKind.FloodOver: Say("flood_over"); break; case EventKind.ElectricFault: Play("arc", at, 1, 36); Say("fault"); break; case EventKind.ArcFired: Play("arc", at, 1.1f, 40, 0.9f); Note("[a spark jumps]", at, 1); break; case EventKind.Alarm: Say("alarm"); break; case EventKind.Breach: Play("doorbreak", at, 1.1f, 80, 0.75f); Play(Roar(c), at, 0.9f, 60, 0.9f, 1.4f); Say("wall"); break;
                case EventKind.NoteFound: Flat("note_found", 0.8f); break; case EventKind.Noise: if (e.value > 1.5f) Play("hand_metal", at, 1, 34, 1.1f); break; case EventKind.Cough: if (mine) Flat("cough", 0.8f); else { Play("cough", at, 1, 30); Note("[cough]", at, 1.4f); } break;
                // ---- hide and seek
                case EventKind.Tagged: Play("strike", at, 1, 34, 1.1f); if (e.target == me) { Flat("sting_seen", 0.7f, 1.1f, 0, Bus.Music); Flat("grunt", 0.6f, 1.1f); } else { Play("grunt", at, 1, 40, 1.15f); Note("[somebody is caught]", at, 3); } break;
                case EventKind.Unmasked: Play(Roar((Creature)Mathx.Clamp(e.value, 1, 4)), at, 1, 60); Sting("outbreak"); break;
                case EventKind.KnackUsed: int slot = (int)(e.value + 0.5f); if (e.extra == 1) { if (slot == 0) { Play("stalker_leap", at, 0.9f, 32, 0.9f); Note("[a rush of steps]", at, 1.4f); } else if (slot == 2 && mine) Flat("howler_inhale", 0.35f, 1.4f); } else if (slot == 1) { Play("throw", at, 0.8f, 16, 0.8f); if (mine) Flat("grunt", 0.35f, 1.2f); } else if (mine) Flat(slot == 0 ? "mask_breath" : slot == 2 ? "ui_ok" : "distant", slot == 2 ? 0.4f : 0.5f, slot == 3 ? 1.5f : 1); break;
                case EventKind.KnackOver: if (mine) Flat("ui_slide", 0.35f, 0.8f, 0, Bus.Interface); break; case EventKind.Swept: Play("pulse", at, 0.95f, 26); Note("[a pulse goes out]", at, 1.4f); break; case EventKind.Mark: if (e.actor == me) Flat(e.extra == 3 ? "ui_count" : "detector_blip", 0.4f, e.extra == 0 ? 1.25f : 1); break;
                case EventKind.Lured: Play(rng.Chance(0.5f) ? "hand_metal" : rng.Chance(0.5f) ? "scratch" : "creak", at, 0.95f, 30); Note("[something moves]", at, 1.2f); break;
                case EventKind.Scored: if (mine && e.value >= 10) Flat(e.value >= 50 ? "award" : "ui_ok", 0.5f, 1.1f, 0, Bus.Interface); break; case EventKind.Secret: if (e.target >= 0) { Play("door", at, 1, 44, 0.6f); Note("[stone and metal grind]", at, 3); } else Sting("task"); break;
                // ---- a fight
                case EventKind.Shot: ItemKind gun = e.target >= 0 && state != null && e.target < state.items.Length ? state.items[e.target].kind : ItemKind.None; if (gun == ItemKind.FlareGun) { Play("flare_shot", at, 1.05f, 70); Note("[a shot]", at, 1.2f); } else if (gun == ItemKind.BoltGun) { Play("bolt_shot", at, 1.05f, 55); Note("[a heavy clank]", at, 1.2f); } else if (gun == ItemKind.Disperser) Play("disperse", at, 0.8f, 24); break;
                case EventKind.ShotHit: if ((Ammo)e.extra == Ammo.Shell) Play("flare_start", at, 0.8f, 34, 1.15f); if (e.target < 0) Play("bolt_hit", at, (Ammo)e.extra == Ammo.Bolt ? 1 : 0.45f, 46); else Play("bone", at, 0.9f, 30, 0.9f); break;
                case EventKind.SpellCast: switch (SpellInfo.Unpack(e.extra, out _)) { case Spell.Missiles: Play("spell_missiles", at, 0.9f, 40); Note("[a chime, and three rushes of air]", at, 1.2f); break; case Spell.Vortex: Play("spell_vortex", at, 1, 45); Note("[a whirl begins to turn]", at, 1.6f); break; case Spell.Hands: Play("spell_hands", at, 1, 36); Note("[voices from the floor]", at, 1.6f); break; case Spell.Chains: Play("spell_chains", at, 1, 55); Note("[lightning]", at, 1.2f); break; default: Play("spell_barrier", at, 1, 38); Note("[a bell, very low]", at, 1.6f); break; } break;
                case EventKind.SpellHit: if (e.extra == (int)Spell.Missiles) Play("spell_hit", at, 0.8f, 34); else if (e.extra == (int)Spell.Barrier) Play("barrier_hit", at, 0.8f, 26); else if (e.extra == (int)Spell.Chains && e.value >= 0) Play("zap", at, 0.6f, 26); break;
                case EventKind.SpellOver: if (e.extra == (int)HazardKind.Vortex) { Play("vortex_burst", at, 1.15f, 65); Note("[fire and ice meet]", at, 1.6f); } else Play("spell_over", at, 0.7f, 22); break; case EventKind.SpellTurned: Play("spell_turn", at, 0.6f, 8, 1 + 0.12f * e.extra); break;
                case EventKind.WandOut: case EventKind.WandAway: case EventKind.ArtCharge: case EventKind.ArtCast: case EventKind.ArtHit: case EventKind.ArtFall: case EventKind.ArtOver: case EventKind.ArtReaction: Cast_(e, me); break;
                case EventKind.Dry: Play("dry", at, 0.7f, 9); break; case EventKind.Loaded: Play("load", at, 0.8f, 12); break; case EventKind.Opened: Play(e.value > 0.5f ? "breech_open" : "breech_shut", at, 0.75f, 14); break; case EventKind.Stowed: Play("pickup", at, 0.45f, 8, 1.2f); if (e.extra == (int)ItemKind.Staff) Play("wand_away", at, 0.5f, 10, 0.8f); break; case EventKind.Recharged: Play("recharge", at, 0.7f, 16); break;
                case EventKind.PulseWave: Play("pulse_shot", at, 1.1f, 60); Note("[a deep pulse]", at); break;
                case EventKind.Zap: if (e.target < 0 && e.extra < 1000) Play("baton_on", at, 0.55f, 14); else { Play("zap", at, 0.95f, 34); Note("[a shock]", at, 1); } break;
                case EventKind.Swung: Play("throw", at, 0.35f + 0.3f * Mathx.Clamp01(e.value / 6), 10, 0.85f); break; case EventKind.Ignited: Play("flare_start", at, 0.9f, 34, 0.8f); Note("[it is burning]", at); break;
                case EventKind.Wounded:
                    Harm harm = (Harm)(e.extra >> 4); float bad = Mathx.Clamp01(e.value / 45); if (harm == Harm.Fire || harm == Harm.Chem) { if (e.value > 12 && c != Creature.None) Play(Call(c) + "_pain", at, 0.7f, 30, Deep(a)); break; } if (harm != Harm.Shock && harm != Harm.Pulse) { Play("flesh", at, 0.45f + 0.55f * bad, 28); if ((HitZone)(e.extra & 15) == HitZone.Head || bad > 0.6f) Play("bone", at, 0.4f + 0.5f * bad, 26); }
                    if (e.value > 5 && time - cried > 0.5f && c != Creature.None && a.life == Life.Active) { cried = time; Play(Call(c) + "_pain", a.pose.head, 0.5f + 0.5f * bad, 38, Deep(a) * (1.1f - 0.2f * bad)); if (bad > 0.25f) Note("[it cries out]", at, 1.4f); } break;
                case EventKind.Interrupted: Play("stunned", at, 0.7f, 30, Deep(a) * 1.15f); break; case EventKind.Crippled: Play("bone", at, 1, 34, 0.8f); Note("[bone gives way]", at); break; case EventKind.LimbLost: Play("limb_off", at, 1, 36); Note("[something tears off]", at); break;
                case EventKind.Enraged: Play(Roar(c), at, 0.95f, 60, Deep(a) * 0.9f); Note("[it is furious]", at); break; case EventKind.Fled: Play(Call(c) + "_pain", at, 0.7f, 34, Deep(a) * 1.15f); Note("[it draws back]", at); break;
                case EventKind.Died: Play("dead_" + Call(c), at, 1.05f, 62, Deep(a)); Note(c switch { Creature.Howler => "[its last cry dies away]", Creature.Spore => "[it bursts]", Creature.Stalker => "[joints cracking, then nothing]", _ => "[something huge comes down]" }, at, 3); break;
                case EventKind.LastSurvivor: Sting("last"); Say("last"); break; case EventKind.TimeWarning: Say(e.value > 100 ? "three_minutes" : e.value > 45 ? "sixty" : e.value > 20 ? "thirty" : "ten"); break;
            }
        }
        static float Pitch(string look) => look switch { "drum" => 0.7f, "fridge" => 0.85f, "oven" => 1.05f, "drawer" => 1.2f, "panel" => 0.8f, "hatch" => 0.75f, "machine" => 0.95f, "cupboard" => 1.15f, _ => 1 };
        float lockSaid = -99;
        float cried = -9; static float Deep(Actor a) => a == null ? 1 : a.creature == Creature.Origin ? 0.6f : a.creature == Creature.Warden ? 0.85f * Breed.Of(a.variant).voice : a.Infected ? Breed.Of(a.variant).voice : 1;
        static string Roar(Creature c) => c switch { Creature.Howler => "howler_scream", Creature.Brute => "brute_roar", Creature.Warden => "brute_roar", Creature.Origin => "howler_scream", Creature.Spore => "spore_burst", _ => "stalker_leap" };
        DeviceKind Kind(int device) => place != null && device >= 0 && device < place.level.devices.Count ? place.level.devices[device].kind : DeviceKind.Door;
        /// <summary>The detector is held by somebody: only they and those next to them hear it tick; a find rings from its own place in the picture, not in the room.</summary>
        void Carry(in GameEvent e, Actor a) { if (state == null || e.target < 0 || e.target >= state.items.Length) return; Item it = state.items[e.target]; Vec3 at = it.where == ItemWhere.Held && it.holder >= 0 ? state.actors[it.holder].pose.Hand(it.hand) : it.position; Play(e.value > 0.5f ? "detector_blip" : "detector_tick", at, 0.8f, 9, e.value > 0.5f ? 1.3f - 0.05f * Math.Min(10, Vec3.Distance(e.position, at)) : 1); }
        void Used(in GameEvent e)
        {
            switch (Kind(e.target)) { case DeviceKind.Valve: Play("valve", e.position, 0.9f, 24); break; case DeviceKind.Crank: break; case DeviceKind.Breaker: Play("switch", e.position, 0.7f, 20, 1.2f); break; case DeviceKind.Button: Play("ui_press", e.position, 1, 10); Play("device_ok", e.position, 0.4f, 12); break; case DeviceKind.HoldPad: Play("detector_blip", e.position, 0.7f, 12, 0.8f); break; case DeviceKind.Cabinet: if (place.level.devices[e.target].look == "") Play("pickup", e.position, 0.8f, 14, 0.7f); break; }
        }

        // ---- every frame

        /// <param name="seat">Whose ears these are: the number of the actor, or -1.</param>
        public void Update(in Ear e, MatchState s, int seat, float dt)
        {
            time += dt; ear = e; state = s; me = seat; deaf = Math.Max(0, deaf - dt); for (int i = captions.Count - 1; i >= 0; i--) if ((captions[i].left -= dt) <= 0) captions.RemoveAt(i);
            if (place != null) { Room(dt); if (s != null && !paused) { Machines(dt); Others(dt); } } if (!paused) { Myself(dt); Judge(dt); } Play(dt); if (!paused || voice != null) Speak(dt); duck = Mathx.MoveTowards(duck, Speaking ? 0.55f : 1, dt * 1.5f); Mix(dt);
        }

        void Room(float dt)
        {
            Room r = place.level.RoomAt(ear.head); if (r == null) return; Echo += (r.echo - Echo) * Mathx.Clamp01(dt * 3); bool on = state == null || state.Powered(r.zone);
            string bed = r.style switch { RoomStyle.Duct => "room_duct", RoomStyle.Tunnel => "room_tunnel", RoomStyle.Overgrown => "room_growth", RoomStyle.Reactor => on ? "room_reactor" : "room_dark", RoomStyle.Garden => "room_growth", RoomStyle.Core => "room_reactor", RoomStyle.Ward => on ? "room_lab" : "room_dark", RoomStyle.Lab => on ? "room_lab" : "room_dark", RoomStyle.Cold => on ? "room_lab" : "room_dark", _ => on ? "room_facility" : "room_dark" };
            Keep(bed, bed, default, 0.5f, 1, 1, true); float speed = ear.velocity.Length; if (speed > 2.5f) Keep("wind", "wind_loop", default, Mathx.Clamp01((speed - 2.5f) / 7) * 0.55f, 1, 0.85f + speed * 0.03f, true);
            Vec3 best = default; float near = 14; foreach (WaterVolume w in place.world.water) { Vec3 p = new Vec3(Mathx.Clamp(ear.head.x, w.min.x, w.max.x), w.level, Mathx.Clamp(ear.head.z, w.min.z, w.max.z)); float d = Vec3.Distance(p, ear.head); if (w.level > w.min.y + 0.05f && d < near) { near = d; best = p; } } if (near < 14) Keep("water", "water_loop", best, 0.45f + (state?.flood ?? 0) * 0.4f, 14);
            if (state == null || state.phase == MatchPhase.Lobby) { if (Chance(dt, 40)) Play("groan", Around(16), 0.35f, 40); return; }
            if (state.phase == MatchPhase.Results || paused) return; if (solo != null && (!solo.director.ambient || Telling)) return; if (Chance(dt, on ? 34 : 22)) Play(rng.Chance(0.6f) ? "groan" : "vent", Around(14), 0.55f, 34); if (Tension < 0.35f && Chance(dt, 48)) Play("distant", Around(22), 0.8f, 60);
            bool damp = near < 14 || r.style == RoomStyle.Tunnel || r.style == RoomStyle.Overgrown; if (Chance(dt, damp ? 5 : on ? 60 : 16)) Play("drip", Around(rng.Range(3f, 9f)), 0.45f, 20); if (Chance(dt, on ? 70 : 36)) Play("creak", Around(rng.Range(8f, 16f)), 0.45f, 34);      // water finds its way, and the building settles
        }
        bool Chance(float dt, float every) => rng.Value() < dt / every;
        Vec3 Around(float r) { float a = rng.Range(0, Mathx.Tau); return ear.head + new Vec3((float)Math.Sin(a) * r, rng.Range(-2f, 4f), (float)Math.Cos(a) * r); }

        float[] doors = new float[0], doorQuiet = new float[0]; bool doorsKnown;
        void Machines(float dt)
        {
            int n = Math.Min(doors.Length, state.devices.Length);
            for (int i = 0; i < n; i++)
            {
                DeviceDef d = place.level.devices[i]; DeviceNow s = state.devices[i]; float v = s.value, was = doors[i]; doors[i] = v; doorQuiet[i] -= dt; if (!doorsKnown) continue; bool moving = Math.Abs(v - was) > 1e-4f; if (d.kind != DeviceKind.Crank && !moving && d.kind != DeviceKind.Socket) continue; if (Vec3.Distance(d.position, ear.head) > 40) continue;
                switch (d.kind)
                {
                    case DeviceKind.Door: case DeviceKind.Shutter: if (doorQuiet[i] <= 0) { doorQuiet[i] = 1.1f; Play("door", d.position, 0.8f, 30, d.kind == DeviceKind.Shutter ? 0.78f : 1); } break;
                    case DeviceKind.Cabinet:
                        if (d.look == "") break; float quick = Math.Abs(v - was) / Math.Max(dt, 0.004f); if (doorQuiet[i] <= 0 && quick > 0.05f) { bool cloth = d.look == "curtain" || d.look == "sheet" || d.look == "vines"; doorQuiet[i] = cloth ? 0.75f : 1; Play("hide_" + d.look, d.position, Mathx.Clamp(0.25f + quick * 0.22f, 0.25f, 0.95f), cloth ? 10 : 20, v < was ? 0.94f : 1.03f); if (quick > 1.2f) Note(cloth ? "[cloth is pulled]" : "[something is opened]", d.position, 1.2f); }
                        if (v <= 0.01f && was > 0.01f) Play("hide_shut", d.position, d.look == "curtain" || d.look == "sheet" || d.look == "vines" ? 0 : Mathx.Clamp(0.3f + quick * 0.15f, 0.3f, 0.9f), 18, Pitch(d.look)); break;
                    case DeviceKind.BlastDoor: Keep("blast" + i, "door_motor", d.position, 0.9f, 38, 0.8f); if (doorQuiet[i] <= 0) { doorQuiet[i] = 6; Play("door", d.position, 1, 44, 0.6f); } break; case DeviceKind.Platform: if (Math.Abs(v - was) > dt * 0.05f) Keep("raft" + i, "water_loop", d.position, 0.5f, 14, 0.8f); break;
                    case DeviceKind.Crank: if (v > was + 1e-4f && !s.Has(DeviceFlags.Done)) doorQuiet[i] = 0.25f; if (doorQuiet[i] > 0) Keep("crank" + i, "crank_loop", d.position, 0.9f, 28, 0.9f + v * 0.35f); if (s.Has(DeviceFlags.Done)) Keep("gen" + i, "generator_loop", d.position, 0.5f, 20); break;
                    case DeviceKind.HoldPad: if (v > was && v < 1) Keep("pad" + i, "door_motor", d.position, 0.15f + v * 0.2f, 10, 1.4f + v); break;
                }
            }
            foreach (Item it in state.items) if (it.kind == ItemKind.Baton && it.where == ItemWhere.Held && it.holder >= 0 && (it.mode & Match.ModeLive) != 0) Keep("baton" + it.index, "baton_loop", state.actors[it.holder].pose.Hand(it.hand), 0.42f, 13);
            doorsKnown = true;
            Weaves_(state);
            foreach (Hazard h in state.hazards) switch (h.kind)
            {
                case HazardKind.Vortex: Keep("whirl" + h.index, "vortex_loop", h.position + Vec3.Up, 0.95f, 40); break; case HazardKind.Grasp: Keep("grasp" + h.index, "hands_loop", h.position + Vec3.Up * 0.4f, 0.8f, 24); break; case HazardKind.Ward: Keep("ward" + h.index, "barrier_loop", h.position + Vec3.Up, 0.6f, 20); break;
                case HazardKind.Gas: Keep("gas" + h.index, "gas_loop", h.position, 0.7f, 22); break; case HazardKind.SporeCloud: Keep("cloud" + h.index, "gas_loop", h.position, 0.3f, 12, 0.6f); break; case HazardKind.Alarm: Keep("alarm" + h.index, "siren_loop", h.position, 0.8f, 60); break; case HazardKind.Fire: Keep("fire" + h.index, "flare_loop", h.position, 0.9f, 24, 0.55f); break; case HazardKind.Arc: if (h.radius > 0.5f) Keep("arc" + h.index, "arc_loop", h.position, 0.9f, 24); break;
            }
            foreach (Item it in state.items) if (it.active && it.kind == ItemKind.Flare && it.where != ItemWhere.Gone) Keep("flare" + it.index, "flare_loop", it.where == ItemWhere.Held && it.holder >= 0 ? state.actors[it.holder].pose.Hand(it.hand) : it.position, 0.6f, 14);
            if (state.called && state.extraction >= 0) { Vec3 p = place.level.extractions[state.extraction].call; Keep("lift", "lift_loop", p, 0.9f, 60); if (state.callTimer < 12) Keep("liftbell", "lockdown_loop", p, 0.4f, 40, 0.8f); } if (state.doorsOpen && state.extraction >= 0) Keep("liftbell", "lockdown_loop", place.level.extractions[state.extraction].call, 0.35f, 40);
        }

        // ---- other bodies: they touch the world too

        sealed class Steps { public Vec3 left, right; public bool on0, on1; public float quiet, call = 3; }
        readonly Dictionary<int, Steps> hands = new Dictionary<int, Steps>();
        void Others(float dt)
        {
            foreach (Actor a in state.actors)
            {
                if (!a.InPlay || a.index == me) continue; if (!hands.TryGetValue(a.index, out Steps s)) hands[a.index] = s = new Steps { left = a.pose.left, right = a.pose.right, call = rng.Range(1f, 5f) }; float far = Vec3.Distance(a.pose.head, ear.head); s.quiet -= dt; if (far > 32) { s.left = a.pose.left; s.right = a.pose.right; continue; }
                for (int h = 0; h < 2; h++)
                {
                    Vec3 p = a.pose.Hand(h), was = h == 0 ? s.left : s.right; bool touched = h == 0 ? s.on0 : s.on1; float speed = Vec3.Distance(p, was) / Math.Max(dt, 1e-3f); float d = place.world.Distance(p, 0.16f, out Solid solid, out _, ColliderFlags.Minor); bool on = solid != null && d < (touched ? 0.12f : 0.085f);
                    if (on && !touched && s.quiet <= 0 && speed > 0.5f && speed < 25) { s.quiet = 0.09f; bool heavy = a.creature == Creature.Brute || a.creature == Creature.Warden || a.creature == Creature.Origin; float v = Mathx.Clamp01(speed / 7); Play(Hand(solid.surface), p, (heavy ? 0.6f : 0.25f) + 0.6f * v, heavy ? 34 : a.creature == Creature.Stalker ? 15 : 22, heavy ? 0.7f : a.creature != Creature.None ? 0.85f : 1); if (heavy) Play("land", p, 0.35f + 0.5f * v, 34, 0.8f); else if (a.Infected && a.creature == Creature.Spore) Play("hand_organic", p, 0.3f, 14); }
                    if (h == 0) { s.left = p; s.on0 = on; } else { s.right = p; s.on1 = on; }
                }
                if (a.burn > 0) Keep("burn" + a.index, "burn_loop", a.pose.Chest, 0.8f, 22);
                if (a.Up && a.Infected && a.creature != Creature.None && a.act != Act.Stunned && a.Kin != Variant.Mimic && !(a.Kin == Variant.Lurker && a.pose.velocity.Length < 0.3f) && (s.call -= dt * (1 + Chase)) <= 0) { s.call = rng.Range(3.5f, 9f) * (a.Kin == Variant.Crawler ? 0.35f : 1); if (a.Kin == Variant.Crawler) { Play("crawl", a.pose.head, 0.8f, 26, 1.1f); if (far < 18) Note("[many hands, running]", a.pose.head); } else Play(Call(a.creature) + "_idle", a.pose.head, a.hidden > 0.6f ? 0.18f : 0.8f, a.creature == Creature.Brute ? 30 : 20, Deep(a)); if (a.hidden < 0.6f && far < 16) Note(a.creature switch { Creature.Stalker => "[clicking]", Creature.Howler => "[rattling breath]", Creature.Brute => "[heavy grunting]", _ => "[bubbling]" }, a.pose.head); }
                if (a.life == Life.Downed && (s.call -= dt) <= 0) { s.call = rng.Range(3f, 6f); Play("grunt", a.pose.head, 0.5f, 16, 0.9f); Play("cough", a.pose.head, 0.4f, 16, 0.9f, 0.7f); }
            }
        }

        // ---- one's own body

        float heart, exertion;
        void Myself(float dt)
        {
            Actor a = state != null && me >= 0 ? state.actors[me] : null; float speed = ear.velocity.Length; exertion = Mathx.Clamp01(exertion + ((speed > 3.5f ? 0.10f : -0.07f)) * dt); if (a == null || !a.InPlay || state.phase == MatchPhase.Lobby || state.phase == MatchPhase.Results) { Fear = Mathx.MoveTowards(Fear, 0, dt); return; }
            float hurt = a.life == Life.Downed ? 1 : Mathx.Clamp01((55 - a.health) / 45), want = a.Survivor ? Math.Max(Tension * Tension * 0.9f, Math.Max(Chase, Math.Max(hurt * 0.8f, a.infection))) : 0; Fear = Mathx.MoveTowards(Fear, want, dt * (want > Fear ? 0.8f : 0.12f));
            if (a.Survivor)
            {
                if (Fear > 0.25f || hurt > 0.1f) { heart -= dt * Mathx.Lerp(1.1f, 2.5f, Math.Max(Fear, hurt)); if (heart <= 0) { heart = 1; Flat("heart", 0.25f + 0.6f * Math.Max(Fear, hurt)); } } float puff = Math.Max(Fear * 0.7f, Math.Max(exertion * 0.8f, hurt * 0.6f)); if (puff > 0.12f && a.Up) Keep("breath", "mask_breath", default, puff * 0.55f, 1, 0.9f + 0.28f * puff, true); if (a.infection > 0.15f) Keep("lungs", "spores_in_lungs", default, a.infection * 0.6f, 1, 1, true);
            }
        }

        // ---- the score

        static readonly string[] Score = { "calm", "lonely", "near", "dread", "chase_drums", "chase_bass", "chase_high", "hunter", "hunger", "last", "escape", "menu", "lobby" }; readonly Dictionary<string, float> stems = new Dictionary<string, float>(); float scoreTime, lastSting, chaseFor;
        /// <summary>How many others stand in the holding area. It sounds different when one is alone.</summary>
        public int company;
        void Sting(string name) { Flat("sting_" + name, 0.85f, 1, 0, Bus.Music); }

        /// <summary>How bad is it? From how near the next danger is as sound goes, and whether it is coming.</summary>
        void Judge(float dt)
        {
            Actor a = state != null && me >= 0 ? state.actors[me] : null; float close = 0; bool hunted = false;
            if (a != null && a.InPlay && place != null && (state.phase == MatchPhase.Hunt || state.phase == MatchPhase.Extraction || state.phase == MatchPhase.HeadStart))
                foreach (Actor o in state.actors)
                {
                    if (!o.Up || o == a || o.team == a.team || o.team == Team.None || o.Masked || a.Masked) continue; float d = Vec3.Distance(o.pose.head, ear.head); if (d > 26) continue; if (d > 3) d = place.acoustics.Distance(o.pose.head, ear.head, 30); if (o.hidden > 0.6f && a.Survivor) d += 8; close = Math.Max(close, Mathx.Clamp01(1 - (d - 3) / 19)); if (d > 15) continue; if (!place.world.CanSee(o.pose.head, ear.head)) continue;
                    Actor hunter = a.Survivor ? o : a; Vec3 to = a.Survivor ? ear.head - o.pose.head : o.pose.head - ear.head; if (Vec3.Dot(hunter.pose.velocity, to.Normalized) > 1.6f || hunter.act != Act.None && hunter.act != Act.Stunned) hunted = true;
                }
            if (solo != null && a != null)
            {   // whoever is alone is told by the one who leads it: the score never gives away what the player cannot know
                Dread d = solo.director.Dread; close = Math.Min(close, 0.7f) * 0.6f + 0.4f * (d switch { Dread.Calm => 0, Dread.Relief => 0, Dread.Unease => 0.35f, Dread.Suspicion => 0.6f, Dread.Threat => 0.85f, _ => 1 }); if (d == Dread.Calm || d == Dread.Relief) close = Math.Min(close, 0.25f); hunted = d == Dread.Chase || hunted && d == Dread.Hunt; if (solo.Result != Outcome.None) { close = 0; hunted = false; }
            }
            Tension += (close - Tension) * Mathx.Clamp01(dt * (close > Tension ? 1.6f : 0.35f)); if (hunted) { if (Chase < 0.15f && time - lastSting > 28 && a.Survivor) { lastSting = time; Sting("seen"); } calmFor = 0; Chase = Mathx.MoveTowards(Chase, 1, dt * 1.6f); } else { calmFor += dt; if (calmFor > 4.5f) Chase = Mathx.MoveTowards(Chase, 0, dt * 0.25f); } chaseFor = Chase > 0.6f ? chaseFor + dt : 0;
        }
        void Play(float dt)
        {
            scoreTime += dt; Actor a = state != null && me >= 0 ? state.actors[me] : null; MatchPhase phase = state?.phase ?? MatchPhase.Lobby; float Rise(float lo, float hi) => Mathx.Smooth(Mathx.Clamp01((Tension - lo) / (hi - lo))); float W(string n)
            {
                if (phase == MatchPhase.Lobby) return n == "menu" ? (company == 0 ? 0.8f : 0) : n == "lobby" ? (company > 0 ? 0.75f : 0) : 0; if (phase == MatchPhase.Results) return n == "calm" ? 0.35f : 0; if (state.mode == GameMode.Training) return n == "calm" ? 0.5f : n == "near" ? Rise(0.3f, 0.8f) * 0.5f : n == "hunter" && a != null && a.Infected ? 0.6f : 0; bool prey = a == null || a.Survivor, out_ = state.doorsOpen || state.called && state.callTimer < 14; bool last = solo == null && prey && a != null && a.Up && state.Count(o => o.Survivor && o.InPlay) == 1 && (state.mode == GameMode.HideSeek ? state.Count(o => o.used) > 2 : state.Count(o => o.Infected) > 1);
                if (a != null && !a.InPlay) return n == "calm" ? 0.6f : n == "last" ? 0.35f : 0;
                switch (n)
                {
                    case "calm": return prey ? 0.75f * (1 - 0.6f * Chase) : 0.35f; case "lonely": return prey && !last && !out_ ? 0.7f * (1 - Rise(0.05f, 0.4f)) * (1 - Chase) : 0; case "near": return prey ? Rise(0.22f, 0.65f) * 0.8f * (1 - 0.7f * Chase) : 0; case "dread": return prey ? Rise(0.45f, 0.9f) * 0.7f * (1 - 0.5f * Chase) : 0;
                    case "chase_drums": return out_ ? 0 : Chase * (prey ? 0.85f : 0.6f); case "chase_bass": return Chase * (prey ? 0.7f : 0.45f); case "chase_high": return prey && !out_ ? Mathx.Clamp01(chaseFor / 5) * 0.65f : 0; case "hunter": return prey ? 0 : 0.8f * (1 - 0.4f * Chase); case "hunger": return prey ? 0 : Rise(0.3f, 0.8f) * 0.8f; case "last": return last && !out_ ? 0.8f * (1 - 0.7f * Chase) : 0; case "escape": return out_ ? 0.8f : 0; default: return 0;
                }
            }
            foreach (string n in Score) { float want = W(n), now = stems[n]; now = Mathx.MoveTowards(now, want, dt * (want > now ? (n.StartsWith("chase", StringComparison.Ordinal) ? 1.4f : 0.45f) : 0.22f)); stems[n] = now; if (now > 0.004f) Keep("music_" + n, "music_" + n, default, now, 1, 1, true, Bus.Music, scoreTime); }
        }
        public float Stem(string name) => stems.TryGetValue(name, out float v) ? v : 0;
    }
}
