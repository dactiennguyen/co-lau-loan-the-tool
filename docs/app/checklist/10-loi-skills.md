# Checklist 10: kỹ năng Lôi 2000–2008 (so từng tick với binary)

Đọc 01/12. Người dùng chơi thấy kỹ năng Lôi "trông sai". Vùng này so **từng tick** hình mà game vẽ với hình remake vẽ, cho
2000–2008: tư thế niệm, quả cầu, hiệu ứng, phản ứng bên bị đánh, âm, vụ nổ phụ `sqke`, vết chém.

## Cách làm

**Phía game (binary 1.1.2, `captures/apk-1.1.2-vc9/lib/libgdx-flashds.so`).** Mọi số dưới đây lấy từ giả lập unicorn chạy chính
mã arm64 của game, không đoán. Script nằm ở `scratchpad/loi/` (`H.py`, `A74.py`, `FX.py`, `LOW.py`).

- Bộ giả lập chung (`.claude/skills/mock-ui/scripts/jni/emu/`) được vá thêm trong `H.py`:
  - hook `bastore`, `baload`, `create_array_value`, `Math.round/abs/max/min`;
  - đối số thứ 9 trở đi đặt lên ngăn xếp, cả khi gọi lồng qua JNI (trước đây bị ghi vào `x8, x9…`, sai hết đối số của
    `sql.a(…8 int)`);
  - gọi `CallNonvirtual` (lệnh `super.a_(…)`) chạy đúng lớp cha, không quay lại lớp con;
  - trường trùng tên giữa các lớp cha/con (`a, b, c, d` của `sqc`/`sqfa`/`sqke`) giữ riêng theo lớp;
  - báo `UNRESOLVED` khi một phương thức không tìm được mã. Các phương thức có chữ ký trùng kiểu (`a(Z)` / `a(I)`, `sqmx.b(I)`) gọi
    thẳng theo địa chỉ.
- **`sqmx.a74`** (0x1466a4c) chạy nguyên hàm cho từng mã, với:
  - bàn 1068×500, u = 48, bàn (342, 93, 384, 384), `sqmx.o` = 48/42;
  - **`sqmx.m` = 48**: `sqmx.w()` 0x13e7b30 gán `m = u` (giả lập `tw.py`), không phải 42 như jadx;
  - viên `sqck` đặt đúng như `sqbl.a4` (0x8092b0, giả lập `t_bl.py`): `A = sqbl.A + 42·cột`, và `sqbl.A` = mép bàn + 21
    (`sqbl.a_` 0x807a88, `t_bl2.py`), tức **tâm ô** trong toạ độ lưới;
  - hộp người chơi (232, 339, 84, 81) ở chỗ 2, Gà Điên (743, 349, 117, 71) ở chỗ 5 (battle-fighters.md), tỉ lệ nhân vật 1.
  - Ghi lại mọi lời gọi `a75`, `a76`, `sqny.a(xs, ys)`, `sqod.e[i].a_`, phản ứng `sqmx.c/a`, biểu tượng `a69`, kiếm `k72`.
- **Lớp hiệu ứng** (`sqny`, `sqnz`, `sqoa`, `sqob`, `sqoc`, `sqod`, `sqef` + `sqke`, `sqei`, `sqop`) được dựng như hàm dựng Java,
  rồi gọi `sqc.a(x1…trễ)`, `sqc.a(mã)` như `a75`. Mỗi tick chạy `sqfa.a_()` (0xc31af4, chính là lời `a_()` của `sqmx.A38`), rồi
  vẽ bằng `sqfk.a(sql)` (0xc630d8; `sqod.a(sql)` 0x170c440). Mỗi lần vẽ được ghi ở hai tầng:
  - tầng tấm: `sqdx.a(sql, động tác, bước, x, y, lật, neo)` và `sqdx.b(sql, khung, x, y, lật, neo, cắt)`;
  - tầng ảnh: `sql.a(sqp, sx, sy, w, h, phép, x, y, neo)`, `sqdr.a(sql, tex, …)`.
- **Xuống tận `SpriteBatch.draw`** (`LOW.py`), để chốt cách tính hộp:
  - `sql.a52` 0x258b21c, `sqdr.a8` 0xacfbbc cho mảnh sét 2000;
  - `sqdx.b12` 0xb165b8 cho khung 2004;
  - `sqdx.a9` 0xb1053c cho cách ghép tấm, so với `FxView`: lệch ≤ 0,5 ở 2007 và 2006.
- Đầu vào `s2c/20` thật lấy từ `app/cllt.db` (đọc chỉ đọc):
  - 2000: j = (7,2) (2,7) (3,5) (1,7), trận 22 seq 7;
  - 2006: k = (1,0), j = cả hàng 1, trận 43 seq 12.
  - 2004, 2007, 2008 không có trong cơ sở dữ liệu, nên dùng danh sách tự chọn (ghi ở từng mục). Số ngẫu nhiên đặt cố định và
    cấp cùng một chuỗi cho cả hai phía.

**Phía remake (main HEAD).**
- `scratchpad/loi/rm.py` chép từng dòng `SkillScript.Plan`, `SkillEffect` (Projectile/Shock/Bolt/Pillar), `ChainClock`,
  `OrbSwarm`, `SwordEffect`, `EffectsLayer.Explode` sang Python, rồi xuất cùng dạng danh sách vẽ.
- Ảnh Unity thật: `CLLT_MOCK_PROJECT=scratchpad/unity-loi/games mock.sh scratchpad/loi/mock "skill:2000:6,…"`. Cả 13 khung
  chụp được, nằm ở `scratchpad/loi/mock/`.
- So sánh: `cmp.py`, `c2000.py` … `c2008.py`. Ảnh đặt cạnh nhau (dựng từ tấm thật, cùng danh sách vẽ):
  `/private/tmp/claude-501/-Volumes-D-TEST-co-lau-loan-the/a04ef832-2964-4a3d-a038-5e71e25d7b2b/scratchpad/loi/img/`
  (`2000_T29.png`, `2004_T01/T04/T05/T06.png`, `2004s1_T04.png`, `2006row_T20.png`, `2007_T22.png`).

**Quy ước tick.**
- Remake tạo hiệu ứng trong `Flow.Tick` và chạy `Skills.Step` ngay trong cùng `Step` (`BattleController.Step`), nên lần vẽ đầu
  là trạng thái sau 1 bước. Dưới đây "T k" = trạng thái sau k lần cập nhật, ở cả hai phía.
- Game có cập nhật hiệu ứng ngay trong tick tạo: có, như remake (mục G0, sửa sau bước 3). Hai phía đếm tick giống nhau.

Ký hiệu file: `SS` = `Core/Battle/Presentation/SkillScript.cs`, `SSS` = `Core/Battle/Presentation/SkillScriptSpec.cs`, `SFS` = `Core/Battle/Presentation/SkillFxSpec.cs`,
`SE` = `Runtime/UI/Screens/Battle/SkillEffect.cs`, `SEM` = `SkillEffect.More.cs`, `CE` = `ChainEffect.cs`,
`LI` = `LegacyImages.cs`, `SW` = `SwordEffect.cs` (đường dẫn dưới `games/Assets/Games/`).

## Chung

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| G0 | Tick đầu tiên của hiệu ứng mới | cập nhật ngay trong tick tạo (`BattleController.Step`: `Flow.Tick` rồi `_view.Step`) | một khung `sqmb.e_` (0x1308dcc) chạy `sqnc.a()` rồi mới `sqmx.j()` (giả lập `g0b.py`). `sqnc.a()` gọi `this.w()` (0x155f1a8) → `a45` → `d(I)` → `a46` (0x1528340) → `a74`, nên hiệu ứng được tạo trước `sqmx.j()` → `A()` (cập nhật) trong cùng khung. Lần vẽ đầu luôn thấy trạng thái sau 1 lần cập nhật, như remake | 0x1308dcc, 0x14ce8fc, 0x1532854 | giả lập `e_`, `w69`, `a46` | ✅ (sửa sau bước 3) |
| G1 | Mỗi lần cập nhật | `Play(n)` rồi `return` thì **không** tăng `_tick` (`SE:141–142`, `SEM:85–86, 94–95, 105–106`) | `sqfa.a_()` chạy `b_()` **rồi** `o++` trong cùng lần. Khi `b_()` đổi động tác (`o = 0`), lần vẽ ngay sau thấy `o = 1` | 0xc31af4 | giả lập (2003, 2006, 2007) | ❌ ô hình chậm 1 tick sau mỗi lần đổi động tác |
| G2 | Ô bàn trong `a74` | `ColX(c)` = góc trên-trái ô (`SS:77`), hệ số `Open.BoardFactor = 1` (`SSS:60`) | `X(c)` = `sqmx.b(viên.A)` = `342 + round((21 + 42c)·o)` = **tâm ô trên màn** (`o.sqb.a` 0x1c9ecf4); toạ độ ô đưa vào `a79(…, o)` | 0x13e939c, 0x13e9cb4, 0x1496594 | giả lập `a74` | ❌ (xem 2000, 2006, 2007, 2008) |
| G3 | Nửa ô `sqmx.x()` | `Half = round(21·Zoom)` = 24 (`SS:79`) | `m >> 1`, `m = u` = 48 → **24** | `sqmx.w` 0x13e7b30 | giả lập | ✅ (tài liệu cũ ghi 21 là sai) |
| G4 | Ghép tấm `sqdx.a` so với `FxView` | hộp động tác + neo, mảnh ở `(dx, dy)/4`, lật trong hộp | như remake, lệch ≤ 0,5 (`w/2` nguyên) | 0xb1053c | LOW (2006, 2007) | ✅ |
| G5 | Âm khi dùng | `SkillScript.CastSound`: `skill_cast_lightning` cho 2xxx | `sqfp.c(2000…2008)` = `skill_cast_lightning`. Không lớp hiệu ứng Lôi nào gọi `sqnj`/`sqfp` (đã trace mọi hàm của 9 lớp) | 0xc7bdf4 | giả lập + trace | ✅ |
| G6 | Tư thế niệm, quả cầu 9210 | `FighterView.Cast` → `Motion.Cast` | `sqa.b(Z)` trước `a74` | 0x15322a8 | checklist 04 (B12/B13/H8, đã sửa) | ✅ (không đo lại) |

