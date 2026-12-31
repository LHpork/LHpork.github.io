"""What moves: the leaves of doors, the handles of machines, and everything one can pick up.

  things.py <plan.json>... <texture dir> <out dir>
A leaf is as wide as x and as high as y, and faces +z. Handles turn about their own middle. Things to carry sit in the hand at their origin.
Whatever shines on circuit OWN is as bright as the game says at that moment."""
import json, math, os, sys
import numpy as np
from kit import *
import kit
from growths import vines, blob, smooth
from facility import cut
pi = math.pi; OWN = 0; T = {}
def own(c, k=6): return Mat('plastic', c, k, OWN)
def glow(c, k=6): return Mat('plastic', c, k, ALWAYS)
def thing(f): T[f.__name__] = f; return f
def both(f):
    for s in (1, -1): f(s)
# ---- leaves
def door(m, w, h, t=.12):
    """A sliding door: two pressed skins, a wired window, a grip on either side."""
    W, H = w / 2, h / 2; win = (-.16, H - .78, .16, H - .22); m.box((0, 0, 0), (w, h, t - .05), P['dark'], .012)
    for s in (1, -1):
        z = s * (t / 2 - .014); at = lambda x, y, d=0: (x * s, y, z + s * d)
        for x0, y0, x1, y1 in cut((-W + .05, -H + .05, W - .05, H - .05), [(-W, -.32, W, -.26), win]): m.box(at((x0 + x1) / 2, (y0 + y1) / 2), (x1 - x0 - .008, y1 - y0 - .008, .028), P['teal' if y1 < -.2 else 'grey'], .008)
        m.box(at(0, (win[1] + win[3]) / 2, -.006), (.33, win[3] - win[1] + .01, .008), M('plastic', 0x1E3338), .002); [m.box(at(0, y, .012), (.36, .028, .02), P['iron'], .005) for y in (win[1], win[3])]; [m.box(at(x, (win[1] + win[3]) / 2, .012), (.028, win[3] - win[1], .02), P['iron'], .005) for x in (-.17, .17)]
        m.decal(at(0, -.29, .010), w - .1, .09, 'hazard', (0, 0, s)); x = W - .14; m.box(at(x, -.02, .016), (.10, .34, .012), P['charcoal'], .004); m.tube([at(x, -.15, .02), at(x, -.13, .055), at(x, .09, .055), at(x, .11, .02)], .013, P['yellow'], 8); m.decal(at(-W * .45, H - 1.05, .015), .2, .2, 'number:09', (0, 0, s))
        m.box(at(x, H - .5, .016), (.05, .05, .02), own(0xFFFFFF), .004); m.box(at(0, -H + .13, .016), (w - .14, .16, .006), P['steel'], .002)
def shutter(m, w, h, t=.12):
    n = max(1, round(h / .12)); [m.box((0, -h / 2 + (i + .5) * h / n, (.012 if i % 2 else 0)), (w, h / n - .008, t * .55), P['grey' if i > 2 else 'yellow'], .014) for i in range(n)]; m.box((0, -h / 2 + .03, 0), (w, .06, t), P['charcoal'], .01)
    for s in (1, -1): m.decal((0, -h / 2 + .20, s * (t * .275 + .014)), w - .1, .14, 'hazard', (0, 0, s)); [m.box((x, -h / 2 + .16, s * .055), (.22, .035, .03), P['iron'], .008) for x in ((-w / 4, w / 4) if w > 1.6 else (0,))]
def blast(m, w, h, t=.26):
    W, H = w / 2, h / 2; m.box((0, 0, 0), (w, h, t - .08), P['iron'], .02)
    for s in (1, -1):
        z = s * (t / 2 - .022); at = lambda x, y, d=0: (x * s, y, z + s * d); k = max(2, round(w / 1.1)); [m.box(at(-W + (i + .5) * w / k, 0), (w / k - .05, h - .3, .045), P['charcoal'], .016) for i in range(k)]; [m.box(at(0, y, .012), (w - .04, .13, .06), P['dark'], .014) for y in (-H + .08, 0, H - .08)]
        for i in range(k + 1): [m.cyl(at(-W + .06 + i * (w - .12) / k, y, .04), .022, .02, P['steel'], 6, (0, 0, s), .004) for y in (-H + .08, 0, H - .08)]
        m.decal(at(0, -H + .30, .024), w - .16, .22, 'hazard', (0, 0, s)); m.decal(at(0, H * .45, .024), min(w * .34, .9), min(w * .34, .9), 'number:09', (0, 0, s)); m.box(at(0, H - .22, .024), (w * .5, .025, .012), own(0xFFFFFF, 7), .003)
def pane(m, w, h, t=.06):
    W, H = w / 2, h / 2; g = M('steel', 0x4E5B5F); [m.box((x, 0, 0), (.05, h, t), g, .008) for x in (-W + .025, W - .025)]; [m.box((0, y, 0), (w - .1, .05, t), g, .008) for y in (-H + .025, H - .025)]; [m.box((-W + w * i / n, 0, 0), (.035, h - .1, t), g, .006) for n in [max(1, round(w / 1.3))] for i in range(1, n)]
def shards(m, w, h):
    """What stays in the frame of a broken window."""
    r = np.random.default_rng(int(w * 100 + h)); g = M('plastic', 0x5E7F84); W, H = w / 2 - .05, h / 2 - .05
    for i in range(int((w + h) * 5)):
        side = r.integers(4); u = r.uniform(-1, 1); l = r.uniform(.06, .24); b = r.uniform(.05, .12); p = np.array(((u * W, -H), (u * W, H), (-W, u * H), (W, u * H))[side]); n = np.array(((0, 1), (0, -1), (1, 0), (-1, 0))[side], float); q = np.array((n[1], -n[0])); lean = q * r.uniform(-.06, .06); a, c, d = p - q * b / 2, p + q * b / 2, p + n * l + lean
        for z, s in ((.004, 1), (-.004, -1)): v = np.array([(*a, z), (*c, z), (*d, z)]); ok = np.cross(v[1] - v[0], v[2] - v[0])[2] * s > 0; m.add(v, (0, 0, s), (1, 0, 0), v[:, :2], g, m.chart_of(b, l), [(0, 0), (b, 0), (b / 2, l)], [0, 1, 2] if ok else [0, 2, 1])
def torn(m, w, h, mat='dark'):
    """What is left of a door that was beaten in: bent strips in the frame, a slab on the floor."""
    r = np.random.default_rng(int(w * 100 + h)); W, H = w / 2, h / 2
    for s in (1, -1):
        for i in range(5): y = -H + (i + r.uniform(.2, .8)) * h / 5; l = r.uniform(.05, .20); a = r.uniform(-.7, .7); m.box((s * (W - l / 2 * math.cos(a)), y, l / 2 * math.sin(a)), (l, r.uniform(.14, .3), .03), P[mat], .006, yaw=a * s)
    R = rotx(-pi / 2 + .05) @ rotz(.25); q = Mesh(); q.box((0, 0, 0), (w * .8, h * .45, .05), P[mat], .01); q.box((.1, .1, .03), (w * .6, h * .2, .02), P['grey'], .006); m.append(q, (.1, -H + .07, .45), R); q = Mesh(); q.box((0, 0, 0), (w * .5, h * .3, .04), P[mat], .01); m.append(q, (-.2, -H + .10, -.5), roty(.8) @ rotx(pi / 2 - .12))
def cabinet(m, w=1.14, h=1.84):
    m.box((0, 0, 0), (w - .02, h - .02, .025), P['blue'], .008)
    for y in (.52, .60, .68): m.box((0, y, .014), (w * .5, .025, .008), P['black'], .002)
    m.box((w * .36, 0, .022), (.05, .22, .025), P['iron'], .008); m.decal((0, .3, .0135), .16, .16, 'number:09', (0, 0, 1)); m.box((0, 0, -.014), (w - .1, h - .1, .006), P['dark'], .002)
def ventcover(m, w=.9, h=.8):
    W, H = w / 2, h / 2; [m.box((x, 0, 0), (.06, h, .05), P['iron'], .008) for x in (-W + .03, W - .03)]; [m.box((0, y, 0), (w, .06, .05), P['iron'], .008) for y in (-H + .03, H - .03)]; [m.box((0, -H + .12 + i * .085, 0), (w - .1, .012, .05), P['grey'], .002, rot=rotx(.6)) for i in range(int((h - .16) / .085))]; [m.cyl((x, y, .025), .016, .012, P['steel'], 6, (0, 0, 1)) for x in (-W + .03, W - .03) for y in (-H + .03, H - .03)]
def raft(m, w, h, t=.24):
    m.box((0, t / 2 - .02, 0), (w, .04, w), P['tread'], .01); [m.cyl((x, -.03, -w / 2 + .02), .085, w - .04, P['yellow' if x < 0 else 'blue'], 12, (0, 0, 1)) for x in (-w * .33, 0, w * .33)]; [m.box((0, t / 2 - .06, z), (w, .05, .05), P['iron'], .008) for z in (-w * .4, w * .4)]
