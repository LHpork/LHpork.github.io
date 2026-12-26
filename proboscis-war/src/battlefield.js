// One place on the map of the war: the ground, everything that stands and grows on it, its sky, and the ways through it.
import * as THREE from 'three';
import { Terrain } from './terrain.js';
import { World } from './solid.js';
import { Kit, chunks } from './kit.js';
import { Flora } from './flora.js';
import { Nav } from './nav.js';
import { makeWater } from './water.js';
import { groundMaterial, solidMaterial } from './surfaces.js';
import { mulberry } from './rng.js';
import { mapOf } from './maps.js';
import { base, bridge, pier, BASE } from './structures.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z);
const pause = () => new Promise((r) => setTimeout(r, 0));
let solidMat = null;
export class Battlefield {
  constructor(id) { this.map = mapOf(id); this.group = new THREE.Group(); this.decks = []; this.fires = []; this.pools = []; }
  /** The part that every computer in a battle needs, whether it draws anything or not. */
  lay() {
    const { map } = this, terrain = this.terrain = new Terrain(map), world = this.world = new World(terrain), k = this.kit = new Kit(world); this.limit = map.limit; const self = this, y = (x, z) => terrain.heightAt(x, z);
    const m = { terrain, y, at: (x, h, z, yaw, f) => { k.push(x, h, z, yaw); f(); k.pop(); }, put: (x, z, yaw, f) => m.at(x, y(x, z), z, yaw, f), twin: (x, z, yaw, f) => { m.at(x, y(x, z), z, yaw, f); m.at(-x, y(-x, -z), -z, yaw + Math.PI, f); }, span: (x, z, yaw, len, w, h, o) => { m.at(x, h, z, yaw, () => bridge(k, len, w, { deep: 6, ...o })); self.decks.push({ x, z, yaw, len, w, y: h }); },
      /** A pier out into the water, from its landward end. wide: false, because nobody should drive on it. */
      pier: (x, h, z, yaw, len, w = 2.6) => { m.at(x, h, z, yaw, () => pier(k, len, w)); self.decks.push({ x: x + Math.sin(yaw) * len / 2, z: z + Math.cos(yaw) * len / 2, yaw, len, w, y: h, wide: false }); },
      /** Something burns here, and on the other half: see fx.js. */
      burn: (x, z, size = 1, up = 0) => { for (const s of [1, -1]) self.fires.push({ x: x * s, y: y(x * s, z * s) + up, z: z * s, size }); },
      bases: (o) => map.bases.forEach((b, team) => m.at(b.x, y(b.x, b.z), b.z, b.yaw, () => base(k, team, o))),
      scatter: (n, f, clear, low = -1e9) => { const r = mulberry(map.seed * 7 + n); let left = n; for (let i = 0; i < n * 12 && left > 0; i++) { const a = r() * 6.283, d = Math.sqrt(r()) * (map.limit - 6), x = Math.cos(a) * d, z = Math.sin(a) * d; if (terrain.roadAt(x, z) < clear || y(x, z) < low || self.inBase(x, z, 4) || map.zones.some((q) => Math.hypot(x - q.x, z - q.z) < q.r + 3) || world.solid(x, y(x, z) + 0.5, z) < 0.6) continue; const seed = Math.floor(r() * 1e6), yaw = r() * 6.283; m.at(x, y(x, z), z, yaw, () => f(mulberry(seed))); m.at(-x, y(-x, -z), -z, yaw + Math.PI, () => f(mulberry(seed))); left -= 2; } } };
    map.build(k, m); return this;
  }
  inBase(x, z, more = 0) { for (const b of this.map.bases) { const dx = x - b.x, dz = z - b.z, c = Math.cos(b.yaw), s = Math.sin(b.yaw); if (Math.abs(dx * c - dz * s) < 32 + more && Math.abs(dx * s + dz * c) < 28 + more) return true; } return false; }
  /** A place inside a base, given the way the plan in structures.js has it. */
  spot(team, [sx, sz], up = 0) { const b = this.map.bases[team], c = Math.cos(b.yaw), s = Math.sin(b.yaw), x = b.x + sx * c + sz * s, z = b.z - sx * s + sz * c; return V(x, this.terrain.heightAt(x, z) + up, z); }
  plant() { const { world, terrain, map } = this; this.flora = new Flora(map, terrain, world, (x, z, r) => { if (this.inBase(x, z)) return true; const h = terrain.heightAt(x, z); return world.solid(x, h + 0.35, z) < r * 0.5 || world.solid(x, h + 1.6, z) < r * 0.5; }); return this; }
  find() { this.nav = new Nav(this.terrain, this.world, this.decks, this.map); this.places(); const [a, b] = this.bases; this.nav.foot.keep(a.spawns[0], b.spawns[0]); this.nav.wheel.keep(a.pads.tank[0].pos, b.pads.tank[0].pos); if (a.pads.boat) this.nav.sea.keep(a.pads.boat[0].pos, b.pads.boat[0].pos); return this; }
  /** Bases, parking places and points to come into battle. */
  places() { const { map } = this; this.pools = this.fires.map((f) => ({ ...f, r: 4.6 * f.size, color: '#ff8a34', fire: true })); for (const t of [0, 1]) for (const s of [1, -1]) { const p = this.spot(t, [s * 27, 7.5]); this.pools.push({ x: p.x, y: p.y, z: p.z, r: 8, color: '#ffe2a8' }); } this.bases = this.map.bases.map((b, team) => ({ ...b, team, y: this.terrain.heightAt(b.x, b.z), armoury: this.spot(team, BASE.armoury), flag: this.spot(team, BASE.flag), spawns: BASE.spawns.map((p) => this.spot(team, p)), docks: map.docks?.map(([x, z]) => { const s = team ? -1 : 1; return V(x * s, this.terrain.heightAt(x * s, z * s), z * s); }), pads: Object.fromEntries(Object.entries(BASE.pads).map(([kind, l]) => [kind, l.map((p) => ({ pos: this.spot(team, p), yaw: b.yaw }))]).concat(map.boats ? [['boat', map.boats.map(([x, z, yaw]) => { const s = team ? -1 : 1; return { pos: V(x * s, map.water - 0.62, z * s), yaw: yaw + (team ? Math.PI : 0) }; })]] : [])) })); this.buoys = map.buoys?.map((z) => ({ ...z, y: map.water })); this.zones = this.map.zones.map((z) => ({ ...z, y: this.terrain.heightAt(z.x, z.z) })); }
  /** What there is to see. */
  draw(renderer, scene, level) {
    const { group, terrain, map, kit } = this; this.level = level; solidMat ??= solidMaterial(); const shade = []; for (const [x, z, r] of this.flora.trees()) shade.push([x, z, r, 0.42]); this.plan = terrain.plan(shade); this.groundMat = groundMaterial(map, this.plan); this.ground = terrain.build(this.groundMat); group.add(this.ground); this.blocks = chunks(kit, 48, solidMat); for (const b of this.blocks) group.add(b); this.kit = null;
    this.flora.build(renderer, level); group.add(this.flora.group); if (map.water !== undefined) { this.water = makeWater(map, terrain); group.add(this.water); } scene.add(group); return this;
  }
  static async make(id, renderer, scene, level, say = () => {}) { const f = new Battlefield(id); say(0.05); await pause(); f.lay(); say(0.35); await pause(); f.plant(); say(0.55); await pause(); f.find(); say(0.75); await pause(); if (renderer) f.draw(renderer, scene, level); say(1); return f; }
  update(eye, dir, sky, force) { this.ground.detail(eye); this.flora.update(eye, dir, force); this.water?.light(sky.fill, sky.dark); const far = 1.9 / (sky.fog.density + 1e-5); for (const b of this.blocks) { const s = b.geometry.boundingSphere; b.visible = Math.hypot(s.center.x - eye.x, s.center.z - eye.z) - s.radius < far; } }
  /** 0 in the open, 1 under a roof: rain and echoes ask. */
  roof(p) { UPWARD.set(p.x, p.y + 0.1, p.z); return this.world.ray(UPWARD, SKYWARD, 14) ? 1 : 0; }
  dispose() { this.group.removeFromParent(); this.flora?.dispose(); this.plan?.dispose(); this.groundMat?.dispose(); this.ground?.traverse((o) => o.geometry?.dispose()); for (const b of this.blocks || []) b.geometry.dispose(); if (this.water) { this.water.geometry.dispose(); this.water.material.uniforms.tDepth.value.dispose(); this.water.material.dispose(); } }
}
const UPWARD = V(), SKYWARD = V(0, 1, 0);
