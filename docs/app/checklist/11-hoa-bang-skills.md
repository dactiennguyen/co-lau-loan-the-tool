# Checklist 11: kỹ năng Hỏa 1000–1008 và Băng 4000–4008 (so từng tick với binary)

Đọc 01/12, sau lượt Lôi (checklist 10). Lượt này so từng tick hình game vẽ với hình remake vẽ cho mọi kỹ năng Hỏa và Băng:
tư thế niệm, quả cầu, hiệu ứng, phản ứng bên bị đánh, âm, biểu tượng, vụ nổ phụ `sqke` và vụ nổ dùng chung `EffectsLayer`.

## Cách làm

**Phía game (binary 1.1.2, `captures/apk-1.1.2-vc9/lib/libgdx-flashds.so`).** Mọi số lấy từ giả lập unicorn chạy chính mã arm64
của game, dùng bộ vá của lượt Lôi (`captures/evidence-loi/H.py`: đối số thứ 9 trở đi lên ngăn xếp, `super` chạy đúng lớp cha,
trường trùng tên giữ riêng theo lớp, hook tới `sqdx.a`). Script và kết quả nằm ở `captures/evidence-hb/`.

- **`sqmx.a74`** (0x1466a4c) cho 18 mã, cả hai bên (`a74hb.py` → `a74hb.out`): bàn (342, 93), u = 48, `sqmx.o` = 48/42,
  `sqmx.m` = 48, viên đặt ở tâm ô như checklist 10 G2, hộp người chơi (232, 339, 84, 81), Gà Điên (743, 349, 117, 71), tỉ lệ 1.
- Đầu vào `s2c/20` thật lấy từ `app/cllt.db` (mở chỉ đọc, `db20.py`):
  - 1000: k = (0,5) (5,4), trận 4 seq 35;
  - 1001: j = (1,4) (5,7) (3,0) (1,0) (7,1) (4,7), trận 234 seq 21;
  - 1006: k = (3,5), trận 863 seq 42;
  - 4000: k = (2,5) (1,5), trận 26 seq 46;
  - 4006: k = (3,2), trận 91 seq 26.
  - 1007, 1008, 4007, 4008 không có trong cơ sở dữ liệu: dùng k tự chọn (ghi ở từng mục). Số ngẫu nhiên cố định, cấp cùng một
    chuỗi cho hai phía (`rand(n)` lấy theo đúng `n` game hỏi).
- **Lớp hiệu ứng** (`FXHB.py`, `binhb.py` → `bin_<tên>.json`):
  - dựng như hàm dựng Java (jadx) khi có tấm: `sqc.b(mã)` theo đúng chuỗi lớp cha (ví dụ `sqoj` nạp 1000 → 4000 → 4006), `a_(3)` của
    `sqns`, `a_(33)` của `sqof`/`sqoh`, 6 `sqke(v)` của `sqnt`/`sqnu`/`sqoi`, `C, D = 132, 133` của `sqok` (`Input.Keys.F2/F3`, nằm
    ngoài `if` trong `sqok()`);
  - chạy `Hidden0.special_clinit_*` của từng lớp (bảng tĩnh, ví dụ `sqnt.d` = `[[-1], [0,0,0,1,1,2,2,3,3,4,4,5,5,6,6,6]]`);
  - ép hai lời gọi trùng số đối số: `sqc.a(sqdx)` → 0x6dca30, `super.a(sql)` của `sqnt`/`sqnu` → `sqfk.a(sql)` 0xc630d8;
  - đặt bằng `a(x1, y1, x2, y2, trễ)` với đúng đối số `a74` đưa, rồi `sqc.a(mã)`; mỗi tick `sqfa.a_()` 0xc31af4 rồi vẽ (`sqnt.a(sql)`
    0x16b88cc, `sqnu.a(sql)` 0x16c00bc, còn lại `sqfk.a(sql)` 0xc630d8).
- **`sqke` riêng** (`ke.py`): `a(x, y, c)` 0x10459a4 với c = 0, 1, 3, 25.
- **Âm** (`snd.py`, `snk.py`, `snj.py`): `sqfp.c(mã)` 0xc7bdf4, `sqfp.d(mã)` 0xc7bfd8, `sqnk.run` 0x1687764, `sqnj.c` 0x1689a2c.

**Phía remake: worktree `fix-loi`** (`.claude/worktrees/fix-loi`, chưa commit, trên d1d6f40, đã có các sửa Lôi).
- `rmhb.py` chép từng dòng `SkillScript.Plan` (nhánh Hỏa/Băng), các họ `SkillEffect` (Projectile, Ring, Drop, Still, Lion, Palm,
  Phoenix, Poison), `Bursts` → `EffectsLayer.Explode/Step/Present`, `SwordEffect`. Quy ước tick: `BattleStage.Step` chạy
  `Effects.Step()` rồi `Skills.Step()`, vẽ sau; "T k" = trạng thái sau k lần cập nhật ở cả hai phía (checklist 10 G0).
- So sánh: `a74cmp.py` (lời `a75/a76`, phản ứng, biểu tượng → `a74cmp.out`) và `cmphb.py` (từng tick, cùng đối số `a75` của game cho
  cả hai phía, để tách lỗi của lớp hiệu ứng khỏi lỗi chỗ đặt → `cmp_all.txt`). Sai số chấp nhận 0,5 đơn vị.
- Ảnh đặt cạnh nhau (tấm thật, cả kỹ năng ở một tick, game tại chỗ của game, remake tại chỗ của remake): `gen_hb.py` →
  `captures/evidence-hb/img/` (`1000_T19/T22`, `1006_T12/T21`, `1007_T16/T21`, `4007_T20`, `1001_T14`, `1008_T12/T30`,
  `1005_T19/T21`, `1004_T17`).
- Ảnh Unity thật của mã fix-loi: `CLLT_MOCK_PROJECT=scratchpad/unity-hb/games mock.sh` (bản `mock.sh` của worktree) →
  `captures/evidence-hb/mock/skill_<mã>_<tick>.png` (1000:22, 1006:21, 1007:16, 4007:20, 1001:14, 1008:12, 1005:19, 4002:8).
  `skill_1006_21.png` cho thấy đúng cái mà bản chép Python dự báo: cột lửa thân nằm lệch trái và tụt xuống mép dưới màn.

Ký hiệu file (dưới `games/Assets/Games/` của worktree fix-loi): `SS` = `Core/Battle/Presentation/SkillScript.cs`, `SSS` =
`Core/Battle/Presentation/SkillScriptSpec.cs`, `SFS` = `Core/Battle/Presentation/SkillFxSpec.cs`, `SE` = `Runtime/UI/Screens/Battle/SkillEffect.cs`, `SEM` =
`SkillEffect.More.cs`, `EL` = `EffectsLayer.cs`, `SW` = `SwordEffect.cs`, `SC` = `SkillCaster.cs`, `BC` = `BattleController.cs`.

## Chung

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| H0 | Ô bàn của các kỹ năng Hỏa/Băng | vẫn dùng `ColX/RowY` (góc ô) ± `half` (`SS:127, 135, 157, 165, 174, 185, 192`) | `X(c)` = `sqmx.b(viên.A)` = **tâm ô trên màn**; `½` = 24. Mọi mã có ô đều lệch đúng (−24, −24) ở remake, cả điểm đầu, điểm đích lẫn điểm xoay `a76`, nên trên màn cả hình dời (−24, −24) | 0x13e939c, 0x13e9cb4 | giả lập `a74` 18 mã × 2 bên (`a74cmp.out`) | ❌ (xem từng mục) |
| H1 | Ô mục tiêu `k` là góc trên-trái của vùng phá | | `j` của 1000/4000 = khối 2×2 từ `k` sang phải và xuống; 1006/4006 = 3×3 (cllt.db). `X(c)+½` = tâm khối 2×2, `X(c+1)` = tâm khối 3×3 | | `db20.py` | ✅ (giải thích vì sao game cộng ½ lên tâm ô) |
| H2 | Âm khi dùng | `CastSound`: `skill_cast_fire` cho 1xxx, `skill_cast_ice` cho 4xxx (`SS:271–277`, `SSS:21`) | `sqfp.c(1000…1008)` = `skill_cast_fire`, `sqfp.c(4000…4008)` = `skill_cast_ice` | 0xc7bdf4 | `snd.py` | ✅ |
| H3 | Âm thứ hai trong `a74` | không có | Cuối `a74` gọi `sqnj.a(sqfp.d(mã), 0f)` (0x16894ac), hàm này dựng `sqnk(tên, 0)` để `run` → `sqnj.b` → `sqnj.c` phát âm khi `sqnj.d.get(tên)` có. `sqfp.d` chỉ khác null ở 1003 = `skill_slash_fire`, 4004 = `skill_slash_ice` (2005 = `skill_slash_lightning`) | 0xc7bfd8, 0x16897ec, 0x1687764, 0x1689a2c | giả lập `a74` (bắt `sqnk.<init>` ở cả 18 mã), `snd.py`, `snk.py`, `snj.py` | ❌ 1003/4004 thiếu âm chém (tệp `audio/sfx/sfx_skill_slash_*_01.wav` có, `BattleArt` không có khóa) |
| H4 | Tư thế niệm, quả cầu 9210 | `FighterView.Cast` (`BC:231`) | `sqa.b(Z)` trước `a74` | 0x15322a8 | checklist 04 + 10 G6 | ✅ (không đo lại) |
| H5 | Mỗi lần cập nhật `o++` sau `b_()` | Projectile, Ring, Drop, Lion có tăng `_tick` sau `Play(n)`; Palm (`SE:171–172`), Phoenix (`SEM:85–86`), Poison (`SEM:124–125`) `return` trước khi tăng | `sqfa.a_` 0xc31af4 luôn `o++` | 0xc31af4 | giả lập | ✅ Phoenix (ô 1 của động tác 1 vẫn là bước 0, hình như nhau); ❌ Poison (4002-3); Palm không thấy được (động tác 0 rỗng) |
| H6 | Lúc bắt đầu `o = −1` | `Play(0)` để `_tick = 0` (`SE:92–97` Still, `SEM:62–71` Poison) | `sqof.a`, `sqoh.a`, `sqog.a` gán `o = −1` | 0x170ec1c, 0x1712ec0, 0x1710280 | giả lập (`pre` trong `bin_4001/4003_*/4002_*.json`) | ❌ (4001-2, 4003-2, 4002-3) |
| H7 | Vụ nổ phụ `sqke` (6 cái của 1004, 1005, 4005; 6 cái của kiếm) qua `EffectsLayer` | `Explode(…, trễ)`; `Step`: trễ > 0 thì giảm, không thì `Age++`; vẽ `ShowTick(1, Age)` khi trễ = 0 (`EL:131–136, 161–167, 197–201`). Trễ d ≥ 1: hiện ô `[0]` ở tick hết chờ, 9 lần vẽ | `sqke.a(x, y, c)`: c = 0 → động tác 1 ngay, `o = 0`, vẽ ngay tick đặt với ô `[0]`, 9 lần; c ≥ 1 → chờ, tick hết chờ `b_(1)` rồi `o++` nên vẽ ô `[1]`, **8 lần** (ô 1…8). Remake với d ≥ 1 chậm 1 ô ở mọi tick và vẽ thừa 1 tick ở cuối | 0x10459a4, 0x104634c, 0xc31af4 | `ke.py` (c = 0, 1, 3, 25), `cmphb.py 1004_0` (T14–T25 lệch) | ❌ |
| H8 | Thứ tự vẽ `sqke` và đòn chính | `Effects` vẽ trước `Skills` | `sqnt.a(sql)`, `sqnu.a(sql)`: 6 `sqke` trước, đòn chính sau | 0x16b88cc, 0x16c00bc | giả lập | ✅ |
| H9 | Nổ trên bàn (Kiếm lửa) dùng `EffectsLayer` | `Explode(9201, x, y, 0)` trong `Flow.Tick` (`BC:121`, `BattleViewSpec.Open.ExplosionDelay = 0`): T1 ô `[1]`, 8 lần | chưa giả lập lớp vẽ nổ trên bàn của game | | | ❓ (sửa H7 không đổi trường hợp trễ 0) |

## 1000 Hỏa Cầu Thuật (`sqnr`), 4000 Băng Tiễn Thuật và 4008 Mưa Sao Băng (`sqoe`)

Đầu vào: 1000 k = (0,5) (5,4); 4000 k = (2,5) (1,5); 4008 k = (1,1) (4,5) (6,2) tự chọn. Bên 0 và bên 1.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1000-1 | Quả chính | `(Tx − w24, Ty − 180) → (Tx, Ty)`, trễ 10, `sT` (`SS:122`): bên 0 (621,204) → (801,384), bên 1 (454,199) → (274,379) | như remake | 0x14788f0 | giả lập `a74` | ✅ |
| 1000-2 | **Quả theo mục tiêu: chỗ** | `x = ColX(c) + half`, `y = RowY(h) + half` = **tâm ô** (`SS:127`): (606,117), (558,357) | `X(c)+½, Y(h)+½` = **tâm ô + 24** = tâm khối 2×2: (630,141), (582,381); 4000 (630,237) (630,189); 4008 (438,189) (630,333) (486,429) | 0x147e12c, 0x147e2f8 | giả lập `a74`, ảnh `img/1000_T22.png` | ❌ lệch (−24, −24) |
| 1000-3 | Trễ quả mục tiêu | `10 + rand(15)`, 4008 `rand(20)` | như remake (18, 11; 4008: 18, 11, 22). Game gọi thêm `rand(7)` một lần, bỏ kết quả | 0x147cddc | giả lập | ✅ |
| 1000-4 | Tỉ lệ, điểm xoay | quả chính `sT` tại đích; quả mục tiêu `o` tại đích | `a76(sT, Tx, Ty)`, `a76(o, x2, y2)` | 0x1493b84 | giả lập | ✅ |
| 1000-5 | Bay, nổ (từng tick) | ẩn T1–T9, vẽ (621,204) ở T10, bay 18/tick T11–T19, lật 2, neo 33; nổ T20 ô `[1]`, neo 3, tới T31, tắt T32 | y hệt, cả 22 tick (`cmphb.py 1000m`, `1000c`, `1000c2`) | 0x16ab410, 0x16ad220, 0x16af08c | giả lập lớp | ✅ |
| 1000-6 | 4000/4008 bay, nổ | như 1000, tấm 4000099 | y hệt 16 tick (T10–T25 / T18–T33); 4008 dựng `sqoe` tấm 4000099 | 0x170dcb8 | `cmphb.py 4000m 4000c 4008c` | ✅ |
| 1000-7 | Phản ứng | `Struck(32, 22)` | `sqmx.a(t, 32, 22, false)` | 0x147b41c | giả lập | ✅ |

## 1001 Hỏa Kiếm Thuật (`sqns`)

Đầu vào: j = (1,4) (5,7) (3,0) (1,0) (7,1) (4,7) (cllt.db trận 234).

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1001-1 | **Chỗ vòng lửa** | `(ColX(c), RowY(h))` = góc ô (`SS:135`): (534,141)… | `(X(c), Y(h))` = **tâm ô**: (558,165) (702,357) (366,261) (366,165) (414,453) (702,309) | 0x14704fc | giả lập `a74`, ảnh `img/1001_T14.png` | ❌ lệch (−24, −24) (tài liệu cũ ghi "góc ô" là sai) |
| 1001-2 | Trễ | `10 + 4i` | 10, 14, 18, 22, 26, 30 | 0x14706ec | giả lập | ✅ |
| 1001-3 | Nhịp | trễ 10: vẽ T10–T19 ô 1…10, neo 3, không lật, tắt T20 | y hệt | 0x16b0338, 0x16b0e68 | `cmphb.py 1001` | ✅ |
| 1001-4 | Đổi viên thành Kiếm lửa | `Board.Morph`, trễ `15 + 4i` (`BC:233`, `BoardView.cs:129`) | `sqbl.a(h+2, c+2, sqkt.a(10), 15 + 4i)` = 15, 19, 23, 27, 31, 35 | 0x146fbb0, `sqbl.a4` 0x8092b0 | giả lập `a74` | ✅ trễ; ❓ tick viên đổi hình (xem ❓) |
| 1001-5 | Phản ứng | không | không | | giả lập | ✅ |

## 1002 Đại Lực Công (biểu tượng `sqop`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1002-1 | `a74` | `Icons` 1002 → loại 1, bên dùng, `Up` (`SSS:45–46`, `SS:254–255`) | `a69(bên dùng, 1, true, true)`; không hiệu ứng, không phản ứng | 0x14708f4 | giả lập `a74` | ✅ |
| 1002-2 | Hiện, nhấp nhô, xếp hàng | `BuffIcons` | như checklist 10 mục 2001 (cùng `sqop`) | 0x1723dfc, 0x1722700 | checklist 10 | ✅ (không đo lại) |

## 1003 Liệt Hỏa Chi Kiếm, 4004 Nghịch Thủy Hàn Kiếm (`sqef` + `sqke(v)` + `sqei`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| K-1 | `a74` | `Sword`, `Struck(34)` trễ 10, lao tới (`SS:256–259`) | `sqmx.k(bên dùng)` | 0x14708fc, 0x146d9fc | giả lập `a74` | ✅ |
| K-2 | Biến thể | `cb.Element / 2` → 9201 / 9203, ảnh 1003003 / 1003005 | `v = sqcc.h / 2` của bên dùng | 0x1464d64 | checklist 10 + doc | ✅ |
| K-3 | Chờ nổ | `25 + rand(6)` (`SW:33`) | `25 + rand(6)` | 0xb8b260 | checklist 10 (2005-4, đã sửa) | ✅ |
| K-4 | **Ô nổ** | theo `EffectsLayer` (H7): ô `[0]` ở T(chờ), 9 lần | ô `[1]` ở T(chờ), 8 lần | 0x104634c | `ke.py` (c = 25: T25 ô 1 … T32, tắt T33) | ❌ chậm 1 ô, thừa 1 tick |
| K-5 | Vết chém | `_tick = −1`, T1–T9 (`SW:15, 40–45`) | T1 ô `[0]` … T9 ô `[8]` | 0xb915d4 | checklist 10 (2005-7, đã sửa) | ✅ |
| K-6 | **Âm chém** | không (`BC:229–230` chỉ phát âm niệm) | `skill_slash_fire` (1003), `skill_slash_ice` (4004) | 0xc7bfd8, 0x16894ac | H3 | ❌ |

## 1004 Phích Lịch Hỏa Sư (`sqnt`)

Đầu vào: bên 0 (801,420) và bên 1 (274,420); số ngẫu nhiên 7, −13, 2, 21, −4, 5, 3, 18, 1, −9, 6, 4, 12, −27, 0, 8, 33, 3.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1004-1 | `a75` | `(Tx, Tf)`, trễ 0, `sT` (`SS:140`) | `a75(1004, 801, 420, 801, 420, 0)` / (274, 420) | 0x147c534 | giả lập `a74` | ✅ |
| 1004-2 | Chỗ, lật, neo | bên 0: x + 20, neo 40; bên 1: x − 20, lật, neo 36 (`SE:98–109`) | `A = 821, E = 40, h = 0` / `A = 254, E = 36, h = 2` | 0x16b2950 | giả lập | ✅ |
| 1004-3 | Nhịp đòn chính | T1–T15 ô 1…15, tắt T16 | T1–T15 (`o` 1…15), T16 sang động tác 0 (rỗng) | 0x16b4af8 | `cmphb.py 1004_0/1` | ✅ |
| 1004-4 | Lúc đặt 6 vụ nổ | `_tick == 11` → T12 (`SE:159`) | T12 (`o == d[1].length − 5` = 11 trước `o++`) | 0x16b63d0 | giả lập (bắt `sqke.a(III)` ở T12) | ✅ |
| 1004-5 | Chỗ, trễ 6 vụ nổ | `x = f ± 10 + R % 5`, hàng `B − 10 − 25k`, `+ R % 10`, trễ `rand(6)`, cùng thứ tự | (793,407,2) (812,406,5) (794,393,1) (807,391,4) (793,353,0) (814,363,3) | 0x16b63d0–0x16b77f8 | giả lập | ✅ |
| 1004-6 | **Ô nổ** | H7 | vụ trễ 0: T12–T20 ô 0…8; vụ trễ c ≥ 1: T(12+c) ô 1 …, 8 lần. Remake chậm 1 ô ở vụ trễ ≥ 1 và còn vẽ tới T25 (game tắt hết T25, vẽ cuối T24) | 0x10459a4, 0x104634c | `cmphb.py 1004_0` (lệch T14–T25), ảnh `img/1004_T17.png` | ❌ |
| 1004-7 | Phản ứng | `Struck(26, 16)` | `sqmx.c(t, 26, 16)` | 0x148663c | giả lập | ✅ |

