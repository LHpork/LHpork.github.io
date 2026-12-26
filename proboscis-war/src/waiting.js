// The room between two battles: dark, with a picture of where you are going and a bar that says how far you have come. The headset
// may stop for a moment while a map is being made; in here nobody notices.
import * as THREE from 'three';
import { words, HOT, INK, DIM } from './ui.js';
import { GAME } from './config.js';
import { logo } from './menu.js';
import { scene } from './gallery.js';
import { STENCIL } from './textures.js';

const W = 1024, H = 720, tips = ['Two hands on a long gun make it kick less.', 'The scoreboard of the war never goes back to zero.', 'A truck can bring half a team to the front, and they can start from it.', 'Anti-tank mines wait for wheels and tracks.', 'A Javelin turns after anything with an engine.', 'Hang your gun on your hip and climb with both hands.', 'A flashlight helps you see. It also helps others see you.', 'Wade, then pull the water back with both hands.', 'Your base mends vehicles that park in it.', 'You can climb towers, trees, nets and trench ladders.', 'Take supplies from a crate and you hit harder for twenty seconds.', 'Every battle ends. The war does not.'];
export class Waiting {
  constructor(renderer) {
    this.renderer = renderer; this.t = 0; this.part = 0; this.shown = 0; this.title = GAME; this.line = 'Loading'; this.map = null; this.tip = ''; const c = document.createElement('canvas'); c.width = W; c.height = H; this.g = c.getContext('2d'); this.tex = new THREE.CanvasTexture(c); this.tex.colorSpace = THREE.SRGBColorSpace; this.tex.generateMipmaps = false; this.tex.minFilter = THREE.LinearFilter;
    this.scene = new THREE.Scene(); this.scene.background = new THREE.Color('#0b0d07'); this.sign = new THREE.Mesh(new THREE.PlaneGeometry(1.6, 1.6 * H / W), new THREE.MeshBasicMaterial({ map: this.tex, transparent: true, toneMapped: false })); this.scene.add(this.sign); this.camera = new THREE.PerspectiveCamera(60, 1, 0.05, 20); this.fresh = true;
  }
  /** Where to: a map and a mode, or nothing for the start of the game. */
  open(line, map = null, title = GAME) { this.line = line; this.map = map; this.title = title; this.part = this.shown = 0; this.tip = tips[Math.floor(Math.random() * tips.length)]; this.fresh = true; this.#draw(); }
  #draw() {
    const g = this.g, left = 62, big = (s, x, y, px, ink) => { g.font = STENCIL(px); g.textAlign = 'left'; g.fillStyle = ink; g.fillText(s.toUpperCase(), x, y); }; g.clearRect(0, 0, W, H); g.textBaseline = 'middle';
    if (this.map) { scene(g, this.map.id, 0, 0, W, 520, { y: 0.55 }); const f = g.createLinearGradient(0, 120, 0, 520); f.addColorStop(0, 'rgba(11,13,7,0)'); f.addColorStop(1, 'rgba(11,13,7,1)'); g.fillStyle = f; g.fillRect(0, 100, W, 422); for (const [x0, x1] of [[0, 90], [W, W - 90]]) { const e = g.createLinearGradient(x0, 0, x1, 0); e.addColorStop(0, 'rgba(11,13,7,1)'); e.addColorStop(1, 'rgba(11,13,7,0)'); g.fillStyle = e; g.fillRect(Math.min(x0, x1), 0, 90, 522); } big(this.title, left, 415, 122, INK); words(g, this.line, left, 502, 46, HOT, 'left', 0); } else { logo(g, left, 180, W - left * 2, 'THE WAR THAT NEVER ENDS'); words(g, this.line, left, 502, 40, INK, 'left', 0); }
    const y = 560, w = W - left * 2, k = Math.min(1, this.shown); g.fillStyle = '#23271b'; g.fillRect(left, y, w, 10); g.fillStyle = HOT; g.fillRect(left, y, w * k, 10); g.fillStyle = INK; g.fillRect(left + w * k - 3, y - 7, 6, 24); words(g, this.tip, left, 624, 34, DIM, 'left', 0); this.tex.needsUpdate = true;
  }
  /** Once a frame, instead of the world. pose: where the head is, or null on a screen. */
  frame(dt, pose) {
    this.t += dt; this.shown += (this.part - this.shown) * Math.min(1, dt * 5); if (pose) { if (this.fresh) { this.fresh = false; const f = new THREE.Vector3(0, 0, -1).applyQuaternion(pose.quat).setY(0).normalize(); this.sign.position.copy(pose.head).addScaledVector(f, 1.8); this.sign.rotation.y = Math.atan2(-f.x, -f.z); } } else { this.camera.aspect = innerWidth / innerHeight; const d = Math.max(1.12, 1.6 / Math.max(0.3, this.camera.aspect) * 0.95); this.camera.updateProjectionMatrix(); this.sign.position.set(0, 0, -d); this.sign.rotation.y = 0; } this.#draw(); this.renderer.render(this.scene, this.camera);
  }
}
