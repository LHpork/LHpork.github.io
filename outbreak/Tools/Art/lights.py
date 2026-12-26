"""The lamps of a level as Blender lights."""
import numpy as np, math
import scene
def place(level, circuits, near=None, reach=30, k=1.0):
    n = 0
    for l in level['lights']:
        if l['circuit'] not in circuits or l['power'] <= 0: continue
        p = np.array(l['position']); c = tuple(l['color']); w = l['power'] * k; t = l['kind']; n += 1
        if near is not None and np.linalg.norm(p - near) > reach: continue
        if t == 'Tube': o = scene.lamp('AREA', p - (0, .075, 0), w * 1.5, c, .14, (0, -1, 0), l['length']); o.rotation_euler = (0, 0, -l['yaw']); 
        elif t == 'Spot': d = np.array(l['direction']); scene.lamp('SPOT', p + d * .12, w * 7, c, .12, d, angle=105, blend=.8)
        elif t == 'Lamp': scene.lamp('POINT', p - (0, .12, 0), w * 2.6, c, .07)
        elif t == 'Emergency': scene.lamp('SPOT', p + np.array((math.sin(l['yaw']), 0, math.cos(l['yaw']))) * .13, w * 9, c, .06, np.array(l['direction']), angle=165, blend=.9)
        elif t == 'Beacon': scene.lamp('POINT', p, w * 2.2, c, .06)
        elif t == 'Bio': scene.lamp('POINT', p, w * 1.6, c, .25)
        elif t == 'Screen': d = np.array((math.sin(l['yaw']), 0, math.cos(l['yaw']))); scene.lamp('AREA', p + d * .05, w * 1.6, c, .5, d, .4)
    return n
