"""Movements for the animals of real.py, taken from the animated animals by Quaternius (CC0, quaternius.com/packs/ultimateanimatedanimals.html),
and for the birds from "Raven" and "Bald Eagle" by vinish.dev (CC BY 4.0, vinish.dev/free-3d-models/premium-birds).

    moves.py take <in.glb> <name>      keeps what is needed of a file in moves/<name>.npz: where every joint is, and how it is turned, 60 times a second
    moves.py <bodies dir> <kind> ...   lays the movements on the bones of a finished body and writes them at the end of its file (<kind>.obfig)

The back, the neck, the head, the ears and the tail turn as they do there. Legs are solved: each foot goes where the foot goes there, in proportion to the leg."""
import json, os, struct, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); unit = lambda a: a / (np.linalg.norm(a, axis=-1, keepdims=True) + 1e-12); FPS = 60
# the movements that the game uses: (name here, comes round, name there)
# how many pictures a second are enough: slow ones need fewer
CLIPS = dict(wolf=[('gallop', 1, 'Gallop'), ('walk', 1, 'Walk'), ('leap', 0, 'Gallop_Jump'), ('bite', 0, 'Attack'), ('look', 1, 'Idle_2'), ('sniff', 1, 'Idle_2_HeadLow')],
    stag=[('gallop', 1, 'Gallop'), ('walk', 1, 'Walk'), ('leap', 0, 'Gallop_Jump'), ('butt', 0, 'Attack_Headbutt'), ('look', 1, 'Idle_2'), ('sniff', 1, 'Idle_Headlow')], horse=[('gallop', 1, 'Gallop'), ('walk', 1, 'Walk'), ('leap', 0, 'Gallop_Jump'), ('look', 1, 'Idle_2')])
FAR = 1.35      # these bodies reach further in a gallop than those they come from
CLIPS['raven'] = [('fly', 1, 'Fly'), ('glide', 1, 'Glide'), ('bank', 1, 'Bank Turn'), ('call', 0, 'Call')]; CLIPS['phoenix'] = CLIPS['raven'][:3] + [('strike', 0, 'Dive and Strike')]
FROM = dict(raven='raven', phoenix='eagle', wolf='wolf', stag='stag', horse='deer')
USED = {c[2] for k in CLIPS.values() for c in k} | {'Idle'}
def matrix(q): x, y, z, w = np.moveaxis(q, -1, 0); return np.stack([np.stack([1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], -1), np.stack([2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], -1), np.stack([2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)], -1)], -2)
def quat(m):
    from scipy.spatial.transform import Rotation; return Rotation.from_matrix(m).as_quat()

