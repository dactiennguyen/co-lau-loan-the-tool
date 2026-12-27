"""install.py: chép 3 cải trang đã duyệt (13/12) vào games/Assets/GameAssets:
  - characters/<tấm>.png + <tấm+99>.meta.bytes (ai/<bộ>/pose/out), .meta Unity chép từ 74400 (đồ 151, RGBA32 không nén),
  - items/i<icon>.png (ai/<bộ>/icon.png, icon.py), .meta từ i410; data/icons/i<icon>.webp,
  - thêm sprite icon vào cuối ItemArt.asset (icons[] theo chỉ số = số icon) nếu chưa có.
GUID = md5('cllt-costume-<tên file>'). Chạy lại được (ghi đè hình, giữ GUID). Sau đó: npm run export:characters.
Thứ tự khi dựng lại tấm: posesheet.py → soft.py (nét, màu, bóng, mép; python3.13) → icon.py → install.py. Lưới dùng:
  posesheet.py <bộ> <tấm> cướp biển 0=30 1=32 2=33 3=25; ninja 0=30 1=34 2=34 3=27; samurai 0=31 1=34 2=33 3=25. Lưới từ 16/12: g0 + g1 có 6 bước chạy vẽ chung một
  lượt (redo_pose.py runprep / runmerge, tay phải duỗi ra sau nắm cán), chém 2.1 + 2.2 và nhảy có tay bị khăn che vẽ lại
  bằng tpl; 4 khung leo vẽ lại theo dáng gốc (climbprep / climbmerge), giáp vai samurai về một tay (padprep / padmerge), ninja
  10 khung sửa quần, mặt nạ, gối (fixprep / fixmerge; giữ đầu Codex, KEEP_OWN), samurai thêm bàn chân sau ở bước chạy 1.2, 1.5 (footfix); cướp biển đổi màu bằng recolour.py (posesheet.py tự gọi).
  Soát lại 16/12 tối (không vẽ lưới mới): touch.py (posesheet.py tự gọi) sửa màu lạc giữa các khung + chép mảnh thiếu; posesheet.py KEEP_OWN, HEAD_OPT, NUDGE. Kiểm chỗ nắm tay: gripcheck.py.
  22/12 (tplgrid.py): Titan robot_6c 141000 2=5 4=4, Thợ Săn Rồng dragon_3 141100 2=4 4=5 (các lưới khác lượt 1). Lưới sửa sau review =
  lưới lượt 1 ghép thêm ô Codex sửa (Titan g2 ô 3, 6: chân nhảy, mắt gục; g4: ống xả sau lưng; Rồng g2 ô 5: mũ quay theo đầu khi bị
  đánh; g4: gấu áo choàng nhọn + gai cam khi quay lưng).
  /usr/bin/python3 design/costume-art/install.py"""
import hashlib, subprocess, re
from pathlib import Path
HERE = Path(__file__).resolve().parent; ROOT = HERE.parent.parent
GA = ROOT / 'games/Assets/GameAssets'; CH, ITEMS = GA / 'characters', GA / 'items'
ITEM_ART = ROOT / 'games/Assets/Games/Content/ItemArt.asset'
SETS = {'pirate_c_s': (140700, 411), 'ninja_c_s': (140800, 412), 'samurai_c_s': (140900, 413),
        'robot_6c': (141000, 475), 'dragon_3': (141100, 476)}  # 22/12 vẽ Titan Lò Lửa, Thợ Săn Rồng; 27/12 thành món 913, 914

def guid(name): return hashlib.md5(f'cllt-costume-{name}'.encode()).hexdigest()

def put(src, dst, template, smooth=False):
    dst.write_bytes(src.read_bytes())
    lines = template.with_name(template.name + '.meta').read_text().split('\n')
    if smooth: lines = [l.replace('filterMode: 0', 'filterMode: 1') for l in lines]  # TextureFilterSpec: cải trang lọc mượt
    dst.with_name(dst.name + '.meta').write_text('\n'.join(f'guid: {guid(dst.name)}' if l.startswith('guid: ') else l for l in lines))

art = ITEM_ART.read_text()
for key, (sheet, icon) in SETS.items():
    out = HERE / 'ai' / key / 'pose/out'
    put(out / f'{sheet}.png', CH / f'{sheet}.png', CH / '74400.png', smooth=True)
    put(out / f'{sheet + 99}.meta.bytes', CH / f'{sheet + 99}.meta.bytes', CH / '74499.meta.bytes')
    if icon is None: print(key, sheet); continue
    put(HERE / 'ai' / key / 'icon.png', ITEMS / f'i{icon}.png', ITEMS / 'i410.png')
    subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(HERE / 'ai' / key / 'icon.png'), '-o',
                    str(ROOT / f'data/icons/i{icon}.webp')], check=True)
    g = guid(f'i{icon}.png')
    if g not in art:
        n = len(re.findall(r'^  - \{fileID: ', art, re.M))  # cả ô trống {fileID: 0}: icons[] theo chỉ số
        assert n == icon, f'ItemArt có {n} icon, cần đúng {icon} trước khi thêm i{icon}'
        art = art.replace('  catalog: ', f'  - {{fileID: 21300000, guid: {g}, type: 3}}\n  catalog: ', 1)
    print(key, sheet, f'i{icon}')
ITEM_ART.write_text(art)
