// Light in the dark: the flashlight on your gun, the lamps of what you drive, the blink of a muzzle or a shell, and the beams of everybody
// else's flashlights. Only two of these are real lights, and they are always there, dark or lit, so that no material has to be made anew.
import * as THREE from 'three';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), { min, max, exp } = Math, a = V(), b = V(), d = V(), q = new THREE.Quaternion(), m = new THREE.Matrix4(), one = V(), AHEAD = V(0, 0, 1), MOST = 24, LONG = 9;
export class Lamps {
  constructor(scene, level) {
    this.torch = new THREE.SpotLight('#fff0d2', 0, 60, 0.4, 0.7, 1); this.spark = new THREE.PointLight('#ffb468', 0, 26, 1.4); this.group = new THREE.Group(); this.group.add(this.torch, this.torch.target, this.spark); scene.add(this.group); this.far = 8; this.blink = { pos: V(), power: 0, big: 1 }; this.setLevel(level);
    const g = new THREE.CylinderGeometry(1.9, 0.04, LONG, 14, 1, true).rotateX(Math.PI / 2).translate(0, 0, LONG / 2), u = this.u = { uFog: { value: 0.01 }, uDark: { value: 0 } };
    this.beams = new THREE.InstancedMesh(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending, uniforms: u, vertexShader: 'varying float vL, vE, vF; void main() { vec4 w = instanceMatrix * vec4(position, 1.); vec3 n = normalize(mat3(instanceMatrix) * normal), v = cameraPosition - w.xyz; vF = length(v); vL = position.z / 9.; vE = abs(dot(n, v / max(vF, .01))); gl_Position = projectionMatrix * viewMatrix * w; }', fragmentShader: 'uniform float uFog, uDark; varying float vL, vE, vF; void main() { float k = (1. - vL) * (1. - vL) * smoothstep(0., .03, vL) * vE * vE * .16 * uDark * exp(-uFog * uFog * vF * vF) * smoothstep(.4, 2., vF); gl_FragColor = vec4(vec3(1., .93, .8) * k, 1.); }' }), MOST); this.beams.frustumCulled = false; this.beams.renderOrder = 10; this.beams.count = 0; this.group.add(this.beams);
  }
  /** The cheapest headsets do without the light of muzzles and fires. */
  setLevel(level) { this.level = level; this.spark.visible = level > 0; }
  /** A moment of light: a shot, a shell. big: 1 for a rifle, 6 for a tank. */
  flash(pos, big, eye) { const k = big / (1 + pos.distanceTo(eye) / 12), B = this.blink; if (k < B.power * B.big / (1 + B.pos.distanceTo(eye) / 12)) return; B.pos.copy(pos); B.power = 1; B.big = big; }
  /** own: { on, pos, dir, wide } of your own lamp, or null. fires: [{ x, y, z, size }]. dark: 0 to 1. others: [[pos, dir]]. */
  update(dt, t, eye, { own = null, fires = [], others = [], dark = 0, fog = 0.006, world = null } = {}) {
    const T = this.torch, on = own && own.on && dark > 0.05; if (on) { T.position.copy(own.pos); T.target.position.copy(own.pos).addScaledVector(own.dir, 5); T.target.updateMatrixWorld(); T.angle = own.wide ? 0.55 : 0.36; const far = world?.ray(a.copy(own.pos), d.copy(own.dir), 40) ? world.far : 40; this.far += (min(28, max(0.6, far)) - this.far) * min(1, dt * 9); } T.intensity += ((on ? (7 + this.far * 4.6) * (own.wide ? 1.6 : 1) * (own.much ?? 1) * dark : 0) - T.intensity) * min(1, dt * 14);      // a lamp close to a wall is turned down, as an eye would do it
    const B = this.blink, S = this.spark; if (S.visible) { B.power *= exp(-dt * (B.big > 2 ? 7 : 20)); let best = null, near = 24; if (B.power < 0.08) for (const f of fires) { const l = Math.hypot(f.x - eye.x, f.z - eye.z); if (l < near) { near = l; best = f; } } if (best) { S.color.set('#ff9440'); S.position.set(best.x, best.y + 0.9 * best.size, best.z); S.intensity = 9 * best.size * (0.82 + 0.18 * Math.sin(t * 11) * Math.sin(t * 7.3)) * min(1, (24 - near) / 8) * (0.25 + 0.75 * dark); } else { S.color.set('#ffb468'); S.position.copy(B.pos); S.intensity = B.power < 0.01 ? 0 : B.power * B.big * 7 * (0.35 + 0.65 * dark); } }
    let n = 0; this.u.uFog.value = fog; this.u.uDark.value = dark; if (dark > 0.05) for (const [p, dir] of others) { if (n >= MOST) break; q.setFromUnitVectors(AHEAD, b.copy(dir).normalize()); this.beams.setMatrixAt(n++, m.compose(p, q, one.setScalar(1))); } this.beams.count = n; this.beams.visible = n > 0; if (n) this.beams.instanceMatrix.needsUpdate = true;
  }
  /** What the lamps of vehicles look like from outside. Their beams are added to `beams`. */
  cars(list, fx, eye, dark, t, beams) {
    if (dark < 0.05) return; for (const v of list) {
      const { fly, sea, size: S } = v.spec, on = v.driver !== null; if (v.pos.y < -20 || v.hp <= 0 || !on && !fly && !sea) continue; const far = v.pos.distanceTo(eye); if (far > 200) continue; const lamp = (x, y, z, size, color, alpha) => fx.gleam(v.toWorld(a.set(x, y, z), a), size, color, alpha);
      if (on) for (const x of fly || sea ? [0] : [-0.62, 0.62]) { v.toWorld(a.set(x * S[0], sea ? 3.28 : fly ? 0.7 : S[1] + 0.1, sea ? 0.7 : S[2] * 0.98), a); d.set(0, fly ? -0.25 : -0.07, 1).normalize().applyQuaternion(v.quat); if (far < 90 && beams.length < 22) beams.push([a.clone(), d.clone()]); const k = max(0, b.copy(eye).sub(a).normalize().dot(d)); fx.gleam(a, 0.12 + far * 0.003 + min(1.2, far * 0.06) * k ** 8, '#fff2d6', (0.3 + 0.7 * k ** 3) * dark); }
      if (fly || sea) { for (const s of [1, -1]) lamp(s * S[0], sea ? 1.6 : 1.4, 0.4, 0.14 + far * 0.002, s > 0 ? '#ff4030' : '#40ff70', 0.8); if ((t * 1.1 + v.id * 0.37) % 1 < 0.12) lamp(0, sea ? 4.4 : 3.8, sea ? -1 : -7.3, 0.5 + far * 0.004, '#ffffff', 1); }
    }
  }
  dark() { this.torch.intensity = this.spark.intensity = this.blink.power = 0; this.beams.count = 0; }
}
