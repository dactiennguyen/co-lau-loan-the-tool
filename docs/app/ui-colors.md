# Màu và phông chữ đọc từ code (game 1.1.2)

Màu, phông và cỡ chữ của các màn trước khi vào game (đăng nhập, đăng ký, tạo nhân vật), dòng FPS và hộp thoại NPC, đọc từ
`libgdx-flashds.so` của bản 1.1.2 (vc9). Nhãn: **[Đo code]** đọc từ binary, **[Đo ảnh]** đo trên ảnh chụp máy, **[Suy luận]**
chưa kiểm được. Cỡ chữ trong game tính theo đơn vị stage (cao 500); Unity cao 600, nên cỡ Unity = cỡ game × 1,2 (14 → 17, 16 → 19, 18 → 22).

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
| "Máy chủ: …" + "CHỌN" | TextField `tf-14` (khoá) + TextButton `blue-bd-14` (0xe3d158, 0xe3dbbc) | chelthm14 0b1b59; nút trắng viền | remake chọn máy chủ ở màn riêng, chưa có hàng này |
| "ĐĂNG NHẬP" / "ĐĂNG KÝ" | TextButton `orange` / `green` (0xe3ee44, 0xe3f434) | chelthm 18 trắng viền đen | heading 21 → 22, viền 000000 |
| Dòng đồng ý | 4 Label: `lb-regular-14`+BLACK, `lb-white-14`+BLUE, ×2 (0xe40b9c…0xe427e0) | "Tôi đã đọc và đồng ý với " + **"Điều khoản"** / " và " + **"Chính sách bảo mật."**; chữ thường đen, chữ đậm 0000ff | một Text chelthm_regular, liên kết 0000ff không đậm → các phần đặt nối tiếp, liên kết chelthm đậm |
| "Xóa dữ liệu" | Label `lb-white-16` (0xe46860) | chelthm16 trắng | chelthm_regular 19 → chelthm 19 |
| "Phiên bản: 1.1.2" | Label `lb-white-16` (0xe477c0) | chelthm16 trắng | chelthm_regular 19 → chelthm 19 |
| "Thoát game" | `com.g.sqe.b(text, "btn-red-new-16")` (0xe4880c) | chelthm 16 trắng viền đen | 21 → 19 |
| "Quên mật khẩu?" | Label tạo bằng hàm phụ (0xe3c6d4) | chưa rõ style; không thấy trên ảnh chụp | không có |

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

## Màn tạo nhân vật `com.g.t.sqbp.b` (0x3738864) [Đo code]

| Phần | Code | Unity trước → sau |
|---|---|---|
| "Tạo Nhân Vật" | Label `lb-while-bd-18` (0x3738fc8) | viền 05070f → đen |
| Tên hàng (Giới Tính…) | Label `lb-white-16` + BLACK (0x373bb80) | 1e2433 → đen |
| Giá trị (Nam, Hỏa…) | `com.g.t.sqer` vẽ `sqey.I` regular16 sau `setColor(BLACK)` (0x38a7180) | 1e2433 → đen |
| Ô tên | TextField `default` (0x373c9e8) | chelthm_regular 1e2433, gợi ý 59606b → chelthm 0b1b59, gợi ý chelthm_regular 3f3f3f |
| "Vào game" / "Thoát" | `com.g.c.sqa(text, sqey.r)`: chelthm16 trắng, không viền | đã đúng |

## Hộp thoại NPC

`com.f.sqa.a(String, String, String[], int[], int)` (0x24e8aa8) dựng `com.mh.sqcs`, kiểu menu J2ME. Chữ vẽ bằng phông bitmap của
`com.mh.sqey` (`sqey.b`/`sqey.c`, lớp `com.mh.sqdh`/`sqbi`) qua `com.mh.sqbw`. Trên máy, chữ hiện mượt, nên bản HD có đường thay
phông chưa tìm ra. Bảng dưới gom những gì đọc được:

| Phần | Giá trị | Nguồn |
|---|---|---|
| Màu chữ tên và lời | 010101 | `com.mh.sqbi`: `font_black.png` đổi màu khoá 65793 = 0x010101 [Đo code]; điểm ảnh chữ trên `captures/g1-2026-11-01/c2.png` đúng (1, 1, 1) [Đo ảnh] |
| Phông tên | chelthm_regular 18 (`sqey.J` regular18) | "Hương Lão Trần Bá" rộng 147 đơn vị = em 17,9 của chelthm_regular [Đo ảnh, khớp bảng phông] |
| Phông lời | chelthm_regular 16 (`sqey.I` regular16) | "Chào mừng con đến với Thanh Khê" rộng 239 = em 15,9 [Đo ảnh, khớp bảng phông] |
| Chữ nút | chelthm 16 (`sqey.r`), trắng, không viền | "Mã quà tặng" rộng 92 = em 15,8 của chelthm; điểm ảnh (254, 255, 255) [Đo ảnh] |
| Viền hộp | đen, 2 đơn vị | ảnh: 3 điểm ảnh (0, 0, 0) + 1 điểm khử răng cưa; khung J2ME `com.mh.sqcw.a` (0x9efe54) vẽ viền bằng `sqfr.G` = 0 (clinit `com.mh.sqfr` 0xc951d4) [Đo ảnh; Đo code màu] |
| Nền hộp | trắng | `sqcw.a` tô bằng `sqfr.E`, gán ngoài clinit, chưa đọc được [Đo ảnh] |
| Nút | viền 1a486b, viền sáng 5897d7, nền 3e88d2 | [Đo ảnh] |

Trước 30/11, Unity vẽ tên và lời bằng phông mặc định của Unity, cỡ 17 và 15, màu 101010, và vẽ chữ nút bằng phông mặc định
in đậm. Từ 30/11, tên và lời dùng chelthm_regular cỡ 18 và 16, màu 010101; chữ nút dùng chelthm cỡ 16.

## Chưa xong

- Hộp thông báo ("Thông báo", nút xám "Đóng") và dải thông báo nổi ("Bạn vừa nhận được …"): chưa tìm được lớp vẽ. Tiêu đề do server
  gửi. `UiKit.Notice`/`UiKit.Toast` dùng chung, chưa đổi.
- Hộp thoại NPC: đường thay phông HD và màu nền `sqfr.E` chưa đọc được trong code.
- Hàng "Máy chủ: … / CHỌN" của màn đăng nhập và danh sách máy chủ: remake chưa có. Màn khởi động, chọn máy chủ và sảnh của remake
  không có màn tương ứng trong game để so.
