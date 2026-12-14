"""raw/<job>/in.png (old plate x6 on magenta, 1024x1024) + prompt.txt. python3.13 prep.py [job ...]"""
import shutil
import sys
from pathlib import Path
from PIL import Image
D = Path(__file__).resolve().parents[1]
OLD = D.parents[2] / 'games/Assets/GameAssets/unclassified/mb_clock_plate.png'
SCALE, SIDE = 6, 1024
for job in sys.argv[1:] or ['lotus', 'dragon', 'roof']:
    im = Image.open(OLD).convert('RGBA')
    im = im.resize((im.width * SCALE, im.height * SCALE), Image.LANCZOS)
    bg = Image.new('RGBA', (SIDE, SIDE), (255, 0, 255, 255))
    bg.alpha_composite(im, ((SIDE - im.width) // 2, (SIDE - im.height) // 2))
    r = D / 'raw' / job; r.mkdir(parents=True, exist_ok=True)
    bg.convert('RGB').save(r / 'in.png')
    shutil.copy(D / 'ref.png', r / 'ref.png')
    (r / 'prompt.txt').write_text((D / 'prompts/common.txt').read_text() + (D / f'prompts/{job}.txt').read_text())
