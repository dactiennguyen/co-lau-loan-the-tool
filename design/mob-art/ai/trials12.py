"""Dáng đánh của 12 sứ quân Vượt Tháp: từ dáng đứng đã chọn (ai/trials_all/chon), mỗi vị một tấm 6 ô (đứng, vung, ra đòn, thu về, lao tới,
trúng đòn), dáng và nhịp theo người gốc 101060; đòn riêng theo vũ khí từng vị.

  python3 ai/trials12.py prep [khoá...]     ai/trials12/<khoá>/in.png, prompt.txt
  ai/trials12.sh <khoá>                     -> out.png
  python3 ai/trials12.py build [khoá...]    ai/trials12/<khoá>/out/<n>.png, <n+8>.png, .fx ; ai/trials12/xem/*.png
  python3 ai/trials12.py install            chép vào games/ + .meta + MapEntityArt.asset
"""
import copy
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent)); sys.path.insert(0, str(HERE))
import mob_build as B  # noqa: E402
import mob_sheets as M  # noqa: E402
from trials_all import PEOPLE, key_green  # noqa: E402

OUT = HERE / 'trials12'
BASE = 101060
CELL, K, GROUND = 512, 1.7, 470      # một ô; điểm ô mỗi điểm tấm; hàng đáy bóng trong ô
GREEN = (0, 255, 0)
POSES = [(0, 0), (1, 3), (1, 0), (1, 1), (2, 0), (3, 0)]   # (động tác, bước) của khuôn cho ô 1..6

# khoá: số tấm, tấm và lần của dáng đứng đã chọn, vũ khí, vung, ra đòn, vệt
BOSS = {
    'ngo_nhat_khanh': (103000, '1_1', 'long slim sabre', 'the sabre swung back high behind his head with both hands, ponytail flying',
        'a wide elegant downward slash with the sabre to the lower left', 'a clean crescent sky-blue and white slash trail'),
    'kieu_thuan': (103010, '1_1', 'staff with the orange gourd', 'leaning back, the gourd staff lifted high over his shoulder, cheeks puffed',
        'smashing the big gourd down to the lower left', 'a round teal swoosh with three teal medicine drops'),
    'kieu_cong_han': (103020, '1_1', 'crossbow', 'crossbow pulled back to his chest and aimed to the left, one eye squeezed, string drawn',
        'shooting: the crossbow thrust forward to the left, string released, body kicked back a little', 'three big arrows flying to the left out of the crossbow with short vermilion streaks'),
    'nguyen_thu_tiep': (103030, '2_2', 'round bronze shield and short spear', 'crouching behind the raised shield, spear drawn back',
        'bashing the big shield forward to the left with his whole body, the spear behind it', 'a bold ochre-yellow half-ring shock line in front of the shield'),
    'nguyen_khoan': (103040, '2_2', 'giant buffalo war horn', 'taking a huge breath, belly and cheeks puffed up, the horn lifted to his mouth, its wide end pointing left',
        'blowing the horn hard to the left, face red, eyes shut tight with effort', 'three bold curved orange sound-wave arcs coming out of the horn to the left'),
    'ly_khue': (103050, '2_2', 'crescent sickle', 'the sickle raised high behind him, body coiled like a snake, evil smile',
        'a low sweeping reap with the sickle to the left', 'a crimson crescent slash trail'),
    'pham_bach_ho': (103060, '3_2', 'broad double-edged sword', 'the broad sword raised high above his head with both hands, tiger pelt flying up',
        'a mighty overhead chop down to the left', 'a big white and ice-blue slash trail made of three parallel claw-like curves'),
    'nguyen_sieu': (103070, '3_2', 'round black bomb on a chain', 'swinging the bomb on its chain in the air above his head, crazy laugh',
        'hurling the bomb on its stretched chain to the lower left', 'an orange and yellow comic-style blast shape around the bomb with a few clean points'),
    'tran_lam': (103080, '4_2', 'three-pronged trident', 'the trident drawn far back with both hands, beard flowing',
        'a long straight thrust of the trident to the left', 'one clean curling turquoise water wave around the prongs'),
    'lu_duong': (103090, '3_2', 'big open iron war fan', 'spinning half around, the open fan raised high behind his shoulder, cloak flying',
        'sweeping the open fan across to the left', 'a violet curved gust trail with two pale-blue crescent blades'),
    'do_canh_thac': (103100, '4_2', 'gigantic one-edged broadsword', 'lifting the gigantic broadsword over his head with both hands, teeth clenched, stone shoulder guards raised',
        'slamming the gigantic broadsword down on the ground to the left', 'a heavy steel-blue slash trail and a few grey stone chips where it hits the ground'),
    'ngo_xuong_xi': (103110, '4_2', 'straight royal sword', 'the royal sword raised straight up in one hand, the other hand open forward, cape flying, commanding face',
        'a swift horizontal royal slash to the left', 'a wide golden slash trail with a violet inner edge'),
}

