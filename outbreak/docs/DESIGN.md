# How it is put together

## One game, two shells

```
                 Outbreak.Simulation            plain C#, no engine, 60 steps a second
  Locomotion  World  Navigation  Level          moving, colliding, finding the way
  Match  AI  Progression                        rules, creatures, bots, career
  Net                                           channel, snapshots, sessions
  Play  Show                                    hands to commands, screens, particles, which sound when
        |                          |
  Outbreak.Game (Unity)      Tools/Web + play/ (browser)
  headset, picture, ears,    headset, picture, ears,
  microphone, services       microphone, PeerJS
```

The shells contain no rules. They bring in poses and buttons and get back lists: rooms to draw, things, bodies, particles, panels, voices, vibrations. This is why the browser version exists at all, and why a whole match can be tested in seconds.

- **Movement** (`Locomotion/ArmLocomotion.cs`). Hands are spheres that stop at surfaces. The body is moved by how far a planted hand has been pushed or pulled; letting go keeps the speed of the last moments. Surfaces differ in grip and bounce. Numbers: `LocomotionTuning.cs`.
- **Match** (`Match/`). The host runs it. State is a fixed set of records, sent as differences. Clients predict only themselves.
- **Creatures and bots** (`AI/`). Senses give impressions with a place, a strength and an age. Ten states (Idle, Patrol, Investigate, Listen, Search, Chase, Attack, Recover, Retreat, Regroup) act on them; each class weighs them differently. Sound travels through doors and corridors, not through walls. Bots know only what they have sensed.
- **Net** (`Net/`). Unreliable packets below, a reliable channel with acknowledgements above, voice and poses beside it. A guest who loses the connection keeps the seat for a minute while a bot looks after the body.
- **Picture**. All light is baked twice (mains and emergency) and blended per room; up to six moving lamps are added in the shader. No post effects, no shadows at run time, one material per kind of surface, so a room is one or two draw calls.

## Alone

`Simulation/Solo/` puts a story on top of the same match. It is the same `Match`, with one player, no net and a `Solo` attached that decides what comes next.

- **`SoloPlan`** says what to play: mission, expedition or arena, difficulty, seed, saved place. `Solo` has the belt, abilities, supplies and voices. `Story` (a list of beats: what to do, when it is done, what happens then), `Expedition` and `LastStand` are the three kinds.
- **`Director`** watches health, time in danger, noise and progress and moves between Calm, Unease, Suspicion, Threat, Hunt, Chase and Relief. It decides who may be about and when it is quiet again. It never puts a creature where the player can see it arrive and never tells one where the player is.
- **Creatures** are the ones from the matches with memory that fades, a character each, and habits: a hiding place used too often is looked into sooner. Harder levels make them hear, see and remember better, and send more of them. They do not get more health. The Warden and the Origin exist only here.
- **`SoloSave`** is a file of its own (`descent.sav`), with a version, a checksum and a second copy. Missions are saved at each beat that says so and by hand in safe rooms. Nothing in it needs an account.
- **`Understudy`** plays every mission, expedition and arena in the tests, with real hands:

```bash
cd outbreak/Tools/Sim/Cli && dotnet run -c Release -- story 0 normal 5
```

  (`run containment hard 10 3` for expeditions, `stand 0 normal 5` for arenas).

The browser version keeps all its files on the device (`play/sw.js`) once they have been fetched, so that it starts without a line.

## Wounds, weapons and what follows

- **`Match/Arsenal.cs`** has a line for every weapon, **`MatchCombat.cs`** what a blow does (where it landed, with what, on whom), **`MatchWeapons.cs`** firing, loading, current and hips. All of it runs at the host. A guest asks with a command; what is seen falling has fallen there.
- **`Match/Breeds.cs`**: the special kinds are one of the bodies with other numbers, size and colour, and a brain that uses it differently.
- **`Show/BodyWounds.cs`** and **`Show/Remains.cs`** turn wounds into poses, missing limbs, stains, trails and pools. They only read the match and never change it. How much blood there is, is one number in the settings, 0 included.
- **`Solo/Boss.cs`**: three lives each, each with something in the room that hurts more than a weapon does. They can be outlasted as well. **`Solo/Encounters.cs`**: a creature behind glass, two at once from both ends.
- **`Play/PlayerWeapons.cs`** is a weapon in a hand of a headset, `DeskPlayer` moves the same hands with keys.