def membrane(m, w, h):
    """Growth across a doorway, grown in from the edges."""
    r = np.random.default_rng(int(w * 31 + h)); W, H = w / 2, h / 2; b = []; n = int((w + h) * 5)
    for i in range(n): t = i / n * 2 * (w + h); x, y = ((-W + t, -H) if t < w else (W, -H + t - w) if t < w + h else (W - (t - w - h), H) if t < 2 * w + h else (-W, H - (t - 2 * w - h))); k = r.uniform(.72, 1.0); b.append(((x * k, y * k, r.uniform(-.06, .06)), r.uniform(.16, .30)))
    for i in range(int(w * h * 3.4)): b.append(((r.uniform(-W, W) * .75, r.uniform(-H, H) * .75, r.uniform(-.05, .05)), r.uniform(.16, .27)))
    blob(m, b, int(w * 7), 'growth', .11, 0xA8605E)
LEAF = dict(Door=('door', door), Shutter=('shutter', shutter), BlastDoor=('blast', blast), Pane=('pane', pane), GrowthNode=('membrane', membrane), Platform=('raft', raft))
# ---- handles
@thing
def lever(m): m.cyl((0, 0, 0), .028, .02, P['iron'], 10, (0, 0, 1)); m.tube([(0, 0, .02), (0, .10, .07), (0, .22, .085)], .014, P['steel'], 8); m.cyl((-.075, .22, .085), .021, .15, P['red'], 10, (1, 0, 0), .006); [m.box((x * .055, 0, .02), (.012, .06, .05), P['charcoal'], .004) for x in (-1, 1)]
@thing
def valve(m):
    n = 20; [m.tube([(math.sin(a) * .21, math.cos(a) * .21, .02) for a in np.linspace(i * 2 * pi / 5, (i + 1) * 2 * pi / 5, 7)], .019, P['red'], 8) for i in range(5)]; [m.tube([(0, 0, 0), (math.sin(a) * .20, math.cos(a) * .20, .02)], .012, P['red'], 6) for a in np.linspace(0, 2 * pi, 5, endpoint=False)]; m.cyl((0, 0, -.03), .035, .06, P['iron'], 12, (0, 0, 1))
@thing
def crank(m): m.cyl((0, 0, -.02), .045, .05, P['iron'], 12, (0, 0, 1)); m.box((0, .09, .02), (.036, .22, .022), P['steel'], .006); m.cyl((0, .18, .025), .02, .13, P['yellow'], 10, (0, 0, 1), .006)
@thing
def button(m): m.cyl((0, 0, 0), .075, .045, own(0xFF4A2A, 3), 16, (0, 0, 1), .012)
@thing
def holdpad(m): m.box((0, .02, .018), (.27, .31, .012), P['black'], .006); m.box((0, .02, .026), (.23, .27, .006), own(0x7DF0FF, 2), .004); [m.box((x, y, .031), (.034, l, .005), P['black'], .002) for x, y, l in ((-.06, .08, .10), (0, .095, .12), (.06, .08, .10))]; m.box((0, -.015, .031), (.15, .09, .005), P['black'], .002)
@thing
def reader(m): m.box((0, .135, .03), (.10, .018, .014), own(0xFFFFFF, 7), .003)
@thing
def socket(m): m.lathe((0, -.015, 0), [(.155, 0), (.165, .004), (.165, .02), (.155, .024)], own(0xFFFFFF, 5), 20)
# ---- what hangs from the ceiling: from its hook at the origin down to one metre below it
def link(m, y, a, r=.016, l=.052): c, s = math.cos(a), math.sin(a); p = [(math.sin(t) * r, math.cos(t) * l / 2) for t in np.linspace(0, 2 * pi, 9)]; m.tube([(x * c, y + h, x * s) for x, h in p], .0042, P['steel'], 5)
@thing
def hangchain(m):
    m.cyl((0, -.02, 0), .035, .02, P['iron'], 10); [link(m, -.05 - i * .042, (i % 2) * pi / 2 + .1) for i in range(19)]; m.tube(smooth([(0, -.85, 0), (0, -.89, 0), (.034, -.93, 0), (.030, -.985, 0), (-.012, -1.0, 0), (-.034, -.965, 0), (-.030, -.94, 0)], 3), .009, P['yellow'], 7)
@thing
def hangcable(m):
    r = np.random.default_rng(5); m.box((0, -.012, 0), (.12, .024, .08), P['iron'], .004)
    for i, (c, l) in enumerate((('black', .98), ('charcoal', .80), ('red', .62), ('black', .46))): x, z = (i - 1.5) * .024, r.uniform(-.02, .02); m.tube(smooth([(x, 0, z)] + [(x + r.uniform(-.035, .035) * (k + 1) * .5, -l * (k + 1) / 4, z + r.uniform(-.035, .035) * (k + 1) * .5) for k in range(4)], 4), .0085 if i < 2 else .006, P[c], 6)
    m.cyl((.0, -.99, 0), .006, .03, P['brass'], 6)
@thing
def hangroot(m):
    r = np.random.default_rng(8); c = M('growth', 0x8A5450)
    for i in range(6): a = i * 1.05; l = r.uniform(.45, 1.0); m.tube(smooth([(math.sin(a) * .05, .01, math.cos(a) * .05)] + [(math.sin(a + k * .5) * r.uniform(.02, .07), -l * (k + 1) / 4, math.cos(a + k * .5) * r.uniform(.02, .07)) for k in range(4)], 4), .012 * (1.25 - .5 * l), c, 6)
    blob(m, [((0, -.01, 0), .07), ((.05, -.02, .02), .05), ((-.04, -.02, -.03), .05), ((.01, -.46, .02), .026), ((-.03, -.70, .01), .02)], 12, 'growth', .022, 0xA8605E)
# ---- what stands about and is pushed: the middle is 30 cm above the floor
@thing
def Trolley(m):
    for y in (-.16, .20): m.box((0, y, 0), (.44, .018, .64), P['steel'], .005); [m.box((s * .215, y + .022, 0), (.012, .034, .64), P['steel'], .004) for s in (1, -1)]; [m.box((0, y + .022, s * .315), (.42, .034, .012), P['steel'], .004) for s in (1, -1)]
    for x in (-.20, .20):
        for z in (-.29, .29): m.cyl((x, -.20, z), .011, .44, P['iron'], 8); m.box((x, -.225, z), (.026, .04, .04), P['iron'], .004); m.cyl((x - .011, -.265, z + .012), .035, .022, P['rubber'], 12, (1, 0, 0), .004); m.cyl((x - .013, -.265, z + .012), .014, .026, P['steel'], 8, (1, 0, 0))
        m.tube(smooth([(x, .22, -.29), (x, .36, -.33), (x * .92, .42, -.36)], 4), .011, P['iron'], 7)
    m.cyl((-.19, .42, -.36), .015, .38, P['rubber'], 10, (1, 0, 0)); m.box((.06, -.10, .08), (.22, .10, .26), P['blue'], .008); m.box((-.12, -.115, -.12), (.14, .07, .18), P['white'], .006); m.box((-.05, .225, .12), (.20, .03, .26), P['charcoal'], .008); m.cyl((.12, .21, -.10), .035, .10, P['white'], 12); m.cyl((.12, .31, -.10), .02, .025, P['red'], 10); m.decal((.06, -.095, .2105), .16, .06, 'hazard', (0, 0, 1))
@thing
def Crate(m):
    m.box((0, 0, 0), (.56, .56, .74), P['grey'], .012)
    for x in (-.27, .27):
        for y in (-.27, .27): m.box((x, y, 0), (.05, .05, .76), P['iron'], .008)
    for z in (-.36, .36): [m.box((0, y, z), (.56, .05, .05), P['iron'], .008) for y in (-.27, .27)]; [m.box((x, 0, z), (.05, .56, .05), P['iron'], .008) for x in (-.27, .27)]; s = 1 if z > 0 else -1; m.tube(smooth([(-.09, .06, z), (-.09, .06, z + s * .05), (.09, .06, z + s * .05), (.09, .06, z)], 3), .011, P['steel'], 7); m.decal((0, -.12, z + s * .0115), .40, .08, 'hazard', (0, 0, s))
    m.box((0, .286, 0), (.42, .012, .60), P['yellow'], .004); m.box((0, .295, 0), (.10, .012, .20), P['black'], .003)
@thing
def Basket(m):
    """A laundry basket on wheels: a canvas bag in a frame, large enough to sit in."""
    a, t, b = .37, .42, -.20; c = M('fabric', 0xB9B29C)
    for s in (1, -1):
        for sw in (0, 1):
            f = lambda x, y, z: (z, y, x) if sw else (x, y, z); n = f(0, 0, s)
            for i in range(6):
                x0, x1 = -a + i * a / 3, -a + (i + 1) * a / 3; k = lambda x: .014 * math.sin(x * 31 + sw)
                for d, g in ((0, 1), (-.012, -1)): m.quad(f(x0 * .86, b, s * (a * .86 + d + k(x0))), f(x1 * .86, b, s * (a * .86 + d + k(x1))), f(x1, t, s * (a + d)), f(x0, t, s * (a + d)), c, normal=np.array(n) * g)
    m.quad((-.31, b, -.31), (.31, b, -.31), (.31, b, .31), (-.31, b, .31), c, normal=(0, 1, 0)); m.box((0, b - .012, 0), (.68, .02, .68), P['iron'], .004); q = [(-a, t, -a), (a, t, -a), (a, t, a), (-a, t, a), (-a, t, -a)]; [m.tube([q[i], q[i + 1]], .016, P['steel'], 8, True) for i in range(4)]
    for x in (-1, 1):
        for z in (-1, 1): m.tube([(x * a, t, z * a), (x * .33, b - .01, z * .33)], .012, P['steel'], 7); m.box((x * .30, b - .035, z * .30), (.03, .04, .04), P['iron'], .004); m.cyl((x * .30, -.262, z * .30), .036, .026, P['rubber'], 12, (1, 0, 0), .004)
    m.box((0, .24, a + .004), (.30, .16, .004), P['sheet'], .001); m.box((0, .24, a + .007), (.24, .03, .003), P['blue'], .001); [m.box((x, b + .035 + .02 * i, z), (.30, .05, .26), P[k], .02, yaw=y) for i, (x, z, k, y) in enumerate(((-.12, .10, 'sheet', .3), (.12, -.08, 'clothblue', -.5), (.05, .14, 'sheet', 1.0)))]
