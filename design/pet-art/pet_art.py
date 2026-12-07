"""Vẽ thú cưng mới theo thú khuôn của game (docs/remake/pet-art.md, docs/remake/wing-pet-art.md). Khai báo ở pets.py.

  python3 pet_art.py roundtrip                 ghi lại 3 tệp .pet gốc, so từng byte
  python3 pet_art.py stand <khoá>              ai/<khoá>/stand_in.png + stand_lay.json + stand_prompt.txt (khung 0 khuôn ×3)
     -> codex: stand_in.png -> stand_out.png
  python3 pet_art.py standcut <khoá>           stand.png + tone.json + số đo
  python3 pet_art.py grids <khoá>              grid<i>_in.png/.json + grid<i>_prompt.txt (ô 0 = stand.png)
     -> codex: grid<i>_in.png -> codex_grid<i>.png
  python3 pet_art.py build <khoá> [mã] [thư mục]   pet_<mã>.png + pet_<mã>.pet.bytes (mặc định ai/<khoá>/out) + số đo
  python3 pet_art.py check <khoá> [thư mục]    GIF từng trạng thái (cạnh khuôn, nhịp hold), bảng khung, dáng đứng ×3
  python3 contact.py                           ai/contact_pets.png: nhân vật + khuôn + thú mới cùng tỉ lệ
  ./mirror_check.sh ai/mirror                  chụp trong bản sao Unity (đè tạm lên 9300/9301 rồi trả lại, cmp)

Ảnh tấm ×2 (như gốc, k = 2); toạ độ trong .pet là đơn vị ×1, nên mọi khung đặt ở toạ độ chẵn, neo chẵn. Mỗi ô lưới là một
khung vẽ cùng cỡ cho mọi khung của thú, neo ở cùng một điểm, nên Codex giữ chỗ và cỡ như khuôn.
Hậu kỳ một ô: bỏ magenta (postfix.key), lấp lỗ, thu về cỡ thật, khử viền, làm mịn vùng sạn, chỉnh màu theo dáng đứng, viền
đậm theo hướng sáng (mob_build.outline_lit) tối hơn quái như thú gốc. Không có bóng. Khung khoá: lấy khung khoá đã vẽ, chỉ dán
phần mà khuôn đổi giữa hai khung (mặt nạ khác biệt của khuôn, nới 6 px, mép mềm) từ ô Codex của khung đó; lock_zone thì lấy
mọi chỗ ô Codex khác trong một ô cho trước (đuôi rồng). Hiệu ứng chung (chữ zZ, bong bóng mũi) lấy đúng nét của khuôn."""
import colorsys
import copy
import json
import math
import statistics as st
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PW = ROOT / 'games' / 'Assets' / 'GameAssets' / 'pets-wings'
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(ROOT / 'design' / 'mob-art'))
sys.path.insert(0, str(ROOT / 'design' / 'map-art'))
import mob_build as B  # noqa: E402
import postfix as P  # noqa: E402
from pets import SPECS  # noqa: E402

PAD = 24            # lề quanh khung chung trong ô (tấm ×2)
SCALE = 3           # phóng lưới trước khi đưa Codex (khung thú nhỏ: 70–170 px)
GREY = (205, 205, 205, 255)
# Khoảng đích: số đo của 3 thú gốc trên mọi khung (wing-pet-art.md mục 4), nới chút
PET_RANGES = dict(edge_v=(0.08, 0.32), edge_s=(0.60, 1.00), fill_v=(0.42, 0.75), fill_s=(0.27, 0.72),
                  dark=(0.0, 0.25), colours=(180, 900))      # viền V sàn 0,08: Dơi 9301 0,08–0,09; người dùng 05/12 muốn viền đậm như thú gốc
LINE_K, LINE_VMIN = 0.42, 0.10
GRAIN_MAX = 7.7     # sạn thú gốc: Chồn 0,5–5,7 (trung vị 2,2), Slime 0,3–4,8, Dơi 4,4–11,7 (trung vị 7,7): Dơi vẽ nhiều nét lông      # viền thú tối hơn quái (V 0,11–0,29 so 0,40)


# ---------- đọc / ghi .pet ----------

def load(n):
    d = json.loads((PW / f'pet_{n}.pet.bytes').read_text())
    im = Image.open(PW / f'pet_{n}.png').convert('RGBA')
    return d, im, im.width / d['size'][0]


def write_pet(d):
    return json.dumps(d, separators=(',', ':'), ensure_ascii=False).encode()


def roundtrip():
    for n in (9300, 9301, 9302):
        b = (PW / f'pet_{n}.pet.bytes').read_bytes()
        same = write_pet(json.loads(b)) == b
        print(n, 'khớp từng byte' if same else 'KHÁC', len(b))
        assert same


# ---------- khung chung ----------

def extents(d, idx, k=2):
    """(trái, phải, trên, dưới) quanh neo, tấm ×2, đủ cho mọi khung idx."""
    fs = [d['frames'][i] for i in idx]
    return (max(round(f['ax'] * k) for f in fs), max(round((f['w'] - f['ax']) * k) for f in fs),
            max(round(f['ay'] * k) for f in fs), max(round((f['h'] - f['ay']) * k) for f in fs))


def canvas_size(ext):
    return ext[0] + ext[1] + 2 * PAD, ext[2] + ext[3] + 2 * PAD


def anchor_of(ext):
    return PAD + ext[0], PAD + ext[2]


def frame_anchor(d, i, ext, k=2, hang=()):
    """Neo của khung i trong khung chung: mọi khung chung một neo, trừ khung treo (thang: neo ở trên, hình thò xuống dưới) đặt
    đỉnh hình ở mép trên khung chung, để khung chung không phải cao gấp đôi vì một khung."""
    ax, ay = anchor_of(ext)
    if i in hang:
        return ax, PAD + round(d['frames'][i]['ay'] * k)
    return ax, ay


def base_canvas(d, im, k, i, ext, hang=()):
    f = d['frames'][i]
    c = Image.new('RGBA', canvas_size(ext), (0, 0, 0, 0))
    fr = im.crop((round(f['x'] * k), round(f['y'] * k), round((f['x'] + f['w']) * k), round((f['y'] + f['h']) * k)))
    ax, ay = frame_anchor(d, i, ext, k, hang)
    c.alpha_composite(fr, (ax - round(f['ax'] * k), ay - round(f['ay'] * k)))
    return c


def state_def(s, d, name):
    """Trạng thái của thú mới theo mã khung khuôn: lấy của khuôn, hoặc s['new_states'] (trạng thái mới, khung mượn chỗ
    khung cảm xúc của khuôn đã bỏ, ví dụ Kim Thiềm thè lưỡi ở chỗ khung 19–21 của Slime)."""
    return copy.deepcopy(s.get('new_states', {}).get(name) or d['states'][name])


def used_frames(s, d):
    return sorted({i for name in s['states'] for i in state_def(s, d, name)['frames']})


def spec(key):
    s = dict(SPECS[key])
    s['key'] = key
    s.setdefault('ink', None)     # None: giữ nét Codex vẽ, chỉ làm sạch mép; (mỏng, dày): tô thêm viền outline_lit
    s.setdefault('s_max', 0.66)   # trần S thân của dáng đứng (kéo về thú khuôn)
    CUT_GRAIN[0] = s.get('grain_max', B.GRAIN_MAX)
    CUT_SHARP[0] = s.get('sharp')
    INK_INNER[0] = s.get('ink_inner', True)
    INK_HUE[0] = s.get('ink_hue')
    TONE_HSV[0] = s.get('tone_hsv')
    PRE_MEDIAN[0] = s.get('pre_median')
    RESAMPLE[0] = s.get('resample')
    INK_OFF[0] = s.get('ink_off', False)
    globals()['INK_V'] = s.get('ink_v', (0.09, 0.09))
    globals()['INK_PX'] = s.get('ink_px', (3, 4))
    s['dir'] = HERE / 'ai' / key
    s['dir'].mkdir(parents=True, exist_ok=True)
    return s


def common(s):
    d, im, k = load(s['base'])
    hang = s.get('hang', [])
    ext = extents(d, [i for i in used_frames(s, d) if i not in hang], k)
    if s.get('ext_fix'):                             # giữ khung chung cũ khi thêm khung mới (lưới cũ không đổi chỗ, cỡ)
        ext = tuple(s['ext_fix'])
    for i in hang:                                   # khung treo phải lọt khung chung khi đặt sát mép trên: nới phần dưới
        need = round(d['frames'][i]['h'] * k) - ext[2] - PAD // 2
        ext = (ext[0], ext[1], ext[2], max(ext[3], need))
    return d, im, k, ext


