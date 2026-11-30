# Màn trận đấu của game gốc (1.1.2, vc9)

Tài liệu để dựng màn trận bên Unity (`games/`). Nguồn duy nhất là binary 1.1.2: jadx (`captures/apk-1.1.2-vc9/jadx`, các lớp
jadx bỏ dở thì dịch lại bằng `jadx --show-bad-code --single-class`), mã arm64 trong `libgdx-flashds.so` đọc bằng
`.claude/skills/mock-ui/scripts/native.py`, `jni/trace.sh` (dò lời gọi JNI của một hàm) và `jni/strref.py` (bảng chuỗi của lớp).
Ảnh và video trận chỉ dùng để đối chiếu; trong `captures/` chưa có ảnh trận nào của bản 1.1.2. Không bật trận nào trên máy (tài
khoản trên máy đang bị khoá EXP), nên mọi giá trị dưới đây là đọc tĩnh, chưa có lần đọc Frida nào trong trận.

Nhãn: **[bin-Java]** hằng hoặc mã Java còn nguyên; **[bin-native]** đọc từ mã arm64 (địa chỉ kèm theo); **[gói]** theo tài liệu
gói tin `docs/app/events/`. Tên ảnh lấy từ bảng ảnh `com.mh.q.sqh` (`captures/cc1-2026-11-29/sqh-images.txt`, trường = tên:rộng×cao
ở cỡ gốc; bản CDN gấp đôi). Giá trị chưa đọc được nằm ở mục **Còn mở**, không đoán.

Ba phần: **Luồng trận** và **Bố cục màn trận** (phần này), **Hoạt ảnh bàn cờ** (tráo, ăn, rơi, dây chuyền, hiệu ứng viên và kỹ
năng) là mục `## Hoạt ảnh bàn cờ` trong cùng file, do phần việc khác điền.

## Luồng trận

### Bản đồ lớp

