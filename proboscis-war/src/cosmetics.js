// What you can wear, and how your vehicles can be painted. Pure data, shared by everything that needs to know. Nothing costs money:
// a few things have to be earned, by the rank you reach in the war (see RANKS).
export const KINDS = ['fur', 'hat', 'face', 'vest', 'hands'];
export const TABS = { fur: 'COATS', hat: 'HATS', face: 'FACES', vest: 'VESTS', hands: 'HANDS' };
export const RANKS = [['Recruit', 0], ['Private', 400], ['Corporal', 1200], ['Sergeant', 2600], ['Lieutenant', 5000], ['Captain', 8500], ['Major', 13500], ['Colonel', 21000], ['Brigadier', 32000], ['General', 50000], ['Great Nose', 80000]];
/** The rank for so many points: { n, name, from, next }. */
export function rankOf(xp) { let n = 0; while (n + 1 < RANKS.length && xp >= RANKS[n + 1][1]) n++; return { n, name: RANKS[n][0], from: RANKS[n][1], next: RANKS[n + 1]?.[1] ?? null }; }
const list = (...rows) => rows.map(([id, name, rank, more]) => ({ id, name, rank, ...more }));
// A coat has four parts: the crown and back, the shoulders, the pale fur of chest and belly, the arms. `c` is the one the shop shows.
const coat = (c, a, b, d) => ({ c, parts: [c, a, b, d] });
export const CATALOGUE = {
  fur: list(['natural', 'Borneo', 0, coat('#94401d', '#cf9d6c', '#eaddc2', '#aca296')], ['mangrove', 'Mangrove', 0, coat('#6f3118', '#b57f52', '#dcc8a4', '#8d8277')], ['sandy', 'Sandy', 0, coat('#c98a45', '#dfb87e', '#f3e8cf', '#c4b69c')], ['ash', 'Ash', 0, coat('#6d6a68', '#9a948c', '#dad5ca', '#7f7b77')],
    ['dusk', 'Dusk', 0, coat('#5b2f33', '#8d5a55', '#d6bfae', '#7d6a68')], ['ginger', 'Ginger', 0, coat('#d0581c', '#e79a55', '#fae8cb', '#d9a77c')], ['chestnut', 'Chestnut', 0, coat('#4a2513', '#6f4327', '#c9ab84', '#5d4a3c')], ['cream', 'Cream', 0, coat('#d8b98a', '#e8d3ae', '#f7efdd', '#d6cab4')],
    ['jungle', 'Jungle green', 1, coat('#4d6b2c', '#7c9150', '#d7d9ad', '#6d7a55')], ['navy', 'Navy', 2, coat('#26386a', '#4f6596', '#d2d8e4', '#5c6a88')], ['ember', 'Ember', 3, coat('#c02a1c', '#e0643a', '#f7d9b8', '#a8584a')], ['arctic', 'Arctic', 4, coat('#e6ecef', '#f1f4f5', '#ffffff', '#cdd8de')], ['shadow', 'Shadow', 5, coat('#17191d', '#2a2d33', '#575c66', '#23262b')], ['neon', 'Neon', 7, coat('#38e04c', '#8bf06a', '#eaffd2', '#2fae6a')], ['gold', 'Gold', 9, coat('#ffb51e', '#ffd05e', '#fff0c0', '#e0a83a')]),
  hat: list(['none', 'No hat', 0], ['helmet', 'Steel helmet', 0], ['bush', 'Leaf helmet', 0], ['cap', 'Field cap', 0], ['bandana', 'Bandana', 0], ['beret', 'Beret', 0], ['explorer', 'Bush hat', 0], ['tanker', 'Tank crew', 1], ['pilot', 'Pilot', 1], ['ushanka', 'Fur cap', 2], ['acorncap', 'Acorn', 2], ['flowers', 'Flower crown', 3], ['toadstool', 'Toadstool', 4], ['antlers', 'Twig antlers', 5], ['horns', 'Ram horns', 6], ['officer', 'Officer cap', 7], ['crown', 'Crown', 10]),
  face: list(['none', 'Bare face', 0], ['headset', 'Headset', 0], ['shades', 'Shades', 0], ['goggles', 'Goggles', 0], ['warpaint', 'War paint', 0], ['moustache', 'Moustache', 0], ['specs', 'Round specs', 1], ['leafmask', 'Leaf mask', 3], ['skull', 'Skull mask', 6]),
  vest: list(['none', 'Sash', 0], ['rig', 'Chest rig', 0], ['plate', 'Plate vest', 0], ['radio', 'Radio pack', 0], ['pack', 'Field pack', 1], ['medic', 'Medic', 1], ['bombs', 'Demolition', 4]),
  hands: list(['leather', 'Bare hands', 0, { skin: '#6a615a', pad: '#b99a86', tip: '#4b433e' }], ['mud', 'Mud', 0, { skin: '#5b4435', pad: '#8a6a45', tip: '#6e5232' }], ['frost', 'Frost', 2, { skin: '#5d8fb3', pad: '#d8f2ff', tip: '#f2fbff' }],
    ['stone', 'Stone fists', 3, { skin: '#83868a', pad: '#b9bcbd', tip: '#5e6266' }], ['magma', 'Magma', 5, { skin: '#33201f', pad: '#ff8a1c', tip: '#ff5a1c' }], ['glow', 'Glow gloves', 6, { skin: '#15181a', pad: '#46ff74', tip: '#7dffa0' }], ['bones', 'Bare bones', 7, { skin: '#1a1413', pad: '#cdbd97', tip: '#efe6cd' }], ['gold', 'Gold fists', 9, { skin: '#e8a41c', pad: '#ffe08a', tip: '#fff0b4' }]),
};
export const STARTER = { fur: 'natural', hat: 'helmet', face: 'none', vest: 'rig', hands: 'leather' };
export const find = (kind, id) => CATALOGUE[kind]?.find((i) => i.id === id);
/** Unknown or missing pieces fall back to the starter look, whoever sent them. */
export const cleanLook = (look) => Object.fromEntries(KINDS.map((k) => [k, typeof look?.[k] === 'string' && find(k, look[k]) ? look[k] : STARTER[k]]));
/** What a computer soldier wears: always the same for the same number. */
export function someLook(n) { const r = (k, l) => l[((Math.imul(n + 11 * k, 0x9e3779b1) >>> 0) >>> 9) % l.length]; return { fur: r(1, ['natural', 'natural', 'natural', 'mangrove', 'mangrove', 'sandy', 'ginger', 'chestnut', 'dusk', 'ash', 'cream']), hat: r(2, ['helmet', 'helmet', 'helmet', 'bush', 'bush', 'cap', 'beret', 'bandana', 'explorer', 'ushanka', 'none']), face: r(3, ['none', 'none', 'none', 'headset', 'shades', 'goggles', 'warpaint', 'moustache']), vest: r(4, ['rig', 'rig', 'plate', 'plate', 'radio', 'pack', 'medic', 'none']), hands: 'leather' }; }

