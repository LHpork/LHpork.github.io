using System;
using System.Collections.Generic;

namespace Outbreak.Simulation
{
    /// <summary>Everything that is said aloud in the campaign: who says it, and the words. The recordings are called vo_ and the name of the line.</summary>
    public static class Script
    {
        public const string Voss = "DR. VOSS", Mara = "MARA", Admin = "THE ADMINISTRATOR", Wren = "WREN", Ines = "DR. OKAFOR", Tomas = "TOMAS", Origin = "NINE";
        static readonly Dictionary<string, (string who, string text)> lines = new Dictionary<string, (string, string)>
        {
            // 1 WAKE UP
            ["a_morning"] = (Admin, "Good morning, Nine. You have slept for seven thousand, three hundred and four days."),
            ["a_door"] = (Admin, "The door is locked for your comfort. Please do not touch the door."),
            ["a_out"] = (Admin, "Nine is out of bed. Nine is out of bed."),
            ["a_ward"] = (Admin, "There are no other patients on this ward. There are no other patients on this ward."),
            ["a_corridor"] = (Admin, "Please return to your room. Something is on its way to help you."),
            // 2 FIRST CONTACT
            ["v_first"] = (Voss, "Somebody is using the security terminal. That is not possible, everyone up there is dead. Who are you?"),
            ["v_nine"] = (Voss, "White gown. Number nine. Oh. Oh, you woke up. Listen to me. Do not run, and do not call out."),
            ["v_hear"] = (Voss, "It hunts by sound, and by movement. Throw something. It will go and look. They always go and look."),
            ["v_hide"] = (Voss, "It is in there with you. Get into a locker, shut the door, and wait until you hear it leave."),
            ["v_card"] = (Voss, "The Director kept an amber card in the room above the hall. You will need it to reach me."),
            ["v_go"] = (Voss, "The labs are open. It heard that. Go. West door. Go now."),
            // 3 THE LABORATORY
            ["v_lab"] = (Voss, "This was my floor. The way down is overgrown. We will have to make something that burns it."),
            ["v_formula"] = (Voss, "The formula is on the screen in Imaging. Three bottles, in the right order. The order matters."),
            ["v_power"] = (Voss, "The synthesiser needs its control board. There are spares in Cold Storage. The doors are frozen shut. Use the duct."),
            ["v_mix"] = (Voss, "Good. It will not hurt you. It has never been able to hurt you. I mean, the solvent."),
            ["v_lie"] = (Voss, "What did you find in there? Those papers are old. The dates are wrong. Leave them."),
            ["v_down"] = (Voss, "Take the stairs behind the growth. I will find you a way through the tunnels."),
            // 4 BELOW THE FACILITY
            ["v_brute"] = (Voss, "Do you hear that? It is as wide as the tunnel, and you are not. Use the small ways."),
            ["v_lost"] = (Voss, "I am losing you. The concrete is too thick. Follow the water. Do not stop where it can stand up."),
            ["a_below"] = (Admin, "You are going the right way, Nine."),
            // 5 THE FLOODLINE
            ["v_reactor"] = (Voss, "There you are. The lift shaft is under water. Open the three drains, and the pumps will do the rest."),
            ["v_rail"] = (Voss, "The rails are live. Wait for the crack, count to four, and cross."),
            ["v_eighty"] = (Voss, "Eighty-one per cent of the power goes down, not up. I had hoped you would not read that."),
            ["v_hoist"] = (Voss, "The hoist runs to Communications. Mind the noise up there. They keep the one that listens."),
            // 6 THE VOICES
            ["w_hello"] = (Wren, "Hello? Are you there? Is somebody there? This is Wren, in the relay room."),
            ["w_way"] = (Wren, "This way. There is a door behind the dishes. I can open it for you. Are you there?"),
            ["w_open"] = (Wren, "This way. This way. Good. Good morning."),
            ["w_nine"] = (Wren, "Good morning, Nine."),
            ["m_first"] = (Mara, "Whoever is on this channel, switch off the lamp and get off the floor. It is right outside your door."),
            ["m_name"] = (Mara, "Mara Lindqvist, Security. I'm two floors down, behind a door I can't open. And Wren has been dead for nine days."),
            ["m_dish"] = (Mara, "Turn the dish to residential. Slowly. It hears that motor three rooms away."),
            ["m_come"] = (Mara, "I can hear you clearly now. Come and get me, and I'll take you out of here. I know every door in this place."),
            ["a_recovered"] = (Admin, "Evacuation would contaminate the result. Thank you for your patience."),
            // 7 THE BLOOM
            ["v_bloom"] = (Voss, "You are running a fever. Your arm, look at your arm. There is a plant in the garden that will slow it down."),
            ["v_air"] = (Voss, "Do not stand in the haze. If the ground is soft, it is not ground."),
            ["v_flower"] = (Voss, "The white one. It is the only thing in there that is not part of the rest. Take it whole."),
            ["v_better"] = (Voss, "It should have killed you days ago. It is not killing you. You must have asked yourself why."),
            ["m_bloom"] = (Mara, "Those tags on the stems have birthdays on them. I knew some of these people. Please hurry."),
            // 8 NO ONE LEFT
            ["m_door"] = (Mara, "That's you out there? You're smaller than I thought. The lever is on your side."),
            ["m_free"] = (Mara, "Nine days. Thank you. Stay close, keep low, and if I put my hand up, you stop breathing."),
            ["m_look"] = (Mara, "Did you see that? It looked straight at me, and then it went after you. They only want you."),
            ["m_hide"] = (Mara, "Down. Get down."),
            ["m_clear"] = (Mara, "It's gone. Come on."),
            ["m_canteen"] = (Mara, "They sat here with their coats on. All of them. For the buses."),
            ["i_help"] = (Ines, "Is somebody there? Please. My leg is caught, and I can't see a thing without my glasses."),
            ["i_thanks"] = (Ines, "Thank you. I know who you are. I am so sorry. I should have opened your door years ago."),
            ["i_truth"] = (Ines, "It was grown from you. All of it. Voss knows. He wrote the order to wake you himself."),
            ["t_radio"] = (Tomas, "Hello, laundry room here. I'm all right. I've got biscuits. Is it over? Can we come out?"),
            ["t_stay"] = (Tomas, "Four of us. All right. We'll stay where we are and keep quiet. You'll come back, won't you?"),
            ["a_buses"] = (Admin, "Your buses will arrive in twenty minutes."),
            ["m_voss"] = (Mara, "He signed it. Voss signed it. He's been leading you down there like a dog on a string."),
            ["m_cells"] = (Mara, "The freight lift goes all the way down. It's on the far side of the cells. Of course it is."),
            // 9 CONTAINMENT ZERO
            ["m_palms"] = (Mara, "Two hand plates, one on each side. I'll take the west one. When I say now, press, and hold it."),
            ["m_now"] = (Mara, "Now!"),
            ["m_warden"] = (Mara, "That harness. That's Brandt. He ran the night shift. He's still doing his rounds."),
            ["v_confess"] = (Voss, "Yes. I opened the cells. I had to know where you would go. You went down. You all want to go down."),
            ["a_phase"] = (Admin, "Phase four is complete. All doors will now open. Thank you, everybody."),
            ["m_run"] = (Mara, "They're all out! Run! Freight, straight through, don't stop for anything!"),
            ["m_lift"] = (Mara, "I'll hold the doors! Get in! Get in!"),
            ["m_wait"] = (Mara, "One of us has to work the winch from here. It's all right. I'll be listening. Go."),
            // 10 THE DESCENT
            ["v_core"] = (Voss, "You are here. I am behind the glass, above you. I have been here since the first day. I could not leave it alone."),
            ["v_look"] = (Voss, "Do you see its hands? They are yours. We cut a piece out of a child, and it has been looking for that child for twenty years."),
            ["v_coolant"] = (Voss, "It can not move while it is cold. Open the three coolant valves. Then we can talk about what to do."),
            ["v_warm"] = (Voss, "It is waking. It knows you are there. It will not mean to hurt you. It will hurt you."),
            ["v_top"] = (Voss, "Three ways it can end, and they are all up there. Burn it. Lock it in, with you. Or give it your hand."),
            ["o_nine"] = (Origin, "Nine. Nine. Are you there."),
            ["o_cold"] = (Origin, "It is cold. It was always cold."),
            ["o_hand"] = (Origin, "This one is mine. This one is yours."),
            ["m_burn"] = (Mara, "The whole place is coming down! Climb! I've got the winch, climb!"),
            ["v_burn"] = (Voss, "So that is what you are. Good. I had hoped you would be better than us."),
            ["m_lock"] = (Mara, "What are you doing? Nine? The doors are closing. Nine, get out of there!"),
            ["m_lock2"] = (Mara, "I'll come down here every day. I'll talk to you both. I promise."),
            ["o_together"] = (Origin, "There you are."),
            ["o_all"] = (Origin, "We can hear all of them. We can let them go now."),
            ["m_after"] = (Mara, "They've stopped. All of them. They're just standing there. Nine? Is that you doing that?"),
            ["m_alone"] = (Voss, "There is nobody at the winch. You will have to climb the whole way by yourself. You can."),
        };
        public static (string who, string text) Line(string name) => lines.TryGetValue(name, out var l) ? l : throw new ArgumentException("No line " + name);
        public static IEnumerable<KeyValuePair<string, (string who, string text)>> All => lines;
    }
}
