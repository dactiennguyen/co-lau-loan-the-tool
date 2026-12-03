# Lọc ảnh (filter) của từng texture

Rà 03/12 trên bản 1.1.2, chỉ đọc tĩnh: `trace.sh`/`jtrace.py` (JNI), r2, jadx, giả lập `emux`. Không dùng điện thoại, không Frida.
Bậc tài nguyên `sqk.b()` = 2 trên máy thử; `com.mh.sqk.b(com.mh.sqk.b())` đúng ở bậc 2 (bậc ∈ {1, 2, 4}). libGDX: `GLTexture`
mặc định Nearest, màu của `FrameBuffer` mặc định Linear, `new BitmapFont()` nạp `lsans-15` bằng `new Texture(file, false)` nên Nearest.

Remake đổi: Nearest → `FilterMode.Point`; Linear → `FilterMode.Bilinear` (không mipmap); `MipMapLinearNearest` / `Linear` → Bilinear có mipmap.
Nén ASTC/BC7 giữ nguyên.

## Bộ nạp ảnh của máy

| Bộ nạp | Lọc ở bậc 2 | Địa chỉ | Nạp những gì |
|---|---|---|---|
| `com.mh.sqp.a9` (getTexture của mọi `sqp`) | `setFilter(c ? Linear : Nearest)` | 0x25c7940 (static 0x25c8474 / 0x25c8708, gọi 0x25c8954) | mọi ảnh `sqp`; 11 hàm tạo `sqp` không hàm nào đặt `c` |
| ghi `sqp.c = true` | Linear | `sqdw.d` 0xb2163c (SetBooleanField 0xb2340c); `sqdw.b` 0xb1af24 (0xb1ec30); `com.mh.sqjk.a` 0xffa1ac (0xffb630); `com.mh.ac.sqd.a2` 0x2185954 (0x2186a88, giá trị 1 ở 0x2186998) | tấm fx (`sqdw`), đồ trang trí map (`sqjk`), mặt nạ đổi màu `offline/m*` (`ac.sqd`) |
| `sqdw.a1` | dùng `d()` (đặt `c`) khi `sqk.b(sqk.b())` → Linear | 0xb183b4 | quái, NPC, cánh 130000/130100, hào quang 9101–9103, cầu 9000–9002, `vfx/battle`, `vfx/skills` |
| `sqp.b(tên)` (Java, `c` để false) | Nearest | 0x25bbf3c | `sqgp`: `skill_stat_updown`, `fire_rage(_ext)`, `casting_ball`, `barrier`, `chess_piece_i`, `chess_crystal`, `star_blue`, `blood_throw`, `zoom_focus`; `sqmx`: `text_win/lose`; `sqij` `magic_gate`; `sqbi` `font_black`; `sqey` `font_caps`; `sqhe` `info/equip_slot_placeholders_legacy`; `sqbj` `blacksmith`; `sqih` `font/font_version` |
| `sqp.a(tên)` | Nearest | | `sqhn` `slotlock`; `sqir` `gate.png` |
| `com.mh.sqbr` (ghép nhân vật) | Nearest | `a5` 0x82b9e4 → `sqgo.b([B)`; `a7` 0x82ccb0, `a24` 0x85451c, `i27` 0x866dfc → `sqp.a(II)` / `sqp.a([IIIZ)` | tấm thân, mặt, tóc, mũ, áo, vũ khí |
| `sqgo.c` / `sqgo.d` | Nearest (Pixmap → `new Texture(Pixmap)`, không `setFilter`) | 0xcf81e8 / 0xcf90e4, Texture 0xcfa690; `sqgo.b([B)` trả `sqp` | `sqcw` `offline/_corner`; `sqkp` `corner_1/3/bg`; `sqy` `skill_icons_legacy`, `casting_ball`, `info/icon_exp/heart/gold`, `info/btn_increase`, `monster`, `zap`, `ice`, `text_win`, `text_lose`, `avatardownloadscreen`; `sqds` clinit `chess_focus_1`, `crystal_blue`, `offline/notifygtmicon`, `offline/tab`, `corner_2`; `sqft` `corner_4/5`, `questnotifyicon`, `focustab`, `notificationnewsicon`; `sqcs` `push`; `sqlm` `play/match_ground`; `sql` `aura_1…3`; `sqke` `mini_explosion*`; `sqbj` `blacksmith_effect` |
| tileset map `sqir.J` → `sqss`; nền `sqir.h(II)` → `sqgo.b` | Nearest | 0xee9000 / 0xee9eec; 0xee42f4 / 0xee74c0 | `maps/` |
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
| `characters/` trừ `characters/m*` và `characters/99099` | Point | `sqbr` → `sqp` (`c = false`) |
| `characters/m*` (mặt nạ đổi màu) | Bilinear | `ac.sqd.a2` đặt `c = true` |
| `characters/99099` | Bilinear | TierImage `sqh`, `m` đúng ở bậc 2 |
| `weapons/` | Point | `sqbr` → `sqp` |
| `maps/` | Point | `sqss`, `sqgo.b` |
| `unclassified/corner/`, `unclassified/info/`, `unclassified/play/`, `ui/info/` | Point | `sqgo.c` (`sqkp`, `sqft`, `sqds`, `sqy`, `sqlm`), `sqp.b` (`sqhe`) |
| `fonts/libgdx/` | Point | `new BitmapFont()` |
| 49 ảnh lẻ trong `TextureFilterSpec.PointFiles` (`unclassified/…`, `skills/skill_icons_legacy`, `skills/skill_stat_updown`, `fonts/font_version`) | Point | `sqp.b`, `sqp.a`, `sqgo.c`, `d.sqk.b` (bảng trên) |
| `fonts/msdf/` | Bilinear + mipmap | `com.b.sqb` |
| mọi ảnh khác (`ui/`, `ui/x1`, `skills/x1`, `mobs/`, `npcs/`, `items/`, `vfx/`, `pets-wings/`, …) | Bilinear | `sqdw` (c), TierImage, `sqf`, `d.sqk.a/h`, `af`, `z.sqn` |