## 1005 Hỏa Long Chưởng (`sqnu`), 4005 Băng Long Chưởng (`sqoi`)

Đầu vào: bên 0 (274,379) → (801,384), bên 1 ngược lại; trễ 4; cùng chuỗi số ngẫu nhiên như 1004.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1005-1 | `a75` | `(a79(cx), a79(cy)) → (Tx, Ty)`, trễ 4, `sT` (`SS:149–150`) | như remake | 0x1486c38 | giả lập `a74` | ✅ |
| 1005-2 | Luồng chưởng đầu | x − 60, lật khi đi trái, đích `Tx − 50` khi lật, neo 6, tăng tốc 1, 3, 6… T1–T14 (`SE:110–119, 163–167`) | y hệt T1–T14 (bên 1 lật, đích 224) | 0x16ba1d4, 0x16bbd64 | `cmphb.py 1005_0/1, 4005_0` | ✅ |
| 1005-3 | Đợt nổ đầu | T15, quanh `g = Tx` ± 10 kể cả khi lật, hàng `B + 30 − 25k` | y hệt chỗ và tick đặt | 0x16bda0c, 0x16be470 | giả lập | ✅ |
| 1005-4 | **Luồng thứ hai** | tới nơi → `Play(0); return` rồi đếm trễ 4 từ tick sau (`SE:171–178`): luồng 2 vẽ T19, đợt nổ 2 T20 | tick tới nơi cũng đếm luôn trễ: luồng 2 vẽ **T18** (`l = 1, o = 1`), đợt nổ 2 **T19** | 0x16bbd64 | giả lập (`bin_1005_0.json` T15–T19) | ❌ chậm 1 tick |
| 1005-5 | **Đợt nổ 2 dùng lại 6 `sqke`** | `Bursts` thêm 6 vụ mới vào `EffectsLayer`, 6 vụ đợt 1 vẫn chạy (tới 12 vụ cùng lúc) (`SE:188–200`) | `e[0…5].a(x, y, c)` đặt lại chính 6 đối tượng: đợt 1 **biến mất** ngay tick đặt đợt 2 (T19 chỉ còn 6 vụ mới) | 0x16bda0c | giả lập, ảnh `img/1005_T19.png`, `1005_T21.png` | ❌ |
| 1005-6 | Ô nổ | H7 | H7 | | `cmphb.py 1005_0` | ❌ |
| 1005-7 | Tắt | `Running = false` khi hết trễ ở động tác 0 (vụ nổ tự chạy tiếp) | `F = 0` khi `t < 1` và không còn `sqke` nào chạy (T28 bên 0) | 0x16bbd64 | giả lập | ✅ (cùng thời điểm hình cuối, khi đã sửa H7) |
| 1005-8 | 4005: tấm, nổ | tấm 4005099, nổ 9203 (`SC:66`) | `sqoi`: 4005099, 6 `sqke(2)` = 9203 | | giả lập | ✅ |
| 1005-9 | Phản ứng | 1005 `Struck(20, 10)`, 4005 `(26, 16)` | `sqmx.c(t, 20, 10)` / `(t, 26, 16)` | 0x148ac58, 0x14896c8 | giả lập | ✅ |

## 1006 Thiên Hỏa Kích (`sqnv`) và 4006 Tuyết Sơn Áp Đỉnh (`sqoj`)

Đầu vào: 1006 k = (3,5) (trận 863), 4006 k = (3,2) (trận 91).

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1006-1 | Cột chính | `(Tx − w24, Tf − 180) → (Tx, Tf)`, trễ 10, `sT` (`SS:154`) | (621,240) → (801,420) | 0x14799c0 | giả lập `a74` | ✅ |
| 1006-2 | **Cột theo mục tiêu: chỗ** | `(ColX(c+1), RowY(h+1))` = góc ô (`SS:157`): (630,285) | `(X(c+1), Y(h+1))` = tâm ô = **tâm khối 3×3**: (654,309) | 0x1481968 | giả lập `a74` | ❌ lệch (−24, −24) |
| 1006-3 | Trễ | `4 + rand(7)` | 7 với rand 3 | 0x1481968 | giả lập | ✅ |
| 1006-4 | Bay | lật 2, neo 33, 18/tick | y hệt T10–T19 / T7–T16 | 0x16ab410 | `cmphb.py 1006m 1006c` | ✅ |
| 1006-5 | **Neo khi nổ** | `_fixedAnchor` → `Show(1, …, false, 1006)` (`SE:139, 223`, `SFS:8` `ColumnBurstAnchor = 1006`): 1006 = phải + giữa dọc → hộp 81×236 dời (−81, −118) | `sqnv.a_(sql)` 0x16c2578 → `sqc.a(sql, bước, x, y)` 0x6dd388 lấy neo = `sqdv.d` của động tác 1 = **36** (trái + đáy), không lật. Không dùng `sqc.d` | 0x16c2578, 0x6dd388 | giả lập (`GET sqdv.d = 36`), ảnh `img/1006_T21.png`, Unity `mock/skill_1006_21.png` | ❌ cột lệch trái 81 và thấp 118 (đáy cột xuống quá mép màn) |
| 1006-6 | Nhịp nổ | T20–T27 ô 1…8 | y hệt | 0x16ad220 | `cmphb.py` | ✅ |
| 1006-7 | 4006: cột chính | `(Tx, Ty − 180) → (Tx, Ty)`, trễ 0 (`SS:182`) | (801,204) → (801,384), trễ 0 | 0x147945c | giả lập `a74` | ✅ |
| 1006-8 | **4006: theo mục tiêu** | `(ColX(c+1), RowY(h+1))` (`SS:185`): (486,285) | (510,309) | 0x14803ec | giả lập `a74` | ❌ lệch (−24, −24) |
| 1006-9 | 4006: trễ, bay, nổ | `10 + rand(15)`; nổ neo 3 | 13; y hệt 16 tick | 0x170dcb8 | `cmphb.py 4006m 4006c` | ✅ |
| 1006-10 | Phản ứng | 1006 `(36, 26)`, 4006 `(20, 10)` | `sqmx.c(t, 36, 26)` / `(t, 20, 10)` | 0x147c790, 0x147c12c | giả lập | ✅ |

## 1007 Dung Nham Địa Ngục (`sqnw`), 4007 Bách Băng Chi Kiếm (`sqok`)

Đầu vào tự chọn: 1007 k = (1,2) (4,4); 4007 k = (0,1) (3,4); rand 3, 8.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1007-1 | Cột chính 1007 | `(Tx, Tf)`, trễ 10, `sT` (`SS:162`) | như remake | 0x1479b6c | giả lập `a74` | ✅ |
| 1007-2 | **1007 theo mục tiêu: chỗ** | `(ColX(c+1) + half, RowY(h+3) + half)` (`SS:165`): (510,309) (606,453) | `(X(c+1)+½, Y(h+3)+½)`: (534,333) (630,477) | 0x1482ca8 | giả lập `a74`, ảnh `img/1007_T16.png` | ❌ lệch (−24, −24) |
| 1007-3 | Trễ 1007 | `10 + rand(7)` | 13, 18 | 0x1482ca8 | giả lập | ✅ |
| 1007-4 | Góc vẽ | `x − BoxW/2`, `y − BoxH` theo động tác lúc đặt, neo 0 (`SE:86–91`) | `A = x − C/2` (chia nguyên), `B = y − D`; 1007: 724 vs 723,5 | 0x16c5b70 | giả lập | ✅ (≤ 0,5) |
| 1007-5 | **Nhịp khi hết chờ** | tick hết chờ `Play(0)` rồi `_tick++` (`SE:148–151`): ô 1 ở T(trễ), 11 lần T(trễ)…T(trễ+10) | tick hết chờ chỉ `f−−`; tick sau mới `b_(0)` (`o` → 1): ô 1 ở **T(trễ+1)**, 11 lần, tắt T(trễ+12) | 0x16c6b80 | `cmphb.py 1007m 1007c 1007c2` (T10–T20 / T11–T21) | ❌ sớm 1 tick |
| 1007-6 | **4007: chỗ** | `(ColX(c+1), RowY(h+2) + half)` (`SS:174`): (438,213) (582,357); `y2 = 0` (`SS:175`) | `(X(c+1), Y(h+2)+½)`: (462,237) (606,381); `y2 = a79(0, y, o)` = 30, 48 (lớp không dùng) | 0x146eed8 | giả lập `a74`, ảnh `img/4007_T20.png` | ❌ lệch (−24, −24); `y2` khác nhưng không thấy |
| 1007-7 | 4007: hộp lúc đặt | hộp động tác 1 (132×133) vì trễ ≥ 1 | `sqok()` gán `C, D = 132, 133` (`Input.Keys.F2/F3`) ngoài `if`; `A = x − 66`, `B = y − 133` | jadx `sqok`, 0x16c5b70 | giả lập (`bin_4007c.json`: A 396, B 104) | ✅ (trễ 4007 luôn ≥ 10) |
| 1007-8 | 4007: nhịp | như 1007-5 | ô 1 ở T(trễ+1), 12 lần | 0x16c6b80 | `cmphb.py 4007c 4007c2` | ❌ sớm 1 tick |
| 1007-9 | Phản ứng | 1007 `(30, 11)`; 4007 `LateHit(most)`, `most = max(10, trễ)` | `sqmx.c(t, 30, 11)`; 4007 `sqmx.c(t, 18, 12)` với trễ 13, 18 | 0x147c944, 0x14732f0 | giả lập | ✅ |

## 1008 Hỏa Phụng Liêu Nguyên (`sqnx`)

Đầu vào tự chọn: k = (2,3) (5,1).

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1008-1 | **Chỗ** | `x = ColX(c+1) + half`, `y = RowY(7) + half` (`SS:192`): (558,453) → y2 57 | `X(c+1)+½`, `Y(7)+½`: **(582,477)** → `y2 = a79(0, 477, o)` = **60** | 0x147cc58 | giả lập `a74`, ảnh `img/1008_T12.png` | ❌ lệch (−24, −24), đích bay −3 |
| 1008-2 | Một con theo `k[0]`, trễ 10, `o`, điểm xoay (x, y1) | như vậy (`SS:190–194`) | như vậy | 0x147cc58 | giả lập | ✅ |
| 1008-3 | Đứng, bay lên, tắt | T1–T26 động tác 0, rồi bay `s += 2`, tắt khi tới `q` | y hệt 45 tick (T1–T45) | 0x16c97ac, 0x16ca9b8, 0x16cb9ec | `cmphb.py 1008` | ✅ |
| 1008-4 | Phản ứng | `Struck(10, 4)` | `sqmx.c(t, 10, 4)`, gọi trước `a75` | 0x1471078 | giả lập | ✅ |

## 4001 Hàn Lưu Thánh Thủy (`sqof`, hồi máu)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 4001-1 | `a75` | `(D(cx), E(foot − 10))`, trễ 10, `sC` (`SS:198–199`): (274,410) | như remake (bên 1: (801,410)) | 0x1478004 | giả lập `a74` | ✅ |
| 4001-2 | **Nhịp** | `Play(0)`, `_tick = 0` (`SE:92–97`): T1 ô 1 … T11, 11 lần, tắt T12 | `o = −1`: T1 ô `[0]` … T12 ô `[11]`, 12 lần, tắt T13 | 0x170ec1c, 0x170f228 | `cmphb.py 4001` (lệch T2, T4…T12) | ❌ sớm 1 ô, thiếu 1 khung |
| 4001-3 | Neo, lật | 33, không lật | `E = 33`, `h = 0` | jadx `sqof()` | giả lập | ✅ |
| 4001-4 | Thanh máu chạy | `SkillHit.Bars` không được `SkillCaster` xử lý (`SC:50` chỉ nhận `Struck`) | `sqll.g(10)` | 0x147c2ac, 0x11f36a0 | giả lập `a74` | ❓ (xem ❓) |

## 4002 Độc Thủy Ám Thuật (`sqog`)

Đầu vào: bên 0 (274,385) → (801,385); bên 1 (801,390) → (274,390).

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 4002-1 | `a75` | `(a79(cx), E(cy + 6)) → (Tx, cùng y)`, trễ 10, `sT` (`SS:217–218`) | như remake | 0x147f408 | giả lập `a74` | ✅ |
| 4002-2 | Chỗ, lật, neo, tốc độ | `x1 ± 26`, neo 10 (đi phải) / 6 lật, `|Δ| / 6` (`SEM:62–71`) | `A = 300`, `E = 10`, `h = 0` / `A = 775`, `E = 6`, `h = 2`; 83/tick | 0x1710280, 0x17103a8 | giả lập | ✅ |
| 4002-3 | **Nhịp** | `_tick = 0` khi bắt đầu; tới nơi `Play(1); return false` (không tăng) (`SEM:70, 123–125`) | `o = −1` khi đặt (bay T1 ô `[0]`); tới nơi `b_(1)` rồi `o++` (nổ T7 ô `[1]`). Remake: bay sớm 1 ô (T2, T4), nổ chậm 1 ô (T8…T12), thừa T14 | 0x1710280, 0x17113f4 | `cmphb.py 4002_0/1` | ❌ |
| 4002-4 | Đầu lâu | `Icons.Add(t, 1, false)` → động tác 3 (`SS:219`, `BuffRow.cs:21`) | `a69(t, 1, false, false)` | 0x1485960 | giả lập `a74` | ✅ |
| 4002-5 | Phản ứng | không | không | | giả lập | ✅ |

## 4003 Băng Đao Kích (`sqoh`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 4003-1 | `a75`, lật | `(Tx, Tf)`, trễ 10, `sT`; lật khi `x < màn/2` (`SS:143`, `SE:94`) | (801,420), `h = 0`; bên 1 (274,420), `h = 2` | 0x147c534, 0x1712ec0 | giả lập | ✅ |
| 4003-2 | **Nhịp** | `_tick = 0`: T1 ô 1 … T15, tắt T16 | `o = −1`: T1 ô `[0]` … T16 ô `[15]`, tắt T17 | 0x1712ec0, 0x17139a8 | `cmphb.py 4003_0/1` (lệch T4, T7…T16) | ❌ sớm 1 ô, thiếu 1 khung |
| 4003-3 | Phản ứng | `Struck(15, 16)` | `sqmx.c(t, 15, 16)` | 0x14884b4 | giả lập | ✅ |
| 4003-4 | `sqll.c(t, 10)` | `SkillHit.Recoil` không được xử lý (`SC:50`) | `sqll.c(t, 10)` trước phản ứng | 0x14867c8 | giả lập `a74` | ❓ |

## Tóm tắt từng tick

| Kỹ năng | Tick có hình (game / remake), cùng đối số | Lệch |
|---|---|---|
| 1000, 4000, 4008 | chính T10–T31 (4000: T10–T25) / như game | chỉ chỗ quả mục tiêu (−24, −24) |
| 1001 | T10–T19 / T10–T19 | chỗ (−24, −24) |
| 1004 | chính T1–T15, nổ T12–T24 / chính T1–T15, nổ T12–T25 | ô nổ chậm 1 (vụ trễ ≥ 1), thừa T25 |
| 1005, 4005 | luồng 2 T18, nổ 2 T19, hết T27 / luồng 2 T19, nổ 2 T20, hết T28 | luồng 2 chậm 1; đợt 1 không bị cắt; ô nổ chậm 1 |
| 1006 | chính T10–T27, ô T7–T24 / như game | neo nổ 36 ≠ 1006; chỗ ô (−24, −24) |
| 4006 | T1–T15, ô T13–T28 / như game | chỗ ô (−24, −24) |
| 1007, 4007 | T(trễ+1)…T(trễ+11/12) / T(trễ)…T(trễ+10/11) | sớm 1 tick; chỗ (−24, −24) |
| 1008 | T1–T45 / T1–T45 | chỗ (−24, −24) |
| 4001 | T1–T12 / T1–T11 | sớm 1 ô, thiếu khung cuối |
| 4002 | T1–T13 / T1–T14 | bay sớm 1 ô, nổ chậm 1 ô, thừa T14 |
| 4003 | T1–T16 / T1–T15 | sớm 1 ô, thiếu khung cuối |
| 1003, 4004 | nổ T(chờ)…T(chờ+7) / T(chờ)…T(chờ+8) | ô nổ chậm 1, thừa 1 tick; thiếu âm chém |
| 1002 | biểu tượng từ T8 / từ T8 | không |

## Đếm

- Tổng 82 dòng: ✅ 56, ❌ 23, ❓ 3.
- ❌ (23 dòng): H0, H3, H6, H7, 1000-2, 1001-1, K-4, K-6, 1004-6, 1005-4, 1005-5, 1005-6, 1006-2, 1006-5, 1006-8, 1007-2, 1007-5,
  1007-6, 1007-8, 1008-1, 4001-2, 4002-3, 4003-2. (H5 ghi ✅/❌ theo lớp, phần ❌ của nó chính là 4002-3.)
- ❓ (3 dòng): H9, 4001-4, 4003-4. Thêm một ❓ phụ ở 1001-4 (tick viên đổi hình), dòng đó tính ✅ cho phần trễ.

## ❌ và cách sửa

Đường dẫn dưới `games/Assets/Games/` (worktree fix-loi). 9 mục cho 23 dòng ❌ (mục 1 gồm 7 chỗ trong `SkillScript.cs`).

1. **Tâm ô (H0)**, dùng `SkillStage.CellX/CellY` như các sửa Lôi:
   - `SS:127` (1000/4000/4008) → `x = s.CellX(c % n) + half`, `y = s.CellY(c / n) + half`. Ví dụ k (0,5) → (630, 141).
     0x147e12c, 0x147e2f8.
   - `SS:135` (1001) → `x = s.CellX(c % n)`, `y = s.CellY(c / n)`: (1,4) → (558, 165). 0x14704fc.
   - `SS:157` (1006) → `s.CellX(c % n + 1)`, `s.CellY(c / n + 1)`: (3,5) → (654, 309). 0x1481968.
   - `SS:165` (1007) → `s.CellX(c % n + 1) + half`, `s.CellY(c / n + 3) + half`: (1,2) → (534, 333). 0x1482ca8.
   - `SS:174` (4007) → `x = s.CellX(c % n + 1)`, `y = s.CellY(c / n + 2) + half`: (0,1) → (462, 237); `SS:175` `y2` →
     `SkillStage.Toward(0, y, o)` (30; lớp không dùng, chỉ cho khớp số). 0x146eed8.
   - `SS:185` (4006) → `s.CellX(c % n + 1)`, `s.CellY(c / n + 1)`: (3,2) → (510, 309). 0x14803ec.
   - `SS:192` (1008) → `x = s.CellX(k0 % n + 1) + half`, `y = s.CellY(P.PhoenixRow) + half`: (2,3) → (582, 477), `y2` 60.
     0x147cc58.
2. **1006-5** `SE:139, 223`, `SFS:8` → khi nổ vẽ động tác 1 với **neo của chính động tác** (36 ở tấm 1006099), không lật:
   `_view.Show(_action, step, _a - _px, _b - _py, false)` (neo −1 = `a.Anchor`); bỏ `ColumnBurstAnchor`. `sqnv.a_` 0x16c2578 →
   `sqc.a(sql, int, int, int)` 0x6dd388 đọc `sqdv.d`.
3. **1007-5, 1007-8** `SE:146–154` (họ Drop) → tick hết chờ chỉ giảm trễ; tick sau mới đổi động tác:
   `if (_delay >= 1) { _delay--; break; } if (_action == 1) Play(0); else if (Ended) Running = false; break;` (vẫn `_tick++` sau
   đó). Kết quả ô 1 ở T(trễ+1), 11 (1007) / 12 (4007) lần. `sqnw.b_` 0x16c6b80. Ring (1001) giữ nguyên (`sqns` đổi ngay, đã khớp).
