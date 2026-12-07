"""icon.py: icon 96×96 từ master.png theo kiểu icon vũ khí 101 (mục 6.5): bút chéo, lông bút góc dưới trái, đầu rồng giữa ô,
đuôi cán ra góc trên phải bị ô cắt; khung be của game (gear_art.frame('vk')), thêm 1 px viền ngoài đỏ thẫm cho nét icon dày hơn.
  icon.py <góc> <cỡ> <dời x> <dời y> <tên> [nguồn]   cỡ = chiều rộng nguồn trong icon (px icon)"""
import sys
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art')
from PIL import Image, ImageChops, ImageDraw, ImageFilter
import gear_art as A
ang, size, dx, dy, name = float(sys.argv[1]), float(sys.argv[2]), float(sys.argv[3]), float(sys.argv[4]), sys.argv[5]
S = 4
m = Image.open(sys.argv[6] if len(sys.argv) > 6 else 'master.png').convert('RGBA')   # 6: ảnh nguồn khác (roi cuộn: icon/curl_*.png)
k = size * S / m.width
m = m.resize((round(m.width * k), round(m.height * k)), Image.LANCZOS).rotate(ang, Image.BICUBIC, expand=True)
canvas = Image.new('RGBA', (96 * S, 96 * S))
canvas.alpha_composite(m, (round((48 + dx) * S - m.width / 2), round((48 + dy) * S - m.height / 2)))
item = canvas.resize((96, 96), Image.LANCZOS)
a = item.getchannel('A')
ring = ImageChops.subtract(a.filter(ImageFilter.MaxFilter(3)), a)
out = A.frame('vk').copy()
o = Image.new('RGBA', (96, 96), (92, 12, 18, 255)); o.putalpha(ring)
lay = Image.new('RGBA', (96, 96)); lay.alpha_composite(o); lay.alpha_composite(item)
clip = Image.new('L', (96, 96)); ImageDraw.Draw(clip).rounded_rectangle((5, 5, 90, 90), 5, fill=255)
lay.putalpha(ImageChops.multiply(lay.getchannel('A'), clip))
out.alpha_composite(lay); out.save(f'icon/{name}.png'); print(name)
