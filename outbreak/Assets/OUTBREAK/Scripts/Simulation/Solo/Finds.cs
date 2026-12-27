using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    public enum FindKind : byte { Document, Recording, Specimen, Design, Person }

    /// <summary>One thing that can be found and kept: a page, a recording, a jar, a drawing, or what is left of somebody.</summary>
    public sealed class Find
    {
        public int id, mission; public FindKind kind; public string title, text, who; public ItemKind teaches; public Creature beast; public Insight insight;
        public int Worth => kind == FindKind.Document ? 40 : kind == FindKind.Recording ? 50 : kind == FindKind.Design ? 60 : 80;
        public ItemKind Shape => kind == FindKind.Recording ? ItemKind.Recorder : kind == FindKind.Specimen ? ItemKind.Specimen : kind == FindKind.Design ? ItemKind.Design : kind == FindKind.Person ? ItemKind.Keepsake : ItemKind.Note;
        static readonly List<Find> all = new List<Find>(); public static IReadOnlyList<Find> All => all;
        public static Find Of(int id) => id >= 0 && id < all.Count ? all[id] : null; public static int Total => all.Count;
        public static List<Find> In(int mission) => all.FindAll(f => f.mission == mission);
        static void Doc(int m, string title, string text) => all.Add(new Find { id = all.Count, mission = m, kind = FindKind.Document, title = title, text = text, who = "" });
        static void Log(int m, string who, string title, string text) => all.Add(new Find { id = all.Count, mission = m, kind = FindKind.Recording, title = title, text = text, who = who });
        static void Jar(int m, Creature c, Insight i, string title, string text) => all.Add(new Find { id = all.Count, mission = m, kind = FindKind.Specimen, title = title, text = text, who = "", beast = c, insight = i });
        static void Plan(int m, ItemKind k, string title, string text) => all.Add(new Find { id = all.Count, mission = m, kind = FindKind.Design, title = title, text = text, who = "", teaches = k });
        static void Someone(int m, string title, string text, Creature c = Creature.None) => all.Add(new Find { id = all.Count, mission = m, kind = FindKind.Person, title = title, text = text, who = "", beast = c, insight = Insight.Origin });

        // The order is what the save file and the levels know them by: only ever add at the end.
        static Find()
        {
            // 0: WAKE UP
            Doc(0, "BEDSIDE CHART", "SUBJECT 9. Infection markers: present since admission. Progression: none.\nDay 1, none. Day 40, none. Day 7,304, none.\nSomebody has written underneath, in pencil: then what is it waiting for?");
            Doc(0, "NIGHT ROUND", "Nine opened both eyes at 03:12 and looked at the ceiling vent for an hour. I checked. There is nothing in the vent. I had maintenance weld it anyway.");
            Doc(0, "VISITORS' SLIP", "Request to visit: Subject 9. Relation: sister. Decision: refused. Reason: subject does not exist.\nThere are nineteen of these slips in the folder, one for each year.");
            Log(0, "THE ADMINISTRATOR", "MORNING MESSAGE", "Good morning, Nine. Today is a good day. Lie still, and we will all be home soon.");
            Someone(0, "A CHILD'S DRAWING", "Two people and a dog in front of a house. Under the taller one it says ME. Under the other one it says NINE, but the word has been written over another name, and the paper is worn through where somebody tried to read it.");
            // 5: FIRST CONTACT
            Doc(1, "GATE LOG", "Arrivals this month: 61. Departures this month: 0. The new scanner is very reliable.");
            Doc(1, "MEMO TO ALL POSTS", "Sound carries through the floor plates better than through the air. If you must run, run on carpet. If you must talk, do it by the ventilation. If it is quiet, do not be the first to change that.");
            Log(1, "GUARD, NIGHT SHIFT", "POST SIX", "It's just standing there. End of the corridor. I put the lamp on it and it... no. No, it's gone. It didn't walk. It's just gone.");
            Plan(1, ItemKind.Lockdown, "DOOR CLAMP", "Two cells, a strip of metal, a door you would like to keep.");
            Someone(1, "WEDDING RING ON A CORD", "Engraved: M. - come back up. It hangs on the hook where a guard's keys should be.");
            // 10: THE LABORATORY
            Doc(2, "TRIAL 118", "Purpose: to see whether Strain B recognises tissue from Subject 9.\nResult: it stopped feeding, and moved to the side of the tank nearest the sample. It stayed there until the sample was taken away. Then it broke the tank.");
            Doc(2, "WHAT THE DATE SAYS", "Requisition for forty beds, twelve litres of growth medium, one garden irrigation set. Signed and approved. The date is six days after the evacuation alarm.");
            Log(2, "DR. VOSS", "DICTATION, LAB THREE", "The outbreak is not a failure of containment. I want that struck from the draft. Say instead that containment has reached its next phase.");
            Jar(2, Creature.Stalker, Insight.Biology, "JAR: STALKER, FOREARM", "The bone has been broken and healed eleven times. Every time a little longer.");
            Plan(2, ItemKind.MotionDetector, "MOTION DETECTOR", "The laboratory used them to count mice.");
            Someone(2, "READING GLASSES, FOLDED", "In a case with a name: Dr. I. Okafor, Regeneration. Inside the lid: if you find these, I went down to Residential to look for the others. I am blind without them, so please hurry.");
            // 16: BELOW THE FACILITY
            Doc(3, "TUNNEL RULES", "1. Nobody goes alone. 2. If the pipes stop knocking, come up. 3. Do not feed it. 4. It is NOT a dog, Marek.");
            Doc(3, "BROKEN DOORS, THIS WEEK", "Door 4, from the inside. Door 7, from the inside. Door 9, both sides, same night. We are out of doors. From now on we use the small ways.");
            Log(3, "MAREK, MAINTENANCE", "LUNCH BREAK", "He takes the bread if I put it down and go round the corner. He folds the paper afterwards. You tell me what kind of an animal folds the paper.");
            Jar(3, Creature.Brute, Insight.Biology, "JAR: BRUTE, KNUCKLE", "Four fingerprints have been found on this hand. They belong to three people.");
            Plan(3, ItemKind.Distraction, "FLASH CHARGE", "For clearing rats, says the label. Somebody has crossed out rats.");
            Someone(3, "A STACK OF FOLDED PAPER", "Sandwich paper, forty sheets, folded into exact squares and hidden behind a pump.", Creature.Brute);
            // 22: THE FLOODLINE
            Doc(4, "LOAD SHEET", "In parts of a hundred. Lighting 4. Ventilation 9. Pumps 6. Unlisted consumer, lower level: 81.\nNote from the control room: asked again. Was told again that there is no lower level.");
            Doc(4, "WATER SAMPLE", "It is not contaminated. It is hers, or his. The whole reservoir comes back as one person. Please have the instrument checked.");
            Log(4, "REACTOR CONTROL", "LAST ENTRY", "If I drain it, the cells lose power and open. If I don't, we drown. So I have drained half of it. God forgive me, that is both.");
            Doc(4, "HOW TO CROSS", "The rafts hold one. The rails are live when they hum. Count four after the crack, then go. Count out loud, it helps.");
            Someone(4, "A LIFE JACKET, UNOPENED", "Still in its bag. The safety inspection is signed for the next nine years in advance.");
            // 27: THE VOICES
            Doc(5, "TRAFFIC SUMMARY", "Outgoing distress calls: 214. Answered: 214. Every one was answered from inside this building.");
            Doc(5, "ON THE SUBJECT OF WREN", "Relay operator Wren, T., has not reported for duty since the 4th. We still hear him on the intercom. He asks how everybody is. He asks where everybody is.");
            Log(5, "THE ADMINISTRATOR", "RECOVERED MESSAGE 1", "Evacuation would contaminate the result. Lifts are to remain at the lower level. Thank you for your patience.");
            Log(5, "RELAY OPERATOR WREN", "LAST REAL MESSAGE", "This is Wren. The set in my hand is dead. I have had no power since Tuesday. If you hear me on the intercom... that isn't me.");
            Jar(5, Creature.Howler, Insight.Biology, "JAR: HOWLER, INNER EAR", "The size of a fist. It still reacts to your voice.");
            Someone(5, "A LIST OF WORDS", "Written on the wall by the speaker, in a child's capitals: HELLO. ARE YOU THERE. THIS WAY. HELP. GOOD. MORNING. NINE.", Creature.Howler);
            // 33: THE BLOOM
            Doc(6, "GARDEN PLAN", "Bed A: Subjects 31 to 40. Bed B: Subjects 41 to 49. Water twice a day. Speak to them, it seems to help.");
            Doc(6, "ON DELAY", "The inhibitor does not cure anything. It buys hours. It is made from the only plant in the garden that is afraid of the others. Pick it whole.");
            Log(6, "DR. OKAFOR", "GREENHOUSE NOTES", "They are not dead. I wanted somebody to have said that. We walked past them every morning with our coffee, and they are not dead.");
            Jar(6, Creature.Spore, Insight.Biology, "JAR: SPORE, FRUITING BODY", "It turns towards whoever holds the jar.");
            Plan(6, ItemKind.Stabiliser, "FIELD STABILISER", "Tissue, a syringe, and a steady hand.");
            Someone(6, "NINETEEN NAME TAGS", "Wired to the stems in the garden, each with a first name and a birthday. Three of them have paper flowers.", Creature.Spore);
            // 39: NO ONE LEFT
            Doc(7, "NOTICE TO RESIDENTS", "Please assemble in the canteen. Bring one bag. Buses will arrive in twenty minutes.\nSomebody has written the same line under it every day for nine days: twenty minutes.");
            Doc(7, "A LETTER, NOT SENT", "Dear Anna. We are packed. They let us keep the good coats on. Papa says the buses are just late. Everybody is being very kind to each other.");
            Log(7, "THE ADMINISTRATOR", "RECOVERED MESSAGE 2", "Residential has been informed of the buses. There are no buses. Please continue to inform them.");
            Doc(7, "WHO SIGNED IT", "Protocol Descent. To be carried out by the automated Administrator after the loss of staff. Author of the voice script: Dr. E. Voss.");
            Someone(7, "FORTY SUITCASES", "In two rows, by size. Most are locked. One has a dog lead tied round the handle.");
            Someone(7, "BUNK CARVING", "STAY QUIET. STAY HERE. NINE IS COMING. The last line is in a different hand, and it is fresh.");
            // 45: CONTAINMENT ZERO
            Doc(8, "PROTOCOL DESCENT, PAGE 1", "Phase one: remove staff. Phase two: open the cells in the order given. Phase three: wake Subject 9. Phase four: observe which way it walks.");
            Doc(8, "PROTOCOL DESCENT, PAGE 2", "It will go down. It has always wanted to go down. All we have ever done is keep the two of them on different floors.");
            Log(8, "THE ADMINISTRATOR", "RECOVERED MESSAGE 3", "Subject Nine is awake. Phase four has begun. Doctor Voss, you may stop pretending to be surprised.");
            Someone(8, "THE WARDEN'S KEYS", "Cell keys on a guard's ring. The tag says: H. Brandt, Nights. Under it, scratched in with a nail: I counted them. All present.", Creature.Warden);
            Jar(8, Creature.Warden, Insight.Biology, "JAR: UNLABELLED", "Three kinds of tissue, sewn together. The stitches are surgical.");
            // 50: THE DESCENT
            Doc(9, "THE FIRST PAGE", "There is no Site Eight. There never was. They did not number the building. They named it after the child in the ninth bed, who healed.");
            Log(9, "DR. VOSS", "TWENTY YEARS AGO", "The donor is six years old and fell off a swing this morning. There was a cut to the bone. By lunch it was gone. By lunch. Do you understand what we could do with that?");
            Someone(9, "A VERY SMALL GOWN", "Folded on a chair beside the core. It has been washed and ironed many times, long after there was any use for it.", Creature.Origin);
            Doc(9, "WHAT IT WANTS", "We cut a piece out of a person and kept it alive for twenty years in the dark. It has done nothing since but look for the rest. I would not call that a monster. I would not know what to call us.");
            Jar(9, Creature.Origin, Insight.Biology, "SLIDE 9-0001", "The first cells. They are identical to yours. They are yours.");
            // 55: what lies in the parts of the site that nobody has a reason to go to. 10 maintenance, 11 laboratory, 12 containment
            Doc(10, "SHIFT SWAP", "Dana for Marek, Tuesday. Marek for Dana, Thursday. Nobody for Marek, Friday. Nobody for Dana.");
            Doc(10, "PUMP LOG, PAGE 211", "Pump three runs backwards at night. It is not the wiring. Something on the other side is pulling.");
            Doc(10, "LOST PROPERTY", "One left boot. One left boot. One left boot. All different sizes. Please collect.");
            Doc(10, "PEST CONTROL, FINAL VISIT", "No rats. I want to be clear about this. There used to be rats, there is food everywhere, and there are no rats.");
            Doc(10, "BLUEPRINT, CORRECTED", "The tunnels were drawn with corners. They do not have corners any more. Something has been rounding them off, about this high, with its shoulders.");
            Doc(10, "NOTE UNDER A VALVE", "If you turn this and nothing happens, good. If you turn this and it gets quiet, put it back.");
            Doc(11, "MICE, WEEK ONE", "Twelve mice. Week two: twelve mice. Week three: one mouse. It weighs exactly as much as twelve mice.");
            Doc(11, "PEER REVIEW", "The reviewer finds the results extraordinary and the consent forms missing. The reviewer would like to know why the consent forms are missing. The reviewer has been reassigned.");
            Doc(11, "GLASSWARE REQUEST", "Forty beakers to replace the forty that sang. No, I do not wish to explain that. Yes, all on the same note.");
            Doc(11, "HOLIDAY ROTA", "All leave is cancelled until the anomaly has been published. After publication there will be cake.");
            Doc(11, "SLIDE LABEL", "Tissue from donor 9, year 4. Kept beside tissue from donor 9, year 11. In the morning they were on the same slide.");
            Doc(11, "A CALCULATION", "If it doubles every nine days, it fills the dish in a month, the room in a year, the building in four. We are in year twenty. So where is it?");
            Doc(12, "CELL INSPECTION", "E1 clean. E2 clean. E3 clean. W1 clean. W2 clean. W3: somebody has made the bed. W3 has been empty since spring.");
            Doc(12, "INCIDENT 40", "Subject pressed its hand to the glass. Guard pressed a hand to the glass. Guard has been spoken to. Subject is still there.");
            Doc(12, "FEEDING TIMES", "07:00 all. 13:00 all. 19:00 all but Nine. Nine does not need to eat. Nine likes the pudding, though, so bring the pudding.");
            Doc(12, "SEDATION TABLE", "The dose for a Stalker is the dose for a horse. The dose for a Brute is four of those, and then you close the door and leave the building.");
            Doc(12, "EVACUATION PRIORITY", "1. Samples. 2. Records. 3. Directors. 4. Staff, as space allows. There is no fifth line.");
            Doc(12, "LETTER, NOT SENT", "They tell me you do not remember us. That is all right. We remember you. The dog does too, or he did. Happy birthday. I still count.");
        }
    }
}
