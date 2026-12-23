"""Bố cục M30 Tuyết Lĩnh (dáng ô bộ 3 như M17, layout_ts3): mặt đất lên xuống tám đoạn từ trái sang phải: Trạm Biên ở
mép trái (hàng 26, chỗ vòng xoáy từ M17 và NPC giao nhiệm vụ), Hàn Sơn Tự, cao nguyên giữa map (hàng 19) có trại thợ săn,
Băng Động, trại luyện binh ở mép phải; đỉnh tuyết hàng 5 có BĂNG MÔN và một đoạn phẳng cho làn boss.
Giữa hai đoạn mặt đất cách nhau d hàng là đúng d cột dốc 45°. Chạy để in bố cục dạng chữ: python3 layout_m30.py [seed]"""
import layout_ts3 as K

SPEC = K.Spec(
    ground=[(0, 16, 26), (19, 34, 24), (38, 52, 21), (55, 72, 19), (76, 92, 22), (95, 110, 24), (114, 128, 21),
            (133, 149, 25)],
    # (hàng đáy, cột trái, rộng, cao): cao = cao ảnh + 2 hàng trống để đảo không đè sát mái
    buildings={'tram': (25, 2, 6, 5), 'tu': (23, 25, 7, 7), 'camp': (18, 58, 6, 5), 'cave': (21, 84, 5, 6),
               'rcamp': (24, 142, 6, 6)},
    summit=(5, 96, 122),                # đỉnh Tuyết Lĩnh: BĂNG MÔN (cột 98–103) + làn boss (cột 107–116)
    summit_keep=(96, 117),              # cổng, làn boss: thang xuống ở phía phải
    seed=352,                           # 2 thang (cách nhau 103 cột), 17 ô bậc dốc, 40 đảo
)

if __name__ == '__main__':
    K.cli(SPEC)
