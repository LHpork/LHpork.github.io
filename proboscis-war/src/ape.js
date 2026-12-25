// What a proboscis monkey is made of: one skin with every finger in it, two pictures of it (monkey, monkey_n), thousands of
// hairs on little cards that stand on the skin (hair), and the finest hairs, which you only see from close by (fur).
// tools/monkey builds the files. The bones are in limbs.js, what a monkey does in monkey.js.
import * as THREE from 'three';
import { find } from './cosmetics.js';
import { rig, BONES, LEFT, REST } from './limbs.js';

const dot = (r, g, b) => { const t = new THREE.DataTexture(new Uint8Array([r, g, b, 255]), 1, 1); t.needsUpdate = true; return t; };
const fine = { value: dot(128, 128, 128) }, shared = { map: dot(150, 105, 70), normalMap: dot(128, 128, 0), hair: dot(220, 255, 0) }, made = [], KINDS = { i1: Int8Array, u1: Uint8Array, i2: Int16Array, u2: Uint16Array };
let files = null, light = [0.1, 0.24, 0.52, 0.18], palms = [0.07, 0.1];
/** Fetches the files. Has to be done before anything is drawn. */
export async function loadApe(folder = 'assets/') {
  const picture = async (name, kind) => { const t = await new THREE.TextureLoader().loadAsync(folder + name); t.anisotropy = 4; if (kind) t.colorSpace = kind; return t; };
  const [map, normalMap, hair, close, bin] = await Promise.all([picture('monkey.webp', THREE.SRGBColorSpace), picture('monkey_n.webp'), picture('hair.webp'), picture('fur.webp'), fetch(folder + 'monkey.bin').then((r) => { if (!r.ok) throw new Error('monkey.bin is missing'); return r.arrayBuffer(); })]);
  close.wrapS = close.wrapT = THREE.RepeatWrapping; close.needsUpdate = true; fine.value = close; unpack(bin); Object.assign(shared, { map, normalMap, hair }); for (const m of made) { m.map = m.isMeshLambertMaterial ? hair : map; if (m.normalMap) m.normalMap = normalMap; m.needsUpdate = true; }
}
export function unpack(bin) { const long = new DataView(bin).getUint32(0, true), d = JSON.parse(new TextDecoder().decode(new Uint8Array(bin, 4, long))); files = { size: d.size }; for (const k in d.arrays) { const [kind, at, count] = d.arrays[k]; files[k] = new KINDS[kind](bin, 4 + long + at, count); } light = d.light; palms = d.hand; rig(d); lay(); cache.clear(); }

