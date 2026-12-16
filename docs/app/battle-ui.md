# Hộp thoại trong trận và hiệu ứng vũ khí (game 1.1.2)

Phần còn lại của giao diện trận: hộp **Túi đồ**, nút **Cài đặt** và **Chat** trên khung trận, hiệu ứng vũ khí trên người đánh. Đọc
tĩnh ngày 30/11 từ `captures/apk-1.1.2-vc9` (jadx, `libgdx-flashds.so` qua `scripts/jni/trace.sh` và disassembly); không Frida, không
máy. Nhãn như [battle-screen](battle-screen.md): **[bin-Java]**, **[bin-native]** (địa chỉ kèm theo), **[gói]**. Toạ độ scene2d (y lên)
trừ khi ghi khác. Giá trị chưa đọc được nằm ở [Còn mở](#còn-mở), trong code là nhóm `BattleUiSpec.Open`. Khung hộp Kỹ năng, Túi đồ,
Cài đặt và Chat tính ở [BattleDialogLayout.cs](../../games/Assets/Games/Runtime/UI/Screens/Battle/BattleDialogLayout.cs) theo các bảng
vị trí bên dưới (sửa vùng A, 02/12).

Remake: [BagDialog.cs](../../games/Assets/Games/Runtime/UI/Screens/Battle/BagDialog.cs),
[BattleSettingsPanel.cs](../../games/Assets/Games/Runtime/UI/Screens/Battle/BattleSettingsPanel.cs),
[ChatDialog.cs](../../games/Assets/Games/Runtime/UI/Screens/Battle/ChatDialog.cs), hằng ở
[BattleUiSpec.cs](../../games/Assets/Games/Runtime/UI/Specs/BattleUiSpec.cs). Động tác nhân vật trong trận:
[battle-fighters](battle-fighters.md) và [Động tác trong remake](#động-tác-hai-bên-trong-remake).

## Túi đồ trong trận (`com.g.e.sqm`)

`sqm extends Dialog`, hằng `a = 4`, `b = 323`; hàm dựng `super("", skin, "dlg-no-bg")`, `setModal(true)`, `setMovable(false)` [bin-Java].
Mở bằng `sqmx.b82` (0x1498244): tạo một lần, giữ ở `sqmx.i`, rồi `sqm.a(Stage, sqfx)` với bộ điều khiển trận làm người nghe [bin-native].

### Danh sách món

- **Lấy từ khối người chơi của `s2c/22`, không từ túi trên bản đồ.** `sqmb.A3` (dựng màn, 0x12f0774) gọi `sqmx.c(Array)` với
  `sqcc.K` của người chơi (`team[0]`), và `sqmx.c84` chuyển nó vào `sqm.a(Array)` [bin-native]. Server quyết định món nào có mặt; chỗ
  `K` nằm trong `s2c/22`: Còn mở. Đo trước đây (P5, A1): chỉ thấy Hoàn Linh Dược và Kim Đan Dược ([12#c2s-44](events/12-skills-items.md#c2s-44)) [gói].
- Mỗi món là `com.mh.s.sqf` (cùng lớp ô vật phẩm của túi): `u` = ô túi, `s` = số lượng, `p` (`sqr`) = định nghĩa, `sqr.b` tên,
  `sqr.c` mô tả [bin-native].
- **Sau khi dùng:** `sqma.b9` (0x12cc3e8) tìm trong mảng món có `u` trùng, giảm `s`, hết thì `removeIndex`, rồi `sqmx.b(Array)` vẽ lại
  hộp [bin-native]. Remake: `BattleController.SpendItem`.

### Bố cục (`sqm.a1` 0x284f5bc, `sqm.g13` 0x285fcb8)

- Lớp chạm phủ màn (`Widget`, `setFillParent`, `Touchable.enabled`) với `sqn` (`touchDown` → `hide`): chạm ngoài là đóng [bin-native].
- Bảng `e`: nền `draw-bg-dlg-white`, góc `com.g.e.sqas(S, T, U, V, 36)` (bốn ảnh góc `com.d.sqk`, cỡ 36).
- Tiêu đề `sqiu(draw-title-bg, 240, 24)`, chữ **"Túi đồ"** font `sqey.x` (chelthmbd18 viền đen), ô `center()`, hàng sau `padTop(−14 −
  draw-title-bg.getTopHeight())`.
- Lưới `com.g.t.sqco` trong `ScrollPane(…, "scroll-pane-none")`, chỉ cuộn dọc, không mờ thanh cuộn, không overscroll; ô bảng
  **323 × 200** (`0x43a18000`, `0x43480000`).
- Nút đóng `Button(skin, "btn-close")` 36 × 36, `g13` đặt ở `(e.x + e.w − 36, e.y + e.h − 36)` (góc trên phải trong bảng); `sqp`
  (`clicked`) → `sqm.e` → `f9` đóng [bin-native].
- `show` (0x285ed18) gọi `com.g.e.sqau.a(Window, Stage, Actor)` (đặt giữa) [bin-native].

### Hàng có padTop âm

libGDX `Table.computeSize` (jadx `Table.java:259–261`) lấy cao hàng `= max(0, cao ô + padTop + padBottom)` (mảng cao hàng bắt
đầu từ 0), nên một ô `padTop` âm lớn hơn chiều cao của nó làm hàng **cao 0**: hàng sau bắt đầu ngay ở lề trên của bảng. Khi xếp
(`Table.layout`), ô có chỗ `cao hàng − padTop − padBottom` và actor không giãn nằm giữa chỗ đó: đỉnh = đỉnh hàng + padTop +
⌈(chỗ − cao actor)/2⌉ (y xuống; game lấy sàn ở y lên). Frida `treewalk.js` trên máy (30/11, tám cửa sổ `sqba` và cùng kiểu, [hud-windows](hud-windows.md#bố-cục-đọc-lúc-chạy-treewalkjs-3011--thay-các-số-đo-ảnh-ở-trên))
đo đúng điều này: tấm tiêu đề 240 × 40 cao hơn mép khung **5**, nội dung bắt đầu ở **44**.

Remake: `BattleDialogLayout.PaddedRow(padTop, cao, padBottom)` trả (cao hàng, đỉnh actor so với đỉnh hàng).

| Ô | padTop / padBottom | Cao actor | Cao hàng | Đỉnh actor so với đỉnh khung |
|---|---|---|---|---|
| Tiêu đề Kỹ năng / Túi đồ / `sqba` / Chợ trời | −14 − 44 = −58 | 40 | 0 | 44 − 58 + 9 = **−5** |
| Tiêu đề Cài đặt trận | −44 − 10 = −54 | 40 | 0 | 44 − 54 + 7 = **−3** |
| Mốc dưới thanh trượt (`sqah`) | −6 / 4 | 15 | 13 | đáy thanh trượt − 6 |
| Tiêu đề Cẩm nang / Bảo Điển | −4, ô `height(44)` | 44 (tấm 40 ở giữa) | 40 | xem [hud-windows](hud-windows.md#cẩm-nang) |

### Khung hộp Kỹ năng và Túi đồ

`sqv.a1` (Kỹ năng) và `sqm.a1` (Túi đồ) dựng khung giống hệt nhau (REA vùng A 02/12, `captures/evidence-audit-battle/r2/A-claude/`;
sửa lại 02/12 tối theo [Hàng có padTop âm](#hàng-có-padtop-âm)) [bin-native, bin-Java, Frida trên `sqba`]:

- Bảng `e` có nền `draw-bg-dlg-white` = NinePatch(`panel_dialog_white`, 20, 20, 44, 20). Table lấy lề từ nền: **trái 20, phải 20,
  trên 44, dưới 20**.
- Hàng 0 là một Table con chứa `sqiu` ở `center()`; ô của Table con `growX().padTop(−14 − nền.getTopHeight())`: `fmov s1, −14;
  fsub s0, s1, s0` ở 0x2854828…0x2854834 (Túi đồ), 0x28834e4 (Kỹ năng). `sqiu.getPrefHeight` = `draw-title-bg.getMinHeight()`
  (0x2d29fac) = 20 + 20 = **40**; `sqiu.draw` vẽ nền ở `(x, y, getWidth(), minHeight)` (0x2d2ada4). Vì `sqiu` nằm giữa Table con
  (không giãn), tấm rộng `max(240, chữ)` = 240. Hàng này **cao 0** (40 − 58 < 0), tấm đỉnh ở **−5**.
- Hàng 1 là ScrollPane `width/height` = ô cuộn (Kỹ năng 300 × 222, Túi đồ 323 × 200), bắt đầu ở **44**.
- Cao khung = 44 + 0 + ô + 20 = **ô + 64**; rộng = 20 + max(240, ô) + 20. Kỹ năng **340 × 286**, Túi đồ **363 × 264**.
- Dialog `dlg-no-bg` (không nền, lề 0) bị `sqat.a12` (0x28f8760) `setBounds(0, 0, W, H)` (0x28f8db0) và `padTop(squ.e())`
  (lề an toàn trên, 0 khi màn ngang). `contentTable` (hàng 0, `expand().fill()`) có `spaceBottom 6` vì `buttonTable` rỗng ở
  hàng 1 (`Dialog.defaults().space(6)`), nên vùng chứa khung cao **H − 6 = 494** và bắt đầu cách đáy 6. Khung nằm giữa vùng đó
  (Table con `setFillParent`, `center()`, ô `size(prefW, prefH)`): tâm khung cao hơn tâm màn **3**.
- Làm tròn của Table: vị trí (y lên) lấy sàn. `x = ⌊(W − rộng)/2⌋`, đáy (y lên) `= 6 + ⌊(494 − cao)/2⌋`, đỉnh (y xuống)
  `= 500 − đáy − cao`; tấm tiêu đề `x + 20 + ⌊(max(240, ô) − 240)/2⌋`.

| Phần | Công thức (y xuống, đỉnh khung = y) | Địa chỉ | Kỹ năng (W 1068) | Túi đồ (W 1068) |
|---|---|---|---|---|
| Khung `draw-bg-dlg-white` | `(⌊(W − w)/2⌋, 500 − 6 − ⌊(494 − h)/2⌋ − h, ô + 40, ô + 64)` | 0x2854834, 0x28f8db0 | (364, 104, 340, 286) | (352, 115, 363, 264) |
| Góc `sqas` 36 | bốn góc của khung | `sqas` `setFillParent` | (364, 104) … (668, 354) | (352, 115) … (679, 343) |
| Tấm tiêu đề `draw-title-bg` (24, 24, 20, 20) | `(x + 20 + ⌊(ô − 240)/2⌋, y − 5, 240, 40)` | 0x2854834, 0x2d29fac | (414, 99, 240, 40) | (413, 110, 240, 40) |
| Chữ tiêu đề chelthmbd18 | giữa tấm | `sqiu.draw` 0x2d2b844 | giữa (414, 99, 240, 40) | giữa (413, 110, 240, 40) |
| Ô cuộn | `(x + 20, y + 44, ô)` | 0x2854f84, 0x2855110 | (384, 148, 300, 222) | (372, 159, 323, 200) |
| Nút đóng 36 | `(x + w − 36, y)` | `g13` 0x285fcb8 | (668, 104) | (679, 115) |

Remake: `BattleDialogLayout.Box(ô)` trả ba hình chữ nhật trên; `BagDialog.Shell` vẽ khung, góc, tấm, chữ, nút đóng cho cả hai hộp.
Lần sửa đầu (574bbb92) tính hàng tiêu đề cao 40 − 58 = −18 nên ra khung `ô + 46`, ô từ 26, tấm từ −14: **sai**, bản trước nữa
(`ô + 64`, 44, −5) mới đúng; còn giữ của lần đó: lề tấm (24, 24, 20, 20) và đặt khung giữa vùng 494.

### Lưới `com.g.t.sqco`

Hằng `a = 48`, `b = 5`, `c = 6`, `d = 60` [bin-Java]. `sqco.a(Array)` (`a3` 0x3799fa4) [bin-native]:

- Có món: **6 cột** (`mov w8, 6` 0x379b60c), số hàng `i = ⌈n / 6⌉` (`sdiv`, `msub`, +1 khi dư); rộng **`k = 53·6 − 5 = 313`**,
  cao **`l = 53·i + 60`** (60 là chỗ chữ dưới lưới); `f[]` = mã món từng ô, `g[][]` = hộp từng ô.
- `draw` (0x37a3274): ô thứ i ở `x = getX + 5 + 53·cột`, đáy `= đỉnh − 53·(hàng + 1)`, tức (y xuống) **ô 48 tại (5 + 53·cột,
  5 + 53·hàng)**. Mỗi ô: `slot_empty` (`com.d.sqk.aM`) rồi `sqf.a(Batch, x, y)` (ô vật phẩm như túi trên bản đồ, xem
  [hud-windows](hud-windows.md#một-ô-vật-phẩm-commhssqfa-ô-48)). Ô đang chọn (`e`) vẽ dấu chọn `com.g.t.sqbv.a(Batch, x, y, 48, …)`
  (bốn góc `slot-focus`, nhảy ra 3 mỗi 5 tick, [hud-windows](hud-windows.md#dấu-chọn-ô-comgtsqbv-đọc-tĩnh-một-phần)).
- Dưới lưới: tên `n` font `sqey.J` (regular18) màu `sqb.p` **0b1b59**, căn trái (`Align 8`), dòng `y − 5` dưới hàng cuối; mô tả `o`
  font `sqey.I` (regular16) **đen**, xuống dòng theo bề rộng, ngay dưới (cao dòng J = 22, I = 20, [hud-windows](hud-windows.md)).
  <a id="chữ-dưới-lưới-túi"></a>x và bề rộng (REA tĩnh 03/12, giả lập `captures/evidence-static-rea/sr-board/s/co_draw.py`): tên vẽ ở
  `x = getX` (0x37a6324), mô tả `com.a.sqd.a13` (0x6cb5fc) → `sqg.a12` (0x256bbf8) nhận `(w = getWidth, x = getX, y − 4)` (0x37a77c8):
  không lề trái, xuống dòng theo cả bề rộng widget. Kiểu `scroll-pane-none` rỗng (skin 0x268fb78…0x2690730) và không cuộn ngang nên
  widget rộng bằng vùng cuộn **323**. Remake: `BattleUiSpec.Bag.NameX = 0`, bề rộng `PaneW − NameX`; trước 03/12 x = 5.
- Chạm (`sqcp.clicked` → `sqco.b(i)` 0x37a2174) báo `sqcq.a(ô, mã)` cho `com.g.e.sqo` [bin-native].

### Chọn và dùng (`com.g.e.sqo.a` 0x284c1b8)

- Mở hộp: `sqm.c = 0` (`show`, `a4`), `sqco.a(0)`: **ô đầu được chọn sẵn**, chữ của nó hiện ngay (`sqm.c6`) [bin-native].
- Chạm ô i: `same = (sqm.c == i)`; `sqm.c = i`; `sqco.a(i)`; nếu `same` thì **dùng** (`sqm.d7`), không thì chỉ đổi chữ (`sqm.c6`).
  Vì ô đầu chọn sẵn, chạm ô đầu là dùng ngay (khớp P5: "chạm món là dùng luôn") [bin-native, gói].
- Không có hộp xác nhận, không có chữ "Bạn có muốn…" trong bảng chuỗi `sqm`/`sqo` [bin-native].
- **Dùng** `sqm.d7` (0x285d538): `listener.d(món.u, 1008)` (`x4 = 0x3f0`). Hộp Kỹ năng gọi cùng hàm với `999999`
  ([battle-skills](battle-skills.md#nút-và-hộp-kỹ-năng)) [bin-native].
- `sqfx.d(int, int)` của bộ điều khiển là **`sqnc.d39`** (0x151267c, 60 KB, chia nhánh theo đối số hai; `cmp w22, 0x3e7` ở
  0x1512a48). Nhánh món gọi **`sqnh.h(II)` ở 0x151b100** = `c2s/44` (`string uuid; i32 0; i32 ô`) [bin-native, gói]. Đây là chỗ gọi
  `c2s/44` mà [inventory](inventory.md) để mở.
- Dùng món là hết lượt (A1, [12#c2s-44](events/12-skills-items.md#c2s-44)) [gói]. Hộp bị ẩn khi trận sang trạng thái 9/15
  ([máy trạng thái](battle-screen.md#máy-trạng-thái-sqnc)).

Remake: nút Túi đồ chỉ mở khi tới lượt (như Kỹ năng, `sqdk.b` [battle-skills](battle-skills.md#nút-và-hộp-kỹ-năng));
`IBattleSource.UseItem(ô)`; `BattleFlow.TryItem` chờ kết quả như kỹ năng; nguồn offline hồi ⌊25 % HP tối đa⌋ (Hoàn Linh Dược, đo
344/344) hoặc +25 nội lực (Kim Đan Dược, A1) rồi trao lượt. Kết quả bình hiện chùm hạt bay vào thanh, âm `ui_item_use` và dừng 15 tick, không có số nổi
([battle-screen](battle-screen.md#dùng-bình-trong-trận)). Hết trận (trạng thái 9) thì `BattleScreen.ClosePick` đóng hộp Túi đồ hoặc Kỹ năng
(`BattleController.Ended`). Sửa 01/12 (checklist 03 #110): chạm lần hai chỉ gọi `use` (`sqm.d7` 0x285d538 chỉ gọi listener), không tự
đóng; `BattleFlow.Entered` vào trạng thái 15 (Idle, mọi `sqmb.g`) hoặc 9 thì `BattleController.DialogsHidden` → `ClosePick` (`sqnc.d9`). Tự chơi uống bình đầu tiên có cờ `BattleItem.Potion` (nguồn đặt; luật
chọn món của `sqa.a(Array)` còn mở, xem [battle-skills](battle-skills.md#tab-kỹ-năng-còn-mở)).

<a id="phím-trong-túi-đồ-trận"></a>
### Phím trong Túi đồ trận (REA 07/12)

Hộp `sqm` gắn InputListener `com.g.e.sqq` (`keyDown` 0x284df20). Bản 1.1.2, r2 (bảng nhảy 0x5ca172, chỉ số = mã − 19) + JNI trace
(`scripts/jni/trace.sh`) [bin-native]:

| Mã | Gọi |
|---|---|
| 19 ↑, 20 ↓, 21 ←, 22 → | `sqm.a(sqm, dx, dy)` với (0, −1), (0, 1), (−1, 0), (1, 0): dời ô chọn |
| 66 ENTER | `sqm.c(sqm)` → `sqm.d()` (tên `d`, `()V` ở bảng chuỗi +0x154 / +0x6d7) = `d7` 0x285d538: **dùng món đang chọn**, cùng hàm chạm lại ô |
| khác (cả 62 SPACE, 160 Enter bàn phím số) | nhánh mặc định 0x284e614: trả false |

Vì ô đầu chọn sẵn khi mở hộp, Enter ngay sau khi mở là dùng ô đầu. Remake: `BagDialog.BagDialogKeys` (phím `GameInputSpec.BagUse`), không
nhận khi đang gõ ô chữ, túi rỗng thì thôi; test `BagDialogTests.Enter_uses_the_selected_item_and_the_first_one_is_selected_on_open`.
Còn mở: mũi tên (`sqm.a(int, int)` = `a3` 0x285847c, dời ô và cuộn tới hàng) chưa đọc cách dời ở mép, remake chưa làm.

## Cài đặt trận (`com.g.e.sqeu`)

Nút `battle_setting` trên khung trận [battle-screen](battle-screen.md#nút-trong-trận-comgtsqad). Đường chạm: `sqae.touchDown`
(0x367ca0c) thấy ô nút → `sqet.a(sqeu.a())` (trạng thái nhấn); `touchUp` → `sqet.b(Z)` đúng thì `sqeu.a(Stage)` (tĩnh): **bật/tắt**
bảng [bin-native].

- `sqeu extends Table` (không phải Dialog, không modal), một bản tĩnh `e` [bin-Java]. Hàm dựng: nền `draw-bg-dlg-white` (`sqe.U`), góc
  `sqas(S, T, U, V, 30)`, tiêu đề `sqiu(draw-title-bg, 200, 24)` chữ **"Cài đặt trận"** font `sqey.x`, ô `padTop(−top − 10)`; rồi
  **`com.g.h.sqah(0, 200, 0, "default")`** rộng `296 − trái − phải`, `padTop 4`, `padBottom 6`; nếu `sqo.d()` thêm CheckBox
  **"Rung máy khi chí mạng"**; `pack()`, `setWidth(296)` [bin-Java].
- `sqah` là ba thanh trượt của mục TRẬN ĐẤU: "Bảng ghép" (50 … `sqmx.f()`, chữ "tối đa N %"), "Nhân vật" (50 … 200), "Chữ thông báo"
  (25 … 100), mốc dưới "50 %"/"200 %"/…, nút **"Mặc định"** `blue-bd-2-16` 140 × 36 `padTop 6` [bin-Java]. Một hàng (`sqah.a1`
  0x30cd428): nút trừ 32, thanh rộng `f3` (= 200) cao 44 `padLeft/Right 4`, nút cộng 32; ô giá trị rộng 56; nhãn style `default`
  (chelthm14 0b1b59) [bin-native].
- **Chỗ đặt** `sqeu.b(Stage)` (`b6` 0x2b2367c): `x = max(0, W − rộng − 8 − lề phải)`, `y = max(8, H − 48 − lề trên − cao)`; lề chỉ
  tính khi `sqo.g` (cờ tĩnh; `squ.b()`, `squ.e()`) [bin-native]. Tức góc trên phải, cách mép phải 8, cách đỉnh 48.
- **Đóng khi chạm ngoài:** `sqev.touchDown` (0x2b1d770, capture listener trên stage): đích không thuộc `sqeu` thì `sqeu.c()` (gỡ
  bảng) và ghi frame id để nút không mở lại trong cùng lần chạm [bin-native]. Chạm vẫn đi tiếp tới đích (không chặn).
- Nếu trận đang đánh boss: ô `c` của `sqae` mở `com.g.e.sqjq` (bảng "Bạch Hổ Thống Lĩnh", `com.g.sqa.Y()`) [bin-native].

Remake: `BattleSettingsPanel` dùng ảnh thanh trượt của Cài đặt (`HudSettingsSpec.Slider`), lưu "Bảng ghép"/"Nhân vật" vào
`HudPrefs`; bấm ngoài bảng (trừ nút Cài đặt) là đóng, không chặn chạm. Phần thêm của bản làm lại: âm thanh dưới ô rung máy
([sound-settings](sound-settings.md#trong-trận)); nút tròn chạy trong `[nửa nút, 200 − nửa nút]` như `Slider` của libGDX (vị trí
`(rộng − rộng nút) × tỉ lệ`), ở mức tối đa không lấn sang nút cộng. Trận đánh quái (`Opponent.IsMob`) ẩn nút trò chuyện (chủ game
10/12); khiêu chiến, xem trận vẫn có.

### Vị trí từng phần: Cài đặt trận

Hàm dựng `sqeu` (jadx, Java đủ): nền `draw-bg-dlg-white` cho lề **20 / 20 / 44 / 20** (trái, phải, trên, dưới); tiêu đề
`padTop(−44 − 10)`: hàng **cao 0**, tấm đỉnh ở **−3** ([Hàng có padTop âm](#hàng-có-padtop-âm)); `sqah` rộng `296 − 20 − 20 = 256`,
`padTop 4`, `padBottom 6` nên nội dung bắt đầu ở 44 + 0 + 4 = **48**; CheckBox `left().padBottom(8)`; lề dưới 20; `pack()` rồi
`setWidth(296)` [bin-Java].

Một hàng của `sqah` (`sqah.a1` 0x30cd428, trận: f2 = 0, f4 = 0; giả lập `captures/evidence-audit-battle/r2/A-claude/s/sqah_row.py`)
[bin-native, giả lập]. `sqah` gọi `defaults().left()`, mỗi phần là một hàng của cột duy nhất:
1. Bảng đầu: nhãn tên `left().expandX()`, nhãn giá trị `right()` (`setAlignment(16)`); ô `growX().padLeft(0).padRight(0)`. Cả hai nhãn
   style `default` = LabelStyle chelthm14 (`sqey.q`, `msdf/chelthm.fnt`, đậm) màu `sqb.p` 0b1b59 (skin 0x267ac0c…0x267b494):
   cao `ceil(cap − 2·descent)` = ceil(15,46) = **16** (`gdx_layout.py font chelthm.fnt 14`).
2. Bảng thanh: nút trừ `size(32)`, thanh `width(200).height(44).padLeft(4).padRight(4)`, nút cộng `size(32)`: cao **44**, rộng 272.
3. Bảng mốc `width(200).padLeft(0).padTop(−6).padBottom(4)`: mốc min `left().expandX()`, mốc max `right()`. Nhãn mốc do
   `sqah.a(String)` (0x30d3acc) dựng: `Label(chữ, skin, "lb-regular-14")` + `setColor(sqah.c)`, `sqah.c = new Color(0x5a6a80ff)`
   (clinit 0x30db47c): regular14 (`chelthm_regular.fnt`) cao **15**. Hàng cao max(0, 15 − 6 + 4) = 13, mốc đỉnh ở đáy thanh − 6.

Toạ độ y xuống, gốc là góc trên trái khung:

| Phần | Công thức | Nguồn | Giá trị |
|---|---|---|---|
| Khung | rộng 296, cao `48 + sqah + 6 + ô rung + 8 + 20` với `sqah` = 3 × 73 + 6 + 36 = 261 | `sqeu.<init>`, `sqah.<init>` | x = W − 304, đỉnh 48 (khi đủ chỗ), cao 375 với ô rung 32 |
| Tấm tiêu đề (24, 24, 20, 20) | `(20 + (256 − 200)/2, −3, 200, 40)` | `padTop(−top − 10)` | (48, −3, 200, 40) |
| Cột nội dung | `(20, 48, 256)` | `width(296 − trái − phải).padTop(4)` | (20, 48) |
| Hàng `sqah` thứ i | đỉnh `48 + 73i`; rộng 272 > 256, vẽ giữa cột: x = 20 + (256 − 272)/2 | `sqah.a1` | x = 12; đỉnh 48, 121, 194 |
| Nhãn tên / giá trị | `(12, đỉnh hàng, 272, 16)`, giá trị căn phải ở 284 | bảng đầu `growX` | |
| Nút trừ / thanh / nút cộng | `(12, đỉnh + 16 + 6)` 32; thanh `(48, đỉnh + 16, 200, 44)`; cộng `(252, đỉnh + 22)` | bảng thanh | |
| Mốc min / max | `(12, đỉnh + 54, 200, 15)`: min căn trái ở 12, max căn phải ở 212 | bảng mốc `width(200)`, `padTop(−6)` | |
| Nút "Mặc định" 140 × 36 | giữa khung, `padTop 6` sau hàng 3 | `sqah.<init>` | (78, 273) |
| Ô "Rung máy khi chí mạng" | `(20, 48 + 261 + 6)`, `padBottom 8` | `add(checkBox).left().padBottom(8)` | (20, 315) |
| Lề dưới | 20 | `draw-bg-dlg-white` | |

Remake: `BattleDialogLayout.SettingsPlateTop` (−3), `SettingsContentTop` (48), `SettingsInnerWidth` (256), `SettingsRowH` (73),
`SettingsMarkTop` (54), `SettingsHeight`; `BattleUiSpec.Settings.HeaderH` 16, `MarkH` 15, `MarkW` 200, `MarkTop` −6, `MarkBottom` 4.
Trước khi sửa: lề 12, cột 272, nội dung từ 30 rồi 34, nhãn cao 22, mốc ở x hàng + 36 chia hai nửa 100 và thấp hơn 6, cộng
khoảng 4 riêng.

- **Kéo/chạm rãnh** làm tròn giá trị tới **bội 5** rồi kẹp (`o.sqo.a2` 0x1cd8fcc, giả lập 52 → 50, 53 → 55, 58 → 60; chuỗi `sqeu.a7`
  0x38affc8 `round` → `c(I)` → `d(I)` → `a(v, min, max)`) [bin-native]. Remake: `BattleGeometry.SliderValue` (`BattleLayoutSpec.SliderRound`
  = 5); nút trừ/cộng vẫn bước 10 (`HudSettingsSpec.Slider.Step`, chưa đọc nút của trận).
- **"Rung máy khi chí mạng"** đọc bằng `sqlr.g54` = `"on".equals(v)` (0x12af814): **mặc định tắt** (âm thanh dùng `!"off".equals`, mặc định
  bật). Remake: `HudPrefs.CritVibrate` mặc định `"off"`. Nút "Mặc định" chỉ đặt 3 thanh về 100 (Codex), không đổi ô rung.

## Chat trong trận (`com.g.e.sqbq`)

`sqae.touchDown`: ô `d` (ô `j` của `sqad.layout` = `(W − 105 − 44, H − 44, 44, 44)`, ảnh `iconchat`) → `com.g.sqa.i()` trả
**`com.g.e.sqbq`**, gọi `sqbq.a(Stage, "Chat", sqaf, …)` [bin-native]. Không kiểm lượt.

- `sqbq extends Dialog` style `default`, modal, không kéo, tiêu đề ẩn [bin-Java]. Bảng: Label (`lb-while-bd-18`, trắng) rộng 600
  giữa; TextField `default` (chelthm16 0b1b59, nền `khung-12`) cao 36 `growX` `padTop 5`, tối đa **100** ký tự; hàng nút `OK`
  (`blue-bd-2-16`) 100 × 36 `padRight 10` và `Đóng` (`btn-gray-bd-16`) 100 × 36 `padLeft 10`, `padTop 10`; `table.pad(5)`,
  dialog `pad(10)` [bin-Java].
- `sqbq.a1` (0x29bd508): xoá chữ cũ, đặt nhãn, ô nhãn rộng `com.g.e.sqau.a(stage.getWidth())`, `pack`, `show`, **x = round((W −
  rộng)/2)**, **y = `sqbq.c()`**, focus vào ô nhập [bin-native].
- OK / Đóng (`sqbr`, `sqbs` → `sqbq.a(Z)`) chạy một trong hai Runnable [bin-native]. OK chạy `sqaf.run` (0x367b764): chữ =
  `sqbq.a()` (getText); không rỗng thì `sqmb.?.a().a(String)` = **`sqmx.a1`** (0x13cacbc) [bin-native].
- `sqmx.a1` (giả lập 01/12, `fix03emu/chat1.py`): chữ rỗng thì thôi; `sqmx.a()Z` (trường `U`) sai → chỉ `S.a(chữ, 0)` (bong bóng bên 0,
  không gửi); đúng → **`sqnh.b().k(chữ)`** (gửi gói chat) rồi `sqmx.a(sqin.d, chữ, true)` (`a3` 0x13cc168), hàm này tìm bên theo tên
  và gọi `S.a(chữ, bên)` [bin-native, giả lập].
- **Bề rộng** `sqau.a(W)` = `max(100, min(600, W − 60))` (chỉ khác 600 khi W < 660) [bin-native].
- **Chỗ đặt** `setPosition(round((W − rộng)/2), sqbq.c())` (0x29bf0b8), `sqbq.c()` = `sqag.a(sqo.g, 30)` = **30** khi màn ngang: mép dưới
  hộp cách đáy 30 (scene2d y lên); rồi `Stage.setKeyboardFocus(ô nhập)` (0x29bf858) [bin-native, giả lập `sqbq.c6`, `sqag.a1`].

Remake (sửa 01/12, bước 4): `ChatDialog` rộng `BattleGeometry.ChatWidth(W)`, neo đáy (`Edge.B`) cách đáy `BattleLayoutSpec.ChatBox.Bottom`
= 30, focus ô nhập ngay khi mở (`EventSystem.SetSelectedGameObject` + `ActivateInputField`). OK gọi `IBattleSource.Say(chữ)` (giữ như cũ,
remake không có cờ `U`) và hiện bong bóng bên 0 (`BattleScreen.Say`).

### Vị trí từng phần: Chat trong trận

- **Nền** là WindowStyle `default` của skin: `background` = NinePatchDrawable(`sqk.aF`) = `ui/window_bg` 30, 30, 30, 30, có
  `setMinSize` (skin 0x2684470, 0x2684898…0x2684fc4) [bin-native]. `sqbq` gọi `super("", skin, "default")` [bin-Java].
- **Lề:** `sqbq` gọi `add(table)` trên chính Dialog, nên bảng vào hàng 1, cột 1 (`contentTable` ở hàng 0 cột 0, `buttonTable` hàng 1
  cột 0, `defaults().space(6)`): +6 trái, +6 trên dù các ô kia rỗng. Cộng `pad(10)` của Dialog và `table.pad(5)`: nội dung cách
  trái và trên **21**, cách phải và dưới **15** (5 + 10).
- **Nhãn** `lb-while-bd-18` (chelthm 18): cao một dòng `cap − 2·descent` = 19,875 → Table làm tròn lên **20**
  (`scripts/gdx_layout.py font chelthm.fnt 18`). Ô rộng 600 `center()`, nhãn không gọi `setAlignment` nên chữ **căn trái** (mặc định
  của Label) [bin-Java].

| Phần | Công thức (y xuống) | Nguồn | W 1068 (nhãn 600) |
|---|---|---|---|
| Khung `window_bg` | rộng `21 + nhãn + 15`, cao `21 + 20 + 5 + 36 + 10 + 36 + 15` = 143; `x = round((W − rộng)/2)`, đáy cách đáy màn 30 | 0x29bf0b8, `sqbq.c()` | (216, 327, 636, 143) |
| Nhãn "Chat" | `(x + 21, y + 21, nhãn, 20)`, căn trái | `table.add(label).width(600)` | (237, 348, 600, 20) |
| Ô nhập `khung-12` | `(x + 21, y + 46, nhãn, 36)` | `padTop(5).height(36).growX()` | (237, 373, 600, 36) |
| Nút OK 100 × 36 | hàng nút 220 rộng giữa cột: `x + 21 + (nhãn − 220)/2`, `y + 92` | `padTop(10)`, `padRight(10)` | (427, 419) |
| Nút Đóng 100 × 36 | OK + 120 | `padLeft(10)` | (547, 419) |

Remake: `BattleDialogLayout.Chat(nhãn)`, `ChatInsetStart` (21), `ChatInsetEnd` (15), nền `DialogSpec.Notice.Frame` (`window_bg`, 30),
`BattleUiSpec.Chat.LabelH` = 20. Trước khi sửa: nền `panel_dialog_white`, 630 × 139 tại (219, 331), nhãn cao 22 căn giữa.

## Bong bóng chat (`com.mh.sqch`)

Trận dùng một `sqch` duy nhất `sqmx.S`, **không có hàng đợi** (hàng đợi 5 câu là của `sqkq` trên bản đồ, [map-players](map-players.md)):
câu mới thay câu cũ. Toàn bộ số dưới đây chạy thẳng mã arm64 trong bộ giả lập (scratchpad `fix03emu/`: `y35.py`, `ch2.py`, `ch3.py`,
`ch6.py`, `fk.py`) [bin-native, giả lập].

- **Dựng** `sqmx.y35` (0x13fa4cc, gọi từ bố cục `sqmx.i()`): `i()`/`h()` của `sqll` = hộp `{A, B, C, D}` (= `d_()`, `l()`, `m()`, `n()`
  của `sqfk`, giả lập `fk.py`: x, y, rộng, cao) của bên 0 / bên 1. `S = new sqch(i.x, i.y, e, 20)` với **`e = (h.x + h.w − i.x)/2`**,
  rồi `S.a(h.y − i.y)` (ghi `g`, không dùng khi vẽ). Hàm dựng Java: `b(x, y, e, 20)`, `e = rộng`, `f = x`, `d = y + 20`. Bố cục lại là
  dựng lại, câu đang hiện mất.
- **`sqch.a(chữ, bên)`** → `a(chữ, bên, 100, 20)` (`a2` 0x94a81c): `a = 100` (tick), `c = bên`, gói chữ ở **`e − 12`** bằng `sqey.I.a`,
  cao **`D = số dòng × sqey.I.b() + 12`** (`sqey.I` = regular16, cao dòng 20), `C = e`, `B = d − 20 = y`, **`A = f − 50`** (bên 0) hoặc
  **`A = f + 2e + 50`** (bên khác 0).
- **Vẽ** `a_3` (0x94ab60), ba lớp theo thứ tự: khung `x = max(4, min(W − C − 4, A − C/2))`, `y = B − D`, `C × D`; đuôi tại
  `(A + 56, B)` (bên 0) hoặc `(A − 64, B)` (bên khác), không kẹp; chữ đen `sqey.I.a(sql, chữ, C − 12, x + 6, y + 4, 1)` (căn giữa), rồi
  trả màu WHITE.
- **Ảnh**: khung vẽ qua `sqkn.a(sql, 0, x, y, w, h)` (0x1083588) = NinePatch `sqkn.i[0]` = **`bubble_chat`** lề 10; chỉ khi ảnh chưa nạp mới
  rơi về NinePatch `sqk.aI` (`ui/chat_bubble.png`). Đuôi `sqkn.a(sql, 0, x, y)` (0x108408c) = `com.mh.d.sqa.b(0)` = **`bubble_chat_tail`**
  vẽ neo 17 (TOP|HCENTER) ở `(x, y − round(3.0))` [bin-native, giả lập; ảnh dự phòng `ui/chat_bubble*.png` chỉ là nhánh thiếu ảnh].
- **Thời gian**: tick `a_4` trừ `a`, về 0 thì `b = null`: 100 tick (4 s), biến mất ngay, không mờ.
- **Lớp vẽ**: `sqmx.a40` vẽ đồng hồ → `S` (0x1427338) → số nổi → banner hết trận.

Remake (01/12, bước 4): `Core/Battle/Presentation/BoardFx.cs` `BattleBubble` (tuổi, `Width`, `Height`, `Wrap`, `Place`), `BattleBubbleView` (NinePatch
`bubble_chat` lề 10, đuôi `bubble_chat_tail`, chữ regular16 đen), hằng `BattleLayoutSpec.Bubble`, `BattleUiSpec.Bubble`. Điểm neo = chỗ
đứng (home) của hai bên lúc bố cục: `i.x` = x hộp bên 0, `i.y` = đỉnh hộp bên 0, `h.x + h.w` = mép phải hộp bên 1. Chưa có gói chat
của đối thủ nên chỉ bên 0 dùng tới.

## Hiệu ứng vũ khí trong trận

- Người chơi trong trận là `sqeb`, dựng bởi `sqll.c6` từ `sqcc` của người đánh với các `sqci` của `sqbr` ([battle-screen](battle-screen.md#hai-nhân-vật-trong-trận)).
  Chỉ `com.mh.sqci.a` (0x95b030) gọi `af.sqg` và mã hiệu ứng là `af.sqi.a(sqci.N)`, nên **mọi `sqci` dựng từ một `sqcc` đều vẽ quầng,
  vòng hệ và sao +16 như trên bản đồ**, cùng bảng bậc, cùng khung vũ khí đang vẽ ở mọi động tác (đứng, vung 1, chém 2, trúng đòn 7,
  về 9, thua 8, niệm 6) [bin-native, [character-sprites](character-sprites.md#khi-dùng-vũ-khí)].
- **Tỉ lệ:** quầng và vòng hệ theo tỉ lệ vẽ lớp vũ khí (`s11/s10` của `sqci.a`), tức theo tỉ lệ nhân vật trong trận; sao tính theo đơn vị
  logic nên không đổi [character-sprites].
- Không thấy lớp trận nào (`sqmx`, `sqll`, `sqeb`) gọi thêm hiệu ứng theo cấp cường hoá [bin-native: `strref` chữ ký `af.sqg`/`sqi`
  chỉ ở `sqci`].

Remake: `FighterView` dùng `CharacterRig.Show(bản ghi)` nên `weaponLevel`/`weaponElement` của nhân vật bật `WeaponFxView` như bản đồ;
mock `battle-wfx:<cấp>:<hệ>[:<tấm vũ khí>]` (mặc định 83100).

## Động tác hai bên trong remake

Theo [battle-fighters](battle-fighters.md): `Core/Battle/Presentation/FighterMotion.cs` là máy trạng thái của `sqeb` (người chơi) và `sqed`
(quái), hằng ở `BattleFighterSpec`; `FighterView` vẽ (nhân vật qua `CharacterRig.Pose`, quái qua `FxView`, lửa giận `9200`, khiên
`9207`, quả cầu `9210`, chữ `txt_miss`/`txt_block`).

- **Chỗ đứng tay đôi** là chỗ 2 và 5 (`BattleViewSpec.FighterSlotPlayer/Opponent`): (232, 420) góc dưới-trái hộp người chơi, (860,
  420) góc dưới-phải hộp quái trên 1068 × 500. Hộp người chơi là khung 168 × 162 vẽ nửa cỡ (84 × 81), neo góc dưới-trái của khung.
  So với `s0.png` (Bảng ghép 50 %), chân nhân vật lệch khoảng 7 đơn vị sang phải (trước là ~14 bên phải ở chỗ 0); phần còn lại phụ
  thuộc bậc tài nguyên và `m()` (Còn mở trong battle-fighters).
- Ăn kiếm: `BattleController.ClearWave` gọi `FighterView.Attack` của bên vừa tráo cho mỗi đợt có viên kiếm, với `flags[2]`
  (`MoveResult.ColorFlag`) và "nộ đầy" chụp lúc nhận kết quả. Số sát thương vẫn hiện lúc áp kết quả như trước.
- Tư thế niệm: `BattleController.CastSkill` gọi `FighterView.Cast()` ngay trước `SkillCaster.Cast` (móc nhỏ, không sửa `SkillCaster`).
- Thua: bên hết máu vào động tác thua (nhân vật 8, quái 4 nháy).
- Thứ tự vẽ: `BattleStage.Step` đưa bên phải lên trên khi nó vung, lao hoặc về, không thì bên trái.

## Sửa 30/11 đêm

- Túi trong trận cuộn dọc (`sqm.a` 0x2853ea8 `setScrollingDisabled(true, false)`); bảng chi tiết vật phẩm cuộn dọc (`sqcl.java:85`).
- Cài đặt trận: thanh trượt kéo và chạm vào rãnh được (`sqev.touchDown` 0x38acfbc, `touchDragged` 0x38adc80); "Chữ thông báo" lưu vào
  `HudPrefs.NoticeScale` (khoá game `match_text_land/port`) và nhân vào cỡ biển lượt (`o.sqo.a(I)`, kẹp 25–100); mức tối đa "Bảng
  ghép" theo màn (`sqmx.f()` 0x13e5550); ô "Rung máy khi chí mạng" luôn có trên điện thoại (`sqeu.java:58`, `sqo.d()` 0x25b4904),
  dưới bảng, căn trái, `padBottom 8`, lề ảnh 6.
- Hộp Kỹ năng: lưới trong ScrollPane 300 × 222 chỉ cuộn dọc, nội dung cao `47·n + 62` (đủ 27 kỹ năng = 6 hàng).
- Bong bóng chat `sqch` **chưa dựng**: đọc được NinePatch `sqk.aI`, đuôi `sqk.aJ` (Texture), chữ `sqey.I` màu BLACK rồi trả WHITE,
  `a(String, I)` → `a(String, I, 100, 20)` (rộng gói chữ 100, 20), hàm dựng `b(x, y, w, 20)`, `d = l() + 20`; tick `a_4` đếm `a` về 0 rồi
  xoá chữ; trong `a_3` (0x94ab60) có các hằng 4, 50, 70, 6 chưa gắn nghĩa. Còn thiếu toạ độ vẽ: chạy `sqch.a_3` trong trình giả lập
  với hook vẽ (`audit-battle/forkC/draw.py`).

## Hộp kết quả sau trận (`com.mh.sqdn`)

Đọc 01/12 bằng giả lập (scratchpad `fix08b/emu/`: `b2all.py` vẽ, `h5.py`/`eh.py` đếm, `a6t.py`/`b7t.py` lên cấp và quấn thanh, `dd.py`/`dd2.py`
lấp lánh, `sqds2.py` vạch, `lfD.py`/`lfd.py` mở và đóng, `gag.py` nút) và hàm dựng Java của `sqdn` [bin-native, giả lập, bin-Java].

### Khi nào hộp hiện

- `sqlf.l` = `sqmb.g != 9` (`sqmb.v` 0x1313b8c; `sqmb.g` = byte thứ hai của `s2c/22`, trận quái = 0). `sqma.b` ghi `l = (i != 2)` rồi gọi
  `o()` → `sqmb.v()` ghi đè.
- Về bản đồ, `sqiq.m_` → `sqlf.a(IZ)` → `sqli.run` → `sqlf.D()` (0x1139a14): khi `l`, `sqdn.n`, `sqdn.m` khác null và cảnh là `sqir` (bản đồ):
  `sqir.s = true`, tạo lệnh `sqmf("Đóng", 113)` gắn vào thanh điều khiển `com.g.t.sqag` (`a(sqd)`, `a(sqfx, sqd)`), dựng `new sqdn(1, sqin.f)`,
  `C.a(dn)` hiện hộp. Vậy hộp hiện **sau** banner thắng/thua (51 + 15 tick) và sau khi bản đồ nạp xong.
- Nút "Đóng" **không thuộc hộp**: là nút lệnh của HUD bản đồ (`com.g.t.sqag.a`, một `com.g.c.sqa`), xem
  [Nút lệnh của HUD](#nút-lệnh-của-hud-comgtsqag) và [Đóng hộp](#đóng-hộp-commhsqlfd-113). Hộp không tự đóng; không có nút trong hộp
  (`a(null, true)`, `b(null, true)`). Cảnh không phải `sqir` thì hộp vẫn hiện nhưng không có nút đóng (giả lập REA mù).

Remake: `BattleController.Reward` (lấy từ `MoveResult.Reward` khi `End`), `BattleScreen.OnLeft` gọi `Finished` rồi, khi
`ResultRules.Shows(Kind, reward)`: màn đang hiện là `WorldScreen` (= cảnh `sqir`) thì `WorldScreen.ShowResult` (mở hộp, đặt hộp **dưới** lớp
HUD vì `sqdn` vẽ bằng `sql` trước `Stage.draw`, đổi nút lệnh HUD thành "Đóng"); màn khác thì chỉ `ResultDialogView.Open`, không có nút đóng.

### Dữ liệu của hộp

- `sqpv.a53` 0x18cdac4 đọc 4 `i32` của `s2c/19` end = 1: thứ 1 → `sqsz.w`, 2 → `y`, 3 → `x`, 4 là số cặp `n`; `z` = 0. Rồi `n` cặp
  `{from, to}` vào `A`, `B`.
- `sqnc.w69` gọi `sqnc.a48(won, w, x, y, z, A, B)` (các ô ngăn xếp `[x29 − 0x58…0x80]` ghi ngay sau từng `GetIntField`). Giả lập `a48`:
  `k = won == 1 ? a − b : 0`, `l = c`, `m = A`, `n = B`, `o = (won == 1)`, `p = d`, `q = b`, `nc.i = won`.
- Lúc vào trận `com.f.sqa.a46` ghi `sqdn.h = sqcc.P` (EXP), `i = sqcc.M` (cấp), `j = sqcc.N`.
- Hàm dựng `sqdn(1, sqin.f)`: `Q = k`, `R = l`, `S = q`, `W = h`, `X = j`, `Y = k + q`, `Z = l + p`, `T, U, V = Q, R, S`, `aa = W`, `ab = X`,
  `ad = i` (cấp), `K = m[0]`, `L = n[0]` (bảng mốc bắt đầu từ cấp hiện tại), tiêu đề `o ? "Thưởng" : "Điểm Phạt"`, hình `sqdw.a(o ? 9213 : 9214)`.
- HP và mức tối đa thanh 3 lấy từ `sqin.f` lúc dựng hộp (`sqcc.t`, `s`, `O`).

Remake: `BattleReward` (`Exp` = i32 thứ 1, `Money` = thứ 2, `Bonus` = thứ 3, `Extra` = `z`, `From`/`To`, `Before`, `Now`; Online: `Money` =
điểm thanh vàng của BattleEnd, `PointsEnd` = thanh vàng sau trận, xem [Đếm dần](#đếm-dần-commhsqeh)), đọc gói bằng
`BattleMessages.Reward(won, PacketReader)`, `Gain` = `sqdn.k`; hộp lấy nó từ `BattleFlow.Reward` lúc lấy gói hết trận (tick T,
[dòng thời gian](battle-screen.md#hết-trận-dòng-thời-gian)) qua `BattleController.Reward`. Bản offline:
`Dev/OfflineReward.cs` (số của trận run4: +8 EXP, +4, bảng (150, 300)…).

### Đếm dần (`com.mh.sqeh`)

Mỗi tick `sqdn.h()` (0xaa00fc): `N++`; `T = sqeh.a(Q, N)`, `U = sqeh.a(R, N)`, `V = sqeh.a(S, N)`; `a(sqeh.a(W, Y, N))`; `b(sqeh.a(X, Z, N))`;
rồi tick ba lấp lánh. `sqeh.a(n)` (hằng `a = b = 25`): 0 tới tick 25, rồi `1000 − (25 − k)² · 1000 / 625` (k = n − 25, chia nguyên): 79, 154,
226, 295, 360 … 999, 1000 ở tick 50. `sqeh.a(v, n) = v − v · p / 1000` (con số "+N" **giảm** về 0), `sqeh.a(x, y, n) = x + y · p / 1000`
(thanh EXP chạy từ `W` thêm `Y`). Đoạn `af`/`ac` (10 tick rồi `a(ae)`) không có tác dụng vì `ae` null.

- `a(long v)` (0xaa432c), EXP: còn `v > L` và còn cặp: `H++`, `K = O[H]`, `L = P[H]`, `ad++`; **chỉ khi `ah` còn null** (lần vượt mốc đầu
  tiên của hộp) mới dựng hai lấp lánh `ah` (giữa thanh EXP) và `ai` (`(v.a + 42, v.b + 7 + sqey.c.a())`), gọi `a()` cho cả hai và
  `sqkc.b()` (= `sqnj.a("ui_level_up")`, 0xaa8aa8) một lần; `ah` có rồi thì bỏ qua cả ba (vượt 3 mốc một lúc cũng chỉ một lần). Rồi
  `aa = max(K, min(MAX_INT, v))`. Giả lập `a6chk*.py`, `kcb.py` (`captures/evidence-fix789/08-result-*.out`).
- `b(long v)` (0xaa9200), thanh 3: `O = sqcc.O`; `O ≥ 1` và `v ≥ O` thì `v %= O` (250/100 → 50), và chỉ lần quấn đầu (khi `ag` null) dựng
  và `a()` lấp lánh `ag` (giữa thanh 3); `ab = max(0, v)`. Giả lập `b7chk.py`.

Remake, chế độ Online (khác game gốc có chủ ý): thanh 3 là **thanh vàng** của server
([games/README.md › Thanh vàng](../../games/README.md#thanh-vàng)). `X` = thanh vàng trước trận, `Z` = điểm thanh vàng của BattleEnd
(`BattleReward.Money`, cũng là số của dòng hạt đậu), `O` = mức đầy trong CharacterInfo tới sau trận. Server tự đổi thanh đầy lấy
thưởng nên số sau trận có thể nhỏ hơn `X + Z` (đã trừ một hay nhiều lần mức đầy), hoặc lớn hơn mức đầy (chưa đổi được vì ví tiền
đã chạm trần). Khi đã có CharacterInfo sau trận (`BattleReward.PointsEnd`), `ResultDialogModel.SetServerPoints` thay cho phép
chia dư của `b(long v)`:

- số lần quấn tối đa = `(X + Z − số sau trận) / O` (số lần server đã đổi); thanh chạy `v` như game gốc, mỗi lần `v` qua một mức
  đầy thì trừ một mức đầy cho tới khi hết số lần đó, lần quấn đầu dựng lấp lánh `ag` như game gốc;
- server không đổi thì không quấn: số vượt mức đầy vẫn hiện nguyên (`10.050/10.000`), phần đầy kẹp trong rãnh
  (`ResultBars.Clamped`, tính 64 bit, không gập `w %= 202` và không tràn 32 bit của `sqdn.b`);
- tick cuối của phần đếm (‰ = 1000) đặt đúng số server báo, kể cả khi mức đầy vừa đổi hay số trước trận đã cũ.

`PointsEnd` rỗng (Offline, gói của game gốc, CharacterInfo chưa tới lúc hộp mở): giữ nguyên `b(long v)` và phép tính bề rộng của
game gốc ở trên.

### Bố cục hộp

Màn 1068 × 500, `sqey.J.b()` = 22, `sqey.I.b()` = 20, `info/icon_exp` cao 20 → hộp 242 × 269 ở (413, 115). Toạ độ dưới đây tính từ góc hộp
`(X, Y)`; thứ tự là thứ tự vẽ của `sqdn.b(sql)` (0xa7bc20):

| Phần | Vẽ |
|---|---|
| Khung | NinePatch `sqk.Y` = `ui/panel_plain` lề 20 ở `(X − 15, Y, 242 + 30, 269)` |
| Dấu thắng/thua | `9213`/`9214` động tác 0 bước 0 (chia 2, không trong `sqdw.d`), neo 40 (đáy-phải) ở `(X + 237, Y + 264)`; thiếu tấm thì ô 0/3 của `text_win`/`text_lose` |
| "Cấp: N" | `sqey.J` đen, căn trái, `(X + 8, Y + 7)` |
| Ba rãnh | `x1/ui/hud_bar_trough` 202 × 22 ở `(X + 30, Y + 34 / 60 / 86)` |
| Thanh | vùng `(0, 0, w, 20)` của `hud_bar_hp` / `hud_bar_exp` / `hud_bar_gold` ở `(X + 30, rãnh + 1)`; HP `w = 202·t/s` nhân và chia **32 bit** (`mul w` 0xa82d84, `sdiv` 0xa830a8: tràn khi `202·t` ≥ 2³¹), EXP `w = 202·‰/1000` (32 bit 0xa88c58, không tràn) với `‰ = (aa − K)·1000/(L − K + 1)` kẹp 0…1000 (`o.sqh.a(JJJ)` 0x1cbe07c; khoảng `L − K + 1 < 1` thì **1000**, 0x1cbe114), thanh 3 `w = 202·ab/O` nhân và chia **32 bit** (`mul w` 0xa8ea10, `sdiv` 0xa8ed34) rồi **`w > 202` thì `w %= 202`** (0xa8f044, 0xa8f310). Số 202 là `M.getWidth()` của rãnh `com.d.sqk.M` (vẽ `tex` ở ba vị trí rãnh); remake lấy bề rộng ảnh rãnh (`ResultDialogModel.Trough`), chỉ có bản x1 202 px (giả lập `captures/evidence-fix789b/a9/bars-native.out`) |
| Chữ thanh | `sqey.t` (chelthmbd 14 trắng viền đen) căn giữa ở `(X + 131, rãnh + 1)`: `t/s`, `"17,2%"` (`o.sqh.a(I)` = ‰/10 + "," + ‰%10 + "%"), `ab/O`; số nhóm nghìn bằng "." (`sqte.a`) |
| Biểu tượng | `i-heart`, `i-star`, `i-bean` neo 33 (đáy-giữa) ở `(X + 17, đáy rãnh)` |
| Vạch | `sqds.a(sql, X + 3, Y + 116, 236)`: 26 đoạn thẳng màu (`BattleResultSpec.Rule`); mỗi đoạn `sql.e(IIII)` 0x257d980 = `ShapeRenderer.set(Line)` rồi `line(x1, y1, x2, y2)` (giả lập `sqle.py`), không có `glLineWidth` trong code nên dày **1 điểm ảnh màn hình**; dài `|Δ|` theo luật GL_LINES, đoạn dài 0 (4 đoạn ở 7, 8, 227, 228) không vẽ |
| "Điểm Thu Thập" | `sqey.J` đen ở `(X + 8, Y + 122)` |
| Dòng hạt đậu | `i-bean` đáy-giữa `(X + 17, Y + 164)`, `"+U"` `sqey.I` đen ở `(X + 29, Y + 164 − 20 + 3)` |
| Dòng EXP | `i-star` ở `(X + 17, Y + 189)`, `"+T"` ở `(X + 29, Y + 172)` |
| Tiêu đề | "Thưởng"/"Điểm Phạt" `sqey.J` đen ở `(X + 8, Y + 199)` |
| Dòng thưởng | `i-star` ở `(X + 17, Y + 241)`, `"+V"` ở `(X + 29, Y + 224)` |
| Lấp lánh | `ah`, `ag`, `ai` |

### Vị trí từng phần

Ví dụ trên màn 1068 × 500 (hộp ở `X = 413`, `Y = 115`, cao 269), y xuống từ mép trên. Cột "Địa chỉ" là lệnh vẽ của từng phần trong
`sqdn.b(sql)` (0xa7bc20) hay `sqag`; remake: `ResultLayout`, `ResultDialogView`, `HudActionButton`.

| Phần | Công thức | Địa chỉ | Ví dụ |
|---|---|---|---|
| Khung `panel_plain` lề 20 | `(X − 15, Y, 242 + 30, H)` | 0xa7cc20 | (398, 115, 272, 269) |
| Dấu 9213/9214 | neo 40 ở `(X + 242 − 5, Y + H − 5)` | sau khung | (650, 379) |
| "Cấp: N" `sqey.J` đen | trái `(X + 8, Y + 7)` | 0xa81030 | (421, 122) |
| Rãnh HP / EXP / thanh 3 | `(X + 30, Y + 34 / 60 / 86)`, 202 × 22 | 0xa82618 (HP) | (443, 149 / 175 / 201) |
| Thanh HP / EXP / 3 | `(X + 30, rãnh + 1)`, `w × 20` | 0xa84114 (HP), `sdiv` 0xa830a8 / 0xa8ed34 | (443, 150 / 176 / 202) |
| Chữ thanh `sqey.t` | giữa `X + 131`, trên `rãnh + 1` | | (544, 150 / 176 / 202) |
| Biểu tượng tim / sao / đậu | neo 33 ở `(X + 17, đáy rãnh)` | | (430, 171 / 197 / 223) |
| Vạch 26 đoạn | `(X + 3, Y + 116)`, dài 236 | `sqds.a` | (416, 231) |
| "Điểm Thu Thập" | `(X + 8, Y + 122)` | | (421, 237) |
| Dòng đậu: hình / số `U` | hình đáy `(X + 17, Y + 164)`; số `(X + 29, Y + 147)` | số 0xa960cc… (`d(int)`) | (430, 279) / (442, 262) |
| Dòng EXP: hình / số `T` | `(X + 17, Y + 189)`; `(X + 29, Y + 172)` | | (430, 304) / (442, 287) |
| "Thưởng" / "Điểm Phạt" | `(X + 8, Y + 199)` | | (421, 314) |
| Dòng thưởng: hình / số `V` | `(X + 17, Y + 241)`; `(X + 29, Y + 224)` | | (430, 356) / (442, 339) |
| Nút "Đóng" (HUD) | `x = (int)((W − 140)·0,5)`, đáy cách 20 (y lên), 140 × 42; dọc `272 + R` khi `Q` | `sqag.layout` 0x36a3158, vẽ 0x36aa72c | (464, 438) |
| Chữ "Đóng" chelthm16 trắng | giữa `x + 70`; bấm thì thấp 2 | `sqa.a(Batch,…)` 0x27e5ccc | giữa 534; bấm +2 |

Kiểm mock 02/12 (`captures/evidence-battle-end/mock-reward/`, 2307 × 1080 = 2,16 điểm ảnh mỗi đơn vị): mép trái nút ở 1002 (464 × 2,16),
chữ giữa ở 1151,5 (giữa nút 1153), chữ bấm thấp 4 điểm ảnh (2 đơn vị).

### Số của ba dòng (`com.mh.sqdn.d`)

`sqdn.d(int)` (0xa9ee34), gọi cho `T`, `U`, `V` ở 0xa960cc, 0xa9841c, 0xa9bfec (`sqey.I` đen):

- `n ≥ 1` (`cmp w21, 1; b.lt` 0xa9eecc): `"+" + n` (0xa9f458, 0xa9f628, 0xa9f7a0);
- `n == 0`: hằng `cs[25]` = `20 20 20 30` = **ba dấu cách rồi `0`** (0xa9f190);
- `n < 0` (`tbnz w21, #31` 0xa9f168): `String.valueOf(n)` = `"-N"` (0xa9f2c0).

Ba số đếm lùi về 0 nên mọi dòng kết thúc ở `"   0"`. Remake: `ResultText.Row` (`BattleResultSpec.Text.Zero`), số theo `CultureInfo.InvariantCulture`.

### Nút lệnh của HUD (`com.g.t.sqag`)

- **Chủ nút.** `com.g.t.sqag` là thanh điều khiển cảm ứng của bản đồ (phím ảo, nhảy, chém, đổi mục tiêu); trường `a` là nút lệnh
  `new com.g.c.sqa("Chọn", sqey.r)` (hàm dựng Java). `sqag.a(sqd)` (0x36b1fc4) đặt `b = lệnh != null && lệnh != com.f.sqa.o` rồi, nếu lệnh là
  `sqmf`, đổi chữ nút. `draw` (0x36aa72c) chỉ vẽ nút khi `b`. Lệnh riêng của bản đồ `sqir.a` = `com.f.sqa.o` (hàm dựng `sqir`), nên bình
  thường nút **ẩn**.
- **Ảnh.** `com.d.sqk.ab` = NinePatch(`ui/btn_blue.png`, 14, 14, 14, 14), bấm `com.d.sqk.ac` = `ui/btn_blue_pressed.png` (0x24289ac,
  0x242918c); `sqa.a(Batch, x, y, bấm)` (0x27e5ccc) vẽ `bấm ? ac : ab` ở `(x, y, rect.w, rect.h)`. Rect vẽ là `max(140, chữ + 30) × 42` của
  hàm dựng với "Chọn"; `a(String)` không tính lại, nên "Đóng" vẫn 140 × 42.
- **Ô bấm.** `sqag.layout` (0x36a2698): `c = ((W − 140)·0,5, Q ? 272 + R : 20, 140, 42)` (y lên); `draw` cắt `(int)(c.x + getX)`, `(int)(c.y +
  getY)`, `sqag` đặt ở (0, 0). Remake `HudActionButton.At`.
- **`Q`, `R`.** Ghi trong `sqag.a(FFZ)` (0x36a468c): `Q` = đối số thứ ba, `R = sqag.a(F)(H)` (0x36a1db8) = `max(0, round(H·60/889) − 60)`
  (`fmul`/`fdiv` 0x36a1f3c–0x36a1f44, `sub w4, w21, 0x3c` 0x36a2040, 60 = `sqag.m`, 889 = `sqag.n`). `sqag.a(FFZ)` chỉ được gọi từ
  `sqlf.a(IIZ)` (0x112dc4c, giả lập), mà `sqai.show` (0x7b1f30, giả lập) gọi với `com.tlgdx.twelvelord.sqo.g`; `sqo.a(ZII)` (0x25b5e28) ghi
  `g` = đối số đầu, lấy từ `OrientationPolicy.b()` (`sqo.e` 0x25b5374) = chế độ **dọc**. Màn ngang (điện thoại): `Q` sai, `R` = 0, đáy cách 20.
  Remake: `Q` = `HudPrefs.Orientation == MapViewSpec.PortraitOrientation`, `R` = `HudActionButton.PortraitLift` (phép tính float như binary).
- **Chữ.** `sqey.r` = chelthm16, `setColor(WHITE)`, rồi `sqd.a(sqb.p)` (#0b1b59); như các nút `com.g.c.sqa` khác (Vào game/Thoát,
  [bảng màu](ui-colors.md)) không có viền thấy được. Giữa `x + w/2`, đỉnh chữ `y + h/2 + sqd.b()/2` (y lên), bấm thì thấp 2 (giả lập 230 so
  với 228). Remake: chữ `Art.heading` 16 trắng, `MiddleCenter`, bấm dịch xuống `PressDrop` = 2.
- **Bấm.** `com.g.t.sqap.touchDown` (0x369ae50) trong ô `c` khi `b` thì `button.a(true)`; `touchUp` (0x369e2d4) `button.a(false)` và **chỉ khi
  còn trong ô** gọi `sqag.b()` (0x36b33c8) = `x.d(−1, y.a())`. Remake: `HudActionPress` (nhấn đổi ảnh và hạ chữ, nhả trong ô mới bắn).
- Remake: `HudActionButton` thuộc `HudControls` (lớp HUD, không thuộc hộp), `WorldHud.SetAction` / `ClearAction`; hằng
  `HudControlsSpec.Action`. Lệnh riêng của bản đồ: từ 04/12 có "Vào" (101) khi đứng ở cổng (`WorldScreen.ShowGateCommand`,
  [map-travel](map-travel.md#hộp-chờ-và-nút-vào-video-mt1)); "Nói Chuyện", "Nhặt" của `sqir` chưa có, nên ngoài cổng trả nút là ẩn.

### Đóng hộp (`com.mh.sqlf.d`, 113)

`sqlf.D()` (0x1139a14) chỉ chạy khi `sqlf.l`, `sqdn.m`, `sqdn.n` khác null; nhánh HUD chỉ khi `sqlf.m.p instanceof sqir`: `sqir.s = true`,
`new sqmf("Đóng", 113)` (0x113b928, mã `mov w10, 0x71` 0x113b82c), `t.a(sqd)` (0x113bfb0), `t.a(sqlf, sqd)` (0x113c324), rồi dựng và hiện hộp
(`C.a(sqfg)` 0x113bd20). Bấm nút → `sqlf.d(−1, 113)` (0x113f2d4, `cmp` 0x113f3f8), theo thứ tự (giả lập hai bên, `d113.log`):

1. `((sqir) m.p).s = false`. Không tìm được chỗ đọc `s` (trace `sqir` không ra tên trường); remake: `WorldScreen._result != null`.
2. `t.a(sqir.a)`, `t.a(sqlf, sqir.a)`: trả lệnh và bộ nghe của bản đồ (`sqa.o` → nút ẩn). Remake `WorldHud.ClearAction`.
3. `C.e(−241219)` (0x114534c → `sqaf.e` 0x76e964): hộp đang trên cùng thì `a_(false)`, không thì gỡ khỏi ngăn. Remake `ResultDialogView.Close`.
4. `sqlf.v()` (0x1150828, giả lập): ghi log "[QUEST] Check complete quests", **`sqcf.b()` rồi `sqfr.d()`** (xoá cờ phím, hai đệm và bảng phím
   của nhân vật), rồi hỏi `sqmo.a()` (nhiệm vụ xong → "[QUEST] Has completed quest …", có thể mở hộp và đặt `B`), `sqmo.b()` (→ `h(mã)`),
   `sqmo.c()`. Remake: `PlatformBody.ReleaseKeys` (= `ClearKeys` + `ClearKeyTable`, như đường ra khỏi thang); phần nhiệm vụ còn mở.
5. `if (!B)`: `sqlf.E()` (0x1160f60, giả lập): `sqin.n` (danh sách món nhận) có phần tử thì mở `com.mh.s.sqb("Bạn nhận được: ", sqin.n)` với nút
   `sqmf("Đóng", 120)`; rồi `sqcc.M != sqdn.i` (cấp đổi) thì `sqnh.B()` (0x164231c) xếp **`c2s/31` không thân** (0x1642628) và `sqdn.i = M`
   (0x11472d0). Remake: chưa có (xem Còn mở).
6. `sqir.x()` (0xf5d810, giả lập): `P` sai thì về ngay; `P` đúng thì duyệt `sqjl.h` và ép kiểu từng `sqhj`, không ghi trường, không gọi hàm:
   **không có tác dụng thấy được**. Remake: không cần.
7. `sqdn.i()` (0xaac4c4): `m = n = null`. Remake: dữ liệu đi theo `ResultDialogView`, huỷ cùng hộp.

Remake: `WorldScreen.CloseResult` (2 → 3 → 4). Hộp đóng bằng đường khác (`ResultDialogView.CloseShown` khi rời màn, vào trận mới, hết phiên)
thì `ResultDialogView.Closed` cũng trả nút HUD (không để nút "Đóng" mồ côi) nhưng không xoá phím.

### Khi mức tối đa bằng 0

- **HP max = 0** (`sqcc.s`, 32 bit): `cbz w8` 0xa830a4 ném `ArithmeticException` ở bề rộng thanh HP; khung, dấu, "Cấp", rãnh HP đã vẽ.
- **Thanh 3 max = 0** (`sqcc.O`): ném ở 0xa8ed40 trước thanh 3; mọi thứ trước đó (tới biểu tượng đậu) đã vẽ.
- **Thanh 3 max < 0**: không chặn: bề rộng âm đi vào `sql.b` (0xa90538) → `sql.a(Texture, 0, 0, w, 20)` rồi `SpriteBatch.draw(vùng, …, w, 20, …)`
  với `w` âm (giả lập `sql.b55` 0x258d61c), và chữ `ab/O` vẫn vẽ (0xa926c8).
- `b(long)` (0xaa9200) **không** quấn khi `O < 1`: `cmp w8, 1; b.lt` ở 0xaa9660 (giả lập lại 02/12: `O` = 0, −5 với `v` = 0, 50, −3 không quấn,
  không lấp lánh; `O` = 1, `v` = 1 quấn). REA mù đúng, báo cáo Claude (quấn khi `J ≥ O` không chặn) sai.

Remake (chọn): không chép lỗi, chép **hình thấy được**: `ResultDialogModel.HpStops` / `PointsStops` (so `(int)max == 0` như `cbz w8`), và
`ResultDialogView.Cut` ẩn mọi phần vẽ sau chỗ ném (theo thứ tự con của hộp = thứ tự vẽ). Hộp vẫn tick và nút HUD vẫn đóng được. `O < 0`: chữ
`ab/O` hiện; dải âm bên trái thanh không vẽ (còn mở).

### Lấp lánh (`com.mh.sqdd`)

Ảnh `crystal_blue` 3 ô 15 × 15, 8 hạt neo giữa. Trạng thái: ô `c`, bán kính `e` (đầu 1), `f` (đang thu), `g` (dừng), `h` = 3 lần lặp, `i`.
`a()` chỉ đặt `g = false`. Mỗi tick: dừng thì thôi; chưa thu: `c++`, tới 2 thì thu; đang thu: `i` đảo, mỗi 2 tick `c−−`, `e += 12`;
`c < 0` thì `c = 0` và còn lặp: `h−−`, `e = 1`, thôi thu; hết lặp: dừng. Ô vẽ theo tick: 0, 1, 2, 2, 1, 1, 0, 0 × 4 lần rồi tắt. Hạt `k`
ở góc −90 + 45k, lệch `(cos·(e >> 1)) >> 14`, `(sin·(e >> 1)) >> 14` (bảng `sqj`, 16384 = 1). Gọi `a()` mỗi tick sau khi đã dừng thì hạt
bay ra mãi (e tăng 12 mỗi 2 tick); game không làm vậy vì `a(J)`/`b(J)` chỉ gọi `a()` lúc mới dựng.

Remake: `Core/Battle/Rules/BattleResult.cs` (`ResultEase`, `ResultLayout`, `ResultSparkle`, `ResultDialogModel` (lấp lánh và âm
`BattleResultSpec.LevelUpSound` qua `Sound` chỉ lần đầu), `ResultBars` (`Width32` cho HP), `ResultRule`, `ResultText`,
`ResultRules`), hằng `Core/Battle/Rules/BattleResultSpec.cs`, vẽ `Runtime/UI/Screens/Battle/ResultDialogView.cs`. Mock `fix08b:win:<tick>`,
`fix08b:lose:<tick>`, `fix08b:up:<tick>` (lên cấp).

Còn mở (hộp kết quả):

- Lấp lánh cấp `ai` ở `(X + 42, Y + 7 + sqey.c.a())`: `sqey.c = new sqbi()` (MyGame2D.e7 0x259d4bc), `sqdh.h` = 11 → `Y + 18` (`BattleResultSpec.LevelSparkLine`, sửa vòng 2).
- Vạch: đoạn ngược chiều (x2 < x1) theo luật GL_LINES có thể lệch 1 điểm ảnh màn so với `min(x)`; remake đặt từ `min(x)`, chưa đo.
- Gói `won` của `a48` đọc từ ô `[x29 − 0x50]` dùng chung nhiều chỗ trong `w69` (giả lập `w69` chưa chạy tới `a48`); nghĩa `o = (won == 1)` đã chứng minh trong `a48`.
- Nhịp: `sqdn.h()` chạy trong `sqla.l` của đồng hồ chung `sqes.a` 0xbdbbe0 (bước 0,04 s, dt kẹp 0,25, tối đa 2 bước mỗi khung, phần dư giữ). Remake: `ResultDialogView` bước `GameTicker.Main.Steps` lần mỗi khung (đồng hồ chung `FrameTicks`, [checklist 01](checklist/01-map.md#sửa-sau-xác-minh-lần-4)).
- `O < 0`: game vẽ dải rộng `|w|` về bên trái gốc thanh 3; màu dải tuỳ chế độ quấn ảnh (`setWrap` có trong `com.d.sqa.a` 0x23d3558, chưa đọc),
  nên remake chưa vẽ dải này.
- Lỗi chia cho 0 trong `sqdn.b`: chưa trace nơi bắt ngoại lệ (nếu không bắt thì cả khung hình sau đó, kể cả HUD, không vẽ).
- `c2s/31` khi đổi cấp (bước 5 của [Đóng hộp](#đóng-hộp-commhsqlfd-113)): `IWorldDataSource` / `IBattleSource` không có chỗ, nghĩa gói chưa rõ.
- `sqlf.v()` phần nhiệm vụ (`sqmo.a/b/c`, hộp "nhiệm vụ đã xong") và `sqlf.E()` hộp "Bạn nhận được: " (`sqin.n`): remake chưa có.
- Ai đọc `sqir.s`: remake không chặn nhân vật khi hộp mở.
- Lệnh riêng của bản đồ trên nút HUD ("Nói Chuyện" 107, "Nhặt" 110/2000 trong hàm dựng `sqir`): khi nào gắn vào `sqag`. "Vào" 101
  đã làm theo số đo (đứng ở cổng thì hiện), chưa REA chỗ gắn.
- `sqte.a` với số âm (chữ `ab/O` khi `O < 0`): remake `ResultText.Group` in `-N` không nhóm.
- Đỉnh chữ "Đóng" theo `sqd.b()` của chelthm16 (MSDF): remake căn giữa dọc, chưa so ảnh máy.

## Còn mở

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Chỗ `sqcc.K` (món dùng trong trận) trong `s2c/22` | `sqmb.A3` đọc `team[0].K` | Tìm bộ đọc khối nhân vật trận (`sqpv`) gán `SetObjectField K` |
| Mũi tên trong Túi đồ trận: `sqq.keyDown` → `sqm.a3`, cuộn tới hàng `⌈c·0,25⌉` (Enter đã đọc: [Phím trong Túi đồ trận](#phím-trong-túi-đồ-trận)) | Thấy `ceil`, `0.25`; bảng phím 19–22 → (dx, dy) | Giả lập `sqm.a3` ở mép lưới |
| `sqah` (rộng 272) trong cột 256: Table tràn và căn giữa (mốc ở x 12 theo REA kiểm lại) hay co ô | Cách xếp từng hàng đã đọc (`sqah.a1`), remake vẽ giữa cột | Đọc `getMinWidth` của thanh `com.g.h.sqeu` |
| Cao nhãn, khoảng dòng, cao mốc trong `sqah` (`Open.LabelH`, `MarkH`, `RowGap`) và vị trí ô giá trị | Thứ tự `add`/`row` của `sqah.a1` | Gỡ hằng float còn lại của `sqah.a1` |
| Giá trị "Mặc định" (`sqal` → `sqah.a`), cập nhật bàn/nhân vật ngay khi kéo (`sqai`, `sqaj`, `sqak`) | Remake đặt 100 % và chỉ lưu, chưa vẽ lại bàn trong trận | Trace `sqal`, `sqai`, `sqah.d6` |
| `sqo.d()` (có hiện "Rung máy khi chí mạng") và `sqo.g`/`squ.b()`/`squ.e()` (lề an toàn) | Tên hàm | Đọc `com.tlgdx.twelvelord.sqo` |
| Bong bóng chat: bên nào khi nhận chat của đối thủ (`sqmx.a3` qua `com.mh.w.sqe.a(Z)` / `a(String, String, String)`), opcode `sqnh.k`, nghĩa cờ `sqmx.U`, lề 4 cạnh của NinePatch dự phòng `sqk.aI` | Giả lập `sqmx.a1`, `y35`, `sqch.a1`/`a_3` (01/12) | Giả lập `sqmx.a3` với tên hai bên |
| Bóng `99099` dưới chân, vết chém `sqee` (cờ 3), vị trí quả cầu `9210` (remake: góc dưới-trái hộp), chữ `sqnn` neo thế nào | battle-fighters | Đọc `sqcg.a1`, `sqee`, `sqnm`, `sqnn` |
| Bảng bước của động tác 6 (niệm) của nhân vật (`BattleFighterSpec.Open.CastSteps`, remake giữ bước 0) | battle-fighters chỉ có 11 tick của `9210` | Đọc bảng tick tĩnh của `sqnm` |
