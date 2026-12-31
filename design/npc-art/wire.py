"""Gắn NPC mới vào game (docs/remake/npc-art.md mục Gắn). Chưa chạy --write cho tới khi người dùng duyệt hình.

  python3 wire.py [m31]          (mặc định) ghi .meta cạnh tệp trong ai/<khoá>/out/ + in việc sẽ làm, không đụng games/
  python3 wire.py [m31] --write  chép n.png, (n+1).png, (n+9).fx.bytes + .meta vào games/Assets/GameAssets/npcs/, đổi `sheet`
                                 trong REMAKE_NPCS (src/cli/export-map-entities.ts) sang số tấm mới (NPC chưa có dòng thì thêm
                                 dòng, tên và lời lấy ở world.toml), chạy npm run export:entities, kiểm MapEntityArt.asset có
                                 n và n+1 của mọi NPC trong nhóm
Nhóm: mặc định 8 NPC M16/M17 (171–178); `m31` = 5 NPC M31 (184–188, npcs_m31.py); `m33` = 5 NPC M33 (190–194,
npcs_m33.py); `m34` = 5 NPC M34 (195–199, npcs_m34.py); `m1` = 7 NPC Làng Thanh Khê vẽ lại
(npcs_m1.py; tấm đặt sẵn ở REMAKE_LOOKS, không sửa REMAKE_NPCS).

.meta chép của tấm gốc 110160 (png) / 110169 (.fx.bytes), GUID = md5('cllt-npc-<tên tệp>') (cố định, như quái: cllt-mob-)."""
import hashlib
import re
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
NPCS = ROOT / 'games' / 'Assets' / 'GameAssets' / 'npcs'
EXPORT = ROOT / 'src' / 'cli' / 'export-map-entities.ts'
sys.path.insert(0, str(HERE))
from npcs import SPECS  # noqa: E402
from npcs_m31 import IDS_M31, SPECS_M31  # noqa: E402
from npcs_m33 import IDS_M33, SPECS_M33  # noqa: E402
from npcs_m34 import IDS_M34, SPECS_M34  # noqa: E402
from npcs_m1 import IDS_M1, SPECS_M1  # noqa: E402

SPECS.update(SPECS_M31)
SPECS.update(SPECS_M33)
SPECS.update(SPECS_M34)
SPECS.update(SPECS_M1)
WORLD = ROOT / 'game-server' / 'data' / 'world.toml'
# id NPC (game-server/data/world.toml, chuỗi nhiệm vụ 63–80) -> khoá trong npcs.py
IDS = {171: 'bach_van', 172: 'mac_uy', 173: 'han_quang', 174: 'linh_thien_mon',
       175: 'gia_lang', 176: 'a_suong', 177: 'hac_son', 178: 'tan_binh'}
if 'm31' in sys.argv:
    IDS = IDS_M31
if 'm33' in sys.argv:
    IDS = IDS_M33
if 'm34' in sys.argv:
    IDS = IDS_M34
if 'm1' in sys.argv:
    IDS = IDS_M1


def files(key):
    n = SPECS[key]['n']
    return [f'{n}.png', f'{n + 1}.png', f'{n + 9}.fx.bytes']


def meta_for(name):
    tmpl = (NPCS / ('110160.png.meta' if name.endswith('.png') else '110169.fx.bytes.meta')).read_text().split('\n')
    tmpl[1] = 'guid: ' + hashlib.md5(f'cllt-npc-{name}'.encode()).hexdigest()
    return '\n'.join(tmpl)


def prepare():
    for key in IDS.values():
        out = HERE / 'ai' / key / 'out'
        for f in files(key):
            if not (out / f).exists():
                raise SystemExit(f'thiếu {out / f}')
            (out / f'{f}.meta').write_text(meta_for(f))
    print('đã ghi .meta trong ai/<khoá>/out/')


def write():
    prepare()
    for key in IDS.values():
        out = HERE / 'ai' / key / 'out'
        for f in files(key):
            if (NPCS / f).exists() and (NPCS / f).read_bytes() != (out / f).read_bytes():
                print('ghi đè', NPCS / f)
            shutil.copy(out / f, NPCS / f)
            shutil.copy(out / f'{f}.meta', NPCS / f'{f}.meta')
    src = EXPORT.read_text()
    for nid, key in ({} if 'm1' in sys.argv else IDS).items():  # m1: NPC gốc có trong gói s2c/11, tấm ở REMAKE_LOOKS
        src, k = re.subn(rf"(\{{ id: {nid}, name: '[^']*', sheet: )\d+", rf"\g<1>{SPECS[key]['n']}", src)
        if k == 0:
            name, text = world_npc(nid)
            end = '\n];\nfor (const n of REMAKE_NPCS)'
            src = src.replace(end, f"\n  {{ id: {nid}, name: '{name}', sheet: {SPECS[key]['n']}, text: '{text}' }},{end}", 1)
        elif k != 1:
            raise SystemExit(f'REMAKE_NPCS: id {nid} có {k} dòng')
    EXPORT.write_text(src)
    subprocess.run(['npm', 'run', 'export:entities'], cwd=ROOT, check=True)
    asset = (ROOT / 'games' / 'Assets' / 'Games' / 'Content' / 'MapEntityArt.asset').read_text()
    for key in IDS.values():
        n = SPECS[key]['n']
        for i in (n, n + 1):
            if f'  - id: {i}\n' not in asset:
                raise SystemExit(f'MapEntityArt.asset thiếu tấm {i}')
    print(f'xong: {len(IDS)} NPC trỏ tấm mới; cần Game publish (server không gửi số tấm; NPC mới trong world.toml thì '
          'deploy server cùng lúc)')


def world_npc(nid):
    """Tên và lời của NPC nid trong world.toml (cho dòng REMAKE_NPCS mới)."""
    m = re.search(rf'^\[\[npc\]\]\nid = {nid}\nname = "([^"]*)"\n(?:.*\n)*?text = "([^"]*)"', WORLD.read_text(), re.M)
    if not m:
        raise SystemExit(f'world.toml: không thấy NPC {nid}')
    return m.group(1), m.group(2)


def plan():
    prepare()
    for nid, key in IDS.items():
        s = SPECS[key]
        print(f"NPC {nid} {s['name']}: tấm {s['n']} + chân dung {s['n'] + 1} + {s['n'] + 9}.fx.bytes")
    print('--write: chép vào', NPCS, '; sửa REMAKE_NPCS ở', EXPORT, '; npm run export:entities')


if __name__ == '__main__':
    write() if '--write' in sys.argv else plan()
