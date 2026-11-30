#!/usr/bin/env python3
"""Sinh mọi vật phẩm còn dùng của game gốc chưa có trong data/world.toml, và bảng đồ rơi [[drop_band]].

Nguồn:
  - data/items.json (gốc repo): bảng it1 của game, bản 32, 731 món (407 "Ngừng dùng" bị bỏ qua). Lấy tên, loại, cấp
    mặc, giới tính, xếp chồng, độ bền.
  - tools/item-stats-observed.json: chỉ số đo trên đồ thật (+0) và khoảng của cửa hàng s2c/1190, rút từ các capture
    và header gear trước trận (app/cllt.db, captures/f3-2026-11-23); phẩm chất Quý chia 1,15, Sử Thi chia 1,30 để về
    Hiếm. Chi tiết: docs/rules/items.md#chỉ-số-trang-bị.
  - Bảng đồ rơi: 76.262 lần nhặt của 75.000+ trận thắng trong captures/f3-2026-11-23/data/cllt.db (bảng pickups nối
    battles theo ended_at), xem docs/rules/drops.md.

Chỉ số trang bị mới: chỉ số chính = giữa khoảng Hiếm +0 của loại và bậc (khoảng đo ở cửa hàng và trên đồ thật, như
các món của tools/shops-from-docs.py); chỉ số phụ = mẫu hay gặp nhất trên đồ thật (trung vị), không có mẫu thì không có
phụ. Bậc 101 chưa có khoảng: lấy đúng mẫu đo (một mẫu mỗi món), món chưa đo thì đoán theo các mẫu cùng bậc.

Món đã khai ở chỗ khác của world.toml giữ nguyên. Ghi đè vùng giữa hai dòng đánh dấu (không có thì thêm vào cuối):

    python3 game-server/tools/items-from-data.py
"""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = Path(__file__).resolve().parent
WORLD = TOOLS.parent / 'data/world.toml'
ITEMS_BEGIN = '# ---- Vật phẩm còn lại của game gốc: sinh bằng tools/items-from-data.py, đừng sửa tay. Bắt đầu ----'
ITEMS_END = '# ---- Vật phẩm còn lại của game gốc: hết ----'
DROPS_BEGIN = '# ---- Bảng đồ rơi: sinh bằng tools/items-from-data.py, đừng sửa tay. Bắt đầu ----'
DROPS_END = '# ---- Bảng đồ rơi: hết ----'

SLOT = {0: 'hat', 1: 'armor', 2: 'weapon', 3: 'ring', 8: 'shoes', 9: 'necklace'}
STAT = {1: 'power', 2: 'inner', 3: 'agility', 4: 'vitality', 5: 'attack', 6: 'defense', 7: 'evasion', 8: 'crit',
        9: 'hp'}
MAIN = {'hat': 6, 'armor': 6, 'shoes': 6, 'weapon': 5, 'ring': 5, 'necklace': 5}
# Khoảng chỉ số chính phẩm Hiếm +0 theo bậc cấp mặc [Đo: s2c/1190 và đồ thật]. Giày như Nón, Dây chuyền như Nhẫn.
RANGE = {
    'weapon': {1: (7, 11), 21: (12, 20), 51: (20, 34), 101: (22, 38)},
    'hat': {1: (3, 5), 21: (7, 11), 51: (11, 19), 101: (27, 45)},
    'shoes': {1: (3, 5), 21: (7, 11), 51: (11, 19), 101: (27, 45)},
    'armor': {1: (5, 9), 21: (8, 14), 51: (12, 20), 101: (38, 64)},
    'ring': {1: (5, 9), 21: (8, 14), 51: (11, 19), 101: (17, 28)},
    'necklace': {1: (5, 9), 21: (8, 14), 51: (11, 19), 101: (17, 28)},
}
# Bậc 101 đo 30/11 trên 145 món +0 của Chợ trời (s2c/1192, nick cấp 121), Quý chia 1,15, Sử Thi chia 1,30.
# Dự phòng khi thiếu khoảng (không còn dùng từ khi đo được bậc 101) [Đoán từ 6 mẫu: Tiên Mão 29, Mặt Nạ Tử Thần 37 (phòng thủ, về Hiếm); Lôi Kiếm 26; Ma Nhẫn
# 19, Nhẫn Tử Thần 24]. Áo theo Nón × 16/15 như bậc 51.
TIER101 = {'hat': 33, 'shoes': 33, 'armor': 35, 'weapon': 26, 'ring': 22, 'necklace': 22}
# Món mã game 1–4 trùng mã bộ mẫu: 10000 + mã.
SERVER_ID = {1: 10001, 2: 10002, 3: 10003, 4: 10004}
MONEY = {40, 41, 42, 44}
# Không rơi từ quái: chế ở Pháp sư (Băng Kiếm), vé vào Luyện Ngục [Đo F3: không món nào trong 1.123 trang bị nhặt].
NO_DROP = {292, 375, 402, 405, 408}


