"""Gắn quái mới của M16 Thiên Môn, M17 Mẫu Sơn và M30 Tuyết Lĩnh vào game (docs/remake/mob-art.md mục 5).

Ba việc, chạy lại bao nhiêu lần cũng ra cùng kết quả:
  1. Làn quái: lớp 3 của game-server/data/maps/M16.bin, M17.bin (và design/map-art/out/) đang toàn 1 (map vẽ mới chưa có quái).
     Như map gốc: mỗi con một đoạn 6–10 ô trên mặt đất phẳng (ô 0 = đi được, ô 2 = ô sinh, còn lại 1), không lấn thang, dốc,
     mép trái (biển Bản đồ). Server (layout mob_lane) và client (MobLanes) cho quái đi qua lại trong đoạn đó.
  2. Ảnh: out/<n>.png, <n+9>.fx.bytes, <n+8>.png, <n+8>.fx.bytes của mỗi con → games/Assets/GameAssets/mobs/ với .meta
     giống tấm gốc (GUID cố định theo tên tệp). --write chạy tiếp `npm run export:entities` và kiểm MapEntityArt.asset có
     đủ tấm mới: màn đánh (FighterView) và map đều tìm hình quái ở đó, thiếu là quái không hiện (06/12 đã quên bước này).
  3. game-server/data/world.toml: [[mob]] và [[spawn]] (x = cột·32, y = (hàng + 1)·32 của ô sinh, hồi 15 s) giữa hai
     dòng đánh dấu, mỗi khối trong BLOCKS một cặp (M16/M17: quái từ 288, ô sinh từ 628; M30: quái từ 313, ô sinh từ 697);
     chạy lại thì thay khối cũ.

Chỉ số nội suy từ quái gốc cấp 140–209 (Ngưu Ma Thống Lĩnh 150, Heo Tinh 154, Thỏ Tím 167, Tê Giác Tinh 185, Thủy Linh 190):
máu 4400 + 14·(cấp − 150), tấn công 850 + 6·(cấp − 150), phòng thủ 75 + (cấp − 150)/4, nhân theo kiểu con (nhanh: máu ×0,85,
đánh ×1,25; trâu: máu ×1,2, đánh ×0,8; to: ×1,5 cả hai, thủ +10). Chưa có đồ rơi, EXP theo cấp như mặc định [battle].

Chạy: /usr/bin/python3 design/mob-art/wire.py            (in làn + khối TOML, không ghi)
      /usr/bin/python3 design/mob-art/wire.py --write    (ghi .bin, ảnh, world.toml)
"""
import hashlib
import random
import re
import shutil
import struct
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
MOBS_DIR = ROOT / 'games/Assets/GameAssets/mobs'
WORLD = ROOT / 'game-server/data/world.toml'
BINS = [ROOT / 'game-server/data/maps', ROOT / 'design/map-art/out']
ENTITY_ART = ROOT / 'games/Assets/Games/Content/MapEntityArt.asset'
GROUND, LADDER = 0x10, 0x20
FIRE, THUNDER, WATER = 1, 2, 4
KINDS = {'nhanh': (0.85, 1.25, 0), 'vua': (1.0, 1.0, 0), 'trau': (1.2, 0.8, 0), 'to': (1.5, 1.5, 10)}

