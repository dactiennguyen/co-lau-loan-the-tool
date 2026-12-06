"""Cánh mới (docs/remake/wing-pet-art.md mục 6). Mỗi cánh: tấm mới, khuôn (giữ chỗ khung, cỡ khung, .fx), tả cho Codex.
tone = (nhân S, gamma V, nhân V) áp chung cho mọi bức vẽ của tấm khi build (mob_build.adjust), None = giữ màu Codex."""

SPECS = {
    'phuong': dict(
        sheet=130200, base=130000, name='Cánh Phượng Hoàng', base_name='Cánh Tiên', icon_base=163,
        short='pale cream feathers at the root turning orange then crimson toward the tips, two gold eye-spots, red-orange outline',
        base_look='white feathers turning sky blue toward the tips, a medium-blue outline',
        desc=('a PHOENIX wing made of layered feathers, with THE SAME FEATHER LAYOUT AS THE ORIGINAL: the same number of '
              'feathers, the same big simple rounded shapes (two rows of big rounded covert feathers on the upper arm, then about '
              'eight long primaries), the primaries slightly curved and flowing like a phoenix tail. COLOURS '
              'follow the original\'s light-to-colour logic: where the original is white (the upper arm and the coverts) the new '
              'wing is a very pale warm cream / pale gold with soft white highlights; the primaries go from warm orange in the '
              'middle to soft crimson red, each primary ending in a pale golden tip. Two small gold eye-spots (a gold oval with '
              'a small crimson centre) on two of the long primaries. Soft, light, airy colours like the original, not '
              'saturated, not neon'),
        line=('the outline is a medium RED-ORANGE, a bit darker and duller than the darkest fill (about rgb(178, 66, 38)), '
              'the same weight as the blue outline of the original (about as thick, soft-edged and even); the inner lines '
              'between feathers are a lighter tint of the fill colour, soft and tapered, like the pale blue inner lines of the '
              'original; no thin shaft lines inside the feathers'),
        tone=(0.88, 1.0, 1.0), outline=((190, 74, 56), 2.4, 0.35),   # thân S 0,63 -> ~0,55 (khuôn 0,23–0,44 vì nhiều trắng); viền vẽ lại trơn đều, V 0,75 như khuôn
    ),
    'thanhlong': dict(
        # bản 2 (05/12 tối): bản 1 là dáng cánh dơi của Cánh Quỷ đổi màu (đã xoá), người dùng muốn vẽ khác hẳn.
        # Giữ chỗ khung và nhịp .fx của 130100 (dang thấp ngang lưng); dáng mới: cánh vây rồng phương Đông.
        sheet=130300, base=130100, name='Cánh Thanh Long', base_name='Cánh Quỷ', icon_base=164, root='left',
        draw_first=True, align=False, grid_prompt='grid2.txt',
        short='an eastern dragon fin-wing: long sweeping gold-bronze spines, jade fins with cloud-scroll edges, jade-gold scale plates',
        desc=('an EASTERN (Chinese) DRAGON FIN-WING: three or four long, gracefully SWEEPING, CURVED gold-bronze spines that fan out '
              'from the root and curl at their ends into small round cloud-scroll curls; between and below the spines, flowing '
              'JADE FIN MEMBRANES like the fins of a Chinese dragon, whose trailing edge is a row of soft rounded CLOUD-SCROLL '
              'scallops (ruyi cloud curls), never pointed spikes; near the root, a few big overlapping jade-and-gold SCALE PLATES '
              'drawn as clean shapes with a clean line each, and one small ivory horn spike at the root joint. Colours: spines '
              'warm gold with a bronze shadow side and a pale gold highlight; fins pale jade at the free edge going to a deeper '
              'teal near the spines, with only two or three soft fin-ray lines per fin; BIG, BOLD, SIMPLE shapes readable at small size, as simple and '
              'bold as the original game wing (few big cloud curls, not many small waves); the silhouette is long, flowing and '
              'rounded, and the whole wing has the dark teal outline all round, also along the fin edges'),
        line=('a very dark TEAL outline (about rgb(18, 50, 50)), even and smooth, like the dark outline of the original; inner '
              'lines (fin rays, scale edges) in a deeper teal or bronze, thin and tapered'),
        tone=(0.85, 1.0, 1.0), outline=((20, 52, 52), 2.6), shift={0: (0, -6)},
    ),
}