def s(v: str) -> str:
    return json.dumps(v, ensure_ascii=False)


def dead(it) -> bool:
    return 'ngừng dùng' in (it['name'] + ' ' + it['desc']).lower()


def sid(game_id: int) -> int:
    return SERVER_ID.get(game_id, game_id)


def defined_ids(text: str) -> set[int]:
    """Mã [[item]] khai ngoài vùng của công cụ này."""
    if ITEMS_BEGIN in text:
        a, b = text.index(ITEMS_BEGIN), text.index(ITEMS_END) + len(ITEMS_END)
        text = text[:a] + text[b:]
    ids, inside = set(), False
    for line in text.splitlines():
        if line.strip() == '[[item]]':
            inside = True
        elif inside and (m := re.match(r'id\s*=\s*(\d+)', line)):
            ids.add(int(m.group(1)))
            inside = False
    return ids


def equip_stats(it, slot, obs):
    level, o = it['level'], obs.get(str(it['id']))
    main_code = MAIN[slot]
    if it['id'] in (375, 402, 405, 408):
        # Nhẫn Luyện Ngục: chỉ sinh lực [Đo: 375 = 50, 402 = 100 trên header trận và Chợ trời]; 405, 408 [Đoán: thêm 50 mỗi tầng].
        hp = {375: 50, 402: 100, 405: 150, 408: 200}[it['id']]
        return {'hp': hp}, f'sinh lực {hp} [Đo 375, 402; 405, 408 Đoán]'
    stats, notes = {}, []
    if level in RANGE[slot]:
        lo, hi = RANGE[slot][level]
        stats[STAT[main_code]] = (lo + hi) // 2
        notes.append(f'{STAT[main_code]} {lo}–{hi} (giữa khoảng)')
    elif o and o.get('kind') == 'instance' and o['main'][0] == main_code:
        stats[STAT[main_code]] = o['main'][1]
        notes.append(f'{STAT[main_code]} {o["main"][1]} (1 mẫu, về Hiếm)')
    else:
        stats[STAT[main_code]] = TIER101[slot]
        notes.append(f'{STAT[main_code]} {TIER101[slot]} [Đoán theo mẫu cùng bậc]')
    if o and o.get('kind') == 'instance':
        for code, v in o['subs']:
            key = STAT[code]
            if key not in stats and v > 0:
                stats[key] = v
        if o['subs']:
            notes.append('phụ: ' + ', '.join(f'{STAT[c]} {v}' for c, v in o['subs']) + f' ({o["samples"]} mẫu)')
    return stats, '; '.join(notes)


def items_block(game, have, obs) -> str:
    out = [ITEMS_BEGIN, '',
           '# Mọi món còn dùng của bảng it1 (data/items.json, bản 32) chưa khai ở trên. Trang bị: chỉ số chính giữa',
           '# khoảng Hiếm +0, chỉ số phụ hay gặp nhất trên đồ thật (game gốc bốc ngẫu nhiên; ở đây cố định). Món khác',
           '# chưa có công dụng trên server (cánh, thú cưng, danh hiệu, rương, nguyên liệu Bậc 4–6…): xem',
           '# docs/rules/item-catalog.md. gender: 0 chỉ nam, 1 chỉ nữ.', '']
    for it in game:
        gid = it['id']
        if dead(it) or gid in MONEY or sid(gid) in have:
            continue
        slot = SLOT.get(it['type'])
        if slot:
            stats, note = equip_stats(it, slot, obs)
            parts = [f'slot = "{slot}"', f'level = {it["level"]}']
            parts += [f'{k} = {v}' for k, v in stats.items()]
            if it['durability'] != 60:
                parts.append(f'durability = {it["durability"]}')
            if it['gender'] in (0, 1):
                parts.append(f'gender = {it["gender"]}')
            out += [f'# {note}', '[[item]]', f'id = {sid(gid)}', f'name = {s(it["name"])}',
                    'equip = { ' + ', '.join(parts) + ' }', '']
        else:
            out += ['[[item]]', f'id = {sid(gid)}', f'name = {s(it["name"])}']
            if it['stack'] != 1:
                out.append(f'stack = {it["stack"]}')
            out.append('')
    out.append(ITEMS_END)
    return '\n'.join(out)


