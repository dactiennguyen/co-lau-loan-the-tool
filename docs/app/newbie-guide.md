# Hướng dẫn tân thủ (NewbieGuide)

Lớp hướng dẫn của game gốc 1.2.0 vc10 (`com.g.u.*`). Nó chạy cùng Nhiệm vụ tân thủ (nhiệm vụ 1, xem
[game-server/docs/rules/quests.md](../../game-server/docs/rules/quests.md#nhiệm-vụ-tân-thủ)). Số liệu lấy từ REA (giả lập, JNI trace,
jadx). Báo cáo đầy đủ: `captures/evidence-newbie-guide/report.md` (không có trong git). Ảnh điện thoại để so: `captures/pn1-2026-12-02/t01`–`t09`.

## Cách chạy

- **Bật.** Mỗi lần nhận `s2c/39` (nhiệm vụ chính), client gọi `com.g.u.sqa.a()`, đặt `sqa.u = true`. Không xét cấp, không có cờ trong
  s2c/9, không lưu Preferences.
- **Mỗi khung hình.** `sqk.act` gọi `sqa.a(sqk)` 0x3749284. Hàm này điền trạng thái `sqf`, chọn bước bằng `sqe.a(sqf)` 0x3781e44, rồi
  hiện lớp phủ `sqk.a(...)` hoặc ẩn nó bằng `sqk.b()`.
- **Không lưu.** `sqa.u/v/w/x` chỉ nằm trong bộ nhớ. Bước luôn lấy từ nhiệm vụ server gửi, nên vào lại game thì hướng dẫn chạy tiếp ở bước
  đó.
- **Gói tin.**
  - Game gốc gửi `c2s/1194` (rỗng) một lần cho mỗi bước, ở nhánh COMPLETE.
  - Remake gửi `c2s/24 OpenPanel` lúc mở bảng: Cẩm nang, Bản thân, thẻ Chỉ số, thẻ Kỹ năng ([SelfWindow.cs](../../games/Assets/Games/Runtime/UI/Screens/World/Hud/Windows/SelfWindow.cs),
    [GuideWindow.cs](../../games/Assets/Games/Runtime/UI/Screens/World/Hud/Windows/GuideWindow.cs)). Vì vậy nhánh COMPLETE của remake
    chỉ ẩn lớp phủ và nhớ bit của bước.

## Chọn bước (nhiệm vụ 1)

Theo thứ tự kiểm tra:

| Điều kiện | Bước | Chữ | Đích | Chế độ |
|---|---|---|---|---|
| chưa bật, nhiệm vụ ≠ 1, bước ≥ 4, bit của bước đã có trong `v`, hoặc HUD đang ẩn | NONE | | ẩn | |
| bước 0 Cẩm nang mở; bước 1 Bản thân mở; bước 2 Bản thân ở thẻ Chỉ số; bước 3 Bản thân ở thẻ Kỹ năng (`sqe.c` 0x37880ac) | COMPLETE | | ẩn, `v` thêm bit của bước | |
| bước 0, chưa chào | WELCOME | "Chào mừng bạn đến với thế giới của Anh Hùng Loạn Thế!" (gốc: "… Cờ Lau Loạn Thế!"; remake đổi tên game) | hộp "Thông báo" có nút "Đóng" (`com.g.e.sqg`) | |
| bước 0, `x` = 0 / 1 / 2 | INTRO_CONTROLS / INTRO_QUEST / INTRO_MENU | `sqa.b[0..2]` | vùng điều khiển / bảng nhiệm vụ (mở ra nếu đang thu) / cụm menu (mở hàng nhanh) | 1 |
| bước 0, `x` ≥ 3, Menu đóng | FUNCTION_BUTTON | Chạm vào nút "Menu" | nút Menu | 0 |
| bước 0, `x` ≥ 3, Menu mở | GUIDE_TILE | Chọn "Cẩm nang" để mở bảng cẩm nang | ô 9 "Cẩm nang" của lưới Menu | 0 |
| bước 1–3, Bản thân đóng | HUD_GAUGE | Chạm vào khung nhân vật để mở bảng thông tin nhân vật | khung nhân vật | 0 |
| bước 2, Bản thân mở | TAB_STATS | Chọn "Chỉ số" để xem thông tin tiềm năng | thẻ 1 | 0 |
| bước 3, Bản thân mở | TAB_SKILLS | Chọn "Kỹ năng" để xem thông tin kỹ năng | thẻ 2 | 0 |

- `x` tăng mỗi lần bấm Tiếp tục (`sqa.d()`).
- Một bước chỉ hiện khi:
  - không có popup (`sqa.g()`);
  - đích có trên màn và không bị gì đè (`sqa.a(Actor, Rect)`, `sqa.b(Group, sqk, Rect)`).
- Remake kiểm tra "không bị đè" như sau: đích trên HUD cần không có cửa sổ nào mở; đích trong cửa sổ cần đúng cửa sổ đó đang mở; không được có hộp `UiModal`.

## Vị trí các đích (stage 1068 × 500, y xuống)

| Đích | Nguồn | Giá trị |
|---|---|---|
| vùng điều khiển `com.g.v.sqag` | hàm dựng `setBounds(0, 0, W, 150)` (y lên) | (0, 350, W, 150) |
| bảng nhiệm vụ `com.g.v.sqef` | hàm dựng `setSize(260, 106)`, `setPosition(0, H − 285)` (màn ngang) | (0, 179, 260, 106), theo ảnh nền `Quest/Body/Backing` khi bảng trượt |
| cụm menu `com.g.v.sqfu` | hàm dựng `setBounds(W − 300, H − 150, 300, 150)`; `sqfu.a(Rect)` gộp thêm `D` và (hàng nhanh mở) `G` | (W − 300, 0, 300, 150) gộp với bốn nút tròn và hàng nhanh của remake |
| nút Menu | `sqfu.b(Rect)` | ảnh `Menu` của `HudCluster` (818, 14, 44, 44) |
| ô Cẩm nang | `sqbm.a().a(9, r)` | ảnh "Cẩm nang" của bảng Menu và nhãn của nó |
| khung nhân vật | `sqis.a(Rect)` | gốc `Info` của `HudInfo` |
| thẻ Chỉ số, Kỹ năng | `sqcb.a(1)`, `sqcb.a(2)` | nút thẻ của Bản thân |

## Lớp phủ `sqk` (vẽ 0x37a4524)

- **Chỗ sáng.** Đích nới 6 mỗi phía, kẹp trong màn. Nền tối (0, 0, 0, 0,65) phủ bốn hình chữ nhật quanh nó.
- **Khung.** Màu #FFD91A, dày 2, nằm ngoài chỗ sáng. Không nhấp nháy.
- **Hộp chữ.**
  - Rộng `min(300, 0,7·W)`. Cao `20 + 20n` (chế độ 0) hoặc `72 + 20n` (chế độ 1), n = số dòng chữ chelthm16 ngắt ở `rộng − 20`.
  - Nền NinePatch `ui/dim_overlay`.
  - Chữ trắng, căn giữa, lề 10.
- **Chỗ đặt hộp** (`sqh.a` 0x378ff7c):
  - x lấy giữa đích, kẹp lề 10.
  - Trước hết thử đặt dưới đích, cách 20; không vừa thì đặt trên. Sau đó kẹp trong màn, lề 10.
  - Hàm viết `p.y + p.h + 20` trước. Ảnh t02 (hộp nằm dưới bảng nhiệm vụ dù phía trên còn chỗ) cho thấy hệ tọa độ ở đây là y xuống. Với t01
    và t04, hai cách hiểu cho cùng kết quả.
- **Nút Tiếp tục** (chế độ 1): `com.g.c.sqa("Tiếp tục", chelthm16)`, 140 × 42, giữa hộp, đáy cách đáy hộp 10, ảnh `ui/btn_blue`.
- **Bàn tay** (chế độ 0):
  - Ảnh `pointer` (`com.mh.r.sqh.o`), 48 × 288 gồm 6 khung xếp dọc, khung đầu ở trên. Mỗi khung 0,1 s, lặp lại.
  - Vẽ ở `(cx − 17, cy − 28, 48, 48)` (y lên), cx, cy là tâm đích chưa nới.
  - Sát mép phải thì vẽ lật, x = cx + 17.
- **Chạm.**
  - Chế độ 0: chạm chỉ lọt qua trong đích chưa nới; mọi chỗ khác bị nuốt.
  - Chế độ 1: nuốt hết, chỉ nút Tiếp tục nhận chạm.

## Remake

| Phần | Tệp |
|---|---|
| chọn bước, chỗ đặt hộp, khung bàn tay | [NewbieGuide.cs](../../games/Assets/Games/Runtime/UI/Screens/World/Hud/NewbieGuide.cs) |
| lớp phủ | [HudGuideOverlay.cs](../../games/Assets/Games/Runtime/UI/Screens/World/Hud/HudGuideOverlay.cs) |
| điền trạng thái, tìm đích, lời chào | [WorldHud.Guide.cs](../../games/Assets/Games/Runtime/UI/Screens/World/Hud/WorldHud.Guide.cs), gọi mỗi khung hình từ `WorldScreen.Present` |
| hằng số | [NewbieGuideSpec.cs](../../games/Assets/Games/Runtime/UI/Specs/NewbieGuideSpec.cs) |
| test | `Tests/EditMode/NewbieGuideTests.cs`; mock `newbie-*` trong `Editor/UiMock.Newbie.cs` |

## Còn mở

1. **Nhiệm vụ 3 "Những Việc Đầu Tiên"**, bước 2 (cộng tiềm năng) và bước 3 (điểm kỹ năng). REA đã có bảng bước, nhưng còn thiếu:
   - chữ của HUD_GAUGE cho nhiệm vụ 3;
   - vị từ `p` (`sqoo.a`);
   - đích của SKILL_UPGRADE.

   Ngoài ra, ô Cộng điểm của remake là một ngăn trong Bản thân, không phải hộp riêng có nút đóng như `com.g.e.sqa`. Remake chưa làm hướng dẫn
   cho nhiệm vụ 3.
2. Hệ tọa độ trong `sqd.a` khi vẽ chữ (`sqfs.f − y − 4`). Remake đặt dòng đầu cách đỉnh hộp 10.
3. Hai hình `D` và `G` mà `sqfu.a(Rect)` gộp vào. Remake gộp bốn nút tròn và hàng nhanh. Trên t03, khung kéo sang trái tới nút Thư.
4. Hình chữ nhật thật của `sqis.a(Rect)` (khung nhân vật). Remake dùng gốc `Info`.
5. Ai cuộn bảng Menu tới ô Cẩm nang (t05). Remake cuộn hết xuống khi ô bị khung cuộn che.
6. Ngưỡng lật bàn tay. Remake lật khi bàn tay lọt ra ngoài mép phải.
7. Phím: game gốc cho mọi phím (trừ Shift, CapsLock, F1–F12) bấm Tiếp tục, hoặc chạm giả vào đích ở chế độ 0. Remake chưa làm.
8. Ai gọi `com.f.sqa.v()` (đặt lại `u/v/w/x`). Remake giữ `v/w/x` trong `WorldHud` suốt phiên.