4. **4001-2, 4003-2 (H6)** `SE:92–97` (Still) → thêm `_tick = -1` sau `Play(0)`: T1 ô `[0]`, 12 / 16 lần. `sqof.a` 0x170ec1c,
   `sqoh.a` 0x1712ec0.
5. **4002-3** `SEM:70` → `_tick = -1` sau `Play(0)`; `SEM:123–125` → `Play(1)` rồi `return true` (tăng `_tick`, ô `[1]` khi nổ).
   `sqog.a` 0x1710280, `sqog.b_` 0x17113f4.
6. **1005-4** `SE:168–178` (Palm) → tới nơi: `Bursts(...)`, `Play(0)`, rồi **đếm trễ ngay trong tick đó** (rơi xuống nhánh
   `_delay`): với trễ 4, luồng 2 ở T(tới nơi + 3), đợt nổ 2 ở T(tới nơi + 4). `sqnu.b_` 0x16bbd64.
7. **1005-5** `SE:188–200` + `EL:131` → mỗi `SkillEffect` giữ 6 vụ nổ của mình; đợt sau **thay** 6 vụ cũ (gỡ khỏi `EffectsLayer`
   rồi thêm mới, hoặc cho `Explode` trả về đối tượng để đặt lại). `sqnu.b_` gọi `e[i].a(x, y, c)` trên cùng 6 `sqke` (0x16bda0c).
8. **H7, K-4, 1004-6, 1005-6** `EL:161–167` → khi trễ đếm về 0 trong `Step` thì đặt `Age = 1` ngay tick đó:
   `if (b.Delay > 0) { if (--b.Delay == 0) b.Age = 1; } else b.Age++;`. Trễ 0 giữ như cũ. Vụ trễ ≥ 1 vẽ ô 1…8 (8 lần), như
   `sqke.a` 0x10459a4 + `sqke.b_` 0x104634c + `sqfa.a_` 0xc31af4. Dùng chung cho 1003, 2005, 4004, 1004, 1005, 4005.
9. **H3, K-6** `BC:229–230` → sau âm niệm, phát thêm âm chém cho mã kiếm: 1003 `skill_slash_fire`, 4004 `skill_slash_ice` (2005
   `skill_slash_lightning`), thêm 3 khóa vào `Resources/BattleArt.asset` (tệp `audio/sfx/sfx_skill_slash_*_01.wav` đã có). Nguồn:
   `sqfp.d` 0xc7bfd8, `sqnj.a(String, float)` 0x16894ac → `sqnk.run` 0x1687764.

Tài liệu cũ cần sửa (không sửa ở lượt này):
- `battle-skills.md`:
  - `sqns`: vòng lửa ở **tâm ô** (mục "đặt nó ở góc trên-trái ô" sai);
  - `sqnv`: neo khi nổ là neo của động tác 1 (36), không phải `sqc.d` = 1006 (cả dòng "Còn mở" tương ứng);
  - `sqnw`: đổi động tác ở tick sau tick hết chờ;
  - `sqnu`: đợt 2 dùng lại 6 `sqke` (đợt 1 bị cắt); luồng 2 sau 3 tick;
  - `sqnx`: `y2 = a79(0, y1, o)` = 60 ở u = 48 (không phải 0);
  - `sqok()` gán `C, D = 132, 133` ngoài `if`;
  - `sqke`: c = 0 vẽ ô `[0]` ngay tick đặt (9 lần), c ≥ 1 vẽ ô `[1]` ở tick hết chờ (8 lần);
  - `a74` gọi `sqnj.a(sqfp.d(mã), 0f)` (âm chém của 1003/2005/4004).

## ❓ và địa chỉ tiếp

| Mục | Đã thử | Tiếp |
|---|---|---|
| H9: nổ Kiếm lửa trên bàn dùng lớp nào, tick nào hiện | chưa giả lập | Tìm nơi `sqbl` dựng `sqke`/lớp nổ khi phá viên 10 (`sqbl` có chuỗi `com.mh.sqke`?), giả lập như `ke.py` |
| 4001-4: `sqll.g(10)` làm thanh máu chạy 10 tick; remake bỏ `Bars` | `sqll.g` 0x11f36a0 (doc) | Đọc `SidePanelView` xem thanh tự chạy khi HP đổi không; giả lập `sqll.a_30` 0x11eaa18 với `l = 10` |
| 4003-4: `sqll.c(t, 10)` | đọc tới 0x11f4f78 (checklist 04) | Giả lập `sqll.c` 0x11f4084 với hộp thật, ghi các trường đổi |
| 1001-4: viên đổi thành Kiếm lửa ở tick nào (trễ 15 + 4i) | `sqbl.a(IILsqkt;I)` = `sqbl.a4` 0x8092b0 | Giả lập `sqbl.a4` + `sqck.b_` 0x9831a8 vài tick, so `PieceMotion.Morph` (`Math.Max(1, delay)`, đổi khi đếm về 0) |

## Cần quay video

- 1006 Thiên Hỏa Kích: cột lửa thân đứng đúng trên Gà Điên (đáy ở chân) hay lệch; cột ô có đứng giữa khối 3×3 không.
- 1000/4000/4008: quả cầu mục tiêu nổ ở **giữa khối 2×2** (góc chung của 4 ô), không ở giữa ô đầu.
- 1007 Dung Nham: dung nham hiện ở giữa cột `c + 1`, ngang hàng `h + 3` + nửa ô; 4007 kiếm băng ở giữa cột `c + 1`.
- 1008: phượng đứng ở giữa cột `c + 1` cộng nửa ô, chân ở dưới hàng 7 nửa ô, rồi bay lên.
- 1005/4005: có luồng chưởng thứ hai và đợt nổ thứ hai không; đợt nổ đầu có bị cắt ngang khi đợt hai bắt đầu (khoảng 0,16 s sau).
- 1003/4004: có tiếng chém (`skill_slash_*`) ngoài tiếng niệm không.
- Chưa có ảnh hay video kỹ năng Hỏa/Băng nào trong `captures/`. Ảnh đối chiếu hiện có là dựng lại từ danh sách vẽ
  (`captures/evidence-hb/img/`) và khung Unity của fix-loi (`captures/evidence-hb/mock/`).

## Đối chiếu Codex (bước 3)

Chạy 01/12. Lời nhắc mù (chỉ #, tên trung tính, file:line của fix-loi, tên lớp, địa chỉ `a74`; không đưa số, địa chỉ hay kết
luận của Claude): `captures/evidence-hb/codex/prompt-11a.md` (chung + 1000–1004), `prompt-11b.md` (1005–1008),
`prompt-11c.md` (Băng). Kết quả: `codex/11a.md`, `codex/11b.md`. Lượt `11c` chạy được khoảng 15 phút rồi dừng vì Codex **hết
hạn mức** ("usage limit", mở lại 02/12 07:29), không có bảng cuối; các ghi chú giữa chừng của nó ở `codex/11c-partial.md`. Ba lời
nhắc hẹp `prompt-11d/e/f.md` (vị trí tâm ô và neo 1006, nhịp Drop/Still/Poison/Palm và `sqke`, âm chém và `sqke` dùng lại) đã
viết sẵn nhưng **Codex chưa chạy (hết quota)**. Mọi chỗ khác nhau và mọi ❓ dưới đây đều do phía Claude tự phân xử bằng giả lập
(bộ vá của `captures/evidence-loi/H.py`), r2 và jtrace; script ở `captures/evidence-hb/settle/`.

Codex lượt rộng cho rất ít kết luận: 15/82 dòng có ✅/❌, 52 dòng ❓ ("chưa giải đối số `a75/a76`", "chưa nối dữ liệu tấm"),
15 dòng chỉ thuộc lượt `11c` ghi "Codex chưa chạy (hết quota)". Trong 15 dòng có kết luận: 12 trùng Claude, 3 khác, cả 3 đều phân xử cho Claude.

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| H0 | ❌ | ❓ (`x()` = `m/2` = 21 đơn vị bàn; chưa theo tới `a75`) | ❌ giữ: giả lập `a74` (`a74hb.out`) cho `a75(1001, 558, 165, …)` với ô (1,4) = tâm ô trên màn |
| H1 | ✅ | ✅ (cùng cách đọc cllt.db) | ✅ |
| H2 | ✅ | ❓ | ✅: chạy lại `snd.py`, `sqfp.c` 0xc7bdf4 = `skill_cast_fire` (1xxx), `skill_cast_ice` (4xxx) |
| H3 | ❌ | ❓ | ❌ giữ: chạy lại `snd.py`, `sqfp.d` 0xc7bfd8 chỉ khác null ở 1003 `skill_slash_fire`, 4004 `skill_slash_ice`; `strref`: hai chuỗi chỉ được nạp trong `sqfp` |
| H4 | ✅ | ❓ | ✅ (checklist 04 + 10 G6) |
| H5 | ✅/❌ | ❌ (`a_` gọi hook rồi mới tăng `o`; 1005 động tác rỗng, 1008 một ô nên không thấy; 4002 tới ô sau sớm 1 lần) | trùng: phần ❌ là 4002-3 |
| H6 | ❌ | ❌ (`11c` giữa chừng: `sqof`, `sqoh` gán `o = −1`) | ❌ |
| H7 | ❌ | ❓ ở 11a; ❌ cùng cơ chế ở 1005-6 (11b) | ❌: chạy lại `ke.py` (c = 1: T1 ô `[1]` … T8 ô `[8]`, tắt T9; c = 25: T25…T32, tắt T33) |
| H8 | ✅ | ✅ | ✅ |
| H9 | ❓ | ❓ | **❌ (sửa sau bước 3)**, xem "❓ đã giải" |
| 1000-1 | ✅ | ❓ | ✅ |
| 1000-2 | ❌ | ❓ | ❌ |
| 1000-3 | ✅ | ❓ (`11c` giữa chừng: 4000/4008 gọi thêm `rand(7)`, remake bỏ) | ✅ giữ: lời gọi `rand(7)` bị bỏ kết quả và `sqtf` là bộ số ngẫu nhiên riêng của máy khách, bỏ nó không đổi hình nào |
| 1000-4 | ✅ | ❓ | ✅ |
| 1000-5 | ✅ | ❓ | ✅ |
| 1000-6 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 1000-7 | ✅ | ❓ | ✅ |
| 1001-1 | ❌ | ❓ | ❌ (như H0) |
| 1001-2 | ✅ | ❓ | ✅ |
| 1001-3 | ✅ | ❓ | ✅ |
| 1001-4 | ✅ (+ ❓ phụ) | ❓ | ✅; ❓ phụ (tick viên đổi hình) vẫn mở |
| 1001-5 | ✅ | ❓ | ✅ |
| 1002-1 | ✅ | ❓ | ✅ |
| 1002-2 | ✅ | ❓ | ✅ |
| K-1 | ✅ | ❓ (`sqef.a_` gọi `sqmx.a(bên, 34, 24, true)`, khớp số remake) | ✅ |
| K-2 | ✅ | ❓ | ✅ |
| K-3 | ✅ | ✅ | ✅ |
| K-4 | ❌ | ❓ | ❌ (như H7) |
| K-5 | ✅ | ❓ | ✅ |
| K-6 | ❌ | ❓ | ❌ (như H3) |
| 1004-1 | ✅ | ❓ | ✅ |
| 1004-2 | ✅ | ❓ | ✅ |
| 1004-3 | ✅ | ❓ | ✅ |
| 1004-4 | ✅ | **❌** (T11: "hook tăng `g` rồi so với 16 − 5") | **✅ (Claude đúng)**: giả lập `sqnt` với móc lệnh ở 0x16b608c: `cmp w9, w8` so **`o`** (0, 1, …) với 11, khớp ở lần cập nhật **12** và 6 `sqke` bật đúng lần đó; nhánh `g + 1` (0x16b5d20) không bao giờ chạy, `g` = 1 suốt (`a()` gán 1). `settle/sqnt_place.py` |
| 1004-5 | ✅ | ❓ (công thức trùng) | ✅ |
| 1004-6 | ❌ | ❓ | ❌ |
| 1004-7 | ✅ | ❓ | ✅ |
| 1005-1 | ✅ | ❓ | ✅ |
| 1005-2 | ✅ | ❓ (−60, neo 6, −50 trùng) | ✅ |
| 1005-3 | ✅ | ❓ (công thức trùng) | ✅ |
| 1005-4 | ❌ | ❓ | ❌ giữ: `bin_1005_0.json` tới nơi T14→T15 (`l = 0`), luồng 2 vẽ T18 (`l = 1, o = 1`), đợt nổ 2 ở T19 |
| 1005-5 | ❌ | ❌ (cùng một mảng 6 `sqke(0)`, gọi lại `a(III)`) | ❌ |
| 1005-6 | ❌ | ❌ | ❌ |
| 1005-7 | ✅ | ❓ | ✅ |
| 1005-8 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 1005-9 | ✅ | ❓ (`11c` giữa chừng: số của 4005 khớp) | ✅ |
| 1006-1 | ✅ | ❓ | ✅ |
| 1006-2 | ❌ | ❓ | ❌ |
| 1006-3 | ✅ | ❓ | ✅ |
| 1006-4 | ✅ | ❓ | ✅ |
| 1006-5 | ❌ | ❌ (neo 36 phép 0, hoặc phép 2 neo 40) | ❌ trùng; giá trị sửa vẫn là **neo 36, không lật**: hai lời gọi `sql.a(sqp, …)` Codex đọc (0x16c4388, 0x16c4ed8) là nhánh **không có tấm** (vẽ ảnh dự phòng `i`); khi có tấm, `sqnv.a_` đi `sqc.a(sql, III)` (0x16c3454) lấy neo của động tác 1 = 36, `bin_1006m/c.json` T20–T27 phép 0 neo 36 |
| 1006-6 | ✅ | ❓ | ✅ |
| 1006-7 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 1006-8 | ❌ | Codex chưa chạy (hết quota) | ❌ |
| 1006-9 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 1006-10 | ✅ | ❓ (`11c` giữa chừng: số của 4006 khớp) | ✅ |
| 1007-1 | ✅ | ❓ | ✅ |
| 1007-2 | ❌ | ❓ | ❌ |
| 1007-3 | ✅ | ❓ | ✅ |
| 1007-4 | ✅ | **❌** (`C, D = 103, 126` nên góc lệch 26,5) | **✅ (Claude đúng)**: `C = 103, D = 126` nằm **trong** `if (b(1007) == null)` của `sqnw()` (jadx), chỉ dùng khi thiếu tấm; có tấm thì `sqfa.a(sqdx, 0)` lấy hộp động tác (155 × 126), giả lập cho `A = 724` = 801 − 155/2 (`bin_1007m.json`). Tương tự `sqnx` (63, 130) chỉ khi thiếu tấm; riêng `sqok` gán 132, 133 ngoài `if` (đã ghi ở 1007-7) |
| 1007-5 | ❌ | ❓ | ❌ |
| 1007-6 | ❌ | Codex chưa chạy (hết quota) | ❌ |
| 1007-7 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 1007-8 | ❌ | Codex chưa chạy (hết quota) | ❌ |
| 1007-9 | ✅ | ❓ | ✅ |
| 1008-1 | ❌ | ❓ | ❌ |
| 1008-2 | ✅ | ❓ | ✅ |
| 1008-3 | ✅ | ❓ | ✅ |
| 1008-4 | ✅ | **❌** (thứ tự: game gọi `sqmx.c` trước `a75`) | **✅ giữ**: cả hai lời gọi nằm trong cùng một lần chạy `a74` (cùng tick), remake cũng tạo hình và áp phản ứng trong cùng `SkillCaster.Cast`; không có khung nào giữa hai việc nên không thấy khác. Phần Codex nói thêm (remake bỏ số thứ hai `Ticks`) là đúng và được ghi thành ❌ mới N2 |
| 4001-1 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 4001-2 | ❌ | ❌ (`11c` giữa chừng: `o = −1`) | ❌. Codex còn nói "bảng của game 13 ô, remake 12": bảng 13 ô là bảng dự phòng `f11155d` trong `if (b(4001) == null)` của `sqof()`; có tấm thì dùng động tác của tấm 4001099 (12 ô, như remake), giả lập vẽ T1…T12 |
| 4001-3 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 4001-4 | ❓ | ❓ (`11c` giữa chừng thấy `sqll.g(10)`, chưa xong) | **❌ (sửa sau bước 3)**, xem "❓ đã giải" |
| 4002-1 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 4002-2 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 4002-3 | ❌ | ❌ (qua H5) | ❌ |
| 4002-4 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 4002-5 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 4003-1 | ✅ | Codex chưa chạy (hết quota) | ✅ |
| 4003-2 | ❌ | ❌ (`11c` giữa chừng: `o = −1`) | ❌ |
| 4003-3 | ✅ | ✅ (`11c` giữa chừng: `(15, 16)`) | ✅ |
| 4003-4 | ❓ | ❓ (`11c` giữa chừng thấy `sqll.c(bên bị đánh, 10)`, chưa xong) | **❌ (sửa sau bước 3)**, xem "❓ đã giải" |

### ❓ đã giải

- **H9 (sửa sau bước 3): game không có vụ nổ nào trên bàn khi phá viên Kiếm lửa.**
  - Duyệt bảng chuỗi lớp (`strref.py table`) của cả 481 lớp `com.mh`: chỉ `sqef`, `sqke`, `sqnt`, `sqnu` nhắc tới `com.mh.sqke`
    (`settle/sqke_refs.py`). Theo jadx, `new sqke(...)` chỉ có trong hàm dựng `sqnt`, `sqnu` (và `sqoi` qua `sqnu`); `sqef` dựng
    trong mã máy.
  - Hằng 9201 chỉ có ở `sqke` (`f10339b`) và bảng số chia `sqdw` (clinit 0xb24b6c); 9203 cũng vậy. Chuỗi `mini_explosion_fire*`
    không có hàm nào khác nạp.
  - `sqmx.k(I)` (`k72` 0x1460680, đòn kiếm có 6 `sqke`) chỉ được gọi ba chỗ, đều trong `a74`: 0x146dbd8, 0x1470ad8, 0x1471884
    (ba mã kiếm). Không có trong đường ăn viên.
  - Remake `BC:120–121` gọi `Effects.Explode(9201…, x, y, 0)` cho mỗi ô Kiếm lửa bị phá: game không vẽ hình đó → ❌, cùng kết
    luận với checklist 03 mục 87.
- **4001-4 (sửa sau bước 3).**
  - `sqll.g(n)` (`g31` 0x11f36a0), giả lập (`settle/sqll_g.py`): `l` = n khi `l` = 0; `(l + n) / 2` khi `0 < l < n` (5 → 7);
    giữ `l` khi `l ≥ n` (22, 30 giữ nguyên).
  - `sqll.a_` (`a_30`, đoạn 0x11eaa18–0x11eb9c0): khi `l ≥ 1` (`cmp w8, 1; b.lt`) thì gọi `c()` trên từng thanh `V[i]`, `W[i]`,
    `X[i]` (`sqoy`: máu, mana, nộ) rồi `l−−`. Vậy các thanh chỉ chạy trong những tick còn `l`.
  - Với 4001, `a74` gọi `sqll.g(10)` (0x147c2ac). Mọi phản ứng `sqmx.a/c(t, n, m)` cũng đi `sqll.g(m)` (battle-fighters
    "Ai gọi"), ví dụ m = 22 ở 1000.
  - Remake: `SkillHit.Bars` bị bỏ (`SC:50` chỉ nhận `Struck`). Số thứ hai `Ticks` của mọi `Struck` cũng bị bỏ (bộ 4 ở `SC:50` không
    chứa nó). `BarMotion.Tick` (`Core/Battle/Presentation/GemFlight.cs:154–179`) chạy mỗi tick, không có cổng `l`.
  - Kết luận ❌: thanh máu/mana/nộ của remake không dừng sau `l` tick như game. Mức thấy được còn tùy lúc `s2c/19` đặt giá trị
    mới so với `l`.
