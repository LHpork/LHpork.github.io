"""What stands around in the facility. Each function builds one thing in its own space (z forward, origin on the floor), inside the boxes that
PropLibrary.cs gives it, because that is what hands and creatures feel."""
import math
import numpy as np
from kit import *
from growths import blob, vines
pi = math.pi
def screen(m, c, w, h, name, n=(0, 0, 1), up=(0, 1, 0), circuit=MAINS, rim=.025):
    n = np.asarray(n, float); n /= np.linalg.norm(n); up = np.asarray(up, float); up = up - n * (up @ n); up /= np.linalg.norm(up); u = np.cross(up, n); R = np.stack([u, up, n], 1); m.box(np.asarray(c) - n * .02, (w + rim * 2, h + rim * 2, .045), P['plasticdark'], .008, rot=R, skip='z'); m.decal(c, w, h, 'screen:' + name, n, up, circuit=circuit, rough=.25, off=.0045)
def louvres(m, c, w, h, n=6, rot=None, mat='charcoal'):
    R = np.eye(3) if rot is None else rot; c = np.asarray(c, float); m.quad(*[c + R @ np.array(q) for q in ((-w / 2, -h / 2, .002), (w / 2, -h / 2, .002), (w / 2, h / 2, .002), (-w / 2, h / 2, .002))], P['black'], normal=R @ (0, 0, 1))
    for i in range(n): m.box(c + R @ (0, -h / 2 + (i + .5) * h / n, .008), (w, h / n * .62, .006), P[mat], .002, rot=R @ rotx(.6), skip='z')
def bolts(m, pts, n=(0, 1, 0), r=.012, mat='iron'):
    for p in pts: m.cyl(p, r, r * .7, P[mat], 6, n, .002, 't')
def handle(m, a, b, out, r=.011, mat='steel'): a, b, out = (np.asarray(x, float) for x in (a, b, out)); m.tube([a, a + out, b + out, b], r, P[mat], 6)
def led(m, c, col=0x6CE8F0, n=(0, 0, 1), r=.009, g=6, circuit=MAINS): m.cyl(c, r, .006, Mat('plastic', col, g, circuit), 6, n, .001, 't')
def feet(m, xs, zs, h=.06, r=.03, mat='black'): [m.cyl((x, 0, z), r, h, P[mat], 8, caps='') for x in xs for z in zs]
def castors(m, xs, zs, r=.05):
    for x in xs:
        for z in zs: m.cyl((x - .018, r, z), r, .036, P['rubber'], 10, (1, 0, 0)); m.box((x, r * 2 + .01, z), (.05, .05, .05), P['iron'], .006)
T = {}
def prop(f): T[f.__name__] = f; return f

@prop
def desk(m):
    m.box((0, .735, 0), (1.6, .045, .75), P['wood'], .01); m.box((0, .708, 0), (1.52, .012, .68), P['iron'], .002)
    for z in (-.3, .3): m.box((-.72, .355, z), (.05, .7, .05), P['dark'], .006)
    m.box((-.72, .03, 0), (.06, .05, .7), P['dark'], .008); m.box((-.72, .5, 0), (.02, .3, .55), P['dark'], .003); m.box((.55, .355, 0), (.44, .69, .7), P['grey'], .012, skip='y')
    for i in range(3): m.box((.55, .58 - i * .21, .352), (.40, .19, .012), P['light'], .004, skip='z'); handle(m, (.49, .60 - i * .21, .357), (.61, .60 - i * .21, .357), (0, 0, .025), .006)
    m.box((0, .5, -.33), (1.3, .36, .014), P['dark'], .003); m.decal((-.28, .757, .08), .46, .40, 'papers', (0, 1, 0), (0, 0, -1)); m.box((.35, .765, .16), (.42, .014, .15), P['plasticdark'], .004)
    m.box((.35, .77, -.16), (.2, .02, .15), P['dark'], .005); m.box((.35, .86, -.18), (.04, .16, .03), P['dark'], .004); screen(m, (.35, 1.06, -.15), .46, .30, 'text')
@prop
def console(m):
    m.box((0, .44, -.02), (1.6, .88, .62), P['dark'], .015, skip='y'); m.box((0, .05, .02), (1.5, .1, .6), P['black'], .01)
    for x in (-.53, 0, .53): m.box((x, .42, .292), (.49, .62, .014), P['grey'], .006, skip='z'); louvres(m, (x, .24, .302), .34, .16, 5); led(m, (x + .18, .66, .3), 0xF0B050)
    R = rotx(.30); m.box((0, .915, .13), (1.58, .05, .50), P['charcoal'], .012, rot=R); f = lambda x, y, z=.028: np.array((0, .915, .13)) + R @ np.array((x, z, y))
    for i in range(4):
        for j in range(2): m.box(f(-.62 + i * .085, -.08 + j * .09), (.055, .016, .055), [P['light'], P['amber'], P['light'], P['red']][(i + j * 3) % 4], .005, rot=R)
    m.box(f(0, 0, .03), (.44, .016, .20), P['plasticdark'], .004, rot=R); [m.box(f(-.17 + i * .042, -.06 + j * .042, .04), (.034, .012, .034), P['plastic'], .003, rot=R) for i in range(9) for j in range(4)]
    for i in range(3): m.cyl(f(.36 + i * .11, .02, .025), .032, .03, P['black'], 10, R @ (0, 1, 0), .004); m.box(f(.36 + i * .11, .02, .058), (.008, .01, .045), P['white'], .001, rot=R)
    m.box((0, 1.03, -.24), (1.6, .30, .20), P['dark'], .015); [screen(m, (x, 1.045, -.128), .46, .23, s) for x, s in ((-.53, 'wave'), (0, 'text'), (.53, 'bars'))]; handle(m, (-.76, .80, .30), (.76, .80, .30), (0, 0, .035), .012)
@prop
def kiosk(m):
    """Carries one big screen low enough for eyes that are a metre above the floor; the screen itself is a device and is drawn by the game."""
    m.box((0, .27, -.02), (1.54, .52, .42), P['dark'], .02, skip='y'); m.box((0, .04, .0), (1.6, .08, .46), P['black'], .01); m.box((0, .545, .02), (1.62, .03, .40), P['iron'], .008)
    for x in (-.5, 0, .5): m.box((x, .29, .196), (.46, .40, .014), P['grey'], .006, skip='z'); louvres(m, (x, .18, .206), .32, .12, 4)
    for x in (-.5, .5): led(m, (x + .17, .43, .206), 0xF0B050); m.cyl((x - .15, .43, .20), .018, .02, P['steel'], 10, (0, 0, 1), .003)
    handle(m, (-.16, .42, .204), (.16, .42, .204), (0, 0, .03), .009); m.box((0, 1.03, -.04), (1.62, .96, .12), P['dark'], .02); m.box((0, 1.52, .03), (1.66, .05, .24), P['charcoal'], .012)
    for s in (-1, 1): m.box((s * .82, 1.0, .02), (.05, .98, .20), P['charcoal'], .012); bolts(m, [(s * .82, y, .122) for y in (.62, 1.0, 1.4)], (0, 0, 1), .010)
    m.box((0, 1.492, .10), (1.3, .012, .03), Mat('plastic', 0x9FE6EE, 5, MAINS), .002); m.tube([(.6, 1.4, -.11), (.62, 1.3, -.17), (.60, .7, -.18), (.55, .3, -.21)], .016, P['rubber'], 6); m.tube([(.5, 1.4, -.11), (.5, 1.2, -.18), (.52, .5, -.18), (.5, .3, -.21)], .011, P['rubber'], 6)
@prop
def labbench(m):
    m.box((0, .87, 0), (2.4, .05, .8), P['black'], .008); m.box((0, .89, -.385), (2.4, .1, .025), P['black'], .006)
    for x in (-.85, .85):
        m.box((x, .45, 0), (.6, .78, .68), P['white'], .01, skip='y'); m.box((x, .03, -.02), (.56, .06, .6), P['black'], .004)
        for s in (-1, 1): m.box((x + s * .148, .45, .342), (.285, .72, .014), P['cyan'], .006, skip='z'); handle(m, (x + s * .03, .62, .35), (x + s * .03, .74, .35), (0, 0, .025), .006)
    m.box((0, .80, .33), (1.1, .1, .02), P['white'], .004); microscope(m, (.75, .895, .02)); rack_tubes(m, (-.2, .895, .1)); flask(m, (-.7, .895, .05), 0x58B9A8); flask(m, (-.86, .895, -.1), 0xB87840, .8); beaker(m, (.25, .895, -.12)); m.decal((.15, .897, .22), .32, .28, 'papers', (0, 1, 0), (.3, 0, -1))
def microscope(m, c): x, y, z = c; m.box((x, y + .02, z), (.18, .04, .24), P['dark'], .01); m.box((x, y + .16, z - .08), (.06, .26, .07), P['light'], .015); m.box((x, y + .27, z), (.07, .06, .22), P['light'], .015); m.cyl((x, y + .13, z + .05), .025, .12, P['steel'], 10); m.cyl((x, y + .28, z + .06), .022, .13, P['black'], 10, (0, .85, .5)); m.box((x, y + .10, z + .04), (.14, .014, .14), P['black'], .003)
def flask(m, c, col, k=1.0): m.lathe(c, [(1e-3, 0), (.055 * k, .002), (.06 * k, .012), (.052 * k, .04 * k), (.022 * k, .10 * k)], Mat('plastic', col), 12, smooth=True); m.lathe((c[0], c[1] + .10 * k, c[2]), [(.022 * k, 0), (.018 * k, .02), (.018 * k, .07 * k), (.024 * k, .075 * k)], P['plasticwhite'], 12, smooth=True)
def beaker(m, c, col=0xAFC7C6): m.cyl(c, .045, .11, Mat('plastic', col), 12); m.cyl((c[0], c[1] + .11, c[2]), .047, .006, P['white'], 12)
def rack_tubes(m, c): x, y, z = c; m.box((x, y + .02, z), (.30, .016, .08), P['steel'], .003); m.box((x, y + .09, z), (.30, .012, .08), P['steel'], .003); [m.box((x + s * .145, y + .05, z), (.01, .1, .08), P['steel'], .002) for s in (-1, 1)]; [m.cyl((x - .12 + i * .04, y + .025, z), .011, .125, Mat('plastic', [0x9A2E28, 0xB9C2BF, 0x9A2E28, 0x4A8A5A, 0xB9C2BF, 0xC9A134, 0x9A2E28][i]), 8) for i in range(7)]
@prop
def labisland(m):
    m.box((0, .87, 0), (3, .05, 1.4), P['black'], .01); m.box((0, .45, 0), (2.7, .8, 1.08), P['white'], .012, skip='y'); m.box((0, .03, 0), (2.6, .06, 1.0), P['black'], .004)
    for s in (-1, 1):
        for i in range(5): m.box((-1.06 + i * .53, .45, s * .543), (.50, .74, .014), P['cyan'], .006); handle(m, (-1.12 + i * .53, .76, s * .55), (-1.0 + i * .53, .76, s * .55), (0, 0, s * .025), .006)
    m.box((0, 1.25, 0), (2.6, .04, .35), P['steel'], .006); m.box((0, 1.02, 0), (2.5, .012, .30), P['steel'], .003)
    for x in (-1.25, 1.25): m.box((x, 1.05, 0), (.04, .38, .3), P['iron'], .006)
    [flask(m, (x, 1.27, z), c, k) for x, z, c, k in ((-1.0, .02, 0x58B9A8, 1.2), (-.82, -.05, 0xB87840, .9), (.3, .04, 0x7A9A50, 1.1), (.95, -.04, 0x8A4A50, 1.3))]; [beaker(m, (x, 1.03, z)) for x, z in ((-.6, .03), (-.45, -.04), (.7, .02))]; rack_tubes(m, (0, 1.27, 0)); microscope(m, (-.9, .895, .42)); microscope(m, (.95, .895, -.42)); m.decal((.2, .897, .46), .4, .34, 'papers', (0, 1, 0), (.2, 0, -1)); m.decal((-.3, .897, -.46), .4, .34, 'papers', (0, 1, 0), (-.2, 0, 1)); m.box((.62, .905, .42), (.36, .02, .26), P['steel'], .004); m.box((0, 1.31, 0), (1.2, .012, .02), Mat('plastic', 0xBFE8FF, 5, MAINS), .002)
