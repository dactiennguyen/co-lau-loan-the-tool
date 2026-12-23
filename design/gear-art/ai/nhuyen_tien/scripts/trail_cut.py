"""trail_cut.py <trail/codex_N.png>: cắt vệt chém 2 ô (khung 3, 4) từ ảnh Codex → sheet/trail_3.png, sheet/trail_4.png
(toạ độ khung khuôn). Chỉ giữ phần trong bóng vệt khuôn nới 3 px, bỏ chỗ bút (bút dán lại nguyên pixel ở preview)."""
import sys, json
sys.path.insert(0, '/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/nhuyen_tien/scripts')
from PIL import Image, ImageFilter, ImageChops
import importlib.util
spec = importlib.util.spec_from_file_location('post_key', '/Volumes/D/TEST/co-lau-loan-the/design/gear-art/ai/nhuyen_tien/scripts/post.py')
src = open(spec.origin).read(); key_src = src[src.index('def key(img):'):src.index('im = key(im)')]
ns = {}; exec(key_src, ns); key = ns['key']
L = json.load(open('trail/layout.json')); K = L['K']
im = Image.open(sys.argv[1]).convert('RGBA'); G = Image.open('trail/grid_in.png')
sx, sy = im.width / G.width, im.height / G.height
TOFF = {int(k): v['mask_off'] for k, v in json.load(open('sheet/throw.json')).items()}   # vệt ném: góc mặt nạ trong toạ độ khung khuôn
off = {int(k): v for k, v in json.load(open('sheet/frames.json')).items()}
for i, (x, y, w, h), (mx, my) in zip((3, 4), L['pos'], L['mpos']):
    m = Image.open(f'sheet/trail_mask_{i}.png')
    c = im.crop((round(x * sx), round(y * sy), round((x + w) * sx), round((y + h) * sy))).resize((w // K, h // K), Image.LANCZOS)
    c = key(c).crop((mx, my, mx + m.width, my + m.height))
    keep = m.filter(ImageFilter.MaxFilter(7))
    br = Image.new('L', m.size); b = Image.open(f'sheet/frame_{i}.png'); br.paste(b.getchannel('A'), (off[i][0] - TOFF[i][0], off[i][1] - TOFF[i][1]))
    keep = ImageChops.subtract(keep, br.point(lambda v: 255 if v > 120 else 0).filter(ImageFilter.MaxFilter(3)))
    c.putalpha(ImageChops.multiply(c.getchannel('A'), keep))
    # bỏ mẩu vụn: chỉ giữ thành phần liên thông lớn nhất (alpha > 40) cùng viền mờ quanh nó
    A = c.getchannel('A'); a = A.load(); W, H = A.size; seen = set(); comps = []
    for y0 in range(H):
        for x0 in range(W):
            if a[x0, y0] > 40 and (x0, y0) not in seen:
                st = [(x0, y0)]; seen.add((x0, y0)); comp = []
                while st:
                    px, py = st.pop(); comp.append((px, py))
                    for nx, ny in ((px+1, py), (px-1, py), (px, py+1), (px, py-1)):
                        if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and a[nx, ny] > 40:
                            seen.add((nx, ny)); st.append((nx, ny))
                comps.append(comp)
    big = max(comps, key=len); km = Image.new('L', A.size); kp = km.load()
    for q in big: kp[q] = 255
    c.putalpha(ImageChops.multiply(A, km.filter(ImageFilter.MaxFilter(3))))
    c.save(f'sheet/trail_{i}.png'); print(i, c.size)
