"""Bố cục M16 Thiên Môn (đường lên Cửa Trời): mặt đất nhiều gò hàng 23–26, bốn nhà trên mặt đất, đỉnh mây bên phải có
cổng THIÊN MÔN. Cách sinh đảo, thang, kiểm tra ở layout_ai.py.
Chạy để in bố cục dạng chữ: python3 layout_m16.py [seed]"""
import layout_ai as A

SPEC = A.Spec(
    ground=[(0, 15, 26), (18, 25, 24), (27, 32, 25), (34, 47, 26), (50, 54, 24), (56, 57, 23), (59, 75, 25),
            (77, 82, 23), (85, 96, 26), (98, 104, 24), (106, 118, 25), (120, 126, 23), (128, 149, 24)],
    buildings={'hall': (25, 5, 6, 4), 'library': (25, 39, 5, 6), 'moon': (24, 63, 9, 5), 'tower': (24, 109, 6, 6)},
    summit=(6, 119, 147),               # đỉnh mây: cổng Thiên Môn
    summit_keep=(119, 140),             # đào, đèn, cổng trên đỉnh: thang xuống ở phía phải
    seed=9,
)

if __name__ == '__main__':
    A.cli(SPEC)
