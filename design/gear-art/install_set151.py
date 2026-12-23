"""install_set151.py: chép hình của các bộ đồ 151 (sets.SET151) vào games/Assets/GameAssets (chỉ hình, chưa có món trong
data/items.json):
  - characters/<tấm>.png + <tấm+99>.meta.bytes: 2 nón (kind 0, tóc vẽ sẵn, KHÔNG có mặt nạ m<tấm>.png) + 2 áo mỗi bộ,
  - items/i<icon>.png (icon túi) + data/icons/i<icon>.webp: 8 icon mỗi bộ, từ `icon0` theo thứ tự SLOTS151.
File .meta của Unity chép từ file gốc cùng loại (94300 / 74300 / i346), GUID mới = md5('cllt-gear151-<tên file>'), vì không
chạy Unity trong games/. Chạy lại được: ghi đè hình, giữ GUID. Bộ chưa có `icon0` thì bỏ qua (đặt số trong sets.py trước:
số icon lớn nhất đang có + 1, kiểm lại lúc cài).
Sau đó: npm run export:characters, npm run export:items.

  /usr/bin/python3 design/gear-art/install_set151.py <bộ> [<bộ> ...]
"""
import subprocess
import sys

import sets as S
from install_weapons import CH, ITEMS, ROOT, put


def main(keys):
    for k in keys:
        s = S.SET151[k]
        if s['icon0'] is None:
            print(k, 'chưa có icon0 trong sets.py: bỏ qua')
            continue
        for sheet in s['new']:
            tpl = 94300 if sheet >= 90000 else 74300
            put(S.out_dir(k) / f'{sheet}.png', CH / f'{sheet}.png', CH / f'{tpl}.png')
            put(S.out_dir(k) / f'{sheet + 99}.meta.bytes', CH / f'{sheet + 99}.meta.bytes', CH / f'{tpl + 99}.meta.bytes')
        for i, slot in enumerate(S.SLOTS151):
            src = S.icon_dir(k) / 'out' / f'{slot}.png'
            put(src, ITEMS / f"i{s['icon0'] + i}.png", ITEMS / 'i346.png')
            subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(src), '-o',
                            str(ROOT / f"data/icons/i{s['icon0'] + i}.webp")], check=True)
        print(k, s['new'], f"i{s['icon0']}–i{s['icon0'] + 7}")


if __name__ == '__main__':
    main(sys.argv[1:])
