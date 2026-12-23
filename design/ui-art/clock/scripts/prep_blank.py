"""raw/<job>/ with a blank ring + navy face on a 1536x1024 canvas, U px per stage unit. python3.13 prep_blank.py job ..."""
import shutil
import sys
from pathlib import Path
from PIL import Image, ImageDraw
D = Path(__file__).resolve().parents[1]
U, SIZE, CENTRE = 10.5, (1536, 1024), (768, 628)
RING_UNITS = 60.25

if __name__ == '__main__':
    K = 4
    im = Image.new('RGB', (SIZE[0] * K, SIZE[1] * K), (255, 0, 255))
    d = ImageDraw.Draw(im)
    for units, col in ((RING_UNITS, (27, 26, 58)), (RING_UNITS - 1.6, (221, 170, 88)), (52.8, (27, 26, 58)), (51.2, (34, 48, 107))):
        r = units * U / 2
        d.ellipse([(c + s * r) * K for s in (-1, 1) for c in CENTRE], fill=col)
    im = im.resize(SIZE, Image.LANCZOS)
    for job in sys.argv[1:]:
        r = D / 'raw' / job; r.mkdir(parents=True, exist_ok=True)
        im.save(r / 'in.png'); shutil.copy(D / 'ref.png', r / 'ref.png')
        (r / 'prompt.txt').write_text((D / 'prompts/form_common.txt').read_text() + (D / f'prompts/{job}.txt').read_text())
