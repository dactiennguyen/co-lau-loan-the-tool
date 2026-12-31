"""M34 Bích Hải Đảo (cấp 250, tên tạm) vẽ mới bằng Codex theo phong cách chung (art-style), dáng ô bộ 3 như M30, M31, M33: bờ
biển, đảo đá; Làng Chài, Bến Thuyền, Lăng Ông, trại tỷ thí, LONG CUNG trên đỉnh vách; dừa, phi lao, xác thuyền, cỏ bãi biển,
đá biển, cột đèn bến. Ảnh đã hậu kỳ ở design/map-art/ai/m34/ (scripts/ ghi cách làm, chép từ M33), bố cục ở layout_m34.py.
Đất: ô đất ở đây chỉ để giữ dáng, đất thật dựng bằng ground/ground.py 34.
Chạy: python3 design/map-art/m34_ai.py  → out/25.png, out/10069.png, out/10070.png, out/M34.bin, out/M34_full.png"""
from pathlib import Path

import layout_m34
import layout_ts3
import map_ai

ART = map_ai.Art(
    name='M34', ai=Path(__file__).parent / 'ai' / 'm34', ts=25, far=10069, near=10070, layout=layout_m34.SPEC,
    names=('gate', 'camp', 'herb', 'shrine', 'rcamp', 'palm', 'casu', 'wreck', 'bush', 'rock', 'lamp'),
    flips=('palm', 'casu', 'bush', 'rock', 'lamp'),
    trees=[('palm', 2), ('palm_r', 2), ('casu', 1), ('casu_r', 1), ('wreck', 1)],
    low=['bush', 'bush_r', 'rock', 'rock_r'],
    fixed=[('gate', 4, 62), ('lamp', 23, 8), ('lamp_r', 4, 68)],
    sky=(206, 228, 240, 255),
    kit=layout_ts3,
)

# Đoạn mặt đứng để trống (không rải cây, bụi): chỗ NPC, cổng, làn boss. (hàng mặt, cột đầu, cột cuối)
KEEP_FREE = [
    (24, 3, 9),         # trước Làng Chài: vòng xoáy từ M33 (cột 3), NPC giao nhiệm vụ (cột 5)
    (25, 39, 45),       # trước Bến Thuyền: NPC
    (22, 99, 105),      # trước Lăng Ông: NPC
    (21, 135, 142),     # mép phải: NPC tỷ thí trước trại
    (5, 69, 83),        # đỉnh: làn boss cạnh LONG CUNG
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
