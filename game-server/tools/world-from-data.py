#!/usr/bin/env python3
"""Sinh phần thế giới thật của data/world.toml từ dữ liệu game gốc ở data/ (gốc repo):

  - bản đồ, NPC, cổng: data/maps.json (quét bản đồ bằng bot), kích thước theo lưới của s2c/11;
  - quái, boss: danh sách và số con mỗi khu ở data/maps.json, chỉ số đo trên các trận đã ghi (data/mobs.json,
    tools/mobs-from-battles.ts); quái chưa gặp lần nào thì ước lượng theo cấp;
  - nhiệm vụ: data/quests.json (tools/quests-from-logs.py);
  - đồ thưởng: data/items.json (bảng vật phẩm của game), chỉ số hay gặp nhất trên đồ thật (bảng ITEMS dưới).

Ghi đè vùng giữa hai dòng đánh dấu trong data/world.toml:

    python3 game-server/tools/world-from-data.py
"""
import json
import math
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORLD = ROOT / 'game-server/data/world.toml'
BEGIN = '# ---- Thế giới thật: sinh bằng tools/world-from-data.py, đừng sửa tay. Bắt đầu ----'
END = '# ---- Thế giới thật: hết ----'

# Bản đồ đưa vào server: mã gốc -> (rộng, cao); mã server = số sau "M". Kích thước = số cột, số hàng của lưới s2c/11
# × 32. Bản đồ mới thêm vào cuối để mã chỗ quái (spawn) cũ không đổi: [[map_boss]] ngoài vùng sinh trỏ tới mã đó.
# M15 Cổng Luyện Ngục và M18–M21 Luyện Ngục 1–4: tới bằng Bản đồ thế giới như game gốc (đánh quái cần Nhẫn Luyện
# Ngục: `[luyen_nguc]`, docs/rules/luyen-nguc.md). M22, M23 (Luyện Ngục 5, 6): không có quái ở cả hai lần vào (MP1 22/11 05:03, HB1 02/12 11:24). Biển dẫn tới Bản đồ
# thế giới ("Bản đồ", "Trở Về", "Sơn Vi") và cổng ra bị chặn 21, 22 của M22, M23 không sinh ở đây: viết tay trong khối
# "Bản đồ thế giới" của world.toml (docs/app/map-travel.md). M24 Hang Bạch Hổ: không có quái thường, chỉ boss Bạch Hổ lúc
# 21:00 (BACH_HO); cổng 23 ↔ 1006 của M15.
MAPS = {'M1': (4992, 736), 'M2': (2880, 1120), 'M25': (1536, 768), 'M4': (3840, 768), 'M10': (4992, 736),
        'M5': (4992, 736), 'M8': (4800, 960), 'M13': (4800, 960), 'M11': (4992, 736), 'M12': (2880, 1120),
        'M14': (4992, 736), 'M6': (3200, 1120), 'M7': (3200, 864),
        'M9': (5024, 960), 'M15': (1056, 640), 'M18': (960, 1504), 'M19': (960, 1504), 'M20': (960, 1504),
        'M21': (960, 1504), 'M3': (4800, 768), 'M22': (960, 1504), 'M23': (960, 1504), 'M24': (1440, 480)}
# Bản đồ có trước ngày 02/12: quái của chúng giữ mã của project (200…) như cũ, quái chỉ có ở bản đồ mới lấy mã sau.
OLD_MAPS = ('M1', 'M2', 'M25', 'M4', 'M10', 'M5', 'M8', 'M13', 'M11', 'M12', 'M14', 'M6', 'M7')
# Trận của hoangbt ngày 02/12 (captures/hb1-2026-12-02/mob-stats.json, công thức của tools/mobs-from-battles.ts; không có
# trong cllt.db nên không ở data/mobs.json). Luyện Ngục thua ngay lượt đầu (nhẫn hết độ bền): chỉ có HP, hệ; Tấn công,
# P.Thủ ước lượng theo cấp như quái chưa đo. P.Thủ của M9 ít mẫu, lệch nhiều: cũng ước lượng theo cấp.
# Cấp bản làm lại của quái M3 Cổ Phong (chủ game chọn 08/12, khác game gốc): game gốc gửi cấp 154–209 cho quái mà nhiệm vụ
# 60–63, 66 (cấp 131–146) bắt đánh, chênh 23–72 cấp nên người chơi chỉ còn ×0,10 sát thương (level_gap). Chỉ hạ cấp,
# Máu, Tấn công, P.Thủ giữ như đo (vốn ngang quái cấp 140–150); chênh với cấp nhiệm vụ còn +2 tới +9 như các bản đồ khác.
REMAKE_LEVEL = {'Heo Tinh': 133, 'Thỏ Tím': 135, 'Tê Giác Tinh': 137, 'Thủy Linh': 139, 'Tê Giác Yêu Vương': 141,
                'Hỏa Linh Chiến Binh': 143, 'Độc Xà': 146}
