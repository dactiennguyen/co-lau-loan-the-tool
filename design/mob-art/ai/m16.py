"""Quái M16 Thiên Môn (cấp 150): cổng trời trên biển mây, bình minh hồng vàng, đền đài, đào tiên, mai trắng, tùng.
Mỗi mục: n = số tấm trận (n+8 đi bộ, n+9 .fx trận), base = tấm trận của quái khuôn (chỉ mượn dáng và nhịp), desc = tả cho
Codex. Mỗi con vẽ mới, không con nào là bản đổi màu của con khác (người dùng 05/12). Màu tả đậm, tươi: lần đầu tả "trắng
mây, đá trắng ngà" cho hợp cõi trời thì 5/7 con ra thân trắng nhạt (thân V ~0,94, S ~0,1), lệch style quái gốc."""

SPECS = {
    'tien_hac': dict(
        key_edges=True, matte=True, own_shadow='fit',
        n=102070, base=100210, name='Tiên Hạc', prompt_name='Tien Hac (Celestial Crane)',
        scale=0.75,  # 07/12 người dùng: quái to quá. Khuôn Gà Trống Yêu Tinh cao 106 (1,25 nhân vật) → ~80; chim gốc 42–59 (scale_out)
        desc='a chibi red-crowned crane standing on two long thin legs, pure white feathers with soft lavender-grey shading, '
             'black tail feathers and black neck, a bright red cap on its head, a long pale yellow-green beak, big fierce '
             'anime eyes, a small gold ribbon tied around its neck with a tiny jade pendant, a wisp of pink dawn cloud '
             'curling under its tail.',
        trail='white and pale gold with a few small cloud puffs'),
    'ho_tien': dict(
        n=102080, base=100380, name='Hồ Tiên Kiếm', prompt_name='Ho Tien Kiem (Sword Fox Immortal)',
        desc='a chibi fox spirit standing on two legs like a little swordsman, bright golden-orange fur with a cream chest '
             'and cream tips on its three fluffy tails, golden eyes, a red flame mark on the forehead, wearing a deep red '
             'daoist robe with gold trim and a jade-green sash, holding a straight jade-green immortal sword with a red '
             'tassel in the same place and angle as the weapon in the picture. Warm colours, nothing white except small '
             'highlights.',
        trail='jade green and gold with small pink petals'),
    'ngoc_tho': dict(
        key_edges=True, matte=True, dark_body=True, more_pad=24, own_shadow='fit', hue=[(272, 345, 14, 0.72, 1.06)],
        n=102090, base=100490, name='Ngọc Thố Thiên Tướng', prompt_name='Ngoc Tho Thien Tuong (Jade Rabbit General)',
        desc='a chibi moon rabbit general standing on two legs, soft lilac-pink fur with deeper pink shading (not white), '
             'long upright ears with rose insides, big red anime eyes with a fierce frown, wearing shining warm gold '
             'heavenly armour with a crescent moon emblem on the chest, small cloud-shaped shoulder plates and a short '
             'sky-blue cape, holding a big jade-green pestle-shaped war hammer in the same place and angle as the sword in '
             'the picture.',
        trail='pale gold and sky blue with a few small stars'),
    'dao_tien': dict(
        n=102100, base=100050, name='Đào Tiên Tinh', prompt_name='Dao Tien Tinh (Peach of Immortality Spirit)',
        desc='a round chubby chibi spirit shaped like a giant peach of immortality, sitting low like the creature in the '
             'picture, glossy saturated rose-pink skin fading to warm peach-orange at the bottom (not pale, not white), two '
             'big green leaves and a short brown stem on its head, a cheeky angry anime face with big eyes and a small '
             'fang, tiny stubby orange feet.',
        trail='peach pink and gold with a few small green leaves'),
    'ky_lan': dict(
        n=102110, base=100560, name='Kỳ Lân Lửa', prompt_name='Ky Lan Lua (Flame Qilin)',
        desc='a chibi qilin crouching on four legs like the big cat in the picture, a sleek body covered in jade-green '
             'scales with a warm yellow belly, a flowing curly mane, eyebrows and tail tip made of orange-red and gold '
             'flame-like curls (not white clouds), one short golden antler-horn on its forehead, big fierce anime eyes, '
             'small gold hooves.',
        trail='orange-red and gold flame curls'),
    'thach_su': dict(
        n=102120, base=101010, name='Ngọc Sư Gác Cổng', prompt_name='Ngoc Su Gac Cong (Jade Lion Gate Guardian)',
        scale=0.62,  # 07/12: khuôn boss Bạch Hổ cao 147,5 (to hơn mọi quái gốc) → ~91 như Voi Mập; quái thường không to bằng boss
        desc='a big chibi temple guardian lion standing on two legs like a brawler, its body made of glossy jade-green '
             'glazed ceramic with gold trim (not grey, not white stone), a big round curly mane of tight orange-gold spiral '
             'curls, big fierce anime eyes with gold irises, an open roaring mouth with small white fangs, a red silk sash '
             'with a gold bell around its waist, thick claws raised like the creature in the picture.',
        trail='jade green and gold with small sparks'),
    'thien_dang': dict(
        n=102130, base=100230, name='Thiên Đăng Yêu', prompt_name='Thien Dang Yeu (Sky Lantern Imp)',
        desc='a chibi flying sky lantern spirit floating in the air like the flying creature in the picture: a round red '
             'paper lantern body with gold ribs and a glowing warm yellow inside, two small red bat wings where the picture '
             'has wings, a grumpy anime face with big eyes and small fangs on the lantern, a gold tassel hanging below, a '
             'small flame flickering on top. No clouds, no halo.',
        trail='warm orange and gold sparks'),
}

# Tô lại 01/01 (giữ hình; mảng bóng có đổi sắc, không quá đậm; bỏ đốm sao và bóng nhựa). Đào Tiên, Thiên Đăng thêm hoa văn; năm con
# còn lại giữ màu và mọi chi tiết của bản đầu, chỉ chỉnh cách tô. Màu đã nằm trong ảnh Codex nên bản dựng giữ nguyên màu.
for _s in SPECS.values():
    for _o in ('matte', 'hue', 'dark_body'):
        _s.pop(_o, None)
    _s.update(flat=(2, 22, 2), soft_ink=True, raw_tone=True, shadow_out='rim', own_shadow='fit')
SPECS['thach_su']['shadow_h'] = 20   # bóng lúc đi dày như elip Codex vẽ, bàn chân nằm gọn trong bóng