## 2000 Xích Lôi Công (`sqny`)

Đầu vào: bên 0 dùng, j = (7,2) (2,7) (3,5) (1,7) (cllt.db), n = 5.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 2000-1 | `a75` | `Chain(…)` đời `15 + 5n` = 40, tỉ lệ `Zoom`, điểm xoay `(Tx, Ty)` (`SS:290–294`) | `a75(0, 2000, 801, 384, 801, 384, 40)`, `a76(o, 801, 384)` | 0x148c0d0, 0x148c47c | giả lập `a74` | ✅ |
| 2000-2 | **Điểm sét (I31)** | `xs = Toward(ColX(c), tx, 1)` = góc ô: (438,429) (678,189) (582,237) (678,141) (`SS:285–286`), rồi phóng `Zoom` quanh `(Tx, Ty)` → trên màn (386,435) (660,161) (551,216) (660,106) | `xs = a79(sqmx.b(A), Tx, o)` = (504,444) (714,234) (630,276) (714,192). Phóng `o` → trên màn **đúng tâm ô** (462,453) (702,213) (606,261) (702,165) | 0x1484494, 0x1484970 | giả lập `a74` + `sqny` | ❌ lệch tới 75 đơn vị (ảnh `2000_T29.png`) |
| 2000-3 | Điểm cuối | `(Tx, Ty)` | `(801, 384)` | 0x1488f10 | giả lập | ✅ |
| 2000-4 | Phản ứng | `Struck(40, 34)` | `sqmx.c(1, 40, 34)` | 0x14863f8 | giả lập | ✅ |
| 2000-5 | Hiện thêm điểm | `Wait = 5`, hiện điểm 2 ở T6, điểm 3 ở T12 | `u = 5`: T6, T12, T18, T24 | 0x16d1a0c | giả lập | ✅ |
| 2000-6 | Tắt | `Life` 40 → tắt ở T40 | `t` 40 → `F = 0` ở T40, vẽ cuối T39 | 0x16d356c | giả lập | ✅ |
| 2000-7 | Nhấp nháy | `Phase`: T1 = 1, đổi mỗi 2 tick | `v`: T1 = 1, rồi 1,0,0,1,1… | 0x16d32ec | giả lập | ✅ |
| 2000-8 | Ô hình tia lửa (2000099 động tác 0) | `ShowTick(0, _clock.Tick)` = ô `[k mod 4]` (`CE:46`) | `o` bắt đầu −1: ô `[(k−1) mod 4]` | 0x16d3c7c | giả lập | ❌ sớm 1 tick (T2: remake bước 1, game bước 0) |
| 2000-9 | Tia lửa: neo, lật, thứ tự | neo 3, không lật, vẽ trước đoạn sét | neo `E = 3`, `h = 0`; mọi tia lửa trước, rồi đoạn sét | 0x16d3c7c | giả lập | ✅ |
| 2000-10 | Mảnh chéo phải-xuống / trái-lên | `2000002`, vùng `(v·27, 0, 27, 27)`, neo 20 | `sqdr.a(sql, tex, …, 20)` → `sql.b(…, phép 0, neo 0)`: góc trên-trái | 0xacfbbc | LOW | ✅ |
| 2000-11 | Mảnh chéo gương | phép 2, neo 20 | hộp (420…447, 228…255), `scaleX −1` | 0x258b21c | LOW | ✅ |
| 2000-12 | Mảnh ngang | `2000003` neo 6 (`top = y − 6,5`) | `top = y − 6` (`13 >> 1`) | 0x258b21c | LOW | ✅ (0,5) |
| 2000-13 | **Mảnh dọc (phép 5, neo 17)** | `LI:40–50`: neo theo hộp đã xoay 13×27 → trái = `x − 6,5` | `sql.a47`: neo theo `w, h` **chưa xoay**, `x += w`, xoay −90 → hộp thấy được trái = `x − (27 >> 1) + 27 − 13 = x + 1`, phải `x + 14`, trên `y`, dưới `y + 27`. Ví dụ (420, 228) → x 421…434 | 0x258b21c → `sql.a47` 0x25886d0 | LOW (`SpriteBatch.draw(…, 434, −241, 0, 13, 27, 13, 1, 1, −90)`) | ❌ lệch +7,5 ngang |
| 2000-14 | Bước 28, kẹp, 8 hướng | `SkillChain.Walk` | khớp từng mảnh khi cùng điểm | 0x16d5278 | giả lập (điểm 0→1) | ✅ |

Tóm tắt từng tick (T1–T40): T1–T39 có hình ở cả hai phía. Mọi tick đều ❌ vì điểm sai (2000-2). Ô tia lửa lệch 1 tick ở các tick
chẵn của chu kỳ (T2, T4, T6…). Số mảnh: game 26, remake 31 ở T29.

## 2001 Kim Cang Hộ Thể, 2002 Lôi Thần Nhập Thể (biểu tượng `sqop`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 2001-1 | `a74` | `Icons` 2001 → loại 0, 2002 → loại 2, bên dùng, `Up` | `a69(0, 0, 1, 1)`, `a69(0, 2, 1, 1)`; không hiệu ứng | 0x14712ec, 0x14714ec | giả lập `a74` | ✅ |
| 2001-2 | Chờ hiện | `Wait = 8` → hiện T8 | `e = 8` → vẽ từ T8 | 0x1723dfc | giả lập `sqop` | ✅ |
| 2001-3 | Nhấp nhô | `Bob` +1 mỗi 4 tick, về 0 sau 7 | T12 `c = 1` … T36 `c = 7`, T37 `c = 0`; `y + c/2` | 0x1722700 | giả lập | ✅ |
| 2001-4 | Động tác, bước, neo | `Show(type, 0, …, TopLeft)` | `sqdx.a(9216, f, 0, x, y, 0, 0)` | 0x1723360 | giả lập | ✅ |
| 2001-5 | Xếp hàng trên đầu | `BuffRow.Place` | theo `sqmx.a40` 0x141b328 (checklist 04) | 0x141c72c | không giả lập lại | ✅ (04) |
| 2001-6 | Âm | `skill_cast_lightning` | như G5 | | | ✅ |

## 2003 Lôi Tiễn Công (`sqnz` ⊂ `sqnr`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 2003-1 | `a75` bên 0 | (621,204) → (801,384), trễ 10, `sT` | `a75(0, 2003, 621, 204, 801, 384, 10)`, `a76(1, 801, 384)` | 0x147a058 | giả lập | ✅ |
| 2003-2 | `a75` bên 1 | (454,199) → (274,379) | như remake | 0x147a058 | giả lập | ✅ |
| 2003-3 | Trễ, bay | ẩn T1–T9, bay T10–T19 (18/tick), lật 2, neo 33 | như remake | 0x16ad220 | giả lập | ✅ |
| 2003-4 | Nổ | `Play(1); return` → ô `[0]` ở T20, `[1]` ở T21 (`SE:141–142`) | T20 `o = 1` (ô `[1]`), T27 `o = 8`, tắt T28 | 0x16ad220, 0xc31af4 | giả lập | ❌ T21, T23, T25 chậm một ô; remake còn vẽ T28 |
| 2003-5 | Phản ứng | (36, 26) | `sqmx.c(1, 36, 26)` | 0x147e59c | giả lập | ✅ |

## 2004 Chấn Lôi Ma Công (`sqoa`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 2004-1 | `a75` bên 0 / bên 1 | (316,385) → (861,390) / (743,390) → (214,385), `sT` | như remake | 0x1488ae0 | giả lập `a74` | ✅ |
| 2004-2 | Trễ | `_delay = 0` (`SEM:23`) | `sqoa.a` không đọc trễ, `o = −1` | 0x16dd908 | giả lập | ✅ |
| 2004-3 | Nhịp | T1–T9, tắt T10 | T1–T9 (`o` 0…8), `F = 0` ở T10 | 0x16dfa54 | giả lập | ✅ |
| 2004-4 | **Bước 0, 1: chỗ vẽ** | vẽ bước của tấm trong hộp 110×110 neo 6 (`SEM:25`): khung 0 y 329…384 | `sqoa.a5` vẽ **một khung** bằng `sqdx.b(sql, khung, A, B, h, 6\|10, 0)`, neo theo cỡ của chính khung: khung 0 y 357,5…412,5, khung 1 y 342,5…427,5 | 0x16e0f00, `sqdx.b12` 0xb165b8 | giả lập + LOW | ❌ cao hơn 28–29 đơn vị (ảnh `2004_T01.png`) |
| 2004-5 | **Bước 2: tia (I40)** | `Open.ShockBoltAsSheet = true` (`SFS:53`): ba mảnh cố định, đuôi ở x 452…550 | `a7` dựng `N = [4,3,2,86,50,52,98,3,2]`. `a8` vẽ đầu khung 4 tại `(A, B)`, các khúc khung 3 (rộng 52, bước 50) tại y `B + 3`, khúc cuối cắt ngắn, đuôi khung 2 (rộng 98) tại y `B + 2`, **đuôi chạm `H[o]`**. Bên 0, T6–T9: đầu 316…404, 8 khúc 402…765, đuôi 763…861 | 0x16e52cc, 0x16ea970 | giả lập + LOW | ❌ tia không kéo tới đối thủ, thấp hơn 28 (ảnh `2004_T06.png`) |
| 2004-6 | Đích `H[o]` theo tick | không có | `H = [0,0,0,0, x1 + (x2 − x1)/3, x2…]`. T4 (`o = 3`): `H = 0`, độ dài = \|0 − A\| (bên 0 tới x 632, bên 1 tới x **0**). T5: 1/3 đường (đuôi sát đầu, x 402…500). T6–T9: tới `x2` | 0x16dd908, 0x16ea970 | giả lập | ❌ (ảnh `2004_T04.png`, `2004s1_T04.png`, `2004_T05.png`) |
| 2004-7 | Lật, neo | bên 0: không lật, neo 6; bên 1: lật, neo 10 | như remake | 0x16dd908 | giả lập | ✅ |
| 2004-8 | Thứ tự mảnh | đuôi, khúc, đầu (thứ tự bước tấm) | đầu trước, khúc, đuôi sau cùng (nằm trên) | 0x16ea970 | giả lập | ❌ (nhỏ) |
| 2004-9 | Phản ứng | (20, 10) | `sqmx.c(t, 20, 10)` | 0x148987c | giả lập | ✅ |
| 2004-10 | **Đầu lâu (I42)** | không bao giờ hiện (`SSS:61` `ShockSkullWithoutState = false`); `MoveResult` không có trường này (`Core/Battle/Rules/BattleModels.cs:72–89`) | `a69(t, 1, 0, 0)` khi `sqjr.a(t,0).i()` = `sqce.g > 0`. Người gọi `sqce.e(I)` duy nhất: `sqnc.a46` (bộ xử lý `s2c/20`) ở 0x1531148, chỉ trong nhánh 2004 (bảng nhảy 0x5c859c → 0x152c6d0), ngay trước `a74`: `sqjr.a(bên bị đánh, 0).e(sqnc.P)`. `P = t + 1` (`a45` 0x1527a40), `t` = `sqsz.t` = số đọc thứ 4 của `s2c/20` (sau số đầu, số long, mã kỹ năng; `sqpv.L52` 0x18cd130). Vậy đầu lâu hiện khi `t ≥ 0` | 0x148c638, 0x1531148, 0x1527a40, 0x18cd130 | giả lập `a46.py`, `a45.py`, `w69.py`, `l52.py` | ❌ (sửa sau bước 3) |

