# Kỹ năng trong trận (1.1.2, vc9)

Cách game gốc vẽ một lần dùng kỹ năng trong trận, để bên Unity (`games/`) dựng lại từng hiệu ứng. Nguồn duy nhất là binary 1.1.2:
jadx (`captures/apk-1.1.2-vc9/jadx`), mã arm64 trong `libgdx-flashds.so` (`.claude/skills/mock-ui/scripts/native.py`,
`jni/trace.sh`) và các tấm `.fx` trong `games/Assets/GameAssets/vfx/`. Chưa đọc Frida trong trận nào (máy đang dùng để quay
video). Đọc 30/11. Các "tick" của hiệu ứng (`sqc`, `sqef`, `sqke`) trong tài liệu này đếm **bước** `sqmx.A()`; mỗi tick 40 ms chạy 1, 2, 1, 2 …
bước ([nhịp `sqjv`](battle-screen.md#nhịp-bước-của-hình-sqjv), 02/12).

Nhãn: **[bin-Java]** mã Java còn nguyên; **[bin-native]** đọc từ mã arm64 (địa chỉ kèm theo); **[file]** đọc từ tệp `.fx`/`.png`.
Giá trị chưa đọc được nằm ở **Còn mở**, không đoán. Các vị trí trong `a74` trước đây ghi "[đường đi]" (đi tuyến tính) đã đọc lại theo
từng nhánh ngày 30/11 ([Từng kỹ năng trong `a74`](#từng-kỹ-năng-trong-a74)).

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
- **Số chia `sqdx.c` = 4** cho mọi tấm kỹ năng và 9201–9203, 9209, 9216 ở bậc tài nguyên 2: `sqdw.a(tấm, k)` (0xb246e8) trả `2k` khi
  `k` là 1 hoặc 2 và tấm nằm trong `sqdw.d`; danh sách đó (clinit 0xb24b6c, đọc lại 30/11) có đủ 20 tấm `1000099…4007099` cùng 9201,
  9202, 9203, 9209, 9215, 9216, 9220–9228, 9241, 9243–9245; `k = sqk.b()` = 2 trên máy thử (xem
  [battle-screen.md](battle-screen.md)). [bin-native]
- **9200 (lửa giận), 9207 (khiên), 9210 (quả cầu niệm chú) không có trong `sqdw.d`**, nên `sqdw.a(tấm, 2)` trả **2** (giả lập `dw.py`,
  chạy lại 30/11): ba tấm này vẽ to gấp đôi tấm kỹ năng (hộp động tác ÷ 2). Remake: `BattleFighterSpec.Fx.SheetDivisor` = 2. [bin-native,
  giả lập]
- **Đổi động tác** `sqfa.b_(n)` (0xc307d0): khi `n ≠ l` thì `o = 0`, `l = n`, và tính lại `C, D` theo động tác mới. `E` không đổi
  theo, chỉ đổi khi gọi `a_(int)`. `sqfa.g(-1)` đặt `o = −1` (tick sau thành 0). [bin-native]
- **Một lần cập nhật** `sqfa.a_()` (0xc31af4): chạy `b_()` của lớp **rồi** `o++` trong cùng lần. Khi `b_()` đổi động tác (`o = 0`), lần
  vẽ ngay sau thấy `o = 1`, tức ô thứ hai của bảng. Hiệu ứng mới được cập nhật ngay trong khung tạo ra nó (`sqmb.e_` 0x1308dcc: `sqnc.a()`
  → `a74` trước `sqmx.j()` → `A()`), nên lần vẽ đầu là trạng thái sau 1 lần cập nhật. Remake: `SkillEffect.Step` vẫn tăng `_tick` sau
  `Play(n)` (Projectile, Bolt, Pillar; sửa 01/12, checklist 10 G0/G1; Phượng hoàng 1008 sửa 03/12, checklist 04 H13). [bin-native, giả lập]
- **Hết động tác** `sqfa.c_()` (0xc350f4) = `o ≥ len(m[l]) − 1`. [bin-native]
- **Tốc độ** `sqfk.b(a, b, n)` (0xc63974) = `|b − a| > n ? |b − a| / n : 1` (chia nguyên). **Đi tới đích:** `g(tx, v)` (0xc63c8c)
  dời `A` về phía `tx` một đoạn `v`, quá thì dừng đúng `tx`, trả về `A == tx`; `h(ty, v)` (0xc64cb4) làm vậy với `B`;
  `c(tx, ty, vx, vy)` (0xc63410) = `g && h`. [bin-native]
- **Neo `E`** (đọc ở 0xb115a0 trong `sqdx.a9` 0xb1053c): bit 1 → `x −= w/2`, không thì bit 8 → `x −= w`; bit 2 → `y −= h/2`, không
  thì bit 32 → `y −= h`. `w, h` là hộp động tác ÷ số chia. Ví dụ 3 = giữa, 6 = trái + giữa dọc, 10 = phải + giữa dọc, 33 = giữa
  ngang + đáy, 36 = trái + đáy, 40 = phải + đáy. [bin-native] Giống `FxAction.Origin` bên Unity, nhưng neo lấy từ `E` chứ không từ
  byte neo của động tác. Mọi phép chia ở đây là chia nguyên: `w` = hộp ÷ số chia bằng `sdiv` (0xb1159c), nửa bằng `asr` (0xb1162c,
  0xb11764). Remake: `SheetView.Origin` dùng `(hộp / số chia) >> 1` (trước 02/12 dùng số thực, lệch 0,5 với hộp lẻ).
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

### Chờ sau kỹ năng (`sqnc.a46`)

`sqnc.a46` ("xu ly skill") gọi `sqmx.a74` rồi ghi chờ `E` của trạng thái kỹ năng (REA 02/12, `captures/evidence-audit-battle/r2/`)
[bin-native]:

```text
E = a74(...)            // SetIntField E 0x15329c0
if (E < m) E = m        // cmp w8, w24 0x1532b90
E += 10                 // add w8, w8, 0xa 0x1532f3c
E = sqjv.a(E)           // 0x1533364; sqjv.a(n) = n < 1 ? n : (2n + 2)/3 (0x10390d4…0x10390f4)
```

- `sqjv.a` đổi số bước `A()` thành tick (3 bước mỗi 2 tick, [Nhịp bước](battle-screen.md#nhịp-bước-của-hình-sqjv)). Remake:
  `StepPacer.Ticks`, `BattlePacing.CastWait(mã, a74)`; `BattleFlow` lấy `a74` từ `IBattleStage.CastSkill` (= `SkillPlan.Wait`).
- **`m`** (`w24`): đặt 0 trước bảng nhảy theo mã (0x1529a54). Chỉ một chỗ ghi 16: `mov w24, 0x10` 0x1530024, tới từ `b.ge` 0x152e2ec,
  tức lối ra của vòng `i ≥ số phần tử` trong nhánh **1008** (bảng nhảy `mã − 1000` ở 0x5c858a: chỉ số 8 → 0x152bed0; khối đó lấy độ dài
  mảng rồi `b 0x152e1a4` vào vòng gọi `sqnc.a(IIIIZI)` mỗi phần tử). Các nhánh khác ra ở 0x1531524/0x1531528, 0x152f0e4 hay 0x152e17c,
  đều `w24 = 0`. Báo cáo REA ghi "nhánh đọc `sqce.P` năm lần" là do thứ tự in tĩnh: khối đọc `P` nằm ngay trước 0x1530024 nhưng không
  rơi vào nó. Vậy `m = 16` chỉ với 1008, còn lại 0.
- **`a74` trả `[sp+0x34] − 3`** (0x148cd98/0x148cd9c). Giả lập `a74` thật (`r2/C-claude/emu/a74ret.py`, `a74ret.out`, chạy thêm 1000…1005
  và 4008 ngày 02/12: `r2/fix-c/a74ret_1000-1005_4008.out`) cho từng mã; `trễ` là trễ của các `a75` trong [bảng trên](#từng-kỹ-năng-trong-a74):

  | `a74` trả | Mã | Remake (`SkillScript.Plan` → `SkillPlan.Wait`) |
  |---|---|---|
  | `max(15, mọi trễ) − 3` | 1000, 4000, 4008 (giả lập 4008: trễ 18, 11, 22 → 19) | `most` sàn `Wait.MeteorFloor` |
  | `10 + 4(n − 1) − 3`, `n` = số ô `j` | 1001 (n = 6 → 27) | `RingDelayBase + RingDelayStep·(n − 1) − Back` |
  | `max(10, mọi trễ) − 3` | 1006, 1007, 4006 (4006 trễ đầu 0 vẫn sàn 10) | `most` sàn `Wait.ColumnFloor` |
  | `M − 3` (`M` của phản ứng muộn) | 2007, 4007 | `most` của `LateHit` |
  | `5n + 12`, `n` = số ô + 1 (= đời chuỗi − 3) | 2000 | `Chain` trả đời chuỗi |
  | 7 | 1002, 1004, 1005, 1008, 2001, 2002, 2004, 4005 | `Wait.Fixed` |
  | 37 | 1003, 2005, 4004 | `Wait.Fixed` |
  | 11 | 2003, 4001 | `Wait.Fixed` |
  | 12 / 10 / 2 / −3 | 4002 / 4003 / 2006 / 2008 | `Wait.Fixed` |

  Trễ ngẫu nhiên lấy đúng các số `SkillScript` đã rút cho hiệu ứng, nên chờ khớp với hiệu ứng đang chạy. Ví dụ 1008: `max(7, 16) + 10`
  = 26 → 18 tick; 1003: 47 → 32 tick; 2008: `max(−3, 0) + 10` → 7 tick. Trước đây remake chờ 20 tick cho mọi mã.
- Chưa giả lập: 1001 với `n = 0` (công thức cho 3) và mã ngoài 27 mã trên (remake để `Wait.Unknown` = −3, tức 7 tick).
- <a id="chờ-hai-người-rảnh-trước-kỹ-năng"></a>**Chờ trước khi áp kết quả kỹ năng** (checklist 05 E13, 03/12). Gói `s2c/20` là một mục
  `sqsz` trong hàng đợi như mọi gói kết quả; `sqnc.w69` (0x155f1a8, chạy ở trạng thái 15) chỉ lấy mục kế tiếp khi `y == null` và **cả
  hai** người rảnh (`sqmx.d.a[0].f()` 0x155f904, `a[1].f()` 0x155fcc0, `sqa.f()` = động tác 0 hay 6; không thì về 0x1560244), rồi mới
  tới nhánh `s2c/20` (`a45` 0x156db80 → `d(11)`, trạng thái 11 không đặt `E`, rồi `a46` đặt `E` như trên). Vậy: chờ hai người rảnh
  (không đếm tick cố định), rồi trạng thái 11 với chờ `a46`. Remake: `BattleFlow.RunIdle` chỉ vào `Skill` khi
  `IBattleStage.FightersSettled` (trước 03/12 vào ngay, chỉ gói hết trận mới chờ). Hai người rảnh cũng là cổng của gói nước đi thường
  trong `w69`; phần đó thuộc khu bàn cờ (03), chưa đổi ở đây.

### Toạ độ theo thân nhân vật

- `sqmx.d(i, v)` (0x1494b00) = `round(cx + (v − cx) · sqll.b(i))`, với `cx = A + C·0.5` của `sqll.a[i]`. [bin-native]
- `sqmx.e(i, v)` (0x1495854) = `round(dy + (v − dy) · sqll.b(i))`, với `dy = B + D` (chân). [bin-native]
- Nghĩa là toạ độ trong hộp nhân vật được co theo tỉ lệ của nhân vật đó, quanh điểm giữa chân. Ký hiệu dưới đây: `T` = điểm trên bên
  bị đánh, `Tx = d(t, x + w/2)`; `Ty = e(t, y + h/2)` hoặc `e(t, y + h)` khi ghi "chân". Ô trên bàn: xem mục dưới.

### Hai danh sách ô của `s2c/20` vào `a74`

- `sqpv.L52` đọc `s2c/20`: số `k` rồi `k` cặp (hàng, cột) vào hai mảng byte mới (0x18cc07c, 0x18cc108), số `j` rồi `j` cặp vào hai
  mảng nữa (0x18cc84c, 0x18cc8dc); gán `sqsz.u, q` = mảng **j** (hàng, cột), `sqsz.s, r` = mảng **k** (hàng, cột) (0x18cd2e4–0x18cd80c).
  `sqnc.w69` gọi `a45(…, u, q, s, r)` (0x156db80) → `sqnc.Q, R, S, T` (0x1527be0–0x15280cc) → `a46` → `sqmx.a74(sqon, Q, R, S, T, bên)`
  (0x1532854). [bin-native]
- Vậy trong `a74`: tham số 3, 4 (`x3`, `x4`) = **ô bị phá `j`**, tham số 5, 6 (`x5`, `x6`) = **mục tiêu `k`**. Mỗi số là `hàng + 2`,
  `cột + 2` như trên dây; `a74` trừ lại. Ký hiệu dưới đây: `(h, c)` là hàng, cột tính từ 0 của một mục.
- Vị trí một ô: `sqbl.c(hàng, cột)` = `e[hàng][cột]` (`sqbl.c9` 0x8118f8), viên đặt ở `x = sqbl.A + 42·cột`, `y = sqbl.B + 42·hàng`
  (`sqbl.a4` 0x8092b0, giả lập `t_bl.py`), và `sqbl.A, B` = mép bàn + 21 (`sqbl.a_` 0x807a88, `t_bl2.py`), tức `A, B` của viên là
  **tâm ô** (toạ độ lưới 42). `sqmx.b(v)` (0x13e939c) = `p.a + round((v − mép)·o)` qua `o.sqb.a` (0x1c9ecf4), `sqmx.c(v)` (0x13e9cb4)
  tương tự với `p.b`; `sqmx.p` là khung bàn `{x, y, rộng, cao}` (`sqno`), `o = sqmx.o = u/42`. Ký hiệu: `X(c)`, `Y(h)` = **tâm ô trên
  màn** = `p.a + round((21 + 42c)·o)`; `½` = `sqmx.x()` = `m >> 1` với `m = u` (`sqmx.w` 0x13e7b30, giả lập `tw.py`, `tw2.py`), tức 24
  ở u = 48. [bin-native, giả lập 01/12]
- **Sửa 01/12 (checklist 10):** trước đây ghi `X(c)` là góc trên-trái ô và `½` = 21. Remake: `SkillStage.CellX/CellY` (tâm ô),
  `SkillStage.Half`; hệ số `a79` trên toạ độ ô là `o` = `SkillStage.Zoom` (bỏ `SkillScriptSpec.Open.BoardFactor`). Các dòng Lửa/Băng
  trong bảng dưới (1000, 1001, 1006, 1007, 1008, 4006, 4007, 4008) dùng cùng ký hiệu nhưng remake của chúng chưa đối chiếu lại theo
  quy tắc này (xem Còn mở).
- `a79(a, b, f)` (0x1496594): `f == 1` hoặc `f ≤ 0` thì trả `a`; không thì `round((a − b) / f + b)` (0x149663c–0x1496770). [bin-native]

### Từng kỹ năng trong `a74`

Đọc 30/11 bằng một bộ đi ký hiệu có rẽ nhánh (`scratchpad/skills2/fork.py` trên `mx_a74.s` + `mx_a74.trace`): mã kỹ năng cụ thể
được đặt vào chỗ rẽ 0x146d618, mỗi lệnh rẽ có điều kiện chưa biết thì tách hai đường, bỏ nhánh ném ngoại lệ và nhánh kiểm tra
lớp/phương thức đã nạp. Cả 27 mã đều đi tới cuối hàm. Thay cho bảng "[đường đi]" cũ (đi tuyến tính theo nhánh rơi xuống), nên nhiều
số đã đổi: 1001, 1004, 1005, 1006, 1007, 1008, 2000, 2006, 2007, 4006, 4007 (xem cột cuối). [bin-native]

Ký hiệu: `T`/`C` = hộp bên bị đánh / bên dùng; `Tx = d(t, T.x + T.w/2)`, `Ty = e(t, T.y + T.h/2)`, `Tf = e(t, T.y + T.h)`; `sT`, `sC`
= tỉ lệ `sqll.b(t)`, `sqll.b(c)`; `o` = `sqmx.o`; `w24 = bên == 0 ? 180 : −180`. Mọi `a76` đặt điểm xoay = điểm đích, trừ 2006.

| Mã | `a75(start, mã, x1, y1, x2, y2, trễ)` và `a76(tỉ lệ)` | Phản ứng | Khác bảng cũ |
|---|---|---|---|
| 1000, 4000, 4008 | `(Tx − w24, Ty − 180) → (Tx, Ty)`, trễ 10, `sT` (0x14788f0, 0x1479eac); rồi **mỗi mục tiêu `k`** `(X(c)+½ − w24, Y(h)+½ − 180) → (X(c)+½, Y(h)+½)`, trễ `10 + rand(15)` (4008: `rand(20)`), `o` (0x147e12c, 0x147e2f8). 4008 tạo lớp `sqoe` như 4000 | `sqmx.a(t, 32, 22, false)` (0x147b41c) | vòng chạy trên `k`, không phải `j` |
| 1001 | mỗi ô `j` thứ `i`: tại `(X(c), Y(h))` (không cộng ½; `X, Y` là tâm ô, xem trên), trễ `10 + 4i` (0x14704fc), `o`. Ngay trước đó `sqbl.a(h, c, sqkt.a(rand(10)), 15 + 4i)` (0x146fbb0) biến viên thành Kiếm lửa | không | trễ `10 + 4i` |
| 1002, 2001, 2002 | không có hiệu ứng; `sqmx.a69(bên dùng, 1 / 0 / 2, true, true)` (0x14708f4, 0x14712ec, 0x14714ec) | | |
| 1003, 2005, 4004 | không qua `a75`; `sqmx.k(bên dùng)` (0x1470ad8, 0x1471884, 0x146dbd8) | | xem [Kỹ năng kiếm](#kỹ-năng-kiếm-1003-2005-4004) |
| 1004 | tại `(Tx, Tf)`, trễ **0** (0x147c534), `sT` | `sqmx.c(t, 26, 16)` (0x148663c) | trễ 0, phản ứng 26/16 |
| 4003 | tại `(Tx, Tf)`, trễ 10 (0x147c534), `sT` | `sqll.c(t, 10)` (0x14867c8), `sqmx.c(t, 15, 16)` (0x14884b4) | |
| 1005, 4005 | `(a79(d(c, C.x + C.w/2), Tx, sT), a79(e(c, C.y + C.h/2), Ty, sT)) → (Tx, Ty)`, trễ 4 (0x1486c38), `sT`. Với `sT = 1` điểm đầu là tâm bên dùng | 1005: `sqmx.c(t, 20, 10)` (0x148ac58); 4005: `sqmx.c(t, 26, 16)` (0x14896c8) | hệ số `a79` = `sT` |
| 1006 | `(Tx − w24, Tf − 180) → (Tx, Tf)`, trễ 10, `sT` (0x14799c0); mỗi mục tiêu `k`: `(X(c+1) − w24, Y(h+1) − 180) → (X(c+1), Y(h+1))`, trễ `4 + rand(7)` (0x1481968), `o` | `sqmx.c(t, 36, 26)` (0x147c790) | ô `(h+1, c+1)`, không cộng ½ |
| 1007 | tại `(Tx, Tf)`, trễ 10, `sT` (0x1479b6c); mỗi mục tiêu `k`: tại `(X(c+1)+½, Y(h+3)+½)`, trễ `10 + rand(7)` (0x1482ca8), `o` | `sqmx.c(t, 30, 11)` (0x147c944) | ô `(h+3, c+1)` |
| 1008 | **một** cái theo mục tiêu đầu `k[0]`: `x = X(c+1)+½`, `y1 = Y(7)+½`, `y2 = a79(0, y1, o)`, trễ 10 (0x147cc58), `o`. Gọi phản ứng trước | `sqmx.c(t, 10, 4)` (0x1471078) | một con, hàng 7 |
| 2000 | `xs[i], ys[i] = a79(X(c), Tx, o), a79(Y(h), Ty, o)` cho mỗi ô `j` (0x1484494, 0x1484970), điểm cuối `(Tx, Ty)` (0x1488f10, 0x148aa58); `n = j + 1`; `a75(0, 2000, Tx, Ty, Tx, Ty, 5n + 15)` (0x148c0d0), `a76(o, Tx, Ty)` (0x148c47c), rồi `H.get(idx).a(xs, ys)` (0x148cca4) | `sqmx.c(t, 5n + 15, 5n + 9)` (0x14863f8) | mới |
| 2003 | `(Tx − w24, Ty − 180) → (Tx, Ty)`, trễ 10 (0x147a058), `sT` | `sqmx.c(t, 36, 26)` (0x147e59c) | |
| 2004 | `T' = (d(t, T.x + T.w/2 ± 60), e(t, T.y + T.h/2 + 6))` (+60 khi bên 0, −60 khi bên 1); đầu `(a79(d(c, mép), T'.x, sT), a79(e(c, C.y + C.h/2 + 6), T'.y, sT))` với mép = `C.x + C.w` (bên 0) hoặc `C.x` (bên 1); trễ 10 (0x1488ae0), `sT` | `sqmx.c(t, 20, 10)` (0x148987c); nếu `sqjr.a(t, 0).i()` thì `a69(t, 1, false, false)` = đầu lâu (0x148c638) | mép theo bên |
| 2006 | xem [`sqob`](#sqob-2006-bách-lôi-uy-vũ): 1 tia đầu, 1 tia mỗi mục tiêu `k`, 3 tia đuôi | `sqmx.c(t, 16, 10)` (0x1489440) | mới |
| 2007 | mỗi mục tiêu `k` thứ `i`: tại `(X(c+1), Y(h+1) − ½)`, `y2 = a79(0, y, o)`, trễ `15 + 2i + rand(10)` (0x1472b90), `o`; **sau vòng**: một cột trên thân bên bị đánh `a75(…, 2007, Tx, e(t, T.y + T.h − 10), Tx, a79(0, e(t, T.y + T.h − 10), sT), M − 15)` (0x147bba0) + `a76(sT)` (0x147edc8), `M = max(10, max_i(15 + rand_i(10)))` (bước `2i` **không** tính vào `M`, giả lập `a74` 01/12, `verify0406/a74c.py`: trễ 15, 17, 24, 21 → `M` = 20); không có `k` thì trễ −5 | `sqmx.c(t, M, M − 6)` (0x1483964); không có `k`: `(10, 4)` | ô `(h+1, c+1)`, trễ tăng 2; cột trên thân và phản ứng (sửa 30/11, xem dưới) |
| 2008 | `a75(0, 2008, 0, 0, Tx, Ty, 0)` (0x147a5b4), `a76(sT)`; `sqod.d = j` (0x1486234); mỗi ô `j`: `e[i].a_(a79(X(c), Tx, sT), a79(Y(h), Ty, sT))` (0x1488210) | sau vòng `j`: `sqmx.a(t, 32, 22, false)` (0x1488ea4 `mov w6, wzr`, gọi 0x1488ea8) | danh sách `j`; phản ứng (sửa 30/11) |
| 4001 | tại `(d(c, C.x + C.w/2), e(c, C.y + C.h − 10))`, trễ 10 (0x1478004), `sC` | `sqll.g(10)` (0x147c2ac), không tia trúng | |
| 4002 | `(a79(d(c, C.x + C.w/2), Tx, sT), e(c, C.y + C.h/2 + 6)) → (Tx, cùng y)`, trễ 10 (0x147f408), `sT` | `a69(t, 1, false, false)` = đầu lâu (0x1485960) | |
| 4006 | `(Tx, Ty − 180) → (Tx, Ty)`, trễ 0 (0x147945c), `sT`; mỗi mục tiêu `k`: `(X(c+1), Y(h+1) − 180) → (X(c+1), Y(h+1))`, trễ `10 + rand(15)` (0x14803ec), `o` | `sqmx.c(t, 20, 10)` (0x147c12c) | ô `(h+1, c+1)` |
| 4007 | mỗi mục tiêu `k`: tại `(X(c+1), Y(h+2)+½)`, trễ `10 + rand(15)` (0x146eed8), `o` | sau vòng `k`: `sqmx.c(t, M, M − 6)`, `M = max(10, max(10 + rand(15)))` (0x14732f0); không có `k`: `(10, 4)` | ô `(h+2, c+1)`; phản ứng (sửa 30/11) |

Nhánh của 1000/4000/4008 cũng gọi `sqtf.a(7)` một lần mà không dùng kết quả (0x147cddc). [bin-native]

**Sửa 30/11 (checklist 04, I49/I50/I54/I69):** bảng cũ ghi 2007, 2008, 4007 "không" phản ứng vì bộ đi ký hiệu dừng ở giới hạn vòng
(`--visits 2`) nên không tới đoạn sau vòng lặp. Chạy lại (`scratchpad/checklist/fighters/a74_rerun.txt`) thấy cả ba có phản ứng, và 2007
có thêm cột sét trên thân bên bị đánh. Remake: `SkillScript` (`LateHit`, cột thân 2007) và dòng 2008 trong `SkillScriptSpec.Struck`.
[bin-native]

### Âm thứ hai của `a74` (`sqfp.d`)

- `a74` gọi `sqnj.a(sqfp.d(mã), 0)` ngay đầu hàm (0x1466ec4 → 0x1466fcc) cho **mọi** mã, trước chỗ rẽ theo mã. [bin-native, giả lập]
- `sqfp.d(I)` (0xc7bfd8), chạy giả lập sau `special_clinit` của `sqfp` (`captures/evidence-hb/fix2/snd_decode.out`, 01/12):
  - 1003 → `skill_slash_fire`, 2005 → `skill_slash_lightning`, 4004 → `skill_slash_ice`;
  - mã có trong `sqfp.h[]` (dò bảng 0xc7c3cc) → `"skill_" + mã` (`StringBuilder.append("skill_")`, rồi `append(I)` mã ở 0xc7c9dc):
    1000, 1001, 1004, 1005, 1006, 1007, 1008, 2000, 2003, 2004, 2006, 2007, 2008, 4000, 4001, 4002, 4003, 4005, 4006, 4007, 4008;
  - còn lại (1002, 2001, 2002) → `null`, không phát.
- APK có đúng 21 tệp `audio/sfx/sfx_skill_<mã>_01.wav` cho 21 mã trên.
- Âm này phát cùng khung hình với âm niệm `sqfp.c` (`sqnc.a46`, xem [Tài sản](#tài-sản)). Thứ tự hai âm trong khung hình chưa đo.
- Remake: `SkillScript.SkillSound` (bảng `SkillScriptSpec.SkillSounds` + `Sword.Sounds`), gọi trong `BattleController.CastSkill`
  sau `CastSound`; khóa `skill_<mã>` trong `Resources/BattleArt.asset`.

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
- Đây là vòng lửa trên từng ô biến thành Kiếm lửa (danh sách `j` của `s2c/20`, xem [05-battle](events/05-battle.md#s2c-20)).
  `a74` đặt nó ở **góc trên-trái** ô (`X(c), Y(h)`, không cộng ½) với neo 3, nên tâm vòng nằm ở góc ô (0x14704fc). Đã kiểm `sqns.a`
  (0x16b0560 `a_(x1, y1)`), không có lệch thêm. [bin-native]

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
  `A = x − C/2` (chia nguyên), `B = y − D` (giữa ngang, đáy ở `y`). `F = 1`. Remake `SkillEffect` (`Drop`): `x − (BoxW >> 1)`, `BoxW`
  nguyên; trước 02/12 ra 222,5 ở chỗ game ra 223.
- **Tick** (0x16c6b80): `f ≥ 1` → `f−−`. Hết chờ mà đang động tác 1 → động tác 0. Động tác 0 hết → `F = 0`.
- **Vẽ:** vẽ chung, `E` = byte neo động tác 0 = 0 (trên-trái).
- **Tấm 1007099:** động tác 0 hộp 620×504, không lặp, `[3,3,1,1,0,0,2,2,2,4,4,4]` (12 tick). **4007099:** động tác 0 792×800,
  `[0,0,1,1,1,2,2,3,3,3,4,4,4]`; động tác 1 hộp 528×532, nên khi có trễ, `C, D` lúc đặt lấy theo hộp này (đọc đúng như mã,
  0x16c65ec–0x16c690c).

### `sqnx`: 1008 Hỏa Phụng Liêu Nguyên

- **Đặt** `a(x, y1, _, y2, _)` (0x16c97ac): động tác 0, `o = 0`, `s = 1`. `A = x − C`, `B = y1 − D` (mép phải ở `x`, đáy ở `y1`;
  `sub w3, w21, w24` ở 0x16ca21c, không chia 2). Đích `p = x − C`, `q = y2 − D`. `F = 1`. Không có trễ.
- **Tick** (0x16ca9b8): động tác 0 hết → động tác 1. Động tác 1: `s += 2` (0x16cb238), `h(q, s)` (0x16cb754), nhanh dần 3, 5, 7…
  mỗi tick. Tới nơi → `F = 0` (0x16cb8f0). `a74` truyền `y2 = a79(0, y1, o)`, bằng 0 khi `o = 1`, nên `q = −D`: con phượng **bay
  thẳng lên** khỏi màn, không rơi xuống. [bin-native]
- **Tấm 1008099:** động tác 0 hộp 380×780, `[0,0,0,0,1,1,1,2,2,2,3,3,3,4,4,4,5,5,5,6,6,6,7,7,8,8]` (26 tick, đứng yên); động tác 1
  một bước, khung 0 (184×168).

### `sqny`: 2000 Xích Lôi Công

- Hàm dựng luôn gọi `sqgp.a(2000)`: `E[0]` = ảnh 2000002, `E[1]` = ảnh 2000003 (0xd11b48, 0xd12344); `x = E[0].rộng >> 1`,
  `y = E[1].rộng >> 1`; `E = 3`. [bin-Java + bin-native]
- **Đặt** `a(_, _, _, _, đời)` (0x16d0d54): `f = 1`, `F = 1`, `t = đời`, `u = 5`. Danh sách điểm đến từ `a(int[] xs, int[] ys)`
  (0x16d1508).
- **Tick** (0x16d1a0c): `u > 0` → `u−−`; không thì `f++` (nếu còn điểm), `u = 5`: mỗi 5 tick (200 ms) hiện thêm một tia. `t ≥ 1` →
  `t−−`, về 0 thì `F = 0`. Nhấp nháy: `v` đổi 0 ↔ 1 mỗi 2 tick.
- **Tick** đầy đủ (0x16d1a0c, đọc theo nhánh): `u > 0` → `u−−`; không thì (`f < số điểm` → `f++`) và `u = 5` (0x16d2b1c). `t ≥ 1` →
  `t−−`, về 0 thì `F = 0` (0x16d356c). `w ≥ 1` → `w−−`; không thì `w = 1`, `v = 1 − v` (0x16d32ec, 0x16d3a00/0x16d3b08). [bin-native]
- **Vẽ** (0x16d3c7c): với `i < f`, tia lửa động tác 0 của tấm tại `(d[i], e[i])` (2 bước, `[0,0,1,1]`, lặp, neo 3); rồi đoạn sét từ
  điểm `i` tới `i + 1` với `i < max(f − 1, 0)` (0x16d49a0). Đếm ô tia lửa `o` bắt đầu −1: T k vẽ ô `[(k − 1) mod 4]`. [bin-native,
  giả lập 01/12]
- **Điểm** (`a74`): `xs = a79(X(c), Tx, o)` với `X(c)` = tâm ô trên màn, nên sau `a76(o)` các tia lửa nằm đúng tâm ô bị phá.
- **Một đoạn sét** (0x16d5278–0x16dc7cc, đọc bằng cách đặt sẵn 8 hướng vào 0x16d5a70): con trỏ `(x, y)` đi từ điểm `i` tới
  `(nx, ny)`; mỗi bước `x2 = x ± 28` về phía `nx`, quá đích thì kẹp bằng `nx` (cùng cho `y`; `x == nx` cũng bước rồi kẹp). Mỗi bước vẽ
  một mảnh, vùng ảnh `(v·nửa, 0, nửa, cao)` với `nửa = rộng >> 1` (`sqny.x`, `sqny.y`):

  | Hướng bước | Ảnh | Phép J2ME | Vẽ tại | Neo |
  |---|---|---|---|---|
  | phải-xuống | `E[0]` 2000002 | 0 | `(x, y)` | 20 (trái + trên) |
  | trái-lên | `E[0]` | 0 | `(x2, y2)` | 20 |
  | trái-xuống | `E[0]` | 2 (gương) | `(x2, y)` | 20 |
  | phải-lên | `E[0]` | 2 | `(x, y2)` | 20 |
  | phải | `E[1]` 2000003 | 0 | `(x, y)` | 6 (trái + giữa dọc) |
  | trái | `E[1]` | 0 | `(x2, y2)` | 6 |
  | xuống | `E[1]` | 5 (xoay 90°) | `(x, y)` | 17 (giữa ngang + trên) |
  | lên | `E[1]` | 5 | `(x2, y2)` | 17 |

  Mảnh luôn vẽ từ đầu trên-trái của bước; hai mảnh không xoay vẽ qua `sql.a(sqp, sx, sy, w, h, phép, x, y, neo)`, mảnh thẳng không
  xoay qua hàm vẽ vùng không phép biến đổi. Lặp tới khi `x == nx && y == ny`. [bin-native]
- **Neo của ảnh cũ** (`sql.a52` 0x258b21c, LOW tới `SpriteBatch.draw`): nửa rộng/cao là `w >> 1`. **Phép 5** (`sql.a47` 0x25886d0):
  `x += w`, neo theo `w, h` **chưa xoay**, rồi xoay −90 quanh góc; hộp thấy được là `(trái + w − h, trên, h, w)`. Ví dụ mảnh dọc 27×13
  tại (420, 228) neo 17 → x 421…434, y 228…255. Remake: `LegacyImages.VisibleTopLeft` (cùng quy tắc với
  `FighterMotion.RageFrontTopLeft`). [bin-native, sửa 01/12]
- **Tấm 2000099:** động tác 0 hộp 96×100, neo 3, `[0,0,1,1]`.
- **Remake khác gốc (chủ game đặt 11/12):** đời chuỗi, bước trúng đòn và chờ trận tính theo **tối đa 4 điểm**
  (`SkillScriptSpec.ChainPacedPoints`): `đời = 15 + 5·min(n, 4)`, trúng ở `9 + 5·min(n, 4)`. Tới 4 điểm (cấp 1, phá 1–3 quân) giữ
  đúng gốc, 6 bước một tia. Nhiều điểm hơn thì 18 bước (khoảng của 4 điểm) chia đều cho các tia, ít nhất 1 bước một tia
  (`SkillChain.RevealWait`). Cấp 20 phá 12–14 quân: gốc đời 80–90 bước, chờ 58–65 tick (2,3–2,6 s); remake đời 35 bước, chờ 28 tick
  (1,12 s). Test: `LoiSkillTests.Chain_2000_with_many_broken_cells_lasts_like_four_points`.

### `sqoa`: 2004 Chấn Lôi Ma Công

- Hàm dựng: `H = int[10]`, `N = int[9]`, `O = int[246]`, `F = 0`. [bin-Java]
- **Đặt** `a(x1, y1, x2, _, _)` (0x16dd908): vị trí `(x1, y1)`; `H[0..3] = 0`, `H[4] = x1 + (x2 − x1)/3` (nhân 0x55555556 ở
  0x16de040), `H[5..9] = x2`; `x2 > x1` → `h = 0`, `E = 6`, không thì `h = 2`, `E = 10`; `o = −1`; `F = 1`. **Không đọc trễ**: tia hiện
  ngay T1.
- **Tick** (0x16dfa54): động tác hết → `F = 0`. **Tấm 2004099:** động tác 0 hộp 440×440, neo 6, không lặp,
  `[0,0,1,2,2,2,2,2,2]`.
- **Vẽ** (0x16dff24, giả lập tới `SpriteBatch.draw`, checklist 10 mục 2004): bước theo bảng tick ở `o` (T k có `o = k − 1`).
  - **Bước 0, 1** (`sqoa.a5` 0x16e0f00): **một khung** (0 hoặc 1) bằng `sqdx.b(sql, khung, A, B, h, E, 0)`, neo theo cỡ của chính khung
    (`sqdx.b12` 0xb165b8), không dùng hộp 110×110 của động tác: khung 0 y 357,5…412,5, khung 1 y 342,5…427,5 khi `B = 385`.
  - **Bước 2**: `a7` (0x16e52cc) dựng `N = [4, 3, 2, 86, 50, 52, 98, 3, 2]` (khung đầu, khung khúc, khung đuôi, dài đầu, bước khúc,
    rộng khúc, rộng đuôi, lệch y khúc, lệch y đuôi); `a8(N, A, B, h, H[o], O)` (0x16ea970) với `d = |H[o] − A|`, theo chiều bay:
    đầu khung 4 tại `(A, B)`; đuôi khung 2 tại `A ± max(86, d − 98)`, y `B + 2` (đuôi chạm `H[o]`); khúc khung 3 rộng 52 tại
    `A ± (86 + 50i)`, y `B + 3`, khi còn trước đuôi, khúc cuối cắt còn `|đuôi − x| + 2`. Thứ tự vẽ: đầu, các khúc, đuôi.
  - Theo tick: T4 (`o = 3`, `H = 0`) tia dài `|0 − A|` (bên 1 chạm x = 0, bên 0 với A = 316 tới x 632; game làm vậy thật); T5 một phần ba
    đường (đuôi sát đầu); T6–T9 tới `x2`. Ví dụ bên 0 (316, 385) → 861: T6 đầu 316…404, 8 khúc 402…765, đuôi 763…861.
  - Remake: `Core/Battle/Presentation/ShockBolt.cs` (`Reach`, `Build`), vẽ khung bằng `FxFrames`; hằng `SkillFxSpec.Shock`.
- **Đầu lâu** của nhánh 2004 trong `a74` (0x148c638): `a69(t, 1, 0, 0)` khi `sqce.g > 0` của bên bị đánh. `sqce.e(I)` chỉ được
  `sqnc.a46` (0x1531148, nhánh 2004) gọi ngay trước `a74`, với `sqnc.P = t + 1` (`a45` 0x1527a40); `t` = `sqsz.t` = số đọc thứ 4 của
  `s2c/20` (sau số đầu, số long, mã kỹ năng; `sqpv.L52` 0x18cd130). Vậy đầu lâu hiện khi `t + 1 > 0`. Remake: `MoveResult.SkillArg`
  (mặc định `−1`), `SkillScript.Plan(…, arg)`. **Server phải gửi `t`** đúng chỗ đó (xem [events/05-battle.md](events/05-battle.md#s2c-20));
  chưa có gói thật của 2004 nên chưa biết giá trị, bản chơi thử (`OfflineBattleSpec.SkillArg`) gửi `−1`. [bin-native, giả lập]

### `sqob`: 2006 Bách Lôi Uy Vũ

Lời gọi trong `a74` (đọc riêng cho bên 0 và bên 1, 4 vòng). `L = p.a − 68`, `R = p.a + p.c + 12` (`p` = khung bàn):

- Tia đầu: `x1 = L − rand(150)` (bên 0) hoặc `R + rand(150)` (bên 1), `y = e(c, C.y + C.h/2 + 4)`, `x2 = a79(Tx, x1, sT)`, trễ 6
  (0x14870f0), `a76(sT, x1, y)` (0x1488ca4).
- Mỗi mục tiêu `k` thứ `i`: `y = Y(h)` = **tâm hàng** (165 cho hàng 1 ở u = 48, giả lập `A74.py 2006`; sửa 01/12), `x1 = L` hoặc `R`, cộng `−40` (bên 0) / `+40` (bên 1) khi `i` lẻ;
  `x2 = a79(L + p.c + 124, x1, o)` (bên 0) hoặc `a79(p.a − 112, x1, o)` (bên 1); trễ 6 (0x148a7d8), `a76(o, x1, y)` (0x148a9a0).
- 3 tia đuôi `k = 0…2`: `y = e(c, C.y + C.h/2 + 4 − 40 + 20k)`, `x1` như tia đầu (một `rand(150)` mới), `x2` như tia hàng nhưng hệ
  số `sC`; trễ 6 (0x148b984), `a76(sC, x1, y)` (0x148bb4c).

Lớp:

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
- **Tick** (0x16fdb20): `t ≥ 1` → `t−−`, về 0 → động tác 0. Động tác 0 hết → `F = 0`. Theo [một lần cập nhật](#đơn-vị-và-cách-vẽ-chung):
  có trễ thì T(trễ) đã thấy `o = 1`, 12 lần vẽ; không trễ (`t ≤ 0`, như cột thân khi không có `k`) thì `o = −1`, ô `[0]` từ T1, 13 lần
  (giả lập `sqoc.a` 0x16fb900).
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
- **Tick** (0x17113f4): động tác 0 → `g(p, r)`, tới nơi → động tác 1; động tác 1 hết → `d(false)` ở 0x1711c4c, tức `F = 0`: mã
  phương thức nạp ở 0x1711de4 từ bảng chuỗi (`"d"`, `"(Z)V"`, độ lệch 0x154 và 0x355). [bin-native]
- **Tấm 4002099** (neo 10): động tác 0 hộp 240×128 `[0,0,1,1,2,2,2]`; động tác 1 hộp 160×84 `[0,0,1,1,2,2,3,3]`.

### `sqoh`: 4003 Băng Đao Kích

- **Đặt** (0x1712ec0), dùng tham số 3, 4 làm `(x, y)`: `x < sqfr.e / 2` → `h = 2`, không thì 0. Vị trí `(x, y)`, `o = −1`, `F = 1`.
  Hàm dựng `E = 33`. **Tick:** hết động tác → `F = 0`.
- **Tấm 4003099:** động tác 0 hộp 584×584, neo 33, `[0,0,0,0,1,1,1,2,2,3,3,4,4,5,5,5]` (16 tick).

### Chùm tia nội lực của 4003

`a74` với 4003, cùng một lần chạy (lúc niệm, không trễ): `sqll.c(t, 10)` (0x14867c8) rồi `sqmx.c(t, 15, 16)` (0x14884b4), `t` = bên kia
[bin-native + giả lập, 01/12]:

1. `sqll.c(t, _)` (0x11f4084): duyệt cả 10 `k[i]` (tấm 9209 **động tác 2**, hàm dựng `a(sqdx, 2, …)`), bắn vào mọi chỗ trống (`y()` =
   false; 4 tia còn sống → 6 tia mới). Gốc là **mép ruột thanh nội lực** `q[3·t + 1]` theo `sqce.n()` / `sqce.o()` (nội lực hiện tại /
   tối đa). Nhánh chọn bằng `cmp q.h, q.w` (0x11f4a64, `b.le` 0x11f4a68). **Khung ngang** (`q.h ≤ q.w`) → `x0 = sqll.a33(q, t == 1, n, o)`,
   tức `q.x + q.w·c/o` (bên 0) hoặc `q.x + q.w − q.w·c/o` (bên 1), `c = clamp(n, 0, o)`, `o = 0` → đầu rỗng; `y0 = q.y + q.h/2`.
   **Khung dọc** (`q.h > q.w`) → `x0 = q.x + q.w/2`, `y0 = q.y + q.h − q.h·c/o` (0x11f5978 / 0x11f5980), không lật. Bố cục ngang
   `sqll.c14(false)` cho `q[1]`, `q[4]` = 179 × 10 (giả lập 02/12, `captures/evidence-hb/h57/h5_burst.out`: ở 1068 × 500, nội lực
   0 / 300 / 1000 trên 1000 → bên 0 `(135 / 188 / 314, 133)`, bên 1 `(933 / 880 / 754, 133)`), nên đi nhánh ngang. Bố cục dọc
   `sqll.c14(true)` với chiều rộng thật (`N = false`) chạy thêm `sqll.a([IIII)V` 0x11d348c, biến thanh nội lực thành khung đứng 6 × 386
   cạnh bàn, nên đi nhánh dọc (`captures/evidence-hb/h57-verify/`); remake chưa có bố cục dọc. Mỗi tia: `sqlc.a(x0, y0, x0 − 5 + rand(80), y0 + nextInt() % 100, 10)`
   (chờ **10** là hằng, 0x11f6670), rồi `g(rand(10))`. Đối số thứ hai (10) không được đọc: hàm native chỉ nhận `x0`–`x2` (`env`, `this`,
   bên), `w3` bị ghi trước khi đọc (`captures/evidence-hb/h57/sqll_c.dis`, `captures/evidence-hb/review/notes.md`).
2. `sqmx.c(t, 15, 16)` = `sqmx.a(t, 15, 16, false)`: `d = t`, 15 tia động tác 1 ở thanh máu (chờ 10), rồi `g(16)`; `e = 15`, `aa`
   sai nên người bên `t` trúng đòn ở tick 6 ([bộ đếm `sqll.e`](battle-fighters.md#bộ-đếm-sqlle-và-phản-ứng-của-bên-bị-đánh)).

Chuyển động của tia động tác 2 là `sqlc.b_` như tia trúng đòn ([battle-fighters](battle-fighters.md#tia-trúng-đòn-commhsqlc)). Động tác 2
của `9209.fx` có 6 bước (khung 9–14), bảng 13 tick `{0,0,1,1,2,2,3,3,4,4,5,5,5}`, lặp (`captures/evidence-hb/n2-fix/fx9209.out`).

Remake (01/12): `SkillHitKind.Recoil` (`Count` = 0, vì đối số thứ hai không được đọc; không có hằng trong Specs) → `BattleStage.ManaBurst(t)` → `BattleStage.ManaSparks` (`SparkPool`, 10 chỗ, động tác 2, chờ
`ManaSpark.Wait`), gốc `SidePanelView.ManaEdge` (= `HitSpark.Edge` = `a33`) theo nội lực mô hình đã áp lên khung. Rồi `Struck(t, 15, 16)`
như mọi đòn. Test: `BattleLiveTests.Skill_4003_bursts_the_mana_pool_from_the_fill_end_then_15_hp_sparks_and_holds_the_target_16_ticks`.

### Vụ nổ phụ `sqke`

- Tấm `9201 + v` (`v` ngoài 0…2 thành 0): 9201 lửa, 9202 sét (dùng ở 2005), 9203 băng. Không có tấm thì `mini_explosion_fire.png`,
  `_p`, `_b` (`sqke.f`, 0x104419c). [bin-Java + bin-native]
- `a(x, y, c)` (0x10459a4): vị trí, `F = 1`, chờ `c`; `c > 0` thì động tác 0 (rỗng), không thì động tác 1. `b_` (0x104634c): chờ
  hết → động tác 1; động tác 1 hết → `F = 0`. [bin-native]
- Tấm 9201/9202/9203: động tác 1 hộp 192×192, neo 3, `{0,0,1,1,2,2,3,3,3}` (9 tick). [file]
- **Dùng lại** (đợt 2 của `sqnu`/`sqoi` gọi `e[i].a(x, y, c)` trên đúng 6 `sqke` của đợt 1, 0x16bda0c): `a(x, y, 0)` gọi `sqfa.b_(1)`
  (0xc307d0), hàm này không đặt lại `o` khi động tác đã là 1. Nên với từng ô: chờ mới ≥ 1 → động tác 0, chờ lại từ đầu; chờ mới 0 và
  vụ cũ **đang vẽ** → giữ `o`, chỉ dời `x, y` (vẽ tiếp ô đang dở ở chỗ mới ngay tick đó); chờ mới 0 và vụ cũ còn chờ, hoặc đã hết
  (`F = 0`, `o = 0`) → vẽ từ ô 0 như vụ mới. Giả lập `captures/evidence-hb/fix2/ke_reuse.out` (chờ đợt 1 = 0/2/3/4/5, chờ đợt 2 = 0/2,
  đã hết). Remake: `SkillEffect.Place` + `EffectsLayer.Burst` (`IBurst.Drawing`, `MoveTo`, `Remove`). [bin-native, giả lập]

## Kỹ năng kiếm (1003, 2005, 4004)

- `a74` gọi `sqmx.k72(bên dùng)` (0x1460680): tắt `sqjr.f` nếu `sqjr.a(side, 0).b()` (0x1460f68); `U[side] = new sqef(side, sqmx)`;
  dựng hộp `{A, B, C, D}` của **bên bị đánh** (`sqll.a[1]` khi bên dùng là 0, nhánh 0x146177c, đọc 30/11); `v = sqjr.a(side, 0).a().h / 2`
  (`sqcc.h` của bên dùng); gọi `sqef.a(v, sqll.a[side], hộp.x + hộp.w/2, hộp.y + hộp.h/2)` (0x1465900) rồi `sqmx.j71(side)` (0x1465aac).
  [bin-native]
- `sqef.a(v, _, x, y)` (0xb8b260): 6 `new sqke(v)` thành 3 hàng `k = 0…2` ở `y + 30 − 25k` (+30, +5, −20): trái tại
  `x − 10 + R % 5`, phải tại `x + 10 + R % 5`, `y` cộng `R % 10`, mỗi cái chờ `25 + rand(6)`. Rồi `c = 10`, `F = 1`. Cuối cùng nạp
  ảnh cũ theo `v`: 0 → `sqgp.a(1003)`, 1 → `a(2005)`, 2 → `a(4004)`; không ai đọc các ảnh đó. [bin-native]
- `sqef` tick (0xb8ec8c): `c ≥ 1` → `c−−`; về 0 thì `sqmx.a(1 − side, 34, 24, true)` (0xb8ffac) = `sqll.a(bên bị đánh, 34, true)`
  + `sqll.g(24)`. `sqef.a_` gọi `a_()` của 6 `sqke` **mỗi tick từ lúc dùng**, bất kể `c`. Kết quả: đòn trúng ở tick 10, các vụ nổ
  ở tick 25–30 sau khi dùng (chờ `25 + rand(6)`, ô `[1]` ngay tick hết chờ), 8 lần vẽ. [bin-native, giả lập 01/12 T25…T37; trước ghi
  35–40 là sai]
- `sqmx.j71` (0x145c2cc): `V[side] = new sqei(h/2)` (0x145d02c) đặt bằng `a_(x + w/2, y + h)` của hộp **bên dùng** (`sqll.a[0]` khi
  bên 0; 0x1460204), rồi `sqei.b()` (`F = true`, 0x1460554). [bin-native]
- `sqei` (95×62, `E = 33`, `F = false` lúc dựng) dùng ảnh cũ theo `v`: 0 → `sqgp.w` = 1003003, 1 → `sqgp.I` = 1003004, 2 → `sqgp.R` =
  1003005 (hằng 0xf4dfb / 0xf4dfc / 0xf4dfd trong `sqgp.b/c/d`, 0xcff258 / 0xcffb9c / 0xd004e0). Bảng khung tĩnh `sqei.a` (clinit
  0xb91f34): `(0,0,95,11, 0,54)`, `(0,11,95,19, 0,43)`, `(0,30,95,43, 0,17)`, `(0,73,95,34, 0,7)` (vùng ảnh x, y, rộng, cao rồi lệch
  trong hộp); bảng tick `sqei.b` = `{0,0,1,1,2,2,3,3,3}`. Tick (`b_` 0xb91a5c): `c_()` đúng thì `F = false`. `sqei.b()` (0xb915d4) đặt
  `o = −1`, nên vết chém vẽ T1 ô `[0]` … T9 ô `[8]` (9 lần), tắt T10. [bin-native, giả lập]
- `U[]` (các `sqef`) vẽ ngay sau danh sách hiệu ứng `H`, `V[]` (các `sqei`) vẽ sau `U` (trace `sqmx.a40`: `H` 0x14219d0, `U` 0x1423e64,
  `V` 0x1425530). Remake: nút `Sword Bursts` rồi `Sword Slashes` ngay sau `Skills`. [bin-native]
- **Người dùng lao tới chém**: `sqmx.a(1 − bên, 34, 24, true)` có `z` đúng (`mov w6, 1` 0xb8ffa8), nên `sqll.a34` rẽ ở 0x11fb5d8 sang
  `a(IZZZZZ)` của người dùng (0x11fdca0 / 0x11fde40): lao, vung, va chạm, nhảy về như đòn ăn kiếm, với `n = 34 − 5`. Remake:
  `SkillHit.Rush` → `SkillCaster.Flush` gọi `FighterView.Attack(…, 34, 0, false)`. Cờ `jr` lúc đó (trượt / đỡ / vết chém còn từ gói
  trước) remake để 0: Còn mở. [bin-native]
- **Biến thể nổ và vết chém** theo `v = sqcc.h / 2` của **bên dùng** (`k72` đọc `h` 0x1464d64, `j71` 0x145c998). `sqcc.h` là byte hệ của bản ghi `s2c/22` (`sqpv.e` 0x186012c, ghi ở 0x1861bc4 → 0x1861e10; REA 03/12). Remake: `BattleController`
  truyền `Fighter.Element` của bên dùng vào `SkillCaster.Cast(result, element)`. [bin-native]
- Tấm `1003099`, `2005099`, `4004099` có trong `vfx/skills/` nhưng không mã nào nạp: chỉ `sqc.b` dựng `mã·1000 + 99`, ba mã này không
  có lớp `sqc`, và không có hằng 1003099 / 2005099 / 4004099. [bin-native]

## Biểu tượng tăng/giảm chỉ số (`sqop`)

- `sqmx.a69(side, loại, z1, z2)` (0x1459b8c): duyệt `sqmx.E[side]`; có `sqop` nào cùng `b == z1` và `a == loại` thì **không thêm**
  (không chồng, 0x145a6e0, 0x145a8a8); không thì thêm `new sqop(loại, z1, 8)` (0x145ac40). Rồi phát âm `sqnj.a(z1 ? "skill_buff_up" :
  "skill_debuff")` (ô GOT 656 = +0x290 nạp ở 0x145aed4, 664 = +0x298 ở 0x145b1e0; gọi 0x145b034) mỗi lần gọi, kể cả khi không thêm
  (sửa 03/12: bản cũ gọi đây là "dòng chữ"; remake `BuffIcons.Add` phát `SkillFxSpec.Icons.UpSound` / `DownSound`) và gọi `sqmx.j(side)`. Hàm dựng `sqop` bỏ qua số 8 truyền vào, luôn `e = 8`. [bin-Java + bin-native]
- **Gỡ**: `sqmx.a(side, loại, z)` (`a70`, 0x145b3e4) tìm `sqop` cùng `b, a` trong `E[side]` và `removeIndex` (0x145c180). Trong `sqmx`
  không ai gọi `a70`; `t10` (tạo trận) và `c9` dựng lại `E`. Người gọi là `sqnc.v()` (0x15586e8), chạy mỗi lần đổi lượt (từ `sqnc.d`
  0x14c80c0 và `sqnc.w` 0x156e820): đọc bộ đếm `sqce.e()`, `g()`, `h()`, `i()`, `f()`, gọi `sqce.s()` (0x8d8070, giảm các trường `c, d,
  e, f, g`), rồi gỡ: `e` → `a70(bên, 1, true)` 0x155af64, `g` → `(0, true)` 0x155b4d0, `h` → `(2, true)` 0x155ba40, `i` → `(1, false)`
  0x155bfb4, `f` → `(1, false)` 0x155c524; xong gọi `sqmx.h(I)`. Bộ đếm chỉ được nạp trong `sqnc.a46` (0x1530df4…0x1531264) bằng số
  lượt lấy từ gói kỹ năng (`[x29 − 0x50]`, có lẽ `t` của `s2c/20`). Remake chưa gỡ (cần bộ đếm mỗi bên + số lượt trong gói). [bin-native]
- Ảnh: tấm `9216` (`vfx/battle/9216.png` 256×216), động tác = `loại` khi `z` đúng, 3 khi sai. Không có tấm thì `skill_stat_updown.png`
  (68×17, bốn ô 17×17 cùng thứ tự, vùng `(f·17, 0, 17, 17)`). [bin-native + file]

| Động tác | Biểu tượng | Khung (x, y, w, h) | Lệch trong hộp 108×108 | Dùng cho |
|---|---|---|---|---|
| 0 | khiên | (68,112,92,104) | +8, +4 | 2001 Kim Cang Hộ Thể |
| 1 | kiếm | (0,0,64,124) | +20, −8 | 1002 Đại Lực Công |
| 2 | sét | (176,0,76,104) | +16, +4 | 2002 Lôi Thần Nhập Thể |
| 3 | đầu lâu | (68,0,104,108) | 0, 0 | 2004, 4002 (debuff trên bên bị đánh) |

- Tick (`sqop.a_`, 0x1723dfc): `e ≥ 1` → `e−−` và thôi (0x17244a8); không thì `c ≥ 7` → `c = 0` (0x1724840), không thì `g++`, `g ≥ 4`
  → `c++`, `g = 0`. Chu kỳ 29 tick. Vẽ (`a_` 0x1722700): `e > 0` thì không vẽ (0x1722a38); không thì `i.a_(sql, x, y + c/2)` (0x1723360),
  `i` là `sqfa` của tấm 9216 động tác `f` (neo của động tác = 0, trên-trái). [bin-native]
- Xếp hàng (`sqmx.a40`, 0x141b328–0x141cd14, đọc theo nhánh): `n` biểu tượng của bên `i`, biểu tượng `k` ở
  `x = A + (C − 17n)/2 + 15k + lệch`, `y = B − 15`, với `lệch = C/2 − 20` cho bên 0 và `20 − C/2` cho bên 1 (rẽ ở 0x141c72c); `A, B, C`
  = `d_()`, `l()`, `m()` của `sqll.a[i]`. Biểu tượng vẽ **sau** nhân vật nên nằm **trên** nhân vật (trace `sqmx.a40`: `sqll.a(sql)` vẽ
  khung + hai nhân vật ở 0x1418984, rồi mới đọc `E[]` và gọi `sqop.a_` ở 0x141ccc8; sửa 30/11, bản cũ ghi ngược). Remake: nút `Buff Icons`
  ngay sau `Fighters` và tia. [bin-native]

## Phản ứng của hai bên

Chuyển động đủ của nhân vật và quái (lao tới, trúng đòn, né, đỡ, niệm chú, thua): [battle-fighters.md](battle-fighters.md).

- **`sqll.a(side, n, z)`** (0x11f743c): gán `aa = z`, đọc dữ liệu `sqce` của người đang đứng bên đó (`G[side][T[side]]`), cập nhật bộ
  đếm `e, f` theo `n`, ghi `d = side` (0x11f9354), rồi bắn tia trúng đòn vào **chỗ trống** của bể chung `sqll.j[25]` (`y()` = false),
  **tối đa 15** (giả lập `captures/evidence-hb/n2-fix/struck_pool.out`: 5 chỗ bận → 15 tia ở chỗ 5…19; 12 bận → 13; 20 bận → 5).
  Tấm **9209 động tác 1**. Gốc: `x0 = sqll.a33(q[3·side], side == 1, sqce.m(), sqce.l())` = **mép ruột thanh máu theo tỉ lệ máu**,
  `y0 = q.y + q.h/2` (`struck_origin.out`; `z` không đổi gốc). Mỗi tia: đích `(x0 − 5 + rand(80), y0 + nextInt() % 100)`, chờ `n − 5`,
  bước hình đầu `rand(10)`. Chi tiết và chuyển động: [battle-fighters](battle-fighters.md#tia-trúng-đòn-commhsqlc). Rồi, **chỉ khi `z`
  đúng**, gọi `sqa.a(n, bool×5)` của người **bên kia** (`a[1 − side]`: 0x11fdca0 / 0x11fde40), tức đòn lao tới; kỹ năng gọi với `z` sai
  nên không ai lao. `sqll.k[10]` giữ tia động tác 2 ([Chùm tia nội lực của 4003](#chùm-tia-nội-lực-của-4003)). [bin-native + giả lập]
- **`sqll.g(n)`** (0x11f36a0): `l = (l == 0) ? n : (l < n ? (l + n) >> 1 : l)`. `l` là bộ đếm **giữ**: mỗi tick `sqll.a_` (0x11e6dc0),
  bên `i == d` có `l ≥ 1` thì `l−−` và ba thanh V, W, X của bên đó **đứng yên**; bên kia vẫn chạy. Chi tiết:
  [battle-screen](battle-screen.md#giữ-thanh-khi-bị-đánh-sqlld-sqlll). [bin-native + giả lập]
- **Thanh `sqoy`**: `a(từ, tới, tối đa, c)` (0x173bd58) gán `e` = hiện tại, `f` = đích, `g` = tối đa, `d = true`. `c()` (0x173cd00)
  dời `e` về `f` mỗi tick (hằng 6 và 30/100 ở 0x173d594, 0x173d924–0x173d938), tới nơi thì `e = f`, `d = false`. Vẽ (`a5`,
  0x173f860) một ảnh lấp duy nhất: **không có thanh "bóng" trễ**. [bin-native]
- **Tư thế niệm chú**: `casting_ball.png` (`sqgp.r`) chỉ dùng trong `sqll.c6` (0x11b7bec) để dựng `sqnm`, tư thế 6 của nhân vật
  (`sqeb.b(6)`). Bật **cùng tick** với hiệu ứng: `sqnc.a46` gọi `sqa.b(Z)` của bên dùng (0x15322a8 / 0x153240c) ngay trước
  `sqmx.a74` (0x1532854). Tấm **9210**: động tác 0 `{-1,-1,0,0,1,1,1}`, 1 `{0,0,1,1,2,2}`, 2 `{0,0,1,1,2,2,3,3,4,4,4}`; hộp 204×148, neo 36.
  [bin-native + file]
- **Lửa giận** `fire_rage.png` / `fire_rage_ext.png` (`sqgp.W/X`): trong `sqa.m = new sqec(W, X)`, tấm **9200** (động tác 0 `[0,0,1,1,1]`,
  1 `[0,0,0,2,2,2]`, 2 `[0,1,1]`, hộp 130×204 neo 36; động tác 3 hộp 150×130). `sqeb.a_14` chạy nó (0xb54858). Bật bởi `sqa.h()` khi bên
  ra đòn **nộ đầy** (`sqjr.f`), 13 tick trước khi lao. Chạy động tác 0 → 1 → **2** → tắt (4, 5, 2 tick; mỗi động tác đổi khi tới ô
  cuối nên ô cuối không vẽ), hai lớp (sau lưng + 3 ảnh khung 12 phía trước): xem
  [battle-fighters](battle-fighters.md#lửa-giận-khi-nộ-đầy). [bin-native + file + giả lập]
- **Khiên** `barrier.png` (`sqgp.s`): `sqa.o = new sqdz()`, tấm **9207** (3 khung 204×204, `{0,0,1,1,2,2}`, neo 33, không lặp). Chạy
  trong `sqeb.a_14` (0xb5512c). Bật bởi `sqa.j()` khi người chơi **đỡ** đòn (`flags[2]` = 4, `sqeb.a(ZZ)`). [bin-native + file]

## Màn hình

- **Không rung, không chớp, không camera.** `sqmx.a40` (vẽ) và `sqmx.A38` (cập nhật) không có `translate`, số ngẫu nhiên hay
  `setColor` nào ngoài phép phóng to từng hiệu ứng (`a26`/`a27`). [bin-native]
- **Thứ tự vẽ** trong `sqmx.a40` (0x140d550): nền `sqlm` → bàn `sqbl` → con trỏ `sqex`, `sqdg`, gợi ý `sqdp` → hai bên và nhân vật
  `sqll.a(sql)` (0x1418984) → biểu tượng `E[]` (`sqop.a_` 0x141ccc8) → danh sách `F`, `I`, `G` → **hiệu ứng `H`** (0x14219d0) → kiếm
  `U[]` (0x1423e64) → vết chém `V[]` (0x1425530) → đồng hồ `sqcz` → `sqch` → chữ số `sqeu` (`R`, 0x14277a4…0x1427ef8) → banner thắng/thua
  `sqdt`. Hiệu ứng kỹ năng nằm trên bàn cờ và nhân vật, dưới đồng hồ; **chữ số sát thương nằm trên hiệu ứng kỹ năng và đồng hồ**.
  Remake (`BattleStage`): `Fighters` → tia → `Buff Icons` → … → `Effects` → `Skills` → `Sword Bursts` → `Sword Slashes` → `Clock` →
  `Numbers` → `End`. (Sửa 30/11: bản cũ đặt `E[]` trước nhân vật.) [bin-native]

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
    Khung 340 × 286 (ô + 64), tấm tiêu đề từ −5 tới 35, ô cuộn từ 44, khung cao hơn tâm màn 3: bảng vị trí ở
    [battle-ui](battle-ui.md#khung-hộp-kỹ-năng-và-túi-đồ).
  - Lưới `com.g.t.sqex` trong `ScrollPane("scroll-pane-none")`, ô 300 × 222, chỉ cuộn dọc.
  - Nút đóng `btn-close` 36 × 36 ở góc trên phải trong khung (`sqv.g()`, 0x2891cb8).
- **Lưới** `sqex`: chỉ kỹ năng đã học (cấp ≥ 1); `o = min(5, m)` cột, ô 42 cách 47; rộng `47·o − 5`, cao `47·n + 62`. Biểu tượng
  `skill<hệ>` hoặc `skill<hệ>grey` (dải 9 ô 42 × 42, ô = `mã % 100`). **Xám** khi `sqcc.v < sqon.e` (0x38cb17c). Ô đang chọn có bốn
  góc `slot-focus`. Chạm vào khe giữa các ô không tính. [bin-native]
  Remake (chủ game chọn 11/12): dấu chọn dùng chung `BagDialog.FocusCorners` với Túi đồ, bốn góc 12 ôm sát ô 42, nhảy ra 3 mỗi
  5 tick, cho hai hộp trông giống nhau (trước đó là một ảnh `slot-focus` kéo cả ô 47, đứng yên).
- **Chữ dưới lưới**: tên (regular18, #0b1b59); "Tiêu hao nội lực: " + nội lực/25 + " thành nội lực" (regular16, #416cae;
  `sqol.b`, 0x1718a90); mô tả cấp hiện tại (regular16, đen). [bin-native]
- **Chọn và dùng**: mở hộp thì chọn sẵn kỹ năng đầu. Chạm một ô khác → hiện thông tin; chạm lại ô đang chọn → dùng (`sqv.e()`,
  0x288f99c): nếu `sqcc.v < sqon.e` thì không làm gì (không báo), không thì gọi `listener.d(mã, 999999)` **trước** rồi `f()` đóng hộp
  (giả lập `sqv.e8`, LR 0x2890980 rồi 0x28904fc), đóng cả khi lời gọi không gửi được gì. Không có bước xác nhận, không chọn mục tiêu,
  không có thời gian hồi. [bin-native + giả lập] Remake: `SkillDialog.Press` (gọi `use` rồi đóng, không phụ thuộc kết quả).
- **Kiểu trận 9**: `BattleStart.Kind` (= `sqmb.g`); kiểu 9 thì nút Kỹ năng (sau cổng "Chưa tới lượt") chỉ hiện toast, không mở hộp
  (`BattleScreen.OpenSkills`, `BattleSkillSpec.Kind`). Nguồn offline luôn để kiểu 0; gói nào mang `sqmb.g`: chưa nối mạng.
- **Hết trận**: trạng thái 9 của `sqnc` ẩn `sqv` và `sqm` ([battle-screen](battle-screen.md#máy-trạng-thái-sqnc)). Remake:
  `BattleController.Ended` → `BattleScreen.ClosePick` đóng hộp Kỹ năng hoặc Túi đồ (một chỗ cho cả mục 05-C14 và 03-102). Luật
  "trạng thái 15 ẩn khi `sqmb.g == 1`" chưa làm (cần móc trạng thái 15 vào `IBattleStage`).

<a id="tab-kỹ-năng-còn-mở"></a>

<a id="phím-trong-hộp-kỹ-năng"></a>
### Phím trong hộp kỹ năng (REA 05/12)

Hộp `com.g.e.sqv` gắn InputListener `com.g.e.sqz` (`keyDown` 0x287d510; dựng hộp `sqv.a1` 0x287f5e8 gọi `addListener`). Bản 1.1.2,
JNI trace (`scripts/jni/trace.sh`) + r2 + giả lập `jni/emu` [Đo code + giả lập]:

1. Đổi mã phím bằng `com.g.t.sqex.b(int)` 0x38c6b14 (giả lập): → 0, ← 1, ↓ 2, ↑ 3; bàn phím số 3 → 0, 1 → 1, 2 → 2, 5 → 3; phím khác −1.
2. Hướng ≥ 0: lấy ô kế bên `sqex.c(sqv.c)[hướng]` (0x38c6d48, mảng [phải, trái, xuống, lên]); −1 thì thôi (`tbnz` 0x287e364), không thì
   `sqv.c` = ô mới, `sqex.a(int)` đặt viền chọn, `sqv.d()` (= `d7`) đổi chữ tên / nội lực / mô tả.
3. Hướng −1: mã 66 (ENTER) hay 62 (SPACE) → `sqv.c(sqv)` = `sqv.e()` (`e8`), **dùng kỹ năng đang chọn**, cùng hàm với chạm lại ô đang
   chọn (thiếu nội lực thì thôi, C10). Mã khác trả false. Enter bàn phím số (160) không được nhận.

Bảng ô kế bên (`sqex.a(sqon[])` 0x38c04b0 dựng bảng `l`, giả lập với 9, 7, 4 kỹ năng): lưới `min(5, số kỹ năng)` cột; phải = ô sau, trái =
ô trước trong danh sách (sang được hàng kế: ô 4 → phải là 5), xuống/lên = ± số cột; ra ngoài danh sách là −1.

Remake: `Core/Skills/SkillGrid.cs` (bảng ô kế bên, test `SkillGridTests` theo đúng bảng giả lập), `SkillDialog.SkillDialogKeys` (phím
`GameInputSpec.SkillUse` / `SkillMoves`); không nhận khi đang gõ ô chữ. Chưa đọc: màn trận có phím mở hộp kỹ năng không, ESC trong hộp.

## Tab Kỹ năng, Tự động và máy chủ giả (sửa bước 4, 01/12)

Theo [checklist 05](checklist/05-skill-select-logic.md#sửa-bước-4).

- **Dữ liệu cây**: `Resources/SkillTree.txt` (dòng `S mã tên`, `L mã cấp mô tả`) chép từ `data/skills.json` (`s2c/30` của ba hệ):
  ```bash
  python3 - <<'PY'   # chạy ở gốc repo, ghi games/Assets/Games/Resources/SkillTree.txt
  import json; d=json.load(open('data/skills.json')); out=[]
  for e in '124':
      for s in d['trees'][e]:
          out.append(f"S\t{s['id']}\t{s['name']}")
          out += [f"L\t{s['id']}\t{l['level']}\t{l['description']}" for l in s['levels']]
  open('games/Assets/Games/Resources/SkillTree.txt','w').write('\n'.join(out)+'\n')
  PY
  ```
  Hỏa Kiếm Thuật 1001 dùng số gốc (18/12 từng nâng số kiếm lửa, 28/12 trả về gốc). Nếu bảng `FIRE` của
  `game-server/tools/skills-to-toml.py` lại có số, chép câu mô tả theo bảng đó thay cho câu của đoạn trên.
  Điểm, cấp nhân vật, nội lực, học trước của từng cấp lấy từ bảng theo đuôi mã `SkillTreeSpec` (giống nhau ở cả ba hệ; test
  `SkillSelectTests` so với số của `data/skills.json`). Cây hiện trong tab là cây của **hệ nhân vật**; client xin hệ nào vẫn ❓ (A9).
- **Luật nâng cấp** `SkillRules.Check` = `sqom.a` 0x1719f30: 1 → 2 (chỉ khi chưa học) → 3 → 4 → 5, câu báo `SkillRules.Message`.
  Đủ điều kiện thì `WorldData.Source.UpgradeSkill(s, mã)` (thay cho `c2s/1191 (mã, 1)`; bản mock `MockSkills.Upgrade` tăng cấp, trừ điểm).
- **Chi tiết** `SkillRules.Detail` theo thứ tự [bảng chi tiết](events/12-skills-items.md#bảng-chi-tiết-kỹ-năng), thêm dòng
  "Đã đạt cấp tối đa" (chuỗi cs[13] của `com.g.a.sqm.a2` 0x275138c) khi đã tối đa.
- **Tự động**: dải kỹ năng = `HudState.Skills` có cấp ≥ 1; `AutoSkill` lưu mã (`AutoPlay.Settings`, một cấu hình chung như `com.mh.a.sqc`);
  dòng chú thích `SkillRules.Note`. Tự chơi trong trận (`BattleFlow.PlayAuto`) theo `sqma.q`: kỹ năng → bình (ngưỡng + cờ đã uống
  `sqa.j`) → đổi viên.
- <a id="nhịp-tự-chơi"></a>**Nhịp tự chơi** (checklist 05 G5, 03/12). Cổng là `com.mh.a.sqa.a6` 0x19addb0, `sqma.q14` 0x12d4e50 gọi
  `(giờ, sqfr.c, sqf.d(), sqnc.z)`. `sqfr.c` tăng một mỗi khung trong `sqla.l` (0x10ebfa8 / 0x10ec084), nên một chuỗi khung liền nhau
  là một phiên. Khi `k+1 != c && k != c` (0x19adf6c, 0x19ae990) thì mở phiên mới: `l` = giờ, `m` = 700 + `nextInt(701)` (0x19aec90),
  `o` = false, `n` = `sqa.a7(l, m, z, x)` 0x19af690 = `x < 1 ? l+m : max(l+m, z+150+x)`. Sau đó `k = c`, cổng trả `giờ ≥ n`. `x` =
  `sqf.d()` = `sqf.f.e` (mặc định `sqg.e` = 2500), `z` = `sqnc.z` = `sqsz.I` = `System.currentTimeMillis()` lúc dựng mục hàng đợi của
  gói kết quả (jadx `sqsz.java:124`; gán vào `z` ở `w69` 0x156e35c và `e61` 0x154c2c0). Sau mỗi hành động `sqa.e()` 0x19afb0c đặt
  `o = 1`, `p` = giờ (gọi ở 0x12d5ddc, 0x12d6fac, 0x12d9418, 0x12da480); phiên còn tiếp thì chặn tới `giờ − p ≥ 4001` (0x19ae29c).
  Remake: `AutoDriver.NextWait` = `max(⌈1000/40⌉, tick nhận gói + ⌈(150 + 2500)/40⌉ − bây giờ)`, hằng ở `BattleFlowSpec.Auto`. Phần
  `700 + rng(0..700)` của game gốc đổi thành cố định 1000 ms (người dùng chốt 04/12, khác game gốc có chủ ý); mốc 2650 ms sau gói kết
  quả giữ như game gốc. `MoveResult.ArrivedTick` giữ tick nhận gói, chỉ gói đổi viên (không phải kỹ năng) đặt mốc. Không hiện gì trong
  lúc chờ; người chơi đánh tay không chờ. Giá trị `sqg.e` máy chủ gửi đè và độ lệch theo khung còn phải đo (`measure-todo.md`).
  <a id="nhịp-tự-chơi-trận-tính-giờ"></a>**Trận tính giờ** (Luyện Ngục, Bạch Hổ) dùng đúng nhịp này. Bản 0.1.147 (17/12) có lúc chờ 400 ms, bỏ mốc 2650 ms và cho con trỏ lướt 8 tick;
  chủ game bỏ cùng ngày: người chơi thấy nước đi liền nhau như bot và có thể bị quét nhầm. Đừng rút nhịp riêng cho trận nào.
  Hẹn lại (12/12): cổng gốc được hỏi mỗi khung nên lần nào chưa đi được thì khung sau hỏi lại. Remake hẹn `Delay` lúc vào Input và lúc
  bật; `BattleFlow.RearmAuto` (trong `RunInput`) hẹn lại khi còn ở Input, nhận nước mà không hẹn gì (lần đếm xong lúc không nhận nước,
  chưa chọn được nước, kỹ năng/bình gửi không được). Trước đây trường hợp đó làm tự đánh đứng tới hết trận, nhất là trận tính giờ (đòn
  quái không đưa lại về Input). Thử: `BattleFlowTests.Auto_is_rearmed_in_input_…`.

### Còn mở

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Bố cục tab Kỹ năng (khung, ảnh nền, chỗ ô, số cấp, dấu chọn, chữ chi tiết, nút, hộp chờ) | | Đã sửa theo [checklist 09](checklist/09-skill-tab-layout.md#sửa-bước-4); còn mở ở đó: ô quay `sqbt` của hộp chờ |
| Bình nào được tự uống: `sqa.a(Array)` 0x19b1ce4 đọc `sqf.p.a` (mã món) và `sqf.s` (số lượng), so với gì chưa giải (mã bị làm phẳng) | trace `sqa_a16` | Giả lập `sqa.a(Array)` với vài mã bình. Remake: cờ `BattleItem.Potion` do nguồn đặt |
| Ai đặt lại cờ đã tự uống (`sqa.a(Z)` 0x19ac548, `sqa.a()` 0x19acdfc) | | Remake chưa đặt lại (`AutoPlayConfig.PotionTaken`) |
| Nước đổi viên khi tự chơi: `com.mh.a.sqi` với thứ tự quân, `Z, Z` | | Remake vẫn dùng `MobAi` trọng số mặc định, chưa dùng thứ tự quân |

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
| `sfx_skill_cast_fire_01.wav`, `sfx_skill_cast_lightning_01.wav`, `sfx_skill_cast_ice_01.wav` | âm khi dùng kỹ năng: `sqnc.a46` phát `sqnj.a(sqfp.c(sqon.a))` (0x1531b24, 0x1531c24) | `audio/sfx/` | giả lập `sqfp.c` (0xc7bdf4): `mã / 1000` = 1 → `skill_cast_fire`, 2 → `skill_cast_lightning`, 4 → `skill_cast_ice`, khác → null (thử 999, 1000–1999, 2000–2100, 3000, 3999, 4000–4100, 5000, 0). Remake: `SkillScript.CastSound`, gọi trong `BattleController.CastSkill` |
| `sfx_skill_<mã>_01.wav` (21 mã), `sfx_skill_slash_fire/lightning/ice_01.wav` | âm thứ hai của `a74`: `sqnj.a(sqfp.d(mã))` | `audio/sfx/` | xem [Âm thứ hai của `a74`](#âm-thứ-hai-của-a74-sqfpd). Remake: `SkillScript.SkillSound`, khóa `skill_<mã>` / `skill_slash_*` trong `BattleArt.asset` |
| `9200` | lửa giận `sqec` | `vfx/battle/9200.*` | dự phòng `unclassified/fire_rage.png` 258×102, `fire_rage_ext.png` 50×43 |
| `9207` | khiên `sqdz` | `vfx/battle/9207.*` | dự phòng `unclassified/barrier.png` 204×67 |
| `9216` | biểu tượng `sqop` | `vfx/battle/9216.*` | dự phòng `skills/skill_stat_updown.png` 68×17 |
| `casting_ball.png` 243×49 | dự phòng tư thế niệm chú | `unclassified/casting_ball.png` | |
| `mini_explosion_fire.png`, `_p`, `_b` 131×32 | dự phòng `sqke` | `unclassified/` | |
| 1003003…1003005 (95×107) | vết chém `sqei` | `vfx/skills/1003003.png` … `1003005.png` | |
| `battle_skill.png`, `battle_skill_disabled.png` | nút Kỹ năng | `unclassified/` | 104×104 (bản ×2 của 52×52) |
| `skill1/2/4.png`, `skill1/2/4grey.png` | biểu tượng trong hộp | `skills/` | 756×84 (bản ×2 của dải 378×42) |
| `slot-focus.png` | góc ô đang chọn | `unclassified/slot-focus.png` | 56×56 |

## Sửa 30/11 đêm

- 1001: viên trên màn đổi sang Kiếm lửa lần lượt, viên đầu sau 15 tick, mỗi viên sau +4 (`sqmx.a74` 0x146f2d4, `sqbl.a` 0x146fbb0,
  +4 ở 0x14706ec) qua `PieceMotion.Morph`.
- 1004: ba hàng nổ ở `B − 10`, `B − 35`, `B − 60` (`sqnt.b_` 0x16b63e4), trước remake thấp hơn 20.
- 1005/4005: nổ quanh `g` = x đích ± 10 (0x16bda0c, 0x16be470) kể cả khi lật; mỗi vụ nổ lấy lệch riêng `% 5`, `% 10` trên số có dấu.
- Đòn trúng của kỹ năng (`SkillHitKind.Struck`) dùng tia `sqlc` của bên bị đánh với đếm của kỹ năng (cùng đường `sqmx.a(bên, n, t,
  true)` như đòn kiếm). `Bars`, `Recoil` (4001, 4003) vẫn chưa áp lúc đó; đã áp 01/12 (`BarHold`, [Chùm tia nội lực của 4003](#chùm-tia-nội-lực-của-4003)).
- Test `BattleLiveTests.Every_learned_skill_plays_something_when_cast_in_tick_play`: 27/27 mã vẽ ra hình khi dùng trong chế độ tick.

## Remake cần dựng

Đã dựng (30/11), toạ độ và nhịp theo các mục trên; chưa so với video:

- `games/Assets/Games/Core/Battle/Presentation/SkillScript.cs`: bảng [Từng kỹ năng trong `a74`](#từng-kỹ-năng-trong-a74) thành danh sách lời gọi
  (`SkillPlan`: hiệu ứng, phản ứng, biểu tượng, kiếm), dùng `MoveResult.Targets` = `k`, `Cells` = `j`. Hằng số ở `SkillScriptSpec`.
- `SkillEffect.cs` + `SkillEffect.More.cs`: các lớp `sqnr`, `sqns`, `sqnw`, `sqof`/`sqoh`, `sqnt`, `sqnu`, `sqnx`, `sqoa`, `sqob`, `sqoc`,
  `sqog`. `ChainEffect.cs` (`sqny`, logic ở `Core/Battle/Presentation/SkillChain.cs`), `OrbEffect.cs` (`sqod`, logic `Core/Battle/Presentation/OrbSwarm.cs`),
  `SwordEffect.cs` (`sqef` + `sqei`), `BuffIcons.cs` (`sqop`, logic `Core/Battle/Presentation/BuffRow.cs`), `LegacyImages.cs` (ảnh cũ 2000002/3,
  1003003–5 với phép J2ME 2 và 5). Hằng số ở `SkillFxSpec`.
- Thử: `Tests/EditMode/SkillScriptTests.cs`; ảnh: `mock.sh OUT skill-all` (27 mã, `skill-buffs`, `skill-mob:2000:18`),
  `skill:<mã>:<tick>[:<bên>]`.
- Tư thế niệm chú 9210 của bên dùng thuộc `FighterView` (không ở đây).

## Còn mở

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Lửa/Băng theo quy tắc tâm ô (checklist 10 G2): `X(c)` là tâm ô trên màn, nên `X(c)+½` của 1000/1007/1008/4007/4008 là tâm + nửa ô, còn `X(c)` của 1001/1006/4006 là tâm. Remake các mã đó vẫn dùng `ColX` (góc) | chưa giả lập `a74` các mã này với `m = u` | Chạy `A74.py` cho 1000…1008, 4000…4008 rồi so như checklist 10 |
| Quy tắc "đổi động tác vẫn tăng `o`" (G1) chưa áp cho Poison (4002), Palm (1005/4005), và vụ nổ `sqke` của `EffectsLayer` (remake hiện ô `[0]` ở tick hết chờ, game hiện ô `[1]`; dùng chung với 1004/1005 và nổ trên bàn) | `sqfa.a_` 0xc31af4 chung mọi lớp | Giả lập từng lớp rồi sửa |
| Giá trị `t` (số thứ 4 của `s2c/20`) khi dùng 2004 trên server thật | cllt.db không có lần dùng 2004 | Bắt một `s2c/20` của 2004 |
| Số lượt của biểu tượng `sqop` (gỡ qua `sqnc.v()`, xem [Biểu tượng](#biểu-tượng-tănggiảm-chỉ-số-sqop)) | luật đã gỡ (03/12); số lượt đọc ở `sqnc.a46` từ gói | Bắt `s2c/20` có tăng/giảm chỉ số rồi thêm bộ đếm vào `BuffIcons` |
| Danh sách `k` của các kỹ năng phá vùng (1006, 1007, 4006, 4007, 2006, 2007, 1008) là ô gì (góc vùng, tâm vùng)? Các lệch `(h+1, c+1)`, `(h+3, c+1)`, `(h+2, c+1)` đọc đúng từ mã nhưng chưa có gói mẫu | `events/05-battle.md` chỉ có mẫu 1000, 2000, 1001 | Bắt `s2c/20` của các kỹ năng này |
| Bố cục khung ảnh cũ `{x, y, rộng, cao, lệch x, lệch y}` của `sqfa` (dùng cho `sqei`) | số đọc từ clinit `sqei` | Đọc hàm vẽ ảnh cũ của `sqfa` |
| Ảnh 2000002/2000003 nạp bản ×1 (APK) hay ×2 (CDN) | bước 28 khớp nửa rộng 27 của bản 54 điểm ảnh | Frida đọc rộng ảnh `sqgp.E[0]` |
| Thứ tự vẽ tia lửa và đoạn sét của `sqny` | tia lửa đọc trước đoạn sét trong `a_4` | Remake vẽ tia lửa trước (`Open.ChainSparksFirst`) |
| Neo của động tác nổ 1006 lấy từ `sqc.d` = 1006 (0x3EE: phải + giữa dọc), trông lạ | 0x149308c, 0x6de2b0 | Cần xem video: cột lửa 1006 nằm đâu so với mục tiêu |
| `sqnu`/`sqoi` với `t = 4` (1005, 4005): sau luồng chưởng đầu có chạy lại và nổ thêm 6 vụ không | máy trạng thái 0x16bbd64; remake theo máy trạng thái: hết `t` thì động tác 1 lại, tới nơi ngay và nổ lần hai | Cần xem video: có đợt nổ thứ hai sau ~4 tick không |
| Chữ nổi sát thương của kỹ năng | chưa tới | Bắt đầu từ `sqmx.a(String, int, int, boolean)` và `sqeu` (`R[][]`) |
| `sqef.a()` (ẩn) do ai gọi, khi nào xoá `sqjr.f` | | Tìm chỗ gọi |
| Nút Kỹ năng: ai nhận `listener.d(mã, 999999)` rồi gửi `c2s/20`; `sqcc.v`, `sqon.e` (có lẽ nội lực hiện tại và nội lực cần); `sqaf.a(−240181, false)` khi đóng hộp; giá trị `sqad.q` 1/2/3 | `sqnc.d39` 0x151267c chưa dò | Frida: hook `d39` và đọc `sqcc.v`, `sqon.e` khi mở hộp |
| Ảnh 30×30 `1002000`, `2001000`, `2002000`, `4008000` | không thấy hằng nào | `native.py find` các số này và `+1`, `+2` |
