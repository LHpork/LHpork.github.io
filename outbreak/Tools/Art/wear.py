"""What can be worn on the head (origin: the middle of the head) and on the back (origin: the filter unit between the shoulders, +z away from the body).
  wear.py <texture dir> <out dir>"""
import os, sys, math
import numpy as np
from kit import *
import kit
from growths import smooth
from things import own, glow
pi = math.pi; T = {}
def wear(f): T[f.__name__] = f; return f
@wear
def head1(m):      # work lamp
    m.lathe((0, .055, -.012), [(.156, -.014), (.162, -.010), (.162, .012), (.156, .016)], P['black'], 24); m.box((0, .075, .158), (.075, .060, .035), P['charcoal'], .010); m.cyl((0, .075, .172), .024, .020, P['steel'], 14, (0, 0, 1)); m.disc((0, .075, .1925), (0, 0, 1), .020, glow(0xFFF2D0, 10), 14); m.box((0, .06, -.175), (.07, .045, .025), P['charcoal'], .008); m.tube(smooth([(.03, .07, -.185), (.09, .10, -.15), (.155, .075, -.02), (.10, .09, .13), (.035, .08, .16)], 4), .005, P['black'], 5)
@wear
def head2(m):      # ear defenders
    m.tube([(math.cos(a) * .180, .0 + math.sin(a) * .185, -.01) for a in np.linspace(0, pi, 13)], .010, P['black'], 8); [(m.cyl((s * .160, -.012, -.005), .056, .045, P['orange'], 18, (s, 0, 0), .014), m.lathe((s * .150, -.012, -.005), [(.040, 0), (.058, .004), (.058, .016), (.050, .020)], P['black'], 18, (s, 0, 0)), m.box((s * .204, -.012, -.005), (.004, .034, .034), P['white'], .001)) for s in (-1, 1)]
@wear
def head3(m):      # plush ears
    m.tube([(math.cos(a) * .158, .02 + math.sin(a) * .160, -.01) for a in np.linspace(.35, pi - .35, 9)], .009, P['clothred'], 8)
    for s in (-1, 1): R = rotz(-s * .42); q = Mesh(); q.lathe((0, 0, -.020), [(1e-3, 0), (.050, .004), (.058, .020), (.050, .036), (1e-3, .040)], M('fabric', 0x9A7A62), 18, (0, 0, 1), smooth=True); q.lathe((0, -.004, .018), [(.034, 0), (.030, .005), (1e-3, .007)], M('fabric', 0xC9968A), 16, (0, 0, 1), smooth=True); m.append(q, (s * .100, .178, -.01), R)
@wear
def head4(m):      # a sprout
    m.lathe((0, .150, -.01), [(.040, 0), (.030, .010), (.012, .014)], M('growth', 0x5C4A3A), 12); m.tube(smooth([(0, .155, -.01), (.006, .195, -.008), (-.004, .235, -.002), (.002, .265, .004)], 4), .0055, P['green'], 6)
    for s, y, a in ((1, .262, .35), (-1, .262, .5), (1, .215, .1)):
        w = [0, .020, .027, .020, .002]; q = [(0, .265 if y > .25 else y, .004)]; u = np.array((s * math.cos(a), math.sin(a), .15 * s)); u /= np.linalg.norm(u); sd = np.cross(u, (0, 1, 0)); sd /= np.linalg.norm(sd)
        for i in range(4):
            for sg in (1, -1): p = [np.array(q[0]) + u * (.018 * k) + np.array((0, .010 * math.sin(k * .8), 0)) for k in (i, i + 1)]; m.quad(p[0] - sd * w[i], p[1] - sd * w[i + 1], p[1] + sd * w[i + 1], p[0] + sd * w[i], M('growth', 0x6FA14A), normal=(0, sg, 0))
