"""Bộ đồ cấp 151 (docs/remake/gear-151-art.md mục 4). Mỗi bộ vẽ mới hẳn, không đổi màu bộ 101 (quy tắc không recolour).

icon_base: icon 101 làm khuôn BỐ CỤC cho từng ô (cỡ, góc, chỗ đặt trong ô); hình món là thiết kế mới theo icon_desc.
"""

SETS = {
    # Mỗi bộ: 'khoá': dict(name, theme, colours, icon_base, icon_desc, free, icon_pick, stand_base, stand_pick, stand_text,
    #                     layers, sheet_extra). Thiên Ấn và Phượng băng đã xoá theo yêu cầu (06/12).
}


# ---------------------------------------------------------------------------------------------------------------------
# Bộ nón + áo 151 vẽ theo cách "dáng gốc" (docs/remake/gear-151-art.md mục 7, 8). Công cụ: design/gear-art/set151/.
#   dir, var : thư mục dưới ai/ và tên phương án bên trong (Băng Long có a, b, c chung một thư mục; bộ mới var = '')
#   base     : bộ 101 mặc trên lưới dáng đứng (nón nam, áo nam, nón nữ, áo nữ); áo của nó cũng là khuôn tấm áo
#   new      : số tấm mới (nón nam, áo nam, nón nữ, áo nữ);  icon0 : icon đầu tiên trong 8 icon (None = chưa cài)
#   weapon   : vũ khí đi cùng (ghép lên bảng duyệt);  weapon_ref : mô tả vũ khí cho prompt, None = không đưa vào lưới
#   icon_base: icon 101 làm khuôn bố cục cho 8 icon, theo thứ tự SLOTS151;  stand_pick : lần dáng đứng đã duyệt
#   key      : cách tách nền magenta: 'plain' (theo màu) hay 'flood' (chỉ vùng nối với mép: bộ có tím / hồng / đỏ)
# ---------------------------------------------------------------------------------------------------------------------
from pathlib import Path as _Path

AI = _Path(__file__).resolve().parent / 'ai'
HAT_TPL = 94300     # khuôn nón cho mọi bộ (5 dáng gốc, kind 0, không mặt nạ tóc)

