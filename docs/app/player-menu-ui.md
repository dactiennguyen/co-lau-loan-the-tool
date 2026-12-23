# Menu người chơi (chạm khung mục tiêu) — REA bản 1.2.0

Tài liệu cho bản làm lại (games/): giao diện khi tương tác với người chơi khác trên bản đồ. Gồm khung mục tiêu, menu 5 nút,
hộp Báo cáo, Chặn / Bỏ chặn chat, Xem thông tin và hai hộp khiêu chiến.

**Nguồn và cách đo**
- Mọi giá trị đọc từ bản 1.2.0 (`captures/apk-1.2.0-vc10`): jadx cho tên lớp và trường; thân hàm trong `libgdx-flashds.so`
  (native-obfuscator), chạy bằng máy giả lập JNI (`tools/jni` + `emu` của skill mock-ui, đã chuyển sang 1.2.0, gốc bảng chuỗi 0x3c5eab0).
- Địa chỉ là offset trong `libgdx-flashds.so` 1.2.0.
- **[REA]**: chạy hàm trong máy giả lập, hoặc đọc vết JNI của hàm đó.
- **[Đo]**: ảnh chụp điện thoại `captures/arena-2026-12-04/kc-menu.png` (2400 × 1080, tai thỏ 93 px, 2,16 px mỗi đơn vị stage). Ảnh
  chỉ dùng để xác nhận, không dùng để suy ra.
- **Toạ độ:** stage 1068 × 500. Bảng dùng y hướng xuống (y-down = 500 − y-up − cao) trừ khi ghi "y-up".
- **Đổi tên lớp 1.1.2 → 1.2.0:** HUD `com.mh.o.*` → `com.mh.p.*`, phông `sqey` → `sqez`, cảnh bản đồ `sqir` → `sqis`, cờ `sqfe` → `sqff`,
  hộp xác nhận `com.g.e.sqam` → `com.g.e.sqan`.

