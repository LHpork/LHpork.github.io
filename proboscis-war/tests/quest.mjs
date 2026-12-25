// A player with an emulated Quest 3, for the tests: takes hold of the controllers, points, pulls triggers and touches buttons.
import { setup, ok } from './util.mjs';
export { ok };
export async function wear(port) {
  const { open, done } = await setup(port), p = await open({ xr: true, size: { width: 900, height: 450 } }), S = process.env.SHOTS || 'tests/shots', shot = async (n) => { await p.evaluate(() => draw(true)); await p.screenshot({ path: `${S}/vr_${n}.png` }); await p.evaluate(() => draw(false)); }, t0 = Date.now(), say = (m) => console.log('--', m, ((Date.now() - t0) / 1000).toFixed(1) + ' s');
  await p.evaluate(() => { const R = pwar.renderer, real = R.render; window.draw = (on) => { R.render = on ? real : () => {}; return frames(on ? 4 : 1); }; });
  ok(await p.locator('#vr').isVisible(), 'Enter VR is offered'); await p.click('#vr'); ok(await p.waitForFunction(() => pwar.inXR && pwar.menu.page === 'home', null, { timeout: 20000 }).then(() => true, () => false), 'in VR, at the menu'); await p.evaluate(() => frames(6));
  await p.evaluate(() => {
    const K = window.K = pwar, q = quest, V = K.camera.position.constructor, Q = K.camera.quaternion.constructor, C = window.C = [q.controllers.left, q.controllers.right], Y = new V(0, 1, 0); K.settings.vignette = 0; window.V = V;
    window.toLocal = (w) => w.clone().sub(K.player.loco.rig).applyAxisAngle(Y, -K.player.loco.yaw); window.btn = (t) => K.menu.main.list.find((b) => (b.text || '').startsWith(t)); const spot = (b, dx = 0) => K.menu.main.group.localToWorld(new V(b.x + dx, b.y, 0.01));
    window.hand = (i, x, y, z) => C[i].position.set(x, y, z); window.point = (i, dir) => { const r = new Q().setFromUnitVectors(new V(0, 0, -1), dir.clone().normalize()); C[i].quaternion.set(r.x, r.y, r.z, r.w); }; window.press = (i, b, on) => C[i].updateButtonValue(b, on ? 1 : 0); window.tap = async (i, b) => { press(i, b, 1); await frames(3); press(i, b, 0); await frames(3); };
    window.pull = async (t) => { const b = btn(t); if (!b) throw new Error('no button ' + t + ' on ' + K.menu.page + ': ' + K.menu.main.list.map((x) => x.text).join()); for (let i = 0; i < 2; i++) { point(1, toLocal(spot(b)).sub(new V(C[1].position.x, C[1].position.y, C[1].position.z))); await frames(3); } const over = btn(t).over; await tap(1, 'trigger'); return over; };
    window.poke = async (t) => { const b = btn(t), c = C[1]; c.quaternion.set(0, 0, 0, 1); const w = toLocal(spot(b)); for (const z of [0.34, 0.26, 0.2, 0.16, 0.12, 0.08, 0.05, 0.3]) { hand(1, w.x, w.y, w.z + z); await frames(3); } };
  });
  const battle = () => p.waitForFunction(() => pwar.state === 'battle' && pwar.game.me?.alive, null, { timeout: 40000 }).then(() => true, () => false);
  return { p, shot, say, battle, done: async () => { ok(!p.errors.length, 'no console errors', p.errors.join('\n').slice(0, 1500)); say('end'); await done(); } };
}