// ---- shapes ----------------------------------------------------------------
const cache = new Map(), memo = (k, f) => { if (!cache.has(k)) cache.set(k, f()); return cache.get(k); }, EIGHT = ['normal', 'bone', 'pull', 'kind', 'bare'];
const finish = (o) => { const g = new THREE.BufferGeometry(), A = (n, a, k, whole) => g.setAttribute(n, new THREE.BufferAttribute(a, k, !whole && !(a instanceof Float32Array))); A('position', o.place, 3); A('normal', o.normal, 4); A('uv', o.uv, 2); A('skinIndex', o.bone, 4, true); A('skinWeight', o.pull, 4); A('aKind', o.kind, 4); A('aBare', o.bare, 4); if (o.tint) A('aTint', o.tint, 4); else A('aComb', o.comb, 2); g.setIndex(new THREE.BufferAttribute(o.tri, 1)); return g; };
const room = (points, corners, hair) => ({ place: new Float32Array(points * 3), normal: new Int8Array(points * 4), uv: new Uint16Array(points * 2), bone: new Uint8Array(points * 4), pull: new Uint8Array(points * 4), kind: new Uint8Array(points * 4), bare: new Uint8Array(points * 4), tint: hair && new Uint8Array(points * 4), comb: !hair && new Uint16Array(points * 2), tri: new Uint16Array(corners) });
/** Several shapes in one skin. The left arm is the right one in a mirror. */
function skinOf(list) {
  const o = room(list.reduce((n, [s]) => n + files[s + '.uv'].length / 2, 0), list.reduce((n, [s]) => n + files[s + '.tri'].length, 0)), k = files.size / 32767; let p = 0, c = 0;
  for (const [s, left] of list) {
    const P = files[s + '.place'], n = P.length / 3, T = files[s + '.tri']; for (let i = 0; i < n * 3; i++) o.place[p * 3 + i] = P[i] * k * (left && i % 3 === 0 ? -1 : 1);
    for (const e of EIGHT) o[e].set(files[`${s}.${e}`], p * 4); o.uv.set(files[s + '.uv'], p * 2); if (files[s + '.comb']) o.comb.set(files[s + '.comb'], p * 2); if (left) for (let i = p; i < p + n; i++) { o.normal[i * 4] *= -1; for (let j = 0; j < 4; j++) o.bone[i * 4 + j] += LEFT; }
    for (let i = 0; i < T.length; i += 3) { o.tri[c + i] = T[i] + p; o.tri[c + i + 1] = T[i + (left ? 2 : 1)] + p; o.tri[c + i + 2] = T[i + (left ? 1 : 2)] + p; } p += n; c += T.length;
  }
  return finish(o);
}
/** Hair cards. The first few of them are spread over the whole monkey, so that fewer but bigger ones will do from further away. */
function furOf(list) {
  const sets = list.map(([s, left, share, big, keep]) => { const P = files[s + '.place'], n = Math.floor(P.length / 18 * share), ids = []; for (let i = 0; i < n; i++) if (!keep || keep(P[i * 18 + 1] * files.size / 32767)) ids.push(i); return { s, left, big, ids }; }), total = sets.reduce((n, l) => n + l.ids.length, 0), o = room(total * 6, total * 12, true), k = files.size / 32767; let c = 0;
  for (const { s, left, big, ids } of sets) {
    const F = (e) => files[`${s}.${e}`], P = F('place'), U = F('uv'), m = left ? -1 : 1; for (const i of ids) {
      for (let j = 0; j < 6; j++) { const q = c * 6 + j; for (let a = 0; a < 3; a++) { const root = (P[i * 18 + a] + P[i * 18 + 3 + a]) / 2; o.place[q * 3 + a] = (root + (P[(i * 6 + j) * 3 + a] - root) * big) * k * (a ? 1 : m); } o.uv[q * 2] = U[(i * 6 + j) * 2]; o.uv[q * 2 + 1] = U[(i * 6 + j) * 2 + 1]; for (const e of [...EIGHT, 'tint']) { const A = F(e); for (let a = 0; a < 4; a++) o[e][q * 4 + a] = A[i * 4 + a] * (e === 'normal' && !a ? m : 1) + (e === 'bone' && left ? LEFT : 0); } }
      o.tri.set([0, 1, 3, 0, 3, 2, 2, 3, 5, 2, 5, 4].map((v) => v + c * 6), c * 12); c++;
    }
  }
  return finish(o);
}
/** How far the skin of the trunk is from its middle line (z = 0.085), at an angle from the front and a height: what a vest has to fit. */
export function girth(a, y) {
  const t = memo('girth', () => { const P = files['body0.place'], k = files.size / 32767, out = new Float32Array(48 * 60); for (let i = 0; i < P.length; i += 3) { const x = P[i] * k, h = P[i + 1] * k, z = P[i + 2] * k - 0.085, r = Math.hypot(x, z); if (h > -0.15 || h < -0.75 || r > 0.24) continue; const q = (Math.round(Math.atan2(x, -z) / Math.PI * 24) + 48) % 48, j = Math.round((-0.15 - h) / 0.01); for (const b of [0, 1, -1]) for (const c of [0, 1, -1]) { const m = Math.min(59, Math.max(0, j + b)) * 48 + (q + c + 48) % 48; if (out[m] < r) out[m] = r; } } return out; });
  const u = ((a / Math.PI * 24) % 48 + 48) % 48, v = Math.min(58.99, Math.max(0, (-0.15 - y) / 0.01)), i = Math.floor(u), j = Math.floor(v), f = u - i, g = v - j, at = (i, j) => t[j * 48 + i % 48]; return (at(i, j) * (1 - f) + at(i + 1, j) * f) * (1 - g) + (at(i, j + 1) * (1 - f) + at(i + 1, j + 1) * f) * g;
}
const low = (y) => y < -0.19;
/** detail: 0 close by, 1 across the clearing, 2 far off, 'own' for your own body: arms and what you see when you look down. */
export function geometry(detail) {
  if (!files) return memo('none', () => { const e = finish(room(0, 0, true)); return { skin: e, fur: e }; });
  return memo('g' + detail, () => detail === 'own' ? { skin: skinOf([['own'], ['arm0'], ['arm0', true]]), fur: furOf([['fur', false, 1, 1, low], ['armfur', false, 1, 1], ['armfur', true, 1, 1]]) }
    : { skin: skinOf([[`body${detail}`], [`arm${detail}`], [`arm${detail}`, true]]), fur: furOf(((n, b) => [['fur', false, n, b], ['armfur', false, n, b], ['armfur', true, n, b]])([1, 0.42, 0.13][detail], [1, 1.4, 2.1][detail])) });
}

