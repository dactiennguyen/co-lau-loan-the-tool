"""Thêm 1–2 màu điểm vào dáng đứng đã duyệt (giữ hình, chỉ đổi màu một số mảng).

  /usr/bin/python3 set151/accent.py <bộ> <phương án> <lần ra>
  -> ai/<bộ>/stand/accent_<phương án>/ (grid_in = codex_<stand_pick>.png, grid_prompt.txt); chạy codex_run.sh rồi
     chép out về ai/<bộ>/stand/codex_<lần ra>.png để stand_cut.py cắt như mọi lần.
"""
import shutil
import subprocess
import sys

import common as K  # noqa: F401
from common import S

ACCENT = {
    ('hoa_phuong', 'a'): 'Add BLACK and JADE: the under-suit, the gaps between plates, the inner side of the tail feathers '
                         'and the boot soles become glossy charcoal black (dark grey highlight); the rubies stay red but each '
                         'gets a ring of small JADE-GREEN gems around it, and the crest feathers get one jade gem at the base.',
    ('hoa_phuong', 'b'): 'Add IVORY and TURQUOISE: the under-suit, the inner lining of the tail feathers and the skirt '
                         'petals\' inner layer become warm ivory white (cream shading); the small gems on the shoulders, belt '
                         'and boots become bright TURQUOISE, the big chest and forehead rubies stay red.',
    ('da_lien', 'a'): 'Add JADE GREEN and WHITE: each lotus petal tip fades to soft white-pink; two big jade-green lotus LEAVES '
                      'appear as the collar / shoulder pieces and the sash becomes jade green; the topaz gems stay gold.',
    ('da_lien', 'b'): 'Add ROSE PINK and TEAL: the outer petal layer turns rose pink (still violet at the root), the silk '
                      'ribbons and the sash become bright teal, the topaz gems stay gold.',
    ('lac_hong', 'a'): 'Add CRIMSON RED and CREAM: a crimson red sash, crimson cloth under the armour and a red ribbon tied '
                       'under the crest; the plume feathers get crimson tips; the star disc gets a cream-white sun in the '
                       'middle.',
    ('lac_hong', 'b'): 'Add ORANGE-RED and IVORY: the feather skirt alternates jade and ivory-white feathers, the sash and '
                       'the band under the crest are orange-red, the star disc gem is orange-red.',
    ('hoa_phuong', 'c'): 'Make it BOLD, like the old black-red-gold sets: the gauntlets, the boots, the under-suit at the arms '
                         'and legs, the belt and the INNER row of every shoulder feather become glossy charcoal BLACK with a '
                         'dark grey highlight (big clear black areas, clearly visible); the small gems on the shoulders, belt, '
                         'boots and tail-feather eyes become bright JADE GREEN; the big forehead and chest rubies stay red.',
    ('hoa_phuong', 'd'): 'Make it BOLD: every crest feather and every shoulder feather gets a big IVORY-WHITE tip (white to '
                         'pale cream, about the outer third of the feather); the tail feathers become ivory white with an '
                         'orange root; the under-suit at arms and legs becomes ivory; the small gems on shoulders, belt and '
                         'boots become big bright TURQUOISE; the forehead and chest rubies stay red.',
    ('da_lien', 'c'): 'Make it BOLD: under the violet petals add a full layer of big JADE-GREEN lotus leaves (the lowest '
                      'skirt layer and the collar, clearly visible), the silk ribbons and the sash become jade green, every '
                      'petal tip fades to soft white-pink; the topaz gems stay gold.',
}

PROMPT = '''Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png shows two approved chibi characters (a man and a woman) of a 2D mobile RPG wearing the level-151 set "{name}", plus its weapon at the top right, on flat magenta #FF00FF.

The set is approved in shape, but it is almost ONE colour ({main}). Other sets of the game always add one or two contrast colours in small areas so the outfit pops. TASK: recolour some parts to add accent colours, and change NOTHING else.

{accent}

Rules: the main colour stays dominant (about 70 % of the outfit); the accents cover only about 15-25 % in total, in clear whole parts (whole plates, linings, sashes, gems), never as stripes, dots or patterns. Keep EXACTLY every shape, outline, pose, face, hair shape, size and position; same style: bold smooth outline in a dark shade of each fill (never pure black), smooth three-tone gradients, one clean white highlight per big shape, NO grain, NO noise, NO texture. Leave the weapon unchanged. Flat magenta #FF00FF background everywhere else, with no gradient and no glow; no text, no shadow.
'''
MAIN = {'hoa_phuong': 'crimson, orange and gold', 'da_lien': 'violet and gold', 'lac_hong': 'jade green and bronze'}

if __name__ == '__main__':
    k, v, run = sys.argv[1], sys.argv[2], int(sys.argv[3])
    st = S.SET151[k]
    stand = S.stand_dir(k)
    d = stand / f'accent_{v}'
    d.mkdir(exist_ok=True)
    shutil.copy(stand / f"codex_{st['stand_pick']}.png", d / 'grid_in.png')
    (d / 'grid_prompt.txt').write_text(PROMPT.format(name=st['name'], main=MAIN[k], accent=ACCENT[(k, v)]))
    rel = d.relative_to(S.AI)
    subprocess.run([str(S.AI.parent / 'codex_run.sh'), str(rel), '1'], check=True)
    out = d / 'codex_1.png'
    if out.exists():
        shutil.copy(out, stand / f'codex_{run}.png')
        print('ok', k, v, '->', stand / f'codex_{run}.png')
