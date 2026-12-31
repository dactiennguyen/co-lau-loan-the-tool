"""Quái M31 Hỏa Diệm Sơn (cấp 210–228): núi lửa phía tây nam, khí đen cuối cùng của chuỗi Tuyết Lĩnh trốn vào lòng núi lửa;
đá núi lửa nâu đỏ, cát son, dung nham mảng phẳng sạch, hắc diện thạch tím đen (design/map-art/ai/m31/README.md). Mỗi con
một màu rực + vàng kim (skill art-style 07/12). Thứ tự = trái sang phải trên map (cấp tăng dần), như ai/m30.py.
Mỗi mục: n = số tấm trận (n+8 đi bộ, n+9 .fx trận), base = tấm trận của quái khuôn (chỉ mượn dáng và nhịp), desc = tả cho
Codex. Tím của khí đen tả lệch XANH tím (#5A2FD0), không magenta: nền Codex là magenta, tím hồng bị key ăn thành lỗ
(bài học Vệ Xích Hóa Ma, Hàn Băng Long). Mỗi con vẽ mới, không bản đổi màu."""

# Dọn nét như bộ M30 (ai/m30.py): làm nét khi lưới Codex mềm hơn khuôn, rồi clean_lines.
SHARPEN = (1, 60, 4)
CLEAN = (36, 3)
CLEAN_HARD = (44, 4)

# Đỏ cam ở S 0,48 (SOFT_S) thành hồng cá hồi: cáo, rắn, người đá nhìn hồng phấn chứ không phải lửa. Đích S thân 0,60 cho
# các con màu lửa (vẫn trong p25–p75 của quái gốc 0,43–0,71).
FIRE_S = 0.60

# Bản 2: Codex vẽ bóng xám ô liu nhạt dưới Nham Thạch, Hắc Diệm Binh; cắt nền ăn lỗ chỗ -> tả bóng đặc màu SHADOW.
_SHADOW = (' Under the feet a flat, fully opaque, very dark plum-brown ellipse shadow (#23121C), the same size and place as '
           'in the picture, never grey, never olive, never see-through.')
_HOT = ' Keep the colours rich and clearly saturated, warm and bright (not muddy, not brownish-dull).'
_VIOLET = ('COLOUR RULES for this character: every purple or violet part (flames, smoke, glow) is a deep BLUE-violet like '
           '#5A2FD0, never magenta, never pink, and NOTHING in the character may be the magenta background colour. No glow '
           'and no haze around the flames or the smoke: flames are clean flat shapes with a bold outline.')

# Bản 2 (08/12): chủ game chê bản 1 "hơi AI": xoắn vàng (filigree) rải khắp thân đá, giáp, mũ; huy hiệu, đĩa hoa văn vô
# nghĩa; Hắc Viêm Ma tối đục, khói tím mờ; vết nứt dung nham, mặt đá vụn và rối. Câu STYLE chung (skill art-style) đòi
# "gold filigree ... cloud swirls" nên bộ này thay bằng câu riêng: ít mảng to, vàng chỉ là dải trơn ở mép thật, độ chi
# tiết như Tuyết Hồ, Gấu Băng, Tuyết Nhân (M30). mob_job.with_style thay đoạn STYLE ở cả dáng đứng lẫn lưới.
STYLE = (
    'STYLE: bright, clean casual mobile-RPG monster sprite, like a hand-drawn chibi mascot. One bold, smooth, even outline '
    'around the whole character (a dark shade of the fill colour such as deep crimson, dark brown or dark indigo, never '
    'pure black) and thinner clean inner lines. FEW, BIG, SIMPLE SHAPES: the body is a handful of large smooth shapes, '
    'each with ONE smooth gradient (darker at the bottom, brighter toward the top-left) and one soft white gloss '
    'highlight. One rich saturated main colour plus gold trim. Gold appears ONLY as a few plain solid bands on real '
    'edges (a bracelet, a collar, a helmet rim, a belt, a horn), each one clean band with a simple highlight: NO swirls, '
    'NO filigree, NO scrolls, NO engraved or embossed patterns, inside the gold or anywhere else. NO emblems, NO '
    'medallions, NO runes, NO patterned discs or wheels, NO tiny ornaments. NO surface pattern or texture on fur, '
    'feathers, scales, rock, armour or skin: plain smooth colour with a gradient. NO grain, NO noise, NO blur, NO '
    'specks, NO smoke, NO haze, NO glow halo, NO jagged or lumpy lines, NO painterly strokes. A big, bright, readable '
    'face. Less detail rather than more: the amount of detail of a simple mobile-game mascot.')

