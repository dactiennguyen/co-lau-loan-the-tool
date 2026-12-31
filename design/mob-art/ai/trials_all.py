"""Đủ 12 sứ quân Thập Nhị Ải, dáng đứng, theo tay vẽ của người gốc trong game: hàng trên là người gốc ×2,2,
hàng dưới trống cho ba vị. Tóc có vệt sáng, mắt màu, vũ khí được phép nhiều màu như hình gốc; viền không dày hơn
hàng trên. Mỗi vị một màu chính, một vũ khí, một điểm nhớ theo chiêu của ải (docs/remake/thap-nhi-ai-plan.md mục 4). Phạm Bạch Hổ,
Trần Lãm có đền thờ: vẽ đàng hoàng, không hài.

  python3 ai/trials_all.py prep                  ai/trials_all/<tấm>_in.png, _prompt.txt
  ai/trials_all.sh <tấm> <lần>                   -> ai/trials_all/run_<tấm>_<lần>/pick_out.png
  python3 ai/trials_all.py cut <tấm> <lần>       <khoá>_hi.png, <khoá>.png (cỡ trong game); hình đã chọn chép vào ai/trials_all/chon
"""
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
import mob_sheets as M  # noqa: E402

OUT = HERE / 'trials_all'
W, H, TOP, K = 1536, 1024, 440, 2.2
REFS = [101050, 101060, 100740, 101070, 100670]

HEAD = '''Use the image generation tool in EDIT mode on in.png (in the current directory) and save the result as pick_out.png in the current directory (copy the generated file there without resizing or cropping it).

in.png: the TOP ROW holds five ORIGINAL characters of a 2010-era Flash-drawn 2D mobile wuxia game on flat pure green #00FF00. The BOTTOM HALF is empty green. Keep the top row exactly as it is. In the bottom half draw THREE NEW characters side by side (1 left, 2 middle, 3 right), with clear green between them (no part of one touches or overlaps another), all inside the picture, standing on the same ground height near the bottom edge, about 430 pixels tall, facing the viewer's LEFT.

THE ONLY GOAL: the three new characters must look as if the SAME HAND that drew the top row drew them in the same week with the same tool. Someone who sees all eight together must not be able to tell which ones are new. Study the top row and copy its way of drawing:
- PROPORTIONS: the head with its hair or hat is HALF of the whole height; the body is tiny and simple, short legs close together, small feet. The weapon is big, held low across the front, its business end at the lower left.
- FACE: charismatic and sharp, not a cartoon mascot: big slanted eyes with thick black upper lids, a BRIGHT CLEARLY COLOURED iris with one white dot; very thick black slanting eyebrows; a tiny nose line and a tiny mouth; orange-red skin shadow at the cheek and neck side. The outline around skin is red-brown.
- HAIR: strong colour, 5 to 9 pointed locks, a darker root and several clean light streaks following the locks, exactly like the red and yellow hair in the top row.
- LINES: a hand-inked outline of the SAME THICKNESS as the top row, never thicker, a little uneven, in a very dark shade of the part's own colour; only a few inner lines.
- COLOUR: strong clear jewel colours, soft shading from a darker side to a lighter side in each part, a small light patch on hair and metal. Neighbouring parts have clearly different colours, so the figure reads as 4 to 6 separate colour blocks.
- CLOTHES: simple plain cloth, leather and metal shapes: a collar, a belt and one or two more parts, softly shaded.
- WEAPON: the one rich part, like the glaives and swords in the top row: a bold unusual shape, a blade shaded from deep blue to pale ice blue (or the colour named below), a simple coloured guard, at most two coloured stones.

LIMITS: outside the weapon NO embroidery, NO engraved patterns, NO filigree, NO scale armour, NO tassels, NO medallions, NO gold trim on every edge. Yellow metal covers less than one tenth of the character. Every character has ONE special thing to remember, named below. NOT a modern gacha-game illustration, NOT clip-art, NOT a sticker, no rim light, no glow, no particles, no smoke, no text, no line drawn as ground.

Each character stands on its own flat solid dark ellipse shadow. Exactly two arms and two legs, hands really hold the weapon. Nothing in the characters is the bright green of the background.

THE THREE CHARACTERS, warlords of 10th-century Vietnam; their faces, ages and body shapes are clearly different from each other:

1. {a}

2. {b}

3. {c}
'''