- **4003-4 (sửa sau bước 3).** `sqll.c(t, 10)` (`c32` 0x11f4084), giả lập với `sqce.n/o` (máu, máu tối đa) và bảng `q` giả
  (`settle/sqll_c.py`):
  - bật tối đa **10** `sqlc` của mảng `k`, mỗi cái `sqlc.a(x0, y0, x1, y1, 10)` (0x11f6674) rồi `g(rand(10))` (chờ, 0x11f6b50);
  - `k` = 10 `sqlc` tấm **9209 động tác 2**, bảng `{0,0,1,1,2,2,3,3,4,4,5,5,5}` (hàm dựng `sqll`, jadx `--show-bad-code`);
  - gốc: `x0 = q[i].x + q[i].w / 2`, `y0 = q[i].y + q[i].h × (1 − máu/máu tối đa)`, với `i` = 1 cho bên 0, 4 cho bên 1. Đây là
    mép trên của phần máu còn lại trong khung máu bên bị đánh;
  - đích: `(x0 − 5 + rand(80), y0 + rand() % 100)`, giống tia động tác 1 của `sqll.a34`.
  - Remake: `SkillHit.Recoil` bị bỏ (`SC:50`), không có chùm tia này → ❌.
  - Đã kiểm 4/4 trường hợp (máu 600 hoặc 1000 / tối đa 1000, bên 0 và bên 1). Số tuyệt đối của `q` lấy từ `sqll.layout()` khi sửa.
- Còn một ❓ phụ ở 1001-4 (tick viên đổi thành Kiếm lửa), như cũ.

### ❌ mới được xác nhận

- **H9**: remake vẽ thừa vụ nổ 9201 trên bàn ở mỗi ô Kiếm lửa bị phá.
- **4001-4 / N2 (chung)**: bỏ `sqll.g(m)`. Gồm `Bars` của 4001 và số thứ hai của mọi `Struck`; thanh HUD không có cổng `l`.
- **4003-4**: thiếu chùm 10 tia `sqlc` (9209 động tác 2) từ khung máu bên bị đánh.

Không có ❌ nào của Claude bị lật. Ba ❌ Codex nêu khác Claude (1004-4, 1007-4, 1008-4) đều sai sau khi kiểm.

### Đếm sau bước 3

82 dòng: ✅ 56, ❌ **26** (23 + H9, 4001-4, 4003-4), ❓ 0 (còn ❓ phụ 1001-4).

### Danh sách ❌ cuối cùng để sửa

Đường dẫn dưới `games/Assets/Games/` của worktree fix-loi. Mục 1–9 giữ nguyên như "❌ và cách sửa" ở trên (đã kiểm lại ở bước
3); mục 10–12 mới.

1. **Tâm ô** (H0, 1000-2, 1001-1, 1006-2, 1006-8, 1007-2, 1007-6, 1008-1):
   - `SS:127` → `CellX(c % n) + half`, `CellY(c / n) + half`;
   - `SS:135` → `CellX`, `CellY`;
   - `SS:157`, `SS:185` → `CellX(c % n + 1)`, `CellY(c / n + 1)`;
   - `SS:165` → `CellX(c % n + 1) + half`, `CellY(c / n + 3) + half`;
   - `SS:174` → `CellX(c % n + 1)`, `CellY(c / n + 2) + half`, và `SS:175` `y2` = `Toward(0, y, o)`;
   - `SS:192` → `CellX(k0 % n + 1) + half`, `CellY(7) + half`.
   - Binary: `sqmx.b/c` 0x13e939c / 0x13e9cb4 đọc tâm viên. Điểm đặt: 0x147e12c, 0x14704fc, 0x1481968, 0x14803ec, 0x1482ca8,
     0x146eed8, 0x147cc58.
2. **1006-5** `SE:139, 223`, `SFS:8` → khi nổ vẽ động tác 1 với **neo 36 của động tác, không lật**; bỏ `ColumnBurstAnchor`.
   `sqnv.a_` 0x16c2578 → `sqc.a(sql, III)` 0x16c3454 / 0x6dd388.
3. **1007-5, 1007-8** `SE:146–154` → tick hết chờ chỉ `_delay--`; tick sau mới `Play(0)`. Ô 1 ở T(trễ + 1), 11 (1007) / 12 (4007)
   lần. `sqnw.b_` 0x16c6b80.
4. **4001-2, 4003-2** `SE:92–97` → `_tick = −1` sau `Play(0)`. Kết quả 12 / 16 lần, T1 ô `[0]`. `sqof.a` 0x170ec1c, `sqoh.a`
   0x1712ec0.
5. **4002-3** `SEM:70` → `_tick = −1`; `SEM:123–125` → `Play(1)` rồi đi tiếp `_tick++` (`return true`). `sqog.a` 0x1710280,
   `sqog.b_` 0x17113f4.
6. **1005-4** `SE:168–178` → tới nơi: `Bursts`, `Play(0)`, rồi đếm trễ ngay trong tick đó. Luồng 2 ở T(tới + 3), đợt 2 ở
   T(tới + 4) (game T18 / T19). `sqnu.b_` 0x16bbd64.
7. **1005-5** `SE:188–200`, `EL:131` → 6 vụ nổ thuộc hiệu ứng, đợt 2 **thay** đợt 1. `sqnu.b_` gọi `e[i].a(x, y, c)` trên cùng
   6 `sqke` (0x16bda0c).
8. **H7, K-4, 1004-6, 1005-6** `EL:161–167` → `if (b.Delay > 0) { if (--b.Delay == 0) b.Age = 1; } else b.Age++;`. Vụ trễ ≥ 1
   vẽ ô 1…8 (8 lần). `sqke.a` 0x10459a4, `sqke.b_` 0x104634c, `sqfa.a_` 0xc31af4.
9. **H3, K-6** `BC:229–230` → phát thêm `skill_slash_fire` (1003), `skill_slash_ice` (4004) (và `skill_slash_lightning` cho
   2005); thêm khóa vào `BattleArt.asset`. `sqfp.d` 0xc7bfd8, `sqnj.a(String, float)` 0x16894ac → `sqnk.run` 0x1687764.
10. **H9** `BC:120–121` → bỏ `Effects.Explode(…)` cho ô Kiếm lửa. Game không có lớp nào vẽ 9201 ngoài `sqke`, và `sqke` chỉ do
    `sqef`/`sqnt`/`sqnu`/`sqoi` dựng. Bằng chứng: bảng chuỗi lớp (`settle/sqke_refs.py`), `sqmx.k(I)` chỉ gọi ở 0x146dbd8,
    0x1470ad8, 0x1471884.
11. **4001-4 / N2** `SC:49–50` (bộ `_hits` bỏ `Ticks` và `Bars`) và `Core/Battle/Presentation/GemFlight.cs:154–179` (`BarMotion`):
    - giữ một bộ đếm `l` cho mỗi `SidePanelView`;
    - mỗi `Struck(n, m)` và `Bars(m)` làm `l = l == 0 ? m : (l < m ? (l + m) / 2 : l)`;
    - các thanh chỉ `Tick()` khi `l ≥ 1`, rồi `l−−`.
    - 4001 gọi với m = 10 (`sqll.g(10)` 0x147c2ac); 1000 gọi `(32, 22)`, v.v.
    - Binary: `sqll.g` 0x11f36a0, `sqll.a_30` 0x11eaa18–0x11eb9c0.
    - Phần `BarMotion` thuộc HUD: sửa chung với checklist thanh máu.
12. **4003-4** `SC:49–50` (bỏ `Recoil`) → thêm chùm tia trên khung máu bên bị đánh:
    - 10 `sqlc` tấm 9209 động tác 2, bảng `{0,0,1,1,2,2,3,3,4,4,5,5,5}`;
    - gốc `(q.x + q.w/2, q.y + q.h × (1 − máu/tối đa))` với khung `q[1]` (bên 0) / `q[4]` (bên 1);
    - đích `(x0 − 5 + rand(80), y0 + rand() % 100)`, chờ `rand(10)`.
    - Chuyển động và vẽ của mỗi tia như tia động tác 1 đã làm (`BattleFighterSpec.Spark`).
    - Binary: `sqll.c` 0x11f4084 (`sqlc.a` 0x11f6674, `g` 0x11f6b50), hàm dựng `sqll` (mảng `k`).

Việc còn lại cho Codex khi có hạn mức (sau 02/12 07:29): chạy `prompt-11c.md` (Băng) và ba lời nhắc hẹp `prompt-11d/e/f.md` để
có đọc độc lập cho 52 dòng ❓ và 15 dòng "Codex chưa chạy (hết quota)". Các dòng đó không ảnh hưởng danh sách ❌ ở trên: mỗi dòng đã có kết quả
giả lập của phía Claude.

## Sửa (bước 4)

Làm 01/12 ở worktree `fix-hb` (đã có sẵn các sửa Lôi của `fix-loi`, chưa commit). Trước mỗi sửa đã chạy lại giả lập của binary 1.1.2
(bộ vá `captures/evidence-loi/H.py`) ở đúng địa chỉ nêu trong checklist; kết quả chạy lại nằm ở `captures/evidence-hb/fix/`:
`a74hb_rerun.out` (giả lập `sqmx.a74` 0x1466a4c, 18 mã × 2 bên, **trùng từng dòng** với `a74hb.out`), `bin_*.json` + `binhb_rerun.out`
(15 lớp hiệu ứng, **trùng từng tick** với bản bước 1), `ke_rerun.out` (`sqke`), `snd_rerun.out`, `snk_snj_rerun.out` (âm),
`sqke_refs_rerun.out` (bảng chuỗi lớp). Không có giá trị nào của binary khác checklist ở các mục đã sửa.

Đường dẫn dưới `games/Assets/Games/`. Test mới: `Tests/EditMode/HoaBangSkillTests.cs` (12 test, viết tắt `HB.`), cộng một test trong
`Tests/EditMode/BattleLiveTests.cs`.

| Mục | Dòng ❌ | Sửa (file:line) | Binary đã kiểm lại | Test |
|---|---|---|---|---|
| 1. Tâm ô | H0, 1000-2, 1001-1, 1006-2, 1006-8, 1007-2, 1007-6, 1008-1 | `Core/Battle/Presentation/SkillScript.cs:125` (1000/4000/4008 `CellX/CellY + half`), `:133` (1001), `:155` (1006), `:163` (1007), `:172–173` (4007, y2 = `Toward(0, y, o)`), `:183` (4006), `:190` (1008); bỏ `ColX/RowY` (không còn ai dùng). `Tests/EditMode/SkillScriptTests.cs:30, 50–58, 66` sửa theo tâm ô | `a74hb_rerun.out`: 1000 (630,141)/(582,381), 4000 (630,237)/(630,189), 4008 (438,189)/(630,333)/(486,429), 1001 (558,165)…(702,309), 1006 (654,309), 4006 (510,309), 1007 (534,333)/(630,477), 4007 (462,237,y2 30)/(606,381,y2 48), 1008 (582,477,y2 60). Địa chỉ 0x147e12c, 0x147e2f8, 0x14704fc, 0x1481968, 0x14803ec, 0x1482ca8, 0x146eed8, 0x147cc58 (qua `sqmx.b/c` 0x13e939c/0x13e9cb4) | `HB.Fireball_1000_ice_arrow_4000_and_meteor_4008…`, `HB.Fire_rings_1001…`, `HB.Columns_1006_and_4006…`, `HB.Lava_1007_ice_swords_4007_and_phoenix_1008…` |
| 1b. 1008 / 4007 y2 (việc bỏ `BoardFactor` của lượt Lôi) | 1007-6, 1008-1 | 4007 `SkillScript.cs:173` từ `0` thành `SkillStage.Toward(0, y, o)`; 1008 `:191` giữ công thức, đúng số khi y đã là tâm ô | `a75(4007, 462, 237, 462, 30, 13)`, `(606, 381, 606, 48, 18)`; `a75(1008, 582, 477, 582, 60, 10)` | như trên (pin 30, 48, 60) |
| 2. Neo khi nổ 1006 | 1006-5 | `Runtime/UI/Screens/Battle/SkillEffect.cs:142–148` (tới nơi: `_flip = false`, `_anchor = X.OwnAnchor`), `:234` (một lời `Show`); `Core/Battle/Presentation/SkillFxSpec.cs:8` `ColumnBurstAnchor = 1006` → `OwnAnchor = -1` | `bin_1006m.json` chạy lại: T20–T27 `(1006099, 1, bước, 801, 420, lật 0, neo 36)`; `sqnv.a_` 0x16c2578 → `sqc.a(sql, III)` 0x6dd388 | `HB.Column_1006_burst_uses_the_action_own_anchor_36_without_mirroring` (neo của tấm = 36, ô 0,1,1,2,2,3,3,3 ở T20–T27, tắt T28, góc vẽ trái + đáy, không lật) |
| 3. Nhịp Drop | 1007-5, 1007-8 | `SkillEffect.cs:162–166`: tick hết chờ chỉ `_delay--`; tick sau `Play(0)`; Ring tách riêng ở `:154–161` (giữ như cũ) | `bin_1007m.json`: chờ 10 → ô `[1]` T11 … T21, tắt T22; `bin_1007c.json` (chờ 13) T14–T24; `bin_4007c.json` T14–T25 (12 lần), tắt T26. `sqnw.b_` 0x16c6b80 | `HB.Lava_1007_and_ice_swords_4007_change_action_the_tick_after_the_wait_ends` |
| 4. `o = −1` của Still | 4001-2, 4003-2, H6 | `SkillEffect.cs:100` `_tick = -1` sau `Play(0)` | `bin_4001.json`: `o` −1 lúc đặt, T1–T12 (12 lần), tắt T13; `bin_4003_0.json` T1–T16, tắt T17. `sqof.a` 0x170ec1c, `sqoh.a` 0x1712ec0 | `HB.Heal_4001_and_ice_blade_4003_start_from_entry_0` |
| 5. Nhịp 4002 | 4002-3, H5 (phần ❌) | `Runtime/UI/Screens/Battle/SkillEffect.More.cs:71` `_tick = -1`; `:123` tới nơi `Play(1)` rồi đi tiếp `_tick++` (bỏ `return false`) | `bin_4002_0/1.json`: bay T1–T6 ô 0,0,1,1,2,2; tới nơi T7 ô `[1]`; T7–T13, tắt T14. `sqog.a` 0x1710280, `sqog.b_` 0x17113f4 | `HB.Poison_4002_flies_from_entry_0_and_bursts_from_entry_1` |
| 6. Luồng chưởng 2 | 1005-4 | `SkillEffect.cs:174–188`: tới nơi `Bursts`, `Play(0)`, rồi rơi xuống nhánh đếm trễ ngay tick đó; hết trễ ở động tác 0 lần sau thì tắt | `bin_1005_0.json`: tới nơi T15, luồng 2 T18 (`l = 1, o = 1`, tại 801), đợt 2 T19; `bin_1005_1.json`: T14, T17, T18. `sqnu.b_` 0x16bbd64 | `HB.Palm_1005_second_stream_three_ticks_after_arrival_and_its_wave_replaces_the_first` (cả hai bên) |
| 7. Đợt 2 thay đợt 1 | 1005-5 | `EffectsLayer.cs:131–140` `Explode` trả về hàm gỡ vụ nổ; `SkillEffect.cs:24–27, 197–208` giữ 6 hàm gỡ, đợt sau gỡ 6 vụ cũ trước khi đặt; bộ số ngẫu nhiên của hiệu ứng tạo một lần (đợt 2 không lặp y hệt đợt 1, như `sqtf` chạy tiếp); `SkillCaster.cs:67` không đổi (lambda trả kết quả `Explode`) | `bin_1005_0.json` T19: chỉ còn 6 vụ mới (vụ T18 ở (814,362) mất); `e[i].a(x, y, c)` trên cùng 6 `sqke` 0x16bda0c | như mục 6 (6 vụ đặt T(tới), 6 vụ T(tới + 4), 6 lần gỡ ở T(tới + 4)) |
| 8. Ô đầu của `sqke` có chờ (kể cả 2005-4 của Lôi) | H7, K-4, 1004-6, 1005-6, 10/2005-4 | `EffectsLayer.cs:176–180`: `if (b.Delay > 0) { if (--b.Delay == 0) b.Age++; } else b.Age++;`. Một chỗ cho mọi người dùng `sqke` (kiếm 1003/2005/4004, 1004, 1005, 4005); không thêm cờ riêng cho kiếm | `ke_rerun.out`: c = 0 → ô `[0]` lúc đặt, T1–T8, tắt T9; c = 3 → T3 ô `[1]` … T10, tắt T11; c = 25 → T25 … T32, tắt T33; c = 1 → T1 … T8. Cùng lớp `sqke` (`sqke.a` 0x10459a4, `sqke.b_` 0x104634c, `sqfa.a_` 0xc31af4) do `sqef`, `sqnt`, `sqnu`, `sqoi` dựng (`sqke_refs_rerun.out`) | `HB.Burst_with_a_wait_shows_entry_1_when_the_wait_ends_and_draws_8_times`, `HB.Sword_bursts_of_2005_show_entry_1_at_the_end_of_the_wait_and_draw_8_times` (mỗi tick T1–T40) |
| 9. Âm chém | H3, K-6 | `Core/Battle/Presentation/SkillScriptSpec.cs:54` `Sword.Sounds`; `Core/Battle/Presentation/SkillScript.cs:277–281` `SlashSound`; `Runtime/UI/Screens/Battle/BattleController.cs:229–230` phát sau âm niệm; `Resources/BattleArt.asset:368–373` thêm 3 khóa (`sfx_skill_slash_{fire,lightning,ice}_01.wav`) | `snd_rerun.out`: `sqfp.d` 0xc7bfd8 chỉ khác null ở 1003 `skill_slash_fire`, 2005 `skill_slash_lightning`, 4004 `skill_slash_ice`; `snk_snj_rerun.out`: `sqnk.run` 0x1687764 → `sqnj.c` 0x1689a2c tra `sqnj.d.get(tên)` | `HB.Swords_1003_2005_4004_also_play_the_slash_sound` |
| 10. Bỏ nổ trên bàn | H9 | `BattleController.cs:119–120` bỏ `Effects.Explode(…)` cho ô Kiếm lửa; bỏ hằng thừa `BattleViewSpec.Open.ExplosionDelay`, `BattleBoardSpec.Fire.Variant` | `sqke_refs_rerun.out`: trong 481 lớp chỉ `sqef`, `sqke`, `sqnt`, `sqnu` có `com.mh.sqke` trong bảng chuỗi | `BattleLiveTests.Breaking_a_fire_sword_piece_draws_no_board_explosion` |

Thêm cho test: `EffectsLayer.BurstStates` (`EffectsLayer.cs:142–148`, `internal`, chỉ đọc) để test đọc (chờ, tuổi) từng vụ nổ.

**Chưa sửa (để nguyên code):**

- **11. N2 / 4001-4 (cổng thanh `l`).** Không chứng minh được bằng binary nên không đổi `BarMotion` / `SkillCaster`.
  - Đọc tĩnh `sqll.a_` (r2): `GetFieldID("l", "I")` 0x11ea9c0–0x11ea9c4, `cmp w8, 1; b.lt 0x11eac04` ở 0x11eaa64. Ba vòng `V/W/X[i].c()V`
    (0x11ead60–0x11eb7dc) nằm ở **phía đích của `b.lt`** (`l < 1`). Nhánh rơi (`l ≥ 1`) đọc lại `l` rồi `b 0x11eb824` thẳng tới đoạn
    `l − 1` (0x11eb848) + ghi `l` (0x11eb968). Cách xếp khối này ngược với câu "thanh chỉ chạy khi `l ≥ 1`" của bước 3. Có thể là do mã
    dịch từ bytecode xếp lại khối nên chưa kết luận được.
  - Giả lập `sqll.a_` 0x11e6dc0 (`captures/evidence-hb/fix/scripts/sqll_a_gate.py`, log `sqll_a_gate{,2,3}.log`) với `l` = 0 và 3:
    hàm rẽ sang nhánh đồng hồ (`Y`, `c.h()`, `b.i`, `ab`, `Z`) rồi thoát, **chưa tới** đoạn đọc `l`; chưa có lần gọi `sqoy.c` nào.
  - Chưa có danh sách mọi chỗ gọi `sqll.g`. Nếu có cổng mà không biết ai nạp `l`, thanh nội lực/nộ sau khi ăn viên có thể đứng im.
  - Cần làm tiếp: giả lập `sqll.a_` với một `sqll` thật (dựng qua hàm dựng, đủ `Y`/`b`/`c`), hoặc nhảy thẳng vào 0x11ea990 với khung
    ngăn xếp đúng; rồi tìm mọi chỗ gọi `g(I)V` của `sqll`.
