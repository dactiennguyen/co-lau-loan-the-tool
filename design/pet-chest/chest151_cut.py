"""Icon Bảo rương 151 (825–828 -> i443–i446) vẽ bằng Codex, sửa dần từ Xích Long i327; thu nhỏ như rương cánh
(wing_cut: mép làm ở khổ lớn, thu một lần, viền nâu sẫm như i327).

    /opt/homebrew/bin/python3.13 design/pet-chest/chest151_cut.py prep     ai/<rương>/r2/ (ảnh vào = i327, prompt)
    design/pet-chest/run.sh <rương>/r2 <lần>                               -> ai/<rương>/r2/codex_<lần>.png
    ... prep3 (r3/ từ r2/codex_1), prep4 (r4/, r4g/ từ r3/codex_1 + ref.png = i325–i327)
    /opt/homebrew/bin/python3.13 design/pet-chest/chest151_cut.py board r4  ai/board_151_codex_r4.png (cạnh i325–i327, cỡ thật)
    /opt/homebrew/bin/python3.13 design/pet-chest/chest151_cut.py install   bản trong PICK -> items/i443–i446 + webp

Góp ý của chủ game 18/12, theo lượt:
1. Prompt chung có câu STYLE (vàng chạm, mây, lấp lánh, quầng sáng): "nhìn AI". Đã bỏ.
2. PROMPT: giữ y Xích Long, chỉ đổi màu tấm và hai vật trên nắp, cấm hoa văn. Chọn bản 1 cả 4, nhưng "màu giống nhau"
   (chung khung vàng, ở 96 px như một).
3. PROMPT3: đổi cả màu khung. Màu được duyệt, nhưng "rương cũ có phát sáng": lượt 2–3 cấm mọi thứ sáng nên mất ánh sáng
   trong lòng rương mà i325–i327 có; 4 rương cùng kiếm + mũ nên vẫn na ná.
4. PROMPT4: giữ màu, ánh sáng trong lòng rương theo ref.png, món riêng từng rương (r4) hoặc giữ kiếm + mũ (r4g). Đã chọn.
Repo chỉ giữ prompt mọi lượt và bản Codex đã chọn; ảnh vào, bản trung gian r2/r3 (cần cho prep3/prep4) và mọi
bản nháp ở /Volumes/D/TEST/costume-art-drafts/plus-chests-151/pet-chest/.
"""
import shutil
import subprocess
import sys

from PIL import Image, ImageDraw

import wing_cut as W

