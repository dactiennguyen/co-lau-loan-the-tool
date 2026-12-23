"""Làm sạch đồ 151 ở cỡ ảnh to rồi mới thu một lần: bỏ quầng tím nhạt sát mép (halo), lọc trung vị bớt vân vụn, viền ngoài
tối (màu mảng hạ sáng, dày ring điểm tấm), làm mềm mép alpha. clean(img, unit) với unit = số điểm ảnh to cho 1 điểm tấm.
Cần numpy: chạy bằng /opt/homebrew/bin/python3.13 (python hệ thống không có numpy).

Nón / áo: set151/build.py gọi clean(..., **SHEET) trên hình cỡ lớn của từng khung trước khi thu (thay outline.darken
sau khi thu). Vũ khí: sau frames.py, chạy
  /opt/homebrew/bin/python3.13 clean151.py weapon ai/<thư mục vũ khí>
khung mới của frames.py được chép sang sheet/raw/, khung đã làm sạch (dấu md5 trong raw/cleaned.json) thì đọc lại raw/,
phóng ×6, làm sạch, thu về, ghi đè sheet/frame_*.png; rồi pack.py như cũ."""
import hashlib
import json
import shutil
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter, ImageChops




def tone(img, v, s):
    """Hạ sáng v, tăng rực s cho cả ảnh (HSV)."""
    hsv = np.array(img.convert('RGB').convert('HSV')).astype(np.float32)
    hsv[..., 1] = np.clip(hsv[..., 1] * s, 0, 255)
    hsv[..., 2] = hsv[..., 2] * v
    out = Image.fromarray(hsv.astype(np.uint8), 'HSV').convert('RGB').convert('RGBA')
    out.putalpha(img.getchannel('A'))
    return out


def clean(img, unit, med=5, line=0.32, inner_thr=0.33, ring=2.0, glow_cut=200, halo=True, pinholes=0):
    """pinholes: vùng kín (alpha dưới glow_cut) nhỏ hơn số điểm tấm này -> lấp bằng màu điểm đặc gần nhất, alpha đặc. Lông bút Phán Quan
    Bút có đốm sáng nửa trong suốt ~50 điểm trong túm lông; ngưỡng glow_cut biến chúng thành lỗ bầu dục nhìn xuyên nền (22/12)."""
    img = img.convert('RGBA')
    a = img.getchannel('A').point(lambda v: 255 if v >= glow_cut else 0)
    if pinholes:
        from scipy import ndimage as nd
        solid = np.array(a) > 0
        gaps = nd.binary_fill_holes(solid) & ~solid
        lab, n = nd.label(gaps)
        if n:
            size = nd.sum(gaps, lab, range(1, n + 1))
            small = np.isin(lab, 1 + np.nonzero(size < pinholes * unit * unit)[0])
            a = Image.fromarray(((solid | small) * 255).astype(np.uint8))
            arr = np.array(img)                                      # lỗ lấp bằng màu điểm đặc gần nhất
            iy, ix = nd.distance_transform_edt(~solid, return_distances=False, return_indices=True)
            arr[small] = arr[iy[small], ix[small]]
            arr[small, 3] = 255
            img = Image.fromarray(arr, 'RGBA')
    # bỏ điểm quầng (tím nhạt, kém rực) còn đặc: điểm sát mép có độ rực thấp và sáng -> coi là quầng
    arr = np.array(img).astype(np.int16)
    r, g, b = arr[..., 0], arr[..., 1], arr[..., 2]
    hal = (b > 170) & (r > 120) & (g > 110) & (np.abs(r - g) < 40) & (b - r > 20) & (b - r < 110)
    edge = np.array(a.filter(ImageFilter.MinFilter(2 * round(unit * 1.5) + 1))) < 128
    am = np.array(a) > 0
    if halo:
        am &= ~(hal & edge)
    a = Image.fromarray((am * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(5))
    base = Image.new('RGB', img.size, (0, 0, 0))
    base.paste(img.convert('RGB'), mask=a)
    if med:
        base = base.filter(ImageFilter.MedianFilter(med))
    fig = base.convert('RGBA')
    fig.putalpha(a)
    # nét trong: điểm tối hơn ngưỡng nở ra một chút, lấy màu tối nhất quanh đó
    grow = max(3, round(unit * 0.6)) | 1
    dark = fig.convert('L').point(lambda x: 255 if x < inner_thr * 255 else 0)
    dark = ImageChops.multiply(dark, a.filter(ImageFilter.MinFilter(3)))
    m = dark.filter(ImageFilter.MaxFilter(grow)).filter(ImageFilter.GaussianBlur(1))
    fig = Image.composite(tone(fig, 0.6, 1.1), fig, m)
    fig.putalpha(a)
    # viền ngoài: dải trong mép dày ring điểm tấm, màu mảng hạ sáng
    rr = max(1, round(unit * ring))
    band = ImageChops.subtract(a, a.filter(ImageFilter.MinFilter(2 * rr + 1))).filter(ImageFilter.GaussianBlur(unit * 0.25))
    dk = tone(base.filter(ImageFilter.MedianFilter(2 * (rr // 2) + 1)).convert('RGBA'), line, 1.1)
    fig = Image.composite(dk, fig, band)
    a = a.filter(ImageFilter.GaussianBlur(unit * 0.2))
    fig.putalpha(a)
    return fig


SHEET = dict(med=5, inner_thr=0, ring=2.0, line=0.32, halo=False)   # nón / áo: viền như outline.darken cũ
WEAPON = dict(med=5, inner_thr=0, ring=1.2, line=0.4)               # vũ khí: viền mỏng hơn, vũ khí mảnh không bị đen
WEAPON_OWN = {'phan_quan_but': dict(pinholes=80)}                 # tuỳ chọn riêng từng món (món khác dựng lại không đổi)
UP = 6


def _md5(f):
    return hashlib.md5(Path(f).read_bytes()).hexdigest()


def weapon(d, stamp_only=False):
    """sheet/frame_*.png khác bản đã làm sạch lần trước (cleaned.json) là bản mới của frames.py: chép sang raw/ rồi làm
    sạch; trùng thì đọc lại raw/ (chạy lại không làm sạch chồng)."""
    sheet = Path(d) / 'sheet'
    raw = sheet / 'raw'
    raw.mkdir(exist_ok=True)
    sf = raw / 'cleaned.json'
    stamp = json.loads(sf.read_text()) if sf.exists() else {}
    frames = sorted(sheet.glob('frame_*.png'))
    if stamp_only:          # khung trong sheet/ đã là bản sạch: chỉ ghi dấu
        sf.write_text(json.dumps({f.name: _md5(f) for f in frames}, indent=0))
        return
    for f in frames:
        if not (raw / f.name).exists() or stamp.get(f.name) != _md5(f):
            shutil.copy(f, raw / f.name)
    for f in frames:
        src = Image.open(raw / f.name).convert('RGBA')
        w, h = src.size
        pad = Image.new('RGBA', (w + 4, h + 4))
        pad.alpha_composite(src, (2, 2))
        big = pad.resize((pad.width * UP, pad.height * UP), Image.LANCZOS)
        out = clean(big, UP, **WEAPON, **WEAPON_OWN.get(Path(d).name, {})).resize(pad.size, Image.LANCZOS).crop((2, 2, 2 + w, 2 + h))
        out.save(f)
        stamp[f.name] = _md5(f)
    sf.write_text(json.dumps(stamp, indent=0))
    print(sheet, len(frames), 'khung')


if __name__ == '__main__':
    if sys.argv[1] == 'weapon':
        weapon(sys.argv[2])
