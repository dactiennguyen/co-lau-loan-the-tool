#!/usr/bin/env python3
"""Sinh các cửa hàng NPC của game gốc ([[shop]]) và trang bị chúng bán ([[item]]) trong data/world.toml, từ bảng
docs/app/events/15-shops.md (14 cửa hàng, sinh từ byte của s2c/1190) và data/items.json (bảng vật phẩm của game):

  - mỗi cửa hàng: mã như byte đầu của s2c/1190, NPC, tên như dòng menu, các dòng hàng (ô cửa hàng, mã, giá, loại tiền);
  - trang bị: tên, mã, ô mặc theo bảng, cấp mặc, chỉ số chính = giữa khoảng đo được (game gốc bốc ngẫu nhiên trong
    khoảng và thêm một chỉ số phụ ngẫu nhiên; ở đây cố định, không có chỉ số phụ), giới tính và độ bền của items.json.
    Món đã khai ở chỗ khác của world.toml (đồ thưởng nhiệm vụ của tools/world-from-data.py) thì giữ định nghĩa đó.

Món chưa có công dụng trên server thì chưa bán (danh sách SKIP). Ghi đè vùng giữa hai dòng đánh dấu (không có thì thêm
vào cuối file):

    python3 game-server/tools/shops-from-docs.py
"""
import json
import re
import textwrap
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORLD = Path(__file__).resolve().parents[1] / 'data/world.toml'
BEGIN = '# ---- Cửa hàng của game gốc: sinh bằng tools/shops-from-docs.py, đừng sửa tay. Bắt đầu ----'
END = '# ---- Cửa hàng của game gốc: hết ----'

# (mã cửa hàng, NPC, tên như dòng menu, bảng trong 15-shops.md, cột giá: 'xu', 'khoa' hay None = bảng vật phẩm).
# Thứ tự như menu của NPC: Lái Buôn 106 → Vũ khí [Xu], [Xu khóa], Dược phẩm, Cửa hàng [Lượng]; Bà Tư Hạnh 103 → Nón,
# Giáp, Nhẫn, mỗi loại [Xu] rồi [Xu khóa].
SHOPS = [
    (0, 106, 'Vũ khí [Xu]', 'Vũ Khí', 'xu'),
    (7, 106, 'Vũ khí [Xu khóa]', 'Vũ Khí', 'khoa'),
    (6, 106, 'Dược phẩm', 'Vật Phẩm 6', None),
    (8, 106, 'Cửa hàng [Lượng]', 'Vật Phẩm 8', None),
    (1, 103, 'Nón Nam [Xu]', 'Nón Nam', 'xu'),
    (9, 103, 'Nón Nam [Xu khóa]', 'Nón Nam', 'khoa'),
    (2, 103, 'Nón Nữ [Xu]', 'Nón Nữ', 'xu'),
    (10, 103, 'Nón Nữ [Xu khóa]', 'Nón Nữ', 'khoa'),
    (3, 103, 'Giáp Nam [Xu]', 'Giáp Nam', 'xu'),
    (11, 103, 'Giáp Nam [Xu khóa]', 'Giáp Nam', 'khoa'),
    (4, 103, 'Giáp Nữ [Xu]', 'Giáp Nữ', 'xu'),
    (12, 103, 'Giáp Nữ [Xu khóa]', 'Giáp Nữ', 'khoa'),
    (5, 103, 'Nhẫn [Xu]', 'Nhẫn', 'xu'),
    (13, 103, 'Nhẫn [Xu khóa]', 'Nhẫn', 'khoa'),
]
# Bảng trang bị -> (ô mặc, chỉ số chính).
GEAR = {'Vũ Khí': ('weapon', 'attack'), 'Nón Nam': ('hat', 'defense'), 'Nón Nữ': ('hat', 'defense'),
        'Giáp Nam': ('armor', 'defense'), 'Giáp Nữ': ('armor', 'defense'), 'Nhẫn': ('ring', 'attack')}
STAT_NAMES = {'sức tấn công': 'attack', 'phòng thủ': 'defense'}
CURRENCY = {'Xu': 0, 'Xu khóa': 1, 'Lượng': 2}
# Mã của game -> mã trên server (hai món trùng mã bình mẫu 1, 2 thì lấy 10000 + mã game, xem world.toml).
SERVER_ID = {1: 10001, 2: 10002}
# Món server chưa có công dụng: Bình Huyết Linh (Rỗng) và Băng Tâm (Bạch Hổ, chế Băng Kiếm), Tẩy Tủy Đan, Tẩy Kinh
# Đan, Vé may mắn, Túi vải cấp 1, 2.
SKIP = {16: 'Bình Huyết Linh (Rỗng)', 21: 'Băng Tâm', 47: 'Tẩy Tủy Đan', 645: 'Tẩy Kinh Đan', 39: 'Vé may mắn',
        432: 'Túi vải cấp 1', 433: 'Túi vải cấp 2'}


def s(v: str) -> str:
    return json.dumps(v, ensure_ascii=False)


def num(v: str) -> int:
    return int(v.replace('.', ''))