MEASURED_EXTRA = {
    'Khỉ Đầu Đàn': (5, 137, 4900, 1, 768, 4, 54, 7), 'Báo Xanh': (6, 143, 3917, 4, 1225, 4, 52, 2),
    'Nguyễn Bá Dực': (3, 135, 185000, 2, 1809, 17, 32, 3),
    'Ma Binh Nhất Cấp': (2, 30, 786, 1), 'Ma Binh Nhị Cấp': (2, 40, 820, 2), 'Ma Tướng Nhất Cấp': (2, 50, 1030, 4),
    'Ma Binh Tam Cấp': (2, 60, 1802, 1), 'Ma Binh Tứ Cấp': (2, 70, 1615, 2), 'Ma Tướng Nhị Cấp': (2, 80, 1686, 4),
    'Ác Ma Nhất Cấp': (2, 90, 2022, 2), 'Ác Ma Nhị Cấp': (2, 100, 2164, 4), 'Hỏa Hồng Trư': (2, 110, 3169, 1),
    'Ác Ma Tam Cấp': (2, 120, 2617, 2), 'Ác Ma Tứ Cấp': (2, 130, 3722, 4), 'Đại Địa Cự Hùng': (2, 140, 4966, 1),
    'Ngưu Ma Thống Lĩnh': (2, 150, 5491, 1),
}
# Máu, Tấn công, P.Thủ bản làm lại của 13 quái Luyện Ngục (chủ game chọn, khác game gốc; docs/rules/luyen-nguc.md#chỉ-số-quái):
# trung bình của quái thường ngoài Luyện Ngục (có chỗ đứng, không phải boss) trong ±5 cấp, mỗi con nhân cấp quái Luyện
# Ngục / cấp của nó, làm tròn. Số tính trên world.toml lúc đặt (gồm cả quái viết tay ngoài vùng sinh), nên ghi thẳng ở đây
# thay vì tính lại; Máu đo của game gốc vẫn ở MEASURED_EXTRA.
REMAKE_STATS = {
    'Ma Binh Nhất Cấp': (627, 80, 25),
    'Ma Binh Nhị Cấp': (870, 132, 28),
    'Ma Tướng Nhất Cấp': (1263, 168, 49),
    'Ma Binh Tam Cấp': (1436, 248, 55),
    'Ma Binh Tứ Cấp': (1712, 315, 54),
    'Ma Tướng Nhị Cấp': (1840, 401, 52),
    'Ác Ma Nhất Cấp': (1956, 426, 53),
    'Ác Ma Nhị Cấp': (2346, 390, 61),
    'Hỏa Hồng Trư': (2608, 673, 54),
    'Ác Ma Tam Cấp': (3365, 747, 60),
    'Ác Ma Tứ Cấp': (4123, 939, 68),
    'Đại Địa Cự Hùng': (5087, 906, 81),
    'Ngưu Ma Thống Lĩnh': (4356, 869, 79),
}
# Bạch Hổ Thống Lĩnh (docs/app/events/17-bach-ho.md, docs/rules/boss.md): (bản đồ, tên, cột, hàng, máu chung). Đến trong
# s2c/43 với ô (−1, −1): client đặt vào ô 2 còn trống, M24 chỉ có (17, 10) [Đo BH2, docs/app/mob-paths.md#m24]. Máu thật
# bị giấu (s2c/21 gửi −1, s2c/1275 phần nghìn): 5,4 triệu là tổng sát thương ước từ bảng công trạng phiên 21/11 (bậc 1:
# 24 người, top 10 = 335 nghìn; bậc 2: 53 người, top 10 = 2,56 triệu, hạng 50 = 15 nghìn; nội suy các hạng giữa) [Đoán].
# 4 bậc, ngưỡng và quà tham gia: mặc định của server (bach_ho_tiers) = số đo BH2.
BACH_HO = ('M24', 'Bạch Hổ Thống Lĩnh', 17, 10, 5_400_000)
# Boss thế giới lang thang (docs/rules/boss.md#boss-lang-thang), theo mô tả của chủ game 02/12: cả server một con mỗi
# loại, ra ở một trong các bản đồ, bị hạ thì 30 phút sau ra lại ở bản đồ khác, toàn server được báo; kết liễu rớt ngẫu
# nhiên 1 món. Tên, bản đồ, khu (79, 52, 11 trong s2c/45 nên khu 0–99) đã thấy trong lời báo của server gốc
# (captures/hb1-2026-12-02, tq-2026-12-02); chưa đánh trận nào nên Tấn công, P.Thủ ước theo cấp như boss, hình đoán
# (SPRITE_RULES). Món rớt: (mã, số lượng, trọng số); trang bị và nhẫn Luyện Ngục chia đều trọng số của nhóm [Đoán].
# Trang bị rớt: 12 món mỗi cấp, mỗi ô trang bị vài món (quái tối đa 20 loại đồ rơi, REWARD_ITEMS_MAX).
ROAM_GEAR = {51: (287, 278, 299, 302, 179, 187, 175, 63, 69, 354, 684, 706),
             101: (282, 288, 294, 303, 183, 189, 192, 93, 387, 390, 695, 715)}
ROAMING = [
    # (tên, cấp, máu chung, bản đồ, cấp trang bị rớt, nhẫn Luyện Ngục rớt, Xu rớt)
    ('Chằn Tinh', 75, 4_000_000, ('M8', 'M13', 'M11', 'M12'), 51, (402, 405), 30_000),
    ('Hà Bá Tướng', 110, 10_000_000, ('M7', 'M6'), 101, (408,), 60_000),
]
ROAM_RESPAWN_SECS = 1800


def roam_drops(gear_level, rings, xu):
    """Đá cấp 6, Xu (không khóa, mã 40), Trứng Linh Điểu / Thần Ưng, Nhẫn Luyện Ngục, trang bị, Rương Đá Nâng Cấp:
    mỗi nhóm trọng số 1."""
    gear = ROAM_GEAR[gear_level]
    return ([(416, 1, 1.0), (40, xu, 1.0), (10004, 1, 0.5), (5, 1, 0.5)] + [(r, 1, round(1 / len(rings), 4)) for r in rings]
            + [(g, 1, round(1 / len(gear), 4)) for g in gear] + [(730, 1, 1.0)])
QUESTS = range(2, 63)  # nhiệm vụ 2–62; 51–58 có phần điền ở FILL

# Nhiệm vụ 51–58 chưa bắt đủ (không nick nào đang ở đoạn đó: Tiheo1 qua 51–54 không có nhật ký, dừng ở 55): người dùng
# cho điền (02/12 tối "bịa 53 54 luôn và xem các nhiệm vụ trước mà bịa"). data/quests.json chỉ giữ dữ liệu thật; ở đây
# là phần điền, bắt được bản thật thì xoá mục tương ứng.
# - steps: {chỉ số bước: bước} thay bước thiếu, hay 'all': cả danh sách bước. Bước cùng dạng data/quests.json; 'mob' là
#   tên quái trên bản đồ, 'text' có thể khác (tên trong nhiệm vụ khác tên quái: "Lão Thỏ Tinh" của 61 là Thỏ Tím).
# - reward: nội suy theo nhiệm vụ đã biết. Nhiệm vụ thường: EXP = 7.370 + 88 × (cấp − 103), tiền = 3.480 + 28 × (cấp −
#   103) (47, 48, 49, 60, 61 lệch dưới 3%); nhiệm vụ kết thúc một vùng (45, 50, 59) ≈ 2,48 lần. Làm tròn chục như game.
# [Đoán] 51, 52, 55: phần thiếu theo khuôn các nhiệm vụ cùng vùng (bước cuối "Báo cáo với Tướng Quân Lê Viễn" như 44–50,
#   55, 59–62; mỗi loại quái 20 con như 51, 55, 60–62; "Mầm Xanh" của 52 không có trên bản đồ nào đã quét: Mầm Yêu M6).
# [Bịa] 53, 54 (kết vùng Tân Trạch như 49–50 kết Nguyệt Đàm: tỷ thí lính, đội trưởng, hạ boss Lôi Tướng), 56–58 (Lam Lĩnh
#   trước 59 "Sau nhiều ngày quan sát, Nguyễn Bá Dực đã đưa ra quyết định cuối cùng").
LE_VIEN = {'text': 'Báo cáo với Tướng Quân Lê Viễn', 'kind': 'talk', 'npc': 162, 'npc_name': 'Tướng Quân Lê Viễn'}


# Khoá 'xu_khoa' là tên trường của data/quests.json: game gốc trả tiền nhiệm vụ bằng loại tiền khoá riêng ("Xu khóa"). Bản
# làm lại đã bỏ loại tiền đó, world.toml ghi số này vào `xu` của reward (trả Xu).
def _reward(level, final=False):
    k = 2.48 if final else 1
    return {'exp': int(round(k * (7370 + 88 * (level - 103)), -1)), 'xu_khoa': int(round(k * (3480 + 28 * (level - 103)), -1)),
            'item_sets': []}


def _level(n):
    return {'text': f'Đạt cấp độ {n}', 'kind': 'level', 'level': n}


def _kill(mob, n, text=None):
    return {'text': text or f'Tiêu diệt {mob}', 'kind': 'kill', 'mob': mob, 'count': n}


def _duel(npc, mob, n=1):
    return {'text': f'Đánh bại {mob}', 'kind': 'duel', 'npc': npc, 'mob': mob, 'count': n}


def _talk(npc, name, say=None):
    return {'text': f'Nói chuyện với {name}', 'kind': 'talk', 'npc': npc, 'npc_name': name, **({'say': say} if say else {})}


