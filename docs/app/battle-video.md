# Đo trên video trận thật, 30/11

Mục đích: quay màn hình (không Frida) một trận thật của game 1.1.2 trên máy test để đối chiếu với phần đọc tĩnh trong
[battle-screen.md](battle-screen.md) và [battle-transition.md](battle-transition.md). Số đo trên ảnh chỉ để kiểm, giá trị Unity dùng
vẫn phải lấy từ code (quy tắc của người dùng).

## Kết quả phiên 30/11: chưa quay được

Lúc lấy khoá máy, game **không** ở bản đồ như dự kiến mà đang ở **màn trận** (đấu với Gà Điên cấp 1, không biết ai bật), với hộp
**"Thông báo / Mất kết nối với máy chủ! / Đóng"** đè lên giữa màn. Theo quy tắc phiên (mất kết nối thì dừng, không đăng nhập lại),
không bấm gì, không quay video, nhả khoá ngay. Chỉ có một ảnh chụp màn trận đứng yên (khung `s0.png`, lưu trong
`captures/battle-video-2026-11-30/`, gitignored; ảnh thứ hai bị xoá vì dính banner Zalo).

Ảnh này là ảnh màn trận 1.1.2 đầu tiên trong `captures/`, nên đo được phần bố cục không bị hộp thoại che. Phần hoạt ảnh và luồng
bản đồ → trận → bản đồ: chưa đo, cần một phiên quay khác khi game đã đăng nhập lại ở bản đồ.

## Bố cục (một khung, ảnh 2400×1080)

> **Đã kiểm bằng binary (30/11 tối).** Ảnh chụp lúc thanh "Bảng ghép" ở **50 %** (u = 24); mặc định game là 100 % (u = 48). Mọi
> số đo trong bảng khớp công thức với u = 24; cột "Kết luận" dưới đây là kết luận cũ trước khi đọc binary. Bảng đúng ở
> [battle-screen.md#kiểm-lại-bằng-binary-3011-tối](battle-screen.md#kiểm-lại-bằng-binary-3011-tối): cột nút có **3** ô (đỉnh
> 200 / 276 / 352), "Tự chơi" thay ô Kỹ năng khi tự đánh trên bản đồ đang bật, Cài đặt ở `W − 101`, chữ dưới nút sát đáy nút
> (mép trên dòng ở đáy + 2), huy hiệu mây + vòng tròn chính là `hud_level_badge`.

Quy đổi: vùng game bắt đầu ở x = 93 px (tai thỏ), rộng 2307 px; stage 1068×500, tỉ lệ 1080 / 500 = **2,16 px mỗi đơn vị**.
`x_stage = (x_px − 93) / 2,16`, `y` tính từ trên xuống (`y_lên = 500 − y_xuống`). Sai số đo ±1 px ≈ ±0,5 đơn vị.

