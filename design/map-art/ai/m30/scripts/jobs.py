"""M30 Tuyết Lĩnh: dựng thư mục job Codex (in.png + prompt.txt) trong <thư mục làm việc>.
Ảnh vào: vật đã duyệt của M17/M16 (cùng kiểu vẽ casual sạch mà người dùng đã duyệt), phóng 2× trên nền magenta, chừa
chỗ phía trên; nền: lớp nền gốc 10040 / 10039 (lớp gần: phần trên y < 310 xoá thành magenta như M17).
python3 jobs.py <thư mục làm việc>   rồi chạy job.sh <thư mục job> cho từng job."""
import shutil
import sys
from pathlib import Path

from PIL import Image

ROOT = Path('/Volumes/D/TEST/co-lau-loan-the')
AI = ROOT / 'design/map-art/ai'
P = AI / 'm30/prompts'
MAG = (255, 0, 255, 255)
# job: (ảnh vào, khung (rộng, cao), prompt riêng, là nhà?)
JOBS = {
    'tram': (AI / 'm17/dao.png', (1536, 1024), 'h_tram.txt', True),
    'tu': (AI / 'm17/den.png', (1536, 1024), 'h_tu.txt', True),
    'camp': (AI / 'm17/market.png', (1536, 1024), 'h_camp.txt', True),
    'cave': (AI / 'm17/gate.png', (1536, 1024), 'h_cave.txt', True),
    'gate': (AI / 'm16/gate.png', (1536, 1024), 'h_gate.txt', True),
    'rcamp': (AI / 'm17/market.png', (1536, 1024), 'h_rcamp.txt', True),
    'pine': (AI / 'm17/pine.png', (1024, 1536), 't_pine.txt', False),
    'plum': (AI / 'm17/peach.png', (1024, 1536), 't_plum.txt', False),
    'bare': (AI / 'm17/anise.png', (1024, 1536), 't_bare.txt', False),
    'bush': (AI / 'm17/cogon.png', (1536, 1024), 'p_bush.txt', False),
    'ice': (AI / 'm17/rocks.png', (1536, 1024), 'p_ice.txt', False),
    'lamp': (AI / 'm16/lamp.png', (1024, 1536), 'p_lamp.txt', False),
}


def put(src, size, scale=2):
    im = Image.open(src).convert('RGBA')
    im = im.crop(im.getbbox())
    k = min(scale, (size[0] - 80) / im.width, (size[1] - 120) / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    c = Image.new('RGBA', size, MAG)
    c.alpha_composite(im, ((size[0] - im.width) // 2, size[1] - im.height - 40))
    return c.convert('RGB')


def main(work):
    work = Path(work)
    common, rules = (P / 'common.txt').read_text(), (P / 'house_rules.txt').read_text()
    for name, (src, size, prompt, house) in JOBS.items():
        d = work / name
        d.mkdir(parents=True, exist_ok=True)
        put(src, size).save(d / 'in.png')
        (d / 'prompt.txt').write_text(common + (rules if house else '') + (P / prompt).read_text())
    # nền
    G = ROOT / 'games/Assets/GameAssets/maps'
    d = work / 'bgfar'
    d.mkdir(exist_ok=True)
    Image.open(G / '10040.png').convert('RGB').save(d / 'in.png')
    shutil.copy(P / 'bgfar.txt', d / 'prompt.txt')
    d = work / 'bgnear'
    d.mkdir(exist_ok=True)
    im = Image.open(G / '10039.png').convert('RGBA')
    c = Image.new('RGBA', im.size, MAG)
    c.alpha_composite(im)
    px = c.load()
    for y in range(310):
        for x in range(c.width):
            px[x, y] = MAG
    c.convert('RGB').save(d / 'in.png')
    shutil.copy(P / 'bgnear.txt', d / 'prompt.txt')
    # thang: ô thang 33–36 của M17 xếp chồng 4 lần (một cây thang dài) phóng 2×
    t = Image.open(AI / 'm17/terrain.png').convert('RGBA')
    cell = lambda n: t.crop((((n - 1) % 8) * 96, ((n - 1) // 8) * 96, ((n - 1) % 8 + 1) * 96, ((n - 1) // 8 + 1) * 96))
    lad = Image.new('RGBA', (96, 96 * 8))
    for k in range(8):
        lad.alpha_composite(cell(36), (0, 96 * k))
    d = work / 'ladder'
    d.mkdir(exist_ok=True)
    c = Image.new('RGBA', (1024, 1536), MAG)
    big = lad.resize((192, 1536), Image.LANCZOS)
    c.alpha_composite(big, ((1024 - 192) // 2, 0))
    c.convert('RGB').save(d / 'in.png')
    shutil.copy(P / 'ladder.txt', d / 'prompt.txt')
    # đất: cảnh khuôn của ground_scene.py + mẫu cách vẽ (đất M17 đã duyệt)
    d = work / 'ground'
    shutil.copy(P / 'terrain.txt', d / 'prompt.txt')
    full = Image.open(ROOT / 'design/map-art/out/M17_full.png').convert('RGB')
    full.crop((0, 560, 1300, 1430)).resize((1536, 1028), Image.LANCZOS).crop((0, 0, 1536, 1024)).save(d / 'style.png')
    print('jobs ->', work)


if __name__ == '__main__':
    main(sys.argv[1])
