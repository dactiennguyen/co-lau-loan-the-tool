"""Bước "nền tối" (09/12, sau khi so với combo cũ): đồ gốc luôn có một mảng tối lớn (giáp đen, tóc đậm) để vàng và màu chính
nổi lên; đồ 151 sáng đều khắp người nên nhìn bóng, nhựa, "AI". Thêm một lớp áo lót tối cho mỗi bộ, bớt ngọc vụn, tóc gom
thành ít lọn to. Giữ hình đã duyệt, chỉ đổi màu vài mảng và gom chi tiết.

  /usr/bin/python3 set151/darkbase.py text  <bộ> [...]     sửa design*.txt (+ icons/items.json) một lần, giữ bản cũ *_v2
  /usr/bin/python3 set151/darkbase.py stand <bộ> <lần chạy> sửa dáng đứng đã duyệt bằng Codex
      -> ai/<bộ>/stand[/var]/darkbase/codex_<lần>.png, chép về <stand>/codex_<N>.png (N = số lớn nhất + 1) rồi in N
"""
import json
import re
import shutil
import subprocess
import sys

import common as K  # noqa: F401
from common import S

SRC = {'hoa_phuong': 14, 'da_lien': 13, 'lac_hong': 11, 'a': 1}     # dáng đứng đã duyệt (bản màu điểm)
MAIN = {'hoa_phuong': 'crimson, orange and gold with ivory feather tips and turquoise gems',
        'da_lien': 'violet and gold with jade-green leaves and ribbons',
        'lac_hong': 'jade green and bronze with crimson red cloth', 'a': 'sapphire, ice blue and gold'}

DARK = {
    'hoa_phuong': 'the under-suit at the arms and legs, the gaps between the armour plates, the gauntlets / gloves and the '
                  'boots become DEEP DARK WINE RED (almost black-red, with a dark grey-red highlight); the hair becomes deep '
                  'dark crimson with orange tips',
    'da_lien': 'the inner robe / bodice under the petals, the inner side of the sleeves, the trousers and the boots become '
               'VERY DARK INDIGO (almost black-violet, with a dark blue-grey highlight); the woman\'s hair becomes very dark '
               'violet',
    'lac_hong': 'the trousers, the lining of the bracers, the boots and the cloth between the armour plates become DEEP DARK '
                'BRONZE-BROWN (almost black-brown, with a warm brown highlight); the crimson sleeves and sash stay',
    'a': 'the under-suit at the arms and legs, the gaps between the armour plates, the gauntlets / gloves, the boots and the '
         'inner side of the cape become DEEP NAVY (almost black-blue, with a dark steel-blue highlight)',
}
GEMS = {
    'hoa_phuong': 'only three gems stay: the forehead ruby, the chest ruby and one turquoise gem on the belt buckle; every '
                  'other small gem becomes plain gold',
    'da_lien': 'only two gems stay: the forehead topaz and the buckle topaz; every other small gem becomes plain gold',
    'lac_hong': 'only the jade disc on the forehead and the drum disc on the chest stay as round inlays; every other small gem '
                'or bead becomes plain bronze',
    'a': 'only two gems stay: the forehead ice pearl and the chest ice pearl; every other small gem becomes plain gold; the '
         'crystal horns and fin plates are a few big smooth crystals, not many thin spikes',
}
HAIR = 'Hair is drawn as 4 to 6 big clean locks with one highlight each, never many thin strands.'

PROMPT = '''Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png shows two approved chibi characters (a man and a woman) of a 2D mobile RPG wearing the level-151 set "{name}" ({main}), plus its weapon at the top right, on flat magenta #FF00FF.

The set is approved in shape and colours, but next to the old sets of the game it looks too bright and glossy: the old sets always have ONE BIG DARK AREA (black armour, dark hair) under the gold and the bright colour, so the bright parts pop and the figure reads clearly at small size. TASK: add that dark base and remove clutter, changing nothing else.

1. DARK BASE: {dark}. This dark area is large and clearly visible (about 25-30 % of the outfit), flat and clean, with a soft highlight, never black-and-white, never textured.
2. LESS CLUTTER: {gems}. {hair}
3. LINES: one bold, even outline around every shape in a very dark shade of its fill (dark brown around gold, near-black of the hue elsewhere), clearly thicker than the inner lines.

Keep EXACTLY the pose, face, proportions, silhouette, sizes, positions and the main colours of every other part; keep the accent colours. Same style: smooth gradients, one clean highlight per big shape, NO grain, NO noise, NO texture, NO sparkle dust. Leave the weapon unchanged. Flat magenta #FF00FF background everywhere else, with no gradient and no glow; no text, no shadow.
'''