// ---- skin and fur ----------------------------------------------------------
export const CLOUD = `
float chance(vec3 p){ p = fract(p * .3183 + .1) * 17.; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float cloud(vec3 p){ vec3 i = floor(p), f = fract(p); f = f * f * (3. - 2. * f); return mix(mix(mix(chance(i), chance(i + vec3(1., 0., 0.)), f.x), mix(chance(i + vec3(0., 1., 0.)), chance(i + vec3(1., 1., 0.)), f.x), f.y), mix(mix(chance(i + vec3(0., 0., 1.)), chance(i + vec3(1., 0., 1.)), f.x), mix(chance(i + vec3(0., 1., 1.)), chance(i + vec3(1.)), f.x), f.y), f.z); }
`;
const PARS = `
uniform float uBlood, uShow; uniform int uDyed, uStyle, uPaint; uniform vec3 uDye[4], uHand[3]; uniform vec2 uJoint[25]; varying vec4 vKind, vBare; varying vec3 vRest; varying float vBody; vec3 wrap_ = vec3(.3), hair_ = vec3(0.), fine_ = vec3(.5); float furry_ = 0.;
${CLOUD}vec3 dyed(vec3 c, float fur){ return uDyed > 0 ? mix(c, (uDye[0] * vKind.x + uDye[1] * vKind.y + uDye[2] * vKind.z + uDye[3] * vKind.w) * dot(c, vec3(.3, .6, .1)), fur) : c; }
float crack(vec3 p, float n){ p *= n; return abs(cloud(p + (cloud(p * 2.9) - .5) * 1.1 + (cloud(p * 9.) - .5) * .35) - .5) * 2.; }
float bloody(){ if (uBlood < .01 || vBody > .5) return 0.; float b = uBlood * (1. - smoothstep(.02, .30, vRest.z)); return smoothstep(1.02 - b, 1.14 - b * .7, cloud(vRest * 46.) * .55 + cloud(vRest * 14.) * .55); }`;
// Clay and ochre, drawn on with three fingers. It runs out towards the end of each stroke and sits in the wrinkles.
const PAINT = `
float stroke(vec3 p, vec2 a, vec2 b, float wide, float seed, out float along){ vec2 d = b - a, q = p.xy - a; float l = length(d); d /= l; along = dot(q, d) / l; float off = dot(q, vec2(-d.y, d.x)) + sin(along * 5. + seed) * .0011 + (cloud(p * 330. + seed) - .5) * .0022, drag = cloud(vec3(off * 1500., along * 5., seed)); return smoothstep(0., .0011, wide * (1. - .35 * along * along) - abs(off)) * smoothstep(-.06, .02, along) * (1. - smoothstep(.55 + .5 * drag, .78 + .5 * drag, along)) * smoothstep(.10, .34, drag * .8 + cloud(p * 900.) * .35); }`;
// How far a place on the hand is from the bones under it, seen from above. Less than nothing: on a bone.
const BONY = `
float bones(vec2 p){ float d = 1.; for (int f = 0; f < 5; f++) for (int k = 0; k < 4; k++) { vec2 a = uJoint[f * 5 + k], c = uJoint[f * 5 + k + 1] - a; float l = length(c), t = clamp(dot(p - a, c) / (l * l), 0., 1.), e = abs(t * 2. - 1.), r = (k == 0 ? .0041 : .0050 - .0006 * float(k)) * (.56 + .44 * e * e * e), m = min(.45, .0047 / l); d = min(d, length(p - a - c * clamp(t, m, 1. - m)) - r); }
  for (int i = 0; i < 7; i++) { float j = float(i); vec2 q = p - vec2(-.0165 + mod(j, 4.) * .0112 + (i > 3 ? .0052 : 0.), -.0265 + (i > 3 ? .0112 : 0.) + abs(mod(j, 4.) - 1.5) * .0016); d = min(d, length(q * vec2(1., 1.1 + .1 * sin(j * 4.))) - .0046 - .0006 * sin(j * 2.3)); } return d; }
// How far along its finger a place is, from the knuckle outwards.
float finger(vec2 p){ float d = 1., at = 0.; for (int f = 0; f < 5; f++) { float run = -length(uJoint[f * 5 + 1] - uJoint[f * 5]) - (f == 0 ? length(uJoint[2] - uJoint[1]) : 0.); for (int k = 0; k < 4; k++) { vec2 a = uJoint[f * 5 + k], c = uJoint[f * 5 + k + 1] - a; float l = length(c), t = dot(p - a, c) / (l * l), e = length(p - a - c * clamp(t, 0., 1.)); if (e < d) { d = e; at = run + l * clamp(t, 0., k == 3 ? 2. : 1.); } run += l; } } return at; }`;
// Hands from the shop: paint, frost, stone, magma and gold, and those that come in a pack: a worm for every finger, gloves that glow, and bare bones. They are worn over the real thing, so wrinkles and nails still show.
const SKIN = `
vec3 pack = texture2D(normalMap, vNormalMapUv).xyz; float fur = smoothstep(.08, .7, pack.z), rough_ = mix(vBare.w, .84, fur), metal_ = 0., plain_ = 1., lift_ = 0., comb_ = step(1e-6, dot(fwidth(vComb), vec2(1.))); vec3 glow_ = vec3(0.); fine_ = mix(vec3(.5), texture2D(uFine, vComb + (pack.xy - .5) * vec2(.06, .05) * fur).xyz, comb_); diffuseColor.rgb = dyed(diffuseColor.rgb, fur) * mix(1. + (fine_.z - .5) * .5 * step(.1, vBare.w), mix(1., fine_.x * 2., .9), fur); rough_ += (.5 - fine_.z) * .3 * (1. - fur) * step(.1, vBare.w);
if (uStyle > 0 && vBare.x > .004) {
  float l = clamp(dot(diffuseColor.rgb, vec3(.3, .6, .1)) / mix(mix(SKIN_LIGHT, PALM_LIGHT, vBare.y), .19, fur), .25, 2.2), n = cloud(vRest * 90.), e = smoothstep(.42, .58, vBare.x + (n - .5) * .5); vec3 c = mix(mix(uHand[0], uHand[1], vBare.y), uHand[2], vBare.z);
  if (uStyle == 1) { e *= smoothstep(.45, .6, vBare.y * .75 + vBare.z * .9 + (n - .5) * .7) * (1. - fur * .8); diffuseColor.rgb = mix(diffuseColor.rgb, c * l, e * .94); rough_ = mix(rough_, .42, e); }
  else if (uStyle == 2) { float f = cloud(vRest * 700.), g = smoothstep(.42, .74, cloud(vRest * 40.) * .55 + cloud(vRest * 170.) * .3 + f * .22), v = 1. - smoothstep(.0, .05, crack(vRest, 46.)); vec3 ice = mix(vec3(.045, .15, .23), vec3(.13, .30, .40), cloud(vRest * 23.)) * l; diffuseColor.rgb = mix(diffuseColor.rgb, mix(mix(ice, vec3(.30, .47, .56), v * .7), vec3(.44, .55, .62) * (.75 + .5 * f), g), e); rough_ = mix(rough_, mix(.09, .62, g), e); glow_ = vec3(.004, .016, .025) * e; plain_ = 1. - e; }
  else if (uStyle == 3) { float f = cloud(vRest * 260.), s = cloud(vRest * 1100.), k = min(smoothstep(.0, .035, crack(vRest, 24.)), mix(1., smoothstep(-.02, .05, crack(vRest + 3., 66.)), smoothstep(.35, .7, cloud(vRest * 19.)))); vec3 rock = mix(vec3(.115, .108, .10), vec3(.21, .20, .185), cloud(vRest * 30.) * .6 + f * .4) * (.55 + .45 * l); rock = mix(rock, vec3(.36, .35, .33), smoothstep(.70, .80, s) * .7) * mix(1., .35, smoothstep(.34, .22, s)); diffuseColor.rgb = mix(diffuseColor.rgb, rock * mix(.18, 1., k), e); rough_ = mix(rough_, .93, e); plain_ = 1. - e; }
  else if (uStyle == 4) { float w = .5 + .5 * cloud(vRest * 15.), k = crack(vRest, 34.), j = crack(vRest + 5., 90.), hot = max((1. - smoothstep(.0, .075, k)) * w, (1. - smoothstep(.0, .09, j)) * smoothstep(.45, .75, cloud(vRest * 21. + 9.)) * .8), warm = (1. - smoothstep(.0, .5, k)) * w; diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.020, .017, .016) * (.4 + 1.3 * cloud(vRest * 300.)) * (.5 + .6 * l), e); glow_ = (mix(vec3(1.3, .10, .004), vec3(3.2, 1.25, .22), hot * hot) * hot + vec3(.11, .008, .001) * warm) * e; rough_ = mix(rough_, .7, e); plain_ = 1. - e; }
  else if (uStyle == 6) { float w = finger(vRest.xz), saddle = smoothstep(.010, .013, w) * smoothstep(.029, .026, w), g = mix(1., smoothstep(.0, .55, abs(fract(w * 215. + (n - .5) * .22) - .5) * 2.), smoothstep(.026, .031, w)), vein = 1. - smoothstep(.0, .05, crack(vRest + 2., 17.)); vec3 meat = mix(vec3(.25, .070, .060), vec3(.50, .215, .175), clamp(vBare.y * .5 + cloud(vRest * 30.) * .6, 0., 1.)); meat = mix(mix(meat, vec3(.17, .028, .055), vein * .5), vec3(.56, .27, .18), saddle * .8) * mix(.5, 1., g) * (.5 + .5 * l); diffuseColor.rgb = mix(diffuseColor.rgb, meat, e); rough_ = mix(rough_, mix(.40, .15, g), e); lift_ = (g * .0008 + saddle * .0009) * e; plain_ = 1. - e * .8; }
  else if (uStyle == 7) { float d = bones(vRest.xz) - .0024, pad = max(smoothstep(.0006, -.0004, d) * smoothstep(.45, .62, vBare.y), smoothstep(.62, .72, vBare.z)), h = smoothstep(.55, .8, cloud(vRest * 520.)); vec3 cloth = vec3(.011, .013, .014) * (.55 + .8 * h) * (.6 + .4 * l); diffuseColor.rgb = mix(diffuseColor.rgb, mix(cloth, c * .10, pad), e); glow_ = c * c * (.30 + .45 * smoothstep(-.0004, -.0046, d) * smoothstep(.3, 1.2, l)) * pad * e; rough_ = mix(rough_, mix(.62, .30, pad), e); lift_ = pad * .0010 * e; plain_ = 1. - e; }
  else if (uStyle == 8) { float d = bones(vRest.xz), s = fwidth(d) + 1e-5, on = 1. - smoothstep(-s, s, d + (cloud(vRest * 420.) - .5) * .0007), m = smoothstep(.0, -.0026, d), k = 1. - smoothstep(.0, .06, crack(vRest, 40.)); vec3 old = mix(vec3(.30, .20, .10), vec3(.72, .64, .47), smoothstep(.0, .75, m * .8 + cloud(vRest * 75.) * .35)) * mix(1., .55, k * .7), hide = vec3(.013, .010, .010) * (.6 + .8 * cloud(vRest * 600.)); diffuseColor.rgb = mix(diffuseColor.rgb, mix(hide, old, on), e); rough_ = mix(rough_, mix(.78, .5, on), e); lift_ = on * m * .0011 * e; plain_ = 1. - e; }
  else { diffuseColor.rgb = mix(diffuseColor.rgb, vec3(1., .66, .22) * (.45 + .55 * sqrt(l)), e); metal_ = e; rough_ = mix(rough_, .27 + .16 * n, e); plain_ = 1. - e; }
}
{ float m = bloody(); if (m > 0.) { diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.13, .003, .005), m * .95); rough_ = mix(rough_, .17, m); fur *= 1. - m * .6; glow_ *= 1. - m; } }
if (uPaint > 0 && vBody > .5 && vRest.z < .075 && vRest.y > -.09 && vRest.y < .06) {
  vec3 p = vec3(abs(vRest.x), vRest.yz); float t, k = 0., r = stroke(p, vec2(.0215, -.0215), vec2(.0700, -.0060), .0046, 1., t), s = stroke(p, vec2(.0235, -.0345), vec2(.0730, -.0215), .0048, 4., t), u = stroke(p, vec2(.0270, -.0475), vec2(.0735, -.0375), .0044, 7., t), n = stroke(vec3(vRest.y * -1., vRest.x, vRest.z), vec2(-.031, .0), vec2(.062, .0), .0052, 9., t);
  vec3 clay = vec3(.68, .64, .55), ochre = vec3(.42, .035, .015), c = ochre * max(s, n) + clay * max(r, u); k = max(max(s, n), max(r, u)); c /= max(k, .001); float lum = clamp(dot(diffuseColor.rgb, vec3(.3, .6, .1)) / mix(.16, .19, fur), .45, 1.35); diffuseColor.rgb = mix(diffuseColor.rgb, c * mix(1., lum, .75), k * mix(.94, .78, fur)); rough_ = mix(rough_, .82, k);
}
fur *= plain_; wrap_ = mix(vec3(.34, .13, .08) * plain_, vec3(.38, .36, .34), fur);`;
const FUR = `
{ vec2 h = texture2D(map, vMapUv).xy, w = fwidth(vMapUv * vec2(1024., 256.)); float lod = max(0., .5 * log2(max(dot(w, w), 1e-6))); diffuseColor.rgb = vTint * vTint * h.x * 1.22; float a = h.y, thin = clamp((a - .42) / max(fwidth(a), 1e-3) + .5, 0., 1.); diffuseColor.a = mix(thin, min(1., a * 1.15), clamp(lod, 0., 1.)); diffuseColor.a *= vEdge; if (diffuseColor.a < .04) discard; }
diffuseColor.rgb = dyed(diffuseColor.rgb, 1.); { float m = bloody(); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(.13, .003, .005), m * .95); } float fur = 1.; wrap_ = vec3(.38, .36, .34);`;
// Light does not stop dead where skin or fur turns away from it: it creeps round, and under skin it comes back red.
const SOFT = [/float dotNL = saturate\( dot\( geometryNormal, directLight\.direction \) \);\s*vec3 irradiance = dotNL \* directLight\.color;/, 'float dotNL = saturate( dot( geometryNormal, directLight.direction ) ); vec3 irradiance = dotNL * directLight.color, round_ = saturate( ( dot( geometryNormal, directLight.direction ) + wrap_ ) / ( 1. + wrap_ ) ) * directLight.color;'];
// A strand of hair shines along its whole length, wherever it lies across the light: once clear, once in its own colour.
const SHEEN = [SOFT[0], SOFT[1] + `
  if (furry_ > .01) { vec3 strand = normalize(hair_ + geometryNormal * (fine_.x - .5) * .9), between = normalize(directLight.direction + geometryViewDir); float s = dot(strand, between); s = 1. - s * s; reflectedLight.directSpecular += directLight.color * saturate(dot(geometryNormal, directLight.direction) + .2) * furry_ * fine_.x * fine_.x * (.022 * pow(s, 48.) + material.diffuseColor * .24 * pow(s, 9.)); }`];
