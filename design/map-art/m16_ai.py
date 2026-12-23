"""M16 Thiên Môn bản vẽ mới bằng Codex (không lấy art map cũ): ô đất, nền bình minh, nhà, cây, bụi, đèn, cỏ hoa
ở design/map-art/ai/m16/ (đã hậu kỳ, xem docs/remake/map-art.md "Vẽ mới bằng Codex"); bố cục ở layout_m16.py,
cách dựng ở map_ai.py.
Chạy: python3 design/map-art/m16_ai.py  → out/18.png, out/10057.png, out/10058.png, out/M16.bin, out/M16_full.png"""
from pathlib import Path

import layout_m16
import map_ai

ART = map_ai.Art(
    name='M16', ai=Path(__file__).parent / 'ai' / 'm16', ts=18, far=10057, near=10058, layout=layout_m16.SPEC,
    names=('gate', 'hall', 'library', 'moon', 'tower', 'pine', 'peach', 'grass', 'lamp', 'round', 'plum', 'bush'),
    # thêm bản lật (giữ mã ô ≤ 251; map gốc dùng tới 140) nên không lật nhà, tùng, đào, bụi
    flips=('lamp', 'round', 'grass'),
    trees=[('round', 2), ('round_r', 1), ('plum', 2), ('pine', 2), ('peach', 1)],
    low=['grass', 'grass_r', 'bush'],
    fixed=[('lamp', 25, 4), ('lamp_r', 25, 11), ('lamp', 24, 62), ('lamp_r', 24, 72),
           ('peach', 5, 121), ('lamp', 5, 127), ('gate', 5, 129), ('lamp_r', 5, 138)],
)

if __name__ == '__main__':
    map_ai.build(ART)
