"""Đồ cấp 151 (docs/remake/gear-151-art.md mục 4). Khai báo bộ ở sets.py.

  python3 gear_art.py frames                   khung ô trống 96×96 theo màu (nam xanh, nữ hồng, vũ khí be, tím nhẫn, tím dây chuyền)
                                               -> ai/frames/<loại>.png
  python3 gear_art.py iconin <bộ>              ai/<bộ>/icons/grid_in.png (9 icon 101 làm khuôn bố cục, ×2 trên magenta) + prompt
     -> codex (codex_run.sh <bộ>/icons <lần>): -> ai/<bộ>/icons/codex_<lần>.png
  python3 gear_art.py onein|onecut <bộ> [<lần>...]   lối đang dùng: mỗi món sửa từ một icon gốc (ai/<bộ>/one/...)
  python3 gear_art.py freein <bộ> [only=a,b]   phương án vẽ vào ô trống, icon gốc chỉ làm mẫu nét (sets free); cắt bằng
                                               onecut <bộ> <lần>... [only=<món>,<món>]
  python3 gear_art.py standin <bộ>             bước 2: ai/<bộ>/stand/<nam|nu>/grid_in.png = nhân vật 101 gần nhất ×3 bên trái,
                                               3 icon đã duyệt (nón, áo, vũ khí) bên phải + prompt stand.txt
  python3 gear_art.py standcut <bộ> <lần>...   cắt nhân vật mới về cỡ thật -> stand/<giới>/<lần>.png + board_stand_<lần>.png
  python3 gear_art.py iconcut <bộ> <lần>...    cắt 9 ô, bỏ magenta, thu về cỡ hình khuôn, đặt lên khung -> ai/<bộ>/icons/<lần>/<món>.png
                                               + bảng so ×3 cạnh icon 101 (board_<lần>.png) + số đo màu
"""
import json
import statistics as st
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ITEMS = ROOT / 'games' / 'Assets' / 'GameAssets' / 'items'
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(ROOT / 'design' / 'wing-art'))
sys.path.insert(0, str(ROOT / 'design' / 'pet-art'))
import wing_art as W  # noqa: E402
import reink as R  # noqa: E402  (design/pet-art: vẽ lại viền ngoài)  (measure, row, HEAD, clean_edge, main_part; kéo theo mob_build, postfix)
from sets import SETS  # noqa: E402

MAG = (255, 0, 255, 255)
FONT = ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Unicode.ttf', 14)

# Icon 101 cùng khung (đo trên items.json: nón/áo/giày theo giới, vũ khí, nhẫn + dây chuyền)
FRAME_GROUPS = {
    'nam': (58, 59, 60, 61, 91, 92, 93, 94, 292, 293, 294, 295),
    'nu': (75, 76, 77, 78, 108, 109, 110, 111, 296, 297, 298, 299),
    'vk': (130, 131, 132, 133),
    'nhan': (159, 160, 161, 162),
    'day': (312, 313, 314, 315),
}
# 9 ô icon: (món, khung, icon 101 làm khuôn bố cục)
SLOTS = (('non_nam', 'nam'), ('non_nu', 'nu'), ('ao_nam', 'nam'), ('ao_nu', 'nu'), ('vu_khi', 'vk'),
         ('nhan', 'nhan'), ('giay_nam', 'nam'), ('giay_nu', 'nu'), ('day_chuyen', 'day'))
INK = 0.0           # >0: vẽ lại viền ngoài với V này (gear_art.py iconcut <bộ> <lần> ink=0.28)
CELL = 256          # ô lưới Codex (icon ×2 = 192 + lề)


