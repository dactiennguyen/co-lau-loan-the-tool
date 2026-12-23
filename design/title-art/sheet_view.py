"""sheet_view.py OUT.png JOB ...: Codex pictures side by side, for looking at them."""
import sys
from PIL import Image, ImageDraw
from cut import art
from still import font
W, HT = 768, 512
jobs = [j for j in sys.argv[2:] if art(j).exists()]
o = Image.new('RGB', (W * 2, (HT + 30) * -(-len(jobs) // 2)), 'black')
d = ImageDraw.Draw(o)
for i, j in enumerate(jobs):
    x, y = i % 2 * W, i // 2 * (HT + 30)
    o.paste(Image.open(art(j)).convert('RGB').resize((W, HT), Image.LANCZOS), (x, y + 30))
    d.text((x + 8, y + 2), j, font=font(22), fill='white')
o.save(sys.argv[1])
