# Màu và phông chữ đọc từ code (game 1.1.2)

Màu, phông và cỡ chữ của các màn trước khi vào game (đăng nhập, đăng ký, tạo nhân vật), dòng FPS và hộp thoại NPC, đọc từ
`libgdx-flashds.so` của bản 1.1.2 (vc9). Nhãn: **[Đo code]** đọc từ binary (REA, `native.py`, theo dõi JNI, jadx) hoặc Frida. Giá trị chưa đọc được trong code ghi **Còn mở**, không dùng số đo ảnh thay.

## Cách đọc

Game dựng giao diện scene2d bằng một `Skin` tạo trong code, không có file skin JSON trong APK. Mọi style (font + màu) nằm trong
`com.g.sqe.a()` (0x26513e0, 309 KB). Màu riêng của game là các trường `Color` của `com.tlgdx.twelvelord.sqb`, gán trong clinit
native (0x2544304).

Hai hàm này chỉ là chuỗi lệnh gọi JNI. `.claude/skills/mock-ui/scripts/jni/trace.sh` đọc chuỗi lệnh đó (dò thanh ghi, ô nhớ đệm
method ID/field ID, bảng chuỗi riêng của lớp, ngăn xếp) và in từng lệnh gọi kèm tên trường, tên hàm, chữ:

```bash
J=.claude/skills/mock-ui/scripts/jni; N=.claude/skills/mock-ui/scripts/native.py; SO=captures/apk-1.1.2-vc9/lib/libgdx-flashds.so
/usr/bin/python3 $N methods $SO com.mh.sqht          # địa chỉ, cỡ; khoá lớp lấy từ ký hiệu __ngen_com_mh_sqht_205
OUT=/tmp/jni $J/trace.sh 0xe336f0 93292 com_mh_sqht_205 sqht-create
grep "Skin;Ljava/lang/String;)V\|setColor" /tmp/jni/sqht-create.trace   # Label(text, skin, style) và đổi màu
OUT=/tmp/jni $J/trace.sh 0x26513e0 309192 com_g_sqe_915 skin && /usr/bin/python3 $J/styles.py /tmp/jni/skin.trace
```

Ví dụ một dòng: `bl 0x39e40d0 … '<init>', '(Ljava/lang/CharSequence;Lcom/badlogic/gdx/scenes/scene2d/ui/Skin;Ljava/lang/String;)V' x4=cs[46]='Điều khoản' x6=cs[47]='lb-white-14'`
rồi `setColor … x3=<BLUE>`. Đây là `new Label("Điều khoản", skin, "lb-white-14").setColor(Color.BLUE)`.

Theo dõi chạy tuyến tính, bỏ qua rẽ nhánh. Dòng nào có `?` thì đọc lại bằng `r2 pd` quanh địa chỉ đó.

## Bảng màu `com.tlgdx.twelvelord.sqb` [Đo code]

| Trường | Giá trị | Nguồn trong clinit |
|---|---|---|
| `a` | `new Color(0.4, 0.4, 0.4, 1)` = 666666 | hằng double 0x5c7b60 |
| `n` | `Color.valueOf("416cae")` | chuỗi số 5 |
| `p` | `Color.valueOf("0b1b59")` | chuỗi số 6 |
| `r` | `Color.valueOf("fe0000")` | chuỗi số 7 |
| `s` | `Color.valueOf("ff7f00")` | chuỗi số 8 |
| `t` | `Color.valueOf("165526")` | chuỗi số 9 |
| `u` | `Color.valueOf("b4cce0")` | chuỗi số 10 |
| `v` | `new Color(0, 0, 0, 0.75)` (bóng chữ của chelthmsd12/14) | 0x2545554, `fmov d3, 0.75` |
| `w` | `Color.valueOf("0f7a24")` | chuỗi số 11 |
| `x` | `Color.valueOf("1565c0")` | chuỗi số 12 |
| `y` | `Color.valueOf("8e24aa")` | chuỗi số 13 |

Các hằng chuỗi Java của lớp này (dùng qua `sqb.a(String)` → int): c d70000, d dff712, e eab308, f b97611, g 00a900, h e6ded1,
i d9c8b3, j 555555, k 837d76, l 077cef, m 416cae, o 0b1b59, q 06081a (jadx `com.tlgdx.twelvelord.sqb`).

