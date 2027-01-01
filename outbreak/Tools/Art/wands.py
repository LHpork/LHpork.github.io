"""The eight wands, one for each rank of a mage, modelled in Blender (bpy): curves with a cut profile, screws, booleans, shrink-wrapped runes.

  wands.py <texture dir> <out dir> [picture.png]
A wand sits in the hand at its origin: the handle goes down to y = -0.10, the tip is at y = 0.341 (see Cast.Wand). What shines on circuit OWN is as bright,
and has the colour, that the game says at that moment: the runes, the crystal, the cracks."""
import math, os, sys
import numpy as np
import bpy
from mathutils import Vector
from kit import *
import kit
from things import own, wrapped
pi, TIP = math.pi, .341

def clear(): bpy.ops.wm.read_factory_settings(use_empty=True)
def obj(data, name='o'): o = bpy.data.objects.new(name, data); bpy.context.scene.collection.objects.link(o); return o
def mod(o, kind, **kw):
    m = o.modifiers.new(kind, kind)
    for k, v in kw.items(): setattr(m, k, v)
    return o
def spline(c, pts, radii=None, tilt=None, kind='NURBS', closed=False):
    s = c.splines.new(kind); s.points.add(len(pts) - 1); s.use_cyclic_u = closed
    for i, (p, q) in enumerate(zip(s.points, pts)): p.co = (*q, 1); p.radius = 1 if radii is None else radii[i]; p.tilt = 0 if tilt is None else tilt[i]
    if kind == 'NURBS': s.order_u = 4; s.use_endpoint_u = True
    return s
def profile(n, lobes=0, deep=0.0, r=1.0):
    """The cut of a shaft: a circle, or one with grooves."""
    c = bpy.data.curves.new('cut', 'CURVE'); c.dimensions = '2D'; spline(c, [(math.cos(a) * k, math.sin(a) * k, 0) for a in np.linspace(0, 2 * pi, n, endpoint=False) for k in (r * (1 - deep * (.5 + .5 * math.cos(a * lobes)) if lobes else 1),)], kind='POLY', closed=True); return obj(c, 'cut')
def rod(pts, radii, cut=None, tilt=None, thick=1.0, res=5, fine=0, caps=True):
    """A rod along a line, with a radius and a turn at every point."""
    c = bpy.data.curves.new('rod', 'CURVE'); c.dimensions = '3D'; c.resolution_u = res; c.use_fill_caps = caps; spline(c, pts, radii, tilt)
    if cut is not None: c.bevel_mode = 'OBJECT'; c.bevel_object = cut
    else: c.bevel_depth = thick; c.bevel_resolution = fine
    return obj(c, 'rod')
def lathe(prof, seg=14):
    """Turned on a lathe: (radius, height) points, a screw modifier does the rest."""
    me = bpy.data.meshes.new('turned'); me.from_pydata([(r, 0, y) for r, y in prof], [(i, i + 1) for i in range(len(prof) - 1)], []); o = obj(me, 'turned'); mod(o, 'SCREW', angle=2 * pi, steps=seg, render_steps=seg, axis='Z', use_merge_vertices=True, merge_threshold=1e-5, use_normal_calculate=True); o.rotation_euler = (-pi / 2, 0, 0); return o
def gem(at, size, sides=6, long=2.2, turn=0.0, lean=None):
    """A crystal: a prism with two points, its edges cut off."""
    v = [(0, -long * .42, 0)] + [(math.cos(a) * k, y, math.sin(a) * k) for y, k in ((-long * .12, 1), (long * .22, .86)) for a in np.linspace(0, 2 * pi, sides, endpoint=False) + turn] + [(0, long * .58, 0)]; n = sides; f = [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)] + [(1 + i, 1 + n + i, 1 + n + (i + 1) % n, 1 + (i + 1) % n) for i in range(n)] + [(1 + n + i, 1 + 2 * n, 1 + n + (i + 1) % n) for i in range(n)]
    me = bpy.data.meshes.new('gem'); me.from_pydata([tuple(np.array(p) * size) for p in v], [], f); o = obj(me, 'gem'); o.location = at; mod(o, 'BEVEL', width=size * .07, segments=1, limit_method='ANGLE'); o['flat'] = True
    if lean is not None: o.rotation_mode = 'QUATERNION'; o.rotation_quaternion = Vector((0, 1, 0)).rotation_difference(Vector(lean))
    return o