# ---------- lưới ----------

def grid(cells, cols, scale=SCALE):
    return B.grid(cells, cols, scale=scale, padded=True, pad=PAD)


def best_cols(cells):
    return min(range(1, 6), key=lambda c: abs(grid(cells, c, 1)[0].width / grid(cells, c, 1)[0].height - 1.5))


def prompt_stand(s):
    return (HERE / 'prompts' / f"stand{s.get('style', '')}.txt").read_text().format(desc=s['desc'], eye=s['eye'], line=s['line'], pose=s['pose'],
                                                              ref_detail=s['ref_detail'], detail_lines=s['detail_lines'])


def prompt_grid(s, frames):
    cellno = {0: 1}
    for j, f in enumerate(frames):
        cellno[f] = j + 2
    lines = ['1. The finished pet (keep exactly).']
    for j, f in enumerate(frames):
        t = s['text'][f]
        for src, dst in cellno.items():
            t = t.replace('{cell:%d}' % src, f'cell {dst}')
        lines.append(f'{j + 2}. {t[0].upper() + t[1:]}.')
    head = (HERE / 'prompts' / f"grid{s.get('style', '')}.txt").read_text().format(name=s['prompt_name'], desc=s['desc'])
    return head + '\n\nTHE CELLS, left to right, top to bottom:\n' + '\n'.join(lines) + '\nAny cell after these: plain magenta, empty.\n'


def cmd_stand(s):
    d, im, k, ext = common(s)
    g, lay = grid([base_canvas(d, im, k, 0, ext)], 1)
    g.save(s['dir'] / 'stand_in.png')
    json.dump(lay, open(s['dir'] / 'stand_lay.json', 'w'))
    (s['dir'] / 'stand_prompt.txt').write_text(prompt_stand(s))


def placeholder(s, d, im, k, f, ext, stand):
    """Hình giữ chỗ của khung f trong lưới: khung khuôn; khung trạng thái mới (self_ph) dùng chính dáng đứng mới; khung
    feet_down (nhảy có lift) hạ đáy hình khuôn xuống đất vì độ cao do client nâng."""
    if f in s.get('self_ph', ()):
        return stand.copy()
    c = base_canvas(d, im, k, f, ext, s.get('hang', ()))
    if f in s.get('feet_down', ()):
        c = shift(c, 0, bottom(base_canvas(d, im, k, 0, ext)) - bottom(c))
    return c


def fx_paste(final, bases, f):
    """Hiệu ứng của khuôn (bóng mũi, chữ zZ) lọc theo màu trong ô f['box'] của khung khuôn, dán lên khung f['onto'] của
    thú mới, dời ngang theo mép phải hình trong các hàng của ô (giữ khoảng cách mặt–hiệu ứng như khuôn)."""
    x0, y0, x1, y1 = f['box']
    tgt = final[f['onto']]

    def right(img):
        a = img.getchannel('A').load()
        xs = [x for x in range(x0) for y in range(y0, y1) if a[x, y] > 128]
        return max(xs) if xs else x0
    for fr in f['frames']:
        b = bases[fr]
        fxim = Image.new('RGBA', b.size, (0, 0, 0, 0))
        letters = Image.new('RGBA', b.size, (0, 0, 0, 0))
        src, dst, lp = b.load(), fxim.load(), letters.load()
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                r, g, bb, a = src[x, y]
                if not a:
                    continue
                h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, bb / 255)
                if (0.68 < h < 0.86 and sa > 0.3) or (0.45 < h < 0.62 and sa < 0.45 and v > 0.6) or (sa < 0.12 and v > 0.8):
                    dst[x, y] = (r, g, bb, a)
                    if 0.68 < h < 0.86 and sa > 0.3:
                        lp[x, y] = (r, g, bb, a)
        dx = right(tgt) - right(body_only(b, fxim))
        out = tgt.copy()
        # bubble=False: chỉ dán chữ zZ, bỏ bóng mũi (Kim Thiềm 06/12, người dùng bỏ bong bóng ngủ)
        out.alpha_composite(shift(fxim if f.get('bubble', True) else letters, dx, 0))
        final[fr] = out
    print(f'khung {f["frames"]}: hiệu ứng của khuôn dán lên khung {f["onto"]}')


def body_only(b, fxim):
    """Khung khuôn trừ phần hiệu ứng."""
    m = fxim.getchannel('A').point(lambda v: 255 if v else 0)
    return Image.composite(Image.new('RGBA', b.size, (0, 0, 0, 0)), b, m)


def cmd_standcmp(s, files):
    """So các bản Codex của dáng đứng: khung 0 khuôn | từng bản (đã cắt, chỉnh màu như standcut), ×3, kèm số đo."""
    d, im, k, ext = common(s)
    lay = json.load(open(s['dir'] / 'stand_lay.json'))
    imgs = [('khuôn', base_canvas(d, im, k, 0, ext))]
    for f in files:
        st0 = cut(f, lay, line=s['ink'], dehole=s.get('dehole'))[0]
        tone = adjust_for(B.measure_img(figure(st0)), s['s_max'], s.get('s_min'))
        imgs.append((Path(f).parent.name, cut(f, lay, tone, s['ink'], s.get('dehole'))[0] if tone[:3] != (1.0, 1.0, 1.0) else st0))
    report(imgs)
    W, H = imgs[0][1].size
    out = Image.new('RGBA', (len(imgs) * W * 3, H * 3 + 20), GREY)
    for j, (name, img) in enumerate(imgs):
        out.alpha_composite(on(GREY, img).resize((W * 3, H * 3), Image.NEAREST), (j * W * 3, 20))
        ImageDraw.Draw(out).text((j * W * 3 + 4, 4), name, fill=(0, 0, 0, 255))
    out.save(s['dir'] / 'standcmp.png')
    print('đã ghi', s['dir'] / 'standcmp.png')


