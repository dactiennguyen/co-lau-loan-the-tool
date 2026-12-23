"""Bố cục M31 Hỏa Diệm Sơn (dáng ô bộ 3 như M17, M30, layout_ts3): mặt đất lên xuống tám đoạn từ trái sang phải: Tiền Đồn
ở mép trái (hàng 25, chỗ vòng xoáy từ M30 và NPC giao nhiệm vụ), Lò Rèn, lòng chảo thấp, cao nguyên có Hỏa Động, trại
luyện võ ở mép phải; đỉnh núi lửa hàng 5 có HỎA MÔN và một đoạn phẳng cho làn boss.
Giữa hai đoạn mặt đất cách nhau d hàng là đúng d cột dốc 45°. Chạy để in bố cục dạng chữ: python3 layout_m31.py [seed]"""
import layout_ts3 as K

SPEC = K.Spec(
    ground=[(0, 15, 25), (19, 35, 22), (39, 55, 25), (60, 75, 21), (79, 94, 24), (99, 114, 20), (118, 131, 23),
            (134, 149, 21)],
    # (hàng đáy, cột trái, rộng, cao): cao = cao ảnh + 2 hàng trống để đảo không đè sát mái
    buildings={'camp': (24, 2, 6, 5), 'forge': (21, 28, 7, 7), 'cave': (20, 68, 5, 6), 'rcamp': (20, 143, 6, 6)},
    summit=(5, 50, 76),                 # đỉnh núi lửa: HỎA MÔN (cột 52–57) + làn boss (cột 61–72)
    summit_keep=(50, 73),               # cổng, làn boss: thang xuống ở phía phải
    seed=19,                            # 3 thang (cột 42, 57, 74; dài nhất 8 hàng), 21 ô bậc dốc, 40 đảo; làn quái mặt đất ≥ 12 cột
)

if __name__ == '__main__':
    K.cli(SPEC)
