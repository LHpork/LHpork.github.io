"""Puts a level's sheets of baked light into one picture: a column for every page, the mains above, the emergency lamps below. Unity cuts it into the
   layers of one texture array: mains 0, mains 1, …, emergency 0, emergency 1, …      pack.py <folder with light_*.png> <light.png>"""
import sys, os, glob
from PIL import Image
folder, out = sys.argv[1:3]; n = len(glob.glob(os.path.join(folder, 'light_mains_*.png'))); size = Image.open(os.path.join(folder, 'light_mains_0.png')).size[0]; sheet = Image.new('RGB', (n * size, 2 * size))
for row, name in enumerate(('mains', 'emergency')):
    for p in range(n): sheet.paste(Image.open(os.path.join(folder, f'light_{name}_{p}.png')).convert('RGB'), (p * size, row * size))
sheet.save(out, optimize=True)
