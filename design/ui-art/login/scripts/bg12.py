"""Nền màn tải + màn đăng nhập/đăng ký "Thập Nhị Sứ Quân" (chủ game chọn 24/12/2026, thay cảnh Hoa Lư có bông lau).
Ba nhân vật thật của game (đồ cấp 51) đứng trước trại gỗ và mười hai lá cờ sứ quân, tô phẳng viền mực.
Màn tải DÙNG CHUNG nền đăng nhập (chủ game: "màn ngoài loading lấy luôn của màn login"): chỉ l51 và lp51 vào game.
Các tấm r và rp (ba nhân vật đồ 101, chủ game duyệt nét vẽ ở tấm r) chỉ còn là mẫu nét cho l và lp.

Codex vẽ từng tấm: zsh raw3/job.sh raw3/<thư mục> (model gpt-6.3-astra; đọc in.png, ref.png, ref2.png và prompt.txt, ghi
out.png). Ảnh Codex không giữ trong git (.gitignore), chạy lại thì tạo lại:
  python3.13 bg12.py canvas r l / canvas rp lp        in.png = tấm magenta 1536x1024 (ngang) hay 1024x1536 (dọc)
  python3.13 bg12.py heroes                          raw3/r/ref.png, raw3/l/ref2.png: nhân vật ghép từ sprite thật
  r   bản đầu (ref.png = ba nhân vật đồ 101). Chủ game duyệt nét vẽ ở tấm này.
  l   màn đăng nhập, bản đầu (ref.png = raw3/r/out.png, ref2.png = ba nhân vật đồ 151).
  python3.13 bg12.py split l lw 0.84 525
      lw  = l thu 0,84, hai nhóm nhân vật giữ sát hai mép, khoảng giữa và trên dưới cho Codex vẽ nối.
  rp  màn dọc bản đầu, ba nhân vật đồ 101 (ref.png = r/out.png): mẫu nét dọc cho lp.
  lp  màn đăng nhập dọc, bản đầu (ref.png = l/out.png, ref2.png = rp/out.png).
  python3.13 bg12.py swap                            chủ game: "vẽ nhân vật bộ đồ 51": l51/in.png = lw/out.png,
      lp51/in.png = lp/out.png, ref.png = ba nhân vật đồ 51; Codex chỉ thay ba nhân vật, giữ nguyên cảnh
      -> l51 = nền đăng nhập ngang, lp51 = nền đăng nhập dọc.
  python3.13 bg12.py install                         JPEG q92 vào games/Assets/GameAssets/ui/x1/

Luật bố cục (game phủ kín giữ tỉ lệ, cắt đều hai phía: AuthArtwork.Cover). Ảnh giữ tỉ lệ 3:2 / 2:3 của Codex:
  ngang: màn 20:9 chỉ thấy 68-70% chiều cao ở giữa -> nhân vật, cờ, trại nằm trong khoảng 17%-83% chiều cao;
         màn 4:3 cắt 5,5% mỗi bên.
  dọc:   màn 9:20 chỉ thấy 68-70% bề ngang ở giữa -> mọi thứ quan trọng nằm trong 19%-81% bề ngang.
  đăng nhập: khung 455 x 314 (trên màn cao 600) ở giữa, logo phía trên -> nhân vật ở hai bên (ngang) hay dưới 64% (dọc).
  màn tải: khung tải mờ ở giữa (rộng 596 x cao tới 130, stage 1068 x 500) chạm nhẹ vào nhân vật hai bên khi ngang;
           đã báo chủ game 24/12 khi chọn dùng chung nền.
"""
import sys
from PIL import Image

ROOT = '/Volumes/D/TEST/co-lau-loan-the/'
D = ROOT + 'design/ui-art/login/'
RAW = D + 'raw3/'
GAME = ROOT + 'games/Assets/GameAssets/ui/x1/'
KEY = (255, 0, 255)
# thân, mặt, mũ, áo, vũ khí (data/items.json)
HEROES_101 = [[99000, 60600, 98000, 78000, 89100], [99000, 60000, 94300, 74300, 89300], [99000, 60500, 98300, 78300, 400600]]
HEROES_151 = [[99000, 60000, 94900, 74900, 88900],   # nam Lạc Hồng + Đại Đao Yển Nguyệt
              [99000, 60600, 98800, 78800, 89500],   # nữ Dạ Liên + Bảo Liên Đăng
              [99000, 60000, 94400, 74400, 89800]]   # nam Long Khải + Băng Long Kiếm
HEROES_51 = [[99000, 60000, 91000, 71200, 80600],    # nam Đại Tướng + Kiếm Đại Tướng
             [99000, 60600, 97100, 77100, 83200],    # nữ Âu Cơ + Băng Kiếm
             [99000, 60000, 92000, 72000, 400500]]   # nam Long Quân + Thanh Lam Đao
INSTALL = {'l51': 'bg_login.jpg', 'lp51': 'bg_login_portrait.jpg'}


def canvas(names):
    for n in names:
        tall = n.endswith('p') or n.endswith('p2')
        Image.new('RGB', (1024, 1536) if tall else (1536, 1024), KEY).save(RAW + n + '/in.png')


def hero(layers, h):
    """Nhân vật ghép từ tấm sprite thật (dáng đứng), phóng tới cao h."""
    sys.path.insert(0, ROOT + 'design/gear-art')
    from compose import compose
    im = compose(layers, 0, 0, 4); im = im.crop(im.getbbox())
    return im.resize((round(im.width * h / im.height), h), Image.LANCZOS)


def sheet(layers, out):
    hs = [hero(l, 560) for l in layers]
    b = Image.new('RGBA', (sum(h.width for h in hs) + 80 * 4, 700), (232, 236, 240, 255)); x = 80
    for h in hs: b.alpha_composite(h, (x, 70)); x += h.width + 80
    b.convert('RGB').save(out)


def shrink(src, s):
    im = Image.open(RAW + src + '/out.png').convert('RGB')
    return im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)


def split(src, dst, s, mid, keep=540):
    """Thu tấm src, hàng mid (tâm phần có nhân vật, toạ độ tấm gốc) về giữa chiều cao, giữ hai nhóm nhân vật sát hai
    mép (rộng keep mỗi bên), bỏ khoảng giữa cho Codex vẽ nối."""
    sc = shrink(src, s); c = Image.new('RGB', (1536, 1024), KEY); y = 512 - round(mid * s)
    c.paste(sc.crop((0, 0, keep, sc.height)), (0, y))
    c.paste(sc.crop((sc.width - keep, 0, sc.width, sc.height)), (1536 - keep, y)); c.save(RAW + dst + '/in.png')


def swap():
    import shutil
    for src, dst in (('lw', 'l51'), ('lp', 'lp51')):
        shutil.copy(RAW + src + '/out.png', RAW + dst + '/in.png'); sheet(HEROES_51, RAW + dst + '/ref.png')


def install():
    for n, f in INSTALL.items():
        im = Image.open(RAW + n + '/out.png').convert('RGB')
        size = (1920, 1280) if im.width > im.height else (1280, 1920)
        im.resize(size, Image.LANCZOS).save(GAME + f, quality=92)
        print(f, size)


if __name__ == '__main__':
    cmd, a = sys.argv[1], sys.argv[2:]
    if cmd == 'canvas': canvas(a)
    elif cmd == 'heroes': sheet(HEROES_101, RAW + 'r/ref.png'); sheet(HEROES_151, RAW + 'l/ref2.png')
    elif cmd == 'split': split(a[0], a[1], float(a[2]), float(a[3]))
    elif cmd == 'swap': swap()
    elif cmd == 'install': install()
