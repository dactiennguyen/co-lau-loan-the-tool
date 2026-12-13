"""Phần dùng chung của công cụ bộ 151 (design/gear-art/set151): đường dẫn, tách nền."""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
GEAR = HERE.parent
sys.path.insert(0, str(GEAR))
import compose as C  # noqa: E402,F401
import gear_art as GA  # noqa: E402
import sets as S  # noqa: E402,F401

MAG = (255, 0, 255, 255)


def key_flood(img, ref=(255, 0, 255)):
    """Bỏ nền magenta, chỉ vùng gần magenta NỐI VỚI MÉP ẢNH (và các túi magenta gần như thuần, cách < 15, bị viền bao kín): mảng tím, hồng,
    đỏ nằm trong viền không bị ăn. Khoảng cách màu < 70 trong suốt hẳn, 70–160 là mép mềm (rút màu magenta ra).
    Lấy từ ai/bao_lien_dang/scripts/post.py. ref: màu nền khác magenta (bóng thân màu khoá của armfix_grid.py)."""
    img = img.convert('RGBA')
    px = img.load()
    W, H = img.size

    def dist(c):
        return ((ref[0] - c[0]) ** 2 + (ref[1] - c[1]) ** 2 + (ref[2] - c[2]) ** 2) ** .5

    seen = bytearray(W * H)
    st = [(x, y) for x in range(W) for y in (0, H - 1)] + [(x, y) for y in range(H) for x in (0, W - 1)]
    # túi nền kín: nền Codex rất phẳng (cách magenta 5–7) còn cánh sen tím hồng của Dạ Liên chỉ cách khoảng 40–50, nên
    # ngưỡng nhận túi phải thấp (45 như bản Bảo Liên Đăng thì ăn mất ruột cánh hoa)
    st += [(x, y) for y in range(H) for x in range(W) if dist(px[x, y]) < 15]
    while st:
        x, y = st.pop()
        if not (0 <= x < W and 0 <= y < H) or seen[y * W + x]:
            continue
        r, g, b, _ = px[x, y]
        d = dist((r, g, b))
        if d >= 160:
            continue
        seen[y * W + x] = 1
        if d <= 70.5:
            px[x, y] = (0, 0, 0, 0)
        else:
            a = (d - 70) / 90
            px[x, y] = tuple(max(0, min(255, round((c - (1 - a) * m) / a))) for c, m in zip((r, g, b), ref)) \
                + (round(255 * a),)
        if d < 130:
            st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    return img


def key(k, img):
    """Tách nền theo cách của bộ k."""
    return key_flood(img) if S.SET151[k]['key'] == 'flood' else GA.W.P.key(img.convert('RGBA'))

BODY = {'nam': [99000, 60300], 'nu': [99000, 60100]}
VIEWS = HERE / 'views'                # views.py: dáng gốc của từng tấm khuôn (theo tấm, không theo bộ)
ICE = dict(outline='deep navy around blue and white, dark bronze around gold',
           material='Crystal parts are faceted with 2-3 flat tones and one white glint.')


def tpl(k, layer, g):
    """Tấm khuôn 101 của một lớp: nón luôn là HAT_TPL, áo là áo của bộ `base`."""
    return S.HAT_TPL if layer == 'non' else S.SET151[k]['base'][1 if g == 'nam' else 3]


def new_id(k, layer, g):
    return S.SET151[k]['new'][(0 if layer == 'non' else 1) + (0 if g == 'nam' else 2)]


def fill(name, k, **rep):
    """Prompt set151/prompts/<name>.txt với {outline}, {material} của bộ k và các khoá trong rep."""
    s = S.SET151[k]
    t = (HERE / 'prompts' / f'{name}.txt').read_text()
    rep = dict(outline=s.get('outline', ICE['outline']), material=s.get('material', ICE['material']), **rep)
    for a, b in rep.items():
        t = t.replace('{' + a + '}', b)
    assert '{' not in t, t[t.index('{'):][:40]
    return t


def design_line(k, g, part):
    """Dòng mô tả trong design.txt: part = 'headpiece' | 'armour'."""
    head = '- ' + ('Man' if g == 'nam' else 'Woman') + ', ' + part
    return next(l for l in S.design_file(k).read_text().split('\n') if l.startswith(head))[2:]
