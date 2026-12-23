"""Tạo icon app từ hình vẽ trên nền xanh lá: tách nền, đặt lên nền đêm có trăng, xuất đủ cỡ cho Android.

    python3.13 android-games/tools/make_icon.py HINH.png            # ghi vào app/src/main/res
    python3.13 android-games/tools/make_icon.py HINH.png THU_MUC    # chỉ xuất thử ra THU_MUC
"""

import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

RES = Path(__file__).resolve().parent.parent / "app/src/main/res"
NIGHT = (43, 47, 123)
MOON = (253, 238, 206)
# Icon thích ứng: canvas 108dp, máy chỉ hiện 72dp ở giữa và có thể cắt tròn; vòng 66dp ở giữa không
# bao giờ bị cắt. Hình to hơn vòng đó 1dp, chỉ là phần viền ngoài. Trăng hạ thấp để chóp nón nổi trên nền đêm.
CANVAS = 1296
DP = CANVAS / 108
ART = 67
MOON_RADIUS = 30
MOON_DROP = 6
LEGACY = {"mdpi": 48, "hdpi": 72, "xhdpi": 96, "xxhdpi": 144, "xxxhdpi": 192}


def cut(picture: Image.Image) -> Image.Image:
    """Bỏ nền xanh lá. Mép lẫn xanh được trả về màu viền, nên không còn quầng xanh."""
    red, green, blue = picture.convert("RGB").split()
    other = ImageChops.lighter(red, blue)
    excess = ImageChops.subtract(green, other)
    alpha = excess.point(lambda v: 255 - min(255, max(0, v - 24) * 2))
    art = Image.merge("RGBA", (red, ImageChops.darker(green, other), blue, alpha))
    return art.crop(alpha.point(lambda v: 255 if v > 40 else 0).getbbox())


def radius(art: Image.Image) -> float:
    """Bán kính vòng tròn quanh tâm khung chứa hết hình."""
    small = art.getchannel("A").resize((128, round(128 * art.height / art.width)))
    cx, cy = small.width / 2, small.height / 2
    pixels = small.load()
    far = max(
        (x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2
        for y in range(small.height)
        for x in range(small.width)
        if pixels[x, y] > 128
    )
    return far**0.5 * art.width / 128


def foreground(art: Image.Image) -> Image.Image:
    scale = ART / 2 * DP / radius(art)
    art = art.resize((round(art.width * scale), round(art.height * scale)), Image.LANCZOS)
    layer = Image.new("RGBA", (CANVAS, CANVAS))
    layer.alpha_composite(art, ((CANVAS - art.width) // 2, (CANVAS - art.height) // 2))
    return layer


def background() -> Image.Image:
    layer = Image.new("RGBA", (CANVAS, CANVAS), NIGHT + (255,))
    x, y, r = CANVAS / 2, CANVAS / 2 + MOON_DROP * DP, MOON_RADIUS * DP
    ImageDraw.Draw(layer).ellipse((x - r, y - r, x + r, y + r), fill=MOON + (255,))
    return layer


def masked(picture: Image.Image, corner: float) -> Image.Image:
    """Phần 72dp máy hiện ra; corner = bán kính góc theo bề ngang (0.5 là hình tròn)."""
    edge = round(18 * DP)
    shown = picture.crop((edge, edge, CANVAS - edge, CANVAS - edge))
    mask = Image.new("L", shown.size)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, shown.width - 1, shown.height - 1), shown.width * corner, fill=255)
    shown.putalpha(mask)
    return shown


def export(source: Path, res: Path) -> None:
    front, back = foreground(cut(Image.open(source))), background()
    folder = res / "drawable-nodpi"
    folder.mkdir(parents=True, exist_ok=True)
    for name, layer in (("foreground", front), ("background", back)):
        layer.resize((432, 432), Image.LANCZOS).save(folder / f"ic_launcher_{name}.png", optimize=True)
    whole = masked(Image.alpha_composite(back, front), 0.2)
    for density, size in LEGACY.items():
        folder = res / f"mipmap-{density}"
        folder.mkdir(parents=True, exist_ok=True)
        small = whole.resize((size, size), Image.LANCZOS)
        small.filter(ImageFilter.UnsharpMask(0.6, 40, 0)).save(folder / "ic_launcher.png", optimize=True)


if __name__ == "__main__":
    export(Path(sys.argv[1]), Path(sys.argv[2]) if len(sys.argv) > 2 else RES)