PROMPT = '''Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Keep the exact canvas: 3 columns by 2 rows of equal cells on flat pure green #00FF00.

in.png is a sprite sheet for a 2D chibi mobile game. The TOP-LEFT cell is the FINISHED character. Keep it exactly as it is: same drawing, size and place.

Every OTHER cell has a flat grey mannequin. It only marks WHERE the character stands, HOW BIG they are (head and body height), the ground line and the general lean of the body. Replace each mannequin with THE SAME character from the top-left cell in the pose described below. Remove the grey completely. Ignore the grey sword and grey slash shapes of the mannequin: the character uses only their own weapon, held in the way described below.

SAME CHARACTER in every cell, as frames of one animation by one artist: the same face, hair shape and colour, clothes, colours, body proportions (head with hair is HALF of the height), the same weapon ({weapon}) with the same shape, size and colours. Same line thickness, same shading as the top-left cell. The character always faces the viewer's LEFT. Exactly two arms and two legs; the hands really hold the weapon. The feet stand on the mannequin's ground line.

THE CELLS:
1 (top left): finished character, do not change.
2 (top middle): WIND-UP: {windup}. Fierce eyes wide open. No trail.
3 (top right): THE STRIKE: {strike}. Draw {trail}, solid clean shapes with a soft end, no glow, no particles. All of it stays inside this cell.
4 (bottom left): FOLLOW-THROUGH right after the strike: the weapon has passed its target and is low at the left, body still bent forward, no trail.
5 (bottom middle): DASH: running forward to the left, body leaning forward, both feet just off the ground, weapon trailing back, eyes open. The shadow stays on the ground line below.
6 (bottom right): HURT: thrown back to the right, eyes squeezed shut, mouth open in pain, weapon held loosely but not dropped.

Under the feet in every cell: one flat solid very dark ellipse shadow like in the top-left cell. Nothing touches the edge of its cell or enters the next cell; keep clear green around every figure, make the trail smaller if needed. NO text, NO grid lines, NO glow, NO smoke haze, NO extra characters, nothing bright green in the characters.
'''


def stand_hi(key):
    im = Image.open(HERE / 'trials_all' / 'chon' / f'{key}_hi.png').convert('RGBA')
    return im, PEOPLE[key][0]


def grey(f):
    px = f.load()
    for y in range(f.height):
        for x in range(f.width):
            r, g, b, a = px[x, y]
            if a:
                v = 35 if max(r, g, b) < 60 and y > f.height * .85 else 150
                px[x, y] = (v, v, v, 255 if a > 110 else 0)
    return f