- **12. 4003-4 (chùm tia `sqll.c(t, 10)`).** Không làm, vì số liệu trong checklist chưa nhất quán với tài liệu đã có:
  - theo `battle-screen.md` ("Toạ độ thanh `q[0..5]`"), `q[1]`/`q[4]` là **thanh nội lực**, không phải khung máu;
  - theo `battle-screen.md` ("Thanh chạy"), `sqce.n/o` là **nội lực / nội lực tối đa** (`m/l` mới là máu). `settle/sqll_c.py` gán nhãn
    `sqce.n/o` là máu.
  - Vậy gốc của chùm có thể là mép thanh nội lực theo tỉ lệ nội lực, chứ không phải khung máu.
  - Còn hai chỗ chưa đo:
    - chuyển động của `sqlc` ở động tác 2 khi đối số thứ 5 là 10 (`sqlc.a` 0x11f6674). `HitSpark` hiện chỉ làm theo tia động tác 1;
    - lúc gọi thì `sqce` đã nhận giá trị mới của `s2c/19` hay chưa.
  - Cần một lượt REA riêng (giả lập `sqll.c` với `sqll` thật và `sqlc.b_` vài tick) trước khi viết code.

**Thử.** Bản chép `scratchpad/unity-hb/games` (rsync từ `fix-hb/games`, bỏ `Library`): **360/360** qua (347 của fix-loi + 12
`HoaBangSkillTests` + 1 `BattleLiveTests`). Kết quả: `captures/evidence-hb/fix/tests-360.xml`.

**Tài liệu cũ:** danh sách "Tài liệu cũ cần sửa" ở trên (battle-skills.md: `sqns`, `sqnv`, `sqnw`, `sqnu`, `sqnx`, `sqok`, `sqke`, âm chém)
vẫn chưa sửa ở lượt này. Thêm: mục `sqll.g` ở battle-skills.md ("thanh chỉ chạy khi `l ≥ 1`") chưa được binary xác nhận (xem mục 11).

## N2 và 4003-4: REA lại (bước 1)

Làm 01/12 trên binary 1.1.2 (`libgdx-flashds.so` + jadx). Mọi số dưới đây đọc tại địa chỉ (r2, jtrace) hoặc có từ giả lập unicorn
(bộ `captures/evidence-loi/H.py`). Bằng chứng: `captures/evidence-hb/n2/` (tên file ghi trong ngoặc). Ở các lần giả lập, chỉ
`sqtf.a(I)I` / `sqtf.a()I` (số ngẫu nhiên) được thay bằng hàng số cố định có ghi lại; mọi hàm còn lại chạy mã máy thật.

### N2 / 4001-4: cổng thanh trong `sqll.a_`

**Kết luận: câu của bước 3 sai, và đề xuất "mỗi `SidePanelView` một `l`" của mục 11 cũng sai.** `l` là bộ đếm **giữ**: trong lúc
`l ≥ 1`, ba thanh của **bên `d`** (bên vừa bị đánh) đứng yên và `l` giảm 1 mỗi tick. Bên kia vẫn chạy mỗi tick. Khi `l ≤ 0`, cả 6
thanh chạy. `sqll` chỉ có **một** cặp `d`, `l` cho cả trận.

Lý do lần giả lập trước thoát sớm: thân cổng nằm trong vòng `for (i = 0; i < G.length; i++)` (0x11e9338: `cmp i, G.length; b.ge
0x11eba3c`). Lần trước đặt `G` rỗng nên vòng bị bỏ qua. Ở đây `G` = 2 bên, mỗi bên một `sqce` có `sqcc`, còn `n`, `S` = `int[2]`
(`drive.py`, `auto.py`, `t1.log`, `t2.log`).

Khối lệnh (`sqll_a_full.dis`, `pD` từ 0x11e6dc0):

| Địa chỉ | Lệnh | Nghĩa |
|---|---|---|
| 0x11ea83c–0x11ea840 | `GetIntField` (id ở `[…+0x140]`) | đọc `sqll.d` (giả lập: `GET sqll.d`) |
| 0x11ea88c–0x11ea890 | `cmp w22, w8; b.ne 0x11eac04` | `i ≠ d` → nhảy thẳng tới khối thanh |
| 0x11eaa18–0x11eaa1c | `GetIntField` "l" | chỉ đọc khi `i == d` |
| 0x11eaa64–0x11eaa68 | `cmp w8, 1; b.lt 0x11eac04` | `l < 1` → khối thanh |
| 0x11eabfc → 0x11eb848 → 0x11eb9c4 | đọc lại `l`, `sub w8, w8, 1`, `SetIntField l` | `l ≥ 1` → `l − 1`, **bỏ** ba thanh của bên `i` |
| 0x11eac04 … 0x11eb7c8 | `V[i].c()`, `W[i].c()`, `X[i].c()` (`sqoy.c` 0x173cd00) | ba thanh máu / nội lực / nộ của bên `i` chạy một bước |

Viết lại: `for i in 0..1: if (i == d && l > 0) l--; else { V[i].c(); W[i].c(); X[i].c(); }`.

Giả lập một tick `sqll.a_` (`gate.py` → `gate.out`), `sqoy.c` được ghi lại:

| `d` | `l` trước | `l` sau | thanh chạy |
|---|---|---|---|
| 0 | 0 | 0 | V0 W0 X0 V1 W1 X1 |
| 0 | 1 / 2 / 3 / 10 | 0 / 1 / 2 / 9 | V1 W1 X1 |
| 0 | −1 | −1 | cả 6 |
| 1 | 0 | 0 | cả 6 |
| 1 | 1 / 2 / 3 / 10 | 0 / 1 / 2 / 9 | V0 W0 X0 |
| 1 | −1 | −1 | cả 6 |

`sqce.p()` (`sqcc.x`, `sqcc.w` = (5,0), (0,5), (5,5)) không đổi kết quả. Chạy liền 13 tick với `d = 1`, `l = 10`: T1–T10 chỉ bên 0
chạy (`l` 10 → 0); **T11** bên 1 chạy lại; từ đó mọi tick cả hai bên đều chạy.

**`sqll.g(n)`** (0x11f36a0, `settle/sqll_g.py`): `l = (l == 0) ? n : (l < n ? (l + n) / 2 : l)`, chia nguyên (5 → 7 với n = 10).

**Ai đặt `d`.** `sqll.a34(bên, n, z)` (0x11f743c) ghi `d = bên` ở 0x11f9354, `e = n` (`a34_g.out`: bên 1 → `d = 1`, bên 0 → `d = 0`).
Hàm dựng `sqll` (jadx) không gán `d`, `l`, nên lúc mở trận cả hai là 0.

**Mọi chỗ gọi `sqll.g(I)V`.** Quét toàn binary tìm nơi nạp chuỗi "g" (pool 5256) cùng "(I)V" (pool 614) trong vòng 8 lệnh: 62 chỗ
(`find_gI.py` → `find_gI.out`). jtrace cả 49 hàm (`trace_all.py`, `traces/`) rồi lấy lớp nạp ngay trước mỗi lời gọi `g(I)V`
(`gcallers.py` → `gcallers.out`). Chỉ 3 lời gọi nhắm `com.mh.sqll`:

| Chỗ gọi | Đối số (giả lập) | Ghi chú |
|---|---|---|
| `sqmx.a66` 0x14544b0 (`sqmx.a(bên, n, m, z)` 0x1453db0) | `m` nguyên vẹn: (1,32,22,0) → `sqll.a(1,32,false)` rồi `g(22)`; (0,15,16,0) → `g(16)`; (1,36,26,1) → `g(26)` (`a34_g.out`) | `a34` (đặt `d`) luôn chạy **trước** `g` |
| `sqmx.a74` 0x147c2ac (mã 4001) | `g(10)` (`a74hb.out`: 4001 chỉ có `sqll.g(10)`) | **không** gọi `a34` → `d` giữ bên bị đánh gần nhất |
| `sqll.a34` 0x11f79e4 | `g(l)`, tức `g` với chính `l` hiện có (giả lập `l` = 0 / 7 / 30 / 5 → `g(0)`, `g(7)`, `g(30)`, `g(5)`) | theo công thức trên, `g(l)` không đổi `l`: lời gọi này không có tác dụng |

Người gọi `sqmx.a66`:
- `sqmx.c65` (0x1453a98) = `a66(…, false)` (jtrace `traces/sqmx_c65.trace`: `Method a (IIIZ)V`, `w6 = 0`). Đây là phản ứng của kỹ
  năng (`react_c`), ví dụ 4003 → `c(bên kia, 15, 16)` trong `a74hb.out`;
- `a74` gọi thẳng `a66(…, false)`, ví dụ 1000 → (bên kia, 32, 22);
- `a56` 0x1440a44 (ăn kiếm): `(1 − j, 36, 26, true)`;
- tick `sqef` 0xb8ffac (kiếm 1003/2005/4004): `(1 − bên, 34, 24, true)`;
- `sqnc.w69` 0x156bc80: `(bên, 14, 4, true)`.

Ba chỗ cuối theo bảng "Chỗ gọi `sqmx.a(…, true)`" của battle-fighters.md (đọc lại, không giả lập lại ở lượt này).

**Thanh chạy thế nào, theo tick.**
- **`Struck(n, m)` lên bên `t`** (= `sqmx.a66/c65`): `d = t`, rồi `l = g(l, m)`.
  - Ở `m` lần `sqll.a_` tiếp theo, ba thanh bên `t` đứng yên. Bên kia vẫn theo `BarMotion` mỗi tick.
  - Lần thứ `m + 1`, thanh bên `t` chạy tiếp từ giá trị đang hiện, tới đích mà `s2c/19` đã đặt (`sqll.a37` 0x11ff6e8, jtrace
    `traces/sqll_a37.trace`: chỉ `J`, `equals`, `sqce.l/m/n/o/q/r` và `sqoy.a(IIII)`, **không** đụng `d` hay `l`).
  - Đòn mới tới khi còn `l` thì gộp theo `g` và `d` đổi sang bên mới. Thanh của bên cũ chạy lại ngay tick sau.
- **`Bars(10)` của 4001**: chỉ `l = g(l, 10)`, `d` giữ nguyên. Thanh bị giữ là của bên bị đánh gần nhất (bên 0 nếu trận chưa có
  đòn nào), **không** phải bên dùng 4001.
- Thứ tự trong một khung: `sqmx.A()` (0x1407844, được `sqmx.j()` 0x13fe63c gọi ở 0x14051b8) chạy `a_()` của danh sách hiệu ứng `G`,
  `H`, `I` (`sqkm`), `U` (`sqef`), `V` (`sqei`) **trước** `d.a_()` = `sqll.a_` (0x140cd1c) (`traces/sqmx_A38.trace`). Vậy `g` gọi
  từ tick của hiệu ứng (ví dụ `sqef`) được đếm ngay trong cùng khung đó.

**Remake.** `SC:49–50` chỉ giữ `(Delay, Side, Count, Rush)` của `Struck`: bỏ `Ticks`, bỏ `Bars`. `SidePanelView.Step` (`:95–100`)
gọi `BarMotion.Tick()` cả ba thanh mỗi tick, không có giữ. `BattleController.ClearWave` (`:103–107`, ăn kiếm = `a56`) cũng không
giữ 26 tick. `BarMotion` (`GemFlight.cs:154–179`) đúng từng bước với `sqoy.c` khi nó được gọi; cái sai nằm ở chỗ **gọi** nó. → ❌.

**Sửa cần làm (chưa sửa):**
1. Thêm một bộ giữ chung cho cả trận, đặt ở `BattleStage`, không đặt ở từng `SidePanelView`: `int HoldSide` (= `d`, ban đầu 0),
   `int Hold` (= `l`, ban đầu 0), và `static int Merge(int l, int n) => l == 0 ? n : (l < n ? (l + n) / 2 : l)`.
2. `SkillCaster` (`SC:49–50`, `Flush`):
   - giữ `Ticks` trong `_hits`;
   - khi áp một `Struck`: `HoldSide = side; Hold = Merge(Hold, ticks)`, cùng lúc với `Fighter(side).Struck(count, …)`;
   - xử lý `SkillHitKind.Bars`: chỉ `Hold = Merge(Hold, hit.Ticks)` (4001: 10), không đổi `HoldSide`.
3. `BattleController.ClearWave` (ăn kiếm): thêm `HoldSide = 1 − side; Hold = Merge(Hold, 26)` (`a56` → `a66(1 − j, 36, 26, true)`).
   Đòn lao của kiếm kỹ năng (`SkillHit.Rush`, 34/24) đã đi qua mục 2 nhờ `Ticks` = 24.
4. `BattleStage.Step` (`:132–141`): bỏ `foreach (p in _panels) p.Step()` ở dòng 133. Sau `Skills.Step()` (dòng 138, để giống
   `sqmx.A()`: hiệu ứng trước, `sqll.a_` sau) thì chạy:
   `for (s = 0; s < 2; s++) { if (s == HoldSide && Hold > 0) Hold--; else _panels[s].Step(); }`.
5. Test (đề xuất): `Struck(t = 1, m = 10)` → 10 tick thanh bên 1 không đổi, bên 0 vẫn chạy, tick 11 bên 1 chạy. `Merge` 0→10,
   5→7, 22 giữ 22. `Bars(10)` sau một `Struck` lên bên 0 giữ bên 0.

### 4003-4: chùm tia `sqll.c(t, 10)` (0x11f4084)

**Lúc gọi.** `a74` với mã 4003 (`a74hb.out`): `a75` (hình) → `a76` → `sqll.c(bên kia, 10)` → `sqmx.c(bên kia, 15, 16)`, cùng một lần
chạy `a74` (lúc niệm, không trễ). `sqmx.c` = `a66(…, false)`, nên 4003 còn có 15 tia động tác 1 ở thanh máu và giữ thanh 16 tick
(mục N2).

**Thanh nào, cặp số nào** (giả lập `sqll_c2.py` → `sqll_c_s0.out`, `sqll_c_var.py` → `sqll_c_var.out`, `sqce_get.py` →
`sqce_get.out`):
- Hàng `q`: bên 0 → `q[1]`, bên 1 → `q[4]` (`ELEM q[1]` / `q[4]`). Đây là **ruột thanh nội lực** `(L + 14, M + 51, 179, 10)` theo
  battle-screen.md, trùng `SidePanelView.ManaTarget` của remake (`TroughX + FillInset = 14`, `ManaY + FillInset = 51`, 179 × 10).
- Cặp số: `sqce.n()` / `sqce.o()` của người đang đứng `G[t][T[t]]`. Giả lập: `n()` = `sqcc.v`, `o()` = `sqcc.u`. Đối chiếu: `l()` =
  `sqcc.s`, `m()` = `sqcc.t`, `q()` = `sqcc.x`, `r()` = `sqcc.w`. Theo battle-screen.md ("Thanh chạy"), `n/o` là **nội lực hiện tại /
  nội lực tối đa**. Nhãn "máu / máu tối đa" của bước 3 sai.
- Gốc tia (thanh **nằm ngang**, `q.h ≤ q.w`): `x0 = sqll.a33(q, z = (t == 1), n, o)` (0x11f6d34), `y0 = q.y + q.h / 2`:
  - `c = max(0, min(n, o))`;
  - bên 0: `x0 = q.x + q.w·c / o` (2000 + 179·300/1000 = 2053);
  - bên 1: `x0 = q.x + q.w − q.w·c / o` (5000 + 179 − 53 = 5126);
  - đầy (1000/1000), bên 1 → `x0 = q.x` (5000); rỗng (0/1000), bên 0 → `x0 = q.x` (2000).
  Vậy gốc là **mép ruột nội lực** theo tỉ lệ nội lực.
- Thanh **đứng** (`q` 10 × 418, khung dọc): không gọi `a33`; `x0 = q.x + q.w / 2`, `y0 = q.y + q.h − q.h·c / o` (2005, 493). Công thức
  của bước 3 chỉ đúng cho trường hợp này. Remake dùng khung ngang (`bhud_panel_tall`), nên lấy nhánh ngang.

**Số tia, đích, chờ.**
- Duyệt cả 10 `k[i]`. Cái nào `y()` = false (`sqfk.F`) thì được bắn:
  - đích `(x0 − 5 + rand(80), y0 + nextInt() % 100)` (`nextInt` có dấu);
  - `sqlc.a(x0, y0, đx, đy, 10)`, trong đó 10 là hằng (x7 = 0xa ở 0x11f6674), không phải đối số thứ hai của `sqll.c`;
  - rồi `g(rand(10))` (`sqfa.o` = bước hình đầu).
- 4 tia còn sống → chỉ bắn 6. Đối số thứ hai = 3 vẫn bắn 10.
- `k` = 10 `sqlc` tấm 9209 **động tác 2**, bảng `{0,0,1,1,2,2,3,3,4,4,5,5,5}` (jadx `--show-bad-code` hàm dựng,
  `captures/evidence-verify0406/verify0406/jx/sources/com/mh/sqll.java:294–301`: `a(sqdx, 2, bArr)`).

**Chuyển động mỗi tick** (`spark_ticks2.py` → `spark_ticks2.out`). Chuỗi đầy đủ: `sqll.c(0, 10)` rồi 30 lần `sqll.a_`. Các `sqlc`
dựng bằng chính `sqll.a(sqdx, 2, byte[][])` (0x116bcc4) từ `vfx/battle/9209.fx.bytes`. Mỗi tick `sqll.a_` gọi `k[i].a_()` =
`sqfa.a_` (0xc31af4), hàm này gọi `sqlc.b_` (0x11045d0). `sqfk.b(a, b, n) = max(1, |b − a| / n)` (0xc63974). `sqlc.c(p, q, r, s)`
dời `A`, `B` tối đa `r`, `s` và kẹp ở đích (0xc63410 → `g` 0xc63c8c, `h` 0xc64cb4).
- **T1–T10**: chờ, `sqlc.b` 10 → 0, đứng ở gốc (2053, 205).
- **T11 → tới đích 1**: mỗi tick `r = sqfk.b(A, p, 4) + rand(2)`, `s = sqfk.b(B, q, 8) + rand(2)`, rồi `c(p, q, r, s)`. Ví dụ
  (2054,207), (2056,210), (2058,212), (2059,214) … (2059,226).
- **Tick tới đích 1** (T24 trong ví dụ), cùng tick đó:
  - `sqlc.a = 1`;
  - đích 2 = `(A + rand(20), B + rand(100))` = (2060, 269);
  - `r = sqfk.b(A, p, 14) + rand(2)`, `s = sqfk.b(B, q, 10) + rand(2)`;
  - dời một lần (B = 231).
- **Pha 2**: mỗi tick `r++`, `s++` rồi `c(p, q, r, s)` (B 236, 242, 249, 257, 266: rơi nhanh dần). Tick tới đích 2 thì `F = 0`
  (tắt), T30 trong ví dụ.
- `b_` không đọc gì khác ngoài `a`, `b`, `p`, `q`, `r`, `s`, `A`, `B`. Vậy tia động tác 1 của `a34` cũng đi đúng đường này, chỉ khác
  số chờ.

**Remake.** `SkillHit.Recoil` của 4003 (`SkillScript.cs:142`, `P.IceRecoil = 10`) bị `SC:49–50` bỏ, nên không có chùm này. → ❌.

**Sửa cần làm (chưa sửa):**
1. `SkillCaster`: xử lý `SkillHitKind.Recoil` (bên `t`) bằng một chùm `sqlc` động tác 2:
   - giữ một bể **10** tia cho cả trận (tia còn sống chiếm chỗ; mỗi lần chỉ bắn chỗ trống);
   - gốc lấy theo `Panel(t).ManaTarget`, với `c = clamp(Mana, 0, ManaMax)` của `Fighter t` lúc niệm:
     `x0 = t == 0 ? x + w·c/max : x + w − w·c/max` (chia nguyên), `y0 = y + h/2`;
   - mỗi tia: đích `(x0 − 5 + rng.Next(80), y0 + rng.Next(int.MinValue, int.MaxValue) % 100)`, chờ 10, bước hình đầu `rng.Next(10)`.
