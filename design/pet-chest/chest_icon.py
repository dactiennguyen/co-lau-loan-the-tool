"""Icon Rương Thú Cưng (744), Rương Thần Thú (745), Rương Phi Vũ (746), Rương Thiên Dực (747): Codex sửa từ icon bảo
rương gốc i326, đặt lên khung rương.

    /usr/bin/python3 design/pet-chest/chest_icon.py in [rương...]  ai/<rương>/grid_in.png + grid_prompt.txt (mặc định: tất cả)
    design/pet-chest/run.sh <rương> <lần>                          -> ai/<rương>/codex_<lần>.png
    /usr/bin/python3 design/pet-chest/chest_icon.py cut <lần>...  -> ai/<rương>/<lần>.png + ai/board_<lần...>.png
    /usr/bin/python3 design/pet-chest/chest_icon.py cut <lần>... --only <rương>,<rương>   chỉ vài rương
    (lượt vẽ lại: rương = phi_vu/r2, thư mục ai/phi_vu/r2 có grid_in + grid_prompt viết tay; PICK = 'r2/<lần>')
    /usr/bin/python3 design/pet-chest/chest_icon.py install <rương>...  bản đã chọn (PICK) -> items/i<n> .png + .meta,
                                                                   data/icons/*.webp, ItemArt.asset

Người dùng chọn 11/12: bản 3 cả hai rương. 12/12: Thiên Dực bản 2; Phi Vũ lượt 1 nhạt màu nên ở 96 px nhìn mờ, vẽ lại
lượt 2 (ai/phi_vu/r2: sửa từ bản 1, tím đậm hơn, lòng rương tối, viền dày). Duyệt bằng bảng phóng NEAREST: bảng LANCZOS ×3 trông mờ (người dùng chê).

16/12: hai icon rương cánh trong game do wing_cut.py cắt lại (bản ở đây răng cưa, màu nhựa): đừng `install` phi_vu, thien_duc ở file này.

Khung ô trống lấy từ 4 icon rương gốc i324–i327 (cùng khung xám nhạt) bằng gear_art.frame_empty.
"""
import hashlib
import subprocess
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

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
    'phi_vu': ('Rương Phi Vũ', 746,
               'a WING chest. Main colour: soft lavender / light violet wood panels with pearl-white bevels and polished '
               'gold trim and gold corner caps. A pair of small clean white feathered wings rises from the two back '
               'corners of the chest, folded upward close to the chest (three layers of rounded feathers, white to pale '
               'lavender tips), staying inside the original icon area; make the chest a little smaller if needed so the '
               'wings fit. The round gold lock plate on the front is a single gold feather emblem. Inside the open '
               'chest, instead of a weapon, one big glowing white feather with a soft lavender glow and two small '
               'sparkles. Light, airy, friendly.'),
    'thien_duc': ('Rương Thiên Dực', 747,
                  'a majestic CELESTIAL WING chest. Main colour: rich crimson red panels with heavy polished gold trim '
                  'and gold corner caps. A pair of grand golden phoenix wings (gold feathers turning to orange-flame '
                  'tips, three layers) rises from the two back corners and curves up around the open lid like a crown, '
                  'staying inside the original icon area; make the chest a little smaller if needed so the wings fit. '
                  'The front lock plate is a gold sun medallion with a red gem. Inside the open chest, instead of a '
                  'weapon, a glowing golden sun orb with flame-feather rays and a few gold sparkles. Precious and '
                  'legendary but clean and readable.'),
    # Bảo rương đồ cấp 151 +17 … +20 (825–828, project đặt 18/12): cùng dáng Bảo Rương gốc (kiếm + mũ giáp trong lòng),
    # sang dần theo số +.
    'ngan_phuong': ('Ngân Phượng Bảo Rương', 825,
                    'a GEAR treasure chest one rank above the red-gold chest. Main colour: clean bright silver-white '
                    'steel panels (cool white, light steel grey shading) with polished gold trim and gold corner caps. '
                    'A small pair of silver phoenix wing crests on the two back corners of the lid, kept close to the '
                    'lid. Front lock plate: a gold phoenix-feather medallion. Inside the open chest, like the original: '
                    'a sword hilt and a round helmet/shield in silver and gold, with a soft white glow. Clean and readable.'),
    'hoang_kim': ('Hoàng Kim Bảo Rương', 826,
                  'a GEAR treasure chest two ranks above the red-gold chest. Main colour: rich warm solid GOLD all over '
                  '(gold panels, darker orange-gold bevels, bright yellow-gold highlights) with a few deep red gem '
                  'accents. Short gold horn crests on the two back corners of the lid like the original red chest but '
                  'bigger. Front lock plate: a red gem in a gold sun medallion. Inside the open chest: a sword hilt and '
                  'a round helmet/shield in gold and red, with a warm golden glow. Clean and readable.'),
    'huyen_loi': ('Huyền Lôi Bảo Rương', 827,
                  'a GEAR treasure chest three ranks above the red-gold chest, themed on THUNDER. Main colour: deep '
                  'dark violet / indigo-purple panels with polished gold trim and gold corner caps. Two small gold '
                  'lightning-bolt crests stand on the two back corners of the lid. Front lock plate: a gold medallion '
                  'with a violet lightning bolt. Inside the open chest: a sword hilt and a round helmet/shield in '
                  'violet and gold, with a bright blue-violet glow and two short crisp lightning sparks. Clean and readable.'),
    'thien_long': ('Thiên Long Bảo Rương', 828,
                   'the HIGHEST GEAR treasure chest, four ranks above the red-gold chest, themed on a CELESTIAL DRAGON. '
                   'Main colour: rich jade green panels with heavy polished gold trim and gold corner caps. A gold '
                   'dragon head crest with two horns on top of the lid front, and two small gold dragon horns on the '
                   'back corners. Front lock plate: a gold dragon-claw medallion holding a white pearl. Inside the open '
                   'chest: a sword hilt and a round helmet/shield in gold and jade, with a strong golden glow and a few '
                   'gold sparkles. Precious and legendary but clean and readable.'),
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


