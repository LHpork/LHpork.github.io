// The scoreboard of the whole war. There is no server that keeps it: every device has a copy, and whenever two players meet they compare.
// Each device only ever adds to its own line, and lines are merged by taking the bigger numbers, so nothing is counted twice and nothing is
// lost, however the news travels. It is a tally among friends: it spreads as people play together, and it trusts them.
const KEY = 'pwar-war', LINES = 400;
const id = () => Array.from(crypto.getRandomValues(new Uint8Array(6)), (b) => (b % 36).toString(36)).join('');
const num = (x) => Number.isFinite(x) && x >= 0 && x < 1e7 ? Math.floor(x) : 0;
export class Warboard {
  constructor(store = globalThis.localStorage) { this.store = store; let o = {}; try { o = JSON.parse(store?.getItem(KEY) || '{}') || {}; } catch { /* starts afresh */ } this.me = typeof o.me === 'string' && /^[a-z0-9]{6}$/.test(o.me) ? o.me : id(); this.lines = new Map(); this.merge(o.lines); this.last = Array.isArray(o.last) ? o.last.slice(0, 6) : []; this.changed = () => {}; }
  /** lines: [[id, red battles won, blue battles won, draws, day], ...]. Says whether anything was new. */
  merge(lines) { let news = false; if (!Array.isArray(lines)) return false; for (const l of lines.slice(0, LINES)) { if (!Array.isArray(l) || typeof l[0] !== 'string' || !/^[a-z0-9]{6}$/.test(l[0])) continue; const n = [num(l[1]), num(l[2]), num(l[3]), num(l[4])], old = this.lines.get(l[0]); if (!old) { this.lines.set(l[0], n); news = true; } else for (let i = 0; i < 4; i++) if (n[i] > old[i]) { old[i] = n[i]; news = true; } } if (this.lines.size > LINES) for (const k of [...this.lines].sort((a, b) => a[1][3] - b[1][3]).slice(0, this.lines.size - LINES).map((q) => q[0])) if (k !== this.me) this.lines.delete(k); return news; }
  /** The host of a battle that is over writes it down: once, for everybody. winner: 0, 1, or 2 for a draw. */
  add(winner, worth = 1, what = '') { const l = this.lines.get(this.me) || [0, 0, 0, 0]; l[winner] += worth; l[3] = Math.floor(Date.now() / 864e5); this.lines.set(this.me, l); this.note(winner, what); }
  /** The last few battles this device has seen. */
  note(winner, what) { this.last.unshift([winner, what]); this.last.length = Math.min(6, this.last.length); this.save(); }
  save() { try { this.store?.setItem(KEY, JSON.stringify({ me: this.me, lines: this.pack(), last: this.last })); } catch { /* a private window */ } this.changed(); }
  pack() { return [...this.lines].sort((a, b) => b[1][3] - a[1][3]).slice(0, LINES).map(([k, n]) => [k, ...n]); }
  get total() { const t = [0, 0, 0]; for (const n of this.lines.values()) for (const i of [0, 1, 2]) t[i] += n[i]; return t; }
}
