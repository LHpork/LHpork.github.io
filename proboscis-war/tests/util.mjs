// Runs the real game page in real browsers, without a screen. `npm i` brings what is needed (playwright, peer, iwer).
import { createRequire } from 'node:module'; import { spawn } from 'node:child_process'; import fs from 'node:fs';
const { chromium } = createRequire(import.meta.url)('playwright'), SHOTS = process.env.SHOTS || 'tests/shots'; fs.mkdirSync(SHOTS, { recursive: true });
let bad = 0; export const ok = (c, m, extra = '') => { console.log(c ? 'ok  ' : 'FAIL', m, extra); if (!c) bad++; return c; };
export async function setup(port, more = []) {
  const srv = spawn('node', ['server.mjs'], { env: { ...process.env, PORT: port }, stdio: 'ignore' }); await new Promise((r) => setTimeout(r, 600));
  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--disable-features=WebRtcHideLocalIpsWithMdns', ...more] });
  /** xr: with an emulated Quest 3. settings: what the player chose before. meet: a meeting service of our own. */
  const open = async ({ xr = false, size = { width: 640, height: 400 }, settings = {}, meet, path = '', ...ctx } = {}) => {
    const c = await browser.newContext({ viewport: size, ...ctx }), p = await c.newPage(); p.errors = [];
    p.on('console', (m) => { if (m.type() === 'error' || m.type() === 'warning' && !/ReadPixels|GPU stall/.test(m.text())) p.errors.push(m.text().slice(0, 500)); }); p.on('pageerror', (e) => p.errors.push(e.stack?.slice(0, 700)));
    await p.addInitScript((s) => { if (!localStorage.getItem('pwar-you')) localStorage.setItem('pwar-you', JSON.stringify(s)); }, { mic: 0, level: 0, name: 'Tester', ...settings }); if (meet) await p.addInitScript((m) => { globalThis.PWAR_MEET = m; }, meet);
    if (xr) { await p.addInitScript({ path: 'node_modules/iwer/build/iwer.min.js' }); await p.addInitScript(() => { const X = IWER, d = new X.XRDevice(X.metaQuest3); d.installRuntime({ forceInstall: true }); d.stereoEnabled = true; window.quest = d; d.position.set(0, 1.6, 0); d.controllers.left.position.set(-0.25, 1.1, -0.35); d.controllers.right.position.set(0.25, 1.1, -0.35); }); }
    await p.addInitScript(() => { window.frames = (n = 1) => new Promise((r) => { const f = () => (n-- <= 0 ? r() : requestAnimationFrame(f)); f(); }); window.until = async (f, ms = 15000) => { const t = performance.now(); while (!f()) { if (performance.now() - t > ms) return false; await new Promise((r) => setTimeout(r, 30)); } return true; }; });
    await p.goto(`http://localhost:${port}/${path}`); await p.waitForFunction(() => window.pwar, null, { timeout: 90000 }); return p;
  };
  return { open, done: async () => { await browser.close(); srv.kill(); console.log(bad ? `${bad} FAILED` : 'all good'); process.exit(bad ? 1 : 0); } };
}
/** Several players on this computer, with their own copy of the meeting service. Pictures are only drawn while one is taken, so that many browsers fit. */
export async function lobby(port, count, { more, ...ctx } = {}) {
  const { PeerServer } = await import('peer'), meet = { host: '127.0.0.1', port: port + 1000, path: '/', secure: false }; await new Promise((r) => PeerServer({ port: port + 1000, host: '127.0.0.1', path: '/' }, r)); const { open, done } = await setup(port, more); let n = 0;
  const seat = async () => { const p = await open({ meet, ...ctx, settings: { name: 'Player ' + ++n, ...ctx.settings } }); await p.evaluate(() => { const R = pwar.renderer, real = R.render; R.render = () => {}; window.draw = (on) => { R.render = on ? real : () => {}; return new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(() => requestAnimationFrame(r)))); }; }); return p; };
  return { pages: await Promise.all(Array.from({ length: count }, seat)), seat, done, playing: (p) => p.waitForFunction(() => pwar.state === 'battle' && pwar.game.phase === 'battle' && pwar.game.me, null, { timeout: 40000 }),
    sees: (p, k) => p.waitForFunction((n) => pwar.game.battle && [...pwar.game.battle.soldiers.values()].filter((s) => s.human).length === n, k, { timeout: 25000 }).then(() => true, () => false), shot: async (p, name) => { await p.evaluate(() => draw(true)); await p.screenshot({ path: `${SHOTS}/${name}.png` }); await p.evaluate(() => draw(false)); },
    clean: (all) => { for (const p of all) { const l = p.errors.filter((e) => !/WebSocket|ERR_CONNECTION|WebRTC/.test(e)); ok(!l.length, 'no console errors', l.join('\n').slice(0, 1500)); } } };
}