PICK = {'thu_cung': 3, 'than_thu': 3, 'phi_vu': 'r2/1', 'thien_duc': 2,
        # 18/12: Codex không chạy được (proxy tắt), icon tạm = đổi màu i327 bằng recolor_151.py
        'ngan_phuong': 'recolor', 'hoang_kim': 'recolor', 'huyen_loi': 'recolor', 'thien_long': 'recolor'}
# Rương cánh: người dùng chê bản BOX + mép mờ 0,5 px "hơi mờ" (12/12) -> thu bằng LANCZOS, làm nét màu (UnsharpMask),
# mép mờ ít hơn. Hai rương thú giữ cách cũ (đã cài, người dùng ưng).
SHARP = {'phi_vu', 'thien_duc'}
ICON = {'thu_cung': 406, 'than_thu': 407, 'phi_vu': 408, 'thien_duc': 409,
        'ngan_phuong': 443, 'hoang_kim': 444, 'huyen_loi': 445, 'thien_long': 446}


def install(keys):
    """Chép bản đã chọn của `keys` thành icon túi (ICON); .meta chép từ i405, GUID = md5('cllt-pet-chest-<tên file>'); thêm vào
    cuối ItemArt.asset (danh sách theo số icon, phải nối tiếp icon cuối) và webp cho admin."""
    icons = {k: ICON[k] for k in keys}
    art = ROOT / 'games' / 'Assets' / 'Games' / 'Content' / 'ItemArt.asset'
    lines = art.read_text().split('\n')
    end = next(i for i, ln in enumerate(lines) if ln.startswith('  catalog:'))
    meta = (G.ITEMS / 'i405.png.meta').read_text().split('\n')
    add = []
    for key, n in sorted(icons.items(), key=lambda kv: kv[1]):
        dst = G.ITEMS / f'i{n}.png'
        Image.open(HERE / 'ai' / key / f'{PICK[key]}.png').convert('RGBA').save(dst)
        g = hashlib.md5(f'cllt-pet-chest-{dst.name}'.encode()).hexdigest()
        (G.ITEMS / f'i{n}.png.meta').write_text('\n'.join(f'guid: {g}' if ln.startswith('guid: ') else ln for ln in meta))
        add.append(f'  - {{fileID: 21300000, guid: {g}, type: 3}}')
        subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(dst), '-o',
                        str(ROOT / 'data' / 'icons' / f'i{n}.webp')], check=True)
    count = sum(1 for ln in lines[:end] if ln.startswith('  - {fileID: '))   # cả ô trống {fileID: 0}: danh sách theo số icon
    assert count == min(icons.values()), f'ItemArt có {count} icon, cần {min(icons.values())}'
    art.write_text('\n'.join(lines[:end] + add + lines[end:]))
    print('ok', icons)


