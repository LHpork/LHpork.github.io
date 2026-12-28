using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Outbreak.Simulation;

namespace Outbreak.Tests
{
/// <summary>What is heard: every sound that is asked for exists, walls and doors dull what is behind them, and the score follows the danger.</summary>
public class SoundTests
{
    static SoundBank Bank() => SoundBank.Parse(File.ReadAllText(Path.Combine(Baked.Resources, "Sound", "bank.txt")));

    [Test] public void The_Bank_Is_Whole()
    {
        SoundBank b = Bank(); Assert.That(b.clips.Count, Is.GreaterThan(250)); foreach (var c in b.clips.Values) Assert.IsTrue(File.Exists(Path.Combine(Baked.Resources, "Sound", c.name + ".ogg")), c.name); foreach (string l in SoundDirector.Lines.Keys) Assert.IsTrue(b.Has("pa_" + l), l); for (int i = 0; i <= (int)Lesson.Lift; i++) Assert.IsTrue(b.Has("lesson_" + i), "lesson " + i);
        foreach (SurfaceType s in Enum.GetValues(typeof(SurfaceType))) Assert.IsTrue(b.Has(SoundDirector.Hand(s)), s.ToString()); var score = b.clips.Values.Where(c => c.name.StartsWith("music_") && c.name != "music_menu").ToList(); foreach (var c in score) Assert.That(c.seconds, Is.EqualTo(score[0].seconds).Within(0.001f), "layers of the score must stay together: " + c.name);
    }

    [Test] public void A_Trolley_Rolls_A_Case_Scrapes_And_The_Building_Drips_And_Creaks()
    {
        SoundBank b = Bank(); foreach (string s in new[] { "cart", "drag", "drip", "creak" }) Assert.IsTrue(b.Has(s), s); var m = new Match(new MatchRules { events = false }, null, 21); m.Join(0, "ME", false); m.Begin(new int[0]); m.state.phase = MatchPhase.Hunt; var d = new SoundDirector(b, new Settings(), 21); d.Enter(m.place); Actor me = m.state.actors[0]; var heard = new HashSet<string>(); int last = 0;
        for (float t = 0; t < 300; t += 0.1f) { d.Update(new Ear { head = me.pose.head, turn = Quat.Identity }, m.state, 0, 0.1f); foreach (SoundVoice v in d.voices) if (v.serial > last) { last = v.serial; heard.Add(v.clip.group); } } Assert.That(heard, Has.Member("creak")); Assert.That(heard, Has.Member("drip")); Assert.That(d.Missing, Is.Empty);
    }

    [TestCase(11u, 0)] [TestCase(12u, 3)] [TestCase(13u, 6)] public void A_Whole_Match_Can_Be_Heard(uint seed, int who)
    {
        var m = new Match(new MatchRules(), null, seed); for (int i = 0; i < 8; i++) m.Join(i, "S" + i, true); m.Begin(new[] { 6 }); var d = new SoundDirector(Bank(), new Settings(), seed); d.Enter(m.place); int most = 0, played = 0, captions = 0; float loudest = 0, tension = 0, chase = 0; var heard = new HashSet<string>(); int last = 0; float worst = 0; var level = new double[4]; int ticks = 0;
        for (int f = 0; f < 30 * 620 && !(m.state.phase == MatchPhase.Results && m.state.phaseTime < 10); f++)
        {
            m.events.Clear(); m.Step(1 / 30f); Actor a = m.state.actors[who]; foreach (GameEvent e in m.events) if (e.audience < 0 || e.audience == who) d.Event(e); if (f % 3 != 0) continue; d.Update(new Ear { head = a.pose.head, velocity = a.pose.velocity, turn = a.pose.headRot }, m.state, who, 0.1f); float sum = 0;
            foreach (SoundVoice v in d.voices) { Assert.IsTrue(!float.IsNaN(v.gain) && v.seems.IsFinite && v.muffle >= 0 && v.muffle <= 1, v.clip.name); if (v.serial > last) { last = v.serial; played++; heard.Add(v.clip.group); } sum += v.gain * v.gain * v.clip.rms * v.clip.rms; level[v.bus == Bus.Music ? 0 : v.clip.name.StartsWith("room_") ? 1 : v.clip.name.StartsWith("hand_") ? 2 : 3] += v.gain * v.gain * v.clip.rms * v.clip.rms; loudest = Math.Max(loudest, v.gain); } ticks++; worst = Math.Max(worst, (float)Math.Sqrt(sum)); most = Math.Max(most, d.voices.Count); captions = Math.Max(captions, d.captions.Count); tension = Math.Max(tension, d.Tension); chase = Math.Max(chase, d.Chase);
        }
        TestContext.WriteLine($"{played} sounds, {heard.Count} different, {most} at once, loudest {loudest:0.00}, together {worst:0.00}, tension {tension:0.00}, chase {chase:0.00}"); TestContext.WriteLine("dB: music, room, hands, the rest  " + string.Join("  ", level.Select(x => (10 * Math.Log10(x / ticks + 1e-9)).ToString("0")))); TestContext.WriteLine(string.Join(" ", heard.OrderBy(x => x)));
        Assert.That(d.Missing, Is.Empty); Assert.That(most, Is.LessThan(SoundDirector.MostVoices + 14)); Assert.That(heard.Count, Is.GreaterThan(45)); foreach (string must in new[] { "hand_concrete", "hand_metal", "door" }) Assert.That(heard, Has.Member(must)); if (who != 6) Assert.That(heard.Any(h => h.EndsWith("_idle")), "creatures are heard"); Assert.That(worst, Is.LessThan(0.3f), "it must not overload"); Assert.That(loudest, Is.LessThan(1.5f)); Assert.That(captions, Is.InRange(1, 7)); Assert.That(tension, Is.GreaterThan(0.4f));
    }