@wear
def head5(m): m.box((0, .165, -.012), (.21, .016, .21), P['orange'], .006); m.lathe((0, .172, -.012), [(.080, 0), (.066, .055), (.060, .056), (.048, .105), (.044, .106), (.026, .175), (.022, .180), (1e-3, .180)], P['orange'], 20, mats=[None, None, P['white'], None, None, None, None])
@wear
def head6(m): m.cyl((.10, .115, -.05), .018, .030, P['charcoal'], 10); m.tube([(.10, .14, -.05), (.112, .30, -.075), (.120, .40, -.09)], .0035, P['steel'], 6); m.cyl((.120, .398, -.09), .009, .018, glow(0xFF4030, 10), 10); m.tube([(.10, .165, -.05), (.10, .185, -.02), (.10, .21, -.075), (.115, .235, -.03), (.11, .26, -.09)], .0025, P['copper'], 5)
@wear
def head7(m):      # paper crown
    n = 10; R, y = .150, .085
    for i in range(n):
        a, b = i / n * 2 * pi, (i + 1) / n * 2 * pi; f = lambda t, h, r=R: (math.sin(t) * r, y + h, math.cos(t) * r - .012); c = (a + b) / 2
        for k, sg in ((0, 1), (-.0015, -1)): r = R + k; nr = np.array((math.sin(c), 0, math.cos(c))) * sg; m.quad(f(a, 0, r), f(b, 0, r), f(b, .055, r), f(a, .055, r), M('plastic', 0xD6B24A), normal=nr); pts = np.array([f(a, .055, r), f(b, .055, r), f(c, .105, r + .006)]); ok = np.cross(pts[1] - pts[0], pts[2] - pts[0]) @ nr > 0; m.add(pts, nr, (math.cos(c), 0, -math.sin(c)), [(0, 0), (.09, 0), (.045, .05)], M('plastic', 0xD6B24A), m.chart_of(.09, .05), [(0, 0), (.09, 0), (.045, .05)], [0, 1, 2] if ok else [0, 2, 1])
        if i % 2: m.box((math.sin(c) * (R + .001), y + .030, math.cos(c) * (R + .001) - .012), (.018, .018, .004), P['red'], .002, yaw=c)
