# Kho đồ: hiển thị và cách dùng vật phẩm

Đọc tĩnh ngày 30/11 trên game 1.1.2 (`captures/apk-1.1.2-vc9`: jadx + `lib/libgdx-flashds.so`), không dùng máy. Công cụ: `.claude/skills/mock-ui/scripts/jni/trace.sh` (chuỗi gọi JNI của một hàm native), `strref.py table` (bảng chuỗi của lớp), `r2 pdg` qua `scratchpad/bin/dec.sh`. Địa chỉ là địa chỉ trong `libgdx-flashds.so`.

Nhãn: **[Code]** đọc từ binary; **[Đo]** số đo đã có ở tài liệu khác (dẫn nguồn); **Còn mở**: chưa đọc được, ghi ở [Còn mở](#còn-mở).

Phần đã có ở chỗ khác, không chép lại: lưới túi, ô 48, ổ khoá, "+N", số lượng, viền động ([hud-windows: Ô vật phẩm](hud-windows.md#ô-vật-phẩm-bản-thân-túi-đồ)); khung, chữ, màu của bảng "Chi tiết vật phẩm" ([hud-windows: Bảng vật phẩm](hud-windows.md#bảng-vật-phẩm-màu-theo-code)); phẩm chất do một phiên khác đọc. Gói tin chi tiết ở [12-skills-items](events/12-skills-items.md), [16-upgrade](events/16-upgrade.md), luật đập trứng ở [game-server/docs/rules/open.md](../../game-server/docs/rules/open.md).

## Các lớp

| Lớp | Việc | Nguồn |
|---|---|---|
| `com.g.e.sqca` | cửa sổ Bản thân (Dialog modal); tab, lưới túi, ô trang bị, nút Sắp xếp | jadx, `strref.py table com_g_e_sqca_1059::` |
| `com.g.t.sqck` + `com.g.t.sqcl` | lưới túi + `ClickListener` của nó | jadx; `sqcl.clicked` 0x377daa0 |
| `com.g.e.sqcl` | bảng "Chi tiết vật phẩm"; `a(Stage, món, sqcm vẽ, sqi nút)` | jadx |
| `com.g.a.sqe` | vẽ nội dung bảng (`a4` 0x26d997c) | trace |
| `com.g.l.sqi` | giao diện "bộ nút": `Array a()` (danh sách `com.g.h.sqd(mã, chữ)`), `a(int mã)` (bấm), `b()` | jadx |
| `com.g.l.sqe(món, nơi, ô)` | bộ nút của Bản thân: `a1` 0x3224238 (danh sách), `a2` 0x3228b84 (bấm) | trace + pdg |
| `com.g.l.sqa` | đập trứng / mở rương (`a(sqf, ô)` 0x321d238, `b(Stage, ô, Z)` 0x321fd50) | trace + pdg |
| `com.mh.i.sqa` / `sqb` / `sqc` | phí đập: kiểm tiền, chữ hỏi; bảng phí từ `s2c/1272` (`sqc.f7937a` = 1272) | jadx + pdg |
| `com.mh.sqnh` | dựng và gửi gói c2s (mã gói là hằng `mov w4` trong từng hàm) | quét cả lớp |
| `com.mh.s.sqf` / `com.mh.s.sqr` | một món (bản ghi) / mẫu món (bảng `it1`) | jadx |
| `com.mh.sqfr.b` 0xc8fd54 | đọc bảng `it1` vào `sqr` | trace |
| `com.g.e.sqam` | hộp hỏi, nút "OK" / "Hủy" (`strref.py table com_g_e_sqam_1013::`) | [Code] |
| `com.g.e.sqjk` + `sqjp` | hộp chờ "Vui lòng chờ..." (`sqjk.f3450b`), `sqjp.a(10)` + Runnable khi hết giờ | jadx |
| `com.g.o.sqr.a(String)` | toast | trace |

### Trường của mẫu món `sqr` (thứ tự đọc trong `com.mh.sqfr.b` 0xc8fd54) [Code]

`a` i32 mã; `b` chuỗi tên; `c` chuỗi mô tả; `d` u8 loại; `e` i32 icon; `f` i32 hình trên người; `h` u8; `i` i32 cấp mặc; `j` u8 giới tính; `k` i32 xếp chồng; một `e()Z` (bool, không thấy ghi vào trường); `l` i32 độ bền tối đa; `m` i32 số búa để sửa.

- So với `data/items.json`: `type` = `d`, `level` = `i`, `gender` = `j`, `stack` = `k`, `durability` = `l`, **`g` = `m` (số búa)**. Byte cao mà 13-drops-items gọi là `hệ` (i32) thật ra là `h` (u8) + 3 byte cao của `i`; số đọc ra không đổi vì các byte đó bằng 0.
- Hàm của `sqr` [Code, pdg]: `a()` = 0 ≤ `d` ≤ 9 (mặc được, 0x1ee9b80); `b()` = `k` ≥ 2 (xếp chồng, 0x1eea460); `c()` = `m` ≥ 1 (sửa được, 0x1eea804).
- Hàm của `sqf` [Code, pdg]: `b()` = `p.l` > 0 và `r` < `p.l` (đang mòn, 0x1e8d740); `c()` = `p.l` > 0 và `r` = 0 (hết độ bền, 0x1e8e120). `r` là độ bền hiện tại, `t` là cờ "chưa khoá" (ổ khoá vẽ khi `t` = false), `s` số lượng, `q` cấp cường hoá.

## 1. Ô túi: phần thêm

Thứ tự vẽ một ô (`com.mh.s.sqf.a`, 0x1e94760) đã có ở hud-windows. Đọc lại 30/11 cả chuỗi JNI của hàm này [Code]: hàm chỉ đọc `p.e` (icon), `q`, `o` (uuid, pha viền), `r`, `t`, `p.l`, `p.b()`, `s`. Vậy:

| Thứ | Có không | Nguồn |
|---|---|---|
| Tim vỡ `broken_heart` (`com.d.sqk.aL`, 14 × 12) | **chỉ khi `r` = 0 và `p.l` > 0**, tức hết độ bền. Góc trên-phải cách 3: (x + 48 − rộng − 3, y + 48 − 12 − 3). Vẽ sau viền động, trước ổ khoá; không tô màu, không đổi alpha (màu Batch hiện tại) | pdg `sqfcell` (dòng `if (r == 0)`, `if (0 < l)`), trace 0x1e955c0…0x1e96a50 |
| Dấu hết hạn theo thời gian | **không có.** Ô không đọc trường thời gian nào. Nhẫn Luyện Ngục (375, 402, 405, 408) hiện tim vỡ vì hết độ bền: chúng có `durability` 60–150 và `g` = 0 nên **không sửa được** (bảng ghi "Không thể sửa chữa", không có nút Sửa chữa, xem dưới). Server cũng báo "Cần Nhẫn Luyện Ngục 1 trở lên còn độ bền" ([19-luyen-nguc](events/19-luyen-nguc.md)) | trace ô; `items.json` |
| Dấu "mới", dấu đang mặc ở chỗ khác, lớp hồi chiêu, dấu bộ đồ, dấu hệ trên ô, tô màu khi quá cấp hay sai giới tính | không có | danh sách JNI đầy đủ của `sqf.a11` |
| Dấu chọn | 4 góc `slot-focus` trên ô đang chọn (`sqck.j`) | hud-windows "Dấu chọn ô" |
| Bóng kéo thả | không có: lưới chỉ có `ClickListener` | jadx `sqck`, `sqcl` |
| Số lượng | `sqw.b(s)` → `com.mh.s.squ.a(long)` (0x1ef1f6c), có cache theo số | pdg |

**Định dạng số lượng** (`squ.a`, hằng 10000 / 1000 / 1000000 / 1000000000, chuỗi "K", "Tr", "Tỷ", ".") [Code]:
- n < 10000: `Long.toString(n)` (vậy 1000–9999 in đủ, không dấu chấm);
- n ≥ 10000: đơn vị "Tỷ" khi n ≥ 1e9, "Tr" khi n ≥ 1e6, còn lại "K"; phần nguyên = n / chia; một chữ số lẻ = ((n − nguyên × chia) × 10) / chia (cắt, không làm tròn); lẻ > 0 thì `nguyên + "." + lẻ + đơn vị`, không thì `nguyên + đơn vị`. Ví dụ 12345 → "12.3K", 20000 → "20K", 1500000 → "1.5Tr".
- `sqw.a(q)` dùng chuỗi "+" (`strref.py table com_mh_s_sqw_634::`) cho "+N".

## 2. Tương tác

| Thao tác | Game làm gì | Nguồn |
|---|---|---|
| Chạm một ô túi | `sqcl.clicked`: bỏ qua nếu ScrollPane đang `isDragging`/`isPanning`/`isFlinging`; ô = `sqck.a(x, y)`; `sqck.b(ô)`: `j` = ô (dấu chọn), gọi `sqca.a(ô, 0)` → `sqca.c(0, ô)` chọn món (`r` = `sqca.a(K, J, false, ô)`) rồi `sqca.v()` mở bảng chi tiết ngay | trace 0x377daa0, `sqck.b18` 0x378a31c, `sqca.a28` 0x2a19884, `c30` 0x2a1a088, `v33` 0x2a1dd1c |
| Chạm ô trống, ô khoá | `sqca.a(Array, sqf[], Z, I)` (0x2a1c73c) trả null khi ô < 0 hay ≥ độ dài mảng, hay phần tử null; `v()` không mở gì. Chạm ô khoá không làm gì, **không có cách mở thêm ô ở cửa sổ này** | trace `ca_a31` (`tbnz w21, 0x1f`, `cmp; b.ge`) |
| Chạm ô trang bị | `sqca.c(1, ô)`: `q` = `sqp.a[ô]` (loại), món = món đang mặc loại đó. Riêng ô loại 7 (danh hiệu): gọi `com.g.r.sqi.a()` (mở Sổ danh hiệu) thay cho bảng chi tiết | `c30`, `v33` (`if (s98 == 7)` → `puVar11[0x43]` = "com.g.r.sqi") |
| Chạm hai lần, giữ lâu | không có xử lý riêng (ClickListener, không đọc `getTapCount`); chạm lần hai mở lại bảng | trace `sqcl.clicked` |
| Kéo thả | không có (không có DragAndDrop, lưới không có `touchDragged`) | jadx |
| Phím mũi tên | `sqca` có `InputListener.keyDown` (`com.g.e.sqch`); `sqck.e/f/g/h` dời `j` ±1 / ± số cột rồi `k()` cuộn cho thấy ô; `sqck.c(ô)` gọi `sqs.b(ô, 0)` (chỉ chọn, không mở bảng) | trace `ck_e20…h23`, `ck_k24`, `ck_c19` |
| Cuộn | ScrollPane `inventory-detail`; `k()` dùng `getVisualScrollY`, `getScrollHeight`, `getMaxY`, `setScrollY`, bước 50 | trace `ck_k24` |
| Nút dưới phải (`com.g.t.sqff`) | tab 0 (Trang bị): chữ "Sắp xếp"; tab 2 (Kỹ năng): chữ "Nâng cấp" (gọi `sqik.a()`); `sqca.c(tab)` đặt chữ và `setVisible` | trace `ca_c37`, `ca_w38` |
| Sắp xếp | `sqcg.a` → `sqca.w()` → (tab 0) `sqca.x()`: bỏ chọn (`q` = −1, `r` = null, `sqck.b()`), mở hộp chờ "Vui lòng chờ..." 10 với Runnable `com.g.e.sqcc` (hết giờ: toast "Máy chủ chưa phản hồi. Vui lòng thử lại!"), rồi `sqnh.o()` → `c2s/1257` rỗng (`sqnh.n` 0x1620240). Không hỏi lại, không sắp ở client | trace `sort_cb`, `ca_x39`, `sqcc_run`; quét `sqnh` |
| Chọn nhiều | không có ở Bản thân. Chỉ có ở cửa sổ Pháp sư: nút "Chọn nhiều" (`com.g.l.sqo`) | strref |
| Tab, bộ lọc túi | không có; túi là một lưới | jadx `sqca` |

## 3. Nút của bảng chi tiết theo loại

Bộ nút của Bản thân là `com.g.l.sqe(món, nơi, ô)`; `nơi` = `sqca.s` (0 túi, 1 trang bị), `ô` = `sqca.q` (ô túi, hay loại món với ô trang bị) [Code, `v33` → `new sqe(r, s, q)`]. Danh sách `a1` (0x3224238), theo thứ tự thêm [Code, pdg]:

| Nơi, loại món | Nút (trái → phải) |
|---|---|
| đang mặc (`nơi` ≠ 0), mọi loại | **Cởi ra**; thêm **Sửa chữa** khi `sqf.b()` và `sqr.c()` (đang mòn và `m` ≥ 1) |
| túi, loại 7 (danh hiệu) | **Sử dụng**, **Vứt bỏ** |
| túi, loại 0–6, 8, 9 (`sqr.a()`) | **Trang bị**; thêm **Sửa chữa** khi `sqf.b()` và `sqr.c()`; **Vứt bỏ** |
| túi, loại 29 (trứng, rương) | **Mở**, **Vứt bỏ** |
| túi, loại khác (10, 20–24, …) | **Sử dụng**, **Vứt bỏ** |

Mã nút (`com.g.h.sqd(mã, chữ)`): Mở 1111113, Sử dụng 1111115, Trang bị 1111124, Cởi ra 1111125, Sửa chữa 111115, Vứt bỏ 111118 (`com.g.l.sqe` hằng `f4417c…f4422h`). Không có nút Bán, Ghép, Tách, Khoá, Gửi, Đăng bán, Dùng nhiều trong bảng của Bản thân. Không có ô nhập số lượng ở đây.

Bộ nút ở cửa sổ khác dùng cùng bảng chi tiết [Code, `strref.py table`]:

| Bộ | Ở đâu | Nút, chữ |
|---|---|---|
| `com.g.l.sqk(món, ô)` | Gửi thư (`com.g.e.sqgf`), chọn món trong túi | "Chọn"; món khoá: toast "Vật phẩm không thể gửi!"; món xếp chồng: hỏi "Số lượng" |
| `com.g.l.sqj(món)` | Gửi thư, món đã đính | "Bỏ ra", "Gửi"; chưa chọn: "Chưa chọn vật phẩm để gửi!" |
| `com.g.l.sqm(món, chuỗi)` | `com.g.e.sqim` | "Nhận đồ", hỏi "Nhập mật khẩu" |
| `com.g.l.sqo(món, …)` | Pháp sư (`com.g.e.sqad`, `sqjf`) | "Chọn", "Chọn nhiều"; hỏi "Đặt " + tên + " vào lưới" |
| `com.g.l.sqq(món, …)` | Pháp sư | "Bỏ ra", "Bắt đầu"; thiếu: "Chưa đủ nguyên liệu. Vui lòng thử lại!" |

## 4. Dùng từng nút

Mọi nút trước tiên đóng bảng chi tiết (`com.g.sqa.O().a()`) [Code, `sqe.a2`]. Phân nhánh theo mã: bảng nhảy 13 mục ở 0x5ca782 cho 1111113…1111125, hai mã còn lại so trực tiếp.

| Nút | Client kiểm gì | Hỏi lại (chữ, nút) | Gói | Chờ, kết quả | Nguồn |
|---|---|---|---|---|---|
| **Sử dụng** | không | không | `c2s/84` (i32 ô túi) (`sqnh.k` 0x1635440) | không có hộp chờ; kết quả do server (`s2c/1256` chữ, `s2c/1187` túi; bình ngoài trận: "Vật phẩm không thể sử dụng!" [Đo P4]) | `sqe.a2` 0x3229870 |
| **Trang bị** | không kiểm cấp, giới tính ở client | chỉ khi món chưa khoá (`t` = true): "Sau khi sử dụng, " + tên + " sẽ bị khóa. Bạn có muốn sử dụng không?" (OK / Hủy). Món đã khoá: gửi ngay | `c2s/1186` (u8 0; i32 ô túi) (`sqnh.b(0, ô)` 0x161aa7c, trong `com.g.l.sqf.run`) rồi `com.f.sqa.q().z()` | server trả `s2c/37`, `s2c/42`, `s2c/1186` [Đo P4] | `sqe.a2` 0x3229aa8, `sqe.a3` 0x322e908 (`flag` = 0 thì trả null) |
| **Cởi ra** | không | không | `c2s/1186` (u8 1; i32 loại) rồi `com.f.sqa.q().z()` | như trên | `sqe.a2` 0x3229630 |
| **Sửa chữa** | nút chỉ có khi đang mòn và `m` ≥ 1 | "Bạn có chắc là muốn sửa chữa " + tên + " này không? Cần " + `m` + " búa." (OK / Hủy) | `com.g.l.sqh.run`: `com.f.sqa.q().a("Đang sửa chữa...", F)` rồi `c2s/48` (u8 nơi; i32 ô), nơi = 1 nếu món ở túi, 0 nếu đang mặc (`sqnh.c` 0x161c108) | server trả `s2c/1187`, `s2c/48` [Đo] | `sqe.a2` (nhánh 0x1b20b), `sqe.a4` 0x322f348 |
| **Vứt bỏ** | không | "Bạn có chắc là muốn vứt bỏ " + tên + " này không?" (OK / Hủy) | `com.g.l.sqg.run`: `com.f.sqa.q().z()` rồi `c2s/1186` (u8 2; i32 ô túi). Vứt cả chồng, không hỏi số lượng | server trả `s2c/83` [Đo K3] | `sqe.a2` (nhánh 0x1b20e) |
| **Mở** (loại 29) | phí theo bảng `s2c/1272`: `com.mh.i.sqb.a(mã)` = phí (mảng `g`), `b(mã)` = loại tiền (mảng `h`, 1 Xu, 0 Xu khóa); `com.mh.i.sqa.a(phí, tiền, sqin.k Xu, sqin.l Xu khóa)` (0x1c42d80): phí < 1 hay tiền > 1 → 0; đủ → 1; thiếu Xu khóa → 2; thiếu Xu → 3 | 0: không hỏi. 1: "Đập 1 " + tên + " mất " + phí + " " + ("Xu" / "Xu khóa") + ". Bạn có muốn đập không?" (Có / Không). 2: hộp Thông báo "Bạn không đủ Xu khóa để đập trứng". 3: "Bạn không đủ Xu để đập trứng, Bạn có muốn nạp không" (Có → `com.g.k.sqa.b()`, mở nạp / Không) | `com.g.l.sqa.b`: `c2s/51` (i32 ô túi) (`sqnh.l` 0x16384a8) | hộp chờ "Vui lòng chờ..." 10, hết giờ: toast "Máy chủ chưa phản hồi. Vui lòng thử lại!" (`com.g.l.sqd`). Quà: `s2c/1256` "Bạn vừa nhận được …", "Đập … thành công, trừ …" [Đo, open.md] | `sqe.a2` 0x322938c, `com.g.l.sqa` 0x321d238, 0x321fd50 |

Gói khác của `sqnh` liên quan tới đồ (quét hằng `mov w4` cả lớp) [Code]: `c2s/44` (`sqnh.h(II)`, dùng trong trận), `c2s/1188` (nhặt), `c2s/1257` (sắp xếp), `c2s/57`, `c2s/1190` (cửa hàng), `c2s/97`, `c2s/91` (Pháp sư), `c2s/1215…1221` (thư).

## Theo từng loại món

Mỗi dòng: loại `d` (theo `data/items.json` bảng 29), món ví dụ, ô, các dòng của bảng, nút, khi dùng. Các dòng của bảng chi tiết theo `com.g.a.sqe.a4` (0x26d997c), thứ tự vẽ [Code, trace `pop`]:

1. ô `slot_empty` + ô vật phẩm;
2. biểu tượng hệ khi `sqf.a()` ≥ 1;
3. tên + (" +" + `q` khi `q` ≥ 1), màu `sqm.b(sqr, E)`; vạch `sqb.u`;
4. "Phẩm chất: X" khi `sqm.a(sqr, E)` (phần phẩm chất do phiên khác đọc);
5. "Yêu cầu cấp: " + `i`: **luôn có**; `RED` khi cấp nhân vật (`sqcc.M`) < `i`, không thì `BLACK`;
6. "Độ bền: r/l" khi `l` ≥ 1; `RED` khi r × 100 / l < 30;
7. từng dòng chỉ số `v[]`, `BLUE`;
8. dòng bộ đồ `sqe.b(món)`: có thì `sqb.t`, chưa thì `sqb.a`;
9. mô tả `c` khi không rỗng, `BLACK`, **mọi loại món** (kể cả trang bị);
10. giới tính, `RED`: **chỉ khi** `j` ≠ 2 và `j` ≠ giới tính nhân vật (`sqcc.g`), chữ `sqf.n[j]` ("Đồ giành cho NAM" / "Đồ giành cho NỮ"); "Giành cho cả NAM & NỮ" không bao giờ hiện;
11. khi `l` ≥ 1: `m` ≥ 1 thì "Cần " + `m` + " búa để sửa chữa", không thì "Không thể sửa chữa"; màu `RED` (đặt ở bước 10, không đổi).

Không có dòng thời hạn: các chuỗi "Đã hết hạn", "Còn dưới 1 phút", " ngày " thuộc `com.mh.ae.sqe` (danh hiệu ở Sổ danh hiệu), "hết hạn" thuộc `com.g.t.sqdf`, "HSD " thuộc `com.mh.l.sqa` / `com.g.g.sqn` (nạp), không phải bảng vật phẩm [Code, `strref.py str`].

| Loại | Món ví dụ | Ô | Dòng của bảng | Nút ở túi | Khi dùng |
|---|---|---|---|---|---|
| 0 Nón | 54 Nón Âu Lạc (gender 0, `g` 1) | icon, +N, ổ khoá, tim vỡ khi r = 0 | 1–8, 10 nếu sai giới tính, 11 "Cần 1 búa để sửa chữa" | Trang bị, (Sửa chữa), Vứt bỏ | `c2s/1186` 0 |
| 1 Áo | 147 Áo Hào Kiệt | như nón | như nón | như nón | như nón |
| 2 Vũ khí | 246 Đao Đại Hiệp | như nón | như nón (gender 2: không có dòng 10) | như nón | như nón |
| 3 Nhẫn | 306 Nhẫn Trơn (`g` 1); **375 Luyện Ngục Tầng 1** (`g` 0, mô tả "Đeo để đánh quái tại Luyện Ngục 1") | như nón; Luyện Ngục hết độ bền: tim vỡ | Luyện Ngục: 1–7, 9 (mô tả), 11 "Không thể sửa chữa" | Luyện Ngục: Trang bị, Vứt bỏ (không có Sửa chữa vì `m` = 0) | như nón |
| 4 Cánh | 393 Cánh Tiên (`g` 5) | như nón | như nón, "Cần 5 búa để sửa chữa" | như nón | như nón |
| 5 Huyết Châu, thú cưng | 399 Huyết Châu (`l` 300); 423 Thú cưng Slime (`l` 0) | như nón; thú cưng không có tim vỡ (`l` = 0) | Slime: 1–3, 5, 9 "Vật phẩm sự kiện" | Trang bị, Vứt bỏ | như nón |
| 6 | không có món nào | | | Trang bị (theo `sqr.a()`) | |
| 7 Danh hiệu | 427 Tân binh Cờ Lau | icon | 1–3, 5, 9 | **Sử dụng**, Vứt bỏ (ở ô trang bị: chạm mở Sổ danh hiệu) | `c2s/84` |
| 8 Giày | 670 Giày Hào Kiệt | như nón | như nón | như nón | như nón |
| 9 Dây chuyền | 700 Dây Chuyền Trơn | như nón | như nón | như nón | như nón |
| 10 Đá nâng cấp | 412 Đá cấp 2 (xếp chồng 999) | icon, số lượng | 1–3, 5, 9 "Nguyên liệu nâng cấp vật phẩm" | Sử dụng, Vứt bỏ | `c2s/84`; client không mở cửa sổ nâng cấp |
| 20 Bình | 0 Hoàn Linh Dược | icon, số lượng | 1–3, 5, 9 "Bơm 30% sinh lực" | Sử dụng, Vứt bỏ | `c2s/84`; ngoài trận server từ chối [Đo P4]; trong trận là `c2s/44` (cửa sổ khác, Còn mở) |
| 21 Búa | 2 Búa Sửa Chữa | icon, số lượng | 1–3, 5, 9 "Sử dụng để sửa chữa" | Sử dụng, Vứt bỏ | `c2s/84` |
| 22 Nguyên liệu | 9 Kim Thạch | icon, số lượng | 1–3, 5, 9 | Sử dụng, Vứt bỏ | `c2s/84` |
| 23 Bùa, EXP | 7 Tăng Kinh Nghiệm; 727 Bùa Tự Động 1 giờ; 731 Ẩn Binh Phù (7 ngày) | icon, số lượng | 1–3, 5, 9 (mô tả dài, xuống dòng) | Sử dụng, Vứt bỏ | `c2s/84`; không hỏi lại, không đếm giờ ở client |
| 24 Tẩy điểm | 47 Tẩy Tủy Đan | icon, số lượng | 1–3, 5, 9 | Sử dụng, Vứt bỏ | `c2s/84` |
| 29 Trứng, rương | 3 Trứng Gà; 642 Rương nguyên liệu hiếm; 720 Lam Thiết Bảo Rương | icon, số lượng | 1–3, 5 (720: "Yêu cầu cấp: 51"), 9 | **Mở**, Vứt bỏ | phí, hỏi, `c2s/51`, hộp chờ (mục 4) |

"Xu khóa" (41) và các món tiền là loại 22 trong bảng nhưng server cộng thẳng vào ví khi nhận, không nằm trong túi [open.md].

Bản thân, tab Trang bị, phần liên quan túi: nút "Sắp xếp" (mục 2); dòng tiền và dòng "ID: " (`com.g.t.sqav`, icon `ui/ic_copy.png` 20, bấm để chép) [jadx]. Bố cục dòng tiền: Còn mở.

## So sánh với đồ đang mặc: không có

Đọc tĩnh 03/12 (game 1.1.2, JNI trace từng hàm bằng `scripts/jni/trace.sh`, không dùng máy). Câu hỏi: chạm một món trong túi, bảng chi tiết có so với món đang mặc cùng ô không (mũi tên xanh ↑ / đỏ ↓, "+N" / "−N", bảng thứ hai cho món đang mặc, số chỉ số tô màu); hộp xác nhận mặc đồ và tab Chỉ số sau khi mặc có hiện chênh lệch không. **Kết luận: không có ở chỗ nào.**

| Chỗ | Game làm gì | Bằng chứng | |
|---|---|---|---|
| Mở bảng khi chạm ô | `sqca.v()` lấy **một** món: `r` = `sqca.a(K túi, J đang mặc, s ≠ 0, q)` (túi khi `s` = 0, ô trang bị khi `s` = 1), rồi gọi `sqcl.a(Stage, r, sqa.d (= com.g.a.sqe), new com.g.l.sqe(r, s, q))` một lần. Không mở bảng thứ hai, không truyền món đang mặc cho bảng | `v33` 0x2a1dd1c: `sqcc.K` 0x2a1e9b8, `sqcc.J` 0x2a1f194, `sqca.a(...)` 0x2a1fbc0, `sqcl.a` 0x2a203dc | ✅ |
| Khung bảng | `com.g.e.sqcl` chỉ có một `ScrollPane` (`g`) và một hàng nút (`h`); `a6` đặt chữ tiêu đề, `setActor` một nội dung, `pack`, `show`. Không có ô thứ hai | jadx `sqcl` (trường `c…k`), `a6` 0x2a34f80 (`setActor` 0x2a36140) | ✅ |
| Nội dung bảng | `com.g.a.sqe.a4` chỉ đọc trường của **món đang xem** (`p`, `q`, `r`, `v`, `E`) và của nhân vật: cấp `sqcc.M` (0x26df038, dòng "Yêu cầu cấp" đỏ), giới tính `sqcc.g` (0x26e91bc, dòng giới tính đỏ). Mọi chữ của lớp: " +", "Yêu cầu cấp: ", "Độ bền: ", "/", "Phẩm chất: ", "Cần ", " búa để sửa chữa", "Không thể sửa chữa". Màu dùng: `WHITE`, `BLACK`, `RED`, `BLUE` (dòng chỉ số), `sqb.u` (vạch), `sqb.t` / `sqb.a` (dòng bộ đồ), `sqm.b` (tên). Không có `GREEN`, không có chữ "+N"/"−N" ghép từ hai món, không có ảnh mũi tên: ảnh duy nhất là `sqk.aM` (ô `slot_empty`) và biểu tượng hệ | trace `a4` 0x26d997c (bảng chuỗi `strref.py table com_g_a_sqe_920::`) | ✅ |
| Dòng chỉ số | `com.mh.s.sqj.a()` thay "#" trong mẫu bằng dấu ("+ " / "- ") và số `a` của chính món; không đọc món nào khác | trace `sqj.a1` 0x1ed4f60 | ✅ |
| Chỗ duy nhất đọc đồ đang mặc | dòng **bộ đồ** `sqe.b(món)` (`b3` 0x26d9024): `com.mh.s.sqc.a(món, sqcc.J, sqcc.h, sqn.a())` trả danh sách `sqd(chữ, b)`; `b` = true tô `sqb.t` (165526), không thì `sqb.a` (666666). Đây là món nào của bộ đang mặc, không phải so chỉ số | `b3`: `sqcc.J` 0x26d944c, `sqc.a` 0x26d9848; `a4` 0x26e5640…0x26e5bec | ✅ |
| Bảng J2ME cũ `com.mh.s.sqh` | cũng một món (`h`); chiều cao trong hàm dựng chỉ cộng dòng của món đó (số dòng chỉ số, mô tả, phẩm chất, giới tính); `b` 0x1ea66c0 không đọc `sqcc.J` | jadx `sqh(sqf)`, trace `sqh.b1` | ✅ |
| Ảnh mũi tên trong game | `com.mh.q.sqh` có `t` = `arrow` (24 × 27), `i` = `marrow` (16 × 16), `s` = `pointer_arrow`; không hàm nào của `sqe`, `sqcl`, `sqh` (J2ME), `sqax` nạp chúng | `captures/cc1-2026-11-29/sqh-images.txt`; danh sách JNI của các hàm trên | ✅ |
| Xác nhận khi mặc | chỉ khi món chưa khoá: "Sau khi sử dụng, X sẽ bị khóa. Bạn có muốn sử dụng không?" (OK / Hủy); không có chỉ số trong hộp (mục 4) | `com.g.l.sqe.a2` 0x3229aa8, `a3` 0x322e908 | ✅ |
| Tab Chỉ số sau khi mặc | `com.g.t.sqax` không giữ chỉ số cũ hay bộ đếm giờ (trường: `h` sqaz, `i` boolean, `j` sqcc); `draw` 0x36dc9f0 chỉ đọc chỉ số hiện tại của `sqcc` (`E…I`, `Q`, `h…l`, `s`), màu `BLACK`, `WHITE`, `RED` (chỉ số chính của hệ), `sqb.p`, `sqb.u`. Gói chỉ số mới chỉ làm `sqca.b(I)` (0x2a00884) vẽ lại tab, không nháy, không hiện chênh lệch | jadx `sqax`, trace `sqax.draw13`, `sqca.b10` | ✅ |
| Toast, chữ nổi khi mặc xong | chưa đọc bộ xử lý `s2c/1186`, `s2c/10` kiểu 4 (chưa tìm được bảng phân gói native) | | ❓ |

Bản làm lại (`Hud/Windows/ItemInfoWindow.cs`) cũng không so sánh: khớp, không sửa code. Khác còn lại ở bảng (không thuộc câu hỏi này): remake chưa vẽ dòng bộ đồ `sqe.b(món)`.

## 5. Khác với bản làm lại

So với `games/Assets/Games/Runtime/UI/Screens/World/Hud/Windows/ItemInfoWindow.cs`, `SelfWindow.cs`, `HudWindows.Widgets.cs`, `Dev/MockWorld.cs` (trước khi sửa 30/11):

| Chỗ | Remake | Game |
|---|---|---|
| Nút danh hiệu ở túi | Trang bị (loại 7 nằm trong `EquipSlots`) | Sử dụng |
| Nút loại 10, 21, 22 | chỉ Vứt bỏ (`UsableTypes` = 20, 23, 24, 29) | Sử dụng, Vứt bỏ |
| Nút loại 29 | Sử dụng | Mở |
| Sửa chữa | có khi `durability` > 0, chỉ ở ô đang mặc | khi đang mòn (r < l) và `m` ≥ 1, ở cả túi lẫn ô đang mặc; hỏi "… Cần m búa." |
| Dòng sửa | luôn "Cần 1 búa để sửa chữa" | "Cần m búa để sửa chữa" hay "Không thể sửa chữa" theo `m` (`items.json` `g`, chưa có trong `ItemCatalog.txt`) |
| Mô tả | không vẽ cho trang bị | vẽ cho mọi món có mô tả |
| Hỏi vứt bỏ | "Vứt bỏ X? Món sẽ mất hẳn." | "Bạn có chắc là muốn vứt bỏ X này không?" OK / Hủy |
| Hỏi khi mặc món chưa khoá | không có | "Sau khi sử dụng, X sẽ bị khóa. Bạn có muốn sử dụng không?" |
| Mở trứng: phí, thiếu tiền, hộp chờ | không có | mục 4 |
| Kiểm cấp, giới tính khi mặc | client chặn ("Cần đạt cấp", "Không hợp giới tính") | client không chặn, server quyết |
| Số lượng ≥ 10000 | dấu chấm (`Dots`) | "12.3K", "1.5Tr", "2Tỷ" |
| Chạm ô danh hiệu đang mặc | mở bảng chi tiết | mở Sổ danh hiệu |
| Sắp xếp | dồn ô ngay | hộp chờ + `c2s/1257`, server dồn ô |
| Phím mũi tên, dấu chọn | không có | có (mục 2) |

**Đã sửa 30/11** (chưa commit): `ItemSlotRules.Actions/CanRepair/RepairLine/DropAsk/RepairAsk/BindAsk/OpenCheck/OpenAsk/Quantity` (`Core/Items/ItemSlotRules.cs`), chữ ở `Core/Specs/ItemActionSpec.cs`; `ItemInfoWindow` dựng nút theo bảng mục 3, hỏi lại đúng chữ (OK / Hủy, Có / Không), mô tả cho mọi món, dòng sửa theo `hammers`; cột `hammers` (= `items.json` `g`) thêm vào `ItemCatalog.txt` (`src/cli/export-item-art.ts`); ô danh hiệu đang mặc mở Sổ danh hiệu; số lượng dạng K/Tr/Tỷ. Seam: `IWorldDataSource.RepairBag`, `Open`; bảng phí `HudState.OpenFees`; bản offline ở `Dev/MockWorld.cs`. Test `Tests/EditMode/ItemActionTests.cs`; UiMock: `mock-bag-actions`, `mock-item-ring` (Luyện Ngục hết độ bền), `mock-item-repair`, `mock-item-title`, `mock-item-stone`, `mock-item-egg`, `mock-item-worn-repair`, `mock-ask-bind`, `mock-ask-open`, `mock-ask-drop`, `mock-ask-repair`.

Còn thiếu ở remake: hộp chờ "Vui lòng chờ..." và "Đang sửa chữa..." (chưa có server để chờ), phím mũi tên, dấu chọn ô, Sắp xếp qua server. Túi đồ trong trận (`c2s/44`) đã dựng ở màn trận ([battle-ui](battle-ui.md)).

## Còn mở

- **Nơi gọi `c2s/44`** (`sqnh.h(II)`, dùng vật phẩm trong trận): hộp Túi đồ trận `com.g.e.sqm.d7` gọi `listener.d(ô, 1008)` = `sqnc.d39` (0x151267c), nhánh món gọi `sqnh.h(II)` ở 0x151b100. Danh sách món lấy từ `sqcc.K` của `s2c/22`, không từ túi. Chi tiết: [battle-ui](battle-ui.md#túi-đồ-trong-trận-comgesqm).
- **`com.f.sqa.q().z()`** (gọi sau Trang bị, Cởi ra, Vứt bỏ, hết giờ sửa): chưa đọc thân, chưa biết việc gì. `com.f.sqa.q().a(String, F)` hiện "Đang sửa chữa...": số F chưa đọc (trace không in số thực ở lệnh này).
- **Đơn vị của `sqjp.a(10)`** (hộp chờ): giây hay khung, chưa đọc `sqjk.act`.
- **Tab 1 (Chỉ số) của nút `sqff`**: nhánh `cmp w21, 1` dẫn tới `setVisible`, chưa đọc tham số boolean.
- **`sqca.g(int)`** (0x2a204f8, giao diện `com.g.h.sqc`): chứa lại cùng các mã nút và chuỗi vứt bỏ; chưa biết ai gọi (có lẽ menu kiểu cũ `com.g.h.sqg`).
- **`com.mh.sqhe`** (màn Nhân Vật kiểu J2ME, có "Mua Ô Trống", "Bạn có chắc muốn mua thêm ô trống rương đồ không? Phí mua 1 ô trống là "…): chưa biết còn mở được trong 1.1.2 hay không. Cửa sổ Bản thân scene2d không có nút mua ô.
- **Dòng tiền ở tab Trang bị**: chưa đọc lớp và bố cục.
- **Biểu tượng hệ ở bảng**: điều kiện là `sqf.a()` ≥ 1; thân `sqf.a()` (đọc `w`) chưa đọc hết.
- **`e()Z` trong `com.mh.sqfr.b`**: không thấy ghi vào trường nào của `sqr`.
- Kết quả server của Sử dụng cho từng loại 10, 21, 22, 24 chưa đo.
- **Hộp hỏi `com.g.e.sqam`**: tiêu đề và thứ tự hai nút (OK / Hủy) chưa đọc; remake dùng `UiKit.Confirm` (tiêu đề là chữ của nút, Hủy bên trái).

## Đủ tài liệu

Đã chắc từ binary: điều kiện tim vỡ (hết độ bền, không có hết hạn theo giờ); bộ nút theo nơi và loại, thứ tự, chữ, mã; gói của từng nút (84, 1186 với 0/1/2, 48, 51, 1257); chữ hỏi lại và nút OK/Hủy, Có/Không; luật phí đập trứng; hộp chờ và toast hết giờ; điều kiện từng dòng của bảng chi tiết; định dạng số lượng; chạm, phím mũi tên, cuộn; không có kéo thả, chọn nhiều, bộ lọc, mua ô; không có so sánh với đồ đang mặc ([mục trên](#so-sánh-với-đồ-đang-mặc-không-có)). Còn mở: các mục ngay trên.
