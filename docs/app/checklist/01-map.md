# Checklist lối chơi 1: bản đồ (bước 1–2, chỉ đọc)

Ngày 30/11. So bản Unity `games/` (cây làm việc hiện tại) với binary game 1.1.2
(`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx `captures/apk-1.1.2-vc9/jadx`). Bước này chỉ đọc và ghi lại, **không sửa mã**.

## Cách làm

- **Giả lập** (`giả lập`): chạy thẳng hàm native trong bộ giả lập unicorn `.claude/skills/mock-ui/scripts/jni/emu/`. Bản `emu.py` của skill
  chưa xử lý `native_jvm::utils::bastore/iastore/baload`, nên mảng tĩnh ghi bằng các hàm đó ra toàn 0. Phiên này dùng một lớp con nhỏ
  (`EmuX`) có thêm các hàm đó. Các kịch bản nằm trong scratchpad `checklist/map/` (`run_*.py`, `emux.py`), không đưa lên git.
- **r2** (`r2`) và **trace** (`trace`): đọc arm64 bằng `r2`, liệt kê lệnh gọi JNI bằng `jtrace.py`. Bản sao `jt/` trong scratchpad sửa một chỗ
  của `jtrace.py`: bỏ dòng tiêu đề `vaddr` của `r2 ir`, vì dòng đó làm script dừng với `com_mh_sqt_23`.
- **jadx** (`jadx`): hằng `static final`, hàm dựng Java.
- **Ảnh** (`ảnh`): mock `CLLT_MOCK_PROJECT=scratchpad/unity-npc/games mock.sh` được so bằng NCC (`scratchpad/slash/align.py`) với các khung tách
  từ `captures/atk1-2026-11-30/atk-noMob.mp4`.
- Đường dẫn remake tính từ `games/Assets/Games/`.
- Đơn vị: client (ô 48), y hướng xuống. `d(n)` = `sqjp.a(n)` = `floor(3n/2)` khi `sqjp.a()` = `sqfe.n` đúng. Giả lập
  `sqjp.d` (0x10208d4) cho ra `sqev.a(3n, 2)`: d(26) = 39, d(7) = 10, `sqjp.b()` = 48.
- Ảnh và video điện thoại có tên người chơi thật. Tài liệu này không chép lại tên nào.

Ký hiệu cột **Khớp?**: ✅ khớp · ❌ lệch (ghi người chơi thấy gì) · ❓ chưa chứng minh được (xem "Còn mở").

## 1. Nhân vật đi lại

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1 | Tick | `Core/Specs/PhysicsSpec.cs:6` 0,04 s | `sqes.a` = 0.04f, `b` = 40 ms | jadx `sqes.java` | jadx | ✅ |
| 2 | Giới hạn 2 tick/khung, trần 0,25 s, `fmod` phần dư | `Core/World/FrameTicks.cs:14-25` | dt 0,016×3 → 0, 0, 1 tick (dư 0,008); 0,1 → 2 (dư 0,028); 0,3 → 2 (dư 0,038); 1,0 → 2 (dư 0,008) | `sqes.a(F)` 0xbdbbe0 | giả lập | ✅ (cùng số) |
| 3 | Hitbox nhân vật | `PhysicsSpec.cs:17` 25 × 48 | `m = new sqno(A, B, sqjp.a(17), sqjp.b())` = 25 × 48 | `sqlp.java:173` | jadx | ✅ |
| 4 | Tốc độ chạy theo cấp | `Core/World/PlatformBody.cs:13-17` `floor(1,5·min(max(0,cấp)/10 + 7, 9))` → 10/12/13 | `sqlp.b(I)`: cấp −5, 0, 9 → 7; 10, 19 → 8; 20, 25, 99 → 9; `sqlp.c(sqcc)` đọc `sqcc.M`, gọi `b`, `sqjp.a`, nhân `sqlp.N` = 1 | `sqlp.b` 0x1234104, `sqlp.c` 0x1233408 | giả lập | ✅ |
| 5 | Lực nhảy theo cấp | `PlatformBody.cs:16` `min(max(0,cấp)/10 + 14, 16)` | `sqlp.e(I)`: 14 / 15 / 16 ở cùng các mốc; `sqlp.c` ghi `sqlp.a` = 14, 15, 16 cho cấp 5, 15, 30 | `sqlp.e` 0x12344a0 | giả lập | ✅ |
| 6 | Bảng hướng dx / dy (bay, 8 hướng) | `PhysicsSpec.cs:26-27` | `sqlp.b` = {0,0,0,0,−1,−1,−1,0,1,1,1}, `sqlp.c` = {0,−1,1,0,0,−1,1,0,0,−1,1} | clinit `sqlp` 0x1298f58 | giả lập | ✅ |
| 7 | Trạng thái 0–8 (đứng, chạy, thang, rời thang, chém, lên, rơi, chạm đất, bám thang) | `Core/World/MoveState.cs:4-15` | `sqlp.f(n)`: 0/7 → hình đứng/rơi, 1 → chạy, 2/8 → `sqcq` (thang), 4 → chém | `sqlp.f` 0x124b1e0 | giả lập (kịch bản `mapchar/t15.py`) | ✅ |
| 8 | Nhảy: đầu đi qua được (bit 0x08) ở hàng `m.b − 3` | `PlatformBody.cs:120`, `Walk.cs:14` (`HeadAi` −33 + 30) | hàng `(m.b + ai + d(20))/48` | `sqcf.a` 0x8da148, nhánh 5 0x8dc6ec | r2 (đọc 30/11, không đọc lại trong phiên này) | ✅ |
| 9 | Lên: `q += l; y −= d(q) − d(q cũ); l −= 1`, l = 0 → rơi | `Walk.cs:48-56` | như cột remake | nhánh 5 0x8dc6ec | r2 | ✅ |
| 10 | Rơi: bắt đầu 1, +2 mỗi tick, trần = lực nhảy | `Walk.cs:57-63`, `PhysicsSpec.cs:9-10` | `sqlp.f(6)` đặt `l = 1` (0x1253bdc); `m.b += d(l); l += 2; l = min(l, a)` | 0x8de020, 0x8e1b7c, 0x8e6098 | r2 | ✅ |
| 11 | Chạm đất (dốc lên, dốc xuống, đất khi `rP ≠ rF`, dò `d(5)` = 7 từ hai mép) | `Walk.cs:75-88` | như cột remake | 0x8e852c…0x8ff574 | r2 | ✅ |
| 12 | Đứng / chạy trên đất: dò ô ở hàng chân, cột `m.a + 7` và `m.a + m.c − 7` | `Walk.cs:33-46`: `Surface(...)` trong khoảng **±20** (`PhysicsSpec.Snap`) | không có khoảng bám ±20; xét ô hàng chân, rồi nhánh dốc riêng theo `i` | 0x8fa38c…0x9063c4, chạy phải 0x90c2b4 | r2 | ❌ ([REA tĩnh 03/12](#rea-tĩnh-0312)): lệch thấy được khi đi lên/xuống dốc; chưa sửa |
| 13 | Chạm đất giữ 1 tick | `PhysicsSpec.cs:11` `LandTicks` = 1 | `sqlp.a_()` chạy trước vật lý, đổi 7 → 0 | `sqlp.a_` 0x123c048, `sqir.e_` gọi ở 0xf2676c trước `sqcf.a` 0xf293ec | r2 | ✅ |
| 14 | Tường khi đi ngang (`sqt.h`/`sqt.g`, bit 0x01/0x02/0x40), trên không chỉ chặn | `Core/World/PlatformBody.Walls.cs:7-48` | `sqt.h` 0x7381f0, `sqt.g` 0x737e9c; trên không cờ đẩy = 0 (0x934758) | như cột binary | r2 | ✅ |
| 15 | Bảng hình nhảy (động tác 3) | `Core/Specs/MotionSpec.cs:12` `JumpUp` {0,0,0,1}, giữ bước cuối | `sqhq.g` = {{0,0,0},{1}} | clinit `sqhq` 0xe22e4c | giả lập | ✅ |
| 16 | Bảng hình rơi / chạm đất (động tác 4) | `MotionSpec.cs:12` `FallDown` {0,0,1}, `Landing` {2} | `sqem.g` = {{0,0},{1,1},{2,2}} | clinit `sqem` 0xbc5ddc | giả lập | ✅ |
| 17 | Bảng hình đứng (thở) | `MotionSpec.cs:7` 10 × 0 rồi 8 × 1, lặp | `sqci.a` = {{10×0, 8×1}, {1}} | clinit `sqci` 0x96add8 | giả lập | ✅ bảng và lặp ([REA tĩnh 03/12](#rea-tĩnh-0312)): hàng 0 quay vòng, không sang hàng {1} |
| 18 | Bảng hình chạy | `MotionSpec.cs:8` 6 bước × 3 tick | `sqci.c` = {{0,0,0,1,1,1,…,5,5,5},{0}} | clinit `sqci` 0x96add8 | giả lập | ✅ |
| 19 | Hình nhân vật chạy theo tick | `Runtime/UI/Common/CharacterRig.cs:189-221` lấy bước theo `GameClock.UnscaledTimeAsDouble` (giờ thực) | `sqfa.a_()` tăng bước trong vòng tick (tối đa 2 tick/khung) | `sqfa.a_` 0xc31af4 | r2 | ❌ nhẹ: khi máy giật, hình nhảy cóc nhiều bước; bước đổi lệch nhịp với vật lý tới 1 tick |
| 20 | Thang: bám (6 tick), leo bằng tốc độ chạy, ra khỏi thang khi đầu hết thang (`d(10)` = 15), lùi `f/3` | `Core/World/PlatformBody.Ladder.cs:14-114`, `Core/Specs/LadderSpec.cs:6-10` | `sqcq.g` = {{0,0,0},{1,2,3,1,2,3}}; `sqlp.c_` 0x8eced8; nhánh 2 0x8dc3ec, nhánh 3 0x8dc574 | clinit `sqcq` 0x9a96bc | giả lập (bảng) + r2 (luồng) | ✅ |
| 21 | Bước ra khỏi thang sang ngang: ±16 rồi rơi | `LadderSpec.cs:8` 16 | `sqlp.c_(m.a ∓ 16)`, `sqlp.d(6, 4/8)` | nhánh 2 0x8dc3ec | r2 | ✅ |
| 22 | Hình thang của mình (động tác 5, bước 1–3 khi leo, 0 khi rời) | `PlatformBody.Ladder.cs:11`, `Runtime/UI/Screens/World/MapView.cs:108-112` | `sqcq.g[1]` = {1,2,3,1,2,3}, `g[0]` = {0,0,0} | 0x9a96bc | giả lập | ✅ |
| 23 | Bay bằng cánh: bật khi có món loại 4, 8 hướng bằng tốc độ chạy, không rơi | `Core/World/PlatformBody.Fly.cs:9-81` (`Flying = wing ≠ 0`) | `sqcc.b()` đặt `ak` (0x8cdd28); `sqlp.t` chép `ak` (0x124b738); trạng thái 1 `sqlp.e(b[k]·i, c[k]·i)` (0x926bc8); chỉ `f(6)` khi `!t` (0x905c38) | như cột binary | r2 | ✅ |
| 24 | Bay: nhả hết phím | `PlatformBody.Fly.cs:27-32` về đứng (trạng thái 0) | chưa đọc nhánh này | `sqcf.a` 0x8fcb48…0x8ff090 | — | ✅ ([REA tĩnh 03/12](#rea-tĩnh-0312), 07 #12): nhả hết phím thì về 0 ngay tick đó, giữ y |
| 25 | Cờ lên giữ tới tick sau, xoá sau nhảy (`sqcf.e[0]`) | `PlatformBody.Keys.cs` (`KeyDown`, `KeyUp`), `PlatformBody.Walk.cs` (`ConsumeUp`) (vòng 6; trước là `_upLatch`) | nhả phím xoá cờ ở `sqcf.a(int)` 0x93d550; nhảy xoá ở 0x8f54fc. Bước 3: bấm lên còn đặt bộ đệm 6 tick `sqcf.l` (`sqmi.a()`), nhảy xét `sqcf.b(sqlp)` = `!sqlp.t && l.b()` | như cột binary; `sqcf.a(int, sqlp)` 0x938f14, `sqcf.b(sqlp)` 0x942ac0, gọi ở 0x901de0 | r2 + giả lập (bước 3) | ✅ → ❌ (sửa sau bước 3) |
| 26 | Joystick 8 cung | `Core/Specs/StickSpec.cs:10-12` bắt đầu {330,30,70,110,150,210,250,290}, rộng {60,40,40,40,60,40,40,40}, phím {8,9,1,5,4,6,2,10} | `sqct.i/j/k` cùng số; phím ảo `D` = {−1,−2,−3,−4} | clinit `com.g.t.sqct` 0x37c3ccc | giả lập | ✅ |
| 27 | Chỗ xuất hiện: rơi xuống từ y của gói Map | `Runtime/UI/Screens/World/MapView.cs:72-74` chạy tới 500 tick ngay lúc dựng (`MapViewSpec.SettleSteps`), nên hiện ra đã đứng trên đất | chưa thấy vòng "đặt sẵn" nào; nhân vật bắt đầu ở trạng thái rơi | `sqir.J` 0xee3c40 | — | ❌ → đã sửa (07 #2–#4, verify2 B1 PASS; [REA tĩnh 03/12](#rea-tĩnh-0312)) |

## 2. Camera và làm mượt

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 28 | Khung camera = cả stage (500 cao), giữa hitbox | `MapView.cs:170-183` (`ViewBottomBar` 0) | `sqt.n = (c >> 1, d >> 1)`, cao `sqfr.f − (sqag.g ? 17 : 0)`, `sqag.g` = false | `sqt.a(sqno)` 0x72e6bc, 0x71f1d8, 0x720d20 | r2 | ✅ |
| 29 | Kẹp ngang: quá phải → `C − rộng`, rồi âm → 0 | `MapView.cs:176-177` | như cột remake | 0x72e6bc | r2 | ✅ |
| 30 | Kẹp dọc: dưới tối đa `D − h + B`, trên tối thiểu `−h/2` | `MapView.cs:178-181` | `sqjf.a5(y, 1104, 500, 110, 250)`: −300 → −250; 900 → 714; 100, 700 giữ | `sqjf.a5` 0xfdb470 | giả lập | ✅ |
| 31 | `B` (camera xuống quá đáy) | `Runtime/UI/Specs/MapViewSpec.cs:19` 110 | `sqjf.a2(false, n)` = 110 (ngang); `(true, n)` = **140 + max(0, n)** (dọc), `n = max(0, round(H·60/889) − 60)` với H = cao khung camera (sửa giá trị sau bước 3) | `sqjf.a2` 0xfdaee0, `sqag.a(F)` 0x36a1db8 | giả lập | ✅ ngang; ❌ dọc: remake luôn 110, game từ 140 trở lên khi chơi dọc |
| 32 | Làm mượt nhân vật (`sqlp.ad`) | `Runtime/UI/Screens/World/MapView.Motion.cs:14-39`, `Core/World/PetSmoothing.cs:30-32` | `sqsp.a(cũ, mới, α, 96)`: (100,106,0,25) → −4; (…,0,5) → −3; (100,95,0,3) → 4; α −1 → −6; α 1 → 0; lệch 200 → 0 | `sqsp.a(IIFI)` 0x1932934 | giả lập | ✅ |
| 33 | Ngưỡng làm mượt | `Core/Specs/DecorSpec.cs:108` 96 | `sqsp.a()` = 2 × `sqjp.b()` = 96 | `sqsp.a()` 0x193271c | giả lập | ✅ |
| 34 | Làm mượt camera (`sqt.r`) | `MapView.Motion.cs:27-33` | `sqt.c`/`sqt.b(sql,II)` gọi `a(IFIJ)`, `b(IFIJ)` của `sqsq` | 0x728c70, 0x72b5d4 | trace | ✅ |
| 35 | Dải trời trên cùng khi stage > 600 | `MapView.cs:222-224` (`SkyBandFrom` 600, `SkyBandTrim` 590) | `sqt.l = cao − 590` khi cao > 600; màu điểm ảnh trên-trái của nền xa | `sqt.b(sql,II)` 0x726218 | r2 | ✅ |

## 3. Chém trên bản đồ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 36 | Bảng 9 tick, 4 bước | `MotionSpec.cs:9` {0,0,1,1,2,2,3,3,3} | `sqci.b` = {{0,0,1,1,2,2,3,3,3} × 2} | clinit `sqci` 0x96add8 | giả lập | ✅ |
| 37 | Hết chém sau 9 tick, về đứng | `Core/World/PlatformBody.Attack.cs:44-49` | `sqfa.c_` so bước với độ dài − 1; `sqlp.a_` gọi `f(0)` | 0xc357b4, 0x123e4c0 | r2 | ✅ |
| 38 | Chỉ chém khi đứng / chạy; trên không, chạm đất, đang chém → đệm; thang → chỉ `sqcf.b()` | `PlatformBody.Attack.cs:15-33` | phím 95: trạng thái 0, 1 → `sqcf.a(sqlp)`; 4, 5, 6, 7 → `sqcf.m.a()`; 2, 3, 8 → `sqcf.b()` | `sqcf.a(int, sqlp)` 0x938f14 | giả lập | ✅ |
| 39 | Đệm chém 6 tick | `PhysicsSpec.cs:32`, `PlatformBody.Attack.cs:51-59` | `sqmi.a()` đặt 6; `c()` 6 → 5 … → 0, rồi giữ 0; `b()` = còn > 0; `clear()` → 0 | `sqmi` 0x1349578 / 0x1349f10 / 0x1349b78 / 0x1349878 | giả lập | ✅ |
| 40 | Hộp đánh 39 × 48 | `Core/Specs/AttackSpec.cs:9` | `n = new sqno(A, B, sqjp.a(26), sqjp.b())` = 39 × 48 | `sqlp.java:174` | jadx | ✅ |
| 41 | Chỗ hộp đánh: phải `m.a + 25`, trái `m.a − 39`, đỉnh `m.b` | `Core/World/MapAttack.cs:13-17` | `sqlp.f(4)` với m = (462, 528): cờ lật 2 (quay phải) → n = (487, 528); cờ 0 → (423, 528) | `sqlp.f` 0x124b1e0 | giả lập | ✅ |
| 42 | So hộp: mép chạm không tính, rộng/cao < 1 không giao | `MapAttack.cs:22-24` | `sqno.a(o)` → `b(a,b,c,d)` | 0x16a0528 → 0x16a0eac | r2 | ✅ |
| 43 | Hitbox quái: rộng `C − d(12)` = C − 18, cao `d(20)` = 30, ở đáy hộp | `AttackSpec.cs:10`, `Core/Specs/MobSpec.cs:17` | hàm dựng `sqkf` đặt tạm `b(A, B, C − 12, 20)`; ngay sau đó `sqir.a18` (sinh quái) đặt lại `kf.b(A, B, C − d(12), d(20))` = C − 18, cao 30 (sửa lời giải thích sau bước 3, giá trị không đổi) | `sqkf.a(sqkh, sqcc, Texture)` 0x10480a0; `sqir.a18` 0xf129c0 (`mov w8, 0xc`), 0xf12b30 (`mov w9, 0x14`), gọi 0xf12ddc | giả lập + r2 | ✅ |
| 44 | Lệch x của hitbox quái theo hướng (+3 phải / +15 trái) | `AttackSpec.cs:10` | chưa đọc được trong code (số lấy từ Frida 30/11) | `sqkf.a_()` 0x10579dc | — | ❓ → ❌ (sửa sau bước 3) |
| 45 | Thử trúng sau vật lý trong mỗi tick | `Runtime/UI/Screens/World/MapView.Motion.cs:23-31` (`HeroStepped` → `CheckAttackHit`) | `sqir.e_`: quái đi 0xf24110 → `sqlp.a_` 0xf2676c → vật lý 0xf293ec → thử hộp 0xf30620 → chọn 0xf31a38 | `sqir.e_` 0xf19ea8 | r2 (theo thứ tự địa chỉ gọi) | ✅ |
| 46 | Quái đi trước nhân vật trong cùng tick | quái đi theo bộ đếm riêng `Runtime/UI/Screens/World/MapEntities.cs:80` (sau pha nhân vật) | quái đi (0xf24110) trước `sqlp.a_` và vật lý | `sqir.e_` 0xf19ea8 | r2 | ❌ nhẹ: lúc thử hộp đánh, quái có thể lệch 1 tick (3–6 đơn vị) |
| 47 | Khung từng lớp + chỗ đặt, nữ, quay phải, vũ khí 83100 +6 hệ Lôi (4 bước) | `CharacterRig` + `.meta`; mock `attack:0/2/4/6` | video `f020`–`f023` | — | ảnh: NCC đường chéo 0,51 / 0,71 / 0,58 / 0,58, ô sai bước ≤ 0,39; cả 4 cùng độ lệch (−340, +229) như lúc đứng `f018` | ✅ |
| 48 | Vệt smear khi chém (khung `smear` của `wfx`) | `Runtime/UI/Common/WeaponFxView.cs` | trong khung `f021` | — | ảnh (NCC 0,71 gồm cả vệt) | ✅ |
| 49 | Nam, kiếm gỗ 89900, quay phải / trái; các vũ khí khác | mock `attack:N:…+gender=0+weapon=89900` dựng được (vệt cam là khung của tấm 89900) | không có video | — | — | ❓ cần quay video |
| 50 | Cánh khi chém: động tác 2, giữ 2 tick, lặp | `Core/Art/FxSheet.cs:35,79` (đọc cờ lặp từ tệp), `Core/Specs/DecorSpec.cs:9` | bộ đọc `.fx` của game `sqdu.a` trên 130099 và 130199: động tác 2 có `e` = 1 (lặp), `f` = 2 (giữ) | `sqdu.a(byte[])` 0xaff9f4 | giả lập | ✅ (giải được mục mở "8 tick so với 9 tick": lặp lại bước 0 ở tick 8) |

## 4. Hiệu ứng vũ khí

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 51 | Mã hiệu ứng theo cấp + hệ | `Core/Art/WeaponFx.cs:15-20` | `sqi.a(cấp, hệ, bật)`: +0…+4 → 0; +5…+8 → 5/6/7 (lửa/sét/băng), 4 (không hệ); +9…+12 → 9/10/11/8; +13, +14 → 13…; +15 → 17/18/19/16; +16 → 49/50/51/48; tắt → 0 | `af.sqi.a` 0x23610b8 | giả lập | ✅ |
| 52 | Bảng bậc theo cấp +0…+16 | `Core/Specs/WeaponFxSpec.cs:6` | `q.sqe.d` = {0,1,1,1,1,2,2,2,2,3,3,3,3,4,4,5,5} | clinit `q.sqe` 0x1d4c700 | giả lập | ✅ |
| 53 | Màu quầng theo bậc | `WeaponFxSpec.cs:11` 46B0FF, C864FF, FFB028, FF562E | `af.sqh.b` = {0, 0x46B0FF, 0xC864FF, 0xFFB028, 0xFF562E} | clinit `af.sqh` 0x235dd80 | giả lập | ✅ |
| 54 | Độ đục quầng | `WeaponFxSpec.cs:12-13` {0, 0,7, 0,8, 0,9, 1} × 0,8 | `af.sqh.c` = {0, 0,7, 0,8, 0,9, 1} | 0x235dd80 | giả lập | ✅ |
| 55 | Nhịp quầng (bậc ô 4, 5) | `WeaponFxSpec.cs:15-22` (48 số, làm tròn 3 chữ số) | `q.sqe.l` = {F,F,F,F,T,T}; `q.sqe.m` 48 số, lệch tối đa 0,0004 so với remake | 0x1d4c700 | giả lập | ✅ |
| 56 | Tên hệ | `WeaponFxSpec.cs:7` | `af.sqh.a` = {"fire", "lightning", "frost"} | 0x235dd80 | giả lập | ✅ |
| 57 | Sao +16: pha, nhịp, cỡ | `WeaponFx.cs:39-52` | `af.sqh.a(T,trễ,2,4,0,5)`: (1,0) → −1, (0,3; 0) → 0,6, T − trễ âm thì cộng chu kỳ; `a(p)` = sin(πp) (0,25 → 0,70711); cỡ (46; 1; 1) → 46, (46; 0,5; 0) → 8,05 | 0x235afe4, 0x235b1a8, 0x235b488 | giả lập | ✅ |
| 58 | Hiệu ứng vũ khí của người khác theo cài đặt | `Runtime/UI/Screens/World/MapPlayers.cs` (`MapPlayerLayer.Update` đọc `HudPrefs.OtherWeaponFx` mỗi khung, `PlayerView.WeaponFx` đổi mã ngay; đồ đổi thì `PlayerView.Restyle`); test `MapPlayersTests.Others_weapon_fx_follows_the_setting_every_draw_and_a_gear_change_restyles_in_place` | `af.sqi.a(sqcc)` chỉ bật cho người khác khi `sqlr.l()`; hàm này được gọi **mỗi lần vẽ** (`sqci.a(sql,FFIZI)` 0x95fccc); mình luôn bật | 0x235f1b0 | r2 (đọc 30/11) + trace (bước 3) + REA 02/12 | ✅ (sửa 02/12: áp dụng ngay cho người đang có, đồ thật từ server) |

## 5. Cánh, hào quang

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 59 | Động tác cánh theo trạng thái: đứng 0, chạy 1, chém 2 | `Core/Specs/DecorSpec.cs:9-12` | `sqlp.f(n)` luôn gọi `sqew.b_(0)`, rồi `b_(1)` khi n = 1, `b_(2)` khi n = 4; n = 2, 7, 8 chỉ `b_(0)` | `sqlp.f` 0x124b1e0 | giả lập (`mapchar/t15.py`) | ✅ |
| 60 | Giữ tick: động tác 0, 1 giữ 8; động tác 2 giữ 2; cả ba lặp | `FxSheet.cs:29-35` đọc `Extra`/`Loop` | `sqdu.a`: động tác 0 `f` 8 `e` 1, động tác 1 `f` 8 `e` 1, động tác 2 `f` 2 `e` 1 (cả 130099 và 130199) | 0xaff9f4 | giả lập | ✅ |
| 61 | Ẩn cánh khi nhảy, rơi, thang | `DecorSpec.cs:12` (`Hidden` cho động tác ≥ 3) | `sqlp.a(sqcc)` chỉ gắn `sqew` vào `e`, `U`, `f` | 0x121f800 | r2 (đọc 30/11) | ✅ |
| 62 | Thứ tự vẽ: cánh → 5 lớp → hiệu ứng vũ khí → hào quang | `Runtime/UI/Common/RigDecor.cs` | `sqci.a_`: `w.e(lật)`, `w.a_`, `sqci.b`, `v` | `sqci.a_` 0x951314 | r2 (đọc 30/11) | ✅ |
| 63 | Hào quang: không lật, x = khung + d(13) / d(3) khi lật, y = khung + L/3 | `Core/Art/DecorLayout.cs:8-13`, `DecorSpec.cs:21-23` | `sqjp.a(lật ? 3 : 13)` = 19 / 4; y = 81/3 = 27 | `sql.a_` 0x6ff280, `sqjp.a` 0x101feb4 | giả lập (`sqjp.a`) + r2 | ✅ |
| 64 | Kiểu hào quang 1–4 → phần 9110–9112 | `DecorSpec.cs:18-20` | `sql.f(n)` = `sqdw.a(9109 + n)`; hàm dựng Java: 4 → phần 3 + phần 2 | `sql.f` 0x6fc568, jadx `com/mh/sql.java` | jadx | ✅ |

## 6. Tên và thẻ sứ quân

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 65 | Chỗ tên: giữa khung (x + 42), đỉnh `y − b() − 10`, căn 1 | `Core/Art/CharacterLabelLayout.cs:21-23`, `Core/Specs/LabelSpec.cs:7-9` | `sqlp.b(sql, 500, 300)` vẽ tên ở (542, 273, căn 1) khi `b()` = 17 | `sqlp.b(sql,II)` 0x1292fa4 | giả lập | ✅ |
| 66 | Màu: của mình CYAN, người khác giữ màu đang đặt (trắng) | `LabelSpec.cs:11-12` | `u` = 0: `setColor(CYAN)`, vẽ, `setColor(WHITE)`; `u` = 1: vẽ luôn | 0x1292fa4 | giả lập | ✅ |
| 67 | Phông chelthmsd14, cao dòng 17, bóng (0,0,0,0,75) lệch 2 ở cỡ 48 | `LabelSpec.cs:9-14`, `Runtime/UI/Specs/CharacterLabelSpec.cs:8` | `sqey.p` (jadx), `com.a.sqd.b()` = (int)(lineHeight × 1,2) | 0x6c84fc | jadx + r2 | ✅ |
| 68 | Nâng chữ −0,5 (`TextRaise`) | `CharacterLabelSpec.cs:6` | không có trong game: bù khác biệt phông TTF / msdf | — | — | ❓ (`sqg.a` đặt nét chữ theo y chưa đọc) |
| 69 | Thẻ sứ quân: cờ ở `cx − (rộngChữ + 24)/2` | `CharacterLabelLayout.cs:29-31` | `sqag.a(542, 40)` = 510 | `sqlp.c(sql,II)` 0x1296694 | giả lập | ✅ |
| 70 | Thẻ sứ quân: hàng `y − max(20, b())`, cờ và chữ căn giữa hàng, màu FFD660 | `CharacterLabelLayout.cs:25-35`, `LabelSpec.cs:13` | `sqag.c/d/e` gọi một hàm tĩnh chưa giải được trong giả lập; `setColor(sqlp.af)` có | 0x1296694 | giả lập (một phần) | ❓ (phần dọc chưa chạy hết) |

## 7. Quái

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 71 | Tốc độ đi `d(2…4)` = 3, 4, 6 mỗi tick | `Core/World/MapEntities.cs:84` | `kf.i = d(sqtf.a(2, 4))` | 0xf13228 | r2 (đọc 30/11) | ✅ |
| 72 | Hệ số tốc độ | `Runtime/UI/Specs/MapEntityViewSpec.cs:15` `MobSpeedScale` = 0,75 | không có, quái đi đủ tốc độ | `sqkg.a` 0x1065edc | r2 | ❌ cố ý (yêu cầu ngày 30/11): quái đi chậm hơn game 25 % |
| 73 | Hướng đi `{0,0,−1,1}` (trái 2, phải 3) | `MobSpec.cs:15-16` | `sqkf.a` = {0,0,−1,1}, `sqkf.b` = {−1,1,0,0} | clinit `sqkf` 0x1063e80 | giả lập | ✅ |
| 74 | Làn: hàng `(B + D − d(5))/48`, cột mép trước của hitbox, ô khác 0 thì quay đầu; ô 2 coi như mở | `MapEntities.cs:90,108-119` | `sqkg.a`; lớp 3 đổi 2 → 0 lúc vào bản đồ | 0x1065edc, 0xee6680…0xee6e30 | r2 (đọc 30/11) | ✅ |
| 75 | Quay đầu: chỉ lật hình (`sqfa.e(2)` khi sang phải) | `MapEntities.cs:121` | `kf.e(h)`: `h = 3` → `x = 2` → `sqfa.e(2)` | `sqkf.e(I)` 0x105b7b4 | giả lập | ✅ |
| 76 | Quay đầu đặt lại nhịp hình | không đặt lại | `kf.c(0, h)` = `e(h)` rồi `b(0)`: `sqfa.b_(0)` và `g(0)` (về bước 0) | `sqkf.c` 0x1057558, `sqkf.b(I)` 0x1055fc4 | giả lập | ❌ nhẹ: trong game, mỗi lần quay đầu hình đi bắt đầu lại từ bước 0 |
| 77 | Nhịp hình đi lúc vào bản đồ | `Runtime/UI/Screens/World/MapEntities.cs:330` lệch `chỉSố × 7` tick mỗi con | mỗi con `b(0)` → `g(0)` lúc sinh; mọi con tick cùng nhịp (`kf.a_()` → `sqfa.a_()`) | 0x1055fc4, `sqkf.a_` 0x10579dc | giả lập | ❌ nhẹ: trong game, quái sinh cùng lúc bước cùng nhịp; remake cho lệch nhau |
| 78 | Bị đánh: dừng đi, hình động tác 1 từ bước 0 | `Core/Specs/MobSpec.cs:9`, `Runtime/UI/Screens/World/MapEntities.cs:328-329` | `kf.b(1)`: `m = 1`, `sqfa.b_(1)`, `g(0)` | 0x1055fc4 | giả lập | ✅ |
| 79 | Làm mượt khi vẽ quái | không có: quái vẽ ở vị trí tick | vòng vẽ `sqjl.a(sql,II,sqno)` đọc `sqfr.b`, `sqfr.c`, gọi `sqjl.a(sqfk, F, I, J)` / `b(…)` cho từng vật trong khung camera; hàm này ép kiểu `sqlp` hoặc `sqkf` rồi gọi `a(FIJ)I` (quái có `sqsq w`) | 0x1003094…0x1004400, `sqjl.a` 0x10077c0 | trace | ❌ thấy được: quái nhích từng 3–6 đơn vị mỗi 40 ms (giật ở 60 khung/s); game vẽ mượt |
| 80 | Nhãn: hộp `(A + C/2 − (N + 17)/2, B + J − O/2, N + 17, O)` | `Core/World/MapEntities.cs:145-149` | `sqkf.a_(sql, −900, −500)` với A 1000, B 600, J −8, O 17, N 50: NinePatch (94, 84, 67, 17); `y` = C/2 = 27 (init) | `sqkf.a_` 0x104e4a0 | giả lập | ✅ |
| 81 | Ô hệ: `(trái, đỉnh + (O − 15)/2)`, chỉ số `c >> 1` khi c ≤ 5; tên ở trái + 17, căn 8 | `MapEntities.cs:141`, `Runtime/UI/Screens/World/MapEntities.cs:338-343` | `sqds.b(sql, 94, 85, 1)`; tên `(111, 84, 8)` | 0x104e4a0 | giả lập | ✅ |
| 82 | Màu tên: g = 1 đỏ, g = 2 vàng, không thì CYAN khi cấp quái − cấp mình ≥ 5, còn lại trắng | `Core/Specs/MobSpec.cs:47` `BossKind` = 2 → đỏ, `EliteKind` = 1 → vàng; dữ liệu `MapEntities.json` cho mọi quái `kind` 0, boss 2 (`src/cli/export-map-entities.ts:92,101,105`) | init: g 1 → RED, g 2 → GOLD, g 0/3 → CYAN khi chênh ≥ 5, còn lại WHITE. `s2c/43` bắt được: Chỉ Huy Sơn Tặc có `g` = 2 | `sqkf.a(sqkh,…)` 0x10480a0 | giả lập | ❌ thấy được: tên Chỉ Huy Sơn Tặc hiện trắng/xanh thay vì vàng; hai hằng đảo nhau so với binary (boss vẫn đỏ chỉ vì bản xuất đặt 2) |
| 83 | Dấu chọn `iconfocus`: đáy-giữa ở `(A + C/2, B + J − 15)`, không nhún | `Runtime/UI/Screens/World/MapView.Attack.cs:163-166`: đáy ở `B + J − 8 − 9` = B + J − 17 | `sqj.b(sql, sqh.q, 127, 77, 33)` với B + J + y = 92: đáy = B + J − 15, không đổi theo O (17 hay 25) | 0x104e4a0 | giả lập | ❌ nhẹ: dấu cao hơn game 2 đơn vị (≈ 4 px) |
| 84 | Cỡ `iconfocus` | `Runtime/UI/Specs/AttackViewSpec.cs:10` 32,5 × 23,5 | ảnh ×2 65 × 47, vẽ nửa cỡ | — | ảnh (`s11.png` đo 31 × 21) | ✅ |
| 85 | Hình đặt ở `B + e()` = B + 3 | `MapEntities.cs:327` (`SpriteDrop` 3) | `e()` = K = 3 | `sqkf.e` 0x1052ca8 | r2 | ✅ |
| 86 | Lớp vật dời +7 | `Core/Specs/MapEntitySpec.cs:6` | chưa thấy trong code | — | — | ❓ → ✅ (sửa sau bước 3) |

## 8. Đổi mục tiêu

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 87 | Thứ tự: người chơi → NPC (loại 2) → quái → đồ rơi | `MapView.Attack.cs:80-105`, không có đồ rơi | `sqlp.i()` duyệt `sqjl.d`, `sqjl.f`, `sqjl.g`, `sqjl.i` | 0x126dcb8 (0x126e8e4, 0x1274298) | r2 | ❌ thiếu đồ rơi (remake chưa có đồ rơi trên bản đồ) |
| 88 | Khung camera thu 10 mỗi phía, tính cả mép | `MapAttack.cs:58-72`, `AttackSpec.cs:15` | so ≤ hai đầu `[|cam| + 10, |cam| + W − 10]` | 0x126f130…0x126f694 | r2 | ✅ |
| 89 | Điểm người chơi (mép trái hitbox, chân − 81) | `MapAttack.cs:74-75` | `sqlp.a_(x, y)`: `B = m.b + m.d − D`, `ai` = −33 | 0x125c7f8 | r2 (giả lập 30/11) | ✅ |
| 90 | Điểm NPC `(sqjn.d, sqjn.e)` | `MapAttack.cs:81-82` | công thức `jn.d` khớp ảnh s0s; bộ đọc `s2c/11 → sqjn` chưa tìm thấy | — | ảnh | ✅ |
| 91 | Thẻ quái `tên lv cấp`; NPC tên; người chơi `tên lv cấp: máu/máuMax` | `MapView.Attack.cs:19-29`, `MapAttack.cs:77-79` | `sqlp.j()` | 0x1279d7c | r2 | ✅ |
| 92 | Nhóm nghìn bằng dấu chấm | `Core/World/GameText.cs:9` | `sqte.a(J, ".")`: 999 → "999", 1000 → "1.000", 1234567 → "1.234.567"; mọi số < 1000, kể cả số âm, trả `String.valueOf`: −1000 → "-1000" | 0x1961998 | giả lập | ✅ → ❌ nhẹ (sửa sau bước 3) |
| 93 | Tự chọn: mép phải 60, bỏ chọn 96 | `AttackSpec.cs:12-14` | code có `m.a ∓ 80`, `m.b ± 30`; số 60 / 96 chỉ đo bằng Frida | `sqlp.o()` 0x127dea0 | r2 (một phần) | ❓ → ❌ (sửa sau bước 3) |

## 9. NPC và cổng

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 94 | Chỗ NPC: `A = jn.d + (48 − C)/2`, `B = jn.e + 16 + 48 − D` | `Core/World/MapEntities.cs:16-20` | như cột remake | `sqkv.a(sqjn)` 0x10a608c, 0x10a63d4…0x10a6704 | r2 + ảnh (s0s: 480,5 so với 480) | ✅ |
| 95 | Tên NPC GOLD, giữa, đỉnh `B − 20` | `MapEntities.cs:24`, `MapEntitySpec.cs:12` | `sqey.p.setColor(GOLD)`, `a(g, tên, A + C/2, B − 20, 1)` | 0x10ab2c8 | r2 | ✅ |
| 96 | Dấu hỏi nhiệm vụ đáy ở B − 10; ảnh chọn ở `B − (quest ? cao + 10 : 15)` | `MapEntities.cs:26`, `MapEntitySpec.cs:13-14` | `sqkv.h()` | 0x10adb90 | r2 | ✅ → ❌ thiếu (sửa sau bước 3) |
| 97 | Biển cổng: mép trái / phải theo nửa bản đồ, tên ở `B + round(D·11/32) − 11` | `MapEntities.cs:39-47` | `sqfu.c(a, b)` | 0xce70a0 | r2 | ✅ |
| 98 | Vòng xoáy 9206, tên vàng ở `B − 64` | `MapEntitySpec.cs:22-23` | `sqii.c` = 64 | 0xe7d840 | r2 | ✅ → ❌ thiếu (sửa sau bước 3) |

## 10. Người chơi khác

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 99 | Trễ 200 ms, nội suy thẳng | `Core/World/PlayerTrack.cs:36`, `DecorSpec.cs:116` | `sqmu.a` = 200 | jadx `sqmu.java:12,61` | jadx | ✅ |
| 100 | Chỉnh thời điểm cập nhật (`sqmu.b`, hằng 120, 60, 16, 40) | dùng thẳng thời điểm gói | chưa đọc | `sqmu.b` 0x13bd714 | — | ❓ → ❌ (sửa sau bước 3) |
| 101 | Hình khi người khác ở thang (trạng thái 2, 8) | `PlayerTrack.cs:72-73` dùng `LadderHold` {0,0,0}: luôn bước 0 | `sqlp.f(2)`, `f(8)` đặt `d = sqcq`, hàng `g[1]` = {1,2,3,1,2,3} | 0x124b1e0, 0x9a96bc | giả lập | ❌ thấy được: người khác trên thang đứng ở tư thế rời thang, không có tư thế leo |
| 102 | Người khác ở trạng thái 3 (rời thang) | `PlayerTrack.cs:62,74`: rơi vào nhánh mặc định, hình đứng | `sqlp.f(3)`: giả lập dừng (thiếu dữ liệu `sqcq`) | 0x124b1e0 | — | ❌ → đã sửa ([REA tĩnh 03/12](#rea-tĩnh-0312)) |
| 103 | Thứ tự vẽ: NPC → đồ rơi → vật trong khung camera (quái) → người khác → mình | `MapPlayers` nằm dưới nhân vật, trên lớp quái | `sqjl.a(sql,II,sqno)` duyệt `f`, `i`/`h`, `j`, `d`, rồi `c` | 0xfffab4 (0x1000258 … 0x10071d8) | trace | ✅ |
| 104 | Làm mượt người khác (`sqlp.a/b(FIJ)` trong vòng vẽ) | không làm mượt (chỉ nội suy theo thời gian) | vòng vẽ có gọi `a(FIJ)`, `b(FIJ)` cho mỗi `sqlp` trong `sqjl.d` (0x1005480, 0x1005678); chưa biết `sqlp.a(long)` có ghi vị trí cũ cho người khác không | 0xfffab4 | trace | ❓ → ❌ nhẹ (sửa sau bước 3) |
| 105 | Tên trắng, thẻ sứ quân như của mình | `MapPlayers.cs:38` (`ShowLabel(…, false, …)`) | xem dòng 66 | 0x1292fa4 | giả lập | ✅ |

## 11. Thú cưng (kiểm nhanh)

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 106 | Hạt giống SplitMix64 `(chủ × golden) ^ mã` | `Core/World/PetRandom.cs:11`; test `PetTests.cs:62` −7588674450172185081 | `sqe.a(77, 9302)` dựng `sqf(−7588674450172185081)` | 0x2093bb4 | giả lập | ✅ |
| 107 | Độ lệch làm mượt (6 vector của `Smoothing_matches_sqsp_offsets`) | `Core/World/PetSmoothing.cs`, `PetTests.cs:326-331` | cả 6 kết quả trùng (dòng 32) | 0x1932934 | giả lập | ✅ |
| 108 | Đi theo, mặt đất, động tác (replay từng tick) | `Core/World/PetFollow.cs`, `PetGround.cs`, `PetAnimator.cs`; vector của `PetTests.cs:187,235,320` sinh từ giả lập 30/11 | không chạy lại cả replay trong phiên này | `z.sqi.a` 0x209dec0, `z.sqd.a` 0x207a61c | — | ✅ (theo test có sẵn; chỉ kiểm lại hạt giống và độ lệch) |

## Tóm tắt

**108 dòng: 86 ✅, 10 ❌, 12 ❓.** Hai dòng ✅ có một phần chưa khớp: dòng 17 (bảng đúng, chưa rõ lặp hay giữ) và dòng 31 (ngang
đúng, dọc lệch; phần dọc nằm trong danh sách ❌ dưới đây).

### ❌ theo mức thấy được

1. **Quái vẽ không làm mượt** (dòng 79): quái nhích từng bậc 3–6 đơn vị mỗi 40 ms, nên giật ở 60 khung/s. Game làm mượt bằng
   `sqsq` của quái (`sqjl.a(sqfk, F, I, J)` 0x10077c0).
2. **Màu tên quái tinh anh** (dòng 82): Chỉ Huy Sơn Tặc (`g` = 2) trong game tên vàng, remake trắng/xanh. Hai hằng
   `BossKind` / `EliteKind` đảo nhau so với binary (g 1 đỏ, g 2 vàng). Bản xuất đặt `kind` cứng (quái 0, boss 2), không lấy byte `g`
   của `s2c/43`.
3. **Người khác trên thang** (dòng 101): đứng ở bước 0 (tư thế rời thang) thay vì các bước leo 1–3.
4. **Quái chậm 25 %** (dòng 72): cố ý, theo yêu cầu ngày 30/11.
5. **Đổi mục tiêu thiếu đồ rơi** (dòng 87): remake chưa có đồ rơi trên bản đồ.
6. **Nhịp hình quái** (dòng 76, 77): game cho mọi quái bước cùng nhịp lúc vào bản đồ và đặt lại bước 0 mỗi lần quay đầu; remake lệch
   `chỉSố × 7` tick và không đặt lại.
7. **Dấu `iconfocus` cao hơn 2 đơn vị** (dòng 83).
8. **Hình nhân vật theo giờ thực** (dòng 19): khi máy giật, hình nhảy cóc.
9. **Quái đi sau nhân vật trong tick** (dòng 46): lệch tối đa 1 tick lúc thử hộp đánh.
10. **Camera chơi dọc** (dòng 31): game xuống quá đáy 140, remake luôn 110.

### Giải được trong phiên này

- Cánh khi chém (mục mở của bản rà soát 30/11): động tác 2 của 130099/130199 có cờ lặp `e` = 1, giữ 2 tick. Bảng 8 tick quay lại
  bước 0 ở tick thứ 9 của cú chém, đúng như remake (dòng 50).
- Vị trí `iconfocus` (mục mở của 06-map-mobs): đáy-giữa ở `(A + C/2, B + J − 15)`, không nhún, không phụ thuộc cao nhãn (dòng 83).
- Thứ tự vẽ nhân vật khác so với quái (mục mở của map-players): người khác vẽ sau các vật trong khung camera và trước nhân vật của
  mình (dòng 103).
- Hệ số làm mượt `sqsp.a()` = 2 × cỡ ô = 96 (dòng 33).

### Còn mở (địa chỉ để đọc tiếp)

Dòng 12, 17, 24, 27, 102 đã đọc ở [REA tĩnh 03/12](#rea-tĩnh-0312) (12 còn ❌ chưa sửa); 68, 70 vẫn mở.

- Dòng 12: khoảng bám ±20 khi đứng/chạy: đọc hết nhánh dốc của `sqcf.a` (0x8fa38c…0x918d08) để xem có trường hợp nào remake bám
  mà game rơi.
- Dòng 17: hình đứng lặp hay giữ hàng `{1}`: giả lập `sqci.b_` 0x950798 / `sqfa.a_` 0xc31af4 với đủ trường (`a`, `b`, `F`, `G`).
  Giả lập `sqfa.a_` với `m`, `l`, `o` không đủ (đứng yên ở bước 17).
- Dòng 24: bay mà nhả hết phím: nhánh trạng thái 1 khi `t` trong `sqcf.a` (0x8fcb48…0x8ff090).
- Dòng 27: game có đặt nhân vật xuống đất ngay lúc vào bản đồ không: `sqir.J` 0xee3c40 → `sqlp.a_(II)`.
- Dòng 44: lệch +3 / +15 của hitbox quái theo hướng: `sqkf.a_()` 0x10579dc, `sqkf.d(II)` 0x105c880 (ghi `j.a`).
- Dòng 68, 70: `sqg.a` đặt nét chữ; `sqag.c/d/e` gọi một hàm tĩnh không giải được trong giả lập (cần chạy với lớp `sqag` đăng ký
  trước).
- Dòng 86: lớp vật +7: vòng vẽ `sqjl.a(sql,II,sqno)` 0xfffab4 (lệnh `a_(sql, II)` ở 0x1000d44 / 0x1004584: đọc đối số y).
- Dòng 93: ngưỡng chọn 60 / bỏ chọn 96: `sqlp.o()` 0x127dea0 (80 KB mã phẳng hoá; nên chạy giả lập với vài vị trí quái thay vì đọc
  tay).
- Dòng 100, 104: `sqmu.b` 0x13bd714 (chỉnh thời điểm); `sqlp.a(long)` 0x123483c có được gọi cho người khác mỗi tick không.
- Dòng 102: `sqlp.f(3)` cho người khác (giả lập cần `sqcq` có bảng `m`).

### Cần quay video / điện thoại

- Dòng 49: cú chém nam, kiếm gỗ 89900, quay trái và quay phải, và vài vũ khí khác (chỉ có video nữ 83100 quay phải).
- Dòng 82: một khung có Chỉ Huy Sơn Tặc và Thủ Lĩnh Sơn Tặc để chốt màu tên (code nói g 2 vàng; `g` của Thủ Lĩnh trong `s2c/1177`
  chưa đọc).
- Dòng 79: video quái đi để thấy game vẽ mượt (so với remake nhích bậc).
- Dòng 101: video người khác leo thang.
- Dòng 27: vào M7 hoặc M24 để xem có cú rơi từ mép trên không.

## Đối chiếu Codex (bước 3)

Ngày 30/11–01/12. Codex (`gpt-6.1-terra`, `xhigh`, `-s read-only`) chỉ nhận danh sách phần tử (#, tên trung tính, file:line remake), không có
cột binary, địa chỉ, kết luận, không được mở thư mục checklist. 5 lô; đề và kết quả nằm trong scratchpad `codex-blind/map/` và
`codex-blind/01-*.md` (không đưa lên git).

- **Lượt 30/11**: Codex chạy được 2 lô, cánh/hào quang/tên (59–70) và NPC/cổng/người khác/thú cưng (94–108). Ba lô còn lại, di
  chuyển/camera (1–35), chém/hiệu ứng vũ khí (36–58), quái/đổi mục tiêu (71–93), đứt giữa chừng (`503 Usage storage is busy`).
- **Lượt 01/12 (chạy lại)**: ba lô đó chạy lại đủ, mỗi lần tối đa 2 lô. Đề mù giữ đúng luật cũ (tên phần tử viết lại cho trung tính,
  không có giá trị/địa chỉ/kết luận của Claude, báo trước tài liệu `docs/app` có thể sai). Codex chạy với `-s workspace-write -C` trỏ vào
  một bản sao công cụ trong scratchpad (`codex-ws/`, có `TMPDIR` ghi được), không ghi gì vào repo. Đề và kết quả: scratchpad
  `codex-blind/prompt-01{a,b,c}.md`, `codex-blind/result-01{a,b,c}.md`; kịch bản phân xử: scratchpad `settle0105/` (lớp `EmuX` thêm
  `bastore`/`baload`/`create_array_value` và `Math.round`).
- **Giả lập chạy trong sandbox của Codex thì chết.** Unicorn `init_cache_info` dính SIGILL dưới seatbelt (thử bằng `codex sandbox`), nên
  Codex chỉ có r2, jtrace và jadx. Vì vậy phần lớn ❓ của Codex là "chưa chứng minh được", không phải phản bác.
- **Cách phân xử**: tôi chạy lại các kịch bản giả lập của bước 1–2 (`run_clinit3`, `run_speed`, `run_sqes`, `run_sqjp2`, `run_sqsp`,
  `run_kfinit`, `run_kfdraw`, `run_kfc`, `mapchar/t15`), cho cùng kết quả. Các kịch bản mới (`codex-blind/map/*.py`, dùng `EmuX`) gồm:
  `kf_b.py`, `kf_tick.py`, `kg.py`, `jl.py`, `lpo*.py`, `mu*.py`, `sq.py`, `t15b.py`.

### Bảng đối chiếu

Bảng này là lượt 30/11 (dòng 59–70, 94–108, cùng vài dòng tôi tự giải khi chưa có Codex). Lượt 01/12 cho dòng 1–58 và 71–93 ở bảng
riêng ngay sau.

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| 1, 2, 6 | ✅ | ✅ (ghi chú dở: hằng `sqes` trong jadx; trần 2 tick và phần dư trong native; hai mảng hướng đọc từ clinit) | Khớp. Chạy lại `run_sqes`, `run_clinit3`: cùng số. |
| 32 | ✅ | (ghi chú dở) hệ số được kẹp, làm tròn chẵn | Khớp. Chạy lại `run_sqsp`: −4, −3, 4, −6, 0, 0. |
| 35 | ✅ | (ghi chú dở) thấy phép so và phép trừ của dải trời | Khớp phần đã đọc. Giữ ✅. |
| 44 | ❓ | — (lô đứt) | **❌, tôi tự chứng minh.** `sqkf.b(IIII)` 0x105d080 đặt `G = (C − j.c) >> 1` (giả lập: C 54, w 36 → 9; 54/42 → 6; 55/37 → 9; 90/72 → 9) và `H = D − j.d`. Ở mỗi tick, `sqkg.a` 0x1065edc gọi `kf.a_()` trước (0x1066200), hàm này ghi `j.a = A + G`, `j.b = B + H` (giả lập `kf_tick.py`: A 1000, G 18 → 1018, như nhau cho cả hai hướng). Sau đó mới gọi `kf.d(±tốc độ, 0)` (0x106791c) để dời A. Thử hộp ở `sqir.e_` 0xf30620 (`sqlp.n.a(kf.j)`) dùng `j` đã cũ một bước. Lệch thật so với A hiện tại là `+9 − s` khi quay phải, `+9 + s` khi quay trái; s = 3, 4, 6 cho ra +6/+12, +5/+13, +3/+15; đứng yên thì +9. Remake cố định +3/+15, chỉ đúng cho quái tốc độ 6. Số đo Frida 30/11 (+3/+15) là quái tốc độ 6. |
| 59–63, 65–67, 69 | ✅ | ❓ (thấy một phần: `b_(0)`/`b_(2)`; nhánh dự phòng khi thiếu `.fx`; cánh → thân → hào quang; +3, +13, /3; `−b() − 10`; CYAN rồi WHITE) | Codex không phản bác, phần Codex đọc được trùng với Claude. Giữ ✅. Chạy lại `mapchar/t15`: n = 1 → `b_(1)`, n = 4 → `b_(2)`, n = 2/8 → `d = sqcq`. |
| 64 | ✅ | ✅ | Khớp (9109 + phần; kiểu 4 = phần 3 rồi 2). |
| 68 | ❓ | ❓ | Khớp. Hằng chỉ có trong remake; vẫn mở `sqg.a`. |
| 70 | ❓ | ❓ (màu `af` = (1; 0,839; 0,376) = FFD660 đúng) | Màu ✅; hàng dọc vẫn ❓, như cũ. |
| 74 | ✅ | — | Kiểm thêm: `sqfk.d_()` 0xc61510 = A, `l()` 0xc61b40 = B. Làn: cột `(A + (h = 3 ? j.c : 0)) / 48`, hàng `(B + D − d(5)) / 48` (giả lập `kg.py`: `sqjp.a(5)` → 7, sau `d(6, 0)`). Khớp remake. ✅ |
| 76, 77, 79, 82, 83 | ❌ | — | Xác nhận lại. `run_kfc`: `c(0, 3)` → `e(3)`, `b(0)`; `kg.py`: quay đầu ở mép làn gọi `kf.c(0, 2)`. `run_kfinit`: g 1 → RED, g 2 → GOLD, g 0/3 → WHITE. `run_kfdraw` (O 17 và 25): iconfocus `(127, 77, 33)`, tức đáy = B + J − 15. Dòng 79: `sqir.K` 0xf16b44 (gọi đầu `sqir.e_` ở 0xf1b454) ghi `a(J)` cho mọi `sqkf` trong `sqjl.g` (0xf194c0), nên game có làm mượt quái. Giữ ❌. |
| 86 | ❓ | — | **✅, tôi tự chứng minh.** Vòng vẽ `sqjl.a(sql,II,sqno)` 0xfffab4 nạp `mov w8, 5` rồi gọi `sqjp.a(5)` = 7 và cộng vào y, ở cả 6 nhánh vẽ: chỗ đặt 0x1000a78, đồ rơi 0x1001e3c / 0x1002ac8, vật trong khung camera 0x1003eec, người khác 0x100510c, nhân vật mình 0x1006260. Giả lập `jl.py`: `sqii.a_(sql, −10, −20 + 7)`, không phụ thuộc `z`. Remake dời +7 cho lớp chỗ đặt và quái (`MapEntities.cs:33`). Nhân vật mình và người khác dùng neo đo từ ảnh (dòng 47 khớp NCC), nên +7 đã nằm sẵn trong neo. |
| 93 | ❓ | — | **❌, tôi tự chứng minh.** Giả lập `sqlp.o()` 0x127dea0 (`lpo.py`, quét dx/dy) cho thấy game chọn quái khi `|kf.A − m.a| ≤ 80` và `|kf.B − m.b| ≤ 30`, hai mép đều tính (dx ±80 chọn, ±81 không; dy ±30 chọn, ±31 không). Hằng nằm ở `sub/add w, w27, 0x50` (0x12821d4 / 0x12821d8) và `add w9, w9, 0x1e` (0x128209c) / `sub w8, w8, 0x1e` (0x12821e8). Mục tiêu đang chọn được giữ theo **cùng** khung đó (`lpo_keep.py`: dx 80 giữ, dx 81 xoá `sqlp.I` trước rồi mới tìm lại); không có ngưỡng bỏ chọn riêng. Chọn gần nhất bằng `max(|dx|, |dy|)`. Remake: chọn khi dx < 60, bỏ khi dx > 96. |
| 94, 95, 97, 103, 105 | ✅ | ❓ (công thức từ bản ghi đúng; `GOLD`; `d` vẽ trước `c`) | Codex không phản bác. Ghi chú dòng 94: `jn.f = jn.g = 48` là dữ liệu (đo Frida/ảnh), không phải hằng của binary. Giữ ✅. Dòng 103: tôi trace lại vòng vẽ, thứ tự là `f` (sqii) → `i`/`h` (sqhj) → `j` (sqkm/sqfk) → `d` (sqlp) → `c`. |
| 96 | ✅ | ❓ (nêu: remake gọi `BubbleBottom(…, false, 0)` và không có dấu hỏi) | **❌ thiếu.** Công thức đúng, nhưng remake không bao giờ vẽ dấu hỏi nhiệm vụ: `Runtime/UI/Screens/World/MapEntities.cs:198` luôn truyền `quest = false`, và `MapEntitySpec.Npc.QuestGap` không được dùng ở đâu. Game vẽ dấu hỏi `quest` khi `sqkv.e()` (0x10ac52c) đúng, tức NPC là đích của bước nhiệm vụ đang theo. |
| 98 | ✅ | ❌ | **Codex đúng: ❌ thiếu.** `sqir.J` 0xee3c40: `jn.a == 1` (`cmp w8, 1` ở 0xeee068) → `new sqii(sqir.R (sqij), jn)` (0xeee614), là vòng xoáy 9206. Remake: gói Map chỉ có hai danh sách, NPC (2) và Cổng (0) (`Core/World/MapData.cs:99-101`); mọi chỗ không phải NPC thành `GateView` (biển gỗ, `Runtime/UI/Screens/World/MapEntities.cs:47`). `MapEntitySpec.Portal.Sheet` (9206) và `NameGap` (64) không được dùng. Ở bản đồ có chỗ loại 1 (M15 Luyện Ngục), người chơi sẽ thấy biển gỗ hoặc không thấy gì thay cho vòng xoáy. Hằng thì đúng. |
| 99 | ✅ | ❓ | **✅, đã chứng minh bằng giả lập** (`mu3.py`, `sqmu.a(JIIII)` 0x13b52b0). Hai mốc (1000 ms, x 100) và (1120 ms, x 220): now 1260 → x 160; 1290 → 190; 1320 → 220. Trễ 200 ms, nội suy thẳng, đúng như remake. |
| 100 | ❓ | ❌ | **Codex đúng: ❌.** Giả lập `sqmu.b(sqkj)` 0x13bd714 (`mu.py`, `mu2.py`), với p = mốc trước (đã sửa) và gap = e − p. Trạng thái c ≠ 0 và gap ≤ 180: `e' = p + 120 + clamp(gap − 120, −60, 60) / 10` (chia cắt về 0). Cụ thể gap ≤ 60 → +114; 100 → +118; 119–121 → +120; 150 → +123; 180 → +126. Gap > 180: giữ nguyên. Trạng thái c = 0: `e' = max(e, p + 40)`. Có `Math.max(JJ)J` ở 0x13c0018 và hằng −60 ở 0x13be7e4. Remake `PlayerTrack.Push` (`Core/World/PlayerTrack.cs:26`) dùng thẳng thời điểm gói. Người chơi thấy: gói đến dồn thì người khác trong remake chạy vụt; game dàn đều khoảng 120 ms mỗi mốc. |
| 101 | ❌ | ❓ | **Giữ ❌.** Giả lập `t15b.py`: `sqlp.f(2)` gọi `sqcq.b_(1)` rồi `b()` (`o = 0`); `f(8)` gọi `b_(1)`, `e(0)`. Động tác 1 = hàng `g[1]` {1,2,3,1,2,3}. Remake `PlayerTrack.cs:72-73` dùng `LadderHold` {0,0,0}. |
| 102 | ❓ | ❓ | Khớp, vẫn ❓. `f(3)` trong giả lập dừng ở AALOAD (thiếu bảng của `sqcq`). |
| 104 | ❓ | ❌ | **Codex đúng: ❌ nhẹ.** `sqir.K` 0xf16b44 ghi `sqlp.a(J)` cho mọi `sqlp` trong `sqjl.d` (0xf18388) ở đầu mỗi tick; `sqlp.a(J)` 0x123483c → `ad.a(m.a, m.b, J)` (0x12357dc). Vòng vẽ cộng `sqlp.a/b(FIJ)` (0x1005480 / 0x1005678) → `sqsq.a(IFIJ)` 0x1930f04. Giả lập `sq.py`: hàm trả 0 khi mốc ghi khác tick hiện tại, gọi `sqsp.a(cũ, mới, α, 96)` khi trùng. Còn vị trí người khác cập nhật theo tick trong `sqlp.a(sqt)` 0x1261110 (gọi `sqmu.a(currentTimeMillis, …)` 0x1262080). Vậy game = mẫu theo tick + làm mượt trong tick, chậm tối đa 1 tick, và bước nhảy > 96 thì vẽ ngay. Remake lấy mẫu theo giờ thực mỗi khung (`MapPlayers.cs:63`): vẫn mượt, nhưng không có độ trễ 1 tick và ngưỡng 96. |
| 106 | ✅ | ✅ | Khớp. |
| 107, 108 | ✅ | ❓ | Codex chỉ chứng minh được phần lõi. Giữ ✅ (dòng 107 chạy lại `run_sqsp`; dòng 108 theo test có sẵn). |
| 55 | ✅ | (ghi chú dở) "lệch độ chính xác": mẫu 1 = `0x3f5e9e1b` = 0,8696, remake 0,87 | **Giữ ✅.** Đúng như Claude đã ghi (lệch ≤ 0,0004, do làm tròn 3 chữ số), nhỏ hơn một bậc màu 1/255. Nếu muốn khớp từng bit, chép nguyên 48 số float. |

### Bảng đối chiếu, lượt 01/12 (dòng 1–58, 71–93)

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| 1, 2, 3, 6, 10, 15, 18, 26, 32, 33, 34, 35 | ✅ | ✅ (cùng giá trị: 0,04 s; trần 0,25 s, 2 tick, `fmodf`; 25 × 48; hai mảng hướng; rơi 1, +2, trần; bảng nhảy; bảng chạy; 8 cung joystick; `(1 − α)·lệch`, `rint`; ngưỡng `> 96`; camera làm mượt riêng; dải trời ≥ 601, −590) | Khớp. |
| 12, 24, 27 | ❓ | ❓ | Khớp, vẫn mở. |
| 4, 5 | ✅ | ❓ (công thức khớp; còn nghi hệ số `sqlp.N`, cộng thêm `sqlp.O`) | **Giữ ✅.** Giả lập clinit `sqlp` 0x1298f58 (`settle0105`): `N = 1` (`SetStaticIntField` 0x129ab4c), `O = 0` (0x129b0c4). Không thấy hàm nào của `sqpv` ghi lại `N`, `O`. |
| 7, 8, 9, 11, 13, 14, 16, 17, 20, 21, 22, 23, 28, 29 | ✅ (17: bảng ✅, lặp ❓) | ❓ (tìm thấy đúng hàm, chưa đọc hết nhánh; 21: số 16 khớp; 22: bảng khớp; 16: hai cách ghi bảng khác nhau nhưng chưa thấy khung nào lệch) | Codex không phản bác. Giữ kết luận và bằng chứng giả lập / r2 của bước 1–2. |
| 19 | ❌ | ❌ (hình theo tick của thế giới: `sqfa.a_` tăng ở 0xc33dac, gọi từ `sqir.e_` 0xf2676c) | Khớp. |
| 25 | ✅ | ❌ (nhả phím xoá `e[0]` ngay ở 0x93e2a8, nên bấm-nhả giữa hai tick thì game không nhảy, remake vẫn nhảy) | **Cả hai sai, ❌.** Giả lập `sqcf.a(int, sqlp)` 0x938f14 với phím lên (mã 99): đặt `e[0] = 1`, `e[1] = 0` và gọi `l.a()`, tức bộ đệm `sqmi` `sqcf.l` = 6 (`sqmi.a()` 0x1349578; `c()` đếm 6 → 0). Nhả phím (`sqcf.a(int)` 0x93d550, giả lập mã 96–99, 149–156) chỉ xoá `e[...]`, **không** đụng `l`. Mỗi tick vật lý `sqcf.a` gọi `l.c()` đầu tick (0x8da92c); ở trạng thái đứng/chạy, nhảy được khi `sqcf.b(sqlp)` (gọi ở 0x901de0) đúng, rồi mới xét ô đầu (dòng 8). `sqcf.b(sqlp)` 0x942ac0 = `!sqlp.t && l.b()` (giả lập: t 0, l.b 1/6 → true; l.b 0 → false; t 1 → false). Nhảy xong xoá `l` (0x8f4a98) và `e[0]` (0x8f54fc). Vậy game có **bộ đệm nhảy 6 tick tính từ lúc bấm**, không phụ thuộc còn giữ hay đã nhả; giữ phím không làm mới bộ đệm. Remake (`PlatformBody.cs:58-66`): chốt `_upLatch` lúc bấm, giữ tới khi dùng nếu còn giữ phím (không giới hạn 6 tick), xoá sau tick đầu nếu đã nhả. Người chơi thấy: bấm lên ngay trước khi chạm đất (≤ 240 ms) rồi nhả, game vẫn nhảy khi chạm đất, remake không; giữ lên suốt một cú rơi dài, remake nhảy ngay khi chạm đất, game không. |
| 30 | ✅ | ❌ (vì phần dư dưới đáy có điều kiện, xem 31) | **Giữ ✅.** Hàm kẹp `sqjf.a5` đúng như remake; chỗ lệch là tham số `B`, đã tính ở dòng 31. |
| 31 | ✅ ngang, ❌ dọc (dọc = 140) | ❌ (dọc = `140 + max(0, n)`, `n = max(0, round(H·60/889))`) | **❌ dọc, sửa giá trị.** Giả lập `sqjf.a2(Z, n)` 0xfdaee0: Z 0 → 110 với mọi n; Z 1 → 140, 141, 150, 170, 640 cho n 0, 1, 10, 30, 500 (n âm → 140). Người gọi `sqt.a(sqno)` 0x72e6bc đọc cờ tĩnh `g` (0x732ab4) và `n = sqag.a(F)` 0x36a1db8 trên cao khung camera (0x7330b8, 0x73325c). Giả lập `sqag.a(F)`: H 0, 300, 500, 889 → 0; 1000 → 7; 1778 → 60, tức `n = max(0, round(H·60/889) − 60)`. Codex thiếu `− 60`; số 140 của Claude chỉ đúng khi H ≤ 889. |
| 36, 37, 38, 39, 40, 41, 47, 48, 50, 57 | ✅ | ❓ (bảng, hằng, đệm 6 tick, 39 × 48 khớp; chưa nối được hết nhánh) | Codex không phản bác. Giữ ✅. |
| 42, 45, 51, 52, 53, 54, 56 | ✅ | ✅ | Khớp. |
| 43 | ✅ | ❌ (hộp quái `(C − 12) × 20`, đỉnh `B + D − 20`, hằng không qua `sqjp.a`) | **Giữ ✅, Codex chỉ đọc hàm dựng.** Giả lập hàm dựng `sqkf.a(sqkh, sqcc, Texture)` 0x10480a0: đúng là `b(A, B, C − 12, 20)` (C 82 → 70). Nhưng `sqir.a18` (sinh quái từ gói, dựng `sqkf` ở 0xf11474 / 0xf11828) ngay sau đó gọi `kf.b(d_(), l(), m() − sqjp.a(12), sqjp.a(20))`: `mov w8, 0xc` 0xf129c0, `sub` 0xf12b2c, `mov w9, 0x14` 0xf12b30, `sqjp.a` 0xf12b00 / 0xf12c70, gọi `b(IIII)` 0xf12ddc. Vậy hộp thật là `(C − 18) × 30`, khớp Frida 30/11 (Heo Mọi C 82 → rộng 64, cao 30). Lời giải thích ở dòng 43 gốc đã sửa. |
| 44 | ❌ (x = A trước bước đi + 9) | ❌ (x = A + 6 cho cả hai hướng) | **Giữ giá trị của Claude.** Số 6 của Codex là `(C − (C − 12)) >> 1` từ hàm dựng; `sqir.a18` đặt lại rộng C − 18 nên `G = 9` (`sqkf.b(IIII)` 0x105d080). |
| 46 | ❌ | ❌ | Khớp. |
| 49 | ❓ | ❓ | Khớp, vẫn cần video. |
| 55 | ✅ | ❌ (nhịp quầng giữ 4 chữ số, 0,8696 so với 0,87) | **Giữ ✅**, như lượt 30/11 (lệch ≤ 0,0004, dưới một bậc màu). |
| 58 | ✅ | ❌ (game xét cài đặt mỗi lần vẽ; remake đọc một lần lúc dựng người chơi) | **Codex đúng, ❌ nhẹ.** Trace `sqci.a(sql,FFIZI)` 0x95b030: gọi `af.sqi.a(sqcc)` ở 0x95fccc trong mỗi lần vẽ, hàm này đọc `sqlr.l()` (0x2360f4c). Remake: `MapPlayers.cs:37` truyền `HudPrefs.OtherWeaponFx` vào `_rig.Show(...)` một lần trong hàm dựng `PlayerView`; `SettingsWindow.cs:43` chỉ đổi `HudPrefs`. Đổi cài đặt thì người chơi đang có trên bản đồ giữ hiệu ứng cũ tới khi được dựng lại. |
| 71 | ✅ | ❌ (giá trị 3/4/6 khớp; ❌ vì hệ số 0,75) | **Giữ ✅.** Hệ số thuộc dòng 72. |
| 72 | ❌ cố ý | ❌ | Khớp. |
| 73 | ✅ | ✅ | Khớp. |
| 74 | ✅ | ❌ (quái quay đầu ở mọi ô khác 0, kể cả ô 2) | **Giữ ✅, Codex bỏ sót bước đổi ô.** `sqir.J` 0xee3c40: duyệt lưới `M` (`[[B`, 0xee656c), ô bằng 2 (`cmp w8, 2` 0xee6680) thì thêm `sqmh(II)` vào danh sách `p` (0xee6a80, 0xee6be0) rồi ghi ô về 0 (`bastore`, 0xee6e30). Lúc quái đi, lưới không còn ô 2. |
| 75, 78, 80, 81, 84, 85, 88, 89, 90, 91 | ✅ | ❓ (tìm đúng hàm, chưa đọc đủ đối số; 87–91: chưa tìm ra hàm đổi mục tiêu `sqlp.i()`) | Codex không phản bác. Giữ ✅. |
| 76, 77, 79 | ❌ | ❌ (cùng địa chỉ: `sqkf.c` 0x1057558 → `b(0)` → `sqfa.g(0)`; mọi quái bắt đầu bước 0; vẽ quái qua `sqsq`) | Khớp. |
| 82, 83, 87, 93 | ❌ | ❓ (82: luật màu g 2 → RED, g 1 → GOLD khớp binary, còn nghi dữ liệu; 83, 87, 93: chưa tìm ra hàm) | Codex không phản bác. Giữ ❌ (bằng chứng ở bảng lượt 30/11 và bước 1–2). |
| 86 | ✅ | ❓ (nhánh "vật trong khung camera" dùng 5, hoặc 7 khi `x()` = 10, rồi qua `sqjp.a`) | **Giữ ✅, có ghi chú.** r2 0x1003e80: `cmp w8, 0xa` → `mov w8, 7` (0x1003e90), không thì `mov w8, 5` (0x1003eec); `x()` là `sqfk.x()` 0xc5f4d0 = trường `z`. `z` = 10 chỉ do hàm dựng `sqlp` (`i(10)`, jadx `sqlp.java:177`), quái `sqkf` giữ `z` = 0, nên quái và chỗ đặt vẫn +7. Một `sqlp` nằm trong danh sách vật của khung camera thì dời `d(7)` = 10; remake không có vật như vậy. |
| 92 | ✅ | ❌ (số âm không nhóm) | **Codex đúng, ❌ nhẹ.** Giả lập `sqte.a(J, ".")` 0x1961998: −5, −999, −1000, −1234567 → `String.valueOf` ("-1000", "-1234567"); 1000 → nhóm. Remake `GameText.Grouped` (`Core/World/GameText.cs:11-21`) nhóm theo trị tuyệt đối rồi thêm dấu trừ: −1000 → "-1.000". |

**Đếm lượt 01/12 (81 dòng)**: cùng kết luận 32 dòng (trong đó 31 và 44 cùng ❌ nhưng khác giá trị). Codex ❓ ở chỗ Claude đã có kết luận: 41
dòng (37 dòng Claude ✅, 4 dòng Claude ❌), Codex không phản bác dòng nào; riêng 4, 5 tôi kiểm thêm bằng giả lập và giữ ✅. Khác kết luận
thật 8 dòng: 25 (cả hai sai, ❌ theo giá trị mới), 58, 92 (Codex đúng), 30, 43, 55, 71, 74 (Claude đúng). Về giá trị: dòng 31 Codex đúng
một nửa (thiếu `− 60`), dòng 44 Claude đúng.

**Đếm lượt 30/11 (27 dòng Codex có bảng)**: trùng kết luận 5 dòng (64, 68, 70, 102, 106). Codex ❓ ở chỗ Claude ✅: 18 dòng; Codex không phản bác dòng
nào và đều giữ ✅, trừ dòng 96: Codex nêu đúng chỗ thiếu, tôi đổi thành ❌ thiếu. Khác nhau thật 4 dòng: 98, 100, 104 (Codex đúng) và 101
(Claude đúng). Ngoài phần Codex, tôi tự giải 3 dòng ❓ của Claude: 44 → ❌, 86 → ✅, 93 → ❌.

**Sau lượt 30/11: 108 dòng, 85 ✅, 16 ❌, 7 ❓.** **Sau lượt 01/12: 108 dòng, 82 ✅, 19 ❌, 7 ❓** (thêm ❌: 25, 58, 92; còn mở: 12, 24,
27, 49, 68, 70, 102).

### ❌ mới (Codex tìm hoặc tôi tìm, đã xác nhận)

1. **Dòng 100, thời điểm gói của người khác** (Codex): game sửa `sqkj.e` bằng `sqmu.b` (0x13bd714), remake không sửa.
2. **Dòng 104, làm mượt người khác** (Codex, nhẹ): game ghi vị trí cũ mỗi tick (`sqir.K` 0xf18388) và làm mượt khi vẽ (ngưỡng 96).
3. **Dòng 98, vòng xoáy cổng loại 1** (Codex, thiếu): remake không có loại 1, mọi chỗ thành biển gỗ.
4. **Dòng 96, dấu hỏi nhiệm vụ trên NPC** (thiếu): remake không vẽ.
5. **Dòng 44, hộp trúng của quái** (tôi): game dùng `j` cũ một bước, nên lệch theo tốc độ quái, không cố định +3/+15.
6. **Dòng 93, tự chọn mục tiêu** (tôi): game chọn và giữ trong ±80 × ±30; remake chọn < 60, bỏ > 96.
7. **Dòng 25, bộ đệm nhảy** (lượt 01/12, Codex nêu lệch nhưng sai cơ chế, tôi giải bằng giả lập): bấm lên đặt bộ đệm 6 tick `sqcf.l`,
   nhảy khi `!sqlp.t && l.b()`; nhả phím không xoá bộ đệm.
8. **Dòng 58, hiệu ứng vũ khí người khác** (lượt 01/12, Codex): game xét cài đặt mỗi lần vẽ, remake chỉ lúc dựng người chơi.
9. **Dòng 92, nhóm nghìn cho số âm** (lượt 01/12, Codex): game không nhóm số âm.

### Danh sách ❌ cuối, sẵn để sửa

Đường dẫn tính từ `games/Assets/Games/`.

| # | Remake file:line | → giá trị binary | Địa chỉ |
|---|---|---|---|
| 79 | Vẽ quái `Runtime/UI/Screens/World/MapEntities.cs:327` (đặt ở vị trí tick) | ghi vị trí cũ đầu tick (`kf.a(J)`), vẽ `cũ + sqsp.a(cũ, mới, α, 96)` cho x và y | `sqir.K` 0xf194c0; `sqjl.a(sqfk,FIJ)` 0x10077c0 / `b` 0x10082dc; `sqsp.a` 0x1932934 |
| 82 | `Core/Specs/MobSpec.cs:47` `BossKind = 2, EliteKind = 1`; `src/cli/export-map-entities.ts:92,101,105` đặt `kind` cứng | g 1 → RED, g 2 → GOLD, g 0/3 → CYAN khi chênh ≥ 5, còn lại WHITE; `kind` lấy byte `g` của `s2c/43` | `sqkf.a(sqkh,sqcc,Texture)` 0x10480a0 |
| 101 | `Core/World/PlayerTrack.cs:72-73` (`LadderHold` {0,0,0}) | trạng thái 2/8 → `sqcq` động tác 1 = {1,2,3,1,2,3} | `sqlp.f` 0x124b1e0; `sqcq.g` clinit 0x9a96bc |
| 100 | `Core/World/PlayerTrack.cs:26` (`Push` dùng thẳng `TimeMs`) | c ≠ 0 và gap ≤ 180: `e' = p + 120 + clamp(gap − 120, −60, 60)/10`; gap > 180: giữ nguyên; c = 0: `e' = max(e, p + 40)`; p = mốc trước đã sửa | `sqmu.b(sqkj)` 0x13bd714 (max 0x13c0018, −60 0x13be7e4) |
| 104 | `Runtime/UI/Screens/World/MapPlayers.cs:63` (lấy mẫu theo giờ thực mỗi khung) | lấy mẫu `sqmu` một lần mỗi tick (giờ hệ thống), ghi vị trí cũ đầu tick, vẽ `cũ + sqsp.a(cũ, mới, α, 96)` | `sqlp.a(sqt)` 0x1261110; `sqir.K` 0xf18388; vòng vẽ 0x1005480 / 0x1005678 |
| 44 | `Core/Specs/AttackSpec.cs:10` (`MobHitRight 3, MobHitLeft 15`), `Core/World/MapAttack.cs:26` | x hộp trúng = A *trước bước đi* + `(C − w) >> 1` (= A_cũ + 9, vì `sqir.a18` đặt lại rộng w = C − 18, cao 30 ở 0xf12ddc), không phụ thuộc hướng; y = B + D − 30 | `sqkf.b(IIII)` 0x105d080 (G 0x105dc74); `sqkf.a_()` 0x10579dc; `sqkg.a` 0x1065edc (`a_()` 0x1066200 trước `d(II)` 0x106791c); thử hộp 0xf30620 |
| 93 | `Core/Specs/AttackSpec.cs:12-14` (60 / 30 / 96), `Core/World/MapAttack.cs:43,51` | chọn và giữ khi `|kf.A − m.a| ≤ 80` và `|kf.B − m.b| ≤ 30` (hai mép đều tính); không có ngưỡng bỏ chọn riêng; chọn con có `max(|dx|,|dy|)` nhỏ nhất | `sqlp.o()` 0x127dea0 (0x12821d4 / 0x12821d8 / 0x128209c / 0x12821e8) |
| 98 | `Core/World/MapData.cs:99-101` (gói Map không có loại 1), `Runtime/UI/Screens/World/MapEntities.cs:47` (mọi chỗ không phải NPC → `GateView`) | loại 1 → `sqii(sqij 9206, jn)`: `A = (jn.f − W)/2 + jn.d`, `B = (jn.g − H)/2 + jn.e`, tên vàng ở `B − 64` | `sqir.J` 0xeee068 / 0xeee614; `sqii.a_` 0xe7a9e8 (0xe7d840) |
| 96 | `Runtime/UI/Screens/World/MapEntities.cs:198` (`BubbleBottom(Top, false, 0)`, không có dấu hỏi) | khi `sqkv.e()`: dấu `quest` đáy-giữa ở `(A + C/2, B − 10)`; ảnh chọn ở `B − (cao quest + 10)` | `sqkv.e()` 0x10ac52c; `sqkv.h()` 0x10adb90 |
| 76 | `Core/World/MapEntities.cs:121` (`Turn` chỉ đổi hướng) | quay đầu = `kf.c(0, h)` → `e(h)` + `b(0)` (hình đi về bước 0) | `sqkf.c` 0x1057558, `sqkf.b(I)` 0x1055fc4 |
| 77 | `Runtime/UI/Screens/World/MapEntities.cs:330` (`Index × MobPhase`) | mọi quái bắt đầu bước 0 và tick cùng nhịp | `sqkf.b(I)` 0x1055fc4, `sqkf.a_` 0x10579dc |
| 83 | `Runtime/UI/Screens/World/MapView.Attack.cs:164-165` (đáy B + J − 17) | đáy-giữa iconfocus ở `B + J − 15`, không phụ thuộc O | `sqkf.a_(sql,II)` 0x104e4a0 (`sqj.b(…, 127, 77, 33)`) |
| 46 | `Runtime/UI/Screens/World/MapEntities.cs:80` (quái bước sau nhân vật) | trong một tick: ghi vị trí cũ → quái đi (`sqkg.a`) → `sqlp.a_` → vật lý → thử hộp | `sqir.e_` 0xf1b454, 0xf24110, 0xf2676c, 0xf293ec, 0xf30620 |
| 19 | `Runtime/UI/Common/CharacterRig.cs:189-221` (bước hình theo giờ thực) | bước hình tăng trong vòng tick (tối đa 2 tick/khung) | `sqfa.a_` 0xc31af4 |
| 31 | `Runtime/UI/Specs/MapViewSpec.cs:19` (`BelowMap` 110 cố định) | `sqjf.a2(g, n)`: ngang (g false) 110; dọc (g true) `140 + n`, `n = max(0, round(H·60/889) − 60)`, H = cao khung camera | `sqjf.a2` 0xfdaee0; `sqag.a(F)` 0x36a1db8; người gọi `sqt.a(sqno)` 0x732ab4 (cờ `g`), 0x7330b8, 0x73325c |
| 87 | `Runtime/UI/Screens/World/MapView.Attack.cs:80-105` (không có đồ rơi) | thứ tự người chơi → NPC → quái → đồ rơi (`sqjl.i`) | `sqlp.i()` 0x126dcb8 |
| 25 | `Core/World/PlatformBody.cs:58-66` (`_upLatch` giữ tới khi dùng nếu còn giữ phím, xoá sau tick đầu nếu đã nhả) | bấm lên: `l = 6` (bộ đệm `sqmi`); đầu mỗi tick `l` giảm 1 (dừng ở 0); đứng/chạy nhảy khi `!bay && l > 0` (rồi mới xét ô đầu, dòng 8); nhảy xong `l = 0`, `e[0] = false`; nhả phím không đổi `l`, giữ phím không đặt lại `l` | `sqcf.a(int, sqlp)` 0x938f14; `sqmi.a` 0x1349578, `sqmi.c` 0x1349f10; `l.c()` 0x8da92c; `sqcf.b(sqlp)` 0x942ac0 gọi ở 0x901de0; xoá 0x8f4a98, 0x8f54fc; nhả `sqcf.a(int)` 0x93d550 |
| 58 | `Runtime/UI/Screens/World/MapPlayers.cs:37` (đọc `HudPrefs.OtherWeaponFx` một lần trong hàm dựng `PlayerView`) | xét `sqlr.l()` mỗi lần vẽ người khác: đổi cài đặt áp dụng ngay cho mọi người đang có | `sqci.a(sql,FFIZI)` 0x95b030 (gọi 0x95fccc); `af.sqi.a(sqcc)` 0x235f1b0 (0x2360f4c) |
| 92 | `Core/World/GameText.cs:11-21` (nhóm theo trị tuyệt đối, thêm "-") | mọi số < 1000, kể cả số âm, trả `String.valueOf(n)` không nhóm (−1000 → "-1000") | `sqte.a(J, String)` 0x1961998 |
| 72 | `Runtime/UI/Specs/MapEntityViewSpec.cs:15` (`MobSpeedScale` 0,75) | không có hệ số (cố ý giữ theo yêu cầu 30/11) | `sqkg.a` 0x1065edc |

Lưu ý khi sửa dòng 44 và 46 cùng lúc: hộp trúng của quái phải lấy A *trước* bước đi của chính tick đó.

### Còn mở sau bước 3

Giữ nguyên danh sách "Còn mở" ở trên, trừ các dòng 44, 86, 93, 100 và 104 (đã giải). Lượt 01/12 không thêm mục mở; các ❓ của Codex ở lượt này đều là "chưa đọc hết", không phản bác.

## Sửa (bước 4)

Ngày 01/12, trong cây `integ-gameplay` (chưa commit). Đường dẫn tính từ `games/Assets/Games/`. Test mới: `Tests/EditMode/MapFix01Tests.cs`.

| # | Đã sửa | File |
|---|---|---|
| 79 | Quái ghi `PrevA/PrevB` đầu tick (`MobWalker.Record`, như `sqir.K`), vẽ hình, nhãn và `iconfocus` ở `cũ + sqsp.a(cũ, mới, α, 96)` (`PetSmoothing.Offset`); α = `PlatformBody.Alpha` khi quái chạy theo tick của nhân vật | `Core/World/MapEntities.cs`, `Runtime/UI/Screens/World/MapEntities.cs`, `MapView.cs` |
| 82 | `MobSpec.NameColor.RedKind = 1, GoldKind = 2`. Kiểm lại bằng r2 trước khi sửa: nhánh g 1 đọc `RED` (0x10497c8), g 2 đọc `GOLD` (0x1049a20); `sqkh.g` = byte `d` của bản ghi `s2c/43`/`s2c/1177` (`sqki.a` ghi `g` ở 0x106b3dc). Export lấy `kind` từ byte này; boss chưa bắt gói giữ 0. `map-entities.md` ghi ngược màu, đã sửa | `Core/Specs/MobSpec.cs`, `Core/World/MapEntities.cs`, `src/cli/export-map-entities.ts`, `Resources/MapEntities.json` |
| 101 | Trạng thái 2, 8 của người khác: `MotionSpec.LadderClimb` {1,2,3,1,2,3}. Cờ lặp của bảng `sqcq` chưa đọc, giữ không lặp | `Core/World/PlayerTrack.cs` |
| 100 | `PlayerTrack.Retime` trong `Push`: c = 0 → `max(e, p + 40)`; gap ≤ 180 → `p + 120 + kẹp(gap − 120, ±60)/10`; gap > 180 giữ | `Core/World/PlayerTrack.cs`, `Core/Specs/DecorSpec.cs` (`PlayerTrackSpec.Retime`) |
| 104 | Người khác lấy mẫu một lần mỗi tick (tối đa 2 tick/khung), vẽ `mới + sqsp.a(cũ, mới, α, 96)`; `Feet` là vị trí tick | `Runtime/UI/Screens/World/MapPlayers.cs` |
| 44 | Hộp quái = (A trước bước đi + `(C − (C − 18)) >> 1`, B + D − 30, C − 18, 30), không theo hướng; bỏ `MobHitRight/Left` | `Core/World/MapEntities.cs` (`HitShift`, `HitLeft`, `Tick`), `Core/World/MapAttack.cs`, `Core/Specs/AttackSpec.cs` |
| 46 | Quái đi trong `PlatformBody.BeforeStep` (sau khi lưu vị trí cũ, trước `sqlp.a_()` và vật lý), thử hộp trong `AfterStep`; bộ đếm riêng của quái chỉ còn khi nhân vật không chạy tick (camera tự do của mock) | `Core/World/PlatformBody.cs`, `MapView.cs`, `MapView.Motion.cs`, `Runtime/UI/Screens/World/MapEntities.cs` |
| 98 | `VortexView` (9206, `PortalPlacement.Box`, tên vàng `B − 64`) cho chỗ `type` 1 hoặc có mã trong `maps[].vortices` của `MapEntities.json` (export đọc chỗ loại 1 của `s2c/11`). Gói Map giữ nguyên định dạng | `Runtime/UI/Screens/World/MapEntities.cs`, `MapEntityArt.cs`, `Core/World/MapData.cs` (`MapPlace.Vortex`), `Runtime/UI/Specs/MapEntityViewSpec.cs`, export |
| 96 | Dấu `quest` 25 × 25 đáy-giữa `(A + C/2, B − 10)` khi `o && đích nhiệm vụ`; `o` đổi mỗi 20 tick, bắt đầu tắt (hàm dựng `o = false`); ảnh chọn ở B − 35 / B − 15 theo dấu. Đích là `MapEntityLayer.QuestTarget` (mã chỗ); nối từ `HudState` còn chờ (thư mục `Hud/**` thuộc khu 02) | `Runtime/UI/Screens/World/MapEntities.cs`, `Core/Specs/MapEntitySpec.cs` |
| 76, 77 | `MobWalker.Frame`: 0 lúc sinh, +1 mỗi tick (`kf.a_`), về 0 mỗi lần quay đầu; bỏ lệch `chỉSố × 7` (`MobPhase`) | `Core/World/MapEntities.cs`, `Runtime/UI/Screens/World/MapEntities.cs`, `MapEntityViewSpec.cs` |
| 83 | Đáy `iconfocus` ở `B + J − 15` (`AttackViewSpec.FocusLift` = 15 thay `FocusGap` 9), x = A + C/2 | `MapView.Attack.cs`, `Runtime/UI/Specs/AttackViewSpec.cs` |
| 19 | `CharacterRig.TickSource`: bước hình theo tick (nhân vật mình `Body.Steps`, người khác bộ đếm của `MapPlayerLayer`) | `Runtime/UI/Common/CharacterRig.cs`, `MapView.cs`, `MapPlayers.cs` |
| 31 | `MapCamera.BelowMap`: ngang 110, dọc `140 + max(0, round(H·60/889) − 60)` theo `HudPrefs.Orientation` | `Runtime/UI/Screens/World/MapCamera.cs`, `MapView.cs`, `MapViewSpec.cs` |
| 25 | `PlatformBody.JumpBuffer` = 6 lúc bấm, trừ 1 đầu tick, nhảy khi > 0 rồi về 0; nhả không xoá, giữ không đặt lại; chém xoá | `Core/World/PlatformBody*.cs`, `Core/Specs/PhysicsSpec.cs` |
| 92 | `GameText.Grouped`: số < 1000 (kể cả âm) trả nguyên | `Core/World/GameText.cs`, `Core/Specs/GameTextSpec.cs` |
| 93 | Chọn và giữ trong `|dx| ≤ 80`, `|dy| ≤ 30`, gần nhất theo `max`; bỏ `DeselectAfter` | `Core/World/MapAttack.cs`, `Core/Specs/AttackSpec.cs` |
| 58 | Đã đúng trong cây này (khu 06): `PlayerView.WeaponFx` xét `HudPrefs.OtherWeaponFx` mỗi khung | — |

Không sửa: 72 (hệ số 0,75 giữ theo yêu cầu), 87 (chưa có đồ rơi, khu 08), các mục sinh/đặt xuống/hướng sau trận/bay (khu 07).

Test cũ đổi theo binary: `AttackTests` (tự chọn ±80; lần chém không bấm lên), `MapEntityTests` (màu g 1/g 2), `MapPlayersTests` (mốc 1100 → 1118), `MapReviewFixTests` (hộp quái `HitShift`).

Còn mở thêm: số Frida 54/102 của tự chọn chưa khớp khung ±80 (chưa đọc ai gọi `sqlp.o()`); cờ lặp bảng thang `sqcq` của người khác; nguồn mã chỗ của bước nhiệm vụ cho dấu hỏi (03/12: đã có, `sqpo.e` = `npcId` của s2c/39 qua `sqpo.a(III)` 0x18fbea4; Online gửi `u32 chỗ` mỗi bước trong gói QuestGoals (S2C 27), [quest-pathfind](../quest-pathfind.md#dấu-hỏi-online)).

Ảnh mock (scratchpad `fix01/render-1400x700`, `fix01/render-2307x1080`): `world:M1+cx=200+cy=480+x=500+y=640+players=3+quest=102+questticks=20+ladcol=15+ladrow=12+ladticks=1` (dấu hỏi, người khác leo thang, `iconfocus` trên Gà Điên), `world:M1+cx=5600+cy=380+x=4100+y=600` (Chỉ Huy Sơn Tặc vàng, Thủ Lĩnh Sơn Tặc đỏ), `world:M15+cx=60+cy=110+x=300+y=400` (vòng xoáy 9206).


<a id="sửa-sau-xác-minh-hai-bên"></a>

## Sửa sau xác minh hai bên

Theo mục "Cần sửa" của `docs/app/checklist/verify-01-02-03-05.md` (cây chính, chưa commit) (01/12, Claude + Codex, phân xử bằng giả lập). Test: `Tests/EditMode/VerifyFix0105Tests.cs`.

- **#93 tự chọn**: chỉ chạy ở tick có `Body.Steps % 4 == 0` (`MapAttack.SelectTick`, `AttackSpec.SelectEvery`; `sqla.f % 4` 0x127e0e4), gọi
  từ `MapView.HeroStepped` (`SelectTick`) thay vì mỗi khung. Bỏ chọn tay khi bấm phím hướng mới (`WorldScreen.LatchInput` →
  `MapView.DirectionPressed`) hoặc khi mục tiêu ra khỏi khung màn trừ lề 10 (`MapAttack.OnScreen`, dùng chung với đổi mục tiêu). Tự chọn
  remake chỉ xét quái, nên bỏ chọn tay cũng bỏ NPC / người chơi / đồ rơi đang chọn. [events/06-map-mobs](../events/06-map-mobs.md#tự-chọn-mục-tiêu)
- **#100 hàng chờ người khác**: `PlayerTrack.Push` thêm nhánh gap > 180 và đúng một phần tử chưa tới → `e = max(e, t − X)`, X = 40 khi
  trạng thái phần tử chờ ∈ (0, 2, 4, 7), không thì 120 (`QueueLead`, `Queued`, `PlayerTrackSpec.Retime.QueueLead*`). Giả lập lại
  `settle/t100s.py` với trạng thái chờ 0…8 xác nhận X theo phần tử chờ, không theo cập nhật mới. [map-players](../map-players.md#chỉnh-thời-điểm)
- **#104 làm mượt người khác**: `PlayerView.SmoothedX` tính độ lệch từ góc trái hộp làm tròn (chân − 12,5); y giữ.
- **#44 hộp quái: không sửa, cần xem lại.** Hai bên đọc hàm dựng `sqkf` (`b(A, B, C − 12, 20)`, 0x1048a40 / 0x1048b2c), nhưng chính mục
  #43 ở trên ghi `sqir.a18` (sinh quái, 0xf129c0 `mov w8, 0xc`, 0xf12b30 `mov w9, 0x14`, gọi 0xf12ddc) đặt lại
  `kf.b(A, B, C − d(12), d(20))` = C − 18, cao 30, và Frida `selwatch2.out` đo trên máy hộp Heo Mọi (C = 82) rộng 64 = C − 18, cao 30,
  lệch +3/+15 (= 9 ∓ 6). Đổi sang 12/20 sẽ trái với số đo thật, nên giữ `HitboxTrim` 18, `MobHitHeight` 30 tới khi có lượt đọc `sqir.a18`.
- **#98 vòng xoáy: không sửa, thiếu dữ liệu.** Binary căn hộp trong `jn.f × jn.g` của bản ghi chỗ. Gói Map của server (`MapData.cs`
  đọc `id, tên, x, y`) và `src/cli/export-maps.ts` (`offlinePacket`) bỏ `w`, `h`, và chỉ gửi loại 2 và 0 (không gửi loại 1); thêm vào cần
  sửa `game-server/` và `data/`, ngoài phạm vi. Mọi bản ghi loại 1 đã bắt trong `captures/` (10 chỗ: M15 1000–1003, 1006; M18–M21, M24
  "Cổng Luyện Ngục") đều 32 × 32 server = 48 × 48 client, nên `PortalPlacement.Box` cố định 48 cho cùng kết quả với dữ liệu đã biết.
- Không đổi: #83 `iconfocus` (phân xử: remake đúng).

<a id="sửa-sau-xác-minh-lần-2"></a>

## Sửa sau xác minh lần 2

Theo mục "Cần sửa" của `docs/app/checklist/verify2-01-02-03-05.md` (cây chính, chưa commit; bằng chứng `captures/evidence-verify2-0105/`).
Test: `Tests/EditMode/VerifyFixV2Tests.cs`, `MapPlayersTests`.

- **#93a nhịp tự chọn**: bộ đếm chung `MapAttack.Frame` như `sqla.f`: `MapAttack.AdvanceFrame()` đầu mỗi tick logic (`MapView.WorldTick`),
  về 0 khi giá trị mới ≥ `AttackSpec.TickWrap` = 10001 (0x10ec19c, 0x10ec394 `cmp 0x2711`); `MapView.SelectTick` gác bằng
  `MapAttack.SelectTick(MapAttack.Frame)`, bỏ `Body.Steps`. 10000 và 0 cùng qua, liền nhau.
- **#93b bỏ chọn tay**: `WorldScreen.LatchInput` đổi mỗi bit hướng mới của joystick sang mã phím (`MapAttack.KeyCode`: phải 96, trái 97,
  xuống 98, lên 99, như `sqcf.a` [code-sources](../code-sources.md#coreworldmapattackcs)) rồi gọi `MapView.KeyPressed(mã)`; bỏ chọn khi
  `MapAttack.DropsManual(mã, WalkingTo)` = mã thuộc `AttackSpec.Key.DropManual` {96–99, 149–152, 154, 156} và `sqcf.h` sai
  (0x93a884–0x93ad70). `MapView.WalkingTo` là `sqcf.h`; remake chưa có chế độ tự đi nên luôn tắt. Bàn phím số (149–156) chưa có đầu vào.
- **#104 làm mượt người khác**: `PlayerTrack.Sample` cắt `X = (int)(a.X + (b.X − a.X)·k)`, Y cũng vậy (`fcvtzs` 0x13bb730, 0x13bbd04);
  `PlayerPose.X/Y` kiểu `int`, `PlayerView` vẽ từ đó. **Còn mở:** `sqkj` giữ toạ độ server hay client chưa rõ (`sqir.a(int, sqkj)`
  0xf96c4c chuyển nguyên cho `sqlp.a(sqkj)`, giả lập; hàm đọc gói dựng `sqkj` chưa tìm ra). Remake cắt trên toạ độ server mà
  `PlayerTrack` giữ.
- Không đổi: #44 (18 / 30, hai bên PASS), #98 (48).

## Sửa sau xác minh lần 3

Theo mục "Cần sửa" của `docs/app/checklist/verify3-01-02-03-05.md` (cây chính, chưa commit; bằng chứng `captures/evidence-verify3-0105/`).
Giả lập lại trước khi sửa: `captures/evidence-fixv3/s/` (kịch bản và `.out`), trace JNI `captures/evidence-fixv3/jo/`. Test:
`Tests/EditMode/VerifyFixV3Tests.cs`; EditMode 500/500 (trước 491), `captures/evidence-fixv3/editmode-r3.xml`.

- **#93a nhịp tự chọn**: bỏ `MapAttack.AdvanceFrame()` khỏi `MapView.WorldTick` (thân nhân vật). `GameTicker.Main` dựng với
  `MapAttack.AdvanceFrame(long)`: mỗi `Advance` lấy số tick logic mới (`TickAt(now)` − tick trước, bỏ qua lần đầu và khi đồng hồ lùi) và cộng
  vào bộ đếm một lần, **trước** các pha (nhân vật bước ở pha Hero), như `sqla.l()` 0x10ebd84 tăng `f` trước `z.j_()` trong vòng của
  `sqla.render` (gọi ở 0x10e5748). Chạy trên mọi màn vì `GameApp.Update` luôn gọi `GameTicker.Main.Advance()`; không đặt lại khi đổi màn.
  Phần tăng, quay vòng (`(f + n) mod 10001`, bằng n lần tăng đơn) và cổng `% 4` giữ nguyên. Còn lệch pha nhỏ: thân nhân vật có bộ tích
  luỹ riêng (`FrameTicks`), nên trong một khung bước của thân có thể lệch một tick so với tick chung.
- **#104 làm mượt người khác**: đã xác nhận điều kiện trước khi sửa. `sqjp.c` 0x10204d4 = `sqev.a(3n + 1, 2)` khi `sqjp.a()` =
  `sqfe.n && sqk.b(sqk.b())`; `sqfe.n` = 1 ở clinit 0xc4d660 (`fe_clinit.py`), `sqk.b(int)` 0x6f507c đúng với bậc 1, 2, 4 (`kb.py`; máy
  thử bậc 2), tức nhánh bản đồ 1,5× của remake. `sqev.a` chia làm tròn xuống, không cắt về 0: −10 → −15, −2 → −3 (`jpc.py`), nên
  `MapPlayer.Client` dùng chia sàn (hằng `PlayerTrackSpec.Client` 3, 1, 2). `PlayerView` đổi mọi `PlayerMove` sang client lúc nhận
  (`PlayerTrack.ToClient`, cả cập nhật đầu khi người chơi vào); `PlayerTrack` giữ khoá, nội suy và cắt (`fcvtzs` 0x13bb730, 0x13bbd04)
  trên toạ độ client; `MapPlayer.FeetX/FeetY` chỉ cộng 12,5 / 48, bỏ nhân `ClientPerServer`. Ví dụ 100 → 101 ở k = 0,5: 151 (trước 150).
  Mock `MockPlayers.GroundTop` dùng `MapPlayer.Client`. [map-players](../map-players.md#toạ-độ-client).

<a id="sửa-sau-xác-minh-lần-4"></a>

## Sửa sau xác minh lần 4

Theo mục "Cần sửa" của `docs/app/checklist/verify4-01-02-03-05.md` (cây chính, chưa commit; bằng chứng `captures/evidence-verify4-0105/`).
Xác nhận lại trước khi sửa (`captures/evidence-fix789b/v4/`): `sqla.render` 0x10e3fc8 gọi `a(F)I` (`sqes`) ở 0x10e4f78 rồi `l()` ở 0x10e5748
trong vòng `n` lần (`sqla_render.trace`); `sqla.l` 0x10ebd84 đọc/ghi `f` (tăng, quấn) rồi lấy `z` (màn đang hiện) gọi bước của màn
(`sqla_l.short`); `sqes.py` chạy lại (`sqes.out`). Test: `Tests/EditMode/Fix789bTests.cs`, `GameTickerTests.cs`, `VerifyFixV3Tests.cs`;
EditMode 526/526 (`captures/evidence-fix789b/editmode.xml`).

- **01-93a, một đồng hồ logic chung.**
  - `Core/World/FrameTicks.cs:15` làm đúng `sqes.a` 0xbdbbe0: dt ≤ 0 bỏ qua, cộng `min(dt, 0,25)`, `n = floor(acc / 0,04)`, `acc −= n·0,04`,
    trả `min(n, 2)`. So 615 khung (cả dt 0, âm, lớn) với native: trùng từng giá trị (`captures/evidence-fix789b/steps-native.out` =
    `steps-remake.out`).
  - `Runtime/App/GameTicker.cs:54` giữ một `FrameTicks`, thôi lấy `floor(Time.time / 0,04)`. Mỗi khung: pha `Input`; rồi mỗi bước
    `Tick++`, `MapAttack.AdvanceFrame()` (f++, quấn 10001), rồi pha mới `TickPhase.Step`; sau đó `Hero`, `Mobs`, `Fx`.
    `GameTicker.Steps` là số bước của khung, `Alpha` là phần dư. `Tick` đếm bước của đồng hồ chung, chạy trên mọi màn, không đặt lại.
  - Nhân vật bước trong `TickPhase.Step`: `WorldScreen.StepHero` → `MapView.StepHero` → `PlatformBody.Step()` (một tick mỗi bước, chỉ đọc
    4 cờ phím). Phím đến mỗi khung trong `LatchInput`: cần và nút nhảy qua `KeyFeed` thành nhấn/nhả 96–99 → `MapView.KeyDown` / `KeyUp` →
    `PlatformBody.KeyDown` / `KeyUp`, như `sqla.c/d` → `sqcf.a(int, sqlp)` 0x938f14 / `sqcf.a(int)` 0x93d550 (vòng 6, thay `StepLatched` và
    `PressJump` của vòng 4; xem [cờ phím](../events/06-map-mobs.md#cờ-phím), [phím ảo](../events/06-map-mobs.md#phím-ảo)). `Body.AlphaSource` = `GameTicker.Main.Alpha`. Cổng `% 4`
    (`SelectTick`) vì thế đọc `Frame` cùng nhịp với bước nhân vật, như `f++` rồi `z.j_()`. Từ sửa vòng 3 (02/12) `SelectTick` chạy đầu
    `WorldTick` (`Body.BeforeStep`), trước quái và trước vật lý nhân vật, như `sqlp.o()` qua `hero.g()` 0xf20ba0 trước quái 0xf24110,
    `hero.a_()` 0xf28cc4 và `sqcf.a` 0xf293ec trong `sqir.e_` ([verify 07/08/09](verify-07-08-09.md#sửa-sau-xác-minh-vòng-3)).
  - Hoạt ảnh vật bản đồ, người khác, thú và ô vật phẩm lấy `GameTicker.LogicTick` / `LogicAlpha` (đồng hồ chung; khi `GameClock` bị
    đóng băng cho mock thì theo thời gian đóng băng). `PlatformBody.Update(seconds, …)` vẫn có `FrameTicks` riêng cho mock và test.
  - Hộp kết quả bước `GameTicker.Main.Steps` lần mỗi khung (B19 của 07/08/09).
  - Test: `Fix789bTests.Shared_clock_matches_sqes_and_steps_the_body_in_lockstep`, `GameTickerTests.Tick_counts_the_shared_sqes_steps`,
    `VerifyFixV3Tests.Select_counter_advances_once_per_logic_tick_before_the_phases` (viết lại: tối đa 2 bước mỗi khung, f tăng trước
    từng bước).

<a id="sửa-sau-review-integ"></a>

## Sửa sau review integ (02/12)

Theo `captures/evidence-verify789-r3/review/integ-review.md` mục B–E, sau khi gộp `main` vào nhánh integ. Bằng chứng:
`captures/evidence-integ-merge/`.

- **Một alpha cho mọi màn (B1).** `sqla.render` gọi `sqes.a(F)I` rồi `sqes.a()F` và ghi kết quả vào tĩnh `sqla.b` (trace
  `captures/evidence-fix789b/v4/sqla_render.short`, 0x10e608c → 0x10e62b4). Giả lập `sqes.a()F` 0xbdcccc (`emu/sqes_alpha.py`,
  `sqes_alpha.out`): trả đúng `phần dư / 0,04` sau mỗi `a(F)I`, kể cả dt 0, âm, quá 0,25. `BattleScreen.Present` thôi tính
  `frac(Now / 0,04)` và lấy `GameTicker.Main.Alpha` (0 khi đóng băng), cùng pha với các bước `StepTicks`.
  Test `GameTickerTests.Steps_tick_and_alpha_match_native_sqes`.
- **Đóng băng không bước (B2).** `GameTicker.Advance()` dùng `FrameSeconds(dt)` = 0 khi `GameClock.Frozen`; các chỗ còn đọc
  `Main.Tick`/`Main.Alpha` (`BattleScreen`, `BattleTransition`, `BagDialog`, `HudTicks`, `SkillFocus`, `BattlePoses`, `Body.AlphaSource`)
  đọc `GameTicker.LogicTick`/`LogicAlpha`. Lúc chạy thật hai giá trị trùng nhau; chỉ ảnh mock đổi (không còn ~10 bước trong 400 ms chờ chụp).
- **Một lần cập nhật quái/NPC mỗi khung (B3).** `WorldScreen` thôi gọi `Entities.Update(Main.Tick)` ở pha `Mobs`; chỉ còn
  `MapView.Layout` (pha `Fx`) với `LogicTick`.
- **Mở bản đồ không bước trước (B5).** Hàm dựng `MapEntityLayer` chỉ vẽ (`Animate(0, 0)`), không ghi mốc tick 0, nên lần `Update`
  đầu chỉ ghi mốc. Bản cũ cho mọi quái/NPC 2 bước thừa mỗi lần vào bản đồ (đăng nhập, sau trận, qua cổng); game chỉ bước thực thể trong
  `sqla.l`. Test `IntegReviewFixTests.Opening_a_map_does_not_step_its_mobs_and_npcs_ahead`.
- **Đường bước của mock (C).** `MapView.Move(giây, …)` (chỉ `Games.Dev` dùng) nay chạy đúng vòng của lúc chạy: mỗi bước
  `MapAttack.AdvanceFrame()` rồi `StepHero`, nên cổng `% 4` của tự chọn mục tiêu cũng chạy trong mock.
- **Hộp kết quả (B4).** `ResultDialogView.Open` đóng hộp còn mở trước khi mở hộp mới; `WorldScreen.OnHide` (vào trận, đăng xuất) và
  `GameApp.EndSession` (gọi trong `Logout`) đóng nó; `BattleScreen.Open` cũng đóng.
- **Nút chơi hiện lại (B6).** `WorldScreen.DropTransition` gọi `SetPlayVisible(true)` khi còn màn chuyển cảnh dở (đăng xuất giữa lúc vào trận).
- **Cánh của thú người khác (B10): không đổi.** Trong trận cờ cánh của thú là `sqew != null` (`sqeb.java:79`) với `sqew.f(sqcc.ao)`;
  giả lập `sqew.f(I)` 0xbf3cd0 (`emu/sqew_f.py`): 0 → null, khác 0 → `new sqew`. Người khác trên bản đồ: `sqcc.ak = (ao ≠ 0)`
  (`sqpv.aa70`, `emu/sqpv_ak.dis`: `GetIntField` 0x18f1334, `cbz`/`mov w8, 1` 0x18f13bc, `SetBooleanField` 0x18f16a4). Vậy `look.wing ≠ 0`
  là đúng binary cho người khác và cho trận; `PlatformBody.Flies` (thêm món loại 4 không hình) chỉ áp cho nhân vật mình (`sqcc.b()`).
- **Biến tĩnh qua đăng xuất (B11): không đổi.** `sqir.c` là `public static byte` (jadx `sqir.java:20`), không có chỗ Java nào đặt lại khi
  đăng xuất; `MapSpawn` giữ như game. Cài đặt tự đánh cũng giữ (chưa thấy binary xoá).



<a id="rea-tĩnh-0312"></a>

## REA tĩnh 03/12

Đọc tiếp các ❓ không cần game chạy. Bằng chứng ở `captures/evidence-static-rea/sr-map/` (`emu/`, `phys/`). Đường dẫn remake tính từ
`games/Assets/Games/`.

| # | Kết quả | Bằng chứng |
|---|---|---|
| 12 | ❌ chưa sửa. Khoảng bám ±20 (`PhysicsSpec.Snap`) chỉ lộ trên dốc: bộ so từng tick của vòng 7 (`evidence-fix789-r8/harness/claude/cmp_after_s_claude.out`) còn lệch đúng các ca đi qua dốc: `c_off_right` M7 x 1150 hàng 528: native bước 1189 → 1214 (+25) và rơi theo mặt dốc 528, 542, 555 …; remake 1189 → 1202 (+13), y 529,5, 542,5 …; `c_off_right_rel`, `c_off_right_lr`, `d_fall_up_hold_m7`, `slope_up`, `slope_down` cùng gốc. Cần đọc nhánh dốc của `sqcf.a` (0x8fa38c…0x918d08, chạy phải 0x90c2b4: bước 27 rồi 13, `k` = 10 khi xuống dốc) rồi viết lại `Ground()`/bước trên dốc; việc lớn, để lượt riêng | file `.out` nêu |
| 17 | ✅ Giả lập `sqfa.a_` 0xc31af4 trên một `sqci` với bảng đứng `{10 × 0, 8 × 1}, {1}`, đặt hàng bằng `sqfa.b_(0)` 0xc307d0: với `c` = true (khởi tạo Java `sqfa.java:51`, đọc ở `GetBooleanField c` 0xc33874) `o` đi 1 … 17 rồi về 0, `l` giữ 0 (không sang hàng `{1}`); với `c` = false thì đứng ở 17. Frida `captures/frida/hero3.out` (đứng yên): `l` 0, `o` … 17, 0, 1 … 17, 0. Remake lặp: khớp | `emu/stand_loop.py` |
| 24 | ✅ Bộ so từng tick của vòng 7 (native theo khung, đường phím thật): `c_fly_up_stop`, `d_fly_tap_u`, `d_fly_u2_rel`, `d_fly_ur_rel_all`, `d_fly_r_rel`: nhả hết phím thì trạng thái 0 ngay tick đó, giữ y, không rơi; remake trùng (OK). Thêm 6 ca bay của 07 #14 (`phys/cmp_fly.out`) | `evidence-fix789-r8/harness/claude/cmp_after_s_claude*.out`, `phys/cmp_fly.out` |
| 27 | ❌ → đã sửa ở 07 (#2–#4: không vòng đặt sẵn, trạng thái đầu `sqir.c`); [verify2](verify2-07-08-09.md) B1 PASS | 07 |
| 102 | ❌ → đã sửa. Giả lập `sqlp.f(3)` 0x124b1e0 với thân dựng như `sqlp.a(sqcc)` và `sqcq.g` thật, đọc trường theo tên đầy đủ (`com.mh.sqlp.d`; bản `other_f3c` đọc sai nên từng ghi "không đổi `d`"): cho cả người khác (`u` = 1) và nhân vật mình, `f(3)` chỉ ghi `t`, `ac`, `j = 3` rồi `g.b_(0)` (hàng `{0, 0, 0}` của tấm thang, động tác 5); `d` vẫn là tấm thang `g` do `f(8)`/`f(2)` đặt, bước 0. Với người khác, lần gọi `sqlp.a_()` 0x123c048 thứ nhất giữ `j = 3`, `d = g` (bước 1); lần thứ hai đặt `j = 0` **và `d = e`** (thân đứng, bước 0), các lần sau `e` chạy 0, 1, 2 (`emu/other_f3d.out`). Hàm vẽ `sqlp.a_(sql, II)` 0x1237ff4 lấy thân từ `d` (GetObjectField ở 0x1238ae4), nên từ tick thứ hai thấy hình đứng. Nhân vật mình (`u` = 0) giữ `j = 3`, `d = g` (`sqcf.a` lo). Remake trước đây vẽ hình đứng ngay ở trạng thái 3. Sửa: `PlayerTrack.Motion/Steps(3)` = động tác thang, `LadderHold`; `PlayerTrack.Shown` + `PlayerView.Tick`: tick thứ hai liên tiếp ở 3 thì vẽ đứng (`PlayerTrackSpec.LeaveTicks` = 2). Người khác vào tầm nhìn ở trạng thái 3: hàm dựng `PlayerView` gọi `Pose(3)` (ứng với `f(3)`, chưa phải tick), tick đầu vẫn thang (`a_` lần 1), tick hai đứng (`a_` lần 2): cùng số tick như khi đổi sang 3 giữa chừng, không thêm tick thang. **Còn mở:** `sqlp.a(sqt)` 0x1261110 so `j` với trạng thái gói `sqkj.c` trước khi gọi `f`; chưa giả lập nên chưa biết mẫu vẫn là 3 thì có gọi lại `f(3)` không (remake giữ đứng tới khi mẫu đổi), và đường vào tầm nhìn có gọi `f(trạng thái gói)` ngay không. Test `StaticReaMapTests.Other_player_leaving_a_ladder_shows_ladder_frame_0_for_one_tick_then_stands`, `…Other_player_entering_view_in_state_3_gets_no_extra_ladder_tick` | `emu/other_f3d.py` |
| 68, 70 | ❓ chưa đọc lượt này | — |
