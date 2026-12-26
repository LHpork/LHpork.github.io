// Lobbies without a server of our own (taken over from Sworm). Browsers find each other through PeerJS's free public meeting service,
// which only passes on the introductions; after that everyone is connected straight to the host, the player whose machine runs the
// battle. If the host leaves, one of the others takes over at the lobby's next address.
import { SEATS as LOBBY, VERSION } from './config.js';

export const LETTERS = 'BCDFGHJKLMNPQRSTVWXZ', CODE = 4;
const HOME = () => globalThis.PWAR_MEET || {}, ADDRESSES = 3, OPEN = 'OPEN';
export const ICE = { iceServers: [{ urls: ['stun:stun.l.google.com:19302', 'stun:stun.cloudflare.com:3478'] }, { urls: ['turn:eu-0.turn.peerjs.com:3478', 'turn:us-0.turn.peerjs.com:3478'], username: 'peerjs', credential: 'peerjsp' }] };
const wait = (ms) => new Promise((r) => setTimeout(r, ms)), random = (n) => Array.from(crypto.getRandomValues(new Uint8Array(n)), (b) => (b % 36).toString(36)).join(''), address = (code, turn) => `pwar${VERSION}-${code}-${turn % ADDRESSES}`;
/** The public battles. Everybody knows their codes, so anybody can walk in. */
export const PUBLIC = ['Alpha Company', 'Bravo Company', 'Charlie Company', 'Delta Company', 'Echo Company', 'Foxtrot Company', 'First Fleet', 'Second Fleet'].map((name, i) => ({ name, code: OPEN + (i + 1), ...(i > 5 && { navy: true }) }));
const alike = (code) => { const navy = !!PUBLIC.find((p) => p.code === code)?.navy; return PUBLIC.filter((p) => !!p.navy === navy).map((p) => p.code); };          // on land or at sea: nobody is moved from one to the other
export const newCode = () => Array.from(crypto.getRandomValues(new Uint8Array(CODE)), (b) => LETTERS[b % LETTERS.length]).join('');
export const cleanCode = (s) => String(s || '').toUpperCase().split('').filter((c) => LETTERS.includes(c)).join('').slice(0, CODE);
/** PeerJS is only fetched when somebody plays online. */
const library = () => globalThis.peerjs ? Promise.resolve() : new Promise((done, fail) => { const s = document.createElement('script'); s.src = new URL('../vendor/peerjs.min.js', import.meta.url); s.onload = done; s.onerror = fail; document.head.append(s); });

/** Our seat at the meeting service. */
class Desk {
  constructor(id) { this.id = id; this.closed = false; this.pause = 2000; this.onCall = null; this.absent = new Set(); }
  /** Resolves 'open', 'taken', 'down' or 'barred': the page we are shown in forbids connections, as a Claude page does. */
  async sit() {
    try { await library(); } catch { return 'down'; } if (this.closed) return 'down';
    return new Promise((done) => {
      const P = this.peer = new globalThis.peerjs.Peer(this.id, { debug: 0, config: ICE, ...HOME() }), late = setTimeout(() => done('down'), 9000); P.on('open', () => { clearTimeout(late); this.pause = 2000; done('open'); }); document.addEventListener('securitypolicyviolation', (e) => { if (/^wss?:/.test(e.blockedURI)) { clearTimeout(late); done('barred'); } }); P.on('connection', (c) => this.onCall ? this.onCall(c) : c.close());
      P.on('error', (e) => { if (e.type === 'peer-unavailable') { this.absent.add(String(e.message).split(' ').pop()); return; } clearTimeout(late); done(e.type === 'unavailable-id' ? 'taken' : 'down'); });
      P.on('disconnected', () => { if (this.keep && !this.closed) setTimeout(() => { if (!this.closed && !P.destroyed && P.disconnected) try { P.reconnect(); } catch { /* next time */ } }, this.pause = Math.min(30000, this.pause * 1.7)); });
    });
  }
  get open() { return !!this.peer && this.peer.open && !this.closed; }
  call(them) { return new Wire(this.peer.connect(them, { serialization: 'raw', reliable: true, metadata: { v: VERSION } })); }
  /** Stops taking calls. Players already connected stay connected. */
  hush() { this.closed = true; try { this.peer?.disconnect(); } catch { /* already gone */ } }
  leave() { this.closed = true; try { this.peer?.destroy(); } catch { /* already gone */ } }
}

