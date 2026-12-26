import * as THREE from 'three';
import { loadSurfaces, betterFog, AIR } from './surfaces.js';
import { loadApe } from './ape.js';
import { Sky } from './sky.js';
import { Audio } from './audio.js';
import { XRInput, FlatInput } from './input.js';
import { Player } from './player.js';
import { Hud } from './hud.js';
import { Menu } from './menu.js';
import { Game } from './game.js';
import { Net, LETTERS } from './net.js';
import { Warboard } from './warboard.js';
import { Waiting } from './waiting.js';
import { Parade, SEAT } from './parade.js';
import { Lamps } from './lamps.js';
import { settings, set, onSetting, save } from './settings.js';
import { orders, firstBattle } from './war.js';
import { mapOf } from './maps.js';
import { MODES } from './modes.js';
import { spec } from './arsenal.js';
import { clamp } from './rng.js';

const $ = (id) => document.getElementById(id), note = $('note'), APP = new URLSearchParams(location.search).get('app'), UP = new THREE.Vector3(0, 1, 0), V = () => new THREE.Vector3();
const AUTO = (() => { const u = navigator.userAgent; return /Quest 3|Quest 4/.test(u) ? 1 : /Quest|Pico|OculusBrowser|Android|iPhone|iPad/.test(u) ? 0 : 2; })(), levelNow = () => settings.level < 0 ? AUTO : settings.level;
const DUSK = 0.8;         // the hour of the day in the yard behind the menu
const paint = () => new Promise((r) => setTimeout(r, 16)), stageText = async (t) => { $('stage').textContent = t; await paint(); };

