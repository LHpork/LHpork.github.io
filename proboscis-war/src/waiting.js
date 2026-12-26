// The room between two battles: dark, with a sign that says where you are going, and a tank that is on its way there too. The headset
// may stop for a moment while a map is being made; in here nobody notices.
import * as THREE from 'three';
import { words, HOT, INK, DIM } from './ui.js';
import { GAME } from './config.js';
import { drawMap } from './menu.js';

const W = 1024, H = 720, tips = ['Two hands on a long gun make it kick less.', 'The scoreboard of the war never goes back to zero.', 'A truck can bring half a team to the front, and they can start from it.', 'Anti-tank mines wait for wheels and tracks.', 'A Javelin turns after anything with an engine.', 'Hang your gun on your hip and climb with both hands.', 'A flashlight helps you see. It also helps others see you.', 'Wade, then pull the water back with both hands.', 'Your base mends vehicles that park in it.', 'You can climb towers, trees, nets and trench ladders.', 'Take supplies from a crate and you hit harder for twenty seconds.', 'Every battle ends. The war does not.'];
export class Waiting {
  constructor(renderer) {
    this.renderer = renderer; this.t = 0; this.part = 0; this.shown = 0; this.title = GAME; this.line = 'Loading'; this.map = null; this.tip = ''; const c = document.createElement('canvas'); c.width = W; c.height = H; this.g = c.getContext('2d'); this.tex = new THREE.CanvasTexture(c); this.tex.colorSpace = THREE.SRGBColorSpace; this.tex.generateMipmaps = false; this.tex.minFilter = THREE.LinearFilter;
    this.scene = new THREE.Scene(); this.scene.background = new THREE.Color('#0b0d07'); this.sign = new THREE.Mesh(new THREE.PlaneGeometry(1.6, 1.6 * H / W), new THREE.MeshBasicMaterial({ map: this.tex, transparent: true, toneMapped: false })); this.scene.add(this.sign); this.camera = new THREE.PerspectiveCamera(60, 1, 0.05, 20); this.fresh = true;
  }
  /** Where to: a map and a mode, or nothing for the start of the game. */
  open(line, map = null, title = GAME) { this.line = line; this.map = map; this.title = title; this.part = this.shown = 0; this.tip = tips[Math.floor(Math.random() * tips.length)]; this.fresh = true; this.#draw(); }
  #draw() {
    const g = this.g; g.clearRect(0, 0, W, H); g.textBaseline = 'middle'; if (this.map) { g.save(); g.beginPath(); g.roundRect(162, 36, 700, 330, 26); g.clip(); drawMap(g, 162, 36, 700, 330, this.map); g.restore(); g.strokeStyle = '#6d7440'; g.lineWidth = 8; g.beginPath(); g.roundRect(162, 36, 700, 330, 26); g.stroke(); words(g, this.title, W / 2, 318, 62, HOT); } else { g.font = '10px sans-serif'; words(g, this.title, W / 2, 200, 116, HOT); words(g, 'THE WAR THAT NEVER ENDS', W / 2, 300, 40, INK); }
    words(g, this.line, W / 2, 430, 48, INK); const x0 = 170, x1 = 854, y = 548, x = x0 + (x1 - x0) * Math.min(1, this.shown); g.strokeStyle = '#33381f'; g.lineWidth = 16; g.lineCap = 'round'; g.beginPath(); g.moveTo(x0, y); g.lineTo(x1, y); g.stroke(); g.strokeStyle = '#8c9a3e'; g.beginPath(); g.moveTo(x0, y); g.lineTo(x, y); g.stroke();
    g.save(); g.translate(x, y - 12); g.fillStyle = '#5d6a34'; g.beginPath(); g.roundRect(-46, -34, 92, 24, 8); g.fill(); g.beginPath(); g.roundRect(-24, -56, 48, 24, 9); g.fill(); g.fillRect(20, -49, 52, 8); g.fillStyle = '#23271a'; g.beginPath(); g.roundRect(-50, -18, 100, 22, 11); g.fill(); g.fillStyle = '#7d8566'; for (let i = 0; i < 4; i++) { g.save(); g.translate(-33 + i * 22, -7); g.rotate(this.t * 5); g.beginPath(); g.arc(0, 0, 8, 0, 7); g.fill(); g.fillStyle = '#23271a'; g.fillRect(-1.5, -7, 3, 14); g.fillStyle = '#7d8566'; g.restore(); } g.restore(); words(g, this.tip, W / 2, 640, 30, DIM); this.tex.needsUpdate = true;
  }
  /** Once a frame, instead of the world. pose: where the head is, or null on a screen. */
  frame(dt, pose) {
    this.t += dt; this.shown += (this.part - this.shown) * Math.min(1, dt * 5); if (pose) { if (this.fresh) { this.fresh = false; const f = new THREE.Vector3(0, 0, -1).applyQuaternion(pose.quat).setY(0).normalize(); this.sign.position.copy(pose.head).addScaledVector(f, 1.8); this.sign.rotation.y = Math.atan2(-f.x, -f.z); } } else { this.camera.aspect = innerWidth / innerHeight; const d = Math.max(1.12, 1.6 / Math.max(0.3, this.camera.aspect) * 0.95); this.camera.updateProjectionMatrix(); this.sign.position.set(0, 0, -d); this.sign.rotation.y = 0; } this.#draw(); this.renderer.render(this.scene, this.camera);
  }
}
