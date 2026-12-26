"""Brings meshes of the kit into Blender (as a module), to look at them and to work out the light."""
import os
import numpy as np
import bpy
from kit import SIZE
METAL = [0, 0, 0, 1, .3, .85, .85, 0, 0, 0, 0, 0, 0, 0, 0, .2]
def reset(samples=32, size=(960, 540), device_threads=0):
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; c = s.cycles; c.samples = samples; c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.max_bounces = 6; c.diffuse_bounces = 4; c.glossy_bounces = 2; c.transparent_max_bounces = 12; c.sample_clamp_indirect = 4; s.render.resolution_x, s.render.resolution_y = size; s.render.film_transparent = False; s.view_settings.view_transform = 'AgX'; s.render.threads_mode = 'FIXED' if device_threads else 'AUTO'
    if device_threads: s.render.threads = device_threads
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1); return s
def crops(tex):
    """The sheet cut into its layers, as Blender images."""
    from PIL import Image
    out = []; d = os.path.join(tex, 'layers'); os.makedirs(d, exist_ok=True)
    for k in ('albedo', 'surface'):
        im = None
        for i in range(16):
            p = os.path.join(d, f'{k}{i}.jpg')
            if not os.path.exists(p): im = im or Image.open(os.path.join(tex, f'env_{k}.jpg')); y, x = divmod(i, 4); im.crop((x * 1024, y * 1024, x * 1024 + 1024, y * 1024 + 1024)).save(p, quality=92)
            out.append(p)
    return out[:16], out[16:]
def material(tex, i, light=1.0):
    A, B = crops(tex); m = bpy.data.materials.new(f'layer{i}'); m.use_nodes = True; t = m.node_tree; N, L = t.nodes, t.links; b = N['Principled BSDF']; a = N.new('ShaderNodeTexImage'); a.image = bpy.data.images.load(A[i], check_existing=True); q = N.new('ShaderNodeTexImage'); q.image = bpy.data.images.load(B[i], check_existing=True); q.image.colorspace_settings.name = 'Non-Color'; c = N.new('ShaderNodeVertexColor'); c.layer_name = 'tint'; mx = N.new('ShaderNodeMix'); mx.data_type = 'RGBA'; mx.blend_type = 'MULTIPLY'; mx.inputs[0].default_value = 1; L.new(a.outputs[0], mx.inputs[6]); L.new(c.outputs[0], mx.inputs[7]); g = N.new('ShaderNodeVectorMath'); g.operation = 'SCALE'; g.inputs[3].default_value = 2.0; L.new(mx.outputs[2], g.inputs[0]); L.new(g.outputs[0], b.inputs['Base Color'])
    sp = N.new('ShaderNodeSeparateColor'); L.new(q.outputs[0], sp.inputs[0]); L.new(sp.outputs[2], b.inputs['Roughness']); cb = N.new('ShaderNodeCombineColor'); L.new(sp.outputs[0], cb.inputs[0]); L.new(sp.outputs[1], cb.inputs[1]); cb.inputs[2].default_value = 1; n = N.new('ShaderNodeNormalMap'); n.inputs[0].default_value = 1; L.new(cb.outputs[0], n.inputs[1]); L.new(n.outputs[0], b.inputs['Normal']); b.inputs['Metallic'].default_value = METAL[i]; e = N.new('ShaderNodeAttribute'); e.attribute_name = 'shine'; ml = N.new('ShaderNodeMath'); ml.operation = 'MULTIPLY'; ml.inputs[1].default_value = light; L.new(e.outputs[2], ml.inputs[0]); L.new(c.outputs[0], b.inputs['Emission Color']); L.new(ml.outputs[0], b.inputs['Emission Strength']); return m