# (min, max cấp quái, Xu khóa (tỉ lệ, min, max), Đá (tỉ lệ, các mã có lặp để ra đúng tỉ lệ), trang bị (tỉ lệ, bậc),
#  Trứng Gà, Trứng Linh Điểu, nguyên liệu (tỉ lệ, bậc), Bình Huyết Linh (Rỗng)).
# 1–20: tỉ lệ G1 (93 trận đếm tay). 21+: log app 01–27/11 (~120.000 trận thắng quái thường, bỏ trận chênh > 20 cấp,
# cộng các lần nhặt bot ghi nhầm "Không nhặt được … hỏng"); trang bị là cận dưới (bot bỏ đồ sai giới tính/hệ).
# Đống Xu khóa: khoảng thường (trước 22/11 09:02; sau đó server nhân đôi mọi đống, xem drops.md).
BANDS = [
    (1, 10, (0.44, 121, 148), (0.20, [411, 411, 412]), (0.10, 1), 0.02, 0, None, 0),
    (11, 20, (0.44, 204, 250), (0.20, [412, 412, 412, 413]), (0.10, 1), 0.02, 0, None, 0),
    (21, 30, (0.40, 292, 357), (0.21, [413, 413, 413, 413, 413, 414, 414]), (0.039, 21), 0.030, 0, (0.69, 1), 0),
    (31, 40, (0.40, 379, 464), (0.21, [414, 414, 413]), (0.046, 21), 0.033, 0.003, (0.70, 1), 0.016),
    (41, 50, (0.40, 467, 571), (0.20, [414, 415]), (0.038, 21), 0.031, 0.003, (0.71, 1), 0.014),
    (51, 60, (0.39, 554, 678), (0.19, [415, 415, 415, 415, 414]), (0.017, 51), 0.029, 0.002, (0.69, 2), 0.010),
    (61, 70, (0.40, 642, 785), (0.20, [415]), (0.016, 51), 0.028, 0.003, (0.70, 2), 0.012),
    (71, 80, (0.40, 729, 891), (0.20, [415]), (0.018, 51), 0.027, 0.003, (0.71, 2), 0.014),
    (81, 90, (0.40, 817, 998), (0.19, [415]), (0.010, 51), 0.031, 0.003, (0.70, 2), 0.017),
    (91, 100, (0.40, 904, 1105), (0.20, [415]), (0.011, 51), 0.029, 0.003, (0.70, 2), 0.014),
    (101, 110, (0.40, 992, 1212), (0.20, [415]), None, 0.029, 0.003, (0.70, 3), 0.015),
    (111, 120, (0.40, 1079, 1319), (0.20, [415]), None, 0.029, 0.003, (0.70, 3), 0.015),
    # Từ 121 chưa có trận nào: đống Xu khóa theo bước đo được (min +87, max +107 mỗi 10 cấp) [Đoán].
    (121, 150, (0.40, 1166, 1426), (0.20, [415]), None, 0.029, 0.003, (0.70, 3), 0.015),
]
MATERIALS = {1: [592, 598, 604, 610], 2: [593, 599, 605, 611], 3: [594, 600, 606, 612]}