FILL = {
    51: {'steps': {3: LE_VIEN}, 'reward': _reward(113)},
    52: {'steps': {0: _level(115), 1: _kill('Mầm Xanh', 20), 2: _kill('Tiểu Mã Diện', 20),
                   3: LE_VIEN}, 'reward': _reward(115)},
    53: {'name': 'Phá Thủy Trại Tân Trạch',
         'description': 'Kho lương bị đốt, quân Thủy trại Tân Trạch kéo ra phản công. Hãy đánh tan lính canh và hạ Đội '
                        'Trưởng Hà Bá để mở đường vào sâu trong Tân Trạch.',
         'steps': {'all': [_level(117), _kill('Thủy Xà', 20), _duel(139, 'Lính Tân Trạch', 3),
                           _duel(157, 'Đội Trưởng Hà Bá'), LE_VIEN]}, 'reward': _reward(117)},
    54: {'name': 'Lôi Tướng Tân Trạch',
         'description': 'Đội Trưởng Hà Bá khai ra kẻ cầm đầu Thủy quân là Lôi Tướng. Hạ được hắn, Tân Trạch sẽ yên ổn.',
         'steps': {'all': [_level(119), _kill('Cam Xà', 20), _kill('Lôi Tướng', 1, 'Đánh bại Lôi Tướng'),
                           _talk(128, 'Thống Lĩnh Thiết Phong',
                                 'Lôi Tướng đã ngã, Thủy quân tan rã.\nTân Trạch nguyện theo Long Uyên.\n'
                                 'Phía tây còn thành Lam Lĩnh, hãy cẩn trọng.'),
                           dict(LE_VIEN, say='Tân Trạch đã yên.\nGiờ chỉ còn Lam Lĩnh và Cổ Phong.\n'
                                             'Hãy nghỉ ngơi rồi lên đường.')]},
         'reward': _reward(119, final=True)},
    55: {'reward': _reward(121)},
    56: {'name': 'Lòng Dân Lam Lĩnh',
         'description': 'Người dân Lam Lĩnh nhắc tới Nguyễn Bá Dực bằng sự kính trọng. Hãy gặp Trưởng Làng Trần Phúc để '
                        'hiểu vì sao.',
         'steps': {'all': [_level(123), _talk(163, 'Trưởng Làng Trần Phúc',
                                              'Nguyễn Bá Dực không thu thuế nặng, không bắt lính.\n'
                                              'Năm mất mùa, chính hắn mở kho phát gạo.\n'
                                              'Nếu ngươi đến để gây chiến, dân làng sẽ không theo ngươi.'),
                           _kill('Báo Nâu', 20), LE_VIEN]}, 'reward': _reward(123)},
    57: {'name': 'Thú Dữ Núi An Viễn',
         'description': 'Bầy thú dữ trên núi An Viễn quấy nhiễu dân làng. Giúp dân trừ hại để Nguyễn Bá Dực thấy thành ý '
                        'của Long Uyên.',
         'steps': {'all': [_level(125), _kill('Khỉ Đầu Đàn', 20), _kill('Báo Xanh', 15),
                           _talk(163, 'Trưởng Làng Trần Phúc', 'Đa tạ ngươi.\nTa sẽ kể chuyện này với Nguyễn Bá Dực.'),
                           LE_VIEN]}, 'reward': _reward(125)},
    58: {'name': 'Người Đứng Đầu Lam Lĩnh',
         'description': 'Nguyễn Bá Dực đã nghe chuyện. Hắn muốn tận mắt xem người của Long Uyên là ai.',
         'steps': {'all': [_level(127), _talk(116, 'Nguyễn Bá Dực',
                                              'Ngươi giúp dân ta, ta ghi nhận.\n'
                                              'Nhưng quy thuận là chuyện lớn, ta cần thêm thời gian quan sát.'),
                           _kill('Báo Xanh', 20), LE_VIEN]}, 'reward': _reward(127)},
    62: {'reward': _reward(135)},
}


def filled(quests):
    """data/quests.json với phần điền của FILL (bản thật đủ bước, đủ thưởng thì giữ nguyên)."""
    out = dict(quests)
    for qid, f in FILL.items():
        q = dict(out.get(qid) or {'id': qid, 'name': f['name'], 'steps': []})
        for k in ('name', 'description'):
            if f.get(k) and not q.get(k):
                q[k] = f[k]
        steps = list(f['steps']['all']) if 'all' in f.get('steps', {}) else list(q['steps'])
        for i, st in f.get('steps', {}).items():
            if i != 'all':
                steps += [{'kind': 'unknown'}] * (i + 1 - len(steps))
                steps[i] = st
        q['steps'] = steps
        q.setdefault('giver', 162)  # Tướng Quân Lê Viễn giao mọi nhiệm vụ của đoạn này (bước cuối báo cáo ông)
        if not q.get('reward') and f.get('reward'):
            q['reward'] = f['reward']
        q['filled'] = True
        out[qid] = q
    for qid, q in out.items():
        if any(st.get('mob') in QUEST_MOB for st in q['steps']):
            q = out[qid] = dict(q)
            # Chữ bước cũng đổi theo tên trên bản đồ (06/12, chủ game: nhiệm vụ và quái phải cùng tên; game gốc lệch).
            q['steps'] = [dict(st, mob=QUEST_MOB[st['mob']], mob_type=None, text=st['text'].replace(st['mob'], QUEST_MOB[st['mob']]))
                          if st.get('mob') in QUEST_MOB else st for st in q['steps']]
    return out

# Nhiệm vụ tân thủ của game 1.2.0: không có trong log bot (data/quests.json), viết tay theo ảnh máy 02/12.
NEWBIE_QUEST = [
    '# Nhiệm vụ tân thủ của game 1.2.0 (docs/rules/quests.md#nhiệm-vụ-tân-thủ): tên bước, thưởng đo trên máy 02/12',
    '# (captures/pn1-2026-12-02 t01–t10: "Bạn vừa hoàn thành nhiệm vụ: Nhiệm vụ tân thủ / 88 kinh nghiệm / 630" tiền khoá của game',
    '# gốc; bản làm lại trả Xu).',
    '# Bốn bước theo REA 1.2.0 (com.g.u.sqe/sqa: Cẩm nang, Bản thân, tab Chỉ số, tab Kỹ năng; client gửi c2s/1194 mỗi bước).',
    '# Người giao (Hương Lão Trần Bá) do project đặt.',
    '[[quest]]',
    'id = 1',
    'name = "Nhiệm vụ tân thủ"',
    'giver = 102',
    'steps = [',
    '  { kind = "open", panel = "guide", text = "Mở bảng thông tin hướng dẫn" },',
    '  { kind = "open", panel = "character", text = "Mở bảng thông tin nhân vật" },',
    '  { kind = "open", panel = "stats", text = "Mở bảng thông tin nhân vật" },  # chữ: ảnh t08 chỉ thấy "Mở bảng t…"',
    '  { kind = "open", panel = "skills", text = "Mở bảng thông tin nhân vật" },  # chữ: ảnh t09 chỉ thấy "Mở bảng t…"',
    ']',
    'reward = { exp = 88, xu = 630 }',
    '',
]

