"""Draw icons of the game with Codex: one job = up to 6 pictures of one family (families.py), on one sheet.

  python3.13 icon.py new JOB FAMILY              jobs/JOB.json to fill in (names, descriptions)
  python3.13 icon.py prep JOB                    raw/JOB/in.png (originals of the family) + prompt.txt
  ./run.sh JOB RUN [JOB RUN ...]                 Codex, all in parallel -> raw/JOB/out_RUN.png
  python3.13 icon.py cut JOB RUN [RUN ...]       out/JOB/RUN_N.png in the size of the game + out/JOB/board.png + numbers
  python3.13 icon.py install JOB RUN N item      next free items/iN.png + .meta + data/icons webp
  python3.13 icon.py install JOB RUN N KEY       ui/ or unclassified/ picture + .meta (KEY = path without .png) + HudArt.asset line
  python3.13 icon.py install JOB RUN N skill:K:I cell I (0-8) of skills/skillK.png + the grey copy in skillKgrey.png
       ROOT=DIR  writes into a copy of the repo instead (a trial)
"""
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage as nd
from skimage import color
from cards import GA, card, disc, image, item, load, skill
from families import F

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
ROOT = Path(os.environ.get('ROOT', REPO))
KEYS = {'magenta': (255, 0, 255), 'green': (0, 255, 0)}
SHEET, COLS, ROWS = (1536, 1024), 3, 2
STYLE = (REPO / '.claude/skills/art-style/style_prompt.txt').read_text().strip()
# The common STYLE ("highly saturated", "polished gold", "sparkles") gives neon colours and hard gloss: objects get this text
# instead, measured on the originals. Only skill pictures use STYLE.
OBJECT_STYLE = """STYLE: exactly the hand of in.png: an icon drawn and coloured by a human illustrator. One smooth, even, brown-black outline (#180E11) around the object, about 1/30 of its width; a few softer dark-brown inner lines where parts meet. Soft painted shading: a gentle change from light to shadow on every part, the shadow is a deeper, slightly different hue of the same colour, not grey and not brown.

COLOURS, this matters most. Mix them like gouache paint, fresh but natural, from the palette of in.png: full red #D5413A with shadow #942629; warm gold #F7C243, light #F7DF79, shadow #DB903A; clean cool white #F2F6FA, #DBE7EE with blue-grey shadow #8F9AA7; wood brown #AF6E45, #7B4430, #4B2721; parchment cream #F5E4C3, #E2B891; iron grey #8F9AA7, #404151; dusty steel blue #67A9DC, #3F75C2; leaf green #4DA443, #8AD647 in small areas.
- at most 3 of these colour groups in one icon, one of them covers more than half; next to it a quiet part (white, iron, paper, wood, fur) lets the strong colour speak;
- neutral daylight: white things are truly white and steel is blue-grey; NO yellow, sepia or brown cast over the picture, not everything tan;
- this is the look to AVOID, people call it "AI-made": neon or electric colours, cyan glow, royal blue or indigo, orange next to bright blue, lemon-yellow plastic gold, white glossy stripes and mirror shine, rim light, glowing edges, purple shadows, everything equally bright, perfect vector-sticker smoothness."""
OBJECT_LOOK = """- calm inside: each part is one big area with one soft shadow and at most one small, dim highlight; no rows of shines, no repeated small lines;
- real things in natural proportions, a little uneven as if drawn by hand; not a toy, no cute face, no baby proportions, no heavy antique ornament;
"""
SKILL_LOOK = """- one subject with a strong dark outline, the brightest light at its centre, the corners dark and empty; flame, lightning or ice made of 3 to 5 big shapes;
"""
FONT = lambda s: ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial Bold.ttf', s)


def spec(job):
    j = json.loads((HERE / 'jobs' / f'{job}.json').read_text())
    return j, {**F[j['family']], **{k: v for k, v in j.items() if k in ('card', 'disc', 'box', 'size', 'refs', 'bleed', 'halo', 'soft')}}


def original(ref):
    """One original as RGBA: item number, file name, or (class, cell) of a skill strip."""
    if isinstance(ref, int):
        return image(item(ref))
    if isinstance(ref, str):
        return Image.open(GA / f'{ref}.png').convert('RGBA')
    k, i = ref
    return Image.open(GA / f'skills/skill{k}.png').convert('RGBA').crop((i * 84, 0, i * 84 + 84, 84))


