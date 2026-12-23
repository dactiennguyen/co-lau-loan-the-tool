"""Icon túi mới CHỈ trong bản sao Unity (chưa gắn vào games/ hay data/): chép ai/icons/i343–i345.png (+ .meta như
wire.py --icons) vào bản sao, rồi dựng ItemCatalog.txt + ItemArt.asset của bản sao bằng src/cli/export-item-art.ts chạy
trên một gốc tạm (data/items.json đã đổi icon, games -> bản sao). Để xem icon trong các màn mock có sẵn của thú gốc
(smith-spirit-*: 423 Slime, 424 Chồn, 425 Dơi), món gốc cũng tạm mượn icon mới: 425 -> 343, 424 -> 344, 423 -> 345.
mirror_check.sh (ICONS=1) gọi rồi trả bản sao về như games/.

  /usr/bin/python3 mirror_icons.py <bản sao> <thư mục tạm>
"""
import json
import re
import shutil
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
from wire import WIRE, guid  # noqa: E402

BORROW = {425: 343, 424: 344, 423: 345}


def main(mirror, tmp):
    mirror, tmp = Path(mirror), Path(tmp)
    it = mirror / 'Assets/GameAssets/items'
    for w in WIRE:
        ic = w['icon']
        shutil.copyfile(HERE / 'ai' / 'icons' / f'i{ic}.png', it / f'i{ic}.png')
        meta = re.sub(r'guid: [0-9a-f]{32}', f'guid: {guid(f"items/i{ic}.png")}', (it / 'i239.png.meta').read_text(), count=1)
        (it / f'i{ic}.png.meta').write_text(meta)
    if tmp.exists():
        shutil.rmtree(tmp)
    (tmp / 'src/cli').mkdir(parents=True)
    (tmp / 'data').mkdir()
    (tmp / 'package.json').write_text('{"type": "module"}\n')
    shutil.copyfile(ROOT / 'src/cli/export-item-art.ts', tmp / 'src/cli/export-item-art.ts')
    data = json.loads((ROOT / 'data/items.json').read_text(encoding='utf-8'))
    icon = {w['item']: w['icon'] for w in WIRE} | BORROW
    for x in data['items']:
        if x['id'] in icon:
            x['icon'] = icon[x['id']]
    (tmp / 'data/items.json').write_text(json.dumps(data, ensure_ascii=False), encoding='utf-8')
    (tmp / 'games').symlink_to(mirror)
    subprocess.run(['node', '--experimental-strip-types', str(tmp / 'src/cli/export-item-art.ts')], check=True)


if __name__ == '__main__':
    main(*sys.argv[1:3])
