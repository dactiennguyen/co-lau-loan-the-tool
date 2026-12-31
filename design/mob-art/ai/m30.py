"""Quái M30 Tuyết Lĩnh (cấp 190–208): núi tuyết phương bắc, khí đen của Thiên Ấn làm cả núi đóng băng; băng xanh, trắng,
xanh két đậm, mỗi con một màu rực + vàng kim (skill art-style 07/12). Thứ tự = trái sang phải trên map (cấp tăng dần).
Mỗi mục: n = số tấm trận (n+8 đi bộ, n+9 .fx trận), base = tấm trận của quái khuôn (chỉ mượn dáng và nhịp), desc = tả cho
Codex. Màu tả đậm, tươi (bài học M16: tả "trắng" thì Codex ra thân trắng nhạt V ~0,94, lệch style): con tuyết vẫn tả
lông/vảy XANH BĂNG đậm, trắng chỉ ở mảng nhỏ. Mỗi con vẽ mới, không bản đổi màu."""

# Dọn nét như quái tỷ thí (ai/duel.py, người dùng duyệt 06/12): làm nét khi lưới Codex mềm hơn khuôn (< 0,95×), rồi
# clean_lines (sạn, chấm, viền đứt). Lần dựng đầu (08/12) sạn 1,3–12 so khuôn 0,7–3,5: lông xù, vảy, giáp hoa văn Codex vẽ vụn.
# Thử tô mảng cả tấm (lọc trung vị + MEDIANCUT + mode ở cỡ tấm, skill art-style "Sprite nhỏ"): Tuyết Nhân xỉn, lốm đốm hơn → bỏ.
SHARPEN = (1, 60, 4)
CLEAN = (36, 3)
CLEAN_HARD = (44, 4)     # như Hắc Sơn: giáp hoa văn / vảy / lông vụn còn sạn 4,4–5,4 sau CLEAN (khuôn 0,8–3,5)

_COLD = ' Keep the colours rich and clearly saturated (not pale, not washed-out white).'