def make_in(keys):
    ic, m = G.content(BASE, 'ruong')
    c = Image.new('RGBA', (96, 96), G.MAG)
    c.paste(ic, (0, 0), m)
    g = Image.new('RGBA', (512, 512), G.MAG)
    g.paste(c.resize((384, 384), Image.LANCZOS), (64, 64))
    for key in keys:
        name, _, desc = CHESTS[key]
        d = HERE / 'ai' / key
        d.mkdir(parents=True, exist_ok=True)
        g.save(d / 'grid_in.png')
        (d / 'grid_prompt.txt').write_text(PROMPT.format(name=name, desc=desc, style=STYLE))
    print('ok', [str(HERE / 'ai' / k) for k in keys])


def shrink(part, w, h, sharp):
    if not sharp:
        return G.W.clean_edge(part.resize((w, h), Image.BOX), blur=0.5, lo=40, hi=220)
    small = part.resize((w, h), Image.LANCZOS)
    a = small.getchannel('A')
    small = small.convert('RGB').filter(ImageFilter.UnsharpMask(radius=1.2, percent=90, threshold=1)).convert('RGBA')
    small.putalpha(a)
    return G.W.clean_edge(small, blur=0.35, lo=50, hi=210)


def flood_key(im):
    """Tách nền magenta như G.W.P.key nhưng chỉ ở nền nối với mép ảnh (+ dải 3 px quanh nó để mép mềm): thân tím của
    Phi Vũ lượt 2 gần magenta, key theo màu ăn mất cả mảng tím (12/12)."""
    keyed = G.W.P.key(im.copy())
    near = Image.new('L', im.size, 0)
    src, nm = im.load(), near.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, _ = src[x, y]
            if (255 - r) ** 2 + g ** 2 + (255 - b) ** 2 <= 100 ** 2:
                nm[x, y] = 128
    for xy in ((0, 0), (im.width - 1, 0), (0, im.height - 1), (im.width - 1, im.height - 1)):
        if nm[xy] == 128:
            ImageDraw.floodfill(near, xy, 255)
    bg = near.point(lambda v: 255 if v == 255 else 0).filter(ImageFilter.MaxFilter(7))
    return Image.composite(keyed, im, bg)


def cut(runs, keys):
    _, om = G.content(BASE, 'ruong')
    obox = om.getbbox()
    frame = G.frame('ruong')
    refs = [Image.open(G.ITEMS / f'i{n}.png').convert('RGBA') for n in (325, 326, 327)]
    rows = []
    for key in keys:
        row = []
        for run in runs:
            f = HERE / 'ai' / key / f'codex_{run}.png'
            if not f.exists():
                continue
            keyed = G.big_parts(flood_key(Image.open(f).convert('RGBA')))
            part = keyed.crop(keyed.getchannel('A').point(lambda v: 255 if v > 128 else 0).getbbox())
            k = max(obox[2] - obox[0], obox[3] - obox[1]) / max(part.size)
            w, h = round(part.width * k), round(part.height * k)
            small = shrink(part, w, h, key.split('/')[0] in SHARP)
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
            B.alpha_composite(t.resize((288, 288), Image.NEAREST), (c * 300, r * 330 + 24))
            dr.text((c * 300 + 4, r * 330 + 4), label, fill=(0, 0, 0, 255), font=G.FONT)
    # hàng cuối: cỡ thật 96 px cạnh nhau
    x = 10
    for row in rows:
        for _, t in row:
            B.alpha_composite(t, (x, len(rows) * 330 + 20))
            x += 104
    out = HERE / 'ai' / f"board_{'_'.join(keys).replace('/', '-')}_{'_'.join(map(str, runs))}.png"
    B.save(out, dpi=(144, 144))
    print(out)


if __name__ == '__main__':
    if sys.argv[1] == 'in':
        make_in(sys.argv[2:] or list(CHESTS))
    elif sys.argv[1] == 'install':
        install(sys.argv[2:] or list(PICK))
    else:
        args = sys.argv[2:]
        only = list(CHESTS)
        if '--only' in args:
            i = args.index('--only')
            only = args[i + 1].split(',')
            args = args[:i] + args[i + 2:]
        cut(args, only)
