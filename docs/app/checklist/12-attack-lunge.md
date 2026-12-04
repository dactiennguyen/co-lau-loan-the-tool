# Checklist 12: đòn lao tới (ăn kiếm, quái đánh, kỹ năng kiếm), game 1.1.2

Bước 1 (Claude REA), 02/12. Không sửa code. Chuẩn là binary 1.1.2 (`captures/apk-1.1.2-vc9`).

**Cách làm.** Chạy thẳng mã arm64 của game trong trình giả lập unicorn (bản vá `captures/evidence-loi/H.py`: đối số thứ 9 trở đi
trên ngăn xếp, trường private trùng tên `sqa.s/t/u`, gọi nonvirtual đúng lớp). Đối tượng được dựng bằng chính mã của game, không đặt
số tay:

- Người chơi: 6 bộ dựng `sqbr.a18/b19/c20/e22/d21/f23` chạy native (chỉ thay bộ đọc `.meta` bằng khung 168 × 162 và bậc tài nguyên
  `sqk.b()` = 2, Frida 30/11); hàm dựng Java `sqci(...)`, `sqeb(...)`, `sqa(int)` chép từng dòng jadx, mọi hàm native trong đó chạy
  native (`sqfk.j/k`, `sqfa.e`, `sqeb.b(0)`…). `sqbt.h` (số chia của hộp) = `sqk.b(sqk.b()) ? sqk.b() : 1` (`sqbr.a8` 0x83ba7c…0x83bffc),
  tức hộp nhân vật **84 × 81** (mục "i5 chưa gỡ" của battle-fighters.md đã đóng).
- Quái: hàm dựng Java `sqed(sqdx, bên, …)` với tấm thật `mobs/100009.fx.bytes` (Gà Điên), `sqdx.c` = 2 (100009 không có trong
  `sqdw.d`), `s.a(sqdx, 0)` 0xc132bc, `b(0)`, `s.e(…)`, `a_(36)` đều native. Hộp **117 × 71**, neo đáy-trái.
- Chỗ đứng: `x[6]` dựng như hàm dựng `sqll` (jadx fallback, `captures/evidence-lunge/jadxfb/sqll.java`), `sqll.o()` 0x11baf08 native
  (= 350 trên điện thoại), rồi `sqll.layout()` 0x11bb1b4 native trên khung bàn `K = (342, 93, 384, 384)` (1068 × 500):
  `q[6..11]` = (282, 252, **232** | 820, 850, **860**; y 420). Tay đôi dùng chỗ 2 và 5 → người chơi hộp **(232, 339, 84, 81)**, quái
  neo **(743, 420)** (= 860 − 117), hộp `l()` = 349 (`layout.out`).
- Mỗi tick: `a_()` của bên 0 rồi bên 1 (thứ tự `sqll.a_` 0x11e6dc0). Ra đòn bằng `sqeb.a(n, …)` 0xb3f6d4 / `sqed.a(n, …)` 0xb727c4 với
  `n` = 36 − 5 = 31 (ăn kiếm) hoặc 34 − 5 = 29 (kỹ năng kiếm) như `sqll.a34` (đã kiểm ở h57).

Remake: biên dịch nguyên `games/Assets/Games/Core/**/*.cs` của main bằng dotnet (`captures/evidence-lunge/remake/`) và chạy
`FighterMotion` cùng kịch bản, cùng thứ tự gọi (đòn trong `Flow.Tick`, rồi `Step` bên 0, bên 1). `diff_ticks.py` so từng tick: vị trí,
trạng thái, bước hình, động tác quái, quay lưng. Ảnh: `mock.sh` trên bản sao `scratchpad/unity-lunge` (cảnh `battle-attack:N`,
`battle-mobattack:N` có sẵn trong `Editor/UiMock.Battle.cs`), dải khung `strip_player.png`, `strip_mob.png`.

Tick 0 = tick đầu tiên chạy sau lời gọi ra đòn. Toạ độ: hộp người chơi là góc trên-trái; quái là neo (trái, đáy).

**Kết luận chính:** phần chuyển động (`FighterMotion`) của main khớp binary **từng tick** ở 13 kịch bản (người chơi: thường, trượt,
nặng, nộ, vết chém, đỡ, kiếm kỹ năng; quái: thường, trượt, nộ, đỡ; chồng đòn của quái), 0 chỗ lệch về vị trí, trạng thái, bước hình.
Lao tới thật sự chỉ mất **2 tick (80 ms)**, không có đoạn "chạy" dài; dáng đứng tại chỗ đối thủ là động tác 1 lặp. Những chỗ khác là
âm thanh, rung màn khi đòn nặng, và dáng khi bị chồng đòn lúc đang về.

## A. Người chơi ăn kiếm (sqeb, n = 31, Gà Điên bên phải)

| Mục | Game (giá trị, địa chỉ, cách đo) | Remake (giá trị, file:line) | |
|---|---|---|---|
| A1 Đích lao | `f = đối.x + đối.w/2 − G.w` = 743 + 58 − 84 = **717**; `L = đối.l() + đối.n() − G.h` = 349 + 71 − 81 = **339** (không đổi độ cao với Gà Điên). `sqeb.a1` 0xb3f6d4, giả lập `player_plain.out` | `_targetX = mid − W` = 717, `_targetY = target.Y` (đáy 420 ↔ đỉnh 339) `FighterMotion.cs:160-161` | ✅ |
| A2 Tốc độ lao | `e = max(5, \|717 − 232\|/2)` = **242**/tick, `M = 0`; `sqfk.b` 0xc63974 | `Speed(...)`, `PlayerMinSpeed` 5 `FighterMotion.cs:164-165`, `BattleFighterSpec.cs:8-9` | ✅ |
| A3 Pha lao (trạng thái 2, **hàng 1** `sqeb.u`, bảng 18 bước) | x: lời gọi 232 → **T0 474, T1 716, T2 717** (tới nơi, vào trạng thái 1 ngay tick đó). Hiện bước 1, 2 (đều khung 0) ở T0, T1. Âm `atk_dash` ngay lúc gọi (`sqa.a()` 0x6d4d2c). `sqll.c` truyền (a, c, b, e, d, f) vào hàm dựng `sqeb` (0x11b9c88, 0x11b9ca0), xem Phân xử §1 | T0 474, T1 716, T2 717; `LungeMotion = 1`, `Lunge` 18 bước `BattleFighterSpec.cs:18,20` (bước 4) | ✅ |
| A4 Pha vung (trạng thái 1, **hàng 2** `sqeb.t`, bảng `sqci.b` 9 bước `{0,0,1,1,2,2,3,3,3}`, **lặp**) | T2 hiện bước 1; vòng 1 T2…T10, các vòng sau mỗi 9 tick. `g = max(31, 11)` giảm mỗi tick, = 0 ở T30 | `SwingMotion = 2`, `Swing` 9 bước `BattleFighterSpec.cs:18-19`; lặp nhờ `Advance` (bước 4) | ✅ |
| A5 Lúc trúng | khi bước trước tick = 3 (= 9 − 6): **T5, T14, T23, T32** (hiện bước 4 = khung 2). Gọi `c()` (âm) rồi `a.a(j, l)` cho đối thủ; Gà Điên vào động tác 3 (8 tick) mỗi lần | `ImpactFromEnd` 6 giữ nguyên, `Impact()` `FighterMotion.cs`; test `hits_on_step_three` `{5, 14, 23, 32}` (bước 4) | ✅ |
| A6 Âm lúc trúng | `atk_hit` ở **cả 4 lần** (T5, T14, T23, T32): `sqa.c()` chỉ phát khi `s` sai, và `s` được xoá mỗi khi vung quay vòng (A7). Thứ tự `sqfp.a(j, l, k)` 0xc7cc48: trượt > đỡ > nặng > thường (`fix/f_hit_guard.out`, 16 tổ hợp) | `SwingStart()` xoá `_sounded` mỗi vòng `FighterMotion.cs` (bước 4); `diff_remakefix.out` 0 lệch âm | ✅ |
| A7 Âm vung `atk_swing` | `sqa.b()` 0x6d5314 (`s = false`, `t = 0`, phát `atk_swing`) khi tới nơi (trước `b(1)`) và khi `sqa.a(int)` 0x6d58fc thấy `sqfp.c(t, n)` 0xc7dccc = **`n < t`**; luôn `t = n`. Kết quả: **T2, T11, T20, T29** (`fix/f_heavy_trace.py`, `game_pl_31_00000.out`) | `SwingStart()` lúc tới nơi, `SwingStep()` mỗi tick ở `Swing` (`Tick < _lastStep`); `Fx.Swing = "atk_swing"`; `BattleArt.asset` thêm `atk_swing` → `sfx_atk_swing_01.wav` (guid 4017a1a0…) (bước 4) | ✅ |
| A8 Bắt đầu về | hết vòng (bước 17) và `g == 0` ở **T36** → T37: `g = −1`, `f = d` = 232, `e = \|232 − 717\|/2` = **242**, `c = false`, `b(5)` → hình `v` = động tác 9 (bảng `sqci.f` 5 số 0). T37 chưa dời | `GoHome()` `FighterMotion.cs:289-305`, `BackMotion` 9 `BattleFighterSpec.cs:18` | ✅ |
| A9 Nhảy về | T38 (475, **329**), T39 (233, 329), T40 (232, 339) đứng (`H = {−10, −10, …}`, `G.g(d, e)` kẹp ở đích). Không quay mặt (lật `h` = 2 giữ nguyên qua mọi `b(n)`) | `Hop`, `MoveX` `FighterMotion.cs:268-272`, `BattleFighterSpec.cs:12` | ✅ |
| A10 Tổng thời gian | lao 2 tick, vung 4 vòng 9 tick (T2…T36), về 3 tick, **đứng yên từ T40** (1,6 s) | như game, kể cả hàng hình (`fix/diff_remakefix.out` 0 lệch) | ✅ |
| A11 Thứ tự vẽ | `sqll.a_27`: bên phải nằm trên khi `a[1].e()` ∈ {1, 2, 5}, không thì bên trái nằm trên; nhân vật vẽ sau bàn cờ (`sqmx.a40`) nên lướt qua bàn | `BattleStage.cs:152-153`; ảnh `strip_player.png` T0, T38 vẽ đè lên bàn | ✅ |
| A12 Vị trí hiện trên ảnh mock | (cùng số A3, A9) | `strip_player.png`: T0 giữa bàn, T1 sát quái, T38/T39 nảy lên 10, T40 về chỗ | ✅ |

