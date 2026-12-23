# Từ bản đồ vào trận và trở lại (game 1.1.2)

Chuỗi hình và tiếng từ lúc nhát chém trên bản đồ chạm quái tới bàn cờ, và từ lúc hết trận về lại bản đồ. Nguồn duy nhất là binary
1.1.2 (`captures/apk-1.1.2-vc9`): jadx, mã arm64 trong `libgdx-flashds.so`. Đọc lại toàn bộ ngày 30/11 (lần 2), không dựa vào bản
cũ của trang này: phần hộp đối đầu và lấp lánh chạy thẳng hàm native bằng bộ giả lập JNI unicorn
(`.claude/skills/mock-ui/scripts/jni/emu/`) với đối tượng giả, ghi mọi lời gọi vẽ kèm số; phần còn lại đọc bằng `scripts/jni/trace.sh`,
`native.py`, `strref.py` và `r2 pdg`. Không có máy, không Frida. Script giả lập: `scratchpad/audit-vs/emu/*.py` (không đưa lên git):
`draw2.py` (vẽ `sqdm.b`), `h3.py` (cập nhật `sqdm.h`), `eo.py` (`sqeo` từng tick), `kfe.py`, `kfb1.py`, `kfd.py`, `cig.py`, `sqja.py`.

Thời gian tính bằng tick 40 ms (`com.mh.sqes`, [battle-screen](battle-screen.md#máy-trạng-thái-sqnc)). Toạ độ là đơn vị stage kiểu
J2ME, y hướng xuống, gốc trên-trái. Stage theo [cỡ stage](hud-windows.md#cỡ-stage): cao 500 và rộng ⌊500 × rộng màn / cao màn⌋ khi màn
rộng hơn 960 : 500 (`sqfr.e`, `sqfr.f`; 1068 trên máy 2400 × 1080, 983 với cửa sổ Game 722 × 367 của Editor: `sqo.a6` chia nguyên
⌊500 × 722 / 367⌋ (0x25b9120–0x25b9124)), còn màn hẹp hơn thì rộng 960, cao ⌊960 × cao / rộng⌋ (1920 × 1080 → 960 × 540). `Bu.StageSize`
cũng chia nguyên. Mọi vị trí của hộp đối đầu tính từ `W` và `H` theo công thức dưới, không có toạ độ cố
định.

Nhãn: **[giả lập]** chạy hàm native bằng unicorn và đọc đối số lời gọi; **[bin-Java]** mã Java còn trong jadx; **[bin-native]** đọc mã
arm64 (địa chỉ kèm theo); **[gói]** theo `docs/app/events/`.

## Đối chiếu remake (30/11, lần 2)

| Phần | Remake trước | Binary | Sửa |
|---|---|---|---|
| Chém: bảng bước | `{0,0,1,1,2,2,3,3,3}` | như vậy, `sqci.b[0]` ([character-sprites](character-sprites.md#chém)) | giữ |
| Chém: cánh và hào quang | `CharacterRig.Play(2, Single(bước))` gọi lại mỗi lần đổi bước, mỗi lần gọi `RigDecor.Motion(2)` **đặt lại đồng hồ cánh** ở tick 2, 4, 6 | `sqlp.f(4)` gọi `sqew.b_(2)` + `g(0)` **một lần** lúc bắt đầu chém (0x124b1e0, 0xbebe34), cánh chạy liền động tác 2 | `CharacterRig.Hold(motion, bước)`: đổi bước không đụng cánh; `MapView.ShowAttackPose` dùng nó |
| Chém: hướng, khoá đi | giữ hướng của thân | trạng thái 4 không có nhánh di chuyển (`sqcf.a`, 0x5c7e30) | giữ |
| Chém: gốc vẽ | cùng chân với đứng | `sqlp` vẽ mọi hình ở cùng góc khung | giữ |
| Quái lúc trúng | chỉ dừng (`Speed = 0`), vẫn chạy động tác 0 | `sqir.e_` với con đang đánh `S` khi `O`: `kf.a_()` rồi `kf.b() != 1` thì `kf.b(1)` (0xf24418…0xf24864); `kf.b(1)` = `m = 1`, `sqfa.b_(1)`, `g(0)` [giả lập 0x1055fc4]: **chuyển sang động tác 1 từ khung 0, đứng tại chỗ, không quay mặt** | `MobView.Fighting`: động tác `MobSpec.Fight.Action` = 1, tick tính từ lúc trúng |
| Quái trong hộp | `Fx(target.Sprite)` (tấm trận), động tác 0, không lật, đáy cách đáy khung 3 | bản sao `kf.d()` (0x10615f8 [giả lập]): cùng tấm bản đồ (`sprite + 8`), cùng C, D, `c(0, h)` → động tác 0 khung 0; `e(2)` không lật / `e(3)` lật [giả lập 0x105b7b4] | tấm bản đồ, đặt giữa khung (dưới) |
| Nhân vật trong hộp | đáy giữa khung chân dung, luôn quay phải | bản sao `sqlp.e.g()` (hình **đứng**, 0x966434 [giả lập]: `new sqci`, A = B = 0, C × D = 84 × 81), `e(2)` lật (quay phải) khi `z3`, `e(0)` khi không | khung 84 × 81 đặt giữa khung chân dung (dưới) |
| Bố cục hai bên | người chơi luôn trên-trái | theo `q` (= `z3`): `q` thì người chơi tấm trên `j`, quái tấm dưới `l`; không thì đổi chỗ [giả lập] | theo `BattleTarget.Button` |
| Chữ | trắng, viền 1, căn trái cả hai bên, toạ độ đặt tay | **đen** (`setColor(BLACK)`, vẽ một lượt, `WHITE` sau đó chỉ là trả màu), không viền; tấm trên căn trái, tấm dưới căn phải; toạ độ dưới [giả lập 0xa73ab8] | đúng công thức |
| Dòng "Cấp" của quái | `kind.level` | `"Cấp: " + kh.d`; `kh.c` là **hệ** (vẽ ô `elementsicon`), không phải cấp như bản cũ ghi | giữ `level`, thêm ô hệ |
| Ô hệ | không có | `sqds.c(g, x, y, hệ)` → ô `hệ >> 1` của `elementsicon` (`sqh.H`, 4 ô 15 × 15) | thêm |
| Hoa văn rồng | đáy ở 95 | đáy ở `tấm.b + 91` (`khung.b + khung.d − 5`) [giả lập] | 91 |
| Lấp lánh | ô `min(2, (tick+1)/2)` mãi mãi, một hạt | 1 hạt ô 0 → 1 → 2, rồi **8 hạt toả ra** 5 đơn vị mỗi 2 tick, ô 2 → 1 → 0, **tắt sau 9 tick** [giả lập 0xbc805c, 0xbca16c] | `VsSpark` |
| Đổi sang màn trận | cùng tick hộp đóng | hộp đóng ở tick N (`sqiq.d(2)`), màn đổi ở tick N + 1 (`sqiq.e_` thấy `t`) | trễ 1 tick |
| Âm thanh | `atk_hit` rồi `atk_vs` cùng tick | như vậy (`sqir.a28` rồi `new sqeo()` trong `sqir.a27`) | giữ |
| HUD | ẩn cả HUD | `sqlf.p.setVisible(false)` (0xf565dc): nhóm chứa nhiệm vụ `sqeb`, cụm góc phải `sqfq`, chat `sqba`, `sqag`, `sqci` (`sqlf.create` 0x1123b38). Khung nhân vật, dòng 18+, thẻ mục tiêu vẽ trong `sqir.a(sql,II)` (0xed3e9c) theo `sqfe.a`/`sqfe.b`/`sqlp.G`, không xét trạng thái đánh; dòng FPS `sqdo` là con thẳng của stage | 01/12: `WorldHud.SetPlayVisible(false)` chỉ ẩn nhóm đó; khung nhân vật, 18+, thẻ mục tiêu, FPS còn hiện |
| Camera | đi theo nhân vật | không có lời gọi camera nào trong `sqir.a27/a28`, `sqdm`; `sqir.e_` vẫn theo nhân vật đứng yên | giữ |

## Dòng thời gian (quái thường, bấm nút chém)

| Lúc | Hình và tiếng | Nguồn |
|---|---|---|
| tick 0 | `touchDown` nút chém → `sqlp.f(4)`, nhân vật chém 9 tick, cánh bắt đầu động tác 2 | [events/06](events/06-map-mobs.md#tấn-công) |
| tick đầu hộp đánh chạm quái (0…8) | `sqir.e_` (0xf3373c) gọi `sqir.a(kf, z)` (`a28` 0xf5b6d0): **âm `atk_hit`**, rồi `sqir.a(kf, z, 0, false)` (`a27` 0xf54f0c) | [bin-native] |
| cùng tick | `O = true`, `X = 10`, lưu chỗ đứng, **HUD ẩn**, gửi `c2s/15` (cờ `z` = 1 khi bấm nút, đo gói ở 1.1.1), tạo hộp `new sqdm(sqlp.e.g(), kf.d(), false, z, 99030, …)`: hàm dựng tạo `sqeo` → **âm `atk_vs`** | 0xf579dc [bin-native], [bin-Java] |
| tick sau | quái đang đánh chuyển **động tác 1** từ khung 0 và đứng yên; các quái khác vẫn đi; nhân vật chém tiếp tới tick 9 rồi đứng | 0xf24864, [giả lập] |
| tick 1…10 | `sqir.e_` (0xf1e814…0xf1ecbc): `X ≥ 1` thì `X − 1`; `X == 0` (0xf1f334) thì `sqla.c().a(t, false)` (0xf22224): **hộp hiện ở tick 10 (400 ms)** | [bin-native] |
| 3 tick đầu của hộp | hai tấm trượt 8, 7, 5 (tổng 20) | [giả lập `h3.py`] |
| 9 tick đầu của hộp | lấp lánh: 1 hạt (3 tick), 8 hạt toả ra (6 tick), rồi tắt | [giả lập `eo.py`] |
| 20 tick sau khi trượt xong | hộp đứng yên, hai hình chạy hoạt ảnh (`h.a_()`, `i.a_()` mỗi tick) | [giả lập] |
| `s2c/22` (~2,5 s) | `sqiq.a18` → `t.i()` (`B = true`) | 0xeba680, `sqdm.i7` 0xa7a2fc |
| tick N đầu tiên có `A ≤ 0` và `B` | `L.d(id, 99030)` → `sqiq.d(2)`; `sqla.c().e(id)` **đóng hộp**; `J = true` (không vẽ nữa) | `sqdm.h3` 0xa5f680, `sqlf.d22` 0x113f2d4 |
| tick N + 1 | `sqiq.e_` thấy `t = 2` → `sqiq.e(2)`: `sqir.dispose()` (bỏ cảnh bản đồ), luồng nạp dựng `sqmb` | 0xeabd64, 0xeb0e38, 0xeb512c |

<a id="hộp-cập-nhật-từ-tick-sau"></a>

**Hộp cập nhật lần đầu ở tick sau tick hiện** (REA tĩnh 03/12, `captures/evidence-static-rea/sr-hud/s/af_j1.py`, `ag_d.py`; trace
`jni/af_j.short`, `jni/af/a18.short`, `jni/ag_d14.short`). Một tick của `sqaf.j_` (0x75b420): `e()`, rung màn (`sqnf`), rung máy
(`sqdb.b()`), rồi đọc hộp đang mở `c` (0x75c664) **trước** khi đọc màn `b` (0x75c860). Giả lập: có hộp thì `c.d(true)` rồi
`b.d(false)`; không có hộp thì chỉ `b.d(true)`; khi có hiệu ứng chuyển `j` thì chỉ `j.b()`, `j.a()` (không `d` nào). `sqag.d(Z)`
(0x786d3c) là bước của một màn/hộp: xử lý phím khi `Z`, rồi gọi `g()` (0x78d1a0; giả lập `d(0)` gọi `g()`). Hộp đối đầu được tạo trong
bước của màn (`sqir.e_` 0xf22234 → `sqaf.a(sqfg, Z)` = `a18` 0x7682fc, ghi `c` ngay ở 0x768f60), tức sau lúc `j_` đã đọc `c`; `j_` không
đọc lại `c` trong tick đó. Vậy `sqdm.h3` chạy lần đầu ở tick sau tick hộp hiện. Remake `BattleTransition.Step` tạo hộp ở tick `Wait`
về 0 và không gọi `VsDialogView.Step` trong tick đó (trước 03/12 gọi luôn, nên mọi mốc của hộp sớm một tick).

## Hộp đối đầu `com.mh.sqdm`

`sqdm extends sqfg implements sqfx`, `super(1)` [bin-Java]. Hàm dựng cho bản đồ: `(sqfk hình mình, sqfk hình đối thủ, bool z2 = false,
bool z3, int 99030, sqfx)`. `z3` lưu vào `q`.

### Bố cục

`i3 = (W − 300)/2`, `i4 = (500 − 164)/2` = 168. Ba hộp `sqno` (x, y, rộng, cao) [bin-Java]:

| Hộp | Lúc tạo | Sau khi trượt | W = 1068 | W = 984 |
|---|---|---|---|---|
| `j` tấm trên | (`i3 − 40`, 168, 300, 100) | `i3 − 20` | (364, 168) | (322, 168) |
| `l` tấm dưới | (`i3 + 40`, 296, 300, 100) | `i3 + 20` | (404, 296) | (362, 296) |
| `k` ô giữa | ((W − 20)/2, 272, 20, 20) | không đổi | tâm (534, 282) | tâm (492, 282) |
| `o` khung chân dung trên | (`j.a + 4`, `j.b + 4`, 58, 92) | theo `j` | | |
| `p` khung chân dung dưới | (`l.a + 238`, `l.b + 4`, 58, 92) | theo `l` | | |

`o.a`, `p.a` được tính lại mỗi tick trượt (`sqdm.h3`) [giả lập].

### Vẽ (`sqdm.b` 0xa67740) [giả lập `draw2.py`]

Thứ tự lời gọi, số ở W = 1068 sau khi trượt:

1. `J` thì thôi.
2. NinePatch `com.d.sqk.Y` (`ui/panel_plain`, lề 20, [hud-windows](hud-windows.md)) ở `j` rồi `l`: `sql.a(np, 384, 168, 300, 100)` … (cả
   hộp tính trước khi trượt xong; số này là lúc `v` = 0).
3. Hoa văn rồng `sqh.u` = `hdragon` 107 × 78, vùng (39, 0, 68, 48) vẽ cỡ 68 × 48 (`sqj.a` → `sql.a(tex, 39, 0, 68, 48, biến đổi, x, y,
   68, 48, neo)`, [giả lập `sqja.py`]):
   - tấm trên: biến đổi 2 (lật ngang), neo 40 (dưới-phải) ở (`j.a + 291`, `j.b + 91`);
   - tấm dưới: không lật, neo 36 (dưới-trái) ở (`l.a + 9`, `l.b + 91`).
4. <a id="chân-dung-trong-hộp"></a>Bên của mình: `q` thì khung `o` của tấm trên, không thì `p` của tấm dưới. Hình vẽ bằng
   `sqci.a_(g, x, y)` với **`x = khung.a + (58 − C)/2 + 4`**, **`y = khung.b + (khung.d − D)/2`**, chia nguyên cắt về 0 (giả lập lại
   `sqdm.b` 0xa67740 ngày 02/12, `captures/evidence-audit-battle/r2/C-claude/emu/vsdraw.py` với `CC`/`DD`: `o` = (368, 172) → C×D
   84×81 ở (359, **177**), 85×81 (359, 177), 57×83 (**372**, 176), 56×80 (373, 178); quái 40×50 ở `p` = (642, 300) → (655, 321)). Bản cũ
   ghi `khung.c/2 + 4 − C/2`, `khung.d/2 − D/2` chỉ đúng với C, D chẵn: hình 84 × 81 nằm ở (`khung.a − 9`, `khung.b + 5`), không phải
   `+ 6`. Remake: `VsDialogModel.PortraitX/PortraitY`.
5. Chữ bên mình: `sqdm.a(g, khung, hệ, cấp, tên, ±1, dòng 3)` (`a5` 0xa73ab8). `+1` khi ở tấm trên, `−1` ở tấm dưới.
6. Bên đối thủ: quái vẽ bằng `sqkf.b(g, x, y)` cùng công thức x, y (C, D của quái = hộp động tác ÷ 2); `sqkf.b` vẽ hình ở
   (`A + x`, `B + 3 + y`) (0x1053374 [giả lập]) mà bản sao có A = B = 0, nên hộp quái ở (x, y + 3): `+ 3` cộng **sau** phép chia nguyên
   (`PortraitY(h, MobSpec.Label.SpriteDrop)`).
7. Chữ bên đối thủ: `"IQ: " + G` ở dòng 3.
8. Lấp lánh `F.a(g)` → `sqeo.a_(g, 0, 0)`.

Chữ trong `a5`, với `y0 = khung.b + 8`:

| Dòng | Tấm trên (`+1`, căn trái `Align.left` = 8) | Tấm dưới (`−1`, căn phải `Align.right` = 16) | Phông |
|---|---|---|---|
| Ô hệ 15 × 15 (`sqds.c(g, x, y, hệ)`) | (`khung.a + 62`, `y0 + 3`) | (`khung.a − 19`, `y0 + 3`) | `elementsicon` ô `hệ >> 1` |
| Tên | x = `khung.a + 79`, y = `y0` | mép phải `khung.a − 21`, y = `y0` | `sqey.J` chelthm_regular 18 |
| `"Cấp: " + cấp` | x = `khung.a + 62`, y = `y0 + 22` | mép phải `khung.a − 4`, y = `y0 + 22` | `sqey.I` chelthm_regular 16 |
| dòng 3 | x = `khung.a + 62`, y = `y0 + 42` | mép phải `khung.a − 4`, y = `y0 + 42` | `sqey.I` |

- 22 = `sqey.J.b()`, 20 = `sqey.I.b()` (cao dòng, [hud-windows](hud-windows.md)); `y0 + 3` = `y0 + (22 − 15)/2`; 62 = 58 + 4, 79 = 62 + 15 + 2.
- Màu: `setColor(Color.BLACK)` trước khi vẽ, `setColor(Color.WHITE)` sau (trả lại màu mặc định). `com.a.sqd.a(sql, chữ, x, y, neo)`
  (0x6cb104) chuyển neo thẳng cho `GlyphLayout` (Align của libGDX) và vẽ ở `y − 4` [giả lập `font.py`].
- Mình: tên `sqcc.b` cắt theo bề rộng 100 bằng `com.f.sqa.a(tên, sqey.c, 100)`, hệ `sqcc.h`, cấp `sqcc.M`, dòng 3 `sqcc.V`.
- Quái: tên `kh.b` cắt như trên, hệ `kh.c`, cấp `kh.d`, IQ theo `N = kh.e`: `< 3` "Siêu gà", `< 7` "Bờm", `< 10` "Ma lanh", `== 11`
  "Tốc chiến", còn lại "Tuyệt đỉnh" [bin-Java].
- `N == 11` không đổi màu chữ nào trong lần chạy (màu 0xfdbdbd của bản cũ không thấy trong `sqdm.b`).
- **`kh.e` đến từ `s2c/43`**: bộ đọc quái `sqki.a(sqm, Z, Z)` (0x1069b34) đọc theo thứ tự `string a` (mã), `string b` (tên), `i32 d` (cấp), `u8 c` (hệ), **`i32 e`** (IQ, ghi ở 0x106adb4), `i32 f`, `u8 g`, `u8` → `i`, `i32 j`, `i16 k`, `i16 l` (ô). Đó là trường `b` của `mobRecord` trong `src/protocol/world.ts`. Mỗi loại quái luôn cùng một giá trị trong mọi `s2c/43` đã bắt (Gà Điên 1, Heo Mọi 3, Kẻ Gây Rối 4, Chỉ Huy Sơn Tặc 6, quái cấp 56–120 phần lớn 9, Sơn Tặc và các Ma Binh/Ác Ma 11). `npm run export:entities` ghi `iq` cho từng loại vào `Resources/MapEntities.json` (56/74 loại có bản bắt; 18 loại chưa bắt `s2c/43` để 0 = "Siêu gà"); `WorldScreen.OnFight` truyền `MapEntityArt.Mob.iq` vào `BattleTarget.Iq`.
- <a id="cắt-tên"></a>**Cắt tên** `com.f.sqa.a(String, BitmapFont, int)` (0x24f47c0, giả lập bằng phông giả 30/11): bề rộng cả chuỗi `sqb.a(String)` (0x24f49b8) ≤ giới hạn thì giữ nguyên; không thì cộng bề rộng từng ký tự `sqb.a(char)` (0x24f4efc) từ đầu, lấy `n` ký tự đầu mà tổng **nhỏ hơn hẳn** giới hạn, thay **3 ký tự cuối** trong `n` ký tự đó bằng `.` (`mov w24, 0x2e` 0x24f50f4, `SetCharArrayRegion` 0x24f519c) và trả `String.valueOf(mảng, 0, n)` (0x24f5338). Bề rộng dấu chấm không được tính. Ví dụ phông đều 10: giới hạn 100 → "ABCDEF..." (9 ký tự), 101 → "ABCDEFG...", 60 → "AB..."; `n` < 3 thì toàn dấu chấm ("." hay ".."), `n` = 0 thì chuỗi rỗng. Unity: `GameText.Shorten` (thuật toán), `TextMeasure.Shorten` (đo bằng phông Unity của nhãn, đơn vị canvas), gọi trong `VsDialogView.Texts` cho tên cả hai bên (`BattleVsSpec.NameWidth` = 100). Remake chỉ dùng nó ở hộp VS, như `sqdm` (hai lời gọi ở `sqdm.java:215`, `:228`).

### Hướng hai hình

Hàm dựng, nhánh quái (`z2 = false`): `z3` thì `player.e(2)`, `mob.e(2)`; không thì `player.e(0)`, `mob.e(3)` [bin-Java].
`sqfa.e(n)` ghi `h`; nhân vật lật khi `h = 2` ([battle-fighters](battle-fighters.md)). `sqkf.e(n)` [giả lập 0x105b7b4]: `e(0)`, `e(1)`,
`e(2)` → hình `r.e(0)` (không lật); `e(3)` → `r.e(2)` (lật). Vậy khi bấm nút (`z3`): nhân vật quay phải, quái giữ hướng gốc của tấm (quay
trái). Hai hình là bản sao nên quái và nhân vật trên bản đồ không đổi hướng.

### Cập nhật mỗi tick (`sqdm.h3` 0xa5f680) [giả lập `h3.py`]

```text
nếu J: thôi
nếu v > 0:                          // v = 20, w = 8 lúc tạo
    v −= w; j.a += w; l.a −= w; w = max(1, w − 1)
    nếu v < 0: j.a += v; l.a −= v; v = 0
    o.a = j.a + 4; p.a = l.a + 238
không thì:
    A −= 1                           // A = 20
    nếu A ≤ 0:
        nếu B: L.d(id, M = 99030); sqla.c().e(id); B = false; J = true
        A = 0
h.a_(); i.a_(); F.a_()               // mỗi tick, cả lúc trượt
K −= 1; K < 0 (2000 tick không có s2c/22): J = true, gỡ hộp, sqir.v() đưa bản đồ về như cũ
```

Giả lập ra: tick 0 j.a 344 → 352, tick 1 → 359, tick 2 → 364 (bước 8, 7, 5); A giảm từ tick 3; `B` bật ở tick 12 thì đóng ở tick 22.

<a id="lấp-lánh-giữa-commhsqeo"></a>

### Lấp lánh giữa `com.mh.sqeo`

Ảnh `sqds.c` = `crystal_blue` (giả lập `sqds` clinit 0xaf5da4: `sqgo.c("crystal_blue")` → `SetStatic c`), 45 × 15, 3 ô 15 × 15; hàm
dựng `c = rộng/3`, `d = cao`, phát `atk_vs` [bin-Java]. `sqdm` đặt tâm (`k.a + 10`, `k.b + 10`) rồi `reset()`.

- `reset()` (0xbc7730): `f = 15`, `b = 0`, `e = 0`, `g = 0`, `h = i = false`.
- `a_()` (0xbc805c): `h` thì thôi; `b++`; `b` chẵn thì thôi; `f > 0` thì `f −= 3`; chưa `i`: `e++`, tới 2 thì `e = 2`, `i = true`; đã `i`:
  `g += 5`, `e −= 1`, xuống dưới 0 thì `e = 0`, `h = true`.
- Vẽ (0xbca16c): `h` thì không vẽ; chưa `i`: một ô `e` ở tâm; đã `i`: 8 ô `e` ở (±g, 0), (0, ±g), (±g, ±g) quanh tâm, theo thứ tự
  (+g,0), (0,+g), (−g,0), (0,−g), (+g,+g), (+g,−g), (−g,+g), (−g,−g). Mỗi ô `sqdr.a(g, tex, 15·e, 0, 15, 15, x, y, 3)` (neo giữa).
  `f` không dùng khi vẽ.

| Sau `a_()` lần | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9+ |
|---|---|---|---|---|---|---|---|---|---|---|
| Ô | 0 | 1 | 1 | 2 | 2 | 1 | 1 | 0 | 0 | — |
| Số hạt, cách tâm | 1 | 1 | 1 | 8, 0 | 8, 0 | 8, 5 | 8, 5 | 8, 10 | 8, 10 | 0 |

`a_()` chỉ chạy trong `sqdm.h3`, tức từ lúc hộp hiện, nên lấp lánh chạy trong 3 tick trượt và 6 tick đầu của lúc đứng.

## Màn bản đồ trong lúc chờ

- Cảnh bản đồ vẫn là màn hiện tại và vẫn cập nhật, vẽ; hộp vẽ đè qua lớp hộp thoại `sqaf` (`sqla.c()`).
- HUD (`sqlf.p`) ẩn từ tick trúng nên không bấm được nút nào. Khung nhân vật, dòng 18+, thẻ mục tiêu và dòng FPS vẫn hiện ([hud-windows](hud-windows.md#hud-bản-đồ-sửa-bước-4)). `sqdm.d(int, int)` (0xa7a18c, 368 byte) không làm gì [bin-native].
- <a id="quái-khi-trúng"></a>**Quái khi trúng**: chỉ con `sqir.S` đứng yên và chạy động tác 1 của tấm bản đồ (`sqfa.b_(1)`, `g(0)`
  [giả lập]); không lật, không nháy, không rung. Các con khác đi như thường. Nhãn tên và dấu chọn vẫn vẽ (`sqkf.a_` 0x104e4a0).
- Nhân vật chém hết 9 tick rồi đứng (`sqlp.a_()` case 4, 0x123d4d4).

## Bàn cờ hiện ra

- Không có hiệu ứng chuyển cảnh: hộp đóng ở tick N (bản đồ còn vẽ một tick, không hộp, không HUD), `sqiq.e(2)` ở tick N + 1 bỏ cảnh bản
  đồ, `sqiq.p = null` tới khi luồng nạp gán `sqmb` (luồng nạp không ngủ; chỉ màn bản đồ có `Thread.sleep(100)`), rồi `sqmb` vẽ luôn.
  Không thấy mờ dần, phóng, quét hay loé.
- `sqmb.r()` hiện `sqlf.v` (thanh nút trận `com.g.t.sqad`) (0x130dc6c).
- Phần mở màn của bàn cờ (bàn rơi, câu thoại, đồng hồ, biển báo lượt) do [battle-screen](battle-screen.md) mô tả; trang này không đổi.

<a id="banner-thắngthua"></a>

## Hết trận và về bản đồ

| Bước | Việc | Nguồn |
|---|---|---|
| `s2c/19` end = 1 | mục `sqsz` loại 8 riêng; `sqnc.w()` chỉ lấy khi cả hai người rảnh (động tác 0 hay 6), tick T; `d(9)`: E = 30 | [battle-screen](battle-screen.md#hết-trận-dòng-thời-gian) |
| Banner | T+31, trạng thái 9: `sqmx.g(i)` (0x14b4000) → `sqdt.a` trả 51 (ghi `sqnc.E` 0x14b476c), `sqll.h(i)`, rồi `d(16)` đè E = 15; banner chạy 1, 2, 1, 2 bước mỗi tick, hiện 16 tick (24 bước, không tới bước 51) | [bin-native, giả lập hai bên 02/12] |
| Trạng thái 16 | T+47: `sqma.b()` → `sqnc.o()` | [battle-screen](battle-screen.md#máy-trạng-thái-sqnc) |
| Rời trận | `sqnc.o()` (0x153367c): `sqmb.v()` (0x1313794) xin lại bản đồ (`sqne.b().a(sqin.o, sqlf)`) | [bin-native] |
| Đổi màn | `sqiq.e(1)`: `sqmb.s()` ẩn `sqlf.v`; luồng nạp `new sqir(1, …)`, `sqir.r()` **hiện lại HUD** `sqlf.p` (0xee3530), `Thread.sleep(100)` | [bin-native] |
| Gói | `c2s/11` 2,4–4,7 s sau end = 1 (= đòn cuối + chờ rảnh + 47 tick), `s2c/11`, `c2s/43`, `s2c/43` | [gói] |

Cảnh bản đồ là cảnh mới dựng từ `s2c/11`, `s2c/43`; không có hiệu ứng quái chết hay số EXP trên bản đồ. Remake: `WorldAttack.LeaveBattle`
mở lại bản đồ ở chỗ đứng cũ rồi hiện HUD. Như `sqir.r()`, `WorldScreen.Open` (mỗi lần mở cảnh bản đồ) cũng hiện lại nhóm HUD chơi:
trận bỏ dở vì mất kết nối (về màn Đăng nhập, không qua `LeaveBattle`) không còn để lần vào game sau mất cần điều khiển và nút
(lỗi 05/12, test `WorldReentryTests`).

<a id="dùng-lại-cảnh"></a>

**Dùng lại cảnh (remake).** Về từ trận (đánh hay xem) trên **cùng bản đồ** thì không dựng lại `MapView`: treo máy ra vào trận liên tục,
dựng lại ô nền, NPC, quái, hình từng người chơi và chép cả lưới bản đồ sau mỗi trận làm khựng lúc hết trận và tốn bộ nhớ.
`WorldAttack.KeepView` ghi chỗ đứng vào `MapData` của cảnh, giữ cảnh và hẹn màn mở lại đúng `MapData` đó (`WorldScreen.Reopen`);
`WorldScreen.Open` hỏi `WorldAttack.TakeKept`, đúng cảnh của bản đồ đang chờ mở thì `MapView.Resume` rồi chạy tiếp **mọi bước như với
cảnh mới** (đổ HUD, gắn nút NPC, `ShowHero`, hiện nhóm HUD chơi…). `Resume` đưa cảnh về như vừa dựng, trừ hình được giữ:

| Phần | Sau `Resume` |
|---|---|
| Nhân vật | thân `PlatformBody` mới ở chỗ ghi trong `MapData` (qua `MapSpawn.Packet` → `MapSpawn.Feet` như cảnh dựng lại), dáng và hướng theo `ReturnPose`; hình (`CharacterRig`) giữ |
| Quái | con vừa đánh thôi tư thế đánh (`EndFight`); Online áp gói Mobs mới nhất bằng `MapEntityLayer.SetServerMobs` (chết thì ẩn, hồi sinh thì hiện, boss ra ô khác thì dựng lại, không còn thì bỏ); con còn lại đi tiếp từ chỗ đang đứng, không về ô sinh |
| Người chơi khác | lần vẽ kế tiếp so lại với nguồn: rời thì bỏ, vào thì dựng, đã đi lúc cảnh khuất thì đứng ngay chỗ mới (`PlayerView.Snap`) |
| Hòm trên đất | giữ; `WorldGround.Sync` thêm hòm mới, bỏ hòm server đã xoá; hòm hết giờ lúc khuất mất ở tick đầu |
| Mục tiêu, cổng đang đứng, bóng chat, hộp thoại NPC | bỏ hết |
| Hàm bắt nút NPC của màn | gỡ, `Open` gắn lại (không chồng thêm lớp mỗi trận) |
| Màu nền theo giờ | tính lại |

Dựng cảnh mới như cũ khi bản đồ chờ mở không phải `MapData` của cảnh đang giữ: server gửi gói Map trong lúc đánh (thua về làng, bị đưa
đi, vào game lại, kể cả cùng mã bản đồ), qua cổng, Bản đồ thế giới, đổi Offline ↔ Online (`MapView.Fits`). Test `BattleReturnTests`.

Người chơi khác vào trận thì hình và thú cưng chỉ ẩn (`PlayerView.Hide`), hết trận hiện lại đúng hình đó (`PlayerView.Return`); xem
[map-players](map-players.md#người-trong-trận).

**Hủy chờ.** Không có `s2c/22` trong 2000 tick: `sqir.v()` (0xf52b64): `X = 0`, `sqlp.f(0)`, quái `S` về `b(0)`, `O = false`, HUD hiện.

## Boss và người với người

- Boss (`c2s/1178`) và `c2s/1181`: cùng `sqir.a27`, cùng hộp nhánh quái.
- Không có cú chém của mình (bị thách): `sqiq.a18` tạo hộp ngay lúc `s2c/22` với `z2 = true`, không có dòng IQ, `t.i()` ngay, nên hộp
  trượt 3 tick, đứng 20 tick rồi đóng.

## Remake

- `Core/Battle/Presentation/BattleFx.cs`: `VsDialogModel` (trượt, giữ, hết giờ), `VsSpark` (lấp lánh). Hằng: `BattleVsSpec`, `BattleSparkSpec`
  (`Core/Battle/Presentation/BattleFxSpec.cs`), `BattleViewSpec.Vs`.
- `Runtime/UI/Screens/Battle/VsDialogView.cs`: bố cục trên; `BattleTransition.cs`: đếm 10 tick, chạy hộp, đổi màn trễ 1 tick.
- `Runtime/UI/Screens/World/MapView.Attack.cs`: `CharacterRig.Hold` cho tư thế chém, `MobView.Fighting` cho quái.
- Mock từng tick từ lúc chém: `mock.sh OUT attack-enter:<tick>` (`UiMock.AttackEnterScreens`, `BattlePoses.Enter`).

## Còn mở

| Việc | Đã thử | Cách tiếp |
|---|---|---|
| Màn hình khi `sqiq.p == null` (giữa bản đồ và bàn cờ) | 05/12: `sqiq.a` với `p = null` chỉ gọi `sqiq.d(true)` [giả lập], khung hình xoá bằng `glClearColor(0, 0, 0, 1)` nên màn đen ([map-swap](map-swap.md)); `sqiq.e(2)` gọi `p.s()` = `sqir.s()` ẩn HUD | `sqfs.d(Z)` vẽ gì còn mở |
| Có lớp tối sau hộp không | `sqdm.b` không tô nền (giả lập); `sqaf.a12` chưa đọc | giả lập `sqaf.a12` với một `sqdm` giả |
| Bề rộng chữ của `sqey.c` so với phông Unity | Thuật toán cắt đã đọc ([Cắt tên](#cắt-tên)); remake đo bằng phông `Body` của nhãn ở cỡ 18, game đo bằng `sqey.c` (BitmapFont), nên chỗ cắt có thể lệch một ký tự với tên sát 100 | đo `sqb.a(char)` của `sqey.c` bằng giả lập `font.py` cho vài ký tự rồi so |
| Dòng 3 của mình `sqcc.V` là gì | jadx: `V` mặc định null, `sqdo` (bảng thông tin) cũng vẽ `V`; chưa thấy gói nào ghi | tìm `SetObjectField V` trong các hàm đọc gói (`strref.py`), remake chưa vẽ |
| IQ của 18 loại quái chưa bắt `s2c/43` (M2: Kẻ Quấy Phá, Cua Càng, Cóc Xanh, Sói Xám; M5: Hổ Vằn, Báo Đốm, Tiểu Yêu Dê, Heo Tím; M6 Mãnh Hổ; M10 Heo Lửa, Thỏ Xanh…) | `kh.e` đã đọc từ `s2c/43` (xem trên); các loại này chỉ có trong `data/maps.json`, không có gói | bắt `s2c/43` ở các map đó rồi `npm run export:entities` |
| `z3` ở `sqir.e_` lấy từ đâu | `z` của `a(sqkf, Z)` là kết quả `b()Z` (0xf33410) của một đối tượng chưa rõ lớp (lớp nạp ở 0xf32e04); gói `c2s/15` đo ở 1.1.1 có cờ 1 khi bấm nút, cùng thanh ghi `w7` (0xf579dc) | đọc ngăn xếp toán hạng quanh 0xf32d84…0xf33410 |
| Cánh khi chém so với video | Nhân vật trên video có mảnh hồng sau lưng mà repo không có tấm cánh nào màu hồng (chỉ 130000 xanh, 130100 dơi), nên chỉ so được dáng người và vệt kiếm (`slash-vs-video.png`: bước 0/1/2/3 khớp khung video 020–023) | biết mã cánh của nhân vật thử rồi mock lại |