async function boot() {
  const canvas = $('view'); betterFog(); const level = levelNow(), renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' }); renderer.toneMapping = THREE.ACESFilmicToneMapping; renderer.toneMappingExposure = 1.1; renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFShadowMap; renderer.xr.enabled = true; renderer.xr.setReferenceSpaceType('local-floor');
  const scene = new THREE.Scene(), camera = new THREE.PerspectiveCamera(72, 1, 0.05, 1200), room = new Waiting(renderer), xrIn = new XRInput(), flatIn = new FlatInput(canvas), audio = new Audio(); let input = flatIn, session = null, state = 'boot', loading = room, busy = false, over = false, t = 0, last = performance.now();
  const sharp = () => renderer.xr.setFramebufferScaleFactor([0.75, 0.9, 1.1][levelNow()]);
  // Started from an icon: VR is already beginning (see index.html), and the jungle grows while the player waits in the dark
  let made = false; const early = window.early?.then(async (s) => { if (!s) return null; s.addEventListener('end', () => { over = true; }); sharp(); await renderer.xr.setSession(s); if (!made) renderer.setAnimationLoop((now, xf) => { const v = xf?.getViewerPose(renderer.xr.getReferenceSpace())?.transform; room.frame(Math.min(0.1, (now - last) / 1000), v && { head: V().copy(v.position), quat: new THREE.Quaternion().copy(v.orientation) }); last = now; }); return s; }).catch(() => null);
  await stageText('Handing out helmets'); try { const f = new FontFace('Lilita One', 'url(assets/lilita-one.woff2)'); document.fonts.add(await f.load()); } catch { /* falls back to a system font */ }
  room.open('Handing out helmets'); await Promise.all([loadSurfaces('assets/'), loadApe('assets/')]); room.part = 0.3; await stageText('Growing the jungle');

  const sky = new Sky(scene, level, (delay, loud) => audio.thunder(delay, loud), (dir, loud, delay) => audio.farGuns(dir, loud, delay)), lamps = new Lamps(scene, level), hud = new Hud(scene), player = new Player({ scene, audio }), war = new Warboard(), stage = { renderer, scene, audio, hud, sky, lamps, player, war, level }, game = new Game(stage), net = new Net(game, audio); let parade = null; scene.add(camera);
  player.rig.add(camera); const view = { eye: V(), quat: new THREE.Quaternion(), dir: V(), up: V(), flat: true, camera };

  // ---- the menu, and what its buttons do -------------------------------------------------------------------------------
  const app = {
    war, letters: LETTERS, want: 'base', held: 0, flat: () => !session, level: levelNow, battle: () => game.battle, dead: () => state === 'battle' && !game.me?.alive, rest: () => game.rest,
    lobbies: () => net.lobbies(), looking: () => net.looking, look: () => net.look(), waiting: () => net.status, cancel: () => { net.leave(); menu.go('home'); }, lobbyText: () => net.on ? net.text() : '', crowd: () => net.crowd(), mute: (id, yes) => net.mute(id, yes),
    play: () => online('match', 'war'), naval: () => online('match', 'navy'), enter: (code) => online('enter', code), create: (o) => online('create', { ...o }), training: (o) => battle(orders(o.map, o.mode, { bots: true, fixed: true })),
    geared: () => { save(); if (game.battle) game.ask('gear', [game.card()]); else if (net.on) net.card(game.card()); }, dressed: () => { save(); player.wear(); app.geared(); }, mayMove: () => !!game.battle?.mayMove(game.slot), move: () => { game.ask('move'); app.resume(); }, respawn: () => { game.ask('out'); app.resume(); }, leave: () => leave(), resume: () => menu.hide(),
    deploy: () => { game.ask('deploy', [app.want]); }, recentre: () => { if (state === 'menu') seat(); else placePause(); }, heard: () => net.on ? net.heard : !!settings.mic && !net.silent(), silent: () => net.silent(), mic: async () => { await net.mic(!(net.heard || settings.mic && !net.silent()), set); menu.refresh(); },
    paged: (page, context) => { if (parade && context === 'main') { parade.dress(page === 'cosmetics' || page === 'armoury' ? starAt() : null, parade.yaw + Math.PI - 0.5); parade.display(page === 'vehicles' ? menu.car : null, page === 'vehicles' ? carAt() : null); } if (page) { document.exitPointerLock?.(); if (page === 'lobbies') net.look(); } touch(); flatIn.wheel = 0; },
  };
  const menu = new Menu(scene, app, audio); net.changed = () => { if (['lobbies', 'players', 'pause', 'wait'].includes(menu.page)) menu.refresh(); }; war.changed = () => { if (menu.page === 'home' || menu.page === 'break') menu.refresh(); };
  /** Where you stand in the red army's yard, and what stands around you there. */
  const seatAt = () => { const p = game.field.spot(0, SEAT); p.y += 1.62; return p; }, forward = (d, s = 0, h = 0) => { const y = parade.yaw; return seatAt().add(V().set(Math.sin(y) * d - Math.cos(y) * s, h, Math.cos(y) * d + Math.sin(y) * s)); };
  const starAt = () => { const p = forward(session ? 1.85 : 2.5, session ? -1.0 : -1.3); p.y -= 1.52; return p; }, carAt = () => { const p = forward(9, -5.2); p.y = game.field.terrain.heightAt(p.x, p.z); return p; };
  function seat() { flatIn.yaw = flatIn.pitch = 0; if (input === flatIn) flatIn.state.headQuat.identity(); player.input = input.state; player.put(seatAt(), parade.yaw); const a = camera.aspect, d = session ? 1.3 : Math.max(1.62, 2.1 / a); menu.eye = seatAt(); menu.place(forward(d, session || a < 1.25 ? 0 : -0.0, session ? -0.12 : -0.14), parade.yaw + Math.PI, session ? 0.88 : 1); }
  function placePause() { const L = player.loco, q = view.quat, f = V().set(0, 0, -1).applyQuaternion(q).setY(0); if (f.lengthSq() < 0.05) f.set(0, 0, 1); f.normalize(); const yaw = Math.atan2(-f.x, -f.z), d = session ? 0.82 : 0.9, tall = 2 * d * Math.tan((innerWidth < innerHeight ? 86 : 72) * Math.PI / 360), size = session ? 0.62 : Math.min(0.8 * tall, tall * camera.aspect / 2.55); menu.eye = L.head.clone(); menu.place(L.head.clone().addScaledVector(f, d).add(V().set(session ? -f.z * 0 : -f.x * 0, session ? -0.1 : 0, 0)).addScaledVector(V().set(-f.z, 0, f.x), session ? 0 : -0.35 * size), yaw, size); if (!session) { flatIn.pitch *= 1; } }
  const open = (page) => { placePause(); menu.show(page, 'pause'); };

  // ---- from the menu into a battle, and back ------------------------------------------------------------------------------
  game.waiting = async (o, work) => { const m = mapOf(o.map); room.open(o.mode ? MODES[o.mode].name : 'Back to base', m, m.name); loading = room; await paint(); await paint(); try { return await work(); } finally { loading = null; last = performance.now(); } }; game.progress = (k) => { room.part = k; };
  game.onPhase = (p) => { if (p === 'battle') { state = 'battle'; menu.hide(); app.want = 'base'; app.held = 0; } else if (p === 'break') open('break'); else if (p === 'load') menu.hide(); touch(); };
  const once = async (f) => { if (busy) return; busy = true; try { await f(); } catch (e) { console.error(e); menu.problem = 'Something went wrong: ' + e.message; await home(); } finally { busy = false; } };
  const clear = () => { parade?.dispose(); parade = null; sky.hour = sky.force = null; };
  const battle = (o) => once(async () => { audio.start(); await hud.fade(1); clear(); await game.travel(o); });
  async function online(kind, arg) {
    if (busy) return; audio.start(); menu.show('wait'); const ok = await net.go(kind, arg, game.card()); if (!ok) { if (state !== 'menu') return; if (kind === 'match' && menu.page === 'wait') { const f = firstBattle(arg === 'navy'); await battle(orders(f.map, f.mode, { bots: true, fixed: true })); hud.toast('No connection to other players. Training until there is one', { t: 8, ink: '#ffb08a' }); return; } if (menu.page === 'wait') { menu.show(kind === 'enter' ? 'code' : 'home'); menu.problem = net.problem; menu.refresh(); } return; }
    if (state !== 'menu') { net.leave(); return; } await once(async () => { await hud.fade(1); clear(); game.link = net; game.slot = net.slot; if (!await game.travel(net.orders)) { menu.problem = net.problem || 'The battle could not be joined'; await home(); } });
  }
  async function home(page = 'home') { net.leave(); game.link = null; game.slot = 0; game.run = null; game.leave(); await hud.fade(1); if (game.field?.map.id !== 'jungle') await game.waiting({ map: 'jungle' }, () => game.load('jungle', game.progress)); sky.set(game.field.map); sky.hour = DUSK; sky.force = 'rain'; parade ??= new Parade(stage, game.field); player.visit(game.field.world); state = 'menu'; audio.setMode('menu', 'jungle'); seat(); menu.context = 'main'; menu.show(page, 'main'); touch(); hud.fade(0); }
  const leave = () => once(() => home());
  net.lost = async (why) => { if (state === 'menu' && !busy) return; await home(); menu.problem = why; menu.refresh(); }; net.inVR = () => !!session; net.said = (t) => { if (menu.page === 'lobbies') menu.problem = t; };

  // ---- entering VR -----------------------------------------------------------------------------------------------------------
  const vr = $('vr');
  function adopt(s) {
    s.addEventListener('end', () => { session = null; input = flatIn; camera.position.set(0, 0, 0); camera.quaternion.identity(); $('ui').hidden = false; if (state === 'menu') seat(); else if (state === 'battle' && !menu.page) open(game.me?.alive ? 'pause' : 'dead'); setTimeout(resize, 0); touch(); }); s.addEventListener('visibilitychange', () => { if (s.visibilityState !== 'visible' && state === 'battle' && !menu.page && game.me?.alive) open('pause'); audio.still(s.visibilityState === 'hidden'); net.still?.(s.visibilityState === 'hidden'); }); s.addEventListener('select', () => audio.start()); xrIn.bind(s);
    if (s.supportedFrameRates?.length) { const want = [72, 72, 90][levelNow()], r = [...s.supportedFrameRates].filter((x) => x <= want).pop(); if (r) s.updateTargetFrameRate(r).catch(() => {}); } renderer.xr.setFoveation([1, 1, 0.5][levelNow()]); session = s; input = xrIn; xrIn.fresh = true; $('ui').hidden = true; view.flat = false; room.fresh = true;
  }
  async function enterVR() { audio.start(); try { sharp(); const s = await navigator.xr.requestSession('immersive-vr', { requiredFeatures: ['local-floor'], optionalFeatures: APP === null ? ['hand-tracking'] : [] }); await renderer.xr.setSession(s); adopt(s); } catch (e) { note.textContent = APP !== null ? 'Press Enter VR to play' : 'VR could not start: ' + e.message; } }
  vr.onclick = enterVR; const check = async () => { let ok = false; try { ok = await navigator.xr?.isSessionSupported('immersive-vr'); } catch { /* blocked by the page around us */ } vr.hidden = !ok; note.textContent = ok ? '' : 'Screen version. Open this page in your headset’s browser to play in VR.'; }; navigator.xr?.addEventListener?.('devicechange', check); await check();

  // ---- a screen instead of a headset --------------------------------------------------------------------------------------------
  const coarse = matchMedia('(pointer: coarse)').matches, playing = () => state === 'battle' && !!game.battle && !!game.me && !menu.page; function touch() { const on = !session && playing(); $('touch').hidden = !(on && coarse); $('top').hidden = state !== 'menu' && !(state === 'battle' && menu.page === 'pause' && !vr.hidden) || menu.page !== 'home' && state === 'menu'; }
  document.addEventListener('pointerlockchange', () => { if (!document.pointerLockElement && playing() && !session && game.me?.alive && performance.now() - (flatIn.locked || 0) > 300) open('pause'); flatIn.locked = document.pointerLockElement ? performance.now() : 0; });
  document.addEventListener('visibilitychange', () => { if (session) return; if (document.hidden && playing() && game.me?.alive) open('pause'); audio.still(document.hidden); }); addEventListener('pointerdown', () => audio.start()); addEventListener('keydown', () => audio.start());
  { const hold = (id, f) => { const b = $(id); b.onpointerdown = (e) => { e.preventDefault(); b.setPointerCapture(e.pointerId); f(true); }; b.onpointerup = b.onpointercancel = () => f(false); }; hold('tf', (v) => { flatIn.fire = v; }); hold('tj', (v) => { if (v) { flatIn.jump = 1; flatIn.keys.add('Space'); } else flatIn.keys.delete('Space'); }); hold('tu', (v) => { if (v) flatIn.taps.add('low0'); }); hold('tr', (v) => { if (v) flatIn.taps.add('high1'); }); hold('tm', (v) => { if (v) flatIn.taps.add('high0'); });
    const p = $('pad'), move = (e) => { const r = p.getBoundingClientRect(), x = clamp((e.clientX - r.left) / r.width * 2 - 1, -1, 1), y = clamp((e.clientY - r.top) / r.height * 2 - 1, -1, 1); flatIn.pad = [x, -y]; p.style.setProperty('--x', x); p.style.setProperty('--y', y); }; p.onpointerdown = (e) => { p.setPointerCapture(e.pointerId); move(e); }; p.onpointermove = (e) => { if (flatIn.pad) move(e); }; p.onpointerup = p.onpointercancel = () => { flatIn.pad = null; p.style.setProperty('--x', 0); p.style.setProperty('--y', 0); }; }
  const ratio = () => Math.min(devicePixelRatio, [1, 1.25, 2][levelNow()]); function resize() { const w = innerWidth, h = innerHeight; if (session || renderer.xr.isPresenting) return; renderer.setPixelRatio(ratio()); renderer.setSize(w, h, false); camera.aspect = w / h; camera.fov = w < h ? 86 : 72; camera.updateProjectionMatrix(); view.flat = true; if (state === 'menu') seat(); else if (menu.page) placePause(); } addEventListener('resize', resize);
  onSetting((k) => { if (k !== 'level') return; const l = stage.level = levelNow(); sky.setLevel(l); lamps.setLevel(l); game.show?.setLevel(l); if (!session) { renderer.setPixelRatio(ratio()); renderer.setSize(innerWidth, innerHeight, false); } });

  // ---- the picture in a telescopic sight ------------------------------------------------------------------------------------------
  const glass = new THREE.WebGLRenderTarget(320, 320, { samples: 0 }), far = new THREE.PerspectiveCamera(8, 1, 0.3, 900); let turn = 0; glass.texture.colorSpace = THREE.SRGBColorSpace;
  const cross = document.createElement('canvas'); cross.width = cross.height = 256; { const g = cross.getContext('2d'); g.strokeStyle = 'rgba(10,12,8,.85)'; g.lineWidth = 3; g.beginPath(); g.moveTo(128, 0); g.lineTo(128, 256); g.moveTo(0, 128); g.lineTo(256, 128); g.stroke(); g.fillStyle = '#ff4a2a'; g.beginPath(); g.arc(128, 128, 5, 0, 7); g.fill(); const r = g.createRadialGradient(128, 128, 90, 128, 128, 128); r.addColorStop(0, 'rgba(0,0,0,0)'); r.addColorStop(1, 'rgba(0,0,0,.95)'); g.fillStyle = r; g.fillRect(0, 0, 256, 256); } const lensOff = player.lens.material.color.clone(), lines = new THREE.Mesh(player.lens.geometry, new THREE.MeshBasicMaterial({ map: new THREE.CanvasTexture(cross), transparent: true, toneMapped: false, fog: false })); lines.position.z = 0.0015; lines.visible = false; player.lens.add(lines);
  function scope() {
    const on = playing() && player.battle && player.scoped, M = player.lens.material; lines.visible = on; if (!on) { if (M.map) { M.map = null; M.color.copy(lensOff); M.needsUpdate = true; } return; } if (!M.map) { M.map = glass.texture; M.color.set('#ffffff'); M.needsUpdate = true; } if (turn++ % (levelNow() ? 2 : 3)) return; const G = player.gun.group; far.fov = 26 / (spec(player.weapon).zoom || 2.5); far.updateProjectionMatrix(); far.position.copy(player.lens.getWorldPosition(V())).addScaledVector(V().set(0, 0, -1).applyQuaternion(G.quaternion), 0.75); far.quaternion.copy(G.quaternion); far.updateMatrixWorld(); const xr = renderer.xr.enabled, auto = renderer.shadowMap.autoUpdate; renderer.xr.enabled = false; renderer.shadowMap.autoUpdate = false; player.group.visible = hud.root.visible = hud.veil.visible = false; renderer.setRenderTarget(glass); renderer.render(scene, far); renderer.setRenderTarget(null); renderer.xr.enabled = xr; renderer.shadowMap.autoUpdate = auto; player.group.visible = true; hud.root.visible = true;
  }

  // ---- the frame ---------------------------------------------------------------------------------------------------------------------
  const ray = new THREE.Raycaster(), rq = new THREE.Quaternion();
  function frame(now, xf) {
    const dt = clamp((now - last) / 1000, 0.001, 0.1); last = now; t += dt; let s; if (session) { if (!xf) return; s = xrIn.read(xf, renderer.xr.getReferenceSpace()); if (!xrIn.tracked) return; if (xrIn.fresh && !loading) { xrIn.fresh = false; player.input = s; if (state === 'menu') seat(); else if (game.me && !game.me.seat) player.put(player.head.clone(), game.me.yaw); if (menu.page && state !== 'menu') { view.quat.copy(rq.setFromAxisAngle(UP, player.loco.yaw)).multiply(s.headQuat); placePause(); } } }
    else { const on = playing() && !loading, G = on && player.pose.gun.on ? spec(player.weapon) : null; s = flatIn.read(dt, { playing: on && !!game.me?.alive, gun: G ? G.fore ? 'two' : 'one' : null, grounded: player.loco?.grounded, speed: player.loco ? Math.hypot(player.loco.vel.x, player.loco.vel.z) : 0 }); if (s.taps.has('high0') === false && flatIn.keys.has('KeyM') && false) return; }
    if (loading || !game.field) { room.frame(dt, session ? { head: s.head, quat: s.headQuat } : null); net.update(dt); return; }
    // the button for the menu
    if (s.taps.has('high' + (1 - player.D)) && state === 'battle' && !busy) { if (!menu.page) open(game.me?.alive ? 'pause' : 'dead'); else if (game.rest) menu.show('break'); else if (game.me?.alive) menu.hide(); }
    if (state === 'battle') {
      const me = game.me, live = !menu.page && !busy; game.update(dt, t, input, s, view, live); if (!game.battle) return; if (me && !me.alive && game.phase === 'battle' && !game.battle.over) { if (me.died && !menu.page && me.dead < game.battle.mode.respawn - 0.9) open('dead'); if (me.dead <= 0) { app.held -= dt; if (app.held <= 0 && (!menu.page || menu.page === 'dead')) { app.held = 0.7; game.ask('deploy', [app.want]); } } } else if (me?.alive && menu.page === 'dead') menu.hide(); if (game.battle.over && menu.page && !game.rest) { if (menu.page === 'dead') menu.hide(); }
    } else player.rest(dt, input, s);
    if (!session) { camera.position.copy(s.head); camera.quaternion.copy(s.headQuat); const W = playing() && player.pose.gun.on ? spec(player.weapon) : null, alt = playing() && flatIn.alt && game.me?.alive, want = (innerWidth < innerHeight ? 86 : 72) / (alt ? W?.zoom || (game.me?.seat ? 1.8 : 1.3) : 1); if (Math.abs(camera.fov - want) > 0.05) { camera.fov += (want - camera.fov) * Math.min(1, dt * 14); camera.updateProjectionMatrix(); } const sc = alt && W?.zoom > 2; $('scope').hidden = !sc; if (player.battle) player.gun.group.visible &&= !sc; player.body.group.visible = !sc && !!game.me?.alive; $('dot').hidden = !playing() || sc || !game.me?.alive; if (settings.shake && playing() && game.show?.fx.shake > 0) { const k = game.show.fx.shake; camera.rotateZ(Math.sin(t * 61) * k * 0.02); camera.rotateX(Math.sin(t * 53) * k * 0.016); } }
    player.rig.updateMatrixWorld(true); view.eye.copy(player.head); view.quat.copy(player.headQuat); view.dir.set(0, 0, -1).applyQuaternion(view.quat); view.up.set(0, 1, 0).applyQuaternion(view.quat);
    if (menu.page) { if (state === 'battle') menu.follow(player.loco); let P; if (session) P = s.hands.map((h, i) => { if (!h.active) return null; rq.setFromAxisAngle(UP, player.loco.yaw).multiply(h.quat); return { origin: player.loco.toWorld(h.aim, V()), dir: V().set(0, 0, -1).applyQuaternion(rq), tip: player.body.tip(i, V()), down: h.trigger, beam: true, haptic: (k, ms) => xrIn.haptic(i, k, ms) }; }); else { const down = flatIn.press(); ray.setFromCamera(flatIn.spot, camera); P = [null, { origin: ray.ray.origin.clone(), dir: ray.ray.direction.clone(), down, drag: flatIn.down }]; } menu.update(dt, P); if (!session) canvas.style.cursor = menu.boards.some((b) => b.list.some((q) => q.over && !q.off)) ? 'pointer' : 'default'; } else if (!session) canvas.style.cursor = 'default';
    const clock = game.battle ? game.battle.clock : Date.now() / 1000 % 960000; AIR.uTime.value = t; sky.update(dt, clock, view.eye, game.show?.roof || 0); if (state === 'battle') game.draw(dt, t, view, (id) => net.talking(id)); else parade?.update(dt, t, view, audio, sky); game.field.update(view.eye, view.dir, sky); hud.update(dt, view, { battle: state === 'battle' ? game.battle : null, me: game.me, player: state === 'battle' ? player : null, busy: !!menu.page && menu.page !== 'dead' || state !== 'battle' }); net.update(dt, state === 'battle' ? player : null, view, !!session || s.talk); if (session) scope();
    const cam = renderer.xr.isPresenting ? renderer.xr.getCamera() : camera; AIR.uSunView.value.copy(AIR.uSunWorld.value).transformDirection(cam.matrixWorldInverse); renderer.render(scene, camera);
  }
  game.progress = (k) => { room.part = 0.3 + k * 0.65; $('stage').textContent = k < 0.4 ? 'Growing the jungle' : k < 0.8 ? 'Drawing the maps' : 'Fuelling the tanks'; }; const f = await game.load('jungle', game.progress); game.progress = (k) => { room.part = k; }; await stageText('Falling in'); loading = null; void f; await home(); resize(); renderer.compile(scene, camera); made = true; last = performance.now(); renderer.setAnimationLoop(frame);
  if (APP !== null && !vr.hidden) (early || Promise.resolve()).then((s) => s && !over ? adopt(s) : enterVR()); requestAnimationFrame(() => { $('load').classList.add('gone'); $('ui').hidden = !!session; });
  navigator.storage?.persist?.().catch(() => {}); if ('serviceWorker' in navigator && isSecureContext && !/localhost|127\.0\.0\.1/.test(location.hostname)) navigator.serviceWorker.register('sw.js').catch(() => {});
  // A window for tests and curious developers.
  window.pwar = { app, menu, game, player, net, war, hud, audio, sky, lamps, scene, camera, renderer, settings, set, flatIn, view, get parade() { return parade; }, get state() { return state; }, get inXR() { return !!session; }, get loading() { return !!loading; } };
}
boot().catch((e) => { console.error(e); $('stage').textContent = 'The game could not load: ' + e.message; });
