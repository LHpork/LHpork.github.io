"""Builds a whole level for the eye out of the plan that the game exports (outbreak-cli export site09 site09.json).

  facility.py build <level.json> <texture dir> <out dir>    rooms, light map charts, a cache for the other steps
Every room becomes one mesh (what stands still in it) and one of decals. Rooms are the unit in which the game shows and hides things."""
import json, math, os, pickle, sys
import numpy as np
from kit import *
import kit, props
from growths import vines, blob, smooth
pi = math.pi; WALL = .2
class Band:
    """A strip of wall. to: its top (metres, or below 0: from the ceiling). wide: the width of its panels, 0 for none. deep: how far the seams go in."""
    def __init__(s, to, mat, wide=0, tall=0, deep=.012): s.to, s.mat, s.wide, s.tall, s.deep = to, P[mat] if isinstance(mat, str) else mat, wide, tall, deep
class Style:
    def __init__(s, bands, floor, ceiling, floor_tile=0, ceil_tile=0, skirt='charcoal', stripe=None, stripe_at=1.15, cornice='dark', rib=0, rib_mat='slab', conduit=0): s.__dict__.update(locals())
B = Band
STYLE = dict(
    Intake=Style([B(1.2, 'deep', 1.2, 0, .016), B(4.2, 'concrete', 2.4, 1.5, .014), B(99, 'slab', 2.4, 2.4, .014)], 'floor', 'corrdark', 3.0, 0, stripe='amber', stripe_at=1.2, conduit=2),
    Office=Style([B(.95, 'blue', 1.0, 0, .008), B(99, 'plaster')], 'rubber', 'ceiling', 0, 1.2, stripe='wooddark', stripe_at=.97, cornice='light', conduit=1),
    Corridor=Style([B(1.1, 'deep', 1.4, 0, .010), B(99, 'plaster', 2.8, 0, .010)], 'floor', 'grey', 2.0, 1.4, stripe='amber', stripe_at=1.13, conduit=2),
    Lab=Style([B(2.2, 'tile'), B(99, 'white', 1.6, 0, .010)], M('plastic', 0x5F7276), 'ceiling', 1.6, 1.2, skirt='dark', stripe='teal', stripe_at=2.22, cornice='light'),
    Cold=Style([B(99, 'white', 1.2, 0, .020)], M('tread', 0x9FB4BC), 'white', 0, 1.2, skirt='steel', stripe='cyan', stripe_at=1.3, cornice='steel'),
    Overgrown=Style([B(2.2, 'tiledark'), B(99, 'plaster')], 'floordark', 'corrdark', 0, 0, skirt='dark', stripe='teal', stripe_at=2.22, rib=3.5),
    Containment=Style([B(1.3, 'charcoal', 1.5, 0, .02), B(3.2, 'dark', 1.5, 1.9, .02), B(99, 'slab', 3.0, 2.2, .016)], 'floordark', 'corrdark', 2.4, 0, stripe='red', stripe_at=1.3, conduit=1),
    Cell=Style([B(1.4, 'cyan', .9, .7, .03), B(99, 'plaster')], 'floordark', 'slab', 0, 0, skirt='dark', stripe=None, cornice='dark'),
    Tunnel=Style([B(.5, 'wet'), B(99, 'slab', 2.4, 0, .02)], 'wet', 'slab', 0, 2.4, skirt=None, stripe=None, cornice=None, rib=2.4, rib_mat='wet', conduit=1),
    Duct=Style([B(99, M('steel', 0x6A7276), 1.2, 0, .012)], M('steel', 0x6A7276), M('steel', 0x6A7276), 1.2, 1.2, skirt=None, stripe=None, cornice=None, rib=1.2, rib_mat='iron'),
    Reactor=Style([B(3.0, 'slab', 2.75, 1.5, .02), B(3.6, 'teal', 2.75, 0, .012), B(99, 'concrete', 2.75, 2.2, .018)], 'wet', 'corrdark', 0, 0, skirt=None, stripe=None, rib=5.5, rib_mat='slab', conduit=0),
    Industrial=Style([B(1.3, 'dark', 1.6, 0, .014), B(99, 'corr')], 'floor', 'corrdark', 2.4, 0, stripe='yellow', stripe_at=1.32, conduit=2),
    Freight=Style([B(1.6, 'concrete', 3.0, 0, .02), B(99, 'corr')], 'floor', 'corrdark', 4.0, 0, stripe='yellow', stripe_at=1.62, rib=4.8, rib_mat='iron', conduit=1),
    Gym=Style([B(1.3, 'blue', 1.2, 0, .02), B(99, 'plaster', 2.4, 0, .01)], 'rubber', 'corrdark', 0, 0, stripe='orange', stripe_at=1.32, conduit=1),
    # what lies below
    Ward=Style([B(1.25, M('plastic', 0x6F9A92), 1.2, 0, .008), B(99, M('plaster', 0xB4B7A8), 2.4, 0, .008)], M('plastic', 0x66797A), 'ceiling', 1.2, 1.2, skirt='dark', stripe='wood', stripe_at=1.27, cornice='light'),
    Relay=Style([B(1.5, 'charcoal', 1.0, 0, .016), B(3.4, M('paint', 0x55636A), 1.5, 1.7, .016), B(99, 'corr')], 'tread', 'corrdark', 1.5, 0, stripe='orange', stripe_at=1.52, conduit=2),
    Garden=Style([B(.9, 'wet'), B(3.2, M('tile', 0x6E8A78)), B(99, M('paint', 0x3C4E46), 1.6, 1.6, .016)], 'wet', 'corrdark', 0, 0, skirt=None, stripe='rust', stripe_at=3.2, rib=3.2, rib_mat='iron', conduit=1),
    Quarters=Style([B(1.0, M('wood', 0x6E5440), .8, 0, .010), B(99, M('plaster', 0xB9A98C))], M('fabric', 0x4E5348), 'ceiling', 0, 1.2, skirt='wooddark', stripe='wooddark', stripe_at=1.02, cornice='light'),
    Core=Style([B(6.0, 'slab', 3.0, 1.5, .03), B(12.0, 'dark', 3.0, 3.0, .024), B(18.0, 'slab', 3.0, 3.0, .03), B(99, 'charcoal', 3.0, 3.0, .024)], 'wet', 'corrdark', 0, 0, skirt=None, stripe=None, rib=6.0, rib_mat='slab', conduit=0))
