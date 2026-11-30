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
| Tên NPC? | Phông `sqey.p` = chelthmsd14, màu `Color.GOLD`, căn giữa hộp, đỉnh dòng cao hơn đỉnh hộp 20. [Đo code + ảnh] |
| Dấu trên đầu? | Dấu hỏi `quest` (25 × 25) khi `sqkv.e()` (NPC là đích bước nhiệm vụ), ảnh `i-npc-action-normal` (36 × 36) trên NPC đang chọn (`sqlp.H`). [Đo code] |
| Cổng? | `new sqii(new sqij(), sqjn)`: vòng xoáy tấm **9206** (4 bước × 2 nhịp, xanh/cam âm dương), thiếu tấm thì `magic_gate.png` 4 khung; tên vàng cách đỉnh hộp 64. Nút "Bản đồ" (id 0…) là biển `sqfu`, đặt sát mép trái/phải bản đồ. [Đo code; chưa có ảnh chụp cổng] |
| Quái đặt ở đâu, đi thế nào? | Client tự sinh trên **lớp 3** của lưới s2c/11 (1 đóng, 0 đường, 2 chỗ sinh: M1 có đúng 33 ô 2 = 33 quái/khu) và cho đi ngang: mỗi tick `A += {0,0,−1,1}[h] · i`, tốc độ `i = d(2…4)` = 3, 4, 6, hướng đầu ngẫu nhiên trái/phải, gặp ô chặn trước mặt thì quay đầu. [Đo code; nghĩa lớp 3: Đo đếm + Suy luận] |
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

## Cổng (`sqii` + `sqij`) và biển "Bản đồ"

- `sqii(sqij, sqjn)` (jadx): `A = (jn.f − W)/2 + jn.d`, `B = (jn.g − H)/2 + jn.e` (W, H = cỡ hình cổng), `a_(20)`, tên, cỡ = `jn.f × jn.g`.
- `sqii.a_` (0xe7a9e8): vẽ `sqfa`/ảnh/cổng ở `(A + x, B + y)`, rồi tên vàng `sqey.p.a(g, tên, A + f.m()/2 + x, B − c + y, 1)` với `c` = 64.
- Tấm 9206 (`vfx/battle/9206.png` 256 × 150 + `9206.fx`): 1 động tác hộp 82 × 82, 4 bước mỗi bước 2 nhịp (vòng 0,32 s). [Đo file]
- Unity (`PortalPlacement`) dùng W là rộng hộp theo điểm ảnh, H nửa cao, `jn.e = d(y) − 16` như NPC đo được. Chưa có ảnh chụp cổng
  nào để so (các ảnh M1 có camera ở dưới cổng); khi có: đứng ở mép trái M1, hàng 336. [Suy luận]
- Gói Map của bản Unity bỏ nút "Bản đồ" (id 0 …) và cổng loại 1 (Luyện Ngục), nên chưa vẽ biển `sqfu`. Biển là `sqp` cắt 2 khung
  (`sqii(sqp, 1)`), chọn khung 0/1 theo mép. [Đo code; Unity: chưa làm]

## Quái (`sqkf`, `sqkg`)

**Sinh** `sqir.a(x, y, sqkh, Texture, bool)` (0xf0fbf4):

- Tấm: `sqdw.a(kh.i + …)` và `+ 8`: mỗi loại có hai `.fx` (`100008` 2 động tác 24 bước, `100009` 5 động tác); trên bản đồ là `+ 9`.
  [Đo code; khi nào dùng `+ 8`: Chưa rõ]
- `kf.i = sqjp.a(sqtf.a(2, 4))` (0xf13228): **tốc độ 3, 4 hay 6** đơn vị mỗi tick. `kf.c(…, sqtf.a(2, 3))`: **hướng đầu trái hoặc phải**.
  `sqtf.a(a, b)` (0x1966364) = `a + Random.nextInt(b − a + 1)`. [Đo code]
- Danh sách quái `sqir.a(byte[], byte)` (0xef66c4) duyệt `sqir.M` (byte[][]), gom các ô bằng 0 vào `sqmh(cột, hàng)`, bốc ngẫu nhiên
  (`sqtf.a(n)`), tránh hitbox nhân vật (`sqno.a(sqno)`). [Đo code; M có phải lớp 3 không: Chưa rõ]