def frame_empty(group):
    """Điểm trùng nhau (±2) ở ≥ 70 % icon cùng khung lấy trung vị; lòng ô (bị hình che) lấy mặt bậc hai như
    wing_art.icon_frame."""
    ims = [Image.open(ITEMS / f'i{n}.png').convert('RGBA').load() for n in FRAME_GROUPS[group]]
    need = max(2, round(len(ims) * 0.7))
    out = Image.new('RGBA', (96, 96))
    o = out.load()
    known, inner = {}, []
    for y in range(96):
        for x in range(96):
            ps = [im[x, y] for im in ims]
            m = tuple(int(st.median(p[i] for p in ps)) for i in range(4))
            if sum(1 for p in ps if max(abs(p[i] - m[i]) for i in range(4)) <= 2) >= need:
                known[x, y] = m
                if min(x, 95 - x, y, 95 - y) >= 7:
                    inner.append((x, y, m))
    n = 6
    feats = lambda x, y: (1, x, y, x * x, y * y, x * y)
    ata = [[0.0] * n for _ in range(n)]
    atb = [[0.0] * 3 for _ in range(n)]
    for x, y, m in inner:
        f = feats(x / 95, y / 95)
        for i in range(n):
            for j in range(n):
                ata[i][j] += f[i] * f[j]
            for c in range(3):
                atb[i][c] += f[i] * m[c]
    A = [ata[i][:] + atb[i][:] for i in range(n)]
    for i in range(n):
        piv = max(range(i, n), key=lambda r: abs(A[r][i]))
        A[i], A[piv] = A[piv], A[i]
        for r in range(n):
            if r != i:
                k = A[r][i] / A[i][i]
                A[r] = [a - k * b for a, b in zip(A[r], A[i])]
    coef = [[A[i][n + c] / A[i][i] for c in range(3)] for i in range(n)]
    for y in range(96):
        for x in range(96):
            if (x, y) in known:
                o[x, y] = known[x, y]
            else:
                f = feats(x / 95, y / 95)
                o[x, y] = tuple(max(0, min(255, round(sum(f[i] * coef[i][c] for i in range(n))))) for c in range(3)) + (255,)
    return out, len(known), len(inner)


def frames():
    d = HERE / 'ai' / 'frames'
    d.mkdir(parents=True, exist_ok=True)
    for g in FRAME_GROUPS:
        im, nk, ni = frame_empty(g)
        im.save(d / f'{g}.png')
        print(g, 'điểm trùng', nk, 'lòng ô', ni)


def frame(group):
    p = HERE / 'ai' / 'frames' / f'{group}.png'
    if not p.exists():
        frames()
    return Image.open(p).convert('RGBA')


def content(n, group, tol=34):
    """Hình món của icon gốc + mặt nạ: loang từ lòng ô (lề 8 px) qua điểm gần khung trống (sai ≤ tol), dừng ở nét viền
    của món; phần không loang tới trong lòng ô là món."""
    ic = Image.open(ITEMS / f'i{n}.png').convert('RGBA')
    bg = frame(group).load()
    px = ic.load()
    near = lambda x, y: max(abs(px[x, y][i] - bg[x, y][i]) for i in range(3)) <= tol
    E = 8
    seen = set()
    stack = [(x, y) for x in range(E, 96 - E) for y in (E, 95 - E)] + [(x, y) for y in range(E, 96 - E) for x in (E, 95 - E)]
    stack = [q for q in stack if near(*q)]
    seen.update(stack)
    while stack:
        x, y = stack.pop()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (x + dx, y + dy)
            if E <= q[0] < 96 - E and E <= q[1] < 96 - E and q not in seen and near(*q):
                seen.add(q)
                stack.append(q)
    # lòng kín (trong vòng dây chuyền, giữa đôi giày): mảng gần khung ≥ 120 điểm cũng là nền
    for y0 in range(E, 96 - E):
        for x0 in range(E, 96 - E):
            if (x0, y0) in seen or not near(x0, y0):
                continue
            comp, st_ = [(x0, y0)], [(x0, y0)]
            done = {(x0, y0)}
            while st_:
                x, y = st_.pop()
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    q = (x + dx, y + dy)
                    if E <= q[0] < 96 - E and E <= q[1] < 96 - E and q not in done and near(*q):
                        done.add(q)
                        st_.append(q)
                        comp.append(q)
            if len(comp) >= 120:
                seen.update(comp)
    m = Image.new('L', (96, 96), 0)
    mp = m.load()
    for y in range(E, 96 - E):
        for x in range(E, 96 - E):
            if (x, y) not in seen:
                mp[x, y] = 255
    # món chạm lề 8 px: lấy cả phần lề khác khung rõ (> 40)
    for y in range(96):
        for x in range(96):
            if min(x, y, 95 - x, 95 - y) < E and max(abs(px[x, y][i] - bg[x, y][i]) for i in range(3)) > 60:
                mp[x, y] = 255
    m = m.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))
    return ic, m


