"""Dải mẫu cho boss lang thang vẽ lại (18/12, bản 2). Bản 1 (ai/roam.py, STYLE ít mảng của M31) bị chủ game chê "xấu, phải
nhiều chi tiết như 2 con kia, to cao lên": boss phải chi tiết như boss gốc (Hổ Tinh, Bạch Hổ Thống Lĩnh). Dải 3 ô 560 px
trên nền xanh lá: ô 1–2 = boss gốc (mẫu NÉT VẼ, độ chi tiết, cỡ), ô 3 trống; Codex vẽ con mới vào ô 3 theo đúng cách vẽ gốc.
Rồi `mob_job.py stripcut roam <khoá> <ảnh>` (lay cùng dạng cmd_strip) và `standcut`.

    python3 ai/roam_strip.py <khoá>
"""
import json
import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(HERE))
import mob_sheets as M  # noqa: E402

CELL, W, H, GROUND = 560, 1680, 1120, 120

# khoá -> [(tấm mẫu, phóng)], cao đích trong câu lệnh, câu tả
JOBS = {
    'hung_tinh': dict(
        refs=[(100180, 2.0), (101010, 1.6)],
        tall='EXACTLY as tall and as wide as the monster in cell 1 (same size, not bigger)',
        desc='"Hung Tinh", a bear demon general standing upright on two legs and hunched forward like the monster in cell '
             '1, a world boss. Dark CHESTNUT-BROWN fur in a few big clumps, a cream muzzle and a cream crescent mark on the '
             'chest, small round ears, big fierce glowing amber eyes with an angry brow and one scar, a roaring mouth with '
             'white fangs. Bronze-and-red war armour like an ancient Vietnamese general: big rounded shoulder plates with '
             'two spikes each, a bronze breastplate, studded bracers, a short skirt of red-rimmed bronze plates, a torn '
             'dark-red cape behind. Big dark steel claws, one paw raised.'),
    'hoa_lang': dict(
        refs=[(101030, 1.8), (101010, 1.5)],
        tall='EXACTLY as long and as tall as the monster in cell 1 (same size, not bigger)',
        desc='"Hoa Lang Vuong", a fire wolf king prowling on FOUR legs like the monster in cell 1 (ONE head only), a world '
             'boss. Deep EMBER-RED fur on the back and head fading to dark charcoal-grey legs, a big mane of flame-shaped '
             'locks (red, orange, yellow) around the neck, a snarling mouth with white fangs, big fierce glowing yellow '
             'eyes, pointed ears, a bushy tail ending in a flame shape. Dark iron armour with gold rims: spiked shoulder '
             'plates, a studded collar with a gold ring, a back plate over a torn dark-red cloth, gold bands on the legs; '
             'dark claws.'),
    'chan_tinh': dict(
        refs=[(100180, 2.0), (101010, 1.6)],
        tall='EXACTLY as tall and as wide as the monster in cell 1 (same size, not bigger)',
        desc='"Chan Tinh", an ogre giant from the Vietnamese legend of Thach Sanh, a world boss, standing upright on two legs '
             'and hunched forward like the monster in cell 1. MOSS-GREEN skin, a big head with two white tusks from the lower '
             'jaw, small fierce red eyes under a heavy brow, a wild mane of dark brown hair, a bronze armband, a necklace of '
             'big white bone beads, a brown fur loincloth with a bronze belt, bare green feet. He holds a BIG two-handed '
             'battle axe (bronze crescent blade, dark wooden haft) the same way and at the same place as the monster in '
             'cell 1 holds its curved purple blade: low at his side, the blade sweeping behind him.'),
    'ha_ba': dict(
        refs=[(100220, 1.9), (101010, 1.5)],
        tall='EXACTLY as tall and as wide as the monster in cell 1 (same size, not bigger)',
        desc='"Ha Ba Tuong", a river god general with a big CARP head, a world boss, standing upright on two legs like the '
             'monster in cell 1. An ORANGE-RED carp head with big round scales, two long golden whiskers, big fierce eyes, '
             'a wide mouth; a TEAL-BLUE scale armour body with gold rims, a gold-and-jade belt, a short wave-patterned blue '
             'skirt, light-blue fin-shaped shoulder plates and fins on the forearms and calves, webbed feet. He holds a long '
             'gold TRIDENT (dark-blue shaft, three sharp gold prongs) the same way and at the same place as the monster in '
             'cell 1 holds its staff: pointed forward to the left, held with both hands.'),
}

PROMPT = """Use the image generation tool in EDIT mode on strip_in.png (in the current directory) and save the result as stand_out.png in the current directory (copy the generated file there without resizing or cropping it).

strip_in.png is a strip of three equal cells on a flat pure green #00FF00 background. Cells 1 and 2 (from the left) hold two original BOSS monsters from a 2D Vietnamese chibi wuxia mobile game, hand-drawn Flash vector art, each standing on its solid dark ellipse shadow. Cell 3 (the right third) is empty.

Keep cells 1 and 2 exactly as they are. Draw ONE NEW boss monster in the empty cell 3, standing on the same ground line, {tall}, in the same 3/4 view facing the viewer's LEFT, with the same kind of flat solid black ellipse shadow under its feet.

ART STYLE: draw it in EXACTLY the same art style as the two reference bosses, so it looks drawn by the same artist for the same game and reads clearly at small size:
- CHIBI proportions like the references: a BIG head (about 40 % of the height), a short stocky body, chunky paws.
- BOLD, clean, even dark outlines around every part (as thick as in the references), thinner inner lines.
- Flat cel shading: each part is one clear colour with ONE darker shade and a small clean white highlight, like the references. No painterly rendering, no soft airbrush, no realistic fur texture, no tiny strokes.
- The SAME amount of detail as the references, not more: a few big readable armour plates with a simple rim, a few spikes or studs, fur as a few big clumps. Every detail must still be readable when the sprite is shown at 25 % size.
- Strong saturated colours with clear contrast between the parts (fur, armour, cloth), like the references.
It is a NEW character: do not copy the face, colours, armour or pose of the references.

No smoke, no aura, no particles, no glow, no text, no frame, no cell borders. Flat pure green everywhere outside the monsters and their shadows.

THE NEW BOSS: {desc}
"""


def main(key):
    job = JOBS[key]
    d = HERE / 'ai' / key
    d.mkdir(exist_ok=True)
    canvas = Image.new('RGBA', (W, H), (0, 255, 0, 255))
    for i, (n, k) in enumerate(job['refs']):
        im, fx = M.load(n)
        f = M.pose(im, fx, 0, 0)
        f = f.crop(f.getbbox())
        big = f.resize((round(f.width * k), round(f.height * k)), Image.LANCZOS)
        canvas.alpha_composite(big, (i * CELL + (CELL - big.width) // 2, H - GROUND - big.height))
    canvas.convert('RGB').save(d / 'strip_in.png')
    json.dump(dict(size=(W, H), cell=(2 * CELL, 0, CELL, H), ground=H - GROUND, key='green',
                   refs=[n for n, _ in job['refs']]), open(d / 'strip_lay.json', 'w'))
    (d / 'strip_prompt.txt').write_text(PROMPT.format(tall=job['tall'], desc=job['desc']))
    print(d / 'strip_in.png')


if __name__ == '__main__':
    main(sys.argv[1])