## 2005 Huyết Lôi Loạn Trảm (`sqef` + `sqke(1)` + `sqei`)

Đầu vào: bên 0 dùng; tâm hộp đối thủ (801, 384).

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 2005-1 | `a74` | `Sword`, `Struck(34)` trễ 10, lao tới | `sqmx.k(0)` | 0x1471884 | giả lập `a74` | ✅ |
| 2005-2 | Đòn trúng | trễ 10, `Rush` | `sqmx.a(1, 34, 24, true)` ở T10 | 0xb8ffac | giả lập `sqef` | ✅ |
| 2005-3 | Chỗ 6 vụ nổ | `x ± 10 + R % 5`, `y + 30 − 25k + R' % 10`, cùng thứ tự lấy số | (793,411) (814,405) (792,395) (808,388) (795,368) (813,373) với R cố định | 0xb8b260 | giả lập | ✅ |
| 2005-4 | **Lúc nổ** | `Explode(…, HitDelay + Wait + rand(6))` = 35…40 (`SW:33`), ô `[0]` ở bước trễ | `sqke` chạy **mỗi tick từ lúc dùng** (`sqef.a_` 0xb8ec8c gọi `a_()` của 6 con bất kể `c`): chờ `25 + rand(6)`, hiện ở T(chờ) với ô `[1]`, 8 lần vẽ | 0xb8ec8c, 0x104634c | giả lập (T25…T37) | ❌ trễ 10 tick |
| 2005-5 | Tấm, neo nổ | 9202 động tác 1, neo 3 | `sqdx.a(9202, 1, …, 0, 3)` | 0x104634c | giả lập | ✅ |
| 2005-6 | Vết chém: ảnh, chỗ | 1003004, (227, 412) với khung 0 | `sqdr.a(tex 1003004, 0,0,95,11, 227, 412, 0)`: phép 0, góc trên-trái | 0xb91a5c → `sqfa.a_` | giả lập `sqei` | ✅ (không có phép 5) |
| 2005-7 | Vết chém: nhịp | `_tick` từ 0, ô `[k]`, 8 lần vẽ (`SW:40–45, 52`) | `o = −1`: T1 ô `[0]` … T9 ô `[8]`, 9 lần vẽ, tắt T10 | 0xb915d4, 0xb91a5c | giả lập | ❌ sớm 1 tick, thiếu 1 khung |

## 2006 Bách Lôi Uy Vũ (`sqob`)

Đầu vào: bên 0, k = (1,0) (cllt.db), `rand(150)` = 100, 37, 120, 90.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 2006-1 | Tia đầu | (174,383) → (801,383), trễ 6, `sT`, xoay (174,383) | như remake | 0x14870f0, 0x1488ca4 | giả lập `a74` | ✅ |
| 2006-2 | **Tia hàng: y** | `RowY(r)` = 141 = đỉnh hàng (`SS:311`) | `sqmx.c(viên(r,0).B)` = **165 = tâm hàng**; bên 1 hàng 4: 309 | 0x148a7d8 | giả lập `a74` | ❌ cao hơn 24 |
| 2006-3 | **Tia hàng: đích** | `Toward(far, x, 1)` = 782, phóng `Zoom` → tới x 854,6 trên màn (`SS:312`) | `a79(782, 274, o)` = 719 → trên màn 782,6; bên 1: `a79(230, 738, o)` = 294 | 0x148a7d8 | giả lập | ❌ bay quá 72 đơn vị (ảnh `2006row_T20.png`) |
| 2006-4 | Tia hàng: x đầu, ±40 khi lẻ | `start ± 40` | như remake | 0x148a7d8 | giả lập | ✅ |
| 2006-5 | 3 tia đuôi | y 343/363/383, đích 782, `sC` | như remake | 0x148b984 | giả lập | ✅ |
| 2006-6 | Lệch ±54, tốc độ `min(30, Δ/6)`, lật, neo | 228 / 784, 30, neo 10 / lật + 6 | như remake | 0x16f3aa8 | giả lập | ✅ |
| 2006-7 | Chờ, bay, nổ | đổi động tác không tăng `_tick` (`SEM:85–86, 94–95`) | T6 `o = 1`, bay từ T7; tới nơi `o = 1`; tắt (tia đầu) T32 | 0x16f5508 | giả lập | ❌ T7, T9, T27, T29 chậm một ô; remake còn vẽ T32 |
| 2006-8 | Phản ứng | (16, 10) | `sqmx.c(1, 16, 10)` | 0x1489440 | giả lập | ✅ |

## 2007 Thiên Lôi Oanh Kích (`sqoc`)

Đầu vào tự chọn: k = (2,2), (5,4); `rand(10)` = 3, 8. Thêm ba bộ để chốt `M`.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 2007-1 | **Cột trên ô: chỗ** | `(ColX(c+1), RowY(h+1) − half)` = (486, 213), (582, 357) (`SS:228`) | `(sqmx.b(viên(h,c+1).A), sqmx.c(viên(h+1,c).B) − sqmx.x())` = **(510, 237)**, (606, 381) | 0x1472b90 | giả lập `a74` (m = 48) | ❌ lệch (−24, −24) (ảnh `2007_T22.png`) |
| 2007-2 | Trễ cột ô | `15 + 2i + rand(10)` | 18, 25 | 0x1472b90 | giả lập | ✅ |
| 2007-3 | **`M` (cột thân, phản ứng)** | `most = max(10, max trễ)` gồm cả `2i` (`SS:231`) | `M = max(10, 15 + max_i rand_i)`, không có `2i`: rand (3,8) → 23; (0,9) → 24; (9,0,0) → 24; (0,0,0,0) → 15 | 0x147bba0, 0x1483964 | giả lập (4 bộ, `m2007.py`) | ❌ (ví dụ trễ thân 10 thay vì 8, phản ứng (25,19) thay vì (23,17)) |
| 2007-4 | Cột thân (e4a371c) | `(Tx, E(foot − 10))`, `a76(sT)`, trễ `most − 15` (`SS:233–234`) | `a75(2007, 801, 410, 801, 0, M − 15)`, `a76(1, 801, 410)`; không có k: trễ −5, phản ứng (10, 4) | 0x147bba0, 0x147edc8 | giả lập | ✅ chỗ, ❌ trễ (theo 2007-3) |
| 2007-5 | Phản ứng (e4a371c) | `Struck(most, most − 6)` | `sqmx.c(1, M, M − 6)` | 0x1483964 | giả lập | ❌ theo 2007-3 |
| 2007-6 | Nhịp cột | có trễ: hiện từ T(trễ) ô `[0]`, 13 lần vẽ. Không trễ: T1 ô `[1]`, 12 lần (`SEM:41, 103–106`) | có trễ: T(trễ) `o = 1`, 12 lần (T18–T29). Không trễ: `o = −1` → T1 ô `[0]`, 13 lần | 0x16fdb20, 0x16fb900 | giả lập | ❌ lệch 1 tick, thừa/thiếu 1 khung |
| 2007-7 | Neo, lật, tỉ lệ | neo 33, không lật, `Zoom` / `sT` | như remake | 0x16fb900 | giả lập | ✅ |

## 2008 Liên Hoàn Lôi Cầu (`sqod`)

Đầu vào tự chọn: j = (7,2) (2,7) (3,5) (1,7); số ngẫu nhiên 100, −37, 5, 250, 77, 3, −1000, 12, 9, 61, −59, 0.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 2008-1 | `a75` | `(0, 0) → (Tx, Ty)`, trễ 0, `sT` | `a75(0, 2008, 0, 0, 801, 384, 0)`, `a76(1, 801, 384)` | 0x147a5b4 | giả lập | ✅ |
| 2008-2 | **Chỗ cầu đầu** | `Toward(ColX(c), tx, sT)` = góc ô (438,429)… (`SS:245–246`) | `a79(sqmx.b(A), Tx, sT)` = **tâm ô** (462,453) (702,213) (606,261) (702,165) | 0x1488210 | giả lập | ❌ lệch (−24, −24); vì thế tốc độ và tick tới nơi cũng khác |
| 2008-3 | Tụ, bay, nổ | tụ 5 tick, bay `7 + rand(10)`, đích `± R % 60`, thứ tự lấy số | T1–T5 động tác 1 ô 0,0,1,2,2; T6 động tác 2; bay từ T7; tới nơi động tác 3, 4 lần vẽ; tắt khi hết cầu | 0x1705818 | giả lập | ✅ (cùng chỗ đầu thì khớp từng tick) |
| 2008-4 | Phản ứng (e4a371c) | `{2008, 32, 22}` | `sqmx.a(1, 32, 22, false)` | 0x1488ea8 | giả lập | ✅ |

## Tóm tắt từng tick