## Phông `com.mh.sqey` [Đo code jadx]

Phông msdf dựng ở cỡ 48 từ `msdf/chelthm.fnt` (đậm) hoặc `msdf/chelthm_regular.fnt`. Cỡ trong bảng là cỡ vẽ, theo đơn vị stage.

| Trường | Tên | Mặt chữ | Màu, viền |
|---|---|---|---|
| `q` / `r` / `s` | chelthm14/16/18 | chelthm đậm | trắng |
| `o` / `p` | chelthmsd12/14 | chelthm đậm | trắng, bóng `sqb.v` (đen 75%) |
| `t` / `w` / `x` | chelthmbd14/16/18 | chelthm đậm | trắng, viền BLACK 0,1 / 0,2 / 0,5 |
| `u` | chelthmbrown14 | chelthm đậm | `sqey.v` = (0,239; 0,149; 0,063) = 3d2610, viền `sqey.P` = (1; 0,957; 0,863) = fff4dc (clinit 0xc0c660, 0xc0ca90) |
| `y` / `I` / `J` | regular14/16/18 | chelthm_regular | trắng |
| `l` / `m` / `n` | azuki24, azukibd24, azukibd16 | azuki | trắng (bd: viền đen) |

## Style của skin `com.g.sqe.a()` [Đo code]

| Style | Kiểu | Phông | Màu chữ |
|---|---|---|---|
| `default` | TextField | chelthm16 | `sqb.p` 0b1b59; gợi ý regular16 DARK_GRAY (3f3f3f) |
| `tf-14` | TextField | chelthm14 | `sqb.p`; gợi ý chelthm14 `sqb.n` 416cae |
| `tf-18` | TextField | chelthm18 | `sqb.p`; gợi ý regular16 DARK_GRAY |
| `blue-bd-14/16/18`, `orange`, `green` | TextButton | chelthmbd14/16/18; `orange`, `green` dùng chelthmbd18 | trắng |
| `default` | TextButton | chelthm16 | trắng |
| `btn-*-bd-16`, `btn-*-new-16`, `blue-bd-2-16`, `btn-tab(-active)` | TextButton | chelthmbd16 | trắng, nhấn trắng |
| `btn-blue-bd-14`, `btn-chip` | TextButton | chelthmbd14 | trắng |
| `default` | CheckBox | chelthm14 | `sqb.p` 0b1b59 |
| `default` | Label | chelthm14 | `sqb.p` 0b1b59 |
| `lb-white-14/16/18` | Label | chelthm14/16/18 | trắng |
| `lb-while-bd-14/16/18` | Label | chelthmbd14/16/18 | trắng, viền đen |
| `lb-regular-14/16/18` | Label | regular14/16/18 | trắng |
| `lb-azuki-24`, `lb-azuki-bd-24` | Label | azuki24, azukibd24 | trắng |
| `default`, `dlg-white`, `window-detail` | Window | tiêu đề chelthmbd18 | — |
| `default` | List/SelectBox | regular16 | BLACK; dòng chọn `sqb.p` |

Label màu trắng thường được `setColor` sang màu khác ngay khi tạo, vì màu Label nhân với màu font.

## Màn đăng nhập `com.mh.sqht.create` (0xe336f0) [Đo code]

