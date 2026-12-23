"""raw/<tên>/out.png -> final/<tên>.png: cắt đúng tỉ lệ ảnh game, phóng lên 2148x1200 (ngang) / 1024x1024 (dọc)."""
from pathlib import Path
from PIL import Image, ImageFilter
W = Path(__file__).resolve().parents[1]; (W/'final').mkdir(exist_ok=True)
for p in sorted(W.glob('raw/*/out.png')):
    im = Image.open(p).convert('RGB'); w, h = im.size
    if w == h: im = im.resize((1024, 1024), Image.LANCZOS)
    else:
        nh = round(w*1200/2148); t = (h-nh)//2
        im = im.crop((0, t, w, t+nh)).resize((2148, 1200), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1.2, 60, 2))
    im.save(W/'final'/f'{p.parent.name}.png'); print(p.parent.name, im.size)