def prep(keys):
    im, fx = M.load(BASE)
    for key in keys:
        d = OUT / key; d.mkdir(parents=True, exist_ok=True)
        c = Image.new('RGBA', (CELL * 3, CELL * 2), GREEN + (255,))
        hi, tall = stand_hi(key)
        k = tall * K / hi.height
        st = hi.resize((round(hi.width * k), round(hi.height * k)), Image.LANCZOS)
        for i, (a, s) in enumerate(POSES):
            ox, oy = (i % 3) * CELL, (i // 3) * CELL
            if i == 0:
                row = st.crop((0, st.height - 12, st.width, st.height)).getbbox()          # bóng: giữa ô như các ô sau
                x = max(6, CELL // 2 - (row[0] + row[2]) // 2)
                c.alpha_composite(st, (ox + min(x, CELL - st.width - 6), oy + GROUND - st.height))
                continue
            act = fx['acts'][a]
            big = max(1.0, tall / 184)
            f = grey(M.pose(im, fx, a, s))
            f = f.resize((round(f.width * K * big), round(f.height * K * big)), Image.LANCZOS)
            x = ox + (CELL - f.width) // 2
            crop = f.crop((max(0, ox - x), 0, min(f.width, ox - x + CELL), f.height))
            c.alpha_composite(crop, (max(ox, x), max(oy, oy + GROUND - f.height)), (0, max(0, f.height - GROUND)))
        c.convert('RGB').save(d / 'in.png')
        _, _, weapon, windup, strike, trail = BOSS[key]
        (d / 'prompt.txt').write_text(PROMPT.format(weapon=weapon, windup=windup, strike=strike, trail=trail))
        print(key)


SPILL = 80  # vệt chém được thò sang ô bên bấy nhiêu điểm


def cells(key):
    """6 ô của out.png đã bỏ nền, cỡ trong game, gốc toạ độ = giữa đáy hộp động tác: [(khung, x, y)]."""
    im = Image.open(OUT / key / 'out.png').convert('RGBA')
    if im.size != (CELL * 3, CELL * 2):
        print(f'  {key}: ảnh {im.size}, đưa về {CELL * 3}x{CELL * 2}')
        im = im.resize((CELL * 3, CELL * 2), Image.LANCZOS)
    im = key_green(im)
    # mỗi mảng rời thuộc về ô chứa phần lớn nó: vệt chém, mũi tên thò sang ô bên vẫn về đúng dáng của mình
    m = im.getchannel('A').point(lambda v: 255 if v > 60 else 0)
    parts = [Image.new('L', im.size) for _ in range(6)]
    while (at := m.tobytes().find(b'\xff')) >= 0:
        ImageDraw.floodfill(m, (at % im.width, at // im.width), 128)
        one = m.point(lambda v: 255 if v == 128 else 0)
        m.paste(0, (0, 0), one)
        area = [one.crop(((i % 3) * CELL, (i // 3) * CELL, (i % 3 + 1) * CELL, (i // 3 + 1) * CELL)).histogram()[255] for i in range(6)]
        parts[area.index(max(area))].paste(255, (0, 0), one)
    res = []
    for i in range(6):
        ox, oy = (i % 3) * CELL, (i // 3) * CELL
        own = parts[i].filter(ImageFilter.MaxFilter(3))
        c = im.copy()
        c.putalpha(ImageChops.multiply(im.getchannel('A'), own))
        c = c.crop((ox - SPILL, oy - SPILL, ox + CELL + SPILL, oy + CELL + SPILL))
        c = c.convert('RGBa').resize((round((CELL + 2 * SPILL) / K),) * 2, Image.LANCZOS).convert('RGBA')
        w = c.width
        c.putalpha(c.getchannel('A').point(lambda v: 0 if v < 10 else v))
        bb = c.getchannel('A').point(lambda v: 255 if v > 60 else 0).getbbox()
        # đáy bóng về đúng đáy hộp (Codex hay lệch vài điểm)
        full = c.getbbox()
        res.append((c.crop(full), full[0] - w / 2, full[1] - bb[3]))
    return res


def sheet(n, frames, acts):
    """acts: [(id, w, h, anchor, loop, [khung], ticks)]; khung = chỉ số vào frames, đặt theo giữa đáy hộp."""
    im, boxes = B.pack([f for f, _, _ in frames], 1024)
    fx = dict(sheet=n, w=im.width, h=im.height, frames=boxes, acts=[
        dict(id=a, w=w, h=h, anchor=anchor, loop=loop, extra=0, ticks=ticks,
             steps=[[(i, round(frames[i][1] + w / 2), round(frames[i][2] + h + 2))] for i in steps]) for a, w, h, anchor, loop, steps, ticks in acts])
    return im, fx


BREATH = [0] * 7 + [1] * 7 + [2] * 7 + [1] * 7


def breathing(stand):
    f, x, y = stand
    return [stand] + [(B.breathe(f, d), x, y) for d in (2, 4)]


def build(keys):
    (OUT / 'xem').mkdir(exist_ok=True)
    for key in keys:
        if not (OUT / key / 'out.png').exists():
            print('chưa có', key); continue
        n = BOSS[key][0]
        stand, windup, strike, follow, dash, hurt = cells(key)
        rest = breathing(stand)
        out = OUT / key / 'out'; out.mkdir(exist_ok=True)
        # khung: 0–2 đứng, 3 vung, 4 ra đòn, 5 theo đà, 6 lao, 7 trúng đòn; nhịp như 101060, thu về bằng dáng đứng
        im, fx = sheet(n, rest + [windup, strike, follow, dash, hurt], [
            (0, 210, 222, 36, 1, [0, 1, 2], BREATH), (1, 300, 246, 36, 1, [4, 5, 0, 3], [3, 3, 0, 0, 1, 1, 2, 2]),
            (2, 256, 160, 36, 1, [6], [0]), (3, 210, 222, 36, 1, [7], [0] * 8), (4, 210, 222, 36, 0, [7], [0, -1] * 6)])
        im.save(out / f'{n}.png'); (out / f'{n + 9}.fx.bytes').write_bytes(B.write_fx(fx))
        im, fx = sheet(n + 8, rest, [(a, 196, 200, 0, 1, [0, 1, 2], BREATH) for a in (0, 1)])
        im.save(out / f'{n + 8}.png'); (out / f'{n + 8}.fx.bytes').write_bytes(B.write_fx(fx))
        board(key)
        print(key, n)


def draw(im, fx, a, s, zoom=1):
    act = fx['acts'][a]
    i, dx, dy = act['steps'][s][0]
    x, y, w, h = fx['frames'][i]
    c = Image.new('RGBA', (340, 300), (0, 0, 0, 0))
    c.alpha_composite(im.crop((x, y, x + w, y + h)), (max(0, 170 - act['w'] // 2 + dx), max(0, 290 - act['h'] + dy)))
    return c


def board(key):
    """Cỡ thật trên nền cỏ: hàng trên người gốc 101060, hàng dưới vị mới; đứng, vung, ra đòn, theo đà, lao, trúng đòn."""
    n = BOSS[key][0]; o = OUT / key / 'out'
    new = Image.open(o / f'{n}.png').convert('RGBA'), M.parse(o / f'{n + 9}.fx.bytes')
    c = Image.new('RGBA', (340 * 6, 600), (150, 196, 110, 255))
    for row, (im, fx) in enumerate((M.load(BASE), new)):
        for col, (a, s) in enumerate([(0, 0), (1, 3), (1, 0), (1, 1), (2, 0), (3, 0)]):
            c.alpha_composite(draw(im, fx, a, s), (col * 340, row * 300))
    c.convert('RGB').save(OUT / 'xem' / f'{key}.png', dpi=(144, 144))


def install(keys):
    import hashlib
    import re
    import shutil
    root = HERE.parents[2]
    mobs, art = root / 'games/Assets/GameAssets/mobs', root / 'games/Assets/Games/Content/MapEntityArt.asset'
    entries = {}
    for key in keys:
        n = BOSS[key][0]
        for name in (f'{n}.png', f'{n + 9}.fx.bytes', f'{n + 8}.png', f'{n + 8}.fx.bytes'):
            shutil.copyfile(OUT / key / 'out' / name, mobs / name)
            guid = hashlib.md5(f'cllt-mob-{name}'.encode()).hexdigest()
            lines = (mobs / ('100000.png.meta' if name.endswith('.png') else '100009.fx.bytes.meta')).read_text().split('\n')
            lines[1] = f'guid: {guid}'
            (mobs / f'{name}.meta').write_text('\n'.join(lines))
        g = lambda name: hashlib.md5(f'cllt-mob-{name}'.encode()).hexdigest()  # noqa: E731
        for i, fx in ((n, n + 9), (n + 8, n + 8)):
            entries[i] = (f'  - id: {i}\n    image: {{fileID: 2800000, guid: {g(f"{i}.png")}, type: 3}}\n'
                          f'    fx: {{fileID: 4900000, guid: {g(f"{fx}.fx.bytes")}, type: 3}}\n')
    # như `npm run export:entities` (đọc cả thư mục mobs/) nhưng không cần các gói đã bắt
    t = art.read_text()
    for i in entries:
        t = re.sub(rf'  - id: {i}\n.*\n.*\n', '', t)
    ids = [(int(m[1]), m.start()) for m in re.finditer(r'^  - id: (\d+)$', t, re.M)]
    at = next(p for (i, p), (prev, _) in zip(ids[1:], ids) if prev >= 100000 > i and prev < 110000 or i > 103200 and i < 110000)
    art.write_text(t[:at] + ''.join(entries[i] for i in sorted(entries)) + t[at:])
    print(len(entries), 'tấm vào MapEntityArt.asset')


if __name__ == '__main__':
    cmd, keys = sys.argv[1], sys.argv[2:] or list(BOSS)
    globals()[cmd](keys)
