"""install_weapons.py: chép 5 vũ khí 151 từ design/gear-art/ai/<món>/ vào games/Assets/GameAssets (chỉ hình, chưa có món trong
data/items.json):
  - characters/<tấm>.png + <tấm+99>.meta.bytes (tấm sheet/out),
  - vfx/world/wfx_<tấm+99>_{glow,near,fire,lightning,frost}.png + wfx_<tấm+99>.dat.bytes (JSON wfx mã hoá như file gốc,
    wfx_encode.ts), để export-character-fx.ts đưa vào CharacterFxArt.asset như wfx gốc,
  - items/i<icon>.png (icon túi) + data/icons/i<icon>.webp.
File .meta của Unity chép từ file gốc cùng loại (89100, wfx_89199, i346), GUID mới = md5('cllt-gear151-<tên file>'), vì không
chạy Unity trong games/. Chạy lại được: ghi đè hình, giữ GUID.
Sau đó: npm run export:characters, node --experimental-strip-types src/cli/export-character-fx.ts, npm run export:items.

  /usr/bin/python3 design/gear-art/install_weapons.py [món ...]     # không ghi món = chép hết
"""
import hashlib
import subprocess
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
GA = ROOT / 'games/Assets/GameAssets'
CH, VFX, ITEMS = GA / 'characters', GA / 'vfx/world', GA / 'items'

# món -> (tấm, số icon). Số icon nối tiếp icon cuối của bảng (346 = Cánh Tinh Hà).
WEAPONS = {
    'phan_quan_but': (89400, 347),
    'bao_lien_dang': (89500, 348),
    'nhat_nguyet_luan': (89600, 349),
    'nhuyen_tien': (89700, 350),
    'kiem_rong': (89800, 351),
    'yen_nguyet': (88900, 400),     # Đại Đao Yển Nguyệt, vũ khí bộ Âu Cơ (10/12; icon sau i399 của các bộ 151)
}
PAGES = ('glow', 'near', 'fire', 'lightning', 'frost')


def meta(dst: Path, template: Path):
    """dst.meta = template.meta với GUID riêng của dst."""
    lines = template.with_name(template.name + '.meta').read_text().split('\n')
    g = hashlib.md5(f'cllt-gear151-{dst.name}'.encode()).hexdigest()
    lines = [f'guid: {g}' if ln.startswith('guid: ') else ln for ln in lines]
    dst.with_name(dst.name + '.meta').write_text('\n'.join(lines))


def put(src: Path, dst: Path, template: Path):
    dst.write_bytes(src.read_bytes())
    meta(dst, template)


def main(only=()):
    for key, (sheet, icon) in WEAPONS.items():
        if only and key not in only:
            continue
        w = HERE / 'ai' / key
        wfx = sheet + 99
        put(w / f'sheet/out/{sheet}.png', CH / f'{sheet}.png', CH / '89100.png')
        put(w / f'sheet/out/{wfx}.meta.bytes', CH / f'{wfx}.meta.bytes', CH / '89199.meta.bytes')
        for p in PAGES:
            put(w / f'wfx/wfx_{wfx}_{p}.png', VFX / f'wfx_{wfx}_{p}.png', VFX / f'wfx_89199_{p}.png')
        dat = VFX / f'wfx_{wfx}.dat.bytes'
        subprocess.run(['node', '--experimental-strip-types', '--no-warnings', str(HERE / 'wfx_encode.ts'),
                        str(w / f'wfx/wfx_{wfx}.json'), str(dat)], check=True)
        meta(dat, VFX / 'wfx_89199.dat.bytes')
        put(w / 'icon/icon.png', ITEMS / f'i{icon}.png', ITEMS / 'i346.png')
        subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(w / 'icon/icon.png'), '-o',
                        str(ROOT / f'data/icons/i{icon}.webp')], check=True)
        print(key, sheet, wfx, f'i{icon}')


if __name__ == '__main__':
    import sys
    main(sys.argv[1:])