@prop
def shelf(m):
    for x in (-.88, .88):
        for z in (-.22, .22): m.box((x, 1, z), (.045, 2, .045), P['deep'], .006)
        for y in (.4, 1.0, 1.6): m.box((x, y, 0), (.02, .03, .42), P['deep'], .003)
    for y in (.12, .72, 1.32, 1.92): m.box((0, y, 0), (1.76, .035, .5), P['steel'], .006); m.box((0, y - .01, .25), (1.76, .05, .012), P['orange'], .003)
    r = np.random.default_rng(4)
    for y in (.14, .74, 1.34):
        x = -.78
        while x < .7: w = r.uniform(.16, .36); h = r.uniform(.14, .42); m.box((x + w / 2, y + h / 2, r.uniform(-.05, .04)), (w, h, r.uniform(.28, .4)), P[['paper', 'plastic', 'dark', 'cyan', 'paper', 'grey'][r.integers(6)]], .008, yaw=r.uniform(-.12, .12), skip='y'); x += w + r.uniform(.03, .16)
    m.decal((-.5, 1.41, .2), .2, .05, 'label:bio')
@prop
def lockers(m):
    m.box((0, .95, -.02), (1.8, 1.9, .46), P['deep'], .012, skip='y')
    for i in range(4):
        x = -.675 + i * .45; m.box((x, .97, .222), (.42, 1.78, .022), P['blue'], .008, skip='z', rot=roty(-.05 if i == 2 else 0)); [m.box((x, 1.62 + k * .04, .236), (.2, .012, .006), P['black'], .001) for k in range(4)]; [m.box((x, .28 + k * .04, .236), (.2, .012, .006), P['black'], .001) for k in range(3)]; m.box((x + .15, 1.0, .24), (.03, .13, .018), P['steel'], .005); m.box((x, 1.46, .236), (.12, .05, .004), P['paper'], .001)
    m.box((0, 1.915, -.02), (1.82, .03, .48), P['dark'], .008); m.decal((.225, 1.1, .234), .3, .3, 'creep')
def cr(m, c, s, mat, lid, yaw=0):
    x, y, z = c; R = roty(yaw); q = lambda a, b, d: np.array(c) + R @ np.array((a * s, b * s, d * s)); m.box(q(0, .44, 0), (.76 * s, .80 * s, .76 * s), P[mat], .02, yaw=yaw, skip='y'); m.box(q(0, .905, 0), (.8 * s, .13 * s, .8 * s), P[lid], .02, yaw=yaw); m.box(q(0, .06, 0), (.8 * s, .1 * s, .8 * s), P[lid], .016, yaw=yaw)
    for a in (-1, 1):
        for b in (-1, 1): m.box(q(a * .375, .48, b * .375), (.05 * s, .74 * s, .05 * s), P[lid], .01, yaw=yaw)
        m.box(q(0, .84, a * .39), (.16 * s, .12 * s, .03 * s), P['steel'], .006, yaw=yaw); m.box(q(a * .39, .62, 0), (.02 * s, .06 * s, .26 * s), P['black'], .006, yaw=yaw)
    m.decal(q(0, .5, .383), .42 * s, .09 * s, 'label:cargo', R @ (0, 0, 1)); m.decal(q(0, .5, -.383), .42 * s, .09 * s, 'label:cargo', R @ (0, 0, -1))
@prop
def crate(m): cr(m, (0, 0, 0), .8 / .97, 'teal', 'charcoal')
@prop
def cratestack(m): k = 1 / .97; cr(m, (0, 0, 0), .8 * k, 'grey', 'charcoal'); cr(m, (.06, .8, .02), .6 * k, 'orange', 'charcoal', .2); cr(m, (.86, 0, .1), .8 * k, 'teal', 'charcoal', -.06)
@prop
def cratebig(m):
    m.box((0, .62, 0), (1.52, 1.1, 1.12), P['corrdark'], .015, skip='y'); m.box((0, .04, 0), (1.6, .08, 1.2), P['dark'], .012)
    for a in (-1, 1):
        for b in (-1, 1): m.box((a * .77, .62, b * .57), (.06, 1.16, .06), P['dark'], .01)
        m.box((0, 1.17, a * .57), (1.6, .06, .06), P['dark'], .01); m.box((a * .77, 1.17, 0), (.06, .06, 1.2), P['dark'], .01); m.decal((-.3, .75, a * .561), .62, .13, 'label:cargo', (0, 0, a)); m.decal((.45, .7, a * .561), .34, .08, 'label:bio', (0, 0, a))
    m.box((0, 1.17, 0), (1.5, .03, 1.1), P['tread'], .004)
def drum(m, c, mat, yaw=0, lab='label:danger'):
    m.lathe(c, [(1e-3, 0), (.25, 0), (.262, .012), (.262, .03), (.25, .04), (.25, .28), (.262, .295), (.25, .31), (.25, .58), (.262, .595), (.25, .61), (.25, .86), (.262, .87), (.262, .895), (.25, .9), (.24, .885), (1e-3, .885)], P[mat], 16); R = roty(yaw); m.cyl(np.array(c) + R @ (.14, .885, 0), .03, .014, P['iron'], 8, caps='t'); m.decal(np.array(c) + R @ (0, .46, .251), .20, .06, lab, R @ (0, 0, 1))
@prop
def barrel(m): drum(m, (0, 0, 0), 'yellow', .4)
@prop
def barrels(m): drum(m, (-.32, 0, 0), 'yellow', .3); drum(m, (.3, 0, .1), 'rust', -.5, 'label:bio'); drum(m, (0, 0, -.5), 'blue', 1)
@prop
def gurney(m):
    m.box((0, .80, 0), (.68, .10, 1.9), P['sheet'], .035); m.box((0, .735, 0), (.74, .03, 1.98), P['steel'], .008); m.box((0, .87, -.72), (.46, .09, .32), P['sheet'], .035)
    for x in (-.35, .35): m.tube([(x, .74, -.55), (x, 1.0, -.55), (x, 1.0, .55), (x, .74, .55)], .013, P['steel'], 6); [m.box((x, .86, z), (.014, .24, .014), P['steel'], .002) for z in (-.25, 0, .25)]
    for z in (-.75, .75): m.tube([(-.24, .1, z), (-.24, .72, z)], .018, P['steel'], 6); m.tube([(.24, .1, z), (.24, .72, z)], .018, P['steel'], 6)
    m.box((0, .35, 0), (.5, .035, 1.5), P['steel'], .006); castors(m, (-.24, .24), (-.75, .75)); [m.box((0, .857, z), (.72, .012, .06), P['wooddark'], .004) for z in (-.3, .35)]; m.decal((.02, .853, .1), .5, .5, 'blood', (0, 1, 0), (0, 0, 1), rough=.35); m.tube([(.33, .74, -.9), (.33, 1.75, -.9)], .01, P['steel'], 6); m.box((.33, 1.62, -.86), (.10, .17, .04), P['plasticwhite'], .015)
@prop
def cart(m):
    for y in (.25, .82): m.box((0, y, 0), (.88, .025, .48), P['steel'], .006); [m.box((0, y + .02, z), (.88, .05, .012), P['steel'], .003) for z in (-.24, .24)]
    for x in (-.42, .42): [m.tube([(x, .1, z), (x, .95 if z < 0 else .86, z)], .013, P['steel'], 6) for z in (-.2, .2)]
    handle(m, (-.42, .90, -.2), (-.42, .90, .2), (-.03, .05, 0), .012); castors(m, (-.4, .4), (-.2, .2), .045); m.box((-.2, .87, 0), (.3, .08, .22), P['plasticwhite'], .01); rack_tubes(m, (.2, .835, .06)); m.box((.1, .33, 0), (.5, .13, .3), P['cyan'], .012); flask(m, (.32, .835, -.1), 0x8A4A50)
@prop
def cartdown(m): q = Mesh(); cart(q); m.append(q, (0, .24, .42), rotx(-pi / 2) @ np.eye(3)); m.box((.3, .035, .3), (.22, .06, .15), P['plasticwhite'], .01, yaw=.7); m.decal((-.2, .004, .52), .7, .6, 'papers', (0, 1, 0), (.4, 0, 1)); flask(m, (-.42, .0, .35), 0x58B9A8)
@prop
def chair(m):
    m.box((0, .47, 0), (.45, .07, .45), P['clothblue'], .03); m.box((0, .82, -.20), (.41, .42, .055), P['clothblue'], .03, rot=rotx(-.1)); m.box((0, .6, -.225), (.06, .34, .03), P['iron'], .006); m.cyl((0, .08, 0), .025, .36, P['steel'], 8, caps=''); m.box((0, .425, 0), (.2, .03, .2), P['black'], .006)
    for i in range(5): a = i * 2 * pi / 5; d = np.array((math.sin(a), 0, math.cos(a))); m.box(d * .12 + (0, .085, 0), (.04, .035, .24), P['black'], .008, yaw=a); m.cyl(d * .23 + (-.012, .03, 0), .03, .025, P['rubber'], 8, (1, 0, 0))