def take(m, o, mat, tint=None):
    """What Blender has made of an object, with all its modifiers, goes into the mesh of the game."""
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); M4 = np.array(o.matrix_world); P3 = np.array([v.co for v in me.vertices]) @ M4[:3, :3].T + M4[:3, 3]; flat = bool(o.get('flat')); N3 = np.linalg.inv(M4[:3, :3]); pos, nrm, tri, seen = [], [], [], {}
    smoothed = np.array([v.normal for v in me.vertices]) @ N3
    for t in me.loop_triangles:
        row = []
        for v in t.vertices:
            n = np.array(t.normal) @ N3 if flat else smoothed[v]; n = n / (np.linalg.norm(n) + 1e-12); key = (v, *np.round(n, 2)) if flat else v
            if key not in seen: seen[key] = len(pos); pos.append(P3[v]); nrm.append(n)
            row.append(seen[key])
        if len(set(row)) == 3: tri.append(row)
    e.to_mesh_clear(); pos, nrm, tri = np.array(pos), np.array(nrm), np.array(tri); c = pos[tri].mean(1)                # normals that look inwards are turned round
    if not flat and len(tri):
        a, b, d = pos[tri[:, 0]], pos[tri[:, 1]], pos[tri[:, 2]]; f = np.cross(b - a, d - a); axis = c.copy(); k = np.sign((f * nrm[tri].mean(1)).sum(1)).sum(); tri = tri[:, ::-1] if k < 0 else tri
    if len(tri): m.soup(pos, nrm, tri, mat, None if tint is None else tint(pos, nrm), 1.0)

def bend(y, k=1.0): return (.0035 * k * math.sin(y * 16 + .6), y, .003 * k * math.sin(y * 21 + 2))
GLYPHS = [[(-1, -1, -1, 1), (-1, 1, 1, .3), (1, .3, -1, -.1)], [(0, -1, 0, 1), (0, .9, .9, .2), (0, .9, -.9, .2)], [(-.8, -1, .8, 1), (.8, -1, -.8, 1)], [(-.7, -1, -.7, 1), (.7, -1, .7, 1), (-.7, .6, .7, -.4)], [(0, -1, 0, 1), (-.8, -.2, .8, .5)], [(-.7, -1, 0, 1), (0, 1, .7, -1), (-.4, -.1, .4, -.1)], [(.6, 1, -.6, .2), (-.6, .2, .6, -.3), (.6, -.3, -.6, -1)], [(-.6, -1, -.6, 1), (-.6, 1, .7, .5), (.7, .5, -.6, 0), (-.6, 0, .7, -1)]]
def runes(m, shaft, y0, y1, n, size, glow, r, sides=2, turn=0.0, line=.0011):
    """Strokes that lie on the wood: each is pulled onto the surface of the shaft by a shrink-wrap."""
    c = bpy.data.curves.new('runes', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = line; c.bevel_resolution = 0; c.resolution_u = 1
    for s in range(sides):
        a = s * 2 * pi / sides + turn; x, z = np.array((math.cos(a + pi / 2), 0, math.sin(a + pi / 2))), np.array((math.cos(a), 0, math.sin(a)))
        for i in range(n):
            y = y0 + (y1 - y0) * (i + .5) / n
            for g in GLYPHS[(i * 3 + s * 5 + n) % 8]: p, q = (np.array(bend(y + size * g[k + 1])) + x * (size * .62 * g[k]) + z * r for k in (0, 2)); spline(c, [tuple(p + (q - p) * t) for t in (0, .5, 1)], kind='POLY')
    o = obj(c, 'runes'); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); o = obj(me, 'runes'); mod(o, 'SHRINKWRAP', target=shaft, wrap_method='NEAREST_SURFACEPOINT', offset=line * .55, wrap_mode='ABOVE_SURFACE'); take(m, o, own(0xFFFFFF, glow))