| Kỹ năng | Tick có hình (game / remake) | Lệch |
|---|---|---|
| 2000 | T1–T39 / T1–T39 | chỗ mọi điểm (≤ 75), mảnh dọc +7,5, ô tia lửa sớm 1 |
| 2003 | T10–T27 / T10–T28 | T21, T23, T25 ô chậm 1; T28 thừa |
| 2004 | T1–T9 / T1–T9 | mọi tick cao hơn 28–29; T4–T9 hình tia khác hẳn |
| 2005 | nổ T25–T37 / T35–T48; chém T1–T9 / T1–T8 | nổ trễ 10; chém lệch 1 |
| 2006 | tia đầu T6–T31 / T6–T32; tia hàng T6–T25 / T6–T28 | ô chậm 1; tia hàng sai y và đích |
| 2007 | cột ô T18–T29 / T18–T30; thân T8–T19 / T10–T22 | chỗ (−24, −24), `M`, nhịp ±1 |
| 2008 | T1–T27 / T1–T27 | chỗ cầu đầu (−24, −24) |
| 2001, 2002 | từ T8 / từ T8 | không |

## Đếm

- ✅ 45 (2007-4 tính ❌ vì trễ sai)
- ❌ 21: G1, G2, 2000-2, 2000-8, 2000-13, 2003-4, 2004-4, 2004-5, 2004-6, 2004-8, 2005-4, 2005-7, 2006-2, 2006-3, 2006-7, 2007-1,
  2007-3, 2007-4 (trễ), 2007-5, 2007-6, 2008-2
- ❓ 2: G0, 2004-10. Sau bước 3: G0 → ✅, 2004-10 → ❌ (xem "Đối chiếu Codex (bước 3)").

## ❌ và cách sửa

1. **G2 + 2000-2 (I31)** `SS:285–286` → `xs[i] = Toward(s.ColX(c) + s.Half, tx, s.Zoom)`, `ys[i] = Toward(s.RowY(r) + s.Half, ty, s.Zoom)`.
   - Đúng hơn nữa thì tâm ô = `BoardX + Round((Half + Cell·c)·Zoom)`, như `sqmx.b` (0x13e939c → `o.sqb.a` 0x1c9ecf4); ở u = 48
     hai cách cho cùng số.
   - Hệ số `a79` là `o` (0x1484494). `SSS:60` `Open.BoardFactor` bỏ đi, dùng `s.Zoom`.
2. **2000-13** `LI:40–50` (phép 5) → neo theo `w, h` chưa xoay rồi `left += w − h`:
   `(l, t) = TopLeft(x, y, region.width, region.height, anchor)`. Hộp thấy được là `(l + w − h, t, h, w)`, tức tâm
   `(l + w − h/2, t + w/2)`. Nguồn: `sql.a47` 0x25886d0, LOW: `draw(…, 434, −241, 0, 13, 27, 13, 1, 1, −90)` cho (420, 228)
   neo 17. Vết chém **không** bị ảnh hưởng (phép 0, 2005-6).
3. **2000-8** `CE:46` → `ShowTick(0, _clock.Tick − 1, …)` (`o` bắt đầu −1, 0x16d3c7c).
4. **G1 / 2003-4 / 2006-7 / 2007-6**: sau `Play(n)` trong `Step` vẫn tăng `_tick`, như `sqfa.a_` 0xc31af4.
   - `SE:141–142` (Projectile tới nơi): bỏ `return`.
   - `SEM:85–86`, `94–95`, `105–106` (Bolt, Pillar): `return true` thay `return false`.
   - Pillar không trễ: `SEM:41` thêm `_tick = −1` khi `_delay <= 0` (`sqoc.a` 0x16fb900, như Shock).
5. **2004-4/5/6/8 (I40)** `SFS:53` `ShockBoltAsSheet` → bỏ, dựng như `sqoa.a5/a7/a8` (0x16e0f00, 0x16e52cc, 0x16ea970):
   - **Bước 0, 1:** một khung (0 hoặc 1) tại `(A, B)`, neo 6 (bên 0) hoặc 10 có lật (bên 1), theo cỡ của chính khung, không dùng
     hộp 110×110.
   - **Bước 2:** `N = [4,3,2,86,50,52,98,3,2]`, `d = |H[o] − A|`. Theo chiều bay vẽ:
     - đầu: khung 4 tại `(A, B)`;
     - đuôi: khung 2 tại `A ± max(86, d − 98)`, y `B + 2`;
     - khúc: khung 3 rộng 52 tại `A ± (86 + 50i)`, y `B + 3`; khúc cuối cắt còn `đuôi − x + 2`.
   - Thứ tự vẽ: đầu, khúc, đuôi.
   - `H = [0,0,0,0, A + (x2 − A)/3, x2, x2, x2, x2, x2]`, chỉ số = `o` = tick − 1. Riêng tick có `o = 3` (T4) tia dài `|0 − A|`
     (bên 1 chạm x = 0): game làm vậy thật.
6. **2005-4** `SW:33` → trễ nổ = `W.Wait + rng.Next(W.WaitRandom)` (bỏ `HitDelay`), vì `sqef.a_` 0xb8ec8c chạy `sqke` từ lúc
   dùng. Game hiện ô `[1]` ngay khi hết chờ; `EffectsLayer.Explode` hiện ô `[0]` trước một tick. Muốn khớp tuyệt đối thì trễ
   −1 và bỏ ô `[0]` (dùng chung với 1004/1005).
7. **2005-7** `SW` → `_tick` bắt đầu −1 (khung `[max(tick, 0)]`), `Step` giữ điều kiện `_tick >= 8`: vẽ T1…T9 như
   `sqei.b()` 0xb915d4 / `b_` 0xb91a5c.
8. **2006-2** `SS:311` → `y = s.RowY(r) + s.Half` (tâm hàng, `sqmx.c` 0x13e9cb4).
9. **2006-3** `SS:312` → `Toward(far, x, s.Zoom)` (0x148a7d8).
10. **2007-1** `SS:228` → `x = s.ColX(c + 1) + s.Half`; `y = s.RowY(h + 1) + s.Half − (u >> 1)` (= `RowY(h + 1)` khi
    `Half = u/2`) (0x1472b90, `sqmx.x()` = `m >> 1`, `m = u` ở `sqmx.w` 0x13e7b30).
11. **2007-3/4/5** `SS:229–231` → `most = Math.Max(most, P.PillarDelayBase + r)` với `r = rand(10)`. Trễ của từng cột vẫn
    `15 + 2i + r` (0x147bba0, 0x1483964).
12. **2008-2** `SS:245–246` → `Toward(s.ColX(c) + s.Half, tx, sT)`, `Toward(s.RowY(r) + s.Half, ty, sT)` (0x1488210).

Tài liệu cũ cần sửa (không sửa ở lượt này):
- `battle-skills.md`:
  - `X(c)` là tâm ô trên màn (`sqmx.b`), không phải góc;
  - nửa ô = 24 (`m = u`);
  - `M` của 2007 không có `2i`;
  - nổ của kiếm ở tick 25–30 sau khi dùng, không phải 35–40;
  - `sqoa` không dùng trễ;
  - bước 2 của 2004 như mục 5.
- `checklist/04` I31 ✅ → ❌.

## ❓ và địa chỉ tiếp

| Mục | Đã thử | Tiếp |
|---|---|---|
| G0: game có cập nhật hiệu ứng ngay trong tick tạo không | `sqmx.j()` 0x13fe63c gọi `A()` 0x14051b8; `sqmb.e_` 0x1308dcc gọi `j()V` 0x130b4cc và `a()V` 0x130b4ec trên hai nhánh | Đọc nhánh ở 0x130b4a8…0x130b6e8 (receiver `[x21, 0x228]`, `[x26, 0x220]`); hoặc Frida đếm `sqfa.a_` của hiệu ứng mới giữa hai lần vẽ |
| 2004-10 (I42): khi nào `sqce.g > 0` | `sqce.i` 0x8d2c84 = `g > 0`; ghi ở `sqce.e(I)` 0x8d297c; giảm ở `sqce.s()` 0x8d8070 | Tìm nơi gọi `sqce.e(I)` (gói nào: các `s2c` đọc trạng thái unit, `sqpv`); rồi remake cần trường "giảm thủ còn mấy lượt" để hiện đầu lâu |

## Cần quay video

- 2004 trên máy:
  - tia có kéo từ tay tới đối thủ không (T6–T9);
  - khung T4 có loé một tia dài tới mép màn (bên 1) / gấp đôi khoảng cách (bên 0) không;
  - chiều cao tia so với ngực nhân vật.
- 2000: tia lửa có nằm đúng giữa các ô bị phá không; mảnh sét dọc lệch phải nửa ảnh.
- 2005: các vụ nổ sét đến khoảng 1 s sau khi dùng (25–30 tick), trước hay sau cảnh lao tới.
- 2006: tia hàng chạy giữa hàng và dừng ở mép phải bàn + 124.
- 2007: cột sét đứng giữa cột `c + 1`, đáy ở đỉnh hàng `h + 1`.
- Không có ảnh hay video kỹ năng Lôi nào trong `captures/` (chỉ có `battle-video-2026-11-30/` màn trận đứng yên). Ảnh đối chiếu
  hiện có là dựng lại từ danh sách vẽ của game (`scratchpad/loi/img/`) và khung Unity (`scratchpad/loi/mock/`).

## Đối chiếu Codex (bước 3)

Ngày 01/12. Codex (`gpt-6.1-terra`, xhigh) đọc mù: mỗi dòng chỉ có số thứ tự, tên trung tính và file:line của remake, không có
giá trị, địa chỉ hay kết luận của Claude. Codex không chạy được bộ giả lập trong sandbox, nên chỉ dùng r2, `jtrace` và jadx.
- Ba lượt rộng (`10-a` 2000–2002 + G, `10-b` 2003–2005, `10-c` 2006–2008) dừng sau 7–9 phút và để phần lớn dòng ❓.
- Ba lượt hẹp hỏi lại các dòng quan trọng: `10-d` (G1, G2, G3, 2000-2, 2000-8, 2000-13), `10-e` (2003-4, 2004-4/5/6/8, 2005-7,
  2007-6), `10-f` (2004-4/5/6, 2006-2, 2006-3, 2007-1, 2008-2).
- Đề và kết quả: `captures/evidence-loi/codex/` (`prompt-10*.md`, `10-*.md`). Script phân xử: `captures/evidence-loi/settle10/`.