@prop
def bench(m): [m.box((0, .44, z), (1.8, .045, .12), P['wood'], .01) for z in (-.14, 0, .14)]; [(m.box((x, .2, 0), (.05, .4, .34), P['dark'], .008), m.box((x, .4, 0), (.05, .04, .42), P['dark'], .008)) for x in (-.7, .7)]; m.box((0, .15, 0), (1.36, .035, .035), P['dark'], .006)
@prop
def rack(m):
    m.box((0, 1.05, -.03), (.8, 2.1, .82), P['charcoal'], .012, skip='y'); [m.box((x, 1.05, .40), (.05, 2.06, .06), P['dark'], .008) for x in (-.37, .37)]; r = np.random.default_rng(2); y = .12
    while y < 1.9:
        h = [.045, .09, .09, .135][r.integers(4)]; m.box((0, y + h / 2, .385), (.68, h - .008, .03), P['dark' if r.random() < .7 else 'grey'], .004, skip='z')
        if r.random() < .8: [led(m, (-.28 + k * .03, y + h / 2, .4), [0x6CE8F0, 0x7CF08A, 0xF0B050][r.integers(3)], r=.006, g=7) for k in range(r.integers(1, 5))]
        if h > .08: louvres(m, (.1, y + h / 2, .4), .3, h * .6, 3)
        y += h
    handle(m, (.35, .9, .43), (.35, 1.15, .43), (0, 0, .02), .008); [m.tube([(x, 1.95, .41), (x + .05, 1.5, .445), (x - .02, 1.1, .44), (x + .03, .6, .43)], .008, P[c], 5) for x, c in ((-.18, 'hose'), (-.12, 'teal'), (.0, 'red'))]
def rings(m, r, ys, mat='steel', w=.05, t=.03, seg=20): [m.lathe((0, y, 0), [(r, 0), (r + t, 0), (r + t, w), (r, w)], P[mat], seg) for y in ys]
def tank_base(m):
    m.lathe((0, 0, 0), [(.65, 0), (.65, .30), (.60, .36), (.58, .5), (.50, .5), (1e-3, .5)], P['charcoal'], 20); rings(m, .64, (.04, .26), 'iron', .03, .015); m.lathe((0, 2.4, 0), [(1e-3, 0), (.52, 0), (.58, .04), (.62, .12), (.65, .18), (.65, .4), (.4, .4), (1e-3, .4)], P['charcoal'], 20); rings(m, .64, (2.62,), 'iron', .04, .015)
    for i in range(4): a = i * pi / 2 + pi / 4; d = np.array((math.sin(a), 0, math.cos(a))); m.box(d * .585 + (0, 1.45, 0), (.06, 1.94, .05), P['iron'], .01, yaw=a)
    screen(m, (0, .23, .665), .26, .16, 'wave'); m.tube([(.3, 2.78, 0), (.3, 2.95, 0), (.3, 3.2, -.3)], .06, P['hose'], 8); m.tube([(-.25, 2.78, .1), (-.25, 3.2, .1)], .04, P['steel'], 8); m.decal((.40, .2, .545), .2, .05, 'label:subject', (.6, 0, .8))
@prop
def tank(m):
    tank_base(m); m.lathe((0, .5, 0), [(.44, 0), (.44, .02), (1e-3, .02)], Mat('plastic', 0x8FFFE8, 5, ALWAYS), 16); m.lathe((0, 2.39, 0), [(1e-3, 0), (.46, 0)], Mat('plastic', 0x8FFFE8, 3, ALWAYS), 16)
    blob(m, [((0, 1.35, 0), .20), ((.05, 1.62, .02), .13), ((-.04, 1.05, .03), .15), ((.1, .9, -.05), .09), ((-.12, 1.45, .08), .08), ((.13, 1.2, .07), .07)], 5, 'growth', .035, 0xB98A86); vines(m, [[(0, 2.35, 0), (.05, 2.0, .06), (.02, 1.7, .02)], [(.1, 2.35, .08), (.15, 1.9, .02), (.06, 1.5, .1)], [(-.1, .55, 0), (-.14, .8, .05), (-.05, 1.0, 0)]], .02, 'growthdark')
@prop
def tankbroken(m):
    tank_base(m); r = np.random.default_rng(8)
    for i in range(16):         # what is left of the glass
        a0, a1 = i / 16 * 2 * pi, (i + 1) / 16 * 2 * pi; h = r.uniform(.04, .30) if not (10 <= i <= 14) else r.uniform(.8, 1.5); p = [np.array((math.sin(a) * .5, .5, math.cos(a) * .5)) for a in (a0, a1)]; n = p[0] + p[1]; n[1] = 0; g = Mat('plastic', 0x9CC4C2); m.quad(p[0], p[1], p[1] + (0, h * r.uniform(.3, 1), 0), p[0] + (0, h, 0), g, normal=n); m.quad(p[0] * (.96, 1, .96), p[1] * (.96, 1, .96), p[1] * (.96, 1, .96) + (0, h * .6, 0), p[0] * (.96, 1, .96) + (0, h * .9, 0), g, normal=-n)
    m.decal((.2, .004, .9), 1.7, 1.4, 'chemspill', (0, 1, 0), (0, 0, 1), rough=.15); vines(m, [[(.1, 2.38, .1), (.2, 1.9, .3), (.25, 1.3, .5), (.2, .6, .62), (.3, .05, .8)], [(-.2, 2.38, 0), (-.3, 1.8, .2), (-.24, 1.2, .3)]], .025, 'growthdark'); [m.box((r.uniform(-.8, .8), .012, r.uniform(.6, 1.2)), (r.uniform(.05, .16), .012, r.uniform(.04, .1)), Mat('plastic', 0x9CC4C2), .001, yaw=r.uniform(0, 3)) for _ in range(14)]
@prop
def specimenrack(m):
    m.box((0, .2, 0), (1.6, .4, .58), P['dark'], .012, skip='y'); m.box((0, 1.05, -.24), (1.56, 1.3, .1), P['charcoal'], .008); m.box((0, 1.8, 0), (1.6, .18, .58), P['dark'], .012)
    for x in (-.77, .77): m.box((x, 1.05, .2), (.04, 1.3, .04), P['iron'], .006)
    for i in range(4):
        x = -.57 + i * .38; m.cyl((x, .4, .02), .16, .06, P['steel'], 14); m.cyl((x, 1.62, .02), .16, .08, P['steel'], 14); m.cyl((x, .461, .02), .12, .008, Mat('plastic', 0x8FFFE8, 4, ALWAYS), 12); led(m, (x, .3, .292), 0x7CF08A if i != 2 else 0xFF5040, circuit=ALWAYS)
        if i != 2: blob(m, [((x, .85, .02), .07), ((x + .02, 1.0, .03), .055), ((x - .02, 1.12, .02), .045), ((x + .03, .75, 0), .04)], 20 + i, 'growth', .03, [0xB98A86, 0x9BA070, 0, 0x8A7AA0][i])
        m.lathe((x, .46, .02), [(.135, 0), (.135, 1.16)], Mat('plastic', 0x9CD0CC), 14, arc=(.55, .95)); m.decal((x, .2, .291), .2, .055, 'label:subject')
@prop
def generator(m):
    m.box((0, .07, 0), (2.4, .14, 1.1), P['charcoal'], .015); m.box((-.35, .72, 0), (1.55, 1.12, 1.0), P['orange'], .03, skip='y'); m.box((.82, .62, 0), (.72, .94, .86), P['dark'], .02, skip='y')
    for s in (-1, 1): [louvres(m, (x, .72, s * .502), .42, .6, 9, roty(0 if s > 0 else pi)) for x in (-.8, -.32)]; m.box((.12, .72, s * .505), (.36, .8, .02), P['orange'].of(.8), .008); handle(m, (.22, .62, s * .515), (.22, .82, s * .515), (0, 0, s * .03), .01); m.decal((.12, 1.0, s * .517), .26, .08, 'label:danger', (0, 0, s)); m.decal((-.55, .22, s * .502), 1.0, .12, 'hazard', (0, 0, s))
    m.box((-.6, 1.36, 0), (.86, .18, .74), P['charcoal'], .02); [m.box((-.94 + i * .115, 1.52, 0), (.03, .16, .7), P['iron'], .004) for i in range(7)]; m.cyl((.85, 1.08, 0), .10, .5, P['iron'], 12); m.lathe((.85, 1.55, 0), [(.105, 0), (.12, .02), (.12, .08), (.06, .16)], P['rust'], 12); m.cyl((.46, .62, 0), .30, .74, P['iron'], 16, (1, 0, 0)); rings_x(m, (.52, .62, 0), .30, 6); screen(m, (.82, .86, .436), .30, .18, 'amber', circuit=ALWAYS); m.decal((.62, .55, .432), .13, .13, 'gauge'); m.decal((1.0, .55, .432), .13, .13, 'gauge'); m.tube([(1.0, .2, -.44), (1.15, .2, -.5), (1.15, .9, -.5), (.9, 1.1, -.42)], .035, P['hose'], 8); [m.tube([(-1.12, .3 + .12 * i, .3 - .2 * i), (-1.18, .5, .1), (-1.12, 1.0, .25 - .15 * i)], .018, P['copper'], 6) for i in range(3)]
def rings_x(m, c, r, n): [m.lathe((c[0] + i * .10, c[1], c[2]), [(r, 0), (r + .03, 0), (r + .03, .03), (r, .03)], P['copper'], 16, (1, 0, 0)) for i in range(n)]
@prop
def turbine(m):
    m.box((0, .35, 0), (5, .7, 2.6), P['concrete'], .04, skip='y'); [m.decal((0, .35, s * 1.302), 4.6, .3, 'hazardband', (0, 0, s)) for s in (-1, 1)]
    pr = [(1e-3, -2.2), (.35, -2.2), (.42, -2.1), (.42, -1.9), (.88, -1.6), (.95, -1.45), (.95, -.5), (.86, -.42), (.86, .1), (.95, .18), (.95, 1.45), (.8, 1.65), (.55, 1.8), (.55, 2.0), (.40, 2.05), (.40, 2.2), (1e-3, 2.2)]; m.lathe((0, 1.65, 0), [(r, y) for r, y in pr], P['teal'], 28, (1, 0, 0), mats=[P['iron'] if y0 in (-.5, .1, -1.9) else None for (r0, y0) in pr])
    for x in (-1.5, -.46, .14, 1.5): m.lathe((x, 1.65, 0), [(.94, -.03), (1.0, -.03), (1.0, .03), (.94, .03)], P['iron'], 28, (1, 0, 0)); [m.cyl((x - .045, 1.65 + math.cos(a) * .975, math.sin(a) * .975), .016, .09, P['steel'], 6, (1, 0, 0)) for a in np.linspace(0, 2 * pi, 16, endpoint=False)]
    for x in (-1.2, 1.2): m.cyl((x, 2.35, 0), .3, .42, P['iron'], 16); m.lathe((x, 2.75, 0), [(.3, 0), (.36, 0), (.36, .06), (.3, .06), (.3, .12), (1e-3, .12)], P['steel'], 16); m.box((x, .85, 0), (.5, .4, 1.6), P['dark'], .02); m.box((x, 1.0, 0), (.3, .3, 1.75), P['dark'], .02)
    screen(m, (0, 1.05, 1.06), .5, .3, 'bars'); m.box((0, .87, 1.0), (.7, .36, .2), P['charcoal'], .02); [m.decal((-.55 + i * .16, 1.55, .97), .15, .15, 'gauge', (0, .2, 1)) for i in range(3)]; m.tube([(2.2, 1.65, 0), (2.42, 1.65, 0), (2.42, .75, 0)], .13, P['steel'], 12)
