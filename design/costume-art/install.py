"""install.py: chép 3 cải trang đã duyệt (13/12) vào games/Assets/GameAssets:
  - characters/<tấm>.png + <tấm+99>.meta.bytes (ai/<bộ>/pose/out), .meta Unity chép từ 74400 (đồ 151, RGBA32 không nén),
  - items/i<icon>.png (ai/<bộ>/icon.png, icon.py), .meta từ i410; data/icons/i<icon>.webp,
  - thêm sprite icon vào cuối ItemArt.asset (icons[] theo chỉ số = số icon) nếu chưa có.
GUID = md5('cllt-costume-<tên file>'). Chạy lại được (ghi đè hình, giữ GUID). Sau đó: npm run export:characters.
Thứ tự khi dựng lại tấm: posesheet.py → edge_aa.py (làm mượt mép, python3.13) → icon.py → install.py. Lưới dùng:
  posesheet.py pirate_c_s 140700 0=2 1=22 2=20 3=25 | ninja_c_s 140800 0=3 1=22 2=20 3=25 | samurai_c_s 140900 0=2 1=23 2=22 3=25
  (codex_2x = lưới cũ với các ô cầm vũ khí vẽ lại bằng redo_pose.py tpl; ninja g0 codex_3 = tay phải khung đứng hạ xuống
  khe cán, ai/ninja_c_s/pose/arm0).
  /usr/bin/python3 design/costume-art/install.py"""
import hashlib, subprocess, re
from pathlib import Path
HERE = Path(__file__).resolve().parent; ROOT = HERE.parent.parent
GA = ROOT / 'games/Assets/GameAssets'; CH, ITEMS = GA / 'characters', GA / 'items'
ITEM_ART = ROOT / 'games/Assets/Games/Content/ItemArt.asset'
SETS = {'pirate_c_s': (140700, 411), 'ninja_c_s': (140800, 412), 'samurai_c_s': (140900, 413)}

def guid(name): return hashlib.md5(f'cllt-costume-{name}'.encode()).hexdigest()

def put(src, dst, template):
    dst.write_bytes(src.read_bytes())
    lines = template.with_name(template.name + '.meta').read_text().split('\n')
    dst.with_name(dst.name + '.meta').write_text('\n'.join(f'guid: {guid(dst.name)}' if l.startswith('guid: ') else l for l in lines))

art = ITEM_ART.read_text()
for key, (sheet, icon) in SETS.items():
    out = HERE / 'ai' / key / 'pose/out'
    put(out / f'{sheet}.png', CH / f'{sheet}.png', CH / '74400.png')
    put(out / f'{sheet + 99}.meta.bytes', CH / f'{sheet + 99}.meta.bytes', CH / '74499.meta.bytes')
    put(HERE / 'ai' / key / 'icon.png', ITEMS / f'i{icon}.png', ITEMS / 'i410.png')
    subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(HERE / 'ai' / key / 'icon.png'), '-o',
                    str(ROOT / f'data/icons/i{icon}.webp')], check=True)
    g = guid(f'i{icon}.png')
    if g not in art:
        n = len(re.findall(r'^  - \{fileID: 21300000', art, re.M))
        assert n == icon, f'ItemArt có {n} icon, cần đúng {icon} trước khi thêm i{icon}'
        art = art.replace('  catalog: ', f'  - {{fileID: 21300000, guid: {g}, type: 3}}\n  catalog: ', 1)
    print(key, sheet, f'i{icon}')
ITEM_ART.write_text(art)
