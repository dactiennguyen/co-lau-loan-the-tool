"""Vẽ một quái mới từ đầu tới tấm, theo khuôn (docs/remake/mob-art.md mục 3; skill mob-art). Mỗi quái một thư mục ai/<khoá>,
khai báo trong ai/<bộ>.py (SPECS: n, base, name, desc, trail). Các bước:

  python3 mob_job.py stand <bộ> <khoá>      ai/<khoá>/stand_in.png + stand_lay.json + stand_prompt.txt  (dáng đứng khuôn ×3)
     -> codex: stand_in.png -> stand_out.png
     hoặc dải mẫu (quái mới hẳn, không sửa đè khuôn; SPECS có refs, h): `stand` (cho bố cục), rồi
  python3 mob_job.py strip <bộ> <khoá>      ai/<khoá>/strip_in.png + strip_lay.json + strip_prompt.txt (3 quái gốc + ô trống)
     -> codex: strip_in.png -> stand_out.png (trong thư mục chạy)
     hoặc quái giống một NPC đã duyệt (SPECS có npc, pose, line, h): `stand`, rồi
  python3 mob_job.py npcstrip <bộ> <khoá>   ai/<khoá>/strip_in.png: NPC đứng, chân dung NPC, khuôn tô xám (dáng), ô trống
  python3 mob_job.py stripcut <bộ> <khoá> <ảnh Codex>   ô 4 -> ai/<khoá>/stand_out.png theo bố cục `stand`
  python3 mob_job.py detail <bộ> <khoá>     (tuỳ chọn, SPECS có detail) stand_plain.png + detail_prompt.txt
     -> codex: stand_plain.png -> stand_out.png (thêm chi tiết, giữ hình)
  python3 mob_job.py standcut <bộ> <khoá>   stand.png (cắt + hậu kỳ như mọi khung) + in số đo
  python3 mob_job.py grids <bộ> <khoá>      battle_in/walk_in .png/.json + prompt_battle/prompt_walk.txt (ô 1 = stand.png)
     -> codex: battle_in.png -> codex_battle.png, walk_in.png -> codex_walk.png
  python3 mob_job.py build <bộ> <khoá> [n] [thư mục]   tấm trận + tấm đi bộ + .fx, bảng số đo (mặc định n của SPECS, ai/<khoá>/out)

Dáng cần vẽ lấy thẳng từ .fx của khuôn: mỗi khung khác nhau của động tác 1–4 là một ô; bước đứng sau bước 0 là `breathe`;
khung trùng (ngã = đau, ngã = đứng) dùng lại. Đi bộ: 8 dáng then chốt rải đều vòng của khuôn, bước i dùng dáng gần nhất trước nó."""
import importlib
import colorsys
import json
import sys
from pathlib import Path

from PIL import Image, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import mob_build as B  # noqa: E402
import mob_sheets as M  # noqa: E402
import shadow_key  # noqa: E402

WALK_KEYS = 8


def pad_for(base):
    """Lề ô lưới cho khuôn: khung khuôn thò ra ngoài hộp động tác bao nhiêu (cáo 100350: 50, gấu 100290: 100) + 16,
    ít nhất B.PAD. Lề thiếu thì Codex thấy khuôn bị cắt và vẽ quái mới bị cắt theo."""
    worst = 0
    for walk in (False, True):
        _, fx = M.load(base, walk)
        for a in fx['acts'][:5]:
            for st in a['steps']:
                for fi, dx, dy in st:
                    _, _, w, h = fx['frames'][fi]
                    worst = max(worst, -dx, -dy, dx + w - a['w'], dy + h - a['h'])
    return max(B.PAD, worst + 16)


def pose_pad(im, fx, a, s, pad):
    """Như mob_sheets.pose nhưng không kẹp dx, dy âm: ảnh cỡ hộp + 2·pad, gốc hộp ở (pad, pad)."""
    act = fx['acts'][a]
    c = Image.new('RGBA', (act['w'] + 2 * pad, act['h'] + 2 * pad), (0, 0, 0, 0))
    for fi, dx, dy in act['steps'][s]:
        x, y, w, h = fx['frames'][fi]
        c.alpha_composite(im.crop((x, y, x + w, y + h)), (dx + pad, dy + pad))
    return c


def box(img, pad):
    """Phần trong hộp của ảnh có lề pad (cho base_shadow)."""
    return img.crop((pad, pad, img.width - pad, img.height - pad))


def repad(img, old, new):
    out = Image.new('RGBA', (img.width + 2 * (new - old), img.height + 2 * (new - old)), (0, 0, 0, 0))
    out.alpha_composite(img, (new - old, new - old))
    return out


def spec(bundle, key):
    mod = importlib.import_module(f'ai.{bundle}')
    s = dict(mod.SPECS[key])
    s['dir'] = HERE / 'ai' / key
    s['dir'].mkdir(parents=True, exist_ok=True)
    return s


def battle_plan(base):
    """[(động tác, bước)] các ô cần vẽ (ô 0 = đứng bước 0) và bản đồ mọi bước -> ('cell', i) hay ('breathe', px)."""
    im, fx = M.load(base)
    acts = fx['acts'][:5]
    key = lambda a, s: tuple(p[0] for p in acts[a]['steps'][s])
    cells = [(0, 0)]
    seen = {key(0, 0): 0}
    steps = {}
    n0 = len(acts[0]['steps'])
    for s in range(n0):
        steps[(0, s)] = ('cell', 0) if s == 0 or key(0, s) == key(0, 0) else ('breathe', max(1, round(2 * s / max(1, n0 - 1))))
    stand_keys = {key(0, s): (0, s) for s in range(n0)}
    for a in range(1, len(acts)):
        for s in range(len(acts[a]['steps'])):
            k = key(a, s)
            if k in stand_keys:
                steps[(a, s)] = steps[stand_keys[k]]
                continue
            comp = [c for c in seen if len(c) > 1 and len(k) == 1 and k[0] in c]
            if comp:
                # khung đơn đã có trong một khung ghép (dơi 100230: lao tới = 4 bóng dơi 4,5,6,7 cạnh nhau, rồi 5, 6, 7 đứng
                # riêng): tách từ hình Codex vẽ của khung ghép, không cho Codex vẽ riêng (ô rộng 660 px chỉ có một con dơi
                # nhỏ: Codex bỏ trống cả 3 ô, hai lần chạy)
                steps[(a, s)] = ('sub', (seen[comp[0]], k[0], a, s))
                continue
            if k not in seen:
                seen[k] = len(cells)
                cells.append((a, s))
            steps[(a, s)] = ('cell', seen[k])
    return cells, steps


def walk_plan(base, nkeys=WALK_KEYS):
    _, wfx = M.load(base, walk=True)
    n = len(wfx['acts'][0]['steps'])
    keys = sorted({round(i * n / nkeys) % n for i in range(nkeys)})
    # mỗi bước dùng key liền trước hay liền sau, cái nào bóng hình (alpha trong hộp động tác) giống bước đó của khuôn hơn.
    # Trước 06/12 luôn lấy key liền trước: Đào Tiên nhảy (100050) lên đỉnh muộn 2 bước so với khuôn
    import preview as PV
    wim = M.load(base, walk=True)[0]
    sil = [PV.frame(wim, wfx, 0, i).getchannel('A').point(lambda v: 255 if v > 128 else 0) for i in range(n)]
    def diff(i, k):
        from PIL import ImageChops
        return sum(ImageChops.difference(sil[i], sil[k]).histogram()[255:])
    use = []
    for i in range(n):
        prev = max(j for j, k in enumerate(keys) if k <= i)
        nxt = (prev + 1) % len(keys)
        if use and use[-1] == nxt:                  # đã sang key sau thì không quay lại (Thiên Đăng 2, 1, 2 giật)
            use.append(nxt)
        else:
            use.append(prev if i == keys[prev] or diff(i, keys[prev]) <= diff(i, keys[nxt]) else nxt)
    return keys, use


