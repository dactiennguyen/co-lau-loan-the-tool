"""Vẽ NPC mới theo NPC gốc cùng vai (docs/remake/npc-art.md). Khai báo ở npcs.py. Python: /usr/bin/python3 (Pillow).

  python3 npc_art.py stand <khoá>                ai/<khoá>/stand_in.png + stand_lay.json + stand_prompt.txt (khung 0 khuôn ×3)
     -> ./codex_run.sh ai/<khoá>/run_stand<i> ai/<khoá>/stand_in.png ai/<khoá>/stand_prompt.txt stand_in.png
  python3 npc_art.py standcut <khoá> <ảnh Codex>  ai/<khoá>/stand_hi.png (hình Codex đã tách nền, cỡ ×SCALE) + số đo
  python3 npc_art.py portrait <khoá>             ai/<khoá>/portrait_in.png (trái: NPC mới, phải: chân dung khuôn) + prompt
     -> ./codex_run.sh ai/<khoá>/run_portrait<i> ai/<khoá>/portrait_in.png ai/<khoá>/portrait_prompt.txt portrait_in.png
  python3 npc_art.py portraitcut <khoá> <ảnh Codex>   ai/<khoá>/portrait_hi.png
  python3 npc_art.py build <khoá> [thư mục]      n.png, (n+1).png, (n+9).fx.bytes (mặc định ai/<khoá>/out) + số đo
  python3 npc_art.py rebuild <khoá> [thư mục]    dựng lại từ ảnh Codex đã chọn (ai/<khoá>/codex_stand.png, codex_portrait.png)
  python3 npc_art.py cands <khoá>                mọi bản run_stand*/ cạnh khuôn: ai/<khoá>/check/cands.png + số đo
  python3 npc_art.py report                      số đo mọi NPC mới cạnh khuôn
  python3 npc_art.py roundtrip                   ghi lại 39 .fx NPC gốc, so từng byte

Định dạng NPC (đo 39 tấm gốc, games/Assets/GameAssets/npcs): tấm ×2, 1 động tác, 2 khung xếp dọc (rộng tấm 128/256/512),
neo 0 (trên-trái), nhịp 18 tick {0×10, 1×8}; khung 1 là khung 0 nén dọc 1–3 px (thở, chân giữ nguyên); không bóng dưới
chân; chân dung (n+1).png ~200×230, nửa người, cắt thẳng ở đáy."""
import colorsys
import json
import math
import statistics as st
import sys
from pathlib import Path

from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
NPCS = ROOT / 'games' / 'Assets' / 'GameAssets' / 'npcs'
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(ROOT / 'design' / 'mob-art'))
sys.path.insert(0, str(ROOT / 'design' / 'pet-art'))
import lines as LN  # noqa: E402
import mob_build as B  # noqa: E402
import mob_sheets as M  # noqa: E402
import pet_art as PA  # noqa: E402
from npcs import SPECS  # noqa: E402

SCALE = 3
GROW = 2            # viền nới thêm ở cỡ ×SCALE (2/3 px tấm): Codex vẽ viền ~2 px, NPC gốc 3 px (ink_stats), đo 06/12 Mạc Uy 2 -> 3
GROW_K = 0.85      # bản 2: viền nới tối thêm ít (viền đã tô lại bằng recolor_outline)
GRAIN_MAX = 7.7     # sạn NPC gốc dáng đứng p90 (tướng giáp 5–7,7)
BG = {'magenta': (255, 0, 255, 255), 'green': (0, 255, 0, 255)}
BGNAME = {'magenta': 'magenta #FF00FF', 'green': 'pure green #00FF00'}


def spec(key):
    s = dict(SPECS[key])
    s['key_name'] = key
    s['dir'] = HERE / 'ai' / key
    s['dir'].mkdir(parents=True, exist_ok=True)
    return s


# ---------- tấm gốc ----------

def load_npc(n):
    return Image.open(NPCS / f'{n}.png').convert('RGBA'), M.parse(NPCS / f'{n + 9}.fx.bytes')