def refit(fix_png, ref_png, out_png):
    """Lượt sửa Codex hay đổi khung ảnh (1436×1096 so với 1343×1171): đặt lại hình vào khung của ảnh vào, cùng chiều cao
    hình, cùng tâm đáy, nền magenta. Không kéo méo."""
    fx, ref = Image.open(fix_png).convert('RGBA'), Image.open(ref_png).convert('RGBA')
    bg = Image.new('RGBA', fx.size, (255, 0, 255, 255))      # Codex đôi khi trả PNG nền trong suốt
    bg.alpha_composite(fx)
    fx = bg
    bb_f, bb_r = P.key(fx.copy()).getbbox(), P.key(ref.copy()).getbbox()
    k = (bb_r[3] - bb_r[1]) / (bb_f[3] - bb_f[1])
    fig = fx.crop(bb_f)
    fig = fig.resize((round(fig.width * k), round(fig.height * k)), Image.LANCZOS)
    out = Image.new('RGBA', ref.size, (255, 0, 255, 255))
    cx = (bb_r[0] + bb_r[2]) // 2
    out.paste(fig, (cx - fig.width // 2, bb_r[3] - fig.height))
    out.convert('RGB').save(out_png)
    print(f'{fix_png}: cỡ hình × {k:.3f}')


def cmd_gridcmp(s, gi):
    """Hai lần Codex của lưới gi: hàng khuôn, rồi mỗi lần một hàng (đã cắt như build, chưa khoá), ×2. Ra gridcmp<gi>.png."""
    d, im, k, ext = common(s)
    lay = json.load(open(s['dir'] / f'grid{gi}_lay.json'))
    base_tone = tuple(json.load(open(s['dir'] / 'tone.json')))
    stand = Image.open(s['dir'] / 'stand.png').convert('RGBA')
    rows = [[stand] + [placeholder(s, d, im, k, f, ext, stand) for f in lay['frames'][1:]]]
    for run in sorted(s['dir'].glob(f'run_grid{gi}_*/out.png')):
        raw = cut(run, dict(lay, cells=lay['cells'][:1]), base_tone, s['ink'], s.get('dehole'))[0]
        rows.append(cut(run, lay, tone_to(stand, raw, base_tone), s['ink'], s.get('dehole')))
    W, H = rows[0][0].size
    out = Image.new('RGBA', (len(rows[0]) * W * 2, len(rows) * H * 2), GREY)
    for r, row in enumerate(rows):
        for c, img in enumerate(row):
            out.alpha_composite(on(GREY, img).resize((W * 2, H * 2), Image.NEAREST), (c * W * 2, r * H * 2))
            ImageDraw.Draw(out).text((c * W * 2 + 3, r * H * 2 + 3), str(lay['frames'][c]), fill=(0, 0, 0, 255))
    out.save(s['dir'] / f'gridcmp{gi}.png')
    print('đã ghi', s['dir'] / f'gridcmp{gi}.png', out.size)


def cmd_fix(s):
    """Lượt thêm nét trên một dáng đứng Codex (prompts/fix.txt): nét trong mảnh thon, đổ bóng 3 tông, bóng trắng, viền mỏng
    trên-trái. Bản 2 dùng lượt này để làm đơn giản, người dùng chê "ít nét quá" (05/12)."""
    (s['dir'] / 'fix_prompt.txt').write_text((HERE / 'prompts' / f"fix{s.get('style', '')}.txt").read_text().format(
        eye=s['eye'], line=s['line'], detail_lines=s['detail_lines']))


def cmd_grids(s):
    d, im, k, ext = common(s)
    stand = Image.open(s['dir'] / 'stand.png')
    assert stand.size == canvas_size(ext), 'stand.png khác cỡ khung chung: chạy lại standcut'
    for gi, frames in enumerate(s['grids']):
        cells = [stand] + [placeholder(s, d, im, k, f, ext, stand) for f in frames]
        g, lay = grid(cells, best_cols(cells))
        lay['frames'] = [0] + frames
        g.save(s['dir'] / f'grid{gi}_in.png')
        json.dump(lay, open(s['dir'] / f'grid{gi}_lay.json', 'w'))
        (s['dir'] / f'grid{gi}_prompt.txt').write_text(prompt_grid(s, frames))
        print(f'grid{gi}: {g.size}, {len(cells)} ô')


# ---------- hậu kỳ ----------

CUT_SHARP = [None]  # (bán kính, %, ngưỡng) UnsharpMask sau khi thu nhỏ, đặt theo spec (sharp)
CUT_GRAIN = [4.7]   # trần sạn khi cắt, đặt theo spec (bản 3 nhiều nét: rồng vảy, cóc mụn lên 7–9, khuôn Chồn ≤ 5,7, Slime ≤ 4,8)

def cut(codex_png, lay, tone=(1.0, 1.0), line=None, dehole=None):
    """Mỗi ô -> ảnh cỡ khung chung (neo ở anchor_of). Như mob_build.cut, bỏ phần bóng, viền tối hơn."""
    out = Image.open(codex_png).convert('RGBA')
    W, H = lay['size']
    fx, fy = out.width / W, out.height / H
    if abs(fx / fy - 1) > 0.03:
        raise ValueError(f'{codex_png}: Codex đổi tỉ lệ khung ({out.width}x{out.height} so với {W}x{H})')
    res = []
    for c in lay['cells']:
        x, y, cw, ch = c['cell']
        part = out.crop((round(x * fx), round(y * fy), round((x + cw) * fx), round((y + ch) * fy)))
        part = P.key(part, edges_only=not line)
        B.fill_holes(part, int(6 * fx * fy), int(40 * fx * fy))
        B.calm_greens(part)
        if PRE_MEDIAN[0]:
            # Kim Thiềm bản 4: gợn li ti của Codex (nhiễu 5,8, Slime 4,3) -> trung vị ~1,5 px khung trước khi thu nhỏ
            size = max(3, int(PRE_MEDIAN[0] * fx) | 1)
            al = part.getchannel('A')
            part = part.filter(ImageFilter.MedianFilter(size))
            part.putalpha(al)
        # BOX: thu nhỏ ~5 lần bằng Lanczos để lại vệt sáng (gợn) dọc mặt trong viền tối, nhìn như chấm trắng lấm tấm
        rs = {'bicubic': Image.BICUBIC, 'lanczos': Image.LANCZOS, 'hamming': Image.HAMMING}.get(RESAMPLE[0])
        part = part.resize((cw, ch), rs or (Image.LANCZOS if line else Image.BOX))
        if CUT_SHARP[0] and not line:          # nét trong nhỏ (cóc 75 px: mụn, xu) bị BOX làm nhoè: làm nét nhẹ phần màu
            al = part.getchannel('A')
            part = part.filter(ImageFilter.UnsharpMask(*CUT_SHARP[0]))
            part.putalpha(al)
        if line:
            P.defringe(part)
        else:
            edge_colour(part)
        if dehole:
            # lỗ vuông đồng xu Kim Thiềm: nền magenta lẫn nâu thành tím trong lỗ -> màu lỗ tối
            px = part.load()
            for yy in range(part.height):
                for xx in range(part.width):
                    r, g, b, a = px[xx, yy]
                    if a and abs(r - b) < 45 and min(r, b) - g > 30 and min(r, b) > 120:     # mắt tím sẫm thì giữ
                        px[xx, yy] = dehole + (a,)
        B.fill_holes(part, 6, 40)
        for _ in range(3):                      # trần sạn theo thú khuôn (spec grain_max), làm mịn mảng phẳng, nét giữ
            if B.grain(part) <= CUT_GRAIN[0]:
                break
            B.smooth_flat(part)
        if TONE_HSV[0]:
            tone_hsv(part, *TONE_HSV[0])
        else:
            B.adjust(part, *tone)
        if line:
            B.outline_lit(part, *line, k=LINE_K, vmin=LINE_VMIN)
        else:
            if not INK_OFF[0]:
                ink(part)
            clean_edge(part)
        B.despeck(part, 40, 0.5)
        res.append(part)
    return res


INK_THR = 0.30      # điểm tô viền / nét trong: V < 0,30 (nét Codex 0,15–0,28; bóng sâu xanh 0,31 là màu thân, không phải nét)
INK_V = (0.09, 0.09)  # V mới = 0,09 + 0,09 × V/ref (chỉnh màu từng khung còn nhân V ~0,95): viền ngoài 0,09–0,15 như thú gốc (9300 0,14, 9301 0,09)


INK_HUE = [None]    # H cố định của nét (Kim Thiềm bản 4: 0,07 nâu hổ phách; H trung bình của thân vàng ra nâu ô liu)
RESAMPLE = [None]   # bộ lọc thu nhỏ thay BOX (Kim Thiềm 06/12 bản nét đơn giản: 'bicubic', nét hơn BOX, không mờ)
INK_OFF = [False]   # True: không tô viền khi cắt; viền vẽ lại ở cỡ cuối bằng reink.py (Kim Thiềm 06/12, viền 1–2 px)
PRE_MEDIAN = [None]  # cỡ trung vị trước BOX, tính bằng điểm khung (Kim Thiềm bản 4: 1,55)
TONE_HSV = [None]   # (nhân V, nhân S, gamma V) đều cả hình thay B.adjust (Kim Thiềm bản 4: B.adjust làm vàng thành kaki loang)
INK_INNER = [True]  # False (Kim Thiềm bản 4): chỉ tô viền ngoài, nét trong để nguyên như Codex vẽ (Slime gần như không có nét trong)
INK_PX = (3, 4)     # viền ngoài (px tấm ×2): tối thiểu trên-trái (tô vào trong), dưới-phải = Codex + 1 (thú gốc 2–4, người dùng "đậm hơn")


def outer_runs(im, vmax=0.62, rise=0.10, cap=5):
    """Viền ngoài Codex vẽ (có màu, V 0,15–0,58): quét 4 hướng từ nền vào, lấy dải liền từ điểm đặc đầu tiên khi V còn
    ≤ V đầu dải + rise và < vmax, tối đa cap điểm. Trả {(x, y): bề dày dải} và tập hướng của mỗi điểm mép."""
    px = im.load()
    W, H = im.size
    runs = {}
    edges = {}
    V = lambda x, y: max(px[x, y][:3]) / 255
    for d, seqs in (('l', [[(x, y) for x in range(W)] for y in range(H)]),
                    ('r', [[(x, y) for x in range(W - 1, -1, -1)] for y in range(H)]),
                    ('t', [[(x, y) for y in range(H)] for x in range(W)]),
                    ('b', [[(x, y) for y in range(H - 1, -1, -1)] for x in range(W)])):
        for seq in seqs:
            k = 0
            while k < len(seq):
                while k < len(seq) and px[seq[k]][3] < 200:
                    k += 1
                if k >= len(seq):
                    break
                v0 = V(*seq[k])
                run = []
                if v0 < vmax:
                    while k < len(seq) and px[seq[k]][3] >= 200 and len(run) < cap and V(*seq[k]) <= min(vmax, v0 + rise):
                        run.append(seq[k])
                        k += 1
                else:                       # Codex không vẽ viền ở mép sáng (viền đứt): lấy 2 điểm ngoài cùng làm viền
                    while k < len(seq) and px[seq[k]][3] >= 200 and len(run) < 2:
                        run.append(seq[k])
                        k += 1
                for q in run:
                    runs[q] = max(runs.get(q, 0), len(run))
                if run:
                    edges.setdefault(run[0], set()).add((d, len(run)))
                while k < len(seq) and px[seq[k]][3] >= 200:   # qua phần đặc tới nền kế tiếp
                    k += 1
    return runs, edges


def ink(im, thr=INK_THR, grow=True):
    """Viền + nét trong thành màu tối đậm của màu thân quanh nó (người dùng 05/12: "nét có màu… pet cũ các nét vẽ nó
    đậm hơn"; thú gốc viền V 0,09–0,15, S 1,0: nâu đỏ sẫm, mận sẫm, xanh két sẫm, không xám, không đen).
    - Điểm nét = viền ngoài (outer_runs) và nét trong mảnh V < thr (mảng tối dày như con ngươi giữ nguyên: MinFilter 5
      còn lại = mảng dày).
    - Màu = H trung bình (theo S) của điểm không phải nét gần nhất (bán kính 2, rồi 4, rồi 8), S 1, V theo INK_V.
      Quanh toàn điểm trắng/xám (lòng trắng mắt, bóng) thì giữ nguyên.
    - grow: viền ngoài nới ra ngoài tới INK_PX (mỏng trên-trái, đậm dưới-phải, như nét tay)."""
    W, H = im.size
    px = im.load()
    runs, edges = outer_runs(im)
    hsv = {}
    line = Image.new('L', im.size, 0)
    lp = line.load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            if a:
                h, sat, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                hsv[x, y] = (h, sat, v)
                if v < thr and INK_INNER[0]:
                    lp[x, y] = 255
    thick = line.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.MaxFilter(5))
    tp = thick.load()
    for q in runs:
        lp[q] = 255
    cimg, simg, wimg, satimg = (Image.new('L', im.size, 0) for _ in range(4))
    cp, sp, wp, ap = cimg.load(), simg.load(), wimg.load(), satimg.load()
    for (x, y), (h, sat, v) in hsv.items():
        if lp[x, y] or px[x, y][3] < 200:
            continue
        wp[x, y] = 255
        cp[x, y] = round((math.cos(2 * math.pi * h) * sat + 1) / 2 * 255)
        sp[x, y] = round((math.sin(2 * math.pi * h) * sat + 1) / 2 * 255)
        ap[x, y] = round(sat * 255)
    fields = []
    for rad in (2, 4, 8):
        f = ImageFilter.BoxBlur(rad)
        fields.append(tuple(i.filter(f).load() for i in (cimg, simg, wimg, satimg)))
    lo, span = INK_V
    vmax = max((hsv[q][2] for q in runs), default=thr)
    for (x, y), (h, sat, v) in hsv.items():
        if not lp[x, y] or (tp[x, y] and (x, y) not in runs):
            continue
        for C, S_, Wt, A in fields:
            wt = Wt[x, y]
            if wt >= 2:
                break
        else:
            continue
        c = (2 * C[x, y] - wt) / wt                  # trung bình cos H·S trên điểm thân
        sn = (2 * S_[x, y] - wt) / wt
        mean_s = A[x, y] / wt
        if mean_s < 0.22 or math.hypot(c, sn) < 0.08:
            continue                                  # quanh toàn trắng/xám: mắt, bóng
        hue = (math.atan2(sn, c) / (2 * math.pi)) % 1.0
        if INK_HUE[0] is not None:
            hue = INK_HUE[0]
        ref = thr if (x, y) not in runs else max(vmax, thr)
        nv = lo + span * min(v / ref, 1.0)
        rr, gg, bb = colorsys.hsv_to_rgb(hue, 1.0, nv)
        px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), px[x, y][3])
    if grow:
        # viền mảnh 1 px: tô thêm điểm kế bên trong (không nới hình); rồi nới 1 px phía dưới-phải bằng dịch hình (mép trơn
        # như hình, không bậc thang): trên-trái giữ nét Codex, dưới-phải đậm hơn 1 px
        step = {'l': (1, 0), 'r': (-1, 0), 't': (0, 1), 'b': (0, -1)}
        for (x, y), ds in edges.items():
            for d, n in ds:
                dx, dy = step[d]
                for k in range(n, INK_PX[0] - 1):
                    xx, yy = x + dx * k, y + dy * k
                    if 0 <= xx < W and 0 <= yy < H and px[xx, yy][3] >= 200 and not tp[xx, yy]:
                        px[xx, yy] = px[x, y][:3] + (px[xx, yy][3],)
        add = {}
        for y in range(H):
            for x in range(W):
                if px[x, y][3] >= 200:
                    continue
                for dx, dy in ((-1, -1), (-1, 0), (0, -1)):
                    xx, yy = x + dx, y + dy
                    thick_here = any(d in 'rb' and n >= INK_PX[1] for d, n in edges.get((xx, yy), ()))
                    if 0 <= xx < W and 0 <= yy < H and px[xx, yy][3] >= 200 and lp[xx, yy] and not thick_here:
                        add[x, y] = px[xx, yy][:3] + (max(px[x, y][3], px[xx, yy][3]),)
                        break
        for q, c in add.items():
            px[q] = c
    return im