SPECS = {
    'hoa_ho': dict(
        style=STYLE,
        soft_s=FIRE_S, sharpen=SHARPEN, clean=CLEAN,
        n=102270, base=100370, name='Hỏa Hồ', prompt_name='Hoa Ho (Flame Fox)',
        desc='a chibi fire fox prowling on four legs like the fox in the picture, plain smooth bright ORANGE-RED fur (one smooth '
             'gradient, deeper crimson on the back, lighter orange on top), a cream-yellow chest and muzzle, a huge fluffy '
             'tail whose tip turns into one big clean golden-yellow flame shape with a bold outline, big fierce golden anime '
             'eyes, pointed ears with yellow insides, one small flame-shaped tuft on each cheek, a plain gold collar band.'
             + _HOT,
        trail='orange and golden yellow with small ember sparks'),
    'nham_thach': dict(
        style=STYLE,
        soft_s=FIRE_S, sharpen=SHARPEN, clean=CLEAN_HARD,
        n=102280, base=101010, name='Nham Thạch Quái', prompt_name='Nham Thach Quai (Lava Rock Golem)',
        scale=0.62,  # khuôn boss Bạch Hổ Thống Lĩnh cao 252 → ~156 như Tuyết Nhân (M30): quái thường, không to bằng boss
        # bản 2 lần 1: tả "smooth rounded" thì ra người đất sét bóng, mất chất đá + dung nham: đá góc cạnh, nứt rộng rõ
        desc='a big chibi rock golem standing on two legs like a brawler: a body of SIX OR SEVEN BIG chunky rock blocks of '
             'warm REDDISH-BROWN volcanic rock with a few FLAT-CUT angular faces and slightly chipped corners like carved '
             'stone (a clear brick red-brown, each block one smooth gradient to a lighter terracotta top face, not grey, no '
             'small facets, no pebbles, no texture), with THREE wide bright glowing ORANGE-YELLOW lava cracks (one zigzag '
             'crack across the chest and one on each fist, each a clear shape with a pale yellow hot centre and a bold '
             'outline, not a web of small cracks), a round boulder head with big fierce glowing yellow anime eyes and a wide angry mouth showing orange '
             'lava inside, HUGE oversized round boulder fists raised like the creature in the picture, a plain gold band '
             'on each wrist, a plain brown rope belt. No buckle, no emblem, no disc.' + _HOT + _SHADOW,
        trail='orange and golden yellow with small rock chips and ember sparks'),
    'hoa_nha': dict(
        own_shadow='fit', matte=True,
        style=STYLE,
        soft_s=FIRE_S, sharpen=SHARPEN, clean=CLEAN,
        n=102290, base=100200, name='Hỏa Nha', prompt_name='Hoa Nha (Fire Crow)',
        # bản 1 (08/12): tả "đen ánh đỏ" thì Codex vẽ chim đỏ như phượng, cả bộ toàn đỏ cam: tả quạ đen rõ hơn
        desc='a chubby round chibi CROW (clearly a crow: a sleek black bird with a strong pointed beak) standing on two short '
             'gold legs like the bird in the picture, a SMOOTH ROUND body outline (no spiky feather fringe around the head '
             'or the chest), smooth glossy DARK CHARCOAL-BLACK feathers with a cool blue-grey sheen on top (a few big '
             'feather shapes with hard clean edges, not many small ones) and a thin crimson-red rim on the wing edge, a '
             'bright orange-yellow belly patch shaped like a flame, a crest of three clean flame feathers on its head '
             '(orange to yellow), the wing tip and tail ending in flat orange flame shapes with a hard outlined edge (no soft blend), a thick pointed gold beak open '
             'in an angry caw, big fierce yellow anime eyes. No horns, no rings, no ornaments.' + _HOT,
        fill_v=0.45,              # thân đen: đích V như quái gốc tối, không kéo xám
        fit_v=False, keep_shadow=True, no_green=True,
        trail='red-orange and golden yellow with small ember sparks'),
    'xich_diem_xa': dict(
        style=STYLE,
        soft_s=FIRE_S, sharpen=SHARPEN, clean=CLEAN,
        n=102300, base=100280, name='Xích Diệm Xà', prompt_name='Xich Diem Xa (Crimson Flame Cobra)',
        desc='a chibi cobra reared up with a wide hood like the snake in the picture, plain smooth bright SCARLET-RED skin '
             '(one smooth gradient, deeper crimson on the back, no scale texture), a warm yellow belly with a few big '
             'simple segments, the inside of the hood a smooth orange-to-yellow gradient with no pattern, a small crest of '
             'three orange flame-shaped fins on its head, big fierce golden anime eyes, two small white fangs, a forked '
             'orange tongue, one plain gold band around its neck below the hood.' + _HOT,
        trail='scarlet and golden yellow with small ember sparks'),
    'hac_diem_binh': dict(
        own_shadow='fit', matte=True, shadow_band=6, hue=[(238, 292, 0, 0.76)], more_pad=24,
        style=STYLE,
        sharpen=SHARPEN, clean=CLEAN_HARD,
        n=102310, base=100640, name='Hắc Diệm Binh', prompt_name='Hac Diem Binh (Black-Flame Possessed Soldier)',
        desc='a chibi soldier possessed by a cursed black qi, standing like the swordsman in the picture: a stern young '
             'man with pale grey skin, spiky dark hair, big glowing blue-violet anime eyes with a fierce frown, wearing a '
             'suit of armour made of a few BIG smooth glossy dark SLATE-GREY plates (charcoal at the bottom, a clear '
             'lighter blue-grey gradient on top with a white gloss, readable, not pitch black) each with one plain gold '
             'rim band (a round breastplate, big round shoulder plates, a helmet with a short crimson plume), a plain '
             'crimson waist sash, holding a big broad sword with a plain gold guard and a dark slate blade with a '
             'blue-violet edge, in the same place and angle as the weapon in the picture. Two or three clean flat '
             'blue-violet flame tongues with a bold outline rise from his shoulders. No crack lines, no emblems, no '
             'patterns. Main colours: slate-grey armour, gold rims, crimson sash, blue-violet accents.' + _SHADOW,
        trail='blue-violet and white fading to transparent, with a few small gold sparks',
        key_edges=True,           # tím xanh gần magenta: key thường ăn mép (như Vệ Xích, Hàn Băng Long)
        dark_body=True,           # giáp đen như Phó Tướng Hắc Sơn / Vệ Xích Hóa Ma
        fill_v=0.45,              # thân giáp đen: đích V như quái gốc tối 100750 (Hắc Sơn 0,45), không kéo về 0,58
        fit_v=False,              # như Hắc Sơn: fit_sheet kéo giáp đen thành xám
        keep_shadow=True, no_green=True, sharpen_passes=1,
        # bóng khuôn 100640 xám vừa (98, 98, 98), sáng hơn ngưỡng tối của luật hai đầu / dải tối: luật thường không thấy
        # bóng ở bước đi (kiếm che), shadow_runs=True chỉ thấy khúc giữa nên bóng Codex còn hai đầu thành vành khuyên.
        # Tìm theo màu (như duel.py 100660): elip đủ 65..167 ở dáng đứng, 46..145 mọi bước đi (mob_job.union_shadow)
        shadow_runs=(98, 98, 98),
        grid_note=_VIOLET),
    'dung_nham_te': dict(
        style=STYLE,
        soft_s=FIRE_S, sharpen=SHARPEN, clean=CLEAN_HARD,
        n=102320, base=100160, name='Dung Nham Tê', prompt_name='Dung Nham Te (Lava-Back Rhino)',
        desc='a chibi rhinoceros on four short legs, heavy and low like the boar in the picture (keep that body shape), '
             'plain smooth warm SLATE-BROWN hide with a reddish tint (one smooth gradient to lighter terracotta on top, no '
             'texture, no pattern), a big round body, small round ears, big angry golden anime eyes, one big curved plain '
             'GOLD horn on its nose and a small one behind it, and along its back a ridge of THREE BIG smooth glossy '
             'dark-red rock plates with one bright ORANGE-YELLOW lava seam between each pair, and two or three clean flat '
             'flame shapes rising from the ridge where the picture has its mane, a short tail with a small flame tip, a '
             'plain gold band on each front leg. Nothing on the shoulder: no wheel, no disc, no emblem.' + _HOT,
        trail='orange and golden yellow with small rock chips and ember sparks'),
    'hoa_mon_ve': dict(
        style=STYLE,
        soft_s=FIRE_S, sharpen=SHARPEN, clean=CLEAN_HARD,
        n=102330, base=100480, name='Hỏa Môn Vệ', prompt_name='Hoa Mon Ve (Fire Gate Guardian)',
        desc='a chibi gate guardian standing guard in the same pose as the warrior in the picture: a stern young man with '
             'warm tan skin, big fierce amber anime eyes, wearing a suit of armour made of a few BIG smooth glossy '
             'CRIMSON-RED lacquer plates (a plain round breastplate, big round shoulder plates), each with one plain gold '
             'rim band, a plain gold helmet with two short curved gold horns and a red plume, a dark red waist sash, '
             'holding a long halberd with a gold shaft and a big crescent blade of dark obsidian with a bright '
             'orange-yellow edge, in the same place and angle as the staff in the picture. No emblem on the chest, no '
             'engraving, no pattern on the plates. Main colours: crimson red, gold, small obsidian accents.' + _HOT,
        trail='crimson and golden yellow with small ember sparks'),
    'hac_viem_ma': dict(
        own_shadow='fit', matte=True, hue=[(238, 292, 0, 0.76)],
        style=STYLE,
        sharpen=SHARPEN, clean=CLEAN_HARD,
        # boss nhiệm vụ cuối M31, cấp 228: khí đen cuối cùng của Thiên Ấn trốn vào lòng núi lửa, hút lửa thành ma. Cỡ như boss
        # M17/M30: khuôn 190750 = 100750 ×1,25 (mob_sheets.SCALED), đứng cầm kiếm, áo choàng thành khói.
        n=102340, base=190750, name='Hắc Viêm Ma', prompt_name='Hac Viem Ma (Black-Flame Demon)',
        desc='"Hac Viem Ma", a demon born from the last cursed black qi, standing like the caped swordsman in the picture '
             '(a chibi demon, big head, short stocky body), with a CLEAR SOLID SILHOUETTE (no smoke, nothing fuzzy): a '
             'hooded cloak of solid DEEP INDIGO cloth (dark indigo at the bottom, a smooth clearly LIGHTER blue-indigo '
             'gradient on the hood and shoulders with one white gloss highlight), the cloak hem ending in four or five '
             'clean blue-violet flame tongues with a bold outline; under the hood a READABLE face: a smooth charcoal-grey '
             'face with big fierce glowing yellow anime eyes, a frowning brow and a small fanged mouth, two curved plain '
             'GOLD horns through the hood; one plain gold band on the hood rim and one on each wrist; clawed charcoal-grey '
             'hands, short legs with dark boots. It holds a huge long sword with a blue-violet blade (a darker core and a '
             'bright edge) and a plain gold guard, in the same place and angle as the sword in the picture. A few clean '
             'blue-violet flame tongues on its shoulders. No medallion, no rune, no emblem, no smoke. Main colours: deep '
             'indigo, blue-violet flames, gold.',
        trail='blue-violet and white fading to transparent, with a few dark indigo wisps and small gold sparks',
        key_edges=True,
        dark_body=True,
        fill_v=0.45,
        fit_v=False, no_green=True, sharpen_passes=1,
        keep_shadow=True,         # thân tối: nâng vùng tối không nâng bóng (như Vệ Xích)
        # kiếm khuôn 100750 thấp ngang bóng (như Vệ Xích): dải tối liền lấy cả kiếm (elip cột 15..176) nhưng xoá trọn bóng Codex
        # dưới mũi kiếm. Thử tìm theo màu bóng khuôn (32, 62, 38) (08/12): elip đúng dưới chân nhưng còn vệt bóng Codex dưới
        # mũi kiếm ở bước đi và dáng đứng mất bóng -> giữ True
        shadow_runs=True,
        walk_fit=0.99,            # như Vệ Xích / Hàn Băng Long: Codex vẽ đi bộ to hơn khuôn
        grid_note=_VIOLET),
}