def take(path, name):
    b = open(path, 'rb').read(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); d = b[28 + n:]; nodes = j['nodes']; par = {c: i for i, q in enumerate(nodes) for c in q.get('children', [])}
    def acc(i): a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; c = {'VEC4': 4, 'VEC3': 3, 'SCALAR': 1}[a['type']]; t = np.dtype({5126: '<f4', 5122: '<i2', 5120: 'i1', 5121: 'u1', 5123: '<u2'}[a['componentType']]); o = np.ndarray((a['count'], c), t, d, v.get('byteOffset', 0) + a.get('byteOffset', 0), (v.get('byteStride', c * t.itemsize), t.itemsize)).astype(float); return o / {5122: 32767, 5120: 127}[a['componentType']] if a.get('normalized') else o
    order = []; stack = [i for i in range(len(nodes)) if i not in par]
    while stack: i = stack.pop(); order.append(i); stack += nodes[i].get('children', [])
    joints = j['skins'][0]['joints']; out = dict(names=np.array([nodes[i]['name'] for i in joints])); ibm = j['accessors'][j['skins'][0]['inverseBindMatrices']]; v = j['bufferViews'][ibm['bufferView']]; I = np.ndarray((ibm['count'], 16), '<f4', d, v.get('byteOffset', 0) + ibm.get('byteOffset', 0), (v.get('byteStride', 64), 4)).reshape(-1, 4, 4).transpose(0, 2, 1).astype(float); R0 = np.linalg.inv(I)
    def world(at):      # at: node -> {path: values of all frames}
        F = max([len(x) for q in at.values() for x in q.values()] + [1]); W = {}
        for i in order:
            q = nodes[i]; g = at.get(i, {}); t = np.broadcast_to(g.get('translation', np.array(q.get('translation', [0, 0, 0]), float)), (F, 3)); r = np.broadcast_to(g.get('rotation', np.array(q.get('rotation', [0, 0, 0, 1]), float)), (F, 4)); s = np.broadcast_to(g.get('scale', np.array(q.get('scale', [1, 1, 1]), float)), (F, 3)); M = np.zeros((F, 4, 4)); M[:, 3, 3] = 1; M[:, :3, :3] = matrix(unit(r)) * s[:, None]; M[:, :3, 3] = t
            if 'matrix' in q: M = np.broadcast_to(np.array(q['matrix'], float).reshape(4, 4).T, (F, 4, 4))
            W[i] = W[par[i]] @ M if i in par else M
        return np.stack([W[i] for i in joints], 1)
    mesh = next(i for i, q in enumerate(nodes) if 'skin' in q); flip = np.diag([-1., 1, 1])
    def keep(W): p = W[..., :3, 3] * [-1, 1, 1]; r = W[..., :3, :3]; r = r / np.linalg.norm(r, axis=-2, keepdims=True); return p.astype(np.float32), (flip @ r @ flip).astype(np.float32)
    # the resting body: seen as the joints stand in the skin, turned the way the joints stand in the world
    some = world({})
    for a in j['animations']:
        if a['name'] not in USED: continue
        end = max(j['accessors'][s['input']]['max'][0] for s in a['samplers']); start = min(j['accessors'][s['input']]['min'][0] for s in a['samplers']); at = {}; off = max(np.abs(x[0] - x[-1]).max() for c in a['channels'] if c['target']['path'] == 'rotation' for x in [acc(a['samplers'][c['sampler']]['output'])]); gap = 1 / 24 if off > .02 and a['name'] in ('Gallop', 'Walk', 'Idle', 'Idle_2', 'Idle_Headlow', 'Idle_2_HeadLow', 'Eating') else 0     # some come round without their first picture standing at the end again
        F = max(2, int(round((end + gap - start) * FPS)) + 1); T = np.linspace(start, end + gap, F)
        for c in a['channels']:
            s = a['samplers'][c['sampler']]; t, x = acc(s['input'])[:, 0], acc(s['output'])
            if s.get('interpolation') == 'CUBICSPLINE': x = x[1::3]
            if c['target']['path'] == 'rotation':
                for i in range(1, len(x)):
                    if x[i] @ x[i - 1] < 0: x[i] *= -1
            if gap: t = np.append(t, end + gap); x = np.concatenate([x, x[:1] * (-1 if c['target']['path'] == 'rotation' and x[0] @ x[-1] < 0 else 1)])
            if s.get('interpolation') == 'STEP': y = x[np.clip(np.searchsorted(t, T, 'right') - 1, 0, len(t) - 1)]
            else: y = np.stack([np.interp(T, t, x[:, i]) for i in range(x.shape[1])], 1)
            at.setdefault(c['target']['node'], {})[c['target']['path']] = y
        out[a['name'] + ':p'], out[a['name'] + ':r'] = keep(np.broadcast_to(world(at), (F, len(joints), 4, 4)))
    # the bind pose in the world: the skin's points reach the world through joint * inverse bind, so a resting joint is the bind matrix turned as the whole is
    S = np.linalg.norm(some[0, 0, :3, 0]) / np.linalg.norm(R0[0, :3, 0]); up = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float); G = np.eye(4); G[:3, :3] = up * S; rest = (G @ R0)[None]; out['rest_p'], out['rest_r'] = (x[0] for x in keep(rest)); i = list(out['names']).index('IKBackLeg.L' if 'IKBackLeg.L' in out['names'] else 'Chest'); out['rest_p'] = out['rest_p'] + out['Idle:p'][0, i] - out['rest_p'][i]; os.makedirs(f'{HERE}/moves', exist_ok=True); np.savez_compressed(f'{HERE}/moves/{name}.npz', **out); print(name, len(joints), 'joints', 'size', {k[:-2]: len(v) for k, v in out.items() if k.endswith(':p')})

