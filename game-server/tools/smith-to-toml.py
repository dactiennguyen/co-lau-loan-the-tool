#!/usr/bin/env python3
"""Ghi bảng [smith] của data/world.toml từ số mặc định trong code (`SmithRules::default()`, crates/core/src/smith/config.rs):
bảng nâng cấp 16 dòng (DEFAULT_STEPS), Cẩn thận, luyện đá, tách đá, trần + theo cấp, Đổi hệ, Ghép Nhẫn Luyện Ngục, Linh
thú. Giữ `npc` đang có trong file.

Ghi đè vùng giữa hai dòng đánh dấu (lần đầu: thay khối `[smith]` / `npc = …`):

    python3 game-server/tools/smith-to-toml.py

Số in ra do `cargo run -p game-core --example smith-defaults` sinh (đọc lại đúng bằng mặc định mới in). Test
`the_world_smith_table_equals_the_code_defaults` (crates/core/src/smith/tests.rs) báo khi hai bên lệch.
"""
import re
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SERVER = ROOT / 'game-server'
WORLD = SERVER / 'data/world.toml'
BEGIN = '# ---- Pháp sư: sinh bằng tools/smith-to-toml.py từ SmithRules::default(), đừng sửa tay. Bắt đầu ----'
END = '# ---- Pháp sư: hết ----'


def main():
    text = WORLD.read_text()
    if BEGIN in text:
        head, rest = text.split(BEGIN, 1)
        body, tail = rest.split(END, 1)
        tail = tail.removeprefix('\n')
    else:
        m = re.search(r'^\[smith\]\nnpc = \d+\n', text, re.M)
        if not m:
            raise SystemExit('không thấy khối [smith] / npc = … trong world.toml')
        head, body, tail = text[:m.start()], m.group(0), text[m.end():]
    npc = re.search(r'^npc = (\d+)$', body, re.M)
    if not npc:
        raise SystemExit('khối [smith] không có npc')
    out = subprocess.run(
        ['cargo', 'run', '-q', '-p', 'game-core', '--example', 'smith-defaults', '--', npc.group(1)],
        cwd=SERVER, check=True, capture_output=True, text=True,
    ).stdout
    WORLD.write_text(f'{head}{BEGIN}\n{out}{END}\n{tail}')
    print(f'đã ghi [smith] (npc = {npc.group(1)}) vào {WORLD.relative_to(ROOT)}')


if __name__ == '__main__':
    main()