    [Test] public void A_Closed_Door_Dulls_What_Is_Behind_It()
    {
        var m = new Match(new MatchRules(), null, 4); for (int i = 0; i < 8; i++) m.Join(i, "S" + i, true); m.Begin(new[] { 1 }); LevelDef l = m.level; int tried = 0;
        foreach (Portal p in l.portals)
        {
            if (p.device < 0 || l.devices[p.device].kind != DeviceKind.Door || p.vertical) continue; Vec3 n = p.size.x < p.size.z ? Vec3.Right : Vec3.Forward; Vec3 a = p.center + n * 1.4f, b = p.center - n * 1.4f; if (l.RoomAt(a) == null || l.RoomAt(a) == l.RoomAt(b)) continue; int others = l.portals.Count(q => q != p && (q.a == p.a && q.b == p.b || q.a == p.b && q.b == p.a)); if (others > 0) continue;
            float[] gain = new float[2], dull = new float[2]; for (int open = 0; open < 2; open++) { foreach (DeviceNow d in m.state.devices) d.value = d.index == p.device ? open : 0; m.place.Follow(m.state, true); var s = new SoundDirector(Bank(), new Settings()); s.Enter(m.place); s.Update(new Ear { head = a, turn = Quat.Identity }, m.state, -1, 0.01f); s.Hear(b, 30, out gain[open], out dull[open], out _); }
            tried++; Assert.That(gain[0], Is.LessThan(gain[1] * 0.75f), l.devices[p.device].name); Assert.That(dull[0], Is.GreaterThan(dull[1] + 0.15f), l.devices[p.device].name);
        }
        Assert.That(tried, Is.GreaterThan(5));
    }

    [Test] public void The_Score_Follows_The_Danger()
    {
        var m = new Match(new MatchRules { events = false }, null, 9); m.Join(0, "ME", false); m.Join(1, "IT", false); m.Join(2, "FAR", false); m.Begin(new[] { 1 }); var d = new SoundDirector(Bank(), new Settings()); d.Enter(m.place); Actor me = m.state.actors[0], it = m.state.actors[1]; m.state.phase = MatchPhase.Hunt; it.team = Team.Infected; it.life = Life.Active; it.creature = Creature.Brute; Vec3 home = me.pose.head;
        void For(float seconds, Vec3 at, Vec3 v) { it.pose = Pose.At(at, 0); it.pose.velocity = v; for (float t = 0; t < seconds; t += 1 / 30f) d.Update(new Ear { head = home, turn = Quat.Identity }, m.state, 0, 1 / 30f); }
        For(12, home + Vec3.Down * 900, Vec3.Zero); Assert.That(d.Stem("calm"), Is.GreaterThan(0.6f)); Assert.That(d.Stem("chase_drums"), Is.LessThan(0.01f)); foreach (string must in new[] { "music_calm", "room_" }) Assert.That(d.voices.Where(v => v.clip.name.StartsWith(must)).Sum(v => v.gain), Is.GreaterThan(0.05f), must + " can be heard"); Vec3 near = home; foreach (Vec3 way in new[] { Vec3.Forward, Vec3.Forward * -1, Vec3.Right * -1, Vec3.Right }) if (m.place.world.CanSee(home, home + way * 5)) near = home + way * 5; Assert.That(near, Is.Not.EqualTo(home));
        For(3, near, (home - near).Normalized * 4); Assert.That(d.Chase, Is.GreaterThan(0.9f)); Assert.That(d.Stem("chase_drums"), Is.GreaterThan(0.6f)); Assert.That(d.Fear, Is.GreaterThan(0.5f)); For(20, home + Vec3.Down * 900, Vec3.Zero); Assert.That(d.Chase, Is.LessThan(0.05f)); Assert.That(d.Stem("calm"), Is.GreaterThan(0.6f)); Assert.That(d.Missing, Is.Empty);
    }

    [Test] public void The_Announcer_Speaks_One_Line_At_A_Time_And_It_Can_Be_Read()
    {
        var d = new SoundDirector(Bank(), new Settings()); d.Say("lockdown"); d.Say("gas"); d.Say("gas"); int both = 0; var said = new List<string>();
        for (float t = 0; t < 16; t += 0.05f) { d.Update(new Ear { turn = Quat.Identity }, null, -1, 0.05f); int n = d.voices.Count(v => v.clip.name.StartsWith("pa_") && v.clip.name != "pa_chime" && v.delay <= 0 && v.age < v.clip.seconds); both = Math.Max(both, n); foreach (Caption c in d.captions) if (!said.Contains(c.text)) said.Add(c.text); }
        Assert.That(both, Is.EqualTo(1)); Assert.That(said, Is.EqualTo(new[] { SoundDirector.Lines["lockdown"], SoundDirector.Lines["gas"] })); Assert.That(d.Missing, Is.Empty);
    }