@thing
def Partition(m):
    """A folding screen on wheels, three frames with cloth in them."""
    for i, (x, y) in enumerate(((-.56, .22), (0, -.22), (.56, .22))):
        R = roty(y); q = Mesh(); q.tube([(-.27, -.20, 0), (-.27, 1.44, 0), (.27, 1.44, 0), (.27, -.20, 0), (-.27, -.20, 0)], .014, P['steel'], 7); n = 9
        for j in range(n):
            x0, x1 = -.255 + j * .51 / n, -.255 + (j + 1) * .51 / n; z0, z1 = .010 * math.cos(j * pi), .010 * math.cos((j + 1) * pi)
            for g in (1, -1): q.quad((x0, -.12, z0 + g * .002), (x1, -.12, z1 + g * .002), (x1, 1.40, z1 + g * .002), (x0, 1.40, z0 + g * .002), M('fabric', 0x7E9A94), normal=(0, 0, g))
        [(q.box((s * .27, -.225, 0), (.03, .05, .16), P['iron'], .006), q.cyl((s * .27, -.272, .06), .026, .02, P['rubber'], 10, (1, 0, 0)), q.cyl((s * .27, -.272, -.06), .026, .02, P['rubber'], 10, (1, 0, 0))) for s in ((-1, 1) if i != 1 else ())]; m.append(q, (x, 0, 0), R)
# ---- things to carry
def grip(m, c, h, r=.018, mat='rubber'): m.cyl((c[0], c[1] - h / 2, c[2]), r, h, P[mat], 10)
@thing
def FuelCell(m):
    m.cyl((0, -.15, 0), .085, .05, P['yellow'], 14); m.cyl((0, -.10, 0), .066, .19, own(0x5FFFE0, 5), 14, caps=''); m.cyl((0, .09, 0), .085, .05, P['yellow'], 14); [m.box((math.sin(a) * .078, -.005, math.cos(a) * .078), (.018, .2, .012), P['charcoal'], .004, yaw=a) for a in np.linspace(0, 2 * pi, 4, endpoint=False)]; m.tube([(-.06, .13, 0), (-.05, .19, 0), (.05, .19, 0), (.06, .13, 0)], .013, P['black'], 8); m.decal((0, .115, .086), .09, .035, 'hazard', (0, 0, 1))
def sample(c):
    def f(m): m.cyl((0, -.10, 0), .045, .03, P['steel'], 12); m.cyl((0, -.07, 0), .036, .13, glow(c, 3), 12, caps=''); m.cyl((0, .06, 0), .045, .035, P['steel'], 12); m.lathe((0, -.055, 0), [(.041, 0), (.041, .012)], P['charcoal'], 12); m.lathe((0, .035, 0), [(.041, 0), (.041, .012)], P['charcoal'], 12); m.cyl((0, .095, 0), .018, .012, P['black'], 8)
    return f
T.update(SampleA=sample(0xFF6A4A), SampleB=sample(0x8CFF6A), SampleC=sample(0x6AB8FF))
def card(c):
    def f(m): m.box((0, 0, 0), (.115, .008, .165), P['white'], .003); m.box((0, .001, .055), (.113, .008, .045), M('paint', c), .002); m.box((-.02, .001, -.02), (.05, .008, .055), P['charcoal'], .002); m.box((.03, .0015, -.055), (.03, .008, .02), P['brass'], .002); m.box((0, .003, .0775), (.09, .006, .006), glow(c, 6), .001)
    return f
T.update(KeycardAmber=card(0xFFA030), KeycardTeal=card(0x2FE0C8))
@thing
def Gear(m):
    m.cyl((0, -.02, 0), .10, .04, P['iron'], 20, bevel=.008); m.cyl((0, -.03, 0), .042, .06, P['steel'], 14); [m.box((math.sin(a) * .11, 0, math.cos(a) * .11), (.024, .034, .032), P['iron'], .005, yaw=a) for a in np.linspace(0, 2 * pi, 14, endpoint=False)]; [m.box((math.sin(a) * .07, .021, math.cos(a) * .07), (.012, .006, .05), P['charcoal'], .002, yaw=a) for a in np.linspace(0, 2 * pi, 6, endpoint=False)]
@thing
def Pump(m): m.cyl((-.10, 0, 0), .06, .15, P['blue'], 14, (1, 0, 0)); m.lathe((.05, 0, 0), [(.075, 0), (.085, .01), (.085, .05), (.075, .06), (1e-3, .06)], P['charcoal'], 14, (1, 0, 0)); m.cyl((.08, .03, 0), .024, .09, P['steel'], 10); m.cyl((.08, .11, 0), .036, .015, P['steel'], 10); m.box((-.03, -.07, 0), (.14, .02, .12), P['iron'], .005); m.box((-.04, .065, 0), (.06, .02, .05), P['yellow'], .004)
@thing
def Board(m):
    m.box((0, 0, 0), (.20, .012, .15), M('paint', 0x1E5A46), .002); r = np.random.default_rng(3)
    for i in range(3):
        for j in range(2): m.box((-.06 + i * .055, .012, -.035 + j * .06), (.034, .014, .026), P['black'], .003)
    m.box((.075, .016, .03), (.03, .022, .03), P['steel'], .004); [m.cyl((.07, .006, -.05 + i * .02), .006, .02, P['copper'], 8) for i in range(3)]; m.box((0, .002, .078), (.14, .008, .012), P['brass'], .001); m.box((.085, .01, -.06), (.01, .008, .01), glow(0xFF6A3C, 8), .001)
def chem(c):
    def f(m): m.cyl((0, -.09, 0), .052, .11, glow(c, 2.4), 14, caps='b'); m.lathe((0, .02, 0), [(.052, 0), (.045, .02), (.02, .035), (.02, .055)], P['white'], 14); m.cyl((0, .07, 0), .026, .03, P['black'], 10); m.lathe((0, -.06, 0), [(.0535, 0), (.0535, .045)], P['white'], 14); m.decal((0, -.038, .054), .04, .04, 'warning:toxic', (0, 0, 1)) if 'warning:toxic' in kit.SHEET['rects'] else None
    return f
