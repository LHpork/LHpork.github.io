# Tested, and not tested

As of 31 December 2026.

## Works, and was checked

| What | How |
|---|---|
| Movement, collision, levels, navigation, rules, creatures, bots, tasks, equipment, screens, sounds, career, saving | 464 tests, all passing (`Tools/Sim/t.sh`). They play whole matches in all three modes with scripted hands |
| Weapons: each swung, fired and loaded with the hands of a headset and with keys; not through walls; hung at the hip, handed over; every weakness; limbs; death; the large ones through all three lives; matches with weapons for everybody | `CombatTests`, `HandTests`, `KindTests`, `BossTests`, `GoreTests` |
| Memory: only what was seen, heard or told is known; it fades, turns into facts, survives saving; old careers are taken over; creatures come back and adapt; people choose differently and do not repeat themselves; the building stays as it was left | `MindTests`, `BeastTests`, `PeopleTests`, `PlaceTests` |
| Weight: trolleys and heavy cases follow a hand, are pushed by bodies, stop at walls and come to rest; light and heavy throws; doors that go on by themselves; long things stay out of walls; bodies fall on this side of a wall; eyes wander | `BodiesTests` |
| Load: about 70 loose things thrown about for a minute among eight bots: a step takes 0.06 ms in the middle, 5 ms at 99 of 100, 34 ms once; nothing gets lost | `outbreak-cli stress`, on a server and not on a headset |
| A guest shoots over a line that loses packets: the same wounds, ammunition and death for everybody, and nobody sees a creature fall before it has | `NetTests` |
| Load in a full arena: 1.7 ms of game for each picture (2.2 ms at 95 of 100), about 60 draw calls and 134,000 triangles | Chromium on a server, not on a headset |
| Mouse and keyboard | `DeskPlayTests` press the keys: starting a mission with clicks, taking and throwing, every machine with one key, climbing, reading the first paper, walking at 10 to 60 pictures a second. In Chromium with real key and mouse events: the menu, the band, the first paper, the start page and back. Not yet played by a person at a desk. |
| Single player: every mission from beginning to end, every saved place, all three endings, expeditions of all three routes, all six arenas | a scripted player with real hands does it in the tests. On Hard it wins most tries, on Nightmare it is often caught, as it never hides |
| Every line of the story has a voice, every document and recording can be found, everything the growth tree and the clothes ask for exists | tests |
| Browser: all ten missions and all six arenas are entered and left again without an error; the first mission also in the emulated Quest 3 | Chromium |
| Browser without internet: the page starts again and a mission is played | Chromium with the line cut |
| Hide and seek: rules, tagging by hand and not through walls, all five kinds, bots on both sides, every hiding place can be reached and searched | `SectorTests` |
| Hide and seek between two browsers over the internet's PeerJS server: a round from the draw over the hunt to the results, back to the lobby and into the next round | Chromium |
| Hide and seek and the staff in the emulated Quest 3: a round starts; taking the staff from the hip, the next spell, casting | Meta's emulation runtime, no errors |
| Spells: what each does, what it costs, not through walls, bots cast them, desk and headset | `SpellTests`; two browsers over the internet see the same spells |
| Browser: the first picture comes late, as on a slow device; the game still starts (it did not before 31 December) | Chromium with the pictures held back |
| Every draw of tasks can be finished | tested over many seeds |
| Eight players over real sockets, a killed host replaced by the next player, a lost connection picked up again, bad networks (delay, loss, doubled packets) | `Tools/Sim/net-test.sh` and the tests in `NetTests` |
| All scripts against the real Unity 6000.3.28f1 and package assemblies, for the headset and for the editor | `Tools/Unity/check.py`: everything compiles |
| All 68 shader variants for Vulkan | `Tools/Unity/shaders.py`: everything compiles |
| Browser: start page, lobby, training, a whole match to the results and back | Chromium. No errors; memory stayed at 95 MB for the game and 37 MB for the page |
| Browser, over the internet's PeerJS server: joining by code, quick play into a public lobby, friend request, acceptance, online state, invitation, voice in both directions, a broken connection, **the host crashing in the middle of a match and the next player taking over**, coming in late at the new host | two to four separate browsers on one computer, with a synthetic microphone |
| Browser: name, friend code, friends and career are still there after reloading | Chromium |
| Browser: starting a match goes dark for about 0.3 seconds. On a line of 40 Mbit/s, started straight after the page had opened, one waits in the lit lobby until the facility has arrived; with a line that is cut on the way too | Chromium with a slowed line |
| Browser VR when something goes wrong: the headset refuses, programs do not build or take long, drawing fails, the page crashes. It either goes on another way, or leaves VR and says on the start page what is known. That line is kept in the browser (`outbreak9.headset`) and is not sent anywhere | the same emulator, with each of these faults put in on purpose |
| Browser VR: entering, pushing off with the hands, both eyes drawn at once and one after the other, the eyes are where the game says the head is (lobby and match, turned too), starting a match, leaving | Meta's *Immersive Web Emulation Runtime* imitating a Quest 3, plus a stand-in for the layers it lacks |
| The wand: each of the 33 spells does what it says and everybody can cast them from the start; mana, rest, points and levels are checked by the host; nothing is learned from casting at nothing; the way from level 1 to GOD; elements; everybody is sent the same; eight gods casting 118 spells in 14 seconds stay inside the limits and leave nothing behind (about 1.3 ms a picture here) | tests |
| Signs: 33 signs drawn 30 times each, crooked, stretched and trembling, at most 3.5 in 100 misread; scribbles; parts of the wrong size, rounded, tilted, squeezed, hooked or missing (98 in 100 understood from an ordinary hand, 90 from a very bad one); parts in another order; greater spells have longer signs; drawing, holding, throwing and letting go at a desk and in a headset | `MagicPlayTests` |
| Browser: signs drawn with a real mouse, a gamepad and a finger are recognised, held and thrown | Chromium, the last two by imitation |
| Browser: wand, wheel, spellbook and casting with the keyboard, a gamepad and the buttons of a telephone; level, spells and chosen place are there after reloading; a damaged file is set aside and the older copy used | Chromium, the last two by imitation |
| Browser VR: the wand is drawn at the belt, draws a sign that is recognised and thrown, shows all signs, goes back when let go | the same emulator |
| Browser: a sign drawn by one is seen by the other, both ways, over the real meeting service | two Chromium windows on one computer |
| Every spell and the look of every rank was looked at in pictures from the browser game, each at three moments | Chromium |
| All 33 spells in an arena with waves of more creatures than there are players: nothing breaks, the faces fit, and the light stays inside its budget | `MagicPlayTests` |
| The animals that spells call: every body can be drawn, hooves meet the floor and do not slide, wings beat together, and running, walking, standing, gliding and leaning go over into each other without a jump | `FamiliarTests` |

