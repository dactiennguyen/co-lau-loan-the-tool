# Màn tải lúc mở game và lúc nối server (đọc từ code game, 02/12/2026)

Nguồn: bản 1.1.2 (vc9), jadx cộng `libgdx-flashds.so`, đọc bằng `native.py` và `jni/trace.sh` của skill mock-ui. Một số
hàm native được chạy giả lập để lấy giá trị (`sqk`, `sqbt.draw`, bảng sin/cos `sqj`). Bản 1.2.0 (vc10) vẫn có đủ các lớp
và chữ dưới đây. Chưa đo trên máy thật bằng Frida. Chỗ ghi **OPEN** là chưa đọc ra.

## Thứ tự

1. `MyGame2D.create()` (0x25a0cb4) ghi log phiên bản và GL, nạp skin, dựng `com.tlgdx.twelvelord.sql`, rồi
   `setScreen(new com.d.sqa(game))`, tức **màn tải**.
2. **`sqa.render`** (0x23e8ce4), chạy mỗi khung hình:
   - Xoá màn bằng `glClearColor(0.1, 0.1, 0.1, 1)`, rồi cộng thời gian khung hình vào `j`. `j` là số giây từ lúc màn
     hiện, không phải độ mờ.
   - **`j ≥ 0,5` lần đầu** (hằng `sqa.a = 0.5f`): đặt `l = true` và `k()` chạy luồng `boot-task`. Trước 0,5 s chưa kiểm
     tra gì.
   - Trạng thái của luồng đổi (`sqb.f() != k`) thì `b()` dựng lại bố cục giữa màn.
   - Trạng thái tải (DOWNLOADING): thanh tiến trình `setValue(h())` và chữ `"<(int)h>%  (<g()>)"`.
   - **DONE**, ở khung hình đầu tiên có `j ≥ 0,5`: `m = true` rồi `l()` → `MyGame2D.d()`. Lúc đó `j` đã quá 0,5 nên
     game **sang màn Đăng nhập ngay** trong khung hình DONE tới.
   - Không có mờ dần: các vết của `sqa` không có Action hay đổi alpha. `setColor` duy nhất là màu cam của chữ phần trăm.
