"""Nút "Đánh hộ" trong trận (battle_assist.png, 104×104): đế của nút Đầu hàng gốc + đầu robot (robot.png, Codex vẽ theo
design/icon-art/jobs/nut_danh_ho.json, lần 1 ô 1).
Chạy: python3.13 design/ui-art/auto/battle_button.py [file ra]"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'design/icon-art'))
import cards  # noqa: E402
import icon  # noqa: E402

ART = ROOT / 'games/Assets/GameAssets/unclassified'
BASE, GLYPH, SIZE = 'battle_surrender.png', Path(__file__).with_name('robot.png'), (66, 64)


def base():
    """Đế nút, bỏ lá cờ: lấy phần lòng nút cùng sắc với vành, lấp chỗ ký hiệu bằng mặt cong (như cards.disc)."""
    a = cards.load(ART / BASE)
    n = a.shape[0]
    y, x = np.mgrid[:n, :n]
    r = np.hypot(x - (n - 1) / 2, y - (n - 1) / 2) / (n / 2)
    rgb = a[..., :3] / 255
    unit = rgb / np.maximum(np.linalg.norm(rgb, axis=-1, keepdims=True), 1e-3)
    tone = np.median(unit[(r > 0.64) & (r < 0.72)], 0)
    known = (r < 0.72) & (unit @ tone > 0.985) & (rgb.max(-1) < 0.97)
    return cards.image(cards.surface(a, known, r < 0.70, 4))


def button():
    out = base()
    g = icon.grade(icon.shrink(Image.open(GLYPH).convert('RGBA'), *SIZE))
    out.alpha_composite(g, ((out.width - g.width) // 2, (out.height - g.height) // 2 - 2))
    return out


if __name__ == '__main__':
    button().save(sys.argv[1] if len(sys.argv) > 1 else ART / 'battle_assist.png')