def spiral(y0, y1, r0, r1, turns, start=0.0, n=26, k=1.0): return [(bend(y, k)[0] + math.cos(a) * r, y, bend(y, k)[2] + math.sin(a) * r) for t in np.linspace(0, 1, n) for y, a, r in ((y0 + (y1 - y0) * t, start + turns * 2 * pi * t, r0 + (r1 - r0) * t),)]
def shaft(m, mat, y0=-.02, y1=.33, thick=(.0095, .0078, .0060, .0038), cut=None, twist=0.0, k=1.0, rough=0.0, n=14, keep=False):
    ys = np.linspace(y0, y1, n); rad = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(thick)), thick); o = rod([bend(y, k) for y in ys], rad, cut or profile(10), list(np.linspace(0, twist * 2 * pi, n)), res=3)
    if rough: o = solid(o); t = bpy.data.textures.new('grain', 'CLOUDS'); t.noise_scale = .018; t.noise_depth = 2; mod(o, 'DISPLACE', texture=t, strength=rough, mid_level=.5, texture_coords='GLOBAL')
    if not keep: take(m, o, mat)
    return o
def solid(o): me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); q = obj(me, 'solid'); bpy.data.objects.remove(o); return q
def ring(m, y, r, h, mat, k=1.0, seg=14): o = lathe([(r * .8, 0), (r, h * .18), (r * 1.06, h * .5), (r, h * .82), (r * .8, h)], seg); b = bend(y + h / 2, k); o.location = (b[0], y, b[2]); take(m, o, mat)
def handle(m, mat, prof, seg=16): take(m, lathe(prof, seg), mat)

WOOD = dict(ash=Mat('wood', 0x8D7153), walnut=Mat('wood', 0x4A3325), ebony=Mat('wood', 0x1E1A1C), bone=Mat('plaster', 0xD8CBB0), night=Mat('wood', 0x14111F)); METAL = dict(copper=P['copper'], brass=P['brass'], silver=Mat('steel', 0xD4DCE6), gold=Mat('steel', 0xE2B04A), verd=Mat('steel', 0x4F8A74), dark=Mat('steel', 0x3A3E4A), star=Mat('steel', 0xE9F0FF))

def wand1(m):
    """Novice. Ash, carved by hand, a cord round it, one mark that glows a little."""
    o = shaft(m, WOOD['ash'], rough=.0026, k=1.5, thick=(.0098, .0080, .0062, .0034)); take(m, rod([bend(y, 1.5) for y in np.linspace(-.10, .0, 7)], [.0096, .0118, .0108, .0100, .0108, .0106, .0094], profile(12)), WOOD['ash'].of(.72)); take(m, rod(spiral(-.072, -.018, .0112, .0112, 7, n=60, k=1.5), [1] * 60, thick=.0016, res=2), P['clothred']); runes(m, o, .035, .075, 1, .010, 5, .009, 1); take(m, gem((*bend(.336, 1.5)[:1], .333, bend(.336, 1.5)[2]), .0034, 5), own(0xFFFFFF, 6))
