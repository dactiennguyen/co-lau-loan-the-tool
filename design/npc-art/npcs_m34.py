"""NPC mới cho M34 Bích Hải Đảo (bờ biển, đảo đá, cấp 250), cùng cách M33 (npcs_m33.py, docs/remake/npc-art.md) và style
chung (.claude/skills/art-style). Khai báo riêng, gộp vào npcs.SPECS bởi m30.py.

Map biển xanh, đá xám kem, cát, dừa, nên NPC lấy màu nổi trên nền xanh và kem: lão ngư Làng Chài nâu + chàm, chị lái đò Bến
Thuyền áo bà ba xanh ngọc + khăn đỏ, bà từ Lăng Ông trắng + lam, trại tỷ thí (cặp tỷ thí) trắng bạc + xanh biển và đỏ +
đen. Không ốc, vỏ sò, sao biển, san hô (chủ game chê trên map).
Mục như npcs.py: n, base (khuôn cỡ, nhịp, .fx), refs (3 NPC gốc khác vai, mẫu nét), tall, key (nền Codex), desc, line."""
from npcs_m30 import PLAIN

_NOSHELL = ' No seashells, no starfish, no coral anywhere.'

SPECS_M34 = {
    # ---------- Làng Chài: giao nhiệm vụ ----------
    'lao_ngu': dict(
        n=110710, base=110020, h=175, refs=(110320, 110380, 110120), name='Lão Ngư Ông Hải', key='magenta',
        tall='about as tall as the left reference',
        role='the weathered, kind old fisherman who leads the fishing village on the island and gives the player missions',
        desc=('a weathered, kindly OLD fisherman with a warm squinting smile, sun-tanned skin, a short white beard and white '
              'eyebrows drawn as ONE smooth shape each. A wide conical palm-leaf hat (non la) of pale straw with a dark '
              'chin cord. A loose DEEP INDIGO-BLUE ao ba ba shirt with rolled sleeves, a brown cloth sash, rolled-up '
              'brown trousers, bare feet in straw sandals. A folded brown fishing net hangs over one shoulder; he holds a '
              'short wooden fishing pole upright in one hand and raises the other hand in greeting. ' + PLAIN + _NOSHELL),
        line='very dark indigo and dark brown',
    ),
    # ---------- Bến Thuyền: chị lái đò ----------
    'lai_do': dict(
        n=110720, base=110040, refs=(110070, 110310, 110160), name='Chị Lái Đò Sương', key='magenta',
        tall='about as tall as the left reference',
        role='a cheerful, strong young boatwoman who ferries people between the islands from the boat landing',
        desc=('a cheerful, strong YOUNG WOMAN boat rower with a bright smile and lively eyes, long black hair in a thick '
              'braid over one shoulder tied with a red band. A fitted TURQUOISE-TEAL ao ba ba shirt and black trousers rolled '
              'to the calf, a bright RED scarf tied at the neck, bare feet. She holds a long wooden boat OAR upright beside '
              'her (the blade at the bottom, the grip above her head) in one hand, the other hand on her hip. ' + PLAIN
              + _NOSHELL),
        line='very dark teal and dark red-brown',
    ),
    # ---------- Lăng Ông: bà từ giữ lăng ----------
    'ba_tu_lang': dict(
        n=110730, base=110030, h=165, refs=(110020, 110400, 110130), name='Bà Từ Lăng Ông', key='magenta',
        tall='about as tall as the left reference',
        role='a gentle, wise old woman who keeps the whale-god shrine (Lang Ong) and knows the old sea legends',
        desc=('a small, slim, gentle OLD WOMAN shrine keeper of a fishing village, with a kind wise smile, narrow eyes and '
              'a few soft wrinkles, white hair in a neat round bun drawn as one smooth shape. A long plain WHITE ao dai '
              'tunic down to the knees with a SEA-BLUE collar band and sea-blue cuffs, a plain sea-blue headscarf folded '
              'over the bun, loose white trousers, dark cloth shoes. Both hands are together in front of her chest holding '
              'three thin incense sticks upright (thin red sticks with small glowing tips) with a string of round dark '
              'wooden prayer beads looped over her wrist. She holds NOTHING else: no scissors, no cloth, no fan, no tools. '
              'No red robe, no gold pattern. Nothing sticks out sideways. ' + PLAIN + _NOSHELL),
        line='very dark blue-grey and dark brown',
    ),
    # ---------- trại tỷ thí: trắng bạc + xanh biển, đỏ + đen ----------
    'nu_hiep': dict(
        n=110740, base=110310, refs=(110300, 110350, 110070), name='Nữ Hiệp Sóng Bạc', key='magenta',
        tall='about as tall as the left reference (without the weapon)',
        role='a cool, proud young swordswoman of the islands who tests travellers in duels at the coast camp',
        desc=('a cool, proud YOUNG swordswoman with a confident smile and sharp eyes, long black hair in a high ponytail '
              'with a silver ring and a sea-blue ribbon. A fitted WHITE martial jacket with a broad DEEP SEA-BLUE collar band '
              'and sea-blue cuffs, a sea-blue sash, white trousers, sea-blue leg wraps, dark boots. She holds a long '
              'straight sword with a silver-white blade and a sea-blue hilt upright beside her, the hilt above her shoulder, '
              'the other hand on her hip. ' + PLAIN + _NOSHELL),
        line='very dark navy and dark grey',
    ),
    'hai_khau': dict(
        n=110750, base=110330, refs=(110090, 110370, 110060), name='Hải Khấu Râu Đỏ', key='magenta',
        tall='about as tall as the left reference',
        role='a loud, burly pirate chief of the coast duel camp, one of several identical camp guards',
        desc=('a loud, burly pirate chief with a bold laughing grin, a thick bushy RED beard drawn as ONE shape, bushy red '
              'eyebrows, a black eyepatch over one eye. A wide red cloth headscarf knotted at the side with two short tails. '
              'A sleeveless BLACK leather vest with gold edges over a bare muscular chest, a broad RED sash with a gold buckle, '
              'baggy dark grey trousers, black boots with gold caps, a plain gold hoop earring. He rests a big curved steel '
              'sabre (scimitar) with a gold guard on his shoulder with one hand, the other fist on his hip. ' + PLAIN
              + _NOSHELL),
        line='very dark brown-black and dark red-brown',
    ),
}

