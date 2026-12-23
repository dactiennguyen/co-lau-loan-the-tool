# Lọc ảnh (filter) của từng texture

Rà 03/12 trên bản 1.1.2, chỉ đọc tĩnh: `trace.sh`/`jtrace.py` (JNI), r2, jadx, giả lập `emux`. Không dùng điện thoại, không Frida.
Bậc tài nguyên `sqk.b()` = `sqk.i` = 2 trên máy thử. Điều kiện "bậc 2" ở dưới là `sqk.b(int)`: `i ≤ 4` và `(1 << i) & 0x16`
(0x6f50fc), tức bậc 1, 2, 4; `com.mh.sqk.b(com.mh.sqk.b())` đúng ở bậc 2. libGDX: `GLTexture`
mặc định Nearest, màu của `FrameBuffer` mặc định Linear, `new BitmapFont()` nạp `lsans-15` bằng `new Texture(file, false)` nên Nearest.

Remake đổi: Nearest → `FilterMode.Point`; Linear → `FilterMode.Bilinear` (không mipmap); `MipMapLinearNearest` / `Linear` → Bilinear có mipmap.
Nén ASTC/BC7 giữ nguyên.

## Bộ nạp ảnh của máy

| Bộ nạp | Lọc ở bậc 2 | Địa chỉ | Nạp những gì |
|---|---|---|---|
| `com.mh.sqp.a9` (getTexture của mọi `sqp`) | `setFilter(c ? Linear : Nearest)` | 0x25c7940 (static 0x25c8474 / 0x25c8708, gọi 0x25c8954) | mọi ảnh `sqp`; 11 hàm tạo `sqp` không hàm nào đặt `c` |
| ghi `sqp.c = true` | Linear | `sqdw.d` 0xb2163c (SetBooleanField 0xb2340c); `sqdw.b` 0xb1af24 (0xb1ec30); `com.mh.sqjk.a1` 0xffa1ac (0xffb548 → 0xffb630); `com.mh.ac.sqd.a2` 0x2185954 (0x2186a88, giá trị 1 ở 0x2186998) | tấm fx (`sqdw`), đồ trang trí map (`sqjk`: `mapdeco_25…28` trỏ "image" tới `maps/10052`, `10053`, `10054`, `10056`), mặt nạ đổi màu `offline/m*` (`ac.sqd`) |
| `sqdw.a1` | dùng `d()` (đặt `c`) khi `sqk.b(sqk.b())` → Linear | 0xb183b4 | quái, NPC, cánh 130000/130100, hào quang 9101–9103, cầu 9000–9002, `vfx/battle`, `vfx/skills` |
| `sqp.b(tên)` (Java, `c` để false) | Nearest | 0x25bbf3c | `sqgp`: `skill_stat_updown`, `fire_rage(_ext)`, `casting_ball`, `barrier`, `chess_piece_i`, `chess_crystal`, `star_blue`, `blood_throw`, `zoom_focus`; `sqmx`: `text_win/lose`; `sqij` `magic_gate`; `sqbi` `font_black`; `sqey` `font_caps`; `sqhe` `info/equip_slot_placeholders_legacy`; `sqbj` `blacksmith`, `blacksmith_effect` (`sqbj.f9` 0x7f99e0, gọi 0x7fa520); `sqih` `font/font_version`; `com.mh.sql` `aura_1…3` (0x6fca60); `sqke` `mini_explosion*` (0x1044840) |
| `sqp.a(tên)` | Nearest | `sqir.J6` 0xee3c40 gọi 0xeed248 | `sqhn` `slotlock`; `sqir` `gate.png` |
| `com.mh.sqbr` (ghép nhân vật) | Nearest | `a5` 0x82b9e4 → `sqgo.b([B)`; `a7` 0x82ccb0, `a24` 0x85451c, `i27` 0x866dfc → `sqp.a(II)` / `sqp.a([IIIZ)` | tấm thân, mặt, tóc, mũ, áo, vũ khí; bóng `99099` (`sqbo.a(99099)`, `sqbr.a8` 0x838e44) |
| `sqgo.c` / `sqgo.d` | Nearest (Pixmap → `new Texture(Pixmap)`, không `setFilter`) | 0xcf81e8 / 0xcf90e4, Texture 0xcfa690; `sqgo.b([B)` trả `sqp` | `sqcw` `offline/_corner`; `sqkp` `corner_1/3/bg`; `sqy` `skill_icons_legacy`, `casting_ball`, `info/icon_exp/heart/gold`, `info/btn_increase`, `monster`, `zap`, `ice`, `text_win`, `text_lose`; `sqy.c3` `avatardownloadscreen` (gọi `sqgo.c` 0x260cc70); `sqds` clinit `chess_focus_1`, `crystal_blue`, `offline/notifygtmicon`, `offline/tab`, `corner_2`; `sqft` `corner_4/5`, `questnotifyicon`, `focustab`, `notificationnewsicon`; `sqcs.d22` `push` (gọi `sqgo.c` 0x9e25dc, tên `c` và chữ ký đọc từ bể chuỗi); `sqlm` `play/match_ground` |
| tileset map `sqir.J` → `sqss`; nền `sqir.h(II)` → `sqgo.b` | Nearest | 0xee9000 / 0xee9eec; 0xee42f4 / 0xee74c0 | `maps/` trừ bốn tấm trang trí `sqjk` (trên) |
| `d.sqk.b` = `sqp.b(tên).a()` | Nearest | 0x2440abc | `broken_heart` |
| TierImage `com.mh.q.sqj.a4` | Linear khi `m` hoặc `sqc.d` | 0x1e0d294; `m` = `sqk.b(sqk.b())` đọc ở `sqj.e2` 0x1e060dc (`sqk.b()` 0x1e07484, `sqk.b(I)Z` 0x1e0768c, tham số z của hàm dựng 0x1e0a73c) | mọi ảnh `sqh` → Linear ở bậc 2 (15 ảnh có `d = false`, liệt kê từ clinit `sqh` 0x1d65150: `stone`, `increase`, `decrease`, `itemchest`, `arena`, `room`, `lock`, `lock2`, `marrow`, `hand`, `fsw`, `hdragon`, `hphoenix`, `99099`, `elementsicon`; vẫn Linear vì `m`) |
| `com.mh.q.sqf` (Java) | Linear ở bậc 2 | `q.sqg.f` 0x1d5b340 → `sqgo.a([B)` → `sqf.a` | icon đồ `offline/i<n>` |
| `com.mh.d.sqk.a` (x1/, TextureData) / `d.sqk.h` | Linear, không điều kiện | 0x243dc9c (setFilter 0x243e728) / 0x243e8dc (0x2440788) | `ui/x1`, `skills/x1`, `g.sqe` |
| `af.sqa.d` / `af.sqg.a` | Linear | 0x2324ffc (0x2325a8c) / 0x234ed54 (0x2350c64) | ảnh hiệu ứng vũ khí, sao |
| `z.sqn.a` (thú) | `sqk.b(I)Z` chọn → Linear ở bậc 2 | 0x20b35e4 (`sqk.b` 0x20b4064, setFilter 0x20b4834) | thú |
| `com.mh.ac.sqh.a` (bảng màu đổi màu) | Nearest, ClampToEdge | 0x219ea78 (setFilter 0x219f5cc) | dải màu tóc/da |
| `com.g.h.sqby` (bản đồ thế giới) | Linear (`a(Pixmap, Linear)`, Pixmap BiLinear) | 0x31a5e78 | ảnh mờ bản đồ thế giới |
| `g.j.sqa` / `g.j.sqe` | Linear | 0x31f2ba4 / 0x31efe94 | |
| FrameBuffer `sqcr.a` / `sqej.a` | Nearest | 0x9b2e30 / 0xba9988 | |
| FrameBuffer chân dung `o.sqr.a` | Linear | 0x1ced3b0 | chân dung HUD ([khung nhân vật](hud-windows.md#khung-nhân-vật-góc-trên-trái-commhosqv-commhosqr)) |
| FrameBuffer `sqjq.a` | Linear | 0x1023534 | |
| phông msdf `com.b.sqb` | `Texture(file, RGBA8888, mipmap)` + `setFilter(MipMapLinearNearest, Linear)` | 0x2381770, 0x2381b94 (tham chiếu 0x2381bb0); Java `com/maltaisn/msdfgdx/MsdfFont.java` cùng | `fonts/msdf` |
| vùng phông `com.a.sqa` / `sqc` | Linear | 0x6b8354 / 0x6c3c28 | |
| `twelvelord.sql` `new BitmapFont()` | Nearest | | `lsans-15` (dòng FPS) |

`text_win` có hai đường (`sqp.b` ở `sqmx`, `sqgo.c` ở `sqy`): cả hai Nearest, đã chốt.

## Luật nhập ảnh của remake

`games/Assets/Games/Editor/TextureFilterSpec.cs`, áp trong `LicensedTextureImporter` (`ProjectTools.cs`):

| Ảnh remake (`Assets/GameAssets/…`) | Lọc | Bộ nạp máy |
|---|---|---|
| `characters/` trừ các dòng dưới | Point | `sqbr` → `sqp` (`c = false`) |
| `characters/m*` (mặt nạ đổi màu) | Bilinear | `ac.sqd.a2` đặt `c = true` |
| `characters/140700`, `140800`, `140900` (cải trang của bản làm lại) | Bilinear | khác gốc, chủ game 16/12 "khử răng cưa viền": màn cao 1080 phóng tấm 1,08 lần, lọc điểm cứ khoảng 13 điểm lại nhân đôi một hàng |
| `characters/99099` | Bilinear | TierImage `sqh`, `m` đúng ở bậc 2; ghép nhân vật cũng nạp nó (`sqbr.a8`, Nearest), remake chỉ dùng làm bóng trong trận nên giữ Bilinear |
| `weapons/` | Point | `sqbr` → `sqp` |
| `maps/` trừ bốn tấm dưới | Point | `sqss`, `sqgo.b` |
| `maps/10052`, `10053`, `10054`, `10056` (tấm trang trí map) | Bilinear | `sqjk.a1` đặt `c = true` |
| `unclassified/corner/`, `unclassified/info/`, `unclassified/play/`, `ui/info/` | Point | `sqgo.c` (`sqkp`, `sqft`, `sqds`, `sqy`, `sqlm`), `sqp.b` (`sqhe`) |
| `fonts/libgdx/` | Point | `new BitmapFont()` |
| 50 ảnh lẻ trong `TextureFilterSpec.PointFiles` (`unclassified/…`, `skills/skill_icons_legacy`, `skills/skill_stat_updown`, `fonts/font_version`) | Point | `sqp.b`, `sqp.a`, `sqgo.c`, `d.sqk.b` (bảng trên); `unclassified/200000` (ngôi sao x2) qua `sqgo.b([B)` → `sqp` (`sqir.a(sqho[])` 0xf921f0, [hud-windows](hud-windows.md#ngôi-sao-x2-exp)) |
| `fonts/msdf/` | Bilinear + mipmap | `com.b.sqb` |
| mọi ảnh khác (`ui/`, `ui/x1`, `skills/x1`, `mobs/`, `npcs/`, `items/`, `vfx/`, `pets-wings/`, …) | Bilinear | `sqdw` (c), TierImage, `sqf`, `d.sqk.a/h`, `af`, `z.sqn` |

Cỡ vẽ: nhân vật, vũ khí, map vẽ ở tỉ lệ không nguyên (sheet ½ × tỉ lệ stage); máy cũng vẽ Nearest ở tỉ lệ đó, nên Point ở tỉ lệ
không nguyên là đúng bản máy.

**File đổi lọc 03/12** (sửa `filterMode` trong `.meta` để Library cũ nhập lại đúng các file này): 310 ảnh Bilinear → Point:
`characters/` 196, `unclassified/` 46, `maps/` 40, `weapons/` 12, `unclassified/corner/` 6, `unclassified/info/` 4, `skills/` 2,
`ui/info/` 1, `unclassified/play/` 1, `fonts/font_version` 1, `fonts/libgdx/lsans-15` 1. 9 ảnh `fonts/msdf/*` thêm mipmap.

## Nén GPU

`LicensedTextureImporter` nén mọi ảnh `GameAssets` (trừ `fonts/`): Android, iOS ASTC 4×4, máy tính BC7. Riêng 30 tấm trong
`TextureFilterSpec.UncompressedFiles` để RGBA32 mọi nền tảng: 6 vũ khí cấp 151 (88900, 89400–89800) và nón, áo nam nữ của 6 bộ 151
(94400, 94700–95100, 98400, 98700–99200, 74400, 74700–75200, 78400, 78700–79100); thêm 13/12 ba tấm cải trang của bản làm lại
(140700, 140800, 140900: 2048 × 405 / 393 / 588, 11,4 MB RGBA32 trong RAM; chưa có món nên chưa vào `CharacterSheets.asset`,
`NOT_YET` của `src/cli/export-character-sheets.ts`, nên chưa nạp). Lý do: ASTC 4×4 giữ khoảng hai màu mỗi ô 4×4,
còn hình đồ 151 vẽ mới có nhiều chi tiết nhỏ trong mỗi ô nên lên điện thoại bị nhoè (người chơi so với Cánh Quỷ 130100 vẫn nét). Đo
độ lệch màu mỗi ô 4×4 đặc khi xấp xỉ bằng một đường màu (gần cách ASTC một phân vùng): nón 94300 gốc 7,5, nón 94400 14,0; áo 74300
7,5, áo 74400 20,5; kiếm 89100 8,0, kiếm 89800 24,8, Yển Nguyệt 88900 20,6; Cánh Quỷ 130100 4,9. Nén ASTC 4×4 thật
(`EditorUtility.CompressTexture`, chất lượng Best) rồi đọc lại thì mất ít hơn ước tính: lệch màu trung bình / PSNR nón 94300 2,46 /
35,3 dB, nón 94400 2,77 / 34,9; áo 74300 2,70 / 35,4, áo 74400 3,53 / 33,1; kiếm 89100 2,37 / 36,2, kiếm 89800 5,55 / 28,9 (1,3 %
điểm ảnh lệch quá 24). Nghĩa là nén chỉ làm kiếm Băng Long kém rõ; nón, áo 151 mất gần bằng đồ gốc, còn cảm giác "nét xấu" trong game
chủ yếu do hình vẽ nhiều chi tiết nhỏ ở cỡ sprite. Chủ game vẫn chọn để cả 30 tấm không nén. Đổi lại:
- RAM: `CharacterSheets.asset` giữ thẳng mọi tấm nên nạp gói là nạp cả 269 tấm `characters/`; 30 tấm này 45,6 MB RGBA32 thay
  11,4 MB ASTC, cả bộ từ 54,6 lên khoảng 88,8 MB, luôn nằm trong RAM.
- Gói tải (LZMA): 30 tấm khoảng 9,6 MB; kho trên máy (LZ4) khoảng 12 MB cho 30 tấm. Người chơi đã có dữ liệu sẽ tải lại gói
  CharacterSheets (như mọi lần đổi tấm). Không đổi kiểu dữ liệu nên không tăng đời (`ContentSpec.Generation`).
- Giải mã, LZ4, `EncryptedBundleProvider` làm trên cả gói, không phụ thuộc định dạng ảnh; không chỗ nào trong code đọc điểm ảnh
  tấm nhân vật (`GetPixel` chỉ ở MapView), không gộp tấm lúc chạy.
Chưa thử trên máy thật. Tấm vẽ mới sau này có độ lệch cao như vậy
thì thêm vào danh sách (sửa cả `textureFormat` 3 nền tảng trong `.meta` thành 4 để Library cũ nhập lại).

## Ảnh dựng lúc chạy

| Texture | Máy | Remake |
|---|---|---|
| Dải màu đổi màu tóc/da | `ac.sqh` Nearest, ClampToEdge | `CharacterRig.Ramp()`: `CharacterRigSpec.RampFilter` = Point, Clamp |
| Ảnh mờ bản đồ thế giới | `sqby` Linear | `WorldMapWindow` RenderTexture Bilinear (đã khớp) |
| Chân dung HUD | `o.sqr.a3`: lớp Nearest vẽ vào FrameBuffer vuông `max(1, k)·56`, đọc lại (`Pixmap.createFromFrameBuffer` 0x1ce9588), texture `setFilter(Linear, Linear)` 0x1ced3b0, vẽ 56 đơn vị. `k = sqk.c()` = `sqk.e(sqk.i)` (0x6f7968: đọc `i`, gọi `e` 0x6f7bdc); `e(i)` = `sqk.b(i) ? i : 1` (0x6f7ce4: gọi `b(I)Z` 0x6f7e5c, sai thì trả 1 ở 0x6f7f74), nên k = 2, ô 112 điểm ảnh | `HudPortraitCapture`: lớp Point vẽ vào RenderTexture 112 × 112 Bilinear (`HudInfoSpec.Capture`), `RawImage` 56 đơn vị trong vòng tròn; chụp lại khi `Show` |

## Còn mở

- Chân dung HUD: máy trộn vào FrameBuffer bằng `(770, 771, 1, 771)` (kênh alpha riêng) rồi vẽ `(1, 771)`; remake trộn
  `SrcAlpha, OneMinusSrcAlpha` cả bốn kênh rồi vẽ thường, nên điểm ảnh nửa trong ở mép lớp có thể nhạt hơn một chút. Mép mềm vòng tròn
  vẫn là `Mask` (xem [khung nhân vật](hud-windows.md#còn-mở-khung-nhân-vật)).
- Ảnh không thấy nơi nạp: `arrow_focus`, `chess_focus_2`; `unclassified/` `200001` (cùng đường với `200000` nếu server gửi số đó), `30098`, `30099`, `app_icon_128`,
  `focusname`, `i-shop`, `iconbt`, `iconfocus2/3`, `khung-13`, `l`, `olaicons`, `shoppingcarticon`, `smileys`, `staricon`, `stat8`,
  `stat8_online`, `stat9`, `ttt`; `ui/roomicon`, `ui/createcs/bk`, `ui/android/*`. Remake không vẽ ảnh nào trong số này; để Bilinear.
- Kiểm bằng máy (khi được dùng điện thoại): Frida hook `sqp.a9`, `sqj.a4` liệt kê `getMinFilter()` theo tên file trong một trận và ở HUD.