**Đi** `sqkg.a(sqkf, byte[][], sqt)` (0x1065edc) mỗi tick: `kf.a_()` (hoạt ảnh); nếu `sqt.a(kf)` (chạm mép bản đồ) thì
`c(…, h == 2 ? 3 : 2)`; không thì `kf.d(a[h]·i, b[h]·i)` với `sqkf.a` = {0, 0, −1, 1}, `sqkf.b` = {−1, 1, 0, 0} (clinit 0x1063e80), rồi
lấy ô trước mặt (hằng 5, `sqjp.b()` = 48) trong mảng ô: **khác 0 thì quay đầu** `c(0, h')`. `kf.d(dx, dy)` (0x105c880) là cộng vào
A, B; `kf.c(s, h)` = `e(h)` (gán hướng, lật hình) + `b(s)` (chọn bảng bước `sqkf.n`/`o`). [Đo code]

**Lớp 3 của lưới** (`MapLayout.extra`, trước ghi "chưa rõ"): giá trị 1 (3391 ô ở M1), 0 (164), 2 (33). Các ô 0/2 nằm thành đoạn
ngay trên mặt đất; 33 ô 2 = 33 quái mỗi khu của M1; 33 quái trong ảnh bộ nhớ khu 20 ([06-map-mobs](events/06-map-mobs.md#ảnh-chụp-vị-trí-khu-20))
đều nằm trên các hàng có 0/2 (ví dụ Gà Điên `mob1166` hitbox (599, 652) server → ô (20, 18)). Vậy lớp 3 là chỗ của quái.
[Đo đếm và vị trí; nghĩa: Suy luận]

**Tên quái** (init 0x10480a0): phông `sqey.o` = chelthmsd12; màu `kh.g` = 2 (boss) đỏ, = 1 vàng, không thì cấp quái − cấp nhân vật
(`sqcc.M`) ≥ 5 → CYAN, còn lại trắng (cả nhánh ≤ −10 cũng WHITE). Ảnh g1/c2: Heo Mọi (cấp 7, nhân vật 32) trắng, Thủ Lĩnh Sơn Tặc đỏ. [Đo code + ảnh]

**Hình trên bản đồ là tấm đi bộ `kh.i + 8`** (`sqir` sinh quái gọi `sqdw.a(kh.i + 8)`): `100008.png` + `100008.fx` (Gà Điên 24 khung
140 × 142, neo 0, 2 động tác giống nhau, bảng 50 nhịp ~2 nhịp mỗi khung, có bóng dưới chân); cả 86 loại đều có. Tấm `+ 9`
(hộp 234 × 142, neo 36, 5 động tác thở/đánh/chết) là tấm trận. Game 1.0.3 (ảnh g1/c2, 01/11) còn vẽ quái bằng quả cầu theo hệ:
ba ảnh `monster` (lửa, 6 khung 41 × 55), `zap`, `ice` nạp ở `com.tlgdx.twelvelord.sqy` (jadx), dùng với constructor
`sqkf(Texture, hàng, cột, sqkh, sqcc, Texture)`; bản 1.1.2 khi nào còn dùng quả cầu thì chưa đọc (nhánh `kh.c >> 1` ở 0xf0ffec).
Hàm vẽ `sqkf.a_` (0x104e4a0) và chỗ đặt hộp so với hitbox chưa đọc. [Đo code + file; chỗ vẽ: Chưa rõ]

Unity (`MobWalker`, `MobLanes`): sinh mỗi quái trên một ô 2 (xáo theo mã bản đồ), chân ở đỉnh ô đứng được bên dưới; đi theo luật trên
với hitbox rộng 25; ô 2 cũng tính là đường (không thì quái sinh trên ô 2 bị kẹt) [Suy luận]. Vẽ tấm đi bộ, hộp giữa ngang ở giữa
hitbox, đáy ở chân, quay phải thì lật (tấm vẽ quay trái); tên căn giữa, đáy dòng cách đỉnh hộp 2 [Suy luận]. Boss của atlas đứng ở ô ghi trong
`data/maps.json`.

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
- Hàm vẽ quái `sqkf.a_` (0x104e4a0): chỗ hộp so với hitbox, tên, dấu hỏi trên quái (ảnh g1/c2 có "?" trên một quái).
- `sqir.M` có phải lớp 3 đã xoá dấu 2; quái sinh lại sau trận ở đâu.
- Ảnh chụp cổng (vòng xoáy 9206) và biển "Bản đồ" để so chỗ đặt.
- M24 Hang Bạch Hổ: tảng đá là boss (`mob800` trong s2c/43), lò lửa có lẽ là hình trang trí của map; chưa vẽ.