# (thư mục, tấm, tên, cấp, hệ, kiểu, số con); thứ tự = từ trái sang phải trên map (cấp tăng dần).
WIRE = {
    16: [
        ('tien_hac', 102070, 'Tiên Hạc', 150, WATER, 'nhanh', 5),
        ('dao_tien', 102100, 'Đào Tiên Tinh', 152, THUNDER, 'vua', 5),
        ('thien_dang', 102130, 'Thiên Đăng Yêu', 155, FIRE, 'nhanh', 5),
        ('ngoc_tho', 102090, 'Ngọc Thố Thiên Tướng', 158, THUNDER, 'vua', 5),
        ('ho_tien', 102080, 'Hồ Tiên Kiếm', 161, WATER, 'nhanh', 5),
        ('ky_lan', 102110, 'Kỳ Lân Lửa', 164, FIRE, 'trau', 5),
        # canh cổng: 3 con trên đảo có cổng (m16_ai.py fixed 'gate' hàng 5, cột 129), không trộn với con khác
        ('thach_su', 102120, 'Ngọc Sư Gác Cổng', 168, THUNDER, 'to', 3),
    ],
    17: [
        ('hoa_mi', 102030, 'Họa Mi Đào', 170, THUNDER, 'nhanh', 5),
        ('khi_da', 102000, 'Khỉ Đá Mẫu Sơn', 172, FIRE, 'vua', 5),
        ('ran_luc', 102040, 'Rắn Lục Sương', 175, WATER, 'nhanh', 5),
        ('son_duong', 102010, 'Sơn Dương Mù Sương', 178, THUNDER, 'vua', 5),
        ('heo_hoi', 102050, 'Heo Rừng Hồi', 181, FIRE, 'trau', 5),
        ('bao_gam', 102020, 'Báo Gấm Mẫu Sơn', 185, THUNDER, 'nhanh', 5),
        ('gau_ngua', 102060, 'Gấu Ngựa Mẫu Sơn', 190, WATER, 'trau', 5),
    ],
    # M30 Tuyết Lĩnh (08/12): id quái 313–319 theo thứ tự này (nhiệm vụ 82–88 trỏ vào), cấp theo nhiệm vụ 192–208
    30: [
        ('tuyet_ho', 102190, 'Tuyết Hồ', 192, WATER, 'nhanh', 4),
        ('bang_tuoc', 102200, 'Băng Tước', 194, THUNDER, 'nhanh', 4),
        ('soi_tuyet', 102210, 'Sói Tuyết', 196, WATER, 'vua', 4),
        ('tuyet_nhan', 102220, 'Tuyết Nhân', 199, THUNDER, 'trau', 4),
        ('bang_tinh', 102230, 'Băng Tinh', 201, WATER, 'vua', 4),
        ('gau_bang', 102240, 'Gấu Băng', 204, FIRE, 'trau', 4),
        # canh Băng Môn: 3 con trên đỉnh (mặt đất hàng 5, cột 96–122), boss Hàn Băng Long đứng ô (111, 4) trên làn giữa
        ('han_binh', 102250, 'Hàn Binh Băng Giáp', 207, WATER, 'to', 3),
    ],
}
GUARD = {16: ('thach_su', 5, 120, 143), 30: ('han_binh', 4, 97, 123)}   # con canh: hàng làn, cột trái, cột phải (không gồm)
LEFT = 8                                  # chừa mép trái: biển Bản đồ (x 32) và chỗ vào map
# Ô không cho làn quái đi qua: chỗ NPC đứng (cột x/32, hàng y/32 của [[npc]]) ± 2 cột, để quái không đè lên NPC.
# M30 ít đất phẳng hơn M16/M17 (nhiều đảo 4 ô) nên mỗi loại quái thường chỉ 4 làn.
AVOID = {30: {(r, c) for r, c0 in [(25, 5), (23, 33), (18, 66), (24, 138), (24, 134)] for c in range(c0 - 2, c0 + 3)}}
# Mỗi khối: các map, id quái và id ô sinh đầu tiên, hai dòng đánh dấu trong world.toml, chỗ chèn lần đầu
BLOCKS = [
    ([16, 17], 288, 628, '# --- Quái M16/M17 vẽ mới (design/mob-art/wire.py) ---', '# --- hết quái M16/M17 ---',
     '\n# Boss bản đồ máu chung'),
    ([30], 313, 697, '# --- Quái M30 vẽ mới (design/mob-art/wire.py) ---', '# --- hết quái M30 ---',
     '\n# ---- Chuỗi Tuyết Lĩnh: nhiệm vụ'),
]


def load(path):
    b = bytearray(path.read_bytes())
    rows, cols = struct.unpack('>HH', b[11:15])
    return b, rows, cols


def stand(types, cols, r, c):
    """Ô làn (r, c): ô dưới là mặt đất phẳng (cờ Ground, không thang, không dốc), ô làn không phải đất, không thang."""
    below, here = types[(r + 1) * cols + c], types[r * cols + c]
    flat = below & GROUND and not below & LADDER and below & 0x41 != 0x41 and below & 0x42 != 0x42
    return bool(flat) and not here & (GROUND | LADDER) and here & 0x41 != 0x41 and here & 0x42 != 0x42