def wand2(m):
    """Apprentice. Walnut with a copper thread that runs up to the tip."""
    o = shaft(m, WOOD['walnut'], rough=.0016, thick=(.0104, .0084, .0064, .0036)); handle(m, WOOD['walnut'].of(.8), [(.001, -.104), (.0095, -.100), (.0128, -.088), (.0104, -.070), (.0112, -.045), (.0104, -.022), (.0118, -.006), (.0102, .004)]); ring(m, -.108, .0105, .012, METAL['copper']); ring(m, -.004, .0128, .010, METAL['copper']); ring(m, .115, .0094, .006, METAL['copper']); take(m, rod(spiral(.006, .325, .0110, .0044, 5.5, n=46), np.linspace(1, .55, 46), thick=.0015, res=2, fine=1), METAL['copper']); runes(m, o, .030, .105, 2, .0095, 7, .009, 1, .5); take(m, gem((bend(.337)[0], .333, bend(.337)[2]), .0042, 6), own(0xFFFFFF, 7))
def wand3(m):
    """Adept. Dark wood in the grip of green bronze vines, runes on two sides."""
    o = shaft(m, WOOD['walnut'].of(.7), cut=profile(15, 5, .16), twist=1.2, thick=(.0116, .0092, .0070, .0040)); handle(m, METAL['verd'], [(.001, -.112), (.0060, -.108), (.0118, -.098), (.0120, -.090), (.0090, -.084), (.0108, -.060), (.0116, -.036), (.0100, -.012), (.0140, -.004), (.0140, .003), (.0104, .009)])
    for k in range(2): take(m, rod(spiral(.004, .225 + k * .07, .0140, .0062, 2.2 + k * .6, k * pi, n=30), np.linspace(1, .4, 30), thick=.0021, res=2, fine=1), METAL['verd'])
    for i in range(6): a = i * 2.4; y = .05 + i * .034; r = .0125 - i * .0008; b = bend(y); take(m, rod([(b[0] + math.cos(a) * r, y, b[2] + math.sin(a) * r), (b[0] + math.cos(a + .3) * r * 1.6, y + .008, b[2] + math.sin(a + .3) * r * 1.6), (b[0] + math.cos(a + .5) * r * 1.5, y + .018, b[2] + math.sin(a + .5) * r * 1.5)], [1, 1.5, .1], thick=.0022, res=3), METAL['verd'])
    runes(m, o, .020, .170, 3, .0098, 8, .0105, 2, .9); take(m, gem((bend(.333)[0], .329, bend(.333)[2]), .0052, 6), own(0xFFFFFF, 8)); take(m, gem((0, -.114, 0), .0060, 6, 1.6), own(0xFFFFFF, 5))
def wand4(m):
    """Expert. Ebony between silver rings, runes all round, a cage for the crystal."""
    o = shaft(m, WOOD['ebony'], cut=profile(16, 8, .10), twist=.6, thick=(.0118, .0096, .0078, .0060), y1=.302); handle(m, WOOD['ebony'], [(.001, -.112), (.0092, -.106), (.0124, -.090), (.0100, -.074), (.0122, -.050), (.0106, -.026), (.0126, -.008), (.0110, .004)]); [ring(m, y, r, .008, METAL['silver'], seg=16) for y, r in ((-.076, .0120), (-.004, .0146), (.098, .0112), (.196, .0098), (.292, .0090))]
    for k in range(3): a = k * 2 * pi / 3; take(m, rod([(math.cos(a) * r, y, math.sin(a) * r) for y, r in ((.290, .0066), (.303, .0135), (.318, .0140), (.332, .0080), (.341, .0018))], [1, 1.1, 1, .8, .4], thick=.0017, res=3, fine=1), METAL['silver'])
    runes(m, o, .012, .094, 2, .0100, 9, .011, 3); runes(m, o, .108, .192, 2, .0090, 9, .0096, 3, .5); take(m, gem((0, .314, 0), .0070, 6, 2.1), own(0xFFFFFF, 10)); take(m, gem((0, -.116, 0), .0076, 6, 1.5), own(0xFFFFFF, 6)); take(m, rod(spiral(-.072, -.010, .0118, .0118, 4, n=40, k=0), [1] * 40, thick=.0011, res=2), METAL['silver'])
