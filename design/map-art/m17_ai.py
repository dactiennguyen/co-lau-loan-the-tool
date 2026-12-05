"""M17 Mẫu Sơn vẽ mới bằng Codex, bản 2 (05/12: người dùng chê bản tô lại bộ 4 / bộ 3 và nhà dựa trên lều gốc; chọn mẫu
"Đất 2" và cả ba kiểu nhà): đất nâu đỏ trầm, đường đất nện, cỏ tranh khô, thang gỗ người Dao (dáng ô bộ 3, layout_ts3);
biệt thự Pháp đổ nát, chợ phiên, Đền Mẫu, nhà gỗ người Dao Đỏ, cổng MẪU SƠN trên đỉnh; thông núi, cây hồi, đào rừng,
cỏ tranh, đá. Ảnh đã hậu kỳ ở design/map-art/ai/m17/ (scripts/ ghi cách làm: ground_scene → ground_cells → ladder_cells,
objs2, signs2), bố cục ở layout_m17.py, cách dựng ở map_ai.py.
Chạy: python3 design/map-art/m17_ai.py  → out/19.png, out/10059.png, out/10060.png, out/M17.bin, out/M17_full.png"""
from pathlib import Path

import layout_m17
import layout_ts3
import map_ai

ART = map_ai.Art(
    name='M17', ai=Path(__file__).parent / 'ai' / 'm17', ts=19, far=10059, near=10060, layout=layout_m17.SPEC,
    names=('gate', 'villa', 'market', 'den', 'dao', 'pine', 'anise', 'peach', 'cogon', 'rocks'),
    flips=('peach', 'cogon'),
    trees=[('pine', 2), ('anise', 2), ('peach', 1), ('peach_r', 1)],
    low=['cogon', 'cogon_r', 'rocks'],
    fixed=[('gate', 4, 63), ('peach', 4, 70)],
    sky=(214, 212, 236, 255),
    kit=layout_ts3,
)

if __name__ == '__main__':
    map_ai.build(ART)