# Mã loại quái của game gốc (tham số bước diệt quái của s2c/39) chưa có trong data/quests.json: suy ra (Kẻ Quấy Phá
# theo dãy 4, 5, 6 của M2; Hào Trưởng nằm giữa 87 Võ Quan và 90 Tiên phong Hồng Giang).
EXTRA_TYPES = {'Kẻ Quấy Phá': 7, 'Hào Trưởng phía Bắc': 88, 'Hào Trưởng phía Nam': 89}
# Sơn Tặc là trận tính giờ: không có đòn kiếm của quái để đo Tấn công.
ATTACK = {'Sơn Tặc': 15}
# Quái không có trận nào trong dữ liệu và không có trong danh sách quái của bản đồ: (cấp, hệ) suy luận.
# NPC tỷ thí chưa đánh trận nào: (cấp, hệ) đoán. Cấp theo bước "Đạt cấp độ" của nhiệm vụ (49: 107, 50: ~110), hệ như
# Lính thành Vọng Nguyệt (4) gần đó [Đoán].
GUESS = {'Lính canh Hồng Giang': (29, 2), 'Lính Nguyệt Đàm': (107, 4), 'Phó tướng Trác Nham': (108, 4),
         'Tướng Quân Nguyệt Đàm': (110, 4), 'Lính Tân Trạch': (116, 4), 'Đội Trưởng Hà Bá': (118, 4)}  # 2 cuối: nhiệm vụ 53 bịa
# Tên quái trong bước nhiệm vụ khác tên trên bản đồ: tham số bước diệt quái là loại − 1 (61 "Lão Thỏ Tinh" tham số 50 =
# Thỏ Tím loại 51, như Tiểu Mã Diện 43/44 của 60) [Đo]; "Mầm Xanh" của 52 không có trên bản đồ nào: Mầm Yêu [Đoán].
QUEST_MOB = {'Lão Thỏ Tinh': 'Thỏ Tím', 'Mầm Xanh': 'Mầm Yêu'}
# Bản đồ chưa bắt được ô sinh (s2c/43 0.0.7) thì đặt tạm: M1, M2 theo bảng này (tên, x từ, x tới, y); bản đồ khác chia đều
# theo bề ngang, đứng ở hàng của boss (không có boss thì hàng NPC cao nhất). Nay mọi bản đồ của MAPS đều có ô sinh.
SPAWNS = {}
SPOTS = {
    'M1': [('Gà Điên', 1700, 2300, 608), ('Heo Mọi', 2300, 2900, 608), ('Kẻ Gây Rối', 2900, 3500, 608),
           ('Sơn Tặc', 3500, 4000, 608), ('Chỉ Huy Sơn Tặc', 4000, 4700, 608)],
    'M2': [('Heo Mọi', 150, 600, 800), ('Sơn Tặc', 600, 1050, 800), ('Sói Xám', 1050, 1500, 800),
           ('Cóc Xanh', 2000, 2700, 384), ('Cua Càng', 2100, 2800, 800), ('Kẻ Quấy Phá', 300, 1400, 1056)],
}

# Đồ thưởng: chỉ số hay gặp nhất trên đồ thật (đồ game gốc có chỉ số chính trong một khoảng cộng một chỉ số phụ bốc
# ngẫu nhiên; ở đây cố định). Mã là mã của game (data/items.json).
ITEMS = {
    48: ('hat', {'defense': 3, 'inner': 5}),       # Nón Lá (nam)
    99: ('hat', {'defense': 3, 'inner': 4}),       # Khăn Vòng (nữ)
    147: ('armor', {'defense': 6, 'agility': 4}),  # Áo Hào Kiệt (nam)
    198: ('armor', {'defense': 6, 'hp': 79}),      # Áo Lụa (nữ)
    670: ('shoes', {'defense': 5, 'hp': 45}),      # Giày Hào Kiệt (nam)
    672: ('shoes', {'defense': 5, 'hp': 70}),      # Giày Lụa (nữ)
    306: ('ring', {'attack': 8, 'crit': 1}),       # Nhẫn Trơn
    700: ('necklace', {'attack': 9, 'crit': 1}),   # Dây Chuyền Trơn
    246: ('weapon', {'attack': 7, 'power': 7}),    # Đao Đại Hiệp
    249: ('weapon', {'attack': 11, 'power': 9}),   # Chùy Gỗ
    252: ('weapon', {'attack': 11, 'agility': 10}),  # Cành Gai
    255: ('weapon', {'attack': 9, 'agility': 8}),  # Kiếm Hào Kiệt
    261: ('weapon', {'attack': 10, 'inner': 9}),   # Rìu Âu Lạc
    264: ('weapon', {'attack': 11, 'power': 7}),   # Muôi Sắt
    273: ('weapon', {'attack': 8, 'power': 8}),    # Ngư Tinh Kiếm
}
# Tên trong dòng phần thưởng -> mã, theo giới tính của món (data/items.json: 0 nam, 1 nữ, 2 cả hai).
MALE = {'Áo Hào Kiệt': 147, 'Giày Hào Kiệt': 670, 'Nón Lá': 48}
FEMALE = {'Áo Lụa': 198, 'Giày Lụa': 672, 'Khăn Vòng': 99}


# Hộp thoại NPC như s2c/57 của game gốc (captures n1-2026-11-01, docs/app/events/14-npc.md;
# docs/rules/npc-menu.md): mã NPC -> (lời, các nút). Một nút là chữ, hay (chữ, lời của menu con hoặc None, các nút
# con). Nút không có nút con là việc chưa có ở bản này. NPC không có ở đây nói "Xin chào" với một nút OK.
# Khác game gốc: không có các nút cửa hàng trả bằng loại tiền khoá của game gốc (đã bỏ loại tiền đó), và "Luyện đá" là
# một dòng lá (game gốc có hai dòng con theo loại tiền trả phí).
NPC_DIALOGS = {
    102: ('Chào mừng con đến với Thanh Khê\nNếu cần gì hãy tới tìm ta.',
          ['Mã quà tặng', 'Đổi Kim', 'Nhiệm vụ hàng ngày', 'Điểm năng động']),
    103: ('Nếu con cần mua trang phục hãy tới tìm ta.',
          [('Nón', None, ['Nón Nam\n[Xu]', 'Nón Nữ\n[Xu]']),
           ('Giáp', None, ['Giáp Nam\n[Xu]', 'Giáp Nữ\n[Xu]']),
           ('Trang sức', None, ['Trang sức\n[Xu]'])]),
    106: ('Ở chỗ ta có rất nhiều món đồ tốt.',
          [('Vũ khí', None, ['Vũ khí\n[Xu]']), 'Dược phẩm', 'Cửa hàng [Kim]']),
    161: ('Cậu muốn ta giúp việc gì.',
          [('Nâng cấp', None, ['Nâng cấp [Thường]', 'Nâng cấp [Cẩn thận]', 'Chuyển hoá trang bị']),
           'Luyện đá',
           'Tách đá',
           ('Chế tạo', None, ['Chế tạo cánh',
                              ('Chế tạo trang bị', 'Cậu muốn chế tạo món gì?', ['Nón', 'Áo', 'Vũ khí', 'Nhẫn']),
                              'Chế Băng Kiếm', 'Đổi Băng Tâm lấy bình rỗng'])]),
    104: ('Xin chào.', ['Chợ trời', 'Bán\nvật phẩm', 'Đang bán', 'Kho đồ']),
    # Vệ Binh Lê Dũng (DT1, docs/app/events/20-dau-truong.md): game gốc còn dòng "Vào doanh trại" trước "Vào Đấu Trường";
    # bản này chưa có sứ quân nên bỏ dòng đó (game-server/docs/rules/arena.md). Hai dòng do `[arena]` làm.
    111: ('Ngươi muốn về doanh trại của sứ quân hay vào Đấu Trường?', ['Vào Đấu Trường', 'Đóng']),
    # NPC châu của Tranh hùng 12 châu (`[clan_siege] chau.npc`, docs/rules/clan.md#12-châu): hai dòng do server làm.
    **{npc: ('Sứ quân đã khởi binh châu này vào Công thành ở chỗ ta khi tới giờ.', ['Vào Công thành', 'Rời Công thành', 'Đóng'])
       for npc in (131, 132, 133, 134, 147, 117, 136, 137, 138, 139, 118, 140)},
}


