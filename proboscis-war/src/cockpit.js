// What there is to take hold of in a vehicle: the wheel, levers and sticks, the handles of a gun. The player's hands grab them,
// the hands of everybody else are laid on them, and carview.js draws them. All places are in the world.
import { Vector3, Quaternion } from 'three';

const V = (x = 0, y = 0, z = 0) => new Vector3(x, y, z), X = V(1, 0, 0), q = new Quaternion(), q2 = new Quaternion(), dir = V(), mouth = V(), { sin, cos } = Math;
export const RIM = 0.2, LEAN = 0.42;                 // how big a steering wheel is; how far a lever leans, in radians
const make = () => ({ kind: '', pos: V(), quat: new Quaternion(), hand: -1, x: 0, y: 0 });
/** The controls of seat i, written into `out` (an array that is used again and again). hand: which hand it is meant for, -1 for either. */
export function controlsOf(v, i, out) {
  const S = v.spec, seat = S.seats[i]; let n = 0; const add = (kind, hand) => { const c = out[n] ??= make(); n++; c.kind = kind; c.hand = hand; return c; }, H = v.hands ??= { drive: [0, 0], aim: [0, 0], lift: 0 };
  if (i === 0 && S.steer) { const c = add('wheel', -1); v.toWorld(S.steer.at, c.pos); c.quat.copy(v.quat).multiply(q.setFromAxisAngle(X, S.steer.tilt)); c.x = v.wheel; }
  else if (i === 0) {
    // levers stand on the floor of the hull; whoever sits in a turret has them before them wherever it turns
    const eye = v.eye(0, mouth), put = (kind, hand, x, y, z, [lx, ly]) => { const c = add(kind, hand); c.quat.copy(v.quat); c.pos.set(x, y, z).applyQuaternion(v.quat).add(eye); c.x = lx; c.y = ly; };
    if (S.fly) { put('collective', 0, 0.27, -0.62, 0.02, [0, H.lift]); put('stick', 1, -0.10, -0.66, 0.36, H.aim); } else { put('lever', 0, 0.25, -0.66, 0.34, H.drive); if (seat.main) put('stick', 1, -0.25, -0.66, 0.34, H.aim); }
  }
  const g = v.gunOf(i); if (typeof g === 'number' || g === 'main' && i !== 0) {
    if (g === 'main') { v.eye(i, mouth); dir.set(sin(v.turret) * cos(v.barrel), sin(v.barrel), cos(v.turret) * cos(v.barrel)).applyQuaternion(v.quat); mouth.addScaledVector(dir, 0.42); mouth.y -= 0.22; } else { v.aim(g, dir, mouth); v.pivot(g, mouth); mouth.addScaledVector(dir, -0.40); }
    const c = add('handles', -1); c.pos.copy(mouth); c.quat.setFromUnitVectors(V(0, 0, 1), dir.clone().setY(0).normalize()); q2.setFromAxisAngle(X, -Math.asin(Math.max(-1, Math.min(1, dir.y)))); c.quat.multiply(q2);
  }
  out.length = n; return out;
}
/** Where the hand goes on a control: a place, which way the bar runs, and how thick it is. side: 0 left hand, 1 right. */
export function holdOn(c, side, out) {
  const s = side ? -1 : 1; if (c.kind === 'wheel') { const a = -c.x * 1.9 + (side ? Math.PI - 0.15 : 0.15); out.p.set(cos(a) * RIM, sin(a) * RIM, 0).applyQuaternion(c.quat).add(c.pos); out.axis.set(-sin(a), cos(a), 0).applyQuaternion(c.quat); out.r = 0.017; }
  else if (c.kind === 'handles') { out.p.set(s * 0.13, 0.01, -0.02).applyQuaternion(c.quat).add(c.pos); out.axis.set(0, 1, 0).applyQuaternion(c.quat); out.r = 0.018; }
  else { tipOf(c, 0.39, out.p); out.axis.copy(out.p).sub(c.pos).normalize(); out.r = 0.023; } out.id = 'worm'; return out;
}
/** The top of a lever that leans by x and y (-1 to 1), h metres from its foot. */
export function tipOf(c, h, out) { q.setFromAxisAngle(X, c.y * LEAN); q2.setFromAxisAngle(V(0, 0, 1), c.x * LEAN); return out.set(0, h, 0).applyQuaternion(q.multiply(q2)).applyQuaternion(c.quat).add(c.pos); }