KEYS = {'ngan_phuong': 443, 'hoang_kim': 444, 'huyen_loi': 445, 'thien_long': 446}
PROMPT = """Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is the bag icon of the red "Xích Long" treasure chest from a 2D chibi mobile RPG, on a flat magenta #FF00FF background.

Redraw it as a sibling chest of the same set, "{name}". Keep EXACTLY the same drawing: same chest shape, size, angle and
position, the lid open the same way, the same gold frame bands and corner caps, the same simple keyhole lock plate, and
inside the same sword hilt and round shield with its gold emblem. Same number of parts, same outline thickness, same
simple shading as the original (each part a mid tone, a darker shadow side and one small soft highlight).

Change ONLY these things: {change}

Do NOT add anything else: no patterns or engravings on the panels, no cloud or scroll ornaments, no gems, no extra
plates, no sparkles, no stars, no light rays, no glow around the chest, no particles. Colours must look like the original
icon: clean and fresh but not neon, not glossy plastic, no hard white shine lines. Keep the gold of the frame exactly the
gold of the original. Keep the flat magenta #FF00FF background everywhere outside the chest; no frame, no box, no ground
shadow, no text.
"""
CHANGE = {
    'ngan_phuong': 'the red panels of the box and the inside of the lid become clean silver-white (white #F2F6FA, light '
                   'steel #DBE7EE, shaded with steel grey #8F9AA7); the two horn crests on the back corners of the lid '
                   'become two small silver-white bird wings of the same size and place; the round shield inside becomes '
                   'silver-white with the same gold emblem.',
    'hoang_kim': 'the red panels of the box and the inside of the lid become warm orange-gold (#F0A13A, shaded #C8742A, '
                 'clearly more orange than the pale yellow-gold frame so the frame still reads); the two horn crests '
                 'become a little taller and curl more, still gold; the round shield inside stays red with the gold emblem.',
    'huyen_loi': 'the red panels of the box and the inside of the lid become deep steel blue (#3F75C2, shaded #24467E, '
                 'lit #67A9DC), a BLUE, not purple or violet; the two horn crests become two gold zig-zag lightning '
                 'bolts of the same size and place; the round shield inside becomes steel blue with the gold emblem.',
    'thien_long': 'the red panels of the box and the inside of the lid become jade green (#3E9A48, shaded #24683A, lit '
                  '#8AD647); the two horn crests become two gold branching dragon antlers of the same size and place; '
                  'the round shield inside becomes jade green with the gold emblem.',
}
# Lượt 3 (18/12): người dùng chọn bản r2/1 cả 4 nhưng "mấy cái màu giống nhau": chung khung vàng Xích Long nên ở 96 px
# nhìn như nhau. Sửa từ r2/codex_1.png, đổi cả màu khung, mỗi rương một bộ màu.
PROMPT3 = """Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is the bag icon of a treasure chest from a 2D chibi mobile RPG, on a flat magenta #FF00FF background. It is
"{name}", one chest of a set; the problem is that every chest of the set has the same gold frame, so they all look the
same at small size.

Keep EXACTLY the same drawing: same shape, size, angle, position, the same parts (lid, frame bands, corner caps, the two
crests on the lid, the keyhole lock plate, the sword hilt and round shield inside), same outline thickness, same simple
shading (each part a mid tone, a darker shadow side and one small soft highlight).

Recolour it: {change}

Do NOT add anything: no patterns or engravings, no ornaments, no gems, no sparkles, no stars, no light rays, no glow, no
particles. Clean fresh colours, not neon, not glossy plastic, no hard white shine lines. The outline stays a dark warm
brown. Keep the flat magenta #FF00FF background everywhere outside the chest; no frame, no box, no ground shadow, no text.
"""
CHANGE3 = {
    'ngan_phuong': 'the whole FRAME (bands, corner caps, lid rim, lock plate, the emblem on the shield) becomes bright '
                   'polished SILVER (#E4ECF2 lit, #A9B6C3 mid, #6F7C8C shadow) instead of gold; the panels stay pearl '
                   'white (#F2F6FA, shaded #CFDCE6); the two wing crests stay silver-white. Only the sword hilt keeps a '
                   'little warm colour. Overall the chest reads WHITE-SILVER, clearly lighter than a grey steel chest.',
    'hoang_kim': 'the whole FRAME becomes a deep rich bronze-gold (#D99A2B lit, #B06A1E mid, #7A4214 shadow), darker '
                 'and more orange than before; the panels and the inside of the lid become a strong bright ORANGE '
                 '(#F07D1E, shaded #C2551A); the two horn crests follow the frame colour. Overall the chest reads ORANGE.',
    'huyen_loi': 'the whole FRAME (bands, corner caps, lid rim, lock plate, the two lightning-bolt crests, the emblem on '
                 'the shield) becomes cool SILVER-BLUE steel (#D6E4F0 lit, #93AECB mid, #5A7396 shadow) instead of gold; '
                 'the panels and the inside of the lid become deep NIGHT BLUE (#2A4C9A, shaded #18295E, lit #3F75C2). '
                 'Overall the chest reads DARK BLUE with silver.',
    'thien_long': 'keep the gold frame and the gold antler crests as they are; the panels, the inside of the lid and the '
                  'shield become a deeper, richer jade GREEN (#2F8A3E, shaded #1B5A2C, lit #5FB64E) so the green '
                  'covers as much as possible and reads first. Overall the chest reads GREEN with gold.',
}
# Lượt 4 (18/12): màu lượt 3 được duyệt, nhưng "rương cũ có phát sáng" (lượt 2–3 cấm mọi thứ sáng, mất luôn ánh sáng
# trong lòng rương của i325–i327) và 4 rương giống nhau (cùng kiếm + mũ). Sửa từ r3/codex_1.png, ref.png = 3 rương gốc.
# r4: món trồi lên riêng từng rương + ánh sáng; r4g: giữ kiếm + mũ, chỉ thêm ánh sáng.
PROMPT4 = """Use the image generation tool in EDIT mode on grid_in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it).

grid_in.png is the bag icon of "{name}", a treasure chest from a 2D chibi mobile RPG, on a flat magenta #FF00FF
background. ref.png shows three ORIGINAL chests of the same game (grey, purple, red-gold) at a larger size: use it only as
the reference for how the light is painted, do not copy their colours or parts.

Keep the chest of grid_in.png: the same chest shape, size, angle and position, the lid open the same way, the same frame
bands, corner caps, lock plate and the two crests on the lid, and EXACTLY the same colours of the frame and panels (they
are approved). Same dark warm brown outline, same thickness.

1. Light from inside, exactly like the originals in ref.png: the open chest is full of soft {light}. The inside of
the chest and the underside of the lid get a smooth gradient from that light colour near the opening to the panel colour
at the edges; the item(s) rising out of the chest are back-lit by it (a soft bright halo of that colour right behind them,
inside the chest's opening only). This is the only glow: it stays inside the chest silhouette, no rays, no beams, no
sparkles, no stars, no particles, nothing outside the chest.
2. {items}
3. Shading like the originals: each part a mid tone, a soft darker shadow side, a smooth gradient and one small soft
highlight. A rich, finished, premium look, a little more polished than the originals, but clean.

Do NOT add anything else: no patterns or engravings on the panels, no cloud or scroll ornaments, no gems, no extra plates,
no text. Clean fresh colours, not neon, not glossy plastic, no hard white shine lines. Keep the flat magenta #FF00FF
background everywhere outside the chest; no frame, no box, no ground shadow.
"""
LIGHT4 = {
    'ngan_phuong': 'cool white light with a faint icy cyan tint (#FFFFFF to #CDEFFF)',
    'hoang_kim': 'warm golden yellow light (#FFF4B8 to #FFD15A)',
    'huyen_loi': 'pale electric blue-white light (#F4FAFF to #9FD0FF)',
    'thien_long': 'warm pale gold-green light (#FBFFD8 to #C8EE7A)',
}
ITEMS4 = {
    'ngan_phuong': 'Replace the sword with a tall silver-white straight sword whose guard is a pair of small white bird '
                   'wings; it leans out of the chest at the same place, its blade rising clearly higher above the rim. '
                   'Keep the round helmet/shield beside it.',
    'hoang_kim': 'Replace the sword with a heavy golden broad glaive (a wide curved single-edged blade on a short red '
                 'handle with a gold collar); it leans out of the chest at the same place, the wide blade rising '
                 'clearly higher above the rim. Keep the round helmet/shield beside it.',
    'huyen_loi': 'Replace the sword with a sword whose pale steel-blue blade is shaped like a zig-zag lightning bolt, '
                 'silver guard; it leans out of the chest at the same place, rising clearly higher above the rim. Keep '
                 'the round helmet/shield beside it.',
    'thien_long': 'Replace the sword with a gold spear whose blade comes out of a small gold dragon head (simple, chibi, '
                  'no fine scales), plain green shaft, no tassel; it leans out of the chest at the same place, the spearhead '
                  'rising clearly higher above the rim. Keep the round helmet/shield beside it.',
}
ITEMS4G = 'Keep the sword hilt and the round helmet/shield inside exactly as they are (same parts, same colours).'
NAME = {'ngan_phuong': 'Ngân Phượng', 'hoang_kim': 'Hoàng Kim', 'huyen_loi': 'Huyền Lôi', 'thien_long': 'Thiên Long'}

