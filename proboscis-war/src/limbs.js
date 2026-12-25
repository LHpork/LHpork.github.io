// The sums behind a monkey's body: from where the shoulder and the hand are to where every bone of the arm is, and
// from a handful of angles to a hand. Everything is worked out as a right arm; a left one is the same in a mirror.
import * as THREE from 'three';

const V = () => new THREE.Vector3(), Q = () => new THREE.Quaternion(), M = () => new THREE.Matrix4(), RAD = Math.PI / 180;
export const FINGERS = ['thumb', 'index', 'middle', 'ring', 'pinky'], BODY = ['hips', 'chest', 'neck', 'head', 'jaw', 'nose0', 'nose1', 'lidUR', 'lidUL', 'lidDR', 'lidDL', 'tail0', 'tail1', 'tail2', 'tail3', 'tail4', 'eyeR', 'eyeL'];
/** How many bones one arm has, where the right arm's start, and all of them. */
export const LEFT = 21, ARM = BODY.length, BONES = ARM + LEFT * 2;
const HAND = 5, UP = 0, ELBOW = 1, FORE = [2, 3, 4], TWIST = [0, 0.5, 0.92];
/** Where things are on a monkey that stands still: metres, 0 between the eyes, looking towards -z. Filled in from the file. */
export const REST = { ready: false, at: {}, shoulder: V(), joints: [] };
let R = null;
const frame = (z, n, m) => m.makeBasis(z, n, t0.crossVectors(z, n)), t0 = V();
export function rig(d) {
  const rest = d.arm.map((b) => M().fromArray(d.rest[b])), E = V().setFromMatrixPosition(rest[2]), S = V().fromArray(d.shoulder), zu = S.clone().sub(E).normalize(), zf = E.clone().normalize(), n = V().crossVectors(zu, E.clone().negate()).normalize();
  R = { rest, back: rest.map((m) => m.clone().invert()), at: rest.map((m) => V().setFromMatrixPosition(m)), hand: rest[HAND], loc: FINGERS.map((f) => [0, 1, 2].map((k) => M().fromArray(d.loc[f + k]))), upper: S.distanceTo(E), lower: E.length(), zu, zf, bu: Q().setFromRotationMatrix(frame(zu, n, M())).invert(), bf: Q().setFromRotationMatrix(frame(zf, n, M())).invert(), tip: FINGERS.map((f) => d.tip[f]) };
  REST.joints = FINGERS.map((f, i) => { const j = HAND + 1 + i * 3; return [...[0, 1, 2].map((k) => R.at[j + k]), V().set(0, 0, -R.tip[i]).applyMatrix4(rest[j + 2])]; });      // the right hand's knuckles and fingertips
  for (const k in d.at) REST.at[k] = V().fromArray(d.at[k]); REST.shoulder.copy(S); REST.reach = R.upper + R.lower; REST.ready = true;
}

