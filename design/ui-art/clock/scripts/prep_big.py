"""raw/<job>/ for the wide plate: the chosen dragon plate on a 1536x1024 canvas, U px per stage unit.
python3.13 prep_big.py [job ...]"""
import shutil
import sys
from pathlib import Path
from PIL import Image
D = Path(__file__).resolve().parents[1]
U, SIZE, CENTRE = 10.5, (1536, 1024), (768, 628)
RING_UNITS = 60.25
SRC, SRC_C, SRC_RING = D / 'raw/v2/dragon/out.png', (621, 663), 858
if __name__ == '__main__':
    for job in sys.argv[1:] or ['ridge', 'coil']:
        im = Image.open(SRC).convert('RGB')
        k = RING_UNITS * U / SRC_RING
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        bg = Image.new('RGB', SIZE, (255, 0, 255))
        bg.paste(im, (round(CENTRE[0] - SRC_C[0] * k), round(CENTRE[1] - SRC_C[1] * k)))
        r = D / 'raw' / job; r.mkdir(parents=True, exist_ok=True)
        bg.save(r / 'in.png'); shutil.copy(D / 'ref.png', r / 'ref.png')
        (r / 'prompt.txt').write_text((D / 'prompts/big_common.txt').read_text() + (D / f'prompts/{job}.txt').read_text())