def wand5(m):
    """Master. Two strands that grow round a shaft of bone, and an amethyst in their fork."""
    o = shaft(m, WOOD['bone'], rough=.0012, thick=(.0104, .0086, .0070, .0052), y1=.285); handle(m, METAL['dark'], [(.001, -.120), (.0070, -.115), (.0132, -.102), (.0136, -.094), (.0098, -.084), (.0122, -.058), (.0116, -.030), (.0100, -.014), (.0156, -.004), (.0156, .005), (.0110, .012)], 18)
    for k in range(2): take(m, rod(spiral(.000, .262, .0150, .0090, 3.0, k * pi, n=36) + [(math.cos(k * pi + .4) * .0200, .292, math.sin(k * pi + .4) * .0200), (math.cos(k * pi + .8) * .0190, .318, math.sin(k * pi + .8) * .0190), (math.cos(k * pi + 1.1) * .0070, .338, math.sin(k * pi + 1.1) * .0070)], [*np.linspace(1.2, .8, 36), 1.1, .8, .25], thick=.0028, res=2, fine=1), METAL['dark'])
    for k in range(4): a = k * pi / 2; take(m, gem((math.cos(a) * .0150, .002, math.sin(a) * .0150), .0034, 5, 2), own(0xFFFFFF, 7))
    runes(m, o, .018, .250, 5, .0095, 10, .010, 2, .3); take(m, gem((0, .306, 0), .0092, 6, 2.4), own(0xFFFFFF, 11)); take(m, gem((.0076, .292, .004), .0042, 5, 2.4, lean=(.5, 1, .3)), own(0xFFFFFF, 9)); take(m, gem((-.0070, .294, -.003), .0038, 5, 2.4, lean=(-.5, 1, -.2)), own(0xFFFFFF, 9)); take(m, gem((0, -.124, 0), .0088, 7, 1.5), own(0xFFFFFF, 7))