# Tấm hình (`sprite` của [[mob]]): hình trận N, hình đi trên bản đồ N + 8. Thứ tự: đo từ s2c/22 của các trận đã ghi
# (data/mob-sprites.json, tools/sprites-from-battles.ts), rồi sprite của data/maps.json (bot quét), rồi SPRITE_RULES,
# rồi luật chung bên dưới. Không có thì bỏ trống (client vẽ quả cầu theo hệ).
SPRITE_RULES = {
    # Có tấm đi trên bản đồ 100620 (s2c/43 loại 62); mọi loại đã đo có hình trận = tấm đi (101/101, MapEntities.json).
    'Báo Nâu': (100620, 'suy ra: tấm đi trên bản đồ 100620, mọi loại đã đo có hình trận bằng tấm đi'),
    # Bịa cho nhiệm vụ 53 (FILL): tướng tỷ thí đã đo là 101060 hay 101070.
    'Đội Trưởng Hà Bá': (101060, 'suy ra: tướng tỷ thí đã đo là 101060/101070'),
    # Boss lang thang (ROAMING): chưa đánh trận nào, chọn trong các tấm chưa loại nào dùng theo hình vẽ.
    # 18/12 chủ game cho vẽ lại hai boss này (design/mob-art/ai/roam.py): Chằn Tinh thay Hổ Tinh, Hà Bá Tướng thay Tam Đầu Ma Cẩu.
    'Chằn Tinh': (102410, 'vẽ mới: chằn tinh cầm rìu đồng, khuôn Hổ Tinh 100180'),
    'Hà Bá Tướng': (102420, 'vẽ mới: tướng đầu cá chép cầm đinh ba vàng, khuôn 100220'),
}


def sprite_for(name, boss, maps):
    """(tấm, ghi chú) của một loại quái; (None, None) khi không biết."""
    got = SPRITES.get(name)
    if got:
        return got['sprite'], f'hình đo {got["battles"]} trận'
    for m in maps['maps'].values():
        for x in m.get('mobs', []) + m.get('bosses', []):
            if x['name'] == name and x.get('sprite'):
                return x['sprite'], 'hình của data/maps.json'
    if name in SPRITE_RULES:
        return SPRITE_RULES[name]
    if name.startswith('Lính '):
        return 100660, 'suy ra: mọi "Lính …" tỷ thí đã đo là 100660'
    if boss:
        return 101050, 'suy ra: mọi boss bản đồ từ M4 đã đo là 101050'
    return None, None


SPRITES = json.loads((ROOT / 'data/mob-sprites.json').read_text())['sprites']


def menu_lines(rows, table='npc.menu'):
    out = []
    for r in rows:
        label, text, sub = (r, None, []) if isinstance(r, str) else r
        out += [f'[[{table}]]', f'label = {s(label)}']
        if text is not None:
            out.append(f'text = {s(text)}')
        out += menu_lines(sub, table + '.menu')
    return out


def s(v: str) -> str:
    return json.dumps(v, ensure_ascii=False)


def power_fit(points):
    """`y = a × x^b` khớp theo log (bình phương nhỏ nhất)."""
    xs = [math.log(x) for x, _ in points]
    ys = [math.log(y) for _, y in points]
    mx, my = sum(xs) / len(xs), sum(ys) / len(ys)
    b = sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / sum((x - mx) ** 2 for x in xs)
    a = math.exp(my - b * mx)
    return lambda x: max(1, round(a * x ** b))


