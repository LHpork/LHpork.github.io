// The sky over a battle: the sun and the moon going round, clouds, stars, rain, snow, sandstorms, thunder, flares on parachutes, and the
// flashes of guns beyond the hills. All but the flashes follows
// from the time of day on the shared clock, so every player in a battle sees the same weather without a word being sent.
import * as THREE from 'three';
import { AIR, T } from './surfaces.js';
import { mulberry, smooth, clamp, lerp } from './rng.js';

export const DAY = 960;                     // seconds from one sunrise to the next
const SLOT = 130, EASE = 30;                // how long one kind of weather lasts, and how long it takes to change
/** rain, snow and dust: how much falls or blows. cloud: how much of the sky is covered. fog: how much thicker the air is. */
export const WEATHER = {
  clear: { cloud: 0.25, wind: 0.8 }, cloudy: { cloud: 0.7, wind: 1.1, dim: 0.25 }, rain: { rain: 0.6, cloud: 0.95, fog: 1.7, wind: 1.6, dim: 0.5 }, storm: { rain: 1, cloud: 1, fog: 2.1, wind: 2.8, dim: 0.65, thunder: 1 }, mist: { cloud: 0.6, fog: 3.4, wind: 0.4, dim: 0.35 },
  snow: { snow: 0.55, cloud: 0.9, fog: 2, wind: 1.1, dim: 0.35 }, blizzard: { snow: 1, cloud: 1, fog: 4.6, wind: 3.2, dim: 0.5 }, dust: { dust: 0.5, cloud: 0.5, fog: 2.6, wind: 2.2, dim: 0.25 }, sandstorm: { dust: 1, cloud: 0.8, fog: 5.5, wind: 3.6, dim: 0.4 },
};
const KEYS = ['rain', 'snow', 'dust', 'cloud', 'fog', 'wind', 'dim', 'thunder'], BASE = { rain: 0, snow: 0, dust: 0, cloud: 0.3, fog: 1, wind: 1, dim: 0, thunder: 0 };
const C = (s) => new THREE.Color(s), mix = (a, b, k, out) => out.copy(a).lerp(b, k);

export class Sky {
  /** level: 0 to 2. onThunder(delay, loud) is called when lightning strikes. */
  constructor(scene, level, onThunder = () => {}, onGuns = () => {}) {
    this.scene = scene; this.onThunder = onThunder; this.onGuns = onGuns; this.now = { ...BASE }; this.flash = 0; this.force = null; this.night = 0; this.gloom = 1; this.often = 1; this.flare = { pos: new THREE.Vector3(), power: 0, n: -1 }; this.guns = 0; this.gunsNext = 3; this.mood = null;
    this.sun = new THREE.DirectionalLight('#fff', 3); this.fill = new THREE.HemisphereLight('#fff', '#665', 1); this.fog = scene.fog = new THREE.FogExp2('#abc', 0.005); scene.background = null; this.setLevel(level);
    this.u = { uZenith: { value: C('#3d7fc4') }, uHaze: { value: C('#c7dbe6') }, uSunCol: { value: C('#fff') }, uSunDir: AIR.uSunWorld, uCloud: { value: 0.3 }, uDark: { value: 0 }, uStars: { value: 0 }, uMoon: { value: new THREE.Vector3(0, 1, 0) }, uTime: AIR.uTime, uFlash: { value: 0 }, uGuns: { value: new THREE.Vector4(0, 0, 1, 0) }, tNoise: { value: T.noise } };
    const dome = this.dome = new THREE.Mesh(new THREE.IcosahedronGeometry(800, 4), new THREE.ShaderMaterial({ side: THREE.BackSide, depthWrite: false, fog: false, uniforms: this.u, vertexShader: 'varying vec3 vD; void main() { vD = position; vec4 p = projectionMatrix * vec4(mat3(modelViewMatrix) * position, 1.); gl_Position = p; }', fragmentShader: DOME })); dome.frustumCulled = false; dome.renderOrder = -10; scene.add(dome, this.sun, this.sun.target, this.fill); this.#falling();
  }
  setLevel(level) { this.level = level; const s = this.sun, half = this.half = [0, 26, 42][level]; s.castShadow = level > 0; s.shadow.map?.dispose(); s.shadow.map = null; s.shadow.mapSize.setScalar([512, 1024, 2048][level]); Object.assign(s.shadow.camera, { left: -half, right: half, top: half, bottom: -half, near: 1, far: 170 }); s.shadow.camera.updateProjectionMatrix(); s.shadow.bias = -0.0006; s.shadow.normalBias = [0, 0.09, 0.07][level]; s.shadow.intensity = 0.92; }
  /** look: { zenith, haze, sunset, fog, weather: [names], start: time of day a battle begins with, night: [from, to] if it never gets light, front: how much goes on beyond the hills }. */
  set(map) { this.look = { zenith: '#2f72bd', haze: '#c3d8e4', ground: '#6b6248', sun: '#fff1d6', fog: 0.0042, weather: ['clear'], ...map.sky }; this.map = map; this.seed = [...map.id].reduce((s, c) => s * 31 + c.charCodeAt(0) | 0, 7); }
  /** Which weather it is at a moment: a name for the scoreboard, and how much of everything. */
  weatherAt(clock) { const L = this.look.weather, at = (n) => L[Math.floor(mulberry(this.seed + n * 101)() * L.length)], n = Math.floor(clock / SLOT), k = smooth(0, EASE / SLOT, clock / SLOT - n), a = { ...BASE, ...WEATHER[this.force || at(n - 1)] }, b = { ...BASE, ...WEATHER[this.force || at(n)] }; for (const q of KEYS) this.now[q] = lerp(a[q], b[q], k); this.now.name = this.force || at(n); return this.now; }
  /** 0 to 1 from one midnight to the next. */
  timeAt(clock) { if (this.hour != null) return this.hour; const N = this.look.night; if (N) return lerp(N[0], N[1], 0.5 - 0.5 * Math.cos(clock / DAY * Math.PI + this.seed % 7)) % 1; const p = ((clock / DAY + ((this.look.start ?? 0.4) - DAWN) / (DUSK - DAWN) * LIGHT) % 1 + 1) % 1; return (p < LIGHT ? DAWN + p / LIGHT * (DUSK - DAWN) : DUSK + (p - LIGHT) / (1 - LIGHT) * (1 - DUSK + DAWN)) % 1; }          // nights are short here: most of the war is fought by daylight

