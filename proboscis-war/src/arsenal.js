// Every weapon of the war, as numbers. They are toys of light: blasters that run on power cells, and nothing in here exists.
// damage per bolt, rate in shots a second, cell: shots before you need a new one, spread and kick in degrees, armour: how much of the damage a vehicle feels.
export const CLASSES = { assault: 'ASSAULT', sniper: 'SNIPER', shotgun: 'SHOTGUN', machine: 'MACHINE', launcher: 'LAUNCHER', pistol: 'PISTOL' };
const gun = (o) => ({ bolts: 1, spread: 0.6, kick: 0.6, range: 160, speed: 190, armour: 0.12, auto: true, hold: 'ak47', fore: true, reload: 1.7, glow: '#ffb14a', drop: 0.55, near: 40, ...o });
export const WEAPONS = {
  howler: gun({ name: 'Howler', kind: 'assault', blurb: 'Steady all-rounder', damage: 19, rate: 8.5, cell: 30, spread: 0.75, kick: 0.55, glow: '#ffae3d' }),
  trident: gun({ name: 'Trident', kind: 'assault', blurb: 'Three quick bolts at a time', damage: 23, rate: 14, burst: 3, pause: 0.26, cell: 30, spread: 0.4, kick: 0.5, glow: '#59e0ff' }),
  longnose: gun({ name: 'Longnose', kind: 'sniper', blurb: 'One shot, very far', damage: 96, rate: 0.85, cell: 5, spread: 0.05, kick: 4, range: 420, speed: 420, armour: 0.3, auto: false, zoom: 4, reload: 2.4, glow: '#c78bff', drop: 1 }),
  whisper: gun({ name: 'Whisper', kind: 'sniper', blurb: 'Lighter, quicker, quieter', damage: 48, rate: 2.6, cell: 10, spread: 0.1, kick: 1.8, range: 320, speed: 340, auto: false, zoom: 2.5, reload: 2, glow: '#7dffb0', drop: 0.9, quiet: true }),
  coconut: gun({ name: 'Coconut', kind: 'shotgun', blurb: 'Pump it, then look out', damage: 13, bolts: 9, rate: 1.25, cell: 6, spread: 4.2, kick: 4, range: 45, near: 9, drop: 0.2, auto: false, pump: true, reload: 2.2, glow: '#ff7a3a' }),
  stampede: gun({ name: 'Stampede', kind: 'shotgun', blurb: 'Keeps going as long as you hold it', damage: 9, bolts: 7, rate: 3.3, cell: 12, spread: 5.4, kick: 2.2, range: 38, near: 8, drop: 0.2, reload: 2.3, glow: '#ffe14a' }),
  rainmaker: gun({ name: 'Rainmaker', kind: 'machine', blurb: 'A river of bolts', damage: 16, rate: 12.5, cell: 90, spread: 1.7, kick: 0.6, reload: 3.4, warm: 0.35, armour: 0.2, glow: '#ff5a4a' }),
  bulwark: gun({ name: 'Bulwark', kind: 'machine', blurb: 'Slow, heavy, hard on armour', damage: 30, rate: 6.2, cell: 50, spread: 1.1, kick: 1.1, reload: 3.6, armour: 0.35, glow: '#5affc8' }),
  boomfruit: gun({ name: 'Boomfruit', kind: 'launcher', blurb: 'Lobs fruit that bursts', damage: 78, blast: 4.6, rate: 1.4, cell: 4, spread: 0.6, kick: 3, speed: 34, fall: 9.8, auto: false, reload: 2.8, armour: 1.1, glow: '#b6ff3d' }),
  skyhook: gun({ name: 'Skyhook', kind: 'launcher', blurb: 'Turns after vehicles in its sights', damage: 95, blast: 3.6, rate: 0.55, cell: 1, spread: 0.1, kick: 4, speed: 58, seek: true, auto: false, reload: 2.9, armour: 3.4, glow: '#ff4fa0' }),
  nipper: gun({ name: 'Nipper', kind: 'pistol', blurb: 'Always there when you need it', damage: 26, rate: 5, cell: 12, spread: 0.7, kick: 1.5, range: 90, near: 22, auto: false, hold: 'pistol', fore: false, reload: 1.1, glow: '#ffd45a' }),
  banana: gun({ name: 'Big Banana', kind: 'pistol', blurb: 'Six very loud arguments', damage: 52, rate: 2.2, cell: 6, spread: 0.5, kick: 4, range: 120, near: 30, auto: false, hold: 'pistol', fore: false, reload: 1.7, armour: 0.2, glow: '#fff04a' }),
};
/** What is bolted to the vehicles. */
export const MOUNTED = {
  cannon: gun({ name: 'Cannon', kind: 'mounted', damage: 170, blast: 6.5, rate: 0.42, spread: 0.12, speed: 130, fall: 3.5, armour: 3.4, kick: 0, auto: false, glow: '#ffc04a', big: true }),
  twenty: gun({ name: 'Auto-cannon', kind: 'mounted', damage: 26, rate: 5.5, spread: 0.6, range: 230, speed: 260, armour: 0.9, kick: 0, glow: '#ffd070', heat: 0.05 }),
  heavy: gun({ name: 'Heavy blaster', kind: 'mounted', damage: 20, rate: 10, spread: 1.0, range: 200, speed: 230, armour: 0.3, kick: 0, glow: '#ff8a4a', heat: 0.035 }),
  rockets: gun({ name: 'Rocket pods', kind: 'mounted', damage: 62, blast: 4.6, rate: 3.4, spread: 1.3, speed: 85, armour: 2.2, kick: 0, glow: '#ff7a3a', heat: 0.13 }),
};
export const GADGETS = {
  grenade: { name: 'Pulse grenade', blurb: 'Hold it, throw it, duck', n: 3, damage: 92, blast: 5.4, fuse: 2.2, armour: 1.6, glow: '#ff8a3a' },
  smoke: { name: 'Smoke pot', blurb: 'A cloud to cross the open in', n: 3, fuse: 1.4, cloud: 9, glow: '#dfe6ea' },
  medkit: { name: 'Fruit basket', blurb: 'Heals everyone of yours who is near', n: 2, fuse: 0.7, heal: 22, reach: 4.5, lasts: 9, glow: '#7dff8a' },
  mine: { name: 'Pop mine', blurb: 'Waits for wheels and tracks', n: 2, damage: 240, blast: 3.4, armour: 2.4, glow: '#ff4040' },
};
export const PRIMARIES = Object.keys(WEAPONS).filter((k) => WEAPONS[k].kind !== 'pistol'), PISTOLS = Object.keys(WEAPONS).filter((k) => WEAPONS[k].kind === 'pistol');
export const LOADOUT = { primary: 'howler', pistol: 'nipper', gadget: 'grenade' };
/** Whatever somebody sends us, this is something they may carry. */
export const cleanLoadout = (l) => ({ primary: PRIMARIES.includes(l?.primary) ? l.primary : LOADOUT.primary, pistol: PISTOLS.includes(l?.pistol) ? l.pistol : LOADOUT.pistol, gadget: l?.gadget in GADGETS && Object.hasOwn(GADGETS, l.gadget) ? l.gadget : LOADOUT.gadget });
export const ALL = [...Object.keys(WEAPONS), ...Object.keys(MOUNTED), ...Object.keys(GADGETS), 'wreck', 'wheels', 'strike', 'fall'];       // the order is the number that goes over the net
export const spec = (id) => WEAPONS[id] || MOUNTED[id] || GADGETS[id];
/** What is left of a bolt's damage after so many metres. */
export const reach = (w, far) => far <= w.near ? w.damage : w.damage * (w.drop + (1 - w.drop) * Math.max(0, 1 - (far - w.near) / Math.max(1, w.range * 0.7 - w.near)));