def segments(types, rows, cols, rng, avoid=frozenset()):
    """Mọi đoạn ứng viên (hàng, cột đầu, cột cuối + 1): dãy ô làn liền nhau cắt thành đoạn 6–10 ô, cách nhau 2–3 ô."""
    out = []
    for r in range(1, rows - 1):
        c = LEFT
        while c < cols:
            if not stand(types, cols, r, c) or (r, c) in avoid:
                c += 1
                continue
            e = c
            while e < cols and stand(types, cols, r, e) and (r, e) not in avoid:
                e += 1
            a = c
            while e - a >= 5:
                n = min(e - a, rng.randint(6, 10))
                if e - a - n < 5 and e - a <= 12:
                    n = e - a
                out.append((r, a, a + n))
                a += n + rng.randint(2, 3)
            c = e
    return out


def spread(cands, want, taken):
    """Chọn `want` đoạn cách xa nhau nhất (lấy điểm xa nhất lần lượt), khoảng cách = |cột| + 3·|hàng|."""
    mid = lambda s: (s[1] + s[2]) / 2
    dist = lambda s, t: abs(mid(s) - mid(t)) + 3 * abs(s[0] - t[0])
    chosen = list(taken)
    pool = [s for s in cands if s not in taken]
    if not chosen:
        chosen.append(max(pool, key=lambda s: (s[0], -s[1])))   # bắt đầu: đoạn thấp nhất bên trái
        pool.remove(chosen[0])
    while len(chosen) - len(taken) < want and pool:
        best = max(pool, key=lambda s: (min(dist(s, t) for t in chosen), -s[1]))
        chosen.append(best)
        pool.remove(best)
    return chosen[len(taken):]


def lanes(mid, types, rows, cols):
    rng = random.Random(mid * 1009)
    cands = segments(types, rows, cols, rng, AVOID.get(mid, frozenset()))
    plan = WIRE[mid]
    guard = GUARD.get(mid)
    placed = []                                              # (đoạn, thư mục)
    if guard:
        key, gr, g0, g1 = guard
        count = next(p[6] for p in plan if p[0] == key)
        width = g1 - g0
        n = (width - 2 * (count - 1)) // count
        for i in range(count):                               # chia đều đảo cổng thành `count` đoạn, cách 2 ô
            a = g0 + i * (n + 2)
            assert all(stand(types, cols, gr, c) for c in range(a, a + n)), (gr, a, n)
            placed.append(((gr, a, a + n), key))
        cands = [s for s in cands if not (s[0] == gr and s[1] < g1 and s[2] > g0)]
    rest = [p for p in plan if not guard or p[0] != guard[0]]
    want = sum(p[6] for p in rest)
    picked = sorted(spread(cands, want, []), key=lambda s: ((s[1] + s[2]) / 2, s[0]))
    i = 0
    for p in rest:                                           # từ trái sang phải: cấp thấp gần chỗ vào map
        for s in picked[i:i + p[6]]:
            placed.append((s, p[0]))
        i += p[6]
    return placed