T.update(ChemRed=chem(0xFF4A3A), ChemGreen=chem(0x6CFF5A), ChemBlue=chem(0x4A8CFF))
@thing
def Decoy(m): m.lathe((0, -.045, 0), [(1e-3, 0), (.055, .004), (.068, .025), (.068, .06), (.052, .078), (1e-3, .082)], P['charcoal'], 16); m.lathe((0, .0, 0), [(.0685, 0), (.071, .006), (.071, .012), (.0685, .018)], own(0xFFB040, 7), 16); [m.box((math.sin(a) * .045, .036, math.cos(a) * .045), (.012, .006, .03), P['steel'], .002, yaw=a) for a in np.linspace(0, 2 * pi, 8, endpoint=False)]; m.cyl((0, .035, 0), .018, .012, P['red'], 10)
@thing
def Flare(m): m.cyl((0, -.11, 0), .018, .20, P['red'], 10); m.cyl((0, -.13, 0), .021, .03, P['black'], 10); m.cyl((0, .09, 0), .014, .025, own(0xFF5030, 12), 8); m.lathe((0, -.02, 0), [(.0188, 0), (.0188, .03)], P['white'], 10)
@thing
def Stabiliser(m): m.cyl((0, -.07, 0), .02, .11, glow(0x7DF0FF, 4), 12, caps=''); m.cyl((0, .04, 0), .024, .04, P['white'], 12); m.cyl((0, .08, 0), .010, .03, P['steel'], 8); m.cyl((0, .11, 0), .0025, .035, P['steel'], 5); m.cyl((0, -.09, 0), .024, .022, P['white'], 12); m.cyl((0, -.125, 0), .008, .035, P['steel'], 8); m.cyl((0, -.135, 0), .022, .012, P['red'], 12); [m.box((x, .05, 0), (.03, .012, .024), P['white'], .004) for x in (-.03, .03)]
@thing
def MotionDetector(m): m.box((0, .01, .02), (.12, .055, .16), P['charcoal'], .014); m.box((0, .042, .03), (.09, .01, .10), P['black'], .004); m.lathe((0, .0445, .03), [(.036, 0), (.038, .004), (.036, .006)], own(0x7DFFB0, 5), 18); m.box((0, .047, .03), (.004, .003, .07), own(0x7DFFB0, 5), .001); grip(m, (0, -.05, -.02), .09, .02); m.tube([(.045, .03, -.05), (.05, .13, -.07)], .004, P['steel'], 6); m.lathe((0, .01, .10), [(.028, 0), (.03, .012), (1e-3, .02)], P['iron'], 12, (0, 0, 1))
@thing
def Lockdown(m): m.box((0, 0, 0), (.17, .20, .045), P['charcoal'], .014); m.box((0, .035, .024), (.12, .07, .01), own(0xFF4A2A, 5), .003); [m.box((x, y, 0), (.045, .045, .06), P['yellow'], .01) for x in (-.075, .075) for y in (-.09, .09)]; m.tube([(-.05, -.04, .03), (-.045, -.045, .06), (.045, -.045, .06), (.05, -.04, .03)], .009, P['steel'], 6); m.decal((0, .085, .0235), .10, .02, 'hazard', (0, 0, 1))
@thing
def Distraction(m): m.cyl((0, -.065, 0), .032, .11, P['deep'], 12); m.lathe((0, -.03, 0), [(.0328, 0), (.0328, .02)], P['yellow'], 12); m.cyl((0, .045, 0), .016, .03, P['steel'], 8); m.box((.014, .055, 0), (.012, .09, .02), P['steel'], .003, rot=rotz(-.25)); m.tube([(-.016 + .016 * math.cos(a) - .012, .07 + .016 * math.sin(a), 0) for a in np.linspace(0, 2 * pi, 9)], .002, P['brass'], 4); m.box((0, .0, .033), (.012, .012, .004), own(0xFFFFFF, 10), .001)
@thing
def Medkit(m): m.box((0, -.02, 0), (.22, .15, .09), P['white'], .018); m.box((0, -.02, .0455), (.075, .024, .004), P['red'], .001); m.box((0, -.02, .0455), (.024, .075, .004), P['red'], .001); m.box((0, -.02, -.0455), (.075, .024, .004), P['red'], .001); m.tube([(-.05, .055, 0), (-.045, .085, 0), (.045, .085, 0), (.05, .055, 0)], .009, P['black'], 8); [m.box((x, .02, .046), (.03, .03, .012), P['steel'], .004) for x in (-.08, .08)]
@thing
def Bottle(m): m.lathe((0, -.13, 0), [(1e-3, 0), (.034, 0), (.037, .01), (.037, .14), (.014, .19), (.013, .235), (.016, .24), (.016, .25), (1e-3, .25)], M('plastic', 0x2F5E3E), 12)
@thing
def Can(m): m.cyl((0, -.06, 0), .033, .12, P['orange'], 12); m.lathe((0, -.02, 0), [(.0337, 0), (.0337, .04)], P['white'], 12)
@thing
def Wrench(m): m.box((0, 0, 0), (.028, .20, .012), P['steel'], .004); [m.box((x, .125, 0), (.022, .055, .016), P['steel'], .004) for x in (-.024, .024)]; m.box((0, .10, 0), (.07, .03, .016), P['steel'], .004); m.lathe((0, -.115, -.008), [(.013, 0), (.026, 0), (.026, .016), (.013, .016)], P['steel'], 12, (0, 0, 1))
@thing
def Mug(m): m.lathe((0, -.05, 0), [(1e-3, 0), (.036, 0), (.04, .008), (.04, .095), (.036, .095), (.035, .012), (1e-3, .012)], P['white'], 14); m.tube([(.038, .025, 0), (.066, .018, 0), (.066, -.022, 0), (.038, -.03, 0)], .007, P['white'], 6); m.lathe((0, -.02, 0), [(.0407, 0), (.0407, .02)], P['teal'], 14)
@thing
def Box(m): m.box((0, 0, 0), (.24, .18, .20), M('wood', 0xA98C62), .004); m.box((0, .0905, 0), (.05, .003, .20), M('plastic', 0xB59F70), .001); m.box((0, 0, .1005), (.05, .18, .002), M('plastic', 0xB59F70), .001)
@thing
def Note(m): m.box((0, 0, 0), (.15, .006, .21), P['wood'], .002); m.box((0, .005, -.005), (.135, .003, .185), P['white'], .001); m.box((0, .008, .095), (.06, .01, .02), P['steel'], .003); [m.box((-.01 * (i % 2), .0068, .06 - i * .018), (.10 - .02 * (i % 2), .001, .004), P['charcoal'], .0003) for i in range(8)]; m.box((.05, .007, -.07), (.02, .002, .02), glow(0x7DF0FF, 6), .0005)
# ---- what one finds when one is alone
@thing
def Recorder(m): m.box((0, 0, 0), (.075, .13, .026), P['charcoal'], .010); m.box((0, .028, .0135), (.054, .034, .004), P['black'], .002); m.box((0, .028, .0162), (.044, .004, .001), own(0xFF7A40, 7), .0004); [m.cyl((x, -.018, .013), .013, .006, P['steel'], 12, (0, 0, 1), .002) for x in (-.017, .017)]; [m.box((x, -.046, .0145), (.013, .012, .006), P['red'] if x < 0 else P['light'], .002) for x in (-.02, 0, .02)]; m.box((.0385, .0, 0), (.004, .07, .012), P['steel'], .001); m.cyl((-.022, .072, 0), .006, .018, P['steel'], 8); m.decal((0, .055, .0135), .05, .010, 'label:serial', (0, 0, 1))
@thing
def Specimen(m):
    m.lathe((0, -.085, 0), [(1e-3, 0), (.052, 0), (.055, .006), (.055, .022), (.050, .026)], P['steel'], 14); m.lathe((0, .055, 0), [(.050, 0), (.055, .004), (.055, .024), (.044, .034), (1e-3, .034)], P['steel'], 14); m.lathe((0, -.06, 0), [(.030, 0), (.030, .004), (1e-3, .004)], glow(0x9FFFE0, 6), 12); blob(m, [((0, -.012, 0), .024), ((.010, .014, .004), .017), ((-.008, -.032, .004), .016), ((.004, .034, 0), .009)], 61, 'growth', .008, 0xC08A80); [m.tube([(math.sin(a) * .048, -.062, math.cos(a) * .048), (math.sin(a) * .048, .058, math.cos(a) * .048)], .0028, P['steel'], 5) for a in np.linspace(0, 2 * pi, 6, endpoint=False)]
@thing
def Design(m): m.box((0, 0, 0), (.17, .012, .22), P['deep'], .004); m.box((0, .008, 0), (.155, .004, .205), M('plastic', 0x2C6A8A), .001); [m.box((x, .0105, z), (w, .001, d), M('plastic', 0xBFE6F2), .0003) for x, z, w, d in ((0, .085, .14, .002), (0, -.085, .14, .002), (-.07, 0, .002, .17), (.07, 0, .002, .17), (-.02, .02, .07, .002), (-.02, -.04, .07, .002), (-.055, -.01, .002, .06), (.015, -.01, .002, .06), (.045, .055, .03, .002), (.045, .045, .03, .002), (.045, .035, .02, .002))]; m.box((0, .012, .108), (.05, .012, .018), P['steel'], .003); m.box((.055, .0115, -.07), (.016, .002, .016), glow(0x7DF0FF, 6), .0005)
@thing
def Keepsake(m):
    """A photograph in a frame somebody carried on them."""
    m.box((0, 0, 0), (.105, .140, .010), P['wooddark'], .004); m.box((0, 0, .0045), (.086, .120, .004), P['white'], .001); m.box((0, .012, .0068), (.074, .086, .001), M('plastic', 0x7F8F86), .0002); m.box((0, -.014, .0076), (.074, .034, .001), M('plastic', 0x54604A), .0002); [(m.box((x, -.004 + h * .3, .0084), (.013, h, .001), M('plastic', c), .0002), m.cyl((x, h * .8 + .003, .0082), .0062, .0012, M('plastic', 0xC79A7C), 10, (0, 0, 1))) for x, h, c in ((-.018, .040, 0x33465C), (.004, .036, 0x8A4B3C), (.022, .022, 0xC9B45A))]; m.box((0, -.05, .0068), (.05, .004, .001), P['charcoal'], .0002); m.box((0, 0, -.006), (.02, .09, .003), P['iron'], .001)
