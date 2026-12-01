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

Ký hiệu file (dưới `games/Assets/Games/` của worktree fix-loi): `SS` = `Core/Battle/SkillScript.cs`, `SSS` =
`Core/Specs/SkillScriptSpec.cs`, `SFS` = `Core/Specs/SkillFxSpec.cs`, `SE` = `Runtime/UI/Screens/Battle/SkillEffect.cs`, `SEM` =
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
    chứa nó). `BarMotion.Tick` (`Core/Battle/GemFlight.cs:154–179`) chạy mỗi tick, không có cổng `l`.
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
11. **4001-4 / N2** `SC:49–50` (bộ `_hits` bỏ `Ticks` và `Bars`) và `Core/Battle/GemFlight.cs:154–179` (`BarMotion`):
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