SPECS = {
    'tuyet_ho': dict(
        own_shadow='fit', matte=True, shadow_band=12, crumbs=260,
        sharpen=SHARPEN, clean=CLEAN,
        n=102190, base=100350, name='Tuyết Hồ', prompt_name='Tuyet Ho (Snow Fox)',
        desc='a chibi snow fox prowling on four legs like the fox in the picture, soft ICY SKY-BLUE fur (a clear light blue, '
             'not white) with deeper cobalt-blue shading on the back, a cream-white chest and muzzle, a huge fluffy tail '
             'whose tip turns into glossy deep-blue ice crystals, big fierce golden anime eyes, pointed ears with blue '
             'insides, a small gold collar with a round jade-blue bead.' + _COLD,
        trail='icy sky blue and white with small snowflake sparkles'),
    'bang_tuoc': dict(
        sharpen=SHARPEN, clean=CLEAN,
        n=102200, base=100190, name='Băng Tước', prompt_name='Bang Tuoc (Ice Crystal Sparrow)',
        desc='a chubby round chibi sparrow standing on two short gold legs like the bird in the picture, bright TURQUOISE-CYAN '
             'feathers with deeper teal shading, a pale aqua belly, a crest of three glossy clear-blue ice crystal spikes on '
             'its head, wing tips and tail feathers ending in pointed blue ice crystals, a short gold beak open in an angry '
             'cry, big fierce anime eyes, a tiny gold ring on one leg.' + _COLD,
        trail='turquoise and white with small ice shards'),
    'soi_tuyet': dict(
        own_shadow='fit', matte=True, navy=True, shadow_band=6,
        sharpen=SHARPEN, clean=CLEAN,
        n=102210, base=100040, name='Sói Tuyết', prompt_name='Soi Tuyet (Frost Wolf)',
        desc='a chibi wolf on four legs like the wolf in the picture, STEEL-BLUE grey fur (a clear blue-grey, not white) with '
             'darker slate-blue shading on the back, a thick frosted mane of pale ice-blue spiky fur around the neck, a '
             'cream muzzle, big fierce red-orange anime eyes, long fangs, a torn crimson scarf with a gold clasp around its '
             'neck, small ice crystals on its claws.' + _COLD,
        trail='crimson and pale ice blue with small sparks'),
    'tuyet_nhan': dict(
        sharpen=SHARPEN, clean=CLEAN,
        n=102220, base=101010, name='Tuyết Nhân', prompt_name='Tuyet Nhan (Snow Yeti)',
        scale=0.62,  # khuôn boss Bạch Hổ Thống Lĩnh cao 252 → ~156 như Ngọc Sư Gác Cổng (M16): quái thường, không to bằng boss
        desc='a big chibi yeti standing on two legs like a brawler, shaggy PALE ICE-BLUE fur (a clear cool blue like '
             '#8DB4F0 with deeper cornflower-blue shading; NOT purple, NOT violet, NOT lavender, not white) in big smooth '
             'tufts, the same blue on the top of the head, a dark navy-blue face with a wide angry mouth and two small white fangs, big '
             'fierce icy-yellow anime eyes, HUGE oversized fists covered in glossy blue ice like boxing gloves, raised like '
             'the creature in the picture, thick gold arm rings, a rope belt with a small bronze drum-pattern buckle.' + _COLD,
        trail='pale periwinkle blue and white with small ice shards'),
    'bang_tinh': dict(
        sharpen=SHARPEN, clean=CLEAN,
        n=102230, base=100230, name='Băng Tinh', prompt_name='Bang Tinh (Ice Crystal Spirit)',
        desc='a chibi ice crystal spirit floating in the air like the flying creature in the picture: a chunky faceted body '
             'of glossy DEEP CYAN-BLUE ice crystal with lighter aqua facets, a glowing warm golden core shining through its '
             'chest, a grumpy anime face with big eyes on the front of the crystal, two small pointed ice-crystal wings '
             'where the picture has wings, a little gold crown-shaped cap on top, a few small ice shards orbiting it. No '
             'clouds, no halo.' + _COLD,
        trail='deep cyan and gold with small ice sparkles'),
    'gau_bang': dict(
        sharpen=SHARPEN, clean=CLEAN_HARD,
        n=102240, base=100140, name='Gấu Băng', prompt_name='Gau Bang (Ice Armour Bear)',
        desc='a chibi polar bear walking on all four legs, heavy and low like the big animal in the picture, cream fur with '
             'soft blue-grey shading, a big rounded body, small round ears, big angry anime eyes, a black nose, and a heavy '
             'armour of glossy DEEP TEAL ice shards growing along its back, shoulders and head like spiky plates, with gold '
             'bands where the plates meet.' + _COLD,
        trail='deep teal and white with small ice shards'),
    'han_binh': dict(
        own_shadow='fit', matte=True, shadow_band=6, hue=[(212, 262, 0, 0.76)],
        sharpen=SHARPEN, clean=CLEAN_HARD,
        n=102250, base=100690, name='Hàn Binh Băng Giáp', prompt_name='Han Binh Bang Giap (Frozen Ice-Armoured Soldier)',
        desc='a chibi soldier frozen by an evil spell, standing guard like the swordsman in the picture: a stern young man '
             'with pale blue skin, spiky dark navy hair with frost on the tips, big glowing ice-blue anime eyes with a '
             'fierce frown, wearing a full suit of armour made of a few BIG smooth glossy COBALT-BLUE ice plates with gold '
             'trim (a round breastplate, big round shoulder plates, a helmet with a short red plume), a crimson waist sash, '
             'holding a long spear with a gold shaft and a big crystal-blue ice spearhead in the same place and angle as the '
             'sword in the picture.' + _COLD,
        trail='cobalt blue and white with small ice sparkles',
        shadow_runs=True,         # mũi giáo khuôn 100690 thấp ngang bóng: luật hai đầu hàng tối không thấy bóng (như Vệ Xích)
        # nhịp đòn 100690 = [3, 3, 0, 0, 1, 1, 2, 2] như 101050 (Vệ Xích): bước 3 là giơ giáo, bước 0 là đâm (có vệt)
        cell_text={(1, 3): 'attack, first frame (wind-up): the spear raised high over his shoulder ready to strike, '
                           'determined face',
                   (1, 0): 'attack, second frame: the strike itself, the spear swung down in a big arc; draw the same size '
                           'and shape of slash trail as the placeholder in {trail}, fading to transparent at its tail',
                   (1, 1): 'attack, third frame: follow-through, the spearhead low and forward, body leaning forward',
                   (1, 2): 'attack, last frame: recovering, the spear coming back toward the standing pose'}),
    'han_bang_long': dict(
        own_shadow='fit', matte=True, shadow_band=6, hue=[(275, 328, 0, 0.15)],
        sharpen=SHARPEN, clean=CLEAN_HARD,
        # boss nhiệm vụ cuối M30, cấp 208: rồng băng cổ bị phong dưới Băng Môn, khí đen Thiên Ấn đánh thức. Cỡ và khuôn như
        # boss M17 Vệ Xích Hóa Ma (191050 = 101050 ×1,25, mob_sheets.SCALED): cao hơn quái thường, đứng hai chân cầm vũ khí.
        n=102260, base=191050, name='Hàn Băng Long', prompt_name='Han Bang Long (Ancient Ice Dragon)',
        desc='"Han Bang Long", an ancient ice dragon standing upright on two legs like a warrior (a chibi dragon, big head, '
             'short stocky body, NOT a human): glossy ICY SKY-BLUE scales with deeper cobalt shading, a pale aqua segmented '
             'belly, a long dragon snout with two long gold whiskers, two big swept-back GOLD horns, a spiky crest of '
             'crystal-blue ice along its head and back, big fierce glowing gold anime eyes, small white fangs, a thick tail '
             'curling behind it, a broken gold seal-chain around one wrist. A few thin wisps of dark indigo-violet smoke curl '
             'around its shoulders and tail (the cursed qi). It holds a huge long-handled ice glaive with both claws LOW '
             'across its front: a gold dragon-head guard, a broad blade of clear blue ice with a white cutting edge, the '
             'blade pointing down to the left with its tip a little above the ground line, the pole end sticking out behind '
             'it on the right. Main colours: icy sky blue and cobalt, gold, small dark indigo-violet accents.' + _COLD,
        trail='icy blue and white fading to transparent, with a few dark indigo wisps and small gold sparks',
        cell_text={(1, 3): 'attack, first frame (wind-up): the glaive raised high over its shoulder ready to strike, '
                           'fierce face',
                   (1, 0): 'attack, second frame: the strike itself, the glaive swung down in a big arc; draw the same size '
                           'and shape of slash trail as the placeholder in {trail}, fading to transparent at its tail',
                   (1, 1): 'attack, third frame: follow-through, the glaive blade low and forward, body leaning forward',
                   (1, 2): 'attack, last frame: recovering, the glaive coming back toward the standing pose'},
        key_edges=True,           # tím chàm của khí đen gần magenta: key thường ăn mép (như Vệ Xích)
        shadow_runs=True,         # mũi đao khuôn 101050 thấp hơn bóng ở bước chém: tìm elip bóng theo dải tối
        walk_fit=0.99,            # như Vệ Xích: Codex vẽ đi bộ to hơn khuôn
        grid_note='COLOUR RULES for this character: the dark smoke wisps are a deep BLUE-indigo like #3A2A8C, never magenta, '
                  'never pink, and NOTHING in the character may be the magenta background colour. No glow and no haze '
                  'around the smoke or the blade.'),
}

# Tô lại 31/12 (giữ hình; mảng bóng có đổi sắc, không quá đậm; bỏ đốm sao, bóng nhựa và sắc tím). Tuyết Hồ và Sói Tuyết đổi màu và
# hoa văn; sáu con còn lại giữ màu và mọi chi tiết của bản đầu, chỉ chỉnh cách tô. Màu đã nằm trong ảnh Codex nên bản dựng giữ
# nguyên màu, bỏ các đường chỉnh màu của lượt trước.
for _s in SPECS.values():
    for _o in ('clean', 'sharpen', 'sharpen_passes', 'hue', 'soft_s', 'matte', 'fill_v', 'shadow_band', 'no_green', 'navy', 'crumbs'):
        _s.pop(_o, None)
    _s.update(flat=(2, 22, 2), soft_ink=True, raw_tone=True, shadow_out='rim', own_shadow='fit')
SPECS['tuyet_ho']['shadow_out'] = 1.2    # viền chân mảnh