Cột Codex ghi kết luận lượt sau cùng hỏi dòng đó. "❓ (khớp)" = Codex chưa chốt nhưng các số nó đọc được trùng với Claude.

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| G0 | ❓ | ❓ | ✅ (sửa sau bước 3). Giả lập `sqmb.e_` (`g0b.py`): `sqnc.a()` chạy trước `sqmx.j()`. `a74` chỉ được gọi từ `sqnc.a46` (0x1528340, chuỗi `(Lcom/mh/sqon;[B[B[B[BI)I`), đường đi `sqnc.a()` → `this.w()` → `a45` → `d(I)` → `a46` (giả lập `w69.py`, `a45.py`). Hiệu ứng mới được `A()` cập nhật trong cùng khung, như remake |
| G1 | ❌ | ❓ (khớp: `b_(I)` đặt `o = 0`, `sqfa.a_` tăng lên 1 trong cùng lần; Codex chỉ treo vì G0) | ❌. G0 đã chốt, nên lệch 1 ô sau mỗi lần đổi động tác là thật |
| G2 | ❌ | ❌ (tâm ô 462, 453; hệ số `a79` = 48/42) | ❌ |
| G3 | ✅ | `10-a` ❌ (`m = 42` theo jadx), `10-d` ✅ (24) | ✅. `sqmx.w()` gán `m = u()` (giả lập `tw2.py`: u 48 → m 48, u 50 → m 50); `sqmx.i()` (bố cục) gọi `w()` ở 0x13f973c. Lượt `10-a` bỏ sót `w()` |
| G4 | ✅ | ❓ | ✅ (giữ, LOW của Claude) |
| G5 | ✅ | ❓ | ✅. Thêm bằng chứng: `a46` gọi `sqfp.c(mã)` → `sqnj.a("skill_cast_lightning")` trước `a74` (`a46.py`) |
| G6 | ✅ | ❓ | ✅ (giữ) |
| 2000-1 | ✅ | ❓ | ✅ |
| 2000-2 | ❌ | ❌ (X 504, 714, 630, 714; Y 444, 234, 276, 192, như Claude) | ❌ |
| 2000-3 | ✅ | ❓ (khớp: điểm cuối (801, 384)) | ✅ |
| 2000-4 | ✅ | ❓ | ✅ |
| 2000-5 | ✅ | ✅ | ✅ |
| 2000-6 | ✅ | ❓ | ✅ |
| 2000-7 | ✅ | ✅ | ✅ |
| 2000-8 | ❌ | ❌ (`o` bắt đầu −1; game 0,0,1,1…, remake 0,1,1,0…) | ❌ |
| 2000-9 | ✅ | ❓ (khớp neo 3 và thứ tự) | ✅ |
| 2000-10 | ✅ | ❓ | ✅ |
| 2000-11 | ✅ | ❓ | ✅ |
| 2000-12 | ✅ | ❓ | ✅ |
| 2000-13 | ❌ hộp game x 421…434, y 228…255 | ❌ nhưng hộp game (400, 214, 13, 27), `draw(x 427, y 259, gốc (0, 27))` | ❌, **giữ số của Claude**. Chạy lại `t_low.py` (`sql.a52` 0x258b21c): `sql.a(II)(228, 13)` → `D − 241`; `sql.b(447, 27, 17)` → 434; `SpriteBatch.draw(434, D − 241, 0, 13, 27, 13, 1, 1, −90)` → hộp x 421…434, y 228…255. Đối số Codex nêu không khớp mã đã chạy |
| 2000-14 | ✅ | ❓ | ✅ |
| 2001-1 | ✅ | ✅ | ✅ |
| 2001-2 | ✅ | ✅ | ✅ |
| 2001-3 | ✅ | ❓ | ✅ |
| 2001-4 | ✅ | ❓ | ✅ |
| 2001-5 | ✅ | ❓ | ✅ |
| 2001-6 | ✅ | ❓ | ✅ |
| 2003-1 | ✅ | ❓ | ✅ |
| 2003-2 | ✅ | ❓ | ✅ |
| 2003-3 | ✅ | ❓ (khớp lật 2, neo 33) | ✅ |
| 2003-4 | ❌ | ❓ (khớp: bảng 0,0,1,1,2,2,3,3,3; game vẽ 0,1,1,2,2,3,3,3, 8 lần) | ❌. Codex chỉ ngại bảng của tấm nạp lúc chạy; Claude đã giả lập với tấm `2003099` thật (`r2003.py`: T20 `o = 1` … T27, tắt T28) |
| 2003-5 | ✅ | ❓ | ✅ |
| 2004-1 | ✅ | ❓ | ✅ |
| 2004-2 | ✅ | ✅ | ✅ |
| 2004-3 | ✅ | ❓ (khớp bảng bước 0,0,1,2,2,2,2,2,2) | ✅ |
| 2004-4 | ❌ | ❌ (một khung, neo 6; y 357,5…412,5 và 342,5…427,5) | ❌ |
| 2004-5 | ❌ | ❓ (thấy bộ dựng `0x16e52cc` / `0x16ea970` và vòng khúc giữa, chưa ra số) | ❌ (chỉ có bằng chứng giả lập của Claude) |
| 2004-6 | ❌ | ❓ (khớp: `H` 10 phần tử, 0…3 = 0, [4] = x1 + (x2 − x1)/3, 5…9 = x2; bên 0 T4–T9: 0, 497, 861…) | ❌ |
| 2004-7 | ✅ | ✅ | ✅ |
| 2004-8 | ❌ | ❓ (khớp: game vẽ khúc gần trước, khúc giữa, khúc xa sau cùng) | ❌ |
| 2004-9 | ✅ | ❓ | ✅ |
| 2004-10 | ❓ | ❓ | ❌ (sửa sau bước 3). Xem "❓ đã chốt" |
| 2005-1 | ✅ | ❓ | ✅ |
| 2005-2 | ✅ | ❓ (khớp `sqmx.a(bên, 34, 24, true)` khi đếm về 0) | ✅ |
| 2005-3 | ✅ | ❌ (game lấy số cho bên phải trước) | ✅, **Codex sai**. Giả lập `sqef.a` (`rsqef.py`) với số ngẫu nhiên 1…18: con 0 ở (792, 416) = (791 + 1, 414 + 2), con 1 ở (815, 419) = (811 + 4, 414 + 5). Bên trái lấy số trước, như remake |
| 2005-4 | ❌ | ❌ (`25 + a(6)`, remake cộng thêm 10) | ❌ |
| 2005-5 | ✅ | ❓ | ✅ |
| 2005-6 | ✅ | ❓ | ✅ |
| 2005-7 | ❌ | ❌ (`o = −1`, 9 lần vẽ T1–T9) | ❌ |
| 2006-1 | ✅ | ❓ | ✅ |
| 2006-2 | ❌ (game 165) | ✅ (game 141) | ❌, **Codex sai**. Chạy lại `A74.py 2006`: `a75(0, 2006, 274, 165, 719, 165, 6)`; bên 1 hàng 4: y 309. Viên có `B` = tâm ô (`sqbl.A = mép + 21`, chính Codex cũng chốt ở G2 lượt `10-d`), nên `sqmx.c(B)` = 165. Lượt `10-f` coi `B` là góc ô |
| 2006-3 | ❌ | ❌ (719 / 294, hệ số 48/42) | ❌ |
| 2006-4 | ✅ | ❓ | ✅ |
| 2006-5 | ✅ | ❓ | ✅ |
| 2006-6 | ✅ | ❓ (khớp ±54, `/6`, trần 30, neo 10/6) | ✅ |
| 2006-7 | ❌ | ❓ (G1 lượt `10-d` chốt cơ chế trên `sqob`) | ❌ |
| 2006-8 | ✅ | ❓ | ✅ |
| 2007-1 | ❌ game (510, 237), (606, 381) | ❌ nhưng game (438, 165), (534, 309) | ❌, **giữ số của Claude**. `A74.py 2007`: `a75(0, 2007, 510, 237, …, 18)`, `a75(0, 2007, 606, 381, …, 25)`. Codex lại coi `A, B` là góc ô và bỏ `c + 1`, `h + 1` |
| 2007-2 | ✅ | ✅ | ✅ |
| 2007-3 | ❌ | ❌ (23; 24, 24, 15, 10) | ❌ |
| 2007-4 | ❌ (trễ) | ❌ (trễ 8 thay 10) | ❌ |
| 2007-5 | ❌ | ❌ (23, 17) | ❌ |
| 2007-6 | ❌ | ❓ (khớp: có trễ 12 lần T18–T29, không trễ 13 lần T1–T13) | ❌ (Claude giả lập với tấm `2007099` thật) |
| 2007-7 | ✅ | ❓ | ✅ |
| 2008-1 | ✅ | ❓ | ✅ |
| 2008-2 | ❌ game (462, 453)… | ❌ nhưng game (483, 423)…, hệ số 48/42 | ❌, **giữ số của Claude**. `A74.py 2008`: cầu ở (462, 453) (702, 213) (606, 261) (702, 165). Hệ số `a79` là tỉ lệ bên bị đánh `sT`, không phải `o`: cho `sT = 0,5` thì `a76(0, 0.5, 801, 402)`, cầu 0 ở (123, 504) = `round((462 − 801)/0,5 + 801)`, `round((453 − 402)/0,5 + 402)` |
| 2008-3 | ✅ | ❓ | ✅ |
| 2008-4 | ✅ | ❓ | ✅ |

**Đếm.**
- Cùng kết luận: 21 dòng.
  - Cùng ✅: G3 (lượt `10-d`), 2000-5, 2000-7, 2001-1, 2001-2, 2004-2, 2004-7, 2007-2.
  - Cùng ❌ và cùng số: G2, 2000-2, 2000-8, 2004-4, 2005-4, 2005-7, 2006-3, 2007-3, 2007-4, 2007-5.
  - Cùng ❌ nhưng khác số: 2000-13, 2007-1, 2008-2. Cả ba giữ số của Claude (chạy lại giả lập).