@thing
def MatParts(m): m.box((0, 0, 0), (.10, .014, .075), M('paint', 0x1E5A46), .002); [m.box((x, .013, z), (.024, .012, .018), P['black'], .002) for x, z in ((-.026, .012), (.012, -.014))]; m.cyl((.034, .006, .020), .009, .022, P['copper'], 10); m.cyl((-.036, .006, -.022), .006, .016, M('plastic', 0x3A5A9A), 8); m.tube([(.045, .008, -.02), (.06, .03, -.01), (.035, .045, .01), (.0, .03, .03)], .003, P['red'], 5); m.tube([(.045, .008, -.028), (.068, .022, -.03), (.05, .04, -.04)], .003, P['teal'], 5); m.box((.02, .010, .030), (.008, .006, .008), glow(0x7DF0FF, 6), .001)
@thing
def MatBio(m): m.lathe((0, -.05, 0), [(1e-3, 0), (.034, 0), (.036, .005), (.036, .070), (.030, .078)], Mat('plastic', 0x7BBF6A, 1.4, ALWAYS), 12); m.cyl((0, .026, 0), .037, .020, P['green'], 12, bevel=.004); m.lathe((0, -.032, 0), [(.0368, 0), (.0368, .032)], P['white'], 12); m.box((0, -.016, .0372), (.022, .018, .001), P['green'], .0003)
@thing
def MatMeds(m): m.cyl((0, -.05, 0), .028, .075, M('plastic', 0xB4602E), 12, bevel=.004); m.cyl((0, .025, 0), .031, .020, P['white'], 12, bevel=.004); m.lathe((0, -.038, 0), [(.0288, 0), (.0288, .046)], P['white'], 12); m.box((0, -.015, .0292), (.018, .005, .001), P['red'], .0002); m.box((0, -.015, .0292), (.005, .018, .001), P['red'], .0002)
@thing
def MatMetal(m): R = roty(.4); m.box((0, 0, 0), (.13, .012, .05), P['steel'], .003, rot=rotz(.10)); m.box((.01, .016, .005), (.11, .010, .040), P['rust'], .003, rot=R); m.tube([(-.055, .030, -.02), (.05, .028, .028)], .009, P['iron'], 8); [m.cyl((x, .008, z), .010, .010, P['brass'], 6, bevel=.002) for x, z in ((.045, -.018), (-.03, .022))]
@thing
def MatChem(m): m.lathe((0, -.06, 0), [(1e-3, 0), (.034, 0), (.036, .006), (.030, .055), (.014, .080), (.014, .098)], glow(0xE8D24A, 1.8), 12); m.cyl((0, .036, 0), .017, .020, P['black'], 10, bevel=.003); m.lathe((0, -.046, 0), [(.0358, 0), (.0325, .026)], P['amber'], 12)
@thing
def MatCells(m): [(m.cyl((x, -.045, z), .015, .072, P['charcoal'], 10, bevel=.003), m.lathe((x, -.030, z), [(.0155, 0), (.0155, .018)], P['yellow'], 10), m.cyl((x, .027, z), .007, .008, P['brass'], 8)) for x, z in ((-.018, -.010), (.018, -.010), (0, .020))]; m.lathe((0, -.018, 0), [(.036, 0), (.037, .004), (.037, .012), (.036, .016)], P['black'], 14); m.box((0, -.006, .036), (.010, .005, .003), glow(0x7DFFB0, 7), .001)
@thing
def Serum(m): m.cyl((0, -.075, 0), .026, .13, glow(0xFFC24A, 5), 14, caps=''); m.lathe((0, .055, 0), [(.026, 0), (.031, .004), (.031, .030), (.022, .040), (1e-3, .042)], P['white'], 14); m.lathe((0, -.105, 0), [(1e-3, 0), (.024, 0), (.031, .008), (.031, .030), (.026, .034)], P['white'], 14); m.cyl((0, .097, 0), .009, .020, P['steel'], 8); m.cyl((0, .117, 0), .0025, .030, P['steel'], 5); [m.box((math.sin(a) * .030, -.01, math.cos(a) * .030), (.005, .13, .005), P['steel'], .001, yaw=a) for a in np.linspace(0, 2 * pi, 3, endpoint=False)]; m.lathe((0, .008, 0), [(.0268, 0), (.0268, .012)], P['charcoal'], 14)
@thing
def Module(m): m.box((0, 0, 0), (.14, .06, .19), P['deep'], .010); m.box((0, .032, .01), (.11, .008, .13), P['charcoal'], .003); [m.box((0, .038, -.035 + i * .022), (.09, .008, .010), P['steel'], .002) for i in range(5)]; [m.box((-.054 + i * .018, 0, .098), (.008, .028, .010), P['brass'], .001) for i in range(7)]; m.box((0, .005, -.0965), (.09, .014, .004), own(0x7DF0FF, 7), .001); m.tube([(-.04, .02, -.095), (-.035, .02, -.125), (.035, .02, -.125), (.04, .02, -.095)], .007, P['yellow'], 6); m.decal((.0, -.004, -.0965), .10, .014, 'label:serial', (0, 0, -1), off=.002) if 'label:serial' in kit.SHEET['rects'] else None
@thing
def Charge(m): [m.cyl((x, -.10, 0), .026, .19, M('plastic', 0xA03A2E), 12, bevel=.004) for x in (-.027, .027)]; m.cyl((0, -.10, .044), .026, .19, M('plastic', 0xA03A2E), 12, bevel=.004); [m.box((0, y, .015), (.116, .018, .096), P['black'], .006) for y in (-.06, .05)]; m.box((0, -.002, .078), (.070, .070, .026), P['charcoal'], .006); m.box((0, .012, .0925), (.050, .020, .004), own(0xFF4A2A, 8), .001); m.tube([(-.025, .09, 0), (-.03, .12, .03), (-.02, .05, .085)], .004, P['yellow'], 5); m.tube([(.025, .09, 0), (.032, .125, .03), (.02, .05, .085)], .004, P['red'], 5)
@thing
def Flower(m):
    m.tube([(0, -.16, 0), (.006, -.09, .004), (0, -.01, 0)], .006, P['growthdark'], 6); u0 = np.array((0., 1., 0.))
    for ring, (n, l, t, w) in enumerate(((6, .070, .95, .024), (5, .055, .45, .018))):
        for i in range(n):
            a = (i + ring * .5) * 2 * pi / n; d = np.array((math.sin(a), 0, math.cos(a))); s = np.cross(u0, d); p = [np.array((0, -.004, 0)) + d * l * k * t + u0 * l * (k * (1.05 - t * .5) - .25 * k * k * t) for k in (0, .35, .75, 1)]; b = (.005, w * .8, w, .003)
            for j in range(3): [m.quad(p[j] - s * b[j], p[j] + s * b[j], p[j + 1] + s * b[j + 1], p[j + 1] - s * b[j + 1], Mat('growth', 0xF2DFC4 if ring else 0xE0B9A6, .5 + .5 * ring, ALWAYS), normal=np.cross(s, p[j + 1] - p[j]) * q) for q in (1, -1)]
    m.lathe((0, .002, 0), [(1e-3, 0), (.010, .004), (.012, .016), (.005, .024), (1e-3, .025)], glow(0x7DF0FF, 7), 8)
# ---- to fight with. Rods stand up along y, whatever fires points along +z; the grip is at the origin.
def wrapped(m, lo, hi, r, mat='rubber'):
    m.cyl((0, lo, 0), r, hi - lo, P[mat], 10, bevel=.003); [m.lathe((0, y, 0), [(r + .0004, 0), (r + .0028, .004), (r + .0004, .009)], P['black'], 10) for y in np.arange(lo + .012, hi - .012, .019)]
@thing
def Baton(m):
    wrapped(m, -.075, .075, .0165); m.cyl((0, -.098, 0), .021, .026, P['charcoal'], 10, bevel=.005); m.lathe((0, .075, 0), [(.017, 0), (.031, .006), (.031, .018), (.020, .028)], P['yellow'], 14); m.box((0, .118, 0), (.036, .040, .036), P['charcoal'], .006); m.box((0, .118, .0185), (.012, .026, .004), own(0xFFFFFF, 5), .001)
    m.cyl((0, .136, 0), .013, .250, P['dark'], 10); [m.tube([(x, .150, 0), (x * 1.35, .200, .004), (x, .260, 0), (x * 1.35, .320, -.004), (x, .372, 0)], .0036, P['copper'], 6) for x in (-.016, .016)]; [m.lathe((0, y, 0), [(.0135, 0), (.0225, .003), (.0225, .009), (.0135, .012)], P['black'], 12) for y in (.17, .235, .30)]
    m.cyl((0, .384, 0), .019, .030, P['black'], 12, bevel=.004); [(m.tube([(x, .410, 0), (x * 1.5, .435, 0), (x * 1.1, .468, 0)], .0052, P['steel'], 7), m.cyl((x * 1.1, .462, 0), .0075, .014, own(0xFFFFFF, 14), 8, bevel=.003)) for x in (-.014, .014)]; m.box((0, .425, 0), (.006, .016, .010), own(0xFFFFFF, 12), .002); m.tube([(.014, -.085, .010), (.034, -.03, .018), (.028, .06, .016), (.012, .100, .010)], .0032, P['red'], 6)
@thing
def Staff(m):
    """Old wood, bronze, and a stone that burns between four claws."""
    m.lathe((0, -.36, 0), [(1e-3, 0), (.011, .012), (.015, .034), (.0165, .06)], P['brass'], 14); m.tube([(0, -.31, 0), (.004, -.22, .003), (-.002, -.10, -.002), (0, 0, 0), (.003, .12, .003), (-.003, .25, -.002), (0, .40, 0)], .0135, P['wooddark'], 12); wrapped(m, -.07, .07, .0155, 'clothred')
    [m.lathe((0, y, 0), [(.013, 0), (.0195, .004), (.0195, .012), (.013, .016)], P['brass'], 14) for y in (-.30, -.088, .074, .21, .385)]
    for k in range(3): m.tube([(math.cos(a) * .0165, y, math.sin(a) * .0165) for y, a in ((.10 + i * .012, k * 2 * pi / 3 + i * .62) for i in range(9))], .0024, P['copper'], 5)
    for k in range(4): a = k * pi / 2 + .4; c, s = math.cos(a), math.sin(a); m.tube([(c * .012, .39, s * .012), (c * .046, .435, s * .046), (c * .062, .50, s * .062), (c * .050, .57, s * .050), (c * .020, .625, s * .020), (c * .006, .668, s * .006)], .0058, P['brass'], 8); m.tube([(c * .050, .45, s * .050), (c * .080, .47, s * .080), (c * .094, .505, s * .094)], .0036, P['brass'], 6)
    m.lathe((0, .515, 0), [(1e-3, 0), (.018, .012), (.031, .040), (.030, .066), (.016, .098), (1e-3, .112)], own(0xFFFFFF, 3), 6); m.lathe((0, .425, 0), [(.012, 0), (.024, .010), (.014, .024)], P['copper'], 12)
