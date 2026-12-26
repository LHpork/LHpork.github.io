// The player: a proboscis monkey from the belly up, with long grey arms, real fingers, a tail, a nose that swings, and a mouth that moves when its player talks.
// What it looks like is in ape.js, the sums for arms and fingers in limbs.js, how it holds things in grips.js.
import * as THREE from 'three';
import { label, FONT, drawSpeaker } from './textures.js';
import { cleanLook } from './cosmetics.js';
import { hatGeometry, faceGeometry, vestGeometry, covers, garb } from './wardrobe.js';
import { geometry, materials, Bones } from './ape.js';
import { REST, BODY, ARM, LEFT, POSES, Fingers, reach, set, mirror } from './limbs.js';
import { gripOf } from './grips.js';
import { TEAMS } from './config.js';

const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), Q = () => new THREE.Quaternion(), Y = V(0, 1, 0), X = V(1, 0, 0), Z = V(0, 0, 1), ONE = Q(), v = V(), w = V(), up = V(), at = V(), q = Q(), q2 = Q(), qt = Q(), e = new THREE.Euler(), m = new THREE.Matrix4(), rnd = (a, b) => a + Math.random() * (b - a), near = (rate, dt) => 1 - Math.exp(-rate * dt);
const I = Object.fromEntries(BODY.map((b, i) => [b, i])), SHOULDER = V(0.148, -0.222, 0.084), CHEST = V(0, -0.40, 0.085), PALM = V(-0.002, -0.017, -0.052), NONE = [null, null];
/** How an empty hand lies on the line a controller points along. You hold one like the grip of a pistol: fingers forward, thumb on top, palm inwards. */
export const EMPTY = [-1, 1].map((s) => new THREE.Quaternion().setFromEuler(new THREE.Euler(-0.2, s * 0.06, s * -1.32, 'YXZ')));
const cube = () => new THREE.Mesh(new THREE.BufferGeometry());
/** The dark inside of a mouth: only its far wall is drawn, so nothing of it shows until the lips part. */
const THROAT = new THREE.SphereGeometry(1, 14, 10).scale(0.035, 0.024, 0.034).translate(0, -0.102, -0.002), DARK = new THREE.MeshBasicMaterial({ color: '#1f0606', side: THREE.BackSide });
/** The signs beside a name: 1, they are talking. 2, you have muted them. */
let signs = null; const sign = (n) => (signs ??= [false, true].map((off) => { const t = label(96, 96, (g, w, h) => { g.fillStyle = 'rgba(26,14,10,.82)'; g.beginPath(); g.arc(w / 2, h / 2, 46, 0, 7); g.fill(); drawSpeaker(g, w / 2 + (off ? 0 : -4), h / 2, 30, off); }); t.redraw(); return new THREE.SpriteMaterial({ map: t, transparent: true, depthWrite: false }); }))[n - 1];