def place(stand, target):
    """Hình đứng (cỡ hộp trận + lề) đặt vào ô cỡ `target` (cỡ hộp đi bộ + lề): đáy và tâm ngang theo hình khuôn trong ô."""
    fig = stand.crop(stand.getbbox())
    bb = target.getbbox()
    out = Image.new('RGBA', target.size, (0, 0, 0, 0))
    out.alpha_composite(fig, ((bb[0] + bb[2]) // 2 - fig.width // 2, bb[3] - fig.height))
    return out


ACTION_TEXT = {
    1: 'attack',
    2: 'dash forward to the left, body leaning forward, eyes WIDE OPEN and fierce (not closed, not "><": only the hurt '
       'pose has closed eyes), the shadow stays on the ground below',
    3: 'hurt: flinches backward with a comic pain face, eyes squeezed shut as "><" shapes, mouth open, a small sweat drop',
    4: 'knocked out: dizzy, eyes as spirals or "x x", slumping',
}


def battle_text(base, cells, trail, over=None):
    """over = {(động tác, bước): chữ} thay chữ mặc định (`cell_text` trong SPECS): chữ mặc định cho vệt chém ở bước cuối,
    nhưng nhịp đòn của khuôn 101050 là [3, 3, 0, 0, 1, 1, 2, 2]: vệt chém ở bước 0, bước 3 là dáng giơ đao."""
    _, fx = M.load(base)
    out = []
    for i, (a, s) in enumerate(cells):
        if i == 0:
            out.append(f'{i + 1}. Finished character, standing (keep exactly).')
            continue
        if over and (a, s) in over:
            t = over[(a, s)].format(trail=trail)
        elif a == 1:
            n = len(fx['acts'][1]['steps'])
            last = s == n - 1
            t = (f'attack step {s + 1} of {n}' + (': the strike itself; where the placeholder has a slash or effect trail, draw '
                 f'the same size and shape of trail in {trail}, fading to transparent at its tail' if last else
                 ': wind-up, the weapon or claws raised ready to strike, determined face'))
        else:
            t = ACTION_TEXT[a]
        k = len(fx['acts'][a]['steps'][s])
        if k > 1:                                   # khung ghép (dơi 100230): mỗi bóng sau này được tách thành một khung
            t += (f'. The placeholder shows {k} copies side by side (an afterimage trail): draw {k} complete copies of the '
                  'character in exactly those places, the same size as the placeholders, each with its own shadow')
        out.append(f'{i + 1}. {t[0].upper() + t[1:]}. Copy the placeholder pose exactly.')
    return out


def with_style(text, s):
    """Thay đoạn STYLE chung (skill art-style) bằng `style` riêng của bộ nếu có. Bộ M31: câu chung đòi "gold filigree ...
    cloud swirls" nên Codex rải xoắn vàng, huy hiệu khắp thân; chủ game chê "hơi AI", cần ít mảng to như bộ M30."""
    if not s.get('style'):
        return text
    i, j = text.index('STYLE:'), text.index('flame, ice).') + len('flame, ice).')
    return text[:i] + s['style'] + text[j:]


def walk2_keys(base):
    """16 dáng đi = 8 dáng lưới 1 (giữ nguyên) + 8 dáng xen giữa ở lưới 2 (walk2_*). Boss lang thang 18/12: astra chê 8 dáng cho
    24 bước của khuôn (khuôn 24 dáng khác nhau) đi giật."""
    k8, k16 = walk_plan(base)[0], walk_plan(base, 16)[0]
    assert set(k8) <= set(k16), (k8, k16)
    return k16, [k for k in k16 if k not in k8]


def cmd_grids2(s):
    pad = pad_for(s['base'])
    stand = Image.open(s['dir'] / 'stand.png')
    wim, wfx = M.load(s['base'], walk=True)
    _, extra = walk2_keys(s['base'])
    wposes = [pose_pad(wim, wfx, 0, k, pad) for k in extra]
    g, lay = B.grid([place(stand, wposes[0])] + wposes, 3, padded=True, pad=pad)
    g.save(s['dir'] / 'walk2_in.png')
    json.dump(lay, open(s['dir'] / 'walk2_lay.json', 'w'))
    lines = ['1. Finished character, standing (keep exactly).'] + [f'{i + 2}. Walk frame {i + 1}.' for i in range(len(extra))]
    (s['dir'] / 'prompt_walk2.txt').write_text(prompt(s, 'walk', lines))


def prompt(s, kind, lines=None):
    head = with_style((HERE / 'prompts' / 'common.txt').read_text().format(name=s['prompt_name'], desc=s['desc']), s)
    if kind == 'stand':
        return with_style((HERE / 'prompts' / 'stand.txt').read_text().format(name=s['prompt_name'], desc=s['desc']), s)
    if s.get('grid_note'):                  # chữ riêng của con cho lưới (Vệ Xích Hóa Ma: tím phải lệch xanh, không magenta)
        head += '\n\n' + s['grid_note']
    body = '\n'.join(lines)
    if kind == 'walk':
        body += ('\nCells 2 onward are frames of one walk cycle to the left: copy each placeholder\'s leg (and wing or tail) '
                 'position exactly; the head, body markings, clothes and weapon look identical from frame to frame, only '
                 'moving up and down slightly with the step.')
    return head + '\n\nTHE CELLS, left to right, top to bottom:\n' + body + '\nAny cell after these: plain magenta, empty.\n'


def cmd_stand(s):
    im, fx = M.load(s['base'])
    pad = pad_for(s['base'])
    g, lay = B.grid([pose_pad(im, fx, 0, 0, pad)], 1, scale=3, padded=True, pad=pad)
    g.save(s['dir'] / 'stand_in.png')
    json.dump(lay, open(s['dir'] / 'stand_lay.json', 'w'))
    (s['dir'] / 'stand_prompt.txt').write_text(prompt(s, 'stand'))


def cmd_detail(s):
    """Lượt thêm chi tiết (M31 bản 3): Codex sửa đè dáng đứng đã duyệt hình (stand_out.png -> stand_plain.png, chép một lần),
    giữ dáng, bóng, màu, mặt; chỉ thêm loại chi tiết cho phép (lớp sáng thứ hai, dải vàng ở mép thật, chất liệu riêng của
    con: SPECS `detail`)."""
    plain = s['dir'] / 'stand_plain.png'
    if not plain.exists():
        plain.write_bytes((s['dir'] / 'stand_out.png').read_bytes())
    t = (HERE / 'prompts' / 'stand_detail.txt').read_text().format(name=s['prompt_name'], detail=s['detail'])
    if s.get('grid_note'):
        t += '\n\n' + s['grid_note']
    (s['dir'] / 'detail_prompt.txt').write_text(t)


STRIP_CELL, STRIP_SCALE, STRIP_GROUND = 420, 2, 120     # dải mẫu: ô ×4 = 1680 × 1120 (3:2 như ảnh Codex ra)


def cmd_strip(s):
    """Dáng đứng kiểu dải mẫu (như design/npc-art, docs/remake/npc-art.md bản 2): ô 1–3 = dáng đứng của 3 quái gốc khác vai
    (`refs`) ×2 trên nền xanh lá, cùng đất; ô 4 trống, Codex vẽ quái MỚI vào đó (không sửa đè quái gốc nào). Người dùng 06/12:
    nhân vật mới, không sửa từ nhân vật cũ; sửa đè khuôn thì mặt, dáng thừa hưởng nhân vật cũ. Khuôn chỉ cho dáng các bước sau."""
    W, H = 4 * STRIP_CELL, 4 * STRIP_CELL * 2 // 3
    canvas = Image.new('RGBA', (W, H), (0, 255, 0, 255))
    for i, n in enumerate(s['refs']):
        im, fx = M.load(n)
        f = M.pose(im, fx, 0, 0)
        f = f.crop(f.getbbox())
        big = f.resize((f.width * STRIP_SCALE, f.height * STRIP_SCALE), Image.LANCZOS)
        canvas.alpha_composite(big, (i * STRIP_CELL + (STRIP_CELL - big.width) // 2, H - STRIP_GROUND - big.height))
    canvas.convert('RGB').save(s['dir'] / 'strip_in.png')
    json.dump(dict(size=(W, H), cell=(3 * STRIP_CELL, 0, STRIP_CELL, H), ground=H - STRIP_GROUND, refs=s['refs']),
              open(s['dir'] / 'strip_lay.json', 'w'))
    text = (HERE / 'prompts' / 'strip_stand.txt').read_text()
    text = text.replace('{name}', s['prompt_name']).replace('{desc}', s['desc']).replace('{tall}', s.get('tall', 'as tall as the references'))
    (s['dir'] / 'strip_prompt.txt').write_text(text)
    print(s['dir'] / 'strip_in.png', (W, H))


NPC_ART = HERE.parent / 'npc-art'
BGS = {'green': ((0, 255, 0), 'pure green #00FF00'), 'magenta': ((255, 0, 255), 'magenta #FF00FF')}


def grey_guide(f):
    """Quái khuôn thành hình xám nhạt (chỉ cho dáng, cỡ, đất): bỏ màu, kéo sáng về giữa để Codex không chép mặt, tóc, áo của
    nhân vật khuôn; bóng elip giữ đen đặc."""
    out = f.copy()
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            v = (r * 299 + g * 587 + b * 114) // 1000
            if r < 60 and g < 45 and b < 55 and y > out.height * 0.85:      # bóng
                px[x, y] = (35, 35, 35, a)
            else:
                v = 80 + v * 150 // 255
                px[x, y] = (v, v, v, a)
    return out


def cmd_npcstrip(s):
    """Dáng đứng quái tỷ thí giống một NPC đã duyệt (design/npc-art/ai/<npc>): ô 1 = NPC đứng, ô 2 = chân dung NPC (ai là
    nhân vật), ô 3 = dáng đứng khuôn ×2 tô xám (chỉ cho dáng, cỡ, đất), ô 4 trống. Người dùng 06/12: quái phải là đúng người
    của NPC nhưng theo kiểu quái; không sửa đè nhân vật khuôn (Lính Tân Trạch, Đội Trưởng Hà Bá)."""
    key = s.get('strip_key', 'green')
    bg, bgname = BGS[key]
    W, H = 4 * STRIP_CELL, 4 * STRIP_CELL * 2 // 3
    canvas = Image.new('RGBA', (W, H), bg + (255,))
    ground = H - STRIP_GROUND
    im, fx = M.load(s['base'])
    f = M.pose(im, fx, 0, 0)
    f = f.crop(f.getbbox())
    guide = grey_guide(f.resize((f.width * STRIP_SCALE, f.height * STRIP_SCALE), Image.LANCZOS))
    nd = NPC_ART / 'ai' / s['npc']
    st = Image.open(nd / 'stand_hi.png').convert('RGBA')               # ×3 tấm NPC
    k = STRIP_SCALE / 3
    st = st.resize((round(st.width * k), round(st.height * k)), Image.LANCZOS)
    pt = Image.open(nd / 'portrait_hi.png').convert('RGBA')
    kp = min((STRIP_CELL - 20) / pt.width, 520 / pt.height)
    pt = pt.resize((round(pt.width * kp), round(pt.height * kp)), Image.LANCZOS)
    canvas.alpha_composite(st, ((STRIP_CELL - st.width) // 2, ground - st.height))
    canvas.alpha_composite(pt, (STRIP_CELL + (STRIP_CELL - pt.width) // 2, ground - pt.height))
    canvas.alpha_composite(guide, (2 * STRIP_CELL + (STRIP_CELL - guide.width) // 2, ground - guide.height))
    canvas.convert('RGB').save(s['dir'] / 'strip_in.png')
    json.dump(dict(size=(W, H), cell=(3 * STRIP_CELL, 0, STRIP_CELL, H), ground=ground, npc=s['npc'], base=s['base'],
                   key=key), open(s['dir'] / 'strip_lay.json', 'w'))
    text = (HERE / 'prompts' / 'npc_mob_stand.txt').read_text()
    for a, b in (('{bgname}', bgname), ('{name}', s['prompt_name']), ('{desc}', s['desc']), ('{pose}', s['pose']),
                 ('{line}', s['line']), ('{tall}', s.get('tall', 'as tall as the grey pose guide'))):
        text = text.replace(a, b)
    (s['dir'] / 'strip_prompt.txt').write_text(text)
    print(s['dir'] / 'strip_in.png', (W, H))


def cmd_stripcut(s, codex_png):
    """Ô 4 của ảnh Codex (dải mẫu) -> stand_out.png theo bố cục `stand` (khung đứng khuôn ×3 trên magenta), để `standcut` chạy
    như mọi con: cao cả hình (cả bóng Codex) = `h` px tấm, tâm bóng Codex đặt trên tâm bóng khuôn, đáy bóng ở đáy hộp."""
    sys.path.insert(0, str(HERE.parent / 'npc-art'))
    import npc_art as N
    lay = json.load(open(s['dir'] / 'strip_lay.json'))
    # mẫu ô 3 (bóng, mũ) hay dính liền với vũ khí chồm sang: tô xanh đúng chỗ mẫu ô 3 của strip_in (nở 4 px) trước khi cắt
    key = lay.get('key', 'green')                    # npcstrip: nền magenta cho NPC xanh ngọc (Lính Thiên Môn)
    bg = BGS[key][0]
    src = Image.open(codex_png).convert('RGB')
    ref = Image.open(s['dir'] / 'strip_in.png').convert('RGB')
    rp = ref.load()
    m = Image.new('L', ref.size, 0)
    mp = m.load()
    for y in range(ref.height):
        for x in range(lay['cell'][0]):
            if max(abs(c - d) for c, d in zip(rp[x, y], bg)) > 60:
                mp[x, y] = 255
    m = m.resize(src.size, Image.NEAREST).filter(ImageFilter.MaxFilter(9))
    src.paste(bg, (0, 0), m)
    codex_png = s['dir'] / 'strip_masked.png'
    src.save(codex_png)
    fig, fx, _ = N.cut_cell(dict(key=key), codex_png, lay)
    k = s['h'] * 3 / fig.height
    fig = fig.resize((round(fig.width * k), round(fig.height * k)), Image.LANCZOS)
    slay = json.load(open(s['dir'] / 'stand_lay.json'))
    W, H = slay['size']
    bx, by, bw, bh = slay['cells'][0]['box']
    im, bfx = M.load(s['base'])
    pad = slay.get('pad', B.PAD)
    base0 = box(pose_pad(im, bfx, 0, 0, pad), pad)
    sb = B.base_shadow(base0, s.get('shadow_runs', False))[0].getbbox()
    # tâm bóng Codex: dải tối dài nhất ở 8 hàng đáy (mép dưới elip, dưới chân). Trước: giữa điểm tối trái nhất và phải nhất ở
    # 4 % hàng đáy, nhưng chùy đen / giày đen chạm đất (Phó Tướng Hắc Sơn) kéo tâm sang trái, hình lệch phải khỏi bóng khuôn
    px = fig.load()
    cs = []
    for y in range(fig.height - 8, fig.height):
        best, cur = None, None
        for x in range(fig.width):
            if px[x, y][3] > 200 and max(px[x, y][:3]) < 90:
                cur = (cur[0], x) if cur else (x, x)
                if best is None or cur[1] - cur[0] > best[1] - best[0]:
                    best = cur
            else:
                cur = None
        if best and best[1] - best[0] >= 20:
            cs.append((best[0] + best[1]) / 2)
    cx = sum(cs) / len(cs) if cs else fig.width / 2
    canvas = Image.new('RGBA', (W * 3, H * 3), (255, 0, 255, 255))
    canvas.alpha_composite(fig, (round((bx + (sb[0] + sb[2]) / 2) * 3 - cx), (by + bh) * 3 - fig.height))
    canvas.convert('RGB').save(s['dir'] / 'stand_out.png')
    print(f"{s['key']}: hình Codex {fig.width // 3}×{fig.height // 3} px tấm (k {k:.2f}, ảnh ra/vào {fx:.2f}) -> stand_out.png")


def cut_kw(s):
    """Tuỳ chọn cắt riêng của con (xem mob_build.cut): key_edges, shadow_runs, dark_body, no_green, ink_edges, full_key,
    shadow_near, ell_grow, keep_ink, sink."""
    kw = {k: s[k] for k in ('key_edges', 'shadow_runs', 'dark_body', 'no_green', 'ink_edges', 'full_key', 'shadow_near', 'ell_grow', 'keep_ink', 'sink', 'own_shadow', 'ink_hue', 'crumbs', 'shadow_h', 'matte', 'hue', 'bleed', 'shadow_band', 'navy', 'shadow_floor', 'white', 'soft_ink', 'shadow_out') if k in s}
    if s.get('raw_tone'):                             # màu đã duyệt: không ngả xanh lá sang rêu (da Dạ Xoa bị xỉn)
        kw['greens'] = False
    return kw


def clean_of(s, which):
    """tấm Codex đã xoá bóng (`codex_<which>_ns.png`, prompt `prompt_noshadow.txt`), không có thì None"""
    for p in (s['dir'] / f'codex_{which}_ns_nan.png', s['dir'] / f'codex_{which}_ns.png'):
        if p.exists():
            return p
    return None


def ells_of(s, which):
    """elip bóng từng ô đo sẵn (`shadow_ells.json`)"""
    p = s['dir'] / 'shadow_ells.json'
    return json.load(open(p))[which] if p.exists() else None


def tone_of(s):
    f = s['dir'] / 'tone.json'
    return tuple(json.load(open(f))) if f.exists() else (1.0, 1.0)


def cmd_standcut(s):
    """Cắt dáng đứng; nếu thân lệch khoảng đích thì tính một đường cong màu (tone.json), dùng y cho mọi khung sau."""
    im, fx = M.load(s['base'])
    lay = json.load(open(s['dir'] / 'stand_lay.json'))
    pad = lay.get('pad', B.PAD)
    args = (key_shadow(s, 'stand', s['dir'] / 'stand_out.png', lay), lay, [box(pose_pad(im, fx, 0, 0, pad), pad)])
    kw = cut_kw(s)
    st = B.cut(*args, **kw)[0]
    m0 = B.measure_img(st.crop(st.getbbox()))
    tone = B.adjust_for(m0) if not s.get('raw_tone') else (1.0, 1.0)
    if s.get('fill_v') and m0['fill_v'] < 0.56:
        # con mặc giáp đen (Phó Tướng Hắc Sơn: NPC thân V 0,22): kéo V thân về 0,58 làm giáp đen thành xám nhạt; quái gốc tối
        # có thân V 0,25 (báo đen 100600), 0,42 (100780), 0,45 (ma cà rồng 100750) -> đích riêng
        import math
        tone = list(tone)
        tone[1] = round(math.log(s['fill_v']) / math.log(m0['fill_v']), 3) if m0['fill_v'] < s['fill_v'] else 1.0
        tone = tuple(tone)
    if s.get('keep_sat'):
        # con gần như toàn đỏ + đen (Vệ Xích Hóa Ma): S thân trung bình cao vì bảng màu, không phải vì tô gắt. Đỏ gốc 101050 /
        # 101060 có S trung vị 0.96-0.99; kéo S thân về SOFT_S làm tóc đỏ thành hồng cá hồi -> giữ S, chỉ sửa V.
        tone = [1.0] + list(tone[1:3])
    if tuple(tone) != (1.0, 1.0):
        st = B.cut(*args, tone=tone, **kw)[0]
        s2 = B.measure_img(st.crop(st.getbbox()))['fill_s']
        if s2 > B.SOFT_S + 0.02 and not s.get('keep_sat'):            # nét tối giữ S (adjust) nên lần đầu còn dư: nhân thêm một lần
            tone = [round(tone[0] * B.SOFT_S / s2, 3)] + list(tone[1:])
            st = B.cut(*args, tone=tone, **kw)[0]
    json.dump(tone, open(s['dir'] / 'tone.json', 'w'))
    st = repad(st, pad, pad_for(s['base']))
    st.save(s['dir'] / 'stand.png')
    print('tone', tone)
    B.report([(s['key'], st.crop(st.getbbox()))])


def cmd_grids(s):
    im, fx = M.load(s['base'])
    pad = pad_for(s['base'])
    stand = Image.open(s['dir'] / 'stand.png')
    assert stand.width == fx['acts'][0]['w'] + 2 * pad, 'stand.png có lề cũ: chạy lại standcut'
    cells, _ = battle_plan(s['base'])
    imgs = [stand] + [pose_pad(im, fx, a, st, pad) for a, st in cells[1:]]
    g, lay = B.grid(imgs, 3, padded=True, pad=pad)
    if not 0.6 < g.width / g.height < 2.2:
        # ô quá rộng (dơi 100230: khung lao tới ghép 4 bóng, hộp 660 px) -> lưới 3,4:1; Codex chỉ vẽ khổ gần 3:2 nên cắt mất
        # hàng cuối (Thiên Đăng: 3 ô trống cả hai lượt). Chọn số cột cho tỉ lệ gần 1,5 nhất.
        g, lay = min((B.grid(imgs, c, padded=True, pad=pad) for c in range(1, 5)),
                     key=lambda gl: abs(gl[0].width / gl[0].height - 1.5))
    g.save(s['dir'] / 'battle_in.png')
    json.dump(lay, open(s['dir'] / 'battle_lay.json', 'w'))
    (s['dir'] / 'prompt_battle.txt').write_text(prompt(s, 'battle', battle_text(s['base'], cells, s['trail'], s.get('cell_text'))))
    wim, wfx = M.load(s['base'], walk=True)
    keys, _ = walk_plan(s['base'])
    wposes = [pose_pad(wim, wfx, 0, k, pad) for k in keys]
    imgs = [place(stand, wposes[0])] + wposes
    g, lay = B.grid(imgs, 3, padded=True, pad=pad)
    g.save(s['dir'] / 'walk_in.png')
    json.dump(lay, open(s['dir'] / 'walk_lay.json', 'w'))
    lines = ['1. Finished character, standing (keep exactly).'] + [f'{i + 2}. Walk frame {i + 1}.' for i in range(len(keys))]
    (s['dir'] / 'prompt_walk.txt').write_text(prompt(s, 'walk', lines))


def no_calm(kw):
    """bỏ các mục `hue` hạ độ rực khi đo tông: không thì phép khớp S với dáng đứng bơm bù lại đúng phần vừa hạ (Hắc Viêm Ma ×1,4)"""
    if kw.get('hue'):
        kw = {**kw, 'hue': [h for h in kw['hue'] if h[2] or h[3] < 0.5]}
    return kw


def tone_to_stand(s, png, lay, base0, walk_bases=None):
    """Đường cong màu cho một lưới: đo ô 0 (dáng đứng Codex vẽ lại) chưa chỉnh, kéo về số đo của stand.png đã duyệt. Mỗi
    lượt Codex sáng tối khác nhau một chút; so với cùng một dáng đứng thì tấm trận và tấm đi bộ cùng màu."""
    import math
    if s.get('raw_tone'):
        # màu Codex tô đã duyệt (quái M34, 31/12): giữ y nguyên. Kéo về số đo dáng đứng thì khung đi Cá Nóc đỏ hơn khung đánh
        return (1.0, 1.0)
    if s.get('grid_tone'):
        # đường cong đặt tay: thân tối ít màu + bụng vàng làm số đo S lệch (Vạn Độc Xà Vương: S ×1,33 biến xám than thành chàm tím)
        return tuple(s['grid_tone'])
    st = Image.open(s['dir'] / 'stand.png')
    ref = B.measure_img(st.crop(st.getbbox()))
    if walk_bases:
        # lưới đi bộ: ô 0 là dáng đứng Codex giữ nguyên, các ô đi vẽ lại sáng hơn (Thiên Đăng: thân V 0,85 so 0,80) -> đo trung
        # vị các ô đi; lưới trận vẫn đo ô 0 (ô chém có vệt trắng, ô lao có vệt mờ làm lệch số đo)
        import statistics
        ms = [B.measure_img(c.crop(c.getbbox())) for c in B.cut(png, lay, walk_bases, **no_calm(cut_kw(s)))[1:]]
        r = dict(fill_s=statistics.median(m['fill_s'] for m in ms), fill_v=statistics.median(m['fill_v'] for m in ms))
    else:
        one = dict(lay, cells=lay['cells'][:1])
        c0 = B.cut(png, one, [base0], **no_calm(cut_kw(s)))[0]
        r = B.measure_img(c0.crop(c0.getbbox()))
    sm, g = round(ref['fill_s'] / r['fill_s'], 3), round(math.log(ref['fill_v']) / math.log(r['fill_v']), 3)
    vm = 1.0
    if g > 1.0:
        # cần tối đi: nhân vùng sáng (adjust v_mul) thay vì gamma; gamma 2,16 (Hồ Tiên: dáng đứng đã hạ sáng 0,84, Codex vẽ lại
        # sáng như cũ) làm màu trung V 0,5 -> 0,22: kiếm ngọc thành đen, Đào Tiên đi bộ gamma 1,99 viền/lá tối sì
        g, vm = 1.0, round(ref['fill_v'] / r['fill_v'], 3)
    tj = s['dir'] / 'tone.json'
    keep = tj.exists() and len(json.load(open(tj))) == 4                # dáng đứng giữ viền (keep_edge) thì lưới cũng giữ
    return (sm, g, vm, 1) if keep else (sm, g, vm) if vm != 1.0 else (sm, g)


def base_colours(base):
    im, fx = M.load(base)
    p = M.pose(im, fx, 0, 0)
    return B.measure_img(p.crop(p.getbbox()))['colours']


def codex_img(s, which, lay):
    """ảnh Codex của lưới `which` (battle/walk); nếu Codex đổi tỉ lệ khung thì nắn lại (B.fix_aspect) vào codex_<which>_nan.png."""
    p = s['dir'] / f'codex_{which}.png'
    fixed = B.fix_aspect(p, s['dir'] / f'{which}_in.png', lay)
    if fixed is not None:
        ns = s['dir'] / f'codex_{which}_ns.png'
        if ns.exists():                             # tấm xoá bóng nắn cùng số đo, không thì `cut` ép nó bẹp theo khung (Phán Quan đi bộ, 21/12)
            B.fix_aspect(p, s['dir'] / f'{which}_in.png', lay, paint=ns).save(s['dir'] / f'codex_{which}_ns_nan.png')
        p = s['dir'] / f'codex_{which}_nan.png'
        fixed.save(p)
    fit = s.get(f'{which}_fit') or s.get(f'{which}_scale')
    if fit:
        p = fit_cells(s, which, lay, p, fit)
    return key_shadow(s, which, p, lay)


def key_shadow(s, which, p, lay):
    """`shadow_out` trong SPECS: xoá bóng Codex vẽ, ghi số đo elip cạnh ảnh ra cho `cut` (shadow_key.py)."""
    if not s.get('shadow_out'):
        return p
    q = s['dir'] / f'codex_{which}_key.png'
    rim = s['shadow_out']
    shadow_key.shadow_key(p, q, lay, which, rim=2.2 if rim == 'rim' else 0 if rim is True else rim)
    return q


def _cell_height(im, cell, f):
    """Cao hình (gồm bóng) trong ô `cell` (toạ độ bố cục) của ảnh nền magenta phóng f, đơn vị bố cục."""
    x, y, w, h = cell
    c = im.crop((round(x * f), round(y * f), round((x + w) * f), round((y + h) * f))).convert('RGB')
    px = c.load()
    ys = [yy for yy in range(c.height) for xx in range(0, c.width, 2)
          if not (px[xx, yy][0] > 200 and px[xx, yy][1] < 80 and px[xx, yy][2] > 200)]
    return (max(ys) - min(ys) + 1) / f if ys else None


def fit_cells(s, which, lay, p, target):
    """`<which>_fit` = tỉ lệ cao đích của hình mới so với khuôn trong ô. Codex vẽ lưới đi bộ to hơn khuôn 5–13 % và mỗi ô
    một khác (Vệ Xích Hóa Ma: 1,05–1,13, lưới trận 1,00–1,05): từ ô 2 trở đi thu/phóng từng ô quanh điểm giữa đáy hình cho cao
    = target × cao khuôn (ô đó ở <which>_in.png), để đi bộ không to hơn đứng trận và không phập phồng.
    `<which>_scale`: một hệ số chung cho mọi ô, khi Codex vẽ đều cỡ sẵn (co từng ô theo cao dáng thì đầu to nhỏ theo bước)."""
    out = Image.open(p).convert('RGB')
    src = Image.open(s['dir'] / f'{which}_in.png').convert('RGB')
    fo, fi = out.width / lay['size'][0], src.width / lay['size'][0]
    ks = []
    for c in lay['cells'][1:]:
        ho, hi = _cell_height(out, c['cell'], fo), _cell_height(src, c['cell'], fi)
        if not ho or not hi:
            ks.append(None)
            continue
        k = s.get(f'{which}_scale') or target * hi / ho
        ks.append(round(k, 3))
        x, y, w, h = [round(v * fo) for v in c['cell']]
        part = out.crop((x, y, x + w, y + h))
        px = part.load()
        m = Image.new('L', part.size, 0)
        mp = m.load()
        for yy in range(h):
            for xx in range(w):
                r, g, b = px[xx, yy]
                if not (r > 200 and g < 80 and b > 200):
                    mp[xx, yy] = 255
        bb = m.getbbox()
        fig = part.crop(bb)
        fm = m.crop(bb)
        nw, nh = max(1, round(fig.width * k)), max(1, round(fig.height * k))
        fig, fm = fig.resize((nw, nh), Image.LANCZOS), fm.resize((nw, nh), Image.LANCZOS)
        cell = Image.new('RGB', (w, h), (255, 0, 255))
        cx = (bb[0] + bb[2]) / 2
        cell.paste(fig, (round(cx - nw / 2), bb[3] - nh), fm)
        out.paste(cell, (x, y))
    print(f'{which}_fit {target}: hệ số từng ô', ks)
    q = s['dir'] / f'codex_{which}_fit.png'
    out.save(q)
    return q


def sub_frame(fx, cells, cut, v, pad):
    """Một bóng (khung fi) của khung ghép đã cắt, đặt vào hộp của bước (a, s). Dải cột lấy từ giữa tâm bóng trước tới giữa
    tâm bóng sau (Codex vẽ to hơn khuôn: cắt đúng bề rộng khung khuôn thì xén cánh), gồm cả bóng đổ của nó."""
    ci, fi, a, s = v
    ca, cs = cells[ci]
    parts = fx['acts'][ca]['steps'][cs]
    cx = [pdx + fx['frames'][pf][2] / 2 for pf, pdx, _ in parts]
    k = next(n for n, p in enumerate(parts) if p[0] == fi)
    _, cdx, cdy = parts[k]
    src = cut[ci]
    lo = 0 if k == 0 else round((cx[k - 1] + cx[k]) / 2) + pad
    hi = src.width if k == len(parts) - 1 else round((cx[k] + cx[k + 1]) / 2) + pad
    strip = src.crop((lo, 0, hi, src.height))
    _, dx, dy = next(p for p in fx['acts'][a]['steps'][s] if p[0] == fi)
    act = fx['acts'][a]
    out = Image.new('RGBA', (act['w'] + 2 * pad, act['h'] + 2 * pad), (0, 0, 0, 0))
    out.paste(strip, (lo + dx - cdx, dy - cdy), strip)
    return out


def step_parts(fx, cells, v):
    """Khung (khóa trong `frames`) mà một bước dùng: khung ghép -> mỗi bóng một khung riêng như tấm gốc (một khung 625 px
    rộng hơn tấm 512 px nên bị cắt mất bóng cuối)."""
    if v[0] == 'cell':
        a, s = cells[v[1]]
        parts = fx['acts'][a]['steps'][s]
        if len(parts) > 1:
            return [('sub', (v[1], p[0], a, s)) for p in parts]
    return [v]


def sharpness(img):
    """Độ nét (docs/remake/mob-art.md 3.1): trung bình 10 % gradient Sobel mạnh nhất trên điểm đặc (alpha ≥ 250, cách nền
    1 px), trên độ sáng L."""
    a = img.getchannel('A').point(lambda v: 255 if v >= 250 else 0).filter(ImageFilter.MinFilter(3))
    L = img.convert('L')
    gx = L.filter(ImageFilter.Kernel((3, 3), (-1, 0, 1, -2, 0, 2, -1, 0, 1), 8, 128))
    gy = L.filter(ImageFilter.Kernel((3, 3), (-1, -2, -1, 0, 0, 0, 1, 2, 1), 8, 128))
    ap, xp, yp = a.load(), gx.load(), gy.load()
    v = sorted(((xp[x, y] - 128) ** 2 + (yp[x, y] - 128) ** 2) ** 0.5
               for y in range(img.height) for x in range(img.width) if ap[x, y])
    top = v[int(len(v) * 0.9):]
    return sum(top) / max(1, len(top))


def grow_shadow(frames, rgb, grow):
    """`shadow_grow` = (trái, phải) px: elip bóng khuôn (tìm theo màu `shadow_runs`) nới ra rồi vẽ sau khung khuôn, trước khi
    `cut` đo bóng. 100660: đao bản to nằm trên nửa trái bóng nên chỉ thấy elip 74..162; Lính Thiên Môn, Tàn Binh đứng dạng
    chân rộng hơn khuôn, bàn chân trái thò ra ngoài bóng 20–30 px."""
    from PIL import ImageDraw
    out = []
    for f in frames:
        bb = B.base_shadow(f, rgb)[0].getbbox()
        if not bb:
            out.append(f)
            continue
        e = Image.new('RGBA', f.size, (0, 0, 0, 0))
        ImageDraw.Draw(e).ellipse((bb[0] - grow[0], bb[1], bb[2] - 1 + grow[1], bb[3] - 1), fill=tuple(rgb) + (255,))
        # phần nới vẽ ĐÈ lên khung (đao khuôn nằm trên chỗ đó: vẽ dưới thì không thấy), phần cũ giữ nguyên để chân khuôn
        # (base_feet) không bị che
        keep = Image.new('L', f.size, 0)
        ImageDraw.Draw(keep).rectangle((bb[0] + 2, 0, bb[2] - 3, f.height), fill=255)
        e.putalpha(Image.composite(Image.new('L', f.size, 0), e.getchannel('A'), keep))
        g = f.copy()
        g.alpha_composite(e)
        out.append(g)
    return out


def union_shadow(frames, rgb):
    """Tấm đi bộ, bóng tìm theo màu (`shadow_runs` = màu bóng khuôn): vũ khí khuôn che một phần bóng ở vài bước (100660:
    đao bản to che nửa trái elip, bước nhấc đao thấy đủ elip 39..140, bước che chỉ thấy 77..140) -> bóng mới co giãn theo
    bước. Lấy hợp các elip thấy được của mọi bước, vẽ elip đó (màu bóng khuôn) sau mọi khung khuôn trước khi `cut` đo bóng."""
    from PIL import ImageDraw
    bbs = [b for b in (B.base_shadow(f, rgb)[0].getbbox() for f in frames) if b]
    if not bbs:
        return frames
    x0, y0 = min(b[0] for b in bbs), min(b[1] for b in bbs)
    x1, y1 = max(b[2] for b in bbs), max(b[3] for b in bbs)
    out = []
    for f in frames:
        g = Image.new('RGBA', f.size, (0, 0, 0, 0))
        ImageDraw.Draw(g).ellipse((x0, y0, x1 - 1, y1 - 1), fill=tuple(rgb) + (255,))
        g.alpha_composite(f)
        out.append(g)
    print('bóng đi bộ (hợp theo màu):', (x0, y0, x1, y1))
    return out


def boost_coloured(img, mul, smin, hues=(0, 360)):
    """S × mul chỉ ở điểm đã có màu (S ≥ smin): con bạc trắng (Hàn Quang: giáp bạc + áo xanh, thân S 0,33) cần xanh đậm hơn,
    nhưng S × chung (fit_sheet) làm mảng xám bóng giáp, tóc chàm ngả tím. hues: chỉ sắc trong khoảng (độ), da cam không đậm thêm."""
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if not a:
                continue
            h, sv, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if sv >= smin and v >= 0.35 and hues[0] <= h * 360 <= hues[1]:            # viền (V < 0,35) giữ S 0,7–0,85
                rr, gg, bb = colorsys.hsv_to_rgb(h, min(1.0, sv * mul), v)
                px[x, y] = (round(rr * 255), round(gg * 255), round(bb * 255), a)
    return img


def scale_out(out, n, k):
    """Thu cả hai tấm đã dựng (trận n + n+9.fx, đi bộ n+8) theo k: từng khung, dx, dy và hộp động tác × k, neo đáy nên chân vẫn ở
    đáy hộp, nhịp giữ nguyên. Cho quái mà khuôn to hơn quái thường cùng map (SPECS `scale`, 07/12: Tiên Hạc, Ngọc Sư, Gấu Ngựa
    lấy cỡ quái tinh anh / boss Bạch Hổ). LANCZOS khi thu nhỏ (mob_sheets._scaled phóng to dùng NEAREST vì lý do riêng)."""
    for sheet_n, fx_n, width in ((n, n + 9, 512), (n + 8, n + 8, 1024)):
        im = Image.open(out / f'{sheet_n}.png').convert('RGBA')
        fx = M.parse(out / f'{fx_n}.fx.bytes')
        tiles = [im.crop((x, y, x + w, y + h)).resize((max(1, round(w * k)), max(1, round(h * k))), Image.LANCZOS)
                 for x, y, w, h in fx['frames']]
        sheet, boxes = B.pack(tiles, width)
        fx.update(w=sheet.width, h=sheet.height, frames=boxes)
        for a in fx['acts']:
            a.update(w=round(a['w'] * k), h=round(a['h'] * k),
                     steps=[[(fi, round(dx * k), round(dy * k)) for fi, dx, dy in st] for st in a['steps']])
        sheet.save(out / f'{sheet_n}.png')
        (out / f'{fx_n}.fx.bytes').write_bytes(B.write_fx(fx))


def _shadow_points(im, near=45, fit=False):
    """Điểm bóng own_shadow (đã tô SHADOW trong cut) ở 30 % đáy hình, cả điểm mận sẫm gần màu đó (tổng lệch ≤ `near`) mà
    phép tô elip sót; chân xa màu than lệch xa hơn nên không bị gộp.
    fit: chỉ các hàng thật sự có elip bóng (≥ 10 điểm đúng màu SHADOW, tính từ dưới lên, nới 2 px); không thì chỗ tối của quần đen
    ngay trên cổ chân bị tô thành bóng, loang đen (Huyết Xích, 21/12)."""
    px = im.load()
    bb = im.getbbox()
    y0, y1 = bb[3] - int((bb[3] - bb[1]) * 0.3), bb[3]
    if fit:
        rows = [y for y in range(y0, y1) if sum(px[x, y][3] > 200 and px[x, y][:3] == B.SHADOW[:3] for x in range(bb[0], bb[2])) >= 10]
        if not rows:
            return []
        top = low = rows[-1]
        while top - 1 in rows and low - top < 24:
            top -= 1
        y0, y1 = max(y0, top - 2), min(y1, low + 3)
    return [(x, y) for y in range(y0, y1) for x in range(bb[0], bb[2])
            if px[x, y][3] and sum(abs(px[x, y][i] - B.SHADOW[i]) for i in range(3)) <= near]


def cmd_build(s, n, out):
    out.mkdir(parents=True, exist_ok=True)
    import copy
    im, fx = M.load(s['base'])
    cells, steps = battle_plan(s['base'])
    lay = json.load(open(s['dir'] / 'battle_lay.json'))
    lay['pad'] = lay.get('pad', B.PAD) + s.get('more_pad', 0)    # more_pad: hình Codex vẽ thò quá lề ô (Sơn Dương vung đòn: cụt mông)
    pad = lay['pad']
    base_imgs = [box(pose_pad(im, fx, a, st, pad), pad) for a, st in cells]
    if s.get('shadow_grow'):
        base_imgs = grow_shadow(base_imgs, s['shadow_runs'], s['shadow_grow'])
    cb = codex_img(s, 'battle', lay)
    btone = tone_to_stand(s, cb, lay, base_imgs[0])
    cut = B.cut(cb, lay, base_imgs, tone=btone, ground_up=s.get('ground_up', 10), ground_thick=s.get('ground_thick', 6),
                clean=clean_of(s, 'battle'), ells=ells_of(s, 'battle'), **cut_kw(s))
    frames, index = [], {}
    bkeys = {p for v in steps.values() for p in step_parts(fx, cells, v)}
    for k, v in sorted(bkeys, key=str):
        if k == 'sub':
            img = sub_frame(fx, cells, cut, v, pad)
        else:
            img = cut[v] if k == 'cell' else B.breathe(cut[0], v)
        index[(k, v)] = len(frames)
        frames.append(B.trim(img, pad))
    # vùng tối quá gốc (> 0.17) -> một hệ số nâng chung cho cả tấm trận và tấm đi bộ (tính ở dưới, áp trước khi xếp)

    wim, wfx = M.load(s['base'], walk=True)
    keys, use = walk_plan(s['base'])
    wlay = json.load(open(s['dir'] / 'walk_lay.json'))
    wlay['pad'] = wlay.get('pad', B.PAD) + s.get('more_pad', 0)
    wpad = wlay['pad']
    wbase = [box(pose_pad(wim, wfx, 0, k, wpad), wpad) for k in [keys[0]] + keys]
    if isinstance(s.get('shadow_runs'), (tuple, list)):
        wbase = union_shadow(wbase, s['shadow_runs'])
    cw = codex_img(s, 'walk', wlay)
    wtone = tone_to_stand(s, cw, wlay, wbase[0], wbase)
    wkw = {k: v for k, v in cut_kw(s).items() if k not in ('full_key', 'navy')}  # full_key = số ô của lưới trận; navy: chỉ lưới trận của Sói Tuyết có dải chàm
    wcut = B.cut(cw, wlay, wbase, tone=wtone, ground_up=s.get('ground_up', 10), ground_thick=s.get('ground_thick', 6),
                clean=clean_of(s, 'walk'), ells=ells_of(s, 'walk'), level=True, **wkw)[1:len(keys) + 1]
    if s.get('walk16') and (s['dir'] / 'codex_walk2.png').exists():
        k16, extra = walk2_keys(s['base'])
        wlay2 = json.load(open(s['dir'] / 'walk2_lay.json'))
        wbase2 = [box(pose_pad(wim, wfx, 0, k, wpad), wpad) for k in [extra[0]] + extra]
        if isinstance(s.get('shadow_runs'), (tuple, list)):
            wbase2 = union_shadow(wbase2, s['shadow_runs'])
        cw2 = codex_img(s, 'walk2', wlay2)
        wcut2 = B.cut(cw2, wlay2, wbase2, tone=wtone, ground_up=s.get('ground_up', 10),
                      ground_thick=s.get('ground_thick', 6), **wkw)[1:len(extra) + 1]
        by = dict(zip(keys, wcut)) | dict(zip(extra, wcut2))
        keys, use = walk_plan(s['base'], 16)
        wcut = [by[k] for k in keys]
        print('đi bộ 16 dáng:', keys)
    wt = [B.trim(f, wpad) for f in wcut]
    fkw = dict(scale_s=s.get('fit_s', True), lift_v=s.get('fit_v', True))
    # own_shadow: bóng là điểm màu SHADOW trong khung (không phải lớp riêng); fit_sheet / lift_darks / làm nét đổi màu nó thành
    # mận nhạt (Hỏa Lang Vương 18/12). Ghi chỗ bóng trước, tô lại SHADOW sau các bước màu.
    shadow_px = [_shadow_points(f[0], fit=s['own_shadow'] == 'fit') for f in frames + wt] if s.get('own_shadow') else None
    if not s.get('raw_tone'):
        B.fit_sheet([f[0] for f in frames], 'trận', **fkw)    # lệch nhẹ khoảng quái gốc -> một hệ số cho cả tấm
        B.fit_sheet([t[0] for t in wt], 'đi', **fkw)
    if s.get('sat_coloured'):
        for f in [f[0] for f in frames] + [t[0] for t in wt]:
            boost_coloured(f, *s['sat_coloured'])
    if s.get('sharpen'):
        # ảnh Codex lưới nhỏ hơn tấm (0,95×) nên khung phóng lên mềm: nét (trung bình 10 % gradient mạnh nhất trên điểm đặc)
        # dáng đứng Lính Thiên Môn 67 so khuôn 100660 76; UnsharpMask(1, 40, 2) chỉ trên RGB đưa về 78, không quầng.
        # Mỗi tấm riêng, chỉ khi dáng đầu mềm hơn khuôn (< 0,95×): Tàn Binh trận đã 78 so 76, Lính đi bộ 74 so 73 -> không làm.
        # Hắc Sơn (giáp đen, lưới Codex mềm: trận 57, đi 54 so 80 / 72; quái gốc tối 100750 / 100780 vẫn 81 / 85) -> lặp tới
        # 3 lượt cho tới 0,95× khuôn; làm nét đẩy sạn mảng phẳng lên (4,6 -> 5,3) nên sau đó smooth_flat nếu sạn quá khuôn + 0,5
        from PIL import ImageFilter
        wim0 = M.pose(wim, wfx, 0, 0)
        for name, fs, ref in (('trận', [f[0] for f in frames], M.pose(im, fx, 0, 0)), ('đi', [t[0] for t in wt], wim0)):
            ref = ref.crop(ref.getbbox())
            st0 = frames[index[('cell', 0)]][0] if name == 'trận' else fs[0]
            theirs = sharpness(ref)
            mine = sharpness(st0)
            n_pass, probe = 0, st0
            while n_pass < s.get('sharpen_passes', 3) and sharpness(probe) < 0.95 * theirs:
                a = probe.getchannel('A')
                probe = probe.copy()
                probe.paste(probe.convert('RGB').filter(ImageFilter.UnsharpMask(*s['sharpen'])).convert('RGBA'))
                probe.putalpha(a)
                n_pass += 1
            smooth = n_pass and not s.get('clean') and B.grain(probe) > B.grain(ref) + 0.5   # clean_lines làm mịn sau
            print(f'nét {name} {mine:.1f}, khuôn {theirs:.1f}' + (f' -> làm nét {n_pass} lượt' if n_pass else '')
                  + (' + mịn mảng phẳng' if smooth else ''))
            for f in fs if n_pass else []:
                a = f.getchannel('A')
                keep = f.copy()                 # bóng giữ nguyên một màu: làm nét đổi màu mép bóng thì feet_gap (ngưỡng 12) đọc
                shade = B.base_feet_colour(f)   # mép bóng là chân, chân đi bộ Hắc Sơn "chạm đáy" 0 px mọi bước
                # nền trong suốt mang RGB tuỳ ý: làm nét thẳng thì viền tối có quầng sáng phía ngoài (Hắc Sơn) -> tô nền bằng màu
                # viền tối kề bên (MinFilter) trước, mép nửa trong suốt lấy lại màu viền sau (fringe_ink)
                rgb = f.convert('RGB')
                ext = Image.composite(rgb, rgb.filter(ImageFilter.MinFilter(5)), a.point(lambda v: 255 if v >= 128 else 0))
                for _ in range(n_pass):
                    ext = ext.filter(ImageFilter.UnsharpMask(*s['sharpen']))
                f.paste(ext.convert('RGBA'))
                f.putalpha(a)
                B.fringe_ink(f)
                if smooth:
                    B.smooth_flat(f)
                if shade:
                    kp, fp = keep.load(), f.load()
                    for yy in range(f.height):
                        for xx in range(f.width):
                            q = kp[xx, yy]
                            if q[3] and sum(abs(q[i] - shade[i]) for i in range(3)) <= 12:
                                fp[xx, yy] = q
    if s.get('flat'):
        # nét vẽ tay (M34): chỉ làm phẳng vết loang trong mảng màu, KHÔNG clean_lines (`reink` tô lại viền một độ dày, `surface_blur`
        # mạnh ăn mất nét trong mảnh và làm mép bóng thành bậc thang -> nét nhìn như máy vẽ)
        for f in [f[0] for f in frames] + [t[0] for t in wt]:
            B.surface_blur(f, *s['flat'])
    if s.get('clean'):
        # dọn nét giữ nguyên hình (mob_build.clean_lines, người dùng 06/12: Hàn Quang tóc / kiếm răng cưa, Hắc Sơn sạn, cờ Lính
        # không viền). SAU bước làm nét: làm nét sau khi dọn kéo sạn lên lại (Hắc Sơn 2 lượt (1, 60, 4): đoạn ngắn 12,5/1000,
        # chấm tối trên giáp); làm nét trước rồi dọn: nét 75, sạn 2,95, đoạn ngắn 4,9
        for i, f in enumerate([f[0] for f in frames] + [t[0] for t in wt]):
            pts = shadow_px[i] if shadow_px and s['own_shadow'] == 'fit' else None
            cols = [f.getpixel(q)[:3] for q in pts] if pts else None
            B.clean_lines(f, *s['clean'], shade=max(set(cols), key=cols.count) if cols else None)
    gone = [B.despeck(f[0]) for f in frames + wt]
    if any(gone):
        print('xóa chấm tối lẻ:', gone)
    if s.get('shadow_fill'):
        print('lấp lỗ bóng:', [B.close_shadow(f[0]) for f in frames + wt])
    worst = max(B.measure_img(f[0])['dark'] for f in frames + wt)
    k = 0.0
    ks = s.get('keep_shadow', False)                    # lift_darks không nâng bóng (màu SHADOW)
    while worst > 0.17 and k < 0.8 and not s.get('raw_tone'):
        k += 0.2
        worst = max(B.measure_img(B.lift_darks(f[0].copy(), k, keep_shadow=ks))['dark'] for f in frames + wt)
    if k:
        print('nâng vùng tối k =', round(k, 1))
        for f in frames + wt:
            B.lift_darks(f[0], k, keep_shadow=ks)
    if shadow_px:
        for f, pts in zip(frames + wt, shadow_px):
            fp = f[0].load()
            for x, y in pts:
                fp[x, y] = (*B.SHADOW[:3], fp[x, y][3])
    sheet, boxes = B.pack([f[0] for f in frames])
    nfx = copy.deepcopy(fx)
    nfx.update(sheet=n, w=sheet.width, h=sheet.height, frames=boxes)
    for a, act in enumerate(nfx['acts'][:5]):
        act['steps'] = [[(index[p], *frames[index[p]][1:]) for p in step_parts(fx, cells, steps[(a, st)])]
                        for st in range(len(act['steps']))]
    nfx['acts'] = nfx['acts'][:5]
    sheet.save(out / f'{n}.png')
    (out / f'{n + 9}.fx.bytes').write_bytes(B.write_fx(nfx))
    wsheet, wboxes = B.pack([t[0] for t in wt], 1024)
    nw = copy.deepcopy(wfx)
    nw.update(sheet=n + 8, w=wsheet.width, h=wsheet.height, frames=wboxes)
    for act in nw['acts']:
        act['steps'] = [[(use[i], *wt[use[i]][1:])] for i in range(len(act['steps']))]
    wsheet.save(out / f'{n + 8}.png')
    (out / f'{n + 8}.fx.bytes').write_bytes(B.write_fx(nw))
    if s.get('scale'):
        scale_out(out, n, s['scale'])
    print('màu so dáng đứng: trận', btone, 'đi', wtone)
    bad = B.report([(f'trận {k}{v}', f[0]) for (k, v), f in zip(sorted(bkeys, key=str), frames)]
                   + [(f'đi {i}', t[0]) for i, t in enumerate(wt)], int(base_colours(s['base']) * 1.1))
    print(s['key'], 'khung lệch:', bad)


if __name__ == '__main__':
    cmd, bundle, key = sys.argv[1:4]
    s = spec(bundle, key)
    s['key'] = key
    if s.get('soft_s'):
        # đích S thân riêng (M31 lửa, 08/12): đỏ cam kéo về 0,48 thành hồng cá hồi (như tóc Vệ Xích); con khác giữ SOFT_S
        B.SOFT_S = s['soft_s']
    if cmd == 'stand':
        cmd_stand(s)
    elif cmd == 'detail':
        cmd_detail(s)
    elif cmd == 'standcut':
        cmd_standcut(s)
    elif cmd == 'strip':
        cmd_strip(s)
    elif cmd == 'npcstrip':
        cmd_npcstrip(s)
    elif cmd == 'stripcut':
        cmd_stripcut(s, Path(sys.argv[4]))
    elif cmd == 'grids':
        cmd_grids(s)
    elif cmd == 'grids2':
        cmd_grids2(s)
    elif cmd == 'build':
        n = int(sys.argv[4]) if len(sys.argv) > 4 else s['n']
        cmd_build(s, n, Path(sys.argv[5]) if len(sys.argv) > 5 else s['dir'] / 'out')
    else:
        print(__doc__)