def pistolgrip(m, lean=.25, h=.105, w=.030, d=.042, c='rubber'): m.box((0, -.030, -.012), (w, h, d), P[c], .009, rot=rotx(lean)); [m.box((0, -.052 + i * .017, .012 - i * .0042), (w + .003, .005, .006), P['black'], .001, rot=rotx(lean)) for i in range(4)]
def trigger(m, z=.030, y=.012): m.tube([(0, y + .014, z - .010), (0, y - .020, z - .004), (0, y - .022, z + .028), (0, y + .012, z + .036)], .0030, P['iron'], 6); m.box((0, y - .002, z + .004), (.007, .022, .006), P['steel'], .002, rot=rotx(-.25))
def flaregun(m, open):
    pistolgrip(m, c='rubber'); trigger(m); m.box((0, .040, -.012), (.032, .036, .058), M('plastic', 0xB4442A), .009); m.box((0, .066, -.034), (.010, .016, .014), P['steel'], .003, rot=rotx(-.4)); R = rotx(.62) if open else np.eye(3); at = np.array((0, .046, .022)); b = Mesh()
    b.cyl((0, .022, -.012), .0200, .185, M('plastic', 0xC2502E), 14, (0, 0, 1), bevel=.003); [b.cyl((0, .022, z), .0238, .010, P['charcoal'], 14, (0, 0, 1), bevel=.002) for z in (-.008, .080, .160)]; b.cyl((0, .022, .1735), .0150, .001, P['black'], 12, (0, 0, 1)); b.box((0, .048, .160), (.004, .010, .010), P['yellow'], .001); b.cyl((0, .022, -.0135), .0145, .003, own(0xFFFFFF, 5), 12, (0, 0, 1)); b.box((0, -.003, .055), (.018, .012, .100), P['charcoal'], .004)
    m.append(b, at, R); m.cyl((-.019, .044, .022), .0055, .038, P['steel'], 8, (1, 0, 0), bevel=.002)
@thing
def FlareGun(m): flaregun(m, False)
@thing
def FlareGunOpen(m): flaregun(m, True)
def boltgun(m, open):
    pistolgrip(m, .20, .115, .034, .046); trigger(m, .034, .014); m.box((0, .050, .050), (.062, .058, .210), P['amber'], .010); m.box((0, .058, -.075), (.050, .050, .060), P['charcoal'], .010); m.box((0, .046, -.150), (.030, .036, .100), P['iron'], .006); m.box((0, .036, -.205), (.040, .096, .022), P['rubber'], .009)
    [(m.cyl((x, .085, .02), .0115, .345, P['steel'], 12, (0, 0, 1), bevel=.002), m.cyl((x, .085, .352), .0145, .026, P['dark'], 12, (0, 0, 1), bevel=.003), m.cyl((x, .085, .3785), .0085, .001, P['black'], 10, (0, 0, 1))) for x in (-.018, .018)]
    m.cyl((0, .032, .150), .021, .185, P['red'], 14, (0, 0, 1), bevel=.007); m.cyl((0, .032, .335), .011, .022, P['brass'], 10, (0, 0, 1), bevel=.003); m.tube([(0, .032, .352), (.034, .040, .356), (.040, .060, .30), (.034, .066, .16)], .0050, P['hose'], 7); [m.box((0, .058, z), (.076, .072, .012), P['charcoal'], .004) for z in (.150, .290)]; m.box((0, -.002, .215), (.036, .030, .090), P['rubber'], .010)
    [m.box((.0315, .036, z), (.002, .012, .010), P['black'], .0005, rot=rotx(.6)) for z in np.arange(-.02, .13, .024)]; [m.cyl((x, .082, z), .0050, .006, P['steel'], 6) for x in (-.024, .024) for z in (-.04, .035)]; m.box((-.0325, .058, .08), (.004, .014, .030), own(0xFFFFFF, 6), .001)
    if open: m.box((0, .136, -.022), (.058, .010, .085), P['charcoal'], .004, rot=rotx(-1.15)); m.box((0, .092, .015), (.050, .006, .085), P['black'], .002)
    else: m.box((0, .098, .012), (.058, .012, .088), P['charcoal'], .004); m.box((0, .107, .012), (.012, .008, .040), P['steel'], .003)
@thing
def BoltGun(m): boltgun(m, False)
@thing
def BoltGunOpen(m): boltgun(m, True)
def one_bolt(m, at=(0, 0, 0), rot=None): b = Mesh(); b.cyl((0, 0, -.07), .0058, .118, P['steel'], 8, (0, 0, 1), bevel=.001); b.tube([(0, 0, .046), (0, 0, .060), (0, 0, .078)], .0052, P['iron'], 6); b.box((0, 0, .074), (.004, .004, .022), P['steel'], .0015); b.cyl((0, 0, -.076), .0098, .009, P['red'], 8, (0, 0, 1), bevel=.002); m.append(b, at, rot)
@thing
def BoltsOne(m): one_bolt(m)
@thing
def Bolts(m): [one_bolt(m, (x, y, z), roty(a)) for x, y, z, a in ((-.013, 0, 0, .03), (.012, 0, .008, -.04), (0, .015, -.004, .01))]; m.box((0, .006, -.006), (.048, .036, .014), P['rubber'], .005)
@thing
def Shells(m): [(m.cyl((x, 0, -.032), .0128, .060, P['red'], 12, (0, 0, 1), bevel=.002), m.cyl((x, 0, -.040), .0138, .010, P['brass'], 12, (0, 0, 1), bevel=.002), m.cyl((x, 0, .0275), .0105, .003, P['white'], 10, (0, 0, 1))) for x in (-.0145, .0145)]
def disperser(m, open):
    pistolgrip(m, .22, .110, .034, .044, 'black'); trigger(m, .032, .014); m.box((0, .050, .035), (.052, .052, .130), P['white'], .012); m.box((0, .050, .102), (.058, .058, .014), P['teal'], .004)
    m.cyl((0, .050, .108), .017, .060, P['steel'], 14, (0, 0, 1), bevel=.003); [m.cyl((0, .050, .165 + i * .016), .024 + i * .008, .014, P['black'], 16, (0, 0, 1), bevel=.004) for i in range(4)]; [m.cyl((math.cos(a) * .030, .050 + math.sin(a) * .030, .2285), .0040, .002, P['charcoal'], 8, (0, 0, 1)) for a in np.linspace(0, 2 * pi, 8, endpoint=False)]
    m.tube([(.022, .060, .06), (.050, .066, .09), (.048, .060, .15), (.022, .054, .185)], .0046, P['hose'], 7); m.cyl((-.036, .066, .055), .014, .010, P['steel'], 14, (1, 0, 0), bevel=.002); m.cyl((-.0425, .066, .055), .0105, .002, own(0xFFFFFF, 3), 14, (1, 0, 0))
    if not open: m.cyl((0, .080, .030), .023, .080, P['charcoal'], 14, bevel=.005); m.lathe((0, .096, .030), [(.0236, 0), (.0236, .044)], own(0xFFFFFF, 6), 14); m.cyl((0, .160, .030), .012, .010, P['steel'], 10, bevel=.002)
    else: m.cyl((0, .077, .030), .024, .008, P['black'], 14)
@thing
def Disperser(m): disperser(m, False)
@thing
def DisperserOpen(m): disperser(m, True)
def cart(c, bars):
    def f(m): m.cyl((0, -.045, 0), .023, .080, P['charcoal'], 14, bevel=.005); m.lathe((0, -.030, 0), [(.0236, 0), (.0236, .044)], own(0xFFFFFF, 6), 14); m.lathe((0, -.018, 0), [(.0242, 0), (.0242, .008)], M('paint', c), 14); m.cyl((0, .035, 0), .012, .010, P['steel'], 10, bevel=.002); [m.box((0, -.036 - i * .0045 + .004, .0232), (.018, .002, .002), P['white'], .0004) for i in range(bars)]
    return f
