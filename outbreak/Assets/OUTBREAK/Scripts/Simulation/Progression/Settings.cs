namespace Outbreak.Simulation
{
    public enum TurnMode : byte { Snap, Smooth, Off }
    public enum VisionMode : byte { Normal, RedGreen, BlueYellow, HighContrast }

    /// <summary>What each player sets for themselves. Comfort comes first, and nothing in here changes what others experience.</summary>
    public sealed class Settings
    {
        // comfort
        public TurnMode turn = TurnMode.Snap; public float snapAngle = 45, smoothSpeed = 120, vignette = 0.5f; public bool seated; public float height = 0, armScale = 1; public bool leftHanded; public float assist = 0.35f, haptics = 1; public bool reducedFlashes, holdToGrip = true;
        /// <summary>reach: how much further than the arm things can be taken, 0 to 1. gentle: creatures are quieter and let go sooner when playing alone.</summary>
        public float reach = 0; public bool gentle;
        /// <summary>How much blood there is to see: 0 none, 1 little, 2 all of it. calm: hits do not tint or blur what one sees.</summary>
        public byte gore = 2; public bool calm;
        // sound
        public float master = 0.9f, music = 0.7f, effects = 1, voice = 1; public bool microphone = true, pushToTalk = false, spatialVoice = true; public float personalSpace = 0.6f;
        // reading
        public bool subtitles = true; public float textSize = 1; public VisionMode vision; public float brightness = 1;
        // picture
        public byte quality = 1; public byte rate = 72; public bool dynamicResolution = true;
        // playing
        public bool declineAlpha, showHints = true, allowInvites = true;

        // at a desk: how quickly the mouse turns the view, whether up is down, how wide the picture is (degrees from top to bottom), and whether one press of the key is enough to stay low
        public float mouse = 1, field = 74; public bool mouseFlip, stayLow;
        /// <summary>How much the picture shakes when something bursts: 0 not at all. Never in a headset.</summary>
        public float shake = 1; /// <summary>Which key does what with the wand, as places in MagicKeys.Names.</summary>
        public readonly byte[] keys = MagicKeys.Standard(); /// <summary>Spells are drawn in the air as signs. Off: they are chosen from the wheel, for those who can not draw or do not want to.</summary>
        public bool signs = true;

        public void Io(Wire w)
        {
            int v = 6; w.Count(ref v); if (v < 1 || v > 6) { w.Fail(); return; } byte t = (byte)turn; w.Byte(ref t); turn = (TurnMode)(t % 3); w.Float(ref snapAngle); w.Float(ref smoothSpeed); w.Float(ref vignette); w.Bool(ref seated); w.Float(ref height); w.Float(ref armScale); w.Bool(ref leftHanded); w.Float(ref assist); w.Float(ref haptics); w.Bool(ref reducedFlashes); w.Bool(ref holdToGrip);
            w.Float(ref master); w.Float(ref music); w.Float(ref effects); w.Float(ref voice); w.Bool(ref microphone); w.Bool(ref pushToTalk); w.Bool(ref spatialVoice); w.Float(ref personalSpace); w.Bool(ref subtitles); w.Float(ref textSize); byte c = (byte)vision; w.Byte(ref c); vision = (VisionMode)(c % 4); w.Float(ref brightness); w.Byte(ref quality); w.Byte(ref rate); w.Bool(ref dynamicResolution); w.Bool(ref declineAlpha); w.Bool(ref showHints); w.Bool(ref allowInvites); if (v > 1) { w.Float(ref reach); w.Bool(ref gentle); } if (v > 2) { w.Float(ref mouse); w.Float(ref field); w.Bool(ref mouseFlip); w.Bool(ref stayLow); } if (v > 3) { w.Byte(ref gore); w.Bool(ref calm); } if (v > 4) { w.Float(ref shake); for (int i = 0; i < keys.Length; i++) w.Byte(ref keys[i]); } if (v > 5) w.Bool(ref signs); Clean();
        }
        public void Clean()
        { if (gore > 2) gore = 2;
            float C(float x, float lo, float hi) => Mathx.Clamp(x, lo, hi); snapAngle = C(snapAngle, 15, 90); smoothSpeed = C(smoothSpeed, 45, 240); vignette = C(vignette, 0, 1); height = C(height, -0.5f, 0.5f); armScale = C(armScale, 0.85f, 1.25f); assist = C(assist, 0, 1); reach = C(reach, 0, 1); haptics = C(haptics, 0, 1); master = C(master, 0, 1); music = C(music, 0, 1); effects = C(effects, 0, 1); voice = C(voice, 0, 1); personalSpace = C(personalSpace, 0, 1.2f); textSize = C(textSize, 0.8f, 1.5f); brightness = C(brightness, 0.7f, 1.4f); mouse = C(mouse, 0.2f, 3); field = C(field, 55, 100); shake = C(shake, 0, 1); MagicKeys.Clean(keys); if (quality > 3) quality = 1; if (rate != 72 && rate != 80 && rate != 90) rate = 72;
        }
    }
}