def decal_material(tex, light=1.0): m = bpy.data.materials.new('decals'); m.use_nodes = True; t = m.node_tree; N, L = t.nodes, t.links; b = N['Principled BSDF']; a = N.new('ShaderNodeTexImage'); a.image = bpy.data.images.load(os.path.join(tex, 'decals.png'), check_existing=True); L.new(a.outputs[0], b.inputs['Base Color']); L.new(a.outputs[1], b.inputs['Alpha']); e = N.new('ShaderNodeAttribute'); e.attribute_name = 'shine'; ml = N.new('ShaderNodeMath'); ml.operation = 'MULTIPLY'; ml.inputs[1].default_value = light; L.new(e.outputs[2], ml.inputs[0]); L.new(a.outputs[0], b.inputs['Emission Color']); L.new(ml.outputs[0], b.inputs['Emission Strength']); b.inputs['Roughness'].default_value = .5; return m
def flip(p): return np.stack([p[:, 0], p[:, 2], p[:, 1]], 1)
def add(name, mesh, mats, decal=None, circuits=(1, 2, 3), at=(0, 0, 0)):
    m = mesh.bake()
    if m.n:
        me = bpy.data.meshes.new(name); idx = m.idx[0][:, ::-1]; fill(me, flip(m.pos[0]) + np.array([at[0], at[2], at[1]]), idx, flip(m.nrm[0]), m.uv[0][:, :2], m.col[0], shine(m.glow[0], circuits)); used = m.uv[0][idx[:, 0], 2].astype(int); slots = sorted(set(used)); [me.materials.append(mats[i]) for i in slots]; me.polygons.foreach_set('material_index', np.array([slots.index(i) for i in range(16) if i in slots] and np.searchsorted(slots, used), np.int32)); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if mesh.D is not None and decal is not None: d = mesh.D.bake(); me = bpy.data.meshes.new(name + '_d'); fill(me, flip(d.pos[0]) + np.array([at[0], at[2], at[1]]), d.idx[0][:, ::-1], flip(d.nrm[0]), d.uv[0][:, :2], d.col[0], shine(d.glow[0], circuits)); me.materials.append(decal); o = bpy.data.objects.new(name + '_d', me); bpy.context.scene.collection.objects.link(o)
def shine(g, circuits): k = np.floor(g / 16).astype(int); return np.where(np.isin(k, circuits), g - k * 16, 0)
def fill(me, pos, idx, nrm, uv, col, glow):
    me.vertices.add(len(pos)); me.vertices.foreach_set('co', pos.astype(np.float32).ravel()); me.loops.add(idx.size); me.loops.foreach_set('vertex_index', idx.astype(np.int32).ravel()); me.polygons.add(len(idx)); me.polygons.foreach_set('loop_start', np.arange(0, idx.size, 3, dtype=np.int32)); me.update(); l = me.uv_layers.new(name='uv'); l.data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel()); c = me.color_attributes.new('tint', 'FLOAT_COLOR', 'POINT'); c.data.foreach_set('color', np.concatenate([col, np.ones((len(col), 1))], 1).astype(np.float32).ravel()); a = me.attributes.new('shine', 'FLOAT', 'POINT'); a.data.foreach_set('value', glow.astype(np.float32)); me.normals_split_custom_set_from_vertices(nrm.astype(np.float32)); me.validate(clean_customdata=False)
def camera(at, look, fov=60, near=.02):
    import mathutils
    c = bpy.data.cameras.new('c'); c.angle = np.radians(fov); c.clip_start = near; o = bpy.data.objects.new('c', c); a, b = (mathutils.Vector((v[0], v[2], v[1])) for v in (at, look)); o.location = a; o.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o); bpy.context.scene.camera = o; return o
def lamp(kind, at, power, col=(1, 1, 1), size=.5, to=None, sizey=None, angle=60, blend=.5):
    import mathutils
    l = bpy.data.lights.new('l', kind); l.energy = power; l.color = col
    if kind == 'AREA': l.size = size; l.shape = 'RECTANGLE' if sizey else 'SQUARE'; l.size_y = sizey or size
    elif kind == 'SPOT': l.spot_size = np.radians(angle); l.spot_blend = blend; l.shadow_soft_size = size
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('l', l); o.location = (at[0], at[2], at[1])
    if to is not None: o.rotation_euler = mathutils.Vector((to[0], to[2], to[1])).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o); return o
def shoot(path): bpy.context.scene.render.filepath = path; bpy.ops.render.render(write_still=True)