2. Chuyển động: viết lớp mới (hoặc mở rộng `HitSpark`) theo `sqlc.b_` ở trên: chờ, pha 1 (/4, /8 + rand(2)), tới nơi thì đích 2
   (`+rand(20)`, `+rand(100)`), bước /14, /10 + rand(2), mỗi tick +1, tới đích 2 thì tắt.
3. Vẽ: tấm 9209 động tác 2, bảng 13 bước như tia động tác 1; không vẽ khi còn chờ (`sqlc.a_4` 0x1108ef0, xem battle-fighters.md).

### ❓ còn lại

- ❓ Thứ tự trong khung giữa lúc `a74` / `a56` chạy (từ `sqnc` khi xử lý gói) và `sqmx.A()` → `sqll.a_`. Thứ tự này quyết định `g(m)`
  của đòn kỹ năng / ăn kiếm có được trừ ngay trong khung gọi hay từ khung sau (lệch 1 tick). Đã biết: hiệu ứng (`sqkm`, `sqef`,
  `sqei`) chạy trước `sqll.a_` trong `sqmx.A()`.
- ❓ Lúc `sqll.c` đọc `sqce.n/o` thì `s2c/19` (`sqll.a37` / `sqnc.a3`) đã áp nội lực mới chưa, tức gốc theo nội lực trước hay sau đòn.
- ✅ (03/12) `sqll.d` chỉ được ghi ở `sqll.a34` 0x11f9354: quét toàn bộ lời ghi trường `d` của `sqll` trong `libgdx-flashds.so`.
- ❓ Hình của tia động tác 2. Giả lập không chạy được phần bước hình của `sqfa.a_` vì `sqfa.m` = null với `sqlc` dựng qua emulator
  (hàm dựng Java `sqlc(sqdx, int)` không chạy). Cờ lặp và ô của động tác 2 trong `9209.fx.bytes` chưa đọc; tạm coi như động tác 1
  (cùng bảng, battle-fighters.md).
- ✅ (03/12) Đối số thứ hai của `sqll.c` (10) không được dùng: `sqll.c32` 0x11f4084 chỉ giữ `w2` (`mov w21, w2` 0x11f40a8), không đọc `w3`.
- ❓ (ngoài phạm vi, cho chủ checklist tia trúng đòn) `HitSpark` (`Core/Battle/Presentation/HitSpark.cs:43–60`, `BattleFighterSpec.Spark` `Land = 4`,
  `Fall = 5`, `Floor = 40`) là trường hợp riêng `rand(100) = 40`, `rand(20) = 0` của pha 2 ở trên. `sqlc.b_` thật lấy đích 2 bằng
  `+rand(20)` ngang và `+rand(100)` dọc, bước đầu `|Δ|/14`, `|Δ|/10` + `rand(2)` rồi tăng 1 mỗi tick ở **cả hai trục**. Nên REA lại
  `HitSpark` với `spark_ticks2.py`.

## Xác minh hai bên (Claude + Opus độc lập)

Làm 01/12 trên bản chụp cố định `captures/evidence-hb/verify/snapshot/Games/` (code của fix-hb). Codex hết lượt nên bên thứ hai là một
agent Opus chạy mù: nó chỉ có đề `captures/evidence-hb/verify/blind/prompt.md`, không được đọc docs, các `.md`, `captures/evidence-*` hay
`Tests/`. Kết quả của nó nằm ở `captures/evidence-hb/verify/blind/out.md` (+ `work/`). Bên Claude REA lại từ đầu bằng giả lập (bộ vá
`captures/evidence-loi/H.py`) và dựng lại số của remake bằng dotnet từ `Core/**` của bản chụp. Bằng chứng nằm ở
`captures/evidence-hb/verify/claude/` (`verdict.txt` liệt kê script và log của từng dòng).

Mã dòng của Opus: A1–A9 (chỗ trên bàn), B1–B8 (từng tick), C1–C6 (`sqke`), D1 (âm).

| # | Claude | Opus | Kết luận |
|---|---|---|---|
| 1. Tâm ô (H0, 1000-2/4000/4008, 1001-1, 1006-2, 1006-8, 1007-2, 1007-6, 1008-1 = A1–A6, A8) | ✅ `a74` (`a74_run.out`, `a74_1001.out`) trùng `SkillScript.Plan` (`remake_dump.txt`) ở mọi mã, cả hai bên: 1000 (630,141) (582,381); 4000 (630,237) (630,189); 4008 (438,189) (630,333) (486,429); 1001 (558,165)…(702,309); 1006 (654,309); 4006 (510,309); 1007 (534,333) (630,477); 4007 (462,237) (606,381); 1008 (582,477). Điểm đầu, điểm xoay và tỉ lệ cũng trùng | ❌ cho rằng viên có A/B ở góc ô nên game thấp hơn remake (−24, −24) ở mọi dòng | **PASS, giả lập phân xử** (`board_real.py` → `board_real.out`, không giả định gì về viên). `sqbl.a_(II)` 0x807a88 đặt `sqno = (A−21, B−21, 336, 336)`. `sqmx.w()` 0x13e7b30 đặt `m = 48`, `o = 48/42`, khung màn `p = (sqno.a, sqno.b, m<<3, m<<3)`. Muốn khung màn ở (342, 93) thì bàn phải ở `sqbl.A/B = (363, 114)`. Viên đặt kiểu `sqbl.a5/a6/a7` (`sqbl.A + 42·cột`, `sqck.d` 0x9765ec ghi `A = x`): cột 5 có A = 573, `sqmx.b/c` cho (606, 117) = tâm ô trên màn. Opus đặt `sqbl.A/B = (342, 93)`, vì nó đọc `p` lấy từ `sqno` và tưởng đó là `sqbl.A/B`; khi đó khung màn rơi về (321, 72), sai kịch bản. Lôi G2 vẫn đúng, `CellX/CellY` (tâm ô) và các chỗ gọi của fix-hb đúng |
| 1b. y2 của 4007 / 1008 (A7, A9) | ✅ `a75(4007, …, 462, 30)`, `(…, 606, 48)`, `a75(1008, …, 582, 60)` = `SS:173`, `SS:191` | ❌ 27/45 và 57, chỉ do mô hình góc ô ở dòng 1. Opus cũng xác nhận `sqnw.a` không đọc y2, còn `sqnx` dừng ở `q = y2 − D` giống remake | **PASS, giả lập phân xử** (như dòng 1) |
| 2. Neo khi nổ 1006 (1006-5, B1) | ✅ `run_1006.out`: T20–T27 động tác 1, ô 1…8, tại (801,420), không lật, neo 36; cột ô T17–T24 tại (654,309) | ✅ như vậy | **PASS** |
| 3. Nhịp Drop (1007-5, 1007-8, B2, B3) | ✅ 1007 chờ 13: T1–T13 không vẽ (động tác 1 rỗng), T14–T24 ô 1…11, tắt T25; 4007: T14–T25 ô 1…12, tắt T26 | ✅ (thêm chờ 10: T11–T21) | **PASS** |
| 4. `o = −1` của Still (4001-2, 4003-2, H6, B4, B5) | ✅ 4001 T1–T12 ô 0…11, tắt T13; 4003 T1–T16, tắt T17, cả hai bên | ✅ | **PASS** |
| 5. Nhịp 4002 (4002-3, H5, B6) | ✅ bay T1–T6 ô 0…5 (83/tick), T7 động tác 1 ô 1 tại đích, tới T13, tắt T14; bên 1 lật 2, neo 6 | ✅ | **PASS** |
| 6. Luồng chưởng 2 (1005-4, B7) | ✅ bên 0: tới nơi + đợt 1 ở T15, luồng 2 T18 (`l = 1, o = 1`, x 801), đợt 2 T19; bên 1: T14 / T17 (x 224) / T18; 4005 như 1005 | ✅ | **PASS** |
| 7. Đợt 2 thay đợt 1 (1005-5, B8, C4 phần đợt 2) | ❌ vụ đợt 1 biến mất là đúng. Nhưng game **dùng lại** 6 đối tượng `sqke`: `sqke.a(x, y, 0)` → `sqfa.b_(1)` không đặt lại `o` khi động tác vẫn là 1. Ô k của đợt 2 có chờ 0, nếu vụ đợt 1 ở ô đó còn đang nổ (chờ đợt 1 ≤ 3), thì nhảy sang chỗ mới và **vẽ tiếp từ ô đang dở**. `run_1005.out`, ô 4: ô 4…8 ở T19–T23 (5 lần), tắt T24. Remake: ô 0…8 ở T19–T27 | ❌ cùng kết luận (`sqfa_probe.log`, `ticks4b.log`: T19 vẽ ô 1 nối tiếp, hết sau T24) | **❌** (hai bên cùng thấy) |
| 8. Ô đầu của `sqke` có chờ, mọi người dùng (H7, K-4, 1004-6, 1005-6, 2005-4; C1, C2, C3, C5, C4 phần đợt 1) | ✅ chờ 0: vẽ ngay tick đặt với ô 0, 9 lần. Chờ c ≥ 1: ô 1 ở T(c), 8 lần. 1004 đặt ở T12, sau khi đã cập nhật `sqke` của tick đó (vụ chờ 0 T12–T20, chờ 5 T17–T24, tắt hết T25). Kiếm (`sqef`, 6 `sqke` mới mỗi lần dùng, 2005 dùng tấm 9202): chờ 25 → T25–T32, chờ 30 → T30–T37. `EL:176–181, 212–216` cho đúng các số đó, cả khi đặt trong `Skills.Step` (Lion/Palm) lẫn trong `Cast` (kiếm) | ✅ | **PASS** |
| 9. Âm chém (H3, K-6, D1) | ❌ ba khóa chém đúng (`sqfp.d(1003/2005/4004)`, guid trong `BattleArt` khớp `.wav.meta`). Nhưng `sqfp.d(mã)` = `"skill_" + mã` với 21 mã trong `sqfp.h[]` (0xc7c3cc dò bảng, `append(I)` mã ở 0xc7c9dc) và `null` với 1002/2001/2002. `a74` gọi `sqnj.a(sqfp.d(mã), 0)` cho **mọi** mã (`snd_run.out`, `a74_snd.py`). APK có đúng 21 tệp `sfx_skill_<mã>_01.wav` | ❌ cùng kết luận (thêm: lời gọi nằm đầu `a74`, 0x1466ec4 → 0x1466fcc; chưa tìm được chỗ phát âm niệm `sqfp.c`) | **❌** (hai bên cùng thấy) |
| 10. Bỏ nổ trên bàn (H9, C6) | ✅ mã tấm 9201–9203 chỉ có trong bảng `sqdw` (0xb266c0…) và `sqke`. `sqke` chỉ do `sqnt`, `sqnu`, `sqoi`, `sqef` tạo | ✅ thêm: `sqmx.k` chỉ được gọi ở 3 chỗ trong `a74` | **PASS** |

**Danh sách:**
- PASS cả hai bên: 2, 3, 4, 5, 6, 8, 10.
- PASS nhờ giả lập phân xử (Opus ❌ vì đặt sai gốc bàn): 1, 1b.
- Chỉ một bên: không có.
- ❌ cả hai bên: 7 (đợt 2 dùng lại `sqke`), 9 (âm `skill_<mã>`).

Ghi chú thêm. Đề cho Opus chép địa chỉ `sqmx.a79` = 0x1484494 từ checklist, nhưng địa chỉ đó nằm trong `a74`. Hàm `a(IIF)I` thật ở 0x1496594
(Opus phát hiện, Claude không kiểm lại vì không dòng nào phụ thuộc). Mục 11 (N2/4001-4) và 12 (4003-4) không thuộc lượt xác minh này.

### Cần sửa

1. **Đợt 2 của 1005/4005 dùng lại vụ nổ** (`Runtime/UI/Screens/Battle/SkillEffect.cs:197–211`, `EffectsLayer.cs:131–140`).
   - Giữ 6 vụ theo ô k (thứ tự đặt: hàng k = 0..2, trái rồi phải, như bây giờ). Ở đợt sau, với từng ô k:
     - chờ mới ≥ 1: gỡ vụ cũ, đặt vụ mới có chờ (như bây giờ);
     - chờ mới = 0 và vụ cũ **đang vẽ** (Delay = 0, Age < Length): giữ nguyên vụ cũ, chỉ dời `X, Y` sang chỗ mới, giữ `Age`;
     - chờ mới = 0 và vụ cũ còn đang chờ, hoặc đã hết: đặt vụ mới, Age 0 (như bây giờ).
   - Cần một hàm của `EffectsLayer` (ví dụ `Explode` trả về một handle có `Running`/`Waiting` và `MoveTo(x, y)`) thay cho hàm gỡ thuần.
   - `Bursts` chạy trong `Skills.Step`, sau `Effects.Step` của cùng tick, nên Age của vụ cũ đã tăng ở tick đó, đúng như game (cập nhật `sqke`
     trước, đặt sau).
   - Test: 1005 bên 0, chờ đợt 1 ô k = 0 và chờ đợt 2 ô k = 0 → ô k vẽ ô 4…8 ở T19–T23 tại chỗ mới, tắt T24. Chờ đợt 1 = 3, chờ đợt 2 = 0 →
     T19 ô 2 (vụ cũ hiện ô 1 ở T18), tới ô 8 ở T25, tắt T26. Nguồn: `sqke.a` 0x10459a4, `sqfa.b_(I)` 0xc307d0, `sqnu` 0x16bda0c; log `claude/run_1005.out`,
     `blind/work/ticks4b.log`.
2. **Âm thứ hai của `a74` cho 21 kỹ năng** (`Core/Battle/Presentation/SkillScript.cs:277–281`, `Core/Battle/Presentation/SkillScriptSpec.cs:51–55`,
   `Runtime/UI/Screens/Battle/BattleController.cs:229–230`, `Resources/BattleArt.asset`).
   - Hàm âm thứ hai làm đúng như `sqfp.d`:
     - 1003/2005/4004 → `skill_slash_fire` / `skill_slash_lightning` / `skill_slash_ice`;
     - 1000, 1001, 1004, 1005, 1006, 1007, 1008, 2000, 2003, 2004, 2006, 2007, 2008, 4000, 4001, 4002, 4003, 4005, 4006, 4007, 4008 →
       `"skill_" + mã`;
     - còn lại (1002, 2001, 2002) → không phát.
   - Thêm 21 khóa `skill_<mã>` vào `BattleArt.asset`, trỏ guid của `games/Assets/GameAssets/audio/sfx/sfx_skill_<mã>_01.wav.meta`.
   - Phát cùng lúc với âm niệm, như hiện nay. Thứ tự hai âm trong cùng khung hình chưa đo được (chưa tìm thấy chỗ gọi `sqfp.c`).
   - Đổi tên `SlashSound` cho đúng nghĩa (ví dụ `SkillSound`).
   - Test: mọi mã 1000–1008, 2000–2008, 4000–4008 so với bảng trên. Nguồn: `sqfp.d` 0xc7bfd8, `sqfp.h[]`, `a74` → `sqnj.a` 0x16894ac;
     log `claude/snd_run.out`, `blind/work/snd2.log`.
3. Không cần sửa các dòng A của Opus (dòng 1, 1b): code đúng. Không đổi `CellX/CellY` và không bỏ `+ half`.

## Sửa vòng 2 (mục 7, 9)

Làm 01/12 trong worktree `fix-hb` (chưa commit). Trước khi sửa, kiểm lại từng giá trị bằng giả lập (bộ vá `captures/evidence-loi/H.py`
+ `captures/evidence-hb/verify/claude/hb.py`). Bằng chứng mới nằm ở `captures/evidence-hb/fix2/`.

### Mục 7: đợt 2 của 1005/4005 dùng lại `sqke`

- **Kiểm lại** (`fix2/ke_reuse.py` → `ke_reuse.out`): một `sqke` duy nhất, `a(500, 300, c1)` (0x10459a4) ở T15, cập nhật `sqfa.a_`
  (0xc31af4) mỗi tick, rồi `a(600, 350, c2)` trên **cùng** đối tượng ở T19:

  | c1 | c2 | Game |
  |---|---|---|
  | 0 | 0 | T19 o 4 ở (600, 350), T23 o 8, tắt T24 |
  | 3 | 0 | T18 o 1, T19 o 2 ở chỗ mới, T25 o 8, tắt T26 |
  | 2 | 0 | T17 o 1, T19 o 3, T24 o 8, tắt T25 |
  | 4 | 0 | T19 vừa hết chờ (o 1), vẫn nối tiếp: T26 o 8, tắt T27 |
  | 5 | 0 | T19 còn chờ → o 0 ở T19, T27 o 8, tắt T28 (như vụ mới) |
  | 0 | 2 | T19 về động tác 0, chờ lại: T21 o 1 … T28 o 8 |
  | 0 (đã hết, cách 10) | 0 | `F = 0, o = 0` → o 0 ở T25, như vụ mới |

  Khớp hoàn toàn quy tắc trong "Cần sửa" mục 1. `x, y` luôn đổi sang chỗ mới ngay tick đặt.
- **Sửa:**
  - `EffectsLayer.Explode` trả `IBurst` (lớp `EffectsLayer.Burst`): `Drawing` = `Delay == 0 && Age < Length`, `MoveTo(x, y)`, `Remove()`.
  - `SkillEffect.Bursts` giữ 6 handle theo ô (thứ tự cũ: hàng k = 0..2, trái rồi phải) và gọi `Place(ô, x, y, chờ)`: chờ 0 và vụ cũ đang
    vẽ → `MoveTo`, giữ `Age`; còn lại → gỡ vụ cũ (nếu có), đặt vụ mới. Thứ tự gọi `rng` không đổi (jx, jy, chờ).
  - `SkillCaster` không đổi (lambda trả thẳng `Explode`). `SwordEffect` bỏ qua giá trị trả về như trước.
  - Thêm `SkillEffect.Rng` (internal, để test cấp số ngẫu nhiên) và `SkillEffect.Placed` (internal, đọc 6 handle).
- **Test** (`HoaBangSkillTests`):
  - `Palm_wave_2_keeps_a_slot_that_is_still_drawing_and_restarts_the_others`: cấp đúng dãy rand của giả lập (`EmuWave`, chờ 2 5 1 4 0 3
    cả hai đợt), so cả 6 ô T13–T32 với `claude/run_1005.out` cho 1005 bên 0, 1005 bên 1 và 4005 bên 0. Ô 4: ô 4…8 ở T19–T23, tắt T24
    (bên 1: T18–T22).
  - `Palm_wave_2_moves_a_drawing_burst_to_the_new_spot_and_keeps_its_counter`: ô 4 chờ 0/0 và ô 5 chờ 3/0 giữ nguyên đối tượng; ô 4
    T18 ô 3 … T23 ô 8, tắt T24, dời (793, 352) → (795, 358); ô 5 T18 ô 1, T19 ô 2 … T25 ô 8, tắt T26, dời (814, 362) → (815, 360).
  - `Palm_wave_2_restarts_a_slot_that_is_still_waiting_or_gets_a_new_wait`: chờ 5/0 → ô 0 ở T19 … ô 8 ở T27; chờ 0/2 → T21 ô 1 … T28 ô 8.
  - `A_burst_handle_draws_only_between_its_wait_and_its_last_frame`: `Drawing` của vụ chờ 0 (T1–T8) và chờ 4 (T4–T11).
  - Sửa `Palm_1005_second_stream_…` cho kiểu `IBurst` (vụ giả không đang vẽ nên vẫn gỡ đủ 6).

### Mục 9: âm thứ hai `sqfp.d` cho mọi mã

