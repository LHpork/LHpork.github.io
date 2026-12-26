using System;

namespace Outbreak.Simulation
{
    /// <summary>The steps of the orientation, in order. The number is sent to the trainee as the code of the only task.</summary>
    public enum Lesson : byte { Push, Climb, Leap, Crawl, Take, Plug, Crank, Lure, Rescue, Turn, Hunt, Lever, Lift }

    public sealed partial class Match
    {
        const int Patient = 1, Penned = MatchState.Players; float lessonTime, lured; Item lureItem;
        public Lesson Lesson => (Lesson)state.tasks[0].code;

        static readonly string[] Hints =
        {
            "Reach down with both hands. Push the floor behind you.", "Grip a pipe or an edge and pull it down past you. Hands hold as long as you grip.", "Push off hard, let go at the edge, catch the other side. The pipes above will carry you too.", "Into the duct. Pull yourself along its floor.",
            "Take the fuel cell from the shelf: hand on it, and grip.", "Bring it to the generator and push it into the socket.", "Now grip the crank and turn it. This takes time, and it is loud.",
            "Something behind the glass is listening. Throw the decoy, then watch where it goes.", "Somebody is down. Put both hands on them and hold until they wake.", "And this is what happens when nobody comes in time. Choose what you become.", "You hunt now. Hold the trigger to wind up, let go to strike out. Bring the subject down.",
            "The serum works, this once. Pull the lever by the lift. Everyone will hear it.", "Get into the lift when it opens, and stay in.",
        };
        public static string Hint(Lesson l) => Hints[(int)l];

        void PrepareTraining()
        {
            state.taskCount = 1; TaskNow t = state.tasks[0]; t.kind = TaskKind.Escape; t.open = true; t.done = false; t.code = 0; state.goal = 1; Actor p = Join(Patient, "PATIENT 12", true, 0x2A5u); p.team = Team.Survivor; foreach (string tag in new[] { "t_cell", "t_decoy", "t_bottle", "t_stabiliser" }) LayOut(tag); state.extraction = 0; lessonTime = 0; Teach(Lesson.Push);
        }
        Item LayOut(string tag) { Spot s = level.Spots(SpotKind.Item, tag)[0]; ItemKind k = tag == "t_cell" ? ItemKind.FuelCell : tag == "t_decoy" ? ItemKind.Decoy : tag == "t_bottle" ? ItemKind.Bottle : ItemKind.Stabiliser; Item i = Spawn(k, s.position + Vec3.Up * 0.04f, s.yaw); if (tag == "t_decoy") lureItem = i; return i; }

        void Teach(Lesson l) { TaskNow t = state.tasks[0]; t.code = (byte)l; t.hint = ""; t.progress = (float)l / Hints.Length; lessonTime = 0; if (l > 0) Say(EventKind.TaskOpened, -1, 0, Vec3.Zero, (int)TaskKind.Escape, (int)l); }
        void Lift(string shutter) { int d = Dev(shutter); state.devices[d].goal = 1; state.devices[d].rate = 0.8f; }

        void StepTraining(float dt)
        {
            Actor a = null; foreach (Actor x in state.actors) if (x.used && !x.bot && x.index != Patient) { a = x; break; } if (a == null) return; Actor p = state.actors[Patient]; Vec3 h = a.pose.head; Spot bed = level.Spots(SpotKind.Vantage, "t_patient")[0];
            if (lessonTime == 0 && Lesson == Lesson.Push)
            {
                brains[Patient] = null; Warp(p, bed.position, bed.yaw); p.life = Life.Downed; p.timer = 60; Actor c = Join(Penned, "SPECIMEN", true); c.team = Team.Infected; c.life = Life.Active; c.creature = Creature.Stalker; c.health = 100; Spot pen = level.Spots(SpotKind.Alpha)[0]; Warp(c, pen.position, pen.yaw); GiveBrain(c);
            }
            lessonTime += dt; if (p.life == Life.Downed && Lesson <= Lesson.Rescue) { p.timer = Math.Max(p.timer, 25); p.downs = 0; }
            switch (Lesson)
            {
                case Lesson.Push: if (h.z > 14.6f) Teach(Lesson.Climb); break;
                case Lesson.Climb: if (h.y > 5.4f && h.z > 21) Teach(Lesson.Leap); break;
                case Lesson.Leap: if (h.y > 5.1f && h.z > 31.6f) Teach(Lesson.Crawl); break;
                case Lesson.Crawl: if (h.z > 44.6f) Teach(Lesson.Take); break;
                case Lesson.Take: if (Carries(a, ItemKind.FuelCell) >= 0) Teach(Lesson.Plug); break;
                case Lesson.Plug: if (state.devices[Dev("gen_training_socket")].Has(DeviceFlags.Done)) Teach(Lesson.Crank); break;
                case Lesson.Crank: DeviceNow n = state.devices[Dev("gen_training_crank")]; if (n.value < 0.995f) break; n.Set(DeviceFlags.Done, true); n.value = 1; Say(EventKind.GeneratorOn, a.index, n.index, level.devices[n.index].position); Lift("t_power"); Teach(Lesson.Lure); break;
                case Lesson.Lure:
                    if (lureItem == null || lureItem.where == ItemWhere.Gone && lured <= 0) { lureItem = LayOut("t_decoy"); break; } if (lureItem.active && lureItem.where == ItemWhere.World) { if (lured == 0) { lured = 5; lessonTime = 0; } }
                    if (lured > 0 && (lured -= dt) <= 0) { Lift("t_quiet"); Teach(Lesson.Rescue); } break;
                case Lesson.Rescue: if (p.life != Life.Active) break; if (lessonTime < 2) { break; } Turn(a); Teach(Lesson.Turn); break;
                case Lesson.Turn: if (a.life != Life.Active) break; p.health = 100; Warp(p, new Vec3(3.6f, bed.position.y + 0.42f, 77.4f), Mathx.Pi); Teach(Lesson.Hunt); break;
                case Lesson.Hunt:
                    p.timer = Math.Max(p.timer, 25); if (p.life == Life.Active) break; if (lessonTime < 1.5f) break; a.team = Team.Survivor; a.creature = Creature.None; a.life = Life.Active; a.health = 100; a.infection = 0; a.act = Act.None; a.slow = 0; Say(EventKind.Rescued, a.index, -1, a.pose.head); Lift("t_care"); BeginExtraction(false); Teach(Lesson.Lever); break;
                case Lesson.Lever: if (state.called || state.doorsOpen) Teach(Lesson.Lift); break;
                case Lesson.Lift: if (a.life == Life.Escaped) { state.tasks[0].done = true; state.finished = 1; Finish(); } else if (!state.called && !state.doorsOpen) Teach(Lesson.Lever); break;
            }
            if (state.phase == MatchPhase.Extraction) { state.clock = Math.Max(state.clock, 90); StepExtraction(dt); }
        }

        void TrainingPulled(Actor a, int i) { if (rules.mode == GameMode.Training && state.called) state.callTimer = 9; }
    }
}
