// What goes on behind the main menu: the red army's jungle base on an ordinary day. A column drives in through the gate, turns in the yard
// and leaves again, a squad runs past, sentries keep watch, and a helicopter circles overhead. Also the turntable on which you try on
// uniforms and paint. Nobody plays here; everything moves along drawn paths, with the same soldiers and vehicles as in battle.
import * as THREE from 'three';
import { SoldierView } from './soldierview.js';
import { CarView, Car, Fittings } from './carview.js';
import { Fx } from './fx.js';
import { Soldier } from './battle.js';
import { Vehicle } from './fleet.js';
import { Kit } from './kit.js';
import { gunMaterial } from './gunsmith.js';
import { settings } from './settings.js';
import { someLook } from './cosmetics.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), { sin, cos, atan2, PI } = Math, UP = V(0, 1, 0), a = V(), b = V(), c = V();
/** Where you stand: in the base's own measure, x to the side, z towards the gate. */
export const SEAT = [1.5, -4.5];
export class Parade {
  constructor(stage, field) {
    this.field = field; this.time = 0; this.scene = stage.scene; const at = (x, z, up = 0) => field.spot(0, [x, z], up), base = field.bases[0]; this.yaw = base.yaw; this.at = at; this.battle = { id: 3, world: field.world, field, soldiers: new Map(), vehicles: [], get(id) { return this.soldiers.get(id); } }; const B = this.battle;
    // the road out of the gate, there and back again
    const road = field.map.roads[0].pts.slice(0, 4).map(([x, z]) => V(x, 0, z)), line = new THREE.CatmullRomCurve3([at(0, 24), ...road.slice(1)]).getSpacedPoints(26).slice(1, 22), lane = (s) => line.map((p, i) => { a.copy(line[Math.min(i + 1, line.length - 1)]).sub(line[Math.max(0, i - 1)]).setY(0).normalize(); return V(p.x - a.z * s, 0, p.z + a.x * s); }); const end = line.at(-1).clone().add(a.multiplyScalar(6));
    this.loop = new THREE.CatmullRomCurve3([at(2.3, 25), at(3.2, 17), at(6.4, 9), at(3.5, 3.6), at(-3, 3.4), at(-6.5, 8.5), at(-3.4, 16.5), at(-2.3, 25), ...lane(2.3), end, ...lane(-2.3).reverse()].map((p) => p.setY(0)), true, 'centripetal'); this.long = this.loop.getLength(); this.loop.arcLengthDivisions = 900; this.loop.updateArcLengths(); this.long = this.loop.getLength();
    this.squadWay = new THREE.CatmullRomCurve3([[-14, 1], [-9, 9], [-2.5, 13], [4, 12], [12, 9.5], [19, 9], [23, 3], [18, -3.5], [9, -2.5], [6, 1.4], [0, 2.2], [-8, -1.5]].map((p) => at(...p).setY(0)), true); this.squadLong = this.squadWay.getLength();
    const add = (id, o = {}) => { const s = new Soldier(id, 0, { name: '', look: someLook(id * 13 + 5), ...o }); s.hp = 100; s.dead = 0; s.pos.set(0, -30, 0); s.look = o.look || someLook(id * 13 + 5); B.soldiers.set(id, s); return s; }; let id = 20;
    this.column = ['tank', 'jeep', 'truck', 'humvee', 'tank', 'apc'].map((kind, i) => { const v = new Vehicle(i, kind, 0, V(0, -50, 0), 0); v.behind = [0, 17, 32, 49, 92, 108][i]; B.vehicles.push(v); const n = { tank: [0, 1], jeep: [0, 1, 2], truck: [0, 2, 3, 5], humvee: [0, 1], apc: [0, 1] }[kind]; for (const k of n) { const s = add(id++, { loadout: { primary: ['m4', 'ak47', 'm16'][id % 3] } }); v.seats[k] = s.id; s.seat = { v, i: k }; } return v; });
    this.heli = new Vehicle(6, 'heli', 0, V(0, -50, 0), 0); B.vehicles.push(this.heli); for (const k of [0, 1]) { const s = add(id++); this.heli.seats[k] = s.id; s.seat = { v: this.heli, i: k }; }
    this.squad = Array.from({ length: 6 }, (_, i) => { const s = add(id++, { loadout: { primary: ['m4', 'm16', 'm870', 'm249', 'm24', 'ak47'][i] } }); s.lane = [i % 2 ? 0.8 : -0.8, i * 1.25]; return s; });
    this.guards = [[6.2, 0.6, -0.4], [-4.6, 1.2, 0.5], [-9, 6, 1.2], [10.6, 12.4, 2.7]].map(([x, z, yaw], i) => { const s = add(id++, { loadout: { primary: ['m240', 'm24', 'm4', 'm16'][i] } }), p = at(x, z); s.pos.set(p.x, field.world.ray(a.set(p.x, p.y + 2.2, p.z), DOWN, 5) ? p.y + 2.2 - field.world.far + 0.82 : p.y + 0.82, p.z); s.yaw = this.yaw + yaw; return s; });
    for (const [x, z] of [[-28, 22], [28, 22]]) { const s = add(id++, { loadout: { primary: 'm24' } }), p = at(x, z, 6.5 + 0.9); s.pos.copy(p); s.yaw = this.yaw; s.aiming = true; }
    // you, on a crate beside the board, for trying things on
    this.star = add(1, { look: settings.wearing, loadout: settings.loadout }); this.starOn = false; const k = new Kit(); k.tube([0, 0, 0], [0, 0.16, 0], 0.5, 0.46, { layer: 240, color: '#4a5230', sides: 20 }); k.tube([0, 0.16, 0], [0, 0.2, 0], 0.42, 0.42, { layer: 240, color: '#20241a', sides: 20 }); this.stand = new THREE.Mesh(k.geometry(), gunMaterial()); this.stand.visible = false; stage.scene.add(this.stand);
    this.men = new SoldierView(stage.scene, stage.level); this.men.near = Math.max(26, this.men.near); this.men.most += 3; this.cars = new CarView(stage.scene, B, field.map.id); this.fx = new Fx(stage.scene, stage.level); this.fx.lightPools(field.pools || [], field.world); this.lamps = stage.lamps; this.beams = []; this.show = null;
  }
  #ground(x, z) { return this.field.world.terrain.heightAt(x, z); }
  /** Puts a vehicle on the path, level with the ground under it. */
  #drive(v, s, speed, dt) {
    const u = ((s / this.long) % 1 + 1) % 1; this.loop.getPointAt(u, a); this.loop.getPointAt((u + 1.2 / this.long) % 1, b); const yaw = atan2(b.x - a.x, b.z - a.z), fx = sin(yaw), fz = cos(yaw), L = v.spec.size[2] * 0.7, W = v.spec.size[0] * 0.8, h = (l, w) => this.#ground(a.x + fx * l + fz * w, a.z + fz * l - fx * w); const f = h(L, 0), r = h(-L, 0), p = h(0, W), q = h(0, -W); v.remember(); v.pos.set(a.x, (f + r + p + q) / 4, a.z);
    const fw = V(fx * 2 * L, f - r, fz * 2 * L).normalize(), side = V(fz * 2 * W, p - q, -fx * 2 * W).normalize(), up = c.crossVectors(fw, side).normalize(); v.yaw = yaw; v.tilt.slerp(new THREE.Quaternion().setFromUnitVectors(UP, up), Math.min(1, dt * 5 + (v.near ? 0 : 1))); v.near = true; v.settle(); v.vel.set(fx * speed, 0, fz * speed); v.ground = true; let bend = 0; this.loop.getPointAt((u + 5 / this.long) % 1, b); bend = Math.atan2(sin(atan2(b.x - a.x, b.z - a.z) - yaw), cos(atan2(b.x - a.x, b.z - a.z) - yaw)); v.ctl.turn = Math.max(-1, Math.min(1, bend * 1.6)); v.wheel = v.ctl.turn; v.roll += speed * dt;
  }
  update(dt, t, view, audio, sky) {
    this.time += dt; const B = this.battle, speed = 4.2, T = this.time * speed; for (const v of this.column) { v.ctl ??= { turn: 0 }; this.#drive(v, T - v.behind + 60, speed, dt); if (v.spec.turret) { v.turret = sin(this.time * 0.23 + v.id) * 0.5; v.barrel = 0.08; } }
    { const v = this.heli, w = this.time * 0.17, C = this.at(4, 22), R = 46; v.remember(); v.pos.set(C.x + sin(w) * R, C.y + 21 + sin(this.time * 0.3) * 3, C.z + cos(w) * R); v.yaw = w + PI / 2; v.lean = { p: 0.16, r: -0.2 }; v.spin = 1; v.ground = false; v.vel.set(cos(w) * 8, 0, -sin(w) * 8); v.settle(); }
    this.squad.forEach((s) => { const u = (((this.time * 2.7 - s.lane[1]) / this.squadLong) % 1 + 1) % 1; this.squadWay.getPointAt(u, a); this.squadWay.getPointAt((u + 0.006) % 1, b); const yaw = atan2(b.x - a.x, b.z - a.z); s.pos.set(a.x + cos(yaw) * s.lane[0], 0, a.z - sin(yaw) * s.lane[0]); s.pos.y = this.#ground(s.pos.x, s.pos.z) + 0.76; s.yaw = yaw; }); this.guards.forEach((s, i) => { s.yaw += sin(this.time * 0.4 + i * 2) * dt * 0.25; });
    for (const s of B.soldiers.values()) if (s.seat) s.seat.v.eye(s.seat.i, s.pos), s.yaw = s.seat.v.yaw + (s.seat.v.spec.seats[s.seat.i].yaw || 0); const S = this.star; if (this.starOn) { S.pos.copy(this.spotStar).y += 0.76 + 0.2; S.yaw += dt * (this.spin ?? 0.5); S.look = settings.wearing; S.weapon = settings.loadout.primary; S.loadout = settings.loadout; } else S.pos.y = -60; if (this.show) { this.show.turn = (this.show.turn || 0) + dt * 0.35; this.#model(dt); }
    this.men.update(dt, B, view.eye, view.dir, { mine: -1, team: -1 }); this.cars.update(dt, view.eye, view.dir); for (const [i, c] of this.cars.cars.entries()) if (this.show && B.vehicles[i] !== this.heli) c.group.visible = c.group.visible && B.vehicles[i].pos.distanceTo(this.spotCar) > 11; this.fx.light(sky); const { fx, beams } = this, fires = this.field.fires || []; beams.length = 0; fx.fires(dt, fires, view.eye, sky.now.wind); if (sky.now.rain > 0.05) fx.rain(dt, view.eye, sky.now.rain, B.world); if (fx.pools) { fx.pools.material.uniforms.uDark.value = 0.25 + 0.75 * sky.dark; fx.pools.material.uniforms.uTime.value = t % 1000; } this.lamps?.cars(B.vehicles, fx, view.eye, sky.dark, t, beams); const star = this.starOn ? this.spotStar : this.show ? this.spotCar : null, own = this.own ??= { on: true, wide: true, pos: V(), dir: V() }; if (star) { own.pos.copy(view.eye).y += 0.9; own.dir.copy(star).setY(star.y + 0.9).sub(own.pos).normalize(); } this.lamps?.update(dt, t, view.eye, { own: star ? own : null, fires, others: beams, dark: sky.dark, fog: sky.fog.density, world: B.world }); fx.vehicles(dt, B.vehicles, view.eye, B.world); fx.update(dt, B.world); audio.update(view.eye, view.dir, view.up, 0, t, { vehicles: B.vehicles, rain: sky.now.rain || 0, wind: sky.now.wind ?? 1, night: sky.night });
  }
  /** The soldier on the little stage: where, or null to send it away. */
  dress(p, yaw = 0) { this.starOn = !!p; this.stand.visible = !!p; if (p) { this.spotStar = p.clone(); this.stand.position.copy(p); this.star.yaw = yaw; const P = this.men.poseOf(this.star); if (P.state) P.state.last.copy(p); } }
  /** A vehicle on the turntable, painted as the player has it: kind, where; or null. */
  display(kind, p) { if (this.show && this.show.kind !== kind) { this.show.car.dispose(); this.show.fit.dispose(); this.show = null; } if (!kind) return; this.spotCar = p.clone(); if (!this.show) { const car = new Car(kind, 0), v = new Vehicle(90, kind, 0, p.clone(), 0); this.show = { kind, car, v, turn: 2.3, fit: new Fittings(this.scene, [v]) }; this.scene.add(car.group); } }
  #model(dt) { const { car, v, turn, fit } = this.show; v.pos.copy(this.spotCar); v.yaw = this.yaw + turn; v.settle(); car.dress(settings.garage[v.kind], this.field.map.id); car.pose(v, dt); fit.near = [v]; fit.update(); }
  dispose() { this.lamps?.dark(); this.display(null); this.men.dispose(); this.cars.dispose(); this.fx.dispose(); this.stand.removeFromParent(); }
}
const DOWN = V(0, -1, 0);