def halo(m, y, r, mat, thick=.0014, n=40, gap=0.0, lean=0.0): a = np.linspace(gap, 2 * pi - gap, n); take(m, rod([(math.cos(t) * r, y + math.sin(t) * lean, math.sin(t) * r) for t in a], [1] * n, thick=thick, res=1, fine=1), mat)
def wand6(m):
    """Grandmaster. Star silver, cut through, so that one sees what burns inside; rings that hold nothing."""
    o = shaft(m, METAL['star'], cut=profile(18, 6, .22), twist=1.6, thick=(.0122, .0102, .0084, .0060), y1=.290, k=0, keep=True); o = solid(o)
    for i in range(5): y = .034 + i * .050; cu = bpy.data.meshes.new('slot'); w, h, d = .0042, .017, .05; cu.from_pydata([(x * w, y_ * h, z * d) for x in (-1, 1) for y_ in (-1, 1) for z in (-1, 1)], [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); c = obj(cu, 'slot'); c.location = (0, y, 0); c.rotation_euler = (0, i * .9, 0); mod(o, 'BOOLEAN', object=c, operation='DIFFERENCE', solver='EXACT')
    o['flat'] = True; take(m, o, METAL['star']); take(m, rod([(0, y, 0) for y in np.linspace(.0, .292, 6)], [1] * 6, thick=.0036, res=1, fine=1), own(0xFFFFFF, 11)); handle(m, METAL['dark'], [(.001, -.122), (.0080, -.117), (.0124, -.104), (.0098, -.090), (.0126, -.062), (.0110, -.034), (.0130, -.012), (.0166, -.005), (.0166, .004), (.0118, .010)], 18); [halo(m, y, r, METAL['star'], lean=l) for y, r, l in ((-.000, .0215, .004), (.286, .0180, .003), (.300, .0235, -.005))]
    for k in range(3): a = k * 2 * pi / 3; take(m, rod([(math.cos(a) * r, y, math.sin(a) * r) for y, r in ((.276, .0070), (.292, .0170), (.316, .0150), (.341, .0015))], [1.1, 1, .8, .3], thick=.0018, res=3, fine=1), METAL['star'])
    take(m, gem((0, .312, 0), .0086, 8, 2.5), own(0xFFFFFF, 12)); take(m, gem((0, -.126, 0), .0090, 8, 1.7), own(0xFFFFFF, 8)); take(m, rod(spiral(-.086, -.014, .0124, .0124, 5, n=50, k=0), [1] * 50, thick=.0012, res=2), METAL['star'])
def blade(m, a, y, r, w, h, mat, out=.35):  # a feather of metal that stands off the shaft
    c, s = math.cos(a), math.sin(a); take(m, rod([(c * r, y, s * r), (c * (r + w * .6), y + h * .35, s * (r + w * .6)), (c * (r + w), y + h * .7, s * (r + w)), (c * (r + w * out), y + h, s * (r + w * out))], [.8, 1.5, 1.1, .1], profile(6, r=.0028), res=3), mat)
def wand7(m):
    """Demigod. Gold, with wings about the crystal and a small sun in the handle."""
    o = shaft(m, METAL['gold'], cut=profile(18, 9, .12), twist=.9, thick=(.0120, .0098, .0082, .0068), y1=.280, k=0); handle(m, Mat('plaster', 0xE8E0CE), [(.001, -.116), (.0090, -.110), (.0126, -.094), (.0104, -.076), (.0128, -.050), (.0112, -.024), (.0122, -.010), (.0108, .004)], 18); [ring(m, y, r, .010, METAL['gold'], 0, 18) for y, r in ((-.082, .0128), (-.008, .0168), (.120, .0116), (.262, .0106))]
    for k in range(6): a = k * pi / 3; blade(m, a, .258, .0080, .0150, .070, METAL['gold'], .05); blade(m, a + pi / 6, -.006, .0120, .0110, .040, METAL['gold'], .6)
    for k in range(8): a = k * pi / 4; take(m, gem((math.cos(a) * .0125, -.123, math.sin(a) * .0125), .0022, 4, 3.2, lean=(math.cos(a), .15, math.sin(a))), METAL['gold'])
    runes(m, o, .012, .116, 3, .0105, 12, .011, 3); runes(m, o, .134, .256, 3, .0098, 12, .010, 3, .5); halo(m, .300, .0262, METAL['gold'], .0013, lean=.002); halo(m, .300, .0285, own(0xFFFFFF, 9), .0007, lean=.002); take(m, gem((0, .304, 0), .0098, 8, 2.9), own(0xFFFFFF, 13)); take(m, gem((0, -.123, 0), .0098, 10, 1.3), own(0xFFFFFF, 11))
def wand8(m):
    """God. A wand that has been broken and did not mind: the pieces keep their distance, and what is between them shines."""
    o = solid(shaft(m, WOOD['night'], cut=profile(16, 4, .10), twist=.5, thick=(.0132, .0112, .0094, .0074), y1=.276, k=0, keep=True)); r = np.random.RandomState(8)
    for i in range(7): y = .022 + i * .037; cu = bpy.data.meshes.new('gap'); w, h = .05, .0026 + .0006 * (i % 3); cu.from_pydata([(x * w, y_ * h, z * w) for x in (-1, 1) for y_ in (-1, 1) for z in (-1, 1)], [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); c = obj(cu, 'gap'); c.location = (0, y, 0); c.rotation_euler = (r.uniform(-.7, .7), 0, r.uniform(-.7, .7)); mod(o, 'BOOLEAN', object=c, operation='DIFFERENCE', solver='EXACT')
    o['flat'] = True; take(m, o, WOOD['night']); take(m, rod([(0, y, 0) for y in np.linspace(.0, .300, 6)], [1.2, 1.2, 1.1, 1, .8, .5], thick=.0052, res=1, fine=1), own(0xFFFFFF, 14)); handle(m, WOOD['night'], [(.001, -.116), (.0096, -.108), (.0134, -.092), (.0108, -.074), (.0134, -.048), (.0118, -.022), (.0136, -.008), (.0124, .004)], 18); [ring(m, y, q, .009, METAL['gold'], 0, 18) for y, q in ((-.080, .0136), (-.006, .0178))]; take(m, rod(spiral(-.070, -.010, .0130, .0130, 3, n=36, k=0), [1] * 36, thick=.0013, res=2), own(0xFFFFFF, 10))
    for i in range(11): a = i * 2.4; y = .262 + (i % 5) * .015; q = .0165 + .0045 * ((i * 3) % 4); take(m, gem((math.cos(a) * q, y, math.sin(a) * q), .0030 + .0011 * (i % 3), 5, 2.8, i, (math.cos(a) * .35, 1, math.sin(a) * .35)), WOOD['night'] if i % 3 else METAL['gold'])
    halo(m, .292, .0330, METAL['gold'], .0013, gap=.35, lean=.006); halo(m, .304, .0390, own(0xFFFFFF, 10), .0008, lean=-.008); halo(m, .004, .0270, METAL['gold'], .0012, gap=.5, lean=.005); take(m, gem((0, .307, 0), .0112, 6, 3.0), own(0xFFFFFF, 15)); take(m, gem((0, -.126, 0), .0104, 6, 2.0), own(0xFFFFFF, 13))
def loop(m):
    """What the wand hangs in: a strap over the belt, a ring, and a short sleeve of leather with a seam."""
    hide = Mat('fabric', 0x3A2A20); take(m, rod([(0, y, 0) for y in np.linspace(.012, .150, 7)], [.0172, .0165, .0158, .0150, .0143, .0136, .0118], profile(14)), hide)
    for y, r in ((.014, .0186), (.147, .0134)): halo(m, y, r, METAL['brass'], .0019, n=24)
    for i in range(9): take(m, gem((0, .028 + i * .0135, .0166 - i * .0004), .0011, 4, 2.0, lean=(.5, 1, 0)), Mat('fabric', 0xB79A6A))
    take(m, rod([(0, .020, -.016), (0, -.010, -.030), (0, -.045, -.034), (0, -.060, -.022)], [1, 1.1, 1, .8], profile(8), thick=.0042, res=3), hide); halo(m, .020, .0200, METAL['dark'], .0013, n=20)
WANDS = [wand1, wand2, wand3, wand4, wand5, wand6, wand7, wand8]

def make(k): clear(); m = kit.Mesh(); WANDS[k](m); return m
if __name__ == '__main__':
    tex, out = sys.argv[1:3]; kit.sheet(os.path.join(tex, 'decals.json')); os.makedirs(out, exist_ok=True); made = [make(k) for k in range(8)]
    for k, m in enumerate(made): n, t = kit.save(os.path.join(out, f'Wand{k + 1}.obmesh'), m); print(f'Wand{k + 1}', n, 'points', t, 'triangles', flush=True)
    clear(); l = kit.Mesh(); loop(l); print('WandLoop', *kit.save(os.path.join(out, 'WandLoop.obmesh'), l), flush=True)
    if len(sys.argv) > 3:
        import scene
        s = scene.reset(24, (1600, 900), 4); mats = [scene.material(tex, i) for i in range(16)]
        for k, m in enumerate(made): q = kit.Mesh(); q.append(m, (k * .115, 0, 0), kit.roty(.4) @ kit.rotz(-.10)); scene.add(f'w{k}', q, mats)
        q = kit.Mesh(); q.append(l, (.8, .02, .05), kit.roty(.9)); scene.add('loop', q, mats)
        scene.lamp('AREA', (.1, 1.0, 1.0), 9, (1, .96, .9), .6, (.2, -.9, -1)); scene.lamp('AREA', (1.1, .5, .5), 5, (.6, .75, 1), .4, (-.7, -.4, -.6)); s.world.node_tree.nodes['Background'].inputs[0].default_value = (.03, .035, .045, 1); scene.camera((.40, .13, .86), (.40, .11, 0), 62); scene.shoot(sys.argv[3])
