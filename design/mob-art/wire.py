"""Gắn quái mới của M16 Thiên Môn, M17 Mẫu Sơn, M30 Tuyết Lĩnh, M31 Hỏa Diệm Sơn, M33 Vạn Độc Trạch, M34 Bích Hải Đảo và Luyện Ngục 5, 6 (M22, M23) vào game
(docs/remake/mob-art.md mục 5).

Ba việc, chạy lại bao nhiêu lần cũng ra cùng kết quả:
  1. Làn quái: lớp 3 của game-server/data/maps/M16.bin, M17.bin (và design/map-art/out/) đang toàn 1 (map vẽ mới chưa có quái).
     Như map gốc: mỗi con một đoạn 6–10 ô trên mặt đất phẳng (ô 0 = đi được, ô 2 = ô sinh, còn lại 1), không lấn thang, dốc,
     mép trái (biển Bản đồ). Server (layout mob_lane) và client (MobLanes) cho quái đi qua lại trong đoạn đó.
  2. Ảnh: out/<n>.png, <n+9>.fx.bytes, <n+8>.png, <n+8>.fx.bytes của mỗi con → games/Assets/GameAssets/mobs/ với .meta
     giống tấm gốc (GUID cố định theo tên tệp). --write chạy tiếp `npm run export:entities` và kiểm MapEntityArt.asset có
     đủ tấm mới: màn đánh (FighterView) và map đều tìm hình quái ở đó, thiếu là quái không hiện (06/12 đã quên bước này).
  3. game-server/data/world.toml: [[mob]] và [[spawn]] (x = cột·32, y = (hàng + 1)·32 của ô sinh, hồi 15 s) giữa hai
     dòng đánh dấu, mỗi khối trong BLOCKS một cặp (M16/M17: quái từ 288, ô sinh từ 628; M30: quái từ 313, ô sinh từ 697;
     M31: quái từ 323, ô sinh từ 731; M22/M23: quái từ 331, ô sinh từ 761; M33: quái từ 339, ô sinh từ 793; M34: quái từ 349, ô sinh từ 821); chạy lại thì
     thay khối cũ.
Con trong PENDING chưa có đủ 4 tệp out/ thì bỏ qua cả ba việc (không làn, không ảnh, không [[mob]]/[[spawn]]) nhưng vẫn giữ
mã quái và mã ô sinh của nó; dựng xong out/ chạy lại đúng lệnh --write là con đó vào game, các mã khác không đổi.

Chỉ số nội suy từ quái gốc cấp 140–209 (Ngưu Ma Thống Lĩnh 150, Heo Tinh 154, Thỏ Tím 167, Tê Giác Tinh 185, Thủy Linh 190):
máu 4400 + 14·(cấp − 150), tấn công 850 + 6·(cấp − 150), phòng thủ 75 + (cấp − 150)/4, nhân theo kiểu con (nhanh: máu ×0,85,
đánh ×1,25; trâu: máu ×1,2, đánh ×0,8; to: ×1,5 cả hai, thủ +10). Chưa có đồ rơi, EXP theo cấp như mặc định [battle].
Quái Luyện Ngục 5, 6 (kiểu "ln") lấy chỉ số trong LN_STATS theo luật của Luyện Ngục 1–4 (game-server/docs/rules/luyen-nguc.md
#chỉ-số-quái), rơi bảng riêng [luyen_nguc.drop_bands], cần nhẫn tầng 5 / 6.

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
# Luyện Ngục 5, 6 (12/12, chủ game chọn cấp 160–180 / 190–210): máu, tấn công, phòng thủ = trung bình quái thường ngoài Luyện
# Ngục (có chỗ đứng, không boss, không drop_one, không quái Sứ quân) trong ±5 cấp, nhân cấp / cấp của nó, làm tròn: luật của
# Luyện Ngục 1–4 (cùng cách ra đúng Ngưu Ma Thống Lĩnh 150 = 4356 / 869 / 79). Tính một lần trên world.toml 12/12, ghi thẳng.
LN_STATS = {'huyet_lien': (4430, 978, 78), 'mat_tuong': (4904, 1213, 82), 'xich_ma_tuong': (4703, 1107, 83),
            'ma_troi': (4648, 1240, 85), 'cot_binh': (5609, 1035, 87), 'phan_quan': (6194, 1432, 93)}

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
    # M31 Hỏa Diệm Sơn (08/12): id quái 323–329 theo thứ tự này, cấp như M30 dời lên 20 (212–227, boss 330 cấp 228 viết tay).
    # Mỗi loại một mặt đất riêng (ZONES); mặt đất 12–17 cột nên mỗi loại 2 làn, không 4 như M30.
    31: [
        ('hoa_ho', 102270, 'Hỏa Hồ', 212, FIRE, 'nhanh', 2),
        ('nham_thach', 102280, 'Nham Thạch Quái', 214, THUNDER, 'trau', 2),
        ('hoa_nha', 102290, 'Hỏa Nha', 216, FIRE, 'nhanh', 2),
        ('xich_diem_xa', 102300, 'Xích Diệm Xà', 219, FIRE, 'vua', 2),
        ('hac_diem_binh', 102310, 'Hắc Diệm Binh', 221, THUNDER, 'vua', 2),
        ('dung_nham_te', 102320, 'Dung Nham Tê', 224, FIRE, 'trau', 2),
        # canh Hỏa Môn: 3 con trên đỉnh (mặt đất hàng 5, cột 50–73), boss Hắc Viêm Ma đứng trên làn giữa
        ('hoa_mon_ve', 102330, 'Hỏa Môn Vệ', 227, FIRE, 'to', 3),
    ],
    # M33 Vạn Độc Trạch: id quái 339–345 theo thứ tự này (nhiệm vụ 98–104 trỏ vào), cấp như M31 dời lên 20 (232–247,
    # boss Vạn Độc Xà Vương 346 cấp 248 viết tay); 337, 338 là tỷ thí của chuỗi Hỏa Diệm Sơn. Hình design/mob-art/ai/m33.py.
    33: [
        ('doc_thiem', 102440, 'Độc Thiềm', 232, WATER, 'nhanh', 2),
        ('truc_diep_thanh', 102450, 'Xích Hoàn Xà', 234, FIRE, 'vua', 2),
        ('ngac_dam', 102460, 'Ngạc Đầm Lầy', 236, WATER, 'trau', 2),
        ('nam_doc_yeu', 102470, 'Nấm Độc Yêu', 239, THUNDER, 'trau', 2),
        ('doc_phong', 102480, 'Độc Phong', 241, THUNDER, 'nhanh', 2),
        ('co_doc_su', 102490, 'Cổ Độc Sư', 244, FIRE, 'vua', 2),
        # canh Độc Môn: 3 con trên đỉnh (mặt đất hàng 5, cột 60–86), boss đứng trên làn giữa
        ('ne_thuy_quai', 102500, 'Nê Thủy Quái', 247, WATER, 'to', 3),
    ],
    # M34 Bích Hải Đảo: id quái 349–355 theo thứ tự này (nhiệm vụ 106–112 trỏ vào), cấp như M33 dời lên 20 (252–267, boss Ngư
    # Long Vương 356 cấp 268 viết tay); 347, 348 là tỷ thí của chuỗi Vạn Độc Trạch. Hình design/mob-art/ai/m34.py.
    34: [
        ('hai_au', 102520, 'Hải Âu Tặc', 252, THUNDER, 'nhanh', 2),
        ('rai_ca', 102530, 'Rái Cá Xiên Cá', 254, WATER, 'vua', 2),
        ('bach_tuoc', 102540, 'Bạch Tuộc Mực', 256, WATER, 'trau', 2),
        ('sua_dien', 102550, 'Sứa Điện', 259, THUNDER, 'nhanh', 2),
        ('ca_noc', 102560, 'Cá Nóc Gai', 261, FIRE, 'vua', 2),
        ('sa_ngu', 102570, 'Sa Ngư Đao Khách', 264, FIRE, 'trau', 2),
        # canh Long Cung: 3 con trên đỉnh (mặt đất hàng 5, cột 60–86), boss đứng trên làn giữa
        ('da_xoa', 102580, 'Dạ Xoa Long Cung', 267, THUNDER, 'to', 3),
    ],
    # Luyện Ngục 5 Huyết Ngục, 6 U Minh (12/12): 16 con mỗi tầng như Luyện Ngục 1 (5 + 5 + 6 con tướng), id quái 331–336.
    # Map dọc 30 × 47 ô: cấp thấp ở trên (chỗ vào: tượng cổng góc trên trái), tướng ở dưới đáy như Ngưu Ma Thống Lĩnh M21.
    22: [
        ('huyet_lien', 102350, 'Huyết Liên Yêu', 160, FIRE, 'ln', 5),
        ('mat_tuong', 102360, 'Quỷ Mặt Tuồng', 170, THUNDER, 'ln', 5),
        ('xich_ma_tuong', 102370, 'Huyết Xích Ma Tướng', 180, FIRE, 'ln', 6),
    ],
    23: [
        ('ma_troi', 102380, 'Ma Trơi', 190, WATER, 'ln', 5),
        ('cot_binh', 102390, 'Cốt Binh U Minh', 200, THUNDER, 'ln', 5),
        ('phan_quan', 102400, 'U Minh Phán Quan', 210, WATER, 'ln', 6),
    ],
}
# Thư mục con có thể chưa có khung (vd. Codex hết lượt): thêm tên vào đây để gắn các con còn lại trước, giữ chỗ mã của nó
PENDING = set()
GUARD = {16: ('thach_su', 5, 120, 143), 30: ('han_binh', 4, 97, 123), 31: ('hoa_mon_ve', 4, 51, 74),
         33: ('ne_thuy_quai', 4, 60, 87), 34: ('da_xoa', 4, 60, 87)}   # con canh: hàng làn, cột trái, cột phải (không gồm)
LEFT = 8                                  # chừa mép trái: biển Bản đồ (x 32) và chỗ vào map
LEFT_AT = {22: 0, 23: 0}                  # Luyện Ngục: không có biển ở mép trái; chỗ vào là bục tượng (AVOID)
ROWWISE = {22, 23}                        # map dọc: xếp cấp từ trên xuống (chỗ vào ở trên) thay vì trái sang phải
# Ô không cho làn quái đi qua: chỗ NPC đứng (cột x/32, hàng y/32 của [[npc]]) ± 2 cột, để quái không đè lên NPC.
# M30 ít đất phẳng hơn M16/M17 (nhiều đảo 4 ô) nên mỗi loại quái thường chỉ 4 làn.
# Luyện Ngục 5, 6: bục tượng cổng góc trên trái (hàng làn 0–6, cột 0–7): Bản đồ thế giới thả nhân vật ở cột 3, cổng (97, 200).
AVOID = {22: {(r, c) for r in range(7) for c in range(8)}, 23: {(r, c) for r in range(7) for c in range(8)},
         30: {(r, c) for r, c0 in [(25, 5), (23, 33), (18, 66), (24, 138), (24, 134)] for c in range(c0 - 2, c0 + 3)},
         # M31: chỗ để trống cho NPC (design/map-art/ai/m31/README.md; mặt đất hàng g → hàng làn g − 1): cổng + Tiền Đồn
         # mặt 25 cột 3–9, thợ rèn mặt 22 cột 19–23, Hỏa Động mặt 21 cột 60–63, trại luyện võ mặt 21 cột 134–142, cộng
         # NPC thật 184–188 ± 2 cột như M30: 184 cột 5, 185 cột 22, 186 cột 62, 188 cột 139, 187 cột 141
         31: ({(r, c) for r, c0, c1 in [(24, 3, 9), (21, 19, 23), (20, 60, 63), (20, 134, 142)] for c in range(c0, c1 + 1)}
              | {(r, c) for r, c0 in [(24, 5), (21, 22), (20, 62), (20, 139), (20, 141)] for c in range(c0 - 2, c0 + 3)}),
         # M33 (design/map-art/ai/m33/README.md): cổng + Nhà Sàn mặt 24 cột 0–9, thầy thuốc mặt 21 cột 18–24, miếu Xà Thần mặt
         # 22 cột 77–90, trại tỷ thí mặt 24 cột 134–149
         33: {(r, c) for r, c0, c1 in [(23, 0, 9), (20, 18, 24), (21, 77, 90), (23, 134, 149)] for c in range(c0, c1 + 1)},
         # M34 (design/map-art/ai/m34/README.md): cổng + Làng Chài mặt 24 cột 0–11 (NPC 195 cột 9), Bến Thuyền mặt 25 cột
         # 43–53 (NPC 196 cột 45), Lăng Ông mặt 22 cột 102–112 (NPC 197 cột 104), trại tỷ thí mặt 21 cột 134–149
         34: {(r, c) for r, c0, c1 in [(23, 0, 11), (24, 43, 53), (21, 102, 112), (20, 134, 149)] for c in range(c0, c1 + 1)}}
# Mặt đất riêng của từng loại (hàng làn, cột đầu, cột cuối + 1[, ô cách]); có thì chỉ chia đúng đoạn đó thành `số con` làn
# đều nhau cách 2 ô (hay `ô cách`), không chọn đoạn trên cả map như M16/M17/M30. Hỏa Hồ, Hỏa Nha còn 11 cột sau khi chừa
# NPC 185, 186 ± 2 cột nên 2 làn cách 1 ô. Hắc Diệm Binh đứng ở cột 99–109: từ cột 110 có đảo đè sát đầu (21/12).
ZONES = {34: {
    # M34: Hải Âu hai làn trên dải mặt 22 (cột 18–35) sau Làng Chài; dải mặt 25 là Bến Thuyền, dải mặt 22 cột 99–114 là Lăng
    # Ông nên để trống; Rái Cá dải mặt 21 cột 60–70 (cột 71–73 có đảo nằm sát mặt), hai làn cách 1 ô, Bạch Tuộc dải mặt 25 (cột 80–95), Cá Nóc hai đảo phía trên Bạch Tuộc
    # (hàng 12 cột 79–86, hàng 16 cột 83–88), Sứa Điện dải mặt 24 sau thang cột 118, Sa Ngư hai đảo (hàng 13 cột 111–116 trên
    # Lăng Ông, hàng 19 cột 127–135 trước trại tỷ thí).
    'hai_au': (21, 19, 36), 'rai_ca': (20, 60, 71, 1), 'bach_tuoc': (24, 80, 96),
    'ca_noc': [(11, 79, 87), (15, 83, 89)], 'sua_dien': (23, 120, 132),
    'sa_ngu': [(12, 111, 117), (18, 127, 136)]},
         33: {
    # M33: mặt đất liền chỉ 5 dải cho 6 loại (dải 22 là miếu, dải 24 cuối là trại tỷ thí): Độc Thiềm một làn trước Dược Lư (cột
    # 25–33, sau chỗ thầy thuốc) và một làn trên đảo hàng 7 gần chỗ vào; dải 21 cột 117–130 có đảo hàng 20 đè lên cột 117–122
    # nên Độc Phong một làn dưới (cột 121–130), một làn trên đảo đó; Cổ Độc Sư hai làn trên đảo (hàng 13 cột 77–84 trên miếu,
    # hàng 7 cột 89–97). Danh sách = mỗi bộ một làn.
    'doc_thiem': [(20, 25, 34), (6, 12, 19)], 'truc_diep_thanh': (23, 37, 54), 'ngac_dam': (25, 56, 73),
    'nam_doc_yeu': (24, 96, 113), 'doc_phong': [(20, 121, 131), (19, 115, 121)],
    'co_doc_su': [(12, 77, 85), (6, 89, 98)]},
         31: {'hoa_ho': (21, 25, 36, 1), 'nham_thach': (24, 39, 56), 'hoa_nha': (20, 65, 76, 1),
              'xich_diem_xa': (23, 79, 95), 'hac_diem_binh': (19, 99, 110, 1), 'dung_nham_te': (22, 118, 132)}}
# Mỗi khối: các map, id quái và id ô sinh đầu tiên, hai dòng đánh dấu trong world.toml, chỗ chèn lần đầu
BLOCKS = [
    ([16, 17], 288, 628, '# --- Quái M16/M17 vẽ mới (design/mob-art/wire.py) ---', '# --- hết quái M16/M17 ---',
     '\n# Boss bản đồ máu chung'),
    ([30], 313, 697, '# --- Quái M30 vẽ mới (design/mob-art/wire.py) ---', '# --- hết quái M30 ---',
     '\n# ---- Chuỗi Tuyết Lĩnh: nhiệm vụ'),
    # M31: sau boss Hàn Băng Long (322, spawn 730, map_boss), trước cổng M17 ↔ M30; boss Hắc Viêm Ma 330 viết tay sau khối
    ([31], 323, 731, '# --- Quái M31 vẽ mới (design/mob-art/wire.py) ---', '# --- hết quái M31 ---',
     '\n# Cổng (mã = mã biển gốc × 100 + bản đồ; mới 1027 → Tuyết Lĩnh)'),
    # M33: sau Luyện Ngục 5, 6 (quái 331–336, ô sinh 761–792) và tỷ thí 337, 338 của chuỗi Hỏa Diệm Sơn; khối đặt trước khối
    # M33 viết tay (bản đồ, NPC, cổng). Boss Vạn Độc Xà Vương 346 viết tay sau khối.
    ([33], 339, 793, '# --- Quái M33 vẽ mới (design/mob-art/wire.py) ---', '# --- hết quái M33 ---',
     '\n# M33 Vạn Độc Trạch (cấp 230'),
    # M34: sau khối M33 viết tay (tỷ thí 347, 348, boss 346); khối đặt trước khối M34 viết tay (bản đồ, NPC, cổng). Boss Ngư
    # Long Vương 356 viết tay sau khối, ô sinh 840.
    ([34], 349, 821, '# --- Quái M34 vẽ mới (design/mob-art/wire.py) ---', '# --- hết quái M34 ---',
     '\n# M34 Bích Hải Đảo (cấp 250'),
    ([22, 23], 331, 761, '# --- Quái Luyện Ngục 5, 6 vẽ mới (design/mob-art/wire.py) ---', '# --- hết quái Luyện Ngục 5, 6 ---',
     '\n# Cổng (mã = mã biển gốc × 100 + bản đồ; mới 1027 → Tuyết Lĩnh)'),
]


def sheets(n):
    return (f'{n}.png', f'{n + 9}.fx.bytes', f'{n + 8}.png', f'{n + 8}.fx.bytes')


def ready(key, n):
    """Con có đủ ảnh để gắn: mọi con ngoài PENDING bắt buộc có đủ (thiếu là lỗi ở copy_art)"""
    return key not in PENDING or all((HERE / 'ai' / key / 'out' / name).exists() for name in sheets(n))


def load(path):
    b = bytearray(path.read_bytes())
    rows, cols = struct.unpack('>HH', b[11:15])
    return b, rows, cols


def stand(types, cols, r, c):
    """Ô làn (r, c): ô dưới là mặt đất phẳng (cờ Ground, không thang, không dốc), ô làn không phải đất, không thang."""
    below, here = types[(r + 1) * cols + c], types[r * cols + c]
    flat = below & GROUND and not below & LADDER and below & 0x41 != 0x41 and below & 0x42 != 0x42
    return bool(flat) and not here & (GROUND | LADDER) and here & 0x41 != 0x41 and here & 0x42 != 0x42


def segments(types, rows, cols, rng, avoid=frozenset(), left=LEFT):
    """Mọi đoạn ứng viên (hàng, cột đầu, cột cuối + 1): dãy ô làn liền nhau cắt thành đoạn 6–10 ô, cách nhau 2–3 ô."""
    out = []
    for r in range(1, rows - 1):
        c = left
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
    cands = segments(types, rows, cols, rng, AVOID.get(mid, frozenset()), LEFT_AT.get(mid, LEFT))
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
    if mid in ZONES:
        for p in rest:
            if not ready(p[0], p[1]):                        # chờ khung: để trống mặt đất của nó
                continue
            z = ZONES[mid][p[0]]
            if isinstance(z, list):                          # mỗi bộ một làn (M33)
                assert len(z) == p[6], (p[0], z)
                for r, a, e in z:
                    assert e - a >= 5, (p[0], r, a, e)               # làn hẹp như nhánh chia đều
                    assert all(stand(types, cols, r, c) and (r, c) not in AVOID.get(mid, ()) for c in range(a, e)), (p[0], r, a, e)
                    placed.append(((r, a, e), p[0]))
                continue
            r, z0, z1, *gap = z
            gap = gap[0] if gap else 2
            count = p[6]
            n = (z1 - z0 - gap * (count - 1)) // count
            assert n >= 5, (p[0], n)
            for i in range(count):                           # chia đều mặt đất của loại này, cách `gap` ô, dư dồn cho làn cuối
                a = z0 + i * (n + gap)
                e = z1 if i == count - 1 else a + n
                assert all(stand(types, cols, r, c) and (r, c) not in AVOID.get(mid, ()) for c in range(a, e)), (p[0], r, a, e)
                placed.append(((r, a, e), p[0]))
        return placed
    want = sum(p[6] for p in rest)
    picked = spread(cands, want, [])
    picked.sort(key=(lambda s: (s[0], s[1])) if mid in ROWWISE else (lambda s: ((s[1] + s[2]) / 2, s[0])))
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


def stats(level, kind, mid=0):
    hm, am, dp = KINDS[kind]
    d = level - 150
    hp, df = round((4400 + 14 * d) * hm), round(75 + d / 4) + dp
    if mid >= 33:                                            # world-data.md: Máu × (1000 + P.Thủ) / 1000 = 100 % quái Luyện Ngục cùng cấp
        df = round((23943.45 + 220.1875 * (level - 240)) / hp * 100 - 100) * 10
    return hp, round((850 + 6 * d) * am), df


# Chính xác / né của quái từ cấp 150 theo dải 10 cấp (số production trên quái M16–M31, tỷ thí, boss: 221–228 là
# 2978 / 1261, mỗi dải +135 / +57). Khối M16–M31, Luyện Ngục 5, 6 chưa ghi từ đây (số nằm tay trong world.toml, có dải lệch như
# 201–208 né 957): chỉ M33, M34 lấy bảng này (251–260, 261–270 nối +135 / +57); quái thiếu hai dòng thì server lấy mặc định 250 / −250.
HIT_BANDS = {33: {23: (3113, 1318), 24: (3248, 1375)}, 34: {25: (3383, 1432), 26: (3518, 1489)}}       # (cấp − 1) // 10 → (accuracy, evasion)


def toml(all_placed, mob_id, spawn_id, begin, end):
    mobs, spawns = [begin], []
    for mid, placed in all_placed.items():
        for key, n, name, level, element, kind, count in WIRE[mid]:
            if not ready(key, n):                            # chờ khung: giữ chỗ mã quái và mã ô sinh
                mobs += [f'# M{mid} mã {mob_id} {name} (design/mob-art/ai/{key}): chờ khung, ô sinh {spawn_id}–'
                         f'{spawn_id + count - 1} để dành', '']
                mob_id += 1
                spawn_id += count
                continue
            hp, atk, df = LN_STATS[key] if kind == 'ln' else stats(level, kind, mid)
            note = ('chỉ số theo luật Luyện Ngục (trung bình quái ngoài ±5 cấp)' if kind == 'ln'
                    else f'chỉ số nội suy theo cấp, kiểu "{kind}"')
            mobs += [f'# M{mid}, design/mob-art/ai/{key}; {note}', '[[mob]]',
                     f'id = {mob_id}', f'name = "{name}"', f'level = {level}', f'element = {element}', f'sprite = {n}',
                     f'hp = {hp}', f'attack = {atk}', f'defense = {df}']
            band = HIT_BANDS.get(mid, {}).get((level - 1) // 10)
            if band:
                mobs += [f'accuracy = {band[0]}', f'evasion = {band[1]}']
            mobs.append('')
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
            if not ready(key, n):
                continue
            for name in sheets(n):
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
    need = {s for rows in WIRE.values() for k, n, *_ in rows if ready(k, n) for s in (n, n + 8)}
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
        assert len(placed) == sum(p[6] for p in WIRE[mid] if ready(p[0], p[1])), (mid, len(placed))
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