| Phần | Code | Kết quả | Unity trước → sau |
|---|---|---|---|
| Tiêu đề "ĐĂNG NHẬP" | Label `lb-while-bd-18` (0xe38784) | chelthm 18 trắng viền đen | heading 21, viền 05070f → 22, viền 000000 |
| Ô tài khoản/mật khẩu | TextField `default` (0xe38bb0, 0xe3a294) | chelthm16 0b1b59, gợi ý "Tài khoản"/"Mật khẩu" regular16 3f3f3f | barmene_bold 21, 152365, gợi ý 576e95 → chelthm 19, 0b1b59, gợi ý chelthm_regular 3f3f3f |
| "Ghi nhớ đăng nhập" | CheckBox (0xe3bcf8) | chelthm14 0b1b59 | "Ghi nhớ tài khoản", chelthm_regular 17 đen → đúng chữ, chelthm 17 0b1b59 |
| "Máy chủ: …" + "CHỌN" | TextField `tf-14` (khoá) + TextButton `blue-bd-14` nền `btn-blue-2` (`sqh.cy`) (0xe3d158, 0xe3dbbc) | chelthm14 0b1b59; nút chelthmbd14 trắng viền đen | **remake không có** (30/11: game-server chỉ có một máy chủ, nên bỏ cả hàng máy chủ và nút CHỌN; game mở hộp `com.g.e.sqgj`) |
| "ĐĂNG NHẬP" / "ĐĂNG KÝ" | TextButton `orange` / `green` (0xe3ee44, 0xe3f434) | chelthm 18 trắng viền đen | heading 21 → 22, viền 000000 |
| Dòng đồng ý | 4 Label: `lb-regular-14`+BLACK, `lb-white-14`+BLUE, ×2 (0xe40b9c…0xe427e0) | "Tôi đã đọc và đồng ý với " + **"Điều khoản"** / " và " + **"Chính sách bảo mật."**; chữ thường đen, chữ đậm 0000ff | một Text chelthm_regular, liên kết 0000ff không đậm → các phần đặt nối tiếp, liên kết chelthm đậm |
| "Xóa dữ liệu" | Label `lb-white-16` (0xe46860) | chelthm16 trắng | chelthm_regular 19 → chelthm 19; từ 08/12 thêm viền tối như dòng FPS (khác gốc có chủ ý: nền B2 sáng, chữ trắng trơn không đọc được) |
| "Phiên bản: 1.1.2" | Label `lb-white-16` (0xe477c0) | chelthm16 trắng | chelthm_regular 19 → chelthm 19; từ 08/12 thêm viền tối như dòng FPS (khác gốc có chủ ý: nền B2 sáng, chữ trắng trơn không đọc được) |
| "Thoát game" | `com.g.sqe.b(text, "btn-red-new-16")` (0xe4880c) | chelthm 16 trắng viền đen | 21 → 19 |
| "Quên mật khẩu?" | `sqai.a(text, x, y, w, h, 16, sqao)` (0xe3c6d4) truyền style null (0x7b7128) → `com.g.sqe.d(text)` = `new Label(text, skin, "default")` (0x26a0a28) | chelthm14 0b1b59, căn phải (Align 16) | chưa có → đã dựng (chưa có hành động: hộp quên mật khẩu chưa đọc) |
| Nền ô nhập | TextField `default`/`tf-14`: background `com.d.sqk.aH` = NinePatch(`khung-12` = `sqh.cu`, 10, 10, 10, 10) bọc `com.mh.q.sqk.a(…, 18, 18, 18, 18, 0.8)` (0x2438c88, 0x2438f6c); focus `aG` = `khung-10` | — | `input-tf-0` (giống mà không phải) → `khung-12` như màn đăng ký |

### Bố cục màn đăng nhập [Đo code]

Toạ độ stage kiểu J2ME (y xuống, cao H = 500). `x0 = (W − 328) / 2` (0xe34e28), `y0 = H / 2 − 150 + 40 = 140` (0xe34f58).

| Phần | (x, y, rộng, cao) | Địa chỉ |
|---|---|---|
| Tiêu đề | (x0, y0 − 34, 328, 20) | 0xe38610 |
| Ô tài khoản | (x0, y0, 328, 40), setPosition(x0, H − y0 − 40) | 0xe3914c, 0xe3943c |
| Ô mật khẩu | (x0, y0 + 48, 328, 40) | 0xe3a6e0, 0xe3ab20 |
| Ghi nhớ đăng nhập | (x0, y0 + 92, 164, 24), bật | 0xe3bb88 |
| Quên mật khẩu? | (W/2, y0 + 96, 164, 16), căn phải | 0xe3c2cc |
| Máy chủ | (x0, y0 + 120, 328, 40) | 0xe3cff0 |
| CHỌN | (W/2 + 100, y0 + 124, 60, 32) | 0xe3d7a4 |
| ĐĂNG NHẬP / ĐĂNG KÝ | (W/2 − 142 / W/2 + 8, y0 + 168, 134, 40) | 0xe3ea54, 0xe3f014 |

