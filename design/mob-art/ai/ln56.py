"""Quái Luyện Ngục 5 (M22 "Huyết Ngục": đá đỏ thẫm, mặt dung nham) và Luyện Ngục 6 (M23 "U Minh": đá ngọc tối, mặt trắng
xương, tinh thể tím), 11/12. Chủ game chọn 6 mẫu vẽ mới (mỗi tầng 2 quái thường + 1 tướng), không giống quái cũ: hai ý
đầu "Quỷ Đèn Lồng Huyết" (trùng Thiên Đăng Yêu M16) và "Huyết Giáp Binh" (trùng Hỏa Môn Vệ, Vệ Xích, Hàn Binh) đổi thành
Huyết Liên Yêu và Quỷ Mặt Tuồng. Cách vẽ như bộ M31 (STYLE riêng, ít mảng to; dáng đứng rồi lượt `detail`).
Mỗi mục: n = số tấm trận, base = tấm trận của quái khuôn (chỉ mượn dáng và nhịp), desc = tả cho Codex. Tím tả lệch XANH
tím (#5A2FD0), không magenta (nền Codex là magenta)."""
from ai.m31 import STYLE, SHARPEN, FIRE_S, _SHADOW, _VIOLET

# clean_lines nhẹ cho cả 6 con (11/12): lưới Codex LN5/LN6 đã sạch (sạn 1,5 so giới hạn 4,7). CLEAN (36, 3) / CLEAN_HARD (44, 4)
# của M31 xoá gân cánh sen, nan quạt, nét mặt tuồng và làm nhoè ranh râu xám / áo tím (sáng gần nhau) -> chủ game: "đừng làm mờ"
CLEAN_LIGHT = (20, 1)

_HOT = ' Keep the colours rich and clearly saturated (not muddy, not brownish-dull).'
# 11/12 chủ game: bản bóng "màu AI" -> dáng đứng tô lại lì theo quái gốc (prompts/stand_matte.txt); lưới phải giữ kiểu đó
_MATTE = ('COLOURING: copy the matte colouring of cell 1 exactly: each part one solid base colour, one darker shadow shape '
          'away from the top-left light, at most one small soft highlight; no plastic shine, no wet look, no rim light, '
          'no specular streaks, no glow, not pastel.')
_COOL = ' Keep the colours clear and saturated, cool jade and teal, not grey, not muddy.'

