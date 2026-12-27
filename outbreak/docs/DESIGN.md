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
