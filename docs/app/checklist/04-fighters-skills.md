# Checklist 04: nhân vật trong trận, hiệu ứng trúng đòn, chữ số, 27 kỹ năng (bước 1–2)

Ngày 30/11. So từng phần tử của bản làm lại (`games/`, cây làm việc hiện tại) với binary 1.1.2
(`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx). Chỉ đọc và ghi, **không sửa mã**. Không dùng điện thoại, không Frida.

Cách kiểm (cột "Cách kiểm"):
- **giả lập**: chạy thẳng mã arm64 của game trong unicorn (`.claude/skills/mock-ui/scripts/jni/emu/`), script trong
  `scratchpad/audit-battle/forkB/emu/` và `scratchpad/checklist/fighters/`. Chạy lại hôm nay: `eb31.py` (người chơi lao, vung, về),
  `ed31.py` (quái lao, vung, về), `lc.py` + `lc_adv.py` (tia `sqlc`), `b9.py` (tỉ lệ "Nhân vật"), `lay.py` (chỗ đứng), `dw.py` (số chia
  tấm `sqdw.a`), `nm3.py` (chỗ vẽ quả cầu niệm chú `sqnm`). Kết quả lưu ở `scratchpad/checklist/fighters/*.txt`.
- **trace**: chuỗi lời gọi JNI (`jni/trace.sh`) và bộ đi ký hiệu có rẽ nhánh `scratchpad/skills2/fork.py` trên `sqmx.a74`. Chạy lại cả
  27 mã hôm nay: `scratchpad/checklist/fighters/a74_rerun.txt` (rút gọn ở `a74_calls.txt`).
- **r2**: đọc disassembly tại địa chỉ ghi kèm. **jadx**: mã Java còn nguyên. **ảnh**: chưa dùng (không có video trận).

Bảng tick của tấm `.fx` là dữ liệu trong tệp tài sản mà cả hai bên cùng đọc; với chúng chỉ kiểm chỉ số động tác và số chia mà mã
game dùng.

Viết tắt đường dẫn remake (gốc `games/Assets/Games/`):
`FV` = `Runtime/UI/Screens/Battle/FighterView.cs`, `FM` = `Core/Battle/Presentation/FighterMotion.cs`, `HS` = `Core/Battle/Presentation/HitSpark.cs`,
`BFS` = `Core/Battle/Presentation/BattleFighterSpec.cs`, `BVS` = `Runtime/UI/Specs/BattleViewSpec.cs`, `BG` = `Core/Battle/Presentation/BattleGeometry.cs`,
`BLS` = `Core/Battle/Presentation/BattleLayoutSpec.cs`, `BS` = `Runtime/UI/Screens/Battle/BattleStage.cs`, `BC` = `Runtime/UI/Screens/Battle/BattleController.cs`,
`EL` = `Runtime/UI/Screens/Battle/EffectsLayer.cs`, `SC` = `Runtime/UI/Screens/Battle/SkillCaster.cs`, `SS` = `Core/Battle/Presentation/SkillScript.cs`,
`SSS` = `Core/Battle/Presentation/SkillScriptSpec.cs`, `SE` = `Runtime/UI/Screens/Battle/SkillEffect.cs`, `SEM` = `SkillEffect.More.cs` (cùng thư mục),
`SFS` = `Core/Battle/Presentation/SkillFxSpec.cs`, `BSS` = `Core/Skills/BattleSkillSpec.cs`, `SW` = `Runtime/UI/Screens/Battle/SwordEffect.cs`,
`BI` = `Runtime/UI/Screens/Battle/BuffIcons.cs`, `BR` = `Core/Battle/Presentation/BuffRow.cs`, `CE` = `ChainEffect.cs`, `OE` = `OrbEffect.cs`,
`SPV` = `Runtime/UI/Screens/Battle/SidePanelView.cs`, `BFx` = `Core/Battle/Presentation/BattleFx.cs`, `BNS` = `Core/Battle/Presentation/BattleFxSpec.cs`.

Ký hiệu binary: `T`/`C` = hộp bên bị đánh / bên dùng; `Tx = d(t, T.x + T.w/2)`, `Ty = e(t, T.y + T.h/2)`, `Tf = e(t, T.y + T.h)`;
`sT`, `sC` = `sqll.b(t)`, `sqll.b(c)`; `o` = `sqmx.o`; `w24` = 180 (bên 0) / −180 (bên 1); `X(c)`, `Y(h)` = góc trên-trái ô; `½` = nửa ô.
Danh sách `k` (tham số 5, 6 của `a74`) = **mục tiêu** = `MoveResult.Targets`; danh sách `j` (tham số 3, 4) = **ô bị phá** = `MoveResult.Cells`.

## A. Nhân vật: chỗ đứng, hộp, tỉ lệ, bóng, hướng, thứ tự vẽ

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| A1 | Chỗ tay đôi | `BVS:22` chỗ 2 / 5; `BG:98–105` + `BLS:47–51` → (232, 420) / (860, 420) ở 1068×500, u 48 | `q[8]` = (232, 420, 84, 81), `q[11]` = (860, 420, 84, 81) | `sqll.layout8` 0x11bb1b4 | giả lập (`lay.py 1068 500 48 2`) | ✅ |
| A2 | Neo hộp | `FV:46,61`: trái = đáy-trái ở `x`; phải = `x − w` (đáy-phải) | bên 0 `H[k].a_(q.x, q.y)`, bên 1 `I[k].a_(q.x − m(), q.y)`; `sqeb.a_12` đặt `G.a_(x, y − h)` | `sqll.a2` 0x116ce20, `sqeb.a_12` 0xb4fb90 | giả lập (`eb31.py`: G = (232, 339) khi đặt (232, 420)) | ✅ |
| A3 | Hộp người chơi | `BFS:25` 84 × 81 | 84 × 81 (khung 168 × 162 ÷ `i5`); `i5` chưa gỡ | `sqci` hàm dựng, `sqbr.a24` 0x85538c | jadx + giả lập (dùng 84 × 81) | ❓ |
| A4 | Hộp quái | `FV:44–46` = hộp động tác đứng × 0,5 | `C, D` = hộp động tác ÷ `sqdx.c`, `c` = 2 cho tấm quái (`sqdw.a(100009, 2)` = 2); đổi theo động tác (`sqfa.b_`) | `sqdw.a7` 0xb246e8, `sqfa.b_28` 0xc307d0 | giả lập (`dw.py`, `ed31.py`: 234 × 142 → C, D) | ✅ (hộp đứng); hộp đổi theo động tác: ❓ |
| A5 | Tỉ lệ "Nhân vật" | `FV:204–209`, `BG:45–46`: `clamp(%, 50, 200)/100`, phóng quanh giữa-đáy | `O = %/100` không kẹp dưới (30 % → 0,3), kẹp trên theo hộp: người chơi ≈ 3,198, quái 117×71 ≈ 3,648 | `sqll.b9` 0x11be338, `o.sqo.a(IIIIIIZZ)F` 0x11c0310 | giả lập (`b9.py` 30/50/100/200/400) | ✅ (03/12: cả dải 50–200 % là của game: `sqlr.f(Z)` 0x12a42ac → `sqlr.a31(…, 50, 200)` 0x12a44a8 → `o.sqo.a3` 0x1cd94bc `parseInt(trim)` → `sqo.a2` 0x1cd8fcc = `max(50, min(200, v))`, giả lập `sqo_clamp.py`) |
| A6 | Tâm phóng | giữa-đáy hộp (`FV:208`) | `translate(x + w·0,5, f(y + h)) · scale · translate(−…)` | `sqll.a11` 0x11c6ea4 (`add w8, w9, w8` = y + h), 0x11c7590…0x11c78f0 | r2 | ✅ |
| A7 | Bóng 99099 | `FV:50–53,159`: rộng 26, đỉnh `HomeY − 2`, giữa `X + W/2`, theo `X` khi lao | `sqcg.a`: ảnh `sqh.G` 99099 rộng 26, neo 17, `J = đáy − 2` cố định, x theo `G.x` | `sqcg.a` 0x9477d4, `sqeb.a_13` 0xb513b0 | giả lập (30/11, `cg.py`) + r2 | ✅ |
| A8 | Bóng khi phóng ≠ 100 % | bóng nằm ngoài `_node`, không phóng (`FV:50`) | bóng vẽ trong `sqeb.a_13`, nằm trong ma trận phóng của `sqll.a11` | `sqll.a11` 0x11c5d54 → `a_` 0x11c61ec | trace | ❌ thanh "Nhân vật" khác 100 %: nhân vật to/nhỏ mà bóng giữ rộng 26 |
| A9 | Chiều cao bóng | cao theo tỉ lệ tệp 77×17 → 5,74 | code ghi 26 × 4; `sqj.b` chưa đọc | `sqcg.a` 0x9477d4 | r2 | ❌ → **đã sửa (03/12)**: `sqj.b` (0x94863c) vẽ ảnh tầng, `sqj.e2` 0x1e060dc: cỡ = cỡ tệp ÷ `sqk.c()` (= 2) → 77 × 17 vẽ **38 × 8** (`sql.a37` 0x2583254 vẽ đúng `d × e`); lệch ngang `sqh.c16(4, d, 26)` 0x947f74 = `round(4·38/26)` = 6, trừ khi `G.v()` = 2 (bên 0), cộng khi khác (giả lập `sqcg.py`, `sqj_e.py`, `sql_a37.py`). Remake `BattleGeometry.Shadow` |
| A10 | Hướng người chơi | `FV:57` `FacingRight = !right` | bên 0 `G.e(2)` (gương), bên 1 `e(0)` | `sqeb` hàm dựng | jadx | ✅ |
| A11 | Hướng quái, quay lưng khi về | `FV:176` `flip = !right ^ FacingAway`; `FM:257,283` | bên 1 `e(0)`; về: `s.e(2)` (bên 1) rồi quay lại `e(0)` khi tới | `sqed.p` 0xb84954, `sqed.o` 0xb826ac | giả lập (`ed31.py`: tick 32 flip 2, tick 34 flip 0) | ✅ |
| A12 | Thứ tự vẽ hai bên | `BS:133–134`: bên phải lên trên khi `Leading` (Swing/Lunge/Back) | `a[1].e()` ∈ {1, 2, 5} → vẽ bên 0 rồi bên 1; không thì ngược lại | `sqll.a_27` 0x11d7ac0…0x11dc228 | trace | ✅ |
| A13 | Nhân vật so với khung hai bên | khung (`SidePanelView`) tạo trước `Fighters` (`BS:47–49`) | `sqll` vẽ khung rồi nhân vật trong cùng một lời gọi | `sqmx.a40` 0x1418984 | trace | ✅ |
| A14 | Biểu tượng `sqop` so với nhân vật | `BI:21` đặt **trước** `Fighters` (nằm dưới nhân vật) | `E[]` (biểu tượng) vẽ **sau** `sqll` (nằm trên nhân vật) | `sqmx.a40` 0x1418984 → 0x141b328…0x141ccc8 | trace | ❌ biểu tượng tăng/giảm bị đầu nhân vật/quái che (sửa lại cả `battle-skills.md`) |
| A15 | Tia, hiệu ứng, chữ số so với nhân vật | tia trên nhân vật (`FV:64`), hiệu ứng kỹ năng trên (`BS:56–57`) | tia trong `sqll` sau nhân vật; hiệu ứng `H` sau | `sqll.a_27` 0x11dd274/0x11de010; `sqmx.a40` 0x14228ec | trace | ✅ |

## B. Động tác người chơi (`com.mh.sqeb`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| B1 | Đứng | `MotionSpec.Stand` {0×10, 1×8} lặp | `sqci.a` {0×10, 1×8} | `sqci` clinit 0x96add8 | giả lập (`eb31.py` tick 40–59) | ✅ |
| B2 | Lao (động tác 2) | `FM:120–126,225–226`: đích `mid − W` (bên 0) / `mid` (bên 1); `e = max(5, \|Δx\|/2)`, `M = \|Δy\|/2` | `f = 717` (= 801 − 84), `e = 242`, `M = 35`; tới nơi sau 2 tick | `sqeb.a1` 0xb3f6d4 | giả lập (`eb31.py` tick 0–2) | ✅ |
| B3 | Đích dọc khi lao | `FM:121` đáy = đáy đối thủ | `L = đối.y + đối.h − G.h` (đọc mã); giả lập ra 268 vì quái giả thiếu `n()` | `sqeb.a1` 0xb3f6d4 | r2 | ✅ |
| B4 | Bộ đếm `g` | `FM:128` `max(hits, 11)`; `BFS:8` | `g = max(n, 11)`, `n` = 36 − 5 | `sqeb.a1`, `sqll.a34` 0x11f743c | giả lập (`g` 31 → −1) | ✅ |
| B5 | Vung (động tác 1) lặp, va chạm ở `len − 6` | `FM:221–223`: lặp 18 tick, va chạm khi `Tick == 12` | va chạm tick 14 và 32 (bước 12 của mỗi vòng), về tick 37 | `sqeb.a_14` 0xb53794 | giả lập (`eb31.py`) | ✅ |
| B6 | Nhảy về (động tác 9) | `FM:228–231`, `BFS:12` `Hop` {−10, −10, 10…} | tick 37 đổi không dời; 38–39 `y = O − 10`, x 475 → 233; tick 40 về 232, y 339, đứng | `sqeb.a_14` 0xb53794 | giả lập | ✅ |
| B7 | Trúng đòn (động tác 7) | `FM:165,233–234`, `BFS:21` 9 tick | `b(3)` → `w`, bảng `d` 9 số 0, hết thì `b(0)` | `sqeb.a2` 0xb44a5c | giả lập (`ed31.py`: r 3 từ tick 9, đặt lại tick 17, 25) | ✅ |
| B8 | Né (trượt) | `FM:146–157,239–245`: lùi 10, bước 5, 3, 1, 1 rồi lên 5/tick; chỉ khi `_dodgeX == −1000` | như remake; `cmn w8, 0x3e8` | `sqeb.a2` 0xb44ec4 | giả lập (30/11) + r2 | ✅ |
| B9 | Đặt lại `K = −1000` | `FM:244` đặt lại khi né xong | ghi ở 0xb5a6d0/0xb5a800, giả lập chưa tới | `sqeb.a_14` | giả lập | ✅ (03/12, giả lập `kreset.py`): `K` −1000 → 232 ở T10 (né, "Xí Hụt") → −1000 ở T16 khi `r` 7 → 0 (`sqeb.a_` 0xb5a800), lặp lại mỗi đòn; remake đặt lại `_dodgeX` ở `Set(Idle)` cùng tick |
| B10 | Đỡ | `FM:159–164`: khiên + chữ, không đổi động tác | `j()` khiên ở (cx ± 5, đáy + 11), chữ "Đỡ đòn" nếu `p` rảnh | `sqeb.a2` 0xb44a5c, `sqa.j17` 0x6d8fe0 | r2 | ✅ |
| B11 | Tư thế niệm (động tác 6) | `FM:171–176,236–237`: 11 tick giữ bước 0 | `sqnm` động tác 6, bảng `g[2]` 11 số 0; thoát khi `y.w() == 2 && y.c_()` | `sqnm` clinit 0x1697fa4, `sqeb.b4` 0xb48754 | giả lập (30/11) | ✅ |
| B12 | Quả cầu 9210: số chia | `FV:68` `SheetDivisor` = 4 → 51 × 37 | `sqdw.a(9210, 2)` = **2** → 102 × 74 (9210 không có trong danh sách `sqdw.d`) | `sqdw.a7` 0xb246e8, clinit 0xb24b6c | giả lập (`dw.py`) | ❌ quả cầu nhỏ bằng nửa |
| B13 | Quả cầu 9210: chỗ vẽ | `FV:195`: neo động tác (36) tại (X, đáy) = dưới chân | `w.a_(sql, x, y)` với neo 0: `y = B − D + 8` (B = đỉnh hộp); `x = A − 53` khi `h = 0`, `A + C − w.C + 42` khi `h = 2` | `sqnm.a_7` 0x1696648, neo `str wzr` 0x1693b04 | giả lập (`nm3.py`, 8 bộ số) | ❌ quả cầu ở chân thay vì ngang người/trên đầu |
| B14 | Thua (động tác 8) | `FM:169`, `BFS:23` {0} | `sqeb.d()` = `b(4)` → `x`, bảng `e` {0} | 0xb48460 | r2 | ✅ |
| B15 | Ai gọi thua | `BC:179–180` khi `r.End` và máu ≤ 0 | `sqll.h(bên)` gọi `d()` cả đội; người gọi chưa tìm thấy | `sqll.h36` 0x11fe9d0 | trace | ✅ (03/12): trạng thái 9 của `sqnc` ở T+31 gọi `sqll.h(i)` (quanh 0x14b0e98, giả lập; `captures/evidence-battle-end/result-blind/out.md:60`); remake `ShowEnd` (`verify-result/verdict.md:83`) |
| B16 | Thắng | không có | không thấy `b(n)` ngoài 0–8 | `sqeb.b7` 0xb499a4 | r2 | ✅ (03/12): mọi lời gọi `b(I)` từ ngoài `sqeb`: `sqeb.d` (`b(4)`, bên thua), `reset` (`b(6)`), `b(Z)` (`b(6)`), `sqll.f(sqnc.f)` 0x11e6cf4 từ `sqnc.f(sqsz)` 0x1552c2c; không có động tác thắng, khớp remake |
| B17 | Hồi sinh | `BC:166–169` chữ + `atk_revive` | `sqlo.f == 1` → "Hồi sinh" (`txt_revive`) + `atk_revive` | `sqnc.a3` 0x14acba0, 0x14ad358, 0x14ad53c | r2 | ✅ |
| B18 | `reset()` giữa trận | không có | `sqnc.d39` gọi `reset()` hai bên (về tư thế niệm động tác 0) | 0x151e9e8, 0x151eb08 | r2 | ❓ (03/12: `sqnc.d(II)` gọi `reset()` 0xb495ac (= `b(6)`) cho `a[1]` 0x151e9e8 và `a[0]` 0x151eb08 sau khi kiểm `sqcc.U` 0x151d8ac; lệnh nào dẫn tới nhánh đó chưa gỡ) |
| B19 | Bước hình tiến ngay tick đổi trạng thái | `FM:214` `Advance()` luôn chạy | `G.a_()` cuối tick | `sqeb.a_14` | giả lập | ✅ |

## C. Động tác quái (`com.mh.sqed`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| C1 | Đứng | động tác 0 lặp (`FV:171`) | động tác 0, 28 tick lặp | `sqed.b2` 0xb6dac4 | giả lập (`ed31.py` tick 34–46) | ✅ |
| C2 | Lao | `FM:111–117`: đích `mid − 10` (bên 1) / `mid − W`; `e = \|Δx\|/2`, `J = \|Δy\|/3` | `f = 264`, `e = 298`, `J = 1`, `K = 420`; tới nơi sau 1–2 tick | `sqed.a10` 0xb727c4 | giả lập | ✅ |
| C3 | Vung, va chạm ở tick đầu mỗi vòng | `FM:272` `Tick == 0` | va chạm ở đầu vòng thứ hai rồi mỗi 8 tick (người chơi trúng tick 9, 17, 25) | `sqed.p` 0xb84954 | giả lập | ✅ |
| C4 | Quay lưng, đi về | `FM:249–259,281–285` | tick 32 động tác 2 + `flip 2`, tick 33 x 562, tick 34 về 860, quay mặt, đứng | `sqed.p`/`o` | giả lập | ✅ |
| C5 | Trúng đòn (động tác 3) | `FM:166` khi tấm ≥ 4 động tác | `b(3)` khi tấm có hơn 3 động tác | `sqed.a11` 0xb77a18 | r2 | ✅ |
| C6 | Né | `FM:150–155,290–302`: 15, bước 7, 5, 3, về 7 | như remake, né ở mọi va chạm | `sqed.a11` | giả lập (30/11) | ✅ |
| C7 | Đỡ ở quái | đỡ không làm gì riêng, vẫn trúng đòn (`FM:159,166`) | không có nhánh đỡ | `sqed.a11` | r2 | ✅ |
| C8 | Thua (động tác 4 nháy rồi tắt) | `FM:169` `Set(4)`, nhưng `FM:83` `Advance` luôn **quay vòng** | động tác 4 `{0, −1}×6` **không lặp**: giữ bước cuối (−1, ẩn) | `sqfa.a_30` 0xc31af4 (đọc cờ `c` lặp), `sqed.d9` 0xb72104 | r2 + trace | ❌ quái chết nháy mãi không biến mất |
| C9 | `sqea` (thêm động tác 5) | không có | `sqea.v` chạy động tác 5; loại nào ra `sqea` chưa gỡ | `sqll.b5` 0x1172fe0 | trace | ❓ (03/12: `sqll.b5` 0x1172fe0 rẽ theo `sqcc.ad`; `sqea` dựng ở 0x117656c…0x11ab430 bằng hàm dựng `(sqdx, I, sqp[], [[B, [I, sqp, [[B, I)`; bảng loại → lớp chưa gỡ) |

## D. Cờ đòn, lửa giận, khiên, vết chém

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| D1 | Cờ 1 = nặng | `FV:85`, `FM:110,183` âm `atk_hit_heavy` | `sqjr.d/e` → `k` → `atk_hit_heavy` | `sqnc.a8` 0x14c0050, `sqa.c6` 0x6d6140 | r2 | ✅ |
| D2 | Đòn nặng: `sqla.b().a(20)` + lời gọi tĩnh | không có | gọi ở tick va chạm; nghĩa chưa gỡ (rung máy?) | 0xb5e33c | r2 | ✅ (03/12): như checklist 12 B3: `sqla.b().a(20)` = rung màn, lời gọi tĩnh là `sqdb.a()` (rung máy khi `crit_vibrate`); đã sửa ở bước 4 của checklist 12 |
| D3 | Cờ 2 = trượt | `FM:146–157` | `sqjr.a` → né + "Xí Hụt" + `atk_miss` | `sqnc.a8`, `sqeb.a2` | r2 | ✅ |
| D4 | Cờ 3 = vết chém `sqee` | `FV:116–121,187–194`: ảnh 1003003, (cx ± 5, đáy + 11), neo 33, bảng `{0,0,1,1,2,2,3,3,3}`; hoãn 13 tick (`FM:131–136`) | `sqa.i16` → `sqee.c(x, y)`; ảnh `sqgp.w`; hoãn 13 | 0x6d82f8, 0x6d8f24, `sqeb.a1` 0xb42bc4/0xb42c1c | r2 | ✅ |
| D5 | Cờ 4 = đỡ | `FM:159–164` | `sqjr.h` → `l` → khiên + `atk_block` | `sqnc.a8` | r2 | ✅ |
| D6 | Lửa giận: điều kiện, hoãn | `BC:106` `PowerFull` của bên ra đòn; hoãn 13 (`FM:131–136`), cả quái | `sqjr.f` chụp trước khi áp; `h()` + `i = 13` ở cả `sqeb` và `sqed` | `sqce.p` 0x14c4b54, `sqed.a10` | r2 | ✅ |
| D7 | Lửa giận: chỗ, bảng | `FV:158,185` (cx ± 5, đáy + 11); động tác 0 rồi 1 | `sqa.h15` 0x6d7604; `sqec` động tác 0 → 1 → tắt; có nhánh `b_(2)` | 0x6d7604, `sqec.a1` 0xb621c0 | r2 | ✅ (nhánh `b_(2)`: ❓) → **❌ (sửa sau bước 3)**: game chạy 0 → 1 → **2** → tắt, xem "Đối chiếu Codex" |
| D8 | Lửa giận: số chia | `FV:65` `SheetDivisor` 4 | `sqdw.a(9200, 2)` = **2** | `sqdw.a7` 0xb246e8 | giả lập (`dw.py`) | ❌ lửa giận nhỏ bằng nửa |
| D9 | Lửa giận: hai lớp | một lớp trước nhân vật (`FV:65`) | `m.b` trước bóng (sau lưng), `m.c` sau nhân vật | `sqeb.a_13` 0xb513b0 | trace | ❓ (lớp nào vẽ phần nào chưa gỡ) → **❌ (sửa sau bước 3)**: hoạt cảnh chính vẽ sau lưng, lớp trước chỉ có 3 ảnh khung 12, xem "Đối chiếu Codex" |
| D10 | Khiên 9207: chỗ, bảng | `FV:186` (cx ± 5, đáy + 11), động tác 0 | `sqa.j17` 0x6d8fe0; `sqdz` 3 bước × 2 tick, neo 33, không lặp | 0x6d8fe0, `sqdz.b_2` | r2 | ✅ |
| D11 | Khiên: số chia | `FV:67` 4 | `sqdw.a(9207, 2)` = **2** | `sqdw.a7` | giả lập (`dw.py`) | ❌ khiên nhỏ bằng nửa |
| D12 | Âm `atk_dash` khi lao; `boss_tiger_roar` khi `sqa.u` | `FM:97–101` chỉ `atk_dash` | `sqa.a()` phát `atk_dash`, thêm `boss_tiger_roar` khi `u` | `sqa.a` 0x6d4d2c | r2 | ✅; `boss_tiger_roar` ❌ → **đã sửa (03/12)**: `sqll.a4` 0x1172348 gọi `sqa.a(Z)` 0x1172b98 với `sqfp.b(sqcc.c)` (0x11729e4); `sqfp.b16` 0xc7d7d0 = `trim().startsWith("Bạch Hổ")` (cs[35], 0xc7dbd0); `sqa.a(Z)` 0x6d4a28 ghi `u` (0x6d4c3c); `sqa.a()` phát `atk_dash` (0x6d4f24) rồi `boss_tiger_roar` khi `u` (0x6d5250). Remake `FighterMotion.Roars` |
| D13 | Âm va chạm chỉ một lần mỗi đòn | `FM:180–184` `_sounded` | `sqa.c()` chỉ khi `s` sai | 0x6d6140 | r2 | ✅ |
| D14 | Đòn "attack reverse" (n 14, thanh 4) | không có | `sqnc.w69` gọi `sqmx.a(bên, 14, 4, true)` | 0x156bc80 | r2 | ❓ → [measure-todo](../measure-todo.md#trận-đấu-và-bàn-cờ) (03/12: nhánh tin nhắn trong `sqnc.w` 0x155f1a8, chuỗi "--- process attack reverse:" 0x1563d68, sau `sqnc.b([B)`/`a([B)` gọi `sqmx.a(bên của sqsz.b, 14, 4, true)` 0x156bc80; gói server nào chưa biết) |

## E. Trang trí trên người: vũ khí phát sáng, cánh, hào quang, thú

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| E1 | Quầng vũ khí khi đứng/vung | `FV:57–59` `CharacterRig.Show(look)` (có quầng nếu `look` có cấp/hệ vũ khí) | `sqll.c6` dựng `sqci` bằng `sqbr` như bản đồ; bản ghi `sqcc` truyền vào chưa rõ có cấp vũ khí | `sqll.c6` 0x11b2afc | trace | ❓ |
| E2 | Cánh, hào quang | qua `CharacterRig` | `sqci.a_` vẽ cánh → 5 lớp → hào quang; `sqeb.N` = `sqew` | `sqci.a_` 0x951314 | trace | ❓ (chưa kiểm `look` trong trận có cánh/hào quang) |
| E3 | Thú cưng trong trận | không có | `sqeb.P = new com.mh.z.sqc(…)` khi `com.mh.z.sqq.a(int)` đúng; vẽ trước `G` | `sqeb` hàm dựng (jadx), `sqeb.a_13` | jadx + trace | ❌ người chơi có thú: trận thiếu con thú đứng cạnh |
| E4 | Đối thủ là người chơi (PvP) | `BS:53` `look = null` → `CharacterRig` không hiện gì | `sqll.c(…, 1)` dựng `sqeb` bằng `sqbr` như bên 0 | `sqll.c6` 0x11b2afc | jadx + trace | ❌ trận PvP: đối thủ vô hình |

## F. Tia trúng đòn `sqlc`, `blood_throw`, âm

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| F1 | Số tia, tấm, động tác | `BFS:61` 15, 9209, động tác 1 | 15 `j[k]`, tấm 9209 động tác 1 | `sqll.a34` 0x11fac88…0x11fb504 | trace | ✅ |
| F2 | Số chia tấm 9209 | `FV:92` 4 | `sqdw.a(9209, 2)` = 4 | `sqdw.a7` | giả lập (`dw.py`) | ✅ |
| F3 | Chờ trước khi hiện | `FV:94` `hits − 5` (36 → 31, 34 → 29) | `sqlc.a(x, y, đx, đy, n − 5)`; ẩn khi còn chờ | `sqlc.a2` 0x1102e34, `a_4` 0x1108ef0 | giả lập (`lc.py`: chờ 31) | ✅ |
| F4 | Bay, rơi | `HS:34–62`: `\|Δx\|/4`, `\|Δy\|/8` + `rand(2)`; chạm thì `đích + 4`, rơi 5, 6, 7…, tắt ở `đích + 40` | 235 → 251 → 263…, 379 → 384…; 419 → 424 → 429 → 435 → 442; `F = 0` ở 460 | `sqlc.b_3` 0x11045d0 | giả lập (`lc.py`, `lc_adv.py`) | ✅ |
| F5 | Khung hình của tia | `HS:32` khung cố định `rand(10)`; `FV:182` `ShowTick(1, Frame)` → hình đứng yên | `g(rand(10))` đặt bước đầu; `sqll.a_30` gọi `j[i].a_()` = `sqfa.a_()` mỗi tick → bước tiến và **lặp** bảng 13 tick (`c` = 1) | `sqll.a_30` 0x11edf18, `sqfa.a_30` 0xc31af4 | giả lập (`lc_adv.py`: o 3 → 12 → 0 → …) | ❌ tia không nhấp nháy, đứng một hình |
| F6 | Gốc tia (đầu nào của thanh máu) | `FV:89` luôn đầu trong (`hpBar.x ± 177/2`) | `sqll.a33(q, z, sqcc.t, sqcc.s)`: `s > 0` → bên 0 đầu phải, bên 1 đầu trái; `s = 0` ngược lại | `sqll.a33` 0x11f6d34 | r2 | ✅ (03/12): parser `s2c/22` `sqpv.e` 0x186012c: `b`, `c` chuỗi, `U` bool 0x18614a8, `g`, `h` (hệ, 0x1861bc4 → 0x1861e10), `M`, `ad`, `Y`, **`t` = máu** 0x1863594, **`s` = máu tối đa** 0x1863acc; `s > 0` luôn đúng trong trận nên gốc ở đầu trong như remake |
| F7 | Gốc tia theo dọc | `FV:94` giữa thanh máu (`HpY + HpH/2`) | `y = q[1] + q[3]/2`, `q[0]` = (khung.x + 15, khung.y + 32, 177, ?) | `sqll.a17` 0x11d37ac | giả lập (`lay.py`: `q[3]` ra 177, nghi do khung giả) | ✅ (03/12): `q[0]` = (136, 109, 177, 12), `q[3]` = (755, 109, 177, 12) (`captures/evidence-hb/h57/h5_burst.out`) = remake `HpEdge` (khung +15, +32, 177, 12) |
| F8 | Đích tia | `HS:31` `x − 5 + rand(80)`, `y + nextInt() % 100` | như remake (`Random.nextInt()` có dấu) | `sqll.a34`, `sqtf.a` 0x1966200 | trace | ✅ |
| F9 | Tia động tác 2 (`k[]`, 10 cái) | không có | `sqll.k[10]` vẽ trước `j[]`; ai dựng chưa gỡ | `sqll.a_27` 0x11dcbb4…0x11dd274 | trace | ✅ (03/12, theo checklist 11): `k[]` = 10 `sqlc` tấm 9209 động tác 2, dựng trong hàm dựng `sqll`, bắn bằng `sqll.c(t, 10)`; remake `Mana Sparks` (11 n2) |
| F10 | `blood_throw` | không vẽ | đọc `getWidth/getHeight` khi `1 ≤ e ≤ 10`, `e ≤ 6`, không trượt; giả lập không thấy lời vẽ | `sqll.a_27` 0x11de600…0x11def94 | giả lập (30/11) | ❓ |
| F11 | Âm theo cờ | `FM:183` miss/block/heavy/hit | `sqfp.a(j, l, k)` = `atk_miss` / `atk_block` / `atk_hit_heavy` / `atk_hit` | `sqa.c6` 0x6d6140, `sqfp` 0xc7cc48 | r2 | ✅ |
| F12 | Âm theo bước `sqa.a(int)` | không có | `sqfp.c(t, n)` đúng thì `b()` | `sqa.a` 0x6d58fc, `sqfp.c17` 0xc7dccc | r2 | ❓ |

## G. Chữ số và chữ ảnh

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| G1 | Chỉ sát thương có số | `BC:175–178` chỉ "−dam" | chỉ `sqnc.a3` hiện "−dam" (dam ≥ 1); máu/nội lực/nộ không có số | `sqnc.a3` 0x14aee6c | r2 | ✅ |
| G2 | Điều kiện hiện số | luôn hiện | thêm `sqmb.q` và `sqcc.U` phải bật | 0x14ae548…0x14aea2c | r2 | ❌ → **đã sửa (03/12)**: `sqnc.a3` `d = sqlo.b` (máu mới) − `sqce.m()` (máu cũ) 0x14adb50; `d < 0` → hiện (0x14ae3a4 → 0x14aea30); `d > 0` → không (0x14ae418); `d = 0` → chỉ khi `sqmb.q` (0x14ae548) và `sqce.a().U` (0x14ae9e0). `sqmb.q` = `sqm.a(B)B` mặc định 0 (0x18b11e4, đọc sau đuôi `1e 00` 0x18b12c8; gói 641 byte không còn byte) → false. Remake hiện số của bên khi máu bên đó giảm và sát thương bên kia ≥ 1 (`BattleNumbers.Shows`) |
| G3 | Font | `mb_numbers` 22 × 28, 13 cột × 7 hàng, bước `BNS:9` | `o.sqn.a` ảnh `mb_numbers`, bước `o.sqf.f` | 0x1cd7624, clinit 0x1cbac68 | r2 | ✅ |
| G4 | Màu theo cờ + nộ đầy | `BFx:18–24` | `sqmx.a63` bảng 1/3/khác × nộ đầy | 0x144b1f8, 0x144d128…0x144dc8c | r2 | ✅ |
| G5 | Chỗ, bay, sống | `EL:76–87`: (giữa hộp, đỉnh hộp), lên 1/tick, 30 tick, không mờ | `sqeu.a(String, x, y)` = (A + C/2, B); `e += 1`, ẩn khi `e ≥ 30`; vẽ ở `y − e` | `sqeu.a2` 0xbe76f0, `a3` 0xbe8070, `cmp 0x1e` 0xbe89f0 | r2 | ✅ |
| G6 | Lớp của chữ số | trong `EffectsLayer` (tạo trước `Skills` và `Clock`, `BS:56–58`) → dưới hiệu ứng kỹ năng và đồng hồ | `R[][]` vẽ sau `H`, `U`, `V`, đồng hồ | `sqmx.a40` 0x14277a4…0x1427ef8 | trace | ❌ hiệu ứng kỹ năng lớn (1008, 2007, 4003) che số sát thương |
| G7 | "Xí Hụt" / "Đỡ đòn" / "Hồi sinh": ảnh, sống, bay | `FV:125–131,146–151,197–201`: `txt_*`, 10 tick, lên 1/tick, ở (x + w/2, đỉnh + 20) | `sqnn`: 10 tick, lên 1/tick; `sqa.a(String)` đặt (x + w/2, y + 20) | `sqnn.a2` 0x169c278, `a3` 0x169cd38, `sqa.a` 0x6d9cc8 | r2 + trace | ✅ |
| G8 | Neo dọc và tỉ lệ `i` của chữ ảnh | căn giữa cả hai trục, không tỉ lệ | `sqnn.a3` nhân `i` (kẹp 0,1–1,3), cộng `0,5·…` | 0x169e2fc…0x169e334 | trace | ❓ |
| G9 | Câu kêu của quái | (ngoài vùng này) | `sqmx.W` khi `M ≤ 50` | 0x1450ef4 | r2 | ❓ (không kiểm ở đây) |

## H. Kỹ năng: phần chung

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| H1 | Số chia tấm kỹ năng | `SFS:6` 4 | `sqdw.a(<mã>099, 2)` = 4 (1000099, 1006099, 4003099 thử) | `sqdw.a7` 0xb246e8 | giả lập (`dw.py`) | ✅ |
| H2 | Nạp tấm `mã·1000 + 99` | `SE:42` `Sheet*1000 + 99` | `sqc.b`: `mul 0x3e8`, `add 0x63` | 0x6dc6cc–0x6dc6d4 | r2 | ✅ |
| H3 | Tỉ lệ `a76` quanh điểm đích | `SE:38–39` `localScale` quanh `Pivot` | `sqmx.a26`: `translate(bx, f(by))·scale(a)·translate(−…)` | 0x13ee3bc, `a76` 0x1493b84 | r2 | ✅ |
| H4 | `d()`, `e()` (co theo tỉ lệ nhân vật) | `SS:81–93` | `round(cx + (v − cx)·s)`, `round(dy + (v − dy)·s)` | `sqmx.d` 0x1494b00, `e` 0x1495854 | r2 | ✅ |
| H5 | `a79` | `SS:97` | `f == 1 \|\| f ≤ 0 ? a : round((a − b)/f + b)` | 0x1496594 | r2 | ✅ |
| H6 | `j` → Cells, `k` → Targets | `SS:105`, `SC:45` | `x3,x4` = `j` (ô bị phá), `x5,x6` = `k` (mục tiêu) | `sqpv.L52` 0x18cd2e4…, `sqnc.w69` 0x156db80 | trace | ✅ (bộ đọc `s2c/20` của server chưa có trong remake: ❓) |
| H7 | `sqmx.o` (hệ số bàn) | `SSS:57` `BoardFactor = 1`; `a76` dùng `Zoom` | `o` gán ở đâu chưa đọc | `sqmx.b/c` 0x13e939c / 0x13e9cb4 | r2 | ✅ (03/12): `sqmx.o` chỉ ghi ở `sqmx.w` 0x13e82c0 (`u / 42`); remake `SkillStage.Zoom = Board.Zoom = u / 42` (`SkillCaster.cs:33`) |
| H8 | Tư thế niệm bật cùng tick với hiệu ứng | `BC:229–230` `Cast()` rồi `Skills.Cast` | `sqa.b(Z)` ngay trước `sqmx.a74` | `sqnc.a46` 0x15322a8, 0x1532854 | trace | ✅ |
| H9 | Âm kỹ năng | **không phát** (`SC`, `BC:227–232` không có `Bu.Play`) | `sqnj.a(sqfp.c(sqon.a))` khi dùng (tệp `sfx_skill_<mã>_01.wav` có trong `audio/sfx`) | `sqnc.a46` 0x1531b24, 0x1531c24 | trace | ❌ dùng kỹ năng không có tiếng |
| H10 | Phản ứng kỹ năng thường: tia, không lao | `SC:47–48,69–77` chỉ `Struck(count)`, chờ `count − 5` | `sqmx.c(t, n, m)` = `sqll.a(t, n, false)` + `sqll.g(m)`: tia chờ `n − 5`, không ai lao, bên bị đánh không vào động tác 7 | `sqmx.c` 0x1453a98, `sqmx.a` 0x1453db0 | r2 | ✅ |
| H11 | Thời gian chạy thanh máu `sqll.g(m)` | `SPV:95–100` thanh chạy mỗi tick tới khi xong; `SkillHit.Ticks` không dùng | `l = (l == 0) ? m : (l < m ? (l + m)/2 : l)`; thanh chỉ chạy khi `l ≥ 1` | `sqll.g31` 0x11f36a0, `sqll.a_30` 0x11eaa18–0x11eb9c0 | r2 | ✅ (03/12): bước thanh = checklist 03 #85 ✅; cổng `l` sửa ở checklist 11 n2 (`BarHold`) |
| H12 | Hiệu ứng ẩn khi còn chờ (đạn) | `SE:203–204` | `sqnr` vẽ không khi `f > 0` | 0x16af08c | r2 | ✅ |
| H13 | Lệch 1 tick lúc đổi động tác | `SE:141–142` (và `SEM:66–67,85–86,94–95`) `return` trước `_tick++` | `sqfa.a_()` luôn gọi `b_()` rồi tiến `o` | `sqfa.a_30` 0xc31ef0 | trace | ❌ → **đã sửa (03/12)**: luật G1 của checklist 10 (`sqfa.a_30` 0xc31ef0 luôn tiến `o`); `SE.StepMore` không còn `return` trước `_tick++` (Phượng hoàng); `Projectile` đã đúng |
| H14 | Không rung, không chớp, không camera | không có | `sqmx.a40` / `A38` không có `translate`/`setColor` ngoài `a26` | 0x140d550 | trace | ✅ |

## I. Từng kỹ năng (27 mã)

Mỗi nhóm: hiệu ứng (lớp, tấm), điểm đặt + trễ + tỉ lệ (từ `a74`), đường bay/tốc độ, nổ, phản ứng. Lời gọi `a75`/`a76`/`c` lấy từ
`a74_rerun.txt` (chạy lại 30/11, cùng kết quả với `all3.txt` cũ trừ phần mới ở 2007, 2008, 4007).

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| I1 | **1000** lớp, tấm | `SS:113–127` `Projectile`, tấm 1000099 | `sqnr`, 1000099 | `a75` 0x148d7f8 | trace | ✅ |
| I2 | 1000 điểm đặt | đạn `(Tx − w24, Ty − 180) → (Tx, Ty)`, trễ 10, `sT`; mỗi `k`: `(X+½ − w24, Y+½ − 180)`, trễ `10 + rand(15)`, `o` | như remake | 0x14788f0, 0x1479eac, 0x147e12c, 0x147e2f8 | trace | ✅ |
| I3 | 1000 bay, nổ | `SE:75–81,131–146`: lật khi `x1 < x2`, tốc độ `\|Δ\|/10`, tới nơi neo 3 + động tác 1 | `sqnr.a` 0x16ab410, `b_` 0x16ad220 | 0x16ab410 | r2 | ✅ |
| I4 | 1000 phản ứng | `SSS:22` (32, 22) | `sqmx.a(t, 32, 22, false)` | 0x147b41c | trace | ✅ |
| I5 | **1001** vòng lửa trên ô `j` | `SS:129–135`: `(X(c), Y(h))`, trễ `10 + 4i`, `o`, neo 3 | trễ 10, 14, 18…; `(X, Y)` không ½ | 0x14704fc, 0x14706b4 | trace | ✅ |
| I6 | 1001 đổi viên → Kiếm lửa | `BC:231` `Board.Morph` (trễ ở `PieceMotion`) | `sqbl.a(h, c, sqkt, 15 + 4i)` | 0x146fbb0 | trace | ✅ (nhịp trên bàn: thuộc 03) |
| I7 | 1001 phản ứng | không | không có `c(…)` trên mọi đường của nhánh | nhánh 0x146f210 (a74_rerun.txt) | trace | ✅ |
| I8 | **1002** biểu tượng kiếm | `SSS:42–43` loại 1, lên | `sqmx.a69(bên dùng, 1, true, true)` | 0x14708f4 | trace | ✅ |
| I9 | **1003** kiếm: `sqef` 6 vụ nổ | `SW:26–35`: 3 hàng `y + 30 − 25k`, x ± 10 + `R % 5`, `y + R % 10`, trễ `10 + 25 + rand(6)`, tấm 9201 | `sqef.a` 0xb8b260 (chờ `25 + rand(6)` sau khi `c` = 10 hết) | 0xb8b260, 0xb8ec8c | r2 | ✅ |
| I10 | 1003 vết chém `sqei` | `SW:47–55` ảnh 1003003 + `Burst`, giữa-đáy tại (C.cx, C.đáy), bảng 9 tick | `sqmx.j71` → `sqei.a_(x + w/2, y + h)` hộp bên dùng | 0x145c2cc, 0x1460204 | r2 | ✅ |
| I11 | 1003 phản ứng: **người dùng lao tới chém** | `SC:47–48,74` chỉ `Struck(34)` sau 10 tick; không ai lao | `sqmx.a(1 − bên, 34, 24, true)` → `sqll.a34` với `z` đúng → `a[bên dùng].a(29, …)`: lao, vung, va chạm, nhảy về | `sqef` tick 0xb8ffa0–0xb8ffac (`mov w6, 1`), `sqll.a34` 0x11fdca0/0x11fde40 | r2 | ❌ kỹ năng kiếm: nhân vật đứng yên, không lao tới chém |
| I12 | 1003 ảnh nổ theo `v = sqcc.h/2` | `SS:243–244` hệ của bên dùng hoặc của mã | `v = sqjr.a(side, 0).a().h / 2` | `sqmx.k72` 0x1464bc4 | r2 | ❓ (`sqcc.h`) → **❌ nhỏ, có điều kiện (sửa sau bước 3)**: remake không bao giờ truyền hệ bên dùng, xem "Đối chiếu Codex"; `sqcc.h` ✅ (03/12: byte hệ của `s2c/22`, như F6) |
| I13 | **1004** đặt | `SS:136–138`: `(Tx, Tf)`, trễ 0, `sT` | như remake | 0x147c534, 0x1480880 | trace | ✅ |
| I14 | 1004 lớp `sqnt` | `SE:98–109,159–161`: nửa màn trái → lật, neo 36, `p = tx − 20`; phải neo 40, `+20`; nổ ở tick 11 | `sqnt.a` 0x16b2950; tick `o == len − 5` (`sub w8, w8, 5` 0x16b6088) | 0x16b4af8 | r2 | ✅ |
| I15 | 1004 nổ | `SE:189–201` `y − 10 − 25k`, x ± 10 + `R % 5`, trễ `nextInt(6)`, tấm 9201 | `B − 10/−35/−60`, `f ∓ 10` (0x16b63e4, 0x16b71f0), `mov w3, 6` | 0x16b63d0–0x16b77f8 | r2 | ✅ |
| I16 | 1004 phản ứng | (26, 16) | `sqmx.c(t, 26, 16)` | 0x148663c | trace | ✅ |
| I17 | **1005** đặt | `SS:143–149`: `a79(d(c, C.cx), Tx, sT)` → `(Tx, Ty)`, trễ 4, `sT` | như remake | 0x1486c38, 0x1488674 | trace | ✅ |
| I18 | 1005 lớp `sqnu` | `SE:110–119,163–181`: `x0 = x1 − 60`, lật thì `p = tx − 50`, neo 6, tốc độ 1, 3, 6, 10… | `sub 0x3c` 0x16ba2fc, `sub 0x32` 0x16ba574 | 0x16ba1d4, 0x16bbd64 | r2 | ✅ |
| I19 | 1005 nổ | quanh `g` = x đích ± 10, `y + 30 − 25k` | 0x16bda0c, 0x16be470 | 0x16bbd64 | r2 | ✅ |
| I20 | 1005 luồng thứ hai sau `t = 4` | `SE:176–179`: hết chờ chạy lại động tác 1, nổ lần hai | máy trạng thái 0x16bbd64 | 0x16bbd64 | r2 | ❓ (cần video) |
| I21 | 1005 phản ứng | (20, 10) | `sqmx.c(t, 20, 10)` | 0x148ac58 | trace | ✅ |
| I22 | **1006** đặt | `SS:150–157`: `(Tx − w24, Tf − 180) → (Tx, Tf)`, trễ 10, `sT`; mỗi `k`: `(X(c+1) − w24, Y(h+1) − 180)`, trễ `4 + rand(7)`, `o` | như remake | 0x14799c0, 0x1481968 | trace | ✅ |
| I23 | 1006 lớp `sqnv`, neo nổ | `SE:139,214` neo nổ = 1006 (phải + giữa dọc), không lật | `sqc.a(sql, bước, x, y)` neo `sqc.d` = 1006 | 0x6dd388, 0x149308c | r2 | ✅ (đúng mã, trông lạ: cần video) |
| I24 | 1006 phản ứng | (36, 26) | `sqmx.c(t, 36, 26)` | 0x147c790 | trace | ✅ |
| I25 | **1007** đặt | `SS:158–165`: `(Tx, Tf)`, trễ 10, `sT`; mỗi `k`: `(X(c+1)+½, Y(h+3)+½)`, trễ `10 + rand(7)`, `o` | như remake | 0x1479b6c, 0x1482ca8 | trace | ✅ |
| I26 | 1007 lớp `sqnw` | `SE:86–91,147–155`: giữa ngang + đáy ở `y`, hộp theo động tác lúc đặt, neo 0 | `sqnw.a` 0x16c5b70 | 0x16c5b70, 0x16c6b80 | r2 | ✅ |
| I27 | 1007 phản ứng | (30, 11) | `sqmx.c(t, 30, 11)` | 0x147c944 | trace | ✅ |
| I28 | **1008** đặt | `SS:181–187`: một con ở `k[0]`, `x = X(c+1)+½`, `y1 = Y(7)+½`, `y2 = a79(0, y1, o)`, `o` | như remake | 0x147cc58, 0x1483118 | trace | ✅ |
| I29 | 1008 lớp `sqnx` | `SEM:13–21,61–76`: `A = x − C`, `B = y1 − D`, bay lên `s` 1 + 2/tick | `sqnx.a` 0x16c97ac, `s += 2` 0x16cb238 | 0x16ca9b8 | r2 | ✅ |
| I30 | 1008 phản ứng | (10, 4) | `sqmx.c(t, 10, 4)` gọi trước khi đặt | 0x1471078 | trace | ✅ |
| I31 | **2000** điểm sét | `SS:255–272`: `xs[i] = a79(X(c), Tx, 1)` trên `j`, điểm cuối `(Tx, Ty)`, đời `15 + 5n` | `a79(X(c), Tx, o)` với `X(c)` = **tâm ô trên màn** (`sqmx.b`), `o = u/42`; đời `15 + 5n`, `n = j + 1` | 0x1484494, 0x1484970, 0x148c0d0, 0x148c47c | trace; giả lập `a74` (checklist 10, 2000-2) | ❌ (01/12: remake lấy góc ô và hệ số 1, lệch tới 75; sửa ở bước 4 của checklist 10) |
| I32 | 2000 lớp `sqny` | `CE`, `Core/Battle/Presentation/SkillChain.cs`: hiện thêm 1 điểm mỗi 5 tick, nhấp nháy 2 tick, bước 28, 8 hướng | `sqny` 0x16d1a0c, 0x16d5278–0x16dc7cc | 0x16d1a0c | r2 | ✅ |
| I33 | 2000 phản ứng | `SS:268` (`15 + 5n`, `9 + 5n`) | `sqmx.c(t, 15 + 5n, 9 + 5n)` | 0x14863f8 | trace | ✅ |
| I34 | **2001** biểu tượng khiên | loại 0, lên | `a69(bên dùng, 0, true, true)` | 0x14712ec | trace | ✅ |
| I35 | **2002** biểu tượng sét | loại 2, lên | `a69(bên dùng, 2, true, true)` | 0x14714ec | trace | ✅ |
| I36 | **2003** đặt, lớp | `SS:113–120`: một đạn `(Tx − w24, Ty − 180)`, trễ 10, `sT`, `sqnz` như `sqnr` | như remake | 0x147a058, 0x147b5d4 | trace | ✅ |
| I37 | 2003 phản ứng | (36, 26) | `sqmx.c(t, 36, 26)` | 0x147e59c | trace | ✅ |
| I38 | **2004** đặt | `SS:198–206`: đích `(d(t, T.cx ± 60), e(t, T.cy + 6))`, đầu từ mép bên dùng, trễ 10, `sT` | như remake (+60 bên 0, −60 bên 1) | 0x1488ae0, 0x148928c | trace | ✅ |
| I39 | 2004 lớp `sqoa` | `SEM:22–28,77–79`: lật/neo 6–10, `o = −1` | `sqoa.a` 0x16dd908 | 0x16dfa54 | r2 | ✅ |
| I40 | 2004 tia sét bước 2 | `SFS:53` vẽ như tấm (`ShockBoltAsSheet`) | dựng mảnh bằng `a7`/`a8` | 0x16e52cc, 0x16ea970 | trace | ❓ |
| I41 | 2004 phản ứng | (20, 10) | `sqmx.c(t, 20, 10)` | 0x148987c | trace | ✅ |
| I42 | 2004 đầu lâu | không hiện (`SSS:58`) | `a69(t, 1, false, false)` khi `sqjr.a(t, 0).i()` | 0x148c638, 0x148c248 | trace | ✅ (03/12): remake đã có (`arg + 1 > 0`, `battle-skills.md` đầu lâu); `i()` = `sqce.g > 0` (0x8d2f54), ghi qua `sqce.e(I)` trong `sqnc.a46` 0x1531148 |
| I43 | **2005** kiếm | như 1003 với 9202, ảnh 1003004 | `sqmx.k72` | 0x1471884 | trace | ✅ (trừ I11) |
| I44 | 2005 người dùng lao tới | không | như I11 | 0xb8ffac | r2 | ❌ như I11 |
| I45 | **2006** tia đầu, tia hàng, 3 tia đuôi | `SS:274–297` | `L = p.a − 68`, `R = p.a + p.c + 12`; hàng `Y(h)` ±40 khi lẻ, đích `L + p.c + 124` / `p.a − 112`; đuôi `−40 + 20k` hệ số `sC`; trễ 6 | 0x14870f0, 0x148a7d8, 0x148b984 | trace | ✅ |
| I46 | 2006 lớp `sqob` | `SEM:29–38,80–99`: lệch ±54, neo 10/6, tốc độ `min(30, \|Δ\|/6)` | `mov w3, 0xa` 0x16f3ff4, `mov w3, 6` 0x16f4190 | 0x16f3aa8, 0x16f5508 | r2 | ✅ |
| I47 | 2006 phản ứng | (16, 10) | `sqmx.c(t, 16, 10)` | 0x1489440 | trace | ✅ |
| I48 | **2007** cột sét trên ô `k` | `SS:217–224`: `(X(c+1), Y(h+1) − ½)`, trễ `15 + 2i + rand(10)`, `o` | như remake | 0x1472b90, 0x1472d5c | trace | ✅ |
| I49 | 2007 **cột sét trên người bị đánh** | không có | sau vòng `k`: `a75(…, 2007, Tx, e(t, T.y + T.h − 10), Tx, a79(0, …, sT), M − 15)` + `a76(sT)`; `M = max(10, max_i(15 + 2i + rand(10)))`; không có `k`: trễ −5 | 0x147bba0, 0x147edc8 | trace (mới) | ❌ thiếu cột sét đánh xuống đối thủ |
| I50 | 2007 phản ứng | không | `sqmx.c(t, M, M − 6)`; không có `k`: (10, 4) | 0x1483964 | trace (mới) | ❌ đối thủ không tóe tia, thanh không chạy theo nhịp |
| I51 | 2007 lớp `sqoc` | `SEM:39–42,100–110` neo 33, động tác 1 khi chờ | `sqoc.a` 0x16fb900 | 0x16fdb20 | r2 | ✅ |
| I52 | **2008** đặt | `SS:225–236`: `a75(0, 2008, 0, 0, Tx, Ty, 0)`, `sT`, `e[i] = a79(X(c), Tx, sT)…` trên `j` | như remake; `sqod.d = len(j)` | 0x147a5b4, 0x1486234, 0x1488210 | trace | ✅ |
| I53 | 2008 lớp `sqod` | `OE`, `Core/Battle/Presentation/OrbSwarm.cs`: tụ 5 tick, bay `7 + rand(10)`, nổ động tác 3 | `sqod` 0x1704ea8, 0x1705818 | 0x1709908, 0x170a840 | r2 | ✅ |
| I54 | 2008 phản ứng | không | sau vòng `j`: `sqmx.a(t, 32, 22, false)` | 0x1488ea8 (`mov w6, wzr`) | trace (mới) + r2 | ❌ đối thủ không tóe tia khi trúng cầu sét |
| I55 | **4000** | như 1000, tấm 4000099, lớp `sqoe` (`a_(3)` khi nổ) | như remake | 0x14788f0, 0x147e12c | trace | ✅ |
| I56 | **4001** hồi máu | `SS:188–194`: `(d(c, C.cx), e(c, C.đáy − 10))`, `sC`, trễ bỏ qua; thanh 10 | `sqof` tại đó, trễ 10 bị bỏ (0x170ec1c); `sqll.g(10)`, không tia | 0x1478004, 0x147c2ac | trace | ✅ |
| I57 | **4002** đặt | `SS:207–213`: `(a79(d(c, C.cx), Tx, sT), e(c, C.cy + 6)) → (Tx, cùng y)`, trễ 10, `sT` | như remake | 0x147f408, 0x1484ba8 | trace | ✅ |
| I58 | 4002 lớp `sqog` | `SEM:43–52,111–122`: ±26, neo 10/6, tốc độ `\|Δ\|/6` | `sqog.a` 0x1710280 | 0x17113f4 | r2 | ✅ |
| I59 | 4002 đầu lâu | `SS:211` loại 1, xuống, bên bị đánh | `a69(t, 1, false, false)` | 0x1485960 | trace | ✅ |
| I60 | **4003** đặt, lớp | `SS:139–142`: `(Tx, Tf)`, trễ 10 (lớp bỏ), `sT`; lật khi nửa trái, neo 33 | như remake | 0x147c534, 0x1712ec0 | trace + r2 | ✅ |
| I61 | 4003 phản ứng | `SSS:26` (15, 16) + `Recoil` 10 (không áp) | `sqll.c(t, 10)` + `sqmx.c(t, 15, 16)` | 0x14867c8, 0x14884b4 | trace | ✅ (15, 16); `sqll.c(t, 10)` ✅ (03/12): đối số thứ hai không dùng: `sqll.c32` 0x11f4084 chỉ giữ `w2` (`mov w21, w2` 0x11f40a8), không đọc `w3`; chùm tia nội lực = remake `Mana Sparks` |
| I62 | **4004** kiếm | như 1003 với 9203, ảnh 1003005 | `sqmx.k72` | 0x146dbd8 | trace | ✅ (trừ I11) |
| I63 | 4004 người dùng lao tới | không | như I11 | 0xb8ffac | r2 | ❌ như I11 |
| I64 | **4005** | như 1005, tấm 4005099, nổ 9203 (`SC:64`) | `sqoi` + `sqke(2)` | 0x1486c38 | trace | ✅ |
| I65 | 4005 phản ứng | (26, 16) | `sqmx.c(t, 26, 16)` | 0x14896c8 | trace | ✅ |
| I66 | **4006** đặt | `SS:173–180`: `(Tx, Ty − 180) → (Tx, Ty)`, trễ 0, `sT`; mỗi `k`: `(X(c+1), Y(h+1) − 180)`, trễ `10 + rand(15)`, `o` | như remake | 0x147945c, 0x14803ec | trace | ✅ |
| I67 | 4006 phản ứng | (20, 10) | `sqmx.c(t, 20, 10)` | 0x147c12c | trace | ✅ |
| I68 | **4007** đặt | `SS:166–172`: mỗi `k`: `(X(c+1), Y(h+2)+½)`, trễ `10 + rand(15)`, `o` | như remake | 0x146eed8, 0x146f0a0 | trace | ✅ |
| I69 | 4007 phản ứng | không | sau vòng `k`: `sqmx.c(t, M, M − 6)`, `M = max(10, max(10 + rand(15)))`; không có `k`: (10, 4) | 0x14732f0 | trace (mới) | ❌ đối thủ không tóe tia khi trúng băng kiếm |
| I70 | **4008** | như 4000, trễ ô `10 + rand(20)` | như remake | 0x147e12c | trace | ✅ |
| I71 | Vụ nổ phụ `sqke` | `EL:128–133` tấm 9201/9202/9203 động tác 1, số chia 4 | 9201 + v; `sqdw.a(9201, 2)` = 4 | `sqke.a` 0x10459a4 | giả lập (`dw.py`) + r2 | ✅ |
| I72 | Lớp của vụ nổ kỹ năng kiếm | `EffectsLayer` (dưới lớp `Skills`) | `U[]` (sqef) vẽ sau `H` | `sqmx.a40` 0x1423e64 | trace | ❌ nhỏ: nổ của kiếm nằm dưới hiệu ứng kỹ năng khác (hiếm khi chồng) |

## J. Biểu tượng tăng/giảm `sqop`

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| J1 | Tấm, động tác, số chia | `BI:41,51`, `SFS:46` 9216, động tác = loại (xuống = 3), 4 | tấm 9216 (có trong danh sách → 4), động tác `loại` / 3 | `sqop` hàm dựng, `sqdw.a7` | giả lập (`dw.py`) + jadx | ✅ |
| J2 | Chỗ | `BR:45–50`: `x = A + (C − 17n)/2 + 15k ± (C/2 − 20)`, `y = B − 15` | như remake | `sqmx.a40` 0x141b328–0x141cd14 (rẽ 0x141c72c) | trace | ✅ |
| J3 | Nảy | `BR:27–43`: hiện sau 8 tick, `c` 0…7 mỗi 4 tick, `y + c/2` | `sqop.a_` 0x1723dfc, vẽ 0x1722700 | 0x17244a8, 0x1724840 | r2 | ✅ |
| J4 | Không chồng | `BR:17–23` | trùng `b` và `a` thì không thêm | `sqmx.a69` 0x145a6e0, 0x145a8a8 | r2 | ✅ |
| J5 | Gỡ | không gỡ (có `BI:28`) | `sqmx.a70` không ai gọi trong `sqmx` | 0x145b3e4 | trace | ❓ (03/12: luật đã gỡ, remake chưa sửa: `sqnc.v()` 0x15586e8 chạy mỗi lần đổi lượt (`sqnc.d` 0x14c80c0, `sqnc.w` 0x156e820), giảm bộ đếm `sqce.s()` 0x8d8070 rồi gỡ bằng `sqmx.a70`: `e` → (1, true) 0x155af64, `g` → (0, true) 0x155b4d0, `h` → (2, true) 0x155ba40, `i` → (1, false) 0x155bfb4, `f` → (1, false) 0x155c524; số lượt nạp trong `sqnc.a46` 0x1530df4…0x1531264 từ gói kỹ năng: cần trường độ dài, [measure-todo](../measure-todo.md#kỹ-năng)) |
| J6 | Lớp | dưới nhân vật | trên nhân vật | xem A14 | trace | ❌ (cùng A14) |
| J7 | Âm `skill_buff_up` / `skill_debuff` | không | có trong bảng chuỗi `sqmx`, chỗ phát chưa tìm | `sqmx.a69` | trace | ❌ → **đã sửa (03/12)**: `sqmx.a69` phát `sqnj.a(z1 ? "skill_buff_up" : "skill_debuff")` (got+0x290 0x145aed4 / +0x298 0x145b1e0) ở 0x145b034 mỗi lần gọi; remake `BuffIcons.Add` |

## Tổng

175 dòng, đếm theo ký hiệu đầu của ô "Khớp?" (dòng ghi "✅ … ; phần phụ ❓" tính là ✅, phần ❓ nằm trong bảng Còn mở):

- ✅ **125**
- ❌ **21** (A8, A14, B12, B13, C8, D8, D11, E3, E4, F5, G6, H9, I11, I44, I49, I50, I54, I63, I69, I72, J6)
- ❓ **29**

### Các ❌, xếp theo mức người chơi thấy

1. **I11 / I44 / I63**: ba kỹ năng kiếm (1003, 2005, 4004) không có cảnh nhân vật lao tới chém. Binary gọi `sqmx.a(1 − bên, 34, 24, true)`
   (`mov w6, 1` ở 0xb8ffa8), nên người dùng lao, vung 2 vòng rồi nhảy về giống đòn ăn kiếm.
2. **H9**: dùng kỹ năng không có tiếng (`sqnj.a(sqfp.c(mã))` ở 0x1531c24).
3. **E4**: trận PvP: đối thủ là người chơi không hiện (`look = null`, `BS:53`).
4. **I49 / I50**: 2007 thiếu cột sét đánh vào thân đối thủ và phản ứng `c(t, M, M − 6)` (bảng `battle-skills.md` ghi "không" là sai).
5. **B12 / B13**: quả cầu niệm chú 9210 nhỏ bằng nửa (số chia 2, không phải 4) và vẽ ở chân thay vì `(A − 53` hoặc `A + C − w + 42, B − D + 8)`.
6. **D8 / D11**: lửa giận 9200 và khiên 9207 nhỏ bằng nửa (`sqdw.a` trả 2 cho hai tấm này).
7. **C8**: quái chết nháy mãi (động tác 4 không lặp trong game, remake quay vòng mọi động tác).
8. **F5**: 15 tia trúng đòn đứng một hình; trong game chúng chạy và lặp bảng 13 tick.
9. **I54 / I69**: 2008 và 4007 thiếu tia trúng đòn trên đối thủ (2008: `a(t, 32, 22, false)` ở 0x1488ea8; 4007: `c(t, M, M − 6)` ở 0x14732f0).
10. **E3**: thú cưng của người chơi không theo vào trận.
11. **G6**: số sát thương bị hiệu ứng kỹ năng và đồng hồ che (lớp dưới).
12. **A14 / J6**: biểu tượng tăng/giảm bị nhân vật che (game vẽ sau nhân vật).
13. **A8**: bóng không phóng theo thanh "Nhân vật" khi khác 100 %.
14. **I72**: nổ của kỹ năng kiếm nằm dưới lớp hiệu ứng kỹ năng.

### Sửa tài liệu cũ (sai đã chứng minh hôm nay)

- `battle-skills.md`, bảng "Từng kỹ năng trong `a74`": 2007, 2008, 4007 có phản ứng (và 2007 có thêm cột sét trên thân); bản cũ dừng ở
  giới hạn vòng của bộ đi (`--visits 2`) nên không thấy đoạn sau vòng lặp.
- `battle-skills.md`, "Xếp hàng": biểu tượng `sqop` vẽ **sau** nhân vật, không phải trước.
- `battle-skills.md`, "Số chia": 9200, 9207, 9210 **không** nằm trong `sqdw.d` (giả lập: `sqdw.a` trả 2).
- `battle-fighters.md`, "Tia trúng đòn": bước hình của tia có tiến (qua `sqfa.a_()`), không đứng yên.

## Còn mở

Sau lượt REA tĩnh 03/12 (xem [REA tĩnh (03/12)](#rea-tĩnh-0312)).

| Mục | Đã thử | Địa chỉ tiếp |
|---|---|---|
| A3 hộp 84 × 81 (`i5` của `sqci`) | jadx hàm dựng | giả lập `sqbr.a24` 0x85538c với `.meta` thật |
| A4 hộp quái đổi theo động tác | `sqfa.b_28` | remake cần hộp theo động tác; giả lập `b_28` với Sơn Tặc |
| B18 `reset()` | lời gọi ở `sqnc.d(II)` 0x151e9e8 / 0x151eb08 sau kiểm `sqcc.U` 0x151d8ac | lệnh `sqnc.d` nào rẽ tới nhánh đó |
| C9 `sqea` | `sqll.b5` 0x1172fe0 rẽ theo `sqcc.ad`, chỗ dựng `sqea` 0x117656c…0x11ab430 | gỡ bảng `ad` → lớp; `sqea.a_13` 0xb35404 |
| D14 attack reverse | nhánh `sqnc.w` 0x155f1a8 → 0x156bc80 | gói nào: [measure-todo](../measure-todo.md#trận-đấu-và-bàn-cờ) |
| E1, E2 quầng vũ khí, cánh, hào quang trong trận | | `sqll.c6` 0x11b2afc: `sqcc` nào đưa vào `sqbr` |
| F10 `blood_throw` | | giả lập `a_27` với `jr` và hộp thật, theo `[sp, 0x38]` |
| F12 âm theo bước | | `sqfp.c17` 0xc7dccc |
| G8 neo dọc chữ ảnh | | giả lập `sqnn.a3` 0x169cd38 |
| G9 câu kêu của quái | ngoài vùng này | `sqmx.W` 0x1450ef4 |
| H6 bộ đọc `s2c/20` của server | remake chỉ có `Dev/SkillPoses.cs` | khi nối server: `sqpv.L52` 0x18cc07c |
| I20 luồng chưởng thứ hai | | cần video |
| I40 tia sét 2004 | | đi ký hiệu `a7` 0x16e52cc / `a8` 0x16ea970 |
| J5 gỡ biểu tượng | luật `sqnc.v()` 0x15586e8 đã gỡ (dòng J5) | remake cần bộ đếm lượt mỗi bên + số lượt trong gói: [measure-todo](../measure-todo.md#kỹ-năng) |

## Cần quay video/điện thoại

- Một trận có kỹ năng kiếm (1003/2005/4004): xác nhận nhân vật lao tới chém (I11).
- 2007, 2008, 4007: cột sét trên thân, tia trúng đòn và nhịp thanh máu (I49, I50, I54, I69).
- Tư thế niệm chú: cỡ và chỗ quả cầu 9210 (B12, B13); lửa giận và khiên to cỡ nào (D8, D11).
- 1005/4005: có đợt nổ thứ hai không (I20); 1006: cột lửa nằm đâu so với mục tiêu (I23).
- Quái chết: nháy rồi biến mất (C8); nhân vật thắng có động tác riêng không (B16).
- Tia trúng đòn nhấp nháy (F5); có thấy `blood_throw` không (F10).
- Trận PvP và nhân vật có thú cưng, cánh, hào quang, vũ khí phát sáng (E1–E4).

## Đối chiếu Codex (bước 3)

Ngày 30/11. Codex (`gpt-6.1-terra`, `xhigh`, sandbox chỉ đọc) đọc **mù** cùng 175 phần tử, chia 6 lô (nhân vật và động tác;
trang trí, vết chém, tia, chữ số; máy kỹ năng chung; 1000–1008; 2000–2008; 4000–4008 và biểu tượng). Đề bài chỉ có `#`, tên phần
tử (viết lại trung tính ở C8, C9, D2, D12, D14, F9, F12, I11, I44, I49, I63, J7 để không lộ đáp án) và cột remake; không có giá trị
binary, địa chỉ, kết luận, không cho xem tệp này và `gameplay-review.md`. Đề và kết quả: `scratchpad/codex-blind/prompt-*.md`,
`04-*.md`; lần chạy đầu hỏng vì công cụ Python cần thư mục tạm ghi được (`run1/`), lần hai chạy `native.py` qua `tempfile.tempdir`
trỏ vào cache có sẵn, `jtrace.py` đọc `/dev/stdin`. Bộ giả lập unicorn **không chạy được** trong sandbox của Codex (thoát 132), nên
Codex chỉ có r2, JNI trace và jadx, và đánh ❓ mọi chỗ không tự chứng minh được trọn vẹn.

Script phân xử của bước này: `scratchpad/codex-blind/emu/` (`ec.py`, `ec2.py`, `ec3.py` lửa giận `sqec`; `ke.py` nổ `sqke`; `fa4.py`
cờ lặp `sqfa`; `fp.py` tên âm `sqfp.c`), JNI trace ở `scratchpad/codex-blind/tr/`. Chạy lại script của bước 1: `dw.py`, `nm3.py`.

### Số liệu

| | Số dòng |
|---|---|
| Codex cho kết luận | ✅ 9, ❌ 4 (D7, D9, E3, I12), ❓ 162 |
| Trùng kết luận | **37** (✅ 9: B4, H2, H4, H5, I8, I34, I35, I58, J3; ❌ 1: E3; ❓ 27) |
| Khác kết luận | **138**: 3 dòng trái ngược thật (D7, D9, I12); 135 dòng Claude ✅/❌ mà Codex để ❓ (không phản bác, chỉ chưa tự chứng minh được) |
| Giá trị một phần Codex đọc được mà **trái** với cột Binary của Claude | **0** |

### Bảng phân xử

Các dòng trái ngược thật và các dòng ❌ của Claude mà Codex để ❓:

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| D7 | ✅ (0 → 1 → tắt; nhánh `b_(2)` ❓) | ❌ có động tác 2 | **Codex đúng → ❌.** Giả lập `sqfa.a_30` + `sqec.b_` (0xb627e0) với tấm 9200 thật (`ec.py`): động tác 0 (4 tick) → 1 (5 tick) → **2** (2 tick) → `F = false`. Mã: `l == 0` và `c_()` → `b_(1)` (0xb630a0), `l == 1` → `b_(2)` (0xb63318), `l == 2` → `F = false` (0xb631e0). Tệp 9200 có động tác 2 với 4 bước vẽ (2, 2, 1, 1 mảnh). Remake `BFS:80` `RageLastAction = 1` bỏ mất pha cuối. |
| D9 | ❓ | ❌ hai lớp | **Codex đúng → ❌.** `sqeb.a_13` gọi `sqec.b` (0xb51978) **trước** khi vẽ nhân vật (0xb52144), `sqec.c` (0xb52cc8) sau (trùng ghi nhận của Claude). Giả lập vẽ (`ec2.py`, `ec3.py`): `sqec.b` (0xb6350c) vẽ cả hoạt cảnh chính mỗi tick qua `sqfa.a_(sql, 0, 0)` (0xb63c74) → nằm **sau lưng** nhân vật; `sqec.c` (0xb65ab4) chỉ vẽ ở động tác 1 bước 3–4: ba lần khung `t = sqdx.a(3, 0, 0)` = **12** bằng `sqdx.b` tại (A + 5, B − 5, h 5, neo 40), (A − 1, B − 7, h 5, neo 36), (A + 2, B − 141, h 0, neo 33) (đổi A, B thì cả ba dời theo). Remake: một lớp, nằm trước nhân vật (`FV:65`). |
| I12 | ❓ | ❌ | **Codex đúng về mã → ❌ nhỏ, có điều kiện.** Game lấy biến thể từ `sqcc.h` của bên dùng: `k72` đọc `h` (0x1464d64), `asr 1` → `sqef.a(v, …)` (0x1465900); `j71` cũng đọc `h` (0x145c998) → `new sqei(h/2)` (0x145d02c), `sqei(int)` chọn ảnh vết chém theo 0/1/2 (jadx). Remake `SS:243` dùng `cb.Element` nhưng `BC:230` gọi `Skills.Cast(result)` không có hệ và `SkillCaster.Stage()` dựng `SkillBox` với `Element = -1`, nên luôn rơi về `mã / 1000`. Hệ trong `s2c/22` là 1/2/4 nên hai cách trùng nhau khi hệ người dùng = nhóm mã (trường hợp thường gặp); khác khi không trùng (cả ảnh nổ lẫn ảnh vết chém). |
| A8 | ❌ | ❓ | **Giữ ❌** (bằng chứng trace của Claude, `sqll.a11` 0x11c5d54 → `a_` 0x11c61ec, bóng vẽ trong `sqeb.a_13` nằm trong ma trận phóng; Codex không có bằng chứng ngược). Chưa chạy lại. |
| A14, J6 | ❌ | ❓ | **Giữ ❌, đã kiểm lại.** JNI trace `sqmx.a40`: `sqll.a(sql)` (vẽ khung + hai nhân vật) ở 0x1418984, rồi mới đọc `E[]` (`sqkm` chứa `sqop`, ép kiểu `com/mh/sqop` 0x141c698) và gọi `sqop.a_` ở 0x141ccc8 → biểu tượng nằm **trên** nhân vật. |
| B12, D8, D11 | ❌ | ❓ (số chia phụ thuộc tham số lúc chạy) | **Giữ ❌, đã kiểm lại.** Codex đúng khi nói tham số thứ hai là giá trị lúc chạy: `sqdw.d6` gọi `sqk.b()` (0xb238b0) rồi `sqdw.a(sheet, k)` (0xb239a4). `sqk.b()` = bậc tài nguyên, máy thử = 2 (Frida, `battle-screen.md`); remake cũng dựng theo bậc 2 (tấm quái ÷ 2, tấm kỹ năng ÷ 4). Chạy lại `dw.py`: ở `k = 2`, 9200, 9207, 9210 → **2**; 9209, 9216, 9201, tấm kỹ năng → 4 (`lsl` 0xb24b44, Codex cũng thấy). |
| B13 | ❌ | ❓ | **Giữ ❌, đã chạy lại `nm3.py`**: `sqnm.a_7` (0x1696648) vẽ quả cầu tại x = A − 53 (h = 0) / A + C − w.C + 42 (h = 2), y = B − D + 8 (ví dụ (232, 339, 84, 81) → (179, 266)). |
| C8 | ❌ | ❓ | **Giữ ❌, giả lập mới** (`fa4.py`): tấm 100009 động tác 4 có cờ lặp 0 trong tệp (`{0, −1}×6`); `sqfa.a_30` (0xc31af4) dừng ở bước 11 (−1 = ẩn), động tác 1 (cờ 1) quay vòng 0…7. Remake `FM:83` `Advance` luôn `% Length`. |
| E3 | ❌ | ❌ | Trùng. `sqeb` dựng `new com.mh.z.sqc(…)` khi `sqq.a(i3)`; Codex thấy `sqeb.a_13` đọc `P` và gọi hàm vẽ (0xb52254, 0xb5276c). |
| E4 | ❌ | ❓ | **Giữ ❌.** Phía remake Codex xác nhận (`BS:53` truyền `look = null` cho bên 1 → `CharacterRig.Show` không chạy); phía binary theo jadx + trace của Claude (`sqll.c6` 0x11b2afc dựng `sqeb` bằng `sqbr`). |
| F5 | ❌ | ❓ | **Giữ ❌** (giả lập `lc_adv.py` của Claude: `o` 3 → 12 → 0…). Codex chỉ thấy `sqlc.a_4` đọc `l`, `o` rồi đọc bảng, không có gì ngược. |
| G6, I72 | ❌ | ❓ | **Giữ ❌, đã kiểm lại** bằng trace `sqmx.a40`: `H` (hiệu ứng kỹ năng) đọc ở 0x14219d0, `U` (`sqef`) 0x1423e64, `V` (`sqei`) 0x1425530, `R` (chữ số `sqeu`) 0x14277a4 rồi vẽ 0x1427ef8 → chữ số trên hiệu ứng kỹ năng, nổ kiếm trên `H`. |
| H9 | ❌ | ❓ | **Giữ ❌, sửa giá trị.** Trace `sqnc.a46` (khoá `com_mh_sqnc_320`): `GetIntField sqon.a` (0x15319c4) → `sqfp.c(I)String` (0x1531b24) → `sqnj.a(String)` (0x1531c24). Giả lập `sqfp.c` (0xc7bdf4): 1000–1008 → `skill_cast_fire`, 2000–2008 → `skill_cast_lightning`, 4000–4008 → `skill_cast_ice`, mã khác → null. Tệp là `audio/sfx/sfx_skill_cast_{fire,lightning,ice}_01.wav`, **không phải** `sfx_skill_<mã>_01.wav` như dòng H9 ghi. |
| I11, I44, I63 | ❌ | ❓ | **Giữ ❌, đã kiểm lại.** Trace `sqef.a_4` (0xb8ec8c): `sqmx.a(IIIZ)V` ở 0xb8ffac với `w4 = 0x22` (34), `w5 = 0x18` (24), `w6 = 1` (r2 0xb8ffa0–0xb8ffa8). `sqmx.a66` (0x1453db0) chuyển `z` cho `sqll.a(IIZ)` (0x14541a0); trong `sqll.a34` cờ này nằm ở `w23` (0x11f7460), `tst w23` (0x11fb5d8) rẽ sang hai lời gọi `a(IZZZZZ)V` của nhân vật (0x11fdca0, 0x11fde40) = động tác lao. |
| I49, I50 | ❌ | ❓ (Codex thấy đường sau vòng lặp: `b.ge 0x1473ce0` → `d(II)I` 0x14759f0) | **Giữ ❌.** Đúng phần Claude tìm ra (bộ đi ký hiệu chạy lại 30/11: `a75(2007, Tx, e(t, T.y + T.h − 10), …, M − 15)` 0x147bba0, `c(t, M, M − 6)` 0x1483964). Codex độc lập xác nhận nhánh 2007 **không** dừng sau vòng lặp, ngược với `battle-skills.md` cũ. |
| I54 | ❌ | ❓ | **Giữ ❌, r2**: 0x1488ea4 `mov w6, wzr`, 0x1488ea8 gọi `a(IIIZ)V` = `sqmx.a(t, 32, 22, false)` sau vòng `j`. |
| I69 | ❌ | ❓ | **Giữ ❌** (bộ đi ký hiệu: `c(t, M, M − 6)` ở 0x14732f0, không có `k`: (10, 4)). Codex chỉ thấy `mov w8, 0xa` ở 0x146dd4c (khớp `10 + rand(15)`). |

115 dòng Claude ✅ mà Codex để ❓ (Codex không đưa giá trị ngược nào). Giữ ✅ theo bằng chứng giả lập/trace/r2 của bước 1; các mẩu Codex
tự đọc được đều trùng cột Binary:

| Nhóm | Dòng | Mẩu Codex đọc được, trùng Claude |
|---|---|---|
| A | A1, A2, A4, A5, A6, A7, A10, A11, A12, A13, A15 | A10/A11 `e(2)` bên 0, `e(0)` bên 1 (jadx `sqeb`, `sqed`) |
| B | B1, B2, B3, B5, B6, B7, B8, B10, B11, B14, B17, B19 | B1 bảng 18 số {0×10, 1×8} (`sqci` clinit 0x96b024); B6 `Hop` {−10, −10, 10, 10, 0…}; B8 `K = −1000` lúc dựng; B19 `G.a_()` ở 0xb57d68 |
| C | C1, C2, C3, C4, C5, C6, C7 | C1 động tác 0; C2 chia 2 và 3 (0xb74da4, 0xb75e0c). Ghi chú C3 của Codex (remake `Set` rồi `Advance` ngay nên vòng đầu bỏ va chạm) đúng là cách game chạy (va chạm từ đầu vòng thứ hai) |
| D | D1, D3, D4, D5, D6, D10, D12, D13 | D4 `sqee` neo 33, 95 × 62; D10 tấm 9207, động tác 0 |
| F | F1, F2, F3, F4, F8, F11 | F2 9209 ở chỉ số 0 của `sqdw.d` (0xb257e0); F3 `sub …, 5` (0x11f91e8); F4 hằng 4, 8, `+0x28` |
| G | G1, G3, G4, G5, G7 | (không có mẩu nào) |
| H | H1, H3, H6, H8, H10, H12, H14 | H12 `sqnr.a_` thoát khi `f > 0` (0x16af380); tôi kiểm thêm `sqnv.a_` (0x16c2578, ghi đè vẽ của 1006): cũng `cmp f, 0` / `b.le` ở 0x16c28a8 trước khi vẽ |
| I 1000–1008 | I1–I7, I9, I10, I13–I19, I21–I30 | I5 `sqns` neo 3; I9 `y + 30`, ±10, −25, `rand(6)`, `+25`; I10 `sqei` neo 33, 95 × 62; I14 neo 40/36, ±20; I18 −60, −50, neo 6; I26 động tác 1 khi trễ ≥ 1, `x − C/2`, `y − D`; I29 `s += 2` |
| I 2000–2008 | I31, I32, I33, I36–I39, I41, I43, I45–I48, I51–I53 | I32 bước ±28; I36 `sqnz extends sqnr`; I39 `a_(6)`/`a_(10)`, `g(−1)`; I46 ±54, `|Δ|/6` kẹp 30, chờ động tác 2; I48 trễ `15 + 2i + a(10)`; I53 36 bộ, 5, `7 + rand(10)`, động tác 3 |
| I 4000–4008, nổ phụ | I55, I56, I57, I59, I60, I61, I62, I64–I68, I70, I71 | I55 `a_(3)`; I61 hằng 10 khi 4003; I70 4000/4008 chung đích bảng nhảy, 4008 chọn 20; I71 `9201 + v`, `v` kẹp 0–2 |
| J | J1, J2, J4 | J1 9216, lên = loại, xuống = 3 |

Các ghi chú khác của Codex, đã xét:

- **I71, nổ `sqke` ở động tác 0 khi còn trễ** (Codex nghi remake ẩn sai): đúng là `sqke.a` đặt `F = true`, `b_(0)` khi trễ ≥ 1 (0x10460e8,
  `cmp w21, 0` 0x1045fbc), nhưng động tác 0 của 9201 có **0 bước** trong tệp, nên không vẽ gì; giả lập `ke.py` (tách trường `sqke.c`
  khỏi `sqfa.c` vì bộ giả lập gộp trường cùng tên): chờ ở động tác 0 rồi sang 1, 8 tick, tắt. Remake ẩn lúc chờ là đúng, I71 giữ ✅.
- **Nhánh dự phòng khi thiếu tấm** (H1: `sqns` dự phòng chia 5, `sqnt` chia 7; `sqdz` dự phòng động tác 3; `sqke` dự phòng chia 4):
  chỉ chạy khi `sqdw.a(sheet)` trả null. Remake có đủ tấm 1001099, 1004099, 9207, 9201…9203 nên không áp dụng; không tính ❌.
- **G2**: Codex nhắc remake chỉ hiện số khi `dealt ≥ 1`, không phải "luôn"; khớp binary (G1: `dam ≥ 1`). G2 vẫn ❓ vì cờ `sqmb.q`, `sqcc.U`.
- **`SkillHit.Ticks`, `Bars`, `Recoil` không được áp** (`SC:47`): thuộc H11 (nhịp thanh máu `sqll.g`) và I61 (`sqll.c(t, 10)`), vẫn ❓.
  Phần "thanh 10" của I56 cũng thuộc H11.

### ❌ mới

Codex tìm ra và đã xác nhận bằng mã: **D7** (thiếu động tác 2 của lửa giận), **D9** (lửa giận vẽ sau lưng + lớp trước 3 ảnh khung 12),
**I12** (biến thể nổ/vết chém kiếm lấy theo hệ bên dùng, remake lấy theo mã; có điều kiện). Ngoài 175 dòng: không có ❌ nào khác được
chứng minh (phần ảnh vết chém của Codex gộp vào I12).

Tổng sau bước 3: ✅ **124**, ❌ **24**, ❓ **27** (175 dòng).

### Danh sách ❌ cuối, sẵn để sửa

Đường dẫn remake theo viết tắt đầu tệp.

1. **I11, I44, I63** `SC:47–48,74` (kiếm 1003/2005/4004 chỉ `Struck(34)`) → người dùng lao, vung 2 vòng, nhảy về như đòn ăn kiếm:
   `sqef.a_4` gọi `sqmx.a(1 − bên, 34, 24, true)` (0xb8ffa0–0xb8ffac) → `sqll.a34` rẽ ở 0x11fb5d8 → `a(IZZZZZ)` 0x11fdca0/0x11fde40.
2. **H9** `BC:227–232`, `SC:41` (không có âm) → khi dùng kỹ năng phát `skill_cast_fire` (1000–1008) / `skill_cast_lightning`
   (2000–2008) / `skill_cast_ice` (4000–4008), tệp `sfx_skill_cast_*_01.wav`: `sqnj.a(sqfp.c(sqon.a))` 0x1531b24/0x1531c24, `sqfp.c` 0xc7bdf4.
3. **E4** `BS:53` (`look = null` cho bên 1) → đối thủ người chơi được dựng như bên 0 (`sqll.c6` 0x11b2afc, `sqbr`).
4. **I49** `SS:217–224` (2007 chỉ có vòng trên ô `k`) → thêm `a75(2007, Tx, e(t, T.y + T.h − 10), Tx, a79(0, …, sT), M − 15)` + `a76(sT)`,
   `M = max(10, max_i(15 + 2i + rand(10)))`, không có `k` thì trễ −5: 0x147bba0, 0x147edc8.
5. **I50** `SSS` (2007 không có phản ứng) → `sqmx.c(t, M, M − 6)`, không có `k` thì (10, 4): 0x1483964.
6. **B12** `FV:68` `SheetDivisor` 4 → **2** cho 9210 (bậc tài nguyên 2; 9210 không có trong `sqdw.d`): `sqdw.a7` 0xb246e8, `sqdw.d6` 0xb239a4.
7. **B13** `FV:195` (neo động tác tại chân) → `x = A − 53` (h = 0) / `A + C − w.C + 42` (h = 2), `y = B − D + 8`, neo 0: `sqnm.a_7` 0x1696648.
8. **D8** `FV:65` số chia 4 → **2** cho 9200: `sqdw.a7` 0xb246e8.
9. **D11** `FV:67` số chia 4 → **2** cho 9207: `sqdw.a7` 0xb246e8.
10. **D7** `BFS:80` `RageLastAction = 1` → **2** (0 → 1 → 2 → tắt): `sqec.b_` 0xb627e0, `b_(1)` 0xb630a0, `b_(2)` 0xb63318, `F = false` 0xb631e0.
11. **D9** `FV:65` (một lớp lửa giận trước nhân vật) → hoạt cảnh 9200 vẽ **trước** nhân vật trong thứ tự vẽ (nằm sau lưng): `sqec.b` 0xb6350c,
    gọi từ `sqeb.a_13` 0xb51978 trước khi vẽ nhân vật 0xb52144; thêm lớp trên nhân vật ở động tác 1 bước 3–4: khung 12 (`sqdx.a(3, 0, 0)`)
    tại (A + 5, B − 5, neo 40), (A − 1, B − 7, neo 36), (A + 2, B − 141, neo 33): `sqec.c` 0xb65ab4, gọi từ 0xb52cc8 (nghĩa `h` = 5/5/0
    của `sqdx.b`: đọc tiếp `sqdx.b12` 0xb165b8).
12. **C8** `FM:83` (`Advance` luôn quay vòng) → theo cờ lặp của động tác: động tác 4 của quái (cờ 0) dừng ở bước cuối (−1, ẩn): `sqfa.a_30` 0xc31af4.
13. **F5** `HS:32`, `FV:182` (tia đứng một khung) → bước hình tiến mỗi tick và lặp bảng 13 tick: `sqll.a_30` 0x11edf18 → `sqfa.a_30` 0xc31af4.
14. **I54** `SS:225–236` (2008 không có phản ứng) → `sqmx.a(t, 32, 22, false)` sau vòng `j`: 0x1488ea4–0x1488ea8.
15. **I69** `SS:166–172` (4007 không có phản ứng) → `sqmx.c(t, M, M − 6)`, `M = max(10, max(10 + rand(15)))`, không có `k` thì (10, 4): 0x14732f0.
16. **E3** `FV:33–75` (không có thú) → dựng `com.mh.z.sqc` khi `com.mh.z.sqq.a(…)` đúng, vẽ trong `sqeb.a_13` (0xb52254, 0xb5276c).
17. **G6** `BS:56–58` (`EffectsLayer` dưới `Skills` và đồng hồ) → chữ số `R` vẽ sau `H`, `U`, `V`: `sqmx.a40` 0x14277a4…0x1427ef8.
18. **A14, J6** `BI:21` (biểu tượng dưới `Fighters`) → vẽ sau nhân vật: `sqll.a` 0x1418984 rồi `sqop.a_` 0x141ccc8.
19. **I12** `SS:243`, `BC:230`, `SC:41` (biến thể theo mã) → `v = sqcc.h / 2` của bên dùng cho cả nổ (`k72` 0x1464d64 → 0x1465900) và vết
    chém (`j71` 0x145c998 → `new sqei(v)` 0x145d02c): truyền hệ của bên dùng vào `Skills.Cast(result, element)`.
20. **A8** `FV:50` (bóng ngoài `_node`, không phóng) → bóng vẽ trong `sqeb.a_13`, nằm trong ma trận phóng của `sqll.a11` (0x11c5d54 → lời gọi `a_` 0x11c61ec).
21. **I72** `EffectsLayer` (nổ kiếm dưới lớp `Skills`) → `U[]` vẽ sau `H`: `sqmx.a40` 0x1423e64 sau 0x14219d0.

(24 dòng: I11, I44, I63, H9, E4, I49, I50, B12, B13, D8, D11, D7, D9, C8, F5, I54, I69, E3, G6, A14, J6, I12, A8, I72.)

## Sửa (bước 4)

Ngày 01/12, trong worktree của agent, chưa commit. Đường dẫn theo viết tắt đầu tệp.

| Dòng | Sửa |
|---|---|
| I11, I44, I63 | `SkillHit.Rush` cho 1003/2005/4004; `SC.Flush` gọi `FighterView.Attack(…, 34, 0, false)` của người dùng khi hết 10 tick chờ (cờ `jr` để 0: Còn mở trong `battle-fighters.md`) |
| H9 | `SkillScript.CastSound` (`mã / 1000` = 1/2/4, giả lập `sqfp.c` thêm 999, 1009, 1999, 2009, 3999, 4009, 5000); `BC.CastSkill` phát trước khi niệm; 3 âm thêm vào `BattleArt.asset` |
| E4 | `Fighter.Look`; `BS` truyền cho bên 1 khi `!IsMob`; Dev `BattlePoses.Open(…, rival)` |
| I49, I50 | `SS` 2007: cột thân `(Tx, e(t, T.foot − 10))`, trễ `M − 15`, `a76(sT)`; phản ứng `(M, M − 6)` (không có `k`: −5 và (10, 4)) |
| I54 | `SSS.Struck` thêm `{2008, 32, 22}` |
| I69 | `SS` 4007: phản ứng `(M, M − 6)`, `M = max(10, max(10 + rand(15)))` |
| B12, D8, D11 | `BFS.Fx.SheetDivisor` = 2 cho 9200, 9207, 9210 |
| B13 | `FighterMotion.BallAt`: `(A − 53` hoặc `A + C − w + 42, B − D + 8)`, neo 0 |
| D7 | `FighterMotion.RageAt`: động tác 0 → 1 → 2 → tắt (4, 5, 2 tick) |
| D9 | `FV`: `Rage` trước `Shadow`/`Body`; `Rage Front` sau `Body`: 3 ảnh khung 12 ở động tác 1 bước 3–4, `(A + 5, B − 5, phép 5, neo 40)`, `(A − 1, B − 7, 5, 36)`, `(A + 2, B − 141, 0, 33)`; nghĩa phép 5 = đối số biến đổi của `sql.a` (giả lập `sqdx.b12`) |
| C8 | `FM.Advance` theo cờ lặp của động tác (quái); quái chết dừng ở ô cuối `−1` |
| F5 | `HS.Frame` tăng mỗi tick, kể cả lúc chờ |
| G6 | `EL.Numbers` (nút riêng) đặt sau `Clock` |
| A14, J6 | nút `Buff Icons` ngay sau `Fighters` và tia |
| I12 | `BC` truyền `Fighter.Element` của bên dùng vào `SC.Cast` |
| A8 | `FV.Place`: bóng rộng `26·k`, đỉnh `y + (J − y)·k` |
| I72 | nút `Sword Bursts` rồi `Sword Slashes` ngay sau `Skills` |
| E3 | **chưa sửa**: dòng chỉ có hàm dựng `z.sqc` và chỗ đặt `P.a(x + G.w/2, y)`; ba hàm native của `z.sqc` (vẽ, tick, đặt) chưa đọc nên không có động tác, hướng, neo. Ghi ở Còn mở của `battle-fighters.md` |

Tài liệu cũ đã sửa: `battle-skills.md` (bảng `a74` cho 2007/2008/4007, xếp hàng `sqop`, số chia 9200/9207/9210, thứ tự vẽ, kiếm, âm),
`battle-fighters.md` (bước hình tia, lửa giận, quả cầu, bóng, quái chết, đấu người, âm).

## Review Codex (bước 5)

Ngày 01/12. Codex (`gpt-6.1-terra`, `xhigh`, sandbox `workspace-write` chỉ ghi được thư mục tạm) đọc lại bản sửa bước 4 (cả cánh #14,
#18, #19, #20 của checklist 06) với diff, danh sách ❌ cuối và các điểm dựa một phần vào suy luận. Đề và kết quả:
`scratchpad/review5/prompt-04.md`, `out-04.md`. Codex cho OK 2 dòng (âm H9, cánh #14), 7 dòng WRONG/GUESS, còn lại UNPROVEN (không đưa
giá trị ngược). Tôi kiểm lại từng phát hiện bằng giả lập (`review5/emu/rot2.py`), JNI trace và r2.

| Phát hiện của Codex | Phân xử | Việc làm |
|---|---|---|
| Phản ứng mới 2007/2008/4007 và kiếm mất số thứ hai (`M − 6`, 22, 24): `SkillCaster` chỉ giữ `Count` | Đúng là bỏ `Ticks`, nhưng không phải lỗi mới: mọi `SkillHit.Ticks` đều chưa áp, thuộc H11 (nhịp thanh `sqll.g`), ❓ từ bước 3 | Không sửa; H11 vẫn ❓ |
| Cờ cú lao kiếm toàn `false` là đoán | Đúng, chưa chứng minh. Đọc thêm: `sqnc.a8` ghi cả bốn cờ ở mọi gói đòn (`a(Z)` 0x14c0c8c, `g` 0x14c1b94, `a` 0x14c2aa8, `h` 0x14c39ac, mỗi cờ 5 nhánh); `sqll.a34` xoá `e`, `f` sau đòn; jadx `sqjr` khởi `h = true`. Remake chỉ đúng khi đòn trước có `flags[2]` ∉ {2, 3, 4} | Giữ cú lao (đã chứng minh 0xb8ffa0–0xb8ffac), cờ 0 là ❓; ghi vào Còn mở của `battle-fighters.md` cùng cách chốt |
| Ngoại hình đối thủ PvP chỉ gán trong `Dev` | Đúng nhưng không phải lỗi: remake không có mã mạng, mọi chỗ dựng `Fighter` đều ở `Dev` (`OfflineBattle`, `BattlePoses`) | Không sửa; khi nối mạng phải điền `Fighter.Look` từ bản ghi đối thủ |
| Hệ dự phòng `mã / 1000` khi `Element ≤ 0` không có nguồn | Đúng, nhưng dòng này có từ trước bản sửa; game luôn có `sqcc.h`. Bản sửa chỉ truyền hệ thật vào | Không sửa; ❓ |
| Lửa giận phía trước: hướng −90 đúng, neo chưa rõ | **Sai trong remake, đã chứng minh.** Giả lập thẳng `sql.a47` (0x25886d0) với tấm 150 × 132: bảng nhảy 0x5c958f, nhánh 5 (0x2588d90) làm `x += w` và góc −90, **rồi** neo theo `w`, `h` chưa xoay (0x25891c8, 0x25892d4), gốc xoay `(0, h)`. Ví dụ `(100, 200)` neo 40 → hộp trái −32, trên 68; neo 36 → trái 118, trên 68. Remake dùng luật J2ME (neo theo hộp đã xoay): neo 40 lệch 9 px dọc, neo 36 lệch 9 px cả hai trục (ở ÷ 2) | Sửa: `FighterMotion.RageFrontTopLeft`, `FighterView.ShowRage`; test `Rage_front_turned_frame_moves_right_by_width_and_takes_the_anchor_from_the_unturned_size`; `battle-fighters.md` |
| Bóng phóng (A8): tâm và phạm vi ma trận chưa chứng minh | Trace `sqll.a11`: `translate · scale · translate` quanh `(d_() + m() × 0,5, a(l(), n()))`, các hàm này của `sqeb` gọi thẳng `sqci` (`G.d_/l/m/n`, 0xb4e8d0…0xb4f6e0); chưa giả lập ra số nên tâm dọc vẫn là giả định "đáy hộp" có từ trước | Không sửa; ❓ tâm dọc |
| H9 âm niệm | Codex OK (chia 1000 có dấu 0xc7be6c–0xc7be90, so 1/2/4 0xc7be94–0xc7bea8); khớp | Giữ |
| Cánh #14 (`b_(0)` rồi `b_(m)`) | Codex OK (`sqfa.b_` so động tác 0xc30adc–0xc30ae8, cùng động tác thì giữ `o`) | Giữ |
| Các dòng còn lại (I49, I54, I69, B12/D8/D11, B13, D7, D9 thứ tự, C8, F5, G6, A14/J6, I72, I12, cánh #18/#19/#20) | Codex UNPROVEN, không có giá trị ngược; giữ theo bằng chứng bước 1–4 | Giữ |

Ghi thêm, ngoài phạm vi bản sửa: `LegacyImages.Draw` (vết chém, mảnh sét 2000 phép 5 neo 17, `battle-skills.md`) cũng neo theo hộp đã
xoay kiểu J2ME. Nếu các mảnh đó đi qua cùng `sql.a47` thì cũng lệch như trên: ❓, cần kiểm hàm vẽ của chúng.

Khi gộp: `UiMock.Battle.cs` của hai worktree cùng thêm hằng `BattleWing` (04: `int` 130000, 06: `string "+wing=130100"`), gộp sẽ lỗi biên
dịch; đã đổi tên bên 06 thành `VsWing`.

Test EditMode (bản sao `scratchpad/unity-fix04/games`): **315/315** đạt (314 + 1 test mới). Gộp thử hai diff lên bản sạch của `ff2471d`
(`scratchpad/unity-merge`): áp sạch, **325/325** đạt.

## Xác minh hai bên (Claude + Codex REA)

Ngày 01/12. Mỗi mục đã sửa ở e4a371c được hai bên đọc lại **độc lập** từ mã native. Claude: giả lập unicorn (`scratchpad/verify0406/*.py`,
bộ `emux.py` thêm `bastore`/`baload`, `Math.round`, trường tự điền, bắt ngoại lệ), JNI trace, r2, jadx (`--show-bad-code` cho hàm dựng
`sqll`). Codex (`gpt-6.1-terra`, `xhigh`): chỉ nhận tên mục, dòng remake và địa chỉ hàm (không giá trị, không kết luận); 3 lô đầu, rồi một
lượt hỏi lại hẹp cho mục ❓/❌ (`scratchpad/verify0406/cx/b*.md`, `r*.md`, `out-*.md`). Sửa trong worktree `.claude/worktrees/verify0406`,
chưa commit; test EditMode **328/328** đạt (bản sao `scratchpad/unity-verify/games`). V… = số mục trong lô.

| Mục | Claude (giá trị, địa chỉ) | Codex (giá trị, địa chỉ) | Kết quả |
|---|---|---|---|
| V1 I11/I44/I63 kiếm lao | bên `(b + 1) % 2` (0xb8fea8–0xb8febc), `sqmx.a(t, 34, 24, true)` 0xb8ffac; `sqll.a34` với cờ true cho bên `1 − t` gọi `a(29, …)` (giả lập, 0x11fdca0/0x11fde40); trễ `c = 10` (0xb8dd20) | 34, 24, true, trễ 10 ✅; chưa giải được bên nào nhận cú lao (hỏi 2 lần) | **chỉ một bên** (Codex ❓). `Ticks` 24 không được áp lúc chạy: H11, ngoài mục |
| V2 H9 âm niệm | `sqfp.c`: 1xxx fire, 2xxx lightning, 4xxx ice, còn lại null (giả lập 0xc7bdf4, 19 mã); gọi 0x1531b24 → `sqnj.a` 0x1531c24 | cùng ánh xạ, chia 0xc7be6c–0xc7bea8, chuỗi 0xc885a0… | **PASS** |
| V3 I49 cột thân 2007 | `x = d(t, Cx)`, `y = e(t, Foot − 10)`, trễ `M − 15`; **`M = max(10, max(15 + rand))`, không cộng `2i`** (giả lập a74 với rand 7,2 / 1,9,4 / 0,0,5,0: trễ 15,17,24,21 → M 20) 0x1472a24, 0x147bba0 | sau sửa: M bắt đầu 10 (0x14719f0), so với rand + 15 (0x1472d9c–0x1472dc0), thân `M − 15` (0x147ba44) | **Đã sửa → PASS** (HEAD cộng cả `2i` vào M) |
| V4 I50 phản ứng 2007 | `c(t, M, M − 6)` 0x1483964, không ô: (10, 4) (giả lập) | cùng, 0x148380c–0x1483820 | **Đã sửa → PASS** |
| V5 I54 phản ứng 2008 | `a(t, 32, 22, false)` 0x1488ea8 (giả lập a74 + r2 0x1488d54–0x1488d6c) | cùng (lượt 2, xét giá trị dự định) | **PASS** |
| V6 I69 phản ứng 4007 | `c(t, M, M − 6)` 0x14732f0, `M = max(10, 10 + rand(15))` (giả lập: 13, 22, 17 → 22) | M bắt đầu 10 (0x146dd4c), max ở 0x146f0e0–0x146f0fc | **PASS** |
| V7 I12 biến thể kiếm | `sqcc.h / 2` của bên dùng (giả lập k72: h 1/2/4/7 → 0/1/2/3, 0x1464d64 → 0x1465900), không có dự phòng | sau sửa: chia 2 có dấu 0x14658ec, 0x145d020, không dự phòng | **Đã sửa → PASS** (HEAD dùng `mã/1000` khi hệ ≤ 0) |
| V8 E4 đối thủ PvP | hàm dựng `sqll` (jadx `--show-bad-code`, dòng 226): bên 1 dùng `c(sqcc, 1)` (0x11b2afc) trừ khi `b() && ad > 0` | cùng dòng 213/226 | **PASS** |
| V9 B12/D8/D11 số chia | `sqdw.a(9200|9207|9210, 2)` = 2, 9209/9216/9201 = 4 (giả lập 0xb246e8) | 2 cho cả ba (0xb24b44, mảng 0xb257e0) | **PASS** |
| V10 B13 quả cầu | `(A − 53, B + 8)` / `(A + C − w + 42, B + 8)`, `B` = đỉnh hộp, không đọc `D` (giả lập `sqnm.a_7`, 0x1697cbc); neo theo `E` = 0 | sau sửa: 0x1697198, 0x1697380, `B + 8` 0x1697cac, `l()` = B 0xc61d54, `E = 0` 0x1693b04 | **Đã sửa → PASS** (HEAD `B − H + 8`) |
| V11 D7 lửa giận | `l` 0 → `b_(1)`, 1 → `b_(2)`, 2 → `F = false` (giả lập `sqec.b_`, 0xb630a0/0xb63318/0xb631e0) | lượt 1 ❌ (0→2→1); lượt 2 đọc lại 0xb62adc–0xb62aec: 0→1→2→tắt ✅ | **PASS** |
| V12 D9 lớp lửa trước | thứ tự: `sqec.b` → bóng `sqcg` 0xb52144 → thú → thân `G.a_` 0xb52908 → `sqec.c` 0xb52cc8; lớp trước ở bước 3–5 (vẽ được 3–4), khung `sqdx.a(3,0,0)`; điểm 3: **`B − sqdx.b(12) − 9`** = `B − 75` ở số chia 2 (giả lập `sqec.c` với `sqdx.c` 1 → `B − 141`, 2 → `B − 75`) | thứ tự, neo, phép ✅; trừ `sqdx.b` và 9 (0xb6b620–0xb6b628), `sqdx.b` chia cho `c`, nhưng chưa tự chứng minh là cao khung ÷ 2 | **Đã sửa, chỉ một bên** (HEAD cố định −141) |
| V13 neo lớp trước (bước 5) | `sql.a47` phép 5: `x += w`, góc −90, gốc `(0, h)`, neo theo `w, h` chưa xoay; (100, 200, 75 × 66) neo 40/36/33 → hộp (34, 134)/(109, 134)/(71,5; 134) = `RageFrontTopLeft` (giả lập) | cùng ba hộp (0x2588de8, 0x25891c8, 0x25890ac–0x25890d8) | **PASS** |
| V14 C8 cờ lặp quái | `sqfa.c` lấy từ cờ của động tác khi chọn (100009: động tác 4 → c = 0); `c = 0` dừng ở bước cuối, `c = 1` quay vòng (giả lập `a_30`); `sqed.b2` đường có tấm chỉ gọi `b_(n)` (0xb6e534) | ❌: trạng thái 4 đặt `c = false` (0xb6e058…) → quay vòng | **Lệch, Claude phân xử: HEAD đúng.** Đường 0xb6e058 chỉ chạy khi quái không có tấm (`t == null`, giả lập), và `c = false` là **dừng** chứ không quay vòng |
| V15 F5 bước tia | `sqll.a_30` gọi `j[i].a_()` không điều kiện (0x11edf18); `o` tăng mỗi tick (giả lập `sqlc`) | cùng | **PASS** |
| V16 A8 bóng phóng | ma trận quanh `(d_ + m/2, đáy)`: `sql.a(y, h) = D − (y + h)`, translate/scale/translate rồi `sqeb.a_` (giả lập `sqll.a11`); bóng y = `J` = đặt − 2 (`sqeb.a_12` 0xb50a60) | cùng | **PASS** |
| V17 G6 chữ số | `a40`: … `sqcz` (đồng hồ, 15000) 0x1427070 → `R` chữ số 0x1427ef8 | cùng | **PASS** |
| V18 A14/J6 biểu tượng | `sqll.a` 0x1418984 → `sqop.a_` 0x141ccc8 | cùng | **PASS** |
| V19 I72 nổ/vết chém kiếm | `H` 0x14228ec → `U` (`sqef`) 0x1424820 → `V` (`sqei`) 0x1425ed8 | cùng | **PASS** |

Còn mở sau bước này: V1 (Codex chưa tự giải bên nhận cú lao), V12 (Codex chưa tự chứng minh `sqdx.b` = cao ÷ 2), H11 (`Ticks` chưa áp).

## REA tĩnh (03/12)

Chỉ REA tĩnh (r2, JNI trace, jadx, giả lập unicorn trên `libgdx-flashds.so` 1.1.2); không điện thoại. Giả lập ở
`captures/evidence-static-rea/sr-fighters/` (`sqo_clamp.py`, `sqcg.py`, `sqj_e.py`, `sql_a37.py`, `kreset.py`). Địa chỉ ghi ở từng dòng.

| Kết quả | Dòng |
|---|---|
| ❓ → ✅ | B9, B15, B16, D2, F6, F7, F9, H7, H11, I42; phần ❓ phụ của A5, I12, I61 |
| ❓ → ❌ → đã sửa | A9 (bóng 38 × 8, lệch 6), D12 (`boss_tiger_roar` cho tên "Bạch Hổ"), G2 (cổng chữ số), H13 (không `return` trước `_tick++`), J7 (âm biểu tượng) |
| còn ❓ | A3, A4, B18, C9, D14, E1, E2, F10, F12, G8, G9, H6 (phần server), I20, I40, J5 |

Sửa remake:

| Dòng | Sửa |
|---|---|
| A9 | `BattleFighterSpec.Shadow` (`Tier = 2`, `Shift = 4`, `Basis = 26`), `BattleGeometry.Shadow`, `FighterView.Place` |
| D12 | `BattleFighterSpec.Fx.Roar`, `FighterMotion.Roars` / `RoarsFor`, khoá `boss_tiger_roar` trong `BattleArt.asset` |
| G2 | `BattleNumbers.Shows`, `BattleController.ApplyUnits` |
| H13 | `SkillEffect.StepMore` |
| J7 | `SkillFxSpec.Icons.UpSound` / `DownSound`, `BuffIcons.Add`, hai khoá trong `BattleArt.asset` |

D7, D9 đã sửa ở bước 4 và V11/V12 nên bỏ khỏi Còn mở. Còn 14 dòng ở Còn mở (trước 30).

