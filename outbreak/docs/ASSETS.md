# Assets

Everything the player sees and hears lives in `Assets/OUTBREAK/Resources` (about 124 MB of sources; the APK compresses textures to ASTC). It is made by the scripts in `Tools/`, so it can be changed and made again. No asset packs were used.

## What there is

| | Number | Made by |
|---|---|---|
| Quarantine Site 09, holding area (lobby), training block | 116, and a few more for the two small levels: mesh files, one or two per room | `Tools/Art/facility.py` from the levels in `Scripts/Simulation/Level` |
| Baked light, two states (mains, emergency), reflections for every room, light probes | 3 levels | `bake.py` (path tracing with Embree) |
| Bodies: subject, Stalker, Howler, Brute, Spore | 5, with 31 to 37 bones, 9,000 to 11,000 triangles, two 1024 textures each | `bodies.py`, `figure.py` |
| Things: doors, levers, valves, terminals, equipment, objective pieces, broken versions | about 100 kinds | `things.py`, `props.py`, `growths.py` |
| Things to wear | 14 hats and backs as meshes, 73 looks in all | `wear.py`, `Cosmetics.cs` |
| Surface textures | 16 layers of 1024 | `textures.py` |
| Signs, stains, notes, warnings | one sheet of 4096 x 2048 | `decals.py` |
| Letters and icons, smoke and sparks | two sheets of 1024 | `sheets.py` |
| Sounds | 599, 37 minutes: 219 lines of speech, 64 voices of creatures and people, 21 pieces of music, 91 impacts, and 204 rooms, machines, things and signals | `Tools/Audio` |
| Icon, splash, cover | from the game's own scenes | `Tools/Viewer/film.mjs`, `cover.py` |
| Shaders | 9 | written for this game |

## Where it came from

| Source | What | Licence |
|---|---|---|
| [Poly Haven](https://polyhaven.com) | Photographs behind 7 of the 16 surface layers: `concrete_wall_007`, `garage_floor`, `green_metal_rust`, `grey_oak_veneer_01`, `poly_wool_herringbone`, `rusty_metal_02`, `worn_mossy_plasterwall` | CC0 |
| [ElevenLabs](https://elevenlabs.io) | Recorded takes for creature voices, impacts, machines and the announcer (`Tools/Audio/takes.opus`), cut and processed by `cuts.py`; and the voices of the campaign (`Tools/Audio/story.opus` and `people.opus`), cut and processed by `story.py`: Dr. Voss (Arthur), Mara (Veronika), the Administrator (Cinna), Wren (Johnny Kid), Dr. Okafor (Ms Hyde), Tomas (Toby), Anna (Emmaline), the guards on the tapes (Tim), the organism (Matthew Schmitz). All are synthetic voices from ElevenLabs' library. Made with **the account connected to this project**; about 7,100 credits | The terms of that account's plan. **Check that the plan allows commercial use before you sell the game** |
| Field recordings | 193 real recordings (`Tools/Audio/field.opus`; `field.txt` names the source of every one): fans, vents, water, wind, sirens, hinges, trolley wheels, metal, glass, cloth, and a melon that came to harm. `field.py` makes the rooms, machines, doors, tools, weapons and flesh out of them. 154 come from the [CC0 collection of lavender.pet](https://github.com/lavenderdotpet/CC0-Public-Domain-Sounds): the packs of Ben Burnes (with CaptSubtle and NazdyNate), [Kenney](https://kenney.nl), the numbered "CC0 SFX" packs and metal_interactions; one from garsipal's ambience for Red Eclipse; both by way of [free-sfx-library](https://github.com/Robj1925/free-sfx-library). 39 come from [Freesound](https://freesound.org), cut for [ESC-50](https://github.com/karolpiczak/ESC-50), only clips whose own licence is CC0, by Adam_N, arseniiv, avrahamy, Bratok999, C_Rogers, chrscrwfrd18, dasebr, DJ Burnham, FEAMEIS, felix.blume, Filipe Chagas, GJOS, guitarguy1985, kd_jack, kingsrow, klangfabrik, kyles, laribum, m1a2t3z4, morosopher, ReadeOnly, RutgerMuller, Ryding, sagetyrtle, stijnjobse, tec studios, thaighaudio, UncleSigmund | CC0. No credit is asked for; thank you all the same |
| Saira Stencil One, Barlow Condensed, Share Tech Mono, Special Elite, Permanent Marker | Lettering | SIL Open Font License or Apache 2.0; the texts are in `Tools/Art/fonts` |
| [PeerJS](https://peerjs.com) 1.x | Introduces browsers to each other (browser version only) | MIT, `play/vendor/peerjs.LICENSE.txt` |
| .NET 8 runtime | Runs the game in the browser | MIT |
| [Grab3D](https://grab3d.com): [Grey Wolf](https://grab3d.com/models/animals/wolf/), [Red Deer Stag](https://grab3d.com/models/animals/red-deer-stag/), [Arabian Horse](https://grab3d.com/models/animals/arabian-horse/) | Bodies of the wolves, the stag and the horses that magic calls. `real.py` makes them lighter, gives them bones and paints the horse as coal and embers. Its author states that they were made with the help of AI and finished by hand | CC0 |
| Grab3D: [Crow](https://grab3d.com/models/animals/crow/), [Phoenix](https://grab3d.com/models/creatures/phoenix/) | The raven and the firebird. They come standing; `birds.py` lays them out in flight. The crow's wings are folded, so its head and trunk are used, and `plumes.py` adds spread wings and a tail of single feathers | CC0 |
| [Quaternius](https://quaternius.com), [Ultimate Animated Animal Pack](https://quaternius.com/packs/ultimateanimatedanimals.html) | How those animals gallop, walk, leap, stand and look about (`Tools/Art/moves`); `moves.py` carries it over to their bones | CC0 |
| ["Raven" and "Bald Eagle"](https://vinish.dev/free-3d-models/premium-birds) by vinish.dev | How the birds fly, glide and bank; changed by `moves.py` to fit other birds | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) |
| Generated photographs (`Tools/Art/photos`) | Plumage of the birds, rags of the hooded shades, glowing embers | made for this game with an AI image generator |
| Unity packages | see [BUILD.md](BUILD.md#packages) | Unity Companion License |

All music, alarms, interface sounds and small electronics are synthesised by `synth.py` and `music.py`. All other meshes, creatures and characters are original.

## Making it again

```bash
pip install -r outbreak/Tools/Art/requirements.txt
```

```bash
outbreak/Tools/Art/all.sh /tmp/outbreak-art
```

`all.sh <folder> rooms bake install` makes only those parts. The whole run takes a few hours, nearly all of it for the light. Sounds:

```bash
python3 outbreak/Tools/Audio/build.py outbreak/Assets/OUTBREAK/Resources/Sound
```

After changing a level, its navigation has to follow: `outbreak/Tools/Sim/bake.sh`.