## Spells

- **Rules**: `Match/Spells.cs` has the numbers of each spell, `Match/MatchSpells.cs` what it does. The staff is a weapon like the others (`ItemKind.Staff`); its charge is its power, its mode the spell. Let go, thrown or lost in a fall, it is back at its owner's belt at once (`Returns`); only with weapons at both hips does it fall. The host decides who is hit. Vortex, hands and barrier are hazards, so they travel with everything else that is dangerous; casting, hits and endings are events.
- **Light**: `Show/Magic.cs` builds one mesh of at most 2,400 faces for all spells of all players, drawn with one call. The seals, runes and domes are arithmetic in the program `magic` (`play/src/look.js`, `Resources/Shaders/Magic.shader`), no pictures. With fewer flashes set, the lights pulse less.
- **Sounds**: made in `Tools/Audio/spell.py`.
- **Where**: `Arena.wizard`, expeditions from depth 3, `MatchRules.spells` in private rules. Not in hide and seek.

## The wand

Everybody who plays a person has one. It is part of the body, not a thing that lies about: it needs a free hand, and hangs at the belt when something else is picked up.

- **Signs.** Every spell has a sign of one stroke (`Play/Signs.cs`), simple for the small ones and intricate for the great ones. Close enough is enough: a stroke is turned into 64 points at equal distances, moved to its middle and brought to one size, and laid beside every sign in two ways. One is elastic, so that parts may be too long, too short or too round; the other looks at the picture alone, so that the parts may come in any order. Signs may be drawn from both ends, round ones from any point, turned by up to 24 degrees, with a hook at either end. The sign the stroke is most like wins, if it is like one at all (`Limit`). Measured with imitated hands (`MagicPlayTests`): an ordinary one is understood nearly always, a very bad one nine times in ten, and about one scribble in twelve means something. All spells are open to everybody; what stands before a great one is the longer sign. Nothing is sent anywhere for this.
- **From stroke to spell.** `Play/Mage.cs` keeps the stroke (`Begin`, `Trace`, `Finish`), then the held spell for 20 seconds. In a headset the tip of the wand draws; at a desk the view waits while the mouse draws on a plane before the eyes. What is thrown goes the same way through the host as before. Others see the trail, the seals and the held spell through two bits of the state (`Guise.Draws`, `Guise.Holds`). The look is in `Show/MagicSigns.cs`. Off in the settings (`signs`), spells are chosen from a wheel and eight places.
- **The rules** are in `Match/Arts.cs` (the table: damage, reach, size, mana, rest, wind-up of all 33) and `Match/MatchArts.cs` (what each one does). Everything is decided by the host: whether there is mana, whether it has rested, where it can come from, what it hits and what it teaches. Others only ask.
- **Learning.** Experience comes from wounds, kills, tasks, rescues and healing that was needed. Casting at nothing teaches nothing, and the same creature teaches less and less. Level 250 is the top. Spells are not among what a level gives. Each rank gives something lasting: faster mana, longer reach, tougher skin.
- **Improving.** One point a level, up to five steps for each spell, and practice of its own that grows with use that counted.
- **Elements.** Arcane, fire, frost, storm, void and light. Every kind of creature has one it cannot bear. What the last spell left behind answers the next one: SHATTER, STEAM BURST, OVERLOAD, SUPERCONDUCT, FIRESTORM, ECLIPSE. The large ones are held or stopped for a moment only.
- **What one sees** is in `Show/Magic*.cs`: five moments for each spell (gathering, cast, flight, impact, fading), drawn as at most 4800 faces with one shader, `Magic.shader` and its twin in `play/src/look.js`. Four levels of detail; less is drawn with distance. Somebody's own large spells are placed so that they do not blind them. `Show/MagicOwn.cs` gives every spell what only it has: its seal, what grows at the tip while it gathers, how it leaves, what it does where it hits, and what stays. Two things keep this bearable, after the way large engines budget their effects: the layers at a tip grow softer with the rank (`Hush`), and all light of all spells has one budget (`Temper`), so that the view is never only white.
- **What is called.** `Show/MagicFilm.cs` adds what the great spells call: horses of coal and embers, a hooded shade, a pack of wolves, a silver stag that guards, ravens, a bird of fire. `Show/Familiar.cs` moves them: recorded gallops, walks, leaps and wingbeats (`Moves.cs`, kept in the body's own file) are mixed by speed, hooves meet the floor, and breathing, panting, ears, tail and gaze go on top. Where the bodies and movements come from stands in [ASSETS.md](ASSETS.md).
- **The wands** are made in Blender by `Tools/Art/wands.py`, one for each rank. The sounds are made by `Tools/Audio/arts.py`.
- **The grimoire** (`Progression/Grimoire.cs`) is a file of its own with a checksum and an older copy beside it. It is written 20 seconds after a change, after everything that matters, and on leaving. If it cannot be read, it is tried again, then the copy is used and the damaged one is set aside; it is never written over with an empty one. What is learned meanwhile is added once the old one can be read.
- **Going from host to host.** The grimoire travels with its owner. A host checks that what it is told can be true (points, levels, spells), but there is no central server, so a file somebody has changed on their own device cannot be told from an honest one.

## Heads, memories and the building

Nobody in here asks a service or a language model anything. All of it is rules and lists that run on the device, and the same life always leaves the same memories.

- **`Mind/`**: a `Mind` has working memory (seven things, for seconds), episodes (what happened, who, where, how it felt), facts made of what repeats itself, bonds to others, and a temper. What is unimportant fades, what mattered stays. Nothing gets in except through `Live` (it was there and could see or hear it) and `Told` (somebody said so, and is trusted that far). `Chronicle` holds the souls and what became of each place; it lies in `descent.sav`, version 3, and older files are taken over.
- **`AI/Senses.cs`** is the one way of seeing and hearing for creatures and people alike.
- **`AI/HunterMind.cs`**: what a creature makes of what it has learned about you, how it stands to the world just now, and how it holds on to a grudge or an injury. **`Solo/Companion.cs`, `People.cs`, `Remarks.cs`, `Refuge.cs`**: people who do what they are like, choose their words by what they remember, and live in the Refuge between missions.
- **`Solo/Place.cs`**: doors, glass, growth, power and remains are found as they were left.
- **`Show/Gaze.cs`** decides where eyes go: to whoever speaks, to a noise, to what frightens, and away again.
- **`Match/MatchBodies.cs`**: how heavy each thing is and what follows from it. Trolleys and heavy cases are pushed and dragged, never lifted. The host moves them; what is seen and heard of it is made on each device.
- **`Show/Traces.cs`, `Unrest.cs`, `Particles.cs`** are only for the eye and ear. They have fixed sizes and never change the match.

To look into a head, open the browser version with `?inspect` and play alone, on the flat page: the nearest creatures and people show what they know, what they last noticed, what they remember and feel, what they want, and why they chose or dropped it. With others it shows nothing, as it would give them away. The same in a terminal, and a load test that is the same every time:

```bash
cd outbreak/Tools/Sim/Cli && dotnet run -c Release -- mind 3 240 60
```

```bash
cd outbreak/Tools/Sim/Cli && dotnet run -c Release -- stress 60
```

## Hide and seek

`Match/HideSeek.cs` holds the rules, `Level/Sector12.cs` the map, `Level/Hiding.cs` what one hides in, `AI/HiderBrain.cs` and `AI/SeekerBrain.cs` the bots, `Play/ScreensSeek.cs` the screens. It runs on the same match, net code, bodies and movement as every other mode. The host decides everything: who is caught, what opens, which ability works.

- **A round**: lobby, the draw for the seeker (the same queue as everywhere: whoever has waited longest), 40 seconds to hide while the seeker is locked in, the hunt, results. Then the next round starts as soon as all are ready, or with half of them when the time is up, without going back to the lobby.
- **Five kinds**: INFECTION (whoever is caught seeks too), CLASSIC (caught is out; those who hide have to give a sign now and then), DOUBLE TROUBLE (two seekers, shorter), NIGHTMARE (hardly any light), SECRET SEEKER (nobody is told who it is until the first catch).
- **Catching** is a touch of the hand. The host checks the distance between hand and body and that nothing solid stands between them.
- **Hiding places** are ordinary parts of the building. A `Nook` says where the head goes, where one stands before going in, and what shuts it; a front is a device with a `look` (curtain, wardrobe, oven, hatch...), which decides its picture and its sound. Whatever was moved stays moved for all to see.
- **`SectorTests` walks the map**: every place can be entered, left, seen into or touched by a seeker, nobody sticks in a wall, and no room is out of reach.
- **Nothing gives an advantage for playing long.** Rewards are looks: suits, masks, creature skins, gestures, trails, titles.

## Changing the balance

All numbers are in `Assets/OUTBREAK/Resources/Config/Balance.asset` and can be edited in Unity's inspector. To see the effect, let bots play:

```bash
cd outbreak/Tools/Sim/Cli && dotnet run -c Release -- play 40 Outbreak headStart=30
```

prints length, escapes, infections, use of every ability and event over 40 matches. In real matches the host's device adds one such line per match to `matches.tsv`, next to the saved career (`Android/data/com.outbreak.site09/files` on a headset). It names nobody and is not sent anywhere.

## The brief and where it went

The brief asks for certain folders. Rules are kept apart from Unity here, so some names differ:

| Brief | Here |
|---|---|
| Scripts/Core | Engine/Core |
| Player, Locomotion, Interaction | Simulation/Locomotion, Play/PlayerBody.cs, Engine/Player |
| Multiplayer, Matchmaking | Simulation/Net, Play/Online.cs, Engine/Online |
| Infection, Objectives, Monsters | Simulation/Match |
| AI | Simulation/AI, Simulation/Navigation |
| Audio | Simulation/Show (what is heard), Engine/Audio (how) |
| UI | Simulation/Play/Screens*.cs, Show/Ui.cs |
| Progression, Cosmetics, SaveSystem, Settings | Simulation/Progression |
| Scenes Boot, Lobby, Training, QuarantineFacility | the same. The main menu is a place in the lobby, not a scene of its own |
| Prefabs, ScriptableObjects | levels and things are data and generated meshes; Balance.asset holds the numbers |

Where the game departs from the brief, on purpose:

- **OpenXR without the Meta XR Core SDK**: see [BUILD.md](BUILD.md#packages).
- **Bots fill empty places**, so that nobody needs eight friends to play.
- **Creatures hearing the microphone** is off until a host switches it on, and then every player is told.

## Look and sound

Teal and sodium light, emergency red, black where nothing shines. What matters for play is always readable by shape and sound as well as colour. The music listens to how close danger is and grows by layers; silence is used as often as noise.

Materials are physically based, light is baked with bounces, and the colours end in an ACES curve. Lamps that move light up the haze around them, and skin lets a little light through. On a computer with a fast enough card, smooth floors mirror what stands on them and things that move by themselves leave a smear (`?fine=0` in the address turns both off; they switch themselves off when pictures come too slowly). A headset never gets these two: they would cost the 72 pictures a second that VR needs.