  /** A flare on its parachute: where it hangs, and how bright it burns. The same for everybody, since it follows from the clock. */
  #flares(clock) {
    const F = this.flare, every = 74 * this.often, n = Math.floor(clock / every), t = clock - n * every, r = mulberry(this.seed + n * 77), life = Math.min(27, every * 0.92); if (F.n !== n) { F.n = n; F.fresh = t < 2; F.x = (r() - 0.5) * 120; F.z = (r() - 0.5) * 130; F.up = 62 + r() * 16; F.skip = r() < 0.15; }
    F.power = this.night < 0.6 || F.skip || t > life ? 0 : smooth(0.4, 1.3, t) * smooth(life, life - 5, t) * (0.9 + 0.1 * Math.sin(t * 31) * Math.sin(t * 17)); F.pos.set(F.x + Math.sin(t * 0.9) * 1.6 + t * 0.5, (this.map.water ?? 0) + F.up - t * 1.7, F.z + Math.cos(t * 0.7) * 1.6); return F.power;
  }
  /** clock: seconds on the clock all players share. eye: where the head is. roof: 0 to 1, how much there is above it. */
  update(dt, clock, eye, roof = 0) {
    const w = this.weatherAt(clock), L = this.look, t = this.timeAt(clock), swing = t * Math.PI * 2, high = -Math.cos(swing), day = smooth(-0.13, 0.16, high), gold = smooth(-0.22, 0.02, high) * (1 - smooth(0.06, 0.5, high)), U = this.u; this.time = t; this.night = 1 - day; AIR.uNight.value = this.night;
    const sunDir = tmp.set(Math.sin(swing) * 0.88, high + 0.1, 0.42).normalize(), moon = U.uMoon.value.set(-Math.sin(swing) * 0.7, Math.max(0.35, -high * 0.95 + 0.1), -0.5).normalize(); AIR.uSunWorld.value.copy(sunDir); let lit = day > 0.12 ? sunDir : moon;
    const zen = mix(C1.set(L.zenith), C2.set('#070d1b'), 1 - day, U.uZenith.value), haze = mix(C1.set(L.haze), C2.set('#15233a'), 1 - day, U.uHaze.value); haze.lerp(C1.set('#e8935a'), gold * 0.55 * (1 - w.cloud * 0.6)); zen.lerp(C1.set('#4b4a72'), gold * 0.4); const grey = C1.setScalar((haze.r + haze.g + haze.b) / 3 * (1 - w.dim * 0.35)); haze.lerp(grey, w.cloud * 0.5); zen.lerp(grey, w.cloud * 0.72); if (w.dust) { C2.set('#c08f55').multiplyScalar(0.12 + 0.88 * day); haze.lerp(C2, w.dust * 0.8); zen.lerp(C2, w.dust * 0.7); }
    if (w.thunder && Math.random() < dt * 0.09 * w.thunder) { this.flash = 1; this.onThunder(0.5 + Math.random() * 3, 0.5 + Math.random() * 0.5); } this.flash = Math.max(0, this.flash - dt * 3.2); const f = this.flash * (0.5 + 0.5 * Math.sin(this.flash * 40)); U.uFlash.value = f;
    const shine = this.#flares(clock), G = this.gloom, front = (L.front ?? 0.35) * (1 - day); this.guns = Math.max(0, this.guns - dt * 5); if ((this.gunsNext -= dt) < 0) { this.gunsNext = 0.15 + Math.random() * (Math.random() < 0.5 ? 0.5 : 9 / Math.max(0.1, front)); if (front > 0.02 && this.map) { const a = Math.random() * 6.283; U.uGuns.value.set(Math.sin(a), 0.02, Math.cos(a), 0); this.guns = 0.5 + Math.random() * 0.5; this.onGuns(U.uGuns.value, this.guns * Math.min(1, front + 0.3), 1.2 + Math.random() * 2.5); } } U.uGuns.value.w = this.guns * this.guns * Math.min(1, front * 1.4);
    U.uCloud.value = w.cloud; U.uDark.value = w.dim; U.uStars.value = (1 - day) * (1 - w.cloud * 0.9); U.uSunCol.value.set(L.sun).lerp(C1.set('#ff7a2e'), gold * 0.8).multiplyScalar(day * (1 - w.dim * 0.8));
    this.sun.color.set(L.sun).lerp(C1.set('#ff8a45'), gold * 0.7).lerp(C2.set('#9db8ea'), day > 0.12 ? 0 : 1); this.sun.intensity = (day > 0.12 ? 3.3 * smooth(0.12, 0.65, day) : 1.7 * G * smooth(0.12, 0.0, day)) * (1 - w.dim * (day > 0.12 ? 0.85 : 0.5)) + f * 2.4; if (shine > 0.05) { this.sun.color.lerp(C1.set('#ffdca6'), Math.min(1, shine * 2)); this.sun.intensity += shine * 2.6; lit = high_.copy(this.flare.pos).sub(eye).normalize(); } AIR.uSunColor.value.copy(this.sun.color).multiplyScalar(this.sun.intensity / 3); AIR.uFogSun.value.copy(U.uSunCol.value).multiplyScalar(0.9).lerp(haze, 0.25 + w.cloud * 0.5);
    this.fill.color.copy(zen).lerp(haze, 0.55).lerp(WHITE, 0.25 * day).lerp(C1.set('#5f7db0'), (1 - day) * 0.85); this.fill.groundColor.set(L.ground).multiplyScalar(0.8 + 0.2 * day); this.fill.intensity = lerp(2.3 * G, 1.55, day) * (1 + w.dim * 0.35) + f * 3 + shine * 0.5; this.fog.color.copy(haze).lerp(C1.set('#dfe8ff'), f * 0.6); this.fog.density = L.fog * w.fog * (1 + 0.25 * (1 - day) + 0.3 * gold);
    if (this.mood) lit = this.#mood();
    AIR.uWind.value = w.wind; const wet = Math.max(w.rain, 0); this.wet = (this.wet ?? wet) + (wet - (this.wet ?? wet)) * Math.min(1, dt * (wet > (this.wet ?? 0) ? 0.06 : 0.025)); AIR.uWet.value = clamp(this.wet * 1.5, 0, 1); AIR.uSnow.value = this.map.snow ?? 0;
    // the light travels with us, in whole texels, so that the edges of shadows stand still
    if (this.half) { const s = this.half * 2 / this.sun.shadow.mapSize.x * 4; snap.copy(eye); snap.x = Math.round(snap.x / s) * s; snap.y = Math.round(snap.y / s) * s; snap.z = Math.round(snap.z / s) * s; } else snap.copy(eye); this.sun.target.position.copy(snap); this.sun.position.copy(snap).addScaledVector(lit.y < 0.22 ? tmp2.copy(lit).setY(0.22).normalize() : lit, 80); this.sun.target.updateMatrixWorld();
    const F = this.fall, much = Math.max(w.rain, w.snow, w.dust); F.visible = much > 0.02; if (F.visible) { const u = F.material.uniforms; u.uEye.value.copy(eye); const kind = w.snow > 0.01 ? 1 : w.dust > 0.01 ? 2 : 0; u.uKind.value = kind; u.uDrift.value.set(w.wind * [1.2, 1.5, 9][kind], [-15, -1.9, -0.5][kind], w.wind * [0.5, 0.8, 3][kind]); u.uTint.value.copy(kind === 2 ? C1.set('#c79a62') : kind ? WHITE : C1.set('#b9cbd8')).multiplyScalar(0.42 + 0.58 * day + f + shine * 0.5); u.uMuch.value = much * (1 - 0.9 * roof); F.geometry.instanceCount = Math.round(this.drops * clamp(much * 1.1, 0, 1)); }
  }
  /** Light put up by hand, for the camp behind the menu and for pictures: { dir, sun: [colour, strength], fill: [colour, strength, ground], haze, zenith, disc: [colour, strength], fog, cloud }. */
  #mood() {
    const M = this.mood, U = this.u, d = high_.set(...M.dir).normalize(); AIR.uSunWorld.value.copy(d); this.sun.color.set(M.sun[0]); this.sun.intensity = M.sun[1] + this.flash * 2; AIR.uSunColor.value.copy(this.sun.color).multiplyScalar(M.sun[1] / 3); this.fill.color.set(M.fill[0]); this.fill.intensity = M.fill[1] + this.flash; this.fill.groundColor.set(M.fill[2]);
    U.uHaze.value.set(M.haze); U.uZenith.value.set(M.zenith); this.fog.color.set(M.haze); this.fog.density = M.fog; U.uCloud.value = M.cloud; U.uSunCol.value.set(M.disc[0]).multiplyScalar(M.disc[1]); AIR.uFogSun.value.set(M.disc[0]); U.uMoon.value.set(0, -1, 0); return d;
  }
  /** How much a lamp helps: 0 in daylight, 1 at night; a flare over your head makes up for some of it. */
  get dark() { return clamp(this.night * 1.15 - 0.05, 0, 1) * (1 - 0.45 * this.flare.power); }
  /** Rain, snow and sand: streaks that live in a box round the head and come back in at the top. */
  #falling() {
    const n = this.drops = [800, 1900, 3600][this.level], g = new THREE.InstancedBufferGeometry(), r = mulberry(4), a = new Float32Array(n * 4); for (let i = 0; i < n * 4; i++) a[i] = r(); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array([-1, 0, 0, 1, 0, 0, 1, 1, 0, -1, 1, 0]), 3)); g.setIndex([0, 1, 2, 0, 2, 3]); g.setAttribute('aSeed', new THREE.InstancedBufferAttribute(a, 4));
    const m = new THREE.ShaderMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, uniforms: { uEye: { value: new THREE.Vector3() }, uTime: AIR.uTime, uDrift: { value: new THREE.Vector3() }, uKind: { value: 0 }, uTint: { value: C('#fff') }, uMuch: { value: 0 } },
      vertexShader: 'attribute vec4 aSeed; uniform vec3 uEye, uDrift; uniform float uTime, uKind; varying float vA; varying vec2 vP; void main() { vec3 box = vec3(22., 14., 22.); vec3 p = mod(aSeed.xyz * box + uDrift * uTime * (.8 + .4 * aSeed.w) + (uKind > .5 ? vec3(sin(uTime * 1.3 + aSeed.w * 40.), 0., cos(uTime * 1.1 + aSeed.w * 30.)) * .5 : vec3(0.)) - uEye, box) - box * .5; vec3 w = uEye + p; vec3 v = normalize(cameraPosition - w); vec3 along = uKind < .5 ? normalize(uDrift) * .42 : uKind > 1.5 ? normalize(uDrift) * .5 : vec3(0., .022, 0.); vec3 side = normalize(cross(along, v)) * (uKind < .5 ? .0045 : uKind > 1.5 ? .012 : .011) * (.7 + aSeed.w * .8); w += side * position.x + along * (position.y - .5); vP = vec2(position.x, position.y * 2. - 1.); float d = length(p); vA = smoothstep(11., 6., d) * smoothstep(.35, 1.1, d); gl_Position = projectionMatrix * viewMatrix * vec4(w, 1.); }',
      fragmentShader: 'uniform vec3 uTint; uniform float uMuch, uKind; varying float vA; varying vec2 vP; void main() { float a = uKind < .5 ? (1. - abs(vP.x)) * .34 : uKind > 1.5 ? (1. - abs(vP.x)) * (1. - vP.y * vP.y) * .4 : smoothstep(1., .3, length(vP)) * .85; gl_FragColor = vec4(uTint, a * vA * uMuch); }' }); const f = this.fall = new THREE.Mesh(g, m); f.frustumCulled = false; f.renderOrder = 8; f.visible = false; this.scene.add(f);
  }
  dispose() { this.scene.remove(this.dome, this.sun, this.sun.target, this.fill, this.fall); this.sun.shadow.map?.dispose(); this.dome.geometry.dispose(); this.dome.material.dispose(); this.fall.geometry.dispose(); this.fall.material.dispose(); }
}
const DAWN = 0.22, DUSK = 0.78, LIGHT = 0.78;
const high_ = new THREE.Vector3(), tmp = new THREE.Vector3(), tmp2 = new THREE.Vector3(), snap = new THREE.Vector3(), C1 = new THREE.Color(), C2 = new THREE.Color(), WHITE = new THREE.Color(1, 1, 1);
const DOME = `uniform vec3 uZenith, uHaze, uSunCol, uSunDir, uMoon; uniform vec4 uGuns; uniform float uCloud, uDark, uStars, uTime, uFlash; uniform sampler2D tNoise; varying vec3 vD;
float rnd(vec3 p) { return fract(sin(dot(p, vec3(12.9898, 78.233, 37.719))) * 43758.5453); }
void main() { vec3 d = normalize(vD); float up = max(d.y, 0.), sun = max(0., dot(d, uSunDir)); vec3 c = mix(uHaze, uZenith, 1. - exp(-up * 3.6)); c += uSunCol * (pow(sun, 7.) * .28 + pow(sun, 90.) * .5) * (1. - uCloud * .6);
  c += uSunCol * smoothstep(.99955, .9998, sun) * 9. * (1. - uCloud * .85);
  if (uStars > .01) { vec3 q = floor(d * 190.); float s = rnd(q); vec3 f = fract(d * 190.) - .5; c += uStars * step(.9965, s) * smoothstep(.34, .05, length(f)) * (.55 + .45 * sin(uTime * 2.6 + s * 9000.)) * smoothstep(0., .25, d.y); float m = dot(d, uMoon); float disc = smoothstep(.99915, .99935, m); c += uStars * uStars * (disc * vec3(1.7, 1.72, 1.8) * (.75 + .25 * texture2D(tNoise, d.xy * 9.).r) + pow(max(m, 0.), 220.) * vec3(.10, .13, .2)); }
  if (d.y > .015) { vec2 p = d.xz / (d.y + .13) * .055 + uTime * vec2(.00055, .0003); float n = texture2D(tNoise, p).r * .62 + texture2D(tNoise, p * 2.7 + .3).g * .28 + texture2D(tNoise, p * 6.1).b * .10; float k = smoothstep(.66 - uCloud * .42, .84 - uCloud * .30, n + .06); float thick = smoothstep(.45, .9, n + uCloud * .12); vec3 light = uHaze * 1.12 + uSunCol * (.30 + .5 * pow(sun, 5.)) * (1. - uDark * .7); vec3 body = mix(light, uHaze * (.70 - .25 * uDark), thick * .75); c = mix(c, body + uFlash * .7, k * smoothstep(.015, .16, d.y) * .94); }
  c += vec3(1., .62, .3) * uGuns.w * (pow(max(dot(normalize(vec3(d.x, d.y * 2.2, d.z)), uGuns.xyz), 0.), 26.) * .55 + .03) * smoothstep(.5, .0, d.y);
  c += uFlash * .10; gl_FragColor = vec4(c, 1.); 
  #include <tonemapping_fragment>
  #include <colorspace_fragment>
}`;
