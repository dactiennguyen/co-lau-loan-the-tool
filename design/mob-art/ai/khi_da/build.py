"""Khỉ Đá Mẫu Sơn: cắt lưới Codex (codex_battle.png, codex_walk.png) thành tấm trận + tấm đi bộ theo khuôn dê 100400.
python3 build.py <số tấm trận> <thư mục ra>    ví dụ: python3 build.py 102000 out
Ra: <n>.png + <n+9>.fx.bytes (tấm trận), <n+8>.png + <n+8>.fx.bytes (tấm đi bộ), preview_*.gif, contact.png"""
import copy, json, sys
from pathlib import Path
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_build as B, mob_sheets as M
from PIL import Image

BASE = 100400
# 06/12: dựng lại bằng mob_build hiện tại (nét theo hướng sáng, màu dịu SOFT_S, chân ngang khuôn) thay bản pipeline cũ (nét
# đậm đều, S 0,63). Vùng xoá bóng Codex không nới (ell_grow (1, 0, 0)): nới mặc định ăn mép dưới chùy chạm đất.
EG = (1.0, 0, 0)
n, out = int(sys.argv[1]), Path(sys.argv[2])
out.mkdir(parents=True, exist_ok=True)

# tấm trận: 0 đứng, 1 vung, 2 vung (vệt), 3 lao, 4 đau; đứng bước 2 = thở
bim, bfx = M.load(BASE)
base = [M.pose(bim, bfx, a, st) for a, st in ((0, 0), (1, 0), (1, 1), (2, 0), (3, 0))]
lay = json.load(open(HERE / 'battle_lay.json'))
c0 = B.cut(HERE / 'codex_battle.png', dict(lay, cells=lay['cells'][:1]), base[:1], ell_grow=EG)[0]
TONE = B.adjust_for(B.measure_img(c0.crop(c0.getbbox())))      # màu dịu như mob_job standcut
cells = B.cut(HERE / 'codex_battle.png', lay, base, tone=TONE, ell_grow=EG, own_shadow='fit')
stand, swing0, swing1, lunge, hurt = cells[:5]
frames_img = [stand, B.breathe(stand), swing0, swing1, lunge, hurt]
trimmed = [B.trim(f) for f in frames_img]
sheet, boxes = B.pack([t[0] for t in trimmed])
_, fx = M.load(BASE)
fx = copy.deepcopy(fx)
fx.update(sheet=n, w=sheet.width, h=sheet.height, frames=boxes)
# khuôn: đứng [0],[1]; vung [2],[3]; lao [4]; đau [5]; ngã [5]
use = {0: [0, 1], 1: [2, 3], 2: [4], 3: [5], 4: [5]}
for a in fx['acts']:
    a['steps'] = [[(f, trimmed[f][1], trimmed[f][2])] for f in use[a['id']]]
sheet.save(out / f'{n}.png')
(out / f'{n + 9}.fx.bytes').write_bytes(B.write_fx(fx))

# tấm đi bộ: 6 dáng then chốt, bước i dùng dáng (i % 12) // 2 như vòng 12 bước của khuôn
wim, wfx0 = M.load(BASE, walk=True)
wbase = [M.pose(wim, wfx0, 0, st) for st in (0, 0, 2, 4, 6, 8, 10)]
wcells = B.cut(HERE / 'codex_walk.png', json.load(open(HERE / 'walk_lay.json')), wbase, tone=TONE, ell_grow=EG, own_shadow='fit')[1:7]
wt = [B.trim(f) for f in wcells]
wsheet, wboxes = B.pack([t[0] for t in wt], 512)
_, wfx = M.load(BASE, walk=True)
wfx = copy.deepcopy(wfx)
wfx.update(sheet=n + 8, w=wsheet.width, h=wsheet.height, frames=wboxes)
for a in wfx['acts']:
    a['steps'] = [[(k, wt[k][1], wt[k][2])] for k in ((i % 12) // 2 for i in range(len(a['steps'])))]
wsheet.save(out / f'{n + 8}.png')
(out / f'{n + 8}.fx.bytes').write_bytes(B.write_fx(wfx))

# kiểm: đọc lại bằng mob_sheets như game đọc, đo màu từng khung, gif theo bảng nhịp (40 ms một nhịp)
bad = B.report([(f'trận khung {i}', t[0]) for i, t in enumerate(trimmed)] + [(f'đi khung {i}', t[0]) for i, t in enumerate(wt)])
print('khung lệch khoảng gốc:', bad)