def frame(im, fx, i):
    (fi, dx, dy), = fx['acts'][0]['steps'][i]
    x, y, w, h = fx['frames'][fi]
    return im.crop((x, y, x + w, y + h)), dx, dy


def portrait_of(n):
    return Image.open(NPCS / f'{n + 1}.png').convert('RGBA')


def roundtrip():
    k = 0
    for f in sorted(NPCS.glob('*.fx.bytes')):
        assert B.write_fx(M.parse(f)) == f.read_bytes(), f
        k += 1
    print('khớp từng byte', k, 'tấm NPC')


# ---------- tách nền ----------

def unkey(im, bg):
    """Bỏ nền phẳng (magenta hay xanh lá), mép lẫn nền: giảm alpha + khử ám. Nền xanh lá cho NPC đỏ thẫm, chàm (gần magenta)."""
    im = im.convert('RGBA')
    px = im.load()
    W, H = im.size
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if bg == 'magenta':
                m = min(r, b) - g
                if m > 150 and r > 180 and b > 180:
                    px[x, y] = (0, 0, 0, 0)
                elif m > 40:
                    al = max(0, min(255, int(255 * (1 - (m - 40) / 140))))
                    px[x, y] = (min(r, g + (r - min(r, b)) + 30) if r > b else r, g, min(b, g + 30), min(a, al))
            else:
                m = g - max(r, b)
                if m > 150 and g > 180:
                    px[x, y] = (0, 0, 0, 0)
                elif m > 40:
                    al = max(0, min(255, int(255 * (1 - (m - 40) / 140))))
                    px[x, y] = (r, min(g, max(r, b) + 20), b, min(a, al))
    return im


def biggest(im, keep=0.02):
    """Bỏ mảng rời nhỏ (vụn nền, chữ ký), giữ mảng ≥ keep × mảng lớn nhất (vũ khí rời tay vẫn giữ)."""
    a = im.getchannel('A').point(lambda v: 255 if v > 60 else 0)
    W, H = im.size
    ap = a.load()
    seen = bytearray(W * H)
    comps = []
    for y in range(H):
        for x in range(W):
            if ap[x, y] and not seen[y * W + x]:
                stack, pts = [(x, y)], []
                seen[y * W + x] = 1
                while stack:
                    cx, cy = stack.pop()
                    pts.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < W and 0 <= ny < H and ap[nx, ny] and not seen[ny * W + nx]:
                            seen[ny * W + nx] = 1
                            stack.append((nx, ny))
                comps.append(pts)
    if not comps:
        return im
    big = max(len(c) for c in comps)
    px = im.load()
    for c in comps:
        if len(c) < keep * big:
            for q in c:
                px[q] = (0, 0, 0, 0)
    # điểm mờ (alpha ≤ 60) không dính mảng giữ lại
    keepm = Image.new('L', im.size, 0)
    kp = keepm.load()
    for c in comps:
        if len(c) >= keep * big:
            for q in c:
                kp[q] = 255
    keepm = keepm.filter(ImageFilter.MaxFilter(5)).load()
    for y in range(H):
        for x in range(W):
            if px[x, y][3] and not keepm[x, y]:
                px[x, y] = (0, 0, 0, 0)
    return im


# ---------- dáng đứng ----------