def drops_block(game) -> str:
    tiers = {}
    for it in game:
        if it['type'] in SLOT and not dead(it) and it['id'] not in NO_DROP:
            tiers.setdefault(it['level'], []).append(sid(it['id']))
    out = [DROPS_BEGIN, '',
           '# Bảng đồ rơi theo cấp quái. Mỗi lần bốc (rolls) độc lập: với xác suất chance rơi một món bốc đều trong items',
           '# (mã lặp lại để ra đúng tỉ lệ đo), số lượng bốc đều trong min..max (mặc định 1). Mã 41 là Xu khóa (vào ví',
           '# lúc nhặt). Trang bị rơi ra có hệ ngẫu nhiên và phẩm chất quality (mặc định 1 Hiếm), đã khoá giao dịch khi',
           '# nhặt. drops riêng của [[mob]] rơi thêm. Không rơi gì khi thua, bỏ chạy, tỷ thí, boss thế giới, hay khi cao',
           '# hơn quái quá reward_max_gap (20) cấp.',
           '# Số đo: 1–20 theo G1 (93 trận thắng ở M1, M2: Xu khóa 44%, Đá 20%, trang bị 10%, Trứng Gà 2%); 21 trở lên',
           '# theo log app 01–27/11 (~120.000 trận thắng; tỉ lệ là phần trận có món đó). Từ cấp 21 gần như không đổi:',
           '# Xu khóa 40%, Đá 20%, nguyên liệu 70%. Trang bị đúng bậc: quái 1–20 rơi đồ cấp 1, 21–50 đồ cấp 21, 51–100',
           '# đồ cấp 51 (thấy 30/30, 30/31, 57/60 món của bậc), từ 101 không rơi trang bị. Đá tối đa cấp 5. Nguyên liệu',
           '# từ cấp 21: Bậc 1 tới 50, Bậc 2 tới 100, Bậc 3 từ 101, ×2–6. Trứng Linh Điểu và Bình Huyết Linh (Rỗng)',
           '# từ cấp 31. Xem docs/rules/drops.md.', '']
    for lo, hi, xu, stone, equip, egg, egg2, mat, flask in BANDS:
        rolls = [f'  {{ chance = {xu[0]}, items = [41], min = {xu[1]}, max = {xu[2]} }},',
                 f'  {{ chance = {stone[0]}, items = [{", ".join(map(str, stone[1]))}] }},']
        if equip:
            rolls.append(f'  {{ chance = {equip[0]}, items = [{", ".join(map(str, tiers[equip[1]]))}] }},')
        rolls.append(f'  {{ chance = {egg}, items = [10003] }},')
        if egg2:
            rolls.append(f'  {{ chance = {egg2}, items = [10004] }},')
        if mat:
            rolls.append(f'  {{ chance = {mat[0]}, items = [{", ".join(map(str, MATERIALS[mat[1]]))}], min = 2, '
                         f'max = 6 }},')
        if flask:
            rolls.append(f'  {{ chance = {flask}, items = [16] }},')
        out += ['[[drop_band]]', f'min_level = {lo}', f'max_level = {hi}', 'rolls = [', *rolls, ']', '']
    out.append(DROPS_END)
    return '\n'.join(out)


def replace(text: str, begin: str, end: str, block: str, old_start: str | None = None) -> str:
    if begin in text:
        a, b = text.index(begin), text.index(end) + len(end)
        return text[:a] + block + text[b:]
    if old_start and old_start in text:
        # Lần đầu: thay vùng [[drop_band]] viết tay (từ dòng chú thích đầu tới hết band cuối).
        a = text.index(old_start)
        last = text.rindex('[[drop_band]]')
        b = text.index('\n]\n', last) + len('\n]\n')
        return text[:a] + block + '\n' + text[b:]
    return text.rstrip('\n') + '\n\n' + block + '\n'


def main():
    raw = json.loads((ROOT / 'data/items.json').read_text())
    game = raw['items']
    obs = json.loads((TOOLS / 'item-stats-observed.json').read_text())
    text = WORLD.read_text()
    have = defined_ids(text)
    text = replace(text, ITEMS_BEGIN, ITEMS_END, items_block(game, have, obs))
    text = replace(text, DROPS_BEGIN, DROPS_END, drops_block(game),
                   old_start='# Bảng đồ rơi theo cấp quái. Mỗi lần bốc (rolls) độc lập')
    WORLD.write_text(text)
    added = items_block(game, have, obs).count('[[item]]')
    print(f'{added} món mới, {len(BANDS)} bậc đồ rơi')


if __name__ == '__main__':
    main()
