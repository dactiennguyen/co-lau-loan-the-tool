# Checklist 09: bố cục tab Kỹ năng (Bản thân → Kỹ năng), chỉ đọc

Ngày 01/12. So bản remake trong worktree tích hợp `.claude/worktrees/integ` (`games/Assets/Games/…`) với binary game 1.1.2
(`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx `captures/apk-1.1.2-vc9/jadx`). Bước này chỉ đọc và ghi lại, **không sửa mã**.
Hành vi nâng cấp (luật, câu báo, gói `c2s/1191`) đã chứng minh ở [05](05-skill-select-logic.md); tài liệu này lo **bố cục** và hai
hành vi còn mở (cây nào được xin, chạm hai lần).

## Cách làm

- **Giả lập** (`giả lập`): chạy hàm native trong bộ giả lập unicorn `.claude/skills/mock-ui/scripts/jni/emu/`, lớp con `EmuX`
  (thêm `bastore/baload/create_array_value`, `Math.round`). Bộ giả lập chỉ truyền tham số qua thanh ghi, nên hàm có hơn 6 tham số
  (`sqm.a3`, `sqm.a1`) được gọi bằng kịch bản tự đặt tham số thứ 7 lên ngăn xếp (`t_a3.py`, `t_a8.py`). Các kịch bản nằm trong
  scratchpad `a09/` (`t_*.py`), không đưa lên git.
- **trace**: `scripts/jni/trace.sh` liệt kê lệnh gọi JNI; **r2** đọc arm64.
- **Frida (dump cũ)**: cây scene2d của tab lúc chạy, `captures/ui2-2026-11-30/tree/t-self-skills.log` và `t-self.log`
  (treewalk.js, 30/11, đọc bằng `scripts/frida/treeshow.py`). Đây là số đọc từ game đang chạy, dùng cho hộp của widget.
- **Ảnh** (`ảnh`): `captures/ui2-2026-11-30/tree/t-self-skills.png` (2400 × 1080, cùng lần Frida trên, nhân vật hệ Lôi, chưa chọn ô).
  Kịch bản `a09/crop.py` vẽ các hộp tính từ code lên ảnh (`a09/overlay.png`): 9 ô, 9 hộp số cấp, ảnh nền và chữ "Điểm kỹ năng"
  trùng ảnh tới từng điểm ảnh. Ảnh có tên nhân vật thật; tài liệu này không chép tên.
- **Đơn vị.** Cột Binary ghi số **local** của scene2d (trước khi thu) và, sau dấu →, số đã đổi sang toạ độ của remake. Cửa sổ
  Bản thân rộng 1079 nên bị thu `k` = 1068/1079 = 0,98981. Đổi giống `HudSelfSpec.Bag`: `x_remake = X_batch·k − 102`,
  `y_remake = 500 − (Y_đáy_batch + h)·k − 7` (y xuống, gốc là `HudSelfSpec.Box`). Batch của khung cây: x 382, đáy 71 (khớp `Bag.PaneBatchX/Y`).
- Đường dẫn remake tính từ `games/Assets/Games/` trong worktree integ. Viết tắt: `SW` = `Runtime/UI/Screens/World/Hud/Windows/SelfWindow.cs`,
  `HSS` = `Runtime/UI/Specs/HudSelfSpec.cs`, `HST` = `Runtime/UI/Specs/HudSkillTabSpec.cs`, `SR` = `Core/Skills/SkillRules.cs`,
  `STS` = `Core/Skills/SkillTreeSpec.cs`.

Ký hiệu cột **Khớp?**: ✅ khớp · ❌ lệch · ❓ chưa chứng minh được (xem "Còn mở").

## Các lớp

| Lớp | Vai trò | Đọc từ |
|---|---|---|
| `com.g.e.sqca` | cửa sổ Bản thân; trường `N` = `sqik`, `G` = nút dùng chung `sqff`, `I` = tab đang mở | `h` 0x29df3f4, `c(I)` 0x2a2459c, `w` 0x2a26678 |
| `com.g.e.sqik` (Stack) | tab Kỹ năng: `sqik(575)` = cây trong ScrollPane + cột phải (hàng trống 25 + ScrollPane chi tiết) | jadx hàm dựng; `a(I)` 0x2ceaf4c, `j` 0x2cec07c, `reset` 0x2cf4df4, `draw` 0x2cf5c00 |
| `com.g.t.sqfb` (Widget) | vẽ cây: ảnh nền, 9 ô, số cấp, khung chọn | clinit 0x38e6258, `draw` 0x38db6e8, chạm `sqfc.clicked` 0x38d4348 |
| `com.g.t.sqcn` + `com.g.a.sqm` | vùng chữ chi tiết + bộ vẽ từng dòng | `sqcn.draw` 0x379387c, `sqm.a1` 0x2750ff0, `sqm.a2` 0x275138c, `sqm.a3` 0x2763000 |
| `com.g.t.sqff` + `com.g.c.sqa` | nút "Sắp xếp"/"Nâng cấp" (140 × 42, `btn_blue`) | jadx; `sqk.ab` nạp 0x24286bc |
| `com.f.sqa.a(sqcc, byte)` | vào game với nhân vật đã chọn; gửi `c2s/30` | 0x24cad80, gọi `sqnh.e(I)` ở 0x24cda8c |

## A. Khung của tab

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1 | Chia cột | `HSS:125-126` cây 253,5 rộng, chi tiết bắt đầu x 537 | `sqik(575)`: cây = ScrollPane `inventory-detail` rộng `sqfb.getPrefWidth()` + nền 14 + 14 = 258; `padRight(5)`; cột phải rộng 575 − 258 − 5 = 312 | jadx `sqik.<init>`; `sqfb.getPrefWidth` 0x38d69e0 (trả `x` = 230) | jadx + Frida (ScrollPane 258 × 353, Table phải 312 × 353) | ✅ (cột phải đúng chỗ, xem #3) |
| 2 | Khung cây | `HSS:125` (277; 74; 253,5 × 348) | 258 × 353 ở batch (382; 71) → (276,1; 73,3; 255,4 × 349,4) | Frida `t-self-skills.log` | Frida + đổi đơn vị | ❌ (lệch tới 1,9) |
| 3 | Khung chi tiết | `HSS:126` (537; 98,5; 308 × 323,5) | dưới hàng trống 25: 312 × 328 ở batch (645; 71) → (536,4; 98,1; 308,8 × 324,7) | jadx (`add().growX().height(25)`), Frida | jadx + Frida | ✅ (≤ 1,2) |
| 4 | Nền hai khung | `HudWindows.cs:90` `Panel` = `ui/x1/panel_list` | style ScrollPane `inventory-detail` (`sqe.S`) = NinePatch `ui/panel_list` 14/14/14/14 (`sqk.aB`) | jadx `sqe.java:69`; nạp 0x24355a0 (hud-windows) | jadx + doc trước | ❌ (sửa sau bước 3; trước: ✅): lề NinePatch remake 8, game 14 |
| 5 | Vùng chữ chi tiết (`sqcn`) | `HST:15` (543; 104; 296 × 311,5) | lùi 14 trong khung: 284 × 300 ở batch (659; 85) → **(550,3; 111,9; 281,1 × 296,9)**; `sqm.a1` vẽ từ đỉnh-trái của `sqcn`, không lùi thêm (`a2(x, y + h, w)`) | `sqm.a1` 0x2750ff0 | Frida + giả lập (`t_a8.py`: (10, 20, 284, 300) → a2(10, 320, 284)) | ❌ |

## B. Cây

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 6 | Ảnh nền cây | `SW:214-222, 256-260` tự vẽ đường vàng `E8B04A` (`HudColorSpec.cs:16`) và ô vuông `22305E` (`:17`) | `com.d.sqk.i` = `skill/skill_tree_bg.png` (tiền tố `x1/` của `com.d.sqas`; tệp `GameAssets/skills/x1/skill_tree_bg.png` 288 × 347). Vẽ bằng `sql.b(Batch, tex, x, y, 230, 277, 0)`: cỡ `(int)(rộng·0,8)` × `(int)(cao·0,8)` = 230 × 277, đỉnh trùng đỉnh `sqfb`, giữa theo ngang (`x + (W − 230)/2`). Khung, mũi tên đều nằm sẵn trong ảnh, code không vẽ đường | nạp `sqk.b2` 0x2424a14 → `SetStaticObjectField i` 0x2424b6c; vẽ trong `sqfb.draw` 0x38db6e8 | trace + giả lập (`t_fbdraw.py`: W 230 → x; W 300, H 400 → (45, 143)) + ảnh | ❌ |
| 7 | Chỗ ảnh nền | không có | `sqfb` ở batch (396; 85) 230 × 325 → ảnh nền (290,0; 87,2; 227,7 × 274,2) | Frida + #6 | Frida + ảnh (overlay khớp) | ❌ (chưa vẽ) |
| 8 | Màu `sqfb.j/k/l` | xem #6 | `j` a58550, `k` ebd296, `l` fef3c6 (`Color(r, g, b, 1)`) | clinit 0x38e7564…0x38e7f80 | r2 + giả lập clinit | ✅ (sửa sau bước 3; trước: ❓): chỉ dùng ở nhánh cây thu nhỏ `z` < 1, tab này `z` = 1 |
| 9 | Bảng chỗ 9 ô `sqfb.f` | `HSS:130-131` `Cols`, `Rows` (tâm, đo ảnh) | `{−21,−45}, {−21,−169}, {−21,−239}, {−112,−134}, {−112,−205}, {−112,−275}, {69,−134}, {69,−205}, {69,−275}` | clinit `sqfb` 0x38e6258 | r2 + giả lập (`t_fbclinit.py`) | ❌ (remake không theo bảng) |
| 10 | Chỗ ô i | `HSS:130-131`, `SW:259` ô 44 quanh tâm; tâm cột 312,7 / 403,8 / 493,8; tâm hàng giữa 109,7 / 230,8 / 301,9; hai bên 198,6 / 265 / 337 | góc dưới-trái = (`sqfb.x` + 115 + `f[i].x`, `sqfb.y` + `sqfb.h` + `f[i].y`) (y lên; 115 = W/2 khi W = 230). Ra remake (góc trên-trái, ô 41,57): x **383,00** (i 0–2), **292,93** (3–5), **472,09** (6–8); y **90,15 / 212,89 / 282,17** (0, 1, 2), **178,24 / 248,52 / 317,80** (3/6, 4/7, 5/8) | `sqfb.draw` 0x38db6e8, `sqfb.a(IF)` 0x38d7cd4 | giả lập (`t_fbdraw.py`: ô 0 → (104, 252) với X 10, Y 20, H 277) + ảnh | ❌ (lệch tới 4,3) |
| 11 | Cỡ biểu tượng | `HSS:140` `SlotSize` 44 | 42 × 42 (khung thứ i của dải `skill<hệ>` 378 × 42, 9 khung) → 41,57 | `sqk.a(Batch,I,Z,I,I)` 0x2443594 → `sqj.b(Batch, sqc, i, 9, x, y, 0)` | giả lập (`t_icon.py`) + dump `sqh` (`skill1:378x42`) + ảnh | ❌ |
| 12 | Ảnh biểu tượng | `SW:264-266` `skill<hệ>`, khung `index` của dải 9 | `sqh.a(sqcc.h, xám)` = `skill<hệ>` / `skill<hệ>grey`, khung i = kỹ năng `1000·hệ + i` | `sqk.a(Z)` 0x2444194 | giả lập + ảnh | ✅ |
| 13 | Màu hay xám | `SW:264` cấp ≥ 1 màu, 0 xám | `xám = (sqon.f == 0)`: cấp 3, 1, 20 → màu; 0 → xám | `sqfb.draw` 0x38db6e8 | giả lập (cờ Z = 0/1) + ảnh | ✅ |
| 14 | Số cấp | không có | chỉ khi cấp ≥ 1; `String.valueOf(cấp)`; font `sqey.t` = chelthmbd14 (trắng, viền BLACK 0,1), không `setColor`; `sqey.t.a(Batch, s, x + 41, y + q.b() + 1, 16)` với `q` = chelthm14 (`b()` 17): căn phải (Align 16), mép phải cách mép phải ô 1, hộp chữ cao 17, đáy cách đáy ô 1. Trong ô (y xuống): hộp x ≤ 41, y 24…41 (×k) | `sqfb.draw` 0x38db6e8 | giả lập (`t_fbdraw.py`: ô (104, 252) → (145, 270, 16); `q.b()` 22 → y + 23) + ảnh | ❌ |
| 15 | Khung chọn | `SW:231-234, 271-279`: cả ảnh `slot-focus` kéo giãn quanh ô ± 2 (`HST:17`) | ô `sqfb.u`: `sqfb.b(Batch, x, y, 1)` → `sqbv.a(Batch, x, y, 42, 42, 1)` → `sqbv.draw(…, ±1e9)`: bốn góc 12 × 12 cắt 10 × 10 từ `slot-focus` (`sqh.bk`), lệch −3 mỗi 5 tick ([hud-windows](../hud-windows.md#dấu-chọn-ô-comgtsqbv-đọc-tĩnh-một-phần)); vẽ sau mọi ô | `sqfb.b` 0x38e56fc, `sqbv.a` 0x37574f0, `sqbv.draw` 0x37577c0 | giả lập (`t_fbdraw.py`, u = 4 → `sqbv.a(13, 92, 42, 42, 1)`) | ❌ |

**[project đặt 29/12]** Huy hiệu "+" xanh lá (ảnh `ui/skill_plus` 48 px, nút vuông xanh Codex vẽ theo `ui/btn_coin_plus`; vẽ 10, lùi vào 1 cho nằm trên viền ngoài ô; xanh dịu lại theo chủ game 29/12) ở **góc trên-phải** ô (ô đang chọn thì ẩn)
khi bấm Nâng cấp sẽ được ngay (`SkillRules.CanUpgrade` = `Check` trả Ok: chưa tối đa, đủ cấp nhân vật, đủ điểm, đã học kỹ năng trước).
Chủ game nhớ game cũ có dấu cộng xanh; bản đọc `sqfb.draw` (#11–#15) không thấy, APK đã xoá cùng `captures/` nên chưa đối chiếu lại.
Góc dưới-phải là số cấp (#14) nên dấu cộng lên góc trên. Mã: `HudSkillTabSpec.Plus*`, `SelfWindow.SkillTreeView.Draw(levels, upgradable)`.

## C. Chữ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 16 | "Điểm kỹ năng: N": chỗ, font | `HSS:128` (536; 76; 200 × 20), `SW:212` cỡ 16, đen, căn trái giữa | `sqey.I` = regular16, `setColor(BLACK)`, Align 8; x = `sqik.x` + 258 + 5, đỉnh = đỉnh `sqik` − (25 − `I.b()`)/2 (chia nguyên; `b()` 20 → 2) → hộp (536,4; 75,3; ×; 19,8) | `sqik.draw` 0x2cf5c00 | giả lập (`t_ikdraw.py`: (273, 371) với b 20, (273, 372) với b 22) + ảnh | ✅ (≤ 0,7) |
| 17 | "Điểm kỹ năng: N": số | `SW:212` `+ s.SkillPoints` (số trơn) | `sqaa.a(long)` → `sqaa.a(long, '.')`: nhóm nghìn bằng dấu chấm (12345 → "12.345") | 0x2618420 → 0x2618698 | giả lập | ❌ (chỉ thấy khi ≥ 1000) |
| 18 | Lời nhắc khi chưa chọn | `HSS:129` (540; 240; 302 × 22), `SW:236` cỡ 16 đen, giữa | `sqcn.e` = "Chọn kỹ năng để xem chi tiết." (`sqcn.a(String)` trong hàm dựng `sqik`); vẽ `I.a(Batch, e, W, x, y + H/2 + b, 1)`: regular16 BLACK, căn giữa theo W 284, hộp chữ cao `b` nằm ngay trên đường giữa → (550,3; 240,6; 281,1 × 19,8), tâm (690,8; 250,5) | `sqcn.draw` 0x379387c | giả lập (`t_cndraw.py`: H 300 → y + 170) + ảnh | ✅ (tâm lệch 0,5) |
| 19 | Dòng tên | `SW:237` regular16 đen chung | `sqey.J` = regular18; màu `sqb.p` 0b1b59 khi đã học, `Color.RED` khi chưa học | `sqm.a2` 0x275138c | giả lập (`t_sqm.py`) | ❌ |
| 20 | "Cấp tối đa: N" | `SR:75` chữ; `SW:237` regular16 đen | regular16 BLACK; N = `sqoo.c.length` | `sqm.a2` | giả lập | ✅ |
| 21 | "Cấp hiện tại: N" | `SR:77`; đen | regular16 `Color.BLUE` (0000ff); cách dòng trên thêm 11 | `sqm.a2` | giả lập | ❌ (màu, khoảng) |
| 22 | Kỹ năng đã tối đa | `SR:77-81`: "Cấp hiện tại: 20", mô tả, nội lực, rồi "Đã đạt cấp tối đa" ở cuối, đen | "Đã đạt cấp tối đa" **thay** dòng "Cấp hiện tại" (cách thêm 11), regular16 `Color.FOREST` (228b22); sau đó mô tả + nội lực của cấp tối đa; hết (không "Cấp kế tiếp", không điều kiện) | `sqm.a2` (chuỗi cs[13]) | giả lập (cấp 20/20) | ❌ |
| 23 | "Chưa học" | `SR:83`; đen | regular16 `Color.RED`; không cách thêm | `sqm.a2` | giả lập (cấp 0) | ❌ (màu) |
| 24 | Mô tả cấp | `SW:237` regular16 đen | `sqey.y` = regular14, BLACK | `sqm.a2` | giả lập | ❌ (font) |
| 25 | "- Tiêu hao nội lực: n thành nội lực" | `SR` `Mana`, regular16 đen | regular14 BLACK; chuỗi "- " + "Tiêu hao nội lực: " + `d/25` + " thành nội lực" | `sqm.a2` | giả lập | ❌ (font) |
| 26 | "Cấp kế tiếp: N" | `SR:83`; đen | regular16 `Color.RED`; cách thêm 4 | `sqm.a2` | giả lập | ❌ |
| 27 | "Điều kiện để học" và 2–3 dòng "+ …" | `SR:84-87`; đen | regular16 `Color.RED`, **luôn đỏ** kể cả khi đã đủ (thử cấp 40/99, điểm 5/99, đã học kỹ năng trước); "Điều kiện để học" cách thêm 4; "+ Phải học" chỉ khi `sqoo.d ≠ −1` | `sqm.a2` | giả lập (5 ca) | ❌ (màu) |
| 28 | Thứ tự và chữ các dòng | `SR:73-89` | tên; Cấp tối đa; [Cấp hiện tại, mô tả, nội lực]; Cấp kế tiếp / Chưa học; mô tả; nội lực; Điều kiện để học; + Nhân vật đạt cấp; [+ Phải học]; + Tiêu hao … điểm kỹ năng | `sqm.a2` | giả lập | ✅ (trừ ca tối đa, #22) |
| 29 | Khoảng dòng | `SW:237-247` một `Text` nối `\n`, cách đều theo font 16 | mỗi khối cao `font.b() × số dòng sau khi ngắt` (`sqm.a3` trả `b() · sqd.a(chuỗi, w)`): J 22, I 20, y 17 (`sqd.b` = `(int)(lineHeight·1,2)`, chelthm_regular 50/48). Đỉnh từng dòng (local, một dòng mỗi khối): chưa học 0, 22, 42, 62, 79, 100, 120, 140(, 160); đã học 0, 22, 53, 73, 90, 111, 131, 148, 169, 189(, 209); tối đa 0, 22, 53, 73, 90 | `sqm.a2`, `sqm.a3` 0x2763000, `sqd.b` 0x6c84fc | giả lập (`t_sqm.py` với b theo font, `t_a3.py`) | ❌ |
| 30 | Bề rộng ngắt dòng | `HST:15` 296 | `w` của `sqcn` = 284 (→ 281,1); mọi dòng căn trái ở mép trái `sqcn`, Align 8 | `sqm.a1`, `sqm.a3` | giả lập | ❌ |

## D. Nút "Nâng cấp"

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 31 | Ảnh nút | `HudWindows.cs:106-113` `ui/x1/btn_blue`, `HudFrameSpec.cs:42` lề (14, 14, 12, 12) | `com.g.c.sqa` vẽ NinePatch `sqk.ab` = `ui/btn_blue.png` lề 14/14/14/14, bấm `sqk.ac` = `btn_blue_pressed.png` | `sqk.b2` 0x2428844 (`NinePatch(region, 14, 14, 14, 14)`), `sqa.a` 0x27e5ccc (map-entities) | trace + r2 | ❌ (lề trên/dưới 12; không có ảnh bấm) |
| 32 | Cỡ, chỗ nút | `HST:16` (707,7; 429; 136,3 × 38) | rộng `max(140, chữChelthmbd16 + 30)` = 140, cao 42 (jadx `com.g.c.sqa`); Frida `t.sqff` (808,6; 433,3) 140 × 42 → **(706,6; 426,7; 138,6 × 41,6)** | `sqca.h` 0x29df3f4 (tạo `G` 0x29f4144) | jadx + Frida `t-self.log` | ❌ |
| 33 | Chữ nút | `SW:283` "Nâng cấp", `HudFrameSpec.cs:43` cỡ 16, trắng viền đen | `sqff.a` = `new com.g.c.sqa(chữ, sqey.w)`: chelthmbd16 trắng, viền BLACK 0,2; chữ "Nâng cấp" khi vào tab 2, "Sắp xếp" khi vào tab 0 | `sqca.c(I)` 0x2a25ea8 / 0x2a2620c | jadx + giả lập (`t_tab.py`) | ✅ |
| 34 | Khi nào hiện nút | `SW:283` luôn hiện | `sqik.j()`: hiện khi `d` ∈ [0, số kỹ năng) **và** cấp < `sqoo.c.length`; chưa chọn hoặc đã tối đa thì ẩn. Tab Chỉ số ẩn nút, tab Trang bị hiện "Sắp xếp" | `sqik.j` 0x2cec07c, `sqca.c(I)` 0x2a2459c | giả lập (`t_ikj.py`: d −1 → ẩn; d 0, 1 → hiện; d 6 cấp 20/20 → ẩn) + ảnh (chưa chọn: không có nút) | ❌ |
| 35 | Bấm nút | `SW:283-294` kiểm `SkillRules.Check`, toast, `UpgradeSkill` | `G` → `sqca.w()`: `I == 2` → `sqik.a()` (nâng cấp, [05](05-skill-select-logic.md) A5–A7); tab khác → `sqca.x()` (sắp xếp) | `sqca.w` 0x2a26678 | giả lập (`t_w.py`) | ❌ (sửa sau bước 3; trước: ✅): thiếu hộp "Vui lòng chờ..." và gói `c2s/1191` |

## E. Hành vi

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 36 | Đổi tab | `SW:68-71` chỉ bật/tắt trang; `SW:230` giữ `s.SkillSelected` qua lần đổi tab và lần mở lại cửa sổ | `sqca.c(I)`: cùng tab thì thôi; ẩn cả ba trang, hiện trang mới; `sqca.u()` (bỏ chọn ô túi); vào tab 2 thì `sqik.reset()`: `d = −1`, `sqfb.u = −1`, `sqcn.a(null)` (về lời nhắc), ẩn nút | `sqca.c(I)` 0x2a2459c, `sqik.reset` 0x2cf4df4, `sqfb.a()` 0x38d66dc | giả lập (`t_tab.py`, `t_ikj.py`) | ❌ |
| 37 | Chạm một ô | `SW:268-274` `Show(k)` | `sqfc.clicked`: ScrollPane đang kéo/lướt thì bỏ; `sqfb.a(x, y)` dò `Rectangle(ô 42).contains`; trúng ô i → `sqfb.b(i)`: `u = i`, `sqil.a(i, 0)` → `sqik.a(i)`: `d = i`, `sqcn.a(Integer i)`, `j()` | `sqfc.clicked` 0x38d4348, `sqfb.a13` 0x38d8d90, `sqfb.b15` 0x38d9dd0, `sqil.a` 0x2cea1e0 | giả lập (`t_click.py`: (115, 253) → 0; (93, 232) → không; (24, 164) → 3) | ❌ (sửa sau bước 3; trước: ✅): vùng chạm 44, không bỏ chạm khi kéo |
| 38 | Chạm khe giữa các ô | `SW:257-258` ô nền không nhận chạm | không trúng ô nào → không làm gì, giữ ô đang chọn | như #37 | giả lập ((115, 200) → u giữ −1) | ✅ |
| 39 | Chạm lần hai cùng ô | `SW:268` chọn lại | đi đúng đường #37 lần nữa (`u = i`, vẽ lại chi tiết); **không nâng cấp**. Nâng cấp chỉ qua nút (#35) | như #37 | giả lập (u = 0, chạm ô 0 → `listener.a(0, 0)`) | ✅ |
| 40 | Cây được xin (`c2s/30`) | `SW:227` cây theo `c.element` | `com.f.sqa.a(sqcc, byte)` (vào game với nhân vật): `sqnh.b().e(sqcc.h)` = **hệ của nhân vật**, khi màn hiện tại `f_()` = 2 hoặc 3 (cờ 0) hay 3 (cờ 1); `sqnh.e(I)` ghi opcode 0x1e và một byte | `com.f.sqa.a32` 0x24cad80, lệnh gọi 0x24cda8c (tra lớp `cs[9]='com.mh.sqnh'` ngay trước); `sqnh.e51` 0x161d7ac (`mov w4, 0x1e`) | trace + giả lập (`t_a32.py`: hệ 2 → `e(2)`, hệ 4 → `e(4)`) | ✅ (đóng mục A9 của 05) |
| 41 | Sau khi nâng cấp | `SW:293` mở lại cửa sổ `OpenSelf(2)`, giữ `SkillSelected` | gói trả về gọi `sqca.b(I)` → `sqik.d()`, `sqik.e()`; các hàm này gọi `a.a(d)` với `d` cũ (giữ ô đang chọn) | `sqca.b10` 0x2a00884, `sqik.d8` 0x2cf31d8, `sqik.e9` 0x2cf3928 | trace | ✅ (sửa sau bước 3; trước: ❓): xem "Đối chiếu Codex" |

## Kết quả

- **Tổng 41 dòng (trước bước 3): ✅ 15 · ❌ 24 · ❓ 2.** Sau bước 3: ✅ 14 · ❌ 27 · ❓ 0 (xem [Đối chiếu Codex](#đối-chiếu-codex-bước-3)).
- ✅: 1, 3, 4, 12, 13, 16, 18, 20, 28, 33, 35, 37, 38, 39, 40.

### ❌ và cách sửa

1. **#2 khung cây** `HSS:125`: `Tree = new Rect(276.1f, 73.3f, 255.4f, 349.4f)` (= batch 382, 71, 258 × 353 qua công thức của `Bag`).
2. **#5, #30 vùng chữ chi tiết** `HST:15`: `Text = new Rect(550.3f, 111.9f, 281.1f, 296.9f)`; ngắt dòng theo 281,1.
3. **#6, #7 ảnh nền** `SW:214-222, 252-260`: bỏ đường vàng, bỏ ô vuông `SkillSlot`, bỏ `Links`, `LinkW`, `SkillLink`, `SkillSlot`. Vẽ
   `skills/x1/skill_tree_bg` (288 × 347) cỡ 227,66 × 274,18 tại (290,0; 87,2), vào HudArt/BattleArt nếu chưa có.
4. **#9, #10, #11 chỗ và cỡ ô** `HSS:130-131, 140`: thay `Cols/Rows/SlotSize` bằng bảng `sqfb.f` và công thức
   `x = (511 + fx)·k − 102`, `y = 493 − (452 + fy)·k`, cỡ `42·k` = 41,57. Ra: x {383,00; 292,93; 472,09} cho i 0–2 / 3–5 / 6–8;
   y {90,15; 212,89; 282,17} cho i 0, 1, 2 và {178,24; 248,52; 317,80} cho i 3/6, 4/7, 5/8. Vùng chạm cùng hộp này.
5. **#14 số cấp**: thêm nhãn khi cấp ≥ 1: chelthmbd14 trắng viền đen (như "+N" của ô vật phẩm), căn phải, mép phải = mép phải ô − 1·k,
   hộp cao 17·k, đáy = đáy ô − 1·k. Nên dùng chung hàm vẽ chữ góc của `ItemSlot`.
6. **#15 khung chọn**: thay ảnh kéo giãn bằng bốn góc như `Runtime/UI/Screens/Battle/BagDialog.cs:117-139`
   (`BattleUiSpec.FocusSrc` 10, `FocusSize` 12, `FocusBounce` 3, `FocusTicks` 5) quanh hộp ô 41,57; bỏ `HST.Open.FocusGrow`.
7. **#17 số điểm**: `SW:212` dùng `Dots(s.SkillPoints)` (cùng hàm định dạng tiền ở `SW:109`).
8. **#19–#27, #29 chữ chi tiết**: đổi `SkillRules.Detail` trả danh sách dòng có (chữ, font, màu, khoảng thêm phía trên) rồi vẽ từng dòng
   (mỗi dòng là một `Text`, cao = `b() × số dòng ngắt`):
   - tên: regular18, `0b1b59` nếu đã học, `ff0000` nếu chưa;
   - "Cấp tối đa": regular16 `000000`;
   - "Cấp hiện tại": regular16 `0000ff`, thêm 11;
   - "Đã đạt cấp tối đa": regular16 `228b22`, thêm 11, thay dòng "Cấp hiện tại" (sửa luôn thứ tự ở `SR:77-81`);
   - "Chưa học": regular16 `ff0000`, không thêm;
   - mô tả và dòng nội lực: regular14 `000000`;
   - "Cấp kế tiếp": regular16 `ff0000`, thêm 4;
   - "Điều kiện để học": regular16 `ff0000`, thêm 4;
   - các dòng "+ …": regular16 `ff0000`;
   - cao dòng: regular18 22, regular16 20, regular14 17 (đơn vị local, nhân `k`).
9. **#31 nút**: lề NinePatch `btn_blue` 14 cả bốn phía (`HudFrameSpec.cs:42`), thêm ảnh bấm `ui/x1/btn_blue_pressed`.
10. **#32 nút**: `HST:16` `Upgrade = new Rect(706.6f, 426.7f, 138.6f, 41.6f)`. `HSS:93` `Bag.SortButton` cũng là nút này, nên sửa cùng số.
11. **#34 hiện nút**: chỉ hiện khi đã chọn ô và cấp < số cấp tối đa; cập nhật sau mỗi lần chọn, đổi tab, nâng cấp.
12. **#36 đổi tab**: khi vào tab Kỹ năng thì `s.SkillSelected = −1`, chi tiết về lời nhắc, ẩn nút. Mở cửa sổ mới cũng bắt đầu chưa chọn.
    Sau khi nâng cấp thì vẫn giữ ô, không gọi lại `OpenSelf(2)` theo cách xoá chọn (xem #41).

### ❓ và địa chỉ đọc tiếp

| # | Còn thiếu | Đọc tiếp |
|---|---|---|
| 8 | Màu `sqfb.j/k/l` (a58550, ebd296, fef3c6) dùng ở đâu. Khi có ảnh nền, `draw` không gọi tới chúng (giả lập). Có lẽ là nhánh vẽ cây bằng code khi thiếu ảnh (`sqfb.a18` 13152 byte, `a19`/`b20`/`c21`/`a22`). Remake không cần nếu luôn có ảnh nền | giả lập `sqfb.draw` 0x38db6e8 với `sqk.i = null`, rồi `sqfb.a18` 0x38dfd4c, `sqfb.a22` 0x38e4be8 |
| 41 | Sau gói nâng cấp, `sqik.d()/e()` gọi `a.a(d)`: trường `a` là `sqfb` (cuộn tới ô) hay chính `sqik.a(int)` (vẽ lại chi tiết), và ai gọi `sqca.b(I)` | giả lập `sqik.d8` 0x2cf31d8, `sqik.e9` 0x2cf3928; tìm người gọi `sqca.b(I)` 0x2a00884 (bộ đọc `s2c/10` kiểu 32, `s2c/1191`) |

Ghi chú thêm, không tính vào bảng:
- Khung `sqfb` cao 325 (ScrollPane kéo giãn) còn ảnh nền 277, nên cây không cuộn. Remake không cuộn cũng không thấy khác.
- Cột "Điểm kỹ năng" và lời nhắc khớp ảnh. Remake dùng `Label(…, bold false)` cỡ 16. Đó là regular16 nếu `Label` chọn chelthm_regular, như các tab khác đã kiểm.

## Cần quay video/điện thoại

- Ảnh tab Kỹ năng khi **đã chọn** một kỹ năng đã học, một chưa học (có "Phải học"), một đã tối đa. Dùng để so màu và khoảng dòng
  (#19–#29), chỗ ngắt dòng của mô tả dài với font thật (#29, #30), và nút hiện/ẩn (#34).
- Video ngắn lúc đang chọn ô: bốn góc nhảy −3 mỗi 200 ms (#15), và nút đổi ảnh khi bấm (#31).
- Một lần nâng cấp thành công: ô có còn được chọn không, chi tiết có đổi sang cấp mới không (#41).
- Nhân vật hệ Hỏa/Thủy: kiểm `c2s/30` mang hệ nhân vật (#40, đã chứng minh từ code; ảnh chỉ để đối chiếu).

## Đối chiếu Codex (bước 3)

Ngày 01/12. Codex (`gpt-6.1-terra`, xhigh) đọc mù hai lô: (a) #1–#18 khung, cây, chữ phía trên; (b) #19–#41 chữ chi tiết, nút,
hành vi. Đề chỉ có số dòng, tên trung tính và file:line của worktree integ, không có giá trị, địa chỉ hay kết luận của bảng trên.
Codex không chạy được bộ giả lập trong sandbox nên chỉ dùng r2, trace, jadx, dump Frida. Kết quả lưu ở scratchpad
`codex-blind/09-a.md`, `09-b.md` (không đưa lên git).

**Tóm tắt.** Trùng kết luận 15 dòng. Ngược nhau 4 dòng (#4, #35, #37, #41). Còn 22 dòng Codex để ❓, chủ yếu vì không tự tính được
hộp cuối hay khoảng dòng khi không có giả lập. Phần Codex đọc được ở các dòng này đều cùng chiều với bảng trên (công thức chia cột,
bảng `sqfb.f`, ô 42, font và màu các dòng chi tiết). Phân xử bằng giả lập (kịch bản `a09/`), trace và dump Frida.

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| 1 | ✅ | ❓ (công thức đúng, chưa ra số) | ✅. Công thức Codex đọc trùng; số cuối lấy từ Frida (ScrollPane 258, Table phải 312) |
| 2 | ❌ | ❓ | ❌. Frida: ScrollPane 258 × 353 ở batch (382; 71) |
| 3 | ✅ | ❓ | ✅. Frida, như bảng trên |
| 4 | ✅ | ❌ (lề 8 so với 14) | **❌ (sửa sau bước 3)**. `HudFrameSpec.cs:36` `Panel.Slice = (8, 8, 8, 8)` trên ảnh `ui/x1/panel_list` 68 × 68 (mật độ x1 = 1), game `NinePatch(…, 14, 14, 14, 14)` (`sqk.aB`, nạp 0x24355a0). Bảng trên chỉ so tên ảnh |
| 5 | ❌ | ❓ | ❌. Frida `sqcn` 284 × 300 ở batch (659; 85); giả lập `t_a8.py` |
| 6 | ❌ | ❌ | ❌ |
| 7 | ❌ | ❓ | ❌. Frida + ảnh (overlay khớp) |
| 8 | ❓ | ❓ (giá trị và nhánh đúng, chưa tìm hết nơi ghi) | **✅ (sửa sau bước 3)**, xem "❓ đã giải" |
| 9 | ❌ | ❌ | ❌ |
| 10 | ❌ | ❓ (công thức trùng, chưa ra số) | ❌. Công thức Codex = công thức bảng trên; số từ giả lập `t_fbdraw.py` |
| 11 | ❌ | ❌ | ❌ |
| 12 | ✅ | ✅ | ✅ |
| 13 | ✅ | ✅ | ✅ |
| 14 | ❌ | ❌ | ❌ |
| 15 | ❌ | ❌ | ❌ |
| 16 | ✅ | ❓ | ✅. Giả lập `t_ikdraw.py` + ảnh |
| 17 | ❌ | ❌ | ❌ |
| 18 | ✅ | ❓ | ✅. Giả lập `t_cndraw.py` + ảnh |
| 19 | ❌ | ❓ (font, màu khác; khoảng chưa ra) | ❌ |
| 20 | ✅ | ❓ (chữ và công thức trùng; khoảng chưa ra) | ✅ |
| 21 | ❌ | ❓ (màu khác) | ❌ |
| 22 | ❌ | ❓ (thứ tự chưa dựng được) | ❌. Chạy lại `t_sqm.py` ô 6 cấp 20/20: tên J (0) → "Cấp tối đa" I (22) → "Đã đạt cấp tối đa" I `FOREST` (53) → mô tả y (73) → nội lực y (90), hết |
| 23 | ❌ | ❓ (màu khác) | ❌ |
| 24 | ❌ | ❓ (font khác) | ❌ |
| 25 | ❌ | ❓ (font khác) | ❌ |
| 26 | ❌ | ❓ (màu khác) | ❌ |
| 27 | ❌ | ❓ (màu khác) | ❌ |
| 28 | ✅ | ❓ | ✅. Chạy lại `t_sqm.py`: đã học (ô 0 cấp 3) và chưa học (ô 4) ra đúng thứ tự và chữ của bảng trên |
| 29 | ❌ | ❓ (thấy các số trừ 4 và 11, chưa gán từng dòng) | ❌. Chạy lại: đã học 0, 22, 53, 73, 90, 111, 131, 148, 169, 189, 209; chưa học 0, 22, 42, 62, 79, 100, 120, 140, 160 |
| 30 | ❌ | ❓ (Frida 284) | ❌ |
| 31 | ❌ | ❌ | ❌ |
| 32 | ❌ | ❓ (nút game rộng hơn ≥ 3,7, cao hơn 4) | ❌. Frida `t-self.log` |
| 33 | ✅ | ✅ | ✅ |
| 34 | ❌ | ❌ | ❌ |
| 35 | ✅ | ❌ (không gửi gói) | **❌ (sửa sau bước 3)**. Giả lập `a09/t_a5.py` (`sqik.a()` 0x2cedd68, `sqom.a` trả 0): gọi `com.f.sqa.q().z()` rồi `sqnh.e(1000, 1)`. `z()` 0x24c71e0 gọi `com.g.e.sqjk.a(Stage)` = hộp modal "Vui lòng chờ..." (`sqjk.b`). `sqom.a` trả ≠ 0 thì không gọi cả hai. Remake: `IWorldDataSource.UpgradeSkill` chỉ có bản giả `MockSkills.Upgrade` (đổi cấp tại chỗ, trả ""), không hộp chờ, không gói |
| 36 | ❌ | ❌ | ❌ |
| 37 | ✅ | ❌ (vùng 44, không bỏ khi kéo) | **❌ (sửa sau bước 3)**. Hộp chạm 42 (`sqfb.a` 0x38d8470) và `sqfc.clicked` 0x38d4348 bỏ chạm khi ScrollPane đang kéo/lướt (bảng trên cũng ghi vậy). Remake `Hu.Click` trên ảnh 44, nhận cả khi kéo rồi thả trên ô |
| 38 | ✅ | ✅ | ✅ |
| 39 | ✅ | ✅ | ✅ |
| 40 | ✅ | ❓ (chưa tìm ra người gọi `sqnh.e(I)`) | ✅. Chạy lại `t_a32.py 2 4 0`: `com.f.sqa.a(sqcc, byte)` 0x24cad80 đọc `sqin.f.h` = 4 rồi gọi `sqnh.e(4)` |
| 41 | ❓ | ❌ (giữ ô, vẽ lại từ mảng mới) | **✅ (sửa sau bước 3)**, xem "❓ đã giải" |

### ❓ đã giải

- **#8 màu `sqfb.j/k/l`.** Giả lập `a09/t_fbdraw.py 4 3,0,0,1,0,0,20,0,0 0.72` (`z` = 0,72, có ảnh nền): `sqfb.draw` gọi
  `sqfb.a(Batch, 125, 297, 1)` (`a18` 0x38dfd4c), rồi `a19`/`b20`/`c21` vẽ đường nối bằng ba lớp chữ nhật màu `j`, `k`, `l`
  (`sqfb.a22` 0x38e4be8, ví dụ 6 × 15, 4 × 15, 2 × 15) và cắt từng mảnh ảnh `skill_tree_bg` bằng `sql.b(… 11 int)`. Với `z` = 1 nhánh
  này không chạy (chỉ `sql.b(…, 230, 277, 0)` vẽ cả ảnh); với ảnh null cũng không chạy. `z` = 0,72 khi `new sqik(i, true)`;
  `sqca.h` dựng `new sqik(…, this.m)` (0x29ed4f0, `<init>(IZ)V`) và `m` = `com.tlgdx.twelvelord.sqo.g` (0x29e00b0 → 0x29e01b4).
  Trên điện thoại đã chụp `sqfb` rộng 230 (= `(int)(288 × 0,8)`, Frida) và ảnh nền hiện đủ, tức `z` = 1. Remake không cần nhánh
  này. Chưa tìm ra nơi ghi `sqo.g` (không nằm trong các hàm của `sqo`); chỉ cần đọc tiếp nếu remake hỗ trợ chế độ đó.
- **#41 sau khi nâng cấp.** Phần "Binary" của dòng #41 ở bảng trên **sai**: `sqca.b(I)` và `sqik.b/c/d/e()` là điều hướng bằng phím
  (enum `com.g.h.sqay` = NONE, SWITCH_TAB, ENTER_CONTENT, TO_TABS, CONTENT; `sqik.d/e` gọi `sqfb.a(int)` = `a16` 0x38da5ec, chỉ
  `scrollTo` tới ô), không phải đường gói trả về. Đường thật (Codex đọc, đã kiểm): bộ đọc kiểu 32 `sqpv.f` 0x18826d8 →
  `sqgb.a(sqon[])` → `com.f.sqa.a(sqon[])` 0x2512e28, hàm này chỉ `sqin.f.L = mảng mới` (trace: một `GetStaticObjectField f`, một
  `SetObjectField L`). Không ai gọi lại `sqik`: trường `sqca.N` chỉ được dùng ở `sqca.h` (dựng), `c(I)` (`reset` khi vào tab),
  `b(I)` (phím), `m/n` (phím), `w` (nút); getter `sqca.f()` chỉ có hướng dẫn tân thủ `com.g.s.sqa` gọi. Vì vậy: `d` và `sqfb.u`
  giữ nguyên (ô vẫn chọn); `sqcn.draw` mỗi khung gọi `sqm.a2` với `Integer d`, hàm này đọc `sqin.f` lúc vẽ (giả lập `t_sqm.py`) nên
  chi tiết đổi sang cấp mới ngay; `sqik.j()` không chạy lại nên nút giữ trạng thái cũ (lên tới cấp tối đa vẫn còn nút, tới khi chọn ô
  khác hoặc vào lại tab). Hộp "Vui lòng chờ..." mở ở #35 do đường gói đóng (chưa đọc nơi đóng). Remake hiện giữ ô và vẽ lại chi tiết
  (`SW:293` `OpenSelf(2)` dựng lại với `SkillSelected` cũ), nên **thấy giống**; ràng buộc khi sửa ghi ở mục 14 và 16 dưới đây.

### ❌ mới đã xác nhận

- **#4** lề NinePatch của `panel_list`: 8 thay vì 14.
- **#35** thiếu hộp modal "Vui lòng chờ..." khi bấm "Nâng cấp" đủ điều kiện (và gói `c2s/1191`, đã có ở mục A5 của [05](05-skill-select-logic.md)).
- **#37** vùng chạm 44 thay 42 (trước đây gộp vào #11) và chạm vẫn nhận khi kéo trên khung cây.

### Danh sách ❌ cuối cùng (27 dòng), sẵn để sửa

Đường dẫn tính từ `games/Assets/Games/` trong worktree integ. Toạ độ remake theo công thức ở "Cách làm".

1. **#2** `HSS:125` `Tree` (277; 74; 253,5 × 348) → **(276,1; 73,3; 255,4 × 349,4)**: ScrollPane 258 × 353 ở batch (382; 71), Frida `t-self-skills.log`.
2. **#4** `Runtime/UI/Specs/HudFrameSpec.cs:36` `Panel.Slice` (8, 8, 8, 8) → **(14, 14, 14, 14)**: `NinePatch(ui/panel_list, 14, 14, 14, 14)`, `sqk.aB` nạp 0x24355a0. `Panel` dùng chung cho mọi cửa sổ; các khung khác cũng dùng style `inventory-detail` / `panel_list` thì sửa cùng.
3. **#5, #30** `HST:15` `Text` (543; 104; 296 × 311,5) → **(550,3; 111,9; 281,1 × 296,9)**, ngắt dòng theo 281,1: `sqcn` 284 × 300 ở batch (659; 85); `sqm.a1` 0x2750ff0 vẽ từ đỉnh-trái, không lùi thêm.
4. **#6, #7** `SW:214-222, 252-260` (đường vàng `HudColorSpec.cs:16`, ô `:17`) → ảnh `skills/x1/skill_tree_bg` (288 × 347) cỡ 227,66 × 274,18 tại **(290,0; 87,2)**: `sqk.i` nạp 0x2424a14, vẽ `sql.b(…, 230, 277, 0)` trong `sqfb.draw` 0x38db6e8, đỉnh trùng đỉnh `sqfb`, giữa theo ngang.
5. **#9, #10** `HSS:130-131` `Cols/Rows` → bảng `sqfb.f` `{−21,−45}, {−21,−169}, {−21,−239}, {−112,−134}, {−112,−205}, {−112,−275}, {69,−134}, {69,−205}, {69,−275}` (clinit 0x38e6258); góc trên-trái x **383,00** (ô 0–2), **292,93** (3–5), **472,09** (6–8); y **90,15 / 212,89 / 282,17** (ô 0, 1, 2), **178,24 / 248,52 / 317,80** (ô 3/6, 4/7, 5/8).
6. **#11** `HSS:140` `SlotSize` 44 → **41,57** (42 × k): `sqk.a(Batch,I,Z,I,I)` 0x2443594, khung 42 × 42 của dải `skill<hệ>`.
7. **#37** `SW:268-274` `Hu.Click` trên ảnh 44 → vùng chạm **41,57** trùng hộp ô; bỏ chạm khi đang kéo trên khung cây: `sqfc.clicked` 0x38d4348, `sqfb.a` 0x38d8470 (`Rectangle` 42).
8. **#14** `SW:250-280` không có → số cấp khi cấp ≥ 1: chelthmbd14 (`sqey.t`) trắng viền đen, căn phải (Align 16), mép phải = mép phải ô − 1·k, hộp cao 17·k (`sqey.q.b()`), đáy = đáy ô − 1·k: `sqfb.draw` 0x38db6e8 (`a(Batch, s, x + 41, y + q.b() + 1, 16)`).
9. **#15** `SW:231-234, 271-279`, `HST:17` ảnh `slot-focus` kéo giãn ±2 → bốn góc 12 × 12 cắt 10 × 10 từ `slot-focus`, lệch −3 mỗi 5 tick, vẽ sau mọi ô, quanh hộp ô 41,57 (như `BagDialog.cs:117-139`): `sqfb.b` 0x38e56fc → `sqbv.a` 0x37574f0 → `sqbv.draw` 0x37577c0.
10. **#17** `SW:212` `+ s.SkillPoints` → nhóm nghìn bằng dấu chấm (`Dots`, như `SW:109`): `sqaa.a(long)` 0x2618420 → `sqaa.a(long, '.')` 0x2618698.
11. **#19, #21–#27, #29** `SR:73-89`, `SW:237-247` một `Text` regular16 đen → từng dòng riêng (`sqm.a2` 0x275138c, `sqm.a3` 0x2763000):
    tên regular18 `0b1b59` (đã học) / `ff0000` (chưa học); "Cấp tối đa" regular16 đen; "Cấp hiện tại" regular16 `0000ff` thêm 11;
    "Đã đạt cấp tối đa" regular16 `228b22` thêm 11, **thay** dòng "Cấp hiện tại", sau đó mô tả + nội lực của cấp tối đa rồi hết;
    "Chưa học" regular16 `ff0000` không thêm; mô tả và dòng nội lực regular14 đen; "Cấp kế tiếp" regular16 `ff0000` thêm 4;
    "Điều kiện để học" regular16 `ff0000` thêm 4; các dòng "+ …" regular16 `ff0000` (luôn đỏ); cao khối = `b()` × số dòng ngắt
    (regular18 22, regular16 20, regular14 17, nhân k).
12. **#31** `HudFrameSpec.cs:42` `Button.Slice` (14, 14, 12, 12) → **(14, 14, 14, 14)**, thêm ảnh bấm `ui/x1/btn_blue_pressed`: `sqk.b2` 0x2428844 (`NinePatch(…, 14, 14, 14, 14)`), `sqk.ac`; `com.g.c.sqa.a` 0x27e5ccc.
13. **#32** `HST:16` `Upgrade` (707,7; 429; 136,3 × 38) → **(706,6; 426,7; 138,6 × 41,6)** (140 × 42 = `max(140, chữ + 30)` × 42): Frida `t-self.log` `t.sqff` (808,6; 433,3); `HSS:93` `Bag.SortButton` sửa cùng.
14. **#34** `SW:283` luôn hiện → chỉ hiện khi đã chọn ô và cấp < `sqoo.c.length`, tính lại khi chọn ô và khi vào tab (`sqik.a(int)`, `sqik.a(sqff)`, `reset`), **không** tính lại sau gói nâng cấp (giữ nguyên tới lần chọn sau): `sqik.j` 0x2cec07c.
15. **#35** `SW:283-294` → khi đủ điều kiện: mở hộp modal "Vui lòng chờ..." (`com.g.e.sqjk`) rồi gửi `c2s/1191 (mã, 1)`; không toast khi thành công: `sqik.a()` 0x2cedd68 → `com.f.sqa.z()` 0x24c71e0 → `sqjk.a(Stage)`, `sqnh.e(II)` gọi ở 0x2cf0c48. Gói thuộc lớp nguồn dữ liệu (`Runtime/App/IWorldDataSource.cs:22`, hiện chỉ có `Dev/MockWorldSource.cs:30`).
16. **#36** `SW:66-70, 228-230` giữ `SkillSelected` → vào tab Kỹ năng (và mở cửa sổ mới) thì `SkillSelected = −1`, chi tiết về lời nhắc, ẩn nút: `sqca.c(I)` 0x2a2459c, `sqik.reset` 0x2cf4df4. Ràng buộc với #41: sau khi nâng cấp phải **giữ** ô đang chọn và trạng thái nút, nên `SW:293` không được gọi `OpenSelf(2)` theo đường có reset; chỉ cập nhật cấp, chi tiết và số điểm (`com.f.sqa.a(sqon[])` 0x2512e28 chỉ thay `sqin.f.L`).

## Sửa (bước 4)

Ngày 01/12, worktree `integ` (chưa commit). Đường dẫn tính từ `games/Assets/Games/`. Toạ độ remake theo công thức ở "Cách làm"
(số Frida trong `t-self-skills.log` là toạ độ stage đã thu: `x_remake = X − 102`, `y_remake = 500 − (Y + h·k) − 7`).

1. **#2 khung cây**: `HSS` `Skills.Tree` tính từ `Bag.PaneBatchX/Y/PaneH` và `TreeW` = 230 + 14 + 14 → (276,11; 73,32; 255,37 × 349,40).
2. **#4 lề `panel_list`**: `Runtime/UI/Specs/HudFrameSpec.cs` `Panel.Slice` 8 → **14** (cả bốn phía). Dùng chung cho mọi cửa sổ có
   `Panel(...)`; đã chụp trước/sau 16 cửa sổ (Hòm thư, Chợ trời Mua/Bán, Nhiệm vụ, Tự động, Bạn bè, Sứ quân, Sự kiện, BXH, Khu vực,
   Trò chuyện, Sổ danh hiệu, Bạch Hổ, Bảo Điển, Cẩm nang, Bản thân ba tab, bảng vật phẩm): không có khung nào vỡ; góc bo của khung túi
   và khung danh sách thư khớp ảnh máy `t-self.png`, `t-mail.png` hơn trước.
3. **#5, #30 vùng chữ**: `HST.Text` = batch (659; 85) 284 × 300 → (550,29; 111,92; 281,11 × 296,94); ngắt dòng theo 281,11.
4. **#6, #7 ảnh nền**: bỏ đường vàng, ô vuông, `Cols/Rows/Links/LinkW/SlotSize`. Cây nằm trong một `ScrollRect` đúng hộp `sqfb`
   (`HST.View` = batch (396; 85) 230 × 325 → (289,97; 87,18; 227,66 × 321,69)), ảnh `skills/x1/skill_tree_bg` (`HST.TreeBg`, thêm vào
   `Resources/HudArt.asset`) cỡ 230·k × 277·k ở đỉnh, giữa theo ngang.
5. **#9, #10 chỗ ô**: `HST.SlotTable` = bảng `sqfb.f`, `HST.SlotRect(i)` = ((115 + fx)·k; (−fy − 42)·k) trong `View`; `SlotOnPage(i)` ra
   x 383,00 / 292,93 / 472,09, y 90,15 / 212,89 / 282,17 / 178,24 / 248,52 / 317,80.
6. **#11 cỡ biểu tượng**: `HST.Slot` = 42·k = 41,57.
7. **#37 vùng chạm và kéo**: biểu tượng là vùng chạm (41,57). `SelfWindow.SkillTap` (IPointerClickHandler) bỏ chạm khi
   `PointerEventData.dragging` hoặc `ScrollRect` cây còn vận tốc (`SkillRules.AcceptTap`); `ScrollRect` cha cũng làm Unity huỷ click
   khi bắt đầu kéo. Không có hiệu ứng bấm trên ô.
8. **#14 số cấp**: khi cấp ≥ 1, chelthm (đậm) 14·k trắng viền đen, căn phải-dưới trong hộp `HST.Level` = (0; 24·k; 41·k × 17·k) của ô;
   `String.valueOf`, không dấu chấm.
9. **#15 dấu chọn** (sửa sau xác minh 07/08/09: cắt **12** × 12 logic = 24 px của tệp 56 px, giả lập `t_bv2.py`, `HST.FocusSrc` = 12): `SelfWindow.SkillFocus` vẽ bốn góc 12·k cắt 10 × 10 từ `slot-focus`, nhảy −3·k khi (tick / 5) lẻ, vẽ sau mọi ô.
   Ảnh `slot-focus` trong `BattleArt` là bản 56 px của ảnh 28 × 28 (`sqh.bk`), nên vùng cắt là 10 · 56 / 28 = 20 px (`HST.FocusImage`).
   Viết riêng trong `SelfWindow.cs` (không sửa `BagDialog.cs`). **`BagDialog.FocusCorners` cắt 10 px của ảnh 56 px** (một phần tư góc
   thật): lỗi cùng loại ở túi đồ trong trận, thuộc khu vực trận, chưa sửa.
10. **#17 số điểm**: `"Điểm kỹ năng: " + Dots(s.SkillPoints)`. `Dots` in thẳng số < 1000 (cả số âm, `"-1000"`), từ 1000 mới nhóm bằng
    dấu chấm (`sqaa.a(J)` 0x2618420, giả lập `t_dots.py`; sửa sau xác minh 07/08/09).
11. **#19–#27, #29 chữ chi tiết**: `SkillRules.DetailLines` trả `DetailLine` (chữ, font, màu, khoảng thêm) theo `SkillTreeSpec.Line`;
    `SkillRules.DetailTops` cộng khoảng thêm rồi `b() × số dòng ngắt` (22/20/17, nhân k khi vẽ). Mỗi dòng một `Text`, `lineSpacing`
    = b·k / (cỡ · 1,16), số dòng ngắt đo bằng `TextGenerator`. "Đã đạt cấp tối đa" thay dòng "Cấp hiện tại" (`FOREST`, thêm 11), sau đó mô tả
    và nội lực của cấp tối đa. `SkillRules.Detail` (chuỗi) giữ lại, lấy từ `DetailLines`.
12. **#31 nút**: `HudFrameSpec.Button.Slice` (14, 14, 12, 12) → **(14, 14, 14, 14)**. Nút "Nâng cấp" và "Sắp xếp" đổi sang
    `ui/x1/btn_blue_pressed` khi bấm (`Selectable.Transition.SpriteSwap`, `SelfWindow.Pressed`). `Button.Slice` dùng chung cho mọi nút
    (`btn_blue`, `btn_gray`, `btn_yellow`, `btn_red`); cả 15 NinePatch nút trong `sqk.b2` đều là `NinePatch(TextureRegion, 14, 14, 14, 14)`
    (trace `sqk.b2`: `ab`…`ad` = `btn_blue`/`_pressed`/`_disabled`, `ae`…`ag` = `btn_yellow`…, `ah`…`aj` = `btn_gray`…, `ak`…`am` = `btn_red`…,
    `an`…`ap` = `btn_green`…; mỗi lệnh gọi `<init>(TextureRegion;IIII)` có `w5` = 14, `w6` = ô ngăn xếp ghi 14 (ví dụ 0x24286fc),
    `w7` = 14, `[sp]` = 14, ví dụ 0x2428844 cho `ab`, 0x2429fe4 cho `ae`, 0x242b784 cho `ah`, 0x242cf24 cho `ak`).
13. **#32 hộp nút**: `HST.Upgrade` = (706,6; 426,7; 140·k × 42·k); `HSS.Bag.SortButton` = cùng hộp (cùng widget `sqff`).
14. **#34 hiện nút**: `SkillRules.ShowUpgrade` (đã chọn, trong cây, cấp < số cấp). `SkillTabState.Pick` tính lại khi chọn ô, `Enter` ẩn;
    sau gói trả lời nâng cấp **không** tính lại (nút còn hiện cả khi vừa lên tối đa, tới lần chọn sau hoặc vào lại tab).
15. **#35 hộp chờ rồi nâng cấp**: đủ điều kiện thì `SelfWindow.SkillWait` mở hộp modal (`UiModal`) "Vui lòng chờ..." ngay; khung sau gọi
    `WorldData.Source.UpgradeSkill` (bản giả `MockSkills.Upgrade`, chưa có mạng), đóng hộp, toast chuỗi trả về nếu khác rỗng, vẽ lại
    cây, số điểm, chi tiết. Hộp theo `sqjk()` (jadx): `Dialog(skin, "default")` = `ui/x1/window_bg` lề 30, tiêu đề ẩn, `pad(10)`, bảng
    `pad(6)`, ô quay `sqbt` 45 × 45 (`getPrefWidth/Height` trả 45: `mov w8, 0x42340000` ở 0x374f75c và 0x374f8e4), nhãn `lb-white-18`
    (chelthm18) màu `sqb.p` 0b1b59, căn giữa, rộng 260, cách trên 12; `sqjk.show` 0x2dae314 đặt giữa stage (`setPosition((W − w)·0,5, (H − h)·0,5)`).
16. **#36 bỏ chọn**: mở cửa sổ Bản thân (mọi tab) và bấm sang tab Kỹ năng (khác tab đang mở) thì `SkillTabState.Enter`: bỏ chọn,
    về lời nhắc, ẩn nút. Bấm lại tab đang mở thì thôi (`sqca.c(I)`). Sau nâng cấp không gọi lại `OpenSelf(2)`, ô vẫn chọn.

Ngoài danh sách: `Tests/EditMode/SkillSelectTests.cs` sửa một dòng (ca tối đa: "Đã đạt cấp tối đa" ở dòng 3, không phải dòng cuối).
Kịch bản mock trong `Editor/UiMock.SkillTab.cs`: `selfskill` (cấp như ảnh máy {20, 10, 2, 10, 2, 0, 14, 2, 0}, 0 điểm), `selfskill-pick`
(ô 3), `selfskill-need` (ô 5, chưa học, có học trước), `selfskill-maxed` (ô 0), `selfskill-wait` (giữ hộp chờ), `selfskill-upgrade`;
ô được chạm bằng `pointerClick` sau khi mở cửa sổ (đặt `SkillSelected` trước khi mở không còn tác dụng).

### Còn mở sau bước 4

- **Ô quay `sqbt`**: đã giải, xem [Ô quay sqbt](#ô-quay-sqbt).
- **Cao nhãn `lb-white-18`** trong hộp chờ: đã giải, xem [Cao nhãn chờ](#cao-nhãn-chờ).
- `HudColorSpec.SkillLink`, `SkillSlot` không còn ai dùng (tệp dùng chung, để nguyên).

Kiểm: EditMode 420/420 (thêm `Tests/EditMode/SkillTabFix09Tests.cs`: chỗ ô, khung/ảnh nền/vùng chữ/nút, dấu chọn, chạm sau kéo, hiện nút,
bỏ chọn, bố cục dòng chi tiết, dấu chấm, hộp chờ rồi nâng cấp). Overlay ảnh `selfskill` lên `t-self-skills.png`: 9 ô, số cấp, ảnh nền và
khung trùng ảnh máy, lời nhắc lệch ≤ 1 px.

**Kiểm lại dấu chọn (01/12, sau báo cáo).** Ảnh `selfskill-pick` chọn ô `sqfb.f` 3 (cột trái, hàng trên, 2003 Lôi Tiễn Công cấp 10);
góc dưới-phải của dấu chọn đè số "0" nên số cấp trông như "1" (game cũng vẽ dấu chọn sau số cấp). Ô 1 (cột giữa) cũng cấp 10 theo dữ liệu
giả {20, 10, 2, 10, …}. Không lệch. Để chắc, phần cây tách thành `SelfWindow.SkillTreeView` (chạm ô → đặt dấu chọn và báo chỉ số cho
chi tiết), test `Marker_and_detail_use_the_same_slot_for_every_index` chạm từng ô 0–8 của widget thật và so hộp dấu chọn, hộp ô và
kỹ năng của chi tiết. EditMode 422/422.

<a id="phán-quyết-a5-hộp-chờ"></a>

## Phán quyết hộp chờ khi nâng cấp (01/12)

Lượt 2 khu 05 (`verify2-01-02-03-05.md`, 05-A5) ghi "không có hộp chờ"; bước 3 khu này (dòng #35, #41) ghi có. Giả lập lại toàn đường
nút Nâng cấp: **có hộp chờ, giữ `SkillWait`**. `sqca.w()` 0x2a26678 (tab `I` = 2) → `sqik.a()` 0x2cedd68 (r2 gọi là `sqik.a5`, cùng
hàm) → `sqom.a` = 0 → `com.f.sqa.q().z()` 0x24c71e0 → `sqla.b().d()` → `com.g.e.sqjk.a(Stage)` 0x2db47a4 → `com.d.sqar.b(new
sqjl(stage))` → `sqjl.run()` 0x2da86b4 → `sqjk.a("Vui lòng chờ...")` + `sqjk.show(stage)` 0x2dae314; rồi `sqnh.e(mã, 1)` 0x161f7d0
gửi `c2s/1191`. Chi tiết và kịch bản: [05 A5](05-skill-select-logic.md#a5-phán-quyết-hộp-chờ). Dòng #35, #41 giữ nguyên.

<a id="ô-quay-sqbt"></a>

## Ô quay sqbt (sửa sau xác minh 07/08/09)

Giả lập (`captures/evidence-fix789/sqbt.py`, `sqbtact.py`, `sqdf.py`; ra `09-spinner-*.out`):

- `sqdf.a(delta, chu kỳ)` 0xa42300: `delta ≤ 0` thì bỏ qua; cộng `delta` vào `a`; `a ≥ chu kỳ` thì `a −= chu kỳ`, còn ≥ chu kỳ thì `a = 0`, trả `true` (sửa vòng 2: giữ phần dư; so 615 khung với native trùng hết, `captures/evidence-fix789b/steps-native.out`).
- `act(float)` 0x374ec58: `super.act`, rồi nếu `c.a(delta, 0.04)` thì `d = (d + 1) % 9` (một bước mỗi lượt dù `delta` lớn).
- `draw(Batch, float)` 0x374f92c: `sqdw.a(9212)`; tâm `(floor(x + w/2), floor(y + h/2))`; vẽ **bốn** mảnh `sqdx.a(batch, 0, bước, x, y)` của
  tấm 9212 động tác 0 ở ô `(d + j) % 9`, `j` = 0…3, bước 0, 0, 1, 2 (sao nhỏ, nhỏ, vừa, lớn: tấm chỉ có ba bước, không phải 9 khung). Ô
  quanh tâm. Sửa vòng 2: số cũ lệch (−1, −2) vì giả lập trả sai `sqdx.c/d`; chạy lại với tấm 9212 thật (`a13full.out`), ô theo y xuống
  trong `WaitSpinnerSpec`: X {−13, −15, −10, 0, 9, 14, 12, 5, −6}, Y {7, −3, −12, −15, −12, −3, 7, 14, 14}; cả 36 mảnh trùng native
  (`captures/evidence-fix789b/a13/cmp_cs.out`).
  Không xoay ảnh. Số “9 khung, 0,04 s” của Codex đúng ở số ô và chu kỳ; “hiệu ứng 9 khung” thì sai.

Unity: `Core/Art/WaitSpinner.cs` (`Advance`, `Piece`), hằng `Core/Art/WaitSpinnerSpec.cs` (ô đổi sang y xuống); `SelfWindow.SkillWait`
vẽ bốn `FxView` "Star i" trong nút "Spinner" 45 × 45, gốc theo neo của động tác (`FxAction.Origin`, chia 2), cập nhật mỗi khung bằng
`GameClock.UnscaledDeltaTime`. Còn mở: `sqdx.a(Batch, IIFF)` chưa giả lập riêng (Unity dùng neo giữa và chia 2 như các tấm khác).


<a id="cao-nhãn-chờ"></a>

## Cao nhãn chờ (REA tĩnh 03/12)

Nhãn "Vui lòng chờ..." của `com.g.e.sqjk` là `new Label(sqjk.b, skin, sqe.C)` với `sqe.C` = `"lb-white-18"` (jadx `sqjk.java`, `com/g/sqe.java:23`),
tức chelthm đậm 18 ([ui-colors](../ui-colors.md)). Theo luật phông MSDF của `gdx_layout.py` (dựng ở 48, tỉ lệ 18/48 = 0,375):
`gdx_layout.py font chelthm.fnt.bytes 18` cho cap 13,125, descent −3,375, Label prefHeight một dòng 19,875; bảng làm tròn lên thành **20**
(chữ rộng 120,75 < 260 nên một dòng). Hộp: pad 10 + bảng pad 6 + ô quay 45 + padTop 12 + 20 + 6 + 10 = **109** cao. Remake trước đây lấy
`Text.preferredHeight` của Unity; nay `HudSkillTabSpec.Wait.LabelH` = 20 (`SelfWindow.SkillWait.Open`). Test
`StaticReaMapTests.Waiting_label_row_is_the_libgdx_label_height_of_chelthm18`.

**Nơi ghi `sqo.g` (chế độ `z` = 0,72, mục #8):** jadx không có lệnh gán nào (`sqo.g` chỉ được đọc ở `sqda`, `sqfn`, `sqah`, `com.g.r.sqa`,
`sqr`, `sqbw`, `sqeb`, `com.g.p.sqf`, `sqcx`, `sqkb`). Trace JNI mọi hàm native của các lớp có chuỗi lớp `com.tlgdx.twelvelord.sqo`
(`sqk`, `sqt`, `sqai`, `sqcs`, `sqht`; `sqdb` một phần, `sqdc`, `sqfr`, `MyGame2D` chưa) và của chính `sqo` (`captures/evidence-static-rea/sr-map/jni/writers.sh`):
chỉ một chỗ ghi: `sqo.a(Z, I, I)` 0x25b5e28 (`SetStaticBooleanField` qua mã trường cache ở 0x25b5fc8, rồi `SetStaticIntField h`
0x25b6bc4, `i` 0x25b6de4, `SetStaticFloatField j` 0x25b72f4). Người gọi duy nhất trong các lớp đã trace là `sqo.e()` 0x25b5374 (gọi ở 0x25b5bf8),
hàm này đọc `sqo.b()`, `sqo.c()`, `com.tlgdx.twelvelord.sqd.d()` và lấy đối số boolean từ `OrientationPolicy.b()` 0x25df3c4 (trả một tĩnh
boolean của `OrientationPolicy`, đọc ở 0x25df530); `sqo.e()` được `com.mh.sqht` (màn đăng nhập) gọi ở 0xe54520. Vậy `sqo.g` là cờ hướng
màn của `OrientationPolicy`; theo tên lớp và các chỗ đọc (`sqeb`: `sqo.g ? 240 : e`) đây là chế độ chơi dọc. **Còn mở (❌ chưa làm):** khi
cờ bật, cây kỹ năng dùng `z` = 0,72 và nhánh vẽ cây bằng code (`sqfb.a18` 0x38dfd4c, `a22` 0x38e4be8, màu `j/k/l`); remake có chơi dọc
(`HudPrefs.Orientation`) nhưng tab Kỹ năng luôn vẽ kiểu `z` = 1. Chưa đọc hết nhánh đó và chưa chứng minh tĩnh boolean của
`OrientationPolicy` bật đúng khi chơi dọc (setter `OrientationPolicy.a(Z)` 0x25df804 chưa trace), nên chưa sửa.