# ---- Sector 12: every part of it has its own colours
SECTOR = dict(
    HALL=Style([B(1.0, M('wood', 0x7A5A3C), .9, 0, .012), B(4.4, M('plaster', 0xC2AE88), 2.4, 0, .008), B(99, M('plaster', 0x8E9A94), 2.4, 2.2, .012)], M('tile', 0x8F8876), 'ceiling', 1.2, 1.4, skirt='wooddark', stripe='brass', stripe_at=1.02, cornice='wooddark', rib=4.5, rib_mat='wooddark'),
    CAFE=Style([B(1.2, M('tile', 0xB4503C)), B(99, M('plaster', 0xD2BE94))], M('tile', 0xA89E88), 'ceiling', .6, 1.2, skirt='dark', stripe='wood', stripe_at=1.22, cornice='wood'),
    KITCHEN=Style([B(2.0, M('tile', 0xC8CEC8)), B(99, 'white', 1.6, 0, .010)], M('tile', 0x6E7674), 'ceiling', .8, 1.2, skirt='steel', stripe='steel', stripe_at=2.02, cornice='steel'),
    REC=Style([B(1.5, M('wood', 0x8A6642), 1.6, 0, .014), B(5.4, M('plaster', 0xA8B4A6), 3.0, 0, .010), B(99, 'corrdark')], 'wood', 'corrdark', 0, 0, skirt='wooddark', stripe='orange', stripe_at=1.54, rib=4.4, rib_mat='iron', conduit=1),
    LAUNDRY=Style([B(1.6, M('tile', 0x7FB0B4)), B(99, M('plaster', 0xBCC8C4))], M('tile', 0x5A7478), 'ceiling', .8, 1.2, skirt='dark', stripe='white', stripe_at=1.62, cornice='light', conduit=2),
    LINEN=Style([B(99, M('wood', 0x8C7458), .7, 0, .010)], M('wood', 0x5E4836), 'plaster', 0, 0, skirt='wooddark', stripe=None, cornice='wooddark'),
    MEDICAL=Style([B(1.3, M('plastic', 0x5E9C8E), 1.2, 0, .008), B(99, M('plaster', 0xC6CCC0))], M('plastic', 0x7C8E8A), 'ceiling', 1.2, 1.2, skirt='dark', stripe='red', stripe_at=1.32, cornice='light'),
    ARCHIVE=Style([B(2.6, M('wood', 0x54402E), 1.0, 0, .014), B(99, M('plaster', 0x6C7A66), 2.0, 0, .008)], M('fabric', 0x4A3230), M('wood', 0x3E3026), 0, 1.6, skirt='wooddark', stripe='brass', stripe_at=2.62, cornice='wooddark'),
    SEC=Style([B(99, M('wood', 0x3E2E22), .9, 0, .014)], M('fabric', 0x5A2A28), M('wood', 0x35281E), 0, 1.2, skirt='wooddark', stripe='brass', stripe_at=1.3, cornice='wooddark'),
    DCOR=Style([B(1.0, M('wood', 0x7A5E46), .8, 0, .010), B(99, M('plaster', 0xB8A98E))], M('fabric', 0x6E3C34), 'ceiling', 0, 1.2, skirt='wooddark', stripe='wooddark', stripe_at=1.02, cornice='light'),
    DORM1=Style([B(1.0, M('wood', 0x6E5440), .8, 0, .010), B(99, M('plaster', 0x8FA3AC))], M('fabric', 0x44545E), 'ceiling', 0, 1.2, skirt='wooddark', stripe='wooddark', stripe_at=1.02, cornice='light'),
    DORM2=Style([B(1.0, M('wood', 0x6E5440), .8, 0, .010), B(99, M('plaster', 0xB0927E))], M('fabric', 0x5E4A3E), 'ceiling', 0, 1.2, skirt='wooddark', stripe='wooddark', stripe_at=1.02, cornice='light'),
    DORMB=Style([B(1.1, M('paint', 0xC79A3A), 1.0, 0, .008), B(99, M('plaster', 0x86B0B6))], M('fabric', 0x4E7A56), 'ceiling', 0, 1.2, skirt='light', stripe='red', stripe_at=1.12, cornice='light'),
    BATH=Style([B(2.0, M('tile', 0x9CC0B4)), B(99, M('plaster', 0xC4C8BC))], M('tile', 0x4E6862), 'ceiling', .6, 1.2, skirt='dark', stripe='teal', stripe_at=2.02, cornice='light'),
    CLUB=Style([B(1.1, M('wood', 0x5A3E2C), .8, 0, .012), B(99, M('plaster', 0x6A8076))], M('fabric', 0x6A2E30), M('wood', 0x4A382A), 0, 1.4, skirt='wooddark', stripe='brass', stripe_at=1.12, cornice='wooddark'))
SIDES = {'West': (0, -1), 'East': (0, 1), 'South': (2, -1), 'North': (2, 1)}
def cut(rect, holes):
    """The parts of a rectangle that no hole covers."""
    out = [rect]
    for h in holes:
        nx = []
        for r in out:
            x0, y0, x1, y1 = max(r[0], h[0]), max(r[1], h[1]), min(r[2], h[2]), min(r[3], h[3])
            if x1 <= x0 + 1e-4 or y1 <= y0 + 1e-4: nx.append(r); continue
            nx += [q for q in ((r[0], r[1], x0, r[3]), (x1, r[1], r[2], r[3]), (x0, r[1], x1, y0), (x0, y1, x1, r[3])) if q[2] - q[0] > 1e-3 and q[3] - q[1] > 1e-3]
        out = nx
    return out
def steps(a, b, w):
    """Panel edges between a and b, about w apart, on a grid that starts in the middle."""
    if not w: return [a, b]
    n = max(1, round((b - a) / w)); return list(np.linspace(a, b, n + 1))
class Face:
    """A flat side of a room, drawn in its own metres: u along, v up. All of it shares one chart."""
    def __init__(s, m, origin, u, v, n, w, h, fine=1.0): s.m, s.o, s.u, s.v, s.n, s.w, s.h = m, np.asarray(origin, float), np.asarray(u, float), np.asarray(v, float), np.asarray(n, float), w, h; s.ch = m.chart_of(w, h, fine); s.good = np.cross(s.u, s.v) @ s.n > 0
    def at(s, a, b, d=0): return s.o + s.u * a + s.v * b + s.n * d
    def poly(s, pts, mat, nrm=None): p = [s.at(*q) for q in pts]; k = len(p); uv = np.stack([[q[0] + s.o @ s.u, q[1] + s.o @ s.v] for q in pts]); st = np.clip([[q[0], q[1]] for q in pts], 0, (s.w, s.h)); idx = np.array([(0, i, i + 1) for i in range(1, k - 1)]); s.m.add(p, s.n if nrm is None else nrm, s.u, uv, mat, s.ch, st, idx if s.good else idx[:, ::-1])
    def rect(s, x0, y0, x1, y1, mat, d=0): s.poly([(x0, y0, d), (x1, y0, d), (x1, y1, d), (x0, y1, d)], mat)
    def panel(s, x0, y0, x1, y1, mat, deep, edge=.014):
        """A plate with sloping edges down into the seam round it."""
        if deep <= 0 or x1 - x0 < .12 or y1 - y0 < .12: s.rect(x0, y0, x1, y1, mat); return
        e = edge; a, b, c, d = x0 + e, y0 + e, x1 - e, y1 - e; s.rect(a, b, c, d, mat)
        for q, t in (([(x0, y0, -deep), (x1, y0, -deep), (c, b, 0), (a, b, 0)], -s.v), ([(x1, y0, -deep), (x1, y1, -deep), (c, d, 0), (c, b, 0)], s.u), ([(x1, y1, -deep), (x0, y1, -deep), (a, d, 0), (c, d, 0)], s.v), ([(x0, y1, -deep), (x0, y0, -deep), (a, b, 0), (a, d, 0)], -s.u)): n = s.n * .75 + t * .66; s.poly(q, mat, [n, n, s.n, s.n])