| Phần tử | Đo (px trên máy) | Stage (y xuống) | So với code (battle-screen.md) | Kết luận |
|---|---|---|---|---|
| Vùng ô của bàn (trong viền vàng) | x 1043,5…1449,5; y 413,5…819,5 | x 440,0…628,0; y 191,4…379,4; tâm (534,0; 285,4) | Bàn 336 = 8 × 42 | **lệch**: cả bàn 188 đơn vị, ô ≈ 50,75 px = **23,5** đơn vị (= 42 × 0,56). Tâm x đúng giữa stage (534) |
| Viền bàn (dải ngọc ngoài) | x 1028…1464; y 397…834; dải ngọc dày 10 px, viền vàng trong 3 px | x 432,9…635,0; y 183,8…386,3 | không có số vị trí | **mới** |
| Đĩa đồng hồ (mái đình + vòng tròn) | hộp ≈ x 1165…1327, y 237…402; vòng tròn ngoài Ø ≈ 126 px, tâm x 1246 | cỡ ≈ 75 × 76; tâm ≈ (534; 148); vòng tròn Ø ≈ 58 | `mb_clock_plate` 78×79, vẽ lệch −39, −39,5 | cỡ **khớp** trong sai số (đo bằng mắt trên nền trời); vị trí **mới**. Đáy mây của đĩa chạm mép trên viền bàn (y 397). Khung này **không có số giây** trên đĩa |
| Nút Chat (tròn xanh viền vàng) | x 2080…2171, tâm (2125,5; 48,5), Ø 91 | tâm (941,0; 22,5), Ø 42 | `sqad.layout`: `j = (W − 105 − 44, H − 44, 44, 44)` → tâm (941; 478 y lên = 22 y xuống) | **khớp** (hình `j` là nút Chat) |
| Nút Cài đặt (bánh răng) | x 2185…2274, tâm (2229,5; 48,5), Ø 89 | tâm (989,1; 22,5), Ø 41 | `battle_setting` 44×44; vị trí chưa đọc | **mới**: mép trái ≈ 967 = W − 101 |
| Nút Kỹ năng | vòng tròn x 115…220, tâm (167,5; 487), Ø 105 | tâm (34,5; 225,5), Ø 48,6 | `battle_skill` 52×52 | **mới** (vị trí). Ảnh xám = bản `_disabled` |
| Nút Túi đồ | tâm (167,5; 650) | tâm (34,5; 300,9) | `battle_bag` 52×52 | **mới**. Xám (`_disabled`) |
| Nút Đầu hàng | tâm (167,5; 815) | tâm (34,5; 377,3) | `battle_surrender` 52×52, chữ "Đầu hàng"/"Thoát" | **mới**. Xanh (bật); chữ "Đầu hàng" khi đánh quái |
| Khoảng cách ba nút | 163–165 px | ≈ 75,5 | | **mới** |
| Chữ dưới nút | đỉnh chữ "Kỹ năng" ≈ 40 px dưới đáy vòng tròn | | `azukibd16`, `WHITE` | **mới** (vị trí) |
| Nút "Tự chơi" | **không thấy** trong khung | | `battle_manual` 52×52 + "Tự chơi" (`sqad.a10`) | **cần đọc code**: điều kiện hiện (có thể chỉ hiện ở trạng thái/lượt khác) |
| Huy hiệu cấp bên mình (mây + vòng tròn số) | tâm (631; 397); vòng tròn Ø ≈ 48, cả mây rộng ≈ 110 | tâm (249,1; 183,8) | `hud_level_badge` 64×26 | **lệch/cần đọc code**: hình thấy là vòng tròn có mây hai bên (≈ 51 × 22 đơn vị), không giống một nhãn 64×26 |
| Huy hiệu cấp bên đối thủ | tâm (1860; 397) | tâm (818,9; 183,8) | | đối xứng với bên mình qua x = 534 (lệch 1 px) |
| Tên bên mình | bắt đầu x 707, đường giữa chữ y ≈ 400 | x từ 284,3 | `chelthmbd14` | **mới**: tên nằm **bên phải** huy hiệu, trên khung |
| Tên đối thủ ("Gà Điên") | x 1679…1785 | kết thúc ở 783,3 | | **mới**: căn phải, nằm bên trái huy hiệu (gương của bên mình) |
| Mép ngoài khung ngang hai bên | trái x ≈ 562, phải x ≈ 1930; mép trên ≈ 425 | 217,1 và 850,5; y ≈ 197 | khung 207×52/60 | khoảng từ mép ngoài tới viền bàn ≈ 466 px = 215 đơn vị, **gần** 207 (phần giữa bị hộp thoại che, chưa kết luận) |
| Nhân vật mình (tâm bóng dưới chân) | ≈ (883; 907) | ≈ (365,7; 420) | `sqll` x 0, −30, −50 / 370…; y 350 / 395 | **cần đọc code**: chưa biết gốc toạ độ của `sqll` |
| Quái (tâm bóng) | ≈ (1635; 897) | ≈ (713,9; 415) | | khoảng cách hai bên ≈ 348 đơn vị (code: 370 giữa x 0 và 370) |
| Dòng FPS | chữ bắt đầu ≈ (118; 1030) | ≈ (11,6; 477) | `sqdo` ở (10, 10) | **khớp** trong sai số |
| Nền | ảnh làng (chùa, tường, ao, cầu đá) | | `bkplay` 1074×600 (không theo bản đồ) | không kiểm được tên ảnh từ ảnh chụp |

Bị hộp thoại che (x 569…1924, y 411…666), chưa đo: chân dung, thanh máu / nội lực / thời gian / nộ, phần trên của bàn.

## Cần đọc code

| Mục | Bằng chứng | Hướng đọc |
|---|---|---|
| Hệ số vẽ bàn 0,56 (ô 23,5 đơn vị stage thay vì 42) | `s0.png`, vùng ô x 1043,5…1449,5 | Có thể do thanh "Bảng ghép" (`match_board_land`, `sqmx.f()`), hoặc lớp trận dùng hệ toạ độ J2ME khác stage 1068×500. Đọc chỗ dùng `match_board_land` và tỉ lệ `sqdr`/`sql` của màn trận |
| Vị trí nút Cài đặt (tâm 989, 22,5) và cột ba nút bên trái (x 34,5; y 225,5 / 300,9 / 377,3) | `s0.png` | Nhánh `k`, `l` và ô 52×70 trong `sqad.layout` (0x3683964) |
| Nút "Tự chơi" không hiện | `s0.png` | Điều kiện vẽ trong `sqad.a10` (0x368f1c0) |
| Huy hiệu cấp dạng mây + vòng tròn | `s0.png` quanh (631; 397) | `o.sqa.a6` (0x1c95f9c): ảnh nào thật sự được vẽ ngoài `hud_level_badge` |
| Đĩa đồng hồ không có số | `s0.png` quanh (1246; 320) | Có thể đồng hồ ẩn số khi mất kết nối hoặc ngoài lượt; xem điều kiện vẽ số trong `sqcz.a10` |
| Chỗ đứng hai nhân vật | `s0.png` (883; 907), (1635; 897) | Gốc toạ độ và tỉ lệ của `sqll` (x 0 / 370, y `sqll.o()` 350 / 395) |

## Còn phải quay

Toàn bộ danh sách của phiên (đánh từ bản đồ, chuyển cảnh, tráo đúng/sai, gợi ý 10 s, lượt đối thủ, dây chuyền, kỹ năng, chữ nổi,
banner thắng, về bản đồ, mở màn trận thứ hai) chưa có số đo nào. Cần game đăng nhập lại ở bản đồ (việc của người dùng) rồi chạy lại
phiên quay.