IDS_M34 = {195: 'lao_ngu', 196: 'lai_do', 197: 'ba_tu_lang', 198: 'nu_hiep', 199: 'hai_khau'}

# Lượt tô tay (design/mob-art/prompts/stand_tay.txt, như quái M34): bảng màu từng NPC; nhận xét ở design/mob-art/ai/m34_review_mau.md.
TAY_M34 = {
    'lao_ngu': 'hat pale straw #D8BE79, shadow #AA874B; shirt indigo #3E5A8A, shadow #29406A; sash and trousers brown '
               '#8A5A3A, shadow #5E3B26; net brown #7B5A3E; skin tanned #E2A97C, shadow #B97859; beard clean white #EEF1F0, '
               'shadow #B9C3C9; no gold pattern on the belt; outline #2A1D18.',
    'lai_do': 'shirt turquoise teal #3E9A94, shadow #286C69; trousers black-charcoal #34363F, shadow #22232A; scarf brick red '
              '#C2473A, shadow #8A2F2A; hair black-brown #2E2220; oar wood #A06A45, shadow #6B4129; skin #F0C29A, shadow '
              '#D4946C; no flower or gold print on the shirt; outline #23201E.',
    'ba_tu_lang': 'tunic and trousers clean white #EEF1F0, shadow #B9C3C9; collar, cuffs and headscarf sea blue #3F78A8, shadow '
             '#2A5580; hair white; beads dark wood #5A3A28; incense sticks brick red with tiny orange tips; skin #F0C29A, '
             'shadow #D4946C; no gold pattern; outline #23283A.',
    'nu_hiep': 'jacket and trousers clean white #EEF1F0, shadow #B9C3C9; collar, cuffs, sash, leg wraps and ribbon sea blue '
               '#3F78A8, shadow #2A5580; hair black-brown #2A2024; sword blade steel #A9B3BC, guard ochre gold; skin #F0C29A, '
               'shadow #D4946C; no printed gold pattern; outline #1F2433.',
    'hai_khau': 'beard and brows brick red #B8483A, shadow #7E2E28; headscarf and sash brick red #C2473A, shadow #8A2F2A; '
                'vest charcoal black #34363F, shadow #22232A, edge ochre gold; trousers grey #5A5D66, shadow #3C3E45; boots '
                'black, caps ochre gold; sabre steel #A9B3BC; skin tanned #E2A97C, shadow #B97859; outline #2A1A16.',
}

# Lượt sửa có đích sau khi soát kỹ (design/mob-art/ai/m34_review_mau.md): design/mob-art/prompts/stand_fix.txt trên ảnh tô tay.
_FIX_NPC = ('- Remove the dark ground shadow under the feet completely: the feet stand directly on the flat magenta background, '
            'nothing dark under or around them.\n'
            '- The outer outline is too thick and one single colour: make it about two thirds as thick and colour it as a dark '
            'shade of the neighbouring colour (dark red-brown along skin and red, dark navy along blue, dark brown along wood '
            'and brown, dark grey along white); inner lines thinner.\n'
            '- Every gap and hole (between arms and body, between hair and body, between the legs, inside woven parts) is flat '
            'pure magenta #FF00FF, with no pink or purple tint at the edges.\n'
            '- Pure white areas become a soft cool off-white #F0F2EE with cool grey shadow #B9C3C9.')
FIX_M34 = {
    'lao_ngu': _FIX_NPC + '\n- Add a thin dark fishing line hanging from the tip of the fishing pole down to about his knee, with a '
                          'small red and white float at the end.\n- The holes in the woven basket on his back are flat magenta '
                          '#FF00FF.',
    'lai_do': _FIX_NPC + '\n- The gap between the braid and the hip is flat magenta #FF00FF.',
    'ba_tu_lang': _FIX_NPC,
    'nu_hiep': _FIX_NPC + '\n- The sword guard and pommel: matt ochre gold #DDA63F, not bright yellow.',
    'hai_khau': _FIX_NPC + '\n- Gold parts (vest edges, buckle, boot caps, earring, sabre guard): matt ochre gold #DDA63F with shadow '
                           '#A86F2C, not bright yellow.',
}

# Chân dung tô cùng kiểu dáng đứng đã sửa (câu STYLE trong prompts/portrait.txt là kiểu card bóng bẩy, không hợp lượt tô tay).
_PNOTE = ('HAND-PAINTED LOOK (this overrides the STYLE paragraph above): paint the portrait exactly like cell 1: a dark ink '
          'outline with a slight brush-pen weight variation, coloured as a dark shade of the neighbouring colour; exactly TWO '
          'flat tones per part (base and one shadow shape with a clear edge); no gradients, no airbrush, no gloss, no '
          'sparkles, no gold filigree, no patterns; gold is a matt ochre; whites are a soft off-white. Colours exactly as in '
          'cell 1.')
for _s in SPECS_M34.values():
    _s['pnote'] = _PNOTE
