// Turns what happens in a battle into something to see, hear and feel. battle.js knows nothing of this; this knows everything of battle.js.
import * as THREE from 'three';
import { SoldierView } from './soldierview.js';
import { CarView } from './carview.js';
import { Fx } from './fx.js';
import { Signs } from './signs.js';
import { spec } from './arsenal.js';
import { TEAMS } from './config.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), a = V(), b = V(), c = V(), d = V(), RIGHT = V(), UP = V(0, 1, 0), FLAME = '#ffb055';
const HOW = { wreck: 'WRECKED', wheels: 'RAN OVER', strike: 'AIR STRIKE', fall: 'FELL', mine: 'MINE', cannon: '105 MM', twenty: '25 MM', heavy: 'M2', rockets: 'ROCKETS', grenade: 'GRENADE', javelin: 'JAVELIN', svd: 'SVD' }, how = (w) => HOW[w] || spec(w)?.name?.toUpperCase() || 'OUT';
export class Show {
  constructor({ scene, audio, hud, level, lamps }, battle) { Object.assign(this, { scene, audio, hud, battle, level, lamps }); this.eye = V(); this.men = new SoldierView(scene, level); this.cars = new CarView(scene, battle, battle.field.map.id); this.fx = new Fx(scene, level); this.signs = new Signs(scene, battle); this.heat = 0; this.feel = () => {}; this.shake = 0; this.points = 0; this.earn = () => {}; this.beat = 0; this.said = {}; this.beams = []; this.fx.onCase = (p) => audio.brass(p); this.fx.onLight = (p, big) => lamps?.flash(p, big, this.eye); this.fx.lightPools(battle.field.pools || [], battle.world); }
  get me() { return this.battle.me; }
  setLevel(level) { this.level = level; this.men.setLevel(level); }
  who(id) { const s = this.battle.get(id); return s ? [s.id === this.me?.id ? 'You' : s.name, s.team] : null; }
  /** One happening, from battle.js or over the net. */
  on(e) {
    const B = this.battle, { audio, hud, fx, me } = this, my = me?.id, s = e.who !== undefined ? B.get(e.who) : null, ours = (t) => !me ? 0 : t === me.team ? 1 : -1;
    switch (e.t) {
      case 'shot': {
        if (s) s.shot = true; const own = e.who === my && my !== undefined, from = a.fromArray(e.from), to = b.fromArray(e.to), far = Math.min(from.distanceTo(this.eye), to.distanceTo(this.eye)); audio.shot(e.w, from, own); this.heat = Math.min(1, this.heat + (far < 60 ? 0.03 : 0.006)); if (far > 190) break; const W = spec(e.w); if (!own && s && !s.seat) this.men.mouth(s, from); d.copy(to).sub(from); const long = d.length(); d.divideScalar(long || 1); if (from.distanceTo(this.eye) < 90) fx.flash(from, d, FLAME, W.kind === 'mounted' ? 1.6 : W.kind === 'shotgun' || W.kind === 'sniper' ? 1.35 : W.kind === 'pistol' ? 0.7 : 0.95); if (own && s.seat === null || far < 14) fx.eject(c.copy(from).addScaledVector(d, -0.42), RIGHT.crossVectors(d, UP).normalize().multiplyScalar(1.6 + Math.random()).setY(1.7 + Math.random() * 0.6), W.kind);
        let what = e.what; if (what === undefined && to.distanceTo(this.eye) < 60) what = B.world.dist(to.x, to.y, to.z) < 0.15 ? B.world.hit : null; const flesh = !!what && !what.spec && what.hp !== undefined; const near = far < [45, 70, 95][this.level]; fx.shot(e.w, from, to, { world: B.world, what: flesh ? null : what, flesh, near }); if (near && what && to.distanceTo(this.eye) < 28) audio.impact(flesh ? 'cloth' : fx.matter(what, to, B.world), to);
        if (!own && s?.team !== me?.team && long > 6) { c.copy(this.eye).sub(from); const along = c.dot(d); if (along > 3 && along < long && c.addScaledVector(d, -along).length() < 1.5) audio.whizz(c.copy(from).addScaledVector(d, along).clone()); } break;
      }
      case 'launch': { a.fromArray(e.pos); const W = spec(e.w); if (W.rate) { audio.shot(e.w, a, e.who === my); fx.flash(a, d.fromArray(e.vel).normalize(), FLAME, W.big ? 2.8 : 1.6); if (s) s.shot = true; } if (W.big && a.distanceTo(this.eye) < 25) fx.shake = Math.max(fx.shake, 0.35); break; }
      case 'boom': { a.fromArray(e.pos); const W = spec(e.w); if (W.blast) { const size = W.blast / 5.2; fx.explosion(a, size, B.world, this.eye); audio.explode(a, size); this.#thump(a, size); } else { audio.hiss(a); fx.poof(a, e.w === 'medkit' ? '#c8d8c0' : '#d6dada'); } break; }
      case 'bang': a.fromArray(e.pos); fx.explosion(a, e.size, B.world, this.eye); audio.explode(a, e.size); this.#thump(a, e.size); break;
      case 'hurt': { if (!s) break; if (e.who === my) { const from = B.get(e.by); if (from) c.copy(from.pos).sub(this.eye).normalize(); else c.set(0, 0, 0); hud.hurt(e.n, c); audio.hurt(); this.feel(-1, Math.min(1, 0.4 + e.n * 0.012), 70); } else if (e.by === my && my !== undefined) { audio.hit(e.head); this.signs.hit(a.copy(s.pos).setY(s.pos.y - (e.head ? 0 : 0.3)), e.head); } break; }
      case 'dent': { const v = B.vehicles[e.v]; if (!v) break; if (e.by === my && my !== undefined) { audio.hit(false); if (e.n > 20) this.signs.hit(a.copy(v.pos).setY(v.pos.y + 1.2), false); } if (me?.seat?.v === v && e.n > 8) { this.feel(-1, Math.min(1, e.n / 90), 80); fx.shake = Math.max(fx.shake, Math.min(0.7, e.n / 140)); audio.impact('metal', a.copy(this.eye).addScaledVector(d.set(0, -0.3, 0), 1)); } break; }
      case 'crash': { const v = B.vehicles[e.v]; if (!v) break; audio.crash(v.pos, e.n); if (me?.seat?.v === v) { this.feel(-1, 0.8, 120); fx.shake = Math.max(fx.shake, 0.4); } break; }
      case 'kill': { if (!s) break; const by = e.by >= 0 && e.by !== e.who ? this.who(e.by) : null, mine = e.by === my && my !== undefined || e.who === my; hud.kill(by, this.who(e.who), how(e.w) + (e.head ? ', HEADSHOT' : ''), mine); if (s.pos.distanceTo(this.eye) < 120) fx.poof(a.copy(s.pos).setY(s.pos.y - 0.5)); if (e.who === my) audio.down(); else { audio.cry(s.pos, 0.85 + (e.who % 7) * 0.05); if (e.by === my && by) { audio.knock(); this.signs.hit(s.pos, true, true); this.feel(1, 0.5, 60); hud.toast(e.head ? `Headshot  +120` : `Enemy down  +100`, { t: 1.6, ink: '#ffe08a' }); const k = me.streak; if (k > 0 && k % 5 === 0) hud.toast(`${k} kills in a row`, { t: 2.4, big: true, ink: '#ffb03a' }); } } break; }
      case 'wreck': { const v = B.vehicles[e.v]; if (!v) break; const by = this.who(e.by); hud.kill(by, [v.spec.name, v.team], how(e.w), e.by === my); if (e.by === my && my !== undefined) { audio.knock(); hud.toast(`${v.spec.name} destroyed  +${v.spec.points}`, { t: 2.2, ink: '#ffe08a' }); } break; }
      case 'zone': { const z = B.zones[e.i], name = B.mode.hill ? 'The hill' : `Zone ${z.id}`; if (e.owner >= 0) { audio.signal('zone', ours(e.owner)); hud.toast(`${name}: ${TEAMS[e.owner].name}`, { ink: TEAMS[e.owner].light, t: 2.4 }); if (e.by?.includes(my)) hud.toast('Taken  +150', { t: 2, ink: '#ffe08a' }); } break; }
      case 'hill': audio.signal('alarm'); hud.toast('The hill has moved', { t: 3.5, big: true }); break;
      case 'flag': { const T = TEAMS[e.team], who = this.who(e.who)?.[0]; if (e.act === 'taken') { audio.signal('flag', -ours(e.team)); hud.toast(e.who === my ? 'You have their flag. Take it home!' : `${who} has the ${T.name} flag`, { ink: T.light, big: e.who === my }); } else if (e.act === 'scored') { audio.signal('win'); hud.toast(`${who} ${e.who === my ? 'have' : 'has'} brought the ${T.name} flag home!`, { ink: TEAMS[1 - e.team].light, big: true, t: 4 }); } else { audio.signal('zone', e.act === 'returned' ? ours(e.team) : 0); hud.toast(`${T.name} flag ${e.act}`, { ink: T.light }); } break; }
      case 'begin': audio.signal('start'); hud.toast('The battle begins', { big: true, t: 4 }); this.said = {}; break;
      case 'spawn': if (s) { if (e.who !== my) fx.poof(a.fromArray(e.pos)); else audio.draw(a.fromArray(e.pos)); } break;
      case 'seat': case 'out': if (s && s.pos.distanceTo(this.eye) < 30) audio.clunk(s.pos); break;
      case 'reload': if (s && e.who !== my) audio.cellOut(s.pos); break;
      case 'crate': audio.chime(); hud.toast('Supplies are coming down', { ink: '#ffe08a' }); break;
      case 'taken': if (e.who === my) { audio.chime(); hud.toast('Full health, and more damage for 20 seconds', { ink: '#ffe08a' }); } break;
      case 'mine': if (e.who === my) audio.beep(a.fromArray(e.pos), 2); break;
      case 'strike': audio.signal('alarm'); hud.toast(`Air strike on zone ${B.zones[e.zone]?.id}!`, { ink: e.team === me?.team ? '#ffe08a' : '#ff9a7a', big: true, t: 4 }); break;
      case 'over': { const w = e.winner, won = w === 2 ? 0 : ours(w); audio.signal(won > 0 ? 'win' : 'lose'); hud.toast(w === 2 ? 'A draw' : `${TEAMS[w].long} win the battle`, { ink: w === 2 ? '#fff4d8' : TEAMS[w].light, big: true, t: 8 }); break; }
      case 'join': if (s?.human && e.who !== my && !e.quiet) hud.toast(`${s.name} joins ${TEAMS[s.team].name}`, { ink: TEAMS[s.team].light }); break;
    }
  }
  #thump(p, size) { const k = 1 - p.distanceTo(this.eye) / (16 * size); if (k > 0) this.feel(-1, k, 60 + 120 * k); }
  /** view: { eye, dir, up }. */
  update(dt, view, player, sky, t, talking) {
    const B = this.battle, me = this.me, { fx } = this; this.eye.copy(view.eye); const dark = this.dark = sky.dark; fx.light(sky); fx.fires(dt, B.field.fires || [], view.eye, sky.now.wind); if (sky.now.rain > 0.05 && !this.roof) fx.rain(dt, view.eye, sky.now.rain, B.world); if (fx.pools) { fx.pools.material.uniforms.uDark.value = 0.25 + 0.75 * dark; fx.pools.material.uniforms.uTime.value = t % 1000; } this.#lights(dt, t, view, player, sky, dark); fx.vehicles(dt, B.vehicles, view.eye, B.world); fx.flying(dt, B.shots); for (const q of B.clouds) fx.pot(q, dt); for (const q of B.baskets) fx.basket(q, dt); fx.update(dt, B.world); this.men.update(dt, B, view.eye, view.dir, { mine: me?.id ?? -1, team: me?.team ?? -1, talking }); this.cars.update(dt, view.eye, view.dir); this.signs.update(dt, view.eye, { me, lock: player?.lock, wind: sky.now.wind, dark: sky.dark });
    this.heat = Math.max(0, this.heat - dt * 0.12); const inside = me?.seat?.v || null; if ((this.roofed = (this.roofed || 0) - dt) < 0) { this.roofed = 0.4; this.roof = B.field.roof(view.eye); } this.audio.update(view.eye, view.dir, view.up, me ? me.vel.length() : 0, t, { vehicles: B.vehicles, inside, rain: sky.now.rain || 0, wind: sky.now.wind ?? 1, night: sky.night, roof: this.roof, heat: this.heat, wet: me && B.world.terrain.water !== undefined && view.eye.y < B.world.terrain.water + 0.35 ? 1 : 0, fires: B.field.fires });
    if (me?.alive && me.hp < 35 && (this.beat -= dt) < 0) { this.beat = 0.95; this.audio.heart(); } for (const at of [60, 30, 10]) if (!B.over && B.left < at && !this.said[at] && B.mode.minutes * 60 > 90) { this.said[at] = true; if (B.left > at - 3) { this.hud.toast(at === 60 ? 'One minute left' : `${at} seconds left`, { t: 2.5, ink: '#ffb08a' }); this.audio.tick(); } }
    if (me) { if (me.score > this.points) this.earn(me.score - this.points); this.points = me.score; }
  }
  /** Your flashlight, everybody else's, the lamps of vehicles, and flares. */
  #lights(dt, t, view, player, sky, dark) {
    const B = this.battle, me = this.me, { fx, beams } = this, F = sky.flare; beams.length = 0; if (F.power > 0.02) { fx.gleam(F.pos, 1.6 + 3.4 * F.power, '#ffe2b0', F.power); fx.gleam(F.pos, 14, '#ffb870', 0.16 * F.power); if (Math.random() < dt * 14) fx.smoke.add(a.copy(F.pos), b.set(0.3, 0.6, 0), { size: 0.4, grow: 0.9, life: 4, color: '#c9c2b6', alpha: 0.35, what: 1 }); } if (F.fresh) { F.fresh = false; if (dark > 0.5 && !F.skip) this.audio.pop(F.pos); }
    if (dark > 0.05) for (const s of B.soldiers.values()) { if (s === me || !s.alive || s.seat || !(s.human ? s.pose?.torch : true)) continue; const far = s.pos.distanceTo(view.eye); if (far > 130) continue; if (!this.men.mouth(s, a)) { a.set(Math.sin(s.yaw) * 0.5, -0.18, Math.cos(s.yaw) * 0.5).add(s.pos); } b.set(Math.sin(s.yaw) * Math.cos(s.pitch), Math.sin(s.pitch), Math.cos(s.yaw) * Math.cos(s.pitch)); if (s.pose?.gun.on) b.set(0, 0, -1).applyQuaternion(s.pose.gun.q); if (far < 70) beams.push([a.clone(), b.clone()]); const k = Math.max(0, c.copy(view.eye).sub(a).normalize().dot(b)); fx.gleam(a, 0.09 + far * 0.002 + 0.7 * k ** 10, '#fff0d0', (0.25 + 0.75 * k ** 4) * dark); }
    this.lamps?.cars(B.vehicles, fx, view.eye, dark, t, beams);
    const seat = me?.seat, own = this.own ??= { on: false, pos: V(), dir: V(), wide: false }; own.on = !!me?.alive && !!player?.torch; own.wide = false; if (seat && seat.i === 0) { const v = seat.v, S = v.spec; own.on = true; own.wide = true; v.toWorld(own.pos.set(0, S.sea ? 3.3 : S.fly ? 0.6 : S[1] + 0.8, S.size[2] + 0.25), own.pos); own.dir.set(0, S.fly ? -0.3 : -0.1, 1).normalize().applyQuaternion(v.quat); } else if (own.on) player.lampAt(own.pos, own.dir);
    this.lamps?.update(dt, t, view.eye, { own, fires: B.field.fires || [], others: beams, dark, fog: sky.fog.density, world: B.world });
  }
  dispose() { this.lamps?.dark(); this.men.dispose(); this.cars.dispose(); this.fx.dispose(); this.signs.dispose(); }
}