- Ngược kết luận: 2 dòng, cả hai Codex sai: 2005-3 và 2006-2. G3 lượt `10-a` sai, lượt `10-d` đã sửa.
- Codex ❓: 45 dòng, trong đó 10 dòng có số khớp Claude (G1, 2000-3, 2000-9, 2003-3, 2003-4, 2004-3, 2004-6, 2004-8, 2005-2,
  2007-6). Không dòng ❓ nào của Codex mâu thuẫn với Claude.

### ❓ đã chốt

- **G0 → ✅.** Trong một khung, `sqmb.e_` (0x1308dcc) gọi `sqnc.p()`, `sqnc.a()`, rồi `sqmx.j()`. Bằng chứng:
  - giả lập `e_` với `x = 0`, `B` = 0 và 1 (`g0b.py`);
  - chuỗi ký hiệu của `a74` chỉ nằm trong `sqnc.a46` (0x1528340);
  - `a46` được `sqnc.d(I)` (`changeState`, 0x14ce8fc) gọi; `d(I)` được `a45` gọi; `a45` được `sqnc.w()` (0x156db80) gọi khi lấy một
    lượt từ hàng đợi `sqnc.n`; `w()` là hàm riêng, `sqnc.a()` gọi nó (0x14b2154, 0x14b3740, 0x14b7714).
  - Vậy hiệu ứng được tạo trước `sqmx.j()` → `A()` trong cùng khung. Lần vẽ đầu (dù khung vẽ nằm trước hay sau `e_`) luôn thấy
    trạng thái sau 1 lần cập nhật. Remake làm giống vậy. Mọi lệch nhịp ở G1, 2000-8, 2003-4, 2005-7, 2006-7, 2007-6 là lệch thật.
- **2004-10 → ❌.** Ai gọi `sqce.e(I)`:
  - Quét mọi phương thức của `sqjr`, `sqll`, `sqma`, `sqmb`, `sqnc`, `sqmx`, `sqce` (những lớp có chuỗi `com.mh.sqce`): chỉ
    `sqnc.a46` gọi `sqce.e(I)` (0x1531148). Các lời `e(I)` khác là `sqaf.e` hoặc `sqnc.e`.
  - `a46(bên, mã, …)` rẽ theo mã bằng bảng nhảy: 2000…2008 ở 0x5c859c. Ô 2004 trỏ 0x152c6d0, nhánh này gọi
    `sqjr.a(bên bị đánh, 0).e(sqnc.P)` rồi mới tới âm và `a74`. Giả lập `a46.py`: với mã 2004 có `sqce.e`; 2001 gọi `sqce.c`
    trên bên dùng; 2000, 2002 không gọi.
  - `sqnc.P` do `a45` (0x1527310, log "receive skill affect") gán bằng đối số thứ ba + 1 (giả lập: 33 → 34).
  - `w()` gọi `a45(bên, sqsz.p, sqsz.t, u, q, s, r)` khi `sqsz.d = 5` (dùng kỹ năng) (giả lập `w69.py`).
  - `sqpv.L52` (bộ đọc `s2c/20`) đọc lần lượt: số đầu (`sqsz(…, 5)`), số long (`sqsz.k`), mã kỹ năng (`sqsz.p`), rồi `sqsz.t`, rồi
    hai danh sách ô (giả lập `l52.py`).
  - Kết luận: game hiện đầu lâu trên bên bị đánh khi số thứ 4 của `s2c/20` (`t`) ≥ 0. Remake không đọc số này và không bao giờ hiện.
    Giá trị `t` trong gói thật của 2004 chưa có (cllt.db không có lần dùng 2004).

### ❌ mới đã xác nhận

- 2004-10 (ở trên). Không có ❌ mới nào khác: hai ❌ Codex nêu thêm (2005-3, 2006-2 ✅) đều sai khi chạy lại giả lập.

### Danh sách ❌ cuối cùng (sẵn để sửa)

Đường dẫn dưới `games/Assets/Games/`. 21 mục cho 22 dòng (mục 1 gộp G2 và 2000-2).

1. **G2 + 2000-2** `Core/Battle/Presentation/SkillScript.cs:285–286` (`Toward(ColX(c), tx, BoardFactor)`) → tâm ô, hệ số `o`:
   `xs = a79(sqmx.b(A), Tx, o)` = (504, 444) (714, 234) (630, 276) (714, 192) cho j mẫu. `sqmx.b` 0x13e939c, `a79` 0x1484494,
   0x1484970. `Core/Battle/Presentation/SkillScriptSpec.cs:60` `BoardFactor = 1` → bỏ, dùng `Zoom`.
2. **2000-13** `Runtime/UI/Screens/Battle/LegacyImages.cs:40–50` (phép 5 neo theo hộp đã xoay: trái = x − 6,5) → neo theo `w, h`
   chưa xoay rồi cộng `w − h` vào trái: với (420, 228) neo 17, hộp thấy được là x 421…434, y 228…255.
   `sql.a47` 0x25886d0, `SpriteBatch.draw(434, D − 241, 0, 13, 27, 13, 1, 1, −90)`.
3. **2000-8** `Runtime/UI/Screens/Battle/ChainEffect.cs:46` (`ShowTick(0, Tick)`) → ô `[(Tick − 1) mod 4]` (`o` bắt đầu −1),
   0x16d3c7c, `sqfa.a` 0xc114c0.
4. **G1** `Runtime/UI/Screens/Battle/SkillEffect.cs:141–142`, `SkillEffect.More.cs:85–86, 94–95, 105–106` (`Play(n)` rồi không
   tăng `_tick`) → vẫn tăng trong cùng lần, ô sau khi đổi động tác là `[1]`. `sqfa.a_` 0xc31af4, `sqfa.b_(I)` 0xc307d0.
5. **2003-4** (theo G1) `SkillEffect.cs:141–142` → nổ T20–T27 ô 0,1,1,2,2,3,3,3, tắt T28. `sqnr.b_` 0x16ad220.
6. **2006-7** (theo G1) `SkillEffect.More.cs:85–86, 94–95` → T7, T9, T27, T29 sớm 1 ô, tắt T32. `sqob.b_` 0x16f5508.
7. **2007-6** `SkillEffect.More.cs:41, 103–106` → có trễ: T(trễ) ô `[1]`, 12 lần; không trễ: `_tick = −1`, ô `[0]` từ T1, 13 lần.
   `sqoc.a` 0x16fb900, `sqoc.b_` 0x16fdb20.
8. **2004-4** `SkillEffect.More.cs:25`, `SkillEffect.cs:206–216`, `Core/Battle/Presentation/SkillFxSpec.cs:53` (`ShockBoltAsSheet`, hộp 110×110)
   → một khung 0 hoặc 1 tại (A, B), neo 6 (bên 0) / 10 lật (bên 1) theo cỡ chính khung: y 357,5…412,5 và 342,5…427,5.
   `sqoa.a(sql,int)` 0x16e0f00 → `sqdx.b` 0xb165b8.
9. **2004-5** `SkillFxSpec.cs:53` → `N = [4,3,2,86,50,52,98,3,2]`: đầu khung 4 tại (A, B), khúc khung 3 rộng 52 bước 50 tại y B + 3,
   khúc cuối cắt, đuôi khung 2 (rộng 98) tại y B + 2, đuôi chạm `H[o]`. 0x16e52cc, 0x16ea970.
10. **2004-6** `SkillEffect.More.cs:22–28` → `H = [0,0,0,0, x1 + (x2 − x1)/3, x2, x2, x2, x2, x2]`, chỉ số `o` = T − 1
    (bên 0: T4 tới 0, T5 497, T6–T9 861). `sqoa.a` 0x16de02c, 0x16de708, 0x16dede8.
11. **2004-8** `SkillEffect.cs:213–215` (thứ tự bước tấm: khúc xa trước) → đầu, khúc, đuôi. 0x16ea970.
12. **2004-10** `Core/Battle/Presentation/SkillScriptSpec.cs:61`, `Core/Battle/Presentation/SkillScript.cs:210`, `Core/Battle/Rules/BattleModels.cs:72–89` → thêm số
    `t` của `s2c/20` (đọc sau mã kỹ năng) vào `MoveResult`; khi mã = 2004 và `t + 1 > 0` thì thêm biểu tượng giảm (loại 1) cho bên bị
    đánh. 0x1531148, 0x1527a40, 0x18cd130, 0x148c638.
13. **2005-4** `Runtime/UI/Screens/Battle/SwordEffect.cs:33` (`HitDelay + Wait + rand(6)`) → `25 + rand(6)`, ô `[1]` ngay khi hết
    chờ. `sqef.a_` 0xb8ec8c, `sqke.b_` 0x104634c.
14. **2005-7** `SwordEffect.cs:15, 40–45, 52` → `_tick` bắt đầu −1, vẽ T1–T9 (9 lần), tắt T10. `sqei.b()` 0xb915d4, `b_` 0xb91a5c,
    `sqfa.a(sqp,int[][])` 0xc12c14.
15. **2006-2** `Core/Battle/Presentation/SkillScript.cs:311` (`RowY(r)` = 141) → `RowY(r) + Half` = 165 (bên 1 hàng 4: 309). 0x148a7d8.
16. **2006-3** `SkillScript.cs:312` (`Toward(far, x, BoardFactor)`) → `Toward(far, x, Zoom)`: 719 (bên 1: 294). 0x148a7d8, `a79`
    0x1496594.
17. **2007-1** `SkillScript.cs:228` → `x = ColX(c + 1) + Half`, `y = RowY(h + 1)` (tâm hàng h + 1 trừ nửa ô): (510, 237), (606, 381).
    0x1472b90.
18. **2007-3** `SkillScript.cs:229–231` (`most` gồm `2i`) → `most = max(10, 15 + rand_i)`: 23 cho rand (3, 8). 0x147bba0, 0x1483964.
19. **2007-4** `SkillScript.cs:234` → trễ thân `most − 15` với `most` mới (8 thay 10). 0x147bba0.
20. **2007-5** `SkillScript.cs:235, 268` → `Struck(most, most − 6)` với `most` mới (23, 17). 0x1483964.
21. **2008-2** `SkillScript.cs:245–246` → `Toward(ColX(c) + Half, tx, sT)`, `Toward(RowY(r) + Half, ty, sT)`: (462, 453) (702, 213)
    (606, 261) (702, 165). 0x1488210.

## Xác minh hai bên (Claude + Codex REA)