Liên quan:
- Chạm người chơi khác (đo trên máy): [18-players-checkin.md](events/18-players-checkin.md#chạm-vào-người-chơi-khác).
- Gói khiêu chiến: [20-dau-truong.md](events/20-dau-truong.md#khiêu-chiến-tự-do).
- Khung chân dung thứ hai (bản 1.1.2): [hud-windows.md](hud-windows.md#khung-chân-dung-thứ-hai-người-chơi-đang-chọn).
- Tên style của skin: [ui-colors.md](ui-colors.md).

## Lớp

| Phần | Lớp 1.2.0 | Ghi chú |
|---|---|---|
| Khung mục tiêu (chân dung thứ hai) | `com.mh.p.sql` (implements `com.g.h.sqbg`) | hằng 76, 74 (ô loại trừ khi chạm); vẽ như khung mình |
| Mã hành động, danh sách nút, luật tắt nút | `com.mh.p.sqt` | id 2000–2011, các mảng `k`/`A`/`l`/`m`/`o`, chữ lý do |
| Hằng bố cục menu | `com.mh.p.sqi` | R = 200, U = 16, V = 184, W = 44, X = 50, Y = 28, o = 12, r = 48, aa = 8, ad = −12,8 |
| Vị trí menu | `com.mh.p.sqq` | `(int x khung, float đỉnh khung, bool mũi nhọn lên)` |
| Menu bật lên (popup) | `com.g.h.sqbe` (Group), nghe chạm `com.g.h.sqbf` | dùng chung cho popup danh sách Bạn bè |
| Giao diện gọi lại của popup | `com.g.h.sqbg` | `String a(int, Object)` = lý do tắt; `boolean a(Object)` = còn hợp lệ; `void b(int, Object)` = chạy |
| Ảnh 9 mảnh của popup | `com.mh.p.sqg.e` = `sqh.T` (`popup_panel`), lề 20 bốn phía | clinit `com.mh.p.sqg` 0x1d39144 [REA] |
| Hộp Báo cáo | `com.g.d.sql` (lớp gốc `com.g.e.sqbb`) | |
| Điều khiển chặn / báo cáo | `com.g.d.sqh` | danh sách cục bộ `com.mh.d.sqb`; gói `com.mh.d.sqc` |
| Hộp "Danh sách chặn" | `com.g.d.sqa` | chưa thấy chỗ mở (xem Còn mở) |
| Máy chủ giả để thử chặn chat | `com.g.d.sqc` | id 900001/900002, cờ `f` mặc định false |
| Xem thông tin | `com.g.e.sqfe` (Dialog `dlg-no-bg`), hẹn giờ `com.mh.p.sqp` | |
| Hộp gửi khiêu chiến | `com.g.m.sqj` (lớp gốc `sqbb`), nút Gửi chạy `com.g.m.sqk` | |
| Hộp nhận lời mời | `com.g.m.sqf` (lớp gốc `sqbb`), Đồng ý `com.g.m.sqh`, Từ chối `com.g.m.sqi` | dữ liệu `com.mh.u.sqc` |
| Điều khiển khiêu chiến | `com.g.m.sqr` | giữ `sqj` và `sqf` trong biến tĩnh |
| Hộp xác nhận chung | `com.g.e.sqan` (lấy qua `com.g.sqa.h()`) | dùng cho Chặn chat |
| Thông báo nổi (toast) | `com.g.o.sqr.a(String)` → `sqs` → `sqt` | |

**Lớp gốc hộp thoại `com.g.e.sqbb`** (jadx):
- Dialog `dlg-no-bg`, modal, không kéo được.
- Nền bảng `draw-bg-dlg-white`, có góc trang trí `sqat(sqk.S…V, 36)`.
- Dải tiêu đề `draw-title-bg` 240 × 24, chữ phông `sqez.x` (chelthmbd18), đặt `padTop(−topHeight − 14)`.
- Nút đóng `btn-close` 36 × 36.
- Phía dưới nội dung có một hàng trống cao 12.

**Style nút và nhãn dùng ở dưới** (hằng chuỗi `com.g.sqe`, jadx):

| Hằng | Style |
|---|---|
| `s` | `blue-bd-2-16` |
| `v` | `btn-gray-bd-16` |
| `G` | `lb-regular-14` |
| `R` | `inventory-no-bar` |
| `M` | `dlg-no-bg` |

## Chạm để mở menu

**Hai bước chạm** [REA]:
1. Chạm nhân vật trên bản đồ chỉ để chọn mục tiêu. Khung chân dung thứ hai `com.mh.p.sql` hiện ra.
2. Chạm vào khung đó thì mở menu, do `com.mh.sqis.a(II)` gọi `sql.c()` 0x1d4b6d0 (chỗ gọi 0xfd5540).
   - Trước đó `sqis` thử `U.b(II)` (0xfd46d8).
   - Nếu chạm trúng khung của mình (`U.a(II)` 0xfd36e0) thì mở cửa sổ nhân vật `com.g.e.sqcb` thay cho menu.

**Vùng chạm** `sql.b(II)` 0x1d4a8a4 → `sql.a(IIII)` 0x1d4b054 [REA]:
- Vùng chạm là cả khung 248 × 100 tính từ (fx, fy) = (`sql.e()`, `sql.g()`): dx ∈ [0, 247], dy ∈ [0, 99] (y-down).
- **Trừ** góc dưới phải: dy ≥ 76 và dx > 73.
- Vì vậy chạm vào thanh máu hay tên cũng mở menu, không chỉ chạm vào ảnh chân dung.

**Vị trí khung** [REA]:

| Thứ | Giá trị | Hàm |
|---|---|---|
| x khung mục tiêu | `max(min((W − 248) / 2, W − 548), 256)`: W 1068 → **410**, W 983 → 367, W 760 → 256 | `sql.e()` |
| y khung mục tiêu | 4 | `sql.g()` |
| Khung của mình | (6, 4, 248, 100) | `sql.a(Rectangle)` 0x1d4b24c |

[Đo] kc-menu.png: mép trái khung akaito ≈ 415.

## Chạm bản đồ

`com.mh.sqis.g(II)` 0x1021a58 (lib 1.2.0), điểm chạm đã đổi sang toạ độ bản đồ [REA, chạy giả lập 04/12 và 08/12, scratchpad
`pi/t_g84*.py`, `rea-tap/t0–t21.py`]. Lớp 1.2.0: `sqis` cảnh bản đồ, `sqlr` người chơi, `sqkx` NPC, `sqkh` quái, `sqhk` đồ rơi.
`sqlr` giữ bốn mục tiêu riêng: `G` người chơi, `H` NPC, `I` quái, `J` đồ rơi; `sqlr.a(Object)` gán một cái, xoá ba cái kia, bật
`K = 1` (chọn tay), dựng nhãn `L` và báo khung mục tiêu (`sqlr.b`), **không gửi gói**. Thứ tự kiểm, thứ đầu tiên trúng thì dừng:

1. **Biểu tượng nói chuyện trên NPC đang chọn** (`H != null && H.c(x, y)`, 0x1023560): gọi `G()` (0x1025708), cùng đường nút chém
   ([06-map-mobs](events/06-map-mobs.md#nút-chém-khi-chọn-npc)): trong tầm (|Δa| ≤ 59, |Δb| ≤ 39) thì nói chuyện (c2s/13 + hộp chờ),
   ngoài tầm thì tự đi tới. Hộp: giữa `A + C/2`, đáy `B − 15` (`B − 10 − cao dấu nhiệm vụ` khi dấu đang hiện), cỡ ảnh `sqh.p`.
2. **Người chơi** `sqjn.d`, xuôi mảng, người đầu tiên trúng: `sqlr.a(p)` (0x10258a0). Chỉ chọn, chạm lại người đang chọn cũng vậy.
3. **NPC** `sqjn.f` (mọi bản ghi chỗ, chỉ bản ghi loại 2 là NPC; cổng, vòng xoáy bỏ qua), xuôi mảng. Hộp trúng là **hộp bản ghi**
   `(jp.d, jp.e, jp.f, jp.g)` (thường 48 × 48), không phải hộp hình. NPC chưa chọn: chỉ chọn (0x1028da4); đang chọn: `G()` như bước 1.
4. **Đồ rơi** `sqjn.i`, xuôi mảng, hòm phải chạm được (`sqhk.a(d)` 0xe0af24, gọi ở 0x1026250: byte `a` == 1, chỉ ghi lúc tạo
   hòm; `F` còn bật, tắt khi quá giây sống `u` của gói; còn trong `sqjn.i`). Hòm nằm yên vẫn chạm được; nháy giây cuối chỉ là vẽ. Hộp `sqcp.a(x, y, A, B + d(5), C, D, d(10))`
   0x1026d3c = hộp hòm hạ 7 rồi nới 15 mỗi phía: x ∈ [A − 15, A + C + 15], y ∈ [B − 8, B + D + 22]. Hòm chưa chọn: chỉ chọn
   (0x1028f84). Hòm đang chọn: `sqis.a(sqhk)` 0x10113f4 so hộp nhân vật 25 × 48 với hộp hòm (cắt hẳn, chạm mép không tính):
   cắt cả hai chiều → dừng phím (`sqcg.b()`) rồi mở hộp Nhặt / Bỏ qua (`sqis.c`); không cắt theo chiều ngang → đi tới hòm
   (`sqcg.a(hòm)` 0x98fa78: `h` = true, `i` = hòm, đặt lại bộ đếm kẹt; rồi phím 96 phải nếu `m.a < A`, không thì 97 trái); cắt
   ngang mà không cắt dọc → không làm gì. Đang đi, mỗi tick (`sqcg.a(sqfl, sqt)` 0x923f94, theo thứ tự) dừng khi: `sqlr.J` khác
   hòm; hòm hết chạm được; hộp nhân vật cắt hộp hòm **theo chiều ngang** (`sqcp.a(m.a, m.c, A, C)` 0x9ecc7c: `x1 < x2 + w2 &&
   x1 + w1 > x2`, không xét dọc; hòm x 300 rộng 38: 275 chưa, 276…337 tới, 338 chưa); hay đứng một x quá 8 tick (`sqtz.a(I)`
   0x19ed0c0, lần gọi thứ 9 cùng x). Dừng: xoá phím, đứng (`f(0)`), gửi vị trí (`sqnj.F()`, gói 1169); **không mở hộp nhặt**, hòm
   vẫn được chọn, muốn nhặt thì chạm lại.
5. **Quái** `sqjn.g`, xuôi mảng, quái phải đang hiện (`sqfl.F`). Hộp hình (A, B, C, D). **Không dừng khi trúng**: mỗi con trúng gọi
   `sqlr.a(m)` (0x1028790) nên **con trúng sau cùng** thắng. Chỉ chọn: không thách đấu, không đi, không quay mặt.
6. Không trúng gì: thôi (không bỏ chọn, không đi).

Mọi hộp tính cả hai đầu. Chọn bằng chạm không giới hạn khoảng cách (giả lập: nhân vật cách 500). Chạm nhanh trên joystick
(`sqcv.touchUp` → `sqlc.a` 0x111da1c) cũng đi tới `sqis.g` với điểm dưới tay.

Bản làm lại (08/12): `MapView.TapAt` làm đúng thứ tự trên (`WorldScreen.OnMapTapped`); hộp ở `MapAttack.NpcTapHits`,
`DropTapHits` (`AttackSpec.Drop.TapShift` = 7, `TapPad` = 15), `MobTapHits` / `MobAt`, `ReachDrop`; đi tới hòm `MapView.DropWalkDone`
(`MapAttack.WalkReachedDrop`, `AttackSpec.Drop.WalkStuckTicks` = 8) qua `PlatformBody.WalkDone` (thay `WalkGoal`); biểu tượng nói chuyện
`NpcView.SelectHitAt` rồi `MapView.TargetAct`. NPC và hòm **không còn nút riêng** nhận raycast (trước: nút NPC, hòm nằm trên nền nên
ăn chạm trước cả người chơi đứng đè lên, biểu tượng nói chuyện mở thẳng hộp thoại không xét tầm, quái không chạm được).
Chạm quái gọi `SelectMob(i, null)` (không quay mặt; tìm đường tới quái vẫn quay mặt). Test `HudSocialTests` (hộp),
`MapServerTests.Map_tap_*` (thứ tự), `NpcAttackTests.Retap_on_a_far_chosen_drop_*`, `MapTapTests`.

**Vùng trúng một người chơi** (quét điểm chạm quanh người đứng ở `sqlr.m` = `sqnq(a, b)`):
- Tính so với góc trên trái hộp va chạm 25 × 48 của nhân vật: dx ∈ [−8, 25], dy ∈ [−16, 48] (y-down), **hai đầu đều tính**.
- Quét theo một trục cho 34 điểm x liền nhau và 65 điểm y liền nhau, khớp với 25 + 8 + 1 và 48 + 16 + 1.
- Bốn góc (−8, −16), (25, −16), (−8, 48), (25, 48) trúng; (−9, 0), (26, 0), (0, −17), (0, 49) trượt.

Bản làm lại: `MapAttack.PlayerTapHits`, `AttackSpec.Player.TapPadLeft` = 8, `TapPadTop` = 16; `MapView.PlayerAt` đi danh sách
người chơi theo thứ tự rồi `SelectPlayer`.

**Chạm/click ở đâu trên bản đồ** (sửa 07/12, trên PC click chuột cũng như chạm): trước đây chỉ vùng joystick (góc dưới trái,
nửa trái trừ 85 × nửa dưới) nhận chạm bản đồ, nên click người chơi ở chỗ khác không chọn được, còn NPC đứng trong vùng joystick
thì bị vùng đó che. Giờ:
- Nền `Clear` của `MapView` (con đầu tiên của khung, nằm dưới mọi thứ) nhận chạm/click (`MapView.TapCatcher`: chuột trái, nhả
  tại chỗ, lệch không quá `EventSystem.pixelDragThreshold`) → `MapView.Tap` → `WorldScreen.OnMapTapped` → `MapView.TapAt`.
  Từ 08/12 NPC, hòm không nhận raycast nữa, mọi chạm trên bản đồ đi qua nền.
- Chạm nhanh trên vùng joystick (`VirtualJoystick.Tapped`) đi xuống thứ nằm ngay dưới vùng đó (`UiKit.ClickBeneath`): nền
  bản đồ (hay bảng HUD nằm dưới vùng joystick), giống game gốc chuyển điểm chạm nhanh xuống bản đồ ([06-map-mobs](events/06-map-mobs.md#joystick)).
  Không có EventSystem thì vẫn đi `HudControls.MapTap` như trước.
- Test `MapTapTests`.

## Danh sách nút

**Mã hành động và nhãn** (`sqt.a(int)` 0x1d713c0) [REA]:

| Id | Nhãn | Biểu tượng 28 × 28 (`sqbe.a(Batch,III)` 0x327ec6c) |
|---|---|---|
| 2000 | Giao dịch | `ic_action_trade` (`sqh.Z`) |
| 2001 | Khiêu chiến | `ic_action_challenge` (`sqh.Y`) |
| 2002 | Kết bạn | `ic_action_friend` (`sqh.bl`) |
| 2003 | Xem thông tin | `ic_action_info` (`sqh.aa`) |
| 2004 | Mời vào sứ quân | `ic_action_suquan` (`sqh.bG`) |
| 2007 | Chat | `iconchat` (`sqh.aI`, 44 × 44, vẽ thu về 28 × 28 qua `tlgdx.sql.b`) |
| 2008 | Xóa bạn | texture `com.d.sqk.A` 28 × 28 |
| 2009 | Báo cáo | `ic_action_info` (cùng ảnh với Xem thông tin) |
| 2010 | Chặn chat | `iconchat` |
| 2011 | Bỏ chặn chat | `iconchat` |

**Mảng nút** (clinit `sqt` 0x1d73274) [REA]:
- `k` = {2001, 2002, 2003}
- `A` = {2001, 2002, 2003, 2004}
- `l` = {2003, 2002}
- `m` = {2007, 2008} (popup Bạn bè)
- `o` = {2003}

**Cách menu chọn danh sách** (`sql.c()` 0x1d4b6d0) [REA]:
- z1 = `com.g.r.sqct.d()`: mình mời được người vào sứ quân.
- z2 = `com.g.d.sqh.a(id)` 0x29279f8: id có trong danh sách chặn cục bộ `com.mh.d.sqb.b`.
- Danh sách = `sqt.a(z1, z2)` 0x1d71d48 = `(z1 ? A : k)` + 2009 + `(z2 ? 2011 : 2010)`.
- Không có quyền sứ quân, chưa chặn: **Khiêu chiến, Kết bạn, Xem thông tin, Báo cáo, Chặn chat** (5 nút). [Đo] kc-menu.png đúng thứ tự này.
- Đã chặn: nút cuối thành **"Bỏ chặn chat"**. Mời được vào sứ quân: thêm "Mời vào sứ quân" sau "Xem thông tin" (6 nút).

**Hàm khác của `sqt`** [REA]:
- `sqt.a(Z)` 0x1d71904 = `z ? A : k`.
- `sqt.b(Z)` 0x1d725a0 = {2009, z ? 2011 : 2010}.
- `sqt.c(I,Z)` 0x1d70abc = `o` khi `sqt.a(I,Z)` (k == 1 && z) hoặc `sqt.b(I,Z)` (k == 2 && z); còn lại `l`. Ai gọi: Còn mở.
- Menu **không** kiểm tra "đã là bạn": "Kết bạn" luôn có và luôn bật.

## Luật tắt nút

`sql.a(int, sqlr)` 0x1d4ddac trả lý do (khác null = nút xám) [REA]. Bước 1 là `sqt.a(IZZZ)` 0x1d72864 → `sqt.b(IZZ)` 0x1d72efc, với:
- `af` = người kia chặn khiêu chiến và giao dịch (`target.sqcd.af`);
- `sqff.c` = bật Xem thông tin (mặc định true, clinit 0xc9779c);
- `ag` = người kia đã ở sứ quân (`target.sqcd.ag.a()`).

| Nút | Điều kiện | Lý do (toast khi bấm) |
|---|---|---|
| 2000, 2001 | người kia bật chặn (`af`) | "Người chơi này đang chặn khiêu chiến và giao dịch." |
| 2003 | `!sqff.c` | "Tính năng xem thông tin đang được cập nhật." |
| 2004 | người kia đã ở sứ quân | "Người này đã ở trong một sứ quân" |
| 2001 | bản đồ khác chỉ số 28 (`squl.d`; M29 Đấu Trường) | "Chỉ khiêu chiến được trong Đấu Trường" |
| 2001 | cấp mình < 10 (`sqio.f.M`) | "Cần đạt cấp 10 để khiêu chiến" |
| 2001 | cấp người kia < 10 | "Người chơi này chưa đạt cấp 10" |
| 2007 | bạn offline (`sqt.d(I,Z)` 0x1d7176c, popup Bạn bè) | "Bạn bè hiện tại đang offline." |

Ba dòng khiêu chiến cuối là bước 2: `sqlp.c(target)` 0x126d5f8 → `sqt.a(III)` 0x1d71200, kiểm theo đúng thứ tự trong bảng
(hằng `sqt.v` = 28, `sqt.w` = 10).

- Chữ "Tính năng kết bạn đang được cập nhật." có trong `sqt` nhưng không nằm trong nhánh nào của `sqt.b(IZZ)`.
- Nút xám **vẫn bấm được**: bấm thì hiện toast lý do và menu **vẫn mở** (`sqbe.a(int)` 0x32760d4).

## Bố cục menu

**Vị trí neo** `sqi.a(e(), g())` 0x1d3ea50 = `sqq(fx + 24, fy + 99, true)`: (434, 103), mũi nhọn lên [REA]. Menu được vẽ trong
`sqbe.draw` 0x32793cc. `sqbe.a(group, target, items, sqq, sql)` 0x3272e30 đặt Group phủ cả cha (setBounds), thêm vào cha, đưa lên
trên cùng và cho hiện.

Bảng dưới là menu 5 nút ở W 1068. Toạ độ y-down; cột y-up là giá trị trong hàm.

| Phần | Ảnh | x | y (y-down) | Rộng × cao | Ghi chú |
|---|---|---|---|---|---|
| Nền | `popup_panel` 120 × 100 9 mảnh lề 20 (`sqg.e`) | 434 | 103 | 200 × **(26 + 50n)** = 276 | cao do `sqi.a(n)` 0x1d3d6a4 (n = 0 → 32); y-up 121 |
| Mũi nhọn | `popup_nub` 35 × 21 (`sqh.U`) | round(434 + 100 − 17,5) = 517 | 103 − 12,8 = 90,2 | 35 × 21 | `sqj.a(batch, sqc, flipX 0, flipY = !c, …)`, `sqi.a(ZII)` 0x1d3e424; c = false thì nằm dưới nền và lật dọc |
| Dòng i (i = 0…n−1) | `popup_item_normal` / `_pressed` / `_disabled` (`sqh.V`/`W`/`X`) 184 × 44 | 442 | 119 + 50i | 184 × 44 | y-up = 397 − 16 − 44 − 50i: 337, 287, 237, 187, 137 |
| Biểu tượng | bảng trên | 454 (dòng + 12) | dòng + 8 | 28 × 28 | y-up = dòng + 8 |
| Chữ | `sqez.t` chelthmbd14, trắng, viền đen 0,1 | 490 (dòng + 48), neo trái (8) | giữa dòng (y-up dòng + 22, `sqv.b(font, y)`) | — | xám thì màu `Color(0,82, 0,84, 0,88, 1)` (`sqbe.a`, clinit 0x32827fc), vẽ xong trả về WHITE |

- **Chọn ảnh dòng:** có lý do tắt → `_disabled`; `f == i` (đang giữ ngón tay) → `_pressed`; còn lại `_normal`.
- **Không kẹp** vào mép màn hình.

[Đo] kc-menu.png:
- Nền ≈ 434…634 × 105…377.
- Dòng đầu bắt đầu ≈ 119.
- Mũi nhọn ở giữa nền, phía trên.
- Biểu tượng Báo cáo là kính lúp, giống Xem thông tin.

## Chạm trong menu

`sqbf.touchDown` 0x326f904 / `touchUp` 0x3271488 [REA, chạy giả lập]:
- **Trúng dòng** (`sqbe.a(FF)` 0x3278064): x ∈ [x nền + 8, x nền + 192), y-up ∈ (đáy dòng, đỉnh dòng]. Khe giữa hai dòng trả −1.
- **Trong nền** (`sqbe.b(FF)` 0x3278888).
- **Nhấn xuống:**
  - trên một dòng → `f` = dòng đó (ảnh `_pressed`);
  - ngoài nền → `hide()`;
  - trong nền nhưng ở khe → không làm gì.
- **Nhả trên đúng dòng đã nhấn** → `sqbe.a(int)` 0x32760d4:
  - có lý do → toast lý do, menu ở lại;
  - không có lý do → `hide()` rồi `sqbg.b(id, target)`.
- **Nhả trên dòng khác:** `f` = −1, không làm gì.
- **Tự đóng:** `act` 0x32753d4 đóng menu khi `sqbg.a(target)` = false (mục tiêu không còn).

## Hành động

`sql.b(int, sqlr)` 0x1d4f10c [REA]:

| Nút | Đường gọi | Gói |
|---|---|---|
| Khiêu chiến | `sqlp.b(target)`: kiểm mục tiêu còn trên bản đồ (`sqlp.h`, `sqjn.b(id)`), mình có đang chặn khiêu chiến không (`sqio.f.af`, thông báo dài ở `com.mh.sqlp`, xem dưới), luật bảng trên, rồi `com.g.m.sqr.a(tên = sqcd.b, cấp = sqcd.M)` | mở hộp gửi (chưa gửi gì) |
| Kết bạn | `sqlp.d` → `sqnj.q(sqcd.e)` 0x16bdd40 | `c2s/1197 i32 id` (trả lời `s2c/1256`, xem 18-players-checkin) |
| Xem thông tin | `sqlp.g` → `com.g.sqa.d()` → `com.g.e.sqfe.a(stage, id, tên)` | `c2s/9` (dưới); từ dòng BXH: `c2s/1255 i32 id` ([hud-windows.md](hud-windows.md#chạm-dòng-bxh)) |
| Báo cáo | `sql.c(int, sqlr)` 0x1d4fce0 → `com.g.d.sqh.b(stage, id, tên)` 0x292f6e0 → `com.g.d.sql.b(Stage,I,String)` | mở hộp |
| Chặn chat | → `sqh.a(stage, id, tên)` 0x292c254 | hộp xác nhận rồi `c2s/1284` |
| Bỏ chặn chat | → `sqh.b(id, tên)` 0x292e38c | `c2s/1284` ngay |

Thông báo khi chính mình đang chặn khiêu chiến (`com.mh.sqlp`, jadx trường `b`): "Bạn đang ở bật chế độ chặn khiêu chiến. Bạn không
thể chiến đấu ngay lúc này. Hãy tắt chế độ chặn khiêu chiến để chiến đấu nào! (Hướng dẫn: Bạn hãy chọn Menu > Hỗ trợ > Cài đặt)".
Cách nó hiện (toast hay hộp) chưa chạy giả lập.

## Chặn chat

**Bấm "Chặn chat"** → `sqh.a(Stage,I,String)` 0x292c254 [REA]: hiện hộp xác nhận chung `com.g.e.sqan.a(stage, lời, "Chặn", "Hủy", sqi(id, tên), null)`.
- Lời: "Chặn chat của <tên>?\nBạn sẽ không thấy tin nhắn của người này nữa."
- Kiểu hộp xác nhận: xem hud-windows "hộp OK/Hủy" (`blue-bd-2-16` / `btn-gray-bd-16` 100 × 36).

**Bấm "Chặn"** → `com.g.d.sqi.run` 0x29259bc → `sqh.a(I,String)`:
1. Thêm vào danh sách cục bộ: `com.mh.d.sqb.a(id, tên)`.
2. Xoá tin chat của người đó: `sqh.c(id, tên)` → `com.mh.d.sqf.a(id, tên)`, rồi tìm người đó trên bản đồ (`sqjn.b(id)`).
3. Báo các listener: `sqh.b()`.
4. Gửi gói `sqh.c(I)` → `sqnj.f(id)` → `com.mh.d.sqc.a(I)` 0x1c36e68 → **`c2s/1284 u8 1; i32 id`**. Không gửi khi đang ở chế độ máy
   chủ giả `com.g.d.sqc.f`.
5. Toast **"Đã chặn chat <tên>"** ngay, không chờ máy chủ.

**Bấm "Bỏ chặn chat"** → `sqh.b(I,String)` 0x292e38c, **không hỏi lại**:
1. Bỏ khỏi danh sách: `sqb.a(id)`.
2. Báo listener: `sqh.b()`.
3. Gửi `sqnj.g(id)` → `sqc.b(I)` 0x1c37570 → **`c2s/1284 u8 2; i32 id`**.
4. Toast **"Đã bỏ chặn <tên>"**.

**Xin danh sách chặn:** `sqh.a()` 0x2931a3c → `sqnj.r()` → `sqc.a()` 0x1c36904 → **`c2s/1284 u8 0`**.

**Gói `s2c/1284`** (`sqc.a(sqn)` 0x1c38418 → `com.mh.d.sqd`; chuyển tới `sqh.a(sqd)` 0x2927df0 qua `com.mh.sqqb.run` 0x1828b2c) [REA]:

| Trường | Kiểu | Nghĩa |
|---|---|---|
| op | u8 | 0 danh sách / 1 chặn / 2 bỏ chặn (dội lại op của c2s) |
| kếtQuả | u8 | 0 = thành công (`sqd.a()` 0x1c35b9c) |
| chữ | string | lời của máy chủ |
| n | i16 | số người |
| n × | `i32 id; string tên` | danh sách chặn đầy đủ |

- **Thành công:**
  - với mỗi id chưa có trong danh sách cục bộ: thêm vào và xoá tin chat của người đó;
  - rồi `sqb.a(int[], String[])` thay cả danh sách (xoá hết, thêm lại);
  - báo listener.
- **Thất bại:** toast chữ của máy chủ (nếu khác rỗng), rồi xin lại danh sách (`c2s/1284 00`).

## Hộp Báo cáo (com.g.d.sql)

**Bố cục** (jadx `sql`, lớp gốc `sqbb`) [REA]:

| Thứ tự | Phần | Chi tiết |
|---|---|---|
| — | Tiêu đề | "Báo cáo" (dải tiêu đề của `sqbb`) |
| 1 | Lời `i` | Label style `default`, xuống dòng, rộng 364, `padTop 14`. Chữ đặt khi mở: **"Báo cáo <tên>. Chọn lý do:"** |
| 2 | Bốn CheckBox | style `default`, chữ `" " + lý do`, trong ButtonGroup (chọn tối thiểu 0, tối đa 1, `uncheckLast`). Ô đầu `padTop 0`, các ô sau `padTop 8`. Cả bảng căn trái, `padLeft 28`, `padTop 12` |
| 3 | Lời cảnh báo | "Người này sẽ bị chặn chat sau khi báo cáo." `lb-regular-14`, màu `sqb.p` (0b1b59), xuống dòng, rộng 364, `padTop 12` |
| 4 | Hàng nút | `padTop 16`: "Gửi" (trường `l`) 130 × 40 `padRight 16`, rồi "Hủy" `btn-gray-bd-16` 130 × 40 |
| 5 | Hàng đệm | rộng 420 |

**Lý do** (clinit 0x293f994):

| Thứ tự trên hộp | Chữ | Mã gửi đi |
|---|---|---|
| 1 | Spam | 1 |
| 2 | Xúc phạm | 2 |
| 3 | Lừa đảo | 3 |
| 4 | Khác | 0 |

**Mở hộp:** `sql.b(Stage,I,String)` 0x2939b58:
- lưu `m` = id, `n` = tên;
- đặt lời "Báo cáo <tên>. Chọn lý do:";
- `ButtonGroup.uncheckAll()`;
- gọi `h()`;
- hiện hộp bằng `a_(stage)` rồi `setKeyboardFocus`. Có thêm listener phím `com.g.d.sqp`.

**Màu nút "Gửi"** do `h()` 0x293cbac đặt:
- chưa chọn lý do → `btn-gray-bd-16` (nút vẫn bấm được);
- đã chọn → `blue-bd-2-16`.

**Bấm "Gửi"** → `i()` 0x293d944:
- Chưa chọn lý do (`g()` = −1): **không làm gì**, không có toast.
- Đã chọn → `sqh.a(stage, id, tên, mã)` 0x292fa4c:
  - Mất kết nối (`sqnj.d()`) → toast "Chưa kết nối được tới máy chủ. Vui lòng thử lại!".
  - Còn kết nối:
    1. lưu id và tên đang chờ (`sqh.d`, `sqh.e`);
    2. hiện hộp chờ `com.g.e.sqjp` với `sqju.a(10)`, hết giờ chạy `com.g.d.sqj`;
    3. gửi `sqnj.f(id, mã)` → `sqc.a(II)` 0x1c37c78 → **`c2s/1285 i32 id; u8 lýDo`**.
  - **Hết giờ** (`sqj.run` 0x292634c): xoá id đang chờ, toast "Máy chủ chưa phản hồi. Vui lòng thử lại!".

**Gói `s2c/1285`** (`sqc.b(sqn)` 0x1c3ab14 → `com.mh.d.sqe`; tới `sqh.a(sqe)` 0x292a1e0 qua `com.mh.sqqc.run` 0x1829324):
`u8 kếtQuả; string chữ`.
- Luôn đóng hộp chờ trước (`sqjp.a()`).
- **Thành công** (`kếtQuả == 0`, `sqe.a()` 0x1c36230):
  - đóng hộp Báo cáo (`com.g.d.sql.b()`);
  - toast **"Đã gửi báo cáo, chúng tôi sẽ xem xét trong 24 giờ."**;
  - thêm người đó vào danh sách chặn cục bộ và xoá tin chat của họ. **Không** gửi `c2s/1284`: máy chủ tự ghi chặn.
- **Thất bại:** toast chữ của máy chủ; chữ rỗng thì "Không gửi được báo cáo. Vui lòng thử lại!".

## Hộp Danh sách chặn (com.g.d.sqa)

Theo jadx và bảng chuỗi:
- Hằng: 440, 300, 44, 110, 36.
- Lời "Bạn không thấy tin nhắn của những người này.", rộng 400, `padTop 12`.
- ScrollPane `inventory-no-bar`, 416 × 300, `padTop 8`, `padBottom 12`.
- Chuỗi trong bảng: "Bỏ chặn", "Người chơi " (tên dự phòng khi trống), "Bạn chưa chặn ai.".

Chưa tìm thấy nơi mở hộp này và chưa chạy bố cục dòng (Còn mở).

## Xem thông tin (com.g.e.sqfe)

**Mở hộp** `sqfe.a(Stage,I,String)` 0x2c87908 → `c(Stage,I,String)` 0x2c88588 [REA]:
1. `b(null)` xoá nội dung cũ, hiện nhãn `r`, cuộn về 0.
2. Đặt nhãn **"Đang tải thông tin..."**.
3. `com.mh.p.sqp.a(id, tên, now)` ghi yêu cầu đang chờ (cờ `c`, id, tên, giờ).
4. `show(stage)`, rồi `com.g.e.sqau.a(window, stage, bảng, false)` để đặt vị trí.
5. Gửi `sqnj.a(tên, 107)` → **`c2s/9 string tên; u8 107 (0x6b); i32 −1`**.

**Trả lời:** máy chủ gửi `s2c/9` với byte đầu 0x6b (`sqp.a` = 107), cùng dạng `s2c/9` của chính mình (xem
[18-players-checkin.md](events/18-players-checkin.md#chạm-vào-người-chơi-khác)).

**Hằng của `sqfe`** (jadx):
- tiêu đề "Thông tin";
- lỗi "Chưa lấy được thông tin. Hãy thử lại sau.";
- số 250, 345, 380, 360. Trường `x` khởi tạo 250.

**Hẹn giờ:** `com.mh.p.sqp.b` = 5000 ms. `sqfe.act` 0x2c8ea40 mỗi khung hình gọi `sqp.a(now)`; khi quá 5 giây mà chưa có trả lời
thì đặt nhãn **"Chưa lấy được thông tin. Hãy thử lại sau."**. Bảng vẫn mở, không tự đóng [REA].

**Khi gói về** (`sqp.a(I)` kiểm đúng id đang chờ, rồi `sqfe.b(sqcd)`) [REA]:
1. lưu `y` = người đó;
2. `sqp.a(sqcd)` (cột trái), `sqax.a(sqcd)` (bảng chỉ số);
3. `sqcn.a(sqaf)` (dòng sứ quân); không có sứ quân (`sqcn.a()` sai) thì ô của nó cao 0;
4. `com.g.a.sqe.a(sqcd)`, ẩn nhãn `r`, cuộn ScrollPane về 0.

**Người đó đang Ẩn Chỉ Số** (1.2.1) [REA]:
- `com.g.f.sqfc.b(sqbs)` 0x2dd6a88: bảng chỉ số nhận null (không vẽ gì); nhãn `r` đổi thành **"Người chơi đang ẩn chỉ số"** và vẫn hiện.
- `com.g.i.sqp.draw` 0x33703bc (cột trái): biểu tượng tim còn, rãnh, phần đầy và số máu thay bằng cùng câu đó (chelthm14, màu
  `sqb.a` = `666666`, giữa rãnh). Thanh EXP, tên, cấp, hình và đồ đang mặc vẫn hiện.

Bản làm lại: server gửi StatsHidden (36) ngay trước PlayerInfo và đặt các số trong PlayerInfo là 0
([social.md](../../game-server/docs/rules/social.md#ẩn-chỉ-số)), nên số thật không tới máy người xem. Client cũ bỏ qua StatsHidden và
hiện số 0.

### Bố cục bảng Thông tin

`sqfe.b()` 0x2c7489c dựng khung, `layout` 0x2c8748c đặt nút đóng [REA]:
- Khung: nền `draw-bg-dlg-white`, góc trang trí `sqat(…, 36)`, nút `btn-close`, dải tiêu đề `draw-title-bg` 240 × 24.
- Lề nội dung `u` = 20 (trái), `v` = 44 (trên).
- Nút đóng ở (644, 389) y-up trong khung, nên khung rộng 644 + 36 = **680**, cao 389 + 36 = **425**.
- Cột trái: `com.g.h.sqp(true)` 250 × 345 (trường `x` = 250).
- Cột phải rộng 380, cách cột trái 10: tab "Chỉ số" (cao 32), dòng sứ quân `com.g.r.sqcn` (cao 0 khi không có sứ quân), rồi
  ScrollPane `inventory-detail` chứa `com.g.v.sqax`.
- Chỗ khung trên màn: `com.g.e.sqau.a(window, stage, bảng, false)`, căn giữa như cửa hàng.
- Lề trên của dải tiêu đề `padTop(−44 − 14)`; ô nội dung `grow`; hàng trống cao 16 dưới cùng.

### Bố cục dọc

`sqfe.b()` 0x2c7489c đọc `sqo.g` vào trường `w` rồi dựng khác khi dọc [REA, giả lập `b()` với `sqo.g` = 1 / 0, stage 500 × 1068]:

| Phần | Ngang | Dọc |
|---|---|---|
| Rộng khung | 680 | min(`sqo.h`, 680) = 500; nội dung = 500 − 20 − 20 = 460 |
| Cột trái `sqp` | ô 250 × 345, padRight 5 | ô 460 × 290 cả hàng; `x` = 460 − `sqp.a()` (0x31e5fb4 = rãnh 202 + 44) = 214, gọi `sqp.a(214)` 0x31e4ccc |
| Khối phải | ô 380 × 345, padLeft 5, cùng hàng | hàng mới: ô 460 × 360, padTop 8 |
| Trong khối phải | tab "Chỉ số" (cao 32, growX), `sqcn` (cao 0 khi không có sứ quân), Stack(ScrollPane `inventory-detail`, Table(nhãn `r` rộng 340)) | như ngang, nhãn `r` rộng 420 (= khối − 40) |
| Cao khung | 425 | 44 + 290 + 8 + 360 + 16 + 20 = **738** |
| Đặt lên stage | `sqau.a(window, stage, bảng, false)` 0x2a1e838: thu theo khung Dialog chung | `sqau.a(…, true)`: Dialog lấp stage, `sqau.a(Window,FFFFI)` 0x2a20038 `setScale(1)`, padTop `squ.e()` = 0; khung giữa phần trên hàng trống 6 như [HudPortraitDialogSpec](../remake/portrait-mode.md#tiến-độ) |
| Nút đóng | `c()` 0x2c86388: (x + rộng − 36, y + cao − 36), 36 × 36 | như ngang |

Ở 1080 × 2307 (stage 500 × 1068) khung là (0, 162, 500, 738), không thu; cả nút đóng, chữ "Đang tải thông tin..." và chữ hỏng nằm trong màn.

Bản làm lại: `PlayerInfoWindow.Layout`, `PlayerInfoWindow.PortraitBox`, `HudPlayerMenuSpec.Info.Portrait`.

### Cột trái sqp chỉ xem

`sqp.draw` 0x31f2880 với `r` = true (bảng của người khác), so với `r` = false (Bản thân) [REA, diff hai lần giả lập]:
- Nền 9 mảnh `com.d.sqk.aB` 250 × 345.
- Biểu tượng hệ `sqdt.a(batch, 10, 325, hệ)`.
- **Chỉ bản chỉ xem** vẽ chữ **"Cấp N"** (`sqp.b(int)`, "Cấp " + cấp) căn phải ở x = 250 − 10, y-up 335; tên cắt "..." ngắn lại
  cho chừa chỗ chữ cấp (tham số rộng −26 thay cho −20).
- **Không có** thanh vàng (ảnh 200 × 20, biểu tượng 20 × 20, chữ GOLD ở (136, 12)) và **không có** ô "Ẩn Nón" (`sqp.j()` chỉ
  tạo CheckBox khi `r` = false).
- Ô trang bị 48 × 48 theo thứ tự `[0, 1, 8, 6, 7, 2, 3, 9, 4, 5]`, bước 50, như Bản thân.

Chỗ ô và thanh tính theo cao chữ `sqez.q.b()` (chelthm14, 17 theo [hud-windows](hud-windows.md)): giả lập lại 05/12 với cao chữ 17
(lần trước dùng 20, nên ô lệch 3). Bản dọc cho đúng các số Bản thân dọc (`HudSelfSpec.Portrait`: ô và rãnh HP cùng đỉnh 29), nên
cao 17 là đúng. Toạ độ y-up trong `sqp`, đổi sang y xuống (cao − y − cỡ):

| Phần | Ngang (250 × 345, `s` không dùng) | Dọc (460 × 290, `s` = 214) |
|---|---|---|
| Biểu tượng hệ | `sqdt.a(10, 327)` | `sqdt.a(10, 272)` |
| "Cấp N" | căn phải ở x 240 (= 250 − 10), y-up 335 | căn phải ở x 204 (= s − 10), y-up 280 |
| Ô cột trái | x 10, y-up 268 … 68 → đỉnh 29 | x 10, y-up 213 … 13 → đỉnh 29 |
| Ô cột phải | x 192 (= 250 − 58) | x 156 (= s − 58) |
| Biểu tượng HP / EXP | x 10, đáy = đáy rãnh | x 222 (= s + 8), y-up 239 / 215 |
| Rãnh `sqk.M` 202 × 22 | (36, y-up 41) → đỉnh 282; EXP (36, 17) → 306 | (248 = s + 34, y-up 239) → đỉnh 29; EXP (248, 215) → 53 |
| Phần đầy | rãnh + 1 (y-up), cao 20 | như ngang |
| Chữ thanh | trắng, căn giữa ở x 137 (= 36 + 101), đỉnh y-up 62 = đỉnh rãnh − 1 | căn giữa ở x 349 (= 248 + 101), y-up 260 / 236 |

Hình nhân vật không do `sqp` vẽ: `sqfa.draw` (1.1.2, 0x2b531f0) vẽ nó qua Runnable `sqfd`/`sqfe` ở khung (u + (x − 54) / 2, v + 130) so với
góc trên-trái bảng nền, tức ((x − 54) / 2, 130) so với cột trái; chân ở thêm (33,5; 82). Ngang x = 250 → chân (131,5; 212), dọc x = s = 214
→ (113,5; 212) (`HudSelfSpec.Figure.Foot`). Cách tính và giả lập: [hud-windows.md](hud-windows.md#chỗ-nhân-vật-trong-hồ-sơ).
Hình đó dựng bằng `sqfa.c` → `sqbr.a(sqcc, false)` (`a29` 0x87863c → `a18`), quay phải `e(2)`: người đeo cánh đứng khung nhảy bước 1, kiếm dựng dọc
(REA 09/12, [Hình khi có cánh](character-sprites.md#hình-khi-có-cánh)); remake `CharacterRig` qua `CharacterLook.Winged`.

Bản làm lại: `PlayerInfoWindow.SheetColumn`, `HudPlayerMenuSpec.Sheet`. Chân hình nhân vật khi ngang (131,5; 212) (trước 11/12: (125, 211) ước).

### Chạm món đang mặc

[REA, giả lập `sqq.touchDown` và `sqfe.a(II)`]:
1. `com.g.h.sqq.touchDown` 0x31e2e1c → `sqp.a(sqp,F,F)` 0x32021b0 → tìm ô `sqp.a(FF)` 0x31f1c08 (rộng, cao của `sqp`, cao chữ
   `sqez.q.b()`, bảng thứ tự ô) → `sqp.a(sqp,I)` 0x3202480 → `sqp.c(I)` 0x31ff600: đặt ô chọn `c`, gọi listener `sqfe.a(ô, 1)`.
2. `sqfe.a(int,int)` 0x2c93fdc: món = `sqp.a(y, sqp.a[ô])` 0x31feb24 (đọc `sqcd.J[loại]` của người được xem). **Ô trống: không mở
   gì.**
3. Có món: `com.g.sqa.O()` (một `com.g.e.sqcm`) `.a(stage, món, sqfe.j, null)` 0x2b5d3fc → `a(…, "Chi tiết vật phẩm")` 0x2b5d810.
   `sqfe.j` là bộ vẽ thân `com.g.a.sqe`; tham số `com.g.l.sqi` = null nên hàng nút `com.g.h.sqn.a(new Array())` 0x31d5c30 rỗng:
   **bảng chỉ xem, không nút**.
4. `sqfe.b(sqcd)` 0x2c8a59c đã gọi `com.g.a.sqe.a(sqcd)` 0x27e1adc đặt `k` = người được xem; `sqe.b()` 0x27e1e18 trả `k` (null thì
   `sqio.f`, chính mình). Thân bảng `com.g.a.sqe.a(Batch, sqf, x, y, w, h)` 0x27e2e2c dùng `b()` cho:
   - "Yêu cầu cấp: N" đỏ khi cấp **người được xem** (`b().M`) < cấp món (`squ.i`);
   - dòng bộ đồ `sqe.c(sqf)` 0x27e24d4 → `com.mh.t.sqc.a(món, b().J, b().h, sqq)`: đồ mặc và hệ của người được xem;
   - dòng giới tính: `squ.j` so với `b().g`.
5. Dòng "Độ bền: r/l" dùng `sqf.r` (còn) và `squ.l` (tối đa của mẫu), vẽ khi l ≥ 1, đỏ dưới 30 %. Bản ghi món trong `s2c/9` 0x6b có độ
   bền của từng món mặc (`captures/arena-2026-12-04/info-probe.log`: 20, 16, 49, 41, 53, 45).

Bản làm lại: `PlayerInfoWindow.Slot` gọi `Host.ItemInfo(món, −1, −1, null, null, người được xem)`: `ItemInfoWindow` không nút, không
hỏi GearBonus, cấp / giới tính / hệ / đồ mặc lấy của người được xem. Server gửi độ bền đồ mặc ở cuối PlayerInfo 230 (giao thức 6,
[social.md](../../game-server/docs/rules/social.md#xem-thông-tin)).

### Bảng chỉ số sqax

`sqax.draw` 0x39087c0 giả lập ở rộng W = 380, cao 300 (y-up, gốc dưới trái) [REA]:

| Phần | Vị trí | Ghi chú |
|---|---|---|
| "ĐIỂM TIỀM NĂNG" | (0, 300), căn trái | số điểm (`sqaa.a(J)`) căn phải ở (W, 300); người khác: 0 |
| Thẻ tiềm năng | NinePatch (0, 235), (193, 235), (0, 190), (193, 190), mỗi thẻ 187 × 40 | rộng thẻ (W − 6) / 2; cột phải ở x = W − rộng thẻ |
| Tên thẻ | thẻ + (5, 30), căn trái | thứ tự Cường Lực, Nội Lực, Thân Pháp, Thể Lực (`sqax.a`) |
| Số của thẻ | căn phải ở x thẻ + 148 (= phải thẻ − 39), y thẻ + 30 | `String.valueOf(int)` |
| Dấu cộng | 24 × 24 ở (158, 243), (351, 243), (158, 198), (351, 198) | phải thẻ − 29, đáy thẻ + 8; chỉ nhánh của chính mình (xem dưới) |
| Đường kẻ | (0, 180, W, 1) | |
| "CHỈ SỐ" | (0, 175), căn trái | |
| Dòng chỉ số | cách 20 | giá trị căn phải ở W − 10 (ví dụ "0%" ở (370, 70)) |

Bảng của **người khác** đo trên máy 05/12 (BXH → Xem thông tin, `captures/bxh-info-0512/`) [Đo]: không dấu cộng, không số điểm cạnh
"ĐIỂM TIỀM NĂNG", số của thẻ căn phải cách phải thẻ 8 (phải thẻ 632,5 / 805, chữ số hết ở 624,8 / 797,4). Lần giả lập trên (dấu cộng,
số điểm, phải thẻ − 39) là nhánh của chính mình. Dòng "Sứ quân X (Chức)" dưới tên: remake chưa có sứ quân nên chưa vẽ.

Bản làm lại: `PlayerInfoWindow.StatsColumn`, `HudPlayerMenuSpec.Stats` (`OtherValueInset` 8). Lề trong của ScrollPane `inventory-detail`
chưa đo, tạm lấy 14 như `inventory` của Bản thân, nên bảng rộng 352 thay vì 380 của lần giả lập (Còn mở).

### Dòng sứ quân sqcn

`com.g.r.sqcn.draw` 0x369b1e8 [REA]:
- `sqaf.a()` sai (chưa vào sứ quân) thì không vẽ gì.
- Có sứ quân: cờ `sqh.bB[cờ]` ở (8, 4), rồi chữ "Sứ quân <tên> (<chức>)" bắt đầu ở x 34, cắt "...", màu `sqcj.a` (= `sqb.p`).
- Bảng màu `sqcj` (clinit 0x3692d5c): `a` = `sqb.p`, `b` 26324f, `c` 5f6b85, `d` d06a10, `e` cc2f27, `f` 1f8a3a; hằng `g` 40, `h` 34.

Bản làm lại chưa có sứ quân, nên ô này cao 0 (`HudPlayerMenuSpec.Info.FactionH`).

## Hộp gửi khiêu chiến (com.g.m.sqj)

**Bố cục** (jadx `sqj`) [REA]:

| Phần | Chi tiết |
|---|---|
| Tiêu đề | "Khiêu chiến" |
| Lời `d` | `sqp.a("")`, xuống dòng, rộng 364, `padTop 14` |
| "Cho xem" | CheckBox, biểu tượng `ld_mark_view` 20 × 20 (`sqh.bS`). Mở hộp → bật |
| "Không dùng kỹ năng" | CheckBox, biểu tượng `ld_mark_noskill` (`sqh.bT`). Mở hộp → tắt |
| Vị trí hai ô | căn trái, `padLeft 28`; ô đầu `padTop 12`, ô sau `padTop 10` |
| Hàng nút | `padTop 16`: "Gửi" `blue-bd-2-16` 130 × 40 `padRight 16`, "Huỷ" `btn-gray-bd-16` 130 × 40 (chữ "Huỷ" dấu kiểu cũ, khác "Hủy" của Báo cáo) |
| Hàng đệm | rộng 420 |

**Mở hộp:** `sqr.a(String,int)` 0x33ee284 chỉ kiểm tên khác rỗng rồi gọi `sqj.a(stage, tên, cấp)` 0x33d0d58. Hàm này:
- ghi tên vào `g`;
- đặt lời **"Mời <tên> (cấp N) đấu"** (cấp ≤ 0 thì "Mời <tên> đấu");
- bật "Cho xem", tắt "Không dùng kỹ năng";
- gọi `a_(stage)`.

**Bấm "Gửi"** → `sqk.run` → `sqj.b()` 0x33d3090:
1. Tên trùng đúng tên mình (`String.equals`, phân biệt hoa thường): toast **"Không thể khiêu chiến chính mình."**, hộp vẫn mở.
2. Còn lại:
   1. `hide()`;
   2. gửi `sqnj.a(tên, "", choXem, 0, false, khôngKỹNăng)` → **`c2s/16 string tên; string ""; i64 0; u8 choXem; u8 0; u8 khôngKỹNăng`**;
   3. toast **"Đã gửi lời mời khiêu chiến tới <tên>."**
- Bước này không kiểm tra kết nối.

## Hộp nhận lời mời (com.g.m.sqf)

**Bố cục** (jadx `sqf`):
- Hằng: thời gian 20 giây, rộng 440, biểu tượng 44.
- Tiêu đề "Khiêu chiến".
- Biểu tượng `ic_action_challenge` 44 × 44, căn trên, `padRight 14`.
- Bảng nội dung rộng 400, `padTop 14`, gồm:
  - lời `f` (xuống dòng, rộng 326, có listener `sqg`);
  - `g` (`padTop 4`);
  - bảng biểu tượng `h` (`padTop 4`);
  - đếm ngược `i` (`lb-regular-14` màu `sqb.p`, `padTop 6`).
- Hàng nút `padTop 16`: "Đồng ý" `blue-bd-2-16` / "Từ chối" `btn-gray-bd-16`, mỗi nút 130 × 40, `padRight 16`.
- Hàng đệm rộng 440.

**Gói `s2c/17`** (`com.mh.u.sqc.a(sqn, z)` 0x1faa998) [REA]:
- Luôn đọc: `string uuid; string tên; i64`.
- Khi z và còn ≥ 16 byte (`sqn.i()`), đọc thêm: `i32 id; i16 cấp; i32 thắng; i32 thua; u8 choXem; u8 khôngKỹNăng`, và đặt cờ `c` (có
  phần mở rộng) = true.

**Mở hộp:** `sqf.a(Stage, sqc)` 0x33c5630 [REA]:
- Có phần mở rộng:
  - lời **"<tên> (cấp N) mời bạn đấu"**;
  - dòng `g` **"Thắng W, Thua L"**, cho hiện;
  - bảng `h` có `ld_mark_view` + "Cho xem" (khi choXem) và `ld_mark_noskill` + "Không dùng kỹ năng" (khi khôngKỹNăng).
- Không có phần mở rộng: **"<tên> mời bạn đấu"**, `g` rỗng và ẩn, bảng `h` rỗng.
- `l` = 20 (giây còn lại), `m` = −1; `b()` đặt chữ đếm ngược **"tự đóng sau 20 giây"**.

**Đếm ngược** (`act` 0x33cc78c):
- `l −= delta`.
- `l ≤ 0` → `a(false)` (tự từ chối).
- Còn lại → `b()` cập nhật chữ khi `max(0, ceil(l))` đổi.

**Đồng ý** (`sqh.run` → `sqf.a(true)`):
1. `k` = true, `hide()`.
2. `sqr.d()` hiện hộp chờ `com.g.e.sqjp` (`sqju`, hết giờ `com.g.m.sqt`).
3. Gửi **`c2s/17 u8 1; string uuid; string ""`**.

**Từ chối** (`sqi.run` → `a(false)`): `hide()`, gửi **`c2s/17 u8 0; string uuid; string ""`**, không có hộp chờ.

Trước khi gửi, `sqnj.a(ZSS)` gọi `com.mh.u.a.sqa.a(z, uuid)`. Hàm này trả 0 khi chạy giả lập (chưa rõ để làm gì).

## Bản làm lại đã có gì

Từ 05/12 (giao thức 5; độ bền đồ mặc trong PlayerInfo từ giao thức 6). Server: [game-server/docs/rules/social.md](../../game-server/docs/rules/social.md). Lệnh grep:
`games/Assets/Games/Runtime`, `Core/Social`, `Core/Net/Opcodes.cs` và `game-server/crates`.

| Phần | Bản làm lại | Còn thiếu |
|---|---|---|
| Khung mục tiêu | `HudInfo(root, TapSelected, selected: true)`; vùng chạm `HudLogic.SelectedTapHits` (248 × 100 trừ dy ≥ 76 và dx > 73); `WorldHud.SelectedTapped` → `WorldScreen.OnSelectedTapped` mở menu | — |
| Chọn người chơi | `MapView.PlayerAt` + `MapAttack.PlayerTapHits` (dx ∈ [−8, 25], dy ∈ [−16, 48]) → `MapView.SelectPlayer` | chạm mục tiêu đang chọn (bước 1 của `sqis.g`), chạm quái, NPC, đồ rơi |
| Menu `sqbe` | `PlayerMenuPopup` (`HudPlayerMenuSpec.Menu`): nền 200 × (26 + 50n), mũi nhọn, dòng 184 × 44 bước 50, biểu tượng 28, chữ 14; nhấn ngoài nền thì đóng; menu tự đóng khi mục tiêu không còn | popup Bạn bè hiện có vẫn theo `HudFriendsSpec.Popup` |
| Danh sách nút, luật xám | `Core/Social/PlayerMenu.cs`: 5 nút (`k` + 2009 + 2010/2011), Khiêu chiến xám theo bản đồ (M29), cấp mình, cấp người kia; bấm nút xám thì toast lý do, menu ở lại | Giao dịch, sứ quân, chặn khiêu chiến (`af`), cờ `sqff.c` |
| Khiêu chiến | gọi `WorldHud.DuelInvite(tên, cấp)` (nhánh Đấu Trường mở hộp gửi `sqj`) | trận PvP ([arena.md](../../game-server/docs/rules/arena.md)); nút sáng ở M29 (thứ tự 28) |
| Kết bạn | `WorldHud.AddFriend` như cửa sổ Bạn bè (Online: FriendAdd 171) | — |
| Xem thông tin | `PlayerInfoWindow` 680 × 425, dọc 500 × 738 hai khối xếp dọc (`Layout`); cột trái chỉ xem, tab Chỉ số, bảng chỉ số; "Đang tải thông tin..." rồi hết 5 giây hay không có người đó thì "Chưa lấy được thông tin. Hãy thử lại sau."; chạm món đang mặc mở Chi tiết món chỉ xem theo người được xem, có độ bền; gói PlayerInfo 230 (nguồn bản đồ/BXH, độ bền và Đúng hệ / Bộ cùng hệ của đồ đang mặc từ giao thức 6); mở từ BXH xem được người offline; người Ẩn Chỉ Số thì hiện câu thay cho số | sứ quân, kỹ năng; Offline hỏng ngay |
| Chặn / Bỏ chặn chat | hộp xác nhận (`UiKit.Ask`), toast ngay; danh sách chặn lưu trên server theo nhân vật (ChatBlock 231 / ChatBlocks 231), xin một lần mỗi phiên; tin của người bị chặn bị bỏ ở mọi kênh và tin riêng, dòng cũ và bóng chat bị xoá | hộp Danh sách chặn `com.g.d.sqa` |
| Báo cáo | `ReportWindow`: 4 ô chọn một, Gửi xám tới khi chọn, chờ 10 giây; Report 232 / ReportResult 232; server ghi báo cáo và tự chặn chat người đó (danh sách chưa đầy); được thì client xin lại danh sách chặn (ChatBlock 0) thay cho tự thêm như game gốc; trả lời tới sau 10 giây chờ vẫn xin lại danh sách chặn nhưng không đóng hộp Báo cáo đang mở (12/12) | trang quản trị chỉ có danh sách (`GET /reports`) |

## Còn mở

| Việc | Đã thử | Cách làm tiếp |
|---|---|---|
| **Mũi tên đỏ chỉ người đang chọn** | Tìm trong bảng ảnh `sqh`: chỉ thấy `marrow` 16 × 16 (`i`), `pointer` 48 × 288 (`o`), `iconfocus` 18 × 13 (`q`), `pointer_arrow` 28 × 28 (`s`), `arrow` 24 × 27 (`t`). Chưa thấy lớp nào vẽ mũi tên trên đầu người chơi | lần ngược từ hàm vẽ người chơi của `sqis` / `sqjn`, tìm chỗ đọc `sqh.o` hoặc `sqh.t` |
| Lề trong ScrollPane `inventory-detail` của bảng Thông tin (bảng chỉ số rộng 380 hay nhỏ hơn) | Giả lập `sqax.draw` ở W = 380; lề của style chưa đọc | đọc style `inventory-detail` trong skin, hay chụp bảng Thông tin trên máy |
| Chân hình nhân vật trong cột trái `sqp` chỉ xem khi ngang | Thanh HP / EXP, ô, chữ cấp đã đo (giả lập 05/12, cả hai hướng); hình nhân vật là actor con, dọc lấy như Bản thân dọc | đọc chỗ actor nhân vật trong `sqp.layout` / hàm dựng `sqp(Z)` |
| Dòng bộ đồ khi chạm món của người khác (Online) | Game gốc tính trên máy từ đồ mặc của người được xem (`com.mh.t.sqc.a`); bản làm lại Online lấy dòng bộ từ server (GearBonus) và chỉ hỏi được cho đồ của mình, nên bảng người khác không có dòng bộ | thêm GearBonus của người khác vào PlayerInfo, hay gửi đủ dữ liệu bộ cho client tự tính |
| Ảnh máy bảng Thông tin dọc | Chỉ có giả lập; chưa chụp máy | chụp `sqfe` dọc trên máy rồi so `captures/evidence-playerinfo-0512/portrait` |
| Chiều cao chữ và ô chọn của hộp Báo cáo | Mới có pad và rộng từ jadx | chạy `sqbb.layout` với `sql`, hay chụp hộp Báo cáo trên máy |
| Chạm trúng mục tiêu đang chọn (`sqlr.H`, `sqkx.c(II)`) trên bản đồ | Thấy `sqis.g` hỏi `H` trước, nhánh sau chưa chạy | chạy `sqis.g` với `sqkx.c` trả true rồi đọc tiếp |
| Ai gửi `c2s/1284 00` (lúc đăng nhập hay khi mở Danh sách chặn) và ai mở `com.g.d.sqa` | Chưa tìm chỗ gọi `sqh.a()` 0x2931a3c | quét lệnh `bl 0x2931a3c` và chỗ tạo `com.g.d.sqa` |
| Thông báo "chế độ chặn khiêu chiến" của chính mình (`sqlp.b`) | Mới đọc chuỗi trong jadx | chạy `sqlp.b` với `sqio.f.af` = true |
| `s2c/16` (bị từ chối), `s2c/17` khi đang mở hộp, `sqr.a(sqn)` | Chưa chạy giả lập | chạy các hàm `sqr.a(L)` (0x33ecdb4, 0x33eb7c8, 0x33f3330, 0x33eea10, 0x33f054c) |
| Hết giờ hộp chờ sau "Đồng ý" (`com.g.m.sqt`), thời gian chờ (`sqju.a(sqj.a(sqd))`) | Thấy `sqju.a(0)` vì `com.mh.u.sqd.b()` = null khi giả lập | đặt `com.mh.u.sqd` giả rồi chạy lại |
| `sqt.c(I,Z)` (danh sách `o`/`l`) dùng ở đâu | Đã chạy giả lập hàm, chưa tìm chỗ gọi | quét lệnh `bl 0x1d70abc` |
| Toạ độ thật của hộp Báo cáo / Khiêu chiến trên màn hình | Mới có cấu trúc Table (pad, rộng); vị trí phụ thuộc layout của `sqbb` | chạy `sqbb.layout` hoặc chụp `captures/arena-2026-12-04/kc-gui.png`, `kc-nhan.png` để xác nhận |
| Popup Bạn bè hiện có (200 × 104) so với công thức `sqbe` (126 cho 2 dòng) | Mới so trên công thức | chụp popup Bạn bè trên máy rồi đối chiếu |
| `com.mh.u.a.sqa.a(Z,String)` trước khi gửi `c2s/17` | Trả 0 khi giả lập | đọc jadx hoặc chạy hàm này |