CELL_W = 420            # ô dải mẫu ở cỡ ×SCALE (NPC gốc rộng nhất ~120 px tấm = 360)
STRIP = (4 * CELL_W, 4 * CELL_W * 2 // 3)   # 3:2 như ảnh Codex ra (1536×1024)
GROUND = 70             # đáy chân cách đáy ảnh


def fill_prompt(name, s):
    p = (HERE / 'prompts' / name).read_text()
    for a, b in (('{bgname}', BGNAME[s['key']]), ('{name}', s['name']), ('{role}', s['role']),
                 ('{desc}', s['desc']), ('{line}', s['line']), ('{tall}', s.get('tall', 'as tall as the references'))):
        p = p.replace(a, b)
    return p


def cmd_stand(s):
    """Dải mẫu: 3 NPC gốc khác vai (refs) ×SCALE đứng cùng đất ở ô 1–3, ô 4 trống cho nhân vật mới. NPC khuôn (base) không vào
    ảnh: chỉ dùng cỡ, đáy chân, nhịp."""
    W, H = STRIP
    canvas = Image.new('RGBA', (W, H), BG[s['key']])
    for i, n in enumerate(s['refs']):
        im, fx = load_npc(n)
        f = frame(im, fx, 0)[0]
        f = f.crop(f.getbbox())
        big = f.resize((f.width * SCALE, f.height * SCALE), Image.LANCZOS)
        canvas.alpha_composite(big, (i * CELL_W + (CELL_W - big.width) // 2, H - GROUND - big.height))
    canvas.convert('RGB').save(s['dir'] / 'stand_in.png')
    json.dump(dict(size=(W, H), cell=(3 * CELL_W, 0, CELL_W, H), ground=H - GROUND, scale=SCALE, refs=s['refs'],
                   base=s['base']), open(s['dir'] / 'stand_lay.json', 'w'))
    (s['dir'] / 'stand_prompt.txt').write_text(fill_prompt('stand.txt', s))
    print(s['dir'] / 'stand_in.png', (W, H))


def alpha_comps(im, thr=60):
    """Mảng liền (4 hướng) của điểm alpha > thr: danh sách danh sách điểm."""
    a = im.getchannel('A').point(lambda v: 255 if v > thr else 0)
    W, H = im.size
    ap = a.load()
    seen = bytearray(W * H)
    comps = []
    for y in range(H):
        for x in range(W):
            if ap[x, y] and not seen[y * W + x]:
                stack, pts = [(x, y)], []
                seen[y * W + x] = 1
                while stack:
                    cx, cy = stack.pop()
                    pts.append((cx, cy))
                    for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                        if 0 <= nx < W and 0 <= ny < H and ap[nx, ny] and not seen[ny * W + nx]:
                            seen[ny * W + nx] = 1
                            stack.append((nx, ny))
                comps.append(pts)
    return comps


def cut_cell(s, codex_png, lay, keep=0.02):
    """Nhân vật mới trong ảnh Codex: tách nền từ giữa ô 3 tới mép phải, giữ các mảng có tâm nằm bên phải ranh ô 3/ô 4 (Codex
    hay cho vũ khí, cung chồm sang ô 3; mẫu ô 3 có tâm bên trái nên bị bỏ), bỏ vụn, lấp lỗ. Trả hình đã cắt bbox, hệ số ảnh
    ra/vào, góc trên-trái (điểm ảnh ra)."""
    W, H = lay['size']
    img = Image.open(codex_png).convert('RGBA')
    fx, fy = img.width / W, img.height / H
    if abs(fx / fy - 1) > 0.03:
        print(f'CẢNH BÁO {codex_png}: Codex đổi tỉ lệ khung {img.size} so {W}x{H}')
    cw = lay['cell'][2]
    x0 = round((lay['cell'][0] - cw // 2) * fx)
    region = img.crop((x0, 0, img.width, img.height))
    bgc = Image.new('RGBA', region.size, BG[s['key']])
    bgc.alpha_composite(region)
    region = unkey(bgc, s['key'])
    border = (lay['cell'][0] - 30) * fx - x0
    comps = alpha_comps(region)
    mine = [c for c in comps if sum(p[0] for p in c) / len(c) > border]
    big = max((len(c) for c in mine), default=0)
    mine = [c for c in mine if len(c) >= keep * big]
    out = Image.new('RGBA', region.size, (0, 0, 0, 0))
    rp, op = region.load(), out.load()
    for c in mine:
        for q in c:
            op[q] = rp[q]
    # mép mờ (alpha ≤ 60) sát mảng giữ lại
    km = out.getchannel('A').point(lambda v: 255 if v else 0).filter(ImageFilter.MaxFilter(5)).load()
    for y in range(region.height):
        for x in range(region.width):
            if 0 < rp[x, y][3] <= 60 and km[x, y] and not op[x, y][3]:
                op[x, y] = rp[x, y]
    B.fill_holes(out, int(6 * fx * fy * 4), int(40 * fx * fy * 4))
    bb = out.getbbox()
    if bb[0] < 4:
        print(f'CẢNH BÁO {codex_png}: hình chạm mép trái vùng cắt (dính mẫu ô 3?)')
    if (bb[2] - bb[0]) / fx > 1.6 * cw:
        print(f'CẢNH BÁO {codex_png}: hình rộng {(bb[2] - bb[0]) / fx:.0f} px ảnh vào, có thể dính mẫu ô 3')
    return out.crop(bb), fx, (bb[0] + x0, bb[1])


def cmd_standcut(s, codex_png, out='stand_hi.png'):
    """Ô 4 -> stand_hi.png ở cỡ ×SCALE của tấm. Cỡ: giữ cỡ Codex vẽ so với mẫu (hệ số 1/fx), trừ khi `hscale` trong npcs.py;
    in cao so với khuôn để chỉnh."""
    lay = json.load(open(s['dir'] / 'stand_lay.json'))
    fig, fx, (x, y) = cut_cell(s, codex_png, lay)
    # cỡ: h (cao cả hình, px tấm) trong npcs.py nếu có, không thì giữ cỡ Codex vẽ so với mẫu ×SCALE
    k = s['h'] * SCALE / fig.height if s.get('h') else 1 / fx
    hi = fig.resize((round(fig.width * k), round(fig.height * k)), Image.LANCZOS)
    hi.save(s['dir'] / out)
    json.dump(dict(x=x / fx, y=y / fx, w=hi.width, h=hi.height, codex=str(codex_png)), open(s['dir'] / out.replace('.png', '.json'), 'w'))
    im, bfx = load_npc(s['base'])
    b0 = frame(im, bfx, 0)[0]
    foot = (y + fig.height) / fx - lay['ground']
    print(f"{s['key_name']}: cao {hi.height / SCALE:.0f} px tấm = {hi.height / SCALE / b0.height:.2f}× khuôn {s['base']}, "
          f"rộng {hi.width / SCALE:.0f}, chân lệch đất {foot:+.0f} px ảnh vào")
    return hi


# ---------- chân dung ----------

def cmd_portrait(s):
    """Dải: ô 1 = NPC mới (stand_hi), ô 2–3 = chân dung của 2 NPC mẫu đầu (refs) ×P, ô 4 trống cho chân dung mới."""
    hi = Image.open(s['dir'] / 'stand_hi.png').convert('RGBA')
    k = 2
    refs = [portrait_of(n) for n in s['refs'][:2]]
    cw = max(r.width for r in refs) * k + 60
    W = 4 * cw
    H = W * 2 // 3
    canvas = Image.new('RGBA', (W, H), BG[s['key']])
    bottom = H - 60
    for i, r in enumerate(refs, 1):
        big = r.resize((r.width * k, r.height * k), Image.LANCZOS)
        canvas.alpha_composite(big, (i * cw + (cw - big.width) // 2, bottom - big.height))
    rh = max(r.height for r in refs) * k
    sk = min(rh * 1.1 / hi.height, (cw - 40) / hi.width)
    sbig = hi.resize((round(hi.width * sk), round(hi.height * sk)), Image.LANCZOS)
    canvas.alpha_composite(sbig, ((cw - sbig.width) // 2, bottom - sbig.height))
    canvas.convert('RGB').save(s['dir'] / 'portrait_in.png')
    json.dump(dict(size=(W, H), cell=(3 * cw, 0, cw, H), bottom=bottom, scale=k), open(s['dir'] / 'portrait_lay.json', 'w'))
    (s['dir'] / 'portrait_prompt.txt').write_text(fill_prompt('portrait.txt', s) + (('\n' + s['pnote'] + '\n') if s.get('pnote') else ''))
    print(s['dir'] / 'portrait_in.png', (W, H))


def cmd_portraitcut(s, codex_png):
    lay = json.load(open(s['dir'] / 'portrait_lay.json'))
    fig, fx, _ = cut_cell(s, codex_png, lay, keep=0.05)
    hi = fig.resize((round(fig.width * SCALE / lay['scale'] / fx), round(fig.height * SCALE / lay['scale'] / fx)), Image.LANCZOS)
    hi.save(s['dir'] / 'portrait_hi.png')
    print(f"{s['key_name']}: chân dung {hi.width / SCALE:.0f}x{hi.height / SCALE:.0f} px (khuôn {portrait_of(s['base']).size})")


# ---------- dựng ----------

def soften_edge(im):
    """Mép: alpha mờ 0,6 px rồi dốc, màu mép lấy điểm đặc gần nhất (pet_art.clean_edge)."""
    return PA.clean_edge(im)



def recolor_outline(hi, depth=4, k=0.26, vmin=0.10, vmax=0.24):
    """Viền ngoài tô lại thành màu rất tối, rất đậm của mảng nó ôm (như NPC gốc: nâu đỏ quanh da, ô liu quanh vàng, chàm
    quanh chàm), thay viền gần đen / ám nền của Codex (Già Làng nền xanh lá 06/12: viền (2, 9, 1), V 0,04). Chỉ dải sâu
    depth px tấm từ mép; điểm tối (V < 0,45) pha dần về màu đích theo độ tối, nên mép khử răng cưa giữ nguyên."""
    W, H = hi.size
    a = hi.getchannel('A').point(lambda v: 255 if v >= 128 else 0)
    ring = a.filter(ImageFilter.MinFilter(2 * depth * SCALE + 1)).load()
    ap = a.load()
    px = hi.load()
    m = Image.new('L', hi.size, 0)
    mp = m.load()
    prem = Image.new('RGB', hi.size, (0, 0, 0))
    pp = prem.load()
    for y in range(H):
        for x in range(W):
            r, g, b, al = px[x, y]
            if al >= 200 and max(r, g, b) >= 0.45 * 255:
                mp[x, y] = 255
                pp[x, y] = (r, g, b)
    rad = 3 * SCALE
    mb = m.filter(ImageFilter.GaussianBlur(rad)).load()
    pb = prem.filter(ImageFilter.GaussianBlur(rad)).load()
    mb2 = m.filter(ImageFilter.GaussianBlur(rad * 3)).load()
    pb2 = prem.filter(ImageFilter.GaussianBlur(rad * 3)).load()
    for y in range(H):
        for x in range(W):
            if not ap[x, y] or ring[x, y]:
                continue
            r, g, b, al = px[x, y]
            h, sv, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            t = min(1.0, max(0.0, (0.45 - v) / 0.25))
            if t <= 0:
                continue
            w, c = (mb[x, y], pb[x, y]) if mb[x, y] >= 8 else (mb2[x, y], pb2[x, y])
            if w < 2:
                continue
            fr, fg, fb = (min(255, c[i] * 255 / w) for i in range(3))
            fh, fs, fv = colorsys.rgb_to_hsv(fr / 255, fg / 255, fb / 255)
            tr, tg, tb = colorsys.hsv_to_rgb(fh, max(fs, 0.8), min(vmax, max(vmin, fv * k)))
            px[x, y] = (round(r + (tr * 255 - r) * t), round(g + (tg * 255 - g) * t), round(b + (tb * 255 - b) * t), al)
    return hi


def grow_outline(hi, r=2, k=0.6):
    """Viền ngoài dày như NPC gốc (đều ~3 px tấm, Codex vẽ ~2 px, mảnh ở trên-trái): nới hình r px (ở cỡ ×SCALE = 1 px tấm)
    ra ngoài, điểm mới lấy màu điểm viền gần nhất (đã là nét tối có màu của Codex), V × k. Làm ở cỡ lớn rồi mới thu nhỏ nên
    mép trơn, không bậc thang."""
    W, H = hi.size
    a = hi.getchannel('A')
    solid = a.point(lambda v: 255 if v >= 160 else 0)
    grown = solid.filter(ImageFilter.MaxFilter(2 * r + 1)).load()
    sp, px = solid.load(), hi.load()
    src = hi.copy().load()
    offs = sorted(((dx, dy) for dy in range(-r - 1, r + 2) for dx in range(-r - 1, r + 2) if dx * dx + dy * dy <= (r + 1.5) ** 2),
                  key=lambda o: o[0] * o[0] + o[1] * o[1])
    for y in range(H):
        for x in range(W):
            if sp[x, y] or not grown[x, y]:
                continue
            for dx, dy in offs:
                xx, yy = x + dx, y + dy
                if 0 <= xx < W and 0 <= yy < H and sp[xx, yy]:
                    if dx * dx + dy * dy > r * r + 0.5:
                        break
                    q = src[xx, yy]
                    h, s, v = colorsys.rgb_to_hsv(q[0] / 255, q[1] / 255, q[2] / 255)
                    rr, gg, bb = colorsys.hsv_to_rgb(h, s, v * k)
                    px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), 255)
                    break
    return hi

def to_sheet(hi, size):
    """Thu từ ×SCALE về cỡ tấm bằng BOX (Lanczos để lại gợn sáng dọc viền)."""
    return hi.resize(size, Image.BOX)


def tone_for(r, base):
    """Màu về gần khuôn cùng vai: S thân > S khuôn + 0,08 thì nhân về; thân sáng quá (> 0,80 và > khuôn + 0,10) thì nhân vùng
    sáng. Không gamma: gamma nâng cả viền (Già Làng chàm 0,51 -> gamma 0,55: viền V 0,23 -> 0,44, nét nhạt); NPC tối màu
    (chàm, đỏ thẫm, đen) là ý đồ phe, NPC gốc tối nhất thân V 0,33 (110220)."""
    s_mul = round((base['fill_s'] + 0.05) / r['fill_s'], 3) if r['fill_s'] > base['fill_s'] + 0.08 else 1.0
    v_mul = round((base['fill_v'] + 0.06) / r['fill_v'], 3) if r['fill_v'] > base['fill_v'] + 0.10 and r['fill_v'] > 0.80 else 1.0
    return s_mul, 1.0, v_mul


def build(s, out=None):
    out = Path(out) if out else s['dir'] / 'out'
    out.mkdir(parents=True, exist_ok=True)
    bim, bfx = load_npc(s['base'])
    b0, bdx0, bdy0 = frame(bim, bfx, 0)
    b1, bdx1, bdy1 = frame(bim, bfx, 1)
    act = bfx['acts'][0]
    hi = Image.open(s['dir'] / 'stand_hi.png').convert('RGBA')
    if s.get('simplify'):
        print(f"{s['key_name']}: bỏ {LN.simplify(hi, SCALE, s['simplify'] if s['simplify'] is not True else None)} nét vụn")
    if s.get('outline', True):
        recolor_outline(hi)
    hi = grow_outline(hi, s.get('grow', GROW), GROW_K)
    pos = json.load(open(s['dir'] / 'stand_hi.json'))
    pos['x'] -= s.get('grow', GROW)
    lay = json.load(open(s['dir'] / 'stand_lay.json'))
    w0, h0 = round(hi.width / SCALE), round(hi.height / SCALE)
    # thở: nén dọc như khuôn (h1 = h0 − (b0.h − b1.h)), rộng thêm như khuôn, chân giữ
    dh, dw = b0.height - b1.height, b1.width - b0.width
    f0 = to_sheet(hi, (w0, h0))
    f1 = to_sheet(hi, (w0 + dw, h0 - dh))
    frames = [f0, f1]
    base_r = B.measure_img(b0.crop(b0.getbbox()))
    tone = s.get('tone') or (1.0, 1.0, 1.0)   # bản 2: khuôn chỉ cho cỡ, không kéo màu về khuôn (tone_for bỏ)
    for f in frames:
        B.adjust(f, *tone)
        soften_edge(f)
        B.despeck(f, 12, 0.35)
        if B.grain(f) > GRAIN_MAX:
            B.smooth_flat(f)
    # chỗ đặt như NPC gốc: hộp động tác = bề ngang khung (tên căn giữa hộp, A = jn.d + (48 − C)/2 căn giữa chỗ NPC),
    # khung 0 ở (dx, dy) của khuôn, đáy chân lệch đáy hộp đúng như khuôn (dy0 + h0 − act.h), khung 1 (thở) chung đáy chân
    foot_off = bdy0 + b0.height - act['h']
    dx0, dy0 = max(0, bdx0), bdy0
    aw = w0 + dx0
    ah = dy0 + h0 - foot_off
    steps = [[(0, dx0, dy0)], [(1, dx0 + (bdx1 - bdx0), dy0 + dh + (bdy1 + b1.height) - (bdy0 + b0.height))]]
    width = 128 if max(f.width for f in frames) <= 128 else 256 if max(f.width for f in frames) <= 256 else 512
    sheet = Image.new('RGBA', (width, h0 + 1 + h0 - dh), (0, 0, 0, 0))
    sheet.paste(f0, (0, 0))
    sheet.paste(f1, (0, h0 + 1))
    boxes = [(0, 0, f0.width, f0.height), (0, h0 + 1, f1.width, f1.height)]
    fx = dict(sheet=s['n'], w=sheet.width, h=sheet.height, frames=boxes,
              acts=[dict(id=0, w=aw, h=ah, anchor=act['anchor'], loop=act['loop'], extra=act['extra'], steps=steps,
                         ticks=list(act['ticks']))])
    sheet.save(out / f"{s['n']}.png")
    (out / f"{s['n'] + 9}.fx.bytes").write_bytes(B.write_fx(fx))
    json.dump(dict(tone=tone, act=(aw, ah), steps=steps, base_act=(act['w'], act['h'])), open(out / 'build.json', 'w'))
    # chân dung: cỡ khuôn, hình phủ khung như khuôn (đáy cắt thẳng)
    if (s['dir'] / 'portrait_hi.png').exists():
        por = build_portrait(s, tone)
        por.save(out / f"{s['n'] + 1}.png")
    print(f"{s['key_name']}: tấm {sheet.size}, khung {f0.size}/{f1.size}, hộp {aw}x{ah} (khuôn {act['w']}x{act['h']}), tone {tone}")
    return out


def build_portrait(s, tone):
    bp = portrait_of(s['base'])
    hi = Image.open(s['dir'] / 'portrait_hi.png').convert('RGBA')
    if s.get('simplify'):
        LN.simplify(hi, SCALE, s['simplify'] if s['simplify'] is not True else None)
    if s.get('outline', True):
        recolor_outline(hi)
    hi = grow_outline(hi, s.get('grow', GROW), GROW_K)
    bb = bp.getbbox()
    # cùng chiều cao hình với khuôn, đáy cắt thẳng ở đáy ảnh
    k = (bb[3] - bb[1]) / hi.height
    w = round(hi.width * k)
    fig = hi.resize((w, bb[3] - bb[1]), Image.BOX if k < 1 else Image.LANCZOS)
    W = max(bp.width, w)
    W += W % 2
    canvas = Image.new('RGBA', (W, bp.height), (0, 0, 0, 0))
    canvas.alpha_composite(fig, ((W - w) // 2, bb[1]))
    B.adjust(canvas, *tone)
    soften_edge(canvas)
    # đáy: hàng cuối đặc như khuôn (khuôn cắt thẳng)
    px = canvas.load()
    for x in range(W):
        if px[x, bp.height - 2][3] > 200:
            px[x, bp.height - 1] = px[x, bp.height - 2][:3] + (255,)
    return canvas


# ---------- đo ----------

def stats_line(name, img):
    f = img.crop(img.getbbox())
    r = B.measure_img(f)
    g = B.grain(f)
    k = PA.ink_stats(f)
    th = PA.thickness(f)
    t = ' '.join(f"{v[0]:.0f}/{v[1] * 100:.0f}%" for v in th.values())
    return (f"{name:22} {r['size'][0]:3}x{r['size'][1]:<3} thân V {r['fill_v']:.2f} S {r['fill_s']:.2f} tối {r['dark']:.2f} "
            f"màu {r['colours']:4} sạn {g:.2f} | viền V {k['v']:.2f} S {k['s']:.2f} {k['col']} dày {k['px']:.0f} "
            f"(TT {k['tl']:.0f} DP {k['br']:.0f}) | T/P/Tr {t} | {LN.fmt(LN.line_stats(f))}")


def cmd_report(keys):
    for key in keys:
        s = spec(key)
        out = s['dir'] / 'out'
        if not (out / f"{s['n']}.png").exists():
            continue
        bim, bfx = load_npc(s['base'])
        nim = Image.open(out / f"{s['n']}.png").convert('RGBA')
        nfx = M.parse(out / f"{s['n'] + 9}.fx.bytes")
        print(stats_line(f"{s['base']} khuôn", frame(bim, bfx, 0)[0]))
        print(stats_line(f"{s['n']} {key}", frame(nim, nfx, 0)[0]))
        print(stats_line(f"{s['base'] + 1} khuôn cd", portrait_of(s['base'])))
        if (out / f"{s['n'] + 1}.png").exists():
            print(stats_line(f"{s['n'] + 1} {key} cd", Image.open(out / f"{s['n'] + 1}.png").convert('RGBA')))
        print()



def cmd_cands(s, board=None):
    """Mọi bản Codex dáng đứng (run_stand*/stand_out.png): tách nền, thu về cỡ tấm; bảng khuôn + các bản ở ×3 và ×1."""
    im, fx = load_npc(s['base'])
    b0 = frame(im, fx, 0)[0]
    cands = [('khuôn', b0)]
    for run in sorted(s['dir'].glob('run_stand*/stand_out.png')):
        tag = run.parent.name.replace('run_', '')
        hi = cmd_standcut(s, run, out=f'cand_{tag}.png')
        if s.get('outline', True):
            recolor_outline(hi)
        hi = grow_outline(hi, s.get('grow', GROW), GROW_K)
        f = to_sheet(hi, (round(hi.width / SCALE), round(hi.height / SCALE)))
        soften_edge(f)
        cands.append((tag, f))
        print(stats_line(tag, f))
    print(stats_line('khuôn', b0))
    k = 3
    W = sum(c.width * k + c.width + 30 for _, c in cands)
    H = max(c.height for _, c in cands) * k + 20
    out = Image.new('RGBA', (W, H), (150, 170, 150, 255))
    x = 0
    for tag, c in cands:
        out.alpha_composite(c.resize((c.width * k, c.height * k), Image.NEAREST), (x, H - c.height * k))
        x += c.width * k + 4
        out.alpha_composite(c, (x, H - c.height))
        x += c.width + 26
    (s['dir'] / 'check').mkdir(exist_ok=True)
    out.save(board or s['dir'] / 'check' / 'cands.png')

if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'roundtrip':
        roundtrip()
    elif cmd == 'report':
        cmd_report(sys.argv[2:] or list(SPECS))
    else:
        s = spec(sys.argv[2])
        if cmd == 'stand':
            cmd_stand(s)
        elif cmd == 'standcut':
            cmd_standcut(s, sys.argv[3])
        elif cmd == 'portrait':
            cmd_portrait(s)
        elif cmd == 'portraitcut':
            cmd_portraitcut(s, sys.argv[3])
        elif cmd == 'rebuild':
            # từ ảnh Codex đã chọn (codex_stand.png, codex_portrait.png): dựng lại y hệt out/
            cmd_standcut(s, s['dir'] / 'codex_stand.png')
            cmd_portrait(s)
            cmd_portraitcut(s, s['dir'] / 'codex_portrait.png')
            build(s, sys.argv[3] if len(sys.argv) > 3 else None)
        elif cmd == 'cands':
            cmd_cands(s)
        elif cmd == 'build':
            build(s, sys.argv[3] if len(sys.argv) > 3 else None)
        else:
            raise SystemExit(__doc__)