// ---- vehicles: every kind can be painted on its own -------------------------------------------------------------
// Three colours of camouflage, how small the pattern is, and what is painted on the nose.
export const PAINTS = list(['standard', 'As it comes', 0, { c: null }], ['jungle', 'Jungle', 0, { c: ['#4c5a2e', '#2f3a20', '#77693f'], size: 1 }], ['desert', 'Desert', 0, { c: ['#b9965f', '#8d6c40', '#d8c193'], size: 0.8 }], ['snow', 'Snow', 0, { c: ['#dfe5e8', '#9fabb2', '#f6f9fa'], size: 0.9 }], ['city', 'City', 0, { c: ['#777d82', '#4a4f54', '#a5aaad'], size: 1.3 }], ['forest', 'Forest', 0, { c: ['#5b6236', '#3b3322', '#3f5a2c'], size: 1.2 }],
  ['navy', 'Navy', 1, { c: ['#35507c', '#22345a', '#6d8bb5'], size: 1 }], ['rust', 'Old rust', 2, { c: ['#8a4a28', '#5b2f1c', '#a8703c'], size: 1.6 }], ['tiger', 'Tiger', 3, { c: ['#d98a2b', '#2a1a10', '#f0b659'], size: 0.55 }], ['banana', 'Banana', 4, { c: ['#f2cc30', '#d9a81e', '#6b4a18'], size: 0.7 }], ['berry', 'Berry', 5, { c: ['#b23a78', '#6d1f55', '#e487b0'], size: 0.8 }], ['night', 'Night', 6, { c: ['#1b1d22', '#0f1013', '#33363d'], size: 1 }], ['gold', 'Gold', 9, { c: ['#e8b02c', '#c88a18', '#ffdf7a'], size: 0.8 }]);
export const DECALS = list(['none', 'Nothing', 0], ['star', 'Star', 0], ['nose', 'Big nose', 0], ['teeth', 'Shark teeth', 1], ['skull', 'Skull', 2], ['leaf', 'Leaf', 0], ['number', 'Number', 0], ['flames', 'Flames', 4]);
const has = (l, id, or) => l.some((p) => p.id === id) ? id : or;
/** { tank: { paint, decal }, ... } for whatever somebody sends us. */
export const cleanGarage = (g, kinds = ['tank', 'humvee', 'jeep', 'truck', 'apc', 'heli', 'boat']) => Object.fromEntries(kinds.map((k) => [k, { paint: has(PAINTS, g?.[k]?.paint, 'standard'), decal: has(DECALS, g?.[k]?.decal, 'none') }]));
export const paintOf = (id) => PAINTS.find((p) => p.id === id) || PAINTS[0];