class Level:
    def __init__(s, path, seed=1): s.d = json.load(open(path)); s.R = s.d['rooms']; s.mesh = [Mesh() for _ in s.R]; s.rng = np.random.default_rng(seed); s.protos = {}
    def build(s):
        for r in s.R: s.room(r)
        for o in s.d['solids']: s.solid(o)
        for i, p in enumerate(s.d['props']): s.prop(p, i)
        for l in s.d['lights']: s.light(l)
        for d in s.d['decals']: s.decal(d)
        for d in s.d['devices']: s.device(d)
        s.dirt(); return s
    # ---- the shell
    def room(s, r):
        m = s.mesh[r['id']]; lo, hi = np.array(r['min'], float), np.array(r['max'], float); own_ = SECTOR.get(r['name']) if s.d['id'] == 'sector12' else None; st = own_ or STYLE[r['style']]; H = hi[1] - lo[1]; m.fine = 1.0
        for side, (ax, sg) in SIDES.items():
            z = 2 - ax; L = hi[z] - lo[z]; o = lo.copy(); o[ax] = hi[ax] if sg > 0 else lo[ax]; n = np.zeros(3); n[ax] = -sg; u = np.zeros(3); u[z] = 1; f = Face(m, o, u, (0, 1, 0), n, L, H); hs = [(h['min'][z] - lo[z], h['min'][1] - lo[1], h['max'][z] - lo[z], h['max'][1] - lo[1]) for h in r['holes'] if h['side'] == side]; s.wall(r, f, st, hs); s.trims(r, f, st, hs, side)
            for h, q in zip([h for h in r['holes'] if h['side'] == side], hs): s.frame(r, f, q, h, st)
        F = Face(m, (lo[0], lo[1], lo[2]), (1, 0, 0), (0, 0, 1), (0, 1, 0), hi[0] - lo[0], hi[2] - lo[2]); C = Face(m, (lo[0], hi[1], lo[2]), (1, 0, 0), (0, 0, 1), (0, -1, 0), hi[0] - lo[0], hi[2] - lo[2], .6)
        surf = {'Wood': 'wood', 'Grating': 'tread', 'Metal': 'tread' if r['style'] != 'Duct' else st.floor, 'Rubber': st.floor if r['style'] in ('Ward', 'Relay') else 'rubber', 'Fabric': st.floor if r['style'] == 'Quarters' else 'cloth', 'Organic': 'growthdark', 'Plastic': st.floor, 'Ice': st.floor, 'WetConcrete': 'wet', 'Concrete': st.floor}[r['floor']]; surf = st.floor if own_ else surf; surf = 'wet' if r['name'] == 'PRE' else surf
        for f, mat, tile, side, deep in ((F, surf, st.floor_tile if r['floor'] not in ('Wood', 'Grating') else 0, 'Floor', .008), (C, st.ceiling, st.ceil_tile, 'Ceiling', .012)):
            mat = P[mat] if isinstance(mat, str) else mat; hs = [(h['min'][0] - lo[0], h['min'][2] - lo[2], h['max'][0] - lo[0], h['max'][2] - lo[2]) for h in r['holes'] if h['side'] == side]; X, Y = steps(0, f.w, tile), steps(0, f.h, tile)
            for i in range(len(X) - 1):
                for j in range(len(Y) - 1):
                    q = cut((X[i], Y[j], X[i + 1], Y[j + 1]), hs); shade = mat.of(s.rng.uniform(.9, 1.06)) if tile else mat
                    for c in q: f.panel(*c, shade, deep if tile and len(q) == 1 else 0)
            for h in hs: s.shaft(f, h, side)
    def wall(s, r, f, st, hs):
        y = 0
        for b in st.bands:
            t = min(f.h, b.to); 
            if t <= y + .02: continue
            if f.h - t < .35: t = f.h
            X, Y = steps(0, f.w, b.wide), steps(y, t, b.tall)
            for i in range(len(X) - 1):
                for j in range(len(Y) - 1):
                    q = cut((X[i], Y[j], X[i + 1], Y[j + 1]), hs); shade = b.mat.of(s.rng.uniform(.9, 1.06)) if b.wide else b.mat
                    for c in q: f.panel(*c, shade, b.deep if b.wide else 0)
            y = t
            if y >= f.h - .01: break
    def strip(s, f, y, h, d, mat, hs, bev=.005, grow=0):
        """A bar along the wall that stops at the openings."""
        for x0, y0, x1, y1 in cut((0, y, f.w, y + h), [(a - .09, b, c + .09, e + .09) for a, b, c, e in hs]):
            if x1 - x0 < .06 or y1 - y0 < h * .9: continue
            c = f.at((x0 + x1) / 2, (y0 + y1) / 2, d / 2 - .004); sz = np.abs(f.u) * (x1 - x0) + np.abs(f.v) * h + np.abs(f.n) * (d + .008); f.m.box(c, sz, P[mat] if isinstance(mat, str) else mat, bev, skip={0: 'xX', 2: 'zZ'}[int(np.argmax(np.abs(f.n)))][0 if f.n.sum() > 0 else 1])
    def trims(s, r, f, st, hs, side):
        m = f.m; f.m.fine = .6
        if st.skirt and r['style'] != 'Duct': s.strip(f, 0, .11, .018, st.skirt, hs)
        if st.stripe and f.h > st.stripe_at + .5: s.strip(f, st.stripe_at - .02, .045, .012, st.stripe, hs)
        if st.cornice: s.strip(f, f.h - .10, .10, .03, st.cornice, hs)
        if st.rib:
            n = max(1, round(f.w / st.rib)); w, d = (.22, .035) if r['style'] in ('Tunnel',) else (.05, .03) if r['style'] == 'Duct' else (.34, .05)
            for i in range(1, n):
                x = f.w * i / n
                if any(a - w / 2 - .1 < x < c + w / 2 + .1 for a, b, c, e in hs): continue
                sz = np.abs(f.u) * w + np.abs(f.v) * f.h + np.abs(f.n) * (d + .01); m.box(f.at(x, f.h / 2, d / 2 - .005), sz, P[st.rib_mat], .012, skip='yY')
        for k in range(st.conduit):
            y = f.h - .24 - k * .07
            if y < 2.0: continue
            for x0, y0, x1, y1 in cut((.05, y - .03, f.w - .05, y + .03), [(a - .12, b, c + .12, e + .12) for a, b, c, e in hs]):
                if x1 - x0 < .5 or y1 - y0 < .05: continue
                m.tube([f.at(x0, y, .028), f.at(x1, y, .028)], .016 if k else .022, P['steel' if k else 'dark'], 6); [m.box(f.at(x, y - .0, .014), np.abs(f.u) * .035 + np.abs(f.v) * .075 + np.abs(f.n) * .03, P['iron'], .004) for x in np.arange(x0 + .3, x1 - .2, 1.6)]
                if x1 - x0 > 2 and s.rng.random() < .6: x = s.rng.uniform(x0 + .6, x1 - .6); m.box(f.at(x, y - .02, .035), np.abs(f.u) * .22 + np.abs(f.v) * .28 + np.abs(f.n) * .07, P['grey'], .01); m.tube([f.at(x, y - .15, .03), f.at(x, y - .5 - .4 * k, .03)], .014, P['steel'], 6)
        m.fine = 1.0
    def frame(s, r, f, q, h, st):
        """The jamb of an opening and the frame round it."""
        x0, y0, x1, y1 = q; m = f.m; m.fine = .8; duct = r['style'] == 'Duct'; mat = P['iron' if duct or r['zone'] == 'Tunnels' else 'charcoal' if r['zone'] in ('Containment', 'Reactor', 'Extraction') else 'dark']; sill = y0 > .05
        for a, b, n in (((x0, y0), (x0, y1), f.u), ((x1, y0), (x1, y1), -f.u), ((x0, y1), (x1, y1), -f.v), ((x0, y0), (x1, y0), f.v)):
            floor = n is f.v and not sill; c = P['tread'] if floor else mat; m.quad(f.at(*a), f.at(*b), f.at(*b, -WALL), f.at(*a, -WALL), c, normal=n)
        w, d = (.05, .02) if duct else (.10, .035); e = np.abs(f.u), np.abs(f.v), np.abs(f.n); size = lambda a, b: e[0] * a + e[1] * b + e[2] * (d + .02); hh = min(y1 + w, f.h) - y1
        for x in (x0 - w / 2, x1 + w / 2):
            if -.01 < x - w / 2 and x + w / 2 < f.w + .01: m.box(f.at(x, (y0 + y1 + hh) / 2, d / 2 - .01), size(w, y1 - y0 + hh), mat, .008)
        if hh > .03: m.box(f.at((x0 + x1) / 2, y1 + hh / 2, d / 2 - .01), size(x1 - x0 + .002, hh), mat, .008)
        if sill and not duct: m.box(f.at((x0 + x1) / 2, y0 - .025, d / 2 - .01), size(x1 - x0 + w * 2, .05), mat, .008)
        if h['device'] >= 0 and not duct and s.d['devices'][h['device']]['kind'] in ('Shutter', 'BlastDoor'):
            [m.decal(f.at(x, (y0 + y1) / 2, d), y1 - y0 - .1, w * .9, 'hazard', f.n, f.u) for x in (x0 - w / 2, x1 + w / 2)]
            if hh > .08: m.box(f.at((x0 + x1) / 2, min(y1 + .2, f.h - .06), .03), size(.34, .11), P['black'], .01); m.box(f.at((x0 + x1) / 2, min(y1 + .2, f.h - .06), .065), e[0] * .28 + e[1] * .05 + e[2] * .02, Mat('plastic', 0xFFA030, 5, ALWAYS), .003)
        m.fine = 1.0
    def shaft(s, f, h, side):
        x0, y0, x1, y1 = h; m = f.m
        for a, b, n in (((x0, y0), (x0, y1), f.u), ((x1, y0), (x1, y1), -f.u), ((x0, y0), (x1, y0), f.v), ((x0, y1), (x1, y1), -f.v)): m.quad(f.at(*a), f.at(*b), f.at(*b, -WALL), f.at(*a, -WALL), P['iron'], normal=n)
        if side == 'Floor': [m.box(f.at(x, y, .004), (w, .012, d), P['yellow'], .003, skip='y') for x, y, w, d in (((x0 + x1) / 2, y0 - .05, x1 - x0 + .2, .1), ((x0 + x1) / 2, y1 + .05, x1 - x0 + .2, .1), (x0 - .05, (y0 + y1) / 2, .1, y1 - y0), (x1 + .05, (y0 + y1) / 2, .1, y1 - y0))]
    # ---- what else is solid
    def solid(s, o):
        k = o['role']; c = np.array(o['center'], float); h = np.array(o['half'], float)
        if k in ('wall', 'floor', 'ceiling', 'prop', 'device', 'hideaway', 'raft', 'sealed') or o['device'] >= 0: return
        m = s.mesh[max(0, o['room'])]; R = quat(o['rot']); q = Mesh(); q.fine = .7; size = h * 2; w, t, l = size; r = s.rng; long = 0 if w >= l else 2; L = max(w, l); T = min(w, l); X = np.eye(3)[long]; Z = np.eye(3)[2 - long]; at = lambda a, y, b=0: X * a + Z * b + np.array((0, y, 0))
        sz = lambda a, y, b: X * a + Z * b + np.array((0, y, 0))
        if k in ('pipe', 'chain'):
            H, rad = h[1], o['radius']
            if k == 'chain': [q.lathe((0, -H + i * .13, 0), [(rad * .35, 0), (rad * .75, .02), (rad * .75, .10), (rad * .35, .12)], P['iron'], 6) for i in range(int(H * 2 / .13))]; m.append(q, c, R); return
            mat = P[['steel', 'rust', 'teal', 'iron'][int(abs(c[0]) * 7 + abs(c[2]) * 3) % 4]]; q.tube([(0, -H, 0), (0, H, 0)], rad, mat, 14 if rad > .12 else 10); n = max(1, round(H * 2 / 2.0)); [q.lathe((0, -H + (i + .5) * 2 * H / n - .035, 0), [(rad, 0), (rad + .03, 0), (rad + .03, .03), (rad + .03, .07), (rad, .07)], P['iron'], 14 if rad > .12 else 10) for i in range(n)]; m.append(q, c, R); return
        if k in ('catwalk', 'platform') and t < .3:
            q.box((0, h[1] - .015, 0), (w - .06, .03, l - .06), P['grate'] if k == 'catwalk' else P['tread'], .004); [q.box((x, 0, 0), (.06, t, l), P['yellow' if k == 'catwalk' and w > 1.2 else 'dark'], .006) for x in (-h[0] + .03, h[0] - .03)]; [q.box((0, 0, z), (w - .12, t, .06), P['yellow' if k == 'catwalk' and l > 1.2 else 'dark'], .006) for z in (-h[2] + .03, h[2] - .03)]; n = int(L / 1.5); [q.box(at(-L / 2 + (i + 1) * L / (n + 1), -h[1] + .03), sz(.06, .06, T - .12), P['iron'], .004) for i in range(n)]
        elif k == 'platform': q.box((0, 0, 0), size, P['wooddark' if o['surface'] == 'Wood' else 'rubber' if o['surface'] == 'Rubber' else 'concrete'], .03, skip='y', top=P['wood' if o['surface'] == 'Wood' else 'rubber']); [q.decal((sx * h[0], h[1] - .12, 0), l - .1, .12, 'hazard', (sx, 0, 0)) for sx in (-1, 1) if h[0] > .3]; [q.decal((0, h[1] - .12, sx * h[2]), w - .1, .12, 'hazard', (0, 0, sx)) for sx in (-1, 1) if h[2] > .3]
        elif k == 'ramp':
            q.box((0, h[1] - .012, 0), (w - .1, .024, l), P['grate'], .003); [q.box((x, 0, 0), (.06, t + .1, l), P['yellow'], .008) for x in (-h[0] + .03, h[0] - .03)]; n = int(l / .28); [q.box((0, h[1] + .012, -h[2] + (i + .5) * l / n), (w - .14, .016, .05), P['tread'], .003) for i in range(n)]
        elif k == 'rail':
            q.tube([at(-L / 2 + .03, h[1] - .02), at(L / 2 - .03, h[1] - .02)], .026, P['yellow'], 8, True); q.tube([at(-L / 2 + .03, .05), at(L / 2 - .03, .05)], .017, P['yellow'], 6); q.box(at(0, -h[1] + .05), sz(L, .1, .02), P['dark'], .003); n = max(1, round((L - .06) / 1.4)); [q.box(at(-L / 2 + .03 + i * (L - .06) / n, 0), sz(.045, t, .045), P['yellow'], .006) for i in range(n + 1)]
        elif k == 'ladder':
            [q.tube([(x, -h[1], 0), (x, h[1], 0)], .024, P['yellow'], 8, True) for x in (-.24, .24)]; n = round(t / .3); [q.tube([(-.24, -h[1] + (i + .5) * t / n, 0), (.24, -h[1] + (i + .5) * t / n, 0)], .017, P['steel'], 6) for i in range(n)]
        elif k == 'tray':
            [q.box(at(0, 0, sg * (T / 2 - .012)), sz(L, t, .02), P['steel'], .003) for sg in (-1, 1)]; n = int(L / .35); [q.box(at(-L / 2 + (i + .5) * L / n, -h[1] + .012), sz(.05, .018, T - .04), P['iron'], .002) for i in range(n)]; [q.tube([at(-L / 2, -h[1] + .035 + .012 * (i % 2), -T / 2 + .07 + i * (T - .14) / 5), at(L / 2, -h[1] + .035 + .012 * (i % 2), -T / 2 + .07 + i * (T - .14) / 5)], .02 if i % 2 else .014, P[['hose', 'hose', 'teal', 'hose', 'red', 'hose'][i]], 5) for i in range(6)]; top = s.R[o['room']]['max'][1] - c[1]; n = max(1, round(L / 2.4)); [q.tube([at(-L / 2 + (i + .5) * L / n, 0, sg * (T / 2 - .012)), at(-L / 2 + (i + .5) * L / n, top, sg * (T / 2 - .012))], .008, P['steel'], 5) for i in range(n) for sg in (-1, 1) if top < 6]
        elif k == 'column':
            q.box((0, 0, 0), size, P['concrete'], .04, skip='yY'); q.box((0, -h[1] + .6, 0), (w + .05, 1.2, l + .05), P['deep'], .012, skip='y'); q.box((0, -h[1] + 1.22, 0), (w + .07, .05, l + .07), P['amber'], .008); [q.decal(np.array((sx * (h[0] + .001), -h[1] + 2.1, 0)), .42, .42, 'number:09', (sx, 0, 0)) for sx in (-1, 1)]
        elif k == 'shaft': q.box((0, 0, 0), size, M('steel', 0x596064), .004)
        elif k == 'beam': [q.box((0, sg * (h[1] - .02), 0), sz(L, .04, T) + (0, 0, 0), P['yellow'], .006) for sg in (-1, 1)]; q.box((0, 0, 0), sz(L, t - .06, T * .3), P['yellow'], .004); [q.box(at(x, 0, 0), sz(.03, t - .06, T - .04), P['yellow'], .003) for x in np.arange(-L / 2 + .8, L / 2, 1.6)]; q.decal(at(0, 0, T * .15 + .001), min(3, L * .4), .2, 'hazard', Z)
        elif k == 'frame': q.box((0, 0, 0), size, P['cyan'], .012)
        elif k == 'hatch': q.box((0, 0, 0), size, P['rust'], .02); [q.box(at(0, y), sz(L * .98, .08, T + .06), P['iron'], .01) for y in (-h[1] * .7, h[1] * .7)]; [q.decal(Z * sg * (T / 2) + (0, 0, 0), L * .8, min(t * .4, .5), 'hazardband', Z * sg) for sg in (-1, 1)]
        elif k == 'ledge': q.box((0, 0, 0), size, P['concrete'], .03, top=P['floor']); [q.decal(at(0, h[1], sg * (T / 2 - .12)), L - .1, .2, 'hazard', (0, 1, 0), Z) for sg in (-1, 1)]
        elif k == 'carpet': q.box((0, 0, 0), size, P['clothred'], .008, skip='y'); [q.box(at(0, h[1] - .001, sg * (T / 2 - .06)), sz(L - .02, .008, .05), P['amber'], .003) for sg in (-1, 1)]
        elif k == 'mat': q.box((0, 0, 0), size, P['growthdark'] if o['surface'] == 'Organic' else P['rubber'], .006, skip='y')
        elif k == 'puddle': m.decal(c + (0, h[1], 0), w * 1.5, l * 1.5, 'chemspill', (0, 1, 0), (0, 0, 1), rough=.12); return
        elif k in ('core', 'corering'):
            if s.protos.get((k, o['room'], round(c[1], 1))): return
            s.protos[k, o['room'], round(c[1], 1)] = True
            if k == 'core': s.core(q, h[1])
            else: q.lathe((0, -h[1], 0), [(2.7, 0), (3.02, .06), (3.1, .2), (3.1, .5), (3.02, .64), (2.7, .7)], P['charcoal'], 32); [q.box(roty(a) @ (0, 0, 3.05) + (0, 0, 0), (.5, .3, .12), P['iron'], .02, yaw=a) for a in np.linspace(0, 2 * pi, 12, endpoint=False)]; q.lathe((0, -.05, 0), [(3.105, 0), (3.12, .02), (3.12, .08), (3.105, .1)], Mat('plastic', 0x5FFFE0, 6, MAINS), 32)
            R = np.eye(3)
        elif k == 'c:climb':
            q.box((0, 0, 0), size, P['wood'].of(1.05), .008); [q.box((0, y, 0), (w + .012, .012, l), P['wooddark'], .002) for y in np.arange(-h[1] + 1.2, h[1], 1.2)]
            for sg in (-1, 1):
                for y in np.arange(-h[1] + .3, h[1] - .1, .34):
                    for z in np.arange(-h[2] + .22, h[2] - .1, .42): z2, y2 = z + r.uniform(-.13, .13), y + r.uniform(-.10, .10); a = r.uniform(.04, .075); q.lathe((sg * (h[0] - .004), y2, z2), [(a, 0), (a * .95, a * .35), (a * .6, a * .7), (1e-3, a * .8)], P[['red', 'teal', 'yellow', 'orange', 'blue'][int(r.integers(5))]], 7, (sg, 0, 0), smooth=True)
        elif k.startswith('c:'):
            mat = P[k[2:]]; soft = mat.layer == P['cloth'].layer; q.box((0, 0, 0), size, mat.of(r.uniform(.93, 1.06)), .018 if soft and min(size) > .05 else .007)
            for ax in range(3):         # large plain sides get what somebody built them of: boards, sheets with rivets, seams
                U, V = [(2, 1), (0, 2), (0, 1)][ax]; a, b = size[U], size[V]
                if min(a, b) < .5: continue
                for sg in (-1, 1):
                    if ax == 1 and sg < 0: continue
                    e = lambda u, v, d: np.eye(3)[U] * u + np.eye(3)[V] * v + np.eye(3)[ax] * sg * (h[ax] + d); z = lambda u, v, d: np.eye(3)[U] * u + np.eye(3)[V] * v + np.eye(3)[ax] * d
                    if soft: [q.box(e(sx * (a / 2 - .012), 0, 0), z(.018, b - .02, .010), mat.of(.7), .003) for sx in (-1, 1)]; [q.box(e(0, sy * (b / 2 - .012), 0), z(a - .02, .018, .010), mat.of(.7), .003) for sy in (-1, 1)]; [q.box(e(-a / 2 + (i + 1) * a / (n + 1), 0, 0), z(.010, b - .03, .006), mat.of(.75), .002) for n in (int(a / .75),) for i in range(n)]
                    elif k in ('c:wood', 'c:wooddark'):
                        n = max(2, round(a / .24)); w_ = a / n; [q.box(e(-a / 2 + (i + .5) * w_, 0, .003), z(w_ - .006, b - .012, .008), mat.of(r.uniform(.78, 1.10)), .002) for i in range(n)]
                        if ax != 1: [q.box(e(0, sy * (b / 2 - .055), .010), z(a - .01, .09, .012), mat.of(.72), .003) for sy in (-1, 1)]
                    else:
                        n, j = max(1, round(a / 1.1)), max(1, round(b / 1.1)); [q.box(e(-a / 2 + (i + .5) * a / n, -b / 2 + (c_ + .5) * b / j, .002), z(a / n - .022, b / j - .022, .008), mat.of(r.uniform(.9, 1.08)), .003) for i in range(n) for c_ in range(j)]
                        if ax != 1: [q.cyl(e(sx * (a / 2 - .045), sy * (b / 2 - .045), .005), .008, .006, P['steel'], 6, np.eye(3)[ax] * sg) for sx in (-1, 1) for sy in (-1, 1)]; q.box(e(0, -b / 2 + .04, .006), z(a - .02, .07, .010), P['dark'], .002)
            if k == 'c:wood' and T > .5 and L > .9 and t < .08: [q.box(at(0, 0, sg * (T / 2 + .001)), sz(L - .02, t * .5, .004), P['wooddark'], .001) for sg in (-1, 1)]
        elif k in ('rack', 'rackcloth', 'files'):
            files = k == 'files'; fr = P['wooddark'] if files else P['iron']; n = max(1, round(t / (.42 if files else .52))); b = t / n; cols = max(1, round(L / 1.3)); [q.box(at(-L / 2 + .02 + i * (L - .04) / cols, 0), sz(.04, t, T), fr, .005) for i in range(cols + 1)]; [q.box(at(0, -h[1] + .015 + i * (t - .03) / n), sz(L - .01, .03, T - .01), P['wooddark'] if files else P['steel'], .003) for i in range(n + 1)]; q.box((0, 0, 0), sz(L - .06, t - .04, .02), P['dark'], .001)
            hues = ([0x6A3A30, 0x3E5648, 0x44566A, 0x8A744A, 0x54484E, 0x9A8E74] if files else [0x9C9888, 0x7E909A, 0xA87E72, 0xB4AE9A] if k == 'rackcloth' else [0x8A6E4C, 0x7A6040, 0x96805C, 0x566870, 0x8A4A38])
            for sg in (-1, 1):
                for i in range(n):
                    for c_ in range(cols):
                        x, e = -L / 2 + .05 + c_ * (L - .04) / cols, -L / 2 - .01 + (c_ + 1) * (L - .04) / cols
                        while x < e - .06:
                            wd = min(e - x, r.uniform(.12, .42) if files else r.uniform(.26, .55)); hh = b * (r.uniform(.62, .84) if files else r.uniform(.40, .84)); dp = (T / 2 - .03) * r.uniform(.78, .97); y0 = -h[1] + .03 + i * (t - .03) / n
                            if r.random() < (.10 if files else .16): x += wd * .6; continue
                            mt = M('fabric' if k == 'rackcloth' or files and r.random() < .3 else 'plastic' if files else 'wood' if r.random() < .3 else 'paint', int(r.choice(hues))).of(r.uniform(.85, 1.1)); q.box(at(x + wd / 2, y0 + hh / 2, sg * (.012 + dp / 2)), sz(wd - .012, hh, dp), mt, .012 if k == 'rackcloth' else .0015, skip='y')
                            if files and wd > .16: q.box(at(x + wd / 2, y0 + hh * .62, sg * (.0125 + dp)), sz(wd * .7, .045, .003), P['paper'], .001)
                            x += wd
        elif k == 'hedge':
            leaf = [M('growth', x) for x in (0x86B45E, 0x74A452, 0x5E9450, 0xA6C466)]; q.box((0, 0, 0), size - .08, M('growth', 0x55763F), .06, skip='y'); q.fine = .12
            for ax, sg in ((0, 1), (0, -1), (2, 1), (2, -1), (1, 1)):
                U, V = [(2, 1), (0, 2), (0, 1)][ax if ax != 1 else 1]; area = size[U] * size[V]
                for _ in range(int(area * 50)):
                    p = np.zeros(3); p[ax] = sg * (h[ax] - r.uniform(0, .05)); p[U] = r.uniform(-h[U], h[U]) * .98; p[V] = r.uniform(-h[V], h[V]) * .98; nn = np.zeros(3); nn[ax] = sg; nn += r.normal(0, .42, 3); nn /= np.linalg.norm(nn); d = np.cross(nn, r.normal(0, 1, 3)); d /= np.linalg.norm(d); u = np.cross(nn, d); g = r.uniform(.10, .17); q.quad(p - d * g * .5, p + u * g * .33, p + d * g * .6, p - u * g * .33, leaf[int(r.integers(4))], normal=nn)
        else: q.box((0, 0, 0), size, P['concrete'], .02)
        m.append(q, c, R, shift=(float(r.uniform(0, 1)), float(r.uniform(0, 1))) if k in ('column', 'ledge') else (0, 0))
    def core(s, q, H):
        rad = 2.62; n = int(H * 2 / 3)
        for i in range(n):
            y = -H + i * 3; q.lathe((0, y, 0), [(rad - .06, 0), (rad, .08), (rad, .9), (rad - .14, 1.0), (rad - .14, 1.9), (rad, 2.0), (rad, 2.9), (rad - .06, 3.0)], P['dark'], 32, mats=[None, P['charcoal'], None, Mat('plastic', 0x3FE8D0, 1.6, MAINS), None, P['teal'], None])
            for a in np.linspace(0, 2 * pi, 16, endpoint=False): d = np.array((math.sin(a), 0, math.cos(a))); q.box(d * (rad - .06) + (0, y + 1.45, 0), (.10, 1.1, .16), P['iron'], .015, yaw=a)
        for a in np.linspace(.2, 2 * pi + .2, 6, endpoint=False): d = np.array((math.sin(a), 0, math.cos(a))); q.tube([d * (rad + .14) + (0, -H, 0), d * (rad + .14) + (0, H, 0)], .10, P['copper' if int(a * 3) % 2 else 'steel'], 8)
    def prop(s, p, i):
        t = p['type']; k = p['scale'][0]; m = s.mesh[p['room']]; key = t
        if key not in s.protos: q = props.make(t); s.protos[key] = q
        R = roty(p['yaw'])
        if p['pitch'] or p['roll']: R = R @ rotx(p['pitch']) @ rotz(p['roll'])
        s.protos[key].fine = 1; m.append(s.protos[key], p['position'], R, (k, k, k), (s.rng.uniform(0, 1), s.rng.uniform(0, 1)) if t not in ('bigtank',) else (0, 0))
    # ---- light fittings: what one sees of a lamp
    def light(s, l):
        k = l['kind']; m = s.mesh[l['room']]; c = np.array(l['position'], float); col = tuple(l['color']); ci = {'Mains': MAINS, 'Emergency': EMERGENCY, 'Always': ALWAYS}[l['circuit']]; r = s.R[l['room']]; H = r['max'][1]; q = Mesh(); q.fine = .5; on = l['power'] > 0
        g = lambda e: Mat('plastic', col if on else (.25, .27, .27), e if on else 0, ci)
        if k == 'Tube':
            gap = H - c[1]; q.box((0, .012, 0), (.22, .05, l['length'] + .08), P['light'], .008); [q.cyl((x, -.028, -l['length'] / 2), .016, l['length'], g(7), 6, (0, 0, 1), caps='') for x in (-.05, .05)]; [q.box((0, -.02, z), (.18, .05, .03), P['grey'], .004) for z in (-l['length'] / 2 - .01, l['length'] / 2 + .01)]
            if gap > .12: [q.tube([(0, .03, z), (0, gap, z)], .006, P['steel'], 5) for z in (-l['length'] * .35, l['length'] * .35)]
            m.append(q, c, roty(l['yaw']))
        elif k in ('Spot', 'Lamp'):
            if k == 'Lamp': q.cyl((0, -.05, 0), .055, .10, g(8), 10); [q.tube([(math.cos(a) * .07, .05, math.sin(a) * .07), (math.cos(a) * .07, -.06, math.sin(a) * .07), (0, -.09, 0)], .005, P['iron'], 4) for a in np.linspace(0, 2 * pi, 6, endpoint=False)]; q.cyl((0, .05, 0), .085, .05, P['iron'], 10); d = np.array((0, 1., 0))
            else: q.lathe((0, -.10, 0), [(.20, 0), (.21, .01), (.12, .16), (.06, .22), (1e-3, .24)], P['charcoal'], 14); q.lathe((0, -.10, 0), [(.105, .14), (.19, .01)], P['light'], 14); q.disc((0, -.03, 0), (0, -1, 0), .12, g(9), 12)
            dr = np.array(l['direction'], float); R = np.eye(3)
            if k == 'Spot' and abs(dr[1]) < .999: y = -dr / np.linalg.norm(dr); x = np.cross(y, (0, 0, 1) if abs(y[2]) < .9 else (1, 0, 0)); x /= np.linalg.norm(x); R = np.stack([x, y, np.cross(x, y)], 1)
            m.append(q, c, R)
            if k == 'Spot' and H - c[1] > .2 and abs(dr[1]) > .7: q = Mesh(); q.fine = .5; q.tube([(0, .1, 0), (0, H - c[1], 0)], .012, P['iron'], 5); m.append(q, c)
        elif k == 'Emergency': d = np.array((math.sin(l['yaw']), 0, math.cos(l['yaw']))); q.box((0, 0, -.02), (.30, .16, .05), P['charcoal'], .012); q.box((0, 0, .025), (.24, .10, .05), g(6), .02); [q.box((x, 0, .055), (.008, .13, .008), P['iron'], .002) for x in (-.08, 0, .08)]; m.append(q, c, roty(l['yaw']))
        elif k == 'Beacon': q.cyl((0, -.05, 0), .07, .04, P['charcoal'], 10); q.cyl((0, -.01, 0), .055, .10, g(6), 10); m.append(q, c)
    def decal(s, d):
        n = np.array(d['normal'], float); m = s.mesh[d['room']]; t = d['type']; key = f"{t}:{d['text']}" if d.get('text') else t; flat = abs(n[1]) > .9; a = d['yaw']
        if flat: up = np.array((math.sin(a), 0, math.cos(a)))
        else: u = np.cross((0, 1, 0), n); up = np.cross(n, u) * math.cos(a) + u * math.sin(a)
        if key not in kit.SHEET['rects'] and not d.get('text'): some = sorted(k for k in kit.SHEET['rects'] if k.startswith(t + ':')); key = some[int(abs(d['position'][0]) * 7 + abs(d['position'][2]) * 13) % len(some)] if some else key  # any of them will do
        if key not in kit.SHEET['rects']: print('no decal', key); return
        m.decal(d['position'], d['width'], d['height'], key, n, up, rough=.25 if 'blood' in t else .12 if t in ('chemspill', 'oil') else .7)
    def device(s, d):
        """The part of a machine that does not move."""
        m = s.mesh[max(0, d['room'])]; k = d['kind']; c = np.array(d['position'], float); R = roty(d['yaw']); look = d.get('look')
        if look in ('curtain', 'sheet', 'vines'):      # what it hangs from
            hf = np.array(d['half'], float); ax = 0 if hf[0] > hf[2] else 2; e = np.eye(3)[ax]; tr = np.array(d['travel'], float) @ e; w = hf[ax]; lo, hi = -w - .04 + min(0, tr), w + .04 + max(0, tr); lim = s.R[max(0, d['room'])]; lo, hi = max(lo, lim['min'][ax] - c[ax] + .01), min(hi, lim['max'][ax] - c[ax] - .01); y = np.array((0, hf[1] + .012, 0)); m.tube([c + e * lo + y, c + e * hi + y], .014 if look == 'curtain' else .006, P['brass' if look == 'curtain' else 'steel'], 8 if look == 'curtain' else 5, True)
            if look == 'vines': m.box(c + y + e * (lo + hi) / 2, np.abs(e) * (hi - lo) + (np.array((.05, .05, .05)) * (1 - np.abs(e))), P['wooddark'], .006)
            return
        k = d['kind']; q = Mesh(); q.fine = .7; f = lambda *p: np.array(p, float)
        if k in ('Lever', 'Breaker'): q.box((0, 0, -.04), (.34, .5, .08), P['charcoal'], .015); q.box((0, 0, .002), (.10, .40, .012), P['black'], .004); [q.box((x, 0, .01), (.03, .42, .03), P['iron'], .005) for x in (-.07, .07)]; q.decal((0, .31, -.06), .3, .08, 'hazard')
        elif k == 'Valve': q.cyl((0, 0, -.22), .09, .2, P['iron'], 12, (0, 0, 1)); q.cyl((0, 0, -.10), .05, .08, P['steel'], 10, (0, 0, 1))
        elif k == 'Crank': q.box((0, 0, -.12), (.42, .46, .12), P['charcoal'], .02); q.cyl((0, 0, -.07), .10, .05, P['iron'], 14, (0, 0, 1)); q.decal((0, -.17, -.06), .34, .06, 'hazard')
        elif k == 'Socket': q.box((0, -.10, 0), (.32, .08, .32), P['charcoal'], .015); q.lathe((0, -.06, 0), [(.15, 0), (.15, .05), (.12, .05), (.115, .01), (1e-3, .01)], P['iron'], 16); q.box((0, .02, -.17), (.32, .3, .04), P['charcoal'], .012)
        elif k == 'Button': q.box((0, 0, -.03), (.24, .24, .06), P['yellow'], .012); q.lathe((0, 0, 0), [(.08, 0), (.10, .0), (.10, .03), (.085, .03)], P['charcoal'], 14, (0, 0, 1))
        elif k == 'CardReader': q.box((0, 0, -.02), (.18, .30, .08), P['charcoal'], .015); q.decal((0, -.06, .02), .10, .13, 'keypad'); q.box((0, .105, .025), (.13, .012, .02), P['black'], .002)
        elif k == 'HoldPad': q.box((0, 0, -.03), (.36, .46, .08), P['charcoal'], .02); q.box((0, .20, .012), (.3, .015, .012), P['steel'], .003)
        elif k == 'Terminal': w, h, t = np.array(d['half']) * 2; q.box((0, 0, -.04), (w + .06, h + .06, .09), P['charcoal'], .02); [q.box((sx * (w / 2 + .01), 0, .01), (.03, h + .02, .03), P['iron'], .006) for sx in (-1, 1)]; q.box((0, -h / 2 - .02, .02), (w, .02, .04), P['iron'], .005)
        else: return
        m.append(q, c, R)
    def dirt(s):
        """Leaks, creeping growth and frost, where one would expect them."""
        r = s.rng
        for q in s.R:
            m = s.mesh[q['id']]; lo, hi = np.array(q['min'], float), np.array(q['max'], float); z, st = q['zone'], q['style']; W, D, H = hi[0] - lo[0], hi[2] - lo[2], hi[1] - lo[1]; area = 2 * (W + D)
            def wall(name, w, h, y, n):
                for _ in range(n):
                    for _ in range(8):
                        side = r.integers(4); ax = 0 if side < 2 else 2; o = 2 - ax; sg = 1 if side % 2 else -1; L = hi[o] - lo[o]; k = r.uniform(.7, 1.25); ww, hh = w * k, h * k
                        if L < ww + .1: continue
                        u = r.uniform(ww / 2, L - ww / 2); yy = y(hh); nm = 'East' if (ax, sg) == (0, 1) else 'West' if ax == 0 else 'North' if sg > 0 else 'South'
                        if any(x['side'] == nm and x['min'][o] - lo[o] < u + ww / 2 + .1 and x['max'][o] - lo[o] > u - ww / 2 - .1 and x['min'][1] - lo[1] < yy + hh / 2 and x['max'][1] - lo[1] > yy - hh / 2 for x in q['holes']) or yy + hh / 2 > H or yy < hh / 2 - .01: continue
                        p = lo.copy(); p[ax] = hi[ax] if sg > 0 else lo[ax]; p[o] += u; p[1] += yy; n_ = np.zeros(3); n_[ax] = -sg; m.decal(p, ww, hh, name, n_, off=.003 + r.uniform(0, .001)); break
            def floor(name, w, h, n): [m.decal((r.uniform(lo[0] + w / 2, hi[0] - w / 2), lo[1], r.uniform(lo[2] + h / 2, hi[2] - h / 2)), w * (k := r.uniform(.7, 1.2)), h * k, name, (0, 1, 0), (math.sin(a := r.uniform(0, 6.28)), 0, math.cos(a)), off=.0025 + r.uniform(0, .001)) for _ in range(n) if W > w * 1.3 and D > h * 1.3]
            top = lambda hh: H - .12 - hh / 2
            if st not in ('Duct', 'Gym', 'Cold'): wall('drips', 1.1, 1.3 if H > 2.6 else 1.0, top, int(area / 11)); floor('stain', 1.5, 1.5, int(W * D / 22) + 1)
            if st in ('Containment', 'Tunnel', 'Overgrown', 'Cell') or z in ('Containment',): wall('creep', 1.6 if H > 2.6 else 1.1, 1.6 if H > 2.6 else 1.1, lambda hh: r.uniform(hh / 2, max(hh / 2 + .01, H - hh / 2 - .1)), int(area / (7 if st == 'Overgrown' else 14)))
            if st == 'Cold': wall('frost', 1.6, 1.6, lambda hh: r.uniform(hh / 2, H - hh / 2 - .1), int(area / 4)); floor('frost', 1.8, 1.8, int(W * D / 8))
            if z in ('Containment', 'Labs', 'Security') and st not in ('Duct',): wall('blood', .6, .6, lambda hh: r.uniform(.6, 1.4), int(area / 34))

def hidden(L):
    """Leaves out what cannot be seen, because it lies wholly inside a wall, floor or other big solid."""
    pass
def build(level, tex, out):
    kit.sheet(os.path.join(tex, 'decals.json')); L = Level(level).build(); tri = [m.tris() for m in L.mesh]; dec = [(m.D.n // 4 if m.D else 0) for m in L.mesh]; print(L.d['id'], 'rooms', len(tri), 'triangles', sum(tri), 'decals', sum(dec), 'charts', sum(len(m.charts) for m in L.mesh)); area = sum(w * h * f * f for m in L.mesh for w, h, f in m.charts); print('area', round(area)); os.makedirs(out, exist_ok=True); [m.bake() for m in L.mesh]; [m.D.bake() for m in L.mesh if m.D]; pickle.dump(L, open(os.path.join(out, 'level.pkl'), 'wb')); return L
if __name__ == '__main__':
    if sys.argv[1] == 'build': L = build(*sys.argv[2:5]); print(sorted([(m.tris(), r['name']) for m, r in zip(L.mesh, L.R)], reverse=True)[:12])