- **Kiểm lại:**
  - `fix2/snd_decode.py` → `snd_decode.out`: chạy `sqfp.d(I)` (0xc7bfd8) có mô hình `StringBuilder`, in ra chữ thật. 1003/2005/4004 →
    `skill_slash_fire` / `_lightning` / `_ice`; 21 mã trong `sqfp.h[]` → `append("skill_")` rồi `append(mã)` → `skill_<mã>`; 1002, 2001,
    2002 → `null`. Không lỗi giả lập.
  - `fix2/snd_run.out`: chạy lại `claude/snd_run.py`, `sqfp.h[]` = 1000 1001 1004–1008 2000 2003 2004 2006–2008 4000–4003 4005–4008.
  - `fix2/a74_snd.out`: `a74` gọi `sqnj.a` đúng một lần cho 1000, 1002, 1003, 4008.
  - 21 tệp `games/Assets/GameAssets/audio/sfx/sfx_skill_<mã>_01.wav` có sẵn.
- **Sửa:**
  - `SkillScriptSpec.SkillSounds` (`Prefix = "skill_"`, `Codes` = 21 mã).
  - `SkillScript.SlashSound` đổi tên thành `SkillSound`: mã kiếm → `Sword.Sounds`, mã trong `SkillSounds.Codes` → `"skill_" + mã`,
    còn lại → `null`.
  - `BattleController.CastSkill` phát `SkillSound` ngay sau `CastSound`, như cũ.
  - `BattleArt.asset` thêm 21 khóa `skill_<mã>`, guid lấy từ `sfx_skill_<mã>_01.wav.meta`.
  - Âm niệm (`CastSound`) giữ nguyên.
- **Test:** `Every_skill_plays_its_second_sound_like_sqfp_d` (thay `Swords_1003_2005_4004_also_play_the_slash_sound`): 1000–1008,
  2000–2008, 4000–4008 so với bảng trên; 1002/2001/2002 và 3000 → `null`; cả 21 khóa `skill_<mã>` và 3 khóa chém đều nạp được qua
  `Bu.Art.Sound`.

### Docs

- `docs/app/battle-skills.md`: thêm mục "Âm thứ hai của `a74` (`sqfp.d`)"; thêm quy tắc dùng lại vào "Vụ nổ phụ `sqke`"; bảng Tài sản bỏ câu
  "Không có `sfx_skill_<mã>` theo từng mã" và thêm dòng `sfx_skill_<mã>_01.wav`.

### Kết quả

- EditMode trên bản sao `scratchpad/unity-hb2/`: **364/364 pass** (360 cũ + 4 test mới; test âm cũ được thay bằng test mới).
  XML: `captures/evidence-hb/fix2/editmode-results.xml`.
- Còn mở: thứ tự hai âm trong cùng khung hình (chưa tìm được chỗ gọi `sqfp.c` trong luồng `s2c/20`); chưa kiểm trên máy thật.

### Opus độc lập chấm lại hàng A (sau phân xử)

Opus dựng bàn thật trong giả lập (`sqbl.a_` 0x807a88 → khung `(A−21, B−21, 336, 336)`; `sqmx.w()` 0x13e7b30; bàn màn hình ở (342, 93)
khi `sqbl.A/B = (363, 114)`; quân đặt bằng `sqbl.a4` 0x8092b0 + `sqck.d` 0x9765ec) rồi chạy lại `a74` 0x1466a4c: A1–A9 đều ✅, gồm
4007 y2 = 30 / 48 và 1008 y2 = 60 (`captures/evidence-hb/verify/blind/out.md`, mục "Settlement A rows"). Mục 1 và 1b vì vậy **PASS cả
hai bên**. Tổng: PASS 8 mục (1, 1b, 2, 3, 4, 5, 6, 8, 10), ❌ 2 mục (7 đợt nổ thứ hai, 9 âm `skill_<mã>`) đang sửa vòng 2.

### Xác minh hai bên mục 7, 9 (sau sửa vòng 2)

| Mục | Claude | Opus độc lập | Kết luận |
|---|---|---|---|
| 7 đợt nổ thứ hai 1005/4005 dùng lại 6 `sqke` | ✅ 576 ca chờ c1, c2 ∈ 0–5, cách 1–16 tick, 0 ô lệch; cả đợt 1005 bên 0 khớp T15–T32 (`sqke.a` 0x10459a4, `sqfa.b_` 0xc307d0, `sqnu.b_` 0x16bbd64; `captures/evidence-hb/verify2/claude/`) | ✅ mọi ca (0/0, 3/0, 4/0, 5/0, chờ ≥ 1, đã hết), 1005 và 4005 (`sqoi` kế thừa `sqnu`, `sqke(2)` = 9203) (`verify2/blind/out.md`) | **PASS** |
| 9 âm thứ hai `sqfp.d` 0xc7bfd8 | ✅ `h[]` từ clinit 0xc7e4e8 = 21 mã; 36 mã khớp; 21 guid khớp `.wav.meta`; `sqnj.a(null)` không phát | ✅ 27 mã khớp; so sánh 4004/2005/1003 ở 0xc7c070/0xc7c088/0xc7c090; 24 khóa, guid khớp (chỗ gọi trong `a74` Opus đã tự đọc ở lượt trước: `sqnc.a46` 0x1532854 → `a74`) | **PASS** |

Còn mở: thứ tự hai âm trong cùng khung hình; khoảng cách 4 tick giữa hai đợt của 1005/4005 (`PalmWait`) chưa bên nào đọc chỗ gọi.

## Sửa N2 và 4003-4 (bước 4)

Làm 01/12 trong worktree `fix-hb` (chưa commit). Đầu vào: mục "N2 và 4003-4: REA lại (bước 1)" ở trên và bản đọc mù của Opus
(`captures/evidence-hb/n2-blind/out.md`). Trước khi sửa, kiểm lại từng giá trị bằng giả lập (bộ vá `captures/evidence-loi/H.py`, mã máy
thật, chỉ thay `sqtf.a(I)I` / `sqtf.a()I`). Bằng chứng mới ở `captures/evidence-hb/n2-fix/`.

### Phân xử (a): đích rơi của `sqlc.b_`

**Opus đúng: `q = B + 40 + rand(100)`, `p = A + rand(20)`.** Bản bước 1 ghi `B + rand(100)` là thiếu hằng 40; chính ví dụ của bước 1
(`spark_ticks2.out`: tới nơi ở B = 227, đích 269) chỉ khớp khi `rand(100)` = 2 (hàng số giả lập không có 42).

- `fall.py` chạy một `sqlc` (dựng bằng `sqll.a(sqdx, 2, …)` 0x116bcc4, đặt bằng `sqlc.a` 0x1102e34) rồi gọi thẳng `b_` (0x11045d0), mỗi giới
  hạn `rand` một giá trị cố định:

  | `rand(2)` / `rand(20)` / `rand(100)` | tới nơi | đích rơi | tắt |
  |---|---|---|---|
  | 0 / 0 / 0 (`fall_0_0_0.out`) | T34, (640, 690) → dời ngay tới (640, 694) | (640, 730) | T40 |
  | 1 / 7 / 33 (`fall_1_7_33.out`) | T25 → (642, 698) | (647, 763) | T31 |
  | 0 / 19 / 99 (`fall_0_19_99.out`) | T34 → (641, 703) | (659, 829) | T42 |
  | 1 / 0 / 0 (`fall_1_0_0.out`) | T25 → (640, 695) | (640, 730) | T30 |

- `fall_pc.py` (móc từng lệnh trên tick tới nơi) + `fall_40.dis`: `ldr w8, [sp, 0x20]` (= B) rồi `add w8, w8, 0x28` ở **0x11073f4**,
  `mov w9, 0x64` ở 0x11073ec là giới hạn của `rand(100)` gọi ở 0x11074cc, cộng ở 0x11074f8 → 763. Log gốc (`fall_dump.out`): `sqtf.a(20)`
  → `SET p = A + 7`, `sqtf.a(100)` → `SET q = 763`, `sqfk.b(A, p, 14)`, `sqfk.b(B, q, 10)`, mỗi cái cộng `rand(2)`, `SET a = 1`, rồi
  `sqlc.c` dời ngay.
- Pha rơi không gọi `rand` (`r++`, `s++` mỗi tick). Tắt khi **cả hai** trục tới đích. Pha bay gọi `rand(2)` cho cả hai trục kể cả khi một
  trục đã tới.

### Phân xử (b): gốc 15 tia trúng đòn

**Opus đúng: gốc là mép ruột thanh máu theo tỉ lệ máu**, không phải đầu ngoài cố định (`FighterView.cs:110` cũ).

- `struck_origin.py` chạy `sqll.a34` (0x11f743c) với `sqce`/`sqcc` thật, `q[r]` khác nhau từng hàng: luôn đọc `q[3·bên]`, gọi
  `sqll.a33(q, bên == 1, sqcc.t, sqcc.s)` (= `sqce.m()`, `sqce.l()`); tia 0: bên 1, 250/1000 → `x0` = 4133 = 4000 + 177 − 44, `y0` = 406;
  bên 0, 600/1000 → 1106; máu đầy → đầu ngoài (1177 / 4000); máu 0 → đầu trong (1000 / 4177). `z` của `a34` không đổi gốc.
- `m()` / `l()` là máu hiện tại / tối đa: `sqll.a37` (`traces/sqll_a37.trace`) đọc `sqce.m()`, `sqce.l()` rồi gọi `sqoy.a` của thanh máu.
- `a33.out`: `c = clamp(hiện, 0, tối đa)`, `w = q.w·c/tối đa`, tối đa 0 → `w = 0`.
- **Thêm (không có trong đề):** `struck_pool.py`: bể `j` 25 chỗ chung hai bên (jadx `sqll.java:284`); `a34` bắn vào chỗ trống, tối đa 15:
  0 / 5 / 12 / 20 / 25 chỗ bận → 15 / 15 / 13 / 5 / 0 tia mới. Remake cũ: mỗi bên một danh sách không giới hạn. Đã sửa theo binary.

### Kiểm lại các giá trị còn lại

- `g.py` → `g.out`: `sqll.g` 0→10, 5→7, 7→8, 9→9, 16 với 26 → 21, 22 với 10 giữ 22, 3 với 0 giữ 3, −4 với 1 → −2 (`asr`).
- `gate.py` (chạy lại `n2/gate.py`) → `gate.out`: trùng từng dòng với bước 1 (T1–T10 chỉ bên 0, T11 cả hai).
- `fx9209.py` → `fx9209.out`: động tác 2 của `9209.fx` có 6 bước (khung 9–14), bảng `{0,0,1,1,2,2,3,3,4,4,5,5,5}`, lặp. Câu ❓ "hình
  của tia động tác 2" ở bước 1 đóng lại: remake vẽ thẳng động tác 2 của tệp.

### Sửa

- `Core/Battle/Presentation/BarHold.cs` (mới): `Side`, `Ticks`, `Merge(l, n)` = `sqll.g`, `Struck(bên, m)`, `Bars(m)`, `Holds(bên)` = cổng của `sqll.a_`.
- `Runtime/UI/Screens/Battle/BattleStage.cs`:
  - `Hold` (một cho cả trận), `Sparks` (bể `j`, 25, động tác 1), `ManaSparks` (bể `k`, 10, động tác 2), đều ở nút riêng `Hit Sparks`,
    `Mana Sparks` sau `Fighters`, trước `Buff Icons`.
  - `Struck(bên, n, m)`: tia từ `Panel(bên).HpEdge` (chờ `n − 5`, tối đa 15) rồi `Hold.Struck(bên, m)`. `ManaBurst(bên)`: tia từ
    `Panel(bên).ManaEdge`, chờ 10, mọi chỗ trống.
  - `Step`: bỏ `p.Step()` ở đầu; sau `Skills.Step()` mới chạy pha `sqll.a_`: `for bên: if (!Hold.Holds(bên)) Panel(bên).Step()`, rồi
    `Sparks.Step()`, `ManaSparks.Step()`. `Present` vẽ hai bể.
- `Runtime/UI/Screens/Battle/SparkPool.cs` (mới): bể cố định `HitSpark` + `SheetView`, `Spawn(gốc, chờ, tối đa)` lấp chỗ trống theo thứ tự.
- `Core/Battle/Presentation/HitSpark.cs`: pha bay như cũ nhưng luôn gọi `rand(2)`; tới nơi → đích `(X + rand(20), Y + 40 + rand(100))`, bước
  `|Δ|/14`, `|Δ|/10` + `rand(2)`, dời ngay; rơi `+1` mỗi tick cả hai trục, tắt khi tới. `Edge(x, y, w, h, phải, hiện, tối đa)` = `a33`.
  Thêm `ToX`, `ToY`, `Falling` (đọc cho test).
- `SidePanelView`: nhớ `HpMax`, `ManaMax` của mô hình; `HpEdge`, `ManaEdge` thay `HpBar`; `internal Shown` (đọc cho test).
- `FighterView`: bỏ danh sách tia riêng và `Struck`.
- `SkillCaster`: `_hits` giữ `Ticks`; `Struck` → `BattleStage.Struck(bên, n, m)`; `Bars` → `Hold.Bars(m)` ngay lúc dùng; `Recoil` →
  `ManaBurst(t)` ngay lúc dùng, trước `Struck` (thứ tự `sqll.c` rồi `sqmx.c`). `Flush` áp các đòn theo thứ tự trong `SkillPlan` (trước
  đây ngược).
- `BattleController.ClearWave` (ăn kiếm = `a56`) và `Dev/BattlePoses.Attack`: `Struck(1 − bên, 36, Flags.SwordHold = 26)`. Đòn lao của
  kiếm kỹ năng (34/24) đi qua `SkillCaster` với `Ticks` = 24.
- Specs: `BattleFighterSpec.Spark` thêm `Pool = 25`, `DriftX = 20`, `FallSpread = 100`, `FallX = 14`, `FallY = 10`, bỏ `Land`, `Fall`;
  `BattleFighterSpec.ManaSpark` (`Pool = 10`, `Action = 2`, `Wait = 10`); `Flags.SwordHold = 26`. `OfflineBattleSpec.TestBuff` giữ nguyên.
- Docs: battle-screen.md (mục mới "Giữ thanh khi bị đánh"), battle-skills.md (mục mới "Chùm tia nội lực của 4003", sửa hai gạch đầu dòng
  `sqll.a(side, n, z)` / `sqll.g(n)` ở "Phản ứng của hai bên", bỏ dòng Còn mở `sqll.c`), battle-fighters.md (viết lại "Tia trúng đòn", bỏ hai
  dòng Còn mở đã giải).

### Test

- `BarHoldTests` (mới): `Merge` đủ 13 dòng của `g.out`; một tick theo bảng `gate.out`; T1–T13 với `Struck(1, 10)`; `Bars` không đổi bên,
  đòn mới đổi bên và bên cũ chạy lại ngay.
- `HitSparkTests`: theo từng tick ba vết giả lập (`fall_0_0_0`, `fall_1_7_33`, `fall_0_19_99`); đích rơi (647, 763) và bước đầu
  (642, 698); `Edge` đủ 16 dòng của `a33.out`. Test cũ (mọi `rand` = 0) vẫn qua không đổi.
- `BattleLiveTests`:
  - `A_struck_side_keeps_its_three_bars_still_for_m_ticks_while_the_other_side_runs`: cả bên 0 và bên 1, T1–T10 ba thanh bên bị đánh đứng
    yên, bên kia đổi mỗi tick, T11 1000 → 834;
  - `Skill_4003_bursts_the_mana_pool_from_the_fill_end_then_15_hp_sparks_and_holds_the_target_16_ticks`: nội lực 300/1000, máu 600/1000 bên 1:
    10 tia ở `x + w − w·300/1000`, 15 tia ở `x + w − w·600/1000`, `Hold` = (1, 16), T1–T10 đứng chờ (hiện ở T10), T11 bay;
  - `The_mana_burst_uses_the_fill_end_on_the_left_too`, `Hit_sparks_share_one_pool_of_25_and_a_hit_takes_at_most_15_free_slots`,
    `Heal_4001_merges_10_into_the_hold_and_keeps_the_last_struck_side`, `Eating_a_sword_holds_the_struck_sides_bars_26_ticks`;
  - sửa tên nút trong hai test cũ (`Opponent Sparks` → `Hit Sparks`, thêm `Mana Sparks`).
- EditMode trên bản sao `scratchpad/unity-n2/`: **378/378 pass** (364 cũ + 14 mới). XML: `captures/evidence-hb/n2-fix/editmode-results.xml`.

### ❓ còn lại

- Lệch 1 tick có thể có: remake áp `g(m)` của đòn kỹ năng / ăn kiếm trước `BattleStage.Step` của cùng khung (gói xử lý trước), nên tick đó
  đã đếm. Thứ tự giữa `sqnc` xử lý gói và `sqmx.A()` trong game chưa đo (như bước 1).
- Gốc theo giá trị nào: remake dùng máu / nội lực mô hình đã áp lên khung (`SidePanelView.Set`). Lúc `a34` / `sqll.c` chạy thì `s2c/19`
  đã áp hay chưa vẫn chưa đo.
