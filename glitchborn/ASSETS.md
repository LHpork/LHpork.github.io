# GLITCHBORN asset register

The shipped game uses local assets. No third-party assets are fetched at play time. Generated material and custom code are separate from the libraries listed here.

## Architecture and furnishings

[Poly Haven asset licence](https://polyhaven.com/license) · [CC0 1.0 Universal](https://creativecommons.org/publicdomain/zero/1.0/). Commercial use and modification are permitted. Credit is voluntary. Only the downloaded assets are included, without site thumbnails or branding. The six materials use 1K diffuse, OpenGL normal and ARM source maps. The models were imported as glTF, decimated, quantized and packed into hotel.bin, hotel.json and two 2048 × 1536 material atlases. Normal XY and roughness occupy RGB. Occlusion is multiplied into albedo. Metallic response uses per-material values.

| Source | Creator credits | Use |
|---|---|---|
| [Decrepit Wallpaper](https://polyhaven.com/a/decrepit_wallpaper) | Rob Tuytel | textures |
| [Dark Paneled Wood](https://polyhaven.com/a/dark_paneled_wood) | Dimitrios Savva | textures |
| [Damaged Plaster](https://polyhaven.com/a/damaged_plaster) | Amal Kumar | textures |
| [Marble Tiles](https://polyhaven.com/a/marble_tiles) | Charlotte Baglioni | textures |
| [Herringbone Parquet](https://polyhaven.com/a/herringbone_parquet) | Jenelle van Heerden, Sergej Majboroda | textures |
| [Rusty Metal 02](https://polyhaven.com/a/rusty_metal_02) | Rob Tuytel | textures |
| [Vintage Suitcase](https://polyhaven.com/a/vintage_suitcase) | Maximilian Schuster | models |
| [Painted Wooden Chair 01](https://polyhaven.com/a/painted_wooden_chair_01) | Kuutti Siitonen | models |
| [Wheelchair 01](https://polyhaven.com/a/wheelchair_01) | Garreth Dean | models |
| [Vintage Wooden Drawer 01](https://polyhaven.com/a/vintage_wooden_drawer_01) | James Ray Cock | models |
| [Vintage Grandfather Clock 01](https://polyhaven.com/a/vintage_grandfather_clock_01) | Yann Kervran, James Ray Cock | models |
| [Vintage Day Bed](https://polyhaven.com/a/vintage_day_bed) | Aron Łyczek | models |
| [Rockingchair 01](https://polyhaven.com/a/Rockingchair_01) | Jorge Camacho | models |
| [Gothic Statue](https://polyhaven.com/a/gothic_statue) | Benny Weimer | models |
| [Antique Ceramic Vase 01](https://polyhaven.com/a/antique_ceramic_vase_01) | James Ray Cock | models |
| [Lantern Chandelier 01](https://polyhaven.com/a/lantern_chandelier_01) | Kirill Sannikov | models |
| [Cardboard Box 01](https://polyhaven.com/a/cardboard_box_01) | Rahul Chaudhary | models |
| [Industrial Wall Lamp](https://polyhaven.com/a/industrial_wall_lamp) | Kuutti Siitonen | models |

## Physical sounds

Kenney Impact Sounds. [Source files and CC0 licence](https://github.com/Boyquotes/kenney-impact-sounds-for-godot/tree/999dd1684873f8b020a3aa5b26e713da21688924). Commercial reuse permitted, no attribution required. The following original Ogg clips are used. Other effects and the reverb impulse are synthesized locally with Web Audio.

- footstep_concrete_000.ogg
- footstep_concrete_002.ogg
- footstep_wood_000.ogg
- footstep_wood_002.ogg
- impact_bell_heavy_000.ogg
- impact_glass_heavy_000.ogg
- impact_metal_heavy_000.ogg
- impact_plate_medium_000.ogg
- impact_soft_heavy_000.ogg
- impact_wood_heavy_000.ogg

## Code, UI and art

| Component | Licence and distribution |
|---|---|
| [Three.js 0.188.0](https://github.com/mrdoob/three.js) and [cannon-es 0.20.0](https://github.com/pmndrs/cannon-es) | MIT. Keep copyright and permission notices. |
| [Lucide Static 1.98.0](https://lucide.dev/license) | ISC with inherited MIT notices. Keep bundled licence text. |
| [Anton](https://fontsource.org/fonts/anton) and [IBM Plex Mono](https://fontsource.org/fonts/ibm-plex-mono) | SIL OFL 1.1. Redistribute with font notices, no standalone sales. Unmodified Latin WOFF2. |
| [ws 8.23.4](https://github.com/websockets/ws) | MIT. Server only. Keep notice with distributions. |
| Title illustration, hotel.webp | Created for GLITCHBORN with OpenAI image generation in the initial build. No third-party reference image. |
| Creature shapes, environment kit, simulated spells, HUD and lighting | Project-specific procedural geometry, code and shaders. |

The browser distribution includes licenses.txt. Source and server installs use npm package notices. Blender 4.3.2 and ImageMagick are offline build tools, outside the shipped game. esbuild, Prettier and Playwright are development dependencies. Run tools/pack.py in Blender with the downloaded model directory after -- and run bash tools/maps.sh with the same directory to repack. Both read the Poly Haven 1K glTF folder structure. The checked-in runtime files require no Blender installation.