const RIM = `{ float rim = 1. - saturate(dot(geometryNormal, geometryViewDir)); rim *= rim * rim * fur; reflectedLight.indirectDiffuse *= 1. + rim * 1.6; reflectedLight.directDiffuse *= 1. + rim * .7; }\n#include <aomap_fragment>`;
const chunk = (name) => THREE.ShaderChunk[name], once = (text, from, to) => { if (!(from instanceof RegExp ? from.test(text) : text.includes(from))) throw new Error('The shader has changed: ' + String(from).slice(0, 60)); return text.replace(from, () => to); };
const swap = (text, list) => list.reduce((t, [from, to]) => once(t, from, to), text);
// Loose hairs show where the body turns away from you, as on a real animal; seen from the front they lie flat, and the picture on the skin does it better. Right in front of your eyes they would look like wires, so there they fade out too.
const EDGE = `#include <project_vertex>
{ float f = dot(normalize(vNormal), normalize(-mvPosition.xyz)); vEdge = (1. - smoothstep(.26, .60, f) * (1. - aTint.w)) * smoothstep(.09, .17, length(mvPosition.xyz)); if (vEdge < .004 || f < -.5) gl_Position.z = 2. * gl_Position.w; }`;   // what is hidden goes behind the far end of the world, straight back: anywhere else and a card that is half hidden is drawn out into a long line
function patch(own, hair) {
  return (s) => {
    Object.assign(s.uniforms, own); s.vertexShader = `attribute vec4 aKind, aBare; varying vec4 vKind, vBare; varying vec3 vRest; varying float vBody; ${hair ? 'attribute vec4 aTint; varying vec3 vTint; varying float vEdge; uniform int uStyle; uniform float uCap;' : 'attribute vec2 aComb; varying vec2 vComb;'}\n` + swap(s.vertexShader, [...(hair ? [['#include <project_vertex>', EDGE]] : []), ['#include <begin_vertex>', `#include <begin_vertex>\nvKind = aKind; vBare = aBare; vRest = position; if (skinIndex.x > 38.5) vRest.x *= -1.; vBody = skinIndex.x < 17.5 ? 1. : 0.; ${hair ? 'vTint = aTint.xyz; if (uStyle > 1 && aBare.x > .4 || vBody > .5 && position.y + .085 * (position.z - .069) > uCap) transformed = vec3(0.);' : 'vComb = aComb * 31.99951;'}`]]);
    const direct = swap(chunk(hair ? 'lights_lambert_pars_fragment' : 'lights_physical_pars_fragment'), hair ? [SOFT, ['reflectedLight.directDiffuse += irradiance', 'reflectedLight.directDiffuse += round_']] : [SHEEN, ['reflectedLight.directDiffuse += irradiance', 'reflectedLight.directDiffuse += round_']]);
    s.fragmentShader = swap(s.fragmentShader, [[`#include <lights_${hair ? 'lambert' : 'physical'}_pars_fragment>`, PARS + (hair ? '\nvarying vec3 vTint; varying float vEdge;\n' : PAINT + BONY + '\nuniform sampler2D uFine; varying vec2 vComb;\n') + direct], ['#include <aomap_fragment>', RIM], ...(hair ? [['#include <map_fragment>', FUR], ['#include <normal_fragment_begin>', 'float faceDirection = 1.; vec3 normal = normalize(vNormal), nonPerturbedNormal = normal;']]
      : [['#include <color_fragment>', '#include <color_fragment>\n' + SKIN.replace('SKIN_LIGHT', palms[0].toFixed(4)).replace('PALM_LIGHT', palms[1].toFixed(4))], ['#include <roughnessmap_fragment>', 'float roughnessFactor = rough_;'], ['#include <metalnessmap_fragment>', 'float metalnessFactor = metal_;'], ['#include <normal_fragment_maps>', 'vec3 mapN = vec3(pack.xy * 2. - 1., 0.); mapN.z = sqrt(max(.01, 1. - dot(mapN.xy, mapN.xy))); normal = normalize(tbn * mapN); { mat3 lie = getTangentFrame(-vViewPosition, nonPerturbedNormal, vComb); normal = normalize(normal + lie[0] * (fine_.y - .5) * 1.25 * fur); hair_ = lie[1]; furry_ = fur * comb_; } if (uStyle > 5) { vec3 dx = dFdx(-vViewPosition), dy = dFdy(-vViewPosition), a = cross(dy, normal), b = cross(normal, dx); float d = dot(dx, a); normal = normalize(abs(d) * normal - sign(d) * (dFdx(lift_) * a + dFdy(lift_) * b)); }'], ['#include <emissivemap_fragment>', 'totalEmissiveRadiance += glow_;'],
        ['#include <lights_fragment_maps>', '#include <lights_fragment_maps>\n{ vec3 r = inverseTransformDirection(reflect(-geometryViewDir, geometryNormal), viewMatrix); radiance += mix(vec3(.05, .038, .03), vec3(.2, .25, .35), smoothstep(-.25, .55, r.y)) * (1. - fur * .85) * (1. + uShow * 2.); }']])]);
  };
}
const lum = (c) => c.r * 0.3 + c.g * 0.6 + c.b * 0.1, STYLES = { mud: 1, frost: 2, stone: 3, magma: 4, gold: 5, glow: 7, bones: 8 };
/** Where the bones of a hand run: for each finger its five joints, seen from above. */
const joints = { value: Array.from({ length: 25 }, () => new THREE.Vector2(9, 9)) }, lay = () => REST.joints.forEach((J, f) => { const a = J[0], from = f ? new THREE.Vector2(a.x * 0.62 + 0.0015, -0.031) : new THREE.Vector2(a.x * 0.55, -0.004); [from, ...J.map((p) => new THREE.Vector2(p.x, p.z))].forEach((p, i) => joints.value[f * 5 + i].copy(p)); });
/** Two materials that belong together, and what they are dyed with. */
export function materials() {
  const look = { uDyed: { value: 0 }, uDye: { value: [0, 1, 2, 3].map(() => new THREE.Color()) }, uStyle: { value: 0 }, uHand: { value: [0, 1, 2].map(() => new THREE.Color()) }, uBlood: { value: 0 }, uShow: { value: 0 }, uPaint: { value: 0 }, uCap: { value: 9 }, uFine: fine, uJoint: joints };
  const skin = new THREE.MeshStandardMaterial({ map: shared.map, normalMap: shared.normalMap }), fur = new THREE.MeshLambertMaterial({ map: shared.hair, side: THREE.DoubleSide, alphaToCoverage: true }); skin.onBeforeCompile = patch(look, false); fur.onBeforeCompile = patch(look, true); skin.customProgramCacheKey = () => 'ape' + palms; fur.customProgramCacheKey = () => 'fur'; made.push(skin, fur);
  /** Dye keeps the light and shade of the hair under it; only the natural coat is left as it grew. */
  look.wear = (furId, handId, faceId, cap = 9) => {
    look.uPaint.value = faceId === 'warpaint' ? 1 : 0; look.uCap.value = cap;
    look.uDyed.value = 1; find('fur', furId).parts.forEach((x, i) => { const c = new THREE.Color(x), l = lum(c); look.uDye.value[i].copy(c).multiplyScalar(Math.min(1.35, 0.62 + 0.5 * l) / light[i]); });      // each part of the coat becomes the colour it should be, with the light and shade of the hair under it
    const h = find('hands', handId); look.uStyle.value = STYLES[handId] || 0; [h.skin, h.pad, h.tip].forEach((x, i) => look.uHand.value[i].set(x));
  };
  look.drop = () => { for (const m of [skin, fur]) { m.dispose(); made.splice(made.indexOf(m), 1); } }; return { skin, fur, look };
}
/** Sixty bones, worked out by us and not by three.js. */
export class Bones extends THREE.Skeleton {
  constructor() { super(new Array(BONES).fill(null), Array.from({ length: BONES }, () => new THREE.Matrix4())); for (let i = 0; i < BONES; i++) for (const d of [0, 5, 10, 15]) this.boneMatrices[i * 16 + d] = 1; this.moved = true; }
  update() { if (this.moved && this.boneTexture) { this.boneTexture.needsUpdate = true; this.moved = false; } }
}
