# Sứ quân

Sứ quân là bang hội của game. Trang này ghi giao thức và luật của bảng Sứ quân trong game gốc 1.2.0. Có ba gói:

- `c2s/1265 · s2c/1265` (lệnh và trả lời),
- `c2s/1266 · s2c/1266` (kênh chat sứ quân),
- `s2c/1267` (thẻ sứ quân trên đầu người chơi).

Nguồn:

- **APK 1.2.0**: `captures/apk-1.2.0-vc10/`. Mọi thân hàm đều là native trong `lib/arm64-v8a/libgdx-flashds.so`. Gói và luật nằm ở `com.mh.ah.*`, cửa sổ ở `com.g.r.*`.
  - Đọc bằng giả lập JNI (Unicorn, `.claude/skills/mock-ui/scripts/jni/emu/`) và jtrace.
  - Script và kết quả tạm nằm trong `captures/evidence-clan-rea/` (`c2s.py`, `s2cpy.py`, `genall.py`, `rules.py`, `fmt.py`, `chau.py`, `out/<lớp>/<hàm>.trace`, `dig-*.txt`).
- **Phiên SQ1** (05/12/2026): `captures/guild-2026-12-05/guild.jsonl`, nick tiheo1 (cấp 124). Nick này là **Chủ soái** của sứ quân "Chiến" (chức = 4 trong gói), không phải thành viên thường.
- **Phiên DT4** (04/12/2026): `captures/arena-2026-12-04/doanh.jsonl`, nick mania4. Đây là Quân sĩ cùng sứ quân "Chiến", vào Doanh trại; xem [21-doanh-trai](21-doanh-trai.md).

Thư mục `captures/` không có trong git.

Cách ghi nguồn:

- [Đo code]: lớp.hàm + địa chỉ trong `.so` 1.2.0, chạy bằng giả lập hoặc đọc trace.
- [Đo gói]: file:dòng của gói bắt được.
- Mọi tên người chơi thật trong gói đã thay bằng tên giữ chỗ (NguoiChoiA, NguoiChoiB…). Chỉ giữ tiheo1, mania4 và tên sứ quân "Chiến", vốn đã có trong docs.

## Kiểu dữ liệu

Bộ đệm gói là `com.mh.y.sqn`. Mọi số đều big-endian. [Đo code]

| Ký hiệu | Ghi (c2s) | Đọc (s2c) | Ý nghĩa |
|---|---|---|---|
| u8 | `b(I)` | `a()` | 1 byte |
| bool | `b(I)` 0/1 | `e()` | đọc `byte == 1` |
| i16 | `a(S)` | `b()` | 2 byte |
| i32 | `c(I)` | `c()` | 4 byte |
| i64 | `a(J)` | `d()` | 8 byte; thời gian là mili giây Unix |
| str | `a(String)` | `f()` | i32 độ dài byte + UTF-8 |
| còn byte? | — | `j()` | còn dữ liệu chưa đọc thì đọc tiếp phần đuôi |

## c2s/1265: lệnh

Mọi lệnh có dạng `u8 lệnh` rồi đến các trường riêng. Lệnh được dựng ở `com.mh.ah.sqx`, gửi qua `S:a(sqn)`.

- Hàm riêng `k(I)` 0x23000d8 ghi byte lệnh.
- `d(II)` 0x2300648 ghi lệnh + i32.
- `a(I,String)` 0x2300a98 ghi lệnh + str.

Toàn bộ 34 hàm dựng đã chạy bằng giả lập, kết quả ở `c2s.out`. [Đo code]

Các lệnh đã thấy gửi thật trên máy [Đo gói]:

- guild.jsonl: `00` (306), `17` (312, 324), `0b` (314), `06` (318), `16` (320), `1f` (326);
- doanh.jsonl: `00` (165), `1a` (166), `1c` (171).