export class Monkey {
  /** look: { fur, hat, face, vest, hands } ids from the catalogue. local: your own, seen from inside its head. team: 0 red, 1 blue, -1 neither. */
  constructor(look, { local = false, name = '', team = -1 } = {}) {
    this.local = local; this.team = team; this.group = new THREE.Group(); this.mats = materials(); this.bones = new Bones(); this.ball = new THREE.Sphere(V(), 1.5); this.level = -1;
    const mesh = (mat) => { const o = new THREE.SkinnedMesh(new THREE.BufferGeometry(), mat); o.bindMode = THREE.DetachedBindMode; o.bind(this.bones, new THREE.Matrix4()); o.boundingSphere = this.ball; o.frustumCulled = !local; this.group.add(o); return o; }; this.skin = mesh(this.mats.skin); this.fur = mesh(this.mats.fur);
    this.head = new THREE.Group(); this.group.add(this.head); this.hat = cube(); this.face = cube(); this.throat = new THREE.Mesh(THROAT, DARK); this.throat.visible = false; this.head.add(this.hat, this.face, this.throat); this.torso = new THREE.Group(); this.vest = cube(); this.torso.add(this.vest); this.group.add(this.torso); this.head.visible = !local; this.loud = this.open = 0;
    this.arms = [0, 1].map((i) => { const hand = new THREE.Object3D(); this.group.add(hand); return { i, hand, bends: new Fingers(), root: new THREE.Matrix4(), q: Q(), p: V(), offQ: Q(), offP: V(), kind: 'none', plant: 0, cling: 0, side: V(0, 1, 0), along: V(0, 0, -1), axis: V(0, 1, 0), r: 9 }; });
    this.yaw = null; this.sway = V(); this.speed = V(); this.hang = [0, 0, 0, 0]; this.clock = rnd(0, 9); this.blink = rnd(1, 4); this.gaze = [0, 0, 0, 0, 0]; this.setLook(look); this.detail(0);
    if (name) { const t = label(512, 96, (x, w, h) => { x.font = FONT(60); x.lineWidth = 12; x.strokeStyle = '#14100b'; x.strokeText(name, w / 2, h / 2); x.fillStyle = TEAMS[team]?.light || '#fff6dd'; x.fillText(name, w / 2, h / 2); }); t.redraw(); this.tag = new THREE.Sprite(new THREE.SpriteMaterial({ map: t, transparent: true, depthWrite: false })); this.tag.scale.set(0.9, 0.169, 1); this.group.add(this.tag); this.sign = new THREE.Sprite(); this.sign.visible = false; this.group.add(this.sign); }
  }
  /** How loud this player is talking, 0 to 1, and the sign beside the name: 0 none, 1 talking, 2 muted. */
  speak(loud, n = 0) { this.loud = loud; if (!this.sign) return; this.sign.visible = n > 0; if (!n) return; const size = 0.155 + (n === 1 ? 0.05 * loud : 0); this.sign.material = sign(n); this.sign.scale.setScalar(size); this.sign.center.x = 0.5 - 0.37 / size; }
  /** Shapes and pictures are shared between players; the name tag, the bones and the dye belong to this one. */
  dispose() { this.tag?.material.map.dispose(); this.tag?.material.dispose(); this.bones.dispose(); this.mats.look.drop(); }
  /** 0 clean, 1 soaked. Only your own hands get bloody. */
  bloody(k) { this.mats.look.uBlood.value = k; }
  /** 0: every hair, for monkeys close to you. 2: enough for one at the other end of the clearing. */
  detail(level) { if (this.local) level = 'own'; if (level === this.level) return; this.level = level; const g = geometry(level); this.skin.geometry = g.skin; this.fur.geometry = g.fur; this.#dress(); }
  setTeam(team) { if (team !== this.team) { this.team = team; this.#dress(); } }
  setLook(look) { this.look = look = cleanLook(look); this.mats.look.wear(look.fur, look.hands, look.face, covers(look.hat)); this.#dress(); }
  #dress() { const low = this.level > 0 && this.level !== 'own', wear = [[this.vest, vestGeometry(this.look.vest, low, this.team)]]; if (!this.local) wear.push([this.hat, hatGeometry(this.look.hat, low, this.team)], [this.face, faceGeometry(this.look.face, low)]); for (const [o, g] of wear) { o.visible = !!g; if (g) { o.geometry = g; o.material = garb(); } } }
  /** Where the tip of the index finger is: what you press buttons with. */
  tip(i, out = V()) { const A = this.arms[i]; if (!A.bends.tip) return out.copy(A.hand.position); out.copy(A.bends.tip); if (!i) out.x *= -1; return out.applyMatrix4(A.root); }

  /**
   * World-space head and hand poses in; everything between is solved here. fingers: per hand [thumb, index, the rest], 0 open to 1 closed.
   * holds: per hand null, or { id, p, q, fore, slide }: where the weapon really is, whether this is the hand at its far end, and how far that end has slid back; or { id: 'worm', p, r, axis }.
   * world: what empty hands can lean on. eye: where you are looking from, so that others can look you in the face. yaw: which way the chest faces, if somebody else has worked that out. elbow: which way it bends.
   */
  update(headPos, headQuat, handPos, handQuat, fingers, dt, { holds = NONE, world = null, eye = null, elbow = ELBOW, yaw = null } = {}) {
    this.head.position.copy(headPos); this.head.quaternion.copy(headQuat); this.clock += dt; if (this.tag) { this.tag.position.copy(headPos).y += 0.33; this.sign.position.copy(this.tag.position); }
    v.set(0, 0, -1).applyQuaternion(headQuat); if (Math.hypot(v.x, v.z) < 0.25) v.set(0, v.y > 0 ? -1 : 1, 0).applyQuaternion(headQuat);
    const want = yaw ?? Math.atan2(-v.x, -v.z); if (this.yaw === null || yaw !== null) this.yaw = want; let dy = want - this.yaw; dy = Math.atan2(Math.sin(dy), Math.cos(dy)); this.yaw += dy * Math.min(1, dt * 9);
    this.last ??= headPos.clone(); w.copy(this.last).sub(headPos).divideScalar(Math.max(dt, 1e-3)).clampLength(0, 8); this.last.copy(headPos); this.jolt = (this.jolt || V()).copy(w).sub(this.speed).divideScalar(Math.max(dt, 1e-3)).clampLength(0, 40); this.speed.copy(w); this.sway.lerp(w, Math.min(1, dt * 6));
    for (const i of [0, 1]) this.arms[i].hand.position.copy(handPos[i]); if (!REST.ready) return; const B = this.bones.boneMatrices; this.bones.moved = true;
    this.#trunk(B, headPos, headQuat, dt, eye); for (const i of [0, 1]) this.#arm(B, i, handPos[i], handQuat[i], fingers[i], dt, holds[i], world, elbow);
  }
  /** The body hangs from the back of the head, not from the eyes, so nodding does not throw it about. */
  #trunk(B, headPos, headQuat, dt, eye) {
    const A = REST.at, t = this.clock; q.setFromAxisAngle(Y, this.yaw); w.copy(this.sway).applyQuaternion(q2.copy(q).invert()); v.set(0, 0, -1).applyQuaternion(headQuat); const nod = Math.asin(Math.max(-1, Math.min(1, v.y))), pivot = this.pivot ??= V(), chest = this.chest ??= Q(), hips = this.hips ??= Q();
    pivot.copy(A.head).applyQuaternion(headQuat).add(headPos); chest.copy(q).multiply(q2.setFromEuler(e.set(-w.z * 0.055 + nod * 0.13 + Math.sin(t * 1.5) * 0.008, 0, w.x * 0.055))); set(B, I.head, headQuat, ONE_AT, headPos); set(B, I.chest, chest, A.head, pivot); this.torso.quaternion.copy(chest); this.torso.position.copy(A.head).applyQuaternion(chest).negate().add(pivot); set(B, I.neck, q2.copy(chest).slerp(headQuat, 0.5), A.head, pivot);
    hips.copy(chest).multiply(q2.setFromEuler(e.set(-w.z * 0.05 - nod * 0.10, 0, w.x * 0.05))); at.copy(A.chest).sub(A.head).applyQuaternion(chest).add(pivot); set(B, I.hips, hips, A.chest, at); this.ball.center.copy(at);
    // the tail: each part a little later than the one before
    at.copy(A.tail0).sub(A.chest).applyQuaternion(hips).add(v.copy(A.chest).sub(A.head).applyQuaternion(chest).add(pivot)); q.copy(hips); for (let i = 0; i < 5; i++) { q.multiply(q2.setFromEuler(e.set(Math.sin(t * 1.1 - i * 0.7) * 0.07 - w.z * 0.07, 0, Math.sin(t * 0.83 - i * 0.9) * 0.10 + w.x * 0.08))); set(B, I.tail0 + i, q, A['tail' + i], at); if (i < 4) at.add(v.copy(A['tail' + (i + 1)]).sub(A['tail' + i]).applyQuaternion(q)); }
    if (this.local) return;
    // the mouth follows the voice, and the nose lifts with it, as it does when these monkeys call
    const talk = this.open += (this.loud - this.open) * near(24, dt); this.throat.visible = talk > 0.02;
    // the nose hangs: it swings when the head stops, and leans when the head does
    q2.copy(headQuat).invert(); v.copy(this.jolt).applyQuaternion(q2); up.set(0, -1, 0).applyQuaternion(q2); const H = this.hang, s = Math.min(dt, 0.03); for (const [k, push, lean] of [[0, -v.z, up.z * 0.30 - talk * 0.32], [1, v.x, -up.x * 0.45]]) { H[k + 2] += (-190 * (H[k] - lean) - 9 * H[k + 2] + push * 1.8) * s; H[k] = Math.max(-0.5, Math.min(0.5, H[k] + H[k + 2] * s)); }
    set(B, I.nose0, q.copy(headQuat).multiply(q2.setFromEuler(e.set(-H[0] * 0.5, 0, -H[1] * 0.5))), A.nose0, at.copy(A.nose0).applyQuaternion(headQuat).add(headPos)); at.add(v.copy(A.nose1).sub(A.nose0).applyQuaternion(q)); set(B, I.nose1, q.multiply(q2.setFromEuler(e.set(-H[0] * 0.7, 0, -H[1] * 0.7))), A.nose1, at);
    set(B, I.jaw, q.copy(headQuat).multiply(q2.setFromAxisAngle(X, -0.012 - 0.012 * Math.sin(t * 2.3) - 0.27 * talk)), A.jaw, at.copy(A.jaw).applyQuaternion(headQuat).add(headPos));
    // eyes dart about, or meet yours; lids follow them, and blink
    const G = this.gaze; if ((G[4] -= dt) < 0) { G[4] = rnd(0.4, 2.4); G[5] = Math.random() < 0.7; G[2] = rnd(-0.3, 0.3); G[3] = rnd(-0.16, 0.12); } let gx = G[2], gy = G[3]; if (eye && G[5]) { v.copy(eye).sub(headPos); const far = v.length(); v.applyQuaternion(q2.copy(headQuat).invert()); const a = Math.atan2(-v.x, -v.z), b = Math.asin(Math.max(-1, Math.min(1, v.y / (far || 1)))); if (far < 7 && Math.abs(a) < 0.6 && Math.abs(b) < 0.5) { gx = Math.max(-0.42, Math.min(0.42, a)); gy = Math.max(-0.3, Math.min(0.28, b)); } }
    const k = near(28, dt); G[0] += (gx - G[0]) * k; G[1] += (gy - G[1]) * k; if ((this.blink -= dt) < -0.17) this.blink = rnd(1.4, 5.5); const shut = this.blink < 0 ? Math.sin(-this.blink / 0.17 * Math.PI) ** 0.6 : 0, lid = -0.64 * shut + G[1] * 0.45 * (1 - shut), low = 0.17 * shut + G[1] * 0.3 * (1 - shut);
    for (const side of 'RL') { at.copy(A['eye' + side]).applyQuaternion(headQuat).add(headPos); set(B, I['eye' + side], q.copy(headQuat).multiply(q2.setFromEuler(e.set(G[1], G[0], 0, 'YXZ'))), A['eye' + side], at); set(B, I['lidU' + side], q.copy(headQuat).multiply(q2.setFromAxisAngle(X, lid)), A['eye' + side], at); set(B, I['lidD' + side], q.copy(headQuat).multiply(q2.setFromAxisAngle(X, low)), A['eye' + side], at); }
  }
  #arm(B, i, pos, quat, fingers, dt, hold, world, elbow) {
    const A = this.arms[i], s = i ? 1 : -1, grip = hold && gripOf(hold.id, i, hold.fore); let kind = 'empty', pose = this.want ??= new Float32Array(21), snap = near(24, dt);
    if (grip) {                                   // the hand goes where the weapon is, not the other way round
      kind = hold.id + (hold.fore ? '+' : ''); q.copy(hold.q); A.hand.quaternion.copy(q).multiply(grip.q); A.hand.position.copy(grip.p); A.hand.position.z += hold.slide || 0; A.hand.position.applyQuaternion(q).add(hold.p); pose.set(grip.pose); if (grip.pull) for (let k = 0; k < 3; k++) pose[6 + k] += grip.pull[k] * Math.max(0, Math.min(1, (fingers[1] - 0.35) / 0.45)); snap = near(38, dt);
    } else if (hold?.id === 'worm') {             // the palm lies on the worm, the fingers go round it as far as it is thick
      kind = 'worm'; q.copy(quat).multiply(EMPTY[i]); const a = hold.axis, r = hold.r * 0.97; up.set(0, 1, 0).applyQuaternion(q); v.set(0, 0, -1).applyQuaternion(q); let bent = 1 / (r + 0.009);
      if (a) {                                    // turned so that it lies across the worm, but no further than a wrist goes; the more the fingers run along it, the straighter they are
        w.set(0.25, 0, 0).applyQuaternion(q).add(up); up.copy(w).addScaledVector(a, -w.dot(a)).normalize(); v.addScaledVector(up, -v.dot(up)).normalize(); bent = Math.max(1, across(v, up, a, r));
      }
      m.makeBasis(w.crossVectors(v, up), up, at.copy(v).negate()); A.hand.quaternion.setFromRotationMatrix(m); round(pose, bent); A.hand.position.copy(PALM); A.hand.position.x *= s; A.hand.position.applyQuaternion(A.hand.quaternion).negate().add(hold.p).addScaledVector(up, r);
    } else {
      q.copy(quat).multiply(EMPTY[i]); for (let k = 0; k < 21; k++) { const c = fingers[k < 5 ? 0 : k < 9 ? 1 : 2]; pose[k] = POSES.open[k] + (POSES.fist[k] - POSES.open[k]) * c; }
      // near the ground or a trunk an open hand lies down flat on it. One that closes there holds on, with its fingertips in the bark or right round a branch, and stays as it is until it lets go
      const shut = fingers[2] > 0.5, room = shut ? 0.17 : 0.1, far = world ? world.dist(pos.x, pos.y, pos.z) : 9, on = far < room && world.hit, k = near(16, dt), stuck = shut && A.stuck;
      if (on) {
        if (A.plant < 0.01) A.cling = +shut; world.normal(pos, A.side); if (on.len2) { A.axis.copy(on.d).normalize(); A.r = on.rb + (on.ra - on.rb) * Math.min(1, Math.max(0, 1 - v.copy(pos).sub(on.a).dot(on.d) / on.len2)); } else A.r = 9;
        if (!stuck) { v.set(-s * 0.5, 0, -1).applyQuaternion(q); v.addScaledVector(A.side, -v.dot(A.side)); if (v.lengthSq() < 0.06) { v.set(-s, 0, 0).applyQuaternion(q); v.addScaledVector(A.side, -v.dot(A.side)); } A.along.lerp(v.normalize(), A.plant < 0.01 ? 1 : k); }      // the fingers point ahead on the ground, up a wall you face
      } A.plant += ((on ? Math.min(1, (room - far) / 0.02) : 0) - A.plant) * k; A.cling += (shut - A.cling) * k; A.stuck = shut && !!on && (A.stuck || A.plant > 0.9);
      let tilt = 0; if (A.plant > 0.01) {
        up.copy(A.side); v.copy(A.along).addScaledVector(up, -A.along.dot(up)).normalize(); const bent = across(v, up, A.axis, A.r, A.cling * Math.max(0, Math.min(1, (0.3 - A.r) / 0.1))), thin = Math.max(0, Math.min(1, (bent - 2.5) / 5)), curl = round(this.curl ??= new Float32Array(21), bent); tilt = HOOK * (1 - thin) * A.cling;
        m.makeBasis(w.crossVectors(v, up), up, at.copy(v).negate()); q.slerp(q2.setFromRotationMatrix(m).multiply(qt.setFromAxisAngle(X, tilt)), A.plant * (0.92 + 0.08 * A.cling)); for (let k = 0; k < 21; k++) { const h = POSES.hook[k], f = POSES.flat[k]; pose[k] += (f + (h + (curl[k] - h) * thin - f) * A.cling - pose[k]) * A.plant; }
      }
      A.hand.quaternion.copy(q); A.hand.position.copy(pos); if (A.plant > 0.01) A.hand.position.addScaledVector(A.side, -Math.max(0, Math.min(shut ? 0.17 : 0.06, far) - 0.002) * A.plant); v.copy(PALM); v.y = (v.y - 0.042 * Math.tan(tilt)) * A.plant; v.x *= s; A.hand.position.sub(v.applyQuaternion(q));
    }
    // changing from one to the other is a short move, not a jump
    if (kind !== A.kind) { if (A.kind !== 'none') { A.offQ.copy(A.q).multiply(q.copy(A.hand.quaternion).invert()); A.offP.copy(A.p).sub(A.hand.position); if (A.offP.length() > 0.5) { A.offP.set(0, 0, 0); A.offQ.identity(); } } A.kind = kind; }
    const k = near(17, dt); A.offQ.slerp(ONE, k); A.offP.multiplyScalar(1 - k); A.q.copy(A.offQ).multiply(A.hand.quaternion); A.p.copy(A.hand.position).add(A.offP); A.hand.quaternion.copy(A.q); A.root.compose(A.p, A.q, UNIT); A.wrist = (A.wrist || V()).copy(A.p); A.hand.position.copy(pos); A.bends.to(pose, snap);
    // the shoulder gives a little when the arm is stretched, and the elbow hangs down and out
    v.copy(SHOULDER); v.x *= s; v.sub(REST.at.head).applyQuaternion(this.chest).add(this.pivot); w.copy(A.p).sub(v); const far = w.length(); v.addScaledVector(w, Math.min(0.06, Math.max(0, far - 0.5) * 0.3) / (far || 1)); w.set(s * elbow.x, elbow.y, elbow.z).applyQuaternion(q.setFromAxisAngle(Y, this.yaw));
    m.copy(A.root); if (!i) { mirror(m); v.x *= -1; w.x *= -1; } reach(v, m, w, A.bends, B, i ? ARM : ARM + LEFT, !i);
  }
}
/** The angles of a hand that lies on something round, by how sharply it curves (one over its radius, thickness of a finger included). Each joint turns by as much of the circle as there is finger between the middles of its two bones. */
const LONG = [[0.0465, 0.0315, 0.025], [0.0515, 0.036, 0.029], [0.05, 0.0345, 0.0275], [0.0405, 0.0265, 0.021]], WIDE = [5, 1, -4, -10], TIGHT = [22, 26, 64, 34, 34], BROAD = [38, 12, 48, 12, 9];
const round = (out, bent) => { const k = Math.max(0, Math.min(1, (bent - 8) / 20)); for (let i = 0; i < 5; i++) out[i] = BROAD[i] + (TIGHT[i] - BROAD[i]) * k; LONG.forEach(([a, b, c], f) => { const o = 5 + f * 4; out[o] = WIDE[f]; [0.030 + a / 2, (a + b) / 2, (b + c) / 2].forEach((l, j) => { out[o + 1 + j] = Math.min([84, 98, 62][j], l * bent * 180 / Math.PI); }); }); return out; };
/** Turns v, which lies in the plane that up stands on, towards lying across the axis of something round, but no further than a wrist goes. Returns how sharply that thing, r thick, curves under it. */
const across = (v, up, axis, r, much = 1) => { w.crossVectors(axis, up).normalize(); if (w.dot(v) < 0) w.negate(); const off = Math.acos(Math.min(1, w.dot(v))), turn = Math.min(off, Math.PI / 2 - off) * much; v.applyAxisAngle(up, Math.sign(at.crossVectors(v, w).dot(up)) * turn); return Math.cos(off - turn) ** 2 / (r + 0.009); };
/** How far the knuckles stand off the bark when only the fingertips and the heel of the hand are on it. */
const HOOK = 0.2;
const ONE_AT = V(), UNIT = V(1, 1, 1), ELBOW = V(0.7, -0.75, 0.35);