    // ---- speech

    /// <summary>Something like a voice: a buzz whose colour and loudness change.</summary>
    static float[] Speech(int rate, float seconds, float level = 0.12f) { var a = new float[(int)(rate * seconds)]; var r = new Rng(3); for (int i = 0; i < a.Length; i++) { float t = i / (float)rate, f = 140 + 20 * (float)Math.Sin(t * 5), v = 0; for (int h = 1; h < 14; h++) v += (float)Math.Sin(6.2831853f * f * h * t) / h * (1 + (float)Math.Sin(t * 9 + h)); a[i] = level * (0.35f * v * (0.55f + 0.45f * (float)Math.Sin(t * 14)) + r.Range(-0.02f, 0.02f)); } return a; }

    [Test] public void Speech_Survives_The_Way_There()
    {
        float[] pcm = Speech(VoiceCodec.Rate, 2, 0.4f); int index = 0; double err = 0, all = 0; var bytes = new byte[VoiceCodec.Bytes]; var back = new float[VoiceCodec.Frame]; for (int f = 0; (f + 1) * VoiceCodec.Frame <= pcm.Length; f++) { VoiceCodec.Encode(pcm, f * VoiceCodec.Frame, bytes, 0, ref index); VoiceCodec.Decode(bytes, 0, back, 0); for (int i = 0; i < back.Length; i++) { double d = back[i] - pcm[f * VoiceCodec.Frame + i]; err += d * d; all += pcm[f * VoiceCodec.Frame + i] * pcm[f * VoiceCodec.Frame + i]; } }
        double snr = 10 * Math.Log10(all / err); TestContext.WriteLine($"signal to noise {snr:0.0} dB"); Assert.That(snr, Is.GreaterThan(20));
    }

    [TestCase(0f, 0f)] [TestCase(0.05f, 0.03f)] [TestCase(0.15f, 0.05f)] public void A_Bad_Line_Leaves_No_Holes(float loss, float jitter)
    {
        var rng = new Rng(8); var on = new List<(float at, byte[] p)>(); var s = new VoiceSender(); var pl = new VoicePlayer(); float[] mic = Speech(48000, 6); int block = 480; float now = 0; double phase = 0; var outp = new List<float>(); var buf = new float[480]; int sent = 0; for (int b = 0; b * block + block <= mic.Length + 48000; b++)
        {
            now += 0.01f; var part = new float[block]; if (b * block + block <= mic.Length) Array.Copy(mic, b * block, part, 0, block); s.Add(part, block, 48000, true, p => { sent++; if (!rng.Chance(loss)) on.Add((now + 0.04f + rng.Value() * jitter, p)); }); foreach (var x in on.Where(x => x.at <= now).ToList()) { pl.Receive(x.p, 0, x.p.Length); on.Remove(x); } pl.Read(buf, 480, 48000, ref phase); outp.AddRange(buf);
        }
        int silent = 0; for (int i = 48000 / 2; i < 48000 * 5; i += 960) { float sum = 0; for (int k = 0; k < 960; k++) sum += Math.Abs(outp[i + k]); if (sum == 0) silent++; } float jump = 0; for (int i = 1; i < outp.Count; i++) jump = Math.Max(jump, Math.Abs(outp[i] - outp[i - 1])); float jumpIn = 0; for (int i = 1; i < mic.Length; i++) jumpIn = Math.Max(jumpIn, Math.Abs(mic[i] - mic[i - 1])); TestContext.WriteLine($"{sent} packets, {pl.Lost} covered up, {silent} of 225 pieces silent, steepest step {jump:0.00} (in: {jumpIn:0.00})");
        Assert.That(sent, Is.InRange(290, 325)); Assert.That(jump, Is.LessThan(jumpIn * 5), "no clicks"); Assert.That(silent, Is.LessThan(loss == 0 ? 1 : 12)); Assert.That(outp.Skip(48000 * 6 + 24000 + 9600).Take(9600).All(v => v == 0), "it ends when they stop"); if (loss == 0) Assert.AreEqual(0, pl.Lost);
    }

    [Test] public void Nothing_Is_Sent_While_Nobody_Speaks() { var s = new VoiceSender(); int n = 0; var r = new Rng(2); var hiss = new float[48000 * 4]; for (int i = 0; i < hiss.Length; i++) hiss[i] = r.Range(-0.006f, 0.006f); s.Add(hiss, hiss.Length, 48000, true, _ => n++); Assert.That(n, Is.LessThan(5)); s.Add(Speech(48000, 1), 48000, 48000, false, _ => n++); Assert.That(n, Is.LessThan(5), "the key is not held"); Assert.That(s.Loudness, Is.EqualTo(0).Within(0.02f)); }
}
}