Cỡ vẽ: nhân vật, vũ khí, map vẽ ở tỉ lệ không nguyên (sheet ½ × tỉ lệ stage); máy cũng vẽ Nearest ở tỉ lệ đó, nên Point ở tỉ lệ
không nguyên là đúng bản máy.

**File đổi lọc 03/12** (sửa `filterMode` trong `.meta` để Library cũ nhập lại đúng các file này): 314 ảnh Bilinear → Point:
`characters/` 196, `unclassified/` 46, `maps/` 44, `weapons/` 12, `unclassified/corner/` 6, `unclassified/info/` 4, `skills/` 2,
`ui/info/` 1, `unclassified/play/` 1, `fonts/font_version` 1, `fonts/libgdx/lsans-15` 1. 9 ảnh `fonts/msdf/*` thêm mipmap.

## Ảnh dựng lúc chạy

| Texture | Máy | Remake |
|---|---|---|
| Dải màu đổi màu tóc/da | `ac.sqh` Nearest, ClampToEdge | `CharacterRig.Ramp()`: `CharacterRigSpec.RampFilter` = Point, Clamp |
| Ảnh mờ bản đồ thế giới | `sqby` Linear | `WorldMapWindow` RenderTexture Bilinear (đã khớp) |
| Chân dung HUD | lớp Nearest vẽ vào FrameBuffer `o.sqr` cỡ `max(1, k)·56`, texture FrameBuffer Linear phóng lên 56 đơn vị | vẽ thẳng các lớp nhân vật (Point) vào ô 56: **khác** (Còn mở) |

## Còn mở

- **Chân dung HUD.** Máy: lớp Nearest → FrameBuffer → Linear, nên chân dung mịn; remake vẽ thẳng lớp Point nên răng cưa hơn (ảnh so
  `captures/evidence-filter/zoom-hud-portrait.png`). Cần dựng chụp vào RenderTexture (Bilinear) cỡ `max(1, k)·56`; `k = sqk.c()`
  chưa đọc. Ô chân dung thứ hai và các khung khác dùng `CharacterRig` cũng cần soát cùng cách.
- Ảnh không thấy nơi nạp: `arrow_focus`, `chess_focus_2`; `unclassified/` `200000`, `200001`, `30098`, `30099`, `app_icon_128`,
  `focusname`, `i-shop`, `iconbt`, `iconfocus2/3`, `khung-13`, `l`, `olaicons`, `shoppingcarticon`, `smileys`, `staricon`, `stat8`,
  `stat8_online`, `stat9`, `ttt`; `ui/roomicon`, `ui/createcs/bk`, `ui/android/*`. Remake không vẽ ảnh nào trong số này; để Bilinear.
- Kiểm bằng máy (khi được dùng điện thoại): Frida hook `sqp.a9`, `sqj.a4` liệt kê `getMinFilter()` theo tên file trong một trận và ở HUD.
