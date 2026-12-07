"""Nền đăng nhập + splash có nhân vật (chủ game chọn 08/12). Ảnh Codex gốc không giữ (.gitignore); chạy lại thì tạo lại.
Mỗi bước Codex chạy bằng zsh raw2/job.sh raw2/<thư mục> (đọc in.png + prompt.txt, ghi out.png).
  0. Nền B2: raw2/b2 (ngang 1536x1024) và raw2/b2p (dọc 1024x1536), in.png là tấm màu magenta trơn cùng cỡ.
     flat.py raw2/b2/out.png out2/b2.png; flat.py raw2/b2p/out.png out2/b2p.png
     -> JPEG q92 games/Assets/GameAssets/ui/x1/bg_login.jpg, bg_login_portrait.jpg.
  1. python3.13 splash.py ref   -> raw2/sp/in.png: B2 ngang + ba nhân vật ghép từ tấm sprite thật (design/gear-art/compose.py)
     dán thô lên gò cỏ; Codex (raw2/sp) vẽ lại nhân vật theo kiểu phẳng của nền, giữ trang phục, vũ khí.
  2. python3.13 splash.py small -> raw2/sp2/in.png (ngang) và raw2/spp2/in.png (dọc, nền raw2/b2p): cắt gò + ba nhân vật
     từ raw2/sp/out.png, thu nhỏ (màn rộng 2307 phóng ảnh lên, khung tải ở giữa màn không được che đầu; màn dọc cắt hai bên),
     dán lên nền; Codex (raw2/sp2, raw2/spp2) nối mép, bỏ thuyền thừa.
  3. flat.py raw2/sp2/out.png out2/splash.png 3 0.0008 0.85 (cắt 16:9 lệch xuống, giữ chân nhân vật);
     flat.py raw2/spp2/out.png out2/splash_portrait.png; JPEG q92 -> ui/x1/splash.jpg, splash_portrait.jpg.
Logo: logo.py."""
import sys
from PIL import Image, ImageDraw, ImageOps
ROOT = '/Volumes/D/TEST/co-lau-loan-the/'
D = ROOT + 'design/ui-art/login/'
sys.path.insert(0, ROOT + 'design/gear-art')

# thân 99000, mặt, mũ, áo, vũ khí (data/items.json, đồ cấp 101)
HEROES = {
    'left': ([99000, 60600, 98000, 78000, 89100], True),     # nữ Tiên Mão + Tiên Y + Tiên Kiếm, quay phải
    'center': ([99000, 60000, 94300, 74300, 89300], False),  # nam Nón + Giáp Thần Long + Đao Thần Long
    'right': ([99000, 60500, 98300, 78300, 400600], False),  # nữ Nón + Giáp Thần Long + Lôi Kiếm
}

def hero(layers, h, flip):
    from compose import compose
    im = compose(layers, 0, 0, 4); im = im.crop(im.getbbox())
    if flip: im = ImageOps.mirror(im)
    return im.resize((round(im.width * h / im.height), h), Image.LANCZOS)

def ref():
    bg = Image.open(D + 'raw2/b2/out.png').convert('RGBA')
    d = ImageDraw.Draw(bg)
    d.ellipse((330, 880, 1210, 1250), fill=(120, 190, 70, 255))
    d.ellipse((380, 900, 1160, 1150), fill=(150, 210, 90, 255))
    L = hero(HEROES['left'][0], 330, HEROES['left'][1])
    C = hero(HEROES['center'][0], 400, HEROES['center'][1])
    R = hero(HEROES['right'][0], 330, HEROES['right'][1])
    bg.alpha_composite(L, (560 - L.width // 2, 950 - L.height))
    bg.alpha_composite(R, (990 - R.width // 2, 950 - R.height))
    bg.alpha_composite(C, (768 - C.width // 2, 985 - C.height))
    bg.convert('RGB').save(D + 'raw2/sp/in.png')

def small():
    cut0 = Image.open(D + 'raw2/sp/out.png').convert('RGBA').crop((280, 590, 1260, 1000))   # gò cỏ + ba anh hùng
    def build(bgpath, w, bottom, out):
        bg = Image.open(bgpath).convert('RGBA')
        cut = cut0.resize((w, round(cut0.height * w / cut0.width)), Image.LANCZOS)
        m = Image.new('L', cut.size, 0); ImageDraw.Draw(m).rounded_rectangle((0, 0, cut.width, cut.height), 40, fill=255)
        bg.paste(cut, ((bg.width - w) // 2, bottom - cut.height), m)
        bg.convert('RGB').save(out)
    build(D + 'raw2/b2/out.png', 700, 985, D + 'raw2/sp2/in.png')
    build(D + 'raw2/b2p/out.png', 620, 1420, D + 'raw2/spp2/in.png')

if __name__ == '__main__':
    {'ref': ref, 'small': small}[sys.argv[1]]()
