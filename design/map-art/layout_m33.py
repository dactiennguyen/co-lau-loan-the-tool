"""Bố cục M33 Vạn Độc Trạch (tên tạm; đầm lầy độc, rừng tre, cấp 230; dáng ô bộ 3 như M30, M31, layout_ts3): mặt đất lên
xuống tám đoạn từ trái sang phải: Nhà Sàn ở mép trái (hàng 24, chỗ vòng xoáy từ M31 và NPC giao nhiệm vụ), Dược Lư,
đầm trũng giữa map (hàng 26), Miếu Xà Thần, trại tỷ thí ở mép phải; đỉnh rừng tre hàng 5 có ĐỘC MÔN và một đoạn phẳng cho
làn boss. Giữa hai đoạn mặt đất cách nhau d hàng là đúng d cột dốc 45°.
Chạy để in bố cục dạng chữ: python3 layout_m33.py [seed]"""
import layout_ts3 as K

SPEC = K.Spec(
    ground=[(0, 14, 24), (18, 33, 21), (37, 53, 24), (56, 72, 26), (77, 92, 22), (96, 112, 25), (117, 130, 21),
            (134, 149, 24)],
    # (hàng đáy, cột trái, rộng, cao): cao = cao ảnh + 2 hàng trống để đảo không đè sát mái
    buildings={'camp': (23, 2, 6, 5), 'herb': (20, 26, 6, 6), 'shrine': (21, 86, 5, 6), 'rcamp': (23, 143, 6, 6)},
    summit=(5, 60, 86),                 # đỉnh rừng tre: ĐỘC MÔN (cột 62–67) + làn boss (cột 70–82)
    summit_keep=(60, 83),               # cổng, làn boss: thang xuống ở phía phải
    seed=463,                           # 3 thang (cột 4, 52, 110; dài nhất 8 hàng), 25 ô bậc dốc, 40 đảo; 311 bị
                                        # MapFloorTests bắt: rơi chéo từ đảo cao xuyên ô dốc cột 15–17, 93–95
)

if __name__ == '__main__':
    K.cli(SPEC)
