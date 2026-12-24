# Chế độ màn hình dọc

Game gốc (1.1.2, 1.2.0) có chế độ dọc: **Cài đặt › MÀN HÌNH › Hướng: Ngang | Dọc**, áp dụng sau khi mở lại game.
Bản làm lại (games/) làm theo đúng cách đó. Nguồn: binary 1.1.2 (`libgdx-flashds.so`, jadx) và Frida trên máy thật ngày
03/12/2026 (máy 1080×2400, vùng game 1080×2307, nick phamnguyen). Ảnh và cây scene2d đo được nằm ở
`captures/portrait-2026-12-03/` (thư mục không đưa lên git), có `report.md` liệt kê từng khung.

## Cơ chế

| Game gốc | Bản làm lại |
|---|---|
| Manifest `screenOrientation=6` (sensorLandscape) | Player Settings giữ như cũ (chỉ ngang) |
| `AndroidLauncher.onCreate`: `files/orientation.txt` = "portrait" → `setRequestedOrientation(7)` | `StageMode.ApplyScreen()` trong `GameApp.Awake`: dọc → `Screen.orientation = Portrait`, ngang → xoay theo cảm biến, chỉ ngang |
| Kho cài đặt `com.mh.sqlr`, khoá `screen_orient` | `HudPrefs.Orientation` (0 ngang, 1 dọc), đọc **một lần** lúc mở game (`StageMode.Portrait`) |
| `OrientationPolicy.a(Stage)` (0x25e0cf0) gọi `sqt.a(w, h)` của ≥ 51 cửa sổ | Mỗi phần có bố cục dọc riêng (xem bảng tiến độ) |

### Cài đặt

Bấm Ngang/Dọc thì lưu ngay. Nếu khác hướng đang chạy, hiện hộp chung `com.g.e.sqam` (`UiKit.Ask`):
"Cần mở lại game để chuyển sang màn hình dọc." hoặc "…ngang.", xuống dòng "Thoát game ngay?", hai nút **Thoát** và **Hủy**.
Câu chữ chép từ ảnh máy (`L-orient-prompt.png`, `P-orient-back.png`), vì chữ trong binary đã bị mã hoá. Chưa rõ chỗ xuống dòng
là `\n` hay do tự ngắt dòng.

### iOS

iOS không cho đặt `Screen.orientation` sang một hướng không có trong Info.plist. `Editor/IosPortraitPlist.cs` thêm
`UIInterfaceOrientationPortrait` sau khi build. Khi chơi ngang, `StageMode` tắt `autorotateToPortrait`. Phần này chưa thử trên
máy iOS thật.

Vùng game khi chơi dọc (05/12, người dùng báo trên iPhone "cả khung game lệch lên"): máy Android đo tự cắt phần tai thỏ (vùng game
1080×2307 của màn 2400), còn iOS vẽ cả dưới tai thỏ / Dynamic Island và thanh home, nên khung 500×h bị kéo lên dưới tai thỏ.
`StageSize.Insets()` lấy phần trên, dưới ngoài `Screen.safeArea` khi chơi dọc; `StageSize.Current()` tính stage theo chiều cao còn lại,
`CanvasHeight()` cộng thêm phần chừa theo cùng tỉ lệ, và `SafeAreaFit` (trên nút `Screens` của `UiRoot`) đặt các màn vào vùng giữa;
nền vẫn phủ cả màn. Thanh tin chạy không chừa đỉnh lần nữa (`NoticeTickerOverlay.SafeTop`). Chơi ngang và mock không đổi. Chưa thử trên
máy iOS thật.