# câu thêm vào mô tả (design*.txt, items.json) để lưới tấm và icon giữ đúng nền tối
DESIGN_ARMOUR = {
    'hoa_phuong': 'DARK BASE: the under-suit at the arms and legs, the gaps between the plates, the gauntlets and the boots '
                  'are deep dark wine red (almost black-red); only three gems: the forehead ruby, the chest ruby and one '
                  'turquoise gem on the belt buckle.',
    'da_lien': 'DARK BASE: the inner robe under the petals, the inner sleeves, the trousers and the boots are very dark indigo '
               '(almost black-violet); only two gems: the forehead topaz and the buckle topaz.',
    'lac_hong': 'DARK BASE: the trousers, the bracer linings, the boots and the cloth between the plates are deep dark '
                'bronze-brown (almost black-brown); no small beads or gems besides the drum disc.',
    'a': 'DARK BASE: the under-suit at the arms and legs, the gaps between the plates, the gauntlets, the boots and the inner '
         'side of the cape are deep navy (almost black-blue); only the chest ice pearl as a gem.',
}
DESIGN_HAT = {
    'hoa_phuong': 'DARK BASE: the hair is deep dark crimson with orange tips. ' + HAIR,
    'da_lien': 'DARK BASE: the hair is very dark violet / indigo-black. ' + HAIR,
    'lac_hong': HAIR,
    'a': 'The horns and fins are a few big smooth crystals, not many thin spikes. ' + HAIR,
}
ICON_ADD = {
    'hoa_phuong': {'ao_nam': 'The under-suit and the legs are deep dark wine red.',
                   'ao_nu': 'The under-suit and the legs are deep dark wine red.',
                   'giay_nam': 'The boot shaft is deep dark wine red under the crimson plates.',
                   'giay_nu': 'The boot shaft is deep dark wine red under the crimson plates.'},
    'da_lien': {'ao_nam': 'The inner robe and the trousers are very dark indigo.',
                'ao_nu': 'The bodice lining under the petals is very dark indigo.',
                'giay_nam': 'The boots are very dark indigo, almost black-violet.',
                'giay_nu': 'The boots are very dark indigo, almost black-violet.'},
    'lac_hong': {'ao_nam': 'The cloth between the plates and the trousers are deep dark bronze-brown.',
                 'ao_nu': 'The cloth between the plates is deep dark bronze-brown.',
                 'giay_nam': 'The boot shaft under the bronze is deep dark bronze-brown.',
                 'giay_nu': 'The boot shaft under the bronze is deep dark bronze-brown.'},
}
# Hỏa Phượng: lớp lót ngà (bản màu điểm) đổi thành đỏ rượu sẫm; ngọc lam chỉ còn ở khoá thắt lưng
HP_FIX = [
    (', the under-suit at the arms and legs is ivory, bright turquoise round gems sit on both shoulders, on the belt buckle and '
     'on the boot toes (the chest ruby stays red).', '; the chest ruby stays red.'),
    (', the arms and legs under the armour are ivory, bright turquoise round gems on the shoulders, the belt and the boot toes '
     '(the chest ruby stays red).', '; the chest ruby stays red.'),
]
HP_ICON_FIX = [(' and a bright turquoise gem sits on each toe', ''), (', bright turquoise gems on the shoulders and belt', '')]


def text(k):
    f = S.design_file(k)
    bak = f.with_name(f.stem + '_v2.txt')
    if 'DARK BASE' in f.read_text() or (k == 'lac_hong' and HAIR in f.read_text()):
        print('đã sửa', f)
        return
    shutil.copy(f, bak)
    t = f.read_text()
    if k == 'hoa_phuong':
        for a, b in HP_FIX:
            assert a in t, a[:40]
            t = t.replace(a, b)
    out = []
    for ln in t.split('\n'):
        if re.match(r'- (Man|Woman), armour', ln):
            ln = ln.rstrip() + ' ' + DESIGN_ARMOUR[k]
        elif re.match(r'- (Man|Woman), headpiece', ln):
            ln = ln.rstrip() + ' ' + DESIGN_HAT[k]
        out.append(ln)
    f.write_text('\n'.join(out))
    print('sửa', f, '(cũ:', bak.name + ')')
    if k in ICON_ADD:
        j = S.icon_dir(k) / 'items.json'
        shutil.copy(j, j.with_name('items_v2.json'))
        d = json.loads(j.read_text())
        for slot, add in ICON_ADD[k].items():
            v = d[slot]
            if k == 'hoa_phuong':
                for a, b in HP_ICON_FIX:
                    v = v.replace(a, b)
                v = re.sub(r',? ?ivory under-suit[^.,]*', '', v)
            d[slot] = v.rstrip() + ' ' + add
        j.write_text(json.dumps(d, ensure_ascii=False, indent=2))
        print('sửa', j)


def stand(k, run):
    st = S.SET151[k]
    sd = S.stand_dir(k)
    d = sd / 'darkbase'
    d.mkdir(exist_ok=True)
    shutil.copy(sd / f'codex_{SRC[k]}.png', d / 'grid_in.png')
    (d / 'grid_prompt.txt').write_text(PROMPT.format(name=st['name'], main=MAIN[k], dark=DARK[k], gems=GEMS[k], hair=HAIR))
    subprocess.run([str(S.AI.parent / 'codex_run.sh'), str(d.relative_to(S.AI)), str(run)], check=True)
    out = d / f'codex_{run}.png'
    if out.exists():
        n = max(int(p.stem.split('_')[1]) for p in sd.glob('codex_*.png')) + 1
        shutil.copy(out, sd / f'codex_{n}.png')
        print('ok', k, '->', sd / f'codex_{n}.png', 'N =', n)


if __name__ == '__main__':
    if sys.argv[1] == 'text':
        for k in sys.argv[2:]:
            text(k)
    else:
        stand(sys.argv[2], int(sys.argv[3]))
