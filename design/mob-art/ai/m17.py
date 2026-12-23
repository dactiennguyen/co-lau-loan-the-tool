"""Quái M17 Mẫu Sơn (núi đất đỏ, sương mù, cỏ tranh, hoa đào, hoa hồi, tuyết mùa đông). Khỉ Đá (102000) ở ai/khi_da.
Mỗi mục: n = số tấm trận (n+8 đi bộ, n+9 .fx trận), base = tấm trận của quái khuôn (cùng dáng), desc = tả cho Codex.
Mỗi con vẽ mới, không con nào là bản đổi màu của con khác (người dùng 05/12: bỏ Sơn Dương Tuyết, 102020 = Báo Gấm)."""

SPECS = {
    'son_duong': dict(
        own_shadow='fit', matte=True, full_key=(2,), more_pad=40,
        n=102010, base=100350, name='Sơn Dương Mù Sương', prompt_name='Son Duong Mu Suong (Mau Son Misty Serow)',
        desc='a chibi mountain serow (a stocky wild mountain goat) on all four legs, warm dark brown shaggy fur on the back '
             'with a big fluffy cream-white mane on the neck and a pale cream muzzle, short sharp curved horns in dark '
             'blue-grey with gloss, long ears, a short tuft of tail, small dark hooves, a small brass bell on a red cord around '
             'its neck, two soft wisps of pale blue-white mist curling around its front hooves.',
        trail='pale misty white and light sky blue with a few small sparkles'),
    'bao_gam': dict(
        own_shadow='fit', matte=True, crumbs=260, hue=[(275, 328, 0, 0.15)],
        n=102020, base=100440, name='Báo Gấm Mẫu Sơn', prompt_name='Bao Gam Mau Son (Mau Son Clouded Leopard)',
        desc='a chibi clouded leopard prowling low on four legs like the big cat in the picture, warm grey-tan fur with big '
             'dark-edged cloud-shaped blotches on its back and sides, a very long thick ringed tail, a cream chest and '
             'muzzle, long upper fangs, big fierce green anime eyes, small round ears, a red and white woven Dao-style '
             'band with a small silver coin tied around one front leg, a few wisps of pale mountain mist around its paws.',
        trail='misty white and pale grey-blue with a few small silver sparkles',
        # vạch đất Codex quanh vòng sương: dọn cao 30 px trên bóng, vạch tới 10 px (mob_build.cut); móc sương nhỏ ở mũi chân
        # là sương tả trong desc, giữ (xoá theo màu xám trắng thì mất luôn đồng xu bạc)
        ground_up=30, ground_thick=10),
    'hoa_mi': dict(
        n=102030, base=100000, name='Họa Mi Đào', prompt_name='Hoa Mi Dao (Peach Blossom Songbird)',
        desc='a chubby round chibi hwamei songbird standing on two orange legs, warm olive-brown and russet feathers, a '
             'cream-yellow belly, the famous bright white "spectacles" stripe around each eye running back toward the neck, '
             'a short yellow beak open in an angry cry, a short fanned tail, a small twig with two pink peach blossoms '
             'tucked under one wing.',
        trail='soft pink peach petals and a pale pink swoosh'),
    'ran_luc': dict(
        n=102040, base=100520, name='Rắn Lục Sương', prompt_name='Ran Luc Suong (Frost Green Pit Viper)',
        desc='a chibi pit viper reared up in an S-curve, bright jade-green scales with a darker green zigzag stripe along the '
             'back, a pale yellow segmented belly, a wide triangular head with big round anime eyes, a forked pink tongue, a '
             'short red tail tip, a few small pale blue frost crystals on the top of its head like a little crown.',
        trail='icy pale blue and jade green with small frost crystals'),
    'heo_hoi': dict(
        n=102050, base=100010, name='Heo Rừng Hồi', prompt_name='Heo Rung Hoi (Star Anise Wild Boar)',
        desc='a chibi wild boar on four short legs, round body with tan-brown fur, a spiky dark red-brown mane along the back, '
             'a pink snout, two big curved cream tusks, small pointed ears, big angry anime eyes, two large star-anise-shaped '
             '(eight-pointed star) patterns in deep red-brown on its flank, a small bundle of star anise pods tied with '
             'red string on its back.',
        trail='warm red-brown and gold with a few tumbling star anise pods'),
    'gau_ngua': dict(
        n=102060, base=100290, name='Gấu Ngựa Mẫu Sơn', prompt_name='Gau Ngua Mau Son (Mau Son Moon Bear)',
        scale=0.75,  # 07/12: khuôn Đại Địa Cự Hùng (M21) cao 121 → ~91; quái gốc trung vị 88, M1–M14 cao nhất 107
        desc='a big chibi Asiatic black bear standing on two legs, dark slate-blue fur (not pure black) with lighter blue '
             'highlights, the famous big white V-shaped crescent mark on its chest, a cream muzzle, round ears, big angry '
             'anime eyes, wearing a straw-yellow palm-leaf rain cape over its shoulders tied with red cord, holding a big '
             'oversized forest machete with a curved hooked tip and a wooden handle in the same place and angle as the '
             'sword in the picture.',
        trail='warm gold and white with a few small green leaves'),
    've_xich': dict(
        own_shadow='fit', matte=True, shadow_band=0, hue=[(238, 292, 0, 0.74, 0.97), (326, 368, 0, 0.88), (-8, 18, 0, 0.88)],
        # boss cuối chuỗi truyện, cấp 190, đỉnh Mẫu Sơn: Vệ Xích (101050, bị đánh bại ở Cổ Phong) cướp Thiên Ấn và hóa ma.
        # Khuôn 191050 = 101050 phóng 1,25 (mob_sheets.SCALED): cùng dáng, nhịp với Vệ Xích gốc nhưng to hơn quái thường.
        # Giữ nét nhận ra của Vệ Xích gốc (tóc đỏ dựng đuôi ngựa cao, trâm pha lê, vạch đỏ dưới mắt, đao Quan Đao chuôi vàng
        # cầm thấp), màu phe đỏ thẫm–đen như Phó Tướng Hắc Sơn và tàn quân.
        n=102140, base=191050, name='Vệ Xích Hóa Ma', prompt_name='Ve Xich Hoa Ma (Ve Xich the Demon-Corrupted Warlord)',
        # 06/12 bản 3: dải mẫu (cmd strip), quái mới hẳn, không sửa đè 101050; nét ít, giáp bản to (người dùng: "nhìn AI" =
        # sợi tóc, nếp nhăn, nét vụn, vảy dày, giáp rối). Bản 1–2 (sửa đè khuôn, giáp vảy) bị loại, đã xoá (06/12)
        refs=(100750, 100660, 100720), h=236, tall='about 1.3 times as tall as the references (he is a big boss)',
        desc='"Ve Xich Hoa Ma", a fallen rebel general who stole a heavenly seal and turned into a demon warlord. A young man '
             'with big spiky BRIGHT RED hair swept up into a tall high ponytail, a small violet crystal hair pin, two short '
             'red war-paint stripes under each eye, big violet anime eyes with a fierce frown, two small fangs. Heavy armour '
             'made of a few BIG smooth charcoal-black plates with broad crimson bands: a rounded breastplate with one round '
             'crimson gem, big round black shoulder plates with crimson rims and two short spikes each, a crimson waist sash, '
             'crimson boots. A thin bold violet crack line runs across the breastplate and one across each shoulder plate. '
             'A torn black cape with a crimson lining hangs behind him. At his belt hangs the heavenly seal "Thien An": a '
             'square gold seal with a small dragon knob on top and a red tassel, with a big white gloss. He holds a huge '
             'long-handled guandao glaive with both hands LOW across his front: a curly gold guard, a broad heavy blade of '
             'dark gunmetal grey with a crimson cutting edge and one violet crack line, the blade pointing down to the left '
             'with its tip a little above the ground line, the pole end sticking out behind him on the right. Main colours: '
             'bright red hair, charcoal black and crimson armour, gold, small violet accents.',
        trail='dark blue-violet and crimson fading to transparent, with a few small gold sparks',
        # nhịp đòn 101050 = [3, 3, 0, 0, 1, 1, 2, 2]: chém (có vệt) là bước 0, giơ đao là bước 3 (chữ mặc định gán vệt cho
        # bước cuối)
        cell_text={(1, 3): 'attack, first frame (wind-up): the glaive raised high over his shoulder ready to strike, '
                           'determined face',
                   (1, 0): 'attack, second frame: the strike itself, the glaive swung down in a big arc; draw the same size '
                           'and shape of slash trail as the placeholder in {trail}, fading to transparent at its tail',
                   (1, 1): 'attack, third frame: follow-through, the glaive blade low and forward, body leaning forward',
                   (1, 2): 'attack, last frame: recovering, the glaive coming back toward the standing pose'},
        key_edges=True,           # đỏ thẫm + tím gần magenta: key thường ăn lưỡi đao, mắt tím (mob_build.cut)
        shadow_runs=True,         # mũi đao 101050 thấp hơn bóng ở các bước chém: tìm elip bóng theo dải tối (base_shadow)
        keep_sat=True,            # đỏ + đen: giữ S như đỏ gốc 101050 (S trung vị 0.96), SOFT_S làm tóc thành hồng
        dark_body=True,
        no_green=True,            # không có màu lục: lỗ áo choàng Codex tô lục sẫm
        keep_shadow=True,         # nâng vùng tối không nâng bóng: lòng bóng khác mép, feet_gap đọc mép bóng là chân
        walk_fit=0.99,            # Codex vẽ đi bộ to hơn khuôn 5–13 %/ô (trận 0–5 %): đưa mọi ô về 0,99 × khuôn (đo cả bóng; ra cao ≈ đứng trận) (mob_job.fit_cells)
        # lưới v1 (bản sửa đè): Codex tô ánh tím của khe giáp đúng magenta nền -> cắt thành lỗ
        grid_note='COLOUR RULES for this character: the violet accents (eyes, hair pin, the thin crack lines) are a deep '
                  'BLUE-violet like #7A3CE6, never magenta, never pink, and NOTHING in the character may be the magenta '
                  'background colour. The black parts (armour plates, trousers, cape, the glaive blade) stay solid dark '
                  'charcoal. No glow and no haze around the cracks or the blade.'),          # quần, áo choàng, lưỡi đao đen/xám thép: strip_shadow chỉ xoá điểm tối trong elip bóng
}