def tone_hsv(im, vm, sm, gamma=1.0, hlo=0.0, hhi=1.0):
    """Màu cả hình đều tay: V -> V^gamma × vm, S × sm (bóng trắng S < 0,15 V > 0,9 giữ). Không có ngưỡng nên không loang.
    hlo–hhi: chỉ chỉnh điểm có H trong khoảng (Kim Thiềm: vàng 0,04–0,20; mắt tím, má hồng, dây đỏ giữ)."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, sat, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if (sat < 0.15 and v > 0.9) or not hlo <= h <= hhi:
                continue
            rr, gg, bb = colorsys.hsv_to_rgb(h, min(1.0, sat * sm), (v ** gamma) * vm)
            px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    return im


def lift_shadows(im, k, lo=0.19, knee=0.32):
    """Bóng sâu bên trong (lo ≤ V < knee) kéo về knee theo k; nét mực (V < lo) và viền giữ nguyên."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a < 230:
                continue
            h, sat, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if lo <= v < knee:
                rr, gg, bb = colorsys.hsv_to_rgb(h, sat, v + (knee - v) * k)
                px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    return im


def clean_edge(im):
    """Mép không tô viền thêm (nét Codex vẽ là nét viền): alpha mờ 0,6 px rồi nắn lại dốc (mép trơn, không răng cưa, không
    nhoè), điểm bán trong suốt lấy màu điểm đặc gần nhất (không chấm tối, không viền hồng)."""
    a = im.getchannel('A').filter(ImageFilter.GaussianBlur(0.6))
    a = a.point(lambda v: 0 if v < 40 else 255 if v > 215 else round((v - 40) * 255 / 175))
    im.putalpha(a)
    edge_colour(im)
    return im


def edge_colour(im, r=3):
    """Điểm bán trong suốt ở mép lấy màu điểm đặc GẦN NHẤT (là nét viền), không lấy trung bình vùng quanh như
    postfix.defringe: trung bình r = 3 lẫn màu thân vào viền 2 px, ra chấm sáng lấm tấm dọc viền; viền đỏ sẫm của chim
    còn bị coi là viền hồng magenta."""
    W, H = im.size
    src, px = im.copy().load(), im.load()
    ring = sorted(((dx, dy) for dx in range(-r, r + 1) for dy in range(-r, r + 1) if dx or dy), key=lambda p: p[0] ** 2 + p[1] ** 2)
    for y in range(H):
        for x in range(W):
            c = src[x, y]
            if 0 < c[3] < 255:
                for dx, dy in ring:
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < W and 0 <= yy < H and src[xx, yy][3] == 255:
                        q = src[xx, yy]
                        px[x, y] = (q[0], q[1], q[2], c[3])
                        break
    return im


