# Kỹ năng trong trận (1.1.2, vc9)

Cách game gốc vẽ một lần dùng kỹ năng trong trận, để bên Unity (`games/`) dựng lại từng hiệu ứng. Nguồn duy nhất là binary 1.1.2:
jadx (`captures/apk-1.1.2-vc9/jadx`), mã arm64 trong `libgdx-flashds.so` (`.claude/skills/mock-ui/scripts/native.py`,
`jni/trace.sh`) và các tấm `.fx` trong `games/Assets/GameAssets/vfx/`. Chưa đọc Frida trong trận nào (máy đang dùng để quay
video). Đọc 30/11.

Nhãn: **[bin-Java]** mã Java còn nguyên; **[bin-native]** đọc từ mã arm64 (địa chỉ kèm theo); **[file]** đọc từ tệp `.fx`/`.png`;
**[đường đi]** đọc bằng cách đi tuyến tính qua `sqmx.a74` (theo nhánh rơi xuống ở mọi lệnh rẽ), cần đối chiếu từng nhánh (xem Còn
mở). Giá trị chưa đọc được nằm ở **Còn mở**, không đoán.

Xem thêm: [battle-screen.md](battle-screen.md) (bàn cờ, hai bên, đồng hồ), [events/05-battle.md](events/05-battle.md#s2c-20)
(gói `s2c/20`, các ô bị phá), [events/12-skills-items.md](events/12-skills-items.md#bảng-kỹ-năng) (bảng kỹ năng).

## Tóm tắt

- Mỗi kỹ năng có mã `1000 × hệ + i` (hệ 1 Hỏa, 2 Lôi, 4 Thủy; `i` = 0…8). `s2c/20` vào `sqmx.a74` (0x1466a4c), hàm này rẽ theo mã
  (bảng nhảy 0x5c84a6 / 0x5c84b8 / 0x5c84ca), tạo hiệu ứng bằng `sqmx.a75` (0x148d7f8), đặt tỉ lệ bằng `sqmx.a76` (0x1493b84), rồi
  gọi phản ứng của bên bị đánh (`sqll`). [bin-native]
- Hiệu ứng là lớp con của `com.mh.sqc` (cha `sqfa` → `sqfk`), mỗi lớp một mã. Có tấm `<mã>099.fx` thì dùng tấm đó (bản 1.1.2 luôn có,
  tấm nằm trong gói tải `base-137`), không có thì dùng ảnh cũ nạp qua `sqgp.a(mã)`. [bin-native]
- Mỗi tick 40 ms: hiệu ứng chạy `b_()` (máy trạng thái nhỏ: chờ, bay, nổ, tắt), rồi tăng bộ đếm tick của động tác. Vẽ bằng
  `sqdx.a(sql, động tác, bước, A + x, B + y, h, E)`: `h = 2` là lật ngang, `E` là cờ neo. [bin-native]
- Điểm đặt hiệu ứng tính theo **thân nhân vật**, không theo bàn cờ, trừ các hiệu ứng rơi vào từng ô bị phá. Đòn từ trên cao bay chéo
  45°: bắt đầu ở `(đích.x ∓ 180, đích.y − 180)`. [bin-native]
- Không có rung màn, chớp màn hay di chuyển camera. Hiệu ứng có thể phóng to quanh điểm đích (`sqc.a`). [bin-native]
- Ba kỹ năng kiếm 1003, 2005, 4004 không có lớp hiệu ứng: chúng dùng `sqef` (6 vụ nổ `sqke`) và một vết chém `sqei`. Các tấm
  `1003099`, `2005099`, `4004099` có trong gói nhưng không có mã nào nạp. [bin-native]
- Kỹ năng tăng/giảm chỉ số (1002, 2001, 2002, và hiệu ứng phụ của 2004, 4002) chỉ thêm một biểu tượng `sqop` (tấm `9216`) trên đầu
  nhân vật. [bin-native]

## Đơn vị và cách vẽ chung

- **Tick** = 40 ms (`com.mh.sqes`, xem [battle-screen.md](battle-screen.md)). Mọi thời gian dưới đây tính bằng tick.
- **Nạp tấm.** `sqc.b(mã)` (0x6dc58c) gọi `sqdw.a(mã·1000 + 99)`: `mul` với 0x3e8 rồi `add 0x63` ở 0x6dc6cc–0x6dc6d4. Quét cả
  binary, chỉ chỗ này dựng số đó. Có tấm thì `sqc.a(sqdx)` gán `sqfa.n` và gọi `sqfa.a(sqdx, 0)` (0xc132bc): `m[i]` = bảng tick của
  động tác `i`, `l = 0`, `C, D` = hộp động tác ÷ số chia, `E` = byte neo của động tác 0. [bin-native]
- **Trường của `sqfa`/`sqfk`:** `A, B` vị trí; `p, q` đích (`f(II)`); `r, s` tốc độ (`e(II)` hoặc gán thẳng); `h` lật (`e(I)`);
  `E` neo (`a_(I)`); `F` đang chạy; `l` động tác; `o` tick trong động tác. [bin-native]
- **Đổi động tác** `sqfa.b_(n)` (0xc307d0): khi `n ≠ l` thì `o = 0`, `l = n`, và tính lại `C, D` theo động tác mới. `E` không đổi
  theo, chỉ đổi khi gọi `a_(int)`. `sqfa.g(-1)` đặt `o = −1` (tick sau thành 0). [bin-native]
- **Hết động tác** `sqfa.c_()` (0xc350f4) = `o ≥ len(m[l]) − 1`. [bin-native]
- **Tốc độ** `sqfk.b(a, b, n)` (0xc63974) = `|b − a| > n ? |b − a| / n : 1` (chia nguyên). **Đi tới đích:** `g(tx, v)` (0xc63c8c)
  dời `A` về phía `tx` một đoạn `v`, quá thì dừng đúng `tx`, trả về `A == tx`; `h(ty, v)` (0xc64cb4) làm vậy với `B`;
  `c(tx, ty, vx, vy)` (0xc63410) = `g && h`. [bin-native]
- **Neo `E`** (đọc ở 0xb115a0 trong `sqdx.a9` 0xb1053c): bit 1 → `x −= w/2`, không thì bit 8 → `x −= w`; bit 2 → `y −= h/2`, không
  thì bit 32 → `y −= h`. `w, h` là hộp động tác ÷ số chia. Ví dụ 3 = giữa, 6 = trái + giữa dọc, 10 = phải + giữa dọc, 33 = giữa
  ngang + đáy, 36 = trái + đáy, 40 = phải + đáy. [bin-native] Giống `FxAction.Origin` bên Unity, nhưng neo lấy từ `E` chứ không từ
  byte neo của động tác.
- **Lật `h`**: truyền tiếp làm phép biến đổi vùng ảnh; `h = 2` là gương ngang (kiểu J2ME `TRANS_MIRROR`). Bị ép về 0 khi
  `sqdv.c()` của động tác đúng (0xb10e58). `FxView` bên Unity đã có lật. [bin-native]
- **Ngẫu nhiên** `sqtf.a()` = `Random.nextInt()` (có dấu, nên `% n` có thể âm), `sqtf.a(n)` = `nextInt(n)`, mầm `currentTimeMillis`
  (0x1966a14). Không lặp lại được từng lần; remake chỉ cần đúng khoảng. [bin-native]

## Kỹ năng → hiệu ứng

`a75` rẽ theo mã (bảng 0x5c84dc cho 1000–1008, 0x5c84ee cho 2000–2008, 0x5c8500 cho 4000–4008); mã không có lớp thì trả −1, không
tạo gì (0x14911c0). [bin-native] Tấm và bảng tick đọc từ `games/Assets/GameAssets/vfx/skills/<mã>099.fx.bytes`. [file]

| Mã | Tên | Lớp | Tấm | Nhánh `a74` |
|---|---|---|---|---|
| 1000 | Hỏa Cầu Thuật | `sqnr` | 1000099 | 0x146d75c |
| 1001 | Hỏa Kiếm Thuật | `sqns` | 1001099 | 0x146f210 |
| 1002 | Đại Lực Công | không (biểu tượng `sqop` 1 = kiếm) | `9216` | 0x1470700 |
| 1003 | Liệt Hỏa Chi Kiếm | không (`sqef` + `sqei`) | `9201`, ảnh cũ 1003003…5 | 0x14708fc |
| 1004 | Phích Lịch Hỏa Sư | `sqnt` (+ 6 `sqke(0)`) | 1004099, `9201` | 0x1470ae0 |
| 1005 | Hỏa Long Chưởng | `sqnu` (+ 6 `sqke(0)`) | 1005099, `9201` | 0x1470bc8 |
| 1006 | Thiên Hỏa Kích | `sqnv` (con `sqnr`) | 1006099 | 0x1470cb0 |
| 1007 | Dung Nham Địa Ngục | `sqnw` | 1007099 | 0x1470d98 |
| 1008 | Hỏa Phụng Liêu Nguyên | `sqnx` | 1008099 | 0x1470e80 |
| 2000 | Xích Lôi Công | `sqny` | 2000099 + ảnh 2000002, 2000003 | 0x146d85c |
| 2001 | Kim Cang Hộ Thể | không (biểu tượng 0 = khiên) | `9216` | 0x14710f8 |
| 2002 | Lôi Thần Nhập Thể | không (biểu tượng 2 = sét) | `9216` | 0x14712f4 |
| 2003 | Lôi Tiễn Công | `sqnz` (con `sqnr`) | 2003099 | 0x14714f4 |
| 2004 | Chấn Lôi Ma Công | `sqoa` (+ biểu tượng 3 = đầu lâu khi giảm thủ trúng) | 2004099, `9216` | 0x14715dc |
| 2005 | Huyết Lôi Loạn Trảm | không (`sqef` + `sqei`) | `9202` | 0x14716a8 |
| 2006 | Bách Lôi Uy Vũ | `sqob` | 2006099 | 0x147188c |
| 2007 | Thiên Lôi Oanh Kích | `sqoc` | 2007099 | 0x1471958 |
| 2008 | Liên Hoàn Lôi Cầu | `sqod` | 2008099 | 0x1472e68 |
| 4000 | Băng Tiễn Thuật | `sqoe` (con `sqnr`) | 4000099 | 0x146d75c (chung 1000) |
| 4001 | Hàn Lưu Thánh Thủy | `sqof` | 4001099 | 0x146d660 |
| 4002 | Độc Thủy Ám Thuật | `sqog` (+ biểu tượng 3) | 4002099, `9216` | 0x146d918 |
| 4003 | Băng Đao Kích | `sqoh` | 4003099 | 0x1470ae0 (chung 1004) |
| 4004 | Nghịch Thủy Hàn Kiếm | không (`sqef` + `sqei`) | `9203` | 0x146d9fc |
| 4005 | Băng Long Chưởng | `sqoi` (con `sqnu`, + 6 `sqke(2)`) | 4005099, `9203` | 0x1470bc8 (chung 1005) |
| 4006 | Tuyết Sơn Áp Đỉnh | `sqoj` (con `sqoe`) | 4006099 | 0x146dbe0 |
| 4007 | Bách Băng Chi Kiếm | `sqok` (con `sqnw`) | 4007099 | 0x146dcc8 |
| 4008 | Mưa Sao Băng | `sqoe` (như 4000) | 4000099 | 0x146d75c (chung 1000) |

Mã hiệu ứng và mã tấm nạp ảnh cũ ghi trong hàm dựng Java của từng lớp (`b(1000)`, `sqgp.a(1000)`…; `com.mh.o.sqt`: 2003, 2004,
2007, 2008). [bin-Java]

## Một lần dùng kỹ năng

1. `s2c/20` đến → `sqmx.a74`. Đầu hàm (trước chỗ rẽ 0x146d618):
   - `w21` = bên dùng kỹ năng; bên bị đánh `t = ~w21 & 1` (0x146ce68). [bin-native]
   - Hộp của mỗi bên: `int[4] {A, B, C, D}` của `sqll.a[i]` (lớp `sqeb`, lấy qua `d_()`, `l()`, `m()`, `n()`), tức x, y, rộng, cao
     (0x146b2bc–0x146cba8). Tâm hộp = `(x + w/2, y + h/2)`, đáy = `y + h`. [bin-native]
   - Tỉ lệ: `s11 = sqll.b(t)` (0x146cfb0), `s12 = sqll.b(bên dùng)` (0x146d2c4), `s10 = sqmx.o` (mặc định 1.0, 0x146d44c). [bin-native]
   - Độ lệch chéo `w24 = (w21 == 0) ? 180 : −180` (`cneg` ở 0x1466ff8). [bin-native]
   - Nửa ô `sqmx.x()` = `sqmx.m >> 1` = 21 (ô 42). [bin-native]
2. `a75(start, mã, x1, y1, x2, y2, trễ)`: tìm trong danh sách `sqmx.H` từ chỉ số `start` một hiệu ứng cùng mã đang rảnh (`y()` sai,
   `a()` = mã) để dùng lại; không có thì tạo mới theo bảng trên. Rồi gọi `sqc.a(x1, y1, x2, y2, trễ)` (0x149215c) và `sqc.a(mã)`
   (gán `sqc.d`, 0x149308c). Trả chỉ số trong `H`. [bin-native]
3. `a76(chỉ số, tỉ lệ, bx, by)` (0x1493b84): gán `sqc.a = tỉ lệ`, `sqc.b = bx`, `sqc.c = by`. Điểm xoay luôn là điểm đích. [bin-native]
4. Mỗi tick, `sqmx.A38` chạy các hiệu ứng đang bật. Lúc vẽ (`sqmx.a40`, 0x14219d0–0x1423028), với mỗi hiệu ứng trong `H`: nếu
   `sqc.a ≠ 1` thì `sqmx.a26` (0x13ee3bc) đặt ma trận `translate(bx, f(by)) · scale(a, a, 1) · translate(−bx, −f(by))`, vẽ, rồi `a27`
   trả ma trận cũ. [bin-native]
5. Phản ứng của bên bị đánh: `sqmx.c(i, j, k)` (0x1453a98) = `sqmx.a(i, j, k, false)`; `sqmx.a(i, j, k, z)` (0x1453db0) =
   `sqll.a(i, j, z)` rồi `sqll.g(k)`. Xem [Phản ứng của hai bên](#phản-ứng-của-hai-bên). [bin-native]

### Toạ độ theo thân nhân vật

- `sqmx.d(i, v)` (0x1494b00) = `round(cx + (v − cx) · sqll.b(i))`, với `cx = A + C·0.5` của `sqll.a[i]`. [bin-native]
- `sqmx.e(i, v)` (0x1495854) = `round(dy + (v − dy) · sqll.b(i))`, với `dy = B + D` (chân). [bin-native]
- Nghĩa là toạ độ trong hộp nhân vật được co theo tỉ lệ của nhân vật đó, quanh điểm giữa chân. Ký hiệu dưới đây: `T` = điểm trên bên
  bị đánh, `Tx = d(t, x + w/2)`; `Ty = e(t, y + h/2)` hoặc `e(t, y + h)` khi ghi "chân"; `ô` = `(sqbl.b(viên.A) + 21,
  sqbl.c(viên.B) + 21)` của từng ô trong danh sách ô bị phá của `s2c/20`.

### Từng kỹ năng trong `a74` [đường đi]

| Mã | Hiệu ứng tạo bằng `a75` | Tỉ lệ `a76` | Phản ứng |
|---|---|---|---|
| 1000, 4000, 4008 | 1 cái từ `(Tx − w24, Ty − 180)` tới `T`, trễ 10 (0x14788f0); rồi mỗi ô bị phá 1 cái từ `(ô.x − w24, ô.y − 180)` tới `ô`, trễ `10 + rand(15)`, riêng 4008 `rand(20)` (`cmp 0xfa8` ở 0x147db5c; gọi ở 0x147e12c) | cái đầu `s11`, các ô `s10` | `sqmx.a(t, 32, 22, false)` (0x147b41c) |
| 1001 | mỗi ô 1 cái, đầu = đích = `(b(viên.A), c(viên.B))`, trễ `[sp,0x3c] − 5` (0x14704fc) | `s10` | không |
| 1004, 4003 | 1 cái, đầu = đích = `(Tx, Ty chân)`, trễ 10 (0x147c534) | `s11` | `sqll.c(t, 10)` (0x14867c8), `sqmx.c(t, 15, 16)` (0x14884b4) |
| 1005, 4005 | 1 cái từ `a79(C, T, f)` (một điểm giữa hai bên) tới `T`, trễ 4 (0x1486c38) | `s11` | `sqmx.c(t, 26, 16)` (0x14896c8) |
| 1006 | 1 cái từ `(Tx − w24, Ty chân − 180)` tới đó, trễ 10 (0x14799c0); mỗi ô từ `(ô.x − w24, ô.y − 180)`, trễ `rand(7) + 4` (0x1481968) | `s11`, rồi `s10` | `sqmx.c(t, 36, 26)` (0x147c790) |
| 1007 | 1 cái tại `(Tx, Ty chân)`, trễ 10 (0x1479b6c); mỗi ô tại `ô`, trễ `rand(7) + 10` (0x1482ca8) | `s11`, rồi `s10` | `sqmx.c(t, 30, 11)` (0x147c944) |
| 1008 | trước hết `sqmx.c(t, 10, 4)` (0x1471078); mỗi ô tại `ô`, trễ 10 (0x147cc58) | `s10` | như bên trái |
| 2000 | chưa đi tới `a75`; thấy `a79` nội suy giữa các ô và `T` (0x1484494, 0x1484970) | | Còn mở |
| 2003 | như cái đầu của 1000: `(Tx − w24, Ty − 180) → T`, trễ 10 (0x147a058) | `s11` | `sqmx.c(t, 36, 26)` (0x147e59c) |
| 2004 | 1 cái từ `a79(C, T')` tới `T' = (d(t, cx − 60), e(t, y + h/2 + 6))`, trễ 10 (0x1488ae0) | `s11` | `sqmx.c(t, 20, 10)` (0x148987c); nếu `sqce.i()` đúng (giảm thủ trúng) thì `sqmx.a69(t, 1, false, false)` = đầu lâu (0x148c638) |
| 2006 | cái đầu dùng `rand(150)` và hộp `±12`, trễ 6 (0x14870f0); mỗi ô dọc hàng, trễ 6 (0x148a7d8) | `s11`, rồi `s10` | `sqmx.c(t, 16, 10)` (0x1489440) |
| 2007 | mỗi ô từ `(b(A), c(B) − 21)`, trễ `[sp,0x1c] + rand(10) + 10` (0x1472b90) | `s10` | |
| 2008 | 1 cái, `x1 = y1 = 0`, đích `T`, trễ 0 (0x147a5b4); rồi với mỗi ô, một `sqod.e[i]` được đặt bằng `a_(lerp(ô, T))` và `d` = số ô (0x1486234, 0x1488210) | `s11` | |
| 4001 | 1 cái trên bên dùng tại `(d(c, x + w/2), e(c, y + h − 10))`, trễ 10 (0x1478004) | `s12` | `sqll.g(10)` (0x147c2ac) |
| 4002 | 1 cái từ `a79(C, T)` tới `(Tx, e(…) + 6)`, trễ 10 (0x147f408) | `s11` | `sqmx.a69(t, 1, false, false)` = đầu lâu (0x1485960) |
| 4006 | `(Tx, Ty − 180) → T`, trễ 0 (0x147945c); mỗi ô `(ô.x, ô.y − 180) → ô`, trễ `rand(15) + 10` (0x14803ec) | `s11`, rồi `s10` | `sqmx.c(t, 20, 10)` (0x147c12c) |
| 4007 | mỗi ô, trễ `rand(15) + 10` (0x146eed8) | `s10` | |
| 1002 / 2001 / 2002 | không tạo hiệu ứng; `sqmx.a69(bên dùng, loại, true, true)` với loại 1 / 0 / 2 (0x14708f4, 0x14712ec, 0x14714ec) | | biểu tượng |
| 1003 / 2005 / 4004 | không qua `a75`; `sqmx.k(bên dùng)` (0x1460680) | | xem [Kỹ năng kiếm](#kỹ-năng-kiếm-1003-2005-4004) |

`a79(a, b, f)` (0x1496594) = `round(b + (a − b) / f)` khi `0 < f`; giá trị `f` ở từng chỗ gọi chưa đọc (Còn mở). [bin-native]

## Giải phẫu từng hiệu ứng

Các số hộp, khung và bảng tick là của tấm `.fx` (đơn vị điểm ảnh tấm, trước khi chia cho số chia). "Động tác N" là động tác N của tấm
kỹ năng đó. [file] Logic là [bin-native], địa chỉ kèm theo.

### `sqnr`: 1000 Hỏa Cầu Thuật (và lớp con)

- **Đặt** `a(x1, y1, x2, y2, trễ)` (0x16ab410): đích `(x2, y2)`, vị trí `(x1, y1)`; `x1 < x2` thì `h = 2` (lật), không thì 0. Có tấm:
  động tác 0. `r = b(x1, x2, 10)`, `s = b(y1, y2, 10)` nên bay khoảng 10 tick. `F = 1`, `f = trễ`.
- **Tick** (0x16ad220): `f ≥ 1` thì `f−−`, chưa làm gì. Không thì: động tác 0 (bay) → `c(p, q, r, s)`; tới nơi thì `a_(3)` (`E = 3`,
  giữa) rồi động tác 1 (nổ). Động tác 1 hết (`c_()`) → `F = 0` (0x16ae2b0).
- **Vẽ** (0x16af08c): không vẽ khi `f > 0`.
- **Tấm 1000099:** động tác 0 hộp 248×236, neo 33, bảng `[0]`: chỉ bước 0 (khung 260×260 lệch 4, −24) được vẽ, bước 1–5 không dùng.
  Động tác 1 hộp 312×300, neo 3, bảng `{0,0,1,1,1,2,2,3,3,3,4,4,4}` (13 tick).
- `sqnr.b_(I)` (0x16aaf74) luôn đặt `o = 0` sau khi đổi động tác.

| Lớp | Mã | Tấm | Khác `sqnr` |
|---|---|---|---|
| `sqnv` | 1006 | 1006099 | `a_(I)` (0x16c2274) luôn đặt `E = 33`. Vẽ (0x16c2578): động tác 1 vẽ qua `sqc.a(sql, bước, x, y)` (0x6dd388) với `h = 0` và neo = `sqc.d` = 1006. Động tác 0 hộp 324×300 neo 33; động tác 1 hộp 324×944 neo 36, `{0,0,1,1,2,2,3,3,3}` |
| `sqnz` | 2003 | 2003099 | không khác. Động tác 0 300×300 neo 33; động tác 1 504×468 neo 3, `{0,0,1,1,2,2,3,3,3}` |
| `sqoe` | 4000, 4008 | 4000099 | `b_(1)` gọi thêm `a_(3)` (0x170dcb8). Động tác 0 228×272 neo 33; động tác 1 340×392 neo 3, `{0,0,1,1,2,2,2}` |
| `sqoj` | 4006 | 4006099 | như `sqoe`. Động tác 0 332×368 neo 33; động tác 1 896×828 neo 3, 7 tick |

### `sqns`: 1001 Hỏa Kiếm Thuật

- Hàm dựng `a_(3)` (`E = 3`), không lật. [bin-Java]
- **Đặt** `a(x, y, _, _, trễ)` (0x16b0338): vị trí `(x, y)`, `o = 0`; `trễ > 0` → động tác 0 (rỗng, `[-1]`), không thì động tác 1.
  `F = 1`, `e = trễ`.
- **Tick** (0x16b0e68): `e ≥ 1` → `e−−`, về 0 thì động tác 1. Động tác 1 hết → `F = 0`.
- **Tấm 1001099:** động tác 1 hộp 240×240, neo 3, `{0,0,1,1,2,2,3,3,4,4,4}` (11 tick, khung lớn dần 56 → 256).
- Đây là vòng lửa trên từng ô biến thành Kiếm lửa (ô đi kèm danh sách ô của `s2c/20`, xem
  [05-battle](events/05-battle.md#s2c-20)).

### `sqnt`: 1004 Phích Lịch Hỏa Sư

- **Đặt** `a(_, _, tx, ty, _)` (0x16b2950), chỉ dùng tham số 3, 4. `F = 1`.
  - `tx < sqfr.e / 2` (nửa màn): `h = 2`, `E = 36`, `p = tx − 20`. Không thì `h = 0`, `E = 40`, `p = tx + 20`.
  - Vị trí cuối `A = p`, `B = ty`; `f = tx`, `g = 1`; động tác 1.
- **Tick** (0x16b4af8):
  - Mỗi tick, 6 `sqke` chạy trước.
  - Động tác 1 ở tick `o == 11` (= 16 − 5): đặt 6 vụ nổ thành 3 cặp, `k = 0…2` (0x16b63d0–0x16b77f8):
    `e[2k].a(f − 10 + rnd % 5, Y + rnd % 10, nextInt(6))`, `e[2k+1].a(f + 10 + rnd % 5, Y + rnd % 10, nextInt(6))`, với
    `Y` = `B − 10`, `B − 35`, `B − 60`.
  - Động tác 1 hết → động tác 0 và `o = −1`. Ở động tác 0, khi không còn `sqke` nào chạy → `F = 0` (0x16b8790).
- **Vẽ** `a(sql)` (0x16b88cc): 6 `sqke` trước (nằm dưới), rồi đòn chính.
- **Tấm 1004099:** động tác 1 hộp 576×468, neo 40, `{0,0,0,1,1,2,2,3,3,4,4,5,5,6,6,6}` (16 tick).

### `sqnu`: 1005 Hỏa Long Chưởng, `sqoi`: 4005 Băng Long Chưởng

- `sqoi` chỉ khác tấm (4005099) và vụ nổ `sqke(2)` (tấm `9203`) thay cho `sqke(0)` (`9201`). [bin-Java]
- **Đặt** `a(x1, y1, tx, _, t)` (0x16ba1d4):
  - `x0 = x1 − 60`, vị trí `(x0, y1)`.
  - `x0 < tx` → `h = 0`, `p = tx`; không thì `h = 2`, `p = tx − 50`.
  - `E = 6` (trái, giữa dọc); `g = tx`, `r = 0`, `u = 0`; lưu `t`. Cuối cùng luôn vào động tác 1 (0x16bbb04). `F = 1`.
- **Tick** (0x16bbd64):
  - 6 `sqke` chạy.
  - Động tác 1 (luồng chưởng): `u++`, `r += u` (tốc độ 1, 3, 6, 10…), `g(p, r)` dời `A`. Tới nơi: 3 cặp vụ nổ ở
    `x = g ∓ 10 + rnd % 5`, `y = B + 30 − 25k + rnd % 10`, trễ `nextInt(6)`; rồi động tác 0.
  - Động tác 0: nếu `t ≥ 1` thì `t−−`, về 0 thì động tác 1 lại. Nếu `t < 1` và không còn `sqke` nào chạy → `F = 0`.
- **Vẽ** (0x16c00bc): `sqke` dưới, luồng chưởng trên.
- **Tấm 1005099:** động tác 1 hộp 932×396, neo 6, `{0,0,1,1,2,2,2}`, không lặp (giữ khung cuối khi còn bay). 4005099: 852×348, neo 6.

### `sqnw`: 1007 Dung Nham Địa Ngục, `sqok`: 4007 Bách Băng Chi Kiếm

- **Đặt** `a(x, y, _, _, trễ)` (0x16c5b70): `trễ ≥ 1` → động tác 1 (rỗng), không thì động tác 0. `f = trễ`, `o = 0`, `s = 1`.
  `A = x − C/2`, `B = y − D` (giữa ngang, đáy ở `y`). `F = 1`.
- **Tick** (0x16c6b80): `f ≥ 1` → `f−−`. Hết chờ mà đang động tác 1 → động tác 0. Động tác 0 hết → `F = 0`.
- **Vẽ:** vẽ chung, `E` = byte neo động tác 0 = 0 (trên-trái).
- **Tấm 1007099:** động tác 0 hộp 620×504, không lặp, `[3,3,1,1,0,0,2,2,2,4,4,4]` (12 tick). **4007099:** động tác 0 792×800,
  `[0,0,1,1,1,2,2,3,3,3,4,4,4]`; động tác 1 hộp 528×532, nên khi có trễ, `C, D` lúc đặt lấy theo hộp này (đọc đúng như mã,
  0x16c65ec–0x16c690c).

### `sqnx`: 1008 Hỏa Phụng Liêu Nguyên

- **Đặt** `a(x, y1, _, y2, _)` (0x16c97ac): động tác 0, `o = 0`, `s = 1`. `A = x − C`, `B = y1 − D` (mép phải ở `x`, đáy ở `y1`;
  `sub w3, w21, w24` ở 0x16ca21c, không chia 2). Đích `p = x − C`, `q = y2 − D`. `F = 1`. Không có trễ.
- **Tick** (0x16ca9b8): động tác 0 hết → động tác 1. Động tác 1: `s += 2` (0x16cb150), `h(q, s)`: rơi thẳng xuống, nhanh dần 3, 5,
  7… mỗi tick. Tới nơi → `F = 0` (0x16cb8f0).
- **Tấm 1008099:** động tác 0 hộp 380×780, `[0,0,0,0,1,1,1,2,2,2,3,3,3,4,4,4,5,5,5,6,6,6,7,7,8,8]` (26 tick, đứng yên); động tác 1
  một bước, khung 0 (184×168).

### `sqny`: 2000 Xích Lôi Công

- Hàm dựng luôn gọi `sqgp.a(2000)`: `E[0]` = ảnh 2000002, `E[1]` = ảnh 2000003 (0xd11b48, 0xd12344); `x = E[0].rộng >> 1`,
  `y = E[1].rộng >> 1`; `E = 3`. [bin-Java + bin-native]
- **Đặt** `a(_, _, _, _, đời)` (0x16d0d54): `f = 1`, `F = 1`, `t = đời`, `u = 5`. Danh sách điểm đến từ `a(int[] xs, int[] ys)`
  (0x16d1508).
- **Tick** (0x16d1a0c): `u > 0` → `u−−`; không thì `f++` (nếu còn điểm), `u = 5`: mỗi 5 tick (200 ms) hiện thêm một tia. `t ≥ 1` →
  `t−−`, về 0 thì `F = 0`. Nhấp nháy: `v` đổi 0 ↔ 1 mỗi 2 tick.
- **Vẽ** (0x16d3c7c): với `i < f`, tia lửa động tác 0 của tấm tại `(d[i], e[i])` (2 bước, `[0,0,1,1]`, lặp, neo 3); và đoạn sét từ
  điểm `i` tới `i + 1`, vẽ bằng `E[0]` (nửa khung theo `v`, neo 20) và `E[1]`; chọn kiểu đoạn theo lệch x, y với ngưỡng ±28.
- **Tấm 2000099:** động tác 0 hộp 96×100, neo 3, `[0,0,1,1]`.

### `sqoa`: 2004 Chấn Lôi Ma Công

- Hàm dựng: `H = int[10]`, `N = int[9]`, `O = int[246]`, `F = 0`. [bin-Java]
- **Đặt** `a(x1, y1, x2, _, _)` (0x16dd908): vị trí `(x1, y1)`; `H[4..5] = x1 + (x2 − x1)/3` (nhân 0x55555556 ở 0x16de040),
  `H[5..9] = x2`; `x2 > x1` → `h = 0`, `E = 6`, không thì `h = 2`, `E = 10`; `o = −1`; `F = 1`.
- **Tick** (0x16dfa54): động tác hết → `F = 0`. **Tấm 2004099:** động tác 0 hộp 440×440, neo 6, không lặp,
  `[0,0,1,2,2,2,2,2,2]`.
- **Vẽ** (0x16dff24): bước 0, 1 vẽ thẳng; bước 2 (đuôi dài) dựng tia sét: `a7(sqdx, sqdv, N)` (0x16e52cc), `a8(N, A, B, h, H[o], O)`
  (0x16ea970), rồi vẽ từng mảnh 4 số trong `O`. Đầu tia tới `H[o]`: một phần ba đường ở tick 4, tới đích từ tick 5.

### `sqob`: 2006 Bách Lôi Uy Vũ

- **Đặt** `a(x1, y1, x2, y2, trễ)` (0x16f3aa8): `x1 < x2` → `h = 0`, `E = 10`, lệch +54; không thì `h = 2`, `E = 6`, lệch −54
  (0x16f4228 / 0x16f42bc). `f = trễ`: có trễ → động tác 2 (rỗng), không thì 0. Vị trí `(x1 + lệch, y1)`, đích `(x2, y2)`.
  `r = |A − x2| / 6`, tối đa 30. `F = 1`.
- **Tick** (0x16f5508): động tác 2: `f−−`, về 0 → động tác 0. Động tác 0: `g(p, r)` (chỉ đi ngang); tới nơi → động tác 1. Động tác 1
  hết → `F = 0` (0x16f5ddc).
- **Vẽ** (0x16f6a10): mỗi khung lấy `C, D` theo mảnh hiện tại rồi vẽ chung.
- **Tấm 2006099:** động tác 0 hộp 344×276, neo 10, không lặp, `[0,0,1,1,2,2]`; động tác 1 `[0,0,1,1,2,2,2]`.

### `sqoc`: 2007 Thiên Lôi Oanh Kích

- **Đặt** `a(x, y, _, _, trễ)` (0x16fb900): có tấm thì vị trí `(x, y)` (hình phụ `g` chỉ có khi thiếu tấm); `t = trễ`; có trễ →
  động tác 1 (rỗng), không thì 0; `F = 1`. Hàm dựng `E = 33`.
- **Tick** (0x16fdb20): `t ≥ 1` → `t−−`, về 0 → động tác 0. Động tác 0 hết → `F = 0`.
- **Tấm 2007099:** động tác 0 hộp 212×1056, neo 33, `[0,0,1,1,2,2,3,3,4,4,5,5,5]` (cột sét cao, đáy ở ô).

### `sqod`: 2008 Liên Hoàn Lôi Cầu

- Hàm dựng: 36 hình con `e[i]` cùng tấm, `E = 3`, ẩn. [bin-Java]
- **Đặt** `a(x1, y1, x2, y2, _)` (0x17046f4): vị trí `(x1, y1)`, đích `(x2, y2)`, động tác 0 (rỗng), `F = 1`. `a74` đặt `d` (số
  hình con) và vị trí từng `e[i]` trên ô bị phá.
- **Tick** (0x1704ea8), mỗi tick chạy `e[i]` với `i < d`, rồi theo `l` (0x1705818):
  - `l == 0`: `g = 5`; mỗi hình con hiện, động tác 1, đích `(p + R % 60, q + R' % 60)`, thời gian bay `n = 7 + rand(10)`, tốc độ mỗi
    trục `max(1, |Δ| / n)` (0x1709908, 0x170a840, 0x170aa78). Hiệu ứng sang động tác 1.
  - `l == 1`: `g−−` (5 tick tụ sét); về 0 thì mọi hình con và hiệu ứng sang động tác 2.
  - `l == 2`: hình con bay bằng `c(tx, ty, vx, vy)`; tới nơi chơi động tác 3, hết thì ẩn. Không còn hình con nào → `F = 0`
    (0x170b44c).
- **Vẽ** (`a3`): chỉ vẽ `e[0..d−1]`, hiệu ứng chính không vẽ.
- **Tấm 2008099** (hộp 216×212, neo 3, không lặp): động tác 1 `[0,0,1,2,2,2]`, 2 `[0]`, 3 `[0,0,1,1,1]`.

### `sqof`: 4001 Hàn Lưu Thánh Thủy (hồi máu)

- **Đặt** (0x170ec1c): vị trí `(x, y)`, `o = −1`, `F = 1`. Hàm dựng `E = 33`. **Tick:** hết động tác → `F = 0`.
- **Tấm 4001099:** động tác 0 hộp 344×732, neo 33, `[0,0,1,1,2,2,3,3,4,4,5,5]` (12 tick = 0,48 s).

### `sqog`: 4002 Độc Thủy Ám Thuật

- **Đặt** (0x1710280): `x1 < x2` → `h = 0`, `E = 10`, `x1 += 26`; không thì `h = 2`, `E = 6`, `x1 −= 26` (0x17103a8). Động tác 0,
  vị trí `(x1', y1)`, đích `(x2, y2)`, `r = |x2 − x1'| / 6` (0x1711108, không có mức tối thiểu), `F = 1`. Chỉ đi ngang (~6 tick).
- **Tick** (0x17113f4): động tác 0 → `g(p, r)`, tới nơi → động tác 1; động tác 1 hết → gọi một hàm với 0 ở 0x1711c4c (chưa gỡ tên,
  có lẽ `d(false)`).
- **Tấm 4002099** (neo 10): động tác 0 hộp 240×128 `[0,0,1,1,2,2,2]`; động tác 1 hộp 160×84 `[0,0,1,1,2,2,3,3]`.

### `sqoh`: 4003 Băng Đao Kích

- **Đặt** (0x1712ec0), dùng tham số 3, 4 làm `(x, y)`: `x < sqfr.e / 2` → `h = 2`, không thì 0. Vị trí `(x, y)`, `o = −1`, `F = 1`.
  Hàm dựng `E = 33`. **Tick:** hết động tác → `F = 0`.
- **Tấm 4003099:** động tác 0 hộp 584×584, neo 33, `[0,0,0,0,1,1,1,2,2,3,3,4,4,5,5,5]` (16 tick).

### Vụ nổ phụ `sqke`

- Tấm `9201 + v` (`v` ngoài 0…2 thành 0): 9201 lửa, 9202 sét (dùng ở 2005), 9203 băng. Không có tấm thì `mini_explosion_fire.png`,
  `_p`, `_b` (`sqke.f`, 0x104419c). [bin-Java + bin-native]
- `a(x, y, c)` (0x10459a4): vị trí, `F = 1`, chờ `c`; `c > 0` thì động tác 0 (rỗng), không thì động tác 1. `b_` (0x104634c): chờ
  hết → động tác 1; động tác 1 hết → `F = 0`. [bin-native]
- Tấm 9201/9202/9203: động tác 1 hộp 192×192, neo 3, `{0,0,1,1,2,2,3,3,3}` (9 tick). [file]

## Kỹ năng kiếm (1003, 2005, 4004)

- `a74` gọi `sqmx.k72(bên dùng)` (0x1460680): tắt `sqjr.f` nếu `sqjr.a(side, 0).b()`; `U[side] = new sqef(side, sqmx)`; dựng hộp
  `{A, B, C, D}` của hai bên; `v = h / 2` với `h` là trường của `sqcc` của bên dùng; gọi `sqef.a(v, sqll.a[...], hộp.x + hộp.w/2,
  hộp.y + hộp.h/2)` (0x1465900) rồi `sqmx.j71(side)`. [bin-native]
- `sqef.a(v, _, x, y)` (0xb8b260): 6 `new sqke(v)` thành 3 hàng `k = 0…2` ở `y + 30 − 25k` (+30, +5, −20): trái tại
  `x − 10 + R % 5`, phải tại `x + 10 + R % 5`, `y` cộng `R % 10`, mỗi cái chờ `25 + rand(6)`. Rồi `c = 10`, `F = 1`. Cuối cùng nạp
  ảnh cũ theo `v`: 0 → `sqgp.a(1003)`, 1 → `a(2005)`, 2 → `a(4004)`; không ai đọc các ảnh đó. [bin-native]
- `sqef` tick (0xb8ec8c): `c ≥ 1` → `c−−`; về 0 thì `sqmx.a(1 − side, 34, 24, true)` (0xb8ffac) = `sqll.a(bên bị đánh, 34, true)`
  + `sqll.g(24)`. Từ đó 6 `sqke` chạy mỗi tick. Kết quả: đòn trúng ở tick 10, các vụ nổ ở khoảng tick 35–40, mỗi vụ 9 tick. [bin-native]
- `sqmx.j71`: `V[side] = new sqei(h/2)` đặt ở đáy giữa hộp `(x + w/2, y + h)`, rồi `sqei.b()`. `sqei` (95×62, `E = 33`) dùng ảnh cũ
  1003003 / 1003004 / 1003005 (95×107, trường `sqgp.w/I/R`). [bin-native]
- `U[]` (các `sqef`) vẽ ngay sau danh sách hiệu ứng `H`, `V[]` (các `sqei`) vẽ sau `U`. [bin-native]
- Tấm `1003099`, `2005099`, `4004099` có trong `vfx/skills/` nhưng không mã nào nạp: chỉ `sqc.b` dựng `mã·1000 + 99`, ba mã này không
  có lớp `sqc`, và không có hằng 1003099 / 2005099 / 4004099. [bin-native]

## Biểu tượng tăng/giảm chỉ số (`sqop`)

- `sqmx.a69(side, loại, z1, z2)` (0x1459b8c) thêm `new sqop(loại, z, 8)` vào `sqmx.E[side]` (0x145ac40), rồi gọi `sqmx.j(I)`.
  [bin-native]
- Ảnh: tấm `9216` (`vfx/battle/9216.png` 256×216), động tác = `loại` khi `z` đúng, 3 khi sai. Không có tấm thì `skill_stat_updown.png`
  (68×17, bốn ô 17×17 cùng thứ tự, vùng `(f·17, 0, 17, 17)`). [bin-native + file]

| Động tác | Biểu tượng | Khung (x, y, w, h) | Lệch trong hộp 108×108 | Dùng cho |
|---|---|---|---|---|
| 0 | khiên | (68,112,92,104) | +8, +4 | 2001 Kim Cang Hộ Thể |
| 1 | kiếm | (0,0,64,124) | +20, −8 | 1002 Đại Lực Công |
| 2 | sét | (176,0,76,104) | +16, +4 | 2002 Lôi Thần Nhập Thể |
| 3 | đầu lâu | (68,0,104,108) | 0, 0 | 2004, 4002 (debuff trên bên bị đánh) |

- Tick (`sqop.a_`, 0x1723dfc): `e` bắt đầu 8, giảm 1 mỗi tick, không vẽ khi `e > 0` (0x1722a38): hiện sau 8 tick = 320 ms. Nhấp nhô:
  `g++` mỗi tick, `g ≥ 4` thì `g = 0`, `c++`; `c ≥ 7` về 0. Vẽ ở `(x, y + c/2)`: lên xuống 0–3 đơn vị trong chu kỳ 32 tick. [bin-native]
- Xếp hàng (`sqmx.a40`, 0x141b328–0x141cd14): `n` biểu tượng của một bên, `x0 = A + (C − 17n)/2`, `y = B − 15`, biểu tượng `k` ở
  `x0 + 15k + lệch`. [bin-native]

## Phản ứng của hai bên

- **`sqll.a(side, n, z)`** (0x11f743c): gán `aa = z`, lấy nhân vật đang đứng của bên đó (`G[side][T[side]]`), cập nhật bộ đếm
  `e, f, d` theo `n`, rồi rải tối đa 15 tia trúng đòn (`sqlc` trong `sqll.j[25]`): tấm **9209 động tác 1** (hộp 80×80, neo 0,
  `{0,0,1,1,2,2,3,3,4,4,5,5,5}`), đặt trong hộp nhân vật (`q[side]`, chỉ số 1 + chỉ số 3 / 2) lệch x `rand(80)`, y `rand() % 100`, mỗi
  tia chờ `rand(10)` (0x11fac88–0x11fb504). Rồi gọi `sqa.a(int, bool×5)` của nhân vật (0x11fdca0). `sqll.k[10]` giữ tia động tác 2.
  [bin-native]
- **`sqll.g(n)`** (0x11f36a0): `l = (l == 0) ? n : (l < n ? (l + n)/2 : l)`. Mỗi tick (`sqll.a_30`, 0x11eaa18–0x11eb9c0), khi `l ≥ 1`,
  chạy `sqoy.c()` cho các thanh V, W, X của mỗi bên rồi `l−−`. Tức `n` = số tick thanh máu/nội lực/sức mạnh được chạy. [bin-native]
- **Thanh `sqoy`**: `a(từ, tới, tối đa, c)` (0x173bd58) gán `e` = hiện tại, `f` = đích, `g` = tối đa, `d = true`. `c()` (0x173cd00)
  dời `e` về `f` mỗi tick (hằng 6 và 30/100 ở 0x173d594, 0x173d924–0x173d938), tới nơi thì `e = f`, `d = false`. Vẽ (`a5`,
  0x173f860) một ảnh lấp duy nhất: **không có thanh "bóng" trễ**. [bin-native]
- **Tư thế niệm chú**: `casting_ball.png` (`sqgp.r`) chỉ dùng trong `sqll.c6` (0x11b7bec) để dựng `sqnm`, tư thế 6 của nhân vật
  (`sqeb.b(6)`). Tấm **9210**: động tác 0 `{-1,-1,0,0,1,1,1}`, 1 `{0,0,1,1,2,2}`, 2 `{0,0,1,1,2,2,3,3,4,4,4}`; hộp 204×148, neo 36.
  [bin-native + file]
- **Lửa giận** `fire_rage.png` / `fire_rage_ext.png` (`sqgp.W/X`): trong `sqa.m = new sqec(W, X)`, tấm **9200** (động tác 0 `[0,0,1,1,1]`,
  1 `[0,0,0,2,2,2]`, 2 `[0,1,1]`, hộp 130×204 neo 36; động tác 3 hộp 150×130). `sqeb.a_14` chạy nó (0xb54858). [bin-native + file]
- **Khiên** `barrier.png` (`sqgp.s`): `sqa.o = new sqdz()`, tấm **9207** (3 khung 204×204, `{0,0,1,1,2,2}`, neo 33, không lặp). Chạy
  trong `sqeb.a_14` (0xb5512c). [bin-native + file]

## Màn hình

- **Không rung, không chớp, không camera.** `sqmx.a40` (vẽ) và `sqmx.A38` (cập nhật) không có `translate`, số ngẫu nhiên hay
  `setColor` nào ngoài phép phóng to từng hiệu ứng (`a26`/`a27`). [bin-native]
- **Thứ tự vẽ** trong `sqmx.a40` (0x140d550): nền `sqlm` → bàn `sqbl` → con trỏ `sqex`, `sqdg`, gợi ý `sqdp` → hai bên `sqll` →
  biển báo `O`, `P` → biểu tượng `E[]` → nhân vật `sqll.a[]` → danh sách `F`, `I`, `G` → **hiệu ứng `H`** → kiếm `U[]` → vết chém
  `V[]` → đồng hồ `sqcz` → `sqch` → `sqeu` (`R`) → banner thắng/thua `sqdt`. Hiệu ứng kỹ năng nằm trên bàn cờ và nhân vật, dưới đồng hồ
  và banner. [bin-native]

## Nút và hộp Kỹ năng

- **Nút trên khung trận** (`com.g.t.sqad`, mã 3000 Kỹ năng, 3001 Túi đồ, 3002 Đầu hàng/Thoát trong `sqdk`): ảnh `battle_skill`
  (52×52) hoặc `battle_skill_disabled`, chọn trong `sqad.a10` (0x368f1c0) theo `sqdk.b(mã, q)` (0x38166d8): `q == 2` thì mọi nút sáng,
  `q == 1` hoặc 3 thì chỉ 3002 sáng. Bấm nút tối hiện "Chưa tới lượt của bạn." (`sqad.a1` 0x3681a2c). [bin-native]
- **Mở hộp** `sqmx.a81` (0x1496d00): hộp tạo một lần, giữ ở `sqmx.h`. Nếu `sqmb.g == 9` (0x1497584) thì không mở mà hiện "Kiểu quyết
  đấu: Không chơi Tuyệt Chiêu". Hộp modal, không kéo được. [bin-native + bin-Java]
- **Bố cục** `sqv.a()` (0x287f5e8):
  - Lớp chạm toàn màn phía sau; chạm ngoài khung thì đóng (`sqw`, 0x287aac0).
  - Khung `draw-bg-dlg-white` với góc `com.g.e.sqas(frame_corner…, 36)`. Tiêu đề `sqiu(draw-title-bg, 240, 24)` chữ "Kỹ năng",
    font chelthmbd18 viền đen 0,5.
  - Lưới `com.g.t.sqex` trong `ScrollPane("scroll-pane-none")`, ô 300 × 222, chỉ cuộn dọc.
  - Nút đóng `btn-close` 36 × 36 ở góc trên phải trong khung (`sqv.g()`, 0x2891cb8).
- **Lưới** `sqex`: chỉ kỹ năng đã học (cấp ≥ 1); `o = min(5, m)` cột, ô 42 cách 47; rộng `47·o − 5`, cao `47·n + 62`. Biểu tượng
  `skill<hệ>` hoặc `skill<hệ>grey` (dải 9 ô 42 × 42, ô = `mã % 100`). **Xám** khi `sqcc.v < sqon.e` (0x38cb17c). Ô đang chọn có bốn
  góc `slot-focus`. Chạm vào khe giữa các ô không tính. [bin-native]
- **Chữ dưới lưới**: tên (regular18, #0b1b59); "Tiêu hao nội lực: " + nội lực/25 + " thành nội lực" (regular16, #416cae;
  `sqol.b`, 0x1718a90); mô tả cấp hiện tại (regular16, đen). [bin-native]
- **Chọn và dùng**: mở hộp thì chọn sẵn kỹ năng đầu. Chạm một ô khác → hiện thông tin; chạm lại ô đang chọn → dùng (`sqv.e()`,
  0x288f99c): nếu `sqcc.v < sqon.e` thì không làm gì (không báo), không thì đóng hộp và gọi `listener.d(mã, 999999)`. Không có bước
  xác nhận, không chọn mục tiêu, không có thời gian hồi. [bin-native]

## Tài sản

Đường dẫn trong `games/Assets/GameAssets/`. Bảng tick của mọi tấm đã ghi ở các mục trên. [file]

| Tài sản | Dùng ở | Đường dẫn | Ghi chú |
|---|---|---|---|
| tấm `<mã>099.fx` + `<mã>000.png` | hiệu ứng `sqc` | `vfx/skills/1000099.fx.bytes` … `4007099.fx.bytes`, `<mã>000.png` | có đủ 20 tấm mà `sqc.b` nạp: 1000, 1001, 1004–1008, 2000, 2003, 2004, 2006–2008, 4000–4003, 4005–4007 |
| `<mã>001.png`, `<mã>002.png`… | ảnh cũ khi thiếu tấm (`sqgp.a(mã)`) | `vfx/skills/` | 2000002 (54×27), 2000003 (54×13) dùng cả khi có tấm (`sqny`) |
| `1003099`, `2005099`, `4004099` | không có mã nào nạp | `vfx/skills/` | không cần dựng |
| `1002000`, `2001000`, `2002000`, `4008000` (30×30) | chưa thấy chỗ dùng | `vfx/skills/` | Còn mở |
| `9201`, `9202`, `9203` | `sqke` | `vfx/battle/9201.*` … `9203.*` | 256×700 |
| `9209` | tia trúng đòn `sqll` | `vfx/battle/9209.*` | 48 khung, 18 động tác 80×80 |
| `9210` | tư thế niệm chú `sqnm` | `vfx/battle/9210.*` | 512×264 |
| `9200` | lửa giận `sqec` | `vfx/battle/9200.*` | dự phòng `unclassified/fire_rage.png` 258×102, `fire_rage_ext.png` 50×43 |
| `9207` | khiên `sqdz` | `vfx/battle/9207.*` | dự phòng `unclassified/barrier.png` 204×67 |
| `9216` | biểu tượng `sqop` | `vfx/battle/9216.*` | dự phòng `skills/skill_stat_updown.png` 68×17 |
| `casting_ball.png` 243×49 | dự phòng tư thế niệm chú | `unclassified/casting_ball.png` | |
| `mini_explosion_fire.png`, `_p`, `_b` 131×32 | dự phòng `sqke` | `unclassified/` | |
| 1003003…1003005 (95×107) | vết chém `sqei` | `vfx/skills/1003003.png` … `1003005.png` | |
| `battle_skill.png`, `battle_skill_disabled.png` | nút Kỹ năng | `unclassified/` | 104×104 (bản ×2 của 52×52) |
| `skill1/2/4.png`, `skill1/2/4grey.png` | biểu tượng trong hộp | `skills/` | 756×84 (bản ×2 của dải 378×42) |
| `slot-focus.png` | góc ô đang chọn | `unclassified/slot-focus.png` | 56×56 |

## Remake cần dựng

1. **Bộ chạy hiệu ứng** (một lớp như `sqfa`): vị trí `A, B`, đích, tốc độ, lật, neo `E`, động tác `l`, tick `o`; `b_(n)`, `c_()`,
   `g/h/c` đi tới đích, `sqfk.b` tính tốc độ; chạy mỗi 40 ms; vẽ bằng `FxView` với neo lấy từ `E`.
2. **Danh sách hiệu ứng** (như `sqmx.H`): tái dùng theo mã, `Spawn(mã, x1, y1, x2, y2, trễ)` và tỉ lệ quanh điểm đích; vẽ sau nhân
   vật, trước đồng hồ.
3. **20 lớp hiệu ứng** theo [Giải phẫu](#giải-phẫu-từng-hiệu-ứng), cộng `sqke`, `sqef` + `sqei` cho ba kỹ năng kiếm.
4. **Bảng kỹ năng → lời gọi** theo [Từng kỹ năng trong `a74`](#từng-kỹ-năng-trong-a74-đường-đi), dùng hộp nhân vật và tỉ lệ nhân vật
   (`sqmx.d/e`), danh sách ô bị phá của `s2c/20`.
5. **Phản ứng bên bị đánh**: tia trúng đòn 9209 (tối đa 15), chạy thanh `n` tick, không rung màn.
6. **Biểu tượng chỉ số** 9216 trên đầu nhân vật (hiện sau 8 tick, nhấp nhô).
7. **Hộp Kỹ năng** và nút trên khung trận theo [Nút và hộp Kỹ năng](#nút-và-hộp-kỹ-năng).

## Còn mở

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Đối số `a75`/`a76` của từng kỹ năng chỉ đọc theo đường đi tuyến tính qua `a74` (nhánh rơi xuống) | `scratchpad/sk/sym.py`, kết quả `a74sym.txt`, `a74sym2.txt` | Đi từng nhánh của mỗi `case` (bảng 0x5c84a6…); hoặc Frida hook `sqmx.a75` (0x148d7f8) và `a76` (0x1493b84) trong một trận, ghi đủ 7 số và số thực |
| Kỹ năng 2000: đường đi không tới `a75` | `case` 0x146d85c, thấy `a79` ở 0x1484494, 0x1484970 | Gỡ nhánh 0x146d85c; Frida `a75` khi quái dùng 2000 |
| Hệ số `f` của `a79` ở từng chỗ gọi (1005, 2004, 4002, 2008) | công thức `a79` đọc ở 0x1496750 | Đọc `s0` ngay trước các lệnh gọi 0x1486950, 0x1486ab0, 0x14887fc, 0x147f288 |
| Số chia `sqdx.c` của tấm kỹ năng (hộp, khung, lệch đều chia số này) | `sqdw.d6` (0xb2163c) gọi `sqdw.a(II)` (0xb246e8): trả 1 hoặc 2 tuỳ danh sách và `sqcl.b()`, rồi `lsl 1` | Đọc hết `sqdw.a7`; hoặc Frida đọc `sqdx.c` của `sqdw.a(1000099)`. Tấm bản đồ là 2 |
| Neo của động tác nổ 1006 lấy từ `sqc.d` = 1006 (0x3EE: phải + giữa dọc), trông lạ | 0x149308c, 0x6de2b0 | Cần xem video: cột lửa 1006 nằm đâu so với mục tiêu |
| `sqnu`/`sqoi` với `t = 4` (1005, 4005): sau luồng chưởng đầu có chạy lại và nổ thêm 6 vụ không | máy trạng thái 0x16bbd64 | Cần xem video: có đợt nổ thứ hai sau ~4 tick không |
| Hình học tia sét `sqny` (chọn đầu đoạn, độ dài lát, cách đặt `E[1]`) và `sqoa` (`a7` 0x16e52cc, `a8` 0x16ea970, vòng `H` thứ hai 0x16de6f0–0x16de77c đọc ra rỗng) | cây nhánh 0x16d4870–0x16dc7cc | Đọc từng nhánh; hoặc Frida đọc `sqoa.H`, `N`, `O` trong một lần dùng 2004 |
| Ảnh 2000002/2000003 nạp bản ×1 (APK) hay ×2 (CDN) | `sqgp.a7` 0xd11b48 | Frida đọc rộng ảnh `sqgp.E[0]` |
| `sqll.a(side, n, z)`: nghĩa của `sqce.e/f/d` và cách vẽ (ảnh `k`, `g` khi `e > 6` / `e > 10`) | 0x11f743c, vẽ `sqll.a_27` 0x11dc7b8 | Đọc `a_27`; cần xem video: bên bị đánh có lùi, nháy đỏ hay rung không |
| `sqll.c(side, 10)` của 1004/4003 | 0x11f4084, đọc tới 0x11f4f78 | Đọc tiếp |
| Bên dùng kỹ năng có vào tư thế niệm chú (`sqeb.b(6)`, tấm 9210) không, khi nào | `sqeb.b7` 0xb499a4 | Tìm chỗ gọi `sqeb.b(6)`; cần xem video |
| `sqec` (lửa giận) và `sqdz` (khiên) bật khi nào | `sqeb.a_14` 0xb54858, 0xb5512c | Tìm chỗ gán bật; cần xem video |
| Biểu tượng `sqop` bị gỡ sau bao nhiêu lượt; nhánh lệch `20 − C/2` hay `C/2 − 20` | `sqmx.a40` 0x141b328–0x141cd14 | Đọc nhánh; theo gói (số lượt hiệu lực) |
| Công thức bước của `sqoy.c()` | 0x173d5b8–0x173df00 | Đọc từng nhánh |
| Chữ nổi sát thương của kỹ năng | chưa tới | Bắt đầu từ `sqmx.a(String, int, int, boolean)` và `sqeu` (`R[][]`) |
| `sqcc.h` (cho `v = h/2` của kỹ năng kiếm, có lẽ là hệ 1/2/4 → 0/1/2) | chỗ đọc ở `k72` | Tìm chỗ gán `sqcc.h` |
| Hộp của `k72`/`j71` là bên dùng hay bên bị đánh | hai nhánh `NewIntArray` ở 0x146177c | Gỡ nhánh theo `side` |
| `sqef.a()` (ẩn) do ai gọi, khi nào xoá `sqjr.f` | | Tìm chỗ gọi |
| `sqod`: vị trí `e[i]` và `d` do `a74` đặt | 0x1486234, 0x1488210 (đường đi) | Cần xem video/Frida: cầu sét tụ 5 tick trên ô bị phá rồi bay 7–16 tick tới mục tiêu |
| Hàm gọi ở cuối `sqog` (0x1711c4c, đối số 0) | | Gỡ tên trong bảng chuỗi |
| Nút Kỹ năng: ai nhận `listener.d(mã, 999999)` rồi gửi `c2s/20`; `sqcc.v`, `sqon.e` (có lẽ nội lực hiện tại và nội lực cần); `sqaf.a(−240181, false)` khi đóng hộp; giá trị `sqad.q` 1/2/3 | `sqnc.d39` 0x151267c chưa dò | Frida: hook `d39` và đọc `sqcc.v`, `sqon.e` khi mở hộp |
| Ảnh 30×30 `1002000`, `2001000`, `2002000`, `4008000` | không thấy hằng nào | `native.py find` các số này và `+1`, `+2` |
