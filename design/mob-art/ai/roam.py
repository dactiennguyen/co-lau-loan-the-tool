"""Boss lang thang vẽ lại (chủ game 18/12): Hùng Tinh thay Hổ Tinh (cấp 75, khuôn 100180, đi hai chân), Hỏa Lang Vương thay Tam
Đầu Ma Cẩu (cấp 110, khuôn 101030, đi bốn chân). Giữ dáng đi, động tác và nhịp của khuôn, chỉ đổi hình. Cùng cách vẽ bộ M31
(ai/m31.py, bản 3 được duyệt): STYLE riêng ít mảng to, vàng chỉ là dải trơn ở mép thật; rồi một lượt `detail`."""

# Bản được duyệt (18/12, dải mẫu ai/roam_strip.py): nét boss gốc, chibi đầu to, viền đậm, tô 2 tông. Câu STYLE của M31
# ("ít mảng, ít chi tiết") làm bản 1 bị chê xấu, nên lưới dùng câu này.
STYLE = (
    'STYLE: exactly the art style of the finished character in the top-left cell, like the original hand-drawn Flash '
    'bosses of the game: chibi proportions with a big head, BOLD clean even dark outlines around every part and thinner '
    'inner lines, flat cel shading (each part one clear colour with one darker shade and a small clean white highlight), '
    'strong saturated colours, the same amount of detail as the top-left cell (armour plates with simple rims, a few '
    'spikes or studs, fur as a few big clumps). NO painterly rendering, NO soft airbrush, NO realistic fur texture, NO '
    'tiny strokes, NO grain, NO blur, NO glow, NO smoke. Original design, themed on ancient Vietnamese myth (lotus, '
    'phoenix, dragon, clouds, bronze drum patterns, jade, flame, ice).')

_SHADOW = (' Under the feet a flat, fully opaque, very dark plum-brown ellipse shadow (#23121C), the same size and place as '
           'in the picture, never grey, never see-through.')

SPECS = {
    'hung_tinh': dict(
        style=STYLE,
        n=102410, base=100180, name='Hùng Tinh', prompt_name='Hung Tinh (Armoured Bear Spirit)',
        desc='a chibi bear demon general standing upright, hunched forward: dark chestnut-brown fur in big clumps, a '
             'cream muzzle, a cream crescent mark on the chest, a red scar over one amber eye, a roaring mouth with white '
             'fangs, red-and-gold war armour (rounded shoulder plates with a gold swirl and two gold spikes, studded gold '
             'bracers, a gold belt with a round buckle, a short skirt of red plates with gold rims), a torn red cape '
             'behind, big dark steel claws.' + _SHADOW,
        h=196, keep_sat=True, keep_ink=True, shadow_near=10, no_green=True, own_shadow=True, keep_shadow=True,   # cỡ như Hổ Tinh (cao 198): chủ game 18/12 "không to hơn mà vẫn vậy"; keep_ink: viền đen dày sát bàn chân
        # không bị coi là bóng (ngón cụt, móng rời ở bản cắt đầu)
        trail='bronze-gold and white claw slashes',
        detail='a few big clean fur tufts on the cheeks, the shoulders and the forearms (not hair strands), the bronze plates '
               'each with a lighter top plane, a darker lower plane and a white gloss, the gold rims with one row of small '
               'round studs, the steel claws with a bright lit edge.'),
    'hoa_lang': dict(
        style=STYLE,
        n=102420, base=101030, name='Hỏa Lang Vương', prompt_name='Hoa Lang Vuong (Fire Wolf King)',
        desc='a chibi fire wolf king prowling on four legs, one head: an ember-red head and back, a big mane of '
             'flame-shaped locks (red, orange, yellow), a cream muzzle and cheeks, fierce yellow eyes, a snarling mouth '
             'with white fangs, grey legs with dark claws, dark iron armour with gold rims (spiked shoulder plate, a back '
             'plate), a black studded collar with a gold ring, a torn red cloth under the armour, studded gold bands on '
             'the legs, a bushy tail ending in a red-orange-yellow flame shape.' + _SHADOW,
        trail='orange and golden yellow with small ember sparks',
        h=170, keep_sat=True, dark_body=True, keep_ink=True, shadow_near=10, no_green=True, own_shadow=True, keep_shadow=True),  # cỡ như Tam Đầu Ma Cẩu (cao 172); chân than đen gần màu bóng
    # chủ game 18/12 tối: bỏ Hùng Tinh / Hỏa Lang Vương, "vẽ nhân vật khác và cả vũ khí, cái cũ có mà" -> Chằn Tinh (dáng Hổ Tinh
    # cầm liềm, nay cầm rìu) + Hà Bá Tướng (dáng quỷ sừng 100220 cầm trượng đâm thẳng, nay cầm đinh ba). Cùng số tấm cũ.
    'chan_tinh': dict(
        style=STYLE,
        n=102410, base=100180, name='Chằn Tinh', prompt_name='Chan Tinh (Ogre Giant)',
        desc='a chibi ogre giant from the Vietnamese legend of Thach Sanh, standing upright and hunched forward: moss-green '
             'skin, a big head with two white tusks from the lower jaw, small fierce red eyes under a heavy brow, a wild '
             'mane of dark brown hair, a bronze armband and a necklace of big white bone beads, a brown fur loincloth with '
             'a bronze belt, bare green feet with dark toenails, holding a BIG two-handed battle axe with a bronze '
             'crescent blade and a dark wooden haft (held where the placeholder holds its blade, at the same angle).' + _SHADOW,
        h=196, keep_sat=True, keep_ink=True, shadow_near=10, own_shadow=False, keep_shadow=False, ink_hue=True, walk16=True,
        trail='bronze-gold and white arc slashes'),
    'ha_ba': dict(
        style=STYLE,
        n=102420, base=100220, name='Hà Bá Tướng', prompt_name='Ha Ba Tuong (River Carp General)',
        desc='a chibi river god general with a big CARP head, standing upright on two legs: an orange-red carp head with big '
             'round scales, two long golden whiskers, big fierce eyes, a wide mouth; a teal-blue scale armour body with gold '
             'rims, a gold-and-jade belt, a short wave-patterned blue skirt, light-blue fin-shaped shoulder plates and fins '
             'on the forearms and calves, webbed feet; holding a long gold TRIDENT with a dark-blue shaft and three sharp '
             'gold prongs (held where the placeholder holds its staff, at the same angle).' + _SHADOW,
        h=208, keep_sat=True, keep_ink=True, shadow_near=10, own_shadow=True, keep_shadow=True, ink_hue=True, walk16=True,
        trail='light blue water arcs with white foam'),
}
