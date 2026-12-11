"""Icon Rương Thú Cưng (744) và Rương Thần Thú (745): Codex sửa từ icon bảo rương gốc i326, đặt lên khung rương.

    /usr/bin/python3 design/pet-chest/chest_icon.py in            ai/<rương>/grid_in.png + grid_prompt.txt
    design/pet-chest/run.sh <rương> <lần>                          -> ai/<rương>/codex_<lần>.png
    /usr/bin/python3 design/pet-chest/chest_icon.py cut <lần>...  -> ai/<rương>/<lần>.png + ai/board_<lần...>.png
    /usr/bin/python3 design/pet-chest/chest_icon.py install       bản đã chọn (PICK) -> items/i406, i407 .png + .meta,
                                                                   data/icons/*.webp, ItemArt.asset

Người dùng chọn 11/12: bản 3 cả hai rương. Duyệt bằng bảng phóng NEAREST: bảng LANCZOS ×3 trông mờ (người dùng chê).

Khung ô trống lấy từ 4 icon rương gốc i324–i327 (cùng khung xám nhạt) bằng gear_art.frame_empty.
"""
import hashlib
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(ROOT / 'design' / 'gear-art'))
import gear_art as G  # noqa: E402

G.FRAME_GROUPS['ruong'] = (324, 325, 326, 327)
BASE = 326
STYLE = (ROOT / '.claude' / 'skills' / 'art-style' / 'style_prompt.txt').read_text().strip()

CHESTS = {
    'thu_cung': ('Rương Thú Cưng', 744,
                 'a cheerful PET chest. Main colour: fresh jade green / teal wood panels with polished gold trim and gold '
                 'corner caps. The round gold lock plate on the front is shaped like a big cute paw print. Inside the '
                 'open chest, instead of a weapon, a soft pink cushion with one glowing round pastel orb showing a '
                 'small gold paw print, and two tiny hearts floating above it. Friendly, cute, not scary.'),
    'than_thu': ('Rương Thần Thú', 745,
                 'a majestic DIVINE BEAST chest. Main colour: deep royal sapphire blue panels with rich polished gold trim. '
                 'On top of the lid a small gold dragon head crest; the front lock plate is a gold phoenix-feather '
                 'medallion. Inside the open chest, instead of a weapon, a large glowing jade-green dragon pearl held by '
                 'a gold dragon claw, with a few gold sparkles. Precious and legendary but clean and readable.'),
}

PROMPT = """Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is the bag icon of a treasure chest from a 2D chibi mobile RPG, on a flat magenta #FF00FF background.

Redraw it as the bag icon of a NEW chest, "{name}": {desc}

Keep the same chest shape, size, angle and position as the original, lid open the same way, filling the same area, with
about as many parts, plates, bevels and ornaments as the original so it matches the other chest icons of the game. Every
part is a clear readable shape at 96 px (no tiny filigree, no dense patterns).

{style}

Keep the flat magenta #FF00FF background everywhere outside the chest; no frame, no box, no ground shadow, no text.
"""


PICK = {'thu_cung': 3, 'than_thu': 3}
ICON = {'thu_cung': 406, 'than_thu': 407}


def install():
    """Chép bản đã chọn thành icon túi i406, i407; .meta chép từ i405, GUID = md5('cllt-pet-chest-<tên file>'); thêm vào
    cuối ItemArt.asset (danh sách theo số icon, i405 đang là cuối) và webp cho admin."""
    art = ROOT / 'games' / 'Assets' / 'Games' / 'Content' / 'ItemArt.asset'
    lines = art.read_text().split('\n')
    end = next(i for i, ln in enumerate(lines) if ln.startswith('  catalog:'))
    meta = (G.ITEMS / 'i405.png.meta').read_text().split('\n')
    add = []
    for key, n in sorted(ICON.items(), key=lambda kv: kv[1]):
        dst = G.ITEMS / f'i{n}.png'
        Image.open(HERE / 'ai' / key / f'{PICK[key]}.png').convert('RGBA').save(dst)
        g = hashlib.md5(f'cllt-pet-chest-{dst.name}'.encode()).hexdigest()
        (G.ITEMS / f'i{n}.png.meta').write_text('\n'.join(f'guid: {g}' if ln.startswith('guid: ') else ln for ln in meta))
        add.append(f'  - {{fileID: 21300000, guid: {g}, type: 3}}')
        subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(dst), '-o',
                        str(ROOT / 'data' / 'icons' / f'i{n}.webp')], check=True)
    count = sum(1 for ln in lines[:end] if ln.startswith('  - {fileID: 21300000'))
    assert count == min(ICON.values()), f'ItemArt có {count} icon, cần {min(ICON.values())}'
    art.write_text('\n'.join(lines[:end] + add + lines[end:]))
    print('ok', ICON)