Ngày 01/12. Đối chiếu code trong worktree `.claude/worktrees/fix-loi` (từ d1d6f40, chưa commit), 22 dòng của "Sửa (bước 4)".
Quy tắc: một mục chỉ **PASS** khi cả hai bên tự rút giá trị từ native và cùng kết luận remake đã khớp, mỗi bên ghi địa chỉ riêng.
- **Claude:** chạy lại giả lập trong `captures/evidence-loi/verify/claude/` (không dùng kết luận của agent sửa), cộng thêm r2/`jtrace`.
  Phía remake: một test dump riêng chạy trên bản chép (`ClaudeVerifyDump.cs`, không nằm trong fix-loi) → `remake_dump.txt`, so từng tick
  bằng `cmp.py`.
- **Codex** (`gpt-6.1-terra`, xhigh): chạy mù, chỉ có tên mục, file:line fix-loi và địa chỉ native, không có giá trị hay kết luận.
  Các lượt A (vị trí, đầu lâu), B (nhịp, ảnh), C (2004, có khoảng lệnh chính xác của `sqoa.a7/a8`), R (hỏi lại G2 và 2006-3 với
  khoảng lệnh). Lượt S (hỏi lại 5 dòng phụ thuộc G2) không chạy được vì Codex hết hạn mức (429, "try again at Dec 2nd, 2026 7:29 AM").
- Đề và kết quả: `captures/evidence-loi/verify/codex/` (`header.md`, `rows*.md`, `out-*.md`).

Viết tắt (dưới `games/Assets/Games/`): `SS` = `Core/Battle/Presentation/SkillScript.cs`, `SE`/`SEM` = `Runtime/UI/Screens/Battle/SkillEffect(.More).cs`,
`LI` = `LegacyImages.cs`, `SW` = `SwordEffect.cs`, `CE` = `ChainEffect.cs`, `SB` = `Core/Battle/Presentation/ShockBolt.cs`, `FF` = `FxFrames.cs`.

| Mục | Claude (giá trị, địa chỉ) | Codex (giá trị, địa chỉ) | Kết quả |
|---|---|---|---|
| G2 `SS:79–81` | Ô (7,2) → **(462, 453)** = mép + round((21 + 42c)·o). `sqbl.a_`: `super.a_(x,y)` 0x807cc0, rồi `sub w8, w8, 0x15` ở 0x8080a0 / 0x808234 → khung bàn `(A−21, B−21, 336, 336)` (0x80862c). `sqbl.a4`: chỉ số −2 (0x8095c4), `madd …42` 0x809850 → viên ở `sqbl.A + 42c`. `sqck.a` → `sqfk.a_` giữ nguyên x (0x971848; `fk.py`). `sqmx.w` đặt `p` = khung (0x13e8f78). `sqmx.b`: static 0x13e9be4 = `khung.a + round((v − khung.a)·o)`; giả lập `bl2.py`, `mxb.py` (khung 321 → b = 345 + 48c, x() = 24) | Lượt R: **(462, 453)**. 0x807cc0, 0x80862c `(A−21, B−21, C, D)`, 0x8095c4/0x80963c, 0x809850/0x8099ec, 0x971840–0x971848, 0x13e8f78, 0x1c9ee74–0x1c9eea4. (Lượt A ghi ❌ vì coi `A` là góc ô; lượt R tự sửa) | **PASS** |
| 2000-2 `SS:286–287` | xs 504, 714, 630, 714, 801; ys 444, 234, 276, 192, 384; `a76(o)` (giả lập `a74`, `a74run.out`) | Lượt A: hệ số 8/7 ✅ (0x1496750–0x1496770) nhưng số (483, 693, 609, 693 / 423, 213, 255, 171) tính theo góc ô → ❌. Lượt S hết hạn mức; lượt S giao cho một agent Opus mù độc lập (`verify/opus/out-S.md`); Opus độc lập ✅ cùng xs/ys, hệ số o: `a79` `fmov d0,d9` 0x1484494 / 0x1484970, mảng ghi 0x14844d4 / 0x14849b0 | **PASS** (Claude + Opus độc lập, `verify/opus/out-S.md`) |
| 2000-8 `CE:46`, `SkillChain.cs:24` | Tia lửa T1… ô 0,0,1,1,0,0,1,1 (`bin/bin_2000.json`) = remake `StepAt(T−1)` (`remake_dump.txt`) | B1 ✅: `o = −1` 0xc1437c/0xc14464, `o++` 0xc33dac/0xc3403c, bảng [0,0,1,1] | **PASS** |
| 2000-12 `LI:29–36` | `sql.a52` 0x258b21c → `draw(420, −235, 0, 13, 27, 13, 1, 1, 0)` → trên 222 (`low.py`) | B3 ✅ (420, 222): 0x258af7c, 0x258b080, `sqn` 0x25b2d3c | **PASS** |
| 2000-13 `LI:38–48` | `sql.a52` → `draw(434, −241, 0, 13, 27, 13, 1, 1, −90)` → hộp x 421…434, y 228…255 (`low.py`; remake `VisibleTopLeft` = (421, 228), 13×27) | B2 ❌ "(434, 241, 13, 27)": cùng x = 420 − 13 + 27 = 434 (0x258ab84–0x258aba0) nhưng lấy (x, y) của lệnh `draw` làm góc hộp, bỏ phép xoay −90° quanh gốc (0, 13). Phân xử: tính góc libGDX từ lệnh draw đã giả lập → x 421…434, y 228…255, remake đúng. Codex chưa tự xác nhận; Opus độc lập ✅ `sqny` vẽ transform 5 neo 17 (0x16d9fc0, 0x16dc220); `sql.a51` x += w, xoay −90 (0x258ab84–0x258ab9c), neo `sqn.b` x − (w>>1), `draw` gốc (0, h) 0x258ae90 → hộp x ∈ [x+1, x+14], y ∈ [y, y+27] với 27×13 = remake | **PASS** (Claude + Opus độc lập, `verify/opus/out-S.md`) |
| G1 `SE:131–145, 185`, `SEM:99–117` | `sqfa.a_` 0xc31af4 gọi `b_()` (0xc31ef0) rồi `o++` (0xc33dac); `b_(I)` 0xc307d0 đặt `o = 0` → ô `[1]` ngay sau đổi động tác. Khớp từng tick ở 2003/2006/2007 (`cmp.py`) | B4 ✅ 1: 0xc30adc–0xc30d20, 0xc31ef0, 0xc33dac | **PASS** |
| 2003-4 `SE:131–145` | T10–T27 khớp từng tick: bay T10–T19, nổ T20–T27 ô 0,1,1,2,2,3,3,3, tắt T28 (`bin_2003.json` vs dump) | B5 ✅ cùng chuỗi: 0x16ad528, 0x16ad7f8, 0x16aedb4, 0xc357c0–0xc357d0 | **PASS** |
| 2006-7 `SEM:99–109` | Ba tia khớp từng tick: tia đầu T6–T31 (nổ T26), tia hàng T6–T25, tia đuôi T6–T28 | B6 ✅ T1–5 ẩn, T6 0/0, T7–8 0/1, T9–25 0/2, T26 1/0 … tắt T32: 0x16f464c–0x16f4754, 0x16f5808, 0x16f62f8, 0x16f6938 | **PASS** |
| 2007-6 `SEM:57–60, 111–117` | Trễ 18: T18–T29; trễ 25: T25–T36; trễ 8: T8–T19 (12 lần, từ ô `[1]`); trễ −5: T1–T13 (13 lần, từ `[0]`) — khớp | B7 ✅ T18 / 12 lần; T1 / 13 lần: 0x16fc3c0–0x16fc4f4, 0x16fe2dc, 0x16fe9f0 | **PASS** |
| 2004-4 `SEM:14–23`, `SB:31–35`, `FF:27–35` | `sqdx.b` 0xb165b8 (`b12.py`): khung 0 neo 6 → (316, 357,5, 66, 55); khung 1 → y 342,5…427,5; bên 1 lật, neo 10 → 677…743 | C1 ✅ cùng hộp: 0x16e1714, 0x16e19ec, 0x16e26d8, 0x25b28f0–0x25b28f8 | **PASS** |
| 2004-5 `SB:28–40`, `SFS:24–30`, `FF:27–52` | Danh sách mảnh T1–T9 hai bên khớp từng mảnh với lệnh `sqdx.b` giả lập (`bin_2004_*.json` vs dump). `sqdx.b` với clip: giữ trái `clip·4` px (vùng nguồn (812, 0, 136, 168) cho clip 34), neo theo bề rộng đã cắt, lật thì soi gương | C2 ✅ `N = [4,3,2,86,50,52,98,3,2]` (a7 0x16e77a8/0x16e79ac/0x16e7b00, 0x16e8bc4, 0x16e915c–0x16e9328, 0x16ea08c, 0x16ea7e4); a8 0x16eb194–0x16eb670; `sqdx.b` 0xb16f24–0xb17134; cùng danh sách T4/T5/T6 hai bên | **PASS** |
| 2004-6 `SB:19–26`, `SEM:19` | `H` = [0,0,0,0,497,861×5] / [0,0,0,0,567,214×5], chỉ số `o` = T − 1 (đuôi T4 534, T5 402, T6 763) | C3 ✅ cùng mảng: 0x16de02c–0x16de060, 0x16dede8, `o = −1` 0xc114c0, đọc `H[o]` 0x16e252c–0x16e2540 | **PASS** |
| 2004-8 `SB:35–39` | Đầu, khúc, đuôi (đuôi trên cùng) | C4 ✅: 0x16eadbc, 0x16eb670, 0x16eb9e8, vòng vẽ 0x16e3ef8–0x16e4c78 | **PASS** |
| 2004-10 `SS:212`, `BattleModels.cs:74, 83`, `SkillCaster.cs:47` | `sqpv.L52` đọc int, long `k`, int `p` (mã), int `t` (`l52b.out`); `w69` gọi `a45(u, p, t)` (`w69_d5.out`); `a45`: `P = t + 1` (`a45.out`); `a46` nhánh 2004: `sqjr.a(1 − bên, 0).e(P)` (`a46_2004*.out`, 2003 không gọi); `sqce.i` = `g > 0` (0x8d2f54); `a74` thêm `icon(1, 1, 0, 0)` khi đúng (`a74run.out`) → điều kiện `t + 1 > 0` như remake | A9 ✅: 0x18cd130, 0x156c6e0, 0x156db70–0x156db80, 0x1527954–0x1527960, 0x1527a40, 0x152fee0/0x1531148, 0x8d2b90, 0x8d2f50–0x8d2f58, 0x148c4bc | **PASS** (ghi chú: chưa có bộ đọc `s2c/20` nào điền `SkillArg`) |
| 2005-4 `SW:33` | `sqmx.k` 0x1460680 gọi `sqef.a1` ngay lúc dùng; `sqke` đếm chờ mỗi tick (T8 20, T9 19, T10 18, T11 17: `ef_t10.py`), hiện ở **T(25 + r)** với `o = 1`, 8 lần (T28–T35 khi r = 3). Remake hiện cũng ở T(25 + r) nhưng `Age = 0` (ô `[0]`), 9 lần | B8: chờ `25 + a(6)` ✅ (0xb8c740–0xb8c744); cho rằng bỏ cập nhật ở T10 nên hiện T(26 + r) ❌ (giả lập bác: không bỏ tick nào); ô đầu game `[1]`, remake `[0]` ❌ (0x10466c–0x104702c, 0xc33dac) — trùng Claude | **❌** (phần trễ đúng; ô đầu và số lần vẽ còn lệch) |
| 2005-7 `SW:15, 44, 52` | Bảng của `sqei` clinit 0xb91f34 = `SlashFrames`/`SlashTicks`; `o = −1` sau `sqei.b()`, vẽ T1–T9 (cao 11,11,19,19,43,43,34,34,34), tắt T10 (`ei2.py`) | B9 ✅: `g(−1)` 0xb9198c, bảng 0xb930b4–0xb9345c, dừng 0xb91c68/0xb91e54 | **PASS** |
| 2006-2 `SS:312` | `a75(…, 274, 165, 719, 165, 6)`; bên 1 hàng 4: (738, 309) (`a74run.out`) | Lượt A: 141 / 285 theo góc ô ❌. Lượt S hết hạn mức; lượt S giao cho một agent Opus mù độc lập (`verify/opus/out-S.md`); Opus độc lập ✅ y 165 / 309 = `c(piece.B)` 0x148a07c → `a75` 0x148a7d8; tâm ô: khung bàn (A−21, B−21) 0x8080a0, quân A/B = bàn + 42·ô (0x809850 / 0x8099ec) | **PASS** (Claude + Opus độc lập, `verify/opus/out-S.md`) |
| 2006-3 `SS:313` | 719 / 294, `a76(o)` (`a74run.out`) | R2 ✅ 719 / 294: xa = 384 + 274 + 124 = 782 (0x148530c–0x1485328), bên 1 = 342 − 112 = 230 (0x1485eb8–0x1485ec0), `a79` 0x1496750–0x1496770, 0x148a7d0 | **PASS** |
| 2007-1 `SS:230` | (510, 237), (606, 381) (`a74run.out`) | Lượt A: (486, 213), (582, 357) theo góc ô ❌. Lượt S hết hạn mức; lượt S giao cho một agent Opus mù độc lập (`verify/opus/out-S.md`); Opus độc lập ✅ (510, 237), (606, 381): tra ô trừ 1 (0x1471d30 / 0x1471db0), nửa ô `sqmx.x()` = m>>1 (0x14728b8, 0x13ec014) | **PASS** (Claude + Opus độc lập, `verify/opus/out-S.md`) |
| 2007-y2 `SS:232` | y2 = 30, 48 = `a79(0, y, o)` (`a74run.out`) | Lượt A: hệ số 8/7 ✅ (0x14729f0–0x1472a00), số 27/45 vì y theo góc ô ❌. Lượt S hết hạn mức; lượt S giao cho một agent Opus mù độc lập (`verify/opus/out-S.md`); Opus độc lập ✅ 30 / 48 = `a79(0, y, d9)` 0x14729f0–0x1472a00, truyền qua stack 0x1472b88 | **PASS** (Claude + Opus độc lập, `verify/opus/out-S.md`) |
| 2007-3/4/5 `SS:227–237, 268` | rand (3, 8): trễ 18, 25; M 23; thân trễ 8; phản ứng (1, 23, 17). rand (0, 9): 15, 26, 9, (24, 18). Không đích: −5, (10, 4) | A7 ✅ 18, 25; M 23; 8; (1, 23, 17): 0x1472a20–0x1472a30, 0x1472d9c–0x1472dc0, 0x147ba3c–0x147ba48, 0x148380c–0x1483964 | **PASS** |
| 2008-2 `SS:247–248` | Cầu (462, 453) (702, 213) (606, 261) (702, 165) (`a74run.out`) | Lượt A: (438, 429)… theo góc ô ❌. Lượt S hết hạn mức; lượt S giao cho một agent Opus mù độc lập (`verify/opus/out-S.md`); Opus độc lập ✅ cùng 4 cầu, hệ số = cỡ võ sĩ đích (0x1487c7c, `fmov d0,d8` 0x14880b8, ghi ở `a_` 0x1488210) | **PASS** (Claude + Opus độc lập, `verify/opus/out-S.md`) |

