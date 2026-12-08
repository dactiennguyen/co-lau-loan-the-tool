# Checklist lối chơi 8: hết trận, đồ rơi, NPC, bóng chat, thú cưng (bước 1–2, chỉ đọc)

Ngày 01/12. So bản Unity `games/` (cây làm việc hiện tại) với binary game 1.1.2
(`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx `captures/apk-1.1.2-vc9/jadx`). Bước này chỉ đọc và ghi lại, **không sửa mã**.
Phần đã có ở checklist khác chỉ dẫn link, không làm lại:

- Banner thắng/thua (tâm, khung `{0,0,0,2,1,2}`, giữ 45 tick): [03 #45](03-battle-board.md); cỡ vẽ 1×/2× còn ❓ ở [03 #46](03-battle-board.md).
- Trạng thái 9/16/19 dùng hằng 30/15/15: [03 #97](03-battle-board.md); hộp Kỹ năng/Túi đồ ẩn ở trạng thái 9: [03 #102](03-battle-board.md).
- Bóng chat trong trận chưa có: [03 #122](03-battle-board.md). Tư thế thua: [04 B14](04-fighters-skills.md); tư thế thắng còn ❓ ở [04 B16](04-fighters-skills.md).
- Thú cưng trong trận chưa có: [04 E3](04-fighters-skills.md) (mục 5 dưới đây chỉ thêm phần E3 bỏ qua vì chưa đọc).
- Chỗ đứng sau trận: [02 #32](02-transition-hud.md), [07 #19](07-spawn-move-mapchange.md).
- NPC: chỗ đặt, tên GOLD ở `B − 20`, công thức dấu hỏi và ảnh chọn: [01 #94–#96](01-map.md); thứ tự vẽ NPC → đồ rơi → vật trong khung camera:
  [01 #103](01-map.md); thú cưng trên bản đồ (hạt giống, làm mượt, đi theo): [01 #106–#108](01-map.md).

## Cách làm

- **trace** (`trace`): liệt kê lệnh gọi JNI bằng `jtrace.py`. Bản sao trong scratchpad `a08/jt/` sửa một chỗ: bỏ dòng tiêu đề `vaddr` của
  `r2 ir` (làm script dừng với `com_mh_sqkn_258`). Kịch bản `a08/tr.sh`, `batch.sh`, `batchf.sh`; đầu ra ở `a08/jni/` (cả lớp `sqnc`, `sqlp`,
  `sqmx`, `sqir`, `sqlf`, `com.f.sqa`, `sqdn`, `sqeb`, `sqkv`, `sqii`, `sqhg`).
- **Giả lập** (`giả lập`): unicorn `.claude/skills/mock-ui/scripts/jni/emu/` với `EmuX` (thêm `bastore/baload`, `Math.round`), kịch bản ở
  `a08/emu/`: `kvtick3.py` (NPC tick), `kve.py` (`sqkv.e()`, `sqkv.c(II)`), `ch3.py`/`knd*.py` (bóng chat), `lpa38.py`, `drop.py`
  (`sqir.a71`), `hg.py` (rơi), `hft.py` (hết hạn), `hfd.py` (vẽ hòm), `zc.py` (thú trong trận), `nca4.py` (đếm `E`).
  Giả lập gọi `super.x()` trên chính lớp con (lỗi dispatch của `emu.py`), nên các kịch bản thay `a_` của lớp cha bằng hàm rỗng.
- **jadx** (`jadx`): hàm dựng Java, hằng `static final`. **APK** (`apk`): danh sách tệp trong `base.apk`.
- Không dùng điện thoại, không chạy Codex. `app/cllt.db` không giữ nội dung gói `s2c/1256`/`1182`, nên phần gói lấy từ
  [13-drops-items](../events/13-drops-items.md) và [05-battle](../events/05-battle.md).
- Đường dẫn remake tính từ `games/Assets/Games/`. Đơn vị: client, y hướng xuống. `sqjp.a(n)` = `floor(3n/2)` khi `sqfe.n` (01-map).

Ký hiệu cột **Khớp?**: ✅ khớp · ❌ lệch hoặc thiếu (ghi người chơi thấy gì) · ❓ chưa chứng minh được (xem "Còn mở").

## 1. Hết trận

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1 | Âm thanh lúc thắng/thua | `Runtime/UI/Screens/Battle/EndBannerView.cs:33-38` chỉ hiện ảnh, không phát âm | `sqmx.g(int)` chỉ lấy `sqmx.k`/`sqmx.j` (`text_win`/`text_lose`) rồi gọi `sqdt.a`; không có lời gọi `sqnj`. APK không có tệp âm thắng/thua (chỉ `atk_*`, `board_*`, `move_*`, `skill_*`, `ui_item_use`, `ui_level_up`, `boss_tiger_roar`) | `sqmx.g60` 0x144465c, `sqdt.a1` 0xafa964 | trace + apk | ✅ |
| 2 | Banner có mờ dần không | `EndBannerView.cs:45-56` màu trắng cố định, chỉ đổi khung | `sqdt` là `sqfa` 3 khung, `F = false`, `b_` chỉ đổi khung; không có `setColor`/alpha trong `b_` | `sqdt.b_2` 0xafb780 | trace | ✅ |
| 3 | Thời gian từ banner tới rời trận | `Core/Battle/Rules/BattleFlowSpec.cs:32-33` 51 + 15 tick; `Core/Battle/Rules/BattleFlow.cs:431-445` | `sqnc.a4` lấy số `sqmx.g` trả về (`sqdt.a` = 45 + 6 = 51) ghi đè `E` (0x14b476c); `E` giảm 1 mỗi tick (giả lập: 2 → 1 → 0, trạng thái giữ nguyên tới khi `E` = 0); trạng thái 16 `E = 15` | `sqnc.a4` 0x14b4000 / 0x14b476c, 0x14b0954 | trace + giả lập (`nca4.py`) | ✅ (bổ sung cho 03 #97: 30 của `d(9)` bị 51 ghi đè) |
| 4 | Dữ liệu phần thưởng | không đọc (`BattleFlow.cs:431-434` chỉ hiện banner) | `s2c/19` end = 1: `sqpv.a50` đọc `won` vào `sqsz.e`, rồi `sqpv.a53` đọc 4 `i32` và hai mảng `n × {from, to}` (bảng mốc EXP) vào `sqsz` loại 8 (`v, x, w, y, z, A, B`); `sqnc.w69` chuyển sang `sqnc.a48(won, …, A, B)`, hàm này ghi tĩnh `sqdn.k, l, m, n` và ba tĩnh khác rồi `d(9)` | `sqpv.a50` 0x18c8718…0x18c9300, `sqpv.a53` 0x18cdac4, `sqnc.w69` 0x155f1a8 (0x156898c), `sqnc.a48` 0x1534078 | trace | ❓ (nghĩa từng `i32` và việc hiện ra: xem #5) |
| 5 | Hộp kết quả sau trận | không có | `com.mh.sqdn` (hộp `sqfg` 242 × …, giữa màn): tiêu đề "Thưởng" (thắng) / "Điểm Phạt"; hình 9213 / 9214 (thiếu thì `sqy.p`/`sqy.q`); "Cấp: ", "Điểm Thu Thập", số `"+" + n` (`sqdn.d`), con số và thanh EXP đếm dần theo `N` (`sqdn.h`); nút "Đóng". Chỉ dựng ở `sqlf.D()` khi `sqlf.l && sqdn.n != null && sqdn.m != null`, rồi `sqir.a(sqfx)` hiện trên bản đồ. Không tìm thấy chỗ nào gán `sqlf.l` (clinit `sqlf` không gán; không có trong `sqnc`, `sqmx`, `sqlp`, `sqir`, `sqlf`, `com.f.sqa`, `sqdn`, `sqhr`) | `sqdn` jadx; `sqdn.b2` 0xa7bc20, `h5` 0xaa00fc, `d3` 0xa9ee34; `sqlf.D19` 0x1139a14 (0x1139c18, 0x113a520) | jadx + trace | ❌ thiếu (sửa sau bước 3): **không phải mã chết**. `sqlf.l` được ghi ở `sqmb.v` 0x1313b8c (`= sqmb.g != 9`, trận đánh quái `g` = 0) và `sqma.b` 0x12d0798 / 0x12d08b8; `D()` chạy qua `sqiq.m_` → `sqlf.a(IZ)` → `sqli.run` → `sqlf.D()`. Xem “Đối chiếu Codex” |
| 6 | Số liệu trước trận cho hộp kết quả | không có | lúc vào trận `com.f.sqa.a46` ghi `sqdn.h = sqcc.P`, `sqdn.i = sqcc.M`, `sqdn.j = sqcc.N` của nhân vật | `com.f.sqa.a46` 0x24d8be8 (0x24d9520, 0x24da818, 0x24dac60) | trace | ❌ thiếu (sửa sau bước 3), cùng hộp #5 |
| 7 | Câu "Thua trận, mất N kinh nghiệm" | server gửi (`game-server/crates/core/src/battle/rewards/mod.rs:70`); client hiện ra sao chưa rõ | chữ do server gửi trong `s2c/1256` ([10-quests](../events/10-quests.md)); lớp hiện `s2c/1256` trong 1.1.2 chưa đọc | — | gói | ❓ ([REA tĩnh 03/12](#rea-tĩnh-0312): chưa tìm ra bộ hiện; đã đo: dải thông báo giữa màn) |
| 8 | Màn chuyển khi về bản đồ | `Runtime/UI/Screens/World/WorldScreen.Attack.cs:62-75` dựng lại bản đồ ngay, hiện HUD | `sqnc.o()` → `sqmb.v()` xin bản đồ (`c2s/11`), chờ `s2c/11`; `sqiq.e(1)` ẩn `sqlf.v`, luồng nạp dựng `sqir`, `Thread.sleep(100)`; có màn nạp hay không chưa đọc | `sqnc.o47` 0x153367c, `sqmb.v` 0x1313794 | trace | ✅ ([REA tĩnh 03/12](#rea-tĩnh-0312)): không có màn nạp, hộp chờ hay hiệu ứng mờ |

## 2. Đồ rơi trên bản đồ và nhặt

Remake chưa có đồ rơi trên bản đồ (game-server đã có `crates/core/src/ground/`). Các dòng dưới đây ghi đủ hành vi binary để dựng.

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 9 | Lớp và hình hòm | thiếu | `com.mh.sqhf extends sqhj`: ảnh `sqh.d` = `itemchest` 25 × 18, 1 khung; bảng khung `k` = `{{0},{0},{0},{0}}` (4 động tác, đều khung 0); trên hòm không vẽ chữ hay số lượng | `sqhf` jadx; `sqir.a71` 0xfa8160 / 0xfa8a50 | jadx + giả lập (`drop.py`) | ❌ thiếu |
| 10 | Tạo hòm khi có `s2c/1182`/`1184` | thiếu | `sqir.a71`/`a73` nhận bản ghi `sqhl(a món, b giây còn lại, c x, d y)`: `new sqhf()`; `f(b)` → `u = b`; `e = món`; `d = món.o` (uuid); `a_(x, y − D)` (đáy hòm ở y); `b(1)`; `a(1)` (`l = 1`, `b = a`); `f = ±1` theo `sqtf.a(2)` (ngẫu nhiên); thêm vào `sqjl.i` | `sqir.a71` 0xfa53ec, `sqir.a73` 0xfae9e0, `sqhf.a2` 0xdaf628, `sqhf.f1` 0xdaf320 | trace + giả lập | ❌ thiếu |
| 11 | Nảy lúc xuất hiện | thiếu | mỗi tick `sqir.L` gọi `sqhg.a(hòm, sqt)`: trạng thái 1 (lên) `y −= b; b −= 1` với `b` đầu = `a` = `sqjp.a(3)` (4 khi `sqfe.n`): y −4, −3, −2, −1 (lên 10 đơn vị trong 4 tick); rồi trạng thái 2 (rơi) `b += 1`, trần 4: y +1, +2, +3, +4, rồi +4 mỗi tick tới đất | `sqhg.a4` 0xdb4b8c, `sqir.L25` 0xf51750 | giả lập (`hg.py`, tick 0–8: 596, 593, 591, 590, 590, 591, 593, 596, 600) | ❌ thiếu |
| 12 | Thứ tự vẽ | thiếu lớp đồ rơi | `sqjl.i`/`h` vẽ sau NPC, trước quái và người chơi ([01 #103](01-map.md)) | 0xfffab4 | trace (01) | ❌ thiếu |
| 13 | Hết hạn và nháy | thiếu | `sqhf.b_`: `g` = `sqcz` khởi lúc tạo, `g.h()` = (giờ máy − mốc) / 1000 (giây; chia 1000 bằng hằng nhân 0x20c49ba5e353f7cf). `h ≥ u`: đảo `t` mỗi tick (hiện/ẩn 40 ms). `h ≥ u + 1`: `d(false)`, rồi `sqir.L` xoá khỏi `sqjl.i`, đóng hộp Nhặt nếu đang mở cho hòm đó, bỏ `sqlp.J` nếu đang chọn. Vậy hòm chỉ nháy trong giây cuối | `sqhf.b_3` 0xdafd04 (0xdb049c, 0xdb0afc), `sqcz.h13` 0xa0d854, `sqir.L25` 0xf518d4…0xf529a8 | giả lập (`hft.py`: u 601, h 600 giữ, 601 đảo, 602 đảo + `d(0)`) | ❌ thiếu |
| 14 | Vẽ hòm và dấu chọn | thiếu | `sqhf.a_`: `t` đúng thì vẽ hòm (`sqhj.a_`); hòm đang chọn (`sqlp.J == this`) thì vẽ `iconfocus` (`sqh.q`, 18 × 13) neo 33 (đáy-giữa) ở `(A + C/2, B − sqjp.a(4))` (= B − 6 khi `sqfe.n`), vẽ cả lúc `t` tắt | `sqhf.a_4` 0xdb0f2c, `sqhj.a_2` 0xdbe434 | giả lập (`hfd.py`: (112, 96) với A 1000, C 25, B 600, gốc (−900, −500), không co giãn) | ❌ thiếu |
| 15 | Nhặt: hộp hỏi | thiếu | chọn hòm rồi chạm → `sqir.c(sqhj)`: lưu `ae` = hòm, `af` = món, `ag` = true, mở hộp món với hai nút "Nhặt" / "Bỏ qua"; "Nhặt" gửi `c2s/1188 (uuid)` ([13-drops](../events/13-drops-items.md#nhặt-đồ)) | `sqir.c81` 0xfca2d8 (cs 146, 147) | trace | ❌ thiếu |
| 16 | Nhặt: hình lúc mất hòm | thiếu | `s2c/1183` → `sqir.b`: tìm hòm theo uuid (`sqhj.d.equals`), `removeIndex` ngay: hòm biến mất tại chỗ, không bay về nhân vật, không có hiệu ứng; đóng hộp món nếu đang mở. Không gọi âm (`sqnj`) ở `c`, `b`, `L`; APK không có tệp âm nhặt đồ | `sqir.b72` 0xfa9edc (0xfaad00, 0xfab768) | trace + apk | ❌ thiếu |
| 17 | Hướng ngang `f` và chạm đất | thiếu | `f = ±1` ngẫu nhiên, `c = 0` sau hàm dựng; mỗi tick dò ô 3 lần `sqt.a(II)`; cách đổi trạng thái khi chạm đất và có trôi ngang hay không chưa giải | `sqhg.a4` 0xdb4b8c, `sqhg.b5` 0xdba67c | giả lập (một phần) | ❌ → đã sửa (verify-07-08-09 “Cần sửa” 3, vòng 2–3; verify4 #2 PASS; [REA tĩnh 03/12](#rea-tĩnh-0312)) |
| 18 | Chữ báo khi nhặt | server gửi `s2c/1256` "Bạn vừa nhận được …" (`game-server/crates/core/src/ground/tests.rs:242`); client hiện thế nào chưa rõ | chữ của server ([13-drops P3](../events/13-drops-items.md#p3)); lớp hiện `s2c/1256` chưa đọc | — | gói | ❓ ([REA tĩnh 03/12](#rea-tĩnh-0312): như #7) |

## 3. NPC trên bản đồ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 19 | Hình đứng | `Runtime/UI/Screens/World/MapEntities.cs:171-173` động tác 0 của `.fx`; `:208-211` `StepAt(tick)` theo tick | `sqii` dựng `sqfa.a(sqdx, i2)`, `g(0)` (động tác 0); `sqii.a_()` gọi `j.a_()` mỗi tick; `sqkv.a_()` gọi lớp cha trước. Nhịp khung lấy từ `.fx` như quái ([01 #17, #76](01-map.md)) | `sqii` jadx; `sqii.a_8` 0xe7eac8; `sqkv.a_13` 0x10af5dc | jadx + trace + giả lập | ✅ |
| 20 | Dấu hỏi nhiệm vụ nháy | không vẽ dấu ([01 #96](01-map.md) ❌) | `sqkv.a_()`: `n += 1`; `n ≥ 20` thì `n = 0`, `o = !o`. `e()` = `o && sqin.r != null && jn.c == sqin.r.a()` (giả lập: `o` sai thì 0 dù khớp mã; `o` đúng và khớp thì 1). Dấu `quest` (25 × 25) hiện 20 tick, tắt 20 tick (chu kỳ 1,6 s). [map-entities](../map-entities.md#npc-sqkv) ghi `!sqkv.o`: giả lập cho thấy không có dấu phủ định | `sqkv.a_13` 0x10b0258 (`cmp w8, 0x14`), `sqkv.e7` 0x10ac52c | giả lập (`kvtick3.py`, `kve.py`) | ❌ thiếu: NPC giao nhiệm vụ không có dấu hỏi nhấp nháy |
| 21 | Ảnh chọn nhảy theo dấu hỏi | `MapEntities.cs:198` `BubbleBottom(Top, false, 0)` cố định ở B − 15 | `h()` = `B − (e() ? cao quest + 10 : 15)`: khi NPC là đích nhiệm vụ, `i-npc-action-normal` đổi giữa B − 35 và B − 15 mỗi 20 tick | `sqkv.h10` 0x10adb90, `c5` 0x10ab9bc | trace + giả lập (`e()`) | ❌ ảnh chọn đứng yên, game nhảy lên xuống theo nhịp dấu hỏi |
| 22 | Chạm ảnh chọn | `MapEntities.cs:186-192` nút chỉ phủ hộp hình NPC; ảnh chọn (trên đầu) không bấm được | `sqkv.c(x, y)`: chỉ khi `f()` (NPC đang chọn), trúng khi `g − 18 ≤ x ≤ g + 18` và `h − 36 ≤ y ≤ h` (ảnh 36 × 36 đáy-giữa ở `(g(), h())`) | `sqkv.c11` 0x10ae228 | giả lập (`kve.py`: g 100, h 200 → x 82–118, y 164–200; không chọn → không trúng) | ❌ chạm ảnh "i" trên đầu NPC không mở thoại |
| 23 | Chạm vào thân NPC | `MapEntities.cs:192` chạm thân = nói chuyện | đường chạm thân NPC (chọn `sqlp.H` rồi mới bấm ảnh?) chưa đọc | — | — | ❌ → đã sửa ([REA tĩnh 03/12](#rea-tĩnh-0312)): chạm lần đầu chỉ chọn, đã chọn mới nói chuyện |
| 24 | Cờ `h` và đếm ngược `i` | không có | `h` đúng: `i -= 1` mỗi tick, `i = 0` thì `h = false`. Ai bật `h` chưa tìm; `sqii.b()` trả `h` | `sqkv.a_13` 0x10b0710…0x10b10b0, `sqii.b9` 0xe7f14c | giả lập + `writers.sh` | ✅ (sửa sau bước 3): không chỗ nào bật `h` = true. Chỉ có hàm dựng `sqii` (jadx :50, :83, :107) và `sqkv.a_` 0x10b10b0 ghi `h` = false, nên bộ đếm không bao giờ chạy và không có gì hiện ra. Remake không có cũng khớp |
| 25 | Bóng thoại NPC `sqdl` (`sqkv.m`) | không có | `sqkv.a_()` gọi `m.a_()`, `sqkv.b(sql, x, y)` vẽ `m`. `sqdl(chữ, x, y, rộng, cao, Z)`: xuống dòng ở `rộng − 20` (`sqey.a`), cao = `min(số dòng × cao sqey.b + 20, cao)`, đặt `(x − rộng/2, y − cao)`. Ai dựng `sqdl` cho NPC chưa tìm | `sqdl` jadx; `sqkv.b12` 0x10aeef8 | jadx + trace + `writers.sh` | ✅ (sửa sau bước 3): `sqkv.m` là `private`, jadx không gán, và trong 219 hàm của 7 lớp có tên `sqkv` chỉ có lệnh đọc (`sqkv.a_` 0x10af9a4 / 0x10afcc0, `sqkv.b` 0x10af138 / 0x10af380), nên `m` luôn null và bóng thoại NPC không bao giờ vẽ. `sqdl` chỉ được dựng ở `sqhe` (hướng dẫn sửa đồ, 0xd66194). Remake không có cũng khớp |

## 4. Bóng chat trên đầu nhân vật

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 26 | Lớp | không có bóng chat (bản đồ và trận; trận: [03 #122](03-battle-board.md)) | bản đồ: mỗi `sqlp` có `v` = `sqkq`, giữ `sqkn(0, 0, 200, 20)` (`sqkn extends sqch`, ghi đè hàm vẽ); trận: `sqmx.S` = `sqch` gốc. Hai lớp vẽ khác nhau, ảnh khác nhau (#27, #28) | `sqkq` jadx; `sqkn.a_8` 0x1087390; `sqch.a_3` 0x94ab60 | jadx + trace | ❌ thiếu |
| 27 | Ảnh trên bản đồ | thiếu | `sqkn.i` = NinePatch `bubble_chat` (`sqh.fG`), `bubble_chat_me` (`fH`), `bubble_chat_clan` (`fI`), lề 10; đuôi `com.mh.d.sqa.b(n)`: 1 → `bubble_chat_me_tail`, 2 → `bubble_chat_clan_tail`, còn lại `bubble_chat_tail`; chọn theo `sqkn.h` | clinit `sqkn` 0x108a3a4; `com.mh.d.sqa.b3` 0x1bb5830, `a2` 0x1bb5244 | trace + giả lập (`knd2.py`: h 0/1/2 → ô 0/1/2) | ❌ thiếu |
| 28 | Ảnh trong trận | thiếu | `sqk.aI` = NinePatch `ui/chat_bubble.png` (lề trái 6, lề trên 4; hai lề còn lại không hiện trong trace), `sqk.aJ` = `ui/chat_bubble_tail.png` | `com.d.sqk.b2` 0x2439204…0x2439b1c | trace | ❌ thiếu |
| 29 | Kích thước, xuống dòng | thiếu | rộng cố định = `e` (200 trên bản đồ); xuống dòng ở `e − 16` (`sqkn`) / `e − 12` (`sqch`) bằng `sqey.I.a(chữ, rộng)`; cao = số dòng × `sqey.I.b()` + 12 | `sqkn.a7` 0x1085998, `sqch.a1` 0x948bbc | giả lập (`knd.py`: cao dòng 17 → 1 dòng 29, 3 dòng 63; `ch3.py`: e 120 → rộng 120) | ❌ thiếu |
| 30 | Chỗ vẽ quanh điểm neo | thiếu | khung NinePatch ở `(x − C/2, y − D, C, D)` với `(x, y)` = điểm neo đáy-giữa; đuôi neo 17 (TOP\|HCENTER) ở `(x, y − 3)` (`Math.round(3.0)`) | `sqkn.a_8` 0x1087390, `sqkn.a1` 0x108408c | giả lập (`knd3.py`: neo (500, 300) → khung (400, 271, 200, 29), đuôi (500, 297)) | ❌ thiếu |
| 31 | Chữ | thiếu | phông `sqey.I`, `setColor(BLACK)` khi vẽ chữ, rồi trả `WHITE` | `sqkn.a_8` 0x1088cdc, 0x108a2d8 | trace | ❌ thiếu |
| 32 | Thời gian, biến mất | thiếu | bản đồ 65 tick (2,6 s): `sqkq` gọi `kn.a(chữ, d, 65)`; trận 100 tick (4 s): `sqch.a(chữ, I)` → `a(chữ, I, 100, 20)`. Mỗi tick `a -= 1`; về 0 thì `b = null`: biến mất ngay, không mờ dần | `sqkq.a3` 0x1094c30, `sqch.a2` 0x94a81c, tick 0x1085020 / 0x94e4b0 | trace + giả lập (`ch.py`: a 1 → 0, chữ null) | ❌ thiếu |
| 33 | Hàng đợi câu | thiếu | `sqkq.a(chữ)` thêm vào danh sách tối đa 5 câu (`size ≥ 5` thì bỏ câu đầu); câu kế hiện khi bóng đang trống | `sqkq.a1` 0x1092290 (`cmp w8, 5`), `sqkq.a3` 0x109329c | trace | ❌ thiếu |
| 34 | Bóng của mình và người khác | thiếu | `sqlp.a(chữ)` dựng `sqkq(u ? 1 : 0)`; vẽ ghi `sqkn.h` theo `u` → của mình `bubble_chat_me`, người khác `bubble_chat` | `sqlp.a38` 0x126cf6c, `sqlp.a_12` 0x123b8d0 | giả lập (`lpa38.py`: u false → 0, true → 1) + trace | ❌ thiếu. Thêm sau bước 3: người khác cùng nhóm (so `sqcc.f.ag` với `p.ag`, số dương khớp; 0x123a410…0x123b354) dùng biến thể 2 `bubble_chat_clan` |
| 35 | Điểm neo `sqlp` truyền cho bóng | thiếu | `v.a(sql, X, Y)` với `Y = w21 + sqci.C/2`, `X` từ `[sp, 0x40]`; chưa giải thành toạ độ trên đầu nhân vật | `sqlp.a_12` 0x123bf40 / 0x123bf58 | r2 | ❌ → đã sửa (A5, verify4 #1 PASS; [REA tĩnh 03/12](#rea-tĩnh-0312)) |

## 5. Thú cưng trong trận (phần E3 còn thiếu)

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 36 | Đặt chỗ | không có thú (`Runtime/UI/Screens/Battle/FighterView.cs:33`) | `sqeb.a_(x, y)` (đặt chỗ đứng: đầu trận, đổi cỡ màn) gọi `P.a(x + G.m()/2, y)`; `z.sqc.a(x, y)`: `sqj.a = x`, `sqj.c = y`, `e = true`, `sqj.e` = có cánh; đã có `sqi` thì `sqi.a(sqj, null)` (hiện lại cạnh chủ, như bản đồ) | `sqeb.a_12` 0xb512cc, `z.sqc.a1` 0x2073668 | trace + giả lập (`zc.py`) | ❌ thiếu |
| 37 | Mỗi tick | thiếu | `sqeb.a_()` gọi `P.a()`: lần đầu dựng `sqy` (`sqs.a().a(mã)`), `sqd`, `sqi`; rồi `sqi.a(sqj, sqp)`, `sqi.a(sqj, sqp, sqd.d())`, `sqd.a(sqi.c(), sqi.e(), …)`: cùng máy đi theo / động tác với bản đồ ([01 #108](01-map.md)); `sqp` = null nên không dò đất | `sqeb.a_14` 0xb59458, `z.sqc.a2` 0x2074cbc | trace | ❌ thiếu |
| 38 | Có theo cú lao không | thiếu | không: chủ (`sqj.a`, `sqj.c`) chỉ ghi ở `a(II)`; cú lao đổi `G` trong `sqeb.a1`, không gọi `a_(II)`, nên thú đứng chỗ cũ | `sqeb.a1` 0xb3f6d4, `z.sqc.a1` 0x2073668 | trace | ❌ thiếu |
| 39 | Hướng, tốc độ, tầm | thiếu | hàm dựng: `sqj.g = (bên == 1)` (bên 0 quay phải), `sqj.e` = có cánh, `sqj.d = 0` (chủ đứng), `sqj.h = sqjp.a(4)`, `sqj.i = sqj.j = 536870911` (không bao giờ dịch chuyển vì xa) | `z.sqc` jadx | jadx | ❌ thiếu |
| 40 | Vẽ và thứ tự | thiếu | `z.sqc.a(sql, x, y)`: khung `sqd.b(mã, sqc.c)` → `sqae`, vẽ tĩnh `a(sql, sqae, sqd.b(), sqi.a(), sqi.b(), sqi.d())` (như thú bản đồ). Trong `sqeb.a_(sql, II)`: bóng `m.b` → thú `P` → nhân vật `G` → `m.c` → chữ `p` | `z.sqc.a3` 0x20785f0 (0x2079e2c); `sqeb.a_13` 0xb51978, 0xb5276c, 0xb52908 | trace | ❌ thiếu |

## 6. Thú cưng trên bản đồ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 41 | Thú đi theo trên bản đồ | `Runtime/UI/Screens/World/PetView.cs`, `Core/Pet/PetFollow.cs`, `MapView.cs:93` (giữ theo yêu cầu người dùng) | 1.1.2 có mã: `sqlp.w` (`z.sqa`), đi theo `z.sqi`, động tác `z.sqd`; hạt giống, làm mượt, đi theo đã khớp ở [01 #106–#108](01-map.md); gói bật thú `s2c/1212` đã đọc 02/12: `sqiw.run` gọi `sqlp.h(mã)` ([character-sprites](../character-sprites.md#thú-cưng-trên-bản-đồ)); game-server gửi mã thú trong Players/PlayerUpdate | `sqlp.h34` 0x1266db8; `z.sqi.a` 0x209dec0 | trace | ✅ (giữ thú trên bản đồ là chủ ý, không tính lệch) |

## Tóm tắt

**41 dòng: 5 ✅, 25 ❌, 11 ❓.**

### Danh sách ❌, sẵn để sửa

> Danh sách này là của bước 1–2. Danh sách cuối, đã đối chiếu Codex, ở mục “Đối chiếu Codex (bước 3)” cuối file.

Đường dẫn tính từ `games/Assets/Games/`. Các dòng "thiếu" cần file mới; chỗ đặt gợi ý theo cấu trúc hiện có.

| # | Remake file:line → giá trị binary | Địa chỉ |
|---|---|---|
| 9 | mới `Runtime/UI/Screens/World/MapDrops.cs` (+ `Core/Map/DropSpec.cs`): hòm `itemchest` 25 × 18, 1 khung, không chữ | `sqhf` jadx, `sqir.a71` 0xfa8160 |
| 10 | mới `Core/Map/GroundDrop.cs`: nhận `s2c/1182`/`1184` (`uuid, x, y, giây còn lại`), đáy hòm ở y, `u` = giây còn lại, hướng `±1` ngẫu nhiên | `sqir.a71` 0xfa53ec, `a73` 0xfae9e0 |
| 11 | `GroundDrop`: lên `b` = `sqjp.a(3)` = 4 rồi `b −= 1` (y −4, −3, −2, −1), rồi rơi `b += 1` trần 4 tới đất, 1 bước mỗi tick 40 ms | `sqhg.a4` 0xdb4b8c |
| 12 | `Runtime/UI/Screens/World/MapView.cs` thêm lớp đồ rơi giữa lớp NPC và lớp quái | `sqjl.a(sql,II,sqno)` 0xfffab4 |
| 13 | `GroundDrop`: đồng hồ giây từ lúc tạo; `giây ≥ u` → ẩn/hiện mỗi tick; `giây ≥ u + 1` → xoá, đóng hộp Nhặt của hòm đó, bỏ chọn | `sqhf.b_3` 0xdafd04, `sqcz.h13` 0xa0d854, `sqir.L25` 0xf529a8 |
| 14 | `MapDrops.cs`: hòm chọn thì `iconfocus` đáy-giữa ở `(A + C/2, B − 6)`, cả lúc nháy tắt | `sqhf.a_4` 0xdb0f2c |
| 15 | `MapDrops.cs` + `NpcDialog`-kiểu hộp món: nút "Nhặt" (gửi `c2s/1188 uuid`) / "Bỏ qua" | `sqir.c81` 0xfca2d8 |
| 16 | `GroundDrop`: `s2c/1183` → xoá hòm ngay, không bay, không âm; đóng hộp nếu đang mở | `sqir.b72` 0xfa9edc |
| 20 | `Runtime/UI/Screens/World/MapEntities.cs:198` + `Core/Map/MapEntitySpec.cs:13-14`: vẽ `quest` (25 × 25) đáy-giữa `(A + C/2, B − 10)` khi NPC là đích bước nhiệm vụ **và** `o` đúng; `o` đảo mỗi 20 tick (hiện 20, tắt 20) | `sqkv.a_13` 0x10b0258, `sqkv.e7` 0x10ac52c |
| 21 | `MapEntities.cs:198`: ảnh chọn ở `B − (e() ? 35 : 15)` tính lại mỗi tick (đổi theo #20) | `sqkv.h10` 0x10adb90 |
| 22 | `MapEntities.cs:186-192`: thêm vùng bấm 36 × 36 đáy-giữa ở `(CenterX, đáy ảnh chọn)`, chỉ khi NPC đang chọn → `Talk` | `sqkv.c11` 0x10ae228 |
| 26 | mới `Runtime/UI/Screens/World/ChatBubble.cs` (bản đồ, mỗi người chơi) và dùng lại cho trận (`Runtime/UI/Screens/Battle/BattleScreen.cs:124`, 03 #122) | `sqkq` jadx, `sqkn.a_8` 0x1087390, `sqch.a_3` 0x94ab60 |
| 27 | `ChatBubble.cs`: NinePatch `bubble_chat` / `_me` / `_clan` lề 10, đuôi `bubble_chat_tail` / `_me_tail` / `_clan_tail` | clinit `sqkn` 0x108a3a4, `com.mh.d.sqa.b3` 0x1bb5830 |
| 28 | `ChatBubble.cs` (trận): NinePatch `ui/chat_bubble.png` (lề 6 / 4), đuôi `ui/chat_bubble_tail.png` | `com.d.sqk.b2` 0x2439204 |
| 29 | `ChatBubble.cs`: rộng 200 (bản đồ) / `e` (trận), xuống dòng ở `e − 16` / `e − 12`, cao = dòng × cao dòng + 12 | `sqkn.a7` 0x1085998, `sqch.a1` 0x948bbc |
| 30 | `ChatBubble.cs`: khung `(x − C/2, y − D)`, đuôi TOP\|HCENTER ở `(x, y − 3)` | `sqkn.a_8` 0x1087390 |
| 31 | `ChatBubble.cs`: chữ đen, phông `sqey.I` | 0x1088cdc |
| 32 | `ChatBubble.cs`: bản đồ 65 tick, trận 100 tick, hết thì biến mất ngay | 0x1094c30, 0x94a81c, 0x1085020 |
| 33 | `ChatBubble.cs`: hàng đợi 5 câu, bỏ câu cũ nhất khi đầy | `sqkq.a1` 0x1092290 |
| 34 | `ChatBubble.cs`: của mình dùng bộ `_me`, người khác bộ thường | `sqlp.a38` 0x126cf6c, 0x123b8d0 |
| 36 | `Runtime/UI/Screens/Battle/FighterView.cs:33`: dựng thú khi `sqq.a(mã)`, chủ = `(x + w/2, y)` chỉ lúc đặt chỗ đứng | `sqeb.a_12` 0xb512cc, `z.sqc.a1` 0x2073668 |
| 37 | `FighterView.cs`: mỗi tick chạy `PetFollow` + `PetAnimator` với chủ đứng yên, không dò đất | `sqeb.a_14` 0xb59458, `z.sqc.a2` 0x2074cbc |
| 38 | `FighterView.cs`: thú không theo cú lao (chủ không đổi khi lao) | `sqeb.a1` 0xb3f6d4 |
| 39 | `FighterView.cs`: hướng `g = (bên == 1)`, tốc độ `sqjp.a(4)`, tầm 536870911 | `z.sqc` jadx |
| 40 | `FighterView.cs`: vẽ thú sau bóng, trước nhân vật | `sqeb.a_13` 0xb5276c, 0xb52908 |

### Còn mở (❓, địa chỉ để đọc tiếp)

#8, #17, #23, #35 đã giải ở [REA tĩnh 03/12](#rea-tĩnh-0312); #7, #18 vẫn mở (ghi ở đó cách đã thử).

- **#4, #5, #6 hộp kết quả `sqdn`**: tìm chỗ gán `sqlf.l` (`SetStaticBooleanField` trên lớp `sqlf`) ngoài các lớp đã trace; ứng viên: lớp cài đặt
  (`com.mh.sqlr`, `com.mh.sqfe`) và bộ đọc gói. Nghĩa 4 `i32` của `sqpv.a53` 0x18cdac4 (EXP, tiền, …) và 3 tĩnh `cfields 928/936/944` của
  `sqnc.a48` 0x1534b48…0x1534d3c.
- **#7, #18 `s2c/1256`**: tìm bộ đọc `s2c/1256` của 1.1.2 (lớp có chuỗi "Bạn vừa nhận được " là `com.g.f.sqc`; bắt đầu từ `sqpv`).
- **#8 màn chuyển về bản đồ**: `sqiq.e` 0xeb0e38 và luồng nạp `sqir` (có màn nạp hay chỉ `Thread.sleep(100)`).
- **#17 chạm đất và trôi ngang của hòm**: giả lập `sqhg.a4` 0xdb4b8c với `sqt` thật (bảng ô của một map, 01-map dùng `sqt.h`/`g`), xem
  trạng thái 2 → 0 và cách dùng `f`; `sqhg.b5` 0xdba67c.
- **#23 chạm thân NPC**: bộ xử lý chạm của `sqir` (tìm lời gọi `sqkv.c(II)` và chỗ gán `sqlp.H`).
- **#24 cờ `h`/`i` của NPC**: tìm `SetBooleanField h` của `sqii` (ngoài `sqkv.a_13`).
- **#25 `sqdl`**: tìm `NewObject` với `(Ljava/lang/String;IIIIZ)V` của `com.mh.sqdl`.
- **#35 điểm neo bóng chat**: giả lập `sqlp.a_12` 0x1237ff4 tới 0x123bf58 với `sqci` có `C` biết trước.
- `bubble_chat_clan` (`sqkn.h = 2`): chưa thấy ai gán; xem các lời gọi `SetIntField h` khác trong `sqlp.a_12`.

### Cần quay video / điện thoại

- Hết một trận thắng và một trận thua, quay tới lúc về bản đồ: có hộp "Thưởng"/"Điểm Phạt" (#5) không, màn chuyển (#8), câu thông báo (#7).
- Một trận thắng có đồ rơi: hòm nảy (#11, đo 10 đơn vị lên), chạm đất, có trôi ngang không (#17); chạm hòm, hộp Nhặt, hòm biến mất (#15, #16),
  chữ báo (#18).
- Một hòm nằm tới lúc hết hạn: nháy trong giây cuối (#13).
- NPC giao nhiệm vụ đang theo: dấu hỏi nháy 20/20 tick và ảnh chọn nhảy (#20, #21); chạm thân NPC và chạm ảnh "i" (#22, #23).
- Gõ chat trên bản đồ (mình và người khác) và trong trận: ảnh, vị trí, thời gian (#26–#35).
- Một trận của nhân vật có thú cưng (#36–#40).

## Đối chiếu Codex (bước 3)

Ngày 01/12. Codex (`gpt-6.1-terra`, xhigh) đọc mù hai lô: lô a (#1–18, hết trận và đồ rơi) và lô b (#19–41, NPC, bóng chat, thú
cưng). Đề chỉ có số dòng, tên phần tử trung tính, tên lớp để bắt đầu và file:line của remake, không có giá trị, địa chỉ hay kết luận
của Claude. Các dòng ❓ được nêu thành câu hỏi mở. Codex chạy `-s workspace-write` trong thư mục trống, đọc repo ở chế độ chỉ đọc, dùng
r2, `jtrace.py` (bản sửa của `a08/jt`), `strref.py`, jadx, `app/cllt.db`. Không dùng giả lập. Kết quả thô nằm trong scratchpad
`codex-blind/08-a.md` và `08-b.md`. Phân xử dùng jtrace có cache (`settle78/tr.sh`). `settle78/writers.sh LỚP` trace **mọi** hàm
của mọi lớp có tên LỚP trong bảng chuỗi lớp (`register_methods`), để tìm mọi chỗ ghi một trường hay mọi chỗ gọi một hàm. Đã chạy
cho `sqlf` (914 hàm), `sqmb` (740), `sqdn` (285), `sqdl` (138), `sqii` (211), `sqkv` (219), `sqlp` (1 017) và `sqcc`.
Giới hạn: jtrace không đọc được tên ở lệnh dùng mã trường/phương thức cache (`cfields`/`cmethods`). Các lệnh ghi trường kiểu này
trong nhóm lớp `sqkv`, `sqii`, `sqcc` đã giải tay từ chuỗi pool: `sqir.d31` 0xf63078 là `ag`, các lệnh ở `sqhe` là `O`, `V`, `H`.
Không lệnh nào là `h`, `m` hay `ak`. Một lời gọi cache đã đổi kết luận: `sqkv.c(II)` có người gọi (#22).

### Hộp kết quả `sqdn` có phải mã chết không: **không**

Bước 1–2 không tìm thấy chỗ gán `sqlf.l`, vì chỉ trace các lớp `sqnc`, `sqmx`, `sqlp`, `sqir`, `sqlf`, `com.f.sqa`, `sqdn`, `sqhr`.
Trace 46 lớp có `com.mh.sqlf` trong bảng chuỗi lớp thì thấy hai hàm ghi `sqlf.l`. Codex đọc mù cũng tìm ra đúng hai hàm này:

1. `sqmb.v()` 0x1313794 (đường rời trận, `sqnc.o()` → `sqmb.v()`): `SetStaticBooleanField l` ở 0x1313b8c, giá trị
   `sqmb.g != 9` (`cmp w8, 9` 0x13139c0: bằng 9 thì `w8 = 0` 0x13139fc, khác 9 thì `w8 = 1` 0x1313a7c).
2. `sqma.b()` 0x12d0388 (`sqma extends sqnc`): `l = (i != 2)` (0x12d0798 / 0x12d08b8), rồi gọi `o()` → `sqmb.v()` ghi lại.

`sqmb.g` (byte tĩnh) chỉ được ghi ở `com.f.sqa.a46` 0x24d9930 và `sqmb.a20` 0x13131c0 (`writers.sh com.mh.sqmb`, 740 hàm).
`com.f.sqa.a46` là `a(sqcc, sqcc, Z, [B, [B, [B, I, B, B)`, và `sqmb.g` lấy byte cuối (`ldrb w8, [x29, 0x70]` 0x24d984c, tức đối số
trên ngăn xếp thứ 3). Hàm đọc `s2c/22` `sqpv.k` 0x18af1b8 truyền byte đó từ byte thứ hai của gói (`[sp, 0x30]` ← `[x29 − 0x48]`
0x18afc48; chính hàm đọc cũng so nó với 9 ở 0x18afe98). Cả 8 gói `s2c/22` trong `captures/**.jsonl` mở đầu bằng `00 00`. Vậy với
trận đánh quái, `sqmb.g = 0` và `sqlf.l = true`. Theo battle-skills.md:450, `sqmb.g == 9` là “Kiểu quyết đấu”.

Đường dựng hộp: `sqiq.m_` 0xeb512c, khi cảnh hiện tại là `sqmb`, lấy `sqmb.s` (`sqlf`) rồi gọi `sqlf.a(int, boolean)` (0xeb9eb4,
đối tượng nhận là `[x29 − 0x48]` nạp ở 0xeb9a34). `sqlf.a(IZ)` 0x11394a8 dựng `sqli(sqlf, int, boolean)` và đưa vào hàng chạy
(`b(Runnable)`). `sqli.run` 0x111e01c gọi `sqlf.a(sqlf)` (synthetic, 0x111e3d8), và hàm này gọi `sqlf.D()` (0x1167724). `D()` 0x1139a14
đọc `l` (0x1139c18), `sqdn.n` (0x1139d18) và `sqdn.m` (0x1139e3c) rồi mới dựng `sqdn`. `sqdn.n`/`m` là hai mảng mốc EXP do
`sqnc.a48` ghi từ `s2c/19` end = 1. Gói thật có n = 249 cặp (05-battle.md:441), nên hai mảng khác null.

Kết luận: sau một trận đánh quái, game có đường dựng hộp “Thưởng” / “Điểm Phạt” trên bản đồ. Remake không có hộp này → **#5, #6
thành ❌ (sửa sau bước 3)**. Vẫn nên quay video để xem hộp hiện lúc nào và hiện bao lâu: chưa đọc xong `sqiq.m_` gọi `sqlf.a(IZ)` ở
nhánh nào, và `sqlf.x()` (0xeb95c4) điều kiện gì.

### Bảng đối chiếu

**Đồng ý 32/41 dòng** (lô a 13/18, lô b 19/23). Chín dòng còn lại đều là Claude có giá trị (❌ hoặc ✅) còn Codex để ❓ vì chưa trace
xong; Codex không đưa giá trị nào trái với Claude. Không dòng nào hai bên ra kết luận ngược nhau. Ba dòng ❓ chung (#5, #24, #25)
được giải ở bước này, cùng #6 đi theo #5.

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| 1 | ✅ | ✅ | ✅ |
| 2 | ✅ | ✅ | ✅ |
| 3 | ✅ 51 + 15 | ✅ 51 + 15 (68 lượt, 2,72 s cả hai bên) | ✅ |
| 4 | ❓ | ❓ (đọc 4 `i32` + 2 mảng vào `sqsz`) | ❓: nghĩa 4 số chưa đọc từ code. Gói đo được: EXP, tiền (05-battle.md:441). Các giá trị này hiện trong hộp #5 |
| 5 | ❓ có thể mã chết | ❓ nhưng chỉ ra `sqlf.l` **có** người ghi (`sqma.b`, `sqmb.v`) | **❌ (sửa sau bước 3)**, xem mục trên: có người ghi, `sqmb.g` = 0 ở trận quái, `D()` có đường gọi |
| 6 | ❓ | ❓ | **❌ (sửa sau bước 3)**, đi theo #5 |
| 7 | ❓ | ❓ | ❓ (bộ hiện `s2c/1256`) |
| 8 | ❓ | ❓ | ❓ |
| 9 | ❌ | ❌ `itemchest` 25 × 18 | ❌ |
| 10 | ❌ | ❓ (chưa nối xong `1182`/`1184` → `sqir.a71`) | ❌ giữ (giả lập `drop.py`) |
| 11 | ❌ | ❓ (chưa tính xong dãy dịch chuyển) | ❌ giữ (giả lập `hg.py`: 596, 593, 591, 590, 590, 591, 593, 596, 600) |
| 12 | ❌ | ❓ (NPC → hòm → … → `sqlp` đúng, chưa rõ lớp `sqfk` giữa) | ❌ giữ: hòm vẽ sau NPC, trước người chơi (cả hai bên). Thứ tự hòm và quái theo 01 #103 |
| 13 | ❌ | ❌ | ❌ |
| 14 | ❌ | ❌ `iconfocus` 18 × 13 neo 33 | ❌ |
| 15 | ❌ | ❓ (hộp “Nhặt”/“Bỏ qua” và `sqnh.c46` dựng gói **1188** đúng, chưa nối nút → gói) | ❌ giữ |
| 16 | ❌ | ❓ (`removeIndex` ngay, chưa loại trừ hết âm/hiệu ứng) | ❌ giữ |
| 17 | ❓ | ❓ | ❓ |
| 18 | ❓ | ❓ | ❓ |
| 19 | ✅ | ❓ (nhịp khung chưa so hết) | ✅ giữ (nhịp `.fx` đã khớp ở 01 #17, #76) |
| 20 | ❌ | ❌ 20/20 tick, `quest` 25 × 25 | ❌ |
| 21 | ❌ | ❌ | ❌ |
| 22 | ❌ | ❌ | ❌. Kiểm thêm có ai gọi `sqkv.c(II)`: `sqir.g(II)` 0xfcd998 gọi `sqlp.H.c(x, y)` ở 0xfcf4a0, qua mã phương thức cache ở `[x24, 0xbf8]`, tên `c`, chữ ký `(II)Z` (chuỗi pool 0x10a, 0x1462, nạp ở 0xfd14e8). jtrace không đọc tên được các lời gọi cache kiểu này. Ghi chú P5 trên máy (12-skills-items.md, “Chạm biểu tượng trên đầu NPC không mở gì”) chưa khớp với code, nên đưa vào danh sách quay video |
| 23 | ❓ | ❓ (`sqir.g` → `sqlp.a(Object)` 0x1276f90) | ❓ |
| 24 | ❓ | ❓ (không thấy ai bật) | **✅ (sửa sau bước 3)**: không ai bật `h`, mã chết |
| 25 | ❓ | ❓ (không thấy ai gán `sqkv.m`) | **✅ (sửa sau bước 3)**: `sqkv.m` không bao giờ được gán, mã chết |
| 26 | ❌ | ❌ | ❌ |
| 27 | ❌ | ❌ (thêm: không vẽ được thân biến thể thì dùng ảnh kiểu trận, 0x1088430) | ❌ |
| 28 | ❌ | ❌ | ❌ |
| 29 | ❌ | ❓ (chưa biết `e` ban đầu của bóng trận) | ❌ giữ. Bản đồ: rộng 200 (hàm dựng `sqkq`). **Bóng trận: `e` còn mở** (`ch3.py` dùng 120 làm đầu vào thử, không phải giá trị thật) |
| 30 | ❌ | ❓ (`sqch.a_` còn nhánh 0x94b20c, 0x94c134) | ❌ giữ cho bản đồ (`sqkn`). **Chỗ đặt bóng trận còn mở** |
| 31 | ❌ | ❌ (`sqey.I` = `regular16`) | ❌ |
| 32 | ❌ | ❌ | ❌ |
| 33 | ❌ | ❌ | ❌ |
| 34 | ❌ | ❌ (thêm biến thể 2 khi cùng nhóm) | ❌. Giải được câu hỏi `bubble_chat_clan`: trace `sqlp.a_` 0x123a410…0x123b8d0 đọc `sqcc.f.ag` và `p.ag` (`sqaf`), so trường `c`, rồi ghi `sqkn.h` |
| 35 | ❓ | ❓ (`X = w21 + sqci.C/2` ở 0x123bf40) | ❓. Thêm: đối số thứ ba là `[sp, 0x38]` = `[sp, 0x48] + m.b` (0x1239fdc). Cặp (X, Y) này cũng được truyền cho `sqlp.b(sql, II)` (vẽ thân, 0x123a0dc) |
| 36 | ❌ | ❌ | ❌ |
| 37 | ❌ | ❌ | ❌ |
| 38 | ❌ | ❌ | ❌ |
| 39 | ❌ | ❌ | ❌ |
| 40 | ❌ | ❌ | ❌ |
| 41 | ✅ (chủ ý giữ) | ❓ (chưa so hết nhánh đi theo) | ✅ giữ (01 #106–#108) |

### ❓ đã giải ở bước 3

- **#5, #6 hộp kết quả `sqdn`:** không phải mã chết, thành ❌ thiếu.
- **#24 cờ `h`/`i` của NPC:** không ai bật, mã chết, thành ✅.
- **#25 bóng thoại NPC `sqdl`:** `sqkv.m` không bao giờ được gán, mã chết, thành ✅.
- Câu hỏi phụ `bubble_chat_clan` (cuối mục “Còn mở”): người khác cùng nhóm thì dùng biến thể 2 (#34).

### ❌ mới, đã xác nhận

- **#5** hộp “Thưởng” / “Điểm Phạt” sau trận và **#6** số liệu trước trận đưa vào hộp đó.
- Không có ❌ mới ngoài bảng. Codex xác nhận 23 ❌ của Claude; 5 ❌ còn lại (#10, #11, #12, #15, #16) Codex để ❓ và không có giá trị
  trái lại.

### Danh sách ❌ cuối, sẵn để sửa

Đường dẫn tính từ `games/Assets/Games/`. Các dòng “thiếu” cần file mới; chỗ đặt gợi ý theo cấu trúc hiện có.

| # | Remake file:line → giá trị binary | Địa chỉ |
|---|---|---|
| 5 | mới `Runtime/UI/Screens/World/ResultDialog.cs`; `Core/Battle/Rules/BattleFlow.cs:431-434` phải đọc phần kết quả của `s2c/19` end = 1. Khi về bản đồ và `sqmb.g != 9` (byte thứ hai của `s2c/22`; trận quái = 0) thì hiện hộp `sqfg` rộng 242, giữa màn: tiêu đề “Thưởng” (thắng) / “Điểm Phạt”, hình 9213 / 9214 (thiếu thì `sqy.p` / `sqy.q`), “Cấp: ”, “Điểm Thu Thập”, `"+" + n`, số và thanh EXP đếm dần theo `N`, nút “Đóng” | `sqmb.v` 0x1313b8c; `sqma.b` 0x12d0798; `com.f.sqa.a46` 0x24d9930; `sqpv.k` 0x18afc48; `sqlf.D` 0x1139a14; `sqdn.b` 0xa7bc20, `h` 0xaa00fc, `d` 0xa9ee34 |
| 6 | `ResultDialog.cs`: lúc vào trận lưu `sqdn.h = sqcc.P`, `i = sqcc.M` (cấp), `j = sqcc.N`, rồi hộp đếm từ các số này | `com.f.sqa.a46` 0x24d9520 / 0x24da818 / 0x24dac60 |
| 9 | mới `Runtime/UI/Screens/World/MapDrops.cs` (+ `Core/Map/DropSpec.cs`): hòm `itemchest` 25 × 18, 1 khung (`k` = 4 động tác đều khung 0), không chữ | `sqhf` jadx; `sqir.a71` 0xfa8160 |
| 10 | mới `Core/Map/GroundDrop.cs`: nhận `s2c/1182`/`1184` (`món, giây còn lại, x, y`), `a_(x, y − D)` (đáy hòm ở y), `u` = giây còn lại, `f = ±1` ngẫu nhiên | `sqir.a71` 0xfa53ec, `a73` 0xfae9e0 |
| 11 | `GroundDrop`: lên `b` = `sqjp.a(3)` = 4 rồi `b −= 1` (y −4, −3, −2, −1), rồi rơi `b += 1` trần 4 tới đất, 1 bước mỗi tick 40 ms | `sqhg.a4` 0xdb4b8c |
| 12 | `Runtime/UI/Screens/World/MapView.cs`: lớp đồ rơi vẽ sau NPC, trước quái và người chơi | `sqjl.a(sql,II,sqno)` 0xfffab4 |
| 13 | `GroundDrop`: đồng hồ giây từ lúc tạo; `giây ≥ u` → ẩn/hiện mỗi tick; `giây ≥ u + 1` → xoá, đóng hộp Nhặt của hòm đó, bỏ chọn | `sqhf.b_3` 0xdafd04, `sqcz.h13` 0xa0d854, `sqir.L25` 0xf529a8 |
| 14 | `MapDrops.cs`: hòm đang chọn thì vẽ `iconfocus` (18 × 13) neo 33 đáy-giữa ở `(A + C/2, B − 6)`, cả lúc nháy tắt | `sqhf.a_4` 0xdb0f2c |
| 15 | `MapDrops.cs` + hộp món: nút “Nhặt” (gửi `c2s/1188 uuid`) / “Bỏ qua” | `sqir.c81` 0xfca2d8; `sqnh.c46` 0x161a17c |
| 16 | `GroundDrop`: `s2c/1183` → xoá hòm ngay, không bay, không âm; đóng hộp nếu đang mở | `sqir.b72` 0xfa9edc |
| 20 | `Runtime/UI/Screens/World/MapEntities.cs:198` + `Core/Map/MapEntitySpec.cs:13-14`: vẽ `quest` (25 × 25) đáy-giữa `(A + C/2, B − 10)` khi NPC là đích bước nhiệm vụ **và** `o` đúng; `o` đảo mỗi 20 tick | `sqkv.a_13` 0x10b0258, `sqkv.e7` 0x10ac52c |
| 21 | `MapEntities.cs:198`: ảnh chọn ở `B − (e() ? 35 : 15)`, tính lại mỗi tick | `sqkv.h10` 0x10adb90 |
| 22 | `MapEntities.cs:186-192`: thêm vùng bấm 36 × 36 đáy-giữa ở `(g(), h())`, chỉ khi NPC đang chọn (`sqir.g` gọi `sqlp.H.c(x, y)`) | `sqkv.c11` 0x10ae228; `sqir.g` 0xfcf4a0 |
| 26 | mới `Runtime/UI/Screens/World/ChatBubble.cs` (bản đồ, mỗi người chơi), dùng lại cho trận (`Runtime/UI/Screens/Battle/BattleScreen.cs:121-125`, 03 #122) | `sqkq` jadx, `sqkn.a_8` 0x1087390, `sqch.a_3` 0x94ab60 |
| 27 | `ChatBubble.cs`: NinePatch `bubble_chat` / `_me` / `_clan` lề 10, đuôi `bubble_chat_tail` / `_me_tail` / `_clan_tail` | clinit `sqkn` 0x108a3a4, `com.mh.d.sqa.b3` 0x1bb5830 |
| 28 | `ChatBubble.cs` (trận): NinePatch `ui/chat_bubble.png`, đuôi `ui/chat_bubble_tail.png` | `com.d.sqk.b2` 0x2439204 |
| 29 | `ChatBubble.cs`: bản đồ rộng 200, xuống dòng ở `e − 16`; trận xuống dòng ở `e − 12` (`e` của trận còn mở); cao = dòng × cao dòng `sqey.I` + 12 | `sqkn.a7` 0x1085998, `sqch.a1` 0x948bbc |
| 30 | `ChatBubble.cs` (bản đồ): khung `(x − C/2, y − D)`, đuôi TOP\|HCENTER ở `(x, y − 3)`; chỗ đặt bóng trận còn mở | `sqkn.a_8` 0x1087390 |
| 31 | `ChatBubble.cs`: chữ đen, phông `sqey.I` (`regular16`), xong trả màu trắng | 0x1088cdc, 0x108a2d8 |
| 32 | `ChatBubble.cs`: bản đồ 65 tick, trận 100 tick, hết thì biến mất ngay | 0x1094c30, 0x94a81c, 0x1085020 |
| 33 | `ChatBubble.cs`: hàng đợi 5 câu, đầy thì bỏ câu cũ nhất | `sqkq.a1` 0x1092290 |
| 34 | `ChatBubble.cs`: của mình biến thể 1 (`_me`), người khác 0, người khác cùng nhóm 2 (`_clan`) | `sqlp.a38` 0x126cf6c, `sqlp.a_12` 0x123a410…0x123b8d0 |
| 36 | `Runtime/UI/Screens/Battle/FighterView.cs:33`: dựng thú khi `z.sqq.a(mã)`, chủ = `(x + w/2, y)` chỉ lúc đặt chỗ đứng | `sqeb.a_12` 0xb512cc, `z.sqc.a1` 0x2073668 |
| 37 | `FighterView.cs`: mỗi tick chạy `PetFollow` + `PetAnimator` với chủ đứng yên, không dò đất (`sqp` = null) | `sqeb.a_14` 0xb59458, `z.sqc.a2` 0x2074cbc |
| 38 | `FighterView.cs`: thú không theo cú lao (chủ không đổi khi lao) | `sqeb.a1` 0xb3f6d4 |
| 39 | `FighterView.cs`: hướng `g = (bên == 1)`, `d = 0`, tốc độ `sqjp.a(4)`, tầm 536870911 | `z.sqc` jadx :40; `sqeb` jadx :78 |
| 40 | `FighterView.cs`: vẽ thú sau bóng `m.b`, trước nhân vật | `sqeb.a_13` 0xb5276c, 0xb52908 |

**Tóm tắt sau bước 3: 41 dòng, 7 ✅, 27 ❌, 7 ❓** (4, 7, 8, 17, 18, 23, 35). Trong các dòng ❌ còn hai chỗ mở: rộng và chỗ đặt bóng
chat trận (#29, #30).

Cần quay video thêm: một trận thắng và một trận thua đánh quái, quay tới khi hộp “Thưởng”/“Điểm Phạt” hiện và đóng (#5, #6); chạm
ảnh “i” trên đầu NPC **đang chọn** (#22, đối chiếu với ghi chú P5).

## Sửa (bước 4, phần bản đồ)

Ngày 01/12, cây `integ-gameplay` (chưa commit). Phần trận (#5, #6, #28, #36–#40) làm sau khu 03. Đường dẫn tính từ `games/Assets/Games/`.
Tài liệu: [Đồ rơi trên bản đồ](../map-entities.md#đồ-rơi-trên-bản-đồ), [Bóng chat trên bản đồ](../map-players.md#bóng-chat-trên-bản-đồ).

1. **#9, #10, #11, #13, #14** `Core/Map/GroundDrop.cs` + `Core/Map/DropSpec.cs` (mới): đáy hòm ở y (`B = y − 18`), nảy
   −4, −3, −2, −1, 0 rồi +1, +2, +3, +4 (trần 4) như giả lập `hg.py`; giây ≥ `u` thì đảo hiện/ẩn mỗi tick, ≥ `u + 1` thì xoá; dấu chọn đáy-giữa
   `(A + C/2, B − 6)`, vẽ cả lúc nháy tắt.
2. **#12** `MapEntityLayer.DropRoot` (nút "Drops" giữa "Places" và "Mobs"); `Runtime/UI/Screens/World/MapView.Drops.cs` (mới) vẽ ảnh
   `itemchest` 25 × 18 và `iconfocus` (`Resources/MapExtraArt.asset`, `AttackArt`).
3. **#15, #16** chạm hòm chưa chọn thì chọn, chạm lần nữa mở hộp món "Nhặt" / "Bỏ qua" (`Hud/HudWindows.Pickup.cs` mới, `ItemInfo`
   nhận danh sách nút); "Nhặt" → `IMapEventSource.Pick` → hòm mất ngay, không âm; hòm hết hạn hay bị xoá thì đóng hộp đang mở cho nó.
4. 01 #87: `MapView.SwitchTarget` xoay người chơi → NPC → quái → đồ rơi (điểm của hòm là `(A, B)` như quái).
5. Bản offline: `Dev/MockMapEvents.cs` (mới) thả một hòm (món 415, 600 s) ở chỗ con quái sau mỗi trận (`WorldScreen.LeaveBattle`).
6. **#20, #21** đã có từ 01 (`NpcView.Tick`, `BubbleBottom`): kiểm lại, đúng 20/20 tick và B − 35 / B − 15. **#22** nút "SelectHit"
   36 × 36 đáy-giữa theo ảnh chọn, chỉ bật khi NPC đang chọn (`MapEntitySpec.Npc.SelectHit`).
7. **#26, #27, #29–#34** `Core/Chat/ChatBubble.cs` + `Core/Chat/ChatBubbleSpec.cs` (mới), `Runtime/UI/Screens/World/ChatBubbleView.cs`,
   `MapView.Chat.cs` (mới): NinePatch lề 10 theo biến thể (mình `_me`, cùng sứ quân `_clan`, còn lại thường), đuôi 20 × 12 ở (x, y − 3);
   rộng 200, xuống dòng ở 184, cao = dòng × 20 + 12; chữ đen ở (trái + 8, đỉnh + 6) căn giữa (giả lập `knd3b.py`: lệnh vẽ chữ
   `sqd.a(sql, chữ, 184, 408, 277, 1)` với khung (400, 271)); 65 tick, mất ngay, hàng đợi 5. Gửi chat trên bản đồ (`WorldHud.ChatSent`)
   hiện bóng của mình; người chơi giả nói qua `IMapEventSource.Chat`.

Không làm / còn mở:

- **#35 điểm neo** vẫn ❓: Unity tạm neo ở giữa khung hình, trên dòng tên (trên hàng sứ quân nếu có). Chưa chứng minh.
- **#17 chạm đất, trôi ngang** vẫn ❓: Unity dừng hòm khi đáy qua đỉnh ô đất ở cột giữa, không trôi.
- **Cỡ `iconfocus`** checklist ghi 18 × 13 (bảng ảnh `sqh`), nhưng ảnh trên máy đo ≈ 31 × 21 cho cùng ảnh trên quái
  (`AttackViewSpec.FocusSize` 32,5 × 23,5). Unity dùng cùng cỡ với quái; cần ảnh một hòm thật để chốt (cả cỡ vẽ `itemchest`).
- #18 (chữ báo `s2c/1256`), #23 (chạm thân NPC): ❓ như cũ.

Kiểm: EditMode 411/411 (thêm `Tests/EditMode/MapDropsFix08Tests.cs`: nảy, chạm đất, nháy và hết hạn, dấu chọn, bố cục bóng, 65 tick và
hàng đợi, biến thể). Kịch bản mock `fix07:drop:`, `fix07:pickup:`, `fix07:chat:` trong `Editor/UiMock.MapSpawn.cs`.

## Sửa (bước 4, phần trận)

Ngày 01/12, cây `integ-gameplay` (chưa commit). Đường dẫn tính từ `games/Assets/Games/`. Giả lập và trace ở scratchpad `fix08b/` (`emu/`, `jni/`).
Tài liệu: [Hộp kết quả sau trận](../battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn), [Thú cưng trong trận](../battle-fighters.md#thú-cưng-trong-trận-commhzsqc).

1. **#5, #6 hộp `sqdn`** `Core/Battle/Rules/BattleResult.cs` + `Core/Battle/Rules/BattleResultSpec.cs` (mới), `Runtime/UI/Screens/Battle/ResultDialogView.cs`
   (mới). Bố cục từ hàm dựng Java + giả lập `sqdn.b` 0xa7bc20 (hộp 242 × 269 ở (413, 115) trên 1068 × 500, khung `panel_plain` lề 20 rộng
   thêm 15 mỗi bên, ba thanh HP / EXP / hạt đậu `x1/hud_bar_*`, vạch 26 đoạn `sqds.a`, "Điểm Thu Thập", dòng hạt đậu và EXP, "Thưởng" /
   "Điểm Phạt", dòng thưởng, dấu `9213`/`9214` động tác 0 đáy-phải). Đếm `sqeh` (chờ 25 tick, dịu 25 tick, "+N" giảm về 0, thanh chạy lên),
   lên cấp `sqdn.a(J)`, quấn thanh 3 `sqdn.b(J)`, lấp lánh `sqdd` (máy trạng thái đủ, kể cả gọi lại sau khi dừng). Ánh xạ gói `sqnc.a48`:
   `k = won ? exp − thưởng : 0`, `R` = i32 thứ 2, `S` = i32 thứ 3.
2. Khi nào hiện: `sqlf.D()` khi `sqmb.g != 9`, sau khi về bản đồ. `MoveResult.Reward` (Core), `BattleController.Reward`, `BattleScreen.OnLeft`
   mở hộp trên màn đang hiện sau `Finished` (không sửa `WorldScreen`). Nút "Đóng" 140 × 42 giữa đáy cách 20 (`com.g.t.sqag.layout`), bấm thì
   đóng hộp (`sqlf.d(x, 113)`); không có nút trong hộp, không tự đóng.
   Sửa 02/12 (nhánh `fix-reward`, [checklist 13](13-battle-screen-audit.md#hộp-thưởng-rea-hai-bên-0212-nhánh-fix-reward)): nút "Đóng" là nút
   lệnh của HUD (`HudActionButton`, có ảnh bấm), `WorldScreen.ShowResult` mở hộp dưới lớp HUD; đóng thì trả nút và xoá phím; số "+N" theo
   `sqdn.d` (0 là "   0").
3. Bản offline: `Dev/OfflineReward.cs` (mới; số trận run4) và `OfflineBattle.Finish` gắn `Reward`. `Resources/BattleArt.asset` thêm tấm 9213, 9214.
4. **#36–#40 thú trong trận** `Core/Pet/BattlePet.cs` (mới), `FighterView` (nút "Pet" giữa "Shadow" và "Body"). Giả lập `z.sqc.a(II)`,
   `z.sqc.a()` với `sqi` thật và `sqp` = null: thú đi sau lưng 48 (chủ có cánh 96), thú bay 75 (108) và cao 20; đứng yên, động tác 0, yên,
   đứngĐất = không bay; hướng = bên 1. Dùng lại `PetView`, `Pet`, `PetFollow.Distance`, `PetAnimator` của bản đồ (không sửa file bản đồ).
   Không dùng `PetFollow.Step` vì với bản đồ null nó coi chủ trên không, khác binary.

Kiểm: EditMode 435/435 (thêm `Tests/EditMode/BattleResultFix08Tests.cs`, 13 test: bảng `sqeh`, ánh xạ `a48`, bố cục, bề rộng thanh và chữ,
đếm dần, lên cấp, quấn thanh, lấp lánh, điều kiện hiện, chỗ đặt / hướng / không theo cú lao của thú). Mock `fix08b:win:<tick>`,
`fix08b:lose:<tick>`, `fix08b:up:<tick>`, `fix08b:pet:<mã>`, `fix08b:pet-wing:<mã>` (`Editor/UiMock.ResultBox.cs`; một dòng chuyển trong `UiMock.cs`).

Kiểm lại bóng chat trận (không sửa, chờ phân xử), giả lập 01/12 (`fix08b/emu/chd.py`, `y35.py`, `cha.py`, `kb2.py`):

- **Ảnh**: `sqch.a_3` gọi `sqkn.a(sql, 0, x, y, w, h)`; khi `sqkn.i[0]` (`bubble_chat`) có NinePatch thì vẽ nó và trả đúng; chỉ khi trả sai mới
  vẽ `sqk.aI`. Gọi hàm tĩnh của `sqkn` luôn chạy clinit nạp `bubble_chat`, nên ảnh thường là `bubble_chat` lề 10 (khu 03 đúng; #28 chỉ là nhánh
  dự phòng). Thêm: `sqk.aI` = NinePatch(`ui/chat_bubble.png`, 6, 6, 4, 5); nhánh dự phòng đặt đuôi `sqk.aJ` ở `(A + 50, B − 1)`.
- **Rộng**: `sqmx.y35` dựng `sqch(i.x, i.y, (h.x + h.w − i.x)/2, 20)`; với hộp (232, …, 84) và (860, …, 84) ra 356, không phải 200 (khu 03 đúng).
- **Hàng đợi**: `sqch.a(chữ, bên)` → `a(chữ, bên, 100, 20)` ghi đè `a = 100`, `c = bên`, gói chữ ở `e − 12`; không có danh sách (khu 03 đúng;
  hàng đợi 5 câu chỉ ở `sqkq` bản đồ).
- **Chỗ đặt**: khung `(max(4, min(W − C − 4, A − C/2)), B − D)`, đuôi `(A + 56, B)` bên 0 / `(A − 64, B)` bên khác, đúng công thức của khu 03
  trong battle-ui.md.

Còn mở: xem "Còn mở (hộp kết quả)" trong battle-ui.md (`sqey.c.a()` của lấp lánh cấp, độ dày vạch, âm lên cấp, ô `won` trong `w69`, nhịp tick
của bộ quản lý hộp). Chưa so ảnh máy (không dùng điện thoại).


<a id="rea-tĩnh-0312"></a>

## REA tĩnh 03/12

Đọc tiếp các mục ❓ không cần game chạy. Bằng chứng ở `captures/evidence-static-rea/sr-map/` (`emu/`, `jni/out/`). Đường dẫn remake tính
từ `games/Assets/Games/`.

| # | Kết quả | Bằng chứng |
|---|---|---|
| 7, 18 | ❓ Bộ hiện `s2c/1256` chưa tìm ra. Đã thử: hằng 1256 chỉ có trong `com.mh.sqih.b()` 0xe64c98 (dựng một mảng mã gói bằng `SetIntArrayRegion`, không phải bộ phân loại) và `com.tlgdx.twelvelord.sqaa.b()` (bảng đổi mã); bảng nhảy `u16` ở 0x5c86c4 của `sqpv.c(sqm)` 0x1804f88 (`cmp w8, 0x507` 0x1805ac8) là nhãn của mã đã làm phẳng, không phải mã gói (mục 1257 trỏ 0x18072b4, chỉ là đoạn kiểm ngoại lệ). Cách hiện đã đo được ([14-npc G1](../events/14-npc.md#mã-quà-tặng): dải thông báo giữa màn); ghép lớp hiện cần Frida (measure-todo GD9) | `jni/out/pv_c_1256.s` |
| 8 | ✅ `sqmb.v` 0x1313794 chỉ ghi `sqlf.l = (sqmb.g != 9)` (0x1313b8c), gửi xin bản đồ (`a(String, sqgg)` 0x1314524) và `x()`; không mở hộp chờ `sqjk`, không có lệnh màu/mờ. `sqiq.e` 0xeb0e38 đổi cảnh trong một lần gọi (07 #15). Không có màn nạp; remake dựng lại ngay | `jni/out/sqmb_v.short` |
| 17 | ❌ → đã sửa: dốc, bật tường hai lần ở pha lên, không sàn đáy (verify-07-08-09 “Cần sửa” 3, vòng 2, vòng 3); [verify4](verify4-07-08-09.md) #2 PASS (227 ca native trùng) | như verify4 |
| 23 | ❌ → đã sửa. Giả lập `sqir.g(II)` 0xfcd998 với một `sqkv` (bản ghi loại 2) chứa điểm chạm: NPC chưa chọn → `sqlp.a(Object)`: `H` = NPC, bỏ người chơi `G`, quái `I`, đồ rơi `J` đang chọn, `K` = 1, `L` = tên, rồi `sqlp.b(Object)`; **không mở hộp thoại**. NPC đã chọn → thử ảnh "i" `H.c(x, y)` trước, rồi chạm thân đi `sqir.G()` (đường phím hành động, có xét `|dx|`, `|dy|` tới nhân vật rồi `sqir.R()`). Remake trước đây chạm thân là nói chuyện ngay. Sửa: `MapEntityLayer.TapBody` (chưa chọn thì chỉ chọn, đã chọn thì `Talk`); chọn đi qua sự kiện `NpcSelected` tới `MapView.SelectNpc` (một chỗ giữ mục tiêu như `SelectDrop`): `TargetNpc` = NPC, bỏ `TargetPlayer`, `Target` (quái), `TargetDrop`, bỏ chọn NPC trước, `_manualTarget` = true, tên trên HUD theo NPC. Ngưỡng khoảng cách trong `sqir.G()` chưa đọc, remake vẫn nói chuyện không xét khoảng cách. Test `MapServerTests.First_tap_on_an_npc_body_only_selects_it_the_second_talks`, `…Npc_body_tap_selects_through_the_map_target_and_clears_others` (NPC khác, đang nhắm quái/đồ rơi, đổi mục tiêu, phím bỏ chọn). 08/12: chạm thân trúng theo hộp bản ghi trong `MapView.TapAt`, xem [chạm bản đồ](../player-menu-ui.md#chạm-bản-đồ) | `emu/npc_tap.py`, `emu/npc_tap.out` |
| 35 | ❌ → đã sửa: neo = giữa khung, đỉnh khung (`sqlp.a_(sql, II)` 0x1237ff4 → `v.a(sql, x + C/2, y)` 0x123bf58), y đỉnh khung = chân − 71 (A5); [verify4](verify4-07-08-09.md) #1 PASS | như verify4 |
