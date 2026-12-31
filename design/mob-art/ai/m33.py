"""Quái M33 Vạn Độc Trạch (cấp 232–248): đầm lầy độc + rừng tre sau M31; nước xanh rêu, phiến đá xám ngả rêu, tre, nấm tím
(design/map-art/ai/m33/README.md). Chủ game: "vẽ style quái ở đầm lầy". Mỗi con một màu chính + vàng kim, cùng cách vẽ bản 3 của
M31 (ai/m31.py: STYLE riêng ít mảng to, rồi lượt `detail` thêm chi tiết). Thứ tự = trái sang phải trên map (cấp tăng dần).
Chủ game xem bản 3: "hơi màu tím, cho màu sắc nhiều hơn": bỏ tím (mụn cóc, nấm, áo pháp sư, độc), mỗi con một màu riêng,
độc là xanh lục lam; 5 con đổi màu bằng Codex sửa đè (recolour_prompt.txt), giữ dáng.
Mỗi mục: n = số tấm trận (n+8 đi bộ, n+9 .fx trận), base = tấm trận của quái khuôn (chỉ mượn dáng và nhịp), desc = tả cho
Codex. Không tím, không hồng (nền Codex là magenta, tím hồng bị key ăn thành lỗ)."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from m31 import CLEAN, CLEAN_HARD, SHARPEN, _SHADOW  # noqa: E402

# Chủ game chê bản tô theo STYLE của M31 "màu sắc rất AI"; Codex soát: bóng nhựa 4–6 tông, vệt sáng trắng khắp nơi
# (ai/m33_review_mau.md). Dáng đứng đã tô lại mỗi mảng 3 tông mờ (reshade_prompt.txt) và được duyệt; lưới dáng phải tô y vậy.
STYLE = (
    'STYLE: bright, clean casual mobile-RPG monster sprite, like a hand-drawn chibi mascot from an older 2D mobile game. One '
    'bold, smooth, even outline around the whole character (a dark shade of the fill colour, never pure black) and '
    'thinner clean inner lines. FEW, BIG, SIMPLE SHAPES. MATTE colouring with THREE flat tones per part: one solid base '
    'colour, one darker shadow shape on the side away from the light (light from the top-left) with a soft but clearly '
    'defined edge, and at most one small soft lighter shape on the biggest round part. NO plastic shine, NO wet look, NO '
    'white specular streaks or dots (only the eye highlights), NO rim light, NO airbrushed 3D volume. Gold appears only as '
    'a few plain matte bands on real edges. NO emblems, NO runes, NO patterns, NO texture, NO grain, NO noise, NO blur, '
    'NO specks, NO smoke, NO haze, NO glow. A big, bright, readable face. Exactly the colours and shading of the top-left '
    'cell.')

_RICH = ' Keep the colours rich and clearly saturated, fresh and bright (not muddy, not greyish-dull).'
# Đỏ san hô, mũ nấm đỏ: ở S 0,48 (SOFT_S) thành hồng cá hồi, ở 0,60 (FIRE_S của M31) vẫn ngả hồng và khoanh vàng đen đục;
# 0,70 = trần p75 của quái gốc (0,43–0,71).
RED_S = 0.70
# Chân tay (chủ game 30/12: "xem logic chân tay xem chuẩn chưa ko lại lộn"): lưới dáng dặn rõ bên nào.
_LIMBS = ('LIMBS: the character faces LEFT in every cell, never mirrored. The weapon or the held item stays in the SAME '
          'hand as in the top-left cell in every cell, at the placeholder\'s angle. Legs, wings and tail copy the '
          'placeholder exactly: the leg nearer to the viewer and the leg farther away are where the placeholder has '
          'them (the far leg drawn a little darker and partly behind), never swapped, never a third leg, never a '
          'missing leg; each foot has the same number of toes as in the top-left cell.')
_NOVIOLET = (' COLOUR RULES: nothing in the character is purple, violet, pink or the magenta background colour; poison is a '
             'clear bright TEAL-GREEN drawn as clean flat shapes with a bold outline, no glow, no haze.')

SPECS = {
    'doc_thiem': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN,
        n=102440, base=100050, name='Độc Thiềm', prompt_name='Doc Thiem (Poison Swamp Toad)',
        desc='a fat round chibi poison toad squatting like the frog in the picture, plain smooth bright TEAL-BLUE skin (one '
             'smooth gradient, deeper blue on the back, lighter turquoise on top), a big pale lemon-yellow belly and throat, '
             'four or five big round raised warts on its back in bright ORANGE-RED with a lighter orange centre, big round '
             'golden anime eyes with a sly grin, a wide mouth, a plain gold band on each front leg, a drop of bright '
             'teal-green poison hanging from its lip.' + _RICH + _NOVIOLET,
        trail='teal-green and orange with small poison droplets'),
    'truc_diep_thanh': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN,
        soft_s=RED_S,
        n=102450, base=100530, name='Xích Hoàn Xà', prompt_name='Xich Hoan Xa (Swamp Coral Snake)',
        desc='a chibi coral snake coiled in an S like the snake in the picture, plain smooth bright CORAL-RED skin (one '
             'smooth gradient, deeper crimson on the back, no scale texture), the body ringed with alternating clean bands '
             'of bright YELLOW and BLACK, a pale cream belly with a few big simple segments, a triangular head with two '
             'small yellow leaf-shaped crests with a red edge, big sharp golden anime eyes with slit pupils, two small '
             'white fangs, a forked red tongue, a plain gold band around the neck, a black tail tip.' + _RICH + _NOVIOLET,
        trail='coral red and yellow with small sparks'),
    'ngac_dam': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_HARD,
        soft_s=0.62,            # xanh lá tươi như cá sấu gốc 100100 (#79AC32); ở 0,48 thành ô liu đục (Codex soát lần 2)
        # lưới Codex vẽ lại xanh ô liu hơn dáng đứng (S lá 0,55 so với 0,61): xoay về vàng lục, rực và sáng thêm chút
        hue=[(55, 115, 4, 1.14, 1.06)],
        n=102460, base=100100, name='Ngạc Đầm Lầy', prompt_name='Ngac Dam Lay (Swamp Crocodile)',
        desc='a chibi swamp crocodile standing up like the crocodile in the picture, plain smooth fresh YELLOW-GREEN hide like a '
             'cartoon crocodile (#79AC32, shadow #47752B, matte, no scale texture), a big pale cream belly in '
             'a few wide segments, a row of four big rounded darker green plates down its back and tail, a long snout with a '
             'toothy grin, big fierce yellow anime eyes on raised brows, a clump of bright green swamp moss hanging from its '
             'head and shoulders like a hood, a plain gold band on each wrist and around the tail.' + _RICH,
        trail='olive green and murky teal with small water drops'),
    'nam_doc_yeu': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN,
        soft_s=RED_S,
        n=102470, base=100130, name='Nấm Độc Yêu', prompt_name='Nam Doc Yeu (Poison Mushroom Imp)',
        desc='a chibi walking poison mushroom spirit standing like the sprout creature in the picture: the head is ONE big '
             'round mushroom cap of smooth bright RED (deep crimson at the rim, a lighter warm red on top, matte) with five big round pure WHITE spots, a short stubby cream-white stalk body with tiny arms and feet, a '
             'cute angry face under the cap with big round amber anime eyes and a small fanged pout, two tiny red baby '
             'mushrooms with white spots growing on its shoulder, a plain gold ring around the stalk under the cap.'
             + _RICH + _NOVIOLET,
        trail='red and white with small round spores'),
    'doc_phong': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN,
        n=102480, base=100230, name='Độc Phong', prompt_name='Doc Phong (Giant Swamp Hornet)',
        desc='a chibi giant hornet flying like the bat creature in the picture, a round fuzzy body of bright AMBER-YELLOW and '
             'deep brown-black stripes (three big clean bands, no hair strands), big round clear pale-teal wings with '
             'a thin dark outline and one vein line each, a round head with big fierce red anime eyes, two short curled '
             'antennae, small jaws, a big sharp stinger with a bright teal-green poison tip, a plain gold band between the body '
             'and the abdomen.' + _RICH,
        trail='amber yellow and teal-green with small sparks'),
    'co_doc_su': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_HARD,
        own_shadow='fit',
        n=102490, base=100730, name='Cổ Độc Sư', prompt_name='Co Doc Su (Swamp Poison Shaman)',
        desc='a chibi swamp poison shaman standing and casting like the mage in the picture: a wiry man with pale green-grey '
             'skin, big narrow glowing yellow anime eyes and a sly grin, wearing a wide conical straw hat with a deep '
             'teal cloth hanging from the rim, a robe of a few big smooth DEEP TEAL BLUE-GREEN cloth shapes (dark teal at '
             'the bottom, lighter turquoise on top) with one plain gold hem band, a bright ORANGE cloth sash, a small round '
             'gourd at the belt, holding a gnarled dark bamboo staff topped with a round glass bottle full of bright '
             'yellow-green poison, in the same place and angle as the staff in the picture. No emblem, no rune, no pattern '
             'on the robe.' + _RICH + _NOVIOLET,
        trail='yellow-green and teal with small poison droplets'),
    'ne_thuy_quai': dict(
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_HARD,
        n=102500, base=100470, name='Nê Thủy Quái', prompt_name='Ne Thuy Quai (Swamp Mud Brute)',
        desc='a big chibi swamp mud brute standing like the brawler in the picture: a heavy body of smooth matte WARM '
             'BROWN mud (#B88758, shadow #865B43, lighter #D5AA76 on the upper left, a few big clean drips along the arms and belly), a '
             'big round head with big angry golden anime eyes and a wide mouth, a big round lotus leaf of bright green worn '
             'like a hat with one pink-white lotus flower, a few green reeds and a small lily pad stuck on its shoulders, '
             'huge round mud fists, a plain gold band on each wrist, a rope belt of twisted reeds.' + _RICH + _SHADOW,
        trail='brown mud and green with small mud drops'),
    'xa_vuong': dict(
        own_shadow='fit', matte=True, shadow_floor=True,
        style=STYLE, sharpen=SHARPEN, clean=CLEAN_HARD,
        # boss nhiệm vụ cuối M33, cấp 248: Xà Thần của miếu bị độc khí hoá ma. Cỡ boss như Hàn Băng Long / Vệ Xích: khuôn
        # 191050 = 101050 ×1,25 (mob_sheets.SCALED), đứng cầm vũ khí.
        n=102510, base=191050, name='Vạn Độc Xà Vương', prompt_name='Van Doc Xa Vuong (Ten-Thousand-Poison Serpent King)',
        walk_fit=0.99, dark_body=True, fill_v=0.45, fit_v=False, keep_shadow=True,
        # lưới Codex: thân xám than ngả tím hơn dáng đứng (sắc 240° so 230°); không nhân S theo số đo, xoay thân về 230°
        grid_tone=(1.0, 1.0), fit_s=False, hue=[(232, 262, -10, 1.0, 1.0)],
        desc='"Van Doc Xa Vuong", a serpent king standing like the warrior in the picture (a chibi naga, big head, stocky '
             'body): a KING COBRA head with a wide hood of smooth matte DARK SLATE-CHARCOAL scales (a cool blue-grey, '
             'readable, not pitch black, no shine, no scale texture), the inside of the hood a '
             'bright GOLDEN YELLOW, '
             'big fierce glowing yellow anime eyes with slit pupils, two white fangs, a plain gold crown with three points on '
             'its head, a muscular charcoal upper body with a pale gold-cream belly in wide segments, a short gold chest plate '
             'with one plain rim, a thick coiled charcoal snake tail instead of legs standing in the same place as the legs in the '
             'picture, holding a long gold trident whose three prongs drip teal-green poison, in the same place and angle '
             'as the weapon in the picture. No medallion, no rune, no emblem, no smoke. Main colours: charcoal black, '
             'golden yellow, teal-green poison.' + _NOVIOLET,
        trail='teal-green and gold fading to transparent, with a few small gold sparks'),
}

# Lượt thêm chi tiết (bản 3 của M31 được duyệt): giữ hình, thêm lớp sáng thứ hai, dải vàng có một nét khắc hay hàng đinh
# tán, chất liệu riêng của từng con.
DETAIL = {
    'doc_thiem': 'the back warts each with a lighter orange rim and a small white gloss dot, a few soft darker teal '
                 'patches on the back fading into the sides, a clear lighter belly with two or three smooth fold lines, '
                 'the gold leg bands with one engraved line.',
    'truc_diep_thanh': 'CLEARLY VISIBLE wide belly scale bands along the cream belly and the front of the neck, a darker '
                       'green stripe along the back fading to bright green on the sides, the bamboo-node rings drawn as '
                       'two parallel lines with a light edge, the leaf crests with a central vein line.',
    'ngac_dam': 'the back plates each with a lighter top face and a darker side face, the belly segments with a darker '
                'line between them, the moss hood drawn as a few clean layered clumps with lighter tips, the gold bands '
                'with one row of small round studs.',
    'nam_doc_yeu': 'the cap spots each with a soft shadow on their lower side, a few clean gills visible under the rim '
                   'of the cap, a lighter rim light along the top of the cap, the baby mushrooms with their own spots, the '
                   'gold ring with one engraved line.',
    'doc_phong': 'the stripes with a soft gloss on each band, the wings with two clear vein lines and a pale gloss streak, '
                 'a short fuzzy collar of a few clean tufts behind the head, the stinger with a bright lit edge.',
    'co_doc_su': 'the straw hat with a few clean woven bands, the robe split into clear cloth panels each with a plain gold '
                 'rim and a few big smooth folds, the leaf sash with central vein lines, the poison bottle with a bright '
                 'glass highlight and a darker liquid line.',
    'ne_thuy_quai': 'a few clean mud drips with a lighter top edge, two or three dark round mud bubbles on the belly, the '
                    'lotus leaf hat with a few vein lines and a lighter rim, the reeds with clean tips, the gold bands with '
                    'one row of small round studs.',
    'xa_vuong': 'the hood with a few big clean scale plates along its edge (a lighter top face, a darker side face), wide '
                'belly scale bands with darker lines between them, the gold crown and chest plate with one engraved line, '
                'the trident with a bright lit edge on each prong and two gold bands on the shaft, glowing teal-green '
                'poison drops as clean flat shapes with an outline.',
}
for _k, _d in DETAIL.items():
    SPECS[_k]['detail'] = _d
for _s in SPECS.values():
    _s['grid_note'] = _LIMBS

# Tô lại 31/12 theo cách của M34 (chủ game: giữ hình, mảng bóng rõ có đổi sắc, hoa văn trên thân, "đừng đậm quá"; boss đổi sang xanh
# lam): màu đã nằm trong ảnh Codex nên bản dựng giữ nguyên màu, bỏ các đường chỉnh màu và tô lại viền của lượt trước.
for _s in SPECS.values():
    for _o in ('clean', 'sharpen', 'ink_hue', 'hue', 'white', 'soft_s', 'grid_tone', 'matte', 'fill_v'):
        _s.pop(_o, None)
    _s.update(flat=(2, 22, 2), soft_ink=True, raw_tone=True, shadow_out='rim')

# khuôn 100130 lao tới: mũi vệt chém chẻ bóng khuôn làm hai mẩu; lấy bóng theo chính hình mới
SPECS['nam_doc_yeu']['own_shadow'] = 'fit'
# khuôn 100230: bóng khuôn dày hơn và chạm chân ong ở vài khung
SPECS['doc_phong']['own_shadow'] = 'fit'
SPECS['truc_diep_thanh']['shadow_out'] = 1.0              # viền mảnh: chừa dày thì mẩu bóng dính vào bụng thành gai
SPECS['truc_diep_thanh']['own_shadow'] = 'fit'           # khuôn: bóng lệch hẳn sang trái ở bước há miệng