## B. Biến thể theo cờ (người chơi ra đòn)

| Mục | Game | Remake | |
|---|---|---|---|
| B1 Trượt (`j`) | âm `atk_miss` ở T14, T32; Gà Điên né **mỗi lần trúng** (không đổi động tác): x 743 → 750 → 755 → 758 (bước 7, 5, 3) rồi 751, 744, 743 (bước 7); chữ "Xí Hụt" tại (801, 369) mỗi lần (`player_miss.out`) | diff 0; `Hit(miss)` `FighterMotion.cs:186-197`, `StepMob` `:330-343` | ✅ |
| B2 Nặng (`k`) | âm `atk_hit_heavy` chỉ ở **lần trúng đầu** (T5); `k = false` sau **mỗi** lần trúng (`fix/f_heavy_trace.out`: `SET k = 0` ở T5 và T14), T14, T23, T32 là `atk_hit` | `_heavy = false` sau mỗi `Impact()` | ✅ |
| B3 Nặng: rung | `sqla.b().a(20)` → `sqaf.g(20)` (q = 20), `sqaf.j_` mỗi tick `q−−`, độ lệch `(sqnf.c[q%5], sqnf.d[q%5])` khi q > 0; `sqla.k()` 0x10d93fc dời **camera** của cả khung hình `(−k, +l)` → hình dời (+k, +l) trong toạ độ game. Rung máy `sqdb.a()` khi `crit_vibrate` = "on" (xem ❓1 đã đóng ở Sửa (bước 4)) | `ScreenShake` (Core), `BattleStage.Step` dời nút `Stage`; hook `BattleStage.Vibrate` (bước 4) | ✅ |
| B4 Nộ đầy (`f`) | lửa giận `h()` + `i = 13`, `h = 2`; lao ở **T12** (âm `atk_dash`), tới T14 (`atk_swing` T14, T23), `g` vẫn đếm từ lúc gọi nên trúng **T17, T26**, về T31, đứng T34 | `fix/diff_remakefix.out` rage 0 lệch (vị trí, hàng, âm); `Delay` 13, `_pending` | ✅ |
| B5 Vết chém (`flags[2]` = 3) | như B4 (vết chém `sqee` thay cho lửa giận, `sqa.i()`); chỉ `sqeb`, `sqed` bỏ qua | diff 0; `slash && !IsMob` `FighterMotion.cs:171` | ✅ |
| B6 Đỡ (`l`) | âm `atk_block` T14, T32; đối thủ là quái: không có nhánh đỡ, quái vẫn vào động tác 3 | diff 0; `block && !IsMob` `FighterMotion.cs:199` | ✅ |

## C. Quái ra đòn (Gà Điên sqed, n = 31)

| Mục | Game | Remake | |
|---|---|---|---|
| C1 Đích, tốc độ | `f = đối.x + đối.w/2 − w(10)` = 232 + 42 − 10 = **264**; `e = \|264 − 743\|/2` = **239** (không có mức tối thiểu); `K = đáy đối` = 420, `J = 0` | `MobReach` 10, `Speed` `FighterMotion.cs:153-156` | ✅ |
| C2 Lao | động tác 2 (1 khung): T0 504, T1 265, **T2 264** tới nơi → động tác 1. Âm `atk_dash` lúc gọi | diff 0 | ✅ |
| C3 Trúng | ở **đầu mỗi vòng sau vòng đầu** (`s.t() == 0`, `sqed.p16` 0xb84954): **T10, T18, T26**; người chơi vào trạng thái 3 (động tác 7, 9 tick), đặt lại mỗi lần, đứng lại T35 | diff 0; `Tick == 0` `FighterMotion.cs:312` | ✅ |
| C4 Âm | `atk_swing` ở T2, T10, T18, T26 (mỗi lần quay vòng 8 tick); `atk_hit` ở **T10, T18, T26**, sau `atk_swing` cùng tick | như game (`SwingStep()` trước `Impact()` trong `StepMob`); test `The_mob_plays_atk_swing_before_the_hit_sound…` (bước 4) | ✅ |
| C5 Về | T33 quay lưng (`s.e(2)`), động tác 2; T34 503, T35 742, **T36 743** quay mặt lại, đứng | diff 0; `FacingAway` `FighterMotion.cs:297, 323`; lật `FighterView.cs:182` | ✅ |
| C6 Biến thể | trượt: người chơi lùi né **một lần** mỗi đòn (`K == −1000`); nộ: lao T12; đỡ: khiên + "Đỡ đòn" mỗi lần trúng | diff 0 (`mob_miss/rage/block.out` ↔ `remake_mob*.out`) | ✅ |

## D. Chồng đòn (đòn mới tới khi đòn cũ chưa xong)

| Mục | Game | Remake | |
|---|---|---|---|
| D1 Người chơi, đang vung (T12) | không rảnh nên **không** lao lại, không âm `atk_dash`, không `atk_swing` thêm; chỉ đặt lại `f, L`, `g = 31`, `c = true` → vòng vung kéo dài: trúng T5, T14, T23, T32, **T41**, về T46, đứng T49 (`ov_31_12`) | `fix/diff_remakefix.out` overlap12 0 lệch (vị trí, hàng, âm) | ✅ |
| D2 Người chơi, đang về (T38, trạng thái 5) | đòn mới **bị nuốt**, hình vẫn hàng 9, đứng T40 (`ov_31_38`) | `PlayerMotion`: `F.Back => BackMotion` luôn, chỉ `Lunge`/`Dodge` theo `forward` (bước 4); overlap38 0 lệch | ✅ |
| D3 Quái, đang vung (T12) | `sqed.a10` không kiểm tra rảnh: phát lại `atk_dash`, `b(2)`, tới nơi ngay trong tick → động tác 1 từ bước 1; trúng T20, T28, T36; về T43–T45 | như game (`remake_moboverlap12.out`) | ✅ |

## E. Kỹ năng kiếm (1003, 2005, 4004)

