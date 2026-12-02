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
| 7 | Khung đứng đầu của nhân vật | luôn khung 0 | `nextInt(18)` | Codex + Claude | sửa trong nhánh `fix-lunge2` |
| 8 | Rung máy khi đòn mạnh | một lần `Handheld.Vibrate()` | 4 nhịp (120, 255), (60, 179), (60, 115), (60, 64) | Codex + Claude | sửa trong nhánh `fix-lunge2` |

## Chưa rõ (❓)

| Phần | Đã biết | Còn thiếu |
|---|---|---|
| Nguồn thời gian của đồng hồ | game: giờ hệ thống (`currentTimeMillis`); remake: đếm tick | Chỉ lệch khi khung hình bỏ bước. Chưa quyết định có đổi không |
| Độ dài lượt | `sqnc.g(n)` 0x1535000 gán `sqcz.a = n × 1000`; số 15000 trong hàm dựng chỉ là giá trị đầu. Codex ghi "15 s" là sai | Giá trị `n` ở `sqnc.a3`/`a4`/`a73`: giả lập `a3` để chắc là 30 của gói |
| Tâm phóng nhịp đập của số đỏ | `translate(A, f(B…))`, `Method a(FF)F` ở 0xa08e18 | Đọc `f`. Remake phóng quanh tâm đĩa |
| Điểm A/B của viên cờ | remake: tâm ô; game: góc ô (0x809844…0x809850) | Neo vẽ của viên: chưa chắc có lệch trên màn |
| Banner thắng/thua, màn kết quả, về bản đồ | `text_win`/`text_lose` (`sqmx.java:159–169`) | Bảng khung, vị trí, thời lượng |
| Khung hộp Kỹ năng/Túi đồ/Cài đặt/Chat/Đầu hàng | xem mục Khớp | Vị trí khung, lưới, hoạt ảnh mở/đóng |
| Trận có chạy tiếp dưới hộp thoại không | remake chạy tiếp (`BattleScreen.cs:176`) | Điều kiện ở 0x1308dcc, 0x76f9ac |
| Vùng A, B, C | Codex mới rà một phần | Các mục còn lại trong `A.md`, `B.md`, `C.md` |

## Khớp (✅)

| Phần | Giá trị | Địa chỉ |
|---|---|---|
| Vị trí đĩa đồng hồ | như bảng bố cục ([battle-screen.md](../battle-screen.md#đồng-hồ-lượt)); mock so với `s0.png` khớp | `sqmx.z36` 0x13fc288 |
| Vùng cuộn hộp Kỹ năng | 300×222 | 0x2884e74, 0x2885000 |
| Vùng cuộn hộp Túi đồ | 323×200 | 0x2854e48…0x2854e54, 0x2854fd8 |
| Nút đóng hộp Kỹ năng/Túi đồ | đóng ngay, không hoạt ảnh (`hide(null)`) | 0x2890f34, 0x285ec40 |
| Chữ hộp Đầu hàng | "Chú ý", "Bạn muốn thoát khỏi trận đấu", "Có", "Không" | 0x150ff54 |
