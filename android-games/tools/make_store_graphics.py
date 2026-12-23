"""Icon 512 và ảnh bìa 1024x500 cho Google Play, dựng từ art/icon.png, font và hình của app.

    python3.13 android-games/tools/make_store_graphics.py    # ghi vào docs/google-play/graphics

Chạy export_content.py trước: ảnh bìa lấy hình quái và icon trong app/src/main/assets/img.
"""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from make_icon import MOON, NIGHT, background, cut, foreground, masked

APP = Path(__file__).resolve().parent.parent
IMG = APP / "app/src/main/assets/img"
OUT = APP / "docs/google-play/graphics"
FONT = APP / "app/src/main/res/font/barmene_bold.ttf"
GOLD = (242, 185, 59)
# Các quân trên bàn cờ, xếp thành hàng dưới tên app.
PIECES = (0, 1, 2, 3, 5, 6, 8)
# Vẽ gấp đôi rồi thu nhỏ cho mép mượt.
SCALE = 2


def icon(art: Image.Image) -> Image.Image:
    whole = Image.alpha_composite(background(), foreground(art))
    return masked(whole, 0).resize((512, 512), Image.LANCZOS)


def fit(picture: Image.Image, height: int) -> Image.Image:
    picture = picture.crop(picture.getchannel("A").getbbox())
    return picture.resize((round(picture.width * height / picture.height), height), Image.LANCZOS)


def feature(art: Image.Image) -> Image.Image:
    s = SCALE
    page = Image.new("RGBA", (1024 * s, 500 * s), NIGHT + (255,))
    draw = ImageDraw.Draw(page)
    draw.ellipse((560 * s, 22 * s, 1016 * s, 478 * s), fill=MOON + (255,))
    hero = fit(art, 416 * s)
    page.alpha_composite(hero, (788 * s - hero.width // 2, 44 * s))
    draw.text((56 * s, 74 * s), "Cẩm nang", font=ImageFont.truetype(FONT, 54 * s), fill=GOLD)
    title = ImageFont.truetype(FONT, 84 * s)
    draw.text((54 * s, 132 * s), "Anh Hùng", font=title, fill="white")
    draw.text((54 * s, 230 * s), "Loạn Thế", font=title, fill="white")
    for place, piece in enumerate(PIECES):
        image = fit(Image.open(IMG / f"ui/chess_{piece}.webp").convert("RGBA"), 50 * s)
        page.alpha_composite(image, ((83 + place * 62) * s - image.width // 2, 372 * s))
    return page.resize((1024, 500), Image.LANCZOS).convert("RGB")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    source = cut(Image.open(APP / "art/icon.png"))
    icon(source).save(OUT / "app-icon-512.png", optimize=True)
    feature(source).save(OUT / "feature-graphic-1024x500.png", optimize=True)
