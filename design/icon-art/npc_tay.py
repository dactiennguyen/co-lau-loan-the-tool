"""Bước đồ lại bằng tay cho icon vẽ mới của hộp thoại NPC: giữ hình, chỉ đổi cách tô (tay_prompt.txt, chủ game duyệt cho icon menu).

python3.13 npc_tay.py        raw/npc_tay_*/in.png + prompt.txt từ các hình đã chọn (npc_menu.CHOSEN), rồi ./run.sh npc_tay_ren 1 ...
"""
import json

from PIL import Image

import icon
from npc_menu import CHOSEN, SHEETS


def prepare(job):
    cells = [CHOSEN[name] for name in SHEETS[job]]
    spec = json.loads((icon.HERE / f'jobs/{job}.json').read_text())
    key = icon.KEYS[spec['key']]
    sheet = Image.new('RGBA', icon.SHEET, key + (255,))
    cw, ch = icon.SHEET[0] // icon.COLS, icon.SHEET[1] // icon.ROWS
    for i, (source, run, n) in enumerate(cells):
        im = icon.pieces(source, run)[n - 1]
        k = 390 / max(im.size)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        sheet.alpha_composite(im, (i % icon.COLS * cw + (cw - im.width) // 2, i // icon.COLS * ch + (ch - im.height) // 2))
    out = icon.HERE / 'raw' / job
    out.mkdir(parents=True, exist_ok=True)
    sheet.convert('RGB').save(out / 'in.png')
    text = (icon.HERE / 'tay_prompt.txt').read_text()
    head, rest = text.split('1. young swordsman')
    rest = rest[rest.index('\n\nRedraw the same sheet'):]
    items = '\n'.join(f'{i}. {c["desc"]}' for i, c in enumerate(spec['cells'], 1))
    text = (head + items + rest).replace('5 menu icons', f'{len(cells)} menu icons').replace('the same 5 icons', f'the same {len(cells)} icons')
    text = text.replace('flat magenta #FF00FF', f'flat {spec["key"]} #{"%02X%02X%02X" % key}')
    (out / 'prompt.txt').write_text(text)


if __name__ == '__main__':
    for job in SHEETS:
        prepare(job)
