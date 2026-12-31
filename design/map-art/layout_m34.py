"""Bố cục M34 Bích Hải Đảo (tên tạm; bờ biển, đảo đá, cấp 250; dáng ô bộ 3 như M30, M31, M33, layout_ts3): mặt đất lên
xuống tám đoạn từ trái sang phải: Làng Chài ở mép trái (hàng 24, chỗ vòng xoáy từ M33 và NPC giao nhiệm vụ), Bến Thuyền
trên bãi thấp (hàng 25), vách đá giữa map, Lăng Ông, trại tỷ thí ở mép phải; đỉnh vách hàng 5 có cổng LONG CUNG và một
đoạn phẳng cho làn boss. Giữa hai đoạn mặt đất cách nhau d hàng là đúng d cột dốc 45°.
Chạy để in bố cục dạng chữ: python3 layout_m34.py [seed]"""
import layout_ts3 as K

SPEC = K.Spec(
    ground=[(0, 15, 24), (18, 35, 22), (39, 55, 25), (60, 75, 21), (80, 95, 25), (99, 114, 22), (117, 131, 24),
            (135, 149, 21)],
    # (hàng đáy, cột trái, rộng, cao): cao = cao ảnh + 2 hàng trống để đảo không đè sát mái
    buildings={'camp': (23, 2, 6, 5), 'herb': (24, 47, 6, 6), 'shrine': (21, 107, 5, 6), 'rcamp': (20, 143, 6, 6)},
    summit=(5, 60, 86),                 # đỉnh vách: LONG CUNG (cột 62–67) + làn boss (cột 70–82)
    summit_keep=(60, 83),               # cổng, làn boss: thang xuống ở phía phải
    seed=425,                           # 3 thang (cột 26, 92, 118; dài nhất 8 hàng), 29 ô bậc dốc, 40 đảo; 727 (1 thang) bị
                                        # MapFloorTests bắt: rơi chéo xuyên ô dốc cột 101–102
)

if __name__ == '__main__':
    K.cli(SPEC)
