# OUTBREAK

A multiplayer VR horror game for Meta Quest 3 and 3S. Eight containment subjects wake up in **Quarantine Site 09**, a flooded, half-dead laboratory under the ground. One of them is infected. The others have to get the way out working and leave; whoever is caught changes sides and goes on playing as a hunter.

Or alone: **THE DESCENT**, a story in ten missions, with expeditions and a last stand beside it, all of it without internet and without other people.

There is no walking stick. You move with your arms: push off floors, walls and ledges, hang on edges, pipes and ladders, swing, vault, throw yourself across a gap.

![The Stalker, the Howler and the Spore in the containment block](play/art/cover.webp)

## Two ways to run it, one game

| | What it is | State |
|---|---|---|
| **Unity project** (this folder) | Unity 6.3 LTS, URP, OpenXR, Vulkan, for Quest 3 / 3S as an APK | Complete source. All scripts and shaders compile against the real Unity 6.3 assemblies. **It has not yet been opened in the Unity editor or run on a headset**, because that needs a Unity licence: see [docs/BUILD.md](docs/BUILD.md) |
| **Browser version** ([`play/`](play/)) | The same rules, levels, creatures, sound and net code, compiled to WebAssembly, with its own WebGL 2 renderer and WebXR | Playable now in the Quest browser or on a computer with mouse and keyboard. Tested in Chromium and with an emulated Quest 3, not yet on a real one |

Everything that decides how the game plays is in one engine-free assembly, `Outbreak.Simulation`. Both versions run it, and so do the tests. A rule changed once is changed everywhere.

**To try it quickly:** once this branch is merged, open <https://lhpork.github.io/outbreak/play/>. Locally:

```bash
python3 -m http.server 8000
```

from the root of the repository, then open <http://localhost:8000/outbreak/play/>.

## What is in it