# Bản người dùng chọn cho từng rương (thư mục lượt/số lần chạy Codex), 18/12 lượt 4.
PICK = {'ngan_phuong': 'r4g/1', 'hoang_kim': 'r4g/1', 'huyen_loi': 'r4/2', 'thien_long': 'r4/2'}
# Soát "nhìn AI" sau khi chọn (18/12): Ngân Phượng r4/1 (cánh ở chắn kiếm) vụn ở 96 px -> r4g/1; ánh sáng trong lòng
# Thiên Long vàng chanh và rộng gấp 4 i327, Huyền Lôi quầng lam hơi neon -> dịu bằng glow() thay vì vẽ lại.
# Vùng sáng (L > lmin) có sắc trong [hlo, hhi] (độ Lab): độ rực × cmul, độ sáng vượt lmin × lk, sắc kéo về hto theo hk.
TAME = {'thien_long': dict(lmin=76, hlo=97, hhi=135, hto=90, hk=0.5, cmul=0.6, lk=0.75),
        'huyen_loi': dict(lmin=62, hlo=200, hhi=300, hto=265, hk=0.0, cmul=0.65, lk=0.85)}
# Viền như i327 (nâu đỏ sẫm); own = viền Codex vẽ sẵn ở khổ 1024.
BASE = dict(ink=(80, 36, 18), line=1.7, own=8, colour=0.95, sharp=0.3)
OWN = {}   # viền nâu như cả 3 rương gốc (18/12: viền lam/lục sẫm nhìn thô)


