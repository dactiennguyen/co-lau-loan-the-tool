# Checklist lối chơi 3: màn trận, nút, bàn cờ, hiệu ứng viên, hộp thoại trận (bước 1–2, chỉ đọc)

Ngày 30/11. So bản Unity `games/` (cây làm việc hiện tại) với binary game 1.1.2
(`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx `captures/apk-1.1.2-vc9/jadx`). Bước này chỉ đọc và ghi lại, **không sửa mã**.
Phần động tác hai bên, số sát thương, tia trúng đòn, kỹ năng và hiệu ứng trạng thái thuộc `04-fighters-skills.md`; phần đổi màn và HUD
thuộc `02-transition-hud.md`.

## Cách làm

- **Giả lập** (`giả lập`): chạy chính hàm arm64 trong bộ giả lập unicorn `.claude/skills/mock-ui/scripts/jni/emu/`, đối tượng giả, hằng
  tĩnh `sqfr.e/f` (cỡ stage) và `sqo.g = false` (chơi ngang). Thêm một lớp nhỏ `E.py` giả `Math.round/floor/ceil/min/max/cos`
  (bản `common.py` không giả `Math.round`, trả 0). Kịch bản trong scratchpad `checklist/board/emu/` (`uv.py`, `clock.py`, `panel.py`,
  `sqad.py`, `misc.py`, `misc2.py`, `p.py`, `p2.py`, `frame.py`, `cl.py`, `d31.py`), không đưa lên git.
- **r2** (`r2`): đọc lệnh tại đúng địa chỉ (`r2 pd`), hoặc hằng MOVZ/MOVK của một hàm (`native.py consts`).
- **trace** (`trace`): `jni/trace.sh` liệt kê lệnh gọi JNI của một hàm (thứ tự vẽ, chuỗi `cs[n]`), `strref.py` cho bảng chuỗi lớp.
  Đã trace lại toàn bộ hàm của `com.mh.sqmx` (93) và `com.mh.sqnc` (66) trong phiên này.
- **jadx** (`jadx`): hằng `static final`, trường khởi tạo Java.
- **Ảnh** (`ảnh`): mock `CLLT_MOCK_PROJECT=scratchpad/unity-battle-b/games mock.sh` ở 2307×1080, 722×367, 1400×700, 1920×1080, thanh
  "Bảng ghép" 50/100/150 %, so với ảnh thật duy nhất `captures/battle-video-2026-11-30/s0.png` (Bảng ghép 50 %) bằng `compare.py`
  (`checklist/board/cmp50.png`: bàn, khung, khung bên, đồng hồ, nút, nền chồng khít, không bóng đôi).
- Dòng có dấu **†**: lần này chỉ đọc lại lệnh/hằng ở địa chỉ (r2) hoặc bảng chuỗi, giá trị chi tiết vẫn là kết quả giả lập/đọc ngày 30/11
  trong `docs/app/battle-screen.md`, `battle-ui.md`, `battle-skills.md`. Dòng không dấu: đã chạy lại trong phiên này.
- Đơn vị: stage game cao 500, rộng `W = 500·rộng/cao` (1068 ở 2307×1080, 1000 ở 1400×700, 889 ở 1920×1080, 983,65 ở 722×367). Toạ độ
  J2ME y xuống, trừ khi ghi khác. Tick = 40 ms. Đường dẫn remake tính từ `games/Assets/Games/`.
- Bản Dev có `OfflineBattleSpec.TestBuff` bật (`Dev/OfflineBattleSpec.cs:16-20`): người chơi đủ 25 kỹ năng, nội lực đầy, ×10 nội lực,
  ×5 nộ. Ảnh mock vì thế có thanh nội lực đầy và hộp Kỹ năng đủ 5 hàng; không ảnh hưởng bố cục hay nhịp.
- Không dùng điện thoại, không Frida, không có tên người chơi thật.

Ký hiệu cột **Khớp?**: ✅ khớp · ❌ lệch (ghi người chơi thấy gì) · ❓ chưa chứng minh được (xem "Còn mở").

## 1. Bố cục màn trận

Bảng giả lập cỡ ô `u`, gốc bàn `v()` và mức tối đa thanh (sqmx `u14` 0x13e5a08, `v16` 0x13e6500, `f13` 0x13e5550; kịch bản `uv.py`),
so với `BattleGeometry` của remake:

| Stage | 50 % | 100 % | 150 % | Tối đa |
|---|---|---|---|---|
| 983 × 500 | u 24, (395, 189) | u 48, (299, 93) | u 58, (259, 18) | 120 % |
| 984 × 500 | u 24, (396, 189) | u 48, (300, 93) | u 58, (260, 18) | 120 % |
| 1000 × 500 | u 24, (404, 189) | u 48, (308, 93) | u 58, (268, 18) | 120 % |
| 889 × 500 | u 24, (348, 189) | u 48, (252, 93) | u 53, (232, 38) | 110 % |
| 1068 × 500 | u 24, (438, 189) | u 48, (342, 93) | u 58, (302, 18) | 120 % |

Cả 15 ca: binary = remake.

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1 | Cỡ ô `u` | `Core/Battle/Presentation/BattleGeometry.cs:13-24` `max(1, min(e, round(d·s/100)))`, `d = min(56, (H−109)/8)` | như remake; 15 ca bảng trên | `sqmx.u14` 0x13e5a08 → `sqmx.d11` 0x13e3c3c, `o.sqb.f14` 0x1c9ea28, `o.sqo.c7` 0x1cdaffc | giả lập | ✅ |
| 2 | Cỡ ô tối đa `e`, lề an toàn `P` | `BattleGeometry.cs:15-17` `min(⌊(H−31,24)/8⌋, ⌊(W−2P−458)/8⌋)` | W 1068: P 0/40/80/120 → 58/58/56/46; W 889 → 53/43/33/23 | `o.sqo.b4` 0x1cd9ee0 (gọi từ `sqmx.e12` 0x13e457c, `P = squ.b()`) | giả lập | ✅ |
| 3 | Gốc bàn `v()` (cả nhánh vừa / không vừa) | `BattleGeometry.cs:34-43` | 15 ca bảng trên; điều kiện vừa `u ≤ (H−109)/8` (`o.sqo.d9`: u 48 H 493 → 1, H 492 → 0) | `sqmx.v16` 0x13e6500, `o.sqo.d9` 0x1cdb92c, `o.sqo.e10` 0x1cdba9c | giả lập | ✅ |
| 4 | Mức tối đa "Bảng ghép" | `BattleGeometry.cs:26-32`, dùng ở `Runtime/UI/Screens/Battle/BattleSettingsPanel.cs:49` | 120 % (W ≥ 983), 110 % (W 889); mock 1920×1080 hiện "tối đa 110 %" | `sqmx.f13` 0x13e5550, `o.sqo.b6` 0x1cdabb0 | giả lập + ảnh | ✅ |
| 5 | Bề rộng stage ở 722×367 | `Editor/UiMock.Battle.cs:57` `RoundToInt(500·722/367)` = 984 | W = 983,65; game làm tròn thế nào chưa đọc (ra 983 thì bàn lệch 1 đơn vị: x 395 so với 396) | nơi ghi `sqfr.e` (chưa tìm) | giả lập (một nửa) | ❓ → ❌ (sửa sau bước 3): game chia nguyên W = ⌊500·722/367⌋ = 983 (`sqo.a6`, `mul`/`sdiv` 0x25b9120–0x25b9124); `ExtendViewport.update` (jadx) giữ 983 vì round(983 × 0,734) = 722 = bề rộng màn; remake `RoundToInt` → 984 |
| 6 | Nền | `Runtime/UI/Screens/Battle/BattleStage.cs:76-78` + `BattleGeometry.cs:90-94` phủ kín `s = max(W/tw, H/th)`, căn giữa, ảnh `bkplay` | phủ kín, căn giữa; `bkplay` khi `sqmb.s == 0` | `sqlm.a2` 0x1208b88 → `sql.a39` 0x2584a14 † | ảnh | ✅ |
| 7 | Nền `bkplay_arena` | luôn `bkplay` (`Runtime/UI/Specs/BattleViewSpec.cs:10`) | `bkplay_arena` khi `sqmb.s ≠ 0` (byte `com.f.sqa.j`) | `sqlm.a3` 0x120d05c, 0x1209b94 † | r2 | ❓ → ✅ (REA tĩnh 03/12): nền arena theo `sqmb.s`, không theo `com.f.sqa.j` (chỉ `com.f.sqa.o` 0x24b0d74 ghi, màn ngang 0). `sqpv.k` 0x18af1b8 đọc byte `s` sau byte lượt và `q`: khác 0 thì dùng, 0 thì `s = (bản đồ == 28)` (0x18b19e4, ghi 0x18b1cb8); `sqlm.a3` 0x120d05c chọn ảnh. 9 gói `s2c/22` đã bắt: `s = 0`. Remake không có trận ở bản đồ 28, luôn `bkplay`: khớp ([battle-screen](../battle-screen.md#nền)) |
| 8 | Nền nhuộm theo giờ | không nhuộm | `sqlm.a5` → `sqst` → `sqks.a` → `sql.b` | `sqlm.a5` 0x1210ef8 † | r2 | ❓ → ❌ → ✅ (sửa 03/12): `sqfe.k = false` (clinit 0xc4e1cc) → `sqlm.a2` nhánh `b = 0` luôn nhuộm qua `sqlm.a5` 0x1210ef8 = `sql.b(sqks.a(sqst.a()))` (màu theo giờ như bản đồ), `a6` trả trắng (giả lập `captures/evidence-static-rea/sr-board/s/lm_a2.py`). Remake trước không nhuộm; nay `BattleStage.TintBackground` + `DayNight.BackdropTint` ([battle-screen](../battle-screen.md#nền-nhuộm)) |
| 9 | Ô cờ (checker) | `BattleGeometry.cs:57-58`, `Core/Battle/Presentation/BattleLayoutSpec.cs:22` đen α 128/255 (r+c chẵn), 179/255 (lẻ) | 64 lệnh `sql.a(0, α)` + `f(x, y, u, u)`; `sqmx.A` = {0,50196; 0,70196} (= 128/255, 179/255); màu 0 (đen) | `sqmx.d31` 0x13f1ff4, clinit 0x149d698 | giả lập | ✅ |
| 10 | Khung bàn: lố ra `d` | `BattleGeometry.cs:50-55` `round(11,62·kẹp(u/d100, 0,75; 1,5))` | `round(o.sqo.c8(u, sqmx.d()))`; c8: u 24 → 8,715 (→ 9), 48 → 11,62 (→ 12), 58 → 14,04, 72 → 17,43 | `sqmx.e32` 0x13f35a8, `o.sqo.c8` 0x1cdb4ec | giả lập | ✅ |
| 11 | Khung bàn: 9 mảnh lề 21 | `BattleLayoutSpec.cs:21` `Slice = 21` | `sql(sqc, 21, 21, 21, 21)` † | `sqmx.e32` 0x13f35a8 † | r2 | ✅ |
| 12 | Khung đỏ ở lượt quái | `Runtime/UI/Screens/Battle/BoardView.cs:266-267` đỏ khi con trỏ thuộc bên 1, về xanh khi mình chạm chọn | e32 đọc `sqex.a()` (màu con trỏ) để chọn `mb_board_frame` / `_red`; `sqmx.a43` đặt lại 0 khi chọn | `sqmx.e32` 0x13f35a8 (lệnh gọi `sqex.a()I`), `sqex` 0xbfe64c † | giả lập | ✅ |
| 13 | Ánh chớp khung `mb_board_frame_flash` / `_red_flash` | không có | e32 vẽ với α = `sqmx.y.c()` | `sqmx.e32` 0x13f35a8, `com.mh.o.sqc` | trace | ❌ (sửa sau bước 3) |
| 14 | Thứ tự vẽ | `BattleStage.cs:43-59`: nền → ô cờ → khung → bàn (viên, con trỏ, gợi ý) → khung bên → nhân vật → biển `Notice` → biển lượt → hiệu ứng **(gồm số sát thương)** → kỹ năng → đồng hồ → banner hết trận | nền → ô cờ → khung → viên → con trỏ `B` → vòng chấm `f` → gợi ý `J` → `sqll` → biển `O` → biển `P` → các danh sách hiệu ứng `F/I/G/H`, `U`, `V` → đồng hồ `e` → **bong bóng chat `S` → số nổi `R`** → banner `L` | `sqmx.a40` 0x140d550 (0x1426e1c `e`, 0x1427338 `S`, 0x14277a4 `R`, 0x14286dc `L`) | trace | ❌ số sát thương vẽ dưới đĩa đồng hồ (game vẽ trên); chỉ thấy khi số bay chồng lên đĩa |
| 15 | Khung bên: vị trí | `BattleGeometry.cs:60-63` `(bx − 221, bx + 8u + 14)`, đỉnh `max(by − 16, 48)` | 1068/u24: L {217, 644}, M 173; u48: {121, 740}, 77; u58: {81, 780}, 48; 889/u53: {11, 670}, 48; 983/u48: {78, 697}, 77 — bằng remake | `sqll.c14` 0x11cd274 | giả lập | ✅ |
| 16 | Khung bên: ô đích của hạt (thanh máu, nội lực, nộ) | `Runtime/UI/Screens/Battle/SidePanelView.cs:72-74` máu `(x+15, y+32, 177, 12)`, nội lực `(x+14, y+51, 179, 10)`, nộ `(x+14, y+67, 179, 10)` | 1068/u48: `q[0..5]` = (136,109), (135,128), (135,144), (755,109), (754,128), (754,144); bằng remake (khung phải lật, đối xứng nên cùng x) | `sqll.c14` 0x11cd274 → `sqll.a([IIZIIII)V` 0x11d37ac | giả lập | ✅ |
| 17 | Khung bên: nền `bhud_panel_tall` 207×60 ở `y+24`, máng máu 183×18 ở `(12, 29)`, máng nội lực/nộ ở `(12, 49)`/`(12, 65)` | `SidePanelView.cs:31-35`, `BattleLayoutSpec.cs:26-41` | như remake † | `o.sqa.a1` 0x1c8c2b8 †, `sqll.a28` 0x11df098 † | ảnh (`cmp50.png` khít) | ✅ |
| 18 | Khung bên: lề 9 mảnh của `bhud_panel_tall` | `BattleViewSpec.cs:73` `Open.PanelSlice = 20` | chưa đọc 4 số lề | clinit `o.sqa` 0x1c9916c | r2 | ❌ (sửa sau bước 3) |
| 19 | Thanh máu: rộng `max(12, ⌊177·hp/max⌋)`, 0 khi hp ≤ 0 | `SidePanelView.cs:104-105` | như remake † | `o.sqh.a1` 0x1cbdaf0 † | r2 | ✅ → ❌ (sửa sau bước 3): nhỏ: `o.sqh.a(hp, max, 177, 12)` 0x1cbdaf0 kẹp hp ≤ max, rộng ≤ 177, 0 khi max ≤ 0 (giả lập 150/100 → 177); remake không kẹp |
| 20 | Thanh máu: ảnh `hud_bar_fill_hp` kéo giãn hay 9 mảnh, lớp `bhud_hp_fill_bonus1..4` | kéo giãn thẳng, không lớp thưởng | chưa đọc | `o.sqa.a3` 0x1c93e48 | r2 | ❓ → ✅ (REA tĩnh 03/12): ruột 9 mảnh và lớp thưởng đã đọc ở vùng A ([battle-screen](../battle-screen.md#thanh-máu-và-lớp-thưởng)); số lớp `P = sqce.d` = byte `Y` của khối người đánh (`sqpv.e` 0x1862c14 → `sqce.d` 0x8d0e08), 0 ở cả 9 gói đã bắt; remake `P = 0`: khớp |
| 21 | Thanh nội lực/nộ: cắt theo bề rộng (không giãn) | `SidePanelView.cs:53-61` `Image.Filled` ngang | cắt theo px † | `o.sqa.a1` 0x1c8c2b8 † | r2 | ✅ |
| 22 | Tên (`chelthmbd14` trắng viền đen, ô 135, trái `x+68` / phải `x+4` căn phải), số cấp (`azukibd16`), huy hiệu `hud_level_badge` tâm `(x+32 \| x+175, y+13)` | `SidePanelView.cs:36-44`, `BattleLayoutSpec.cs:37-39` | như remake † | `o.sqa.a6` 0x1c95f9c † | trace + ảnh | ✅ |
| 23 | Khung phải lật quanh `x + 103,5` (nền và 3 thanh; chữ không lật) | `SidePanelView.cs:25-30` | như remake † | `o.sqa.a1` 0x1c8c2b8 † | r2 + ảnh | ✅ |
| 24 | Đồng hồ: tâm, cả nhánh bên trái bàn | `BattleGeometry.cs:65-70` vừa: `(bx + 4u, round(by − 41,5))`; không vừa: `(bx − 53, max(by−16, 48) + 131)` | 12 ca giả lập bằng remake, ví dụ 1068/u48 (534, 52), 1068/u58 (249, 179), 889/u53 (179, 179); điều kiện đọc `sqmx.m` = u (ghi ở `sqmx.w17` 0x13e7e4c) | `sqmx.z36` 0x13fc288 → `sqcz.a_(II)`, `o.sqb.h20`, `o.sqo.c12/d13` | giả lập | ✅ |
| 25 | Đồng hồ: đĩa `mb_clock_plate` 78×79 lệch (−39, −39,5) | `Runtime/UI/Screens/Battle/ClockView.cs:18-19` | như remake † | `sqcz.a10` 0xa06a4c † | r2 | ✅ |
| 26 | Đồng hồ: số giây, đỏ khi < 6, nhịp phóng | `Core/Battle/Presentation/BattleFx.cs:116-127` `round(ms/1000)`, đỏ `< 6`, `1 + 0,08·(1 − u)`, `u = (1000 − r)/250` | `o.sqf.a5(s)`: 7, 6 → 0; 5, 0 → 1. `o.sqf.a6(s, r)`: (7, 1000) → 1; (5, 1000) → 1,08; (5, 875) → 1,04; (5, 750) → 1 | `o.sqf.a5` 0x1cba590, `o.sqf.a6` 0x1cba6e4 | giả lập | ✅ → ❌ (sửa sau bước 3): số giây làm tròn **lên**: `sqcz.a_` 0xa0d13c–0xa0d28c lấy thương ms/1000 rồi + 1 khi dư ≠ 0; remake làm tròn gần nhất (5,4 s: game 6 trắng, remake 5 đỏ) |
| 27 | Đồng hồ không có số khi dừng | `ClockView.cs:42-47` ẩn số | `s0.png` (trận đang dừng): đĩa trống | — | ảnh | ✅ |
| 28 | Cột nút trái: 3 ô, đáy (y lên) {248, 172, 96}, ô 52, x `round(8 + P)` | `BattleLayoutSpec.cs:62-68`, `BattleGeometry.cs:72-76` | clinit `sqdk` nạp đúng {96, 172, 248}; x † | `sqdk` clinit 0x3819c20, `sqdk.a` 0x3819220 † | r2 + ảnh | ✅ |
| 29 | Chữ dưới nút "Kỹ năng", "Túi đồ", "Đầu hàng" (`azukibd16` trắng), mép trên chữ ở đáy nút + 2 | `Runtime/UI/Screens/Battle/ButtonBar.cs:33-34`, `:51` | chuỗi có trong bảng `sqdk` (cs 0, 8, 9); font † | `strref com_g_t_sqdk_1705`, `sqad.a6` 0x368b794 † | trace + ảnh | ✅ |
| 30 | Nút tắt: ảnh `*_disabled`, chữ (0,62; 0,62; 0,62) | `ButtonBar.cs:73-79` | như remake † | `sqad` clinit 0x36931b4 †, `sqad.h` | r2 | ✅ |
| 31 | Khi nào nút nào sáng (`sqad.q` 0…4) | `BattleController.cs:133` sáng hết ở lượt mình, tắt Kỹ năng/Túi đồ ở lượt quái | `sqdk.b(mã, q)`: q 2 sáng hết, q 1/3 chỉ 3002 sáng; ai đặt `q` chưa đọc. `s0.png` thấy Kỹ năng, Túi đồ xám | `sqad.a16` 0x3692f1c, `sqdk.b` 0x38166d8 † | r2 + ảnh | ❓ → ✅ (REA 02/12, kiểm lại 03/12): `sqad.a2` 0x3682a64 đặt `q = sqdk.a(z1, z2, sqmb.g)`, z2 = `j == 0 && f == 8 && !A` → Kỹ năng/Túi đồ chỉ sáng ở trạng thái nhập của lượt mình ([battle-screen](../battle-screen.md#nút-trong-trận-comgtsqad)); remake `BattleController.ButtonMode` theo `Flow.AcceptsInput`: khớp |
| 32 | Nhãn "Đầu hàng" / "Thoát" | luôn "Đầu hàng" (`BattleStage.cs:61` `SetLeave(false)`) | "Thoát" khi `q == 3`; ai đặt chưa đọc | `sqad.a16` 0x3692f1c | trace | ❌ (sửa sau bước 3) |
| 33 | Ô "Tự chơi" thay ô Kỹ năng khi tự đánh trên bản đồ bật, luôn sáng | `ButtonBar.cs:29-33`, `:70` | `battle_manual` + "Tự chơi" khi `com.mh.a.sqa.c()` † | `sqad.a10` 0x368f1c0 †, `com.mh.a.sqa.c` 0x19ad780 † | r2 | ✅ → ❌ (sửa sau bước 3): `sqad.draw` gọi `a10` mỗi khung (0x368b604) và `a10` gọi lại `sqa.c()` (0x368f8e4): ô trở lại "Kỹ năng" khi `sqa.c()` sai (sau khi bấm, xem #98); remake chốt `_auto` lúc dựng (`ButtonBar.cs:23`) |
| 34 | Nút Chat / Cài đặt: `(W − 149, 0, 44, 44)` / `(W − 101, 0, 44, 44)` | `BattleGeometry.cs:78-80`, `ButtonBar.cs:53-54` | `sqad.layout` ghi `j = (919, 456, 44, 44)` ở W 1068, `(740, 456, …)` ở W 889 (y lên, đỉnh 0); `l = j.x + 48` | `sqad.layout3` 0x3683964 | giả lập | ✅ |
| 35 | Nút `i-rank` ở `j.x − 48` | không có | vẽ khi `sqmb.b()`; ai bật `sqmb.b` chưa đọc | `sqad.draw` 0x3687a40 †, `sqad.layout3` | giả lập (vị trí) | ❓ → ❌ (REA tĩnh 03/12): `sqmb.q` = byte `q` sau byte lượt của `s2c/22` (`a(B)B` 0x18b14d8); 6 gói Bạch Hổ có `q = 1`, 3 gói quái thường `q = 0`. Remake không có nút `i-rank` ở trận Bạch Hổ; chưa sửa vì chưa gỡ chạm nút mở gì (ô `i-rank` trong `sqae.touchDown` 0x367ca0c) |
| 36 | Biển lượt: tâm giữa bàn, tỉ lệ `kẹp(u/52; 0,6; 1,3)` × "Chữ thông báo" | `BattleStage.cs:90-94`, `BattleGeometry.cs:82-86` | `o.sqd.a22(u)`: 24 → 0,6; 36 → 0,692; 48 → 0,923; 58 → 1,115; 72 → 1,3. `o.sqo.a1(p)`: 25 → 0,25; 50 → 0,5; 100, 150 → 1 | `o.sqd.a22` 0x1ca9c08, `o.sqo.a1` 0x1cd8c28, `o.sqe.a1` 0x1cac800 † | giả lập | ✅ |
| 37 | Dải đen sau biển: α 0,45, cao 1,6 × cao ảnh, mép mờ `max(2, round(0,09·cạnh bàn))` | `Runtime/UI/Screens/Battle/TurnBannerView.cs:133-137` | như remake † | `o.sqe.a6` 0x1cb5fac † | r2 | ✅ |
| 38 | Mép dải đen mờ theo bậc 2 đơn vị | `TurnBannerView.cs:44-52` dốc liền 32 điểm, lọc tuyến tính | vòng cột bước 2 (`add w25, w25, 2`) | 0x1cb6fe0 | r2 | ❌ mép dải mờ mượt, game có bậc 2 đơn vị (rất khó thấy) |
| 39 | Nhịp biển: phóng, độ đục, dời | `BattleFx.cs:63-100` | `d(ms)`: 0 → 1,4; 40 → 1,176; 120 → 0,99; 240 → 1. `g(t)`: 0 → 1,3; 3 → 1,075; 6 → 1. `e(ms)`: 120 → 0,5; 960 → 1; 1080 → 0,5. `f(ms)`: 1080 → 6; 1200 → 12. `h(t)`: 0 → 0,7; 15 → 1. `a(t, 20)`: 1 → 0,333; 17 → 0,5 — đều khớp công thức remake | `o.sqd` `d15` 0x1ca84d8, `g18` 0x1ca8f08, `e16` 0x1ca87e0, `f17` 0x1ca8c4c, `j19` 0x1ca91d8, `h21` 0x1ca998c, `a20` 0x1ca9420 | giả lập | ✅ |
| 40 | Chiều dời 12 đơn vị lúc biển mờ (lên hay xuống) | `TurnBannerView.cs:131` `cy − shift·Open.BannerRise` (lên) | dấu khi cộng vào y chưa đọc | `o.sqe.a1` 0x1cac800 | r2 | ❌ (sửa sau bước 3) |
| 41 | Biển lượt hiện mỗi lần vào trạng thái 7, 30 tick; âm `board_turn` chỉ khi đổi bên | `Core/Battle/Rules/BattleFlow.cs:419-425`, `Core/Battle/Presentation/BattleFxSpec.cs:20` | `P.a(bên 0 ? 1 : 2, 30)` | `sqmx.f33` 0x13f7b64 (`mov w4, 0x1e`) | r2 | ✅ → ❌ (sửa sau bước 3): giả lập `f33`: luôn gọi `y.b(bên)`, nhưng `P.a(bên 0 ? 1 : 2, 30)` chỉ khi bên ≠ `Q` (bên trước, khởi −1) và `sqmb.g` ∉ {1, 9}, rồi `Q = bên`; thêm lượt cùng bên không có biển. Remake hiện biển mỗi lần vào trạng thái 7  (03/12: `board_turn` cũng bỏ khi `g == 9`, `f33` 0x13f7188 `cmp w8, 9; b.eq`; remake `BattlePacing.TurnSound`) |
| 42 | "Hết nước đi!" 20 tick | `BattleController.cs:197`, `BattleFxSpec.cs:20` | `O.a(4, 20)` | 0x149ac84 (`mov w4, 0x14`) | r2 | ✅ |
| 43 | "Đang đợi đối thủ!" (không tự tắt, nhấp nháy) | `BattleController.cs:217` `Waiting` rỗng: không bao giờ hiện | `O.a(5, −1)` trong `sqmx.q87`; ai gọi `q87` chưa đọc | 0x149b10c (`mov w4, -1`) | r2 | ❌ (sửa sau bước 3) |
| 44 | "Còn N lượt" (`txt_con_*` + số + `txt_luot_*`, 40 tick) | trước 03/12: `TurnBannerView` dựng được nhưng không chỗ nào gọi; chỉ có bản vàng | `sqnc.v68` (vào trạng thái 7) gọi `sqmx.c(II)` → `O.a(n, Z)` (cờ chọn vàng/đỏ) khi một điều kiện đếm lượt đúng | `sqnc.v68` 0x155db00, nhánh 0x155cec4; `sqmx.c85` 0x149a3b0 | trace + giả lập | ❓ → ❌ **đã sửa** 03/12: `G += sqsz.F` = `flags[1]` của `s2c/19`/`s2c/20` khi `sqmb.g ≠ 1` (`a4` 0x14b9d00, `cmp w8, 1` 0x14b98c8, `a4G.py`); `I = sqsy.b(sqsz.d)` = `(d | 2) == 2`, gói lượt `s2c/24` là loại 2 nên luôn bật (`e61` 0x154eadc, `pvop.py`, `e61.py`, `sqsy_b.py`); vẽ theo bảng phần `o.sqd.a(String)` (chữ số × 1,638, cách 8,6, dải 1,5 × cao 59,25; `oe_a5.py`, `oe_a1_count.py`), giả lập trong `captures/evidence-extra-turn/s/`. Remake: `BattleFlow.TurnsLeft`, `ShowCount`, `BattleBanners.CountParts`, `TurnBannerView` vàng/đỏ ([battle-screen](../battle-screen.md#còn-n-lượt)) |
| 45 | Banner hết trận: tâm `(W/2, H/2 − 15)`, khung `{0,0,0,2,1,2}` rồi giữ khung 2 trong 45 tick | `BattleGeometry.cs:108`, `BattleFxSpec.cs:73-79`, `Runtime/UI/Screens/Battle/EndBannerView.cs:45-56` | như remake † | `sqmx.i34` 0x13f824c †, `sqdt.a` 0xafa964 † | r2 | ✅ |
| 46 | Banner hết trận: cỡ vẽ (ảnh 1× hay 2×) | `BattleViewSpec.cs:75` `Open.EndDensity = 1` (mock: chữ "THẮNG" rộng ≈ 88 đơn vị) | chưa đọc | `sqfa.a(sql)` khi vẽ `sqdt` | r2 | ❓ → ✅ (REA 02/12): `sqfa.a(sqp, 3)` chia 3 khung ngang, vẽ cỡ gốc tỉ lệ 1: `text_win` 172×65, `text_lose` 146×56 ([battle-screen](../battle-screen.md#banner-thắngthua)); remake `EndDensity = 1`: khớp |
| 47 | Đổi cỡ màn giữa trận: dựng lại bàn, khung bên, chỗ đứng, đồng hồ, banner | `BattleScreen.cs:83-90`, `BattleStage.cs:65-100` | `sqmb.g()` chạy lại `sqmx.i()` † | `sqmb.g` 0x130bff0 † | r2 + ảnh (`battle-resize`) | ✅ |

## 2. Hoạt ảnh bàn cờ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 48 | Tráo: 14 đơn vị/tick mỗi trục, vẽ nội suy | `Core/Battle/Presentation/PieceMotion.cs:142-146`, `:181-185`, `Core/Battle/Rules/BattleBoardSpec.cs:15` | `sqck.b_` có hằng 14 (`sqfk.c(p, q, 14, 14)`) | `sqck.b_` 0x9831a8, `sqck.d15` 0x97c8dc † | r2 | ✅ |
| 49 | Chờ sau tráo `E = 4`, rồi rẽ: có đoạn → 3, không → 2 | `BattleFlow.cs:385-390`, `:182-198`, `Core/Battle/Rules/BattleFlowSpec.cs:10` | `mov w8, 4`; `mov w8, 3` / `mov w8, 2` | 0x14d6894, 0x14bf884, 0x14bf9d0 | r2 | ✅ |
| 50 | Tráo sai: trượt về, `E = 4`, âm `board_swap_fail` | `BattleFlow.cs:391-396`, `BattleFlowSpec.cs:11` | `mov w8, 4`; `cs[34] = 'board_swap_fail'` | 0x14d96c8, 0x14c7e44 | r2 + trace | ✅ |
| 51 | Âm `board_swap` mỗi lần tráo | `BattleFlow.cs:386` phát | chuỗi chỉ nằm trong bảng `sqfp`; không thấy `sqnc`/`sqmx` nạp | `strref str board_swap` (chỉ `sqfp` register 0xc881e0) | trace | ❓ → ✅ (REA 02/12): giả lập cả đường tráo không có lời phát âm nào, `board_swap` chỉ nằm trong bảng `sqfp` ([battle-screen](../battle-screen.md#tráo-không-có-âm)); remake đã bỏ âm tráo (không còn lời phát `board_swap`): khớp |
| 52 | Khung ăn `{1,1,2,3,4,4,5,6}`, 8 tick, rồi ẩn; `E = 8` | `BattleBoardSpec.cs:13`, `PieceMotion.cs:127-129`, `BattleFlowSpec.cs:12` | clinit `sqcm` nạp 2…8; `sqbl.a7` trả `sqcm.e + cu.j` | `sqcm` clinit 0x99b708, `sqbl.a7` 0x80fd98 † | r2 | ✅ |
| 53 | Cả đoạn ăn cùng lúc, chờ `cu.j = 0` (không so le) | `BoardView.cs:156` `Clear(0)` | quét bàn ghi `j = 0`; `sqbl.a7` đưa cùng `cu.j` cho mọi viên | 0x1500a08 (`str wzr`), 0x80fa54 | r2 | ✅ |
| 54 | Rơi: vận tốc +14 mỗi tick (bắt đầu 14), kéo dọc `1 + min(0,1; 0,0015·v)`, ngang `1 + 0,6·(1 − sy)` | `PieceMotion.cs:130-141`, `:172-179`, `:211-213` | `mov w9, 0xe`; `sqck.c14` có 14 | 0x9876cc, `sqck.c14` 0x97b424 † | r2 | ✅ → ❌ (sửa sau bước 3): rất nhỏ: game `Math.round(F)` (nửa lên, `sqck.c` 0x97c5e4); remake `Math.Round` (làm tròn chẵn) ở `PieceMotion.cs:176`, chỉ khác đúng tại x,5 |
| 55 | Nảy: 10 tick, biên độ `min(14, v/4)`, `M·e^(−3,5t)·sin(2,5πt)`, bẹp ở đáy ô | `PieceMotion.cs:119`, `:137`, `:187-195`, `:205-209` | `cmp w8, 0xa` | 0x9848e4, `sqck.b13` 0x97a578 † | r2 | ✅ → ❌ (sửa sau bước 3): nhỏ: biên độ là số thực `min(14, v·0,25)` (giả lập `sqcm.b` 0x99a344: 14 → 3,5; 42 → 10,5); remake chia nguyên `v / 4` (3, 10) ở `PieceMotion.cs:137` |
| 56 | Chờ rơi `sqcm.a(42·N) + 1` (N hàng) | `BattleFlow.cs:414-418`, `PieceMotion.cs:215-225` | `mov w8, 0x2a`; `sqcm.a` hằng 14 | 0x14fd294, `sqcm.a` 0x99a1d4 | r2 | ✅ |
| 57 | Lấp: viên mới xuất phát hàng 0, −1, −2… (từ 2 ô trên mép), chờ 0, không so le giữa cột | `BoardView.cs:172-179`, `BattleFlow.cs:356-367`, `BattleBoardSpec.cs:29` | chờ 0 cho viên mới và viên cũ | 0x14fc434, 0x14f9944 (`str wzr`) | r2 | ✅ |
| 58 | Định nghĩa N cho viên cũ (số hàng rơi lớn nhất) | `BattleFlow.cs:348-354` lấy max cả viên cũ và viên mới | `[sp, 0x20] + w8` chưa gỡ | 0x14f9b58 | r2 | ❓ → ✅ (sửa sau bước 3): hai `Math.max` (0x14f9c84 viên cũ, 0x14fc6f4 viên mới) cùng cập nhật một biến (`[x29−0x48]`, lưu tạm `[sp+0x14]`): N = max của cả hai, như remake |
| 59 | Xoá bàn kiểu hộp: −3 mỗi tick, ô (i, j) chờ `i + j`, `E = 22` | `BoardView.cs:132-135`, `PieceMotion.cs:147-149`, `BattleFlowSpec.cs:16` | `sqck.d8` hằng 42; `sqmx.n51` hằng 22, 42 | `sqck.d8` 0x975fcc, `sqmx.n51` 0x1434bd8 | r2 | ✅ |
| 60 | Bàn mới rơi vào: viên (r, c) từ hàng `r − 9`, chờ `(9 − r) + (c − 2)` (lưới viền 2), `E = 26`, âm `board_fill` | `BoardView.cs:116-124` (`r − 9`, chờ `(7 − r) + c` ở lưới 0…7), `BattleFlow.cs:380-384`, `BattleFlowSpec.cs:9` | `mov w8, 0x1a`; `add w9, w8, 1`; `cs[33] = 'board_fill'` | 0x14cd7e4, 0x1435cb8, 0x14ca8e4 | r2 + trace | ✅ |
| 61 | Mở trận có chạy cảnh "bàn mới rơi vào" (trạng thái 0) không | `BattleFlowSpec.cs:39` `Open.OpenWithFill = true` | chưa đọc chỗ `sqmb.a20` gọi bộ điều khiển | `sqmb.a20` 0x1311ae8 | r2 | ❓ → ✅ (sửa sau bước 3): hàm dựng `sqnc` gọi `d(0)` (jadx `sqnc.java:190`) |
| 62 | Tráo bàn khi hết nước: biển 20 tick → trạng thái 10 (xoá) → 0 (rơi vào) | `BattleFlow.cs:225-227`, `:440-443`, `BattleFlowSpec.cs:17` | trạng thái 20: `E = 20` rồi → 10 | 0x14c87b0 (`mov w8, 0x14`) | r2 | ✅ → ❓ (sửa sau bước 3): chuỗi 20 → 10 → 0 đúng (a4 đặt `d(20)` ở 0x14b7a98/0x14b83ac khi một cờ boolean bật), nhưng `sqnc.a44` (nạp dữ liệu trận) vào thẳng `d(10)` khi `h`, `d(0)` khi không (0x15269b0/0x1526b5c); bàn tráo của server đi đường nào chưa chứng minh. Thử 03/12: tìm nơi gọi `sqnc.a44` trong trace `sqnc`/`sqma`/`sqmb` và bảng lớp (`users.py`): không thấy. Remake (54f16ad8, `NoMoveNoticeTests` + test Rust `battle/tests.rs`): gói lượt Online mang bàn xếp lại đi đường của `a4` (trạng thái 20 hiện `txt_no_move` 20 tick, rồi 10 → 0, bàn client = bàn server). Còn ❓ phía game: bàn xếp lại của server vào qua cờ của `a4` (`d(20)`) hay qua `a44` (`d(10)`/`d(0)`, không biển) |
| 63 | Combo "xN": chữ hàng kem `mb_numbers`, sống 12 tick | `Runtime/UI/Screens/Battle/EffectsLayer.cs:89-97`, `BattleFxSpec.cs:54` | `sqmx.c64` có hằng 6, 7, 21, 42 † | `sqmx.c64` 0x1451078 | r2 | ✅ |
| 64 | Combo: N đếm gì, bắt đầu từ đâu | `BattleController.cs:123-124` hiện từ đợt thứ 2, N = số đợt | thấy `N = 3` khi một biến ≤ 2 | `sqnc.a10` 0x14e24c8 → 0x14e3050 | r2 | ❓. Thử 03/12: lần theo `sqnc.a10` 0x14e2e54, chưa nối được N với đối số của `c64` (TR3) |
| 65 | Combo: vị trí chữ | `EffectsLayer.cs:94-95` trung bình tâm các ô vừa ăn | `x = (cột + dài/2)·42 − 84 − (6 \| 21) + bàn.x`, `y` tương tự với 7 \| 21 †; hai nhánh 6/21 chọn theo gì chưa gỡ | `sqmx.c64` 0x1451078 | r2 | ❓. Thử 03/12: cùng chỗ với #64, chưa nối (TR3) |
| 66 | Combo: 20 sao `9204` toả tròn 18° | `EffectsLayer.cs:98-101`, `:199-205` bán kính `35·tuổi/12` | `sqel`: 20 `sqfa`, bước 18°, `c = 100`, `e = 35` †; nghĩa `c`, `e` chưa đọc | `sqel.a_` 0xbc1d88 | jadx | ❓ → ❌ (sửa sau bước 3): `c64` gọi `sqel.a(x, y, N − 1, "xN")` (giả lập); `sqel.a` đặt `c = 30 + 5·i` = 25 + 5N, `a_` tăng bán kính `b` từ 3 thêm 3 mỗi tick, tắt khi `b ≥ c`; bán kính vẽ = `b` (giả lập vẽ). N = 2: 11 tick tới 36. Remake 35·tuổi/12, 12 tick |
| 67 | Gợi ý: sau 10 000 ms kể từ đầu lượt, một lần mỗi lượt, nước ngẫu nhiên | `BattleFlow.cs:217`, `:340-346`, `BattleFlowSpec.cs:19` | `mov w9, 0x2710` | 0xa05014, `sqma.c13` 0x12d0b48 † | r2 | ✅ |
| 68 | Gợi ý: mũi tên `9241` nhích 8 khi `d < 3`, 9 khi `d ≥ 3`, `d` chạy 0…6 | `BoardView.cs:283-292`, `BattleBoardSpec.cs:42-43` | `sqdp.a_` có hằng 8, 3, 6 † | `sqdp.a_` 0xac1768 | r2 | ✅ → ❌ (sửa sau bước 3): nhỏ: hiện gợi ý (`sqdp.a` 0xac0e34) chỉ ghi `A`, `B`, `b = −1`, `c`, không đặt lại pha `d` (giả lập); remake đặt `_hintTick = 0` |
| 69 | Gợi ý: hướng mũi tên (phép xoay J2ME 6, 5, 0, 3 theo bit 1, 2, 4, 8) | `BoardView.cs:283` góc {0, −90, 180, 90} | cặp bit ↔ phép xoay chưa gỡ | `sqdp.a_` 0xac1c1c, 0xac43bc | r2 | ❌ (sửa sau bước 3) |
| 70 | Lượt quái: chờ 25 tick rồi xin nước (`c2s/14`) | `BattleFlow.cs:310`, `BattleFlowSpec.cs:25` | `sqh.a(ZZZZI)` nạp 25 | `sqh.a` 0x6e3efc | r2 | ✅ |
| 71 | Khi nào `c2s/14` gửi ngay (không chờ 25) | luôn chờ 25 | điều kiện `z2, z3, z4, i != 1` chưa gỡ | 0x6e4224…0x6e43b0 | r2 | ❓ → ❌ (sửa sau bước 3): giả lập `sqma.a(ZZ)` 0x12c9e74: gọi `sqh.a(z3, !h, z2, m, sqmb.g)`; giả lập `sqh.a` 0x6e3efc: trả true (gửi ngay `sqnh.j(o)`) khi (1, 0, 0, 1, g ≠ 1) tức z3 ∧ h ∧ ¬z2 ∧ m; đặt `b = 25` khi (1, 1, 0, 1, g ≠ 1) tức h còn sai. `h` chỉ được bật ở gói lượt `sqnc.a43` (0x1522f8c). Remake luôn chờ 25 |
| 72 | Con trỏ quái lướt (mỗi tick nửa quãng còn lại, ≥ 2) rồi dừng 20 tick mới tráo | `BoardView.cs:214-222`, `:255-261`, `BattleFlow.cs:314-331`, `BattleFlowSpec.cs:26` | `sqma.a7` nạp 20; lướt † | `sqma.a7` 0x12c8574, `sqex.a_` 0xbfcaf4 † | r2 | ✅ → ❌ (sửa sau bước 3): nước quái đầu tiên game lướt từ `(k, l)` (khởi (5, 6) lưới viền) tới ô nguồn; remake `MobGlide` lần đầu đặt `_mobCell = from` nên không lướt (`BattleController.cs:209-212`) |
| 73 | Con trỏ quái hiện ngay đầu lượt ở ô cũ (`sqmx.a41`) | chỉ hiện khi bắt đầu lướt | `a41` gọi `sqex.b`, `sqex.c(II)`; thứ tự với `sqmx.m()` chưa đọc | `sqmx.a41` | trace | ❓ → ❌ (sửa sau bước 3): `sqma.a(ZZ)` gọi `sqmx.a(1, k, l)` ngay khi nhận lượt (giả lập: (1, 5, 6)), con trỏ đỏ hiện ở ô cũ từ đầu lượt; remake chỉ hiện khi bắt đầu lướt |
| 74 | Chạm chọn rồi chạm ô kề, hoặc kéo theo trục lệch nhiều hơn; chỉ nhận ở trạng thái 8 | `BoardView.cs:303-326`, `BattleFlow.cs:83` | như remake † | `sqma.a3/b4/c5` (`cmp f, 8`) †, `sqjg.a2` 0xfdcc40 †, `sqjg.b3` 0xfdf434 † | r2 | ✅ |
| 75 | Kéo chéo đúng 45° (`|Δcột| = |Δhàng|`) | `BoardView.cs:321` chọn trục ngang | chưa đọc phép so | `sqjg.b3` 0xfdf434 | r2 | ❓ → ❌ (sửa sau bước 3): `sqjg.b` 0xfdf434: d1 = cột − `k` (`sqnc.m()`), d2 = hàng − `l`; `|d1| > |d2|` → theo d1 (ngang), bằng nhau → theo d2 (dọc) (`cmp`/`b.le` 0xfe0a5c–0xfe0a60; `sqex.c(II)` ghi `A, B` = x, y nên `k` là cột). Remake bằng nhau → ngang (`BoardView.cs:321`) |
| 76 | Con trỏ chọn: khung `9243`/`9245`, mũi tên `9241`/`9244`, vòng 7 tick, vẽ ¼ cỡ tấm | `BoardView.cs:60-71`, `BattleViewSpec.cs:19-20`, `BattleBoardSpec.cs:39` | `sqex.a_` có hằng 6 (về 0 sau 6) † | `sqex.a_` 0xbfbe9c | r2 | ✅ |
| 77 | Khung `9215` (`zoom_focus`) của con trỏ | không có lớp này | `sqex.a_` vẽ `m = 9215` với bước theo `e < 3`; trạng thái nào vẽ chưa đọc | `sqex.a_` 0xbf7c14 | r2 | ❓ → ✅ (REA tĩnh 03/12): `9215` vẽ ở `sqnc.u()` cho mục `sqsz` loại 9; loại 9 chỉ do `s2c/1261` dựng (`sqjt.a` 0x10371dc → `sqqf` 0x17c8f24 → `sqnc.a59` `new sqsz(seq, 9)` 0x15453c4). Không gói 1261 nào trong các bản bắt; remake không có gói này nên không vẽ: khớp với các trận đã bắt (lúc server gửi 1261: TR6) |
| 78 | Vòng 9 chấm chờ (`sqdg`, tấm 9212) | không có | `a40` gọi `sqmx.f.f()` rồi vẽ; trạng thái 1 chờ khi vòng đang hiện; lúc nào bật chưa đọc | `sqmx.a40` 0x1416488 | trace | ❓. Thử 03/12: lần theo `sqma.a22` 0x12e8ba4, chưa gỡ xong điều kiện bật (TR6) |

## 3. Hiệu ứng theo loại viên

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 79 | Kiếm, Kiếm lửa: mỗi ô một tinh thể `9209` động tác 9, tới tâm hộp đối thủ ± `r % 10` | `BattleController.cs:110-118`, `Core/Battle/Presentation/GemFlight.cs:22-23` | như remake † | `sqmx.a56` 0x1436d08 †, `sqmx.a67/b68` † | r2 | ✅ |
| 80 | Đường tinh thể: điểm phụ `s = 20 + rand(40)`, pha 1 bước `max(1, Δ/14) + rand(4)`, pha 2 bước 20 tăng 1 mỗi tick, khung `min(2, i+1)` | `GemFlight.cs:34-77`, `BattleFxSpec.cs:46-48` | `sqdc.a` nạp 14, 20, 40; chi tiết † | `sqdc.a` 0xa300e4, tick 0xa395c0 † | r2 | ✅ |
| 81 | Tim / Âm dương / Đào: 6 hạt động tác 10 / 11 / 12 bay tới thanh máu / nội lực / nộ của bên đi | `BattleStage.cs:115-126`, `EffectsLayer.cs:116-126` | đích là `q[0..5]` (dòng 16) thu `(x + w/2, y + h/2, w − 2, h − 2)` † | `sqmx.a57` 0x1440bf4 †, `a61` 0x1444f0c † | giả lập (ô đích) + r2 | ✅ |
| 82 | Giọt / Sao / Vàng: 6 hạt động tác 13 / 14 / 15 tới hộp nhân vật của bên đi `(x + w/2, y + h/2, w/2, h/2)` | `GemFlight.cs:22-23`, `BattleStage.cs:124` | như remake † | `sqmx.a56` 0x1436d08 † | r2 | ✅ |
| 83 | Chùm hạt: chờ 4 tick, lệch đầu `% 13`, bước `Δx/30`, `Δy/40` + rand(4), pha đầu rand(13) | `GemFlight.cs:93-137`, `BattleFxSpec.cs:60` | `a56` nạp 4; `sqet.a` nạp 3, 4, 13; `sqet.a = 30`, `b = 40` (Java) | `sqmx.a56` 0x1436d08, `sqet.a` 0xbde794, jadx `sqet` | r2 + jadx | ✅ |
| 84 | Hạt tới nơi: chỉ ẩn, không số, không chớp, không âm | `EffectsLayer.cs:153-158` | như remake † | `sqld` tick 0x110eb10 † | r2 | ✅ |
| 85 | Tốc độ thanh (`sqoy.c`): tăng quá 30 % (và khác cả thanh) nhảy thẳng; lệch ≤ 5 tới đích; còn lại `± max(1, lệch/6)` | `GemFlight.cs:169-176` | 1000→0: 834, 695, 580, 484, 404, 337; 0→1000: 166 rồi 1000; 0→300: 50, 91, 125…; 700→1000: 750, 791…; 50→60: 51…55, 60 — bằng remake | `sqoy.c4` 0x173cd00 | giả lập | ✅ |
| 86 | Mở trận ba thanh chạy từ 0 | `SidePanelView.cs:45-47` | hàm dựng `sqll` gọi `a(0, hiện tại, tối đa, …)` † | jadx `sqll` † | jadx | ✅ |
| 87 | Nổ Kiếm lửa: tấm nào (9201/9202/9203), chờ bao lâu | `BattleController.cs:120-121` luôn `9201` (`BattleBoardSpec.cs:52` `Variant = 0`), chờ `Open.ExplosionDelay = 0` | `sqke(i)` → `9201 + i`, chờ `c` tick; `i`, `c` do nơi gọi truyền, chưa đọc | `sqke.a` 0x10459a4, `sqke.b_` 0x104634c † | r2 | ❓. Thử 03/12: chưa gỡ được nơi truyền `i`, `c` (TR4) |
| 88 | Âm riêng từng loại viên `board_sword/heart/yinyang/peach/water/star/gold` | không phát | `sqfp.a(int)` trả tên theo loại; không thấy `sqnc`, `sqbl`, `sqma`, `sqmx` gọi | `sqfp.a` 0xc7b500 † | trace | ❌ (sửa sau bước 3) |
| 89 | Âm `board_upgrade` (viên lên cấp) | không phát | `sqnc.a11` phát `cs[44] = 'board_upgrade'` | 0x14eb654, 0x14eb810 | trace | ❌ không có tiếng khi viên lên cấp (nếu server gửi viên cấp 2/4) |
| 90 | Âm `board_combo` | không phát | chuỗi trong bảng `sqnc` (cs 43) nhưng không hàm nào của `sqnc` nạp trong trace | bảng chuỗi `com_mh_sqnc_320` | trace | ❌ (sửa sau bước 3) |

## 4. Nhịp lượt

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 91 | Thời gian lượt trên đồng hồ = giây trong `s2c/22` (30) | `BattleFlow.cs:63`, `BattleFlowSpec.cs:20` | `sqjr.i` (thời gian) † | jadx `sqjr` | jadx | ✅ |
| 92 | Hết giờ 34 s | chỉ ở nguồn Dev `Dev/OfflineBattleSource.cs:109-113`, `Dev/OfflineBattleSpec.cs:13` | không phải giá trị client: server gửi `s2c/24` cờ 0 sau ~34 s (đo gói, `events/05-battle.md`) | — | — | ✅ (đúng vai trò) |
| 93 | Đồng hồ chỉ chạy ở trạng thái 1, 2, 7, 8; dừng khi sang trạng thái khác | `BattleFlow.cs:372-373` | `s ∉ {1, 2, 7, 8}` và `!t` → `sqcz.d()` † | `sqnc.d9` 0x14c4cf0 † | r2 | ✅ |
| 94 | Sau 15 s ở lượt mình, khi `sqmb.g == 0`, sang trạng thái 15 | không có | `mov w8, 0xf` sau `sqcz.e()`; nghĩa `sqmb.g` chưa đọc | 0x12d1a68, `sqcz.e7` 0xa04b24 | r2 | ❓ → ❌ → ✅ (sửa 03/12): `sqmb.g` = byte 1 của `s2c/22` (`sqpv.k` 0x18af1b8, `com.f.sqa.a46` 0x24d8be8 ghi `f`, `g`, `p`): 0 quái thường (3 gói), 1 Bạch Hổ (6 gói). Giả lập `sqma.c13` 0x12d0b48 (`captures/evidence-static-rea/sr-board/s/c13t.py`): lượt mình, `!A`, hết `sqcz.a` = độ dài lượt × 1000 và `g == 0` → `d(15)` (chờ gói). Remake trước để ô nhập mở; nay `BattleFlow.TimedOut` → `Idle` khi `Kind == BattleFlowSpec.TimeoutKind` ([battle-screen](../battle-screen.md#hết-giờ-lượt)). Kiểu trận Online (03/12): BattleStart của server mang `u8 kiểu trận` (1 boss thế giới, 0 quái thường, boss bản đồ, tỷ thí, đếm từ 180 gói `s2c/22`: Bạch Hổ 1, boss bản đồ `c2s/1178` 0, tỷ thí `c2s/1181` 0), `BattleMessages.Start` đọc, `BattleWireMapper.ToStart` đặt `BattleStart.Kind`; trận boss thế giới không khoá khi hết giờ |
| 95 | Chờ sau biển lượt: bên quái `E = 15` | `BattleFlow.cs:424`, `BattleFlowSpec.cs:14` | `mov w8, 0xf` khi `sqjr.a(j, 0).b()` | 0x155eb48 | r2 + trace | ✅ |
| 96 | Chờ sau biển lượt: bên mình `E = 5` | `BattleFlowSpec.cs:15` luôn 5 | `E = 5` chỉ khi một số so với `j` khác (0x155eec0 `cmp`, `b.eq` bỏ qua); không thì giữ `E` cũ | 0x155eee0, 0x155eec0 | r2 | ❌ (sửa sau bước 3) |
| 97 | Hai trạng thái dùng hằng: 9 (`E = 30`), 16 (`E = 15`), 19 (`E = 15`) | `BattleFlowSpec.cs:33` `End.BannerTicks = 51`, `LeaveTicks = 15` (theo `battle-transition.md`) | `mov w8, 0x1e` / `0xf` / `0xf` | 0x14c7c24, 0x14c83a8, 0x14c8900 | r2 | ❓ → ✅ (REA 02/12): trạng thái 9 `E = 30`, rồi `E = sqmx.g(i)` (51) bị `d(16)` đè `E = 15` (0x14c83a8): banner hiện 16 tick ([battle-screen](../battle-screen.md#hết-trận-dòng-thời-gian)); remake 30 + 15 (`Wait = 30`, `LeaveTicks = 15`): khớp |
| 98 | Tự chơi: bấm thì làm gì, bao lâu sau mới đi | `BattleScreen.cs:149-155` bật/tắt, `BattleFlowSpec.cs:40` `Open.AutoDelay = 25` | chuỗi "Bạn tự đánh tiếp trận này." trong bảng `sqad`; hành vi và nhịp chưa đọc | `sqad.a1` 0x3681a2c, bảng `com_g_t_sqad_1635` | trace | ❌ (sửa sau bước 3) |
| 99 | Đầu hàng: hộp "Chú ý" / "Bạn muốn thoát khỏi trận đấu" / "Có" / "Không" | `BattleScreen.cs:142-147`, `BattleViewSpec.cs:59` | 4 chuỗi trong bảng `sqnc` (cs 55, 52, 56, 57) | `sqnc.a38` 0x150f9fc † | trace | ✅ |
| 100 | Bấm Kỹ năng/Túi đồ khi nút tắt: "Chưa tới lượt của bạn." | `BattleScreen.cs:108-117` | chuỗi cs 7 của `sqad` | `sqad.a1` 0x3681a2c † | trace | ✅ |
| 101 | Ẩn gợi ý mỗi lần đổi trạng thái | `BattleFlow.cs:371` | `sqmx.l()` trong `changeState` † | `sqnc.d9` 0x14c4cf0 † | r2 | ✅ |
| 102 | Hết trận (trạng thái 9) ẩn hộp Kỹ năng và Túi đồ | `BattleFlow.cs:431-434` không đóng hộp | trạng thái 9 ẩn `sqv`, `sqm` † | `sqnc.d9` 0x14c7c24 lân cận † | r2 | ❌ hộp Kỹ năng/Túi đồ còn mở trong lúc banner Thắng/Thua chạy |

## 5. Hộp thoại trận

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 103 | Hộp Kỹ năng: khung 300 × 222 giữa màn, lưới ≤ 5 cột ô 42 cách 47, cuộn dọc | `Runtime/UI/Screens/Battle/SkillDialog.cs:25-61`, `Core/Skills/BattleSkillSpec.cs:44-49` | như remake † | `sqv.a1` 0x287f5e8 † | r2 + ảnh | ✅ |
| 104 | Hộp Kỹ năng: xám khi nội lực thiếu, chọn sẵn ô đầu, chạm ô đang chọn là dùng, thiếu nội lực thì không làm gì | `SkillDialog.cs:79-95` | như remake † | `sqex` 0x38cb17c †, `sqv.e` 0x288f99c † | r2 | ✅ |
| 105 | Hộp Kỹ năng: chữ dưới lưới | `SkillDialog.cs:62-64` tên + "Tiêu hao nội lực: … thành nội lực" | tên (regular18 0b1b59), dòng tiêu hao (regular16 416cae), **mô tả cấp hiện tại** (regular16 đen) † | `sqol.b` 0x1718a90 † | r2 | ❌ thiếu dòng mô tả kỹ năng dưới dòng tiêu hao |
| 106 | Hộp Kỹ năng: "Kiểu quyết đấu: Không chơi Tuyệt Chiêu" khi `sqmb.g == 9` | không có | `sqmx.a81` 0x1497584 † | `sqmx.a81` 0x1496d00 | r2 | ❓ → ❌ (sửa sau bước 3): giả lập `sqmx.a81` 0x1496d00: `g == 9` → báo "Kiểu quyết đấu: Không chơi Tuyệt Chiêu", không mở hộp; `g == 0` mở tiếp. Remake luôn mở |
| 107 | Lề trong hộp Kỹ năng | `BattleSkillSpec.cs:66` `Open.DialogPad = 20, DialogTop = 44` | chưa đọc | `sqv.a1` padTop 0x28834ac | r2 | ✅ đã sửa vùng A 02/12 (lề 20/20/44/20, hàng tiêu đề cao 0, ô từ +44, [13 A1](13-battle-screen-audit.md#vùng-a-bố-cục-tĩnh-và-khung-hộp-rea-claude-r2-0212-nhánh-fix-area-a)) |
| 108 | Hộp Túi đồ: ô 323 × 200, 6 cột ô 48 cách 53, cuộn dọc, ô đầu chọn sẵn, chạm ô đang chọn là dùng (mã 1008) | `Runtime/UI/Screens/Battle/BagDialog.cs:38-79`, `Runtime/UI/Specs/BattleUiSpec.cs:6-21` | như remake † | `sqm.a1` 0x284f5bc †, `sqco.a3` 0x3799fa4 †, `sqo.a` 0x284c1b8 †, `sqm.d7` 0x285d538 † | r2 + ảnh | ✅ |
| 109 | Hộp Túi đồ: tên (regular18 0b1b59) và mô tả (regular16 đen) dưới lưới | `BagDialog.cs`, `BattleUiSpec.cs:13-15` | như remake †; x dòng chữ và bề rộng xuống dòng chưa gỡ | `sqco.draw` 0x37a3274 † | r2 | ✅ → ❌ → ✅ (sửa 03/12): tên vẽ ở `x = getX` (0x37a6324), mô tả `com.a.sqd.a13` 0x6cb5fc → `sqg.a12` 0x256bbf8 với `(getWidth, getX, y − 4)` (0x37a77c8; giả lập `captures/evidence-static-rea/sr-board/s/co_draw.py`); `scroll-pane-none` rỗng nên rộng 323. Remake trước x = 5; nay `BattleUiSpec.Bag.NameX = 0` ([battle-ui](../battle-ui.md#chữ-dưới-lưới-túi)) |
| 110 | Hộp Túi đồ đóng sau khi dùng | `BagDialog.cs:75` đóng | `sqm.d7` chỉ gọi `listener.d`; đóng ở trạng thái 15 chỉ khi `sqmb.g == 1` † | `sqm.d7` 0x285d538, `sqnc.d9` | r2 | ❌ (sửa sau bước 3) |
| 111 | Lề trong hộp Túi đồ | `BattleUiSpec.cs:62` `Open.BagPad = 20, BagTop = 44` | chưa đọc | `sqm.a1` 0x284f5bc | r2 | ✅ đã sửa vùng A 02/12 (lề 20/20/44/20, hàng tiêu đề cao 0, ô từ +44, [13 A1](13-battle-screen-audit.md#vùng-a-bố-cục-tĩnh-và-khung-hộp-rea-claude-r2-0212-nhánh-fix-area-a)) |
| 112 | Bảng Cài đặt trận: bật/tắt, không modal, góc trên phải `(W − rộng − 8, 48)`, rộng 296, 3 thanh "Bảng ghép" (50…tối đa), "Nhân vật" (50…200), "Chữ thông báo" (25…100), nút "Mặc định" 140 × 36 | `BattleSettingsPanel.cs:31-89`, `BattleUiSpec.cs:24-43` | như remake † | `sqeu.b6` 0x2b2367c †, jadx `sqah`, `sqeu` | jadx + r2 + ảnh | ✅ |
| 113 | Cài đặt trận: kéo thanh và chạm rãnh | `BattleSettingsPanel.cs:120-147` | `sqev.touchDown` / `touchDragged` † | 0x38acfbc, 0x38adc80 † | r2 | ✅ → ❌ (sửa sau bước 3): game làm tròn tới bội 5 và kẹp (giả lập `o.sqo.a2` 0x1cd8fcc: 52 → 50, 53 → 55, 58 → 60); chuỗi `sqeu.a7` 0x38affc8 `round` → `c(I)` 0x38b0f64 → `d(I)` 0x38b1ad4 → `a(v, q, r)`. Remake bước 10 (`HudSettingsSpec.cs:71`) |
| 114 | "Chữ thông báo" lưu và nhân vào cỡ biển | `BattleSettingsPanel.cs:89`, `BattleStage.cs:91-92` | `o.sqo.a1` (dòng 36) | `o.sqo.a1` 0x1cd8c28 | giả lập | ✅ |
| 115 | Ô "Rung máy khi chí mạng" luôn có trên điện thoại | `BattleSettingsPanel.cs:61-69` | `sqo.d()` = Android/iOS † | jadx `sqeu.java:58`, `sqo.d` 0x25b4904 † | jadx | ✅ |
| 116 | Mặc định của ô rung và giá trị nút "Mặc định" | ô rung theo `HudPrefs.CritVibrate`; "Mặc định" đặt cả 3 về 100 (`BattleSettingsPanel.cs:74`) | chưa đọc (`sqal` → `sqah.a`, khoá `crit_vibrate`) | `sqal`, `sqah.d6` | trace | ❌ (sửa sau bước 3) |
| 117 | Lề và cao dòng trong bảng Cài đặt | `BattleUiSpec.cs:63-66` `Open.LabelH/MarkH/RowGap/FramePad` | chưa đọc | `sqah.a1` 0x30cd428 | r2 | ❓ → ✅ (REA 02/12): lề `draw-bg-dlg-white` 20/20/44/20, hàng `sqah` 16 + 44 + 13 = 73 (giả lập `sqah.a1`), xem [battle-ui](../battle-ui.md#vị-trí-từng-phần-cài-đặt-trận) |
| 118 | Hộp Chat: nhãn "Chat", ô nhập cao 36 tối đa 100 ký tự, OK / Đóng 100 × 36 | `ChatDialog.cs:20-49`, `BattleUiSpec.cs:46-57` | như remake †; chuỗi "Chat" cs 19 của `sqad` | jadx `sqbq`, `sqbq.a1` 0x29bd508 † | jadx + trace | ✅ |
| 119 | Hộp Chat: bề rộng `max(100, min(600, W − 60))` | `BattleUiSpec.cs:50` cố định 600 | † (`gameplay-review.md`) | `sqau.a(F)F` † | r2 | ✅ → ❌ (sửa sau bước 3): nhỏ: hai bên cùng công thức `max(100, min(600, W − 60))` ở game; remake cố định 600, chỉ lệch khi W < 660 |
| 120 | Hộp Chat: vị trí dọc | `ChatDialog.cs:23` giữa màn | `y = sqbq.c()` chưa đọc | `sqbq.c6` 0x29c21e4 | r2 | ❌ (sửa sau bước 3) |
| 121 | Hộp Chat: con trỏ nhập vào ô ngay khi mở | không focus | `Stage.setKeyboardFocus(ô nhập)` † | 0x29bf858 † | r2 | ❌ mở hộp Chat phải chạm vào ô nhập mới gõ được |
| 122 | Bong bóng chat trên người mình sau khi gửi | không có | `sqmx.a1` gọi `sqnh.k(String)` rồi `S.a(String, I)` (`sqch`); `a40` vẽ `S` (dòng 14) | `sqmx.a1` 0x13cacbc, 0x13cb71c †; `sqmx.a40` 0x1427338 | trace | ❌ gửi chat xong không thấy bong bóng chữ trên nhân vật |
| 123 | Nút Chat không kiểm lượt | `BattleScreen.cs:121-125` | `sqae.touchDown` ô `d` mở thẳng † | `sqae.touchDown` 0x367ca0c † | r2 | ✅ |

## Tổng

| Mục | ✅ | ❌ | ❓ | Cộng |
|---|---:|---:|---:|---:|
| 1. Bố cục | 37 | 3 | 7 | 47 |
| 2. Hoạt ảnh bàn cờ | 21 | 0 | 10 | 31 |
| 3. Hiệu ứng viên | 8 | 1 | 3 | 12 |
| 4. Nhịp lượt | 10 | 1 | 1 | 12 |
| 5. Hộp thoại | 12 | 3 | 6 | 21 |
| **Cộng** | **88** | **8** | **27** | **123** |

(Đếm bằng `awk` trên cột cuối; dòng 109 tính ✅, dòng 92 tính ✅. Trong 78 dòng ✅ có 30 dòng không mang dấu † (chạy lại hết trong phiên này:
giả lập, trace, r2 tại địa chỉ, ảnh); 48 dòng còn lại có ít nhất một phần †, như giải thích ở đầu. REA tĩnh 03/12 cộng trừ trên bảng cũ:
✅ thêm 7, 8, 20, 31, 46, 51, 77, 94, 97, 117 (8, 94, 109 sửa remake); ❌ thêm 35.)

## Danh sách ❌ (từ dễ thấy nhất)

1. **#122** Gửi chat trong trận không hiện bong bóng chữ trên nhân vật mình (`sqch`, `sqmx.a1` 0x13cacbc; `a40` vẽ `S` ở 0x1427338).
2. **#105** Hộp Kỹ năng thiếu dòng mô tả cấp hiện tại dưới dòng "Tiêu hao nội lực" (`sqol.b` 0x1718a90).
3. **#102** Banner Thắng/Thua chạy mà hộp Kỹ năng/Túi đồ đang mở vẫn còn (game ẩn `sqv`, `sqm` khi vào trạng thái 9).
4. **#121** Mở hộp Chat không đặt con trỏ nhập vào ô (game `setKeyboardFocus` 0x29bf858).
5. **#89** Viên lên cấp không có tiếng `board_upgrade` (`sqnc.a11` 0x14eb654).
6. **#14** Số sát thương vẽ dưới đĩa đồng hồ; game vẽ số (và bong bóng chat) trên đồng hồ (`sqmx.a40` 0x14277a4 sau 0x1426e1c).
7. **#38** Mép dải đen sau biển lượt mờ mượt thay vì bậc 2 đơn vị (0x1cb6fe0).
8. **#35** Trận Bạch Hổ thiếu nút `i-rank` (`sqmb.q` = byte `q` của `s2c/22`, 0x18b14d8); chưa sửa vì chưa gỡ nút mở gì.

## Còn mở

| # | Mục | Đã thử | Địa chỉ tiếp theo |
|---|---|---|---|
| 35 | Nút `i-rank` ở trận Bạch Hổ mở gì (❌, chưa sửa) | `sqmb.q` = byte `q` của `s2c/22` (0x18b14d8), Bạch Hổ 1 | Ô `i-rank` trong `sqae.touchDown` 0x367ca0c |
| 62 | Bàn xếp lại của server vào qua `a4` (`d(20)`, có biển) hay `a44` (`d(10)`/`d(0)`); remake đi đường `a4` (54f16ad8) | Tìm nơi gọi `a44` trong trace `sqnc`/`sqma`/`sqmb` và bảng lớp (03/12): không thấy | Lời gọi `a44` qua bảng `register_methods` của `sqnc` |
| 94b | Nhánh `sqmb.g == 1` (Bạch Hổ) chưa gỡ, remake chưa theo kiểu trận: `sqma.a3`, `b1`, `a22`, `b17`, `sqmb.d4`, `sqnc.d60`, `g29`, `u66`, `w69` (4 nhánh), `a4`; `sqnc.d9` ẩn con trỏ khi `g ≠ 1` | Kiểu trận đã vào `BattleStart.Kind` (03/12); 27 hàm đọc `sqmb.g` đã liệt kê ([hết giờ lượt](../battle-screen.md#hết-giờ-lượt)) | Trace từng nhánh: `sqnc.w69` 0x1560a74, `sqma.a3` 0x12c4ddc, `sqnc.u66` 0x1557e1c |
| 64, 65 | N và vị trí chữ combo | Hằng 6/7/21/42 | `sqnc.a10` 0x14e24c8 → 0x14e3050; nhánh 6/21 trong `sqmx.c64` |
| 77 | Lúc nào server gửi `s2c/1261` (dựng `sqsz` loại 9, vẽ `9215`) | Đường gói → `sqnc.a59` 0x15453c4 đã đọc (03/12) | Cần máy (TR6) |
| 78 | Vòng 9 chấm chờ | Thấy lời vẽ | Chỗ bật `sqdg` (trạng thái 1, `sqmx.f`) |
| 87 | Tấm và độ chờ nổ Kiếm lửa | — | Nơi gọi `sqke.a` trong `sqmx`/`sqbl` |
| 88, 90 | Âm từng loại viên, `board_combo` | Trace toàn bộ `sqnc`, `sqmx` | Trace `sqck`, `sqbl`, `sqll`, `sqjr`, `com.mh.sqh` tìm `sqfp.a(I)` và cs 43 |

## Cần quay video/điện thoại

Chỉ phần binary chưa trả lời được, hoặc cần đối chiếu nhịp tick (ảnh duy nhất `s0.png` là khung tĩnh lúc mất kết nối):

- Một trận thường từ đầu: có cảnh bàn rơi vào lúc mở (#61), biển lượt dời lên hay xuống (#40), "Đang đợi đối thủ!" có hiện khi chờ server (#43),
  "Còn N lượt" có hiện không (#44).
- Một nước có dây chuyền ≥ 2 đợt: chữ "xN" đặt ở đâu, N bắt đầu từ mấy (#64, #65), sao toả xa bao nhiêu (#66), có âm `board_combo` không (#90).
- Ăn Kiếm lửa: tấm nổ nào, trễ bao lâu (#87); viên lên cấp có tiếng không (#89).
- Để 10 s không đi: hướng mũi tên gợi ý (#69). Kéo chéo 45° (#75).
- Lượt quái: con trỏ đỏ có hiện ngay đầu lượt không (#73), khung `9215` (#77), vòng 9 chấm (#78).
- Bấm "Tự chơi" trong trận (#98); trận Bạch Hổ: chạm nút `i-rank` (#35).
- Mở hộp Chat để đo vị trí dọc (#120).

## Đối chiếu Codex (bước 3)

Ngày 01/12. Codex chạy lại được sau sự cố `503 Usage storage is busy`; cả 5 lô của khu này trả đủ 123 dòng.

- **Đề bài mù** (scratchpad `codex-blind/gen.py`, `head.md`, `prompt03-*.md`): mỗi dòng chỉ có #, tên phần tử viết lại trung tính và remake
  file:line; không có giá trị binary, địa chỉ hay kết luận. Các dòng ❓ được nêu là câu hỏi mở, không kèm kết quả dở. Đề dặn Codex: tài liệu
  `docs/app` có thể sai, không dùng bộ giả lập (chết trong sandbox), dùng r2, `trace.sh`/`jtrace.py`, `strref.py`, `native.py`, jadx và ảnh
  máy để đối chiếu. Lô: `a-layout` (#1–14, 28–30, 34, 47), `b-board-anim` (#48–50, 52–62, 67–78), `c-panel-clock-banners-gems` (#15–27,
  36–42, 45–46, 79–87), `d-dialogs-timing` (#91–97, 99–117), `e-chat-sounds-misc` (#31–33, 35, 43–44, 51, 63–66, 88–90, 98, 118–123).
- **Chạy**: `codex exec -m gpt-6.1-terra -c model_reasoning_effort=xhigh -s workspace-write -C <scratchpad/codexws/lô>` (thư mục làm việc
  là bản nháp trong scratchpad, `TMPDIR` cũng ở đó; repo chỉ được đọc, không được ghi), tối đa 2 lô cùng lúc, `codex-blind/run1.sh` tự lùi và
  chạy lại khi gặp 503 (lần này không gặp). Kết quả: scratchpad `codex-blind/03-<lô>.md`.
- **Phân xử**: mọi dòng hai bên khác nhau đều được tự kiểm lại bằng giả lập (bộ giả lập `.claude/skills/mock-ui/scripts/jni/emu/` thêm lớp
  `settle/E.py`: giả `bastore`/`baload`, `Math.round/floor/ceil/min/max/…`, `StringBuilder`), r2 và `trace.sh`. Kịch bản ở scratchpad `settle/`
  (`sqel.py`, `c64b.py`, `cm.py`, `a4*.py`, `a8b.py`, `sqh.py`, `dp.py`, `jg.py`, `exc.py`, `hpw.py`, `sqa3.py`, `sqacl.py`, `f33.py`,
  `g49.py`, `a81.py`, `sqo2.py`), ghi chép `settle/notes.txt`.
- Codex đánh ❌ nhiều dòng chỉ vì **nhánh chơi dọc** (`sqo.g`) hoặc lề an toàn khác 0; remake chỉ làm màn ngang, các dòng đó giữ kết luận của
  nhánh ngang và ghi rõ trong cột Phân xử.

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| 1 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ chỉ cho nhánh dọc (`sqo.g`, chơi dọc); remake chỉ chơi ngang |
| 2 | ✅ | ❌ | ✅: giữ ✅: như #1 (nhánh dọc, lề bất đối xứng) |
| 3 | ✅ | ❌ | ✅: giữ ✅: như #1 |
| 4 | ✅ | ❌ | ✅: giữ ✅: như #1 |
| 5 | ❓ | ❌ | **❌** (sửa sau bước 3). game chia nguyên W = ⌊500·722/367⌋ = 983 (`sqo.a6`, `mul`/`sdiv` 0x25b9120–0x25b9124); `ExtendViewport.update` (jadx) giữ 983 vì round(983 × 0,734) = 722 = bề rộng màn; remake `RoundToInt` → 984 |
| 6 | ✅ | ❌ | ✅: giữ ✅: như #1 (ảnh `_v` khi dọc) |
| 7 | ❓ | ❓ | ❓: cả hai ❓ |
| 8 | ❓ | ❓ | ❓: cả hai ❓ (Codex: `sqfe.k` mặc định false → không nhuộm) |
| 9 | ✅ | ✅ | ✅: đồng ý |
| 10 | ✅ | ✅ | ✅: đồng ý |
| 11 | ✅ | ✅ | ✅: đồng ý |
| 12 | ✅ | ✅ | ✅: đồng ý |
| 13 | ❌ | ❌ | ❌: đồng ý ❌ |
| 14 | ❌ | ❓ | ❌: giữ ❌: Codex ❓ vì chưa ghép hết lớp, thứ tự đồng hồ 0x1426e1c → số 0x14277a4 đã trace |
| 15 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ cho nhánh dọc |
| 16 | ✅ | ✅ | ✅: đồng ý |
| 17 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ cho biến thể `hud_panel` ngắn (nhánh tham số âm), không dùng ở bố cục ngang đã giả lập |
| 18 | ❌ | ❌ | ❌: đồng ý ❌ (11, 63, 0, 0) |
| 19 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: `o.sqh.a(hp, max, 177, 12)` 0x1cbdaf0 kẹp hp ≤ max, rộng ≤ 177, 0 khi max ≤ 0 (giả lập 150/100 → 177); remake không kẹp |
| 20 | ❓ | ❌ | ❓: giữ ❓: giả lập `o.sqa.a3`: vẽ khi `k ≥ 2` (`f[k−1]` 177 × 12 rồi `f[k]` rộng w), `k ≤ 1` không vẽ gì; ruột thường chưa thấy; Codex ❌ chưa có căn cứ đủ |
| 21 | ✅ | ✅ | ✅: đồng ý |
| 22 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓: cắt tên dài) |
| 23 | ✅ | ✅ | ✅: đồng ý |
| 24 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓ nhánh dọc) |
| 25 | ✅ | ✅ | ✅: đồng ý |
| 26 | ✅ | ❌ | **❌** (sửa sau bước 3). số giây làm tròn **lên**: `sqcz.a_` 0xa0d13c–0xa0d28c lấy thương ms/1000 rồi + 1 khi dư ≠ 0; remake làm tròn gần nhất (5,4 s: game 6 trắng, remake 5 đỏ) |
| 27 | ✅ | ❌ | ✅: giữ ✅: ảnh `s0.png` (trận dừng) đĩa trống; Codex ❌ suy từ nhánh cờ |
| 28 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ nhánh dọc |
| 29 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ vì Unity vẽ TTF khác phông bitmap, không phải lệch giá trị |
| 30 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ vì `q = 0` tắt cả 3 nút, nhưng `sqdk.a1` chỉ trả 1/2/3 |
| 31 | ❓ | ❌ | ❓: giữ ❓: Codex ❌ dựa trên `g == 9`, đã tính ở #32 |
| 32 | ❌ | ❌ | ❌: đồng ý ❌ |
| 33 | ✅ | ❌ | **❌** (sửa sau bước 3). `sqad.draw` gọi `a10` mỗi khung (0x368b604) và `a10` gọi lại `sqa.c()` (0x368f8e4): ô trở lại "Kỹ năng" khi `sqa.c()` sai (sau khi bấm, xem #98); remake chốt `_auto` lúc dựng (`ButtonBar.cs:23`) |
| 34 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ nhánh dọc |
| 35 | ❓ | ❌ | ❓: giữ ❓: `sqmb.q` chỉ thấy bị đặt false ở `sqmb.B` (0x1317130); Codex ❌ nhưng cũng không tìm ra nơi bật |
| 36 | ✅ | ✅ | ✅: đồng ý |
| 37 | ✅ | ✅ | ✅: đồng ý |
| 38 | ❌ | ❌ | ❌: đồng ý ❌ |
| 39 | ✅ | ❓ | ✅: giữ ✅ (giả lập 30/11; Codex ❓) |
| 40 | ❌ | ❌ | ❌: đồng ý ❌ |
| 41 | ✅ | ❌ | **❌** (sửa sau bước 3). giả lập `f33`: luôn gọi `y.b(bên)`, nhưng `P.a(bên 0 ? 1 : 2, 30)` chỉ khi bên ≠ `Q` (bên trước, khởi −1) và `sqmb.g` ∉ {1, 9}, rồi `Q = bên`; thêm lượt cùng bên không có biển. Remake hiện biển mỗi lần vào trạng thái 7 |
| 42 | ✅ | ✅ | ✅: đồng ý |
| 43 | ❌ | ❌ | ❌: đồng ý ❌ |
| 44 | ❓ | ❓ | ❓: cả hai ❓ → ❌ **đã sửa** 03/12 (REA + giả lập `captures/evidence-extra-turn/s/`, [battle-screen](../battle-screen.md#còn-n-lượt)) |
| 45 | ✅ | ✅ | ✅: đồng ý |
| 46 | ❓ | ❓ | ❓: cả hai ❓ |
| 47 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓) |
| 48 | ✅ | ✅ | ✅: đồng ý |
| 49 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓: chờ `sqdg`) |
| 50 | ✅ | ✅ | ✅: đồng ý |
| 51 | ❓ | ❓ | ❓: cả hai ❓ |
| 52 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓: khung FX) |
| 53 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓: đoạn do kỹ năng) |
| 54 | ✅ | ❌ | **❌** (sửa sau bước 3). rất nhỏ: game `Math.round(F)` (nửa lên, `sqck.c` 0x97c5e4); remake `Math.Round` (làm tròn chẵn) ở `PieceMotion.cs:176`, chỉ khác đúng tại x,5 |
| 55 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: biên độ là số thực `min(14, v·0,25)` (giả lập `sqcm.b` 0x99a344: 14 → 3,5; 42 → 10,5); remake chia nguyên `v / 4` (3, 10) ở `PieceMotion.cs:137` |
| 56 | ✅ | ✅ | ✅: đồng ý |
| 57 | ✅ | ✅ | ✅: đồng ý |
| 58 | ❓ | ✅ | **✅** (sửa sau bước 3). hai `Math.max` (0x14f9c84 viên cũ, 0x14fc6f4 viên mới) cùng cập nhật một biến (`[x29−0x48]`, lưu tạm `[sp+0x14]`): N = max của cả hai, như remake |
| 59 | ✅ | ✅ | ✅: đồng ý |
| 60 | ✅ | ✅ | ✅: đồng ý |
| 61 | ❓ | ✅ | **✅** (sửa sau bước 3). hàm dựng `sqnc` gọi `d(0)` (jadx `sqnc.java:190`) |
| 62 | ✅ | ❌ | **❓** (sửa sau bước 3). chuỗi 20 → 10 → 0 đúng (a4 đặt `d(20)` ở 0x14b7a98/0x14b83ac khi một cờ boolean bật), nhưng `sqnc.a44` (nạp dữ liệu trận) vào thẳng `d(10)` khi `h`, `d(0)` khi không (0x15269b0/0x1526b5c); bàn tráo của server đi đường nào chưa chứng minh |
| 63 | ✅ | ❓ | ✅: giữ ✅: Codex ❓ về ảnh; clinit `sqh` 0x1dda3e4: `sqh.eW = sqc("mb_numbers", …, 196, true)` |
| 64 | ❓ | ❓ | ❓: cả hai ❓ |
| 65 | ❓ | ❓ | ❓: cả hai ❓ |
| 66 | ❓ | ❌ | **❌** (sửa sau bước 3). `c64` gọi `sqel.a(x, y, N − 1, "xN")` (giả lập); `sqel.a` đặt `c = 30 + 5·i` = 25 + 5N, `a_` tăng bán kính `b` từ 3 thêm 3 mỗi tick, tắt khi `b ≥ c`; bán kính vẽ = `b` (giả lập vẽ). N = 2: 11 tick tới 36. Remake 35·tuổi/12, 12 tick |
| 67 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ vì game đo bằng đồng hồ thật, chỉ khác khi khung hình bị treo |
| 68 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: hiện gợi ý (`sqdp.a` 0xac0e34) chỉ ghi `A`, `B`, `b = −1`, `c`, không đặt lại pha `d` (giả lập); remake đặt `_hintTick = 0` |
| 69 | ❌ | ❌ | ❌: đồng ý ❌ |
| 70 | ✅ | ❌ | ✅: giữ ✅ (25 tick khi `h` sai); trường hợp gửi ngay tính ở #71 |
| 71 | ❓ | ❌ | **❌** (sửa sau bước 3). giả lập `sqma.a(ZZ)` 0x12c9e74: gọi `sqh.a(z3, !h, z2, m, sqmb.g)`; giả lập `sqh.a` 0x6e3efc: trả true (gửi ngay `sqnh.j(o)`) khi (1, 0, 0, 1, g ≠ 1) tức z3 ∧ h ∧ ¬z2 ∧ m; đặt `b = 25` khi (1, 1, 0, 1, g ≠ 1) tức h còn sai. `h` chỉ được bật ở gói lượt `sqnc.a43` (0x1522f8c). Remake luôn chờ 25 |
| 72 | ✅ | ❌ | **❌** (sửa sau bước 3). nước quái đầu tiên game lướt từ `(k, l)` (khởi (5, 6) lưới viền) tới ô nguồn; remake `MobGlide` lần đầu đặt `_mobCell = from` nên không lướt (`BattleController.cs:209-212`) |
| 73 | ❓ | ❌ | **❌** (sửa sau bước 3). `sqma.a(ZZ)` gọi `sqmx.a(1, k, l)` ngay khi nhận lượt (giả lập: (1, 5, 6)), con trỏ đỏ hiện ở ô cũ từ đầu lượt; remake chỉ hiện khi bắt đầu lướt |
| 74 | ✅ | ❌ | ✅: giữ ✅; chỗ kéo chéo bằng nhau tính ở #75 |
| 75 | ❓ | ❌ | **❌** (sửa sau bước 3). `sqjg.b` 0xfdf434: d1 = cột − `k` (`sqnc.m()`), d2 = hàng − `l`; `|d1| > |d2|` → theo d1 (ngang), bằng nhau → theo d2 (dọc) (`cmp`/`b.le` 0xfe0a5c–0xfe0a60; `sqex.c(II)` ghi `A, B` = x, y nên `k` là cột). Remake bằng nhau → ngang (`BoardView.cs:321`) |
| 76 | ✅ | ✅ | ✅: đồng ý |
| 77 | ❓ | ❌ | ❓: giữ ❓: trạng thái 4 (`sqex.d` 0xbffd0c) vẽ 9215 (giả lập), chưa thấy nơi gọi; Codex nói mũi tên nhích 14/15 chưa kiểm được |
| 78 | ❓ | ❓ | ❓: cả hai ❓ |
| 79 | ✅ | ❓ | ✅: giữ ✅ (†; Codex ❓) |
| 80 | ✅ | ❓ | ✅: giữ ✅ (†; Codex ❓) |
| 81 | ✅ | ❓ | ✅: giữ ✅ (†; Codex ❓) |
| 82 | ✅ | ❓ | ✅: giữ ✅ (†; Codex ❓) |
| 83 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓) |
| 84 | ✅ | ✅ | ✅: đồng ý |
| 85 | ✅ | ❓ | ✅: giữ ✅ (giả lập; Codex ❓) |
| 86 | ✅ | ✅ | ✅: đồng ý |
| 87 | ❓ | ❓ | ❓: cả hai ❓ |
| 88 | ❌ | ❌ | ❌: đồng ý ❌ |
| 89 | ❌ | ❌ | ❌: đồng ý ❌ |
| 90 | ❌ | ❌ | ❌: đồng ý ❌ |
| 91 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ vì `sqcz.a` khởi 15 000, nhưng `sqnc.g(int)` 0x1535000 ghi `sqcz.a = p·1000` (giả lập 30 → 30 000), hàm dựng gọi `g(sqmb.p)` |
| 92 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓: chính sách server) |
| 93 | ✅ | ✅ | ✅: đồng ý |
| 94 | ❓ | ❌ | ❓: giữ ❓, sửa nội dung: ngưỡng là `sqcz.a` = thời gian lượt (xem #91), không phải 15 s; Codex ❌ dựa trên 15 000 |
| 95 | ✅ | ✅ | ✅: đồng ý |
| 96 | ❌ | ❌ | ❌: đồng ý ❌ |
| 97 | ✅ | ❌ | **❓** (sửa sau bước 3). trạng thái 9: `E = 30`, hết thì `E = sqmx.g(0)` = `sqdt.a(sqp)` (giả lập `a4`, trace 0x144465c), chỉ rời qua `d(19)` (E 15) từ `sqnc.b52` (0x1537330); remake cố định 51 + 15. Tổng thời gian chưa chứng minh bằng nhau |
| 98 | ❌ | ❌ | ❌: đồng ý ❌ |
| 99 | ✅ | ✅ | ✅: đồng ý |
| 100 | ✅ | ✅ | ✅: đồng ý |
| 101 | ✅ | ✅ | ✅: đồng ý |
| 102 | ❌ | ❌ | ❌: đồng ý ❌ |
| 103 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓: cao khung ngoài) |
| 104 | ✅ | ✅ | ✅: đồng ý |
| 105 | ❌ | ❌ | ❌: đồng ý ❌ |
| 106 | ❓ | ❌ | **❌** (sửa sau bước 3). giả lập `sqmx.a81` 0x1496d00: `g == 9` → báo "Kiểu quyết đấu: Không chơi Tuyệt Chiêu", không mở hộp; `g == 0` mở tiếp. Remake luôn mở |
| 107 | ❓ | ❓ | ❓: cả hai ❓ (Codex: lề nền 20/20/44/20 khớp, vị trí khung cuộn còn mở) |
| 108 | ✅ | ✅ | ✅: đồng ý |
| 109 | ✅ | ❌ | ✅: giữ ✅ phông; x và bề rộng dòng vẫn ❓: trước lời vẽ có `sub w24, w24, 5` (0x37a6304), Codex nói x = 0 và rộng 323, chưa kiểm được |
| 110 | ❌ | ❌ | ❌: đồng ý ❌ |
| 111 | ❓ | ❓ | ❓: cả hai ❓ |
| 112 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ chỉ khi có lề an toàn |
| 113 | ✅ | ❌ | **❌** (sửa sau bước 3). game làm tròn tới bội 5 và kẹp (giả lập `o.sqo.a2` 0x1cd8fcc: 52 → 50, 53 → 55, 58 → 60); chuỗi `sqeu.a7` 0x38affc8 `round` → `c(I)` 0x38b0f64 → `d(I)` 0x38b1ad4 → `a(v, q, r)`. Remake bước 10 (`HudSettingsSpec.cs:71`) |
| 114 | ✅ | ❓ | ✅: giữ ✅ (Codex ❓) |
| 115 | ✅ | ✅ | ✅: đồng ý |
| 116 | ❌ | ❌ | ❌: đồng ý ❌; Codex thêm: "Mặc định" chỉ đặt 3 thanh về 100, không đổi ô rung (khớp remake) |
| 117 | ❓ | ❌ | ❓: giữ ❓: Codex nói lề ngang 20 (remake 12), chưa kiểm được |
| 118 | ✅ | ✅ | ✅: đồng ý |
| 119 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: hai bên cùng công thức `max(100, min(600, W − 60))` ở game; remake cố định 600, chỉ lệch khi W < 660 |
| 120 | ❌ | ❌ | ❌: đồng ý ❌ |
| 121 | ❌ | ❌ | ❌: đồng ý ❌ |
| 122 | ❌ | ❌ | ❌: đồng ý ❌ |
| 123 | ✅ | ✅ | ✅: đồng ý |

### Tổng sau bước 3

- Codex: ✅ 33 · ❌ 61 · ❓ 29.
- Kết luận cuối khớp với Codex ở **79/123** dòng (trong đó 11 dòng cả hai cùng ❓); 62 dòng Codex khác kết luận của Claude
  trước phân xử, tất cả đã được phân xử ở bảng trên.
- **Kết luận cuối: ✅ 68 · ❌ 36 · ❓ 19** (thay cho bảng "Tổng" cũ ở trên).
- ❌: 5, 13, 14, 18, 19, 26, 32, 33, 38, 40, 41, 43, 54, 55, 66, 68, 69, 71, 72, 73, 75, 88, 89, 90, 96, 98, 102, 105, 106, 110, 113, 116, 119, 120, 121, 122.
- ❓: 7, 8, 20, 31, 35, 44, 46, 51, 62, 64, 65, 77, 78, 87, 94, 97, 107, 111, 117.

### ❓ đã giải (đợt tự kiểm trước khi có Codex)

Kịch bản giả lập: scratchpad `step3/` (`sqe2.py`, `d9.py`, `v68.py`, `a4.py`, `a4m.py`, `d15.py`, `a11.py`, `sqdp.py`, `c13.py`, `sqada1.py`, `sqef.py`, `c64.py`), dùng `checklist/board/emu/E.py`.

| # | Kết luận | Bằng chứng |
|---|---|---|
| 13 | ❌ Có ánh chớp khung: mỗi lần **đổi bên** lượt, `sqmx.f33` gọi `y.b(bên)` (0x13f6ea8); `com.mh.o.sqc.b` chỉ chạy lại khi bên khác bên cũ; 18 tick, α = 1,0,1,0,1,0,1,0,1,0,1,0,⅓,⅔,1,0,⅓,⅔ rồi 0; `e32` vẽ NinePatch tĩnh `sqmx.x` với α·`y.c()` (0x13f681c), `j37` đếm tick (0x1400054) | giả lập `sqc.b2` 0x1ca1538, `a3` 0x1ca1c34, `c5` 0x1ca25b4 |
| 18 | ❌ `bhud_panel_tall` (178×60) là `sql(…, 11, 63, 0, 0)` (chỉ cắt ngang, trên/dưới 0); `hud_panel` cũng 11/63/0/0, `hud_bar_trough` 9/9/0/0, `bhud_hp_fill_bonus1..4` 6/6/0/0. Remake `PanelSlice = 20` cả bốn cạnh | giả lập clinit `o.sqa` 0x1c9916c + clinit `com.mh.q.sqh` 0x1d65150 (tên ảnh) |
| 32 | ❌ `sqad.a()` 0x3682a64 đặt `q = sqmb.t()` = `sqdk.a1(w≠null, sqmb.x, sqmb.g)`: `g == 9` → 3 (chữ "Thoát", `sqdk.a2` ẩn mọi nút trừ 3002), không thì `x ? 2 : 1`. Remake luôn "Đầu hàng" | giả lập `sqmb.t18` 0x130f8bc, `sqdk.a1` 0x3816390, `b3`, `a2` |
| 40 | ❌ (một phần) Chiều dời **lên** (y giảm) như remake, nhưng độ dời = `f(ms) · sqd.b(u) · chữ thông báo`, `sqd.b(u) = kẹp(u/52; 0,8; 1,3)` (24 → 0,8; 48 → 0,923; 58 → 1,115). Remake dời đúng 12 đơn vị (`BannerRise = 1`) | giả lập `o.sqe.a1` 0x1cac800 (y vẽ = gốc − c(F)F·b(I)F·F1), `sqd.b23` 0x1ca9e68; F1 = `o.sqo.a(sqlr.g())` (`sqmx.a40` 0x1419210) |
| 43 | ❌ (có điều kiện) Hết trạng thái 0 (bàn rơi vào), `sqma.d()` 0x12db758: `sqnc.h` đúng → trạng thái 7; sai → `sqnh.C()`, trạng thái 15, `sqmx.q()` → `O.a(5, −1)` "Đang đợi đối thủ!" không tự tắt. Gói lượt `sqnc.a43` 0x1522558 tắt biển (`sqmx.r()`) và đặt `h = 1`. Remake `Waiting` rỗng, Fill → Idle | giả lập `a4` trạng thái 0 (`a4m.py`), `sqma.d15` (`d15.py`); trace `a43` |
| 69 | ❌ Gợi ý: bit 1 → `drawRegion` phép 6 (ROT270), lệch (−8, 0), neo 10 (PHẢI\|GIỮA); bit 2 → phép 5 (ROT90), (+8, 0), neo 6; bit 4 → phép 0, (0, −8), neo 33 (ĐÁY\|GIỮA); bit 8 → phép 3 (ROT180), (0, +8), neo 17. Ảnh `9241.png` chỉ **lên**, nên mũi tên game luôn chỉ theo hướng lệch. Remake xoay {0, −90, 180, 90} cho {phải, xuống, trái, lên} với lệch theo cùng hướng → mũi tên lệch 90° (nước sang phải: mũi tên nằm bên phải nhưng chỉ lên) | giả lập `sqdp.a2` 0xac0e34, `a_4` 0xac1768, `a1` 0xabfa00 (`sql.a(sqp,0,0,w,h,T,x,y,A)`) |
| 88 | ❌ Có âm riêng từng loại viên: `sqnc.a10` (mỗi đợt ăn) xoá `sqfq` (0x14da308), cộng loại/số viên `sqfq.a(II)` (0x14df234, 0x14e1980), rồi gọi `sqnc.a11(Z)` (0x14e8dcc): `i = sqfq.a()`, nếu `i ≥ 0` phát `sqfq.b(i)` (= tên trong bảng `sqfp.b()`) với cao độ `sqfq.c(i)`. Quy tắc chọn `i` chưa gỡ | giả lập `sqnc.a11` 0x14ea8b4 (`a11.py`), trace `sqfq.b5` 0xc774a8 |
| 90 | ❌ Cùng `a11`: nếu `sqfq.b() > 0` phát `board_combo` với tham số `b()` | như dòng 88 |
| 96 | ❌ `sqnc.v68` 0x15586e8: bên mới `j = 1 − K`; `sqjr.a(j,0).b()` → `E = 15`; không thì `E = 5` **chỉ khi đổi bên**; cùng bên (thêm lượt) không ghi `E`, `E` còn 0 (trạng thái 15 chạy hết `E` mới gọi `w()`) → tick sau sang 8. Remake luôn chờ 5 | giả lập `v68.py` (8 tổ hợp j/K/b), `a4.py` (trạng thái 7: `E > 0` → `E−1`, `E ≤ 0` → `d(8)`) |
| 98 | ❌ "Tự chơi" là công tắc một chiều: `sqad.a1(3000)` khi `com.mh.a.sqa.c()` → `sqa.h()` + thông báo "Bạn tự đánh tiếp trận này." (0x3681e28); `sqa.h()` 0x19b2d00 đặt `sqa.i = 1`, gửi `sqnh.d(sqd.b(2))`, `sqb.i()`; `sqa.c()` = `g && !i` nên ô trở lại "Kỹ năng". Remake bật/tắt qua lại, chỉ báo khi **bật**, ô giữ "Tự chơi" | giả lập `sqada1.py`, `sqa.h17`, `sqa.c4` |
| 110 | ❌ Game không đóng túi khi dùng (`sqm.d7` chỉ gọi listener); vào trạng thái 15 hay 9 thì `sqv.hide`, `sqm.hide` với **mọi** `sqmb.g` (g = 1 chỉ bỏ `cz.d()`/`mx.m()`). Remake đóng ngay khi dùng (`BagDialog.cs:75`) và không ẩn hộp ở trạng thái 15 | giả lập `sqnc.d9(15)`, `d9(9)` |
| 116 | ❌ (phần mặc định) `crit_vibrate` đọc bằng `sqlr.g54` = `"on".equals(v)` → **mặc định tắt** (âm thanh dùng `h55` = `!"off".equals`, mặc định bật). Remake `HudPrefs.cs:74` mặc định "on". Nút "Mặc định" (`sqah.touchUp`) chưa đọc | giả lập `sqlr.m41` 0x12a983c, `g54` 0x12af814, `l42` 0x12aa350 |
| 120 | ❌ `setPosition(round(…), (float) sqbq.c())` (0x29bf0b8), `sqbq.c()` = `sqag.a(sqo.g, 30)` = 30 khi ngang → mép dưới hộp cách đáy 30 (scene2d y lên). Remake đặt giữa màn | giả lập `sqbq.c6` 0x29c21e4, `sqag.a1` 0x36a2158 |

Còn ❓ nhưng đã thu hẹp:

| # | Đã chứng minh | Địa chỉ tiếp theo |
|---|---|---|
| 20 | `o.sqa.a3(sql, x, y, w, k)` 0x1c93e48: `k' = kẹp(k, 0, 4)`, vẽ `f[k'−1]` đủ 177×12 rồi `f[k']` rộng `w` (lớp `bhud_hp_fill_bonus1..4`); `f[0]` rỗng nên chỉ dùng khi `k ≥ 2` | Ai truyền `k` trong `o.sqa.a1` 0x1c8c2b8 |
| 31 | Bảng `q` như dòng 32: `q = 2` khi `sqmb.x`, `1` khi không | Nơi ghi `sqmb.x` (trong `sqmb/sqma/sqnc/sqh/sqmx` chỉ có `sqmb.B24` 0x1316f78) |
| 35 | `sqmb.b()` 0x12f04a8 trả boolean tĩnh `sqmb.q` | Nơi ghi `sqmb.q` ngoài `sqmb.B24` 0x1317130 |
| 44 | `v68` khi `G == 0` bỏ qua `sqmx.c(II)`; `F[0..20]` xoá ở mọi nhánh; `G` = tổng `flags[1]`, `I` bật ở mọi gói lượt (03/12) | Xong ([battle-screen](../battle-screen.md#còn-n-lượt)) |
| 65 | `sqmx.c64(N, hàng, cột, dọc, ngang)` 0x1451078: `x = bx + 42·(cột + ⌊ngang/2⌋) − 84 − (ngang lẻ ? 6 : 21)`, `y = by + 42·(hàng + ⌊dọc/2⌋) − 84 − (dọc lẻ ? 7 : 21)`, gọi `sqel.a(x, y, 2, "x"+N)` | Neo chữ trong `sqel` 0xbc1d88; đối số từ `sqnc.a10` 0x14e3050 |
| 87 | `sqke` chỉ được tạo trong `sqef` (dùng bởi `sqmx.k72`, gọi từ bộ chia kỹ năng `sqmx.a74`) và lớp kỹ năng `sqnt/sqnu/sqoi`; `sqef.a1` 0xb8b260: 6 nổ lưới 2×3 quanh điểm, chờ `25 + rand(6)`. Không thấy nổ trong đường ăn viên → nổ 9201 mỗi ô Kiếm lửa của remake chưa có căn cứ | Mã kỹ năng nào trong `a74` gọi `k(int)` (0x146dbd8, 0x1470ad8, 0x1471884) |
| 94 | `sqma.c13` 0x12d0b48: `j == 0 && !A && sqcz.e() && sqmb.g == 0` → `d(15)`; `sqcz.e()` = `now − c ≥ sqcz.a`, `sqcz.a` khởi 15000 ở clinit 0xa0db98 nhưng `sqnc.g(int)` 0x1535000 ghi lại `sqcz.a = p·1000` (thời gian lượt, giả lập 30 → 30000) ngay trong hàm dựng `sqnc`, nên mốc là **hết giờ lượt**, không phải 15 s (sửa sau bước 3); `sqcz.f()` = mốc 10 000 ms của gợi ý | Giá trị `sqmb.g` (byte loại trận, `sqmb.a20` 0x13131c0) ở trận đánh quái |


### ❓ và ✅ đổi kết luận trong đợt này (có Codex)

| # | Kết luận | Bằng chứng |
|---|---|---|
| 5 | ❓ → ❌ | `sqo.a6` 0x25b5e28: `mul x8, x23, x8; sdiv x8, x8, x22` (0x25b9120–0x25b9124) → W = ⌊500·722/367⌋ = 983. `ExtendViewport.update` (Java, jadx): fit 0,734, round(983·0,734) = 722 = bề rộng màn nên không kéo dài, thế giới giữ 983. Remake `BattleUi.cs:24` `RoundToInt` → 984 (bàn lệch 1 đơn vị) |
| 58 | ❓ → ✅ | hai `Math.max` ở 0x14f9c84 và 0x14fc6f4 đọc/ghi cùng `[x29−0x48]` (giữa hai vòng lưu ở `[sp+0x14]`) |
| 61 | ❓ → ✅ | jadx `sqnc.java:190`: hàm dựng gọi `d(0)` |
| 66 | ❓ → ❌ | giả lập `sqmx.c64` (thêm móc `StringBuilder`): `sqel.a(36, 35, N − 1, "xN")`; giả lập `sqel.a2`: `c = 30 + 5·i`; `sqel.a_4`: `b` 3 → +3 mỗi lần, `d = 0` khi `b ≥ c`; giả lập vẽ `sqel.a_3`: y = B + b·sin/16384 → bán kính vẽ = `b` |
| 71 | ❓ → ❌ | giả lập `sqma.a8` (16 tổ hợp z2/z3/h/m): `sqh.a(z3, !h, z2, m, sqmb.g)`; giả lập `sqh.a2` (64 tổ hợp): true chỉ ở (1, 0, 0, 1, i ≠ 1), `b = 25` chỉ ở (1, 1, 0, 1, i ≠ 1); true → `sqnh.j(o)` (gửi xin nước). `h = 1` chỉ ở `sqnc.a43` 0x1522f8c; `a(ZZ)` được gọi từ `a44` (0x152669c) và `e61` (0x154e698) |
| 73 | ❓ → ❌ | cùng giả lập `sqma.a8`: `sqmx.a(1, 5, 6)` (con trỏ bên 1 ở `(k, l)`) trước khi xin nước |
| 75 | ❓ → ❌ | r2 `sqjg.b`: `subs w26, w8, w26` (cột − `k`), `sub w22, w22, w23` (hàng − `l`), `abs` hai lần, `cmp w8, w9; b.le` 0xfe0a5c; giả lập `sqex.c(3, 7)` ghi `A = 3, B = 7` (A là x) |
| 106 | ❓ → ❌ | giả lập `sqmx.a81` với `sqmb.g` 0 và 9 |
| 19, 26, 33, 41, 54, 55, 68, 72, 113, 119 | ✅ → ❌ | xem cột Phân xử ở bảng trên (giả lập `o.sqh.a`, r2 `sqcz.a_`, trace `sqad.draw`/`a10`, giả lập `f33`, trace `sqck.c`, giả lập `sqcm.b`, giả lập `sqdp.a`, đọc `BattleController.cs:209-212`, giả lập `o.sqo.a2`, công thức chung) |
| 62, 97 | ✅ → ❓ | xem cột Phân xử |

### Danh sách ❌ cuối, sẵn để sửa (remake file:line → binary, địa chỉ)

Đường dẫn tính từ `games/Assets/Games/`. Toạ độ J2ME y xuống trừ khi ghi "y lên". Thứ tự: dễ thấy trước.

1. **#122** `Runtime/UI/Screens/Battle/BattleScreen.cs:124` (gửi chat chỉ gọi `_source.Say`) → hiện bong bóng chữ `sqch` trên người mình:
   `sqmx.a1` gọi `sqnh.k(text)` rồi `S.a(text, I)` (0x13cb604, 0x13cb71c); `sqmx.a40` vẽ `S` (0x1427338).
2. **#41** `Core/Battle/Rules/BattleFlow.cs:419-425` (biển mỗi lần vào trạng thái 7) → chỉ hiện biển khi **đổi bên** (bên ≠ `Q`, `Q` khởi −1) và
   `sqmb.g` ∉ {1, 9}; thêm lượt cùng bên không hiện biển (`sqmx.f33` 0x13f6ad8, giả lập).
3. **#26** `Core/Battle/Presentation/BattleFx.cs:116` (`Math.Round(ms/1000)`) → **làm tròn lên** ⌈ms/1000⌉ (`sqcz.a_` 0xa0d13c–0xa0d28c); ngưỡng đỏ
   `< 6` áp vào số đã làm tròn lên.
4. **#105** `Runtime/UI/Screens/Battle/SkillDialog.cs:63-64` → thêm dòng mô tả cấp hiện tại `sqnq.e` (`sqv.d7` gọi `sqex.a(sqoo.b, sqol.b(sqnq.d),
   sqnq.e)`, 0x288f8d0).
5. **#71** `Core/Battle/Rules/BattleFlow.cs:310` (luôn chờ 25) → khi nhận lượt: nếu z3 ∧ `h` ∧ ¬z2 ∧ `m` ∧ `sqmb.g` ≠ 1 thì xin nước (`c2s/14`) **ngay**;
   chờ 25 tick chỉ khi `h` còn sai (`sqma.a(ZZ)` 0x12c9e74 → `sqh.a(z3, !h, z2, m, g)` 0x6e3efc; `h` bật ở `sqnc.a43` 0x1522f8c).
6. **#73, #72** `Runtime/UI/Screens/Battle/BattleController.cs:207-212` → khi nhận lượt quái, hiện ngay con trỏ đỏ ở `(k, l)` (khởi (5, 6) lưới
   viền 2, tức hàng/cột 3, 4 trên bàn) bằng `sqmx.a(1, k, l)`; nước đầu tiên lướt từ `(k, l)` tới ô nguồn (không đặt `_mobCell = from`).
7. **#102** `Core/Battle/Rules/BattleFlow.cs:431-434` (trạng thái 9) → ẩn hộp Kỹ năng và Túi đồ (`sqnc.d9(9)` gọi `sqmx.h.hide`, `sqmx.i.hide`).
8. **#110** `Runtime/UI/Screens/Battle/BagDialog.cs:75` (đóng khi dùng) → không đóng khi dùng (`sqm.d7` 0x285d538 chỉ gọi listener); vào trạng
   thái 15 (mọi `sqmb.g`) và 9 thì ẩn cả hai hộp (`sqnc.d9`).
9. **#33, #98** `Runtime/UI/Screens/Battle/ButtonBar.cs:23` (chốt `_auto`) và `BattleScreen.cs:149-155` (bật/tắt) → bấm "Tự chơi" gọi `sqa.h()`
   (`sqa.i = 1`, gửi `sqnh.d(sqd.b(2))`, `sqb.i()`, 0x19b2d00) và báo "Bạn tự đánh tiếp trận này." (0x3681e28); ô vẽ lại mỗi khung theo
   `sqa.c() = g && !i` (`sqad.draw` → `a10` 0x368f8e4), nên trở lại "Kỹ năng".
10. **#121** `Runtime/UI/Screens/Battle/ChatDialog.cs` → `Stage.setKeyboardFocus(ô nhập)` ngay khi mở (0x29bf858).
11. **#120** `Runtime/UI/Screens/Battle/ChatDialog.cs:23` (giữa màn) → mép dưới hộp cách đáy 30 (scene2d y lên): `setPosition(…, sqbq.c())`
    0x29bf0b8, `sqbq.c()` = `sqag.a(sqo.g, 30)` = 30 khi chơi ngang.
12. **#69** `Runtime/UI/Screens/Battle/BoardView.cs:283-292` (góc {0, −90, 180, 90}) → bit 1: phép 6, lệch (−8, 0), neo 10; bit 2: phép 5,
    (+8, 0), neo 6; bit 4: phép 0, (0, −8), neo 33; bit 8: phép 3, (0, +8), neo 17; ảnh 9241 chỉ lên (`sqdp.a1` 0xabfa00, `a_4` 0xac1768).
13. **#75** `Runtime/UI/Screens/Battle/BoardView.cs:321` (bằng nhau → ngang) → `|Δcột| > |Δhàng|` thì ngang, còn lại (kể cả bằng nhau) dọc
    (`sqjg.b` `cmp`/`b.le` 0xfe0a5c–0xfe0a60).
14. **#43** `Runtime/UI/Screens/Battle/BattleController.cs:217` (`Waiting` rỗng) → hết trạng thái 0 mà `sqnc.h` sai: `sqnh.C()`, trạng thái 15,
    `sqmx.q()` → `O.a(5, −1)` "Đang đợi đối thủ!" (`sqma.d15` 0x12db758, `sqmx.q87` 0x149b10c); tắt khi gói lượt `sqnc.a43` gọi `sqmx.r()`
    (0x1522e08).
15. **#88, #89, #90** `Core/Battle/Rules/BattleFlow.cs` (đợt ăn không phát âm) → mỗi đợt `sqnc.a10` gọi `sqnc.a11(Z)` (0x14e8dcc → 0x14ea8b4): âm loại
    viên `sqfq.b(i)` cao độ `sqfq.c(i)` khi `i = sqfq.a() ≥ 0`; `board_combo` khi `sqfq.b() > 0`; `board_upgrade` khi `Z`. Quy tắc chọn trong
    `sqfq` (`a4` 0xc75818, `c6` 0xc77b98, `b7` 0xc78410) chưa gỡ.
16. **#13** `Runtime/UI/Screens/Battle/BoardView.cs` (khung) → lớp chớp `mb_board_frame_flash`/`_red_flash` khi đổi bên: 18 tick, α
    1,0,1,0,1,0,1,0,1,0,1,0,⅓,⅔,1,0,⅓,⅔ (`com.mh.o.sqc` 0x1ca1538/0x1ca25b4; `sqmx.f33` 0x13f6ea8, `e32` 0x13f681c).
17. **#96** `Core/Battle/Rules/BattleFlowSpec.cs:15`, `Core/Battle/Rules/BattleFlow.cs:424` (luôn 5) → `E = 5` chỉ khi đổi bên; cùng bên không ghi `E`
    (`sqnc.v68` 0x155eec0/0x155eee0).
18. **#66** `Runtime/UI/Screens/Battle/EffectsLayer.cs:98-101`, `:199-205` (35·tuổi/12, 12 tick) → bán kính bắt đầu 3, +3 mỗi tick, tắt khi
    ≥ 25 + 5N (`sqmx.c64` 0x1451078 → `sqel.a(x, y, N − 1, …)` 0xbc10ac, `sqel.a_` 0xbc3940).
19. **#113** `Runtime/UI/Specs/HudSettingsSpec.cs:71` `Step = 10`, `BattleSettingsPanel.cs:125` → làm tròn tới **bội 5** rồi kẹp (`o.sqo.a2`
    0x1cd8fcc; `sqeu.a7` 0x38affc8 → `c(I)` 0x38b0f64 → `d(I)` 0x38b1ad4).
20. **#106** `Runtime/UI/Screens/Battle/BattleScreen.cs:140` (mở hộp Kỹ năng) → khi `sqmb.g == 9` chỉ báo "Kiểu quyết đấu: Không chơi Tuyệt
    Chiêu", không mở (`sqmx.a81` 0x1496d00).
21. **#32** `Runtime/UI/Screens/Battle/BattleStage.cs:61` (`SetLeave(false)`) → khi `sqmb.g == 9`: `q = 3`, chữ "Thoát", chỉ hiện nút 3002
    (`sqdk.a1` 0x3816390, `sqdk.a2` 0x3816554, `sqdk.b3` 0x38166d8).
22. **#40** `Runtime/UI/Screens/Battle/TurnBannerView.cs:131` (`Shift · 1`) → `Shift · kẹp(u/52; 0,8; 1,3) · Chữ thông báo` (`o.sqe.a1` 0x1cac800,
    `o.sqd.b23` 0x1ca9e68).
23. **#18** `Runtime/UI/Specs/BattleViewSpec.cs:73` (`PanelSlice = 20`) → lề `bhud_panel_tall` (11, 63, 0, 0) (clinit `o.sqa` 0x1c9916c).
24. **#116** `Runtime/UI/Screens/World/Hud/HudPrefs.cs:74` (mặc định "on") → mặc định **tắt** (`sqlr.g54` = `"on".equals`, 0x12af814).
25. **#14** `Runtime/UI/Screens/Battle/BattleStage.cs:55-58` (số trước đồng hồ) → đồng hồ, rồi bong bóng chat, rồi số nổi, rồi banner
    (`sqmx.a40` 0x1426e1c, 0x1427338, 0x14277a4, 0x14286dc).
26. **#68** `Runtime/UI/Screens/Battle/BoardView.cs:235` (`_hintTick = 0` khi hiện) → không đặt lại pha khi hiện gợi ý (`sqdp.a` 0xac0e34).
27. **#55** `Core/Battle/Presentation/PieceMotion.cs:137` (`_velocity / BounceDivisor`, số nguyên) → biên độ số thực `min(14, v·0,25)` (`sqcm.b` 0x99a344).
28. **#5** `Runtime/UI/Screens/Battle/BattleUi.cs:24` (`RoundToInt`) → `W = ⌊500·rộng/cao⌋` (chia nguyên, `sqo.a6` 0x25b9120–0x25b9124):
    983 ở 722 × 367.
29. **#19** `Runtime/UI/Screens/Battle/SidePanelView.cs:104-105` → `0` khi hp ≤ 0 hoặc max ≤ 0, còn lại `max(12, min(177, ⌊177·min(hp, max)/max⌋))`
    (`o.sqh.a(hp, max, 177, 12)` 0x1cbdaf0).
30. **#119** `Runtime/UI/Specs/BattleUiSpec.cs:50` (600) → `max(100, min(600, W − 60))` (`sqau.a(F)F`).
31. **#38** `Runtime/UI/Screens/Battle/TurnBannerView.cs:44-52` (dốc liền) → mép dải đen theo bậc 2 đơn vị (0x1cb6fe0).
32. **#54** `Core/Battle/Presentation/PieceMotion.cs:176` (`Math.Round`) → làm tròn nửa lên như Java `Math.round(F)` (`sqck.c` 0x97c5e4).

## Sửa (bước 4)

Ngày 01/12, trong cây `integ-gameplay` (chưa commit). Gốc đường dẫn `games/Assets/Games/`. Giả lập thêm trong scratchpad `fix03emu/`
(`chat1.py`, `y35.py`, `fk.py`, `ch2.py`, `ch3.py`, `ch6.py`, `e32.py`, `sqc.py`, `band.py`, `dp.py`, `rot3.py`). Test mới:
`Tests/EditMode/BattleBoardFix03Tests.cs` (20 test); cả bộ EditMode 411/411 đạt; sửa `BattleFlowTests` (gói lượt), `BattleMathTests` (đồng hồ làm tròn lên), một dòng
`SkillSelectTests` (gọi `OnTurn` sau `Begin`). Ảnh: `Editor/UiMock.BattleBoard.cs` + `Dev/Board03Poses.cs` (cảnh `b03-*`).

1. **#122** Bong bóng chat trận: `Core/Battle/Presentation/BoardFx.cs` `BattleBubble`, `Runtime/UI/Screens/Battle/BattleBubbleView.cs`,
   `BattleLayoutSpec.Bubble`, `BattleUiSpec.Bubble`; `BattleScreen.Say` gửi rồi hiện bong bóng bên 0; lớp vẽ đồng hồ → bong bóng → số →
   banner (`BattleStage`). Số đọc lại bằng giả lập (`sqmx.a1`, `y35`, `sqch.a1`, `a_3`, `sqkn.a0/a1`), chi tiết ở
   [battle-ui](../battle-ui.md#bong-bóng-chat-commhsqch). **Khác đề bài** (đề lấy từ dòng 08 #26–#35): rộng không phải 200 mà
   `e = (h.x + h.w − i.x)/2` (200 là `sqkn` bản đồ); khung vẽ trước hết bằng `bubble_chat` lề 10 / đuôi `bubble_chat_tail`
   (`sqkn.a0` trả true khi ảnh đã nạp), `ui/chat_bubble*.png` chỉ là nhánh thiếu ảnh nên remake không dựng nhánh đó; trận **không có hàng
   đợi** (một `sqmx.S`, câu mới thay câu cũ; hàng đợi 5 là `sqkq` bản đồ). Gói xuống dòng `e − 12`, cao `dòng × 20 + 12`, chữ đen, 100 tick
   không mờ đúng như đề.
2. **#41** `BattlePacing.TurnBanner(changed, kind)`; `BattleController.ShowTurn` chỉ hiện biển khi đổi bên và `Kind ∉ {1, 9}`
   (`BattleFlowSpec.NoBannerKinds`).
3. **#26** `BattleClock.Seconds` = ⌈ms/1000⌉; đỏ áp vào số đã làm tròn lên.
4. **#71** `BattleFlow.TakeTurn`: lượt quái xin nước ngay khi đã có gói lượt (`TurnNotice.Seen`), chỉ chờ 25 khi chưa có (nghĩa `z2`, `z3`, `m`
   của `sqh.a` chưa gỡ: coi là đúng).
5. **#72, #73** `BoardView.LastCell` (khởi `Cursor.StartCell` = hàng 4 cột 3), `MobTurn()` hiện con trỏ đỏ ở ô cũ khi vào lượt quái
   (`BattleController.ShowTurn`), `Glide(bên, đích)` lướt từ ô cũ; bỏ `_mobCell`.
6. **#43** `BattleFlow`: lượt chỉ tới từ `OnTurn` (gói lượt); hết Fill mà chưa có thì `Waiting(true)` → `BattleController` hiện
   "Đang đợi đối thủ!" (`txt_waiting`, không tự tắt); `OnTurn` gọi `Waiting(false)`. Bỏ hai lời gọi `Waiting` cũ ở trạng thái Swap.
7. **#96** `BattlePacing.TurnWait`: quái 15, mình 5 chỉ khi đổi bên, thêm lượt cùng bên 0.
8. **#110** `BagDialog`: chạm lần hai chỉ gọi `use`; `BattleFlow.Entered` → `BattleController.DialogsHidden` khi vào Idle (15) hoặc End (9)
   → `BattleScreen.ClosePick`.
9. **#33, #98** `ButtonBar.SetAuto`, `BattleScreen.StopAuto`: trận mở tự đánh theo `BattleStart.AutoFight`; bấm "Tự chơi" tắt một chiều,
   ô về "Kỹ năng", báo "Bạn tự đánh tiếp trận này." (phần mạng `sqnh.d(sqd.b(2))`, `sqb.i()` bỏ qua: không có mã mạng).
10. **#121, #120, #119** `ChatDialog`: rộng `BattleGeometry.ChatWidth(W)`, neo đáy cách đáy 30, focus ô nhập khi mở. (Hàm dùng chung với
    `AddPointWindow`.)
11. **#69, #68** `BoardView.PlaceHint` vẽ khung động tác 0 bước 0 của 9241 qua `DrawRegion.Place` (phép 5/3/6/0, neo 6/17/10/33 cho
    phải/xuống/trái/lên, lệch ±8/9, neo tính bằng `w × h` chưa xoay như `sql.a47`); không đặt lại pha khi hiện gợi ý.
12. **#75** `BoardView.Drag`: `|Δcột| > |Δhàng|` mới ngang, bằng nhau thì dọc.
13. **#13** `BoardFlash`, `BoardView` thêm `mb_board_frame_flash` / `mb_board_frame_red_flash` (thêm vào `BattleArt.asset`), chớp 18 tick
    từ đầu trận và mỗi lần đổi bên; α = 1 bỏ khung thường.
14. **#66** `ComboStars`: bán kính 3 + 3·tuổi, tắt khi ≥ 30 + 5(N − 1).
15. **#113** `BattleGeometry.SliderValue` (bội 5 rồi kẹp) cho kéo/chạm rãnh của `BattleSettingsPanel`.
16. **#32** `ButtonBar.SetKind`: kiểu 9 ẩn nút 0, 1, chữ nút 2 "Thoát".
17. **#40** `BattleGeometry.ShiftScale` (`kẹp(u/52; 0,8; 1,3)`) × "Chữ thông báo" nhân vào độ dời; bỏ `BattleViewSpec.Open.BannerRise`.
18. **#38** `BannerBand.Columns`: dải đen vẽ bằng cột 2 đơn vị như `o.sqe.a6` (giả lập `band.py`), thay ảnh dốc liền.
19. **#18** `BattleViewSpec.Side.PanelSlice` = (11, 63, 0, 0) (NinePatch riêng trong `SidePanelView`); bỏ `Open.PanelSlice`.
20. **#116** `HudPrefs.CritVibrate` mặc định tắt.
21. **#14** thứ tự đồng hồ → bong bóng → số → banner (`BattleStage`; số sau đồng hồ đã có từ khu 04).
22. **#55** biên độ nảy số thực `v·0,25` (`BattleBoardSpec.BounceGain`).
23. **#19** `BattleGeometry.HpWidth`.
24. **#54** `BattleGeometry.Round` (nửa lên) thay `Math.Round` ở `PieceMotion`, `BattleFx`, `EffectsLayer`, `BattleGeometry.Cell`.

Không sửa:

- **#5** đã do khu 02 sửa (`BattleUi.cs` `Bu.StageSize` chia nguyên, #34 của 02); không đụng lại.
- **#88, #90** quy tắc chọn âm trong `sqfq` (`a4` 0xc75818, `c6`, `b7`) cần bảng `sqfp` (clinit `LinkedHashMap`): chưa gỡ, giữ ❓.
- **#89** `board_upgrade`: `Z` của `sqnc.a11(Z)` = 1 ở hai nhánh nâng cấp viên trong `a10` (sau `baload` bảng tĩnh `c` / `b` theo
  `sqkt.f`, 0x14e62d0, 0x14e7a28), nhưng remake chưa mô phỏng viên lên cấp (`Wave` không có thông tin nâng cấp) nên không có chỗ phát.
- **#102, #105, #106** khu 05 đã sửa.
- Cảnh mock `battle-bag-use` hỏng từ trước (cả lượt chạy của khu 05: "Không thấy ô 0"), không do khu này.


<a id="sửa-sau-xác-minh-hai-bên"></a>

## Sửa sau xác minh hai bên

Theo mục "Cần sửa" của `docs/app/checklist/verify-01-02-03-05.md` (cây chính, chưa commit). Test: `Tests/EditMode/VerifyFix0105Tests.cs`, `BattleBoardFix03Tests`. Ảnh: `captures/evidence-fixv/`
(`*-battle-turn.png`, `*-battle-turnshift.png` biển đang mờ và dời lên, ở 2307 × 1080, 1920 × 1080, 1400 × 700, 722 × 367).

- **#75 kéo chéo**: bằng nhau thì ngang; dọc chỉ khi `|dr| > |dc|` (`BoardView.DragMove`). [battle-screen](../battle-screen.md#máy-trạng-thái-sqnc)
- **#40 dời biển**: một hệ số cho cỡ ảnh và dời: Lượt của bạn / đối thủ `kẹp(u/52; 0,6; 1,3)`, biển khác `kẹp(u/52; 0,8; 1,3)`, nhân thanh
  "Chữ thông báo" (`BattleGeometry.BannerFactor`; `TurnBannerView.Move` nhận ô và hệ số chữ).
- **#68 pha mũi tên gợi ý**: chỉ tăng khi đang hiện.
- **#72 bước lướt con trỏ quái**: `GlideMin` 2 → 1; `StartCell` giữ (hàng 4, cột 3).
- **#98 bấm Tự chơi**: gửi thêm `IBattleSource.StopAuto(2, 2)` = `c2s/1276 [2][2]` (`BattleFlowSpec.AutoStop`); mock ghi
  `OfflineBattleSource.AutoStop`, chưa có mã mạng.
- **#26 đồng hồ**: thời gian còn âm thì giữ số đã hiện (`BattleClock.Shown`); `BattleController` đưa `BattleFlow.TurnRemainingMs` (không kẹp 0).
- Chờ Codex: #71.

<a id="sửa-sau-xác-minh-lần-2"></a>

## Sửa sau xác minh lần 2

Theo mục "Cần sửa" của `docs/app/checklist/verify2-01-02-03-05.md`. Test: `Tests/EditMode/VerifyFixV2Tests.cs`, `BattleFlowTests`.

- **#98 bấm Tự chơi**: sau `StopAuto(2, 2)`, `BattleScreen.StopAuto` gọi `MapAutoFarm.Stop()` như `sqb.i()` → `sqb.j()` (0x19ba818):
  quái mục tiêu `G` = null (`TargetMob` −1), `Q` = null, `b(0)` (`Phase` 0). **Còn mở:** `sqb.m()`, `com.mh.b.sqa.e()`, nghĩa của `Q`
  (String) và trường mà `b(int)` ghi; remake chưa có tự đánh bản đồ nên chưa ai đọc `MapAutoFarm`.
- **#71 `c2s/14`**: `OnTurn` đặt `TurnNotice.First` ở gói lượt đầu (`Seen` các gói sau) và xoá `MobDelay`; `TakeTurn` lượt quái đặt
  `MobDelay = 25` chỉ khi `TurnNotice.First`, các lượt sau gọi `RequestMobMove` ngay (`sqma.a8` 0x12c9e74 lưu `h` trước `super.a(ZZ)`,
  `sqh.a2` 0x6e3efc). Test `BattleFlowTests` lượt quái đầu sửa theo: chờ 25 tick.

## Sửa sau xác minh lần 3

Theo mục "Cần sửa" của `docs/app/checklist/verify3-01-02-03-05.md` (cây chính, chưa commit; bằng chứng `captures/evidence-verify3-0105/`).
Giả lập lại trước khi sửa: `captures/evidence-fixv3/s/` (kịch bản và `.out`), trace JNI `captures/evidence-fixv3/jo/`. Test:
`Tests/EditMode/VerifyFixV3Tests.cs`; EditMode 500/500 (trước 491), `captures/evidence-fixv3/editmode-r3.xml`.

- **#98 bấm Tự chơi**, giả lập lại: `sqa.c()` 0x19ad780 chỉ đúng khi g = 1, i = 0; `sqa.h()` khi `c()` sai không làm gì (`fix98.out`).
  - Cổng: `BattleScreen.StopAuto` chỉ chạy khi `BattleFlow.AutoActive` = `Auto && !AutoStopped` (thay cho `ButtonBar.AutoOn`).
  - Cờ dừng trong trận: `BattleController.StopAutoThisBattle()` → `BattleFlow.AutoStopped = true`, `AutoDelay = 0`; `Auto` (`g`) giữ nguyên,
    bỏ `SetAuto(false)`. `BattleFlow.Begin` đặt lại `AutoStopped = false` (`sqa.a(Z)` của `sqpv.k`). Nước tự chơi cũng tắt: `sqma.c13`
    0x12d0b48 chỉ gọi `q()` khi `sqa.c()` (giả lập `c13d.out`: c = 1, x = 0 → `q()`; c = 0 → không), nên `BattleFlow` chỉ hẹn `AutoDelay`
    khi `AutoActive` (`Change(Input)`, `SetAuto`).
  - `MapAutoFarm.Stop(nowMs)`: `I = nowMs` (`GameClock.UtcNowMs`). **Không thêm `S = 0`**: `sqb.b(n)` 0x19ceba4 chỉ ghi `C = n` và
    `I = now`, không ghi `S` (`sqbb.py`, n = 0, 1, 2; kịch bản `stopauto2.py` của bên mù cũng không có `S`); `C` là `Phase` đã về 0.
  - Nhả phím 95 và tắt đi đường: `sqb.m()` 0x19cdf04 khi `L` gọi `sqir.e_(95)` rồi `L = false` (`sqbm.out`); `com.mh.b.sqa.e()` chỉ khi
    `b()`. Remake chưa có các hệ đó, thêm móc `MapAutoFarm.HoldingKey`, `KeyUp` (nhận `BattleFlowSpec.AutoStop.HeldKey` = 95),
    `PathWalking`, `StopPathWalk`; chưa nối.
  - Thông báo "Bạn tự đánh tiếp trận này." **giữ**: có trong binary, do `sqad.a1(3000)` hiện sau `sqa.h()` (`ad_a1.out`:
    `com.g.o.sqr.a("Bạn tự đánh tiếp trận này.")`), không phải `sqa.h()`.
  - Gói `c2s/1276 [2][2]` giữ nguyên. [battle-screen](../battle-screen.md#nút-trong-trận-comgtsqad).
