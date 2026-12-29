# Tự động của game gốc: Bắt đầu / Dừng, vòng tự động, sau trận, cài đặt, gói 1276

Ngày 03/12/2026, APK 1.1.2 (`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so`). Chỉ REA tĩnh: trace JNI (`trace.sh`), giả lập unicorn
(`scripts/jni/emu`), jadx, một gói bắt sẵn. Không điện thoại, không đăng nhập, không Frida. Bằng chứng (kịch bản và kết quả giả lập,
trace) ở `captures/evidence-auto-original/`: `s/` (Bắt đầu / Dừng, thanh HUD), `w/` (vòng tự động, nhặt, sửa), `ui/` (ô cài đặt, lưu,
phông), `srv/` (gói 1276, Bùa, server giả dev); `jni/*.trace` là trace tĩnh.

Nhãn: **[Đo-bin]** đọc hoặc giả lập từ binary; **[Đo-ảnh]** đo trên ảnh máy; **[Frida]** đọc lúc chạy; **[Suy luận]** chưa chứng minh.

Phạm vi: lần một (03/12 sáng) nút **Bắt đầu / Dừng** và **giao diện khi đang tự động**; lần hai (03/12 tối) vòng tự động ngoài bản đồ,
trong trận, sau trận (nhặt, sửa), các ô cài đặt, lưu cài đặt, gói 1276 đầy đủ, Bùa Tự Động. Bố cục cửa sổ và ô đã có ở
[hud-windows](hud-windows.md#tự-động-comgbsqa). Thuật toán chọn nước trong trận (G4, `com.mh.a.sqi`) không thuộc tài liệu này; bản làm lại
dùng thuật toán riêng ([auto-fight-levels](auto-fight-levels.md)).

## Tóm tắt

- Bấm **Bắt đầu** [Đo-bin]: kiểm theo thứ tự đang tạm dừng (thì chạy tiếp), đang chạy (thì thôi), chưa chọn quái, thiếu cấp, hết giờ. Qua hết
  thì client ghi cài đặt, gửi **`c2s/1276 [u8 1][i16 n][i32 mã quái × n][u8 cờ]`**, rồi **đóng cửa sổ**. Server trả `s2c/1276`. Trả lời
  thành công và giờ đang chạy thì client mới đi đánh, không thì tắt.
- Đang chạy, hàng nút của cửa sổ có **hai nút**: "Bắt đầu" bị tắt (hoặc "Tiếp tục" khi tạm dừng) và "Dừng" đỏ bên phải. Không đổi chữ
  "Bắt đầu" thành "Dừng" trên cùng một nút [Đo-bin].
- **Dừng** gửi `c2s/1276 [u8 2][u8 0]`, cửa sổ vẫn mở [Đo-bin].
- **Thanh trên HUD** (`com.g.b.sqj`) hiện suốt lúc tự động chạy, kể cả khi đang tạm dừng. Thanh nằm giữa theo chiều ngang, đỉnh cách mép
  trên 54, cao 30. Rộng theo chữ, không cố định 320 [Đo-bin]. Trên thanh có nền vàng `quest-tab-active` lật đối xứng, vòng mũi tên `auto_spin`
  quay 8 khung, chữ trắng "Đang tự động - còn H:MM:SS" / "Tạm dừng - còn H:MM:SS", và một chữ bấm được: "Dừng" vàng hoặc "Tiếp tục" xanh.
  Chạm phần chữ bên trái thì mở cửa sổ Tự động.
- **Tạm dừng** khi người chơi chạm vào màn bản đồ (trừ chính thanh) hoặc bấm phím bất kỳ, lúc không trong trận. Client gửi
  `c2s/1276 [2][0]`. Chạy tiếp thì gửi lại gói bắt đầu. Đã đổi map hay đổi khu thì tự dừng, báo "Đã rời bản đồ, dừng tự động" [Đo-bin].
- **Giờ tự động** do server giữ. `s2c/1276` mang số mili giây còn lại, đã dùng miễn phí hôm nay và hạn miễn phí. Client chỉ đếm lùi từ lúc
  nhận gói và làm mới chữ mỗi khung hình [Đo-bin].
- **Bản làm lại** (03/12) đã có các phần trên: gói Auto 210 / AutoStatus 210, server giữ giờ, thanh HUD, hàng nút, tạm dừng, vòng tìm
  quái. Phần game gốc chưa đọc tới (cách đi tới quái, sau trận) là của bản làm lại (mục [Khác với bản làm lại](#khác-với-bản-làm-lại)).

## Bắt đầu / Dừng

### Các lớp

| Lớp | Vai trò | Địa chỉ |
|---|---|---|
| `com.g.b.sqa` | cửa sổ Tự động (extends `com.g.e.sqba`) | `j()` 0x27b12d4 (Bắt đầu), `k()` 0x27b4104 (hàng nút), `act` 0x27b648c, mở `a(Stage)` 0x279dbec |
| `com.g.b.sqc` / `sqd` | Runnable của nút "Bắt đầu" / "Dừng" | `sqc.run` 0x2794e10 → `sqa.a(sqa)` 0x27b98b0 → `j()`; `sqd.run` 0x2795610 → `sqb.g()` rồi `sqa.b(sqa)` 0x27b9b3c → `k()` |
| `com.g.b.sqg` | việc chạy khi qua hết kiểm tra | `run` 0x2798624 |
| `com.g.q.sqc` | chạy Runnable sau khi đóng bàn phím máy | `a(Runnable)` 0x34c4890 |
| `com.mh.a.sqb` | bộ điều khiển tự động ngoài bản đồ, trạng thái `C` | `a()` 0x19b4644, `b()` 0x19b48f0, `d()` 0x19b4fd0, `a(sqc)` 0x19b58e4, `resume()` 0x19b7444, `g()` 0x19b7d9c, `h()` 0x19b8784, `b(String)` 0x19b899c, `a(String)` 0x19b9a10, `j()` 0x19ba818, `a(sqe)` 0x19bb104, tick `a(sqir)` 0x19bd844 |
| `com.mh.a.sqd` | gói 1276 (`0x4fc`) | `a()` 0x19e0b24, `a(int[], int)` 0x19e1090, `b(int)` 0x19e1d74, đọc `a(sqm, long)` 0x19dd100 |
| `com.mh.a.sqe` / `sqg` | trả lời 1276 / số giờ | `sqe.a()` 0x19dca34 |
| `com.mh.a.sqf` | giờ tự động phía client | `a(sqg, J)` 0x19e4a24, `b(J)` 0x19e3edc, `d(J)` 0x19e8154, `c(J)` 0x19e67e0, `a(J, J)` 0x19e7178, `a(I)` 0x19e5e24 |

### Trạng thái `com.mh.a.sqb.C`

Giả lập `a()`, `b()`, `d()` với C = 0…10 (`s/sqb_state.py`) [Đo-bin]:

| C | Ý nghĩa | `a()` đang tự động | `b()` tạm dừng | `d()` bận (trong trận) |
|---|---|---|---|---|
| 0 | tắt | 0 | 0 | 0 |
| 1 | đã gửi gói bắt đầu, chờ server | 1 | 0 | 0 |
| 2 | tìm quái | 1 | 0 | 0 |
| 3 | đang đi tới quái | 1 | 0 | 0 |
| 4 | tới nơi, thách đấu (bấm phím 95) | 1 | 0 | 0 |
| 5 | trận tự chơi vừa mở (chỉ một tick) | 1 | 0 | 1 |
| 6 | trong trận / chờ về bản đồ sau trận | 1 | 0 | 0 |
| 7 | chờ `N` ms rồi tìm quái lại | 1 | 0 | 0 |
| 9 | đã rời bản đồ mà không có trận tự chơi | 1 | 0 | 1 |
| 10 | chờ nhặt xong đồ trong tầm | 1 | 0 | 0 |
| 8 | tạm dừng | 1 | 1 | 0 |

Ba cột `a/b/d` là [Đo-bin]. Ý nghĩa từng trạng thái đọc từ hàm mỗi trạng thái gọi, ở
bản nháp `captures/evidence-auto-original/w/newsec.md` (không đưa vào đây: logic do bản làm lại tự viết) [Đo-bin].

### Bấm "Bắt đầu" (`sqa.j()` 0x27b12d4)

Giả lập `s/start_j7.py`, `s/start_j7b.py` [Đo-bin]:

1. `sqb.b()` (C = 8, tạm dừng): `sqb.resume()`, rồi `k()`. Đây là nút "Tiếp tục".
2. `sqb.a()` (đang chạy): không làm gì. Nút đang bị tắt nên không bấm được.
3. Danh sách quái đã chọn (`sqc.d`) rỗng: toast **"Hãy chọn ít nhất một loại quái."** (`com.g.o.sqr.a`).
4. Cấp nhân vật `sqin.f.M` nhỏ hơn `sqf.e()` (= `sqg.g`, cấp mở tự động do server gửi, mặc định 10, gói bắt được cũng là 10): toast
   **"Đạt cấp n để dùng tự động."**. Đúng bằng cấp thì qua (giả lập cấp 9 / 10 / 11).
5. Đã có số giờ (`sqf.b()`) mà `sqf.a(now)` ≤ 0: toast **"Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ."**. Còn 1 ms là qua.
   Chưa nhận `s2c/1276` nào thì client bỏ qua bước này, để server quyết.
6. Qua hết: `com.g.q.sqc.a(new sqg(this))`. Nếu bàn phím máy đang mở (ô % bình máu) thì đóng bàn phím trước
   (`closeTextInputField(false, callback)`), rồi mới chạy `sqg.run`.

`sqg.run` (0x2798624, `s/start_more.py`) [Đo-bin]:

- Ghi ô tích bình máu vào `sqc.g` và số % vào `sqc.h` (`sqa.a(String, 30)`), viết lại số vào ô.
- `sqb.a(sqc)` (bắt đầu, dưới đây).
- `o_()` = `hide(null)` (0x291f968): **cửa sổ đóng ngay, không có hiệu ứng**.

`sqb.a(sqc)` (0x19b58e4, `s/sqb_flow2.py`) [Đo-bin]:

- `D = sqc` (cài đặt đang chạy), `E = squd.d` (mã map), `F = squd.c` (khu).
- `sqlr.a(E, sqc.d())`: lưu chuỗi cài đặt vào prefs **theo mã map**. Mở cửa sổ khi chưa chạy thì đọc lại bằng `sqlr.f(map)` →
  `sqc.a(String)` (`sqa.a(Stage)` 0x279dbec). Đang chạy thì cửa sổ hiện `sqb.e()`, tức cài đặt đang dùng.
- Xoá bảng `H`, `M = false`, `O = 0`, `Q = null`; `C = 1`.
- Gửi **`c2s/1276`: `u8 1; i16 n; i32 mã loại quái × n; u8 cờ`** (`sqd.a(int[], int)`, giả lập `s/sqb_state.py`). `cờ` = `sqc.a()`
  (0x19d1ee0, `s/sqc_a.py`) = bit 0 khi đã chọn kỹ năng tự dùng (`f ≠ −1`), bit 1 khi bật bình máu. Ví dụ hai loại quái 101, 102, có kỹ
  năng, có bình: `01 0002 00000065 00000066 03`.

### Server trả `s2c/1276`

`com.f.sqab.run` (0x24a0bcc) gọi `sqb.a(sqe)` (0x19bb104), giả lập ở `s/reply_1276.py` và `s/sqe_ok.py` [Đo-bin]:

- Luôn lưu số giờ (`sqf.a(sqg)`). Nếu chuỗi `c` khác rỗng thì hiện toast `c`.
- `a == 1` (trả lời gói bắt đầu) khi C = 1: `sqe.a()` (= `b == 0`) và giờ đang chạy (`sqf.c()` = `sqg.a`) thì C = 2, bắt đầu tìm quái.
  Nếu không thì **C = 0**: tự động tắt, thanh HUD biến mất, chỉ còn toast (nếu server gửi chữ).
- Gói mà server tự gửi (giả lập với `a = 100`) khi đang chạy, nếu giờ không còn chạy: `sqb.j()`, dừng ngay, không gửi gì.

Bố cục `s2c/1276` (`sqd.a(sqm, long)` 0x19dd100), khớp gói bắt được ở `captures/bh2-2026-11-21/bh2.jsonl` (38 byte, mở cửa sổ khi còn 0
giờ) [Đo-bin + bắt gói]:

| Trường | Kiểu | Lưu vào | Gói bắt được |
|---|---|---|---|
| loại | u8 | `sqe.a` (0 trả lời mở cửa sổ, 1 trả lời bắt đầu, 2 trả lời dừng, 100: `sqd.a(int)` chỉ nhận 0, 1, 2, 100) | 0 |
| mã kết quả | u8 | `sqe.b` (0 = được) | 0 |
| lời báo | string (i32 dài + UTF-8) | `sqe.c` | rỗng |
| giờ đang chạy | u8 | `sqg.a` | 0 |
| còn lại | i64 ms, `max(0, …)` | `sqg.b` | 0 |
| đã dùng miễn phí hôm nay | i64 ms, `max(0, …)` | `sqg.c` | 0 |
| hạn miễn phí mỗi ngày | i64 ms, `max(0, …)` | `sqg.d` | 0 |
| nhịp tự chơi trong trận | i32, `max` | `sqg.e` ([G5](checklist/05-skill-select-logic.md#g-tự-chơi-trong-trận-commhsqmaq-0x12d4684)) | 2500 |
| ? | u8 | `sqg.f` (mặc định 5) | 127 |
| cấp mở tự động | i16, `max` | `sqg.g` | 10 |
| (giờ nhận gói) | không có trên dây | `sqg.h` = tham số `long` | |

Mở cửa sổ gửi `c2s/1276 [u8 0]` (`sqd.a()`), như [apk-1.1.1](apk-1.1.1.md) đã ghi.

### Hàng nút (`sqa.k()` 0x27b4104, gọi mỗi khung hình từ `act`)

Giả lập `s/k_row.py` [Đo-bin]:

| Trạng thái | Nút trái `w` | Nút phải `x` |
|---|---|---|
| Tắt (C = 0) | "Bắt đầu", bật, 130 × 40 | không có |
| Đang chạy | "Bắt đầu", **`setDisabled(true)`**, 130 × 40 | "Dừng" (`btn-red-bd-16`), 130 × 40, `padLeft(16)` |
| Tạm dừng | **"Tiếp tục"**, bật | "Dừng" |

- `w` luôn mang kiểu `blue-bd-2-16`, chỉ đổi chữ ("Bắt đầu" / "Tiếp tục") và cờ tắt.
- Bảng `y` chỉ dựng lại khi `z` (đang chạy) đổi.
- Hàng ở giữa cửa sổ, nên khi có hai nút: rộng 276, nút trái lùi 73 so với một nút. Theo ảnh p18 (nút một mình ở x 184,8), "Bắt đầu" ở
  khoảng 111,8 và "Dừng" ở 257,8 [Suy luận từ Đo-ảnh + Đo-bin].
- Cửa sổ chỉ đóng khi Bắt đầu thành công. Mở lại cửa sổ lúc đang chạy thì thấy hai nút này.

### Bấm "Dừng"

- Trên cửa sổ: `sqd.run` gọi `sqb.g()` rồi `k()`. Cửa sổ **không đóng**; hàng nút về một nút "Bắt đầu" [Đo-bin].
- `sqb.g()` (0x19b7d9c) [Đo-bin]: khi C ≠ 0, chạy `j()`: nhả phím, dừng đi đường (`com.mh.b.sqa.e()`), `G` (quái mục tiêu) = null,
  `Q` = null, C = 0. Nếu trước đó **không** tạm dừng thì gửi **`c2s/1276 [u8 2][u8 0]`**. Đang tạm dừng thì gói này đã gửi lúc tạm dừng.
- Dừng có lời báo `sqb.a(String)` (0x19b9a10): giống trên, nhưng gửi `[2][1]` và hiện toast lời báo. Dùng cho "Đã rời bản đồ, dừng tự
  động" và tham chiếu "Không vào được trận, đã dừng tự động" trong tick.

## Khi đang tự động

### Thanh HUD (`com.g.b.sqj`)

`com.mh.sqlf` tạo thanh khi dựng màn (`addActor` 0x112d0c8) và thêm vào nhóm HUD `sqlf.h`, cùng nhóm với nút trận `com.g.t.sqad`, trước
lớp toast `com.g.o.sqi`. Vì vậy thanh cũng hiện trong trận [Đo-bin]. Hằng của lớp: 30, 12, 20, 6, 54, 320, 52, 2. Trong nhánh màn ngang
không dùng 320 và 52.

**`act` (0x27bf4f8), mỗi khung hình**. Giả lập `s/bar_act2.py`, `s/bar_act3.py`, `s/bar_act4.py` [Đo-bin]:

- Thanh hiện khi `sqb.a()` (C ≠ 0), tắt ngay khi C = 0.
- Nếu `com.mh.a.sqa.c()` (tự chơi trong trận đang bật) và `sqb.d()` (trong trận): `m = "Tự động"`, `n = ""`.
- Nếu không: `m = ("Tạm dừng - còn " khi sqb.b(), không thì "Đang tự động - còn ") + sqf.d(sqf.a(now))`; `n = "Tiếp tục"` khi tạm dừng,
  `"Dừng"` khi không.
- Rộng: `o = rộng(m) + 44`; `w = o + 6` khi `n` rỗng, `w = o + rộng(n) + 20` khi có `n`. Rộng chữ đo bằng phông `sqey.t` (chelthmbd14,
  `com.a.sqd.a(String)`). Không giới hạn 320.
- Màn ngang: `setBounds(round((W − w)/2), H − 84, round(w), 30)` (y lên), tức đỉnh y-xuống = **54**, cao **30**, giữa ngang. Đã thử
  W = 1068 / 983, H = 500 / 560. Nhánh màn dọc (`sqo.g`) khác, game Android chạy màn ngang nên không ghi.

**Đếm giờ** (`sqf.d(J)` 0x19e8154, `s/sqf_timer.py`) [Đo-bin]:

- `H:MM:SS`: giờ không đệm số 0, phút và giây hai chữ số; giây làm tròn xuống; số âm thành `0:00:00`.
- Ví dụ: 3 723 000 ms → "1:02:03", 999 → "0:00:00", 36 000 000 → "10:00:00", 360 000 000 → "100:00:00".
- Còn lại `sqf.a(sqg, now)` (0x19e4a24) = `max(0, b − (now − h))` khi `sqg.a` (giờ đang chạy), = `b` khi không, với `h` là giờ máy lúc nhận
  gói.
- Chữ được dựng lại mỗi khung hình, nên số đổi đúng mỗi giây theo đồng hồ máy. Tạm dừng thì `sqg.a` do server đặt lại qua gói trả lời; client
  không tự ngừng đếm.

**`draw` (0x27c4774)**. Giả lập `s/bar_draw.py` (`np` = có nền), `s/bar_draw_lh.py` [Đo-bin]:

| Phần | Vẽ | Địa chỉ |
|---|---|---|
| Nền | 9 mảnh `com.mh.q.sql(sqh.bn = quest-tab-active, 20, 20, 9, 0)` vẽ nửa trên `(x, y + 15, w, 15)`, rồi lật quanh `y + 15` (`translate(0, y+15)`, `scale(1, −1)`, `translate(0, −(y+15))`) vẽ lần hai: một khối vàng cao 30 giống ô Khu ([02 #50](checklist/02-transition-hud.md)). Nếu `sql.a()` trả null thì vẽ `sqk.aA` (`ui/dim_overlay`, 9 mảnh lề 4) `(x, y, w, 30)` | 0x27c5ad8, 0x27c60e8, 0x27c5e28 |
| Vòng quay | `com.mh.q.sqj.b(batch, sqh.cn, khung, 8, x + 12, y + 5, 0)`; `sqh.cn = new sqc("auto_spin", …, 20, true)` (`unclassified/auto_spin.png` 320 × 40 = 8 khung 20 × 20, mũi tên tròn vàng). Đang chạy: khung `(sqfr.c / 2) % 8`, đổi một khung mỗi 2 tick. Tạm dừng: khung 0, màu batch alpha 0,5 | 0x27c7d88; `sqh` clinit 0x1da5cd4 |
| Chữ `m` | trắng (`Color.WHITE`), `sqey.t`, neo 8, ở `(x + 38, y + (30 + sqd.b())/2)` (chia nguyên; dòng 17 → y + 23, dòng 20 → y + 25) | 0x27c8e60 |
| Chữ `n` | `Color.GOLD` cho "Dừng", `Color.GREEN` cho "Tiếp tục", ở `(x + o + 6, như trên)`, neo 8; rồi đặt lại trắng | 0x27ca004 |

Ví dụ ở W 1068, H 500 với rộng chữ giả 7 đơn vị một ký tự: bounds (376, 416, 316, 30), vòng quay (388, 421), chữ (414, 439), "Dừng" ở 650.
Rộng thật phụ thuộc phông chelthmbd14; chưa có file phông để đo (Còn mở).

**Chạm thanh** (`sqk.clicked` 0x27bcc6c → `event.stop()` → `sqj.a(x)` 0x27bdf84, `s/bar_click.py`, `s/bar_click2.py`) [Đo-bin]:

- Bỏ qua khi `!sqb.a()` hoặc `sqb.d()` (đang trong trận).
- `n` không rỗng và `x ≥ o` (vùng chữ phải): tạm dừng thì `sqb.resume()`, không thì `sqb.g()` (Dừng, gói `[2][0]`).
- Còn lại (phần chữ trái, hoặc thanh "Tự động" không có nút): mở cửa sổ Tự động, `sqa.a().a(getStage() hoặc sqla.b().d())`.
- `sqj.a(Actor)` (0x27bd758) = actor là thanh hoặc nằm trong thanh: bộ nghe chạm bản đồ dùng hàm này để không coi chạm vào thanh là tự
  điều khiển.

#### Thanh HUD vẽ lại

Bản làm lại không dùng ảnh gốc của thanh (nền, vòng quay và chữ "Dừng" cùng màu vàng nên chìm vào nhau). Ảnh tự vẽ bằng
`design/ui-art/auto/draw.py`, màu trong `HudAutoBarSpec`:

| Phần | Bản làm lại |
|---|---|
| Nền | `ui/auto_bar`: kem, viền nâu |
| Vòng quay | `ui/auto_ring`: vòng loading cam 18 đơn vị, tâm (x + 19, y + 15), xoay đều 1,1 giây một vòng; tạm dừng thì đứng yên, mờ 0,5 |
| Chữ `m` | nâu, không viền, ở x + 34 |
| Chữ `n` | nằm trên nút nhỏ: cam cho "Dừng", "Dừng sau trận"; xanh lá cho "Tiếp tục", "Hủy" |

Chỗ đứng, rộng thanh (`o`, `w`) và vùng chạm giữ như gốc.

### Tạm dừng

- **Nguồn** [Đo-bin]: `com.mh.b.sqd`, một `InputAdapter` trên stage (giả lập `s/manual_input.py`).
  - `touchDown`: khi `sqb.a()`, `!sqb.b()`, `!sqb.d()`, và `stage.hit` không trúng thanh (`sqj.a`), thì gọi `sqb.h()`. Chạm vào chỗ trống
    cũng tính.
  - `keyDown`: phím bất kỳ, khi `sqb.a()` và `!sqb.d()`, cũng gọi `sqb.h()`.
  - Cả hai trả false, nên lần chạm hay phím đó vẫn đi tiếp tới HUD (nút, joystick) như thường.
  - Riêng khi đang tự tìm đường nhiệm vụ (`com.mh.b.sqa.a()`) và chạm không trúng bảng nhiệm vụ `sqlf.o`, thì `com.mh.b.sqa.g()` dừng
    tìm đường. Việc này không thuộc tự động.
- `sqb.h()` = `sqb.b("Tự động đã tạm dừng")` (0x19b899c, `s/sqb_flow2.py`): chỉ chạy khi C ∉ {0, 5, 8, 9}. Nhả phím đang giữ, dừng đi
  đường, `Q` = lời báo, **C = 8**, gửi **`c2s/1276 [u8 2][u8 0]`**. Trong hàm này không có toast. `Q` chỉ được đọc bởi getter `sqb.f()`
  0x19b5674 mà không ai gọi (đã xét cửa sổ, thanh HUD, bộ nghe chạm, `sqma`, `com.mh.a.sqa`, `com.f.sqab`, `sqnh`, `sqla`, `sqpv`): chữ
  "Tự động đã tạm dừng" **không hiện ở đâu**; người chơi chỉ thấy chữ của thanh HUD [Đo-bin, trong phạm vi đã quét, `srv/`].
- **Bản làm lại**: chạm ở mép dưới, trái, phải mà là cử chỉ của máy (vuốt về Home) thì không tạm dừng:
  [auto-power-saver](auto-power-saver.md#vuốt-home-không-tạm-dừng).
- **Trong trận không tạm dừng được** (C = 5, 9): chạm, phím và nút thanh đều bị bỏ qua.
- **Thanh khi tạm dừng**: "Tạm dừng - còn H:MM:SS", vòng quay đứng ở khung 0 với alpha 0,5, chữ "Tiếp tục" xanh. Cửa sổ có "Tiếp tục" và
  "Dừng".
- **Chạy tiếp** (`sqb.resume()` 0x19b7444): chỉ khi C = 8. Mã map hiện tại khác `E` thì `a("Đã rời bản đồ, dừng tự động")`. Nếu không thì
  `a(D)`: gửi lại gói bắt đầu với cài đặt cũ, C = 1, chờ server trả lời như lần đầu.
- **Đổi map hoặc đổi khu lúc đang chạy** (tick, C = 2 hay 6 với `squd.d ≠ E` hoặc `squd.c ≠ F`): `a("Đã rời bản đồ, dừng tự động")`,
  gói `[2][1]` và toast.
- Tick cũng tự đóng **hộp kết quả sau trận** "Thưởng" / "Điểm Phạt" (`com.mh.sqdn`, mã hộp **−241219** = `0xfffc51bd`, nạp ở 0x113496c
  `mov w3, 0x51bd; movk w3, 0xfffc, lsl 16`; trước đây ghi nhầm −240195): `sqlf.t()` 0x11342f8 = hộp đang mở, mở quá 1 500 ms
  (`com.mh.a.sqr`, hằng 1500) thì `sqlf.u()` 0x1134a50 đóng nó (`s/sqb_tick.py`, `srv/find_240195.py`) [Đo-bin]. Cùng mã ở nút "Đóng" 113
  (`sqlf.d(−1, 113)` → `C.e(−241219)` 0x114534c, [battle-ui](battle-ui.md#đóng-hộp-commhsqlfd-113)). `sqlf.u()` có chạy các bước sau
  đóng tay (nhiệm vụ, "Bạn nhận được", `c2s/31`) không thì chưa giả lập.

### HUD khác gì

- **Ngoài bản đồ** [Đo-bin, trong phạm vi đã quét]:
  - Trace mọi hàm của `com.g.t.sqag` (HUD chạm), `com.mh.sqcf` (điều khiển nhân vật), `com.g.t.sqct` (joystick), `com.g.c.sqa` (nút
    lệnh), `com.mh.sqir`, `com.mh.sqlf`: không hàm nào đọc `com.mh.a.sqb` hay `com.g.b.sqj`, trừ `sqlf.j` (gọi tick) và `sqlf.create`
    (tạo thanh). Nghĩa là joystick, nút chém và nút khác vẫn hiện như thường; không có dấu gì trên đầu nhân vật. Thứ duy nhất thêm vào là
    thanh.
  - Chạm hay bấm phím thì auto tạm dừng (mục trên). Khi tạm dừng hay dừng, `sqb.m()` nhả phím 95 nếu tự động đang giữ nó ([verify3](checklist/verify3-01-02-03-05.md)).
  - Giới hạn: bảng chuỗi lớp (`cs[n]`) của vài trace không giải được tên (`None`), nên chưa loại trừ hết.
- **Trong trận** (đã ghi ở [03 #33/#98](checklist/03-battle-board.md) và [battle-screen](battle-screen.md#nút-trong-trận-comgtsqad)):
  - Nút "Tự chơi" thay nút Kỹ năng khi `sqa.c()`.
  - Bấm "Tự chơi" thì `sqa.h()` gửi `c2s/1276 [2][2]`, gọi `sqb.i()` → `j()` (tắt tự động ngoài bản đồ, C = 0, thanh biến mất) và báo
    "Bạn tự đánh tiếp trận này.".
  - Thanh trong trận khi tự chơi còn bật: "[vòng quay] Tự động", rộng `rộng("Tự động") + 50`, không đếm giờ, không nút, chạm không làm gì.
  - Nếu `sqa.c()` sai mà vẫn trong trận (C = 5/9), thanh hiện đủ chữ và nút nhưng chạm bị bỏ qua.

### Đánh hộ

Phần thêm của bản làm lại (chủ game 16/12): đang đánh tay thì giao phần còn lại của **trận này** cho máy. Khác với Tự động ngoài bản đồ:
hết trận là thôi, không đi tìm quái, không bật, tắt hay đổi gì ở Tự động.

- **Nút "Đánh hộ"** (`battle_assist`, dựng bằng `design/ui-art/auto/battle_button.py`): có trong trận đánh quái của mình, lúc đang đánh tay.
  Trận với người và lúc xem thì không. Ngang: ô trên cùng của cột, trên Kỹ năng (`BattleLayoutSpec.Buttons.BottomWithAssist`: nút đầu dưới
  khung máu, chữ nút cuối trên dòng FPS). Dọc: ô đầu hàng, ba nút gốc lùi một ô vào chỗ nút Chat (trận đánh quái ẩn nút Chat).
- Bấm thì `WorldAuto.AssistBattle` lấy cài đặt đánh (bình, chưởng) đã lưu của bản đồ, cả lựa chọn [Thông minh / Farm nhanh](auto-fight-levels.md#luyện-ngục-farm-nhanh) ở trận tính giờ, `BattleFlow.StartAutoThisBattle` cho máy đánh từ
  lượt này, kể cả trận đã bấm "Tự chơi". Ô Kỹ năng thành "Tự chơi"; bấm nó thì về đánh tay, tự động ngoài bản đồ giữ nguyên.
- Máy đang đánh hộ thì thanh tự động hiện vòng loading và "Đang đánh hộ, hết trận sẽ dừng", không có nút (dừng bằng "Tự chơi"); tự động
  ngoài bản đồ đang tạm dừng thì chữ này tạm thay "Tạm dừng | Tiếp tục".
- **Máy đánh thì khoá bàn cờ** (chủ game 29/12, cả trận vào bằng Tự động lẫn Đánh hộ): chạm, vuốt không chọn, không tráo viên
  (`BattleFlow.AcceptsTouch` = `AcceptsInput && !AutoActive`, `BoardView.CanTouch`); bật Đánh hộ giữa lượt thì bỏ ô đang chọn. Muốn đi tay
  thì bấm "Tự chơi" trước. Nút Túi đồ vẫn bấm được. Game gốc không ghi chuyện này trong tài liệu REA.
- Có ở mọi trận quái, kể cả boss bản đồ, ải phỉ tướng và boss thế giới (trận tính giờ).
- Không gửi gói nào, server không phải sửa và ghi trận này là trận tay. Trận tính giờ (Luyện Ngục, boss thế giới) không có lượt quái xen
  giữa nên máy đi đều khoảng 3,56 s mỗi nước, dễ rơi vào luật "đều như máy" (độ lệch dưới 25 ms ở từ 10 trận): mỗi nước chờ thêm
  ngẫu nhiên tới 0,4 s (`BattleFlowSpec.Auto.AssistSpreadMs`), cả khi bấm Tiếp tục giữa trận. Tự động ngoài bản đồ giữ nhịp cố định.
- Thiếu cấp hay hết giờ tự động: báo lời, vẫn đánh tay.

### Tiếp tục giữa trận

Bản làm lại (16/12): tự động đang tạm dừng, người chơi vào trận quái đánh tay rồi bấm "Tiếp tục" trên thanh. Trước đó thanh gửi gói bắt
đầu, server từ chối vì đang đánh (`handlers/auto.rs`, `IN_FIGHT`) và tự động tắt luôn. Nay `WorldAuto.JoinBattle` → `AutoFarmController.JoinBattle`
đặt C = 5, máy đánh nốt trận; nhặt đồ xong (`AfterBattleDone`) mới gửi gói bắt đầu. Đã sang bản đồ khác mà ở đó chưa chọn quái: chỉ đánh nốt
trận này, có lời báo. Trận với người và lúc xem thì ẩn thanh khi tạm dừng.

Mock `hud-auto-battle-off`, `hud-auto-battle-assisting`, `hud-auto-battle-paused`; `hud-auto-battle-assist`, `hud-auto-battle-resume` đi hết vòng bản đồ → trận → bản đồ.

### Hết giờ

- Cửa sổ mỗi khung hình (`act` 0x27b648c, `s/window_act.py`) [Đo-bin]:
  - Dòng một: "Giờ tự động còn: H:MM:SS" (`sqf.c`); chưa nhận `s2c/1276` thì "Giờ tự động còn: ...".
  - Dòng hai: `sqf.a(đã dùng, hạn)` (0x19e7178) = "Miễn phí hôm nay: H:MM:SS / H:MM:SS (đặt lại lúc 0:00)" khi hạn miễn phí > 0, không thì
    "Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng."; chưa có số thì rỗng.
  - "Đạt cấp n để dùng tự động." **không bao giờ** nằm ở dòng hai, chỉ hiện bằng toast khi bấm Bắt đầu (sửa ý ở hud-windows).
  - "Đã dùng" = `sqf.b(now)` = `c + (now − h)` khi giờ đang chạy, = `c` khi không.
- Hết giờ trước khi bắt đầu: Bắt đầu báo "Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ." và không gửi gì.
- Hết giờ lúc đang chạy: thanh đếm tới "0:00:00" rồi đứng ở đó (giá trị bị kẹp ở 0). Client không có lệnh tự dừng khi về 0 trong các hàm đã
  giả lập. Việc tắt đến từ `s2c/1276` với giờ không còn chạy: `sqb.j()`, C = 0, thanh tắt ở khung sau (không có hiệu ứng), toast lời báo nếu
  server gửi kèm [Đo-bin cho phía client; server có gửi đúng lúc hết giờ không là Suy luận].

## Khác với bản làm lại

Bản làm lại (03/12): `Core/AutoFarm/AutoFarmController.cs` (`sqb`), `Core/AutoFarm/AutoClock.cs` (`sqf` + `sqg`), `Core/AutoFarm/AutoSettings.cs`
(`sqc`), `Core/AutoFarm/AutoSeek.cs`, `Core/AutoFarm/AutoMessages.cs`, `Core/AutoFarm/RemoteAuto.cs`, `Runtime/UI/Screens/World/Hud/AutoBar.cs`
(`sqj`), `Runtime/UI/Screens/World/Hud/Windows/AutoWindow.cs` (`sqa`), `Runtime/UI/Screens/World/WorldScreen.Auto.cs`, nguồn giả
`Dev/MockAuto.cs`; server [game-server/docs/rules/auto.md](../../game-server/docs/rules/auto.md). Mock `hud-auto-running`,
`hud-auto-paused`, `hud-auto-battle`, `hud-auto-window-running`, `hud-auto-window-paused`, `hud-auto-window-free`.

| # | Phần | Game gốc | Bản làm lại | Khớp? |
|---|---|---|---|---|
| 1 | Bấm Bắt đầu | kiểm tạm dừng → đang chạy → chưa chọn quái → cấp (`s2c/1276`) → hết giờ; gửi `c2s/1276 [1]…`; đóng cửa sổ | `MapAutoFarm.StartPressed` cùng thứ tự và chữ; qua hết thì lưu prefs theo bản đồ, `Begin` gửi gói, cửa sổ đóng; bàn phím máy không cần đóng trước (Unity) | ✅ |
| 2 | Hàng nút | tắt: một nút "Bắt đầu"; chạy: "Bắt đầu" bị tắt + "Dừng" đỏ (cách 16); tạm dừng: "Tiếp tục" + "Dừng"; dựng lại mỗi khung hình | `AutoWindow.Row()` mỗi khung hình; hai nút ở (112, 400) và (258, 400) (`HudAutoSpec.StartPair`, `StopPair`); nút tắt dùng `btn_blue_disabled` | ✅ (ảnh nút tắt của `blue-bd-2-16` chưa so) |
| 3 | Dừng | `c2s/1276 [2][0]`, cửa sổ ở lại, về một nút | `MapAutoFarm.UserStop`; cửa sổ ở lại | ✅ |
| 4 | Hai dòng trạng thái | dựng lại mỗi khung hình từ `s2c/1276`; dòng hai H:MM:SS / H:MM:SS khi có hạn miễn phí; chưa có số thì "..." và dòng hai rỗng | `AutoClock.Line1`, `Line2` mỗi khung hình | ✅ |
| 5 | Thanh HUD `sqj` | có (mục trên) | `AutoBar`: giữa ngang, đỉnh 54, cao 30, rộng theo chữ (`o = rộng(m) + 44`), ảnh và màu tự vẽ ([Thanh HUD vẽ lại](#thanh-hud-vẽ-lại)); cũng hiện trong trận (`BattleScreen`) | ✅ (rộng chữ đo bằng `chelthm.fnt` như GlyphLayout từ 03/12, U12) |
| 6 | Tạm dừng khi chạm, bấm phím; chạy tiếp; dừng khi đổi map, khu | có | `WorldScreen.AutoFrame` (chạm không trúng thanh, phím, cần ảo, ngoài trận) → `Pause`; `Resume`; `CheckPlace` ở C = 2, 6 | ✅ |
| 7 | Gói `c2s/1276` `[0]`, `[1]…`, `[2][0]`, `[2][1]`, `[2][2]`; `s2c/1276` | có | Auto 210 / AutoStatus 210, bố cục riêng của bản làm lại (str u16, giờ u64; bỏ `sqg.e`, `sqg.f`) | ✅ (bố cục khác, nghĩa như gốc) |
| 8 | Lưu cài đặt | prefs theo mã map khi Bắt đầu; mở cửa sổ đọc lại | `HudPrefs.AutoSettings(map)`; chuỗi riêng (`AutoSettings.Write`), chuỗi `sqc.d()` của gốc chưa đọc | ✅ (định dạng chuỗi khác) |
| 9 | Vào trận khi tự động | trận bật tự chơi | `WorldScreen.EnterBattle` đặt `BattleStart.AutoFight` khi đang tìm quái hay đã chém (C = 2, 4); tạm dừng hay đang chờ server thì trận đánh tay; nước đi bằng `AutoAi` của bản làm lại ([auto-fight-levels](auto-fight-levels.md)) | ✅ |
| 10 | Mục "TỰ ĐỘNG" trong Cài đặt | 1.1.2 có (y 531, khối `com.g.b.sql` như cửa sổ Tự động: lời chú, "Tự nhặt rương", "Tự sửa đồ" và 7 ô món) | bỏ theo ý người dùng (04/12), rồi 10/12 chủ game đổi: mục **NHẶT ĐỒ** ở chỗ đó (y 531) chỉ có "Tự nhặt rương rơi trong tầm sau trận" (mặc định **bật**) và năm ô loại đồ (Nguyên liệu tách khỏi Đồ từ 16/12; mờ khi tắt ô đầu), từ 17/12 ô Đồ có mục con lọc trang bị (đồ nam, đồ nữ, bốn phẩm chất; thu lại khi bỏ ô Đồ); nhặt sau **mọi** trận của mình, đánh tay lẫn tự động. "Tự sửa đồ" và 7 ô món vẫn ở cửa sổ Tự động (mục "Sửa đồ"). Các dòng từ ÂM THANH dời xuống 33 (`HudSettingsSpec.PickShift` = `PickBlock` 246 − 213), thu mục con thì dời lên 72 | ❌ (cố ý) |

### Cửa sổ và thanh: phần giao diện còn khác

So 03/12 `AutoWindow.cs`, `HudAutoSpec.cs`, `AutoBar.cs`, `HudState.Auto.cs`, `AutoSettings.cs`, `WorldScreen.Auto.cs` với binary
(bằng chứng `captures/evidence-auto-original/ui/`: `sqs_clinit.out`, `pieces_click.out`, `pieces_commit.out`, `layout.out`, `fontw.out`).
Vị trí và cỡ phần dưới cửa sổ (tiêu đề thứ tự quân y 422, chú thích 442, hàng quân 477, dòng trạng thái 539, ba nút y 561 rộng
100/100/110 cao 36, ô hàng 4-5 y 603, chú thích 637, ô tim 674, chữ dừng 714, nhặt 742/762/797, sửa 833, bảy ô từ 869 bước 36, cột x 24, 103,
179, 302), chữ của mọi ô, hàng nút, dải kỹ năng, mặt nạ sửa mặc định 127 và "Tự sửa" mặc định tắt đã **khớp** [Đo-bin]. Phần còn khác:

| # | Phần | Game gốc [Đo-bin] | Bản làm lại | Địa chỉ |
|---|---|---|---|---|
| U1 | Thứ tự quân mặc định | `sqs.h` = 0 Thanh kiếm, 1 Trái tim, 2 Âm dương, 3 Trái đào, **5 Ngôi sao, 4 Giọt nước**, 70 Thỏi vàng: hạng 5 là Ngôi sao, hạng 6 là Giọt nước | `AutoSettings.PieceOrder = {0,1,2,3,4,5,6}` (4 = Giọt nước, 5 = Ngôi sao): hạng 5 Giọt nước, hạng 6 Ngôi sao. Phải là `{0,1,2,3,5,4,6}`; "Mặc định" và phép thử "đang dùng thứ tự mặc định" cũng so với dãy này | `sqs` clinit 0x1a2120c |
| U2 | Chạm một quân | `f = (f == i) ? −1 : i`: chạm lại quân đang chọn thì bỏ chọn (mất khung chọn, dòng trạng thái về mặc định/tự đặt) | `chosen = k` luôn chọn, không bỏ chọn được | `com.g.b.sqt` 0x27d6644 |
| U3 | "< Trước" / "Sau >" khi chưa chọn quân | toast "Chạm vào một quân trước." | im lặng (`if (chosen < 0) return`) | `com.g.b.squ` 0x27d77fc |
| U4 | Dòng "Đang dùng thứ tự mặc định." | chỉ khi thứ tự = `h` **và** cả hai ô "Ưu tiên ăn hàng 4, 5" và "HP thấp thì ưu tiên ăn tim" đang tích (`sqs.b()`); tích / bỏ một ô thì lưu và vẽ lại dòng này | chỉ so thứ tự; bỏ tích một ô vẫn ghi "mặc định", ô tích không vẽ lại dòng | `sqp.c()` 0x27db9ec, `sqs.b()` 0x1a181f4, `sqp.b()` 0x27db294 |
| U5 | Nút "Mặc định" | `sqs.reset()`: thứ tự = `h`, **tích lại cả hai ô** (`k = l = true`), bỏ chọn, lưu | chỉ đặt lại thứ tự; hai ô giữ nguyên (ảnh ô cũng không đổi) | `com.g.b.sqq` 0x27d2024, `sqs.reset()` 0x1a1771c |
| U6 | Ô số % máu: gõ | bộ lọc chỉ nhận 0–9, `setMaxLength(3)` | `CharacterValidation.Integer` (nhận cả dấu "−"); giới hạn 3 ký tự đã khớp (`PercentMax`) | `com.g.b.sqb.acceptChar` 0x27948b8 |
| U7 | Ô số % máu: lúc Bắt đầu | trim; rỗng → 30; còn lại `parseInt` rồi kẹp 1..100 (0 → 1, 250 → 100, "007" → 7) và **viết số đã kẹp lại vào ô** | `onEndEdit`: số hợp lệ thì nhận nguyên, không kẹp; rỗng thì giữ số cũ; ô không được viết lại | `sqa.a(String, 30)` 0x27b33b4, `sqc.a(int)` 0x19d1b64 |
| U8 | "Tự nhặt rương rơi trong tầm" mặc định | **tắt** (`auto_pick` chưa có = tắt) | `AutoPickChest = true` | `sqlr.n()` 0x12aa8f8 |
| U9 | Bảy ô sửa khi "Tự sửa" tắt | mỗi `CheckBox` (cả ô lẫn chữ) `Touchable.disabled` và alpha 0,35: mờ cả chữ, bấm không được | chỉ `b.color` alpha của ảnh ô; chữ không mờ; ô và chữ vẫn bấm đổi được mặt nạ | `sql.b()` 0x27cefd0 |
| U10 | Danh sách quái: thứ tự dòng | thứ tự gặp trong `sqjl.g`, **không sắp** | sắp theo cấp rồi theo tên (`MobChoices`) | `sqa.i()` 0x27a9fcc, nguồn 0x27aab28 |
| U11 | Nhớ các ô | thứ tự quân + hai ô (`auto_piece_priority`) chung mọi bản đồ, lưu **ngay mỗi lần đổi**; `auto_pick`, `auto_repair`, `auto_repair_slots` lưu mỗi lần tích | thứ tự quân nằm trong chuỗi theo bản đồ, chỉ lưu khi Bắt đầu; hai ô thứ tự quân, nhặt, sửa, ô sửa chỉ ở bộ nhớ (mất khi mở lại game) | `sqs.a(sqs)` 0x1a1fbac, `sqlr.m(Z)` 0x12ab40c, `sqlr.n(Z)` 0x12ac4c8, `sqlr.e(I)` 0x12ad258 |
| U12 | Thanh HUD: rộng và x | rộng = `(int)` rộng GlyphLayout (cắt, `fcvtzs` 0x25670dc), x = `round((W − rộng) / 2)` (làm tròn nửa lên) | `Mathf.Round` cho rộng chữ (nửa về chẵn) và x = `W/2 − Round(rộng/2)`: lệch được 1 px | `twelvelord.sqg.b` 0x25650ac |

**Đã sửa trong bản làm lại (03/12, cả 12 dòng):**

- U1: `AutoPlaySpec.DefaultPieceOrder` = {0,1,2,3,5,4,6}, mặc định của `AutoSettings` (`AutoPieces.Default()`) và `AutoPlayConfig`.
- U2–U5: `AutoPieces.Tap`, `Move`, `IsDefault`, `Reset`, `State`; `AutoWindow.PieceOrder` gọi chúng, toast
  `Window.PickPieceFirst`, hai ô là `BoundCheckBox` nên "Mặc định" tích lại được, tích / bỏ thì vẽ lại dòng trạng thái.
- U6–U7: ô % `onValidateInput` = `AutoPieces.PotionChar`; `PressStart` đọc `AutoPieces.PotionPct` và chỉ khi bắt đầu được (sau
  các bước kiểm, như `sqg.run`) mới ghi `AutoPotionPct` và viết số lại vào ô. Bỏ `onEndEdit`.
- U8, U11: `HudState.Auto.PickChest`, `AutoRepair`, `AutoRepairMask` đọc, ghi thẳng `HudPrefs.AutoPick` (`auto_pick`, "on"/"off", mặc
  định tắt), `AutoRepair` (`auto_repair`), `AutoRepairSlots` (`auto_repair_slots`, mặc định 127); thứ tự quân và hai ô lưu chung mọi
  bản đồ ở `auto_piece_priority` (`AutoPieces.Write` = `o=…;e=…;h=…` như `sqs.d()`, mã quân 0…6 của bản làm lại), lưu mỗi lần đổi,
  nạp lúc gắn tự động (`AttachAuto`) và mỗi lần mở cửa sổ (đè thứ tự trong chuỗi theo bản đồ cũ). Cửa sổ Cài đặt dùng chung các giá trị
  này nên cũng lưu; ô sửa của cửa sổ Cài đặt chưa áp U9 (binary mới đọc cho `com.g.b.sql` của cửa sổ Tự động).
  Đọc `auto_piece_priority`: từng khoá riêng như `ui/prefs2.out` (khoá thiếu giữ mặc định, `o` hỏng thì thứ tự mặc định); giả lập chưa
  cho thấy `o` đúng được áp vào mảng (kết quả in ra vẫn `h`), bản làm lại áp khi đúng là hoán vị 0…6 [Suy luận].
- U9: `BoundCheck.Enable` đặt alpha 0,35 cho cả ảnh ô lẫn chữ và tắt `raycastTarget` của cả hai.
- U10: `WorldScreen.MobChoices` bỏ sắp.
- U12: `AutoBar.Layout`: `(int)` rộng theo `BmFontWidth` (đọc `chelthm.fnt` qua `HudArt.headingMetrics`, cùng cách tính với
  `ui/fontw.py`), `x = floor((W − w)/2 + 0,5)`; chưa có tệp phông (bộ ảnh khởi động) thì đo bằng phông Unity rồi cắt.
- Test: `Tests/EditMode/AutoWindowTests.cs`.

Rộng thanh tính từ `chelthm.fnt` (cùng md5 với APK, `games/Assets/GameAssets/fonts/msdf/chelthm.fnt.bytes`; `ui/fontw.out`) ở W = 1068
[Đo-bin]: "Đang tự động - còn 1:02:03" + "Dừng" rộng 274, x 397; "Tạm dừng - còn 0:59:59" + "Tiếp tục" rộng 269, x 400; "Tự động" (trong trận)
rộng 102, x 483. Chữ số không cùng bề rộng nên thanh có thể đổi 1 px khi đồng hồ chạy; game gốc cũng vậy.

`sqb.Q` ("Tự động đã tạm dừng") không bao giờ hiện: getter `sqb.f()` 0x19b5674 không có nơi gọi [Đo-bin]; bản làm lại không hiện là đúng.

### Mặc định của bản làm lại (game gốc chưa đọc tới)

Những phần dưới đây là [project đặt], số ở `AutoFarmSpec.Loop`; đọc được nhánh tương ứng của tick `sqb.a(sqir)` thì thay:

- **Chọn quái**: con gần nhất (|dx| + |dy| tới chân nhân vật) trong các loại đã chọn, đang hiện, không ai đánh; giữ con đang nhắm khi còn
  hợp lệ. Không có con nào thì đứng chờ (không dừng). Chuỗi "Không thấy quái đã chọn" của binary chưa biết dùng lúc nào nên chưa hiện.
- **Đi tới quái** (sửa 05/12, người dùng báo "chạy một lúc lại giật giật rồi mới chém", "không theo kịp quái"): `AutoSeek`.
  - Cùng nền với quái (thử trên bản sao: giữ trái hay phải là hộp chém chạm hộp quái, suốt đường chỉ đứng hay chạy, không rơi, không
    bị chặn) thì **giữ thẳng hướng về quái mỗi tick**, quái đi đâu theo đó, không tìm đường.
  - Khác nền thì dùng bộ tìm đường cũ của remake (`AutoSeekSearch`, [quest-pathfind](quest-pathfind.md#bộ-tìm-đường-của-remake)) tới chỗ
    hộp chém (hướng đang quay) chạm hộp quái. Đường tìm được bỏ các tick chờ đứng giữa các thao tác (chạy liền một mạch) nếu thử trên bản
    sao vẫn tới đích. Đi đủ 25 tick thì tìm lại, nhưng chỉ ở chỗ đã đứng yên và không giữ phím (không nhả phím giữa đường).
  - Đi hết đường mà chưa tới tầm chỉ tính **hỏng** khi chưa tới chỗ quái đứng lúc tìm (quái đi chỗ khác thì tìm lại, không tính); hỏng 3
    lần, hay quá 30 s (`Loop.SeekTicksMax` 750 tick) với một con thì bỏ con đó 10 s.
  - Tới tầm là **chém ngay** (người dùng 05/12: bỏ đứng chờ 0,5 s đã chốt 04/12) như nút chém (một lần thách đấu mỗi nhát, server kiểm
    làn). Đi bộ không chờ.
  - Tới tầm mà chém chưa được (đang nhảy, chém dở) thì đếm tick chém hỏng, tối đa 750 tick, riêng với giờ đi tới (`AutoSeek.SwingFailed`,
    sửa 12/12; đếm chung thì đuổi lâu rồi một lần chém hỏng lúc vừa đáp là bỏ con ngay trước mặt): trước đó
    `InRange` trả trước khi đếm nên có thể đứng mãi trước một con. Nhát chém của tự động **không bao giờ** đi `MapView.TargetAct`, kể cả
    NPC chọn tay (trước 12/12 NPC chọn tay làm tự động gửi TalkNpc mỗi tick khi gần, hay kéo nhân vật về phía NPC khi xa). Test
    `AutoFarmTests.Seek_gives_up_when_the_swing_keeps_failing_in_range`, `NpcAttackTests.Auto_fight_swing_ignores_a_hand_picked_npc_near_or_far`.
  - Đo 05/12 trên M1–M10 (8 quái tự đi, 4000 tick mỗi bản đồ, `MobSpeedScale` 0,75): trước sửa tới 515 con, bỏ 18, đứng yên 20% số tick
    đi tìm; sau sửa tới 702 con, bỏ 0, đứng yên 13%. Phần đứng yên còn lại là tick đầu khi bắt đầu chạy và lúc bám thang (vật lý
    `PlatformBody`).
<a id="đeo-cánh"></a>
- **Đeo cánh** (sửa 06/12, người dùng báo "đeo cánh ko tìm tự động được"). Thân đeo cánh không rơi, nên đi thẳng (`ChaseStep`) và bộ tìm
  cũ không đưa xuống được: trước sửa chỉ tới 43/90 con, đa số đứng im giữa trời rồi bỏ quái.
  - Giờ thử trên bản sao **bay thẳng** về quái (`FlyChaseStep`). Trục ngang giữ tới khi hộp chém chồng hộp quái theo chiều ngang, trục
    dọc tới khi chồng theo chiều dọc. Chỉ giữ xuống trên nền thì xuyên nền như người chơi.
  - Tới tầm thì giữ bit của tick đầu, mỗi tick thử lại, quái đi đâu theo đó.
  - Không bay thẳng được (tường chặn) thì theo đường BAY của `PathPlanner`
    ([quest-pathfind](quest-pathfind.md#bay-khi-đeo-cánh)) tới hộp quái như tìm đường nhiệm vụ.
  - Không cánh mà bộ tìm cũ hỏng một lần thì cũng chuyển sang `PathPlanner` (`AutoSeek.PlannedTick`).
  - Sửa 06/12 dùng chung với tìm đường nhiệm vụ ([quest-pathfind](quest-pathfind.md#thử-mọi-bước-nhiệm-vụ)): bộ đi theo nhảy sớm khi
    cú nhảy thử từ chỗ đang đứng đáp đúng khoá (nhận `KeyFeed` của thân thật); đeo cánh mà đi hỏng thì bỏ đồ thị đã giữ, tìm lại từ thân thật.
  - Đo 06/12 (6 bản đồ × 15 cặp điểm ngẫu nhiên):
    - Đeo cánh: 43/90 → 90/90.
    - Không cánh: 83 → 85/90. Phần bỏ còn lại là quái ở tận đầu kia bản đồ, quá 30 s.
  - Thời gian: tick nặng nhất khi đeo cánh phải tìm đường là ~110 ms trên Mac (lần tìm đầu trên bản đồ). Bay thẳng thì dưới 1 ms.
  - Test: `AutoFarmTests.Winged_seek_flies_down_to_a_mob_on_the_floor`, `Winged_fly_mask_stops_holding_an_axis_once_the_swing_box_covers_it`.
- **Thách đấu không thành trận** (hộp VS huỷ: server từ chối, hết giờ chờ): bỏ con đó 10 s, về tìm quái; 3 lần liền (vào được một trận
  thì đếm lại) thì dừng với "Không vào được trận, đã dừng tự động" (chuỗi có trong tick, điều kiện chưa đọc).
- **Chém trượt** (nhát chém hết mà không trúng con nào, quái vừa đi khỏi tầm; 04/12): về tìm quái, **không** tính là thách đấu hỏng
  (`MapAutoFarm.SwingMissed`). Trước đó trượt cũng đếm, ba lần trượt liền là dừng hẳn tự động, mà Online quái tự đi nên trượt thường gặp.
  Trượt 3 lần liền cùng một con thì bỏ con đó 10 s.
- <a id="nhát-chém-tự-động"></a>**Nhát chém trúng con nào** (sửa 07/12, người dùng báo "set auto con Độc Hoa nhưng vẫn chém vào con
  Dê", hai con đi sát nhau). Khi đó nhát chém lấy con **đầu mảng** chạm hộp chém
  ([06-map-mobs](events/06-map-mobs.md#một-lần-thách-đấu-mỗi-nhát-chém)), nên quái khác đi sát mà đứng trước trong mảng là bị chém
  nhầm. Nhát chém của tự động (`MapView.Attack(prefer, accepts)` → `MapAttack.Target(box, mobs, prefer, accepts)`) lấy con đang nhắm
  nếu nó chạm hộp, không thì con đầu mảng chạm hộp **thuộc loại đã chọn** (đang hiện, không ai đánh, không bị bỏ qua); chỉ quái loại
  khác chạm hộp thì là chém trượt. Nút chém của người chơi từ 14/12 cũng lấy con đang chọn trước, không thì con đầu mảng (mọi loại). Test:
  `AttackTests.Auto_swing_hits_the_chosen_mob_not_the_first_one_in_the_box`.
- **Sau trận** (C = 6): hộp kết quả tự đóng sau 1,5 s (tick gốc đóng hộp phần thưởng `com.mh.sqdn` mã −241219 sau 1,5 s). Từ lúc ra trận
  đã nhặt rương ([tự nhặt sau trận](map-entities.md#tự-nhặt-sau-trận)); tự động chờ nhặt xong, kể cả chờ server trả lời tối đa 1,5 s
  (`Loop.PickWaitMs`), rồi **chờ 0,5 s** (`Loop.SeekDelayMs`) mới về tìm quái.
- **Tự sửa đồ hỏng trước khi đánh** (29/12, chủ game chọn; trước đó và ở game gốc là sau trận, nên trận đầu vẫn đánh với đồ hỏng): mỗi lần đi tìm
  quái, kể cả ngay sau Bắt đầu và Tiếp tục, món đang mặc đã hết độ bền ở các ô đã tích thì gửi gói Repair (tốn Búa như sửa tay) và đứng chờ sửa
  xong mới đi, tối đa 3 s (`Loop.RepairWaitMs`). Mỗi món xin một lần cho tới trận sau. Thiếu búa thì vẫn xin để server báo, nhưng đi đánh luôn
  không chờ. Đã bấm "Dừng sau trận" thì sửa luôn sau trận đó rồi dừng. Nhẫn Luyện Ngục bỏ qua vì server không cho sửa; Offline không sửa. Code: `WorldAuto.TickRepair`, test ở `WorldRingTests`.
- <a id="tự-đổi-nhẫn-luyện-ngục"></a>**Tự đổi nhẫn Luyện Ngục** (16/12, chủ game chọn): ô "Tự đổi nhẫn Luyện Ngục khi hỏng" trong mục
  "Luyện Ngục", mặc định tắt (prefs `auto_ring`). Chọn nhẫn ở `AutoRing`, gửi và chờ ở `WorldRing`; không có gói mới.
  - **Khi nào**: đang ở Luyện Ngục (M18–M23), nhẫn đang đeo là nhẫn Luyện Ngục đủ tầng cho chỗ đó và đã hết độ bền
    ([luật nhẫn](../../game-server/docs/rules/luyen-nguc.md)). Kiểm trước khi đi tìm quái, và ngay trước gói bắt đầu (Bắt đầu, Tiếp tục,
    nối lại) vì server từ chối gói đó khi nhẫn hỏng. Đeo nhẫn thường, hay không đeo nhẫn, thì không đổi.
  - **Nhẫn nào**: chỉ nhẫn **cùng tầng** với nhẫn đang đeo, còn độ bền; nhẫn đã khoá trước, rồi nhẫn mòn hơn. Nhẫn chưa khoá chỉ dùng khi
    tích "Dùng cả nhẫn chưa khóa" (prefs `auto_ring_unlocked`, mặc định tắt), vì đeo vào là khoá, không bán được nữa.
  - **Dừng có lời**: hết nhẫn cùng tầng, chỉ còn nhẫn chưa khoá, hay xin đổi mà 15 s (`Loop.RingWaitMs`) chưa thấy nhẫn mới (quá 5 s, `Loop.RingProbeMs`, thì thử kết nối còn sống không; chết thì nối lại rồi chạy tiếp, không dừng). Chỉ xin một lần:
    nhẫn cũ vào đúng ô túi của nhẫn mới, nên xin lại lúc túi của client còn cũ là đeo lại nhẫn hỏng. Lúc Bắt đầu mà hết nhẫn thì server từ
    chối bằng câu của nó.
  - Test: `WorldRingTests`, `AutoWindowTests.Ring_swap_boxes_start_off_say_same_tier_only_and_are_saved`.
- **Loại đồ nhặt** (04/12, người dùng chốt; 10/12 sang Cài đặt › NHẶT ĐỒ): năm ô dưới "Tự nhặt": Đồ một hàng (dưới là
  lọc trang bị), Nguyên liệu / Đá, Xu / Xu khóa (Nguyên liệu tách khỏi Đồ 16/12, chủ game chọn), mặc định tích cả năm, lưu prefs
  `auto_pick_kinds_2` (mặt nạ bit theo `AutoPickKind`). Máy chỉ có tệp cũ `auto_pick_kinds` (bốn loại) thì ô Nguyên liệu theo ô Đồ
  đã lưu (`AutoPickKinds.FromItemWithMaterial`). "Tự nhặt" (`auto_pick`) mặc định bật từ 10/12.
- **Lọc trang bị** (17/12, chủ game chọn; `AutoPickGear`): mục con lùi vào dưới ô Đồ, tích Đồ thì trượt ra, bỏ thì thu lại (0,18 s, như cửa sổ Tự động);
  chỉ lọc thêm trong ô Đồ, phải qua cả hai phần mới nhặt.
  - **Đồ nam / Đồ nữ** (prefs `auto_pick_genders`, bit 0 nam, bit 1 nữ, mặc định cả hai): nón, áo, giày của giới không tích thì bỏ; món dùng
    chung hai giới vẫn nhặt.
  - **Phẩm chất: Thường / Hiếm / Quý / Sử Thi** (prefs `auto_pick_qualities`, bit = số phẩm chất trên gói tin, mặc định cả bốn): chỉ lọc sáu loại có
    phẩm chất (nón, áo, vũ khí, nhẫn, giày, dây chuyền; `ItemSpec.Quality.Types`), trừ nhẫn Luyện Ngục: luôn nhặt, vì hầu hết
    rơi ở phẩm chất Thường. Cánh, thú, cải trang, danh hiệu, trứng, bùa, vé không có phẩm chất nên cũng luôn nhặt.
  - Không cần server: phẩm chất có sẵn trong GroundList / GroundAdd, giới tính theo bảng vật phẩm của client. Món bị bỏ vẫn nằm trên đất, tự bấm
    nhặt được.
- **Nhặt sau trận đánh tay** (10/12, chủ game chọn): cùng một bộ nhặt với trận tự động (`WorldPickup`), chỉ không đóng hộp kết quả, không
  sửa đồ.
- **Danh sách quái bỏ boss tên đỏ** (`MobChoices`, bản làm lại): chỉ bỏ quái `kind` 1 (tên đỏ); quái tên vàng (`kind` 2, Chỉ Huy Sơn Tặc M1)
  là quái thường nên có trong danh sách (trước 10/12 bỏ mọi `kind` khác 0, nên thiếu con này). Online, `kind` theo gói MobBosses
  (s2c 32) của server (`MapEntityLayer.KindOnline`): boss → 1 dù `MapEntities.json` không có tên đó, không phải boss → bỏ 1 (giữ 2);
  server cũ không gửi gói thì theo `MapEntities.json` (game-server/docs/rules/boss.md#cờ-boss-gửi-client). Danh sách đối chiếu
  10/12 (world.toml): quái thường đủ ở mọi bản đồ; trước gói này 7 boss mới lọt vào danh sách (M6, M7, M8, M11–M13, M17, M24, M30, M31).
- **Loại đồ khi nhặt** (`AutoPickKinds.Of`, theo mã món rơi): 40 Xu và 42 Lượng → Xu, 41 Xu khóa, 411–422 → Đá,
  592–615 (Da, Quặng, Gỗ, Linh Thạch) và 9, 10, 13, 14, 18–21 (Kim Thạch, Huyết Thạch, Lông Vũ, Vuốt Quỷ, Linh Châu, Băng Tâm) →
  Nguyên liệu (`ItemKinds.IsMaterial`), còn lại → Đồ (trang bị, thuốc, trứng, bùa, vé…). Thêm nguyên liệu mới ngoài 592–615 thì
  thêm mã vào `ItemSpec.OtherMaterials`.
- **Thua N trận thì dừng** (04/12, người dùng chốt): ô "Thua [10] trận thì dừng (0 là không dừng)" ở đầu cửa sổ, lưu cùng cài đặt của
  bản đồ (phần thứ bảy của `AutoSettings.Write`; chuỗi cũ sáu phần đọc ra 10). Đếm **tổng** trận thua trong một lần chạy
  (`AutoFarmController.Losses`, `LeftBattle(won, now)`): bấm Bắt đầu thì về 0, tạm dừng rồi Tiếp tục vẫn giữ. Đủ N thì dừng có lời
  "Đã thua N trận, dừng tự động" (gói dừng `[2][1]`).
- **Không giới hạn giờ** (04/12, người dùng chốt; server `[auto].unlimited`): AutoStatus gửi còn lại = u64 tối đa
  (`AutoFarmSpec.UnlimitedLeftMs`), `AutoClock.Unlimited`. Thanh HUD chỉ ghi "Đang tự động" / "Tạm dừng" (không giờ còn lại), cửa sổ
  ẩn hai dòng giờ (cả "Mua thêm giờ…" / "Miễn phí hôm nay…"), Bắt đầu không báo hết giờ. Không ghi chữ "miễn phí" ở đâu (người dùng
  dặn); tiêu đề "Nhặt rương, sửa đồ (miễn phí)" của 1.2.0 bỏ phần "(miễn phí)".
- **Gói server tự gửi lúc đang tạm dừng** (dùng Bùa): giữ tạm dừng; game gốc dừng mọi gói tự gửi có giờ không chạy.
- **Server**: giờ miễn phí, thứ tự trừ, lời từ chối, lúc tự gửi: [game-server/docs/rules/auto.md](../../game-server/docs/rules/auto.md).
- **Hết giờ Offline**: nguồn giả không tự gửi gói, thanh đứng 0:00:00 như lúc chờ server.

## Bản 1.2.0 (ảnh máy 03/12)

Game 1.2.0 (`captures/apk-1.2.0-vc10`) vẽ lại cửa sổ Tự động; phần chạy (Bắt đầu, Dừng, gói `1276`, tick) không đổi. Ảnh máy ở
`captures/auto-original-2026-12-03/`: `window-1-top`, `window-2-skills-pieces`, `window-3-checks`, `window-4-bottom`,
`window-5-mob-list`, `window-paused-buttons`, `window-after-stop`, `world-hud`, `running-bar-map`, `paused-bar-map`, `running-battle`,
`running-next-challenge`, `running-between-battles`, `battle-start-full-bar`, `result-box-win`, `after-stop-result-box-stays`.

Đổi tên lớp 1.1.2 → 1.2.0: `com.g.b.sqp` → `sqs` (khối thứ tự quân), `sql` → `sqo` (khối nhặt / sửa), lớp kiểu chữ mới `com.g.b.sql`;
`com.mh.a.sqs` → `sqt` (thứ tự quân và các ô), `sqf` → `sqg` (giờ), `sqjl` → `sqjn`, `sqey` → `sqez`.

### Bản 1.2.0: cửa sổ Tự động

**Khác 1.1.2** [Đo-bin hàm dựng Java `sqa()`, `sqs`, `sqo`; Đo-ảnh]:

- Dòng giờ xanh lá đậm (`sql.c`, chelthm16 màu `Palette.Green`); dòng hai và "Chỉ tự dừng khi hết giờ tự động." là gợi ý xám, và dòng dừng
  **lên đầu cửa sổ** (1.1.2 ở gần cuối).
- Mỗi mục có tiêu đề nâu đậm có gạch dưới (`sql.a(String, 460)` 0x28e7df0: Label chelthm18 `A0520C`, gạch `E2C38A` rộng 460 cao 2,
  `padTop(3)`) rồi một dòng gợi ý xám (`sql.b`: regular14 `6B7280`, tự xuống dòng): "Quái đánh", "Kỹ năng và bình máu", "Thứ tự ưu tiên
  ăn quân", "Nhặt rương, sửa đồ (miễn phí)". Màu là `new Color(int)` trong clinit `sql` 0x28eb6b0 (`Palette.Auto`).
- Ô tích kiểu `sql.d` (bản sao CheckBox "default", chữ chelthm16 `0b1b59`, ảnh cách chữ 6): mọi dòng quái, "Dùng bình máu khi HP dưới",
  ba ô thứ tự quân, hai ô nhặt / sửa. Bảy ô sửa đồ và số thứ tự quân giữ kiểu "default" chelthm14.
- Ô tích dải kỹ năng: `com.g.sqe.a(CheckBox, 24)` 0x27a45c8 đặt ảnh 24, `padTop(4)` dưới icon 42, giữa cột, cột bước 52
  (1.1.2: đo ảnh 17).
- **Ô mới** "Ăn hàng 4, 5 trước khi dùng kỹ năng" kèm lời chú "Kỹ năng đủ nội lực mà có nước được thêm lượt thì đi nước đó trước, dùng
  kỹ năng ở lượt thêm." (`sqs` / `sqt.m`): mặc định tắt; `reset()` đặt `k = l = true, m = false`; "Đang dùng thứ tự mặc định." cần thêm
  `!m`; chuỗi lưu thêm `;s=0/1`. **Bản làm lại chỉ lưu giá trị** (`HudState.Auto.Rows45BeforeSkill`, `AutoPieces.Write/Read` khoá `s`),
  chưa có logic đánh nào đọc nó.
- Danh sách quái: code `i()` 0x28c1514 giống hệt 1.1.2 (thứ tự `sqjn.g`, **không sắp**), chỉ đổi sang dòng `sql.d`. Ảnh window-5 thấy
  xếp theo cấp là do thứ tự server gửi; bản làm lại giữ U10.
- Dòng "Miễn phí hôm nay: a / b (đặt lại lúc 0:00)" vẫn còn trong `com.mh.a.sqg` 1.2.0: là hành vi gốc (khi server gửi hạn miễn phí),
  không phải phần thêm.

**Bảng vị trí** (y trong cột 460 của ScrollPane, mỗi hàng `padTop` rồi cao hàng; cao Label = cap − 2·descent làm tròn lên: chelthm18
20, chelthm16 18, chelthm14 16, regular14 15 / 30 cho 1 / 2 dòng; mọi số khớp ảnh, gạch tiêu đề khớp từng điểm ảnh ở window-1, window-2):

| Phần | padTop | y | Ghi chú |
|---|---|---|---|
| Dòng giờ / dòng hai / dòng dừng | 10 / 2 / 2 | 10 / 30 / 47 | |
| "Quái đánh" (gạch ở 99) / gợi ý | 14 / 4 | 76 / 105 | |
| Khung danh sách quái 460 × 180 | 4 | 124 | nền `unclassified/bg-2` (ảnh nét cao của `panel_list`), cắt trong 14 trên, dưới; dòng `sql.d` 32 bước 34, x 20, y 16 |
| "Kỹ năng và bình máu" / gợi ý / dải 70 / chú thích | 14 / 4 / 4 / 2 | 318 / 347 / 366 / 438 | |
| Hàng bình máu (cao 36): ô tích, ô số 64 × 36, "%" | 6 | 459 | ô số x 251 (32 + 6 + rộng chữ 205,7 + 8), nền `khung-12`, số cỡ 18 |
| "Thứ tự ưu tiên ăn quân" / lời dẫn 2 dòng / hàng quân 60 / trạng thái | 14 / 4 / 4 / 2 | 509 / 538 / 572 / 634 | |
| Ba nút 36 cao (x 0, 108, 216; rộng 100, 100, 110) | 6 | 655 | chữ cỡ 16 |
| Ô hàng 4, 5 / chú / ô tim / ô mới / chú | 10 / 2 / 10 / 10 / 2 | 701 / 735 / 775 / 817 / 851 | lời chú thụt 36 |
| "Nhặt rương, sửa đồ (miễn phí)" / gợi ý / nhặt / sửa / ô sửa hàng 1, 2 | 14 / 4 / 4 / 4 / 4 | 895 / 924 / 943 / 979 / 1015, 1051 | cột x 24, 103, 179, 302 |
| Hết cột | | 1087 | vùng cuộn 348, nút Bắt đầu 130 × 40 ở (185, 400) |

**Đo trên ảnh** [Đo-ảnh], không có số trong code đã đọc:

- Ảnh ô tích trên máy là ô xanh bo góc 64 điểm vẽ 32 (ô thấy 26, dấu tích xanh lá vượt góc trên phải), đúng `unclassified/checkbox-0/1`,
  không phải ô viền sẫm 24 điểm `ui/x1/checkbox_off/on` (đã bỏ khỏi bản làm lại 14/12). `assets/x1/ui/checkbox_*.dat` của APK
  1.2.0 (336 / 704 byte) chưa giải mã được bằng hai khoá AES đã biết, nên chưa chắc tên tệp; cửa sổ này dùng `HudAutoSpec.CheckOn/Off`.
- Bảy ô sửa khi "Tự sửa" tắt: ảnh ô đúng alpha 0,35 (điểm đậm nhất 161, 184, 166 cả hai bên), chữ đậm nhất 217 trên nền 245 = mực
  `0b1b59` ở alpha 0,1225 = 0,35²: chữ mờ hai lần.
- Dòng quái: ô thấy ở x 704 điểm ảnh khi ô bình máu (x 0) ở 661, nên x = 20 (trước 18); khung cắt dòng thứ năm ở 166 = 180 − 14.
- Chữ nút cỡ 16 (`blue-bd-2-16`, `btn-red-bd-16`): rộng chữ trên máy bằng 0,94…0,96 bản cỡ 17 cũ.
- Ô %: viền `05 5b ab`, ruột `e7 f2 fe` khớp từng điểm ảnh `khung-12` (ô chat trong trận); số cao 28 điểm ảnh (cỡ 18).
- Chữ Unity đặt nét thấp hơn MSDF của scene2d: `HudAutoSpec.TextDy` dời lên 1,4…3 (đo trên ảnh, không phải số của game). Chữ dài của
  Unity hẹp hơn máy 2…3 %.

**Phần thêm của bản làm lại**: "Bản đồ này không có quái thường." nằm ngang một dòng; game gốc xếp dọc từng ký tự (lỗi Label wrap của
bản gốc trong ô rộng 0, ảnh window-1).

Bố cục trên là của 1.2.0 (bản làm lại khớp từ 727beecd, mock so ảnh khi đó: `hud-auto-skills`, `hud-auto-checks`, …). Từ 04/12 cửa sổ
cố ý khác ở vài chỗ theo người dùng: [Cửa sổ Tự động theo ý người dùng](#cửa-sổ-tự-động-theo-ý-người-dùng).

### Cửa sổ Tự động theo ý người dùng

Từ 04/12 (người dùng chốt) cửa sổ của bản làm lại **cố ý khác 1.2.0** ở các điểm dưới; kiểu dáng giữ như 1.2.0 (tiêu đề nâu có gạch, gợi
ý xám, ô tích `checkbox-0/1` 32, chữ chelthm16 đậm, ô % `khung-12`, nút cỡ 16). Phần đầu (giờ, "Mua thêm giờ…" / "Miễn phí hôm
nay…"), mục nhặt / sửa và hàng nút (Bắt đầu / Tiếp tục / Dừng) không đổi, trừ các điểm ghi ở bảng.

| Phần | 1.2.0 | Bản làm lại |
|---|---|---|
| Thứ tự mục | Giờ → Quái đánh → Kỹ năng và bình máu → Thứ tự ưu tiên ăn quân → Nhặt rương, sửa đồ | Giờ → Quái đánh → **Chưởng tự đánh dùng** (06/12) → **Bình máu, mana** → **Luyện Ngục** → Sửa đồ |
| Dải kỹ năng | icon + ô tích, chọn 1 | bỏ khỏi cửa sổ 04/12 (tự đánh tự cân mọi kỹ năng đã học); **đưa lại 06/12** thành mục "Chưởng ưu tiên": đủ nội lực thì dùng, chưa đủ thì để dành ([auto-fight-levels](auto-fight-levels.md#luật-của-người-chơi)) |
| Thứ tự ăn quân | 7 quân có số hạng, dòng trạng thái, "< Trước" / "Sau >" / "Mặc định", ba ô "Ưu tiên ăn hàng 4, 5…", "HP thấp thì ưu tiên ăn tim", "Ăn hàng 4, 5 trước khi dùng kỹ năng" + lời chú | **bỏ khỏi cửa sổ**; dữ liệu và prefs (`AutoPieces`, `HudState.Auto.PieceOrder`, `AutoRows45…`, `auto_piece_priority`) giữ nguyên, chỉ không hiện |
| Mức tự đánh | không có | không có chỗ chọn, luôn là Thông minh (04/12–16/12 từng có Thường / Thông minh; [auto-fight-levels](auto-fight-levels.md#một-mức-thông-minh)) |
| Bình | một hàng "Dùng bình máu khi HP dưới [30]%" | mục "Bình máu, mana": "Dùng bình máu khi máu dưới [50]%" (gốc 30; vẫn là `AutoPlay.Settings.Potion` / `PotionPct`) và **"Dùng bình mana khi mana dưới [30]%"** mới; hai ô số thẳng cột ở x 284, cùng luật (chỉ 0–9, rỗng → 50 ở ô máu, 30 ở ô mana, kẹp 1…100, viết lại lúc Bắt đầu). Tích ô máu hay ô mana thì ngay dưới nó trượt ra hàng **"Số bình mỗi trận: tối thiểu [1] tối đa [3]"** (tối thiểu từ 0, tối đa từ 1 và không dưới tối thiểu, rỗng → 1 và 3). Dưới đó là mục **"Luyện Ngục"**: Thông minh hay Farm nhanh ([luật](auto-fight-levels.md#luyện-ngục-farm-nhanh)) |
| Dòng "Chỉ tự dừng khi hết giờ tự động." | có | thay bằng hàng **"Thua [ô] trận thì dừng (0 là không dừng)"** (padTop 10, cao 36, ô số như ô %) |
| Hai dòng giờ | luôn có | ẩn khi giờ không giới hạn; hàng thua lên đầu |
| Tự sửa đồ hỏng | sau trận, "Tự sửa đồ hỏng sau trận" | trước mỗi trận, "Tự sửa đồ hỏng trước khi đánh" ([Khi đang tự động](#khi-đang-tự-động)) |
| Ô sửa đồ | 7 ô luôn hiện, mờ 0,35 khi "Tự sửa" tắt (U9) | **ẩn hẳn** khi "Tự sửa" tắt; tích thì trượt xuống, bỏ thì thu lên (0,18 s, chậm dần cuối, `HudAutoSpec.SlideSeconds`), các hàng dưới dời theo |
| Đổi nhẫn Luyện Ngục | không có | trong mục "Luyện Ngục", dưới lựa chọn Thông minh / Farm nhanh (mục cuối chỉ còn "Sửa đồ"): ô "Tự đổi nhẫn Luyện Ngục khi hỏng" + lời chú "Chỉ đổi sang nhẫn Luyện Ngục cùng cấp có trong túi."; tích thì trượt ra ô "Dùng cả nhẫn chưa khóa" ([luật](#tự-đổi-nhẫn-luyện-ngục)) |
| Loại đồ nhặt | không có | năm ô ở Cài đặt › NHẶT ĐỒ: **Đồ** (mục con: Đồ nam / Đồ nữ, bốn ô phẩm chất trang bị), **Nguyên liệu / Đá**, **Xu / Xu khóa** |
| Dòng quái | ô tích + "Tên (Lv.N)", bước 34, dòng thứ năm bị cắt | [ô tích][icon hệ][hình quái][Tên (Lv.N)], bước 40, cả dòng là một nút; mọi phần cùng đường giữa dọc; khung 180 vừa đúng 4 dòng với lề trên, dưới bằng nhau 12, không dòng nào cắt nửa lúc đứng yên; ít hơn 4 dòng thì khối dòng nằm giữa khung; nhiều hơn thì cuộn, cuộn hết dòng cuối cũng cách đáy 12 |
| Số loại quái | tích được nhiều loại | **chỉ một loại** (chủ game 09/12): chạm một dòng thì bỏ các dòng khác, chạm lại dòng đang chọn thì bỏ chọn (`AutoState.PickMob`); cài đặt cũ lưu nhiều loại thì mở cửa sổ chỉ giữ loại đầu tiên còn trên bản đồ (`WorldScreen.MobChoices`); lời chú "chọn một loại để đánh" |
| Tiếp tục khi tạm dừng | `sqb.resume()` gửi lại cài đặt cũ, bỏ qua mọi kiểm | nút Tiếp tục **của cửa sổ** lấy cài đặt đang hiện (đổi được quái, % bình, số trận thua), chỉ kiểm đã chọn quái, rồi đóng cửa sổ; giữ số trận và số thua (`AutoFarmController.ResumeWith`, chủ game 09/12). Giới hạn thua mới đã chạm thì dừng ngay. Đã sang bản đồ khác thì cửa sổ hiện cài đặt đã lưu của bản đồ đó, Tiếp tục kiểm cấp và giờ rồi chạy lần mới (đếm thua lại từ 0). Chữ Tiếp tục trên thanh HUD vẫn chạy tiếp với cài đặt cũ (sang bản đồ khác thì dừng, báo rời bản đồ) |

**Bình mana**: `HudState.Auto.MpPotion` / `AutoMpPotionPct` đọc ghi `HudPrefs.AutoMpPotion` (`auto_mp_potion`, "on"/"off", mặc định
tắt, lưu mỗi lần tích) và `HudPrefs.AutoMpPct` (`auto_mp_pct`, mặc định 30, lưu lúc bấm Bắt đầu cùng số bình mỗi trận `auto_hp_min`, `auto_hp_max`, `auto_mp_min`, `auto_mp_max`), đồng thời đưa vào
`AutoPlay.Settings.MpPotion` / `MpPotionPct`. Từ 04/12 tự đánh dùng bình nội lực theo `best_action` khi ô bật và nội lực dưới ngưỡng
([auto-fight-levels](auto-fight-levels.md#chọn-hành-động)).

**Dòng quái** (`AutoWindow.MobRow`, `HudAutoSpec.MobRow`): icon hệ là ô `element >> 1` của `unclassified/elementsicon` (lửa, sét, nước) như
nhãn quái trên bản đồ (`MobLabel.ElementIcon`); hình quái là bước đầu của động tác 0 tấm đi (`sprite + 1`, `MapEntityArt`; thiếu tấm
thì tấm cục theo hệ `MobLabel.BlobSheet`) như hộp VS, thu vừa ô 48 × 36 theo khung bao các mảnh, giữ tỉ lệ, giữa ngang và dọc. Hệ và tấm
lấy từ loại quái trên bản đồ (`WorldScreen.MobChoices` điền `AutoMob.Element`, `AutoMob.Sprite`). Ô tích dời lên 1 vì ô thấy của
`checkbox-0` ở 8…60 / 64.

Mock: `hud-auto` (không có quái), `hud-auto-mobs` (năm quái Lạc Cốc M5 từ `MapEntities.json`: Hổ Vằn lửa, Báo Đốm sét, Voi Mập nước,
Tiểu Yêu Dê, Heo Tím sét), `hud-auto-skill` (Chưởng tự đánh dùng, Bình máu, mana), `hud-auto-mana` (đã tích bình mana, hiện số bình), `hud-auto-bottom` (nhặt, sửa), `hud-auto-mobs-paused`,
`hud-auto-mobs-stopped`, `hud-auto-bottom-open` (đã tích sửa và đổi nhẫn: bảy ô sửa, ô nhẫn chưa khoá; các ô loại đồ ở Cài đặt, mock `hud-settings-pickup`), `hud-auto-unlimited` (không có dòng
giờ). Cột chia khối (`AutoSection`): mỗi khối là một `Clip` (RectMask2D bật khi đang trượt) chứa `Inner` giữ toạ độ cột lúc dựng; khối ẩn
cao 0 và tắt. Mở cửa sổ khi đã tích thì khối mở sẵn, không trượt; đồng hồ game đứng (mock) thì trượt tới cuối ngay. Test: `AutoWindowTests.Window_has_potions_and_repair_but_no_level_or_pieces`,
`Window_rows_follow_the_custom_layout`, `Mob_rows_show_element_image_and_name_and_toggle_anywhere`, `Few_mob_rows_sit_centred_in_the_panel`,
`Mana_potion_prefs_round_trip_and_default_to_30`, `Sliding_open_or_shut_ends_where_a_freshly_opened_window_puts_every_row`,
`Slide_eases_out_and_snaps_when_the_clock_is_frozen`, `Unlimited_time_hides_the_clock_rows_and_the_buy_line`; `AutoFarmTests`
`Unlimited_time_has_no_clock_and_never_runs_out`, `Losing_the_set_number_of_battles_stops_the_run`,
`Settings_keep_the_loss_limit_and_old_strings_default_to_ten`, `Pick_kinds_split_drops_into_items_stones_xu_and_locked_xu`.

#### Cửa sổ Tự động: còn làm

04/12 người dùng chốt: làm giao diện trước, rồi cùng ngày cho port `best_action` của bot Rust (hai mức Thường / Thông minh; 16/12 bỏ Thường).

- [x] **Bình mana**: `AutoPlayConfig.MpPotion` / `MpPotionPct`, `AutoAi.Potions`, `best_action` cân bình nội lực; số bình tối thiểu, tối đa mỗi trận do người chơi đặt ([luật](auto-fight-levels.md#luật-của-người-chơi)).
- [x] **Kỹ năng khi đã bỏ dải chọn**: `AutoAi.Decide` cân mọi kỹ năng đã học đủ nội lực (`AutoActions.Best`), không còn đọc `cfg.Skill`.
- [x] **Thứ tự ăn quân và ba ô** (`AutoPieceOrder`, `AutoRows45`, `AutoHeartWhenLow`, `AutoRows45BeforeSkill`) không hiện: người dùng
  chốt 04/12 không cần, `best_action` tự chọn nước đi; thứ tự quân giữ mặc định, chỉ để `AutoActions.Best` phân hạng.
- [x] **Chú thích "Nhặt rương, sửa đồ"** (từ 29/12 ghi "Kiểm tra trước mỗi trận tự động.", vì sửa đồ chuyển sang trước trận): lúc đó nhặt và sửa chỉ chạy sau mỗi trận tự động (`WorldScreen.AfterBattle`), nên chú thích ghi
  "Làm sau mỗi trận tự động. Đổi là có hiệu lực ngay." (bỏ "không tốn thêm giờ" khi tự động không tính giờ, 04/12; trước ghi "không cần bấm Bắt đầu", dễ hiểu là
  không bật tự động cũng nhặt).


### Bản 1.2.0: thanh HUD và trong trận

Thanh `sqj` không đổi (U12 đã khớp). Ảnh 1.2.0 thấy rõ viền đen của chữ: phông `sqez.t` là chelthmbd14 có viền, nên `AutoBar` vẽ chữ trái
và nút với `HudFontSpec.Outline` đen. Mock `hud-auto-running`, `hud-auto-paused`, `hud-auto-battle` so `running-bar-map`,
`paused-bar-map`, `running-battle`: khớp (chỉ khác số giờ giả). Bấm "Dừng" trên thanh: thanh tắt, không có toast, như bản làm lại
(`MapAutoFarm.UserStop`). Hộp kết quả sau khi dừng vẫn ở lại (`after-stop-result-box-stays`), cũng như bản làm lại.

### Bản 1.2.0: icon Tự động trên HUD

Hàng sự kiện trên phải có ô thứ năm "Tự động" khi `com.mh.a.sqh = 1` (`s2c/1209`); máy chủ thật gửi 1 (ảnh `world-hud`). Bản làm lại
luôn có tự động (Online lẫn Offline) nên `WorldScreen.AttachAuto` đặt `HudState.Frame.QuickRowFull = true`.

Màn bản đồ dùng lại giữa các lần đăng nhập, nên vào nhân vật khác phải dựng HUD mới **trước** khi gắn các phần (`WorldScreen.OwnHud`, gọi
đầu `OnShow`). Tới 16/12 HUD mới chỉ dựng lúc có bản đồ, nên đăng xuất rồi vào nhân vật khác là mất ô "Tự động".

## Còn mở

Tĩnh (đọc tiếp được trong binary):

- Ý nghĩa `sqg.f` (u8, gói bắt được 127, mặc định 5).
- Nhánh còn lại của tick `a(sqir)`: đi tìm quái, thách đấu, chuỗi "Không thấy quái đã chọn", "Không vào được trận…", có nhánh tự dừng khi
  `sqf.a(now)` về 0 hay không. Giả lập dừng sớm vì thiếu đối tượng.

Cần game chạy ([measure-todo GD22](measure-todo.md#giao-diện-hud-và-cửa-sổ); GD23 xong 03/12):

- Server làm gì với `c2s/1276 [1]…` khi hết giờ, khi chưa đủ cấp (mã `b`, lời báo `c`); có tự gửi `s2c/1276` khi hết giờ hay khi qua 0:00;
  Bùa Tự Động cộng vào `b` thế nào.
- Tên thật của ảnh ô tích 1.2.0 (`assets/x1/ui/checkbox_*.dat` chưa giải mã; bản làm lại dùng `checkbox-0/1` theo ảnh).
- Vì sao chữ ô sửa mờ 0,35² (đo ảnh): chưa đọc `sql.b()` của 1.2.0 tới chỗ đặt màu chữ.
