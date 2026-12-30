"""M33 Vạn Độc Trạch (cấp 230, tên tạm) vẽ mới bằng Codex theo phong cách chung (art-style), dáng ô bộ 3 như M30, M31: đầm lầy
độc trong rừng tre; Nhà Sàn, Dược Lư, Miếu Xà Thần, trại tỷ thí, ĐỘC MÔN trên đỉnh; bụi tre, cây đầm rủ rêu, cây chết, lau
sậy, đá rêu + nấm độc, cột đèn tre. Ảnh đã hậu kỳ ở design/map-art/ai/m33/ (scripts/ ghi cách làm, chép từ M31), bố cục ở
layout_m33.py. Đất: ô đất ở đây chỉ để giữ dáng, đất thật dựng bằng ground/ground.py 33.
Chạy: python3 design/map-art/m33_ai.py  → out/24.png, out/10067.png, out/10068.png, out/M33.bin, out/M33_full.png"""
from pathlib import Path

import layout_m33
import layout_ts3
import map_ai

ART = map_ai.Art(
    name='M33', ai=Path(__file__).parent / 'ai' / 'm33', ts=24, far=10067, near=10068, layout=layout_m33.SPEC,
    names=('gate', 'camp', 'herb', 'shrine', 'rcamp', 'bamboo', 'swamp', 'dead', 'bush', 'rock', 'lamp'),
    flips=('swamp', 'bush', 'lamp'),
    trees=[('bamboo', 3), ('swamp', 1), ('swamp_r', 1), ('dead', 1)],
    low=['bush', 'bush_r', 'rock'],
    fixed=[('gate', 4, 62), ('lamp', 23, 8), ('lamp_r', 4, 68)],
    sky=(214, 232, 214, 255),
    kit=layout_ts3,
)

# Đoạn mặt đứng để trống (không rải cây, bụi): chỗ NPC, cổng, làn boss. (hàng mặt, cột đầu, cột cuối)
KEEP_FREE = [
    (24, 3, 9),         # trước Nhà Sàn: vòng xoáy từ M31 (cột 3), NPC giao nhiệm vụ (cột 5)
    (21, 18, 24),       # trước Dược Lư: NPC thầy thuốc
    (22, 77, 85),       # trước Miếu Xà Thần: NPC
    (24, 134, 142),     # mép phải: NPC tỷ thí trước trại
    (5, 69, 83),        # đỉnh: làn boss cạnh ĐỘC MÔN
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
