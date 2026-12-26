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
def main(*a):
    plans, tex, out = a[:-2], a[-2], a[-1]; kit.sheet(os.path.join(tex, 'decals.json')); made = {}
    def put(name, f, *q):
        if name in made: return
        m = Mesh(); f(m, *q); d = m.D; k = save(os.path.join(out, name + '.obmesh'), m); made[name] = m.tris()
        if d: save(os.path.join(out, name + '_d.obmesh'), d)
    os.makedirs(out, exist_ok=True); [put(k, f) for k, f in T.items()]; put('cabinet', cabinet); put('ventcover', ventcover)
    for p in plans:
        for d in json.load(open(p))['devices']:
            if d['kind'] not in LEAF: continue
            n, f = LEAF[d['kind']]; h = d['half']; flat = h[1] < .2; w = max(h[0], h[2]) * 2; k = f'{int(round(w * 100))}x{int(round((h[0] + h[2] - w / 2) * 200 if flat and n != "raft" else h[1] * 200))}'; tall = (min(h[0], h[2]) if flat and n != 'raft' else h[1]) * 2
            if flat and n != 'raft': k = f'{int(round(w * 100))}x{int(round(tall * 100))}'
            put(f'{n}_{k}', f, w, tall)
            if n in ('door', 'shutter'): put(f'torn_{k}', torn, w, tall)
            if n == 'pane': put(f'shards_{k}', shards, w, tall)
    print(len(made), 'things', sum(made.values()), 'triangles'); print(made)
if __name__ == '__main__': main(*sys.argv[1:])
