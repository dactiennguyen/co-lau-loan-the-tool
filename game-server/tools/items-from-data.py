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

Bảng [gear] (chỉ số riêng từng món: khoảng chính, dòng phụ, cường hoá; docs/rules/items.md#chỉ-số-riêng-từng-món)
sinh từ SUBS, PLUS, RANGE dưới đây.

Chỉ số cố định của món (mã bốc 0): chỉ số chính = giữa khoảng Hiếm +0 của loại và bậc (khoảng đo ở cửa hàng và trên đồ thật, như
các món của tools/shops-from-docs.py); chỉ số phụ = mẫu hay gặp nhất trên đồ thật (trung vị), không có mẫu thì không có
phụ. Bậc 101 chưa có khoảng: lấy đúng mẫu đo (một mẫu mỗi món), món chưa đo thì đoán theo các mẫu cùng bậc.

Món đã khai ở chỗ khác của world.toml giữ nguyên. Ghi đè vùng giữa hai dòng đánh dấu (không có thì thêm vào cuối):

    python3 game-server/tools/items-from-data.py

Chỉ viết lại vùng bảng đồ rơi và nhóm vật phẩm (vùng vật phẩm đã được sửa tay sau lần sinh cuối, chạy cả file sẽ đè mất):

    python3 game-server/tools/items-from-data.py --drops

Chỉ viết lại vùng [gear] (SUBS, PLUS, RANGE khớp đúng vùng hiện tại, gồm bậc 151 của vũ khí và 5 ô đồ của 6 bộ 151):

    python3 game-server/tools/items-from-data.py --gear
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TOOLS = Path(__file__).resolve().parent
WORLD = TOOLS.parent / 'data/world.toml'
ITEMS_BEGIN = '# ---- Vật phẩm còn lại của game gốc: sinh bằng tools/items-from-data.py, đừng sửa tay. Bắt đầu ----'
ITEMS_END = '# ---- Vật phẩm còn lại của game gốc: hết ----'
DROPS_BEGIN = '# ---- Bảng đồ rơi: sinh bằng tools/items-from-data.py, đừng sửa tay. Bắt đầu ----'
DROPS_END = '# ---- Bảng đồ rơi: hết ----'
GEAR_BEGIN = '# ---- Chỉ số riêng từng món: sinh bằng tools/items-from-data.py, đừng sửa tay. Bắt đầu ----'
GEAR_END = '# ---- Chỉ số riêng từng món: hết ----'

# Bản làm lại đổi tên game "Cờ Lau Loạn Thế" thành "Anh Hùng Loạn Thế" (người dùng chọn 02/12): tên danh hiệu mang tên
# game đổi theo; data/items.json giữ tên gốc. Ảnh động của danh hiệu (9260, 9263) vẫn vẽ chữ "Cờ Lau".
RENAME = {427: 'Tân binh Anh Hùng', 430: 'Anh Hùng Loạn Thế'}


def item_name(gid, it):
    return RENAME.get(gid, it['name'])


SLOT = {0: 'hat', 1: 'armor', 2: 'weapon', 3: 'ring', 8: 'shoes', 9: 'necklace'}
STAT = {1: 'power', 2: 'inner', 3: 'agility', 4: 'vitality', 5: 'attack', 6: 'defense', 7: 'evasion', 8: 'crit',
        9: 'hp'}
MAIN = {'hat': 6, 'armor': 6, 'shoes': 6, 'weapon': 5, 'ring': 5, 'necklace': 5}
# Khoảng chỉ số chính phẩm Hiếm +0 theo bậc cấp mặc [Đo: s2c/1190 và đồ thật]. Giày như Nón, Dây chuyền như Nhẫn.
RANGE = {
    # Vũ khí bậc 151 (6 vũ khí bản làm lại, món 738–743): khoảng bậc 101 × 1,3, làm tròn [project đặt 11/12].
    'weapon': {1: (7, 11), 21: (12, 20), 51: (20, 34), 101: (22, 38), 151: (29, 49)},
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
# Nhẫn Luyện Ngục và sinh lực (tầng 5, 6 = 748, 749 của bản làm lại, 12/12; docs/rules/luyen-nguc.md#tầng-5-6).
LN_RINGS = {375: 50, 402: 100, 405: 150, 408: 200, 748: 250, 749: 300}
# Không rơi từ quái: chế ở Pháp sư (Băng Kiếm), vé vào Luyện Ngục [Đo F3: không món nào trong 1.123 trang bị nhặt].
NO_DROP = {292, 375, 402, 405, 408, 748, 749}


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
    if it['id'] in LN_RINGS:
        # Nhẫn Luyện Ngục: chỉ sinh lực [Đo: 375 = 50, 402 = 100 trên header trận và Chợ trời]; 405, 408 [Đoán: thêm 50 mỗi tầng];
        # 748, 749 tầng 5, 6 của bản làm lại [project đặt 12/12].
        hp = LN_RINGS[it['id']]
        return {'hp': hp}, f'sinh lực {hp} [Đo 375, 402; 405, 408 Đoán; 748, 749 project đặt]'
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
            if gid in LN_RINGS:
                parts.append('fixed = true')
            if it['durability'] != 60:
                parts.append(f'durability = {it["durability"]}')
            if it['durability'] > 0 and it['g'] != 1:
                parts.append(f'hammers = {it["g"]}')
            if it['gender'] in (0, 1):
                parts.append(f'gender = {it["gender"]}')
            out += [f'# {note}', '[[item]]', f'id = {sid(gid)}', f'name = {s(item_name(gid, it))}',
                    'equip = { ' + ', '.join(parts) + ' }', '']
        else:
            out += ['[[item]]', f'id = {sid(gid)}', f'name = {s(item_name(gid, it))}']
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
    # Từ 121 chưa có trận nào: đống Xu khóa theo bước đo được (min +87, max +107 mỗi 10 cấp) [Đoán]. Bậc cuối tới 250
    # để quái M3 Cổ Phong (125–209, 02/12) cũng có bảng; giữ một bậc vì chưa đo [Đoán].
    (121, 250, (0.40, 1166, 1426), (0.20, [415]), None, 0.029, 0.003, (0.70, 3), 0.015),
]
MATERIALS = {n: [591 + n, 597 + n, 603 + n, 609 + n] for n in range(1, 7)}

# [[item_group]]: nhóm vật phẩm đặt tên cho rương rơi (docs/rules/drops.md#nhóm-vật-phẩm): (mã nhóm, tên, các mã).
ITEM_GROUPS = [
    *((f'nguyen_lieu_{n}', f'Nguyên liệu Bậc {n}', MATERIALS[n]) for n in range(1, 7)),
    ('trung_thu', 'Trứng thú', [10003, 10004, 5, 6, 12]),
    ('thuoc', 'Thuốc', [1, 2, 0, 10001]),
    ('bua_bao_ve', 'Bùa bảo vệ', [35, 36, 37, 38]),
    ('chuyen_hoa', 'Chuyển hoá trang bị', [616, 617, 618]),
    ('linh_chau', 'Linh Châu', [18, 19, 20]),
    ('bao_ruong', 'Bảo rương', [720, 721, 722, 730, 642]),
    ('tien', 'Tiền', [41, 40]),
]


def chest(name, rows):
    """Một rương từ các dòng đo độc lập (tỉ lệ, tên nhóm, phần TOML của món): ra = 1 − tích (1 − tỉ lệ), nhóm giữ tỉ lệ
    đo làm phần (weight, %), nên trong rương nhóm hay ra hơn vẫn ra nhiều hơn và trận không ra gì của rương giữ y như đo."""
    none = 1.0
    for c, _, _ in rows:
        none *= 1 - c
    groups = [f'  {{ name = "{n}", weight = {round(c * 100, 2):g}, {what} }},' for c, n, what in rows]
    return ['[[drop_band.chests]]', f'name = "{name}"', f'chance = {round(1 - none, 4):g}', 'groups = [', *groups, ']', '']


def drops_block(game) -> str:
    tiers = {}
    for it in game:
        if it['type'] in SLOT and not dead(it) and it['id'] not in NO_DROP:
            tiers.setdefault(it['level'], []).append(sid(it['id']))
    ids = lambda xs: ', '.join(map(str, xs))
    out = [DROPS_BEGIN, '',
           '# Nhóm vật phẩm đặt tên (crates/core/src/ground/config.rs ItemGroup, docs/rules/drops.md#nhóm-vật-phẩm): một',
           '# nhóm trong rương trỏ tới bằng item_group = "mã"; sửa danh sách ở đây là mọi rương trỏ tới đổi theo. Mã lặp lại',
           '# là món đó nhiều phần hơn.', '']
    for key, name, items in ITEM_GROUPS:
        out += ['[[item_group]]', f'key = "{key}"', f'name = "{name}"', f'items = [{ids(items)}]', '']
    out += ['# Bảng đồ rơi theo cấp quái, kiểu rương (docs/rules/drops.md#rương-rơi). Mỗi nhóm cấp có hai rương: Rương đồ',
            '# (đá, trang bị, trứng, nguyên liệu, bình) và Rương tiền (Xu khóa). Mỗi trận thắng mỗi rương bốc chance một',
            '# lần; ra thì bốc đúng một nhóm theo weight (so với tổng weight của rương), rồi một món đều trong nhóm (items,',
            '# mã lặp lại để ra đúng tỉ lệ đo; hay item_group), số lượng đều trong min..max (mặc định 1). Một trận rơi tối',
            '# đa 2 món. Mã 41 là Xu khóa (vào ví lúc nhặt). Trang bị rơi ra có hệ ngẫu nhiên và phẩm chất quality (mặc',
            '# định 1 Hiếm), đã khoá giao dịch khi nhặt. drops riêng của [[mob]] rơi thêm. Không rơi gì khi thua, bỏ chạy,',
            '# tỷ thí, boss thế giới, hay khi cao hơn quái quá reward_max_gap (20) cấp.',
            '# Đổi từ bảng đo (các dòng bốc độc lập): chance của rương = 1 − tích (1 − tỉ lệ đo) các dòng gộp vào, weight của',
            '# nhóm = tỉ lệ đo (%), nên phần trận rương không ra gì giữ y như đo, nhưng trận ra nhiều dòng cùng lúc nay chỉ',
            '# còn một món mỗi rương. Số đo: 1–20 theo G1 (93 trận thắng ở M1, M2: Xu khóa 44%, Đá 20%, trang bị 10%, Trứng',
            '# Gà 2%); 21 trở lên theo log app 01–27/11 (~120.000 trận thắng; tỉ lệ là phần trận có món đó). Từ cấp 21 gần',
            '# như không đổi: Xu khóa 40%, Đá 20%, nguyên liệu 70%. Trang bị đúng bậc: quái 1–20 rơi đồ cấp 1, 21–50 đồ cấp',
            '# 21, 51–100 đồ cấp 51 (thấy 30/30, 30/31, 57/60 món của bậc), từ 101 không rơi trang bị. Đá tối đa cấp 5.',
            '# Nguyên liệu từ cấp 21: Bậc 1 tới 50, Bậc 2 tới 100, Bậc 3 từ 101, ×2–6. Trứng Linh Điểu và Bình Huyết Linh',
            '# (Rỗng) từ cấp 31. Xem docs/rules/drops.md.', '']
    for lo, hi, xu, stone, equip, egg, egg2, mat, flask in BANDS:
        rows = [(stone[0], 'Đá', f'items = [{ids(stone[1])}]')]
        if equip:
            rows.append((equip[0], f'Trang bị cấp {equip[1]}', f'items = [{ids(tiers[equip[1]])}]'))
        if mat:
            rows.append((mat[0], f'Nguyên liệu Bậc {mat[1]}', f'item_group = "nguyen_lieu_{mat[1]}", min = 2, max = 6'))
        rows.append((egg, 'Trứng Gà', 'items = [10003]'))
        if egg2:
            rows.append((egg2, 'Trứng Linh Điểu', 'items = [10004]'))
        if flask:
            rows.append((flask, 'Bình Huyết Linh', 'items = [16]'))
        out += ['[[drop_band]]', f'min_level = {lo}', f'max_level = {hi}', '']
        out += chest('Rương đồ', rows)
        out += chest('Rương tiền', [(xu[0], 'Xu khóa', f'items = [41], min = {xu[1]}, max = {xu[2]}')])
    out.append(DROPS_END)
    return '\n'.join(out)


# ---- [gear]: chỉ số riêng từng món (docs/rules/items.md#chỉ-số-riêng-từng-món) ----
# Dòng phụ phẩm chất Hiếm +0, theo (ô, bậc): (số dòng phụ, [(chỉ số, min, max, weight, always)]).
# Bậc 1, 21, 51: log app 02–27/11 và captures (889 món +0, tách theo uuid; scratchpad items2/applog-stats.md);
# khoảng thuộc tính chung cho cường lực, nội lực, thân pháp, thể lực; weight = số lần thấy (chỉ số trong bộ của loại
# mà chưa thấy lần nào: 1 hay 2 [Đoán]). Bậc 101: 145 món +0 ở Chợ trời 30/11 (Quý chia 1,15, Sử Thi chia 1,30):
# Nón, Áo luôn có sinh lực, Giày luôn có thân pháp, Nhẫn, Dây chuyền luôn có chí mạng (always), thêm một dòng bốc.
ATTR = ('power', 'inner', 'agility', 'vitality')


def attrs(lo, hi, w):
    return [(a, lo, hi, w[i], False) for i, a in enumerate(ATTR)]


SUBS = {
    ('weapon', 1): (1, attrs(6, 10, (17, 10, 8, 2)) + [('defense', 6, 10, 1, False), ('crit', 2, 2, 2, False)]),
    ('hat', 1): (1, attrs(4, 8, (9, 7, 2, 8)) + [('hp', 47, 75, 22, False), ('crit', 1, 1, 5, False)]),
    ('armor', 1): (1, attrs(4, 6, (5, 7, 8, 14)) + [('hp', 75, 125, 31, False)]),
    ('shoes', 1): (1, [('agility', 4, 8, 10, False), ('vitality', 4, 8, 7, False), ('hp', 45, 73, 5, False),
                       ('crit', 1, 1, 1, False)]),
    ('ring', 1): (1, attrs(8, 14, (7, 6, 7, 8)) + [('crit', 1, 1, 21, False)]),
    ('necklace', 1): (1, [('power', 8, 14, 5, False), ('inner', 8, 14, 4, False), ('agility', 8, 14, 5, False),
                          ('hp', 34, 39, 2, False), ('crit', 1, 1, 2, False)]),
    ('weapon', 21): (1, attrs(8, 14, (9, 12, 8, 2)) + [('defense', 8, 14, 1, False), ('crit', 1, 3, 6, False)]),
    ('hat', 21): (1, attrs(8, 13, (2, 2, 5, 4)) + [('hp', 107, 147, 9, False), ('crit', 1, 1, 2, False)]),
    ('armor', 21): (1, attrs(6, 9, (3, 1, 1, 6)) + [('hp', 128, 200, 11, False)]),
    ('shoes', 21): (1, [('agility', 8, 12, 4, False), ('vitality', 8, 12, 4, False), ('hp', 92, 143, 6, False),
                        ('crit', 1, 1, 1, False)]),
    ('ring', 21): (1, attrs(13, 23, (3, 3, 4, 5)) + [('crit', 1, 1, 14, False)]),
    ('necklace', 21): (1, [('power', 13, 23, 3, False), ('inner', 13, 23, 5, False), ('agility', 13, 23, 4, False),
                           ('hp', 57, 69, 2, False), ('crit', 1, 1, 8, False)]),
    # Vũ khí bậc 51: 2 dòng phụ, thuộc tính và phòng thủ 10–18 (n 200, bốc đều), mã theo tỉ lệ 4:4:4:2:2:1.
    ('weapon', 51): (2, attrs(10, 18, (4, 4, 4, 2)) + [('defense', 10, 18, 1, False), ('crit', 2, 4, 2, False)]),
    ('hat', 51): (1, attrs(12, 20, (5, 8, 4, 12)) + [('hp', 148, 239, 28, False), ('crit', 1, 3, 8, False)]),
    ('armor', 51): (1, attrs(9, 15, (7, 5, 3, 4)) + [('hp', 162, 266, 26, False)]),
    # Sinh lực Giày bậc 51: trần 228 theo một Giày Anh Hùng +6 (483 − 255) [Đo MN1, 30/11].
    ('shoes', 51): (1, [('agility', 12, 18, 4, False), ('vitality', 12, 18, 2, False), ('hp', 157, 228, 7, False),
                        ('crit', 1, 3, 1, False)]),
    ('ring', 51): (1, attrs(19, 31, (4, 6, 6, 8)) + [('crit', 1, 3, 21, False)]),
    # Sinh lực Dây chuyền bậc 51: 1 mẫu (69) [Đoán khoảng 69–110].
    ('necklace', 51): (1, attrs(19, 31, (4, 3, 1, 1)) + [('hp', 69, 110, 1, False), ('crit', 2, 3, 3, False)]),
    ('weapon', 101): (3, attrs(16, 26, (27, 29, 35, 12)) + [('defense', 16, 26, 8, False), ('crit', 3, 5, 9, False)]),
    ('hat', 101): (2, [('hp', 171, 281, 1, True)] + attrs(7, 13, (9, 4, 2, 8))),
    ('armor', 101): (2, [('hp', 142, 236, 1, True)] + attrs(4, 8, (10, 2, 10, 7))),
    ('shoes', 101): (2, [('agility', 7, 13, 1, True), ('hp', 173, 276, 9, False), ('vitality', 7, 13, 12, False),
                         ('inner', 7, 13, 2, False), ('power', 7, 13, 1, False), ('crit', 1, 1, 1, False)]),
    ('ring', 101): (2, [('crit', 2, 4, 1, True), ('hp', 354, 518, 12, False)] + attrs(19, 31, (1, 1, 1, 2))),
    ('necklace', 101): (2, [('crit', 2, 4, 1, True), ('hp', 339, 479, 3, False)] + attrs(19, 31, (6, 3, 1, 1))),
    # Vũ khí bậc 151 [project đặt 11/12]: như bậc 101 (3 dòng phụ, cùng weight), mỗi khoảng × 1,3 làm tròn.
    ('weapon', 151): (3, attrs(21, 34, (27, 29, 35, 12)) + [('defense', 21, 34, 8, False), ('crit', 4, 7, 9, False)]),
}


def x13(v):
    """`v` × 1,3 làm tròn nửa lên (luật bậc 151)."""
    return (v * 13 + 5) // 10


# Nón, Áo, Giày, Nhẫn, Dây chuyền bậc 151 (48 món của 6 bộ đồ 151, món 750–797) [project đặt]: như bậc 101 của ô đó (cùng số
# dòng phụ, cùng dòng always, cùng weight), khoảng chính và mọi khoảng phụ × 1,3 làm tròn nửa lên, như vũ khí bậc 151.
GEAR151 = ('hat', 'armor', 'shoes', 'ring', 'necklace')
for _slot in GEAR151:
    _lo, _hi = RANGE[_slot][101]
    RANGE[_slot][151] = (x13(_lo), x13(_hi))
    _subs, _pool = SUBS[(_slot, 101)]
    SUBS[(_slot, 151)] = (_subs, [(s, x13(lo), x13(hi), w, a) for (s, lo, hi, w, a) in _pool])

# Cường hoá: tổng cộng thêm ở +1, +2, … (phẩm chất Hiếm), như nhau cho chính và phụ, mọi loại món cùng bậc [Đo log
# app: bậc 51 +1…+6 (đậm nhất +5, +6: n 8–10, bước +5→+6 n 37–49), bậc 21 vài ô, bậc 101 vũ khí +5→+6 và +6→+10].
# Bậc 51 +6→+7 [Đo MN1, 30/11, 6 món]: tấn công +9, phòng thủ, thuộc tính +7, sinh lực +65, chí mạng +1; +8 sinh lực theo
# bước đó (+65), bậc 101 sinh lực +7, +8 = bậc 51 × 1,2, chí mạng như bậc 51.
# Ô còn lại [Đoán]: bậc 51 +4 tấn công, +7, +8 theo bước +5→+6 (khớp biên khoảng đo được: tấn công +7 46–54, +8 52–66,
# phòng thủ +7 38–45, thuộc tính +8 37–42), +9…+12 chia đều tới biên +12 của bản alpha (tấn công 149–163, phòng thủ
# 116–124, thuộc tính 89–97), sinh lực theo phòng thủ × 8,5; bậc 21 theo dãy của một Nhẫn alpha +0…+8; bậc 1 = bậc 21
# × 0,56 (tỉ lệ khoảng chính); bậc 101 = bậc 51 × 1,2 trừ tấn công và thuộc tính (khớp hai bước đo).
# Bậc 1 tấn công +1, +2 và chí mạng +1, +2 [Đo J3: Nhẫn Trơn +0 5/1, +1 6/2, +2 8/2, docs/app/events/16-upgrade.md].
PLUS = {
    1: {'attack': [1, 3, 6, 10], 'defense': [1, 3, 5, 8], 'attr': [1, 2, 4, 7], 'hp': [10, 25, 40, 65],
        'crit': [1, 1, 1, 1]},
    21: {'attack': [3, 6, 11, 17, 24, 31, 39, 47], 'defense': [3, 5, 9, 14, 20, 26, 32, 39],
         'attr': [2, 4, 8, 12, 17, 23, 29, 35], 'hp': [20, 45, 75, 115, 160, 210, 265, 320],
         'crit': [1, 1, 1, 2, 2, 3, 3, 4]},
    51: {'attack': [3, 7, 13, 20, 28, 37, 46, 55, 80, 105, 130, 156],
         'defense': [3, 7, 12, 18, 24, 31, 38, 45, 64, 83, 102, 120],
         'attr': [2, 5, 9, 14, 20, 27, 34, 41, 54, 67, 80, 93],
         'hp': [25, 55, 90, 140, 195, 255, 320, 385, 535, 695, 855, 1015],
         'crit': [1, 2, 2, 3, 3, 4, 5, 5, 6, 6, 7, 8]},
    101: {'attack': [4, 9, 16, 24, 34, 45, 61, 77, 93, 109, 133, 157, 181, 205, 235, 265],
          'defense': [4, 8, 14, 22, 29, 37, 46, 54, 77, 100, 122, 144, 170, 196, 222, 248],
          'attr': [3, 6, 11, 17, 24, 32, 42, 52, 63, 73, 88, 103, 118, 133, 153, 173],
          'hp': [30, 66, 108, 168, 234, 306, 384, 462, 642, 834, 1026, 1218, 1410, 1602, 1794, 1986],
          'crit': [1, 2, 2, 3, 3, 4, 5, 5, 6, 6, 7, 8, 9, 10, 11, 12]},
    # Bậc 151 (vũ khí 738–743) = bậc 101 × 1,3, làm tròn nửa lên, tới +16 [project đặt 11/12].
    151: {'attack': [5, 12, 21, 31, 44, 59, 79, 100, 121, 142, 173, 204, 235, 267, 306, 345],
          'defense': [5, 10, 18, 29, 38, 48, 60, 70, 100, 130, 159, 187, 221, 255, 289, 322],
          'attr': [4, 8, 14, 22, 31, 42, 55, 68, 82, 95, 114, 134, 153, 173, 199, 225],
          'hp': [39, 86, 140, 218, 304, 398, 499, 601, 835, 1084, 1334, 1583, 1833, 2083, 2332, 2582],
          'crit': [1, 3, 3, 4, 4, 5, 7, 7, 8, 8, 9, 10, 12, 13, 14, 16]},
}


def rng(stat, lo, hi, w=1, always=False):
    extra = (f', weight = {w}' if w != 1 else '') + (', always = true' if always else '')
    return f'{{ stat = "{stat}", min = {lo}, max = {hi}{extra} }}'


def gear_block() -> str:
    out = [GEAR_BEGIN, '',
           '# Chỉ số riêng từng món (crates/core/src/gear, docs/rules/items.md#chỉ-số-riêng-từng-món). Món rơi ra hay mua',
           '# ở cửa hàng có mã bốc riêng: chỉ số chính bốc đều trong khoảng của loại và bậc, rồi `subs` dòng phụ từ `pool`',
           '# (dòng always trước, còn lại theo weight, không trùng). Phẩm chất nhân cả khoảng và phần cường hoá. Món mã 0',
           '# (quà, món có từ trước) dùng chỉ số cố định của [[item]]. Đồ rơi và đồ cửa hàng đều Hiếm [Đo: 137/137 bản ghi',
           '# trên đất, 43/43 món mua ở NPC]: không có bảng drop_quality.',
           '[gear]', 'quality_percent = [100, 100, 115, 130]   # Thường, Hiếm, Quý, Sử Thi [Đo: 638/638 bản ghi]',
           'shop_quality = 1',
           '# "Đúng hệ nhân vật: +x% chỉ số trang bị" theo phẩm chất: x = 0 trên mọi đồ Hiếm, 5 trên một Nhẫn Quý chế tạo',
           '# [Đo: bản ghi s2c/9, s2c/42]; Thường, Sử Thi [Đoán].',
           'element_match_percent = [0, 0, 5, 5]',
           '',
           '# Phẩm chất thấp nhất để món kích bộ cùng hệ (đếm vào bộ, có dòng bộ). Món thấp hơn không hiện dòng bộ nào (06/12).',
           '# Chủ game chọn 05/12: chỉ Sử Thi (3). Thưởng đúng hệ không xét mức này, chỉ theo element_match_percent ở trên',
           '# (chủ game đặt 07/12: Quý cũng +5% như game gốc).',
           'active_quality = 3',
           '',
           '# Bộ cùng hệ: Cẩm nang "đủ 4 món cùng hệ thì +8% tấn công và +8% sinh lực". Một nhân vật Lôi mặc 6 món Lôi phẩm',
           '# Hiếm không được cộng gì (tấn công, HP khớp công thức không thưởng; y = z = 0 trên mọi bản ghi đồ Hiếm) [Đo MN1,',
           '# 30/11], nên chỉ tính món từ Quý [Đoán: min_quality]. Bậc 6 món (B, C trong bản ghi) chưa biết số: chưa khai.',
           '[[gear.sets]]',
           'need = 4',
           'attack_percent = 8',
           'hp_percent = 8',
           'min_quality = 2',
           '',
           '# Bậc 6 món (m = 6, `B`, `C` trong bản ghi món) [Đo 05/12, Áo Tử Thần +15 Sử Thi, Bộ cùng hệ (6/6)]: "Đủ 6 món: thêm +4%',
           '# tấn công, +4% sinh lực", cộng dồn lên bậc 4 (đủ 6 món: tổng +12%, +12%).',
           '[[gear.sets]]',
           'need = 6',
           'attack_percent = 4',
           'hp_percent = 4',
           'min_quality = 2',
           '']
    for (slot, tier), (subs, pool) in SUBS.items():
        lo, hi = RANGE[slot][tier]
        out += ['[[gear.kinds]]', f'slot = "{slot}"', f'tier = {tier}', f'main = {rng(STAT[MAIN[slot]], lo, hi)}',
                f'subs = {subs}', 'pool = [', *(f'  {rng(*p)},' for p in pool), ']', '']
    for tier, rows in PLUS.items():
        for key, add in rows.items():
            for stat in (ATTR if key == 'attr' else (key,)):
                out += ['[[gear.plus]]', f'tier = {tier}', f'stat = "{stat}"', f'add = {add}', '']
    out.append(GEAR_END)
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
    if '--drops' in sys.argv:
        # Chỉ viết lại vùng bảng đồ rơi (vùng vật phẩm đã sửa tay sau khi sinh: chạy cả file sẽ đè mất).
        WORLD.write_text(replace(WORLD.read_text(), DROPS_BEGIN, DROPS_END, drops_block(game)))
        print(f'{len(BANDS)} bậc đồ rơi, {len(ITEM_GROUPS)} nhóm vật phẩm')
        return
    if '--gear' in sys.argv:
        # Chỉ viết lại vùng [gear] (chỉ số riêng từng món), giữ nguyên vùng vật phẩm đã sửa tay.
        WORLD.write_text(replace(WORLD.read_text(), GEAR_BEGIN, GEAR_END, gear_block()))
        print(f'{len(SUBS)} loại trang bị có khoảng')
        return
    obs = json.loads((TOOLS / 'item-stats-observed.json').read_text())
    text = WORLD.read_text()
    have = defined_ids(text)
    text = replace(text, ITEMS_BEGIN, ITEMS_END, items_block(game, have, obs))
    text = replace(text, DROPS_BEGIN, DROPS_END, drops_block(game),
                   old_start='# Bảng đồ rơi theo cấp quái. Mỗi lần bốc (rolls) độc lập')
    text = replace(text, GEAR_BEGIN, GEAR_END, gear_block())
    WORLD.write_text(text)
    added = items_block(game, have, obs).count('[[item]]')
    print(f'{added} món mới, {len(BANDS)} bậc đồ rơi, {len(SUBS)} loại trang bị có khoảng')


if __name__ == '__main__':
    main()
