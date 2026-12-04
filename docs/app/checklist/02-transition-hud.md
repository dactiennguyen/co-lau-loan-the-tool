# Checklist lối chơi 2: từ bản đồ vào trận và HUD bản đồ (bước 1–2, chỉ đọc)

Ngày 30/11. So bản Unity `games/` (cây làm việc hiện tại) với binary game 1.1.2
(`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx `captures/apk-1.1.2-vc9/jadx`). Bước này chỉ đọc và ghi lại, **không sửa mã**.
Trang gốc để đối chiếu: [battle-transition](../battle-transition.md), [hud-windows](../hud-windows.md#khung-nhân-vật-góc-trên-trái),
[gameplay-review](../gameplay-review.md). Mọi số ở đây đã đọc lại trong phiên này, trừ chỗ ghi rõ "(30/11, chưa chạy lại)".

## Cách làm

- **Giả lập** (`giả lập`): chạy thẳng hàm native bằng unicorn (`.claude/skills/mock-ui/scripts/jni/emu/`) với đối tượng giả, ghi mọi lời
  gọi JNI. Kịch bản của phiên này ở scratchpad `checklist/hud/` (không đưa lên git):
  - cụm góc phải `com.g.t.sqfq`: `fq_layout.py` (`layout` 0x39198f0), `fq_draw.py` (`draw` 0x39248e0), `fq_a17b.py` (`a(FFZ)` 0x393bd68);
  - nút điều khiển `com.g.t.sqag`: `ag_a5.py` (`a(FFZ)` 0x36a468c), `ctl2.py` (`sqct.b/c`, `sqag.a(II)`), `ctl.py` (`sqag.b(ZI)`), `ctl3.py`;
  - joystick `com.g.t.sqct`: `ct_draw.py` (`a(F)` 0x37b67c0, `draw` 0x37bd5e0), `ct_drag.py`;
  - khung nhân vật `com.mh.o.sqv.a1` (0x1cfd974): `sqv.py`;
  - nút chat `com.g.t.sqci.a(FFZ)` (0x37785bc): `ci.py`;
  - hộp đối đầu `sqdm.h` (0xa5f680): `h3.py` của đợt trước, chạy lại, cùng hai biến thể `h3_noB.py` (không có `s2c/22`) và `h3_sqa.py`.
- **trace** (`trace`): `jni/trace.sh` (jtrace) liệt kê lệnh gọi JNI kèm tên trường/hàm/chuỗi. Đầu ra ở `checklist/hud/jni/`:
  `fq_*.short` (mọi hàm của `sqfq`), `lf_create.short` (`sqlf.create` 0x1123b38), `sqk_b2.trace` (bộ nạp ảnh `com.d.sqk.b` 0x241991c),
  `ir_draw.short` (`sqir.a(sql,II)` 0xed3e9c), `osql_a5.short`, `agdraw.short`, `ctdraw.short`, `ct_a12.s`; skin `com.g.sqe.a()` ở
  `scratchpad/jni/skin.short`.
- **r2** (`r2`): đọc arm64. **jadx** (`jadx`): hàm dựng Java, hằng `static final`.
- **Ảnh** (`ảnh`): mock `CLLT_MOCK_PROJECT=scratchpad/unity-pregame/games mock.sh` (`hud`, `hud-dpad`, `hud-collapsed`, `battle-vs`,
  `battle-roundtrip`, 2307 × 1080 = stage 1068) chồng 50/50 lên ảnh máy `captures/ui1-2026-11-29/00-map.png` và `12-4buttons.png`
  (`checklist/hud/ov.py`, các ảnh `ov-*.png`, `stick.png`). Ảnh máy cắt 93 điểm ảnh trái (tai thỏ), 2,16 điểm ảnh / đơn vị.
  Ảnh `captures/atk1-2026-11-30/s0.png` cho thẻ mục tiêu.
- **Log Frida có sẵn** (30/11, không chạy lại, không dùng máy): `captures/ui2-2026-11-30/tree/t-menu.log` (cây actor của HUD) và
  `captures/ui2-2026-11-30/frida/c1-hud.log` (lệnh vẽ chữ). Chỉ dùng để đối chiếu. Cột "Cách kiểm" ghi việc đã làm trong phiên này.
- Các kịch bản `attack-enter:<tick>` báo "Không chém vào quái được" trong bản sao mock (thiếu dữ liệu bản đồ), nên không có ảnh từng tick.
- Đơn vị: stage, y hướng xuống, gốc trên-trái, trừ chỗ ghi "y lên" (toạ độ scene2d). Stage cao 500, rộng `W` = 500 × rộng / cao
  (`sqfr.e`): **1068** với máy 2400 × 1080 (vùng game 2307), **984** với cửa sổ Editor 722 × 367. Đường dẫn remake tính từ
  `games/Assets/Games/`.
- Ảnh máy có tên người chơi thật. Tài liệu này không chép lại tên nào.

Ký hiệu cột **Khớp?**: ✅ khớp · ❌ lệch (ghi người chơi thấy gì) · ❓ chưa chứng minh được (xem "Còn mở").

## 1. Từ nhát chém tới bàn cờ

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1 | Âm khi trúng | `Runtime/UI/Screens/Battle/BattleTransition.cs:41-42`: `atk_hit` rồi `atk_vs` cùng lúc tạo | `sqir.a28` phát `atk_hit`, rồi `a27` tạo `sqdm` → hàm dựng `sqeo` gọi `sqnj.a("atk_vs")` | 0xf5b6d0, 0xf54f0c; `sqeo.java:47` | jadx (+ r2 30/11, chưa chạy lại) | ✅ |
| 2 | HUD ẩn: những gì bị ẩn | `Runtime/UI/Screens/World/WorldScreen.Attack.cs:37` tắt cả nút `Hud`: khung nhân vật, cụm phải, nhiệm vụ, nút, chat, **dòng FPS**, 18+, thẻ mục tiêu | `sqlf.p.setVisible(false)`. `p` chỉ chứa `sqeb` (nhiệm vụ), `sqfq` (cụm phải), `sqag` (nút), `sqba` (chat), `sqci` (nút chat). Dòng FPS `sqdo` là con thẳng của stage, không thuộc `p` (cây actor: `sqdo` ở độ sâu 1, `sqeb`… ở độ sâu 3) | ẩn 0xf565dc; `sqlf.create` addActor vào `p` ở 0x1127498, 0x1127abc, 0x1127e90, 0x1128264, 0x11289b4, 0x1129a5c | trace | ❌ dòng "FPS / Ping" biến mất trong lúc hộp đối đầu hiện; game vẫn giữ |
| 3 | Khung nhân vật góc trên-trái trong lúc chờ | ẩn (cùng nút `Hud`) | vẽ bằng `sqir.U.a(g)` trong hàm vẽ cảnh bản đồ, không đọc `sqlf.p`; trước lời gọi có đọc một cờ tĩnh `a` chưa rõ lớp | `sqir.a2` 0xed3e9c, gọi 0xed87a0, cờ 0xed8720 | trace | ❓ → ❌ (sửa sau bước 3): cờ là `sqfe.a` (= true ở clinit 0xc4d7f4), vẽ khi `sqfe.a && com.mh.o.sql.a()`, không xét trạng thái đánh; game vẫn hiện khung trong lúc chờ, remake ẩn |
| 4 | Dòng 18+ và thẻ mục tiêu trong lúc chờ | ẩn | chưa tìm lớp vẽ | — | — | ❓ → ❌ (sửa sau bước 3): cả hai vẽ trong `sqir.a(sql,II)` 0xed3e9c (18+ khi `sqfe.b`, thẻ khi `sqlp.G != null`), không xét trạng thái đánh; game vẫn hiện, remake ẩn |
| 5 | Quái đang đánh: động tác 1 từ khung 0, đứng yên | `Core/Map/MobSpec.cs:9` `Fight.Action = 1`; `MapView.Attack.cs:126-133` | `kf.b(1)`: `m = 1`, `sqfa.b_(1)`, `g(0)` | 0xf24864, 0x1055fc4 | giả lập (30/11, `kfb1.py`, chưa chạy lại) | ✅ |
| 6 | Chờ 10 tick trước hộp | `Core/Battle/Presentation/BattleFxSpec.cs:84` `ShowAfter = 10`; `BattleTransition.cs:78` | `X = 10` lúc trúng; `sqir.e_` trừ 1 mỗi tick; `X == 0` → `sqla.c().a(t, false)` | 0xf579dc, 0xf1e814…0xf1ecbc, 0xf22224 | r2 (30/11) | ✅ |
| 7 | Hộp có cập nhật ngay trong tick hiện | `BattleTransition.cs:80-84`: tạo rồi `Step()` luôn | `sqaf.j_` đọc `c` (0x75c664) trước khi cập nhật màn `b` (0x75c860); hộp được tạo trong lúc cập nhật màn (`sqir.e_` 0xf22234 → `sqaf.a18` 0x7682fc, gán `c` ở 0x768f60), nên cập nhật lần đầu ở tick sau ([battle-transition](../battle-transition.md#hộp-cập-nhật-từ-tick-sau)) | `sqaf.j_` 0x75b420 | trace JNI 03/12 | ❌ **đã sửa** 03/12 (`BattleTransition`: không `Step()` trong tick tạo hộp) |
| 8 | Bố cục ba hộp | `BattleFxSpec.cs:85-93`; `VsDialogView.cs:28-29`, `:130` | `i3 = (W − 300)/2`, `i4 = (500 − 164)/2 = 168`; `j` (i3 − 40, 168, 300, 100), `k` ((W − 20)/2, 272, 20, 20), `l` (i3 + 40, 296, 300, 100); khung chân dung (`j.a` + 4, `j.b` + 4, 58, 92), (`l.a` + 238, …). W = 1068: `j.a` 344 → 364, `l.a` 424 → 404. W = 984: 302 → 322, 382 → 362 | `sqdm.java:203-215` | jadx | ✅ |
| 9 | Trượt 3 tick | `Core/Battle/Presentation/BattleFx.cs:168-178` (`Slide` 20, bước 8) | `j.a` 344 → 352 → 359 → 364 (bước 8, 7, 5); `o.a`, `p.a` theo | `sqdm.h` 0xa5f680 | giả lập (`h3.py`) | ✅ |
| 10 | Giữ 20 tick, đóng khi có `s2c/22` | `BattleFx.cs:180-187` | `A` giảm từ lần cập nhật thứ 4; `A ≤ 0` và `B` thì gọi `com.f.sqa.q()`, `sqla.c()` để đóng (lần thứ 23 khi `B` bật trước đó). Không có `B`: `A` dừng ở 0, chờ | 0xa5f680 | giả lập (`h3.py`, `h3_noB.py`, `h3_sqa.py`) | ✅ |
| 11 | Hết giờ | `BattleFxSpec.cs:89` 2000; `BattleFx.cs:190-195` | `K = 2000`; giảm mỗi lần cập nhật khi chưa đóng, cả lúc `A = 0` chưa có `B` | `sqdm.java:180`; 0xa5f680 | jadx + giả lập | ✅ (đường dev không có nguồn trận dùng 200 tick, `BattleTransition.cs:85`) |
| 12 | Tấm nền | `Runtime/UI/Specs/BattleViewSpec.cs:65-66` `panel_plain`, lề 20 | NinePatch `com.d.sqk.Y` = `ui/panel_plain`, 20 bốn phía | 0x2426144 | trace (30/11) | ✅ |
| 13 | Hoa văn rồng | `VsDialogView.cs:60-65`; `BattleFxSpec.cs:94-95` | `hdragon` vùng (39, 0, 68, 48); tấm trên lật, góc dưới-phải (`j.a` + 291, `j.b` + 91); tấm dưới góc dưới-trái (`l.a` + 9, `l.b` + 91) | `sqdm.b` 0xa67740, `sqj.a` | giả lập (30/11, `sqja.py`) | ✅ |
| 14 | Hình nhân vật | `VsDialogView.cs:69-84`: khung 168 × 162 × 0,5 = 84 × 81 giữa khung chân dung + 4, hình đứng | bản sao `sqlp.e.g()`, C × D = 84 × 81, `x = khung.a + 29 + 4 − 42`, `y = khung.b + 46 − 40` | 0xa67740, 0x966434 | giả lập (30/11, `draw2.py`) | ✅ |
| 15 | Hình quái | `VsDialogView.cs:86-98`: tấm `sprite + 8`, động tác 0, + `SpriteDrop` 3 | bản sao `kf.d()` tấm bản đồ, `c(0, h)`, vẽ ở (x, y + 3) | 0x10615f8, 0x1053374 | giả lập (30/11) | ✅ |
| 16 | Hướng hai hình | `VsDialogView.cs:41`, `:44` | bấm nút (`z3`): nhân vật `e(2)` quay phải, quái `e(2)` không lật; không: `e(0)`, `e(3)` lật | `sqdm.java:217-223`, `sqkf.e` 0x105b7b4 | jadx | ✅ |
| 17 | Bên nào ở trên | `VsDialogView.cs:30`, `:38` (`target.Button`) | `z3` thì mình ở `j` (trên), không thì đổi chỗ | 0xa67740 | giả lập (30/11) | ✅ |
| 18 | Màu chữ | `BattleViewSpec.cs:67` đen, không viền | `setColor(BLACK)`, không viền | `sqdm.a5` 0xa73ab8 | giả lập (30/11) | ✅ |
| 19 | Chỗ chữ (ô hệ, tên, cấp, dòng 3) | `VsDialogView.cs:101-113`: trên x 66 / 83, dưới mép phải 234 / 217, ô 219; đỉnh 12, +22, +42 | trên: ô `khung.a + 62`, tên `+ 79`, cấp `+ 62`; dưới: ô `khung.a − 19`, tên mép `− 21`, cấp mép `− 4`; `y0 = khung.b + 8` | 0xa73ab8 | giả lập (30/11) | ✅ |
| 20 | Phông | `BattleFxSpec.cs:96` tên 18, cấp 16, `Bu.Body` | tên `sqey.J` regular18, cấp/IQ `sqey.I` regular16 | 0xa73ab8 | giả lập (30/11) | ✅ |
| 21 | Dịch dọc của chữ | `VsDialogView.cs:119` trừ `CharacterLabelSpec.TextRaise` | `com.a.sqd.a` vẽ ở `y − 4` | 0x6cb104 | — | ❓ (không có ảnh máy của hộp) |
| 22 | Ô hệ | `VsDialogView.cs:107-109` `elementsicon` ô `hệ >> 1`, 15 × 15 | `sqds.c(g, x, y, hệ)` → ô `hệ >> 1` | 0xa73ab8 | giả lập (30/11) | ✅ |
| 23 | Cắt tên | `VsDialogView.cs:110` `TextMeasure.Shorten(…, 18, 100)` | `com.f.sqa.a(tên, sqey.c, 100)`: thay 3 ký tự cuối bằng `.` | 0x24f47c0; `sqdm.java:215`, `:228` | jadx + giả lập (30/11) | ✅ thuật toán (bề rộng phông: Còn mở) |
| 24 | Dòng IQ | `BattleFxSpec.cs:99-103` | `< 3` Siêu gà, `< 7` Bờm, `< 10` Ma lanh, `== 11` Tốc chiến, còn lại Tuyệt đỉnh | `sqdm.java:226` | jadx | ✅ |
| 25 | Dòng 3 bên mình | `VsDialogView.cs:42` truyền `null` | vẽ `sqcc.V`; chưa thấy gói nào ghi | 0xa6e884 | 03/12: ba chuỗi "Hào Kiệt/Đại Hiệp/Chiến Vương" chỉ dùng trong `sqpv.a12`, `aa70`, `e11` (trace `captures/evidence-static-rea/sr-hud/jni/pv/`); chưa nối hàm nào với `sqin.f.V` của hộp | ❓ |
| 26 | Lấp lánh giữa | `BattleFx.cs:205-231`; `BattleFxSpec.cs:107-113`; tâm `VsDialogView.cs:47-48` | `crystal_blue` 3 ô 15; 1 hạt ô 0 → 1 → 2, rồi 8 hạt toả 5 mỗi 2 tick, ô 2 → 1 → 0, tắt sau 9 lần; tâm (`k.a` + 10, `k.b` + 10) | `sqeo.a_` 0xbc805c, vẽ 0xbca16c; `sqdm.java:206` | giả lập (30/11, `eo.py`) + jadx | ✅ |
| 27 | Nền tối sau hộp | không có | `sqdm.b` không tô nền; lớp hộp thoại chưa đọc | `sqaf.a12` 0x75e508 | 03/12: trace `sqaf.a12`, `a18`: `a18` dựng `j` (`com.mh.sqaq`, lớp trừu tượng, `a(IIIIII)` với `sqfg.t, u, b, c`) rồi vẽ ở `a12` trước hộp `c`; lớp con của `j` và việc nó có tô tối hay không chưa gỡ | ❓ |
| 28 | Đổi sang bàn cờ | `BattleTransition.cs:87-90`, `:72-76`: trễ 1 tick sau khi hộp đóng | hộp đóng ở tick N, `sqiq.e_` thấy `t = 2` ở tick N + 1 | 0xeabd64, 0xeb0e38 | r2 (30/11) | ✅ |
| 29 | Màn giữa bản đồ và bàn cờ | không có | `sqiq.p == null` tới khi luồng nạp gán `sqmb` | `sqiq.a4` | — | ❓ |
| 30 | Hết giờ: trả bản đồ | `WorldScreen.Attack.cs:45-50`, `MapView.Attack.cs:126-133` | `sqir.v()`: `X = 0`, `sqlp.f(0)`, quái về `b(0)`, `O = false`, hiện HUD | 0xf52b64 | r2 (30/11) | ✅ |
| 31 | Về bản đồ: HUD hiện lại | `WorldScreen.Attack.cs:65` | `sqir.r()` hiện `sqlf.p` | 0xee3530 | r2 (30/11) | ✅ |
| 32 | Về bản đồ: chỗ đứng | `WorldScreen.Attack.cs:66-72`: dựng lại ở chỗ chân trước trận | cảnh mới dựng từ `s2c/11` sau `c2s/11` | `sqmb.v` 0x1313794 | r2 (30/11) | ❓ (cần gói `s2c/11` sau trận) |
| 33 | Về bản đồ: quái | dựng lại từ dữ liệu bản đồ, con vừa đánh còn nguyên | `s2c/43` mới của server | `sqnc.o` 0x153367c | r2 (30/11) | ❓ (cần gói) |
| 34 | Bề rộng stage | `Bu.StageSize` (984 với 722 × 367, 1068 với 2307 × 1080) | `W = 500 × rộng / cao` | `sqfr.e`, `sqfr.f` | jadx | ✅ → **❌** (sửa sau bước 3): nhỏ: game chia nguyên `W = ⌊500·rộng/cao⌋` (`sqo.a6` 0x25b5e28, `mul`/`sdiv` 0x25b9120–0x25b9124), `ExtendViewport.update` (jadx) giữ nguyên vì round(983 × 0,734) = 722; 983 ở 722 × 367. Remake `BattleUi.cs:24` `RoundToInt` → 984 |

## 2. Khung nhân vật góc trên-trái (`com.mh.o.sqv.a1`, x = 6, y = 4)

Giả lập lại trong phiên này (`sqv.py`). Remake: `Runtime/UI/Specs/HudInfoSpec.cs`, `Runtime/UI/Screens/World/Hud/HudInfo.cs`, neo trên-trái
(đúng cho mọi `W`). Ảnh chồng `ov-tl.png` không ghost ngoài dòng tên.

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 35 | `hud_panel` | `HudInfoSpec.cs:13` (76, 24) 178 × 52 | `sqj.a(g, sqh.N, 76, 24, 0)` | 0x1cfd974 | giả lập | ✅ |
| 36 | Rãnh HP | `HudInfoSpec.cs:16` (88, 30) | `sqh.O` ở (88, 30) | 0x1cfd974 | giả lập | ✅ |
| 37 | Thanh trễ và thanh HP | `HudInfoSpec.cs:17-20` (91, 33) 150 × 12, lề 6, 6 | `sqg.b` rồi `sqg.a` ở (91, 33), rộng `squ.g` / `squ.f` | 0x1cfd974 | giả lập | ✅ chỗ (cách thanh trễ chạy: Còn mở) → **❌** (sửa sau bước 3): giả lập `squ.a()` 0x1cfbc54 (và `squ.a(String, …)` 0x1cf75d0): khi HP giảm, thanh trễ `g` giữ bề rộng cũ, đếm `s = 12` lần cập nhật, rồi giảm 3 mỗi lần tới bề rộng thật thì xoá (150 → 75: đứng 12 lần rồi 147, 144, …). Remake `Show` đặt hai thanh bằng nhau ngay |
| 38 | Rãnh và thanh EXP | `HudInfoSpec.cs:21-26` (88, 52) 148 × 14; (91, 55) | `sqg.c` (88, 52, 148, 14); `sqg.d` (91, 55, rộng `squ.h`) | 0x1cfd974 | giả lập | ✅ |
| 39 | Chữ HP / EXP | `HudInfoSpec.cs:29-31` tâm x 166 | `sqv.a(g, sqey.t, chữ, 166, …)` chelthmbd14 | 0x1cfd974 | giả lập + ảnh | ✅ |
| 40 | Chân dung chụp | `HudInfoSpec.cs:34-37`: ô 50 ở (+24,5; −4), vẽ 56 × 56 ở (16, 12), tròn r 27, 4 lớp, lật | `sqr.a` FrameBuffer 50 × 50, 4 lớp không vũ khí, `draw(…, x + 10, y + 8, 56, 56)` | 0x1ce4750, 0x1d03b24 | giả lập (30/11) + ảnh | ✅ |
| 41 | Vòng | `HudInfoSpec.cs:41` (8, 4) 72 × 72 | `sqh.J` ở (x + 2, y) | 0x1cfd974 | giả lập (30/11) + ảnh | ✅ |
| 42 | Huy hiệu cấp | `HudInfoSpec.cs:44-46` tâm (44, 76), chữ 13 | `sqh.M` tâm (x + 38, y + 72), chữ azukibd16 | 0x1cfd974 | giả lập (30/11) + ảnh | ✅ (ảnh chồng khớp) |
| 43 | Tên | `HudInfoSpec.cs:48-49`, `:59` x 92, rộng 158, "..." | x + 86, rộng `sqv.c` 158, cắt "..." | 0x1d05888 | giả lập (30/11) | ✅ x, rộng (dòng y: Còn mở) |
| 44 | Đồ hỏng | `HudInfoSpec.cs:52` (66, 56) 20 × 18 | `sqh.S` ở (x + 60, y + 52) khi `squ.i` | 0x1cfd974 | giả lập (30/11) | ✅ |
| 45 | Ô chân dung thứ hai (người đang chọn) | không có | `sql.a5` gọi `sqv.a(…)` lần hai với `sqj.b.a(false)` và `squ` của `sql.b()` | `com.mh.o.sql.a5` 0x1ccbd8c | trace | ❌ chọn một người chơi khác thì game hiện thêm khung chân dung của người đó; remake không có |
| 46 | Vùng chạm mở Bản thân | `HudInfoSpec.cs:54` (6, 4) 248 × 86 | chưa đọc | — | — | ❓ → **❌** (sửa sau bước 3): giả lập `sql.a(II)` 0x1cccbe8 (`sql.a(IIII)Z` 0x1ccd7cc): tính từ (6, 4), nhận `0 ≤ x ≤ 247`, `0 ≤ y ≤ 99`, trừ phần `x ≥ 80` và `y ≥ 80` (toạ độ stage); remake hình chữ nhật (6, 4) 248 × 86 |
| 85 | Ngôi sao "x2" (hiệu ứng có hạn giờ) | `HudEffectSpec.cs` (88, 78), ô + 32, ảnh `unclassified/200000` 32 × 29, chữ giờ 14 căn trái ở y + 29; `HudEffects.cs`, `HudLogic.EffectTime` | `sqir.b(sql, 88, 78 + squ.e())` vẽ mảng `sqhp`: ảnh mã = số của hiệu ứng (200000), cỡ C/2 × D/2, chữ `sqey.p` neo 8 ở (x, y + 29); giờ "Ns"/"Nm"/"Nh"/"Nd", đổi mỗi 5 tick | `sqir.b` 0xed34a4, `sqhp.a_` 0xe2022c, `sqhp.b(J)` 0xe1dcec, `sqhp.b_` 0xe1bdf4; `squ.e` 0x25e8730 = 0 màn ngang (`sqo.g` sai); lúc trận `sqir.dispose()` 0xeb0e38, về bản đồ `sqir.J` dựng lại | giả lập (03/12) | ✅ (thêm 03/12; 03/12 tối: đóng `squ.e()`, lúc trận, loại khác; server remake gửi Effects rỗng lúc hết giờ; còn mở màu chữ, server gốc lúc hết giờ, ảnh máy: [hud-windows](../hud-windows.md#ngôi-sao-x2-exp)) |

## 3. Cụm góc trên-phải (`com.g.t.sqfq`)

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 47 | Chỗ cả cụm | `HudCluster.cs:25`, mọi phần neo trên-phải (`Edge.TR`) | `a(W, H, g)` đặt `setPosition(W − 300, H − 160)`: (768, 340) y lên ở 1068, (684, 340) ở 984; cỡ 300 × 150 | `sqfq.a17` 0x393bd68 (`setPosition` 0x393d480); gọi từ `sqlf.create` 0x112ad0c | giả lập | ✅ |
| 48 | Nền sau tên map | `HudClusterSpec.cs:8`, `:10` `ui/x1/dim_overlay` (W − 150, 22) 150 × 28 | NinePatch `sqk.aA` = `ui/dim_overlay.png` lề 4 bốn phía, vẽ (918, 450, 150, 28) y lên = (W − 150, 22) | vẽ 0x39248e0; nạp 0x2434888 | giả lập + trace | ✅ → **❌** (sửa sau bước 3): nhỏ: `sqk.aA` là NinePatch lề 4 bốn phía; remake `Hu.Img` kéo giãn cả ảnh (`HudCluster.cs:27`) |
| 49 | Tên map | `HudClusterSpec.cs:21-22` regular16,5 trắng, hộp (912, 24, 160, 22), tràn ra ngoài, không cắt | `sqd.a(batch, tên, 142, 922, 464, 1, "...")`: rộng 142 từ x = W − 146, căn giữa, **cắt "..."** | 0x39248e0 | giả lập (+ log Frida c1-hud) | ❌ tên map dài tràn ra khỏi khung; game cắt bằng "..." |
| 50 | Ô Khu | `HudClusterSpec.cs:27-29` (919,5; 53) 148 × 25, hai nửa `quest-tab-active` lật | `sqh.bn` 9 mảnh (20, 20, 9, 0) vẽ (918, 435, 150, 13) hai lần, lần hai lật quanh y 435 → (W − 150, 52) **150 × 26** | `sqfq.a11` 0x3930da4 | giả lập | ❌ ô Khu hẹp hơn 2 và thấp hơn 1 đơn vị (khó thấy) |
| 51 | Chữ "Khu N" | `HudClusterSpec.cs:30-31` chelthm 14 viền, tâm x 985 | chelthmbd14 trắng, tâm x 986, đỉnh y 443 y lên | 0x3930da4 | ảnh (+ log Frida c1-hud) | ✅ → **❌** (sửa sau bước 3): nhỏ: tâm chữ x 986 (W − 82); remake hộp chữ tâm 985 (W − 83) |
| 52 | Mũi tên ô Khu | `HudClusterSpec.cs:32-33` `menu-tamgiac2` 14 × 9,5 | chưa đọc lệnh vẽ | — | ảnh | ✅ ảnh chồng khớp → **❌** (sửa sau bước 3): nhỏ: `sqfq.a11` vẽ `sqh.A` (`menu-tamgiac2`) cỡ **14 × 10** (`x7 = 0xe`, `[sp+0x40] = 10` trước lời gọi 0x3935180); remake 14 × 9,5. Chỗ (W − 26, 62) theo Codex, chưa tự kiểm |
| 53 | Bốn nút tròn: chỗ | `HudClusterSpec.cs:16-17` x 718 / 768 / 818 / 868, y 14, 44 | `layout`: nút phải nhất `x.x − Y − X`, mỗi nút trước lùi `X + Y`; `a17`: `X = 44`, `Y = 6` khi `R = false` (bước 50) → W − 350 / −300 / −250 / −200, đỉnh 14 | `layout` 0x39198f0 (đọc `Y` 0x391bbf0), `a17` 0x393c8b4 | giả lập + ảnh | ✅ (nhánh `R = true` cho bước 54: Còn mở) |
| 54 | Bốn nút tròn: ảnh | `HudClusterSpec.cs:15` `btn_mail`, `btn_topup`, `iconmenu`, `btn_map` | thư `sqh.aJ` btn_mail / `ao` i-mail-2; nạp `aK` btn_topup (khi `S`); menu `aH` iconmenu; bản đồ `aL` btn_map / `an` i-map | `draw` 0x39248e0 | giả lập | ✅ (khi nào dùng `i-mail-2`, `i-map`: Còn mở) |
| 55 | Chấm đỏ thư | `HudClusterSpec.cs:18` (746,5; 12,5) 12 | chưa đọc | — | ảnh | ❓ → ❌ (sửa sau bước 3): `ui/badge_dot_red` (W − 318, 12) 14 × 14 (`sqfq.a12` 0x393544c) |
| 56 | Nền hàng sự kiện | `HudClusterSpec.cs:42` (790, 83) 278 × 63 | `G` = (20, 14, 280, 64) trong cụm → vẽ (788, 354, 280, 64) y lên = (W − 280, 82) **280 × 64** | `layout` 0x39198f0, `draw` 0x39248e0 | giả lập | ❌ nền mờ lệch 1–2 đơn vị (khó thấy) |
| 57 | Năm icon sự kiện | `HudClusterSpec.cs:44-46` x 1014 − 54k, y 88, 44 | `O[i]` = (30 + 54i, 28, 44, 44) → x W − 270 + 54i, đỉnh 88 | `layout` 0x39198f0 | giả lập + ảnh | ✅ → **❌** (sửa sau bước 3): có điều kiện: giả lập `sqfq.d1` 0x3916848: cờ `P` bật → mảng 5 ô [J, K, L, M, N], tắt → 4 ô [J, K, L, M] (bỏ ô thứ năm); remake luôn 5 icon |
| 58 | Nhãn icon | `HudClusterSpec.cs:47-49`, `HudCluster.cs:62-65` chelthm 12, bóng, tâm x + 22 | `sqd.a(nhãn, x + 22, icon + 4 y lên, căn giữa)` chelthmsd12 | `draw` 0x39248e0 | giả lập + ảnh | ✅ |
| 59 | Mũi tên thu hàng | `HudClusterSpec.cs:43` (762,25; 82,25) 26 × 40, lật | `sqj.a(g, sqh.z, lật, 788, 418, 0)` y lên: `menu-tamgiac` lật, mép phải 788, đỉnh 82 | `draw` 0x39248e0 | giả lập + ảnh | ✅ |
| 60 | Thu hàng: khoảng và thời gian | `HudClusterSpec.cs:41` 280; `HudStageSpec.cs:8` 0,25 s | `k()` = 280 khi `sqfd.c()` = 0, 0 khi = 1; `new sqfd(0.25f, …)` | `k` 0x393f728; `sqfq.java` | giả lập + jadx | ✅ (đường cong của `sqfd`: Còn mở) → **❌** (sửa sau bước 3): giả lập `sqfd.c()` 0x38eafb8: `c = 1 − (1 − q)²` (q 0,25 → 0,4375; 0,5 → 0,75); hàng dời `G.width·(1 − c)` → chậm dần. Remake `Vector2.Lerp` tuyến tính |
| 61 | Chấm đỏ Phúc lợi | `HudClusterSpec.cs:51` | chưa đọc | — | ảnh | ❓ → **❌** (sửa sau bước 3): `sqfq.draw`: nếu `com.g.g.sqe.a()` (0x392cd90) thì `sqfq.a12(batch, K, x, y)` (0x392d09c) với `K` = ô Phúc lợi; `a12` vẽ `ui/badge_dot_red` ở (K.x + K.w − 12, K.y + K.h − 12) y lên, 14 × 14 → x icon + 32, đỉnh icon − 2. Remake 12 × 12 ở y 86,7 |
| 62 | Vùng chạm các nút | ảnh của từng nút | `sqfq.hit` kiểm `contains` trên các `Rectangle` `G` (0x393ad70), mũi tên thu hàng `l()` (0x393b0c8), `D`, `z` và `E` (khi `S`); `l()` = `sqfq.l21` 0x393fefc: `I.set(H).setX(H.x + k())`, tức hình chữ nhật mũi tên `H` (vẽ ảnh `sqh.z` `menu-tamgiac` ở `H` trong `draw` 0x392a5c4) dời theo độ trượt hàng `k()`; `sqfr.touchDown` chia việc bằng `contains` trên cùng các hình chữ nhật bố cục: vùng chạm = chỗ vẽ | 0x390d584, 0x3939c70 | trace JNI 03/12 | ✅ (03/12; trước: ❓) |

## 4. Bảng nhiệm vụ (`com.g.t.sqeb`)

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 63 | Chỗ | `HudQuestSpec.cs:8-9` gốc (0, 150) 290 × 140, thân bắt đầu y 179 | `setSize(260 (240 khi sqo.g), 106)`, `setPosition(0, H − 285)` → đỉnh y 179; neo trên-trái | `sqeb.java:110-111` | jadx | ✅ chỗ (rộng 290 so với 260 chỉ là hộp, không vẽ) → **❌** (sửa sau bước 3): `sqeb.l` 0x3879e04 tạo `Image` NinePatch `sqk.aA` (`ui/dim_overlay`) ở (rộng mũi tên 26, 0) cỡ (260 − 26) × 106 → nền tối **(26, 179, 234, 106)**; ảnh máy `00-map.png` tối hơn rõ bên trong khung (điểm ảnh x 630–650, y 400–610) so với bên ngoài. Remake không có nền (`HudQuest.cs`) |
| 64 | Tab Chính / Phụ | `HudQuestSpec.cs:12-16` x 30 / 112, y 157, 72 × 22 | nhóm tab `sqeg` (0, 157) 260 × 22; chỗ từng tab chưa đọc | log Frida t-menu | ảnh | ✅ (ảnh chồng lệch ≤ 1) |
| 65 | Chữ nhiệm vụ | `HudQuestSpec.cs:18-21`, `HudQuest.cs:33-35` | tên chelthm16 ffd700, mục tiêu chelthm14 00ff00, "Ấn để tìm đường" chelthm14 d1d1d1 | log Frida t-menu | ảnh | ✅ → **❌** (sửa sau bước 3): `sqeb.k` 0x38751d8: khi đang tìm đường (`x`) đặt chữ "Đang tìm đường..." màu GOLD, không thì "Ấn để tìm đường" màu xám `v`; remake luôn "Ấn để tìm đường" (`HudQuest.cs:35`) |
| 66 | Mũi tên thu | `HudQuestSpec.cs:24-25` (0,2; 178,7) 26 × 40 | Image (0, 179) 26 × 40 | log Frida t-menu | ảnh | ✅ → **❌** (sửa sau bước 3): nhỏ: game (0, 179); remake (0,2; 178,7) (`HudQuestSpec.cs:24-25`) |
| 67 | Vùng chạm tìm đường | `HudQuestSpec.cs:22` (26, 179) 234 × 77, cả hai tab | `sqec.clicked` 0x3849db4 chỉ tìm đường khi tab `s == 0` (Chính; `sqeb.a18` 0x3887148 đọc `s`, id tab từ `sqdz` clinit 0x38455d4: 0 Chính, 1 Phụ) và chỗ chạm không thuộc nhóm tab `sqeg`, rồi `sqeb.b19` 0x3887404 → `j()`. Bộ nghe gắn vào nhóm `k` (0, 0, 260, 106, cả `sqeb`; thân `sqee` là con của `k` ở (26, 0, 234, 106)). Bộ nghe `sqef` chỉ bắt ô nhỏ (`sqee.a3` 0x384f50c, x ≈ 200, y 6–34) | `sqec.clicked` 0x3849db4, `sqeb.b19` 0x3887404 | trace JNI + giả lập 03/12 | ❌ **đã sửa** 03/12 (`HudQuestSpec.Tap` = (0, 29, 260, 106) như nhóm `k` của `sqec`, gồm dải dưới mũi tên; `ToggleEdge` x 26–40 vừa thu bảng vừa tìm đường như `sqed.touchDown` 0x384b244; `HudQuest` bỏ qua khi tab Phụ; [hud-windows](../hud-windows.md#chạm-bảng-nhiệm-vụ)) |
| 68 | Thu bảng: khoảng | `HudQuestSpec.cs:10` 290 | `sqfd(0.25f, …)`; khoảng chưa đọc | `sqeb.act` 0x386cf5c | — | ❓ → **❌** (sửa sau bước 3): giả lập `sqeb.act` 0x386cf5c: nhóm thân dời `x = −(1 − c)·(260 + squ.b())` (c = 0 → −260 khi lề trái 0), `c` của `sqfd` chậm dần như #60; remake dời 290, tuyến tính (`HudQuestSpec.cs:10`) |

## 5. Nút điều khiển (`com.g.t.sqag`, joystick `com.g.t.sqct`)

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 69 | Nút chém | `HudControlsSpec.cs:34-35` `a04` / `a09` (863, 380) 100, neo dưới-phải | `btn-analog-4` = `sqh.ba` a04 / `bb` a09; `setPosition(W − 205, 20)` y lên: 863 ở 1068, 779 ở 984 | `sqag.a5` 0x36a468c; skin 0x2664500 | giả lập + trace + ảnh | ✅ |
| 70 | Nút đổi mục tiêu | `HudControlsSpec.cs:32-33` `a10` / `a11` (968, 336) 44 | `btn-analog-10` = `aR` a10 / `aS` a11; (W − 100, 120) | 0x36a468c; skin 0x2664bdc | giả lập + trace + ảnh | ✅ |
| 71 | Nút nhảy | `HudControlsSpec.cs:30-31` `btn_jump` / `btn_jump_down` (862, 299) 72 | `btn-analog-jump` = `eB` / `eC`; (W − 206, 129) | 0x36a468c; skin 0x26652b8 | giả lập + trace + ảnh | ✅ |
| 72 | Joystick: tâm vẽ | `HudControlsSpec.cs:11` muốn (198,5; 378), nhưng `HudControls.cs:27-30` đặt lại `anchoredPosition = 0` với neo giữa, nên vòng nằm giữa vùng chạm: **(224,5; 375)** | `sqag.a5` gọi `sqct.a(449, 250, W, H, 199, 122)`; `draw` vẽ vòng ở (`q − v/2`, `r − v/2`, 175, 175) → tâm **(199, 378)**, neo trái | 0x36a468c, `sqct.draw` 0x37bd5e0 | giả lập + ảnh (`stick.png`) | ❌ vòng joystick lệch sang phải 25 và lên 3 đơn vị so với game |
| 73 | Joystick: ảnh, cỡ | `HudControlsSpec.cs:13` `ui/x1/joystick_ring`, `joystick_knob`, 175 | `sqk.Q` = `ui/joystick_ring.png`, `sqk.R` = `ui/joystick_knob.png`; `v` = 175 | 0x2424cac, 0x2424f44; `sqct.java:82` | trace + giả lập | ✅ |
| 74 | Joystick: núm đi xa nhất | `HudControlsSpec.cs:14` 40 | `a(175)`: `s = 0,3·v` = **52,5**, `t = v/2`, `u = 0,06·v` = 10,5; `a(dx, dy)` kẹp `(y, z)` vào vòng bán kính `s` | `sqct.a3` 0x37b67c0, `a12` 0x37b8ff8 (`fdiv` 0x37b9434) | giả lập + r2 | ❌ núm chỉ đi được 40, game cho 52,5 |
| 75 | Joystick: vùng chạm | `HudControlsSpec.cs:12` 449 × 250 cố định, góc dưới-trái | `sqct.b(W)` = W/2 − 85 (449 ở 1068, **407 ở 984**), `sqct.c(H)` = H/2 = 250 | 0x37b82fc, 0x37b8564 | giả lập | ❌ màn hẹp: vùng chạm rộng hơn game (42 đơn vị ở 984) |
| 76 | 4 nút hướng | `HudControlsSpec.cs:20-27` tâm (199, 378), (132,6; 444,5), (264,6; 444,5), (199, 444,5), 56; `a00`–`a03` / `a05`–`a08` | `sqag.a(II)` = (105 + 66c, 20 + 66r, 56, 56) y lên, `setBounds` thẳng; `btn-analog-0..3` = `bc`/`bg`, `bd`/`bh`, `be`/`bi`, `bf`/`bj` | 0x36afb44, 0x36b034c; skin 0x2662990… | giả lập + trace + ảnh (`12-4buttons.png`) | ✅ theo ảnh (số của `a(II)` thấp hơn ảnh 8: Còn mở) → **❌** (sửa sau bước 3): nhỏ: tâm game (133, 378), (265, 444), (199, 444) từ `(105 + 66c, 20 + 66r)` + 8; remake (132,6; 444,5), (264,6; 444,5), (199; 444,5) |
| 77 | Hai ô chéo ở chế độ 4 nút | không có | `b(true, −3)` ô (105, 358) 66 × 66, `b(false, −4)` ô (227, 358) 66 × 66, bộ nghe `sqaq(−3/−4)` | `sqag.b12` 0x36b0df0 | giả lập | ❌ chạm vào khoảng giữa nút lên và nút trái/phải không làm gì; game có ô riêng (phím −3/−4) |
| 78 | Nút chat | `HudChatSpec.cs:32-33` `iconchat` (304,6; 438) 44, neo dưới-trái | `sqci` 44 × 44, ở (305, 18) y lên trên máy; công thức theo bề rộng chưa ra (đọc `getSafeInsetLeft/Right`, `Graphics.getWidth`) | `sqci.a2` 0x37785bc; log Frida t-menu | ảnh | ✅ ở 1068 (984: Còn mở) → ❌ nhỏ (sửa sau bước 3): x = 305 cố định (không theo W), remake 304,6 |
| 79 | Dòng FPS | `WorldHudSpec.cs:11-13` chữ 14 đậm viền, (11, 472), neo dưới-trái | `sqdo` Label `setPosition(10, 10)` y lên, chelthmbd14 trắng, căn trái | `sqdo.java:33`; log Frida t-menu | jadx + ảnh | ✅ |
| 80 | Dòng 18+ | `WorldHudSpec.cs:8-9` `ui/x1/age_banner` (255, 0) 246 × 48 | chưa tìm lớp vẽ | — | ảnh | ✅ ở 1068 (lớp và chỗ theo bề rộng: Còn mở) → ❌ nhỏ (sửa sau bước 3): x = 254 cố định, remake 255 |

## 6. Thẻ mục tiêu và dấu chọn

| # | Phần tử | Remake (file:line, giá trị) | Binary (giá trị) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 81 | Chữ thẻ mục tiêu | `WorldHudSpec.cs:15-16`, `WorldHud.cs:106-121` vàng 14, bóng, (22, 132) | chữ `sqlp.L` ("tên lvN"), chelthmsd14 ffd700 ở (22, 132), neo 8 | `sqlp.j` 0x1279d7c; `com.a.sqd` a11 0x6ca8fc (log Frida `atk1/combo1.out`) | ảnh (`atk1/s0.png`: chữ bắt đầu x ≈ 22, tâm y ≈ 142) | ✅ |
| 82 | Dấu trước chữ thẻ | không có | ảnh máy có tam giác đỏ (giống `iconfocus`) ở x ≈ 3–19 trước chữ | `atk1/s0.png` | ảnh | ❌ thẻ mục tiêu thiếu dấu tam giác đỏ |
| 83 | Nền tối của thẻ | không có | ảnh máy có dải tối sau chữ; lệnh vẽ chưa tìm | — | ảnh | ❓ → ❌ (sửa sau bước 3): NinePatch `ui/dim_overlay` (`sqk.aA`) trong `sqir.a(sql,II)` 0xed3e9c |
| 84 | Dấu chọn trên quái | `Runtime/UI/Specs/AttackViewSpec.cs:10-11` 32,5 × 23,5, cách nhãn 9 | `iconfocus` (`sqh.q`, ảnh 18 × 13) vẽ trên nhãn con `sqlp.I`; lệnh vẽ chưa giả lập | `sqkf.a_` 0x104e4a0; `sqj.e2` 0x1e060dc, `sqh.a(Z, …)` 0x1d643c4 | trace JNI 03/12 | ✅ (03/12; trước: ❓): cỡ `d × e` do `sqj.e2` dựng bằng `sqh.a(Z, …, logic)` (Z ? cỡ đo : cỡ logic), bậc 2 ra 32 × 23 = `AttackViewSpec.FocusSize`; neo giữa-đáy ở B + J − 15 (`FocusLift` 15, [01-map #83](01-map.md)); không nhún riêng |

## Tổng

84 dòng: **57 ✅**, **10 ❌**, **17 ❓**.
- ✅: 1, 5, 6, 8–20, 22–24, 26, 28, 30, 31, 34–44, 47, 48, 51–54, 57–60, 63–66, 69–71, 73, 76, 78–81.
- ❌: 2, 45, 49, 50, 56, 72, 74, 75, 77, 82.
- ❓: 3, 4, 7, 21, 25, 27, 29, 32, 33, 46, 55, 61, 62, 67, 68, 83, 84.

Nhiều dòng ✅ có phần phụ còn mở (ghi trong ô "Khớp?" và bảng dưới): 23, 37, 43, 53, 54, 60, 76, 78, 80.

### ❌ theo mức thấy rõ

1. **#72 Vòng joystick lệch 25 đơn vị sang phải** (tâm 224,5; 375 thay vì 199; 378). Thấy ngay trên màn bản đồ. Nguyên nhân trong
   `HudControls.cs:27-30`: neo giữa và `anchoredPosition = 0` ghi đè chỗ đặt ở dòng 25.
2. **#74 Núm joystick đi 40 thay vì 52,5** (`s = 0,3 × 175`). Thấy khi kéo.
3. **#82 Thẻ mục tiêu thiếu tam giác đỏ** trước chữ "tên lvN".
4. **#45 Thiếu khung chân dung thứ hai** của người đang chọn (`sqj.b`).
5. **#2 Dòng FPS biến mất trong lúc hộp đối đầu**; game chỉ ẩn `sqlf.p`, FPS nằm ngoài.
6. **#49 Tên map dài không bị cắt "..."** (game: rộng 142).
7. **#77 Không có hai ô chéo** ở chế độ 4 nút.
8. **#75 Vùng chạm joystick cố định 449**; game W/2 − 85 (407 ở 984).
9. **#50 Ô Khu 148 × 25 ở (919,5; 53)**; game 150 × 26 ở (W − 150, 52).
10. **#56 Nền hàng sự kiện (790, 83, 278, 63)**; game (W − 280, 82, 280, 64).

## Còn mở

| # | Việc | Đã thử | Cách tiếp |
|---|---|---|---|
| 3 | Khung nhân vật góc trên-trái có còn trong lúc chờ không | `sqir.a2` gọi `sqir.U.a(g)` ở 0xed87a0, không đọc `sqlf.p`; có đọc cờ tĩnh `a` ở 0xed8720 (cùng kiểu với đoạn bắt lỗi 0xed7898) | xác định lớp của cờ `a` (bảng `cfields` quanh 0xed8700); giả lập `sqir.a2` với `O = true` |
| 4 | Dòng 18+ và thẻ mục tiêu trong lúc chờ | chưa tìm lớp vẽ dòng 18+ | `strref.py str "180 phút"`; thẻ mục tiêu: tìm nơi gọi `sqd` a11 0x6ca8fc với `sqlp.L` |
| 7 | ~~Hộp có cập nhật ngay trong tick hiện~~ ❌ đã sửa 03/12 | `sqaf.j_` 0x75c664 / 0x75c860 | — |
| 21 | Dịch dọc chữ hộp VS | `sqd.a` vẽ ở `y − 4` | cần ảnh máy của hộp, hoặc giả lập `com.a.sqd.a` với phông thật |
| 23 | Bề rộng phông khi cắt tên | thuật toán đã đọc | 03/12: `sqey.c` là phông bitmap `sqbi` (`font_black.png`), bề rộng `sqdh.a4` 0xa53944; giả lập `sqbi.b3` 0x7d73a0 (118 KB) để lấy bảng |
| 25 | Dòng 3 bên mình `sqcc.V` | chưa thấy gói nào ghi; 03/12 chuỗi danh hiệu ở `sqpv.a12`, `aa70`, `e11` | gỡ ba hàm đó, tìm `SetObjectField V` của `sqcc` |
| 27, 29 | Nền tối sau hộp; màn khi `sqiq.p == null` | `sqdm.b` không tô nền | 03/12: `a12` vẽ `j` (`com.mh.sqaq` trừu tượng, dựng ở `a18`) trước hộp; cần lớp con của `j`. Hoặc ảnh máy (measure-todo GD1) |
| 32, 33 | Chỗ đứng và quái sau trận | luồng `c2s/11` → `s2c/11`, `s2c/43` đã đọc | chuyển [measure-todo](../measure-todo.md) BD5 (03/12) |
| 37 | Thanh trễ HP | — | `squ.a()` 0x1cfbc54 |
| 43 | Dòng y của tên | — | 03/12: `sqv.a6` = `ascent + (yoffset + height/2)·scaleY` của glyph '0'; còn tính số liệu glyph của phông |
| 46, 62, 67 | Vùng chạm khung nhân vật, nút cụm phải, bảng nhiệm vụ (03/12: #62 ✅, #67 ❌ đã sửa) | — | giả lập `sqfq.hit` 0x3939c70, `sqfr.touchDown` 0x390d584, bộ nghe của `sqeb` |
| 53 | Nhánh `R = true` (`R = !sqo.d()`) cho bước 54, nút phải nhất ở W − 204 | ảnh máy 29/11 và 30/11 đều bước 50 (nhánh `R = false`) | đọc `sqo.d()` để biết điều kiện |
| 54 | Khi nào dùng `i-mail-2`, `i-map` | `draw` chọn giữa hai ảnh | giả lập `draw` với các cờ khác |
| 55, 61 | Chấm đỏ thư và Phúc lợi | — | tìm lệnh vẽ `badge` trong `sqfq.draw` (giả lập thêm trạng thái có thư) |
| 60, 68 | Đường cong `sqfd`, khoảng thu bảng nhiệm vụ | — | giả lập `sqfd.c` 0x38eafb8 theo thời gian; `sqeb.act` 0x386cf5c |
| 76 | 4 nút: `a(II)` cho đỉnh nút lên ở y 358 (tâm 386), ảnh máy tâm 378 | `sqag.a5` đặt `P = 8`, và joystick dùng `r = 122` (= 114 + 8); chưa thấy `P` được cộng vào 4 nút | giả lập `sqag.a7` 0x36ada54 (đổi chế độ) và `sqag.layout` |
| 74 | Vùng chết của joystick | `u = 0,06·v` = 10,5 có thể là vùng chết (remake 0,15 × bán kính) | đọc `sqcu.touchDragged` 0x37b07ec; joystick có chạy theo ngón tay không (`sqcu.touchDown` 0x37acbe8) |
| 78, 80 | Nút chat và dòng 18+ ở màn 984 | `sqci.a2` đọc `getSafeInset*`, `Graphics.getWidth` | giả lập `sqci.a2` với `Gdx.graphics` giả đủ trường |
| 83, 84 | Nền thẻ mục tiêu; `iconfocus` trên quái (cỡ, cách nhãn, nhịp nhún) (03/12: #84 ✅) | `sqh.q` 18 × 13 | giả lập `sqkf.a_` 0x104e4a0 với `sqlp.I` = con đó |

## Cần quay video / điện thoại

- Hộp đối đầu trên máy (ảnh từng khung): dịch dọc chữ (#21), nền tối (#27), khung nhân vật / 18+ / thẻ mục tiêu có còn không (#3, #4),
  có cập nhật ngay tick hiện không (#7), màn giữa bản đồ và bàn cờ (#29).
- Sau một trận: gói `s2c/11` và `s2c/43` và ảnh bản đồ ngay khi về (#32, #33).
- Chọn một người chơi khác: khung chân dung thứ hai (#45).
- Kéo joystick hết cỡ (đo núm 52,5) và chạm ô chéo ở chế độ 4 nút (#74, #77).
- HUD trên một máy có tỉ lệ khác (stage ≈ 984): nút chat, dòng 18+ (#78, #80).
- Có thư mới, có quà Phúc lợi: chấm đỏ (#55, #61).

## Đối chiếu Codex (bước 3)

Ngày 01/12. Codex chạy lại được sau sự cố `503 Usage storage is busy` đêm 30/11.

- **Đề bài mù** (scratchpad `codex-blind/gen.py`, `head.md`, `prompt02-*.md`): mỗi dòng chỉ có #, tên phần tử viết lại trung tính và remake
  file:line; không có giá trị binary, địa chỉ hay kết luận; các dòng ❓ được nêu là câu hỏi mở, không kèm kết quả dở. Đề dặn Codex: tài liệu
  `docs/app` có thể sai, không dùng bộ giả lập (chết trong sandbox), dùng r2, `trace.sh`/`jtrace.py`, `strref.py`, `native.py`, jadx và ảnh
  `captures/ui1-2026-11-29/00-map.png`, `12-4buttons.png`, `captures/atk1-2026-11-30/s0.png` để đối chiếu.
- **Lô**: `a-transition-vs` (#1–34), `b-portrait-zone-events` (#35–46, 48–52, 56–61), `c-cluster-quest-chat` (#47, 53–55, 62–68, 78–80),
  `d-controls-target` (#69–77, 81–84). Lô `a` lần đầu chỉ chạy 6 phút và để ❓ 25/34 dòng, nên chạy lại thành hai lô sâu hơn (`a1-transition`
  #1–17, `a2-vs-text-return` #18–34, đề thêm đoạn "EFFORT"); cột Codex của #1–34 lấy từ lần chạy lại.
- **Chạy**: `codex exec -m gpt-6.1-terra -c model_reasoning_effort=xhigh -s workspace-write -C <scratchpad/codexws/lô>` (thư mục làm việc
  là bản nháp trong scratchpad, `TMPDIR` cũng ở đó; repo chỉ được đọc), tối đa 2 lô cùng lúc, `codex-blind/run1.sh` tự lùi và chạy lại khi
  gặp 503 (lần này không gặp). Kết quả: scratchpad `codex-blind/02-<lô>.md`.
- **Phân xử**: mọi dòng hai bên khác nhau đều được tự kiểm bằng giả lập (bộ giả lập `.claude/skills/mock-ui/scripts/jni/emu/` thêm lớp
  `settle/E.py`: giả `bastore`/`baload`, `Math.*`, `StringBuilder`), r2, `trace.sh` và ảnh máy. Kịch bản ở scratchpad `settle/` (`squ.py`,
  `sqlhit.py`, `fd.py`, `fqd1b.py`, `ebact.py`, `ct.py`, `sqla.py`), ghi chép `settle/notes.txt`.
- Codex đánh ❌ một số dòng chỉ vì nhánh chơi dọc (`sqo.g`), lề an toàn khác 0, hay vì Unity vẽ TTF thay phông bitmap; các dòng đó giữ kết
  luận và ghi lý do ở cột Phân xử.

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| 1 | ✅ | ✅ | ✅: đồng ý |
| 2 | ❌ | ❌ | ❌: đồng ý ❌ |
| 3 | ❌ | ❌ | ❌: đồng ý ❌ |
| 4 | ❌ | ❌ | ❌: đồng ý ❌ (Codex: thẻ mục tiêu chắc chắn; dòng 18+ còn một đường vẽ khác qua `sqla.b`, khởi false; đường trong `sqir.a(sql,II)` theo `sqfe.b` đã giả lập ở đợt trước) |
| 5 | ✅ | ✅ | ✅: đồng ý |
| 6 | ✅ | ✅ | ✅: đồng ý |
| 7 | ❓ | ❌ | ❓: giữ ❓: Codex ❌ (`sqaf.j_` chụp hộp thoại trước khi cập nhật màn, nên hộp mới cập nhật lần đầu ở tick sau); giả lập `sqaf.j_` chưa đi tới nhánh cập nhật màn, chưa xác nhận |
| 8 | ✅ | ❌ | ✅: giữ ✅ (số bố cục); Codex ❌ chỉ vì hệ quả của #7 (khung chân dung trước lần cập nhật đầu) |
| 9 | ✅ | ✅ | ✅: đồng ý |
| 10 | ✅ | ✅ | ✅: đồng ý |
| 11 | ✅ | ❌ | ✅: giữ ✅: 200 tick chỉ là đường dev khi `BattleData.Source == null` (không có server); đường thật 2000 khớp |
| 12 | ✅ | ✅ | ✅: đồng ý |
| 13 | ✅ | ✅ | ✅: đồng ý |
| 14 | ✅ | ❓ | ✅: giữ ✅ (giả lập 30/11 `draw2.py`: 84 × 81); Codex ❓ vì chưa lần ra `C, D` |
| 15 | ✅ | ❌ | ✅: giữ ✅ (tấm, động tác, chỗ); Codex ❌ chỉ vì hệ quả của #7 |
| 16 | ✅ | ✅ | ✅: đồng ý |
| 17 | ✅ | ✅ | ✅: đồng ý |
| 18 | ✅ | ✅ | ✅: đồng ý |
| 19 | ✅ | ❓ | ✅: giữ ✅ (giả lập 30/11 với phông thật); Codex ❓ vì cao dòng phông |
| 20 | ✅ | ✅ | ✅: đồng ý |
| 21 | ❓ | ❌ | ❓: giữ ❓: Codex ❌ vì `com.a.sqd.a` trừ 4 còn remake trừ −0,5, nhưng hai hệ vẽ chữ khác gốc, chính Codex ghi chưa chứng minh lệch thấy được; cần ảnh máy của hộp |
| 22 | ✅ | ✅ | ✅: đồng ý |
| 23 | ✅ | ❓ | ✅: giữ ✅ (thuật toán cắt); bề rộng phông vẫn mở ở cả hai bên |
| 24 | ✅ | ✅ | ✅: đồng ý |
| 25 | ❓ | ❓ | ❓: cả hai ❓; Codex thêm: bộ đọc `sqpv` gán "Hào Kiệt" (cấp ≤ 100), "Đại Hiệp" (101–200), "Chiến Vương" (≥ 201) khi `V` null (chuỗi có trong bảng `sqpv`, `strref`), chưa chứng minh bản ghi đó là `sqin.f` của hộp |
| 26 | ✅ | ✅ | ✅: đồng ý |
| 27 | ❓ | ❓ | ❓: cả hai ❓ |
| 28 | ✅ | ✅ | ✅: đồng ý |
| 29 | ❓ | ❓ | ❓: cả hai ❓ |
| 30 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ vì (a) đường dev 200 tick (như #11) và (b) game gọi `sqlp.f(0)` cho người chơi; remake không đặt người chơi vào trạng thái nào lúc chờ nên không có gì để trả, nhưng `sqlp.f` (50 KB) chưa giả lập |
| 31 | ✅ | ✅ | ✅: đồng ý |
| 32 | ❓ | ❓ | ❓: cả hai ❓ |
| 33 | ❓ | ❓ | ❓: cả hai ❓ |
| 34 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: game chia nguyên `W = ⌊500·rộng/cao⌋` (`sqo.a6` 0x25b5e28, `mul`/`sdiv` 0x25b9120–0x25b9124), `ExtendViewport.update` (jadx) giữ nguyên vì round(983 × 0,734) = 722; 983 ở 722 × 367. Remake `BattleUi.cs:24` `RoundToInt` → 984 |
| 35 | ✅ | ✅ | ✅: đồng ý |
| 36 | ✅ | ✅ | ✅: đồng ý |
| 37 | ✅ | ❌ | **❌** (sửa sau bước 3). giả lập `squ.a()` 0x1cfbc54 (và `squ.a(String, …)` 0x1cf75d0): khi HP giảm, thanh trễ `g` giữ bề rộng cũ, đếm `s = 12` lần cập nhật, rồi giảm 3 mỗi lần tới bề rộng thật thì xoá (150 → 75: đứng 12 lần rồi 147, 144, …). Remake `Show` đặt hai thanh bằng nhau ngay |
| 38 | ✅ | ✅ | ✅: đồng ý |
| 39 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ vì remake dùng TTF cỡ 14,2 thay phông bitmap chelthmbd14; đó là cỡ hiệu chỉnh cho khớp ảnh chồng, không phải lệch giá trị |
| 40 | ✅ | ❌ | ✅: giữ ✅ (nhánh thường); Codex nêu nhánh `G = 3` chụp lệch (+26,5; −7) và mặt nạ khung đệm, chưa tự kiểm được: đưa vào Còn mở |
| 41 | ✅ | ✅ | ✅: đồng ý |
| 42 | ✅ | ❌ | ✅: giữ ✅: như #39 (azukibd16 ↔ TTF cỡ 13, ảnh chồng khớp) |
| 43 | ✅ | ❓ | ✅: giữ ✅ (x, rộng, "..."); dòng y vẫn mở ở cả hai bên |
| 44 | ✅ | ✅ | ✅: đồng ý |
| 45 | ❌ | ❌ | ❌: đồng ý ❌ |
| 46 | ❓ | ❌ | **❌** (sửa sau bước 3). giả lập `sql.a(II)` 0x1cccbe8 (`sql.a(IIII)Z` 0x1ccd7cc): tính từ (6, 4), nhận `0 ≤ x ≤ 247`, `0 ≤ y ≤ 99`, trừ phần `x ≥ 80` và `y ≥ 80` (toạ độ stage); remake hình chữ nhật (6, 4) 248 × 86 |
| 47 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ chỉ khi có lề trên khác 0 (`squ.e()`/`squ.c()`); màn ngang lề trên 0 |
| 48 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: `sqk.aA` là NinePatch lề 4 bốn phía; remake `Hu.Img` kéo giãn cả ảnh (`HudCluster.cs:27`) |
| 49 | ❌ | ❌ | ❌: đồng ý ❌ |
| 50 | ❌ | ❌ | ❌: đồng ý ❌ |
| 51 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: tâm chữ x 986 (W − 82); remake hộp chữ tâm 985 (W − 83) |
| 52 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: `sqfq.a11` vẽ `sqh.A` (`menu-tamgiac2`) cỡ **14 × 10** (`x7 = 0xe`, `[sp+0x40] = 10` trước lời gọi 0x3935180); remake 14 × 9,5. Chỗ (W − 26, 62) theo Codex, chưa tự kiểm |
| 53 | ✅ | ❓ | ✅: giữ ✅ và đóng câu hỏi nhánh `R`: `R = !sqo.d()`, `sqo.d()` = Android/iOS (`0x25b4904`) nên trên điện thoại luôn bước 50; nhánh `g` (dọc) không dùng |
| 54 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ vì nút Nạp chỉ vẽ khi `S` và `i-mail-2`/`i-map` là ảnh dự phòng khi thiếu ảnh chính; ảnh máy `00-map.png` có nút Nạp |
| 55 | ❌ | ❌ | ❌: đồng ý ❌ |
| 56 | ❌ | ❌ | ❌: đồng ý ❌ (thêm: game vẽ NinePatch lề 4, remake kéo giãn, như #48) |
| 57 | ✅ | ❌ | **❌** (sửa sau bước 3). có điều kiện: giả lập `sqfq.d1` 0x3916848: cờ `P` bật → mảng 5 ô [J, K, L, M, N], tắt → 4 ô [J, K, L, M] (bỏ ô thứ năm); remake luôn 5 icon |
| 58 | ✅ | ✅ | ✅: đồng ý |
| 59 | ✅ | ❓ | ✅: giữ ✅ (ảnh + giả lập); Codex ❓ vì cỡ ảnh |
| 60 | ✅ | ❌ | **❌** (sửa sau bước 3). giả lập `sqfd.c()` 0x38eafb8: `c = 1 − (1 − q)²` (q 0,25 → 0,4375; 0,5 → 0,75); hàng dời `G.width·(1 − c)` → chậm dần. Remake `Vector2.Lerp` tuyến tính |
| 61 | ❓ | ❌ | **❌** (sửa sau bước 3). `sqfq.draw`: nếu `com.g.g.sqe.a()` (0x392cd90) thì `sqfq.a12(batch, K, x, y)` (0x392d09c) với `K` = ô Phúc lợi; `a12` vẽ `ui/badge_dot_red` ở (K.x + K.w − 12, K.y + K.h − 12) y lên, 14 × 14 → x icon + 32, đỉnh icon − 2. Remake 12 × 12 ở y 86,7 |
| 62 | ❓ | ❓ | ❓: cả hai ❓ |
| 63 | ✅ | ❌ | **❌** (sửa sau bước 3). `sqeb.l` 0x3879e04 tạo `Image` NinePatch `sqk.aA` (`ui/dim_overlay`) ở (rộng mũi tên 26, 0) cỡ (260 − 26) × 106 → nền tối **(26, 179, 234, 106)**; ảnh máy `00-map.png` tối hơn rõ bên trong khung (điểm ảnh x 630–650, y 400–610) so với bên ngoài. Remake không có nền (`HudQuest.cs`) |
| 64 | ✅ | ❓ | ✅: giữ ✅ (2 tab, ảnh chồng ≤ 1); Codex ❓: tab thứ ba "Đấu" khi `squd.d == 28` (`sqeb.h` 0x3870ac8), nghĩa `squd.d` chưa rõ: Còn mở |
| 65 | ✅ | ❌ | **❌** (sửa sau bước 3). `sqeb.k` 0x38751d8: khi đang tìm đường (`x`) đặt chữ "Đang tìm đường..." màu GOLD, không thì "Ấn để tìm đường" màu xám `v`; remake luôn "Ấn để tìm đường" (`HudQuest.cs:35`) |
| 66 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: game (0, 179); remake (0,2; 178,7) (`HudQuestSpec.cs:24-25`) |
| 67 | ❓ | ❓ | ❓: cả hai ❓ |
| 68 | ❓ | ❌ | **❌** (sửa sau bước 3). giả lập `sqeb.act` 0x386cf5c: nhóm thân dời `x = −(1 − c)·(260 + squ.b())` (c = 0 → −260 khi lề trái 0), `c` của `sqfd` chậm dần như #60; remake dời 290, tuyến tính (`HudQuestSpec.cs:10`) |
| 69 | ✅ | ✅ | ✅: đồng ý |
| 70 | ✅ | ✅ | ✅: đồng ý |
| 71 | ✅ | ✅ | ✅: đồng ý |
| 72 | ❌ | ❌ | ❌: đồng ý ❌ |
| 73 | ✅ | ✅ | ✅: đồng ý |
| 74 | ❌ | ❌ | ❌: đồng ý ❌; Codex thêm vùng chết: giả lập `sqct.a(F)` → `u = 10,5`, `sqct.f` 0x37b981c cho hướng −1 ở độ lệch 10, 0 ở 11; remake hiệu dụng 8 |
| 75 | ❌ | ❌ | ❌: đồng ý ❌ |
| 76 | ✅ | ❌ | **❌** (sửa sau bước 3). nhỏ: tâm game (133, 378), (265, 444), (199, 444) từ `(105 + 66c, 20 + 66r)` + 8; remake (132,6; 444,5), (264,6; 444,5), (199; 444,5) |
| 77 | ❌ | ❌ | ❌: đồng ý ❌ (toạ độ y 350 như bản sửa) |
| 78 | ❌ | ❓ | ❌: giữ ❌ nhỏ: Codex ❓ nhưng cùng số 305 ở nhánh thường |
| 79 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ 1 đơn vị vì so gốc `Label` libGDX với hộp chữ Unity, khác nghĩa; ảnh chồng bước 1–2 khớp |
| 80 | ❌ | ❓ | ❌: giữ ❌ nhỏ: Codex ❓ vì bề rộng `hud_gauge_frame` là số lúc chạy; ảnh máy đo 254,2 |
| 81 | ✅ | ❌ | ✅: giữ ✅: Codex ❌ vì nhánh không có khung nhân vật (y 38); nhánh đó chỉ xảy ra khi `sql.a()` = `sqj.a(sqh.N)` null tức ảnh `hud_panel` chưa nạp (giả lập) |
| 82 | ❌ | ❌ | ❌: đồng ý ❌ |
| 83 | ❌ | ❌ | ❌: đồng ý ❌ |
| 84 | ❓ | ❓ | ❓: cả hai ❓ |

### Tổng sau bước 3

- Codex: ✅ 26 · ❌ 41 · ❓ 17.
- Kết luận cuối khớp với Codex ở **62/84** dòng (trong đó 8 dòng cả hai cùng ❓); 36 dòng Codex khác kết luận của Claude
  trước phân xử, tất cả đã phân xử ở bảng trên.
- **Kết luận cuối: ✅ 44 · ❌ 30 · ❓ 10** (thay cho "Tổng" cũ ở trên).
- ❌: 2, 3, 4, 34, 37, 45, 46, 48, 49, 50, 51, 52, 55, 56, 57, 60, 61, 63, 65, 66, 68, 72, 74, 75, 76, 77, 78, 80, 82, 83.
- ❓: 7, 21, 25, 27, 29, 32, 33, 62, 67, 84.

### Đợt tự kiểm trước khi có Codex (30/11–01/12, giữ nguyên)

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| 3 | ❓ | — (503) | **❌**. Giả lập `sqir.a(sql,II)` 0xed3e9c: `sqir.U.a(g)` (khung nhân vật) chỉ phụ thuộc `sqfe.a && com.mh.o.sql.a()`; với `sqfe.a = 0` không gọi, với `sqfe.a = 1` và `sql.a() = 0` không gọi, cả hai = 1 thì gọi `U.a(g)` rồi `sqir.b(g, 88, 78)`. Không đọc `O`, `X` hay `sqlf.p`. `sqfe` clinit 0xc4d660 đặt `a = true` (0xc4d7f4), `b = true` (0xc4d8f0). Cảnh vẫn vẽ trong lúc hộp hiện: `sqiq.a(sql,II)` 0xead988 gọi `p.a(g, x, y)` khi `p != null`, không xét hộp thoại. `sqir.a27` 0xf54f0c (lúc chém) không ghi trường tĩnh nào của `sqfe`/`sqlp`. Vậy game giữ khung nhân vật; remake `WorldScreen.Attack.cs:37` ẩn cùng nút `Hud`. |
| 4 | ❓ | — (503) | **❌**. Cùng hàm 0xed3e9c: dòng 18+ vẽ khi `sqfe.b` (mặc định true) bằng `sql.a(Texture sqk.c = ui/age_banner.png, 0, 0, w, h, 0, sqk.f.getWidth() + 10, 0, 246, 48, 20)` (`sqk.f` = `ui/hud_gauge_frame.png`, nạp ở `com.d.sqk.b` 0x241991c); thẻ mục tiêu vẽ khi `sqlp.G != null` (xem #83). Không có điều kiện trạng thái đánh, nên cả hai còn trong lúc hộp hiện. Remake ẩn. |
| 55 | ❓ | — (503) | **❌**. `sqfq.draw` 0x39248e0 gọi `sqfq.a12(batch, D, x, y)` 0x393544c khi `GetStaticBooleanField sqfr.N`; `a12` vẽ `batch.draw(sqk.H = ui/badge_dot_red.png, x + D.x + D.w − 12, y + D.y + D.h − 12, 14, 14)` (giả lập `badge.py`, `sql.b54` 0x258d02c → `SpriteBatch.draw(T, 734, 474, 14, 14)` với `D` thử). `D` (nút thư) = (−50, 102, 44, 44) trong cụm (`fql.py`, `R = false`, `Y = 6`), cụm ở (W − 300, 340) y lên → chấm (W − 318, 12) 14 × 14 y xuống (750, 12 ở 1068). Remake (746,5; 12,5) 12 × 12. |
| 76 | ✅ (8 đơn vị: Còn mở) | — (503) | **✅, đã đóng câu hỏi 8 đơn vị**. Giả lập `sqag.a(FFZ)` 0x36a468c không giả `a(II)`: `P = 8`, rồi `moveBy(0, 8)` cho 4 nút hướng và hai ô chéo `J`, `K`. Nút lên: `a(1,1)` = (171, 86, 56, 56) y lên + 8 → tâm y xuống 378, khớp `HudControlsSpec.cs:24-27`. Nhánh `R = true` (`Q = 1`): `O = −73`, `P = 40`. |
| 77 | ❌ | — (503) | **❌, sửa toạ độ**. `sqag.b(Z)` 0x36b0df0 cho ô (105, 76, 66, 66) và (227, 76, 66, 66) y lên, rồi `moveBy(0, 8)` ở 0x36a468c → **(105, 350) và (227, 350) 66 × 66 y xuống** (dòng gốc ghi 358, thiếu 8). |
| 78 | ✅ ở 1068 (984 mở) | — (503) | **❌ nhỏ (0,4)**. `sqci.act` 0x377981c đặt nút theo khung chat `sqba` (`sqlf.s`): `sqci.a(FFF[F)` 0x3779240 cho (sqba.x − w − 8, sqba.y + 10), rồi `sqci.a(F)` kẹp x ≥ `sqag.a() + 12`; `sqag.a()` 0x36af8f8 = max(293, 286,5) = 293 → x ≥ 305. `sqba.a8` 0x3700470: `setBounds((W − 464)/2, 8, 464, 78)` (302 ở 1068, 260 ở 984). Vậy x = max((W − 464)/2 − 52, 305) = **305 ở cả 1068 và 984**, y = 18 y lên = 438 y xuống (khớp cây Frida `t-menu.log`: sqci (305, 18)). Remake `HudChatSpec.cs:33` x 304,6. |
| 80 | ✅ ở 1068 (984 mở) | — (503) | **❌ nhỏ (1)**. x = `hud_gauge_frame.png`.getWidth() + 10 = 244 + 10 = **254**, y 0, 246 × 48, không theo W (giả lập `ir7.py` ở W 1068 và 984 cho cùng lời gọi). Ảnh `00-map.png`: mép trái dải 18+ ở điểm ảnh 642 → (642 − 93) / 2,16 = 254,2. Remake `WorldHudSpec.cs:9` x 255. |
| 82 | ❌ | — (503) | **❌, có số**. Cùng hàm 0xed3e9c, sau nền thẻ: `com.mh.q.sqj.a(g, sqh.q, 2, y + 3, 0)` (`sqh.q` = iconfocus); khi khung nhân vật hiện: (2, 137), neo 0. |
| 83 | ❓ | — (503) | **❌**. Khi `sqlp.G != null`: `sql.a(NinePatch sqk.aA = ui/dim_overlay, 0, y, sqey.p.a(sqlp.L) + 22, sqey.p.b())`, rồi dấu (#82), rồi chữ `sqlp.L` màu GOLD phông `sqey.p` ở (4 + sqh.q.b, y − 2, căn 8). Khi khung nhân vật hiện y = 134 (chữ 132, khớp #81); khi không hiện y = 40 (chữ 38). Remake không có nền. |
| 84 | ❓ | — (503) | **❓ (một phần)**. `sqkf.a_` 0x104e4a0, khi `this == sqlp.I` (và `M == null`): `sqj.b(g, sqh.q, A + y, B + J − 15, 33)` (neo 33 = giữa ngang, đáy); nhãn quái là NinePatch `sqk.az` tâm dọc ở B + J, cao O (giả lập `kf.py` với J 60/70, O 10/20, B 300/200). Không có nhịp riêng trong hàm này (không đọc bộ đếm thời gian); nếu nhún thì do `B`/`J` đổi. Cỡ vẽ = `sqj.d × sqj.e` (giả lập `sqjb.py`: `sql.a(Texture, x, y, sqj.d, sqj.e, 33)`), hai số này do hàm nạp `com.mh.q.sqj.a(sqc)` truyền vào hàm dựng `sqj(…, i6, i7, …)`. Remake 32,5 × 23,5, cách 9 là số đo ảnh. **Tiếp**: giả lập `sqj.a(sqc)` với `sqc("iconfocus", 18, 13)` để lấy `d, e`; tìm nơi ghi `sqkf.J`, `sqkf.O`. |
| 34 (câu hỏi 983,65) | ✅ | — (503) | **❓ (một phần)**. `sqo.a6` 0x25b5e28 (`a(Z, rộng, cao)`) với `(true, 722, 367)` ghi `sqo.h = 500`, `sqo.i = 983` (chia nguyên, không làm tròn); với (2307, 1080) → 1068. Stage HUD là `ExtendViewport(sqo.h, sqo.i, camera)` (`sqla.show` 0x10d2d4c, `<init>(FFCamera)` 0x10d3bdc) và các widget đọc `Stage.getWidth()` (float). Chưa chứng minh `getWidth()` ở 722 × 367 là 983 hay 983,65 (thứ tự đối số và lần `update(IIZ)` ở 0x10eeb74 chưa giả lập). Remake `BattleUi.cs:24` làm tròn lên 984. **Tiếp**: giả lập `ExtendViewport.update` với `minWorld` thật từ 0x10d3780/0x10d3884 và đối số của 0x10eeb74. |

### Đổi kết luận trong đợt có Codex

| # | Kết luận | Bằng chứng |
|---|---|---|
| 34 | ✅ → ❌ nhỏ | đóng câu hỏi 983,65: `sqo.a6` nhân/chia nguyên (`mul x8, x23, x8; sdiv x8, x8, x22` 0x25b9120–0x25b9124) → 983; `ExtendViewport.update` (Java, jadx): fit min(722/983, 367/500) = 0,734, round(983·0,734) = 722 = bề rộng màn, không kéo dài → thế giới rộng đúng 983 |
| 37 | ✅ → ❌ | giả lập `squ.a(String, …)` (HP 1000/1000 rồi 500/1000) và 40 lần `squ.a()`: `f` 75, `g` 150 giữ 12 lần (`s` 12 → 0), rồi 147, 144, …, 78, rồi 0 |
| 46 | ❓ → ❌ | giả lập `sql.a(II)` ở 14 điểm (biên 253/254, 103/104, góc 79/80) |
| 57 | ✅ → ❌ | giả lập `sqfq.d1` với `P` 0 và 1 |
| 60, 68 | ✅/❓ → ❌ | giả lập `sqfd.c()` ở q 0; 0,25; 0,5; 0,75; 1 và `sqeb.act` ở c 0; 0,5; 1 (−260, −130, 0) |
| 61 | ❓ → ❌ | trace `sqfq.draw` 0x392cd90/0x392d09c + ngữ nghĩa `sqfq.a12` đã giả lập ở đợt trước (#55) |
| 63, 65 | ✅ → ❌ | trace `sqeb.l` 0x3879e04, `sqeb.k` 0x38751d8; đo ảnh `00-map.png` |
| 48, 51, 52, 66, 76 | ✅ → ❌ nhỏ | xem bảng trên |

### Còn mở sau bước 3

- #7 (thứ tự `sqaf.j_`: Codex nói hộp cập nhật lần đầu ở tick sau), #21, #23, #25 (danh hiệu "Hào Kiệt"/"Đại Hiệp"/"Chiến Vương" của `sqpv`),
  #27, #29, #32, #33, #43 (dòng y), #62, #67, #84.
- 03/12 ([REA tĩnh](#rea-tĩnh-0312)): #62, #84 ✅; #7, #67 ❌ đã sửa; #32, #33 chuyển sang [measure-todo](../measure-todo.md) (BD5, cần
  gói sau trận); #21, #27, #29 thuộc GD1 (cần ảnh từng khung). Còn ❓ đọc tĩnh được: #23, #25, #43 (ghi chỗ đã thử ở mục dưới).
- Câu hỏi phụ trên dòng ✅: #40 nhánh `G = 3` (Codex), #64 tab "Đấu" khi `squd.d == 28`, #30 `sqlp.f(0)`, #47 lề trên khác 0, #54 khi nào `S` tắt.

### Danh sách ❌ cuối, sẵn để sửa

Theo mức thấy rõ. Toạ độ stage y xuống trừ khi ghi "y lên". Đường dẫn tính từ `games/Assets/Games/`.

1. **#72** `Runtime/UI/Screens/World/Hud/HudControls.cs:27-30` (neo giữa + `anchoredPosition = 0` đè dòng 25) → tâm vòng joystick
   **(199, 378)**: `sqct.a(AreaW, 250, W, H, 199, 122)` (y lên), `sqag.a5` 0x36a468c; vẽ ở `sqct.draw` 0x37bd5e0.
2. **#3, #4, #2** `Runtime/UI/Screens/World/WorldScreen.Attack.cs:37` (tắt cả nút `Hud`) → chỉ ẩn `sqlf.p` (nhiệm vụ, cụm phải, nút điều khiển,
   chat, nút chat; 0xf565dc). **Vẫn hiện**: khung nhân vật (`sqir.a(sql,II)` 0xed3e9c vẽ `sqir.U.a(g)` khi `sqfe.a && com.mh.o.sql.a()`, cờ mặc
   định true 0xc4d7f4), dòng 18+ (`sqfe.b`, 0xc4d8f0) và thẻ mục tiêu (`sqlp.G != null`) cùng hàm, dòng FPS `sqdo` (con thẳng của stage).
3. **#63** `Runtime/UI/Screens/World/Hud/HudQuest.cs` (không nền) → thêm NinePatch `ui/dim_overlay` ở **(26, 179, 234, 106)** sau thân nhiệm vụ
   (`sqeb.l` 0x3879e04: ở (rộng mũi tên, 0), cỡ (260 − 26) × 106).
4. **#74** `Runtime/UI/Specs/HudControlsSpec.cs:14` `KnobTravel = 40` → **52,5** (`sqct.s = 0,3 × 175`), vùng chết **10,5** (`u = 0,06 × 175`;
   `sqct.a3` 0x37b67c0, hướng tính ở `sqct.f` 0x37b981c), remake hiệu dụng 8.
5. **#37** `Runtime/UI/Specs/HudInfoSpec.cs:17-20`, `Runtime/UI/Screens/World/Hud/HudInfo.cs` (`Show` đặt hai thanh bằng nhau) → thanh trễ giữ bề
   rộng cũ 12 lần cập nhật rồi giảm 3 mỗi lần tới bề rộng thật (`squ.a()` 0x1cfbc54).
6. **#82** `Runtime/UI/Screens/World/Hud/WorldHud.cs:106-121` → thêm `iconfocus` (`sqh.q`) ở **(2, y + 3)** neo 0, (2, 137) khi khung nhân vật
   hiện; `sqj.a(g, sqh.q, …)` trong 0xed3e9c.
7. **#83** `WorldHud.cs:106-121` → thêm nền NinePatch `ui/dim_overlay` ở **(0, y, rộng chữ + 22, cao dòng phông `sqey.p`)**, y = 134 khi khung
   nhân vật hiện (40 khi không); 0xed3e9c.
8. **#45** (không có) → khung chân dung thứ hai cho người đang chọn: `com.mh.o.sql.a5` 0x1ccbd8c gọi `sqv.a(…)` lần hai (`squ` của mục tiêu,
   không EXP).
9. **#65** `Runtime/UI/Screens/World/Hud/HudQuest.cs:35` → khi đang tìm đường đổi chữ thành "Đang tìm đường..." màu GOLD, xong trả lại "Ấn để
   tìm đường" màu xám (`sqeb.k` 0x38751d8).
10. **#49** `Runtime/UI/Specs/HudClusterSpec.cs:21-22` → tên map cắt **"..." ở rộng 142** từ x = W − 146, căn giữa:
    `sqd.a(batch, tên, 142, 922, 464, 1, "...")`, `sqfq.draw` 0x39248e0.
11. **#77** (không có) → hai ô chạm chéo **(105, 350) và (227, 350) 66 × 66**, phím −3 / −4 (`sqaq`): `sqag.b12` 0x36b0df0 + `moveBy(0, 8)` ở
    0x36a468c.
12. **#68, #60** `Runtime/UI/Specs/HudQuestSpec.cs:10` (290) và đường dời tuyến tính (`HudSlide`) → bảng nhiệm vụ dời **260 + lề trái**
    (`sqeb.act` 0x386cf5c), hàng sự kiện dời 280; cả hai theo `c = 1 − (1 − q)²` trong 0,25 s (`sqfd.c` 0x38eafb8).
13. **#57** `Runtime/UI/Specs/HudClusterSpec.cs:44-46` (luôn 5) → khi cờ `P` của `sqfq` tắt chỉ có 4 ô (bỏ ô thứ năm), `sqfq.d1` 0x3916848.
14. **#46** `Runtime/UI/Specs/HudInfoSpec.cs:54` (6, 4) 248 × 86 → vùng chạm tính từ (6, 4): x 0…247, y 0…99, trừ phần x ≥ 80 và y ≥ 80
    (toạ độ stage) (`sql.a(II)` 0x1cccbe8, `sql.a(IIII)` 0x1ccd7cc).
15. **#75** `HudControlsSpec.cs:12` `AreaW = 449` → **W/2 − 85** (449 ở 1068, 407 ở 984): `sqct.b` 0x37b82fc, `Math.min(W/2, b(W))` trong
    0x36a468c.
16. **#55** `HudClusterSpec.cs:18` (746,5; 12,5) 12 → **(W − 318, 12) 14 × 14** `ui/badge_dot_red`: `sqfq.a12` 0x393544c.
17. **#61** `HudClusterSpec.cs:51` (x + 32; 86,7) 12 → **(x icon + 32, đỉnh icon − 2 = 86) 14 × 14**: `sqfq.draw` 0x392d09c → `sqfq.a12`.
18. **#50** `HudClusterSpec.cs:27-29` (919,5; 53) 148 × 25 → **(W − 150, 52) 150 × 26**: `sqfq.a11` 0x3930da4.
19. **#56, #48** `HudClusterSpec.cs:42`, `:10` và `HudCluster.cs:27`, `:49` (`Hu.Img`) → nền hàng sự kiện **(W − 280, 82, 280, 64)** (`G` trong
    `sqfq.layout` 0x39198f0); cả nền hàng và nền tên map vẽ NinePatch lề 4 (`sqk.aA`), không kéo giãn cả ảnh.
20. **#52** `HudClusterSpec.cs:32-33` 14 × 9,5 → **14 × 10** (`sqfq.a11` 0x3935180).
21. **#51** `HudClusterSpec.cs:30-31` tâm 985 → **W − 82** (986 ở 1068), `sqfq.a11`.
22. **#80** `Runtime/UI/Specs/WorldHudSpec.cs:9` x 255 → **254** (= rộng `ui/hud_gauge_frame.png` 244 + 10), không theo W: 0xed3e9c.
23. **#34** `Runtime/UI/Screens/Battle/BattleUi.cs:24` (`RoundToInt`) → `W = ⌊500·rộng/cao⌋` (983 ở 722 × 367), `sqo.a6` 0x25b9120–0x25b9124.
24. **#76** `HudControlsSpec.cs:24-27` → tâm **(133, 444), (265, 444), (199, 444)** (nút lên 199, 378 giữ): `sqag.a(II)` 0x36afb44 + `moveBy(0, 8)`.
25. **#78** `Runtime/UI/Specs/HudChatSpec.cs:33` x 304,6 → **305** (= `sqag.a()` 293 + 12), không theo W khi W ≤ 1178: `sqci.act` 0x377981c,
    `sqag.a8` 0x36af8f8.
26. **#66** `HudQuestSpec.cs:24-25` (0,2; 178,7) → **(0, 179)**.

<a id="sửa-bước-4"></a>

## Sửa (bước 4)

Ngày 01/12, cây `integ-gameplay` (`.claude/worktrees/integ`), chưa commit. Đường dẫn tính từ `games/Assets/Games/`. Giả lập thêm trong
phiên này (scratchpad `fix02/`, không đưa lên git): `a5.py`, `sqle.py`, `sqi.py`, `sqid.py`, `sqv.py` (#45), `squ2.py` (#37), `aq.py`
(#77), `fd2.py` (#60, #68), `kve.py` (dấu hỏi nhiệm vụ). Chi tiết: [hud-windows](../hud-windows.md#hud-bản-đồ-sửa-bước-4).

1. **#72** `HudControls.cs`: bỏ neo giữa của vòng; vòng đặt (199 − 87,5; 378 − 250 − 87,5) trong vùng chạm → tâm (199, 378)
   (`HudControlsSpec.Stick.CenterX` 198,5 → 199).
2. **#2, #3, #4** `WorldScreen.Attack.cs`: `WorldHud.SetPlayVisible(false/true)` thay cho tắt cả nút `Hud`; chỉ ẩn nhiệm vụ, cụm phải,
   nút điều khiển, chat (cả nút chat). Khung nhân vật, 18+, thẻ mục tiêu, FPS còn hiện (ảnh `battle-vs`).
3. **#63** `HudQuest.cs`: NinePatch `ui/dim_overlay` lề 4 ở (26, 179) 234 × 106 trong nhóm thân (trượt theo) (`HudQuestSpec.Backing`).
4. **#74** `HudControlsSpec.Stick`: `KnobTravel` = 0,3 × 175 = 52,5, `DeadZone` = 0,06 × 175 = 10,5. Đường remake giữ vùng chết
   `StickSpec.DeadZone` 0,2 × bán kính nên vùng chết thật = 10,5 (thử: lệch 10 không hướng, 11 có hướng).
5. **#37** `HudHpLag` (`Hud/HudLogic.cs`), `HudInfo.cs`: thanh trễ giữ 12 lần cập nhật rồi giảm 3; lần cập nhật = tick 40 ms
   (`HudTicks`). Nhịp gọi `squ.a()` trong game còn mở một phần (xem hud-windows).
6. **#82** `WorldHud.ShowTarget`: `iconfocus` (AttackArt.focus) ở (2, 137) 18 × 13 (`WorldHudSpec.Card.Focus`; cỡ theo
   `sqc("iconfocus", 18, 13)`).
7. **#83** cùng chỗ: NinePatch `ui/dim_overlay` lề 4 ở (0, 134, rộng chữ + 22, 17). Thẻ đặt dưới mọi phần HUD. Ảnh chồng `s0.png`
   khớp dấu, nền, chữ.
8. **#45** `HudInfo(…, selected: true)`, `WorldHud.ShowSelected`, `WorldScreen.SyncSelected`: khung thứ hai ở
   x = max(min((W − 248)/2, W − 548), 256), y 4; phần HP thấp 11, không EXP, chân dung không lật. Dòng 18+ chuyển xuống dưới hai
   khung (game vẽ 18+ trước `sqir.U.a(g)`).
9. **#65** `HudQuest.Show`: "Đang tìm đường..." GOLD khi `HudState.PathFinding` (`WorldHud.SetPathFinding`), không thì "Ấn để tìm
   đường" xám. Remake chưa có tìm đường nên chưa ai đặt cờ trong lúc chơi. 03/12: `QuestPathDriver` đặt cờ khi bắt đầu/dừng tìm
   đường ([quest-pathfind](../quest-pathfind.md)).
10. **#49** `HudCluster.Show` + `HudLogic.Ellipsize`: tên map cắt "..." ở 142, hộp (W − 146, 24) 142 × 22 căn giữa. Tên trong khung nhân
    vật dùng cùng hàm.
11. **#77** `HudControls.Cell`: hai ô chạm (105, 350), (227, 350) 66 × 66 dưới các nút; giữ = lên + trái / lên + phải (`sqaq` nhấn −1
    rồi −3/−4). Hướng giữ đếm theo số ngón (`Hold`), nhả một nút không làm mất hướng của nút khác.
12. **#68, #60** `HudSlide` (`HudUi.cs`): `q` thẳng theo thời gian, vị trí theo `1 − (1 − q)²` cả hai chiều; bảng nhiệm vụ dời 260 + lề
    trái an toàn (`HudQuestSpec.CollapseShift` 290 → 260), hàng sự kiện 280.
13. **#57** `HudCluster.Show`: `HudState.QuickRowFull` (cờ `P`, mặc định bật) tắt thì ẩn ô thứ năm (Tự động) và nhãn của nó.
14. **#46** `HudInfo.TapShape` + `HudLogic.InfoTapHits`: vùng (6, 4) 248 × 100 trừ x ≥ 80 và y ≥ 80.
15. **#75** `HudStickArea`: bề rộng vùng chạm W/2 − 85 theo `Bu.StageSize().w` mỗi khung.
16. **#55** `HudClusterSpec.Round.MailDot` (750, 12) 14 × 14 (W − 318).
17. **#61** chấm Phúc lợi (x icon + 32, 86) 14 × 14.
18. **#50** ô Khu (W − 150, 52) 150 × 26, hai nửa 150 × 13.
19. **#56, #48** nền hàng (W − 280, 82) 280 × 64; nền tên map và nền hàng vẽ `Hu.Nine` lề 4 (`HudClusterSpec.DimSlice`).
20. **#52** mũi tên ô Khu 14 × 10 (chỗ giữ như cũ: đỉnh 62,5, trái W − 25; số (W − 26, 62) của Codex chưa tự kiểm).
21. **#51** chữ "Khu N" tâm W − 82 (`Zone.Text` x 42,5 trong hộp; y giữ chỗ tuyệt đối cũ).
22. **#80** `WorldHudSpec.AgeBannerRect` x 254.
23. **#34** `Runtime/UI/Screens/Battle/BattleUi.cs` (`Bu.StageSize`, không thuộc khu vực nào khác giữ): chia nguyên
    `500 × rộng / cao` → 983 ở 722 × 367. HUD vẫn neo theo canvas (983,65 đơn vị ở 722 × 367, lệch < 1 điểm ảnh); các công thức theo W
    (vùng chạm joystick, khung thứ hai) đọc `Bu.StageSize`.
24. **#76** tâm nút (133, 444), (265, 444), (199, 444).
25. **#78** `HudChatSpec.ButtonRect` x 305.
26. **#66** `HudQuestSpec.ArrowRect` (0, 29) trong gốc y 150 → (0, 179).

Thêm theo yêu cầu điều phối: **dấu hỏi nhiệm vụ trên NPC**. Giả lập: `sqmj.a()` (0x134af2c) trả `f[h].e` (trường `e` của bước `sqpo`
hiện tại), −1 khi `h` ngoài mảng; `sqkv.e()` (0x10ac52c) đúng khi `o` (nhịp nháy), `sqin.r != null` và `sqjn.c` (mã chỗ NPC) bằng
`sqin.r.a()`. Remake: `HudState.QuestStep.Place`, `HudState.QuestTarget`, `WorldScreen.SyncQuestTarget` → `MapEntityLayer.QuestTarget`
(không sửa `MapEntities.cs`). Chưa có gói nhiệm vụ nào điền `Place` trong bản offline.

Không đổi: các dòng ❓ (#7, #21, #25, #27, #29, #32, #33, #62, #67, #84) và các dòng giữ ✅ trước Codex (phông thay, nhánh chơi dọc,
lề trên).

Kiểm: EditMode 370/370 (thêm `Tests/EditMode/HudFix02Tests.cs`, 12 bài: joystick, vùng chạm joystick, ô 4 nút, thanh trễ ×2, cắt tên,
đường cong thu, vùng chạm khung, chỗ khung thứ hai, đích nhiệm vụ, số cụm phải). Ảnh `hud`, `hud-dpad`, `hud-collapsed`, `battle-vs`,
`hud02-target`, `hud02-state` (kịch bản mới `Editor/UiMock.HudStates.cs`, một dòng gọi trong `UiMock.cs`) ở 722 × 367, 1400 × 700,
2307 × 1080; ảnh chồng với `00-map.png`, `12-4buttons.png`, `s0.png`: vòng joystick, 4 nút, cụm phải, thẻ mục tiêu không bóng ma.


<a id="sửa-sau-xác-minh-hai-bên"></a>

## Sửa sau xác minh hai bên

Theo mục "Cần sửa" của `docs/app/checklist/verify-01-02-03-05.md` (cây chính, chưa commit). Test: `Tests/EditMode/VerifyFix0105Tests.cs`, `HudFix02Tests`. Ảnh: `captures/evidence-fixv/`
(`*-hud02-fixv.png`: joystick dời tới (380, 60) y lên rồi bị kẹp về y 87,5, hàng 4 icon, ô Khu không mũi tên; `*-hud02-fixv-full.png`: 5 icon,
có mũi tên, joystick ở tâm nghỉ).

- **#72 joystick nổi**: `Stick.Float` (Core) + `VirtualJoystick.Recenter` / `PressAt`; vòng neo trái-dưới vùng chạm, tâm nghỉ (199, 122)
  y lên; chạm xa hơn 94,5 thì dời tâm, kẹp 87,5 từ mép stage; nhả thì về tâm nghỉ. Vòng có pivot giữa nên giá trị cần gạt tính từ tâm vòng.
  Vùng chạm cao H/2 (`HudControlsSpec.Stick.AreaHeight`, `HudStickArea`). [hud-windows](../hud-windows.md#hud-bản-đồ-sửa-bước-4)
- **#34 cỡ stage**: `StageSize.Of` (500w ≥ 960h → (⌊500w/h⌋, 500), không thì (960, ⌊960h/w⌋)), `Bu.StageSize` dùng nó; `StageCanvas` đặt
  chiều cao tham chiếu canvas = H × 1,2; `SafeInset`, lề trái bảng nhiệm vụ theo H; mock (`UiMock`) đặt `StageSize.ScreenOverride` theo cỡ
  chụp và `scaleFactor` = cao ảnh / (H × 1,2). Đã chụp trận và HUD ở 1920 × 1080 (960 × 540), 1400 × 700 (1000 × 500), 2307 × 1080,
  trận ở 722 × 367: bố cục giữ đúng, hộp chat cách đáy 30. [hud-windows](../hud-windows.md#cỡ-stage)
- **#78 nút chat**: x = max((W − 464)/2 − 52, 305) (`HudLogic.ChatButtonX`, `HudLiveX`).
- **#57 / #60 / #56 hàng sự kiện**: `QuickRowFull` mặc định tắt; n = 4 hoặc 5, w = 54n + 10; icon, nhãn, chấm Phúc lợi, nền, mũi tên thu
  và khoảng thu theo n (`HudClusterSpec.Row.Width/IconX/Backing/Toggle`, `HudCluster.LayoutRow`). Mũi tên thu nay ở (W − w − 26, 82), bỏ
  phần lẻ 0,25 cũ.
- **#52 / #51 ô Khu**: mũi tên (124, 10, 14, 10), chỉ hiện khi `HudState.ZoneArrow` (= `j()`; mặc định bật vì chưa có dữ liệu máy chủ);
  tắt thì chữ "Khu N" về giữa ô (tâm 993, `Zone.TextNoArrow`).
- Không đổi: #77 ô chéo (phân xử đúng). Chờ Codex: #49, #55.

<a id="sửa-sau-xác-minh-lần-2"></a>

## Sửa sau xác minh lần 2

Theo mục "Cần sửa" của `docs/app/checklist/verify2-01-02-03-05.md`. Test: `Tests/EditMode/VerifyFixV2Tests.cs`. Ảnh:
`captures/evidence-fixv2/` (toast 1, 3, cao ở 1920 × 1080 và 1400 × 700; HUD bản đồ 1920 × 1080).

- **#72b chạm nhanh**: `VirtualJoystick` ghi giờ chạm và cờ kéo (`Stick.Dragged`: lệch núm > `HudControlsSpec.Stick.DeadZone` 10,5);
  nhả mà chưa kéo và giữ ≤ `TapMs` 250 ms (`Stick.IsTap`, như `sqct.a(ZJ)Z` 0x37b894c) thì phát `Tapped(điểm màn)` →
  `HudControls.MapTap` → `WorldHud.MapTap` → `MapView.Tap`, đổi sang toạ độ stage rồi phát `MapView.Tapped`. Binary: `sqla.a(II)`
  (0x10c8280) unproject rồi `sqaf.c(x, y)` của lớp hộp thoại. **Còn mở:** `sqaf.c` làm gì và unproject theo camera nào; chưa ai nghe
  `MapView.Tapped`.
- **#52 mũi tên ô Khu**: `HudLogic.ZoneArrow(SpecialScene, NoZoneMaps, mã bản đồ)` = `sqfq.j()` (0x39304c0): tắt khi `sqae.a().o()` khác
  null hoặc mã có trong danh sách "Không thể đổi khu" (`sqai.a` 0x2241acc → `com.mh.ad.sqm.a(int)` 0x21eea9c = có trong mảng `p`, giả lập
  01/12); `WorldHud.Show` tính lại mỗi lần đổi bản đồ. **Còn mở:** danh sách đến từ gói cấu hình máy chủ (`sqm.a(com.mh.x.sqm)`), remake
  chưa có nên `HudState.NoZoneMaps` trống; `SpecialScene` chưa có nguồn.
- **#49 tên map**: `HudClusterSpec.MapNameSize` 16,5 → 16 (`sqey.I` regular16). Chỗ dọc còn mở.
- **Toast**: `UiKit.ToastBottoms` theo `com.g.o.sqv.a5` (0x3309024): mới nhất tâm 0,58·H (H = `StageSize.Current().h`), cũ hơn chồng lên
  cách 6, rồi trừ `min(đỉnh cũ nhất − (H − 146), đáy mới nhất − 8)` khi dương (`ToastSpec.TopMargin` 146, `BottomMargin` 8); đặt bằng
  `Hu.Put(Edge.C)` cộng `(500 − H)/2`. Khớp giả lập `settle/toast.py` (H 500/540, 1–3 toast, toast cao 200/300/400).
- Không đổi: #72a, #56, #60, #55 (chỉ một bên).

## Sửa sau xác minh lần 3

Theo mục "Cần sửa" của `docs/app/checklist/verify3-01-02-03-05.md` (cây chính, chưa commit; bằng chứng `captures/evidence-verify3-0105/`).
Giả lập lại trước khi sửa: `captures/evidence-fixv3/s/` (kịch bản và `.out`), trace JNI `captures/evidence-fixv3/jo/`. Test:
`Tests/EditMode/VerifyFixV3Tests.cs`; EditMode 500/500 (trước 491), `captures/evidence-fixv3/editmode-r3.xml`.

- **#55 chấm thư khi ẩn nút nạp**: chạy lại layout 0x39198f0 (`fqlay_s01.out`): `sqfq.e()` = 1 → thư 718, nạp 768; = 0 → ô nạp rỗng, thư
  768. Thêm cờ `HudState.TopUpButton` (= `sqfq.S` = `IapController.gI().a()`, 0x391806c), mặc định **true** vì remake chưa có nguồn.
  `HudCluster.Show` ẩn nút nạp khi cờ tắt và đặt thư ở `HudLogic.MailX` (718 / `HudClusterSpec.Round.MailXNoTopup` 768), chấm đỏ ở
  `HudLogic.MailDot` = (thư.x + `DotDx` 32, `Y` + `DotDy` −2, 14, 14) theo badge 0x393544c: (750, 12) khi hiện, (800, 12) khi ẩn.
  [hud-windows](../hud-windows.md#nút-nạp-ẩn).

<a id="rea-tĩnh-0312"></a>

## REA tĩnh 03/12

Không có điện thoại, không đăng nhập. Bằng chứng: `captures/evidence-static-rea/sr-hud/` (`jni/` trace JNI, `s/` kịch bản giả lập).

- **#7 ❌ đã sửa**: [battle-transition](../battle-transition.md#hộp-cập-nhật-từ-tick-sau). `BattleTransition` không bước hộp VS trong
  tick tạo nó.
- **#62 ✅**: `sqfq.hit` 0x3939c70 kiểm `contains` trên `G` (0x393ad70), `l()` (0x393b0c8), `D` (0x393b43c), `z` (0x393b758), `E` (khi `S`,
  0x393bc04); `sqfr.touchDown` 0x390d584 dùng cùng các hình chữ nhật bố cục. `l()` = `sqfq.l21` 0x393fefc trả `I.set(H).setX(H.x + k())`:
  `H` là mũi tên thu hàng sự kiện (đặt trong `layout` 0x3921618 sát trái `G`, vẽ `sqh.z` = `menu-tamgiac` ở 0x392a5c4), `k()` là độ trượt
  của hàng, nên vùng chạm mũi tên đi theo hàng. Remake: mũi tên `Toggle` là con của `QuickRow` (trượt cùng hàng). Vùng chạm trùng chỗ vẽ.
- **#67 ❌ đã sửa**: [hud-windows](../hud-windows.md#chạm-bảng-nhiệm-vụ). `sqec` nằm trên nhóm `k` cỡ cả `sqeb` (0, 0, 260, 106), nên
  vùng tìm đường là (0, 29, 260, 106) gồm cả dải dưới mũi tên; chạm chính mũi tên `m` (con của `sqeb`, `toFront`) không tới `sqec`, chỉ
  `sqed` thu/mở bảng. `sqed` (trên `sqeb`) thu/mở khi 0 ≤ x ≤ `m.h` và y ≥ 106 − `m.h` (y lên), tức (0, 29, 40, 40): dải x 26–40 vừa thu
  bảng vừa tìm đường. Chỉ tìm đường ở tab Chính.
- **#84 ✅**: cỡ 32 × 23 (`sqj.e2` 0x1e060dc → `sqh.a(Z, …)` 0x1d643c4, bậc tài nguyên 2), neo giữa-đáy ở B + J − 15, khớp
  `AttackViewSpec`.
- **#23 ❓**: `sqey.c` = `new sqbi()`, phông bitmap từ `font_black.png` (`sqbi`/`sqdh`). Bề rộng ký tự là `sqdh.a4` 0xa53944 (`a(char)`),
  bảng dựng trong `sqbi.b3` 0x7d73a0 (hàm 118 KB). Chưa giả lập được `sqbi.b3` để lấy bảng bề rộng.
- **#25 ❓**: xem dòng #25; ba chuỗi danh hiệu chỉ ở `sqpv.a12`, `aa70`, `e11`, chưa chứng minh ghi vào `sqin.f.V`.
- **#43 ❓**: `sqv.a6` 0x1d06070 trả `ascent + (glyph('0').yoffset + glyph('0').height / 2) · scaleY`; `sqv.a3` 0x1d051ac vẽ qua
  `a4`/`b5` (`Math.round`). Chưa tính số liệu glyph của phông libGDX dùng ở đây.
- **#37 (câu hỏi phụ: nhịp)**: `sql.d3` 0x1cc77fc gọi `squ.a()` ở 0x1cc9ab8; ai gọi `sql.d()` từ `sqir.e_` chưa gỡ (thanh ghi đi qua ô ngăn xếp).
- **#32, #33**: cần gói `s2c/11` / `s2c/43` sau trận, chuyển sang measure-todo BD5.
