"""NPC Cây Thông Noel 900, tấm 110580 (docs/remake/npc-art.md): vật, không phải người, nên có prompt và cách dựng riêng.

  python3.13 noel.py prep                 ai/cay_thong/stand_in.png + stand_prompt.txt (2 NPC gốc bên trái để so cỡ, phải trống)
  ./queue.sh stand cay_thong:1 cay_thong:2
  python3.13 noel.py cut LẦN              ai/cay_thong/cand_LẦN.png
  python3.13 noel.py pick LẦN             chọn bản cây -> codex_stand.png, stand_hi.png, portrait_in.png + portrait_prompt.txt
  ./queue.sh portrait cay_thong:1 cay_thong:2
  python3.13 noel.py pickp LẦN            chọn bản chân dung -> codex_portrait.png
  python3.13 noel.py prepair              ai/cay_thong/pair_in.png + pair_prompt.txt (cây đã chọn, bên phải trống để vẽ người tuyết riêng)
  ./queue.sh pair cay_thong:1 cay_thong:2
  python3.13 noel.py pickpair LẦN         tách cây (bỏ người tuyết) và người tuyết -> tree_hi.png, snowman_hi.png
  python3.13 noel.py build                out/110580.png, 110581.png, 110589.fx.bytes + .meta
  python3.13 noel.py prepp2               ai/cay_thong/portrait2_in.png + portrait2_prompt.txt (chân dung cũ làm mẫu khung, người tuyết mới)
  ./queue.sh portrait2 cay_thong:1 cay_thong:2
  python3.13 noel.py pickp2 LẦN           chọn bản chân dung mới -> codex_portrait.png, portrait_hi.png; rồi build

Người tuyết cạnh cây đã vẽ lại theo người tuyết của cửa sổ sự kiện: snowman_hi.png = bước 5 của design/icon-art job noel_stage4
lần 1 (snow_stage.py), cắt khỏi tấm, thu cao 561 (người tuyết mũ ông già Noel cũ cao 501); chân dung
hộp thoại vẽ lại theo người tuyết mới bằng prepp2/pickp2.

Cây không thở như người: khung 1 nghiêng ngọn rất nhẹ (gốc và người tuyết đứng yên) và đồ vàng sáng lên. Nhịp 15 + 15 tick như
cây Noel của game gốc 1.2.1 (110409.fx). Không bóng dưới chân như mọi NPC; chân cây là ụ tuyết."""
import hashlib
import json
import shutil
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as nd

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import npc_art as N  # noqa: E402

D = HERE / 'ai' / 'cay_thong'
SHEET, TALL = 110580, 338           # cao hình trên tấm (x2); NPC thường 190-205, cây Noel gốc 294
W, H, GROUND, K = 1536, 1024, 950, 2.6
SPLIT = 640                         # bên trái là mẫu, bên phải là chỗ vẽ
KEY = np.array([255, 0, 255])
GAP = -8                            # khe giữa cây và người tuyết, điểm tấm; âm = cán chổi chồm vào sát tán cây
SWAY = 3                            # ngọn lệch ở khung 1, điểm tấm
STYLE = (HERE.parents[1] / '.claude/skills/art-style/style_prompt.txt').read_text().strip()
PAINT = """STYLE: painted by the same hand as the two characters: one smooth dark outline around every shape, thinner softer inner lines, soft painted shading in every part (a gentle change from light to a deep shadow of the same colour), light from the upper left. Colours fresh but natural, like gouache: red #D5413A with shadow #942629, warm gold #F0B93A with shadow #C98530, steel blue #3F75C2, wood brown #7B4430 and #4B2721, cool white #F2F6FA with shadow #A9BACB. Deep shadows under each tier give depth.
AVOID the look of clip-art and stickers: flat empty areas, lemon-yellow plastic, hard white shine spots, neon green or neon red, perfect vector smoothness, everything equally bright."""
TREE = """a friendly snowy CHRISTMAS TREE with a small snowman beside its foot, drawn as ONE object.
- The tree: a plump fir with exactly FOUR broad tiers of dark fir green #1F6B45 (lighter #3C9A5B on the upper left, deep #123F33 in the shade under each tier). Each tier has a pointed-leaf lower edge of 7 to 9 chunky fir sprigs hanging down like short fat leaves, and a second row of the same sprigs behind and above them in a lighter green, so the green is never an empty flat area. A thick soft cap of clean white snow lies on the top of each tier and leaves a good half of the green visible. A short thick brown trunk.
- On the very top one big plump five-pointed star in warm old gold #F0B93A with shadow #C98530.
- Ornaments, large and few: three gold bells with a small red bow, two small gift boxes (one red with a gold ribbon, one blue with a white ribbon), three round red balls. They hang spread out over the tiers, each on the green, not touching each other.
- At the foot a low mound of white snow, as wide as the lowest tier at most.
- The snowman: stands on the mound at the RIGHT side of the trunk, partly in front of the lowest tier, about one third as tall as the tree: two plump balls of clean white snow with blue-grey shadow, black coal eyes, a smiling mouth, an orange carrot nose, two coal buttons, two short twig arms (one raised in greeting), a red Santa hat with a white fur brim and ball, a red scarf."""