def cont(m, colour, closed):
    for x in (-1.19, 1.19): m.quad((x, .12, -2.92), (x, .12, 2.92), (x, 2.48, 2.92), (x, 2.48, -2.92), Mat('corrugated', colour.tint), normal=(x, 0, 0))
    if not closed:
        for x in (-1.14, 1.14): m.quad((x, .16, -2.95), (x, .16, 2.95), (x, 2.48, 2.95), (x, 2.48, -2.95), Mat('corrugated', colour.of(.7).tint), normal=(-x, 0, 0))
        m.quad((-1.14, 2.48, -2.95), (1.14, 2.48, -2.95), (1.14, 2.48, 2.95), (-1.14, 2.48, 2.95), Mat('corrugated', colour.of(.6).tint), normal=(0, -1, 0)); m.box((0, .08, 0), (2.4, .16, 5.96), P['wooddark'], .01)
    m.quad((-1.2, 2.58, -2.95), (1.2, 2.58, -2.95), (1.2, 2.58, 2.95), (-1.2, 2.58, 2.95), Mat('corrugated', colour.of(.85).tint), normal=(0, 1, 0))
    for x in (-1.17, 1.17):
        for z in (-2.95, 2.95): m.box((x, 1.3, z), (.12, 2.6, .12), colour.of(.75), .012); [m.box((x, y, z), (.17, .13, .17), P['iron'], .012) for y in (.065, 2.535)]
        m.box((x, 2.53, 0), (.10, .13, 5.8), colour.of(.75), .012); m.box((x, .07, 0), (.10, .14, 5.8), colour.of(.75), .012)
    for z in (-2.95, 2.95): m.box((0, 2.53, z), (2.3, .13, .10), colour.of(.75), .012); m.box((0, .07, z), (2.3, .14, .10), colour.of(.75), .012)
    if closed:
        for s in (-1, 1): m.box((0, 1.3, s * 2.92), (2.24, 2.34, .05), colour, .01); [m.box((x, 1.3, s * 2.955), (.02, 2.3, .02), P['black'], .001) for x in (0,)]; [m.tube([(x, .14, s * 2.975), (x, 2.46, s * 2.975)], .018, P['steel'], 6) for x in (-.8, -.3, .3, .8)]; [m.box((x + .08, 1.05, s * 2.98), (.22, .035, .025), P['steel'], .005) for x in (-.8, .3)]; m.decal((-.55, 1.9, s * 2.946), .8, .17, 'label:cargo', (0, 0, s)); m.decal((.55, 1.75, s * 2.946), .5, .12, 'label:serial', (0, 0, s))
    for s in (-1, 1): m.decal((s * 1.192, 1.5, .8), 1.5, .8, 'number:09', (s, 0, 0)); m.decal((s * 1.192, 1.6, -1.6), 1.6, 1.6, 'drips', (s, 0, 0))
@prop
def container(m): cont(m, P['red'], True)
@prop
def containeropen(m): cont(m, P['teal'], False); m.box((-1.12, 1.3, 3.5), (.05, 2.3, 1.05), P['teal'], .01, yaw=.12); m.box((1.12, 1.3, 3.5), (.05, 2.3, 1.05), P['teal'], .01, yaw=-.12); m.decal((0, .165, .5), 1.2, 4, 'bloodtrail', (0, 1, 0), (0, 0, 1), rough=.3)
@prop
def hauler(m):
    m.box((0, .8, -.8), (2.26, .16, 4.6), P['tread'], .015); [m.box((x, .62, -.3), (.18, .26, 5.4), P['dark'], .012) for x in (-.5, .5)]; m.box((0, 1.0, 1.42), (2.2, .5, .06), P['yellow'], .012); m.box((0, 1.0, 2.2), (2.26, 1.0, 1.44), P['yellow'], .05); m.box((0, 1.82, 2.06), (2.1, .72, 1.1), P['yellow'], .06); m.box((0, 2.2, 2.06), (2.14, .05, 1.16), P['dark'], .015)
    gl = P['black']; m.box((0, 1.84, 2.615), (1.86, .5, .02), gl, .01); [m.box((x, 1.84, 2.1), (.02, .48, .74), gl, .01) for x in (-1.05, 1.05)]; m.box((0, .92, 2.94), (1.5, .36, .04), P['charcoal'], .01); [m.box((0, .80 + i * .08, 2.965), (1.4, .03, .02), P['iron'], .004) for i in range(4)]; [m.cyl((x, .95, 2.92), .12, .05, Mat('plastic', 0xE8E0C8, 0), 12, (0, 0, 1)) for x in (-.92, .92)]; m.box((0, .55, 2.95), (2.3, .2, .1), P['charcoal'], .02); m.decal((0, .55, 3.002), 2.2, .16, 'hazard')
    for x in (-1, 1):
        for z in (2.0, -1.55, -2.45): wheel(m, (x * 1.0, .45, z), .45, .34)
        m.box((x * 1.02, .98, 2.0), (.24, .06, 1.15), P['charcoal'], .015); m.tube([(x * 1.1, 1.6, 2.6), (x * 1.22, 1.75, 2.66), (x * 1.22, 2.05, 2.66)], .015, P['black'], 6); m.box((x * 1.24, 1.92, 2.68), (.05, .3, .18), P['black'], .01)
    m.decal((0, .885, -1.2), 1.5, .5, 'oil', (0, 1, 0), (1, 0, 0)); [m.box((x, .92, z), (.05, .08, .3), P['iron'], .008) for x in (-1.05, 1.05) for z in (-2.6, -1.2, .2)]
def wheel(m, c, r, w): x, y, z = c; m.lathe((x - w / 2, y, z), [(r * .55, 0), (r * .9, 0), (r, w * .12), (r, w * .88), (r * .9, w), (r * .55, w)], P['rubber'], 18, (1, 0, 0)); [m.lathe((x + s * (w / 2 - .06), y, z), [(1e-3, 0), (r * .18, 0), (r * .2, -.02), (r * .5, -.02), (r * .56, .05)] if s > 0 else [(r * .56, -.05), (r * .5, .02), (r * .2, .02), (r * .18, 0), (1e-3, 0)], P['grey'], 16, (1, 0, 0)) for s in (-1, 1)]
@prop
def forklift(m):
    m.box((0, .62, -.3), (1.16, .7, 1.74), P['amber'], .05); m.box((0, 1.04, -.85), (1.1, .3, .6), P['charcoal'], .04); m.box((0, 1.0, -.1), (.5, .1, .48), P['black'], .03); m.box((0, 1.24, -.4), (.48, .46, .09), P['black'], .03, rot=rotx(-.12)); [m.tube([(x, .9, .5), (x, 1.98, .15), (x, 1.98, -.95), (x, 1.15, -1.1)], .03, P['charcoal'], 8) for x in (-.5, .5)]; m.box((0, 2.0, -.4), (1.1, .05, 1.15), P['charcoal'], .01); m.tube([(0, .95, .45), (0, 1.3, .25)], .02, P['iron'], 8); m.lathe((0, 1.3, .25), [(.15, 0), (.17, .012), (.15, .024)], P['black'], 14, (0, .86, -.5))
    for x in (-.32, .32): m.box((x, 1.05, .82), (.09, 2.05, .10), P['iron'], .01); m.box((x * .9, .07, 1.35), (.12, .045, 1.0), P['steel'], .008)
    [m.box((0, y, .87), (.8, .07, .04), P['iron'], .008) for y in (.2, .5, 1.95)]; m.tube([(0, .2, .8), (0, 1.9, .8)], .035, P['steel'], 8); [wheel(m, (x, .26, z), .26, .2) for x in (-.5, .5) for z in (.42, -.9)]; [m.decal((s * .582, .62, -.3), 1.3, .12, 'hazard', (s, 0, 0)) for s in (-1, 1)]; m.cyl((.4, 2.03, -.8), .06, .1, Mat('plastic', 0xE08A30), 10)
@prop
def pillar(m): m.box((0, 1.8, 0), (.7, 3.6, .7), P['concrete'], .03, skip='yY'); m.box((0, .5, 0), (.74, 1.0, .74), P['dark'], .012, skip='yY'); m.box((0, 1.04, 0), (.76, .05, .76), P['amber'], .008, skip=''); [m.decal((s * .354 if a == 0 else 0, 1.9, s * .354 if a else 0), .5, .5, 'number:09', (s, 0, 0) if a == 0 else (0, 0, s)) for s in (-1, 1) for a in (0, 1)]
@prop
def turnstile(m):
    for x in (-.45, .45): m.box((x, .48, 0), (.22, .94, 1.16), P['charcoal'], .02, skip='y'); m.box((x, .975, 0), (.24, .05, 1.2), P['steel'], .015); led(m, (x, .7, .582), 0xFF5040, r=.02, circuit=ALWAYS); led(m, (x, 1.0, .35), 0xFF5040, (0, 1, 0), .03, circuit=ALWAYS)
    m.cyl((-.34, .8, 0), .07, .1, P['steel'], 12, (1, 0, 0)); [m.tube([(-.26, .8, 0), (.05, .8 + .3 * math.cos(a), .3 * math.sin(a))], .018, P['steel'], 6, True) for a in (0, 2.1, 4.2)]
@prop
def scanner(m):
    for x in (-.6, .6):
        m.box((x, 1.1, 0), (.28, 2.2, .86), P['light'], .03, skip='y'); m.box((x - np.sign(x) * .142, 1.15, 0), (.012, 1.8, .5), P['charcoal'], .004); [m.box((x - np.sign(x) * .15, .45 + i * .28, 0), (.008, .03, .42), Mat('plastic', 0x7DF0FF, 4, MAINS), .002) for i in range(6)]; [m.box((x, .06, s * .3), (.3, .12, .2), P['charcoal'], .01) for s in (-1, 1)]; [m.decal((x, 1.75, s * .431), .2, .06, 'label:keep', (0, 0, s)) for s in (-1, 1)]
    m.box((0, 2.32, 0), (1.5, .24, .88), P['light'], .03); [screen(m, (0, 2.32, s * .462), .5, .14, 'red', (0, 0, s), circuit=ALWAYS) for s in (-1, 1)]; m.box((0, 2.19, 0), (.8, .02, .4), Mat('plastic', 0x7DF0FF, 3, MAINS), .004); m.box((0, .008, 0), (.92, .016, .8), P['tread'], .004)
@prop
def reception(m):
    m.box((0, 1.075, .02), (5, .05, .62), P['black'], .012); m.box((0, .53, .1), (4.96, 1.04, .38), P['wood'], .01, skip='y'); m.box((0, .06, .12), (4.9, .12, .40), P['black'], .006); [m.box((-2.2 + i * .55, .58, .292), (.5, .82, .014), P['wooddark'], .006) for i in range(9)]; m.box((0, .98, .295), (4.9, .02, .012), Mat('plastic', 0x9FF2FF, 3, MAINS), .002)
    for s in (-1, 1): m.box((s * 2.7, .53, -.8), (.56, 1.04, 2.16), P['wood'], .012, skip='y'); m.box((s * 2.7, 1.075, -.8), (.6, .05, 2.2), P['black'], .012)
    for x in (-1.5, .1, 1.6): m.box((x, 1.11, -.05), (.18, .015, .13), P['black'], .003); m.box((x, 1.2, -.07), (.03, .16, .02), P['black'], .003); screen(m, (x, 1.36, -.12), .42, .26, 'text', (0, 0, -1)); m.box((x, 1.36, -.075), (.47, .31, .03), P['dark'], .01)
    m.decal((-.7, 1.102, .05), .5, .42, 'papers', (0, 1, 0), (0, 0, 1)); m.decal((.9, .56, .302), 1.1, 1.0, 'handprints'); m.decal((-2.0, .55, .302), .9, .9, 'claws'); m.cyl((.62, 1.1, .1), .04, .09, P['white'], 12)