SPECS = {
    # ---- Luyện Ngục 5: Huyết Ngục ----
    'huyet_lien': dict(
        style=STYLE, soft_s=FIRE_S, sharpen=SHARPEN, clean=CLEAN_LIGHT,
        n=102350, base=100130, name='Huyết Liên Yêu', prompt_name='Huyet Lien Yeu (Crimson Lotus Sprite)',
        desc='a chibi lotus-bud spirit standing on two short stubby root legs, shaped like the round creature in the '
             'picture: its whole body is ONE big closed lotus bud made of four or five BIG smooth CRIMSON-RED petals '
             '(deep crimson at the bottom, a clear brighter scarlet-pink gradient toward the petal tips, each petal one '
             'clean shape with a bold outline), the front petals parted to show a round warm cream-yellow face with big '
             'fierce golden anime eyes, a frowning brow and a small fanged grin; on top of the bud two short curled petal '
             'tips like little horns; two small leaf arms (dark green, one smooth gradient) held up; a ring of three or '
             'four flat green lotus-leaf pads around the feet like a skirt; one plain gold band where the bud meets the '
             'leaves. No flame, no lantern, no wings.' + _HOT,
        trail='crimson and scarlet petals with small golden sparks'),
    'mat_tuong': dict(
        own_shadow='fit', matte=True, shadow_band=8, more_pad=24, bleed=12, hue=[(275, 328, 0, 0.15)],
        style=STYLE, soft_s=FIRE_S, sharpen=SHARPEN, clean=CLEAN_LIGHT,
        n=102360, base=100660, name='Quỷ Mặt Tuồng', prompt_name='Quy Mat Tuong (Opera-Mask Demon)',
        desc='a chibi demon actor from Vietnamese "tuong" opera, standing like the fighter in the picture: its big head '
             'IS a painted opera mask (a smooth white base with a bold RED-and-BLACK painted face: big black brow '
             'shapes sweeping upward, red cheeks, a black pointed beard painted on the chin) with big fierce golden anime '
             'eyes, a tall black-and-gold opera headdress with two short red pompoms; a flowing CRIMSON stage robe with '
             'wide sleeves (one smooth gradient, a plain gold hem band and a plain black collar), short black boots; '
             'FOUR small triangular command flags (red with a gold rim, plain, no symbols) sticking up from its back like '
             'a fan; it holds a big folding WAR FAN of crimson paper with dark wooden ribs and a gold rim, in the same '
             'place and angle as the weapon in the picture. No armour, no helmet, no emblem, no writing.' + _HOT,
        trail='crimson and golden yellow with small paper-petal sparks'),
    'xich_ma_tuong': dict(
        own_shadow='fit', matte=True, shadow_band=18, shadow_h=20, more_pad=40, bleed=24, hue=[(275, 328, 0, 0.15)],
        # (28, 2): ở (20, 1) xích + chùy sắt giữ ~2.700 màu (lệch chuẩn 2.500); (28, 2) đưa về ~2.300, soi 2× không mờ hơn (12/12)
        style=STYLE, soft_s=FIRE_S, sharpen=SHARPEN, clean=(28, 2),
        n=102370, base=101010, scale=0.80, dark_body=True,    # quần đen gần màu bóng: không có cờ này bị xoá như bóng
         name='Huyết Xích Ma Tướng', prompt_name='Huyet Xich Ma Tuong (Chained Blood Ogre)',
        desc='a big chibi ogre demon general standing like the brute in the picture (a huge broad body, big arms, short '
             'thick legs): smooth DARK RED skin (deep maroon at the bottom, a brighter brick-red gradient on top with one '
             'white gloss), a big round head with two thick curved ivory horns, a wild short black mane, big fierce '
             'glowing yellow anime eyes, a wide angry mouth with two small ivory tusks; a black iron chest strap, black '
             'cloth trousers and a plain gold belt; heavy BLACK IRON CHAINS wrapped around both forearms, the chain links '
             'glowing orange-yellow at the seams like hot lava (big simple links, not many small ones), one chain end '
             'hanging from the right fist with a spiked iron ball, raised where the creature in the picture raises its '
             'claws; plain gold bands on the wrists and ankles. No rock body, no armour plates, no emblem.' + _HOT
             + _SHADOW,
        trail='orange and golden yellow with chain-link shapes and ember sparks'),
    # ---- Luyện Ngục 6: U Minh ----
    'ma_troi': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_LIGHT,
        n=102380, base=190110,    # khuôn ảo 100110 × 1,3 (mob_sheets.SCALED)
         name='Ma Trơi', prompt_name='Ma Troi (Ghost Will-o-Wisp)',
        desc='a chibi will-o-wisp ghost flame hovering just above the ground, the same size and place as the round '
             'creature in the picture: a round soft body that is ONE big clean flame shape, bright CYAN-GREEN (deep teal at '
             'the bottom, a clear bright aqua-cyan gradient toward the top, a pale mint inner core), the top ending in '
             'three big flat flame tips curling back to the right, each a clean shape with a bold dark-teal outline; a big '
             'cute-scary face on the front: big round glowing white-and-cyan anime eyes with an angry brow, a wide grin '
             'with two small fangs; two small wispy flame hands; two or three small round cyan spirit orbs floating '
             'beside it; a small plain bone-white bead necklace. It does not touch the ground: a dark ellipse shadow '
             'under it. No lantern, no wings, no smoke, no haze.' + _COOL,
        trail='cyan and pale mint with small round spirit-orb sparks'),
    'cot_binh': dict(
        own_shadow='fit', matte=True,
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_LIGHT,
        n=102390, base=100400, name='Cốt Binh U Minh', prompt_name='Cot Binh U Minh (Underworld Bone Soldier)',
        desc='a chibi skeleton soldier standing like the warrior with the shield in the picture: a big round smooth '
             'BONE-WHITE skull (ivory with a soft warm-grey gradient and one white gloss) with big round glowing CYAN '
             'eye-lights in dark eye sockets and an angry brow ridge, a simple toothy jaw; a short ragged dark TEAL cape; '
             'a rib cage and arm and leg bones drawn as a few big smooth simple shapes; a dented iron helmet rim with a '
             'plain gold band; holding a big round JADE-GREEN shield (smooth jade gradient, a plain gold rim, one big '
             'smooth boss in the middle, no pattern) in front, and a bone spear with a jade tip, in the same place and '
             'angle as the weapon in the picture. No top hat, no emblem, no runes.' + _COOL + _SHADOW,
        trail='cyan and pale jade with small bone-chip sparks',
        grid_note=_VIOLET + '\n\n' + _MATTE),
    'phan_quan': dict(
        own_shadow='fit', matte=True, hue=[(238, 292, 0, 0.78)],
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_LIGHT,
        n=102400, base=100770, name='U Minh Phán Quan', prompt_name='U Minh Phan Quan (Underworld Judge)',
        desc='a chibi underworld judge of Vietnamese folk belief, standing like the figure in the picture: a stern big '
             'face with DARK JADE-GREEN skin (smooth gradient), big fierce glowing yellow anime eyes, thick black '
             'frowning brows, a long full black beard; a black mandarin official hat with two flat wing flaps sticking '
             'out left and right (plain black with a gold rim); a wide flowing official robe of deep BLUE-VIOLET (#5A2FD0 '
             'family, a darker indigo at the hem, a lighter violet gradient on the shoulders) with a plain gold belt and '
             'a plain jade-green square chest panel (no pattern, no writing); it holds a HUGE calligraphy brush as tall '
             'as itself (dark wooden handle with gold bands, a black ink tip) in the same place and angle as the broom '
             'in the picture, and a thick closed ledger book (jade-green cover, gold corners, blank, no text) clutched flat against its '
             'chest by the OTHER hand, clearly SEPARATE from the brush (the book never touches the brush handle). No witch hat, no emblem, no writing anywhere.' + _COOL,
        trail='blue-violet and pale jade with ink-drop shapes and small gold sparks',
        key_edges=True, dark_body=True,     # đầu bút mực đen sát đất: không có cờ này bị xoá như bóng
        fit_v=False,                        # mũ + râu xám đen chiếm nhiều: fit_sheet gamma 0,79 làm viền, râu xám nhạt (như Hắc Sơn)
        shadow_runs=(45, 55, 39),           # bóng ô liu của khuôn 100770: chổi thò dưới bóng ở bước đi 0, 1, 10, 12 nên luật
                                            # hai đầu hàng không thấy bóng -> giày đen bị xoá, chân không ghim đất
        grid_note=_VIOLET + '\n\n' + _MATTE),
}

