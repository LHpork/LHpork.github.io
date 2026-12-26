"""Renders pictures of a built level, with its real lamps. view.py <build dir> <texture dir> <out prefix> <mains|emergency> room:yaw[:x,y,z][:pitch] ..."""
import math, os, pickle, sys
import numpy as np
import kit, scene, lights
from facility import *
def main(b, tex, out, state, *views):
    kit.sheet(os.path.join(tex, 'decals.json')); L = pickle.load(open(os.path.join(b, 'level.pkl'), 'rb')); rooms = {r['name']: r for r in L.R}; size = tuple(int(x) for x in os.environ.get('SIZE', '960x540').split('x')); s = scene.reset(int(os.environ.get('SPP', '16')), size, int(os.environ.get('THREADS', '0'))); s.view_settings.exposure = float(os.environ.get('EXP', '0')); mats = [scene.material(tex, i) for i in range(16)]; dm = scene.decal_material(tex); want = set(); on = (1, 3) if state == 'mains' else (2, 3)
    for v in views:
        r = rooms[v.split(':')[0]]; want.add(r['id']); n1 = [h['other'] for h in r['holes']]; want.update(n1); [want.update(h['other'] for h in L.R[i]['holes']) for i in n1]
    want.discard(-1); [scene.add(L.R[i]['name'], L.mesh[i], mats, dm, on) for i in want]; d = dict(L.d); d['lights'] = [l for l in L.d['lights'] if l['room'] in want]; lights.place(d, ('Mains' if state == 'mains' else 'Emergency', 'Always'))
    for w in L.d['water']: m = Mesh(); lo, hi = w['min'], w['max']; m.quad((lo[0], w['level'], lo[2]), (hi[0], w['level'], lo[2]), (hi[0], w['level'], hi[2]), (lo[0], w['level'], hi[2]), M('steel', 0x18302E), normal=(0, 1, 0)); scene.add('water', m, mats)
    for v in views:
        q = v.split(':'); r = rooms[q[0]]; a = math.radians(float(q[1])); lo, hi = np.array(r['min']), np.array(r['max']); p = np.array([float(x) for x in q[2].split(',')]) if len(q) > 2 and q[2] else (lo + hi) / 2 * (1, 0, 1) + (0, lo[1] + 1.25, 0) - np.array((math.sin(a), 0, math.cos(a))) * (np.abs(np.array((math.sin(a), 0, math.cos(a)))) @ (hi - lo) / 2 - .5); t = math.radians(float(q[3])) if len(q) > 3 else -.06; scene.camera(p, p + np.array((math.sin(a) * math.cos(t), math.sin(t), math.cos(a) * math.cos(t))), 88); scene.shoot(f'{out}{q[0]}_{state}_{int(float(q[1]))}.png')
main(*sys.argv[1:])
