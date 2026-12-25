// What a battle is about. Every mode is a handful of numbers and rules; battle.js plays them. A new mode is a new entry here.
// team: soldiers on each side, computers included. kill, wreck: points. pads: which vehicles stand ready. zones: which places on the map count.
const ARMY = ['tank', 'humvee', 'jeep', 'truck', 'apc', 'heli'];
export const MODES = {
  tdm: { name: 'Team Deathmatch', short: 'DEATHMATCH', blurb: 'Fast and loud. Every knock-out is a point.', rule: 'Knock out the other team', team: 10, limit: 75, minutes: 8, kill: 1, pads: ['humvee', 'jeep'], respawn: 4, forward: true, unit: 'knock-outs' },
  ctf: { name: 'Capture the Flag', short: 'CAPTURE THE FLAG', blurb: 'Take their flag home while yours is still there.', rule: 'Bring their flag to your own', team: 10, limit: 3, minutes: 12, flags: true, pads: ['humvee', 'jeep', 'truck', 'apc'], respawn: 6, unit: 'flags' },
  koth: { name: 'King of the Hill', short: 'KING OF THE HILL', blurb: 'One hill, both armies. It moves.', rule: 'Hold the hill alone', team: 10, limit: 180, minutes: 10, hill: 70, pads: ['humvee', 'jeep', 'apc'], respawn: 5, unit: 'seconds' },
  dom: { name: 'Domination', short: 'DOMINATION', blurb: 'Five places. Hold more of them for longer.', rule: 'Take and hold the zones', team: 10, limit: 300, minutes: 12, zones: 'ABCDE', drip: 2.5, pads: ['tank', 'humvee', 'jeep', 'apc'], respawn: 6, forward: true, unit: 'points' },
  armour: { name: 'Vehicle Warfare', short: 'VEHICLE WARFARE', blurb: 'Tanks, helicopters and everything with an engine.', rule: 'Wreck their vehicles: 5 points each', team: 10, limit: 100, minutes: 12, kill: 1, wreck: 5, pads: ARMY, tanks: 2, respawn: 5, vehicles: 9, eager: 1, unit: 'points' },
  grand: { name: 'Large-Scale Battle', short: 'LARGE-SCALE BATTLE', blurb: 'Two whole armies, five zones, air strikes.', rule: 'Hold most zones to drain their army', team: 16, limit: 0, tickets: 260, minutes: 18, zones: 'ABCDE', bleed: 3.2, pads: ARMY, tanks: 2, respawn: 7, forward: true, strikes: true, vehicles: 20, unit: 'soldiers left' },
};
export const MODE_IDS = Object.keys(MODES);
/** Something special is on at any hour of the day. It follows from the date alone, so it is the same for everybody in the world. */
export const EVENTS = [
  { id: 'none', name: 'Open war', blurb: 'No special orders.' },
  { id: 'moon', name: 'Moon Jump', blurb: 'Gravity takes the day off.', gravity: 0.42 },
  { id: 'double', name: 'Double Front', blurb: 'This battle counts twice in the great war.', worth: 2 },
  { id: 'night', name: 'Night Raid', blurb: 'The battle starts after dark.', hour: 0.02 },
  { id: 'monsoon', name: 'Monsoon', blurb: 'Storm all the way through.', weather: 'storm' },
  { id: 'nose', name: 'Big Nose Day', blurb: 'Bigger noses. Bigger targets.', nose: 1.9 },
  { id: 'golden', name: 'Golden Hour', blurb: 'The sun hangs low all battle.', hour: 0.735 },
  { id: 'convoy', name: 'Convoy', blurb: 'Vehicles come back twice as fast.', garage: 0.5 },
  { id: 'supply', name: 'Supply Rush', blurb: 'Crates rain from the sky.', crates: 0.35 },
];
/** The event of a moment in time, in milliseconds since 1970. A new one every two hours; every third time there is none. */
export function eventAt(ms) { const n = Math.floor(ms / 7.2e6); if (n % 3 === 2) return EVENTS[0]; let h = Math.imul(n ^ 0x5bd1e995, 0x9e3779b1); h ^= h >>> 15; h = Math.imul(h, 0x85ebca6b); h ^= h >>> 13; return EVENTS[1 + (h >>> 0) % (EVENTS.length - 1)]; }
export const eventOf = (id) => EVENTS.find((e) => e.id === id) || EVENTS[0];
/** How long the present event still lasts, in milliseconds. */
export const eventLeft = (ms) => 7.2e6 - ms % 7.2e6;
