# Màn trận đấu của game gốc (1.1.2, vc9)

Tài liệu để dựng màn trận bên Unity (`games/`). Nguồn duy nhất là binary 1.1.2: jadx (`captures/apk-1.1.2-vc9/jadx`, các lớp
jadx bỏ dở thì dịch lại bằng `jadx --show-bad-code --single-class`), mã arm64 trong `libgdx-flashds.so` đọc bằng
`.claude/skills/mock-ui/scripts/native.py`, `jni/trace.sh` (dò lời gọi JNI của một hàm) và `jni/strref.py` (bảng chuỗi của lớp).
Ảnh và video trận chỉ dùng để đối chiếu; trong `captures/` chưa có ảnh trận nào của bản 1.1.2. Không bật trận nào trên máy (tài
khoản trên máy đang bị khoá EXP), nên mọi giá trị dưới đây là đọc tĩnh, chưa có lần đọc Frida nào trong trận.

Nhãn: **[bin-Java]** hằng hoặc mã Java còn nguyên; **[bin-native]** đọc từ mã arm64 (địa chỉ kèm theo); **[gói]** theo tài liệu
gói tin `docs/app/events/`. Tên ảnh lấy từ bảng ảnh `com.mh.q.sqh` (`captures/cc1-2026-11-29/sqh-images.txt`, trường = tên:rộng×cao
ở cỡ gốc; bản CDN gấp đôi). Giá trị chưa đọc được nằm ở mục **Còn mở**, không đoán.

Hộp Túi đồ, Cài đặt trận, Chat và hiệu ứng vũ khí trong trận: [battle-ui.md](battle-ui.md). Động tác hai bên:
[battle-fighters.md](battle-fighters.md).

