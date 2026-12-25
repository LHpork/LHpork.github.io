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
import { base, bridge, BASE } from './structures.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z);
const pause = () => new Promise((r) => setTimeout(r, 0));
let solidMat = null;
export class Battlefield {
  constructor(id) { this.map = mapOf(id); this.group = new THREE.Group(); this.decks = []; this.stock = []; }
  /** The part that every computer in a battle needs, whether it draws anything or not. */
  lay() {
    const { map } = this, terrain = this.terrain = new Terrain(map), world = this.world = new World(terrain), k = this.kit = new Kit(world); this.limit = map.limit; const self = this, y = (x, z) => terrain.heightAt(x, z);
    const m = { terrain, y, at: (x, h, z, yaw, f) => { k.push(x, h, z, yaw); f(); k.pop(); }, put: (x, z, yaw, f) => m.at(x, y(x, z), z, yaw, f), twin: (x, z, yaw, f) => { m.at(x, y(x, z), z, yaw, f); m.at(-x, y(-x, -z), -z, yaw + Math.PI, f); }, span: (x, z, yaw, len, w, h, o) => { m.at(x, h, z, yaw, () => bridge(k, len, w, { deep: 6, ...o })); self.decks.push({ x, z, yaw, len, w, y: h }); },
      bases: (o) => map.bases.forEach((b, team) => m.at(b.x, y(b.x, b.z), b.z, b.yaw, () => base(k, team, o))),
      scatter: (n, f, clear, low = -1e9) => { const r = mulberry(map.seed * 7 + n); let left = n; for (let i = 0; i < n * 12 && left > 0; i++) { const a = r() * 6.283, d = Math.sqrt(r()) * (map.limit - 6), x = Math.cos(a) * d, z = Math.sin(a) * d; if (terrain.roadAt(x, z) < clear || y(x, z) < low || self.inBase(x, z, 4) || map.zones.some((q) => Math.hypot(x - q.x, z - q.z) < q.r + 3) || world.solid(x, y(x, z) + 0.5, z) < 0.6) continue; const seed = Math.floor(r() * 1e6), yaw = r() * 6.283; m.at(x, y(x, z), z, yaw, () => f(mulberry(seed))); m.at(-x, y(-x, -z), -z, yaw + Math.PI, () => f(mulberry(seed))); left -= 2; } } };
    map.build(k, m); return this;
  }
  inBase(x, z, more = 0) { for (const b of this.map.bases) { const dx = x - b.x, dz = z - b.z, c = Math.cos(b.yaw), s = Math.sin(b.yaw); if (Math.abs(dx * c - dz * s) < 32 + more && Math.abs(dx * s + dz * c) < 28 + more) return true; } return false; }
  /** A place inside a base, given the way the plan in structures.js has it. */
  spot(team, [sx, sz], up = 0) { const b = this.map.bases[team], c = Math.cos(b.yaw), s = Math.sin(b.yaw), x = b.x + sx * c + sz * s, z = b.z - sx * s + sz * c; return V(x, this.terrain.heightAt(x, z) + up, z); }
  plant() { const { world, terrain, map } = this; this.flora = new Flora(map, terrain, world, (x, z, r) => { if (this.inBase(x, z)) return true; const h = terrain.heightAt(x, z); return world.solid(x, h + 0.35, z) < r * 0.5 || world.solid(x, h + 1.6, z) < r * 0.5; }); return this; }
  find() { this.nav = new Nav(this.terrain, this.world, this.decks, this.map); this.places(); const [a, b] = this.bases; this.nav.foot.keep(a.spawns[0], b.spawns[0]); this.nav.wheel.keep(a.pads.tank[0].pos, b.pads.tank[0].pos); return this; }
  /** Bases, parking places and points to come into battle. */
  places() { this.bases = this.map.bases.map((b, team) => ({ ...b, team, y: this.terrain.heightAt(b.x, b.z), armoury: this.spot(team, BASE.armoury), flag: this.spot(team, BASE.flag), spawns: BASE.spawns.map((p) => this.spot(team, p)), pads: Object.fromEntries(Object.entries(BASE.pads).map(([kind, l]) => [kind, l.map((p) => ({ pos: this.spot(team, p), yaw: b.yaw }))])) })); this.zones = this.map.zones.map((z) => ({ ...z, y: this.terrain.heightAt(z.x, z.z) })); }
  /** What there is to see. */
  draw(renderer, scene, level) {
    const { group, terrain, map, kit } = this; this.level = level; solidMat ??= solidMaterial(); const shade = []; for (const [x, z, r] of this.flora.trees()) shade.push([x, z, r, 0.42]); this.plan = terrain.plan(shade); this.groundMat = groundMaterial(map, this.plan); this.ground = terrain.build(this.groundMat); group.add(this.ground); this.blocks = chunks(kit, 48, solidMat); for (const b of this.blocks) group.add(b); this.kit = null;
    this.flora.build(renderer, level); group.add(this.flora.group); if (map.water !== undefined) { this.water = makeWater(map, terrain); group.add(this.water); } scene.add(group); return this;
  }
  static async make(id, renderer, scene, level, say = () => {}) { const f = new Battlefield(id); say(0.05); await pause(); f.lay(); say(0.35); await pause(); f.plant(); say(0.55); await pause(); f.find(); say(0.75); await pause(); if (renderer) f.draw(renderer, scene, level); say(1); return f; }
  update(eye, dir, sky, force) { this.ground.detail(eye); this.flora.update(eye, dir, force); this.water?.light(sky.fill); const far = 1.9 / (sky.fog.density + 1e-5); for (const b of this.blocks) { const s = b.geometry.boundingSphere; b.visible = Math.hypot(s.center.x - eye.x, s.center.z - eye.z) - s.radius < far; } }
  /** 0 in the open, 1 under a roof: rain and echoes ask. */
  roof(p) { UPWARD.set(p.x, p.y + 0.1, p.z); return this.world.ray(UPWARD, SKYWARD, 14) ? 1 : 0; }
  dispose() { this.group.removeFromParent(); this.flora?.dispose(); this.plan?.dispose(); this.groundMat?.dispose(); this.ground?.traverse((o) => o.geometry?.dispose()); for (const b of this.blocks || []) b.geometry.dispose(); if (this.water) { this.water.geometry.dispose(); this.water.material.uniforms.tDepth.value.dispose(); this.water.material.dispose(); } }
}
const UPWARD = V(), SKYWARD = V(0, 1, 0);
