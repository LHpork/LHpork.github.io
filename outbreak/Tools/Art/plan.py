"""Draws floor plans of an exported level, to check a layout by eye. Usage: plan.py level.json out.png"""
import json, math, sys
from PIL import Image, ImageDraw, ImageFont
L = json.load(open(sys.argv[1])); S = 13
floors = [("TUNNELS / POOL", -9.5, -1.0, -3.4), ("MAIN FLOOR", -1.0, 3.5, 0.7), ("UPPER", 3.3, 9.5, 4.6)]
x0, z0 = L['bounds'][0][0], L['bounds'][0][2]; x1, z1 = L['bounds'][1][0], L['bounds'][1][2]
W, H = int((x1 - x0) * S), int((z1 - z0) * S)
img = Image.new('RGB', (W * len(floors), H), '#0c1012'); f = ImageFont.load_default(11)
zone = {'Security': '#25323c', 'Labs': '#2b3a3a', 'Containment': '#3a2a2a', 'Tunnels': '#33302a', 'Reactor': '#1f3634', 'Extraction': '#3a3222', 'Lobby': '#25323c', 'Training': '#25323c'}
def P(x, z, k): return (k * W + (x - x0) * S, H - (z - z0) * S)
def poly(s):
    q = s['rot']; hx, hy, hz = s['half']; c = s['center']
    def r(v):
        x, y, z, w = q; tx, ty, tz = 2 * (y * v[2] - z * v[1]), 2 * (z * v[0] - x * v[2]), 2 * (x * v[1] - y * v[0])
        return (v[0] + w * tx + y * tz - z * ty, v[1] + w * ty + z * tx - x * tz, v[2] + w * tz + x * ty - y * tx)
    return [(c[0] + a[0], c[2] + a[2]) for a in (r((i * hx, 0, j * hz)) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1)))]
for k, (name, lo, hi, cut) in enumerate(floors):
    d = ImageDraw.Draw(img)
    for r in L['rooms']:
        if r['min'][1] >= hi or r['max'][1] <= lo: continue
        if not (r['min'][1] <= cut <= r['max'][1]): continue
        d.rectangle([P(r['min'][0], r['max'][2], k), P(r['max'][0], r['min'][2], k)], fill=zone[r['zone']], outline='#56707a')
    for s in L['solids']:
        y0, y1 = s['center'][1] - s['half'][1], s['center'][1] + s['half'][1]
        if s['role'] in ('floor', 'ceiling', 'wall'): continue
        if y0 > cut + 0.4 or y1 < cut - 0.9: continue
        col = {'prop': '#8a8f86', 'device': '#e0a030', 'ladder': '#40e0ff', 'pipe': '#5f7f8f', 'ramp': '#6a6a8a', 'catwalk': '#4a5a6a', 'rail': '#7a8a5a', 'ledge': '#4a4a42', 'raft': '#a07030', 'hideaway': '#b060c0'}.get(s['role'], '#777777')
        d.polygon([P(x, z, k) for x, z in poly(s)], fill=col)
    for r in L['rooms']:
        if not (r['min'][1] <= cut <= r['max'][1]): continue
        for h in r['holes']:
            c = '#ffffff' if h['side'] in ('Floor', 'Ceiling') else ('#e0a030' if h['device'] >= 0 else '#20ff80')
            if h['side'] not in ('Floor', 'Ceiling') and not (h['min'][1] <= cut + 0.7 and h['max'][1] >= cut): continue
            d.rectangle([P(h['min'][0], h['max'][2], k), P(h['max'][0], h['min'][2], k)], outline=c)
        d.text(P(r['min'][0] + 0.2, r['max'][2] - 0.2, k), r['name'], fill='#c8d8dc', font=f)
    for s in L['spots']:
        if not lo + 0.5 <= s['position'][1] < hi: continue
        x, y = P(s['position'][0], s['position'][2], k); c = {'Item': '#ff4060', 'Equipment': '#60ff60', 'Hide': '#c080ff', 'Note': '#ffff60', 'Survivor': '#ffffff', 'Alpha': '#ff0000'}.get(s['kind'], '#888888')
        d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=c)
    d.text((k * W + 10, 8), name, fill='#ffffff', font=ImageFont.load_default(22))
img.save(sys.argv[2]); print(img.size)