## Not tested

- **Nothing has run in the Unity editor, and there is no APK yet.** Both need a Unity licence, which only you can activate ([BUILD.md](BUILD.md)). Compiling proves that names and types are right, not that every setting, import and pass behaves. Expect to fix some things on the first start.
- **No real headset.** On the first try on a real one, the version of 27 December showed only grey. The cause is not known for certain; everything that could lead to it has been changed. Each eye is now drawn in the usual way, one after the other; both at once is quicker but has to be asked for with `?both=1` until it has been seen to work. Frame rate, comfort, reach, haptics and how frightening it is have to be judged on a Quest 3. A step of the game takes 1 to 3 milliseconds in the browser here and a view has up to about 50 draw calls and 140,000 triangles, which should fit into 72 frames a second, but that is an estimate.
- **Unity's online services** (Relay, Lobby, Friends, Cloud Save, Leaderboards, Moderation): written and compiled, never connected.
- **Players in different homes.** The browser tests ran on one computer. Real networks between the players were only simulated.
- **Ears.** Loudness and balance were measured, not listened to. That includes the 87 spoken lines of the campaign.
- **How fighting feels.** Weight, recoil and reach of the weapons are numbers that no human arm has tried yet. The same goes for how frightening it is.
- **A person playing the campaign.** The scripted player knows every way and needs one to two minutes for a mission. Somebody who looks round, reads and hides will take many times that, but the brief's five to seven hours for one run through ten missions are not reached: two to three is a fair guess. Expeditions, arenas and New Game Plus add to it.
- Safari and Firefox.

## Known limits

- The host's connection matters: everybody plays through that device.
- Over Unity Relay the match ends when the host leaves. On the same network and in the browser somebody takes over.
- In the browser there is no cloud save, no leaderboards and nobody to receive reports; muting and blocking work. Some strict networks do not let browsers connect to each other ([ONLINE.md](ONLINE.md)).
- Bots are good company, not good players. Among bots alone about half of the OUTBREAK matches end with somebody escaping, after five minutes on average; people should take longer. The numbers to change that are in `Balance.asset`.
- One facility for matches with others, and a second one for hide and seek. Tasks, items, routes, events and exits change from match to match; the building does not.
- Interface and speech are in English.
- Hand tracking without controllers is not supported.
