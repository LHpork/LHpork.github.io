# Assets

Everything the player sees and hears lives in `Assets/OUTBREAK/Resources` (about 124 MB of sources; the APK compresses textures to ASTC). It is made by the scripts in `Tools/`, so it can be changed and made again. No asset packs were used.

## What there is

| | Number | Made by |
|---|---|---|
| Quarantine Site 09, holding area (lobby), training block | 116, and a few more for the two small levels: mesh files, one or two per room | `Tools/Art/facility.py` from the levels in `Scripts/Simulation/Level` |
| Baked light, two states (mains, emergency), reflections for every room, light probes | 3 levels | `bake.py` (path tracing with Embree) |
| Bodies: subject, the subject on legs (`person`, for keyboard and mouse), Stalker, Howler, Brute, Spore | 6, with 31 to 37 bones, 9,000 to 13,000 triangles, two 1024 textures each | `bodies.py`, `figure.py` |
| Things: doors, levers, valves, terminals, equipment, objective pieces, broken versions | about 100 kinds | `things.py`, `props.py`, `growths.py` |
| Things to wear | 14 hats and backs as meshes, 73 looks in all | `wear.py`, `Cosmetics.cs` |
| Surface textures | 16 layers of 1024 | `textures.py` |
| Signs, stains, notes, warnings | one sheet of 4096 x 2048 | `decals.py` |
| Letters and icons, smoke and sparks | two sheets of 1024 | `sheets.py` |
| Sounds | 292, 19 minutes: 45 creature voices, 67 impacts, 43 lines of speech, 21 pieces of music, and ambience, machines, interface | `Tools/Audio` |
| Icon, splash, cover | from the game's own scenes | `Tools/Viewer/film.mjs`, `cover.py` |
| Shaders | 9 | written for this game |

## Where it came from

| Source | What | Licence |
|---|---|---|
| [Poly Haven](https://polyhaven.com) | Photographs behind 7 of the 16 surface layers: `concrete_wall_007`, `garage_floor`, `green_metal_rust`, `grey_oak_veneer_01`, `poly_wool_herringbone`, `rusty_metal_02`, `worn_mossy_plasterwall` | CC0 |
| [ElevenLabs](https://elevenlabs.io) | Recorded takes for creature voices, impacts, machines and the announcer (`Tools/Audio/takes.opus`), cut and processed by `cuts.py`; and the voices of the campaign (`Tools/Audio/story.opus`), cut and processed by `story.py`: Dr. Voss (Arthur), Mara (Veronika), the Administrator (Cinna), Wren (Johnny Kid), Dr. Okafor (Ms Hyde), Tomas (Toby), the guards on the tapes (Tim), the organism (Matthew Schmitz). All are synthetic voices from ElevenLabs' library. Made with **the account connected to this project**; about 7,100 credits | The terms of that account's plan. **Check that the plan allows commercial use before you sell the game** |
| Saira Stencil One, Barlow Condensed, Share Tech Mono, Special Elite, Permanent Marker | Lettering | SIL Open Font License or Apache 2.0; the texts are in `Tools/Art/fonts` |
| [PeerJS](https://peerjs.com) 1.x | Introduces browsers to each other (browser version only) | MIT, `play/vendor/peerjs.LICENSE.txt` |
| .NET 8 runtime | Runs the game in the browser | MIT |
| Unity packages | see [BUILD.md](BUILD.md#packages) | Unity Companion License |

All music, ambience, interface and movement sounds not listed above are synthesised by `synth.py` and `music.py`. All meshes, creatures and characters are original.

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