# Lượt thêm chi tiết như M31 bản 3 (`mob_job.py detail`): giữ hình, chỉ thêm lớp sáng thứ hai, dải vàng ở mép thật và chất
# liệu riêng của con.
DETAIL = {
    'huyet_lien': 'each big petal with two or three soft vein lines running from the base toward the tip and a lighter '
                  'pink rim along its edge, the inner petals around the face a shade darker crimson, the leaf pads with '
                  'one clean centre vein each and a lighter green edge, a white gloss on the top petals; the gold band '
                  'gets one engraved line.',
    'mat_tuong': 'the painted mask with crisper paint shapes (a thin gold line separating the red and black areas, a white '
                 'gloss on the forehead and cheeks), the robe with a few big smooth folds and a darker crimson lining '
                 'visible inside the wide sleeves, the war fan with clear rib lines and a lighter crimson edge on each '
                 'paper fold, the headdress with one row of small round gold studs on its band.',
    'xich_ma_tuong': 'clear muscle shapes on the arms, chest and belly (a few big smooth forms with shading, not many small '
                     'lines), the chain links each with a white gloss on the iron and a bright pale-yellow hot centre in '
                     'the glowing seams, the spiked ball with a lit edge, the horns with two or three ridge rings and a '
                     'darker base band; the gold belt gets one row of small round studs.',
    'ma_troi': 'the flame body drawn with three clean inner colour layers (deep teal at the outer edge, bright aqua, a pale '
               'mint core around the face), each layer a clean shape with a soft edge line, a crisp white gloss on the '
               'top-left of the body, the spirit orbs each with a white gloss dot and a darker teal rim, the bead necklace '
               'with a small gloss on each bead.',
    'cot_binh': 'the skull with a few clean crack lines and a white gloss on the dome, the bones with a lighter top edge '
                'and a darker underside, the cape with two or three big ragged folds and a lighter teal rim, the jade '
                'shield with a smooth inner ring around the boss and a white gloss, the helmet with one row of small round '
                'studs on its gold band, the cyan eye-lights with a pale centre.',
    'phan_quan': 'the robe with a few big smooth folds and a lighter violet rim light on the shoulders and sleeves, the '
                 'hat wings with a thin gold rim and a gloss, the beard with a few big clean flowing locks, the brush '
                 'handle with a white gloss and the ink tip with a soft dark-to-black gradient, the ledger with visible '
                 'page edges; the gold belt gets one engraved line.',
}
for _k, _d in DETAIL.items():
    SPECS[_k]['detail'] = _d
for _s in SPECS.values():
    _s.setdefault('grid_note', _MATTE)
# lượt lưới 1 (11/12): Ma Tướng mất chùy gai từ ô 2 (khuôn hổ 101010 đánh bằng vuốt); Cốt Binh đi bộ đổi chỗ khiên, giáo
SPECS['xich_ma_tuong']['grid_note'] += (' WEAPON IN EVERY CELL: the black iron chain with the spiked iron ball always hangs '
                                        'from its right fist, the same size as in cell 1; in the attack cells it swings the '
                                        'spiked ball on the chain instead of clawing. Never drop the ball.')
SPECS['cot_binh']['grid_note'] += (' WEAPONS IN EVERY CELL: the round jade shield stays strapped on the front arm in front of '
                                   'the body, at the same place and size as in cell 1, and the bone spear is held the same way '
                                   'as in cell 1 in every walk frame; only the legs and the cape move.')
