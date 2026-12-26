using System;

namespace Outbreak.Simulation
{
    /// <summary>Every number that decides how moving feels. Edited in the balance asset, never in code.</summary>
    [Serializable]
    public class LocomotionTuning
    {
        public float gravity = 9.8f;
        public float handRadius = 0.055f;
        public float maxArm = 1.25f;
        /// <summary>How far from a surface a closing hand still catches it.</summary>
        public float grabReach = 0.11f;
        /// <summary>The share of the hands' speed the body keeps when they let go.</summary>
        public float launch = 1f;
        public float lift = 1.08f;
        /// <summary>Fastest run, and what a player in full flow reaches.</summary>
        public float runSpeed = 5.6f, flowSpeed = 7.4f;
        public float maxLift = 6f;
        /// <summary>While a hand is on something the body may move this much faster than the limit.</summary>
        public float haste = 1.2f;
        public float terminal = 20f;
        /// <summary>Seconds of motion that count for the speed at letting go.</summary>
        public float launchWindow = 0.07f;
        /// <summary>Slower than this the body stays where the hands put it.</summary>
        public float launchThreshold = 0.4f;
        public float airDrag = 0.03f;
        /// <summary>Share of a push off a wall that is added upwards while in the air.</summary>
        public float wallKick = 0.34f, wallKickMax = 2.2f, wallLaunch = 1.08f;
        /// <summary>A hand left this far behind lets go.</summary>
        public float unstick = 0.75f;
        /// <summary>Rhythm: what one good push adds, how quickly it fades (per second), and how late a push may come (seconds).</summary>
        public float flowPerPush = 0.13f, flowFade = 0.55f, flowGap = 0.75f, flowFrom = 3.2f;
        /// <summary>Steering in the air by sweeping the hands: m/s for every metre swept, and the most per jump.</summary>
        public float airPaddle = 0.9f, airPaddleBudget = 1.3f;
        public float swimStroke = 2.6f, swimSpeed = 3.6f, swimDrag = 2f;
        public float step = 1f / 90;
    }

    /// <summary>What sets one body apart from another: a survivor, a crawling casualty, or one of the creatures.</summary>
    [Serializable]
    public class BodyProfile
    {
        public float headRadius = 0.17f, bodyRadius = 0.17f;
        /// <summary>From the head down to the middle of the lowest part of the body.</summary>
        public float bodyDrop = 0.5f;
        public float speed = 1, lift = 1, gravity = 1, reach = 1;
        /// <summary>How much of a hand's pull reaches the body. Weak arms slip.</summary>
        public float pull = 1;
        /// <summary>0..1, how much slippery surfaces stop mattering.</summary>
        public float sureGrip;
        /// <summary>Holds on to bare walls and ceilings, not only to things made for climbing.</summary>
        public bool climbsAnything;
        public bool canGrip = true;
        public float tuck;

        public BodyProfile Copy() => (BodyProfile)MemberwiseClone();

        public static BodyProfile Survivor() => new BodyProfile();
        public static BodyProfile Downed() => new BodyProfile { speed = 0.15f, lift = 0.12f, pull = 0.3f, canGrip = false, tuck = 1 };
        public static BodyProfile Stalker() => new BodyProfile { speed = 1.07f, lift = 1.05f, reach = 1.12f, bodyDrop = 0.55f, sureGrip = 0.7f, climbsAnything = true };
        public static BodyProfile Howler() => new BodyProfile { speed = 1.01f, bodyRadius = 0.2f, bodyDrop = 0.55f, sureGrip = 0.2f };
        public static BodyProfile Brute() => new BodyProfile { speed = 0.93f, lift = 0.94f, reach = 1.1f, headRadius = 0.24f, bodyRadius = 0.31f, bodyDrop = 0.6f, sureGrip = 0.4f };
        public static BodyProfile Spore() => new BodyProfile { speed = 0.95f, lift = 0.98f, bodyRadius = 0.21f, sureGrip = 0.4f };
    }
}