SET151 = {
    'a': dict(name='Long Khải', dir='bang_long', var='a', base=(94300, 74300, 98300, 78300),
              new=(94400, 74400, 98400, 78400), icon0=352, weapon=89800, key='plain', en='ice dragon knight', stand_pick=2,
              icon_base=(61, 78, 94, 111, 295, 299, 162, 315)),
    # b, c: đã vẽ xong nhưng gỡ khỏi game 09/12 (cùng màu với a); hình còn ở ai/bang_long
    'b': dict(name='Băng Tinh', dir='bang_long', var='b', base=(94000, 74000, 98000, 78000),
              new=(94500, 74500, 98500, 78500), icon0=None, weapon=89800, key='plain', en='ice dragon sage',
              icon_base=(58, 75, 91, 108, 292, 296, 159, 312)),
    'c': dict(name='Hàn Long', dir='bang_long', var='c', base=(94200, 74200, 98200, 78200),
              new=(94600, 74600, 98600, 78600), icon0=None, weapon=89800, key='plain', en='frost dragon warlord',
              icon_base=(61, 78, 93, 110, 294, 298, 161, 314)),
    'hoa_phuong': dict(
        name='Hỏa Phượng', en='Fire Phoenix', dir='hoa_phuong', var='', base=(94300, 74300, 98300, 78300),
        new=(94700, 74700, 98700, 78700), icon0=360, weapon=89400, wel=1, stand_pick=15, key='flood', icon_base=(61, 78, 94, 111, 295, 299, 162, 315),
        weapon_ref='the level-151 giant brush "Phán Quan Bút" (a judge\'s brush: a gold beast-head ferrule with a crimson '
                   'and orange flame mane, and a dark brush tip that turns crimson at the point). Take its crimson, '
                   'orange and gold, not its dark tip',
        palette='rich crimson red as the main colour, shading to bright orange; two accent colours (09/12, the set must '
                'not be one colour): every crest, hair, shoulder and tail feather ends in a big IVORY-WHITE tip (the outer '
                'third, white to pale cream), the under-suit at the arms and legs is ivory, and bright TURQUOISE round gems '
                'sit on the shoulders, the belt and the boot toes; polished gold trim; round rubies on the forehead and '
                'chest. NO other blue, NO purple and NO green',
        same='same phoenix crest, same chest ruby, same feather shapes with ivory tips, same turquoise gems, same trim',
        outline='deep crimson around red, orange and ivory, dark bronze around gold, dark teal around turquoise',
        material='Feathers are single big smooth shapes with a three-tone gradient and one highlight (no barbs, no fine '
                 'lines); gems are round with one white glint.'),
    'da_lien': dict(
        name='Dạ Liên', en='Night Lotus', dir='da_lien', var='', base=(94000, 74000, 98000, 78000),
        new=(94800, 74800, 98800, 78800), icon0=368, weapon=89500, wel=2, stand_pick=14, key='flood', icon_base=(58, 75, 91, 108, 292, 296, 159, 312),
        weapon_ref='the level-151 lotus lantern staff "Bảo Liên Đăng" (a closed lotus bud of amethyst-violet petals in a '
                   'gold rib cage with a golden flame inside, on an indigo shaft with a topaz)',
        palette='deep amethyst violet as the main colour, with indigo (dark blue-violet) as its dark tone, shading to '
                'soft pink-white at the petal tips; accent colour (09/12, the set must not be one colour): JADE-GREEN lotus '
                'leaves as the collar, the sash and the lowest skirt layer under the violet petals, and jade-green silk '
                'ribbons; polished gold trim; golden-yellow topaz gems and one small golden flame. NO sky blue, NO cyan, '
                'NO red, NO orange',
        same='same lotus bud, same topaz, same petal shapes, same green leaves and ribbons, same trim',
        outline='dark violet around violet and lilac, dark forest green around green, dark bronze around gold',
        material='Lotus petals are single big smooth shapes with a three-tone gradient and one highlight (no veins, no '
                 'fine lines); gems are faceted with 2-3 flat tones and one white glint.'),
    'lac_hong': dict(
        name='Lạc Hồng', en='Lạc bird and bronze drum', dir='lac_hong', var='', base=(94100, 74100, 98100, 78100),
        new=(94900, 74900, 98900, 78900), icon0=376, weapon=89700, stand_pick=13, key='flood', icon_base=(59, 76, 92, 109, 293, 297, 160, 313), weapon_ref=None,
        palette='deep emerald-jade green as the main colour (a rich, slightly cool green: never lime, never neon, never '
                'turquoise blue), shading to light mint at the feather edges; warm polished bronze (red-brown gold) as the '
                'metal, with bright gold highlights; accent colours (09/12, the set must not be one colour): CRIMSON RED '
                'for the cloth headband under the crest, the tips of the plume feathers, the sleeves of the under-suit and '
                'the sash, and a CREAM-WHITE eight-point sun on the jade star discs. Black hair. NO sky blue, NO cyan, '
                'NO purple',
        same='same Lạc-bird crest, same red headband, same star disc with cream sun, same feather shapes, same bronze trim',
        outline='dark forest green around green, dark red-brown around bronze and red, near-black blue-green around the hair',
        material='Feathers and plates are single big smooth shapes with a three-tone gradient and one highlight (no '
                 'barbs, no rows of small scales); bronze is polished metal with one broad highlight.'),
    # 09/12 tối: hai bộ thêm, màu khác hẳn 4 bộ trên (xanh dương, đỏ cam, tím, xanh lá). Thiết kế sẵn mảng tối lớn,
    # 2 viên ngọc, tóc 4–6 lọn to (bài học mục 8.4a).
    'nhat_nguyet': dict(
        name='Nhật Nguyệt', en='Sun and Moon', dir='nhat_nguyet', var='', base=(94200, 74200, 98200, 78200),
        new=(95000, 75000, 99100, 79000), icon0=384, weapon=89600, stand_pick=2, key='flood', icon_base=(61, 78, 93, 110, 294, 298, 161, 314),
        weapon_ref='the level-151 throwing wheel "Nhật Nguyệt Luân" (a polished gold ring with a round gem, a grip '
                   'ending in a small gold sun). Take only its polished gold and its sun shape; ignore the four coloured '
                   'blades and the blue',
        palette='glossy CHARCOAL-BLACK lacquer as the main colour (a deep cool black with grey highlights, never flat '
                'pure black), polished SILVER as the second colour and polished GOLD trim; the paired emblem of the set '
                'is a gold SUN disc and a silver CRESCENT MOON; the under-suit, sash and cloth are dark charcoal grey; '
                'black hair with a cool silver sheen; only two gems: a round amber-gold topaz on the forehead and the same '
                'topaz on the chest. NO red, NO orange cloth, NO blue, NO purple, NO green, NO pink',
        same='same sun disc with the topaz, same silver crescents, same black lacquer plates with gold edges, same trim',
        outline='near-black charcoal around black and grey, dark slate grey around silver, dark bronze around gold',
        material='Plates are big smooth lacquered shapes with a three-tone gradient and one broad white highlight; '
                 'silver is polished with one white glint; the sun and the moons are single smooth shapes (no fine '
                 'rays, no engraving).'),
    'au_co': dict(
        name='Âu Cơ', en='Crane Fairy', dir='au_co', var='', base=(94000, 74000, 98000, 78000),
        new=(95100, 75200, 99200, 79100), icon0=392, weapon=89500, stand_pick=1, key='flood', icon_base=(58, 75, 91, 108, 292, 296, 159, 312),
        weapon_ref=None,
        palette='soft IVORY-WHITE and PEACH-PINK as the main colours (a warm coral-salmon pink, never magenta, never '
                'hot pink): feathers and robe panels are ivory shading to peach-pink at the tips, the longest feathers '
                'end in a short crane-black tip; DARK BASE: the under-robe, sash, leggings and boots are deep PLUM-BROWN '
                '(dark red-brown with a little violet), about a quarter of the outfit; polished gold trim with cloud '
                'scrolls; dark plum-brown hair; only two gems: a round coral gem on the forehead (the crane\'s red crown) '
                'and the same coral gem on the chest. NO blue, NO purple, NO green, NO saturated red',
        same='same crane crest with the coral gem, same ivory feathers with peach tips and black ends, same plum '
             'under-robe, same gold cloud trim',
        outline='dark plum-brown around ivory, peach and plum, dark bronze around gold',
        material='Feathers are single big smooth shapes with a three-tone gradient and one highlight (no barbs, no fine '
                 'lines); cloud scrolls are big simple gold curls.'),
}
SLOTS151 =('non_nam', 'non_nu', 'ao_nam', 'ao_nu', 'giay_nam', 'giay_nu', 'nhan', 'day_chuyen')
NEW151 = ('hoa_phuong', 'da_lien', 'lac_hong')      # ba bộ vẽ theo plan mục 8
TIER151 = ('a',) + NEW151                           # bốn bộ của bậc 151
EXTRA151 = ('nhat_nguyet', 'au_co')                 # hai bộ thêm 09/12 tối


def root151(k):
    return AI / SET151[k]['dir']


def stand_dir(k):
    """Thư mục lưới dáng đứng: grid_in.png, grid_prompt.txt, codex_<lần>.png, <lần>_<nam|nu>.png."""
    s = SET151[k]
    return root151(k) / 'stand' / s['var'] if s['var'] else root151(k) / 'stand'


def design_file(k):
    s = SET151[k]
    return root151(k) / 'stand' / (f"design_{s['var']}.txt" if s['var'] else 'design.txt')


def sheet_dir(k, layer, g):
    """Thư mục lưới tấm: layer = 'non' | 'ao', g = 'nam' | 'nu'."""
    s = SET151[k]
    return root151(k) / 'sheet' / (f"{s['var']}_{layer}_{g}" if s['var'] else f'{layer}_{g}')


def icon_dir(k):
    s = SET151[k]
    return root151(k) / 'icons' / s['var'] if s['var'] else root151(k) / 'icons'


def out_dir(k):
    return root151(k) / 'sheet' / 'out'