| Lớp (1.1.2) | Vai trò | Căn cứ |
|---|---|---|
| `com.mh.sqmb` (extends `sqim`) | Màn trận, tên trong log là **PlayingTabView**. Giữ hai đội tĩnh `sqcc[] a, b`, mảng byte `c, d, e`, cờ `byte f, g`, `int p` | Hàm dựng Java: log `"Start init PlayingTabView"`, `"Finish init PlayingTabView"`; bảng chuỗi: `"huy PlayingChess"`, `"[PlayingChess]====destroyall==== prepareData = "` (`B24` 0x13163c8), `"Finish PlayingTabView.loadGame()"`, `"Túi đồ"`, `"Thoát"`, `"Đầu hàng"`, `"Chat nhanh"`, `"Tuyệt Chiêu"` [bin-Java, bin-native] |
| `com.mh.sqmx` | Phần vẽ trận: bàn cờ, hai bên, chữ nổi, banner thắng/thua. Hàm dựng nạp `text_lose.png`, `text_win.png` | jadx `sqmx(sqjr)`; trường `sqeu[][] R` (ô cờ), `sqlm T` (nền), `sqll d` (hai bên), `sqdg f = new sqdg(30, 30, 30, 10)`, `com.g.e.sqv h`, `com.g.e.sqm i`, `int m = 42` [bin-Java] |
| `com.mh.sqnc` (trừu tượng) → `com.mh.sqma` | Bộ điều khiển trận (SQControllerManager): nhận nước, kỹ năng, vật phẩm, huỷ trận, đổi trạng thái, đối chiếu CRC. `sqma` là lớp dùng khi đánh, log `"[playingController]=====Fighting====="` | Chuỗi của `sqnc`: `changeState(` (`d9` 0x14c4cf0), `checkSumToSyncDataWithServer()` (`a4`), `processSwapChess()` (`c62`), `receive cancel game` (`a50`), `process use item` (`d60`), `xu ly skill` (`a46`), `receive opponent swap node`, `receive skill affect` [bin-native] |
| `com.mh.sqjr` | Dữ liệu trận: `sqce[2][]` hai đội, bàn `sqkt[][]`, `int i` (thời gian) | jadx [bin-Java] |
| `com.mh.sqll` | Hai bên (người chơi, quái): hình, tên, các thanh | jadx `--show-bad-code` hàm dựng, xem [Hai bên](#hai-bên-chân-dung-tên-thanh) [bin-Java] |
| `com.mh.o.sqa` | Vẽ khung thông tin một bên (bảng, huy hiệu cấp, thanh ngang) | `special_clinit` và `a1` (0x1c8c2b8), `a6` (0x1c95f9c) [bin-native] |
| `com.mh.sqbl` | Lưới 8×8, 336×336 | Hàm dựng Java: `C = 336; D = 336`, `sqck[8][8]` [bin-Java] |
| `com.mh.sqlm` | Nền trận và tấm nền bàn cờ | `a2` 0x1208b88, `a4` 0x120d6a4 [bin-native] |
| `com.mh.o.sqd` + `com.mh.o.sqe` | Biển báo lượt (Lượt của bạn / Lượt của đối thủ / Còn N lượt / Hết nước đi! / Đang đợi đối thủ!) | Chuỗi trong bảng của `o.sqe`; `o.sqe.a2` 0x1cb19d8 chọn ảnh theo trạng thái [bin-native] |
| `com.mh.sqcz` | Đồng hồ đếm ngược (đĩa `mb_clock_plate` + số) | `a10` 0xa06a4c, xem [Đồng hồ lượt](#đồng-hồ-lượt) [bin-native] |
| `com.mh.sqdg` | Vòng 9 chấm quanh tâm (30×30, bán kính 15), hiệu ứng 9212 | Hàm dựng Java [bin-Java] |
| `com.mh.sqdt` (extends `sqfa`) | Banner thắng/thua | Hàm dựng Java; `sqmx.g(int)` 0x144465c gọi `sqdt.a(text_win | text_lose)` [bin-Java, bin-native] |
| `com.g.t.sqad` (scene2d `WidgetGroup`) + `sqae` (InputListener) + `sqaf` (Runnable) | Thanh nút trong trận: Kỹ năng, Túi đồ, Đầu hàng, Tự chơi, Chat, Cài đặt | `special_clinit` 0x36931b4, `a10` 0x368f1c0, `a6` 0x368b794, `a7` 0x368c844 [bin-native] |
| `com.g.t.sqdk` | Bảng chữ và mã nút của thanh nút: `"Kỹ năng"`, `"Túi đồ"`, `"Thoát"`, `"Đầu hàng"`, `"Tự chơi"`, mã 3000/3001/3002 | jadx, bảng chuỗi [bin-Java] |
| `com.g.e.sqv` (Dialog) | Hộp **Kỹ năng** trong trận | bảng chuỗi `"Kỹ năng"`, `btn-close`, `draw-bg-dlg-white`, `draw-title-bg` [bin-native] |
| `com.g.e.sqm` (Dialog) | Hộp **Túi đồ** trong trận | bảng chuỗi `"Túi đồ"`, cùng bộ nền [bin-native] |
| `com.mh.sqgp` | Kho hình của trận (viên `chess_piece_0..8`, `chess_crystal`, mũi tên chọn…) | jadx hàm dựng [bin-Java]; chi tiết ở phần Hoạt ảnh bàn cờ |
| `com.mh.sqfp` | Bảng tên âm thanh `sfx_<tên>_NN.wav` | bảng chuỗi: `atk_vs` (chỉ số 50), `board_turn` (40), `board_swap` (41), `atk_revive` (49)… [bin-native] |
| `com.mh.sqir` | Cảnh bản đồ; log `fightingMonster`, `fightering monster err` | bảng chuỗi [bin-native] |
| `com.g.e.sqgn` + `com.g.h.sqah` | Cài đặt, mục **TRẬN ĐẤU**: Bảng ghép, Nhân vật, Chữ thông báo | jadx `sqah` [bin-Java] |

Lớp 1.0.3 cũ trong `events/05-battle.md` (`sqlm`, `sqkq`, `sqjm`, `sqhz`) đã đổi tên ở 1.1.2; bảng trên là tên 1.1.2.

### Từ cú đánh trên bản đồ tới bàn cờ

1. **Thách đấu.** Quái thường: `c2s/15` (`mobId`, cờ 1 khi bấm nút tấn công); boss: `c2s/1178`
   ([05-battle#c2s-15](events/05-battle.md#c2s-15), [#c2s-1178](events/05-battle.md#c2s-1178)). Server trả `s2c/22` sau khoảng
   2,5 s [gói].
2. **Mở trận.** `s2c/22` mang hai khối nhân vật, uuid trận, bàn 64 ô, số giây mỗi lượt (30)
   ([#s2c-22](events/05-battle.md#s2c-22)). Hàm `sqmb.a(sqcc, sqcc, byte[], byte[], byte[], byte, byte)` (`a20` 0x1311ae8) là
   chỗ nhận đúng dạng dữ liệu này (hai bên, ba mảng byte, hai byte) [bin-native: chữ ký]; việc gán từng trường gói vào tham số
   chưa đọc. Hàm dựng `sqmb(int, sqiq, sqlf)` dựng màn (`A()`), gắn bộ điều khiển `sqnc` vào `sqiq` [bin-Java].
3. **Vào trận.** Client gửi `c2s/18` (uuid) 1,1–1,6 s sau `s2c/22`, server trả `s2c/18` (`timed`: 0 theo lượt, quái đi trước; 1
   khi cờ thách đấu là 1, mình đi trước) ([#c2s-18](events/05-battle.md#c2s-18)) [gói].
4. **Câu thoại mở màn.** Hàm dựng `sqnc`: nếu bên 1 (đối thủ) là quái (`sqjr.a(1, 0).b()`), gọi
   `sqmx.a(chuỗi ngẫu nhiên, 50)` với một câu trong `{"Ngươi còn quá yếu!!", "Hừ, ngươi to gan lắm!", "Ngươi chưa đủ sức!",
   "Ta sẽ hạ ngươi trong vòng 3 bước", "Thích thì chiều!"}`. Bộ câu thứ hai `{"Xem đây!!!", "Tiếp chiêu!!!", "Đỡ nè!!!"}` cũng
   nằm trong `sqnc.ae`, và `sqmx.W` có `{"Đại hiệp tha mạng!!", "Em vô tội T.T", "Hey! Có gì từ từ nói...", "Eck eck...Sợ
   quá!!"}` [bin-Java]. Lúc nào dùng hai bộ sau: Còn mở.
5. **Màn "VS".** Không tìm thấy ảnh, lớp hay chuỗi nào cho một màn VS trong 1.1.2: bảng ảnh `sqh` không có ảnh `vs`, vùng chuỗi
   không có chuỗi VS ngoài tên âm thanh `atk_vs` (`assets/audio/sfx/sfx_atk_vs_01.wav`, `sqfp` chỉ số 50). Ghi chú "màn VS" trong
   `events/05-battle.md` và `06-map-mobs.md` là quan sát cũ, chưa có nguồn code. Xem Còn mở.

### Trong trận

- **Lượt.** `s2c/24` (`playerTurn` 1/0) với trận theo lượt; trận tính giờ không có `s2c/24`
  ([#s2c-24](events/05-battle.md#s2c-24), [#trận-tính-giờ](events/05-battle.md#trận-tính-giờ)) [gói]. Mỗi lần đổi lượt
  `sqmx` phát âm `board_turn` (chuỗi trong bảng `sqmx`) [bin-native].
- **Biển báo lượt** (`com.mh.o.sqd` giữ trạng thái 0–6, `o.sqe` vẽ). Ảnh chọn trong `o.sqe.a2` (0x1cb19d8) theo `sqd.b()`, bảng
  nhảy 5 mục ở 0x5c9264 [bin-native]:

  | `sqd.b()` | Ảnh | Chữ cùng nghĩa trong bảng `o.sqe` |
  |---:|---|---|
  | 1 | `turn_mine` 260×57 | "Lượt của bạn" |
  | 2 | `turn_theirs` 341×66 | "Lượt của đối thủ" |
  | 3 | không ảnh (trả null); `o.sqe.a4`/`a5` ghép `txt_con_gold` 84×50 / `txt_con_red`, số từ `mb_numbers` 286×196, `txt_luot_gold` 91×55 / `txt_luot_red` | "Còn ", " lượt" |
  | 4 | `txt_no_move` 193×44 | "Hết nước đi!" |
  | 5 | `txt_waiting` 305×55 | "Đang đợi đối thủ!" |
  | 0, 6 | không ảnh | |

  Hằng của `o.sqd` [bin-Java]: `h = 30`, `i = 12.0f`, `j = 6`, `k = 6`, `l = 30`, `m = 40`, `n = 20`, `p = 52.0f`,
  `q = 1.638f`, `r = 48.5f`, `s = 44.25f`, `t = 27.0f`, `u = 8.6f`, `v = 84`, `w = 50` (= cỡ `txt_con_*`), `x = 91`, `y = 55`
  (= cỡ `txt_luot_*`), riêng: `z = 240.0f`, `A = 960.0f`, `B = 1200.0f`, `C = 1.4f`, `D = 1.3f`. `o.sqd.a(String)` (0x1caa0c8)
  dựng bảng toạ độ glyph cho chuỗi "Còn N lượt" từ các hằng `1.638`, `8.6`, `91`. Hằng của `o.sqe`: `0.45f`, `1.6f`, `1.5f`,
  `0.09f`, `2`; chữ vẽ bằng `azukibd24` (`o.sqe.a1` 0x1cac800). Ý nghĩa từng hằng (thời gian hiện, phóng to): Còn mở.
- **Đồng hồ lượt**: xem [Đồng hồ lượt](#đồng-hồ-lượt). Thời gian lượt 30 s đến từ byte cuối `s2c/22` [gói]; `sqmx.f = new
  sqdg(30, 30, 30, 10)` [bin-Java].
- **Nước đi và kỹ năng**: `c2s/19`, `c2s/14`, `c2s/20`, kết quả `s2c/19`, `s2c/20`, `s2c/21` (trận tính giờ)
  ([05-battle](events/05-battle.md)) [gói]. `sqnc.a3` (0x14a9670, "convert attr buffer to attr player owner") áp danh sách đơn vị
  của kết quả: gọi `sqll.a(int, int, int, String, int)` (cập nhật thanh), `sqmx.a(String, int, int, boolean)` (chữ nổi trên
  người), và hiện chữ `"Hồi sinh"` [bin-native].
- **Tự chơi.** Nút `battle_manual` 52×52 với chữ `"Tự chơi"` (`azukibd16`, `WHITE`) do `sqad.a10` vẽ. Bảng chuỗi `sqad` còn có
  `"Bạn tự đánh tiếp trận này."` và `"Chưa tới lượt của bạn."` [bin-native]. Gói tự đánh: client từng tự gửi `c2s/19` ~19 s sau
  khi tới lượt ([#c2s-19](events/05-battle.md#c2s-19)); quan hệ giữa nút và hành vi đó: Còn mở.
- **Kỹ năng / Túi đồ.** Nút mở `com.g.e.sqv` ("Kỹ năng") và `com.g.e.sqm` ("Túi đồ"), cả hai là `Dialog` modal, không kéo được
  (`setModal(true); setMovable(false)` trong hàm dựng `sqv`) [bin-Java]. `sqmx.a81` (0x1496d00) có chuỗi
  `"Kiểu quyết đấu: Không chơi Tuyệt Chiêu"`, `"Dùng"`, `"Đóng"` [bin-native].
- **Lỗi mạng và chặn**: `"Lỗi! do mạng quá chậm..."` (`sqnc.a44`), `"Đang đánh quái, đợi tí!"`,
  `"Bạn không đủ Xu để tham gia trận đánh này!"` (bảng `sqnc`), `"Không vào được trận, đã dừng tự động"` (`com.mh.a.sqb`, Tự
  động trên bản đồ) [bin-native].

### Hết trận

- **Thắng/thua.** `s2c/19` (hoặc `s2c/20`) với `end = 1` mang `won`, EXP, tiền và bảng mốc EXP; server gửi thêm `s2c/10`,
  `s2c/36`, `s2c/1214` ([#battle-end](events/05-battle.md#battle-end)) [gói].
- **Banner.** `sqmx.g(int)` (0x144465c) lấy `sqmx.k` (`text_win.png`) hoặc `sqmx.j` (`text_lose.png`) rồi gọi
  `sqdt.a(texture)` [bin-native]. `sqdt.a` (0xafa964) gọi `sqfa.a(texture, 3)`, bật hiện (`F = true`) và đặt `o = 45`
  (0x2d, 0xafb1a4) [bin-native]. Dãy khung của `sqdt` (hàm dựng Java): `m = {{0, 0, 0, 2, 1, 2}, {2}}`, `E = 3`. Ảnh nằm trong APK
  (`assets/text_win.dat`, `assets/text_lose.dat`, đã mã hoá). Vị trí banner: Còn mở.
- **Phần thưởng.** Không tìm thấy bảng phần thưởng riêng của trận. Đã tìm: chuỗi `"Bạn nhận được: "` thuộc `com.mh.sqmm` (hộp
  "Đã hoàn thành nhiệm vụ") và `com.mh.sqlf` (menu); `"Bạn vừa nhận được "` thuộc `com.g.f.sqc`. `sqmx` có chuỗi `"+"`, `"-"` và
  vẽ số bằng 6 font màu (`a63`), nên EXP/xu có thể hiện như chữ nổi, nhưng chưa đọc được chỗ gọi với EXP/xu: Còn mở.
- **Thoát / Đầu hàng.** `sqnc.a38` (0x150f9fc) mở hộp `"Chú ý"` / `"Bạn muốn thoát khỏi trận đấu"` / `"Có"` / `"Không"`
  [bin-native]. Đồng ý thì game gửi `c2s/11` + `c2s/40` cùng lúc ([#c2s-40](events/05-battle.md#c2s-40)) [gói]. Nút ghi
  `"Đầu hàng"` hay `"Thoát"` (cả hai trong `sqdk`): điều kiện Còn mở.
- **Huỷ trận.** `"Trận đấu bị huỷ."` khi nhận lệnh huỷ (`sqnc.a50`, log `receive cancel game`) [bin-native].
- **Về bản đồ.** `sqmb.B24` huỷ màn (`"[PlayingChess]====destroyall===="`). Game chờ 2,4–4,7 s sau `s2c/19` end=1 rồi gửi
  `c2s/11` (map, khu, số thứ tự), `s2c/11` về, rồi `c2s/43` ([#sau-trận](events/05-battle.md#sau-trận)) [gói].

### Gói theo từng bước

| Bước | Gói | Tài liệu |
|---|---|---|
| Thách đấu | `c2s/15` / `c2s/1178` | [05#c2s-15](events/05-battle.md#c2s-15) |
| Mở trận | `s2c/22` | [05#s2c-22](events/05-battle.md#s2c-22) |
| Vào trận | `c2s/18` → `s2c/18` | [05#c2s-18](events/05-battle.md#c2s-18) |
| Lượt | `s2c/24` | [05#s2c-24](events/05-battle.md#s2c-24) |
| Nước mình / quái | `c2s/19`, `c2s/14` → `s2c/19`, `s2c/20`, `s2c/21` | [05#c2s-19](events/05-battle.md#c2s-19), [#s2c-20](events/05-battle.md#s2c-20) |
| Kỹ năng | `c2s/20` | [05#c2s-20](events/05-battle.md#c2s-20) |
| Bình trong trận | `c2s/44` | [12#c2s-44](events/12-skills-items.md#c2s-44) |
| Hết trận | `s2c/19` end=1, `s2c/10`, `s2c/36`, `s2c/1214` | [05#battle-end](events/05-battle.md#battle-end) |
| Đầu hàng | `c2s/11` + `c2s/40` | [05#c2s-40](events/05-battle.md#c2s-40) |
| Về bản đồ | `c2s/11` → `s2c/11` → `c2s/43` | [05#sau-trận](events/05-battle.md#sau-trận) |

## Bố cục màn trận

Đơn vị: số nguyên `sql`/`sqfk` là toạ độ kiểu J2ME (y xuống); số của `com.g.t.sqad` là stage scene2d (y lên, cao 500).

### Nền

- `sqlm.a2` (0x1208b88) nạp cả `bkplay` 1074×600 và `bkplay_arena` 1074×600; `sqlm.a4` (0x120d6a4) dùng `bkplay_v` 512×512 và
  `bkplay_arena_v` 512×512 (màn dọc) cùng tấm nền bàn `mb_panel_fill` 96×96, `mb_panel_top_end` 56×25 (`mb_panel_top_mid` 4×25 có
  trong bảng ảnh) [bin-native]. Chọn bản thường hay `arena` theo một byte tĩnh `j` (0x1209b6c); không có mã bản đồ nào trong hàm,
  nên nền **không** theo bản đồ [bin-native]. Byte `j` thuộc lớp nào: Còn mở.
- `sqlm` có hằng `d = 0.76f` (`com.mh.sqlm`, dùng trong `a4`) [bin-Java, bin-native].

### Bàn cờ

- Lưới `sqbl`: 8×8 ô, khung 336×336 [bin-Java], tức 42 mỗi ô; `sqmx.m = 42` và `o.sqb.O = 42` [bin-Java].
- Viền ô: `mb_board_frame`, `mb_board_frame_red`, `mb_board_frame_flash` (52×52) nạp trong `special_clinit` của `sqmx`;
  `mb_board_frame_red_flash` cũng có trong bảng ảnh [bin-native]. `o.sqd.p = 52.0f`, `o.sqb.P = 52` [bin-Java].
- Hàm hình học của `com.mh.o.sqb` [bin-native, đọc từ disassembly]: `a(a, b) = 207 − (a + b)` (0x1c9d0fc); `b(a, b) = a + b + 14`
  (0x1c9e558); `c(x) = x − 221` (0x1c9e4dc); `c(a, b) = (a − 8·b) / 2` (0x1c9f1a0), cũng là `f(a, b)` (0x1c9fac0);
  `g(a, b) = a − 8·b − 110` (0x1c9fb4c); `g(x) = x / 42.0` (0x1c9ec64); `h(x) = x − 2 − 39.5` (0x1c9f4a4); `i(x) = (8·x − 360) / 2`
  (0x1c9f538); `j(x) = 8·x + 6` (0x1c9fbd0); `a() = 6`; `l(x) = x − 213`; `m(x) = x − 96`; `n(x) = o(x) = x − 110`;
  `p(x) = x − 134`; `q(x) = x − 3`. Các dạng `(W − 8·ô)/2` và `W − 8·ô − 110` là bàn 8 ô căn giữa hoặc cách mép phải 110; tham số
  thật (W là gì, ô bao nhiêu) phải đọc ở chỗ gọi: Còn mở.
- Cỡ bàn theo cài đặt: `com.g.h.sqah` có 3 thanh trượt `sqeu(50, sqmx.f(), …)` "Bảng ghép", `sqeu(50, 200, …)` "Nhân vật",
  `sqeu(25, 100, …)` "Chữ thông báo", nút "Mặc định" 140×36 [bin-Java]. Lưu theo khoá `match_board_land/port`,
  `match_fighter_land/port`, `match_text_land/port` (`com.mh.sqlr`) [bin-Java]. Mức tối đa của "Bảng ghép" do `sqmx.f()` tính lúc
  chạy (0x13e5550, từ hai hàm tĩnh khác) [bin-native].

### Hai bên (chân dung, tên, thanh)

- `sqll` dựng chỗ đứng 6 người (3 mỗi đội), x = `0, −30, −50` (bên trái) và `370, 400, 410` (bên phải), y = `sqll.o()`; đội có
  2 hoặc 3 người thì lệch y ±5 [bin-Java]. `sqll.o()` (0x11baf08) trả **350** hoặc **395** tùy một hàm tĩnh boolean
  [bin-native].
- Thanh của mỗi bên (`sqoy` là thanh có hoạt ảnh) [bin-Java]: `new sqoy(177, …)` cho thanh thứ nhất (`o.sqb.v = 177`), và
  `new sqoy(179, …)` cho ba thanh còn lại; thanh thời gian `new sqoy(179, sqjr.i)` chỉ tạo khi `sqmb.g != 1`, kèm đồng hồ `sqcz`.
- **Khung ngang** (`o.sqa.a1` 0x1c8c2b8) [bin-native]: bảng `bhud_panel_tall` 178×60 kéo giãn (9 mảnh `sql`) thành **207×52**
  hoặc **207×60** (`a(sql, x, y, 0xcf, 0x34|0x3c)`), máng `hud_bar_trough` 156×18 kéo thành **183×18**; tâm lật hình là
  `103.5` (= 207/2) qua `Matrix4.translate/scale/translate`. Thanh ngang: `bhud_mp_trough` 183×14 + `bhud_mp_fill` 179×10,
  `bhud_time_trough` + `bhud_time_fill`, `bhud_power_trough` + `bhud_power_fill` (cùng cỡ). Thanh máu: mảng `o.sqa.f` =
  {`sql` gốc, `bhud_hp_fill_bonus1..4` 150×12} (`special_clinit` 0x1c9916c). `o.sqa` còn giữ `hud_panel` 178×52 (`sql c`).
  `o.sqb.a = 207`, `r = 183`, `B = 179`, `A = 14`, `C = 10`, `s = 18` khớp các cỡ này [bin-Java].
- **Khung dọc** (màn dọc, `sqll.a28` 0x11df098): `bhud_mp_trough_v` 10×422 + `bhud_mp_fill_v` 6×418, `bhud_time_trough_v` +
  `bhud_time_fill_v`, `bhud_power_trough_v` + `bhud_power_fill_v` [bin-native]; `o.sqb.I = 10`, `J = 422`, `K = 6`, `L = 418`
  [bin-Java].
- **Huy hiệu cấp**: `hud_level_badge` 64×26 trong `o.sqa.a6` (0x1c95f9c), chữ `chelthmbd14`, `chelthmbrown14`, `WHITE`
  [bin-native]; `o.sqb.d = 64`, `e = 26` [bin-Java]. `o.sqa.a5` (0x1c95518) cũng vẽ chữ `chelthmbd14` [bin-native]. Dòng nào là
  tên, dòng nào là cấp: Còn mở.
- Hằng khác của `sqll` [bin-Java]: `R = 48`, `r = 60`, `s = 32`, `t = 5`, `u = 460`, `v = 30`, `w = 52`, `ae = 9`, `af = 68`,
  `ag = 8`. Hằng của `o.sqb` chưa gắn nghĩa: `b = 84`, `c = 76`, `f = 143`, `g = 68`, `h = 139`, `i = 13`, `j = 135`, `k = 24`,
  `l = 60`, `m = 52`, `n = 11`, `o = 63`, `p = 12`, `q = 29`, `t = 15`, `u = 32`, `w..z = 12`, `D = 49`, `E = 51`, `F = 65`,
  `G = 67`, `H = 20`, `M = 14`, `N = 16`, `Q = 56`, `R = 109`, `S = 11.62f`, `T = 21`, `Y = 2`, `Z = 360`, `aa = 416`,
  `ab = 110`, `ac = 96`, `ad = 6`, `ae = af = 110`, `ag = 134`, `ah = 3`, `ai = 22`, `aj = 36`, `ak = 512`, `al = 451`,
  `am = 56`, `an = 25`, `ao = 2.5f`, `ap = 300`, `aq = 36`.

### Đồng hồ lượt

`com.mh.sqcz` [bin-native trừ chỗ ghi khác]:
- Đĩa `mb_clock_plate` 78×79 vẽ lệch tâm `−39, −39.5` (nửa cỡ) (`a10` 0xa06a4c, cũng vẽ ở `a_` 0xa053b4). `o.sqb.U = 78`,
  `V = 79` [bin-Java].
- Số giây = `round(thời gian còn / 1000)` (`0x3e8`), vẽ bằng sheet số `mb_digits` 220×28; **dưới 6 giây** (`o.sqf.a(long)` 0x1cba590:
  `s < 6`) dùng `mb_digits_red` 220×28 (nhánh 0xa0ae88 → 0xa0b228). Glyph đặt bằng `o.sqf.a(String, 38.79f)` và lệch `−14`;
  `o.sqb.W = 38.79f`.
- Có phóng to theo nhịp: `Matrix4.translate/scale/translate` với hệ số từ `o.sqf.a(long, long)` (0x1cba6e4). Hằng `o.sqf`:
  `a = 22`, `b = 28`, `c = 10`, `d = 13`, `e = 5`, `g = 0.08f`, `h = 250` [bin-Java]; công thức nhịp: Còn mở.
- Chữ phụ `chelthmbd16` (`a_` 0xa053b4) qua `sql.a(String, x, y, anchor)`.
- `sqcz.a = 15000` gán trong hàm dựng [bin-Java]; dùng làm gì: Còn mở.
- `com.mh.sqdg(30, 30, 30, 10)`: 9 điểm quanh tâm, góc bắt đầu −90°, bước 40°, bán kính `30/2`, tâm `(15, ((30+30)/2 − 30) + 10)`
  (hàm dựng Java), hiệu ứng `sqdw.a(9212)` [bin-Java].

### Nút trong trận (`com.g.t.sqad`)

- Ba nút chính: `f = {battle_skill, battle_bag, battle_surrender}` 52×52, khi tắt `g = {battle_skill_disabled, battle_bag_disabled,
  battle_surrender_disabled}` (`special_clinit` 0x36931b4) [bin-native]. Chữ dưới nút: `"Kỹ năng"`, `"Túi đồ"`, `"Đầu hàng"` /
  `"Thoát"` (`com.g.t.sqdk`), font `azukibd16`, `WHITE` (`sqad.a6` 0x368b794) [bin-native]. Mã nút `sqdk` 3000, 3001, 3002
  [bin-Java].
- Nút **Tự chơi**: `battle_manual` 52×52 + chữ `"Tự chơi"` (`sqad.a10` 0x368f1c0), hệ số `0.62f` (`sqad.h`) [bin-native, bin-Java].
- Nút **Chat**: chữ `"Chat"` (`sqad.a6`); `draw` (0x3687a40) vẽ `iconchat` 44×44 và `i-rank` 44×44 [bin-native].
- Nút **Cài đặt**: `battle_setting` 44×44 (`sqad.a7` 0x368c844), đường dẫn `ui/btn_battle_setting.png` (APK
  `assets/x1/ui/btn_battle_setting.dat`) [bin-native]. Mở mục TRẬN ĐẤU của Cài đặt (`com.g.e.sqgn`, `com.g.h.sqah`).
- Hằng của `sqad` [bin-Java]: `a = 48`, `b = 100`, `c = 105`, `d = 20`, `e = 10`, `h = 0.62f`, `i = 2`, `n = 0.5f`, `o = 44`,
  `p = 52`.
- `sqad.layout` (0x3683964) đặt hình chữ nhật chạm `j` = (W − 105 − 44, H − 44, 44, 44) với W, H là `getWidth/getHeight` của
  nhóm cha (0x3684594–0x3684884) [bin-native, đọc tuyến tính]. Hàm có nhánh theo một boolean tĩnh `g` ở đầu, các hình `k`, `l` và
  ô 52×70 chưa gỡ hết nhánh: Còn mở.

### Chữ nổi (sát thương, hồi máu)

- `sqmx.a(sqcc?, int, int, boolean)` (`a63` 0x144b1f8) dựng chuỗi `"+"`/`"-"` + số rồi vẽ bằng một trong 6 font:
  `rocket24red`, `rocket24purple`, `rocket24green`, `rocket24orange`, `rocket24gold`, `rocket24blue` (trường tĩnh `z, B, C, D, E, F`
  của `com.a.sqd`) [bin-native]. `sqmx.t` (0x13d5040) cũng nạp `rocket24red`. Loại nào dùng màu nào: Còn mở.
- Ảnh chữ có sẵn: `txt_miss` 77×34, `txt_block` 87×29, `txt_revive` 98×33 (bảng ảnh); âm `atk_miss`, `atk_block`, `atk_hit`,
  `atk_hit_heavy`, `atk_revive` (`sqfp`) [bin-native]. Lớp vẽ ba ảnh chữ này: Còn mở.

### Biểu tượng trạng thái

- `com.mh.sqgp` nạp `skill_stat_updown.png`, `fire_rage.png`, `fire_rage_ext.png`, `casting_ball.png`, `barrier.png`,
  `blood_throw.png`, `star_blue.png` [bin-Java]. Âm `skill_buff_up`, `skill_debuff` nằm trong bảng `sqmx` [bin-native]. Vị trí và
  cách vẽ: Còn mở (một phần thuộc Hoạt ảnh bàn cờ).

## Hoạt ảnh bàn cờ

Đọc tĩnh 30/11 trên `libgdx-flashds.so` 1.1.2: `trace.sh` cho từng hàm native, rồi đọc disassembly r2 quanh các phép tính (địa chỉ
là hàm `__ngen_com_mh_<lớp>_<n>::__ngen_native_<hàm>`). Không có lần đọc Frida nào trong trận (máy đang khoá EXP, không bật trận).
Nhãn như trên: **[bin-Java]**, **[bin-native]**, **[file]** (đọc file asset).

**Đơn vị.** Một **tick** = 40 ms: `com.mh.sqes` có `a = 0.04f`, `b = 40`, `c = 2` (tối đa 2 bước mỗi khung), `d = 0.25f` (bỏ
phần khung dài hơn 0,25 s) [bin-Java]; `sqes.a(float)` (0xbdbbe0) cộng dồn thời gian rồi trừ từng 0,04 [bin-native]. Màn trận
chạy cùng vòng này: `sqmb.e_()` (0x1308dcc) đọc `sqmb.w` (`sqnc`) rồi gọi một hàm `a()V` mỗi lần cập nhật (trace; đúng là
`sqnc.a()` thì `E` tính theo tick) [bin-native]. Phần lẻ giữa hai tick là
`sqfr.b` (float tĩnh), các hàm vẽ viên kẹp nó về [0, 1] để vẽ nội suy [bin-native]. Toạ độ là số nguyên kiểu J2ME (y xuống).
Ô cờ 42 (`sqck.a = 42`, `sqmx.m = 42`) [bin-Java]; `A, B` của một viên là **tâm ô**: khung cắt của bàn là
`sqno(A − 21, B − 21, 336, 336)` (`sqbl.a_` 0x807a88: `sub 0x15`) [bin-native].

### Tóm tắt

| Việc | Hoạt ảnh | Giá trị | Nguồn |
|---|---|---|---|
| Chạm | Chạm chọn rồi chạm ô kề, **hoặc** kéo từ ô đã chọn | chỉ nhận khi bộ điều khiển ở trạng thái 8; kéo: trục nào lệch nhiều hơn thì đổi theo trục đó | `sqma.a3/b4/c5` (0x12c4bd4…), `sqjg.a2/b3/a4` (0xfdcc40, 0xfdf434, 0xfe1f28) |
| Con trỏ chọn | Khung vuông `9243` (bên mình, xanh ngọc) / `9245` (đỏ tím), mũi tên `9241` / `9244`, khung `9215` | vòng 7 tick | `com.mh.sqex` |
| Gợi ý | Mũi tên `9241` chỉ hướng một nước đi được, nhích 8 ↔ 9 đơn vị | sau **10 000 ms** kể từ đầu lượt, một lần mỗi lượt; nước chọn ngẫu nhiên | `sqcz.f()` (0xa04bb4), `sqma.c13` (0x12d0b48), `com.mh.sqdp` |
| Tráo | Hai viên trượt thẳng tới chỗ của nhau | **14 đơn vị mỗi tick** mỗi trục (ô 42 = 3 tick = 120 ms), vẽ nội suy | `sqck.a5` → trạng thái 4, `sqck.b_` 0x9831a8, vẽ `sqck.d15` 0x97c8dc |
| Tráo sai | Âm `board_swap_fail`; bộ điều khiển sang trạng thái 2 | thời gian chờ: Còn mở | `sqnc.d9` 0x14c7e44 |
| Ăn | Khung 1…6 của tấm viên theo dãy `{1, 1, 2, 3, 4, 4, 5, 6}`, rồi ẩn | 8 tick = 320 ms, sau `d` tick chờ riêng từng viên | `sqcm.d` (clinit 0x99b708), `sqbl` hàm dựng, `sqck.b_` |
| Nổ Kiếm lửa | Tấm `9201`/`9202`/`9203` (dự phòng `mini_explosion_fire[_b,_p].png`) | 9 tick `{0,0,1,1,2,2,3,3,3}` = 360 ms, chờ `c` tick trước khi nổ | `com.mh.sqke`, [file] `9201.fx.bytes` |
| Rơi | Rơi nhanh dần, kéo dài theo chiều dọc | vận tốc +14 mỗi tick, bắt đầu 14; dãn dọc `1 + min(0,1; 0,0015·v)` | `sqck.b_` (0x9876cc `add 0xe`), vẽ `sqck.c14` 0x97b424, `sqcm.c` |
| Chạm đáy | Nảy tắt dần, bẹp ở đáy ô | 10 tick = 400 ms; biên độ `min(14, v/4)`; `y = M·e^(−3,5t)·sin(2,5πt)` | `sqck.b_` (0x98a120), vẽ `sqck.b13` 0x97a578, `sqcm.a(FF)` |
| Lấp | Viên mới rơi vào từ trên, bị cắt theo khung bàn | như Rơi; ô xuất phát: Còn mở | `sqbl.a6` ("board view set fall"), `sqdr.a(sql, sqno)` |
| Xoá kiểu hộp | Khung cắt vuông quanh tâm viên co từ 42 về 0 | −3 mỗi tick, 14 tick | `sqck.d8` → trạng thái 5, vẽ trong `sqck.a_` 0x977554 |
| Biển báo lượt | Phóng to rồi về 1, hiện rồi mờ | kiểu `c()`: phóng 1,4 → 1 trong 240 ms (lố rồi về), hiện 0–240 ms, mờ 960–1200 ms; kiểu kia: 1,3 → 1 trong 6 tick | `com.mh.o.sqd` (0x1ca84d8…) |
| Còn N lượt | `txt_con_*` + số `mb_numbers` + `txt_luot_*` | 40 tick | `o.sqd.a2` 0x1ca33e4 gọi `a(3, 40)` |

### Viên cờ `com.mh.sqck`

- **Tấm.** `chess_piece_0..8.png` 294×42 = **7 khung 42×42 xếp ngang**: khung 0 là viên đứng yên, khung 1–6 là hiệu ứng ăn
  (`C = rộng/7`, `D = cao` trong hàm dựng `sqck`) [bin-Java, file]. Nếu `sqgp.f()` có tấm `.fx` thì dùng `sqdx[]` thay cho ảnh
  (`sqgp.d`) [bin-Java].
- **Mã viên → tấm** (`sqkt.a()` 0x1098e80, hàm dựng `sqkt(e, f, g, h, i)`: `e` mã trong gói, `f` loại, `g` bit, `h` cấp, `i` tấm)
  [bin-native]:

  | Mã | Loại | Cấp `h` | Tấm `chess_piece_i` |
  |---|---|---:|---|
  | 0…5 | kiếm, tim, âm dương, đào, giọt, sao | 1 | 0…5 |
  | 10 | kiếm (Kiếm lửa) | 2 | **8** |
  | 11…15 | như 1…5 | 2 | 1…5 |
  | 20…25 | như 0…5 | 4 | 0…5 |
  | 70 | vàng | 1 | 6 |
  | 90, 99 | (đặc biệt, `g` = 0 / 0x1000000) | 1 | −1 (không tấm) |

  `chess_piece_7` (hình quả tạ đá) không có mã nào trong bảng này: Còn mở. Cấp `h` = 2/4 vẽ khác thế nào: Còn mở.
- **Trạng thái** = hàng `sqfa.l`, đặt qua `sqfa.b_(int)`; bảng khung theo hàng là `sqbl.d` =
  `{{−1}, {0}, sqcm.d, {0}, {0}, {0}, {0}}` (hàm dựng `sqbl`) [bin-Java], với `sqcm.d = {1, 1, 2, 3, 4, 4, 5, 6}` [bin-native].
  Mỗi tick `sqck.b_()` (0x9831a8) chạy: nếu `d ≥ 1` thì `d − 1` và chưa làm gì (chờ), không thì xử lý theo hàng
  (bảng nhảy 0x5c7f3a) [bin-native]:

  | Hàng | Đặt bởi | Mỗi tick | Xong |
  |---:|---|---|---|
  | 0 | | ẩn (khung −1) | |
  | 1 | `sqck.a(x, y, z, b, i)` (`a3` 0x970dd4, `sqbl.a4`) | đứng yên, khung 0 | |
  | 2 | `sqck.a(x, y, loại, chờ)` (`a7` 0x974f5c, `sqbl.a7` hàng ngang / `sqbl.b8` hàng dọc của một đoạn ăn) | chạy dãy `sqcm.d` | hết dãy → hàng 0 |
  | 3 | `sqck.a(x1, y1, x2, y2, z, b, i)` (`a6` 0x974468, `sqbl.a6`), đặt `N = 0` | `N += 14`, `B += N` | `B ≥ q` → `B = q`, hàng 1, `M = min(14, N/4)`, `L = 0`, `N = 0` |
  | 4 | `sqck.a(x1, y1, x2, y2, z, b)` (`a5` 0x973b1c, `sqbl.a5` cho cả hai viên), `d = 0` | đi tới `(p, q)` bước (14, 14) (`sqfk.c(p, q, 14, 14)`) | tới nơi → hàng 1 |
  | 5 | `sqck.d(int, int)` (`d8` 0x975fcc; `sqmx.n51` gọi với số 42), đặt `e = 42` và `d` | `e −= 3` | `e < 0` thì dừng |
  | 6 | `sqck.l(chờ)` (`l11` 0x9770c0) | trả viên về `(G, H)`, khung loại `y`, sang hàng `I` | |

  Bộ đếm nảy `L`: từ 0, `+1` mỗi tick, tới 10 thì về −1 (0x9848e4 `cmp 0xa`) [bin-native].
- **Vẽ** (`sqck.a_` 0x977554) chọn một trong bốn cách, tất cả trong khung cắt bàn (`sqdr.a(sql, sqck.v)` … `sqdr.b`) [bin-native]:
  - **Nảy** (`b13` 0x97a578, khi `L ≥ 0`): `t = sqcm.a(L, α) = kẹp((kẹp(α) + L)/10)`; `w = sqcm.a(t, M) = M·e^(−3,5t)·sin(2,5πt)`
    (bằng 0 khi `t ≤ 0` hoặc `t ≥ 1`); `sy = sqcm.a(w) = 1 − 0,025·w`; `sx = sqcm.b(sy) = 1 + 0,6·(1 − sy)`; dời dọc `w`; tâm co
    giãn ở `(A, B + 21)` = đáy ô.
  - **Rơi** (`c14` 0x97b424, nhánh có `B < q`; điều kiện hàng đủ của nhánh chưa gỡ): `dy = min(q − B, (N + 14)·α)`; `sy = sqcm.c(round(N + 14·α)) =
    1 + min(0,1; 0,0015·n)`; `sx = sqcm.b(sy)`; tâm `(A, B)`.
  - **Trượt** (`d15` 0x97c8dc): `dx = sign(p − A)·min(|p − A|, 14·α)`, `dy` tương tự với `q − B`; tỉ lệ 1.
  - **Xoá kiểu hộp** (hàng 5): khung cắt `(A − e/2, B − e/2, e, e)` rồi vẽ viên.
  - Phép co giãn là `sqck.a(sql, dx, dy, sx, sy, tâmY)` (`a17` 0x97ea0c): `translate(dx, −dy)`, `translate(A, tâmY)`,
    `scale(sx, sy, 1)`, `translate(−A, −tâmY)` trên ma trận của `SpriteBatch`, vẽ, trả ma trận cũ [bin-native].
- **Mở màn**: hàm dựng `sqbl` gọi `sqck.c(t, 1035)` cho 64 ô với `t` = 1000 ở 4 ô giữa, tăng 2 mỗi vòng ra ngoài tới 1012 ở 4 góc
  [bin-Java]; `sqck.b_` tăng `g` tới `t = 1035` và bật `u` khi `g == f` (0x983640…0x9841fc) [bin-native]. Đây là thứ tự viên hiện
  từ giữa ra góc; số tick thực và cách hiện (`u` được vẽ ra sao): Còn mở.

### Chạm, chọn, gợi ý

- `sqmb.a(x, y)` (0x13017cc), `d_(x, y)` (0x1303be8), `c_(x, y)` (0x1306af8) là ba hàm chạm của màn; chúng chuyển tới
  `sqnc.a/b/c(x, y)` [bin-native]. `sqma` chỉ xử lý khi trạng thái `f == 8`, rồi gọi `sqe[j]` = `sqjg` của bên đang đi
  (`sqma.a3/b4/c5`: `cmp f, 8`) [bin-native].
- `sqjg.a2` (chạm xuống): trong khung bàn (`sqnc.j().b(x, y)`), tính ô = (x − khung.a)/ô + 2 (lưới có viền 2); nếu đã có ô chọn
  (`sqnc.l()`) và ô mới kề (`|Δ| == 1`) thì tráo qua `sqnc.f()/g()/h()/i()` (bốn hướng), không thì chọn ô mới `sqnc.f(cột, hàng)`
  [bin-native]. `sqjg.b3` (kéo): so ô dưới ngón với ô đã chọn (`sqnc.m()`, `n()`), lấy `|Δcột|` so với `|Δhàng|`, trục lớn hơn và
  dấu của nó cho hướng tráo, rồi bỏ chọn (`sqnc.k()`) [bin-native]. `sqjg.a1(key)` cho phím hướng. Không có "nảy về" ở phía chạm:
  nước sai do bộ điều khiển xử lý (dưới).
- **Con trỏ** `com.mh.sqex` (trường `sqmx.B`), hàm dựng lấy từ `sqgp`: `k = f9897g` = tấm `{9243, 9245}` (dự phòng
  `focusmovechess2.dat`), `l = f9896f` = `{9241, 9244}` (dự phòng `arrowfocus1.dat`), `m = 9215` (dự phòng `zoom_focus.png`)
  [bin-Java]. `sqex.b(g)` chọn màu (0 = xanh ngọc `9241/9243`, 1 = đỏ tím `9244/9245`) [file]; `sqmx.a43` (0x142e2ac) gọi `b(0)`
  [bin-native]. Trạng thái `a`: 1 `a(x, y, f)`, 2 `c(x, y)`, 3 `a(x, y, h, i)`, 4 `d(x, y)` [bin-native]. `a_()` (0xbfbe9c)
  tăng `e` mỗi tick, về 0 khi tới 7; `a_(sql, …)` (0xbf7c14) dùng `e < 3` để chọn bước của `9215` [bin-native]. Cỡ vẽ của các tấm
  này (số chia `sqdx.c` của tấm trận): Còn mở.
- **Gợi ý.** `sqcz.f()` trả true **một lần** khi `now − c ≥ 10000` ms (`c` = mốc đầu lượt, đặt ở `sqcz.a2/a3/b4`) (0xa05014
  `mov 0x2710`) [bin-native]. Khi đó `sqma.c13` (đang ở trạng thái 8) quét các ô 2…9 × 2…9, gom mọi nước đi được bằng
  `sqnc.a(sqjr, hàng, cột, 2, …)` vào danh sách, lấy một nước ngẫu nhiên (`sqtf.a(n)`) rồi `sqmx.a(sqcv)` (`a48` 0x1431df0) →
  `sqdp.a(x, y, hướng)` [bin-native]. `sqmx.l()` ẩn nó (`sqdp.a()`). `sqdp` (dự phòng ảnh `sqgp.f9900o[0]`) vẽ mũi tên `9241`
  với phép xoay J2ME 6, 5, 0, 3 cho bốn hướng (bit 1, 2, 4, 8; cặp nào với cặp nào chưa gỡ nhánh), lệch `8` khi `d < 3`, `9` khi
  `d ≥ 3` theo hướng đó, `d` chạy 0…6 mỗi tick
  (0xac1c1c, 0xac43bc) [bin-native]. `sqcz.e()` so `now − c` với `sqcz.a = 15000` (0xa04b24) [bin-native]; nó điều khiển việc gì:
  Còn mở.

### Ăn, nổ, rơi, dây chuyền

- **Đoạn ăn.** `sqcu` giữ một đoạn: `b, c, d` (hàng ngang: ô đầu, độ dài) và `e, f, g` (hàng dọc), `j` (số tick chờ) [bin-Java].
  `sqbl.a7` (0x80e31c) / `b8` (0x80fe00) đi qua từng ô của đoạn, gán bảng khung `sqbl.d` rồi `sqck.a(x, y, kt.i, cu.j)` → hàng 2
  [bin-native]. Viên nào chờ bao nhiêu (`cu.j` do ai đặt): Còn mở.
- **Kiếm lửa.** `com.mh.sqke(i)`: `i` 0…2 → tấm `9201 + i`; không có thì `mini_explosion_fire_p.png` (0), `_b.png` (1),
  `mini_explosion_fire.png` (2), 4 khung [bin-Java, bin-native `f1` 0x104419c]. `sqke.a(x, y, c)`: `c == 0` thì chạy ngay động tác 1,
  không thì giữ động tác 0 (rỗng) và đếm `c` xuống 0 rồi mới nổ; xong thì ẩn (`F = false`) (`a2` 0x10459a4, `b_` 0x104634c)
  [bin-native]. File: động tác 1 = 9 tick `{0,0,1,1,2,2,3,3,3}`, hộp 192×192, neo 3 (giữa) [file]. `com.mh.sqef` giữ mảng
  `sqke[]` [bin-Java].
- **Rơi và lấp.** `sqnc.q14` (0x14f71f0, chuỗi `" dropAllRows "`) đi qua hàng 2…9 (`cmp 0xa`) và gọi `sqmx.a(r1, c1, r2, c2,
  kt, …)` → `sqbl.a6` → `sqck` hàng 3 [bin-native]. Toạ độ = `(ô − 2)·42 + gốc` (0x80b8b0: trừ 2 cả bốn số) [bin-native], nên
  ô ở trên viền cho toạ độ phía trên bàn và bị khung cắt che. Viên mới bắt đầu ở hàng nào, có so le giữa các cột không: Còn mở.
- **Dây chuyền.** Thứ tự đợt đã có ở [05-battle#từng-đợt](events/05-battle.md#từng-đợt). Bộ điều khiển `sqnc` có trạng thái
  `f` (0…20) và bộ đếm `E`: `sqnc.a()` (0x14b0954) trừ `E` đi 1 mỗi lần chạy khi `E ≥ 1`, rồi nhảy theo `f` (bảng 0x5c8512)
  [bin-native]. `sqnc.d(f)` (`d9` 0x14c4cf0, bảng 0x5c8540) đặt `E` khi vào: trạng thái 9 → **30**, 16 → **15**, 20 → **20**,
  19 → **15** tick [bin-native]. Trạng thái 2 phát `board_swap_fail`; `board_fill` phát trong `d9` (0x14ca8e4), `board_upgrade`
  trong `sqnc.a11` (0x14ea8b4), `board_turn` trong `sqmx.f33` (0x13f6ad8) [bin-native]. Tên từng trạng thái và chỗ chờ hết `E`
  mới đi tiếp: Còn mở.

### Biển báo lượt (`com.mh.o.sqd`)

`sqd.a(trạng thái, thời lượng)` (0x1ca2db8) đặt `E`, `G`, `F = 0`; `a5` (0x1ca41e8) tăng `F` mỗi tick và đổi trạng thái khi
`F ≥ G` [bin-native]. Thời gian `t = F + kẹp(α)` (`i(F)` 0x1ca60dc), nhân **40** ra ms ở các nhánh dùng ms (`0x42200000`)
[bin-native]. Ảnh theo trạng thái ở [Trong trận](#trong-trận).

| Hàm | Công thức | Địa chỉ |
|---|---|---|
| tỉ lệ, kiểu `c()` đúng | `d(ms)`: `u = min(1, ms/240)`, `1,4 − 0,4·(1 + 2,2(u−1)³ + 1,2(u−1)²)` → 1,4 tới 1,0 (lố qua 1 rồi về); `ms ≥ 240` → 1 | `a12` 0x1ca6578, `d` 0x1ca84d8 |
| tỉ lệ, kiểu `c()` sai | `g(tick)`: `u = min(1, t/6)`, `1,3 − 0,3·(1 − (1 − u)²)` | `g` 0x1ca8f08 |
| độ đục, kiểu `c()` đúng | `e(ms)`: `min(1, ms/240)`; giữ 1; từ 960 ms: `1 − (ms − 960)/240` | `b13` 0x1ca6f40, `e` 0x1ca87e0 |
| độ đục, trạng thái 5 | `min(j, h)`: `j = min(1, t/3)`, `h = 0,85 − 0,15·lượng giác(2πt/30)` (nhấp nháy chu kỳ 30 tick) | `j` 0x1ca91d8, `h` 0x1ca998c |
| độ đục, còn lại | `a(t, G)`: có hạng `kẹp((G − t)/6)` (mờ dần 6 tick cuối) | `a(FI)` 0x1ca9420 |
| dời | `f(ms)`: từ 960 ms dời `12·kẹp((ms − 960)/240)` | `c14` 0x1ca7e4c, `f` 0x1ca8c4c |

`o.sqd.a2` gọi `a(3, 40)`: "Còn N lượt" hiện 40 tick [bin-native]. Banner nào có `c()` đúng, hàm lượng giác của `h` là sin hay
cos, hạng thứ hai của `a(t, G)`, và thời lượng `G` của các banner lượt: Còn mở.

### Kỹ năng và hiệu ứng khác

- Hiệu ứng kỹ năng là các lớp con `com.mh.sqc` (cha `sqfa`): `sqnr`, `sqns`, `sqnt`, `sqnu`, `sqnv`, `sqnw`, `sqnx`, `sqny`,
  `sqnz`, `sqoa`, `sqob`, `sqoc`, `sqod`, `sqoe`, `sqof`, `sqog`, `sqoh`, `sqoi`, `sqoj`, `sqok` [bin-Java]. `sqmx.a75`
  (0x148d7f8) dựng chúng theo mã và giữ trong danh sách `sqmx.H`; `sqmx.a76` (0x1493b84) đặt tỉ lệ `sqc.a` và `b`, `c`
  [bin-native]. Tấm của chúng nạp qua `sqgp.a(1000)`, `a(2000)`, `sqdw.a(2004099)` (hàm dựng `sqnr`, `sqny`, `sqoa`) [bin-Java].
- `sqgp` còn nạp `chess_crystal.png` (`b`, các tia sáng nhỏ theo màu), `star_blue.png` (`a`), `blood_throw.png` (`p`),
  `skill_stat_updown.png`, `fire_rage.png`, `fire_rage_ext.png`, `casting_ball.png`, `barrier.png` [bin-Java]. Chỉ thấy `sqmx.t10`
  (0x13d5040, hàm nạp) đọc chúng; chỗ vẽ: Còn mở.
- `com.mh.sqel` (hạt, tấm `9204`, 20 `sqfa`, khung `{0, 1, 2}`, `c = 100`, `e = 35`), `com.mh.sqei` (95×62, khung `a_(33)`,
  ảnh `sqgp.w/I/R` theo 0/1/2), `com.mh.sqdt` (banner thắng/thua) [bin-Java].
- Âm của bàn (`com.mh.sqfp`, file `sfx_<tên>_NN.wav`): `board_turn`, `board_swap`, `board_swap_fail`, `board_fill`, `board_drop`,
  `board_combo`, `board_extra_turn`, `board_upgrade`, và một âm mỗi loại viên `board_sword`, `board_heart`, `board_yinyang`,
  `board_peach`, `board_water`, `board_star`, `board_gold`, `board_firesword` [bin-native]. Đã có trong
  `games/Assets/GameAssets/audio/sfx/` (`sfx_board_*_01.wav`, một số có `_02`).

### Tài sản

| Tài sản | Dùng ở | Đường dẫn trong `games/Assets/GameAssets/` |
|---|---|---|
| `chess_piece_0..8.png` 294×42 | viên, 7 khung | `unclassified/chess_piece_0.png` … `chess_piece_8.png` |
| tấm `9241`, `9244` (mũi tên 76×68, hộp 56×44, lệch −8, −12) | con trỏ, gợi ý | `vfx/battle/9241.png` + `.fx.bytes`, `9244.*` |
| tấm `9243`, `9245` (khung 172×172, neo 3) | con trỏ | `vfx/battle/9243.*`, `9245.*` |
| tấm `9215` (khung 248 và 192, 2 bước) | con trỏ | `vfx/battle/9215.*` |
| tấm `9201`, `9202`, `9203` | nổ Kiếm lửa | `vfx/battle/9201.*` … `9203.*` |
| tấm `9204`, `9212` | `sqel`, `sqdg` | `vfx/battle/9204.*`, `9212.*` |
| `mini_explosion_fire.png`, `_b`, `_p` 131×32 | dự phòng nổ | `unclassified/mini_explosion_fire*.png` |
| `zoom_focus.png` 124×62 | dự phòng `9215` | `unclassified/zoom_focus.png` |
| `arrowfocus1.dat`, `focusmovechess2.dat` | dự phòng mũi tên, khung | không có |
| `chess_crystal.png` 78×117, `star_blue.png` 33×11, `blood_throw.png` 300×33 | hiệu ứng (chỗ vẽ Còn mở) | `unclassified/` |
| `casting_ball.png`, `barrier.png`, `fire_rage.png`, `fire_rage_ext.png` | hiệu ứng kỹ năng | `unclassified/` |
| `skill_stat_updown.png` | tăng/giảm chỉ số | `skills/skill_stat_updown.png` |
| `turn_mine`, `turn_theirs`, `txt_no_move`, `txt_waiting`, `txt_con_gold/red`, `txt_luot_gold/red`, `mb_numbers` | biển báo | `unclassified/<tên>.png` |
| `guide_fx_firesword` 132×132 | Cẩm nang | `unclassified/guide_fx_firesword.png` |

Tấm `vfx/battle/*.fx.bytes` đọc được bằng `Games.Core.Art.FxSheet`; số chia khi vẽ tấm trận chưa đọc (Còn mở).

### Lớp để hook bằng Frida

| Lớp | Vai trò | Hàm đáng hook (địa chỉ native) |
|---|---|---|
| `com.mh.sqbl` | lưới 8×8 `sqck[][] e` | `a5` tráo 0x809ee4, `a6` rơi 0x80b5d0, `a4` đặt 0x8092b0, `a7`/`b8` đoạn ăn 0x80e31c / 0x80fe00, `c9` lấy viên 0x8118f8 |
| `com.mh.sqck` | một viên | `b_` mỗi tick 0x9831a8, `a_` vẽ 0x977554, `b13`/`c14`/`d15` 0x97a578 / 0x97b424 / 0x97c8dc |
| `com.mh.sqcm` | hàm chuyển động | `a(I)` 0x99a1d4, `b(I)` 0x99a344, `a(IF)` 0x99a6ec, `a(FF)` 0x99ad50, `a(F)` 0x99b228, `c(I)` 0x99b2b8, `b(F)` 0x99b674 |
| `com.mh.sqke`, `sqef` | nổ Kiếm lửa | `sqke.a` 0x10459a4, `b_` 0x104634c |
| `com.mh.sqex` | con trỏ | `a_` 0xbfbe9c, vẽ 0xbf7c14, `c` 0xbff238, `d` 0xbffd0c |
| `com.mh.sqdp` | mũi tên gợi ý | `a(III)` 0xac0e34, `a()` 0xac1468 |
| `com.mh.sqjg` | chạm của một bên | `a2` 0xfdcc40, `b3` 0xfdf434, `a4` 0xfe1f28, `a1` 0xfdba14 |
| `com.mh.sqnc` / `sqma` | bộ điều khiển | `a()` 0x14b0954, `d(f)` 0x14c4cf0, `q14` 0x14f71f0, `sqma.c13` 0x12d0b48 |
| `com.mh.sqmx` | vẽ trận | `a48` gợi ý 0x1431df0, `a75` kỹ năng 0x148d7f8, `a74` áp kết quả 0x1466a4c, `n51` 0x1434bd8 |
| `com.mh.o.sqd` / `o.sqe` | biển báo | `sqd.a` 0x1ca2db8, `a5` 0x1ca41e8, `sqe.a2` 0x1cb19d8 |
| `com.mh.sqcz` | đồng hồ, mốc 10 s / 15 s | `f` 0xa04bb4, `e` 0xa043c0 |

Hook native an toàn hơn Java (xem `.claude/skills/mock-ui/SKILL.md`); đọc chuyển động chỉ làm được khi có một trận được phép.

### Còn mở (hoạt ảnh)

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Thời gian chờ giữa các đợt dây chuyền, và tên các trạng thái `sqnc` | Bảng nhảy `a()` và `d(f)`, giá trị `E` gán trong `d9` | Đi tiếp các nhánh `b` dài của `d9` (0x14c9xxx); hoặc Frida đọc `sqnc.f`, `E` mỗi tick trong một trận được phép |
| Tráo sai: có trượt sang rồi về không, bao lâu | Âm và trạng thái 2 trong `d9`; `sqck` không có hàng "về" riêng | Đọc nhánh 0x14ca428 (đích của trạng thái 2) |
| Số tick chờ `sqcu.j` của từng viên khi ăn | `sqbl.a7/b8` chỉ chép lại | Tìm chỗ ghi `sqcu.j` (`sqnc.a8`, `sqnc.a10` "checkMixing") |
| Ô xuất phát và so le của viên mới khi lấp | `sqnc.q14`, `sqbl.a6` (trừ 2) | Đọc đối số `r1` trong `q14` |
| Viên bay về thanh máu / nội lực, hạt `chess_crystal`, `star_blue`, `blood_throw` | Chỉ thấy nạp trong `sqmx.t10` | Trace các hàm vẽ còn lại của `sqmx` (`j37`, `A38`, `a40`, `a56`) theo trường giữ các ảnh này |
| Hoạt ảnh kỹ năng, rung màn, chớp, phản ứng trúng đòn của đối thủ | Danh sách lớp `sqc`, `sqmx.a75/a76` | Trace từng lớp `sqnr…sqok` (`a(IIIII)` và `a_`) |
| Nước của đối thủ hiện thế nào, chờ bao lâu | Âm `board_turn`, `sqjg` có hai bản (bên 0, 1) | Đọc chỗ `sqnc` nhận `s2c/19` của đối thủ ("receive opponent swap node") |
| `chess_piece_7` và cấp `h` 2/4 | Bảng `sqkt` | Tìm chỗ gọi `sqck.a(B)` với giá trị 7 |
| Số chia `sqdx.c` của tấm trận (cỡ vẽ 9241…9245, 9201…) | Chỉ có số của tấm bản đồ (2) | Frida đọc `sqex.k[0].c` khi có màn trận |
| Mở màn (thứ tự 1000…1012, `t = 1035`, cờ `u`) | Hàm dựng `sqbl`, đầu `sqck.b_` | Đọc chỗ `u` được dùng trong `sqck.e18` |
| Banner nào dùng `c()`, hàm lượng giác của `o.sqd.h`, hạng đầu của `o.sqd.a(t, G)` | Disassembly các hàm float | Trace `o.sqd.c7` (0x1ca51f8) và chỗ gọi `sqd.a(II)` |

## Còn mở

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Màn "VS" (có không, ảnh, thời lượng) | Bảng ảnh `sqh`, vùng chuỗi (`vs`, `VS`), bảng chuỗi mọi lớp có `atk_vs`: chỉ `sqfp` | Frida trên máy khi người dùng cho phép một trận (không với tài khoản bị khoá EXP); hoặc tìm chỗ gọi `sqfp` với tên `atk_vs` |
| Thời lượng và hoạt ảnh biển báo lượt | Hằng `o.sqd`, `o.sqe`; chưa đọc `o.sqd.a12/b13/c14` (0x1ca6578…) | Disassemble `o.sqd.b13`, `c14` |
| Ý nghĩa tham số `sqmb.a20` so với `s2c/22`, và `sqmb.g` | Chữ ký hàm | Trace `sqmb.a20` (0x1311ae8) |
| Vị trí bàn cờ trên màn | Hàm hình học `o.sqb`, `sqbl` 336 | Tìm chỗ gọi `o.sqb.c/g/i` trong `sqmx`, `sqlm`, `sqll` |
| Toạ độ khung hai bên, tên, cấp, chân dung (`hud_portrait_*` không xuất hiện trong lớp trận đã dò) | `o.sqa.a1/a5/a6`, `sqll` | Trace `sqll.b5` (260 KB) và `sqll.a_30` theo từng `sql.a(...)` |
| `sqll.o()` khi nào 350, khi nào 395 | Đọc tới hàm tĩnh boolean `cmethods 328` | Gỡ tên hàm trong bảng của `sqll` |
| Bảng màu chữ nổi theo loại | Danh sách font của `sqmx.a63` | Gỡ chuỗi cờ trong `a63` (0x144d130…0x144dc2c) |
| Phần thưởng cuối trận (EXP, xu, đồ) | Chuỗi "nhận được" thuộc lớp khác; `sqmx` có `+`/`-` | Trace chỗ gọi `sqmx.a(String, …)` sau `end = 1` (`sqnc.a4` 0x14b0954) |
| Vị trí và kích cỡ banner thắng/thua | `sqdt.a`, `sqmx.g` | Trace `sqfa` vẽ (`a(sql,int,int,int)`) |
| Điều kiện nút "Đầu hàng" hay "Thoát" | Cả hai chuỗi trong `sqdk` | Disassemble `sqdk.c(int,int)` (0x38184c8) |
| Nền thường hay `arena` (byte `j` của lớp nào) | `sqlm.a2` | Tra `cfields` ở 0x1209b6c |
| Bố cục đủ của `sqad` (nút 52×70, `k`, `l`, nhánh `g`) | Đọc tuyến tính `layout` | Frida `layout.js` với `CLASS = com.g.t.sqad` (dựng được không cần trận, chỉ cần một Group), khi được phép dùng máy |
| `sqcz.a = 15000`, nhịp phóng to đồng hồ | Hằng, `o.sqf.a(J,J)` | Disassemble `o.sqf.a6` (0x1cba6e4) |
| Lớp nào gọi `new sqmb(...)` khi `s2c/22` về | Danh sách lớp tham chiếu `com.mh.sqmb` | Trace bộ xử lý gói (`com.f.sqa`, `com.mh.sqiq`) |