@prop
def barricade(m):
    r = np.random.default_rng(6); m.box((0, .52, .02), (1.96, .7, .06), P['corr'], .01); [m.box((x, .5, 0), (.08, 1.0, .10), P['iron'], .01) for x in (-.9, .9)]; [m.box((r.uniform(-.1, .1), y, .09), (1.95, .14, .035), P['wood'], .008, rot=rotz(r.uniform(-.08, .08))) for y in (.2, .5, .82)]; m.box((0, 1.12, 0), (1.6, .13, .05), P['wood'], .01, rot=rotz(.03)); [m.box((s * .82, .22, -.12), (.06, .5, .06), P['iron'], .008, rot=rotx(.5)) for s in (-1, 1)]; m.box((.4, .55, -.09), (1.0, .8, .05), P['grey'], .015, rot=rotz(.12)); m.decal((-.3, .66, .111), 1.0, .22, 'hazard'); m.decal((.35, .5, .112), .5, .5, 'claws')
@prop
def growth(m): blob(m, [((0, .18, 0), .52), ((.3, .55, .1), .38), ((-.35, .28, .2), .33), ((.1, .85, .05), .26), ((.42, .95, .15), .24), ((-.1, .5, -.35), .3), ((-.5, .1, -.35), .24), ((.55, .15, -.4), .24)], 31, 'growth', .075, 0xA2605F, True, floor=True); sacs(m, [(.3, 1.12, .12, .11), (-.38, .55, .28, .09), (.05, 1.0, -.05, .07), (.5, .62, .42, .08)]); m.decal((0, .004, 0), 3.0, 3.0, 'creep', (0, 1, 0), (0, 0, 1))
def sacs(m, l):
    for x, y, z, r in l: m.lathe((x, y - r, z), [(1e-3, 0), (r * .6, r * .16), (r * .95, r * .6), (r, r * 1.0), (r * .85, r * 1.5), (r * .45, r * 1.9), (1e-3, r * 2)], Mat('growth', 0xE8C860, 2.2, ALWAYS), 10, smooth=True)