@wear
def head8(m): m.lathe((0, .050, -.014), [(.160, 0), (.166, .006), (.168, .024), (.165, .044), (.158, .050)], P['sheet'], 24); m.lathe((0, .072, -.014), [(.158, 0), (.169, .004), (.169, .022), (.156, .030)], P['sheet'], 24); m.box((.05, .085, .148), (.05, .030, .012), P['sheet'], .005, yaw=.32); m.box((-.045, .078, .152), (.034, .026, .006), M('fabric', 0x7A2A24), .002, yaw=-.28); m.tube(smooth([(.10, .080, -.13), (.125, .03, -.145), (.120, -.03, -.150)], 3), .008, P['sheet'], 5)
@wear
def back1(m): m.lathe((0, -.115, .050), [(1e-3, 0), (.046, .006), (.056, .022), (.056, .190), (.046, .208), (.020, .218), (.018, .235), (1e-3, .236)], P['yellow'], 18, smooth=False); [m.lathe((0, y, .050), [(.0565, 0), (.0595, .004), (.0595, .014), (.0565, .018)], P['black'], 18) for y in (-.06, .055)]; m.cyl((0, .115, .050), .015, .020, P['steel'], 10); m.tube(smooth([(0, .125, .05), (.05, .15, .05), (.09, .12, .0), (.095, .06, -.03)], 4), .009, P['black'], 7); m.decal((0, 0, .1062), .055, .04, 'hazard', (0, 0, 1))
@wear
def back2(m): m.box((0, -.01, .050), (.19, .17, .09), M('fabric', 0x5C6B4A), .022); m.box((0, .055, .056), (.20, .055, .098), M('fabric', 0x4C5A3C), .018); [m.box((x, .015, .104), (.018, .10, .008), P['black'], .003) for x in (-.05, .05)]; [m.box((x, -.005, .110), (.024, .020, .008), P['steel'], .003) for x in (-.05, .05)]; m.box((0, -.045, .100), (.10, .065, .02), M('fabric', 0x6E7D58), .008); m.box((0, -.045, .1115), (.034, .011, .002), P['red'], .0005); m.box((0, -.045, .1115), (.011, .034, .002), P['red'], .0005); m.cyl((-.10, .098, .05), .026, .20, M('fabric', 0x7E8D90), 12, (1, 0, 0))
@wear
def back3(m): [m.cyl((x, 0, .070), .092, .010, P['wood'], 20, (1, 0, 0), .003) for x in (-.060, .050)]; m.cyl((-.052, 0, .070), .066, .104, M('plastic', 0xC46A2A), 18, (1, 0, 0), .004); [m.lathe((-.050 + i * .0125, 0, .070), [(.066, 0), (.0695, .006), (.066, .012)], M('plastic', 0xC46A2A), 18, (1, 0, 0)) for i in range(8)]; m.cyl((-.075, 0, .070), .012, .15, P['steel'], 8, (1, 0, 0)); [m.box((x, 0, .025), (.012, .05, .07), P['iron'], .004) for x in (-.075, .070)]; m.tube(smooth([(.02, -.065, .080), (.03, -.13, .095), (.01, -.20, .085), (.03, -.24, .090)], 4), .0055, M('plastic', 0xC46A2A), 5)
@wear
def back4(m): m.box((0, -.02, .045), (.21, .14, .075), M('paint', 0x2F8A9A), .016); m.cyl((-.095, .052, .045), .038, .19, M('paint', 0x2F8A9A), 16, (1, 0, 0), .010); m.box((0, .050, .045), (.212, .008, .080), P['steel'], .002); m.tube([(-.04, .088, .045), (-.035, .112, .045), (.035, .112, .045), (.04, .088, .045)], .007, P['black'], 7); [m.box((x, .046, .087), (.022, .030, .008), P['steel'], .003) for x in (-.06, .06)]; m.box((0, -.025, .0835), (.09, .07, .002), P['white'], .001); m.box((.0, -.025, .0850), (.05, .04, .002), P['orange'], .001)
@wear
def back5(m): m.box((0, -.01, .045), (.17, .21, .08), M('paint', 0x4A5640), .012); m.box((0, .045, .088), (.13, .055, .008), P['black'], .003); m.box((-.03, .045, .0935), (.055, .030, .004), glow(0xFFB040, 4), .001); [m.cyl((x, -.02, .085), .012, .014, P['light'], 10, (0, 0, 1)) for x in (-.05, -.015, .02, .055)]; [m.box((0, -.055 - i * .014, .0865), (.11, .006, .004), P['black'], .001) for i in range(4)]; m.tube([(.065, .095, .045), (.075, .28, .035), (.085, .42, .025)], .004, P['steel'], 6); m.cyl((.065, .09, .045), .010, .025, P['black'], 8); m.box((-.05, .10, .045), (.03, .012, .03), P['red'], .003)
@wear
def back6(m): m.cyl((0, -.115, .065), .070, .025, P['charcoal'], 18); m.cyl((0, -.09, .065), .062, .165, glow(0x86FFC0, 1.6), 18, caps=''); m.cyl((0, .075, .065), .070, .030, P['charcoal'], 18); [m.box((math.sin(a) * .066, -.008, .065 + math.cos(a) * .066), (.010, .17, .008), P['steel'], .002, yaw=a) for a in (.8, 2.4, 3.9, 5.5)]; m.lathe((0, -.055, .065), [(1e-3, 0), (.030, .006), (.0632, .022), (.0632, .030), (1e-3, .030)], M('growth', 0x9A5A5E), 14, smooth=True); m.box((0, -.02, .1285), (.05, .032, .002), P['white'], .001)
@wear
def head9(m):      # a lampshade
    m.lathe((0, .075, -.01), [(.205, 0), (.120, .165)], M('fabric', 0xC9A86A), 26); m.lathe((0, .075, -.01), [(.202, .001), (.117, .164)], M('fabric', 0xE0CFA0), 26, mats=None); [m.lathe((0, y, -.01), [(r, -.005), (r + .005, 0), (r, .005)], P['brass'], 26) for y, r in ((.076, .204), (.239, .120))]; m.cyl((0, .245, -.01), .014, .03, P['brass'], 10); [m.tube([(0, .238, -.01), (math.sin(a) * .118, .238, math.cos(a) * .118 - .01)], .003, P['brass'], 5) for a in (0, 2.1, 4.2)]; [m.tube([(math.sin(a) * .204, .073, math.cos(a) * .204 - .01), (math.sin(a) * .206, .048, math.cos(a) * .206 - .01)], .004, P['clothred'], 4) for a in np.linspace(0, 2 * pi, 22, endpoint=False)]