# khoá: (cao trong game, tên, tả)
PEOPLE = {
    'ngo_nhat_khanh': (190, 'Ngô Nhật Khánh', 'NGO NHAT KHANH, a handsome proud young prince of about twenty, slim. Main colour SKY BLUE '
        'with white. Special thing: glossy chestnut-brown hair in a high swinging ponytail held by a small simple silver crown. Blue '
        'eyes, a slight arrogant smile. A plain sky-blue robe with a white collar and a crimson belt. Weapon: a long slim curved '
        'sabre with an ice-blue blade and a crimson handle.'),
    'kieu_thuan': (185, 'Kiều Thuận', 'KIEU THUAN, a stout cheerful-looking but sly healer lord of fifty-five, short and round. Main '
        'colour DARK JADE TEAL (bluish, never bright green) with cream. Special thing: a gigantic orange-red medicine GOURD with a rope '
        'around its waist, tied on the end of a thick wooden staff, held low in front on the left as his weapon. Snow-white hair in a '
        'small bun, bushy white eyebrows, a white moustache and short beard, amber eyes.'),
    'kieu_cong_han': (190, 'Kiều Công Hãn', 'KIEU CONG HAN, a hot-tempered archer of about twenty-eight, lean and muscular. Main '
        'colour VERMILION RED with dark teal. Special thing: a wild black-violet spiky topknot tied with a long fluttering red ribbon. '
        'Amber eyes, an angry grin showing teeth. Plain vermilion sleeveless jacket, teal trousers, brown wrist wraps. Weapon: a '
        'big heavy ancient CROSSBOW held low in both hands pointing to the left: a dark red wooden stock, broad blue-steel bow arms, a '
        'pale string, three big arrow heads at the front.'),
    'nguyen_thu_tiep': (190, 'Nguyễn Thủ Tiệp', 'NGUYEN THU TIEP, a calm stubborn defender of about thirty-five, sturdy. Main colour '
        'OCHRE YELLOW-BROWN with dark brown. Special thing: a huge round bronze SHIELD, almost as big as his body, with one simple sun '
        'star in the middle, held in front on the left side. A plain dark brown leather helmet with a short white plume, brown eyes, a '
        'short brown beard. In his other hand a short spear with an ice-blue head.'),
    'ly_khue': (190, 'Lý Khuê', 'LY KHUE, a sinister gaunt man of forty who drains the inner strength of others. Main colours '
        'CHARCOAL BLACK and CRIMSON. Special thing: a very pale grey-white face with dark shadows under glowing-red-coloured eyes and '
        'long straight black hair hanging down with ONE wide white streak. A thin cruel smile. A plain charcoal robe with a tall crimson '
        'collar. Weapon: a big wicked crescent SICKLE with a crimson-to-pink blade and a black handle.'),
    'nguyen_khoan': (195, 'Nguyễn Khoan', 'NGUYEN KHOAN, a loud fat commander of forty-five with a big belly. Main colours CREAM WHITE '
        'and ORANGE-BROWN. Special thing: a giant curved buffalo WAR HORN, dark with ivory-coloured tip and two red bands, held low '
        'across his front in both hands with its wide mouth at the lower left. A bright orange turban cloth, curly black beard, round '
        'cheeks, hazel eyes, shouting mouth. A cream coat open over his belly, an orange-brown sash.'),
    'lu_duong': (195, 'Lữ Đường', 'LU DUONG, a sly mysterious strategist of about thirty, slim. Main colour VIOLET with white. Special '
        'thing: a plain white half mask covering one eye. Long spiky silver-white hair flowing back, one bright violet eye, a smirk. A '
        'dark violet cloak with a big stand-up collar and a white sash. Weapon: a very big open iron war FAN, violet with one plain '
        'yellow crescent moon and pointed pale-blue steel rib tips, low on the left.'),
    'pham_bach_ho': (205, 'Phạm Bạch Hổ', 'PHAM BACH HO ("White Tiger"), a noble, dignified, powerful warrior of about forty, broad '
        'shoulders. Main colours WHITE and ICE BLUE with a little black. Special thing: a white tiger pelt with a few black stripes over '
        'his shoulders like a short mantle. Thick swept-back white-silver hair with two black streaks, ice-blue eyes, a short neat '
        'beard, a serious heroic face. A plain dark navy tunic, a white sash. Weapon: a big broad double-edged sword with an ice-blue '
        'blade and a white-and-navy handle.'),
    'nguyen_sieu': (190, 'Nguyễn Siêu', 'NGUYEN SIEU, a reckless mad bomb maker of about thirty, wiry. Main colours BRIGHT ORANGE and '
        'CHARCOAL. Special thing: a big round black BOMB with a short lit rope fuse, the bomb as big as his head, hanging from a short '
        'thick chain held low on the left as his weapon. Flame-orange spiky hair standing up, a black eye patch, one bright yellow eye, '
        'a crazy wide grin, a soot smudge on his cheek. A charcoal leather apron over an orange shirt, thick brown gloves.'),
    'tran_lam': (205, 'Trần Lãm', 'TRAN LAM, a wise, dignified lord of the river mouth and the sea, about sixty, tall. Main colours DEEP '
        'SEA BLUE and TURQUOISE. Special thing: a long flowing blue-grey beard and moustache curling at the ends like sea waves. Blue-grey '
        'hair in a neat topknot with a simple coral-red pin, sea-blue eyes, a calm strong face. A plain deep-blue robe with one wide '
        'turquoise sash. Weapon: a big three-pronged TRIDENT with turquoise-to-pale-blue prongs and a dark wooden shaft, held low, '
        'prongs at the lower left.'),
    'do_canh_thac': (220, 'Đỗ Cảnh Thạc', 'DO CANH THAC, a huge fortress general of forty-five, body twice as wide as the others, like a '
        'barrel. Main colour STEEL BLUE with crimson. Special thing: two big shoulder guards shaped like grey stone castle walls with '
        'square battlements. Black glossy hair in a big spiky topknot with a crimson band, a scar over one eye, thick moustache, fierce '
        'red-brown eyes. Plain steel-blue breastplate, crimson belt, navy trousers. Weapon: a gigantic one-edged BROADSWORD as wide as '
        'his body, deep blue to pale ice-blue blade, a crimson handle.'),
    'ngo_xuong_xi': (200, 'Ngô Xương Xí', 'NGO XUONG XI, the last king, a noble gifted young man of about twenty-five with a cold stare. '
        'Main colours ROYAL YELLOW and CRIMSON. Special thing: a simple tall golden crown with three plain points on long glossy '
        'blue-black hair that falls down his back. Golden-amber eyes, a small scar-free elegant face. A plain royal-yellow robe with a '
        'crimson collar and wide crimson belt, a short crimson cape. Weapon: a big magnificent straight royal sword, blade shaded from '
        'violet to pale blue, a golden guard with one red stone.'),
}
KEYS = list(PEOPLE)
SHEETS = {i + 1: KEYS[i * 3:i * 3 + 3] for i in range(4)}