| Mục | Game | Remake | |
|---|---|---|---|
| E1 Lúc lao | `sqef` dựng cùng tick dùng kỹ năng, `c = 10`; tick thứ 10 `sqmx.a(1 − bên, 34, 24, true)` 0xb8ffac → người dùng `a(29, jr…)`; `sqef` chạy trong `sqmx.A` trước `sqll.a_`, nên lao ngay tick đó | `SkillScript.cs:257` (34, 24, chờ 10, rush), `SkillCaster.cs:85-86`; `Skills.Step` trước người `BattleStage.cs:149-150` | ✅ |
| E2 Chuyển động | n = 29: lao T0–T2, trúng **T5, T14, T23**, `atk_swing` T2, T11, T20, tick 28 bắt đầu về, nảy T29–T30, **đứng T31** (`game_pl_29_00000.out`) | `fix/diff_remakefix.out` sword 0 lệch; test `The_sword_skill_rush_of_29…` (bước 4) | ✅ |
| E3 Cờ đòn | `sqll.a34` truyền `jr.a, jr.e, jr.f, jr.g, jr.h` còn lại từ gói trước | luôn cờ 0, `rage = false` `SkillCaster.cs:86` | ❓4 |

## F. Đã sửa so với tài liệu cũ

- battle-fighters.md, bảng "Dòng thời gian", dòng T0–T1 ghi y 339 → 304 → 269: **sai**. `sqed.l()` = `s.B − D` = 349 (đỉnh hộp), nên
  `L = 349 + 71 − 81 = 339`, người chơi không lên xuống khi lao vào Gà Điên (giả lập `player_plain.out`).
- "Va chạm vòng 2 (không phát âm lại)": **sai**, vòng 2 phát lại `atk_hit` (A6); thêm `atk_swing` mỗi vòng (A7).

## ❌ Cần sửa (chính xác)

1. **Âm vung `atk_swing`** (A7, C4): trong `FighterMotion.StepPlayer` / `StepMob` ở trạng thái `Swing`, nhớ bước trước (`_lastStep`,
   đặt 0 khi `Dash()`/vào trạng thái như `sqa.b()`), mỗi tick nếu `Tick < _lastStep` hoặc vừa vào `Swing` thì phát `atk_swing` và xoá
   `_sounded`; luôn `_lastStep = Tick`. Thêm tên `Swing = "atk_swing"` vào `BattleFighterSpec.Fx`. Đúng tick: người chơi
   T2, T20, T38…; quái T2, T10, T18, T26.
2. **Âm trúng mỗi vòng** (A6, C4): hệ quả của 1 — xoá `_sounded` mỗi lần quay vòng thì `Impact()` phát lại ở T32 (người chơi) và
   T18, T26 (quái).
3. **Rung màn khi đòn nặng** (B3): lúc `Impact()` có `_heavy`, đặt bộ đếm 20; mỗi tick sau đó giảm 1 rồi lệch theo bảng
   `shake.out` (q = 19 … 0): x = 0, 0, 0, 7, −7, 0, 0, 0, 7, −7, 0, 0, 0, 7, −7, 0, 0, 0, 7, 0; y = 0, −7, 7, 0, 0, 0, −7, 7, 0, 0, 0, −7,
   7, 0, 0, 0, −7, 7, 0, 0 (đơn vị sân khấu 1068 × 500). Áp vào lớp nào: chờ ❓1. Thêm rung máy theo cài đặt `crit_vibrate` (`sqlr.m()`).
4. **Dáng khi bị chồng đòn lúc đang về** (D2): `PlayerMotion` phải giữ động tác 9 khi `State == Back`, bất kể `_forward`
   (game chọn hình lúc `b(5)` và không đổi khi `c` đổi). Sửa `FighterMotion.cs:68`: `F.Back => F.Player.BackMotion`, chỉ `Lunge`/`Dodge`
   theo `forward`; hoặc trong `Attack` không đặt `_forward = true` khi `State == Back`. Cả hai cho cùng vị trí như hiện nay.

## ❓ Còn mở

