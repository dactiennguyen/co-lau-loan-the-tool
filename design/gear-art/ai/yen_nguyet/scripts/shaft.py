"""shaft.py: master.png (khe tay hở giữa cán và mẩu ngọc đuôi) -> f0.png + off.txt có cán liền một cây, dài đúng như master.png: khe
được lấp bằng một khúc xanh của chính cán, chỗ tay do frames.py khoét (20/12). Lưỡi và đầu hạc giữ nguyên. master.png không đổi vì
icon.py vẽ từ nó. Chạy trong ai/yen_nguyet, rồi chạy frames.py."""
import os, subprocess, sys
from pathlib import Path
from PIL import Image
END, GEM, BITE = 697, 724, 4         # master.png: hết khâu vàng cuối, đầu mẩu ngọc, phần cổ ngọc ngậm vào cán
GREEN = 620                          # đầu một khúc cán xanh trơn
m = Image.open('master.png').convert('RGBA')
out = m.copy()
out.paste(m.crop((GREEN, 0, GREEN + GEM + BITE - END, m.height)), (END, 0))
out.alpha_composite(m.crop((GEM, 0, m.width, m.height)), (GEM, 0))
out.save('master_long.png')
subprocess.run([sys.executable, str(Path(__file__).with_name('fit.py')), 'long'], check=True, env={**os.environ, 'ANCHOR': 'master.png'})
Path('f0_long.png').replace('f0.png')
Path('off_long.txt').replace('off.txt')
Path('board.png').unlink()
Path('master_long.png').unlink()