Dải đen trên bản đồ dọc (06/12, ảnh iPhone của người dùng sau `f9f8d8cf`: M1, đen ngang màn từ giữa xuống tới mặt đất, và đen ở hai
mép trên/dưới):
- **Nguyên nhân chính không do tai thỏ.** `MapView.Layout` phóng nền xa theo cao stage (`FarScale`, `FarTop`) nhưng đặt nền gần ở cỡ gốc
  bám đáy (`view.y − 528`). Ở stage dọc (1068 Android, 967 iPhone sau khi chừa vùng an toàn) giữa đáy dải trời (cao − 590), đáy nền xa và
  mép trên phần kín của nền gần hở một dải chỉ có màu xoá màn đen. Mock 1080×2307 không tai thỏ cũng thấy dải này. Giả lập binary
  (`squ.b()` 0x73d8ec, `squ.a(sql, …)` 0x73fd68, [06-map-mobs](../app/events/06-map-mobs.md#nền-gần)): game gốc phóng nền gần cùng hệ số
  `s` với nền xa, neo đáy stage. Sửa: `MapView.NearTop` + `Backdrop.Place(…, scale)` cho nền gần; cỡ phóng làm tròn nửa lên như Java
  (`MapView.Scaled`).
- **Hai mép đen trên/dưới** do `SafeAreaFit` (`f9f8d8cf`) thu cả màn (kể cả bản đồ) vào vùng an toàn. Nay chỉ HUD ở vùng an toàn:
  `SafeAreaBleed` trên nút `Viewport` (và lớp đen đổi map `SwapBlank`) của `WorldScreen` bù lại đúng phần chừa (`StageSize.InsetsOnCanvas`),
  nên nền và ô bản đồ vẽ cả dưới Dynamic Island và thanh home; khung nhìn bản đồ cao theo cả màn (camera, nền tính theo khung này).
  Trận đánh và các màn khác vẫn trong vùng an toàn như `f9f8d8cf`.
- Không liên quan `2d3d6580` (bỏ `Canvas.ForceUpdateCanvases`): bố cục nền tính lại mỗi khung trong `MapView.Layout`, `SafeAreaBleed` đặt
  offset ngay lúc bật và mỗi `Update`, không cần ép vẽ canvas.
- Mock giả tai thỏ: `CLLT_MOCK_SIZE=1206x2622 CLLT_MOCK_SAFE=186,102` (iPhone 16 Pro, điểm ảnh trên, dưới; `StageSize.SafeAreaOverride`).
  Test: `PortraitModeTests` (vùng chừa, đổi ra canvas, nền xa/gần ở stage 500, 1068, 967 theo số giả lập). Chưa thử trên máy iOS thật.

## Khung hình

`com.tlgdx.twelvelord.sqo.a(ZZ)` (0x25b8c70) cho chiều rộng tối thiểu: 500 khi dọc, 960 hoặc 1280 khi ngang.
`sqo.b(ZZ)` (0x25b8e0c) cho chiều cao tối thiểu: 889 khi dọc, 500 hoặc 720 khi ngang. Cạnh còn lại tính theo tỉ lệ màn hình
(`StageSize.Of(w, h, portrait)`). Máy 1080×2307 cho stage 500×1068, khớp số Frida. Thế giới vẽ cùng tỉ lệ với bản ngang;
canvas Unity vẫn cao `stage h × 1.2`.

Toạ độ trong code:
- `Hu.Put` viết theo khung ngang 1068×500. Phần neo phải hoặc dưới giữ khoảng cách tới mép, nên vẫn đúng khi dọc.
- `Hu.PutPortrait` viết theo khung dọc 500×1068, dùng cho các bố cục dọc riêng.

Cửa sổ scene2d đặt bằng `sqat.a(Window, Stage, Actor, Z)` 0x28f6f60: Z (cờ dọc của cửa sổ) bật thì Dialog lấp stage ở tỉ lệ 1, không đo khung; không thì `sqat.a(W,S,A)` 0x28f6634 dùng tỉ lệ min(1, W/w, H/h) (`sqat.a(FFFF)` 0x28f5640), khung (0, 0, W/s, H/s), padTop `squ.e()`.

## HUD bản đồ

`R = max(0, round(h · 60 / 889) − 60)`: số nâng của `com.g.t.sqag` (`m = 60`, `n = 889`), giống nút lệnh `HudActionButton`.
Với h = 1068 thì R = 12.

Nhánh dọc của `com.g.t.sqag.a(float w, float h, boolean dọc)` (1.1.2, 0x36a468c). y tính từ đáy lên:

| Phần | Công thức (địa chỉ) | Ở 500×1068 | Frida |
|---|---|---|---|
| Nút đánh 100×100 | x = W − 32 − 100 (0x36a6d08), y = 60 + R (0x36a6d24, 0x36a708c) | 368, 72 | 368, 896 |
| Nút nhảy 72×72 | x = đánh.x − 72 − 8, y = đánh.y + 14 (0x36a813c) | 288, 86 | 288, 910 |
| Nút đổi mục tiêu 44×44 | x = W − 32 − 44 (0x36a8490), y = đánh.y + 100 + 8 (0x36a87d4) | 424, 180 | 424, 844 |
| Joystick | `sqct.a(140)` (0x36a8d40, ngang 175), tâm (102, R + 66 + 70) (0x36aa41c, 0x36aa2a4) | tâm 102, 148 | khớp ảnh `P-map.png` |
| Vùng joystick | rộng = nhảy.x − 8 (0x36a9d08), cao 260 + R | 280 × 272 | 0, 796, 280×272 |

Các phần sau lấy từ Frida (`P-map.tw.log`), tức đọc lúc chạy:
- Bảng nhiệm vụ `v.sqef`: cùng chỗ với bản ngang (0, 150; nền ở y 179). Nền rộng 214 (ngang 234), chữ rộng 210/204 (ngang 250).
- Nút chat `sqci`: 16, 736, 40×40.
- Dòng FPS: 12, 1042.5 ở đáy trái. Bản làm lại giữ cách neo đáy như bản ngang.

`sqag.a(Z, n)` 0x36a2158 = dọc ? max(n, 60 + R) : n. `sqbq.c()` = `sqag.a(sqo.g, 30)` (đáy chat trong trận), `sqg.b()` = `sqag.a(sqo.g, 2)` (đáy hàng nút NPC).

<a id="gửi-thư-dọc"></a>

### Gửi thư dọc

`sqcx` dựng `new com.g.h.squ(460, 460, 604, 288, true)` (i4 − 268 = 288) ở góc trên trái Stack, tức (20, 80) tính từ góc khung 500×704.
Một cột, rộng ô = 460 − 8 = 452. Số lấy từ hàm dựng Java của `squ` (1.1.2); hàng ô đính kèm rộng 318 = 6 × 48 + 5 × 6 (`sqaf.getPrefWidth` 0x30b2674).

| Phần | Công thức | y trong form | Cỡ |
|---|---|---|---|
| Nhãn người nhận | cao 20 | 0 | 452×20 |
| Ô người nhận | cao 34 | 20 | 452×34 |
| Nhãn chủ đề | padTop 2, cao 20 | 56 | 452×20 |
| Ô chủ đề | cao 34 | 76 | 452×34 |
| Nhãn nội dung | padTop 2, cao 20 | 112 | 452×20 |
| Ô nội dung | cao 70 | 132 | 452×70 |
| 6 ô đính kèm (không có nhãn) | padTop 6, ô 48, cách 6 | 208 | 318×48 |
| Phí (trái), nút Gửi thư (phải) | padTop 6, nút 120×40 | 262 | 452×40 |
| Túi `sqbs(460, 288, 0)` | padTop 6 | 308 | 460×288 |

Lưới túi là `com.g.t.sqck` như tab Trang bị dọc: lùi 14, 8 cột ô 48 cách 2, căn giữa. Chữ của nhãn và chữ gợi ý giữ của bản làm lại
(gốc: "Tên người nhận", "Chủ đề thư", "Lời nhắn (không bắt buộc)"). Hộp chọn số lượng neo giữa màn nên đúng cả ngang lẫn dọc.

**Khác gốc (chủ game chọn 16/12), cả ngang lẫn dọc:** túi của tab này chỉ hiện món không khoá, xếp liền nhau; không có món nào thì ghi
"Không có món nào gửi được". Game gốc hiện cả túi và báo "Vật phẩm không thể gửi!" khi chọn món khoá.

Mock: `mock-mail-send`, `mock-mail-send-quantity` với `CLLT_MOCK_SIZE=1080x2307`.

## Kiểm tra

- `Tests/EditMode/PortraitModeTests.cs`: stage 500×1068 của máy 1080×2307, ba nút đúng số Frida, R = 0 ở chiều cao 889.
- Mock (`CLLT_MOCK_SIZE=1080x2307`): màn `hud` và `hud-settings` đặt cạnh `P-map.png` và `P-settings.png`. Nút, joystick,
  bảng nhiệm vụ, nút chat, cụm trên và Cài đặt trùng vị trí. `Tests/EditMode/PortraitHudTopTests.cs`: cụm trên, bàn phím, thanh chat. `PortraitWindowsTests.cs`: cửa sổ nhóm 2, Phúc lợi. `PortraitBattleTests.cs`: trận đánh. `PortraitMiscWindowsTests.cs`: Sứ quân, Danh hiệu, Cẩm nang, Đặc quyền, Nạp, Bạch Hổ, BXH. `PortraitWelfareTabsTests.cs`: các tab Phúc lợi, lề Xóa dữ liệu. `PortraitSmithTests.cs`: Lò rèn, Chế tạo, bảng chi tiết. `PortraitSelfMailTests.cs`: Menu, Bản thân, Hòm thư, Trò chuyện. `PortraitBattleDialogsTests.cs`: chat trong trận, hộp NPC, Cửa hàng, thanh tự động, cửa sổ Tự động, toast. `PortraitLoginTests.cs`: ô logo, FPS 53, Thoát game 35,67, điều kiện hẹp của Đăng ký, bệ đá (176, 573), nút tạo nhân vật.
- Chạy batch (test, mock), `StageMode` bỏ hướng lưu trong PlayerPrefs (dùng chung với Editor) và luôn ngang; mock dọc chỉ theo `ScreenOverride`, UiMock đặt nó ngay khi mở chế độ chơi để màn tải và Đăng nhập cũng theo cỡ mock.
- Tên map: đỉnh chữ = đáy nền + (28 + `sqd.b()`)/2, `b()` = 17 với regular14 → đỉnh chữ hoa = nền.y + 10 = 65 (máy 65,3); bản làm lại đặt ô chữ y 58. Còn mở nhỏ: lề trên `squ.e()` khi dọc chưa làm (máy đo = 0; công thức: dọc thì `colau.safetop` nếu ≥ 0, không thì round(safeInsetTop·sqo.i/cao màn)); chiều cao 150 của thanh chat vẫn lấy từ Frida: `sqba.a(FFZ)` luôn đặt 78, `a(Z)I` = 3 hàng dọc / 4 ngang, j = 24 (150 = 78 + 3·24, 174 = 78 + 4·24) nhưng chưa thấy chỗ đặt 150 (không có trong a(FFZ), act, a/b/c/e, setStage, f).

## Tiến độ

| Phần | Trạng thái |
|---|---|
| Hướng trong Cài đặt, hộp hỏi Thoát/Hủy, khoá hướng lúc mở game | xong |
| Khung hình 500 × (500·h/w), tối thiểu 889 | xong |
| Nút đánh, nhảy, đổi, joystick | xong (công thức native) |
| Bảng nhiệm vụ, nút chat | xong (Frida) |
| Cửa sổ Cài đặt | xong (Frida `P-settings.tw.log`): khung 0, 22, 500 × (H − 50); cuộn 20, 50, 460 × (H − 130); 4 nút Thời gian rộng 110; thanh trượt ngắn hơn 20; Bảng ghép tối đa 110 %. Công thức chiều cao lấy từ một cỡ máy |
| Bàn phím 4 nút khi dọc | xong: `sqag.a(FFZ)` đặt (O, P) = (−73, 40 + R) (ngang (0, 8)); bản làm lại dời cả cụm (−73, 32 + R) theo y lên. Chưa có ảnh máy để so |
| Cụm trên phải `sqfq` (nút tròn hai tầng, tên map, ô Khu, hàng sự kiện) | xong (giả lập `sqfq.a(500, 1068, true)` 0x393bd68, layout 0x39198f0, draw 0x39248e0): nút 38×38, Thư 262,50 · Nạp 289,4 · Menu 304,50 · Bản đồ 346,50; chấm thư 288,48; nền tên 388,55 112×28, chữ regular14 rộng 104; ô Khu 388,85 112×26; hàng: nền (500 − (54n + 14), 115, 54n + 14, 60), icon 40 ở x = 500 − 54(n − i), y 121, chữ trên 157; khớp `P-map.png`. **Bản làm lại khác gốc (người dùng chọn 05/12):** khi nút Nạp ẩn (nạp tắt), tầng dưới (Thư, Menu, Bản đồ, chấm thư, nền tên, chữ tên, ô Khu) dời lên 46 (= 50 − 4, đúng một tầng) cho sát góc trên phải; hàng sự kiện dời lên 36 (nền ở y 79, còn dưới đáy khung máu ~75,5 vì mũi tên hàng nằm ngang khung đó); Menu dọc mở ở đáy hàng + 4 nên cũng lên 36. Bật nạp thì về hai tầng như gốc (`HudCluster.PlacePortrait`, `HudClusterSpec.Portrait.NoTopupLift` / `RowLift`) |
| Khung nhân vật | khung của mình không có nhánh dọc (`sql.a5`, `sqv.a1` không đọc cờ dọc); khung người đang chọn dọc ở (W − 254, 290) theo `sqi.a(IZ)` 0x1cc0db0, `sqi.a(Z)` 0x1cc106c |
| Thanh chat khi mở `sqba` | xong: x 8, đáy 268 + R, rộng W − 16 (`sqba.a(FFZ)` 0x3700470), cao 150 (Frida); bên trong theo `sqba.layout` 0x3700fd8: danh sách (10, 4, w − 60, h − 62), mở rộng (w − 44, 6), kênh (10, h − 44), ô nhập (92, h − 54, w − 152, 44), gửi (w − 54, h − 54); khớp `P-chat.tw.log` |
| Dòng chữ chạy `o.sqi` (8, 298, 484×32) | bản làm lại chưa có phần này |
| Chạm tên map, ô Khu, cụm trên | xong: tên map (vùng nền tên) mở Bản đồ thế giới, ô Khu mở Khu vực; cả cụm (4 nút tròn, tên map, ô Khu, mũi tên hàng, 5 icon) chạy lúc chạm xuống như `sqfr.touchDown` 0x390d584, không đổi màu lúc bấm (game gốc không vẽ); `HudClusterTapTests.cs` |
| Khung Dialog dọc dùng chung | xong (`HudPortraitDialogSpec`, Frida `P-friends/P-quests/P-shop.tw.log`): Dialog lấp stage, hàng nút rỗng 6 ở đáy, khung giữa phần còn lại; khung rộng hơn stage thì thu stage/rộng |
| Bạn bè, Nhiệm vụ, Chợ trời, Bản đồ thế giới | xong (Frida, `HudFriendsSpec/HudQuestsSpec/HudMarketSpec.Portrait`, `WorldMapRules`): Bạn bè 500×624, Nhiệm vụ rộng theo stage (528 ở 500), Chợ trời 500×700 một cột; khớp ảnh `P-*.png`. Hàng tìm của Chợ trời (project) đẩy danh sách xuống 36 |
| Phúc lợi: khung, tab, Điểm danh | xong (giả lập `sqf.d(FF)` 0x2f0e1a0, `sqf.c` 0x2f2062c, `sql.a(F)` 0x2f34330, `sql.draw` 0x2f3c6c8): 3 cột tab 112×68 bước 74, chấm đỏ 18×18 ở (rộng tab − 20, đỉnh + 2); trang Điểm danh rộng 456, cuộn 1020, ba khối 352 / 174 / 474 ở y 0 / 362 / 546, tỉ lệ 1; khớp `P-welfare.png` về bố cục. Bản làm lại: khung xanh `ui/x1`, tab lưới theo số tab đang hiện ([Phúc lợi](#phúc-lợi)) |
| Phúc lợi: Online, Tri ân, Mua chung, Giftcode, Nạp đầu | xong theo giả lập 1.1.2, chưa có ảnh máy (`HudWelfarePageSpec`, `WelfarePortraitTabs`): hàng đầu `sqab` biển 162×32 ở (8, +4), chữ tiến độ (12, +56), nút (W−148, +2), cao 70; hàng thẻ `sqad` 4 + n·(w+4), vừa thì căn giữa, cuộn sẵn tới thẻ chưa nhận; thẻ `sqd.a21` 0x2ee5ef0 nhãn h·27/202, ô 48 bước 52. Online `sqv` 606 (khối cấp 216, thẻ 146×202; khối online ở 302, 234, thanh rộng min(360, W−40)); Tri ân `sqae` 570 (hai khối ở 0/304, 196, thẻ 130×180); Mua chung `sqs` 990 (gói 168×176, mốc 132×182, bước 438); Giftcode `sqn` 798 (hộp trên 380, danh sách ở 392, 3 dòng mỗi trang); Nạp đầu `sqb` toàn màn, cuộn (22, 86, W−44, H−112), cột bước 294. Còn mở: tab Gói ngày (1.2.0); hộp xám Tri ân không có ở 1.1.2 (giữ của bản làm lại); chữ trống Giftcode lấy 1.1.2; chấm đỏ chỉ trên Điểm danh. Bản làm lại bỏ Tri ân, Mua chung (05/12, [Phúc lợi](#phúc-lợi)); số của `sqae`, `sqs` chỉ còn trong dòng này |
| Menu `sqbl` | xong (giả lập `sqbl.a(Stage)` 0x2956b14, Frida `P-menu.tw.log`): đỉnh = `sqfq.a()` 0x393d894 + 4 = 179; cao = max(60, min(330, H − 179 − 8 − 84)) + 84 (414 ở H 1068); nội dung 330 = 4·(15 + 2 + 61) + 3·6, không cuộn khi vừa. Máy (1.2.0) có thêm Đổi tên, Ngoại hình nên khung cao hơn. Còn mở: khoảng cách trong (bản làm lại 340, gốc 330) |
| Bản thân: Trang bị, Chỉ số, Kỹ năng | xong (`sqp.a()` 0x3087b0c, `sqdn.a(Batch,IIIZ)` 0x381c0c4 giả lập, `sqax.draw` 0x36dc9f0, `sqfb.a(IF)` 0x38d7cd4; Frida `P-char*.tw.log`): khung 500×792 đỉnh 135; rộng nội dung min(W, (int)(sqo.f()·0,82)) − 40 = 460; cột trang bị 460 − (202 + 44) = 214; ô tiền 146 bước 156, đỉnh H − 20 − 48 − 32 + 6 = 698 (Table cha đặt ở 6), vùng chạm nút + ở 688; tab x 73 + 118n, y 342; Chỉ số thẻ (int)((W − 5)/2) = 213; cây kỹ năng thu 0,72 theo x (x ô = 74 + round((dx + 21)·0,72), y giữ), đường nối 3 lớp 6/4/2 màu a58550/ebd296/fef3c6 thay ảnh nền, mũi tên cắt (134,141,20,15) của `skill_tree_bg` vẽ 16×12; khớp `P-char*.png`. Chân nhân vật (133,5; 256) theo [giả lập 11/12](../app/hud-windows.md#chỗ-nhân-vật-trong-hồ-sơ). Còn mở: lời nhắc "Chọn kỹ năng…", góc SkillFocus |
| Hòm thư `sqcx` | xong (jadx `sqcx`, `sqdf.draw` 0x37fcfd0, Frida `P-mail.tw.log`): khung 500×704 đỉnh 179; danh sách (20,80,460,250), chi tiết (20,336,460,300); nút 110×42 ở x 20/136/254/370, y 642; tab x 63/200/318 rộng 135/116/116; dòng thư rộng thêm 112 (j − 48); khớp `P-mail.png`. Còn mở: chữ trong khung chi tiết cao hơn máy khoảng 3 |
| Hòm thư, tab Gửi thư `com.g.h.squ` | xong 16/12 (hàm dựng Java 1.1.2, [Gửi thư dọc](#gửi-thư-dọc)); trước đó dùng số đo màn ngang nên các ô lệch và hộp số lượng văng ra ngoài mép phải. Chưa có ảnh máy |
| Trò chuyện (cửa sổ) `sqkb` | xong (giả lập `sqkb.b` 0x2e19360, Frida `P-chat-open.tw.log`): khung 500 × (82 + max(300, H − 368) + 102) = 884 đỉnh 89; hàng tab cuộn ngang trong 460 (6 × 118); danh sách (20,82,460,700); ô nhập 362, Gửi 90 ở y 824; khớp `P-chat-open.png` |
| Lò rèn, Luyện đá, Chế tạo (`sqjf`, `sqad`) | xong (giả lập `sqjf.b()` 0x2d7af00, `sqad.b()` 0x28a4538 với `sqo.g`; `HudSmithSpec.Portrait`): khung min(W, 668) × 590, đặt giữa theo `sqat.a(W,S,c,true)` 0x28f6f60 (tỉ lệ 1) → (0, 236); Stack 460×400 (400 hằng) + hàng rỗng 48; tab x 132/250 y 44; Bắt đầu (370, 530) 110×40; đóng (W−36, 0) (`sqjf.k()` 0x2da1ac4); tiền `sqdn.a(B,20,74,460)` → ô 146 ở 20/176/332, đỉnh 490 (lệch 6 như Chợ trời); Nâng cấp `sqbm(18,460,400,true)` 0x314b3b4: hàng ô 48+5 giữa (trái 144, một ô 206, mũi tên +72, phải +124), lưới (0,53,460,209), chữ (0,270,460,130); Kết hợp `sqj.j()` 0x304d17c / `k()` 0x30565f4: lưới cao min(262, 28 + prefH) rồi chữ 130 cách 8, cả khối giữa 400; `sqfs(460)` 8 cột, căn giữa khi ít hơn 8 ô; chữ xuống dòng 432 (`sqfu.a()` 0x395cfc8); Hành trang `sqck` 8 cột. Chưa có ảnh máy |
| Linh thú (Khai Linh, Tẩy Linh, Phóng sinh), Đổi hệ, Ghép Nhẫn | xong: dùng bố cục dọc của `sqad` ở trên (lưới căn giữa theo `sqfs`); nội dung Linh thú của project |
| Bảng chi tiết vật phẩm `sqcl` (túi, Chợ trời `com.g.a.sqb`, Cộng điểm `sqa`) | xong (giả lập `sqcl.a(FF)` 0x2a3a3ec, `sqa.a(FF)` 0x283571c → `sqat.a(W,S,bảng)` 0x28f6634): bảng 400×358 không đổi, đặt giữa theo khung Dialog dọc dùng chung → (50, 352); `sqcl`, `sqe`, `sqb` không đọc cờ dọc. Chưa có ảnh máy |
| Xem thông tin `com.g.e.sqfe` | xong (giả lập `sqfe.b()` 0x2c7489c với `sqo.g`, `sqp.draw` 0x31f2880 với `s` = 214): khung min(W, 680) × 738, hai khối xếp dọc (cột trái 460 × 290, khối Chỉ số 460 × 360 padTop 8, hàng trống 16), đặt `sqau.a(…, true)` tỉ lệ 1 → (0, 162) ở 1068; chạm món mở Chi tiết món chỉ xem ([player-menu-ui](../app/player-menu-ui.md#bố-cục-dọc)). Chưa có ảnh máy |
| Sứ quân `com.g.p.sqi` | xong (giả lập `sqba.a(FF)` 0x2925b68 → `sqat.a(W,S,A)` 0x28f6634, không đọc cờ dọc): khung cố định 520×462, thu 500/520 theo khung Dialog dọc dùng chung. Chưa có ảnh máy |
| Sổ danh hiệu `com.g.r.sqa` | xong (nhánh Java dọc): nội dung `sqat.a(480,U)` = min(480, W−40) = 460, khung 500×700 ở (0,181); tab cuộn ngang 460×32 ở y 46; danh sách (20,86,460,300), dòng rộng 400 (lùi 16/16 + 6, 0x34df088); hình (20,398,460,72); chi tiết cuộn (20,474,460,142); nút Đeo 120×40 y 624. Chưa có ảnh máy |
| Cẩm nang `sqbw` | xong (nhánh Java dọc): danh sách (12,84,W−24,240), thân (12,332,W−24,H−348) padTop 8; tab cuộn từ x 0; nút đóng (W−40,4) 36 (`sqbw.b()` 0x29d17fc). Lưới icon thân bài 4 cột chia đều thân (ngang 162, dọc 104,5): khớp gọn của bản làm lại. Còn mở: hàng tab không tự cuộn tới tab đang chọn (tab 5 bị cắt mép phải). Chưa có ảnh máy |
| Đặc quyền `sqfn` | xong (nhánh Java dọc, `sqs(500,992)` hẹp theo `com.g.t.sqfn.a(I)` 0x3904240): khung thông tin 476×170, danh sách 476×(h−238) = 754 ở y 262; nút đóng (W−40,4) (`sqfn.j()` 0x2b81af8). Chưa có ảnh máy |
| Nạp Lượng `g.sqag` | xong (giả lập `sqf.d(FF)` 0x2f0e1a0, `sqf.c` 0x2f2062c, bytecode `sqai`): khung (6,42,W−12,H−48) co về nội dung + 64 rồi đặt giữa → (6,150,488,804) với 6 gói, từ 9 gói lấp đầy và cuộn; bảng tên x 80 rộng min(340,W−132); đóng 44 ở (phải−40, đỉnh−18); thẻ min(150,(w−32)/3), khe 6…24, cao 272…316, ô (10/157,33/304,67; 88/410); "Số dư:" (0,4) rộng 108, số x 118, ghi chú giữa y 58 (0x300af90); số lượng giữa 0,34h+77,4 (0x302dcd8), giá đáy 16, cao 44. Chưa có ảnh máy |
| Bảo Điển `sqr` | xong: giữ bố cục ngang, chỉ dời nút đóng về (W−40,4) (`sqr.h()` 0x2875c2c) |
| Kết quả Bạch Hổ `e.sqjv` | xong: nội dung `sqat.a(sqo.f()/2 = 534,U)` = 460, danh sách 380 (0x2de0128, ngang 220 ở 0x2de04f4), khung 528×629 thu 500/528. Cột trong dòng dời theo độ lệch, chưa đọc `com.g.a.sqp`. Chưa có ảnh máy |
| BXH `sqfr` | xong (`sqfr.c()` 0x2b8ffcc đọc `sqo.g`): rộng `sqo.h` − 40 (+5), thân 624 (ngang 310), đặt `sqat.a(W,S,c,true)` tỉ lệ 1. Chưa có ảnh máy |
| Khiêu chiến `com.g.m.sqj` / `sqf`, Trận đang diễn ra `com.g.m.sqa` | xong 05/12: hai hộp Khiêu chiến rộng cố định 420 / 440 nên giữ bố cục; nút Gửi/Huỷ, Đồng ý/Từ chối neo giữa như khung (trước đó neo trên trái nên lệch ra ngoài hộp ở màn dọc). Trận đang diễn ra: rộng `sqau.a(IZIFF)I` 0x2a1dc54 (giả lập) = min(480, `sqo.h` − 20 − 20) = 460 khi `sqo.g`, cao danh sách 520 (`HudArenaMatchesSpec.WidthFor`). Chưa có ảnh máy |
| Khu vực `sqks`, Lật hình `sqcp`, Cộng đồng `sqai` | không đổi code: khung cố định 440×339 / 495×337 / 458×200 đặt bằng `sqat.a(W,S,A)` → (30,362) / (2,363) / (21,431); ô cũ của bản làm lại lệch ≤ 2 |
| Hộp "Chưa làm" (riêng bản làm lại) | đặt theo khung Dialog dọc dùng chung → (75,461) |
| Trận đánh `v.sqad` | xong (native, giả lập `captures/portrait-2026-12-03/emu/battle/`, cờ `sqo.g`; hằng số kèm địa chỉ trong `BattleViewSpec.Portrait`): bàn ô 52 (`o.sqb.e` 0x1c9f5c8), tối đa 59 → Bảng ghép tối đa 110 % (120 % bị giữ ở 110 %); góc bàn ((W−8u)/2, H−8u−110) (`sqmx.v` 0x13e6500); ô cờ đặc màu 384f55/2b3e43 (`sqmx.z`); khung bên `hud_panel` 207×52 ở (6 \| W−213, đỉnh bàn − 96), hàng máu dời 12, tên chelthmbrown14 (`sqll.c(Z)` 0x11cd274, `o.sqa.a1/a6`); 4 thanh dọc nội lực/nộ 10×(8u+6) hai bên bàn (`sqll.a([IIII)` 0x11d348c) khi bàn còn chỗ: cờ `N = !(8u/8 ≤ (W − 84)/8)` của `sqll.c(Z)` sai (Bảng ghép 100 %, u 52 ở W 500); Bảng ghép 110 % (u 57) thì `N` đúng, `sqll.a28` gọi y như màn ngang (giả lập `a28p.py` với N = 0 / 1, cả trận tính giờ): không thanh dọc, khung `bhud_panel_tall` 207×60 ba hàng máu / nội lực / nộ (hay thời gian), hàng máu không dời; khớp video người chơi cấp 150 ngày 05/12 (`BattlePortrait.BarsBesideBoard`, `PortraitBattleBarsTests`); người đánh (X+W/5+30 \| X+W−490, đỉnh bàn − 134); đồng hồ (W/2, đỉnh bàn − 110) (`sqmx.z36`); nền `bkplay_v` + tấm `mb_panel_*` từ đỉnh bàn − 110 (`sqlm.a4` 0x120d6a4); 4 nút đáy round((W−382)/2)+110·vị trí, Chat ở vị trí 2 (`sqdk.a(IF)` 0x3819678); bánh răng (W−52, 0), **bản làm lại (người dùng chọn 16/12):** màn có tai thỏ thì lên cạnh tai thỏ, cách đỉnh màn 30 (`BattlePortrait.SettingsTop`), trừ máy Android có lỗ camera ở góc phải; hộp Cài đặt trận lên theo nút, lúc hộp mở thì thanh tự động tạm ẩn; khớp `P-battle4.png` |
| Hộp hỏi `UiKit.Ask` (Đầu hàng, đổi hướng…) | xong: khi dọc đo theo stage thật (12, 484, 476×100 như Frida `P-surrender.tw.log`); nút 148/134 theo 1.1.2 (1.2.0 Frida 100/100, chưa đổi) |
| Hộp kết quả `sqdn`, VS `sqdm`, dấu thắng/thua | xong (không có nhánh dọc): hộp dựng trong hàm dựng Java theo `sqfr.e/f` (cỡ stage); vết JNI mọi hàm native của `sqdn`, `sqdm` không đọc `sqo.g`; banner `sqmx.i` đặt (W/2, H/2 − 15). Ở 500×1068: kết quả (129, 399), VS (100, 452). Chưa có ảnh máy. Bản làm lại chưa có chữ chạy `o.sqi` và nút xếp hạng trong trận. Dòng FPS trong trận có từ 05/12: màn dọc ở góc trên trái (10, 53) vì `sqdo.a()` đưa lên khi HUD bản đồ ẩn, cả lúc hộp đối đầu; từ 16/12 người dùng cho lên sát đỉnh (xem [battle-screen](../app/battle-screen.md#dòng-fps)); dải 18+ trong trận không làm (người dùng chọn, 05/12) |
| Chat trong trận `sqbq` | xong (giả lập `sqbq.a(FF)` 0x29c133c, `sqbq.c()` 0x29c21e4, `sqag.a(ZI)` 0x36a2158): rộng 21 + `sqau.a(W)` + 15 = 476, x 12, đáy cách đáy màn max(30, 60 + R) = 72 (H 1068), 60 (H 889); che đỉnh icon nút đáy khoảng 16 như game gốc |
| Hộp Kỹ năng `sqv`, Túi đồ `sqm` trong trận | xong: `show`/`a(FF)` gọi `sqat.a(W,S,A)` 0x28f6634, tỉ lệ 1, khung giữa trên hàng 6 đáy như `HudPortraitDialogSpec` |
| Hộp NPC `sqey` | xong (giả lập `sqey.layout` 0x2b2b678, `sqg.b()` 0x304b780): hộp (8, đáy 72 + 114, W − 16), lời ngắt ở W − 56, hàng nút đáy 72, 4 nút bắt đầu ở 16. Chưa có ảnh máy |
| Cửa hàng NPC `sqhr` | xong (giả lập `sqhr.a()` 0x2c9d494, `draw` 0x2cb6868, `sqdn.a4` 0x381c0c4): khung 400×660 ở (50, 201); lưới 360×250, ô thông tin 360×250 padTop 8 ở dưới, hàng trống 88; ô tiền 113 cách 10, đỉnh = đáy khung − 100; lưới 6 cột. Còn mở: `sqo.h` khi dọc chưa đọc trực tiếp (rộng không đổi khi `sqo.h` ≥ 400). Chưa có ảnh máy |
| Chat riêng (Chat với X) | xong khi dọc: game gốc dùng `sqbq` (`sqbe.a(sqfd)` 0x29474b0); bản ngang còn hộp cũ 520×170 (chưa đổi để giữ ảnh ngang, cần người dùng đồng ý) |
| Thanh tự động `sqj` | xong (giả lập `sqj.act` 0x27bf4f8): (round((W − w)/2), đáy 320 + R, w, 30); game gốc trong trận cũng ở đó, nằm trên bàn ngọc. **Bản làm lại khác gốc (người dùng chọn 16/12):** trong trận thanh ở đỉnh màn, dưới dòng FPS (`HudAutoBarSpec.PortraitBattleDrop`) |
| Cửa sổ Tự động (riêng bản làm lại) | xong: khung Dialog dọc dùng chung, 500×869, vùng cuộn thêm 403 cho vừa cả cột 751, không cần cuộn |
| Lớp phủ hướng dẫn tân thủ | xong: nền tối, lỗ sáng, hộp chữ theo cao stage thật; đích bảng nhiệm vụ rộng 240, cụm menu đỉnh 10, vùng điều khiển 150 đáy (Frida `P-map.tw.log`) |
| Toast | xong: rộng tối đa max(220, min(600, W − 64)) theo rộng stage thật (436), một dòng chưa chạm tối đa thì không ngắt |
| Bản đồ khi dọc | còn mở: mock M1 dọc có mảng đen sau cảnh (giữa màn), chưa xem nguyên nhân |
| Màn tải, Đăng nhập | xong (giả lập `sqht.u()` 0xe4a35c, `sqht.x()` 0xe52bd4, `sqdo.a()` 0x3824c14): nền `bg_login_portrait` (`sqk.f()` 0x243c9f4 khi `sqo.g`; màn tải gốc `sqk.c()` → `splash_portrait`; bản làm lại từ 24/12 dùng chung `bg_login_portrait` cho màn tải, vẽ lại theo Thập Nhị Sứ Quân: ba nhân vật game trước trại và mười hai lá cờ, design/ui-art/login) phủ kín giữ tỉ lệ, đặt giữa (`sql.a(Texture,W,H)` 0x2584f00); dải 18+ (0, 0); Phiên bản (W−10, 10) căn phải; Thoát game đỉnh 10 + 17,67 + 8; Xóa dữ liệu (W−10, đáy 10); FPS (10, 53); ô logo cao max(40, min(164, H/2−160)), rộng round(h·1,6065574), tâm cao hơn giữa màn 150 + h/2 (bản làm lại đặt logo chữ hai dòng `ui/x1/logo.png` vào ô này, giữ tỉ lệ); khung 384×300 giữa màn như bản ngang; khớp `P-login.png`. Xóa dữ liệu: `sqhu.v()` 0xe943e0 của 1.2.0 giống hệt `sqht.u()` 1.1.2 (chỉ khác địa chỉ chuỗi), nên bản làm lại theo ảnh máy: lề (31,67; 12,5), mực 386,1–466,7 so với máy 385,2–467,6. Còn mở: vì sao máy đo rộng chữ ≈ 105,8 (chữ 84,67) |
| Đăng ký `sqfx` | xong (giả lập `sqfx.a(F)` 0x2bea2dc, `a(true)` 0x2bd777c): bố cục hẹp khi `sqo.f()·0,5 + 80 > rộng stage` (chỉ khi dọc); mỗi ô một hàng 400×40 (padTop 10 rồi 6), ngày sinh 3 × 129,33 cách 4, dòng đồng ý hai hàng 25, ô nút 42 padTop 10. Chưa có ảnh máy |
| Tạo nhân vật `sqbp`/`sqda` | xong (giả lập `sqbp.layout` 0x3741d04, jadx `new sqda`): khung giữa ngang, đáy cách đáy màn 76; "Vào game" (W/2−12−rộng, 20), "Thoát" (W/2+12, 20), đổi bên so với ngang; bệ đá (⌊(W−147)/2⌋, round(H − prefH − 76) − 89) = (176, 573); nhân vật theo bệ như bản ngang. Game gốc lần đầu vào màn (`sqda.B` còn null) dùng công thức ngang → bệ lệch (84, 591); người dùng chọn (04/12) luôn đặt giữa theo nhánh dọc. Chưa có ảnh máy |
| Sảnh `LobbyScreen` | không có trong game gốc (chỉ mock mở), giữ nguyên |

## Phúc lợi

Game gốc (giả lập 04/12 trên 1.1.2, chi tiết ở hai dòng Phúc lợi của bảng Tiến độ): khung `com.g.g.sqf` (6, 42, W − 12, H − 48)
(`sqf.d(FF)` 0x2f0e1a0); tấm tên `sqd.a9` 0x2edc2f4 ảnh (6 + (W − 12 − t)/2, 4) t × 80 với t = min(340, W − 132), chữ giữa (W/2, 38);
nút đóng (W − 46, 24) 44 × 44; lưới tab 3 cột bước (W − 36)/3, ô `sqh.dN` 112 × 68 ở hàng 86 + 74·hàng, tab chọn `sqh.dO` (x − 6, y − 4)
124 × 76, icon 36 ở (x + 42, y + 5) (chọn y + 2), chữ giữa (x + 56, y + 51), chấm đỏ 18 ở (mép phải − 20, đỉnh + 2) (`sqf.c(Batch)`
0x2f2062c); ScrollPane (22, 86 + 74·hàng + 6) rộng W − 44, cách đáy 26. 1.1.2 có 6 tab (Online, Tri ân, Mua chung, Điểm danh,
Giftcode, Nạp đầu), 1.2.0 có 7. Trang từng tab: `HudCheckinSpec.Portrait`, `HudWelfarePageSpec`.

Bản làm lại khác game gốc ở hai điểm, do người dùng chọn 05/12 (không lấy từ binary):

- **Bỏ tab Tri ân và Mua chung** (game không có nạp). Còn Online, Điểm danh, Giftcode, Nạp đầu (`WelfareTab`); Nạp đầu ẩn khi
  `TopUp.Enabled` tắt. Lưới tab và ScrollPane tính theo **số tab đang hiện**: 3 tab một hàng, trang ở y 166 (500 × 1068: 456 × 876);
  4 tab hai hàng, trang ở y 240. Chấm đỏ ở tab Điểm danh (ô 1: (292, 88)).
- **Khung xanh `ui/x1`** thay bộ `gift_*` (Phúc lợi, Nạp đầu, Nạp Lượng), như cửa sổ Thợ rèn: khung `panel_dialog_white` ở ô khung
  của `sqf` (Nạp Lượng vẫn co theo nội dung), tấm `title_plate` 240 × 40 ở đỉnh khung − 5, nút đóng 36 ở góc trên phải của khung, tab
  `tab` / `tab_active` ở đúng ô tab của `sqf.c`, máng `panel_list`. Không vẽ tấm tên 340 × 80 và nút đóng 44 của `sqf`. Xem thêm
  [hud-windows.md#phúc-lợi-bản-làm-lại](../app/hud-windows.md#phúc-lợi-bản-làm-lại).
- **Khung trong trang vẽ lại từ `ui/x1`** (Codex, `design/ui-art/gift/`) thay ảnh AI `gift_*` / `iap_*` cũ, cùng tên file, mỗi vai
  một dòng ở `HudWelfareSpec.Frames`: thẻ mốc và thẻ "Ngày N" `gift_card` / `_on` / `_done` + tấm `gift_card_label*` theo trạng thái
  (đã nhận thêm `cal_check`), cột Nạp đầu `gift_column_red` + tấm giá `gift_price_tab` 190 × 44, gói Nạp Lượng `iap_card*` có dải đầu
  cho "Gói N" (HOT: thẻ vàng + `iap_ribbon`, "+N" `iap_bonus`), nhãn đầu mục `gift_label_gold` / `gift_label_blue` ("Quà online:"),
  dòng mã `gift_row` / `_dim`, ô nhập `gift_input`, ô lịch `gift_cal_cell` / `_missed` / `_today`, thanh `gift_bar_track` /
  `gift_bar_fill`. Ô và chỗ giữ nguyên số đo dọc ở trên; bảng đầy đủ ở [hud-windows.md#phúc-lợi-bản-làm-lại](../app/hud-windows.md#phúc-lợi-bản-làm-lại).