def tables(md: str):
    """Bảng dưới mỗi dòng `**Tên** (cửa hàng …)`: tên (bảng Vật Phẩm thêm mã cửa hàng) -> các dòng (list ô)."""
    out, title, rows = {}, None, None
    for line in md.splitlines():
        m = re.match(r'^\*\*(.+?)\*\* \(cửa hàng ([\d và]+),', line)
        if m:
            title = m.group(1)
            if title == 'Vật Phẩm':
                title += ' ' + m.group(2)
            rows = out.setdefault(title, [])
            continue
        if title and line.startswith('|'):
            cells = [c.strip() for c in line.strip('|').split('|')]
            if cells[0] in ('Món', 'Ô') or set(cells[0]) <= set('-:'):
                continue
            rows.append(cells)
        elif title and rows and not line.strip():
            title = None
    return out


def defined_items(text: str) -> set:
    """Mã các [[item]] của world.toml nằm ngoài vùng sinh của file này."""
    if BEGIN in text:
        text = text[:text.index(BEGIN)] + text[text.index(END) + len(END):]
    return {int(m) for m in re.findall(r'^\[\[item\]\]\nid = (\d+)', text, re.M)}


def main():
    md = (ROOT / 'docs/app/events/15-shops.md').read_text()
    items = {i['id']: i for i in json.loads((ROOT / 'data/items.json').read_text())['items']}
    text = WORLD.read_text()
    known = defined_items(text)
    t = tables(md)
    out = [BEGIN, '',
           '# Trang bị bán ở Bà Tư Hạnh và Lái Buôn (docs/app/events/15-shops.md). Chỉ số chính = giữa khoảng đo được của',
           '# s2c/1190 (game gốc bốc ngẫu nhiên trong khoảng, thêm một chỉ số phụ ngẫu nhiên: ở đây cố định, không có phụ).',
           '# gender: 0 chỉ nam, 1 chỉ nữ (data/items.json). Không có giá bán lại: game gốc không có NPC mua lại đồ.', '']
    gear_done = set()
    for title, (slot, main) in GEAR.items():
        for cells in t[title]:
            name, iid, level, stat = cells[0], int(cells[1]), int(cells[2]), cells[3]
            if iid in known or iid in gear_done:
                continue
            gear_done.add(iid)
            it = items[iid]
            assert it['name'] == name and it['level'] == level, (iid, name, level, it)
            m = re.match(r'^(.+) (\d+)–(\d+)$', stat)
            assert STAT_NAMES[m.group(1)] == main, (iid, stat)
            lo, hi = int(m.group(2)), int(m.group(3))
            extra = ''
            if it['gender'] in (0, 1):
                extra += f', gender = {it["gender"]}'
            if it['durability'] not in (0, 60):
                extra += f', durability = {it["durability"]}'
            out += [f'# {stat}', '[[item]]', f'id = {iid}', f'name = {s(name)}',
                    f'equip = {{ slot = "{slot}", level = {level}, {main} = {(lo + hi) // 2}{extra} }}', '']

    skipped = []
    shop_count = row_count = 0
    out += ['# Cửa hàng: id là mã cửa hàng của game gốc (byte đầu của s2c/1190), slot là ô cửa hàng (số gửi trong c2s/1190),',
            '# currency 0 Xu, 1 Xu khóa (món mua bị khoá giao dịch), 2 Lượng; dòng có currency riêng thì theo dòng.', '']
    for code, npc, name, title, col in SHOPS:
        rows = []
        if col:
            cur = 0 if col == 'xu' else 1
            for cells in t[title]:
                iid = int(cells[1])
                slot, price = (cells[4], cells[5]) if col == 'xu' else (cells[6], cells[7])
                rows.append((int(slot), iid, num(price), cur))
        else:
            cur = None
            for cells in t[title]:
                slot, iname, iid, price, money = int(cells[0]), cells[1], int(cells[2]), num(cells[3]), cells[4]
                if iid in SKIP:
                    skipped.append(f'{iname} (ô {slot})')
                    continue
                rows.append((slot, SERVER_ID.get(iid, iid), price, CURRENCY[money]))
            cur = max(set(r[3] for r in rows), key=lambda c: sum(r[3] == c for r in rows))
        out += [f'# {"Lái Buôn" if npc == 106 else "Bà Tư Hạnh"} {npc}: {name} (cửa hàng {code} của game gốc).',
                '[[shop]]', f'id = {code}', f'npc = {npc}', f'name = {s(name)}', f'currency = {cur}', 'rows = [']
        for slot, iid, price, c in rows:
            own = f', currency = {c}' if c != cur else ''
            out.append(f'  {{ slot = {slot}, item = {iid}, price = {price}{own} }},')
        out += [']', '']
        shop_count += 1
        row_count += len(rows)
    note = 'Chưa bán (server chưa có công dụng): ' + ', '.join(skipped) + '.'
    out += [*('# ' + x for x in textwrap.wrap(note, 116)), '']
    out.append(END)

    block = '\n'.join(out) + '\n'
    if BEGIN in text:
        text = text[:text.index(BEGIN)] + block + text[text.index(END) + len(END) + 1:]
    else:
        text = text.rstrip('\n') + '\n\n' + block
    WORLD.write_text(text)
    print(f'{shop_count} cửa hàng, {row_count} dòng hàng, {len(gear_done)} trang bị mới, chưa bán {len(skipped)} dòng'
          f' -> {WORLD}')


if __name__ == '__main__':
    main()