def mob_table(maps, quests):
    """(mã, tên, cấp, hệ, HP, Tấn công, P.Thủ, boss, ghi chú) của mọi quái trên các bản đồ đưa vào và quái tỷ thí."""
    measured = json.loads((ROOT / 'data/mobs.json').read_text())['mobs']
    # Trận của bot TS (data/mobs-bot.json: tools/mobs-from-battles.ts trên captures/battles/2026-12-02, hoangbt và
    # Tiheo1 ở M3, M6, M9): loại chưa có trong cllt.db, hay có nhiều trận hơn ở đây.
    bot = ROOT / 'data/mobs-bot.json'
    for name, v in (json.loads(bot.read_text())['mobs'] if bot.exists() else {}).items():
        if name not in measured or v['battles'] > measured[name]['battles']:
            measured[name] = v
    for name, v in MEASURED_EXTRA.items():
        b, lv, hp, el, atk, ah, df, dh = (v + (None, 0, None, 0))[:8]
        measured.setdefault(name, {'battles': b, 'level': lv, 'hp': hp, 'element': el, 'attack': atk,
                                   'attackHits': ah, 'defense': df, 'defenseHits': dh})
    types = dict(EXTRA_TYPES)
    for q in quests.values():
        for st in q['steps']:
            if st.get('mob_type') is not None and st['kind'] in ('kill', 'damage', 'duel'):
                types.setdefault(st['mob'], st['mob_type'])
    listed = {}  # tên -> (cấp, boss)
    for code in MAPS:
        for x in maps['maps'][code]['mobs']:
            listed[x['name']] = (x['level'], False)
        for x in maps['maps'][code]['bosses']:
            listed[x['name']] = (x['level'], True)
    if BACH_HO[0] in MAPS:
        listed[BACH_HO[1]] = (measured[BACH_HO[1]]['level'], True)
    for name, level, *_ in ROAMING:
        listed[name] = (level, True)
    for q in quests.values():
        if q['id'] in QUESTS:
            for st in q['steps']:
                if st['kind'] in ('kill', 'damage', 'duel') and st['mob'] not in listed:
                    m = measured.get(st['mob'])
                    listed[st['mob']] = (m['level'] if m else GUESS[st['mob']][0], False)
    old_names = {x['name'] for c in OLD_MAPS for k in ('mobs', 'bosses') for x in maps['maps'][c][k]} | (
        set(listed) - {x['name'] for c in MAPS if c not in OLD_MAPS for k in ('mobs', 'bosses') for x in maps['maps'][c][k]})
    order = sorted(listed, key=lambda n: (n not in old_names, listed[n][0], n))
    # Mã đã nằm trong world.toml thì giữ (spawn, nhiệm vụ, dữ liệu người chơi trỏ tới mã quái): một nhiệm vụ mới nạp có
    # thể cho mã thật của một quái đã mang mã project. Quái mới: mã thật nếu biết, không thì mã project kế tiếp.
    text = WORLD.read_text()
    region = text[text.index(BEGIN):text.index(END)] if BEGIN in text else ''
    kept = {n: int(i) for i, n in re.findall(r'^\[\[mob\]\]\nid = (\d+)\nname = "(.+)"$', region, re.M)}
    used = set(kept.values())
    project_id, nxt = {}, 200
    for n in order:
        if n in kept:
            project_id[n] = kept[n]
        elif n in types and types[n] not in used:
            project_id[n] = types[n]
        else:
            while nxt in used:
                nxt += 1
            project_id[n] = nxt
        used.add(project_id[n])
    if not kept:
        project_id = {n: 200 + i for i, n in enumerate(x for x in order if x not in types)}
        project_id.update({n: types[n] for n in order if n in types})
    good = [v for v in measured.values() if v['battles'] >= 50 and v['attack'] and (v['defense'] or 0) > 0]
    fits = {}
    for kind, rows in (('normal', [v for v in good if v['hp'] < 10000]), ('boss', [v for v in good if v['hp'] >= 10000])):
        fits[kind] = {k: power_fit([(v['level'], v[k]) for v in rows]) for k in ('hp', 'attack', 'defense')}
    rows = []
    for name, (level, boss) in sorted(listed.items(), key=lambda kv: (kv[1][0], kv[0])):
        m = measured.get(name)
        e = fits['boss' if boss else 'normal']
        notes = []
        if m:
            lv, hp, el = m['level'], m['hp'], m['element']
            atk, df = ATTACK.get(name) or m['attack'], m['defense']
            notes.append(f'đo {m["battles"]} trận')
            if name in ATTACK or atk is None:
                atk = atk or e['attack'](lv)
                notes.append('Tấn công suy luận')
            if not df or df <= 0 or m['defenseHits'] < 10:
                # Ít mẫu, hay âm vì đồ "% sát thương đánh thường lên quái" của nick cấp cao làm đòn mạnh hơn công thức.
                df = e['defense'](lv)
                notes.append('P.Thủ ước lượng theo cấp')
        else:
            lv, el = level, GUESS.get(name, (level, 0))[1]
            hp, atk, df = e['hp'](lv), e['attack'](lv), e['defense'](lv)
            notes.append('chưa có trận nào: chỉ số ước lượng theo cấp')
        mid = project_id[name]
        if types.get(name) != mid:
            notes.append('mã của project')
        if name in REMAKE_STATS:
            hp, atk, df = REMAKE_STATS[name]
            notes = ['[project đặt] Máu, Tấn công, P.Thủ: trung bình quái thường ngoài Luyện Ngục trong ±5 cấp, nhân theo tỉ lệ'
                     ' cấp (docs/rules/luyen-nguc.md#chỉ-số-quái)'] + [n for n in notes if n == 'mã của project']
        if name in REMAKE_LEVEL:
            notes.append(f'cấp {lv} của game gốc hạ còn {REMAKE_LEVEL[name]} (chủ game 08/12)')
            lv = REMAKE_LEVEL[name]
        rows.append((mid, name, lv, el, hp, atk, df, boss, '; '.join(notes)))
    return rows