Các phần: **Luồng trận**, **Bố cục màn trận** (vị trí bàn, hai khung, chỗ đứng, banner, chữ nổi), **Hoạt ảnh bàn cờ** (tráo,
ăn, rơi, dây chuyền, máy trạng thái, lượt đối thủ, hạt bay, kỹ năng), **Hai nhân vật trong trận** (lớp, động tác, lao tới).
Lần đọc tĩnh thứ hai (30/11 chiều) điền phần lớn mục Còn mở cũ; số liệu ví dụ tính cho stage 1068×500 của máy thử
(`W, H = sqfr.e, sqfr.f`).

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
| `com.g.e.sqm` (Dialog) + `com.g.t.sqco` (lưới) | Hộp **Túi đồ** trong trận: 6 cột ô 48 cách 53, chạm ô đang chọn là dùng (`c2s/44` qua `sqnc.d39`) | [battle-ui](battle-ui.md#túi-đồ-trong-trận-comgesqm) [bin-native] |
| `com.g.e.sqeu` + `com.g.h.sqah` | Bảng **Cài đặt trận** (nút Cài đặt) | [battle-ui](battle-ui.md#cài-đặt-trận-comgesqeu) [bin-Java, bin-native] |
| `com.g.e.sqbq` | Hộp nhập **Chat** (nút Chat) | [battle-ui](battle-ui.md#chat-trong-trận-comgesqbq) [bin-Java, bin-native] |
| `com.mh.sqgp` | Kho hình của trận (viên: tấm fx `9220…9228`, dự phòng `chess_piece_0..8`; `chess_crystal`, mũi tên chọn…) | jadx hàm dựng [bin-Java]; chi tiết ở phần Hoạt ảnh bàn cờ |
| `com.mh.sqfp` | Bảng tên âm thanh `sfx_<tên>_NN.wav` | bảng chuỗi: `atk_vs` (chỉ số 50), `board_turn` (40), `board_swap` (41), `atk_revive` (49)… [bin-native] |
| `com.mh.sqir` | Cảnh bản đồ; log `fightingMonster`, `fightering monster err` | bảng chuỗi [bin-native] |
| `com.g.e.sqgn` + `com.g.h.sqah` | Cài đặt, mục **TRẬN ĐẤU**: Bảng ghép, Nhân vật, Chữ thông báo | jadx `sqah` [bin-Java] |

Lớp 1.0.3 cũ trong `events/05-battle.md` (`sqlm`, `sqkq`, `sqjm`, `sqhz`) đã đổi tên ở 1.1.2; bảng trên là tên 1.1.2.

### Từ cú đánh trên bản đồ tới bàn cờ

Toàn bộ chuỗi hình, tiếng và nhịp (hộp đối đầu `sqdm`, đổi màn, banner, về bản đồ): [battle-transition.md](battle-transition.md).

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
5. **Màn "VS".** Có: đó là hộp thoại trận `com.mh.sqdm` (hai bảng `panel_plain` trượt vào, ảnh hai bên, tên, cấp, IQ của quái)
   với hiệu ứng lấp lánh `com.mh.sqeo` (`crystal_blue`, phát `atk_vs`) ở giữa. Không có ảnh tên `vs`. Chi tiết, thời gian và
   toạ độ: [battle-transition.md](battle-transition.md).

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
  `0.09f`, `2`; chữ vẽ bằng `azukibd24` (`o.sqe.a1` 0x1cac800). Thời lượng, phóng và mờ của từng biển: xem
  [Biển báo lượt](#biển-báo-lượt-commhosqd); nghĩa các hằng khác của `o.sqd`/`o.sqe`: Còn mở.
- **Đồng hồ lượt**: xem [Đồng hồ lượt](#đồng-hồ-lượt). Thời gian lượt 30 s đến từ byte cuối `s2c/22` [gói], `sqnc.g(n)` gán `sqcz.a = n × 1000` (0x1535000); `sqmx.f = new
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
- **Banner.** `sqmx.g(int)` (0x144465c) lấy `sqmx.k` (`text_win.png`) khi `won == 1`, `sqmx.j` (`text_lose.png`) khi 0, giá trị khác
  thì không có banner; rồi gọi `sqdt.a(texture)` [bin-native]. `sqdt.a` (0xafa964) gọi `sqfa.a(texture, 3)`, bật hiện (`F = true`),
  `b_(0)`, `o = 0` (0xafb0fc), bộ đếm giữ `a = 45` (0x2d, 0xafb1a4) và trả `45 + 6 = 51` [bin-native, giả lập hai bên 02/12]. Số 51
  không ai chờ: `d(16)` đè `E = 15` ngay sau ([dòng thời gian](#hết-trận-dòng-thời-gian)). Dãy khung (hàm dựng Java):
  `m = {{0, 0, 0, 2, 1, 2}, {2}}`, `E = 3`. Ảnh nằm trong APK (`assets/text_win.dat`, `assets/text_lose.dat`, đã mã hoá). Vị trí: xem
  [Banner thắng/thua](#banner-thắngthua).
- **Phần thưởng.** Trong trận không có bảng thưởng; hộp `com.mh.sqdn` ("Thưởng" / "Điểm Phạt") hiện trên bản đồ sau trận, dữ liệu ở
  [Dữ liệu gói hết trận](#dữ-liệu-gói-hết-trận). Ghi chép cũ: Không tìm thấy bảng phần thưởng riêng của trận. Đã tìm: chuỗi `"Bạn nhận được: "` thuộc `com.mh.sqmm` (hộp
  "Đã hoàn thành nhiệm vụ") và `com.mh.sqlf` (menu); `"Bạn vừa nhận được "` thuộc `com.g.f.sqc`. `sqmx` có chuỗi `"+"`, `"-"` và
  vẽ số bằng `mb_numbers` (`a63`), nhưng chỗ gọi duy nhất đã thấy là số sát thương trong `sqnc.a3` (xem
  [Chữ nổi](#chữ-nổi-sát-thương-hồi-máu)); EXP/xu hiện ở đâu: Còn mở.
- **Thoát / Đầu hàng** (REA hai bên 02/12, `captures/evidence-battle-end/surrender*/`) [bin-native]:
  - Nút HUD (`sqdk` mã 3002) chạy `sqnc.a38` (0x150f9fc), nhánh 3002 (0x150ff80…0x15102a4): `com.g.sqa.h()` lấy hộp **`com.g.e.sqam`**
    rồi `sqam.a(stage, "Bạn muốn thoát khỏi trận đấu", new sqnd(this))` (0x1512470). Hộp **không tiêu đề, không làm tối nền**, nút
    **"OK"** / **"Hủy"**: xem [Hộp Đầu hàng](#hộp-đầu-hàng).
  - Hộp `"Chú ý"` / `"Có"` / `"Không"` (`sqla.c().a(…)` → `sqfg`, 0x150ff54) chỉ thuộc mã 11111 của menu phím mềm cũ `sqmb.d()`
    (0x12f48b4), nút HUD không mở hộp này.
  - Hộp mở thì trận **vẫn chạy**: `sqmb.e_()` (0x1308dcc) = `if (!x) { sqnc.p(); sqnc.a(); sqmx.j(); }`, không xét hộp; `sqam` không chạm
    `sqnc`, `sqmb` hay đồng hồ.
  - **Hủy:** `hide(null)`, trận chạy tiếp.
  - **OK:** `sqam.a5` (0x28e737c) `hide(null)` rồi chạy `sqnd.run` (0x14a4484), theo thứ tự:
    1. `sqnc.d(15)` (0x14c4cf0): ẩn gợi ý, dừng đồng hồ (`sqcz.d()`), ẩn hộp Kỹ năng/Túi đồ, `f = 15`.
    2. `sqnc.o()` (0x153367c): `sqnh.a(null)` gỡ bộ nghe gói trận, rồi `sqmb.v()` exitGame (0x1313794): `sqmb.B()` destroyall
       (`x = true`), `sqne.a(bản đồ)` (0x15889e0) nạp bản đồ và gửi **`c2s/11`** (`sqnh.a75` 0x1628d14), `sqmb.x()`.
    3. Sau khi dỡ xong mới gửi gói: `sqmb.g ≠ 9` → `sqnh.w()` (0x163391c) **`c2s/40`** (uuid trận), `squd.e = true`;
       `sqmb.g == 9` (xem trận) → `sqnh.v()` (0x162f090) `c2s/49`.
  - Không banner, không chờ gói trả lời: trận dỡ ngay trong cùng runnable.
  - Remake: `BattleController.Surrender` = `Detach()` (gỡ nghe nguồn trận) → `Leave()` (màn trận đóng, `WorldAttack.LeaveBattle`
    mở lại bản đồ, chỗ của `sqne.a`) → `IBattleSource.Surrender()` (chỗ của `c2s/40`). Remake chưa có `c2s/40`/`c2s/49` qua mạng:
    nguồn trận hiện có là `OfflineBattleSource`.
  - Chữ **"Thoát"** và việc ẩn Kỹ năng/Túi đồ thuộc chế độ xem trận (`sqmb.g == 9`, q = 3): remake `ButtonBar.SetKind` (xem
    [Kiểu trận 9](#nút-trong-trận-comgtsqad)); thôi xem gửi WatchLeave thay `c2s/49` (`RemoteBattleSession.Surrender` khi đang xem,
    [arena.md](../../game-server/docs/rules/arena.md#xem-trận)).
- **Huỷ trận.** `"Trận đấu bị huỷ."` khi nhận lệnh huỷ (`sqnc.a50`, log `receive cancel game`) [bin-native].
- **Về bản đồ.** `sqmb.B24` huỷ màn (`"[PlayingChess]====destroyall===="`). Game chờ 2,4–4,7 s sau `s2c/19` end=1 rồi gửi
  `c2s/11` (map, khu, số thứ tự), `s2c/11` về, rồi `c2s/43` ([#sau-trận](events/05-battle.md#sau-trận)) [gói].

### Hết trận: dòng thời gian

REA hai bên 02/12 (`captures/evidence-battle-end/result/report.md`, `captures/evidence-battle-end/result-blind/out.md`), giả lập
lại trong `captures/evidence-battle-end/fix-result/`. T là tick `sqnc.w()` lấy gói hết trận [bin-native, giả lập].

- **Gói hết trận là một mục riêng trong hàng đợi.** `sqpv.a53` (0x18cdac4) dựng `new sqsz(seq, 8)` ([dữ liệu](#dữ-liệu-gói-hết-trận)).
  `sqnc.w()` (0x155f1a8, chạy ở trạng thái 15) chỉ lấy mục kế tiếp khi `y == null`, hàng đợi không rỗng và **cả hai** người đang hiện
  rảnh: `sqmx.d.a[0].f()` (0x155f904) và `a[1].f()` (0x155fcc0); không thì nhảy 0x1560244, trả về mà không lấy.
- **Rảnh** là `sqa.f()` (0x6d6d70) = `r == 0 || r == 6`, `r` là động tác hiện tại. Giả lập trên `sqeb`, `sqea`, `sqed` với `r` từ −1
  tới 12 (`fix-result/sqa_f.py`): chỉ 0 và 6 trả 1. REA Claude ghi `r == 0` là thiếu; REA mù đúng.
- **Mục loại 8:** `sqmx.c(true)` (0x149c2f4) gọi `clear()` trên `G` (`sqdc`, tinh thể kiếm), `F` (`sqel`, combo: 20 sao + chữ "x"N),
  `I` (`sqld`, chùm 6 hạt) rồi, chỉ khi tham số đúng (`tst w21` 0x149cd54), `H` (`sqc`, hiệu ứng kỹ năng); rồi
  `com.f.sqa.q().dispose()` = `sqaf.dispose` (0x7744f0): gọi `f()` của hộp `sqfg` đang hiện (`c`) và của mọi hộp trong ngăn `h`
  (`Array<sqfg>`), rồi `h.clear()`, `j = null` (trace `result-blind/jni-out/sqaf_dispose`). Chỉ là các hộp kiểu cũ họ `com.mh.sqfg`
  (`sqdm` hộp đối đầu, `sqdn` hộp thưởng, `sqmm`, `sqdo`, `sqah`, `sqcs`, `s.sqb`, `s.sqh`), **không** đụng hộp scene2d `com.g.e`
  (Kỹ năng `sqv`, Túi đồ `sqm`, Đầu hàng `sqam`, Cài đặt, Chat). Remake không có hộp `sqfg` nào mở trong trận nên không có gì để
  đóng ở bước này; rồi `sqnc.a48` (0x1534078) ghi `sqdn.*` và gọi `d(9)`.
- **Không có tư thế chết khi máu về 0.** `sqnc.a3` chỉ cập nhật thanh, chữ nổi và "Hồi sinh". Người thua đổi tư thế ở T+31:
  `sqll.h(i)` (0x11fe9d0, `i = won`): `i == 0` → `H[*].d()` (bên 0), khác 0 → `I[*].d()` (bên 1). `d()` = `b(4)`: `sqeb` luôn
  (0xb48668), `sqea`/`sqed` chỉ khi tấm có ≥ 5 động tác (`cmp w8, 5; b.ge` 0xb2d85c, gọi 0xb2d988 / 0xb72714). Xem
  [battle-fighters](battle-fighters.md#thua).

| Tick | Game | Remake |
|---|---|---|
| trước T | trạng thái 15, `w()` không lấy vì một người chưa rảnh (động tác ≠ 0, 6) | `BattleFlow.RunIdle`: kết quả cuối đã áp (`ApplyUnits`, `Ended`), giữ `_end` tới khi `IBattleStage.FightersSettled` (`FighterMotion.Settled`: trạng thái `Idle` 0 hay `Cast` 6) |
| T | loại 8: `sqmx.c(true)`, `dispose`, `a48` → `d(9)`: ẩn gợi ý (`sqmx.l()`), `sqmb.g ≠ 1` thì ẩn con trỏ (`sqmx.m()` → `sqex.hide()`), dừng đồng hồ (`sqcz.d()`), **E = 30** (0x14c7c24), `sqmx.b(true)`, ẩn hộp Kỹ năng `sqv` và Túi đồ `sqm`, `f = 9` | `TryEnd` → `TakeEnd(won)`: `EffectsLayer.ClearEnd` (G, F, I), `SkillCaster.ClearEnd` (H, giữ `SwordEffect` = `sqef` của `U`), `BoardView.Deselect`, sự kiện `Ended` → `BattleScreen.ClosePick` (hộp Kỹ năng/Túi đồ, `_pick`); `Change(End)`: ẩn gợi ý, dừng đồng hồ, `Wait = 30`, `Flow.Entered(End)` → `DialogsHidden` (cũng `ClosePick`). Hộp Chat, Cài đặt, Đầu hàng giữ nguyên: ba lời `hide(Action)` của `d9` là `sqv` (0x14cf968, lớp nạp 0x14cf8e4), `sqm` (0x14d1264, nạp 0x14d11e0) và `sqv` (0x14d1390, nạp 0x14d130c); jtrace ghi bên nhận `X`/`e` là trường đọc trước, không phải bên nhận (REA 03/12). Không lời ẩn nào cho `sqbq`, `sqam`, `sqeu` |
| T+1…T+30 | `E` 30 → 0, `a()` trả về sớm | `Wait` 30 → 0 |
| T+31 | trạng thái 9: `E = sqmx.g(i)` (banner, trả 51, ghi ở 0x14b476c), `sqll.h(i)`, `d(16)`: **E = 15** (0x14c83a8) đè 51, `f = 16` | `Run(End)`: `ShowEnd(won)` = `EndBannerView.Show` + `Fighter(won ? 1 : 0).Die()`; `Change(Leave)`: `Wait = 15` |
| T+31…T+46 | banner và hai người chạy `sqjv` 1, 2, 1, 2 bước mỗi tick ([nhịp bước](#nhịp-bước-của-hình-sqjv)) | `BattleStage.Step` → `Advance()` × `StepPacer.Next()` |
| T+47 | trạng thái 16: `sqma.b()` (0x12d0388) → `sqnc.o()` (0x153367c) → `sqmb.v()` (0x1313794): `sqlf.l = (g ≠ 9)`, `B()` destroyall (`x = true`, màn trận thôi vẽ), `sqne.a(sqin.o, sqlf)` gửi `c2s/11`, log "exitGame" | `Run(Leave)`: `State = Gone`, `IBattleStage.Leave` → `BattleController.Left` → `WorldAttack.LeaveBattle` mở lại bản đồ tại chỗ, cùng bản đồ thì dùng lại cảnh ([battle-transition](battle-transition.md#dùng-lại-cảnh); không gửi gói) |

Banner hiện từ T+31 tới T+46: 16 tick = 0,64 s = 24 bước, không bao giờ tới bước 51 (ẩn). Khung theo tick, tuỳ T+31 chạy 1 hay 2 bước
(chẵn lẻ của số tick từ đầu trận):

| Pha | T+31 | T+32 | T+33 | T+34…T+46 |
|---|---|---|---|---|
| T+31 chạy 1 bước | 0 | 2 | 1 | 2 |
| T+31 chạy 2 bước | 0 | 2 | 2 | 2 |

Khoảng 2,4–4,7 s đo được từ `s2c/19` end = 1 tới `c2s/11` = thời gian đòn cuối chạy và chờ hai người rảnh, cộng 47 tick (1,88 s) cố
định; không ngẫu nhiên (suy từ thời điểm gói, chưa đo).

Remake (02/12, nhánh `fix-battle-result`): `Core/Battle/Rules/BattleFlow.cs` (`TryEnd`, `Reward`), `BattleFlowSpec.End` (`PauseTicks` 30,
`LeaveTicks` 15), `FighterMotion.Settled`, `FighterMotion.Die` (luật ≥ 5 động tác, `BattleFighterSpec.MobDownMinMotions`),
`BattleController.TakeEnd` / `ShowEnd` / `FightersSettled`; `ApplyUnits` không còn gọi `Die()`. Thử: `BattleFlowTests`
(`The_end_is_taken_at_T_…`, `The_end_waits_in_idle_…`), `BattleLiveTests.A_killing_blow_waits_…`, `BattleEndTests`.

Chưa làm / còn mở:
- `sqmx.b(true)` đặt `sqll.h = true` (0x11fe8e0), đọc trong `sqll.a_` ở 0x11e7da8 và 0x11f0c34: tác dụng chưa đọc.
- `sqmx.m()` ẩn con trỏ ở **mọi** `d(s)` khi `sqmb.g ≠ 1` (`g` 1 = Bạch Hổ, xem [hết giờ lượt](#hết-giờ-lượt)), remake chỉ ẩn con trỏ lúc lấy gói hết trận.
- Các nổ `sqke` do hiệu ứng kỹ năng `H` dựng (`EffectsLayer.Explode`) và các phản ứng chờ của `SkillCaster` không bị xoá theo `H`.
- Màn hình giữa T+47 và lúc bản đồ về (`sqiq.d(1)` khi có dữ liệu bản đồ).
- **Đầu hàng trong lúc chờ.** Nút Đầu hàng chỉ tắt ở chế độ q 0 (`sqdk.a(ZZI)` 0x3816390: `z1 = w != null && !sqmb.x`, `x` bật ở
  destroyall T+47), nên trong lúc chờ hai người rảnh và suốt T…T+46 nút vẫn bật; OK chạy `sqnd.run` (`d(15)`, `sqnc.o()` exitGame, rồi
  `c2s/40`) ([Hộp Đầu hàng](#hộp-đầu-hàng)). Remake giữ đúng thứ tự đó: `BattleController.Surrender` chỉ chặn khi `_left`, chế độ nút
  theo `_left`; `Finished` đặt ở `TakeEnd` không chặn gì. Gói hết trận chưa lấy (đầu hàng trước T) thì `a48` chưa chạy nên `sqdn` không
  được ghi; remake: `Flow.Reward` (= `BattleController.Reward`) chỉ có từ T, đầu hàng trước T thì không có hộp thưởng. Game khi đó vẫn
  đặt `sqlf.l = (g ≠ 9)` và có thể dựng `sqdn` từ số còn lại của trận trước (`sqlf.D` cần `sqdn.m`, `n` khác null): chưa kiểm.
- **Chờ của kỹ năng.** `sqnc.a46` (0x1532854…0x15334ac): `E = sqmx.a74(…)` (độ dài theo bước `A()`), `E < m` thì `E = m` (`m` = 16 chỉ
  ở lối ra vòng của nhánh 1008, 0x1530024; còn lại 0), `E += 10` (0x1532f3c), rồi `E = sqjv.a(E)` = `E < 1 ? E : (2E + 2) / 3`
  (0x1533364). Giá trị `a74` từng mã và remake (`BattlePacing.CastWait`): [battle-skills](battle-skills.md#chờ-sau-kỹ-năng-sqnca46).

#### Lưới an toàn chờ hai người rảnh

**Bản làm lại, khác game gốc (12/12).** Game gốc chờ hai người rảnh mãi (trước gói hết trận ở đây, và trước kỹ năng:
[battle-skills](battle-skills.md#chờ-hai-người-rảnh-trước-kỹ-năng)). Một hoạt cảnh không bao giờ về đứng yên thì trận treo: server đã
xong trận, client không lấy gói hết trận, không tung kỹ năng, đồng hồ đếm về 0, tự động không đi tiếp, người chơi phải thoát game.
Ngày 12/12 trên production, khoảng 0,6 % trận tự động ở Luyện Ngục (trận tính giờ, đòn quái tới bất cứ lúc nào) và 0,2 % ở bản đồ
thường bị như vậy; nguyên nhân chính là [quái né lúc về chỗ](battle-fighters.md#quái-né-lúc-về-chỗ).

Remake: `BattleFlow.FightersReady` (gọi từ `StartCast` và `TryEnd`) đếm số tick chờ; tới `BattleFlowSpec.End.SettleTicks` (100 tick =
4 s, xa trên mọi đòn thường) thì gọi `IBattleStage.SettleFighters` rồi đi tiếp ngay trong tick đó. `BattleController.SettleFighters`
gửi một báo lỗi Crashlytics mỗi trận (`BattleViewSpec.StuckLog`: động tác, x, chỗ đứng của hai bên) rồi gọi `FighterMotion.Settle`
cho cả hai: về chỗ đứng, động tác `Idle`, bỏ đòn và né đang dở. Thử: `BattleFlowTests.A_fighter_that_never_rests_…`,
`A_skill_waiting_on_a_fighter_that_never_rests_…`, `FighterOverlapTests.Settle_puts_a_fighter_back_home_at_rest`.

#### Kết quả tới lúc hộp VS còn hiện

**Bản làm lại (12/12).** Server bắt đầu trận ngay khi gửi `BattleStart`, nhưng màn trận (`BattleController`, người nghe `Moved`) chỉ
có sau khi hộp VS đóng (khoảng 2 s). Gói tới trong khoảng đó trước đây bị mất: đòn tính giờ (máu lệch), và gói hết trận khi boss bị
người khác giết hay bỏ chạy, hay khi bị đá khỏi trận. Mất gói hết trận thì `RemoteBattleSession.Join` cũng không gửi lượt (trận không
còn ở trạng thái đánh), nên màn trận hiện "chờ" mãi, tự động không đi, người chơi phải thoát game. Remake: `RemoteBattleSource` giữ
các `Moved`/`Turn`/`TurnLost` tới trước `Join` (đặt lại ở mỗi `Started`) rồi giao theo đúng thứ tự lúc màn trận gọi `Join`. Đã có
`Turn` bị giữ (server bỏ lượt đầu của mình lúc hộp VS, ví dụ app ở nền quá giờ lượt) thì `RemoteBattleSession.Join(false)` không báo lại
lượt đầu cũ (trước đây lượt cũ tới sau lượt quái, client đi nước khi bàn còn thiếu nước quái: lệch bàn). Thử: `BattleJoinTests`.

Trận server mở sẵn (tỷ thí NPC, khiêu chiến, xếp hạng) đã nhận (`Challenge` cùng spawn): gói tới lúc hộp VS không chạy ngay mà
`RemoteBattleSession` giữ chung hàng với các gói giữ từ trước khi nhận, `Join` phát lại cả hàng theo thứ tự tới rồi mới báo lượt đầu
(không báo nếu trong hàng có BattleSkip: lượt đầu đã qua). Trước đây gói lúc VS chạy ngay còn gói cũ phát lại sau ở `Join`: lượt lộn
thứ tự, và số thứ tự gói lùi về gói cũ nên nước kế bị server bỏ (hết 15 s chờ). Thử:
`NetBattleTests.Packets_held_before_accepting_and_during_the_vs_box_replay_in_arrival_order`.

#### Gửi không được hay không có trả lời

**Bản làm lại (12/12).** Trước đây `BattleController.SendSwap/SendSkill/SendItem` bỏ qua kết quả gửi: gửi không được (không còn trong
trận, nước trước chưa có trả lời, mất kết nối) thì `BattleFlow` vẫn chờ kết quả mãi; gói trả lời mất (không kết quả, không Notice, không
BattleSkip) cũng vậy. Remake:
- `IBattleStage.Send*` và `IBattleSource.Swap/UseSkill/UseItem` trả `bool`. Nước đổi chỗ gửi không được thì đổi lại như bị từ chối
  (`MoveRequest.Rejected`); kỹ năng, bình gửi không được thì `TryCast`/`TryItem` trả false, giữ lượt, tự đánh không thử lại kỹ năng và
  bình trong lượt đó.
- `RemoteBattleSession`: nước đã gửi quá `RemoteBattleSpec.AnswerWaitTicks` (375 tick, khoảng 15 s) không có trả lời thì đi đường từ
  chối (`Rejected`, nhớ nước ở `_lost` để kết quả về muộn vẫn nhận ra nhờ seq). Lời thách đấu cũng có hạn đó khi server báo từ
  chối bằng Refused (giao thức 19): không có BattleStart hay Refused thì đóng hộp VS.
- Server giao thức 19 từ chối bằng Notice rồi Refused mang opcode (games/README.md#lời-từ-chối-của-server): chỉ Refused đúng opcode
  của yêu cầu đang chờ (Challenge, BattleMove, BattleSkill, UseItem) mới là từ chối, báo ngay; Notice của việc khác không còn làm
  client trả nước lại khi kết quả về chậm. Refused thì nước chắc chắn không được đi nên không nhớ ở `_lost`.
- Tự đánh gửi không được `BattleFlowSpec.Auto.MaxSendFails` (3) lần liền nhau thì thôi thử tới khi có lượt (`OnTurn`) hay kết quả
  mới (`OnResult`), để lúc mất kết nối không đổi viên rồi đổi lại mỗi giây; người chơi vẫn đi tay được. Bình máu tự đánh chọn mà gửi
  không được thì không tính là đã uống (`PotionsTaken` trả lại một bình).
Thử: `BattleFlowTests.A_swap_that_cannot_be_sent_…`, `A_skill_or_potion_that_cannot_be_sent_…`,
`Auto_stops_trying_after_repeated_failed_sends_…`, `NetBattleTests.A_move_with_no_answer_at_all_…`.

#### Lỗi giữa tick trận

**Bản làm lại (12/12).** `BattleFlow.ApplyActive` ghi hết trận (`Ended`, `Won`, `_end`) trước mọi lời gọi màn và tự đánh, nên một lỗi
ném ra lúc áp kết quả cuối không làm mất gói hết trận: Idle tick sau vẫn `TryEnd`. Trên máy (không phải Editor),
`BattleController.Step` bắt lỗi của nguồn và của máy trạng thái riêng từng phần, ghi log và báo Crashlytics lần đầu (lần sau chỉ một
dòng cảnh báo) rồi chạy tiếp
phần còn lại của tick (hình, đồng hồ); trong Editor và test lỗi vẫn ném ra. Thử: `BattleFlowTests.The_end_is_kept_when_applying_…`.

#### Dữ liệu gói hết trận

`sqpv.a53` (0x18cdac4) nhận `won` (byte) và `seq`, đọc tiếp bốn `i32` rồi `n` cặp; ghi vào `sqsz` (0x18cedec…0x18cf73c). Gán đọc → ô
theo thanh ghi: lần đọc 1 → `w28` → `w`, 2 → `[sp, 0x14]` → `y`, 3 → `[sp, 0x10]` → `x`, 4 → `w22` → `n`; `z = 0` (`stur wzr`
0x18cf330) [bin-native, giả lập `result/scripts/sqpv_a53.py`].

| Thứ tự | Kiểu | Ô `sqsz` | `sqnc.a48` ghi | Remake `BattleReward` (`Core/Battle/Rules/BattleResult.cs`) |
|---|---|---|---|---|
| — | byte | `v` (won) | `sqnc.i = won`; `sqdn.o = (won == 1)` | `Won` |
| 1 | i32 | `w` (EXP) | `sqdn.k = won == 1 ? w − x : 0` | `Exp`, `Gain` |
| 2 | i32 | `y` (tiền) | `sqdn.l = y` | `Money` |
| 3 | i32 | `x` | `sqdn.q = x` | `Bonus` |
| 4 | i32 | `n` | — | độ dài `From`, `To` |
| 5… | `n` × (i32, i32) | `A[k]`, `B[k]` | `sqdn.m = A`, `sqdn.n = B` | `From`, `To` |
| — | — | `z = 0` | `sqdn.p = z` | `Extra` (luôn 0 từ gói này) |

`z`: REA mù ghi `z = sz.c` (số thứ tự của gói nước đi). Giả lập lại 02/12 (`result-blind/emu/pv.py` với `seq` 0 và 55): `seq` vào
hàm dựng `sqsz(seq, 8)` (`sqsz.c`, jadx `sqsz.java:121-132`), còn `z` luôn 0 (`stur wzr` 0x18cf330 không rẽ nhánh); `w69.py` cho
`a48(…, z, A, B)` nhận đúng ô `z` (126), không phải `c` (77). Vậy `sqdn.p = 0` và `Z = R + p = R`.

Gói mẫu `01 00000008 00000004 00000000 000000f9 …`: EXP 8, tiền 4, x = 0, n = 249 (ghi chép cũ "7 byte + u8 n" là `x` + `n`).
Remake: **một** mô hình `BattleReward` cho cả gói và hộp thưởng: `BattleMessages.Reward(won, PacketReader)`, `MoveResult.Reward`,
`BattleFlow.Reward` (lấy lúc T), `BattleController.Reward` (= `Flow.Reward`), `BattleScreen.OnLeft` → `ShowResult` →
`ResultDialogView` / `ResultDialogModel` (`Q = Gain`, `S = Bonus`, `Z = Money + Extra`, `K`/`L` từ `From`/`To`), xem
[battle-ui](battle-ui.md#dữ-liệu-của-hộp).

#### Nhịp bước của hình (`sqjv`)

- Một tick 40 ms, `sqmb.e_()` (0x1308dcc): `sqnc.p()`, `sqnc.a()` (máy trạng thái), rồi `sqmx.j()` (0x13fe63c) [bin-native, giả lập].
- `sqmx.j()` gọi `sqmx.A()` (0x1407844) đúng `n = M.a()` lần, `M` là `private final sqjv M = new sqjv()` (jadx `sqmx.java:134`, một cái
  mỗi trận). Giả lập `sqmx.j` với `M.a()` ép 1, 2, 3: `A()` chạy 1, 2, 3 lần.
- `sqjv.a()` (0x10386a0): `n = (c + 3) / 2`, `c = (c + 3) % 2` (jadx `a = 3`, `b = 2`). Giả lập `c` 0 → trả 1 (c = 1), 1 → 2 (c = 0),
  2 → 2, 3 → 3 … (`result-blind/emu/jv.py`). `c = 0` lúc dựng nên dãy là **1, 2, 1, 2 …**: 3 bước mỗi 2 tick, tick đầu trận 1 bước.
- Mỗi tick, ngoài `A()` (trace `sqmx_j37`): `sqbl.a_` (bàn), `sqex.a_` (con trỏ, lướt, mũi tên), `o.sqc.a` (ánh chớp khung `y`), `F` (`sqel` combo), `R` (`sqeu` số nổi),
  `E` (`sqop` biểu tượng trạng thái), `J` (`sqdp` gợi ý); sau `A()`: `O`, `P` (`o.sqd` biển lượt), `sqcz` (đồng hồ), `sqch` (chat),
  `sqdg`.
- <a id="viên-cờ-trong-trạng-thái-kỹ-năng"></a>**Viên cờ trong trạng thái kỹ năng (`sqmx.N`).** `j()` gọi `M.a()` **một** lần ở đầu
  (0x13fec1c), rồi đọc `N` (0x13fee68): `N` đúng thì `sqbl.a_` (mọi viên) chạy **n = `M.a()`** lần, đúng cùng n với `A()` (1, 2, 1, 2);
  `N` sai thì một lần. Con trỏ `sqex`, ánh chớp `y`, combo, gợi ý `sqdp` vẫn một lần mỗi tick (giả lập `mxj.py` với `M.a()` = 2, 1 và
  `N` = 1, 0: `sqbl.a_` 2, 1, 1 lần, `sqex.a_` một lần, `A()` 2, 1, 2 lần). Bản cũ của dòng này ghi "hai lần mỗi tick": sai, là n lần.
  - Ai ghi `N`: chỉ `sqmx.a(Z)` (0x140d24c, một `SetBooleanField N` ở 0x140d460). `sqnc.d(s)` gọi `sqmx.a(s == 11)` ở cuối mọi nhánh
    (0x14cb5e0; giả lập `d_all.py` cho s = 0, 3, 4, 5, 7, 9, 10, 11, 15, 16, 19, 20: chỉ d(11) truyền 1). Vậy `N` đúng **đúng trong
    trạng thái 11**: bật ở tick vào 11, tắt ở tick rời 11 (sang 5 hay 3, `sqjr.j ≥ 1`), và `j()` của chính tick đó đã dùng giá trị mới
    vì `sqnc.a()` chạy trước `sqmx.j()` trong `sqmb.e_`.
  - Trạng thái 11 của game là `BattleState.Skill` (= 11) của remake: game vào 11 từ `sqnc.a45` ("receive skill affect", `mov w8, 0xb`
    0x1528178, `d(11)` 0x1528258) khi xử lý kết quả kỹ năng ở trạng thái 15; remake vào `Skill` từ `RunIdle` (trạng thái `Idle` = 15)
    khi kết quả đang chờ có `Skill > 0`, và rời sang `Clear` (3; game 3 hoặc 5, cả hai tắt `N`). Remake: `BattleFlow.PacedPieces`
    (`State == Skill`), `BattleController.Step` gọi `BattleStage.Step(Flow.PacedPieces)`; `BattleStage.Step` lấy `n = Pacer.Next()`
    trước, chạy `BoardView.StepPieces()` n lần (hoặc một lần), rồi `BoardView.StepMarks()` (ánh chớp, con trỏ, gợi ý) một lần, rồi
    `Advance()` n lần.
- Mỗi bước `A()` (trace `sqmx_A38`): `G` (`sqdc`), `H` (`sqc`), `I` (`sqld`), `U` (`sqef`), `V` (`sqei`), rồi `sqll.a_()` (0x140cd1c:
  hai người, bộ đếm `e`, cổng giữ thanh, ba thanh mỗi bên, tia `j`, `k`), rồi `L.a_()` (0x140d01c, banner `sqdt`).
- Remake trước 02/12: mọi thứ một bước mỗi tick, không có `sqjv`. Nay: `Core/Battle/Rules/StepPacer.cs` (`BattleFlowSpec.Pace` 3/2).
  `BattleStage.Step()` (mỗi tick): rung màn, `Board.Step`, `EffectsLayer.StepTick` (số nổi, combo, sao), `BuffIcons.Step`, rồi
  `Advance()` × `StepPacer.Next()`, rồi biển lượt. `BattleStage.Advance()` (một bước `A()`): `EffectsLayer.Step` (tinh thể, chùm hạt,
  nổ `sqke`), `SkillCaster.Step` (hiệu ứng kỹ năng, `SwordEffect`, phản ứng chờ), hai `FighterView.Step`, `HitCount`, cổng giữ và ba
  thanh, `Sparks`, `ManaSparks`, `EndBannerView.Step`. Vậy hai người, thanh, tia, hiệu ứng kỹ năng chạy nhanh gấp 1,5 so với bản cũ;
  các thử tính theo bước `A()` gọi `BattleStage.Advance()`, `BattleStage.Steps` đếm tổng số bước.
- Phần thêm từ `a2ddaeb2`, xếp theo binary (rebase 02/12):

  | Phần remake | Lớp game | Ở đâu | Remake |
  |---|---|---|---|
  | `BoardFlash` (ánh chớp khung) | `o.sqc` = `sqmx.y` | `j()`: `y.a()` trước `A()` (trace `sqmx_j37`) | mỗi tick, `BoardView.Step` |
  | Con trỏ và lướt con trỏ quái, mũi tên gợi ý | `sqex` (`sqmx.B`, con trỏ), `sqdp` (`J`, mũi tên gợi ý 9241) | `j()`: `B.a_()`, `J.a_()` trước `A()` | mỗi tick, `BoardView.Step` |
  | Bong bóng chat `BattleBubble` | `sqch` (`S`) | `j()`: `S.a_()` sau `A()`, sau `sqcz` | mỗi tick, `Chat.Step` cuối `BattleStage.Step` |
  | Sao combo `ComboStars` | `sqel` (`F`) | `j()` trước `A()` | mỗi tick, `EffectsLayer.StepTick` |
  | Thú cưng trong trận `BattlePet` | `z.sqc` (`sqeb.P`) | `sqeb.a_()` (0xb53794) gọi `P.a()` ở 0xb59458 (hàm lấy trên `com.mh.z.sqc`; 0xb59b38 sau đó là `sqnn.a()`, chữ trên đầu); `sqeb.a_` chỉ chạy trong `sqll.a_` ← `A()` | mỗi bước `A()`, `FighterView.Step` trong `Advance` |
  | Biển lượt `O`/`P` | `o.sqd` | `j()` sau `A()` | mỗi tick |
- Rung màn và rung máy đếm theo **tick**, không theo bước `A()` [bin-native]: bộ đếm rung màn `sqaf.q` giảm trong `sqaf.j_()` 0x75b420
  (ghi ở 0x75bb30, độ lệch từ `sqnf.a`/`b`, 20 tick, biên 7), rung máy `sqdb.b()` gọi ở 0x75c554, cả hai **trước** lượt trận;
  `sqla.k()` 0x10d93fc chỉ dời camera khi vẽ. Chuỗi mỗi tick: `sqla.render` 0x10e3fc8 → `sqes.a(F)` 0xbdbbe0 (bước 0,04 s, tối đa 2
  bước một khung, khung tối đa 0,25 s) → `sqla.l` 0x10ebd84 → `sqaf.j_` → `sqai.g` 0x7ae890 → `sqlf.j` 0x113c9e8 → `sqft.e_` 0xcd6080
  → `sqfs.a` 0xc967d4 → `sqiq.e_` 0xeabd64 → `sqmb.e_` 0x1308dcc (một lần) → `sqnc.p`, `sqnc.a`, `sqmx.j` → `sqjv.a()` × `A()`.
  Game cũng tự đổi độ dài hiệu ứng kỹ năng sang tick bằng `sqjv.a(int)` 0x1038ff4 = (2i + 2) / 3 (chỉ `sqnc.a46` 0x1533364 gọi).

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
| Đầu hàng | `c2s/11` (nạp bản đồ trong exitGame) rồi `c2s/40` | [05#c2s-40](events/05-battle.md#c2s-40), [Hết trận](#hết-trận) |
| Về bản đồ | `c2s/11` → `s2c/11` → `c2s/43` | [05#sau-trận](events/05-battle.md#sau-trận) |

## Bố cục màn trận

Đơn vị: số nguyên `sql`/`sqfk` là toạ độ kiểu J2ME (y xuống); số của `com.g.t.sqad` là stage scene2d (y lên, cao 500).

### Kiểm lại bằng binary (30/11 tối)

Mọi giá trị dưới đây chạy hàm native thật trong trình giả lập unicorn (`.claude/skills/mock-ui/scripts/jni/emu/`, đối tượng giả, mã
thật) hoặc đọc bằng `jni/trace.sh`. Đối chiếu bằng `captures/battle-video-2026-11-30/s0.png`.

**Ảnh `s0.png` chụp khi thanh "Bảng ghép" đang ở 50 %.** Mặc định thanh là 100: `o.sqo.a3` (0x1cd967c) trả `100` khi chuỗi lưu
là `null` (`IsSameObject(str, null)` → `mov w19, 0x64`), còn `sqlr.e25` (0x12a3ad8) gọi `sqlr.a(cổng, khoá, 50, 300)`. Ở 50 % thì
`u = round(48·0,5) = 24`, và mọi vị trí đo trên `s0.png` khớp công thức với `u = 24`: vùng ô (438, 189, 192, 192) tâm (534, 285),
khung bên trái/phải từ 217 / tới 851, đáy mây khung trên y 197, đĩa đồng hồ tâm (534, 148). Hệ số "0,56" ghi ở
[battle-video](battle-video.md) là do thanh này, không phải hệ toạ độ khác. Remake mặc định 100 % như game; ở 100 % bàn to gấp
đôi `s0.png` (u = 48). So sánh ở 50 %: `scratchpad/audit-battle/cmp-s0-50.png` (mock `battle:50` chồng lên `s0.png`, không lệch).

| Phần tử | Remake trước | Binary (địa chỉ) | Đã sửa |
|---|---|---|---|
| Nền | `bkplay` cỡ gốc, căn giữa ngang, đáy chạm đáy | `sqlm.a2` 0x1208b88 → `sql.a39` 0x2584a14: phủ kín, `s = max(W/tw, H/th)`, cỡ `(tw·s, th·s)`, căn giữa; 1068×500 → 1068×596,6 tại y −48,3. Ảnh `bkplay` khi `sqmb.s == 0`, `bkplay_arena` khi khác (`sqlm.a3` 0x120d05c) | có |
| Ô cờ (checker) | đen α 0,45 / 0,30 | `sqmx.d31` 0x13f1ff4: 64 ô đen `sql.a(0, α)` ở `(p.a + c·u, p.b + r·u, u, u)`, `α = sqmx.A` = 128/255 khi `r + c` chẵn, 179/255 khi lẻ (clinit 0x149d698) | có |
| Khung bàn | `mb_board_frame` lố ra 7, lề 9 mảnh 16 | `sqmx.e32` 0x13f35a8: 9 mảnh `sql(sqc, 21, 21, 21, 21)`; hình `(p.a − d, p.b − d, p.c + 2d, p.d + 2d)`, `d = round(11,62·kẹp(u/sqmx.d(), 0,75; 1,5))` (`o.sqo.c8` 0x1cdb4ec): u 48 → 12, u 24 → 9, u 56 → 14. Ảnh `mb_board_frame_red` khi `sqex.a()` (= `sqex.g`, màu con trỏ, 0xbfe64c) ≠ 0, tức từ lượt quái tới lần chạm chọn tiếp của mình (`sqmx.a43` gọi `sqex.b(0)`) | có |
| Thứ tự vẽ | ô cờ cùng nhóm với viên (trên khung); biển lượt dưới nhân vật | `sqmx.a40` 0x140d550: nền → ô cờ → khung → viên (trong phép phóng `u/42`) → con trỏ, vòng chấm, gợi ý → `sqll` (nhân vật + khung bên) → biển `O` rồi `P` → hiệu ứng, hạt → đồng hồ → số nổi → banner hết trận | có |
| Khung bên: loại | `TallPanel` mở | `sqll.a28` 0x11df098 truyền độ rộng nội lực ≥ 0 → luôn `bhud_panel_tall` 207×60; tham số giờ luôn −1 → hàng ba luôn là **nộ** | có |
| Khung bên: thanh mỏng | hàng 49 / 65 (đo), thanh kéo giãn | `o.sqa.a1` 0x1c8c2b8: máng `bhud_mp_trough` / `bhud_power_trough` ở `(x + 12, y + 49)` / `(x + 12, y + 65)`, thanh `(x + 14, y + 51 | 67)` **cắt** (không giãn) theo độ rộng px | có (Image Filled) |
| Khung bên: máu | rộng theo tỉ lệ | `o.sqh.a1` 0x1cbdaf0: `w = hp ≤ 0 ? 0 : max(12, ⌊177·hp/max⌋)` | có |
| <a id="chữ-máu-khung-bên"></a>Khung bên: chữ máu | không có | `o.sqa.a1` 0x1c8c2b8: cờ thứ 13 (`[x29, 0x80]`, kiểm 0x1c8e810, bỏ qua 0x1c8e820) bật thì gọi `o.sqa.a5(sql, x, y + 29, hp, max)` (0x1c8e954). `sqll.a28` truyền cờ từ `[sp, 0x54]` (0x11e3620; `[sp, 0x6c]` 0x11e3638 là cờ thứ 12) = `!(sqmb.q && sqcc.U)` của bên đó (giả lập `fix/emu/a28*.py`: trận thường `sqmb.q` = 0 → luôn bật; Bạch Hổ `q` = 1 thì tắt cho người có `U`). `a5` (0x1c95518, `oa5.py`): `max(0, hp)`, `max(0, max)`, chuỗi `o.sqh.a(JJ)` (0x1cbeef4) = `hp + "/" + max`, phông `sqey.t` (chelthmbd14, trắng viền đen), `sqd.a(…, x + 103, round(y + 38 + v − 4), 1)` (0x1c95d98, giữa ngang). `hp`, `max` = `sqoy.a()`/`b()` = `e` (đang chạy), `g` (tối đa) của thanh máu. `v` = `sqv.a(sqd)` (0x1d06070) = `ascent + (yoffset + height/2)·scaleY` của chữ `0` = **−5,25** với chelthm 14 (giả lập 14/12 với `chelthm.fnt`), nên đối số y = y + 29; `sqd.a(sql, …, III)` (0x6ca8fc) vẽ ở `H − y − 4` trục lên, tức **hạ thêm 4**, bù đúng số −4: **tâm chữ số theo công thức ở y + 38,25**, giữa máng máu (29 + 18/2 = 38); các hàm vẽ sau đó (`sqg.a` 0x256b8f4, 0x256bbf8) không cộng thêm gì vào y. Bản trước quên phần hạ 4 nên đặt tâm dòng ở y + 34, số máu đè viền trên (người dùng báo 14/12). Đo cùng một cách, tâm chữ số so với tâm thanh máu: máy thật (`captures/arena-2026-12-04/kc-tran.png`) −1,16 đơn vị, remake cũ −3,94, remake đặt y + 37 là −1,39. ❓ Máy thật cao hơn công thức khoảng 1 đơn vị, chưa rõ vì sao; remake lấy y + 37 theo ảnh máy; `sqmb.q`/`sqcc.U` remake chưa có nên luôn hiện | có (03/12: `SidePanelView` "Hp Text", `BattleGeometry.HpText`, `BattleLayoutSpec.Side.HpTextX/HpTextMid`) |
| Khung bên: tên, số cấp | chữ trắng không viền | `o.sqa.a6` 0x1c95f9c (trace): số cấp `com.a.sqd.n` = `azukibd16` (trắng, viền đen), tên vẽ bằng `com.a.sqd.t` = `chelthmbd14` (trắng, viền đen; lời gọi `a(sql, chuỗi, x, y, 135, căn, "...")` có bên nhận `t`). Khớp `s0.png`: tên và số đều trắng viền đen dày | có (viền đen) |
| Khung bên phải | chỉ lật nền | ma trận lật quanh `x + 103,5` bọc nền **và** cả ba thanh; chỉ chữ vẽ không lật | có |
| Chỗ đứng nhân vật (chỗ 2, 5) | `BattleGeometry.Spot` | giả lập `sqll.layout8` 0x11bb1b4: (232, 420), (860, 420) ở 1068×500, u 48, bậc 2 (fork B) | đúng sẵn |
| Đồng hồ | tâm `(W/2, by − 41)` | `sqmx.z36` 0x13fc288 → `sqcz.a_(cx, cy)`: khi `u ≤ (H − 109)/8` (`o.sqo.d9` 0x1cdb92c) `cx = p.a + p.c/2`, `cy = round(p.b − 2 − 39,5)` (`o.sqb.h`); không thì `cx = p.a − 92 + 39`, `cy = max(p.b − 16, 48) + 92 + 39` (`o.sqo.c12/d13`) | có (thêm nhánh bên trái) |
| Cột nút trái | 4 nút, x 34,5, y đo 150 / 225,5 / 300,9 / 377,3 | `com.g.t.sqdk`: **3 ô**, mã `{3000, 3001, 3002}`; x trái `round(8 + P)` (`sqdk.a(IFZF)` 0x3819220, `P` = lề an toàn); đáy (y lên) `sqdk.g = {248, 172, 96}` (clinit 0x3819c20) → đỉnh y xuống 200 / 276 / 352 ở H 500; ảnh 52×52 | có |
| Nút Tự chơi | nút thứ 4 riêng ở trên | ô 0 đổi `battle_manual` + "Tự chơi" thay Kỹ năng khi `com.mh.a.sqa.c()` (tự đánh trên bản đồ, 0x19ad780) đúng, luôn sáng (`sqad.a10` 0x368f1c0). Remake: cờ `BattleStart.AutoFight` | có |
| Chữ dưới nút | tâm thấp hơn tâm nút 34 (đo) | `com.a.sqd.a(Batch, chữ, x + 26, y + 2, căn 1)`: tâm x nút, mép trên dòng chữ ở **đáy nút + 2 (y lên)**, tức y xuống `H − đáy − 2` = 250 / 326 / 402; `azukibd16` | có |
| Nút tắt | chỉ đổi ảnh | ảnh `*_disabled` và màu chữ (0,62; 0,62; 0,62) (`sqad.h`) | có |
| Chat / Cài đặt / Xếp hạng | Cài đặt đo (W − 79, 22,5 tâm) | `sqad.layout3` 0x3683964 (giả lập 03/12 `fix/emu/adl.py`: `sqo.g` = false là màn ngang; nhánh `sqo.g` = true, màn dọc, mới ghi `j = (0, −18, 52, 70)` ở 0x36844f4): Chat `j = (W − 149, H − 44, 44, 44)`, Cài đặt `l = (j.x + 48, …)`, `i-rank` `k = (j.x − 48, …)` chỉ khi `sqmb.b()`; đỉnh y xuống 0 | có |
| Biển lượt, "Còn N lượt" | tâm `(W/2, H/2 − 15)`, tỉ lệ 1, không nền | `o.sqe.a1` 0x1cac800: tâm **giữa bàn** `(p.a + p.c/2, p.b + p.c/2)`; tỉ lệ `kẹp(u/52; 0,6; 1,3)` (`o.sqd.a(I)` 0x1ca9c08) cho hai biển lượt, `kẹp(u/52; 0,8; 1,3)` (`o.sqd.b(I)`) cho biển khác × thanh "Chữ thông báo" (`o.sqo.a(I)`, mặc định 100 %) × nhịp phóng; trước ảnh một **dải đen** α 0,45 × độ đục, rộng `p.c`, cao 1,6 × cao ảnh đã vẽ, hai mép mờ dần trong `max(2, round(0,09·p.c))` (`o.sqe.a6` 0x1cb5fac) | có |
| Banner hết trận | `(W/2, H/2 − 15)` | như cũ (`sqmx.i` 0x13fa33c) | đúng sẵn |
| Đổi cỡ màn giữa trận | cỡ ô cố định lúc mở | `sqmb.g()` 0x130bff0 chạy lại `sqmx.i()` (bàn, khung bên, chỗ đứng, đồng hồ, banner); nền, ô cờ, khung, biển đọc `p`/`sqfr` mỗi khung. Remake: `BattleStage.Layout` chạy lại khi cỡ stage, thanh "Bảng ghép" hoặc lề an toàn đổi | có |
| Hộp Kỹ năng / Túi đồ | 300×222 / 323×200, giữa màn | `sqv.a1` 0x287f5e8 300 × 222; cả hai `sqau.a(Window, Stage, Actor)` căn giữa | đúng sẵn |

### Nền

- `sqlm.a2` (0x1208b88) nạp cả `bkplay` 1074×600 và `bkplay_arena` 1074×600; `sqlm.a4` (0x120d6a4) dùng `bkplay_v` 512×512 và
  `bkplay_arena_v` 512×512 (màn dọc) cùng tấm nền bàn `mb_panel_fill` 96×96, `mb_panel_top_end` 56×25 (`mb_panel_top_mid` 4×25 có
  trong bảng ảnh) [bin-native]. Chọn bản thường hay `arena` theo byte tĩnh **`com.f.sqa.j`** (0x1209b6c, `cbz` 0x1209b94: 0 →
  một nhánh, khác 0 → nhánh kia), cũng là byte truyền vào hàm dựng `sqll`; không có mã bản đồ nào trong hàm, nên nền **không**
  theo bản đồ [bin-native]. Byte quyết định là `sqmb.s` (REA tĩnh 03/12): bộ đọc `s2c/22` (`sqpv.k` 0x18af1b8) đọc sau khối bàn
  byte lượt (`sqmb.p`), byte `q`, rồi byte `s`: khác 0 thì dùng, bằng 0 thì `s = (mã bản đồ == 28)` (0x18b19e4), ghi ở 0x18b1cb8;
  `sqlm.a3` (0x120d05c) chọn `bkplay_arena`/`bkplay` theo đó. `com.f.sqa.j` chỉ được ghi trong `com.f.sqa.o` (0x24b0d74, nhánh màn
  ngang ghi 0). Cả 9 gói `s2c/22` đã bắt (quái thường, Bạch Hổ) có byte `s = 0`. Gói xem trận Đấu Trường (DT1 04/12, kiểu trận 9) cũng
  có `s = 0`, nhưng ở M29 (thứ tự 28) nên client tự chọn `bkplay_arena`; màn hình khớp ([20-dau-truong](events/20-dau-truong.md#xem-trận)). Remake
  (05/12): `BattleStart.Arena` đặt khi vào trận lúc đang ở M29 (`WorldAttack.EnterBattle`, `ArenaSpec.Map`), `BattleStage` dùng
  `bkplay_arena` / `bkplay_arena_v`; từ 14/12 bỏ cờ này và cả bốn ảnh `bkplay*`, thay bằng [nền theo bản đồ](#nền-theo-bản-đồ-remake).
- <a id="nền-nhuộm"></a>**Nhuộm theo giờ** (REA tĩnh 03/12): `sqfe.k = false` (clinit 0xc4e1cc) nên `sqlm.a2` đi nhánh `b = 0`, gọi
  `sqlm.a5` (0x1210ef8) = `sql.b(sqks.a(sqst.a()))`: nền nhuộm cùng màu với bản đồ theo giờ trong ngày, không xét cấu hình máy; `a6`
  trả màu trắng sau khi vẽ (giả lập `captures/evidence-static-rea/sr-board/s/lm_a2.py`). Remake: `BattleStage.TintBackground` với
  `DayNight.BackdropTint(giờ, HudPrefs.TimeOfDay, true)` mỗi lần vẽ; trước 03/12 nền không nhuộm.
- <a id="nền-theo-bản-đồ-remake"></a>**Nền theo bản đồ (remake, khác game gốc; chủ game chọn 14/12).** Game gốc chỉ có hai nền ở trên, không theo
  bản đồ. Remake có 21 cảnh riêng: bảng bản đồ → cảnh ở `BattleSceneSpec.ForMap`, ảnh ở `GameAssets/battle/scenes/` (`X.jpg` 2148×1200 màn
  ngang, `X_v.jpg` 1024×1024 màn dọc), mỗi cảnh một `Content/BattleScene*.asset`. Chỗ đặt và cách phóng ảnh như hai nền gốc.
  - M34 Bích Hải Đảo dùng chung cảnh bờ biển của Cổ Phong (`Coast`); M33 Vạn Độc Trạch có cảnh đầm lầy riêng (`Swamp`).
  - Bản đồ mới chưa khai cảnh (hay không biết bản đồ) dùng cảnh làng. Nạp cảnh lỗi thì nền một màu `BattleSceneSpec.Missing`, trận vẫn đánh được.
  - Bốn ảnh gốc `bkplay`, `bkplay_v`, `bkplay_arena`, `bkplay_arena_v` đã xoá khỏi project và `BattleArt` (chủ game, 14/12; xem lại: `git show 050855da:games/Assets/GameAssets/unclassified/bkplay.png`).
    App bản cũ đọc chung dữ liệu tải sau nên đời dữ liệu tăng lên `g3` (games/README.md, mục Dữ liệu tải sau).
  - Cảnh tải về cùng các bộ ảnh khác nhưng không nạp sẵn: mở bản đồ thì `GameContent.Prepare` nạp nền cảnh của bản đồ đó và bỏ cảnh trước khỏi bộ nhớ.
  - Nhuộm theo giờ như nền gốc, trừ các hang (M15, M18–M24): `BattleSceneSpec.FollowsDayNight`.
  - Vẽ ảnh: `design/ui-art/battle-bg/` (prompt Codex, script). Xem trong UiMock: `battle-map:<mã bản đồ>`.
  - Trận trong tháp (Vượt Tháp): 12 phòng nhiều màu, thảm và cột nằm ngay dưới bàn, nên ở màn ngang ô bàn đục hơn các bản đồ khác (đen 205 và 230 thay
    cho 128 và 179, `BattleLayoutSpec.Frame.TowerEvenAlpha`, `TowerOddAlpha`); ô đánh dấu viên Đỡ, Phản cũng tối và gần kín (`BattleTrialSpec.GuardCell`,
    `CounterCell`). Người chơi báo nền bàn "trong suốt, khó nhìn" 31/12. Màn dọc vốn đã kín.
- `sqlm` có hằng `d = 0.76f` (`com.mh.sqlm`, dùng trong `a4`) [bin-Java, bin-native].

### Khung và ô bàn

Xem bảng [Kiểm lại bằng binary](#kiểm-lại-bằng-binary-3011-tối): ô cờ đen hai độ đục, khung 9 mảnh lề 21, lố ra `d` theo tỉ lệ
ô, đổi sang `mb_board_frame_red` theo màu con trỏ. `sqlm.a4` (`mb_panel_fill`, `bkplay_v`) chỉ chạy ở màn dọc.

### Ánh chớp khung

- `sqmx.y` = `com.mh.o.sqc` (trường `b` = tick, `c` = bên, cả hai mặc định 0): tạo cùng `sqmx` nên **chớp ngay từ đầu trận**. `sqc.b(bên)`
  (0x1ca1538) chỉ chạy lại (`b = 0`, `c = bên`, trả true) khi bên khác `c`; `sqmx.f33` gọi `y.b(bên)` mỗi lần vào trạng thái 7. Độ đục
  `c()` theo tick: 1,0,1,0,1,0,1,0,1,0,1,0,⅓,⅔,1,0,⅓,⅔ rồi 0 (18 tick, `a3` 0x1ca1c34 đếm, `c5` 0x1ca25b4) [bin-native, giả lập
  `fix03emu/sqc.py`].
- Vẽ `sqmx.e32` (0x13f35a8, giả lập `e32.py`): theo màu con trỏ (`sqex.a()`), bên 0 khung `u` = `mb_board_frame`, chớp `w` =
  `mb_board_frame_flash`; bên khác `v` = `mb_board_frame_red`, `x` = `mb_board_frame_red_flash` (clinit `sqmx` 0x149d698 + clinit
  `q.sqh`: `eQ`, `eR`, `eX`, ô kế, lề 21). α = 0: chỉ khung; 0 < α < 1: khung rồi chớp α; **α = 1: chỉ chớp** (bỏ khung).
- Remake (01/12): `BoardFlash` (`Core/Battle/Presentation/BoardFx.cs`), `BattleBoardSpec.Flash`, `BoardView.Flash(bên)` từ `BattleController.ShowTurn`.

### Bàn cờ

- Lưới `sqbl`: 8×8 ô, khung 336×336 [bin-Java], tức 42 mỗi ô; `sqmx.m = 42` và `o.sqb.O = 42` [bin-Java].
- Viền ô: `mb_board_frame`, `mb_board_frame_red`, `mb_board_frame_flash` (52×52) nạp trong `special_clinit` của `sqmx`;
  `mb_board_frame_red_flash` cũng có trong bảng ảnh [bin-native]. `o.sqd.p = 52.0f`, `o.sqb.P = 52` [bin-Java].
- Hàm hình học của `com.mh.o.sqb` [bin-native, đọc từ disassembly]: `a(a, b) = 207 − (a + b)` (0x1c9d0fc); `b(a, b) = a + b + 14`
  (0x1c9e558); `c(x) = x − 221` (0x1c9e4dc); `c(a, b) = (a − 8·b) / 2` (0x1c9f1a0), cũng là `f(a, b)` (0x1c9fac0);
  `g(a, b) = a − 8·b − 110` (0x1c9fb4c); `g(x) = x / 42.0` (0x1c9ec64); `h(x) = x − 2 − 39.5` (0x1c9f4a4); `i(x) = (8·x − 360) / 2`
  (0x1c9f538); `j(x) = 8·x + 6` (0x1c9fbd0); `a() = 6`; `l(x) = x − 213`; `m(x) = x − 96`; `n(x) = o(x) = x − 110`;
  `p(x) = x − 134` (0x1ca00dc); `q(x) = x − 3`. Thêm [bin-native]: `d(a, b) = round((a − 8b − 92,62)/2 + 81)` (0x1c9f22c);
  `d(y) = max(y − 16, 48)` (0x1c9e5dc, qua `o.sqo.b`); `e(y) = d(y) + 84` (0x1c9e800); `f(H) = min(56, (H − 109)/8)`
  (0x1c9ea28); `e(W, H) = max(36, min(52, (H − 520)/8, (W − 84)/8))` (0x1c9f5c8); `a(x, y, f) = y + round((x − y)·f)`
  (0x1c9ecf4); `b(x, y, f) = y + (int)Math.?((x − y)/f)` (0x1c9ef48, floor hay ceil: Còn mở); `a(x) = 9x − 1` (0x1c9da14);
  `b(x) = 21x − 2` (0x1c9db74).
- **Cỡ ô trên màn `u`** = `sqmx.u()` (0x13e5a08) = `max(1, min(e(), round(d()·s/100)))` (`o.sqo.c7` 0x1cdaffc) [bin-native]:
  - `s` = thanh "Bảng ghép" (%): `sqlr.e(Z)` (0x12a3ad8) đọc khoá `match_board_land|port`, kẹp [50, 300], **mặc định 100**
    (`o.sqo.a(String, II)` 0x1cd967c, `mov w19, 0x64`).
  - `d()` (`sqmx.d` 0x13e3c3c, cỡ ô ở 100 %): ngang `o.sqb.f(H) = min(56, (H − 109)/8)`; dọc `o.sqb.e(W, H)`.
  - `e()` (`sqmx.e` 0x13e457c, cỡ ô tối đa): ngang `max(1, min(⌊(H − 31,24)/8⌋, ⌊(W − 2P − 458)/8⌋))` (`o.sqo.b4` 0x1cd9ee0),
    `P = squ.b()` (0x25e44c4) = lề an toàn đọc từ `getSafeInsetLeft/Right`; dọc `max(o.sqo.a(W, H), d())` với
    `o.sqo.a(W, H) = max(1, min(⌊(W − 27,24)/8⌋, ⌊(H − 460)/8⌋))` (0x1cda54c).
  - Mức tối đa thanh "Bảng ghép" `sqmx.f()` (0x13e5550) = `max(100, 5·⌊⌊100·e/d + 0,0001⌋/5⌋)` (`o.sqo.b6` 0x1cdabb0).
- **Góc trên-trái bàn trên màn** `sqmx.v()` (0x13e6500) [bin-native]:
  - ngang (`sqo.g` false): `x = o.sqb.c(W, u) = (W − 8u)/2`; nếu `u ≤ (H − 109)/8` (`sqmx.a(u)` 0x13e6178 → `o.sqo.d`
    0x1cdb92c) thì `y = o.sqb.d(H, u)`, không thì `y = round((H − 8u − 23,24)/2 + 11,62)` (`o.sqo.e` 0x1cdba9c).
  - dọc (`sqo.g` true): `x = (W − 8u)/2`, `y = o.sqb.g(H, u) = H − 8u − 110`.
- **Ai đặt.** `sqmx.i()` (0x13f824c): `v = v()`; dời lưới và 64 viên `sqbl.b_(v[0] − sqbl.a.a, v[1] − sqbl.a.b)` (0x808830),
  dời con trỏ `sqex.b_` cùng độ dời, rồi `w()`, `sqll.layout()`, `y()`, `z()`, `sqdt.a_(W/2, H/2 − 15)`. Sau đó khung `sqbl.a`
  (A − 21, B − 21, 336, 336) có góc trên-trái = `v`, tức tâm ô đầu **A = v[0] + 21, B = v[1] + 21** [bin-native].
- **Phóng.** `sqmx.w()` (0x13e7b30): `o = o.sqb.g(u) = u/42.0`, `p = sqno(sqbl.a.a, sqbl.a.b, 8u, 8u)` = hình chữ nhật bàn
  **trên màn** [bin-native]. Bàn 336 đơn vị lưới vẽ phóng `o`; tâm phóng: Còn mở.
- **Ví dụ** 1068×500, 100 %: `d = min(56, ⌊391/8⌋) = 48`, `e = min(58, ⌊(610 − 2P)/8⌋)` ≥ 48 khi `P ≤ 113` → **u = 48**, `o ≈ 1,143`;
  `48 ≤ 48` nên `y = round((500 − 384 − 92,62)/2 + 81) = 93`, `x = (1068 − 384)/2 = 342`: bàn **(342, 93, 384, 384)**, tâm
  (534, 285). Mức tối đa thanh: 120 % (`e = 58`).
- Cài đặt: `com.g.h.sqah` có 3 thanh trượt `sqeu(50, sqmx.f(), …)` "Bảng ghép", `sqeu(50, 200, …)` "Nhân vật",
  `sqeu(25, 100, …)` "Chữ thông báo", nút "Mặc định" 140×36 [bin-Java]. Lưu theo khoá `match_board_land/port`,
  `match_fighter_land/port`, `match_text_land/port` (`com.mh.sqlr`) [bin-Java].

### Hai bên (chân dung, tên, thanh)

- Sửa 01/12 (checklist 03 #18, #19): khung `bhud_panel_tall` là NinePatch `sql(…, 11, 63, 0, 0)` (trái 11, phải 63, trên/dưới 0; clinit
  `o.sqa` 0x1c9916c), remake `BattleViewSpec.Side.PanelSlice`. Thanh máu `o.sqh.a(hp, max, 177, 12)` (0x1cbdaf0): 0 khi hp ≤ 0 hoặc
  max ≤ 0, còn lại `max(12, min(177, ⌊177·min(hp, max)/max⌋))`, remake `BattleGeometry.HpWidth`.

- `sqll` dựng trong `sqmx.t()` (0x13dd4f8): `new sqll(sqjr, sqmx.p, com.f.sqa.j, (W − 360)/2, (H − 360)/2)` (`sqlm.a()` =
  `sqlm.b()` = 360, 0x1213180, 0x12131f0) [bin-native]. Hàm dựng đặt chỗ đứng 6 người (3 mỗi đội), x = `0, −30, −50` (bên trái)
  và `370, 400, 410` (bên phải), y = `sqll.o()`; đội có 2 hoặc 3 người thì lệch y ±5 [bin-Java].
- `sqll.o()` (0x11baf08) = `com.tlgdx.twelvelord.sqo.d() ? 350 : 395`; `sqo.d()` (0x25b4904) đúng khi `app.getType()` là
  Android hoặc iOS → **350 trên điện thoại**, 395 trên máy tính [bin-native].
- **Vị trí khung thông tin** (`sqll.c(Z)` 0x11cd274, đối = `sqo.g`; ghi `L[2]` = x hai khung, `M` = y) [bin-native]:
  - ngang: `L = {p.a − 221, p.a + p.c + 14}` (`o.sqb.c(x)`, `b(a, b)`), `M = max(p.b − 16, 48)` với `p` = hình bàn trên màn.
    Ví dụ: khung trái **(121, 77)**, khung phải **(740, 77)**, mỗi khung rộng 207.
  - dọc: `L = {6, W − 213}`, `M = p.b − 96`; khi `N = !(p.c/8 ≤ (W − 84)/8)` là false còn một vòng đặt `q[]` qua
    `o.sqb.a(IIZZ)`, `o.sqb.k`, `sqll.a([IIII)V` (4 thanh dọc hai bên bàn, docs/remake/portrait-mode.md#trận-đánh). `N` đúng (bàn dọc
    Bảng ghép trên 100 %): `sqll.a28` không vẽ thanh dọc, gọi `o.sqa.a` như màn ngang (khung cao, hàng nội lực / nộ) [giả lập 05/12].
  - `sqll.a28` (0x11df098) vẽ khung bên `i` bằng `o.sqa.a(sql, L[i], M, i == 1, tên sqcc.c, …)` (0x11e364c, 0x11e4a08).
- **Trong khung** (`o.sqa.a1` 0x1c8c2b8, `x, y` = góc khung) [bin-native]:
  - Bên phải: phần nền vẽ dưới ma trận `translate(x + 103,5)·scale(−1, 1, 1)·translate(−(x + 103,5))` (lật quanh giữa khung),
    trả ma trận cũ trước khi vẽ thanh và chữ.
  - Một tham số int `P`: `P < 0` → nền `hud_panel` kéo **207×52 tại (x, y + 24)**, độ dời `c = 12`; `P ≥ 0` → `bhud_panel_tall`
    kéo **207×60 tại (x, y + 24)**, `c = 0` (0x1c8e390, 0x1c8f47c). `P` là đối số nào ở `sqll.a28`: Còn mở.
  - Máng máu `hud_bar_trough` kéo **183×18 tại (x + 12, y + c + 29)**, thanh máu từ **(x + 15, y + c + 32)** (`o.sqa.a3`;
    0x1c8f9ec, 0x1c8fec0). Các thanh nội lực/giờ/nộ: `o.sqa.a5(sql, x, y + c + 29, J, J)` (0x1c8e954); toạ độ bên trong: Còn mở.
  - **Tên và cấp** `o.sqa.a6(sql, x, y, lật, tên, cấp, Z)` (0x1c95f9c), dòng chữ tâm dọc ở **y + 13**: huy hiệu `hud_level_badge`
    neo 3 (giữa) tâm **(x + 32, y + 13)** bên trái, **(x + 175, y + 13)** bên phải; **số cấp** `String.valueOf(cấp)` font
    `azukibd16` (`com.a.sqd.n`) căn giữa huy hiệu; **tên** font `chelthmbd14` (`com.a.sqd.t`), `WHITE`, ô rộng **135**, tại
    `x + 68` căn trái (`Align` 8) bên trái, `x + 4` căn phải (`Align` 16) bên phải, cắt đuôi khi dài. Cấp ≥ 1 mà không có ảnh huy
    hiệu thì tên thành `"Lv." + cấp + " " + tên`.

<a id="icon-hệ-trước-tên-remake"></a>

#### Icon hệ trước tên (remake) [project đặt]

Game gốc chỉ vẽ huy hiệu cấp và tên trên khung hai bên. Chủ game chọn thêm icon hệ trước tên của cả hai bên trận (mình, người chơi
hay quái đối diện). Đây là khác gốc có chủ ý, không đo từ binary. Ngoài bản đồ không có icon này.

- Hệ lấy từ `Fighter.Element`, theo mã server: 1 Hỏa, 2 Lôi, 4 Thủy (`characters::ELEMENT_IDS`, `kinds.rs Element::from_id`; quái
  trong `world.toml` cũng 1/2/4, 0 là không hệ). Người chơi mã 0 là chưa có hệ.
  - Dữ liệu quái của gốc trong `MapEntities.json` ghi lửa là 0 (0/2/4, nhãn quái dùng `kh.c >> 1`). Trận Offline đổi về mã server
    bằng `OfflineBattle.MobElement` (0 → 1) trước khi đặt `Fighter.Element`.
- Ô: `SideNameLayout.ElementIcon` = hệ >> 1 (ô lửa, sét, nước của `unclassified/elementsicon`, như hộp VS `sqds.c`), chỉ với 1, 2, 4.
  Hệ khác thì không vẽ, ô tên như gốc.
- Chỗ đặt: cỡ `BattleLayoutSpec.Side.ElementIconSize` = 15, khoảng cách `ElementIconGap` = 2 (bằng `BattleVsSpec.IconSize/IconGap`).
  Icon nằm sát huy hiệu cấp như hộp VS: bên trái ở **x + 68** rồi tên từ x + 85; bên phải ở **x + 124** (cuối ô tên), tên căn phải
  trong ô x + 4 … x + 122. Tâm dọc ở y + 13 như tên. Ô tên hẹp lại 17 (135 → 118), nên tên dài xuống dòng/cắt trong ô đó, không đè
  icon hay huy hiệu. Màn dọc dùng cùng khung nên cùng chỗ.
- Mock: `battle` (mình Hỏa, Gà Điên Thủy), `battle-pvp:0` (mình Hỏa, NguoiChoiA Lôi), `battle-watch` (NguoiChoiB Thủy, NguoiChoiA Lôi);
  màn dọc `CLLT_MOCK_SIZE=1206x2622`.

#### Thanh máu và lớp thưởng

Sửa vùng A (02/12). `o.sqa.a3(sql, x, y, w, P)` (0x1c93e48) vẽ thanh máu; giả lập `captures/evidence-audit-battle/r2/A-claude/s/hpfill.py`
và `panel.py` (lại 02/12, thêm w = 0) [bin-native, giả lập]:

- Mỗi lớp là 9 mảnh `com.mh.q.sql(ảnh, 6, 6, 0, 0)` (0x1cbbc88 cho ảnh gốc `sqh.P`, 0x1c9a960 cho `bhud_hp_fill_bonus1..4`): hai đầu
  **6** đơn vị, giữa giãn, trên/dưới 0. `sql.a3` (0x1e3178c) dựng NinePatch theo tỉ lệ ảnh (ảnh 300 × 24 cho cỡ 150 × 12) rồi
  `NinePatch.scale`, nên 6 là đơn vị màn.
- `f` = {`hud_bar_fill_hp`, `bhud_hp_fill_bonus1`, …, `bhud_hp_fill_bonus4`} (`o.sqa` clinit 0x1c9916c). Với `k = min(4, P)`:
  `P ≥ 1` → vẽ `f[k − 1]` **đủ 177** trước, rồi `f[k]` rộng `w` lên trên; `P ≤ 0` → chỉ `f[0]` rộng `w`. Lớp trên chỉ vẽ khi `w > 0`;
  lớp dưới đủ 177 vẫn vẽ khi `w = 0`.
- `P` là `sqoy.c` của thanh máu bên đó: `sqll.a28` đọc `GetIntField c` (0x11e3308) vào `[x29 − 0x90]` rồi đưa cho `o.sqa.a` (0x11e3610).
  `sqoy.a(từ, tới, tối đa, c)` (0x173bd58) ghi `c` từ đối số thứ tư (`mov w3, w20` 0x173c5e0). Hàm dựng `sqll` (smali) gọi
  `V[bên].a(0, sqce.m(), sqce.l(), sqce.d())`: lúc mở trận `P = sqce.d()` (một byte của khối người đánh). Khi cập nhật thanh,
  `sqll.a37` (0x11ff6e8) truyền đối số cuối của nó (`ldr w6, [sp, 0x10]` 0x120268c) vào `c`.
- Remake: `Fighter.HpBonus` (mặc định 0), `BattleGeometry.HpLayers(P, w)`, `SidePanelView` vẽ hai ảnh `Hp Under`, `Hp` kiểu Sliced với
  `BattleViewSpec.Side.HpSlice` (6, 0, 6, 0). **Chưa có nguồn `P`:** gói vào trận và gói cập nhật thanh của remake không mang byte
  `sqce.d()` / đối số cuối của `a37`, nên `P = 0` (chỉ lớp gốc) tới khi đọc ra chỗ đó trong gói.

| Phần | Công thức | Địa chỉ | Ví dụ khung trái (121, 77), máu 500/1000 |
|---|---|---|---|
| Lớp dưới (khi `P ≥ 1`) | `f[min(4, P) − 1]` tại `(x + 15, y + 32, 177, 12)` | 0x1c93e48 | P = 2: `bonus1` (136, 109, 177, 12) |
| Lớp trên | `f[P ≥ 1 ? min(4, P) : 0]` tại `(x + 15, y + 32, w, 12)`, `w = HpWidth` | 0x1c93e48 | P = 0: gốc (136, 109, 88, 12); P = 2: `bonus2` |
| Hai đầu | 6 mỗi bên, kéo phần giữa | `sql(…, 6, 6, 0, 0)` 0x1cbbc88 | |

- **Chỗ đứng nhân vật** (`sqll.layout()` 0x11bb1b4, ghi `q[i + 6]` cho 6 chỗ; "phải" = i > 2; `x[i]` = chỗ đứng của hàm dựng)
  [bin-native]:
  - ngang: `X = x[i][0] + off + (phải ? i(p.c/8) + 52 : −i(p.c/8)) + (W − 360)/2`, `Y = x[i][1] + (H − 360)/2`, với
    `i(n) = (8n − 360)/2` (`o.sqb.i`) và `off = (bậc tài nguyên ∈ {1, 2, 4}) ? (phải ? 32 : −60) : 0` (`sqk.b(I)` 0x6f507c).
  - dọc: `X = x[i][0] + (phải ? W − 490 : W/5 + 30)`, `Y = x[i][1] − o() + p.b − 134` (`o.sqb.p`).
  - Ví dụ 1068×500, u = 48, bậc 2: người chơi (chỗ 0) **(282, 420)**, quái (chỗ 3) **(820, 420)**. Đánh tay đôi dùng chỗ **2 và 5**
    (`U[bên] = 2` khi đội 1 người), tức **(232, 420)** và **(860, 420)** với cùng giả thiết bậc: xem
    [battle-fighters](battle-fighters.md#commhsqll-đội-chỗ-đứng-thứ-tự-vẽ).
  - Neo: `q[i + 6]` là góc dưới-trái hộp người bên trái, góc dưới-phải hộp người bên phải (`sqeb.a_(II)` 0xb4fb90, `sqll.a2`
    trừ `m()`) [bin-native]. Vai trò `q[0..5]`: Còn mở.
- Thanh của mỗi bên (`sqoy` là thanh có hoạt ảnh) [bin-Java]: `new sqoy(177, …)` cho thanh thứ nhất (`o.sqb.v = 177`), và
  `new sqoy(179, …)` cho ba thanh còn lại; thanh thời gian `new sqoy(179, sqjr.i)` chỉ tạo khi `sqmb.g == 1` (Bạch Hổ), kèm đồng hồ `sqcz` ([Thanh thời gian Bạch
  Hổ](#thanh-thời-gian-bạch-hổ); trước 04/12 ghi ngược vì jadx đảo nhánh này).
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
  [bin-native]; `o.sqb.d = 64`, `e = 26` [bin-Java]. `o.sqa.a5` (0x1c95518) cũng vẽ chữ `chelthmbd14` [bin-native]. Tên và số
  cấp đặt thế nào: xem **Tên và cấp** ở trên.
- Hằng khác của `sqll` [bin-Java]: `R = 48`, `r = 60`, `s = 32`, `t = 5`, `u = 460`, `v = 30`, `w = 52`, `ae = 9`, `af = 68`,
  `ag = 8`. Hằng của `o.sqb` chưa gắn nghĩa: `b = 84`, `c = 76`, `f = 143`, `g = 68`, `h = 139`, `i = 13`, `j = 135`, `k = 24`,
  `l = 60`, `m = 52`, `n = 11`, `o = 63`, `p = 12`, `q = 29`, `t = 15`, `u = 32`, `w..z = 12`, `D = 49`, `E = 51`, `F = 65`,
  `G = 67`, `H = 20`, `M = 14`, `N = 16`, `Q = 56`, `R = 109`, `S = 11.62f`, `T = 21`, `Y = 2`, `Z = 360`, `aa = 416`,
  `ab = 110`, `ac = 96`, `ad = 6`, `ae = af = 110`, `ag = 134`, `ah = 3`, `ai = 22`, `aj = 36`, `ak = 512`, `al = 451`,
  `am = 56`, `an = 25`, `ao = 2.5f`, `ap = 300`, `aq = 36`.

### Đồng hồ lượt

`com.mh.sqcz` [bin-native trừ chỗ ghi khác]:
- **Vị trí từng phần** (toạ độ y xuống của game; `(A, B)` = tâm đặt bởi `sqcz.a_(cx, cy)`, xem bảng bố cục ở trên)
  [bin-native, đọc lại 02/12]:

  | Phần | Công thức | Địa chỉ | Ví dụ `B = 41` |
  |---|---|---|---|
  | Đĩa `mb_clock_plate` 78×79 | trái `A − 39`, đỉnh `pT = round(B − 39,5)` (`Math.round(float)`, nửa làm tròn lên → luôn `B − 39`) | `a10` 0xa0712c/0xa072b0 (A, −39), 0xa07470/0xa078f8/0xa0799c (B, −39,5, round) | đỉnh 2 |
  | Tâm vòng tròn trên đĩa | `pT + 46,7` (`0x423acccd`); đĩa có mái ở trên nên vòng tròn **thấp hơn tâm đĩa 7,2** | 0xa082c4…0xa082dc (lưu `pT` vào `[sp+0x24]`, 46,7 vào `[x29−0x60]`) | 48,7 |
  | Đỉnh dòng số | `round(pT + 46,7 − 14)` = **`B − 6`** (không phải `B − 14`) | 0xa0b6c4…0xa0b6ec (`scvtf` `pT`, `fadd` 46,7, `fadd` −14), round 0xa0b894 | 35 |
  | x từng chữ số | `round(xs[i] − 11)`, `xs = o.sqf.a(chuỗi, 38,79f)` (giữa dòng ở `38,79` tính từ mép trái đĩa), chữ số 22×28 | 0xa0b4c8/0xa0b63c (38,79), 0xa0bc48 (`fadd` −11) | |

  Remake: `BattleClock.PlateTop`, `BattleClock.DigitTop`, `ClockView.Move`. Trước 02/12 remake đặt số ở `B − 14` và đĩa ở
  `B − 39,5`, nên số nằm cao hơn vòng tròn 8 đơn vị (ảnh `captures/evidence-battle-ui/mock/clock-zoom.png` trước,
  `mock-after/clock-zoom.png` sau). Tâm phóng của nhịp đập: `(A, B)` (giả lập `r2/C-claude/emu/clock.py`: `translate(100, 459)` với
  A = 100, B = 41, `459 = 500 − 41` qua `sql.a(FF)F` 0xa08e18).
- **Hình đĩa của remake** (chủ game chọn, khác gốc): `mb_clock_plate` vẽ lại thành đồng hồ bấm giờ vành vàng mặt xanh ngọc (núm và quai
  trên đỉnh, hai nút bên, mây ở hai góc dưới; chọn 24/12, thay chiêng đồng treo giá chọn 14/12), hộp hình 92×90 thay cho đĩa mái ngói
  78×79. Vòng tròn giữ đúng tâm và cỡ của đĩa gốc, nên vị trí số, màu đỏ và nhịp đập ở bảng trên không đổi. Hộp hình tính từ tâm vòng
  tròn: `BattleClockSpec.ArtX/ArtY/ArtW/ArtH` (−46, −56, 92, 90), `ClockView.Move` đặt. Khi bàn cờ phóng to quá mức vừa màn, đồng hồ đứng
  bên trái bàn, lùi thêm `BattleLayoutSpec.Clock.ArtShift` = 14 so với game gốc để hình không đè viền bàn và hạ `ArtDrop` = 8 để quai trên
  đỉnh không chạm khung bên trái. Tranh và cách làm: [design/ui-art/clock](../../design/ui-art/clock/README.md).
- **Nhịp đập phóng cả đĩa lẫn số** (`a10`, giả lập `clock.py`): còn ≥ 6 s thì không đặt ma trận, vẽ đĩa `sqj.a(eP, A − 39, pT)` rồi số;
  dưới 6 s thì `translate(A, B) · scale(s) · translate(−A, −B)` (0xa09418…0xa0974c), `setTransformMatrix` (0xa09a28), vẽ **cả đĩa** và
  số dưới ma trận đó rồi trả lại ở 0xa0c294. Remake: `ClockView` phóng cả nút gốc (đĩa + số) quanh `(A, B)`; lúc dừng đặt lại 1 (lúc
  đồng hồ dừng game có vẽ không và theo tỉ lệ nào: chưa đọc).
- **Số giây làm tròn lên**: `sqcz.a_()` (`a_11` 0xa0c9d4) tính `rem = c + a − now` rồi `e = rem / 1000` (`smulh` hằng
  `0x20c49ba5e353f7cf`, `asr 7`) cộng **1 nếu `rem mod 1000 ≠ 0`** (`msub` 0xa0d15c, `cbz` 0xa0d160, `mov w22, 1` 0xa0d164,
  `add x3, x22, x21` 0xa0d28c), ghi vào `sqcz.e` (`SetLongField` 0xa0d29c); `rem < 0` thì không ghi (0xa0d120 → 0xa0d374).
  `a10` vẽ `String.valueOf(max(…, e))` (0xa0a298) bằng sheet `mb_digits` 220×28, và chọn **`mb_digits_red`** khi
  `o.sqf.a(e)` (0x1cba590: `s < 6`, nhánh 0xa0ae88 → 0xa0b228). Vậy còn 5,4 s hiện **6** và chưa đỏ; đỏ từ **≤ 5000 ms**. Đợt REA
  trước ghi `round(…/1000)` là sai. `o.sqb.W = 38.79f` [bin-Java]. Remake: `BattleClock.Seconds`; `rem < 0` giữ số đã hiện
  (verify 03-26): `BattleClock.Shown`, màu đỏ theo số đang hiện (`BattleClock.RedSeconds`), `ClockView` nhận `BattleFlow.TurnRemainingMs`
  không kẹp 0.
- **Độ dài lượt**: `sqcz.a = 15000` trong hàm dựng [bin-Java] chỉ là giá trị đầu; `sqnc.g(int n)` (`g49` 0x1535000) gán
  `sqjr.i = n` (0x15353c4) và **`sqcz.a = n × 1000`** (`mul w8, w21, 0x3e8` 0x153545c, `SetStaticIntField` 0x1535538).
  `g(I)` được gọi từ `sqnc.a3` (0x14afaec, sau khi đọc khối nhân vật của gói mở trận), `sqnc.a4` (0x14b9204) và `sqnc.a73`
  (0x1574954). Remake lấy `BattleStart.TurnSeconds` từ gói (30), thiếu thì `BattleFlowSpec.DefaultTurnSeconds`. REA tĩnh 03/12:
  hai lời gọi `g(I)` ở 0x14afaec và 0x1574954 là `sqce.g`, không phải `sqnc.g`; độ dài lượt đi từ byte lượt của `s2c/22`
  (`com.f.sqa.a46` 0x24d8be8 ghi `sqmb.p`) vào hàm dựng `sqnc`: `g(sqmb.p)` (jadx `sqnc.java:197`). 9 gói đã bắt đều 30 (0x1e).
- **Nguồn thời gian**: game dùng giờ hệ thống (`c` = mốc đầu lượt, `now` qua `currentTimeMillis`); remake đếm tick 40 ms
  (`BattleFlow.TurnRemainingMs`). Chỉ khác khi khung hình bị bỏ bước (tối đa 2 bước mỗi khung): Còn mở, chưa sửa.
- Có phóng to theo nhịp: `Matrix4.translate/scale/translate` với hệ số từ `o.sqf.a(rem, r)` (`a6` 0x1cba6e4) [bin-native]:
  còn ≥ 6 s thì tỉ lệ 1; dưới 6 s thì `u = min(1, max(0, (1000 − r)/250))` (`0x3e8`, `0x437a0000` = 250), tỉ lệ
  `1 + 0,08·(1 − u)`. `r = rem mod 1000`, bằng 0 thì lấy 1000 (`sqcz.a10`, `msub` 0xa0766c). Tức dưới 6 s, mỗi khi số giây
  đổi, số đỏ bật lên **1,08** rồi về 1 tuyến tính trong **250 ms**. Hằng `o.sqf`: `a = 22`, `b = 28`, `c = 10`, `d = 13`,
  `e = 5`, `g = 0.08f`, `h = 250` [bin-Java]; `g`, `h` là hai số trên, `a…e` không dùng trong `a6` (Còn mở).
- Chữ phụ `chelthmbd16` (`a_` 0xa053b4) qua `sql.a(String, x, y, anchor)`.
- `sqcz.a = 15000` gán trong hàm dựng [bin-Java]. `sqcz.e()` (`e7` 0xa043c0) = `!g && now − c ≥ 15000`; chỗ gọi duy nhất là
  `sqma.c13` (0x12d1428): `if (sqcz.e() && sqmb.g == 0) changeState(15)` (0x12d1a68 `mov w8, 0xf`) [bin-native]. Tức 15 s sau
  mốc đầu lượt, khi `sqmb.g == 0`, bộ điều khiển sang trạng thái 15 (xem [Máy trạng thái](#máy-trạng-thái-sqnc)).
  <a id="hết-giờ-lượt"></a>**Nghĩa `sqmb.g`** (REA tĩnh 03/12, kiểu trận 03/12): byte thứ hai của `s2c/22` (`sqpv.k` 0x18af1b8 đọc
  byte, truyền qua `[sp, 0x30]` 0x18afc48; `com.f.sqa.a46` 0x24d8be8 ghi `sqmb.f` = byte 0, `sqmb.g` = byte 1 ở 0x24d9930). Chỗ ghi
  khác duy nhất là `sqmb.a20` 0x13131c0 (đối số byte cuối). Mốc so là `sqcz.a` = độ dài lượt × 1000 (không phải 15 s cố định).
  Giả lập `sqma.c13` 0x12d0b48 (`captures/evidence-static-rea/sr-board/s/c13t.py`, chạy lại 03/12 với g = 0, 1, 2, 9): lượt mình,
  `!A`, hết giờ: chỉ `g == 0` gọi `d(15)`; `g` 1, 2, 9 sang nhánh gợi ý (`sqa.c()`, `sqcz.f()`), không đổi trạng thái. Trạng thái 15
  chỉ chờ gói (server chuyển lượt).

  **Trận nào mang `g` nào** (đếm byte 1 của mọi `s2c/22` trong `captures/**/*.jsonl`, 03/12): `g` do server gửi, client không tự suy.

  | Trận (gói xin) | `g` | Gói | Bản bắt |
  |---|---:|---:|---|
  | Quái thường (`c2s/15`) | 0 | 164 | `hb1-2026-12-02` (116), `tq-2026-12-02` (40), `v111-2026-11-22` (8, game 1.1.1) |
  | Boss bản đồ (`c2s/1178`: Thủ Lĩnh Sơn Tặc, Vệ Xích, Nguyễn Bá Dực) | 0 | 5 | `b6-2026-11-01`, `hb1-2026-12-02` |
  | Tỷ thí NPC (`c2s/1181`: Tiên phong Hồng Giang, Lính / Tướng Quân Lam Lĩnh) | 0 | 5 | `q17-2026-11-01`, `hb1-2026-12-02` |
  | Boss thế giới Bạch Hổ Thống Lĩnh (`c2s/15`, `mob800`) | 1 | 6 | `bh2-2026-11-21` |
  | Xem trận (rời bằng `c2s/49`), PvP | 9 / ? | 0 | DT1 04/12 ([20-dau-truong](events/20-dau-truong.md#xem-trận)); 9 = xem trận theo `sqmb.v` 0x1313794; remake: WatchStart kiểu 9 |

  Trước 03/12 tài liệu ghi "boss bản đồ `g = 1`": sai, boss bản đồ là 0 và khoá chạm khi hết giờ như quái thường.

  **Remake (03/12):** gói BattleStart (S2C 17) của `game-server` thêm `u8 kiểu trận` cuối gói: 1 cho boss thế giới (`[[world_boss]]`),
  0 cho quái thường, boss bản đồ, tỷ thí (`packets::battle::Kind`, `handlers/fight` `begin`). Client đọc ở `BattleMessages.Start`
  (`BattleStartInfo.Kind`), `BattleWireMapper.ToStart` đặt `BattleStart.Kind`. `BattleFlow.TimedOut` (`Side == 0`, chưa hết trận,
  `Kind == BattleFlowSpec.TimeoutKind` = 0, hết `TurnClock.TurnMs`) → `Idle`, khoá chạm tới khi có gói lượt; trận boss thế giới không khoá. Client
  phát hành trước bản này gặp byte thừa thì `PacketReader.End` ném `FormatException`, trận không mở (giao thức vẫn là 2).

  **Mọi chỗ đọc `sqmb.g`** (trace JNI toàn bộ hàm native của 20 lớp có `com/mh/sqmb` trong bảng lớp, `GetStaticByteField g` ngay sau
  `cs = com.mh.sqmb`; 27 hàm). Hàng "Remake" là nơi remake theo `BattleStart.Kind`:

  | Hàm | Phép so | Game làm gì | Remake |
  |---|---|---|---|
  | `sqma.c13` 0x12d159c, 0x12d17d0 | `== 0`; `sqa.a(g)` | hết giờ → `d(15)`; tự chơi `sqa.a(g)` | `BattleFlow.TimedOut` (✅ 0, 1, 9) |
  | `sqmx.f33` 0x13f7154, 0x13f75a4, 0x13f76b0 | `== 9`; `== 1`, `== 9` | `board_turn` khi bên đổi và `g ≠ 9`; biển lượt khi `g ∉ {1, 9}` | `BattlePacing.TurnSound` (sửa 03/12: trước phát cả khi 9), `TurnBanner` (✅) |
  | `sqmx.a81` 0x1497558 | `== 9` | không mở hộp Kỹ năng, báo "Kiểu quyết đấu: Không chơi Tuyệt Chiêu" | `BattleScreen.OpenSkills` (✅) |
  | `sqmb.v21` 0x1313994 | `== 9` | `sqlf.l = g ≠ 9` (hộp kết quả), `c2s/40` hay `c2s/49` | `ResultRules.Shows` (✅); thôi xem = WatchLeave (✅ 05/12) |
  | `sqad.a2` → `sqmb.t()` → `sqdk.a(ZZI)` | `== 9` | q 3: chữ "Thoát", ẩn Kỹ năng/Túi đồ | `ButtonBar.SetKind` (✅) |
  | `sqnc.d9` 0x14c6198, 0x14ca67c, 0x14cca7c, 0x14cf620 | `== 1`, `== 9`, `== 1`, `== 9` | `g ≠ 1` → `sqmx.m()` ẩn con trỏ ở mọi `d(s)`; các nhánh 9/1 khác trong bảng trạng thái | ẩn con trỏ chưa theo kiểu ([dưới](#máy-trạng-thái-sqnc)) |
  | `sqll.<init>` (smali; jadx `--show-bad-code` đảo nhánh) | `if-ne g, 1` bỏ qua | chỉ khi `g == 1` mới tạo thanh thời gian `Y` (`sqoy(179, sqjr.i)`, `Y.b = 1`) và đồng hồ `sqll.c` (`sqcz.a()`); `sqll.a28` 0x11df098 (bên 1, `g == 1`, `Y ≠ null`) vẽ `bhud_time_*` thay hàng nộ của quái. Đồng hồ lượt chính `sqmx.e` (dựng ở `sqmx.t10` 0x13e2e88) có ở mọi kiểu. Trước 04/12 bảng này ghi ngược (`g ≠ 1`) | `SidePanelView.UseTimeBar` khi `Kind == 1` ([Thanh thời gian Bạch Hổ](#thanh-thời-gian-bạch-hổ)) |
  | `sqma.a8` 0x12cb97c, `sqnc.e61` 0x154cd08, 0x154d608, 0x154e0fc | đối số | `sqh.a(…, g)` (xin nước ngay, #71); `sqsy.a(…, g)` ghi `A` | chưa theo kiểu |
  | `sqnc.a4` 0x14b34cc, 0x14b989c | `== 1` | nhánh bàn mới / `G += sqsz.F` (`flags[1]`) chỉ khi `g ≠ 1` (sửa 03/12: trước ghi `g == 0`, giả lập `a4G.py` với g 0/1/2/9) | `BattleFlow` `TurnsLeft` khi `Kind ≠ 1` ([Còn N lượt](#còn-n-lượt)) |
  | `sqma.a3` 0x12c4ddc, `sqma.b1` 0x12c2e50, `sqma.a22` 0x12e8d8c, `sqma.b17` 0x12de1d4, `sqmb.d4` 0x12f60d4, `sqnc.d60` 0x1548524, `sqnc.g29` 0x150dcf0, `sqnc.u66` 0x1557e1c, `sqnc.w69` 0x1560a74, 0x1566264, 0x15683bc, 0x156c3d4 | `== 1` | nhánh riêng của trận Bạch Hổ, chưa gỡ | Còn mở ([03](checklist/03-battle-board.md#còn-mở)) |
  | `sqmb.A3` 0x12f2948, `sqmb.d4` 0x12facb8, `sqmx.a3` 0x13ccab4, `sqmx.b42` 0x142d688, `sqmx.t10` 0x13de158, `sqnc.e71` 0x1571494, `sqpv.K49` 0x18c46f8 | `== 9` | nhánh xem trận, chưa gỡ | remake 05/12: `BattleFlow.Watching` (không nhận nước, không gợi ý, lượt bên 0 cũng diễn như lượt quái) theo luật riêng, chưa so từng nhánh này |
  | `sqma.a23` 0x12e9b90, `sqma.b17` 0x12dcc84, `sqmb.d4` 0x12f5f78, `sqnc.w69` 0x156d22c | đối số / `cbz` | truyền `g` vào hàm khác | chưa gỡ |

- `com.mh.sqdg(30, 30, 30, 10)`: 9 điểm quanh tâm, góc bắt đầu −90°, bước 40°, bán kính `30/2`, tâm `(15, ((30+30)/2 − 30) + 10)`
  (hàm dựng Java), hiệu ứng `sqdw.a(9212)` [bin-Java].

### Dòng FPS

Game gốc có một nhãn FPS duy nhất `com.g.t.sqdo` ("FPS: n | Ping: nms", `lb-while-bd-14`) là con thẳng của stage, nên vẫn hiện trong trận:
video trận ngang đo chữ bắt đầu ≈ (11,6; 477) ([battle-video](battle-video.md)). `act` gọi `sqdo.a()` (0x3824c14) mỗi khung để đặt lại
chỗ. Giả lập 05/12 (`captures/portrait-2026-12-03/emu/battle/sqdo_a.py`, `.out`; lề an toàn `squ.*` = 0):

| Trường hợp | `setPosition` (y lên) |
|---|---|
| Màn ngang (mọi lúc) | (10, 10): đáy trái |
| Màn dọc (`sqo.g`), nhóm HUD bản đồ `sqlf.p` hiện | (10, 10): đáy trái |
| Màn dọc, `sqlf.p` ẩn (trong trận; lúc hộp đối đầu, [battle-transition](battle-transition.md)) | (10, H − `squ.e()` − 48 − 5 − cao chữ): mép trên cách đỉnh 53, dưới dải 18+ |

Ảnh máy màn dọc `captures/portrait-2026-12-03/P-battle4-s.png` khớp (FPS ngay dưới dải 18+).

**Giờ (bản làm lại thêm 21/12, gốc không có):** cuối dòng có giờ Việt Nam "FPS: 60 | Ping: 35ms | 21:35" ở mọi chỗ có dòng này (đăng nhập, bản đồ,
trận). Lấy từ đồng hồ máy đổi sang UTC+7 (`DayNight.HourMinute`), không phải giờ server: máy chỉnh sai giờ thì hiện sai.

**Bản làm lại khác gốc (người dùng chọn 16/12):** màn dọc không có dải 18+ nên dòng lên sát đỉnh: cách đỉnh 4, máy có tai thỏ thì −14 (dải hở ngay
dưới tai thỏ, `FpsPingLabel.PortraitTop`); thanh tự động trong trận ở dưới nó 22. Màn Đăng nhập dọc giữ 53.

Bản làm lại (05/12): `FpsPingLabel.Corner`
dựng dòng này cho cả `WorldHud` và `BattleScreen` (nằm trên lớp trận, dưới thanh tự động và các hộp); `FpsPingLabel.Place` chọn góc:
`WorldHudSpec.Fps` (đáy trái) hay `WorldHudSpec.FpsPortraitTop` (10, 53) khi màn dọc mà HUD ẩn (màn trận; `WorldHud.SetPlayVisible(false)`).
Dải 18+ trong trận không làm (người dùng chọn, 05/12). Test `BattleScreenTests.Battle_shows_the_fps_line_bottom_left_or_top_left_in_portrait`,
`WorldHudFpsTests`.

### Nút trong trận (`com.g.t.sqad`)

- Ba nút chính: `f = {battle_skill, battle_bag, battle_surrender}` 52×52, khi tắt `g = {battle_skill_disabled, battle_bag_disabled,
  battle_surrender_disabled}` (`special_clinit` 0x36931b4) [bin-native]. Chữ dưới nút: `"Kỹ năng"`, `"Túi đồ"`, `"Đầu hàng"` /
  `"Thoát"` (`com.g.t.sqdk`), font `azukibd16`, `WHITE` (`sqad.a6` 0x368b794) [bin-native]. Mã nút `sqdk` 3000, 3001, 3002
  [bin-Java].
- Nút **Tự chơi**: `battle_manual` 52×52 + chữ `"Tự chơi"` (`sqad.a10` 0x368f1c0), hệ số `0.62f` (`sqad.h`) [bin-native, bin-Java].
  Ô vẽ lại mỗi khung theo `com.mh.a.sqa.c()` = `g && !i` (`sqad.draw` → `a10` 0x368f8e4). Bấm (`sqad.a1(3000)` khi `sqa.c()`) gọi `sqa.h()`
  (0x19b2d00: `i = 1`, gửi `sqnh.d(sqd.b(2))`, `sqb.i()`) và báo **"Bạn tự đánh tiếp trận này."** (0x3681e28): công tắc một chiều, ô trở lại
  "Kỹ năng". Câu báo nằm trong `sqad.a1`, không trong `sqa.h()` (giả lập `captures/evidence-fixv3/s/ad_a1.py`: `sqa.c()` đúng →
  `sqa.h()` rồi `com.g.o.sqr.a("Bạn tự đánh tiếp trận này.")`; sai → `sqdk.b(3000, 0)`). Remake (xác minh lần 3, 02/12): trận mở với
  `SetAuto(BattleStart.AutoFight)` (`g`), `BattleFlow.Begin` đặt `AutoStopped = false` (`i = 0` của `sqa.a(Z)`). `BattleScreen.StopAuto` chỉ chạy
  khi `BattleFlow.AutoActive` = `Auto && !AutoStopped` (`sqa.c()` 0x19ad780, giả lập `fix98.py`: chỉ g = 1, i = 0 cho 1), gọi
  `StopAutoThisBattle()` (`AutoStopped = true`, `Auto` giữ nguyên), `ButtonBar.SetAuto(false)` đổi ô về "Kỹ năng", báo câu trên. Nước tự chơi
  trong trận cũng theo `sqa.c()`: `sqma.c13` 0x12d0b48 chỉ gọi `q()` khi `sqa.c()`, `sqa.a(sqmb.g)`, `f == 8` và `!x` (giả lập `c13d.py`,
  `c13d.out`), nên `BattleFlow` chỉ hẹn `AutoDelay` khi `AutoActive`. **Nước tự chơi không hiện con trỏ** (REA 07/12, jtrace `sqma.q14` 0x12d4684): sau khi chọn nước `sqk` (0x12d9274), `q14` gọi `sqa.e()`, lấy ô nguồn `a + 2`, `b + 2`; khác ô đang chọn (`m()`, `n()`) thì `f(cột, hàng)` (chọn như chạm, 0x12d9cf4), rồi ngay trong cùng lời gọi tráo theo hướng `g()`/`i()`/`f()`/`h()` (0x12da910…0x12db540; `sqma.f18` 0x12e00e0 = `a(k, l, …)` → `sqma.a22` 0x12e26f0, đường tráo của nước chạm). Không có bước lướt và không chờ 20 tick như nước quái (`sqmx.a45` chỉ ở `sqma.a7` nhận nước quái), con trỏ đỏ hiện đầu lượt (`sqmx.a41`) cũng chỉ có ở lượt quái (`sqma.a8`). Con trỏ xanh ngọc vừa chọn bị ẩn khi tráo đổi trạng thái (`sqnc.d9` ẩn con trỏ khi `sqmb.g ≠ 1`), nên không khung nào vẽ ra nó. **Remake khác có chủ ý** (người dùng 07/12, muốn thấy khung xanh như khung đỏ của quái): `PlayAuto` chọn nước đổi viên thì `IBattleStage.AutoGlide` cho khung xanh ngọc `9243` lướt từ ô cũ (`BoardView.LastCell`, dùng chung với quái) tới ô nguồn, chờ `BattleFlowSpec.Auto.CursorPause` = 20 tick (0,8 s, như `Mob.GlidePause`) rồi `TryMove`; tráo thì khung ẩn như nước chạm. Kỹ năng, bình, dừng tự chơi, mất lượt hay trận mới trong lúc chờ thì bỏ nước đó (`CancelAutoSwap`); từ 29/12 tay không chạm được bàn cờ lúc máy đánh ([Đánh hộ](auto-fight-original.md#đánh-hộ)). Kỹ năng và bình vẫn đi ngay. Gói `sqnh.d(sqd.b(2))` là `c2s/1276 [i32 2][i32 2]` (`com.mh.a.sqd.b` 0x19e2018 `mov w4, 0x4fc`;
  verify 03-98): remake gọi `IBattleSource.StopAuto(2, 2)` (`BattleFlowSpec.AutoStop`), mock `OfflineBattleSource` ghi vào `AutoStop`;
  chưa có mã mạng. `sqb.i()` → `sqb.j()` (0x19ba818, trace `settle/sqbj.trace`): `m()`, có khi `com.mh.b.sqa.e()`, rồi
  `G` (quái mục tiêu của tự đánh trên bản đồ, kiểu `sqkf`) = null, `Q` (String) = null, `sqb.b(0)`. Giả lập lần 3
  (`captures/evidence-fixv3/s/fix98.py`, `sqbb.py`, `sqbm.py`): `sqb.b(n)` 0x19ceba4 chỉ ghi `C = n` và `I = currentTimeMillis`, không ghi
  `S` (thử n = 0, 1, 2 với S = 5 trước đó); `sqb.m()` 0x19cdf04 khi `L`: gọi `sqir.e_(95)` của màn bản đồ (nếu có) rồi `L = false`, khi không
  `L` thì không làm gì; `com.mh.b.sqa.e()` (= `a(null)`) chỉ chạy khi `com.mh.b.sqa.b()`. Remake: `MapAutoFarm.Stop(nowMs)` nhả phím
  `BattleFlowSpec.AutoStop.HeldKey` = 95 qua `KeyUp` khi `HoldingKey`, gọi `StopPathWalk` khi `PathWalking()`, rồi `TargetMob` = −1,
  `Q` = null, `Phase` (= `C`) = 0, `I = nowMs` (`GameClock.UtcNowMs`). Remake chưa có tự đánh bản đồ, giữ phím 95 hay đi đường nên ba móc
  `KeyUp`, `PathWalking`, `StopPathWalk` chưa nối. Không xoá cờ đã uống bình (`sqb.j` không gọi `sqa.a()`). **Còn mở:** nghĩa của `Q`.
  Khung chờ (review integ 02/12): ngoài test và `Games.Dev` chưa ai đặt `BattleStart.AutoFight = true` (remake chưa có nút bật tự đánh),
  nên `BattleScreen.StopAuto`, `ButtonBar.SetAuto` và `BattleFlow.StopAutoThisBattle` chỉ chạy trong test và mock; `TargetMob`, `Q`,
  `Phase`, `I` chưa có ai đọc. Giữ lại cho hệ tự đánh bản đồ.
- **Bản làm lại (16/12)**: trận đánh quái có thêm nút "Đánh hộ" trên Kỹ năng để máy đánh nốt trận, nên "Tự chơi" không còn là công tắc một
  chiều ([Đánh hộ](auto-fight-original.md#đánh-hộ)).
- **Cờ đã uống bình** (`com.mh.a.sqa.j`, xác minh lần 2): đặt ở `sqa.g()` (0x19b1ad0) ngay khi chọn ô bình, trước khi gửi món
  (`sqma.q14` 0x12d4684 → 0x12d6784 → 0x12d6d48 → 0x12d6e84); xoá ở `sqa.a(Z)` (0x19ac548, `sqpv.k22` lúc dựng trận 0x18b24c8) và
  `sqa.a()` (0x19acdfc), gọi từ `sqmb.v21` (rời màn trận, 0x1313d64) và `com.mh.a.sqb.reset()` (0x19bd0a8). Unity: `AutoPlay.Clear()`
  ở `BattleFlow.Begin`, `BattleScreen.OnHide`, `MapAutoFarm.Reset()`; `BattleFlow.PlayAuto` đặt `PotionTaken` khi `PotionSlot` ≥ 0,
  trước `TryItem`.
- **Kiểu trận 9**: `sqad.a()` 0x3682a64 đặt `q = sqdk.a1(…)`: `sqmb.g == 9` → 3 (chữ **"Thoát"**, `sqdk.a2` ẩn mọi nút trừ 3002), không
  thì `x ? 2 : 1`. Remake: `ButtonBar.SetKind` ẩn nút 0, 1, đổi chữ nút 2 thành "Thoát".
- Nút **Chat**: chữ `"Chat"` (`sqad.a6`); `draw` (0x3687a40) vẽ `iconchat` 44×44 và `i-rank` 44×44 [bin-native].
- Nút **Cài đặt**: `battle_setting` 44×44 (`sqad.a7` 0x368c844), đường dẫn `ui/btn_battle_setting.png` (APK
  `assets/x1/ui/btn_battle_setting.dat`) [bin-native]. Bật/tắt bảng "Cài đặt trận" `com.g.e.sqeu` (chứa `com.g.h.sqah`), không mở
  cửa sổ Cài đặt của bản đồ ([battle-ui](battle-ui.md#cài-đặt-trận-comgesqeu)). Nút Chat mở `com.g.e.sqbq`
  ([battle-ui](battle-ui.md#chat-trong-trận-comgesqbq)).
- Hằng của `sqad` [bin-Java]: `a = 48`, `b = 100`, `c = 105`, `d = 20`, `e = 10`, `h = 0.62f`, `i = 2`, `n = 0.5f`, `o = 44`,
  `p = 52`.
- `sqad.layout` (0x3683964) đặt hình chữ nhật chạm `j` = (W − 105 − 44, H − 44, 44, 44) với W, H là `getWidth/getHeight` của
  nhóm cha (0x3684594–0x3684884) [bin-native, đọc tuyến tính]. Hàm có nhánh theo một boolean tĩnh `g` ở đầu, các hình `k`, `l` và
  ô 52×70 chưa gỡ hết nhánh: Còn mở.
- **Chạm** (REA 02/12): nút chạy ở **touchDown**. `sqae.touchDown` (0x367ca0c) dò ô bằng `sqdk.a(FFFZF)I` (0x367f2ec), lấy q
  (`sqad.e(sqad)` 0x367f76c), bỏ qua nút ẩn (`sqdk.a(II)Z` 0x367f860), rồi gọi `sqad.a(sqad, I)` (0x367fc30); hàm đó (`a16`
  0x3692f1c) gọi thẳng `sqad.a(I)` (`a1` 0x3681a2c, `CallNonvirtualVoidMethod` 0x36930c8). `sqae.touchUp` (0x367fce8) chỉ lo nút Cài
  đặt (`sqet.b(Z)`, `sqeu.a(Stage)`). Không có hình nhấn: `sqad.a10` chỉ vẽ `f[i]` hay `g[i]`. Remake: `Hu.Down` (`IPointerDownHandler`)
  cho ba nút chính.
- **Chế độ q** (mỗi khung): `sqad.act` (0x3686c8c) → `sqad.a2` (0x3682a64): nhóm HUD `sqlf.v` ẩn → q = 0, không thì
  q = `sqmb.t()` (0x130f8bc) = `sqdk.a(z1, z2, sqmb.g)` (0x3816390), với z1 = `w != null && !sqmb.x` (`x` bật ở `sqmb.B()` destroyall) và
  z2 = z1 && `sqma.e()` (0x12dc394) = `j == 0 && f == 8 && !A`:

  | Điều kiện | q | Kỹ năng / Túi đồ (`sqdk.b` 0x38166d8) | Đầu hàng | Chữ (`sqdk.c` 0x38184c8) |
  |---|---:|---|---|---|
  | z1 sai (đang dỡ trận) | 0 | tắt | **tắt** (ảnh `g[2]`, chữ 0,62) | "Đầu hàng" |
  | z1, `g ≠ 9`, z2 sai | 1 | tắt, chạm thì toast "Chưa tới lượt của bạn." | bật | "Đầu hàng" |
  | z1, `g ≠ 9`, z2 đúng | 2 | bật | bật | "Đầu hàng" |
  | z1, `g == 9` (xem trận) | 3 | **ẩn** (`sqdk.a(II)Z` 0x3816554) | bật | **"Thoát"** |

  - Chạm nút đang hiện mà tắt: `sqad.a1` hiện toast chỉ khi q == 1 (0x36828b0); q 0 thì không làm gì.
  - `sqnc.j` = bên đang đi (0 = mình), `f` = trạng thái máy `sqnc` (8 = chờ chạm, xem [Máy trạng thái](#máy-trạng-thái-sqnc)).
  - `sqnc.A` chỉ được ghi ở hai chỗ: `sqnc.e61` (xử lý gói kết quả `sqsz`) ghi `A = sqsy.a(sqsz.d, sqsz.e, sqsz.H, sqmb.g)` (0x154e248,
    0x154e394), và `sqnc.a44` (bàn mới từ server) ghi `A = false` (0x152642c, 0x152650c). `sqsy.a(IZZI)Z` (0x19595a0) =
    `e && !(sqsy.a(d) || H) && (g | 2) == 2`, với `sqsy.a(I)Z` (0x19592cc) = `d ∉ {3, 4, 5}`. `sqsz.e` **không** phải cờ thắng (sửa 02/12,
    giả lập `sqpv.a50` 0x18c5c10 với luồng đọc dựng tay, `captures/evidence-audit-battle/r2/fix-area-b/a50.py`, `a50b.py`): sau
    `sqpv.b(sqm, sqsz)` (đơn vị), `a50` đọc ba byte `D`, `F`, `C` rồi một boolean, chuỗi `b` (actor), boolean hết trận; khi hết trận sai
    thì boolean thứ tư (`flags[3]` của `s2c/19`) vào `sqsz.e` (0x18c8a68); khi hết trận đúng thì `e` không ghi, `E = true`, byte thắng
    chuyển cho `sqpv.a(sqm, won, …)`. Vậy điều "`A` chỉ bật sau kết quả hết trận" ở dưới dựa trên cách đọc cũ: Còn mở. Nghĩa của
    `d ∈ {3, 4, 5}` và `H`: Còn mở.
  - Remake (`BattleController.ButtonMode`, gọi mỗi khung trong `Present`): q 0 khi đã `Leave`; q 2 khi `Flow.AcceptsAction`
    (`State == Input(8) && Side == 0 && !Ended`; khác `AcceptsInput` của bàn cờ ở chỗ không chờ đòn quái theo giờ: trận tính giờ
    vẫn bật Kỹ năng/Túi đồ lúc đòn quái chờ diễn hay quái đang chém, [battle.md](../../game-server/docs/rules/battle.md#trận-tính-giờ)); còn lại q 1. `A` chỉ bật sau một kết quả hết trận, mà remake rời trạng thái 8 sang
    `End` (9) ngay khi có kết quả hết trận, nên `!Ended` đã gồm `!A`. Kỹ năng/Túi đồ xám cả trong lúc hoạt ảnh nước của mình (trạng
    thái 1–5, 15). Đầu hàng vẫn bật khi banner hết trận đang hiện (game không xét "hết trận", chỉ xét destroyall).
  - Chế độ xem trận (q 3): chữ "Thoát" và ẩn Kỹ năng/Túi đồ theo `BattleStart.Kind` (`ButtonBar.SetKind`, **Kiểu trận 9** ở trên);
    `ButtonMode` vẫn tính 0/1/2 nên Đầu hàng/Thoát bật như q 3. Thoát hỏi "Bạn muốn thoát khỏi trận đấu" (hộp của Đầu hàng) rồi gửi
    WatchLeave (05/12).

### Đủ mana: thanh mana nháy

Bản làm lại, game gốc không có (chủ game 18/12: "khi đầy cọc mana thì làm cho ô dùng kỹ năng sáng lên để dễ biết, nhiều khi không để ý
thanh mana"; xem bản quầng sáng sau nút xong thì chọn cho phần xanh của thanh mana nháy). Chỉ đổi phần vẽ, không gửi gì lên server.
Code: `ManaCue` (Core/Battle/Presentation), `SidePanelView.FlashMana`; số ở `BattleCueSpec`. Chỉ thanh của mình, thanh đối thủ không đổi; xem trận người khác thì không báo.

- **Vừa đầy một cọc:** mana đang vẽ trên thanh vừa đầy thêm một cọc (25 mana, `BattleSkillSpec.ManaPerStep`) thì phần đã đầy phủ trắng,
  độ đục 0,75 rồi tắt dần trong 10 tick (0,4 s). Tick đầu trận không chớp, mana tụt không chớp.
- **Vừa đủ mana chưởng:** mana đang vẽ vừa đủ giá chưởng rẻ nhất đã học mà đáng báo (chưởng đánh hay Hỏa Kiếm Thuật, `ManaPlan.Cheapest`; không
  tính chưởng hồi máu, tăng chỉ số, chưởng giá quá thanh mana) thì phần xanh nháy sáng **3 nhịp rồi thôi** (`BattleCueSpec.Pulses`; chủ game
  18/12: nháy suốt thì nhiều quá, "1 vài lần xong dừng"): mỗi nhịp 25 tick (1 s) trắng phủ lên từ 0 tới 0,6 giữa nhịp rồi về xanh (nửa
  vòng cos, `ManaCue.Wave`). Mana tụt dưới giá đó thì tắt ngay, lần sau đủ lại mới nháy tiếp 3 nhịp. Cùng lúc vừa đầy cọc thì lấy độ trắng cao hơn
  (`ManaCue.BarAlpha`). Nháy cả khi tự đánh.
- Lớp trắng là một `Image` không ảnh, con của ảnh phần đầy, dài theo `fillAmount` (thanh ngang hay thanh dọc ở màn dọc).
- Đã thử và bỏ (18/12): quầng sáng sau nút Kỹ năng (xanh nhạt lẫn vào trời, cỏ; vàng thì chủ game chê xấu).

### Hộp Đầu hàng

Hộp `com.g.e.sqam` (singleton `com.g.sqa.h()`, cmd 3002). Dựng: `super("", skin, "default")`, modal, không kéo, không đổi cỡ, tiêu đề ẩn;
lời Label `lb-regular-16` màu BLACK, giữa (`setAlignment(1)`), xuống dòng; nút `sqac("OK", "blue-bd-2-16")` và `sqac("Hủy",
"btn-gray-bd-16")`; bảng trong: `add(lời).width(600).center()`, hàng nút `width(100).height(36)` `padRight(10)` / `padLeft(10)`,
hàng `padTop(10)`, bảng `pad(5)`, Dialog `pad(10)` (jadx `sqam.java:55-85`). `Dialog.initialize` đã thêm `contentTable` (hàng 0, cột 0)
và `buttonTable` (hàng 1, cột 0) rỗng với `defaults().space(6)`, nên bảng của `sqam` nằm ở hàng 1, cột 1 và cột 0 rộng 6, hàng 0 cao 6
(khoảng cách không cộng dồn: `computedPadLeft = padLeft + max(0, spaceLeft − spaceRightLast)`).

Mở (`sqam.a3` 0x28e30c0): `setText` hai nút (0x28e36d0, 0x28e3b40), ô nút rộng `max(100, getPrefWidth() + 24)` (0x28e3fdc, 0x28e40b4,
0x28e425c), lời rộng `sqau.a(stage.getWidth())` (0x28e5948), `pack()` (0x28e5ac0), `show(stage, null)` (0x28e5c44, gọi `pack()` lần nữa sau
`addActor`), `setPosition(round((W − w)·0,5), round((H − h)·0,5))` (0x28e5dcc…0x28e661c), `setKeyboardFocus` (0x28e6a98). Đóng:
`hide(null)` (0x28e75b0). Không hoạt ảnh, không làm tối nền (WindowStyle `default` không có `stageBackground`).

**Cao một dòng lời L.** `regular16` = `sqc.a("regular16", sqb(msdf/chelthm_regular.fnt, 48, 8), WHITE, 16, 0)` (`sqey.<init>`, jadx
`sqey.java:163,192`); mỗi cỡ có `BitmapFont` riêng; `com.a.sqa.a(int n)` (0x6b6a6c) gọi `getData().setScale(n / sqb.b())` (`scvtf`,
`fdiv` 0x6b6ffc) = 16/48. Từ `chelthm_regular.fnt` (cỡ 48, `padding=4,4,4,4`, `lineHeight=50`, `base=37`) theo `BitmapFontData` của game
(jadx `BitmapFont.java:456-711`): `capHeight = M.height − (padTop + padBottom) = 43 − 8 = 35`, `descent = min(yoffset + base) +
padBottom = −12 + 4 = −8` (chữ `j`). Nhân 16/48 (float): cap 11,666667, descent −2,6666667, line 16,666668 (khớp Frida `getLineHeight`
16,67). `GlyphLayout.height = |y dòng cuối| + capHeight`; `Label.getPrefHeight = height − 2·descent` (jadx `Label.java:145-155`); bảng
làm tròn lên (`Table.round`, `Math.ceil`): **L = 17** (1 dòng), 34 (2), 51 (3). Remake dùng số dòng Unity đếm (`AskLayout.Lines`) rồi
công thức này; `Text.preferredHeight` của Unity cho 19,17 nên không dùng.

**Rộng nút.** `Button.getPrefWidth = max(Table pref, up.minWidth, down.minWidth)` (jadx `Button.java:212`); `NinePatchDrawable.minWidth`
= cả bề rộng ảnh (`NinePatchDrawable.java:26`); skin không gọi `setMinSize` cho hai kiểu nút này (chỉ `window_bg` 100 × 100, 0x2684470).
Ảnh (Frida, khớp file `ui/x1`): `btn_blue` 124, `btn_blue_pressed` 105; `btn_gray` 110, `btn_gray_pressed` 98. Nên OK =
`max(100, max(28 + chữ, 124, 105) + 24)` = **148**, Hủy = `max(100, max(28 + chữ, 110, 98) + 24)` = **134** (hai REA trước ghi 100 là
suy ra, không đọc pref).

**Cao Dialog.** `Table.getPrefHeight = max(tablePrefHeight, background.minHeight)` (jadx `Table.java:793`), nền `window_bg` min 100 →
H = `max(100, L + 82)`. Dư cao chia đôi theo `align` giữa rồi `floor` trên toạ độ y-up (`Table.layout`), nên một dòng (99 → 100) đẩy
nội dung xuống 1.

Bảng vị trí, stage 1068 × 500, y tính từ trên, lời một dòng (L = 17):

| Phần | Công thức | Địa chỉ | Giá trị |
|---|---|---|---|
| Nền | `window_bg` 9 mảnh 30, không dim | `sqk.aF` 0x2437a3c, WindowStyle 0x2684514… | — |
| Tiêu đề | ẩn | `sqam.<init>` | — |
| Rộng W | 10 + 6 + (5 + max(600, hàng nút) + 5) + 10 | Table + `Dialog.initialize` | **636** |
| Cao H | max(100, 10 + 6 + (5 + L + 10 + 36 + 5) + 10) | `Table.getPrefHeight` | **100** (2 dòng 116, 3 dòng 133) |
| x | round((1068 − 636) · 0,5) | 0x28e5dcc…0x28e5fb8 | **216** |
| y (trên) | 500 − round((500 − H) · 0,5) − H | 0x28e61f4…0x28e661c | **200** (192, 183) |
| Bảng trong | x + 10 + 6; trên = H − floor(H − (10 + (H − cần)/2 + 6) − cao trong) − cao trong | `Table.layout` | (232, 217) 610 × 73 |
| Lời | bảng trong + 5, giữa cột | `add(lời).width(600).center()` | (237, 222) 600 × 17, đen, giữa |
| Hàng nút | rộng 148 + 20 + 134 = 302, giữa cột 600: + floor(5 + 149) | `table.add(table2).center().padTop(10)` | x 386, trên 249 |
| OK | `blue-bd-2-16`, chữ chelthmbd16 trắng viền đen | 0x28e425c | (386, 249) 148 × 36 |
| Hủy | `btn-gray-bd-16`, `padLeft 10` + `padRight 10` của OK | 0x28e49e4 | (554, 249) 134 × 36 |
| Nhấn / chọn phím | ảnh `down` (`btn_*_pressed`) khi nhấn hoặc khi `sqaq` đang chọn nút | `sqac.getBackgroundDrawable` 0x289c8c8 | — |
| Phím | ← chọn OK, → chọn Hủy, ENTER/NUMPAD_ENTER chạy nút đang chọn (mở ra là OK, chưa sáng); BACK bỏ qua | `sqap.keyDown` 0x28e11a4 | — |
| Chạm ngoài | bị nuốt (modal) | `Window.hit` | — |
| Nút bấm | `ChangeListener` (`sqan`, `sqao`): chạy khi nhả tay trong nút | jadx | — |

Remake: `UiKit.Ask` + `AskLayout` (`UiKit.Dialogs.cs`), hằng trong `DialogSpec.Ask`; đặt theo tâm stage 1068 × 500 (`Edge.C`), giống
`sqt.a(F,F)` (0x28e7f80) căn giữa lại khi đổi cỡ. Các chỗ khác gọi `UiKit.Ask` (bảng vật phẩm: Vứt bỏ, Sửa chữa, Mặc khoá, Đập) cũng là
`sqam` (`com.g.l.sqe.a2` → `sqa.h()`), nên dùng chung hình học. Chưa làm: chữ nút lệch −1 khi nhấn (`pressedOffsetY`). Mock:
`battle-surrender`, `battle-surrender:1` (← chọn OK), `battle-surrender:2` (→ chọn Hủy).

### Banner thắng/thua

- `sqmx.i()` đặt `sqdt.a_(W/2, H/2 − 15)` (0x13fa33c), chia nguyên kiểu Java (0x13fa124…0x13fa33c): **tâm (534, 235)** trên
  1068×500, (500, 285) trên 1000×600 (giả lập hai lần), `sqdt.E = 3` (neo giữa) [bin-native].
- `sqfa.a(sqp, n)` (0xc10e44) đặt `j = n`, `C = rộng/n`, `D = cao`: ảnh chia **3 khung ngang**, vẽ đúng cỡ gốc. `sqdt.b_` (0xafb780)
  chạy `m[0] = {0, 0, 0, 2, 1, 2}` (tới `o == 5` thì sang động tác 1), rồi `m[1] = {2}` với `a−−` mỗi bước; `a` từ 1 về 0 thì
  `i = null`, `F = false` (ẩn, 0xafc954) [bin-native, giả lập].
- Vẽ: `L.a(sql)` (0x1428930, sau đồng hồ, `sqch` và lưới `R`) → `sqdr.a8` (0xacfbbc) neo 3:
  `sql.b(tex, f·C, 0, C, D, 0, A − (C >> 1), B − (D >> 1), 0)`; tỉ lệ 1, không alpha, không màu, không dời, không âm (APK không có
  âm thắng/thua) [bin-native, giả lập hai bên].

| Bước | 0 | 1 | 2 | 3 | 4 | 5 | 6…50 | 51 |
|---|---|---|---|---|---|---|---|---|
| Khung | 0 | 0 | 0 | 2 | 1 | 2 | 2 | ẩn |

Bước chạy theo [nhịp `sqjv`](#nhịp-bước-của-hình-sqjv) (1, 2, 1, 2 mỗi tick); banner chỉ hiện 16 tick (24 bước), xem
[dòng thời gian](#hết-trận-dòng-thời-gian).

| Phần | Game (1068×500) | Remake |
|---|---|---|
| Tâm | (W/2, H/2 − 15) = **(534, 235)** | `BattleGeometry.BannerCenter` |
| Khung thắng | `text_win` 516×65 ÷ 3 = 172×65, góc trên trái **(448, 203)** | `BattleGeometry.BannerTopLeft` = (cx − (w >> 1), cy − (h >> 1)); trước 02/12 là 202,5 |
| Khung thua | `text_lose` 438×56 ÷ 3 = 146×56, góc trên trái **(461, 207)** | như trên |
| Tỉ lệ, alpha, dời | 1, không, không | `BattleViewSpec.Open.EndDensity` = 1 |

Remake: `EndBannerView` (`Frame`, `Box`), `BattleEndBanner.Frame(bước)`. Thử: `BattleEndTests.The_banner_is_centred_at_534_235_…`,
`BattleLiveTests.The_end_banner_steps_3_per_2_ticks_and_sits_at_integer_halves`.

### Chữ nổi (sát thương, hồi máu)

- **Chỉ sát thương có số nổi.** Trong mọi hàm đã trace, chỗ hiện số duy nhất là `sqnc.a3` (0x14a9670) `a(String actor,
  sqlo[] units)`, đi qua các dòng unit của `s2c/19` (`sqlo` = tên, dam, life, hp, mana, power; parser `sqpv.b51` 0x18c9424,
  `sqlo.toString` 0x121cea8) [bin-native]. Với mỗi bên k: số **"−dam"** với dam của **dòng kia** (`units[|k − 1|].e`), chỉ khi
  `dam ≥ 1` (0x14aee6c) và máu của bên k **giảm**: `d = sqlo.b` (máu mới) − `sqce.m()` (máu cũ) (0x14adb50); `d < 0` → hiện
  (0x14ae3a4 → 0x14aea30), `d > 0` → không (0x14ae418), `d = 0` → chỉ khi cờ tĩnh `sqmb.q` (0x14ae548) và `sqce.a().U` (0x14ae9e0)
  cùng bật. `sqmb.q` = `sqm.a(B)B` mặc định 0 (0x18b11e4), đọc sau đuôi `1e 00` của gói (0x18b12c8 → 0x18b14d8); gói 641 byte đã bắt
  không còn byte đó nên `q` = false. `U` = 0 với người chơi, 1 với quái (dump `07-auto-battle`). Remake: `BattleNumbers.Shows`
  (`hpChange < 0 && dam ≥ 1`), `BattleController.ApplyUnits` (REA tĩnh 03/12, checklist 04 G2). `dam` là sát thương **đầy đủ** của đòn, kể cả nhát
  kết liễu (máu còn 211, boss đánh 239 → "−239", máu 0; phiên Bạch Hổ 21/11 `captures/bh2-2026-11-21/bh2.jsonl`) [Đo]; server
  remake gửi số chưa chặn từ 18/12 (game-server/docs/rules/battle.md#số-sát-thương-hiện), trước đó gửi số đã chặn bằng máu còn. Hồi máu,
  nội lực, nộ **không** có số nổi, chỉ đẩy thanh qua `sqll.a(hp, mana, power, tên, 0)` (0x14ac960) [bin-native]; bình thì thêm chùm hạt bay vào thanh ([Dùng bình](#dùng-bình-trong-trận)).
- **Màu.** `sqmx.a63` (0x144b1f8) chọn hàng màu từ: `flags[2]` của `s2c/19` (`sqpv.a50` 0x18c5c10 lưu vào `sqsz.C`; `sqnc.a8`
  0x14c0050, bảng 0x5c853c: 1 → `sqjr.d`, 2 → `sqjr.a`, 3 → `sqjr.g`, 4 → `sqjr.h`), cờ "nộ đầy" của bên ra đòn chụp trước khi áp
  (`sqce.p()` 0x8d658c = `sqcc.x ≥ sqcc.w`) và dấu của số (0x144d128…0x144dc8c) [bin-native]:

  | Điều kiện (số < 0) | Hàng `kind` | Màu | Font dự phòng |
  |---|---:|---|---|
  | `flags[2]` = 1, nộ đầy | 1 | tím | `rocket24purple` (B) |
  | `flags[2]` = 1, không | 0 | xanh lá | `rocket24green` (C) |
  | `flags[2]` = 3, nộ đầy | 4 | cam | `rocket24orange` (D) |
  | `flags[2]` = 3, không | 5 | vàng | `rocket24gold` (E) |
  | khác, nộ đầy | 3 | xanh dương | `rocket24blue` (F) |
  | khác, không; hoặc số ≥ 0 (`"+"`) | 2 | đỏ | `rocket24red` (z) |

  Nghĩa của `flags[2]` = 1 / 3 và tiền tố chuỗi số âm (chuỗi `cs[22]` của `sqmx`): Còn mở.
- **Vẽ chữ số** bằng ảnh `mb_numbers` 286×196 (`sqh.eW`) qua `o.sqn.a(sql, text, kind, x, y)` (0x1cd7624); font `rocket24*` chỉ là
  dự phòng khi hàm trả false. Ô 22×28, 13 cột (`o.sqf.a(char)` 0x1cb8984: '0'…'9' → 0…9, '+' → 10, '-' → 11, 'x' → 12) × 7 hàng
  (= `kind`: 0 xanh lá, 1 tím, 2 đỏ, 3 xanh dương, 4 cam, 5 vàng, 6 kem; màu đo trên file). Bước tiến `o.sqf.f` = {20.33, 13.81,
  19.75, 19.75, 20.52, 18.22, 18.79, 18.79, 19.37, 18.79, 21.0, 18.0, 21.25} (clinit 0x1cbac68); tổng = Σbước − (n − 1), bắt đầu
  `x − tổng/2`, mỗi ô vẽ ở `(round(tâm − 11), y)`, neo 0 (`o.sqf.a(String, x)` 0x1cb96d0) [bin-native].
- **Chuyển động** (`sqeu`, một đối tượng mỗi bên trong `sqmx.R`; số mới thay số cũ) [bin-native]: `sqeu.a(String, x, y)` 0xbe76f0
  ghi `(a, b)`, rồi `sqeu.a(sqfk)` 0xbe73b4 giữ **hình bên bị đánh** ở `i`; mỗi tick `e += 1` (`sqeu.a()` 0xbe8070), **`e ≥ 30` thì
  ẩn** (`cmp 0x1e` 0xbe89f0) → sống **30 tick = 1,2 s**. Vẽ (`a4` 0xbe8d38) **tính lại mỗi lần từ hình đang sống**:
  `x = i.d_() + i.m()/2`, `y = i.l() − e` (chia nguyên; `i` null thì `(a, b − e)`): bay lên 1 đơn vị mỗi tick và đi theo người khi người
  lùi, né, lao; không mờ, không phóng (giả lập `r2/C-claude/forkA/eu.py spr`: hình (300, 200, 84) → (342, 200 − e)). Remake:
  `EffectsLayer.Damage` nhận hàm đọc `FighterMotion` (X, Y − H, W), `BattleNumbers.Anchor`; trước 02/12 remake cố định điểm lúc tạo.
- **Câu kêu của quái.** Trong `a63`: bên 1 là quái, số < 0 và `sqcc.M ≤ 50` → một câu ngẫu nhiên của `sqmx.W` ("Đại hiệp tha
  mạng!!"…) qua `sqmx.a(String, 50)` (0x1450ef4) [bin-native]. Bộ `{"Xem đây!!!", "Tiếp chiêu!!!", "Đỡ nè!!!"}` (`sqnc.ae[1]`)
  nói trong `sqnc.a2` (ghi đoạn ăn) khi đối thủ là quái, bit 0 của `sqkt.g` bật, `sqtf.a(3) == 1` và `sqnc.j == 1`
  (0x14a84d0…0x14a956c) [bin-native].
- **Ảnh chữ Xí Hụt / Đỡ đòn / Hồi sinh** (`com.mh.sqnn`, trường `sqa.p` của mỗi nhân vật) [bin-native]: `sqnn.a(String)`
  (0x169c278): `"Xí Hụt"` → `txt_miss` 77×34, `"Đỡ đòn"` → `txt_block` 87×29, `"Hồi sinh"` → `txt_revive` 98×33. Vẽ (0x169cd38) ở
  `(a + px, b + py − e)`, ảnh nhân tỉ lệ `i` kẹp [0,1; 1,3]; bay lên 1 đơn vị mỗi bước (`sqpr.a()` 0x17bedd8), hiện ở `e` = 0…`f`
  rồi tắt (giả lập `forkA/nn.py`). `sqnn()` để `f = 10` nhưng hàm dựng của nhân vật gọi `p.a(20)` (`sqeb.java:89`, `sqed.java:77`,
  `sqpr.a1` 0x17bd7e8 ghi `f` ở 0x17bd9fc), nên chữ trong trận **sống 20 bước** (21 lần vẽ, `e` 0…20). Bước là bước `A()` của người.
  - **Điểm neo ghi một lần lúc đặt** (`sqpr.a5` 0x17be454 ghi `a, b`): `(G.d_() + G.m()/2, G.l() + 20)` của hình lúc đó; người di chuyển
    sau đó thì chữ vẫn ở chỗ cũ (giả lập `evidence-lunge2` `L`: người (232, 339, 84) → `('Xí Hụt', 274, 359)`).
  - **Ai đặt, có chờ chữ cũ không** (giả lập 02/12 `captures/evidence-audit-battle/r2/fix-c/guard.py`, `sqnn.b()` giả trả đúng/sai): "Xí Hụt" của người và quái,
    "Đỡ đòn" của người chỉ ghi khi `!p.b()` (chữ cũ đã tắt): `sqeb.a(ZZ)` 0xb44a5c (cbnz 0xb477a4), `sqed.a(ZZ)` 0xb77a18 (0xb78b40);
    chữ còn hiện thì bỏ, chuyển động né vẫn chạy. "Hồi sinh" do `sqnc.a3` (0x14ad358) gọi `sqa.a(String)` (`a18` 0x6d9cc8): cùng neo
    `(d_ + m/2, l + 20)` (`add w8, w8, 0x14` 0x6da478) và **không** xét `p.b()`, nên thay chữ đang hiện.
  - Remake: `FighterText` (`Set(…, replace)`, `Step`, `DrawY`), `FighterView.OnText`; `BattleFighterSpec.Fx.TextTicks` = 20. Trước 02/12
    remake sống 10, tính neo lại từ người mỗi khung và luôn thay chữ cũ.
  - "Đỡ đòn" chỉ có ở nhánh đỡ của `sqeb.a(ZZ)` (quái không có nhánh này), xem [battle-fighters](battle-fighters.md#bị-đánh). Âm `atk_miss`, `atk_block`, `atk_hit`, `atk_hit_heavy`, `atk_revive` (`sqfp`) [bin-native].

### Dùng bình trong trận

REA 08/12 trên `libgdx-flashds.so` 1.1.2, giả lập JNI; script và kết quả trong `captures/evidence-potion-fx/` (`d60.py`, `b52.py`,
`f53.py`, `mxb.py`, `kt.py`, `a61.py`, `o0.py` và `*.out`). Bản 1.2.0 (máy đang chạy) có cùng bảng mã ở `com.mh.sqne.f()` 0x1594224
(lớp đổi tên `sqnc` → `sqne`; `native.py find` hằng 199000079) [bin-native].

Game gốc **không** có số nổi "+HP" hay chữ khi uống bình. Thứ hiện ra là **chùm hạt bay vào thanh** (như ăn viên tim/âm dương),
thanh chạy lên, **âm `ui_item_use`**, rồi trận **dừng 15 tick** [bin-native].

- **Đường gói.** `s2c/44` → `sqpv.c` (0x1804f88) dựng `new sqsz(seq, 4)` rồi đọc `k` (long), `f` (i32), `g` (i32) (`pvop.py` với
  `OP=44`, trong `captures/evidence-extra-turn/s/`). `f` là **mã vật phẩm** (A1: Kim Đan Dược `f = 1`, gói `s2c/44` trong
  `captures/v111-2026-11-22/human-trace2.jsonl` nội lực +25 mỗi lần; P5: Hoàn Linh Dược `f = 0`), `g` là ô túi. `sqnc.w()` đưa mục
  loại 4 cho **`sqnc.d(sqsz)`** (`d60` 0x15474a0).
- **`sqnc.d(sqsz)`** (`d60.out`): log `"--------------- process use item  turnModel.owner = …"`; `sqmb.g == 1` (trận tính giờ) thì thêm
  `sqla.c().e(15000)` và `sqjr.b(Z)` (`d60_g1.out`); rồi `this.a(sqsz, true)` (`a8` 0x14c002c, áp dòng unit như kết quả nước: thanh chạy
  tới giá trị mới, máu tăng nên **không có số nổi**, xem [Chữ nổi](#chữ-nổi-sát-thương-hồi-máu)); `a([B)` cho bàn; **`this.b(bên, f, g)`**
  (bên = `sqnc.a(tên)`); `y = sqsz`; `sqmx.k()` (`k46` 0x14309e0: `sqdg.d(false)`, tắt vòng chờ 9 chấm); `o = seq`.
- **`sqnc.b(III)`** (`b52` 0x1536b88): `n = sqnc.f(mã)` (tĩnh, `f53` 0x1537454). `n ≠ 0` thì `sqmx.b(bên, n)` rồi `sqkc.a()`
  (= `sqnj.a("ui_item_use")`, 0x1040a24); luôn `d(19)` (`b52_kind0.out`, `b52_kind1.out`). Trạng thái 19 đặt `E = 15` rồi về 15
  ([Máy trạng thái](#máy-trạng-thái-sqnc)).
- **`sqnc.f(mã)`** (`f53.out`): 0, 199000009, 199000059 → **1**; 1, 199000019, 199000069 → **2**; 199000079 → **3**; khác → 0 (không
  hạt, không âm, vẫn `d(19)`). `n` là mã viên của `sqkt.a(n)` (`kt.out`): 1 tim (tấm 1, động tác 10), 2 âm dương (tấm 2, động tác 11),
  3 đào (tấm 3, động tác 12).
- **`sqmx.b(bên, n)`** (`b62` 0x1447a38, `mxb.out`): lấy thanh `sqll` theo `n` (1 → `a()`/`b()` máu, 2 → `d()`/`e()` nội lực, 3 →
  `f()`/`g()` nộ, bên 0/1), đích `sqno(x + w/2, y + h/2, w − 2, h − 2)` như [chùm khi ăn viên](#chùm-6-hạt-commhsqld), rồi **9 lần**
  `sqmx.a61(sx, sy, đích, sqkt.a(n), 0, false)` → `sqld.a(sx, sy, đích, kt.i, 0, false)` (`a61.out`): 9 chùm × 6 hạt, **chờ 0 tick**
  (ăn viên chờ 4). Chỗ xuất phát, với `(x, y, w)` của thanh và `i = 0…8`:

  | `i` | `sx` | `sy` |
  |---|---|---|
  | 0 và 8 | `x + w + 60` | `y − 50 + 12i` |
  | 1…7 | `x + w + 30` | `y − 50 + 12i` |

  Ví dụ 1068×500, máu trái `(136, 109, 177, 12)`: (373, 59), (343, 71)…(343, 143), (373, 155); nội lực trái `(135, 128, 179, 10)`:
  (374, 78)…(374, 174); máu phải `(755, 109, 177, 12)`: (992, 59)… Bên phải **không lật**: cột vẫn ở bên phải thanh. Đổi `w` 177 → 100
  thì `sx` đổi đúng 77 (`mxb_w100.out`), không phụ thuộc `h`.
- **Nhánh `com.f.sqa.j`.** `sqmx.b` có nhánh khác khi byte tĩnh `com.f.sqa.j` = 1 (hàng ngang trên thanh, `mxb_j1.out`). `com.f.sqa.o()`
  (0x24b0d74, `o0.out`) chỉ đặt `j = 1` khi màn rất nhỏ (rộng `sqfr.e` < 230, hay rộng > cao ≤ 309); 1068×500, 500×1068, 1300×600 đều
  `j = 0`. Bản làm lại chỉ dùng nhánh `j = 0`.
- **Không có** số nổi, chữ, toast, hình riêng trên người: `d60`, `b52`, `b62` không gọi `sqeu`, `sqnn`, `sqmx.a(String, …)` [bin-native].

Remake (08/12): `BattleWireMapper.ItemResult` / `OfflineBattle.PlayerItem` đặt `MoveResult.ItemUsed` và `ItemBar`;
`BattleController.SprayPotion` vẽ 9 `EffectsLayer.Spray(…, Potion.Delay = 0)` từ `PotionSpray.Sources` (thanh `SidePanelView.HpRect`,
`ManaRect`, `PowerRect`) rồi phát `ui_item_use`; `BattleFlow` áp xong vào `BattleState.Item` (19), chờ `BattleFlowSpec.ItemWait` = 15
rồi về Idle. Hằng `BattleParticleSpec.Potion`. **Khác gốc:** mã vật phẩm bản làm lại khác game gốc (Kim Đan Dược là 10001, mã 1/2 là bình
mẫu của server), nên thanh chọn theo thứ bình hồi (`PotionBars.Of`: hồi máu → máu, không thì hồi nội lực → nội lực), không tra bảng
`sqnc.f`; với Hoàn Linh Dược, Kim Đan Dược kết quả như gốc. Màn dọc có thanh nội lực/nộ dựng đứng: vẫn dùng công thức trên với hình chữ
nhật thanh của remake. Thử: `BattleGemTests.A_potion_sprays_nine_bursts_…`, `A_potion_burst_flies_on_the_first_tick`,
`BattleWireMapperTests.A_potion_result_names_the_bar_it_refills`, `BattleFlowTests.An_item_result_holds_state_19_for_15_ticks_…`.

### Biểu tượng trạng thái

- `com.mh.sqgp` nạp `skill_stat_updown.png`, `fire_rage.png`, `fire_rage_ext.png`, `casting_ball.png`, `barrier.png`,
  `blood_throw.png`, `star_blue.png` [bin-Java]. Âm `skill_buff_up`, `skill_debuff` nằm trong bảng `sqmx` [bin-native].
- Đi kèm mỗi nhân vật (hàm dựng `sqa`) [bin-Java]: `sqec` (tấm 9200, động tác 0–3, dự phòng `fire_rage` / `fire_rage_ext`),
  `sqdz` (tấm 9207, 3 bước × 2 tick, dự phòng `barrier.png`), `sqee` (`sqgp.w`, 95×62, `a_(33)`), `sqnn` (chữ ở trên).
  `skill_stat_updown` là dự phòng của `sqop` (tấm 9216, 17×17). Lúc nào bật từng cái: Còn mở (thuộc phần kỹ năng).
- `star_blue` là hạt nổ combo, `chess_crystal` là hạt bay sau khi ăn: xem [Hạt bay](#hạt-bay-sau-khi-ăn).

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
| Tráo sai | Hai viên trượt sang (như Tráo), chờ, âm `board_swap_fail`, trượt về | trượt 3 tick, chờ `E = 4`, kiểm tra, trượt về, chờ `E = 4`: **10 lần cập nhật = 400 ms** từ lúc chạm tới trạng thái 15 | `sqnc.d9` trạng thái 1 → 2 (0x14bf9d0, 0x14c7e44) |
| Ăn | Bước `{1, 1, 2, 3, 4, 4, 5, 6}` của động tác 2 tấm fx `9220 + i` (bước 6 ngoài tấm: tick cuối trống), rồi ẩn ([Tấm](#tấm-viên-fx-9220)) | 8 tick = 320 ms; cả đoạn chờ chung `cu.j` tick (0 với nước thường), không so le từng viên | `sqcm.d` (clinit 0x99b708), `sqbl.a7` 0x80fd98, `sqck.b_` |
| Dây chuyền | ăn → rơi + lấp → quét lại → ăn … | ăn chờ 8 tick; rơi chờ `sqcm.a(42·N) + 1` (N hàng: 1 → 3 … 8 → 8 tick); quét 0 | [Máy trạng thái](#máy-trạng-thái-sqnc) |
| Bàn mới | Xoá kiểu hộp chéo, rồi cả bàn rơi vào | xoá ô (i, j) sau `i + j` tick, `E = 22`; rơi viên (r, c) từ hàng `r − 9` sau `(9 − r) + (c − 2)` tick, `E = 26` | `sqmx.n51` 0x1434bd8, `sqmx.o52` 0x143530c |
| Nước của quái | Con trỏ đỏ tím lướt từ ô cũ tới ô nguồn, dừng, hiện mũi tên, rồi tráo | chờ 25 tick rồi gửi `c2s/14`; khi có nước: lướt (mỗi tick nửa quãng còn lại, ≥ 2) + chờ **20 tick = 800 ms** | [Lượt của đối thủ](#lượt-của-đối-thủ) |
| Nổ Kiếm lửa | Tấm `9201`/`9202`/`9203` (dự phòng `mini_explosion_fire[_b,_p].png`) | 9 tick `{0,0,1,1,2,2,3,3,3}` = 360 ms, chờ `c` tick trước khi nổ | `com.mh.sqke`, [file] `9201.fx.bytes` |
| Rơi | Rơi nhanh dần, kéo dài theo chiều dọc | vận tốc +14 mỗi tick, bắt đầu 14; dãn dọc `1 + min(0,1; 0,0015·v)` | `sqck.b_` (0x9876cc `add 0xe`), vẽ `sqck.c14` 0x97b424, `sqcm.c` |
| Chạm đáy | Nảy tắt dần, bẹp ở đáy ô | 10 tick = 400 ms; biên độ `min(14, v/4)`; `y = M·e^(−3,5t)·sin(2,5πt)` | `sqck.b_` (0x98a120), vẽ `sqck.b13` 0x97a578, `sqcm.a(FF)` |
| Lấp | Viên mới rơi vào từ trên, bị cắt theo khung bàn | như Rơi; viên mới của một cột xuất phát ở hàng lưới 0, −1, −2 … (2 ô trên mép bàn trở lên), chờ 0, không so le giữa các cột | `sqnc.q14` 0x14fc434, `sqbl.a6`, `sqdr.a(sql, sqno)` |
| Xoá kiểu hộp | Khung cắt vuông quanh tâm viên co từ 42 về 0 | −3 mỗi tick, 14 tick | `sqck.d8` → trạng thái 5, vẽ trong `sqck.a_` 0x977554 |
| Biển báo lượt | Phóng to rồi về 1, hiện rồi mờ | Lượt của bạn / đối thủ (kiểu `c()`): 30 tick, phóng 1,4 → 1 trong 240 ms (lố rồi về), hiện 0–240 ms, mờ và dời 12 từ 960–1200 ms; biển khác: 1,3 → 1 trong 6 tick | `com.mh.o.sqd` (0x1ca84d8…), `sqmx.f33` |
| Hạt sau khi ăn | Kiếm: mỗi ô một tinh thể vọt lên rồi lao vào đối thủ; viên khác: mỗi ô một chùm 6 hạt bay thẳng tới thanh máu / nội lực / nộ hoặc người của bên đi | tinh thể: điểm phụ `20 + random(40)`, pha 1 bước `Δ/14`, pha 2 bước 20 tăng 1 mỗi tick; chùm: chờ 4 tick, bước `Δx/30`, `Δy/40` | `sqmx.a56` 0x1436d08, `sqdc`, `sqld`, [Hạt bay](#hạt-bay-sau-khi-ăn) |
| Combo | 20 sao `9204` toả tròn + chữ "x"N màu kem ở giữa đoạn | chữ 12 tick | `sqmx.c64`, `com.mh.sqel` |
| Còn N lượt | `txt_con_*` + số `mb_numbers` (×1,638) + `txt_luot_*`, vàng bên mình / đỏ đối thủ, khi gói lượt tới sau nước có cờ thêm lượt | 40 tick | `o.sqd.a2` 0x1ca33e4 gọi `a(3, 40)`; [Còn N lượt](#còn-n-lượt) |

### Viên cờ `com.mh.sqck`

- <a id="tấm-viên-fx-9220"></a>**Tấm: máy dùng tấm fx `9220 + i`, không dùng PNG (REA 03/12).** Hàm dựng `sqgp` gọi `sqgp.f()` (`f11`
  0xd152b8) trước: dựng `sqdx[9]` từ `sqdw.a(9220 + i)` (`mov w8, 9`; `add w8, w21, 0x2404`; `sqgp.e = 9220`, `sqgp.j = 9` [bin-Java]).
  Chỉ khi `f()` trả null mới nạp `chess_piece_i.png` (294×42, 7 khung 42×42, `C = rộng/7` trong hàm dựng `sqck`). Remake có đủ 9 tấm
  nên chỉ đi đường fx; ảnh `s0.png` của máy (viên đào viền nâu đậm, màu đậm) khớp khung `9223`, không khớp khung 0 `chess_piece_3`.
  Mỗi tấm có 7 động tác **trùng số hàng** `sqfa.l` của viên: 0 `{−1}`, 1/3/4/5/6 một bước (khung 0), 2 (ăn) 6 bước; hộp 168, neo 3
  [file]. Cách `sqck` vẽ khi `x` (`sqdx[]`) khác null [bin-native]:
  - Hàm dựng `sqck` gọi `sqfa.a(x[0], 0)`; `sqck.f(i)` (`f2` 0x9702f8) gọi `sqfa.b(x[i])` (GetMethodID `b` `(Lcom/mh/sqdx;)V`, chuỗi
    pool 0xee / 0x5bf1) nếu `x` khác null, không thì `i = w[i]`. `sqck.a3` (đứng yên), `a5` (tráo), `a6` (rơi) gọi `f(i)`; `a7` (ăn) không.
  - `sqfa.a(sqdx, l)` (`a5` 0xc132bc): `n = sqdx`, `m[k] = sqdu.d(k).k` (dãy tick của động tác k, theo **chỉ số**: `sqdu.d` 0xafeb98 =
    `o[i]`), `l = l`, rồi `a_(neo của động tác)`. `sqfa.b(sqdx)` (`b6` 0xc1620c) giữ `l`, `o`, `E`, gọi `a(sqdx, l)`, `a_(E)` rồi kẹp `o`.
  - `sqbl.a7` (0x80e31c, `b8` cũng vậy) gọi `ck.a(sqbl.d)` (0x80f248, `sqfa.a([[B)` `a20` 0xc2e2c0 chép bảng byte sang `m`) rồi
    `ck.a(x, y, kt.i, cu.j)`. Vậy khi ăn `m[2]` là **`sqcm.d = {1,1,2,3,4,4,5,6}`** chứ không phải dãy 12 tick trong file.
  - Vẽ: `sqck.a_` → `e18` (0x980cc8): `x` khác null (IsSameObject 0x981370) thì `sqfa.a_(sql, 0, 0)` không ảo; `sqfa.a_` (`a_8`) đọc
    `w27 = m[l][o]` (GetIntArrayRegion 0xc1ba1c, bỏ qua nếu < 0) rồi `sqfa.a(sql, w27, 0, 0)` (`a10` 0xc2af6c) →
    `n.a(sql, l, w27, A, B, h, E)` (0xc2bbe4). Tức là **động tác = hàng `l`, bước = `m[l][o]`**.
  - `sqdx.a9` (0xb1053c) coi đối số đó là **chỉ số bước**: bỏ qua nếu `bước < 0` (`tbnz` 0xb10aa4) hoặc `bước ≥ sqdv.a()` (`cmp`
    0xb10c6c; `sqdv.a` 0xafcdb8 = `g.length` = số bước). Lệch khung chia `c` (`sdiv`), vẽ 1/`c`; `c = 4` ở bậc 2 ([Cỡ vẽ](#cỡ-vẽ-tấm-trận)).
  - Kết quả: viên đứng/rơi/tráo/xoá hộp vẽ bước 0 của động tác 1/3/4/5 (khung 0 trong hộp 168 → 42, neo giữa ở (A, B)). Khung 0
    không phải lúc nào cũng phủ đủ hộp: lệch file / cỡ khung là `9220`, `9225`, `9228` (0, 0) 168×168; `9221` (0, 8) 168×152;
    `9222`, `9223` (8, 4) 156×160; `9224` (16, 12) 136×144; `9226` vàng (4, 20) 160×128; `9227` (0, 8) 168×152 [file]. Mọi lệch và cỡ
    chia hết cho 4 nên `sdiv` không cắt số (ví dụ đào `9223`: 39×40 lệch (2, 1)). Ăn: bước `{1,1,2,3,4,4,5,6}` của động tác 2 = khung 2, 2, 3, 4, 5, 5, 6 của tấm (lệch
    file: `9220` bước 3 (0, 4), bước 4 (8, 0), bước 5 (0, 56); `9228` bước 4 (28, 0), bước 5 (52, 0)) và **tick cuối trống** (bước 6
    ngoài 6 bước). Khác PNG (khung 1…6): khung 1 của tấm (bước 0) không bao giờ hiện. Dãy 12 tick của file không dùng.
  - Trong lúc chờ `d` của hàng 2, `sqck.a7` đã gọi `b_(2)` (`o = 0`, `sqck.b_10` 0x976c24), và `a_12` không có nhánh riêng cho hàng 2,
    nên viên vẽ bước `m[2][0] = 1`, không phải khung đứng yên.
  - Remake (03/12): `PieceView` vẽ `SheetView(9220 + tấm, 1/4)` với động tác `PieceDraw.Action = Row`, bước `PieceDraw.Frame`;
    co giãn (nảy, rơi) bằng `localScale` của nút `Scale` đặt ở `(A, tâmY + dời)`, xoá hộp bằng `RectMask2D`. `BattleViewSpec.PieceSheet`,
    `PieceSheets`; `BattleArt.asset` có tấm `9220…9228`, bỏ `chess_piece_*`. Kiểm tra: `PieceArtTests`.
- **Mã viên → tấm** (`sqkt.a()` 0x1098e80, hàm dựng `sqkt(e, f, g, h, i)`: `e` mã trong gói, `f` loại, `g` bit, `h` cấp, `i` tấm)
  [bin-native]:

  | Mã | Loại | Cấp `h` | Tấm `i` (fx `9220 + i`) |
  |---|---|---:|---|
  | 0…5 | kiếm, tim, âm dương, đào, giọt, sao | 1 | 0…5 |
  | 10 | kiếm (Kiếm lửa) | 2 | **8** |
  | 11…15 | như 1…5 | 2 | 1…5 |
  | 20…25 | như 0…5 | 4 | 0…5 |
  | 70 | vàng | 1 | 6 |
  | 90, 99 | (đặc biệt, `g` = 0 / 0x1000000) | 1 | −1 (không tấm) |

  Đối số tấm của cả 21 lần `new sqkt` trong `sqkt.a1` (0x1098e80) là `[0,1,2,3,4,5, 8,1,2,3,4,5, 0,1,2,3,4,5, 6, −1, −1]`
  [bin-native].
  - **Cấp 2/4 không vẽ khác.** `sqbl.a4` (0x8092b0) truyền `kt.h` vào `sqck.a(B)` (`a4` 0x9736c8), hàm này **bỏ qua byte** và chỉ
    đặt `J = sqtf.a(4)` (ngẫu nhiên 0…3). Không hàm vẽ nào trong 21 hàm của `sqck` và ~93 hàm của `sqmx` đọc cấp; ngoài
    `sqbl.a4/a5/a6` chỉ `sqnc.a12/b13` (logic ghép, nâng cấp) đọc `sqkt.h` [bin-native]. Khác biệt duy nhất trên màn: mã 10 dùng
    tấm 8 (Kiếm lửa); 11–15 và 20–25 dùng đúng tấm cấp 1.
  - **Tấm 7** (fx `9227`, dự phòng `chess_piece_7`) được nạp (vòng 9 tấm trong `sqgp`) nhưng không mã viên nào trỏ tới tấm 7 ở 1.1.2 [bin-native].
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
- **Bộ đếm 1000…1035 (không phải mở màn).** Hàm dựng `sqbl` gọi `sqck.c(t, 1035)` cho 64 ô với `t` = 1000 ở 4 ô giữa, tăng 2
  mỗi vòng ra ngoài tới 1012 ở 4 góc [bin-Java]; `sqck.c` (`c0` 0x96fe60) đặt `f = t`, `t = 1035` (0x970224), `g` bắt đầu 0. Mỗi
  tick `sqck.b_`: `g < t` thì `g + 1`, không thì `g = 0` (vòng **1036 tick ≈ 41,4 s**); `g == f` thì `u = true`, `u` và
  `g == f + 3` thì `u = false` (0x9840f4, 0x985b08) [bin-native]. `u` chỉ được đọc trong `b_` để tự tắt; không hàm vẽ nào đọc
  `u`, `g`, `t`, `f` (`u` là trường private) [bin-native, bin-Java]. Đây là một "sóng" từ giữa ra góc mỗi ~41 s **không có hình
  vẽ** ở 1.1.2. Cảnh cả bàn rơi vào là `sqmx.o()` ở trạng thái 0 (xem [Bàn mới](#ăn-nổ-rơi-dây-chuyền)); trận mới có đi qua
  trạng thái 0 lúc mở màn hay không: Còn mở.
- `sqck.b_` còn bộ đếm `K`, `J` (`K + 1`, tới 4 về 3; `J` khởi đầu ngẫu nhiên từ `a(B)`) trong nhánh theo hàng `l − 2`
  (0x985180); dùng để vẽ gì: Còn mở.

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
  [bin-native]. Trạng thái `a`: 1 `a(f, x, y)` (đối số: **bit hướng, x, y**; con trỏ + mũi tên hướng; `a10` 0xbff6d8 ghi `a = 1`,
  `f`), 2 `c(x, y)` (đứng ở ô, 0xbff238), 3 `a(x1, y1, x2, y2)` (lướt giữa hai ô, 0xbfea68; tới nơi → 2), 4 `d(x, y)` (0xbffd0c: khung
  `9215` bước 0, 0, 1, 1 theo bộ đếm `j` rồi → 2), 0 sau `hide()` [bin-native, giả lập `ex4.py`, `ex5.py`, `ex7.py`].
- <a id="mũi-tên-con-trỏ-sqex"></a>**Bộ đếm `e` và mũi tên của con trỏ (sửa 02/12).** `a_()` (0xbfbe9c) đọc trạng thái trước rồi mới
  tăng `e` (0xbfdd18, quấn ở 7, 0xbfe040): `e` chỉ tăng ở trạng thái **1** và **3** (cả tick lướt tới nơi), đứng yên ở 2, 4 và 0 (ẩn).
  `a(f, x, y)`, `c`, lướt không đặt lại `e`; chỉ `d(x, y)` đặt `e = 0`, `j = 0` (0xc003f0, 0xc00268). Giả lập: từ `e = 4`, trạng thái 1
  và 3 cho 5, 6, 0, 1; trạng thái 2 giữ 4; lướt tới nơi ngay trong tick đầu vẫn 4 → 5. Bản cũ ghi "tăng mỗi tick" và "`e < 3` chọn bước
  `9215`": sai (bước `9215` theo `j`).
  - Trạng thái 1 vẽ khung `k[g]` neo 3 ở (A, B) rồi mũi tên `l[g]` (`9241` bên mình, `9244` bên kia) bằng `sqdx.b(sql, 0, x, y, phép,
    neo, 0)`, cùng khung với gợi ý `sqdp`; tấm mũi tên chỉ **lên**. Lệch là hằng (giả lập với tấm `9215`, `9243` thay chỗ cho cùng số;
    A, B = 105, 147 và 200, 50):

    | Bit | Hướng | x | y | Phép | Neo |
    |---:|---|---|---|---:|---:|
    | 1 | trái | A − 14 (`e < 3`), A − 15 | B + 1 | 6 | 10 |
    | 2 | phải | A + 15, A + 16 | B − 2 | 5 | 6 |
    | 4 | lên | A | B − 17, B − 18 | 0 | 33 |
    | 8 | xuống | A | B + 18, B + 19 | 3 | 17 |

  - Chỉ thấy được khi `sqmb.g == 1`: ở chế độ khác mọi `d(s)` gọi `sqmx.m()` (ẩn con trỏ), và nước quái đặt trạng thái 1 (`sqmx.b47`)
    ngay trước `d(1)` trong cùng tick. Remake không có chế độ giữ con trỏ qua các trạng thái (con trỏ ẩn khi tráo, `BoardView.Swap` →
    `Deselect`), nên chỉ sửa hình học và bộ đếm: `BoardView.ArrowAt` (`BattleBoardSpec.Cursor.ArrowNearDx/Dy`, `ArrowFarDx/Dy`,
    `ArrowTransform`, `ArrowAnchor`, `ArrowSwitch`) vẽ bằng `DrawRegion.Place` như gợi ý; `StepMarks` tăng bộ đếm chỉ khi con trỏ hiện
    và đang chỉ (`Point`) hoặc đang lướt (`Glide`); `Deselect` dừng lướt (như `hide()` → trạng thái 0). Bản trước xoay mũi tên lệch 90°
    và dùng lệch 8/9 của gợi ý.
- <a id="cỡ-vẽ-tấm-trận"></a>**Cỡ vẽ tấm trận (`sqdx.c`).** `sqdx` chỉ được dựng ở `sqdw.d(sheet)` (0xb2163c): `new sqdx(…, sqdw.a(sheet, sqk.b()))`;
  `sqdw.a(sheet, k)` (0xb246e8) trả `2k` khi `k` là 1 hoặc 2 và `sheet` nằm trong mảng tĩnh `sqdw.d`, không thì `k` (`lsl`
  0xb24b44) [bin-native]. `sqdw.d` (clinit 0xb24b6c, 39 số): 9209, 9215, 9220…9228, 9241, 9243, 9244, 9245, 9201, 9202, 9203, 9216
  và các tấm kỹ năng `1000099…4007099`; không có 9204, 9212, 9206. `sqk.b()` = bậc tài nguyên, máy thử = 2 (Frida 30/11,
  `events/06-map-mobs.md`). `sqdx.a9`/`b12` chia lệch khung cho `c` (`sdiv` 0xb11224) và vẽ tỉ lệ `1/c` (`fdiv` 0xb11d6c, 0xb17b24)
  [bin-native]. Vậy ở bậc 2: các tấm trong danh sách vẽ **1/4** cỡ tấm (`c = 4`), 9204, 9212 vẽ **1/2** (`c = 2`); bậc 1: 2 và 1;
  bậc 4: 4 và 4. Khớp file: khung `9243` 172/4 ≈ 42 (ô), khung viên `9220` 168/4 = 42, `9215` 248/4 = 62 [file].
- **Gợi ý.** `sqcz.f()` trả true **một lần** khi `now − c ≥ 10000` ms (`c` = mốc đầu lượt, đặt ở `sqcz.a2/a3/b4`) (0xa05014
  `mov 0x2710`) [bin-native]. Khi đó `sqma.c13` (đang ở trạng thái 8) quét các ô 2…9 × 2…9, gom mọi nước đi được bằng
  `sqnc.a(sqjr, hàng, cột, 2, …)` vào danh sách, lấy một nước ngẫu nhiên (`sqtf.a(n)`) rồi `sqmx.a(sqcv)` (`a48` 0x1431df0) →
  `sqdp.a(x, y, hướng)` [bin-native]. `sqmx.l()` ẩn nó (`sqdp.a()`). `sqdp` (dự phòng ảnh `sqgp.f9900o[0]`) vẽ mũi tên `9241`
  bằng khung `sqdx.a(0, 0, 0)` (động tác 0 bước 0) qua `sql.a47`: bit 1 (trái) phép 6, lệch (−n, 0), neo 10; bit 2 (phải) phép 5,
  (+n, 0), neo 6; bit 4 (lên) phép 0, (0, −n), neo 33; bit 8 (xuống) phép 3, (0, +n), neo 17 (giả lập `sqdp.a_4` 0xac1768, 01/12); `n` = `8`
  khi `d < 3`, `9` khi `d ≥ 3`, `d` chạy 0…6, **chỉ tăng ở tick đang hiện gợi ý** (`b ≠ 0`; `sqdp.a_5` 0xac3778, 0xac3a6c–0xac3a70; verify 03-68) và **không** đặt lại khi hiện gợi ý (`sqdp.a` 0xac0e34 chỉ ghi `A`, `B`, `b`, `c`). Remake `BoardView.Step`: `if (_hintOn)` mới tăng `_hintTick`.
  `sql.a47` (giả lập `fix03emu/rot3.py`): phép 3, 5 cộng `x += w`; phép 3, 6 dời thêm `h` theo y; rồi áp neo bằng `w`, `h` **chưa xoay**;
  góc libgdx 0 / −180 / −90 / −270 quanh góc trên-trái. Remake (01/12): `DrawRegion.Place`, `BattleBoardSpec.Cursor.HintTransform/HintAnchor`.
  Kéo chéo đúng 45° (`|Δcột| = |Δhàng|`) đổi theo **ngang**: chỉ đổi dọc khi `|Δhàng| > |Δcột|` (giả lập `sqjg.b` với `sqno.a` = 1000,
  `v0105/settle/drag_xorigin.py`: (1, 1) → phải, (−1, ±1) → trái, (1, 2) → xuống; verify 03-75, sửa cách đọc `cmp`/`b.le` 0xfe0a5c cũ; remake
  `BoardView.DragMove`)
  (0xac1c1c, 0xac43bc) [bin-native]. `sqcz.e()` so `now − c` với `sqcz.a = 15000` (0xa04b24): sau 15 s, khi `sqmb.g == 0`,
  `sqma.c13` đổi sang trạng thái 15 ([Đồng hồ lượt](#đồng-hồ-lượt)) [bin-native].

### Ăn, nổ, rơi, dây chuyền

- **Đoạn ăn.** `sqcu` giữ một đoạn: `b, c, d` (hàng ngang: ô đầu, độ dài) và `e, f, g` (hàng dọc), `j` (số tick chờ) [bin-Java].
  `sqbl.a7` (0x80e31c) / `b8` (0x80fe00) đi qua từng ô của đoạn, gán bảng khung `sqbl.d` rồi `sqck.a(x, y, kt.i, cu.j)` → hàng 2
  [bin-native]. `cu.j` chỉ được ghi ở `sqnc.a2` (`a(IIIIZI)V` 0x14a5dd0, tham số thứ 6, 0x14a7d40); `r()` (quét bàn, `r15`
  0x1500a10) truyền **0**; `a12`/`b13` (từ checkMixing) chép `j` của một đoạn có sẵn; `a46` (kỹ năng) truyền một giá trị chưa gỡ
  [bin-native]. `sqbl.a7/b8` đưa **cùng một `cu.j`** cho mọi viên của đoạn (0x80fa54): không so le theo viên, cả đoạn chờ `j` tick
  rồi chạy 8 khung ăn. `sqbl.a7` trả thời gian của đoạn = `sqcm.e + cu.j`, `sqcm.e = sqcm.d.length = 8` (0x80fd98, clinit
  0x99bf14) [bin-native].
- **Kiếm lửa.** `com.mh.sqke(i)`: `i` 0…2 → tấm `9201 + i`; không có thì `mini_explosion_fire_p.png` (0), `_b.png` (1),
  `mini_explosion_fire.png` (2), 4 khung [bin-Java, bin-native `f1` 0x104419c]. `sqke.a(x, y, c)`: `c == 0` thì chạy ngay động tác 1,
  không thì giữ động tác 0 (rỗng) và đếm `c` xuống 0 rồi mới nổ; xong thì ẩn (`F = false`) (`a2` 0x10459a4, `b_` 0x104634c)
  [bin-native]. File: động tác 1 = 9 tick `{0,0,1,1,2,2,3,3,3}`, hộp 192×192, neo 3 (giữa) [file]. `com.mh.sqef` giữ mảng
  `sqke[]` [bin-Java].
- **Rơi và lấp.** `sqnc.q14` (0x14f71f0, chuỗi `" dropAllRows "`) đi qua hàng 2…9 (`cmp 0xa`) và gọi `sqmx.a(r1, c1, r2, c2,
  kt, …)` → `sqbl.a6` → `sqck` hàng 3 [bin-native]. Toạ độ = `(ô − 2)·42 + gốc` (0x80b8b0: trừ 2 cả bốn số) [bin-native], nên
  ô ở trên viền cho toạ độ phía trên bàn và bị khung cắt che. Trong `q()`: mảng `int[12]` theo cột (0x14f7fac); viên mới của cột c
  (2…9) có hàng xuất phát `k = 0, −1, −2, …` (giảm ở 0x14fc71c), hàng đích `arr[c] + k` (0x14fa764), lấy từ `sqjr.o[sqjr.p++]`
  (0x14fc0f8); số tick chờ truyền vào `sqck` là **0** cho viên mới (0x14fc434) và viên cũ (0x14f9944): **không so le giữa các
  cột** [bin-native]. Viên mới thấp nhất xuất phát ở hàng lưới 0, tức 2 ô trên mép bàn.
- **Bàn mới** (trạng thái 10 → 0) [bin-native]: `sqmx.n()` (`n51` 0x1434bd8) gọi `sqbl.c(i, j).d(42, i + j)` cho i, j = 0…7: xoá
  kiểu hộp, ô (i, j) chờ `i + j` tick (lan chéo), trả 22. `sqmx.o()` (`o52` 0x143530c): cột c = 2…9, hàng r = 9…2,
  `sqbl.a6(r − 9, c, r, c, kt, chờ = arr[c] + (c − 2))`, `arr[c] + 1` sau mỗi viên (0x1435cb8): viên (r, c) rơi 9 hàng (378) từ
  hàng `r − 9`, chờ `(9 − r) + (c − 2)` tick: dưới lên, trái sang phải, mỗi bước 1 tick.
- **Âm.** Trạng thái 2 phát `board_swap_fail`; `board_fill` ở trạng thái 0 và 10 (`d9` 0x14ca8e4), `board_upgrade` trong
  `sqnc.a11` (0x14ea8b4), `board_turn` trong `sqmx.f33` (0x13f6ad8) [bin-native].
  - <a id="tráo-không-có-âm"></a>**Tráo không có âm** (02/12). Giả lập cả đường tráo: `sqnc.a(IIIIZ)` 0x1502a88 (→ `d(1)`), `d(1)`
    (`sqmx.a(IIII,kt,kt)` 0x14362f0 → `sqbl.a5` 0x809ee4 → hai `sqck.a(IIIIIB)` 0x973b1c → `d`, `a(B)`, `f(I)`, `b_(4)`; `sqjr.a(IIII)`,
    `sqjr.b(Z)`), tick trạng thái 1 của `sqnc.a()` 0x14b0954 (→ `d(2)` hay đoạn ăn), và 3 tick trượt `sqck.b_` 0x9831a8: không lời gọi
    `sqnj` nào. Chuỗi `board_swap` chỉ được nạp trong `register_methods` của `sqfp` (bảng tên âm, 0xc881e0), còn `board_swap_fail`,
    `board_fill` có trong bảng chuỗi của `sqnc` và `board_turn` trong của `sqmx` (`strref.py str`). Remake bỏ `board_swap` lúc vào `Swap`
    (`BattleFlow.SoundSwap` đã xoá); `SoundSpec` vẫn giữ dòng âm lượng vì nó chép bảng `sqfp`. Thứ tự đợt của gói ở
  [05-battle#từng-đợt](events/05-battle.md#từng-đợt).

### Máy trạng thái `sqnc`

`sqnc.a()` (0x14b0954): nếu `E ≥ 1` thì `E − 1` rồi thoát; chỉ khi `E < 1` mới chạy việc của trạng thái `f` (bảng 0x5c8512).
Trạng thái đặt `E = n` chạy việc của nó ở lần cập nhật thứ n + 1 (1 lần = 1 tick 40 ms) [bin-native]. `sqma.a()` (`a11`
0x12ce8f0) bọc nó: `J.a()` (`com.mh.sqh`) đúng thì gửi `sqnh.b().j(o)`; rồi nếu `sqma.E < 1` gọi `super.a()`, không thì
`sqma.E − 1` và về 0 thì gọi `super.a(u, F, H, G, I)`; trong lúc `sqma.E ≥ 1` máy gốc **dừng** [bin-native 0x12cf370…0x12d02ac].

`sqnc.d(s)` (`d9` 0x14c4cf0, bảng 0x5c8540, đích tính từ 0x14c7694) [bin-native]: log `SQControllerManager.changeState(s):
keepTimerNextTurn=t`; `sqmx.l()` (ẩn gợi ý); `sqmb.g != 1` thì `sqmx.m()`; `s ∉ {1, 2, 7, 8}` và `!t` thì `sqcz.d()` (dừng đồng
hồ); `t = false`; switch; `f = s` (0x14c9bb4); `sqmx.a(s == 11)` (0x14cb5e0).

| s | Khi vào (`d9`) | `E` | Mỗi tick khi `E` hết (`a()`) | Ai đặt |
|---:|---|---:|---|---|
| 0 | `sqmx.b(true)`, âm `board_fill`, `sqmx.o()` (cả bàn rơi vào) | **26** (0x14cd7e4) | `sqma.d()` (`d15`): `h` → 7, không thì `sqnh.C()` + 15 | tick 10 |
| 1 | `sqmx.a(r1, c1, r2, c2, kt1, kt2)` (hai viên trượt), `sqjr.a(IIII)` đổi dữ liệu, `sqjr.b(Z)` | **4** (0x14d6894) | `sqjr.w()`; vòng chờ `sqdg` đang hiện thì chờ; log `getAreaScoreFromSwapNode`; `sqjr.l > 0` → 3 (0x14bf884), không → 2 (0x14bf9d0) | `sqnc.a(IIIIZ)` (`a25` 0x1502a88), cả khi nước sai |
| 2 | âm `board_swap_fail` (0x14c7e44), trượt về (cùng hàm), đổi lại dữ liệu | **4** (0x14d96c8) | → 15 (0x14b1cac) | tick 1; `sqma.a/b(sqsz)` (0x12ed060) |
| 3 | có đoạn (`sqjr.l > 0`): `E = 0` rồi checkMixing (`a10`) nâng `E` lên thời gian lớn nhất của các đoạn (`sqmx.a56` 0x1436d08 → `sqbl.a7` = `8 + cu.j`); không có đoạn → 15 | **8** với nước thường | → 4 (0x14b2554) | tick 1, 5, 11 |
| 4 | `q()` = `dropAllRows` (`q14`) | **`sqcm.a(42·N) + 1`** (0x14fd294 `mul 0x2a`, 0x14fe394) | → 5 (0x14b2690) | tick 3 |
| 5 | `r()`: quét bàn, ghi đoạn mới với `j = 0` | 0 | → 3 (0x14b1de8) | tick 4, 11 |
| 7 | `v()` (`v68`): `sqmx.c(II)`, `sqmx.f(j)` (biển lượt), `sqmx.b(…)` | **15** khi bên đi là quái (0x155eb48), **5** chỉ khi bên đổi (0x155eee0); thêm lượt cùng bên không ghi `E` (= 0). Remake `BattlePacing.TurnWait` | → 8 (0x14b21a4) | `sqma.d()`, `e61` |
| 8 | bật đồng hồ lượt (`sqmb.g == 9` → `s()`: `sqcz.d()` + `sqcz.a(J)`; không → `t()`: `sqcz.b(J)`) | — | `sqmx.c()`, `sqjr.w()`; chỉ trạng thái này nhận chạm | tick 7, `u66` |
| 9 | `sqmx.b(true)`, ẩn hộp Kỹ năng `sqv` và Túi đồ `sqm` | **30** (0x14c7c24) | `E = sqmx.g(i)` (banner, 51), `sqll.h(i)` (người thua `b(4)`), → 16 đè `E = 15` ([dòng thời gian](#hết-trận-dòng-thời-gian)) | `a48` (kết quả trận), `a50` (huỷ trận) |
| 10 | `sqmx.b(true)`, âm `board_fill`, `sqmx.n()` (xoá cả bàn) | **22** (= giá trị `n()` trả, 0x14ccd28) | → 0 (0x14b27d0) | `a44` (bàn mới từ server), `a46` (kỹ năng), tick 20 |
| 11 | `this.a(u, O, Q, R, S, T)` (áp kỹ năng) | — | `sqjr.j ≥ 1` → 5, không → 3 (0x14b40a8) | `a45` ("receive skill affect") |
| 15 | `sqmx.b(true)`, `sqmx.l()`; `sqmb.g ≠ 1` thì `sqmx.m()` (ẩn con trỏ); **luôn** ẩn `sqv`/`sqm` với mọi `g` (giả lập `d(15)` 0x14c4cf0 với g = 0, 1, 9: `captures/evidence-static-rea/sr-board/s/d9_15.py`, 03/12) | — | xử lý gói chờ `y` (`sqsz`): cờ `J`, `sqjr.d.f()`, `w()`… | tick 0, 2, 19; `sqma.c()`, `sqma.c13` (15 s), `a46`, `d39` |
| 16 | — | **15** (0x14c83a8) | `sqma.b()` (`b12`, gọi `o()`) | tick 9 |
| 19 | — | **15** (0x14c8900) | → 15 (0x14b18f8) | `b52` sau mỗi kết quả bình ([Dùng bình](#dùng-bình-trong-trận)); remake `BattleState.Item` |
| 20 | `U = true`, `sqmx.p()` | **20** (0x14c87b0) | → 10 (0x14b2418) | không thấy lời gọi hằng 20 |

Trạng thái 6, 12, 13, 14, 17, 18 rơi vào nhánh mặc định của cả hai bảng (không làm gì).

**Một nước đi:** chạm (trạng thái 8) → **1** (trượt 3 tick, `E = 4`) → kiểm tra ở client (0x14bf834 `b.le`) → có đoạn: **3**
(ăn, 8 tick) → **4** (rơi + lấp) → **5** (quét) → **3** … → hết đoạn → **15**. Không có đoạn: **2** (trượt về, `E = 4`) → **15**.
`sqcm.a(d)` (0x99a1d4): `s = 0, n = 0, v = 14; while (s < d) { s += v; n++; v += 14 }; return n`, nên rơi N hàng chờ
N = 1 → 3, 2 → 4, 3 → 5, 4 → 6, 5 → 6, 6 → 7, 7 → 7, 8 → 8 tick (đã gồm `+ 1`); 10 tick nảy (`L`) không cộng vào `E`
[bin-native].

### Lượt của đối thủ

- **Đổi lượt.** Vào trạng thái 7, `v()` gọi `sqmx.f(j)` (`f33` 0x13f6ad8): luôn `y.b(j)` (ánh chớp khung); `Q != j` (và `sqmb.g != 9`) thì
  phát `board_turn`; chỉ khi `Q != j` và `sqmb.g ∉ {1, 9}` mới `P.a(j == 0 ? 1 : 2, 30)` rồi `Q = j` (giả lập `f33`, sửa 01/12; remake
  `BattlePacing.TurnBanner`) (0x13f7b64 `mov w4, 0x1e`): `turn_mine` khi bên 0 (mình), `turn_theirs`
  khi bên 1, **30 tick = 1,2 s**; đang hiện "Đang đợi đối thủ!" (`O.b() == 5`) thì `O.hide()` [bin-native]. `O.hide()` chỉ nằm
  trong nhánh biển lượt này (`f33` 0x13f6ad8); đổi lượt mà không hiện biển (cùng bên, hay `g ∈ {1, 9}`) thì biển chờ giữ nguyên. Remake
  (02/12): `BattleController.ShowTurn` chỉ tắt biển chờ trong nhánh `BattlePacing.TurnBanner`; trước đó tắt ở mọi lần đổi lượt. Rồi `E` 15 hoặc 5
  (bảng trên), trạng thái 8 bật đồng hồ.
- **Quái** (`sqnc.m = true`, đặt trong hàm dựng khi `sqjr.a(1, 0).b()`): `sqma.a(ZZ)` (`a8` 0x12c9e74, log `receiveTurn = `)
  gọi `J.a(…)` (`com.mh.sqh.a(ZZZZI)`): trả true thì gửi ngay, không thì đặt `sqh.b = 25`; `sqmx.a(1, k, l)` (`a41`) đặt con trỏ
  màu 1 (đỏ tím) đứng ở ô `(k, l)` cũ. `sqh.a()` (0x6e44f0) đếm `b` về 0 rồi `sqma.a()` gửi `sqnh.b().j(o)` = **`c2s/14`**
  (`new sqm(14)`, uuid, int `o`; `sqnh.j85` 0x162fc94) [bin-native]. Tức tới lượt quái, client chờ **25 tick (1 s)** (hoặc gửi
  ngay) rồi xin nước của quái. Điều kiện (giả lập 01/12, checklist 03 #71): `sqh.a(z3, !h, z2, m, g)` trả true (gửi ngay) khi
  `z3 ∧ h ∧ ¬z2 ∧ m ∧ g ≠ 1`, đặt `b = 25` khi các điều kiện đó trừ `h` còn sai; `h` chỉ bật ở gói lượt `sqnc.a43` (0x1522f8c). Remake
  (01/12): `BattleFlow.TakeTurn` xin nước quái ngay khi đã có gói lượt (`TurnNotice.Seen`), chỉ chờ `Mob.RequestDelay` khi chưa có; nghĩa
  `z2`, `z3`, `m` chưa gỡ nên remake coi chúng đúng cho mọi lượt quái. **Sửa sau xác minh lần 2:** `sqma.a8` lưu `h` **trước** khi gọi
  `super.a(ZZ)` (`sqnc.a` 0x1522558 bật `h` ở mọi gói lượt), nên `!h` chỉ đúng ở gói lượt **đầu tiên** của trận: lượt quái đầu chờ 25
  tick, các lượt sau gửi ngay; gói lượt mới đặt `b = 0` (`sqh.a2` 0x6e3efc). Remake: `OnTurn` đặt
  `TurnNotice.First` ở gói lượt đầu (đang `None`/`Waiting`), `Seen` ở các gói sau, rồi xoá `MobDelay`; `TakeTurn` chỉ đặt `MobDelay = 25`
  khi `TurnNotice.First` (rồi sang `Seen`).
- **Con trỏ quái** (checklist 03 #72, #73): `(k, l)` là ô con trỏ dùng chung hai bên (khởi (5, 6) lưới viền = hàng 4, cột 3 trên bàn;
  chạm của mình cũng ghi vào). Nhận lượt quái → con trỏ đỏ hiện ngay ở `(k, l)`; nước đầu tiên lướt từ `(k, l)` tới ô nguồn. Remake:
  `BoardView.LastCell`, `MobTurn()`, `Glide(bên, đích)`, `BattleBoardSpec.Cursor.StartCell`. Bước lướt (`sqex.a_` 0xbfcaac–0xbfcaf4,
  verify 03-72): `d < 2` thì về đích, không thì ⌊d/2⌋, tức d = 2, 3 đi 1; remake `GlideStep` = max(`GlideMin` 1, d/2).
- <a id="lượt-về-mình-không-con-trỏ"></a>**Lượt về mình: game gốc không có khung xanh, remake có** (REA 07/12, người dùng hỏi "lượt quái xong quay lại
  mình không hiện ô xanh à"). Gói lượt `sqnc.a43` (0x1522558) chỉ ghi `K`, `J`, `h` và gọi `sqmx.r()` (tắt biển chờ); vào trạng thái 7
  `sqnc.v68` (0x15586e8) gọi `sqmx.a(IIZ)` (hiệu ứng), `h(I)`, `c(II)` (combo), `f(I)` (biển lượt, ánh chớp khung), `b(Z)`; không lời
  nào đặt con trỏ (`sqmx.a43(II)` chọn ô xanh chỉ gọi khi chạm). `sqma.a8` (0x12c9e74, `receiveTurn`) thoát ngay khi đối số đầu sai
  (`tst w22; b.eq` 0x12caebc), nên con trỏ đỏ `a41` chỉ có ở lượt quái. Thêm nữa `sqnc.d9` ẩn con trỏ ở mọi `d(s)` khi `sqmb.g ≠ 1`
  (jtrace `nc_a43`, `nc_v68`, `ma_a8`). Vậy game gốc: lượt về mình **không** hiện khung nào; khung bàn giữ `mb_board_frame_red` tới lần
  chạm đầu (`sqex.g` vẫn 1). Khung xanh ngọc chỉ hiện khi chạm chọn viên. **Remake khác có chủ ý** (chủ game chọn 07/12: "chưa chạm nó
  hiển thị rồi, làm cái ô xanh đó"): mọi trận làm như Bạch Hổ của game gốc. `BattleController.ShowTurn` của mình gọi `BoardView.MyTurn()`,
  khung xanh đứng ở ô cuối (`_lastCell`: ô quái vừa đi, lượt đầu là ô ban đầu), khung bàn chuyển xanh luôn; tự chơi lướt tiếp từ đó
  (xem "Nước tự chơi không hiện con trỏ" ở mục Nút trong trận).
  **Vừa vào trận** (REA 07/12, jtrace `sqmx.t10` 0x13d5040): `sqmx` tạo con trỏ `B = new sqex` rồi `B.c(x, y)` ở một ô (trạng thái 2,
  màu 0 xanh ngọc, tức là hiện), nhưng hàm dựng `sqnc` gọi ngay `d(0)` (`sqnc.d9` → `sqmx.m()` ẩn con trỏ khi `sqmb.g ≠ 1`), rồi gói lượt
  đầu → `d(7)` ẩn lần nữa. Vậy trận thường **không** có khung xanh lúc mở màn; chỉ Bạch Hổ (`g == 1`, không ẩn) thấy khung xanh đứng ở ô
  ban đầu. Chỗ đặt con trỏ trong `sqnc`/`sqma` chỉ có: `k()` (chọn ô, `sqmx.a43`, gọi từ chạm và các gói nước đi), `u()` (khung zoom
  `9215` đầu lượt, chỉ qua `s2c/1261`), `a41`/`a45`/`b47` (lượt quái). Remake: lượt đầu của mình hiện khung xanh ở ô ban đầu
  (`BattleBoardSpec.Cursor.StartCell`) ở mọi trận, như Bạch Hổ của game gốc (khác có chủ ý, ở trên); lượt đầu là quái thì khung đỏ.
- **"Đang đợi đối thủ!"** (checklist 03 #43): hết trạng thái 0 mà chưa có gói lượt (`sqnc.h` sai) → `sqnh.C()`, trạng thái 15, `O.a(5, −1)`;
  gói lượt `a43` tắt biển (`sqmx.r()`) và đặt `h`. Remake: `BattleFlow` giữ `TurnNotice`, hết Fill mà chưa có (`None`) thì `Waiting` và `IBattleStage.Waiting(true)`
  (`BattleController` hiện `txt_waiting`), `OnTurn` gọi `Waiting(false)`. Lượt đầu chỉ tới từ `OnTurn` (không còn lấy sẵn từ
  `BattleStart.PlayerFirst`).
- **Nhận nước quái** `sqma.a(p1…p5)` (`a7` 0x12c8574, log `actionOpponentSwapChess`) [bin-native]:
  - đối thủ người (`m` false): gọi ngay `sqnc.a(p1…p5)`.
  - quái: `sqmx.a(p1, k, l, p2, p3)` (`a45` 0x142f3d8): `sqex.b(p1)` (màu theo bên), `sqex.a(x1, y1, x2, y2)` = **lướt** từ ô cũ
    tới ô nguồn (trạng thái 3 của con trỏ); rồi `sqma.E = 20`: sau **20 tick (800 ms)** mới gọi `sqnc.a(p1…p5)`.
  - `sqnc.a(p1…p5)` (`a42` 0x1521d10, log `receive opponent swap node`): `sqmx.b(p1…p5)` (`b47` 0x1430e5c) đặt con trỏ trạng thái 1
    (khung + mũi tên theo hướng `sqmx.a(p2, p3, p4, p5)`) ở ô nguồn, rồi `a(p2, p3, p4, p5, false)` → trạng thái 1: tráo như bên
    mình.
- Tóm lại với quái: biển lượt 1,2 s ‖ chờ 25 tick → `c2s/14` → chờ server → con trỏ lướt + 20 tick → tráo → dây chuyền.

### Xếp lại bàn và lệch bàn (chế độ Online)

Báo lỗi 03/12 (Online, không tự đánh): "tự dưng vẽ lại bàn cờ và không hiển thị thông báo". Kiểm bằng trận thật của server, không suy luận:

- **Trận ghi lại.** `game-server/tests/battle_replay_tcp.rs` đánh một trận qua TCP (server thật, kho trong bộ nhớ, mầm 22; quái không
  chết, kỹ năng đủ ba kiểu bàn) và ghi từng gói vào `game-server/tests/vectors/battle-replay.txt`: 166 nước mình, 157 lượt quái, 13 kỹ năng
  quái (2 không đụng bàn, 9 phá ô, 2 kiếm lửa), **9 lần xếp lại bàn** (5 sau nước mình, 3 sau nước quái, 1 sau kỹ năng). Người chơi chọn
  nước để lại ít nước nhất (`starving_move`) cho bàn hết nước sớm.
- **Chạy lại ở client** (`BattleReplayTests`): gói đi qua đúng đường Online `PacketRouter → RemoteBattleSession → RemoteBattleSource →
  BattleController/BattleFlow → BattleStage`, client gửi đúng nước server đã nhận (so từng byte), gói trả lời tới sau 1, 7, 30 tick, hay
  2–42 và 3–28 tick ngẫu nhiên (giữ thứ tự như TCP). Mỗi lần tới lượt mình: CRC bàn của flow bằng CRC server, hình từng ô trên màn bằng
  bàn của flow. Mỗi lần xếp lại: vào trạng thái 20, biển `txt_no_move` hiện ≥ 19 tick (rõ hẳn ≥ 11 tick) rồi mới xoá bàn (10) và đổ bàn
  mới (0) đúng bàn server gửi; số lần vào trạng thái 0 = 1 + số lần xếp lại. Remake không có đường nào khác dựng lại cả bàn, nên bàn đổi
  mà không có biển chỉ có thể là bàn client **lệch** bàn server (viên rơi của server đổ lên bàn khác, quái đi nước trên bàn khác), không
  phải bàn mới không kèm biển.
- <a id="lượt-quái-chưa-diễn"></a>**Lượt quái bị bỏ (sửa 03/12).** Với độ trễ ngẫu nhiên (2–42 tick) bàn lệch ở nước 23: kết quả lượt
  quái tới đúng tick trạng thái 7 → 8; tick sau gói lượt kế (`Later(1, GiveTurn)`) tới trước khi `BattleFlow.Tick` lấy kết quả ra, và
  `OnTurn` thấy trạng thái 8, không có nước đang diễn nên `TakeTurn` cho mình đi luôn. Nước quái nằm lại trong hàng đợi, không diễn; từ đó
  mỗi lượt quái client diễn nước của lượt **trước**, bàn lệch dần (nước kế của server không hợp lệ trên bàn client). Sửa:
  `OnTurn` không nhận lượt ngay khi còn kết quả quái chưa diễn (`MobResultWaiting`); `Input` diễn nó trước rồi mới tới lượt. Cả 5 kiểu độ
  trễ đều khớp CRC từng nước.
- <a id="số-thứ-tự-gói-trận"></a>**Số thứ tự gói trận (sửa 03/12).** Server tính 30 s từ lúc gửi xong gói, client tính từ lúc diễn
  xong (chậm hơn vài giây), nên BattleSkip có thể tới đúng lúc người chơi vuốt. Trước đây server cho quái đi, trả lượt, rồi nhận nước cũ
  trên bàn đã có lượt quái (thử thật: `[19, 18]` rồi nước cũ được trả `[18, 18]`), còn client đi nước đó trên bàn chưa có. Game gốc có
  `seq` tăng dần: c2s/14, c2s/19, c2s/20 gửi lại `seq` của s2c/19, s2c/24 gần nhất, server trả `seq + 1`
  ([05-battle](events/05-battle.md#luồng)); nước sai `seq` (cùng lúc sai ô, run2) không được trả lời
  ([07-auto-battle](events/07-auto-battle.md)), riêng sai `seq` chưa thử tách nên remake cũng **bỏ, không trả lời**. Remake: mọi gói
  trận mang `u32 seq` ở cuối (BattleTurn, BattleCast, BattleItem, BattleSkip; 0 lúc BattleStart, +1 mỗi gói); BattleMove, BattleSkill
  và UseItem trong trận gửi kèm `seq` mới nhất client nhận (`RemoteBattleSession.Seq`); server (`Fight.seq`) bỏ gói có `seq` khác. BattleSkip
  tới khi client đang chờ kết quả một nước thì nước đó chắc chắn bị bỏ, nên `RemoteBattleSession.OnSkip` trả nước lại ngay (`Rejected`),
  không chờ Notice. BattleSkip bỏ lượt của mình còn đóng bàn ngay (`RemoteBattleSession.TurnLost` → `BattleFlow.LoseTurn`, tới khi lượt quái
  tới): lượt kế chỉ tới ở tick sau, nước vuốt trong khoảng đó mang `seq` cũ, server bỏ, client sẽ treo tới lần hết giờ sau. Trận server tự
  mở (tỷ thí NPC) mà hết giờ lượt đầu trước khi người chơi nhận: gói trận tới lúc client còn rảnh được giữ lại và diễn sau `Join`, nên
  `seq` và bàn theo kịp server. Không phụ thuộc thời gian khứ hồi. Test: `a_move_sent_before_the_timeout_reached_the_client_is_dropped` (TCP),
  `A_skip_while_a_move_is_pending_takes_the_move_back_and_the_next_move_sends_the_new_seq`,
  `A_skip_closes_input_at_once_so_a_swipe_before_the_mob_turn_sends_nothing`,
  `Battle_packets_sent_before_an_offer_is_accepted_play_after_join`, và trận ghi lại (client gửi đúng từng byte,
  cả `seq`, server đã nhận).
- **Kết quả về muộn sau khi client tự tính là bị từ chối (12/12, khác gốc).** Chỉ còn với server cũ hơn giao thức 19 (không có
  gói Refused) và khi hết `AnswerWaitTicks`. Notice của việc khác (thư thưởng boss, Hiệu triệu)
  tới lúc chờ, kết quả chậm hơn `RejectWaitTicks`: client trả nước lại, nhưng nhớ nước đó cùng `seq` đã gửi. Gói bên 0 kế tiếp có
  `seq + 1` và khớp nước đó (cùng ô, cùng kỹ năng, hay bình) là kết quả muộn của nó: nước gửi sau (cùng `seq` cũ, server bỏ) được trả
  lại, kết quả muộn diễn như một nước đã tới (`RemoteBattleSession.LateAnswer`, `BattleFlow.MobResultWaiting`). Lúc thách đấu cũng chờ
  hết hạn này mới tính Notice là từ chối, BattleStart tới trong hạn là trận bắt đầu bình thường (trước đây client bỏ chạy, mất EXP).
- <a id="bỏ-lượt-khi-app-ở-nền"></a>**Bỏ lượt khi app ở nền (sửa 08/12).** Crashlytics 05–08/12: "bàn lệch server" trên Android
  0.1.115 và iOS build 10, mọi lần gần đây đều ngay sau "app to background" → "app back to foreground" giữa trận. App ở nền (tắt màn hình,
  mở app khác) thì Unity không chạy tick, không đọc gói, nhưng server vẫn đếm giờ: hết giờ lượt mình → BattleSkip → các lượt quái → lượt
  mình → hết giờ → BattleSkip → ..., lặp nhiều lần. Quay lại thì mọi gói tới trong một lần `Pump`. Trước đây BattleSkip trao lượt ngay
  (`Later(1, Turn)`) còn lượt quái xếp hàng chờ client hỏi, nên lượt mình mở sau lượt quái **đầu tiên**, trên bàn chưa có các lượt quái
  sau; nước gửi đi (có `seq` mới nhất nên server nhận) đi trên bàn server khác hẳn → CRC lệch, các lượt quái còn lại kẹt trong hàng.
  Sửa (`RemoteBattleSession`): còn gói của bên kia chưa diễn, hay vừa nhả một kết quả mà chưa trao lượt kế (`QueueBusy`), thì
  BattleSkip và BattleItem của đối thủ xếp vào cùng hàng `_mob` (`Queued`) theo đúng thứ tự gói. Diễn xong một kết quả mà gói kế là
  BattleSkip thì bỏ lượt đó (lượt sang bên kia, không `TurnLost` vì lượt mình chưa mở) thay vì trao lượt; lượt mình chỉ mở sau kết quả
  cuối. Bước trao lượt (`AfterQueued`) không xét pha trận: BattleEnd có thể tới trước nó khi quái kết liễu ở lượt thêm, kết quả cuối vẫn
  phải được hỏi và diễn. Test: `Skips_that_piled_up_while_the_app_was_in_the_background_wait_behind_the_mob_turns_before_them`,
  `A_skip_right_after_a_mob_turn_is_played_does_not_open_the_turn_first`,
  `BattleEnd_right_after_a_mob_extra_turn_still_plays_the_final_blow`, và với server thật
  `A_battle_resumed_after_the_app_slept_through_two_turn_timeouts_stays_in_sync_with_the_server` (cần server `turn_secs` ≤ 5, không thì
  bỏ qua: client ngủ 2 lần hết giờ, quay lại khớp CRC mọi lượt; với code cũ test này hỏng).
- <a id="tua-các-lượt-dồn"></a>**Tua các lượt dồn (14/12, khác gốc).** Game bị ngừng hay chạy chậm giữa trận (app ở nền, máy ngủ,
  [cửa sổ macOS bị che](auto-power-saver.md#macos-cửa-sổ-bị-che)) thì server vẫn bỏ lượt mỗi `turn_secs` và cho quái đi. Trước đây quay
  lại thì client diễn lần lượt từng lượt quái ở tốc độ thường, người chơi ngồi xem cả chục lượt. Nay lượt nào đã cũ thì tua, chỉ lượt cuối
  diễn bình thường:
  - `RemoteBattleSession.Behind`: sau lượt đang diễn còn trọn một lượt khác của bên kia đang chờ trong hàng `_mob`. Lượt thêm của quái vẫn
    thuộc cùng một lượt, không tính. Nhát cuối chưa có BattleEnd thì chưa diễn được, không tính. Xem trận: hai người đánh liền nhau, phải dồn từ
    `RemoteBattleSpec.WatchBehindTurns` (4) lượt.
  - `BattleController.CatchUp` (gọi mỗi khung từ `BattleScreen.StepTicks`): còn `Behind` thì chạy nhiều tick trong một khung, tối đa
    `BattleViewSpec.CatchUp` (400 tick hay 10 ms), không tiếng, không rung. Vẫn là máy trạng thái của lượt thường, không bỏ bước nào, nên bàn, máu,
    CRC đúng như diễn chậm.
  - Lượt đã mất và máu đã mất thì không lấy lại được: server đã tính xong.
  - Test: `NetBattleTests` (`Only_the_last_of_the_mob_turns_that_piled_up_is_played_at_normal_speed`,
    `Turns_that_arrive_one_at_a_time_are_never_behind`, `The_mob_answer_to_my_own_move_is_not_behind`,
    `A_battle_lost_in_the_background_fast_forwards_to_the_final_blow`), `BattleCatchUpTests` (tua và diễn thường ra cùng bàn, cùng máu; và với
    server thật `turn_secs` ≤ 5: `A_game_that_slept_through_many_turns_catches_up_with_a_real_server`).
- <a id="bàn-client-lệch-bàn-server"></a>**Phát hiện lệch.** Server gửi CRC bàn sau mỗi nước (như `checkSumToSyncDataWithServer` của
  game gốc, `sqnc.a4`). Từ 03/12 `BattleFlow.CheckCrc` so CRC sau khi diễn xong mỗi kết quả (trừ nước xếp lại), lệch thì sự kiện
  `Desynced`; `BattleController` báo một lỗi non-fatal Crashlytics (`CrashReports.Report`, chữ `BattleViewSpec.DesyncLog`) ở lần lệch
  đầu tiên của mỗi trận. Chưa có đường đồng bộ lại bàn; game gốc làm gì
  khi lệch: Còn mở.
- Biển lượt (`TurnBanner`, vẽ trên `Notice`) có thể còn mờ dần vài tick đầu của biển hết nước khi người chơi vuốt ngay lúc tới lượt (thấy
  8 tick với trễ 1 tick); game gốc cũng có hai đối tượng `P`, `O` riêng, thứ tự vẽ: Còn mở. Ai gọi `sqnc.d(20)` trong game gốc vẫn chưa thấy
  (bảng trạng thái ở trên).

### Hạt bay sau khi ăn

- Sửa 01/12 (checklist 03 #66): sao combo `sqel` từ `sqmx.c64` → `sqel.a(x, y, N − 1, "xN")`: `c = 30 + 5·(N − 1)`, bán kính `b` bắt đầu
  3, +3 mỗi tick, tắt khi `b ≥ c` (N = 2: 11 tick). Remake `ComboStars`, `BattleParticleSpec.StarStart/StarGrow/StarEndBase/StarEndStep`.
- Sửa 01/12 (#54, #55): biên độ nảy là số thực `min(14, v·0,25)` (`sqcm.b` 0x99a344, remake `BattleBoardSpec.BounceGain`); mọi chỗ game
  gọi `Math.round(F)` remake dùng `BattleGeometry.Round` (làm tròn nửa lên, không làm tròn chẵn).

Đọc lại 30/11 tối bằng trình giả lập JNI (`.claude/skills/mock-ui/scripts/jni/emu/`, chạy chính hàm arm64 với đối tượng giả,
kịch bản trong `scratchpad/audit-battle/emuA/`: `a56b.py`, `dc.py`, `dcinit.py`, `ld.py`, `oy*.py`, `c14.py`). Mọi số dưới đây là
kết quả của mã máy, không đo trên ảnh. Bản đọc tĩnh cũ ("bước `sqfk.b(A, a, 28)`", "khung đích Còn mở") đã sai hoặc thiếu.

**Ai bắn gì.** `sqnc.a10` (checkMixing) gọi `sqmx.a56(đoạn, bên đi)` (0x1436d08) cho mỗi đoạn ăn ngay lúc đoạn bắt đầu khung ăn
(trạng thái 3). `a56` bỏ qua đoạn có `cu.k = false`; `sqnc.r15` (quét bàn) ghi `k = true`, `j = 0` (0x1500a00…0x1500a10). Rồi rẽ theo
bit `sqkt.g` (bảng `sqkt.a1` 0x1098e80: kiếm/kiếm lửa 1, tim 2, âm dương 4, đào 8, giọt 16, sao 32, vàng 64):

| Viên (`g`) | Hạt | Đích | Hàm | Remake trước | Bây giờ |
|---|---|---|---|---|---|
| Kiếm, Kiếm lửa (1) | **1 tinh thể `sqdc` mỗi ô**, tấm 9209 động tác `9 + kt.f` = **9** | tâm hộp **đối thủ** `(x + w/2 + r%10, y + h/2 + r%10)`, `r = nextInt()` có dấu, một lần mỗi đoạn | `a56` → `sqmx.a67`/`b68` (0x1454588 / 0x1457084) → `sqdc.a` (0xa300e4) | 1 tinh thể đường cong chung tới thanh máu đối thủ | sửa |
| Tim (2) | **chùm 6 hạt `sqld` mỗi ô**, động tác `9 + kt.i` = 10 | thanh **máu của bên đi** `q[0]`/`q[3]` | `a56` → `a57` (0x1440bf4) → `a61` (0x1444f0c) → `sqld.a` (0x110bba8) | 1 tinh thể tới thanh máu mình | sửa |
| Âm dương (4) | chùm 6 hạt, động tác 11 | thanh **nội lực** của bên đi `q[1]`/`q[4]` | như trên | 1 tinh thể tới thanh nội lực | sửa |
| Đào (8) | chùm 6 hạt, động tác 12 | thanh **nộ** của bên đi `q[2]`/`q[5]` | như trên | 1 tinh thể tới thanh nộ | sửa |
| Giọt (16), Sao (32), Vàng (64) | chùm 6 hạt, động tác 13 / 14 / 15 | **hộp nhân vật của bên đi** (`sqll.a[bên]`, `d_ l m n`) | như trên | 1 tinh thể tới huy hiệu cấp | sửa |

Đích của chùm (`sqno` dựng trong `a56`): thanh `(x + w/2, y + h/2, w − 2, h − 2)`; hộp nhân vật `(x + w/2, y + h/2, w/2, h/2)`.
Ở 1068×500, u = 48: máu trái `(224, 115, 175, 10)`, nội lực `(224, 133, 177, 8)`, nộ `(224, 149, 177, 8)`; phải x = 843.

**Toạ độ thanh `q[0..5]`** do `sqll.c14` (0x11cd274) ghi qua `sqll.a([IIZIIII)V` (0x11d37ac: `{x + dx (lật: x + 207 − dx − w), y, w, h}`,
`h` là đối số trên ngăn xếp `[x29, 0x60]`): máu `(L + 15, M + 32, 177, 12)`, nội lực `(L + 14, M + 51, 179, 10)`, nộ
`(L + 14, M + 67, 179, 10)`; `sqll.a()/d()/f()` trả `q[0]/q[1]/q[2]` (bên trái), `b()/e()/g()` trả `q[3]/q[4]/q[5]`
(0x11d3cbc…0x11d4f04). Ví dụ 1068×500: `q[0] = (136, 109, 177, 12)`, `q[1] = (135, 128, 179, 10)`, `q[3] = (755, 109, 177, 12)`.
Hai hàng nội lực/nộ của remake (`BattleViewSpec.Open.ManaRowY = 49`, `PowerRowY = 65` cho máng, ruột lệch 2) khớp đúng `M + 51` /
`M + 67`: hai giá trị này đã có nguồn.

**Đòn kiếm.** Mỗi đoạn kiếm, sau khi bắn tinh thể, `a56` gọi `sqmx.a66(bên bị đánh, 36, 26, true)` (0x1453db0) → `sqll.a(IIZ)` +
`sqll.g(I)` (tia, thanh 26 tick, nhân vật lao tới: [battle-fighters](battle-fighters.md)).

#### Tinh thể kiếm (`com.mh.sqdc`)

`sqdc.a(x, y, tx, ty, k)` (0xa300e4), `W` = `sqfr.e` (bề rộng stage), `s = 20 + nextInt(40)`, `adx = |x − tx|`, `ady = |y − ty|`,
dấu `σ = tx < W/2 ? +1 : −1` (ở 1068: 533 → +1, 534 → −1):

- `adx > ady`: điểm phụ `(x + σ·s, y − adx + ady − s)`; ngược lại (cả khi bằng nhau): `(x + σ·(ady − adx + s), y − s)`. Không kẹp
  theo mép màn (x = 5 → −15).
- Pha 1: bước mỗi trục cố định `g = max(1, |Δx|/14) + nextInt(4)`, `h = max(1, |Δy|/14) + nextInt(4)` (`sqfk.b` 0xc63974), đi bằng
  `sqfk.c` (kẹp ở đích), khung bước 0.
- Tới điểm phụ: `g = h = 20`. Pha 2: mỗi tick `g + 1`, `h + 1` rồi đi cả hai trục bước đó (kẹp), khung bước `min(2, i + 1)`; tới đích
  thì ẩn (tick 0xa395c0).
- Vẽ (0xa371d0): `sqdx.a(sql, 9 + k, i, A, B, j, 3)`: tấm 9209, động tác 9 (3 bước 20×20, 36×40, 80×84 trong hộp 80), **bước = `i`
  trực tiếp** (không qua bảng tick), neo 3 (giữa). Bậc 2 vẽ ¼ cỡ tấm.
- Ví dụ (giả lập, `nextInt` = 10): `(300, 9) → (837, 397)`: điểm phụ `(270, −170)`, tới đó ở tick 12, tick 13 ở `(291, −149)`, tới đích
  ở tick 31 (1,24 s). Tinh thể bay vọt lên khỏi mép trên màn rồi rơi xuống người đối thủ.

#### Chùm 6 hạt (`com.mh.sqld`)

- `sqmx.a61(x, y, đích, kt, 4, false)` → `sqld.a(x, y, đích, kt.i, 4, false)`: `c = 4` tick chờ; 6 `sqet` (`sqld.b`), mỗi hạt
  `sqet.a(x, y, đích, sqdx, 9 + kt.i, false)` (0xbde0f0 → 0xbde794) rồi `sqet.g(nextInt(13))` = pha bắt đầu của hoạt ảnh [bin-native].
- Mỗi hạt: chỗ xuất phát `(x + r₁ % 13, y + r₂ % 13)`; đích `(đích.a + r₃ % (đích.c/2), đích.b + r₄ % (đích.d/2))`, `rᵢ = nextInt()` có
  dấu (13 là hằng, không theo `C`); bước mỗi tick `max(1, |Δx|/30) + nextInt(4)` và `max(1, |Δy|/40) + nextInt(4)` (`sqet.a = 30`,
  `b = 40` trong hàm dựng Java), cố định cả đường (đường gãy khi hai trục tới khác lúc).
- Tick `sqld` (0x110eb10): còn `c > 0` thì `c − 1` và thôi (không vẽ: draw 0x111050c bỏ qua khi `c ≠ 0`); sau đó mỗi hạt đi một bước
  (`sqfk.c`), tới đích thì ẩn; hết hạt thì `F = false`. Hoạt ảnh lặp động tác `9 + kt.i` (13 tick `{0,0,0,1,1,2,2,3,3,4,4,5,5}`) từ
  pha ngẫu nhiên, neo 3.
- Ví dụ (giả lập): hạt đầu từ `(303, 9)` tới `(307, 116)`, bước `(4, 4)`: chờ 4 tick, đi từ tick 5, tới nơi tick 31.
- **Tới nơi không có gì thêm**: hạt chỉ ẩn, không chớp thanh, không số, không âm.

#### Thanh chạy (`com.mh.sqoy`)

- Ba thanh mỗi bên (`sqll.V` máu `sqoy(177, …)`, `W` nội lực, `X` nộ `sqoy(179, …)`). `sqll.a(hp, mana, nộ, tên, n)` (0x11ff6e8) tìm
  bên theo tên rồi gọi `sqoy.a(giá trị cũ của sqce, giá trị mới, tối đa, 0)` cho cả ba (`sqce.m/l`, `n/o`, `q/r`); hàm dựng `sqll` gọi
  `a(0, hiện tại, tối đa, …)` nên **lúc mở trận ba thanh chạy từ 0** [bin-Java, bin-native].
- Mỗi tick `sqll.a_` (0x11e6dc0) gọi `c()` của các thanh **trừ bên đang bị giữ** (xem [Giữ thanh khi bị đánh](#giữ-thanh-khi-bị-đánh-sqlld-sqlll)).
  `sqoy.c` (0x173cd00), `e` hiện, `f` đích, `g` tối đa:
  tăng và `f − e > 30 % g` và `f − e ≠ g` → nhảy thẳng tới đích; `|f − e| ≤ 5` → tới đích; còn lại `e ± max(1, |f − e|/6)`.
  Bề rộng vẽ `b = e·a/g`. Ví dụ: 1000 → 0: 834, 695, 580, 484, …; 0 → 1000 (= tối đa): 166 rồi 1000; 0 → 300: 50, 91, 125, …;
  700 → 1000: 750; 50 → 60: 51…55, 60.
- Remake trước: lùi dần hệ số 0,3 mỗi tick, đứng yên lúc mở trận. Bây giờ: `BarMotion` đúng như trên, bắt đầu từ giá trị cũ của mô hình.

#### Giữ thanh khi bị đánh (`sqll.d`, `sqll.l`)

`sqll` có **một** cặp `d` (bên), `l` (số tick) cho cả trận, cả hai bắt đầu 0 (hàm dựng không gán) [bin-native + giả lập, 01/12]:

- `sqll.g(n)` (0x11f36a0): `l = l == 0 ? n : (l < n ? (l + n) >> 1 : l)`. Giả lập (`captures/evidence-hb/n2-fix/g.out`): 0 → 10,
  5 → 7, 16 với 26 → 21, 22 với 10 giữ 22, −4 với 1 → −2.
- `d` chỉ do `sqll.a34` (`sqll.a(bên, n, z)`) ghi (0x11f9354), ngay trước `g` trong `sqmx.a(bên, n, m, z)`.
- Trong `sqll.a_`, với từng bên `i` (vòng 0x11e9338): `i == d && l ≥ 1` → `l−−` (0x11eb848) và **bỏ** `V[i].c()`, `W[i].c()`, `X[i].c()`
  tick đó; còn lại ba thanh của `i` chạy (0x11eafe4, 0x11eb3d4, 0x11eb7c4). Bên kia vẫn chạy. Giả lập 13 tick với `d = 1`, `l = 10`
  (`gate.out`): T1–T10 chỉ bên 0 chạy, từ T11 cả hai.
- Ai gọi `g`: `sqmx.a(bên, n, m, z)` (đòn kỹ năng `Struck`, ăn kiếm `a56` = (1 − j, 36, **26**), kiếm kỹ năng 34/24): `d = bên`, `g(m)`.
  4001 (`a74` 0x147c2ac): chỉ `g(10)`, không đổi `d`. `sqll.a34` còn gọi `g(l)` (không có tác dụng).
- Thứ tự trong khung: `sqmx.A()` (0x1407844) chạy hiệu ứng (`G`, `H`, `I` là `sqkm`, rồi `U` `sqef`, `V` `sqei`) **trước** `sqll.a_`
  (0x140cd1c), rồi `L` (`sqdt`). Trong `sqll.a_` (`captures/evidence-hb/n2-verify/claude/traces/sqll/11e6dc0.trace`): **người** `H[k].a_()`
  (bên 0, 0x11e7510) rồi `I[k].a_()` (bên 1, 0x11e7c04) chạy **đầu tiên**, rồi bộ đếm `e`
  ([phản ứng](battle-fighters.md#bộ-đếm-sqlle-và-phản-ứng-của-bên-bị-đánh)), cổng giữ và ba thanh mỗi bên, tia `j[24..0]`, tia `k[9..0]`.
  `sqmx.j` / `sqmx.A` không đọc `sqll.H` / `sqll.I` (`traces/j37.trace`, `A38.trace`). Tức người chạy **sau** mọi danh sách hiệu ứng: đòn lao do `sqef`
  bắt đầu (`a66` → `b(2)`) đã dời bước đầu trong cùng tick.

Remake (01/12): `Core/Battle/Presentation/BarHold.cs` (`Side`, `Ticks`, `Merge`, `Holds`) nằm ở `BattleStage.Hold`. `BattleStage.Struck(bên, n, m)`
(đòn kỹ năng, ăn kiếm `BattleController.ClearWave` với `Flags.SwordHold` = 26, đòn lao của kiếm kỹ năng 24) đặt `Side = bên`,
`Ticks = Merge(Ticks, m)`; `SkillHitKind.Bars` (4001) chỉ `Merge`. `BattleStage.Step` (sửa 02/12): `Board` → `Effects` → `Skills` →
**người** (`FighterView.Step`) → `Count.Step()` (phản ứng) → thứ tự vẽ người → `SidePanelView.Step` (bỏ bên `Hold.Consume(bên)`, trả true thì đã trừ một tick giữ) → `Sparks`
→ `ManaSparks`. Test: `BarHoldTests`, `BattleLiveTests.A_struck_side_keeps_its_three_bars_still_for_m_ticks_while_the_other_side_runs`.

#### Thanh thời gian Bạch Hổ

REA 04/12 (APK 1.1.2; smali `sqll.<init>`, trace JNI, giả lập unicorn; bản sao ở `captures/evidence-bh-timebar/`: `emu/a28g.py`,
`a28y.py`, `ay*.py`, `czh.py`) [bin-native + giả lập]. Trả lời câu "boss Bạch Hổ có thanh nộ tăng dần không": **không**, đó là thanh
thời gian tới đòn kế.

- **Chỉ trận `g == 1`.** `sqll.<init>`: `sget-byte sqmb.g; if-ne v0, v7(=1), :cond_11` → khi `g == 1` mới `Y = new sqoy(179, sqjr.i)`,
  `Y.b = 1`, `c = new sqcz(); c.a()` (bắt đầu đếm lúc dựng trận).
- **Thay hàng nộ của quái.** `sqll.a28` 0x11df098: bên 1 (`cmp w21, 1` 0x11e0ab4), `g == 1` (0x11e0bc8), `Y ≠ null` → đối số cuối của
  `o.sqa.a1` 0x1c8c2b8 là độ rộng `Y`, và khung vẽ `bhud_time_trough`/`bhud_time_fill` (`sqh.eD`/`eE`) ở (x+12, y+65), đúng chỗ
  `bhud_power_*`. Bên mình (0) vẫn là thanh nộ. Nộ thật của boss: bắt đầu 0/100 (`s2c/22` của 6 trận BH2), server luôn gửi −1, nên không hiện.
- **Độ rộng theo đồng hồ của client**, không theo gói hay nước đi: `sqll.a_` 0x11e6dc0 (mỗi bước `A()`), `s = sqcz.h()` = giây nguyên
  (`(now − c) / 1000`, 0xa0d854), `Y.b = ⌊s · 179 / sqjr.i⌋` (`mul 0xb3` 0x11f1420, `sdiv` 0x11f17ec), ≤ 0 → 1 (0x11f18a0), ≥ 180 → 179
  (0x11f188c). `sqjr.i` = byte giây lượt của `s2c/22` (30 ở BH2). Giả lập: 15 s → 89, 29 s → 173, 30 s trở đi → 179.
- **Đầy thì chớp.** `Y.b == 179` (0x11f2744) → `sqll.Z` 1, 0, 1, 0 mỗi bước `A()`; `a28` đưa độ rộng 0 khi `Z ≥ 1` (0x11e1024). Không
  màu, không âm, không hoạt ảnh khác (như [Nộ đầy](#nộ-đầy-thanh-nộ-chớp)).
- **Về 1 khi boss đánh.** `sqnc.w69` 0x155f1a8 (lấy kết quả khi hai bên rảnh): `sqsz` với `g == 1` (0x1560aa0) và người ra đòn là
  bên quái (`sqnc.a(sqsz.b)`, 0x1560e58) → `sqnc.g(sqmb.p)` rồi `sqll.c.d()`, `sqll.c.a()` (0x1561708, 0x1561a08): đếm lại từ 0. Mọi
  `s2c/21` của BH2 có người ra đòn `mob800` (15/15). Giả lập trọn `w69` (kiểm chứng 04/12): `d()` + `a()` chạy **khi và chỉ khi**
  `g == 1`, `sqnc.b(sqsz)` sai và `sqnc.a(sqsz.b)` ≠ 0. `sqnc.a(String)` (0x1571bd8) trả số bên có `sqce.j()` trùng người ra đòn:
  0 = mình (không đặt lại), 1 = quái, −1 = không rõ (đều đặt lại). Không phụ thuộc `sqsz.c`, `sqsz.d` (kiểu kết quả), nên cả đòn
  hết trận cũng đặt lại, trước khi xét kiểu gói.
- BH2 đo: boss đánh mỗi ~30,9–31,0 s, thanh đầy sau 30 s nên chớp khoảng 1 s trước đòn.
- **Chớp thêm `sqll.ab`.** `ab > 0` cũng bật lại `Z` (Z = 3, ab = 5 → Z 2, 1, 0, 1, 0 khi ab về 0). `sqll.j()` 0x1204a70 đặt
  `ab = 15` (0x1204b7c): chớp ~15 bước ở bất kỳ độ rộng nào; `sqnc.a4` gọi ở 0x14b8c68. ❓ Chưa rõ điều kiện gọi (quét trạng thái
  `sqnc` 0–17 × J/U/`sqjr.e`/`sqjr.f` không tới); remake chưa có.
- **Khung dọc** (`sqo.g = 1`, kiểm chứng 04/12): `a1` nhận −1 cho ba hàng, `a28` tự vẽ thanh dọc theo `sqll.q`. Bên 0: `mp_v` + `power_v`.
  Bên 1 trận `g == 1`: `mp_v` + `bhud_time_*_v` (`sqh.eF`/`eG`), cao `min(418, c.h() · 418 / sqjr.i)` đọc thẳng `sqcz.h()` (0x11e5af8):
  không kẹp về 1, không chớp `Z`, không vẽ `power_v`. Vậy nộ của boss không bao giờ hiện ở trận `g == 1`, ngang hay dọc.

**Remake (04/12).** `SidePanelView.UseTimeBar` (bảng bên quái khi `BattleStart.Kind == 1`: Bạch Hổ, Luyện Ngục) đổi ảnh hàng nộ sang
`bhud_time_*`; `BattleController.Step` mỗi tick đặt `BlowBar.Width(Flow.BlowElapsedMs, Flow.BlowBarMs)`; `SidePanelView.Blink` chớp theo
`BlowBar.Full`. Đồng hồ là của `BattleFlow` (`TurnClock`, từ lúc vào trận, [battle.md](../../game-server/docs/rules/battle.md#trận-tính-giờ)).
Như `w69`, thanh về 0 lúc quái chém (`TurnClock.MarkSwing`, kể cả đòn hết trận), không lúc gói BattleBlow tới: quái chém chờ nước
của mình diễn xong, tới lúc đó thanh vẫn đầy, chớp. Khác game gốc [project đặt]: độ dài thanh là thời gian còn lại từ lúc chém tới đòn
kế server hẹn (BattleStart, BattleBlow; 25–31 s ngẫu nhiên) thay vì `sqjr.i` cố định, nên thanh đầy đúng lúc boss đánh; đòn hết trận
giữ độ dài cũ. Khung dọc (`bhud_time_*_v`; màn dọc vẫn hiện hàng nộ, `UseTimeBar` bỏ qua) và chớp `ab` chưa làm.

#### Nộ đầy: thanh nộ chớp

REA 03/12, giả lập unicorn `captures/evidence-bar-full/emu/` (`ns.py`, `a28n.py`, `a28v.py`, `bar.py`; kết quả `*.out`) [bin-native + giả lập]:

- **Nộ đầy có tín hiệu, nội lực đầy thì không.** Tín hiệu duy nhất là ruột thanh nộ tắt/hiện xen kẽ. Không có chữ: bảng chuỗi native và jadx
  không có "nộ đầy"/"đầy nộ" (chữ "đầy" chỉ ở "Túi đầy, ngừng tự nhặt", "Vật phẩm giao dịch đã đầy!"). Không có âm: `audio/sfx/` và bảng
  tên âm chỉ có `atk_*`, `board_*`, `skill_*`, `move_*`. Nút Kỹ năng không sáng lên: `com.g.t.sqad.a10`, `draw`, `act`, `a7` không đọc
  chỉ số của người đánh, ảnh nút chỉ theo `sqdk.b(mã, q)` ([Nút trong trận](#nút-trong-trận-comgtsqad)). Nhân vật cũng không có hiệu
  ứng lúc đứng yên: lửa giận chỉ bật khi ra đòn ([battle-fighters](battle-fighters.md#lửa-giận-khi-nộ-đầy)). `sqmx.j`, `A`, `a40` không
  đọc `sqce`/`sqcc`. Thanh nội lực: `sqll.a28` luôn truyền độ rộng thật, `sqll.a_` chỉ gọi `sqce.p()`, không có phép so nội lực với tối đa.
- **Bộ đếm `sqll.n`, `sqll.S`.** Mỗi trường là `int[2]` (một ô mỗi bên), tạo 0 trong hàm dựng (smali `sqll.<init>`: `new-array … [I` →
  `n`, `S`). Chỉ `sqll.a_` (0x11e6dc0) và `sqll.a28` đụng tới (đã trace các hàm khác của `sqll`). Mỗi lần `sqll.a_` chạy (mỗi bước `A()`,
  3 bước mỗi 2 tick), với từng bên `i`, trong vòng bên và **trước** cổng giữ thanh, nên vẫn chạy khi bên đó đang bị giữ (`gate_v.out`
  của [Giữ thanh](#giữ-thanh-khi-bị-đánh-sqlld-sqlll): ngoài ba lời gọi `c()`, hai nhánh giống hệt nhau):
  - `n[i] ≥ 1` → `n[i]−−` (0x11e9580 `cmp 1`, 0x11e9998 `sub 1`). Không thì nếu `G[i][0].p()` (0x11e9c84) đúng thì `n[i] = 1` (0x11e9eac).
  - `S[i] += 1` (0x11ea18c); `S[i] ≥ 3` → 0 (0x11ea438, 0x11ea628).
  - `sqce.p()` (0x8d658c) là `sqcc.x ≥ sqcc.w` (`cmp`, `b.ge` 0x8d6cec): nộ của **mô hình** (`sqce.q()` đọc `x`, `r()` đọc `w`), không
    phải thanh đang chạy. `0 ≥ 0` cũng là đầy.
  - Giả lập `ns.out`: đầy → `n` = 1, 0, 1, 0, … từ bước đầu; không đầy → luôn 0; `n` = 5 lúc không đầy → 4, 3, 2, 1, 0; `S` 1, 2, 0, 1, ….
- **Vẽ.** `sqll.a28` (0x11df098) đọc `n[i]` (0x11e020c). `n[i] ≥ 1` → độ rộng nộ đưa cho `o.sqa.a1` là **−1** (`a28n.out`: `n` = 1, 2, 3 →
  −1; `n` = 0, −1 → độ rộng thật; cả hai bên như nhau). `o.sqa.a4` (0x1c94b94) luôn vẽ máng `bhud_power_trough`, chỉ vẽ ruột
  `bhud_power_fill` khi độ rộng ≥ 1 (`bar.out`: −1 và 0 chỉ có máng). Vậy khi nộ đầy, ruột nộ tắt một bước, hiện một bước, cứ thế tới khi
  nộ dưới tối đa; sau đó tối đa một bước nữa là thôi. Không đổi màu, không phóng, không mờ dần.
- **Đối số `o.sqa.a1`** (`sql, x, y, lật, tên, cấp, J, J, P, z3, z4, i6, i7, i8`, giả lập `panel.py`): hai số `J` là máu cho chữ máu; `z3` = vẽ
  ruột máu; `z4` = vẽ chữ máu; `i6` = độ rộng nội lực (−1 → khung thấp 207 × 52, không có hàng nội lực, nộ); `i7` = độ rộng nộ; `i8` = độ
  rộng giờ (−1 → hàng ba là nộ `bhud_power_*` với `i7`).
- **Máu gần 0** (cùng hàm, remake chưa làm): khi `V[i].b ≤ 1` (độ rộng thô của thanh máu; đọc 0x11dff70, so 0x11e0008) thì `a28` đọc
  `S[i]`; `S == 2` → `z3 = 0`: ruột máu tắt một bước trong ba (`a28v_V.out`). Thanh nội lực nhỏ không làm gì (`a28v_W.out`).

| Phần | Công thức | Địa chỉ | Ví dụ |
|---|---|---|---|
| Ruột nộ lúc `n[i] ≥ 1` | không vẽ (độ rộng −1), máng vẫn vẽ ở `(x + 12, y + 65)` | `sqll.a28` 0x11e020c, `o.sqa.a4` 0x1c94b94 | khung trái (121, 77): máng (133, 142) không ruột |
| Ruột nộ lúc `n[i] = 0` | như cũ `(x + 14, y + 67)`, độ rộng `sqoy` | như trên | nộ đầy: 179 |

Remake (03/12): `Core/Battle/Presentation/PowerBlink.cs` (`Step(full)`, `Hidden`, `Full(power, max)` = `power ≥ max`, `BattleBarSpec.BlinkSet` = 1).
`SidePanelView` giữ `_powerFull` từ `Fighter` lúc dựng và mỗi lần `Set` (gói đơn vị); `SidePanelView.Blink()` chạy trong
`BattleStage.Advance` cho cả hai bên **trước** `Hold.Consume`; `Present` tắt ảnh `Power` khi `Hidden`. Test: `PowerBlinkTests`,
`BattleLiveTests.Full_power_hides_the_power_fill_every_other_step_on_that_side_only_even_while_its_bars_are_held`,
`BattleLiveTests.Power_dropping_below_max_stops_the_blink_within_one_step`. Mock: `battle-power-full:0` (bước hiện), `battle-power-full:1`
(bước tắt), `battle-mana-full` (nội lực đầy, nộ chưa đầy: không có gì khác), ảnh ở `captures/evidence-bar-full/`. Trước 03/12 remake không
có tín hiệu nào. ❓ Chưa có video game gốc lúc nộ đầy: [measure-todo TR19](measure-todo.md#trận-đấu-và-bàn-cờ).

**Thứ tự trong một nước.** Hạt bắn cùng tick đoạn bắt đầu khung ăn; máy trạng thái không chờ hạt (`E` của trạng thái 3 vẫn là
`8 + cu.j`), nên hạt còn bay khi bàn rơi và khi biển "Lượt của đối thủ" hiện. Thanh chỉ đổi khi `sqnc.a3` áp các dòng đơn vị của
`s2c/19` (sau cả chuỗi), lúc đó hạt thường đã tới hoặc sắp tới.

- **Combo** (`sqmx.c64` 0x1451078, gọi từ `sqnc.a10` checkMixing): `com.mh.sqel(star_blue)` trong `sqmx.F`: 20 `sqfa` tấm `9204`
  (3 khung `{0, 1, 2}`, 1 tick mỗi khung [file]), bước góc 360/20 = 18°, `c = 100`, `e = 35` [bin-Java]; chữ `"x" + N` (hàng kem
  `kind` 6 của `mb_numbers`, font `sqey.A`, sống 12 tick) ở `x = (cột + dài/2)·42 − 84 − (6 | 21) + bàn.x`,
  `y = (hàng + dài/2)·42 − 84 − (7 | 21) + bàn.y` [bin-native]. N đếm gì: xem [Combo "xN"](#combo-xn).
- <a id="combo-xn"></a>**Combo "xN"** (REA 03/12 bằng giả lập, `captures/evidence-audit-play/fix/emu/`: `a10*.py`, `r15*.py`, `c64.py`,
  `el.py`, `nn.py`, `v68F.py`):
  - **Đếm.** `sqnc.F` = `int[21]` đếm theo loại viên `sqkt.f` (0…5; vàng `f = 70` chỉ phát âm, không đếm, không combo). Trong một lần
    checkMixing (`sqnc.a10` 0x14d9f18, một đợt ăn) mỗi loại có đoạn được **+1 một lần** dù có mấy đoạn (mảng đánh dấu cục bộ
    `NewIntArray` 0x14df684; đọc `F[f]` 0x14e0f48, cộng 0x14e0f94, ghi 0x14e1da4). Giả lập: hai đoạn kiếm cùng đợt, `F[0]` 0 → 1, không chữ;
    `F[0]` 1 → 2 thì **cả hai đoạn** đều gọi `sqmx.c(2, …)`. Rồi mỗi đoạn: âm `sqfq.a(f, F[f])`; `F[f] ≥ 2` thì gọi
    `sqmx.c(N = F[f], hàng, cột, dài dọc, dài ngang)` (0x14e2e54, 0x14e3d0c, 0x14e3e9c, 0x14e487c). Tức N = số đợt trong lượt có ăn loại đó.
  - **Đặt lại.** `sqnc.v68` (vào trạng thái 7, mọi lần vào lượt kể cả thêm lượt) xoá cả 21 ô `F` ở mọi nhánh (giả lập `v68F.py`, F = 5
    trước: K, I, G nào cũng về 0; vòng 0x155ce10…0x155d0a8). Bản ghi trước "chỉ khi `G == 0`" là sai.
  - **Đoạn.** `sqnc.r15` (0x14feed0, quét bàn) lấy từng ô ứng viên `sqjr.r[i]` (byte 1 hàng, byte 0 cột, ô đã rơi/mới vào, ghi ở `q14`),
    đo `a16`/`b17` (dải ngang/dọc qua ô) và gọi `a2(…, true, 0)` cho mỗi ô có dải ≥ 3: `sqcu` `b, c, d` = hàng, cột đầu, dài ngang;
    `e, f, g` = hàng đầu, cột, dài dọc; dải dưới 3 ghi **1**. Nhiều ô của cùng một dải cho nhiều `sqcu` giống nhau; `a10` không lọc, nên
    các chữ trùng chỗ, trùng số (nhìn như một).
  - **Chỗ chữ.** Đoạn chỉ ngang: `c(N, b, c, 1, d)`; chỉ dọc: `c(N, e, f, g, 1)`; ô ở chỗ giao chữ L/T (cả hai dải ≥ 3):
    **hai** lời gọi `c(N, e, f, g, d)` và `c(N, b, c, g, d)`. `sqmx.c64` (0x1451078): `x = (cột + ngang/2)·42 − 84 − (ngang lẻ ? 6 : 21) +
    sqbl.d_()`, `y = (hàng + dọc/2)·42 − 84 − (dọc lẻ ? 7 : 21) + sqbl.l()` (chia nguyên, 84 = viền 2 ô). Giả lập (gốc 1000, 2000):
    `c(2, 2, 3, 1, 3)` → (1078, 1993); dài 4 → 1105; dài 5 → 1120; dọc `c(3, 1, 4, 3, 1)` → (1078, 1993), dọc 4 → 2021.
  - **Một hiệu ứng mỗi lời gọi.** `c64` tìm trong `sqmx.F` một `sqel` có `a()` sai (0x14514c8…0x1451cbc) để dùng lại, không có thì
    `new sqel` (0x1452258) và thêm vào (0x145260c); giả lập: ô rảnh thì dùng lại, đang chạy thì tạo mới. `sqel.a(x, y, N − 1, "x" + N)`
    (0xbc10ac): sao tâm `(x, y)`, chữ `sqnn.a("xN", x, y + 3)`.
  - **Chữ.** `sqnn.a3` (0x169cd38, giả lập `nn.py`): `sqd.a(sql, "xN", a, b − e, 1)` (giữa ngang, đỉnh), `e` +1 mỗi tick (`sqel.a_4`
    gọi `sqnn.a()` mỗi tick), sống 12 (`p.a(12)`); `sqel.a_3` chỉ vẽ khi `sqel.d` (sao còn sống), nên N = 2 chữ tắt cùng sao sau 11 tick.
  - Remake (03/12): `ComboCounter` (đếm theo loại mỗi đợt, `Reset` trong `BattleController.ShowTurn`), `ComboCounter.Runs` (dải ≥ 3 của
    các ô ăn, bỏ ô nổ), `ComboCounter.Place`, `ComboStars.LabelShown/LabelTop`; `EffectsLayer.Combo` mỗi lời gọi một bộ sao + chữ riêng
    (dùng lại bộ đã tắt). Hằng `BattleParticleSpec.ComboKinds/ComboOddX/ComboEvenX/ComboOddY/ComboEvenY/ComboLabelDrop/ComboLabelRise`.
    Test `PlayAuditFixTests.Combo_*`.
  - ❓ Remake dựng đoạn theo dải (mỗi dải một chữ), chưa theo ô ứng viên: chữ thứ hai ở chỗ giao L/T (`c(N, b, c, g, d)`) và các bản
    trùng chưa làm; ô ứng viên của đợt đầu sau khi tráo (`a25`) chưa giả lập.
- **Âm theo loại viên.** `sqfp.a(int)` (0xc7b500) trả `board_sword`, `board_heart`, `board_yinyang`, `board_peach`, `board_water`,
  `board_star` cho 0…5, `board_gold` cho 70 (giả lập). Không hàm nào của `sqnc`, `sqbl`, `sqma`, `sqmx` gọi nó qua JNI; chỗ phát:
  Còn mở. Remake chưa phát các âm này.
- `blood_throw` (`sqgp.p`) không do `sqmx` vẽ: `sqll.g = sqgp.p` (hàm dựng `sqll`), vẽ trong `sqll.a_27` trên hộp chỗ 0/3 khi
  `sqll.e ≤ 6` và đòn không trượt ([battle-fighters](battle-fighters.md#commhsqll-đội-chỗ-đứng-thứ-tự-vẽ)). `casting_ball` (`sqgp.r`) chỉ
  dùng trong tư thế niệm `sqnm`.

### Biển báo lượt (`com.mh.o.sqd`)

`sqd.a(trạng thái, thời lượng)` (0x1ca2db8) đặt `E`, `G`, `F = 0`; `a5` (0x1ca41e8) tăng `F` mỗi tick và đổi trạng thái khi
`F ≥ G` [bin-native]. Thời gian `t = F + kẹp(α)` (`i(F)` 0x1ca60dc), nhân **40** ra ms ở các nhánh dùng ms (`0x42200000`)
[bin-native]. Ảnh theo trạng thái ở [Trong trận](#trong-trận).

| Hàm | Công thức | Địa chỉ |
|---|---|---|
| tỉ lệ, kiểu `c()` đúng | `d(ms)`: `u = min(1, ms/240)`, `1,4 − 0,4·(1 + 2,2(u−1)³ + 1,2(u−1)²)` → 1,4 tới 1,0 (lố qua 1 rồi về); `ms ≥ 240` → 1 | `a12` 0x1ca6578, `d` 0x1ca84d8 |
| tỉ lệ, kiểu `c()` sai | `g(tick)`: `u = min(1, t/6)`, `1,3 − 0,3·(1 − (1 − u)²)` | `g` 0x1ca8f08 |
| độ đục, kiểu `c()` đúng | `e(ms)`: `min(1, ms/240)`; giữ 1; từ 960 ms: `1 − (ms − 960)/240` | `b13` 0x1ca6f40, `e` 0x1ca87e0 |
| độ đục, trạng thái 5 | `min(j, h)`: `j = min(1, t/3)`, `h = 0,85 − 0,15·cos(2πt/30)` (nhấp nháy chu kỳ 30 tick; `Math.cos` 0x1ca9b24, `2π` ở 0x5c7e10) | `j` 0x1ca91d8, `h` 0x1ca998c |
| độ đục, còn lại | `a(t, G) = min(min(1, t/3), kẹp((G − t)/6, 0, 1))`: hiện dần 3 tick, mờ dần 6 tick cuối | `a(FI)` 0x1ca9420 |
| dời | `f(ms)`: từ 960 ms dời `12·kẹp((ms − 960)/240)`, **lên**, nhân cùng hệ số với cỡ ảnh và thanh "Chữ thông báo": kiểu `c()` đúng (Lượt của bạn / đối thủ) `sqd.a(u) = kẹp(u/52; 0,6; 1,3)`, kiểu khác `sqd.b(u) = kẹp(u/52; 0,8; 1,3)` (`o.sqe.a1` 0x1cacec0 `cbz w8`, `sqd.a22` đọc 0,6 ở 0x5c7dc0, `sqd.b23` đọc 0,8 ở 0x5c7c80; verify 03-40; remake `BattleGeometry.BannerFactor`, `TurnBannerView.Move(cx, cy, ô, chữ thông báo, …)`) | `c14` 0x1ca7e4c, `f` 0x1ca8c4c |
| dải đen | `o.sqe.a6(sql, x, w, cy, h, A)` (0x1cb5fac, giả lập `band.py`): `e = max(2, round(0,09·w))`; giữa `(x + e, w − 2e)` α `0,45·A`; mép: cột `i = 0, 2, 4 … < e`, rộng `s = min(2, e − i)`, α `0,45·A·(i + s/2)/e`, trái `x + i`, phải `x + w − i − s`; cao `round(h)`, đỉnh `round(cy − h/2)` (remake `BannerBand.Columns`) | 0x1cb6fe0 |

- `o.sqd.c()` (`c7` 0x1ca51f8) = `E == 1 || E == 2`: kiểu `c()` chỉ dùng cho **Lượt của bạn** và **Lượt của đối thủ**; các biển
  khác dùng `g(tick)` [bin-native].
- `G < 0` thì biển không tự tắt (`a5` 0x1ca49b4, `tbnz` bit dấu) [bin-native].
- Hai đối tượng biển: `sqmx.P` (chỉ biển lượt) và `sqmx.O` (các biển khác), nên biển lượt và "Đang đợi đối thủ!" có thể cùng
  hiện cho tới khi `O` bị tắt [bin-native]. Thời lượng `G`:

  | Biển | Gọi | `G` |
  |---|---|---|
  | Lượt của bạn / Lượt của đối thủ | `sqmx.f33` 0x13f7b68: `P.a(bên 0 ? 1 : 2, 30)` | 30 tick = 1 200 ms (khớp `A = 960`, `B = 1200`) |
  | Hết nước đi! | `sqmx.p86` 0x149ac88: `O.a(4, 20)` | 20 tick = 800 ms |
  | Đang đợi đối thủ! | `sqmx.q87` 0x149b110: `O.a(5, −1)` | không tự tắt; `f33` tắt khi hiện biển lượt (0x13f7ef8), `sqmx.r88` cũng `O.hide()` |
  | Còn N lượt | `sqmx.c85` → `o.sqd.a2` → `a(3, 40)` | 40 tick |

- <a id="còn-n-lượt"></a>**Còn N lượt** (REA tĩnh 03/12; giả lập cũ trong `captures/evidence-static-rea/sr-board/s/`, giả lập mới trong
  `captures/evidence-extra-turn/s/`). **Đã gỡ xong:** N là số **lượt thêm** cộng dồn từ cờ thêm lượt của gói kết quả.
  1. **Cộng.** `s2c/19` dựng mục hàng đợi `new sqsz(seq, 3)` (dispatcher `sqpv.c` 0x1804f88, `pv19.py`: luôn loại 3), `s2c/20` là loại 5;
     `sqpv.a50` ghi `flags[1]` của gói vào byte **`sqsz.F`** (`flags[0..2]` → `D`, `F`, `C`, [05-battle](events/05-battle.md#s2c-19)).
     Trạng thái 15 lấy mục chờ `y` rồi `G += y.F` (`sqnc.a4` đọc `F` 0x14b971c, ghi `G` 0x14b9d00) khi **`sqmb.g ≠ 1`** (`cmp w8, 1; b.ne`
     0x14b98c8): giả lập `a4G.py` với loại 3 và 5, `F` 0/1/2, `g` 0/1/2/9, bên 0/1: `G` tăng đúng `F` ở mọi ô trừ `g = 1` (Bạch Hổ), không
     phụ thuộc bên đi. (Ghi cũ "`F[1]`, chỉ khi `g == 0`" là sai: không phải mảng `sqnc.F` của combo, và `g = 2`, `9` cũng cộng.)
  2. **Bật cờ `I`.** `s2c/24` (gói lượt) dựng `new sqsz(seq, 2)` (`pvop.py` với `OP=24`); `sqnc.w()` đưa loại 0/2 vào `sqnc.e(sqsz)` (`e61`
     0x154b24c), hàm này gọi `sqnc.a(sqsz.e, …)` (`a43`: `K` = tới lượt mình) rồi `I = sqsy.b(sqsz.d)` (0x154e994 → 0x154eadc) và `d(7)`
     (`e61.py`). `sqsy.b(n)` (0x1959424) = `(n | 2) == 2`, đúng với 0 và 2 (`sqsy_b.py`), nên **mọi gói lượt bật `I`**.
  3. **Hiện.** `sqnc.v68` (vào trạng thái 7) đặt bên mới `j = !K`, lấy rồi xoá `I`, `G = max(G, 0)`; khi `I` và `G > 0`: `G − 1`,
     `sqmx.c(j, G cũ)`, `H = G cũ` (`nc_v68.py`, `nc_v68b.py`), **trước** `sqmx.f(j)` (biển lượt/ánh chớp khung). `F[0..20]` (mảng combo)
     bị xoá ở mọi nhánh ([Combo "xN"](#combo-xn)). `sqmx.c85` → `O.a(n, j)` → `o.sqd.a2(n, j)`: `H = n`, `I = j`, `a(3, 40)` (`mx_c85.py`).
     `O` là đối tượng "biển khác" (như Hết nước đi), không phải biển lượt `P`; `f33` chỉ tắt `O` khi đang là biển chờ (5).

  Vậy với ăn 4 (server gửi `flags[1] = 1`): nước xong `G = 1`, gói lượt kế tiếp (vẫn bên đó) hiện **"Còn 1 lượt"** 40 tick, vàng nếu là
  mình, đỏ nếu là đối thủ, cùng lúc ánh chớp khung và không có biển lượt (bên không đổi, `f33`); `G` về 0 nên lượt sau không hiện nữa.
  Server gửi `F = 2` thì hiện "Còn 2 lượt" rồi lượt sau "Còn 1 lượt". Không có âm riêng: `board_extra_turn` không bao giờ được phát
  ([Âm thêm lượt](#âm-thêm-lượt)).

  **Vẽ** `o.sqe.a1` 0x1cac800 với trạng thái 3 (`oe_a1_count.py`): tâm giữa bàn, tỉ lệ `s` = `kẹp(u/52; 0,8; 1,3)` × "Chữ thông báo" ×
  `g(tick)` (phóng 1,3 → 1 trong 6 tick), không dời; dải đen cao **1,5 ×** chiều cao cụm × hệ số ô, không theo nhịp phóng (`F 3`: số phóng 1,075 mà dải vẫn 88,875; `captures/evidence-extra-turn/s/oe_a1_count.out`) (biển lượt dùng 1,6 × cao ảnh), rồi
  `o.sqe.a5(sql, N, đỏ, cx, cy, s)` (0x1cb4118). `a5` lấy bảng phần `o.sqd.a(String)` (0x1caa0c8: một hàng `[x, đỉnh, rộng, cao]` cho
  `txt_con`, mỗi chữ số, `txt_luot`; hằng `1.638`, `8.6`, `91` ghi trong hàm; lấy min đỉnh / max đáy để căn giữa dọc) và vẽ bằng
  `sqj.a` (`oe_a5.py`, `o.sqf` lấy theo [Vẽ chữ số](#chữ-nổi-sát-thương-hồi-máu)). Bảng vị trí (đơn vị stage, tính từ tâm, nhân `s`):

  | Phần | Ảnh | Công thức | Ví dụ N = 1 (giả lập, tâm 534, 235, s 1) |
  |---|---|---|---|
  | Tổng rộng | | `W = 84 + 8,6 + D + 8,6 + 91`, `D = (Σ bước − (n − 1))·1,638` (`o.sqd.u = 8.6`, `q = 1.638`) | 214,821 |
  | `txt_con_gold` / `txt_con_red` (`sqh.fc`/`fd`) 84×50 | tâm | x `−W/2 + 42`, đỉnh `0` trong cụm | tâm (468,59; 230,375) |
  | chữ số (`sqh.eW` = `mb_numbers`) | nguồn `(cột·22 + (22 − bước)/2, hàng·28, bước, 28)`, hàng 5 (y 140) vàng / 2 (y 56) đỏ | trái x `−W/2 + 92,6 + Σ (bước trước − 1)·1,638`, rộng `bước·1,638`, cao `28·1,638`; đỉnh `48,5 − 27·1,638` trong cụm (`r = 48.5`, `t = 27`) | nguồn (26,095; 140; 13,81; 28), đích (519,19; 209,649; 22,621; 45,864) |
  | `txt_luot_gold` / `txt_luot_red` (`sqh.fe`/`ff`) 91×55 | tâm | x `W/2 − 45,5`, đỉnh `48,5 − 44,25` trong cụm (`s = 44.25`) | tâm (595,91; 237,125) |
  | Cụm | | cao `H` = max đáy − min đỉnh = 59,25; đỉnh cụm ở `cy − H/2` | dải cao 88,875 |

  N = 12: con tâm x 453,233, số trái 503,833 và 524,816, luot tâm 611,267 (`oe_a5.out`). Các ô `s = 2` nhân đúng 2 (cùng file).
  **Remake (03/12):** `BattleFlow` cộng `TurnsLeft += MoveResult.ExtraTurns` (số lượt thêm, như `G += F`) khi `Kind ≠ BattleFlowSpec.Count.SkipKind` (1); vào
  `Turn` (luôn từ gói lượt `OnTurn` → `TakeTurn`, tức đường `e61`) gọi `IBattleStage.ShowCount(bên, N)` rồi `ShowTurn`. `BattleController`
  hiện `Notice` kiểu `Count`; `TurnBannerView` dựng các phần theo `BattleBanners.CountParts` (`BattleCountSpec`), màu theo bên, dải
  `BattleCountSpec.BandHeight`. Server remake gửi số lượt thêm (u8 `ExtraTurns` trong BattleTurn/BattleCast) theo luật đo được của server gốc
  ([Thêm lượt](events/07-auto-battle.md#thêm-lượt): mỗi đoạn ≥ 4 và mỗi cặp L/T 3 + 3 một lượt, chữ thập không; trước 03/12 remake chỉ gửi 0/1
  và chỉ tính đoạn ≥ 4).
  Mock `b03-xt-play:<ô>` (ăn 4 thật trong trận Offline), `b03-xt-count:<ô>:<bên>:<N>`; ảnh trong `captures/evidence-extra-turn/`.
- <a id="âm-thêm-lượt"></a>**Âm thêm lượt** (`board_extra_turn`, REA tĩnh 03/12): chuỗi chỉ có một bản trong thư viện (0x3a24c4d), chỉ
  `register_methods` của `sqfp` (0xc881e0) nạp nó (`strref.py str board_extra_turn`), và chỉ `special_clinit` của `sqfp` dùng nó: đăng ký âm
  lượng `sqfp.a("board_extra_turn", {1.0})` (0xc810bc, trace `captures/evidence-audit-battle/r2/B-claude/all/com_mh_sqfp_154/clinit_154_20.trace`).
  Không hàm nào của `sqfp` trả chuỗi này (trace mọi hàm, không có `cs[38]`; bảng `sqfp.f` chỉ có 8 âm viên), không lớp nào khác có nó
  trong bảng chuỗi (khác `board_turn` ở `sqmx`, `board_combo`/`board_fill` ở `sqnc`). Giống `board_swap` ([Tráo không có âm](#tráo-không-có-âm)):
  game **không phát** âm này; remake cũng không phát, `SoundSpec` chỉ giữ dòng âm lượng.

### Kỹ năng và hiệu ứng khác

Chi tiết từng kỹ năng (lớp hiệu ứng, tấm, máy trạng thái, toạ độ, biểu tượng chỉ số, hộp Kỹ năng): [battle-skills.md](battle-skills.md).

Phần kỹ năng do một phần việc riêng làm tiếp; dưới đây là những gì lần đọc này đã xác nhận để phần đó dựng lên.

- Hiệu ứng kỹ năng là các lớp con `com.mh.sqc` (cha `sqfa`): `sqnr`, `sqns`, `sqnt`, `sqnu`, `sqnv`, `sqnw`, `sqnx`, `sqny`,
  `sqnz`, `sqoa`, `sqob`, `sqoc`, `sqod`, `sqoe`, `sqof`, `sqog`, `sqoh`, `sqoi`, `sqoj`, `sqok` [bin-Java].
- **Áp kỹ năng.** `sqmx.a74(sqon, byte[]×4, int)` (0x1466a4c) phát âm `sqnj.a(sqfp.d(sqon.a))` ngay đầu (0x1466ec4), rồi rẽ
  theo `sqon.a` = mã kỹ năng (bảng 0x5c84a6 / 0x5c84b8 / 0x5c84ca); 4000 và 4008 chung nhánh 1000 (0x146d75c), 4003 chung 1004
  (0x1470ae0), 4005 chung 1005 (0x1470bc8). Mỗi nhánh gọi `sqmx.a75(p0, mã, p2…p6)` (0x148d7f8): tìm trong `sqmx.H` một `sqc`
  rảnh cùng mã, không có thì dựng mới theo mã (bảng 0x5c84dc / 0x5c8500 / 0x5c84ee), đặt `sqc.a = 1.0`, gọi `sqc.a(p2…p6)`
  (0x149215c); mã không có lớp → trả −1 (0x14911fc), không vẽ gì [bin-native].

  | Mã | Lớp | Tấm (hàm dựng) | Động tác trong `vfx/skills/<id>099.fx.bytes` [file] |
  |---|---|---|---|
  | 1000 | `sqnr` | `1000099` | 0: 1 khung (quả cầu, neo 33); 1: nổ 13 tick `{0,0,1,1,1,2,2,3,3,3,4,4,4}` |
  | 1001 | `sqns` | `1001099`, `a_(3)` | 1: 11 tick `{0,0,1,1,2,2,3,3,4,4,4}` |
  | 1004 / 4003 | `sqnt` / `sqoh` | `1004099` (+6 `sqke(0)`) / `4003099` | 16 tick |
  | 1005 / 4005 | `sqnu` / `sqoi` (con `sqnu`) | `1005099` 142×66, 6 `sqke(0)` / `4005099` 142×58, 6 `sqke(2)` | 1: 7 tick `{0,0,1,1,2,2,2}` |
  | 1006 | `sqnv` (con `sqnr`) | `1006099` | 0: 1 khung; 1: 9 tick |
  | 1007 | `sqnw` | `1007099`, 103×126 | 0: 12 tick `{3,3,1,1,0,0,2,2,2,4,4,4}` |
  | 1008 | `sqnx` | `1008099`, 63×130 | 0: 26 tick; 1: 1 khung |
  | 2000 | `sqny` | `sqgp.a(2000)`, khung tay `{0,0,1,1}`, `E = 3` | 0: 4 tick |
  | 2003 | `sqnz` (con `sqnr`) | `2003099` | 0: 1 khung; 1: 9 tick |
  | 2004 | `sqoa` | `sqdw.a(2004099)` | 0: 9 tick `{0,0,1,2,2,2,2,2,2}` |
  | 2006 | `sqob` | `2006099` | 0: 6, 1: 7 tick |
  | 2007 | `sqoc` | `sqdw.a(2007099)`, `a_(33)`, phụ `sqfa` `k(55)`, `a_(17)` | 0: 13 tick, hộp 212×1056 (tia sét dọc) |
  | 2008 | `sqod` | `2008099`, 36 `sqfa` con `a_(3)` | 1: 6 tick; 3: 5 tick |
  | 4000 / 4008 | `sqoe` (con `sqnr`) | `4000099` | 0: 1 khung; 1: 7 tick |
  | 4001 | `sqof` | `4001099`, `a_(33)` | 0: 12 tick |
  | 4002 | `sqog` | `4002099` | 0: 7, 1: 8 tick |
  | 4006 | `sqoj` (con `sqoe`) | `4006099` | 0: 1 khung; 1: 7 tick |
  | 4007 | `sqok` (con `sqnw`) | `4007099`, 245×246 | 0: 13 tick |
  | 1002, 1003, 2001, 2002, 2005, 4004 | không (−1) | | |

- **Họ "đạn" `sqnr`** (1000, 1006, 2003, 4000, 4006, 4008): `sqnr.a(x1, y1, x2, y2, chờ)` (0x16ab410): gốc `(x1, y1)`, đích
  `(x2, y2)`, lật `e(2)` khi `x1 < x2`, chạy động tác 0; bước mỗi tick `sqfk.b(x1, x2, 10)`, `sqfk.b(y1, y2, 10)` (0xc63974:
  `|b − a|/10`, hoặc 1 khi `|b − a| ≤ 10`) → **bay khoảng 10 tick (400 ms)** thẳng; chờ `chờ` tick trước khi bay; tới đích
  (`sqnr.b_` 0x16ad220) thì `a_(3)` và động tác 1 (nổ) [bin-native].
- **Vị trí và tỉ lệ.** `sqmx.d(bên, x)` (0x1494b00) = `round(cx + (x − cx)·sqll.b(bên))`, `cx` = giữa hộp nhân vật;
  `sqmx.e(bên, y)` (0x1495854) tương tự quanh đáy hộp. `sqmx.a76` (0x1493b84) chỉ gán `H[i].a, b, c`; trong `a74` tỉ lệ là
  `sqll.b((~w21) & 1)` (0x146ce68), tỉ lệ nhân vật của bên đối diện với tham số int cuối của `a74` [bin-native].
- **Rung, chớp.** Không thấy mã rung màn hay ảnh chớp trong các lớp trận đã trace. Có khoá cài đặt `crit_vibrate` (`sqlr.J`) và
  chuỗi `vibrate` (`sqdb.b` 0xa2e4e8, `MyGame2D.a10` 0x25a0504): rung máy khi chí mạng là một cài đặt [bin-Java, bin-native];
  điều kiện và thời lượng: Còn mở.
- Đã đọc ở phần khác: tư thế niệm phép `sqnm` (`casting_ball.png`) và đòn lao tới ở [Hai nhân vật](#hai-nhân-vật-trong-trận);
  hiệu ứng đi kèm nhân vật (`sqec`, `sqdz`, `sqop`) ở [Biểu tượng trạng thái](#biểu-tượng-trạng-thái).
- `com.mh.sqel` (hạt combo, xem [Hạt bay](#hạt-bay-sau-khi-ăn)), `com.mh.sqei` (95×62, khung `a_(33)`, ảnh `sqgp.w/I/R` theo
  0/1/2, trường `sqmx.V`), `com.mh.sqdt` (banner thắng/thua) [bin-Java].
- Âm của bàn (`com.mh.sqfp`, file `sfx_<tên>_NN.wav`): `board_turn`, `board_swap`, `board_swap_fail`, `board_fill`, `board_drop`,
  `board_combo`, `board_extra_turn`, `board_upgrade`, và một âm mỗi loại viên `board_sword`, `board_heart`, `board_yinyang`,
  `board_peach`, `board_water`, `board_star`, `board_gold`, `board_firesword` [bin-native]; `board_extra_turn` và `board_swap` có trong bảng nhưng
  không bao giờ được phát ([Âm thêm lượt](#âm-thêm-lượt)). Đã có trong
  `games/Assets/GameAssets/audio/sfx/` (`sfx_board_*_01.wav`, một số có `_02`).

### Tài sản

| Tài sản | Dùng ở | Đường dẫn trong `games/Assets/GameAssets/` |
|---|---|---|
| tấm `9220`…`9228` (khung 168, 7 động tác, neo 3) | viên (máy dùng tấm này, [Tấm](#tấm-viên-fx-9220)) | `vfx/battle/9220.*` … `9228.*` |
| `chess_piece_0..8.png` 294×42 | dự phòng của viên khi thiếu tấm (remake không dùng) | `unclassified/chess_piece_0.png` … `chess_piece_8.png` |
| tấm `9241`, `9244` (mũi tên 76×68, hộp 56×44, lệch −8, −12) | con trỏ, gợi ý | `vfx/battle/9241.png` + `.fx.bytes`, `9244.*` |
| tấm `9243`, `9245` (khung 172×172, neo 3) | con trỏ | `vfx/battle/9243.*`, `9245.*` |
| tấm `9215` (khung 248 và 192, 2 bước) | con trỏ | `vfx/battle/9215.*` |
| tấm `9201`, `9202`, `9203` | nổ Kiếm lửa | `vfx/battle/9201.*` … `9203.*` |
| tấm `9204`, `9212` | `sqel`, `sqdg` | `vfx/battle/9204.*`, `9212.*` |
| `mini_explosion_fire.png`, `_b`, `_p` 131×32 | dự phòng nổ | `unclassified/mini_explosion_fire*.png` |
| `zoom_focus.png` 124×62 | dự phòng `9215` | `unclassified/zoom_focus.png` |
| `arrowfocus1.dat`, `focusmovechess2.dat` | dự phòng mũi tên, khung | không có |
| `chess_crystal.png` 78×117 / tấm `9209` | hạt sau khi ăn (`sqdc`, `sqld`), `sqlc` của nhân vật | `unclassified/`, `vfx/battle/9209.*` |
| `star_blue.png` 33×11 / tấm `9204` | combo (`sqel`) | `unclassified/`, `vfx/battle/9204.*` |
| `blood_throw.png` 300×33 | `sqll.g`, vẽ khi bị đánh ([battle-fighters](battle-fighters.md#bị-đánh)) | `unclassified/` |
| `casting_ball.png` | tư thế niệm `sqnm` | `unclassified/` |
| `barrier.png` / tấm `9207`, `fire_rage.png` + `fire_rage_ext.png` / tấm `9200` | `sqdz`, `sqec` đi kèm nhân vật | `unclassified/` |
| `skill_stat_updown.png` / tấm `9216` | `sqop` tăng/giảm chỉ số | `skills/skill_stat_updown.png` |
| tấm `<mã>099` kỹ năng | `sqnr…sqok` | `vfx/skills/<mã>099.*` |
| `txt_miss`, `txt_block`, `txt_revive` | chữ `sqnn` | `unclassified/` |
| `text_win`, `text_lose` (3 khung ngang) | banner `sqdt` | |
| `turn_mine`, `turn_theirs`, `txt_no_move`, `txt_waiting`, `txt_con_gold/red`, `txt_luot_gold/red`, `mb_numbers` | biển báo | `unclassified/<tên>.png` |
| `guide_fx_firesword` 132×132 | Cẩm nang | `unclassified/guide_fx_firesword.png` |

Tấm `vfx/battle/*.fx.bytes` đọc được bằng `Games.Core.Art.FxSheet`; cỡ vẽ = cỡ tấm / `sqdx.c` (4 hoặc 2 ở bậc 2, xem
[Chạm, chọn, gợi ý](#chạm-chọn-gợi-ý)).

### Ảnh khác bản máy, bậc tài nguyên và lọc ảnh

Rà 03/12 (tĩnh: `trace.sh`, r2, giả lập `emux`; script trong `captures/evidence-piece-art/`).

**Tấm `sqdw.d`** (39 số, clinit 0xb24b6c theo thứ tự: 9209, 9215, 9220…9228, 9241, 9243, 9244, 9245, 1000099, 1001099, 1004099…1008099,
2000099, 2003099, 2004099, 2006099…2008099, 4000099…4003099, 4005099…4007099, 9201, 9202, 9203, 9216). Remake:

| Tấm | Máy (bậc 2) | Remake | Kết luận |
|---|---|---|---|
| `9220…9228` viên | tấm fx, 1/4 ([Tấm](#tấm-viên-fx-9220)) | trước 03/12: `chess_piece_i.png` (dự phòng) | sửa: `PieceView` vẽ tấm |
| `9220 + n` icon `chess:n` (Cẩm nang, Tự động `com.g.b.sqv` = `sqb("chess:" + i, 44, 44)`) | `com.g.i.sqb.a5` 0x31ad53c: bậc ∈ {1, 2, 4} thì `sqdw.a(9220 + n)` (giả lập `chessfx.py`, bậc 2: gọi `sqdw.a(9223)` cho n = 3), vẽ `sqdx.a(Batch, 1, k[0], x, y, d/42)` (`a11` 0xb13ea0: tỉ lệ `d/42/c`, góc trên-trái hộp, lệch khung × tỉ lệ) | trước 03/12: khung 0 `chess_piece_n` | sửa: `PieceIcon` ([hud-windows](hud-windows.md#mã-icon-cẩm-nang-comgisqb--commhnsqf)) |
| `9241`, `9243`, `9244`, `9245` con trỏ/mũi tên; `9201…9203` nổ; `9209` tinh thể; `9216` biểu tượng trạng thái; 22 tấm kỹ năng | tấm, 1/4 | `SheetView`/`FxFrames` chia `BattleViewSpec.SheetDivisor`, `SkillFxSpec.SheetDivisor` = 4 | đã khớp |
| `9215` khung zoom | tấm, 1/4, chỉ khi có `s2c/1261` | không vẽ (không có gói) | đã khớp (xem `TR6` ở [measure-todo](measure-todo.md#trận-đấu-và-bàn-cờ)) |
| ngoài danh sách: `9204` sao, `9212` vòng chờ, `9200`/`9207`/`9210` nhân vật, `9213`/`9214` dấu, `9206` cổng | tấm, 1/2 | chia 2 (`SmallSheetDivisor`, `BattleFighterSpec.Fx`, `StampDivisor`, `FxView` đơn vị `HudStageSpec.Scale`) | đã khớp |

**Bậc tài nguyên.** `sqk.b()` = 2 trên máy thử. Nơi đọc bậc đã thấy: `sqdw.a(sheet, k)` (`c = 2k` cho 39 tấm trên, `k` cho tấm khác);
`com.g.i.sqb.a5` (thử tấm khi bậc ∈ {1, 2, 4}); `com.mh.q.sqf` (lọc, dưới); TierImage `com.mh.q.sqj` (chọn cỡ theo `sqj.e2` 0x1e060dc,
xem [hud-windows](hud-windows.md#viền-động-theo-cấp-cường-hoá)). `sqp.b(tên)` (0x25bbf3c) không theo bậc: đổi `.png` thành `.dat`, đọc một
file. Remake không có thư mục `x1/`, `x2/` theo bậc cho các ảnh trên.

**Lọc ảnh (filter)** trên máy, theo lớp:

| Lớp | Lọc | Nguồn | Remake |
|---|---|---|---|
| `sqp` của tấm fx (`sqdw.d` đặt `sqp.c = true`) | Linear | `sqp.a9` 0x25c7940: `setFilter(c ? Linear : Nearest)` (GetStaticObjectField 0x25c8474 / 0x25c8708, gọi 0x25c8954) | Bilinear, khớp |
| `sqp` thường `sqp.b("x.png")` (`c` để false): trong trận `skill_stat_updown`, `casting_ball`, `blood_throw`, `chess_crystal`, `star_blue`, `fire_rage*`, `barrier` (`sqgp`), `text_win/lose` (`sqmx` hàm dựng), `zoom_focus`; ngoài trận `magic_gate`, `blacksmith`, `font_*` | Nearest | như trên | Point từ 03/12 (`TextureFilterSpec.PointFiles`) |
| TierImage `com.mh.q.sqj` | Linear khi `sqj.m` hoặc `sqc.d`, không thì Nearest | `sqj.a4` 0x1e0d294 (GetBooleanField `m` 0x1e0e384, `d` 0x1e0f480, setFilter 0x1e0fe34); giả lập `tierfilter.py`: (m, d) = (0, 0) → Nearest, (0, 1), (1, 0), (1, 1) → Linear; `m` = `sqk.b(sqk.b())` đúng ở bậc 2 (`sqj.e2` 0x1e060dc) | Bilinear, khớp ở bậc 2 |
| `com.mh.q.sqf` (SmallImage `sqg`, icon đồ `offline/i<n>.dat`) | Linear khi `sqk.b(sqk.b())` (bậc ∈ {1, 2, 4}), tức Linear ở bậc 2 | hàm dựng `sqf` [bin-Java] | Bilinear, khớp |

Banner Thắng/Thua: `sqmx` gọi `sqp.b("text_win.png")`, `sqy` nạp `sqgo.c("text_win")`; cả hai Nearest. Bảng đủ mọi bộ nạp, ảnh remake
nào đi đường nào và phần còn mở: [Lọc ảnh](texture-filter.md); `TR16` ở [measure-todo](measure-todo.md#trận-đấu-và-bàn-cờ).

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
| `com.mh.sqma` | điều khiển khi đánh, chờ quái | `a11` 0x12ce8f0, `a7` nhận nước quái 0x12c8574, `a8` nhận lượt 0x12c9e74 |
| `com.mh.sqeu`, `sqnn` | số nổi, chữ Xí Hụt/Đỡ đòn/Hồi sinh | `sqeu.a3` 0xbe8070, vẽ 0xbe8d38; `sqnn.a` 0x169c278 |
| `com.mh.sqdc` | hạt tinh thể | `a` 0xa300e4, tick 0xa395c0, vẽ 0xa371d0 |
| `com.mh.sqeb` / `sqed` | nhân vật / quái trong trận | `sqeb.a1` lao tới 0xb3f6d4, `b7` 0xb499a4; `sqed.b2` 0xb6dac4 |

Hook native an toàn hơn Java (xem `.claude/skills/mock-ui/SKILL.md`); đọc chuyển động chỉ làm được khi có một trận được phép.

### Còn mở (hoạt ảnh)

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Hạng thứ nhất `X` trong max của `sqmx.a56` (thời gian một đoạn) và các nhánh trả 0 sớm (`cu.k`) | Nhánh có max 0x143e0d4, `X` nạp 0x143d854 | Đi tiếp luồng ô ngăn xếp của `a56`; hoặc Frida đọc `sqnc.E` sau checkMixing |
| `cu.j` khác 0 đến từ đâu (kỹ năng `a46` truyền `[sp, 0x78]`) | `sqnc.a2` là nơi ghi duy nhất; `r()` truyền 0, `a12/b13` chép | Gỡ `[sp, 0x78]` trong `sqnc.a46` |
| Định nghĩa đúng của N (số hàng rơi) cho viên cũ trong `q()` | `[sp, 0x20] + w8` ở 0x14f9b58 | Đọc vòng viên cũ của `q14` |
| Trạng thái 15, 16, 19, 20 làm gì trên màn; ai gọi `d(20)`; `E` của tick 9 (hàm tĩnh cmethods 240) | Nhánh `d9`/`a()` đã đọc như bảng | Gỡ tên cmethods 240 của `sqnc` (`res.py`); xử lý gói chờ `y` ở trạng thái 15 |
| Khi nào `c2s/14` gửi ngay thay vì sau 25 tick | `sqh.a(ZZZZI)` 0x6e4224…0x6e43b0 (`z2`, `z3`, `z4`, `i != 1`) | Gỡ đối số ở 0x12cba94 (ô ngăn xếp dùng lại) |
| Con trỏ đầu lượt `sqnc.u()` 0x1557020 (zoom `9215` rồi khung ở ô `(k, l)`, khi `sqmb.g ≠ 1`) | `sqnc.w()` 0x155f1a8 đưa mục loại `sqsz.d == 9` cho `sqnc.f(sqsz)` 0x1551944, hàm này gọi `u()` chỉ khi `sqsz.e` (giả lập `w69.py` d = 0…14: 0, 2 → `e(sqsz)`, 3 → `c`, 4 → `d`, 5/6 → `a(sqsz, Z)`, 9 → `f`); `sqsz.e` = `flags[3]` của `s2c/19` khi chưa hết trận (`a50.py`) | REA tĩnh 03/12: `new sqsz(seq, 9)` ở `sqnc.a59` (0x15453c4), do `s2c/1261` gọi: `sqjt.a` 0x10371dc đọc (u8, i32, u8, chuỗi) → `sqqf` 0x17c8f24 → `a59`, `e = sqjt.b(c)`. Không gói `s2c/1261` nào trong các bản bắt, nên trận thường không vẽ `9215`; remake không có gói này. Còn: lúc nào server gửi `s2c/1261` (cần máy) |
| Âm `board_<loại>` khác (`board_drop`…) phát ở đâu (`sqfp.a(int)` 0xc7b500 trả tên). `board_swap`: không phát khi tráo ([Tráo không có âm](#tráo-không-có-âm)) | Quét JNI `sqnc`/`sqbl`/`sqma`/`sqmx`; giả lập đường tráo (02/12) | Tìm chỗ nạp id phương thức `sqfp.a(I)` trong bảng `cmethods` |
| Pha 2 của `sqdc`: khung `i` khi tới đích bị đặt lại 1 (không ảnh hưởng vì đã ẩn); nhánh `sqo.g` (màn dọc) của `sqdc.a` | Giả lập 0xa300e4 với `sqo.g = 0` | Giả lập với `sqo.g = 1` |
| Ô ứng viên của đợt đầu sau khi tráo (`sqnc.a25` → `a2`) và chữ thứ hai ở chỗ giao L/T của [Combo "xN"](#combo-xn) | Đếm N, chỗ chữ, đặt lại đã giả lập (03/12) | Giả lập `a25` với bàn có chữ L |
| Bộ đếm `K`, `J` của `sqck.b_` (hàng `l − 2`, 0x985180) | Thấy đếm, chưa thấy vẽ | Đọc nhánh bảng nhảy 0x985180 và các hàm vẽ dùng `J`/`K` |
| Trận mới có đi qua trạng thái 0 (cả bàn rơi vào) lúc mở màn không | Ai đặt 0: tick 10 | Đọc chỗ `sqmb.a20` gọi bộ điều khiển; Frida `d9` khi có trận được phép |
| Khung vẽ `blood_throw` (đã biết chỗ dùng: `sqll.g = sqgp.p`, vẽ trong `sqll.a_27` khi `sqll.e ≤ 6` và đòn không trượt, xem [battle-fighters](battle-fighters.md#commhsqll-đội-chỗ-đứng-thứ-tự-vẽ)) | Hằng 5, 6 ở 0x11de858, 0x11debe4 | Đọc tuyến tính `sqll.a_27` 0x11de65c… |
| Ý nghĩa đủ đối số `p0…p6` của `a75` cho từng kỹ năng, đường đi các lớp ngoài họ `sqnr`, mã 1002/1003/2001/2002/2005/4004 | 24 chỗ gọi trong `a74`; tấm `1003000`, `2005000`, `4004000` có dạng tấm nhân vật | Phần kỹ năng (agent riêng) |
| Rung máy khi chí mạng (điều kiện, thời lượng) | Chuỗi `crit_vibrate`, `vibrate` | Trace `sqdb.b`, `MyGame2D.a10` |
| Hằng `o.sqf` `a…e` (22, 28, 10, 13, 5) | Không có trong `o.sqf.a6` | Đọc `o.sqf.a3/a4` (0x1cb8e68, 0x1cb96d0) |

## Hai nhân vật trong trận

Đọc tĩnh 30/11; không có Frida trong trận. Chỗ đứng trên màn ở [Hai bên](#hai-bên-chân-dung-tên-thanh).

Đầy đủ trạng thái, đòn lao tới, phản ứng trúng đòn, tư thế niệm chú và dòng thời gian một đòn: [battle-fighters.md](battle-fighters.md).

- **Lớp.** Hàm dựng `sqll` (jadx `--show-bad-code`) [bin-Java]: bên 0 (mình) luôn `sqll.c(sqcc, 0)`; bên 1 là `sqll.a(sqcc, 1)`
  khi đối thủ là quái (`sqce.b()`) và `sqcc.ad > 0`, không thì `sqll.c(sqcc, 1)` (đấu người).
  - `sqll.c` (`c6` 0x11b2afc) dựng **`com.mh.sqeb`** = nhân vật ghép như trên bản đồ: `sqbr.c(sqcc)` (các lớp), `sqbr.a(sqcc.ap)`,
    `sqbr.f(sqcc.ao)` (`sqew`), sáu `sqci` từ `sqbr.a/b/c/e/d/f(sqcc, lớp×4, Z)`, một `sqnm` từ `sqbr.a(sqcc, sqgp.r, …)`
    (`casting_ball.png`), và `com.mh.z.sqq.a(sqcc.au, Z)` [bin-native]. Cách ghép lớp: `docs/app/character-sprites.md`.
  - `sqll.a` (`a4` 0x1172348) phát một âm (`sqfp.b(String)`) rồi trả `sqll.b(sqcc, 1)` (`b5` 0x1172fe0, 260 KB), dựng
    **`com.mh.sqea`** (14 chỗ dựng) hoặc **`com.mh.sqed`** (12 chỗ) tuỳ quái [bin-native]. Quái nào dùng lớp nào: Còn mở.
- **Động tác của nhân vật ghép** (`sqbr` dựng `sqci(lớp, ảnh, G, …)`, `G` = động tác trong `.meta`; `G` đọc từ
  `mov w8, N; stur w8, [x29, −0x58]` trước `new sqci`) [bin-native]:

  | Bộ dựng | `G` | Bảng tick (tĩnh của `sqci`) | Trường `sqeb` |
  |---|---:|---|---|
  | `a18` 0x842b10 | đứng | `a`, `g` | `s` (cũng là động tác đầu) |
  | `b19` 0x846948 (0x847624) | 1 | `c` (chạy, 6 × 3) | `t` |
  | `c20` 0x84953c (0x84a220) | 2 | `b` `{0,0,1,1,2,2,3,3,3}` (chém, 9 tick) | `u` |
  | `e22` 0x84ed2c (0x84fa08) | 7 | `d` (9 số 0) | `w` |
  | `d21` 0x84c138 (0x84ce14) | 9 | `f` (5 số 0) | `v` |
  | `f23` 0x851920 (0x8525fc) | 8 | `e` (`[0]`) | `x` |
  | `a24` 0x85451c | `sqnm` | `casting_ball` | `y` |

  Thứ tự đối số hàm dựng `sqeb(bên, ci1…ci6, sqnm, sqew, int, long)`: `s = ci1, t = ci2, u = ci3, v = ci5, w = ci4, x = ci6`
  [bin-Java]; `c6` gọi a, b, c, e, d, f theo thứ tự đó [bin-native].
- **Đổi động tác** `sqeb.b(trạng thái)` (`b7` 0xb499a4, đọc tuyến tính): 1 → `t` (chạy, hoặc `sqew` khi có), 3 → `w` (G 7),
  4 → `x` (G 8), 6 → `y` (`sqnm`, tư thế niệm phép), 8 → `w`, 7 → đọc `sqa.c`; còn lại `u`/`v` [bin-native]. Nghĩa trạng thái 3, 4,
  7, 8 (bị đánh, ngã, thắng?) và các động tác 7, 8, 9: Còn mở.
- **Quái** `sqed.b(trạng thái)` (`b2` 0xb6dac4): `r = trạng thái`, rồi `s.b_(trạng thái)`: **động tác của tấm quái = số trạng
  thái**; trạng thái 4 có nhánh riêng (`s.a(Z)`) [bin-native]. Tấm quái: `N` (`N + 9` là `.fx`), động tác 0 đứng thở, 4 chết
  nháy ([06-map-mobs#ảnh-quái](events/06-map-mobs.md#ảnh-quái)). `sqea` vẽ thêm một `sqfa` động tác 5 của cùng tấm [bin-Java].
- **Lật**: `sqea`, `sqeb`, `sqed` gọi `e(2)` khi bên 0, `e(0)` khi bên 1 [bin-Java]; `sqea`, `sqed` `a_(36)` [bin-Java].
- **Đi kèm mỗi nhân vật** (hàm dựng `sqa`) [bin-Java]: `sqec` (tấm 9200, dự phòng `fire_rage`/`fire_rage_ext`), `sqee`
  (`sqgp.w`, 95×62), `sqdz` (tấm 9207, dự phòng `barrier.png`), `sqnn` (chữ Xí Hụt/Đỡ đòn/Hồi sinh, `a(20)`, font `sqey.G`).
  `sqeb.H = {−10, −10, 10, 10, 0…}`.
- **Đòn lao tới** `sqeb.a(trạng thái, Z×5)` (`a1` 0xb3f6d4, đọc tuyến tính) [bin-native]: đích x tính từ hộp đối thủ (`sqa.a`:
  `d_()`, `m()`) và nửa bề rộng của mình; đích y `L = a.l() + a.n() − G.n()` (đáy thẳng đáy); `g = max(trạng thái, 11)`,
  `c = true`, `i = 13`, `h = 2`; bước `sqfk.b(G.x, đích, 2)` mỗi trục → **lao tới trong 2 tick**; rồi `b(2)` (động tác chém,
  9 tick). `a74` gọi `sqmx.a(bên, 32, 22, false)` (`a66` 0x1453db0) → `sqll.a(bên, 32, false)` + `sqll.g(22)`; `sqll.a(IIZ)` (`a34`
  0x11f743c) bật một `sqlc` (tấm `9209`) rồi `sqa.a(trạng thái, …)` [bin-native]. `sqll` có `j = 25` và `k = 10` `sqlc` tấm `9209`,
  động tác 1 và 2, bảng `{0,0,1,1,2,2,3,3,4,4,5,5,5}` (13 tick) [bin-Java]. Đã gỡ: `sqll.a(bên, n, true)` cho **người bên kia** (`a[1 − bên]`) lao; `sqeb.a1` là đòn lao (2 tick), quay về
  nhảy 2 tick: xem [battle-fighters](battle-fighters.md#ra-đòn).
- **Phản ứng trúng đòn**: chỉ đổi động tác (nhân vật động tác 7 trong 9 tick, quái động tác 3), không dời, không nháy đỏ; đỡ thì khiên
  `9207`, trượt thì lùi né: xem [battle-fighters](battle-fighters.md#bị-đánh).
- **Tỉ lệ nhân vật** `sqll.b(bên)` = `sqll.O[bên]` (float[2], ban đầu {1, 1}; `b12` 0x11c7d58); tính lại trong `sqll.b(Z)` (`b9`
  0x11be338) từ thanh "Nhân vật" (`sqlr.f(Z)`, 50–200), `sqmx.d()`, một `c(II)F`, `a(IIIIIIZZ)F`, `Math.min`, `a(IF)F`
  [bin-native]; công thức: Còn mở (một lớp trợ giúp bị ẩn tên, `cs[32] = None`).

## Còn mở

### Còn mở (bố cục)

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Lề 9 mảnh của `bhud_panel_tall` (remake để 20) | `o.sqa.d` là `sql` 9 mảnh, chưa đọc 4 số lề | Hàm dựng `sql` gọi trong `o.sqa` clinit 0x1c9916c |
| Đối số cuối của `sqll.a37` (lớp máu thưởng khi cập nhật thanh) lấy từ gói nào | `P` lúc mở trận = byte `Y` của khối người đánh `s2c/22` (`sqpv.e` 0x1862c14 → `sqce.d` 0x8d0e08), 0 ở cả 9 gói đã bắt; remake để 0 | Các chỗ gọi `sqll.a37` trong `sqnc` |
| Ánh chớp `mb_board_frame_flash` / `_red_flash` (α = `sqmx.y.c()`) | Thấy lời vẽ trong `e32` | Đọc `com.mh.o.sqc` (ai đặt, nhịp) |
| Ai gọi `sqmb.g()` khi đổi cỡ | `sqla.resize` 0x10ed9c0 gọi `e()` tĩnh ở 0x10ef114 | Đọc hàm đó |
| Nút `i-rank` ở trận Bạch Hổ: chạm mở gì | `sqmb.q` = byte `q` sau byte lượt của `s2c/22` (`a(B)B` 0x18b14d8): 1 ở 6 gói Bạch Hổ, 0 ở quái thường; `sqmb.b()` trả `q` | Ô `i-rank` trong `sqae.touchDown` 0x367ca0c; remake chưa có nút |
| Con trỏ đỏ hiện ngay đầu lượt quái ở ô `(k, l)` (`sqmx.a41`), remake chỉ hiện khi lướt | `a41` gọi `sqex.b`, `sqbl.c(II)`, `sqex.c(II)` | Thứ tự `a41` với `sqmx.m()` (ẩn con trỏ) trong `changeState` |
| Dời của biển lượt (`f(ms)` 12 đơn vị) lên hay xuống (`BannerRise`) | Công thức `o.sqd.f` | Dấu ở `o.sqe.a1` khi cộng vào y |
| Tâm phóng nhân vật theo thanh "Nhân vật" (`O = %/100`, `sqll.b9` 0x11be338); remake vẽ tỉ lệ 1 (mặc định 100 %) | | Chỗ dùng `sqll.O` trong `sqeb`/`sqed` vẽ |
| Dải đen biển lượt: mép mờ theo cột 2 đơn vị (remake dùng dốc liền) | `o.sqe.a6` 0x1cb5fac | Đọc vòng cột |

### Còn mở (khác)

| Mục | Đã thử | Hướng tiếp |
|---|---|---|
| Tâm phóng `o = u/42` khi vẽ bàn | `sqmx.w` đặt `o`, `p` | Tìm chỗ đọc `sqmx.o` trong các hàm vẽ `sqmx` (`j37`, `A38`, `a40`) |
| Lề an toàn `squ.b()` trên máy | `squ.b3` gọi `getSafeInset*`; chỉ ảnh hưởng cỡ ô tối đa | Frida khi được phép; với `P ≤ 113` cỡ ô 100 % vẫn là 48 |
| Vai trò `q[0..5]` (neo `q[i + 6]` đã gỡ: góc dưới-trái / dưới-phải) | `sqll.layout`, `sqll.a34` đọc `q[0]`/`q[3]` cho tia | Tìm chỗ ghi `q[0..5]` |
| `o.sqb.b(IIF)` floor hay ceil | cmethods 64 `(D)D` | Gỡ ô 64 của `o.sqb` |
| Nghĩa `flags[2]` = 1 / 3 của `s2c/19` (màu chữ số), cổng `sqmb.q` và `sqcc.U`, tiền tố số âm `cs[22]` | `sqnc.a8`, `sqpv.a50`, `sqpv.k22` | Đếm `flags[2]` trong `captures/**/*.jsonl` so với kỹ năng/viên; opcode của `sqpv.k22` |
| Phần thưởng cuối trận (EXP, xu, đồ) | Chuỗi "nhận được" thuộc lớp khác; chữ số nổi chỉ dùng cho sát thương | Trace trạng thái 9 (`sqmx`/`sqll` theo `sqjr.i`) |
| Lớp nào gọi `new sqmb(...)` khi `s2c/22` về | Danh sách lớp tham chiếu `com.mh.sqmb` | Trace bộ xử lý gói (`com.f.sqa`, `com.mh.sqiq`) |
| Nhân vật: quái nào dùng `sqea`/`sqed`, công thức tỉ lệ `sqll.O` (trạng thái, động tác, bên lao và phản ứng đã gỡ ở [battle-fighters](battle-fighters.md)) | `sqll.b5` so `sqcc.ad`; `sqll.b9` gọi `com.mh.o.sqo` | Gỡ switch `sqll.b5`; đọc `o.sqo.c(II)F`, `a(IIIIIIZZ)F`; Frida khi có trận được phép |
