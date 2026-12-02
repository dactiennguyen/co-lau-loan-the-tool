# 13. Rà màn trận: vị trí, hoạt ảnh, hộp thoại (02/12/2026)

Đợt rà toàn màn trận, chỉ so với binary (`libgdx-flashds.so` 1.1.2 + jadx), không dùng ảnh chụp làm chuẩn.

- **Cách chạy:** Codex Terra rà 4 vùng:
  - A: bố cục tĩnh;
  - B: hoạt ảnh bàn cờ;
  - C: nhân vật, đòn, kỹ năng, số;
  - D: vào trận, VS, đồng hồ, hết trận, hộp thoại.
- **Đợt rà chưa xong:** Codex hết lượt và người dùng dừng giữa chừng. Mọi vùng đều còn mục chưa xét. Đề bài và báo cáo dở nằm trong `captures/evidence-audit-battle/cx/`.
- **Khi rà tiếp:** đọc `common.md`, `A.md`, `B.md`, `C.md`, `D1.md`, `D2.md` trong thư mục đó. Mục nào đã có ở đây thì không rà lại.

Cột "Ai đọc":
- **Codex:** chỉ Codex đọc. Phải REA lại trước khi sửa.
- **Claude:** đã tự đọc lại ở địa chỉ ghi kèm.

## Lệch (❌)