- ✅ (03/12) `sqll.c` lấy người `G[t][T[0]]`: chỉ số là hằng 0 (`mov w2, wzr` 0x11f45a0), như Opus. Remake một người mỗi bên nên không đổi.
- `sqnc.w69` → `sqmx.a(bên, 14, 4, true)` ("attack reverse") chưa có trong remake: 03/12 đã thấy đây là một nhánh tin nhắn trong `sqnc.w`
  0x155f1a8 (chuỗi "--- process attack reverse:" 0x1563d68, lời gọi 0x156bc80); gói nào bật nó cần bắt gói
  ([measure-todo](../measure-todo.md#trận-đấu-và-bàn-cờ), checklist 04 D14).
- Remake gọi `Struck` một lần cho mỗi đợt ăn có kiếm (`ClearWave`); battle-fighters.md ghi game gọi `a56` cho mỗi đoạn kiếm. Chưa so số
  lần gọi khi một đợt có nhiều đoạn kiếm (ngoài phạm vi lượt này).
- Chưa kiểm trên máy thật / video.

## Phân xử H5, H7 (sau xác minh)

Làm 02/12 trong worktree `fix-hb` (chưa commit). Đầu vào: `captures/evidence-hb/n2-verify/claude/verdict.md` (Claude: mọi mục ✅) và
`captures/evidence-hb/n2-verify/blind/out.md` (Opus: H5 ❌, H7 ❌). Chỉ dùng binary 1.1.2 (`libgdx-flashds.so`, r2, bộ giả lập
`captures/evidence-loi/H.py` + `n2-verify/claude/sp.py`, mã máy thật). Bằng chứng: `captures/evidence-hb/h57/`.

### H5: gốc chùm tia nội lực của 4003 — remake đúng, Opus sai do hàng `q` giả

- `sqll.c` (0x11f4084) có hai nhánh, chọn bằng **`cmp q.h, q.w`** ở 0x11f4a64 (`w8` = `q[3t+1][3]`, `w9` = `q[3t+1][2]`), `b.le`
  0x11f4a68 → 0x11f4ab0. `q.h ≤ q.w` (khung ngang) → gọi `a33` (lật bên phải), `y = q.y + q.h/2`. `q.h > q.w` (khung dọc) →
  `x = q.x + q.w/2`, `y = q.y + q.h − q.h·c/o` (nhân/chia 0x11f5978 / 0x11f5980). Công thức của Opus là nhánh dọc.
- Hàng `q` thật: `h5_burst.py` chạy `sqll.c14(false)` (0x11cd274, bàn 1068 × 500: `K` = (342, 93, 384)) → `L = {121, 740}`, `M = 77`,
  `q[1] = (135, 128, 179, 10)`, `q[4] = (754, 128, 179, 10)`; rồi `sqll.c(t, 10)` thật trên các hàng đó (`a33` chạy native):

  | bên | nội lực | nhánh | gốc 10 tia |
  |---|---|---|---|
  | 0 | 0 / 300 / 1000 trên 1000 | `h = 10 ≤ w = 179` → 0x11f4ab0, gọi `a33` | (135, 133) / (188, 133) / (314, 133) |
  | 1 | 0 / 300 / 1000 trên 1000 | như trên | (933, 133) / (880, 133) / (754, 133) |

  `SidePanelView.ManaEdge` (`Edge(x + 14, y + 51, 179, 10, phải, n, o)`) cho đúng các số này.
- Đối chứng (`h5_vertical.py`): cùng bố cục nhưng đổi `w`/`h` của `q[1]`, `q[4]` → nhánh 0x11f4a6c, gốc (140 / 759, 307 → 254 → 128):
  đúng công thức Opus. Bản Opus dùng hàng giả `[100r+1, 100r+2, 100r+3, 100r+4]` (`blind/b2.py` `mk2`), `q[4] = (401, 402, 403, 404)`
  có `h > w` nên rơi vào nhánh dọc.
- (Sửa sau xác minh) `sqll.c14(true)` với chiều rộng thật cho thanh nội lực đứng 6 × 386 và đi nhánh dọc; lần chạy `h5_vertical.out` để W = 0 nên sai. Remake chỉ có bố cục ngang, nên **không sửa `ManaEdge`**.

### H7: thứ tự trong tick — Opus đúng, đã sửa

- `sqmx.A` (0x1407844, `traces/A38.trace`): `G` → `H` → `I` (`sqkm`) → `U` (`sqef`) → `V` (`sqei`) → `sqll.a_` (0x140cd1c) → `L`.
- `sqll.a_` (0x11e6dc0, `traces/sqll/11e6dc0.trace`): **`H[k].a_()` (0x11e7510) rồi `I[k].a_()` (0x11e7c04) chạy đầu tiên** — `H`, `I`
  là hình người bên 0 / bên 1 (`sqa[]`, battle-fighters.md) — rồi bộ đếm `e`, cổng giữ + ba thanh, tia `j`, tia `k`. `sqmx.j` / `sqmx.A`
  không đọc `sqll.H/I`. Vậy người chạy **sau** mọi danh sách hiệu ứng.
- Remake cũ: `Board` → người → `Effects` → `Skills` → … Hậu quả đo được: đòn lao do kiếm kỹ năng (`sqef` → `a66` → `b(2)`) bắt đầu trong
  `Skills.Step` nhưng người đã chạy trước đó, nên bước đầu của đòn lao trễ một tick.
- Sửa `BattleStage.Step`: `Board` → `Effects` → `Skills` → người → `Count.Step()` (mục dưới) → thứ tự vẽ người → thanh (cổng giữ) →
  `Sparks` → `ManaSparks` → biển.
- Thứ tự `Effects` so với `Skills` (game: `G`, `H`, `I`, `U`, `V`) không đổi trong lượt này.

### Bộ đếm `e` trong `sqll.a_` — đã hiểu, remake thiếu, đã thêm

- `e_probe.py` (một lần `a_` với người là bản ghi lời gọi), `e_cmp.py` (móc lệnh so sánh), `a34_grid.py`, `react_e2e.py`:
  - Đếm: `e ≥ 1` (0x11e8364) → `e−−`; `e == 9` (0x11e8d3c), `aa` sai (0x11e9088), `a[d].e() ≠ 3` (0x11ee92c; `e()` = trạng thái `r`,
    trả 3 thì không gọi, `e_probe_r.out`) → **`a[d].a(sqjr.a, sqjr.h)`** = phản ứng bị đánh. Để `a(ZZ)` chạy native (`sqeb.a2`) thì nó gọi
    `b(3)` (`e_probe.out` dòng e=10 aa=0). `e` về 0: `f > 0` → `aa = true`, `e = f`; không → `aa = false`, `e = 0`; rồi `f = 0`
    (`e_probe_f.out`). `h` của `sqll` chỉ chặn `i++`, không chặn bộ đếm (`e_probe_h.out`).
  - Ghi (`sqll.a34`, 239 dòng `a34_grid.out` + `a34_grid_f.out`): `aa = z`; `e ≤ 0` → `e = n`, `f = 0`; `e > n` → `f = e − n`, `e = n`;
    còn lại `f = n − e` khi `n − e > 5` (`cmp w8, 5` 0x11f8fd0), không thì 0; `f` cũ bị ghi đè.
  - Đầu-cuối (`react_e2e.out`, 9 kịch bản): `a34(1, 15, false)` → phản ứng T6; `(0, 32, false)` → T23; `(1, 36, true)` → không; `(1, 10)`
    → T1; `(1, 8)` → không; hai đòn chồng nhau (ăn kiếm rồi kỹ năng → T9; kỹ năng rồi ăn kiếm → không).
- Remake cũ không có: đòn kỹ năng thường (`rush` sai) không làm người bị đánh đổi dáng. Thêm:
  - `Core/Battle/Presentation/HitCount.cs` (mới): `Left` = `e`, `Queued` = `f`, `Rush` = `aa`; `Struck(n, rush)` = phần `e/f/aa` của `a34`; `Step()` trả
    true đúng tick `e` 10 → 9 khi `aa` sai, và nạp `f` khi về 0. `port_check.py`: bản Python của đúng mã này khớp 239/239 dòng lưới và
    9/9 kịch bản theo từng tick.
  - `BattleStage`: `Count`; `Struck(bên, n, m, rush = false)` gọi `Count.Struck` trước tia; `React` gọi `FighterMotion.Hit(cờ == Trượt,
    cờ == Đỡ)` cho người bên `Hold.Side` (`d`) nếu chưa ở `Hurt`; `MoveFlag` = cờ của gói đòn mới nhất (`BattleController.OnMoved`).
  - `SkillCaster.Flush` truyền `rush`; `BattleController.ClearWave`, `Dev/BattlePoses.Attack` (ăn kiếm 36/26) truyền `rush = true`.
  - Specs: `BattleFighterSpec.React` (`At = 9`, `QueueMin = 5`).
- Docs: battle-fighters.md (mục mới "Bộ đếm `sqll.e` và phản ứng của bên bị đánh", sửa gạch `e = n` ở "Tia trúng đòn"), battle-screen.md
  (thứ tự trong khung, thứ tự `BattleStage.Step`), battle-skills.md (nhánh ngang/dọc của `sqll.c`, phản ứng T6 của 4003, bỏ dòng Còn mở
  "bước giảm của `sqll.e`").

### Test

- `HitCountTests` (mới, 7): lưới `a34` 50 dòng; `f` cũ bị ghi đè và `aa = z`; 15 → T6; 32 → T23; đòn lao không phản ứng và `aa` về 0 ở
  T36; `n < 10` không phản ứng, `n = 10` phản ứng T1; nạp `f` với `aa = true`.
- `BattleLiveTests` (thêm 4): `Fighters_step_after_the_skill_effects_so_a_rush_lunge_moves_on_the_tick_it_starts` (1003: ở tick 10 người
  đã rời chỗ; chạy lại với thứ tự cũ thì hỏng: `editmode-oldorder-frame-test.xml`, "Expected: not equal to 232");
  `A_plain_skill_hit_hurts_the_struck_fighter_when_e_drops_to_9` (4003 của bên 1: người bên 0 đứng tới T6, sau T6 `Hurt`);
  `The_reaction_takes_the_miss_flag_of_the_last_move` (cờ trượt → lùi né); `A_rush_hit_leaves_the_reaction_to_the_lunge`.
- Các test đếm tick cũ (Lôi, Hỏa-Băng, BattleLive) không cần sửa.
- EditMode trên bản sao `scratchpad/unity-h57/`: **389/389 pass** (378 cũ + 11 mới). XML: `captures/evidence-hb/h57/editmode-results.xml`.

### ❓ còn lại

- Giá trị đầu của `sqjr` (jadx: `h = true`): trước gói đòn đầu tiên, phản ứng của game là "đỡ"; remake `MoveFlag = 0` (bình thường).
  Gói `s2c/20` (kỹ năng) có qua `sqnc.a8` để ghi lại `sqjr` hay không chưa đo; remake ghi `MoveFlag` ở mọi `MoveResult` (và `ColorFlag`
  hiện chỉ có giá trị trong Dev).
- `blood_throw` (vẽ khi `1 ≤ e ≤ 10`, `e ≤ 6`, không trượt) vẫn chưa vẽ; `HitCount.Left` đã có để dùng khi gỡ xong khung.
- Lệch 1 tick giữa gói và `sqmx.A()` trong cùng khung (như mục trước) vẫn chưa đo; nó dời cả tick phản ứng.

## Sửa theo review

Review: `captures/evidence-hb/review/fix-hb-review.md`; bằng chứng: `captures/evidence-hb/review/notes.md`. Mục 1 (gộp checklist) làm riêng.

- **2 (phản ứng khi đã thua):** giả lập `react_dead.py`: cổng 0x11ee92c chỉ bỏ trạng thái 3; `sqeb.a(ZZ)` (0xb44a5c) không đọc `r`, `r` = 4
  vẫn `b(3)` / `b(7)` / `j()`; `sqed.a(ZZ)` (0xb77a18) với `r` = 4 chỉ xét số động tác rồi `b(3)`. Game không chặn trạng thái thua, nên
  `BattleStage.React` / `FighterMotion.Hit` giữ nguyên. Thêm test
  `BattleLiveTests.A_down_fighter_still_reacts_because_sqll_a_and_both_a_ZZ_skip_only_state_3`. Còn mở: lúc game gọi `sqll.h` (B15).
- **3:** `SkillCaster` dùng `else if (hit.Kind == SkillHitKind.Recoil)`. Đối số thứ hai của `sqll.c` không được đọc (`sqll_c.dis`: hàm
  chỉ nhận `x0`–`x2`, `w3` bị ghi trước khi đọc), nên bỏ `SkillScriptSpec.IceRecoil`, `Recoil` mang `Count` = 0; battle-skills.md đã ghi.
- **4:** `BattleStage.ManaBurst` trả số tia bắn; test pool chung kiểm tra lần bắn thứ hai trả 0 và 10 chỗ vẫn là tia của bên 1.
- **5:** `a33` nhân, chia 32 bit (`mul w8, w22, w8` 0x11f7180, `sdiv` 0x11f7184, `a33_mul.dis`) → giữ phép `int` của `HitSpark.Edge`;
  ghi ở battle-fighters.md.
- **6:** `BarHold.Holds` → `BarHold.Consume` (trả true thì đã trừ một tick); sửa `BattleStage.Step`, `BarHoldTests`, battle-screen.md.
- **7:** không bỏ được dòng `LogAssert.ignoreFailingMessages` trong `Fighters_step_after_the_skill_effects...`: bỏ đi thì test hỏng vì
  lỗi `Destroy` của `SwordEffect` (`editmode-results-no-ignore-line.xml`). Giữ nguyên.
- EditMode: 390/390 (`editmode-results.xml`).

## Xác minh hai bên H5, H7, bộ đếm e

Làm 02/12 trên bản chụp cố định `captures/evidence-hb/h57-verify/snapshot/Games/` (trước mục "Sửa theo review"). Claude REA lại từ
đầu bằng giả lập (`captures/evidence-loi/H.py` + `sp.py`, mã máy thật) và r2, không đọc `captures/evidence-hb/h57/`; bằng chứng và
bảng chi tiết: `captures/evidence-hb/h57-verify/claude/verdict.md`. Opus chạy mù: `captures/evidence-hb/h57-verify/blind/out.md`
(mã dòng K1–K4).

| # | Claude | Opus | Kết luận |
|---|---|---|---|
| H5. Nhánh `sqll.c` | ✅ móc lệnh 0x11f4a64 (`h5_real.out`): hàng thật cho `(w8, w9) = (q.h, q.w) = (10, 179)` → `b.le` 0x11f4a68 → 0x11f4ab0 (ngang); đổi `w`/`h` → (179, 10) → 0x11f4a6c (dọc: x = q.x + w/2, y = q.y + h − h·c/o, ra (140/759, 307 → 254 → 128)) | ✅ K1: cùng nhánh, cùng hai công thức | **PASS** |
| H5. Hàng `q` thật, gốc tia | ✅ `sqll.c(false)` 0x11cd274 với `K = (342, 93, 384, 384)` (`c14_rows.out`): `L = {121, 740}`, `M = 77`, `q[1] = (135,128,179,10)`, `q[4] = (754,128,179,10)`; `sqll.c(t, 10)` thật: bên 0 (135/188/314, 133), bên 1 (933/880/754, 133) ở 0/300/1000 trên 1000 = `HitSpark.Edge` qua `SidePanelView.ManaEdge` (`SidePanelView.cs:71`, `BattleGeometry.cs:62-63`) cả 6 điểm | ✅ K1: cùng hàng, cùng 6 điểm | **PASS**, không sửa `ManaEdge` |
| H5. Câu "`c14(true)` cũng 179 × 10, trận luôn đi nhánh ngang" (`battle-skills.md` mục 4003, mục "Phân xử H5" ở trên) | ❌ lần chạy cũ để `sqfr.e` (W) = 0 nên `N = true`, bỏ qua vòng `sqll.a([IIII)V` 0x11d348c. W thật (500 hoặc 1068, `N = false`): `q[1]`, `q[2]`, `q[4]`, `q[5]` thành thanh dọc 6 × 386 cạnh bàn, `sqll.c` đi nhánh dọc (`c14_vert.out`, `h5_real.out` "portrait": (27 / 473, 959 → 844 → 573)) | ❌ K1: `c14(true)` với `N = 0` cho thanh dọc 6 × 386, remake không có bố cục dọc | **Cả hai cùng thấy: câu docs sai.** Remake chỉ có bố cục ngang (màn dọc dùng hình học ngang, `gameplay-review.md:272`), nên không sửa code; sửa câu docs khi làm màn dọc |
| H5. Chỉ số người khi đội nhiều người | (không có trong đề) giả lập phân xử `t0_quirk.out`: `G[1]` = {100, 900}, `T = (0, 1)` → (916, 133) = người 0; `T = (1, 0)` → (772, 133) = người 1: bên 1 đọc `G[1][T[0]]` | ❓ K1 quirk: bên 1 dùng `T[0]` | **Opus đúng, giả lập xác nhận.** Remake dùng nội lực của khung bên đó; chỉ khác ở trận đội khi hai chỉ số người hiện tại khác nhau. Ngoài phạm vi sửa: ❓ |
| H7. `sqmx.A`, `sqmx.j` | ✅ `A_order.out`: `G` (`sqdc`) → `H` (`sqc`) → `I` (`sqld`) → `U` (`sqef`) → `V` (`sqei`) → `sqll.a_` → `L` (`sqdt`); `j_probe.py`: `sqmx.j` 0x13fe63c chạy `sqbl.a_()` (bàn) trước, rồi `A()` × `M.a()` | ✅ K2: cùng thứ tự `A`; bàn "không nằm trong `A`" | **PASS** (bàn ở `sqmx.j` trước `A`: `Board` đầu tiên đúng) |
| H7. `sqll.a_` | ✅ `a_hooks_e10.out`: 0x11e7510 → `H[0].a_()` → 0x11e7c04 → `I[0].a_()` → bộ đếm → phản ứng → thanh (cổng giữ) → tia `j` → tia `k` = `BattleStage.Step` (`BattleStage.cs:145-161`) | ✅ K2 (thêm: cổng giữ = `BarHold.Holds`, `sqll.g` = `BarHold.Merge`) | **PASS** |
| Bộ đếm: ghi (`a34`) | ✅ 936/936 dòng `a34_grid.out` = bản Python của `HitCount.cs:12-26`; `cmp w8, 5` 0x11f8fd0 / `b.gt` 0x11f8fd8 | ✅ K3: 374 dòng, 0 lệch | **PASS** |
| Bộ đếm: từng tick | ✅ `a_hooks_cases.out`: `e ≥ 1` → `e−−`; `e == 9` && `!aa` && `a[d].e() ≠ 3` → `a[d].a(sqjr.a, sqjr.h)` (móc: `jr` (0,1) → `a1.a(0,1)`, (1,0) → `a0.a(1,0)`); `aa` = 1 hoặc `e()` = 3 → không gọi; về 0 nạp `f`; `e = 0, f = 5` → không làm gì; `sqll.h = 1` không chặn (`a_hooks_h1.out`); `e2e.out` 9/9 kịch bản trùng từng tick | ✅ K3: cùng luật, 10 dãy, 0 lệch; ❓ chưa kiểm `sqjr.a/h` = `MoveFlag` Trượt/Đỡ | **PASS.** Thứ tự đối số đã móc (`a(ZZ)` = (`jr.a`, `jr.h`)) và khớp `Hit(miss, block)` (`FighterMotion.cs:184`) theo bảng "Cờ của đòn" (2 → `a`, 4 → `h`). Còn lại đã ghi ở ❓: `ColorFlag` chỉ có giá trị trong Dev nên trận thật `MoveFlag` luôn 0; `sqjr.h` đầu = true |
| Đòn nào truyền `rush` | ✅ slot `sqmx.a(IIIZ)` `[x, 0x6a0]`: `a56` 0x1440a40 `mov w6, 1`; tick `sqef` 0xb8ffa0–a8 (34, 24, 1); `sqmx.c` 0x1453cbc `wzr`; `a74` 0x147b418, 0x1488ea4 `wzr` = `BattleController.cs:108`, `BattlePoses.cs:166`, `SkillScript.cs:257` (true), các `SkillHit` khác false (`SkillScript.cs:28`) | ❓ K3: chưa giải giá trị `rush` ở các chỗ gọi | **PASS, Claude giải** (các hằng 36/26, 26/16 Opus thấy trong `a74` là giá trị ngăn xếp; cả hai lời gọi `a(IIIZ)` của `a74` đều `wzr`) |
| Cờ khi đòn lao của kiếm kỹ năng | (không phải mục sửa) | ❓ K3: `SkillCaster.cs:86` truyền cờ 0, game truyền cờ `sqjr` rồi xoá `e`, `f` | Đã có ở "Còn mở" (`battle-skills.md`, `battle-fighters.md` bảng ❓): giữ ❓ |
| K4. Phản ứng khi người đã ngã | (không có trong đề) | ✅ cả hai ghi đè Ngã bằng Trúng đòn; ❓ quái so chỉ số động tác | Không mâu thuẫn; giữ ❓ của Opus |

Còn lại (không chặn PASS): thứ tự bên trong danh sách hiệu ứng (game `G` tinh thể → `H` kỹ năng → `I` chùm hạt; remake `Effects` gồm
tinh thể + chùm hạt rồi mới `Skills`), bàn chạy một lần mỗi khung còn `sqmx.A` chạy `M.a()` lần, `sqnc.w69` lấy `z` từ ngăn xếp (không
phải hằng `true`).

## Tổng kết xác minh hai bên N2, 4003-4, H5, H7, bộ đếm e

| Mục | Claude | Opus độc lập | Kết luận |
|---|---|---|---|
| Gộp `sqll.g`, cổng giữ thanh, ai ghi `d`/`l`, giá trị 32/22, 36/26, 34/24, 15/16, 4001 `g(10)` | ✅ (`n2-verify/claude/verdict.md`) | ✅ H1–H3 (`n2-verify/blind/out.md`) | **PASS** |
| 15 tia trúng đòn từ đầu ruột thanh HP, bể 25 dùng chung, tối đa 15 | ✅ | ✅ H4 | **PASS** |
| Chuyển động tia `b_` 0x11045d0 (đích rơi +40) | ✅ | ✅ H6 | **PASS** |
| Gốc chùm 4003 (`sqll.c`, bố cục ngang `c14(false)`) | ✅ | ❌ ở lượt đầu (hàng tự đặt) → ✅ K1 với hàng thật (`h57-verify/blind/out.md`) | **PASS** |
| Thứ tự khung: nhân vật bước sau các danh sách hiệu ứng | ✅ sau sửa H7 | ✅ K2 | **PASS** |
| Bộ đếm `e`/`f`/`aa` và phản ứng trúng đòn ở `e == 9` | ✅ 936 ca + 9 kịch bản | ✅ 374 ca + 10 kịch bản (K3) | **PASS** |
| Đòn nào truyền `rush` | ✅ `a56` 0x1440a40, `sqef` 0xb8ffa8 = true; `sqmx.c`, `a74` = false | ✅ "Settlement K3 rush" | **PASS** |
| Nhân vật đã ngã vẫn nhận dáng trúng đòn | ✅ (`review/react_dead_*.out`) | ✅ K4 | **PASS** |

Còn mở (ngoài phạm vi): bố cục dọc `c14(true)` (thanh nội lực đứng 6 × 386, nhánh dọc) chưa có trong remake; trận đội đọc `G[t][T[0]]`;
cờ của đòn lao (`sqjr.a/e/f/g/h`) remake truyền 0; ăn nhiều mảnh kiếm trong một đợt (game gọi `a56` mỗi mảnh); `MoveFlag` chỉ đặt ở Dev.