// ---- fingers ---------------------------------------------------------------
/** A pose is 21 angles in degrees: the thumb's swing, lift, roll and two bends, then for each finger its spread and three bends. */
export const pose = (thumb, index, middle, ring, pinky) => Float32Array.from([...thumb, ...index, ...middle, ...ring, ...pinky]);
export const POSES = {
  rest: pose([24, 2, 42, 12, 14], [2, 14, 22, 12], [0, 18, 28, 15], [-2, 22, 32, 17], [-6, 24, 32, 17]),
  open: pose([42, -4, 32, 4, 4], [8, 2, 8, 4], [1, 3, 9, 5], [-7, 5, 10, 6], [-16, 6, 11, 6]),
  flat: pose([46, -6, 14, 2, 2], [9, -4, 2, 1], [1, -4, 2, 1], [-8, -4, 2, 1], [-17, -2, 3, 1]),
  hook: pose([44, 8, 22, 12, 14], [9, -4, 42, 30], [1, -4, 44, 31], [-8, -4, 44, 31], [-17, -2, 42, 30]),
  fist: pose([14, 8, 66, 42, 52], [6, 88, 102, 66], [0, 90, 104, 68], [-2, 90, 104, 66], [-6, 88, 98, 60]),
};
const m1 = M(), m2 = M(), m3 = M(), ROT = { x: (m, a) => m.multiply(m3.makeRotationX(a * RAD)), y: (m, a) => m.multiply(m3.makeRotationY(a * RAD)), z: (m, a) => m.multiply(m3.makeRotationZ(a * RAD)) };
export class Fingers {
  constructor() { this.now = POSES.rest.slice(); this.was = new Float32Array(21).fill(999); this.skin = Array.from({ length: 15 }, M); }
  /** Goes towards a pose, k of the way; does the sums only if anything has moved. */
  to(want, k = 1) { const n = this.now; for (let i = 0; i < 21; i++) n[i] += (want[i] - n[i]) * k; let moved = false; for (let i = 0; i < 21 && !moved; i++) moved = Math.abs(n[i] - this.was[i]) > 0.05; if (moved && R) { this.was.set(n); this.#bend(); } }
  #bend() {
    const n = this.now; for (let f = 0; f < 5; f++) {
      const a = f ? 1 + f * 4 : 0, L = R.loc[f], j = 6 + f * 3; ROT.x(ROT.y(m1.multiplyMatrices(R.hand, L[0]), n[a]), -n[a + 1]); if (!f) ROT.z(m1, n[2]); this.skin[f * 3].multiplyMatrices(m1, R.back[j]);
      for (const k of [1, 2]) { ROT.x(m1.multiply(L[k]), -n[a + (f ? 1 : 2) + k]); this.skin[f * 3 + k].multiplyMatrices(m1, R.back[j + k]); } if (f === 1) this.tip = (this.tip || V()).set(0, 0, -R.tip[1]).applyMatrix4(m1);
    }
  }
}

// ---- arms ------------------------------------------------------------------
const W = V(), E = V(), d = V(), u = V(), p = V(), h = V(), z = V(), n = V(), x = V(), qu = Q(), qf = Q(), qh = Q(), q = Q(), q2 = Q(), IDENTITY = Q(), SIGN = [1, -1, -1, -1, -1, 1, 1, 1, -1, 1, 1, 1, -1, 1, 1, 1];
export const mirror = (m) => { const e = m.elements; for (let i = 0; i < 16; i++) e[i] *= SIGN[i]; return m; };
const put = (m, out, at, left) => { const e = m.elements; if (left) for (let i = 0; i < 16; i++) out[at + i] = e[i] * SIGN[i]; else for (let i = 0; i < 16; i++) out[at + i] = e[i]; };
/** A bone turned by q, made k times as long along its own axis, whose resting place r comes to lie at `at`. */
const bone = (b, turn, at, axis, k, out, o, left) => {
  m1.makeRotationFromQuaternion(turn); const e = m1.elements; if (k !== 1) { z.copy(axis).applyQuaternion(turn); for (let c = 0; c < 3; c++) { const s = axis.getComponent(c) * (k - 1); e[c * 4] += z.x * s; e[c * 4 + 1] += z.y * s; e[c * 4 + 2] += z.z * s; } }
  x.copy(R.at[b]).applyMatrix4(m1); e[12] = at.x - x.x; e[13] = at.y - x.y; e[14] = at.z - x.z; put(m1, out, (o + b) * 16, left);
};
/** shoulder: where it is; root: the hand's place and turn, its wrist at the origin; pole: which way the elbow would like to go. */
export function reach(shoulder, root, pole, fingers, out, o, left) {
  const e = root.elements; W.set(e[12], e[13], e[14]); d.copy(W).sub(shoulder); const far = Math.max(0.05, d.length()), k = Math.max(1, far / (REST.reach * 0.994)), U = R.upper * k, L = R.lower * k; u.copy(d).divideScalar(far);
  p.set(e[8], e[9], e[10]).multiplyScalar(0.9).add(pole); p.addScaledVector(u, -p.dot(u)); if (p.lengthSq() < 1e-6) p.set(u.y, -u.x, 0.01); p.normalize();
  const a = Math.min(U, Math.max(-U, (U * U + far * far - L * L) / (2 * far))), up = Math.sqrt(Math.max(0, U * U - a * a)); E.copy(shoulder).addScaledVector(u, a).addScaledVector(p, up);
  h.copy(shoulder).sub(E); x.copy(W).sub(E); n.crossVectors(h, x); if (n.lengthSq() < 1e-9) n.crossVectors(p, u); n.normalize(); qu.setFromRotationMatrix(frame(h.normalize(), n, m2)).multiply(R.bu); qf.setFromRotationMatrix(frame(z.copy(x).negate().normalize(), n, m2)).multiply(R.bf);
  // how far the hand is turned about the forearm: the skin between elbow and wrist shares it out
  qh.setFromRotationMatrix(root); q.copy(qf).invert().multiply(qh); let twist = 2 * Math.atan2(q.x * R.zf.x + q.y * R.zf.y + q.z * R.zf.z, q.w); twist = Math.atan2(Math.sin(twist), Math.cos(twist));
  bone(UP, qu, E, R.zu, k, out, o, left); bone(ELBOW, q.copy(qu).slerp(qf, 0.5), E, R.zf, 1, out, o, left); FORE.forEach((b, i) => bone(b, q.copy(qf).multiply(q2.setFromAxisAngle(R.zf, twist * TWIST[i])), E, R.zf, k, out, o, left));
  put(root, out, (o + HAND) * 16, left); for (let i = 0; i < 15; i++) put(m1.multiplyMatrices(root, fingers.skin[i]), out, (o + 6 + i) * 16, left);
}
/** A bone of the body: turned by q, with its resting place r at p. */
export function set(out, b, turn, r, at) { m1.makeRotationFromQuaternion(turn); x.copy(r).applyQuaternion(turn); const e = m1.elements; e[12] = at.x - x.x; e[13] = at.y - x.y; e[14] = at.z - x.z; put(m1, out, b * 16, false); }
export { IDENTITY };
