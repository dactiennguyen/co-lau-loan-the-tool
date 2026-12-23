# Checklist lối chơi 7: vào bản đồ, cánh, đổi bản đồ, sau trận (chỉ đọc)

Ngày 01/12. So bản Unity `games/` (cây làm việc hiện tại) với binary game 1.1.2
(`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx `captures/apk-1.1.2-vc9/jadx`). Bước này chỉ đọc và ghi lại, **không sửa mã**.

## Trả lời câu hỏi

**"Khi vào game, nhân vật ở trên cao rồi rơi xuống, đúng không?"** Đúng, với nhân vật **không có cánh** và khi gói Map cho y ở trên
không (ví dụ y = 5). Code của game cho thấy:

1. Chỗ xuất hiện lấy từ x, y của `s2c/11`. Handler `sqpv.h` đổi sang client bằng `sqjp.c(n)` = ⌈1,5·n⌉ rồi ghi vào `sqin.f.as/at`.
   `sqlp.a(sqcc)` kết thúc bằng `a_(as, at)`, nên đây là **góc trên-trái hitbox** (25 × 48). Với y = 5, đỉnh hitbox ở 8 và chân ở 56,
   tức sát mép trên bản đồ.
2. Trạng thái đầu là **đứng (0)**, không phải rơi: `sqir.J` gọi `sqlp.d(sqir.c, sqir.d)` = `f(sqir.c)`, và `sqir.c` = 0 lúc khởi động.
3. **Không có vòng "đặt sẵn" nào.** `sqir.J` không gọi vật lý. Vật lý chỉ chạy trong `sqir.e_`, mỗi tick một lần (`sqcf.a` ở 0xf293ec).
4. Tick đầu, `sqcf.a` không thấy đất dưới chân nên gọi `f(6)` (rơi, `l = 1`). Nhân vật chưa nhích trong tick đó. Từ tick 2 nó rơi
   `+d(l)`, mỗi tick `l += 2`, tốc độ tối đa bằng lực nhảy. Camera đặt vào nhân vật ngay khi dựng (`sqt.a(m)` ở 0xef4d1c) và bám theo
   mỗi tick (0xf48b70), nên **người chơi thấy cú rơi**.
5. Chạy chính code vật lý của game trong giả lập, trên lưới thật, từ y thật của các gói bắt được, cho kết quả sau (25 tick/s):

   | Bản đồ (x, y gói) | Tick tới khi chạm đất | Thời gian | Chân dừng ở hàng |
   |---|---|---|---|
   | M7 (100, 5) | 13 | 0,52 s | 5 |
   | M24 (447, 5) | 25 | 1,00 s | 11 |
   | M1 (2024, 5) | 11 | 0,44 s | 4 |
   | M1 (593, 5) | 31 | 1,24 s | 14 |
   | M11 (2982, 5) | 11 | 0,44 s | 4 |
   | M12 (2784, 5) | 17 | 0,68 s | 7 |
   | M14 (64, 5) | 15 | 0,60 s | 6 |
   | M1 (932, 544), (900, 544) | 0: đứng ngay, chân 864 = đỉnh hàng 18 | — | 18 |

   Ở tick 8 của cú rơi game phát `move_fall`. Lúc chạm đất game phát `move_land_heavy` (tốc độ ≥ 15) hoặc `move_land` (chậm hơn).
6. **Nhân vật có cánh thì không rơi.** Cờ bay `t` = `sqcc.ak`, bật khi đang mặc một món loại 4 (cánh). `f(6)` chỉ được gọi khi `!t`.
   Giả lập cùng chỗ M1 (2024, 5) với `ak` = 1: nhân vật đứng (trạng thái 0) ở đỉnh 8 suốt 40 tick, không rơi, chỉ nhún hình 1 đơn vị.
   ~~Nhân vật thử đeo Cánh Quỷ sẽ lơ lửng ở y của gói, đúng như game.~~ **Sai (sửa sau bước 3):** remake chạy vòng đặt sẵn
   trước khi bật `Flying`, nên nhân vật có cánh vẫn rơi (không nhìn thấy) xuống đất; hơn nữa `Flies` của remake xét `wing` chứ
   không xét món loại 4 đang mặc (dòng 8, 10).

Remake (`Runtime/UI/Screens/World/MapView.cs:72-74`) chạy tới 500 tick vật lý ngay lúc dựng, nên nhân vật hiện ra đã đứng trên đất và
không có cú rơi (❌, dòng 3). Remake còn coi x, y của gói là **chân giữa**, trong khi game coi là góc trên-trái hitbox. Nhân vật của remake
vì vậy cao hơn 48 và lệch trái 12,5 đơn vị trước khi rơi (❌, dòng 1).

## Cách làm

- **Giả lập** (`giả lập`): unicorn `.claude/skills/mock-ui/scripts/jni/emu/` với lớp con `EmuX` (thêm `bastore/baload/create_array_value`,
  `Math.round`). Phiên này thêm `autoobj.py`: hàm Java trả object mà kịch bản không giả thì nhận một object rỗng đúng lớp. Kịch bản nằm trong
  scratchpad `a07/`, không đưa lên git:
  - `sim.py` chạy đúng một tick của game. Nó gọi `sqcf.a(sqlp, sqt)` (0x8da148); hàm này tự gọi `((sqlp) fk).a_()` ở đầu
    (0x8da568). Kịch bản trước đó gọi thêm `sqlp.a_()` (0x123c048) theo dòng 13 của 01-map. Các lời gọi lồng (`sqlp.f/d/a_/s`, `sqss.c`,
    `sqjp.*`, `sqmi.*`, `sqt.*`) chạy bằng mã native thật (`recurse`). Chỉ hàm hình động `sqci/sqcq/sqfa/sqsq/sqmu/sqew/sql` bị bỏ qua.
    Lưới va chạm `sqss.d` là lớp 2 của `game-server/data/maps/<mã>.bin`; file này trùng từng byte với gói `s2c/11` (06-map-mobs.md).
  - `runfalls.py` chạy các cú rơi, `wing2.py`/`wing3.py`/`wing4.py` chạy nhân vật có cánh, `snd*.py` ghi âm thanh.
    `t_ccb.py` (`sqcc.b`), `t_dII.py` (`sqlp.d(II)`), `t_lpacc.py` (`sqlp.a(sqcc)`), `t_w.py` (`sqir.w`), `t_irclinit.py`,
    `t_lpclinit.py`, `t_jpc.py` (`sqjp.*`).
- **trace**: `jni/trace.sh` (danh sách lệnh gọi JNI của một hàm), đầu ra ở `a07/jt/`.
- **gói**: `maps11.py`, `maps11b.py`, `ctx11.py` liệt kê mọi `s2c/11` trong `captures/**.jsonl` và gói đứng trước mỗi cái. Các y = 5 lấy
  từ `captures/lg1-2026-11-25/lg1-1.jsonl` (M7), `captures/bh2-2026-11-21/bh2.jsonl` (M24), `captures/ml1-2026-11-23/move.jsonl` và
  `captures/v111-2026-11-22/human-trace.jsonl` (M1), `captures/mp1-2026-11-22/scan-trace.jsonl` (M11), `captures/mp3-2026-11-23/trace.jsonl`
  (M14). Tất cả là lúc đăng nhập (`c2s/11` với khu ff, chỉ số −1, hoặc khu/chỉ số khi đăng nhập lại). M12 (2784, 5) đến sau một trận
  (`captures/v111-2026-11-22/human-trace2.jsonl`, gói 121 sau `s2c/20`).
- Đơn vị: client (ô 48), y hướng xuống; `m` = hitbox `sqno` (a, b = góc trên-trái; c × d = 25 × 48). Đường dẫn remake tính từ
  `games/Assets/Games/`.
- Không dùng Codex, không dùng điện thoại.

Ký hiệu cột **Khớp?**: ✅ khớp · ❌ lệch (ghi người chơi thấy gì) · ❓ chưa chứng minh được.

## 1. Vào bản đồ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1 | Chỗ xuất hiện từ x, y của `s2c/11` | `Runtime/UI/Screens/World/MapView.cs:69` `Feet = (x, y) × 1,5`, dùng làm **chân giữa** (`PlatformBody.X` giữa, `Y` chân) | `sqin.f.as = sqjp.c(x)`, `at = sqjp.c(y)`, `sqjp.c(n)` = ⌈1,5·n⌉ (5 → 8, 544 → 816, 932 → 1398); `sqlp.a(sqcc)` kết thúc bằng `a_(as, at)` → `m.a = as`, `m.b = at`: **góc trên-trái hitbox**. Kiểm chéo: M1 (932, 544) cho chân 816 + 48 = 864 đúng đỉnh hàng đất 18, nhân vật đứng yên 16 tick | `sqpv.h` 0x188e1e4 (`sqjp.c` 0x189598c → `as` 0x1895b0c; 0x189620c → `at` 0x189641c); `sqlp.a(sqcc)` 0x121f800 (`a_` 0x12285d0); `sqlp.a_(II)` 0x125c7f8; `sqjp.c` 0x10204d4 | trace + giả lập | ❌ trước khi rơi, nhân vật của remake cao hơn game 48 đơn vị và lệch trái 12,5 (+ phần làm tròn lên). Ở M1 (932, 544) remake đặt chân ở 816, lơ lửng một hàng trên đất (vòng đặt sẵn che đi); với cánh thì cứ lơ lửng ở đó |
| 2 | Trạng thái đầu | `Core/Map/PlatformBody.cs:35-48`: không có đất trong ±20 thì vào **rơi** với `_airV` = 1 và đi ngay ở bước đầu | `sqir.J`: `sqlp.d(sqir.c, sqir.d)` = `f(sqir.c)` rồi `g(sqir.d)` (giả lập `d(11, 22)` → `g(22)`, `f(11)`); `sqir.c` = 0 ở clinit, 4 đổi thành 0. Tick 1: `sqcf.a` ở trạng thái 0 không thấy đất thì gọi `f(6)`, `l = 1`, **chưa nhích** (đỉnh 8 → 8); từ tick 2 mới đi 8 → 9 → 13 → 20 … | `sqir.J` 0xee3c40 (`cmp 4` 0xef2de0, `d(II)` 0xef34b0); `sqlp.d(II)` 0x124ad5c; clinit `sqir` 0xfd543c | giả lập | ❌ nhẹ: khi bỏ vòng đặt sẵn, remake rơi sớm hơn game 1 tick |
| 3 | Vòng đặt sẵn trước khung đầu | `MapView.cs:72-74`: tới 500 `Body.Step` lúc dựng (`Runtime/UI/Specs/MapViewSpec.cs:16` `SettleSteps`) | không có. Trong 76 KB của `sqir.J` không có lời gọi `sqcf.a`; sau `J` hàm dựng chỉ chạy `sqis.run` (một chuỗi, 0xec0624). Vật lý chỉ có ở `sqir.e_`, mỗi tick | `sqir.J` 0xee3c40; `sqir.e_` 0xf19ea8 (`sqcf.a` 0xf293ec) | trace | ❌ **người chơi không thấy cú rơi**: remake hiện ra đã đứng trên đất, game rơi từ mép trên xuống |
| 4 | Độ dài cú rơi khi vào bản đồ | 0 tick nhìn thấy | M7 (100, 5): 13 tick; M24 (447, 5): 25; M1 (2024, 5): 11; M1 (593, 5): 31; M11 (2982, 5): 11; M12 (2784, 5): 17; M14 (64, 5): 15. Đỉnh hitbox theo tick: 8, 8, 9, 13, 20, 30, 43, 59, 78, 100, 124, 148, 172, 196, … (+24 mỗi tick khi `l` = 16) | `sqcf.a` 0x8da148 (rơi 0x8de020, 0x8e1b7c, 0x8e6098; chạm đất 0x8e852c…) | giả lập (`runfalls.py`) | ❌ (cùng nguyên nhân dòng 3) |
| 5 | Camera lúc vào | `MapView.cs:164-182` `Follow()` mỗi khung, giữa hitbox, kẹp như game | `sqt.a(m)` ngay sau khi dựng nhân vật, rồi mỗi tick. Công thức kẹp ở dòng 28–30 của 01-map. Với y = 5: đỉnh camera = 8 + 24 − 250 = **−218**, tức thấy 218 đơn vị trời trên mép bản đồ, rồi camera đi xuống theo nhân vật (M7: tới −34 ở tick 13) | `sqir.J` 0xef4d1c; `sqir.e_` 0xf48b70; `sqt.a(sqno)` 0x72e6bc | trace + giả lập (đường rơi) | ❌ (sửa sau bước 3): công thức `Follow()` khớp, nhưng vì vòng đặt sẵn (dòng 3) camera của remake đặt vào chỗ đã chạm đất, không thấy trời phía trên và không đi xuống theo cú rơi. Sửa chung với dòng 3 |
| 6 | Âm thanh rơi và chạm đất | không có: `games/Assets/Games` không phát `move_*` (chỉ `Runtime/UI/Screens/Battle/BattleUi.cs:107` phát âm trận) | `sqlp.s()` phát `move_fall` một lần khi bộ đếm `X` của trạng thái 6 bằng 13 (`cmp w8, 0xd` 0x124847c; giả lập: `X` tăng 2 mỗi tick, 0 → 12 ở tick 7, tick 8 phát; `X` về 0 khi chạm đất), tức tick 8 của cú rơi M7 (sửa sau bước 3: trước ghi “khi `l` lên 15”, chỉ trùng thời điểm ở cú rơi bắt đầu từ `l` = 1). `f(7)` phát `sqfp.f(24)` = `move_land_heavy` khi `l` ≥ 15 lúc chạm, ngược lại `move_land` (giả lập: rơi 21 đơn vị, `l` = 9 → `move_land`; `l` = 11 → `move_land`; `l` = 15, 16 → `move_land_heavy`). File có sẵn: `audio/sfx/sfx_move_fall_01`, `sfx_move_land_0{1,2,3}`, `sfx_move_land_heavy_0{1,2}` | `sqlp.s` 0x12452e4 (gọi ở 0x1248560); `sqlp.f` 0x124b1e0 (0x1251094 `sqfp.f`, 0x1251194 `sqnj.a`) | giả lập (`snd.py`, `snd2.py`, `snd3.py` ghi LR) | ❌ remake rơi và chạm đất không có tiếng (mọi cú rơi, không riêng lúc vào) |
| 7 | Hướng mặt lúc vào lần đầu | `MapView.cs:82` `FacingRight = true`; `Core/Map/PlatformBody.cs:28` | `g(sqir.d)`, `sqir.d` = 8 ở clinit; mã 8 là cung 330–30° của joystick (dòng 26 của 01-map), `sqlp.b[8]` = +1 → quay phải | clinit `sqir` 0xfd543c; clinit `sqlp` 0x1298f58 | giả lập | ✅ |

## 2. Cánh và bay

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 8 | Loại 4 là cánh | `Core/Map/PlatformBody.Fly.cs:11` `Flies = wing ≠ 0` | `sqcc.b()`: `ak = false`, rồi với mỗi món đang mặc `J[i]` có `p.d` (u8 loại của `sqr`) = 4 thì `ak = true`. Giả lập loại 0–11 ở mọi ô: chỉ loại 4 bật; mảng rỗng → false. `sqr.d` là loại (docs/app/inventory.md:30); loại 4 = Cánh, ví dụ 393 Cánh Tiên (inventory.md:133) | `sqcc.b` 0x8ccd50 (ghi `ak` 0x8cd1bc, 0x8cde70) | giả lập (`t_ccb.py`) + jadx `s/sqr.java` | ❌ (sửa sau bước 3): remake xét `CharacterRecord.wing` (mã hình cánh), mà `wing` của nhân vật mình không được đặt từ đồ đang mặc (06 #8); game xét món đang mặc có `sqr.d == 4`. Mặc Cánh Tiên trong remake không bay |
| 9 | Điều kiện khác của `ak` | chỉ `wing` | `sqcc.b` chỉ đọc `J`, `p`, `d`. Không có cờ bản đồ, cấp cánh, cài đặt hay cấp nhân vật. `sqlp.t` chép lại `ak` ở `sqlp.a(sqcc)` và ở mỗi lần `f(n)` | `sqcc.b` 0x8ccd50; `sqlp.a(sqcc)` 0x121fc24; `sqlp.f` 0x124b5c4 / 0x124b738 | trace | ✅ |
| 10 | Có cánh lúc vào bản đồ | vòng đặt sẵn gọi `Fly(0)` → `Set(Stand)` (`PlatformBody.Fly.cs:27-31`): đứng lơ lửng | trạng thái 0 giữ nguyên, không gọi `f(6)` (vì `t`). Giả lập M1 (2024, 5): 40 tick ở đỉnh 8 | `sqcf.a` 0x8da148 (`!t` 0x905c38) | giả lập (`wing2.py`) | ❌ (sửa sau bước 3): game lơ lửng ở y của gói. Remake chạy vòng đặt sẵn trong hàm dựng `MapView` (`MapView.cs:72-74`) **trước** `ShowHero` → `Body.Apply` bật `Flying` (`WorldScreen.cs:71-75`, `MapView.cs:91`), nên trong vòng đặt sẵn `Flying` còn sai và nhân vật có cánh rơi (không nhìn thấy) xuống đất rồi mới đứng |
| 11 | Nhún khi bay đứng yên | không có | `sqlp.a_()` khi `t`: `aq++`; `aq` > 10 thì `ai += ao[ap]` (`ao` = {−1, 1}), đổi `ap`, `aq = 0`. Hình nhân vật nhún lên xuống 1 đơn vị (`ai` −33 ↔ −34) | `sqlp.a_` 0x123c048; clinit `sqlp` 0x1298f58 (`ao`) | giả lập (`wing3.py`) | ✅ sửa 07/12: `WingBob` (đứng có cánh, chu kỳ 22 tick, cả người chơi khác; [nhún khi có cánh](../character-sprites.md#nhún-khi-có-cánh)) |
| 12 | Bay mà nhả hết phím (dòng 24 của 01-map) | `PlatformBody.Fly.cs:27-31`: về đứng (0) | giữ `sqcf.e[0]` 3 tick: trạng thái 1, đỉnh 200 → 187 → 174 (tốc độ chạy 13). Nhả: trạng thái 0 ngay tick đó, giữ 174, không rơi | `sqcf.a` 0x8da148 | giả lập (`wing4.py`) | ✅ |
| 13 | Nút nhảy khi bay | `Core/Map/KeyFeed.cs` `Jump` gửi 99 như cần lên (mỗi mã một trạng thái xuống); `PlatformBody.Keys.cs` `KeyDown` đặt cờ, xoá cờ ngược; `PlatformBody.Fly.cs` `Fly` lấy `k` từ cờ (vòng 6, [cờ lên khi bay](../events/06-map-mobs.md#cờ-lên-khi-bay)) | `sqcf.e[0]` (cờ lên/nhảy, dòng 25 của 01-map) khi bay: trạng thái 1, đi lên đúng tốc độ chạy; không vào trạng thái nhảy 5. Nhấn 99 xoá `e[1]`, nhấn 98 xoá `e[0]`: giữ nút nhảy rồi kéo xuống thì bay xuống, giữ xuống rồi bấm nút nhảy thì bay lên; hai nút 99 thì nút thứ hai bị `sqla.e` bỏ, nhả nút nào cũng xoá `e[0]` | `sqcf.a` 0x8da148; nhấn 0x938f14 (0x93b4bc, 0x93c470, 0x93b3f8, 0x93c3b0); nhả 0x93d550 (0x93e2ac); `sqla.e` 0x10c985c (0x10cb9d4), `sqla.f` 0x10cbf98 | giả lập (`wing4.py`; vòng 6 `evidence-fix789-r6/rea/keys_states.py`, `keytable.py`, `phys/s_r6.py`) | ✅ |
| 14 | Bay xuống chạm đất, gặp thang | `PlatformBody.Fly.cs:35-44`: đi xuống mà dưới chân là đất (không phải thang) → đứng | chỉ chứng minh được là không có trọng lực khi `t`. Chưa chạy được bay xuống: giả lập không tìm ra chỗ game đọc hướng (`sqcf.e[1..4]`, `sqcf.f/g`, tĩnh `sqcf.a/b` đều không làm nhân vật đi) | `sqcf.a` 0x8fcb48…0x8ff090 | giả lập (thiếu đầu vào hướng) | ✅ ([REA tĩnh 03/12](#rea-tĩnh-0312)): khi bay game bỏ qua thang, bay xuống tới đất thì đứng; 6/6 kịch bản trùng từng tick |

## 3. Đổi bản đồ (cổng, Bản đồ thế giới)

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 15 | Thứ tự | `Runtime/UI/Screens/World/WorldScreen.cs:63-75` `Open()`: xoá cảnh cũ và dựng cảnh mới trong một lần gọi | `s2c/11` → `sqpv.h` dựng `sqjh` và ghi `as/at` → luồng nạp `sqne` (chuỗi "colau cacher tai tiep map sau khi da tai xong quai vat") → `sqlf.a(sqjh, [[B)`: ghi `sqlf.k/j`, `sqiq.d(1)` → `sqiq.e(I)` "[processChangeView]": cảnh mới từ `sqio`, `dispose()` cảnh cũ, trong cùng một lần gọi | `sqpv.h` 0x188e1e4; `sqne.run` 0x15a73c8 (0x15b3f88); `sqlf.a` 0x114e308; `sqiq.e` 0xeb0e38 (`dispose` 0xeb34cc) | trace | ✅ |
| 16 | Hiệu ứng mờ, màn chờ | (sửa 03/12) Online: `Runtime/UI/Screens/World/WorldScreen.Gate.cs` → `GateWait.cs` (hộp `UiTimedWait`, 10 s); Offline giữ `IMapEventSource.EnterGate` | trong `sqiq.e` 0xeb0e38 và `sqlf.a` 0x114e308 không có lệnh màu, alpha hay mờ nào. Chưa đọc game vẽ gì trong lúc chờ `s2c/11` sau khi bấm "Vào" (cảnh cũ đứng yên? khoá phím?) | `sqir.a(int)` 0xf70714 → `sqir.a(Z)` 0xf7a744 (gọi ở 0xf75a44) | trace | ❌ → **đã sửa** ([REA tĩnh 03/12](#rea-tĩnh-0312), [Chờ qua cổng](../events/06-map-mobs.md#chờ-qua-cổng)): game hiện hộp chờ `sqjk(sqjp)` "Vui lòng chờ..." (10 s), tắt khi có bản đồ hoặc bị từ chối, hết giờ thì `sqir.z()`; hình nhân vật **không** đứng yên. Remake Online: `GateWait` + `UiTimedWait` |
| 17 | Chỗ hiện ra sau cổng | x, y của gói | x, y của `s2c/11` (dòng 1). Mã cổng `sqir.a(int)` ghi `sqir.b = sqmh(…)`, nhưng `J` chỉ đọc `sqir.b` để so null (0xef0d98) rồi xoá (0xef3614), không lấy làm chỗ đứng | `sqir.a(int)` 0xf758f0 / 0xf76360; `sqir.J` 0xef0d98, 0xef3614 | trace | ✅ nguồn (lệch toạ độ: dòng 1). Thêm sau bước 3: remake **không có hành động qua cổng** (mục 17b ở phần Đối chiếu Codex) |
| 18 | Cú rơi lặp lại mỗi lần vào bản đồ mới (cổng, sau trận) | vòng đặt sẵn chạy lại ở mỗi `Open()` | mỗi bản đồ mới đi lại `sqiq.e` → `sqir` mới → `J`, cùng đường dòng 2–4; gói sau trận ở M12 cho (2784, 5), tức lại rơi từ mép trên | `sqiq.e` 0xeb0e38; `sqir.J` 0xee3c40 | trace + gói | ❌ (cùng cách sửa dòng 3) |

## 4. Về bản đồ sau trận

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 19 | Chỗ đứng sau trận (thắng, thua) | `Runtime/UI/Screens/World/WorldScreen.Attack.cs:62-72`: dựng lại ở chân trước trận, không chờ gói | cảnh mới từ `s2c/11` sau `c2s/11` (02-transition-hud dòng 32), nhân vật ở x, y của gói (dòng 1). `sqir.w()` lúc vào trận có lưu `sqir.b = (m.a, m.b)`, nhưng `J` không dùng nó làm chỗ đứng. Gói bắt được: M12 sau trận → (2784, 5) | `sqir.a27` 0xf54f0c → `w()` 0xf56604; `sqir.w` 0xf5bb60; `sqmb.v` 0x1313794 | trace + gói | ❌ khi server trả chỗ khác chỗ cũ (như y = 5), game cho nhân vật rơi từ trên xuống, remake vẫn đứng chỗ cũ |
| 20 | Trạng thái sau trận | Body mới → đứng | `w()`: `sqir.c` = `j` (giả lập: j 4 → c 4); `J` đổi 4 thành 0 → đứng | `sqir.w` 0xf5bb60; `sqir.J` 0xef2de0 | giả lập (`t_w.py`) | ❌ nhẹ (sửa sau bước 3): trường hợp thường (4 → 0) khớp. Nhưng `w()` đổi `j` = 5 (đang nhảy) thành `sqir.c` = 6 (rơi) (`cmp w8, 5` 0xf5cea0, `mov w8, 6` 0xf5cea8, ghi `c` 0xf5cfb8): vào trận lúc đang nhảy thì về bản đồ game cho rơi tiếp, remake dựng Body mới đứng. Sửa chung với dòng 2 |
| 21 | Hướng mặt sau trận và khi qua cổng | `MapView.cs:82`, `PlatformBody.cs:28`: luôn quay phải | `w()`: `sqir.d` = `k` (giả lập: k 0, 2, 3, 8 giữ nguyên); `J` → `g(sqir.d)`. `sqir.d` là biến tĩnh, nên qua cổng cũng giữ hướng đã lưu ở trận gần nhất (lúc đầu 8, quay phải) | `sqir.w` 0xf5d744; `sqir.J` 0xef34b0; `sqlp.g` 0x125b0d0 | giả lập | ❌ quay trái đánh quái xong, game vẫn quay trái, remake quay phải |
| 22 | Thua: về thành, hoạt cảnh hồi sinh | không có | phía client không thấy lệnh dời chỗ hay hoạt cảnh; "Hồi sinh" + `atk_revive` là của bàn cờ (`sqnc.a3` 0x14ad358, battle-screen.md:377). Thua thì về đâu là do `s2c/11` của server | `sqnc.a3` 0x14ad358 | strref | ❓ (cần gói `s2c/11` sau một trận thua) |

## 5. Lên cấp trên bản đồ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 23 | Hiệu ứng, âm, chữ khi đổi cấp | không có | `ui_level_up` chỉ do `sqkc.b()` phát. Trong các lớp đã trace, chỉ `sqdn.a(long)` gọi nó (`sqdn` là bảng có "Cấp: ", "Điểm Thu Thập", có lẽ bảng kết quả trận). `sqnc.b(III)` gọi `sqkc.a()` (`ui_item_use`), không phải lên cấp. `sqir`, `sqpv`, `sqlp` không gọi `sqkc`. Emote `player_level_up` không bao giờ được kích hoạt (character-sprites.md:520); không có hình lên cấp trên bản đồ (map-players.md:79) | `sqkc.b` 0x1040c3c; `sqdn.a(long)` 0xaa432c (0xaa8aa8); `sqnc.b` 0x1536b88 | trace + strref | ❓ (còn `com.f.sqa` và `MyGame2D` có nhắc `sqkc`, chưa trace) |

## 6. Dùng bình trên bản đồ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 24 | Bình máu ngoài trận | server remake `game-server/crates/core/src/inventory/mod.rs:67-80`: hồi HP, trừ bình, báo `heal_text` | client gửi `c2s/84 (ô túi)`. Server gốc trả `s2c/1256` "**Vật phẩm không thể sử dụng!**", số bình không đổi (đo P4, docs/app/events/12-skills-items.md:561) | `sqnh.k` 0x1635440; `sqe.a2` 0x3229870 | gói (P4) | ❌ remake cho uống bình hồi máu ngoài trận, game từ chối |
| 25 | Thanh HP chạy, hiệu ứng trên đầu nhân vật khi HP đổi | — | thanh trễ `sqg.b` và thanh HP `sqg.a` của HUD (02-transition-hud dòng 37: cách thanh trễ chạy còn mở); không thấy hiệu ứng trên đầu nhân vật | `sqv.a1` 0x1cfd974 | — | ❌ thanh trễ (sửa sau bước 3); hiệu ứng trên đầu ✅ không có ([REA tĩnh 03/12](#rea-tĩnh-0312)) |

## Tóm tắt

**25 dòng: 10 ✅, 10 ❌, 5 ❓.** Dòng 24 và 27 của 01-map được giải ở đây: dòng 24 ✅ (dòng 12 ở trên), dòng 27 ❌ (dòng 1–4).

### ❌ và cách sửa

> Danh sách này là của bước 1–2. Danh sách cuối, đã đối chiếu Codex, ở mục “Đối chiếu Codex (bước 3)” cuối file.

Đường dẫn tính từ `games/Assets/Games/`.

| # | Remake file:line | → giá trị binary | Địa chỉ |
|---|---|---|---|
| 1 | `Runtime/UI/Screens/World/MapView.cs:69` (`Feet = (x, y) × 1,5` làm chân giữa); nghịch đảo ở `Runtime/UI/Screens/World/WorldScreen.Attack.cs:69-70` | hitbox trên-trái = (⌈1,5x⌉, ⌈1,5y⌉), tức chân giữa = (⌈1,5x⌉ + 12,5, ⌈1,5y⌉ + 48) | `sqpv.h` 0x189598c / 0x189620c; `sqlp.a_(II)` 0x125c7f8 |
| 3, 4, 18 | `Runtime/UI/Screens/World/MapView.cs:72-74` (vòng tới 500 bước), `Runtime/UI/Specs/MapViewSpec.cs:16` | bỏ vòng đặt sẵn; để vòng tick thường chạy cú rơi, camera bám theo (dòng 5) | `sqir.J` 0xee3c40; `sqir.e_` 0xf293ec |
| 2 | `Core/Map/PlatformBody.cs:35-48` (vào rơi ngay với `_airV` = 1) | bắt đầu ở trạng thái đã lưu (`sqir.c`, 4 → 0; lần đầu 0 = đứng); tick đầu không có đất thì sang rơi với `l = 1` mà không đi; đi từ tick 2 | `sqir.J` 0xef2de0 / 0xef34b0; `sqcf.a` 0x8da148 |
| 6 | không có (thêm âm trên bản đồ) | `move_fall` một lần khi tốc độ rơi lên 15; chạm đất: `move_land_heavy` khi tốc độ ≥ 15, không thì `move_land` | `sqlp.s` 0x1248560; `sqlp.f` 0x1251094 / 0x1251194 |
| 11 | `Core/Map/PlatformBody.Fly.cs` (không có nhún) | khi bay: đếm `aq`, quá 10 thì hình lệch thêm `ao[ap]` (`ao` = {−1, 1}), đổi `ap`, `aq = 0` | `sqlp.a_` 0x123c048; clinit `sqlp` 0x1298f58 |
| 19 | `Runtime/UI/Screens/World/WorldScreen.Attack.cs:62-72` (dựng ở chân trước trận) | sau trận chờ `s2c/11` (`c2s/11` với khu đang đứng) và đặt nhân vật theo x, y của gói như dòng 1 | `sqmb.v` 0x1313794; `sqpv.h` 0x188e1e4 |
| 21 | `Runtime/UI/Screens/World/MapView.cs:82`, `Core/Map/PlatformBody.cs:28` (luôn quay phải) | lưu hướng lúc vào trận (`sqir.d = k`) và dùng lại khi dựng bản đồ mới, kể cả qua cổng | `sqir.w` 0xf5d744; `sqir.J` 0xef34b0 |
| 24 | `game-server/crates/core/src/inventory/mod.rs:67-80` (hồi HP ngoài trận) | ngoài trận từ chối bình máu bằng "Vật phẩm không thể sử dụng!", không trừ bình | gói P4 (12-skills-items.md:561) |

### ❓ và chỗ đọc tiếp

Dòng 14, 16 và phần hiệu ứng trên đầu của dòng 25 đã đọc ở [REA tĩnh 03/12](#rea-tĩnh-0312).

- Dòng 11 (chu kỳ nhún): `sqcf.a` tự gọi `((sqlp) fk).a_()` ở 0x8da568, và dòng 13 của 01-map cho rằng `sqir.e_` gọi `sqlp.a_()` thêm một lần ở
  0xf2676c. Lời gọi ở 0xf2676c lấy đối tượng từ biến cục bộ `[x29 − 0x48]`, chưa biết là `sqlp` hay vật khác. Nếu là `sqlp` thì `a_` chạy
  hai lần mỗi tick: nửa chu kỳ nhún 5–6 tick, và mốc 7 → 0 của dòng 13 cũng đổi. Cần đọc chỗ gán `[x29 − 0x48]` trước 0xf2675c trong
  `sqir.e_`.
- Dòng 14: tìm chỗ `sqcf.a` đọc hướng joystick (lớp `com.g.t.sqct` / `com.mh.sqfr`, các mảng phím tĩnh), rồi chạy giả lập bay xuống đất và
  bay vào thang (`sqcf.a` 0x8fcb48…0x8ff090).
- Dòng 16: `sqir.a(Z)` 0xf7a744 (sau khi bấm "Vào") và hàm vẽ `sqiq.a(sql, II)` 0xead988 trong lúc chờ gói.
- Dòng 22: gói `s2c/11` sau một trận thua; xem `sqnc` có gửi `c2s/11` khác khi thua không (`sqnc.o` 0x153367c).
- Dòng 23: trace `com.f.sqa` (bảng đăng ký 0x253ae8c) và `MyGame2D` (0x25af1b0) tìm lời gọi `sqkc.b()`; xác định `sqdn` có phải bảng
  kết quả trận không (`sqdn.b(sqd)` 0xa7bc20).
- Dòng 25: hàm chạy thanh trễ HP (`sqg.b`) của `com.mh.o.sqv`.

### Cần quay video / điện thoại

- Dòng 3–4: đăng nhập một nick không cánh mà server lưu y = 5 (M7, M24 hoặc M1), quay từ lúc bản đồ hiện ra để đếm số khung rơi (giả lập:
  13 tick ở M7 (100, 5), 25 tick ở M24 (447, 5)) và nghe `move_fall` / `move_land_heavy`.
- Dòng 10–11: cùng việc đó với nick đeo cánh, xem nhân vật lơ lửng ở mép trên và nhún 1 đơn vị (đo chu kỳ).
- Dòng 16: bấm "Vào" ở một cổng, quay đoạn từ lúc bấm tới khi bản đồ mới hiện ra.
- Dòng 21: quay trái đánh quái, xem hướng mặt khi về bản đồ.
- Dòng 22: thua một trận, xem về đâu và có hoạt cảnh gì không.
- Dòng 23: lên cấp sau một trận, xem bảng kết quả và bản đồ.

## Đối chiếu Codex (bước 3)

Ngày 01/12. Codex (`gpt-6.1-terra`, xhigh) đọc mù hai lô: lô a (#1–7, #15–18) và lô b (#8–14, #19–25). Đề chỉ có số dòng, tên phần tử
trung tính và file:line của remake, không có giá trị, địa chỉ hay kết luận của Claude. Codex chạy với `-s workspace-write` trong một
thư mục trống, đọc repo ở chế độ chỉ đọc, dùng r2, `jtrace.py`, `strref.py`, jadx, `app/cllt.db` và `game-server/data/maps/*.bin`.
Không dùng giả lập (unicorn hỏng trong sandbox của Codex). Kết quả thô nằm trong scratchpad `codex-blind/07-a.md` và `07-b.md`.
Phân xử dùng giả lập `a07/`, r2 và jtrace có cache (`settle78/tr.sh`, `settle78/writers.sh`). `writers.sh` tìm **mọi** chỗ ghi
một trường bằng cách trace mọi hàm của mọi lớp có tên lớp đó trong bảng chuỗi lớp.

**Đồng ý 10/25 dòng** (1, 2, 11, 19, 21 cùng ❌; 14, 16, 22, 23, 25 cùng ❓). Ở 11 dòng Codex để ❓ mà Claude đã có giá trị từ giả lập
hoặc trace. Codex không đưa giá trị nào trái với giá trị đó, nên giữ kết luận của Claude (riêng #6, #20 có sửa thêm). Bốn dòng
khác hẳn: #5, #10 và #17 (Codex ❌, Claude ✅), cùng #8 (Codex ❓ và chỉ ra chỗ lệch thật).

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| 1 | ❌ góc trên-trái hitbox ⌈1,5n⌉ | ❌ cùng giá trị (`floor((3n+1)/2)` = ⌈1,5n⌉), M24 (447, 5) → (671, 8) | ❌ đồng ý |
| 2 | ❌ đứng (0), tick 1 đổi sang rơi mà chưa nhích | ❌ cùng giá trị; nói thêm trạng thái lưu không luôn là 0 | ❌ đồng ý; thêm 5 → 6 của #20 vào cách sửa |
| 3 | ❌ không có vòng đặt sẵn | ❓ không tìm thấy lời gọi `sqcf.a` trong `J`, chưa loại trừ đường gián tiếp | ❌ giữ: trace `sqir.J` 0xee3c40 không gọi `sqcf.a`, sau `J` chỉ chạy `sqis.run`; vật lý chỉ ở `sqir.e_` 0xf293ec |
| 4 | ❌ M24 (447, 5): 25 tick | ❓ tự tính M24 ra **25** lượt (24 rơi + 1 đứng đổi trạng thái), bước 1, 4, 7, 10, 13, 16, 19, 22, 24 | ❌ giữ. Hai bên ra cùng số, bước của Codex trùng hiệu đỉnh hitbox giả lập (8, 8, 9, 13, 20, 30, 43, 59, 78, 100, 124) |
| 5 | ✅ (khi bỏ vòng đặt sẵn) | ❌ camera remake đặt vào chỗ đã chạm đất | **❌ (sửa sau bước 3).** Công thức `Follow()` khớp, nhưng người chơi thấy khác vì vòng đặt sẵn. Sửa chung với #3 |
| 6 | ❌ `move_fall` khi `l` lên 15 | ❓ thấy `move_fall` trong `sqlp.s`, nhánh trạng thái 6 và so `X` với 13 | ❌ giữ, **sửa điều kiện**: `sqlp.s` so `X == 13` (`cmp w8, 0xd` 0x124847c) ở trạng thái 6 (`cmp w8, 6` 0x12475fc). Giả lập M7 (`settle78/sndX.py`) in `X` = 0, 2, 4 … 12 ở tick 1–7, tick 8 phát `move_fall`, chạm đất `X` = 0 và phát `move_land_heavy` (`sqfp.f(24)`). Cú rơi bắt đầu từ `l` = 1 cho cùng tick 8, nhưng mốc đúng là `X` |
| 7 | ✅ hướng 8 → phải | ❓ đúng giá trị đầu 8, chưa soát hết chỗ ghi | ✅ giữ (giả lập clinit `sqir` + `sqlp.b[8]` = +1) |
| 8 | ✅ món mặc có `sqr.d == 4` | ❓ chưa chứng minh `wing ≠ 0` của remake tương đương | **❌ (sửa sau bước 3).** `PlatformBody.Fly.cs:11` xét `CharacterRecord.wing` (mã hình). Remake không đặt `wing` của mình từ đồ mặc (06 #8), nên mặc cánh loại 4 không bay. Game: `sqcc.b` 0x8ccd50, `cmp w8, 4` 0x8cdd28 |
| 9 | ✅ chỉ đồ mặc loại 4 | ❓ chưa soát hết chỗ ghi `ak`/`t` | ✅ giữ, xem dòng “#9” dưới bảng |
| 10 | ✅ lơ lửng | ❌ remake rơi trong vòng đặt sẵn trước khi bật bay | **❌, Codex đúng (sửa sau bước 3).** `WorldScreen.Open` (`WorldScreen.cs:63-75`): `new MapView` chạy tới 500 `Body.Step` với `Flying` = false (`MapView.cs:72-74`), rồi mới `ShowHero` → `Body.Apply` → `Flying = Flies(c)` (`MapView.cs:91`, `PlatformBody.Fly.cs:17`). Game: `t` đã chép từ `sqcc.ak` trong `sqlp.a(sqcc)` 0x121fd98 lúc dựng, tick đầu không gọi `f(6)` (0x905c38) |
| 11 | ❌ nhún 1 đơn vị, chu kỳ còn mở | ❌ nhún 1 đơn vị, đổi mỗi 11 lượt, chu kỳ 22 lượt (880 ms) | ❌ đồng ý biên độ. **Chu kỳ vẫn ❓**: con số 880 ms của Codex giả định `a_()` chạy một lần mỗi tick. `sqir.e_` có ba lời gọi `a_()()V` (0xf2676c, 0xf276f4, 0xf28cc4); lời gọi 0xf2676c đúng là lên nhân vật `this.e` (ô `[x29−0x48]` nạp từ `GetObjectField e` 0xf26140, `t()` 0xf262e0 gọi trên cùng ô). Thêm vào đó `sqcf.a` gọi `a_()` ở 0x8da568. Chưa biết nhánh nào chạy trong cùng một tick |
| 12 | ✅ | ❓ chưa trace xong | ✅ giữ (giả lập `wing4.py`) |
| 13 | ✅ | ❓ chưa trace xong | ✅ giữ (giả lập `wing4.py`) |
| 14 | ❓ | ❓ | ❓ |
| 15 | ✅ | ❓ chưa thấy chỗ `dispose()` cảnh cũ | ✅ giữ: `sqiq.e` 0xeb34cc gọi phương thức có tên `dispose`, chữ ký `()V` (chuỗi pool 0x1573, 0x6d7, nạp ở 0xeb3590) lên cảnh cũ, sau khi gán cảnh mới (`SetObjectField p` 0xeb2218) |
| 16 | ❓ | ❓ | ❓ |
| 17 | ✅ nguồn x, y | ❌ remake không có hành động qua cổng | ✅ nguồn giữ nguyên. **Thêm ❌ 17b, Codex đúng:** `GateView` (`MapEntities.cs:214-235`) chỉ vẽ biển và tên, không có nút hay vùng chạm; `WorldMapWindow.EnterSelected` (`Hud/Windows/WorldMapWindow.cs:38-47`) chỉ gọi `WorldData.Source.EnterRegion`, mà chỉ `Dev/MockWorldSource.cs` có hàm này. Game: `sqir.a(int)` 0xf70714 kiểm cổng gần `N` (`sqii`), rồi `sqnh.b(sqin.o, N.m())` (0xf76d98); `sqnh.b(String,int)` 0x162a0a0 dựng gói với số 13 (`mov w4, 0xd` 0x162a3cc) |
| 18 | ❌ | ❓ | ❌ giữ (mỗi `Open()` chạy lại vòng đặt sẵn; Codex xác nhận mỗi `sqir` mới chạy `J`) |
| 19 | ❌ | ❌ | ❌ đồng ý |
| 20 | ✅ 4 → 0 | ❓ thấy `w()` đổi 5 → 6 | **❌ nhẹ (sửa sau bước 3).** `sqir.w` 0xf5bb60: `j == 5` → `sqir.c = 6` (`cmp w8, 5` 0xf5cea0, `mov w8, 6` 0xf5cea8, `SetStaticByteField c` 0xf5cfb8). Vào trận lúc đang nhảy thì về bản đồ game cho rơi tiếp. Sửa chung với #2 |
| 21 | ❌ | ❌ | ❌ đồng ý |
| 22 | ❓ | ❓ | ❓ |
| 23 | ❓ | ❓ | ❓ |
| 24 | ❌ server từ chối (P4) | ❓ client gửi `c2s/84` (`sqnh.k` 0x1635440), không tìm thấy gói trả lời trong captures | ❌ giữ, kèm ghi chú: bằng chứng là lần đo P4 (12-skills-items.md:561). Gói thô P4 không còn trong `captures/`, không có `c2s/84` nào trong `captures/**.jsonl`. Dòng remake đã dời: `inventory/mod.rs:96-104` |
| 25 | ❓ | ❓, nhưng đọc được thanh trễ | **Thanh trễ ❌ (sửa sau bước 3), hiệu ứng trên đầu vẫn ❓.** `squ.a(String,…)` đặt `s = 12` (`mov w8, 0xc` 0x1cfaee0, `SetIntField s` 0x1cfafc8; `squ.a = 12` static final). Ở `squ.a()` 0x1cfbc54: `g > f` (`cmp` 0x1cfc0dc) thì `s ≥ 1` → `s −= 1` (0x1cfc428, 0x1cfc700), hết `s` thì `g −= 3` (0x1cfc87c) và `g ≤ f` thì `g = 0` (0x1cfcd88); `g ≤ f` ngay từ đầu thì `g = 0`. Remake `HudInfo.cs:61-62` đặt thanh trễ bằng thanh HP ngay. Chưa đo: `squ.a()` chạy bao lâu một lần |

**#9 (chỗ ghi `t` và `ak`).** `writers.sh com.mh.sqlp` trace 1 017 hàm. `sqlp.t` chỉ được ghi ở `sqlp.a(sqcc)` 0x121fd98, `sqlp.b(sqcc)`
0x1228d10 và `sqlp.f(n)`, và cả ba đều chép từ `sqcc.ak` (`GetBooleanField ak` ngay trước). `writers.sh com.mh.sqcc` trace 2 341 hàm (96 lớp). `sqcc.ak` chỉ được ghi ở ba nơi:
`sqcc.b()` 0x8cd1bc / 0x8cde70 (đồ mặc loại 4), `sqpv.e(sqm)` 0x186b2f4 và `sqpv.aa70` 0x18f16a4. Hai hàm `sqpv` ghi `ak = (ao != 0)`
(`cbz w8` 0x186afd8) khi đọc bản ghi người khác (`s2c/1167`) và người đánh trong gói chuẩn bị trận. Còn `SetBooleanField ak` ở
`sqir.e_` 0xf2974c là trường `ak` của chính `sqir` (cs[0] = `com.mh.sqir`). Với nhân vật của mình, cờ bay chỉ đến từ `sqcc.b()`:
không có điều kiện bản đồ, cài đặt hay cấp nào → ✅. Với người khác, game xét `trangBị[4] ≠ 0`, khớp `look.wing` của remake.
Các lệnh `SetBooleanField` dùng mã trường cache (jtrace không đọc được tên) trong nhóm lớp này đã giải tay: `sqir.d31` 0xf63078 là
`ag`, ba lệnh ở `sqhe` là `O`, `V`, `H`; không lệnh nào là `ak`.

### ❓ đã giải ở bước 3

- **#25 (một phần):** cách chạy thanh trễ HP đã đọc được (bảng trên), thành ❌. Phần “hiệu ứng trên đầu nhân vật khi HP đổi” vẫn ❓.
- Không dòng ❓ nào khác được giải: Codex cũng để ❓ ở #14, #16, #22, #23.

### ❌ mới, đã xác nhận

- **#5** camera lúc vào (hệ quả của vòng đặt sẵn, sửa chung với #3).
- **#8** `Flies` xét `wing` thay vì món loại 4 đang mặc.
- **#10** nhân vật có cánh vẫn rơi trong vòng đặt sẵn, vì `Flying` bật sau vòng đó.
- **#17b** remake không có hành động qua cổng.
- **#20** vào trận lúc đang nhảy (5) thì về bản đồ game cho rơi (6).
- **#25** thanh trễ HP.
- **#6** giữ ❌ nhưng sửa điều kiện phát `move_fall`.

### Danh sách ❌ cuối, sẵn để sửa

Đường dẫn tính từ `games/Assets/Games/` (trừ #24).

| # | Remake file:line | → giá trị binary | Địa chỉ |
|---|---|---|---|
| 1 | `Runtime/UI/Screens/World/MapView.cs:69` (`Feet = (x, y) × 1,5` làm chân giữa); nghịch đảo ở `Runtime/UI/Screens/World/WorldScreen.Attack.cs:69-70` | hitbox trên-trái = (⌈1,5x⌉, ⌈1,5y⌉), tức chân giữa = (⌈1,5x⌉ + 12,5, ⌈1,5y⌉ + 48) | `sqpv.h` 0x189598c / 0x189620c; `sqjp.c` 0x10204d4; `sqlp.a_(II)` 0x125c7f8 |
| 3, 4, 5, 18 | `Runtime/UI/Screens/World/MapView.cs:72-74`, `Runtime/UI/Specs/MapViewSpec.cs:16` | bỏ vòng đặt sẵn. Vòng tick thường chạy cú rơi (M7 (100, 5): 13 tick; M24 (447, 5): 25 tick), camera `Follow()` bám theo từ đỉnh hitbox của gói (y = 5 → đỉnh camera −218) | `sqir.J` 0xee3c40; `sqir.e_` 0xf293ec; `sqt.a(sqno)` 0xef4d1c / 0xf48b70 |
| 2, 20 | `Core/Map/PlatformBody.cs:35-48` (vào rơi ngay với `_airV` = 1) | bắt đầu ở trạng thái đã lưu `sqir.c`: lần đầu 0 (đứng); `w()` lưu `j`, nhưng 5 → 6; `J` đổi 4 → 0. Tick đầu không có đất (và không bay) thì sang rơi với `l = 1` mà chưa nhích, từ tick 2 mới đi | `sqir.J` 0xef2de0 / 0xef34b0; `sqir.w` 0xf5cea0 / 0xf5cfb8; `sqcf.a` 0x905c38 |
| 6 | không có (thêm âm trên bản đồ) | `move_fall` một lần khi bộ đếm `X` của trạng thái 6 bằng 13 (`X` += 2 mỗi tick, tick 8 của cú rơi), về 0 khi chạm đất; chạm đất: `move_land_heavy` (`sqfp.f(24)`) khi tốc độ ≥ 15, không thì `move_land` | `sqlp.s` 0x12475fc / 0x124847c / 0x1248560; `sqlp.f` 0x1251094 / 0x1251194 |
| 8 | `Core/Map/PlatformBody.Fly.cs:11` (`Flies = c.wing != 0`) | bay khi có món đang mặc mà mẫu `sqr.d == 4` (cần danh sách đồ mặc trong `CharacterRecord`, chung với 06 #8) | `sqcc.b` 0x8ccd50 (`cmp w8, 4` 0x8cdd28, `ak` 0x8cde70) |
| 10 | `Runtime/UI/Screens/World/WorldScreen.cs:71-75` + `Runtime/UI/Screens/World/MapView.cs:72-74, :91` (`Body.Apply` sau vòng đặt sẵn) | cờ bay có ngay khi dựng nhân vật (`sqlp.a(sqcc)` chép `ak` → `t`), trước tick vật lý đầu; có cánh thì đứng lơ lửng ở y của gói | `sqlp.a(sqcc)` 0x121fc24 / 0x121fd98; `sqcf.a` 0x905c38 |
| 11 | `Core/Map/PlatformBody.Fly.cs` (không nhún) | khi bay: `aq++`, `aq` > 10 thì `ai += ao[ap]` (`ao` = {−1, 1}), đổi `ap`, `aq = 0`; biên độ 1 đơn vị. Chu kỳ: 22 tick nếu `a_()` chạy một lần mỗi tick (còn mở) | `sqlp.a_` 0x123c048; clinit `sqlp` 0x1298f58 |
| 17b | `Runtime/UI/Screens/World/MapEntities.cs:214-235` (`GateView` chỉ vẽ biển) | thêm hành động qua cổng: `sqir.a(int)` kiểm cổng `N` gần nhân vật rồi gọi `sqnh.b(sqin.o, N.m())`, hàm này dựng gói số 13 | `sqir.a(int)` 0xf70714 (0xf76d98); `sqnh.b` 0x162a0a0 (`mov w4, 0xd` 0x162a3cc) |
| 19 | `Runtime/UI/Screens/World/WorldScreen.Attack.cs:62-72` (dựng ở chân trước trận) | sau trận chờ `s2c/11` (`c2s/11` với khu đang đứng), đặt nhân vật theo x, y của gói như #1 | `sqmb.v` 0x1313794; `sqpv.h` 0x188e1e4 |
| 21 | `Runtime/UI/Screens/World/MapView.cs:82`, `Core/Map/PlatformBody.cs:28` (luôn quay phải) | lưu hướng lúc vào trận (`sqir.d = sqlp.k`), dùng lại khi dựng bản đồ mới, kể cả qua cổng | `sqir.w` 0xf5d744; `sqir.J` 0xef34b0 |
| 24 | `game-server/crates/core/src/inventory/mod.rs:96-104` (hồi HP ngoài trận) | ngoài trận từ chối bình máu bằng “Vật phẩm không thể sử dụng!”, không trừ bình (đo P4; gói thô không còn) | `sqnh.k` 0x1635440 (`c2s/84`); 12-skills-items.md:561 |
| 25 | `Runtime/UI/Screens/World/Hud/HudInfo.cs:61-62` (thanh trễ = thanh HP ngay) | HP đổi: `s = 12`; mỗi lần cập nhật, `g > f` thì `s ≥ 1` → `s −= 1`, hết `s` thì `g −= 3`, `g ≤ f` thì `g = 0` (ẩn thanh trễ) | `squ.a(String,…)` 0x1cfaee0 / 0x1cfafc8; `squ.a()` 0x1cfbc54 (0x1cfc0dc, 0x1cfc428, 0x1cfc87c, 0x1cfcd88) |

**Tóm tắt sau bước 3: 25 dòng, 6 ✅, 15 ❌, 4 ❓** (14, 16, 22, 23; chu kỳ nhún #11 và hiệu ứng trên đầu #25 còn mở trong dòng ❌).
Có thêm một ❌ mới ngoài bảng (17b).

Cần quay video thêm: nick có cánh vào bản đồ ở y = 5 (lơ lửng, chu kỳ nhún #11), mất máu trên bản đồ (thanh trễ #25), bấm “Vào” ở
cổng (#16, #17b).

## Sửa (bước 4)

Ngày 01/12, cây `integ-gameplay` (chưa commit). Đường dẫn tính từ `games/Assets/Games/`. Tài liệu: [06-map-mobs: Vào bản đồ và cú
rơi](../events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi).

1. **#1** `Core/Map/MapSpawn.cs` (mới): `Client(n)` = ⌈1,5n⌉, `Feet(x, y)` = (⌈1,5x⌉ + 12,5, ⌈1,5y⌉ + 48); `MapView` dựng nhân
   vật theo đó. Nghịch đảo `MapSpawn.Packet` (n lớn nhất có ⌈1,5n⌉ ≤ giá trị) thay `Feet / 1,5` ở `WorldScreen.Attack.LeaveBattle`.
2. **#2, #20** `PlatformBody.Spawn(lưới, chân, trạng thái)`: không dò đất, bắt đầu ở `MapSpawn.StartState` (`sqir.c`: 0 lúc đầu; `J`
   đổi 4 → 0); `MapSpawn.BeforeBattle` (gọi ở `WorldScreen.OnFight`) lưu trạng thái lúc vào trận, 5 → 6 như `sqir.w`. Tick 1 đứng
   không có đất thì sang rơi `l = 1` mà chưa nhích (đường `Walk` → `StartFall` sẵn có), tick 2 mới đi; bắt đầu ở 6 thì đi ngay.
3. **#3, #4, #5, #18** bỏ vòng đặt sẵn trong `Runtime/UI/Screens/World/MapView.cs` và `MapViewSpec.SettleSteps`. Mọi bản đồ mới
   (đăng nhập, cổng, sau trận) rơi bằng vòng tick thường, camera `Follow()` bám theo từ chỗ của gói. Test trên lưới thật: M7 13, M24
   25, M1 (2024, 5) 11, M1 (593, 5) 31, M11 11, M12 17, M14 15 tick, đúng hàng chân; M1 (932, 544) đứng yên ở 864.
4. **#6** `Core/Map/PlatformBody.Sound.cs` (mới): bộ đếm rơi +2 mỗi tick ở trạng thái 6, phát `move_fall` khi qua 13 (tick 8), đặt
   lại khi đổi trạng thái; chạm đất `move_land_heavy` khi tốc độ ≥ 15, không thì `move_land` (`SpawnSpec.Sound`). `MapSounds.Play` +
   `Resources/MapExtraArt.asset` (clip `sfx_move_*`). Còn mở: game chọn biến thể nào (Unity lấy `_01`).
5. **#8** `CharacterRecord.flies` (mới) do `WornLook.ApplyWing` đặt khi có món `type == 4` ở bất kỳ ô; `PlatformBody.Flies` = `flies`
   hoặc có hình cánh (hình cánh của mình chỉ có khi mặc món loại 4, nên hai điều kiện trùng nhau trừ món loại 4 không có hình).
6. **#10** cờ bay có trước tick đầu: `MapView` không còn bước vật lý nào trước `ShowHero` → `Body.Apply`. Test: có cánh ở M1 (2024, 5)
   đứng ở đỉnh 8 suốt 40 tick.
7. **#11** biên độ 1 đơn vị đã rõ nhưng **chu kỳ vẫn ❓** (ba lời gọi `a_()` trong `sqir.e_` và một trong `sqcf.a`): **không làm**.
8. **#17b** `MapView.Gate.cs` (mới), `IMapEventSource.EnterGate` (`Runtime/App/IMapEventSource.cs`, mới) + `Games.Dev.MockMapEvents`:
   `GateNear` xét mỗi tick (như `sqir.N`), `EnterGate` → nguồn dữ liệu (thay gói 13) → `WorldScreen.Enter`. Phần **kích hoạt chưa
   chứng minh**: không tìm ra ai gọi `sqir.a(int)` và gói Map của remake không có `w, h` của bản ghi, nên tạm dùng hộp biển và chạm vào
   biển (xem tài liệu, mục Qua cổng).
9. **#19** bản offline giữ chỗ cũ qua `MapSpawn.Packet`; có server thì dùng `s2c/11` (không có mã mạng). **#21** hướng mặt:
   `MapSpawn.FacingRight` lưu ở `BeforeBattle`, dùng cho `Body` và hình nhân vật ở mọi bản đồ mới.
10. **#25** thanh trễ HP: chính là `HudHpLag` của 02 #37 (`s` = 12, `g −= 3`, `g ≤ f` thì ẩn; `HudInfoSpec.LagHold` 12, `LagStep` 3).
    Không sửa thêm; hiệu ứng trên đầu vẫn ❓.
11. **#24** không sửa: nằm trong `game-server/` (ngoài phạm vi). Cần server từ chối bình máu ngoài trận bằng "Vật phẩm không thể sử dụng!".

Không làm theo checklist, cần xem lại: **#5 camera −218.** `sqt.a(sqno)` đặt mép trên = `m.b − (cao >> 1)` (`sqt.n = (c >> 1, d >> 1)`,
06-map-mobs, code-sources), nên y = 5 cho −242, không phải 8 + 24 − 250 = −218. `Follow()` giữ công thức cũ.

Mock: `Editor/UiMock.MapSpawn.cs` (mới, một dòng gọi trong `UiMock.cs`), `Dev/MapSpawnPoses.cs`, `Dev/MockWing.cs`: `fix07:mock:M24+x=447+y=5+ticks=N`
(nhân vật mock mặc Cánh Quỷ, lơ lửng), thêm `+wing=0` để cởi cánh; `fix07:spawn:<world spec>+ticks=N` cho nhân vật cấp 15 của `world:`.
Lưu ý: các kịch bản `world:`/`mock-*` cũ viết y theo kiểu chân; nay y là đỉnh hitbox như game, nên nhân vật xuất hiện thấp hơn 48 đơn vị
rồi rơi/đứng theo lưới.

Kiểm: EditMode 411/411 (thêm `Tests/EditMode/SpawnFix07Tests.cs`: đổi chỗ, trạng thái đầu và tick 2, 7 cú rơi, đứng yên, có cánh, âm
thanh, mang trạng thái/hướng qua trận).

<a id="rea-tĩnh-0312"></a>

## REA tĩnh 03/12

Đọc lại ba mục ❓ còn lại bằng giả lập và trace, không cần game chạy. Bằng chứng ở `captures/evidence-static-rea/sr-map/` (`phys/`, `emu/`,
`jni/out/`). Phía remake chạy `Core/**/*.cs` của cây này bằng `dotnet` (`remake/`), lái như ứng dụng (`KeyFeed` → `KeyDown`/`KeyUp` → `Step`).

| # | Kết quả | Bằng chứng |
|---|---|---|
| 14 | ✅ Bộ chạy native theo khung (`nat_frames.py` của r7, đường phím thật `sqcf.a(int, sqlp)` 0x938f14 / `sqcf.a(int)` 0x93d550, bảng `sqfr.d`) trên M7, 6 kịch bản có cánh: giữ lên hay xuống ngay ở cột thang 50 thì bay thẳng 13 mỗi tick qua thang (trạng thái 1, không bám 2/8); từ đỉnh thang (y 192) giữ xuống thì bay xuyên thang; bay ngang qua thang không dừng; bay xuống tới mặt nền 576 thì về 0; giữ xuống + phải khi đã đứng thì đổi 0 ↔ 1 mỗi tick tại chỗ. Remake trùng từng tick cả 6 (`phys/cmp_fly.out`). Không sửa | `phys/s_fly.py`, `phys/nat_fly.json`, `phys/cmp_fly.out` |
| 16 | ❌ Giả lập `sqir.a(I)Z` 0xf70714 (bộ của r4 `a3/keys.py`, cổng `sqfu` hướng 1, phím 96, nhân vật đã qua mép): theo thứ tự `sqir.b = null`, `sqir.a(Z)` với `false` → `sqlp.d(false)` = `sqfk.d(Z)` 0xc5fe24 ghi `F = false` (~~`sqfa.a_` 0xc31af4 đọc `F` đầu hàm, nên hình nhân vật đứng yên~~ **sai**, xem dưới), gửi `sqnh.b(tên, 7)`, trả nút lệnh HUD (`sqag.a(sqd)`), `sqir.M()` (`aa = 1`), rồi mở hộp chờ `sqjk.a(Stage, sqjp)` với `sqjp.a(10)` (10 s) và `sqiz` làm việc khi hết giờ (`sqiz.run` 0xec9c10 gọi `sqir.z()`), cuối cùng `sqir.q = 1`. Hộp chờ là cùng lớp `com.g.e.sqjk` của tab Kỹ năng (ô quay 9212, chữ mặc định `sqjk.b`). Cảnh cũ vẫn vẽ (`sqiq.a(sql, II)` 0xead988 chỉ gọi `p.d(Z)` rồi `p.a(sql, II)` của cảnh hiện tại). Remake: `WorldScreen.EnterGate` lấy `MapData` đồng bộ từ nguồn rồi `Enter` ngay, không có hộp chờ. **Đã sửa (03/12, nhánh gate-wait):** xem [Chờ qua cổng](../events/06-map-mobs.md#chờ-qua-cổng). Đọc thêm: `q` = 1 chặn gửi lại (giả lập `gate_q2`), rời cổng thì `q` = 0 (0xf46a38/0xf46be0); `aa` không chặn vật lý hay phím; bản đồ tới thì `sqlf.a` → `com.f.sqa.x` tắt hộp; `s2c/1256` thì `sqlf.q` → `sqir.A` → `z()` rồi tắt hộp; hết 10 s (`sqjk.act`, giây, `h ≥ 10`) thì `sqiz` → `z()` (`aa` = 0, `q` = `N` ≠ null, `sqcf.b()`, `f(0)`, `F` = 1, trả nút HUD). **Sửa ghi chép:** `F` là của `sqlp` (kế thừa `sqfk`, không phải `sqfa`); chỉ `sqlp.d()` (gọi trong `J`) đọc nó, nên hình nhân vật không đứng yên. Remake không dừng hình | `emu/gate_wait.py`; `captures/evidence-gate-wait/`, `jni/out/sqir_aZ.short`, `sqfk_dZ.short`, `sqiq_a4.short`, `sqiz_run.short` |
| 25 | ✅ (phần hiệu ứng trên đầu) Vòng vẽ bản đồ `sqjl.a(sql, II, sqno)` 0xfffab4 chỉ vẽ chỗ đặt `f`, đồ rơi `i`, hai danh sách vật `h`/`j` (`sqkm`), người khác `d`, nhân vật `c` và mũi tên nhiệm vụ `k` (`sqmk`, "QuestArrow"). Hàm vẽ nhân vật `sqlp.a_(sql, II)` 0x1237ff4 chỉ vẽ thú (`w`), bóng/khung `ah`, thân (`sqlp.b` 0x123a0dc) và bóng chat (`v` = `sqkq`). Không có lớp nào vẽ số hay hiệu ứng khi HP đổi; remake cũng không. Thanh trễ HP đã sửa trước đây | `jni/out/sqjl_draw.short`, `sqlp_draw.short` |