def turn(a, b):
    a, b = unit(a), unit(b); v = np.cross(a, b); c = np.clip((a * b).sum(-1), -.999, 1); K = np.zeros((*c.shape, 3, 3)); K[..., 0, 1], K[..., 0, 2], K[..., 1, 2] = -v[..., 2], v[..., 1], -v[..., 0]; K[..., 1, 0], K[..., 2, 0], K[..., 2, 1] = v[..., 2], -v[..., 1], v[..., 0]; return np.eye(3) + K + K @ K / (1 + c)[..., None, None]
def part(m, f):
    """Some of a turn."""
    from scipy.spatial.transform import Rotation; return Rotation.from_rotvec(Rotation.from_matrix(m).as_rotvec() * f).as_matrix()
def reach(a, goal, l1, l2, ahead):
    """Two bones from a to goal: where the joint between them goes. ahead: which way it bends."""
    d = goal - a; L = np.linalg.norm(d, axis=1); m = np.minimum(L, (l1 + l2) * .9985); u = d / L[:, None]; goal = a + u * m[:, None]; x = (l1 * l1 - l2 * l2 + m * m) / (2 * m); h = np.sqrt(np.maximum(l1 * l1 - x * x, 0)); side = ahead - u * (u * ahead).sum(1)[:, None]; return a + u * x[:, None] + unit(side) * h[:, None], goal

def lay_bird(folder, kind):
    """A bird has the same wings as the one it learns from, stretched out in the same way, so each bone turns as its bone does; the trunk from how that one glides."""
    b = open(f'{folder}/{kind}.obfig', 'rb').read(); n, ni, nb, _ = struct.unpack('<4I', b[4:20]); end = 44 + n * 32 + ni * 2 + nb * 32; b = b[:end]; o = end - nb * 32; names = [b[o + i * 32:o + i * 32 + 16].split(b'\0')[0].decode() for i in range(nb)]; par = [struct.unpack('<i', b[o + i * 32 + 16:o + i * 32 + 20])[0] for i in range(nb)]
    z = np.load(f'{HERE}/moves/{FROM[kind]}.npz'); N = {str(q): i for i, q in enumerate(z['names'])}; R0, glide = z['rest_r'].astype(float), z['Glide:r'].astype(float)[0]; out = []; wide = abs(z['rest_p'][N['LeftWingHand_End']][0]); still = z['Glide:p'].astype(float)[:, N['Chest']].mean(0)
    trunk = dict(chest='Chest', neck='Neck1', crest='Neck2', head='Head', tail1='Tail1', tail2='Tail1', tail3='Tail1_End'); wing = dict(arm='WingUpper', fore='WingFore', hand='WingHand', tip='Primaries4_End')
    for name, rounds, there in CLIPS[kind]:
        P, R = z[there + ':p'].astype(float), z[there + ':r'].astype(float); secs = (len(P) - 1) / FPS; keep_ = np.unique(np.round(np.linspace(0, len(P) - 1, int(secs * 30) + 1)).astype(int)); P, R = P[keep_], R[keep_]; W = np.zeros((len(P), nb, 3, 3))
        for i, q in enumerate(names):
            if q in trunk: W[:, i] = R[:, N[trunk[q]]] @ glide[N[trunk[q]]].T
            else: k = N[('Left' if q[-1] == 'L' else 'Right') + wing[q[:-1]]]; W[:, i] = R[:, k] @ R0[k].T
        if name == 'call': W = W[:, :1].swapaxes(-1, -2) @ W     # it calls in the air, not from a branch
        T = np.stack([W[:, i] if par[i] < 0 else np.swapaxes(W[:, par[i]], -1, -2) @ W[:, i] for i in range(nb)], 1); q = quat(T.reshape(-1, 3, 3)).reshape(len(P), nb, 4)
        for f in range(1, len(P)): q[f] *= np.where((q[f] * q[f - 1]).sum(1) < 0, -1, 1)[:, None]
        root = (P[:, N['Chest']] - (still if name != 'strike' else P[:1, N['Chest']])) * .8 / wide; root *= [1, 1, 0] if name != 'strike' else [0, 0, 0]; out.append((name, rounds, 0., secs, root, q)); print(f'  {kind} {name}: {len(P)} frames in {secs:.2f} s, sways {np.ptp(root, 0).round(2)}, wing tip turns {np.degrees(np.ptp([np.arctan2(w[1, 0], w[0, 0]) for w in W[:, names.index("handL")]])).round()} degrees')
    store(folder, kind, b, out)

