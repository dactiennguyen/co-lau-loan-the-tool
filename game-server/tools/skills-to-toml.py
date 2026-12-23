#!/usr/bin/env python3
"""Sinh các khối [[skill]] của data/world.toml từ data/skills.json (gói s2c/30 của game gốc, 3 cây × 9 kỹ năng ×
20 cấp). Đọc hiệu ứng từ câu mô tả từng cấp (14 dạng câu); server sinh lại đúng câu đó (`SkillDef::describe`).

    python3 game-server/tools/skills-to-toml.py > /tmp/skills.toml
"""
import json, re, sys
from pathlib import Path

src = Path(__file__).resolve().parents[2] / 'data' / 'skills.json'
trees = json.loads(src.read_text())['trees']

FORMS = [
    ('damage', r'Tấn công và gây (\d+) sát thương cho đối phương'),
    ('areas_range', r'phá hủy từ (\d+) đến (\d+) vùng (\d+)x(\d+) các quân cờ'),
    ('areas_fixed', r'phá hủy (\d+) vùng (\d+)x(\d+) các quân cờ'),
    ('random', r'phá hủy ngẫu nhiên từ (\d+) đến (\d+) quân cờ'),
    ('rows', r'phá hủy (\d+) hàng ngang các quân cờ'),
    ('cols', r'phá hủy (\d+) hàng dọc các quân cờ'),
    ('drain', r'có (\d+)% cơ hội hấp thu (\d+) sinh lực'),
    ('weaken', r'có (\d+)% cơ hội làm đối phương bị giảm (\d+) lực phòng thủ trong (\d+) lượt'),
    ('heal_percent', r'Phục hồi (\d+)% sinh lực cho bản thân'),
    ('buff_attack', r'Tăng (\d+) lực tấn công trong (\d+) lượt'),
    ('buff_defense', r'Tăng (\d+) lực phòng thủ cho nhân vật trong (\d+) lượt'),
    ('buff_evasion', r'Tăng (\d+) né tránh cho nhân vật trong (\d+) lượt'),
    ('sap', r'Triệt tiêu (\d+)% năng lượng của kẻ thù'),
    ('fire', r'Biến từ (\d+) đến (\d+) quân cờ thành kiếm lửa, và có (\d+)% cơ hội đi tiếp (\d+) lượt'),
    ('keep', r'Được đi tiếp sau khi dùng'),
]


# Khác game gốc (chủ game chọn 18/12/2026): Hỏa Kiếm Thuật cấp nào cũng mạnh hơn cấp trước. Game gốc dừng số kiếm lửa ở
# 8–10 từ cấp 9 và chỉ tăng % đi tiếp mỗi 2 cấp, nên 9 lần nâng (cấp 2, 4, 8, 10, 12, …, 20) không được gì. Ở đây số kiếm
# tăng đúng ở các cấp đó; % đi tiếp giữ như gốc (51 → 60). Client chép câu mô tả mới vào Resources/SkillTree.txt.
FIRE = {1001: ([5, 5, 6, 6, 6, 7, 7, 7, 8, 8, 8, 9, 9, 9, 9, 10, 10, 10, 10, 11],
               [7, 8, 8, 9, 9, 9, 9, 10, 10, 11, 11, 11, 11, 12, 12, 12, 12, 13, 13, 13])}


def arr(xs):
    """Một số nếu mọi cấp như nhau, không thì mảng 20 số."""
    return str(xs[0]) if len(set(xs)) == 1 else '[' + ', '.join(map(str, xs)) + ']'


def table(fields):
    return '{ ' + ', '.join(f'{k} = {v}' for k, v in fields) + ' }'


out = []
for el, tree in trees.items():
    for k in tree:
        lv = k['levels']
        per = {}
        for L in lv:
            d = L['description']
            for name, rx in FORMS:
                m = re.search(rx, d)
                if m:
                    per.setdefault(name, []).append([int(x) for x in m.groups()])
        for name, vals in per.items():
            assert len(vals) == len(lv), (k['id'], name)
        if k['id'] in FIRE:
            lo, hi = FIRE[k['id']]
            per['fire'] = [[a, b, v[2], v[3]] for a, b, v in zip(lo, hi, per['fire'])]
        lines = [
            '[[skill]]',
            f'id = {k["id"]}',
            f'name = "{k["name"]}"',
            f'element = {el}',
        ]
        if k['prerequisite'] >= 0:
            lines.append(f'requires = {k["prerequisite"]}')
        lines += [
            f'max_level = {len(lv)}',
            f'points = {arr([L["cost"] for L in lv])}',
            f'level = {arr([L["requiredLevel"] for L in lv])}',
            f'mp = {arr([L["mana"] for L in lv])}',
        ]
        col = lambda name, i: [v[i] for v in per[name]]
        if 'damage' in per:
            lines.append(f'damage = {arr(col("damage", 0))}')
        if 'heal_percent' in per:
            lines.append(f'heal_percent = {arr(col("heal_percent", 0))}')
        if 'areas_range' in per:
            lines.append('areas = ' + table([('width', col('areas_range', 2)[0]), ('height', col('areas_range', 3)[0]),
                                             ('min', arr(col('areas_range', 0))), ('max', arr(col('areas_range', 1)))]))
        if 'areas_fixed' in per:
            lines.append('areas = ' + table([('width', col('areas_fixed', 1)[0]), ('height', col('areas_fixed', 2)[0]),
                                             ('count', arr(col('areas_fixed', 0)))]))
        if 'random' in per:
            lines.append('random = ' + table([('min', arr(col('random', 0))), ('max', arr(col('random', 1)))]))
        if 'rows' in per:
            lines.append(f'rows = {arr(col("rows", 0))}')
        if 'cols' in per:
            lines.append(f'cols = {arr(col("cols", 0))}')
        if 'fire' in per:
            assert set(col('fire', 3)) == {1}
            lines.append('fire = ' + table([('min', arr(col('fire', 0))), ('max', arr(col('fire', 1)))]))
            lines.append(f'keep_turn = {arr(col("fire", 2))}')
        if 'keep' in per:
            lines.append('keep_turn = 100')
        for stat in ('attack', 'defense', 'evasion'):
            if f'buff_{stat}' in per:
                lines.append('buff = ' + table([('stat', f'"{stat}"'), ('amount', arr(col(f'buff_{stat}', 0))),
                                                ('turns', arr(col(f'buff_{stat}', 1)))]))
        if 'weaken' in per:
            lines.append('weaken = ' + table([('chance', arr(col('weaken', 0))), ('amount', arr(col('weaken', 1))),
                                              ('turns', arr(col('weaken', 2)))]))
        if 'drain' in per:
            lines.append('drain = ' + table([('chance', arr(col('drain', 0))), ('hp', arr(col('drain', 1)))]))
        if 'sap' in per:
            lines.append(f'sap = {arr(col("sap", 0))}')
        out.append('\n'.join(lines))
sys.stdout.write('\n\n'.join(out) + '\n')
