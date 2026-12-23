"""M31 Hỏa Diệm Sơn (cấp 210) vẽ mới bằng Codex theo phong cách chung (art-style, 07/12), dáng ô bộ 3 như M17, M30: đá núi
lửa nâu đỏ, mặt đất cát son, cỏ khô cam rủ, thang gỗ đai sắt; Tiền Đồn, Lò Rèn, Hỏa Động, trại luyện võ, HỎA MÔN trên
đỉnh; thông tro, phượng vĩ, cây cháy than hồng, bụi huệ lửa, đá núi lửa + hắc diện thạch, cột chậu lửa. Ảnh đã hậu kỳ ở
design/map-art/ai/m31/ (scripts/ ghi cách làm, chép từ M30), bố cục ở layout_m31.py.
Chạy: python3 design/map-art/m31_ai.py  → out/21.png, out/10063.png, out/10064.png, out/M31.bin, out/M31_full.png"""
from pathlib import Path

import layout_m31
import layout_ts3
import map_ai

ART = map_ai.Art(
    name='M31', ai=Path(__file__).parent / 'ai' / 'm31', ts=21, far=10063, near=10064, layout=layout_m31.SPEC,
    names=('gate', 'camp', 'forge', 'cave', 'rcamp', 'ash', 'flame', 'dead', 'bush', 'rock', 'lamp'),
    flips=('flame', 'bush', 'lamp'),
    trees=[('ash', 3), ('flame', 1), ('flame_r', 1), ('dead', 1)],
    low=['bush', 'bush_r', 'rock'],
    fixed=[('gate', 4, 52), ('lamp', 24, 8), ('lamp_r', 4, 58)],
    sky=(250, 214, 170, 255),
    kit=layout_ts3,
)

# Đoạn mặt đứng để trống (không rải cây, bụi): chỗ NPC, cổng, làn boss. (hàng mặt, cột đầu, cột cuối)
KEEP_FREE = [
    (25, 3, 9),         # trước Tiền Đồn: vòng xoáy từ M30 (cột 3), NPC giao nhiệm vụ (cột 5)
    (22, 19, 23),       # trước Lò Rèn: NPC thợ rèn (làn quái cột 24–35)
    (21, 60, 63),       # cao nguyên: NPC trước Hỏa Động (làn quái cột 64–75)
    (21, 134, 142),     # mép phải: NPC tỷ thí trước trại luyện võ
    (5, 59, 72),        # đỉnh: làn boss cạnh HỎA MÔN (thang xuống ở cột 74)
]
_runs = map_ai.flat_runs


def flat_runs(s, code, kit=map_ai.L):
    out = []
    for r, c0, c1 in _runs(s, code, kit):
        cs = [c for c in range(c0, c1 + 1) if not any(r == kr and k0 <= c <= k1 for kr, k0, k1 in KEEP_FREE)]
        while cs:                       # tách thành các đoạn liền
            k = 0
            while k + 1 < len(cs) and cs[k + 1] == cs[k] + 1:
                k += 1
            out.append((r, cs[0], cs[k]))
            cs = cs[k + 1:]
    return out


map_ai.flat_runs = flat_runs

if __name__ == '__main__':
    map_ai.build(ART)