`LoginScreenSpec.Stage()` đổi các số này sang toạ độ trong khung ảnh. Ô tài khoản khớp đúng số đo cũ trên ảnh (31, 48); khung ảnh
`panel-login-3` vẫn đặt theo ảnh (lớp vẽ khung chưa tìm ra, xem Còn mở). Báo lỗi đăng nhập hiện bằng toast vì game báo bằng hộp thoại.

**Remake không có chọn máy chủ** (30/11): chỉ có một máy chủ, nên màn đăng nhập bỏ hàng "Máy chủ: …" và nút "CHỌN". Hai nút
ĐĂNG NHẬP / ĐĂNG KÝ lên y0 + 132 (thay cho y0 + 168, cách hàng Ghi nhớ 16), dòng đồng ý lên theo, và khung thấp đi 43,2 đơn vị Unity
(455 × 313,8). Khung cắt 9 mảnh lúc chạy (viền 48 trái/phải/dưới, 64 trên để giữ thẻ tiêu đề) nên góc và thẻ tiêu đề không méo.
Đây là bố cục của remake, không phải số đo từ game.

## Dòng FPS [Đo code]

`com.g.t.sqdo` là một `Label(com.mh.x.sqn.a(0, -1), skin, com.g.sqe.D)` với `D` = `lb-while-bd-14` (chelthm 14 trắng viền đen), đặt
ở (10, 10). Hàm `act()` (0x3826f54) chỉ đổi chữ, không đổi màu. Chữ: `"FPS: " + fps + " | Ping: " + ping + "ms"` (`com.mh.x.sqn.a`,
0x1fcfe70). Unity màn đăng nhập/đăng ký: chelthm 17 trắng viền đen, "FPS: n | Ping: --" khi chưa nối server. Dòng FPS trên bản đồ
(`WorldHud`) do nhóm HUD giữ.

## Màn đăng ký `com.g.e.sqfx.c` (0x2bc8938) [Đo code]

| Phần | Code | Unity trước → sau |
|---|---|---|
| Tiêu đề "Đăng ký" | phông `sqey.x` chelthmbd18 (0x2bcd13c) | chelthm 21 viền 05070f → 22, viền đen |
| 5 ô nhập | TextField `default` (0x2bcdbdc…) | chelthm_regular 19 đen, gợi ý 404040 → chelthm 19 0b1b59, gợi ý chelthm_regular 3f3f3f |
| "Ngày sinh" | `lb-white-16` + BLACK (0x2bd1548) | đã đúng (chelthm 19 đen) |
| Dòng đồng ý | như màn đăng nhập, một hàng (0x2bd2388…0x2bd3d08) | liên kết `<b>` giả đậm → chelthm đậm thật |
| "Đăng ký ngay" | `com.g.c.sqa("Đăng ký ngay", sqey.r)`, vẽ trắng (`com.g.c.sqa.a` 0x27e74d8) | đã đúng (chelthm 19 trắng) |

