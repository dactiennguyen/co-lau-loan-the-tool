"""M30 Tuyết Lĩnh (cấp 190) vẽ mới bằng Codex theo phong cách chung (art-style, 07/12), dáng ô bộ 3 như M17: đá băng xám
xanh, mặt tuyết nén, thang gỗ phủ tuyết; Trạm Biên, Hàn Sơn Tự, trại thợ săn, Băng Động, trại luyện binh, BĂNG MÔN trên
đỉnh; thông tuyết, mai đỏ, cây trụi phủ sương, bụi tuyết, đá băng, cột đèn lồng. Ảnh đã hậu kỳ ở design/map-art/ai/m30/
(scripts/ ghi cách làm: jobs.py + job.sh → ground_scene/ground_cells/ladder_cells, objs, signs, bgfix), bố cục ở layout_m30.py.
Chạy: python3 design/map-art/m30_ai.py  → out/20.png, out/10061.png, out/10062.png, out/M30.bin, out/M30_full.png"""
from pathlib import Path

import layout_m30
import layout_ts3
import map_ai

ART = map_ai.Art(
    name='M30', ai=Path(__file__).parent / 'ai' / 'm30', ts=20, far=10061, near=10062, layout=layout_m30.SPEC,
    names=('gate', 'tram', 'tu', 'camp', 'cave', 'rcamp', 'pine', 'plum', 'bare', 'bush', 'ice', 'lamp'),
    flips=('plum', 'bush', 'lamp'),
    trees=[('pine', 3), ('plum', 1), ('plum_r', 1), ('bare', 1)],
    low=['bush', 'bush_r', 'ice'],
    fixed=[('gate', 4, 98), ('lamp', 25, 8), ('lamp_r', 4, 104)],
    sky=(200, 220, 240, 255),
    kit=layout_ts3,
)

# Đoạn mặt đứng để trống (không rải cây, bụi): chỗ NPC, cổng, làn boss. (hàng mặt, cột đầu, cột cuối)
KEEP_FREE = [
    (26, 3, 9),         # trước Trạm Biên: vòng xoáy từ M17 (cột 3), NPC giao nhiệm vụ (cột 5)
    (19, 64, 71),       # cao nguyên: NPC trại thợ săn
    (25, 133, 141),     # mép phải: NPC tỷ thí trước trại luyện binh
    (5, 105, 117),      # đỉnh: làn boss cạnh BĂNG MÔN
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