for _n, _c, _b in (('CartDaze', 0x8A3AB0, 1), ('CartSlow', 0x2A62A8, 2), ('CartClean', 0x2A9A74, 3), ('CartBlind', 0xB08A2A, 4)): T[_n] = cart(_c, _b)
@thing
def Cell(m): m.box((0, 0, 0), (.040, .078, .026), P['charcoal'], .006); [m.box((x, .042, 0), (.009, .008, .014), P['brass'], .001) for x in (-.011, .011)]; m.box((0, .004, .0135), (.022, .040, .002), own(0xFFFFFF, 6), .0006); m.box((0, -.030, 0), (.043, .008, .029), P['yellow'], .002)
@thing
def Pulser(m):
    pistolgrip(m, .16, .110, .034, .044, 'black'); m.box((0, .030, .012), (.046, .026, .090), P['dark'], .008); [m.cyl((0, .068, .000 + i * .030), .046 - .003 * i, .016, P['steel'] if i % 2 else P['charcoal'], 18, (0, 0, 1), bevel=.004) for i in range(5)]
    [m.box((math.sin(a) * .047, .068 + math.cos(a) * .047, .072), (.010, .010, .150), P['iron'], .003, rot=rotz(-a)) for a in np.linspace(0, 2 * pi, 3, endpoint=False) + .5]; m.cyl((0, .068, .146), .030, .010, own(0xFFFFFF, 10), 18, (0, 0, 1), bevel=.004); [m.tube([(math.sin(a) * .034, .068 + math.cos(a) * .034, .145), (math.sin(a + .5) * .046, .068 + math.cos(a + .5) * .046, .185), (math.sin(a + .9) * .026, .068 + math.cos(a + .9) * .026, .215)], .0050, P['growthdark'], 6) for a in np.linspace(0, 2 * pi, 5, endpoint=False)]
    blob(m, [((0, .068, -.022), .034), ((.014, .084, -.036), .020), ((-.016, .058, -.034), .018)], 77, 'growth', .008, 0xB06A70); m.tube([(.020, .080, -.04), (.056, .092, .01), (.052, .088, .07), (.036, .080, .12)], .0042, P['red'], 6); m.tube([(-.020, .056, -.04), (-.056, .050, .02), (-.050, .058, .09), (-.034, .064, .13)], .0042, P['teal'], 6); [m.box((-.016 + i * .016, .0445, .048), (.010, .004, .012), own(0xFFFFFF, 8), .001) for i in range(3)]
@thing
def Pipe(m): m.cyl((0, -.13, 0), .0165, .70, P['rust'], 10, bevel=.002); m.cyl((0, -.09, 0), .0180, .15, P['cloth'], 9, bevel=.003); [m.cyl((0, y, 0), .0245, .030, P['iron'], 8, bevel=.004) for y in (.46, .545)]; m.cyl((0, .505, 0), .0200, .045, P['iron'], 10, bevel=.002); m.tube([(0, .525, 0), (0, .56, .012), (0, .585, .045)], .0165, P['rust'], 9); m.cyl((0, .5852, .046), .0125, .002, P['black'], 8, (0, .4, .9))
@thing
def Axe(m):
    m.tube([(0, -.13, -.012), (0, -.06, .003), (0, .10, .002), (0, .32, -.003), (0, .50, 0), (0, .60, 0)], .0155, P['yellow'], 9); m.cyl((0, -.115, -.006), .0185, .13, P['rubber'], 9, bevel=.004); m.box((0, .548, .000), (.034, .074, .052), P['red'], .006); m.box((0, .552, .045), (.018, .064, .056), P['red'], .003)
    e = [(.060, .518, .586), (.095, .492, .604), (.108, .486, .610)]; t = (.0095, .0050, .0006)
    for i in range(2):
        (z0, a0, b0), (z1, a1, b1) = e[i], e[i + 1]; mt = P['red'] if i == 0 else P['steel']
        for s in (-1, 1): m.quad((s * t[i], a0, z0), (s * t[i], b0, z0), (s * t[i + 1], b1, z1), (s * t[i + 1], a1, z1), mt, normal=(s, 0, 0))
        m.quad((-t[i], b0, z0), (t[i], b0, z0), (t[i + 1], b1, z1), (-t[i + 1], b1, z1), mt, normal=(0, 1, 0)); m.quad((-t[i], a0, z0), (t[i], a0, z0), (t[i + 1], a1, z1), (-t[i + 1], a1, z1), mt, normal=(0, -1, 0))
    m.tube([(0, .550, -.020), (0, .548, -.060), (0, .530, -.105)], .0095, P['steel'], 7); m.box((0, .5895, 0), (.012, .008, .022), P['steel'], .002)
# ---- what comes off them. The cut end is at the origin, the rest hangs along +y.
def flesh(c=0x8A3438): return M('growth', c)
def cutend(m, r): m.cyl((0, .004, 0), r * .90, .026, flesh(0xB02A28), 12, bevel=.004); m.cyl((r * .15, -.022, 0), r * .30, .026, M('plastic', 0xC8B898), 8, bevel=.004); m.cyl((-r * .45, -.014, r * .2), r * .16, .016, M('plastic', 0xB8A888), 7, bevel=.003); [m.tube([(math.cos(a) * r * .7, .004, math.sin(a) * r * .7), (math.cos(a) * r * .8, -.022, math.sin(a) * r * .8), (math.cos(a + .4) * r * .7, -.045, math.sin(a + .4) * r * .7)], r * .10, flesh(0x7A1A1E), 5) for a in (.4, 1.9, 3.3, 5.0)]
def limb(L, r, skin, claw, fat):
    def f(m):
        cutend(m, r); n = 11; blob(m, [((.004 * math.sin(q * 5), r * .80 + (L - r * .8) * q, .006 * math.sin(q * 3)), r * (.86 + .20 * math.sin(min(1, q * 1.5) * 3.14) - .16 * q)) for q in np.linspace(0, 1, n)] + [((0, L + .03, .004), r * .95), ((0, L + .055, .008), r * .85)], 33, 'growth', max(.008, r * .16), skin)
        for i, a in enumerate((-.42, -.12, .16, .44)):
            u = np.array((math.sin(a), math.cos(a), .10)); b = np.array((0, L + .055, .006)) + u * .02; k = b + u * .065 * fat; e = k + (u + np.array((0, -.25, .85))) * .055 * fat; m.tube([b, k, e], r * .36, M('growth', skin), 6); m.tube([e, e + (u * .4 + np.array((0, -.1, .9))) * .022 * fat, e + (u * .2 + np.array((0, -.5, .9))) * .050 * fat], r * .20, M('plastic', claw), 5)
    return f