def adjust_for(r, s_max=0.66, s_min=None):
    """Màu dáng đứng về khoảng thú gốc (thân V 0,46–0,60, S 0,40–0,69, wing-pet-art.md mục 4): S thân > 0,72 -> 0,66;
    V thân > 0,78 -> nhân vùng sáng về 0,72; V < 0,46 -> gamma về 0,50. Lần đầu (đích S 0,60, V 0,66) làm vàng của rồng thành
    vàng rêu, đỏ của chim thành đỏ gạch: thú gốc tươi hơn quái (Chồn S 0,67, Slime 0,69)."""
    s_mul = round(s_max / r['fill_s'], 3) if r['fill_s'] > s_max + 0.03 else 1.0
    if s_min and r['fill_s'] < s_min - 0.03:       # nhạt hơn khuôn nhiều (rồng 0,34 cạnh Chồn 0,67): nâng về s_min
        s_mul = round(s_min / r['fill_s'], 3)
    v_gamma = round(math.log(0.50) / math.log(r['fill_v']), 3) if r['fill_v'] < 0.46 else 1.0
    v_mul = round(0.72 / r['fill_v'], 3) if r['fill_v'] > 0.78 else 1.0
    return (s_mul, v_gamma, v_mul, 1) if s_mul != 1.0 else (s_mul, v_gamma, v_mul)


def figure(img):
    return img.crop(img.getbbox())


def cmd_standcut(s):
    lay = json.load(open(s['dir'] / 'stand_lay.json'))
    st0 = cut(s['dir'] / 'stand_out.png', lay, line=s['ink'], dehole=s.get('dehole'))[0]
    tone = tuple(s['tone']) if s.get('tone') else adjust_for(B.measure_img(figure(st0)), s['s_max'], s.get('s_min'))
    stand = cut(s['dir'] / 'stand_out.png', lay, tone, s['ink'], s.get('dehole'))[0] if tone[:3] != (1.0, 1.0, 1.0) else st0
    json.dump(tone, open(s['dir'] / 'tone.json', 'w'))
    stand.save(s['dir'] / 'stand.png')
    print('tone', tone)
    report([('đứng', stand)])


def tone_to(ref, img, base_tone):
    """Hệ số màu cho một lưới: ô 0 Codex vẽ lại (đã chỉnh bằng tone của dáng đứng) kéo về stand.png."""
    r0, r1 = B.measure_img(figure(ref)), B.measure_img(figure(img))
    sm = round(base_tone[0] * r0['fill_s'] / r1['fill_s'], 3)
    vm = round((base_tone[2] if len(base_tone) > 2 else 1.0) * r0['fill_v'] / r1['fill_v'], 3)
    return (sm, base_tone[1], vm, 1)


def bottom(img, thr=160):
    bb = img.getchannel('A').point(lambda v: 255 if v > thr else 0).getbbox()
    return bb[3] if bb else None


def top(img, thr=160):
    bb = img.getchannel('A').point(lambda v: 255 if v > thr else 0).getbbox()
    return bb[1] if bb else None


def shift(img, dx, dy):
    out = Image.new('RGBA', img.size, (0, 0, 0, 0))
    out.paste(img, (dx, dy))
    return out


def diff_mask(a, b, grow=6):
    """Chỗ khuôn khác nhau giữa hai khung (đã đặt cùng neo): khác > 40, bỏ điểm lẻ (mở 3×3), nới grow px, mép mềm."""
    d = ImageChops.difference(a, b).convert('L').point(lambda v: 255 if v > 40 else 0)
    d = d.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))
    d = d.filter(ImageFilter.MaxFilter(2 * grow + 1))
    return d.filter(ImageFilter.GaussianBlur(2))