/** One straight connection to another player: `say` for things that must arrive, `throw` for where everyone is. */
class Wire {
  constructor(conn) {
    this.conn = conn; this.heard = Date.now(); conn.on('open', () => { this.heard = Date.now(); this.#fast(); this.onOpen?.(); }); conn.on('close', () => this.end()); conn.on('error', () => this.end());
    conn.on('data', (d) => { this.heard = Date.now(); if (typeof d !== 'string' || d.length > 65536) return; let m; try { m = JSON.parse(d); } catch { return; } if (m && typeof m === 'object') this.onSay?.(m); });
  }
  #fast() { try { const q = this.fast = this.conn.peerConnection.createDataChannel('quick', { negotiated: true, id: 100, ordered: false, maxRetransmits: 0 }); q.binaryType = 'arraybuffer'; q.onmessage = (e) => { this.heard = Date.now(); if (e.data instanceof ArrayBuffer) this.onThrow?.(new Uint8Array(e.data)); }; } catch { this.end(); } }
  say(m) { if (this.conn.open) try { this.conn.send(typeof m === 'string' ? m : JSON.stringify(m)); } catch { this.end(); } }
  throw(b) { if (this.fast?.readyState === 'open' && this.fast.bufferedAmount < 40000) try { this.fast.send(b); } catch { /* the next one will do */ } }
  end() { if (this.over) return; this.over = true; try { this.conn.close(); } catch { /* already closed */ } this.onEnd?.(); }
}

/** on: { role(), joined(slot), left(slot), message(slot, m), bytes(slot, b), lost(), gone(), others(): [places], resting(): bool, card(): what callers get to hear about us } */
export class Lobby {
  constructor(on) { this.on = on; this.role = null; this.slot = 0; this.code = ''; this.turn = 0; this.wires = new Map(); this.waiting = new Set(); this.dead = false; this.why = 'down'; }
  get open() { return this.code.startsWith(OPEN); }
  get size() { return this.role === 'host' ? this.wires.size + 1 : this.people || 1; }

  // ---- finding a lobby -------------------------------------------------------------------
  /** Joins the fullest public lobby with room in it, or starts one. what: 'war', or 'navy' for ships. */
  async match(what) { return this.#busy(async () => {
    const codes = PUBLIC.filter((p) => !!p.navy === (what === 'navy')).map((p) => p.code), found = await this.#call(codes, 2600); if (found === null) return this.why; if (await this.#pick(found) === 'in') return 'in';
    for (const code of codes) if (!found.some((f) => f.code === code)) { const r = await this.#claim(code); if (r) return r; } return 'full';
  }); }
  /** What is going on in the public lobbies: [{ code, n, map, mode }], or null if there is no way to find out. */
  async browse() { return this.#busy(async () => { const l = await this.#call(PUBLIC.map((p) => p.code), 3200, true); l?.forEach((f) => f.wire.end()); return l && l.map(({ code, n, card }) => ({ code, n, map: card.map, mode: card.mode })); }); }
  async create() { return this.#busy(async () => { for (let i = 0; i < 4; i++) { const r = await this.#host(newCode(), 0); if (r !== 'taken') return r; } return 'down'; }); }
  async enter(code) { return this.#busy(async () => { const open = PUBLIC.some((p) => p.code === code); if (!open) code = cleanCode(code); if (open) { const found = await this.#call([code], 2600); if (found === null) return this.why; if (found.length) return this.#pick(found); return await this.#claim(code) || 'full'; } for (const ms of [5000, 9000]) { const found = await this.#call([code], ms); if (found === null) return this.why; if (found.length) return this.#pick(found); if (this.nobody) break; } return this.nobody ? 'none' : 'blocked'; }); }
  async #busy(f) { this.working = true; try { const r = await f(); if (this.dead) { this.leave(); return 'gone'; } return r; } finally { this.working = false; } }

  /** Starts a lobby at the first address that is free. An address can stay taken for a minute after a headset falls asleep. */
  async #claim(code) { for (let turn = 0; turn < ADDRESSES; turn++) { const r = await this.#host(code, turn); if (r !== 'taken') return r; await wait(300 + Math.random() * 500); const f = await this.#call([code], 2500); if (f && await this.#pick(f) === 'in') return 'in'; } return null; }
  /** Calls every address these lobbies could be at. Returns those that picked up, fullest first and still on the line, or null if the meeting service is unreachable. */
  async #call(codes, ms, every = false) {
    const desk = await this.#desk(); if (!desk) return null; const found = [], lines = [], names = []; let first = 0;
    for (const code of codes) for (let turn = 0; turn < ADDRESSES; turn++) { const them = address(code, turn); if (them === desk.id) continue; desk.absent.delete(them); names.push(them); const wire = desk.call(them), f = { code, turn, wire, n: 0 }; lines.push(f); wire.onSay = (m) => { if (m.t !== 'lobby' || f.n) return; f.n = Math.max(1, +m.n || 1); f.card = { map: String(m.map || '').slice(0, 12), mode: String(m.mode || '').slice(0, 12) }; found.push(f); first ||= Date.now(); }; }
    const end = Date.now() + ms, all = () => names.every((k) => desk.absent.has(k)); while (Date.now() < end && !(first && Date.now() - first > (every ? 1200 : 350)) && !all() && !this.dead) await wait(40);
    this.nobody = all(); for (const f of lines) if (!f.n || this.dead) f.wire.end(); return this.dead ? [] : found.sort((a, b) => b.n - a.n || (a.code + a.turn).localeCompare(b.code + b.turn));
  }
  /** Sits down in the first of these that has room. Returns 'in', 'full' or 'blocked'. */
  async #pick(found, slot = null) { let r = found.length ? 'full' : 'blocked'; for (const f of found) { if (r !== 'in' && f.n < LOBBY && !f.wire.over) r = await this.#join(f, slot); if (this.wires.get('host') !== f.wire) f.wire.end(); } return r; }
  async #desk() { if (this.desk?.open) return this.desk; if (this.role === 'host') return null; this.desk?.leave(); const d = this.desk = new Desk('pwar-' + random(16)), r = await d.sit(); if (r === 'barred') this.why = r; return r === 'open' ? d : null; }

  // ---- hosting and joining --------------------------------------------------------------------
  async #host(code, turn, slot = 0) {
    const d = new Desk(address(code, turn)), r = await d.sit(); if (r !== 'open' || this.dead) { d.leave(); return this.dead ? 'gone' : r; } this.#drop(); this.desk?.leave(); this.desk = d; d.keep = true; d.onCall = (c) => this.#answer(c); this.role = 'host'; this.slot = slot; this.code = code; this.turn = turn; this.on.role(); return 'in';
  }
  async #join({ code, turn, wire: w }, slot) {
    const desk = this.desk, r = await new Promise((done) => { w.onEnd = () => done('blocked'); w.onSay = (m) => { if (m.t === 'no') done('full'); else if (m.t === 'hi' && Number.isInteger(m.slot) && m.slot >= 0 && m.slot < LOBBY) { this.hello = m; done('in'); } }; w.say({ t: 'in', slot }); setTimeout(done, 6000, 'blocked'); }); w.onEnd = null; if (r !== 'in' || this.dead || w.over) return r === 'in' ? 'blocked' : r;
    this.#drop(); this.wires.set('host', w); this.role = 'guest'; this.slot = this.hello.slot; this.code = code; this.turn = turn; this.people = this.hello.n || 2; this.boss = this.hello.host; setTimeout(() => { if (desk === this.desk && this.role === 'guest') desk.hush(); }, 4000);
    w.onSay = (m) => { if (m.t === 'n') this.people = m.n; else if (m.t === 'bye') w.end(); else this.on.message(0, m); }; w.onThrow = (b) => this.on.bytes(0, b); w.onEnd = () => { if (this.wires.get('host') === w) { this.wires.delete('host'); this.#lost(); } }; this.on.role(); return 'in';
  }
  /** Somebody calls. They hear how full it is, and get a place if they ask for one. */
  #answer(conn) {
    if (this.role !== 'host' || conn.metadata?.v !== VERSION || conn.serialization !== 'raw' || this.waiting.size > 24) { conn.close(); return; } const w = new Wire(conn); this.waiting.add(w); w.onEnd = () => this.waiting.delete(w); setTimeout(() => { if (this.waiting.has(w)) w.end(); }, 15000);
    w.onOpen = () => w.say({ t: 'lobby', n: this.size, ...this.on.card() }); w.onSay = (m) => { if (m.t === 'in') this.#seat(w, m); };
  }
  #seat(w, m) {
    if (this.role !== 'host' || !this.waiting.delete(w)) return; if (this.wires.size >= LOBBY - 1) { w.say({ t: 'no' }); setTimeout(() => w.end(), 1000); return; }
    const taken = new Set([this.slot, ...this.wires.keys()]); let slot = Number.isInteger(m.slot) && m.slot >= 0 && m.slot < LOBBY && !taken.has(m.slot) ? m.slot : 0; while (taken.has(slot)) slot++;
    this.wires.set(slot, w); w.onSay = (q) => { if (this.#polite(w)) this.on.message(slot, q); }; w.onThrow = (b) => this.on.bytes(slot, b); w.onEnd = () => { if (this.wires.get(slot) !== w) return; this.wires.delete(slot); this.on.left(slot); this.all({ t: 'n', n: this.size }); };
    w.say({ t: 'hi', slot, host: this.slot, n: this.size }); this.on.joined(slot); this.all({ t: 'n', n: this.size });
  }
  /** Nobody gets to flood the host. */
  #polite(w) { const now = Date.now(); w.ration = Math.min(300, (w.ration ?? 300) + (now - (w.counted || now)) * 0.09); w.counted = now; return w.ration < 1 ? false : (w.ration--, true); }

  // ---- when things go wrong -------------------------------------------------------------------------
  /** Lost the host. Is it us, or is it gone? Then the first in line takes its place and the rest follow. */
  async #lost() {
    if (this.dead || this.moving) return; this.moving = true; this.on.lost(); const { code, turn, slot } = this, line = this.on.others().filter((s) => s !== this.boss && s !== slot).concat(slot).sort((a, b) => a - b).indexOf(slot); let r = 'lost', skip = 1;
    let taken = 0;            // how often the next address turned out to have somebody at it: most likely the new host, so give it time to pick up
    for (let i = 0; i < 9 && r !== 'in' && !this.dead; i++) {
      if (i || line) await wait(i ? 700 : 500); r = await this.#pick(await this.#call([code], taken ? 5000 : i ? 1800 : 1500) || [], slot);
      if (r !== 'in' && !this.dead && i >= line) { r = await this.#host(code, turn + skip, slot); if (r === 'taken' && ++taken > 2) { taken = 0; skip = skip % (ADDRESSES - 1) + 1; } }
    }
    this.moving = false; this.recheck = this.role === 'host' ? Date.now() + 6000 : 0; if (r !== 'in' && !this.dead) { this.role = null; this.on.gone(); }
  }
  /** Call often. Notices sleepers, and brings back together lobbies that came apart. */
  tick() {
    const now = Date.now(), gap = now - (this.ticked || now); this.ticked = now; if (this.dead || this.moving || this.working || !this.role) return;
    if (gap > 5000) { for (const w of this.wires.values()) w.heard = now; if (this.role === 'host') this.#regroup(true); return; }          // this machine was asleep
    for (const w of [...this.wires.values()]) if (now - w.heard > (this.role === 'host' ? 10000 : 5000)) w.end();
    if (this.role === 'host' && !this.wires.size && this.recheck && now > this.recheck) { this.recheck = 0; this.#regroup(false); return; }          // did two of us take over at once?
    if (this.role === 'host' && !this.wires.size && now - (this.looked || 0) > 20000 && this.on.resting()) { this.looked = now; this.#regroup(false); }
  }
  async #regroup(woke) {
    if (this.moving) return; this.moving = true; try {
      const mine = this.code + this.turn % ADDRESSES, n = this.size, codes = this.open && !woke ? alike(this.code) : [this.code], found = await this.#call(codes, 2000) || [], old = this.desk;
      const better = found.filter((f) => (woke || !this.wires.size) && (f.n > (woke ? 0 : n) || f.n === n && f.code + f.turn < mine)); for (const f of found) if (!better.includes(f)) f.wire.end(); if (await this.#pick(better) === 'in') setTimeout(() => old.hush(), 4000);
    } finally { this.moving = false; }
  }
  #drop() { const all = [...this.wires.values(), ...this.waiting]; this.wires.clear(); this.waiting.clear(); for (const w of all) { w.onEnd = null; w.end(); } }
  leave() { this.dead = true; if (this.role === 'host') this.all({ t: 'bye' }); const d = this.desk; this.role = null; setTimeout(() => { this.#drop(); d?.leave(); }, 60); }

  // ---- talking ----------------------------------------------------------------------------------------
  send(slot, m) { (this.role === 'host' ? this.wires.get(slot) : this.wires.get('host'))?.say(m); }
  all(m, but) { const s = JSON.stringify(m); for (const [k, w] of this.wires) if (k !== but) w.say(s); }
  quick(b) { for (const w of this.wires.values()) w.throw(b); }
}
