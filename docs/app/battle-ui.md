# Hộp thoại trong trận và hiệu ứng vũ khí (game 1.1.2)

Phần còn lại của giao diện trận: hộp **Túi đồ**, nút **Cài đặt** và **Chat** trên khung trận, hiệu ứng vũ khí trên người đánh. Đọc
tĩnh ngày 30/11 từ `captures/apk-1.1.2-vc9` (jadx, `libgdx-flashds.so` qua `scripts/jni/trace.sh` và disassembly); không Frida, không
máy. Nhãn như [battle-screen](battle-screen.md): **[bin-Java]**, **[bin-native]** (địa chỉ kèm theo), **[gói]**. Toạ độ scene2d (y lên)
trừ khi ghi khác. Giá trị chưa đọc được nằm ở [Còn mở](#còn-mở), trong code là nhóm `BattleUiSpec.Open`.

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
344/344) hoặc +25 nội lực (Kim Đan Dược, A1) rồi trao lượt.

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
`HudPrefs`; bấm ngoài bảng (trừ nút Cài đặt) là đóng, không chặn chạm.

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
- `sqmx.a1`: kiểm độ dài và `sqmx.a()Z`; được thì **`sqnh.b().k(String)`** (gửi gói chat) và `S.a(String, I)` (bong bóng `com.mh.sqch`
  trên người mình); không thì hiện `sqin.d` qua `a(String, String, Z)` [bin-native].

Remake: `ChatDialog` (nền hộp tạm là `panel_dialog_white`, Còn mở), OK gọi `IBattleSource.Say(chữ)` (offline chỉ giữ chữ). Bong bóng
`sqch` chưa dựng.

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
mock `battle-wfx:<cấp>:<hệ>` (vũ khí 83100).

## Động tác hai bên trong remake

Theo [battle-fighters](battle-fighters.md): `Core/Battle/FighterMotion.cs` là máy trạng thái của `sqeb` (người chơi) và `sqed`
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

## Còn mở

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Chỗ `sqcc.K` (món dùng trong trận) trong `s2c/22` | `sqmb.A3` đọc `team[0].K` | Tìm bộ đọc khối nhân vật trận (`sqpv`) gán `SetObjectField K` |
| Lề quanh bảng `sqm` (remake 20 hai bên, 44 trên: chép từ hộp Kỹ năng, `BattleUiSpec.Open.BagPad/BagTop`) | Chỉ có `padTop(−14 − top)` và ô 323 × 200 | Kích thước padding của `draw-bg-dlg-white` (NinePatch trong `com.g.sqe.a()`) |
| x của dòng tên/mô tả, bề rộng xuống dòng của mô tả (`w21 − w25` trong `sqco.draw`) | Đọc tuyến tính 0x37a6304, 0x37a77b0 | Gỡ thanh ghi `w21`, `w25` trước 0x37a6324 |
| Chạm bàn phím `sqq.keyDown`, cuộn tới hàng `⌈c·0,25⌉` (`sqm.a3`) | Thấy `ceil`, `0.25` | Không cần cho cảm ứng |
| Padding nền `draw-bg-dlg-white` trong `sqeu` (remake 12 mỗi phía, `Open.FramePad`; khớp 32 + 4 + 200 + 4 + 32 = 272 = 296 − 24 nhưng chưa đọc) | `getLeftWidth/RightWidth` | Đọc NinePatch của style trong skin |
| Cao nhãn, khoảng dòng, cao mốc trong `sqah` (`Open.LabelH`, `MarkH`, `RowGap`) và vị trí ô giá trị | Thứ tự `add`/`row` của `sqah.a1` | Gỡ hằng float còn lại của `sqah.a1` |
| Giá trị "Mặc định" (`sqal` → `sqah.a`), cập nhật bàn/nhân vật ngay khi kéo (`sqai`, `sqaj`, `sqak`) | Remake đặt 100 % và chỉ lưu, chưa vẽ lại bàn trong trận | Trace `sqal`, `sqai`, `sqah.d6` |
| `sqo.d()` (có hiện "Rung máy khi chí mạng") và `sqo.g`/`squ.b()`/`squ.e()` (lề an toàn) | Tên hàm | Đọc `com.tlgdx.twelvelord.sqo` |
| Nền Window `default` của `sqbq`, chiều rộng `sqau.a(W)`, y = `sqbq.c()` (`c6` 0x29c21e4) | Remake: `panel_dialog_white`, rộng 600, giữa màn | Trace `sqau.a(F)F`, `sqbq.c6` |
| Bong bóng chat `com.mh.sqch` (NinePatch `sqk.aI`, đuôi `sqk.aJ`, chữ `sqey.I` đen, `a(String, I, 100, 20)`), gói `sqnh.k`, điều kiện `sqmx.a()Z`, chuỗi `sqin.d` | Trace `sqch` a1/a_3, `sqmx.a1` | Đọc hằng `sqch.a_3` (0x94ab60), opcode của `sqnh.k` |
| Bóng `99099` dưới chân, vết chém `sqee` (cờ 3), vị trí quả cầu `9210` (remake: góc dưới-trái hộp), chữ `sqnn` neo thế nào | battle-fighters | Đọc `sqcg.a1`, `sqee`, `sqnm`, `sqnn` |
| Bảng bước của động tác 6 (niệm) của nhân vật (`BattleFighterSpec.Open.CastSteps`, remake giữ bước 0) | battle-fighters chỉ có 11 tick của `9210` | Đọc bảng tick tĩnh của `sqnm` |
