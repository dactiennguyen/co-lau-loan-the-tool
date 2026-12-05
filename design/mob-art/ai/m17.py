"""Quái M17 Mẫu Sơn (núi đất đỏ, sương mù, cỏ tranh, hoa đào, hoa hồi, tuyết mùa đông). Khỉ Đá (102000) ở ai/khi_da.
Mỗi mục: n = số tấm trận (n+8 đi bộ, n+9 .fx trận), base = tấm trận của quái khuôn (cùng dáng), desc = tả cho Codex.
Mỗi con vẽ mới, không con nào là bản đổi màu của con khác (người dùng 05/12: bỏ Sơn Dương Tuyết, 102020 = Báo Gấm)."""

SPECS = {
    'son_duong': dict(
        n=102010, base=100350, name='Sơn Dương Mù Sương', prompt_name='Son Duong Mu Suong (Mau Son Misty Serow)',
        desc='a chibi mountain serow (a stocky wild mountain goat) on all four legs, warm dark brown shaggy fur on the back '
             'with a big fluffy cream-white mane on the neck and a pale cream muzzle, short sharp curved horns in dark '
             'blue-grey with gloss, long ears, a short tuft of tail, small dark hooves, a small brass bell on a red cord around '
             'its neck, two soft wisps of pale blue-white mist curling around its front hooves.',
        trail='pale misty white and light sky blue with a few small sparkles'),
    'bao_gam': dict(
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
        desc='a big chibi Asiatic black bear standing on two legs, dark slate-blue fur (not pure black) with lighter blue '
             'highlights, the famous big white V-shaped crescent mark on its chest, a cream muzzle, round ears, big angry '
             'anime eyes, wearing a straw-yellow palm-leaf rain cape over its shoulders tied with red cord, holding a big '
             'oversized forest machete with a curved hooked tip and a wooden handle in the same place and angle as the '
             'sword in the picture.',
        trail='warm gold and white with a few small green leaves'),
}
