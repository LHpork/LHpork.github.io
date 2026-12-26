namespace Outbreak.Simulation
{
    /// <summary>What lies about to be read. Together the twelve pages tell what Site 09 was for, and what went wrong with it.</summary>
    public static class Lore
    {
        public const int Count = 12;
        static readonly string[,] pages =
        {
            { "BED FOUR", "He stopped answering questions on the ninth day. On the tenth he began answering the ones we had not asked yet. Nobody put this ward on the plan. I would like it noted that I asked why.\n- Night nurse, unlisted ward" },
            { "SUMP LOG", "Water level steady. Temperature two degrees over yesterday. Something has been moving the rafts to the ladder side. I moved them back. This morning they were at the ladder again." },
            { "FROM INSIDE THE DUCT", "if you find this you are small enough. good. they built the ducts for air and forgot about us. left is the lockers. right is his office. do not cough in here, it carries" },
            { "TO THE BOARD", "Site 09 does not contain an infection. It contains a listener, and an infection is how it listens. Every subject we lose is a room it can hear into. I recommend we stop sending it people.\n- The Director\n(Not sent)" },
            { "CHALK ON A PIPE", "Day 31. Still using the old drainage loop to get round the cell block. Four taps on the pipe means one of us. It has learned three." },
            { "SHIFT HANDOVER", "Lift: fine. Capsule: fine. Hoist: do not let anyone near it alone. If the doors open and nobody called it, close them." },
            { "UNDER THE COT", "They call this room Chamber Zero as if I was the first. I was the first who came back out. I remember all of you. I remember it from both sides." },
            { "GALLERY, NORTH RAIL", "Whoever keeps hanging the flags back up: thank you. Whoever keeps taking them down: that is the sixth time and there is nobody on the camera." },
            { "SUBJECT 0417", "My suit has somebody else's number under the paint. I scratched some off. There is another one under that." },
            { "COOLANT ROUTING", "To flood the lower level on purpose, open the sluice by hand. To stop it, open it further. Yes, further. I did not design it. Everything down there floats up when it floods. Everything." },
            { "HOWLER, FIRST NOTES", "It is not anger. It screams, and then it holds quite still, deaf as a post, for four seconds. I think it is listening to the echo come back. I think that is how it counts us." },
            { "LAST PAGE", "The serum works for as long as someone is there to give it. That is the whole of the finding. Twelve years, and it comes down to not being alone when it happens. Go in pairs." },
        };
        public static string Title(int n) => n >= 1 && n <= Count ? pages[n - 1, 0] : "";
        public static string Text(int n) => n >= 1 && n <= Count ? pages[n - 1, 1] : "";
        /// <summary>Said about the notes that have not been found yet.</summary>
        static readonly string[] hints = { "There is a room behind Cultivation that no plan shows.", "Below the reactor, past the water.", "Small spaces above Subject Processing.", "The Director left in a hurry.", "Where the west main turns north.", "High up, where the freight comes in.", "It was written where the first of them slept.", "On the gallery over the Intake Hall.", "In a cell on the east side.", "On the top walk around the core.", "In the duct over Specimen Storage.", "Under Cultivation, in the south main." };
        public static string Hint(int n) => n >= 1 && n <= Count ? hints[n - 1] : "";
    }
}
