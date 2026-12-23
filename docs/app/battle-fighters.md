# Nhân vật và quái trong trận (game 1.1.2)

Cách game gốc cho các nhân vật đứng hai bên bàn cờ cử động: lớp đối tượng, các trạng thái và động tác, đòn lao tới, phản ứng khi
trúng đòn, tư thế niệm chú, nhịp của một lần ăn kiếm. Nguồn duy nhất là binary 1.1.2 (`captures/apk-1.1.2-vc9`): jadx (cả chế độ
`--decompilation-mode fallback` cho hàm dựng `sqll`), mã arm64 trong `libgdx-flashds.so` đọc bằng `scripts/jni/trace.sh` (chuỗi lời
gọi JNI), `r2 pdg` (r2ghidra) và disassembly; bảng động tác đọc từ file `.fx` trong `games/Assets/GameAssets`. Không vào trận nào
trên máy, không Frida: mọi giá trị là đọc tĩnh. Tick = 40 ms (`com.mh.sqes`, xem
[battle-screen](battle-screen.md#máy-trạng-thái-sqnc)). Toạ độ kiểu J2ME (y xuống). Các bảng "tick" của người, thanh và tia trong tài liệu
này đếm **bước** `sqmx.A()`; mỗi tick 40 ms chạy 1, 2, 1, 2 … bước ([nhịp `sqjv`](battle-screen.md#nhịp-bước-của-hình-sqjv), 02/12).

Nhãn: **[bin-Java]** mã Java còn nguyên; **[bin-native]** đọc từ mã arm64 (địa chỉ kèm theo); **[file]** đọc từ file asset; **[gói]**
theo `docs/app/events/`. Giá trị chưa đọc được nằm ở **Còn mở**, không đoán.

Xem thêm: [battle-screen](battle-screen.md) (bàn, khung, chữ nổi, máy trạng thái `sqnc`), [battle-skills](battle-skills.md) (hiệu ứng
kỹ năng), [character-sprites](character-sprites.md) (lớp ghép và động tác của nhân vật).

## Tóm tắt

- Mỗi bên có một **đội** (1–3 người). `sqll.G[bên][k]` là **dữ liệu** (`sqce`), không phải hình; hình là `sqll.H[k]` (bên 0) và
  `sqll.I[k]` (bên 1), lớp con của `com.mh.sqa`. `sqll.a[bên]` là người đang đánh, `T[bên]` là chỉ số của người đó. Người chơi là
  `sqeb` (nhân vật ghép như trên bản đồ), quái là `sqed` hoặc `sqea` (một tấm `.fx`). [bin-Java, bin-native]
- **Đánh tay đôi đứng ở chỗ 2 và 5**, không phải chỗ 0 và 3: `U[bên] = (1 người) ? 2 : (2 người) ? 1 : 0`, người thứ k đứng ở
  `q[6 + U + k]` (trái) / `q[9 + U + k]` (phải). Đổi người là đặt lại ngay, không có hoạt ảnh. [bin-Java fallback, bin-native]
- **Ăn kiếm = một đòn lao tới.** Mỗi đoạn kiếm gọi `sqmx.a(bên bị đánh, 36, 26, true)`: 15 tia ở thanh máu bên bị đánh (hiện sau
  31 tick), thanh chạy 26 tick, và **người của bên kia** lao tới với `n = 31`, **vung lặp lại** chừng nào bộ đếm còn, va chạm mỗi
  vòng (người chơi 4 lần ở T5, T14, T23, T32; Gà Điên 3 lần), rồi về chỗ cũ: nhân vật nhảy về (nảy lên 10 đơn vị 2 tick), quái quay lưng đi về bằng
  động tác 2. [bin-native, giả lập 30/11 tối]
- **Phản ứng trúng đòn** chỉ là đổi động tác: nhân vật vào **động tác 7** (một khung, 9 tick), quái vào **động tác 3** của tấm.
  Không lùi, không nháy đỏ, không đổi màu (đòn nặng thì **cả màn** rung, xem [Rung màn](#rung-màn-khi-đòn-nặng)); trong hàm vẽ nhân vật không có `setColor` nào. Thêm: tia `9209`,
  vệt `blood_throw` vẽ khi bộ đếm `sqll.e ≤ 6` và đòn không trượt. [bin-native]
- **Bốn cờ của đòn** lấy từ `flags[2]` của `s2c/19`: 1 = đòn nặng (âm `atk_hit_heavy`), 2 = trượt (`atk_miss`, bên bị đánh lùi né,
  chữ "Xí Hụt"), 4 = đỡ (`atk_block`, khiên `9207`, chữ "Đỡ đòn"), 3 = hiệu ứng vết chém `sqee` trước khi lao. Thêm "nộ đầy" của
  bên ra đòn: lửa giận `9200` 13 tick rồi mới lao. [bin-native]
- **Tư thế niệm chú** (động tác 6 của nhân vật + quả cầu `9210` động tác 2, 11 tick) bật cùng tick với hiệu ứng kỹ năng
  (`sqnc.a46` gọi `sqa.b(Z)` ngay trước `sqmx.a74`). [bin-native]
- **Đấu người**: bên 1 là `sqll.c(sqcc, 1)` (0x11b2afc) khi đối thủ không phải quái, dựng `sqeb` ghép từ bản ghi của đối thủ y như bên 0
  (cùng bóng, cánh, động tác). Remake: `Fighter.Look`, `BattleStage` truyền cho `FighterView` bên phải khi `!IsMob` (sửa 30/11). [bin-Java,
  bin-native]
- **Thua**: `sqll.h(bên)` gọi `d()` của cả đội: nhân vật vào động tác 8 (một khung, đứng yên), quái chạy `b(4)` (động tác 4 nháy
  rồi tắt). Gọi ở trạng thái 9 của `sqnc`, 31 tick sau khi lấy gói hết trận, cùng lúc banner ([Thua](#thua)). [bin-native]

## Kiểm lại bằng trình giả lập (30/11 tối)

Lần đọc này chạy thẳng mã arm64 của game trong trình giả lập unicorn (`.claude/skills/mock-ui/scripts/jni/emu/`, bản vá trường
private trùng tên `sqa.s/t/u`, `sqlc.a/b/c` và chọn đúng `b(I)`/`b(Z)` nằm ở `scratchpad/audit-battle/forkB/emu/`): dựng `sqeb`/`sqed`
giả với bảng động tác thật (`sqci` clinit 0x96add8, tấm quái `mobs/100009.fx.bytes` qua `sqdu`/`sqfa.a(sqdx, I)` 0xc132bc), gọi hàm ra
đòn rồi gọi hàm tick từng tick và ghi lại `r`, động tác, bước `o`, `x`, `y`. Mọi số dưới đây là kết quả chạy mã gốc, không suy ra từ
tài liệu cũ. Chỗ đứng 1068 × 500, u = 48: người chơi hộp (232, 339, 84, 81), quái `A` = 860 − 117 = 743, `B` = 420 (neo 36).

| Phần tử | Remake trước | Binary (địa chỉ) | Đã sửa |
|---|---|---|---|
| Bảng tick của nhân vật | `Stand`, `Swing`, `Lunge`, `Hurt`, `Back`, `Down` đúng; `CastSteps = {0}` để ở Open | `sqci` clinit 0x96add8 chạy ra: `a` = {0×10, 1×8}, `b` = {0,0,1,1,2,2,3,3,3}, `c` = 6 bước × 3 tick, `d` = 9 số 0, `e` = {0}, `f` = 5 số 0; `sqnm` clinit 0x1697fa4: `g[2]` = 11 số 0 (tư thế niệm giữ bước 0 của động tác 6 suốt 11 tick) | `Player.Cast` = 11 số 0, bỏ `Open.CastSteps` |
| Bước hình khi đổi trạng thái | đổi trạng thái thì bước = 0 và tick đó không tiến | `G.a_()` luôn chạy cuối tick (`sqeb.a_14` 0xb53794, `sqed.a_14` 0xb7d340): tick vừa đổi trạng thái đã hiện bước 1 | `FighterMotion.Advance` luôn tiến, quay vòng theo độ dài động tác |
| Vung đòn của người chơi | 1 lần va chạm, giữ khung cuối tới khi `g` hết | hàng **2** (bảng `b` 9 bước) **lặp** (bước 8 → 0) chừng nào `g > 0`; va chạm mỗi vòng khi bước trước tick là 3 (= 9 − 6). Với `n = 31`: tới nơi tick 2, va chạm tick **5, 14, 23, 32**, về tick 37, đứng yên tick 40 (sửa 02/12, checklist 12: lần đọc này lấy nhầm hàng 1 / bảng 18 bước) | lặp vòng + va chạm mỗi vòng; hàng/bảng sửa 02/12 |
| Vung đòn của quái | va chạm ngay tick đầu sau khi tới | tick tới nơi đã tiến lên bước 1, nên va chạm đầu tiên ở **đầu vòng thứ hai** rồi mỗi vòng (Gà Điên 8 tick): tới nơi tick 2, va chạm tick **10, 18, 26**, quay lưng tick 33, về chỗ tick 36 | như binary |
| `n` của người ra đòn | `36` (= số của `sqmx.a`) | `sqll.a34` (0x11f743c) gọi `a[bên kia].a(n − 5, …)`: giả lập `n` = 36 → 31, 20 → 15, 14 → 9 | `FighterView.Attack` truyền `hits − Spark.Trim` |
| Tốc độ về của quái | tính lại `speedY` khi quay về | `sqed.p16` chỉ đặt lại `e` (ngang), giữ `J` của lúc lao | giữ `speedY` |
| Né của người chơi | né ở mọi va chạm | `sqeb.a2` (0xb44ec4 `cmn w8, 0x3e8`): chỉ né và hiện "Xí Hụt" khi `K == −1000`; giả lập: va chạm thứ hai của cùng đòn không làm gì | thêm điều kiện; `K` về −1000 khi né xong: giả lập `kreset.py` (03/12) `K` −1000 → 232 ở T10 → −1000 ở T16 khi `r` 7 → 0 (`sqeb.a_` 0xb5a800), lặp lại mỗi đòn; remake đặt lại ở `Set(Idle)` cùng tick |
| Né của quái | | né lại ở mọi va chạm (giả lập: 7, 5, 3 ra, 7, 7, 1 về, lần nào cũng vậy) | đúng sẵn |
| Đích lao, tốc độ lao | | người chơi `f = đối.x + đối.w/2 − 84`, `L = đáy đối − 81`, `e = max(5, \|Δx\|/2)`, `M = \|Δy\|/2`; quái `f = đối.x + đối.w/2 − 10`, `K = đáy đối`, `e = \|Δx\|/2`, `J = \|Δy\|/3` (`sqfk.b` 0xc63974) | đúng sẵn |
| Nhảy về | | trạng thái 5: tick đổi không dời; 2 tick `y = O − 10`, tick tới nơi `y = O` | đúng sẵn |
| Hộp quái | rộng = động tác đứng × 0,5 | `sqfa.b_` (0xc307d0) đặt `C, D` = hộp động tác / `sqdx.c`; giả lập `c` = 2: Gà Điên 117 × 71 mọi động tác, Sơn Tặc 83 × 80 (động tác 1: 129 × 90) | đúng ở bậc 2 (hộp đổi theo động tác chưa làm, Còn mở) |
| Chỗ đứng | `BattleGeometry.Spot` | `sqll.layout8` (0x11bb1b4) giả lập: 1068 × 500, u 48 → q[6..11] = (282, 252, **232**, 820, 850, **860**; y 420); 984 → (240, 210, 190, 778, 808, 818); bậc 3 → không cộng −60/+32 | khớp, không sửa |
| Tỉ lệ `O[bên]` | `BattleViewSpec.Open.FighterScale = 1` | `sqll.b9` (0x11be338) = `o.sqo.a(IF)F`(phần trăm "Nhân vật", giới hạn từ `o.sqo.a(IIIIIIZZ)F` theo hộp): giả lập 50/100/150/200 % → 0,5/1/1,5/2 (giới hạn ≈ 3,2); mặc định 100 % → 1 | không sửa (thuộc BattleViewSpec) |
| Tia trúng đòn | không có khi ăn kiếm | tối đa 15 `sqlc` từ bể chung 25, gốc ở **mép ruột thanh máu theo tỉ lệ máu** bên bị đánh, xem [Tia trúng đòn](#tia-trúng-đòn-commhsqlc) | `HitSpark` + `SparkPool` (`BattleStage.Sparks`) |
| Bóng dưới chân | không vẽ | `sqcg.a` (0x9477d4): ảnh `sqh.G` = "99099", tệp ÷ 2 = 38 × 8, tâm `x + w/2 ∓ 6`, đỉnh `đáy − 2`, neo 17; không nảy khi nhảy về | vẽ `characters/99099.png` 38 × 8, lệch 6 (sửa 03/12) |
| `blood_throw` | không vẽ | đọc `getWidth/getHeight` (0x11de814, 0x11deba0) nhưng giả lập `a_27` với `e` = 1…10, `d` = 0/1 không thấy lời vẽ nào | Còn mở |

### Tia trúng đòn (`com.mh.sqlc`)

`sqll.a34(bên bị đánh, n, z)` (0x11f743c), giả lập:

- `e`, `f`, `aa`: xem [Bộ đếm `sqll.e`](#bộ-đếm-sqlle-và-phản-ứng-của-bên-bị-đánh) (`e` giữ số nhỏ, `f` = phần dư khi dư hơn 5).
  `d = bên` (0x11f9354), dùng cho [giữ thanh](battle-screen.md#giữ-thanh-khi-bị-đánh-sqlld-sqlll) và cho người phản ứng `a[d]`.
- Bể `j` = 25 `sqlc` (tấm `9209`, động tác 1) **chung cho cả hai bên** (hàm dựng `sqll`, jadx `sqll.java:284`). `a34` bắn vào chỗ
  trống (`y()` = false), tối đa 15 (`captures/evidence-hb/n2-fix/struck_pool.out`: 0 / 5 / 12 / 20 / 25 chỗ bận → 15 / 15 / 13 / 5 / 0
  tia mới).
- Gốc `x0 = sqll.a33(q, bên == 1, sqce.m(), sqce.l())` (0x11f6d34), `y0 = q.y + q.h/2`, `q` = `q[3·bên]` = **hộp thanh máu** (`sqll.a17`
  0x11d37ac: (khung.x + 15, khung.y + 32, 177, …), bên phải lật bằng `o.sqb.a`). `sqce.m()` = `sqcc.t` = máu hiện tại, `sqce.l()` =
  `sqcc.s` = máu tối đa (cùng cặp `sqll.a37` đưa vào `sqoy.a` của thanh máu). `a33`: `c = clamp(hiện, 0, tối đa)`,
  `w = q.w·c/tối đa` (tối đa 0 → `w = 0`; nhân, chia **32 bit**: `mul w8, w22, w8` 0x11f7180, `sdiv w8, w8, w21` 0x11f7184,
  `captures/evidence-hb/review/a33_mul.dis`, nên `HitSpark.Edge` giữ phép `int`, tràn như game khi máu tối đa trên ~12 triệu); bên 0 `q.x + w`,
  bên 1 `q.x + q.w − w`. Tức **mép ruột thanh máu**; chỉ trùng đầu ngoài khi máu
  đầy. Giả lập (`struck_origin.out`, `a33.out`): bên 1, 250/1000 → 4133 = 4000 + 177 − 44; bên 0, 600/1000 → 1106; `z` của `a34` không
  đổi gốc.
- Mỗi tia: đích `(x0 − 5 + rand(80), y0 + nextInt() % 100)` (`sqtf.a()` = `Random.nextInt()` 0x1966200, có dấu), `sqlc.a(x0, y0, đíchX,
  đíchY, n − 5)` rồi `g(rand(10))` (`sqfa.g` 0xc2f0a0 đặt bước `o`).
- `sqlc.b_` (0x11045d0), giả lập từng tick (`fall.py` → `fall_*.out`):
  - **chờ**: `b−−`, không dời, ẩn (`a_4` 0x1108ef0 không vẽ khi còn chờ); tick `b` về 0 thì hiện, chưa dời;
  - **bay**: mỗi tick `r = max(1, |p − A|/4) + rand(2)`, `s = max(1, |q − B|/8) + rand(2)` (gọi `rand(2)` cả khi đã tới trục đó), rồi
    `sqlc.c(p, q, r, s)` dời `A`, `B` tối đa `r`, `s` và kẹp ở đích (0xc63410 → `g` 0xc63c8c, `h` 0xc64cb4); tới khi **cả hai** trục tới;
  - **tick tới nơi**, ngay trong tick đó: `p = A + rand(20)`, `q = B + 40 + rand(100)` (`add w8, w8, 0x28` ở 0x11073f4, `mov w9, 0x64` ở
    0x11073ec, `rand(100)` ở 0x11074cc, cộng ở 0x11074f8), `r = max(1, |p − A|/14) + rand(2)`, `s = max(1, |q − B|/10) + rand(2)`,
    `sqlc.a = 1`, rồi **dời thêm một lần**;
  - **rơi**: mỗi tick `r++`, `s++` (không gọi `rand`), rồi dời; tick tới `(p, q)` thì `F = 0` (tắt, không vẽ).
  - Ví dụ (602, 645) → (640, 690), chờ 10: mọi `rand` = 0 → T34 (640, 694), rơi 699, 705, 712, 720, 729, tắt T40 ở 730;
    `rand(2)` = 1, `rand(20)` = 7, `rand(100)` = 33 → T25 (642, 698) đích (647, 763), tắt T31.
- **Bước hình có tiến**: `sqll.a_30` (0x11edf18) gọi `j[i].a_()` = `sqfa.a_()` (0xc31af4) mỗi tick, kể cả lúc còn chờ, nên `o` đi từ bước
  `rand(10)` ban đầu qua hết bảng 13 tick của động tác 1 rồi **lặp** (cờ lặp 1; giả lập `lc_adv.py`: `o` 3 → 12 → 0 → …).
- Remake (01/12): `HitSpark` theo đúng `b_` ở trên (`BattleFighterSpec.Spark`: `DriftX` 20, `Floor` 40, `FallSpread` 100, `FallX` 14,
  `FallY` 10); bể chung `BattleStage.Sparks` (`SparkPool`, 25 chỗ, tối đa `Count` = 15 mỗi đòn); gốc `SidePanelView.HpEdge`
  (`HitSpark.Edge` = `a33`) theo máu mô hình đã áp lên khung. Tia chạy trong pha `sqll.a_` của `BattleStage.Step`, sau `Skills.Step`.
  Bản trước: gốc luôn ở đầu ngoài thanh máu, mỗi bên một danh sách không giới hạn, rơi thẳng `đích + 4` rồi 5, 6, 7… tới `đích + 40`
  (chỉ đúng khi mọi `rand` = 0).

### Bóng dưới chân (`com.mh.sqcg`)

`sqeb.a_13` (0xb513b0) vẽ bóng trước nhân vật: `sqcg.a(sql, G, G.x + ox, J)` (0x9477d4, giả lập) gọi
`sqj.b(sql, sqh.G, G.x + G.w/2 ± ox, J, 17)` (0x94863c), `J = đáy − 2` (`sqeb.a_12`). `sqh.G` = "99099"; file
`characters/99099.png` 77 × 17 (hình elip xanh đậm). REA tĩnh 03/12 (giả lập `sqcg.py`, `sqj_e.py`, `sql_a37.py`):

- `sqcg.a1` 0x9477d4: `d = sqj.c(G)` (0x947aac) = rộng ảnh tầng; lệch `ox = sqh.c16(4, d, 26)` (0x947f74), `sqh.c16` 0x1d6452c =
  `Math.round(a·b/c)` → `round(4·38/26)` = **6**. `G.v()` = `sqfa.h` (0xc2fe90): `h == 2` (bên 0, lật gương; jadx `sqeb` dòng 82/84) thì
  **trừ**, khác thì cộng.
- `sqj.e2` 0x1e060dc: cỡ vẽ = `sqh.a15(tầng, cỡ tệp / sqk.c(), sqc.b)`; `sqk.c()` = 2 trên máy (Frida 30/11) → 77 × 17 thành **38 × 8**
  (chia nguyên). `sql.a37` 0x2583254 vẽ đúng `d × e`.
- Bảng "26 × 4" cũ là số `c` (26) của `sqh.c16` và hằng 4, không phải cỡ ảnh.

Remake: `BattleGeometry.Shadow(fileW, fileH, side)` (`BattleFighterSpec.Shadow.Tier`, `Shift`, `Basis`), `FighterView.Place` phóng theo
"Nhân vật". Quái không có bóng riêng (`sqed.a_13` 0xb7bcb0 chỉ vẽ tấm).

### Vết chém (`sqee`)

Cờ `flags[2]` = 3 của người chơi: `sqeb.a1` gọi `sqa.i16` (0x6d82f8) ở 0xb42bc4 rồi nạp 13 tick chờ (0xb42c1c); `i16` gọi
`sqee.c(x, y)` (0x6d8f24) với x = tâm hộp ± 5 (trừ ở bên 0, cộng ở bên 1, 0x6d8c54–0x6d8c5c), y = đáy hộp + 11 (0x6d8f1c). `sqee`
(hàm dựng Java): ảnh `sqgp.w` = 1003003, hộp 95 × 62, neo 33 (giữa-đáy); clinit 0xb897c8 dựng bảng khung và bảng tick giống `sqei`
của kỹ năng kiếm: vùng `(0,0,95,11 | 0,54)`, `(0,11,95,19 | 0,43)`, `(0,30,95,43 | 0,17)`, `(0,73,95,34 | 0,7)`, tick
`{0,0,1,1,2,2,3,3,3}`; hết bảng thì tắt (`b_2` 0xb892f8). Vẽ trong `sqeb.a_13` (0xb5332c) sau chữ `p`, trước khiên `o`. Remake:
`FighterView` vẽ khi nhận mã 3 (`BattleFighterSpec.SlashMark`), đã sửa 30/11 đêm.

### Dáng vung đòn là động tác 2 (chém)

`sqll.c6` (0x11b2afc) gọi `sqbr.a/b/c/e/d/f` theo thứ tự đó, kết quả vào biến cục bộ theo thứ tự gọi (`b19` hàng 1 ở `[sp+0x70]`,
`c20` hàng 2 ở `[sp+0x68]`), nhưng lúc nạp đối số cho `new sqeb(bên, s, t, u, w, v, x, …)` thì `t ← [sp+0x68]` (0x11b9c88) và
`u ← [sp+0x70]` (0x11b9ca0), tức thứ tự **(a, c, b, e, d, f)**. Vậy `t` (trạng thái 1, vung đòn lặp) là **động tác 2** của `.meta`
(dáng chém, 4 khung) với bảng `b` `{0,0,1,1,2,2,3,3,3}`; `u` (lao tới, bước lên sau né) là **động tác 1** (dáng chạy) với bảng `c`
18 bước. Giả lập `sqeb.b(int)` 0xb499a4 trên người chơi do `sqll.c` thật dựng: `b(1)` → hàng 2, `b(2)` → hàng 1
(`captures/evidence-lunge/settle/o_b_int.out`). Bản cũ của mục này (động tác 1 cho vung) sai vì truyền theo thứ tự gọi (sửa 02/12,
checklist 12). Test `FighterRigTests` chạy từng tick và xác nhận rig vẽ đủ 4 khung khi vung.

### Thú cưng trong trận (`com.mh.z.sqc`)

Giả lập 01/12 (scratchpad `fix08b/emu/zca2.py`, `sqi.py`), chạy thật `z.sqc.a(II)` 0x2073668, `z.sqc.a()` 0x2074cbc và `z.sqi.a(sqj, sqp, Z)`
0x209dec0 với `sqp` = null, `sqjp.a()` = đúng (bậc 2) [bin-native, giả lập]:

- **Dựng** khi `com.mh.z.sqq.a(sqcc.au)` (mã thú): `new z.sqc(mã, idChủ, bên == 1, cánh)` (jadx): `sqj.g` = quay trái = `bên == 1`, `sqj.e` = chủ
  có cánh, `sqj.d = 0` (đứng), tốc độ `sqjp.a(4)`, tầm `536870911` (không bao giờ dịch chuyển vì xa).
- **Đặt** chỉ ở `sqeb.a_(x, y)` 0xb4fb90: `P.a(x + G.w/2, y)` (giữa hộp, chân). Cú lao đổi `G` trong `sqeb.a1` mà không gọi `a_(II)` nên
  thú không theo.
- **Vị trí** (chủ (300, 400)): thú đi x = 300 ∓ 48 (chủ có cánh ∓ 96), y = 400; thú bay x = 300 ∓ 75 (có cánh ∓ 108), y = 380 (chân − 20).
  Sau lưng chủ: bên 0 lùi sang trái. Đứng yên mọi tick (dx = 0 vì chủ không đổi).
- **Mỗi tick** `sqi.a(sqj, null, sqd.d())` rồi `z.sqd.a(sqi.c(), yên = 1, sqi.e())`; hướng = `sqj.g`. Không dò đất (`sqp` = null), đất = chân chủ. Nên thú
  **cũng ngủ trong trận** như trên bản đồ: thú đi vào ngủ ngay, thú bay lượn xuống chân chủ (380 → 400, mỗi tick 2) rồi ngủ, dậy thì lượn lên lại
  ([Động tác](character-sprites.md#thú-cưng-động-tác)). Đo 04/12 (giả lập, 1900 tick): 9300/77 ngủ ở tick 964, 9301/12345 nghỉ 1565, ngủ 1575, dậy 1855. [Đo code]
- **Vẽ** trong `sqeb.a_13`: bóng → thú → nhân vật, cùng ma trận phóng của `sqll.a11` như bóng.

Remake: `Core/Pet/BattlePet.cs` (đặt chỗ bằng `PetFollow.Distance`, `PetSpec.Follow.Hover`; mỗi tick `PetFollow.Settle(chân, đangNgủ)` rồi
`PetAnimator.Tick(Idle, true, Follow.Grounded)`),
`FighterView` dựng `PetView` của bản đồ trong nút "Pet" giữa "Shadow" và "Body", phóng `k` quanh chân như bóng. Thú trên bản đồ giữ nguyên.
Chạy `PetFollow.Step` với bản đồ null không dùng được: hàm đó coi chủ là "trên không" (đất = MaxValue) nên lệch với binary.

## Lớp và dữ liệu

### `com.mh.sqa` (cha chung)

`sqa extends sqfk` (`A, B` toạ độ, `C, D` cỡ, `E` neo, `F` đang hiện). Trường của `sqa` [bin-Java, nghĩa bin-native]:

| Trường | Nghĩa (đọc từ hàm dùng nó) |
|---|---|
| `a` (`sqa`) | đối thủ đang đứng đối diện; `sqll.a2` gán `a[0].a(a[1])`, `a[1].a(a[0])` (0x1171718, 0x1171cac) |
| `b` | bên (0 trái, 1 phải); hàm dựng `sqa(int)` |
| `c` | đang lao tới (true) hay đang về / né (false) |
| `e` | tốc độ ngang mỗi tick khi lao / về / né |
| `f` | đích x khi lao / né |
| `g` | bộ đếm tick tối thiểu của một đòn: `max(n, 11)`, giảm 1 mỗi tick; tới 0 mới được về |
| `h`, `i` | đòn hoãn: `i` đếm ngược (13), về 0 mà `h == 2` thì `a()` + `b(h)` |
| `j`, `l`, `k` | cờ đòn: trượt / đỡ / nặng (xem [Cờ của đòn](#cờ-của-đòn)) |
| `r` | trạng thái hiện tại (số truyền vào `b(int)`) |
| `s`, `t` | `s`: đã phát âm va chạm trong vòng vung này (`c()` chỉ phát khi `s` sai); `t`: bước của tick trước, để biết động tác vừa quay vòng |
| `u` | phát thêm âm `boss_tiger_roar` khi lao (`sqa.a()` 0x6d4d2c) |
| `m` (`sqec`) | lửa giận, tấm `9200` |
| `n` (`sqee`) | vết chém 95 × 62, ảnh `sqgp.w` (1003003) |
| `o` (`sqdz`) | khiên, tấm `9207` |
| `p` (`sqnn`) | chữ ảnh "Xí Hụt" / "Đỡ đòn" / "Hồi sinh" |
| `q` (`sqno`) | hộp đang đứng, cập nhật mỗi tick bằng `(G.x, G.y)` |

Hàm native của `sqa` (thứ tự đăng ký = thứ tự khai báo Java) [bin-native]:

| Hàm | Địa chỉ | Việc |
|---|---|---|
| `a()` | 0x6d4d2c | phát âm `atk_dash`; `u` đúng thì phát thêm `boss_tiger_roar` |
| `a(int)` | 0x6d58fc | gọi mỗi tick ở trạng thái 1 với bước `n` (trước khi tiến): `sqfp.c(t, n)` 0xc7dccc = `n < t` (vừa quay vòng) thì `b()`; luôn `t = n` |
| `b()` | 0x6d5314 | `s = false`, `t = 0`, phát **`atk_swing`**; gọi khi tới nơi (trước `b(1)`) và mỗi lần vung quay vòng (giả lập `f_heavy_trace.py`) |
| `c()` | 0x6d6140 | nếu `s` sai: `s = true`, phát `sqfp.a(j, l, k)` = `atk_miss` / `atk_block` / `atk_hit_heavy` / `atk_hit` (0xc7cc48, bảng chuỗi `sqfp` chỉ số 23–26) |
| `h()` | 0x6d7604 | lửa giận `m.a(cx ± 5, đáy + 11, …)`: `cx = x + w/2`, cộng 5 khi bên 1, trừ 5 khi bên 0 |
| `i()` | 0x6d82f8 | vết chém `n.c(cx ± 5, đáy + 11)` |
| `j()` | 0x6d8fe0 | khiên `o.c(cx ± 5, đáy + 11)` |
| `a(String)` | 0x6d9cc8 | chữ `p.a(text, x + w/2, y + 20)` |
| `a(sqa)` | 0x6da638 | gán đối thủ `a` |

### Người chơi: `com.mh.sqeb`

Hàm dựng [bin-Java]: `sqeb(bên, ci1…ci6, sqnm, sqew, int, long)`, `s = ci1, t = ci2, u = ci3, v = ci5, w = ci4, x = ci6`, `y = sqnm`,
`N = sqew`; `H = {−10, −10, 10, 10, 0, 0, 0, 0, 0}`, `K = −1000`; bên 0 thì `G.e(2)` (lật gương), bên 1 `G.e(0)`; `b(0)`;
`p = new sqnn()`, `p.a(20)`, font `sqey.G`; `q = sqno(G.x, G.y, G.w, G.h)`. `P = new com.mh.z.sqc(…)` khi `com.mh.z.sqq.a(int)` đúng.

Các `sqci` do `sqll.c6` (0x11b2afc) dựng bằng `sqbr` (xem [battle-screen](battle-screen.md#hai-nhân-vật-trong-trận)):

| Trường | Động tác `.meta` | Bảng tick (`sqci` tĩnh) | Dùng ở trạng thái |
|---|---:|---|---|
| `s` | 0 (đứng) | `a` (10 + 8 tick, lặp) | 0 |
| `t` | 2 (4 bước, chém) | `b` `{0,0,1,1,2,2,3,3,3}` = 9 tick | 1 (vung đòn) |
| `u` | 1 (6 bước, chạy) | `c` = 6 bước × 3 tick = 18 tick | 2 khi lao tới, 7 khi bước lên sau né |
| `w` | 7 (1 bước) | `d` 9 số 0 = 9 tick | 3 (trúng đòn), 8 |
| `v` | 9 (1 bước) | `f` 5 số 0 | 5 (về), 7 khi lùi né |
| `x` | 8 (1 bước) | `e` `[0]` | 4 (thua) |
| `y` (`sqnm`) | 6 (3 bước) + quả cầu `9210` | xem [Tư thế niệm chú](#tư-thế-niệm-chú) | 6 |

`sqnm` được dựng với hằng **6** ở đối số int đầu của hàm dựng `sqci` (`mov w8, 6` 0x855288 → `[x29, −0x78]`, `new sqnm` 0x855cc8 trong
`sqbr.a24`), cùng chỗ các bộ dựng khác truyền số động tác [bin-native].

#### Đổi trạng thái

**Đổi trạng thái** `sqeb.b(n)` (`b7` 0xb499a4) [bin-native]: gán `i`, `r = n`, rồi chọn hình `G`:

| `n` | `G` |
|---:|---|
| 0 | `s` |
| 1 | `t` (có `sqew` thì nó cũng đổi động tác) |
| 3 | `w` |
| 4 | `x` |
| 6 | `y` |
| 7 | `c` đúng → `u`, sai → `v` |
| 8 | `w` |
| còn lại (2, 5) | `c` đúng → `u`, sai → `v` |

Sau đó hình mới nhận vị trí của hình cũ (`G.a_(x, y)`), `sqew` lật theo `G.v()`, và `G.g(…)` đặt lại bước đầu.

Giả lập 02/12 (`captures/evidence-lunge2/rea/r_b.py`, `r_b.out`, `r_b0trace.out`; gọi `b(n)` từ mỗi trạng thái 0, 1, 2, 3, 5, 7 với
`i = 5`) [bin-native]:

- **Mọi** `b(n)` của `sqeb` ghi `i = 0`: nộ/chém đang chờ (`i > 0`, `h = 2`) bị huỷ khi trạng thái đổi. Vì thế đòn nộ hay chém tới
  lúc đang nhảy về (`r = 5`, T38/T39) chỉ bật lửa giận / vết chém, còn `b(0)` lúc về tới nơi xoá `i` nên không lao.
- `b(n)` cùng trạng thái vẫn đặt lại bước (`G.g(0)`), ví dụ `b(3)` khi đang `r = 3` → bước 0.
- **`b(0)`** không đặt bước 0 mà `G.g(sqtf.a(sqci.a[0].length))` = `G.g(sqtf.a(18))` (`r_b0trace.out`: `LEN … = 18`, `CALL static
  com.mh.sqtf.a(I)I(18)`, `g(I)V(7)` với stub trả 7). `sqtf.a(n)` = `sqtf.a.nextInt(n)` trên `java.util.Random` tĩnh (`r_sqtf.out`).
  Tức mỗi lần đứng lại (sau trúng đòn, né, về) nhân vật bắt đầu ở một tick ngẫu nhiên 0–17 của bảng đứng.
- `sqed.b(n)` (0xb6dac4) khác: không đụng `i`, không gọi `sqtf`; `b(n)` cùng trạng thái **không** đặt lại bước (`o` giữ 4), khác
  trạng thái thì bước 0.

- **Hàng chỉ chọn trong `b(n)`**: `sqeb.a(n, …)` (0xb3f6d4) chỉ ghi `c = true`, không gọi `b`, nên đòn tới lúc đang lùi né (`r = 7`,
  `c` sai, `G = v` hàng 9) giữ hàng 9 cho tới `b(…)` sau, dù nhân vật đã đổi hướng đi tới đích mới (`evidence-lunge2-verify/claude/runs/
  g_mob_31_10000_20_31_00100_pl.out` A20–T22: hàng 9, x 227 → 230, 233, 236, rồi `b(0)` ở 238).
- **Quái lúc đầu trận**: `sqfa.a(sqdx, 0)` (0xc132bc) đặt `o = −1`; `b(0)` trong hàm dựng cùng trạng thái nên giữ; tick đầu `sqed.a_()`
  → `o = 0` (`captures/evidence-lunge2/rea/r_mobinit.py`, `r_mobinit.out`).

Remake: `FighterMotion.Set` (người chơi: `_delay = 0`, `_pending = 0`, hàng `_playerMotion` chốt theo `_forward` lúc gọi, `Idle` →
`StandStart()` = `rand(18)`; quái: chỉ đặt `Tick = 0` khi khác trạng thái). Quái mới dựng có `Tick = BattleFighterSpec.MobStartTick` (−1);
`FxSheet.StepAt` vẽ bước 0 nếu có khung vẽ trước tick đầu. `rand` là `System.Random` chung của trận (`BattleScreen.Open` → `BattleStage` → `FighterView`), nên chỉ giống
phân bố, không giống dãy số của máy.

**Mỗi tick** `sqeb.a_()` (`a_14` 0xb53794) [bin-native]:

1. `F` sai thì thôi. `g > 0` thì `g − 1`. `i > 0` thì `i − 1`; vừa về 0 mà `h == 2` thì `a()` (âm lao) và `b(h)`.
2. Chạy `m` (lửa giận), `n` (vết chém), `o` (khiên).
3. Theo `r`:

| `r` | Việc mỗi tick |
|---:|---|
| 1 | `a(G.t())` (âm `atk_swing` khi quay vòng); khi `G.t() == len(G.m[G.l]) − 6` (bước 3 của bảng 9 tick): `c()` (âm va chạm), nếu `k` thì `com.mh.sqla.b().a(20)` (rung màn) và `com.mh.sqdb.a()` (rung máy), `k = false` (mọi lần trúng), rồi **`a.a(j, l)`** (đối thủ phản ứng). Khi `G.c_()` (bước cuối) và `g == 0`: `g − 1`, `f = d`, `L = O`, `I = 0`, `e = sqfk.b(f, G.x, 2)`, `M = sqfk.b(L, G.y, 2)`, `c = false`, `b(5)` |
| 2, `c` đúng | `G.c(f, L, e, M)` (dời x thêm `e`, y thêm `M` về đích); tới nơi thì `b()` và `b(1)` |
| 2 hay 5, `c` sai | `G.y = O + H[I++]`; `G.g(d, e)` (dời x về `d`); tới nơi thì `G.y = O`, `b(0)` |
| 3 | `G.c_()` thì `b(0)` |
| 6 | `y.w() == 2` và `y.c_()` thì `b(0)` |
| 7, `c` sai | `G.g(f, e)`; chưa tới mà `e ≥ 3` thì `e − 2`; tới thì `c = true`, `b(7)`, `f = K`, `e = 5` |
| 7, `c` đúng | `G.g(f, e)`; tới thì `b(0)`, `K = −1000` |
| 0, 4, 8 | không làm gì riêng |

4. Luôn: `G.a_()` (sang tick sau của động tác), `P.a()`, `p.a()` (chữ), `q = (G.x, G.y)`.

`sqfa.t()` = `o` (tick trong động tác), `w()` = `l` (động tác), `v()` = `h` (lật), `s()` = `m` (bảng tick) (0xc2f3b0, 0xc317cc,
0xc2fe90, 0xc2dc4c). `sqfk.d_(int)` gán **`B`** (y), `c_(int)` gán `A` (0xc61e68, 0xc61838). `sqfk.b(a, b, n)` = `|b − a| / n`, hoặc 1
khi `|b − a| ≤ n` (0xc63974) [bin-native].

**Đặt chỗ** `sqeb.a_(x, y)` (`a_12` 0xb4fb90): `G.a_(x, y − G.h)`, `d = x`, `O = G.y`, `J = y − 2`, `P.a(x + G.w/2, y)`. Tức `(x, y)` là
**góc dưới-trái** của hộp, `d, O` là chỗ về, `J` là đường bóng [bin-native].

**Vẽ** `sqeb.a_(sql, ox, oy)` (`a_13` 0xb513b0), theo thứ tự [bin-native] (remake: mỗi bên một nút `Player` / `Opponent` trong
`Fighters` giữ `Rage`, `Shadow`, `Body`, `Ball`, `Rage Front`, chữ, `Slash Mark`, `Shield` theo thứ tự này): `m.b` (lửa giận lớp sau) → bóng `sqcg.a(sql, G, G.x + ox, J)`
(ảnh `99099` 38 × 8, neo 17 = giữa ngang + trên, lệch ngang 6 trừ khi `G.v() == 2`; `sqcg.a` 0x9477d4) → `P` (nếu có) →
**`G`** → `m.c` (lửa giận lớp trước) → chữ `p` → vết chém `n` → khiên `o`. Bóng nằm ở `J` cố định nên khi nhảy về chỉ nhân vật nảy.

### Quái: `com.mh.sqed` và `com.mh.sqea`

`sqll.a(sqcc, 1)` (0x1172348) phát một âm rồi `sqll.b(sqcc, 1)` (`b5` 0x1172fe0) dựng `sqed` hoặc `sqea` theo chuỗi so sánh trên
`sqcc.ad` (`w27`: 0x13–0x15, 2/3/7, 0x3f–0x4e, 0x69–0x6b, 1/0xe/0x10, 4/0xc, 5/0xb, 6, 0x11…) [bin-native]. Bảng loại nào ra lớp nào:
Còn mở.

- `sqed(sqdx tấm, bên, …)` [bin-Java]: một `sqfa s` chạy tấm quái, `w = 10`, `y = 11`, `G = −1000`, lật như `sqeb`, `a_(36)` (neo
  đáy-trái), `p = sqnn`, `q = sqno(s)`.
- `sqea` giống thế, thêm một `sqfa v` chạy **động tác 5** của cùng tấm, `v.a(false)` [bin-Java]. Vẽ `v` ở đâu: Còn mở. Remake
  tự làm quái ném động tác 5, nổ động tác 6: [Quái ném hiệu ứng](#quái-ném-hiệu-ứng-động-tác-5-và-6) (khác game gốc).
- **Trạng thái = động tác của tấm**: `sqed.b(n)` (`b2` 0xb6dac4) gán `r = n` rồi `s.b_(n)`; `n == 4` có nhánh riêng; tấm ít động
  tác hơn thì lấy động tác cuối [bin-native].

Tấm trận của quái thường là `<100000 + 10·loại>` + `.fx` số + 9 ([06-map-mobs](events/06-map-mobs.md#ảnh-quái)). Ví dụ [file]:

| Động tác | Gà Điên `100009.fx` | Sơn Tặc `100039.fx` | Dùng khi |
|---:|---|---|---|
| 0 | 234 × 142, 28 tick lặp `{0×7, 1×7, 2×7, 1×7}` | 166 × 160, như bên trái | đứng |
| 1 | 8 tick `{0,0,0,0,1,1,1,1}` | 258 × 180, 8 tick `{0,0,1,1,2,2,3,3}` | vung đòn |
| 2 | 1 khung | 196 × 144, 1 khung | lao tới và quay về |
| 3 | 8 tick, 1 khung | 8 tick, 1 khung | trúng đòn |
| 4 | 12 tick không lặp `{0,−1}×6` | như bên trái | thua |

Neo của mọi động tác trong hai file là 36 (đáy-trái) [file].

**Mỗi tick** `sqed.a_()` (`a_14` 0xb7d340) [bin-native]: `g > 0` thì `g − 1`; `i` đếm như `sqeb`; chạy `m` (lửa giận); rồi theo **động
tác đang chạy** `s.w()`:

| `s.w()` | Việc |
|---:|---|
| 1 | `p()` (0xb84954): `a(s.t())`; **`s.t() == 0`** (tick đầu của động tác 1) thì `c()`, nếu `k` thì `sqla.b().a(20)` + `a()` tĩnh, `k = false`, `a.a(j, l)`. Khi `s.c_()` và `g == 0`: `g − 1`, `f = d`, `e = sqfk.b(f, s.x, 2)`, `c = false`, **quay lưng** (`s.e(0)` bên 0, `s.e(2)` bên 1), `b(2)` |
| 2, 5 | `o()` (0xb826ac): `c` đúng thì `s.c(f, K, e, J)`, tới nơi `b()` + `b(1)`; `c` sai thì `s.c(d, I, e, J)`, tới nơi quay mặt lại (`s.e(2)` bên 0, `s.e(0)` bên 1) và `b(0)` |
| 3 | `s.c_()` thì `b(0)` |
| khác | đang né (`H`): `c` sai thì `s.g(f, e)`, chưa tới mà `e ≥ 3` thì `e − 2`, tới thì `f = G`, `c = true`, `e = 7`; `c` đúng thì `s.g(f, e)`, tới thì `b(0)`, `G = −1000`, `H = false` |

Sau đó `s.a_()`, `p.a()`, `q = (s.x, s.y)`.

#### Quái né

Giả lập 02/12 (`captures/evidence-lunge2/rea/r_dodge.py`, `r_dodge6.out`) [bin-native]: phần né (`H`) chạy **sau** nhánh theo động tác,
mỗi tick, không thay nhánh đó; né chỉ dời `x` và không đổi động tác, nên bước đứng của quái vẫn đếm suốt lúc né. Quái né ở T5 (`G = 743`,
`f = 758`, `e = 5`) rồi nhận lệnh lao ở T6: `sqed.a(n, …)` (0xb727c4) ghi `f = 749` (đích lao, **cùng ô `f` với né**), `e = 1`, `c = true`,
`r = 2`. Tick T6: nhánh động tác 2 → `o()` → `s.c(749, 420, 1, 1)` tới nơi ngay → `b()` (`atk_swing`) + `b(1)`; rồi phần né với `c` đúng:
`s.g(749, 1)` tới nơi → **`b(0)`**, `G = −1000`, `H = false`. Vậy quái đứng lại ở chỗ vừa dừng (749), không vung, không va chạm; `g`
vẫn đếm xuống. Remake: `FighterMotion.StepDodge()` gọi sau `switch` trong `StepMob`.

**Bị trượt lần nữa khi đang né** (`r_mobmiss.py`, `r_mobmiss.out`) [bin-native]: `sqed.a(ZZ)` (0xb77a18) lần đầu ghi `H = 1`, `G = x`,
chữ `"Xí Hụt"`, `f = x ± 15`, `e = 7`, `c = false`; lần sau khi `G ≠ −1000` chỉ ghi `H = 1` rồi thôi: không chữ, không đổi đích, không
đặt lại tốc độ; né chạy tiếp như cũ (x 750, 755, 758, 751, 744, 743, rồi `G = −1000`). Người chơi (`sqeb.a(ZZ)` 0xb44a5c,
`r_plmiss.out`) lần sau khi đang né (`K ≠ −1000`) không đổi gì. Remake: `FighterMotion.Hit` trả về sớm khi `_dodgeX ≠ Away` cho cả hai
bên (quái chỉ giữ `_dodging`).

#### Quái né lúc về chỗ

**Bản làm lại, khác game gốc (12/12).** Né và lao/về chỗ dùng chung đích `f`, tốc độ `e` và hướng `c`. Quái bị trượt (né ra sau
`f = x ± 15`, `c = false`) đúng lúc đang về chỗ (động tác 2, `c = false`, đi tới chỗ đứng), hay vung xong rồi mới về trong lúc đang
né: mỗi tick nhánh động tác kéo `x` về chỗ đứng, phần né kéo `x` ra `f`, cùng tốc độ. Quái đứng yên giữa hai điểm ở động tác lao mãi,
không bao giờ [rảnh](battle-screen.md#hết-trận-dòng-thời-gian), trận treo. Biến thể thứ hai: phần né tới `f` trong lúc về chỗ thì
đặt `c = true`, quái "lao" tới chỗ né cũ và vung với số nhát còn lại `g = −1` (đã trừ ở lúc về chỗ), nên không bao giờ hết vung. Ví dụ
(quái chỗ đứng 700): mình lao tới, quái đánh trả ở x 710, đòn kế của mình trượt; quái né (`G = 710`, `f = 725`), vung xong, về chỗ;
kẹt ở x 715. Thử ngẫu nhiên 200 000 trận chồng đòn: 1 132 lần kẹt với code cũ, 0 với code mới.

Remake: `FighterMotion.DropDodge` bỏ phần né (`_dodging = false`, `_dodgeX = Away`, tốc độ về chỗ tính lại) khi quái bắt đầu về
chỗ (`GoHome`) và ở đầu `StepMob` khi đang về chỗ (lao/lùi với `_forward = false`) mà còn né. Vung dừng khi số nhát còn lại `≤ 0`
(gốc `== 0`). Lưới an toàn thêm: [battle-screen](battle-screen.md#lưới-an-toàn-chờ-hai-người-rảnh). Thử:
`FighterOverlapTests.A_mob_dodging_while_it_walks_home_…`, `Random_overlapping_attacks_and_misses_…`.

#### Quái ném hiệu ứng (động tác 5 và 6)

**Bản làm lại, khác game gốc (18/12).** Game gốc có `sqea.v` chạy động tác 5 của tấm quái nhưng chưa rõ vẽ ở đâu (bảng Còn mở).
Chủ game muốn quái có hiệu ứng riêng (vệt chém, sóng nước) thật sự ném vào người chơi, nên remake tự làm:

- Chỉ tấm trận có **động tác 5 vẽ được** (ít nhất một bước có mảnh và một tick không âm; `MobThrow.Usable`). Tấm 5 động tác
  (Gà Điên `100009`, phần lớn quái) như cũ. Động tác 7 (nhịp `[-1]` ở mọi tấm đã biết) bỏ qua. Không có động tác 6 thì chỉ bay.
- **Lúc ném**: tick 0 của mỗi vòng vung mà cuối vòng sẽ trúng: lúc tới nơi (`b(1)`) và mỗi lần trúng (`Impact`) trừ lần cuối.
  Vòng dài `L` tick; tick cuối vòng về chỗ khi số nhát còn lại `≤ 0`, mà số nhát giảm 1 mỗi tick, nên vòng có trúng khi số
  nhát bây giờ `≥ L` và động tác vung lặp (`FighterMotion.ThrowIfStrikes`, sự kiện `Throw(L, !trượt)`).
- **Vòng vung ngắn** (19/12): vài quái vung chỉ 1 tick (Hỏa Hầu `100099`, Voi Mập, Quái Điểu…), ném mỗi vòng thì hiệu ứng chớp ngay
  trên mình quái mà không kịp bay. Vòng ngắn hơn 3 tick (`BattleFighterSpec.Throw.MinFlight`) thì bay qua vài vòng, vẫn nổ đúng một
  lần trúng, và cái trước tới nơi rồi mới ném cái sau.
- **Bay** `L` tick (Hổ Tinh 5, Gà Điên 8 nếu có): động tác 5 chạy không lặp từ tick 0 (hết bảng thì giữ bước cuối), đi thẳng từ
  tâm hộp quái lúc ném tới tâm hộp người bị đánh (tính lại mỗi tick, người chơi né/nảy thì theo). Tới nơi đúng tick trúng
  (người chơi đau, âm `atk_hit`). Ví dụ Gà Điên `n = 31` ([dòng thời gian](#quái-ăn-kiếm)): ném tick 2, 10, 18, nổ 10, 18, 26.
- **Nổ**: động tác 6 chạy một lần (độ dài bảng, Hổ Tinh 3 tick) ở tâm người bị đánh rồi tắt. Đòn trượt thì không nổ.
- Tâm hộp ở cỡ nhân vật: `x + w/2`, `y − h·k/2` với `k = BattleGeometry.FighterScale`; hộp động tác vẽ giữa điểm đó, tỉ lệ
  `FxViewSpec.PixelScale · k` như thân quái, lật như quái (quái bên phải nhìn trái, không lật).
- Thứ tự vẽ: lớp `Mob Throws` của `BattleStage` ngay sau `Fighters`, trên cả hai nhân vật (và chữ "Xí Hụt" của họ), dưới tia
  trúng đòn và số sát thương (`Effects.Numbers`). Tối đa 3 hiệu ứng cùng lúc (`BattleFighterSpec.Throw.Pool`; thường 1 bay +
  1 nổ).
- Không đổi luật trận, sát thương, nhịp lượt hay server: chỉ vẽ thêm.

Code: `Core/Battle/Presentation/MobThrow.cs`, `BattleFighterSpec.Throw`, `FighterMotion.Throw`, `FighterView.ShowThrows`.
Thử: `MobThrowTests` (mỗi lần trúng đúng một lần ném, nổ đúng tick trúng với vòng vung 3/5/8 tick và số nhát 11–40; trượt
không nổ; vung không lặp thì không ném; tấm Hổ Tinh `100189` / `100229` ném được, Gà Điên không; vòng 1 và 2 tick bay ít nhất 3 tick, mỗi lúc một cái).

### `com.mh.sqll`: đội, chỗ đứng, thứ tự vẽ

Hàm dựng (jadx fallback, thanh ghi `r4 = 3, r5 = 0, r6 = 5, r7 = 1, r8 = 2`) [bin-Java]:

- `a = new sqa[2]`, `H = new sqa[len(G[0])]` (mọi người bên 0, `sqll.c(…, 0)`), `I = new sqa[len(G[1])]` (bên 1: `sqll.a(…, 1)` nếu là
  quái và `ad > 0`, không thì `sqll.c(…, 1)`). `a[0] = H[0]`, `a[1] = I[0]`.
- `g = sqgp.p` = **`blood_throw.png`**.
- Sáu chỗ `x[i] = {x, o(), w, h}` với x = `0, −30, −50` (trái) và `370, 400, 410` (phải); `w, h` = `m(), n()` của `H[0]` / `I[0]`.
  Đội 3 người: chỗ 0/1/2 (3/4/5) lệch y `+5, −5, +5`; đội 2 người: chỗ 1/2 (4/5) lệch `+5, −5`; 1 người không lệch.
- `U[bên] = (len == 1) ? 2 : (len == 2) ? 1 : 0`.

`sqll.layout()` (0x11bb1b4) ghi `q[i + 6]` cho 6 chỗ theo công thức ở [battle-screen](battle-screen.md#hai-bên-chân-dung-tên-thanh).
`sqll.a(String[] tên, int)` (`a2` 0x116ce20) chọn người đang đánh theo tên (`sqce.j()`), đặt người thứ k bên 0 bằng
`H[k].a_(q[6 + U[0] + k][0], q[6 + U[0] + k][1])`, bên 1 bằng `I[k].a_(q[9 + U[1] + k][0] − I[k].m(), q[9 + U[1] + k][1])`, rồi
`a[bên] = …`, `J[bên] = tên`, `T[bên] = k` và gán đối thủ hai chiều [bin-native]. Không có dời hay mờ khi đổi người.

Vậy (bin-native + công thức `layout`):

- **Gốc toạ độ của `x[i]`**: cộng `(W − 360)/2` theo ngang và `(H − 360)/2` theo dọc (`sqlm.a()` = `sqlm.b()` = 360), cộng độ lệch
  bậc tài nguyên và `i(p.c/8)` như trong `layout`. `y = sqll.o()` = 350 (điện thoại) / 395 (máy tính) cộng `(H − 360)/2`.
- **Neo**: điểm `q` là **đáy-trái** hộp của người bên trái và **đáy-phải** hộp của người bên phải (`sqeb.a_12`, `sqll.a2` trừ `m()`).
- **Tay đôi** dùng chỗ 2 (`x = −50`) và 5 (`x = 410`). Trên 1068 × 500, `u = 48`, nếu độ lệch bậc là −60 / +32: trái
  `X = −50 − 60 − 12 + 354 = 232`, phải `X = 410 + 32 + 12 + 52 + 354 = 860`, `Y = 350 + 70 = 420`. Ví dụ (282, 420) / (820, 420)
  trong battle-screen là chỗ 0/3, chỉ dùng cho người đầu của đội 3 người.

**Vẽ** `sqll.a_(sql, …)` (`a_27` 0x11d7ac0) [bin-native]:

1. Nếu `a[1].e()` là 1, 2 hoặc 5 (`sqeb.e()` trả `r`, `sqed.e()` trả động tác `s.w()`; tức bên phải đang vung, lao hoặc về): vẽ những người không đánh của bên 0, `a[0]`, những
   người không đánh của bên 1, rồi `a[1]` sau cùng. Không thì ngược lại (bên 1 trước, bên 0 sau). Tức bên phải nằm trên khi nó
   đang vung, lao hoặc về; mọi lúc khác bên trái nằm trên.
2. Mỗi người vẽ qua `sqll.a(sql, sqa, …, Z)` (`a11` 0x11c4f34): tỉ lệ `s = O[bên]`; `s ≠ 1` thì ma trận
   `translate(x + w·0,5, cy) · scale(s, s, 1) · translate(−…)` (0x11c7590…0x11c78f0), `cy` qua `a(FF)F` (0x11c6fb0).
3. Rồi: nếu `1 ≤ sqll.e ≤ 10` thì lấy hộp `q[6]` (`d == 0`) hoặc `q[9]` (`d == 1`), và khi thêm `e ≤ 6` mà `!sqjr.a` (đòn không
   trượt) vẽ **`blood_throw`** (`g.getWidth/getHeight`, hằng 5, 6 ở 0x11de858, 0x11debe4). Sau đó luôn vẽ `k[]` (tia động tác 2) rồi
   `j[]` (tia động tác 1); tia hết động tác thì tự ẩn (0x11dc864, 0x11dca48, 0x11dd5cc).

Trong `sqmx.a40` nhân vật nằm sau biển báo và biểu tượng chỉ số, trước hiệu ứng kỹ năng
([battle-skills](battle-skills.md#màn-hình)).

## Cờ của đòn

`sqnc.a8` (0x14c0050) đọc `sqsz.C` = `flags[2]` của `s2c/19` (bảng nhảy 0x5c853c) và đặt cờ của `sqjr` [bin-native]:

| `flags[2]` | Cờ `sqjr` | Sang `sqa` | Âm `c()` | Hình |
|---:|---|---|---|---|
| 1 | `d = e = true` (`sqjr.a(Z)` 0x1024cfc) | `k` | `atk_hit_heavy` | `sqla.b().a(20)` lúc va chạm; chữ số tím/xanh lá ([Chữ nổi](battle-screen.md#chữ-nổi-sát-thương-hồi-máu)) |
| 2 | `a = true` | `j` | `atk_miss` | bên bị đánh lùi né + "Xí Hụt"; không vẽ `blood_throw` |
| 3 | `g = true` | (5. đối số) | theo cờ khác | `sqeb`: vết chém `sqee` rồi hoãn 13 tick; `sqed` bỏ qua |
| 4 | `h = true` | `l` | `atk_block` | khiên `9207` + "Đỡ đòn" (chỉ `sqeb`) |
| khác | đều sai | | `atk_hit` | |

Thêm `sqjr.f` = "nộ đầy" của bên ra đòn chụp trước khi áp (`sqce.p()`, 0x14c4b54) [bin-native]. `sqll.a34` truyền
`a(n, jr.a, jr.e, jr.f, jr.g, jr.h)` rồi xoá `jr.e`, `jr.f` (0x11fe1fc, 0x11fe544).

## Ra đòn

### Ai gọi

`sqmx.a(bên, n, m, z)` (0x1453db0) = `sqll.a(bên, n, z)` (`a34` 0x11f743c) rồi `sqll.g(m)` [bin-native]. Trong `sqll.a34`:

- `aa = z`; cập nhật bộ đếm tia `e` (= `n`, gộp với số cũ qua `f`), `d = bên`.
- Tối đa 15 tia `j[]` (tấm `9209` động tác 1, 13 tick) trong hộp `q[bên == 0 ? 0 : 3]`: gốc `(x, y)` với `x` = `sqll.a([I, Z, II)`
  (0x11f6d34) và `y = q[1] + q[3]/2`, đích `(x − 5 + rand(80), y + rand() % 100)`, mỗi tia chờ `rand(10)` (`sqlc.a(IIIII)` 0x1102e34,
  `g(I)`). Bước mỗi tick của tia tính bằng `sqfk.b(…, 20)` (0x11038b0, 0x1103edc).
- **`z` đúng thì người của bên kia ra đòn**: `bên == 1` → `a[0]`, `bên == 0` → `a[1]` (0x11fb5e0…0x11fde40).

Chỗ gọi `sqmx.a(…, true)` đã thấy [bin-native]:

| Chỗ | Lời gọi | Khi nào |
|---|---|---|
| `sqmx.a56` (0x1440a44) | `sqmx.a(1 − j, 36, 26, true)` | mỗi đoạn có bit 0 (`kiếm`, `sqkt.g = 1`); `j = sqnc.j` là bên vừa tráo, `w21 = (j + 1) % 2` (`subs` 0x1437518) |
| `sqef` tick (0xb8ffac) | `sqmx.a(1 − bên, 34, 24, true)` | kỹ năng kiếm 1003/2005/4004, 10 tick sau khi dùng ([battle-skills](battle-skills.md#kỹ-năng-kiếm-1003-2005-4004)): người dùng lao tới chém; remake `SkillHit.Rush` |
| `sqnc.w69` (0x156bc80) | `sqmx.a(bên, 14, 4, true)` | nhánh log `--- process attack reverse: `; nghĩa: Còn mở |

Kỹ năng thường gọi `sqmx.c(bên, n, m)` = `sqmx.a(…, false)`: chỉ tia và thanh, **không ai lao** ([battle-skills](battle-skills.md#từng-kỹ-năng-trong-a74)).

Bit viên (`sqkt` hàm dựng trong `sqkt.a1` 0x1098e80) [bin-native]: kiếm 1, tim 2, âm dương 4, đào 8, giọt 16, sao 32, vàng 64; Kiếm
lửa (mã 10) cũng là 1.

### Người chơi lao tới (`sqeb.a(n, j, k, f, g, l)`, `a1` 0xb3f6d4)

1. `j = z1`, `l = z5`; `k = k || z2` [bin-native].
2. Đích ngang: bên 1 → `f = đối.x + đối.w/2`; bên 0 → `f = đối.x + đối.w/2 − G.w` (mép hộp mình chạm giữa đối thủ). Đích dọc
   `L = đối.y + đối.h − G.h` (đáy bằng đáy).
3. Đang rảnh (`i < 1` và `r` là 0 hoặc 6): `e = max(5, sqfk.b(f, G.x, 2))`, `M = sqfk.b(L, G.y, 2)`.
4. `g = max(n, 11)`, `c = true`.
5. <a id="lửa-giận-khi-nộ-đầy"></a>Rẽ: `z3` (nộ đầy) → `h()` (lửa giận) + `i = 13`, `h = 2`; không, `z4` (`flags[2]` = 3) → `i()` (vết chém) + `i = 13`, `h = 2`;
   không, và đang rảnh → **`a()`** (âm `atk_dash`) + **`b(2)`** ngay.

Với `i = 13`, sau 13 tick (520 ms) tick tự gọi `a()` + `b(2)`. Từ `b(2)`: mỗi tick dời `e` ngang và `M` dọc; `e` là nửa quãng nên tới
nơi sau **2 tick** (3 nếu quãng lẻ), nhanh tối thiểu 5 đơn vị/tick. Tới nơi `b()` (âm `atk_swing`) rồi `b(1)`: hàng 2 (bảng 9 tick, lặp),
va chạm ở **bước 3** của mỗi vòng. Số vòng = 1 nếu `n ≤ 11`, không thì 1 + ⌈(n − 11)/9⌉. Về khi động tác ở bước cuối và `g` đã về 0, rồi 2 tick nhảy về (y −10 hai tick theo `H[0], H[1]`).

### Quái lao tới (`sqed.a(n, …)`, `a10` 0xb727c4)

1. `j`, `l`, `k` như trên [bin-native].
2. Đích: bên 1 → `f = đối.x + đối.w/2 − w` (`w = 10`); bên 0 → `f = đối.x + đối.w/2 − s.w`. `e = sqfk.b(f, s.x, 2)` (không có mức
   tối thiểu). `K = đối.y + đối.h`, `J = sqfk.b(K, s.y, 3)`.
3. `g = max(n, y)` với `y = 11`; `c = true`; quay mặt về đối thủ (`s.e(2)` bên 0, `s.e(0)` bên 1).
4. Không nộ đầy và `i < 1` → `a()` + `b(2)`; nộ đầy → `h()` + `i = 13`, `h = 2`. Cờ `flags[2]` = 3 không dùng ở quái.

## Bị đánh

`a.a(miss, block)` chạy ở tick va chạm của bên kia [bin-native]:

| Lớp | Bình thường | Đỡ (`block`) | Trượt (`miss`) |
|---|---|---|---|
| `sqeb` (`a2` 0xb44a5c) | `b(3)`: động tác 7, 9 tick, rồi `b(0)` | `j()`: khiên `9207` ở `(cx ± 5, đáy + 11)`; chữ `"Đỡ đòn"` (`txt_block`) ở `(x + w/2, y + 20)` nếu `p` rảnh | `K = G.x` (nếu −1000); `f = G.x − 10` (bên 0) / `+ 10` (bên 1); `e = 5`; `c = false`; `b(7)`; chữ `"Xí Hụt"` nếu `p` rảnh |
| `sqed` (`a11` 0xb77a18) | tấm có hơn 3 động tác thì `b(3)` | không có nhánh (cờ thứ hai bỏ qua) | `H = true`; `G = s.x`; `f = s.x − 15` (bên 0) / `+ 15` (bên 1); `e = 7`; `c = false`; chữ `"Xí Hụt"` nếu `p` rảnh |

Lùi né của `sqeb`: 10 đơn vị với bước 5, 3, 1, 1 (bốn tick, động tác 9) rồi bước lên 5/tick (hai tick, động tác 2). Của `sqed`: 15
đơn vị với bước 7, 5, 3 (ba tick) rồi 7/tick (ba tick). Chữ ảnh `sqnn`: sống **20 bước** (`p.a(20)` của hàm dựng), bay lên 1 đơn vị mỗi bước,
neo ghi một lần lúc đặt; "p rảnh" = `!p.b()`, chữ cũ đã tắt (giả lập 02/12, remake `FighterText`)
([battle-screen](battle-screen.md#chữ-nổi-sát-thương-hồi-máu)).

Cùng lúc ra đòn (không phải lúc va chạm) bên bị đánh đã có tia `9209` và bộ đếm `sqll.e`; `blood_throw` vẽ khi `e ≤ 6`.

### Bộ đếm `sqll.e` và phản ứng của bên bị đánh

Giả lập 02/12 (`captures/evidence-hb/h57/`, mã máy thật, người là bản ghi lời gọi) [bin-native]:

- **Ghi** (`sqll.a34` = `sqll.a(bên, n, z)`, 0x11f743c; `a34_grid.out`, 239 dòng): `aa = z`; `e ≤ 0` (0x11f813c) → `e = n`, `f = 0`;
  `e > n` → `f = e − n`, `e = n`; còn lại `f = n − e` nếu `n − e > 5` (`cmp w8, 5` 0x11f8fd0), không thì `f = 0`. `f` cũ bị ghi đè.
- **Đếm** (`sqll.a_30` 0x11e6dc0, **sau** `H[k].a_()` và `I[k].a_()` của các người, trước cổng giữ thanh): `e ≥ 1` (0x11e8364) → `e−−`;
  rồi `e == 9` (0x11e8d3c) mà `aa` sai (0x11e9088) và `a[d].e() ≠ 3` (0x11ee92c; `sqeb.e()` = trạng thái `r`, tức chưa ở trạng thái trúng
  đòn) → **`a[d].a(jr.a, jr.h)`** = phản ứng bị đánh như ở bảng trên (thường là `b(3)`; trượt thì lùi né, đỡ thì khiên). Về 0 thì
  `f > 0` → `aa = true`, `e = f`; không thì `aa = false`, `e = 0`; rồi `f = 0` (`e_probe_f.out`). Phần nối `f` vì thế không phản ứng lần
  hai.
- Ví dụ (`react_e2e.out`): `a34(1, 15, false)` → phản ứng ở tick 6 (`e` 10 → 9); `a34(0, 32, false)` → tick 23; `a34(1, 36, true)` (ăn
  kiếm) → không bao giờ (người kia lao tới, va chạm của nó gọi phản ứng); `n < 10` thì `e` không đi qua 9 nên không phản ứng.
- Vậy đòn kỹ năng thường (`sqmx.c` = `z` sai, "không ai lao") vẫn làm bên bị đánh trúng đòn, `n − 9` tick sau lúc ra đòn.
- **Người đã thua vẫn phản ứng** (giả lập 02/12, `captures/evidence-hb/review/react_dead.py`): cổng ở 0x11ee92c chỉ bỏ trạng thái 3
  (`e_probe_r.out`: `e()` = 4 vẫn gọi `a(ZZ)`). `sqeb.a(ZZ)` (`a2` 0xb44a5c) không đọc `r`: mọi `r` 0–6, kể cả 4, đều `b(3)` (trúng),
  `b(7)` (trượt) hoặc `j()` (đỡ) như nhau (`react_dead_sqeb.out`). `sqed.a(ZZ)` (`a11` 0xb77a18) với `r` = 4 chỉ xét số động tác của tấm
  (`s.s().length` = 5 > 3) rồi `b(3)` (`react_dead_sqed.out`). Vậy nếu phản ứng tới sau `sqll.h` thì người thua cũng trúng đòn rồi đứng
  lại; remake giữ đúng như thế (`BattleStage.React` chỉ bỏ `Hurt`). Lúc gọi `Die()` so với tick phản ứng phụ thuộc người gọi `sqll.h`,
  vẫn Còn mở (B15).

Remake (02/12): `Core/Battle/Presentation/HitCount.cs` (`Left` = `e`, `Queued` = `f`, `Rush` = `aa`) ở `BattleStage.Count`; `BattleStage.Struck(bên, n,
m, rush)` gọi `Count.Struck(n, rush)` (ăn kiếm và đòn lao của kiếm kỹ năng `rush = true`); `BattleStage.Step` chạy người rồi
`Count.Step()`, đúng lúc thì `FighterMotion.Hit(cờ = trượt, cờ = đỡ)` cho người bên `Hold.Side` nếu chưa ở `Hurt`. Cờ là `MoveFlag`,
cờ của gói đòn mới nhất (`sqnc.a8` ghi lại `sqjr` ở mọi gói). Hằng `BattleFighterSpec.React` (`At = 9`, `QueueMin = 5`).

**Không có**: dời nhân vật khi trúng đòn (ngoài lùi né khi trượt), nháy đỏ, đổi màu, rung, chậm. `sqeb.a_13` và `sqll.a11` không có
`setColor`; ma trận duy nhất là phép phóng `O[bên]` [bin-native].

## Tư thế niệm chú

- `sqnc.a46` (xử lý `s2c/20`) [bin-native]: phát âm `sqfp.c(mã)` (0x1531c24) = `skill_cast_fire` / `skill_cast_lightning` /
  `skill_cast_ice` theo `mã / 1000` = 1 / 2 / 4 (giả lập `sqfp.c` 0xc7bdf4; tệp `audio/sfx/sfx_skill_cast_*_01.wav`; remake
  `SkillScript.CastSound`); rồi `a[1].b(z)` nếu bên dùng là 1, không thì
  `a[0].b(z)` (0x15322a8, 0x153240c); rồi ngay `E = sqmx.a74(…)` (0x1532854) và `E = max(E, …) + 10` (0x1532f3c). Tức **cùng tick**.
- `sqeb.b(Z)` (`b4` 0xb48754): `y.t = z`, `y.b_(2)`, `b(6)`. Tick: hết động tác 2 của `sqnm` thì `b(0)` [bin-native].
- `sqnm` = động tác 6 của nhân vật + quả cầu: tấm `9210` (dự phòng `casting_ball.png`). Động tác 2 của `9210`: 204 × 148, neo 36,
  **11 tick** `{0,0,1,1,2,2,3,3,4,4,4}`; động tác 0 `{−1,−1,0,0,1,1,1}`, 1 `{0,0,1,1,2,2}`, 3 không vẽ [file].
- **Cỡ và chỗ quả cầu**: số chia `sqdw.a(9210, 2)` = **2** (giả lập `dw.py`) → 102 × 74. `sqnm.a_7` (0x1696648, giả lập `nm3.py`, 8 bộ
  số) vẽ `w.a_(sql, x, y)` với neo 0 (`str wzr` 0x1693b04): `y = B + 8` (sửa 01/12: giả lập lại `sqnm.a_7` không đọc `D`; `B` = đỉnh hộp vì `sqeb.a_12` đặt `G.a_(x, y − n())`), `x = A − 53` khi `h = 0` (bên 1), `A + C − w.C + 42` khi
  `h = 2` (bên 0, lật), với `(A, B, C, D)` = hộp nhân vật, `w.C` = rộng quả cầu sau số chia. Ví dụ (232, 339, 84, 81), `h = 0` → (179, 347):
  quả cầu ngang đầu, phía trước mặt. Remake: `FighterMotion.BallAt` (sửa 30/11; bản cũ vẽ ở chân, số chia 4).
- `sqeb.reset()` (`reset5` 0xb49074): `y.b_(0)`, `b(6)`; trạng thái 6 chỉ thoát khi `y.w() == 2`, nên sau `reset` nhân vật đứng ở
  tư thế niệm động tác 0 cho tới lần `b(…)` sau. `sqnc.d39` gọi `reset()` của hai bên (0x151e9e8, 0x151eb08); lúc nào: Còn mở.
- `sqed.b(Z)` (`b17`, 368 byte) không đổi động tác [bin-native].

## Thua

`sqll.h(bên)` (`h36` 0x11fe9d0) gọi `d()` của mọi người trong `H` (bên 0) hoặc `I` (bên 1). `sqeb.d()` (0xb48460) = `b(4)`: động tác 8,
một khung, không tự thoát. `sqed.d()` (`d9` 0xb72104) chạy `b(4)` khi tấm có động tác 4 (Gà Điên, Sơn Tặc: nháy 12 tick rồi tắt,
không lặp) [bin-native, file]. `sqfa.a_30` (0xc31af4) đọc cờ lặp `c` của động tác: cờ 0 thì dừng ở ô cuối (động tác 4: `−1` = ẩn),
cờ 1 thì quay vòng (giả lập `fa4.py`). Remake: `FighterMotion.Advance` theo cờ lặp của tấm quái (sửa 30/11; bản trước luôn quay vòng nên
quái chết nháy mãi). Ai gọi
`sqll.h`: trạng thái 9 của `sqnc` ở T+31 với `i = won` (`sqnc.i`), ngay sau `sqmx.g(i)` (REA hai bên 02/12,
[dòng thời gian](battle-screen.md#hết-trận-dòng-thời-gian)): thắng (`i = 1`) thì đội `I` (bên 1) đổi, thua thì đội `H` (bên 0). Máu về
0 **không** đổi tư thế (`sqnc.a3` chỉ cập nhật thanh). `sqea.d()` cũng chỉ `b(4)` khi tấm có ≥ 5 động tác (`cmp w8, 5; b.ge`
0xb2d85c). Remake: `BattleController.ShowEnd` gọi `FighterView.Die` của bên thua; `FighterMotion.Die` bỏ qua quái có < 5 động tác
(`BattleFighterSpec.MobDownMinMotions`); `ApplyUnits` không còn gọi `Die` (sửa 02/12). Không thấy đổi độ đục của nhân vật. Chiến thắng không có động tác riêng: mọi lời gọi `sqeb.b(I)` (0xb499a4) từ ngoài lớp là `sqeb.d`
(`b(4)`), `reset` (`b(6)`), `b(Z)` (`b(6)`) và `sqll.f(sqnc.f)` 0x11e6cf4 từ `sqnc.f(sqsz)` 0x1552c2c (REA tĩnh 03/12).

## Ăn kiếm: từ bàn cờ tới nhân vật

`sqnc.a10` (checkMixing, trạng thái 3) gọi `sqmx.a56(đoạn, sqnc.j)` (0x14e02b8) cho mỗi đoạn [bin-native]. Với đoạn kiếm (bit 0):

1. Đích của bên bị đánh: hộp `{d_, l, m, n}` của `a[1 − j]` (0x1437500…0x143f0d4).
2. Tinh thể `chess_crystal` / tấm `9209` (`sqmx.a67` / `b68` = `a(sqcu, II)` / `b(sqcu, II)`, 0x143fdbc, 0x1440140…) bay từ từng ô tới
   tâm hộp đó cộng một số ngẫu nhiên từ `sqtf.a()` qua phép chia 10 (0x143f638, 0x143f8cc). Quỹ đạo `sqdc`: xem
   [battle-screen](battle-screen.md#hạt-bay-sau-khi-ăn).
3. `sqmx.a(1 − j, 36, 26, true)` (0x1440a44): tia, thanh 26 tick, và người của bên `j` lao tới.

Các bit khác (tim, âm dương, đào…) đi nhánh riêng trong `a56` (`tbnz w8, 1`, `tbnz w8, 2`, `tbz w8, 3` ở 0x1438fdc, 0x1439b28,
0x143b89c) với đích lấy từ `sqll.a()/b()/d()/e()/f()/g()` (mảng toạ độ khung); bảng bit → khung: Còn mở. Chỉ nhánh kiếm gọi
`sqmx.a(…, true)` trong `a56`.

**Chữ số** không gắn với tick va chạm: số "−dam" chỉ hiện khi `sqnc.a3` áp kết quả `s2c/19` (sống 30 tick, bay lên 1 đơn vị mỗi tick,
xem [battle-screen](battle-screen.md#chữ-nổi-sát-thương-hồi-máu)). Thanh máu chạy trong `sqll.g(26)` (26 tick) tới giá trị
`sqll.a(hp, mana, power, tên, 0)` đặt; không có thanh trễ. EXP và xu không có số nổi trong trận.

## Dòng thời gian

### Người chơi ăn kiếm, tay đôi với quái (cờ 0, không nộ)

Tick 0 = tick đầu sau `sqmx.a(1, 36, 26, true)` (checkMixing, trạng thái 3). Số tick lấy từ giả lập `sqeb.a1` + `a_14`, `sqed.a_14`,
`sqll.a34`, `sqlc.b_3` (mục [Kiểm lại](#kiểm-lại-bằng-trình-giả-lập-3011-tối)), 1068 × 500, u = 48:

| Tick | Người chơi (`sqeb`, `n` = 31) | Quái (Gà Điên) | Khác |
|---:|---|---|---|
| 0–1 | hàng 1 (lao), x 232 → 474 → 716, y 339 (đáy bằng đáy Gà Điên) | đứng | 15 tia ẩn, chờ 31 tick; thanh bắt đầu chạy 26 tick |
| 2 | tới (717, 339), hàng 2 (hiện bước 1), âm `atk_swing` | | |
| 5 | va chạm vòng 1 (bước 3): âm `atk_hit` (đòn nặng: `atk_hit_heavy` + rung màn) | động tác 3, 8 tick | |
| 10 | hàng 2 quay về bước 0 | | |
| 11, 20, 29 | âm `atk_swing` (đầu vòng 2, 3, 4) | | |
| 14, 23, 32 | va chạm vòng 2, 3, 4: âm `atk_hit` mỗi lần | động tác 3 lần nữa | |
| 30–31 | | | tia hiện ở đầu trong thanh máu quái, bay ra rồi rơi |
| 37 | hàng 9, chưa dời | | |
| 38–39 | x 475 → 233, y 329 | | |
| 40 | về 232, y 339, đứng | | |
| khi áp `s2c/19` | | | số "−dam" trên quái (30 tick) |

Kỹ năng kiếm (`n` = 29): như trên tới tick 27; tick 28 bắt đầu về (3 lần trúng T5, T14, T23; `atk_swing` T2, T11, T20), đứng tick 31
(`captures/evidence-lunge/settle/game_pl_29_00000.out`).

Cờ nộ đầy hoặc `flags[2]` = 3: mọi dòng của người chơi lùi 13 tick (lửa giận / vết chém trước; giả lập: lao ở tick 12, tới tick 14).

### Quái ăn kiếm

| Tick | Quái (`sqed`, `n` = 31) | Người chơi | Khác |
|---:|---|---|---|
| 0–1 | động tác 2 (1 khung), x 743 → 504 → 265 | | tia trên thanh máu người chơi, chờ 31 tick |
| 2 | tới 264, động tác 1 (hiện bước 1) | | |
| 2 | (cùng dòng trên) âm `atk_swing` | | |
| 10, 18, 26 | `atk_swing` rồi va chạm (`atk_hit`) ở đầu mỗi vòng sau vòng đầu | động tác 7 (9 tick), đặt lại mỗi lần | |
| 33 | hết vòng và `g` hết: quay lưng, động tác 2 | | |
| 34–36 | đi về 503, 742, 743; quay mặt lại, đứng | về đứng ở tick 35 | |

Nước của quái được chọn qua `c2s/14` và con trỏ lướt 20 tick trước khi tráo ([battle-screen](battle-screen.md#lượt-của-đối-thủ)).

## Âm thanh

Tất cả qua `sqfp`/`sqnj` [bin-native]; file đều có trong `games/Assets/GameAssets/audio/sfx/` [file]:

| Âm | Khi nào | File |
|---|---|---|
| `atk_dash` | bắt đầu lao (`sqa.a()`) | `sfx_atk_dash_01.wav` |
| `boss_tiger_roar` | ngay sau `atk_dash` khi `sqa.u`: `sqll.a4` 0x1172348 gọi `sqa.a(Z)` (0x1172b98) với `sqfp.b(sqcc.c)` = tên `trim().startsWith("Bạch Hổ")` (`sqfp.b16` 0xc7d7d0, cs[35] 0xc7dbd0); `sqa.a()` phát ở 0x6d5250. Remake `FighterMotion.Roars` (sửa 03/12) | `sfx_boss_tiger_roar_01.wav` |
| `atk_swing` | đầu mỗi vòng vung (`sqa.b()`): khi tới nơi và khi `sqfp.c(t, n)` = `n < t`; người chơi T2, T11, T20, T29, quái T2, T10, T18, T26 | `sfx_atk_swing_01.wav` |
| `atk_hit`, `atk_hit_heavy`, `atk_miss`, `atk_block` | **mọi** tick va chạm (`sqa.c()`, `s` được xoá mỗi vòng); chọn theo `sqfp.a(j, l, k)` 0xc7cc48: trượt > đỡ > nặng > thường; `k` xoá sau mỗi lần trúng nên `atk_hit_heavy` chỉ ở lần đầu (`f_hit_guard.out`, `f_heavy_trace.out`) | `sfx_atk_hit_01`, `sfx_atk_hit_heavy_01/02`, `sfx_atk_miss_01/02`, `sfx_atk_block_01/02` |
| `skill_cast_fire`, `skill_cast_lightning`, `skill_cast_ice` | dùng kỹ năng (`sqnc.a46` 0x1531c24), theo `mã / 1000` | `sfx_skill_cast_fire_01`, `sfx_skill_cast_lightning_01`, `sfx_skill_cast_ice_01` |

**Đường phát** (giả lập 02/12, `captures/evidence-lunge2/rea/r_snd.py`: clinit `sqfp` 0xc7e4e8, clinit `sqnj` 0x1691d28, rồi
`sqnj.a(String)` 0x1689238 với `Sound.play(FFF)J` ghi lại) [bin-native]:

- **Bảng âm lượng**: clinit `sqfp` gọi `sqfp.a(String, float[])` (0xc7de2c) **65 lần**, mỗi khoá một mảng âm lượng theo biến thể
  (`r_sqfp.out`): ví dụ `atk_dash [0.69]`, `atk_swing [0.42]`, `atk_hit [0.68]`, `atk_hit_heavy [0.93, 0.71]`, `atk_miss`,
  `atk_block`, `board_swap [1.0, 1.0]`, `board_swap_fail [1.0, 1.0]`, `board_drop [1.0, 0.95]`. Số mảng = số biến thể (`_01`, `_02`…).
  Cả bảng ở `SoundSpec.Volumes`.
- **Âm lượng** = `bảng[biến thể] × sqfr.w / 100`; `sqfr.w = 80` ở clinit `sqfr` (`r_sqfr.out`). Ai ghi `sqfr.w` sau đó (thanh âm lượng
  trong Cài đặt): Còn mở.
- **Chọn biến thể** `sqfp.a(n, last, r)` (0xc7b040, `r_pick.out`): `n ≤ 1` → 0; `last` ngoài `[0, n)` → `min(⌊r·n⌋, n − 1)`; còn lại
  `i = min(⌊r·(n − 1)⌋, n − 2)`, trả `i + 1` nếu `i ≥ last`, không thì `i`. Tức không bao giờ lặp biến thể vừa phát; khoá hai biến thể
  thì xen kẽ. `last` = `sqnl.d`, hàm dựng Java `sqnl()` ghi **−1** (jadx `com/mh/sqnl.java`), chỉ `sqnj.c` (0x1689a2c) ghi lại sau mỗi lần
  phát; nên lần đầu của mỗi khoá đi nhánh `last < 0`: `min(⌊r·n⌋, n − 1)`. `r` = `MathUtils.random()` mỗi lần (không phải hằng)
  (`r_first.py`, `r_first.out`: `r` = 0,25 → `sqfp.a(2, −1, 0.25)` → `_01`, rồi `_02`; `r` = 0,75 → `_02`, rồi `_01`). Bản ghi cũ
  `r_slots.out` (lần đầu ra `_02`) sai vì giả lập không chạy hàm dựng `sqnl` nên `d` = 0.
- **Cao độ**: khoá có hơn một biến thể thì `MathUtils.random(0.97, 1.03)`, không thì 1 (`r_pitch.out`); `sqnj.a(String, float)`
  (0x16894ac) với `f ≠ 0` thay cao độ bằng `f` (`r_pan.out`), trong trận không thấy dùng. Pan luôn 0.
- **Chặn lặp**: cùng khoá trong **50 ms** (`TimeUtils.millis()`) thì bỏ (`r_pitch.out`: `atk_vs` ở t = 100319 rồi 100320 → lần
  hai không phát).
- **6 kênh**: `sqnj` giữ 6 mốc hết giờ; lấy kênh đầu tiên đã rảnh (mốc ≤ bây giờ), không còn thì bỏ âm. Mốc = bây giờ + `(int)(độ dài / cao độ)`,
  độ dài (ms, số nguyên trước) = `(FileHandle.length() − 44) × 1000 / 88200`, hoặc **1000** khi ra ≤ 0 (`r_endtime.out`: `atk_block_02`
  52 964 byte = 600 ms → +618 ở cao độ 0,97, +582 ở 1,03; `board_drop_02` 109 ms → +112 / +105; `atk_hit_heavy_02` 880 ms → +907 / +854;
  `atk_dash_01` 28 240 byte → +319; `r_endtime_zero.out`: độ dài 0, 44, 132 byte → +1000). Cả 80 tệp `sfx` đều có đầu WAV 44 byte, PCM
  16 bit, nên `samples × channels × 2` của Unity đúng bằng `length − 44`.

Remake: `Core/Battle/Presentation/SoundMixer.cs` (chặn 50 ms, 6 kênh, `Variant`, `Volume`, `LengthMs`, `EndAt`; `Entry.Last` bắt đầu ở
`SoundSpec.NoVariant` = −1), `BattleUi.Play` dùng 6 `AudioSource` trên
`Camera.main`, `BattleArt.Sounds(key)` trả mọi biến thể theo thứ tự (`_01`, `_02`). Hằng ở `SoundSpec` (`Master = 80`, `Voices = 6`,
`GapMs = 50`, `PitchSpread = 0.03`). Khoá không có trong bảng phát ở 0.8.
## Rung màn khi đòn nặng

Khi va chạm mà `k` (đòn nặng) đúng, sau âm va chạm [bin-native, giả lập `captures/evidence-lunge/fix/`]:

- `com.mh.sqla.b().a(20)` (0x10c41b8) chỉ gọi `z.g(20)` trên màn hiện tại (`sqla.z`, lớp `sqaf`): `sqaf.g` 0x77d58c ghi `q = 20`.
  Rung theo `k`, không theo âm: trượt + nặng vẫn rung (`game_pl_31_11000.out`). Người chơi và quái như nhau.
- Mỗi tick màn `sqaf.j_()` 0x75b420 (trước phần còn lại của tick): `q > 0` thì `q − 1`; `r = q > 0 ? c[q % 5] : 0`,
  `s = q > 0 ? d[q % 5] : 0` với bảng tĩnh `sqnf.c = {−7, 7, 0, 0, 0}`, `sqnf.d = {0, 0, 7, −7, 0}` (clinit 0x15b8654,
  `f_sqnf.out`). Tick 1…19 sau lúc trúng: (0,0), (0,−7), (0,7), (7,0), (−7,0) lặp, dừng ở (7,0); tick 20: (0,0) (`shake_tick.out`).
- **Lớp bị dời: cả khung hình.** Chỗ duy nhất giải `sqaf.k()I` / `l()I` (GetMethodID tên `k`/`l` ở pool 0x146c/0x146a, chữ ký
  `()I` 0xc04, lớp ở ô 0x28 của bảng lớp `sqla` = `com.mh.sqaf`) là `sqla.k()` 0x10d93fc (khung vẽ chính, sau `glClear`):
  `camera.position.add(−k, l, 0)`, `camera.update()`, rồi trả lại vị trí; ngay sau đó `SpriteBatch` chung (`sql.x`) nhận
  `camera.combined` (`f_shake_layer.out`). Camera là `OrthographicCamera` mặc định của `ExtendViewport` (y lên), game vẽ ở
  `y_thế_giới = −(y + h)` (`sql.a(II)I`, `f_draw_axis.out`), nên trong toạ độ game (y xuống) mọi thứ vẽ bằng batch dời **(+k, +l)**.
- Rung máy `com.mh.sqdb.a()` 0xa2cf8c: chỉ khi `sqlr.m()` (`crit_vibrate` = "on"; chưa đặt = tắt) và `sqo.d()`; xung đầu
  `Gdx.input.vibrate(120, 255, true)`, bảng `sqdb.a = {120, 60, 60, 60}` ms, `sqdb.b = {255, 179, 115, 64}` cường độ
  (`f_vibrate.out`); các xung sau: xem [Chuỗi xung rung máy](#chuỗi-xung-rung-máy).
- **Cái gì rung** (giả lập 02/12, `captures/evidence-lunge2/rea/r_render.py`, `r_sqla_k.py`, `r_sqla_k_full.out`) [bin-native]:
  `sqla.render(float)` 0x10e3fc8 gọi `sqla.l()` (tick), rồi `sqla.k()` 0x10d93fc, **rồi** `Stage.act` và `Stage.draw()` của scene2d
  (`sqla.j`). Trong `k()`: `camera.position.add(−k, l, 0)`, `camera.update()`, `add(k, −l, 0)` (trả vị trí nhưng `combined` vẫn là
  ma trận đã dời), rồi batch `sql.x` nhận `setProjectionMatrix(camera.combined)`, `begin()`, `sqaf.a(sql, …)` vẽ màn hiện tại, `end()`
  (`r_sqla_k_full.out` dòng 23–96). Mọi thứ vẽ bằng `sql` đều nằm trong đoạn này. Màn trận vẽ ở `sqmx.a40` 0x140d550 theo thứ tự nền →
  ô cờ → khung → viên → con trỏ → `sqll` (nhân vật **và khung hai bên** `com.mh.o.sqa`) → biển lượt `O`, `P` (`com.mh.o.sqd`) → hiệu ứng,
  hạt → **đồng hồ** (`sqcz`) → **số nổi** → **banner hết trận** (`sqdt`) ([battle-screen](battle-screen.md#kiểm-lại-bằng-binary-3011-tối));
  các lớp này không phải actor scene2d (jadx: `o.sqa`, `o.sqd` là lớp thường, `sqcz`, `sqll` extends `sqfk`, `sqdt` extends `sqfa`) và
  đều vẽ bằng `a(sql, …)` / `a_(sql, …)`. Vậy **tất cả rung**. Chỉ scene2d đứng yên: thanh nút `com.g.t.sqad` và các hộp thoại `com.g.e`
  (`Stage.draw()` tự `camera.update()` với vị trí đã trả).
- **Xung rung máy đầu tiên lệch +5 tick** (`r_ltick.py`, `r_jtick.py`) [bin-native]: `sqla.l()` 0x10ebd84 chỉ gọi `sqaf.j_()`
  (`r_ltick.out`); trong `sqaf.j_()` 0x75b420 thứ tự là `e()` (0x75b2b0, không gọi JNI nào), bước rung màn, **`sqdb.b()`**, rồi mới tới màn
  (`b.d(true)`, `sqkd.c()`) (`r_jtick.out`). Người chạy trong cập nhật màn (`sqmb.e_` → `sqmx.j` 0x13fe63c → `sqjv.a()` × `sqmx.A` 0x1407844 → `sqll.a_`,
  [battle-screen](battle-screen.md#giữ-thanh-khi-bị-đánh-sqlld-sqlll)), tức luôn **sau** `sqdb.b()` của cùng tick: trúng ở tick N →
  `sqdb.a()` xung 0 ở N; `sqdb.b()` đầu tick N+1…N+5 đưa `d` lên 5 → xung 1 ở N+5. Chưa giả lập trọn lời gọi từ `b.d(true)` tới
  `sqmb.e_`, nhưng trước `sqdb.b()` trong tick chỉ có `e()` nên thứ tự không đổi.

### Chuỗi xung rung máy

Giả lập 02/12 (`captures/evidence-lunge2/rea/r_sqdb.py`, `r_sqdb.out`, `r_sqdb_restart.out`) [bin-native]: `sqdb.a()` 0xa2cf8c ghi
`sqdb.d = 0` rồi `sqdb.b(0)` (0xa2e4e8) = `vibrate(a[0], b[0], true)`. Mỗi tick `sqdb.b()` (0xa2d72c): `d ≥ 0` thì `d + 1`, rồi
`sqdb.a(d)` (0xa2cbe8) trả chỉ số xung khi `d % 5 == 0`; có thì `sqdb.b(i)` = `vibrate(a[i], b[i], true)`; sau xung cuối (`i = 3`)
`d = −1`. Vậy xung ở `d` = 0, 5, 10, 15: (120 ms, 255), (60, 179), (60, 115), (60, 64). `sqdb.a()` lần mới giữa chừng (`r_sqdb_restart.out`,
tick 7) đặt `d = 0` và bắt đầu lại từ xung đầu.

`vibrate(int, int, boolean)` của `DefaultAndroidInput` → `AndroidHaptics.vibrate(ms, cường độ, fallback)` [bin-Java,
`jadx/sources/com/badlogic/gdx/backends/android/AndroidHaptics.java`]: hàm dựng lấy bộ rung bằng
`getSystemService("vibrator_manager").getDefaultVibrator()` (API ≥ 31) hay `getSystemService("vibrator")`; có và `hasVibrator()` thì
`vibratorSupport`; API ≥ 29 và `hasAmplitudeControl()` thì `hapticsSupport`. `vibrate(ms, i, z)`: có `hapticsSupport` thì API ≥ 26 →
`createOneShot(ms, clamp(i, 0, 255))`; không thì `z` đúng → `vibrate(ms)` = API ≥ 26 `createOneShot(ms, −1)`, dưới 26
`Vibrator.vibrate(ms)` (chỉ khi `vibratorSupport`). Cần quyền `android.permission.VIBRATE`.

Remake: `FighterMotion.Heavy` → `BattleStage.OnHeavy` → `ScreenShake.Start()` và, khi `HudPrefs.CritVibrate`, `CritVibration.Start()`;
`BattleStage.Step` gọi `Shake.Step()`, `Rumble.Step()` (trước người, như `sqdb.b()` trước màn) rồi dời **chỉ** nút giữa (`Center`: nền,
bàn cờ, khung hai bên, nhân vật, biển lượt, hiệu ứng, đồng hồ, số nổi, banner hết trận) `(X·S, −Y·S)` quanh `CenterAt(Width)`; gốc màn
trận, thanh nút trái/phải và hộp thoại không dời. Mỗi xung gọi hook `BattleStage.Vibrate(ms, cường
độ)`: Android = `AndroidHaptics.Vibrate` (`Runtime/App/AndroidHaptics.cs`, gương của libGDX ở trên, hằng ở
`BattleFighterSpec.Haptics`; quyền thêm bằng `Editor/AndroidVibratePermission.cs`), iOS = `Handheld.Vibrate()` (iOS không có độ dài
hay cường độ).

## Tài sản

Đường dẫn trong `games/Assets/GameAssets/`, đã kiểm có file [file]:

| Tài sản | Dùng ở | Đường dẫn |
|---|---|---|
| tấm nhân vật (thân, áo, mặt, tóc, mũ, kiếm) | `sqeb` động tác 0, 1, 2, 6, 7, 8, 9 | `characters/<số>.png` + `.meta.bytes` |
| `99099` 26 × 4 | bóng `sqcg` | `characters/99099.png` |
| tấm quái `<số>` + `.fx` số + 9 | `sqed`/`sqea` | `mobs/100000.png` + `mobs/100009.fx.bytes` … |
| `9209` | tia trúng đòn (động tác 1 cho `j[]`, 2 cho `k[]`), tinh thể | `vfx/battle/9209.png` + `.fx.bytes` |
| `blood_throw.png` 300 × 33 | `sqll.g`, vẽ khi `e ≤ 6` | `unclassified/blood_throw.png` |
| `9200` (dự phòng `fire_rage.png`, `fire_rage_ext.png`) | lửa giận `sqec` | `vfx/battle/9200.*`, `unclassified/fire_rage*.png` |
| `9207` (dự phòng `barrier.png`) | khiên `sqdz` | `vfx/battle/9207.*`, `unclassified/barrier.png` |
| `1003003`…`1003005` (ảnh `sqgp.w`) | vết chém `sqee` 95 × 62 | `vfx/skills/1003003.png` … |
| `9210` (dự phòng `casting_ball.png`) | tư thế niệm `sqnm` | `vfx/battle/9210.*`, `unclassified/casting_ball.png` |
| `txt_miss`, `txt_block`, `txt_revive` | chữ `sqnn` | `unclassified/txt_*.png` |
| `9216` | biểu tượng chỉ số `sqop` trên đầu | `vfx/battle/9216.*` |

Lửa giận `sqec` (`a1` 0xb621c0, `b_2` 0xb627e0): bật ở động tác 0, rồi động tác 1 (`b_(1)` 0xb630a0), rồi động tác 2 (`b_(2)`
0xb63318), rồi tắt (`F = false` 0xb631e0); xem [Lửa giận](#lửa-giận-khi-nộ-đầy). `sqee`, `sqdz`: `c(x, y)` đặt chỗ, bật, `g(0)`; hết động tác thì tắt
[bin-native]. Bảng tick của `9200`, `9207`: [battle-skills](battle-skills.md#phản-ứng-của-hai-bên).

## Hàm để hook bằng Frida

| Hàm | Địa chỉ | Đọc được |
|---|---|---|
| `sqeb.a(IZZZZZ)` / `sqed.a(IZZZZZ)` | 0xb3f6d4 / 0xb727c4 | lúc ra đòn, `n`, năm cờ |
| `sqeb.b(I)` / `sqed.b(I)` | 0xb499a4 / 0xb6dac4 | mọi lần đổi trạng thái |
| `sqeb.a(ZZ)` / `sqed.a(ZZ)` | 0xb44a5c / 0xb77a18 | tick va chạm, kiểu phản ứng |
| `sqeb.a_(II)` | 0xb4fb90 | chỗ đứng thật trên máy |
| `sqll.a(IIZ)` | 0x11f743c | bên bị đánh, `n` |
| `sqll.h(I)` | 0x11fe9d0 | ai gọi lúc hết trận |
| `sqll.b(Z)` | 0x11be338 | tỉ lệ `O[bên]` |
| `sqdb.a()` / `sqdb.b()` | 0xa2cf8c / 0xa2d72c | lúc rung máy, chỉ số xung |
| `sqnj.a(String)` | 0x1689238 | mọi âm, khoá |
| `sqfp.a(IIF)` | 0xc7b040 | biến thể được chọn |

## Còn mở

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Loại quái nào ra `sqea`, loại nào ra `sqed`; `sqea.v` (động tác 5) vẽ ở đâu | Chuỗi so `sqcc.ad` trong `sqll.b5` (0x1174150…0x1176458), 14 chỗ `sqea`, 12 chỗ `sqed` | Gỡ từng nhánh `b5` theo `w27`; đọc `sqea.a_13` 0xb35404 |
| Cỡ hộp `m()` của nhân vật trong trận (84 × 81 = khung 168 × 162 / `i5`) | `sqci(sqbm[], sqp[], i2, i3, i4, i5)`: `C = i3/i5`, `D = i4/i5` (jadx); `sqbr.a24` đọc `i3, i4` từ `sqbt.f/g` (0x85538c, 0x8555a0); `i5` chưa gỡ | Giả lập `sqbr.a24` với `.meta` thật |
| `blood_throw`: có vẽ không, khung nào | `a_27` 0x11de600…0x11def94 đọc `getWidth/getHeight`, `e`, `d`, hằng 5, 6 rồi quay về 0x11dca4c; giả lập không thấy lời vẽ | Giả lập `a_27` với `jr` và hộp thật, theo dõi `[sp, 0x38]` |
| Hộp quái đổi theo động tác (Sơn Tặc 83 × 80 → 129 × 90 khi vung) | `sqfa.b_` 0xc307d0 | Remake dùng hộp đứng; cần `FxSheet` theo động tác |
| Nghĩa `flags[2]` = 3 (vết chém `sqee` trước khi lao) và đòn `sqnc.w69` "attack reverse" (`n = 14`, thanh 4 tick) | `sqnc.a8`, `w69` 0x156b884…0x156bc80 | Đếm `flags[2]` trong `captures/**/*.jsonl` |
| `sqnc.d(II)` gọi `reset()` hai bên lúc nào | `reset()` 0xb495ac = `b(6)`; gọi cho `a[1]` 0x151e9e8, `a[0]` 0x151eb08 sau kiểm `sqcc.U` 0x151d8ac (03/12) | Gỡ lệnh `sqnc.d` dẫn tới nhánh đó |
| Cờ `jr` khi kỹ năng kiếm cho người dùng lao (`sqll.a34` truyền `jr.a, jr.e, jr.f, jr.g, jr.h` còn lại từ gói trước) | remake truyền 0 (không trượt, không đỡ, không nộ). Đã biết (01/12): `sqnc.a8` ghi cả bốn cờ ở mọi gói đòn (`a(Z)` 0x14c0c8c…, `g` 0x14c1b94…, `a` 0x14c2aa8…, `h` 0x14c39ac…); `sqll.a34` xoá `e`, `f` sau mỗi đòn; giá trị đầu trong jadx `sqjr`: `h = true`, còn lại `false`. Vậy remake chỉ đúng khi đòn trước có `flags[2]` ∉ {2, 3, 4}; 03/12 quét toàn binary: `sqjr.a/g/h` chỉ do `sqnc.a8` (0x14c002c) ghi; `e` do `sqjr.a(Z)` 0x10250bc, `sqll.a_` 0x11eebd4, `sqll.a34` 0x11fe1fc; `f` do `sqll.a34` 0x11fe544, `sqmx.k` 0x1460f68 (= 0 lúc niệm kiếm), `sqnc.a8` 0x14c4b54, `sqnc.d` 0x14c9178. Vậy cú lao kiếm dùng trượt/chém/đỡ của gói `a8` cuối, `e` còn lại, `f = false` | Chọn `sqjr` của bên nào (một đối tượng hay mỗi bên) rồi lưu cờ gói cuối trong remake |
| Ai ghi `sqfr.w` (âm lượng chung, clinit = 80) và cờ bật/tắt âm, `sound_effects` | chỉ thấy clinit `sqfr` (`captures/evidence-lunge2/rea/r_sqfr.out`) | Tìm `SetStaticIntField` lên `sqfr.w` (màn Cài đặt `com.g.e.sqfr`); remake giữ `SoundSpec.Master = 80` |
| `sqeb.b(n)` xoá `i` ở trạng thái 4, 6, 8 | đã giả lập 0, 1, 2, 3, 5, 7 (`r_b.out`) | Chạy `r_b.py` với 4, 6, 8 |
| Rung máy và quyền `VIBRATE` trên máy thật | `AndroidHaptics.cs`, `AndroidVibratePermission.cs` dựng theo jadx; máy dev không có Android Build Support | Build Android (CI GameCI) và bật "Rung khi chí mạng" |