def iconin(key):
    s = SETS[key]
    d = HERE / 'ai' / key / 'icons'
    d.mkdir(parents=True, exist_ok=True)
    g = Image.new('RGBA', (CELL * 3, CELL * 3), MAG)
    lay = {}
    for i, (slot, group) in enumerate(SLOTS):
        n = s['icon_base'][slot]
        ic, m = content(n, group)
        c = Image.new('RGBA', (96, 96), MAG)
        c.paste(ic, (0, 0), m)
        c = c.resize((192, 192), Image.LANCZOS)
        x, y = (i % 3) * CELL + 32, (i // 3) * CELL + 32
        g.paste(c, (x, y))
        lay[slot] = (i % 3, i // 3)
    g.save(d / 'grid_in.png')
    (d / 'grid_lay.json').write_text(json.dumps(lay))
    items = '\n'.join(f'{i + 1}. {s["icon_desc"][slot]}' for i, (slot, _) in enumerate(SLOTS))
    pr = (HERE / 'prompts' / 'icons.txt').read_text().replace('{set}', s['name']).replace('{theme}', s['theme']) \
        .replace('{items}', items)
    (d / 'grid_prompt.txt').write_text(pr)
    print(d / 'grid_in.png')


def big_parts(img):
    """Giữ mảng hình ≥ 2 % mảng lớn nhất và không chạm mép ô (mẩu món ô bên lấn sang), bỏ vụn."""
    a = img.getchannel('A').point(lambda v: 255 if v > 60 else 0)
    Wd, Hd = img.size
    ap = a.load()
    seen, comps = set(), []
    for y in range(Hd):
        for x in range(Wd):
            if ap[x, y] and (x, y) not in seen:
                comp, stack = [], [(x, y)]
                seen.add((x, y))
                while stack:
                    cx, cy = stack.pop()
                    comp.append((cx, cy))
                    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                        q = (cx + dx, cy + dy)
                        if 0 <= q[0] < Wd and 0 <= q[1] < Hd and ap[q] and q not in seen:
                            seen.add(q)
                            stack.append(q)
                comps.append(comp)
    big = max(len(c) for c in comps)
    keep = Image.new('L', img.size, 0)
    kp = keep.load()
    for c in comps:
        edge = any(x in (0, Wd - 1) or y in (0, Hd - 1) for x, y in c)
        if len(c) >= big * 0.02 and not (edge and len(c) < big):
            for q in c:
                kp[q] = 255
    keep = keep.filter(ImageFilter.MaxFilter(3))
    img.putalpha(ImageChops.multiply(img.getchannel('A'), keep))
    return img


def iconcut(key, runs):
    s = SETS[key]
    d = HERE / 'ai' / key / 'icons'
    tiles = [[('101 i%d' % s['icon_base'][slot], Image.open(ITEMS / f"i{s['icon_base'][slot]}.png").convert('RGBA'))]
             for slot, _ in SLOTS]
    print(W.HEAD)
    for run in runs:
        out = Image.open(d / f'codex_{run}.png').convert('RGBA')
        cw, ch = out.width / 3, out.height / 3
        od = d / str(run)
        od.mkdir(exist_ok=True)
        for i, (slot, group) in enumerate(SLOTS):
            cx, cy = i % 3, i // 3
            cell = out.crop((round(cx * cw), round(cy * ch), round((cx + 1) * cw), round((cy + 1) * ch)))
            keyed = big_parts(W.P.key(cell))
            bb = keyed.getchannel('A').point(lambda v: 255 if v > 128 else 0).getbbox()
            part = keyed.crop(bb)
            _, om = content(s['icon_base'][slot], group)
            obox = om.getbbox()
            k = max(obox[2] - obox[0], obox[3] - obox[1]) / max(part.size)
            w, h = round(part.width * k), round(part.height * k)
            small = W.clean_edge(part.resize((w, h), Image.BOX), blur=0.5, lo=40, hi=220)
            if INK:
                # viền icon gốc dày 2–3 điểm, sẫm (V 0,2–0,4); nét Codex thu ¼ chỉ còn 1 điểm: vẽ lại 2 điểm theo màu thân
                small = R.reink_frame(small, vline=INK, tl=1, br=1)[0]
            ic = frame(group).copy()
            mx, my = (obox[0] + obox[2]) / 2, (obox[1] + obox[3]) / 2
            ic.alpha_composite(small, (round(mx - w / 2), round(my - h / 2)))
            ic.save(od / f'{slot}.png')
            print(W.row(f'{run} {slot}'[:13], W.measure(small)))
            tiles[i].append((f'lần {run}', ic))
    # bảng: mỗi món một hàng, gốc 101 rồi từng lần, ×3; cạnh đó ×1 trên nền xám
    cols = len(tiles[0])
    B = Image.new('RGBA', (cols * 300 + cols * 110 + 20, len(SLOTS) * 310), (255, 255, 255, 255))
    dr = ImageDraw.Draw(B)
    for r, row in enumerate(tiles):
        for c, (label, t) in enumerate(row):
            B.alpha_composite(t.resize((288, 288), Image.NEAREST), (c * 300, r * 310 + 20))
            dr.text((c * 300 + 4, r * 310 + 2), f'{SLOTS[r][0]} {label}', fill=(0, 0, 0, 255), font=FONT)
            B.alpha_composite(t, (cols * 300 + 20 + c * 110, r * 310 + 20))
    B.save(d / f"board_{'_'.join(map(str, runs))}.png")
    print(d / f"board_{'_'.join(map(str, runs))}.png")


COLOURS_THIEN_AN = ('Main colours: ivory white (shaded with soft cool grey-blue), deep royal blue, rich gold; small crimson only '
                    'where described.')


def one_slots(s):
    """Các ô trong sets one theo thứ tự khai báo; ô phương án như vu_khi_a lấy khung của món vu_khi."""
    return [(slot, next(g for sl, g in SLOTS if slot == sl or slot.startswith(sl + '_'))) for slot in s['one']]


def onein(key):
    """Mỗi món: ai/<bộ>/one/<món>/grid_in.png = hình icon gốc (sets one[món][0]) ×4 trên magenta + prompt icon_one."""
    s = SETS[key]
    for slot, group in one_slots(s):
        n, old, new, desc = s['one'][slot]
        d = HERE / 'ai' / key / 'one' / slot
        d.mkdir(parents=True, exist_ok=True)
        ic, m = content(n, group)
        c = Image.new('RGBA', (96, 96), MAG)
        c.paste(ic, (0, 0), m)
        g = Image.new('RGBA', (512, 512), MAG)
        g.paste(c.resize((384, 384), Image.LANCZOS), (64, 64))
        g.save(d / 'grid_in.png')
        pr = (HERE / 'prompts' / 'icon_one.txt').read_text()
        for k, v in (('old', old), ('new', new), ('desc', desc), ('colours', s.get('colours', COLOURS_THIEN_AN))):
            pr = pr.replace('{' + k + '}', v)
        (d / 'grid_prompt.txt').write_text(pr)
    print('ai/%s/one/*/grid_in.png' % key)


# freein: loại món + dáng đã có trong game phải tránh (06/12, soát hết icon mọi cấp trong data/items.json)
FREE_KIND = {
    'vu_khi': ('weapon', 'not a sword, not a curved saber, not an axe, not a scythe, not a mace, not a feather fan'),
    'non': ('headgear', 'not a pointed crown or tiara, not horns, not a mask, not a pair of ice blades over the ears, not a '
                        'plain headband with one gem, not a hat'),
    'ao': ('armour outfit', 'not a dark grey or black suit, not a red or pink outfit, not bat wings, no skulls, not a plain '
                            'white robe with a blue sash. Show the outfit on its own: no body, no head, no hands inside'),
}


def freein(key, only=None):
    """Phương án vẽ vào ô trống (sets free[món] = (icon mẫu nét, tên, mô tả)): ai/<bộ>/one/<món>/grid_in.png 1024×512 = icon
    mẫu ×4 bên trái, ô phải trống + prompt icon_free. onecut lấy nửa phải của ảnh Codex (ảnh rộng gấp đôi cao)."""
    s = SETS[key]
    for slot, (n, new, desc) in s['free'].items():
        if only and slot not in only:
            continue
        kind, avoid = FREE_KIND[slot.split('_')[0] if not slot.startswith('vu_khi') else 'vu_khi']
        group = next(g for sl, g in SLOTS if slot.startswith(sl + '_'))
        d = HERE / 'ai' / key / 'one' / slot
        d.mkdir(parents=True, exist_ok=True)
        ic, m = content(n, group)
        c = Image.new('RGBA', (96, 96), MAG)
        c.paste(ic, (0, 0), m)
        g = Image.new('RGBA', (1024, 512), MAG)
        g.paste(c.resize((384, 384), Image.LANCZOS), (64, 64))
        g.save(d / 'grid_in.png')
        pr = (HERE / 'prompts' / 'icon_free.txt').read_text()
        for k, v in (('new', new), ('desc', desc), ('colours', s.get('colours', COLOURS_THIEN_AN)), ('kind', kind),
                     ('avoid', avoid)):
            pr = pr.replace('{' + k + '}', v)
        (d / 'grid_prompt.txt').write_text(pr)
    print('ai/%s/one/*/grid_in.png (free)' % key)


def onecut(key, runs):
    """Như iconcut cho lối sửa từng món: ai/<bộ>/one/<món>/codex_<lần>.png -> one/<lần>/<món>.png + board_one_<lần>.png;
    hàng: icon gốc làm khuôn, các lần."""
    s = SETS[key]
    d = HERE / 'ai' / key / 'one'
    tiles = []
    print(W.HEAD)
    slots = one_slots(s) + [(sl, next(g for x, g in SLOTS if sl.startswith(x + '_'))) for sl in s.get('free', {})]
    only = None
    if any(a.startswith('only=') for a in map(str, runs)):
        only = [a[5:].split(',') for a in map(str, runs) if a.startswith('only=')][0]
        runs = [r for r in runs if not str(r).startswith('only=')]
        slots = [x for x in slots if x[0] in only]
    for slot, group in slots:
        n = (s['free'][slot] if slot in s.get('free', {}) else s['one'][slot])[0]
        row = [('gốc i%d' % n, Image.open(ITEMS / f'i{n}.png').convert('RGBA'))]
        _, om = content(n, group)
        obox = om.getbbox()
        for run in runs:
            f = d / slot / f'codex_{run}.png'
            if not f.exists():
                continue
            raw = Image.open(f).convert('RGBA')
            if raw.width >= 2 * raw.height - 8:      # freein: ô phải
                raw = raw.crop((raw.width // 2, 0, raw.width, raw.height))
            keyed = big_parts(W.P.key(raw))
            part = keyed.crop(keyed.getchannel('A').point(lambda v: 255 if v > 128 else 0).getbbox())
            k = max(obox[2] - obox[0], obox[3] - obox[1]) / max(part.size)
            w, h = round(part.width * k), round(part.height * k)
            small = W.clean_edge(part.resize((w, h), Image.BOX), blur=0.5, lo=40, hi=220)
            ic = frame(group).copy()
            mx, my = (obox[0] + obox[2]) / 2, (obox[1] + obox[3]) / 2
            ic.alpha_composite(small, (round(mx - w / 2), round(my - h / 2)))
            (d / str(run)).mkdir(exist_ok=True)
            ic.save(d / str(run) / f'{slot}.png')
            print(W.row(f'{run} {slot}'[:13], W.measure(small)))
            row.append((f'lần {run}', ic))
        tiles.append((slot, row))
    cols = max(len(r) for _, r in tiles)
    B = Image.new('RGBA', (cols * 300 + cols * 110 + 20, len(tiles) * 310), (255, 255, 255, 255))
    dr = ImageDraw.Draw(B)
    for r, (slot, row) in enumerate(tiles):
        for c, (label, t) in enumerate(row):
            B.alpha_composite(t.resize((288, 288), Image.NEAREST), (c * 300, r * 310 + 20))
            dr.text((c * 300 + 4, r * 310 + 2), f'{slot} {label}', fill=(0, 0, 0, 255), font=FONT)
            B.alpha_composite(t, (cols * 300 + 20 + c * 110, r * 310 + 20))
    tag = '_'.join(map(str, runs)) + ('_' + only[0].rsplit('_', 1)[0] if only else '')
    out = d / f"board_one_{tag}.png"
    B.save(out)
    print(out)


STAND_K = 3         # nhân vật 101 phóng ×3 trong lưới dáng đứng
STAND_SLOTS = {'nam': ('non_nam', 'ao_nam', 'vu_khi'), 'nu': ('non_nu', 'ao_nu', 'vu_khi')}
# chữ riêng từng bộ trong prompts/stand.txt (sets stand_text ghi đè); mặc định = Thiên Ấn (kiếm trên khuôn kiếm)
STAND_TEXT = dict(
    old_weapon='great sword', new_weapon='great sword',
    details='same headpiece, same armour design with its plates, colours, square gold seal plate with a deep-blue gem and '
            'deep royal-blue scarf or sashes, same sword design',
    weapon_rule='the sword lies in the same place, at the same angle, with the same length and the same hand grip.')
STAND_WHO = {'nam': ('man', 'him', 'his'), 'nu': ('woman', 'her', 'her')}


def stand_base(key, g):
    import compose as C
    body = [99000, 60300] if g == 'nam' else [99000, 60100]
    im = C.compose(body + list(SETS[key]['stand_base'][g]), 0, 0)
    return im, im.getbbox()


def picked_icon(key, slot):
    """Hình món đã duyệt (bản Codex cỡ lớn, bỏ magenta, cắt sát)."""
    run = SETS[key]['icon_pick'][slot]
    if isinstance(run, tuple):      # phương án (ô free/one, lần), vd ('vu_khi_e', 12)
        slot, run = run
    raw = Image.open(HERE / 'ai' / key / 'one' / slot / f'codex_{run}.png').convert('RGBA')
    if raw.width >= 2 * raw.height - 8:      # freein: ô phải
        raw = raw.crop((raw.width // 2, 0, raw.width, raw.height))
    k = big_parts(W.P.key(raw))
    return k.crop(k.getbbox())


def standin(key):
    for g, slots in STAND_SLOTS.items():
        d = HERE / 'ai' / key / 'stand' / g
        d.mkdir(parents=True, exist_ok=True)
        im, bb = stand_base(key, g)
        ch = im.crop(bb)
        ch = ch.resize((ch.width * STAND_K, ch.height * STAND_K), Image.LANCZOS)
        G = Image.new('RGBA', (1024, 1024), MAG)
        x, y = (680 - ch.width) // 2, (1024 - ch.height) // 2
        G.alpha_composite(ch, (x, y))
        for i, slot in enumerate(slots):
            ic = picked_icon(key, slot)
            k = 280 / max(ic.size)
            ic = ic.resize((round(ic.width * k), round(ic.height * k)), Image.LANCZOS)
            G.alpha_composite(ic, (720 + (280 - ic.width) // 2, 40 + i * 330 + (280 - ic.height) // 2))
        G.save(d / 'grid_in.png')
        (d / 'grid_lay.json').write_text(json.dumps(dict(x=x, y=y, w=ch.width, h=ch.height, bbox=bb)))
        who, he, his = STAND_WHO[g]
        pr = (HERE / 'prompts' / 'stand.txt').read_text()
        st = dict(STAND_TEXT, **SETS[key].get('stand_text', {}))
        for k_, v in (('who', who), ('him', he), ('his', his), ('set', SETS[key]['name']), *st.items()):
            pr = pr.replace('{' + k_ + '}', v)
        (d / 'grid_prompt.txt').write_text(pr)
    print('ai/%s/stand/*/grid_in.png' % key)


def standcut(key, runs):
    """Ô trái của bản Codex -> cỡ thật (÷K), đặt đúng chỗ khung 0; bảng: gốc 101 và các lần, ×3 + ×1 trên nền xám."""
    rows = []
    for g in STAND_SLOTS:
        d = HERE / 'ai' / key / 'stand' / g
        lay = json.loads((d / 'grid_lay.json').read_text())
        base, bb = stand_base(key, g)
        row = [('101', base)]
        for run in runs:
            f = d / f'codex_{run}.png'
            if not f.exists():
                continue
            cx = Image.open(f).convert('RGBA')
            s = cx.width / 1024
            left = cx.crop((0, 0, round(700 * s), cx.height))
            k = big_parts(W.P.key(left))
            # vùng nhân vật cũ ở ×K (có lề cho đồ to hơn), thu về ×1 bằng BOX
            pad = 40
            box = [round(v * s) for v in (lay['x'] - pad * STAND_K, lay['y'] - pad * STAND_K,
                                          lay['x'] + lay['w'] + pad * STAND_K, lay['y'] + lay['h'] + pad * STAND_K)]
            part = k.crop(box)
            w = (lay['w'] + 2 * pad * STAND_K) // STAND_K
            h = (lay['h'] + 2 * pad * STAND_K) // STAND_K
            small = W.clean_edge(part.resize((w, h), Image.BOX), blur=0.5, lo=40, hi=220)
            out = Image.new('RGBA', base.size)
            out.paste(small, (bb[0] - pad, bb[1] - pad), small)  # paste: chấp nhận toạ độ âm khi lề vượt khung
            out.save(d / f'{run}.png')
            print(W.row(f'{run} {g}', W.measure(small)))
            row.append((f'lần {run}', out))
        rows.append((g, row))
    cols = max(len(r) for _, r in rows)
    cw, chh = base.width * 3, base.height * 3
    B = Image.new('RGBA', (cols * (cw + 10) + cols * (base.width + 10), len(rows) * (chh + 24)), (214, 214, 214, 255))
    dr = ImageDraw.Draw(B)
    for r, (g, row) in enumerate(rows):
        for c, (label, t) in enumerate(row):
            B.alpha_composite(t.resize((cw, chh), Image.NEAREST), (c * (cw + 10), r * (chh + 24) + 20))
            dr.text((c * (cw + 10) + 4, r * (chh + 24) + 2), f'{g} {label}', fill=(0, 0, 0, 255), font=FONT)
            B.alpha_composite(t, (cols * (cw + 10) + c * (base.width + 10), r * (chh + 24) + 20))
    out = HERE / 'ai' / key / 'stand' / f"board_stand_{'_'.join(map(str, runs))}.png"
    B.save(out)
    print(out)


if __name__ == '__main__':
    cmd, args = sys.argv[1], sys.argv[2:]
    if cmd == 'frames':
        frames()
    elif cmd == 'iconin':
        iconin(args[0])
    elif cmd == 'onein':
        onein(args[0])
    elif cmd == 'freein':
        freein(args[0], [a[5:].split(',') for a in args[1:] if a.startswith('only=')][0] if args[1:] else None)
    elif cmd == 'onecut':
        onecut(args[0], [a if a.startswith('only=') else int(a) for a in args[1:]])
    elif cmd == 'standin':
        standin(args[0])
    elif cmd == 'standcut':
        standcut(args[0], [int(a) for a in args[1:]])
    elif cmd == 'iconcut':
        for a in args:
            if a.startswith('ink='):
                INK = float(a[4:])
        iconcut(args[0], [int(a) for a in args[1:] if '=' not in a])
    else:
        sys.exit(__doc__)
