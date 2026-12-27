"""Cuts the sheets into one long row each. Unity makes the layers of a texture array out of the cells of a sheet but does not say in which order it
   takes the rows, so there is only one row.
      pack.py light <folder with light_*.png> <light.png>             mains 0, mains 1, …, emergency 0, emergency 1, …
      pack.py row <sheet> <columns> <rows> <layers used> <out>        the cells of a sheet, read like a page"""
import sys, os, glob
from PIL import Image
Image.MAX_IMAGE_PIXELS = None
def save(im, out): im.save(out, quality=95, subsampling=0) if out.endswith('.jpg') else im.save(out, optimize=True)
def row(cells):
    w, h = cells[0].size; assert w * len(cells) <= 16384, 'Unity takes pictures up to 16384 wide'; o = Image.new('RGB', (w * len(cells), h))
    for i, c in enumerate(cells): o.paste(c, (i * w, 0))
    return o
if __name__ == '__main__':
    if sys.argv[1] == 'light':
        folder, out = sys.argv[2:4]; n = len(glob.glob(os.path.join(folder, 'light_mains_*.png'))); save(row([Image.open(os.path.join(folder, f'light_{k}_{p}.png')).convert('RGB') for k in ('mains', 'emergency') for p in range(n)]), out)
    else:
        src, c, r, n, out = sys.argv[2], *map(int, sys.argv[3:6]), sys.argv[6]; im = Image.open(src).convert('RGB'); w, h = im.size[0] // c, im.size[1] // r; save(row([im.crop((i % c * w, i // c * h, i % c * w + w, i // c * h + h)) for i in range(n)]), out)
