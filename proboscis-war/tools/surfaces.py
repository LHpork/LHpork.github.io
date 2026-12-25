"""Packs the scans of ground, rock and building materials into two tall pictures, one 512 x 512 square per layer.

    python surfaces.py <folder from get.py> <assets folder>

surf.webp holds colour, surf_n.webp holds slope (red, green) and roughness (blue). The order here is the order in src/surfaces.js.
"""
import os, sys
LAYERS = [
    ('jungle', 'leaves_forest_ground'), ('moss', 'forrest_ground_01'), ('dirt', 'red_laterite_soil_stones'), ('mud', 'brown_mud_leaves_01'),
    ('sand', 'coast_sand_01'), ('snow', 'snow_02'), ('asphalt', 'asphalt_02'), ('concrete', 'concrete_floor_worn_001'),
    ('grass', 'leafy_grass'), ('canyon', 'cliff_side'), ('rock', 'rock_face_03'), ('gravel', 'rocky_trail'),
    ('wall', 'concrete_wall_008'), ('corrugated', 'corrugated_iron_02'), ('metal', 'blue_metal_plate'), ('rust', 'rusty_metal_02'),
    ('planks', 'weathered_brown_planks'), ('brick', 'red_brick_03'), ('plaster', 'damaged_plaster'), ('cloth', 'hessian_230'),
    ('bark', 'bark_brown_02'), ('palmbark', 'palm_tree_bark'), ('thatch', 'reed_roof_03'), ('tiles', 'roof_09'),
]
SIZE = 512
# Some scans are regraded so that each map can give them its own tint: (how colourful, how bright, red, green, blue)
GRADE = {'jungle': (.42, .80, .92, 1.0, .72), 'moss': (1.15, .74, .86, 1.0, .72), 'dirt': (.85, 1.35, 1, .95, .9), 'mud': (1.0, .85, .95, 1, .85), 'sand': (.85, 1.45, 1.06, 1, .88), 'snow': (.4, 1.42, .97, 1, 1.03),
         'asphalt': (.5, .95, 1, 1, 1), 'concrete': (.3, 1.75, 1.02, 1, .96), 'grass': (1.2, .80, .82, 1.0, .66), 'canyon': (.92, 1.15, 1.05, 1, .95), 'rock': (.30, 1.0, 1, 1, 1), 'wall': (.7, 1.1, 1, 1, 1), 'corrugated': (.2, 1.9, 1, 1, 1),
         'metal': (0, 2.9, 1, 1, 1), 'cloth': (.6, 1.3, 1, 1, 1), 'planks': (.8, 1.35, 1, 1, 1), 'plaster': (.8, 1.1, 1, 1, 1), 'palmbark': (.7, .8, 1, .95, .85), 'thatch': (1, 1.1, 1, .95, .8)}
def main(src, out):
    import numpy as np
    from PIL import Image
    colour, slope = [], []
    for name, scan in LAYERS:
        at = lambda m: os.path.join(src, 'tex', f'{scan}_{m}.jpg')
        c = Image.open(at('Diffuse')).convert('RGB').resize((SIZE, SIZE), Image.LANCZOS); n = np.asarray(Image.open(at('nor_gl')).convert('RGB').resize((SIZE, SIZE), Image.LANCZOS)).copy()
        r = np.asarray(Image.open(at('arm')).convert('RGB').resize((SIZE, SIZE), Image.LANCZOS))[..., 1] if os.path.exists(at('arm')) else np.asarray(Image.open(at('Rough')).convert('L').resize((SIZE, SIZE), Image.LANCZOS))
        n[..., 2] = r; colour.append(np.asarray(c)); slope.append(n)
        if name == 'thatch': a = np.asarray(c)[140:, :]; a = np.concatenate([a, a[::-1]])[:SIZE]; colour[-1] = a; a = n[140:, :]; slope[-1] = np.concatenate([a, a[::-1]])[:SIZE]
        if name in GRADE: sat, gain, *tint = GRADE[name]; a = colour[-1].astype(np.float32); g = a @ np.array([.3, .59, .11], np.float32); a = (g[..., None] + (a - g[..., None]) * sat) * gain * np.array(tint, np.float32); colour[-1] = np.clip(255 * (1 - np.exp(-np.maximum(a, 0) / 255 * 1.25)) / (1 - np.exp(-1.25)) if gain > 1.6 else a, 0, 255).astype(np.uint8)
        c = colour[-1]
        print(f'{name:11} {scan:28} mean colour {np.asarray(c).reshape(-1, 3).mean(0).round().astype(int)} roughness {r.mean():.0f}')
    Image.fromarray(np.concatenate(colour)).save(os.path.join(out, 'surf.webp'), quality=82, method=6)
    Image.fromarray(np.concatenate(slope)).save(os.path.join(out, 'surf_n.webp'), quality=84, method=6)
if __name__ == '__main__': main(*sys.argv[1:3])
