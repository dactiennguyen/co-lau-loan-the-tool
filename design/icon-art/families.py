"""What every icon family of the game looks like: where it sits, how big, which originals show it. Used by icon.py.

kind   card  = 96x96 bag icon, object on a card of cards.py
       disc  = 88x88 round HUD button, symbol on a disc of cards.py
       free  = picture with a transparent background, `size` px square
       skill = 84x84 picture that fills the gold frame
box    the object fits in this box (w, h), measured as the median of the originals
refs   originals put on the sheet for Codex (item number, or file under GameAssets)
sat    median saturation of the originals, a little above it on purpose: icon.py pulls louder colours down to it
view   how the object lies, goes into the prompt
"""
F = {
    'non': dict(sat=0.62, kind='card', card='nam', box=(78, 62), refs=[58, 61, 60, 72, 75, 78],
                view='headgear alone, seen from the front, a little wider than tall, no head, no face, no hair inside'),
    'ao': dict(sat=0.65, kind='card', card='nam', box=(72, 76), refs=[84, 91, 93, 104, 108, 111],
               view='a complete outfit standing as if worn by an invisible chibi body: collar, torso, short arms, legs and shoes, no head, no skin'),
    'giay': dict(sat=0.62, kind='card', card='nam', box=(80, 70), refs=[276, 283, 295, 288, 296, 299],
                 view='one pair of shoes, three-quarter view, toes to the lower left, the second shoe half behind the first'),
    'vukhi': dict(sat=0.62, kind='card', card='vukhi', box=(86, 88), refs=[204, 205, 129, 131, 203, 207], bleed=True,
                  view='one weapon on the diagonal: handle at the upper right, head or blade at the lower left, big, the ends may be cut by the card'),
    'nhan': dict(sat=0.84, kind='card', card='tim', box=(66, 52), refs=[150, 153, 159, 160, 161, 162],
                 view='one thick ring lying at an angle, seen from slightly above so the hole is a flat ellipse, the ornament at the front in the middle'),
    'daychuyen': dict(sat=0.72, kind='card', card='tim', box=(78, 82), refs=[306, 308, 312, 313, 314, 315],
                      view='a necklace as wide as it is tall: a wide open round loop of thick chunky chain fills the upper two thirds and the full width, a big wide pendant hangs directly on it and overlaps the bottom of the loop, no tassel below'),
    'canh': dict(sat=0.7, kind='card', card='canh', box=(84, 82), refs=[163, 164, 341, 342, 346], bleed=True, halo=True,
                 view='ONE wing only (not a pair), root at the lower left, feathers fanning to the upper right'),
    'thu': dict(sat=0.66, kind='card', card='tim', box=(84, 80), refs=[239, 240, 241, 344, 410], bleed=True,
                view='close-up portrait of the animal: big head with big eyes and a bit of the chest, cut straight at the bottom'),
    'danhhieu': dict(sat=0.85, kind='free', size=96, box=(80, 30), refs=[246, 258, 332, 333, 334, 335],
                     view='only the small emblem that stands above the words of a title badge, wide and low; no card behind it and no words: title.py puts the emblem and the words on the card'),
    'nguyenlieu': dict(sat=0.6, kind='card', card='tim', box=(76, 72), refs=[216, 220, 223, 225, 232, 237],
                       view='one lump, bundle or cluster of the material in three-quarter view'),
    'vatpham': dict(sat=0.68, kind='card', card='xam', box=(78, 80), refs=[316, 318, 319, 328, 17, 33],
                    view='one object in three-quarter view, upright'),
    'buachu': dict(sat=0.6, kind='card', card='xam', box=(78, 82), refs=[35, 36, 37, 38, 317, 318],
                   view='an unrolled paper scroll leaning to the right, rolled ends at the top and the bottom, one clear symbol on the paper'),
    'ruong': dict(sat=0.7, kind='card', card='xam', box=(80, 82), refs=[324, 325, 326, 327, 406, 407],
                  view='an open treasure chest, three-quarter view from the front left, lid open to the back, the content rising out of it'),
    'trung': dict(sat=0.6, kind='card', card='xam', box=(78, 83), refs=[3, 4, 5, 6, 12],
                  view='one very round egg standing upright, almost as wide as tall, a bold pattern painted on the shell'),
    'nut': dict(kind='disc', disc='navy', size=88, box=(56, 52),
                refs=['ui/btn_mail', 'ui/btn_map', 'ui/btn_topup', 'unclassified/battle_bag', 'unclassified/battle_skill', 'ui/btn_donate'],
                view='one very simple chunky symbol'),
    'menu': dict(sat=0.65, kind='free', size=88, box=(84, 84),
                 refs=['unclassified/i-char', 'unclassified/i-task', 'unclassified/i-book', 'unclassified/i-clan', 'unclassified/i-market', 'unclassified/i-rank'],
                 view='one everyday object, or a chibi head, or a small group that reads as one silhouette, filling a square, front or three-quarter view'),
    'nho': dict(sat=0.7, kind='free', size=48, box=(44, 44),
                refs=['ui/chat_ch_clan', 'ui/chat_ch_near', 'ui/chat_ch_system', 'ui/ic_action_trade', 'ui/sq_icon_fund', 'ui/sq_goal_2'],
                view='one very simple object with 2 to 4 big parts, it is shown only about 24 pixels wide'),
    'kynang': dict(kind='skill', size=84, box=(84, 84), refs=[(1, 1), (1, 7), (2, 3), (2, 6), (4, 2), (4, 6)],
                   view='a square picture that fills the whole cell edge to edge: one big glowing subject on a dark background of the element'),
}