@wear
def head10(m):     # a shower cap
    m.lathe((0, .045, -.014), [(.166, 0), (.176, .02), (.180, .06), (.160, .115), (.105, .150), (1e-3, .162)], M('plastic', 0xD48FA6), 24, smooth=True); r = np.random.default_rng(4)
    for i in range(24): a, b = i * pi / 12, (i + .5) * pi / 12; m.tube([(math.sin(a) * .168, .045, math.cos(a) * .168 - .014), (math.sin(b) * .186, .036, math.cos(b) * .186 - .014)], .007, M('plastic', 0xE4B4C4), 5)
    for _ in range(14): a, t = r.uniform(0, 2 * pi), r.uniform(.35, 1.1); n = np.array((math.sin(a) * math.sin(t), math.cos(t), math.cos(a) * math.sin(t))); m.disc(np.array((0, .055, -.014)) + n * (.178, .152, .178), n, .014, P['sheet'], 10)
@wear
def head11(m):     # a mask from the children's theatre, pushed up
    q = Mesh(); q.lathe((0, 0, 0), [(.098, 0), (.092, .022), (.066, .040), (1e-3, .048)], P['plasticwhite'], 24, (0, 0, 1), smooth=True); [q.disc((s * .036, .022, .0415), (s * .25, .1, 1), .017, P['black'], 14) for s in (-1, 1)]; q.tube(smooth([(-.045, -.028, .038), (-.02, -.050, .040), (.02, -.050, .040), (.045, -.028, .038)], 5), .006, P['red'], 6); [q.disc((s * .055, -.012, .037), (s * .45, 0, 1), .012, P['red'], 12) for s in (-1, 1)]; m.append(q, (0, .150, .100), rotx(-.95)); m.lathe((0, .080, -.012), [(.160, 0), (.163, .004), (.160, .008)], P['black'], 24)
@wear
def head12(m):     # a sleep mask on the forehead
    c = M('fabric', 0x4A4478); [m.lathe((s * .052, .098, .142 - .012), [(.050, 0), (.048, .012), (1e-3, .020)], c, 18, (s * .28, .42, 1), smooth=True) for s in (-1, 1)]; m.box((0, .102, .148), (.06, .040, .014), c, .006, rot=rotx(-.4)); m.lathe((0, .083, -.012), [(.159, 0), (.164, .004), (.164, .014), (.159, .018)], P['black'], 24); [m.tube([(s * .030, .096, .160), (s * .052, .088, .160), (s * .074, .096, .150)], .0032, P['sheet'], 5) for s in (-1, 1)]
@wear
def back7(m):      # a pillow, tied on
    for i, k in enumerate((1, .93, .72)): m.box((0, -.01, .045 + i * .014), (.34 * k, .24 * k, .06), P['sheet'], .028)
    m.box((0, -.01, .045), (.352, .05, .088), M('fabric', 0x6E88A0), .012); [m.tube([(s * .06, .10, .07), (s * .08, .13, .0)], .007, P['clothblue'], 6) for s in (-1, 1)]
@wear
def back8(m):      # a teddy bear that holds on
    c, l = M('fabric', 0x9A6E44), M('fabric', 0xC9A06C); S = lambda p, r, t=c, n=16: m.lathe((p[0], p[1] - r, p[2]), [(1e-3, 0), (r * .7, r * .29), (r, r), (r * .7, r * 1.71), (1e-3, r * 2)], t, n, smooth=True); S((0, -.05, .075), .070); S((0, .062, .085), .054); [S((s * .042, .108, .080), .020, c, 10) for s in (-1, 1)]; S((0, .052, .130), .022, l, 12); m.disc((0, .058, .1525), (0, .2, 1), .008, P['black'], 8); [m.disc((s * .020, .078, .1335), (s * .3, .3, 1), .006, P['black'], 8) for s in (-1, 1)]
    for s in (-1, 1): m.tube(smooth([(s * .05, .0, .09), (s * .10, .03, .06), (s * .11, .06, .01)], 3), .022, c, 8, True); m.tube(smooth([(s * .04, -.10, .09), (s * .09, -.13, .07), (s * .11, -.12, .02)], 3), .024, c, 8, True)
    m.box((0, .012, .118), (.055, .022, .012), P['red'], .005)
if __name__ == '__main__':
    kit.sheet(os.path.join(sys.argv[1], 'decals.json')); n = 0; os.makedirs(sys.argv[2], exist_ok=True)
    for k, f in T.items():
        m = Mesh(); f(m); d = m.D; save(os.path.join(sys.argv[2], k + '.obmesh'), m); n += m.tris()
        if d: save(os.path.join(sys.argv[2], k + '_d.obmesh'), d)
    print(len(T), 'things to wear', n, 'triangles')
