"""Dải mẫu cho Đại Thú Vương vòng 1 (cùng cách ai/roam_strip.py, boss lang thang 18/12 được duyệt): dải 3 ô 560 px, ô 1 =
khuôn (dáng, cỡ), ô 2 = Bạch Hổ Thống Lĩnh 101010 hay boss gốc khác (mẫu nét, độ chi tiết), ô 3 trống; Codex vẽ con mới vào ô 3.
Nền xanh lá, riêng ý có màu nhấn xanh (ngọc bích, ngọc lam) thì nền magenta.

    python3 ai/dai_thu_vuong/strip.py <ý>      -> ai/dai_thu_vuong/<ý>/strip_in.png, strip_lay.json, strip_prompt.txt
"""
import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(HERE))
import mob_sheets as M  # noqa: E402

CELL, W, H, GROUND = 560, 1680, 1120, 120
BG = {'green': ((0, 255, 0), 'pure green #00FF00'), 'magenta': ((255, 0, 255), 'magenta #FF00FF')}

GOLD = ('THIS IS THE GOLDEN BOSS: polished warm GOLD is the dominant colour of the whole body (bright yellow-gold on the lit '
        'top-left, rich amber-orange gold in the shade, a clear white gloss spot on the big shapes), outlined in dark bronze-brown '
        '(not black). Exactly ONE strong accent colour, named below, used on two or three parts only, so the gold stands out. '
        'Gold must look like gold metal/fur in a cartoon, NOT lemon yellow, NOT beige, NOT mustard, NOT shiny plastic.')

JOBS = {
    'kim_nghe': dict(
        refs=[(101030, 1.8), (101010, 1.5)], bg='magenta',
        tall='EXACTLY as long and as tall as the monster in cell 1 (same size, not bigger)',
        desc='"Dai Thu Vuong", the Golden Nghe King, a world boss: a NGHE, the Vietnamese guardian lion-dog that sits at '
             'temple and communal-house gates, standing proudly on FOUR sturdy legs like the monster in cell 1 (ONE head '
             'only), chest out, head high. A big square head with a wide snarling mouth, white fangs, a broad nose, big '
             'fierce round eyes under thick CURLED brows. GOLD body. A big mane of a few large neat CURLS shaped like '
             'flames framing the head, matching curled tufts on the elbows and heels, a big upright flame-curl tail. '
             'ACCENT COLOUR: JADE GREEN, only on a jade-green collar band with a big round gold bell, and a jade-green '
             'saddle cloth on the back with a gold cloud-scroll rim and a gold disc with a bronze-drum star pattern. '
             'Dark-gold claws.'),
    'kim_nguu': dict(
        refs=[(101010, 2.0), (100220, 1.9)], bg='green',
        tall='EXACTLY as tall and as wide as the monster in cell 1 (same size, not bigger)',
        desc='"Dai Thu Vuong", the Golden Buffalo King from the Vietnamese legend of the Golden Buffalo of West Lake, a '
             'world boss, standing upright on two legs and hunched forward like the monster in cell 1, both big fists '
             'clenched and ready. A big water-buffalo head with two HUGE crescent horns sweeping out and back, a broad '
             'muzzle with a gold nose ring, fierce glowing eyes under an angry brow. GOLD hide with a '
             'few big clear muscle shapes (chest, shoulders, arms), dark bronze hooves. A big round gold BRONZE-DRUM plate '
             'on the chest (a star in the middle, rings of simple flying-bird marks, like a Dong Son drum face) held by '
             'straps, studded gold bracers. ACCENT COLOUR: CRIMSON RED, only on a crimson waist sash with hanging ends, a '
             'short crimson loincloth with a gold rim, and two small crimson tassels tied below the horn tips. No weapon.'),
    'ho_vuong': dict(
        refs=[(101030, 1.8), (101010, 1.5)], bg='green',
        tall='EXACTLY as long and as tall as the monster in cell 1 (same size, not bigger)',
        desc='"Dai Thu Vuong", the Golden Tiger King, lord of the mountain forest, inspired by the bold tigers of Vietnamese '
             'Dong Ho folk paintings, a world boss, standing proudly on FOUR legs like the monster in cell 1 (ONE head '
             'only), head high, one front paw stepping forward. A big round head with a wide roaring mouth and white '
             'fangs, big fierce eyes, a thick cream cheek ruff in a few big tufts. GOLD fur with a few BOLD dark-brown '
             'swirling stripes (few and big, like a folk painting), a cream belly, a long striped tail ending in a curl. '
             'ACCENT COLOUR: DEEP VIOLET, only on a violet war saddle cloth over the back with a gold rim and a round gold '
             'sun medallion, and a violet collar with gold studs. Gold shoulder plates.'),
    'voi_chin_nga': dict(
        refs=[(100610, 2.2), (101010, 1.5)], bg='magenta',
        tall='EXACTLY as tall and as wide as the monster in cell 1 (same size, not bigger)',
        desc='"Dai Thu Vuong", the Golden NINE-TUSK ELEPHANT King from the Vietnamese legend of Son Tinh and Thuy Tinh, a '
             'world boss, standing on FOUR thick legs like the monster in cell 1, its big head lowered toward the left like '
             'cell 1. A big round head '
             'with big fan-shaped ears, a short trunk curled up, fierce big eyes under an angry brow, and NINE ivory tusks '
             'set neatly and symmetrically along the jaw like a crown of tusks (a long front pair, shorter ones behind). '
             'GOLD hide with a few big clear shapes. ACCENT COLOUR: TURQUOISE, only on a turquoise saddle cloth over the '
             'back with a gold bronze-drum pattern rim and gold tassels, and a turquoise jewel in a gold headpiece on the '
             'forehead. Gold anklets, cream toenails.'),
}