# Bản 3 (08/12): chủ game xem bản 2 "đúng hướng nhưng hơi trơn", chọn "Thêm chút chi tiết": `mob_job.py detail` cho Codex
# sửa đè dáng đứng bản 2 (stand_plain.png), giữ hình, chỉ thêm lớp sáng thứ hai, dải vàng ở mép thật và chất liệu riêng
# của con (danh sách chủ game duyệt), tới mức chi tiết của Tuyết Hồ, Gấu Băng, Tuyết Nhân (M30).
DETAIL = {
    'hoa_ho': 'soft layered fur tufts on the chest and on the cheeks (a few big clean tufts, not hair strands), a darker '
              'crimson back fading to bright orange, and the tail flame drawn with two or three inner colour layers '
              '(crimson at the root, orange, then bright yellow at the tip), each layer a clean shape with an outline; the '
              'gold collar band gets one engraved line.',
    'nham_thach': 'two or three more bright glowing lava cracks (clean zigzag shapes with a pale yellow hot centre) on the '
                  'shoulders and thighs, a few small chipped rock edges on the shoulder blocks, each rock face with a '
                  'lighter top plane and a darker side plane; the gold wrist bands get one row of small round studs.',
    'hoa_nha': 'two or three clear layers of big feathers on the wing and on the tail (dark charcoal with a blue-grey gloss '
               'edge on each feather), the flame tips of the wing and tail and the head crest drawn with inner colour '
               'layers (red, orange, yellow) as clean shapes; a white gloss on the round head.',
    # lần 1 gần như không đổi so với bản 2: tả rõ hơn từng chỗ thêm
    'xich_diem_xa': 'CLEARLY VISIBLE wide belly scale bands all along the yellow belly and the front of the neck (each band '
                    'a smooth shape with a darker orange line between bands and a lighter top edge), a darker crimson '
                    'stripe along the whole back and the tail fading to bright scarlet on the sides, the inside of the hood '
                    'with a darker orange border band along its rim, a soft rim light along the back of the hood, the head '
                    'crest fins with two inner colour layers (orange, yellow), and the gold neck band gets one engraved '
                    'line.',
    'hac_diem_binh': 'the armour split into clear plates (breastplate, shoulder plates, arm guards, greaves), each plate with '
                     'a thin plain gold rim and a white gloss, a short glowing blue-violet trail streaming back from each '
                     'eye (a clean flat shape), the sword blade with a lit blue-violet edge, the shoulder flames with two '
                     'inner colour layers.',
    'dung_nham_te': 'thicker hide folds at the neck, the shoulders and the leg joints (a few smooth curved fold lines with '
                    'shading), a few glowing orange-yellow cracks on the back rock plates, the gold horn with a white '
                    'gloss and a darker base band, and the gold leg bands get one row of small round studs.',
    'hoa_mon_ve': 'the armour split into clear lacquer plates (breastplate, shoulder plates, arm guards, thigh guards, '
                  'greaves), each plate with a plain gold rim and a white gloss, the helmet rim with one row of small round '
                  'studs, and a cleaner halberd: the crescent blade with a gold rim and a bright orange-yellow lit edge, '
                  'the shaft with two gold bands.',
    # lần 1: lửa thành vết in trên mặt mũ trùm, vệt mắt thành lông mi -> lửa mọc RA NGOÀI mép mũ, mắt không lông mi
    'hac_viem_ma': 'three or four clean blue-violet flame wisps rising OUTWARD from the outer edge of the hood, part of '
                   'the silhouette (flat shapes with an outline; NOT marks painted on the hood surface, the hood surface '
                   'stays plain smooth indigo), gold rims at the base of the horns, the yellow eyes glowing brighter with '
                   'a pale yellow centre (no eyelashes, no marks around the eyes), the cloak with a few big smooth folds '
                   'and a rim light, the sword blade with a bright pale-violet lit edge along its whole length and a '
                   'darker core.',
}
for _k, _d in DETAIL.items():
    SPECS[_k]['detail'] = _d

# Tô lại 31/12 theo cách của M33 (giữ hình; mảng bóng có đổi sắc, không quá đậm; mỗi con một màu chính và một loại hoa văn; bỏ bóng
# nhựa và đinh tán): màu đã nằm trong ảnh Codex nên bản dựng giữ nguyên màu, bỏ các đường chỉnh màu của lượt trước.
for _s in SPECS.values():
    for _o in ('clean', 'sharpen', 'sharpen_passes', 'hue', 'soft_s', 'matte', 'fill_v', 'shadow_band', 'no_green'):
        _s.pop(_o, None)
    _s.update(flat=(2, 22, 2), soft_ink=True, raw_tone=True, shadow_out='rim', own_shadow='fit')
SPECS['xich_diem_xa'].update(more_pad=40, bleed=24)    # mũi tên lửa thò sang khe giữa hai ô, bị xén đuôi