def grid_in():
    """i327 trên nền hồng 512, món phóng 4 lần ở (64, 64), như chest_icon.make_in."""
    import chest_icon as C   # nạp gear_art (sys.path)
    ic, m = C.G.content(327, 'ruong')
    c = Image.new('RGBA', (96, 96), C.G.MAG)
    c.paste(ic, (0, 0), m)
    g = Image.new('RGBA', (512, 512), C.G.MAG)
    g.paste(c.resize((384, 384), Image.LANCZOS), (64, 64))
    return g


def prep():
    g = grid_in()
    for key in KEYS:
        d = W.HERE / 'ai' / key / 'r2'
        d.mkdir(parents=True, exist_ok=True)
        g.save(d / 'grid_in.png')
        (d / 'grid_prompt.txt').write_text(PROMPT.format(name=NAME[key] + ' Bảo Rương', change=CHANGE[key]))
    print('ok')


def prep3():
    for key in KEYS:
        d = W.HERE / 'ai' / key / 'r3'
        d.mkdir(parents=True, exist_ok=True)
        shutil.copy(W.HERE / 'ai' / key / 'r2' / 'codex_1.png', d / 'grid_in.png')
        (d / 'grid_prompt.txt').write_text(PROMPT3.format(name=NAME[key] + ' Bảo Rương', change=CHANGE3[key]))
    print('ok')


def prep4():
    refs = [Image.open(W.ITEMS / f'i{n}.png').convert('RGBA') for n in (325, 326, 327)]
    ref = Image.new('RGBA', (3 * 400, 400), (255, 0, 255, 255))
    for i, im in enumerate(refs):
        big = im.resize((384, 384), Image.LANCZOS)
        ref.alpha_composite(big, (i * 400 + 8, 8))
    for key in KEYS:
        for sub, items in (('r4', ITEMS4[key]), ('r4g', ITEMS4G)):
            d = W.HERE / 'ai' / key / sub
            d.mkdir(parents=True, exist_ok=True)
            shutil.copy(W.HERE / 'ai' / key / 'r3' / 'codex_1.png', d / 'grid_in.png')
            ref.convert('RGB').save(d / 'ref.png')
            (d / 'grid_prompt.txt').write_text(PROMPT4.format(name=NAME[key] + ' Bảo Rương', light=LIGHT4[key],
                                                              items=items))
    print('ok')


