"""The pictures around the game: icon and splash for the headset, cover and icon for the page. cover.py <wide picture> <close picture> <project>
Both pictures come from Tools/Viewer/film.mjs, that is, from the game's own rooms and bodies."""
import os, sys
from PIL import Image, ImageDraw, ImageFont, ImageEnhance, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); INK, AMBER = (242, 245, 241), (242, 179, 61)


def lettering(size, lines):
    """Lines of text in the middle: (words, font file, height, colour, spacing)."""
    im = Image.new('RGBA', size, (0, 0, 0, 0)); d = ImageDraw.Draw(im); y = 0; boxes = []
    for words, font, high, colour, gap in lines:
        f = ImageFont.truetype(os.path.join(HERE, 'fonts', font), high); b = d.textbbox((0, 0), words, font=f); boxes.append((words, f, b, colour, gap)); y += b[3] - b[1] + gap
    at = (size[1] - y) // 2
    for words, f, b, colour, gap in boxes:
        d.text(((size[0] - b[2] + b[0]) // 2 - b[0], at - b[1]), words, font=f, fill=colour + (255,)); at += b[3] - b[1] + gap
    return im


def main():
    wide, close, project = sys.argv[1:4]; art, page = os.path.join(project, 'Assets/OUTBREAK/Art'), os.path.join(project, 'play/art'); os.makedirs(art, exist_ok=True)
    c = ImageEnhance.Brightness(Image.open(wide).convert('RGB')).enhance(1.25); c.save(os.path.join(page, 'cover.webp'), quality=82, method=6)
    n = Image.open(close).convert('RGB'); s = n.width; x0, y0, k = (float(v) for v in (sys.argv[4] if len(sys.argv) > 4 else '.24,.27,.5').split(',')); n = n.crop((int(x0 * s), int(y0 * s), int((x0 + k) * s), int((y0 + k) * s))).resize((512, 512), Image.LANCZOS)
    n = ImageEnhance.Contrast(ImageEnhance.Brightness(n).enhance(1.35)).enhance(1.12); n.save(os.path.join(art, 'icon.png'), optimize=True); n.resize((192, 192), Image.LANCZOS).save(os.path.join(page, 'icon-192.png'), optimize=True); n.save(os.path.join(page, 'icon-512.png'), optimize=True)
    lettering((1024, 512), [('OUTBREAK', 'SairaStencilOne_400Regular.ttf', 176, INK, 34), ('QUARANTINE SITE 09', 'SairaStencilOne_400Regular.ttf', 54, AMBER, 0)]).save(os.path.join(art, 'splash.png'), optimize=True)


if __name__ == '__main__': main()