def make_in():
    ic, m = G.content(BASE, 'ruong')
    c = Image.new('RGBA', (96, 96), G.MAG)
    c.paste(ic, (0, 0), m)
    g = Image.new('RGBA', (512, 512), G.MAG)
    g.paste(c.resize((384, 384), Image.LANCZOS), (64, 64))
    for key, (name, _, desc) in CHESTS.items():
        d = HERE / 'ai' / key
        d.mkdir(parents=True, exist_ok=True)
        g.save(d / 'grid_in.png')
        (d / 'grid_prompt.txt').write_text(PROMPT.format(name=name, desc=desc, style=STYLE))
    print('ok', [str(HERE / 'ai' / k) for k in CHESTS])


def cut(runs):
    _, om = G.content(BASE, 'ruong')
    obox = om.getbbox()
    frame = G.frame('ruong')
    refs = [Image.open(G.ITEMS / f'i{n}.png').convert('RGBA') for n in (325, 326, 327)]
    rows = []
    for key in CHESTS:
        row = []
        for run in runs:
            f = HERE / 'ai' / key / f'codex_{run}.png'
            if not f.exists():
                continue
            keyed = G.big_parts(G.W.P.key(Image.open(f).convert('RGBA')))
            part = keyed.crop(keyed.getchannel('A').point(lambda v: 255 if v > 128 else 0).getbbox())
            k = max(obox[2] - obox[0], obox[3] - obox[1]) / max(part.size)
            w, h = round(part.width * k), round(part.height * k)
            small = G.W.clean_edge(part.resize((w, h), Image.BOX), blur=0.5, lo=40, hi=220)
            ic = frame.copy()
            mx, my = (obox[0] + obox[2]) / 2, (obox[1] + obox[3]) / 2
            ic.alpha_composite(small, (round(mx - w / 2), round(my - h / 2)))
            ic.save(HERE / 'ai' / key / f'{run}.png')
            row.append((f'{key} {run}', ic))
        rows.append(row)
    cols = max(len(r) for r in rows) + 3
    B = Image.new('RGBA', (cols * 300 + 20, len(rows) * 330 + 130), (255, 255, 255, 255))
    dr = ImageDraw.Draw(B)
    for r, row in enumerate(rows):
        for c, (label, t) in enumerate([(f'goc i{n}', x) for n, x in zip((325, 326, 327), refs)] + row):
            B.alpha_composite(t.resize((288, 288), Image.LANCZOS), (c * 300, r * 330 + 24))
            dr.text((c * 300 + 4, r * 330 + 4), label, fill=(0, 0, 0, 255), font=G.FONT)
    # hàng cuối: cỡ thật 96 px cạnh nhau
    x = 10
    for row in rows:
        for _, t in row:
            B.alpha_composite(t, (x, len(rows) * 330 + 20))
            x += 104
    out = HERE / 'ai' / f"board_{'_'.join(map(str, runs))}.png"
    B.save(out, dpi=(144, 144))
    print(out)


if __name__ == '__main__':
    if sys.argv[1] == 'in':
        make_in()
    elif sys.argv[1] == 'install':
        install()
    else:
        cut(sys.argv[2:])