def new(job, family):
    p = HERE / 'jobs' / f'{job}.json'
    p.parent.mkdir(exist_ok=True)
    assert not p.exists(), p
    cell = {'name': 'TÊN MÓN', 'desc': 'what it is, its 2-4 big parts, main colour, accent colour, one motif'}
    p.write_text(json.dumps({'family': family, 'key': 'magenta', 'cells': [cell]}, ensure_ascii=False, indent=1) + '\n')
    print(p, '| family:', F[family]['view'])


def prep(job):
    j, f = spec(job)
    d = HERE / 'raw' / job
    d.mkdir(parents=True, exist_ok=True)
    n = len(j['cells'])
    assert 1 <= n <= 6, 'up to 6 pictures a sheet'
    sheet = Image.new('RGBA', SHEET, KEYS[j['key']] + (255,))
    cw, ch = SHEET[0] // COLS, SHEET[1] // ROWS
    for i, ref in enumerate(f['refs'][:6]):
        im = original(ref)
        k = 400 / max(im.size)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        sheet.alpha_composite(im, (i % COLS * cw + (cw - im.width) // 2, i // COLS * ch + (ch - im.height) // 2))
    sheet.convert('RGB').save(d / 'in.png')
    ground = {'card': ' The coloured square card behind each of them is added by the game: do NOT draw any card, frame or box.',
              'disc': ' The round button behind each of them is added by the game: do NOT draw any button, disc or ring.',
              'free': '', 'skill': ' The thin gold frame is added by the game: do NOT draw any frame or border.'}[f['kind']]
    key = f'flat {j["key"]} #{"%02X%02X%02X" % KEYS[j["key"]]}'
    px = {'card': 'about 80', 'disc': 'about 50', 'free': f'about {f.get("size", 88) * 9 // 10}', 'skill': '84'}[f['kind']]
    fill = 'Each picture is a full square of about 420 x 420 px with straight edges, in the middle of its cell' if f['kind'] == 'skill' else \
        'One object per cell, centred in its cell, about 75 % of the cell, all in the same scale'
    halo = 'a single bright golden-yellow halo line runs all around the object outside its dark outline, as in in.png; no other glow;\n- ' if f.get('halo') else ''
    glow = 'glow and light rays are wanted INSIDE the picture' if f['kind'] == 'skill' else 'no glow, no halo, no shadow on the ground'
    if f.get('halo'):
        glow = 'no shadow on the ground'
    look, style = (SKILL_LOOK, STYLE) if f['kind'] == 'skill' else (OBJECT_LOOK, OBJECT_STYLE)
    items = '\n'.join(f'{i + 1}. {c["desc"]}' for i, c in enumerate(j['cells']))
    (d / 'prompt.txt').write_text(f"""Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as out.png in the current directory (copy the generated file there without resizing or cropping it). Landscape 3:2 picture.

in.png shows, enlarged on a {key} background, original icons of a 2D mobile RPG set in ancient Vietnam. They show how this kind of icon is composed and how much detail it has: {f['view']}.{ground} Do not copy any of these objects.

Draw a NEW picture: a sheet with {n} new icon{'s' if n > 1 else ''} of the same kind, on a regular grid of {COLS} columns and {ROWS} rows, filled row by row from the top left; leave unused cells empty. {fill}, far apart from each other, never touching. Every icon keeps the same viewing angle and pose as the originals ({f['view']}).

The {n} icon{'s' if n > 1 else ''}:
{items}

{style}

IT MUST READ IN THE GAME AT {px} PIXELS WIDE. These points win over STYLE:
- few big clear parts; nothing thinner than 1/40 of the icon; no tiny filigree, no dense pattern, no hair-thin strands;
- clear light and dark between neighbouring parts, deep shadows, no pale washed-out object;
{look}- only what the description names: do not add dragons, birds, clouds, scrolls, drum patterns or sparkles to it;
- {halo}{glow}, no text, no letters, no numbers (a question mark only where the description asks for one), no watermark.

The background is {key}, perfectly flat, everywhere outside the icons and also in every gap and hole. Nothing in the icons has that colour.
""")
    print(d)


def key_out(rgb, want):
    """Flat background -> alpha, edge pixels unmixed: their colour is that of the outline 3-5 px further in."""
    a = rgb.astype(float)
    pure = np.abs(a - want).sum(-1) < 150
    bg_colour = np.median(a[pure], 0) if pure.any() else np.array(want, float)      # Codex is a few levels off
    dist = np.sqrt(((a - bg_colour) ** 2).sum(-1))
    bg = dist < 70
    lab, n = nd.label(bg)
    if n:       # keep only areas, not single pixels of a purple or green object
        size = nd.sum(bg, lab, range(1, n + 1))
        bg = np.isin(lab, 1 + np.where(size > 25)[0])
        bg = nd.binary_propagation(bg, mask=dist < 130)         # thin gaps, where every pixel is mixed with the object
    d = nd.distance_transform_edt(~bg)
    src = (d >= 3.5) & (d <= 6)
    _, (iy, ix) = nd.distance_transform_edt(~src, return_indices=True)
    inside = a[iy, ix]
    v = inside - bg_colour
    al = np.clip(((a - bg_colour) * v).sum(-1) / np.maximum((v ** 2).sum(-1), 1), 0, 1)
    edge = (d > 0) & (d < 3.5)
    out = np.dstack([a, np.where(bg, 0, 255.0)])
    out[edge, :3] = inside[edge]
    out[edge, 3] = al[edge] * 255
    return out


def pieces(job, run):
    """The pictures of one Codex sheet, cut tight, by cell."""
    j, f = spec(job)
    im = Image.open(HERE / 'raw' / job / f'out_{run}.png').convert('RGB')
    a = key_out(np.asarray(im), np.array(KEYS[j['key']]))
    solid = nd.binary_dilation(a[..., 3] > 128, iterations=6)       # small loose parts (a star, a spark) stay with their object
    lab, n = nd.label(solid)
    cell = {}
    for i, (cy, cx) in enumerate(nd.center_of_mass(solid, lab, range(1, n + 1)), 1):
        c = int(cy * ROWS // im.height) * COLS + int(cx * COLS // im.width)
        cell.setdefault(c, []).append(i)
    res = []
    for c in range(len(j['cells'])):
        if c not in cell:
            res.append(None)
            continue
        b = a.copy()
        b[~np.isin(lab, cell[c]), 3] = 0
        ys, xs = np.where(b[..., 3] > 100)
        res.append(image(b[ys.min():ys.max() + 1, xs.min():xs.max() + 1]))
    return res


def shrink(im, w, h, soft=False):
    """Once, premultiplied, then a light sharpening of the colours: the owner calls soft small icons blurry."""
    a = np.asarray(im).astype(float)
    al = a[..., 3:] / 255
    ch = [np.asarray(Image.fromarray(c.astype(np.float32), 'F').resize((w, h), Image.LANCZOS))
          for c in np.moveaxis(np.dstack([a[..., :3] * al, a[..., 3:]]), -1, 0)]
    o = np.stack(ch, -1)
    o[..., :3] /= np.maximum(o[..., 3:], 1) / 255
    o = np.asarray(image(o))
    rgb = Image.fromarray(o[..., :3]).filter(ImageFilter.UnsharpMask(1.0, 20 if soft else 50, 1))
    alpha = o[..., 3].astype(float) if soft else np.clip((o[..., 3].astype(float) - 24) * 255 / 200, 0, 255)
    return image(np.dstack([np.asarray(rgb).astype(float), alpha]))


# The strongest chroma the original icons reach at each Lab hue (about the 97th percentile, all families agree): the limit for new ones.
LIMIT_HUE = [0, 35, 60, 85, 130, 165, 200, 235, 270, 300, 325, 360]
LIMIT = [66, 80, 74, 80, 90, 60, 40, 44, 60, 60, 76, 66]


def grade(im, strength=1, ink=True):
    """Codex colours -> the paint box of the game: chroma bent softly under the limit of its hue, indigo turned to steel blue,
    the outline to brown-black (ink=False: the outline keeps its own colour). strength 1.2 = allowed to be 20 % louder."""
    a = np.asarray(im).astype(float)
    L, x, y = np.moveaxis(color.rgb2lab(a[..., :3] / 255), -1, 0)
    c, h = np.hypot(x, y), np.degrees(np.arctan2(y, x)) % 360
    h = np.interp(h, [0, 180, 210, 272, 300, 318, 360], [0, 180, 222, 268, 278, 318, 360])
    top = np.interp(h, LIMIT_HUE, LIMIT) * strength
    knee = top * 0.7
    soft = np.where(c > knee, knee + (top - knee) * np.tanh((c - knee) / (top - knee)), c)
    red = np.clip(1 - np.abs((h - 30 + 180) % 360 - 180) / 30, 0, 1)
    L, c = L - (c - soft) * 0.4 * red, soft       # a calmer red must not turn pink
    x, y = c * np.cos(np.radians(h)), c * np.sin(np.radians(h))
    dark = np.clip((24 - L) / 12, 0, 1) * 0.8 * ink
    x, y = x + (5 - x) * dark, y + (2 - y) * dark
    a[..., :3] = color.lab2rgb(np.stack([L, x, y], -1)) * 255
    return image(a)


def build(pic, cell, f):
    """One cut picture -> the icon at the size of the game. Per icon in the job: scale, dx, dy, angle, card, disc, colour,
    tint [r, g, b] 0-1 = multiplies the white parts only (an icy snowman next to a white one).
    gamma 1.3 = deeper colours, the white parts stay white.
    "soft": true for the whole job = outline in the dark colour of the object and softer edges, like the materials i215-i238."""
    if f['kind'] == 'skill':
        frame, area = skill()
        s = min(pic.size)
        pic = pic.crop(((pic.width - s) // 2, (pic.height - s) // 2, (pic.width + s) // 2, (pic.height + s) // 2))
        m = round(s * 0.015)
        p = np.asarray(shrink(pic.crop((m, m, s - m, s - m)), 84, 84)).astype(float)
        out = frame.copy()
        out[area, :3] = p[area, :3]
        return image(out)
    if cell.get('angle'):
        pic = pic.rotate(cell['angle'], Image.BICUBIC, expand=True)
        pic = pic.crop(pic.getchannel('A').point(lambda v: 255 * (v > 100)).getbbox())
    bw, bh = f['box']
    k = min(bw / pic.width, bh / pic.height) * cell.get('scale', 1)
    pic = shrink(pic, max(1, round(pic.width * k)), max(1, round(pic.height * k)), f.get('soft'))
    pic = grade(pic, cell.get('colour', 1), not f.get('soft'))
    if cell.get('gamma'):
        q = np.asarray(pic).astype(float)
        q[..., :3] = 255 * (q[..., :3] / 255) ** cell['gamma']
        pic = image(q)
    if cell.get('tint'):
        a = np.asarray(pic).astype(float)
        hi, lo = a[..., :3].max(-1), a[..., :3].min(-1)
        white = np.clip((hi - 120) / 60, 0, 1) * np.clip((95 - (hi - lo)) / 40, 0, 1)
        a[..., :3] *= 1 - white[..., None] * (1 - np.array(cell['tint']))
        pic = image(a)
    n = {'card': 96, 'disc': 88}.get(f['kind'], f.get('size', 88))
    lay = Image.new('RGBA', (n, n))
    x, y = round((n - pic.width) / 2 + cell.get('dx', 0)), round((n - pic.height) / 2 + cell.get('dy', 0))
    big = Image.new('RGBA', (n * 3, n * 3))
    big.alpha_composite(pic, (n + x, n + y))
    lay.alpha_composite(big.crop((n, n, 2 * n, 2 * n)))
    if f['kind'] == 'free':
        return lay
    if f['kind'] == 'card':     # the object never covers the rim of the card
        clip = Image.new('L', (96, 96))
        ImageDraw.Draw(clip).rounded_rectangle((6, 6, 89, 89), 4, fill=255)
        lay.putalpha(Image.fromarray(np.minimum(np.asarray(lay.getchannel('A')), np.asarray(clip))))
        out = image(card(cell.get('card', f['card'])))
    else:
        out = image(disc(cell.get('disc', f['disc'])))
    out.alpha_composite(lay)
    return out


def numbers(im, f):
    """The object with the card taken off: width, height, share of the icon %, outline (dark pixels from the edge inward),
    inner lines (mean edge strength deeper than 4 px x 100), dark 10 %, median chroma, cold share % (cyan to blue). Compared with the originals."""
    a = np.asarray(im).astype(float)
    if f['kind'] in ('skill', 'disc'):
        return None
    if a[8:-8, 8:-8, 3].min() < 128:        # transparent picture
        m = np.pad(a[..., 3] > 128, 1)
        a = np.pad(a, ((1, 1), (1, 1), (0, 0)))
    else:
        back = min((card(c) for c in ('nam', 'nu', 'vukhi', 'tim', 'xam', 'canh')), key=lambda b: np.abs(a - b)[2:5, 12:-12].mean())
        m = np.abs(a - back)[..., :3].max(-1) > 26
        m[:7] = m[-7:] = m[:, :7] = m[:, -7:] = False
        m = nd.binary_fill_holes(nd.binary_opening(m))
        lab, n = nd.label(m)
        if n:
            size = nd.sum(m, lab, range(1, n + 1))
            m = np.isin(lab, 1 + np.where(size > 25)[0])
    if m.sum() < 20:
        return None
    ys, xs = np.where(m)
    mx = a[..., :3].max(-1)
    L, x, y = color.rgb2lab(a[m][None, :, :3] / 255)[0].T
    c, h = np.hypot(x, y), np.degrees(np.arctan2(y, x)) % 360
    cold = (c > 15) & (L > 22) & (h > 170) & (h < 310)
    light = a[..., :3] @ [0.299, 0.587, 0.114] / 255
    d = nd.distance_transform_edt(m)
    ring = [np.median(light[(d > k) & (d <= k + 1)]) if ((d > k) & (d <= k + 1)).any() else 1 for k in range(6)]
    edge = float(np.sum([max(0, min(1, (0.5 - v) / 0.25)) for v in ring[:4]]))
    deep = m & (d > 4)
    lines = (np.abs(nd.sobel(light, 0)) + np.abs(nd.sobel(light, 1)))[deep].mean() * 100 if deep.any() else 0
    return (xs.max() - xs.min() + 1, ys.max() - ys.min() + 1, round(m.mean() * 100), round(edge, 1), round(lines),
            round(np.percentile(mx[m], 10) / 255, 2), round(float(np.median(c))), round(100 * cold.mean()))


def cut(job, runs):
    j, f = spec(job)
    d = HERE / 'out' / job
    d.mkdir(parents=True, exist_ok=True)
    refs = [original(r) for r in f['refs'][:6]]
    rows = [('gốc', refs)]
    for run in runs:
        row = []
        for i, (pic, cell) in enumerate(zip(pieces(job, run), j['cells']), 1):
            if pic is None:
                print('run', run, 'cell', i, 'is empty')
                row.append(None)
                continue
            im = build(pic, cell, f)
            im.save(d / f'{run}_{i}.png')
            row.append(im)
        rows.append((f'lần {run}', row))
    med = [numbers(r, f) for r in refs]
    if all(med):
        show = lambda name, v: print(f'{name:9}', *(f'{float(x):7.4g}' for x in v))
        print(f'{"":9}', *(f'{t:>7}' for t in ('rộng', 'cao', '%ô', 'viền', 'nét', 'tối', 'rực', 'lạnh')))
        show('gốc', np.median(np.array(med), 0))
        for name, row in rows[1:]:
            for i, im in enumerate(row, 1):
                if im:
                    show(f'{name}.{i}', numbers(im, f) or ())
    # board: 3x without smoothing (a smoothed blow-up looks blurrier than the game), then the real size in one line
    n, W = 300, 6
    B = Image.new('RGB', (W * n + 12, sum(34 + n for _ in rows) + 260), (78, 62, 50) if f['kind'] == 'card' else (70, 130, 96))
    dr = ImageDraw.Draw(B)
    y = 0
    for name, row in rows:
        for i, im in enumerate(row):
            if im is None:
                continue
            k = (n - 12) // max(im.size)
            big = im.resize((im.width * max(k, 1), im.height * max(k, 1)), Image.NEAREST)
            dr.text((i * n + 10, y + 4), name if name == 'gốc' else f'{name} · {i + 1}. {j["cells"][i]["name"]}'[:26], fill=(255, 224, 140), font=FONT(18))
            B.paste(big, (i * n + 6 + (n - 12 - big.width) // 2, y + 30), big)
        y += 34 + n
    dr.text((10, y), 'Cỡ thật trong game', fill=(255, 224, 140), font=FONT(18))
    line = [im for _, row in rows for im in row if im]
    dr.rectangle((0, y + 140, B.width, B.height), fill=(244, 248, 254))      # the light blue-white of the windows and the menu
    for top in (y + 30, y + 150):
        x = 10
        for im in line:
            B.paste(im, (x, top), im)
            x += im.width + 4
    B.save(d / 'board.png', dpi=(144, 144))
    print(d / 'board.png')


def meta_from(src, dst, seed):
    g = hashlib.md5(seed.encode()).hexdigest()
    dst.write_text(re.sub(r'^guid: .*$', f'guid: {g}', src.read_text(), flags=re.M))
    return g


def install(job, run, n, target):
    src = HERE / 'out' / job / f'{run}_{n}.png'
    assets = ROOT / 'games/Assets/GameAssets'
    size = Image.open(src).size
    want = (96, 96) if target == 'item' else (84, 84) if target.startswith('skill:') else None
    if want is None and (assets / f'{target}.png').exists():
        want = Image.open(assets / f'{target}.png').size
    assert want in (None, size), f'{src} is {size}, {target} needs {want}: wrong family or "size" in the job'
    if target == 'item':
        num = 1 + max(int(p.stem[1:]) for p in (assets / 'items').glob('i*.png'))
        dst = assets / 'items' / f'i{num}.png'
        shutil.copy(src, dst)
        meta_from(assets / f'items/i{num - 1}.png.meta', Path(f'{dst}.meta'), f'cllt-icon-art-{dst.name}')
        webp = ROOT / f'data/icons/i{num}.webp'
        subprocess.run(['cwebp', '-quiet', '-q', '90', '-alpha_q', '100', str(dst), '-o', str(webp)], check=True)
        print(f'{dst}\n{webp}\nNext: set "icon": {num} on the item in data/items.json, then npm run export:items')
        return
    if target.startswith('skill:'):
        _, k, i = target.split(':')
        assert k in '124' and 0 <= int(i) <= 8
        pic = np.asarray(Image.open(src).convert('RGBA'))
        mean = np.round(pic[..., :3].astype(float).mean(-1)).astype(np.uint8)
        for name, cell in ((f'skill{k}', pic), (f'skill{k}grey', np.dstack([mean, mean, mean, pic[..., 3]]))):
            p = assets / f'skills/{name}.png'
            strip = np.asarray(Image.open(p).convert('RGBA')).copy()
            strip[:, int(i) * 84:int(i) * 84 + 84] = cell
            Image.fromarray(strip).save(p)
            print(p, 'cell', i)
        return
    dst = assets / f'{target}.png'
    if dst.exists():        # a redraw keeps its .meta and its key
        shutil.copy(src, dst)
        print(dst, 'replaced, .meta and key kept')
        return
    shutil.copy(src, dst)
    g = meta_from(assets / 'ui/btn_mail.png.meta', Path(f'{dst}.meta'), f'cllt-icon-art-{target}')
    art = ROOT / 'games/Assets/Games/Content/HudArt.asset'
    s = art.read_text()
    assert f'key: {target}\n' not in s
    s = s.replace('  sprites:\n', f'  sprites:\n  - key: {target}\n    sprite: {{fileID: 21300000, guid: {g}, type: 3}}\n', 1)
    art.write_text(s)
    print(f'{dst}\nHudArt.asset: key {target}\nNext: name the key in a Specs class and draw it with UiKit.Img')


if __name__ == '__main__':
    cmd, *a = sys.argv[1:] or ['help']
    if cmd == 'new':
        new(*a)
    elif cmd == 'prep':
        prep(*a)
    elif cmd == 'cut':
        cut(a[0], a[1:])
    elif cmd == 'install':
        install(*a)
    else:
        print(__doc__, '\nfamilies:', ', '.join(F))
