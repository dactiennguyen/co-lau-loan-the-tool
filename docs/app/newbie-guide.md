# Hướng dẫn tân thủ (NewbieGuide)

Lớp hướng dẫn của game gốc 1.2.0 vc10 (`com.g.u.*`). Nó chạy cùng Nhiệm vụ tân thủ (nhiệm vụ 1, xem
[game-server/docs/rules/quests.md](../../game-server/docs/rules/quests.md#nhiệm-vụ-tân-thủ)) và hai bước của nhiệm vụ 3 "Những Việc Đầu
Tiên" (cộng tiềm năng, dùng điểm kỹ năng). Số liệu lấy từ REA (giả lập, JNI trace,
jadx). Báo cáo đầy đủ: `captures/evidence-newbie-guide/report.md` và `quest3.md` (không có trong git). Ảnh điện thoại để so: `captures/pn1-2026-12-02/t01`–`t09`.

## Cách chạy

- **Bật.** Mỗi lần nhận `s2c/39` (nhiệm vụ chính), client gọi `com.g.u.sqa.a()`, đặt `sqa.u = true`. Không xét cấp, không có cờ trong
  s2c/9, không lưu Preferences.
- **Mỗi khung hình.** `sqk.act` gọi `sqa.a(sqk)` 0x3749284. Hàm này điền trạng thái `sqf`, chọn bước bằng `sqe.a(sqf)` 0x3781e44, rồi
  hiện lớp phủ `sqk.a(...)` hoặc ẩn nó bằng `sqk.b()`.
- **Không lưu.** `sqa.u/v/w/x` chỉ nằm trong bộ nhớ. Bước luôn lấy từ nhiệm vụ server gửi, nên vào lại game thì hướng dẫn chạy tiếp ở bước
  đó.
- **Đăng xuất thì đặt lại** (REA 03/12, JNI trace 1.2.0): `com.f.sqa.v()` 0x25c1884 (hàm xoá trạng thái phiên) gọi `com.g.u.sqa.reset()`
  0x3747ca8 tại `bl` 0x25c23f4; `reset` ghi `u = false, v = 0, w = false, x = 0` (4 lần `Set…Field` với `wzr`, 0x3747e28–0x3748128) rồi
  `sqk.b()` ẩn lớp phủ. Người gọi `v()`:
  - Menu → Đăng xuất: `com.d.sqk.g()` 0x25699dc hiện hộp "Bạn có muốn đăng xuất không?" (`com.g.e.sqan.a(Stage, String, Runnable)`
    0x256f5ac) với `new com.d.sqak(this)`; Đồng ý → `sqak.run()` 0x250e47c gọi `com.f.sqa.v()`.
  - `com.f.sqa.c(Z)` 0x25c075c: `true` gọi thẳng `v()` (0x25c0c40), `false` hiện cùng hộp đăng xuất với `com.f.sqb`, `sqb.run()` 0x258d32c
    → `com.f.sqa.u()` 0x25c1238 → `v()`.
  - Còn `com.f.sqa.G()` 0x25b448c, `d(II)` 0x25bcfd0, `com.f.sqar.run()` 0x25add20 (tạo trong `com.f.sqa.a(…)` 0x25cb8a0, 0x25f8d3c),
    `com.f.sqp.run()` 0x2596ef0: chưa lần ra là đường nào (mất kết nối, đổi server…).

  `u` bật lại khi nhận `s2c/39` (`sqa.a()` 0x3747a8c ghi `u = 1`). Vậy vào lại mà nhiệm vụ 1 còn bước 0 thì lời chào và ba màn giới thiệu
  hiện lại; đã qua bước 0 (đã mở Cẩm nang) thì không chào nữa, hướng dẫn chạy tiếp ở bước server gửi (bước 1–3: bàn tay chỉ khung nhân
  vật). Remake: mỗi lần vào game (`GameApp.EnterGame`) là một `CharacterRecord` mới nên `WorldHud.Show` gọi `ResetGuide()`; đổi bản đồ cùng
  nhân vật thì không đặt lại, như game gốc (`v()` chỉ chạy khi hết phiên). Test `Relogin_replays_welcome_and_intros_but_map_change_does_not`.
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

## Chọn bước (nhiệm vụ 3)

Giả lập mọi nhánh của `sqe.a(sqf)` cho nhiệm vụ 3 (`quest3.md`). Các trường thêm của `sqf`:

- `l` điểm tiềm năng còn (`sqcd.Q`); `m` chỉ số chính của hệ, `sqax.a(sqcd.h)` = `c[h/2]`, c = {0, 2, 1, 0} (Hỏa → Cường Lực, Lôi → Nội Lực,
  Băng → Thân Pháp; như `AttributeRules.Main`).
- `n` hộp "Cộng điểm tiềm năng" (`com.g.e.sqa`) đang mở, `o` chỉ số của hộp (−1 không có).
- `p = (sqoo.a(cây, đã học, 0, cấp, điểm kỹ năng) == 0)` (0x374f734): kỹ năng đầu của cây học hay nâng được ngay (như `SkillRules.Check`
  với ô 0). `q = sqip.h()`: ô đang chọn của cây, −1 khi chưa chọn.

Nhiệm vụ 3 **không bao giờ ra COMPLETE** nên không gửi gì và không dùng bit `v`. Hướng dẫn tắt khi `l` về 0 (bước 2) hay `p` sai (bước 3),
tức là khi server ghi nhận cộng điểm / nâng kỹ năng và chuyển bước.

| Bước | Điều kiện | Bước hướng dẫn | Chữ | Đích |
|---|---|---|---|---|
| 2 | `l == 0` hay `m == −1` | NONE | | |
| 2 | hộp mở, `o == m` | POTENTIAL_ADD_ONE | "Bấm "Cộng +1" để cộng 1 điểm\nvào " + tên (`o[m]`) | nút id 1 "Cộng +1" của hộp (`com.g.h.sqn.a(1, Rect)`) |
| 2 | hộp mở, `o != m` | POTENTIAL_WRONG_STAT | "Đóng bảng này để cộng vào\n" + tên + ", chỉ số chính của hệ" (`p[m]`) | nút đóng `esqa.d()` (btn-close) |
| 2 | Bản thân đóng | HUD_GAUGE | như nhiệm vụ 1 | khung nhân vật |
| 2 | thẻ Chỉ số | POTENTIAL_PLUS | "Bấm "+" để cộng điểm vào\n" + tên + ", chỉ số chính của hệ" (`n[m]`) | nút "+" của chỉ số `m` (`sqax.a(m, Rect)`, 24 × 24) |
| 2 | thẻ khác | POTENTIAL_TAB | "Chọn "Chỉ số" để cộng\nđiểm tiềm năng" | thẻ Chỉ số |
| 3 | `!p` | NONE | | |
| 3 | hộp còn mở | POTENTIAL_CLOSE | "Đóng bảng cộng điểm để tiếp tục" | nút đóng của hộp |
| 3 | Bản thân đóng | HUD_GAUGE | như nhiệm vụ 1 | khung nhân vật |
| 3 | thẻ khác thẻ Kỹ năng | SKILL_TAB | "Chọn "Kỹ năng" để dùng\nđiểm kỹ năng" | thẻ Kỹ năng |
| 3 | thẻ Kỹ năng, `q != 0` | SKILL_FIRST | "Chọn kỹ năng đầu tiên" | ô kỹ năng 0 (`sqff.a(0, Rect)`) |
| 3 | thẻ Kỹ năng, `q == 0` | SKILL_UPGRADE | "Bấm "Nâng cấp" để cộng\n1 điểm kỹ năng" | nút Nâng cấp (`sqcb.g()`, `com.g.v.sqfj`); `a15` side 1: hộp trên nút trước |

Bước khác của nhiệm vụ 3: NONE. Tên chỉ số theo `sqax.a[]`: Cường Lực, Nội Lực, Thân Pháp, Thể Lực.

**Remake:** hộp cộng điểm là ô `AddPoint` trong cửa sổ Bản thân ([AddPointWindow.cs](../../games/Assets/Games/Runtime/UI/Screens/World/Hud/Windows/AddPointWindow.cs)),
mở bằng nút "+" của một chỉ số, có nút "Cộng +1", "Cộng nhiều" và nút đóng `Close` như hộp gốc. `n` = ô `AddPoint` đang có, `o` = chỉ số
của ô. Server ghi bước "stat" khi nhận AddPoints, bước "skill" khi nhận LearnSkill.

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
| nút "+" của chỉ số | `sqax.a(m, Rect)` (24 × 24) | ảnh `<tên chỉ số> Plus` của thẻ Chỉ số |
| "Cộng +1", nút đóng của hộp cộng điểm | `com.g.h.sqn.a(1, Rect)`, `esqa.d()` | nút `Cộng +1` và `Close` trong `AddPoint/Frame` |
| ô kỹ năng đầu, Nâng cấp | `sqff.a(0, Rect)`, `sqcb.g()` | ảnh `Icon <mã kỹ năng 0>` của cây, nút `Nâng cấp` |

## Lớp phủ `sqk` (vẽ 0x37a4524)

- **Chỗ sáng.** Đích nới 6 mỗi phía, kẹp trong màn. Nền tối (0, 0, 0, 0,65) phủ bốn hình chữ nhật quanh nó.
- **Khung.** Màu #FFD91A, dày 2, nằm ngoài chỗ sáng. Không nhấp nháy.
- **Hộp chữ.**
  - Rộng `min(300, 0,7·W)`. Cao `20 + 20n` (chế độ 0) hoặc `72 + 20n` (chế độ 1), n = số dòng chữ chelthm16 ngắt ở `rộng − 20`.
  - Nền NinePatch `ui/dim_overlay`.
  - Chữ trắng, căn giữa, lề 10.
- **Chỗ đặt hộp** (`sqh.a` 0x378ff7c):
  - x lấy giữa đích, kẹp lề 10.
  - Side 0 (mọi bước trừ Nâng cấp): trước hết thử đặt dưới đích, cách 20; không vừa thì đặt trên. Side 1 (Nâng cấp): thử trên trước, rồi
    dưới. Sau đó kẹp trong màn, lề 10.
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
| test | `Tests/EditMode/NewbieGuideTests.cs`; mock `newbie-*` (nhiệm vụ 1), `newbie3-*` (nhiệm vụ 3) trong `Editor/UiMock.Newbie.cs` |

## Còn mở

1. **Nhiệm vụ 3**, những gì giả lập chưa bắt được (lần chạy cuối bị dừng):
   - side của POTENTIAL_TAB/PLUS/ADD_ONE/WRONG_STAT/CLOSE và SKILL_TAB (remake dùng 0, như `a14`);
   - chữ nào đi với bước nào lấy theo thứ tự đọc trong trace và nội dung chữ: chỉ thấy `n[m]`, `p[m]` được đọc theo tên; `o[m]` (0x375c668)
     chưa giải được; lời gọi hiện "Đóng bảng cộng điểm để tiếp tục" chưa bắt được (chỉ thấy nạp chuỗi ở 0x37553ec);
   - điều kiện "không vừa" của side 1 (remake: đỉnh hộp nhỏ hơn lề 10 thì xuống dưới);
   - vị trí thật của các đích trên điện thoại (giả lập dùng rect giả).
2. Hệ tọa độ trong `sqd.a` khi vẽ chữ (`sqfs.f − y − 4`). Remake đặt dòng đầu cách đỉnh hộp 10.
3. Hai hình `D` và `G` mà `sqfu.a(Rect)` gộp vào. Remake gộp bốn nút tròn và hàng nhanh. Trên t03, khung kéo sang trái tới nút Thư.
4. Hình chữ nhật thật của `sqis.a(Rect)` (khung nhân vật). Remake dùng gốc `Info`.
5. Ai cuộn bảng Menu tới ô Cẩm nang (t05). Remake cuộn hết xuống khi ô bị khung cuộn che.
6. Ngưỡng lật bàn tay. Remake lật khi bàn tay lọt ra ngoài mép phải.
7. Phím: game gốc cho mọi phím (trừ Shift, CapsLock, F1–F12) bấm Tiếp tục, hoặc chạm giả vào đích ở chế độ 0. Remake chưa làm.
8. ~~Ai gọi `com.f.sqa.v()`~~: đã REA 03/12 (mục "Đăng xuất thì đặt lại" ở trên): hộp đăng xuất gọi `v()` → `sqa.reset()`. Còn mở: bốn
   người gọi khác của `v()` (`G`, `d(II)`, `sqar.run`, `sqp.run`) là đường nào; server gốc có giữ bước của nhiệm vụ 1 qua lần đăng nhập sau
   không (chưa bắt gói nhiệm vụ 1). Remake cũng chưa có phím Back/Esc mở hộp đăng xuất như `com.f.sqa.c(false)` (chưa lần ra ai gọi
   `c(Z)`).
