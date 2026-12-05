"""Bố cục M17 Mẫu Sơn (bản 2: đất nâu đỏ, đường đất nện, cỏ tranh; dáng ô bộ 3): đường núi lên dần từ trái tới giữa map
(hàng 19), xuống lại bên phải; bốn nhà trên mặt đất: biệt thự Pháp đổ nát, chợ phiên, Đền Mẫu, nhà gỗ người Dao; đỉnh
mây giữa map có cổng MẪU SƠN. Giữa hai đoạn mặt đất cách nhau d hàng là đúng d cột dốc 45°.
Cách sinh đảo, thang, kiểm tra ở layout_ts3.py. Chạy để in bố cục dạng chữ: python3 layout_m17.py [seed]"""
import layout_ts3 as K

SPEC = K.Spec(
    ground=[(0, 14, 26), (17, 22, 24), (24, 40, 23), (43, 48, 21), (51, 70, 19), (73, 80, 21), (84, 100, 24),
            (103, 108, 22), (112, 128, 25), (131, 149, 23)],
    buildings={'villa': (25, 3, 6, 5), 'market': (22, 28, 8, 4), 'den': (18, 56, 7, 4), 'dao': (23, 88, 9, 4)},
    summit=(5, 60, 84),                 # đỉnh Mẫu Sơn: cổng MẪU SƠN
    summit_keep=(60, 76),               # cổng, đào trên đỉnh: thang xuống ở phía phải
    seed=157,
)

if __name__ == '__main__':
    K.cli(SPEC)
