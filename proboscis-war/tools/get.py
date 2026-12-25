"""Fetches the free (CC0) scans that the maps are made from off Poly Haven.

    python get.py <folder>        <folder>/tex for surfaces.py, <folder>/models for plants.mjs
"""
import json, os, sys, urllib.request
from concurrent.futures import ThreadPoolExecutor
from surfaces import LAYERS
OUT = sys.argv[1]
PLANTS = 'pachira_aquatica_01 calathea_orbifolia_01 anthurium_botany_01 jacaranda_tree shrub_02 quiver_tree_02 searsia_lucida weed_plant_02 periwinkle_plant'.split()
def read(url): return urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'asset-fetch/1.0'}), timeout=170).read()
def save(path, url):
    if not os.path.exists(path): os.makedirs(os.path.dirname(path), exist_ok=True); open(path, 'wb').write(read(url))
def scan(i):
    f = json.loads(read('https://api.polyhaven.com/files/' + i))
    for m in ('Diffuse', 'nor_gl', 'arm', 'Rough', 'Displacement'):
        if m not in f: continue
        q = f[m]['1k']; save(os.path.join(OUT, 'tex', f'{i}_{m}.jpg'), (q.get('jpg') or q['png'])['url'])
def plant(i, res='1k'):
    f = json.loads(read('https://api.polyhaven.com/files/' + i)); g = f['gltf'][res]['gltf']; here = os.path.join(OUT, 'models', i); save(os.path.join(here, i + '.gltf'), g['url'])
    for k, q in g['include'].items(): assert '..' not in k; save(os.path.join(here, k), q['url'])
    for m in f:                                    # the cut-out shapes of the leaves come separately
        if 'alpha' in m.lower() and f[m].get(res): q = f[m][res]; url = (q.get('png') or q['jpg'])['url']; save(os.path.join(here, m + '.' + url.split('.')[-1]), url)
def safe(f, i):
    try: f(i); print('ok', i)
    except Exception as e: print('FAILED', i, e)
with ThreadPoolExecutor(6) as ex: list(ex.map(lambda i: safe(scan, i), [l[1] for l in LAYERS])); list(ex.map(lambda i: safe(plant, i), PLANTS))