[project đặt, chủ game 22/12] Dưới ô Gmail có thêm một hàng nhắc "Nhập đúng Gmail bạn đang dùng để nhận mã xác minh."
(`register.note.email`, chelthm_regular 17 đỏ A51C1C, lùi 11 theo chữ trong ô), vì mã của [hộp xác minh Gmail](hud-windows.md#hộp-xác-minh-gmail)
chỉ gửi về Gmail lúc đăng ký. Game gốc không có hàng này: dòng đồng ý, nút và khung lùi xuống `RegisterSpec.NoteRow` = 26 đơn vị Unity
(ngang và dọc). Trang web `/dang-ky` có cùng câu, chữ vàng dưới ô Gmail (`note` trong `web/src/components/RegisterForm.tsx`).

## Màn tạo nhân vật `com.g.t.sqbp.b` (0x3738864) [Đo code]

| Phần | Code | Unity trước → sau |
|---|---|---|
| "Tạo Nhân Vật" | Label `lb-while-bd-18` (0x3738fc8) | viền 05070f → đen |
| Tên hàng (Giới Tính…) | Label `lb-white-16` + BLACK (0x373bb80) | 1e2433 → đen |
| Giá trị (Nam, Hỏa…) | `com.g.t.sqer` vẽ `sqey.I` regular16 sau `setColor(BLACK)` (0x38a7180) | 1e2433 → đen |
| Ô tên | TextField `default` (0x373c9e8) | chelthm_regular 1e2433, gợi ý 59606b → chelthm 0b1b59, gợi ý chelthm_regular 3f3f3f |
| "Vào game" / "Thoát" | `com.g.c.sqa(text, sqey.r)`: chelthm16 trắng, không viền | đã đúng |
| Mũi tên bộ chọn | `com.g.t.sqer.layout` (0x38a4b94) đặt hai vùng (0, 0, 30, h) và (w − 30, 0, 30, h); `draw` (0x38a5fb4) vẽ `pointer_arrow` 28 × 28 giữa vùng: lùi (lật) khi chỉ số ≥ 1 (0x38a8440), tiến khi chỉ số < số lựa chọn − 1 (0x38a95c0); `c` (0x38a2820) / `d` (0x38a37fc) lùi/tiến không vòng | chỉ mũi tên tiến, tâm cách mép phải 18 (ảnh), vòng lại → hai mũi tên, tâm cách mép 15, ẩn ở hai đầu, không vòng |
| Nền form | `draw-bg-dlg-white` (0x3738b8c) = NinePatch(`ui/panel_dialog_white.png`, 20, 20, 44, 20) (`com.d.sqk.b` 0x242598c), không tỉ lệ | hệ số 9 mảnh 0,82 (ảnh) → 1/1,2 |

## Hộp thoại NPC

Hộp là `com.g.e.sqey` (scene2d, cha `com.g.h.sqg`), mở từ `sqlf.a(String, String, Array)` (0x1163eb0); bố cục, phông (tên regular18,
lời regular16, chữ `Color.BLACK`; nút `com.g.c.sqa` chelthm16) và khung NinePatch `com.d.sqk.aC` đọc từ code ở
[map-entities.md](map-entities.md#hộp-thoại-npc) (agent bản đồ, 30/11). Ghi chép trước của trang này đi theo `com.f.sqa`/`com.mh.sqcs`
và màu 010101 của phông bitmap `sqbi`: sai lớp, bỏ.

## Còn mở

- Hộp thoại NPC: ảnh NinePatch `com.d.sqk.aC` / `ab` / `ac` (khung và nút) chưa đưa vào Unity, hộp và nút vẫn vẽ bằng màu đo ảnh
  (NpcDialog.cs, agent bản đồ giữ).
- Khung ảnh `panel-login-3` của màn đăng nhập: chưa tìm được chỗ đặt (không có trong `sqht.create`; `sqht.c(sql)` 0xe53d68 chỉ vẽ một ảnh
  `com.d.sqk.f()`). Các ô trong khung đã theo code và khớp vị trí khung đang dùng.
- Hệ số 9 mảnh của nền ô nhập `khung-12`: NinePatch 10/10/10/10 bọc `com.mh.q.sqk.a(…, 18, 18, 18, 18, 0.8)` (0x2438f6c), chưa rõ ảnh
  nạp bản x1 hay x2 nên chưa đổi ra hệ số Unity; đang dùng hệ số của màn đăng ký.
- Nút "Quên mật khẩu?": hộp game mở ra (listener `sqao`) chưa đọc. (Nút "CHỌN" / hộp `com.g.e.sqgj` không cần: remake không có chọn máy chủ.)
- Hộp thông báo (`com.g.e.sqg`) và toast (`com.g.o.sqt`/`squ`/`sqy`/`sqv`): đã đọc và làm theo code ngày 30/11 trong `UiKit.Notice`/`UiKit.Toast`, xem [hud-windows.md](hud-windows.md#toast-và-hộp-thông-báo) và [Hộp thông báo](hud-windows.md#hộp-thông-báo-comgesqg) (khung sửa 05/12).
- Màn khởi động, chọn máy chủ và sảnh của remake: không có màn tương ứng trong game.