PROMPT = """Use the image generation tool in EDIT mode on strip_in.png (in the current directory) and save the result as stand_out.png in the current directory (copy the generated file there without resizing or cropping it).

strip_in.png is a strip of three equal cells on a flat {bgname} background. Cells 1 and 2 (from the left) hold two original BOSS monsters from a 2D Vietnamese chibi wuxia mobile game, hand-drawn Flash vector art, each standing on its solid dark ellipse shadow. Cell 3 (the right third) is empty.

Keep cells 1 and 2 exactly as they are. Draw ONE NEW boss monster in the empty cell 3, standing on the same ground line, {tall}, in the same 3/4 view facing the viewer's LEFT, with the same kind of flat solid black ellipse shadow under its feet.

ART STYLE: draw it in EXACTLY the same art style as the two reference bosses, so it looks drawn by the same artist for the same game and reads clearly at small size:
- CHIBI proportions like the references: a BIG head (about 40 % of the height), a short stocky body, chunky paws. Fierce, powerful, a king: not cute, not a toy.
- BOLD, clean, even dark outlines around every part (as thick as in the references), thinner inner lines.
- Flat cel shading: each part is one clear colour with ONE darker shade and a small clean white highlight, like the references. No painterly rendering, no soft airbrush, no realistic fur texture, no tiny strokes.
- The SAME amount of detail as the references, not more: a few big readable armour plates or cloth parts with a simple rim, a few studs, fur as a few big clumps. Every detail must still be readable when the sprite is shown at 25 % size.
- Strong saturated colours with clear contrast between the parts, like the references.
It is a NEW character: do not copy the face, colours, armour or pose of the references.

{gold}

No smoke, no aura, no particles, no glow, no sparkles, no text, no frame, no cell borders. Flat {bgname} everywhere outside the monsters and their shadows.

THE NEW BOSS: {desc}
"""


def main(key):
    job = JOBS[key]
    d = HERE / 'ai' / 'dai_thu_vuong' / key
    d.mkdir(parents=True, exist_ok=True)
    bg, bgname = BG[job['bg']]
    canvas = Image.new('RGBA', (W, H), bg + (255,))
    for i, (n, k) in enumerate(job['refs']):
        im, fx = M.load(n)
        f = M.pose(im, fx, 0, 0)
        f = f.crop(f.getbbox())
        big = f.resize((round(f.width * k), round(f.height * k)), Image.LANCZOS)
        canvas.alpha_composite(big, (i * CELL + (CELL - big.width) // 2, H - GROUND - big.height))
    canvas.convert('RGB').save(d / 'strip_in.png')
    json.dump(dict(size=(W, H), cell=(2 * CELL, 0, CELL, H), ground=H - GROUND, key=job['bg'],
                   refs=[n for n, _ in job['refs']]), open(d / 'strip_lay.json', 'w'))
    (d / 'strip_prompt.txt').write_text(PROMPT.format(bgname=bgname, tall=job['tall'], gold=GOLD, desc=job['desc']))
    print(d / 'strip_in.png')


if __name__ == '__main__':
    for k in sys.argv[1:] or JOBS:
        main(k)
