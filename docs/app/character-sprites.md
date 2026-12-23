# Ghép hình nhân vật: tấm ảnh, toạ độ, thứ tự lớp

Nhân vật không phải một ảnh liền. Game ghép nhiều lớp (thân, quần áo, mặt, tóc, mũ, vũ khí) chồng lên nhau. Mỗi tấm ảnh đi kèm một file `.meta` cho biết **khung nào của tấm vẽ ở toạ độ nào**, cho từng động tác. Mọi lớp dùng chung một khung 168 × 162, nên chỉ cần vẽ mỗi lớp đúng toạ độ ghi trong `.meta` của nó là các lớp tự khớp.

Nguồn: gói asset `base-137` đã giải ở `captures/game-assets-137/` (gitignore, xem [Artifact](artifact.md)). Kiểm chứng bằng cách ghép thử bằng ImageMagick theo đúng toạ độ trong `.meta`. Hình ghép ra liền mạch ở cả động tác đứng lẫn chạy, với nhiều bộ tóc, mặt, áo, mũ, vũ khí khác nhau. [Đo 29/11]

## Các tấm ảnh

Tên tấm là một số. Tấm `N.png` đi với file `(N + 99).meta`, ví dụ `60300.png` đi với `60399.meta`; `mN.png` là mặt nạ đổi màu của tấm đó ([Đổi màu](#đổi-màu)).

| Số | Lớp | Số tấm | Ghi chú |
|---|---|---:|---|
| `99000` | Thân trần, màu da | 1 | Mọi nhân vật dùng chung |
| `60000`…`60900` | Mặt: mắt, mày, mũi, miệng | 10 | Hàng "Khuôn Mặt" |
| `50000`…`50500` | Tóc | 6 | Hàng "Kiểu Tóc"; tóc vẽ màu xanh xám, đổi màu bằng shader |
| `70100`…`79900` | Quần áo, gồm cả bàn tay, chân, giày | 32 | |
| `90200`…`98300` | Mũ, nón, mão | 30 | Nhiều tấm có vẽ sẵn tóc lộ ra dưới vành |
| `80000`…`89900`, `400000`…`401100` | Vũ khí (đao, liềm, quạt, rìu…) | 23 + 12 | |
| `72500`, `75100`, `77500`, `91300`, `92500`, `95200`, `97500`, `99900` | Đồ sự kiện vẽ kiểu pixel: bộ đồ Noel, mũ đầu lâu, đầu bí ngô… | 8 | Định dạng `.meta` khác, xem [Phiên bản 1](#meta-phiên-bản-1-đồ-sự-kiện-vẽ-pixel) |

Đếm từ 126 file `.meta` của `base-137`. Có 114 tấm dùng phiên bản 3. Có 11 tấm dùng phiên bản 1: 8 tấm đồ sự kiện ở trên và 3 tấm hiệu ứng `1003000`, `2005000`, `4004000`, chưa ghép thử. Còn `901.meta` thuộc dạng khác, không phải nhân vật. [Đo]

## Khung chung và toạ độ

- Mọi động tác của mọi lớp đặt trên một khung **168 × 162** (rộng × cao). [Đo: 1.140/1.140 động tác của 114 tấm]
- Toạ độ `(dx, dy)` là vị trí **góc trên-trái** của khung hình, tính từ góc trên-trái của khung chung, `y` tăng **xuống dưới** như toạ độ ảnh. [Đo bằng ghép thử]
- `dx`, `dy` có thể âm hoặc vượt khung: tóc, mũ nhô lên trên (`dy` < 0), vũ khí vung ra ngoài. Vậy khi vẽ phải chừa lề quanh khung 168 × 162; ghép thử dùng lề 60 px mỗi phía là đủ. [Đo]
- Hình nhân vật trong ảnh gốc quay mặt sang **trái**. Muốn quay sang phải thì lật ngang cả khung chung. [Đo trên ảnh; game lật thế nào thì Chưa rõ]

## `.meta` phiên bản 3

Big-endian, đọc hết tới byte cuối ở cả 114 tấm. [Đo]

| Trường | Kiểu | Ví dụ `60399.meta` (mặt `60300`) |
|---|---|---|
| Phiên bản | `u8` | `3` |
| Mã tấm | `u32` | `60300` (luôn bằng tên file − 99) |
| Rộng, cao của tấm | `u16`, `u16` | `64`, `286` |
| Loại | `u8` | `1`. Đếm trên 114 tấm: 0 ở 32 tấm quần áo, 35 vũ khí và 5 mũ (91200, 94300, 96200, 96300, 98300); 1 ở thân và 10 mặt; 2 ở 6 tóc và 25 mũ [Đo]. Còn mở: game dùng nó vào việc gì; kênh tô màu đi theo ô, không theo trường này ([Mặc đồ](#mặc-đồ)) |
| Số khung `n` | `u16` | `8` |
| `n` khung | `u16 x, y, rộng, cao` | khung 0: `0, 150, 64, 42` (chữ nhật cắt trên tấm). Khung `0, 0, 0, 0` là khung rỗng |
| Số động tác | `u8` | `10` (luôn 10) |
| Mỗi động tác | `u8 thứTự; u16 168; u16 162; u8 k; k × {u16 khung; i16 dx; i16 dy}` | động tác 0: `(khung 0, 60, 44)`, `(khung 0, 60, 40)` |

Một động tác là chuỗi `k` bước; mỗi bước nói vẽ khung nào ở `(dx, dy)`. Cùng một khung có thể dùng lại ở nhiều bước với toạ độ khác (ví dụ thở: khung 0 nhích lên 4 px).

### Mười động tác

Mọi lớp có đúng 10 động tác, và **động tác cùng thứ tự ở các lớp có cùng số bước**. Nhờ vậy bước `i` của động tác `a` ở mọi lớp ghép thành một hình. [Đo: 122 tấm nhân vật (114 phiên bản 3 và 8 đồ sự kiện) có số bước `2, 6, 4, 2, 3, 4, 3, 1, 1, 1` như thân `99000`; chỉ 3 tấm hiệu ứng `1003000`, `2005000`, `4004000` khác]

| Thứ tự | Số bước | Là gì |
|---:|---:|---|
| 0 | 2 | Đứng thở: bước 1 nhích mọi lớp lên 4 px, thân và áo đổi sang khung 1 [Đo: đọc sqbn của 5 lớp trên màn tạo nhân vật] |
| 1 | 6 | Chạy [Đo, xem bằng mắt] |
| 2 | 4 | Chém (nút tấn công trên bản đồ, trạng thái 4): giơ kiếm, vung, theo đà, thu kiếm [Đo: Frida + video 30/11, xem [Chém](#chém)] |
| 3 | 2 | Chưa đặt tên |
| 4 | 3 | Chưa đặt tên |
| 5 | 4 | Chưa đặt tên |
| 6 | 3 | Chưa đặt tên |
| 7, 8, 9 | 1 | Chưa đặt tên |

<a id="nhịp-động-tác"></a>

### Nhịp động tác

Đọc trong game 1.1.2 bằng Frida, chỉ đọc trường, không chặn hàm (29/11, nhân vật trên màn tạo nhân vật, `captures/co1-2026-11-29/anim.js`, `anim.out`). [Đo]

- Nhân vật ghép là lớp `com.mh.sqci` (cha `sqfa`). `sqfa.o` là **bộ đếm tick**: đọc 15 lần cách 60 ms ra 15, 16, 0, 2, 2, 5, 6, 7, 9, 10, 12, 13, 15, 17, 0, tức chạy 0 → 17 rồi quay lại, **mỗi tick ~40 ms**.
- `sqfa.m` là **bảng tra tick → bước** của động tác đang chạy. Lúc đứng, nó chính là bảng tĩnh `sqci.a[0]` = mười số 0 rồi tám số 1: **bước 0 giữ 10 tick (0,40 s), bước 1 giữ 8 tick (0,32 s)**, cả vòng 0,72 s. Quay video màn hình 5 s cho cùng nhịp: 0,40 s và 0,32 s xen kẽ, 13 lần đổi.
- Các bảng tĩnh khác của `sqci`: `c[0]` = 6 bước × 3 tick (khớp số bước động tác 1, chạy), `b[0]` = 4 bước 2-2-2-3 tick (động tác 2 hoặc 5), `d[0]` 9 số 0, `e[0]` 1 số 0, `f[0]` 5 số 0. Hàng thứ hai của mỗi bảng (`a[1]` = `[1]`, `b[1]` = `b[0]`…) là bảng của **động tác 1** của chính hình đó: `sqfa.a_` (0xc31af4) tra `m[l]` với `l` = động tác đang chạy (`sqfa.b_(m)` 0xc307d0 đặt `l`); giả lập 03/12 với `m = {{0,0,0},{5,6}}`, `l = 1`: hàm đọc `m[1]`, bước theo `{5, 6}`. Hình nào dùng bảng nào: dòng "Bảng `b` là của chém" bên dưới (Frida 30/11). [Đo code]
- Unity: [CharacterMotion.cs](../../games/Assets/Games/Core/Map/CharacterMotion.cs) giữ các bảng và tick 40 ms. Màn tạo nhân vật chạy động tác đứng theo bảng `a`.
- **Trên bản đồ bước hình đi theo tick của thế giới** (checklist 01 #19): `sqfa.a_` (0xc31af4) tăng `o` trong vòng tick `sqir.e_` (gọi ở 0xf2676c), tối đa 2 tick mỗi khung. Unity: `CharacterRig.TickSource` (nhân vật mình = `PlatformBody.Steps`, người khác = bộ đếm tick của `MapPlayerLayer`); không có `TickSource` (trận, màn tạo nhân vật, cửa sổ) thì vẫn theo giờ thực.
- Bảng `b` là của **chém**: hình `sqlp.f` (động tác 2) có `sqfa.m` = `sqci.b` (Frida 30/11 đọc bảng của từng hình trên nhân vật bản đồ: `e` = `a` đứng, `U` = `c` chạy, `f` = `b` chém, `V` = {0,0,0}/{1} nhảy, `h` = {0,0}/{1,1}/{2,2} rơi, `g` = sqcq thang {0,0,0}/{1,2,3,1,2,3}). [Đo]

<a id="chém"></a>

### Chém (động tác 2, trạng thái 4)

Đọc code game 1.1.2 và đo trên điện thoại ngày 30/11 (`captures/atk1-2026-11-30/`: `atk-noMob.mp4`, `sample2.out`, `box-left-after.out`, `compare.png`).

- Nút tấn công gọi `sqla.c(−5)` (phím FIRE). Bộ xử lý phím của nhân vật đặt `sqlp.f(4)`: **trạng thái 4**, hình `sqlp.d = sqlp.f` (động tác 2 của `.meta`, 4 bước). [Đo code: `sqlp.f(int)` case 4 ở 0x124c440; Frida: `j` 0 → 4 → 0, `d == f` suốt lúc `j = 4`]
- **Bảng tick** `sqci.b[0]` = `{0, 0, 1, 1, 2, 2, 3, 3, 3}`: bước 0, 1, 2 giữ 2 tick, bước 3 giữ 3 tick, không lặp. Frida đọc `sqfa.o` 0, 1, … 8 trong ~0,30 s rồi `j` về 0 với hình đứng (`o` bắt đầu lại từ 0): **9 tick ≈ 0,36 s**. [Đo]
- **Hết hoạt ảnh**: `sqlp.a_()` (0x123c048) case 4 (0x123d4d4) gọi `d.c_()` (hết bảng) rồi `sqlp.f(0)`. [Đo code]
- **Khoá di chuyển**: `sqcf.a(sqfk, sqt)` không có nhánh cho trạng thái 4 (bảng nhảy 0x5c7e30, case 4 = default 0x8f6238): không đi, không rơi, không nhảy trong lúc chém. Frida: hitbox `m` không đổi suốt lúc chém, kể cả khi bấm chém lúc đang chạy và vẫn giữ joystick (`sample3.out`: j 1 → 4, m.a giữ 2632). Bấm chém lại trong lúc chém bị bỏ qua (`press1.out`, `press2.out`). [Đo code + Frida]
- **Hộp đánh** `sqlp.n` (39 × 48) đặt lúc chém, ngay trước mặt: quay phải `n.a = m.a + 25`, quay trái `n.a = m.a − 39`, `n.b = m.b`; đi lại không dời nó. [Đo Frida]
- **Hiệu ứng**: không có sprite hiệu ứng riêng. Vệt chém là khung động tác 2 của chính tấm vũ khí: kiếm gỗ 89900 có vệt cam, kiếm của nhân vật thử trên điện thoại có vệt xanh. Cánh của nhân vật thử là động tác 2 của `.fx` cánh ([Cánh](#cánh-sau-lưng)). [Đo: so khung video với ảnh mock; nguồn cánh: Đo code]
- **Hiệu ứng vũ khí** (quầng, vòng hệ của vũ khí +N) khi chém: khung động tác 2 của tấm vũ khí là các mục `subs[i]` có `mode = smear` của `wfx_<meta>.dat` ([Hiệu ứng vũ khí](#hiệu-ứng-vũ-khí)), nên `CharacterRig` (vẽ hiệu ứng theo số khung vũ khí đang vẽ) dùng đúng khung smear mà không cần mã riêng. Trên video, kiếm sét của nhân vật thử có vệt xanh sáng ở bước 1. [Đo dữ liệu wfx. Còn mở: so điểm ảnh vệt sáng với Unity, vì nhân vật mock không có vũ khí +N]
- **Video** (13 khung/s, `atk-noMob.mp4`): khung 19 đứng, 20 giơ kiếm ra sau (bước 0), 21 vung kiếm với vệt lớn (bước 1), 22 theo đà (bước 2), 23 về tư thế như đứng (bước 3 trông gần giống đứng). [Đo]
- Unity: `MoveState.Attack = 4`, [PlatformBody.Attack.cs](../../games/Assets/Games/Core/Map/PlatformBody.Attack.cs) (đếm 9 tick rồi về đứng), [MapAttack.cs](../../games/Assets/Games/Core/Map/MapAttack.cs) (bảng, hộp đánh), `MapView` vẽ `CharacterRig.Play(2, Single(bước))` theo tick của thân. Mock: `mock.sh OUT attack:0,attack:2,attack:4,attack:6,attack:8` (bước 0, 1, 2, 3, 3). So khung: bước 0/1/2 của mock khớp khung 20/21/22 của video về dáng người và hướng vệt (`captures/atk1-2026-11-30/compare.png`).

### Ví dụ: động tác 0, bước 0

| Lớp | Tấm | Khung (x, y, rộng, cao trên tấm) | Vẽ ở (dx, dy) |
|---|---|---|---|
| Thân | `99000` | khung 0 | (60, 6) |
| Áo | `71300` | khung 0 | (66, 84) |
| Mặt | `60300` | khung 0 = (0, 150, 64, 42) | (60, 44) |
| Tóc | `50100` | khung 0 | (42, −8) |
| Mũ | `91100` | khung 0 | (52, −16) |
| Vũ khí | `400300` | khung 0 | (32, 112) |

<a id="công-thức-dựng-khung"></a>

## Công thức dựng khung (sqci)

Game dựng nhân vật bằng `com.mh.sqci(sqbm[] lớp, sqp[] ảnh, G, rộng 168, cao 162, chia H)`. Trên màn tạo nhân vật (đọc bằng Frida, 29/11): [Đo]

| Trường | Giá trị | Nghĩa |
|---|---|---|
| `x` (`sqbm[]`) | thân `99000`, mặt `60300`, tóc `50100`, áo `79800`, kiếm `89900` | mảng lớp: mỗi `sqbm` là một `.meta` đã đọc (`c` số tấm, `g/h/i/j` x/y/rộng/cao của từng khung trên tấm, `k` 10 động tác `sqbn` với `c` khung, `d` dx, `e` dy của từng bước) |
| `sqbm.f` | thân 1, mặt 1, tóc 2, áo 0, kiếm 0 | `kind` của `.meta`. Còn mở: game dùng nó vào việc gì. Lệnh vẽ lớp (0x95b030) không đọc nó; kênh tô màu theo ô (`ac.sqa.a`, [Mặc đồ](#mặc-đồ)) |
| `M` (`ac.sqd[5]`) | 3 ô có ảnh, 2 ô trống | ảnh đã tô màu (lớp `ac.sqd` có chuỗi "Recolor") của 3 lớp có tô: thân, mặt, tóc |
| `O` | 89999 | mã `.meta` của kiếm gỗ mặc định (`sqbr` cũng giữ hằng 89999) |
| `I, J` / `H` / `K, L` | 168, 162 / 2 / 84, 81 | khung chung, số chia, khung sau khi chia |
| `sqfk.A, B` | 414, 234 | góc trên-trái nơi vẽ (đơn vị stage) |

Với mỗi lớp `i` theo **thứ tự trong mảng `x`**: bước `s = sqfa.m[0][tick]`; `khung = sqbn.c[s]`, `dx = sqbn.d[s]`, `dy = sqbn.e[s]`; cắt ô `(g, h, i, j)[khung]` trên tấm và vẽ cỡ `w/H × h/H` ở

```text
lật ngang (màn tạo nhân vật):  x = A + K − (dx + w) / H,   y = B + dy / H
```

Ba lệnh vẽ ghi được trước đây (bản đo `cc-place6.out`, tick 0) khớp đúng công thức: thân khung 0 (216, 164, 82 × 158) vẽ ở (427, 237), áo (433, 278), kiếm (422, 291), cờ lật `2`. Không lật: `x = A + dx / H`, `y = B + dy / H` (hàm vẽ lớp `sqci.a(sql, float, float, int, bool, int)` ở 0x95b030: `s13 = 1/H`, `x + s13·dx`, `y + s13·dy`). [Đo]

<a id="mặc-đồ"></a>

### Mặc đồ: năm lớp của mọi nhân vật

Đọc ngày 29/11 bằng code (`com.mh.sqbr`) và Frida chỉ đọc trường trên bản đồ (một nhân vật thử ở Hang Bạch Hổ, `captures/ui1-2026-11-29/layers.out`). [Đo]

- Mọi nhân vật trên bản đồ có đúng 5 lớp, theo thứ tự vẽ: **thân 99000 → mặt → mũ hoặc tóc → áo → vũ khí**. Bộ dựng là `sqbr.a(sqcc, int, sqbr×4)` (0x838ac0): ô 0 thân, ô 1 mặt, ô 2 `r[0]`, ô 3 áo (`79899 | 100·giới` khi trống), ô 4 vũ khí (89999 khi trống).
- **Mũ thay hẳn lớp tóc**: `r[0] = (mũ ≥ 1 && !Ẩn Nón) ? mũ : tóc` (0x876ebc). Tóc không vẽ bên dưới mũ. Nhân vật thử: 99000, 60100, **97400** (mũ), 77400, 83100.
- **Ẩn Nón** (ô đánh dấu trong cửa sổ Bản thân, `sqcc.ae`, byte 53 của `s2c/1167`) vẽ lại tóc dù đang đội mũ. Bấm ô gửi `c2s/7 u8 0; u8 ẩn` (`sqnh.b(Z)` 0x16460a4); `ae` của mình cũng đến từ gói (`sqpv.a12` 0x187a0f8), nên server lưu và báo người khác ([Ẩn Nón](../../game-server/docs/rules/items.md#ẩn-nón)). Remake: `IWorldDataSource.HideHat` → `c2s/25`, CharacterInfo trả `hideHat`.
- Ô trống là số < 1 (0 hay −1): áo mặc định 79800 nam / 79900 nữ, vũ khí kiếm gỗ 89900. Tấm không nạp được thì dùng đồ mặc định của ô đó (`sqbr.a(sqbr, int)`, 0x83c0fc).
- Đổi màu theo **ô**, không theo `kind` của tấm: `com.mh.ac.sqa.a(ô)` (0x2179834) trả 1 (da) cho ô 0, 1 (thân, mặt), 2 (tóc) cho ô 2 (tóc hoặc mũ), 0 cho ô 3, 4. Lớp vẽ `sqci.a(…)` (0x95b030) gọi nó theo chỉ số lớp rồi lấy bảng màu bằng `sqci.f(kênh)` (0x96a360): kênh 2 trả `sqcc.Z`, kênh 1 trả `sqcc.ab` (hai lựa chọn `sqeq` có bảng màu của chính nhân vật đó, từ khối ngoại hình). Mũ ở ô 2 nên ăn màu tóc (đuôi tóc của 97400 có màu tóc của nhân vật); `kind` 2 của tấm mũ chỉ trùng với điều đó. Áo, vũ khí không đổi màu. [Đo]
- Byte của `s2c/1167`: byte 32 giới tính, byte 53 Ẩn Nón, `trangBị[0..2]` (byte 63, 67, 71) là tấm mũ, áo, vũ khí. `trangBị[4]` là tấm cánh và `trangBị[5]` là kiểu hào quang; cả hai không thuộc 5 lớp ([Cánh, hào quang và thú cưng](#cánh-sau-lưng)). Hiệu ứng sáng của vũ khí (sét quanh 83100 trên ảnh) cũng không phải lớp: xem [Hiệu ứng vũ khí](#hiệu-ứng-vũ-khí).
- Mỗi nhân vật có **6 đối tượng `sqci`**, mỗi cái một trạng thái `G` = 0…5 với bảng tick riêng: G0 đứng (10 + 8), G1 chạy (6 × 3), G2 4 bước 2-2-2-3 (chém, `sqlp.f`), G3 và G5 3 tick, G4 2 tick. Thứ tự lớp như nhau ở mọi trạng thái (vòng vẽ theo chỉ số mảng). [Đo; G2 là chém: Đo Frida 30/11]
- Unity: `CharacterLook.Layers()` (games/Assets/Games/Core/Art/CharacterLook.cs), `CharacterRig` (Runtime/UI/Common), bảng tấm `Resources/CharacterSheets.asset` sinh bằng `npm run export:characters` (114 tấm `.meta` v3; đã thêm 12 vũ khí 400000–401100 còn thiếu).

<a id="cải-trang"></a>

### Cải trang (1.2.1)

Đọc từ binary 1.2.1, chi tiết ở `captures/apk-1.2.1-vc11/notes/costume-spirit.md` §2 [Đo code]. Bộ ghép lớp `sqbh.a` (0x8a64a4):
khi bản ghi người chơi có `as` ≥ 1 (`sqbh.d` 0x8aa0c4 nạp meta `as + 99`, v3, 27 khung, 10 động tác như tấm áo) thì **không** đặt
ô 0 (thân), ô 1 (mặt), ô 2 (tóc/nón); ô 3 (áo) là tấm cải trang; ô 4 vũ khí vẽ như cũ. Cánh, hào quang, thú vẽ riêng nên không
đổi. Tấm cải trang không có mặt nạ đổi màu (không có `m140700.png`), và ô 3 vốn là kênh 0, nên không áp màu tóc / da.

Remake: server gửi mã tấm trong trường áo của khối đồ người khác (140000–149999 là cải trang, `CostumeSpec.IsSheet`,
[items.md](../../game-server/docs/rules/items.md#cải-trang)); hình của mình lấy từ món loại 6 đang mặc, trừ khi món đã hết hạn
hay đang bật Ẩn Cải Trang (`WornLook.ApplyCostume`).
`CharacterRecord.costume` → `CharacterLook.Costume`; `CharacterLook.Layers()` trả `{0, 0, 0, cải trang, vũ khí}` và
`DefaultFor` của ô 0–2 là 0, nên mọi nơi vẽ qua `CharacterRig` (bản đồ, người khác, trận đấu, hộp VS, Bản thân / Xem thông tin,
chân dung HUD) đều đổi theo. Máy chưa có tấm đó (`CharacterSheets` không tìm thấy) thì vẽ người như không mặc. Tấm 140700,
140800, 140900 nằm cùng chỗ các tấm áo (`GameAssets/characters`, `CharacterSheets.asset`).

<a id="neo-trên-bản-đồ"></a>

### Neo trên bản đồ

Đọc trong code (sqjl.a 0x10054e8 → sqlp.a_ 0x123950c → sqci.a_ → sqci.b 0x957e04 → sqci.a). [Đo]

- Nhân vật trên bản đồ là `com.mh.sqlp` (của mình là `sqlp.G`). Vị trí logic là hitbox `sqlp.m` 25 × 48, góc trên-trái (m.a, m.b); `c2s/1169` gửi m.a, m.b đổi sang đơn vị server (×2/3), nên m.b = mặt đất − 48.
- Góc trên-trái khung chung: `x = m.a − camX + d(−17 + am)`, `y = m.b − camY + 7 + ai`, với `d(n) = floor(3n/2)`, ai = 48 − 81 = −33, am = −4 khi quay trái, +2 khi quay phải (khung lật), −2 ở trạng thái 2, 3, 8 (thang; `sqlp.u()` 0x1249780, giả lập `captures/evidence-fix789b/a5/am.out`). Số cộng thêm do vòng vẽ `sqjl.a(sql,II,sqno)` (0xfffab4) chọn: `sqjp.a(x() == 10 ? 7 : 5)` (so 0x1005df4). Nhân vật dựng bằng `sqlp()` gọi `i(10)` (`sqfk.i` 0xc5f7f8 ghi `z = 10`), `x()` 0xc5f4d0 trả 10, nên số cộng là `sqjp.a(7)` = **+10**. Giả lập lại 02/12 với chính đối tượng nhân vật và `sqfk.i(10)` chạy native: `sqlp.a_(sql, 0, 10)` (`captures/evidence-fix789c/a5/hero_y.out`). Bản sửa vòng 2 ghi +7 (`sqjp.a(5)`) là sai: giả lập khi đó đặt `x()` tay.
- Vậy khung nằm ở **mặt đất − 71** (−48 + 10 − 33; thân, tên và bóng chat cùng y), cách mép trái hitbox −32 (quay trái), −23 (quay phải) hoặc −29 (thang). Đáy khung 84 × 81 nằm dưới mặt đất 10 đơn vị. Tên nhân vật vẽ ở mép trái khung + 42 (0x1293764): dự đoán x 553 / 544, video đo 552 / 543. Chi tiết: [Tên và thẻ](#tên-và-thẻ).
- Lớp `sqea`, `sqeb`, `sqed` (con của `com.mh.sqa`) là nhân vật trong **trận đấu**, không phải trên bản đồ; bóng `sqcg` (ảnh 99099, 26 × 4) là bóng trong trận.
- Unity: `MapViewSpec.Anchor.Left/Right` = điểm ảnh (89, 142) và (97, 142) của khung; ở thang `LadderLeft/LadderRight` = (83, 142) và (85, 142) (`MapView.AnchorRig`, cả nhân vật mình và người khác). Gốc là giữa hitbox ở mặt đất. Tên và bóng chat theo cùng neo (`FrameCenterX`, `FrameTopAbove` = 71). Neo x của bóng chat tính nguyên như game (`m.a + 10` / `m.a + 19` / `m.a + 13`): `ChatBubble.AnchorFromLeft(FrameCenterX)` = mép trái hitbox + 10 / 19 / 13, không dùng `Mathf.Round` (làm tròn kiểu ngân hàng, −2,5 → −2).

<a id="hình-leo-thang-dời-vào-giữa"></a>

### Hình leo thang dời vào giữa thang

Tranh động tác 5 (thân 99000, áo 79800/79900) vẽ lệch khoảng 8 đơn vị so với giữa khung 84. Lớp hình thang `com.mh.sqcq` vì vậy có hàm vẽ riêng
`a_(sql, II)` (0x9a890c), dời x rồi mới gọi `sqci.a_`; y giữ nguyên. [Đo code + giả lập 14/12]

```text
x += (l == 1 ? −sqjp.a(5) : 0) + (h == 2 ? sqjp.a(10) : 0)      sqjp.a(5) = 7, sqjp.a(10) = 15
```

`l` là hàng bảng thang (1 lúc bám 8 và leo 2, 0 lúc rời 3), `h` là cờ lật (`sqlp.g(I)` 0x125b0d0: hướng 8 → 2, hướng 4 → 0; `sqlp.f(I)` chép
cờ từ hình trước sang hình thang). Chạy trọn `f(8)` → `f(2)` → `f(3)` → `f(0)` rồi `sqlp.a_(sql, 0, 10)`:

| Trạng thái | Mép trái khung − m.a, quay trái | quay phải |
|---|---|---|
| Bám (8), leo (2) | −29 − 7 = **−36** | −29 − 7 + 15 = **−21** |
| Rời thang (3) | **−29** | −29 + 15 = **−14** |
| Đứng (0) | −32 | −23 |

Tên, thẻ và bóng chat vẽ ở `sqlp`, không qua hàm này nên không dời. Hào quang vẽ trong `sqci.a_` nên dời theo thân.

Unity: `MapViewSpec.Anchor.ClimbShift*/LeaveShift*` (điểm ảnh của tấm, gấp đôi) → `CharacterRig.SetDrawShift`, đặt ở `MapView.AnchorRig` cho cả
nhân vật mình và người khác. Trước 14/12 thiếu phần dời này nên nhân vật leo lệch khỏi giữa thang 7–8 đơn vị (quay trái lệch sang phải, quay
phải lệch sang trái): các lần giả lập trước dựng hình thang bằng `sqci` thay vì `sqcq` nên không thấy. Test:
`MapViewTests.Climbing_frame_is_drawn_where_the_original_draws_it`.

<a id="nhảy-và-rơi"></a>

### Nhảy và rơi: chân ở đâu

Ngày 30/11 kiểm lại khi mock thấy "mất chân" lúc nhảy, rơi. [Đo]

- **Không có lớp thêm khi ở trên không.** Frida đọc `sqci.x` (`captures/ui1-2026-11-29/layers.out`): cả 6 đối tượng `sqci`, kể cả G3 (động tác 3) và G4 (động tác 4), đều có đúng 5 lớp 99000, mặt, mũ/tóc, áo, vũ khí. Không có lớp giày riêng.
- **Bước = `m[l][o]`.** `sqci.b(sql, x, y)` (0x957e04) đọc `sqfa.m` (`int[][]`), rồi `sqfa.l` (hàng), rồi `sqfa.o` (tick). `sqfa.b_(int)` (0xc307d0) đặt hàng và tick. `sqfa.a_()` (0xc31af4), hàm chạy mỗi tick, đọc `m`, `l`, `b` rồi ghi lại `l`: hết hàng thì sang hàng khác. Bảng tĩnh của `sqci` (clinit 0x96add8) cho từng bộ dựng của `sqbr`: [Đo]

  | Bộ dựng `sqbr` | Bảng | Hàng 0 | Hàng 1 |
  |---|---|---|---|
  | `b19` | `c` (chạy) | 6 bước × 3 tick | [0] |
  | `c20` | `b` | 0,0,1,1,2,2,3,3,3 | như hàng 0 |
  | `d21` | `f` | 5 số 0 | 5 số 0 |
  | `e22` | `d` | 9 số 0 | 9 số 0 |
  | `f23` | `e` | [0] | [0] |
  | (đứng) | `a` | 10 × 0, 8 × 1 | [1] |

  Bảng lúc chạy của G3, G4 không trùng các bảng tĩnh này. **Frida 30/11** (`.claude/skills/mock-ui/scripts/frida/hero.js`, kết quả `captures/frida/hero3.out`, đọc mọi hàng `sqfa.m` của 6 `sqci` rồi theo dõi `sqlp.j`, G, `l`, `o` mỗi 10 ms trong lúc bấm nhảy): [Đo Frida]

  | `sqci` (trường của sqlp) | G | `m` (mọi hàng) |
  |---|---|---|
  | `d`, `e` | 0 (đứng) | {10 × 0, 8 × 1}, {1} |
  | `U` | 1 (chạy) | {6 bước × 3 tick}, {0} |
  | `f` | 2 | {0,0,1,1,2,2,3,3,3} × 2 |
  | `V` | 3 (lên) | **{0, 0, 0}, {1}** |
  | `h` | 4 (rơi) | **{0, 0}, {1, 1}, {2, 2}** |

  - Lúc bấm nhảy: `sqlp.j` 0 → 5, `d` đổi sang G3 với `l` = 0, `o` = 0, 1, 2, rồi `l` = 1, `o` = 0 giữ tới hết lúc lên.
  - Ở đỉnh: `j` = 6, G4 `l` = 0, `o` = 0, 1, rồi hàng 1.
  - Chạm đất là hàng 2 (dump trước đó còn `l` = 2).
  - Mỗi lần vào trạng thái bắt đầu lại từ `l` = 0, `o` = 0.
  - Mọi `sqci` có `A` = `B` = 0, `E` = 0 (neo trên-trái), `K`, `L` = 84, 81. `sqlp`: `ah` = −17, `am` = 2 (quay phải), `ai` = −33, khớp [neo bản đồ](#neo-trên-bản-đồ).
- **Video khớp** `captures/ui1-2026-11-29/mv.mp4`, tách 30 khung/s, hai lần nhảy ở 3,1 s và 4,7 s:
  - Ngay khi rời đất: 3–4 khung **thu chân** (động tác 3 bước 0; tóc đuôi ngựa hất ngang).
  - Suốt lúc lên: **duỗi chân, thấy giày** (động tác 3 bước 1).
  - Ở đỉnh: 2–3 khung động tác 4 bước 0 (kiếm chĩa xuống).
  - Khi rơi: bước 1 (tay dang).
  - Khớp hàng 0 = 3 tick bước 0 rồi hàng 1 giữ bước 1 (lên), hàng 0 = 2 tick bước 0 rồi bước 1 (rơi).
- Unity: `CharacterMotion.JumpUp` = {0, 0, 0, 1}, `FallDown` = {0, 0, 1}, `Landing` = {2}: các hàng Frida đọc được, trải phẳng theo tick. Chạy lại từ đầu mỗi lần vào trạng thái. Bảng cũ {1, 1, 0} lấy từ video bị ngược: nó cho bước duỗi chân lúc bật, rồi thu chân suốt lúc lên, nên mất chân.
- **Chân là lớp thân 99000**, cộng phần chân/giày vẽ sẵn trong tấm áo. Mọi tấm có cùng số bước ở động tác 3 (2 bước) và 4 (3 bước), nên `Mathf.Min(bước, số bước − 1)` của rig không kẹp lớp nào sang bước khác. Đã kiểm 11 tấm hay dùng.
- Đáy khung theo `.meta` (y trên khung chung):

  | Tấm | Lên, bước 0 (thu chân 3 tick) | Rơi, bước 1 (duỗi chân) |
  |---|---|---|
  | Thân 99000 | 24…162 | 0…164 |
  | Áo 79800 (nam mặc định) | 98…154 | 68…146 |
  | Áo 79900 (nữ mặc định) | 100…164 | 78…138 |
  | Áo 77400 (có giày đỏ) | 98…162 | 10…162 |

- Vì vậy:
  - Khi rơi bước 1, chân thò dưới áo mặc định của cả hai giới.
  - Khi lên bước 0 (3 tick thu chân lúc bật) và rơi bước 0 (ở đỉnh), chân thân nằm sau váy 79900 và kiếm gỗ. Ghép thẳng từ `.meta` bằng PIL cũng ra đúng hình đó, nên đây là tấm vẽ.
  - Nhân vật trong video mặc 77400 nên luôn thấy giày đỏ.
- Lỗi "mất chân" của bản Unity là do **chọn sai bước**: bảng cũ giữ bước thu chân suốt lúc lên. So sánh từng khung với video: `captures/hero1-2026-11-30/takeoff.png`.
- Test: `CharacterPoseTests` trong `Tests/EditMode/CharacterFxTests.cs`.

<a id="tên-và-thẻ"></a>

### Tên và thẻ sứ quân trên đầu

Đọc trong code ngày 30/11 (game 1.1.2). Hàm vẽ nhân vật bản đồ là `sqlp.b(sql g, int x, int y)` (0x1292fa4), với x, y là góc trên-trái khung. Nó vẽ nhân vật bằng `sqci.a_` rồi vẽ tên. Thẻ **sứ quân** (cờ + tên sứ quân, ví dụ "Chiến") do `sqlp.c(sql, cx, y)` (0x1296694) vẽ. Các hàm chia chỗ nằm ở `com.mh.ad.sqag` (hằng 20, 4, 0). [Đo]

Trình tự trong `sqlp.b`, đơn vị stage, y hướng xuống:

1. `this.d.a_(g, x, y)`: vẽ năm lớp.
2. `cx = x + sqci.C / 2`, với C = 84 (khung 168 chia 2). Tên căn giữa khung, không căn giữa hitbox.
3. `y2 = y − font.b() − 10`; phông là `sqey.p`.
4. Vẽ tên `sqcc.b`:
   - nếu `sqlp.u` = false: `setColor(Color.CYAN)`, `font.a(g, tên, cx, y2, 1)`, rồi `setColor(Color.WHITE)`;
   - nếu `u` = true: vẽ luôn với màu đang đặt (trắng).
   - Frida 30/11 đọc `u` của mọi `sqlp` trên Làng Thanh Khê: đúng một nhân vật có `u` = false, là nhân vật của mình (tên trùng HUD); mọi người khác `u` = true. Ảnh chụp: tên của mình màu (0, 254, 254). [Đo Frida]
5. `y3 = this.c(g, cx, y2)`: vẽ thẻ sứ quân, trả đỉnh hàng thẻ.
6. `y4 = sqls.a(g, this.x, sqcc.e, cx, y3)`: danh hiệu (`sqls` có chuỗi "PlayerTitle"). Trả `Integer.MIN_VALUE` khi không có danh hiệu. Thân hàm: [Danh hiệu trên đầu](#danh-hiệu-trên-đầu) [Đo code 08/12]
7. Nếu `sqlp.G.equals(this)` (nhân vật của mình): vẽ `sqh.q` = ảnh `iconfocus` (18 × 13) bằng `sqj.b(g, ảnh, cx, y, 0x21)`. Khi `y4` = MIN, y = kết quả của `c()` − 5 + `q.c`; không thì y = `y4`. 19 ảnh chụp của mình đều không thấy ảnh này, nên còn điều kiện khác. [Chưa rõ]

Phông `sqey.p` là "chelthmsd14", dựng trong constructor `sqey` (jadx):

| Thuộc tính | Giá trị | Nguồn |
|---|---|---|
| Phông | `msdf/chelthm.fnt` (chelthm đậm), dựng ở cỡ 48, khoảng cách 8 | jadx `sqey` |
| Cỡ | 14 | jadx `sqey` |
| Màu chữ | trắng | jadx `sqey` |
| Bóng | màu `sqb.v` = Color(0, 0, 0, 0,75) (clinit 0x2545540) | [Đo] |
| Lệch bóng | Vector2(2, 2), mặc định của `com.a.sqc.a(…)` khi mảng lệch là null (0x6c1b34) | [Đo] |
| Bản FreeType dự phòng | `font/chelthm.ttf` cỡ 14, `shadowOffsetX` 2, `shadowOffsetY` 1 | jadx `sqey` |

`font.a(sql, chuỗi, x, y, căn)` dùng cờ căn kiểu libGDX `Align`: 1 là giữa, 8 là trái.

Cao dòng `font.b()`: `com.a.sqd.b()` (0x6c84fc) trả `(int)(getLineHeight() × 1,2)` khi phông là msdf `com.a.sqa` (hằng 1,2 ở 0x6c8e64), không thì `(int)getLineHeight()`. [Đo]

Frida 30/11 đọc `sqey.p`: lớp `com.a.sqa`, `getLineHeight` 14,583, `capHeight` 10,21, `scaleY` 0,2917 = 14/48, `b()` = **17**. Hook native `sqlp.b` (0x1292fa4) và lệnh vẽ chữ `com.a.sqd` (0x6ca8fc) cho cùng nhân vật: y(sqlp.b) = 371, chữ tên vẽ ở y = 344 = 371 − 17 − 10, x = x + 42, căn 1. [Đo Frida]

**Thẻ là sứ quân của nhân vật.** Lớp `com.mh.ad.sqaf` (hằng 1267), giữ ở `sqcc.ag`. [Đo]
- `sqaf.a(sqm)` (0x223a864) đọc `i32 id; string tên; i8 cờ; i8 chức`, rồi `new sqaf(id, tên, cờ, chức)`.
- Có hai nguồn:
  - **cuối bản ghi người chơi**: `sqpv.a12` (0x18816a0) gọi `sqaf.a(m)` khi gói còn byte, rồi ghi `sqcc.ag`. Đây chính là 4 trường cuối `i32; string sứQuân; u8; u8` của `s2c/1167` ([Người chơi](events/09-players-chat.md#player-record)): id 4 là sứ quân "WATER7", hai `u8` là cờ và chức. `sqpv.aa70` (0x18f4dfc) cũng đọc như vậy;
  - **gói riêng `s2c/1267`** (hằng của `sqaf`). Gói gắn vào người chơi qua `sqgb.a(int, sqaf)` → `sqir.a(int, sqaf)`, ghi vào `sqcc.ag`.
- `sqaf.a()` (0x223a4cc) = `id > 0`: có sứ quân mới vẽ.
- Cờ là `sqh.bB[cờ]`. `sqh.bB` = `sqh.a("sq_tag_", 8, 20, 20)`, dựng ở clinit `sqh` 0x1d9893c: 8 ảnh `sq_tag_0..7` 40 × 40 (bản ×2), vẽ 20 × 20. Thứ tự: lông vũ đỏ, sói, hổ, phượng, sóng, rồng, trăng, chim lửa. Pool còn các ảnh khác của sứ quân: `sq_banner_`, `sq_flag_`, `sq_role_`, `sq_icon_*`.
- Chức có tên trong `com.mh.ad.sqy.a(int)`. Mảng `String[5]` dựng ở clinit 0x220d014: 0 "Quân sĩ", 1 "Tinh binh", 2 "Thống lĩnh", 3 "Quân sư", 4 "Chủ soái" (phần tử 4 ghi ở 0x220d3e4, chuỗi pool 0x24e55). [Đo]
- Ô sứ quân trong giao diện `com.g.p.sqcn` (draw 0x3472cbc) vẽ cùng `sqaf`: cờ `sqh.bB[af.e]`, rồi chuỗi "Sứ quân " + `af.d` + " (" + `sqy.a(af.f)` + ")", dài quá thì cắt "...". [Đo]
- Ảnh chụp 30/11 khớp: cửa sổ Sứ quân của cùng nhân vật (`captures/ui2-2026-11-30/p13-suquan.png`, tab Tổng quan) ghi sứ quân "Chiến", cờ lông vũ đỏ, tức `sq_tag_0`. Gói danh sách và chi tiết sứ quân (`c2s/1265` → `s2c/1265`, [Cửa sổ HUD](hud-windows.md)) chưa so trường cờ với `sqaf.e`. [Đo trên ảnh]

`sqlp.c(g, cx, y)`, với y là đỉnh dòng tên. [Đo]

1. Chọn bản ghi: `(!u && sqin.f != null) ? sqin.f : this.p`. Với nhân vật của mình, game dùng bản ghi đầy đủ `sqin.f`.
2. `af = cc.ag`. Nếu chưa vào sứ quân (`!af.a()`), trả y.
3. Tính số đo:
   - `lh = font.b()`, `tw = font.a(af.d)` (rộng chữ);
   - `top = sqag.c(y, lh) = y − max(20, lh)`.
4. Vẽ cờ bằng `sqj.a(g, sqh.a(bB, af.e), x, y, 0)`:
   - x = `sqag.a(cx, tw)` = cx − (tw + 24)/2;
   - y = `sqag.d(top, lh)` = top + (max(20, lh) − 20)/2.
5. Vẽ tên sứ quân: `setColor(sqlp.af)`, rồi `font.a(g, af.d, x, y, 8)`, rồi `setColor(WHITE)`:
   - x = `sqag.b` = mép trái cờ + 24;
   - y = `sqag.e(top, lh)` = top + (max(20, lh) − lh)/2;
   - `sqlp.af` = Color(1, 214/255, 96/255, 1) = `FFD660`, dựng ở clinit sqlp 0x1299d28. Ảnh chụp đo (254, 213, 96).
6. Trả `top`.

Đo lại trên `captures/ui1-2026-11-29/00-map.png` và `captures/ui2-2026-11-30/p21-end.png`, tính từ viên ngọc trên băng đô, ở bước thở 0. Hai ảnh cho cùng số. `p03-menu.png` ở bước thở 1: mọi số nhỏ hơn 4. Bản Unity lệch tối đa 2 điểm ảnh (1 đơn vị). [Đo]

| Phần | Ảnh chụp: trái, phải, trên, dưới (px) | Bản Unity |
|---|---|---|
| Tên (chân chữ, không có nét xuống) | y −78 | y −76 |
| Cờ (phần đỏ) | x −51…−29, y −147…−111 | x −54…−30, y −148…−112 |
| Chữ "Chiến" | x −8…65, y −142…−119 | x −10…62, y −142…−120 |

Unity:
- [CharacterLabelLayout.cs](../../games/Assets/Games/Core/Art/CharacterLabelLayout.cs) giữ số đo và `ClanTag` (id, tên, cờ, chức, tên chức).
- [CharacterLabel.cs](../../games/Assets/Games/Runtime/UI/Common/CharacterLabel.cs) vẽ bằng `chelthm.ttf` cỡ 17 (14 × 1,2), cao dòng 17 (`b()`, Frida). Với cao dòng 17 nhãn khớp ảnh chụp mà không cần hạ thêm: số `LabelDrop` 2,8 đo trước đó chính là 20 − 17 = 3 đơn vị cao dòng sai, đã bỏ. Còn bù `TextRaise` −0,5 đơn vị: đây là chỗ khác nhau giữa phông TTF của Unity và chữ msdf, không phải số của game (Còn mở: chưa đọc `sqg.a` đặt nét chữ theo y thế nào).
- `CharacterRig.ShowLabel(tên, củaMình, sứQuân)` đặt nhãn theo giữa khung và hướng quay. `MapView.ShowHero` gọi nó cho nhân vật của mình.
- Bản ghi: `CharacterRecord.clan` (`ClanTag`). Ảnh và phông: `Resources/CharacterFxArt.asset`.

<a id="uy-danh-trên-thẻ-remake"></a>

#### Uy danh trên thẻ (remake) [project đặt]

Game gốc chỉ ghi ở Binh pháp Uy danh "Chưa có tác dụng, phần hình sắp có"; mô tả của gốc là "cờ hiệu viền vàng, danh hiệu Danh tướng cho
Chủ soái". Game gốc không vẽ phần này nên mọi số dưới đây là của remake (khác gốc có chủ ý), không đo từ binary.

- Dữ liệu: giao thức 12, mỗi dòng ClanTags (`s2c` 251) thêm `u8 danh` sau `u8 chức` (1 = sứ quân có Uy danh đang có tác dụng);
  `ClanTagEntry.Honor` → `ClanTag.honor`. Thẻ của mình dựng từ Mine (Mine không có Uy danh): `RemoteClan.MyTag` lấy byte danh của dòng
  ClanTags gần nhất cùng mã sứ quân (server luôn gửi dòng của chính mình khi vào khu và khi thẻ đổi).
- Khi `honor` = 1:
  - viền vàng `LabelSpec.HonorColor` = `Color.GOLD` (FFD700, `Palette.Name.Gold`) ôm theo hình cờ, dày `LabelSpec.HonorFrame` = 2 đơn vị,
    nằm dưới cờ; cờ, chữ giữ nguyên chỗ. Cách vẽ: Image `TagFrame` cùng sprite, cùng ô với cờ, vật liệu shader `Games/UI Silhouette`
    (`Runtime/UI/Shaders/UiSilhouette.shader`: màu = màu đỉnh, alpha = alpha ảnh × alpha đỉnh, nên tô đặc vàng theo alpha, không nhân
    màu đỏ của cờ) và hiệu ứng lưới `SilhouetteRing` (tám bản lệch đều trên vòng bán kính 2 đơn vị, rồi bản gốc). Shader vào bản build qua
    trường `silhouetteShader` của `Content/CharacterFxArt.asset`, như các shader vũ khí; thiếu shader thì bỏ viền;
  - tên sứ quân màu GOLD thay `sqlp.af` (FFD660);
  - Chủ soái (chức 4) thêm hậu tố cùng hàng: "Tên sứ quân · Danh tướng" (khoá `clan.tag.honored_leader`), căn giữa như tên sứ quân
    (`CharacterLabelLayout.TagText`, chiều rộng tính cả hậu tố). Không thêm hàng nên không đè tên nhân vật hay danh hiệu phía trên.
- `honor` = 0: thẻ y hệt trước (không khung, FFD660, chỉ tên sứ quân).
- Mock: `world:M1+tag=0` (không Uy danh), `world:M1+tag=0+honor=1+role=1` (Tinh binh), `world:M1+tag=0+honor=1+role=4` (Chủ soái).

<a id="danh-hiệu-trên-đầu"></a>

### Danh hiệu trên đầu (`com.mh.sqls`)

Bước 6 của `sqlp.b`: `sqls.a(g, x, kind, cx, y3)` (native `a4` 0x12bcca0, 5196 byte; giả lập JNI 08/12) [Đo code]:

| Việc | Giá trị | Nguồn |
|---|---|---|
| Có danh hiệu không | mã danh hiệu của nhân vật (mã vật phẩm danh hiệu); 0 thì trả `Integer.MIN_VALUE`, không vẽ | `a4` |
| Hình | `sqlv.g.b(mã)` → `sqdx` (sheet `.fx` theo `graphic` của vật phẩm: 723 → 9288, 724 → 9289, 725 → 9290, 726 → 9291), `sqdu.d(0)` = động tác 0 | `a4` 0x12bcfb0, 0x12bd670 |
| Chỗ vẽ | (cx, y3 − 2): y3 là đỉnh hàng thẻ sứ quân (bước 5), không có thẻ thì đỉnh tên | `a4` |
| Căn, cỡ | căn 33 (giữa ngang + đáy) như `sqj.b(…, 0x21)`, nửa cỡ tấm (sheet bản ×2). Remake vẽ thêm × 0,85 (`LabelSpec.TitleScale`), chân giữ nguyên chỗ [chủ game 16/12: bản mới cao 1,5–1,7 lần bản gốc, nhìn hơi to] | `a4` 0x12bde54 `sql.a(…, IIIIII)` |
| Bước | `Ticks[(tick / hold + mã nhân vật) % số bước]`; tick là đồng hồ 40 ms chung (`sqls.c` J), `hold` = `Extra >> 8`, `Ticks` = mảng `k` của động tác | `a5` 0x12be0ec (đọc `k`, `f`), `a6` 0x12bec78 |
| Trả | đỉnh hình danh hiệu (y4), để vẽ `iconfocus` phía trên | `a4` |
| Ai gọi | `sqlp` (nhân vật trên bản đồ) và `com.g.r.sqg` (ô hình của [Sổ danh hiệu](hud-windows.md#sổ-danh-hiệu-comgrsqa)). Không lớp trận nào gọi: **trong trận không vẽ danh hiệu** | tham chiếu tới `com.mh.sqls` trong bản 1.1.2, 16/12 |
| Nạp tấm | `sqlw` nạp nền khi danh hiệu đổi (`sqiw`); chưa nạp xong thì không vẽ gì | `sqlw`, `sqiw` |

Remake: `LabelSpec.TitleGap` = 2, `TitleAction` = 0, `TitleDivisor` = 2; `CharacterLabelLayout.TitleBase`, `TitleStep`;
`CharacterLabel.ShowTitle` (FxView "Title", con đầu của nhãn nên vẽ dưới tên), `Tick()` mỗi khung theo `GameTicker.LogicTick`.
Mã danh hiệu: `CharacterRecord.title` (server gửi trong đuôi đồ, giao thức 13,
[arena.md](../../game-server/docs/rules/arena.md#danh-hiệu)). Remake chỉ có hình 9400–9415, danh hiệu gốc đã bỏ 16/12 ([title-art.md](../remake/title-art.md)) trong
`Content/CharacterExtraArt.asset`.
Mock: `world:M29+title=726` (không thẻ sứ quân), `world:M29+title=726+tag=0+honor=1+role=4` (có thẻ),
`world:M1+cx=0+cy=604+x=400+y=672+players=3+ptitle=1+title=724` (người khác đeo danh hiệu thứ 1, 2, 3 trong 16 cái); chưa so với ảnh game gốc có danh hiệu trên đầu.

<a id="hiệu-ứng-vũ-khí"></a>

### Hiệu ứng vũ khí

Quầng sáng và vòng lửa/sét/băng quanh vũ khí không phải ảnh có sẵn trong tấm vũ khí. Chúng là gói `com.mh.af` (shader `assets/shaders/wfx.frag`, `wfx.vert`), vẽ theo file dữ liệu riêng cho từng tấm vũ khí. Đọc trong code ngày 30/11. [Đo]

**Chọn hiệu ứng**

- Nguồn: `af.sqi.a(sqcc)` (0x235f1b0) lấy cấp cường hoá và hệ của vũ khí.
  - Nhân vật của mình (`sqcc.U`, hoặc tên trùng `sqin.f`): lấy từ vật phẩm đang cầm. Cấp là `sqf.q`, hệ là `sqf.a()`, tìm vật phẩm bằng `sqi.a(sqf[] cc.J)`.
  - Người khác: lấy `sqcc.aq`, `sqcc.ar`. `sqpv.a(sqm, sqcc)` (0x18e89d8) đọc hai byte này khi `sqn.a(m).e()` đúng. Bộ đọc bản ghi `sqpv.aa70` gọi nó ở 0x18f1104, ngay sau 6 `i32` `trangBị` (`al`, `am`, `an`, …, `ao`, `ap`) và trước khối ngoại hình. Vậy ở bản có cờ đó, `aq`, `ar` là **byte 87, 88** của `s2c/1167` và khối ngoại hình lùi 2 byte. Các bản ghi cũ trong `captures/` không có hai byte này. Hai `u8` cuối của `s2c/1167` là cờ và chức sứ quân. [Đo thứ tự đọc]
  - Hiệu ứng của người khác chỉ bật khi cài đặt `sqlr.l()` bật.
- Mã hoá: `sqi.a(cấp, hệ, bật)` (0x23610b8) gói thành một số = `(bậc << 2 | 1) + (cấp == 16 ? 32 : 0) + af.sqh.b(hệ)`. Trả 0 khi tắt hoặc bậc 0.
  - Đọc ngược: bậc = `(v >> 2) & 7`, hệ = `(v & 3) − 1`, sao +16 = bit 5 (`sqi.a/c/b`).
- Bậc: `af.sqh.a(cấp)` (0x235a4a0) = max(0, `q.sqe.d[cấp]` − 1). `q.sqe.d` là bảng bậc ô vật phẩm theo cấp 0…16, dựng ở clinit 0x1d4c700: `0, 1,1,1,1, 2,2,2,2, 3,3,3,3, 4,4, 5,5`.

  | Cấp | Bậc hiệu ứng |
  |---|---|
  | +1…+4 | 0 (không sáng) |
  | +5…+8 | 1 |
  | +9…+12 | 2 |
  | +13, +14 | 3 |
  | +15, +16 | 4 |

- Hệ: `af.sqh.b` đổi mã hệ 1 → 0, 2 → 1, 4 → 2, khác → −1. Tên hệ là `af.sqh.a` = {"fire", "lightning", "frost"} (clinit 0x235dd80; "fire" là chuỗi pool 0x272a6). [Đo]
- Vẽ: `sqci.a(sql, x, y, lật, …)` (0x95b030) gọi `v = sqi.a(N)` một lần, rồi `sqg.a(O, v, H)`: có file của tấm vũ khí `O` (mã `.meta`) mới vẽ. Với lớp cuối (vũ khí):
  - trước lớp: `sqg.a(sql, O, v, khung, x, y, tỉLệ, lật)` (0x23337d8) vẽ quầng;
  - vẽ lớp vũ khí;
  - sau lớp: `sqg.a(sql, khung, rộng, dx, dy, x, y, tỉLệ, lật)` (0x23368dc) vẽ vòng hệ, rồi `sqg.b(…)` cùng tham số (0x2344080) vẽ [sao +16](#sao-16).
  - Tham số của `sqg.a2/a3/b4` (đọc thanh ghi ở đầu `sqg.b4`): `w3` = số khung (mục `subs`), `w4` = rộng khung, `w5` = dx, `w6` = dy, `s0`/`s1` = x/y, `s2` = tỉ lệ, `w7` = lật. `sqci.a` truyền cho chúng đúng gốc (`d11`, `d10`), tỉ lệ (`d12` = `s13`) và số khung (`sqbn.c[]`, đọc ở 0x95c92c; `sqbn.d[]` là dx ở 0x95e17c, `sqbn.e[]` là dy ở 0x95e750, 0x95f0e0) mà nó dùng để vẽ lớp vũ khí (0x95f338). [Đo]
  - `sqg.a(meta, mã, H)` (0x23315e4, `(III)Z`) chọn tấm và ghi các biến tĩnh: `i` (tấm `sqe`), `l` = `sqi.a(mã)` (bậc), `n` = `sqi.b(mã)` (bit sao), `m` = `sqi.c(mã)` (hệ), `k` = `sqj.a(m)` (khung hệ). [Đo JNI]

**Dữ liệu `wfx_<meta>.dat`**

Có 35 tấm vũ khí có file: 80099…89999 và 400099…401199. Mỗi file JSON đi với 5 ảnh: `wfx_N_glow.png`, `_near.png` (ảnh xám), `_fire.png`, `_lightning.png`, `_frost.png` (RGB nền đen). Bản trong `games/Assets/GameAssets/vfx/world/*.dat.bytes` **vẫn mã hoá** AES như trên máy, nên Unity giữ JSON đã giải trong asset. [Đo]

| Khoá | Nghĩa |
|---|---|
| `subs[i]` | Một mục cho mỗi khung của tấm vũ khí, cùng số với khung trong `.meta` (83199: 16 khung ↔ 16 mục) |
| `subs[i].glow`, `.near` | Ô trên ảnh quầng, ảnh độ gần. Ô = khung vũ khí nới `glowPad` (8) hoặc `nearPad` (52) mỗi phía (144 × 60 → 160 × 76, 248 × 164) |
| `subs[i].mode` | `loop`: dùng vòng 12 khung của khung 0 rồi biến đổi bằng `affine` [a, b, c, d, e, f] (x' = a·x + b·y + c, y' = d·x + e·y + f). `smear`: khung tĩnh riêng (động tác chém) |
| `elements.<hệ>.loop.<bậc>` | 12 khung `{rect, origin}`. `origin` là góc trên-trái của khung hiệu ứng so với góc trên-trái khung vũ khí, điểm ảnh ×2 |
| `elements.<hệ>.smear.<khung>.<bậc>` | Khung smear |
| `reach.<bậc>`, `nearStep` | Tầm với (đơn vị logic) và bước của ảnh độ gần. Ảnh độ gần là 255 ở thân vũ khí, giảm 5 mỗi điểm ảnh ×2 = 10 mỗi đơn vị |
| `subs[i].flash` | Các điểm sao của khung: `{x, y, scale, delay}` → `sql(a, b, c, d)` (`sqj.b`). Khung smear không có |
| `flashStar` | Sao +16 → `sqm` (`sqj.c` 0x236bcc4), xem [Sao +16](#sao-16) |
| `bodyHold` | Đọc vào `sqj.h` (`sqj.a4` 0x2365e40) nhưng không hàm nào trên đường vẽ (`sqg.a1/a2/a3/b4`, `af.sqh.*`) đọc trường này (Còn mở) |

**Quầng** (`sqg.a`, 0x23337d8) [Đo]
- Màu: `batch.setColor(màu bậc, độ đục)`, rồi `draw(texture quầng, …)` với blend thường.
- Màu bậc: `af.sqh.d(bậc)` = `af.sqh.b[bậc]`, lấy trong bảng `0, 46B0FF, C864FF, FFB028, FF562E` (xanh, tím, cam, đỏ).
- Độ đục: `af.sqh.a(bậc, bước)` (0x235b894) = `sqh.c[bậc]` × 0,8 × `q.sqd.a(bậc + 1, bước)`.
  - `sqh.c` = `0, 0,7, 0,8, 0,9, 1`.
  - `q.sqd.a` (0x1d40808) trả 1 khi `q.sqe.l[bậcÔ]` = false. Bảng `l` = `F,F,F,F,T,T`.
  - Khi `l` đúng, lấy `q.sqe.m[bước]`: bảng nhịp 48 bước (0,85 → 1 → 0,7 → 0,85). Hàm chỉ đọc trường `m` (0x1d40bbc); các bảng `n`, `o`, `p` dùng ở chỗ khác. [Đo]
  - Bước = `q.sqd.a(t, 0)` (0x1d4033c) = `b(t + 0, 48)`, tức (t mod 48), với t = `sqfr.c`. [Đo]

**Vòng hệ** (`sqg.a`, 0x23368dc) [Đo]
- Đặt shader `sqg.d()` (wfx), vẽ khung `elements[hệ].loop[bậc][f]` cộng sáng (`GL_ONE, GL_ONE`, theo chú thích trong `wfx.frag`).
- Shader chỉ giữ điểm ảnh gần thân vũ khí: `keep = trong_ô_near × clamp((near·255 − u_edge + 15)/30, 0, 1)`. `af.sqh.a(F, F)` (0x235c254) là cùng công thức trên CPU.
- Chỉ số khung: `af.sqh.a(long t)` (0x235ae68) = (t·480/1000) mod 12, với t = `sqfr.c`.

- `u_edge` = 255 − nearStep × reach (`af.sqh.a(sqj, bậc)`, 0x235bd54). [Đo]
- `sqfr.c` đếm tick 40 ms: Frida 30/11 thấy nó tăng 163 trong 6,48 s. Vậy vòng chạy 0,48 × 25 = 12 khung/giây, nhịp quầng 25 bước/giây. [Đo Frida]
- Màu: `sqg.a3` gọi `batch.setColor(1, 1, 1, 1)` ở 0x2341974 (bốn giá trị `0x3f800000` ghi ở 0x2341788–0x234179c) rồi `draw(TextureRegion, x, y, Affine2)`. Vòng hệ vẽ màu trắng, không pha màu bậc. (0x233c27c là `setRegion(FFFF)`, không phải `setColor`.) [Đo]

<a id="bảng-cấp"></a>

**Bảng cấp +0…+16** (`q.sqe.d`, `af.sqh.a/b/c/d`, `q.sqe.l/m`, `sqi.a`) [Đo]

| Cấp | Bậc | Quầng: màu, độ đục | Nhịp quầng | Vòng hệ | Sao |
|---|---|---|---|---|---|
| +0…+4 | 0 | không vẽ gì (mã 0) | | | |
| +5…+8 | 1 | 46B0FF, 0,7 × 0,8 = 0,56 | không (`l[2]` = F) | khung bậc 1, `reach[1]` | |
| +9…+12 | 2 | C864FF, 0,64 | không (`l[3]` = F) | khung bậc 2, `reach[2]` | |
| +13, +14 | 3 | FFB028, 0,72 × nhịp | có (`l[4]` = T): 0,85 → 1 → 0,7, 48 bước × 40 ms | khung bậc 3, `reach[3]` | |
| +15 | 4 | FF562E, 0,8 × nhịp | có (`l[5]` = T) | khung bậc 4, `reach[4]` | |
| +16 | 4 | như +15 | có | như +15 | có |

Vòng hệ chỉ có khi vũ khí có hệ (lửa 1, sét 2, băng 4). Không hệ thì chỉ có quầng.

**+6 so với +15** (cùng 83199, cùng hệ):
- Quầng +6 xanh 46B0FF, đục 0,56, đứng yên. +15 đỏ cam FF562E, đục 0,8 × nhịp 0,7…1 (0,56…0,8), chu kỳ 48 tick = 1,92 s.
- Vòng hệ +6 dùng 12 khung bậc 1, nhỏ (lửa khung 0: 151 × 65, gốc −4,25; −1,37), giữ điểm ảnh trong `reach[1]` = 4,94 đơn vị (`u_edge` = 255 − 10 × 4,94 = 205,6). +15 dùng khung bậc 4, to (168 × 88, gốc −22,91; −13,37), `reach[4]` = 14,8 (`u_edge` = 107). Ngọn lửa, tia sét, băng lan xa gấp ba.
- Khung smear khi chém: +6 lấy `smear.<khung>.1` (khung 3: 176 × 239), +15 lấy `smear.<khung>.4` (252 × 300).
- +16 khác +15 duy nhất ở sao.

<a id="sao-16"></a>

**Sao +16** (`af.sqg.b` 0x2344080, 38132 byte) [Đo pdg + JNI + hợp ngữ]

Chỉ vẽ khi `sqg.n` (bit 5 của mã, tức cấp 16), tấm có `flashStar` (`sqj.k` ≠ null) và khung đang vẽ có điểm sao (`subs[khung].e`).

- Dữ liệu `sqm(a, b, c, d, e, f, g, h)` đọc từ `flashStar` (`sqj.c`): `a` = `rgb` (FFF6E0, `sqj.d` = r << 16 | g << 8 | b), `b` = `periodSec` 2,4, `c` = `durSec` 0,5, `d` = `sizeLogical` 46, `e` = `rayTimesSize` (mặc định 2,2), `f` = `smallRayBoost` (mặc định 1, file 1,4), `g` = `turnDeg` (mặc định 0, file 45), `h` = `halo` theo thứ tự `af.sqh.a` (lửa FF9632, sét 968CFF, băng 96DCFF). `image`, `band`, `level` không được đọc.
- `sqm.a(hệ)` (0x23626f4) = `h[hệ]` khi 0 ≤ hệ < 3, không thì `a`.
- Giờ: T = `af.sqh.b(sqfr.c)` = (c mod 900000) × 0,04 giây (0x235af28).
- Pha mỗi điểm: `af.sqh.a(T, delay, b, c)` (0x235afe4): u = fmod(T − delay, b), âm thì + b; p = u / c; trả p khi p < 1, không thì −1. Chỉ vẽ khi p > 0. Ba điểm của 83199 trễ 0; 0,12; 0,24 s, nên mỗi 2,4 s có một loạt sao chạy dọc lưỡi trong khoảng 0,74 s.
- k = `af.sqh.a(p)` (0x235b1a8) = sin(π·p) (hằng π ở 0x5c7b58).
- Cỡ = `af.sqh.a(d, scale, k)` (0x235b488) = d × scale × (0,65·k + 0,35), đơn vị logic (không nhân tỉ lệ vẽ).
- Góc = p × g (độ, `[sp+0x50] × [sp+0x14]`, 0x2349b38).
- Tâm: x = X + (lật ? dx + rộng − pt.x : dx + pt.x) × tỉLệ, y = Y + (dy + pt.y) × tỉLệ, rồi `sql.a(y, 0)` đổi sang trục GL.
- Blend `setBlendFunctionSeparate(GL_SRC_ALPHA, GL_ONE, GL_ZERO, GL_ONE)` (cộng sáng), lưu và trả lại blend, màu cũ khi xong.
- Mỗi điểm vẽ bốn lần, theo thứ tự:
  1. Quầng: màu `sqm.a(sqg.m)`, đục 0,7·k; ảnh `sqg.q`; ô (x − cỡ, y − cỡ, 2·cỡ, 2·cỡ), góc 0.
  2. Tia: màu `a`, đục min(1, 1,6·k); ảnh `sqg.r`; dài L = cỡ × e × (scale < 1 ? f : 1), dày 4; ô (x − L/2, y − 2, L, 4), gốc (L/2, 2), góc = góc.
  3. Tia thứ hai: như trên, góc + 90 (`0x42b40000`, 0x2349e84).
  4. Sao: màu `a`, đục k; ảnh `slotfx_glint` (`q.sqh.aj`, 8 × 8, `q.sqj.b(sqc)`); ô (x − cỡ/2, y − cỡ/2, cỡ, cỡ), góc = góc.
- Ảnh tự dựng (`sqg.c()` 0x234d84c, `sqg.a(float[], rộng)` 0x234ed54 đổi giá trị v thành điểm ảnh trắng có alpha = round(255 × kẹp(v)), lọc Linear):
  - `sqg.q` 64 × 64 (`sqg.a()` 0x23510f0): r = hypot(x + 0,5 − 32, y + 0,5 − 32); v = min(1, 4 × max(0, 1 − r/32)) / (1 + exp((r − 12,8)/4,608)).
  - `sqg.r` 128 × 16 (`sqg.b()` 0x2351a08): v = 0,68 × exp(−(y + 0,5 − 8)²/15,68) × max(0, 1 − |(x + 0,5)/64 − 1|)^1,5.

<a id="vũ-khí-17-20"></a>

**Vũ khí +17…+20** (bản làm lại; game gốc dừng ở +16)

Trang bị cấp 151 khác cũng lên +20 nhưng không có hiệu ứng trên người. Chỉ sáu vũ khí cấp 151 có (88900, 89400, 89500, 89600, 89700, 89800). Bậc sau giữ hết của bậc trước, và giữ hiệu ứng +16.

| Cấp | `BlazeStage` | Thêm |
|---|---|---|
| +17 | `Flames` | lửa cao, quầng, viền sáng quanh vũ khí, tàn lửa |
| +18 | `Crescent` | vệt sáng chạy dọc vũ khí mỗi 1,2 s; vầng chém, chớp và tàn lửa khi chém |
| +19 | `Sparks` | sét xanh tím sát viền người: 5 chỗ (đeo cánh 7) |
| +20 | `Storm` | như +19 nhưng 9 chỗ (đeo cánh 13) |

- Luật nâng ở server: [smith.md › Trang bị cấp 151 +17…+20](../../game-server/docs/rules/smith.md#vũ-khí-17-20).
- Mã hiệu ứng (`WeaponFx.Code`) thêm 3 bit bậc từ bit 6 (`WeaponFxSpec.BlazeShift`); từ +17 quầng và vòng hệ lấy bậc 4, có sao như +16. Tắt "hiệu ứng vũ khí người khác" thì mã là 0 nên tắt luôn phần này.
- Lửa vẽ bằng lưới dựng lại mỗi tick 40 ms, không có ảnh khung: [WeaponBlaze.cs](../../games/Assets/Games/Core/Art/WeaponBlaze.cs) tính lưỡi lửa và vầng, [WeaponBlazeView.cs](../../games/Assets/Games/Runtime/UI/Common/WeaponBlazeView.cs) dựng lưới. Số đo ở `WeaponBlazeSpec`, màu theo hệ ở `WeaponBlazeViewSpec` (lửa, sét, băng).
- **Sét quanh người (+19, +20)** là tia thật của sét Lôi bậc 4 trên Băng Long Kiếm, không vẽ bằng code. Chủ game đã chê mọi kiểu tia vẽ bằng code (zigzag, vòng tròn, cung theo viền, nhiều tia nhỏ) và chọn kiểu này ngày 18/12. Màu giữ như trên kiếm (xanh tím) với mọi hệ.
  - `python3.13 design/gear-art/plus20/bolts.py` cắt sẵn 5 đoạn viền lưỡi kiếm × 12 khung thành `GameAssets/vfx/plus20/bolts.png`. Mỗi mảnh là một dải thẳng, phần trong kiếm đã xoá, hai đầu mờ dần.
  - Lúc chạy, `CharacterRig` ghép bóng các lớp đang vẽ (trừ vũ khí), cộng khung cánh đang vẽ nếu có. Từ bóng đó [BodyOutline.cs](../../games/Assets/Games/Core/Art/BodyOutline.cs) lấy viền ngoài: lấp khe hẹp hơn đĩa bán kính 12, lấp lỗ, làm trơn Gauss 5, chia bước 1 điểm ảnh, điểm 0 ở đỉnh.
  - Tấm nhân vật không đọc được điểm ảnh, nên `BodyOutlines` chép mỗi tấm qua GPU một lần và giữ 1 bit mỗi điểm ảnh. Mỗi tổ hợp khung người × khung cánh chỉ tính viền một lần, giữ chung cho mọi nhân vật (tối đa 512 viền, đầy thì bỏ viền cũ nhất). Mỗi khung hình tính tối đa một viền mới (khoảng 4 ms trên máy Mac, nháp dùng lại nên không sinh rác); nhân vật còn chờ thì dùng tạm viền trước của mình.
  - [BodyBolts.cs](../../games/Assets/Games/Core/Art/BodyBolts.cs) chia các chỗ đều quanh viền, cỡ lần lượt 1,05 / 0,85 / 0,65. Mỗi chỗ sáng 6/8, 5/7 hoặc 5/6 khung sét (khung 2 tick). Lần sáng sau chỗ nhích ±2,4 % vòng và mảnh lật ngang. Mảnh đặt thẳng theo dây cung của đoạn viền dài 62,6 × cỡ, mép trong ở 0,75 chỗ lồi nhất, không uốn cong. Cùng tick thì cùng hình trên mọi máy.
  - Lớp sét là con đầu tiên của khung nhân vật, nên nằm sau cánh, người, lửa và vũ khí. Có cánh thì viền gồm cả cánh, nên sét ôm ngoài cánh.
- Nhiều lưỡi lửa chồng nhau mà vẫn liền một khối vì mỗi mức nóng vẽ hết mọi lưỡi rồi mới sang mức sau.
- Viền sáng và vệt sáng dùng ảnh "độ gần" `wfx_*_near.png` có sẵn, nên đúng ở mọi động tác.
- Thứ tự từ sau ra trước: sét quanh người, cánh, quầng, lửa, viền, vầng chém, người và vũ khí với hiệu ứng +16, vệt sáng, tàn lửa, hào quang.
- Dữ liệu: `python3.13 design/gear-art/plus20/bake.py` ghi `GameAssets/vfx/plus20/` (vầng chém ba hệ, chân lửa từng khung vũ khí); `bolts.py` ghi mảnh sét. `Resources/WeaponBlazeArt.asset` gom lại, nằm trong bản cài nên không phải đổi đời dữ liệu tải sau.
- Vũ khí 151 mới: thêm mã vào `WEAPONS` của `bake.py` rồi chạy lại.
- Mock: `wfx-line:<tấm>:<hệ>:<tick>` (hàng +16…+20), `wfx-line:all:<hệ>:<tick>[:<cánh>]` (sáu vũ khí ở +20); chém ở tick 25 của vòng 60 tick.
- Test: `WeaponBlazeTests`, `WeaponBlazeArtTests`.

<a id="khi-dùng-vũ-khí"></a>

**Khi dùng vũ khí, trong trận và ở màn xem trước** [Đo tĩnh]

- Chỉ `com.mh.sqci.a` (0x95b030, lớp ghép nhân vật) gọi các hàm vẽ của `af.sqg`; ngoài các lớp `af.*`, chỉ `sqci` (và `MyGame2D`, khởi tạo, giải phóng) tham chiếu `com.mh.af.sqg`/`com.mh.af.sqi` (`strref`, `native.py find` chuỗi chữ ký 0x5af7, 0x5b44, 0x5a77). Không có hiệu ứng nào khác theo cấp hay hệ khi chém (không vệt, không tia va chạm riêng).
- Mã hiệu ứng là `af.sqi.a(sqci.N)` (`N` = bản ghi `sqcc` gắn vào nhân vật, 0x95fccc). Mọi nhân vật dựng từ một `sqcc` đều có hiệu ứng: bản đồ (`sqlp`), trận (`sqll.c` dựng `sqci` từ `sqcc` của người đánh), các hộp thoại xem thông tin (`com.g.e.sqbo`, `sqca`, `sqfa` "Thông tin"), `sqhe`, `sqiq`, màn tạo nhân vật (`sqda.s`; vũ khí cấp 0 nên không có gì).
- Mọi động tác (đứng, chạy, nhảy, rơi, thang, chém) dùng chung cách vẽ: hiệu ứng lấy số khung vũ khí đang vẽ (`sqbn.e[bước]`), cùng gốc, tỉ lệ và lật với lớp vũ khí. Khung `loop` dùng vòng 12 khung biến đổi bằng `affine`; khung `smear` (các khung chém 3, 4, 9 của 83199) dùng khung tĩnh riêng theo bậc và không có điểm sao.
- Tỉ lệ = `s11 / s10` của `sqci.a` (0x95bb50). Sao tính cỡ theo đơn vị logic nên không đổi theo tỉ lệ đó, còn quầng và vòng hệ thì đổi.

**So với ảnh chụp.** Nhân vật trên `00-map.png` cầm 83100. Mock `world:M24+tag=0+plus=5+wel=2+weapon=83100+hat=97400+cloth=77400+gender=1+face=1+haircolor=1` (bậc 1 Lôi) cho quầng xanh 46B0FF và sét tím trắng trùng ảnh bằng mắt. Cấp thật của vũ khí trong ảnh chưa biết.

**Unity** (30/11):
- [WeaponFx.cs](../../games/Assets/Games/Core/Art/WeaponFx.cs): bảng, mã hoá, đọc JSON (cả `flashStar`, `subs[i].flash`), các phép tính sao (`StarTime`, `StarPhase`, `StarPulse`, `StarSize`, `StarRayLength`, `StarTurn`, `StarDot`, `StarRay`). Hằng ở `WeaponFxSpec`, `WeaponStarSpec`.
- [WeaponFxView.cs](../../games/Assets/Games/Runtime/UI/Common/WeaponFxView.cs): vẽ quầng trước lớp vũ khí, vòng hệ sau lớp, rồi ba lớp sao (quầng, tia, sao). Mỗi lớp là một mesh uGUI nhiều tứ giác; vòng hệ có UV1 trỏ vào ảnh độ gần, cùng vai trò `u_worldToNear` của game. Sao dựng hai ảnh `sqg.q`, `sqg.r` bằng công thức trên; cỡ logic nhân `artScale` (2) ra điểm ảnh tấm. Nhân vật quay phải trong Unity là lật cả khung, nên góc sao đổi dấu để trên màn vẫn quay ngược chiều kim đồng hồ như libGDX.
- Shader `Games/UI Weapon Glow`, `Games/UI Weapon Fx`, `Games/UI Weapon Star` (`Blend SrcAlpha One, Zero One`) ([Shaders](../../games/Assets/Games/Runtime/UI/Shaders)).
- Unity vẽ ba lớp sao theo từng loại ảnh (mọi quầng, rồi mọi tia, rồi mọi sao), game vẽ theo từng điểm. Cộng sáng không phụ thuộc thứ tự, chỉ khác khi kênh màu bị kẹp ở 1.
- Mọi chỗ dùng `CharacterRig` (bản đồ, Bản thân, tạo nhân vật) đều vẽ hiệu ứng theo `weaponLevel`/`weaponElement` của bản ghi, cùng khung với lớp vũ khí ở mọi động tác, kể cả `MapView` khi chém. Chân dung HUD thì không: game chụp `sqci` đứng với 4 lớp, không vũ khí, không hiệu ứng ([Khung nhân vật](hud-windows.md#khung-nhân-vật-góc-trên-trái)).
- `Resources/CharacterFxArt.asset` sinh bằng `node --experimental-strip-types src/cli/export-character-fx.ts`. Lệnh này giải mã JSON.
- `CharacterRecord.weaponLevel` / `weaponElement`, `CharacterLook.FxCode()`.
- Mock: `world:M24+plus=5+wel=2+weapon=83100`; `wfx:<cấp>:<hệ>` (cấp 3, 6, 10, 13, 15, 16; hệ 1, 2, 4; đóng băng đồng hồ ở 98,7 s để thấy sao), `wfx-attack:<tick>:<cấp>:<hệ>` (chém), danh sách `wfx-all`.
- Test: `CharacterFxTests` (bảng cấp, pha, cỡ, tia, ảnh tự dựng, đọc `flashStar`).

**Cách đọc.** `native.py` không đọc được tên trường và hàm, vì chuỗi nằm trong một pool rõ chữ.
- Pool: `native_jvm::string_pool::get_pool()` trả 0x3a23300 (đoạn .data, file offset = địa chỉ − 0x8000).
- Mỗi lớp có `cfields`, `cmethods`, `cclasses`; tên lớp nằm trong `cstrings`, ghi ở `__ngen_register_methods`.
- Lệnh `pdg` của r2ghidra cộng với thay tên JNI theo offset bảng hàm (0x2f0 GetFieldID, 0x320 GetIntField…) ra mã đọc được.
- Script tạm ở `captures/hero1-2026-11-30/re/` (gitignore, chưa đưa vào skill): `fn.sh` cho tên lớp, trường, hàm trong một hàm; `pdg.py` cho mã r2ghidra đã thay tên.

<a id="cánh-sau-lưng"></a>

## Cánh, hào quang và thú cưng

Đọc tĩnh ngày 30/11 (game 1.1.2), không dùng điện thoại hay Frida. Ngoài `jni/trace.sh` và `native.py`, lần này chạy thẳng các hàm native trong một bộ giả lập JNI (unicorn, đối tượng Java giả, ghi lại mọi lệnh JNI, gọi lồng vào hàm native khác). Các con số dưới đây là kết quả chạy hàm của game trên dữ liệu thật (`.fx` trong repo), không phải đoán. Người chơi khác và hiệu ứng bản đồ: [Người chơi khác trên bản đồ](map-players.md). [Đo code]

### Cánh sau lưng

Cánh là lớp `com.mh.sqew` (con của `sqfa`), gắn vào nhân vật bằng `sqci.a(sqew)` (trường `sqci.w`).

- **Tấm nào.** Vật phẩm loại 4 ("Cánh" trong `data/items.json`): Cánh Tiên (393–395) có `graphic` 130000, Cánh Quỷ (396–398) có 130100.
  - Nhân vật của mình: `sqew.a(sqcc)` (0xbf40d0) gọi `sqcc.b()` (0x8ccd50). Hàm này duyệt `sqcc.J` (đồ đang mặc), lấy món đầu tiên có `sqr.d` (loại) = 4 và đặt `sqcc.ak` = true. Rồi nó dựng `new sqew(sqr.f)`, với `sqr.f` = `graphic`.
  - Người khác: `sqlp.b(sqcc)` (0x1228778) gọi `sqew.f(sqcc.ao)`. `sqew.f(n)` (0xbf3cd0) trả null khi n = 0, không thì `new sqew(n)`.
  - Mặc ở ô 4 của game gốc (ô = loại món, `sqp.a(sqcc, int)` 0x30a067c), riêng với ô thú (5): đeo cánh và thú cùng lúc. Remake: ô `wing` (7) của game-server ([Cánh](../../game-server/docs/rules/items.md#cánh)); hào quang `trangBị[5]` server tính theo cấp cường hoá ([Hào quang](../../game-server/docs/rules/items.md#hào-quang)).
  - `ao` là **`trangBị[4]`** của `s2c/1167`. Bộ đọc `sqpv.aa70` (0x18e9474) ghi lần lượt `al`, `am`, `an` (mũ, áo, vũ khí), đọc bỏ `trangBị[3]`, rồi ghi `ao`, `ap`.
- **Dữ liệu.** Hàm dựng `sqew(n)` (Java) gọi `sqdw.a(n + 99)`: cánh dùng `.fx` 130099 / 130199 (định dạng `.fx` v2 như quái), ảnh 130000 / 130100. Không có `.fx` thì dùng đường cũ: ảnh `n` chia 4 khung, bảng `{0,1},{2,3},{3,3,3,3}`.
  - Số chia của `sqdx` = `sqdw.a(mã, sqk.b())` (0xb246e8). Hàm trả thẳng tầng ảnh `sqk.b()`, trừ 39 mã trong `sqdw.d`, dựng ở clinit 0xb24b6c; 130099, 130199, 9110…9112 không có trong đó. Vậy cánh vẽ cùng tỉ lệ với thân (tấm ×2 vẽ ×0,5).
  - Bộ đọc `.fx` của game (`sqdu.a(byte[])` 0xaff9f4, chạy trên chính file trong repo) cho ba động tác, đều 168 × 162 = khung chung:

  | Động tác | Bước (khung, dx, dy) | Bảng tick | Giữ (tick/ô) |
  |---|---|---|---|
  | 0 dang cánh | 2 mảnh mỗi bước (cánh phải, cánh trái) | 0, 1 | 8 |
  | 1 cánh xếp | 1 mảnh | 0, 1 | 8 |
  | 2 một cánh | 1 mảnh, khung 5 ở hai chỗ | 0, 1, 1, 0 | 2 |

  - Số "giữ" là byte `sqdv.f` mà `FxSheet` đọc chung trong `Extra` (byte cao). `sqfa.f(n)` (0xc17628) gọi `sqfa.h(sqdv.f)`; `sqfa.a_()` (0xc31af4, chạy mỗi tick) tăng `b`, khi `b ≥ a` thì `o + 1` và `b = 0`; hết bảng thì quay lại khi `sqdv.e` = 1. Mỗi ô bảng vì vậy giữ 8 tick (0,32 s); cánh vỗ một vòng 0,64 s.
  - **Bản làm lại vỗ mượt hơn (chủ game chọn 07/12, khác game gốc có chủ ý).** Cả 5 cánh (130000–130400): động tác 0 thêm bước 2, 3, 4 = 3 dáng giữa ở 0,146 / 0,5 / 0,854 góc (đường cos: chậm ở hai đầu, nhanh ở giữa), khung 6–11 (phải, trái từng cặp) dán dưới khung cũ, tấm cao thêm. Bảng `0, 2, 3, 4, 1, 4, 3, 2`, giữ 2 tick: vẫn 0,64 s một vòng nhưng 8 ô thay 2 (12,5 hình/giây; bản 4 ô giữ 4 tick người dùng thấy vẫn giật). Dáng giữa không vẽ tay: hai dáng gốc là cùng một cánh nghiêng lệch 3–6° quanh gốc cánh, nên `design/wing-art/flap_mid.py` tìm góc + tâm xoay mảnh bước 0 trùng bước 1 (khớp 0,87 Cánh Quỷ, 0,92–0,95 các cánh khác); dáng ≤ 0,5 xoay từ bước 0, dáng > 0,5 xoay ngược từ bước 1. Động tác 1, 2 giữ như gốc (dáng nằm ngang ↔ dựng đứng khác nhau quá xa, xoay không ra dáng giữa). Bức vẽ cũ trên tấm không đổi điểm nào. Test `DecorTests.Every_wing_flaps_through_3_eased_in_betweens_at_2_ticks_a_step_so_one_flap_stays_16_ticks`.
- **Động tác nào.** `sqlp.f(trạng thái)` (0x124b1e0) luôn gọi `sqew.b_(0)`, rồi `b_(1)` khi chạy (trạng thái 1), `b_(2)` khi chém (trạng thái 4). `sqew.b_(m)` (0xbebe34) chọn động tác `m` của `.fx` qua `sqfa.b_` (0xc307d0), hàm này chỉ đặt `o = 0` khi `m` **khác** động tác đang chạy (giả lập: `l = 0, m = 0` giữ `o = 1`; `l = 0, m = 1` đặt `o = 0`). Vì có `b_(0)` chen trước, bước cánh chỉ được giữ khi cả động tác cũ lẫn mới là 0 (đứng → nhảy → đứng giữ bước; chạy → nhảy → chạy chạy lại từ đầu). Remake: `RigDecor.Motion` chỉ xử lý khi động tác thân đổi, `Select` = `b_(0)` rồi `b_(m)` trên `FxCounter.Set` (sửa 01/12, checklist 06 #14).
- **Khi nào ẩn.** `sqlp.a(sqcc)` (0x121f800) chỉ gắn `sqew` vào ba `sqci` `e` (đứng), `U` (chạy), `f` (chém). `V` (nhảy), `h` (rơi, chạm đất), `g` (thang) không có cánh, nên lúc ở trên không và trên thang cánh biến mất. Lúc đó `sqew` cũng không được tick (chỉ `sqci.b_` của hình đang vẽ tick nó), nên cánh giữ bước tới khi hiện lại.
- **Thứ tự và vị trí.** `sqci.a_(sql, x, y)` (0x951314) làm theo trình tự:
  1. `w.e(sqfa.h)`: cờ lật của nhân vật.
  2. `w.a_(g, x, y)`: vẽ cánh.
  3. `sqci.b(g, x, y)`: năm lớp.
  4. Hào quang `sqci.v`.

  Cánh vì vậy nằm **sau thân**, cùng góc trên-trái khung. `sqdx.a` (0xb1053c) đặt mảnh ở `x + dx'/2`, `y + dy/2`, cỡ `w/2 × h/2`, với `dx' = lật ? 168 − dx − w : dx` (`sqdu.a(lật, rộng, dx, w)` 0xafe600). Lật cánh chính là lật cả khung 168.
- **Tick.** `sqci.b_()` (0x950798) gọi `sqew.b_()` → `sqfa.a_()` một lần mỗi tick của `sqci` đang vẽ.
- **Ở đâu khác.** `sqew.a(sqcc)` còn được gọi ở `sqbr.b`, `sqhe.a`, `sqiq.a`, `com.g.e.sqbo.f`, `sqca.a`, `sqfa.c` (hộp thoại thông tin, trong đó có Bản thân). Trong trận, `sqll.c` (0x11b2afc) gắn `sqew.f(ao)` và `sql.a(ap)` cho cả 6 `sqci` của người đánh và `sqnm`, nên **trận cũng có cánh**: xem [Cánh trong trận](#cánh-trong-trận).
- <a id="nhún-khi-có-cánh"></a>**Nhún khi có cánh** (REA 07/12, giả lập unicorn chạy hàm thật của 1.1.2 qua `jni/emu/game/hero_world.py`):
  - `sqlp.a_()` (0x123c048) mỗi tick: chỉ khi `t` (có cánh) **và** trạng thái `j = 0` (đứng; lơ lửng hay đứng trên đất như nhau) thì
    `aq++`; `aq > 10` thì `ai += ao[ap]` (`ao` = {−1, 1}, clinit 0x1298f58), `ap` đổi 0 ↔ 1, `aq = 0`. Giả lập từ `ai = −33, aq = 0, ap = 0`:
    tick 1–10 giữ −33, tick 11 thành −34, tick 22 về −33; chu kỳ 22 tick (880 ms). Trạng thái khác (chạy/bay đi, chém, thang…) và không có
    cánh: `ai`, `aq`, `ap` đứng nguyên (giả lập `j` = 1, 3, 4 với `aq = 5`), nên dừng bay giữa nhịp thì nhún đếm tiếp.
  - Vẽ: `sqlp.a_(sql, x, y)` (0x1237ff4) gọi `sqlp.b(sql, x + m.a, y + m.b + ai)` (giả lập: `ai` −33 → y 2063, −34 → 2062), và `sqlp.b`
    vẽ thân, cánh, hào quang, vũ khí, tên. Cả hình nhích **lên 1 đơn vị** rồi về. `sqlp.f` chỉ chọn hình `e` (đứng, cánh động tác 0)
    hay `U` (bay/đi, cánh động tác 1); hình thân khi có cánh khác đi là do lúc **dựng** hình: xem [Hình khi có cánh](#hình-khi-có-cánh).
  - Lúc bay: có cánh, giữ bất kỳ hướng nào (cả lên/xuống thẳng, trên không hay sát đất) đều là trạng thái 1, `sqlp.f(1)` đặt `d = U`.
    Unity: `PlatformBody.Fly` đặt `MoveState.Run` → `MapView.PoseHero` / `PlayerTrack.Motion` chơi hình chạy.
    ~~Chân chạy như đi bộ~~ (ghi 07/12) là **sai**: giả lập `hero_world.py` dựng hình giả `l = 0`, bỏ qua bộ dựng. Đúng là chân đứng yên, xem dưới.
  - Người chơi khác: `sqlp.a(sqt)` (0x1261110) gọi `this.a_()` đầu mỗi tick (giả lập: `aq` 10 → toggle), nên người đeo cánh đứng cũng nhún.
  - Unity: `WingBob` (Core/Art, hằng `WingSpec.BobHold`, `BobSteps`); nhân vật mình `MapView.DrawnBody` (đếm trong `HeroStepped`), người
    khác `PlayerView` (đếm trong `Tick` theo trạng thái đang hiện). Mũi tên nhiệm vụ, thú, camera vẫn theo chân. Test `WingBobTests`.
- <a id="hình-khi-có-cánh"></a>**Hình khi có cánh: kiếm dựng dọc, chân đứng yên** (REA 09/12, giả lập unicorn các bộ dựng thật của 1.1.2 qua
  `jni/emu/game/fighters.py`; 1.2.0 `sqfe.c10` giống hệt 1.1.2 `sqfa.c`):
  - Cờ: `sqcc.ak` = có cánh. Nhân vật mình: `sqcc.b()` đặt lại `ak` từ món đang mặc có loại 4 (gọi trong `sqew.a(sqcc)`); người khác: `trangBị[4] ≠ 0`.
  - Bộ dựng trong `sqbr` chọn **hàng 1** của bảng động tác khi `ak`, hàng 0 khi không (`l` của `sqfa`). Giả lập từng bộ dựng với `ak` = 0 / 1:

    | Bộ dựng | Không cánh (G, hàng) | Có cánh (G, hàng) | Thấy gì |
    |---|---|---|---|
    | `a18` đứng (0x842b10) | 0, bảng đứng 18 ô | **3**, bảng `com.mh.sqhq.g` = `{{0,0,0},{1}}` hàng 1 → giữ bước **1** | khung "nhảy lên" bước 1: kiếm dựng dọc, tay dang (ảnh Thông tin game gốc, Hỏa Kiếm 401100) |
    | `b19` chạy `U` (0x846948) | 1, hàng 0 (0…5, mỗi bước 3 tick) | 1, hàng 1 = `{0}` → giữ bước **0** | bay/đi: chân **không chạy**, cánh vẫn vỗ |
    | `c20` chém, `d21`, `e22`, `f23` | G 2 / 9 / 7 / 8 | hàng 1 giống hệt hàng 0 | không đổi |

    `sqhq` là lớp con của `sqci` (clinit 0xe22e4c dựng `g`, `b_()` riêng 0xe22664). `sqlp.f` đổi `d` giữa các hình đã dựng, không đặt lại hàng, nên hình đứng/chạy giữ như trên suốt.
    Lỗi giả lập phải tránh: `a18` gọi `sqcc.b()` xoá `ak`, phải giữ cờ bằng dict ép `ak`; `hero_world.py` dùng hình giả nên không thấy khác biệt.
  - Ở đâu: mọi chỗ dùng `a18` đều đứng kiếm dọc: bản đồ (mình `sqlp.a(sqcc)`, người khác `sqlp.b(sqcc)`), hộp Thông tin / Bản thân (`sqfa.c` →
    `sqbr.a(sqcc,false)` = `a29` 0x87863c → `a18`, `e(2)` quay phải), trận lúc chờ (`sqll.c6`), chân dung HUD (`sqr.a` chụp hình đứng; `cmp G,3`
    0x95a280). Hộp VS (`sqbr.b(sqcc,Z)`, `b30/b31`): `sqci.g()` chép `G` và `m` của hình đứng, chạy bảng từ hàng 0 nên ra `{0,0,0,1}` không lặp.
  - Remake (người dùng chọn 09/12 "giống game gốc" cả đứng lẫn bay): `CharacterLook.Winged` (= có cánh, giữ cả khi không vẽ cánh như chân dung HUD,
    hộp VS) → `CharacterRig` đổi qua `WingPose`: động tác đứng 0 → `WingSpec.StandMotion` (3) bước `StandSteps` {1}; động tác chạy 1 → bước
    `RunSteps` {0}; động tác khác giữ nguyên. Cánh vẫn theo động tác được hỏi (`RigDecor.Motion(asked)`), không theo hình thân. `Show` đổi cờ
    giữa chừng thì dựng lại hình đang hỏi. Hộp VS: `rig.Play(WingSpec.StandMotion, WingSpec.CopySteps, false)`. Test `WingPoseTests`,
    `CharacterRigTests.Rig_with_wings_draws_the_jump_frame_standing_and_still_legs_running`.
  - **Khác gốc, hồ sơ (chủ game chọn 13/12):** Bản thân và Xem thông tin đặt `CharacterRig.WingPoseEnabled = false`, nên có cánh vẫn đứng
    thường (động tác 0, vũ khí cầm ngang tay); cánh vẫn vẽ. Lý do: vũ khí dài (đồ 151) ở khung nhảy thòng dọc xuống dưới chân, nhìn lệch.
    Bản đồ, trận, chân dung HUD, hộp VS giữ như gốc. Test `CharacterRigTests.Profile_rig_with_wings_stands_like_without_wings`.

<a id="cánh-trong-trận"></a>

#### Cánh trong trận

- **Mọi hình đều có cánh.** `sqll.c6` gắn `sqew` vào cả 6 `sqci` (`sqbr.a/b/c/e/d/f`) và `sqnm` (lời gắn 0x11b3768, 0x11b41b0, 0x11b4bec, 0x11b5624, 0x11b632c, 0x11b6d60, 0x11b7794, 0x11b8620): vung, lao, trúng đòn, về, thua, niệm chú đều có cánh, không lúc nào ẩn (checklist 06 #18).
- **Động tác theo trạng thái trận**, không theo động tác thân: `sqeb.b(n)` (0xb499a4) luôn `sqew.b_(0)` (0xb4a708), rồi `n = 1` (vung) → `b_(2)` (0xb4c280); `n = 2` (lao), 5 (về), 9 → `b_(1)` (`mov w8, 1` 0xb4e034, gọi 0xb4e11c); n = 0, 3, 4, 6, 7, 8 → giữ 0 (giả lập `scratchpad/emu/sqeb0.py` cho n = 0…9, `c` = 0/1, `r` = 0/1; checklist 06 #19). Remake: `WingSpec.ActionByBattleState`.
- **Chỉ đổi khi trạng thái đổi.** Game gọi `sqew.b_` chỉ trong `sqeb.b(n)`; mỗi tick chỉ `G.a_()` → `sqci.b_()` (0x950798) → `sqew.b_()` tick tiếp, nên đổi khung thân không đặt lại cánh (checklist 06 #20). Remake: `FighterMotion.StateSet` → `CharacterRig.BattleState` → `RigDecor.Battle`; `RigDecor.Motion` bỏ qua trong trận; cánh và hào quang tick bằng `FighterView.Step` (`CharacterRig.DecorStep`), không theo giờ thực.

<a id="hào-quang"></a>

### Hào quang (`trangBị[5]`)

`trangBị[5]` (`sqcc.ap`) là kiểu hào quang `com.mh.sql`, dựng bằng `sql.a(ap)` (0x7019c4; null khi 0). Nó được gắn vào cả 6 `sqci` (`sqci.a(sql)`), kể cả lúc nhảy, rơi và leo thang.

- Hàm dựng Java: kiểu 1 → phần `e = f(1)`; 2 → `f = f(2)`; 3 → `g = f(3)`; 4 → `g = f(3)` và `f = f(2)`.
- `sql.f(n)` (0x6fc568): `sqdw.a(9109 + n)`, tức `.fx` 9110 / 9111 / 9112, ảnh 9101 / 9102 / 9103. Không có `.fx` thì dùng ảnh `aura_n.png` với bảng khung trong Java.
- Mỗi `.fx` có một động tác: 15 bước, bảng 0…14, giữ 2 tick, lặp. `sql.b_()` (0x7003b4) tick `g`, `e`, `f` mỗi tick.
- Vẽ `sql.a_` (0x6ff280): `g` → `e` → `f`, cùng một điểm. Hào quang vẽ **sau** năm lớp và sau hiệu ứng vũ khí. `sqci.a_` không gọi `e(lật)` cho nó, nên **hình không lật**. Chỉ điểm đặt đổi theo hướng:
  - x = khung + `sqjp.a(lật ? 3 : 13)`. `sqjp.a(n)` (0x101feb4) = `floor(3n/2)` khi `sqjp.a()` đúng (`sqfe.n` và `sqk.b(sqk.b())`), giống `d(n)` của [neo bản đồ](#neo-trên-bản-đồ). Vậy x = khung + 19 hoặc + 4.
  - y = khung + `L/3` = 27 (L = 81).

<a id="thú-cưng"></a>

### Thú cưng

Gói `com.mh.z` (thẻ log "Pet"). Đọc tĩnh 30/11 bằng cách chạy chính các hàm native trong bộ giả lập JNI (`scripts/jni/emu/`), từng tick, rồi so từng trường với một bản viết lại bằng Python: các kịch bản ngẫu nhiên (chạy, nhảy, thang, rơi, dịch chuyển, bậc thang, hố, nền hai tầng; ba con thú; 300–400 tick mỗi kịch bản, nhiều hạt giống) khớp **từng tick, từng trường, cả trạng thái bộ sinh số**. Số trong mục này là kết quả chạy code, không phải đoán. [Đo code]

- **Mã.** `sqq.a(int)` (0x20b8278) chỉ nhận 9300…9399. Vật phẩm loại 5 "Thú cưng" có `graphic` 9300 (Chồn nhỏ), 9301 (Dơi nhỏ), 9302 (Slime). Tệp `pet_<mã>.png` + `pet_<mã>.pet`; repo: `games/Assets/GameAssets/pets-wings/`.
- **Lớp.** `z.sqa` = một con thú (giữ `sqd` động tác, `sqi` di chuyển, `sqsq` nội suy vẽ). `z.sqy` = tệp `.pet` đã đọc. `z.sqf` = bộ sinh số. `z.sqo`/`z.sqb` = dò mặt đất.

<a id="thú-cưng-trên-bản-đồ"></a>

#### Bản 1.1.2 có hiện thú trên bản đồ không

**Có, theo `s2c/1212`.** Ghi chú cũ (30/11) kết luận "không" vì quét tĩnh chỉ thấy `sqlp.h()` gọi `sqlp.h(I)`; lời gọi thật đi
qua JNI nên quét tĩnh không thấy. Giả lập 02/12 (scratchpad `pet/c9.py`, `disp.py`, `fsqa.py`, `ir.py`, `iw.py`, `lph.py`) chạy
từng hàm native [bin-native, giả lập]:

1. `sqpv.c(sqm)` (0x1804f88) đọc opcode ở trường `sqm.a`; 1212 → `sqpv.as(sqm)` (0x190dd6c): `i32 id`, rồi
   `sqpv.a(id, sqm)` (0x190e228) đọc phần còn lại ([bố cục](events/09-players-chat.md#s2c-1212)) và gọi
   `sqgb.a(id, có, mã, cờ, w)` (giao diện `sqgb` = `com.f.sqa`, 0x2533c1c).
2. `com.f.sqa` chỉ chuyển tiếp khi màn đang là bản đồ (`sqai.f_()` = 1, `sqlf.m.p` là `sqir`): `sqir.a(IBIBI)` (0xfb415c).
3. `sqir.a(IBIBI)`: mã hợp lệ (`z.sqq.a(int)`, 9300…9399) thì nạp trước tấm thú (`z.sqs.a().a(mã, sqfr.c)`); rồi
   `new sqiw(sqir, id, 0, nhânVậtMình, có, mã, w)` chạy sau trên luồng game.
4. `sqiw.run` (0xec4e7c): `sqjl.a(id, 0, nhânVậtMình)` tìm người có mã đó (cả chính mình); `có ≥ 0` thì
   `sqlp.h(mã)` (`có` = 0 thì `mã` = −1: bỏ thú); rồi `sqlp.x = sqls.a(x, w)` (trường `w` của gói, không phải thú).
5. `sqlp.h(I)` (0x126ad50): `mã' = sqq.a(mã, u)` (hằng gỡ lỗi `c`/`d` = 0 nên `mã' = mã`); hợp lệ thì giữ thú cũ nếu
   cùng mã, không thì `sqlp.w = new z.sqa(mã, sqcc.e)`; không hợp lệ (−1, 0) thì `sqlp.w = null`.

- Vậy người chơi mặc thú (`c2s/1186`, [Mặc và cởi đồ](events/12-skills-items.md#c2s-1186)) thì cả khu nhận `s2c/1212` và thấy
  thú đi theo; vào khu thì đuôi mỗi mục của `s2c/1263` mang thú của người đó.
- Mã thú trong trận vẫn là `sqcc.au`, chỉ ghi ở `sqpv.e(sqm)` (0x186012c), bộ đọc bản ghi người đánh của gói chuẩn bị
  trận (`sqpv.k22` "processPrepareData" và `sqpv.K49`): `i32` ngay sau 6 `i32 trangBị`. Trận dùng nó: `sqll.c`
  (0x11b2afc) gọi `sqq.a(au, z)`.
- Thú là món loại 5, mặc ở ô 5 của game gốc (`c2s/1186 01 00000005` khi cởi), độ bền 0 trong bảng vật phẩm (không hỏng,
  không sửa), không có dòng "Phẩm chất" (`sqm.a` chỉ loại 0–3, 8, 9; [hud-windows](hud-windows.md)).
- Chỉ số (bản alpha, Chợ trời CT1 01/11): mỗi loài một dòng, Slime thể lực 10–19, Chồn nhỏ cường lực 10–19, Dơi nhỏ thân pháp 10–16; game-server lấy số lớn nhất ([Thú cưng](../../game-server/docs/rules/items.md#thú-cưng)). ❓ Nâng cấp thú ở Thợ Rèn
  chưa đo (server bản làm lại chặn). ❓ `w` (kiểu 1, hay khối thứ hai của kiểu 2) ghép vào `sqlp.x` qua `sqls.a(II)`:
  chưa đọc nghĩa.
- Unity: `CharacterRecord.pet`. Nhân vật mình: `WornLook.Pet` (món loại 5 đang mặc, `PetSpec.ItemType`); người khác:
  trường `pet` trong khối đồ của Players / PlayerEnter / PlayerLook của game-server (đóng vai `s2c/1212`, `s2c/1263`). Dev vẫn mặc
  định Chồn nhỏ khi không mặc thú (`MockPlayersSpec.HeroPet`).
<a id="thú-cưng-tệp"></a>

#### Tệp `.pet` (`z.sqy`, nạp bằng `sqy.a(byte[], mã)` 0x214b588)

JSON, đọc bằng `z.sqr` (cho `LinkedHashMap`, nên thứ tự trạng thái là thứ tự trong tệp) rồi `z.sqaa.a(Map, mã)` (0x21057d8). Kết quả chạy trên ba tệp trong repo:

| Trường | Ý nghĩa | Mặc định khi thiếu |
|---|---|---|
| `type` | `walk` (A = 0) hoặc `fly` (A = 1) | walk |
| `size` | khổ ảnh ×1; ảnh repo là ×2 (tầng `sqk.b()` = 2) | |
| `idle.gap` | khoảng nghỉ giữa các lần đổi idle, tick | 75…200 |
| `idle.sleepAfter` | số tick idle trước khi được ngủ | 500 |
| `frames[i]` | `x, y, w, h, ax, ay` (đơn vị ×1), `hold` riêng của khung | hold −1 |
| `frames[i].lift` | **Chỉ bản làm lại** (game gốc không có, `sqaa` không đọc): vẽ khung này cao hơn `lift` đơn vị (×1, như `ax, ay`, nhân `PetSpec.UnitsPerPetPixel`), cả bản đồ lẫn trận; cộng với nhún bay của thú đi; theo từng khung, không nội suy thêm. Dùng cho thú nhảy theo vòng cung (cóc) | 0 |
| `states.<tên>.group` | idle 0, move 1, emote 2 | |
| `role` | base 1, variant 2, sleep 3 | 0 |
| `weight` | trọng số chọn variant/ngủ | 1,0 |
| `loops` | số vòng (min, max) | 1; trạng thái `role` = sleep: 5…10 (hằng `sqy` x = 5, y = 10; cả ba tệp repo không ghi `loops` cho ngủ) |
| `gap` | khoảng nghỉ riêng sau variant | −1 (dùng `idle.gap`) |
| `chance` | xác suất emote | 1,0 |
| `cooldown` | tick chờ trước khi emote đó lặp lại | 125 |
| `on` | có `idle_flavor` thì emote được chọn khi idle | |
| `hold` | tick mỗi khung (min, max) | −1 |
| `loop` | đọc nhưng bỏ (không lưu vào `sqad`) | |
| `attack` (tên trạng thái) | **Chỉ bản làm lại**: động tác đánh cùng chủ, nhóm emote, `on` = `owner_attack`; thiếu `cooldown` thì không có cooldown riêng ([Bản làm lại thêm](#thú-cưng-làm-lại-thêm)) | không có: lùi về khung `jump`/`move` |

- Chỉ số đặc biệt: base = trạng thái idle/base đầu tiên; ngủ = idle/sleep đầu tiên; move, jump, fly, hang = trạng thái có đúng tên đó. Danh sách variant (idle/variant) và emote (nhóm emote) theo thứ tự tệp.
- `hold` của một bước = `hold` của khung nếu ≥ 0, không thì của trạng thái, âm thì 0 (`sqy.a(II)`/`b(II)`, 0x214fc68/0x214ffa8). Thời gian một bước = `max(1, ngẫuNhiên(min, max))` **tick 40 ms**.
- `a0` (bảng khung nhỏ hơn, ~2/3) là bảng cho tầng ảnh khác (`sqy.d(tầng)` 0x21524f8); Unity dùng ảnh ×2 nên dùng `frames`.
- Sáu sự kiện khác `idle_flavor` (`player_chat`, `player_level_up`, `player_hit`, `player_dead`, `pet_summon`, `pet_fed`, `pet_hungry`, bảng `sqy.O`) được đọc nhưng **không có hàm nào kích hoạt**: `z.sqa` chỉ có `a()`, `a(long)`, `a(sqj)`, `a(sql,…)`; `z.sqd` chỉ có `a(int,bool,bool)` và các hàm đọc. Emote lên cấp vì vậy không có trong 1.1.2. Bản làm lại kích chúng: [Bản làm lại thêm](#thú-cưng-làm-lại-thêm).

<a id="thú-cưng-ngẫu-nhiên"></a>

#### Bộ sinh số (`z.sqf`)

SplitMix64. `sqe.a(hạt, muối)` (0x2093bb4) = `new sqf(hạt × 0x9E3779B97F4A7C15 ^ muối)`. `b()` cộng 0x9E3779B97F4A7C15 rồi trộn (`>>>30 ×0xBF58476D1CE4E5B9`, `>>>27 ×0x94D049BB133111EB`, `>>>31`). `a(n)` = `(b() >>> 1) % n`, n ≤ 1 trả 0 và không gọi `b()`. `a(lo, hi)` = `lo + a(hi − lo + 1)`, hi ≤ lo trả lo. `a()` = `(b() >>> 11) × 2⁻⁵³`. Mỗi con thú có hai bộ: động tác `sqe.a(idChủ, mã)`, di chuyển `sqe.a(~idChủ, mã)`. Bước đầu của base = `(int)idChủ` chia lấy dư số khung.

<a id="thú-cưng-mặt-đất"></a>

#### Mặt đất (`z.sqo`, `z.sqi.a(sqp,…)`)

- Một ô (`sqo.a(kiểu, hàng, 48, lệch)` 0x20b7d04, chạy đủ 256 kiểu): có bit 0x40 và bit 2 → `đỉnh + lệch` (dốc xuống dần sang phải); bit 0x40 và bit 1 → `đỉnh + 48 − lệch` (dốc lên dần sang phải, khớp `TileSpec.SlopeUp` = 0x41); bit 0x10 → `đỉnh`; còn lại không có. `lệch = x − cột × 48`.
- Một cột (`sqo.a(sqp, 48, x, y, max)` 0x20b7524): cột = max(0, x / 48), hàng chạy từ max(0, y / 48) xuống; lấy mặt đầu tiên ≥ y. Không có thì `int.MaxValue`. Ô ngoài lưới = kiểu 0 (`sqss.c` 0x194e098).
- Dưới một bề ngang (`sqi.a(sqp, x, y, nửa)` 0x20ac688): **nhỏ nhất của ba cột** x, x − nửa, x + nửa (nửa = 12).

<a id="thú-cưng-đi-theo"></a>

#### Đi theo chủ (`z.sqi.a(sqj, sqp, Z)` 0x209dec0, mỗi tick)

Chủ (`z.sqj`, điền ở `sqlp.h()`): x giữa hitbox, nửa bề ngang 12, chân, trạng thái `sqlp.j` (cùng mã `c2s/1169`), cờ cánh `sqlp.t` (= `sqcc.ak`: mình là `sqcc.b()` thấy cánh đang mặc; người khác `ak = trangBị[4] ≠ 0`, `sqpv.aa70` 0x18f1334–0x18f16a4; `sqlp.a/b/f` chép sang `t`), quay trái, tốc độ `sqlp.i` (= `sqjp.a(4)` = 6 trong hàm dựng), tầm X = `sqo.h`, tầm Y = `sqo.i`. `sqo.a(Z, rộng, cao)` (0x25b5e28) đặt `sqo.h` = cao sân khấu, `sqo.i` = rộng sân khấu: `[500, 500·rộng/cao]` (chia nguyên) nếu ≥ 889, không thì `[889·cao/rộng, 889]` (1024×768 → 666, 889) (2400×1080 → 500, 1111). Vậy thú dịch chuyển khi lệch ngang quá **500** hoặc lệch dọc quá **1111** đơn vị.

Mỗi tick, theo thứ tự trong code:

1. Chủ "trên không" nếu chân cao hơn mặt đất dưới chủ (dò từ chân − 48) quá 12.
2. Chưa xuất hiện, lệch ngang > tầm X hoặc lệch dọc > tầm Y → **xuất hiện lại** (`sqi.a(sqj, sqp)` 0x209aea0): x = chủ + 48 sau lưng (thú bay 75; chủ bay 96 / 108); thú đi y = mặt đất dưới đó, không có thì chân chủ; thú bay y = chân − 20. Đổi bản đồ cũng gọi hàm này (`sqa.a(sqj)` so `sqir.f`).
3. Đích x = chủ ± khoảng cách sau lưng; khi chủ ở thang (trạng thái 2, 3, 8; chỉ thú đi) đích = x của chủ.
4. Đang đứng mà lệch > 12 thì bắt đầu đi. Chủ đang đi **về phía** thú (dấu vận tốc ngược dấu lệch) thì tick đó thú đứng.
5. Bước = `sqi.a(tốc độ, |lệch|)` (0x20abbc8): `s = max(1, tốc độ)`; lệch < 96 → s; xa hơn → `min(s + (lệch − 96) / 4, 3s)`. Lệch ≤ bước thì tới nơi và dừng.
6. Động tác (`sqi.a(IIZZ)` 0x2099c78, chạy đủ bảng): thú đi: thang → 4 treo; "chủ bay" (có cánh, trên không và đang chạy, trạng thái 1) → 3 bay; chủ nhảy/rơi/chạm đất (5, 6, 7) → 2 nhảy; có bước → 1 đi; không → 0. Thú bay: bất kỳ cái nào ở trên → 1, không → 0.
7. Chủ có cánh, trên không, không chạy, thú đi không treo: nếu không có đất dưới thú hoặc đất thấp hơn chân chủ quá tầm Y / 2 (không lấy trị tuyệt đối) thì động tác thành 3 (0x20a591c → 0x20a6268).
8. Đích y: thú bay = chân − 20, **khi đang nghỉ/ngủ** (`Z` = `sqd.d()` 0x2082538 = chế độ 4 hoặc 5, đọc **đầu tick** trong `sqa.a(sqj)` 0x206a3d4, trước khi đi) = mặt đất như thú đi bên dưới (0x20a5288/0x20a5714), tức **đậu xuống đất**; treo = chân + 3; động tác 3 = chân − `m`, `m` = ngẫuNhiên(12, 18) lấy khi mới vào bay (`l` = 0), giữ khi `l` = 1; nhảy = min(chân, mặt đất dò từ y − |bước| − 4) (không có thì chân); còn lại = mặt đất dò từ min(y − |bước| − 4, chân − 48), không có thì chân.
9. **Lượn khi đậu/bay lên** (thú bay): `Z` khác `n` (giá trị tick trước, 0x20a5aa8) thì `o = max(1, (|đích − y| + 9) / 10)` (0x20a5f64; đo: lệch 20 → 2, 28 → 3, 5 → 1, 25 → 3, 70 → 7, 212 → 22); động tác ≠ 0 thì `o = 0` (0x20a67d8); rồi `n = Z` (mọi thú). `o ≥ 1` (0x20a8af0): |đích − y| ≤ `o` thì y = đích, `o` = 0; không thì y đi `o` về đích (đích tính lại mỗi tick). Lệch 20 trên nền phẳng nên đậu mất 10 tick, bay lên lại 10 tick. Xuất hiện lại đặt `o` = 0, giữ `n`.
   Không lượn thì y đi về đích, mỗi tick tối đa `max(12, 2 × tốc độ, max(|chân − chân trước|, |bước|) + 2)`. Thú đi đang ở trên đích (đang rơi) thì đổi động tác thành 2.
10. Đứng đất (`sqi.e()` 0x20ae468) = thú đi, không treo/nhảy, và y = mặt đất; thú bay = `Z` và y = mặt đất (0x20aa8a8), ngoài lúc nghỉ/ngủ luôn 0. Hướng: bước > 0 → phải, < 0 → trái, = 0 → nhìn về phía chủ (giữ nguyên khi cùng x).

Thú đi **bám mặt đất**: gặp hố không có ô đứng được thì y giữ theo chân chủ, không rơi; lên bậc thì đi lên tối đa bước dọc mỗi tick; khi chủ nhảy thì bay theo y của chủ; ở thang thì treo dưới chân chủ 3 đơn vị và về đúng x của chủ.

<a id="thú-cưng-động-tác"></a>

#### Động tác (`z.sqd.a(động tác, yên, đứngĐất)` 0x207a61c)

`yên` = chủ đứng hoặc chém (0, 4), và với thú bay chủ không ở trên không (`sqi.a(int, sqj)` 0x209a048). Chế độ `p`: 0 di chuyển, 1 base, 2 variant, 3 emote, 4/5 nghỉ/ngủ.

- **Đang di chuyển** (động tác ≠ 0): đặt lại đếm idle. Trạng thái = move (thú bay luôn move); 2 → jump, 3 → fly, 4 → hang (`sqd.a(I)` 0x2082aa4). Đổi trạng thái thì về bước 0, không thì chạy khung.
- **Vừa dừng**: về base bước 0, khoảng nghỉ mới = ngẫuNhiên(`idle.gap`).
- **Đếm idle** tăng khi `yên`, về 0 khi không.
- **Thức dậy**: không `yên` (chủ chạy, nhảy, rơi, thang; thú bay: chủ trên không) mà đang chế độ 4/5 (0x207c460, 0x207cb68) → về base bước 0, khoảng nghỉ mới = ngẫuNhiên(`idle.gap`), rồi **chạy luôn nhánh base trong tick đó** (khoảng nghỉ − 1, chạy khung). Cờ `x` giữ 1. Động tác ≠ 0 cũng thoát như mọi chế độ (nhánh đang di chuyển).
- **Variant/emote/ngủ** (chế độ 2, 3, 5): chạy khung; hết một vòng thì giảm số vòng; hết vòng thì về base bước 0 (hold mới, không trừ trong tick đó), khoảng nghỉ = `gap` riêng của trạng thái nếu có **và không phải emote** (0x207f30c so chế độ với 3), không thì `idle.gap`.
- **Nghỉ** (chế độ 4, 0x207c994): chạy khung base (bỏ kết quả); nếu `đứngĐất` thì vào ngủ ngay trong tick đó (`sqd.f()` 0x208994c).
- **Vào ngủ** (`sqd.f()` = `sqd.a(J, 5)`): chế độ 5, trạng thái ngủ bước 0, hold mới, số vòng = ngẫuNhiên(`loops` của trạng thái ngủ).
- **Base**: giảm khoảng nghỉ, chạy khung. Chỉ khi **hết một vòng base** và khoảng nghỉ ≤ 0 mới chọn:
  1. Emote (`sqd.e()` 0x2083fbc): các emote có `idle_flavor` và hết cooldown; chọn đều một cái, rồi tung `chance`. Trúng thì cooldown = bây giờ + `cooldown`, số vòng = ngẫuNhiên(`loops`).
  2. Ngủ (`sqd.a(Z)` 0x20872c0): khi có trạng thái ngủ và đếm idle ≥ `sleepAfter`; ngủ thắng nếu `ngẫuNhiên() × (trọngSốNgủ + tổng trọng số variant) < trọngSốNgủ`. Khi thắng: cờ `x` = 1 (chặn chọn ngủ lần nữa tới khi đi/variant/emote đặt lại); `đứngĐất` → vào ngủ ngay (chế độ 5); không (thú bay luôn không đứng đất khi chưa đậu) → chế độ 4, **trạng thái vẫn là base**. **Khoảng nghỉ giữ nguyên** (đo: −11, không đặt về 0).
  3. Variant (`sqd.g()` 0x208ad64): chỉ một variant thì lấy nó, không tung; nhiều thì chọn theo trọng số, bỏ variant vừa chơi.
- Khung vẽ = `frames[bước]` của trạng thái (`sqd.b()` 0x20818c8).
- Không emote nào đủ điều kiện: `sqd.e()` nhảy thẳng tới cuối (0x2084ba8 `cbz` → 0x20862ac), trả false, **không gọi bộ sinh số**.

**Chuỗi đo được** (giả lập `sqa.a(sqj)` từng tick, chủ đứng yên ở (1000, 480) trên nền phẳng, 3600–4000 tick mỗi kịch bản; trong trận chạy `sqc.a()` 0x2074cbc) [Đo code]:

| Thú, id chủ | Nghỉ (4) | Ngủ (5) | Về base | Ghi chú |
|---|---|---|---|---|
| 9301 dơi, 12345 | 1565 | 1575 | 1855 (khoảng nghỉ 175) | y 460 → 480 mỗi tick 2 (1566–1575); ngủ: trạng thái 3 `sleep`, khung 9–12, hold 10, 7 vòng; dậy: 480 → 460 (1856–1865). Lần hai 2905 / 2915 / 3275 |
| 9301, 777 | 1662, 2380 | 1672, 2390 | 1912, 2790 | |
| 9301, 77 | — | — | — | 4000 tick không ngủ |
| 9300 (thú đi), 77 | — | 964, 1917, 3134 | 1348, 2397, 3422 | thú đi đứng đất nên vào 5 ngay |
| 9300, 12345 | — | 2262 (trạng thái 2, khung 11, hold 8, 5 vòng) | 2502 | |
| 9302 slime, 12345 | — | 1605 (trạng thái 4, 10 vòng), 3058 | 2005, 3458 | |
| 9302, 77 | — | 2646 | 2846 | |

- Chủ chạy lúc dơi ngủ (tick 1600): tick đó thức (chế độ 1), tick sau lượn lên 2, tick thứ ba bắt đầu đi nên `o` = 0 và y lên 12 một tick (478 → 466 → 460). Slime: thức ở 1650, đi từ 1652.
- Chủ có cánh: dơi ngồi sau 108; đậu, ngủ giống hệt. Chủ nhảy lúc dơi ngủ: tick đó `Z` còn 1 nên đích vẫn là đất (đứng đất = 1, động tác 1), tick sau bay theo chân − 20 với bước thường 12.
- Đích đậu đo bằng cách ép `Z` (0x2082538): ụ đất một ô dưới dơi → 432; dốc 0x41 → 455; hố hoặc không có đất → chân chủ (480); chủ đứng trên bệ cao 288, dơi ngoài mép bệ → nền dưới 480 (lượn 22 mỗi tick).
- Trong trận cũng ngủ: `sqc.a()` gọi `sqi.a(sqj, null, sqd.d())` rồi `sqd.a(sqi.c(), true, sqi.e())`; không có bản đồ nên đất = chân chủ. 9300/77 ngủ ở tick 964 như trên bản đồ; dơi 12345 lượn 380 → 400 rồi ngủ ở 1575.
- Vẽ (`sqg.a` 0x2096fb4) không cộng lệch y riêng cho thú bay: dơi ngủ vẽ khung 9–12 tại y = mặt đất; điểm neo khung ngủ `ay` = 58 nên dơi trông như **treo ngược** quay lưng. Đây là hình gốc, không phải lỗi.

<a id="thú-cưng-vẽ"></a>

#### Vẽ (`z.sqa.a(sql, …)` 0x206fcdc → `z.sqg.a` 0x2096fb4)

- Vị trí = (x, y) của `sqi` + độ lệch camera + nội suy `sqsq`. Không vẽ khi ngoài màn quá 200. Thú đi ở động tác 3: y − `sqi.b(sqd.c())` = y − (bước lẻ ? `sqi.d` : 0) (0x2071630, đo: bước 1 → −2); thú bay không có. Unity trừ thêm `lift` của khung đang vẽ (`Pet.DrawLift` = nhún + `FrameLift`, chỉ bản làm lại; ba thú gốc không có `lift` nên vẽ như cũ).
- **Nội suy** (`sqsq` + `sqsp`, cùng cách `sqlp.ad` làm cho nhân vật): mỗi tick `sqlp.a(t)` (0x123483c) gọi `sqa.a(t)` → `sqsq.a(x, y, t)` (0x19305d0) ghi vị trí **trước** khi đi. Lúc vẽ, nếu `t` đã ghi = `sqfr.c` (tick hiện tại) thì lệch = `sqsp.a(cũ, mới, sqfr.b, 96)` (0x1932934): `d = cũ − mới`; `d = 0` hoặc `|d| > 96` (`sqsp.a()` = 96) → 0; không thì `(int) rint((1 − kẹp01(α)) × d)`, nhân bằng float, `rint` làm tròn về số chẵn (−4,5 → −4). `α` = `sqfr.b` = phần dư bộ đếm / 0,04 (`sqes` 0xbdbbe0: tối đa 2 tick mỗi khung). Xuất hiện lại (`sqa.a`) đặt `sqsq.c` = −1 nên tick đó không nội suy.
- Hộp khung: trái-trên = (x − ax, y − ay), cỡ (w, h) **đơn vị `.pet` ×1 = đơn vị client** (`sqh.c = w_ảnh / tầng × sqae.c`, `sqae.c` = rộng ảnh / rộng tầng = 1 với ảnh ×2 đúng khổ). Tỉ lệ thú = 1.
- Quay trái (`sqi.d()`) → vẽ cùng hộp, ảnh lật ngang (cờ `TRANS_MIRROR` 2), không lật quanh điểm neo. Ảnh gốc nhìn sang phải.

**Unity:** `PetSheet` (Core/Art), `PetRandom`, `PetGround`, `PetFollow`, `PetAnimator`, `PetSmoothing`, `Pet` (Core/Pet), `PetView` (Runtime/UI/Screens/World).
- Thú của mình chạy **cùng tick với nhân vật**: `PlatformBody.AfterStep` (gọi sau mỗi bước 40 ms) → `MapPlayerLayer.HeroStepped`, nên mỗi tick thú thấy đúng chân của tick đó; vẽ với `α = PlatformBody.Alpha` (phần dư / 0,04), như `sqfr.b`. Thú người khác chạy theo `GameTicker` (tối đa `MapViewSpec.PetCatchUpTicks` tick mỗi khung), `α` = phần lẻ của thời gian / 0,04.
- Cờ cánh của chủ = `CharacterRecord.wing ≠ 0`.
- Hằng: `PetSpec`. Test: `PetLiftTests` (`lift`: đọc, mặc định 0, y vẽ trên bản đồ và trong trận, ba thú gốc không đổi), `PetTests` (vector chạy từ code native, cả chủ có cánh qua hố; nội suy; y vẽ đơn điệu khi nhảy ở 60 khung/giây), `PetSleepTests` (nghỉ, đậu, ngủ, thức của ba thú, cả trong trận; đích đậu và tốc độ lượn), `MapPlayersTests`.

<a id="thú-cưng-giật"></a>

**Vì sao thú "giật" khi nhảy (sửa 30/11).** Logic tick đã khớp native; lỗi ở cách Unity vẽ: (1) thú chạy theo `GameTicker` (lấy sàn thời gian / 0,04) còn nhân vật theo bộ đếm riêng của `PlatformBody`, hai nhịp lệch pha nên có khung thú lấy chân cũ, có khung lấy hai bước một lúc, y nảy qua lại khi chân đổi nhanh lúc nhảy; (2) chưa có nội suy `sqsq`, nên y đổi 25 lần/giây theo bậc 10–20 đơn vị. Đã sửa cả hai.

<a id="thú-cưng-làm-lại-thêm"></a>

#### Bản làm lại thêm (07/12) — không có trong game gốc

Chủ game chọn 07/12/2026. **Chỉ là hình ở client**: không đổi server, gói tin, sát thương hay cân bằng (đòn thường vẫn chỉ
tăng theo % thú như server đã làm, `normal_hits_on_mobs_grow_by_the_pet_percent`). Ba thú gốc chạy **y như 1.1.2 khi không có
gì kích**: các động tác mới dùng bộ sinh số riêng (`PetSpec.Cue.Salt`, `PetSpec.Play.Salt`), không rút từ `sqe.a(idChủ, mã)` hay
`sqe.a(~idChủ, mã)`, và chỉ đổi trạng thái khi có kích. Test cũ không phải sửa: `Pet.Playful` mặc định tắt (chỉ `PetView` trên bản
đồ bật), nên `Pet` tạo trần trong `PetTests`/`PetSleepTests`/`PetLiftTests` vẫn chạy đúng chuỗi native.

**1. Emote theo sự kiện** (`PetAnimator.Cue`, `Pet.Cue`). Tệp `.pet` gốc đã khai `on` (bảng `sqy.O`) nhưng 1.1.2 không kích; bản
làm lại kích:

| Sự kiện | Khi nào | Thú của người khác |
|---|---|---|
| `player_level_up` | cấp nhân vật mình tăng (`PetWatch`, xét ở `WorldScreen` khi vào bản đồ, đổi đồ, gói nhân vật) | cấp trong gói Players tăng (`PlayerView`) |
| `player_hit` | trong trận, chủ bị trúng đòn (`FighterMotion` vào `Hurt`/`Hurt2`; né, đỡ không tính). Trên bản đồ quái không đánh người nên không có | trong trận đang xem: đúng như mình (mọi `FighterView` có thú) |
| `player_dead` | trong trận, chủ ngã (`Down`) | như trên |
| `player_win` | **chỉ bản làm lại, không có trong tệp `.pet`**: hết trận, bên thắng (`BattleController.ShowEnd`, cùng lúc bên thua ngã) | trận đang xem: thú của bên thắng |
| `pet_summon` | lần đầu thấy nhân vật có thú (vào game) và khi đổi sang thú khác | khi người đó mặc thú khác (`Restyle`); vào khu thì không, để cả khu không cùng múa |
| `player_chat` | bóng chat hiện trên đầu chủ (`MapView.Say`), và chat trong trận (bên mình) | bóng chat của người đó |
| `pet_fed`, `pet_hungry` | không có nguồn trong bản làm lại, bỏ | |

**Khóc khi bị đánh, múa khi thắng** (chủ game chọn 07/12, sau khi thấy thú "chưa bị đánh đã khóc"). Tệp `.pet` gốc của cả ba thú
ghi `cry` với `on = [player_dead, idle_flavor]`, nên trong 1.1.2 thú tự khóc lúc đứng chơi (`sqd.e()`), cả trong trận. Bản làm lại:

- **Sự kiện cố định** (`PetSpec.Cue.Fixed`): `player_hit` và `player_dead` → `cry`; `player_win` → `love` hoặc `alert` (chọn đều
  trong những cái tệp có). Luôn chạy: không tung `chance`, không chờ `cooldown`; đang múa đúng emote đó thì không bắt đầu lại (trúng
  đòn liên tiếp không làm giật khung). Không dùng `on` trong tệp cho ba sự kiện này, nên `stunned`/`warn`/`angry`/`dizzy` không còn
  chạy khi bị đánh. Thú không có `cry` (Kim Thiềm 9312) thì không làm gì.
- Trong trận, sự kiện đến lúc thú đang lao đánh (`BattlePet.Strike` = Out/Hit/Back, ví dụ thắng ngay sau đòn kết liễu) được giữ
  lại và chạy ngay khi thú nhảy về chỗ (`BattlePet.Cue`); chỉ giữ sự kiện cuối.
- **`cry` không tự chạy lúc đứng chơi** (`PetSpec.Cue.EventOnly`): thú hiện trong game (`PetView`, bản đồ lẫn trận) bật
  `PetAnimator.Reactive`, nên `sqd.e()` bỏ qua `cry` dù tệp ghi `idle_flavor`. Mọi emote khác (`chat`, `love`, `alert`, `rise`,
  `stunned`, `warn`, `angry`, `dizzy`, `eat`, `hungry`…) vẫn chạy ngẫu nhiên như gốc, cả trên bản đồ lẫn trong trận.
- Tệp `.pet` không sửa, nên `Pet` tạo trần (test chuỗi native) vẫn chạy đúng 1.1.2.

Các sự kiện còn lại (`player_level_up`, `pet_summon`, `player_chat`) theo `on` của tệp. Luật chọn như `sqd.e()` (`idle_flavor`): các emote có sự kiện đó và hết cooldown, chọn đều một cái, tung `chance`; trúng thì
cooldown = bây giờ + `cooldown`, số vòng = ngẫuNhiên(`loops`), xong về base như emote. Thú đang đi bỏ qua (đi sẽ cắt ngay tick
đó, như mọi emote); thú đang nghỉ/ngủ thì thức dậy múa. Hold, số vòng và khoảng nghỉ sau emote đều rút từ bộ riêng.

**2. Đùa quanh chủ** (chỉ bản đồ, `PetAct`, `PetSpec.Play`). Chủ đứng yên (trạng thái 0, không trên không, cùng x và chân) đủ
`After` + ngẫuNhiên(0, `AfterJitter`) = 100…250 tick (4–10 s) và thú đang base (không đi, không variant/emote/ngủ) thì bắt đầu:

- Thú đi: chạy với tốc độ 7 sang phía bên kia chủ, cách chủ 40–70; dừng quay lại 6 tick (khung base); chạy về đúng chỗ cũ. Một nửa
  số lần có nhảy qua đầu chủ ở lượt đi hoặc lượt về: cung cao 26 trong ±24 quanh x của chủ, khung `jump`. Bám mặt đất bằng
  `PetGround.Under`; gặp hố hoặc bậc lệch quá 20 so với đất lúc đầu thì quay lại sớm.
- Thú bay: một vòng elip quanh chủ trong 45–65 tick, bán kính ngang = khoảng cách đang có (kẹp 48–110), dọc 12–20, chiều ngẫu
  nhiên. Nửa trên là phía xa (vẽ sau chủ, lớp `Pets` như cũ), nửa dưới là phía gần (`Pet.InFront`: `PetView` chuyển nút thú sang
  lớp `PetsFront` dựng ngay sau nút nhân vật mình, nên vẽ trước mọi nhân vật).
- Xong một lần thì chờ thêm 250–625 tick (10–25 s) nếu chủ vẫn đứng. Chủ nhúc nhích (đổi x, chân hay trạng thái) thì dừng **ngay
  tick đó** và chạy luôn bước đi theo gốc trong tick đó (thú đi về sau lưng như thường).
- **Giống nhau mọi máy:** bộ sinh số của một lần đứng = `PetRandom.Mix((x << 32) ^ chân ^ Play.Salt, mã thú)`, tức theo chỗ chủ
  đứng và mã thú. Không dùng id chủ vì client của chính mình tạo thú với id 0 (server không báo id của mình), trong khi người
  khác thấy thú đó với id thật; dùng chỗ đứng thì máy mình và máy người khác ra cùng một đường chạy (test
  `Play_starts_only_after_the_owner_stands_still_and_is_the_same_for_every_viewer`). Thời điểm tính từ lúc chủ dừng.

**3. Đánh cùng chủ.**

- Bản đồ (`MapView.PetJoinsSlash`, gọi trong `MapView.Attack()` khi nhát chém bắt đầu; `PetSpec.Lunge`): quái đang nhắm cách chủ
  ≤ 200 thì lao tới tâm quái, không thì lao 60 về phía trước chủ. Lao tối đa 80 đơn vị, 14 mỗi tick; thú đi bám đất (gặp hố/bậc thì
  dừng ở đó), thú bay đi thẳng trong không tới y quái kẹp [chân − 56, chân − 8]. Tới nơi thì chơi `attack` (số vòng `loops`),
  rồi trả về đi theo thường. Hai lần lao cách nhau ≥ 38 tick (1,52 s); `chance`/`cooldown` của `attack` cũng chặn. Người khác: khi
  trạng thái của họ chuyển sang chém (4) thì thú lao 60 về phía trước (client không biết họ nhắm con nào).
- Trận (`BattlePet.StrikeWith`, `BattlePet.OwnerState`; `FighterView.Attack` gọi khi đòn không trượt, **trước**
  `FighterMotion.Attack` vì cú lao bắn `StateSet` ngay): chủ lao (`Lunge`) thì thú nhảy 40 về phía địch trong 4 tick (cung cao
  14); chủ vào `Swing` thì thú chơi `attack` (nhát trúng rơi ở tick `độ dài − ImpactFromEnd` = 3 của Swing, lúc đó thú đã đáp và
  đang đánh); xong `attack` thì nhảy về đúng chỗ. Đòn nộ/chém chờ `Delay` 13 tick rồi mới lao: thú chờ theo; chờ quá 20 tick mà
  chủ không lao thì bỏ.
- Thú chưa có `attack` (cả ba thú gốc, ba thú mới tới khi có tranh): thú đi dùng khung `jump` (lao có cung nhảy cao 14, giữ 10
  tick ở cuối; trong trận giữ 9 tick), thú bay dùng khung `move`.

Hợp đồng tranh cho `attack` và emote: [pet-art.md](../remake/pet-art.md#7-động-tác-đánh-và-emote-theo-sự-kiện-bản-làm-lại).
Test: `Tests/EditMode/Pet/PetActionTests.cs` (cũng chạy bằng `dotnet test`), gồm `A_reactive_pet_never_cries_at_idle_but_a_bare_one_still_does` `Hit_and_fall_always_cry_and_a_win_always_cheers` và `A_win_during_the_strike_plays_once_the_pet_is_home`.

<a id="thú-cưng-còn-mở"></a>

**Còn mở (thú cưng)**

- **Nhân vật trong Unity chưa nội suy** như `sqlp.ad` (vẽ ở vị trí tick 40 ms); thú đã nội suy. Port cho nhân vật nằm ở `MapView`, ngoài phạm vi thú.
- **`sqlp.i`** (tốc độ chủ đưa cho thú) có thể đổi ngoài hàm dựng; chưa tìm chỗ ghi.
- **Ngủ trên điện thoại**: chuỗi nghỉ/đậu/ngủ chỉ đo bằng giả lập, chưa quay video game gốc để so khung.

**Unity (cánh, hào quang)**

- `CharacterLook.Wing`, `.Aura` (`WingMeta` = graphic + 99, `AuraMetas()`), lấy từ `CharacterRecord.wing/aura`.
- `RigDecor` (Runtime/UI/Common) vẽ cánh trước lớp thân trong khung và hào quang sau cùng, bằng `FxView`.
- Bộ đếm tick theo đúng `sqfa.a_` (`FxCounter`, `FxAction.Hold`).
- Cánh ẩn ở động tác 3–5 (`WingSpec.Action`); hào quang không lật (`DecorLayout.AuraOffset`).
- Tranh: `Resources/CharacterExtraArt.asset`.
- Test: `DecorTests`.
- Vì `CharacterRig` dùng chung, cánh hiện cả ở cửa sổ Bản thân và người đánh trong trận khi bản ghi có cánh. Chân dung HUD không có cánh, hào quang (đường chụp `sqci.a(sql, x, y)` 0x959d60 không đọc `w`, `v`; [Khung nhân vật](hud-windows.md#khung-nhân-vật-góc-trên-trái)). Trong trận, Unity dùng bảng động tác của bản đồ (0–2 có cánh), vì động tác cánh trong trận chưa đọc.

## Thứ tự vẽ

**Màn tạo nhân vật (game 1.1.2):** thân → mặt → tóc → áo → kiếm, đúng thứ tự mảng `sqci.x`; kiếm vẽ cuối nên đè lên tay và chân. Bản đo ba lớp (mặt, tóc giả để trống) vẽ thân `x[0]` → áo `x[3]` → kiếm `x[4]`, tức game duyệt mảng theo chỉ số. [Đo] Unity vẽ theo thứ tự này từ 29/11.

Thứ tự cũ dưới đây là thứ tự dùng để ghép thử bằng ImageMagick, **khác game ở vị trí vũ khí** (game vẽ vũ khí cuối, ít nhất trên màn tạo nhân vật):

1. Vũ khí
2. Thân `99000`
3. Quần áo
4. Mặt
5. Tóc
6. Mũ

Với thứ tự này, ở động tác đứng và chạy không có lớp nào che sai. [Đo bằng ghép thử] Game có đổi thứ tự theo động tác hay không (ví dụ vũ khí ra trước khi chém) thì chưa biết. Khi đội mũ có vẽ sẵn tóc (như nón rơm `90200`), ghép cả lớp tóc hay bỏ lớp tóc đều trông ổn, nên chưa biết game có ẩn lớp tóc không. [Chưa rõ]

## `.meta` phiên bản 1: đồ sự kiện vẽ pixel

Đồ sự kiện (mũ đầu lâu `91300`, bộ đồ Noel `72500`, đầu bí ngô `99900`…) không có tấm lớn. Mỗi động tác là một ảnh riêng **`N + thứTự.png`** (`91300.png` cho động tác 0, `91301.png` cho động tác 1…), gồm `count` khung cùng rộng xếp ngang. [Đo]

| Trường | Kiểu | Ví dụ `91399.meta` |
|---|---|---|
| Phiên bản | `u8` | `1` |
| Mã tấm | `u32` | `91300` |
| Số động tác | `u8` | `10` |
| Mỗi động tác | `u8 thứTự; u8 count; u8 k; k × {u8 khung; i16 dx; i16 dy}` | động tác 2: `count` 3 (ảnh `91302.png` rộng 111 = 3 × 37), bước `(0, 5, −19)`, `(1, −3, −14)`, `(1, −5, −13)`, `(2, 4, −15)` |

Ảnh và toạ độ ở đây nhỏ hơn **3 lần**: phóng ảnh lên ×3 (giữ điểm ảnh vuông, không làm mịn) và nhân `dx`, `dy` với 3 thì khớp khung 168 × 162. Ví dụ đầu bí ngô động tác 0 vẽ ở (45, −27), cỡ 111 × 117, trùm đúng đầu. Đã ghép thử ×2, ×3, ×4; chỉ ×3 khớp, ở cả động tác 0, 1, 2. [Đo bằng ghép thử] Đồ sự kiện che đầu có ẩn lớp tóc, lớp mặt hay không thì chưa biết. [Chưa rõ]

## Ghép một nhân vật

```text
khung chung 168 × 162 (chừa lề quanh)
với mỗi lớp theo thứ tự vẽ:
    đọc (N+99).meta
    phiên bản 3:
        (khung, dx, dy) = động_tác[a].bước[i]
        cắt chữ nhật khung[khung] trên N.png, vẽ ở (dx, dy)
    phiên bản 1:
        (khung, dx, dy) = động_tác[a].bước[i]
        ảnh = (N + a).png, rộng mỗi khung = rộng ảnh / count
        cắt khung thứ `khung`, phóng ×3, vẽ ở (3·dx, 3·dy)
    lớp có mặt nạ mN.png: đổi màu trước khi vẽ (mục dưới)
```

## Lấy tấm nào cho mỗi lớp

Khối ngoại hình trong bản ghi người chơi ([Người chơi và chat](events/09-players-chat.md#player-record), dòng offset 87) và trong đuôi `s2c/9` chứa số tấm. Đã giải trên 237 người chơi trong các bản ghi cũ: [Đo]

| Ở đâu | Là gì | Ví dụ |
|---|---|---|
| `trangBị[0]` | Mũ | `91100`, `95700`, `98100`, `91300`; 0 hoặc −1 khi không đội |
| `trangBị[1]` | Quần áo | `70300`, `71300`, `76200`, `78000` |
| `trangBị[2]` | Vũ khí | `400300`, `400700`, `81800`, `89000` |
| `i32` đầu khối, rồi phần tóc | `n` = số phần (3), `{tấmTóc, u8 ô 0, sqer gốc, sqer chọn}` (xem dưới) | `3`, `50100`, `0`, … |
| `i32` sau hai lớp bảng màu | Tấm mặt | `60300` |
| Hai `sqer` của mặt | `{số = thứTựMặt + 1, độDài 12, ba i32 màu 1, 2, 3}`, gốc và chọn giống nhau | mặt `60300` → `4`; `60000` → `1` |
| `i32` mà code đang gọi là "marker 99000" | Tấm thân | luôn `99000` |

Người chưa mặc gì có `trangBị` toàn 0: chỉ còn thân trần, mặt, tóc.

Đọc lại khối bằng giả lập bộ đọc bản ghi `sqpv.aa70` (0x18e9474) với một `s2c/1167` thật (23/11, cờ `7f`) ngày 03/12 [Đo code]: khối là
`i32 n` (**số phần**, = 3; đổi thành 2 thì chỉ đọc tóc, mặt; 1 thì chỉ tóc), rồi n phần, mỗi phần `{i32 tấm; u8 ô; sqer gốc; sqer chọn}`
với `sqer = {i32 số; i32 độDài; byte}` (`new sqeq(tấm)`, `new sqer(số, byte)`, gốc vào `d` và `f[0]`, chọn vào `e`). `ô` chọn trường:
0 → `sqcc.Z` (tóc), 1 → `sqcc.aa` (mặt), 2 → `sqcc.ab` (thân, màu da); số khác bị bỏ (giả lập ô 5: không gán). Vậy cách chia cũ
"`[3, tấmTóc, 0]`, `u8`" và "`[thứTựMặt + 1, 12, 1, 2, 3]`" là ranh giới đọc nhầm: `3` = số phần; `0` là byte `ô` của tóc ghép với 3 byte
đầu của `số`; ở mặt, `sqer` có `số` = thứ tự mặt + 1, `độDài` = 12 và ba `i32` 1, 2, 3 là bảng màu 3 ô của mặt. Với thân, `99000` là tấm
thân, `u8 2` là ô.

## Giới tính

Khối ngoại hình không có trường giới tính riêng, nhưng tóc, mặt, quần áo và mũ chia thành hai nhóm không lẫn nhau. Trên 237 người chơi, không ai dùng tóc của nhóm này với mặt của nhóm kia. [Đo]

| | Nam | Nữ |
|---|---|---|
| Tóc (3 kiểu mỗi giới) | `50100`, `50400`, `50500` | `50000`, `50200`, `50300` |
| Mặt (5 kiểu mỗi giới) | `60300`, `60400`, `60500`, `60600`, `60700` | `60000`, `60100`, `60200`, `60800`, `60900` |
| Quần áo | `70100`…`74200` | `75300`…`78200` |
| Mũ | `90200`…`94100` | `95400`…`98300` |

Trường `gender` của vật phẩm trong `data/items.json` cùng quy ước: 0 nam, 1 nữ, 2 cả hai. Người dùng tóc `50000`/`50200`/`50300` mà có mặc áo thì đều mặc áo `75xxx`, là áo có `gender` = 1. Vậy nhóm đó là nữ. [Đo]

Áo cũng chia theo giới tính: "Áo Hào Kiệt" có hai bản, `70100` cho nam (vật phẩm 147) và `75300` cho nữ (vật phẩm 217); áo mặc định khi ô áo trống là 79800 cho nam, 79900 cho nữ ([Đồ mặc định](#đồ-mặc-định)). Trong gói tạo nhân vật, mục đầu là tóc nam 50100 “Ngố”. [Dữ liệu từng lựa chọn](character-creation-options.md)

## Đổi màu

Tóc và da không có ảnh riêng cho từng màu. Game đổi màu lúc vẽ bằng shader `assets/shaders/recolor.frag` có sẵn trong APK (giống từng byte giữa 1.0.3 và 1.1.1). [Đo]

```glsl
float l = dot(src.rgb, vec3(0.299, 0.587, 0.114));   // độ sáng điểm ảnh
vec3 c = texture2D(u_ramps, vec2(l, u_row)).rgb;     // tra dải màu 256 × 64, hàng u_row
gl_FragColor = v_color * vec4(mix(src.rgb, c, w), src.a);  // w = mặt nạ mN.png
```

- `mN.png` là ảnh xám cùng cỡ tấm: trắng là đổi màu, đen là giữ nguyên.
  - Mặt nạ tóc phủ cả mái tóc.
  - Mặt nạ mũ phủ phần tóc lộ dưới mũ.
  - Mặt nạ mặt phủ vùng da (mí, má, mũi), chừa mắt và miệng.
  - `m99000` trắng toàn bộ. [Đo]
- Bảng màu đi trong khối ngoại hình:
  - **Màu tóc:** chỉ số màu, 9 màu gốc của tóc (`ff525252 ffbfbfbf ffffffff ffa8a8a8 ffbdc3ff ff3a3b59 ff262640 ff56566c ff77778d`), rồi màu đích. Màu số 1 có đích là chính 9 màu gốc (giữ nguyên). Các màu khác chỉ có một màu đích, ví dụ số 2 `ffd1f9ff`, số 4 `ffca1c19`, số 9 `ff335aa3`, số 10 `ff49d2ff`, số 13 `ff278821`. [Đo]
  - **Màu da:** chỉ số, 5 màu gốc của da (`fff2f2f2 fffed3ba ff963903 fffb650e fffc9255`), rồi màu đích. Số 1 giữ nguyên; số 2 `ffffe9d4`; số 4 `ffe2e1e6`. [Đo]

### Dải màu

Đọc trong game 1.1.2 đang chạy trên điện thoại bằng Frida, không cần đăng nhập (29/11, `captures/cc1-2026-11-29/`). Lớp ở bản 1.1.2 nằm trong gói `com.mh.ac`; ở bản 1.1.1 là `com.mh.ab`, cùng tên lớp. [Đo]

| Lớp | Vai trò |
|---|---|
| `sqk` | Bảng màu gốc tĩnh. `a(kênh)` trả 5 màu gốc xếp tối → sáng; `b(kênh)` trả mốc chính, bằng 3 ở cả hai kênh; `c(1)` là bảng da mở rộng 11 màu (thêm các tông cam của tấm mặt) |
| `sqb` | Một yêu cầu đổi màu: `a` = kênh (1 da, 2 tóc), `b` = 1, `c` = màu đích; `sqb.a(kênh, màu)` điền các trường này |
| `sqh` | Bảng dải màu 64 hàng × 256 ô (Pixmap + Texture). `a(sqb)` trả số hàng, dựng hàng nếu chưa có; `d(hàng)` trả 256 màu; `a(hàng)` = (hàng + 0,5)/64, chính là `u_row` của shader |
| `sql` | Hàm phụ: `a(x, lo, hi)` = `max(lo, min(hi, x))`; `a(int[], int, int)` biến đổi bảng màu, chưa rõ dùng vào đâu |
| `sqj` | Shader đổi màu (`recolor.vert`/`recolor.frag`) |

| Kênh | 5 màu gốc (tối → sáng) | Mốc chính (chỉ số 3) |
|---|---|---|
| 1 da | `963903 fb650e fc9255 fed3ba f2f2f2` | `fed3ba`, độ sáng 221/255 |
| 2 tóc | `262640 3a3b59 56566c 77778d bdc3ff` | `77778d`, độ sáng 121,5/255 |

Đã cho game dựng dải màu cho 25 màu đích trên mỗi kênh (`sqb.a(kênh, màu)`, `sqh.a(sqb)`, `sqh.d(hàng)`). [Đo]
- Ô 0 luôn đen, ô 255 luôn trắng.
- Màu đích nằm đúng ở ô bằng độ sáng của mốc chính. Ví dụ tóc `d1f9ff`: ô 112 = `ccf9ff`, ô 128 = `d6faff`.
- Bên dưới mốc, dải tối dần về đen nhưng còn giữ chút sắc của màu gốc. Đích xám `808080` trên kênh tóc cho ô 16 = `111116`, hơi xanh như tóc gốc.
- Bên trên mốc, dải sáng dần về trắng.
- Màu đích trùng mốc chính (tóc `77778d`, da `fed3ba`) thì `sqh.a` không cấp hàng, báo `ArrayIndexOutOfBounds` −1. Game coi đó là giữ nguyên màu.
- Cùng một màu đích, kênh da và kênh tóc cho hai dải khác nhau. Da `ff0000` ở ô 128 = `870517`, tóc `ff0000` ở ô 128 = `ff2a29`.

Dải là các đoạn thẳng nối nhau, điểm gãy cố định theo kênh: tóc ở ô ~27, 48, 76, 110, 194; da ở ô ~67, 126, 163, 217, 241. [Đo]
- `sql.a(5 màu gốc, 3, màu đích)` dời 5 màu gốc về phía màu đích, màu đích thay màu chính (ô 3). Ví dụ tóc `d1f9ff` → `31646a 558d93 93bbc1 d1f9ff ffffff`. Các hằng 0,97, 0,2, 0,025, 0,02 nằm trong hàm này. Nó gọi một hàm đổi màu trả `double[]` (có lẽ RGB → HSV/HSL, lớp `sqc`). [Đo]
- `sqh.b(màu)` = làm tròn(độ sáng Rec. 601 × 255), kẹp 0–255: ô của một màu trong dải. [Đo]
- Hàm nối các mốc thành 256 ô chưa đọc. Điểm gãy không trùng ô độ sáng của màu gốc (tóc 41, 62, 88, 121, 200), nên còn một bước biến đổi nữa. [Chưa rõ]

Bản Unity dùng nguyên dải do game dựng cho mọi màu trong bộ lựa chọn (`Recolor.GameRamps.cs`). Chỉ màu ngoài bộ lựa chọn mới dùng dải xấp xỉ đặt cùng mốc; màn tạo nhân vật không có màu nào như vậy. [Đo dải; công thức Chưa rõ]

## Đồ mặc định

Nhân vật mới tạo không mặc gì. Trong bản ghi `s2c/1167` của 237 người chơi, mọi người chơi cấp 1–3 và gần hết cấp 4 có cả ba ô đồ (mũ, áo, vũ khí) là 0; đồ chỉ có từ cấp 5. [Đo] Lệnh đọc: `.claude/skills/mock-ui/scripts/players.py --max-level 4`.

Ô đồ trống thì game vẽ đồ mặc định. Số tấm nằm trong code native (`libgdx-flashds.so` bản 1.1.1, đọc bằng `.claude/skills/mock-ui/scripts/native.py`). [Đo]

- `com.mh.sqbr.a()` (ghép nhân vật) nạp `79899` (file `.meta` của tấm 79800), rồi `cmp w8, 1; orr w21, w21, 0x64`: giới tính 1 (nữ) thì cộng 100 thành `79999` (tấm 79900). Nó cũng nạp `89999` (tấm 89900).
- `com.mh.sqda.a(sqeq[] × 6)`, hàm nạp lựa chọn của màn tạo nhân vật, nạp cả `79899`, `79899 | 100` và `89999`. Vậy nhân vật xem trước mặc đồ mặc định.

| Ô | Nam | Nữ |
|---|---|---|
| Áo | 79800: áo xanh lá, quần nâu | 79900: yếm cam, quần đen, chân trần |
| Vũ khí | 89900: kiếm gỗ cam | 89900 |

Ảnh chụp khớp với code. Ở `captures/ct1-2026-11-01/c8.png`, người chơi nữ cấp 3 có đồ `[0, 0, 0]` mặc 79900 và cầm kiếm cam. Ở `captures/g1-2026-11-01/s9.png`, người chơi nam tóc gai mặc 79800 và cầm cùng thanh kiếm. Không tấm nào trong ba tấm này thuộc vật phẩm nào trong `data/items.json`.

Bộ "Hào Kiệt" (áo 70100 / 75300, Kiếm Hào Kiệt 80200) là đồ nhận được sau, khoảng cấp 5, không phải hình lúc tạo nhân vật.

## Bảng màu tóc và da

Số thứ tự là số server ghi trong khối ngoại hình. Đếm trên bản ghi `s2c/1167` của 237 người chơi (`players.py --colours`); số nào cũng có người dùng. [Đo] Số 1 là bảng màu gốc, giữ nguyên màu vẽ. Tên thật nằm trong `s2c/8`; mới biết màu tóc số 1 tên là "Đen".

| Số | Tóc | Da |
|---|---|---|
| 1 | gốc (9 màu) | gốc (5 màu) |
| 2 | D1F9FF | FFE9D4 |
| 3 | 82817E | A27A4B |
| 4 | CA1C19 | E2E1E6 |
| 5 | D35616 | FF925C |
| 6 | D8CE27 | |
| 7 | EA2783 | |
| 8 | 7D2909 | |
| 9 | 335AA3 | |
| 10 | 49D2FF | |
| 11 | 355C52 | |
| 12 | 3BB4B2 | |
| 13 | 278821 | |
| 14 | 43D540 | |
| 15 | B934B7 | |

Mọi màu trong bộ lựa chọn (tóc số 2–15, da số 2–5) đều có dải màu do chính game dựng, đọc bằng Frida ngày 29/11 (`captures/cc1-2026-11-29/ramps2.json`, script `.claude/skills/mock-ui/scripts/frida/ramps.js`). 7 dải đọc lần đầu khớp từng byte với lần hai. Bản Unity dùng nguyên các dải này (`Recolor.GameRamps.cs`). [Đo]

Mặt: khối ngoại hình ghi `[số mặt, 12, 1, 2, 3]` hai lần, với số mặt = (tấm − 60000) / 100 + 1. Không có màu mắt riêng; màu mắt vẽ sẵn trong tấm mặt.

## Màn tạo nhân vật

Đo trong game 1.1.2 bằng Frida: dựng lớp `com.g.t.sqbp` (bản 1.1.1 là `com.g.r.sqbp`), đặt bằng stage, gọi `layout()` và `validate()`, rồi đọc toạ độ từng phần tử. Sau đó gắn màn lên stage để chụp màn hình (`create-screen-1.1.2.png`) và gỡ ra. Không đăng nhập, không gửi gói nào. [Đo]

Stage của game là `ExtendViewport` cao 500 đơn vị; màn 2307 × 1080 cho stage 1068 × 500. Toạ độ bên dưới theo libGDX, gốc ở góc dưới-trái.

| Phần tử | Vị trí, cỡ |
|---|---|
| Khung form | 316 × 330, góc dưới-trái ở (534, 85), tức tâm ở (692, 250), lệch phải 158 so với giữa màn |
| Tiêu đề "Tạo Nhân Vật" | Căn giữa thanh trên của khung, chữ trắng |
| Nút đóng (đỏ) | 27 × 27, ở (283, 297) trong khung |
| Ô "Nhập tên nhân vật" | 276 × 40, ở (20, 236) trong khung |
| 6 hàng chọn | Mỗi hàng 276 × 36, sát nhau, từ y 200 xuống y 20. Chữ rộng 100; bộ chọn rộng 176, gồm giá trị ở giữa và một mũi tên vàng bên phải |
| Thứ tự hàng, trên xuống | Giới Tính, Hệ, Khuôn Mặt, Kiểu Tóc, Màu Tóc, Màu Da |
| Nút "Vào game" | 140 × 42, ở (464, 20) trên stage, tức giữa đáy màn |
| Nút "Thoát" | 140 × 42, ở (10, 20) trên stage, tức góc dưới-trái |

Hình của khung form. Tên ảnh lấy từ `com.mh.q.sqh` bằng Frida; độ dày viền và màu đo trên ảnh chụp:

| Phần | Ảnh | Ghi chú |
|---|---|---|
| Khung | `panel_dialog_white` (9 mảnh) | Thanh tiêu đề cao 34 đơn vị, viền trái 9 |
| Tiêu đề | phông đậm `chelthm` | Chữ trắng, viền tối |
| Ô nhập tên | `khung-12` (123 × 39) | Nền (231, 242, 254), viền (3, 86, 169), vẽ 1:1. Không phải `input_bg` |
| Mũi tên | `pointer_arrow` (`sqh.s`, 28 × 28) | Dải 11 khung có vệt sáng chạy qua. `com.g.t.sqer` giữ hằng số 0,08 giây, có lẽ là thời gian mỗi khung. Tâm cách mép phải hàng 18 |
| Nút "Vào game", "Thoát" | `btn_blue` | Chữ trắng, không viền |

Hằng số tĩnh của lớp: `300, 76, 0…5, 24, 36, 12, 32, 6, 27`. Số 36 là chiều cao hàng; các số khác chưa gán được.

### Nền, bệ đá và nhân vật (`com.mh.sqda`)

`sqbp` chỉ là khung form. Phần còn lại do màn `com.mh.sqda` vẽ (một màn kiểu J2ME, `extends sqai`, số màn 3). Constructor của nó là Java, đọc được trong jadx của APK 1.1.2; `draw` (`c(sql)`) là native. Trên điện thoại, mình dựng `sqda` bằng Frida, chặn các lệnh vẽ ảnh rồi gọi `c(sql)` một lần để ghi lại game vẽ gì. Không đăng nhập. [Đo]

Toạ độ ở đây tính từ góc trên-trái stage, y hướng xuống (stage 1068 × 500, giữa màn ở y 250):

| Lệnh vẽ | Ảnh | Vị trí, cỡ |
|---|---|---|
| Nền | `lobby0.png` (2100 × 1200, bản nét của `ui/createcs/bk.png` 700 × 400) | Kéo phủ cả stage 1068 × 500, không giữ tỉ lệ |
| Dải 18+ | `ui/x1/age_banner.png` (492 × 96) | (0, 0), cỡ 246 × 48 |
| Bệ đá | `stone.png` (`sqh.a` = `stone`, cỡ gốc 96 × 32; ảnh CDN 294 × 99) | Góc trên-trái (368, 307), cỡ 147 × 49 |

Constructor tính vị trí bệ như sau (`sqo.g` = false ở màn ngang, `sqfr.e/f` = 1068/500, `sqfh.a` = 21 là thanh dưới):

```
x = (W − 135 − 147 − 50) / 2        // = 368 khi W = 1068; mép trái luôn cách giữa màn 166
y = (500 − 21 − 255) / 2 + 255 − 60 // = 307
```

Ở màn dọc (`sqo.g`), bệ nằm giữa màn theo chiều ngang, phía trên khung form: `y = 500 − sqbp.a() − 40 − 49`.

Không có dữ liệu `s2c/8` thì game không vẽ nhân vật. Ngày 29/11 (tối) mình dựng `sqda` bằng Frida, đưa vào 6 hàng lựa chọn giả qua `sqda.a(sqeq[] × 6)`, rồi đọc nhân vật nó dựng (`sqda.o`, lớp `sqci`). Mỗi lựa chọn giả cần có bảng màu, không thì `sqda.a` báo `NullPointerException`. Không đăng nhập, không gửi gói nào. Script: `.claude/skills/mock-ui/scripts/frida/creation-character.js`, kết quả ở `captures/cc1-2026-11-29/cc-place*.out`. [Đo]

- `sqda.c(sql)` vẽ nhân vật bằng `sqci.a_(sql, 0, 0)`; vị trí nằm sẵn trong nhân vật.
- Trường của nhân vật: `sqfk.A, B` = 414, 234 (góc trên-trái khung trên stage, y hướng xuống); `sqfk.C, D` = 84, 81 (khung chung 168 × 162 thu một nửa).
- Ba lệnh vẽ ghi được (thân, áo, kiếm; tóc và mặt giả không có tấm nên không vẽ). Mỗi lớp là `sql.a(ảnh, sx, sy, rộng, cao, 2, x, y, rộng/2, cao/2, 0)`:

| Lớp | Khung trên tấm | (dx, dy) trong `.meta` | Vẽ ở (x, y) | Cỡ vẽ |
|---|---|---|---|---|
| Thân 99000 | 216, 164, 82 × 158 | 60, 6 | 427, 237 | 41 × 79 |
| Áo 79800 | 120, 156, 60 × 68 | 70, 88 | 433, 278 | 30 × 34 |
| Kiếm 89900 | 880, 70, 128 × 48 | 24, 114 | 422, 291 | 64 × 24 |

Cả ba khớp đúng công thức x = A + 84 − (dx + rộng)/2, y = B + dy/2, không sai điểm nào. Vậy:
- **Cỡ ×0,5:** tấm nhân vật là bản ×2 (game lưu trong `files/dyncache2/offline-a2/`, giống từng byte với `games/Assets/GameAssets/characters`). Thân cao 158 điểm ảnh vẽ thành 79 đơn vị stage.
- **Lật ngang:** tham số `2` là lật ngang (`TRANS_MIRROR` của J2ME). Nhân vật quay sang phải, về phía khung form.
- **Điểm chân:** giữa đáy khung thân, ở (414 + 84 − 101/2; 234 + 164/2) = (447,5; 316). Tức 79,5 bên phải mép trái bệ đá và 9 đơn vị dưới mép trên bệ.
- Đồ mặc định khi ô trống: xem [Đồ mặc định](#đồ-mặc-định).

Bản Unity (`CharacterCreateSpec`): `FeetOffset` = (−166 + 79,5; 250 − 316), `CharacterZoom` = 0,5, `CharacterMirrored`. Toạ độ chỉ đo ở stage rộng 1068; ở màn tỉ lệ khác, Unity giữ khoảng cách so với bệ. [Đo ở 1068; tỉ lệ khác Chưa rõ]

## Chưa rõ

- Điểm đặt nhân vật trên bệ đá ở màn rộng khác 1068 (đã đo ở 1068: [Nền, bệ đá và nhân vật](#nền-bệ-đá-và-nhân-vật-commhsqda)).
- Công thức nối các mốc thành dải 256 ô ([Dải màu](#dải-màu)). Không ảnh hưởng màn tạo nhân vật: mọi màu trong bộ lựa chọn đã có dải đo từ game.
- Hiệu ứng vũ khí: `bodyHold` (`sqj.h`) dùng vào đâu; tỉ lệ `s11 / s10` khi vẽ trên bản đồ và trong trận (sao không theo tỉ lệ này, Unity đang lấy 1/`artScale`); chân dung HUD đã đọc: `sqci` đứng gắn `sqcc`, 4 lớp, không hiệu ứng ([Khung nhân vật](hud-windows.md#khung-nhân-vật-góc-trên-trái)); hộp thoại nào trong `sqbo`/`sqca`/`sqfa` là cửa sổ Bản thân; chưa so điểm ảnh với ảnh chụp (không dùng điện thoại); cài đặt `sqlr.l()` cho người khác nay nối ở `PlayerView` (`HudPrefs.OtherWeaponFx`, [Người chơi khác](map-players.md)).
- Điều kiện vẽ `iconfocus`, cách `sqg.a` đặt nét chữ theo y (bù `TextRaise` của Unity), shader msdf có nhân lệch bóng với tỉ lệ phông không, game dùng `kind` (`sqbm.f`) vào việc gì.
- Hệ số phóng khi vẽ nhân vật trên bản đồ và trong trận. Ở màn tạo nhân vật là ×0,5 vì tấm là bản ×2; trên bản đồ có lẽ cũng vậy nhưng chưa đo.
- Tên và thời gian của động tác 2–9.
- Đội mũ có vẽ tóc hay đồ sự kiện che đầu thì lớp tóc (và mặt) có bị ẩn không.
- Tên và thứ tự đầy đủ của các lựa chọn ngoại hình. 80 byte đầu của `s2c/8` xác nhận tóc nam 50100 tên “Ngố” và màu mặc định “Đen” có mã 100. Ghi chép ngày 20/11 có tên “Khôi Ngô”, chưa xác định được mã tấm. [Giải từng byte và đối chiếu các lựa chọn](character-creation-options.md)
- Cánh và thú cưng: xem [Còn mở (thú cưng)](#thú-cưng-còn-mở); cánh trong trận dùng động tác nào.