def prep():
    D.mkdir(parents=True, exist_ok=True)
    c = Image.new('RGBA', (W, H), (255, 0, 255, 255))
    for i, n in enumerate((110170, 110330)):
        im, fx = N.load_npc(n)
        f = N.frame(im, fx, 0)[0]
        f = f.crop(f.getbbox())
        f = f.resize((round(f.width * K), round(f.height * K)), Image.LANCZOS)
        c.alpha_composite(f, (170 + i * 300 - f.width // 2, GROUND - f.height))
    c.convert('RGB').save(D / 'stand_in.png')
    (D / 'stand_prompt.txt').write_text(f"""Use the image generation tool in EDIT mode on stand_in.png (in the current directory) and save the result as stand_out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

stand_in.png shows, on a flat magenta #FF00FF background, two characters of a 2D Vietnamese chibi wuxia mobile game at the left. They are references for SIZE, line weight and ground line only. Keep them as they are. The right 60 % of the picture is empty.

Draw in the empty right part ONE new object for the same game, standing on the same ground line as the two characters: {TREE}

The whole object is {TALL / 204:.2f} times as tall as the left character: from the ground line up to about 70 px below the top edge of the picture, about 720 px wide, and stays clear of the characters and of the picture edges.

{PAINT}

ALSO:
- no drum pattern, no filigree, no scrolls, no sparkles, no lanterns, no feathers;
- fresh natural colours like the two characters, not neon: the snow is truly white with soft blue-grey shadow, never cream and never purple;
- it is shown only about 340 px tall: few big shapes, every ornament big and simple, nothing thinner than the outline, no single needles;
- one even dark outline (very dark green on the tree, dark slate blue around the snow), as thick as that of the characters;
- no shadow on the ground, no falling snow, no text, no frame. Flat magenta #FF00FF everywhere else, also in every gap.
""")
    print(D / 'stand_in.png')


def key(im):
    """Nền phẳng -> alpha; điểm mép lấy màu viền ở 3-5 px phía trong (như icon.py key_out)."""
    a = np.asarray(im.convert('RGB')).astype(float)
    bg = np.median(a[np.abs(a - KEY).sum(-1) < 150], 0)
    dist = np.sqrt(((a - bg) ** 2).sum(-1))
    b = nd.binary_propagation(dist < 70, mask=dist < 130)
    d = nd.distance_transform_edt(~b)
    src = (d >= 3.5) & (d <= 6)
    _, (iy, ix) = nd.distance_transform_edt(~src, return_indices=True)
    ins = a[iy, ix]
    v = ins - bg
    al = np.clip(((a - bg) * v).sum(-1) / np.maximum((v ** 2).sum(-1), 1), 0, 1)
    edge = (d > 0) & (d < 3.5)
    out = np.dstack([a, np.where(b, 0, 255.0)])
    out[edge, :3] = ins[edge]
    out[edge, 3] = al[edge] * 255
    return out


def largest(a, x0):
    """Mảng lớn nhất có tâm bên phải x0 (0-1 bề ngang)."""
    lab, n = nd.label(a[..., 3] > 100)
    size = nd.sum(np.ones(lab.shape), lab, range(1, n + 1))
    cx = [c[1] for c in nd.center_of_mass(lab > 0, lab, range(1, n + 1))]
    best = max((i for i in range(n) if cx[i] > x0 * a.shape[1]), key=lambda i: size[i])
    keep = nd.binary_dilation(lab == best + 1, iterations=3)
    a = a.copy()
    a[~keep] = 0
    ys, xs = np.where(a[..., 3] > 100)
    return Image.fromarray(a[ys.min():ys.max() + 1, xs.min():xs.max() + 1].round().astype(np.uint8))


def cut(run):
    im = Image.open(D / f'run_stand{run}/stand_out.png')
    t = largest(key(im), SPLIT / W)
    t.save(D / f'cand_{run}.png')
    print(run, im.size, 'cây', t.size)
    return t


def pick(run):
    cut(run).save(D / 'stand_hi.png')
    shutil.copy(D / f'run_stand{run}/stand_out.png', D / 'codex_stand.png')
    hi = Image.open(D / 'stand_hi.png')
    c = Image.new('RGBA', (W, H), (255, 0, 255, 255))
    t = hi.resize((round(hi.width * 700 / hi.height), 700), Image.LANCZOS)
    c.alpha_composite(t, (20, 160))
    p = N.portrait_of(110160)
    p = p.resize((p.width * 2, p.height * 2), Image.LANCZOS)
    c.alpha_composite(p, (640, 860 - p.height))
    c.convert('RGB').save(D / 'portrait_in.png')
    (D / 'portrait_prompt.txt').write_text(f"""Use the image generation tool in EDIT mode on portrait_in.png (in the current directory) and save the result as portrait_out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

portrait_in.png, on a flat magenta #FF00FF background: at the left a snowy Christmas tree with a small snowman (a non-player character of a 2D mobile game); in the middle the dialogue portrait of another character, a bust cut off flat at the bottom edge, as reference for framing and size only. The right part is empty. Keep the two pictures as they are.

Draw in the empty right part the dialogue portrait of the tree and its snowman: a close-up with the SAME snowman's head and shoulders large in front at the lower centre (red Santa hat with white fur, coal eyes, smile, carrot nose, red scarf, friendly look at the viewer), and behind him the TOP of the same tree: two snowy green tiers, the big gold star above the hat, one gold bell at the left and one red ball at the right. One compact group, about 440 px wide and 500 px high, cut off perfectly flat and straight at the bottom, the bottom edge on the same line as the reference bust. The star and the hat do not overlap.

{STYLE}

THESE POINTS WIN OVER STYLE: no myth motifs, no filigree, no scrolls, no sparkles; the same colours, outline colour and line weight as the tree at the left; the snow is truly white with soft blue-grey shadow; few big shapes, it is shown about 220 px wide; no text, no frame, no shadow. Flat magenta #FF00FF everywhere else.
""")


def pickp(run):
    shutil.copy(D / f'run_portrait{run}/portrait_out.png', D / 'codex_portrait.png')
    largest(key(Image.open(D / 'codex_portrait.png')), 0.66).save(D / 'portrait_hi.png')


def prepair():
    """Chủ game 17/12: người tuyết đứng hẳn bên cạnh cây, không dính vào gốc."""
    hi = Image.open(D / 'stand_hi.png')
    c = Image.new('RGBA', (W, H), (255, 0, 255, 255))
    t = hi.resize((round(hi.width * 860 / hi.height), 860), Image.LANCZOS)
    c.alpha_composite(t, (30, GROUND - 860))
    im, fx = N.load_npc(110330)
    f = N.frame(im, fx, 0)[0]
    f = f.crop(f.getbbox())
    k = 860 / TALL
    f = f.resize((round(f.width * k), round(f.height * k)), Image.LANCZOS)
    c.alpha_composite(f, (W - 30 - f.width, GROUND - f.height))
    c.convert('RGB').save(D / 'pair_in.png')
    print('cây', t.size, 'mẫu', f.size)
    (D / 'pair_prompt.txt').write_text(f"""Use the image generation tool in EDIT mode on pair_in.png (in the current directory) and save the result as pair_out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

pair_in.png, on a flat magenta #FF00FF background: at the left a snowy Christmas tree with a small snowman stuck to its foot; at the far right a guard, a character of the same 2D mobile game, as reference for size and line weight only. The middle is empty.

Make exactly two changes:
1. REMOVE the small snowman at the foot of the tree. Complete the tree where he stood: the lowest green tier with its snow cap continues to the right exactly like on the left side, mirrored in shape, with one red ball on it; the white snow mound under the trunk stays, low, symmetrical and centred under the trunk. Everything else of the tree stays the same: same place, same size, same colours, same ornaments, same star.
2. ADD in the empty middle a separate, much BIGGER version of that same snowman, standing on the same ground line as the tree and the guard, as tall as the guard from the ground to the top of his hat: two plump balls of clean white snow with soft blue-grey shadow at the lower right, black coal eyes, friendly smile, orange carrot nose, three coal buttons, two brown twig arms (his right one raised in greeting), a red Santa hat with a white fur brim and ball, a red scarf with one hanging end. He turns a little toward the viewer. A thin low patch of snow under him.

There is a clear magenta gap of at least 40 px between the tree and the snowman, and between the snowman and the guard. Nothing touches.

{PAINT}

ALSO: one even dark outline (dark slate blue around the snow) as thick as that of the tree; few big shapes; the snow is truly white, never cream and never purple; no sparkles, no shadow on the ground, no falling snow, no text, no frame. The guard stays as he is. Flat magenta #FF00FF everywhere else, also in every gap.
""")


def prepp2():
    """Chân dung hộp thoại theo người tuyết mới: bên trái chân dung cũ (khung, cỡ, cây phía sau), giữa người tuyết mới cả người."""
    c = Image.new('RGBA', (W, H), (255, 0, 255, 255))
    old = Image.open(D / 'portrait_santa_hi.png').convert('RGBA')   # chân dung người tuyết mũ ông già Noel
    old = old.resize((round(old.width * 500 / old.height), 500), Image.LANCZOS)
    c.alpha_composite(old, (40, 860 - old.height))
    man = Image.open(D / 'snowman_hi.png').convert('RGBA')
    man = man.resize((round(man.width * 420 / man.height), 420), Image.LANCZOS)
    c.alpha_composite(man, (560, 860 - man.height))
    c.convert('RGB').save(D / 'portrait2_in.png')
    (D / 'portrait2_prompt.txt').write_text(f"""Use the image generation tool in EDIT mode on portrait2_in.png (in the current directory) and save the result as portrait2_out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

portrait2_in.png, on a flat magenta #FF00FF background, shows two pictures of the same 2D mobile game. Keep both as they are:
- at the LEFT an old dialogue portrait: the head and shoulders of a snowman in a red Santa hat, with the top of a snowy Christmas tree and its gold star behind him, cut off flat at the bottom. Take from it ONLY the framing: the size, the bust cut flat at the bottom, the tree top with the star behind, the gold bell at the left and the red ball at the right, the line weight and the colours of the tree.
- in the MIDDLE the NEW snowman, full body. Take from it the whole character design.

Draw in the empty right part a NEW dialogue portrait with exactly the framing of the left one, but with the NEW snowman from the middle instead of the old one: his head and the top of his big belly large in front at the lower centre, looking at the viewer with a friendly smile; the red knitted beanie with the cream ribbed brim, the white-and-green zigzag band, the cream pompom and the holly sprig; the round red earmuffs; the red-and-green plaid scarf with big checks; rosy cheeks, coal eyes, orange carrot nose. No Santa hat, no broom, no arms needed. Behind him the top of the same tree with the gold star above the beanie, not touching it. One compact group about 440 px wide and 500 px high, cut off perfectly flat and straight at the bottom, the bottom edge on the same line as the left portrait.

Draw it like the new snowman: one smooth, even, clean outline in very dark slate blue around the snow, dark red around red parts, never pure black; smooth round pompom and earmuffs, not fluffy; no knit texture, no stitches; snow truly white with one soft blue-grey shadow; few big clean shapes, it is shown only about 220 px wide. No sparkles, no text, no frame, no shadow. Flat magenta #FF00FF everywhere else.
""")
    print(D / 'portrait2_in.png')


def pickp2(run):
    shutil.copy(D / f'run_portrait2{run}/portrait2_out.png', D / 'codex_portrait.png')
    largest(key(Image.open(D / 'codex_portrait.png')), 0.6).save(D / 'portrait_hi.png')


def parts(a, n):
    """n mảng lớn nhất, từ trái sang phải, mỗi mảng cắt sát."""
    lab, k = nd.label(nd.binary_dilation(a[..., 3] > 100, iterations=2))
    size = nd.sum(np.ones(lab.shape), lab, range(1, k + 1))
    out = []
    for i in np.argsort(size)[::-1][:n]:
        b = a.copy()
        b[lab != i + 1] = 0
        ys, xs = np.where(b[..., 3] > 100)
        out.append((xs.min(), ys.max(), Image.fromarray(b[ys.min():ys.max() + 1, xs.min():xs.max() + 1].round().astype(np.uint8))))
    return sorted(out, key=lambda o: o[0])


def pickpair(run):
    shutil.copy(D / f'run_pair{run}/pair_out.png', D / 'codex_pair.png')
    got = parts(key(Image.open(D / 'codex_pair.png')), 3)
    for name, (x, y, im) in zip(('tree_hi', 'snowman_hi'), got):
        im.save(D / f'{name}.png')
        print(name, 'x', x, 'chân', y, im.size)


def shrink(im, w, h):
    """Thu một lần, nhân alpha trước, không làm nét lại."""
    a = np.asarray(im).astype(np.float32)
    al = a[..., 3:] / 255
    ch = [np.asarray(Image.fromarray(c, 'F').resize((w, h), Image.LANCZOS)) for c in np.moveaxis(np.dstack([a[..., :3] * al, a[..., 3:]]), -1, 0)]
    o = np.stack(ch, -1)
    o[..., :3] /= np.maximum(o[..., 3:], 1) / 255
    o[..., 3] = np.clip((o[..., 3] - 8) * 255 / 239, 0, 255)
    return Image.fromarray(np.clip(o, 0, 255).round().astype(np.uint8))


def sway(hi, px):
    """Khung 1: hàng càng cao càng lệch phải (bậc hai), nửa dưới gần như đứng yên; vàng sáng thêm."""
    a = np.asarray(hi).astype(float)
    h, w = a.shape[:2]
    t = np.clip((0.68 - np.arange(h) / h) / 0.68, 0, 1) ** 1.5 * px
    al = a[..., 3:] / 255
    p = np.dstack([a[..., :3] * al, a[..., 3:]])
    yy, xx = np.mgrid[0:h, 0:w]
    p = np.stack([nd.map_coordinates(p[..., c], [yy, xx - t[:, None]], order=1) for c in range(4)], -1)
    p[..., :3] /= np.maximum(p[..., 3:], 1) / 255
    r, g, b = p[..., 0], p[..., 1], p[..., 2]
    gold = np.clip((np.minimum(r, g) - b - 60) / 60, 0, 1) * (r > 150)
    gold = nd.gaussian_filter(gold, 2)[..., None] * 0.35
    p[..., :3] = p[..., :3] * (1 - gold) + np.array([255, 244, 170]) * gold
    return Image.fromarray(np.clip(p, 0, 255).round().astype(np.uint8))


def build():
    out = D / 'out'
    out.mkdir(exist_ok=True)
    hi, man = (Image.open(D / f'{n}_hi.png').convert('RGBA') for n in ('tree', 'snowman'))
    k = TALL / hi.height
    pad = round(SWAY / k) + 2
    tree = Image.new('RGBA', (hi.width + 2 * pad, hi.height))
    tree.paste(hi, (pad, 0))

    def pair(t):
        """Cây bên trái, người tuyết đứng riêng bên phải; chỉ cây đổi giữa hai khung."""
        b = Image.new('RGBA', (t.width + round(GAP / k) + man.width, t.height))
        b.paste(t, (0, 0))
        b.alpha_composite(man, (b.width - man.width, b.height - man.height))
        return b

    w = round(pair(tree).width * k)
    w += w % 2
    f = [shrink(pair(x), w, TALL) for x in (tree, sway(tree, SWAY / k))]
    sheet = Image.new('RGBA', (512, 2 * TALL + 1))
    sheet.paste(f[0], (0, 0))
    sheet.paste(f[1], (0, TALL + 1))
    sheet.save(out / f'{SHEET}.png')
    dy = 6
    fx = dict(sheet=SHEET, w=sheet.width, h=sheet.height, frames=[(0, 0, w, TALL), (0, TALL + 1, w, TALL)],
              acts=[dict(id=0, w=w, h=TALL, anchor=0, loop=1, extra=0, steps=[[(0, 0, dy)], [(1, 0, dy)]], ticks=[0] * 15 + [1] * 15)])
    (out / f'{SHEET + 9}.fx.bytes').write_bytes(N.B.write_fx(fx))
    ph = Image.open(D / 'portrait_hi.png').convert('RGBA')
    hgt = 230
    w2 = round(ph.width * hgt / ph.height)
    if w2 > 220:
        w2, hgt = 220, round(ph.height * 220 / ph.width)
    por = np.asarray(shrink(ph, w2, hgt)).copy()
    por[-2:, :, :] = por[-3, :, :]          # đáy cắt thẳng, đặc
    Image.fromarray(por).save(out / f'{SHEET + 1}.png')
    for name in (f'{SHEET}.png', f'{SHEET + 1}.png', f'{SHEET + 9}.fx.bytes'):
        m = (N.NPCS / ('110160.png.meta' if name.endswith('.png') else '110169.fx.bytes.meta')).read_text().split('\n')
        m[1] = 'guid: ' + hashlib.md5(f'cllt-npc-{name}'.encode()).hexdigest()
        (out / f'{name}.meta').write_text('\n'.join(m))
    assert N.M.parse(out / f'{SHEET + 9}.fx.bytes')['frames'] == fx['frames']
    print('tấm', sheet.size, 'khung', f[0].size, 'chân dung', por.shape[1::-1])


if __name__ == '__main__':
    c, *r = sys.argv[1:] or ['']
    {'prep': prep, 'cut': cut, 'pick': pick, 'pickp': pickp, 'prepp2': prepp2, 'pickp2': pickp2, 'prepair': prepair, 'pickpair': pickpair, 'build': build}.get(c, lambda *a: print(__doc__))(*r)