def main():
    maps = json.loads((ROOT / 'data/maps.json').read_text())
    # Ô sinh của từng quái theo server gốc (s2c/43 0.0.7), bản đồ nào đã bắt được gói đó.
    entities = json.loads((ROOT / 'games/Assets/Games/Resources/MapEntities.json').read_text())
    global SPAWNS
    SPAWNS = {e['code']: [(x['name'], x['col'], x['row']) for x in e['spawns']] for e in entities['maps'] if e['spawns']}
    quests = filled({q['id']: q for q in json.loads((ROOT / 'data/quests.json').read_text())['quests']})
    items = {i['id']: i for i in json.loads((ROOT / 'data/items.json').read_text())['items']}
    by_name = {}
    for i in items.values():
        by_name.setdefault(i['name'], i['id'])
    mobs = mob_table(maps, quests)
    mob_id = {m[1]: m[0] for m in mobs}
    map_id = {code: int(code[1:]) for code in MAPS}
    map_by_name = {maps['maps'][c]['name']: c for c in MAPS}
    out = [BEGIN, '']

    out.append('# Đồ thưởng nhiệm vụ (mã của game gốc).')
    for iid, (slot, st) in ITEMS.items():
        it = items[iid]
        stats = ', '.join(f'{k} = {v}' for k, v in st.items())
        # Đồ chỉ cho nam (0) hay nữ (1) mang giới tính của data/items.json (2 là cả hai: không ghi).
        gender = f', gender = {it["gender"]}' if it['gender'] in (0, 1) else ''
        out += ['[[item]]', f'id = {iid}', f'name = {s(it["name"])}',
                f'equip = {{ slot = "{slot}", level = {it["level"]}, {stats}{gender} }}', '']

    npc_seen = set()
    for code, (w, h) in MAPS.items():
        m = maps['maps'][code]
        size = f'lưới {w // 32} × {h // 32} ô của s2c/11'
        out += [f'# {code} {m["name"]}: {size}.', '[[map]]', f'id = {map_id[code]}', f'name = {s(m["name"])}',
                f'width = {w}', f'height = {h}', '']
        for p in m['places']:
            # Game gốc đặt cùng một NPC (lính canh) ở vài chỗ với cùng mã; server cần mã duy nhất: giữ chỗ đầu tiên.
            if p['type'] != 2 or p['id'] in npc_seen:
                continue
            npc_seen.add(p['id'])
            out += ['[[npc]]', f'id = {p["id"]}', f'name = {s(p["name"])}', f'map = {map_id[code]}',
                    f'x = {min(p["x"], w - 1)}', f'y = {min(p["y"], h - 1)}']
            if p['id'] in NPC_DIALOGS:
                text, rows = NPC_DIALOGS[p['id']]
                out += [f'text = {s(text)}'] + menu_lines(rows)
            out.append('')

    # Cổng giữa các bản đồ có trong server: tới chỗ cổng ngược lại, lệch vào trong bản đồ 64 đơn vị. Mã cổng của game
    # gốc trùng giữa các bản đồ (mỗi bản đồ có cổng "Bản đồ"…), nên mã server = mã gốc × 100 + mã bản đồ.
    # Xoáy (loại 1: Cổng Luyện Ngục ↔ Luyện Ngục 1–4) cũng là cổng.
    portals = {code: [p for p in maps['maps'][code]['places'] if p['type'] in (0, 1)] for code in MAPS}
    for code, ps in portals.items():
        for p in ps:
            to = maps['portals'].get(str(p['id']), {}).get('mapId')
            if to not in MAPS or to == code:
                continue
            back = next((q for q in portals[to] if maps['portals'].get(str(q['id']), {}).get('mapId') == code), None)
            if back is None:
                continue
            tw, th = MAPS[to]
            tx = back['x'] + 64 if back['x'] < tw // 2 else back['x'] - 64
            level = next((x['level'] for x in maps['world'] if x['mapId'] == to), 0)
            out += ['[[portal]]', f'id = {p["id"] * 100 + map_id[code]}', f'name = {s(p["name"])}',
                    f'map = {map_id[code]}', f'x = {p["x"]}', f'y = {p["y"]}', f'to_map = {map_id[to]}',
                    f'to_x = {min(tx, tw - 1)}', f'to_y = {min(back["y"], th - 1)}']
            if level:
                out.append(f'min_level = {level}')
            out.append('')

    out.append('# Quái. Chỉ số đo trên các trận đã ghi (data/mobs.json); EXP gốc, AI theo cấp như mặc định của [battle].')
    for mid, name, lv, el, hp, atk, df, boss, note in mobs:
        sprite, how = sprite_for(name, boss, maps)
        out += [f'# {note}' + (f'; {how}' if how else ''), '[[mob]]', f'id = {mid}', f'name = {s(name)}', f'level = {lv}',
                f'element = {el}'] + ([f'sprite = {sprite}'] if sprite else []) + [
                f'hp = {hp}', f'attack = {atk}', f'defense = {df}']
        if boss:
            out.append('boss = true')
        roam = next((r for r in ROAMING if r[0] == name), None)
        if roam:
            out.append('drop_one = true')
            out.append('drops = [' + ', '.join(f'{{ item = {i}, qty = {q}, chance = {c} }}'
                                               for i, q, c in roam_drops(*roam[4:])) + ']')
        out.append('')

    spawn = 1
    bosses = []  # (spawn, tên, tên bản đồ, chỗ đứng) cho [[map_boss]]
    out.append('# Quái đứng trên bản đồ: ô sinh (cột, hàng) server gốc gửi trong s2c/43 0.0.7, theo thứ tự gói (MapEntities.json,')
    out.append('# npm run export:entities; docs/app/mob-paths.md). x = cột·32, y = (hàng + 1)·32: client Online đọc lại cột = x/32,')
    out.append('# hàng = y/32 − 1 (MapEntities.cs SetServerMobs) rồi tự cho quái đi qua lại trên làn của ô đó.')
    for code, (w, h) in MAPS.items():
        m = maps['maps'][code]
        cells = SPAWNS.get(code)
        if cells:
            for name, col, row in cells:
                if col < 0 or row < 0:
                    continue  # ô (−1, −1): client tự chọn ô (Bạch Hổ của M24, đặt ở BACH_HO)
                out += [f'# {name}, ô ({col}, {row})', '[[spawn]]', f'id = {spawn}', f'mob = {mob_id[name]}',
                        f'map = {map_id[code]}', f'x = {col * 32}', f'y = {(row + 1) * 32}', 'respawn_secs = 15', '']
                spawn += 1
        counts = {x['name']: len(x['ids'].get('0', [])) for x in m['mobs']}
        spots = [] if cells else SPOTS.get(code)
        if spots is None:
            npc_rows = [p['y'] for p in m['places'] if p['type'] == 2]
            row = m['bosses'][0]['tile']['at'][1] * 32 if m['bosses'] else min(npc_rows) if npc_rows else h * 2 // 3
            names = [x['name'] for x in m['mobs']]
            band = (w - 512) // max(1, len(names))
            spots = [(n, 256 + i * band, 256 + (i + 1) * band - 64, min(row, h - 32)) for i, n in enumerate(names)]
        for name, x0, x1, y in spots:
            n = counts[name]
            for k in range(n):
                x = x0 + (x1 - x0) * k // max(1, n - 1)
                out += ['[[spawn]]', f'id = {spawn}', f'mob = {mob_id[name]}', f'map = {map_id[code]}', f'x = {x}',
                        f'y = {y}', 'respawn_secs = 15', '']
                spawn += 1
        for b in m['bosses']:
            col, row = b['tile']['at']
            # Ô của s2c/1177 cùng nghĩa với ô sinh của quái (nằm trên làn, docs/app/mob-paths.md#boss): y như quái thường.
            out += [f'# boss, ô ({col}, {row}) của s2c/1177', '[[spawn]]', f'id = {spawn}', f'mob = {mob_id[b["name"]]}',
                    f'map = {map_id[code]}', f'x = {min(col * 32, w - 1)}', f'y = {min((row + 1) * 32, h - 1)}',
                    'respawn_secs = 60', '']
            # Game gốc cho boss ra lại ở ô khác sau mỗi lần bị hạ: mọi ô đã thấy thành chỗ để server bốc.
            spots = []
            for c, r in b.get('cells') or [[col, row]]:
                xy = [min(c * 32, w - 1), min((r + 1) * 32, h - 1)]
                if xy not in spots:
                    spots.append(xy)
            bosses.append((spawn, b['name'], m['name'], spots))
            spawn += 1

    world_boss = None
    if BACH_HO[0] in MAPS:
        code, name, col, row, hp = BACH_HO
        out += [f'# {name}, ô ({col}, {row}) của M24 (s2c/43 gửi (−1, −1), client chọn ô 2 duy nhất)', '[[spawn]]',
                f'id = {spawn}', f'mob = {mob_id[name]}', f'map = {map_id[code]}', f'x = {col * 32}',
                f'y = {(row + 1) * 32}', 'respawn_secs = 60', '']
        world_boss = (spawn, name, hp)
        spawn += 1

    # Boss lang thang: một spawn mỗi bản đồ, đứng ở các chỗ của boss bản đồ đó (spots của nó), sau mọi spawn khác để mã
    # cũ không đổi.
    roam_spawns = []  # (spawn, tên, máu, tên bản đồ, chỗ đứng)
    for name, level, hp, codes, *_ in ROAMING:
        for code in codes:
            if code not in MAPS:
                continue
            here = next((b for b in bosses if b[2] == maps['maps'][code]['name']), None)
            spots = here[3] if here else [[MAPS[code][0] // 2, MAPS[code][1] // 2]]
            out += [f'# {name} (boss lang thang), {maps["maps"][code]["name"]}', '[[spawn]]', f'id = {spawn}',
                    f'mob = {mob_id[name]}', f'map = {map_id[code]}', f'x = {spots[0][0]}', f'y = {spots[0][1]}',
                    f'respawn_secs = {ROAM_RESPAWN_SECS}', '']
            roam_spawns.append((spawn, name, hp, maps['maps'][code]['name'], spots))
            spawn += 1

    out.append('# Boss bản đồ máu chung (docs/rules/boss.md#boss-bản-đồ): mỗi con đứng ở một khu, ai ở khu đó cũng đánh vào cùng')
    out.append('# một thanh máu. Game gốc: máu boss giữ giữa các trận và boss báo "đang ở <map>: khu 0, 1, …, 9" [Đo 10-quests B4,')
    out.append('# 08-server-map-zone]. Mặc định: khu 0–9, mỗi khu một con (count = 10), máu = hp của quái, chết thì sau respawn_secs')
    out.append('# của spawn (60 s) con mới ra ở khu còn trống [Đoán: thời gian xuất hiện lại và máu riêng từng khu chưa đo].')
    out.append('# Mỗi lần ra, con mới đứng ở một chỗ bốc trong spots: các ô s2c/1177 đã thấy (data/maps.json bosses[].cells), x = cột·32,')
    out.append('# y = (hàng + 1)·32 như quái [Đo: docs/app/mob-paths.md#boss]. Tắt một con: enabled = false. Đổi khu: zones = [...];')
    out.append('# số con cùng lúc: count; máu: hp; thời gian ra: respawn_secs (sửa lúc chạy ở trang admin Boss bản đồ).')
    for sid, name, map_name, spots in bosses:
        out += ['[[map_boss]]', f'spawn = {sid}    # {name}, {map_name}',
                'spots = [' + ', '.join(f'[{x}, {y}]' for x, y in spots) + ']', '']
    if roam_spawns:
        out.append('# Boss lang thang (docs/rules/boss.md#boss-lang-thang): mọi [[map_boss]] cùng roam là một con của cả server;')
        out.append('# ra ở một khu 0–99 của một trong các bản đồ, bị hạ thì sau respawn_secs ra lại ở bản đồ khác. Xem ROAMING.')
    for sid, name, hp, map_name, spots in roam_spawns:
        out += ['[[map_boss]]', f'spawn = {sid}    # {name}, {map_name}', f'roam = {s(name)}', f'hp = {hp}',
                'zones = [' + ', '.join(str(z) for z in range(100)) + ']', f'respawn_secs = {ROAM_RESPAWN_SECS}',
                'spots = [' + ', '.join(f'[{x}, {y}]' for x, y in spots) + ']', '']

    if world_boss:
        sid, name, hp = world_boss
        out.append('# Boss thế giới (docs/rules/boss.md): 21:00 mỗi ngày, mở 60 phút, mọi người đánh chung một thanh máu; hp của')
        out.append('# [[mob]] không dùng. Máu chung: xem BACH_HO của tools/world-from-data.py [Đoán]. Bậc và quà: mặc định (BH2).')
        out += ['[[world_boss]]', f'spawn = {sid}    # {name}, Hang Bạch Hổ', f'hp = {hp}', 'daily = "21:00"',
                'open_mins = 60', '']

    # Cấp của bước 1 "Đạt cấp độ N" chưa thấy: nội suy giữa các nhiệm vụ đã biết cấp.
    known = sorted((q['id'], st['level']) for q in quests.values() for st in q['steps'] if st['kind'] == 'level')

    def level_for(qid):
        lo = max((k for k in known if k[0] < qid), default=(qid, 1))
        hi = min((k for k in known if k[0] > qid), default=None)
        if hi is None:
            # Sau mốc cuối: ngoại suy theo độ dốc của hai mốc cuối có khoảng cách xa nhau.
            a, b = next(k for k in reversed(known) if k[0] <= lo[0] - 5), lo
            return round(b[1] + (b[1] - a[1]) * (qid - b[0]) / (b[0] - a[0]))
        return round(lo[1] + (hi[1] - lo[1]) * (qid - lo[0]) / (hi[0] - lo[0]))

    def place_map(st):
        if st.get('map_index') is not None:
            return f'M{st["map_index"] + 1}'
        if st['place'] in map_by_name:
            return map_by_name[st['place']]
        return min((c for n, c in map_by_name.items() if st['place'] in n), key=lambda c: len(maps['maps'][c]['name']))

    out += NEWBIE_QUEST
    out.append(f'# Nhiệm vụ chính {QUESTS.start}–{QUESTS.stop - 1} của game gốc (data/quests.json). Nhiệm vụ sau mở khi xong nhiệm vụ trước.')
    for qid in QUESTS:
        q = quests[qid]
        steps = []
        for i, st in enumerate(q['steps']):
            k = st['kind']
            say = f', say = {s(st["say"])}' if st.get('say') else ''
            text = st.get('text')
            if k == 'unknown' and i == 0:
                lv = level_for(qid)
                steps.append(f'  {{ kind = "level", level = {lv}, text = {s(f"Đạt cấp độ {lv}")} }},  # cấp suy luận')
            elif k == 'level':
                steps.append(f'  {{ kind = "level", level = {st["level"]}, text = {s(text)}{say} }},')
            elif k == 'talk':
                steps.append(f'  {{ kind = "talk", npc = {st["npc"]}, text = {s(text)}{say} }},')
            elif k == 'kill':
                steps.append(f'  {{ kind = "kill", mob = {mob_id[st["mob"]]}, count = {st["count"]}, text = {s(text)}{say} }},')
            elif k == 'damage':
                steps.append(f'  {{ kind = "damage", mob = {mob_id[st["mob"]]}, amount = {st["amount"]}, text = {s(text)}{say} }},')
            elif k == 'duel':
                count = f', count = {st["count"]}' if st.get('count', 1) != 1 else ''
                steps.append(f'  {{ kind = "duel", npc = {st["npc"]}, mob = {mob_id[st["mob"]]}{count}, text = {s(text)}{say} }},')
            elif k in ('stat', 'skill'):
                steps.append(f'  {{ kind = "{k}", text = {s(text)}{say} }},')
            elif k == 'reach':
                steps.append(f'  {{ kind = "reach", map = {map_id[place_map(st)]}, text = {s(text)}{say} }},')
            else:
                raise SystemExit(f'nhiệm vụ {qid}, bước {i + 1}: chưa biết làm loại {k}')
        giver = q.get('giver') or next(st['npc'] for st in q['steps'] if st['kind'] == 'talk')
        r = q['reward']
        sets = [x['items'] for x in r['item_sets']]
        names = lambda xs: [re.sub(r'^\d+ ', '', x) for x in xs]
        reward = [f'exp = {r["exp"]}', f'xu = {r["xu_khoa"]}']
        flat = {n for xs in sets for n in names(xs)}
        if flat & (set(MALE) | set(FEMALE)):
            reward.append('items = [' + ', '.join(f'[{MALE[n]}, 1]' for n in MALE) + ']')
            reward.append('female = [' + ', '.join(f'[{FEMALE[n]}, 1]' for n in FEMALE) + ']')
        elif len(sets) > 2 and all(len(x) == 1 for x in sets):
            reward.append('one_of = [' + ', '.join(f'[{by_name[names(x)[0]]}, 1]' for x in sets) + ']')
        elif sets and sets[0]:
            reward.append('items = [' + ', '.join(f'[{by_name[n]}, 1]' for n in names(sets[0])) + ']')
        if q.get('filled'):
            out.append(f'# Có phần điền (FILL của tools/world-from-data.py): {"bịa" if qid in (53, 54, 56, 57, 58) else "đoán"}.')
        out += ['[[quest]]', f'id = {qid}', f'name = {s(q["name"])}']
        if q.get('description'):
            out.append(f'description = {s(q["description"])}')
        out.append(f'giver = {giver}')
        out.append(f'requires = {{ quest = {qid - 1} }}')  # nhiệm vụ 2 sau Nhiệm vụ tân thủ (1)
        out += ['steps = [', *steps, ']', 'reward = { ' + ', '.join(reward) + ' }', '']
    out.append(END)

    text = WORLD.read_text()
    block = '\n'.join(out) + '\n'
    if BEGIN in text:
        text = text[:text.index(BEGIN)] + block + text[text.index(END) + len(END) + 1:]
    else:
        text = text.rstrip('\n') + '\n\n' + block
    WORLD.write_text(text)
    print(f'{len(MAPS)} bản đồ, {len(mobs)} loại quái, {spawn - 1} chỗ quái, {len(QUESTS)} nhiệm vụ -> {WORLD}')


if __name__ == '__main__':
    main()