| Lệnh | Trường sau byte lệnh | Hàm dựng | Nút / chỗ gửi |
|---|---|---|---|
| `0x00` | — | `a()` 0x2301000 | Mở bảng / tab **Tổng quan** (`com.g.r.sqi.a(I,Z)` 0x35c5fb4). Doanh trại **Hậu cần** (`sqcl`) và `sqct` cũng gửi |
| `0x01` | str tên tìm, i16 trang | `a(String,int)` 0x2301274 | Danh sách sứ quân khi chưa vào; nút **Tìm**; nút `<` / `>` đổi trang |
| `0x02` | i32 id sứ quân | `a(int)` 0x23016fc | Xem chi tiết một sứ quân (`sqct`) → hộp `sqbg` |
| `0x03` | str tên, u8 cờ | `b(String,int)` 0x2301978 | Hộp **Lập sứ quân** (`sqay.b2` 0x364e254) |
| `0x04` | i32 id sứ quân (`sqq.a`) | `b(int)` 0x2301dfc | **Xin vào** (hàng danh sách `sqt.run` 0x35867d0, hộp chi tiết `sqbi`) |
| `0x05` | i32 id sứ quân | `c(int)` 0x2302078 | **Huỷ đơn** (hàng danh sách `sqs`, hộp chi tiết `sqbh`) |
| `0x06` | — | `b()` 0x23022f4 | Tab **Đơn xin** |
| `0x07` | i32 id người xin | `d(int)` 0x230256c | **Duyệt** (`sqaa`, `btn-green-bd-16`) |
| `0x08` | i32 id người xin | `e(int)` 0x23027e8 | **Từ chối** đơn (`sqab`, `btn-gray-bd-16`) |
| `0x09` | str tên nhân vật | `a(String)` 0x2302a64 | Hộp **Mời vào sứ quân** (`sqag.b2` 0x3591bac: `trim()` rồi gửi) |
| `0x0a` | i32 id sứ quân, bool đồng ý | `a(int,boolean)` 0x2302d18 | Hộp **Lời mời** (`sqbs.a3` 0x366c840): **Đồng ý** = 1, **Từ chối** = 0 |
| `0x0b` | — | `c()` 0x2303200 | Tab **Thành viên** |
| `0x0c` | i32 id thành viên | `f(int)` 0x2303478 | **Trục xuất** (`sqak`, `btn-red-bd-16`) |
| `0x0d` | i32 id thành viên, u8 chức mới | `a(int,int)` 0x23036f4 | **Đổi chức** (`sqah`, hộp D44) |
| `0x0e` | i32 id thành viên (`sqs.a`) | `g(int)` 0x2303b44 | **Nhường** chức Chủ soái (`sqaj.run` 0x3594be8) |
| `0x0f` | — | `d()` 0x2303dc0 | **Rời** sứ quân (hộp xác nhận `sqq` → `sqr`) |
| `0x10` | str tên sứ quân gõ lại | `b(String)` 0x2304038 | **Giải tán** (hộp A41) |
| `0x11` | — | `e()` 0x23042ec | **Huỷ giải tán** (`sqn` → `sqo`) |
| `0x12` | str nội dung | `c(String)` 0x2304564 | **Cáo thị** (hộp z40 → `sqae.b`) |
| `0x13` | u8 cách nhận, i16 cấp tối thiểu | `b(int,int)` 0x2304818 | **Lưu** trong hộp **Cách nhận người** (`sqbv.b2` 0x3673594) |
| `0x14` | i32 số Xu | `h(int)` 0x2304e08 | **Góp** quân lương (hộp x37) |
| `0x15` | — | `f()` 0x2305084 | **Nâng cấp** sứ quân (hộp y39 → `sqad.run`) |
| `0x16` | — | `g()` 0x23052fc | Tab **Nhật ký** |
| `0x17` | — | `h()` 0x2305574 | Tab **Hoạt động** |
| `0x18`, `0x19` | — | **không có hàm dựng** | CÒN MỞ. Đã duyệt cả 34 hàm của `sqx`, không hàm nào ghi 0x18 hay 0x19 |
| `0x1a` | — | `i()` 0x23057ec | Doanh trại → tab **Binh pháp** (`sqcl.a2`) |
| `0x1b` | u8 id binh pháp (`sqah.a`) | `i(int)` 0x2305a64 | **Nghiên cứu** (`sqcs.run` 0x36aa99c, sau hộp `sqcp.a4`) |
| `0x1c` | — | `j()` 0x2305eb0 | Doanh trại → tab **Quân nhu** |
| `0x1d` | i32 id món (`sqab.a`), u8 số lượng | `c(int,int)` 0x2306128 | **Mua** (`sqci.run` 0x3683d14 luôn gửi số lượng **1**) |
| `0x1e` | u8 châu | `j(int)` 0x2306578 | Hành động ở bảng 12 châu (`sqe.run` 0x3549c70), xem [12 châu](#12-châu) |
| `0x1f` | — | `k()` 0x23069c4 | Mở bảng **Tranh hùng 12 châu** (`com.g.r.sqb.a2` / `b1`) |

Lệnh `0x1e` gửi `sqc.a(hành động, châu)` (0x22c1480). Hàm này trả châu khi hành động là 1 (Khởi binh) hoặc 2 (Đổi sang châu này), và trả **0** khi hành động là 3 (Huỷ khởi binh). Vậy `1e 00` = huỷ khởi binh, `1e <châu>` = khởi binh hoặc đổi châu. [Đo code: `rules.txt` mục sqc.a(i,x)]

`sqae.b` (Cáo thị) gọi `S:a(sqn)` **hai lần** liền nhau. Gói thứ hai là gì: CÒN MỞ. [Đo code]

## c2s/1266: chat sứ quân

`sqx.d(String)` 0x2306c3c ghi đúng một `str` (nội dung), opcode 1266. Gửi từ ô chat kênh sứ quân (`sqct.a6`). Khi chưa có sứ quân, client không gửi mà báo "Bạn chưa ở sứ quân nào". [Đo code]

## s2c/1265: trả lời

Hàm đọc: `com.mh.ah.squ.a(sqn, long)` 0x22f9eec. Tham số long là giờ hiện tại, chỉ lệnh `0x66` dùng.

Đầu gói luôn là `u8 lệnh, u8 kết quả, str thông báo`. **Kết quả khác 0 thì không đọc gì thêm.** Client hiện chuỗi thông báo. [Đo code: genall.txt]

Phần thân theo số lệnh. Thứ tự đọc khớp thứ tự đối số hàm dựng, đã thử bằng giá trị riêng cho từng trường (`genall-uniq.txt`).

| Lệnh (dec) | Thân | Lưu vào |
|---|---|---|
| 0, 3, 4, 5, 10, 14, 15, 16, 17, 18, 19, 20, 21, 101 | `sqad` (thông tin sứ quân của mình) | `sqv.e` |
| 1 | `sqp` (trang danh sách) | `sqv.f` |
| 2 | `sqn` (chi tiết một sứ quân) | `sqv.g` |
| 6, 7, 8 | mảng `sqw` (đơn xin) | `sqv.h` |
| 11, 12, 13 | mảng `sqs` (thành viên) | `sqv.i` |
| 22 | mảng `sqr` (nhật ký) | `sqv.j` |
| 23, 24 | `sqg` (Hoạt động) | `sqv.l` |
| 25, 103 | `sqz` (lượt Tiễu phỉ / Phỉ tướng) | `sqv.m` |
| 26, 27 | mảng `sqah` (Binh pháp) | `sqv.n` |
| 28, 29 | `sqaa` (Quân nhu) | `sqv.o` |
| 30 | u8 | `sqv.r` |
| 31 | `sqa` (12 châu) | `sqv.s` |
| 100 (`0x64`) | `sqm` (cấu hình, gửi lúc đăng nhập) | `sqv.d` |
| 102 (`0x66`) | `sqo` (lời mời) | `sqv.k` |
| 104 (`0x68`) | u8 | `sqv.p` |
| 105 (`0x69`) | nếu còn byte: u8 | `sqv.q` |
| 106 (`0x6a`) | `sqd` | `sqv.t` |
| 9, 32–99 (trừ 100) và 107 trở lên | chỉ đầu gói | — |

Lệnh 9 (mời) chỉ có đầu gói: kết quả nằm trong chuỗi thông báo. [Đo code]

### sqad: sứ quân của mình

Đọc ở `com.mh.ah.sqad.a(sqn)` 0x231dbb0. [Đo code]

```
u8   b            1 = đã có sứ quân
-- nếu b != 1:
i64  c            thời điểm (ms) được vào sứ quân khác sau khi rời
u8   n            ; n × i32  d[]
-- nếu b == 1:
i32  e            id sứ quân
str  f            tên
u8   g            cờ (ảnh sqa.bz[g])
u8   h            cấp
u8   i            CÒN MỞ (=10 ở cả hai mẫu)
i64  j            Thanh thế
i64  k            Thanh thế cần để lên cấp
i64  l            Quân lương (Xu)
i64  m            Quân lương cần để nâng cấp
u8   n            quân số
u8   o            quân số tối đa
u8   p            CÒN MỞ (=0)
u8   q            CÒN MỞ (=4)
i32  r            duy trì mỗi tuần (Xu); 0 = "Miễn phí"
u8   s            số tuần thiếu lương; >0 → "Thiếu lương s tuần"
u8   t            1 = đang giải tán (sqad.a() = t==1) → "Giải tán sau …", nút Huỷ giải tán
i64  u            CÒN MỞ (=0; nhiều khả năng là giờ giải tán)
str  v            cáo thị
u8   w            cách nhận người (0 Tự duyệt, 1 Xét duyệt, 2 Đóng)
i16  x            cấp tối thiểu để vào
i32  y            id Chủ soái
str  z            tên Chủ soái
u8   A            chức của mình (0–4)
i64  B            ngày mình vào sứ quân
i32  C            quân công tuần của mình
i64  D            quân công tổng của mình
u8   E            quân công đã góp tuần này
u8   F            mức góp tối đa
i16  G            CÒN MỞ (Chủ soái = 4, Quân sĩ = 0)
```

Khi chưa có sứ quân, gói không lỗi là `00 00 00000000` + 16 byte 0 (b=0, c=0, n=0). [Đo code: genall-zero.txt]

Mẫu guild.jsonl:307 (lệnh 0, tiheo1) [Đo gói]:

```
sqad(b=1, c=0, d=[], e=1, f='Chiến', g=0, h=5, i=10, j=20062, k=29500, l=16011, m=350000,
     n=34, o=40, p=0, q=4, r=25000, s=0, t=0, u=0, v='', w=1, x=100, y=513, z='tiheo1',
     A=4, B=1795192079371, C=176, D=395, E=50, F=50, G=4)
```

Mẫu doanh.jsonl:167 (mania4, cùng sứ quân) [Đo gói]:

- `A=0, B=1795328180474, C=86, D=216, E=0, F=50, G=0, j=19942`.
- `v='Tối nay sau giờ bạch hổ, mở đánh phỉ tướng nha ae'`.
- Các trường khác như trên.

### sqp + sqq: danh sách sứ quân (lệnh 1)

```
i16 b trang, i16 c tổng số trang (client lấy tối thiểu 1), u8 n,
n × sqq { i32 a id, str b tên, u8 c cờ, u8 d cấp, u8 e quân số, u8 f tối đa,
          u8 g cách nhận, i16 h cấp tối thiểu, str i tên Chủ soái, bool j đã xin }
```

- Dòng phụ của hàng là `sql.a(IIII)`, ví dụ `'Cấp 1, 2/3, Xét duyệt'`.
- `j == 1` thì nút trên hàng là **Huỷ đơn** (cs[101] của `sqi`) → `0x05`. Ngược lại là **Xin vào** (cs[104], nạp ở `a26` 0x35e59f8) → `0x04`.
- Chưa có mẫu gói. [Đo code]

### sqn: chi tiết một sứ quân (lệnh 2)

```
i32 a id, str b tên, u8 c cờ, u8 d cấp, i64 e Thanh thế, u8 f quân số, u8 g tối đa,
u8 h cách nhận, i16 i cấp tối thiểu, str j Chủ soái, str k cáo thị, bool l đã xin, i16 m hạng
```

Mở: chạm một dòng danh sách → `com.g.r.sqai.a(int)` (listener `sqcd`) → `sqct.a(int)` 0x36beefc dựng `sqx.a(I)` (lệnh
0x02) và gửi. Trả lời: `sqct.b(sqv)` hiện `sqct.l().b(stage)`; trả lời sau đó (`sqct.a(sqv)`): hộp đang mở mà người chơi đã
vào sứ quân thì đóng (`o_()`), không thì vẽ lại (`b()`). [Đo code]

Chữ của hộp: giả lập `sqbg.b()` 0x3651dc4 với 12 tổ hợp `l` × `h` × (`m`, `k`) [Đo code: `captures/evidence-clan-detail/sqbg_b.py`
→ `sqbg_b.out`; nhánh cáo thị có chữ: `sqbg_notice.py` → `sqbg_notice.out`]:

| Dòng | Chữ |
|---|---|
| `e` 0 | tên `b` |
| `e` 1 | `"Cấp " d`, thêm `", hạng " m` khi m > 0 |
| `e` 2 | `"Chủ soái: " j` |
| `f` 0 | `"Quân số: " f " / " g` |
| `f` 1 | `"Thanh thế: "` + số có dấu chấm nghìn (`20.062`) |
| `f` 2 | `"Cách nhận người: " sql.a(h) ", từ cấp " i` (`sql.f` = Tự duyệt / Xét duyệt / Đóng) |
| `g` 0 | `"Cáo thị: " k` (kiểm `String.isEmpty`); k rỗng → `"Cáo thị: (chưa có)"` |

Nút (`sqcj.a(chữ, kiểu, Runnable)`, mỗi nút cell 130 × 40, nút đầu `padRight 10`):

| `l` (đã xin) | `h` (cách nhận) | Nút |
|---|---|---|
| 1 | bất kỳ | **Huỷ đơn** `btn-gray-bd-16` (`sqbh` → lệnh 0x05), **Đóng** `btn-gray-bd-16` (`sqbj`) |
| 0 | 0, 1 | **Xin vào** `blue-bd-2-16` (`sqbi` → lệnh 0x04), **Đóng** |
| 0 | 2 | chỉ **Đóng** (so `h` với 2 ở 0x36597fc) |

Hộp không kiểm quân số: sứ quân đã đủ người vẫn có nút Xin vào. [Đo code]

Bố cục [Đo code: jadx `com/g/r/sqbg` + `sqbb`, `sqcx.draw` 0x36df8d0 / `getPrefHeight` 0x36de940]: khung `sqbb` tiêu đề
"Sứ quân", rộng 420; hàng 1 rộng 410 `padTop 6`: cờ `sqa(sqh.bz[cờ])` 64 × 80 `padRight 14` + `sqcx(330)` cao 80 ba dòng (dòng
0 `chelthm18` màu `0b1b59`, dòng 1–2 `regular16` màu `26324f`); hàng 2 `sqcx(400)` 400 × 72 `padTop 4` ba dòng `regular16`
`26324f`; hàng 3 `sqce` nền `row_card` (9-patch 14) `pad 4,10,4,10`, cell 420 × 64 `padTop 4`, trong là `sqcx(392)` một dòng
xuống hàng; hàng 4 bảng nút cao 40 `padTop 10`; `sqbb` thêm hàng trống 12. `sqcx` xếp các dòng từ trên xuống, mỗi dòng cao
`font.b()` (chelthm18 22, regular16 20), cả khối canh giữa theo chiều cao, canh trái; dòng không xuống hàng bị cắt "…". Toạ độ
tính ra: bảng ở [hud-windows.md](../hud-windows.md#chi-tiết-sứ-quân-sqbg).

Chưa có mẫu gói.

### sqw: đơn xin (lệnh 6, 7, 8)

```
u8 n, n × { i32 a id, str b tên, i16 c cấp, i64 d thời gian xin }
```

Mỗi hàng: tên, `sql.a(IJJ)` (ví dụ `'Cấp 101, 39 phút trước'`), nút **Duyệt** / **Từ chối**.

Mẫu guild.jsonl:319, 4 đơn [Đo gói]:

```
(4198, NguoiChoiA, 101, …960), (528, NguoiChoiB, 108, …875),
(3215, NguoiChoiC, 101, …808), (218, NguoiChoiD, 133, …890)
```

### sqs: thành viên (lệnh 11, 12, 13)

```
u8 n, n × { i32 a id, str b tên, i16 c cấp, u8 d chức, i32 e quân công tuần,
            i64 f quân công tổng, bool g đang online, i64 h lần online cuối, i64 i ngày vào }
```

Mẫu guild.jsonl:315: 34 người [Đo gói].

- Hàng đầu: `(513, 'tiheo1', 124, 4, 176, 395, 1, 1796437999584, 1795192079371)`.
- Có 4 người chức 1 (Tinh binh), còn lại chức 0.
- Danh sách server gửi đã xếp: Chủ soái, rồi Tinh binh, rồi theo quân công tuần giảm dần.
- Một ví dụ chức 0: `(501, 'mania4', 121, 0, 86, 216, 0, …)`.

Cột của bảng: "Thành viên", "Cấp", "Chức", "Quân công". Trạng thái online dùng `sql.a(ZJJ)`: "Đang online", hoặc giờ tương đối. [Đo code]

### sqr: nhật ký (lệnh 22)

```
u8 n, n × { i64 thời gian, str nội dung }
```

Nội dung do server viết sẵn. Mẫu guild.jsonl:321 có 100 dòng [Đo gói]. Các mẫu câu (X, Y là tên người):

- "X cập nhật cáo thị"
- "X góp 10.000 Xu vào quân lương"
- "X nâng sứ quân lên cấp 3, tiêu 100.000 Xu quân lương" (lên cấp 4: 150.000; lên cấp 5: 250.000)
- "X gia nhập sứ quân, Y duyệt đơn" · "X rời sứ quân" · "X trục xuất Y"
- "X được phong Tinh binh" · "X trở lại làm Quân sĩ" · "X nhường chức Chủ soái cho Y"
- "X nghiên cứu Trận pháp lên cấp 2, tiêu 100.000 Xu quân lương"
- "Phỉ tướng: đã hạ, Thanh thế +800, quân lương +8.000 Xu" · "Phỉ tướng: không hạ được"
- "Tiễu phỉ: phá 3 ải, hạ Thủ lĩnh, Thanh thế +1.100, quân lương +10.000 Xu"
- "Mục tiêu tuần 2026W48: đạt 3 / 3 mục, Thanh thế +900"
- "Đã trả duy trì tuần này 15.000 Xu"
- "Thuế châu Bạch Nham: +60000 quân lương, +1000 Thanh thế"

### sqg + sqh: Hoạt động (lệnh 23, 24)

```
u8 a, u8 b, u8 c, u8 d, bool e (1 → có sqz theo sau, đọc như lệnh 25),
u8 n, n × sqh { u8 a id mục tiêu, i64 b tiến độ, i64 c mục tiêu, i64 d bạn góp }
```

Mẫu guild.jsonl:313 (và 325) [Đo gói]:

```
sqg(0, 2, 0, 1, không sqz,
    [(1, 221943, 840, 1468), (2, 1830, 1680, 26), (3, 2, 1, 2)])
```

Tab Hoạt động (`com.g.r.sqar`) dùng các trường như sau [Đo code]:

- Khối **Mục tiêu tuần** (`sqar.a9`): mỗi hàng là tên `sqac.b(a)`, "Bạn góp " a(d), thanh `sql.b(b,c)` "b / c" và tỉ lệ `sql.c(b,c)`.
- Tên mục tiêu: 1 "Thắng trận đánh quái", 2 "Điểm năng động", 3 "Phá hết một lượt Tiễu phỉ". [Đo code]
- `sqac.a(còn, tổng)` cho "Còn a / b lượt tuần này". Khi tổng = 0 thì cho "Sứ quân cấp 3 mới đánh được Phỉ tướng". [Đo code: `rules.txt`]
- Bốn byte a–d của sqg ứng với dòng lượt nào: CÒN MỞ.
- Mục tiêu 2 "Điểm năng động": mẫu `(2, 1830, 1680, 26)` cho thấy tiến độ **không bị chặn** ở mục tiêu (1.830 > 1.680) và
  "Bạn góp" là điểm năng động của riêng người xem; đạt thì kênh sứ quân có dòng "Đạt mục tiêu tuần: Điểm năng động" (gói 295).
  Mục tiêu 1.680 tính từ đâu (theo cấp, theo quân số): CÒN MỞ. [Đo gói 313, 295]

### sqz: lượt đang diễn ra (lệnh 25, 103, hoặc trong sqg)

```
bool e, rồi u8 f loại, u8 g, i32 h, i32 i, i64 j, u8 k, u8 l, str m
```

Đã đo [Đo code: `sqar.a3`, `sqar.a6`]:

- `e = 0` → "Chưa có lượt nào đang diễn ra".
- `f` → `sqac.c(f)`: 1 = "Phỉ tướng", các số khác = "Tiễu phỉ". Dòng đầu là `<loại> đang diễn ra`.
- `m` → "Khởi binh: " m (người khởi binh).
- `j` → "Còn " + `sql.a(j)` (thời gian còn lại).
- Có nút / dòng "Vào ải qua NPC trong doanh trại".

`g, h, i, k, l`: CÒN MỞ. Chưa có mẫu gói lệnh 25 hay 103.

### sqah: Binh pháp (lệnh 26, 27)

```
u8 n, n × { u8 a id, u8 b cấp hiện tại, u8 c cấp tối đa, u8 d cấp sứ quân cần, i64 e giá (Xu quân lương), u8 f }
-- nếu còn byte:
u8 m, m × { u8 id, str tên, str mô tả, u8 k, k × str hiệu ứng từng cấp }
```

Mẫu doanh.jsonl:168 (2043 byte) [Đo gói]. Bảy dòng, kèm hiệu ứng gửi ở phần đuôi:

| id | Tên | cấp / tối đa | cần cấp sq | giá | f | Hiệu ứng mỗi cấp |
|---|---|---|---|---|---|---|
| 1 | Luyện binh | 1 / 5 | 2 | 100.000 | 1 | +2/4/6/8/10% EXP đánh quái |
| 2 | Trận pháp | 2 / 5 | 3 | 200.000 | 1 | +2…+10% sát thương và sinh lực khi đánh Tiễu phỉ, Phỉ tướng |
| 3 | Tiếp tế | 0 / 5 | 4 | 50.000 | 0 | "Chưa có tác dụng" ×4, cấp 5 "+1 lượt Tiễu phỉ mỗi tuần" |
| 4 | Lương thảo | 0 / 5 | 5 | 50.000 | 0 | +1/+2/…% Xu khóa nhặt trên bản đồ |
| 5 | Hiệu triệu | 0 / 5 | 6 | 50.000 | 0 | (trong gói) |
| 6 | Hậu cần | 0 / 5 | 7 | 50.000 | 0 | (trong gói) |
| 7 | Uy danh | 0 / 1 | 10 | 500.000 | 0 | (trong gói) |

- Tên theo id cũng có sẵn trong client (`sqac.a(I)`).
- `f` khớp với "đã mở" (1 khi cấp sứ quân ≥ d). Code chưa xác nhận: CÒN MỞ.
- Chữ trong hộp (`sqco`, `sqcp`): "Cấp hiện tại: ", " / ", "Cấp ", ": ", " (đang có)", "Chưa có mô tả.", "Có tác dụng khi sứ quân không thiếu lương duy trì.", "  Cấp ", "Tạm ngưng: sứ quân thiếu lương", nút "Nghiên cứu".
- Hộp xác nhận: "Nghiên cứu X cấp N?\nTiêu M Xu quân lương (đang có L)." [Đo code]

### sqaa + sqab: Quân nhu (lệnh 28, 29)

```
i64 a quân công (của mình), u8 n,
n × sqab { i32 a id món, i32 b id vật phẩm, i32 c giá quân công, u8 d đã mua tuần này, u8 e giới hạn tuần, u8 f, bool g mua được }
```

Mẫu doanh.jsonl:172 (quân công 216) [Đo gói]:

```
(1,3,7,0,7,1,1) (2,21,35,0,10,1,1) (3,4,29,0,3,2,1) (4,16,110,0,3,3,1)
(5,5,77,0,1,5,1) (6,6,230,0,1,8,0) (7,12,550,0,1,9,0)
```

Hàng `sqcf.a3` dùng [Đo code]:

- tên vật phẩm `S:b(b)`;
- giá `a(c)` + " quân công, tuần này " d " / " e;
- dòng `sqcf.a(sqab, J)`;
- nút **Mua** (`btn-yellow-bd-16`), bật khi `g`.

Đầu tab là "Quân công: " a; khi đang tải là "Quân công: ...". Hộp xác nhận: "Mua 1 <tên> với <c> quân công?\nMón mua về khoá giao dịch.".

`f` có giá trị 1, 1, 2, 3, 5, 8, 9. Hai hàng có f > 5 (cấp sứ quân là 5) thì g = 0, nên f có lẽ là cấp sứ quân cần. Code chưa xác nhận: CÒN MỞ. Có chuỗi "Cần ở sứ quân từ 3 ngày trở lên.".

### sqa + sqb: 12 châu (lệnh 31)

```
u8 n, n × sqb { u8 a id châu, str b tên, i32 c, i32 d id sứ quân giữ châu, str e tên sứ quân giữ, u8 f số sứ quân khởi binh, u8 g },
u8 b châu sứ quân mình đang khởi binh (0 = chưa)
```

Mẫu guild.jsonl:327 [Đo gói]:

- 12 châu theo thứ tự id 1–12.
- Bạch Nham (4): `d=1, e='Chiến'`.
- Phong Nguyên (5) và Huyền Hồ (8): `f=1`.
- Đuôi `b=8`: sứ quân Chiến đang khởi binh Huyền Hồ.
- `c` của 12 châu: 3, 9, 4, 7, 12, 10, 11, 13, 6, 5, 8, 2. Nghĩa CÒN MỞ.
- `g` = 0 ở mọi châu: CÒN MỞ.

Chạy các hàm chữ của `com.mh.ah.sqc` trên chính gói này (`chau.py`) [Đo code]:

| Hàm | Kết quả |
|---|---|
| `sqc.a(sqb)` 0x22bc9d8 | tên châu |
| `sqc.b(sqb)` 0x22c56dc | `'Cấp 50, Chủ châu: Chiến'` / `'Cấp 20, Chưa có chủ'` (cấp = `sqc.c(id)`) |
| `sqc.c(sqb)` 0x22c70bc | `'Khởi binh: <f>'` |
| `sqc.a(sqa, sqb, id sứ quân mình)` 0x22c7a98 | `'Đang giữ'` (d = id mình) / `'Đã khởi binh'` (châu = sqa.b) / `''` |
| `sqc.a(sqa, Z có sq, I)` 0x22c8314 | không có sq → `'Bạn chưa ở sứ quân nào'`; `b=0` → `'Chưa khởi binh châu nào'`; `b=8` → `'Đã khởi binh châu Huyền Hồ'` |
| `sqc.a(sqa, châu, Z có sq, Z Chủ soái, I)` 0x22c06bc | hành động: 0 = không có nút, 1 = Khởi binh (chưa khởi binh), 2 = Đổi sang châu này (đang khởi binh châu khác), 3 = Huỷ khởi binh (đúng châu đang khởi binh) |
| `sqc.b(…)` 0x22c4ea0 | lý do không có nút: `'Gia nhập một sứ quân để tranh châu'` / `'Chỉ Chủ soái mới khởi binh được'` |
| `sqc.a(hành động, sqa, châu, …)` 0x22c15dc | 1 `'Khởi binh châu Bạch Nham? Công thành Chủ nhật 19:00 đến 21:00.'`; 2 `'Đổi khởi binh từ châu Huyền Hồ sang châu Bạch Nham?'`; 3 `'Huỷ khởi binh châu Bạch Nham?'` |

Chữ trên nút lấy từ `sqc.f(hành động)`: 1 "Khởi binh", 2 "Đổi sang châu này", 3 "Huỷ khởi binh". Bấm nút thì hiện hộp xác nhận `sqd`, rồi `sqe.run` gửi `0x1e`.

### sqm: cấu hình (lệnh 100, gửi lúc đăng nhập)

```
u8 b, bool c, u8 d, i32 e, i16 f, i16 g, i32 h, i32 i, u8 j, u8 k, u8 l, i16 m
-- nếu còn byte: u8 n, n × i32 p
```

Mẫu guild.jsonl:276 [Đo gói]:

```
sqm(1, 1, 8, 500, 30, 10, 1000, 200, 50, 4, 14, 150, [25, 26, 27])
```

| Trường | Mẫu | Dùng ở | Nghĩa |
|---|---|---|---|
| b | 1 | — | CÒN MỞ |
| c | 1 | — | CÒN MỞ (bật/tắt?) |
| d | 8 | `sqay.b1`: `min(d, số ảnh cờ)` | số cờ được chọn khi lập [Đo code] |
| e | 500 | `sqay.b1`: e + " Lượng, cần cấp " + f | phí lập sứ quân (Lượng) [Đo code] |
| f | 30 | như trên | cấp nhân vật cần để lập [Đo code] |
| g | 10 | — | CÒN MỞ (bằng mức dưới "Cấp tối thiểu từ 10 đến 300") |
| h | 1000 | hộp Góp, `sqac.a` | Xu góp tối thiểu mỗi lần [Đo code] |
| i | 200 | hộp Góp | số Xu đổi 1 quân công [Đo code] |
| j | 50 | hộp Góp | quân công từ góp tối đa mỗi tuần [Đo code] |
| k | 4 | `sqay.b2` | tên sứ quân ngắn nhất [Đo code] |
| l | 14 | `sqay.b2` | tên sứ quân dài nhất [Đo code] |
| m | 150 | hộp Cáo thị: "Tối đa m ký tự" | độ dài cáo thị tối đa [Đo code] |
| p[] | [25, 26, 27] | — | CÒN MỞ |

### sqo: lời mời (lệnh 102 = 0x66)

```
i32 a id sứ quân, str b tên sứ quân, u8 c cờ, u8 d cấp, u8 e quân số, u8 f tối đa,
str g tên người mời, i16 giây → h = giờ hiện tại + giây × 1000
```

Hộp `sqbs` [Đo code]:

- tiêu đề "Lời mời";
- dòng "g mời bạn vào";
- tên b kèm cờ c;
- "cấp d, e/f quân";
- "tự đóng sau N giây", đếm theo `currentTimeMillis`;
- nút **Đồng ý** / **Từ chối** → `0x0a`.

Chưa có mẫu gói.

### Các lệnh khác

- **Lệnh 104 (0x68)**: u8 → `sqv.p`. Mẫu doanh.jsonl:164 `68 00 00000000 00` (p=0) đến ngay trước khi mở Hậu cần. Nghĩa CÒN MỞ. [Đo gói]
- **Lệnh 105 (0x69)**: nếu còn byte thì u8 → `sqv.q`. CÒN MỞ.
- **Lệnh 30**: u8 → `sqv.r`. CÒN MỞ.
- **Lệnh 106 (0x6a)**: `sqd`. CÒN MỞ (có vẻ là Công thành). Chưa có mẫu.

  ```
  u8 c, i64 d, 3 × sqe { i32, str, u8 }, u8 n, n × sqf { i32, str, i64 }, u8 g
  -- nếu còn byte: u8 m, m × { i32, str, u8, u8, u8, u8 } (cập nhật qua sqe.a)
  ```

## s2c/1266: kênh sứ quân

Đọc ở `com.mh.ah.sqj.a` 0x22dcc28 → `sqk`. [Đo code]

```
bool a, u8 n, n × sqi { i64 thời gian, i32 id người gửi, str tên, u8 chức, str nội dung }
```

- Dòng hệ thống có id = 0, tên rỗng, chức 0.
- `a` = 1: **thay cả kênh sứ quân**. `com.mh.d.sqf.a` 0x1c3fbf0 (`a8`) thấy cờ thì gọi `this.f(3)` 0x1c3fe48 = `sqf.f(int)`
  0x1c45218: xoá mảng kênh `k[3]` và các dòng kênh 3 trong kênh chung `k[0]`, rồi mới thêm các dòng của gói. `a` = 0: chỉ thêm.
  Mỗi kênh giữ 50 dòng (`sqf.h = 50`). [Đo code]

Mẫu guild.jsonl:295: 30 dòng, a = 1, đến lúc vào game [Đo gói]: server gốc gửi lại 30 dòng gần nhất của kênh sứ quân khi đăng
nhập. Dòng của người chơi có dạng `(…, 513, 'tiheo1', 4, 'tieu phi di ae')`. Dòng hệ thống đã thấy:

- "Sứ quân đứng hạng 1 Bạch Hổ hôm nay: Thanh thế +300, mỗi thành viên đã đánh nhận +5 quân công"
- "X khởi binh Tiễu phỉ, bọn phỉ chiếm 3 ải và sào huyệt" · "Đã phá ải 1" · "Đã phá ải 2" · "Đã phá ải 3, tiến vào sào huyệt"
- "Đã hạ Thủ lĩnh phỉ, Tiễu phỉ toàn thắng" · "Tiễu phỉ kết thúc: phá 3 ải, hạ Thủ lĩnh phỉ"
- "X khởi binh đánh Phỉ tướng, cả sứ quân cùng xuất trận" · "Đã hạ Phỉ tướng" · "Đánh Phỉ tướng kết thúc: đã hạ Phỉ tướng"
- "X đã gia nhập sứ quân" · "X đã rời sứ quân" · "Sứ quân có cáo thị mới"
- "X góp 200.000 Xu vào quân lương" · "Sứ quân lên cấp 5" · "Đạt mục tiêu tuần: Điểm năng động"

## s2c/1267: thẻ sứ quân trên đầu

Đọc ở `com.mh.ah.sqaf.a` 0x2336800: `i32 c id sứ quân, str d tên, u8 e cờ, u8 f chức`. Cách vẽ đã có ở [character-sprites](../character-sprites.md). `com.mh.ah.sqag` chỉ tính vị trí vẽ thẻ, không chứa luật sứ quân. [Đo code]

## Chức và quyền

Tên chức lấy từ `sqy.a(I)` 0x2307978. [Đo code: `rules.txt`]

| Số | Chức |
|---|---|
| 0 | Quân sĩ |
| 1 | Tinh binh |
| 2 | Thống lĩnh |
| 3 | Quân sư |
| 4 | Chủ soái |

Các hàm quyền của `com.mh.ah.sqy` (r = chức của mình), chạy với r = −1…5:

| Hàm | Đúng khi | Dùng ở |
|---|---|---|
| `b(r)` 0x2308064 | r ≥ 2 (Thống lĩnh trở lên; r=5 cũng đúng) | Chọn danh sách tab (`sqi.n12`); nút Mời ở tab Thành viên (`sqi.b31`); `sqct.d8` |
| `c(r)` 0x23083ac | r = 4 | Nút Đổi chức (`b31`) |
| `d(r)` 0x2308500 | r = 4 | Nút Nhường (`b31`) |
| `e(r)` 0x2308654 | r ≥ 3 | Nút **Nâng cấp** + **Cáo thị** ở Tổng quan (`sqi.a21`); `sqi.p19` |
| `f(r)` 0x23087c8 | r ≠ 4 | Nút **Rời** ở Tổng quan (`sqi.a21`) |
| `g(r)` 0x230891c | r = 4 | Nút **Giải tán**, hoặc **Huỷ giải tán** khi `sqad.a()` (= `t == 1`, 0x231cc24) (`sqi.a21`) |
| `a(r, đích)` 0x23081b8 | r = 3 và đích < 3; hoặc r = 4 và đích ≠ 4 | Được **Trục xuất** người đó (`sqi.F46`; sai → "Bạn không có quyền làm việc này") |
| `h(đích)` 0x2308a70 | — | Các chức được chọn trong hộp Đổi chức |

Hàng nút Tổng quan `sqi.a21` (0x35d76d0) đã chạy trong giả lập với A = 0…4 và t = 0/1 (`ui21.py`, `sqada.py`) [Đo code]:

| Chức | Nút (trái → phải) |
|---|---|
| 0, 1, 2 | **Góp** (`btn-yellow-bd-16`) · **Rời** (`btn-red-bd-16`) |
| 3 Quân sư | Góp · **Nâng cấp** (`blue-bd-2-16`) · **Cáo thị** (`blue-bd-2-16`) · Rời |
| 4 Chủ soái, t=0 | Góp · Nâng cấp · Cáo thị · **Giải tán** (`btn-red-bd-16`) |
| 4 Chủ soái, t=1 | Góp · Nâng cấp · Cáo thị · **Huỷ giải tán** (`blue-bd-2-16`) |

Nút Nâng cấp có `setDisabled(...)` theo một hàm bool khác của sqad (đọc ở 0x35d8fa4). Có lẽ là "đã cấp tối đa": CÒN MỞ.

Kết quả của `h(đích)`:

| Chức hiện tại của đích | Chọn được |
|---|---|
| 0 Quân sĩ | 2, 3 |
| 1 Tinh binh | 2, 3 |
| 2 Thống lĩnh | 0, 3 |
| 3 Quân sư | 0, 2 |
| 4 Chủ soái | (không có) |

Tinh binh (1) không có trong danh sách chọn được. Nhật ký cho thấy server tự phong và tự hạ chức này ("X được phong Tinh binh", "X trở lại làm Quân sĩ"). Luật phong: CÒN MỞ.

Tóm tắt quyền theo những gì code client kiểm:

| Việc | Quân sĩ | Tinh binh | Thống lĩnh | Quân sư | Chủ soái | Nguồn |
|---|---|---|---|---|---|---|
| Góp (`0x14`) | ✓ | ✓ | ✓ | ✓ | ✓ | `a21` |
| Rời (`0x0f`) | ✓ | ✓ | ✓ | ✓ | — | `a21`, `sqy.f` |
| Nâng cấp (`0x15`), Cáo thị (`0x12`) | — | — | — | ✓ | ✓ | `a21`, `sqy.e` |
| Giải tán / Huỷ giải tán (`0x10/0x11`) | — | — | — | — | ✓ | `a21`, `sqy.g` |
| Mời (`0x09`) | — | — | ✓ | ✓ | ✓ | `b31`, `sqy.b` |
| Đổi chức (`0x0d`), Nhường (`0x0e`) | — | — | — | — | ✓ | `b31`, `sqy.c/d` |
| Trục xuất (`0x0c`) | — | — | — | Quân sĩ, Tinh binh, Thống lĩnh | mọi người trừ Chủ soái | `F46`, `sqy.a` |
| Khởi binh châu (`0x1e`) | — | — | — | — | ✓ | `sqc` "Chỉ Chủ soái mới khởi binh được" |
| Khởi binh Tiễu phỉ / Phỉ tướng (NPC) | — | — | ✓ | ✓ | ✓ | chữ "(Thống lĩnh trở lên)" |
| Duyệt / Từ chối đơn (`0x07/08`) | — | — | ✓ | ✓ | ✓ | chữ `sqbv` "Xét duyệt: Thống lĩnh trở lên duyệt đơn." |

Chưa đo: tab Đơn xin và nút Cách nhận người có ẩn với chức < 2 không (`n12` chọn danh sách tab bằng `sqy.b`). CÒN MỞ.

Lỗi phía client:

- "Bạn không có quyền làm việc này";
- hộp C43: "Hãy chọn một thành viên trước", "Không thể chọn chính mình";
- hộp D44: "Chức không hợp lệ".

Phần server kiểm thật: CÒN MỞ.

## Số và luật

| Luật | Giá trị | Nguồn |
|---|---|---|
| Phí lập | 500 Lượng, cần cấp 30 | sqm.e/f, `sqay.b1` [Đo code + gói 276] |
| Số cờ chọn khi lập | 8 | sqm.d |
| Tên sứ quân | 4–14 ký tự, "chỉ gồm chữ, số và một dấu cách giữa hai từ" | sqm.k/l + chuỗi của `com.mh.ah.sqt`. Giả lập chạy `sqt.a` bị NPE, nên bộ lọc ký tự CÒN MỞ |
| Cách nhận người | 0 Tự duyệt, 1 Xét duyệt, 2 Đóng | `sql.a(I)` 0x22de540 |
| Cấp tối thiểu | 10–300 | `sqbv.b2` "Cấp tối thiểu từ 10 đến 300" |
| Đơn xin hết hạn | 48 giờ | "Đơn quá 48 giờ tự mất." |
| Rời rồi vào lại | chờ 24 giờ, quân lương đã góp không hoàn | hộp Rời; sqad.c khi chưa có sq |
| Nhường Chủ soái | người nhận ở sứ quân từ 3 ngày | hộp Nhường |
| Giải tán | sau 24 giờ, Chủ soái huỷ được trong lúc chờ | hộp A41 |
| Góp | tối thiểu 1.000 Xu một lần; 200 Xu = 1 quân công; tối đa 50 quân công/tuần từ góp; "Góp là mất, không hoàn." | sqm.h/i/j, hộp x37 |
| Cáo thị | tối đa 150 ký tự; thành viên online nhận thông báo | sqm.m, hộp z40 |
| Quân số | 34/40 ở cấp 5 | gói 307 |
| Nâng cấp | cần Thanh thế k, tiêu Quân lương m. Lên cấp 3 tiêu 100.000, cấp 4 150.000, cấp 5 250.000; cấp 5 → 6 cần 29.500 Thanh thế và 350.000 Xu | gói 307 + nhật ký 321 |
| Duy trì | 25.000 Xu/tuần ở cấp 5 (nhật ký có lần trả 15.000). Thiếu lương thì Binh pháp tạm ngưng | gói 307, 321, chuỗi `sqco` |
| Phỉ tướng | sứ quân cấp 3 trở lên | `sqac.a(II)` |
| Mục tiêu tuần | 3 mục; đạt đủ thì +900 Thanh thế (mẫu) | gói 313, 321 |
| Quân nhu | mua bằng quân công, giới hạn theo tuần, món khoá giao dịch, cần ở sứ quân từ 3 ngày | gói 172, `sqcf` |
| Thuế châu | 10.000 + 1.000 × cấp map Xu và 1.000 Thanh thế. Bạch Nham (cấp 50) → +60.000 | `sqc.e`, nhật ký 321 |
| Lịch 12 châu | khởi binh thứ Hai đến thứ Bảy; Công thành Chủ nhật 19:00–21:00 | chuỗi `sqc` |

### 12 châu

Bảng chạy `sqc.b/c/d(I)` với i = 1…12 [Đo code: `rules.txt`]:

| id | Châu | Cấp map | Riêng châu |
|---|---|---|---|
| 1 | Hồng Giang | 20 | +4% Xu khóa nhặt được |
| 2 | Cửu Phong | 30 | +1 lượt Tiễu phỉ mỗi tuần |
| 3 | Lạc Cốc | 40 | +4% Xu khóa nhặt được |
| 4 | Bạch Nham | 50 | Đá rơi 25% (thường 20%) |
| 5 | Phong Nguyên | 60 | +6% Xu khóa nhặt được |
| 6 | Tiên Cốc | 70 | Đá rơi 30% (thường 20%) |
| 7 | Tam Khê | 80 | +1 lượt Tiễu phỉ mỗi tuần |
| 8 | Huyền Hồ | 90 | Đá rơi 30% (thường 20%) |
| 9 | Nguyệt Đàm | 100 | +8% Xu khóa nhặt được |
| 10 | Tân Trạch | 110 | +8% Xu khóa nhặt được |
| 11 | Lam Lĩnh | 120 | +1 lượt Tiễu phỉ và +1 lượt Phỉ tướng mỗi tuần (sứ quân cấp 3 trở lên) |
| 12 | Cổ Phong | 130 | Đá rơi 35% (thường 20%) |

Quyền lợi chung khi giữ châu một tuần (`sqc.e`):

- "Thuế châu vào quỹ: 10.000 + 1.000 x cấp map Xu và 1.000 Thanh thế"
- "Chủ soái nhận 1 Trứng Phượng Hoàng"
- "Dành cho thành viên ở sứ quân từ 3 ngày, từ trước giờ chốt danh sách"

`sqc.g(i)` = "Cờ i+1". Các chuỗi khác của `sqc`:

- "Công thành"
- "Đang trong Công thành, không thể đổi khu. Gặp NPC châu chọn \"Rời Công thành\" để về khu thường"
- "Khởi binh từ thứ Hai đến thứ Bảy. Công thành Chủ nhật 19:00 đến 21:00."
- "Quyền lợi giữ châu (một tuần)"

## Cửa sổ

Lớp chính là `com.g.r.sqi`. Tab ở `sqi.t`: 0 **Tổng quan**, 1 **Thành viên**, 2 **Đơn xin**, 3 **Nhật ký**, 4 **Hoạt động**. Mở tab nào thì `sqi.a(I,Z)` 0x35c5fb4 gửi lệnh tương ứng: `00 / 0b / 06 / 16 / 17`. [Đo code]

### Chưa vào sứ quân

- Ô tìm có gợi ý "Tìm theo tên sứ quân", nút **Tìm** (`blue-bd-2-16`).
- Danh sách sứ quân. Mỗi hàng có cờ, tên, dòng phụ "Cấp d, e/f, <cách nhận>", nút **Xin vào** hoặc **Huỷ đơn**.
- Phân trang `<` "Trang n / m" `>`.
- Nút **Lập sứ quân** (`btn-yellow-bd-16`) và **12 châu**.
- Chữ khi trống / đang tải: "Đang tải danh sách...", "Không tìm thấy sứ quân nào.", "Chưa có sứ quân nào.".
- Vừa rời thì có dòng "Bạn vừa rời sứ quân, còn chờ …" (sqad.c).
- Hộp **Lập sứ quân** (`sqay`): ô tên, chọn cờ (d cờ), dòng phí "<e> Lượng, cần cấp <f>", nút Huỷ.

### Tổng quan (`sqi.p19` 0x35cdc54)

1. Cờ + tên.
2. "Cấp h, n / o quân".
3. "Chủ soái: z".
4. Dòng trạng thái `sqi.a(sqad, J)` 0x35d5db4: s > 0 → "Thiếu lương s tuần"; t = 1 → "Giải tán sau <thời gian>".
5. Các hàng số:
   - **Thanh thế** `sql.b(j,k)` "20.062 / 29.500" + thanh;
   - **Quân lương** "16.011 / 350.000";
   - **Quân công tuần** `sql.a(C,E,F)` "176  (góp 50 / 50)";
   - **Duy trì / tuần** "25.000 Xu", hoặc "Miễn phí" khi r = 0;
   - "Cáo thị: v" ("Cáo thị: (chưa có)").
6. Hàng nút theo chức (`sqi.a21`): xem bảng trong [Chức và quyền](#chức-và-quyền). [Đo code: `fmt.py`, `status.py`, `ui21.py`]

### Thành viên

- Bảng "Thành viên / Cấp / Chức / Quân công".
- Chọn một hàng rồi bấm nút: **Mời**, **Đổi chức**, **Nhường**, **Trục xuất** (`b31`, theo `sqy.b/c/d`).
- Có kênh chat sứ quân (1266).

### Đơn xin

- Hàng: tên, "Cấp X, N phút trước", **Duyệt** (`btn-green-bd-16`), **Từ chối** (`btn-gray-bd-16`).
- Chân: "Đơn quá 48 giờ tự mất." và nút **Cách nhận người** (`sqaq`) mở hộp `sqbv`:
  - ba lựa chọn Tự duyệt / Xét duyệt / Đóng;
  - lời giải thích "Tự duyệt: đủ cấp là vào ngay. Xét duyệt: Thống lĩnh trở lên duyệt đơn. Đóng: chỉ vào bằng lời mời.";
  - ô "Cấp tối thiểu";
  - nút **Lưu** / **Huỷ**.
- Trống: "Chưa có đơn xin nào.".

### Nhật ký

Danh sách "thời gian tương đối + nội dung" (`sql.a(JJ)`: "vừa xong", "3 giờ trước", "hôm qua", "2 ngày trước"). Trống: "Chưa có nhật ký.".

### Hoạt động (`sqar`)

1. Khối lượt:
   - "Còn a / b lượt tuần này" (hoặc "Sứ quân cấp 3 mới đánh được Phỉ tướng");
   - "<loại> đang diễn ra", "Khởi binh: <tên>", "Còn <thời gian>", "Vào ải qua NPC trong doanh trại";
   - khi không có lượt: "Chưa có lượt nào đang diễn ra" và "Gặp NPC Quân Sư Trại trong doanh trại để khởi binh (Thống lĩnh trở lên).".
2. Khối **Mục tiêu tuần**: ba hàng, mỗi hàng "Bạn góp N" + thanh "b / c".
3. Khối **Tranh hùng 12 châu**: "Công thành Chủ nhật 19:00 đến 21:00", nút **Xem** (`blue-bd-2-16`) → `0x1f`.

### Hộp thoại (chữ nguyên văn)

| Hộp | Tiêu đề / ô | Nội dung | Gửi |
|---|---|---|---|
| Mời (B42) | "Mời vào sứ quân", ô "Tên nhân vật" | "Người được mời phải đang online." | `0x09` |
| Đổi chức (D44) | — | "Chức mới cho X (đang là Y)", danh sách `sqy.h` | `0x0d` |
| Nhường | xác nhận | "Nhường chức Chủ soái cho X?\nNgười nhận cần ở sứ quân từ 3 ngày trở lên." | `0x0e` |
| Trục xuất | xác nhận | "Trục xuất X khỏi sứ quân?" | `0x0c` |
| Rời (`sqq`) | xác nhận | "Rời Sứ quân <tên>?\nPhải chờ 24 giờ mới vào được sứ quân khác. Quân lương đã góp không được hoàn." | `0x0f` |
| Giải tán (A41) | "Giải tán sứ quân", ô "Gõ lại tên sứ quân" | "Sứ quân giải tán sau 24 giờ, trong lúc đó Chủ soái huỷ được. Quân lương mất khi …"; gõ sai → "Hãy gõ lại tên Sứ quân <tên>" | `0x10` |
| Huỷ giải tán (`sqn`) | xác nhận | "Huỷ giải tán Sứ quân <tên>?" | `0x11` |
| Cáo thị (z40) | "Cáo thị", ô "Nội dung" | "Tối đa 150 ký tự. Thành viên đang online nhận thông báo." | `0x12` |
| Góp (x37) | "Góp quân lương", ô "Số Xu góp" | "Tối thiểu 1.000 Xu. Mỗi 200 Xu = 1 quân công (tối đa 50 / tuần). Góp là mất, không hoàn."; dưới mức → "Mỗi lần góp tối thiểu 1.000 Xu" | `0x14` |
| Nâng cấp (y39) | xác nhận | "Nâng Sứ quân <tên> lên cấp <h+1>?\nCần <k> Thanh thế, tiêu <m> Xu quân lương."; đã tối đa → "Sứ quân đã đạt cấp tối đa" | `0x15` |
| Cách nhận người (`sqbv`) | xem trên | "Cấp tối thiểu từ 10 đến 300" | `0x13` |
| Lời mời (`sqbs`) | "Lời mời" | "X mời bạn vào", "cấp d, e/f quân", "tự đóng sau N giây" | `0x0a` |
| Chi tiết sứ quân (`sqbg`) | — | xem [sqn](#sqn-chi-tiết-một-sứ-quân-lệnh-2) | `0x04/0x05` |
| Binh pháp (`sqcp`) | xác nhận | "Nghiên cứu X cấp N?\nTiêu M Xu quân lương (đang có L)." | `0x1b` |
| Quân nhu (`sqcf`) | xác nhận | "Mua 1 X với N quân công?\nMón mua về khoá giao dịch." | `0x1d` |
| 12 châu (`sqd`) | xác nhận | ba câu của `sqc.a(I,sqa,II)` ở trên | `0x1e` |

Chuỗi chung:

- "Máy chủ chưa phản hồi. Vui lòng thử lại!" (`sqcu`)
- "Chức năng đang được cập nhật." (`sqct`)
- "Chưa tải được dữ liệu."
- "Đang tải..."

Bảng 12 châu (`com.g.r.sqb`) có thêm "Tranh hùng 12 châu", "Chưa tải được thông tin châu.", "Quyền lợi giữ châu (một tuần): ", "- Riêng châu: ", "- ". Nút có kiểu `btn-yellow-bd-16` / `btn-red-bd-16`.

Doanh trại Hậu cần (`sqcl`) có hai tab **Binh pháp** (`0x1a`) và **Quân nhu** (`0x1c`). [Đo code]

## Còn mở

1. **Lệnh `0x18`, `0x19`**: không có hàm dựng trong `sqx`. Có thể do NPC Doanh trại hay server gửi, hoặc đã bỏ.
2. **Lệnh `0x12` gửi hai lần** trong `sqae.b`.
3. **Trường chưa rõ nghĩa:**
   - `sqad.i, p, q, u, G`;
   - `sqm.b, c, g, p[]`;
   - `sqb.c, g`;
   - `sqz.g, h, i, k, l`;
   - `sqg.a–d`;
   - `sqab.f` (có lẽ là cấp sứ quân cần);
   - `sqah.f`;
   - lệnh 30, 104, 105 (u8);
   - toàn bộ `sqd` (lệnh 106).
4. **Chưa có gói mẫu** cho: lệnh 1, 2, 25, 102, 103, 106, mọi lệnh có kết quả ≠ 0. Cũng chưa có chuỗi lỗi server cho từng lệnh.
5. **Bộ lọc tên sứ quân**: `com.mh.ah.sqt.a` NPE trong giả lập, chưa chạy được.
6. **Đồng hồ "Giải tán sau …"**: chưa thử với `t = 1` và `u` > 0.
7. **Luật server:**
   - công thức Thanh thế cần / Quân lương nâng cấp theo từng cấp (mới có cấp 3–6);
   - quân số tối đa theo cấp;
   - duy trì theo cấp;
   - luật phong Tinh binh;
   - thưởng Tiễu phỉ / Phỉ tướng / Bạch Hổ;
   - hiệu ứng Binh pháp 5–7.

   Cách tìm: đọc thêm phần đuôi gói doanh.jsonl:168, hoặc bắt thêm gói.
8. **Vị trí, cỡ và màu từng phần cửa sổ**: chưa REA, trừ hộp chi tiết `sqbg` (đã REA, xem [sqn](#sqn-chi-tiết-một-sứ-quân-lệnh-2)).
   Cần làm theo `.claude/skills/mock-ui/REA.md` trước khi dựng UI.
9. **Mục tiêu tuần 2**: luật ra số 1.680 của mẫu; điểm năng động nào được tính (mọi nguồn hay chỉ một số).
10. **Lọc từ cấm** ở tên sứ quân, cáo thị, chat sứ quân: client gốc không lọc từ (`sqt.a` chỉ kiểm ký tự, chưa chạy được); server
    gốc có lọc không thì chưa đo.