def store(folder, kind, b, out):
    with open(f'{folder}/{kind}.obfig', 'wb') as f:
        f.write(b + struct.pack('<4sI', b'OBM1', len(out)))
        for name, rounds, far, secs, root, q in out: f.write(struct.pack('<16sIIff', name.encode(), len(q), rounds, far, secs)); f.write(np.round(np.clip(root, -3, 3) * 10000).astype('<i2').tobytes()); f.write(np.round(q * 32767).astype('<i2').tobytes())

def lay(folder, kind):
    b = open(f'{folder}/{kind}.obfig', 'rb').read(); n, ni, nb, _ = struct.unpack('<4I', b[4:20]); end = 44 + n * 32 + ni * 2 + nb * 32; b = b[:end]; o = end - nb * 32; bones = [(b[o + i * 32:o + i * 32 + 16].split(b'\0')[0].decode(), *struct.unpack('<i3f', b[o + i * 32 + 16:o + i * 32 + 32])) for i in range(nb)]; names = [q[0] for q in bones]; par = [q[1] for q in bones]; rest = np.array([q[2:] for q in bones]); at = {q: i for i, q in enumerate(names)}
    z = np.load(f'{HERE}/moves/{FROM[kind]}.npz'); N = {str(q): i for i, q in enumerate(z['names'])}; P0, R0 = z['rest_p'].astype(float), z['rest_r'].astype(float); dog = kind == 'wolf'; out = []
    trunk = dict(pelvis='Back', spine='Torso', chest='Torso2', neck='Neck1', crest='Neck3', head='Head', tail1='Tail1', tail2='Tail3' if dog else 'Tail2', tail3='Tail6' if dog else 'Tail3'); floor0 = None
    for name, rounds, there in CLIPS[kind]:
        P, R = z[there + ':p'].astype(float), z[there + ':r'].astype(float); secs = (len(P) - 1) / FPS; step_ = 1 if name in ('gallop', 'leap', 'bite', 'butt') else 6 if name in ('look', 'sniff') else 2; keep_ = np.unique(np.round(np.linspace(0, len(P) - 1, (len(P) - 1) // step_ + 1)).astype(int)); P, R = P[keep_], R[keep_]; F = len(P); more = FAR if name == 'gallop' else 1; D = R @ np.swapaxes(R0, -1, -2)[None]; W = np.tile(np.eye(3), (F, nb, 1, 1)); Q = np.zeros((F, nb, 3))
        size = {}
        for s in 'LR': size['f' + s] = np.linalg.norm(rest[at['fore' + s]] - rest[at['toe' + s]]) + (np.linalg.norm(rest[at['arm' + s]] - rest[at['fore' + s]]) if dog else 0)
        hip0, hock0 = P0[N['BackLeg.L']], P0[N['IKBackLeg.L']]; mine = lambda q: rest[at[q]]; k = (mine('thighL')[1] - mine('heelL')[1]) / (hip0[1] - hock0[1]); Q[:, 0] = rest[0] + (P[:, N['Back']] - P0[N['Back']]) * k * [0, 1, 1]
        for q, src in trunk.items():
            if q in at: W[:, at[q]] = D[:, N[src]]
        W[:, at['jaw']] = W[:, at['head']]
        for s in 'LR': W[:, at['ear' + s]] = D[:, N['Ear2.' + s]] if 'Ear2.L' in N else W[:, at['head']]
        def place(i): Q[:, i] = Q[:, par[i]] + np.einsum('fij,j->fi', W[:, par[i]], rest[i] - rest[par[i]])
        for i in range(1, nb):
            if names[i][-1] not in 'LR' or names[i][:3] == 'ear': place(i)
        ahead = np.tile([0., 0, 1], (F, 1))
        grip = {x + s: np.zeros(F) for x in ('toe', 'heel') for s in 'LR'}; pelvis = Q.copy()
        for turn_ in range(6 if rounds and name in ('gallop', 'walk') else 1):
            Q[:] = pelvis
            for s in 'LR':
                J = lambda q: P[:, N[f'{q}.{s}']]; J0 = lambda q: P0[N[f'{q}.{s}']]; I = lambda q: at[q + s]; L = lambda a, b: np.linalg.norm(rest[I(a)] - rest[I(b)]); flat = np.array([0., 1, 1]); dirs = lambda a, b: unit((b - a) * flat)
                # the hind leg: hip, knee, hock, fetlock, hoof
                i = I('thigh'); W[:, i] = W[:, 0]; place(i); hip = Q[:, i]; kk = (L('thigh', 'shin') + L('shin', 'hock') + L('hock', 'heel')) / sum(np.linalg.norm(a - b) for a, b in ((J0('BackLeg'), J0('BackUpperLeg')), (J0('BackUpperLeg'), J0('BackLowerLeg')), (J0('BackLowerLeg'), J0('IKBackLeg')))); foot = hip + (J('IKBackLeg') - J('BackLeg')) * flat * kk; foot[:, 2] += (rest[I('heel')] - rest[I('thigh')])[2] - (J0('IKBackLeg') - J0('BackLeg'))[2] * kk; foot[:, 2] += (foot[:, 2] - foot[:, 2].mean()) * (more - 1) + grip['heel' + s]; shank = dirs(J('BackLowerLeg'), J('IKBackLeg')); hock = foot - shank * L('hock', 'heel'); knee, hock = reach(hip, hock, L('thigh', 'shin'), L('shin', 'hock'), ahead); foot = hock + unit(foot - hock) * L('hock', 'heel')
                d0 = lambda a, b: np.tile(rest[I(b)] - rest[I(a)], (F, 1)); W[:, I('thigh')] = turn(d0('thigh', 'shin'), knee - hip); W[:, I('shin')] = turn(d0('shin', 'hock'), hock - knee); W[:, I('hock')] = turn(d0('hock', 'heel'), foot - hock); W[:, I('heel')] = D[:, N[f'IKBackLeg.{s}']]; [place(I(q)) for q in ('shin', 'hock', 'heel')]
                # the fore leg: the shoulder blade gives a little, then shoulder, elbow, knee, fetlock, hoof
                swing = turn(np.tile((J0('IKFrontLeg') - J0('FrontUpperLeg')) * flat, (F, 1)), (J('IKFrontLeg') - J('FrontUpperLeg')) * flat); chest = W[:, at['chest']]; i = I('scap'); W[:, i] = part(swing, .16) @ chest; place(i); i = I('arm'); W[:, i] = (turn(d0('arm', 'fore'), np.einsum('fij,fj->fi', part(turn(np.tile(J0('FrontLowerLeg') - J0('FrontUpperLeg'), (F, 1)), J('FrontLowerLeg') - J('FrontUpperLeg')), .8), d0('arm', 'fore'))) if dog else part(swing, .34) @ chest); place(i); i = I('fore'); place(i); elbow = Q[:, i]
                kk = (L('fore', 'mid') + L('mid', 'toe') + (L('arm', 'fore') * .6 if dog else 0)) / sum(np.linalg.norm(a - b) for a, b in ((J0('FrontUpperLeg'), J0('FrontLowerLeg')), (J0('FrontLowerLeg'), J0('IKFrontLeg')))); base = Q[:, I('arm')] * [1, 0, 1] + [0, rest[I('toe')][1], 0]; lift = (J('IKFrontLeg') - J0('IKFrontLeg')) * flat * kk; foot = rest[I('toe')] + lift; foot[:, 2] += (foot[:, 2] - foot[:, 2].mean()) * (more - 1) + grip['toe' + s]; knee, foot = reach(elbow, foot, L('fore', 'mid'), L('mid', 'toe'), ahead); W[:, I('fore')] = turn(d0('fore', 'mid'), knee - elbow); W[:, I('mid')] = turn(d0('mid', 'toe'), foot - knee); W[:, I('toe')] = D[:, N[f'IKFrontLeg.{s}']]; [place(I(q)) for q in ('mid', 'toe')]
            # the floor: the lowest hoof or paw of all pictures stands on it
            low = 9; feet = {}
            for x in ('toeL', 'toeR', 'heelL', 'heelR'): k_ = at[x]; feet[x] = np.minimum(*[(Q[:, k_] + np.einsum('fij,j->fi', W[:, k_], np.array([0, -rest[k_][1], dz])))[:, 1] for dz in (-.005, .05)]); low = min(low, feet[x].min())
            Q[..., 1] -= low
            # how far the ground goes by under it in one round: the speed of whichever foot is down
            far = 0
            if rounds and name in ('gallop', 'walk'):
                # while a foot carries weight it stays where it is on the ground, so all of them go back at one speed; in the air it makes up for that
                v = []; held = {}
                for q in feet:
                    zz = Q[:-1, at[q], 2]; h_ = feet[q][:-1] - feet[q].min(); g = (np.roll(zz, -1) - np.roll(zz, 1)) / 2 * (F - 1) / secs; held[q] = (h_ < (.045 if name == 'gallop' else .03)) & (g < .2); v += list(-g[held[q]])
                speed = float(np.mean(v)); far = speed * secs
                for q, on in held.items():
                    n_ = F - 1
                    if not on.any() or on.all(): continue
                    k0 = next(i for i in range(n_) if on[i] and not on[i - 1]); idx = (k0 + np.arange(n_)) % n_; run = on[idx]; end_ = int(np.argmin(run)) if not run.all() else n_; zz = Q[:-1, at[q], 2][idx]; line = -speed * secs / n_ * np.arange(end_); fix = np.zeros(n_); fix[:end_] = line + (zz[:end_] - line).mean() - zz[:end_]; a_, b_ = fix[end_ - 1], fix[0]; u_ = np.arange(1, n_ - end_ + 1) / (n_ - end_ + 1); fix[end_:] = a_ + (b_ - a_) * (3 * u_ ** 2 - 2 * u_ ** 3); out_ = np.zeros(F); out_[idx] = fix; out_[-1] = out_[0]; grip[q] = grip[q] + .8 * out_
        if name == 'gallop':    # these are heavier: they hang in the air half as high
            air = np.min([feet[x] - low for x in feet], 0)[:-1]; air = np.fft.ifft(np.fft.fft(air) * np.exp(-.5 * (np.fft.fftfreq(F - 1) * (F - 1) / 4) ** 2)).real; Q[..., 1] -= np.append(air, air[0])[:, None] * (.8 if kind == 'horse' else .72); Q[..., 1] -= min(np.min([feet[x] - low for x in feet], 0) - np.append(air, air[0]) * (.8 if kind == 'horse' else .72))
        T = np.stack([W[:, i] if par[i] < 0 else np.swapaxes(W[:, par[i]], -1, -2) @ W[:, i] for i in range(nb)], 1); q = quat(T.reshape(-1, 3, 3)).reshape(F, nb, 4)
        for f in range(1, F): q[f] *= np.where((q[f] * q[f - 1]).sum(1) < 0, -1, 1)[:, None]
        out.append((name, rounds, far, secs, Q[:, 0] - rest[0], q)); print(f'  {kind} {name}: {F} frames in {secs:.2f} s, goes {far:.2f} m, was {low:.2f} off the floor')
    store(folder, kind, b, out)

if __name__ == '__main__':
    if sys.argv[1] == 'take': take(sys.argv[2], sys.argv[3])
    else:
        for n in sys.argv[2:]: (lay_bird if n in ('raven', 'phoenix') else lay)(sys.argv[1], n)