def align(moving, ref, mask, r=8):
    """Độ dời (dx, dy) của `moving` cho khớp `ref` nhất ngoài mặt nạ (phần không đổi)."""
    keep = mask.point(lambda v: 255 if v < 20 else 0)
    ra, ma = ref.getchannel('A'), moving.getchannel('A')
    bb = ra.getbbox()
    best = None
    small = lambda im: im.crop(bb).resize(((bb[2] - bb[0]) // 2, (bb[3] - bb[1]) // 2))
    rk = small(Image.composite(ra, Image.new('L', ref.size, 0), keep))
    for dy in range(-r, r + 1, 2):
        for dx in range(-r, r + 1, 2):
            mm = small(Image.composite(shift(moving, dx, dy).getchannel('A'), Image.new('L', ref.size, 0), keep))
            e = sum(ImageChops.difference(rk, mm).getdata())
            if best is None or e < best[0]:
                best = (e, dx, dy)
    _, bx, by = best
    for dy in (by - 1, by, by + 1):            # tinh chỉnh 1 px quanh chỗ tốt nhất
        for dx in (bx - 1, bx, bx + 1):
            mm = small(Image.composite(shift(moving, dx, dy).getchannel('A'), Image.new('L', ref.size, 0), keep))
            e = sum(ImageChops.difference(rk, mm).getdata())
            if e < best[0]:
                best = (e, dx, dy)
    return best[1], best[2]


def lock(key_img, cell_img, mask, zone=None, keep=40):
    """Khung khoá: khung khoá đã vẽ + phần đổi (mask) lấy từ ô Codex của khung này, đã dời cho khớp phần không đổi.
    zone (x0, y0, x1, y1): phần đổi của thú mới nằm chỗ khác khuôn (đuôi rồng to và cong hơn đuôi Chồn), nên trong ô này
    lấy mọi chỗ ô Codex khác khung khoá (khác > 40, mở 3×3, nới 3 px, mép 1 px), ngoài ô giữ nguyên khung khoá: đuôi cũ
    không để lại bóng mờ, đuôi mới không bị xén."""
    if zone:
        zm = Image.new('L', key_img.size, 0)
        ImageDraw.Draw(zm).rectangle(zone, fill=255)
        dx, dy = align(cell_img, key_img, zm)
        moved = shift(cell_img, dx, dy)
        ch = ImageChops.difference(moved, key_img).convert('L').point(lambda v: 255 if v > 40 else 0)
        ch = ch.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.MaxFilter(7))
        mask = ImageChops.multiply(ch, zm).filter(ImageFilter.GaussianBlur(1))
        if keep is None:
            # mép mềm của mask để lại nét viền đuôi cũ của khung khoá nửa trong suốt (cung xám mờ cạnh đuôi rồng):
            # trong ô, chỗ ô Codex là nền thì xoá hẳn khung khoá
            bare = moved.getchannel('A').point(lambda v: 255 if v < 100 else 0)
            mask = ImageChops.lighter(mask, ImageChops.multiply(bare, zm))
        return main_part(Image.composite(moved, key_img, mask), zone=zone, keep=keep), (dx, dy)
    dx, dy = align(cell_img, key_img, mask)
    moved = shift(cell_img, dx, dy)
    return Image.composite(moved, key_img, mask), (dx, dy)


# ---------- dựng ----------

def build(s, n=None, out=None):
    n = n or s['id']
    out = Path(out) if out else s['dir'] / 'out'
    out.mkdir(parents=True, exist_ok=True)
    d, im, k, ext = common(s)
    stand = Image.open(s['dir'] / 'stand.png').convert('RGBA')
    base_tone = tuple(json.load(open(s['dir'] / 'tone.json')))
    cells = {0: stand}
    for gi in range(len(s['grids'])):
        lay = json.load(open(s['dir'] / f'grid{gi}_lay.json'))
        png = s['dir'] / f'codex_grid{gi}.png'
        raw = cut(png, dict(lay, cells=lay['cells'][:1]), base_tone, s['ink'], s.get('dehole'))[0]
        # grid_tone: hệ số lưới cố định (Kim Thiềm 06/12: đổi xu ngậm thì ô 0 đổi, tone_to đo lại sẽ lệch màu cả lưới)
        tone = tuple(s['grid_tone'][gi]) if s.get('grid_tone') else tone_to(stand, raw, base_tone)
        res = cut(png, lay, tone, s['ink'], s.get('dehole'))
        for f, img in zip(lay['frames'][1:], res[1:]):
            cells[f] = img
        # ô lấy từ lần chạy Codex thứ hai của cùng lưới (s['alt'] = {khung: tên tệp}) khi lần đó vẽ chỗ đổi sạch hơn
        alts = {f: s['dir'] / s['alt'][f] for f in lay['frames'][1:] if f in s.get('alt', {})}
        for name in set(alts.values()):
            res2 = cut(name, lay, tone, s['ink'], s.get('dehole'))
            for f, img in zip(lay['frames'][1:], res2[1:]):
                if alts.get(f) == name:
                    cells[f] = img
                    print(f'khung {f}: lấy từ {name.name}')
        print(f'grid{gi}: tone {tone}')
    ax, ay = anchor_of(ext)
    bases = {i: base_canvas(d, im, k, i, ext, s.get('hang', ())) for i in used_frames(s, d)}
    # chân: thú đi, khung đứng đất -> đáy hình ngang đáy hình khuôn; khung treo -> đỉnh ngang đỉnh khuôn
    final = {}
    order = sorted(cells, key=lambda i: (i in s['lock'] or i in s.get('same', {}), i))
    for i in order:
        img = cells[i]
        if i in s.get('same', {}):
            img = final[s['same'][i]].copy()
        elif i in s['lock']:
            mask = diff_mask(bases[s['lock'][i]], bases[i])
            img, off = lock(final[s['lock'][i]], img, mask, s.get('lock_zone', {}).get(i), s.get('lock_keep', 40))
            print(f'khung {i}: khoá theo {s["lock"][i]}, dời {off}')
        elif i in s.get('head_align', []):
            # thú bay: Codex vẽ đầu mỗi ô lệch vài px (chim ô 3 cao hơn 6 px) trong khi đầu Dơi gần như đứng yên;
            # khớp đầu (ô head_box quanh neo) với khung 0, cánh tự do
            hb = s['head_box']
            m = Image.new('L', img.size, 255)
            ImageDraw.Draw(m).rectangle((ax + hb[0], ay + hb[1], ax + hb[2], ay + hb[3]), fill=0)
            dx, dy = align(img, final[0], m, r=10)
            img = shift(img, dx, dy)
            print(f'khung {i}: khớp đầu theo 0, dời ({dx}, {dy})')
        elif i in s.get('sit', []):
            img = shift(img, 0, bottom(bases[i]) - bottom(img))
        elif s['ground'] and i in s.get('feet_down', []):
            img = shift(img, 0, bottom(bases[0]) - bottom(img))
        elif s['ground'] and i in s.get('hang', []):
            img = shift(img, 0, top(bases[i]) - top(img))
        elif s['ground'] and i != 0:
            img = shift(img, 0, bottom(bases[i]) - bottom(img))
        elif s['ground'] and i == 0:
            img = shift(img, 0, bottom(bases[0]) - bottom(img))
        final[i] = img
    if 'zz' in s:
        zz_paste(final, bases, s['zz'])
    for f in s.get('drops', []):
        drops_paste(final, bases, f)
    for f in s.get('fx', []):
        fx_paste(final, bases, f)
    if s.get('line_dark'):
        # nét Codex hơi nhạt (Kim Thiềm viền V 0,33–0,36, Slime 0,27): chỉ hạ V những điểm đã tối (V < 0,45), không nới nét
        for i in final:
            px = final[i].load()
            for y in range(final[i].height):
                for x in range(final[i].width):
                    r, g, b, a = px[x, y]
                    if a:
                        h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                        if v < 0.45:
                            rr, gg, bb = colorsys.hsv_to_rgb(h, sa, v * s['line_dark'])
                            px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    # khung lẻ nhích ra ngoài khoảng thú gốc (rồng treo: thân V 0,75, S 0,72) -> kéo riêng khung đó vào trong
    cap_s, cap_v = s.get('fill_cap', (0.70, 0.745))     # Kim Thiềm bản 4: vàng cần S cao hơn (0,78, 0,76)
    for i in sorted(final):
        r = B.measure_img(figure(final[i]))
        sm = round((cap_s - 0.02) / r['fill_s'], 3) if r['fill_s'] > cap_s else 1.0     # bảng màu chung nâng S ~0,01
        vm = round((cap_v - 0.015) / r['fill_v'], 3) if r['fill_v'] > cap_v else 1.0
        if (sm, vm) != (1.0, 1.0):
            B.adjust(final[i], sm, 1.0, vm, 1)
            print(f'khung {i}: chỉnh màu riêng S × {sm}, V × {vm}')
        # bản 3: lưới tô bóng sâu hơn dáng đứng (rồng tối 0,26 > 0,25) và kéo S làm sạn lên (đi 8,5): nâng bóng sâu
        # (V 0,19–0,32, nét mực ≤ 0,18 giữ nguyên) và làm mịn mảng phẳng thêm một lần
        if r['dark'] > 0.245:
            lift_shadows(final[i], 0.6, lo=0.17)
            print(f'khung {i}: nâng bóng sâu (tối {r["dark"]:.2f})')
        for _ in range(3):
            if B.grain(figure(final[i])) <= CUT_GRAIN[0] + 0.5:
                break
            B.smooth_flat(final[i])
            print(f'khung {i}: làm mịn thêm')
    if s.get('palette'):
        final = shared_palette(final, s['palette'])
    # khung khoá theo khung đã dời: dựng lại sau khi khung khoá xong (thứ tự trên đã đảm bảo)
    # xếp tấm: khung cắt sát, toạ độ và neo chẵn
    frames, idx = [], {}
    for i in sorted(final):
        img = final[i]
        bb = img.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
        fax, fay = frame_anchor(d, i, ext, k, s.get('hang', ()))
        x0, y0 = bb[0] - (bb[0] - fax) % 2, bb[1] - (bb[1] - fay) % 2
        x1, y1 = bb[2] + (bb[2] - x0) % 2, bb[3] + (bb[3] - y0) % 2
        idx[i] = len(frames)
        frames.append((img.crop((x0, y0, x1, y1)), (fax - x0) // 2, (fay - y0) // 2))
    width = 2 * round(math.sqrt(sum(f[0].width * f[0].height for f in frames) * 1.3) / 2)
    width = max(width, max(f[0].width for f in frames))
    width += width % 2
    sheet, boxes = B.pack([f[0] for f in frames], width)
    if sheet.height % 2:
        sheet = sheet.crop((0, 0, sheet.width, sheet.height + 1))
    nd = {'format': d['format'], 'id': n, 'type': d['type'], 'size': [sheet.width // 2, sheet.height // 2], 'idle': d['idle']}
    nd['states'] = {}
    for name in s['states']:
        stt = state_def(s, d, name)
        stt['frames'] = [idx[i] for i in stt['frames']]
        nd['states'][name] = stt
    nd['frames'] = []
    for i, (img, (bx, by, bw, bh)) in zip(sorted(final), zip([f[0] for f in frames], boxes)):
        f = {'x': bx // 2, 'y': by // 2, 'w': bw // 2, 'h': bh // 2, 'ax': frames[idx[i]][1], 'ay': frames[idx[i]][2]}
        if 'hold' in d['frames'][i] and i not in s.get('self_ph', ()):
            f['hold'] = d['frames'][i]['hold']
        if s.get('lift', {}).get(i):
            f['lift'] = s['lift'][i]     # độ cao trên đất (đơn vị ×1), client nâng cả thú theo (PetSheet.Lift); hình vẽ chân ở neo
        nd['frames'].append(f)
    sheet.save(out / f'pet_{n}.png')
    (out / f'pet_{n}.pet.bytes').write_bytes(write_pet(nd))
    print(f'pet_{n}: tấm {sheet.size}, {len(frames)} khung, trạng thái {list(nd["states"])}')
    bad = report([(f'khung {i}', final[i]) for i in sorted(final)])
    print(s['key'], 'khung lệch:', bad)
    return out / f'pet_{n}.png', out / f'pet_{n}.pet.bytes'


def main_part(img, thr=8, zone=None, keep=None):
    """Chỉ giữ mảng liền lớn nhất (bỏ bóng mờ chữ Codex còn sót sau khi tách nền); có zone thì chỉ xoá trong ô đó; keep = n
    thì giữ cả mảng rời từ n điểm trở lên (đồng xu Kim Thiềm tung lên cao không dính thân)."""
    a = img.getchannel('A').load()
    W, H = img.size
    seen, best, comps = set(), set(), []
    for y0 in range(H):
        for x0 in range(W):
            if a[x0, y0] > thr and (x0, y0) not in seen:
                comp, st_ = set([(x0, y0)]), [(x0, y0)]
                seen.add((x0, y0))
                while st_:
                    x, y = st_.pop()
                    for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                        if 0 <= q[0] < W and 0 <= q[1] < H and q not in seen and a[q] > thr:
                            seen.add(q)
                            comp.add(q)
                            st_.append(q)
                comps.append(comp)
                if len(comp) > len(best):
                    best = comp
    if keep:
        best = set().union(*[c for c in comps if len(c) >= keep or c is best])
    out = img.copy()
    o = out.load()
    x0, y0, x1, y1 = zone or (0, 0, W - 1, H - 1)
    for y in range(max(0, y0), min(H, y1 + 1)):
        for x in range(max(0, x0), min(W, x1 + 1)):
            if (x, y) not in best and o[x, y][3]:
                o[x, y] = (0, 0, 0, 0)
    return out


def shared_palette(final, n):
    """Một bảng n màu chung cho mọi khung (trung vị cắt, không rải điểm), alpha giữ nguyên. Rồng 4 họ màu (lam, vàng, kem,
    hổ phách) ra ~1100 ô màu 5 bit mỗi khung, gấp đôi Chồn (245–732) dù viền, thân, sạn đều trong khoảng: bảng chung kéo về
    khoảng thú gốc, ×4 nhìn không khác, và vì chung bảng nên đầu, thân giữa các khung không đổi màu."""
    keys = sorted(final)
    W = sum(final[i].width for i in keys)
    H = max(final[i].height for i in keys)
    strip = Image.new('RGB', (W, H), (0, 0, 0))
    x = 0
    for i in keys:
        a = final[i].getchannel('A').point(lambda v: 255 if v > 200 else 0)
        strip.paste(final[i].convert('RGB'), (x, 0), a)
        x += final[i].width
    pal = strip.quantize(n, method=Image.MEDIANCUT, dither=Image.NONE)
    out = {}
    for i in keys:
        q = final[i].convert('RGB').quantize(palette=pal, dither=Image.NONE).convert('RGBA')
        q.putalpha(final[i].getchannel('A'))
        out[i] = q
    print(f'bảng màu chung {n} màu')
    return out


def drops_paste(final, bases, f):
    """Bong bóng mũi (Chồn khung 11–15): Codex vẽ bóng thành viên trắng đục viền tối, giọt vỡ thành chấm đen. Lấy đúng
    bóng của khuôn (khung khác khung f['clean'] trong ô f['box'], chỉ điểm lam hoặc trắng xám), dán lên khung không bóng
    của thú mới (f['clean']), dời ngang theo mép mũi: khoảng cách mũi–bóng giữ như khuôn. Bóng là hiệu ứng chung, không
    phải hình con thú."""
    cl = f['clean']
    x0, y0, x1, y1 = f['box']
    zone = Image.new('L', bases[cl].size, 0)
    ImageDraw.Draw(zone).rectangle(f['box'], fill=255)

    def right(img, rows):
        a = img.getchannel('A').load()
        return max(x for x in range(x0) for y in range(*rows) if a[x, y] > 128)
    rows = (y0, y1)
    dx = right(final[cl], rows) - right(bases[cl], rows)
    for fr in f['frames']:
        diff = ImageChops.difference(bases[fr], bases[cl]).convert('L').point(lambda v: 255 if v > 40 else 0)
        m = ImageChops.multiply(diff.filter(ImageFilter.MaxFilter(3)), zone)
        drops = Image.new('RGBA', diff.size, (0, 0, 0, 0))
        drops.paste(bases[fr], (0, 0), m)
        px = drops.load()
        for y in range(y0, y1 + 1):          # chỉ giữ bong bóng (lam, hoặc trắng xám), bỏ ria Chồn đổi theo
            for x in range(x0, x1 + 1):
                r, g, b, a = px[x, y]
                if a:
                    h, sa, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
                    if not ((0.45 < h < 0.72 and v > 0.35) or (sa < 0.2 and v > 0.55)):
                        px[x, y] = (0, 0, 0, 0)
        out = final[cl].copy()
        out.alpha_composite(shift(drops, dx, 0))
        final[fr] = out
    print(f'khung {f["frames"]}: bong bóng của khuôn dán lên khung {cl}, dời ({dx}, 0)')


def zz_paste(final, bases, z):
    """Chữ zZ ngủ: Codex vẽ chữ tím nhưng nền hồng tách mất, nên lấy đúng nét chữ zZ của khuôn (hiệu ứng chung của game,
    không phải hình con thú) trong ô z['box'] của từng khung khuôn, dời sang cạnh đầu thú mới: mép trái chữ cách mép phải
    đầu z['gap'] px, đáy chữ ngang z['eye'] (tỉ lệ cao thân tính từ đỉnh)."""
    x0, y0, x1, y1 = z['box']
    key = final[z['frames'][0]]
    bb = key.getchannel('A').point(lambda v: 255 if v > 8 else 0).getbbox()
    letters = {i: bases[i].crop(z['box']) for i in z['frames']}
    lb = [l.getbbox() for l in letters.values() if l.getbbox()]
    lx0, ly1 = min(b[0] for b in lb) + x0, max(b[3] for b in lb) + y0
    yb = bb[1] + round((bb[3] - bb[1]) * z['eye'])
    a = key.getchannel('A').load()
    head_r = max(x for x in range(key.width) for y in range(bb[1], yb) if a[x, y] > 128)
    dx, dy = head_r + z['gap'] - lx0, yb - ly1
    for i in z['frames']:
        c = main_part(final[i])
        c.alpha_composite(letters[i], (x0 + dx, y0 + dy))
        final[i] = c
    print(f'chữ zZ: dời ({dx}, {dy}) từ khuôn')


# ---------- đo ----------

def thickness(img):
    """Bề dày viền ngoài (px tấm ×2): quét từ nền vào theo hàng (trái, phải) và cột (trên), đếm điểm tối hơn nửa đường viền–thân."""
    r = B.measure_img(img)
    thr = (r['edge_v'] + r['fill_v']) / 2
    px = img.load()
    W, H = img.size

    def run(seq):
        n, started = 0, False
        for p in seq:
            if p[3] < 128:
                if started:
                    break
                continue
            started = True
            if colorsys.rgb_to_hsv(*(q / 255 for q in p[:3]))[2] < thr:
                n += 1
            else:
                break
        return n if started else None
    out = {}
    for name, seqs in (('trái', [[px[x, y] for x in range(W)] for y in range(H)]),
                       ('phải', [[px[x, y] for x in range(W - 1, -1, -1)] for y in range(H)]),
                       ('trên', [[px[x, y] for y in range(H)] for x in range(W)])):
        v = [t for t in (run(q) for q in seqs) if t]
        if v:
            out[name] = (st.median(v), sum(1 for t in v if t == 1) / len(v))
    return out


def report(named):
    print('khung       cỡ       viền V  S   | thân V  S   | tối  | màu | sạn  | dày viền T/P/Tr (px, % 1px) | lệch')
    bad = 0
    for name, im in named:
        f = figure(im)
        r = B.measure_img(f)
        g = B.grain(f)
        th = thickness(f)
        off = [k for k, (lo, hi) in PET_RANGES.items() if not lo <= r[k] <= hi]
        # số màu là đại diện cho sạn: vượt trần khi nhiều nét (bản 3) mà sạn vẫn trong khoảng thú gốc thì không tính
        # (như quy tắc của mob-art: "colours over the ceiling when the sheet's grain is within the base's")
        if 'colours' in off and r['colours'] > PET_RANGES['colours'][1] and B.grain(f) <= GRAIN_MAX:
            off.remove('colours')
        if g > GRAIN_MAX:
            off.append('grain')
        bad += bool(off)
        t = ' '.join(f"{v[0]:.0f}/{v[1] * 100:.0f}%" for v in th.values())
        print(f"{name:10} {r['size'][0]:3}x{r['size'][1]:<3}  {r['edge_v']:.2f} {r['edge_s']:.2f} | {r['fill_v']:.2f} {r['fill_s']:.2f} | "
              f"{r['dark']:.2f} | {r['colours']:3} | {g:.2f} | {t:24} | {' '.join(off) or 'ok'}")
    return bad


def ink_stats(img, thr=0.32):
    """Viền ngoài như người dùng đo (05/12): điểm alpha ≥ 200 kề điểm alpha < 200 -> trung vị V, S, màu; bề dày = số điểm
    tối (V < thr) liền nhau từ nền vào, quét 4 hướng, trung vị; kèm trung vị riêng trên-trái và dưới-phải."""
    px = img.load()
    W, H = img.size
    solid = lambda x, y: 0 <= x < W and 0 <= y < H and px[x, y][3] >= 200
    vs, ss, cols = [], [], []
    for y in range(H):
        for x in range(W):
            if solid(x, y) and not all(solid(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                h, sat, v = colorsys.rgb_to_hsv(*(q / 255 for q in px[x, y][:3]))
                vs.append(v)
                ss.append(sat)
                cols.append(px[x, y][:3])

    def run(seq):
        n, started = 0, False
        for x, y in seq:
            if not solid(x, y):
                if started:
                    break
                continue
            started = True
            if colorsys.rgb_to_hsv(*(q / 255 for q in px[x, y][:3]))[2] < thr:
                n += 1
            else:
                break
        return n if started else None
    dirs = {'trái': [[(x, y) for x in range(W)] for y in range(H)],
            'phải': [[(x, y) for x in range(W - 1, -1, -1)] for y in range(H)],
            'trên': [[(x, y) for y in range(H)] for x in range(W)],
            'dưới': [[(x, y) for y in range(H - 1, -1, -1)] for x in range(W)]}
    th = {k: [t for t in (run(q) for q in seqs) if t] for k, seqs in dirs.items()}
    allv = sum(th.values(), [])
    med = lambda v: st.median(v) if v else 0
    col = tuple(int(st.median(c[i] for c in cols)) for i in range(3))
    return dict(v=med(vs), s=med(ss), col=col, px=med(allv), tl=med(th['trái'] + th['trên']), br=med(th['phải'] + th['dưới']))


def ink_line(name, img):
    r = ink_stats(figure(img))
    return f"{name:10} viền V {r['v']:.2f} S {r['s']:.2f} màu {r['col']} dày {r['px']:.0f} px (trên-trái {r['tl']:.0f}, dưới-phải {r['br']:.0f})"


# ---------- xem ----------

def frames_of_sheet(d, im, i):
    f, k = d['frames'][i], im.width / d['size'][0]
    return im.crop(tuple(round(v * k) for v in (f['x'], f['y'], f['x'] + f['w'], f['y'] + f['h'])))


def frames_of(png, pet):
    d = json.loads(Path(pet).read_text())
    im = Image.open(png).convert('RGBA')
    k = im.width / d['size'][0]
    return d, im, k


def placed(d, im, k, i, size=(260, 200), anchor=(130, 160), scale=1):
    f = d['frames'][i]
    fr = im.crop((round(f['x'] * k), round(f['y'] * k), round((f['x'] + f['w']) * k), round((f['y'] + f['h']) * k)))
    c = Image.new('RGBA', size, (0, 0, 0, 0))
    c.alpha_composite(fr, (anchor[0] - round(f['ax'] * k), anchor[1] - round(f['ay'] * k)))
    if scale != 1:
        c = c.resize((size[0] * scale, size[1] * scale), Image.NEAREST)
    return c


def on(bg, img):
    c = Image.new('RGBA', img.size, bg)
    c.alpha_composite(img)
    return c


def hold_of(d, state, i):
    h = d['frames'][i].get('hold', state.get('hold', 1))
    if isinstance(h, list):
        h = sum(h) // 2
    return max(1, h if h >= 0 else 1)


def check(s, outdir=None):
    outdir = Path(outdir) if outdir else s['dir'] / 'check'
    outdir.mkdir(parents=True, exist_ok=True)
    n = s['id']
    src = s['dir'] / 'out'
    d, im, k = frames_of(src / f'pet_{n}.png', src / f'pet_{n}.pet.bytes')
    bd, bim, bk = load(s['base'])
    ext = extents(d, range(len(d['frames'])), k)
    bext = extents(bd, used_frames(s, bd), bk)
    w = max(ext[0], bext[0]) + max(ext[1], bext[1]) + 40
    h = max(ext[2], bext[2]) + max(ext[3], bext[3]) + 40
    size, anchor = (w, h), (max(ext[0], bext[0]) + 20, max(ext[2], bext[2]) + 20)
    # GIF từng trạng thái: khuôn | mới, nhịp theo hold (tick 40 ms), ×2 để nhìn
    rows = []
    for name in s['states']:
        nst, bst = d['states'][name], state_def(s, bd, name)
        gif = []
        for a, b in zip(bst['frames'], nst['frames']):
            fr = Image.new('RGBA', (2 * w, h), GREY)
            fr.alpha_composite(placed(bd, bim, bk, a, size, anchor), (0, 0))
            fr.alpha_composite(placed(d, im, k, b, size, anchor), (w, 0))
            dr = ImageDraw.Draw(fr)
            for x0 in (0, w):
                dr.line((x0 + anchor[0] - 5, anchor[1], x0 + anchor[0] + 5, anchor[1]), fill=(220, 0, 0, 255))
            gif.append((fr.resize((4 * w, 2 * h), Image.NEAREST), hold_of(d, nst, b) * 40))
        gif[0][0].save(outdir / f'{name}.gif', save_all=True, append_images=[g[0] for g in gif[1:]],
                       duration=[g[1] for g in gif], loop=0, disposal=2)
        cells = []
        for a, b in zip(bst['frames'], nst['frames']):
            pair = Image.new('RGBA', (2 * w + 6, h + 12), (235, 235, 235, 255))
            pair.alpha_composite(on(GREY, placed(bd, bim, bk, a, size, anchor)), (0, 0))
            pair.alpha_composite(on(GREY, placed(d, im, k, b, size, anchor)), (w + 6, 0))
            ImageDraw.Draw(pair).text((2, h), f'{name} {a} -> {b}', fill=(0, 0, 0, 255))
            cells.append(pair)
        row = Image.new('RGBA', (sum(c.width + 8 for c in cells), cells[0].height), (255, 255, 255, 255))
        x = 0
        for c in cells:
            row.alpha_composite(c, (x, 0))
            x += c.width + 8
        rows.append(row)
    W = max(r.width for r in rows)
    board = Image.new('RGBA', (W, sum(r.height + 6 for r in rows)), (255, 255, 255, 255))
    y = 0
    for r in rows:
        board.alpha_composite(r, (0, y))
        y += r.height + 6
    board.save(outdir / 'board.png')
    # ×3 cạnh khuôn: khung 0
    z = Image.new('RGBA', (2 * w, h), GREY)
    z.alpha_composite(placed(bd, bim, bk, 0, size, anchor), (0, 0))
    z.alpha_composite(placed(d, im, k, 0, size, anchor), (w, 0))
    z.resize((6 * w, 3 * h), Image.NEAREST).save(outdir / 'zoom3_stand.png')
    print('đã ghi', outdir)


if __name__ == '__main__':
    cmd = sys.argv[1] if len(sys.argv) > 1 else ''
    if cmd == 'roundtrip':
        roundtrip()
    elif cmd in ('stand', 'standcut', 'grids', 'fix'):
        {'stand': cmd_stand, 'standcut': cmd_standcut, 'grids': cmd_grids, 'fix': cmd_fix}[cmd](spec(sys.argv[2]))
    elif cmd == 'gridcmp':
        cmd_gridcmp(spec(sys.argv[2]), int(sys.argv[3]))
    elif cmd == 'refit':
        refit(*sys.argv[2:5])
    elif cmd == 'standcmp':
        cmd_standcmp(spec(sys.argv[2]), sys.argv[3:])
    elif cmd == 'build':
        build(spec(sys.argv[2]), int(sys.argv[3]) if len(sys.argv) > 3 else None, sys.argv[4] if len(sys.argv) > 4 else None)
    elif cmd == 'inkstat':                         # inkstat <mã>…: viền ngoài khung 0 (và trung vị mọi khung) của tấm trong pets-wings
        for n in sys.argv[2:]:                     # mã hoặc đường dẫn tấm .png (bên cạnh là .pet.bytes) trong out/
            d, im, k = frames_of(n, n[:-4] + '.pet.bytes') if n.endswith('.png') else load(int(n))
            rs = [ink_stats(figure(frames_of_sheet(d, im, i))) for i in range(len(d['frames']))]
            print(n, ink_line('khung 0', frames_of_sheet(d, im, 0)), '| mọi khung: V %.2f S %.2f dày %.0f' % (
                st.median(r['v'] for r in rs), st.median(r['s'] for r in rs), st.median(r['px'] for r in rs)))
    elif cmd == 'check':
        check(spec(sys.argv[2]), sys.argv[3] if len(sys.argv) > 3 else None)
    else:
        print(__doc__)