def glow(im, lmin, hlo, hhi, hto, hk, cmul, lk):
    import numpy as np
    from skimage import color
    a = np.asarray(im).astype(float)
    lab = color.rgb2lab(a[..., :3] / 255)
    L = lab[..., 0]
    C = np.hypot(lab[..., 1], lab[..., 2])
    H = np.degrees(np.arctan2(lab[..., 2], lab[..., 1])) % 360
    g = np.clip((L - lmin) / 6, 0, 1) * np.clip(np.minimum(H - hlo, hhi - H) / 4, 0, 1) * (a[..., 3] > 0)
    L = L - (L - lmin).clip(0) * g * (1 - lk)
    C = C * (1 - g * (1 - cmul))
    H = np.radians(H + (hto - H) * g * hk)
    a[..., :3] = color.lab2rgb(np.stack([L, C * np.cos(H), C * np.sin(H)], -1)) * 255
    return Image.fromarray(a.round().clip(0, 255).astype('uint8'), 'RGBA')


def icon(key, run, sub='', tame=True):
    W.CHEST[0] = dict(BASE, **OWN.get(key, {}), src=f'{key}/{sub}codex_{run}.png')
    chest = W.cut(0)
    if tame and key in TAME:
        chest = glow(chest, **TAME[key])
    ic = W.image(W.card('xam')).convert('RGBA')
    ic.alpha_composite(chest)
    return ic


def board(rnd=''):
    sub = f'{rnd}/' if rnd else ''
    refs = [Image.open(W.ITEMS / f'i{n}.png').convert('RGBA') for n in (325, 326, 327)]
    rows = []
    for key in KEYS:
        runs = sorted(int(p.stem.split('_')[1]) for p in (W.HERE / 'ai' / key / sub).glob('codex_*.png'))
        rows.append([(f'{key} {sub}{r}', icon(key, r, sub)) for r in runs])
    cols = 3 + max(len(r) for r in rows)
    B = Image.new('RGBA', (cols * 300 + 20, len(rows) * 330 + 240), (225, 235, 245, 255))
    d = ImageDraw.Draw(B)
    for r, row in enumerate(rows):
        for c, (label, im) in enumerate([(f'goc i{n}', x) for n, x in zip((325, 326, 327), refs)] + row):
            B.alpha_composite(im.resize((288, 288), Image.NEAREST), (c * 300 + 6, r * 330 + 26))
            d.text((c * 300 + 8, r * 330 + 6), label, fill=(0, 0, 0, 255))
    # cỡ thật: mỗi hàng 3 rương gốc rồi các bản của một rương
    y = len(rows) * 330 + 20
    for r, row in enumerate(rows):
        x = 10 + (r % 2) * (cols * 150)
        yy = y + (r // 2) * 104
        for im in refs + [t for _, t in row]:
            B.alpha_composite(im, (x, yy))
            x += 100
    out = W.HERE / 'ai' / f"board_151_codex{'_' + rnd if rnd else ''}.png"
    B.save(out, dpi=(144, 144))
    print(out)


def install():
    for key, run in PICK.items():
        p = W.ITEMS / f'i{KEYS[key]}.png'
        sub, _, n = str(run).rpartition('/')
        icon(key, n, sub + '/' if sub else '').save(p)
        subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(p), '-o',
                        str(W.ROOT / 'data' / 'icons' / f'i{KEYS[key]}.webp')], check=True)
        print('ok', key, run, p.name)


if __name__ == '__main__':
    {'prep': prep, 'prep3': prep3, 'prep4': prep4, 'board': board, 'install': install}[sys.argv[1]](*sys.argv[2:])
