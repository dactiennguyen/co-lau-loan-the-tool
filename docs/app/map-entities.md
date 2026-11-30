# NPC, cổng và quái trên bản đồ

Đọc trong game 1.1.2 (`captures/apk-1.1.2-vc9`, jadx + `libgdx-flashds.so` arm64) ngày 30/11/2026, đối chiếu ảnh chụp có sẵn
(`captures/a1-2026-10-31/screens/s0s.png`, `captures/g1-2026-11-01/c2.png`, `captures/ct1-2026-11-01/d3.png`). Không dùng điện thoại.
Địa chỉ là hàm native `__ngen_com_mh_<lớp>_<n>::__ngen_native_<hàm>`. Nhãn **[Đo code]**, **[Đo ảnh]**, **[Suy luận]**, **[Chưa rõ]**.

Đơn vị: **client** = stage của game (ô 48, stage cao 500), x sang phải, y xuống dưới; **server** = đơn vị của gói (ô 32);
`d(n) = floor(3n/2)` (`sqjp.a`). Tấm ảnh NPC/quái là bản ×2: một điểm ảnh tấm là nửa đơn vị client.

## Tóm tắt

| Câu hỏi | Trả lời |
|---|---|
| NPC dùng tấm nào? | Gói **s2c/11** gửi luôn: bản ghi chỗ `{i32 id; string tên; u8 loại; i32 x, y, w, h; u8; i32 p; i32 q}` có `p` = tấm trên bản đồ (`110020` → `npcs/110020.png` + `110029.fx`) và `q` = chân dung trong hộp thoại (`110021.png`). Cổng có `p = q = 0`. Nhiều NPC dùng chung tấm (Lính … `110110`, tướng `110330`). [Đo gói: mọi s2c/11 đã bắt] |
| Tấm và khung? | File `.fx` (số tấm + 9), cùng định dạng tấm quái ([06-map-mobs](events/06-map-mobs.md#ảnh-quái)); byte "a" của mỗi động tác là **cờ neo J2ME** (0, 36 = đáy-trái, 33 = đáy-giữa, 3…). NPC có đúng 1 động tác, 2 khung. [Đo: đọc hết 39 tấm NPC, 172 tấm quái, 93 tấm hiệu ứng] |
| Nhịp thở? | Bảng nhịp của `.fx`: Hương Lão 10 nhịp bước 0 rồi 8 nhịp bước 1 (bước 1 nhích 2 đơn vị), như nhân vật đứng; nhịp 40 ms. [Đo file; 40 ms: Suy luận như `sqfa.o` của nhân vật] |
| Neo NPC? | Hộp động tác (nửa cỡ) có đáy ở đáy ô của bản ghi, mép trái ở `d(x) + (48 − rộng hộp tính theo điểm ảnh)/2`, nên NPC lệch trái nửa thân. [Đo code + ảnh] |
| Tên NPC? | Phông `sqey.p` = chelthmsd14 (bóng `sqb.v` = (0, 0, 0, 0,75), lệch (2, 2) ở cỡ 48), màu `Color.GOLD` = (1; 0,8431; 0; 1) = #FFD700, căn giữa hộp, đỉnh dòng cao hơn đỉnh hộp 20. [Đo code + ảnh] |
| Tên quái? | Hộp tối + ô hệ (`elementsicon`) + tên chelthmsd12 căn trái, đáy hộp ở đỉnh hình; màu `Color.RED` (1, 0, 0) boss, `GOLD` loại 1, `CYAN` (0, 1, 1) khi cấp quái ≥ cấp nhân vật + 5, còn lại `WHITE`. [Đo code; hộp: Đo video] |
| Dấu trên đầu? | Dấu hỏi `quest` (25 × 25) khi `sqkv.e()` (NPC là đích bước nhiệm vụ), ảnh `i-npc-action-normal` (36 × 36) trên NPC đang chọn (`sqlp.H`). [Đo code] |
| Cổng? | Cổng loại 0 là **biển gỗ** `com.mh.sqfu` (`gate.png`, nửa cỡ 96 × 48) sát mép trái (mũi tên chỉ trái) hay phải của bản đồ, tên trắng trên tấm biển; nút "Bản đồ" cũng là biển này. Vòng xoáy **9206** (`new sqii(new sqij(), sqjn)`) là của loại 1 (Luyện Ngục). [Đo code + ảnh điện thoại 30/11] |
| Quái đặt ở đâu, đi thế nào? | Server (s2c/43 0.0.7) gửi ô (cột, hàng) của từng quái = các ô 2 của **lớp 3** (`sqir.M`). Hộp hình đặt ở `(cột·48 + 48 − C, hàng·48 + 48 − D)`, rồi mỗi tick 40 ms đi ngang `i = d(2…4)` = 3, 4, 6 đơn vị, **không nghỉ**, quay đầu khi mép hitbox sang ô đóng hay chạm mép bản đồ. Video: Gà Điên 4,0 đơn vị/tick, đi liền, qua cả ô 2. [Đo code + video] |
| Hộp thoại? | `s2c/57` → `sqlf.a(String, String, Array)` → `com.f.sqa.a(String, String, String[], int[], int)` (0x24e8aa8) dựng `com.mh.sqcs`. Bố cục đo trên ảnh: chân dung `q` nửa cỡ, hộp trắng viền đen 640 rộng, nút xanh 113 × 107. [Đo code lớp; bố cục: Đo ảnh] |

## Các lớp

| Lớp | Là gì | Đọc từ |
|---|---|---|
| `com.mh.sqjn` | Bản ghi chỗ của s2c/11: `a` id, `b` tên, `c` loại, `d, e` x, y, `f, g` w, h (đã đổi sang client), `h` cờ, `i` = p, `j` = q | jadx; `sqfu` so `d / sqjp.b()` (48) với nửa số cột nên `d` là đơn vị client |
| `com.mh.sqii` (cha `sqfk`) | Vật đặt trên bản đồ: `j` hình `sqfa`, `g` ảnh `sqp`, `f` cổng `sqij`, `e` bản ghi, `a` tên, `c` = 64 | constructor jadx; vẽ `sqii.a_` 0xe7a9e8 |
| `com.mh.sqkv` (cha `sqii`) | **NPC** | `a(sqjn)` 0x10a5754, `a_(sql, x, y)` 0x10a8698, `c` 0x10ab9bc, `d` 0x10ac160, `e` 0x10ac52c, `f` 0x10ad038, `g` 0x10ad6bc, `h` 0x10adb90 |
| `com.mh.sqij` (cha `sqfa`) | Cổng: `sqdw.a(9206)`, không có thì `magic_gate.png` 4 khung | jadx; `a_` 0xe819c0 |
| `com.mh.sqfu` (cha `sqii`) | Biển "Bản đồ" (nút bản đồ thế giới): `x/48 < số cột/2` thì sát mép trái (A = 0), không thì mép phải (A = rộng map − C); `B = e + (g − D)/2` | constructor jadx |
| `com.mh.sqfa` | Hình động: `a_(sql, x, y)` 0xc18cdc gọi `sqfa.a(sql, x, y, bước)` 0xc2af6c → `sqdx.a(sql, động tác l, bước, A + x, B + y, h, E)` | |
| `com.mh.sqdx` | Tấm + `.fx` đã nạp: `a` = `sqdu` (khung), `b` ảnh, `c` số chia (≥ 1), `d, e` tỉ lệ. Cỡ hộp trả về đều chia `c` (`a(int)` 0xb0d6ec, `b(int)` 0xb0de0c) | jadx, native |
| `com.mh.sqkf` (cha `sqfk`) | **Quái**: `h` hướng, `i` tốc độ, `j` hitbox `sqno`, `k` bản ghi s2c/43 (`sqkh`), `L` màu tên, `r` hình | init `a(sqkh, sqcc, Texture)` 0x10480a0, cập nhật `a_()` 0x10579dc, `d(dx, dy)` 0x105c880, `c(s, h)` 0x1057558, `e(h)` 0x105b7b4, `b(s)` 0x1055fc4 |
| `com.mh.sqkg` (cha `sqfl`) | Bộ não quái: `a(sqkf, byte[][], sqt)` 0x1065edc | |
| `com.mh.sqir` (cha `sqim`) | Cảnh bản đồ: sinh quái `a(x, y, sqkh, Texture, bool)` 0xf0fbf4, nhận danh sách quái `a(byte[], byte)` 0xef66c4 | |

## `.fx`: neo và cách vẽ

`sqdx.a(sql g, động tác, bước, x, y, cờ, E)` (0xb1053c, 13,8 KB) lấy hộp động tác `sqdv.b × sqdv.c` chia `sqdx.c`, rồi theo cờ neo
(0xb115a4…0xb1176c): bit 1 (giữa ngang) `x −= w/2`, không thì bit 8 (phải) `x −= w`; bit 2 (giữa dọc) `y −= h/2`, không thì bit 32
(đáy) `y −= h`. Sau đó vẽ từng mảnh (`sqdv.g/h/i/j`) bằng `sql.a(sqp, sx, sy, sw, sh, …)`. [Đo code]

Cờ neo nằm ở byte thứ 6 của mỗi động tác (trước đây ghi là "a (36 hoặc 0)"): NPC 0 (trên-trái), quái 36 (đáy + trái), hiệu ứng
3, 6, 10, 33, 40. Byte "phụ" (u16) là 0 hoặc 512. [Đo file]

## NPC (`sqkv`)

**Đặt chỗ** `sqkv.a(sqjn)` (0x10a5754): `e = sqjn`; gọi `a_()`; `A = jn.d + (jn.f − C)/2` (0x10a608c); `B = jn.e + 16 + jn.g − D`
(0x10a63d4…0x10a6704); `b(jn.b)` gán tên. [Đo code]

**Vẽ** `sqkv.a_(g, x, y)` (0x10a8698), theo thứ tự:

1. `sqii.a_(g, x, y)`: vẽ hình `sqfa` ở `(A + x, B + y)` với cờ neo của động tác (NPC: 0, trên-trái).
2. Nếu có ảnh `sqii.b`: `g.a(texture, A + C/2 + x, B + y, 33)`.
3. Nếu có tên: `sqey.p.setColor(Color.GOLD)`, `sqey.p.a(g, tên, A + C/2 + x, B + y − 20, 1)` (0x10ab2c8; căn 1 = giữa), `setColor(WHITE)`.
4. Nếu `e()`: `sqj.b(g, sqh.r, A + C/2 + x, B + y − 10, 33)` = dấu hỏi `quest` đáy-giữa.
5. Nếu `f()`: `c(g, x, y)` = `sqj.b(g, sqh.p, g() + x, h() + y, 33)`, ảnh `i-npc-action-normal`.

- `f()` (0x10ad038) = `sqlp.H != null && sqlp.H.equals(this)`: NPC đang được chọn. [Đo code]
- `e()` (0x10ac52c): đọc `sqkv.o`, `sqin.r.a()` (`sqmj`) và `sqkv.e.c`: NPC là đích của bước nhiệm vụ hiện tại. [Đo code các trường; nghĩa: Suy luận]
- `g()` = `A + C/2`; `h()` = `B − (e() ? d() + 10 : 15)`, `d()` = `sqj.d(sqh.r)` = cao ảnh quest (0x10adb90, 0x10ac160). [Đo code]

**Đối chiếu ảnh s0s** (M1, camera (0, 604), 1200 × 540 = 1,08 điểm ảnh/đơn vị): dò khớp khung 0 của `110020` nửa cỡ ra góc hộp
**(480,5; 842)**, đáy 912 = đáy ô (576 + 32) × 1,5; chữ tên vàng từ x 478 đến 607 điểm ảnh, giữa **502** đơn vị = giữa hộp (504) trừ 2,
đỉnh nét 824. [Đo ảnh]

Hai cách đọc chưa khớp nhau hết: theo code, A dùng C = **94** (rộng hộp tính bằng điểm ảnh, ra 481 đúng như ảnh), nhưng tên ở
`A + C/2` lại ra đúng ảnh với C = **47** (nửa cỡ); B theo công thức chỉ khớp khi `jn.e = d(y) − 16` và D = 69. Biển "Bản đồ" của s0s
cũng cao hơn `d(y)` 16 như vậy. Chỗ gán `sqjn.e` (bộ đọc s2c/11) và chỗ C, D đổi cỡ chưa đọc. Unity theo ảnh. [Chưa rõ trong code]

Unity (`NpcPlacement`): góc hộp `(d(x) + (48 − rộng)/2, d(y + 32) − cao/2 − 1)`, tên giữa hộp ở đỉnh hộp − 20, ảnh chọn đáy ở đỉnh − 15. Mock `npc-m1` dò khớp ra hộp (481,0; 842,2), ảnh game (480,5; 842). NPC, cổng, quái đều vẽ **sau lớp ô** (trên s0s Hương Lão đè lên cỏ, hoa hồng nằm sau tay), trước nhân vật. [Đo ảnh]

## Cổng: biển `sqfu` (loại 0) và vòng xoáy `sqij` (loại 1)

- **Biển** `new sqfu(ảnh, sqjn, rộng bản đồ)` (jadx): `sqjn.d / 48 < số cột / 2` thì `b(0)`, A = 0 (mép trái, ảnh lật: mũi tên chỉ
  trái), không thì `b(1)`, A = rộng bản đồ − C; `B = (sqjn.g − D)/2 + sqjn.e`. Ảnh `gate.png` 192 × 96 vẽ nửa cỡ 96 × 48. Vẽ
  `sqfu.a_` (0xce4360): ảnh, rồi tên bằng `sqey.p` màu mặc định (trắng, có bóng), căn giữa, ở `A + k + C/2`, `B + sqfu.c(D, …)`.
  [Đo code; `k`, `c()`: Chưa rõ]
- **Ảnh điện thoại 30/11** (`captures/mob1-2026-11-30/m1-signpost-cam0-230.png`, camera dò ra (0, 230)): biển "Cổ Phong" (ô
  (34, 336)) ở A = 0, đỉnh 488 = d(336) − 16 (đúng như `sqjn.e` lệch 16 đo ở NPC), mũi tên chỉ trái; chữ giữa biển, giữa dòng ở đỉnh + 14.
  Mock `npc-phone` khớp. [Đo ảnh]
- **Vòng xoáy** `sqii(sqij, sqjn)`: `A = (jn.f − W)/2 + jn.d`, `B = (jn.g − H)/2 + jn.e`; tên vàng cách đỉnh 64 (`sqii.c`); tấm 9206
  (4 bước × 2 nhịp) hay `magic_gate.png`. Dùng cho cổng loại 1 (M15 Luyện Ngục), gói Map của bản Unity chưa gửi. [Đo code; loại: Suy luận]

## Quái (`sqkf`, `sqkg`)

Đối chiếu video điện thoại 30/11 (`captures/mob1-2026-11-30/mob1.mp4`, 10 s, M1 khu 1, camera (0, 230), không chạm quái): một Gà Điên
đi qua lại giữa cột ~2 và cột 7 của hàng 10, **liền một mạch** (không dừng), quay đầu ở hai đầu, 4,0 đơn vị/tick (213 điểm ảnh/giây
= 99 đơn vị/giây = d(3) ở 25 tick/giây). [Đo video]

**Sinh.** s2c/43 của giao thức 0.0.7 có thêm `u8 e; i32 f; i16 cột; i16 hàng` cho mỗi quái (`mobRecord` trong `src/protocol/world.ts`):
33 ô của M1 đúng là 33 ô 2 của lớp 3 (Gà Điên (5, 10), (15, 20), (19, 20)…). `sqir.a(byte[], byte)` (0xef66c4) gọi
`sqir.a(cột·48, hàng·48, sqkh, Texture)` (`mul` với `sqjp.b()` ở 0xefe224). Trong `sqir.a(x, y, sqkh, Texture, bool)` (0xf0fbf4):

- tấm: `sqdw.a(kh.i + 8)` (0xf10ea4; `kh.i` = 100000 + 10·f [Suy luận từ f = 0, 1, 2, 3 = Gà Điên, Heo Mọi, Kẻ Gây Rối, Sơn Tặc]),
  không có thì quả cầu `sqdw.a(9000 + kh.c >> 1)` (0xf10cec; 9000 lửa, 9001 sét, 9002 băng, như game 1.0.3 trên ảnh g1/c2), cuối cùng
  ảnh `monster`/`zap`/`ice` của `com.tlgdx.twelvelord.sqy`. Chỉ Huy Sơn Tặc có f = 86, không có tấm 100868 → quả cầu sét. [Đo code]
- hitbox `kf.b(A, B, C − d(12), d(18))` (0xf12ddc); `kf.i = d(sqtf.a(2, 4))` (0xf13228); hộp `kf.a_(x + 48 − C, y + 48 − D)`
  (0xf13574…0xf139b8); `kf.c(0, sqtf.a(2, 3))` (0xf13cb4): trạng thái 0, hướng ngẫu nhiên; nhãn `g(d(2))`, `f(d(2))` → K = 3,
  J = K − (3 + O/2). [Đo code]
- Video: hộp vẽ ở 466…537, nhãn đáy 464,7, trong khi công thức cho B + D = 528 (hàng 10): đáy hộp thấp hơn 6 đơn vị
  (`MobWalker.SpawnSink`). [Đo video; chỗ lệch trong code: Chưa rõ]

**Đi.** `sqir.e_()` (0xf19ea8) mỗi tick gọi vật lý nhân vật `sqcf.a` và, cho mọi quái trừ con đang đánh (`sqir.S`), `sqkg.a(kf,
sqir.M, sqir.H)` (0xf24110). `sqir.M` = lớp 3 chép thành byte[][] (`sqir.a(byte[], int, int)` 0xf161e8 từ `sqlf.k.j`). `sqkg.a`
(0x1065edc): `kf.a_()` (hoạt ảnh); nếu `kf.b()` (= `sqkf.m`, trạng thái) khác 0 thì chỉ kẹp bản đồ; không thì
`kf.d(a[h]·i, b[h]·i)` (A += …, `sqkf.a` = {0, 0, −1, 1}, `sqkf.b` = {−1, 1, 0, 0}), hàng `(B + D − d(5))/48`, cột
`(A + (h == 3 ? hitbox.c : 0))/48`, ô khác 0 thì `kf.c(0, h')`; rồi `sqt.a(kf)` (0x7384b0) kẹp trong bản đồ, bị kẹp cũng quay đầu.
Trạng thái khác 0 chỉ khi đang đánh (`kf.b(1)` ở 0xf24870). Không có hẹn giờ nghỉ nào. [Đo code] Ô 2: video cho thấy Gà Điên đi qua
ô 2 (cột 5), nên Unity coi ô 2 là đường. [Đo video]

**Vẽ** `sqkf.a_(g, x, y)` (0x104e4a0): `kf.b(g, x, y)` (0x1053374) vẽ hình ở `(A + x, B + e() + y)`, `e()` (0x1052ca8) = K = 3 khi có
tấm; rồi nhãn: hộp NinePatch `com.d.sqk.az` (dựng ở `com.d.sqk.b` 0x241991c, lề 4; tên ảnh là chuỗi đã mã hoá, chưa giải) ở
`(A + C/2 − (N + ô)/2, B + J − O/2)`, cao `O = sqey.o.b() + 2`; ô hệ `sqds.b(g, trái, đỉnh + (O − 15)/2, f())` với
`f()` (0x105fd6c) = `kh.c ≤ 5 ? kh.c >> 1 : −1`, rộng `sqds.f + 2` = 17; tên `sqey.o.a(g, tên, trái + 17, đỉnh, 8)` màu `sqkf.L`,
rồi `setColor(WHITE)`; con đang chọn (`sqlp.I`) có thêm `iconfocus` (`sqh.q`) trên nhãn. [Đo code]
Video: hộp nhãn cao 35 điểm ảnh (16 đơn vị), nền dưới nhân 0,70 (đen, độ đục 0,30), ô giọt nước + "Gà Điên" trắng; hình quay phải khi
đi sang phải (tấm vẽ quay trái). [Đo video]

**Màu tên** (init 0x10480a0, cố định cho cả đời quái): `kh.g` = 2 → `Color.RED` (1, 0, 0, 1); = 1 → `Color.GOLD` (1; 0,8431; 0; 1);
không thì `kh.d − sqcc.M` ≥ 5 → `Color.CYAN` (0, 1, 1, 1), còn lại (cả ≤ −10 lẫn −9…4) `Color.WHITE`. Phông `sqey.o` = chelthmsd12,
bóng `sqb.v` (0, 0, 0, 0,75). [Đo code]

Unity: `MobWalker` (sinh, bước, quay đầu), `MobLabel` (nhãn, ô hệ, tấm quả cầu) trong `Core/World/MapEntities.cs`; `MobView` trong
`Runtime/UI/Screens/World/MapEntities.cs`. Bản đồ có ô của server trong `MapEntities.json` (M1, M4, M7, M11, M12, M18–M21) dùng đúng
ô đó; bản đồ khác xáo các ô 2.

## Hộp thoại NPC

Lời và dòng của từng NPC: [14-npc](events/14-npc.md#danh-sách-npc). Đo trên `g1/c2.png` (Hương Lão: 2 dòng, 4 nút) và `ct1/d3.png`
(Ngọc Nga: 1 dòng, 3 nút), 2400 × 1080, bỏ 93 điểm ảnh tai thỏ, 2,16 điểm ảnh/đơn vị: [Đo ảnh]

| Phần | Số đo (đơn vị stage) |
|---|---|
| Hộp | trắng, viền đen ~2; rộng 640 (213…853), giữa ngang; đáy 384; cao 62 + 20 × số dòng (82, 102) |
| Tên NPC | chữ đen thường ~20, mép trái hộp + 19, giữa dòng ở đỉnh hộp + 30 |
| Lời | căn giữa hộp, giữa dòng đầu ở đỉnh + 52, mỗi dòng 16,7, cỡ ~17 |
| Chân dung | tấm `q` nửa cỡ, mép trái hộp + 8, đáy ở đỉnh hộp + 6 (khuất sau hộp) |
| Nút | 113 × 107, cách 7, đỉnh 387, cả hàng lệch trái giữa màn 3 (c2: giữa 530,8; d3: 530,6); viền (26, 72, 107), viền sáng (88, 151, 215), nền (62, 138, 212) → (61, 128, 203); chữ trắng đậm ~18, xuống dòng như nhãn ("Bán\nvật phẩm") |

Phông chữ hộp thoại có lẽ là "regular" (`sqey.y/I/J`), không có trong GameAssets; Unity dùng phông mặc định. [Suy luận]

## Unity

| File | Việc |
|---|---|
| `games/Assets/Games/Core/Art/FxSheet.cs` | Đọc `.fx`, bước theo nhịp, gốc theo cờ neo |
| `games/Assets/Games/Core/World/MapEntities.cs` | `NpcPlacement`, `PortalPlacement`, `MobLanes`, `MobWalker`, `MobNameColor` |
| `games/Assets/Games/Runtime/UI/Screens/World/MapEntities.cs` | `MapEntityLayer`: vẽ NPC/cổng/quái trong `MapView`, chạm NPC |
| `games/Assets/Games/Runtime/UI/Screens/World/FxView.cs` | Vẽ một bước `.fx` bằng RawImage |
| `games/Assets/Games/Runtime/UI/Screens/World/NpcDialog.cs` | Hộp thoại (offline: chọn dòng chỉ đóng hộp) |
| `games/Assets/Games/Runtime/UI/Screens/World/MapEntityArt.cs` | ScriptableObject `Resources/MapEntityArt.asset` |
| `src/cli/export-map-entities.ts` | `npm run export:entities`: sinh `MapEntities.json` (NPC id → p, q, lời s2c/57; quái, boss) và `MapEntityArt.asset` |
| `games/Assets/Games/Tests/EditMode/MapEntityTests.cs` | Test `.fx`, chỗ NPC/cổng, lớp 3 M1, quái đi lại |

Gói Map của server Unity không có `p`, `q` của NPC, nên client tra theo id NPC trong `MapEntities.json`. Kịch bản mock: `npc-m1`,
`npc-mobs`, `npc-talk:102`, `npc-talk:104` (UiMock, khối `// NPC`).

## Chưa rõ

- Bộ đọc s2c/11 → `sqjn` (chỗ `e` lệch 16) và lúc C, D của NPC đổi giữa cỡ điểm ảnh và nửa cỡ.
- Đáy hộp quái thấp hơn công thức sinh 6 đơn vị (video): chỗ cộng trong code chưa thấy.
- Ảnh của NinePatch nhãn quái (`com.d.sqk.az`): tên là chuỗi mã hoá; Unity dùng hộp tối độ đục 0,30 đo trên video.
- Vì sao quái đi qua ô 2 trong khi `sqkg.a` quay đầu ở ô khác 0; quái sinh lại sau trận ở đâu.
- `sqfu.k` và `sqfu.c()` (chỗ chữ trên biển); ảnh chụp vòng xoáy 9206 (cổng loại 1).
- M24 Hang Bạch Hổ: tảng đá mắt đỏ, tượng sư tử vàng và lò lửa hiện trong mock `world:M24` từ lớp ô của bản đồ (không phải quái); boss Bạch Hổ Thống Lĩnh có ô (−1, −1) trong s2c/43, vẽ theo s2c/1275 chưa làm.
