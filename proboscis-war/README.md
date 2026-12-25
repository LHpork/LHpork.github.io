# Proboscis War

A multiplayer VR war that never ends. Two armies of proboscis monkeys, the Red Noses and the Blue Noses, fight over eight maps with blasters, tanks and helicopters. You run and climb with your arms.
It runs in a headset's browser through WebXR, so there is nothing to install. It is made for a standalone headset such as a Quest. It also works on an ordinary screen with mouse and keys, and on a phone.

## Play

Once this folder is on `main`, GitHub Pages serves it at **https://lhpork.github.io/proboscis-war/**. Open that in the headset's browser and press **Enter VR**.

On this computer:

```bash
npm install
npm start
```

Then open http://localhost:8090. For a Quest on a USB cable: `adb reverse tcp:8090 tcp:8090`, then open the same address in the headset.

**PLAY** joins the fullest public battle, or starts one. **PUBLIC LOBBIES** shows them all. **CREATE LOBBY** gives you a four-letter code for your friends. Up to 16 people share a battle, and computer soldiers fill both armies.
When a battle ends, everybody votes for the next map and mode, and it goes straight on. You can join in the middle of a battle.

| | Headset | Screen |
|---|---|---|
| Run | Push the ground back with one hand after the other. Or walk with the left stick (Settings) | W A S D |
| Jump | Push down hard | Space |
| Climb | Hold grip on almost anything, pull | Headset only |
| Look, turn | Your head, right stick (in steps or smoothly) | Mouse |
| Fire | Trigger | Left button |
| Aim | Both hands on the gun, look through the sight | Right button |
| Reload | B, or take a cell from the pouch at your belly and push it into the gun | R |
| Change gun | A, or reach to your right hip or over your right shoulder and squeeze | Q or the wheel |
| Throw your gadget | Squeeze at your left hip, swing, let go | G |
| Get in or out | X near a vehicle | E |
| Drive | Grab the wheel, the levers or the stick. The right trigger drives, the left one brakes. The left stick works too | W A S D, Space, C |
| Change seat | Left stick click | Tab |
| Menu | Y | Esc |
| Talk | Speak, once you have switched your microphone on | Hold V |

Settings has a left-handed layout, seated play, turning, tunnel vision against dizziness, volumes and picture quality.

## What is in it

- **Maps**: Proboscis Basin (jungle, the main one), Camp Sandstorm (desert base), Frostbite Ridge (snow), Rust City (abandoned city), Kahuna Atoll (islands), Old Timber Line (forest), Banana Air Station (airfield), Red Nose Canyon.
- **Modes**: Team Deathmatch, Capture the Flag, King of the Hill, Domination, Vehicle Warfare, Large-Scale Battle.
- **Vehicles**: tank, humvee, jeep, truck, armoured transport, helicopter. All of them take passengers, and some have a second gun.
- **Weapons**: twelve, in six classes, and four gadgets.
- **The war**: day and night, weather, and a new world event every two hours. Ranks unlock coats, hats and vehicle paint. They come from playing only; nothing is for sale.

## Good to know

- **There is no server of our own.** The first player's browser runs the battle and the others connect straight to it (WebRTC). If that player leaves, another one takes over. To find each other, browsers use the free meeting service of PeerJS (`0.peerjs.com`). If that is down you can still play alone against the computer. Some strict school or office networks do not let players connect.
- **The war scoreboard is a tally among friends.** Every device keeps a copy, and players compare theirs whenever they meet. It spreads as people play together. A cheat could write nonsense into it.
- **Voices** go straight from player to player, are not recorded, and get quieter with distance. Under *Players and voices* you can switch off your microphone or mute anybody.

## How it is put together

Plain JavaScript modules, no build step. `src/main.js` is the page, `game.js` a battle on screen.

| Part | Files in `src` |
|---|---|
| Rules of a battle, without any graphics | `battle` `modes` `war` `warboard` `arsenal` `fleet` `bots` `driver` `nav` |
| The world | `maps` `terrain` `structures` `flora` `solid` `sky` `surfaces` `textures` `battlefield` |
| You | `player` `locomotion` `input` `cockpit` |
| What it looks and sounds like | `monkey` `uniform` `wardrobe` `gunsmith` `garage` `carview` `fx` `hud` `menu` `parade` `audio` |
| Online | `lobby` `net` `wire` `voice` |

**A new map** is one more entry in `src/maps.js`: its hills, roads, zones, plants, weather and what stands on it. **A new mode** starts in `src/modes.js`, **a new weapon** in `src/arsenal.js`, **a new event** in `EVENTS`.
**After adding a file**, put it into the list in `sw.js` (`npm test` tells you if you forget). When you change the kind of messages players send each other, raise `VERSION` in `src/config.js`, so that old and new copies do not meet.

## Tests

`npm test` checks the rules, all maps and vehicles without a browser, in about a minute. The rest play the real page in a hidden browser, with an emulated Quest 3 where it matters:
`npm run test:vr`, `test:cars`, `test:comfort`, `test:screen`, `test:keys`, `test:net`, `test:public`, `test:maps`. They need Playwright's browser (`npx playwright install chromium`).

## Where things come from

- The monkey's body and fur, the lobby code and the voice code come from [Sworm](https://github.com/LHpork/Sworm), by the same creator.
- Ground, building and plant scans are from [Poly Haven](https://polyhaven.com) (CC0). `tools/` shows which ones and how they were packed.
- [three.js](https://threejs.org) and [PeerJS](https://peerjs.com) (both MIT), and the typeface Lilita One (SIL Open Font License). Their licences lie next to them.
- Vehicles, weapons, uniforms, buildings and all sounds are made by the code itself.