3. **Luồng `boot-task`** (`com.mh.c.sqd`) chỉ dùng **HTTP tới CDN**, không nối server game:
   - **Kiểm tra phiên bản** (`sqd.d()`): chữ "Đang kiểm tra phiên bản...", tải `<…>.json`. Chi tiết ở
     [Kiểm tra phiên bản](#kiểm-tra-phiên-bản).
     - Bản thấp hơn `minimumVersion`: trạng thái `NEED_APP_UPDATE`, chữ "Đã có phiên bản mới, vui lòng cập nhật để tiếp
       tục chơi.".
     - Tải lỗi hay JSON hỏng: bỏ qua và đi tiếp ("Version check bo qua (fail-open)").
   - **Cập nhật dữ liệu** (`sqd.e()`): chữ "Đang tải thông tin dữ liệu...", tải `manifest.json` và so revision.
     - Có dữ liệu mới: trạng thái `NEED_DOWNLOAD`, hộp hỏi "…\nDung lượng cần tải: …\nBạn có muốn tải về không?".
     - Đồng ý: "Đang tải dữ liệu..." với thanh tiến trình. Tải xong thì commit revision.
     - Lỗi nối: "Không thể kết nối tới máy chủ.\nVui lòng kiểm tra kết nối mạng rồi thử lại.".
   - Lỗi không lường trước (`sqd.run`): "Không khởi động được dữ liệu game.\nVui lòng thử lại.".
   - Trạng thái (`com.mh.c.sqc`): `CHECKING`, `NEED_APP_UPDATE`, `NEED_DOWNLOAD`, `DOWNLOADING`, `FAILED`, `DONE`.
   - Thời gian chờ HTTP 4000 / 10000 ms, thử lại 2–3 lần. Hộp hỏi là `com.g.e.sqam`, hộp báo là `com.g.e.sqg`.
4. `MyGame2D.e()` (0x259cacc, gọi từ `d()`) dựng màn Đăng nhập rồi chạy `new Thread(sqnh.b()).start()`.
   - Tức là game **bắt đầu nối TCP tới server game ngay lúc màn Đăng nhập hiện**, không phải ở màn tải.
   - Khớp với gói đã đo ([02-login › VG1](events/02-login.md#client-vào-game-mọi-gói-gửi-lên-vg1)): `c2s/-1` lúc 0 s, rồi
     `c2s/1206` và `c2s/5` trong 0,6 s đầu.
5. **Màn Đăng nhập `com.mh.sqht`** giữ bộ theo dõi kết nối `com.mh.x.sqk` (`new sqk(new sqig())`); xem
   [Theo dõi kết nối](#theo-dõi-kết-nối-commhxsqk).

## Kiểm tra phiên bản

Đọc ngày 04/12 từ bản 1.1.2 bằng `jni/trace.sh` (chưa chạy trên máy):

- **Link** (`sqd.d()` 0x1b690a4): `<sqd.f (tĩnh)> + sqd.k + ".json"`. `sqd.k` là tên nền tảng truyền vào
  (`com.mh.c.sqn.a()`); địa chỉ gốc và tên nền tảng cụ thể là **OPEN**.
- **JSON** (`com.mh.c.sqp.a` 0x1bae050, libGDX `JsonValue`): `getInt("schema")`, `getString("platform")` phải bằng nền tảng
  của máy, rồi `minimumVersion`, `updateUrl`, `latestVersion`, `message`, `assetBaseUrl`. Hằng `sqp.a = 1`.
- **Kết quả:**
  - Bản máy (`"1.1.2"`) thấp hơn `minimumVersion`: log "Version check CHAN: client 1.1.2 < minimumVersion …", trạng thái
    `NEED_APP_UPDATE` qua `sqb.a(chữ, link)` (0x1b5ed2c). Chữ là `message` của JSON, trống thì "Đã có phiên bản mới, vui lòng
    cập nhật để tiếp tục chơi." (`sqd.i`).
  - Thấp hơn `latestVersion` mà không dưới `minimumVersion`: chỉ log "Co ban moi hon (khong bat buoc): …", **không có hộp**.
  - Tải lỗi hay JSON hỏng: log "Version check bo qua (fail-open): …", đi tiếp.
- **Hộp** (`sqa.f()` 0x23dcfd4): hộp hỏi `com.g.e.sqam` với chữ trên và hai nút do `sqb.a(String, String)` đặt: **"Cập nhật"**
  và **"Thoát"**.
  - Cập nhật (`com.d.sqe.run`): mở `updateUrl`; lỗi thì log "Khong mo duoc updateUrl: …". Rồi `MyGame2D.f()` =
    `Gdx.app.exit()`.
  - Thoát (`com.d.sqf.run`): `MyGame2D.f()`, thoát game.
- **Hằng của `sqd`:** 4000, 10000 (ms), 2, 3, 2. Hằng nào là thời gian chờ hay số lần thử của bước nào là **OPEN**.

Bản làm lại ([games/README.md › Kiểm tra phiên bản](../../games/README.md#kiểm-tra-phiên-bản)):
- Dùng cùng tên trường, cùng chữ, cùng hai nút, cùng luật bỏ qua khi lỗi.
- Project đặt: link `releases/latest/download/version-<android|windows|macos>.json` của repo tải game; thời gian chờ 4 s, 2 lần.
- Project đặt (người dùng 04/12): bản thấp hơn `latestVersion` có hộp hỏi Cập nhật / Để sau; iOS không kiểm.

## Bố cục màn tải (`sqa.b()` 0x23d7b6c)

- Ảnh nền `Image(com.d.sqk.c())`, `Scaling.fill`, ô `grow`.
- Trước khi DONE, `render` trỏ lại ảnh nền nếu texture của `sqk.c()` đổi. Ảnh cụ thể là **OPEN**.
- Mỗi trạng thái một bố cục:

| Trạng thái | Bố cục |
|---|---|
| CHECKING | `h()`, chỉ khi cờ `sqb.f` bật (**OPEN**: ai bật cờ này); không thì chỉ có ảnh nền |
| NEED_DOWNLOAD | `c()`: hộp hỏi dựng từ `sqb.b/c/d` |
| NEED_APP_UPDATE | `f()`: hộp dựng từ `sqb.b..e` |
| DOWNLOADING | `i()`: như `h()`, thêm ProgressBar(0, 100, bước 1) rộng 360, padTop 14, và chữ phần trăm màu cam, padTop 6 |
| FAILED | `g()`: "Không tải được bộ đồ họa mới.\nGame sẽ dùng lại bộ cũ." |
| DONE | xoá bảng |

`h()` là bảng pad 18, nền NinePatch `com.d.sqk.aA` (`ui/dim_overlay.png`, chừa 4, 4, 4, 4). Trong bảng là một Label
`lb-azuki-bd-24` (chữ `sqb.b()`), ô rộng 560, căn giữa, tự xuống dòng.

## Hộp chờ (`com.g.e.sqjk`)

- Dialog kiểu `default` (khung `window_bg`), modal, ẩn tiêu đề, không làm tối nền.
- Hàng 1: vòng quay `com.g.t.sqbt`, prefSize 45 × 45.
- Hàng 2: Label `lb-white-18`, màu `sqb.p` (0x0b1b59), padTop 12, rộng 260.
- Bảng pad 6, hộp pad 10, đặt giữa màn (`Math.round`). Chữ mặc định "Vui lòng chờ...".
- `sqjm.run` dùng lại một hộp duy nhất (`sqjk.m`): chỉ đổi chữ rồi hiện.
- **OPEN:** `sqjk.a(stage)` với chữ null giữ chữ cũ hay để trống.

### Vòng quay

Hàm `sqbt.draw` (0x374f92c):

- **Bốn ngôi sao** mỗi khung hình (vòng lặp `i = 0..3`), cùng một màu: `setColor(r, g, b, a × alpha của cha)`.
- **Tâm** (libGDX, trục y lên): `cx = floor(x + (w − 1) × 0,5)`, `cy = floor(y + (h + 1) × 0,5)`. Với ô 45 × 45 là
  (22, 22) tính từ góc trên trái.
- **Vị trí sao i:**
  - ô `slot = floorMod(d + i − 3, 9)`;
  - lệch `dx = (cos(40·slot − 90°) × 15) >> 14`, `dy` tương tự với sin; cos và sin lấy từ bảng 16384 của `sqj`;
  - bước hình `h[i] = {0, 0, 1, 2}`.
- **Hình:** sao đầu (`i = 3`, to nhất) ở ô `d`, sao vừa ở ô `d − 1`, hai sao nhỏ ở `d − 2` và `d − 3`. Đuôi sao chạy theo
  chiều kim đồng hồ trên màn, bắt đầu ở đỉnh.
- **Lệch từng ô** (pixel, trục y xuống), ô 0..8:
  - dx `{0, 9, 14, 12, 5, −6, −13, −15, −10}`;
  - dy `{−15, −12, −3, 7, 14, 14, 7, −3, −12}`.
- **Tấm hình:** 9212, `vfx/battle/9212.png`, động tác 0, vẽ ở divisor 2 qua `sqdx.a`. Thiếu tấm thì cắt texture
  `com.mh.sqds.c` làm 3 khung ngang.
- **`act`:** `d = (d + 1) % 9` mỗi 0,04 s.

### Theo dõi kết nối (`com.mh.x.sqk`)

**Trạng thái `k`:** 0 rảnh, 1 đang nối trước khi đăng nhập, 2 đang đổi server, 3 đã gửi đăng nhập. Mọi lần chờ tối đa
30 s (`now − m ≥ 30000`).

**Bấm Đăng nhập** (`sqht.y()` → `sqk.b`):
- Kiểm tra trước: ô trống ("Chưa nhập tài khoản và mật khẩu!") và ô đồng ý điều khoản.
- Chỉ xử lý khi `k = 0`; `k ≠ 0` thì bỏ qua lần bấm.
- Đã nối (conn 2): hiện hộp chờ không chữ, gửi đăng nhập ngay, `k = 3`. Bản làm lại hiện chữ "Đang đăng nhập..." trong hộp
  này (chủ game chọn, khác gốc; khoá `login.busy`).
- Chưa nối: hộp chờ "Đang kết nối máy chủ...", xin nối lại server đang chọn, `k = 1`.

**Mỗi khung hình** (`sqk.a`, gọi từ `sqht.j()`):

| `k` | Kết quả |
|---|---|
| 1 | Nối được: gửi đăng nhập, `k = 3`. Hỏng hay quá 30 s: ẩn hộp, báo "Không thể kết nối tới máy chủ " + tên server + ". Vui lòng thử lại sau." + mã lỗi, `k = 0` |
| 3 | Hộp đã bị ẩn (có trả lời): `k = 0`. Mất nối: "Mất kết nối với máy chủ. Vui lòng thử lại.". Quá 30 s: "Máy chủ không phản hồi. Vui lòng thử lại.". Đang nối: chờ tiếp |
| 2 | Nối được: ẩn hộp, không gửi đăng nhập. Hỏng: "Không thể kết nối tới máy chủ " + tên + "." + mã lỗi |

**Chọn server** (`sqk.a(now, conn, idx, same)`): chỉ khi `k = 0`. Không làm gì nếu đã nối đúng server đó. Không thì hiện
"Đang kết nối tới " + tên + "..." và đặt `k = 2`.

**Tự nối lại (im lặng):** khi rảnh mà mất nối, game thử lại sau 2000, 4000, 8000 rồi 15000 ms (giữ 15000). Nối được thì
đặt lại nhịp.

**Mã lỗi** (`sqf.a()`): " (Mã lỗi: " + mã + ")". Với mã TCP-LOCAL, thêm một dòng nhắc tắt file hosts, proxy hoặc VPN
đang chuyển hướng server game về máy.

**OPEN:** quy tắc của `sqn.a` ra conn 0/1/2; `k = 3` quá giờ khi conn 1 chưa chạy giả lập; lớp `com.mh.x.sqc`.

## So với bản làm lại (games/, 02/12)

| Phần | Bản làm lại |
|---|---|
| Ảnh nền | Dùng chung nền màn Đăng nhập như game gốc (`LoginArt.Background`: `ui/x1/bg_login.jpg` / `bg_login_portrait.jpg`), chủ game chọn 24/12: ba nhân vật game đồ cấp 51 trước trại gỗ và mười hai lá cờ sứ quân (08/12–24/12 màn tải có ảnh riêng `splash.jpg`, đã bỏ). Ngang và dọc đều phủ kín giữ tỉ lệ, đặt giữa (`AuthArtwork.Cover`); tranh chừa lề cho màn dài (design/ui-art/login/scripts/bg12.py) |
| Khung giữa màn | `UiLoadingBox`: `h()`, pad 18, `dim_overlay`, chữ azuki 24 rộng 560 |
| Thanh tải, phần trăm | Lúc tải dữ liệu tải sau và lúc nạp các bộ ảnh màn trước bản đồ cần (games/README.md "Dữ liệu tải sau") |
| Khung lúc hỏi danh mục | Project đặt 03/12: khung hiện chữ "Đang tải thông tin dữ liệu..." suốt màn, trừ lúc có hộp; game gốc ẩn khung (`sqb.a`) |
| Nhịp | Chờ 0,5 s rồi mới bắt đầu, xong là sang màn Đăng nhập ngay (như `render`) |
| Chữ "Đang kiểm tra phiên bản..." | Lúc mở game, trong lúc kiểm tra phiên bản, nạp ảnh và bảng vật phẩm trên máy. Game gốc chỉ hiện khi cờ `sqb.f` bật (OPEN) |
| Kiểm tra phiên bản | Có từ 04/12, xem [Kiểm tra phiên bản](#kiểm-tra-phiên-bản) |
| Nối server game | Project đặt 02/12: nối ở màn tải ("Đang kết nối máy chủ..."); hỏng thì hộp báo `UiKit.Notice` (`sqg`, tiêu đề "Thông báo") với chữ lỗi nối của `sqd`, nút Thử lại, không hiện địa chỉ server. Màn Đăng nhập chỉ đăng nhập. Game gốc nối ở màn Đăng nhập và có `sqk` như trên |
| Hộp chờ | `UiWait`: bố cục `sqjk`, vòng quay 9212 (`WaitSpinner`, đã khớp native ở nhánh integ-gameplay). Chưa dùng ở luồng chính; xem bằng mock `wait` |
| Tự nối lại, mã lỗi | Chưa có (bước 7 của docs/remake/client-server-plan.md) |