- **Movement** by hand contact: momentum, friction by surface, climbing, wall jumps, ledges, vaulting, ceilings, slides, swimming through flooded rooms, recovery when stuck.
- **Single player**, behind its own machine in the lobby: a campaign of ten missions with three endings, CONTAINMENT EXPEDITIONS (drawn anew each time, go deeper or get out), LAST SURVIVOR (waves in five places), abilities, a growth tree, things to make, an archive to fill, four difficulties, New Game Plus. How it works: [docs/DESIGN.md](docs/DESIGN.md#alone).
- **HIDE & SEEK**, on a map of its own, *Sector 12, the forgotten recreation wing*: one seeker, seven who hide, in cafeteria, dormitories, greenhouse, laundry, medical storage, archive, recreation hall and the tunnels and vents below. One climbs into wardrobes, ovens and laundry baskets, pulls curtains shut, crawls under beds and lies on top of shelves; every place has a way in, a way out and a way to be found. Five kinds of round, four abilities for each side, and the next round follows without a stop. How it works: [docs/DESIGN.md](docs/DESIGN.md#hide-and-seek).
- **Three more modes with others**: OUTBREAK (one hunter, whoever is caught joins them), HUNT (two hunters from the start and nothing to repair: stay alive for six minutes), BLACKOUT (the lights are out until somebody gets them back, one area at a time). Plus a training course and private matches with your own rules.
- **Four creatures**, each a different way of hunting, with upgrades that always cost something: Stalker (silent, climbs), Howler (hears everything), Brute (breaks doors), Spore (gas and growths).
- **Fighting back**, with things that have weight: shock baton, flare pistol, bolt launcher, chemical disperser, pipe, fire axe, and one device nobody explains. Swung, fired and loaded by hand; little ammunition; nothing hits through a wall. A creature that is hurt staggers, breaks off, limps, loses a limb or gets furious. Each kind has a weakness of its own, and running or hiding stays as good an answer.
- **A wand and 33 spells** for every person, in every mode but hide and seek (and where the lobby's own rules say no). **Spells are not chosen from a list: you draw their sign in the air, in one stroke, and the game recognises it.** The line burns behind the tip of the wand, becomes the true sign, and hangs there in turning seals until you throw it. The wand hangs at the belt, comes out by itself and grows with its owner through eight ranks, from NOVICE to GOD at level 201 to 250. **Nobody has to earn a spell: all 33 are open from the first minute, and the greater a spell, the harder its sign is to draw.** Each has a look of its own, from its seal to what it leaves behind. Spells are improved with points, practised and set off against each other: ice shatters, wet things conduct, fire in a storm spreads. How it works: [docs/DESIGN.md](docs/DESIGN.md#the-wand).
- **Five more spells**, cast with an arcane staff: missiles that find their way, a vortex of fire and ice that pulls and bursts, spectral hands that hold, crimson lightning that jumps from one to the next, a golden barrier nothing strikes through. Alone in the arena THE WIZARD'S TRIAL and deep in expeditions; with others if the lobby's own rules say *Everyone has a staff and five spells*.
- **More of them, alone**: Mimic, Lurker, Splitter and Crawling One in later missions, expeditions and arenas, and three large ones that change as they are fought.
- **Creatures and people that remember**, alone: some creatures come back, know how you fight and hide, and keep their scars. People remember what you did for them or did not, tell each other, and talk accordingly in the Refuge between missions. All of it is worked out on the device.
- **A building that keeps its marks**: broken doors and glass, growth in four stages, water that carries current, scratches, cables that come down, dust and wet footprints. Trolleys and heavy cases to drag in front of a door, things that fall as heavy as they are.
- **Six kinds of tasks** done with the hands: power, samples, access, repair, synthesis, lockdown. Which ones and where changes every match, and a check makes sure that the draw can always be finished.
- **Bots** for both sides that hear, see, search, remember and lose track, so a match always has eight in it, even alone.
- **Online** for up to eight: quick play, public and private lobbies, codes, friends, invitations, map vote, voice that carries only as far as it would in the building. Details and limits: [docs/ONLINE.md](docs/ONLINE.md).
- **A fair draw for the first infected.** It is a queue: whoever has waited longest goes first, chance only decides between equals, and nobody waits for more matches than there are players. Everyone can see the queue, and anyone can decline.
- **Career**: levels, missions, cosmetics, a collection of documents from the site. Nothing is for sale. In matches with others only magic makes anyone stronger, it comes from playing alone, and the lobby's own rules can switch it off.
- **Comfort**: seated or standing, snap or smooth turning, vignette, movement assistance, left handed, subtitles, text size, three colour vision modes, fewer flashes, less or no blood, a clear view when hurt. In a headset the game never turns, shakes or bobs the camera; on a flat screen large spells shake the picture a little, and a setting takes that away.

## Controls

| In the headset | |
|---|---|
| Push with open hands | move |
| Grip | hold, climb, pick up, pull up a friend |
| Trigger | use what you hold, press screens; fire, or switch the baton on |
| Weapons | let go of one at your hip and it hangs there; empty hand to the waist: a round, then bring it to the weapon; B or Y opens it; close hands: it changes hands |
| Arcane staff | grip it at your hip; trigger casts where it points; B or Y: the next spell |
| Wand | grip it at your belt, in front of the hip on the other side; let go and it goes back; hold the trigger and **draw a sign in the air**, let go: the spell hangs at the tip; pull the trigger again: it flies where the wand points. Shields and the like work at once. Upper button of that hand held: all signs you know; pressed shortly: let the spell go |
| A / X, B | first and second power, or change item |
| Y or menu | menu |
| A / X, or the wrist | alone: the ability you carry |
| Right stick | turn; press to talk |

At a desk you look at a thing and press one key, and the hands do what is needed there. A line in the middle of the picture says what that would be.

| Mouse and keyboard | |
|---|---|
| W A S D, mouse, Shift | walk, look, run |
| E or right button | take, open, pull, press, put in; hold to turn wheels, to help somebody up |
| Left button | use what you hold; strike; press screens |
| Space, then W; C | jump and hold on to edges, ladders and pipes, climb; duck or let go |
| G, X, Q | throw, put down, the other hand |
| F, 1 to 9 | hang on the belt, take from it (alone) |
| R; Z | load the weapon; take it from the hip or hang it there |
| Left button; R | with the staff: cast; the next spell |
| T | the wand: take or put away |
| Left button held, mouse | **draw the sign of a spell** in the air; let go, aim, and click to throw it |
| Y held; K | all signs you know; the spellbook |
| ] | let a held spell go. All wand keys can be changed in the spellbook, and who cannot draw can set there that spells are chosen from a wheel |
| R; Tab; V | with no weapon to load: ability (alone); the band with orders and MAKE; push to talk |
| Esc; H | pause and settings (speed of the mouse, field of view); all keys |
| 1 to 4 | hide and seek: what your side can do |
| As a creature | left button strikes; right button, Q and R: hold and let go for the powers |

With a **gamepad**: Y wand, right trigger held and right stick draw a sign, right trigger throws it, left bumper held shows all signs, right bumper lets a spell go, View the spellbook, A jump, B duck, X use. On a **telephone or tablet** buttons appear at the first touch; hold DRAW and move the finger.

## Where things are

```
Assets/OUTBREAK/Scripts/Simulation   the game: movement, rules, creatures, bots, net, screens, sound direction (no engine)
Assets/OUTBREAK/Scripts/Engine       what connects it to Unity: headset, picture, ears, online services
Assets/OUTBREAK/Scripts/Editor       set up, check and build
Assets/OUTBREAK/Resources            meshes, textures, baked light, sounds, shaders, Config/Balance.asset
Assets/OUTBREAK/Tests                tests of the rules (EditMode) and of the running game (PlayMode)
play/                                the browser version
Tools/                               what made the art, the sound, the light and the browser version, and the test runners
```

- [docs/BUILD.md](docs/BUILD.md): making the APK, signing, testing, building the browser version
- [docs/ONLINE.md](docs/ONLINE.md): what online play needs and which credentials
- [docs/DESIGN.md](docs/DESIGN.md): how the code is put together, and how the original brief maps onto it
- [docs/ASSETS.md](docs/ASSETS.md): every asset, where it came from and under which licence
- [docs/TESTS.md](docs/TESTS.md): what was tested, what was not, and the known limits