@prop
def growthwall(m):
    r = np.random.default_rng(12); b = [(((i % 5) * .5 - 1.0 + r.uniform(-.14, .14), (i // 5) * .46 + .12 + r.uniform(-.12, .12), .0), r.uniform(.24, .38)) for i in range(30)]; blob(m, b, 32, 'growth', .085, 0x94555A, True, squash=(1, 1, .7), wall=True); sacs(m, [(-.5, 1.6, .16, .08), (.6, 2.1, .16, .1), (.2, .8, .18, .07), (-.8, .7, .13, .06)]); vines(m, [[(r.uniform(-1, 1), 2.75, .05), (r.uniform(-1, 1), 1.8, .16), (r.uniform(-1, 1), .9, .12), (r.uniform(-1.1, 1.1), .02, .1)] for _ in range(5)], .03, 'growthdark'); m.decal((0, 1.4, 0), 3.6, 3.6, 'creep')
@prop
def vine(m): r = np.random.default_rng(13); vines(m, [[(r.uniform(-.2, .2), 3.6, .05)] + [(r.uniform(-.24, .24), 3.6 - i * .6, r.uniform(.04, .13)) for i in range(1, 6)] + [(r.uniform(-.25, .25), .0, .08)] for _ in range(6)], .045, 'growthdark'); blob(m, [((0, 3.4, .04), .2), ((.1, 1.9, .06), .13), ((-.12, .7, .06), .14), ((0, .05, .1), .2)], 33, 'growth', .05, 0x94555A); m.decal((0, 1.8, 0), 1.6, 3.6, 'creep')
@prop
def pod(m): blob(m, [((0, .5, 0), .42), ((0, .8, .02), .34), ((.02, 1.02, 0), .2), ((.3, .1, .2), .2), ((-.28, .1, .22), .2), ((0, .1, -.32), .22)], 34, 'growth', .07, 0xA66A5C, True, floor=True); sacs(m, [(.0, .74, .30, .13), (.22, .5, .33, .09), (-.2, .95, .2, .07)]); vines(m, [[(0, 1.1, 0), (.1, .8, .38), (.25, .3, .42), (.5, .02, .5)], [(0, 1.1, 0), (-.2, .8, .33), (-.38, .3, .25), (-.6, .02, .4)], [(0, 1.1, 0), (-.05, .7, -.4), (.05, .02, -.6)]], .03, 'growthdark'); m.decal((0, .004, 0), 2.0, 2.0, 'creep', (0, 1, 0), (0, 0, 1))
@prop
def monitors(m):
    m.box((0, 1.6, .05), (3, 1.6, .08), P['charcoal'], .015, skip='z'); [screen(m, (x, y, .125), .88, .66, s) for (x, y), s in zip([(-.98, 1.99), (0, 1.99), (.98, 1.99), (-.98, 1.21), (0, 1.21), (.98, 1.21)], ('cams', 'map', 'wave', 'face', 'cams', 'text'))]; [m.tube([(x, .8, .06), (x, .35, .06), (x + .2, .02, .06)], .012, P['hose'], 5) for x in (-.6, -.5, .4)]
@prop
def fridge(m): m.box((0, 1, -.03), (1.4, 2, .68), P['white'], .02, skip='y'); [(m.box((x, 1.1, .325), (.66, 1.66, .035), P['iron'], .01, skip='z'), m.box((x, 1.1, .345), (.54, 1.5, .012), Mat('plastic', 0x5FA8B8, 1.2, ALWAYS), .004), handle(m, (x + s * .27, .9, .34), (x + s * .27, 1.35, .34), (0, 0, .03), .01)) for x, s in ((-.34, 1), (.34, -1))]; [m.box((x, y, .353), (.5, .012, .006), P['iron'], .001) for x in (-.34, .34) for y in (.7, 1.1, 1.5)]; [m.cyl((x, y, .35), .03, .1, Mat('plastic', c), 8) for x, y, c in ((-.5, .706, 0x9A2E28), (-.4, .706, 0x9A2E28), (-.2, 1.106, 0xC9A134), (.2, .706, 0x4A8A5A), (.3, 1.106, 0x9A2E28), (.5, 1.506, 0xB9C2BF))]; louvres(m, (0, .14, .312), 1.2, .16, 4); m.decal((0, 1.965, .312), .3, .06, 'label:bio')
@prop
def hood(m):
    m.box((0, .45, 0), (1.8, .88, .84), P['white'], .012, skip='y'); [m.box((x, .42, .424), (.86, .7, .014), P['cyan'], .006) for x in (-.44, .44)]; m.box((0, .905, 0), (1.72, .03, .82), P['steel'], .005); [m.box((x, 1.55, 0), (.07, 1.3, .84), P['white'], .01) for x in (-.865, .865)]; m.box((0, 2.3, 0), (1.8, .24, .85), P['white'], .015); m.box((0, 1.55, -.4), (1.68, 1.28, .04), P['tile'], .003); m.box((0, 2.17, .1), (1.4, .02, .2), Mat('plastic', 0xD8F2FF, 6, MAINS), .003); m.box((0, 1.98, .38), (1.66, .36, .02), Mat('plastic', 0x9CC4C2), .004); handle(m, (-.4, 1.82, .39), (.4, 1.82, .39), (0, 0, .03), .01); flask(m, (-.5, .925, .05), 0x7FBF50, 1.4); flask(m, (-.25, .925, -.1), 0xB87840); beaker(m, (.1, .925, .1)); rack_tubes(m, (.45, .925, 0)); m.box((.7, 1.0, -.2), (.2, .16, .2), P['dark'], .012); m.cyl((0, 2.42, -.1), .16, .6, P['steel'], 14, caps=''); led(m, (.6, 2.3, .426), 0xFFB050); m.decal((-.6, 2.3, .426), .22, .06, 'label:danger')
@prop
def scope(m):
    m.box((0, .45, .1), (.92, .74, 1.9), P['white'], .05, skip='y'); m.box((0, .9, .2), (.62, .12, 1.8), P['sheet'], .05); m.box((0, .03, .1), (.7, .06, 1.7), P['black'], .01); m.lathe((0, 1.3, -1.05), [(.46, 0), (.74, .0), (.85, .1), (.85, .8), (.74, .9), (.46, .9)], P['white'], 24, (0, 0, 1)); m.lathe((0, 1.3, -1.05), [(.46, .9), (.44, .86), (.44, .04), (.46, 0)], P['black'], 24, (0, 0, 1)); m.lathe((0, 1.3, -.17), [(.50, 0), (.53, .012), (.56, 0)], Mat('plastic', 0x7DF0FF, 4, MAINS), 24, (0, 0, 1)); m.box((0, .5, -.62), (1.5, .95, .8), P['white'], .05, skip='y'); screen(m, (.62, 1.95, -.16), .34, .24, 'cells'); m.decal((-.6, 1.86, -.148), .25, .07, 'label:danger'); [led(m, (-.72 + i * .05, 1.15, -.145), c) for i, c in enumerate((0x7CF08A, 0xF0B050, 0xFF5040))]
@prop
def synthesizer(m):
    m.box((0, .5, 0), (2.6, .98, .88), P['white'], .02, skip='y'); m.box((0, .04, .02), (2.5, .08, .86), P['black'], .006); m.box((0, 1.005, .05), (2.62, .04, .82), P['steel'], .008); m.box((0, 1.65, -.22), (2.6, 1.28, .44), P['light'], .03)
    for i, c in enumerate((0xB03A2E, 0x5FA84A, 0x3F7FC0)):
        x = -.85 + i * .42; m.box((x, 1.62, .01), (.30, .8, .03), P['charcoal'], .008); m.cyl((x, 1.28, .1), .1, .05, P['steel'], 12); m.cyl((x, 1.86, .1), .1, .05, P['steel'], 12); m.cyl((x, 1.33, .1), .075, .53, Mat('plastic', c, 1.2, MAINS), 12); m.tube([(x, 1.91, .1), (x, 2.12, .1), (x + .1, 2.2, -.05)], .015, P['hose'], 6); m.cyl((x, 1.03, .16), .13, .05, P['charcoal'], 14)
    screen(m, (.62, 1.78, .015), .8, .5, 'cells'); m.box((.62, 1.18, .12), (.8, .28, .2), P['charcoal'], .015); m.cyl((.62, 1.03, .22), .16, .03, P['black'], 14); [m.box((.36 + i * .1, 1.24, .225), (.06, .04, .012), P[c], .004) for i, c in enumerate(('amber', 'light', 'light', 'red', 'light', 'light'))]; [m.box((x, .5, .443), (.62, .8, .012), P['cyan'], .006) for x in (-.96, -.32, .32, .96)]; m.decal((-.95, 2.16, .004), .4, .09, 'label:bio')
@prop
def vault(m):
    m.box((0, .55, 0), (2.2, 1.08, .68), P['dark'], .02, skip='y'); m.box((0, 1.1, .02), (2.22, .04, .7), P['steel'], .008); m.box((0, 1.75, -.22), (2.2, 1.28, .26), P['charcoal'], .02); m.box((0, .05, .02), (2.1, .1, .66), P['black'], .006)
    for i in range(3): x = -.72 + i * .72; m.lathe((x, 1.12, .08), [(.2, 0), (.2, .03), (.15, .05), (.13, .05), (.13, .02), (1e-3, .02)], P['steel'], 16); m.box((x, 1.8, -.085), (.5, .7, .02), P['black'], .006); m.box((x, 1.2, .345), (.34, .025, .02), Mat('plastic', 0x8FFFE8, 3, ALWAYS), .003); m.decal((x, 1.36, -.072), .26, .07, 'label:subject')
    screen(m, (0, 2.24, -.075), .9, .16, 'green', circuit=ALWAYS); [m.box((x, .55, .345), (.68, .9, .014), P['grey'], .008) for x in (-.72, 0, .72)]; [m.decal((x, .55, .353), .4, .4, 'warning:BIOSAFETY 5') for x in (0,)]
@prop
def repairbay(m):
    m.box((0, .57, 0), (3, 1.12, .96), P['dark'], .02, skip='y'); m.box((0, 1.17, 0), (3.0, .06, 1.0), P['steel'], .01); m.box((-1.2, 1.7, -.15), (.48, 1.0, .58), P['orange'], .03); m.box((1.2, 1.9, -.15), (.38, 1.4, .38), P['iron'], .02); m.box((.75, 2.45, .02), (.95, .16, .18), P['iron'], .02); m.cyl((.35, 1.95, .05), .05, .45, P['steel'], 10); m.lathe((.35, 1.85, .05), [(1e-3, 0), (.03, .03), (.06, .12)], P['brass'], 10); screen(m, (-1.2, 1.9, .165), .36, .24, 'amber', circuit=ALWAYS); [m.box((x, .58, .485), (.7, .86, .014), P['orange'].of(.7), .008) for x in (-1.1, -.36, .36, 1.1)]; [louvres(m, (x, .36, .495), .46, .26, 5) for x in (-1.1, 1.1)]; m.lathe((-.35, 1.2, .1), [(.26, 0), (.26, .06), (.2, .08), (1e-3, .08)], P['iron'], 18); m.box((.35, 1.24, .1), (.36, .08, .36), P['iron'], .015); [m.tube([(-1.0, 1.5, .1), (-.7, 1.35, .3), (-.45, 1.25, .2)], .02, P['hose'], 6)]; m.decal((0, .95, .495), 2.8, .1, 'hazard'); m.box((-.35, 2.2, -.4), (1.1, .8, .04), P['steel'], .006); [m.box((-.8 + i * .13, 2.2, -.36), (.03, .3 + .1 * (i % 3), .02), P['iron'], .005) for i in range(8)]
@prop
def pumpset(m): m.box((0, .06, 0), (1.8, .12, 1.1), P['charcoal'], .015); m.cyl((.05, .42, 0), .26, .75, P['teal'], 18, (1, 0, 0), .02); [m.lathe((.12 + i * .1, .42, 0), [(.26, 0), (.29, 0), (.29, .02), (.26, .02)], P['teal'], 18, (1, 0, 0)) for i in range(7)]; m.lathe((-.5, .42, -.18), [(1e-3, 0), (.2, 0), (.36, .05), (.36, .3), (.2, .36), (1e-3, .36)], P['iron'], 18, (0, 0, 1)); m.cyl((-.42, .72, 0), .1, .5, P['steel'], 12); m.lathe((-.42, 1.18, 0), [(.1, 0), (.17, 0), (.17, .05), (.17, .1), (.1, .1)], P['steel'], 14); m.cyl((-.95, .42, 0), .12, .3, P['steel'], 12, (1, 0, 0)); m.lathe((-.42, 1.0, .1), [(.08, 0), (.1, .01), (.08, .02)], P['red'], 14, (0, 0, 1)); m.box((.45, .85, 0), (.4, .3, .3), P['grey'], .02); m.decal((.45, .87, .151), .12, .12, 'gauge'); m.box((-.05, .2, 0), (1.2, .16, .5), P['dark'], .012)
@prop
def fusebox(m): m.box((0, 1.35, .09), (.8, 1.1, .18), P['grey'], .015, skip='z'); m.box((-.02, 1.35, .186), (.70, 1.0, .014), P['light'], .006); m.box((.28, 1.35, .2), (.03, .14, .025), P['steel'], .006); m.decal((-.02, 1.55, .194), .30, .36, 'warning:HIGH VOLTAGE'); [m.cyl((x, 1.9, .09), .022, 1.2, P['steel'], 8, caps='') for x in (-.25, -.15, .2)]; led(m, (-.27, .95, .194), 0xF0B050)
@prop
def bed(m): m.box((0, .40, 0), (.84, .14, 1.9), P['sheet'], .05); m.box((0, .28, 0), (.9, .10, 2.0), P['iron'], .012); m.box((0, .5, -.7), (.5, .1, .32), P['cloth'], .045); m.box((.02, .485, .25), (.88, .05, 1.1), P['cloth'], .025); [m.box((x, .14, z), (.05, .28, .05), P['iron'], .006) for x in (-.4, .4) for z in (-.92, .92)]; m.tube([(-.42, .3, -.97), (-.42, .8, -.97), (.42, .8, -.97), (.42, .3, -.97)], .018, P['iron'], 6); [m.box((x, .55, -.97), (.014, .5, .014), P['iron'], .002) for x in (-.2, 0, .2)]; m.decal((.1, .513, .3), .55, .55, 'stain', (0, 1, 0), (0, 0, 1))
@prop
def sink(m): m.box((0, .8, -.02), (.6, .18, .43), P['steel'], .03); m.box((0, .885, .02), (.42, .012, .28), P['black'], .004); m.tube([(0, .88, -.18), (0, 1.08, -.18), (0, 1.1, -.08), (0, 1.03, -.05)], .013, P['steel'], 6); [m.cyl((x, .885, -.18), .022, .03, P['steel'], 8) for x in (-.12, .12)]; m.tube([(0, .72, 0), (0, .5, 0), (0, .45, -.2)], .025, P['steel'], 8); m.box((0, 1.5, -.2), (.45, .6, .015), P['steel'].of(1.2), .004); m.decal((0, .5, -.2), .4, .6, 'drips')
@prop
def bin(m): m.lathe((0, 0, 0), [(1e-3, 0), (.17, 0), (.21, .56), (.225, .56), (.225, .62), (.2, .68), (1e-3, .7)], P['amber'], 14); m.decal((0, .34, .197), .2, .06, 'label:bio', (0, -.07, 1))
@prop
def vending(m): m.box((0, .95, -.03), (1, 1.9, .74), P['red'], .03, skip='y'); m.box((-.12, 1.15, .345), (.66, 1.2, .02), P['black'], .01); m.box((-.12, 1.15, .356), (.6, 1.12, .006), Mat('plastic', 0x355058, .8, MAINS), .002); r = np.random.default_rng(5); [m.box((-.36 + i * .12, .72 + j * .22, .365), (.07, .13, .02), P[['amber', 'cyan', 'white', 'green', 'red'][r.integers(5)]], .008) for i in range(5) for j in range(5) if r.random() < .75]; m.box((.36, 1.25, .345), (.18, .6, .02), P['charcoal'], .006); m.decal((.36, 1.22, .356), .11, .14, 'keypad'); led(m, (.36, 1.42, .355), 0x7CF08A); m.box((-.12, .32, .345), (.6, .2, .02), P['black'], .01); m.decal((0, 1.81, .341), .8, .12, 'title:NO SMOKING' if 'title:NO SMOKING' in SHEET['rects'] else 'label:serial')
@prop
def sofa(m): m.box((0, .2, .02), (1.96, .22, .8), P['clothred'], .04); [m.box((x, .4, .06), (.92, .14, .7), P['clothred'], .05) for x in (-.47, .47)]; m.box((0, .62, -.33), (1.96, .5, .2), P['clothred'], .07); [m.box((s * .94, .4, .02), (.14, .42, .8), P['clothred'], .05) for s in (-1, 1)]; feet(m, (-.85, .85), (-.3, .3), .1, .025); m.decal((.4, .474, .1), .5, .5, 'stain', (0, 1, 0), (0, 0, 1)); m.box((-.5, .5, -.1), (.36, .3, .12), P['clothblue'], .06, rot=rotx(-.5) @ rotz(.2))
@prop
def planter(m):
    m.box((0, .28, 0), (1.4, .56, .6), P['concrete'], .025, skip='yY'); m.box((0, .52, 0), (1.3, .05, .5), P['wooddark'].of(.6), .003); m.box((0, .56, .27), (1.4, .06, .06), P['concrete'], .015); m.box((0, .56, -.27), (1.4, .06, .06), P['concrete'], .015); [m.box((s * .67, .56, 0), (.06, .06, .5), P['concrete'], .015) for s in (-1, 1)]; r = np.random.default_rng(9)
    for _ in range(26):
        x, z, a, l, t = r.uniform(-.55, .55), r.uniform(-.17, .17), r.uniform(0, 2 * pi), r.uniform(.25, .6), r.uniform(.25, .8); d = np.array((math.sin(a), 0, math.cos(a))); u = np.cross((0, 1, 0), d); p = [np.array((x, .54, z)) + d * l * t * k ** 1.6 + np.array((0, l * (k - .25 * k * k), 0)) for k in (0, .35, .7, 1)]; w = (.012, .035, .03, .002)
        for i in range(3):
            for s in (1, -1): m.quad(p[i] - u * w[i], p[i] + u * w[i], p[i + 1] + u * w[i + 1], p[i + 1] - u * w[i + 1], Mat('plastic', 0x4C6A3A if r.random() < .6 else 0x6E6A38), normal=(np.cross(u, p[i + 1] - p[i])) * s)
@prop
def rubble(m):
    r = np.random.default_rng(10)
    for i in range(34): k = r.uniform(.12, .42) * (1 - .3 * (i > 20)); x, z = r.normal(0, .34), r.normal(0, .28); y = max(k * .3, .42 - .55 * math.hypot(x - .1, z)) * r.uniform(.5, 1.05); R = rotx(r.uniform(-1, 1)) @ roty(r.uniform(0, 3)) @ rotz(r.uniform(-1, 1)); m.box((x, y, z), (k, k * r.uniform(.4, .8), k * r.uniform(.6, 1)), P[['concrete', 'slab', 'concrete', 'tile', 'slab'][r.integers(5)]], .025, rot=R)
    [m.tube([(r.uniform(-.4, .4), .3, r.uniform(-.3, .3)), (r.uniform(-.6, .6), .8, r.uniform(-.4, .4)), (r.uniform(-.7, .7), 1.0, r.uniform(-.5, .5))], .008, P['rust'], 5) for _ in range(5)]; m.decal((0, .004, 0), 2.6, 2.2, 'stain', (0, 1, 0), (0, 0, 1))
@prop
def bigtank(m):
    m.lathe((0, 0, 0), [(1.72, 0), (1.72, .30), (1.62, .40), (1.62, .62), (1.5, .70), (1.18, .70), (1e-3, .70)], P['charcoal'], 40); rings(m, 1.7, (.05, .24), 'iron', .04, .03, 40); m.lathe((0, 5.3, 0), [(1e-3, 0), (1.18, 0), (1.45, .1), (1.6, .25), (1.6, .7), (1.3, .8), (1e-3, .8)], P['charcoal'], 40); rings(m, 1.58, (5.55, 5.85), 'iron', .05, .03, 40); m.lathe((0, .70, 0), [(1.1, 0), (1.1, .03), (1e-3, .03)], Mat('plastic', 0x8FFFE8, 5, ALWAYS), 32); m.lathe((0, 5.29, 0), [(1e-3, 0), (1.05, 0)], Mat('plastic', 0x8FFFE8, 3, ALWAYS), 32)
    for i in range(6): a = i * pi / 3; d = np.array((math.sin(a), 0, math.cos(a))); m.box(d * 1.26 + (0, 3, 0), (.10, 4.7, .09), P['iron'], .015, yaw=a); m.box(d * 1.5 + (0, .72, 0), (.3, .12, .3), P['iron'], .02, yaw=a); m.box(d * 1.64 + (0, .5, 0), (.5, .03, .03), Mat('plastic', 0x7DF0FF, 4, MAINS), .004, yaw=a)
    blob(m, [((0, 2.5, 0), .55), ((.15, 3.2, .05), .42), ((-.1, 3.75, 0), .30), ((-.25, 1.9, .1), .42), ((.3, 1.5, -.1), .30), ((-.45, 2.9, .25), .22), ((.45, 2.7, .25), .22), ((-.6, 2.5, .4), .14), ((.65, 2.3, .4), .14), ((.05, 4.05, .1), .22), ((-.35, 1.2, .1), .2), ((.35, 1.05, 0), .17)], 50, 'growth', .075, 0xB28A88, True); r = np.random.default_rng(3); vines(m, [[(r.uniform(-.7, .7), 5.28, r.uniform(-.7, .7)), (r.uniform(-.8, .8), 4.6, r.uniform(-.8, .8)), (r.uniform(-.3, .3), 4.0, r.uniform(-.3, .3))] for _ in range(6)] + [[(r.uniform(-.8, .8), .74, r.uniform(-.8, .8)), (r.uniform(-.7, .7), 1.2, r.uniform(-.7, .7)), (r.uniform(-.3, .3), 1.8, r.uniform(-.3, .3))] for _ in range(6)], .05, 'growthdark'); [screen(m, np.array((math.sin(a), 0, math.cos(a))) * 1.70 + (0, .5, 0), .5, .26, s, (math.sin(a), .25, math.cos(a))) for a, s in ((0, 'wave'), (pi, 'face'), (pi / 2, 'text'), (-pi / 2, 'cells'))]
    for i in range(8): a = i * pi / 4 + .2; d = np.array((math.sin(a), 0, math.cos(a))); m.tube([d * 1.1 + (0, 6.05, 0), d * 1.1 + (0, 6.8, 0), d * 1.4 + (0, 7.95, 0)], .07 if i % 2 else .11, P['hose' if i % 2 else 'steel'], 8)
@prop
def screen_(m): m.box((0, 0, .03), (1.8, 1.05, .06), P['charcoal'], .015, skip='z'); screen(m, (0, 0, .09), 1.6, .9, 'map')
T['screen'] = T.pop('screen_')
@prop
def dish(m):
    """An aerial that nobody has turned for nine days."""
    m.box((0, .06, 0), (1.4, .12, 1.4), P['concrete'], .03, skip='y'); m.lathe((0, .12, 0), [(.56, 0), (.56, .10), (.44, .22), (.30, .70), (.24, .86), (1e-3, .88)], P['grey'], 20); bolts(m, [(math.sin(a) * .50, .24, math.cos(a) * .50) for a in np.linspace(0, 2 * pi, 10, endpoint=False)], r=.022); m.cyl((0, .96, 0), .16, 1.5, P['steel'], 14); m.lathe((0, 1.9, 0), [(.19, 0), (.21, .03), (.21, .13), (.19, .16)], P['yellow'], 14); m.box((0, 2.62, -.06), (.34, .5, .30), P['dark'], .03)
    led(m, (.12, 2.72, .10), 0xFF5030, r=.014, circuit=ALWAYS); m.tube([(.2, .3, .3), (.24, 1.0, .16), (.15, 1.8, .14), (.12, 2.5, .10)], .022, P['hose'], 6)
    n = 28; c = np.array((0, 3.42, -.02)); prof = [(.10, -.10), (.45, -.075), (.85, .02), (1.24, .19)]
    for (r0, z0), (r1, z1) in zip(prof, prof[1:]):
        for i in range(n):
            a, b = i * 2 * pi / n, (i + 1) * 2 * pi / n; q = [c + (math.cos(t) * r, math.sin(t) * r * .96, z) for t, r, z in ((a, r0, z0), (b, r0, z0), (b, r1, z1), (a, r1, z1))]; k = P['light'].of(1.05 if i % 4 else .78); d = np.array((-math.cos((a + b) / 2) * .3, -math.sin((a + b) / 2) * .3, 1.)); m.quad(*q, k, normal=d); m.quad(*[x - (0, 0, .02) for x in q], P['grey'], normal=-d)
    m.tube([c + (math.cos(t) * 1.25, math.sin(t) * 1.2, .19) for t in np.linspace(0, 2 * pi, 29)], .022, P['steel'], 6); [m.tube([c + (math.cos(t) * .8, math.sin(t) * .77, .03), c + (0, 0, .24)], .013, P['steel'], 6) for t in (pi / 2, pi * 7 / 6, pi * 11 / 6)]; m.cyl(c + (0, 0, .15), .06, .12, P['charcoal'], 10, (0, 0, 1), .01); m.box(c + (0, 0, -.16), (.5, .16, .10), P['dark'], .02); m.decal((0, .72, .33), .22, .14, 'label:serial', (0, .1, 1))
@prop
def table(m):
    m.box((0, .735, 0), (2.4, .045, .9), P['wood'], .014); m.box((0, .70, 0), (2.2, .03, .7), P['iron'], .004)
    for x in (-.95, .95): [m.box((x, .36, z), (.05, .70, .05), P['dark'], .008) for z in (-.30, .30)]; m.box((x, .06, 0), (.06, .05, .70), P['dark'], .008); m.box((x, .5, 0), (.03, .04, .56), P['dark'], .004)
    m.decal((.3, .759, .1), .7, .6, 'stain', (0, 1, 0), (0, 0, 1)); m.lathe((-.62, .757, .1), [(1e-3, 0), (.085, 0), (.105, .012), (.10, .012), (.08, .004), (1e-3, .004)], P['white'], 16); m.lathe((-.36, .757, -.12), [(1e-3, 0), (.033, 0), (.037, .085), (.033, .085), (.031, .01), (1e-3, .01)], P['cyan'], 12); m.box((.62, .762, -.16), (.36, .012, .26), P['amber'].of(.8), .004, yaw=.2)
@prop
def bunk(m):
    for x in (-.44, .44):
        for z in (-.97, .97): m.box((x, .95, z), (.055, 1.9, .055), P['iron'], .010); m.box((x, 1.905, z), (.065, .02, .065), P['black'], .006)
    for y, c in ((.35, 'clothblue'), (1.5, 'cloth')):
        m.box((0, y - .07, 0), (.88, .05, 1.94), P['iron'], .008); m.box((0, y + .02, 0), (.84, .14, 1.90), P['sheet'], .05); m.box((0, y + .11, -.72), (.52, .09, .32), P['sheet'].of(1.1), .042); m.box((.01, y + .085, .22), (.89, .05, 1.34), P[c], .024); m.box((-.03, y + .115, -.40), (.80, .03, .20), P['sheet'], .014)
    for z in (-.97, .97): [m.tube([(-.44, y, z), (.44, y, z)], .015, P['iron'], 6) for y in (.62, .95, 1.80)]
    [m.tube([(.455, .50 + i * .30, .52), (.455, .50 + i * .30, .90)], .014, P['steel'], 6) for i in range(4)]; [m.tube([(.455, .35, z), (.455, 1.72, z)], .014, P['steel'], 6) for z in (.52, .90)]; m.decal((.1, .489, .3), .5, .5, 'stain', (0, 1, 0), (0, 0, 1)); m.box((-.41, 1.12, -.55), (.01, .26, .20), P['white'], .002)
@prop
def suitcases(m):
    def case(c, w, h, d, k, yaw=0, strap=True):
        R = roty(yaw); q = lambda x, y, z: np.asarray(c, float) + R @ np.array((x, y, z)); m.box(c, (w, h, d), P[k], .035, rot=R); [m.box(q(x, 0, 0), (.045, h + .012, d + .012), P['wooddark'] if strap else P['iron'], .008, rot=R) for x in (-w * .3, w * .3)]; [m.box(q(sx * (w / 2 - .02), sy * (h / 2 - .02), sz * (d / 2 - .02)), (.07, .07, .07), P['brass'] if strap else P['iron'], .012, rot=R) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]; handle(m, q(-.08, h / 2, 0), q(.08, h / 2, 0), (0, .04, 0), .011, 'black')
    case((-.45, .26, .02), .56, .50, .20, 'clothred', .12); case((-.38, .20, -.20), .62, .38, .18, 'clothblue', -.05, False); case((.32, .30, 0), .78, .58, .24, 'wooddark', -.06); case((.24, .12, .20), .60, .22, .17, 'green', .02, False); case((.2, .69, -.02), .62, .19, .40, 'cloth', .16)
    m.box((.56, .23, -.18), (.20, .22, .16), M('fabric', 0x9A7F62), .07); m.box((.56, .37, -.17), (.14, .12, .12), M('fabric', 0x9A7F62), .055); [m.box((.56 + s * .05, .435, -.17), (.045, .045, .03), M('fabric', 0x8A6F54), .014) for s in (-1, 1)]; [m.cyl((.56 + s * .028, .38, -.108), .009, .006, P['black'], 6, (0, 0, 1)) for s in (-1, 1)]
@prop
def hoop(m):
    m.box((0, 3.0, -.3), (1.4, 1.0, .05), P['white'], .012); [m.box((0, y, -.272), (.52, .045, .006), P['red'], .001) for y in (2.74, 3.10)]; [m.box((s * .24, 2.92, -.272), (.045, .40, .006), P['red'], .001) for s in (-1, 1)]; [m.box((s * .68, 3.0, -.272), (.04, 1.0, .006), P['red'], .001) for s in (-1, 1)]
    m.box((0, 1.7, -.6), (.14, 3.4, .14), P['blue'], .02); m.box((0, .1, -.6), (.9, .2, .8), P['charcoal'], .03); [m.tube([(0, y, -.6), (0, y + .12, -.33)], .03, P['blue'], 8) for y in (2.72, 3.1)]; [m.tube([(math.sin(a) * .23, 2.62, math.cos(a) * .23), (math.sin(b) * .23, 2.62, math.cos(b) * .23)], .011, P['orange'], 6) for a, b in ((i * pi / 8, (i + 1) * pi / 8) for i in range(16))]; m.box((0, 2.62, -.255), (.14, .08, .06), P['orange'], .008)
    for i in range(12):
        a, b = i * pi / 6, (i + 1) * pi / 6; p = lambda t, y, k: (math.sin(t) * k, y, math.cos(t) * k); m.tube([p(a, 2.61, .225), p(b, 2.43, .17), p(a, 2.26, .13)], .004, P['sheet'], 3); m.tube([p(b, 2.61, .225), p(a, 2.43, .17), p(b, 2.26, .13)], .004, P['sheet'], 3)
@prop
def washer(m):
    m.box((0, .48, -.01), (.74, .95, .66), P['white'], .025, skip='y'); m.box((0, .88, .322), (.72, .13, .012), P['light'], .004); m.lathe((0, .44, .318), [(.21, 0), (.24, .008), (.24, .030), (.20, .038), (.17, .030)], P['steel'], 22, (0, 0, 1)); m.lathe((0, .44, .325), [(.17, .02), (.13, -.02), (1e-3, -.035)], M('plastic', 0x1C2A2E), 20, (0, 0, 1)); m.box((.225, .44, .35), (.035, .09, .02), P['dark'], .008)
    [m.cyl((x, .885, .328), .027, .022, P['dark'], 12, (0, 0, 1), .004) for x in (.12, .24)]; m.box((-.17, .885, .330), (.22, .06, .006), P['black'], .002); led(m, (-.24, .885, .335), 0xF0B050); m.box((0, .04, .315), (.70, .07, .012), P['grey'], .003); m.decal((0, .30, .324), .5, .5, 'drips'); m.box((.02, .966, -.02), (.42, .02, .34), P['cloth'], .010, yaw=.2)
@prop
def stem(m):
    """What grows here instead of trees. There is a lamp in every blossom, and nobody planted it."""
    r = np.random.default_rng(41); bark = 'growthdark'; vines(m, [[(math.cos(a) * .42, .02, math.sin(a) * .42), (math.cos(a + .5) * .17, .6, math.sin(a + .5) * .17), (math.cos(a + 1.3) * .13, 1.6, math.sin(a + 1.3) * .13), (math.cos(a + 2.2) * .12, 2.7, math.sin(a + 2.2) * .12), (math.cos(a + 2.8) * .34, 3.45, math.sin(a + 2.8) * .34), (math.cos(a + 3.0) * .72, 3.60, math.sin(a + 3.0) * .72)] for a in np.linspace(0, 2 * pi, 7, endpoint=False)], .075, bark)
    blob(m, [((0, .10, 0), .26), ((.24, .05, .1), .17), ((-.2, .05, -.16), .18), ((0, .9, 0), .13), ((.03, 1.7, .02), .11), ((0, 2.5, 0), .12), ((0, 3.3, 0), .20)], 42, 'growth', .075, 0x9A6258)
    for i in range(9):                                                              # the leaves of the crown
        a = i * 2 * pi / 9 + r.uniform(-.1, .1); d, u = np.array((math.cos(a), 0, math.sin(a))), np.array((-math.sin(a), 0, math.cos(a))); l = r.uniform(.70, .84); p = [np.array((0, 3.40, 0)) + d * l * k + np.array((0, y, 0)) for k, y in ((.10, 0), (.40, .14), (.75, .15), (1.0, .02))]; w = (.05, .19, .17, .02); c = Mat('growth', [0x7A3E46, 0x8A4A44, 0x6A3A50][i % 3])
        for j in range(3): [m.quad(p[j] - u * w[j], p[j] + u * w[j], p[j + 1] + u * w[j + 1], p[j + 1] - u * w[j + 1], c, normal=np.cross(u, p[j + 1] - p[j]) * s) for s in (1, -1)]
    for i in range(5):
        a = i * 2 * pi / 5 + .4; q = np.array((math.cos(a) * r.uniform(.42, .60), 3.40, math.sin(a) * r.uniform(.42, .60))); y = r.uniform(.22, .46); m.tube([q + (0, .08, 0), q + (.02, -y * .5, 0), q + (0, -y, 0)], .008, P[bark], 5); m.lathe(q + (0, -y - .13, 0), [(1e-3, 0), (.028, .012), (.05, .05), (.045, .10), (.02, .13), (1e-3, .135)], Mat('growth', 0xFFC27A, 3.4, ALWAYS), 8, smooth=True)
    m.decal((0, .004, 0), 2.6, 2.6, 'creep', (0, 1, 0), (0, 0, 1))
@prop
def root(m):
    r = np.random.default_rng(43); blob(m, [((r.uniform(-.06, .06), .12 + .03 * math.sin(z * 2), z), .20 - .03 * abs(z) / 2 + .03 * math.sin(z * 3)) for z in np.linspace(-1.85, 1.85, 15)], 44, 'growth', .075, 0x7A4A42, True, squash=(1.2, 1, 1), floor=True)
    vines(m, [[(s * r.uniform(.08, .2), r.uniform(.15, .28), z0), (s * r.uniform(.2, .32), .10, z0 + .5), (s * r.uniform(.05, .2), .26, z0 + 1.0), (s * .34, .03, z0 + 1.5)] for s, z0 in ((1, -1.9), (-1, -1.6), (1, -.9), (-1, -.3), (1, .3), (-1, .4))], .035, 'growthdark'); m.decal((0, .004, 0), 1.8, 4.2, 'creep', (0, 1, 0), (0, 0, 1))
@prop
def vat(m):
    """The big one: three metres across, and what hangs in it has turned round to look."""
    m.lathe((0, 0, 0), [(1.5, 0), (1.5, .24), (1.42, .34), (1.36, .60), (1.12, .60), (1e-3, .60)], P['charcoal'], 36); rings(m, 1.49, (.05, .20), 'iron', .04, .03, 36); m.lathe((0, 4.6, 0), [(1e-3, 0), (1.12, 0), (1.34, .08), (1.48, .22), (1.48, .52), (1.2, .6), (1e-3, .6)], P['charcoal'], 36); m.lathe((0, .60, 0), [(1.04, 0), (1.04, .03), (1e-3, .03)], Mat('plastic', 0x8FFFE8, 5, ALWAYS), 28); m.lathe((0, 4.59, 0), [(1e-3, 0), (1.0, 0)], Mat('plastic', 0x8FFFE8, 3, ALWAYS), 28)
    for i in range(5): a = i * 2 * pi / 5 + .3; d = np.array((math.sin(a), 0, math.cos(a))); m.box(d * 1.19 + (0, 2.6, 0), (.09, 4.0, .08), P['iron'], .015, yaw=a); m.box(d * 1.44 + (0, .42, 0), (.44, .03, .03), Mat('plastic', 0x7DF0FF, 4, MAINS), .004, yaw=a)
    blob(m, [((0, 2.2, 0), .42), ((.1, 2.8, .04), .34), ((-.06, 3.3, .05), .24), ((-.2, 1.7, .08), .30), ((.24, 1.4, -.06), .22), ((-.36, 2.5, .22), .17), ((.38, 2.4, .22), .17), ((-.48, 2.15, .38), .11), ((.52, 2.0, .38), .11), ((0, 3.55, .16), .18), ((-.26, 1.1, .1), .15), ((.28, .95, 0), .13)], 51, 'growth', .06, 0xB28A88, True); sacs(m, [(.02, 2.55, .34, .10), (-.10, 3.45, .24, .035), (.10, 3.45, .24, .035)])
    r = np.random.default_rng(4); vines(m, [[(r.uniform(-.6, .6), 4.58, r.uniform(-.6, .6)), (r.uniform(-.7, .7), 4.1, r.uniform(-.7, .7)), (r.uniform(-.2, .2), 3.6, r.uniform(-.2, .2))] for _ in range(6)] + [[(r.uniform(-.7, .7), .64, r.uniform(-.7, .7)), (r.uniform(-.6, .6), 1.0, r.uniform(-.6, .6)), (r.uniform(-.2, .2), 1.6, r.uniform(-.2, .2))] for _ in range(5)], .032, 'growthdark'); [m.tube([(math.sin(a) * .9, 5.15, math.cos(a) * .9), (math.sin(a) * 1.0, 5.7, math.cos(a) * 1.0)], .07, P['hose' if i % 2 else 'steel'], 8) for i, a in enumerate(np.linspace(0, 2 * pi, 6, endpoint=False))]; screen(m, (0, .30, 1.50), .36, .20, 'wave')
@prop
def seat(m):
    m.box((0, .43, .01), (.56, .10, .56), P['clothblue'], .04); m.box((0, .90, -.27), (.56, .86, .075), P['clothblue'], .035, rot=rotx(-.02)); m.box((0, 1.24, -.225), (.34, .16, .05), P['clothblue'].of(1.15), .024); [m.box((s * .285, .60, -.02), (.045, .05, .40), P['black'], .014) for s in (-1, 1)]; [m.box((s * .285, .50, -.12), (.035, .16, .05), P['iron'], .008) for s in (-1, 1)]; m.box((0, .19, 0), (.12, .38, .12), P['iron'], .012); m.box((0, .025, 0), (.48, .05, .48), P['dark'], .012); bolts(m, [(x, .05, z) for x in (-.18, .18) for z in (-.18, .18)]); m.decal((.05, .483, .05), .4, .4, 'stain', (0, 1, 0), (0, 0, 1))
@prop
def hideaway(m):
    [m.box(c, s, P['deep'], .01) for c, s in (((0, .95, -.46), (1.2, 1.9, .04)), ((-.58, .95, 0), (.04, 1.9, .96)), ((.58, .95, 0), (.04, 1.9, .96)), ((0, 1.88, 0), (1.2, .04, .96)))]; m.box((0, .02, 0), (1.12, .04, .92), P['charcoal'], .006); m.box((0, 1.62, -.2), (1.12, .025, .5), P['iron'], .004); m.tube([(-.56, 1.5, .1), (.56, 1.5, .1)], .013, P['steel'], 6); m.box((-.3, 1.2, .08), (.05, .55, .34), P['cloth'], .02); [m.box((s * .6, .95, .49), (.05, 1.9, .03), P['blue'], .006) for s in (-1, 1)]; m.box((0, 1.9, .5), (1.26, .05, .05), P['iron'], .008); m.box((0, .01, .5), (1.26, .02, .05), P['iron'], .004); [m.decal((.602 * s, 1.2, 0), .5, .13, 'label:serial', (s, 0, 0)) for s in (-1, 1)]
def extra(m): pass
for n in ('hatchrim', 'extinguisher', 'sign'): T[n] = extra

def make(name, seed=0): m = Mesh(); T[name](m); return m.bake() if m.n else m