**Đếm.** PASS 21: G2, 2000-2, 2000-8, 2000-12, 2000-13, G1, 2003-4, 2004-4, 2004-5, 2004-6, 2004-8, 2004-10, 2005-7, 2006-2,
2006-3, 2006-7, 2007-1, 2007-y2, 2007-3/4/5, 2007-6, 2008-2. Sáu dòng 2000-2, 2000-13, 2006-2, 2007-1, 2007-y2, 2008-2 có bên thứ hai là
một agent Opus độc lập (Codex hết hạn mức; `captures/evidence-loi/verify/opus/out-S.md`). ❌ 1: 2005-4 (chờ trễ đã đúng, ô đầu còn
lệch một ô; sửa cùng đợt Hỏa/Băng, xem `11-hoa-bang-skills.md`).

**Thử.** Bản chép `scratchpad/unity-verify-loi/games` (rsync từ fix-loi): **347/347** qua (`verify/tests/tests-347.xml`). Test dump
`ClaudeVerifyDump` chỉ chạy riêng trên bản chép, không thêm vào fix-loi.

**Ngoài phạm vi, chưa ai xác minh:** việc bỏ `SkillScriptSpec.Open.BoardFactor` cũng đổi 1008 (`SS:193`, y2 = `Toward(0, y, o)`) và
4007 (`SS:175`, y2 = 0); không thuộc Lôi.

### Cần sửa

1. **2005-4 (ô đầu của nổ kiếm)** `Runtime/UI/Screens/Battle/EffectsLayer.cs:131–136, 161–166` + `SwordEffect.cs:33`. Game: `sqke`
   hết chờ thì `b_(1)` đặt `o = 0` rồi `sqfa.a_` tăng ngay lên 1 (như G1), nên T(25 + r) vẽ ô `[1]`, 8 lần, tắt T(33 + r). Sửa:
   - `Burst` thêm `bool CountStart`; `Explode(int sheet, float x, float y, int delay, Transform parent = null, bool countStart = false)`.
   - `Step`: `if (b.Delay > 0) { if (--b.Delay == 0 && b.CountStart) b.Age++; } else b.Age++;` (giữ `if (b.Age >= b.Length) Drop…`).
   - `SwordEffect` gọi `Explode(…, W.Wait + rng.Next(W.WaitRandom), bursts, countStart: true)`. Không đổi các lời gọi khác (1004/1005, nổ
     trên bàn) khi chưa đối chiếu riêng.
   - Test: với chờ d, T d hiện `StepAt(1)`, T d+7 `StepAt(8)`, T d+8 đã xoá.
2. **1008 / 4007** (đổi theo việc bỏ `BoardFactor`): kiểm cùng đợt Hỏa/Băng.

### Đã sửa ở worktree fix-hb (01/12, cùng lượt sửa checklist 11)

- **2005-4**: không dùng cờ `CountStart` riêng cho kiếm. Đã kiểm lại bằng giả lập `captures/evidence-hb/ke.py` (chạy lại:
  `captures/evidence-hb/fix/ke_rerun.out`): `sqke.a(x, y, c)` 0x10459a4 với c ≥ 1 rồi `sqke.b_` 0x104634c gọi `b_(1)` ở tick hết chờ
  và `sqfa.a_` 0xc31af4 tăng `o` lên 1 ngay tick đó (c = 1: T1 ô `[1]` … T8, tắt T9; c = 3: T3 … T10; c = 25: T25 … T32, tắt T33);
  c = 0 vẽ ô `[0]` ngay tick đặt rồi T1…T8 (9 lần). Đây là **cùng một lớp `sqke`** cho kiếm (`sqef` dựng 6 `sqke(v)`) và cho
  1004/1005/4005 (`sqnt`/`sqnu`/`sqoi`), nên sửa chung một chỗ: `EffectsLayer.Step`
  (`Runtime/UI/Screens/Battle/EffectsLayer.cs:176–180`) `if (b.Delay > 0) { if (--b.Delay == 0) b.Age++; } else b.Age++;`. Chờ 0 giữ như cũ.
  Test: `HoaBangSkillTests.Sword_bursts_of_2005_show_entry_1_at_the_end_of_the_wait_and_draw_8_times` (mỗi tick T1–T40: các vụ có chờ d
  hiện ô `t − d + 1` khi `d ≤ t ≤ d + 7`, hết ở T d+8) và `Burst_with_a_wait_shows_entry_1_when_the_wait_ends_and_draws_8_times`.
- **1008 / 4007** (theo việc bỏ `BoardFactor`): giả lập `a74` chạy lại (`captures/evidence-hb/fix/a74hb_rerun.out`, trùng `a74hb.out`):
  1008 `a75(1008, 582, 477, 582, 60, 10)`, y2 = `a79(0, 477, o)` = 60 (`SS:191` đã đúng công thức, sai chỗ vì góc ô); 4007
  `a75(4007, 462, 237, 462, 30, 13)` / `(606, 381, 606, 48, 18)`, y2 = `a79(0, y, o)` (remake cũ ghi 0). Đã sửa cả hai, chi tiết ở checklist
  11 "Sửa (bước 4)" mục 1.
