// The battle you are in, whoever's machine it runs on: loads the map, starts and ends battles, holds the vote in between, and passes on
// what players ask for. Playing alone is the same as being the host of a lobby where nobody else has come yet.
import { Battlefield } from './battlefield.js';
import { Battle } from './battle.js';
import { Army } from './bots.js';
import { Show } from './show.js';
import { ballot, count, orders, VOTE } from './war.js';
import { eventOf } from './modes.js';
import { cleanLoadout, spec } from './arsenal.js';
import { cleanLook, cleanGarage } from './cosmetics.js';
import { settings, cleanName } from './settings.js';
import { V3 } from './vec.js';

export class Game {
  constructor(stage) { Object.assign(this, stage); this.stage = stage; this.field = null; this.battle = null; this.link = null; this.slot = 0; this.vote = null; this.phase = 'none'; this.onPhase = () => {}; this.player.ask = (name, args) => this.ask(name, args); this.earned = 0; }
  get me() { return this.battle?.me; }
  get host() { return !this.link || this.link.host; }
  /** Makes sure that this map is loaded, and no other. */
  load(id, say) { const job = (this.busy || Promise.resolve()).catch(() => {}).then(() => this.#load(id, say)); this.busy = job; return job; }
  async #load(id, say) { if (this.field?.map.id === id) { say?.(1); return this.field; } this.field?.dispose(); this.field = null; const f = await Battlefield.make(id, this.renderer, this.scene, this.stage.level, say); this.sky.set(f.map); this.field = f; this.renderer.shadowMap.needsUpdate = true; return f; }
  /** Who we are, for the others. */
  card() { return { name: cleanName(settings.name) || 'Monkey', look: settings.wearing, garage: settings.garage, loadout: settings.loadout }; }
  /** A battle on the map that is loaded. o: see orders() in war.js. state: what the host has told us about one that is already going on. */
  begin(o, { slot = 0, state = null, others = [] } = {}) {
    this.end(); this.slot = slot; this.orders = o; const B = this.battle = new Battle(this.field, { mode: o.mode, event: o.event, seed: o.seed, clock: o.clock, host: this.host, on: (e) => this.#told(e) }), E = eventOf(o.event); this.army = new Army(B); this.hud.clear(); this.show = new Show(this.stage, B); this.show.feel = (hand, k, ms) => { if (hand >= 0) this.player.haptic(hand, k, ms); else for (const i of [0, 1]) this.player.haptic(i, k, ms); }; this.show.earn = (n) => { settings.xp += n; this.earned += n; }; this.sky.hour = E.hour; this.sky.force = E.weather || null; this.vote = null; this.serial = 0;
    if (state) { B.load(state); B.me = B.get(slot) || null; } else { for (const q of others) if (q.slot !== slot) this.#join(q.slot, q.card, true); this.#join(slot, this.card(), true); B.me = B.get(slot); B.fill(); } this.player.start(B); this.audio.setMode('fight', o.map); this.audio.signal('start'); this.knocks = 0; this.#phase('battle'); this.hud.toast(B.mode.name, { big: true, t: 4 }); this.hud.toast(B.event.id === 'none' ? B.mode.rule : `${B.event.name}: ${B.event.blurb}`, { t: 5 });
  }
  #join(slot, card, quiet = false) { const B = this.battle; B.emit({ t: 'join', who: slot, team: B.weaker(), name: cleanName(card?.name) || 'Monkey', look: cleanLook(card?.look), garage: cleanGarage(card?.garage), loadout: cleanLoadout(card?.loadout), quiet }); }
  /** Host: somebody comes into a battle that is going on, or leaves it. */
  arrive(slot, card) { if (!this.battle || !this.host) return; this.#join(slot, card); this.battle.fill(); }
  depart(slot) { if (!this.battle || !this.host) return; this.battle.leave(slot); if (this.vote) { this.vote.votes.delete(slot); this.#tally(); } }
  end() { if (!this.battle) return; this.show.dispose(); this.player.stop(); this.battle = this.show = this.army = null; this.hud.clear(); this.sky.hour = undefined; this.sky.force = null; }
  leave() { this.end(); this.vote = null; this.#phase('none'); }
  #phase(p) { this.phase = p; this.onPhase(p); }

  // ---- happenings ----------------------------------------------------------------------------------------------------------
  /** Everything battle.js says on this machine: shown here, and passed on. */
  #told(e) { if (e.t === 'claim') { this.link?.pass(e); return; } if (!(e.t === 'boom' && e.ask) || spec(e.w).blast) this.show?.on(e); if (e.t === 'kill' && e.by === this.slot && e.who !== this.slot) { settings.knocks++; this.knocks++; } this.link?.pass(e); if (e.t === 'over') this.#over(e); }
  /** Something has come over the net. */
  hear(e) { const B = this.battle; if (!B) return; if (['shot', 'hurt', 'dent', 'bang', 'crash', 'reload'].includes(e.t)) { if (e.t === 'hurt') { const s = B.get(e.who); if (s) { s.hp = Math.max(1, e.hp); s.calm = 0; } } if (e.t === 'dent') { const v = B.vehicles[e.v]; if (v) v.hp = Math.max(1, e.hp); } } else B.apply(e); if (!(e.t === 'boom' && e.who === this.slot && spec(e.w).blast)) this.show.on(e); if (e.t === 'kill' && e.by === this.slot && e.who !== this.slot) { settings.knocks++; this.knocks++; } if (e.t === 'over') this.#over(e); }
  #over(e) { settings.battles++; const t = this.me?.team; if (e.winner === t) { settings.wins++; settings.xp += 500; this.earned += 500; } else settings.xp += 200; const B = this.battle, what = `${B.mode.name}, ${B.field.map.name}`; if (this.host) { this.war.add(e.winner, B.event.worth || 1, what); this.link?.news?.(); } else this.war.note(e.winner, what); this.onOver?.(e); }

  // ---- what players ask for --------------------------------------------------------------------------------------------------
  ask(name, args = []) { if (this.host) this.serve(this.slot, name, args); else this.link.ask(name, args); }
  /** Host: may they, and if so, it happens. */
  serve(id, name, args) {
    const B = this.battle, s = B?.get(id); if (!s || !Array.isArray(args)) return; switch (name) {
      case 'enter': B.enter(id, args[0] | 0, args[1] | 0); break; case 'exit': B.exit(id); break; case 'deploy': B.deploy(id, String(args[0] || 'base')); break; case 'move': if (B.move(id)) this.link?.moved?.(id); break;
      case 'gear': { const c = args[0] || {}, home = s.alive && !s.seat && B.field.inBase(s.pos.x, s.pos.z) && B.field.bases[s.team] && Math.hypot(s.pos.x - B.field.bases[s.team].x, s.pos.z - B.field.bases[s.team].z) < 45; B.emit({ t: 'gear', who: id, name: cleanName(c.name) || s.name, look: cleanLook(c.look), garage: cleanGarage(c.garage), loadout: cleanLoadout(c.loadout), now: home }); break; }
      case 'mine': if (s.alive && Array.isArray(args[0]) && args[0].length === 3 && args[0].every(Number.isFinite) && V3(args[0]).distanceTo(s.pos) < 14) B.layMine(id, args[0]); break;
      case 'out': if (s.alive) B.fell(s, null, 'fall', false); break;
    }
  }
  // ---- the vote --------------------------------------------------------------------------------------------------------------------
  #ballot() { const o = this.orders, wishes = [settings.wish, ...(this.link?.wishes?.() || [])].filter(Boolean), l = ballot(Math.floor(Math.random() * 1e9), o, wishes); this.opened({ ...l, left: VOTE, winner: this.battle.winner }); this.link?.pass({ t: 'vote', ...l, left: VOTE, winner: this.battle.winner }); this.#tally(); }
  /** The ballot is open, here too. Whoever has a wish has voted already. */
  opened(v) { this.vote = { ...v, votes: new Map(), n: [[0, 0, 0], [0, 0, 0]], mine: [-1, -1] }; const w = settings.wish; this.#phase('vote'); if (w) { const i = v.maps.indexOf(w.map), j = v.modes.indexOf(w.mode); if (i >= 0) this.cast(0, i); if (j >= 0) this.cast(1, j); } }
  cast(k, i) { const v = this.vote; if (!v) return; v.mine[k] = v.mine[k] === i ? -1 : i; if (this.host) this.voted(this.slot, v.mine); else this.link.ask('vote', [v.mine]); }
  /** Host: somebody has made up their mind. */
  voted(slot, l) { const v = this.vote; if (!v || !Array.isArray(l)) return; v.votes.set(slot, [0, 1].map((k) => Number.isInteger(l[k]) && l[k] >= 0 && l[k] < 3 ? l[k] : -1)); this.#tally(); }
  #tally() { const v = this.vote; v.n = count(v.votes.values()).n; this.link?.pass({ t: 'tally', n: v.n, left: v.left }); }
  tallied(e) { const v = this.vote; if (v) { v.n = e.n; v.left = e.left; } }
  #close() { const v = this.vote, { best } = count(v.votes.values()), next = orders(v.maps[best[0]], v.modes[best[1]]); this.link?.pass({ t: 'next', o: next }); this.next(next); }
  /** On to the next battle. */
  async next(o) { this.vote = null; this.#phase('load'); const run = this.run = {}; await this.travel(o, run); }
  /** The way there: dark, load, light. Guests ask the host how things stand once they have arrived. */
  async travel(o, run = this.run = {}, extra = {}) {
    await this.hud.fade(1); if (run !== this.run) return 'moved'; const slot = this.slot; if (this.field?.map.id !== o.map) { this.end(); await this.waiting(o, () => this.load(o.map, (k) => this.progress?.(k))); } if (run !== this.run) return 'moved'; this.slot = slot;
    const st = this.host ? null : await this.link.state(); if (run !== this.run) return 'moved'; if (!st && !this.host) return false; if (this.link) this.slot = this.link.slot; if (st) { this.begin(st.o || o, { slot: this.slot, state: st.s }); if (st.vote) this.opened(st.vote); } else this.begin(o, { slot: this.slot, others: this.link?.cards?.() || [], ...extra }); this.link?.ready?.(); this.hud.fade(0); return true;
  }
  /** Back in touch, with a new host: everything as they see it, except where we are ourselves. */
  resume(st, slot) { const B = this.battle; if (!B || st.o.seed !== this.orders.seed) return; const at = B.me?.pos.clone(); B.host = false; this.slot = slot; B.load(st.s); B.me = B.get(slot) || null; if (B.me && at && B.me.alive) B.me.pos.copy(at); if (st.vote && !this.vote) this.opened(st.vote); this.hud.toast('Connected again', { t: 3 }); this.link.ready(); }
  /** How the wait looks is somebody else's business. */
  waiting = (o, work) => work();
  progress = null;

  /** Once a frame. live: do our hands belong to the battle, or to a menu? */
  update(dt, t, source, input, view, live) {
    const B = this.battle; if (!B) return; this.link?.glide(dt); B.tick(dt); this.army.tick(dt); const s = B.me; if (s) { s.pose = this.player.pose; this.player.update(dt, source, input, live); if (this.player.crashed) this.player.crashed = 0; } else if (B.get(this.slot)) { B.me = B.get(this.slot); }
    if (this.host) { if (B.over && B.over <= 0.011 && this.phase === 'battle') this.#ballot(); if (this.vote && (this.vote.left -= dt) <= 0) this.#close(); } else if (this.vote) this.vote.left = Math.max(0, this.vote.left - dt);
  }
  /** After the camera has found its place. */
  draw(dt, t, view, talking) { this.show?.update(dt, view, this.player, this.sky, t, talking); }
}