def prep():
    OUT.mkdir(exist_ok=True)
    c = Image.new('RGBA', (W, H), (0, 255, 0, 255))
    x = 14
    for n in REFS:
        im, fx = M.load(n)
        f = M.pose(im, fx, 0, 0)
        f = f.crop(f.getbbox())
        k = min(K, 300 / f.width)
        f = f.resize((round(f.width * k), round(f.height * k)), Image.LANCZOS)
        c.alpha_composite(f, (x, TOP - f.height))
        x += f.width + 8
    c.convert('RGB').save(OUT / 'in.png')
    for s, ks in SHEETS.items():
        a, b, d = (PEOPLE[k][2] for k in ks)
        (OUT / f'{s}_prompt.txt').write_text(HEAD.format(a=a, b=b, c=d))


def key_green(im):
    src = im.convert('RGBA')
    out = Image.new('RGBA', src.size, (0, 255, 0, 255))
    out.alpha_composite(src)
    px = out.load()
    for y in range(out.height):
        for x in range(out.width):
            r, g, b, _ = px[x, y]
            over = g - max(r, b)
            if over > 12:
                a = max(0, 255 - round(over * 255 / 150))
                px[x, y] = (r, max(r, b), b, 0 if a < 24 else a)
    return out


def cut(sheet, run):
    d = OUT / f'run_{sheet}_{run}'
    im = key_green(Image.open(d / 'pick_out.png'))
    al = im.getchannel('A').point(lambda v: 255 if v > 90 else 0).filter(ImageFilter.MaxFilter(3))
    m = al.resize((im.width // 2, im.height // 2), Image.NEAREST)
    parts = []
    for y in range(0, m.height, 6):
        for x in range(0, m.width, 6):
            if m.getpixel((x, y)) == 255:
                ImageDraw.floodfill(m, (x, y), 128)
                one = m.point(lambda v: 255 if v == 128 else 0)
                m.paste(64, (0, 0), one)
                bb = one.getbbox()
                if one.histogram()[255] > 5000 and (bb[1] + bb[3]) / 2 > m.height / 2:
                    parts.append((bb[0], one))
    parts.sort(key=lambda q: q[0])
    print('tấm', sheet, 'lần', run, im.size, 'hình:', len(parts))
    for key, (_, one) in zip(SHEETS[int(sheet)], parts):
        keep = one.resize(im.size, Image.NEAREST).filter(ImageFilter.MaxFilter(5))
        f = im.copy()
        f.putalpha(ImageChops.multiply(f.getchannel('A'), keep))
        f = f.crop(f.getchannel('A').point(lambda v: 255 if v > 90 else 0).getbbox())
        f.save(d / f'{key}_hi.png')
        k = PEOPLE[key][0] / f.height
        f.resize((round(f.width * k), round(f.height * k)), Image.LANCZOS).save(d / f'{key}.png')


if __name__ == '__main__':
    prep() if sys.argv[1] == 'prep' else cut(sys.argv[2], sys.argv[3])