1. ~~**Ai đọc `sqaf.r/s`**~~ (đã đóng ở [Sửa (bước 4)](#sửa-bước-4): `sqla.k()` dời camera của cả khung hình) (độ lệch rung): chỉ `sqaf.k()`/`l()` (0x77d894, 0x77dbbc) trả về; không thấy trong `sqla.render`, `sqla.a28`,
   `sqmx.a40`, các hàm `com.f.sqa`. Cần tìm chỗ gọi `k()I`/`l()I` của `com.mh.sqaf` để biết rung cả màn hay chỉ lớp trận.
2. **Mỗi đoạn hay mỗi đợt**: tài liệu ghi `sqnc.a10` gọi `sqmx.a56` **cho mỗi đoạn** kiếm (một đợt có thể có 2 đoạn → 2 lần
   `sqmx.a(…, 36, 26, true)` cùng tick: thêm tối đa 15 tia, bộ đếm `sqll.e/f` khác); remake gọi một lần mỗi `Wave`
   (`BattleController.cs:105-109`). Chưa giả lập lại `a56` với bàn có 2 đoạn kiếm.
3. **Tick của game trên máy**: mọi số ở đây tính theo một lần `sqll.a_` mỗi tick 40 ms (`com.mh.sqes`, tài liệu cũ). Chưa đo lại bằng
   Frida trong trận thật; nếu người chơi thấy game "chạy tới chậm hơn" thì đây là chỗ cần đo (hook `sqeb.a_()` 0xb53794, đếm lần/giây).
4. **Cờ `jr` khi kỹ năng kiếm cho lao** (E3): như mục Còn mở của battle-fighters.md. 03/12 quét người ghi: `sqjr.a/g/h` chỉ do
   `sqnc.a8` (0x14c002c, mỗi cờ 5 nhánh); `e` do `sqjr.a(Z)` 0x10250bc, `sqll.a_` 0x11eebd4, `sqll.a34` 0x11fe1fc; `f` do `sqll.a34`
   0x11fe544, `sqmx.k` 0x1460f68 (= 0 lúc niệm kiếm), `sqnc.a8` 0x14c4b54, `sqnc.d` 0x14c9178. Cú lao kiếm dùng trượt/chém/đỡ của gói
   `a8` cuối và `f = false`; còn phải biết `sqjr` là một đối tượng chung hay mỗi bên trước khi sửa `SkillCaster.cs:86`.
5. **Thứ tự trong một tick** giữa máy trạng thái `sqnc` (gọi `a56` → ra đòn) và `sqmx.A` (người chạy): nếu `sqnc` chạy sau `sqll.a_` thì
   cả đòn ăn kiếm trong game trễ 1 tick so với remake (`Flow.Tick` trước `_view.Step`, `BattleController.cs:71-75`). Không thấy được bằng
   mắt (40 ms).
6. **Hộp quái đổi theo động tác** (Sơn Tặc 83 × 80 → 129 × 90 khi vung): đích `f = đối.x + đối.w/2 − 84` của người chơi dùng `m()`
   lúc gọi; remake luôn dùng hộp đứng. Chỉ chạy Gà Điên (hộp mọi động tác như nhau).

## Bằng chứng (`captures/evidence-lunge/`)

| Tệp | Nội dung |
|---|---|
| `L.py` | harness: dựng người/quái/chỗ đứng bằng mã game, chạy tick |
| `t_clinit.py`, `t_b19.py`, `t_build.py`, `t_layout.py` → `layout.out` | bảng tick `sqci`, bộ dựng `sqbr.b19`, hộp 84 × 81 / 117 × 71, `layout()` |
| `s_player.py` → `player_{plain,miss,heavy,rage,slash,block,sword29}.out` | người chơi ra đòn, từng tick, âm, chữ |
| `s_mob.py` → `mob_{plain,miss,rage,block}.out` | quái ra đòn |
| `s_overlap.py` → `overlap_player_T{12,20,36,38}.out`, `overlap_mob_T{12,34}.out` | chồng đòn |
| `t_shake.py` → `shake.out`; `t_swing.py` | rung màn; chỗ phát `atk_swing` |
| `remake/` (`Program.cs`, `Remake.csproj`) → `remake_*.out`; `diff_ticks.py` | remake chạy bằng dotnet, so từng tick |
| `mock/*.png`, `strip.py` → `strip_player.png`, `strip_mob.png` | ảnh mock remake theo tick |
| `jni/` | trace JNI: `sqll.layout8`, `sqll.c6`, `sqbr.*`, `sqfa.a19/a20`, `sqla.a11`, `sqaf.*` |

## Phân xử Claude / Opus

Phân xử 02/12, không sửa code. Chuẩn: binary 1.1.2 (`libgdx-flashds.so`) chạy trong trình giả lập (hàm gọi native truyền đối số
thứ 9 trở đi trên ngăn xếp: `captures/evidence-loi/H.py`; chiều native → JNI thì `emu.read_args` đọc ngăn xếp đúng AAPCS64).
Bằng chứng ở `captures/evidence-lunge/settle/`.

**Kết luận: Opus đúng về hàng hình và bảng bước; bên Claude sai ở bộ dựng người chơi.** Người chơi ăn kiếm vung bằng **hàng 2,
bảng 9 bước `[0,0,1,1,2,2,3,3,3]`**, lao tới và lúc né quay về bằng **hàng 1, bảng 18 bước**. Với n = 31 có **4 lần trúng
(T5, T14, T23, T32)**, không phải 2. Tick về (T37) và tick đứng (T40) thì hai bên giống nhau, vì `g` quyết định lúc về chứ không
phải độ dài bảng. Remake đang đảo hai hàng này.

### 1. `sqeb.b(int)` 0xb499a4 và bảng tĩnh `sqci`

Chạy `b(k)` trên người chơi do `sqll.c` thật dựng ra, với `sqa.c` = 0 rồi = 1 (`o_b_int.py`, `o_b_int_c1.py` → `.out`).
`b(k)` đặt `r = k`, `i = 0`, chọn sqci rồi gán vào `G`, gọi `G.b()` và chép vị trí cũ sang:

| `b(k)` | trạng thái | trường | hàng (`sqci.G`, đối số i2 của hàm dựng) | bảng `m[0]` (bảng tĩnh `sqci`, clinit 0x96add8) |
|---|---|---|---|---|
| 0 | đứng | `s` | 0 | 18 bước `[0×10, 1×8]` |
| 1 | vung | `t` | **2** | **9 bước `[0,0,1,1,2,2,3,3,3]`** |
| 2 | lao | `c ? u : v` | **1** (c = 1 khi ra đòn) | **18 bước `[0,0,0,1,1,1,…,5,5,5]`** |
| 3 | bị đánh | `w` | 7 | 9 số 0 |
| 4 | ngã | `x` | 8 | `[0]` |
| 5 | về | `c ? u : v` | 9 (`GoHome` xoá `c` trước khi gọi `b(5)`) | 5 số 0 |
| 6 | niệm chú | `y` (sqnm) | 6 | 7 số 0 |
| 7 | né | `c ? u : v` | 9 lúc lùi (`c` = 0), **1 lúc quay về** (`c` = 1) | 5 số 0 / 18 bước |

Bộ dựng `sqbr.a/b/c/e/d/f` cho hàng 0/1/2/7/9/8 và bảng như trên ở **cả hai** harness (`c_build.py`, `o_build.py`). Hai bên giống
nhau ở bảng tĩnh, ở bộ dựng, ở bàn và ở chỗ đứng. Hai bên chỉ khác nhau ở bước truyền các sqci vào hàm dựng `sqeb`.

`g` và số vòng: `sqeb.a` 0xb3f6d4 đặt `g = max(n, 11)` (n = 5 → `g` = 11). Mỗi tick giảm 1, không xuống dưới 0. Ở tick mà bước vung
đang đứng ở ô cuối (o = 8): nếu `g == 0` thì về (`c = 0`, `g = −1`, `b(5)`), không thì quay vòng. Trúng khi bước trước tick = 3
(= 9 − 6), tức tick thứ 4 của mỗi vòng. Số vòng vung = 1 nếu n ≤ 11, ngược lại = 1 + ⌈(n − 11)/9⌉. Đã chạy thật với n = 5, 11, 12, 29, 31
(`game_pl_*`). Trúng ở T5 + 9k, về ở T(1 + 9·số vòng), đứng 3 tick sau đó.

### 2. Vì sao hai harness khác nhau

| Giả thuyết | Kết quả |
|---|---|
| Trạng thái clinit khác nhau | **Không.** Cả hai chạy clinit `sqci` 0x96add8, bảng giống hệt nhau |
| Đầu vào khác nhau (n, cờ, bàn, chỗ đứng) | **Không.** Cùng (232, 339) / 743, cùng `e` = 242 |
| Bản vá giả lập (đối số 9+ trên ngăn xếp) | **Không.** `sqeb.a(n, 5 cờ)` chỉ cần 8 thanh ghi; lời gọi hàm dựng `sqeb` 11 đối số trong `sqll.c` là JNI variadic, base emu đọc phần ngăn xếp đúng (`o_ctor_raw.py`) |
| **Bộ dựng người chơi khác nhau** | **Có. Đây là nguyên nhân duy nhất.** `L.player()` không chạy `sqll.c` mà chép lại bằng Python, rồi truyền kết quả các bộ dựng vào hàm dựng jadx `sqeb(...)` **theo thứ tự gọi** (a, b, c, e, d, f). `sqll.c` thật truyền **(a, c, b, e, d, f)** |

Bằng chứng (`o_slots.py` → `o_slots.out`, `sqll_c_args.dis`, `sqll_c_ctorcall.dis`):
- Kết quả bộ dựng ghi vào biến cục bộ theo thứ tự gọi: `[sp+0x78]` ← a (hàng 0) tại pc 0x11b3e04, `[sp+0x70]` ← **b (hàng 1)** tại
  0x11b4840, `[sp+0x68]` ← **c (hàng 2)** tại 0x11b5278, `[sp+0x60]` ← e, `[sp+0x58]` ← d, `[sp+0x50]` ← f, `[sp+0x48]` ← sqnm.
- Lúc nạp đối số: 0x11b9c74 `[x29−0x60]` ← `[sp+0x78]`; **0x11b9c88 `ldr x8,[sp,#0x68]` → `[x29−0x68]`** (đối số 2 = `t`);
  **0x11b9ca0 `ldr x8,[sp,#0x70]` → `[x29−0x70]`** (đối số 3 = `u`); 0x11b9cb8 `[sp+0x60]` → đối số 4 (`w`), …
- 0x11ba428 `ldp x6, x5, [x29,#-0x68]`, 0x11ba42c `ldp x8, x7, [x29,#-0x78]`, rồi 0x11ba460
  `CallNonvirtualVoidMethod(obj, cls, <init>, x4 = bên, x5 = s, x6 = t, x7 = u, ngăn xếp: w, v, x, y, N, i3, j2)`.
  Lúc gọi, thanh ghi đọc được là x5 = hàng 0, **x6 = hàng 2, x7 = hàng 1**.

Kiểm chéo (`c_fixed.py`, `cmp.py` → `cmp.out`): giữ nguyên `L.py` của bên Claude, chỉ đổi `t ← c20`, `u ← b19`. Kết quả trùng
`blind/sim.py` của Opus **0 chỗ lệch / 45 tick** với cả n = 31 và n = 29 (trạng thái, hàng, bước, x, y, g, âm trúng). Cờ boolean
của bộ dựng (game truyền 1, `L.py` truyền 0) không đổi gì (`claude_orig_z1_n31.out`).

Vì sao "khớp từng tick" trước đây không lộ ra chỗ sai: bảng của remake được suy từ cùng phép gán sai đó, nên trạng thái và bước vẫn
trùng. Còn `diff_ticks.py` không so **hàng hình** (`mot`). `diff_fixed.py` có so hàng: main lệch 42–163 chỗ ở mỗi kịch bản người chơi
đánh, 6 chỗ ở kịch bản quái đánh trượt (đoạn né quay về), 0 chỗ ở quái đánh thường (`diff_remake_main.out`).

### 3. Dòng thời gian đúng: người chơi ăn kiếm, n = 31 (`game_pl_31_00000.out`)

Hộp góc trên-trái; Gà Điên neo (743, 420); T−1 = lời gọi `sqeb.a(31, …)`, phát `atk_dash`.

| Tick | Trạng thái `r` | Hàng | Bước `o` → khung | x, y | Sự kiện |
|---|---|---|---|---|---|
| T0 | 2 lao | 1 | 1 → 0 | 474, 339 | (âm `atk_dash` từ lời gọi) |
| T1 | 2 lao | 1 | 2 → 0 | 716, 339 | |
| T2 | 1 vung | 2 | 1 → 0 | 717, 339 | tới nơi, vào vung ngay trong tick; `atk_swing` |
| T3 / T4 | 1 | 2 | 2 → 1 / 3 → 1 | 717, 339 | |
| **T5** | 1 | 2 | 4 → 2 | 717, 339 | **trúng 1**: `atk_hit`, Gà Điên động tác 3 |
| T6…T9 | 1 | 2 | 5 → 2, 6…8 → 3 | 717, 339 | |
| T10 | 1 | 2 | 0 → 0 | | quay vòng (g = 20) |
| T11 | 1 | 2 | 1 | | `atk_swing` |
| **T14** | 1 | 2 | 4 → 2 | | **trúng 2**, `atk_hit` |
| T20 | | | | | `atk_swing` |
| **T23** | | | | | **trúng 3**, `atk_hit` |
| T29 | | | | | `atk_swing` (g = 1); g = 0 ở T30 |
| **T32** | | | | | **trúng 4**, `atk_hit` |
| T36 | 1 | 2 | 8 → 3 | 717, 339 | ô cuối, g = 0 |
| **T37** | 5 về | 9 | 1 → 0 | 717, 339 | bắt đầu về: g = −1, c = 0, e = 242 |
| T38 | 5 | 9 | 2 | 475, 329 | nảy −10 |
| T39 | 5 | 9 | 3 | 233, 329 | |
| **T40** | 0 đứng | 0 | 1 | 232, 339 | đứng yên |

**n = 29** (kỹ năng kiếm, `game_pl_29_00000.out`): giống tới T27, nhưng T28 (ô cuối, g = 0) là **bắt đầu về**. Có 3 lần trúng
(T5, T14, T23), `atk_swing` ở T2, T11, T20; nảy T29 (475, 329), T30 (233, 329), **đứng T31**. Mục E2 cũ ("giống hệt n = 31") sai.

Biến thể (`summary.out`, n = 31):
- Trượt: Gà Điên né ở mỗi lần T5, T14, T23, T32 (743 → 750 …), âm `atk_miss`.
- Nặng: `atk_hit_heavy` + `sqla.a(20)` (rung) chỉ ở T5; T14, T23, T32 là `atk_hit`.
- Đỡ: `atk_block` ở 4 lần.
- Nộ hoặc vết chém: lao ở T12 (`atk_dash`), vung từ T14, trúng **T17, T26**, `atk_swing` T14, T23, về T31, đứng T34.
- Chồng đòn T12 (`ov_31_12`): `g` đặt lại 31 nên trúng T5, T14, T23, T32, **T41**, về T46, đứng T49.
- Chồng đòn T38 (đang về, `ov_31_38`): đòn bị nuốt, hình vẫn hàng 9, đứng T40.
- Quái đánh (`mob_31_*`): như mục C cũ (trúng T10, T18, T26; `atk_swing` T2, T10, T18, T26). Không bị ảnh hưởng.

### 4. Né rồi quay về (người chơi bị đánh trượt, `game_mob_31_10000.out`, `opus_mob_miss_n31.out`)

`b(7)` với `c` = 0: **hàng 9**, lùi T10 232 → T11 227 → T12 224 → T13 223. Tới nơi thì `c = 1`, gọi lại `b(7)` → **hàng 1**
(trường `u`, bảng 18 bước), quay về T14 222 → T15 227 → T16 đứng 232. Lặp lại ở T18 và T26. Remake (main) vẽ đoạn quay về bằng
hàng 2 (`FighterMotion.cs:68`, `LungeMotion` = 2): sai. Đúng là hàng 1.

### 5. `crit_vibrate`

Chỗ đọc là `sqlr.m()` 0x12a983c (`o_crit_vibrate2.py` → `crit_vibrate.out`): nếu `K` (Boolean cache) null thì
`sqlr.i("crit_vibrate")` 0x12b0198 → `com.c.sqf.a(key)` 0x23c505c → `sqf.b(key)` 0x23c7298 → `sqf.a.child("crit_vibrate").exists()`.
Không có tệp thì trả **null**. Sau đó `sqlr.g(null)` 0x12af814 = `"on".equals(null)` = **false**, rồi `K = Boolean.FALSE`.
Vậy **chưa đặt = tắt**. Opus đúng; remake `HudPrefs.cs:74` mặc định `"on"` là sai. (Không quét hết các chỗ ghi `crit_vibrate`
lúc chạy lần đầu; trong đường đọc không có giá trị mặc định nào.)

### 6. Rung màn

Hai bên **không mâu thuẫn**: `shake.out` (giá trị `sqnf.a/b(q)` của bên Claude) và chuỗi của Opus là cùng một dữ liệu. Đo theo tick
bằng `sqaf.g(20)` 0x77d58c rồi `sqaf.j_()` 0x75b420 mỗi tick, đọc `k()` 0x77d894 / `l()` 0x77dbbc (`c_shake_tick.py`):

- tick 1…19 sau lúc trúng (q = 19…1): (0,0), (0,−7), (0,7), (7,0), (−7,0), lặp 4 lần, lần cuối dừng ở (7,0) khi q = 1;
- tick 20 (q = 0): (0,0) và giữ nguyên.

(`j_` ném NPE ở đoạn sau phần rung, vì giả lập thiếu đối tượng màn hình; q/r/s đã cập nhật trước đó.) Lớp nào cộng độ lệch này vẫn
là ❓1 ở trên.

### 7. Remake vá thử (bản sao trong scratchpad, không sửa repo)

Áp mục 1 và 2 của danh sách dưới vào bản sao `Core/`, rồi chạy `remake/Program.cs` (`remake_fix_motion.diff`, `remakefix_*.out`).
`diff_fixed.py remakefix_` → **0 chỗ lệch** (x, y, trạng thái, bước, **hàng**, quái) ở cả 11 kịch bản: thường, trượt, nặng, nộ, vết
chém, đỡ, kiếm n = 29, quái thường, quái trượt, chồng đòn T12, T38 (`diff_remakefix.out`). Chỉ còn lệch ở âm thanh (mục 3, 4).

### Cần sửa (remake)

1. **Đổi hàng và bảng của người chơi** (`Core/Battle/Presentation/BattleFighterSpec.cs:18-20`): `SwingMotion = 2`, `LungeMotion = 1`;
   `Swing = { 0, 0, 1, 1, 2, 2, 3, 3, 3 }`, `Lunge = { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 }`.
   Giữ `ImpactFromEnd = 6` (9 − 6 = 3 → trúng T5). Đoạn né quay về tự sang hàng 1 vì đi qua `LungeMotion`.
2. **Trạng thái về luôn vẽ hàng 9** (`Core/Battle/Presentation/FighterMotion.cs:68`): tách `F.Back => F.Player.BackMotion`, chỉ
   `F.Lunge or F.Dodge` đi theo `forward` (mục D2 cũ).
3. **Âm `atk_swing` mỗi lần vung quay vòng**: thêm `Fx.Swing = "atk_swing"`. Mỗi tick ở `Swing`, phát âm này nếu bước vừa đi lùi
   (`Tick < bước trước`) hoặc vừa vào `Swing`, đồng thời xoá `_sounded`. Người chơi n = 31: T2, T11, T20, T29 (n = 29: T2, T11, T20;
   nộ: T14, T23). Quái: T2, T10, T18, T26.
4. **Âm trúng ở mọi lần trúng** (hệ quả của 3): người chơi T5, T14, T23, T32 (`atk_hit` / `atk_miss` / `atk_block`; `atk_hit_heavy`
   chỉ lần đầu); quái T10, T18, T26.
5. **Rung màn khi đòn nặng**: lúc `Impact()` có `_heavy` thì đặt bộ đếm 20; 20 tick sau lệch (0,0), (0,−7), (0,7), (7,0), (−7,0)
   lặp lại, tick thứ 20 về (0,0) (mục 6). Lớp nhận độ lệch: chờ ❓1.
6. **`crit_vibrate` mặc định tắt** (`Runtime/UI/Screens/World/Hud/HudPrefs.cs:74`): `Get("crit_vibrate", "off") == "on"`. Rung máy
   (`sqlr.m()`) chỉ khi người chơi đã bật.
7. **Sửa test theo số đúng**: `Tests/EditMode/FighterMotionTests.cs:46` `{ 14, 32 }` → `{ 5, 14, 23, 32 }` (dòng 47–48: 37 và 40
   giữ nguyên); `FighterRigTests.cs:52` (vung = 4 khung, `Swing.Length / 3` không còn đúng; dùng số khung khác nhau của bảng 9
   bước = 4) và thông điệp dòng 52–53 (vung = hàng 2 `sqeb.t`, lao = hàng 1 `sqeb.u`); `DecorTests.cs:159` (`Pose(SwingMotion,
   step)` với step < 6: hàng 2 chỉ có khung 0…3).
8. **Sửa tài liệu**: `docs/app/battle-fighters.md` (vung = hàng 2 bảng 9, lao/né về = hàng 1 bảng 18, số lần trúng theo `g`); trong
   checklist này: A3, A4, A5, A6, A7, A10, B4, D1, E2 theo mục 3 ở trên.

## Sửa (bước 4)

Sửa 02/12 trong worktree `.claude/worktrees/fix-lunge` (nhánh `fix-lunge`, chưa commit). Mọi số kiểm lại tại địa chỉ trước khi sửa,
bằng trình giả lập với harness `settle/game_fixed.py` (bộ dựng theo thứ tự thật của `sqll.c`). Bằng chứng ở
`captures/evidence-lunge/fix/`.

**Kiểm lại trước khi sửa**

| Giá trị | Kết quả | Tệp |
|---|---|---|
| Hàng và bảng của người chơi, 11 kịch bản | chạy lại `game_fixed.py` cho cả 11 kịch bản + nặng/quái nặng/trượt+nặng/đỡ+nặng | `game_*.out` |
| Âm vung | T2: `sqa.b()` ghi `s = 0`, `t = 0` rồi `sqnj.a("atk_swing")` trước `b(1)`; T11: `sqfp.c(8, 0)` đúng → `b()`; luôn `t = n`. Bước truyền vào là bước **trước** khi tiến (T5: `sqfp.c(2, 3)` rồi trúng) | `f_heavy_trace.py/.out` |
| Âm trúng | `sqa.c()` 0x6d6140 gọi thẳng với `s`, `k`, `j`, `l` đặt tay: `s = 1` thì im; `s = 0` thì `sqfp.a(j, l, k)`: trượt > đỡ > nặng > thường. `c()` không rung | `f_hit_guard.py/.out` |
| `atk_hit_heavy` chỉ lần đầu? | **Đúng**: `sqeb.a_` ghi `k = 0` sau **mọi** lần trúng (T5 và T14 đều `SET k = 0`), nên chỉ T5 là `atk_hit_heavy`. Rung theo `k`, kể cả khi âm là `atk_miss`/`atk_block` (`game_pl_31_11000.out`, `game_pl_31_01001.out`); quái nặng: rung ở T10 | `f_heavy_trace.out`, `f_heavy_calls.out` |
| Bảng rung | clinit `sqnf` 0x15b8654: `c = {−7, 7, 0, 0, 0}`, `d = {0, 0, 7, −7, 0}`; `sqaf.g(20)` rồi `j_` mỗi tick ra đúng chuỗi (0,0), (0,−7), (0,7), (7,0), (−7,0)…, tick 20 về (0,0) | `f_sqnf.out`, `shake_tick.out` |
| Lớp bị rung (❓1) | **Đã tìm được.** Quét toàn bộ disassembly: 187 chỗ `GetMethodID("k"/"l", "()I")`, chỉ `sqla.k()` 0x10d93fc dùng ô lớp 0x28 = `com.mh.sqaf` (ô này nạp từ chuỗi `com.mh.sqaf`, pool 0x2d6e, trong `sqla.register_methods`). Chạy `sqla.k()` với `k() = 3`, `l() = −5`: `camera.position.add(−3, −5, 0)`, `camera.update()`, `add(3, 5, 0)`, rồi `SpriteBatch.setProjectionMatrix(camera.combined)` cho batch chung `sql.x`. Camera là `OrthographicCamera` của `ExtendViewport` (y lên); `sql.a(II)I` đổi y game thành `−(y + h)`, nên mọi thứ vẽ bằng batch dời **(+k, +l)** theo toạ độ game: **cả khung hình**, không riêng lớp trận | `f_shake_layer.py/.out`, `f_draw_axis.out` |
| Rung máy | `sqla.a(I)` 0x10c41b8 chỉ gọi `sqaf.g`. Rung máy là lời gọi tĩnh kế tiếp `sqdb.a()` 0xa2cf8c: `sqdb.a(sqlr.m(), sqo.d())` đúng thì `Gdx.input.vibrate(120, 255, true)`; bảng `{120, 60, 60, 60}` ms, `{255, 179, 115, 64}`. Cách hẹn xung 2–4 (`sqdb.d`) chưa đọc | `f_vibrate.out` |
| `crit_vibrate` chưa đặt | `sqlr.m()` → `"on".equals(null)` = false | `crit_vibrate.out` |

**Đã sửa**

1. `BattleFighterSpec.cs`: `SwingMotion = 2`, `LungeMotion = 1`; `Swing` 9 bước, `Lunge` 18 bước; `ImpactFromEnd = 6` giữ. Thêm
   `Fx.Swing = "atk_swing"` và `Shake` (`Ticks` 20, `X`, `Y` = bảng `sqnf`, `VibrateMs`, `VibrateStrength`).
2. `FighterMotion.cs`: `F.Back => BackMotion` luôn; chỉ `Lunge`/`Dodge` theo `forward` (né quay về vẽ hàng 1, chồng đòn lúc về giữ
   hàng 9). `SwingStart()` (= `sqa.b()`: xoá `_sounded`, `_lastStep = 0`, phát `atk_swing`) khi tới nơi; `SwingStep()` mỗi tick ở
   `Swing` (`Tick < _lastStep` thì `SwingStart()`, luôn `_lastStep = Tick`) trước kiểm tra trúng, cho cả người và quái. `Impact()`
   phát sự kiện `Heavy` khi `_heavy`, rồi xoá `_heavy`.
3. `ScreenShake.cs` (mới, Core): `Start()` đặt q = 20, `Step()` giảm q và tính `X, Y` như `sqaf.j_`.
4. `BattleStage.cs`: `Shake.Step()` đầu mỗi tick, dời nút `Stage` (gốc màn trận) `(X·S, −Y·S)`; `OnHeavy` → `Shake.Start()`, và
   khi `HudPrefs.CritVibrate` thì gọi hook `BattleStage.Vibrate(ms, cường độ)` (mặc định `Handheld.Vibrate()` chỉ trên Android/iOS,
   không có mã mạng). Hộp thoại mở trên màn trận nằm ngoài nút `Stage` nên không rung; trong game chúng có vẽ qua batch chung hay
   không thì chưa kiểm.
5. `HudPrefs.cs`: `crit_vibrate` mặc định `"off"`.
6. `BattleArt.asset`: thêm `atk_swing` → `audio/sfx/sfx_atk_swing_01.wav` (guid `4017a1a014a5746588b09d2f93bbe52b`).
7. Test: `FighterMotionTests` (`{5, 14, 23, 32}`; n = 29 trúng T5/T14/T23, về T28, đứng T31; hàng 1/2/9; chồng đòn lúc về giữ hàng 9;
   né về hàng 1; tick `atk_swing` người/quái; âm trúng mỗi lần + thứ tự ưu tiên + nặng chỉ lần đầu; chuỗi rung), `FighterRigTests:52-53`
   (4 khung khi vung), `DecorTests:159` (bước 0…3), `BattleLiveTests` (rung nút `Stage` theo tick, rung máy chỉ khi bật, mặc định tắt,
   mọi khoá âm có clip).
8. Tài liệu: `battle-fighters.md` (mục Dáng vung đòn là động tác 2, bảng `sqeb`, `sqa`, tick, dòng thời gian, âm thanh, mục mới
   [Rung màn khi đòn nặng](../battle-fighters.md#rung-màn-khi-đòn-nặng)); các dòng A3–A7, A10, B2–B4, C4, D1, D2, E2 ở trên.

**Kết quả**

- `fix/remake/` biên dịch `Core/**` của worktree bằng dotnet, chạy 11 kịch bản; `f_diff.py remakefix_` (bản `settle/diff_fixed.py`,
  âm lúc gọi tính vào T00 như harness game): **0 lệch** vị trí, trạng thái, bước, hàng, quái và **0 lệch âm** ở cả 11 kịch bản
  (`diff_remakefix.out`; main: 42–163 lệch hình, 7–8 lệch âm mỗi kịch bản người chơi, `diff_remake_main.out`).
- Unity EditMode trên bản sao `scratchpad/unity-lunge2`: **401/401 qua** (`fix/unity/editmode-results.xml`).
- Ảnh mock `fix/strip_player_fix.png` (`fix/mock/battle-attack_*.png`): T0–T1 lao bằng dáng chạy (hàng 1), T2–T7 vung dáng chém hàng 2
  khung 0 → 3 có vệt kiếm, T10 quay về khung 0, T37–T38 nhảy về hàng 9, T40 đứng.

**Còn mở sau bước 4**

- Cách game hẹn xung rung 2–4 (`sqdb.d`, `sqdb.b(int)` 0xa2e4e8); remake chỉ gọi một lần `Handheld.Vibrate()` (Unity không đặt được độ dài).
- Hộp thoại (scene2d `Stage` của `sqla.j`) có rung cùng không: `Stage` có viewport riêng, chưa chạy tới phần vẽ của nó trong `sqla.k()`.


## Xác minh hai bên (Claude + Opus độc lập)

02/12. Code: bản chụp `captures/evidence-lunge/verify/snapshot/Games/` của bản sửa. Hai bên đều tự chạy binary 1.1.2 trong trình giả lập
(đối số 9+ trên ngăn xếp), dựng người chơi bằng **`sqll.c` thật**, rồi biên dịch `Core/**` của bản chụp bằng dotnet và so từng tick.
Bên Claude: `verify/claude/` (`verdict.md`). Bên Opus: `verify/blind/out.md`.

- **Thứ tự đối số hàm dựng `sqeb`** (nguyên nhân phán sai lần trước), Claude tự kiểm (`v_ctor.py`). Chạy `sqll.c(sqcc, 0)` 0x11b2afc tới lời
  gọi 0x11ba460: x5 = `s` hàng 0, **x6 = `t` hàng 2 (bảng 9 bước)**, **x7 = `u` hàng 1 (bảng 18 bước)**, [sp] = `w` hàng 7, [sp+8] = `v`
  hàng 9, [sp+16] = `x` hàng 8. Harness `settle/game_fixed.py` đặt đúng như vậy (`v_build_rows.py` đọc trường `G`). Opus cũng ra
  `sqeb(side, s=a, t=c, u=b, w=e, v=d, x=f)`.
- **So từng tick (Claude):** 174 kịch bản gồm người và quái, n = 31 và 29, đủ 32 tổ hợp cờ, chồng đòn ở 30 thời điểm, nặng chồng. So
  vị trí, trạng thái, hàng, bước, động tác quái, âm theo thứ tự, lúc rung, độ lệch rung từng tick (bên game chạy `sqaf.g`/`j_` thật).
  **172/174 khớp hoàn toàn**. Opus chạy hơn 40 kịch bản, phần thuộc bản sửa đều 0 lệch.

| # | Mục | Claude | Opus | Kết luận |
|---|---|---|---|---|
| 1 | Người chém hàng 2, bảng 9 bước; lao hàng 1, bảng 18 bước | ✅ (`sqll.c` thật + 172/174 tick) | ✅ | ✅ |
| 2 | `Back` vẽ hàng 9; né quay về hàng 1 | ✅ | ✅ | ✅ |
| 3 | `atk_swing` lúc tới nơi và mỗi lần vòng vung quay lại (người: T2, 11, 20, 29; quái: lúc tới rồi mỗi 8 tick, trước `atk_hit` cùng tick) | ✅ | ✅ | ✅ |
| 4 | Âm trúng mỗi lần, ưu tiên trượt > đỡ > nặng > thường; `atk_hit_heavy` chỉ lần đầu (`k` chỉ được bật, `j`/`l` bị ghi đè; khớp `_heavy \|\| heavy`) | ✅ | ✅ | ✅ |
| 5 | Rung nặng: `sqaf.g(20)` gán q = 20; mỗi tick q−−, lệch (c[q%5], d[q%5]), c = {−7,7,0,0,0}, d = {0,0,7,−7,0}; quái nặng cũng rung | ✅ (độ lệch trùng từng tick) | ✅ | ✅ |
| 5a | Pha: trong `sqaf.j_` rung bước **trước** khi cập nhật màn (`sqla.render` → `sqla.l()` → `j_`: `e()`, q−−, `sqdb.b()`, `b.d(true)`), nên (0,−7) đầu tiên ở tick trúng + 2, như remake (`Shake.Step()` trước người) | ✅ | ❓ (cùng thứ tự, chưa chứng minh `b` là trận) | ✅ (chuỗi `b` → `sqmb.e_` → `sqmx.A` lấy từ battle-screen.md, giả lập chưa chạy hết) |
| 5b | Dấu: `sqla.k()` `camera.position.add(−k, +l)`, camera y lên, `sql.a(y, h)` = −(y + h) ⇒ hình dời (+k, +l) theo toạ độ game; remake `Root` (X·S, −Y·S) ⇒ (+X, +Y) | ✅ | ✅ | ✅ |
| 5c | Lớp bị rung: game cả khung hình của batch chung; remake nút "Stage" (cả màn trận, gồm nút và khung bên) | ⚠️ hộp thoại scene2d chưa kiểm | ✅ | ✅ (hộp thoại còn mở) |
| 6 | Rung máy qua `sqdb.a()` 0xa2cf8c chỉ khi `sqlr.m()` (`crit_vibrate` = "on") và `sqo.d()`; chưa đặt thì tắt; remake mặc định `"off"`, chỉ gọi `Vibrate` khi bật | ✅ | ✅ | ✅ |
| 6b | Chuỗi xung: game `vibrate(120, 255)` rồi `sqdb.b()` mỗi tick trong `j_` phát (60,179), (60,115), (60,64) ở d = 5, 10, 15; remake gọi `Handheld.Vibrate()` một lần | ⚠️ (đã ghi Còn mở) | ❌ | ❌ nhỏ |
| 7 | Khoá `atk_swing` trong `BattleArt` → `sfx_atk_swing_01.wav` (guid `4017a1a0…`, md5 trùng tệp trong APK) | ✅ | ✅ | ✅ |
| 8 | (ngoài bản sửa, lỗi cũ) Quái bị đánh khi **đang** ở động tác bị đánh: game giữ bước (`sqed.a(ZZ)` không đặt lại), remake `Set(F.Hurt)` đặt lại. Lộ khi đòn nộ/vết chém chồng lúc đang vung (trúng T23 rồi T27) | ❌ | ❌ | ❌ |
| 9 | (ngoài bản sửa) Đòn nộ / vết chém tới **lúc đang nhảy về** (T38, T39): game hiện lửa/vết chém nhưng **không lao**; remake lao thêm một đòn ở T50/51 (T36, T37 thì khớp) | (chưa chạy, chạy lại: ❌) | ❌ | ❌ (giả lập: 40 và 38 chỗ lệch) |
| 10 | (ngoài bản sửa) Quái ra đòn khi đang né: game phát `atk_dash`/`atk_swing` nhưng vẫn né, đòn không trúng; remake vung và trúng | (chạy lại: ❌) | ❌ | ❌ hiếm gặp |
| 11 | (ngoài bản sửa) Bước đầu của dáng đứng: `b(0)` gọi `sqtf.a(18)` (ngẫu nhiên); remake luôn khung 0 | (chạy lại: ❌) | ❌ | ❌ nhỏ |
| 12 | (ngoài bản sửa) Dáng đứng của quái đếm liền qua lúc né; remake đặt về 0 khi né xong | (chạy lại: ❌) | ❌ | ❌ nhỏ |
| 13 | (ngoài bản sửa) `atk_hit_heavy`, `atk_block`, `atk_miss` có `_01`/`_02`, game phát xen kẽ (`sqnj.c`); bảng âm lượng `sqfp` (swing 0,42, hit 0,68, …); remake một tệp, âm lượng 1,0 | (chạy lại: ❌ biến thể; ❓ âm lượng cuối) | ❌ / ❓ | ❌ biến thể, ❓ âm lượng |

**Kết luận:** cả 7 mục của bản sửa đều đúng binary ở cả hai bên (6b là chi tiết rung máy đã ghi Còn mở). Các mục 8–13 có từ trước, không do bản sửa gây ra.

### Cần sửa

1. **Đòn nộ / vết chém lúc đang về** (mục 9): trong `FighterMotion.Attack`, nếu người chơi đang `State == F.Back` thì vẫn phát hiệu ứng
   (`Effect`) nhưng không hẹn lao (`_delay`/`_pending`). Thêm test: đòn thường, đòn nộ ở T38 → không `atk_dash`, đứng yên từ T40.
2. **Quái bị đánh khi đang bị đánh** (mục 8): trong `FighterMotion.Hit`, với quái đang `F.Hurt` thì giữ `Tick`, không `Set(F.Hurt)`. Người chơi giữ như cũ.
   Test: đòn nộ chồng ở T12 → Gà Điên ở động tác 3 bước 5 tại T27, đứng tại T30.
3. **Quái ra đòn khi đang né** (mục 10, ưu tiên thấp): bỏ qua đòn của quái khi `_dodging` (giữ âm `atk_dash`/`atk_swing` như game), né xong
   như cũ. Cần đo thêm chỗ quái dừng né (Opus thấy x 766 thay vì 760 ở bàn của họ).
4. **Âm hai biến thể** (mục 13): `BattleArt` giữ cả `_01` và `_02` cho `atk_hit_heavy`, `atk_block`, `atk_miss`, rồi phát xen kẽ như `sqnj.c`.
   Âm lượng theo bảng `sqfp`: đo trên máy (hoặc giả lập thêm âm lượng tổng) trước khi áp.
5. **Chuỗi xung rung máy** (mục 6b, nhỏ): trên Android gọi `Vibrator` với 120 ms/255 rồi 60 ms/179, 115, 64 cách nhau 5 tick (AndroidJavaObject), thay cho `Handheld.Vibrate()`.
6. **Dáng đứng** (mục 11, 12, nhỏ): `b(0)` của người bắt đầu ở bước ngẫu nhiên `0…17`; quái né xong không đặt lại bước dáng đứng.

### Đã sửa (02/12, worktree `fix-lunge2`, chưa commit)

Claude tự giả lập lại từng mục (`captures/evidence-lunge2/rea/`), rồi sửa; diff đủ ở `captures/evidence-lunge2/full.diff`.

| Mục | Binary | Remake |
|---|---|---|
| 9 | mọi `sqeb.b(n)` (0xb499a4) ghi `i = 0` (`r_b.out`) | `FighterMotion.Set` xoá `_delay`/`_pending` của người chơi ở mọi lần đổi trạng thái |
| 8 | `sqed.b(n)` (0xb6dac4) cùng trạng thái giữ bước | `Set` của quái chỉ đặt `Tick = 0` khi khác trạng thái |
| 10 | phần né chạy sau nhánh động tác; `f` dùng chung → tới nơi `b(0)`, đứng ở chỗ dừng, không va chạm (`r_dodge6.out`) | `StepDodge()` sau `switch` trong `StepMob` |
| 11, 12 | `b(0)` = `G.g(sqtf.a(18))`, cả trong hàm dựng (jadx `sqeb.java:86`); né không đổi động tác quái | `StandStart()` = `rand(18)` từ `System.Random` của trận; bước đứng của quái đếm qua né |
| 13 | 65 khoá `sqfp` (0xc7de2c), âm lượng × `sqfr.w` (80) / 100, biến thể `sqfp.a(IIF)` 0xc7b040, cao độ 0,97–1,03, chặn 50 ms, 6 kênh (`sqnj.a` 0x1689238) | `SoundSpec`, `SoundMixer`, `BattleUi.Play`, `_02` trong `BattleArt.asset` cho 6 khoá |
| 6b | `sqdb.b()` 0xa2d72c: xung ở d = 0, 5, 10, 15; libGDX `AndroidHaptics` | `CritVibration` + `AndroidHaptics.cs` (Android), iOS `Handheld.Vibrate()` |
| 5c | `sqla.render` 0x10e3fc8: `Stage.draw()` scene2d sau `k()`, camera đã trả lại → hộp thoại và thanh nút không rung | chỉ dời nút `Center` |

EditMode: 449 / 445 qua / 4 bỏ qua / 0 lỗi (trước 438 / 434 / 4 / 0).

So từng tick (`captures/evidence-lunge2/harness/runs2/`, `R = 7`; harness sửa để `sqtf` của hàm dựng cũng theo `R`, bộ chuẩn hoá chữ của
`v_diff.py` sửa để dừng ở ` rand`): **Claude 186 kịch bản (174 cũ + 12 mới): sau 186/186 khớp, trước 5/186.** Opus 68 kịch bản
(`captures/evidence-lunge2/opus/opus_results.txt`): sau 56/68 không lệch tick nào, trước 52/68; 12 cái còn lại chỉ lệch tên chữ nổi
(game `'Xí Hụt'`/`'Đỡ đòn'`, remake `txt_miss`/`txt_block`, `compare.py` của Opus không chuẩn hoá, bên "trước" cũng lệch y như thế), và
hai kịch bản quái ra đòn lúc đang né (đòn thêm ở t = 6, 8) ghi âm `atk_dash`/`atk_swing` vào sự kiện đòn ở bên game nhưng vào tick ở
bên remake: cùng tick, cùng thứ tự, vị trí và trạng thái khớp.

### Sửa theo bên kiểm Claude (`captures/evidence-lunge2-verify/claude/verdict.md`)

Claude tự giả lập lại cả ba trước khi sửa [bin-native]:

| Mục | Binary | Remake |
|---|---|---|
| 4b mốc hết kênh | `sqnj.a(String)` 0x1689238: mốc = bây giờ + `(int)(độ dài / cao độ)`, độ dài = `(bytes − 44) × 1000 / 88200` (số nguyên), ≤ 0 thì 1000 (`rea/r_endtime.out`: `atk_block_02` +618 / +582, `board_drop_02` +112 / +105; `rea/r_endtime_zero.out`) | `SoundMixer.EndAt`, `LengthMs` trả `SoundSpec.EmptyMs` khi ≤ 0; test `A_voice_stays_busy_for_the_length_divided_by_the_pitch` |
| X2 hàng khi có đòn lúc lùi né (có từ trước) | `G` chỉ chọn trong `b(n)` 0xb499a4; `sqeb.a` chỉ ghi `c` | hàng người chơi chốt trong `Set`; test `An_attack_during_the_dodge_back_keeps_the_back_row_until_the_dodge_ends` |
| X3 bước đứng đầu trận của quái (có từ trước) | `sqfa.a(sqdx, 0)` 0xc132bc → `o = −1`, `b(0)` giữ, tick đầu → 0 (`rea/r_mobinit.out`) | `Tick = MobStartTick` (−1); test `A_new_mob_shows_idle_step_0_on_its_first_tick` |


### Vòng 3: theo bên kiểm Opus mù (`captures/evidence-lunge2-verify/blind/out.md`)

Claude giả lập lại từng mục trước khi sửa [bin-native]:

| Mục | Binary | Remake |
|---|---|---|
| 4b′ biến thể lần đầu | hàm dựng `sqnl()` ghi `d = −1`; `sqnj.c` 0x1689a2c gọi `sqfp.a(n, d, MathUtils.random())` 0xc7b040 → nhánh `last < 0` (`rea/r_first.out`). `r_slots.out` cũ sai (giả lập thiếu hàm dựng) | `SoundMixer.Entry.Last = SoundSpec.NoVariant` (−1); test `The_first_play_of_a_key_has_no_last_variant`, sửa `Sounds_alternate_…` |
| X1 quái bị trượt khi đang né (có từ trước) | `sqed.a(ZZ)` 0xb77a18 với `G ≠ −1000` chỉ ghi `H = 1` (`rea/r_mobmiss.out`); người `sqeb.a(ZZ)` 0xb44a5c không đổi gì (`rea/r_plmiss.out`) | `FighterMotion.Hit` trả sớm cho cả hai bên; test `A_mob_missed_again_while_dodging_keeps_its_dodge_and_shows_no_second_text` |
| 5d xung rung đầu | `sqla.l()` 0x10ebd84 → `sqaf.j_()` 0x75b420: `e()` (không JNI) → rung màn → `sqdb.b()` → màn (`rea/r_ltick.out`, `r_jtick.out`) ⇒ người luôn sau `sqdb.b()` ⇒ hit, +5, +10, +15 | đúng sẵn (`Rumble.Step()` trước người); test giữ nguyên |
| 6′ cái gì rung | `sqla.k()` 0x10d93fc: batch nhận `camera.combined` đã dời rồi `sqaf.a(sql)`; `sqmx.a40` 0x140d550 vẽ nền, bàn, khung bên, nhân vật, biển lượt, hiệu ứng, đồng hồ, số nổi, banner bằng `sql` (`rea/r_sqla_k_full.out`) ⇒ tất cả rung; scene2d (`sqad`, hộp thoại) đứng yên | đúng sẵn; test `Everything_sqmx_draws_sits_under_the_shaking_center_and_the_buttons_do_not` |