def spawn_col(s):
    r, a, e = s
    return a + min(3, (e - a) // 2)                          # ô sinh: ô thứ 4 như map gốc (oooSooo)


def patch(mid, placed, write):
    for d in BINS:
        path = d / f'M{mid}.bin'
        if not path.exists():                                # design/map-art/out/ bị gitignore, worktree mới không có
            continue
        b, rows, cols = load(path)
        n = rows * cols
        base = 15 + 2 * n
        extra = bytearray([1] * n)
        for s, _ in placed:
            r, a, e = s
            for c in range(a, e):
                extra[r * cols + c] = 0
            extra[r * cols + spawn_col(s)] = 2
        b[base:base + n] = extra
        if write:
            path.write_bytes(bytes(b))


def ascii(mid, placed):
    b, rows, cols = load(BINS[0] / f'M{mid}.bin')
    n = rows * cols
    types = b[15 + n:15 + 2 * n]
    who = {}
    for s, key in placed:
        tag = 'abcdefgh'[[p[0] for p in WIRE[mid]].index(key)]
        for c in range(s[1], s[2]):
            who[(s[0], c)] = tag.upper() if c == spawn_col(s) else tag
    lines = []
    for r in range(rows):
        row = ''
        for c in range(cols):
            t = types[r * cols + c]
            row += who.get((r, c)) or ('H' if t & LADDER else '#' if t & GROUND else '/' if t & 0x41 == 0x41 or t & 0x42 == 0x42 else '.')
        lines.append('%2d %s' % (r, row))
    return '\n'.join(lines)


def stats(level, kind):
    hm, am, dp = KINDS[kind]
    d = level - 150
    return round((4400 + 14 * d) * hm), round((850 + 6 * d) * am), round(75 + d / 4) + dp


def toml(all_placed, mob_id, spawn_id, begin, end):
    mobs, spawns = [begin], []
    for mid, placed in all_placed.items():
        for key, n, name, level, element, kind, count in WIRE[mid]:
            hp, atk, df = stats(level, kind)
            mobs += [f'# M{mid}, design/mob-art/ai/{key}; chỉ số nội suy theo cấp, kiểu "{kind}"', '[[mob]]',
                     f'id = {mob_id}', f'name = "{name}"', f'level = {level}', f'element = {element}', f'sprite = {n}',
                     f'hp = {hp}', f'attack = {atk}', f'defense = {df}', '']
            for s, k in placed:
                if k != key:
                    continue
                col, row = spawn_col(s), s[0]
                spawns += [f'# {name}, ô ({col}, {row}), làn cột {s[1]}–{s[2] - 1}', '[[spawn]]', f'id = {spawn_id}',
                           f'mob = {mob_id}', f'map = {mid}', f'x = {col * 32}', f'y = {(row + 1) * 32}', 'respawn_secs = 15', '']
                spawn_id += 1
            mob_id += 1
    return '\n'.join(mobs + spawns + [end])


def put_toml(text, block, begin, end, anchor):
    if begin in text:
        a, e = text.index(begin), text.index(end) + len(end)
        return text[:a] + block + text[e:]
    i = text.index(anchor)                                   # lần đầu: chèn ngay trước dòng anchor
    return text[:i] + '\n' + block + '\n' + text[i:]


def copy_art(write):
    files = []
    for plan in WIRE.values():
        for key, n, *_ in plan:
            for name in (f'{n}.png', f'{n + 9}.fx.bytes', f'{n + 8}.png', f'{n + 8}.fx.bytes'):
                src = HERE / 'ai' / key / 'out' / name
                assert src.exists(), src
                files.append(name)
                if not write:
                    continue
                shutil.copyfile(src, MOBS_DIR / name)
                guid = hashlib.md5(f'cllt-mob-{name}'.encode()).hexdigest()
                tmpl = '100000.png.meta' if name.endswith('.png') else '100009.fx.bytes.meta'
                lines = (MOBS_DIR / tmpl).read_text().split('\n')
                lines[1] = f'guid: {guid}'
                (MOBS_DIR / f'{name}.meta').write_text('\n'.join(lines))
    return files


def check_entity_art():
    """npm run export:entities rồi kiểm mỗi con có cả tấm trận n và tấm đi n+8 trong MapEntityArt.asset"""
    subprocess.run(['npm', 'run', 'export:entities'], cwd=ROOT, check=True, capture_output=True)
    have = set(map(int, re.findall(r'^  - id: (\d+)$', ENTITY_ART.read_text(), re.M)))
    need = {s for rows in WIRE.values() for _, n, *_ in rows for s in (n, n + 8)}
    miss = sorted(need - have)
    assert not miss, f'MapEntityArt.asset thiếu tấm {miss}'
    print(f'MapEntityArt.asset: đủ {len(need)} tấm quái mới')


def main():
    write = '--write' in sys.argv
    all_placed = {}
    for mid in WIRE:
        if not (ROOT / 'game-server/data/maps' / f'M{mid}.bin').exists():
            sys.exit(f'thiếu M{mid}.bin')
        b, rows, cols = load(BINS[0] / f'M{mid}.bin')
        n = rows * cols
        placed = lanes(mid, b[15 + n:15 + 2 * n], rows, cols)
        assert len(placed) == sum(p[6] for p in WIRE[mid]), (mid, len(placed))
        all_placed[mid] = placed
        print(f'M{mid}: {len(placed)} làn')
        print(ascii(mid, placed))
        patch(mid, placed, write)
    text = WORLD.read_text()
    blocks = []
    for maps, mob_id, spawn_id, begin, end, anchor in BLOCKS:
        block = toml({m: all_placed[m] for m in maps}, mob_id, spawn_id, begin, end)
        blocks.append(block)
        text = put_toml(text, block, begin, end, anchor)
    files = copy_art(write)
    if write:
        WORLD.write_text(text)
        print(f'ghi: {len(files)} tệp ảnh, ' + ', '.join(f'M{m}.bin' for m in WIRE) + ', world.toml')
        check_entity_art()
    else:
        print('\n\n'.join(blocks))


if __name__ == '__main__':
    main()
