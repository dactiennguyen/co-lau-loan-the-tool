"""look.py N OUT.png [from to step] [columns]: ticks of a packed title on a plain ground, read back from the sheet."""
import sys
from PIL import Image, ImageDraw
from cut import H
from refs import frames
n, out, *r = sys.argv[1:]
f, _ = frames(int(n), H / 'out/sheet')
a, b, step, cols = [int(v) for v in r] + [0, len(f), 4, 5][len(r):]
pick = list(range(a, min(b, len(f)), step))
w, h = f[0].size
z = 1.25
W, HT = round(w * z), round(h * z)
o = Image.new('RGB', (W * cols, HT * -(-len(pick) // cols)), (84, 104, 88))
d = ImageDraw.Draw(o)
for i, k in enumerate(pick):
    p = f[k].resize((W, HT), Image.LANCZOS)
    o.paste(p, (i % cols * W, i // cols * HT), p)
    d.text((i % cols * W + 4, i // cols * HT + 2), str(k), fill='white')
o.save(out)
