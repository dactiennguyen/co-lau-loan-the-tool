"""Cổ Độc Sư: Codex vẽ bình ở lưới đi màu xanh bạc hà (sắc ~163°, S 0,92) thay vì ô liu như dáng đứng và lưới trận (~67°, S 0,73).
Áo xanh két ở 180–190° nên xoay riêng dải 140–174° về ô liu, ghi codex_walk.png. Chạy trước `mob_job.py build m33 co_doc_su`."""
import sys
from pathlib import Path
from PIL import Image

HERE = Path(__file__).parent
sys.path.insert(0, str(HERE.parents[1]))
import mob_build as B                                  # noqa: E402

run = sys.argv[1] if len(sys.argv) > 1 else 'run_walk1'
im = Image.open(HERE / run / 'out.png').convert('RGBA')
B.shift_hue(im, 140, 174, -96, 0.79, 1.02)
im.convert('RGB').save(HERE / 'codex_walk.png')
print('ghi codex_walk.png từ', run)
