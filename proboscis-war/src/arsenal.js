// Every weapon of the war, as numbers. They are named after real ones and behave alike, but the numbers are there to be fair: each kind has a
// distance at which it wins, and heavier guns make you slower.
// damage per bullet, rate in shots a second, cell: rounds in the magazine, spread and kick in degrees, armour: how much of the damage a vehicle feels,
// feed: what you put in by hand, and how: 'mag' a magazine or a box, 'shell' a handful of shells at a time (few), 'round' one at a time after you have opened it, 'rocket' one
// into the front. stays: the bolt or slide stays back when it is empty. wait: seconds until a launcher may fire again, whatever else you do. near: how far it hits with full force, heft: how much slower you run with it, glow: the colour of its tracers.
export const CLASSES = { assault: 'RIFLES', sniper: 'SNIPERS', shotgun: 'SHOTGUNS', machine: 'MACHINE GUNS', launcher: 'LAUNCHERS', pistol: 'PISTOLS' };
const NATO = '#ff7a45', EAST = '#9dff7a';
const gun = (o) => ({ bolts: 1, spread: 0.6, kick: 0.6, range: 200, speed: 620, armour: 0.1, auto: true, hold: 'ak47', fore: true, reload: 2.2, feed: 'mag', stays: true, glow: NATO, drop: 0.55, near: 45, heft: 0.06, ...o });
export const WEAPONS = {
  m4: gun({ name: 'M4A1', kind: 'assault', blurb: 'Fast, light and steady', damage: 18, rate: 11, cell: 30, spread: 0.6, kick: 0.5 }),
  ak47: gun({ name: 'AK-47', kind: 'assault', blurb: 'Hits hard, kicks hard', damage: 24, rate: 9, cell: 30, spread: 0.95, kick: 0.95, near: 40, reload: 2.4, stays: false, glow: EAST, heft: 0.08 }),
  m16: gun({ name: 'M16A4', kind: 'assault', blurb: 'Three rounds at a time, straight and far', damage: 23, rate: 14, burst: 3, pause: 0.26, cell: 30, spread: 0.35, kick: 0.5, near: 60, heft: 0.08 }),
  m24: gun({ name: 'M24', kind: 'sniper', blurb: 'Bolt action. One shot, very far', damage: 95, rate: 0.8, cell: 5, spread: 0.04, kick: 4, range: 460, speed: 800, armour: 0.25, auto: false, zoom: 4.5, reload: 3, stays: false, drop: 1, bolt: true, heft: 0.12 }),
  svd: gun({ name: 'SVD Dragunov', kind: 'sniper', blurb: 'Two hits, one after the other', damage: 52, rate: 2.4, cell: 10, spread: 0.1, kick: 2.2, range: 380, speed: 760, armour: 0.2, auto: false, zoom: 3.2, reload: 2.6, drop: 0.95, glow: EAST, heft: 0.1 }),
  m870: gun({ name: 'M870', kind: 'shotgun', blurb: 'Pump action. Nothing beats it up close', damage: 13, bolts: 9, rate: 1.15, cell: 7, spread: 3.8, kick: 4.2, range: 45, near: 9, drop: 0.2, auto: false, pump: true, reload: 2.8, feed: 'shell', few: 3, stays: false, heft: 0.07 }),
  m1014: gun({ name: 'M1014', kind: 'shotgun', blurb: 'Every pull of the trigger is a shell', damage: 9, bolts: 9, rate: 3, cell: 7, spread: 4.8, kick: 3, range: 40, near: 8, drop: 0.2, auto: false, reload: 3, feed: 'shell', few: 3, heft: 0.09 }),
  m249: gun({ name: 'M249', kind: 'machine', blurb: 'A hundred rounds on a belt', damage: 17, rate: 12.5, cell: 100, spread: 1.7, kick: 0.7, reload: 4.6, stays: false, armour: 0.15, heft: 0.2 }),
  m240: gun({ name: 'M240', kind: 'machine', blurb: 'Slow, heavy, hard on armour', damage: 29, rate: 7.5, cell: 60, spread: 1.2, kick: 1.3, reload: 5, stays: false, armour: 0.3, near: 60, heft: 0.25 }),
  m79: gun({ name: 'M79', kind: 'launcher', blurb: 'One grenade, in a high arc', damage: 74, blast: 4.4, rate: 1.4, cell: 1, spread: 0.5, kick: 3.5, speed: 46, fall: 9.8, auto: false, reload: 2.2, feed: 'round', armour: 1.1, heft: 0.07 }),
  rpg7: gun({ name: 'RPG-7', kind: 'launcher', blurb: 'Breaks armour. 30 seconds between two rockets', damage: 78, blast: 4, rate: 0.6, wait: 30, cell: 1, spread: 0.45, kick: 4, speed: 78, fall: 2.2, auto: false, reload: 3.4, feed: 'rocket', armour: 3.2, heft: 0.16 }),
  javelin: gun({ name: 'FGM-148 Javelin', kind: 'launcher', blurb: 'Follows a vehicle. A minute between two shots', damage: 58, blast: 3, rate: 0.5, wait: 60, cell: 1, spread: 0.1, kick: 3, speed: 46, seek: true, auto: false, reload: 5, feed: 'round', armour: 4, heft: 0.24 }),
  m9: gun({ name: 'M9', kind: 'pistol', blurb: 'Fifteen rounds, always there', damage: 26, rate: 5.5, cell: 15, spread: 0.7, kick: 1.4, range: 100, near: 20, auto: false, hold: 'pistol', fore: false, reload: 1.4, heft: 0 }),
  m1911: gun({ name: 'M1911', kind: 'pistol', blurb: 'Seven big ones', damage: 42, rate: 3.6, cell: 7, spread: 0.65, kick: 2.8, range: 110, near: 22, auto: false, hold: 'pistol', fore: false, reload: 1.5, armour: 0.12, heft: 0 }),
};
/** What is bolted to the vehicles. */
export const MOUNTED = {
  cannon: gun({ name: '105 mm cannon', kind: 'mounted', damage: 170, blast: 6.5, rate: 0.42, spread: 0.12, speed: 150, fall: 3.5, armour: 3.4, kick: 0, auto: false, glow: '#ffc04a', big: true }),
  twenty: gun({ name: '25 mm cannon', kind: 'mounted', damage: 27, rate: 5, spread: 0.6, range: 260, speed: 520, armour: 0.9, kick: 0, glow: '#ffb060', heat: 0.05 }),
  heavy: gun({ name: 'M2 machine gun', kind: 'mounted', damage: 22, rate: 9, spread: 1.0, range: 230, speed: 600, armour: 0.35, kick: 0, heat: 0.035 }),
  rockets: gun({ name: 'Rocket pods', kind: 'mounted', damage: 62, blast: 4.6, rate: 3.4, spread: 1.3, speed: 95, armour: 2.2, kick: 0, glow: '#ff7a3a', heat: 0.13 }),
};
export const GADGETS = {
  grenade: { name: 'M67 grenade', blurb: 'Hold it, throw it, take cover', n: 2, damage: 95, blast: 5.4, fuse: 2.6, armour: 1.3, glow: '#ff8a3a' },
  smoke: { name: 'M18 smoke', blurb: 'A cloud to cross the open in', n: 2, fuse: 1.6, cloud: 9, glow: '#dfe6ea' },
  medkit: { name: 'Medical bag', blurb: 'Heals everyone of yours who is near', n: 2, fuse: 0.7, heal: 20, reach: 4.5, lasts: 9, glow: '#7dff8a' },
  mine: { name: 'M15 mine', blurb: 'Waits for wheels and tracks', n: 2, damage: 240, blast: 3.4, armour: 2.4, glow: '#ff4040' },
};
export const PRIMARIES = Object.keys(WEAPONS).filter((k) => WEAPONS[k].kind !== 'pistol'), PISTOLS = Object.keys(WEAPONS).filter((k) => WEAPONS[k].kind === 'pistol');
export const LOADOUT = { primary: 'm4', pistol: 'm9', gadget: 'grenade' };
/** Whatever somebody sends us, this is something they may carry. */
export const cleanLoadout = (l) => ({ primary: PRIMARIES.includes(l?.primary) ? l.primary : LOADOUT.primary, pistol: PISTOLS.includes(l?.pistol) ? l.pistol : LOADOUT.pistol, gadget: l?.gadget in GADGETS && Object.hasOwn(GADGETS, l.gadget) ? l.gadget : LOADOUT.gadget });
export const ALL = [...Object.keys(WEAPONS), ...Object.keys(MOUNTED), ...Object.keys(GADGETS), 'wreck', 'wheels', 'strike', 'fall'];       // the order is the number that goes over the net
export const spec = (id) => WEAPONS[id] || MOUNTED[id] || GADGETS[id];
/** What is left of a bullet's damage after so many metres. */
export const reach = (w, far) => far <= w.near ? w.damage : w.damage * (w.drop + (1 - w.drop) * Math.max(0, 1 - (far - w.near) / Math.max(1, w.range * 0.7 - w.near)));
