#!/usr/bin/env python3
"""Refactor safety check for UiMock renders.

  pixdiff.py mask BASE_DIR OTHER_DIR... OUT_MASK_DIR   build a per-pixel noise mask: pixels that differ between baseline runs
                                                       of the same code (moving mobs, animation, clock), dilated by 3 px
  pixdiff.py check BASE_DIR MASK_DIR NEW_DIR           count pixels that differ (>8 in any channel) outside the mask
Run with /usr/bin/python3 (has Pillow).
"""
import sys, os
from PIL import Image, ImageChops, ImageFilter

def diff(a, b):
    return ImageChops.difference(a, b).convert('L').point(lambda v: 255 if v > 8 else 0)

def pngs(d): return sorted(f for f in os.listdir(d) if f.endswith('.png'))

if sys.argv[1] == 'mask':
    base, others, out = sys.argv[2], sys.argv[3:-1], sys.argv[-1]
    os.makedirs(out, exist_ok=True)
    for f in pngs(base):
        a = Image.open(os.path.join(base, f)).convert('RGB')
        m = Image.new('L', a.size, 0)
        for o in others:
            m = ImageChops.lighter(m, diff(a, Image.open(os.path.join(o, f)).convert('RGB')))
        m.filter(ImageFilter.MaxFilter(7)).save(os.path.join(out, f))
    print('mask written', out)
else:
    base, maskd, new = sys.argv[2:5]
    bad = 0
    for f in pngs(base):
        p = os.path.join(new, f)
        if not os.path.exists(p): print('MISSING', f); bad += 1; continue
        a, b = Image.open(os.path.join(base, f)).convert('RGB'), Image.open(p).convert('RGB')
        if a.size != b.size: print('SIZE', f); bad += 1; continue
        d = ImageChops.subtract(diff(a, b), Image.open(os.path.join(maskd, f)))
        n = sum(1 for v in d.getdata() if v)
        if n > 20: print(f'DIFF {f} {n} px bbox={d.getbbox()}'); bad += 1
    print(f'{bad} differing of {len(pngs(base))}')
