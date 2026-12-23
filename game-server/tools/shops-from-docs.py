#!/usr/bin/env python3
"""Sinh các cửa hàng NPC của game gốc ([[shop]]) và trang bị chúng bán ([[item]]) trong data/world.toml, từ bảng
docs/app/events/15-shops.md (14 cửa hàng, sinh từ byte của s2c/1190; Giáp, Trang sức theo bảng open beta) và data/items.json (bảng vật phẩm của game):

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

# Game gốc có loại tiền thứ ba, tài liệu docs/app gọi là "Xu khóa" (mã tiền 1): mua bằng nó thì món bị khoá giao dịch. Bản
# làm lại đã bỏ loại tiền đó, nên không sinh 6 cửa hàng trả bằng nó (mã 7, 9–13, cột giá 'khoa' của 15-shops.md) và các
# dòng Dược phẩm trả bằng nó (ô 4, 5, 6).
# (mã cửa hàng, NPC, tên như dòng menu, bảng trong 15-shops.md, cột giá: 'xu' hay None = bảng vật phẩm).
# Thứ tự như menu của NPC: Lái Buôn 106 → Vũ khí [Xu], Dược phẩm, Cửa hàng [Kim]; Bà Tư Hạnh 103 → Nón,
# Giáp, Trang sức. Giáp và Trang sức theo bảng open beta (đo 03/12: Giày trong Giáp, Dây
# chuyền và Luyện Ngục Tầng 1 trong Trang sức, menu "Nhẫn" đổi tên "Trang sức"); Vũ khí, Nón vẫn bảng alpha.
SHOPS = [
    (0, 106, 'Vũ khí [Xu]', 'Vũ Khí', 'xu'),
    (6, 106, 'Dược phẩm', 'Vật Phẩm 6', None),
    (8, 106, 'Cửa hàng [Kim]', 'Vật Phẩm 8', None),
    (1, 103, 'Nón Nam [Xu]', 'Nón Nam', 'xu'),
    (2, 103, 'Nón Nữ [Xu]', 'Nón Nữ', 'xu'),
    (3, 103, 'Giáp Nam [Xu]', 'Giáp Nam, open beta', 'xu'),
    (4, 103, 'Giáp Nữ [Xu]', 'Giáp Nữ, open beta', 'xu'),
    (5, 103, 'Trang sức [Xu]', 'Trang sức, open beta', 'xu'),
]
# Bảng trang bị -> (ô mặc, chỉ số chính) theo loại của bảng vật phẩm (items.json `type`: 0 nón, 1 áo, 2 vũ khí,
# 3 nhẫn, 8 giày, 9 dây chuyền); bảng open beta trộn Áo với Giày, Nhẫn với Dây chuyền nên ô mặc theo từng món.
GEAR = ['Vũ Khí', 'Nón Nam', 'Nón Nữ', 'Giáp Nam, open beta', 'Giáp Nữ, open beta', 'Trang sức, open beta']
SLOTS = {0: ('hat', 'defense'), 1: ('armor', 'defense'), 2: ('weapon', 'attack'), 3: ('ring', 'attack'),
         8: ('shoes', 'defense'), 9: ('necklace', 'attack')}
STAT_NAMES = {'sức tấn công': 'attack', 'phòng thủ': 'defense', 'sinh lực': 'hp'}
# Chữ trong docs/app -> mã tiền của game gốc (game gốc gọi Kim là Lượng); mã 1 là loại tiền khoá đã bỏ, chỉ dùng trong
# file này để biết dòng nào không sinh.
CURRENCY = {'Xu': 0, 'Xu khóa': 1, 'Lượng': 2}
OLD_LOCKED = 1
# Mã tiền của game gốc -> currency ghi ra world.toml (0 Xu, 2 Kim).
OUT_CURRENCY = {0: 0, OLD_LOCKED: 0, 2: 2}
LOCK_ALWAYS = 10000
# Mã của game -> mã trên server (hai món trùng mã bình mẫu 1, 2 thì lấy 10000 + mã game, xem world.toml).
SERVER_ID = {1: 10001, 2: 10002}
# Món server chưa có công dụng: Bình Huyết Linh (Rỗng) và Băng Tâm (Bạch Hổ, chế Băng Kiếm), Khai Linh,
# Tẩy Linh, Bùa Tự Động, Ẩn Binh Phù. Tẩy Tủy Đan, Tẩy Kinh Đan, Túi vải đã dùng được (01/12) nên bán;
# Vé may mắn dùng cho Lật hình may mắn (02/12, docs/rules/lucky.md) nên bán; Linh Châu dùng cho Đổi hệ trang bị (04/12,
# docs/rules/smith.md#đổi-hệ-trang-bị) nên bán.
SKIP = {16: 'Bình Huyết Linh (Rỗng)', 21: 'Băng Tâm', 727: 'Bùa Tự Động 1 giờ', 731: 'Ẩn Binh Phù 7 ngày',
        732: 'Ẩn Binh Phù 30 ngày'}

# Giá open beta [Đo], thay giá alpha của 15-shops.md (docs/rules/shops.md#giá-open-beta):
#   - Cửa hàng [Kim]: đủ 23 dòng (ô, mã game, giá) của s2c/1190 đọc 30/11 (nick cấp 121), thứ tự như game.
#   - Dược phẩm, dòng trả tiền khoá (log app 20–25/11): Hoàn Linh Dược, Kim Đan Dược 1.000; Búa Sửa Chữa 500. Không sinh.
#   - Trang bị cấp 51 ở cửa hàng trả tiền khoá (log app 21–24/11, 48 lần): giá theo loại. Không sinh.
BETA_KIM = [
    (3, 7, 7), (305, 47, 30), (488, 645, 30), (565, 717, 30), (568, 727, 1), (571, 731, 15), (572, 732, 50),
    (566, 718, 50), (301, 35, 10), (302, 36, 45), (303, 37, 75), (304, 38, 250), (306, 39, 5), (307, 432, 10),
    (403, 433, 10), (569, 620, 10), (570, 621, 20), (480, 616, 30), (481, 617, 75), (482, 618, 250), (493, 18, 30),
    (494, 19, 30), (495, 20, 30),
]
# Dòng thêm của project, không có trong s2c/1190 của game gốc: (ô, mã game, giá, đứng sau dòng của mã này).
#   - Túi vải cấp 3 (619), 10 Kim như cấp 1, 2, 4, ngay sau cấp 2 [project đặt, 03/12: người dùng chọn bán vì game
#     gốc không có nguồn cấp 3 đã thấy]. Ô 567 là chỗ trống giữa ô 566 và 568 của bảng open beta (không dòng nào khác
#     dùng); game gốc để gì ở ô đó thì chưa biết (docs/rules/shops.md#giá-open-beta).
PROJECT_KIM = [(567, 619, 10, 433)]
BETA_POTION_KHOA = {0: 1000, 10001: 1000, 10002: 500}
BETA_GEAR51_KHOA = {'hat': 18800, 'armor': 20700, 'shoes': 20700, 'ring': 23500, 'necklace': 23500, 'weapon': 26300}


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
    for title in GEAR:
        for cells in t[title]:
            name, iid, level, stat = cells[0], int(cells[1]), int(cells[2]), cells[3]
            if iid in known or iid in gear_done:
                continue
            gear_done.add(iid)
            it = items[iid]
            slot, main = SLOTS[it['type']]
            assert it['name'] == name and it['level'] == level, (iid, name, level, it)
            m = re.match(r'^(.+) (\d+)–(\d+)$', stat)
            assert STAT_NAMES[m.group(1)] == main, (iid, stat)
            lo, hi = int(m.group(2)), int(m.group(3))
            # Mã tấm hình nón, áo, vũ khí của bảng game (đồ người khác thấy, docs/rules/multiplayer.md).
            look = f', graphic = {it["graphic"]}' if slot in ('hat', 'armor', 'weapon') and it['graphic'] > 0 else ''
            extra = ''
            if it['gender'] in (0, 1):
                extra += f', gender = {it["gender"]}'
            if it['durability'] not in (0, 60):
                extra += f', durability = {it["durability"]}'
            out += [f'# {stat}', '[[item]]', f'id = {iid}', f'name = {s(name)}',
                    f'equip = {{ slot = "{slot}", level = {level}{look}, {main} = {(lo + hi) // 2}{extra} }}', '']

    skipped = []
    shop_count = row_count = 0
    out += ['# Cửa hàng: id là mã cửa hàng của game gốc (byte đầu của s2c/1190), slot là ô cửa hàng (số gửi trong c2s/1190),',
            '# currency 0 Xu, 2 Kim; dòng có currency riêng thì theo dòng.', '']
    for code, npc, name, title, col in SHOPS:
        rows = []
        if col:
            cur = 0 if col == 'xu' else OLD_LOCKED
            beta = title.endswith('open beta')
            for cells in t[title]:
                iid = int(cells[1])
                slot, price = (cells[4], cells[5]) if col == 'xu' else (cells[6], cells[7])
                if slot == '—':
                    continue  # Luyện Ngục Tầng 1: chỉ bản [Xu]
                price = num(price)
                if cur == OLD_LOCKED and items[iid]['level'] == 51 and not beta:
                    price = BETA_GEAR51_KHOA[SLOTS[items[iid]['type']][0]]
                rows.append((int(slot), iid, price, cur))
        elif code == 8:
            kim = []
            for slot, iid, price in BETA_KIM:
                kim.append((slot, iid, price))
                kim += [(s_, i_, p_) for s_, i_, p_, after in PROJECT_KIM if after == iid]
            for slot, iid, price in kim:
                if iid in SKIP:
                    skipped.append(f'{SKIP[iid]} (ô {slot})')
                    continue
                rows.append((slot, SERVER_ID.get(iid, iid), price, 2))
            cur = 2
        else:
            cur = None
            for cells in t[title]:
                slot, iname, iid, price, money = int(cells[0]), cells[1], int(cells[2]), num(cells[3]), cells[4]
                if iid in SKIP:
                    skipped.append(f'{iname} (ô {slot})')
                    continue
                sid_ = SERVER_ID.get(iid, iid)
                if CURRENCY[money] == OLD_LOCKED:
                    continue  # dòng trả bằng loại tiền khoá của game gốc: bản làm lại không bán
                rows.append((slot, sid_, price, CURRENCY[money]))
            cur = max(set(r[3] for r in rows), key=lambda c: sum(r[3] == c for r in rows))
        out += [f'# {"Lái Buôn" if npc == 106 else "Bà Tư Hạnh"} {npc}: {name} (cửa hàng {code} của game gốc).',
                '[[shop]]', f'id = {code}', f'npc = {npc}', f'name = {s(name)}', f'currency = {OUT_CURRENCY[cur]}',
                'rows = [']
        # `cur`, `c` là mã tiền của game gốc: dòng của loại tiền khoá ghi ra là Xu kèm lock_rate luôn khoá.
        for slot, iid, price, c in rows:
            own = f', currency = {OUT_CURRENCY[c]}' if c != cur else ''
            lock = f', lock_rate = {LOCK_ALWAYS}' if c == OLD_LOCKED else ''
            out.append(f'  {{ slot = {slot}, item = {iid}{own}{lock}, price = {price} }},')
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