T['LimbLong'] = limb(.40, .028, 0xB49A8C, 0xB9AD94, 1.15); T['LimbHeavy'] = limb(.34, .080, 0x8A746A, 0x9A8A70, 1.5); T['LimbSoft'] = limb(.26, .046, 0x8A8576, 0xCFC6A4, .8)
@thing
def Gib0(m): blob(m, [((0, 0, 0), .026), ((.024, .006, .008), .018), ((-.016, .010, -.012), .017)], 12, 'growth', .010, 0x8A2A2C); m.tube([(-.02, .0, 0), (-.045, .012, .008), (-.062, .002, .02)], .0050, flesh(0x6A181C), 5)
@thing
def Gib1(m): blob(m, [((0, 0, 0), .019), ((.010, .022, .0), .016)], 13, 'growth', .008, 0x9A3A34); m.tube([(-.004, -.01, 0), (.004, -.04, .004), (.012, -.062, -.004)], .0070, M('plastic', 0xC8B898), 6)
# ---- what hides somebody: fronts of cupboards, curtains, loose panels. x is the width, y the height, +z faces the room.
def folds(m, w, h, mat, step=.085, deep=.024, low=0, hem=None):
    """Cloth that hangs in folds, seen from both sides."""
    n = max(6, 2 * round(w / step / 2)); X = np.linspace(-w / 2, w / 2, n + 1); Z = [deep * (1 if i % 2 else -1) * (.7 + .3 * math.sin(i * 2.3)) for i in range(n + 1)]; Y = [-h / 2 + low, -h / 2 + low + (h - low) * .5, h / 2]; K = (1.15, .95, .55)
    for i in range(n):
        for j in range(2):
            mt = (hem if hem is not None and (i // 2) % 3 == 1 else mat).of(.92 + .10 * (i % 2))
            for g in (1, -1): a, b, c, d = ((X[i], Y[j], Z[i] * K[j] + g * .0015), (X[i + 1], Y[j], Z[i + 1] * K[j] + g * .0015), (X[i + 1], Y[j + 1], Z[i + 1] * K[j + 1] + g * .0015), (X[i], Y[j + 1], Z[i] * K[j + 1] + g * .0015)); m.quad(a, b, c, d, mt, normal=(0, 0, g))
def curtain(m, w, h): folds(m, w, h, P['clothred']); [m.lathe((x, h / 2 - .02, 0), [(.016, -.004), (.024, 0), (.016, .004)], P['brass'], 8, (1, 0, 0)) for x in np.linspace(-w / 2 + .04, w / 2 - .04, max(3, int(w / .22)))]
def sheet_(m, w, h): folds(m, w, h, P['sheet'], .16, .014, h * .03, M('fabric', 0x8FA3AE)); [m.box((x, h / 2 - .02, 0), (.014, .07, .03), P['wood'], .003) for x in np.linspace(-w / 2 + .06, w / 2 - .06, max(2, int(w / .5)))]
def ivy(m, w, h):
    r = np.random.default_rng(int(w * 100 + h * 7)); n = int(w / .10)
    for i in range(n):
        x = -w / 2 + (i + .5) * w / n; l = h * r.uniform(.82, 1); m.tube([(x, h / 2, 0), (x + r.uniform(-.03, .03), h / 2 - l * .5, r.uniform(-.02, .02)), (x + r.uniform(-.04, .04), h / 2 - l, 0)], .006, M('growth', 0x54633A), 4)
        for y in np.arange(h / 2 - .03, h / 2 - l, -.085):
            a = r.uniform(0, 2 * pi); d = np.array((math.sin(a) * .9, -.55, math.cos(a) * .35)); d /= np.linalg.norm(d); u = np.cross(d, (0, 0, 1)); u /= np.linalg.norm(u); k = r.uniform(.055, .095); o = np.array((x, y, r.uniform(-.015, .015))); c = M('growth', int(r.choice([0x86B45E, 0x74A452, 0xA0BE62])))
            for g in (1, -1): m.quad(o, o + d * k * .55 + u * k * .42, o + d * k * 1.25, o + d * k * .55 - u * k * .42, c, normal=np.array((0, .2, g)))
def pull(m, x, y, l=.16, mat='steel'): m.tube([(x, y - l / 2, .012), (x, y - l / 2 + .012, .042), (x, y + l / 2 - .012, .042), (x, y + l / 2, .012)], .008, P[mat], 7)
def wooden(m, w, h, mat, cols, rows, frame=.07, trim=None):
    """Doors of a piece of furniture, with sunken fields."""
    m.box((0, 0, -.004), (w - .006, h - .006, .026), mat, .004); W, H = w / cols, h / rows
    for i in range(cols):
        for j in range(rows):
            x, y = -w / 2 + (i + .5) * W, -h / 2 + (j + .5) * H; [m.box((x + s * (W / 2 - frame / 2 - .004), y, .014), (frame, H - .010, .014), mat, .005) for s in (1, -1)]; [m.box((x, y + s * (H / 2 - frame / 2 - .005), .014), (W - frame * 2 - .008, frame, .014), mat, .005) for s in (1, -1)]
            if trim is not None: m.box((x, y, .0105), (W - frame * 2 - .05, H - frame * 2 - .05, .006), trim, .003)
def wardrobe(m, w, h): wooden(m, w, h, P['wood'], 2, 2, .08, P['wood'].of(.8)); [pull(m, s * .05, -.02, .20, 'brass') for s in (-1, 1)]
def cupboard(m, w, h): wooden(m, w, h, P['wood'].of(.85), 2, 1, .075, P['wood'].of(1.1)); [m.cyl((s * .055, h * .12, .034), .016, .026, P['brass'], 12, (0, 0, 1), .004) for s in (-1, 1)]
def drawer(m, w, h): wooden(m, w, h, P['wooddark'].of(1.25), 1, 3, .05, P['wood']); [m.box((s * w * .24, -h / 2 + (j + .5) * h / 3, .036), (.16, .020, .022), P['brass'], .006) for j in range(3) for s in (-1, 1)]
def fridge_(m, w, h):
    m.box((0, 0, 0), (w - .008, h - .008, .040), P['plasticwhite'], .014); m.box((0, h * .22, .0205), (w - .02, .012, .004), P['dark'], .001); m.box((w * .40, h * .02, .036), (.03, h * .34, .03), P['steel'], .008); m.box((-w * .3, h * .36, .022), (.18, .035, .006), P['steel'], .002)
    for x, y, c, a in ((-.18, .12, 'paper', .08), (.06, -.05, 'sheet', -.12), (-.24, -.18, 'paper', -.05)): m.box((x, y, .0225), (.15, .20, .002), P[c], .0006, rot=rotz(a)); m.cyl((x, y + .085, .026), .012, .008, P['red' if a > 0 else 'teal'], 10, (0, 0, 1))
def oven(m, w, h):
    m.box((0, 0, 0), (w - .008, h - .008, .036), P['steel'], .008); m.box((0, -.05, .019), (w * .66, h * .46, .008), P['iron'], .004); m.box((0, -.05, .0235), (w * .60, h * .40, .004), M('plastic', 0x1A1512), .001); m.tube([(-w * .36, h * .27, .02), (-w * .36, h * .27, .055), (w * .36, h * .27, .055), (w * .36, h * .27, .02)], .011, P['light'], 8); [m.cyl((-w * .34 + i * w * .17, h * .40, .026), .022, .022, P['black'], 14, (0, 0, 1), .004) for i in range(5)]; m.box((0, -h * .43, .02), (w * .8, .03, .006), P['dark'], .002)
def drum(m, w, h):
    m.box((0, 0, -.002), (w - .008, h - .008, .032), P['white'], .010); r = min(w, h) * .36; m.lathe((0, -.03, .014), [(r * .80, 0), (r * .98, .004), (r, .022), (r * .86, .032), (r * .76, .024)], P['steel'], 28, (0, 0, 1)); m.lathe((0, -.03, .016), [(r * .78, .020), (r * .55, .004), (1e-3, -.004)], M('plastic', 0x1C2A2E), 24, (0, 0, 1)); m.box((r * .93, -.03, .042), (.04, .13, .022), P['dark'], .008); m.box((0, h / 2 - .07, .016), (w - .05, .09, .006), P['light'], .003); [m.cyl((w * .22 + i * .07, h / 2 - .07, .028), .020, .02, P['dark'], 12, (0, 0, 1), .003) for i in range(3)]
def machine(m, w, h):
    m.box((0, 0, 0), (w - .008, h - .008, .034), P['teal'], .008); [m.box((0, -h * .22 + i * .055, .019), (w * .62, .022, .010), P['dark'], .003) for i in range(6)]; m.box((0, h * .28, .019), (w * .5, h * .18, .008), P['charcoal'], .004); m.decal((0, h * .28, .0235), min(.30, w * .4), min(.12, h * .14), 'hazard', (0, 0, 1)); pull(m, w * .40, 0, .2); [m.cyl((x, y, .019), .012, .010, P['steel'], 6, (0, 0, 1)) for x in (-w * .45, w * .45) for y in (-h * .45, h * .45)]
def panel_(m, w, h):
    n = max(3, round(w / .16)); [m.box((-w / 2 + (i + .5) * w / n, 0, 0), (w / n - .004, h - .008, .026 + .004 * (i % 2)), P['wood'].of(.86 + .10 * ((i * 7) % 3)), .004) for i in range(n)]; [m.box((0, s * (h / 2 - .09), -.016), (w - .06, .07, .012), P['wooddark'], .003) for s in (-1, 1)]; [m.cyl((x, y, .016), .009, .006, P['iron'], 6, (0, 0, 1)) for x in (-w / 2 + .05, w / 2 - .05) for y in (-h / 2 + .06, h / 2 - .06)]; m.decal((w * .28, -.05, .0165), .22, .3, 'handprints', (0, 0, 1))
def hatch(m, w, h):
    m.box((0, 0, 0), (w - .012, h - .012, .07), P['tread'], .010); [m.box((s * (w / 2 - .05), 0, .036), (.07, h - .03, .012), P['yellow'], .004) for s in (1, -1)]; [m.box((0, s * (h / 2 - .05), .036), (w - .16, .07, .012), P['yellow'], .004) for s in (1, -1)]
    for s in (1, -1): m.tube([(-.10, h * .26, s * .035), (-.10, h * .26, s * .075), (.10, h * .26, s * .075), (.10, h * .26, s * .035)], .012, P['steel'], 8); m.decal((0, -.05, s * .0365), w * .5, w * .12, 'hazard', (0, 0, s))
def stall(m, w, h): m.box((0, 0, 0), (w - .01, h - .01, .032), M('plastic', 0x4E8583), .006); m.box((w / 2 - .09, 0, .022), (.05, .11, .014), P['steel'], .004); m.cyl((w / 2 - .09, .015, .034), .016, .014, P['red'], 10, (0, 0, 1)); m.box((0, h / 2 - .14, .0175), (w * .5, .05, .003), P['light'], .001); pull(m, w / 2 - .09, -.18, .14)
LOOK = dict(curtain=curtain, sheet=sheet_, vines=ivy, wardrobe=wardrobe, cupboard=cupboard, drawer=drawer, fridge=fridge_, oven=oven, drum=drum, machine=machine, panel=panel_, hatch=hatch, stall=stall)
def main(*a):
    plans, tex, out = a[:-2], a[-2], a[-1]; kit.sheet(os.path.join(tex, 'decals.json')); made = {}
    def put(name, f, *q):
        if name in made: return
        m = Mesh(); f(m, *q); d = m.D; k = save(os.path.join(out, name + '.obmesh'), m); made[name] = m.tris()
        if d: save(os.path.join(out, name + '_d.obmesh'), d)
    os.makedirs(out, exist_ok=True); [put(k, f) for k, f in T.items()]; put('cabinet', cabinet); put('ventcover', ventcover)
    for p in plans:
        for d in json.load(open(p))['devices']:
            look = d.get('look')
            if look: LEAF[look] = (look, LOOK[look])
            if d['kind'] not in LEAF and not look: continue
            n, f = LEAF[look or d['kind']]; h = d['half']; flat = h[1] < .2; w = max(h[0], h[2]) * 2; k = f'{int(round(w * 100))}x{int(round((h[0] + h[2] - w / 2) * 200 if flat and n != "raft" else h[1] * 200))}'; tall = (min(h[0], h[2]) if flat and n != 'raft' else h[1]) * 2
            if flat and n != 'raft': k = f'{int(round(w * 100))}x{int(round(tall * 100))}'
            put(f'{n}_{k}', f, w, tall)
            if n in ('door', 'shutter'): put(f'torn_{k}', torn, w, tall)
            if n == 'pane': put(f'shards_{k}', shards, w, tall)
    print(len(made), 'things', sum(made.values()), 'triangles'); print(made)
if __name__ == '__main__': main(*sys.argv[1:])
