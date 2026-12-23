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
    'tinhha': dict(
        # 07/12: phong cách chung mới (art-style), bản B đã duyệt (ai/style07/set/run_cosmos_b/out.png = ref.png của Codex).
        sheet=130400, base=130000, name='Cánh Tinh Hà', base_name='Cánh Tiên', icon_base=163,
        short='galaxy-filled feathers (indigo root, violet, magenta-pink tips) with tiny stars, gold filigree along the top bone',
        base_look='white feathers turning sky blue toward the tips, a medium-blue outline',
        desc=('the COSMOS wing shown in ref.png (the approved front-view design, ref.png is only a design and colour reference): '
              'feathers filled with a night-sky galaxy, deep indigo at the feather roots blending through royal blue and violet '
              'into magenta-pink nebula toward the tips, a few tiny white stars and small four-point sparkles and soft nebula '
              'swirls INSIDE each feather; feathers in THREE layers (short coverts darkest, then medium, then long primaries '
              'brightest), long and tapered with gently curled tips, the same number and layout of feathers as the original; '
              'a polished GOLD bone along the top edge of the wing that ends in a small curl at the wing tip, with two or three '
              'thin gold scrolls branching onto the coverts; one soft highlight per feather on the top-left side. No central '
              'ornament (this is a single wing worn on the back)'),
        line=('a deep navy-violet outline (about rgb(40, 24, 90)), bold, smooth and even all round, thinner inner lines between '
              'feathers in a deeper violet'),
        tone=None, outline=((40, 24, 90), 2.4), key_tight=True,
    ),
    'lienhoa': dict(
        # 22/12: ý tưởng v5 số 4 đã duyệt (ai/astra/v5/w4.png, cắt ra ai/lienhoa/ref.png): cánh ghép bằng cánh hoa sen.
        sheet=130500, base=130000, name='Cánh Liên Hoa', base_name='Cánh Tiên', icon_base=163,
        short='a wing of layered lotus petals, rose pink root to white-pink tips, a jade stem with a gold band along the top',
        base_look='white feathers turning sky blue toward the tips, a medium-blue outline',
        desc=('the LOTUS-PETAL wing shown in ref.png (the approved design of this very wing, the right wing; use it for the '
              'design and colours): instead of feathers the wing is made of broad pointed LOTUS PETALS placed exactly where the '
              'original has its feathers (the same number and layout), in three overlapping rows: deep rose-pink short petals '
              'near the arm, pink middle petals, long white-to-pale-pink outer petals with soft pink tips, each petal with one '
              'soft centre vein and a smooth gradient; along the top edge a curving JADE-GREEN lotus stem with one gold band '
              'acts as the arm; at the root a small golden lotus seed pod and one small curled jade lotus leaf, kept close to '
              'the root; one soft highlight per petal on the top-left side. Soft, calm, matte colours like ref.png, not neon. '
              'No central ornament (this is a single wing worn on the back)'),
        line=('a deep crimson-rose outline (about rgb(120, 36, 60)) around the petals and a dark green outline around the stem '
              'and leaf, bold, smooth and even all round, thinner inner lines in a deeper pink'),
        tone=None, outline=((120, 36, 60), 2.4),
    ),
    'diepvuong': dict(
        # 22/12: ý tưởng v5 số 2 đã duyệt, giữ màu gốc (ai/astra/v5/w2.png, cắt ra ai/diepvuong/ref.png): cánh bướm.
        sheet=130600, base=130000, name='Cánh Điệp Vương', base_name='Cánh Tiên', icon_base=163,
        short='a butterfly wing, magenta-red root to orange and warm yellow, gold veins, plum border with cream spots, '
              'a gold-ringed turquoise eye-spot',
        base_look='white feathers turning sky blue toward the tips, a medium-blue outline',
        desc=('ONE SIDE of the BUTTERFLY wing shown in ref.png (the approved design of this very wing, the right wing; copy its '
              'design and its colours), NOT a feathered wing: one big rounded upper lobe and below it one smaller lower lobe '
              'that ends in a short curled swallow-tail, both growing from the same root point as the original and together '
              'filling the same area as the original wing; a polished gold vein frame running from the root through both '
              'lobes; the membrane between the veins a smooth gradient from deep magenta-red at the root through orange to '
              'warm yellow toward the edge; a dark plum border band along the outer edge with a row of small cream spots; one '
              'large gold-ringed turquoise eye-spot in the upper lobe; one soft highlight on the top-left of each lobe. No '
              'body, no antennae, no central ornament (this is a single wing worn on the back). In the folded drawing the two '
              'lobes are closed together and narrow; in the raised drawing the wing stands straight up'),
        line=('a dark plum outline (about rgb(74, 20, 44)), bold, smooth and even all round, thinner inner vein lines in gold'),
        tone=None, outline=((74, 20, 44), 2.4), min_k=0.75, key_tight=True,
        hue_fix=(0.84, 0.945, 0.75, 0.6, 0.8, 0.955),   # thu nhiều hơn; viền mận gần magenta, Codex ra tím hồng rực -> mận xỉn như bản duyệt (123, 67, 83)
    ),
}