| # | Phần | Remake trước | Game | Ai đọc | Trạng thái |
|---|---|---|---|---|---|
| 1 | Vị trí số trên đồng hồ | đỉnh số `B − 14` (theo tâm cả đĩa), đĩa `B − 39,5` | đĩa `round(B − 39,5)` = `B − 39`; đỉnh số `round(pT + 46,7 − 14)` = `B − 6`, tức số nằm giữa **vòng tròn** (thấp hơn tâm đĩa 7,2 vì mái) | Claude: 0xa0b6c4…0xa0b6ec, 0xa082c4…0xa082dc, 0xa0799c | **đã sửa** (`fix-battle-ui`) |
| 2 | Làm tròn số giây | `round(rem/1000)` | làm tròn **lên**: `rem/1000 + (rem mod 1000 ≠ 0)` | Claude: `sqcz.a_` 0xa0d14c…0xa0d29c | **đã sửa** |
| 3 | Lúc số chuyển đỏ | đỏ khi số (làm tròn gần) < 6, tức từ 5,5 s | `s < 6` trên số đã làm tròn lên, tức từ **≤ 5000 ms** | Claude: 0xa0ae88, `o.sqf.a(J)Z` 0x1cba590 | **đã sửa** (theo mục 2) |
| 4 | Panel bảng VS trượt vào | bước 8, 7, rồi kẹp 5: dừng ở x 364 / 404 | bước 8, 7, 6: dừng ở x 365 / 403 | Codex: `sqdm.java:103–104`, 0xa60138, 0xa60f60, 0xa62ab0, 0xa63628 | chờ REA |
| 5 | Mở ô chat trong trận | ô nhập không được chọn sẵn | `Stage.setKeyboardFocus(ô chat)` | Codex: 0x29bf858 | chờ REA |
| 6 | Kéo giãn viên rơi khi đúng nửa | `Math.Round` (làm tròn về số chẵn) | Java `Math.round` (nửa làm tròn lên), 0x97c258 | Codex: `sqck.c` 0x97c168…0x97c348 | chờ REA (lệch 0,06 điểm ảnh) |
| 7 | Khung đứng đầu của nhân vật | luôn khung 0 | `nextInt(18)` | Codex + Claude | **đã sửa** (da1d950d) |
| 8 | Rung máy khi đòn mạnh | một lần `Handheld.Vibrate()` | 4 nhịp (120, 255), (60, 179), (60, 115), (60, 64) | Codex + Claude | **đã sửa** (da1d950d) |
| 9 | Hộp Đầu hàng | `UiKit.Confirm`: "Chú ý", "Có"/"Không", nền tối 0,45, khung 758 × 167, nút 117 × 40 | `com.g.e.sqam`: không tiêu đề, không tối nền, "OK"/"Hủy", `window_bg` 636 × max(100, L + 82) tại (216, 200), lời regular16 đen 600 × 17, OK 148 × 36 tại 386, Hủy 134 × 36 tại 554, ←/→/ENTER | Claude + REA mù: 0x1512470, `sqam.a3` 0x28e30c0, [bảng](../battle-screen.md#hộp-đầu-hàng) | **đã sửa** (`fix-battle-end`) |
| 10 | Rộng nút OK/Hủy | 100 (cả hai REA trước suy ra) | `max(100, pref + 24)` với pref ≥ bề rộng ảnh nền (124 / 110) → 148 / 134 | Claude: `Button.getPrefWidth`, `NinePatchDrawable.setPatch`, Frida cỡ ảnh | **đã sửa** |
| 11 | Thứ tự khi bấm OK | `Surrender()` của nguồn trận rồi mới `Leave()` | dỡ trận (exitGame, `c2s/11`) rồi mới `c2s/40` | Claude + REA mù: `sqnd.run` 0x14a4484 | **đã sửa** |
| 12 | Lúc nút trong trận chạy | `Button.onClick` (nhả tay) | touchDown: `sqae.touchDown` → `sqad.a(sqad,I)` 0x367fc30 → `sqad.a1` | Claude: `a16` 0x36930c8 | **đã sửa** (`Hu.Down`) |
| 13 | Bật/tắt nút | Kỹ năng/Túi đồ bật cả lượt mình; Đầu hàng không bao giờ tắt, không chạy khi `Finished` | q mỗi khung (`sqdk.a(ZZI)` 0x3816390): Kỹ năng/Túi đồ chỉ bật ở q 2 (trạng thái 8, lượt mình, `!A`); Đầu hàng tắt chỉ ở q 0 (dỡ trận), vẫn bật lúc banner hết trận; toast chỉ khi q 1 | Claude: 0x38166d8, 0x36828b0, `sqnc.A` 0x154e394 / 0x152650c | **đã sửa** |

## Chưa rõ (❓)

| Phần | Đã biết | Còn thiếu |
|---|---|---|
| Nguồn thời gian của đồng hồ | game: giờ hệ thống (`currentTimeMillis`); remake: đếm tick | Chỉ lệch khi khung hình bỏ bước. Chưa quyết định có đổi không |
| Độ dài lượt | `sqnc.g(n)` 0x1535000 gán `sqcz.a = n × 1000`; số 15000 trong hàm dựng chỉ là giá trị đầu. Codex ghi "15 s" là sai | Giá trị `n` ở `sqnc.a3`/`a4`/`a73`: giả lập `a3` để chắc là 30 của gói |
| Tâm phóng nhịp đập của số đỏ | `translate(A, f(B…))`, `Method a(FF)F` ở 0xa08e18 | Đọc `f`. Remake phóng quanh tâm đĩa |
| Điểm A/B của viên cờ | remake: tâm ô; game: góc ô (0x809844…0x809850) | Neo vẽ của viên: chưa chắc có lệch trên màn |
| Banner thắng/thua, màn kết quả, về bản đồ | `text_win`/`text_lose` (`sqmx.java:159–169`) | Bảng khung, vị trí, thời lượng |
| Khung hộp Kỹ năng/Túi đồ/Cài đặt/Chat | xem mục Khớp | Vị trí khung, lưới, hoạt ảnh mở/đóng |
| Nghĩa `sqsz.d ∈ {3, 4, 5}` và `sqsz.H` trong `sqnc.A` | `A = e && d ∈ {3,4,5} && !H && g ∈ {0,2}`, `e` = cờ thắng của `s2c/19` | Đọc bộ dựng `sqsz` theo từng gói |
| Chế độ xem trận (q 3) | "Thoát", ẩn Kỹ năng/Túi đồ, `c2s/49` | Remake chưa có chế độ xem trận |
| Gói `c2s/40` qua mạng | remake chỉ có `OfflineBattleSource.Surrender` | Nguồn trận mạng |
| Vùng A, B, C | Codex mới rà một phần | Các mục còn lại trong `A.md`, `B.md`, `C.md` |

## Khớp (✅)

| Phần | Giá trị | Địa chỉ |
|---|---|---|
| Vị trí đĩa đồng hồ | như bảng bố cục ([battle-screen.md](../battle-screen.md#đồng-hồ-lượt)); mock so với `s0.png` khớp | `sqmx.z36` 0x13fc288 |
| Vùng cuộn hộp Kỹ năng | 300×222 | 0x2884e74, 0x2885000 |
| Vùng cuộn hộp Túi đồ | 323×200 | 0x2854e48…0x2854e54, 0x2854fd8 |
| Nút đóng hộp Kỹ năng/Túi đồ | đóng ngay, không hoạt ảnh (`hide(null)`) | 0x2890f34, 0x285ec40 |
| Chữ hộp Đầu hàng | "Bạn muốn thoát khỏi trận đấu", "OK", "Hủy" (hộp "Chú ý"/"Có"/"Không" ở 0x150ff54 là mã 11111 của menu cũ) | 0x1512470, 0x28e2fd0 |
| Trận chạy tiếp dưới hộp Đầu hàng | `sqmb.e_()` không xét hộp; remake `StepTicks` chạy tiếp | 0x1308dcc |
| Hủy / không hoạt ảnh / chạm ngoài | `hide(null)`; `show(stage, null)`; modal | 0x28e75b0, 0x28e5c44 |
