# Cửa sổ HUD của remake (games/)

Các cửa sổ mở từ HUD bản đồ (`games/Assets/Games/Runtime/UI/Screens/World/Hud/`), so với game 1.1.2 (vc9). Nhãn:
**[Đo-bin]** đọc từ binary (jadx hoặc `libgdx-flashds.so`), **[Đo Frida]** đọc từ game đang chạy, **[Đo-ảnh]** đo trên ảnh chụp
máy (chỉ để đối chiếu). Giá trị chưa đọc được từ code hay từ game ghi **CÒN MỞ** và có trong danh sách "Còn mở".

## Cách đọc chữ và bố cục từ binary

- **Chữ của một lớp.** Chuỗi trong `libgdx-flashds.so` để nguyên UTF-8. Mỗi lớp có hàm `__ngen_register_methods` tạo các chuỗi
  nó dùng (NewStringUTF từ vùng chuỗi gốc `0x3a1b300`) rồi cất vào bảng riêng của lớp ở một chỉ số cố định (`str x0, [bảng, idx]`).
  Hàm khác đọc lại bằng `ldr x?, [bảng, idx]`. `scratchpad/hudart/strref.py` (gitignored) dựng chỉ mục:
  `strref.py index`, rồi `strref.py str "Bạn bè"` (lớp nào dùng chuỗi), `strref.py table '__ngen_com_g_e_sqbe_1034::'` (bảng
  chuỗi của lớp, kèm chỉ số). Ví dụ: `com.mh.ae.sqe.<clinit>` ghi mảng tab `f7404a[0..3]` = bảng chỉ số 16–19 =
  "Chung", "Sứ quân / Châu", "Sự kiện", "Mùa".
- **Ảnh một lớp dùng.** Tên trường tĩnh của `com.mh.q.sqh` (ví dụ `dU`) nằm trong bảng chuỗi của lớp; đổi sang tên ảnh bằng
  `captures/cc1-2026-11-29/sqh-images.txt` (`dU=iap_card`).
- **Bố cục.** Hàm dựng Java còn nguyên ở nhiều lớp (Sổ danh hiệu, Tự động, các lớp con của `com.g.g.sqf`). Lớp chỉ có native thì
  dùng `native.py consts` để lấy hằng số; số thực (float) và lề 9 mảnh của skin (`com.g.sqe.a()`, 309 KB) chưa đọc được.
- **Thêm ảnh vào HudArt.asset.** `scratchpad/hudart/hudart-add.py KEY...` (thay script sinh đã mất), ví dụ
  `hudart-add.py unclassified/iap_card items/i210`.

Các cửa sổ nhóm A đã so với ảnh máy `captures/ui2-2026-11-30/` (p10–p18, chụp chiều 30/11) bằng `compare.py`. Số đo ảnh là
đơn vị stage (1080 px ÷ 500 = 2,16 px), sai số khoảng ±1. Đo bằng `scratchpad/hudart/scan.py` (chỗ màu đổi dọc một hàng hay cột)
và `scratchpad/hudart/ink.py` (màu chữ). Mock so ảnh: `captures/ui2-2026-11-30/mock2/`, ảnh chồng: `captures/ui2-2026-11-30/cmp/`.

<a id="khung-nhân-vật-góc-trên-trái"></a>

## Khung nhân vật góc trên-trái (com.mh.o.sqv, com.mh.o.sqr)

Đọc ngày 30/11 bằng JNI trace (`jni/trace.sh`) và giả lập unicorn (`jni/emu/emu.py`, các kịch bản gọi thẳng từng hàm native với
đối tượng giả). Không dùng điện thoại. Đối chiếu bằng ảnh máy `captures/ui1-2026-11-29/00-map.png` và
`captures/a1-2026-10-31/screens/s0s.png`: vòng, khung, thanh và chỗ đầu nhân vật trong vòng trùng khi chồng ảnh. [Đo-bin]

**Ai vẽ.** `com.mh.o.sql.a5` (0x1cca9b4) gọi `sqv.a(sql, 6, 4, squ, true, sqj.a.a(true))`. `sqv.a1` (0x1cfd974) vẽ cả khung.
Ô thứ hai `sqj.b.a(false)` là chân dung của người đang chọn (`sql.b()`): [khung chân dung thứ hai](#khung-chân-dung-thứ-hai).

**Chân dung là ảnh chụp nhân vật trên bản đồ, không phải ảnh đầu riêng.** Lớp `com.mh.o.sqr` (chuỗi `"PortraitCapture"`):
- `sqr.a(sql, sqci, sqcc)` (0x1ce0f6c) được `sql.a2` (0x1cc5550) gọi với `sqci` = `sqlp.e` (đối tượng **đứng**, G0) của nhân vật
  mình (`sqjl.d()`) và `sqcc` = `sqin.f`. Nó chỉ chụp lại khi một trong các khoá đổi: chính đối tượng `sqci` (`j`), `sqk.b()`
  (`n`), `sqcc.Z` (màu tóc, `k`), `sqcc.aa` (`l`), `sqcc.ab` (màu da, `m`).
- Chụp: `sqr.a(sql, sqci)` (0x1ce4750). FrameBuffer RGBA8888 vuông `sqs.c(sqk.c())` = `max(1, k) · 56` điểm ảnh (0x1cf14cc),
  `glClearColor(0,0,0,0)`, `setToOrtho2D(100 + sqs.a(G), D − (100 + sqs.b(G)) − 50, 50, 50)`, blend `(770, 771, 1, 771)`, rồi
  `sqci.a(sql, 100, 100)`. Vậy cửa sổ chụp là ô **50 × 50 đơn vị**, góc trên-trái ở (khung + 24,5; khung − 4) khi G ≠ 3
  (`sqs.a` 0x1cf120c trả 26,5 khi G = 3, không thì 24,5; `sqs.b` 0x1cf1370 trả −7 khi G = 3, không thì −4).
- `sqci.a(sql, x, y)` (0x959d60) chỉ đọc `x`, `G` và bảng tĩnh `sqci.a`, rồi gọi lệnh vẽ lớp 0x95b030 với bước
  `sqci.a[0][0]` (= 0, bước đầu của bảng đứng), **không lật**, số lớp **4**. Lệnh vẽ lớp duyệt `i < 4`: thân, mặt, mũ hoặc tóc,
  áo. **Không có vũ khí.** Hiệu ứng vũ khí chỉ dựng khi số lớp ≥ 5 (`cmp w21, 5` ở 0x95b578; với 4 không đọc `O`, `N`, không gọi
  `af.sqi.a`). Cánh (`sqci.w`) và hào quang (`sqci.v`) vẽ ở `sqci.a_` (0x951314), không ở đường này: không hàm nào trên đường chụp
  đọc hai trường đó.
- **Đeo cánh** (REA 09/12): `sqlp.e` dựng bằng `sqbr.a18` có cánh nên `G = 3`, hàng `{1}` (khung nhảy bước 1, kiếm dọc: [Hình khi có
  cánh](character-sprites.md#hình-khi-có-cánh)). `sqci.a(sql, x, y)` rẽ nhánh riêng khi `G = 3` (`cmp w8, 3` 0x95a280) và `sqs.a/b` dời ô chụp
  (26,5; −7). Remake: `HudInfo` bỏ vẽ cánh (`Wing = None`) nhưng giữ `CharacterLook.Winged`, nên rig chân dung chụp động tác 3 bước 1.
- Màu tóc, da: theo lớp như mọi `sqci` (0x95b030 tô màu theo ô), nên mũ và tóc ăn màu tóc.
- Đọc lại điểm ảnh (`Pixmap.createFromFrameBuffer(0, 0, n, n)`), `sqs.a(byte[], n, sqs.d(n))` (0x1cf1cb4): lật hàng (ảnh GL ngược)
  và nhân cả 4 kênh với `clamp(r + 0,5 − d, 0, 1)`, `d` = khoảng cách từ tâm ô (n/2) tới tâm điểm ảnh, `r = sqs.d(n) = n·27/56`
  (0x1cf1700; hàm khoảng cách `sqs.a(FFF)` 0x1cf1798). Kết quả là hình tròn bán kính 27/56 ô, mép mềm 1 điểm ảnh, màu đã nhân alpha.
- `Texture` lọc Linear; `g` = vùng gốc, `h` = vùng `flip(true, false)`. `sqr.a(true)` trả `h`: chân dung của mình **lật ngang**
  (quay phải).

**Vẽ.** `sqv.a(sql, TextureRegion, x, y)` (0x1d03b24): blend `(1, 771, 1, 771)` (alpha đã nhân), `draw(vùng, x, y, 56, 56)` ở góc
trên-trái (x + 10, y + 8). Cửa sổ 50 đơn vị phóng lên 56: tỉ lệ 1,12 so với nhân vật trên bản đồ. Khi vùng null thì vẽ
`hud_portrait_fallback` 60 × 60 anchor 3 tâm (x + 38, y + 36), không cắt tròn.

**Phần còn lại của khung** (`sqv.a1`, x = 6, y = 4, cờ thứ năm = true khi có thanh EXP):

| Thứ tự | Phần | Chỗ (đơn vị stage, y xuống) |
|---|---|---|
| 1 | `hud_panel` (`sqh.N`) | (x + 70, y + 20) |
| 2 | rãnh HP `hud_bar_trough` (`sqh.O`) | (x + 82, y + 26); khi cờ = false: (x + 82, y + 37), không có thanh EXP |
| 3 | thanh trễ `sqg.b` (`hud_bar_fill_lag`, 9 mảnh 6, 6, 0, 0) | (x + 85, y + 29), rộng `squ.g`, cao 12; chỉ vẽ khi `g > f` |
| 4 | thanh HP `sqg.a` (`hud_bar_fill_hp`, 9 mảnh 6, 6, 0, 0) | (x + 85, y + 29), rộng `squ.f`, cao 12 |
| 5 | rãnh EXP `sqg.c` (`hud_bar_trough`, 9 mảnh 9, 9, 0, 0) | (x + 82, y + 48), 148 × 14 |
| 6 | thanh EXP `sqg.d` (`hud_bar_fill_exp`, 9 mảnh 4, 4, 0, 0) | (x + 85, y + 51), rộng `squ.h`, cao 8 |
| 7, 8 | chữ HP `squ.d`, EXP `squ.e`, `sqey.t` chelthmbd14 | tâm (x + 160, y + 35) và (x + 160, y + 55) |
| 9 | `hud_portrait_bg` (`sqh.K`) rồi chân dung | (x + 10, y + 8) |
| 10 | vòng `hud_portrait_ring` (`sqh.J`) | (x + 2, y) |
| 11 | huy hiệu cấp `hud_level_badge` (`sqh.M`), chữ `squ.c` bằng `sqey.n` azukibd16 | tâm (x + 38, y + 72) |
| 12 | tên `squ.b`, `sqey.t` | x + 86, rộng tối đa 158 (`sqv.c`), cắt thêm `"..."` |
| 13 | `hud_broken_equip` (`sqh.S`) khi `squ.i` | (x + 60, y + 52) |

- Lề 9 mảnh đọc ở `sqg` clinit (0x1cbb8bc). Thanh **kéo giãn** theo độ rộng, không cắt.
- Độ rộng (`squ.a` 0x1cf75d0 gọi `sqh.a(JJII)` 0x1cbdaf0): `0` khi giá trị ≤ 0 hoặc tối đa ≤ 0, không thì
  `max(tốiThiểu, floor(min(v, max) · rộng / max))`. HP: rộng 150, tối thiểu 12. EXP: phần nghìn `sqh.a(JJJ)` (0x1cbe07c,
  `clamp(floor((exp − S) · 1000 / (T − S + 1)), 0, 1000)`), rộng 142, tối thiểu 8; chữ là phần nghìn chia 10, dấu phẩy.
- Cập nhật: game chụp lại khi khoá đổi (xem trên). Remake dựng lại chân dung mỗi lần `WorldHud.Refresh()`, có cả
  `LookChanged()` sau khi đổi đồ, đổi ngoại hình.

**Remake.** `Runtime/UI/Screens/World/Hud/HudInfo.cs` + `Runtime/UI/Specs/HudInfoSpec.cs`. Chân dung là `CharacterRig` bước 0
động tác đứng, `DrawnLayers = 4`, lật ngang, cánh và hào quang bỏ, tắt hiệu ứng vũ khí; cỡ 0,56 đơn vị stage mỗi điểm ảnh tấm
(56 / 50 / 2), gốc rig ở điểm ảnh tấm (99, 42) = tâm cửa sổ chụp, cắt bằng vòng tròn đường kính 54 trong ô 56.
Trước 30/11 remake vẽ cả 5 lớp (có vũ khí, hiệu ứng, cánh) ở cỡ 1,2 mỗi điểm ảnh tấm (to gấp 1,8), thanh dùng kiểu Filled (cắt
mất mép phải) và lệch phải 1 đơn vị.

<a id="khung-chân-dung-thứ-hai"></a>

### Khung chân dung thứ hai (người chơi đang chọn)

`com.mh.o.sql.a5` (0x1cca9b4), giả lập 01/12 (`fix02/a5.py`, `sqle.py`, `sqi.py`, `sqid.py`, `sqv.py` trong scratchpad, không đưa lên
git): sau khung của mình, khi `sql.b()` (người chơi đang chọn, `sqlp`) khác null và trùng `sql.f`, gọi lần hai
`sqv.a(sql, sql.e(), sql.g(), sql.e (squ của mục tiêu), false, sqj.b.a(false))`. [Đo-bin, giả lập]

- `sql.e()` (0x1ccc01c) = `sqi.a(sqo.h, sqo.g)` (0x1cc0db0) = `max(min(sqi.d(W), W − 548), 256)`, `sqi.d(W)` (0x1cc16d4) = `(W − 248) / 2`
  chia nguyên: **410 ở W 1068, 367 ở 983**, 256 khi W ≤ 760. `sql.g()` (0x1ccc718) = `sqi.a(false)` + lề trên `squ.e()` = **4**.
- Cờ thứ năm false (không EXP): rãnh HP (x + 82, y + 37), thanh trễ và thanh HP (x + 85, y + 40) 150 × 12, chữ HP tâm (x + 160, y + 46),
  tức mọi phần HP thấp xuống 11 so với khung của mình; không có rãnh, thanh, chữ EXP. Khung, chân dung, vòng, huy hiệu cấp, tên
  (x + 86, rộng 158, "..."), dấu đồ hỏng giữ chỗ như khung của mình.
- Chân dung `sqj.b.a(false)` là vùng **không lật**. Thứ tự vẽ trong `sqir.a(sql,II)` (0xed3e9c): dòng 18+ (0xed7688) trước, hai khung
  (`sqir.U.a(g)` 0xed87a0) sau, nên khung đè lên dải 18+; rồi tới thẻ mục tiêu.
- Dữ liệu: `sql.d3` (0x1cc77fc) lấy `sqlp.f()` (`sqcc`) của mục tiêu, gọi `squ.a(tên, cấp M, …, máu t, máuMax s, …)` rồi `squ.a()`
  (thanh trễ) cho `squ` đó.
- Remake: `HudInfo(root, null, selected: true)` (`HudInfoSpec.Selected`), đặt chỗ mỗi khung theo `HudLogic.SelectedX(Bu.StageSize().w)`;
  `WorldScreen.SyncSelected` đưa `MapPlayer` của `MapView.TargetPlayer` (tên, cấp, `Hp`, `HpMax`, ngoại hình) vào `WorldHud.ShowSelected`.

<a id="thẻ-mục-tiêu"></a>

### Thẻ mục tiêu

Trong `sqir.a(sql,II)` (0xed3e9c), khi `sqlp.G != null`: NinePatch `sqk.aA` (`ui/dim_overlay`, lề 4) ở (0, y, rộng chữ `sqey.p` + 22,
`sqey.p.b()` = 17), dấu `iconfocus` (`sqh.q` = `sqc("iconfocus", 18, 13)`) ở (2, y + 3) neo 0, chữ `sqlp.L` GOLD bằng `sqey.p` ở
(4 + 18, y − 2). y = 134 khi khung nhân vật hiện, 40 khi không (chỉ khi ảnh `hud_panel` chưa nạp). Remake `WorldHud.ShowTarget`
(`WorldHudSpec.Card`), cỡ dấu 18 × 13 theo `sqc` như mọi lời vẽ `sqj.a` khác của HUD; ảnh chồng `captures/atk1-2026-11-30/s0.png`
trùng dấu, nền và chữ. Thẻ nằm dưới mọi phần HUD (vẽ trong cảnh, trước stage). [Đo-bin + ảnh]

<a id="ngôi-sao-x2-exp"></a>

### Ngôi sao "x2" dưới khung nhân vật (com.mh.sqhp)

REA tĩnh 03/12 (JNI trace + giả lập unicorn, không điện thoại). Script trong scratchpad của phiên (không đưa lên git): `hp_fmt.py`
(chữ giờ), `hp_tick.py` (nhịp), `hp_draw2.py`, `hp_base.py` (vẽ), `hp_clinit.py` (bảng khung), `ir_a2.py` (lời gọi trong `sqir.a(sql,II)`),
`ir_b1.py` (dãy sao), `ir_a58.py` (dựng sao từ gói). Gói: [x2 EXP](events/12-skills-items.md#x2-exp). [Đo-bin, giả lập]

**Dữ liệu.** Hiệu ứng của gói là `com.mh.sqho {int a; long b}`; khoá chuỗi (`"ef7"`) bị bỏ qua.
- Đuôi `s2c/9`: `sqpv.a12` (0x18712fc) đọc mỗi mục `f()` chuỗi khoá (bỏ), `c()` → `sqho.a` (số 200000), `d()` (hai i32) → `sqho.b` (ms
  còn lại), ghi mảng vào `sqcc.aj` (0x188138c).
- Gói dùng vật phẩm (`s2c/84`): `sqpv.f13` (0x1882038) dựng `sqho[]` cùng cách (0x1888df0…0x188949c), gọi `sqgb.a(sqho[])` =
  `com.f.sqa.a93` (0x2516758): `sqcc.f.aj` = mảng mới, rồi `com.f.sqs.run` (0x2499fc8) gọi `sqir.a(sqho[])` khi màn đang là bản đồ.
- Vào bản đồ: `sqir.J` (0xee3c40) gọi `sqir.a(sqcc.f.aj)` (0xef56c0). `sqho.b` không bị trừ ở đâu (chỉ hai bộ đọc gói ghi nó), nên mỗi
  lần vào bản đồ, ngôi sao dựng lại từ ms của gói gần nhất: giờ hiện "nhảy lại" sau khi qua cổng.
- `sqir.a(sqho[])` (0xf921f0, `ir_a58.py`): `as[i] = new sqhp(sqgo.b(sqne.b().b(sqho.a, false)), 1)`, rồi `as[i].a(sqho.b)`. Vậy
  **số 200000 là mã ảnh**: ảnh `unclassified/200000` (65 × 58, sao xanh lá có chữ "x2" vẽ sẵn trong ảnh; tài liệu cũ ghi "sao xanh" theo
  ảnh chụp). Ảnh qua `sqgo.b([B)` → `sqp` không đặt `c` nên lọc Nearest ([Lọc ảnh](texture-filter.md)).
- `sqhp` (kế thừa `sqfa`): hàm dựng `sqfa.a(sqp, 1)` (0xc10e44: C = 65, D = 58 = cỡ ảnh), bảng khung `{{0}}` (clinit 0xe21974,
  ảnh đứng yên), `o = 0`, `f = sqk.c()` = 2. `a(J)` (0xe1cf60): `c = new sqcz()`, `c.a()` (0xa021d8: bấm giờ `currentTimeMillis`),
  `d` = ms, `b(ms)` đặt chữ.

**Vẽ.** `sqir.a(sql,II)` (0xed3e9c), nhánh có khung nhân vật (`sqfe.a`, `com.mh.o.sql.a()` đúng): `sqir.U.a(sql)` vẽ hai khung rồi
gọi `sqir.b(sql, 88, 78 + squ.e())` (giả lập: `squ.e()` = 10 thì 88; `squ.b()` không đổi gì), trước thẻ mục tiêu. `sqir.b` (0xed34a4)
duyệt `as`, mỗi phần tử gọi `sqhp.a_(sql, x, y)` rồi `x += 32` (`add w21, w21, 0x20` ở 0xed3e24); `as` null hay rỗng thì không vẽ.

| Phần | Công thức | Địa chỉ | Ví dụ (một sao) |
|---|---|---|---|
| Gốc dãy | (88, 78 + `squ.e()`); `squ.e()` = 0 ở màn ngang (dưới) | `sqir.a2` → `sqir.b`, `ir_a2.py`; `squ.e` 0x25e8730 | (88, 78) |
| Ô thứ i | (88 + 32·i, 78) | 0xed3e24 | i = 1: (120, 78) |
| Ảnh | `sql.a(sqp, 0, 0, C, D, 0, x, y, b(), e(), 0)`: cả ảnh, neo 0 (trên-trái), cỡ `b()` = C / f, `e()` = D / f, chia nguyên (`sqh.a(II)` 0x1d633d0 `sdiv`) | `sqhp.a_` 0xe2022c, `b()` 0xe1b1f4, `e()` 0xe1b7f4 | (88, 78) 32 × 29 |
| Chữ giờ | `sqey.p.a(sql, chữ, x, y + e(), 8)`: chelthmsd14 (màu đang đặt của phông, xem Còn mở; bóng `sqb.v`), 8 = `Align.left` của libGDX, rộng 0 (`com.a.sqd.a11` 0x6ca8fc → `sqg.a12` 0x256bbf8, vẽ ở (x, −(y + 29 + 4))) | 0xe2164c | trái 88, y 107 |

- Không có ảnh (texture null) thì chỉ vẽ chữ; chữ null thì chỉ vẽ ảnh; `F` (cờ hiện của `sqfk`) sai thì không vẽ gì. `sqhp.a_` không
  `setColor`: phông `sqey.p` giữ màu đang có, và thẻ mục tiêu (vẽ sau) luôn trả về `WHITE` sau khi tô `GOLD` (`ir_a2.py`).

**Chữ giờ** `sqhp.b(J)` (0xe1dcec, `hp_fmt.py`), mọi phép chia là chia nguyên về 0: `s = ms / 1000`; `s ≤ 60` → `s + "s"`; không thì
`m = s / 60`, `m ≤ 60` → `m + "m"`; không thì `h = m / 60`, `h ≤ 24` → `h + "h"`; không thì `h / 24 + "d"`. Ví dụ: 60.999 → "60s", 61.000 → "1m",
3.659.999 → "60m", 3.660.000 → "1h", 13.257.567 (symap) → "3h", 86.400.000 → "24h", 90.000.000 → "1d", −5.000 → "-5s".

**Nhịp** `sqhp.b_` (0xe1bdf4, `hp_tick.py`): `F` sai thì thôi; `e = e + 1`; `e ≥ 6` (0xe1c5b4) thì `sqfa.b_()`, `e = 1`, chữ =
`b(d − c.g())` với `c.g()` (0xa0d3d4) = giờ thật đã trôi. Chữ đổi ở tick thứ 6 rồi mỗi 5 tick (200 ms). Hết giờ thì **xuống số âm**
("0s", "-1s", …) cho tới khi có danh sách mới; không có chỗ nào ẩn sao khi hết giờ. `sqir.e_` (0xf19ea8) gọi `sqfa.a_()` của từng
phần tử `as` mỗi tick (0xf2d3d8…0xf2d778), `sqfa.a_` gọi `b_()`.

**Remake.** `Runtime/UI/Screens/World/Hud/HudEffects.cs` (vẽ, dựng lại), `HudLogic.EffectTime`, `HudEffectTimer` (`HudLogic.cs`),
`Runtime/UI/Specs/HudEffectSpec.cs`. `HudState.Effects.Active` giữ ms còn lại lúc nhận gói như `sqcc.aj`; `WorldHud.Show` (vào bản đồ)
dựng lại từ danh sách đó, `WorldHud.Refresh` dựng lại khi `HudState.Effects.Version` đổi (gói mới, như `s2c/84`). Online:
**Khác gốc (16/12):** vào bản đồ dựng lại với giờ còn lại thật (`EffectState.Left`), không lấy lại ms của gói; bấm ngôi sao thì có hộp giờ
còn lại (`WorldHud.AskEffect`); loại 2 là khoá EXP của Ẩn Binh Phù (ảnh `ui/fx_exp_lock`), hộp có nút Gỡ bỏ
([Khoá EXP](../../game-server/docs/rules/items.md#khoá-exp)). Mock `hud02-exp-lock`, `hud02-exp-lock-ask`.
`RemoteWorldSource.ApplyEffects` đổi gói Effects (S2C 40) thành danh sách khi gói đổi; loại 1 (x2 EXP) → ảnh `unclassified/200000`
(thêm vào `HudArt.asset`, lọc Point). Chữ: `Hu.Txt` cỡ 14, chữ đậm, trắng, căn trái, bóng `LabelSpec.ShadowColor` (`sqb.v`), ô chữ
đặt như thẻ mục tiêu (`y − CharacterLabelSpec.TextRaise`). Đồng hồ `GameClock.UtcNowMs` (mock đóng băng), bước theo `HudTicks` 40 ms.
Offline không có trạng thái x2 EXP (dùng Tăng Kinh Nghiệm ở `MockWorld.Use` chỉ trừ số lượng) nên không có sao. Mock `hud02-x2` ("3h"),
`hud02-x2-min` ("59m"). Test `HudEffectTests`. Server gửi Effects rỗng lúc x2 hết giữa phiên (dưới).

**Đóng 03/12 (REA tĩnh, lib 1.1.2; script `squ_e.py`, `squ_d.py`, `sqo_e.py`, `find_setcolor.py`, `sc_summary.py`, `find_star.py`,
`scan9.py`, `scan_keys.py` trong scratchpad của phiên, không đưa lên git).**
- **`squ.e()`** (0x25e8730) = `sqo.g ? squ.a(squ.c, squ.d()) : 0`. `squ.a(II)` (0x25eaad0) trả `a` khi `a ≥ 0`, không thì `b`
  (`tbnz w19, 31`). `squ.c` = `sqdk.a("colau.safetop", −1)` (clinit 0x25eafc0, mặc định −1). `squ.d()` (0x25e7958) =
  `squ.a(III)(getSafeInsetTop(), getHeight(), sqo.i)` = `Math.round(lề · sqo.i / cao màn)` (giả lập: lề 80 trên 1080, `sqo.i` =
  500 → 37). `sqo.g` = `OrientationPolicy.b()` (màn dọc), ghi trong `sqo.a(ZII)` (0x25b5e28) do `sqo.e` (0x25b5374) gọi; giả lập
  màn ngang Android: `sqo.g` = 0 nên `squ.e()` = 0 dù có lề, cũng như mọi nhánh `sqo.g` khác ([battle-ui](battle-ui.md)). Remake
  chỉ chạy màn ngang: y = 78 đúng.
- **Lúc trận:** vào trận `sqiq.e(2)` gọi `sqir.dispose()` (0xeb0e38): cảnh bản đồ và mảng sao bị bỏ, không bước. Về bản đồ
  `sqiq.e(1)` dựng `new sqir`, gói `s2c/11` vào `sqir.J` dựng lại sao từ ms của gói gần nhất, đếm lại từ đầu
  ([battle-transition](battle-transition.md#hết-trận-và-về-bản-đồ)). Remake: `ScreenRouter` tắt `WorldScreen` lúc trận nên
  `HudTicks` không chạy; `WorldAttack.LeaveBattle` → `WorldScreen.Reopen` → `Open` → `WorldHud.Show` → `HudEffects.Rebuild`. Khớp, không sửa.
- **Loại khác x2 EXP:** mã ảnh chỉ đến từ server: `native.py find` 200000, 200001, 200002, 200099, 200100 không ra hằng nào trong
  lib. 35 gói `s2c/9` có hiệu ứng trong `captures/` đều chỉ có `"ef7"` mã 200000, không gói `s2c/84` nào có khoá khác. Trong ảnh của
  game có `unclassified/200000` và `unclassified/200001` (64 × 58, mũi tên xanh lá có nơ đỏ, không chỗ nào nạp); bản ảnh rev 137
  (`captures/game-assets-137`) chỉ có 200000. Server remake chỉ có x2 EXP (loại 1) nên `HudLogic.EffectArt` chỉ cần loại 1; loại
  khác vẫn bỏ qua cho tới khi server có hiệu ứng mới.
- **Hết giờ (remake):** server remake gửi lại Effects rỗng đúng lúc x2 hết ([Hết giờ giữa phiên](../../game-server/docs/rules/items.md#hết-giờ-giữa-phiên)),
  client giữ cách đếm của game gốc: giữa hai lần đổi chữ có thể kịp hiện "0s"/số âm, gói tới thì sao tắt (test
  `Expiry_packet_from_the_server_removes_the_counted_down_star`).

**Còn mở (ngôi sao x2):**
- Hết giờ (game gốc): server gốc có gửi lại danh sách lúc hết giờ không thì chưa có gói đo. 35 gói `s2c/9` có `"ef7"` (b6, hb1,
  mp1, mp3, pl1, v111) đều còn 11 tới 90 giờ, phiên dài nhất 0,37 giờ; không có `s2c/84` nào ngoài lúc dùng món (U2). Hhhhhh
  (hb1) hết x2 khoảng 12:57 ngày 06/12 (còn 90 giờ 21 phút lúc 18:35 ngày 02/12): một phiên online qua lúc đó sẽ trả lời
  ([measure-todo](measure-todo.md)).
- Màu chữ: thu hẹp, chưa chứng minh hết. Quét cả lib tìm hàm vừa dựng `GetMethodID setColor(Color)` (chuỗi pool 0x126, 0x12f)
  vừa đọc trường tĩnh `p : Lcom/a/sqd;` (0x151a, 0x58b4): 45 hàm; JNI trace từng hàm: chỉ bốn hàm đọc `sqey.p` rồi đổi màu, và
  trace tuyến tính của cả bốn đều kết thúc bằng `setColor(WHITE)`: `sqir.a` (GOLD), `sqlp.b` 0x1292fa4 (CYAN, tên mình),
  `sqii.a_` 0xe7a9e8 (GOLD), `sqkv.a_` 0x10a8698 (NPC); `com.g.o.sqi.draw` 0x32de658 chỉ đặt WHITE. Màu gốc của phông trắng
  (jadx `sqey`). Chưa giả lập từng nhánh của bốn hàm, chưa loại hai đường khác: `com.a.sqd.a(Color)` (0x6c79e0, chỉ cho phông
  `com.a.sqa`) và `BitmapFont` lấy qua `sqd.a()` (0x6c7208).
- Chỗ dọc của chữ theo cách đổi `sqd.a` → ô chữ Unity chung của remake (`TextRaise`), chưa giả lập riêng số đo phông chelthmsd14.
- Chưa đối chiếu ảnh máy: quét mọi ảnh và video điện thoại trong `captures/` (ảnh chụp, khung mỗi 2 giây của 12 video) bằng
  ảnh 200000 thu về 32 × 29 · (cao / 500) ở (88, 78), xê dịch ±24: không khung nào có sao (mock `hud02-x2` ra 32 điểm lệch màu,
  ảnh máy tốt nhất 153). Các nick có x2 lúc chụp (symap 01/11, tiheo1, akaito, mania4, Hhhhhh) chỉ có gói của bot, không ảnh
  máy. Cần ảnh chụp điện thoại một nick đang có x2 (Hhhhhh tới 06/12); không dùng điện thoại trong lượt này.

<a id="hud-bản-đồ-sửa-bước-4"></a>

### HUD bản đồ: sửa bước 4 (01/12)

Theo [checklist 02](checklist/02-transition-hud.md#sửa-bước-4). Số đều ở toạ độ stage y xuống.

- **Thanh trễ HP** (`squ.a()` 0x1cfbc54, `squ.a(String,…)` 0x1cf75d0; giả lập `fix02/squ2.py`): khi bề rộng HP giảm, `g` = max(`g`, bề
  rộng cũ) và `s` = 12; tăng hay bằng thì giữ `g`, `s`; xong mỗi lần đặt, `g ≤ f` thì `g` = 0. Mỗi lần cập nhật: `s > 0` thì `s − 1`,
  không thì `g − 3`, `g ≤ f` thì 0. Vẽ khi `g > f`. 150 → 75: đứng 12 lần, rồi 147, 144, …, 78, rồi tắt. Remake `HudHpLag`, bước theo
  tick 40 ms của `GameTicker` (`HudTicks`).
- **Vùng chạm khung nhân vật** (`sql.a(II)` 0x1cccbe8): x 6…253, y 4…103, trừ x ≥ 80 và y ≥ 80 cùng lúc. Remake `HudInfoSpec.TapArea`,
  `TapNotch`, lọc bằng `HudLogic.InfoTapHits`.
- **Đặt lại khi đổi cỡ** (`sqag.a(FFZ)` 0x36a468c, giả lập 03/12 `captures/evidence-audit-play/fix/emu/ag.py`, 1068 × 500): màn ngang
  (`z` = `sqo.g` = false, `R` = 0) giữ vị trí hàm dựng: chém `L` (W − 205, 20) = (863, 380, 100, 100) y xuống, đổi mục tiêu `M` (W − 100, 120)
  = (968, 336), nhảy `N` (W − 206, 129) = (862, 299), joystick `sqct.a(0, 0, W, H, 199, 122)` (tâm 199, 378); bốn nút và hai ô chéo `moveBy(0, 8)`
  so với hàm dựng (joystick 114 → 122). Các giá trị (936, 340), (992, 288), (102, 364) là nhánh dọc `z` = true. Remake giữ nguyên.
- **Dòng FPS** (`com.g.t.sqdo`, `lb-while-bd-14`): hộp Label `pack()` rồi `setPosition(10, 10)` (y lên, `sqdo` hàm dựng; `act` 0x3826f54 gọi
  lại `pack()`). Remake đặt ô chữ (11, 472, 260, 19) theo nét chữ đo trên ảnh (mép trái 11, đáy 490). ❓ Đổi từ hộp Label (10, 10) ra chỗ nét
  chữ cần số đo phông `chelthmbd14` (lề trái, đường chân), chưa giả lập; giữ giá trị đo.
- **Joystick** (`sqct`): tâm nghỉ (199, 378), neo trái-dưới (y lên 122); núm đi xa nhất 0,3 × 175 = 52,5; vùng chết 0,06 × 175 = 10,5;
  vùng chạm rộng W/2 − 85, cao H/2 (`sqct.b`, `sqct.c`). **Vòng nổi** (`sqcu.touchDown` 0x37acbe8, verify 02-72): chạm cách tâm hiện
  tại ≤ 1,8 × 52,5 = 94,5 thì giữ tâm, xa hơn thì dời tâm tới chỗ chạm, kẹp trong [87,5; W − 87,5] × [87,5; H − 87,5] (toạ độ stage y
  lên); nhả (`touchUp` 0x37b21bc) thì về (199, 122). Remake `HudControlsSpec.Stick` (`FloatBeyond`, `FloatHalf`, `RestUp`),
  `Stick.Float` (Core), `VirtualJoystick.Recenter` / `PressAt`; `HudStickArea` đặt rộng W/2 − 85 và cao H/2 theo `Bu.StageSize`.
- **Chế độ 4 nút**: tâm (199, 378), (133, 444), (265, 444), (199, 444); hai ô chéo (105, 350) và (227, 350) 66 × 66, trong suốt, nằm
  dưới các nút. `sqaq.touchDown` (0x36a0df8, giả lập `fix02/aq.py`) nhấn phím −1 (lên) rồi −3 (trái) hay −4 (phải), `touchUp` nhả cả
  hai: ô chéo là lên + trái / lên + phải.
- **Cụm phải**: nền tên map và nền hàng sự kiện là NinePatch lề 4 (`HudClusterSpec.DimSlice`); tên map cắt "..." ở rộng 142 từ
  x = W − 146, căn giữa (`HudLogic.Ellipsize`, cùng cách cắt với tên trong khung nhân vật); ô Khu (W − 150, 52) 150 × 26; mũi tên
  `menu-tamgiac2` (124, 10) 14 × 10 trong ô, **chỉ vẽ khi `j()`**; chữ "Khu N" tâm W − 82 khi có mũi
  tên, W − 75 (giữa ô) khi không (`sqfq.a11` 0x3935018–0x3935174, verify 02-51/52; `HudClusterSpec.Zone.TextNoArrow`); chấm thư
  (W − 318, 12) 14 × 14; chấm Phúc lợi (x icon + 32, 86) 14 × 14. Tên map cỡ **16** (`sqey.I` = regular16; nhánh gọn `X == 38` dùng
  `sqey.y` regular14), `HudClusterSpec.MapNameSize`; chỗ dọc còn mở (cần line height regular16).
- <a id="nút-nạp-ẩn"></a>**Nút nạp ẩn** (xác minh lần 3, 02/12): `sqfq.a(F,F,Z)` 0x393bd68 đặt `S = sqfq.e()` (0x391806c,
  `IapController.gI().a()`). Giả lập layout 0x39198f0 (`captures/evidence-fixv3/s/fqlay_s01.out`, chạy lại `fqlay_s0.py`/`fqlay_s1.py`):
  S = 1 → thư local −50 (stage 718), nạp 0 (768); S = 0 → ô nạp rỗng (0, 0, 0, 0), thư local 0 (stage 768). Chấm đỏ theo badge 0x393544c
  ở (thư.x + 44 − 14 + 2, thư.y − 2): (750, 12) hoặc (800, 12). Unity: cờ `HudState.TopUp.Button` (mặc định true vì chưa có nguồn cho
  `IapController.a()`); `HudCluster.Show` ẩn nút nạp và đặt thư, chấm theo `HudLogic.MailX/MailDot` (`HudClusterSpec.Round.MailXNoTopup`,
  `DotDx`, `DotDy`).
  **Tắt nạp (project, 04/12):** máy chủ chưa có nạp nên `HudState.TopUp.Enabled` mặc định false (như `IapController.a()` = 0) và ẩn mọi
  lối vào Nạp Lượng: nút Nạp trên HUD (`HudLogic.TopUpShown` = `TopUpEnabled && TopUpButton`, thư dời sang 768), mục "Nạp Lượng" trong
  Menu (BXH lùi vào cột 2), nút + cạnh Xu và Xu khóa ở Bản thân, tab "Nạp đầu" của Phúc lợi; đập trứng thiếu Xu chỉ báo
  "Bạn không đủ Xu để đập trứng" (`ItemActionSpec.OpenFee.NoXuNoTopUpText`) thay cho câu hỏi nạp. Lệnh dev `nap` vẫn mở được cửa sổ;
  mock (`Editor/UiMock.Hud.cs`) bật cờ để so với game gốc.
- <a id="nút-nạp-kim"></a>**Nút Nạp Kim (project, 14/12, đổi tên từ Donate 24/12, game gốc không có):** nút tròn `ui/btn_donate` (viên Kim `m-kim` vẽ lại
  cho nét, dấu cộng đỏ góc trên phải như nút Nạp; đế vàng của nút Nạp, lòng bớt vàng; `design/icon-art/nap_kim.py`), chỉ hiện khi `HudState.DonateButton` (server bật cho nền tảng đang chạy, gói
  DonateButton: [luật](../../game-server/docs/rules/donate.md#nút-nạp-kim-trong-game)). Ngang: đứng ô của nút Nạp (768), Thư về
  chỗ gốc 718 (`HudLogic.TopUpSlotTaken`); nếu nút Nạp cũng hiện thì nút này sang bên trái Thư (668). Menu: mục Nạp Kim (`i-donate`, cùng viên Kim và dấu cộng, không đế) ở nhóm
  Thương quán, hiện cùng điều kiện với nút; khi hiện thì mục Nạp Kim trong ứng dụng (IAP, cùng tên) không hiện. Dọc: bên trái Thư là khung máu nên đứng ngay dưới Thư (262, 44); có nút Nạp thì bên phải nút Nạp (331, 4). Bấm
  (nhấc tay mới tính, khác các nút cùng cụm) thì mở cửa sổ Nạp Kim (`DonateWindow`, số đo `HudDonateSpec`): lời trên cùng (cách nạp; đợt khuyến mại đang được hay tỉ lệ Kim; rồi các mốc tặng thêm cao hơn đợt khuyến mại, từ thấp lên cao, nối nhau tới hết bề ngang thì xuống dòng), các mức gợi ý (mỗi thẻ ghi số tiền và số Kim kèm viên Kim `m-kim`; mức có tặng thêm thì nhãn đỏ "+N%" ở góc trên phải), ô nhập số
  khác (dưới mức tối thiểu hay sai bước thì dòng nhắc đỏ và ẩn mã; số hợp lệ thì dòng nhắc thành "Nhận N [Kim] (tặng X%)" ngay dưới ô), mã VietQR dựng trên máy, dưới mã số tiền và "Nhận N [Kim]" (`DonateInfo.Kim`: % tặng là của đợt khuyến mại nếu cao hơn mốc, không thì của mốc, giống `quote` của server; theo đuôi Kim của gói DonateInfo; server cũ không gửi thì không ghi Kim, không nhãn %), ngân hàng, số tài khoản, chủ, nội dung,
  nút Chép; nút Lưu ảnh QR (`PhotoSaver`: Android, iOS vào thư viện ảnh, máy tính vào Pictures/ThapNhiSuQuan; Android 7–9 và iOS hỏi
  quyền lần đầu). Ngang hai cột 650 × 484 (cao thêm khi quá 6 mức hay lời trên cùng nhiều dòng; lời đo bề ngang chữ để xếp bậc thưởng và đếm dòng ngắt), dọc xếp chồng rộng 460. Quản trị lưu cấu hình lúc đang mở: hỏi lại server,
  giữ số tiền đang chọn; tắt nút thì đóng. Offline luôn ẩn. Mock `hud-donate`, `hud-donate-menu`, `hud-donate-window`, `hud-donate-typed`.
- <a id="mũi-tên-ô-khu"></a>**Mũi tên ô Khu** (xác minh lần 2, 01/12): `sqfq.j()` (0x39304c0, giả lập) = `sqae.a().o() == null &&
  !sqai.a(sqm.b(), squd.d)`. `com.mh.ad.sqai.a(sqm, mã)` (0x2241acc) = `sqm != null && sqm.a(mã)`; `com.mh.ad.sqm.a(int)` (0x21eea9c,
  giả lập) là "mã có trong mảng `p`" (p = {5, 7, 9}: 5, 7, 9 → true, 8, 0 → false; p rỗng → false). `sqm` dựng từ gói cấu hình
  của máy chủ (`sqm.a(com.mh.x.sqm)`), `squd.d` là mã bản đồ hiện tại, chuỗi đi kèm `sqai.d` = "Không thể đổi khu ở nơi này".
  Unity: `HudLogic.ZoneArrow(HudState.Frame.SpecialScene, HudState.Zone.NoZoneMaps, mã)` tính lại trong `WorldHud.Show` mỗi lần đổi bản đồ.
  Từ 07/12 (giao thức 10) `NoZoneMaps` lấy từ gói Config sứ quân (`ClanConfig.FixedMaps` + `CampMap`, = M26, M27, M28) trong
  `WorldScreen.ApplyZoneLabel`; chữ trong hộp ở đó theo `sqai.a(sqm, map, zone, name)` ([21-doanh-trai](events/21-doanh-trai.md#hộp-khu)).
  **Còn mở:** `SpecialScene` (= `sqae.a().o()` khác null, kiểu `com.mh.ad.sqd`) chưa có nguồn; nghĩa của `com.mh.ad.sqd` chưa đọc.
- **Hàng sự kiện** (verify 02-56/57/60): số icon n = 4 mặc định, 5 khi cờ `P` = `com.mh.a.sqh.b()` bật (`sqh.d` khởi −1 ở clinit
  0x19ebc30, máy chủ đặt 1); ô bỏ là ô thứ năm (Tự động). Bề rộng `G.width` = 54n + 10 (226 với 4, 280 với 5): icon i ở
  x = W − 54 − (n − 1 − i)·54, nền (W − w, 82, w, 64), mũi tên thu (W − w − 26, 82, 26, 40), khoảng thu = w. Remake
  `HudState.Frame.QuickRowFull` (mặc định tắt), `HudClusterSpec.Row.Width/IconX/Backing/Toggle`, `HudCluster.LayoutRow` tính lại khi n đổi.
- **Thu hàng / bảng nhiệm vụ** (`sqfd`): `q` chạy thẳng 0 ↔ 1 trong 0,25 s theo hướng (`a(F)`), vị trí theo `c = 1 − (1 − q)²` cả
  hai chiều (`c()` 0x38eafb8, giả lập `fix02/fd2.py`): mở nhanh rồi chậm, thu chậm rồi nhanh. Hàng dời w·(1 − c) (w = 54n + 10), bảng nhiệm vụ dời
  −(1 − c)·(260 + lề trái). Remake `HudSlide` (`open`, `closed`, `Progress`).
- **Bảng nhiệm vụ**: nền `ui/dim_overlay` lề 4 ở (26, 179) 234 × 106, trong nhóm thân `k` nên trượt theo (`sqeb.l` 0x3879e04 thêm vào
  `k`, `sqeb.act` dời `k`); mũi tên (0, 179); chữ "Đang tìm đường..." GOLD khi đang tìm đường (`HudState.Quest.PathFinding`,
  `WorldHud.SetPathFinding`), không thì "Ấn để tìm đường" xám. Từ 03/12 cờ do `QuestPathDriver` đặt khi bắt đầu/dừng tìm đường
  ([quest-pathfind](quest-pathfind.md)); mock vẫn đặt được.
- <a id="chạm-bảng-nhiệm-vụ"></a>**Chạm bảng nhiệm vụ** (checklist 02 #67, REA tĩnh 03/12, `captures/evidence-static-rea/sr-hud/s/ec_click.py`,
  `ef_click.py`, `ee_a3.py`). Thân `sqee` (jadx: `setBounds(rộng mũi tên, 0, sqeb.g − rộng mũi tên, 106)`) phủ đúng nền (26, 179)
  234 × 106. Tìm đường do `ClickListener` `sqec` trên cả `sqeb` (`clicked` 0x3849db4): bỏ qua khi đích nằm trong nhóm tab `sqeg`
  (`isDescendantOf` 0x384a9a8), và chỉ gọi `sqeb.j()` (tìm đường, `b(sqeb)` 0x3887404) khi tab đang chọn `s` = 0 (`a(sqeb)` 0x3887148
  đọc `s`; tab 0 "Chính", 1 "Phụ" theo `sqdz` clinit 0x38455d4). Giả lập: `s` = 0 và ngoài tab thì tìm đường; `s` = 1, 2, −1 hay trong tab
  thì không. `sqee` có `ClickListener` riêng `sqef` (0x384da44) chỉ cho ô biểu tượng nhỏ gần (200, 6…34) y lên trong thân (`sqee.a3`
  0x384f50c), gọi `com.mh.t.sqb.d` rồi `com.g.m.sqe.c()/d()`. Đó là nút của tab thứ ba "Đấu" (Đấu Trường, REA 03/12 nhóm ui-a): `sqee.draw`
  0x3850a2c vẽ "Đang tải...", "Đạt cấp 30 để báo danh Đấu trường", "Hôm nay" N/3 và nút cao 22 trên `quest-tab-active`/`quest-tab-inactive`;
  `sqef.clicked` gửi Báo danh (`sqe.c()` → `com.mh.t.sqi.a()`) hay Rời hàng (`sqe.d()` → `sqi.b()`). Bản 1.2.0 (vị trí, phông, màu, trạng thái, đồng hồ): [Tab "Đấu"](#tab-đấu). Tab "Đấu" chỉ có khi `sqeb.y`
  (`sqeg.a()` trả 3 tab, không thì 2): `sqeb.h()` 0x38708a8 đặt `y = (squd.d == 28)` rồi `com.g.m.sqe.b()` xin thông tin Đấu Trường
  (`sqi.c()`). Map 28 là M29 Đấu Trường ([20-dau-truong](events/20-dau-truong.md), DT1 04/12). Remake (05/12): đã dựng theo bản 1.2.0, xem [Tab "Đấu"](#tab-đấu). Remake:
  `HudQuestSpec.Tap` = (0, 29, 260, 106) trong thân (trước 03/12: (26, 29, 234, 77)), `HudQuest` chỉ phát `PathFind` ở tab Chính.
  **Mũi tên và dải dưới nó** (`sqeb.e` 0x38657c0, `sqeb.f` 0x38688e4, `sqed.touchDown` 0x384b244; giả lập
  `captures/evidence-static-rea/sr-hud/s/ed_td.py`): `sqec` gắn vào nhóm `k` (`addListener` 0x3868108), `k.setSize(sqeb.getWidth(),
  sqeb.getHeight())` = 260 × 106 ở (0, 0), nên chạm dải x 0–26 dưới mũi tên (đích là `k`) cũng tìm đường. Mũi tên `m` (`sqh.z`
  `menu-tamgiac`, 26 × 40, `setPosition(·, 106 − m.h)`) và `n` (ẩn) là con của `sqeb`, `toFront()` sau `k` (0x38683d8): chạm mũi tên thì
  đích là `m`, sự kiện đi lên `sqeb`, không qua `k`, nên không tìm đường. `sqed` gắn vào chính `sqeb` (0x386b564) và thu/mở bảng
  (`sqfd.a(Z)`, âm `sqlr.c`, `sqeb.e`) khi `0 ≤ x ≤ m.h` và `106 − m.h ≤ y ≤ 106` (y lên; giả lập: (10, 66) có, (10, 65,9) không, (40, 90)
  có, (41, 90) không, (−1, 90) không). Đổi ra toạ độ remake: vùng thu/mở (0, 29, 40, 40) = `HudQuestSpec.ToggleZone`; phần x 26–40
  (`ToggleEdge`) nằm trên thân `sqee` nên chạm ở đó vừa thu/mở vừa tìm đường (khi bảng đang mở, tab Chính). Remake: mũi tên `Toggle` chỉ
  thu/mở; nút ẩn `ToggleEdge` thu/mở rồi tìm đường nếu bảng đang mở và ở tab Chính.
  **Lúc nào** (REA 03/12, `sqed.touchDown` trace): `sqed` thu/mở ngay trong touchDown (`sqfd.a(Z)` 0x384cbf0) rồi trả true (0x384d48c, chỉ
  thêm tiêu điểm chạm, không `stop()` sự kiện), còn `sqec` là `ClickListener`, tìm đường lúc nhả. Remake (03/12): mũi tên và `ToggleEdge`
  thu/mở bằng `Hu.Down` (chạm xuống); `ToggleEdge` tìm đường lúc nhả nếu lúc chạm xuống bảng đang mở và ở tab Chính. ❓ `ClickListener` của
  `sqec` chỉ bắn khi chỗ nhả còn trong ô vuông chạm theo toạ độ của `k`; bảng trượt đi trong lúc giữ thì nhả chậm có thể không tìm đường
  (cần biết `sqfd` dời `k` thế nào), remake luôn tìm đường.
- **Lúc chờ hộp đối đầu**: chỉ ẩn nhóm `sqlf.p` (nhiệm vụ, cụm phải, nút điều khiển, chat và nút chat: `WorldHud.SetPlayVisible`);
  khung nhân vật, dòng 18+ (x 254), thẻ mục tiêu và dòng FPS vẫn hiện. Màn dọc thì dòng FPS lên góc trên trái (10, 53) khi nhóm này ẩn
  (`sqdo.a()`, [battle-screen](battle-screen.md#dòng-fps)).
- <a id="chạm-ngoài-khung-chat"></a>**Chạm ngoài khung chat** (REA 03/12, giả lập `captures/evidence-audit-play/fix/emu/bb.py`):
  `sqba.setStage` (0x370612c) gắn `sqbb` làm capture listener của stage. `sqbb.touchDown` (0x36ec490): đích `getTarget()` (0x36ec6c8);
  đích là chính khung `sqba` hay con của nó (`isDescendantOf` 0x36ed200) hoặc là nút chat `sqlf.r` (`com.g.t.sqci`) thì bỏ qua; khung đang hiện
  (`isVisible` 0x36ed370) thì `sqba.b()` (0x36ed7d4) ẩn khung; đích null cũng đóng. Luôn trả false (0x36ec524…0x36ec540), nên vật bị chạm
  vẫn nhận touchDown như thường (chạm nút khác thì vừa đóng chat vừa bấm nút đó). Remake (03/12): bỏ tấm `Button` trong suốt toàn màn;
  `HudChat.OutsideTap` dò chạm xuống mỗi khung (`EventSystem.RaycastAll`, vật trên cùng) rồi `HudChat.ClosesOn` (ngoài `Panel` và ngoài
  nút chat thì đóng). Test `PlayAuditFixTests.Chat_closes_on_outside_touch_down_and_keeps_the_target`.
- **Khung chat nhỏ** (`sqba.layout` 0x3700fd8, giả lập `fix/emu/ba.py`, 464 × 174, y xuống): danh sách (10, 4, 404, 112), nút mở rộng
  (420, 6, 36, 36), kênh (10, 130, 76, 24), ô nhập (92, 120, 312, 44), gửi (410, 120, 44, 44). Remake `HudChatSpec` (sửa 03/12 ô nhập,
  danh sách, nút mở rộng).
- **Khác game gốc (yêu cầu người dùng 03/12):** remake **bỏ dải 18+** (`ui/x1/age_banner`, x 254) khỏi màn bản đồ, và thêm chữ
  **phiên bản** `v` + `Application.version` ở góc dưới-phải (`WorldHudSpec.Version`, mép phải 11, đáy 491, cỡ 14 trắng viền như dòng FPS).
  Màn đăng nhập và tạo nhân vật vẫn giữ dải 18+.
- Nút chat x = max((W − 464)/2 − 52, 305), y 438, 44 × 44 (`sqci.act` 0x377981c, `sqba.a8` 0x3700470; verify 02-78): chỉ đổi khi
  W > 1178. Remake `HudLogic.ChatButtonX`, `HudLiveX` đặt lại mỗi khung.
- <a id="cỡ-stage"></a>**Cỡ stage** (`sqo.a6` 0x25b5e28, `sqo.a12` 0x25b8fa8; verify 02-34): nền ngang di động 960 × 500 (ExtendViewport
  tối thiểu). 500·w ≥ 960·h → (⌊500w/h⌋, 500), không thì (960, ⌊960h/w⌋), chia nguyên. 2307 × 1080 → 1068 × 500, 722 × 367 → 983 × 500,
  1400 × 700 → 1000 × 500, **1920 × 1080 → 960 × 540**. Remake `StageSize.Of` / `Bu.StageSize` (`HudStageSpec.MinWidth/MinHeight`);
  `StageCanvas` đặt chiều cao tham chiếu của canvas = H × 1,2 nên một đơn vị stage vẫn là 1,2 đơn vị canvas; `SafeInset`, lề trái bảng
  nhiệm vụ đổi px ra đơn vị stage theo H. Phần lẻ mà ExtendViewport thêm vào bề rộng (2340 × 1080 → 1083,46) không làm.

<a id="tab-đấu"></a>

### Tab "Đấu" của bảng nhiệm vụ (Đấu Trường, game 1.2.0)

REA tĩnh ngày 05/12 trên `libgdx-flashds.so` của 1.2.0 (`captures/apk-1.2.0-vc10`). Cách làm theo [REA](../../.claude/skills/mock-ui/REA.md): giả lập JNI bằng unicorn, bảng tên ảnh `sqh` chạy từ clinit, số đo phông lấy từ `assets/msdf/*.fnt`. Đoạn `sqee.draw` 0x3850a2c ở trên là bản 1.1.2. Bản 1.2.0 đổi tên lớp, và dòng "Hôm nay" N/3 thành 3 chấm. Gói và luật xem ở [20-dau-truong](events/20-dau-truong.md#giao-diện-rea).

**Lớp (1.2.0)**

| Vai trò | Lớp / hàm | Địa chỉ | Nguồn |
|---|---|---|---|
| Khung bảng nhiệm vụ | `com.g.v.sqef`: rộng 260, màn dọc (`sqo.g`) 240; đặt ở (0, `sqfs.f` − 285) y lên | — | Java |
| Thân tab Đấu | `com.g.v.sqei.draw` (`draw5`) | 0x3a91a6c | giả lập |
| Bounds thân | `setBounds(rộng mũi tên, 0, sqef.g − rộng mũi tên, 106)`: ngang (26, 0, 234, 106), dọc 214 rộng | — | Java |
| Dữ liệu tab | `com.mh.u.sqa`, giữ trong static `com.g.m.sqe.b` (null thì đang tải) | — | Java + giả lập |
| Đọc gói | `com.mh.u.sqa.a(sqn, long)` | 0x1f9788c | giả lập |
| Chữ và luật | `com.mh.u.sqb` (hằng: map 28, 3 trận/ngày, 15 trận/tuần) | bảng dưới | giả lập |
| Toạ độ chữ | `com.mh.p.sqv.b(font, y)` (`b5`) / `a(font)` (`a6`) | 0x1d83504 / 0x1d838f8 | giả lập |

Dữ liệu `sqa` (thứ tự đọc B, I, B, I, I, S, S, J, J): `a` trong hàng chờ, `b` số giây đã chờ (i32), `c` bậc (u8, 1–4; 0 = dưới cấp), `d` điểm, `e` hạng, `f` trận hôm nay (i16), `g` trận tuần (i16), `h` giờ mở, `i` giờ đóng (ms), `j` giờ máy nhận gói (`System.currentTimeMillis` lúc đọc).

**Hàm chữ `com.mh.u.sqb`** (đối chiếu từng hàm native với khai báo Java, giả lập từng hàm):

| Hàm | Địa chỉ | Kết quả |
|---|---|---|
| `a(sqa)` | 0x1f98ee4 | true khi `c` == 0 (dưới cấp) |
| `a(sqa, now)` | 0x1f99214 | đang mở khi `h` ≤ now < `i` |
| `a(sqa, J, Z)` | `a4` | tiêu đề dài/ngắn: mở "Đấu Trường đang mở" / "Đang mở"; đóng "Đấu Trường đóng" / "Đã đóng" |
| `c(sqa, J)` | 0x1f99fd4 | chữ phải: đóng "mở lúc HH:MM" (giờ `h`, định dạng `com.mh.sqtx`); mở "còn mm:ss" = `i` − now |
| `a(sqa, Z)` | 0x1f9be08 | "Bậc 30-50" / "51-100" / "101-150" / "151+" + ", hạng N"; `e` ≤ 0 thì ", chưa xếp hạng" (dài) hoặc bỏ (ngắn); `c` ngoài 1..4 thì "Bậc ?" |
| `c(sqa)` | `c8` | ô ảnh bậc `c` − 1, ngoài 1..4 thì −1 |
| `a(int)` / `b(int)` | `a9` / `b19` | "1.000 điểm", nhóm nghìn bằng "." |
| `d(sqa)` | `d10` | số chấm sáng = clamp(`f`, 0, 3) |
| `b(sqa, Z)` | `b12` | "Tuần N/15 trận" (dài) / "Tuần N/15" (ngắn) |
| `f(sqa)` | `f13` | đủ tuần khi `g` ≥ 15 |
| `e(sqa, J)` | 0x1fa1598 | dòng dưới (bảng trạng thái) |
| `a(J, J)` | `a16` | ngày: "hôm nay", "ngày mai", "thứ Hai" … "Chủ nhật", + ", dd/MM" |

**Bố cục** (thân ở gx = 26, rộng w = 234, y lên trong thân 0–106). Đổi ra y xuống trên màn ngang: y↓ = 285 − y (nền bảng ở y↓ 179). Tâm dòng = 106 − `e[i]`, `e` = {14, 37, 59, 86}: 92, 69, 47, 20. Lề trái gx + 6 = 32, mép phải gx + w − 6 = 254. y của chữ = `sqv.b(font, tâm dòng)`: `chelthm16` cộng 10, `chelthm14` làm tròn tâm + 9,25. `sqv.a` lấy glyph '0' (yoffset, height × scaleY), không có thì capHeight. Phông: `sqez.r` = chelthm16, `sqez.q` = chelthm14, `sqez.t` = chelthmbd14 (viền đen 0,1). Ảnh vẽ bằng `sqj.a(batch, sqc, x, y, 0)` (góc dưới trái, y lên).

| Dòng | Phần | Ảnh / phông | Màu | Vẽ ở (x, y lên, căn) | Cỡ |
|---|---|---|---|---|---|
| 0 (tâm 92) | Tiêu đề | `sqez.r` | GOLD | (32, 102, trái) | — |
| 0 | Chữ phải "mở lúc" / "còn" | `sqez.q` | đóng: xám Color(0.82, 0.82, 0.82, 1) (`sqef.v`); mở: xanh Color(0.45, 0.95, 0.35) (`sqei.h`) | (254, 101, phải) | — |
| 1 (tâm 69) | Khiên bậc | `ld_rank_{c}` (`sqh.ce[c−1]`) | — | (32, 57) = tâm − 12 | 24 × 24 |
| 1 | "Bậc …, hạng N" | `sqez.q` | WHITE | (60, 78, trái) | — |
| 1 | Điểm | `sqez.q` | GOLD | (254, 78, phải) | — |
| 2 (tâm 47) | "Hôm nay" | `sqez.q` | WHITE | (32, 56, trái) | — |
| 2 | 3 chấm | `ld_pip_on` (`sqh.cf`) cho `f` chấm đầu, còn lại `ld_pip_off` (`sqh.cg`) | — | x = 32 + W("Hôm nay") + 6 + 18k, y = 41 (tâm − 6). Giả lập: 94, 112, 130 | 12 × 12 |
| 2 | "Tuần N/15[ trận]" | `sqez.q` | WHITE; xanh (0.45, 0.95, 0.35) khi `g` ≥ 15 | (254, 56, phải) | — |
| 3 (tâm 20) | Dòng dưới | `sqez.q` | theo trạng thái (bảng dưới) | (32, 29, trái) | — |
| 3 | Nút | NinePatch `sql(sqh.bn = quest-tab-active 104 × 22, 20, 20, 9, 0)` cho Báo danh, `sqh.bo = quest-tab-inactive` cho Rời hàng | — | (179, 9, 75, 22): mép phải 254, y = tâm − 11 | 75 × 22 |
| 3 | Chữ nút | `sqez.t` | WHITE | (217, 29, giữa) | — |

Cuối hàm: `setColor(WHITE)` cho `sqez.q`, `sqez.r`, rồi `batch.setPackedColor` trả màu cũ.

**Trạng thái** (giả lập từng cảnh, `now` và gói lấy theo ảnh `p22`/`p76` của DT5):

| Trạng thái | Điều kiện | Dòng 0 | Dòng 1–2 | Dòng 3 |
|---|---|---|---|---|
| Đang tải | `com.g.m.sqe.b` null | "Đấu Trường" GOLD `chelthm16` | dòng 1: "Đang tải..." xám (32, 78) | — |
| Dưới cấp | `c` == 0 | tiêu đề + chữ phải như thường | dòng 1: "Đạt cấp 30 để báo danh Đấu trường" WHITE ở (32, 78); không khiên, không chấm, không tuần | đóng: "Phiên kế: …" xám; mở: trống; không nút |
| Đóng | ngoài [`h`, `i`) | "Đấu Trường đóng"/"Đã đóng" + "mở lúc 20:00" xám | đủ | "Phiên kế: thứ Hai, 07/12" xám (0.82); **không nút** |
| Mở, chưa vào hàng | trong [`h`, `i`), `a` = 0 | "Đấu Trường đang mở"/"Đang mở" + "còn 35:46" xanh | đủ | "3 trận / ngày nhận thưởng" xám (0.82); nút "Báo danh" trên `quest-tab-active` |
| Trong hàng chờ | mở, `a` = 1 | như trên | đủ | "Tìm đối thủ... m:ss" xanh (0.45, 0.95, 0.35); nút "Rời hàng" trên `quest-tab-inactive` |

Nút chỉ có khi đang mở và bậc hợp lệ. Có một nhánh chưa đi tới vẽ NinePatch `com.d.sqk.aA` cao 22, lệch −11 (xem Còn mở; remake không vẽ, [Suy luận](#suy-luận-tab-đấu)).

**Đồng hồ**: "Tìm đối thủ... m:ss" = `b` + (now − `j`)/1000 giây, vẽ lại mỗi khung (draw đọc `System.currentTimeMillis`). Giả lập: `b` = 0 nhận cách 5 s → 0:05; `b` = 12 → 0:17. "còn mm:ss" = (`i` − now) đếm lùi; "mở lúc HH:MM" là giờ `h`. Vậy server chỉ cần gửi lại `0x69` khi đổi trạng thái, không phải mỗi giây.

**Chọn dài/ngắn** (giả lập đổi bề rộng):

- Tiêu đề: dùng bản dài nếu W(dài) + 8 + W(chữ phải) ≤ w − 12, không thì bản ngắn. Thử ở w = 234 (ngưỡng 214) và w = 200.
- Dòng bậc: bản dài nếu W(dài) + 6 + W(điểm) ≤ w − 40 (188 ở w = 234). Thử với điểm rộng 40, 60, 90 (bản dài dài nhất 148, 128, 98). Khi đã có hạng, bản ngắn giống bản dài, nên hai chữ có thể đè nhau (thấy ở `p22`, `p76`).
- Dòng tuần (giải 05/12, `arena/st6.py`: thay hàm đo chữ cho "Hôm nay" và "Tuần N/15 trận"): bản dài nếu W("Hôm nay") + 6 + 18 · 2 + 12 + 14 + W(dài) ≤ w − 12, tức cuối chấm thứ ba + 14 + W(dài) ≤ mép phải. Ở w = 234: W("Hôm nay") = 56 thì dài tới W = 98, ngắn từ 99; W("Hôm nay") = 40 thì dài tới 114, ngắn từ 115. Khớp `p20`/`p22` ("Tuần 7/15 trận") và `p76`, `auto/202752.jpg` ("Tuần 13/15", "Tuần 12/15"). Chỉ thử ở w = 234.

**Đồng hồ, ngày** (giả lập 05/12, `arena/st1.py`–`st5.py`):

- "còn" = ⌈(`i` − now) / 1000⌉ giây: 1 500 ms → "0:02", 999 và 600 ms → "0:01"; hết giờ (now ≥ `i`) là trạng thái đóng. Phút không đệm số 0 ("5:03", "0:59", "35:47"); từ một giờ là h:mm:ss ("2:30:30").
- "Tìm đối thủ..." = `b` + ⌊(now − `j`) / 1000⌋: 999 ms → "0:00", 1 000 ms → "0:01"; `b` = 605 → "10:05", 3 600 → "1:00:00", 3 599 + 999 ms → "59:59".
- Giờ "mở lúc HH:MM" và ngày "Phiên kế" theo giờ Việt Nam cố định: `com.mh.sqtx` cộng `a` = 25 200 000 ms (UTC+7), không theo múi giờ máy.
- "Phiên kế": cùng ngày "hôm nay", ngày sau "ngày mai", ngày khác "thứ X, dd/MM" (`sqb.r` = {"Chủ nhật", "thứ Hai", …, "thứ Bảy"}); bậc `sqb.q` = {"30-50", "51-100", "101-150", "151+"}.
- Remake, khác game gốc (game gốc tin hẳn giờ máy) [project đặt]: "now" là giờ máy cộng một độ lệch ước từ gói (`ArenaTab.ClockOffset`,
  `ArenaTab.ServerNow`; gói không mang giờ server). Giờ máy lúc nhận (`j`) khớp cờ "đang mở" (byte cuối) thì không chỉnh. Không khớp thì
  dời tới lúc gần nhất khớp cờ: server báo mở mà máy trước giờ mở → giờ mở; máy quá giờ đóng → ngay trước giờ đóng; server báo đóng (giờ
  của phiên kế) mà máy trong khung đó → ngay trước giờ mở. Trạng thái, nút, "còn", ngày "Phiên kế" theo giờ đã chỉnh; "Tìm đối thủ..."
  vẫn theo giờ máy trôi từ `j` [Suy luận].

<a id="hàng-tab-bảng-nhiệm-vụ"></a>
**Hàng tab của bảng nhiệm vụ (1.2.0)** (`com.g.v.sqek`, hằng ở `com.g.v.sqed`; giả lập 05/12, `arena/tab1.py`–`tab3.py`). Nhãn
`sqed.d` = {"Chính", "Phụ", "Đấu trường"}, nhãn ngắn `sqed.e` = "Đấu", phông `sqez.t` (chelthmbd14). Hằng: x đầu 30, khoảng 4 (`g`),
rộng tối thiểu 72 (`h`), lề 20 (`i`), cao 22 (`j`), lề hẹp 10 (`k`), rộng hẹp tối thiểu 48 (`l`). W là bề rộng chữ.

1. Lượt 1: rộng_i = max(72, ⌈W_i⌉ + 40).
2. Tổng = 30 + Σ rộng + 4(n − 1); quá bề rộng bảng (260 ngang, 240 dọc) thì lượt 2: rộng_i = max(48, ⌈W_i⌉ + 20).
3. Vẫn quá thì tab cuối đổi chữ "Đấu" và đo lại theo lượt 2.
4. Tab i ở x = 30 + Σ_{j<i}(rộng_j + 4), y lên 106, cao 22, chữ giữa round(x + rộng/2). Tab chọn vẽ `sqh.bn` (`quest-tab-active`), tab khác `sqh.bo` (`quest-tab-inactive`).

Kết quả: 3 tab ở 260 và 240: Chính (30, 55), Phụ (89, 48), Đấu trường (141, 93), khớp `p20`, `p22`. Ở 220: tab cuối "Đấu" rộng 48.
2 tab: Chính (30, 75), Phụ (109, 72), khớp `p05` (bản 1.1.2 là 30/72 và 112/72). So sánh là "quá" (>) hay "từ" (≥) chưa phân biệt
được (không có trường hợp bằng đúng); remake dùng >, xem [Suy luận](#suy-luận-tab-đấu).

**Thẻ đối thủ khi ghép được** là hộp VS `com.mh.sqdn` (1.1.2 `sqdm`, [battle-transition](battle-transition.md#hộp-đối-đầu-commhsqdm)), không phải lớp riêng:

- Hàm dựng PvP: `(sqcd, sqcd, Z, Z, I, sqfy)` (Java).
- Chỉ tạo ở `com.mh.sqlh.a(sqcd, sqcd, Z)` (`a25` 0x11a16d4, giả lập). Hàm này bỏ qua nếu hộp 191919 đang mở (khi đó chỉ gọi `i()`). Nếu không, nó:
  1. đóng hộp −241209 (`sqdp`, Xem thông tin) và −241249;
  2. `new sqdn(mình, đối thủ, true, z, 99030, this)`, rồi `.a(sqir)`;
  3. hiện bằng `com.f.sqa.a(sqfh, false)`, rồi `w()`;
  4. gọi ngay `sqdn.i()`, nên `B` = true từ đầu.
- Thời gian theo bảng 1.1.2: trượt 3 tick, `A` đếm 20 tick, đóng ở tick 22 (khoảng 0,9 s, tick 40 ms), rồi mở bàn cờ. `K` = 2000 là hạn chờ. Không có chạm nào đóng hộp: hộp tự đóng theo tick.
- Dòng 3 dưới tên là danh hiệu ("Đại Hiệp" ở `p45`). Tên lấy từ `D.b` / `C.c`, cắt ở 100. Nguồn chữ "Đại Hiệp" chưa lần (không
  phải tên món 723–726); remake ghi tên món danh hiệu đang đeo (`VsDialogView.TitleLine`), không đeo thì không có dòng 3.
- Nơi gọi: `com.f.sqa.b(sqcd, sqcd, Z, [B, [B, [B, I, B, B)` (`b47` 0x25dbc60, lối vào trận). Hàm này gọi `sqlh.a(sqcd, sqcd, Z)` ở 0x25dd154, còn nhánh kia gọi bản 9 tham số ở 0x25dd430. Vậy thẻ được tạo **lúc nhận gói vào trận `s2c/22`**, không phải trước đó (DT5 cũng có: `s2c/22` 20:28:00.045, ảnh `p45` 20:28:05). Điều kiện rẽ nhánh chưa chốt (Còn mở).

**Khiên ở dòng Danh sách trận** (`com.g.m.sqm.b(sqe)` `b5` 0x33dc08c, gọi `com.mh.u.sqj.a(sqe)` `a4` 0x1fbc6d8; giả lập 05/12):

| Dòng `sqe` | `sqj.a(sqe)` | Ảnh |
|---|---|---|
| `n` = 0 (khiêu chiến tự do) | 1 | `sqh.ci` = `ld_kind_free` 24 × 24 (tên trường đọc từ chuỗi `ci` / `Lcom/mh/r/sqc;` ở 0x33dc6f0) |
| `n` = 1, `o` = 1..4 | 2 | `sqh.ce[o − 1]` = `ld_rank_1` … `ld_rank_4` 24 × 24 (cùng khiên với dòng bậc ở tab Đấu) |
| `n` = 1, `o` = 0 | 0 | null (0x33dc694): không vẽ khiên |

`n` = (byte xếpHạng == 1), `o` = bậc khi `n` = 1 và 1 ≤ bậc ≤ 4, không thì 0 (hàm dựng `com.mh.u.sqe`, Java).

**Ảnh** (bảng `sqh` 1.2.0 chạy clinit 0x1de32b8; PNG có trong `games/Assets/GameAssets/unclassified/`):

- `ce` = `ld_rank_1..4` 24 × 24; `cf` = `ld_pip_on`, `cg` = `ld_pip_off` 12 × 12.
- `bn` = `quest-tab-active`, `bo` = `quest-tab-inactive` 104 × 22.
- `Y` = `ic_action_challenge` 28 × 28; `ci` = `ld_kind_free` 24 × 24; `cj` = `ld_list_empty` 160 × 96.
- `bR` `ld_mark_post`, `bS` `ld_mark_view`, `bT` `ld_mark_noskill`, `bU` `ld_mark_time`, `bV` `ld_icon_fame`, `bW` `ld_dot_watching`, `bX` `ld_dot_busy`, `bZ` `ld_icon_token`.
- Nền trận: `ck` `bkplay_arena`, `cl` `bkplay_arena_v`, `cp`/`cq` `bkplay_arena_noel(_v)`.

**Còn mở (tab Đấu)**: binary chưa trả lời, chưa có ảnh máy. Remake đã chọn giá trị cho từng mục, xem Suy luận ngay dưới.

- Hàm đo chữ thật `com.a.sqd.a(String)I` (0x70bb60) đi qua `com.a.sqa.c()` và kiểu chữ `com.b.sqa`, chưa giả lập trọn. Bề rộng trên đây dùng mô hình GlyphLayout: glyph đầu −xoffset·s − pad, glyph cuối (width + xoffset)·s − pad, pad = 3·s, s = cỡ/48. Mô hình này khớp `p22`/`p76`, còn xadvance thì không (131 + 84 > 214 chọn sai bản ngắn). Các ngưỡng dài/ngắn đúng theo công thức, nhưng bản nào được chọn còn tuỳ bề rộng thật.
- Nhánh `com.d.sqk.aA` (NinePatch cao 22) chưa đi tới trong giả lập.
- Điều kiện để `b47` vào nhánh thẻ VS (0x25dd154) thay vì bản 9 tham số (0x25dd430). Đã thử: giả lập với `f_()` = 1, đổi `z`, `sqlh.C()`, static `com.g.j.sqh.g`, `com.mh.b.sqa.i`, lần nào cũng đi bản 9 tham số. Chặn ở 0x25dd134–0x25dd154: `ldr x8, [x24, 0x420]; cbz` sang 0x25dd4d8 (ô ID JNI đã lưu, có thể chỉ là chỗ giả lập chưa có) và một phép thử trên `[x29, −0x48]`. Đường gói `s2c/1112` (`com.mh.sqps.e()`, hằng ở 0x18016f0) chưa lần.

<a id="suy-luận-tab-đấu"></a>

**Suy luận (05/12, tab Đấu)**: giá trị remake dùng khi binary và ảnh máy chưa chốt; đo được thì sửa theo số đo.

- Đo chữ: remake đo bằng phông của chính nó (`HudQuest.Measure`) rồi áp các công thức trên. [Suy luận] Lý do: chưa giả lập được
  `com.a.sqd.a`; mock ngang khớp bản dài/ngắn của `p20`, `p22`, `p76`, `auto/202752.jpg`.
- Hàng tab: "quá" là `>` (bằng đúng bề rộng bảng thì giữ lượt 1). [Suy luận] Lý do: game gốc không có trường hợp bằng đúng; `>` giữ
  tab rộng hơn, khớp ảnh ở cả 2 và 3 tab.
- Dòng tuần ở bảng dọc (w = 214): cùng công thức với w = 234. [Suy luận] Lý do: công thức chỉ phụ thuộc mép phải, không có hằng riêng
  cho bảng dọc.
- Nút Báo danh / Rời hàng rộng 75, cao 22, mép phải trùng mép chữ. [Suy luận] Lý do: số đo từ giả lập `sqei.draw`, chưa biết là hằng hay
  đo chữ; 75 vừa cả "Báo danh" và "Rời hàng" và khớp `p22`, `auto/202752.jpg` trong 4 px.
- Nhánh `com.d.sqk.aA`: remake không vẽ. [Suy luận] Lý do: giả lập chưa lần nào đi tới, ảnh máy cũng không thấy.
- "Đang tải..." xám 0,82 như chữ phải. [Suy luận] Lý do: chữ phụ của bảng đều xám 0,82; chưa giả lập riêng màu.
- Số chấm "Hôm nay" = số trận mỗi ngày server gửi (`daily_needed`), trong 1..5; server gửi 0 thì 3 như `sqb.b`
  (`ArenaTab.Pips`, `ArenaRankedSpec.MaxPips`). [Suy luận] Lý do: chữ "3 trận / ngày" và "Tuần N/15" đã lấy số từ server; chấm theo
  cùng số để không lệch khi đổi cấu hình. Trần 5 giữ chỗ cho "Tuần N/M" bản ngắn ở bảng ngang; thêm chấm thì dòng tuần đổi sang bản
  ngắn sớm hơn (`WeekFits` nhận số chấm). Với 4–5 chấm, bản ngắn ở bảng dọc có thể đè chấm cuối (cấu hình hiện tại 3 chấm).
- "Đạt cấp 30 để báo danh Đấu trường": quá bề rộng thân thì ngắt ở khoảng trắng cuối còn vừa, phần còn lại xuống dòng 2 (tâm y 88,
  cùng chữ trắng), cả ngang lẫn dọc (`ArenaTab.Wrap`). [Suy luận] Lý do: game gốc vẽ một dòng không giới hạn ở (32, 78) nên tràn mép
  bảng; dòng 2 trống ở trạng thái dưới cấp, ngắt dòng giữ cỡ chữ như các dòng khác.
- Khiên ở dòng Danh sách trận: giữ x 8 của remake. [Suy luận] Lý do: chưa giả lập `sqm.a4`/`a6`; mock `arena-matches` so với `p53`
  lệch ≤ 1 px.
- Hộp VS trận xếp hạng: đối thủ ở tấm trên, mình ở tấm dưới (như `p45`); dựng ngay lúc DuelStart; **HUD chơi và hộp thoại NPC đang
  mở vẫn hiện** (`WorldAttack.StartTransition` không gọi `SetPlayVisible(false)` khi `immediate`); thời gian của hộp như trận thường
  (22 tick). [Suy luận] Lý do: `p45` chụp 5 giây sau `s2c/22` vẫn thấy HUD; nguồn của `z` chưa lần.
- Tên trên hộp VS trận xếp hạng: tên đủ, không cắt "..."; tràn mép tấm (cách mép 8) thì thu nhỏ chữ, nhỏ nhất cỡ 10
  (`VsDialogView.NameFontFor`, `BattleVsSpec.NameEdge`, `NameFontMin`). Dòng danh hiệu (dòng 3) có từ giao thức 13 khi người đó đeo
  danh hiệu ([arena.md](../../game-server/docs/rules/arena.md#danh-hiệu)).
  [Suy luận] Lý do: `p45` hiện đủ "o0oBaoThano0o" (13 ký tự); game gốc cắt ở 100 theo phông của nó, phông remake rộng hơn nên cắt ở
  100 đã thành "o0oBaoT...".
- Khiêu chiến tự do giữ hộp VS cũ (chờ 10 tick, ẩn HUD, tên cắt ở 100). [Suy luận] Lý do: chưa có ảnh hộp VS khiêu chiến tự do trên máy.
- BXH: hàng tab lúc mở cuộn cho tab đang chọn nằm trọn, mép phải tab sát mép phải hàng (`HudChrome.TabScroll`, mọi hàng tab cuộn được);
  kéo tay vẫn tới đủ 4 tab. [Suy luận] Lý do: `p52-bxh` (mở lần đầu) đã thấy trọn tab "Đấu 151+" và tab đầu bị cắt bên trái.
- BXH chung: cột số cũng nhóm nghìn bằng "." ("1.012") như tab Đấu Trường. [Suy luận] Lý do: đồng bộ với `p52`; chưa chụp tab chung có
  số ≥ 1000, không test hay tài liệu nào ghi số trần.
- Báo danh từ tab: gói ArenaSignup (C2S 242) của remake, như `c2s/57 (0, "M29", 168)` gửi thẳng từ tab; điều kiện như dòng 0 trừ khoảng
  cách tới NPC; ngoài M29 báo "Chỉ báo danh được trong Đấu Trường" [Suy luận, câu chữ project đặt].
- Dòng "▼ Lôi Đài Quan" phía trên các tab ở `p20`/`p22`/`p45` không phải dòng của bảng nhiệm vụ: đó là tên NPC Lôi Đài Quan đứng ở mép
  trái màn cùng mũi tên nhiệm vụ trên đầu NPC (`com.mh.sqmk`, [quest-pathfind](quest-pathfind.md#mũi-tên-nhiệm-vụ)). Remake đã có
  (`QuestArrow`); mock M29 không đặt NPC ở đó nên không thấy. Bảng nhiệm vụ không thêm gì.
- DuelStart của trận xếp hạng (có ArenaMatchFound đúng đối thủ) không bao giờ làm client tự bỏ
  chạy: đang đánh trận khác thì bỏ qua gói (server huỷ trận vì người đó bận); vừa bỏ trận trước (chờ BattleEnd) hay đang chờ trả lời
  thách đấu thì giữ, về rảnh thì nhận (trận quái mở trước: server đã huỷ, bỏ); màn thế giới đang ẩn (màn kết quả trận trước) thì
  giữ (`PendingDuel`), màn hiện lại là mở (màn trận chạy nốt hoạt cảnh hết trận, vài giây). Màn thế giới đang hiện thì mở ngay
  (`WorldAttack.OfferDuel`), không chờ màn rảnh, vì đồng hồ lượt của server chạy từ lúc mở trận: cửa sổ HUD, khung chat, menu
  người chơi, hộp kết quả đang mở thì đóng; hộp VS khác còn trên màn (phiên trận đã ở Idle nên trận của hộp đó không còn) thì bỏ,
  không Flee; hộp thoại NPC vẫn hiện như ảnh DT5 `p45`. Chỉ giữ khi chưa có nguồn trận. [project đặt]
  Khiêu chiến tự do vẫn bỏ như cũ. [Suy luận] Lý do: server tính bỏ chạy ở lượt nào (kể cả trước lượt đầu) là bỏ trận, bị trừ
  điểm.
- Xếp hạng hay không là của phiên trận (`RemoteBattleSession.IsRankedDuel`, xét một lần lúc DuelStart tới; trận đang giữ vẫn là
  xếp hạng). Lúc xét, phiên trận lấy luôn ArenaMatchFound của đối thủ đó (`RemoteBattleSession.UseArena` →
  `RemoteArenaRanked.TakeMatch`, nối ở Services), nên không phụ thuộc màn nào gắn trước: màn thế giới gắn phiên trận rồi mời lại
  DuelStart đang giữ thì ArenaMatchFound cũng đã bị lấy, khiêu chiến tự do sau đó với cùng đối thủ không bị coi là xếp hạng. Màn
  thế giới (`OnShow`) gắn Đấu Trường xếp hạng trước phiên trận. Màn thế giới hiện lại mời lại trận đang giữ thì vẫn mở hộp VS xếp
  hạng, không Surrender. Màn ẩn (`OnHide`) bỏ `_heldDuel` của `WorldAttack`; phiên trận vẫn giữ `PendingDuel` để mời lại. [Suy luận]
- ArenaMatchFound đang giữ bị quên (`RemoteBattleSession.RankedDropped` → `RemoteArenaRanked.ForgetMatch`) khi DuelStart xếp hạng
  bị bỏ qua lúc đang đánh, hay khi một trận quái mở: khiêu chiến tự do sau đó với cùng đối thủ không bị coi là xếp hạng. [Suy luận]
- Vào M29: bỏ trạng thái cũ rồi mới gửi ArenaStatus (gói trả về, kể cả trả ngay lúc gửi, không bị xoá sau). Không gửi được (mất
  kết nối): trả lại trạng thái cũ và báo "chưa kết nối" (`WorldHud.NotConnected`), không treo "Đang tải...". [Suy luận]
- Lịch trống (server cấu hình không có phiên: ArenaStatus giờ mở = giờ đóng = 0): tiêu đề "Đấu Trường đóng", chữ phải trống, dòng
  dưới "Chưa có lịch mở Đấu Trường", không nút Báo danh (`ArenaTab.NoSchedule`). [Suy luận, câu chữ project đặt] Lý do: game gốc luôn
  có lịch; vẽ theo giờ 0 ra "mở lúc 07:00" / "Phiên kế: thứ Năm, 01/01" là sai.

**Remake (05/12, nhánh arena-ranked)**:

- Gói (giao thức 8): `Core/Arena/ArenaRanked.cs` (`ArenaStatus`, `ArenaMatchFound`, `RemoteArenaRanked`: giữ trạng thái gần nhất, giờ
  nhận = `sqa.j`, trận vừa ghép lấy lại một lần khi DuelStart của đúng đối thủ tới; mọi DuelStart, kể cả với người khác hay trận bỏ
  ngay, và rời M29 đều quên ArenaMatchFound đang giữ để gói cũ không biến trận tự do sau đó thành xếp hạng [Suy luận]), dòng
  WatchList / WatchMatch thêm `Ranked`,
  `Bracket`. Luật chữ, đồng hồ, chọn dài/ngắn: `Core/Arena/ArenaTab.cs`; hằng `ArenaRankedSpec` (NPC 168, cấp 30, chấm theo server tối đa 5, giờ Việt Nam).
- Hàng tab: `HudQuestSpec.TabBar.Layout` (thuật toán trên, W đo bằng phông của remake), `HudQuest` có tab thứ ba khi
  `HudState.Arena.InArena` (map 29), rời M29 thì về tab Chính; chỉ tab Chính tìm đường.
- Thân tab: `HudQuestArena` theo bảng Bố cục (`HudQuestSpec.Arena`: tâm dòng y xuống 43, 66, 88, 115; nút (179, 104, 75, 22), dọc
  mép phải 234 nên nút ở x 159). Mỗi khung `WorldHud.TickArena` → `HudQuest.Tick` chỉ gọi vẽ lại khi giây (giờ máy) hay ArenaStatus (gói mới
  là đối tượng mới) đổi, rồi `HudQuestArena.Show` so `Signature` mới đặt chữ; giờ máy lấy từ `HudState.Arena.Clock`.
- Vào M29 thì xin ArenaStatus (`WorldScreen.RequestArenaStatus`, tab hiện "Đang tải..." tới khi có). Báo danh: game gốc gửi
  `c2s/57 (0, "M29", 168)` thẳng từ tab; remake gửi ArenaSignup (C2S 242, cùng điều kiện với dòng 0 của Lôi Đài Quan trừ khoảng
  cách). Rời hàng: ArenaLeaveQueue.
- Hộp VS trận xếp hạng: `BattleTransition(immediate)` dựng hộp ngay lúc DuelStart (không chờ 10 tick, không tiếng `atk_hit`), đối
  thủ ở tấm trên (`BattleTarget.Button` = false) như `p45`, HUD vẫn hiện, tên đủ (`VsDialogView(fullNames)`).
- Danh sách trận: `HudArenaMatchesSpec.Row.KindOf` (bảng khiên ở trên), giữ x 8.
- BXH: Lôi Đài Quan › Bảng xếp hạng: `RemoteRanking` giữ tab 7–10 riêng (`ArenaTabs`), RankingList đầu tiên sau đó mở cửa sổ ở tab
  đó (`WorldHud.OpenArenaRanking`), chỉ 4 tab, không gửi RankingOpen; nút cúp về tab chung. Điểm nhóm nghìn ("1.012" như `p52`).
- Test `Tests/EditMode/Arena/ArenaRankedTests.cs`, `NetArenaVectorTests.cs`; mock `UiMock.Arena.cs` (`arena-p20`, `arena-p22`,
  `arena-queued`, `arena-p76`, `arena-loading`, `arena-under`, `arena-vs`, `arena-matches`, `arena-ranking`).
- So mock ngang với ảnh DT5 (trừ 93 px tai thỏ): `arena-p20`/`p20`, `arena-p22`/`p22`, `arena-queued`/`auto/202752.jpg`,
  `arena-p76`/`p76`: cùng chữ, cùng bản dài/ngắn, cùng chỗ "hạng N" đè lên điểm; tab, chữ phải, nút lệch ≤ 4 px; khiên sớm hơn
  khoảng 5 px. `arena-matches`/`p53`: khiên từng dòng đúng màu, x khớp. `arena-ranking`/`p52`: bốn tab, "1.012". Ba chỗ khác ở vòng
  đầu (HUD và tên của hộp VS, cuộn hàng tab BXH, chữ dưới cấp tràn) đã sửa theo [Suy luận](#suy-luận-tab-đấu).

<a id="còn-mở-khung-nhân-vật"></a>

### Còn mở (khung nhân vật)

- Dòng chữ tên: `sqv.a(sqd, 15)` (0x1d05888) trả `round(15 + v − 4)`, `v` = `sqv.a(sqd)` (0x1d06070) = −5,25
  với chelthm 14 (đã giải 14/12, [chữ máu khung bên](battle-screen.md#chữ-máu-khung-bên)). Lệnh vẽ hạ thêm 4, nên tâm chữ ở y màn hình
  15 = khung y 4 + 11 (`add w8, w20, 0xb` 0x1d03280): đúng chỗ remake đang đặt (`HudInfoSpec.Open.NameText`).
- Thanh trễ HP: luật đã đọc ([sửa bước 4](#hud-bản-đồ-sửa-bước-4)); nhịp gọi `squ.a()` chưa giải hết: `sql.d3` gọi nó cho mục tiêu,
  `sqir.e_` (tick 40 ms) gọi một hàm void của `sqir.U` (`sql`) ở 0xf1c31c…0xf1c3a0 mà jtrace chưa ra tên. Remake bước theo tick 40 ms.
- Mép mềm của vòng tròn (1 điểm ảnh FrameBuffer, k = `sqk.c()`): remake dùng `Mask` với ảnh tròn, mép cứng hơn.
- Lọc: đã làm như máy từ 03/12: lớp Point vẽ vào RenderTexture 112 × 112 Bilinear (`HudPortraitCapture`, k = `sqk.c()` = 2), xem
  [Lọc ảnh](texture-filter.md#ảnh-dựng-lúc-chạy); còn khác cách trộn alpha ([Còn mở](texture-filter.md#còn-mở)).
- `sqcc.aa` (khoá thứ hai của bộ đệm) chưa rõ là lựa chọn ngoại hình nào; `sqk.b()` chưa đọc.
- Đổi đồ có tạo `sqci` mới cho `sqlp.e` không (để game chụp lại) chưa đọc; tiếp: `sqlp.a(sqcc)` 0x121f800.
- Ô chân dung thứ hai: đã làm ([khung chân dung thứ hai](#khung-chân-dung-thứ-hai)); dấu đồ hỏng của mục tiêu (cờ cuối của
  `squ.a(String,…)` trong `sql.d3`) chưa đọc, remake để tắt.

## Khung chung (nhóm A)

`com.g.e.sqba(String tiêuĐề)` là lớp nền của Sổ danh hiệu, Tự động và Sứ quân [Đo-bin Java]. Gồm:
- nền `draw-bg-dlg-white` và viền góc `sqas` 36;
- tấm tiêu đề `sqiu(draw-title-bg, 240, 24)` kéo lên trên mép (`padTop(-topHeight - 14)`);
- bảng nội dung `f2599b`, rồi dòng trống 12 ở đáy;
- nút `btn-close` 36 × 36.

Nhiệm vụ (`sqir`) và Bạn bè (`sqbe`) tự dựng `Dialog`, nhưng dùng cùng các chuỗi skin [Đo-bin bảng chuỗi].

**Mọi chỗ dùng `draw-title-bg`** (`sqiu(…, 240, 24)`: luôn vẽ cao `minHeight` 40 (0x2d2a5f8), rộng max(chữ, 240); kiểm 02/12) [Đo-bin Java, bin-native]:

| Lớp game | Cửa sổ | Hàng tiêu đề | Tấm (so với đỉnh khung) | Remake |
|---|---|---|---|---|
| `sqba` (Tự động, Sổ danh hiệu, Sứ quân…) | khung chung | `growX().padTop(−44 − 14)` | −5, hàng cao 0 ([cách tính](battle-ui.md#hàng-có-padtop-âm)) | `HudWindows.Dialog` (−5, 240 × 40) khớp; Frida treewalk cũng đo −5 |
| `sqdi` (Chợ trời) | bảng mua bán | `growX().padTop(−top − 14)` (0x2aac12c) | −5 | `MarketWindow` (−5) khớp |
| `sqcx` (Hòm thư) | thư | `growX().height(36).padTop(−top − 14)` | −3 cho ô 36, tấm 40 giữa ô: −5 | `MailWindow` qua `Dialog` (−5) khớp |
| `sqm`, `sqv` (Túi đồ, Kỹ năng trong trận) | hộp trận | `growX().padTop(−top − 14)` | −5 | `BattleDialogLayout.Box` |
| `sqeu` (Cài đặt trận) | bảng | `center().padTop(−top − 10)` | −3 | `BattleDialogLayout.SettingsPlateTop` |
| `sqbw` (Cẩm nang), `sqr` (Bảo Điển), `sqfn` (Đặc quyền) | toàn màn | `growX().height(44).padTop(−4)` | (414, 0) | Cẩm nang, Bảo Điển: sửa 02/12; Đặc quyền: dựng 03/12 ([Đặc quyền](#đặc-quyền-comgesqfn)), dùng chung hằng số khung của Bảo Điển |
| `sqa` (Cộng điểm tiềm năng), `sqcl` (Chi tiết vật phẩm) | khung `draw-bg-5` | `table2` chứa `sqiu` **không được add** vào bảng nào (jadx; `sqcl.a6` 0x2a34f80 chỉ đổi chữ) | không vẽ | `DetailShell` không vẽ tấm: khớp |

Remake: `HudWindows.Win(tên, tiêu đề, trái, trên, rộng, cao)` đặt khung đúng hộp ngoài đo trên ảnh. Trên ảnh [Đo-ảnh p18, p10]:
- **Thanh xanh:** cao 35,6 tính từ mép ngoài.
- **Tấm tiêu đề:** thấy rộng 231 (vẽ 235 × 35), lồi 4 trên mép.
- **Nút đóng:** 32–34, cách mép phải 2–37, mép trên 2–34.
- **Nội dung:** trong sqba lùi 20 hai bên, bắt đầu 44 dưới mép trên (Tự động: 460 rộng, chữ đầu ở y 58 với mép 13,9).
- **Vị trí:** khung không ở đúng giữa stage mà cao hơn giữa chừng 4.

Hộp ngoài từng cửa sổ (trái…phải × trên…dưới) [Đo-ảnh]:

| Cửa sổ | Khung |
|---|---|
| Tự động | 284,7…784,3 × 13,9…478,7 |
| Sổ danh hiệu | 208,3…861,6 × 5,6…487,5 |
| Nhiệm vụ | 232,9…833,8 × 61,6…427,6 |
| Bạn bè | 300,9…766,7 × 66,7…421,7 |
| Sứ quân | 274,1…792,6 × 12,5…476,5 |
| Nạp Lượng (khung gift_frame) | 33,8…1030,6 × 42,1…494,4 |

Màu chữ đo được [Đo-ảnh]:
- nhãn đậm, tên: `0c1c5a`;
- số liệu, cáo thị: `34405b`;
- dòng phụ: `727e95`.

## Nạp Lượng (com.g.g.sqag)

- **Mở từ:** nút Nạp trên HUD (`btn_topup`), Menu → Nạp Lượng (id 18, chỉ khi bật IAP), nút + cạnh Xu trong Bản thân.
  Remake: `HudWindows.TopUp()`, mock `hud-nap`. Bản làm lại đang tắt nạp nên ẩn cả ba lối vào (xem [nút nạp ẩn](#nút-nạp-ẩn)).
  Khung, tấm tên, nút đóng, máng của bản làm lại là bộ xanh `ui/x1` như Phúc lợi; thẻ gói, nhãn "Lượng hiện có:", dải HOT, tấm "+N"
  là bản vẽ lại từ `ui/x1` (cùng tên file `iap_card*`, `gift_label_gold`…), không phải ảnh AI cũ ghi dưới đây
  (người dùng chọn 05/12, xem [Phúc lợi: bản làm lại](#phúc-lợi-bản-làm-lại)).
- **Lớp:** `com.g.g.sqag` kế thừa `com.g.g.sqf`, cùng lớp nền với Phúc lợi: khung thiết kế 1000 × 590 thu theo màn [Đo-bin Java].
  Nạp **không có tab bên phải** [Đo-ảnh p16].
- **Khung** [Đo-ảnh p16]:
  - Khung kem `gift_frame` 33,8…1030,6 × 42,1…494,4.
  - Tấm tiêu đề **cam** `gift_title_orange` 372…703, vẽ đúng tỉ lệ ảnh (331 × 88), chữ trắng "Nạp Lượng".
  - Nút `gift_btn_close` 1011…1047 × 28…64.
- **Đầu cửa sổ** [Đo-ảnh p16]:
  - Nhãn vàng `gift_label_gold` 58…233 × 82…108 ghi "Lượng hiện có:" (đậm, nâu `5d2f16`), sau đó số Lượng và thỏi vàng `m-gold`.
  - Dòng "Lượng được gửi vào hộp thư sau khi thanh toán." căn phải tới 1010 (đậm 16, nâu đỏ `82331f`).
- **Thẻ** [Đo-ảnh p16]:
  - Máng `gift_trough` 60…1008 × 126…475.
  - 6 thẻ `iap_card` rộng 141,7, cao 329, bước 154,2 từ (77,8; 137,5).
  - Trên tấm thẻ là tên gói "Gói n" (`4b2c18`).
  - Hình `iap_pile_n` vẽ gần nguyên cỡ (136 × 116), tâm cách đỉnh thẻ 98,5.
  - Số Lượng và thỏi vàng, tâm y cách đỉnh thẻ 188.
  - Nút giá `btn_yellow` 122 × 43, cách đỉnh thẻ 270,5, chữ trắng viền tối ("20.000 đ").
- **Công thức `com.g.g.sqai`** [Đo-bin Java]: dải đầu 48, thẻ rộng `min(146, (W − 60) / 6)`, cao trong khoảng 272…360. Khoảng
  cách thật giữa hai thẻ là 12,5, không phải 8 [Đo-ảnh]. Ô thẻ đã đọc bằng Frida (146 × 332, cách 8; xem "Bố cục đọc lúc chạy"); hơn 6 gói: CÒN MỞ.
- **Chưa thấy trên máy:** `iap_card_hot` với dải `iap_ribbon` "HOT", thẻ đã mua `iap_card_off` "Đã mua", nhãn `iap_bonus`
  "Tặng thêm n". Chỗ vẽ: CÒN MỞ (giữ chỗ cũ).
- **Chữ** [Đo-bin bảng chuỗi `sqag`]: "Nạp Lượng", "Lượng hiện có:", "Số dư:", "Tặng thêm ", "Chưa có giá", "Đã mua",
  "Đang xử lý", "Chờ duyệt", "Thử lại", "Đang tải danh sách gói...", "Cửa hàng nạp tạm đóng, vui lòng quay lại sau.",
  "Chưa tải được giá từ cửa hàng.", "Lượng được gửi vào hộp thư sau khi thanh toán.",
  " giao dịch đang xử lý, Lượng sẽ về hộp thư.", "Nợ ", " Lượng vì đơn nạp bị hoàn tiền; …".
- **Gói server:** `s2c/1249` (`com.mh.iap.sqb.f7959a = 1249`) mang `bool mở; sqc[] gói; String ghi chú`. Mỗi gói `com.mh.iap.sqc`:
  `String sảnPhẩm, int lượng, int tặngThêm, String tên, String nhãn, int thứ tự, bool hot, bool đãMua` [Đo-bin Java; thứ tự byte:
  CÒN MỞ].
- **Dữ liệu giả** `HudState.topUpPacks`: 6 gói như ảnh, Gói 1–6, 16 / 40 / 80 / 160 / 240 / 412 Lượng, giá 20.000–500.000 đ.
  Bấm thẻ không làm gì. Không bao giờ bấm mua trên máy thật.

## Đặc quyền (com.g.e.sqfn)

REA tĩnh 03/12 (nhóm ui-a): jadx `com.g.e.sqfn`, `com.g.t.sqs`, `com.g.t.sqr`, `com.g.t.sqch`, `com.g.t.sqej`, `com.g.t.sqfi`; JNI trace
(`scripts/jni/trace.sh`) mọi hàm native của `sqfn` (lớp 1139) và `sqs` (lớp 1628); giả lập unicorn (`jni/emu`) các hàm dựng bảng trái, dòng mốc,
thanh tiến độ và chuỗi. Kịch bản ở `captures/evidence-static-rea/ui-a/emu/`. Không dùng điện thoại, chưa có ảnh máy của cửa sổ này. [Đo code]

**Mở từ đâu.** Icon "Bảo điển" (thứ ba) của hàng sự kiện HUD: `com.g.t.sqfr.touchDown` (0x390d584, listener của `sqfq`) thấy chạm trong ô
`sqfq.m` thì gọi `com.mh.aa.sqa.a()` (cờ tĩnh): đúng → `com.g.sqa.W().a()` (Đặc quyền), sai → `com.g.sqa.X().a()` (Bảo Điển), nhánh `cbz w8`
0x3914298. Menu → Bảo điển (id 8) luôn mở Bảo Điển: chữ ký `()Lcom/g/e/sqfn;` chỉ được `sqfr.touchDown` và `com.g.g.sqa.a()` (bộ chia gói
Phúc lợi) nạp. Cờ `aa.sqa` do `aa.sqa.a(sqm)` (0x2159ba8) ghi: đọc một byte nếu gói còn byte; người gọi là `sqpv.aq` (0x190b7d4), bộ xử lý
[s2c/1209](events/01-boot.md#s2c-1209), sau ba phần `d.sqj`, `a.sqh`, `u.sqa` (bản 1.1.0 gọi phần cuối là `z.sqa`; mẫu 20/11 có byte cuối 00 →
Bảo Điển). Remake: `HudState.Privilege.Enabled` (mặc định tắt, server remake chưa gửi `s2c/1209`), `MenuWindow.OpenBaoDien` chọn cửa sổ theo cờ.

**Khác game gốc (chủ game 29/12).** Ô thứ ba của hàng sự kiện là BXH (`hud.cluster.ranking`, icon `i-rank`, mở `RankingWindow`), vì Bảo điển ít
dùng. Bảo điển còn trong Menu → Nhân vật; khi server bật cờ Đặc quyền thì mục đó mở Đặc quyền.

**Khung.** Như Bảo Điển (`com.g.e.sqr`): Dialog toàn màn, nền `draw-bg-vn-1`, tấm tiêu đề `sqiu(draw-title-bg, 240, 24)` chữ "Đặc quyền"
(`sqey.x`), hàng tiêu đề `growX().height(44).padTop(−4)`, nút `btn-close` 36 × 36 đặt bởi `j()` (0x2b81af8, cùng công thức `h()` của Bảo
Điển), thanh tab `com.g.t.sqfj("Nạp tích lũy", "Bảo Điển")` cao 32. Remake dùng lại `HudBaoDienSpec` (tấm, tab, nút đóng).

**Tab.** Bảng `r = {2, 3}`: tab 0 → ô 2 (`com.g.t.sqs(sqr.a = "RECHARGE_MONTHLY", w, h)`), mở sẵn (`f(r[0])`). Tab 1 → mã 3: `sqfn.a(int)`
(0x2b7bbf8) thấy mã 3 thì gọi `i()` (0x2b7c768): đặt lại tab cũ, `hide`, âm bấm, `com.g.sqa.X().a()` = **đóng Đặc quyền, mở Bảo Điển**. Mở
tab 0 gửi `c2s/1236` và `c2s/1239` với khoá `RECHARGE_MONTHLY` (`sqfn.e(int)` 0x2b7dfd8 → `sqnh.w(String)` 0x16720b4 opcode 0x4d4,
`sqnh.x(String)` 0x16730ec opcode 0x4d7), như các tab Phúc lợi ([18-players-checkin](events/18-players-checkin.md#điểm-danh)). Gói về:
`s2c/1236` → `sqbc.a` → `sqbd` (`sqpv.x` 0x18b849c), `s2c/1239` → `sqbe` (`sqpv.y`), `s2c/1232` kết quả nhận (`sqpv.z`); `com.g.g.sqa`
chuyển cho `sqfn.a(sqbd)` / `a(sqbe)` khi khoá là `RECHARGE_MONTHLY`.

**Bảng `com.g.t.sqs`** (w = rộng ô, h = cao ô = H − 76; jadx + giả lập):

| Phần | Code | Remake (`HudPrivilegeSpec`) |
|---|---|---|
| Lề | `pad(12)`, `top()` | `Pad` 12, đỉnh `Top` 84 như Cẩm nang ([Cẩm nang](#cẩm-nang)) |
| Bảng trái | rộng `min(330, (int)((w − 24)·0,42))`, cao h − 60, nền `draw-detail-bg` (= nền `inventory-detail`, `ui/panel_list` lề 14) | `InfoW`, `BodyH` 364, `Panel` |
| Danh sách | ScrollPane `inventory` rộng w − 24 − trái − 8, cao h − 60, `padLeft(8)`; dòng trong bảng `top()` | `Scroll` lùi 14 (nền `panel_list`) |
| Hàng dưới | Label `lb-regular-14` (chữ do `a(String, Z)` đặt sau khi nhận) + `sqbw("Nhận tất cả", blue-bd-2-16)` 140 × 36 phải, `padTop(4)` cao 36 | nút `ClaimAllW` 140 × 36, chỉ hiện khi có dữ liệu; nhãn chưa làm (❓) |

**Bảng trái** (`sqs.n()` 0x36498e0, giả lập; mọi nhãn `setWrap(true)`, `width(q)` với q = rộng − lề nền, `left()`):

| Thứ tự | Chữ | Kiểu, màu | padTop |
|---|---|---|---|
| 1 | tên chương trình `sqbd.e` | `lb-azuki-24`, `sqb.p` 0b1b59 | 0 |
| 2 | `sqr.a(key, J, số mốc)` = "Đã nạp " + `sqte.a(J, ".")` + " Lượng" | `lb-azuki-24` (giả lập: cùng chuỗi kiểu với nhãn 1), `sqb.s` ff7f00 | 8 |
| 3 | thanh `sqch` (`sqs.o()` 0x36506fc) | rãnh `sqk.M` = `hud_bar_trough` 202 × 22, phần tô `sqk.P` = `hud_bar_gold` cắt theo tỉ lệ ở (x, y + 1), chữ `sqey.t` (chelthmbd14) trắng giữa thanh | 8 |
| 4 | "Kết thúc vào lúc: " + `HH:mm:ss dd/MM/yyyy` của `K` | `lb-regular-16`, `sqb.a` 666666 | 12 |
| 5 | "Có phần thưởng đang chờ nhận" (N) / "Chưa có phần thưởng nào nhận được" | `lb-regular-14`, `sqb.t` 165526 / `sqb.a` | 8 |

Thanh (`sqs.o()` giả lập J = 0…400 với mốc 100, 200, 300): `lo` = mốc lớn nhất ≤ J (0 nếu chưa có), `hi` = mốc đầu tiên > J; có `hi` thì tỉ lệ
`sqfv.a(J, lo, hi)` (0x398ba8c: (J − lo)/(hi − lo) kẹp 0…1, hi ≤ lo → 1) và chữ "J/hi" (số không chấm); hết mốc thì 1 và "Tối đa". Remake
`PrivilegeRules.Bar`, `Fraction`.

**Dòng mốc** (`sqs.a(sqbh)` 0x3654104, giả lập): Table nền `ui/row_card` (NinePatch 14, 14, 14, 14, `com.d.sqk.aW`), `pad(6, 14, 6, 14)`;
nhãn `sqr.a(key, mốc)` = `sqte.a(mốc, ".")` + " Lượng", `lb-white-16` × `sqb.p` (chelthm16 0b1b59), `width(120)`; dải quà `sqej` trong ScrollPane
cao 48 `expandX().fillX()` (ô 48, cách 2, ô trống `slot_empty` rồi ô vật phẩm, tối 0,45 khi đã nhận); ô trạng thái 108 × 36 `right()`; dòng
`growX().height(62).padBottom(6)`. Trạng thái (`sqs.a(int)` 0x3659738, giả lập theo `D[i]`): 0 → "Chưa đạt" `lb-regular-14` 666666; 1 → nút
"Nhận" `blue-bd-2-16` (`b(J)` 0x365b5c4, gửi `sqnh.a(JJ)`); 2 → "Đã nhận" 165526 bọc qua `sqfi.a`: có ảnh `sqh.ef` = `stamp_claimed` 80 × 44
thì vẽ ảnh đó giữa ô thay chữ.

**Trạng thái rỗng** (`sqs.a(String)` 0x3664b64: Label `lb-regular-16` 666666 giữa danh sách): "Đang tải…" (`reset`), "Hiện chưa có chương
trình nào" (`sqbd.a` = false, `sqs.a(sqbd)` 0x3639060), "Chương trình này chưa có mốc nào" (`sqs.m()`).

**Remake.** `HudWindows.Privilege()` (`Hud/Windows/PrivilegeWindow.cs`), hằng `HudPrivilegeSpec`, chữ và luật `Core/Privilege/PrivilegeSpec.cs`,
`Core/Privilege/PrivilegeRules.cs` (test `PrivilegeRulesTests`), dữ liệu `HudState.Privilege.Program` (null = "Đang tải…"). Mock `hud-privilege` (dữ liệu
giả: 6 mốc, đã nạp 350), `hud-privilege-loading`. Bấm Nhận / Nhận tất cả chưa gửi gì: server remake chưa có chương trình
`RECHARGE_MONTHLY` (gói `c2s/1236`/`1239` với khoá này chưa xử lý). Ảnh: `captures/evidence-static-rea/ui-a/`.

**Còn mở:** nhãn kết quả ở hàng dưới (`sqs.a(String, Z)`: chữ, màu); nút "Nhận tất cả" khi bị khoá (`r()` gọi `setDisabled(!N)`; TextButton
không có ảnh khoá riêng thì trông như thường) và hiệu ứng `com.g.t.sqbv.a` mà `sqbw.draw` (0x3753eb8) vẽ thêm khi `sqs.a(Actor)` đúng; chỗ dọc
chữ của thanh (`sqch.draw` 0x37741cc phụ thuộc `sqd.b()`); nội dung thật của `RECHARGE_MONTHLY` (tên, mốc, quà) cần bắt gói
([measure-todo UA1, UA2](measure-todo.md#giao-diện-hud-và-cửa-sổ)).

## Cửa sổ gốc chưa có trong remake (quét 03/12)

Quét danh mục cửa sổ 1.1.2 (nhóm ui-a, jadx `com.g.*` + chỗ gọi `com.g.sqa`): mọi mục Menu và nút HUD đã có cửa sổ remake. Còn thiếu:

| Cửa sổ | Lớp | Vì sao chưa dựng |
|---|---|---|
| Đấu Trường (tab "Đấu", báo danh) | `com.g.m.sqa`, `sqf`, `sqj`, `sqee` | Cần map 28 (= M29) và server Đấu Trường ([Chạm bảng nhiệm vụ](#chạm-bảng-nhiệm-vụ), gói đo ở [20-dau-truong](events/20-dau-truong.md)) |
| Báo cáo người chơi | `com.g.d.sql` | Gói `c2s/1284`/`1285` chưa có ở server |
| Thông tin nhân vật | `sqbo` | Dữ liệu do server gửi |
| Gửi đồ / Nhận đồ | `sqgf`, `sqim` | Cần server giao dịch |
| Đổi Xu | `com.g.f.sqc` | Cần luật đổi ở server |
| Bang: Lời mời, Cách nhận người, Hậu cần, Binh pháp | `sqbs`, `sqbv`, `sqcl`, `sqco` | Cần server bang |
| Bạch Hổ Thống Lĩnh | `sqjq` | Cần server Bạch Hổ |
| OTP, xác nhận captcha | `sqff`, `com.g.j.sqa` | Cần server tài khoản, captcha |
| Chọn máy chủ | `sqgj` | Remake có một máy chủ, bỏ có chủ ý |

## Tự động (com.g.b.sqa)

- **Mở từ:** nút "Tự động" (ô thứ năm) của hàng sự kiện trên HUD. Remake: `HudWindows.Auto(scrollTo)`; mock `hud-auto`,
  `hud-auto-mobs`, `hud-auto-skill`, `hud-auto-mana`, `hud-auto-bottom`, `hud-auto-mobs-paused`, `hud-auto-mobs-stopped`. Ảnh máy 1.2.0:
  `captures/auto-original-2026-12-03/window-1..5`, `window-paused-buttons`, `window-after-stop`.
- **Bố cục bản làm lại (04/12, theo ý người dùng)**, cố ý khác 1.2.0. Bảng khác biệt ở
  [auto-fight-original](auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng); bố cục 1.2.0 và phần đo ảnh ở
  [auto-fight-original](auto-fight-original.md#bản-120-cửa-sổ-tự-động) [Đo-bin hàm dựng Java `com.g.b.sqa`, `sqs`, `sqo`, kiểu chữ
  `sql`]. Kiểu dáng giữ như 1.2.0. Một cột rộng 460 trong ScrollPane, từ trên xuống (số trong ngoặc là padTop):
  - Dòng giờ xanh lá (10), dòng hai (2), "Chỉ tự dừng khi hết giờ tự động." (2).
  - Mục "Quái đánh" (14): tiêu đề nâu có gạch, gợi ý xám (4), khung `bg-2` cao 180 (4). Trong khung là ScrollPane riêng cao 156,
    lề trên, dưới 12. Mỗi dòng cao 36, bước 40: [ô tích 32][icon hệ 18][hình quái 48 × 36][Tên (Lv.N)], cùng đường giữa dọc. Cả
    dòng là một nút. Vừa đúng 4 dòng nguyên; ít hơn thì khối dòng nằm giữa khung.
  - Mục "Bình máu, mana" (14): "Dùng bình máu khi máu dưới" + ô số 64 × 36 `khung-12` + "%" (4); "Dùng bình mana khi mana dưới" + ô
    số + "%" (4). Hai ô số ở x 284. Hàng mana lưu prefs (`auto_mp_potion`, `auto_mp_pct`), tự đánh dùng qua `AutoPlay.Settings.MpPotion`.
    Tích ô nào thì dưới ô đó hiện thêm hàng số bình mỗi trận (4): chữ ở x 38, hai ô số 48 × 36 (`auto_hp_min`, `auto_hp_max`,
    `auto_mp_min`, `auto_mp_max`).
  - Mục "Nhặt rương, sửa đồ (miễn phí)" (14): khối `sqo` (4): lời chú, "Tự nhặt rương rơi trong tầm", "Tự sửa đồ hỏng sau trận" (từ 29/12 là "trước khi đánh"), bảy
    ô sửa đồ 4 cột.
  - Nút "Bắt đầu" (`blue-bd-2-16`, ô 130 × 40, chữ cỡ 16). Đang chạy thì "Bắt đầu" bị tắt và có thêm "Dừng" (`btn-red-bd-16`) bên phải,
    cách 16; tạm dừng thì nút trái là "Tiếp tục" ([auto-fight-original](auto-fight-original.md#hàng-nút-sqak-0x27b4104-gọi-mỗi-khung-hình-từ-act)).
- **Không hiện** dải kỹ năng và khối "Thứ tự ưu tiên ăn quân" của 1.2.0. Kỹ năng, thứ tự quân và ba ô đã lưu vẫn giữ nguyên.
- **Khi map không có quái:** "Bản đồ này không có quái thường." ở góc trên-trái danh sách (lùi 18, xuống 16), một dòng ngang; game gốc
  xếp dọc từng ký tự (lỗi của bản gốc).
- **Dòng trạng thái** [Đo-bin bảng chuỗi `com.mh.a.sqf` + Đo-ảnh]:
  - Dòng một: "Giờ tự động còn: " + `H:MM:SS` (ảnh: "0:00:00").
  - Dòng hai: "Miễn phí hôm nay: a / b (đặt lại lúc 0:00)" (a, b dạng `H:MM:SS`) khi server cho hạn miễn phí, không thì "Mua thêm giờ:
    Bùa Tự Động 1 giờ ở cửa hàng Lượng.". "Đạt cấp n để dùng tự động." chỉ là toast khi bấm Bắt đầu, không nằm ở dòng này (sửa 03/12,
    [auto-fight-original](auto-fight-original.md#hết-giờ)).
- **Chữ khác** [Đo-bin]: "Đã chọn: ", "Hãy chọn ít nhất một loại quái.", "Chưa học kỹ năng nào.",
  "Không dùng kỹ năng (chạm vào một kỹ năng để chọn).", ", cần … thành nội lực".
- **Thanh trạng thái trên HUD** (`com.g.b.sqj`): "Đang tự động - còn ", "Tạm dừng - còn ", "Tiếp tục", "Dừng". 320 và 52 là hằng của
  lớp nhưng không phải cỡ thanh: thanh cao 30, đỉnh y 54, giữa ngang, rộng theo chữ. Vị trí, ảnh, cách chạm, tạm dừng ở
  [auto-fight-original](auto-fight-original.md#thanh-hud-comgbsqj).
- **Tên** [Đo-bin]: ô sửa đồ (`com.mh.a.sqo.f6863c`, bit `1 << i`): Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền. Quân
  (`com.mh.a.sqs`): Thanh kiếm, Trái tim, Âm dương, Trái đào, Giọt nước, Ngôi sao, Thỏi vàng. Ảnh quân: `com.g.b.sqv` kế thừa `com.g.i.sqb("chess:" + i, 44, 44)`
  [bin-Java], nên ở bậc 2 là tấm `9220 + i` như [icon `chess:n`](#mã-icon-cẩm-nang-comgisqb--commhnsqf); cỡ, chỗ và dấu chọn ở
  [Ô quân](#ô-quân-comgbsqv).
- **Dữ liệu giả**: `UiMock.AutoWindowMock`: giờ 7:38:49 không miễn phí, bình máu 30 % bật, bình mana 30 % tắt; `hud-auto` không có quái; các mock còn lại có năm quái Lạc Cốc (M5) lấy từ `MapEntities.json`, đủ ba hệ. Các mock khác: chưa nhận `s2c/1276` (dòng một "Giờ tự động còn: ...", dòng hai rỗng), không có quái (M24), 7 kỹ năng Lôi đã học (`autoSkillIds` 2000–2004, 2006, 2007 như ảnh). Giờ, hàng nút, thanh HUD lúc chạy: mock `hud-auto-running`, `hud-auto-paused`, `hud-auto-battle`, `hud-auto-window-running`, `hud-auto-window-paused`, `hud-auto-window-free` ([auto-fight-original](auto-fight-original.md#khác-với-bản-làm-lại)). Danh sách quái lấy từ quái đang có trên bản đồ lúc mở cửa sổ (mỗi loại một dòng, quái thường).
  Icon là ô `mã % 1000` của `skills/skill<mã / 1000>`.
- **Đã đọc bằng Frida (1.1.2):** dòng quái khi map có quái (CheckBox 32, bước 34) và mọi phần dưới dải kỹ năng (xem "Bố cục đọc lúc chạy").

### Ô quân (`com.g.b.sqv`)

Hàng quân của khối `sqp` (`sqp.c()` 0x27db9ec, trace JNI 03/12) [Đo code]:

| Phần | Công thức | Địa chỉ | Ví dụ (quân thứ i) |
|---|---|---|---|
| Cột | Table con `t`, `g.add(t).width(50).padLeft(i == 0 ? 0 : 4)` | width 0x27de3c8 (`0x42480000`), padLeft 0x27de600 (`cbz w22` 0x27de420, `fmov s8, 4`) | x = 54·i |
| Ảnh quân | `t.add(new sqv(sqp, sqs.a(i), i)).size(44).row()`; `sqv` = `sqb("chess:" + quân, 44, 44)`, ô 44 giữa cột 50 | `<init>` 0x27dca9c, size 0x27dcd6c (`0x42300000`) | (54·i + 3, 0), 44 × 44 |
| Số thứ tự | `Label(String.valueOf(…), "default")`, `setAlignment(1)` (giữa), cột width 50 | 0x27dd3e0, 0x27dd570, 0x27dd878 | dưới ảnh, rộng 50 |
| Chạm | `t.setTouchable(enabled)` + listener `(sqp, i)`; `sqv` tự `Touchable.disabled` | 0x27ddb50, 0x27ddf44 | |
| Dấu chọn | `sqv.draw` (0x27d9500): `super.draw(batch, a)`, rồi khi `b == sqp.e(sqp)` (ô đang chọn) gọi `sqbv.a(batch, getX, getY, getWidth, getHeight, a)` | so sánh 0x27d9c38, gọi 0x27da390 | bốn góc `slot-focus` 12 quanh ô 44 ([Dấu chọn ô](#dấu-chọn-ô-comgtsqbv-đọc-tĩnh-một-phần)) |

Remake: từ 04/12 cửa sổ không hiện hàng quân ([theo ý người dùng](auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng)); trước đó `HudAutoSpec.Pieces` (`Column` 50, `Gap` 4, `ImageSize` 44, `ImageDx` 3), dấu chọn `SkillFocus` (trước 03/12: ảnh 36 lệch 7
và thẻ `row_card_selected` 42). Không có hiệu ứng bấm: listener là `com.g.b.sqt` (`cs[10]` 0x27ddc04, addListener 0x27ddf44), `ClickListener` chỉ đè `clicked`
(0x27d6644: đọc `sqp`, chỉ số rồi gọi `sqp.f(sqp)`), không đổi màu; `sqv.draw` không đọc trạng thái chạm. Remake: `Transition.None`, không tô.

## Sổ danh hiệu (com.g.r.sqa)

- **Mở từ:** Menu → Danh hiệu (id 14). Remake: `HudWindows.Titles()`, mock `hud-titles` (bố cục so p10, danh hiệu là của bản làm lại).
- **Theo Java** [Đo-bin]: tab `com.g.t.sqfj` "Chung", "Sứ quân / Châu", "Sự kiện", "Mùa"; danh sách trái và cột phải gồm đầu 72,
  khung chi tiết `com.g.r.sqk`, nút "Đeo" (`btn-yellow-bd-16`) / "Tháo" (`btn-red-bd-16`) 120 × 40. Số 0,45 (`com.g.r.sqm.f5075d`)
  là của lớp dòng danh sách, không phải cỡ ảnh danh hiệu.
- **Đo trên ảnh p10** [Đo-ảnh]. Cỡ thật nhỏ hơn số trong Java (list 340, cột phải 308) vì nền ScrollPane lùi vào.
  - **Tab:** cao 29,5, ở y 42,7, rộng 106 / 128 / 107 / 106 (theo chữ), cách nhau 3,5, căn giữa khung.
  - **Danh sách:** `panel_list` (17,6; 81,9) 317,6 × 367,6.
  - **Dòng:** 260,6 × 55, bước 61,7, lùi 28,3 so với mép danh sách, xuống 16,9 so với đỉnh. Dòng đang chọn dùng `row_card_selected`
    (vàng), dòng khác `row_card_dim` (xám).
  - **Trong dòng:** icon 46 tối đi khi chưa có; tên đậm (`5f6b85` khi chưa có), dòng dưới "Chưa có" (`767c87`).
  - **Ảnh danh hiệu: chạy động, nửa cỡ tấm** [Đo code 16/12]. `com.g.r.sqa.draw` (0x34ec0e4) gửi `sqf` → `sqg.run` (0x34d0d84), gọi đúng hàm
    vẽ danh hiệu trên đầu nhân vật `sqls.a(g, mã, 0, x, y)` với mã lệch nhịp 0: x = giữa ô, y = đáy ô − 10 (`fmov −10` 0x34ef580), ô cao 72,
    căn 33. Đối chiếu p10 (9260): khớp nhất ở cỡ 1,009 điểm ảnh mỗi điểm tấm (= ½ × 2,018) và **khung 31 trong 38**, không phải khung đầu.
    Remake: `TitlePicture` (HudBehaviours.cs), `HudTitlesSpec.Art`, `ArtFoot`; tấm ở `CharacterExtraArt.asset`. Tấm của bản
    làm lại cao 201–257 (tấm gốc cao nhất 190) nên vẽ thu còn 0,66, chân cách đáy ô 2, cho lọt dưới hàng tab (`ArtScale`, `ArtFoot`) [project đặt].
  - **Khung chi tiết:** `panel_list` (346,8; 150,4) 288 × 252,8. Trong đó: tên đậm căn giữa, trạng thái căn giữa, mô tả lấy từ
    bảng vật phẩm (`3d4964`, lùi 12), "Cách lấy: …" màu cam `d17b2e`.
  - Danh hiệu chưa có thì không có nút Đeo.
- **Chưa thấy trên ảnh:** chỗ nút "Đeo" / "Tháo" (dưới khung chi tiết, theo Java) và màu khi đã có hay sắp hết hạn
  (`1f8a3a`, `d06a10` trong bảng chuỗi): CÒN MỞ. Chỗ nút lấy từ hàm dựng Java (y 442).
- **Chữ** [Đo-bin]: "Sổ danh hiệu", "Danh hiệu #" (khi không có tên), "Chưa có danh hiệu nào trong nhóm này.", "Cách lấy: ",
  "Đang tải...", "Chưa tải được Sổ danh hiệu.", "Máy chủ chưa phản hồi. Vui lòng thử lại!" (chờ 10 s).
  Thời hạn (`com.mh.ae.sqe`): "Vĩnh viễn", "Đã hết hạn", "Còn dưới 1 phút", "Còn … ngày … giờ … phút", "Đang đeo · ", "Chưa có".
- **Dữ liệu:** sổ `com.mh.ae.sqa(int đangĐeo, sqb[])`. Mỗi danh hiệu `com.mh.ae.sqb(int mãVậtPhẩm, int nhóm, bool đãCó, long hạn,
  String cáchLấy)`. Gói đọc: `com.g.r.sqi.a(sqm, int)`, opcode [Chưa rõ].
- **Tên, mô tả, icon, hình:** remake lấy ở `TitleEntry`, thiếu thì tra `ItemArt.Catalog`. Hình danh hiệu lấy ở `CharacterExtraArt.asset`
  (`effects`): có 9400–9415 (danh hiệu gốc đã bỏ 16/12, [title-art.md](../remake/title-art.md#8-gắn-vào-game)); thiếu tấm thì để trống ô hình.
- **Online (giao thức 14, gói của bản làm lại):** mở sổ thì xin gói Titles; mỗi danh hiệu đã có, còn hạn là một dòng ở nhóm Chung
  (gói không mang nhóm, cách lấy và dòng chưa có), hạn còn lại tính theo giờ máy chủ trong gói, nút Đeo / Tháo gửi TitleWear và sổ
  vẽ lại khi gói của server về; không có danh hiệu nào thì sổ rỗng (`RemoteWorldSource.ApplyTitle`, `TitlesWindow.ServerUpdated`,
  [arena.md](../../game-server/docs/rules/arena.md#danh-hiệu)).
- **Dữ liệu giả** `HudState.titles`: nhóm Chung có 723, 724, 725, 804, 808 (chưa có) và 726 (đã có, còn 3 ngày). Mock
  `hud-titles-all=N`: sổ đủ 16 danh hiệu, đeo cái thứ N.

## Nhiệm vụ (com.g.e.sqir)

- **Mở từ:** Menu → Nhiệm vụ (id 3). Remake: `HudWindows.Quests(tab)`; mock `hud-quests` (so p11), `hud-quests-side`.
- **Lớp:** `Dialog` riêng với `sqiu` "Nhiệm vụ", tab `com.g.t.sqfj` "Chính" / "Phụ", khung `inventory-detail` chứa `com.g.t.sqcn`
  [Đo-bin]. Hằng 420, 300 trong `sqir.a()` không phải cỡ màn ngang: nội dung thật rộng 560.
- **Đo trên ảnh p11** [Đo-ảnh]:
  - **Khung:** 232,9…833,8 × 61,6…427,6.
  - **Tab:** 114 × 30,6 ở (183,8 / 301,5; 47,8), căn giữa.
  - **Khung nội dung:** `panel_list` (21,1; 80,1) 560,5 × 266,3.
  - **Tên nhiệm vụ:** chữ thường cỡ 18, **đỏ** `fd0d0e`, căn giữa (tâm y 104).
  - **Các bước:** "- …" cỡ 16, lùi 33,8, tâm y 125,1 + 20 × n. Bước xong xám `c1c2c3`, bước đang làm xanh `309232` có "(n/m)", bước
    sau đen `0d0e0f`.
  - **Mô tả:** đen, ngay sau bước cuối, xuống dòng ở khoảng 520.
- **Tab Phụ:** "Chưa có thông tin nhiệm vụ." [Đo 11-panels.md + bảng chuỗi; regular16 BLACK, Frida treewalk 30/11 `t-quests-side.log`].
- **Dữ liệu:** `s2c/39`, mở bảng không gửi gói. `HudState.quest*` có đúng các trường của gói. Dữ liệu giả là nhiệm vụ trong ảnh
  ("Chúa Tể Nguyệt Đàm", 5 bước).

## Bạn bè (com.g.e.sqbe)

- **Mở từ:** Menu → Bạn bè (id 6). Remake: `HudWindows.Friends()`, mock `hud-friends` (so p12).
- **Đo trên ảnh p12** [Đo-ảnh]:
  - **Khung:** 300,9…766,7 × 66,7…421,7.
  - **Danh sách:** `panel_list` (19,7; 47,3) 427,7 × 290.
  - **Không có nền dòng.**
  - **Mỗi bạn:** tên cỡ 18 màu `0e1e5c` lùi 22,2 (tâm y 24,3); dòng hai "Lv 140 - Đang online" xanh `2f9131` cỡ 16 (tâm y 46);
    chấm `online` 13 ở (389,5; 29,5).
- **Chữ dòng** (`com.g.a.sqc`) [Đo-bin]: "Lv " + cấp + " - Đang online" / " - Đang offline".
- **Bước dòng 46** (hằng `com.g.a.sqc.a` = 46 đọc Frida; `sqbn.f5474a` khởi tạo 60 nhưng `sqbe.b()` nạp 46). Màu dòng offline
  LIGHT_GRAY (Đo code `com.g.a.sqc.a`). Chấm `stat8_offline` và popup khi chạm: CÒN MỞ.
- **Chữ khác** [Đo-bin]: "Bạn bè", "Chưa có bạn bè.", "Chat với ", "Xóa", "Xóa ", " khỏi danh sách bạn bè?", "Hủy".
- **Popup:** `com.g.h.sqbe` dùng ảnh `popup_nub`, `popup_item_*`, `ic_action_*` [Đo-bin tên trường].
- **Dữ liệu:** `c2s/1196` → `s2c/1196` (`i32 n` + bản ghi `com.mh.sqfd(int id, String tên, int cấp, bool online)`) [thứ tự byte:
  CÒN MỞ]. Dữ liệu giả: `HudState.friends` (NguoiChoiA/B/C). Xóa hỏi lại rồi chỉ xóa trên máy, không gửi gì.
- **Hộp hỏi Xóa** (`sqbe.b12` 0x2948738, trace 05/12): `com.g.sqa.h().a(stage, "Xóa " + tên + " khỏi danh sách bạn bè?", "Xóa", "Hủy",
  new sqbk(this, bạn), …)` (gọi 0x2949a7c) = hộp hỏi chung [`sqam`](#hộp-hỏi-comgesqam): không tiêu đề, nút xanh **Xóa** bên trái,
  xám **Hủy** bên phải. Remake (05/12): `UiKit.Ask` với nhãn `friends.popup.delete` / `common.button.cancel` (trước đó `UiKit.Confirm`
  có tiêu đề "Bạn bè", nền tối); mock `mock-friends-delete`.

## Sứ quân (com.g.p.sqi)

- **Mở từ:** Menu → Sứ quân (id 12). Remake: `HudWindows.Clan(ClanTab)`, `WorldHud.OpenClan`; tên mở cho mock `clan`, `clan-activity`,
  `clan-members`, `clan-applications`, `clan-log`.
- **Nối server (06/12, giao thức 9; chi tiết + lịch sử kênh 07/12, giao thức 10; game-server/docs/rules/clan.md):** cửa sổ đọc `IClanService` (`Core/Clan/RemoteClan.cs`;
  Online `Services.Clan`, Offline server giả `Dev/MockClan.cs` `MockClanServer` trả gói thật). Mở bảng gửi lệnh 0 (Mine); chưa vào thì
  là danh sách (lệnh 1); đã vào thì tab theo chức, mở tab gửi lệnh của tab (`0b / 06 / 16 / 17`, như `sqi.a(I,Z)`). Gói tới thì vẽ lại
  phần đang xem. Lời từ chối / thành công của server là Notice, đã hiện thành toast nên cửa sổ không báo thêm; client chỉ tự báo các
  lỗi kiểm trước khi gửi (`ClanRules`, chữ ở `clan.error.*`, câu game gốc khi đã đo). Config (lệnh 100) tới lúc vào game thì client
  xin Mine. Chat kênh Sứ quân = gói Chat kênh 3 (người gửi 0 = dòng hệ thống); chưa vào sứ quân thì ô chat báo `clan.chat.not_joined`.
- **Thẻ trên đầu:** người khác theo ClanTags (S2C 251, `RemotePlayerFeed` vẽ lại khi `TagsVersion` đổi); thẻ của mình dựng từ Mine
  (client không biết mã nhân vật của mình), cập nhật tên + thẻ + màu bóng chat cùng sứ quân (`MapView.ShowHeroClan`). Dòng ClanTags
  của mã không thuộc ai trong khu thì xin lại Mine.
- **Mock:** `hud-clan` (chưa vào, một đơn đã gửi: "Huỷ đơn"), `hud-clan-wait` (vừa rời, còn chờ), `hud-clan-create` (hộp Lập sứ
  quân), `hud-clan-member` (Tinh binh, 2 nút, so p13), `hud-clan-leader` (Chủ soái, 4 nút, so `sq1.png`), `hud-clan-disbanding`,
  `hud-clan-activity`, `hud-clan-members` (Chủ soái, chọn sẵn dòng 3), `hud-clan-applications` (so `sq-donxin.png`), `hud-clan-log`,
  `hud-clan-invite` (hộp Lời mời), `hud-clan-detail*` (hộp chi tiết, mục dưới). Tên là chỗ giữ chỗ.
- **Khung:** 274,1…792,6 × 12,5…476,5; nội dung lùi 24,9, rộng 470,4 [Đo-ảnh p13].
- **Tab:** thứ tự trên ảnh Chủ soái **Tổng quan, Hoạt động, Thành viên, (Đơn xin), Nhật ký**; Đơn xin chỉ khi chức ≥ Thống lĩnh (`sqy.b`,
  `sqi.n12`). 113,3 × 30,5, bước 118,2, từ (24,9; 50,3) [Đo-ảnh]. Năm tab rộng hơn khung nên hàng tab cuộn ngang (ảnh `sq1.png` thấy tab
  thứ năm bị cắt) [Đo-ảnh].
- **Tổng quan** [Đo-ảnh p13]:
  - Cờ lớn `sq_banner_n` 63 × 79 ở (28,5; 91,9).
  - Tên đậm 18 `0c1c5a`; "Cấp 3, 28 / 30 quân"; "Chủ soái: …" (`38445e`).
  - Dòng trạng thái (`sqi.a(sqad, J)`): "Thiếu lương s tuần", "Giải tán sau …" [chưa REA vị trí, màu; remake đỏ ở y 151].
  - Bốn dòng chỉ số, tâm y 194,2 + 30 × n, mỗi dòng có icon 24 và nhãn 16,5 `192863`:
    - Thanh thế (`sq_icon_prestige`), có thanh `bar_prestige`;
    - Quân lương (`sq_icon_fund`), có thanh `hud_bar_exp`;
    - Quân công tuần (`sq_icon_merit`);
    - Duy trì / tuần (`m-xu`), "Miễn phí" khi 0.
  - Thanh 150 × 14 ở x 188,7. Số căn phải tới 490: "12.692 / 9.500", "123.011 / 150.000", "30  (góp 0 / 50)", "15.000 Xu". Đã cấp
    tối đa: chỉ số, không "/ mốc" [project đặt].
  - Ô cáo thị `row_card` (24,9; 309,5) 470,4 × 73,6, chữ căn giữa theo chiều dọc.
  - Hàng nút theo chức (`sqi.a21`, bảng ở docs/app/events/22-su-quan.md#chức-và-quyền): chức 0–2 **"Góp"** (vàng) + **"Rời"** (đỏ),
    121 × 37,2 ở y 389,2 [Đo-ảnh p13]; Quân sư Góp · Nâng cấp · Cáo thị · Rời; Chủ soái Góp · Nâng cấp · Cáo thị · Giải tán (đang giải
    tán: Huỷ giải tán, xanh). Bốn nút: x 31 / 147,7 / 265,3 / 384,3, rộng 104,6, y 385, cao 36 [Đo-ảnh `sq1.png`]. Nâng cấp xám khi đã
    cấp tối đa [Suy luận theo `setDisabled`].
- **Hoạt động** [Đo-ảnh]: cuộn từ y 90, gồm các thẻ `row_card` 470,4 × 58,2:
  - Tiễu phỉ (`sq_act_raid`) và Phỉ tướng (`sq_act_boss`): dòng phụ "Còn a / b lượt tuần này" (`sqac.a`, bốn byte lượt của
    Activity; tổng 0: "Sứ quân cấp 3 mới đánh được Phỉ tướng"); chưa nhận Activity thì "Chức năng đang được cập nhật." (`sqct`).
  - Tranh hùng 12 châu (`sq_tag_n`), dòng phụ "Công thành Chủ nhật 19:00 đến 21:00", nút "Xem" 87 × 31,5 (báo "Chức năng đang được cập
    nhật.").
  - Thẻ "Chưa có lượt nào đang diễn ra" / "Gặp NPC Quân Sư Trại trong doanh trại để khởi binh (Thống lĩnh trở lên).".
    Có lượt (`sqar.a6`): "<loại> đang diễn ra", "Khởi binh: X", "Còn …" (đếm mỗi giây như `sqar.a3`), rồi hai dòng của remake
    "Ải g / n: còn h / i quân phỉ" (sào huyệt: "Sào huyệt: còn h / i Thủ lĩnh"), "Bạn đã đánh k / l trận" thay bảng `sqar.b/a(sqz)`
    chưa đọc (CÒN MỞ), và "Vào ải qua NPC trong doanh trại" xanh; thẻ cao 128 [project đặt], mục tiêu tuần dời xuống
    ([23-danh-phi](events/23-danh-phi.md#bản-làm-lại)).
  - "Mục tiêu tuần" (lệnh 23), rồi mỗi mục tiêu: `sq_goal_n`, tên (`sqac.b`), "Bạn góp n", "b / c" hay "Đã đạt" xanh `31934b`, thanh
    149,5 × 11.
- **Thành viên** [Đo-ảnh]:
  - Đầu cột đậm 17: "Thành viên", "Cấp", "Chức", "Quân công".
  - Danh sách `panel_list` (20,3; 112,5) 479,5 × 264.
  - Dòng `row_card` 431,7 × 39, bước 46,1. Mỗi dòng: chấm online 14, mũ theo chức (Chủ soái `sq_role_4` vàng, Tinh binh `sq_role_1`
    đồng), tên đậm (Chủ soái `0c1c5a`, còn lại cam `d06b11`), cấp, chức, `sq_icon_merit` + số.
  - Chạm dòng để chọn (nền `row_card_selected`) [chưa REA cách hiện dòng chọn]. Hàng nút theo `sqi.b31`: **Mời** (`sqy.b`), **Đổi chức**,
    **Nhường** (Chủ soái), **Trục xuất** (remake hiện cho Quân sư, Chủ soái; game gốc kiểm lúc bấm) cùng hàng 4 nút với Tổng quan
    [Đo-ảnh `sq-thanhvien.png`]; ít nút hơn thì căn giữa [chưa REA vị trí].
  - Hộp Mời (B42), Đổi chức (D44, danh sách `sqy.h`), Nhường / Trục xuất (hỏi `UiKit.Ask`); lỗi C43 "Hãy chọn một thành viên trước",
    "Không thể chọn chính mình", D44 "Chức không hợp lệ".
- **Đơn xin** (Thống lĩnh trở lên) [Đo-ảnh `sq-donxin.png`, khung 685 px + 2,16 px/đơn vị]:
  - Bảng (20,8; 84,9) 477,8 × 266; thẻ 417,6 × 47,7 từ (31; 20) trong bảng, bước 56.
  - Mỗi thẻ: tên đậm 18, "Cấp X, N giờ trước" 16 xám; **Duyệt** xanh lá, **Từ chối** xám 93 × 30,6.
  - Chân "Đơn quá 48 giờ tự mất." tâm y 366,8; nút **Cách nhận người** xanh (151,4; 384) 216,7 × 36,6 mở hộp `sqbv` (Tự duyệt / Xét
    duyệt / Đóng, lời giải thích, ô Cấp tối thiểu, Lưu / Huỷ) [bố cục hộp chưa REA].
  - Trống: "Chưa có đơn xin nào.".
- **Nhật ký** [Đo-ảnh]:
  - Danh sách `panel_list` (20,3; 88,5) 479,5 × 339,7.
  - Dòng `row_card` 448 × 46,3, bước 52,8. Giờ "HH:mm dd/MM" (giờ máy) xám 14, nội dung 16. Theo ảnh `sq-tab5.png`; bảng chữ của
    `sql.a(JJ)` lại là giờ tương đối ("3 giờ trước"): dòng nào dùng cái nào CÒN MỞ.
- **Chưa vào sứ quân** [Đo-bin bảng chuỗi; chỗ đặt CÒN MỞ]:
  - Ô "Tìm theo tên sứ quân" và nút "Tìm" (Enter cũng tìm).
  - Mỗi dòng sứ quân: cờ, tên, "Cấp n, a/b, <cách nhận>", "Chủ soái: …", nút "Xin vào" (đã gửi đơn: "Huỷ đơn" xám; đầy hay Đóng: không
    nút [project đặt]).
  - Dưới cùng: "<", "Trang n / m", ">", "12 châu" (báo "Chức năng đang được cập nhật."), "Lập sứ quân".
  - Vừa rời: dòng đỏ "Bạn vừa rời sứ quân, còn chờ …" dưới danh sách, danh sách ngắn lại 24 [chưa REA vị trí, màu].
  - Hộp **Lập sứ quân** (`sqay`): ô tên, 8 ô cờ, dòng "<phí> Lượng, cần cấp <cấp>", **Lập** / **Huỷ** [nhãn nút OK và bố cục chưa REA].
- **Hộp thoại:** chữ nguyên văn ở docs/app/events/22-su-quan.md#hộp-thoại-chữ-nguyên-văn (khoá `clan.dialog.*`); câu cuối hộp Giải tán
  bị cắt trong bảng chuỗi ("Quân lương mất khi …"), remake đặt "… khi giải tán xong." [project đặt]. Hộp nhập / chọn dùng khung `sqbb`
  như hộp Khiêu chiến (`Windows/ClanDialogs.cs`), bố cục bên trong chưa REA (`HudClanSpec.Dialog`). Hộp xác nhận một câu dùng `UiKit.Ask`.
- **Lời mời** (`sqbs`, gói Clan loại 102): hộp "Lời mời" trên HUD (không cần mở bảng): người mời, cờ + tên, "cấp d, e/f quân", đếm ngược
  "tự đóng sau N giây", **Đồng ý** / **Từ chối** gửi lệnh 10 [bố cục chưa REA].
- **Lịch sử kênh sứ quân** (giao thức 10, S2C 252 `ClanChat`, như `s2c/1266`): lúc vào game và khi vào / rời sứ quân server gửi 30 dòng
  gần nhất, cờ thay = 1 thì client xoá các dòng kênh Sứ quân rồi thêm lại (`sqf.f(3)`, docs/app/events/22-su-quan.md#s2c1266-kênh-sứ-quân).
  Remake: `WorldHud.HearClanHistory` (`Screens/World/Hud/WorldHud.ClanChat.cs`), bỏ dòng của người bị chặn; các dòng này không đẩy
  vào khung chat nhỏ trên HUD [project đặt].

### Chi tiết sứ quân (sqbg)

Hộp mở khi chạm một dòng danh sách (chưa vào sứ quân), gửi lệnh 2; chữ, nút, cách mở / đóng ở
docs/app/events/22-su-quan.md#sqn-chi-tiết-một-sứ-quân-lệnh-2. Remake: `ClanDialogs.Detail` (`Windows/ClanDialogs.Detail.cs`), số ở
`HudClanDetailSpec`; mock `hud-clan-detail` (dòng 1: Tự duyệt, chưa xin, hạng 1), `hud-clan-detail-applied` (dòng 3: đã xin, có cáo
thị), `hud-clan-detail-closed` (dòng 5: Đóng, chỉ nút Đóng).

Toạ độ trong nội dung của khung `sqbb` (gốc trên trái, y xuống; rộng 420, cao 280 + hàng trống 12) [Đo code: jadx `com/g/r/sqbg`,
`sqcx.draw` 0x36df8d0, cỡ dòng `sqd.b()` qua `gdx_layout.py`]:

| Phần | x | y | Rộng × cao | Ghi chú |
|---|---:|---:|---|---|
| Cờ `sq_banner_n` | 5 | 6 | 64 × 80 | `padRight 14` |
| Tên (`chelthm18`, `0b1b59`) | 83 | 15 | 332 × 22 | khối 3 dòng 62 canh giữa trong 80 |
| "Cấp d, hạng m" (`regular16`, `26324f`) | 83 | 37 | 332 × 20 | |
| "Chủ soái: …" | 83 | 57 | 332 × 20 | |
| "Quân số: f / g" | 10 | 96 | 400 × 20 | khối 3 dòng 60 canh giữa trong 72 (hàng ở y 90) |
| "Thanh thế: …" | 10 | 116 | 400 × 20 | |
| "Cách nhận người: …" | 10 | 136 | 400 × 20 | |
| Ô cáo thị `row_card` | 0 | 166 | 420 × 64 | 9-patch 14 |
| Chữ cáo thị | 14 | 170 | 392 × 56 | xuống hàng, khối canh giữa, 20 mỗi dòng |
| Hai nút | 75 / 215 | 240 | 130 × 40 | cách 10; một nút (Đóng): x 145 |

Khác game gốc: dòng không xuống hàng của game gốc bị cắt "…"; remake để chữ tràn ra ngoài khung rộng (tên dài nhất 14 ký tự vẫn
vừa) [project đặt]. Chưa so trên máy (không dùng điện thoại).

## Màu và font theo code

Kiểm 30/11 theo yêu cầu "màu đọc từ code". Nhãn: **[Đo code]** là giá trị đọc trong binary (kèm lớp hay địa chỉ); **[Đo ảnh]** là
giá trị chỉ đo được trên ảnh. Công cụ (thư mục session, chép sang `scratchpad/hudart/`):
- `strref.py colors '<mẫu lớp>'`: in các màu tĩnh libGDX (`WHITE`, `FOREST`…), chuỗi hex, font `com.mh.sqey` mà từng hàm native đọc.
- `strref.py rgb '<mẫu lớp>'`: in các màu dựng bằng hàm `(III)Color`.
- `annot.py ĐỊA_CHỈ SỐ_LỆNH GOT`: in đoạn mã native kèm chuỗi.

### Code đặt màu theo những cách nào

- **Font** (`com.mh.sqey`, hàm dựng Java): mọi font vẽ chữ **trắng**, màu thật do chỗ vẽ nhuộm (Label, `font.setColor`).

  | Tên font | Mặt chữ, cỡ | Viền / bóng |
  |---|---|---|
  | `chelthm14/16/18` | chelthm 14 / 16 / 18 | không viền |
  | `chelthmbd14/16/18` | chelthm 14 / 16 / 18 | viền `Color.BLACK` (độ 0,1 / 0,2 / 0,5) |
  | `chelthmsd12/14` | chelthm 12 / 14 | bóng màu bảng `sqb.v` |
  | `chelthmbrown14` | chelthm 14, màu nâu riêng | có viền |
  | `regular14/16/18` | chelthm_regular | không viền |
  | `azuki24`, `azukibd16/24` | azuki | `bd`: viền BLACK |
  | `barmeneb18` | barmene_bold 18 | |
  | `rocket24*` | playfull_rocket 24, màu RED / BLACK / PURPLE / GREEN / ORANGE / GOLD / BLUE | viền trắng |

- **Skin** (`com.g.sqe.a()`, 0x26513e0):
  - LabelStyle `lb-white-*` = chelthm14/16/18 WHITE.
  - `lb-while-bd-*` = chelthmbd14/16/18 WHITE.
  - `lb-regular-*` = regular WHITE.
  - TextButton (`btn-*-bd-16`, `btn-tab*`) dùng chelthmbd16 WHITE.
  - Vì vậy **tiêu đề cửa sổ, chữ nút, chữ tab đều trắng viền đen** [Đo code; Đo ảnh: điểm tối nhất của viền là 000000 ở p10, p13,
    p16, p18, 00-map].
- **Bảng màu chung** `com.tlgdx.twelvelord.sqb` (clinit 0x2544304, `Color.valueOf` theo thứ tự trường):
  - `n` 416cae, `p` 0b1b59, `r` fe0000, `s` ff7f00, `t` 165526, `u` b4cce0, `w` 0f7a24, `x` 1565c0, `y` 8e24aa; `a` =
    `new Color(0,4; 0,4; 0,4; 1)` (666666), `v` = `new Color(0, 0, 0, 0,75)` (đen 75 %, nên bóng của `chelthmsd*` là đen mờ).
    Đã dò từng lệnh `SetStaticObjectField` sau `Color.valueOf` (30/11, xem [Bảng vật phẩm](#bảng-vật-phẩm-màu-theo-code)) [Đo code].
  - Thêm các chuỗi hex `d70000`, `dff712`, `eab308`, `b97611`, `00a900`, `e6ded1`, `d9c8b3`, `555555`, `837d76`, `077cef`, `06081a`.
- **Màu riêng của lớp:**
  - chuỗi hex trong bảng chuỗi: `com.g.r.sqa` và `com.g.p.sqcj` (1f8a3a, 5f6b85, d06a10, 26324f, cc2f27), `com.g.t.sqba` (màu kênh chat);
  - màu tĩnh libGDX đọc trong hàm vẽ;
  - `com.g.g.sqag` dựng màu bằng `sqag.a(r, g, b)`: thanh ghi r = w8, g = w4, b = w9, đã kiểm bằng 3 màu đo trên p16.
- **Lớp không đọc được màu:** nhiều lớp đọc màu qua jfieldID đã cache (cfields), không để lại tên trường. Ở những lớp này, giá trị
  lấy từ bảng màu hay màu riêng gần nhất với màu đo trên ảnh ("[Đo code giá trị, Đo ảnh chỗ dùng]").

### Màu đã đổi theo code

| Chỗ | Cũ | Mới | Nguồn |
|---|---|---|---|
| Chữ xanh đậm chung `HudWindows.Ink` (mọi cửa sổ) | 1C2A5E | **0b1b59** | `sqb.p` [Đo code giá trị; ảnh 0c1c5a] |
| Tiêu đề nhóm Menu `GroupInk` | 4A78B8 | **416cae** | `sqb.n` [Đo code giá trị] |
| Chữ phụ `Muted` | 5A6680 | **5f6b85** | hex của `com.g.r.sqa`, `com.g.p.sqcj`, `com.g.a.sqn` [Đo code] |
| Viền chữ tiêu đề cửa sổ (`Dialog`) | 123a78 | **000000** | chelthmbd18 viền BLACK [Đo code + Đo ảnh] |
| Viền chữ nút `Btn`/`BtnA`, tab `Tab`/`SetTab` | 123a78 / 3a3a3a / 7a4a00 / … | **000000** | chelthmbd16 [Đo code + Đo ảnh] |
| HUD: viền chữ HP, EXP, cấp | 2a0c0c / 0c200c / 14203c | **000000** | chelthmbd14 [Đo code font; Đo ảnh viền đen] |
| HUD: tên nhiệm vụ / mục tiêu / "Ấn để tìm đường" | FFD21F / 1EE61E / C8C8C8 | **ffd700 / 00ff00 / bfbfbf** | `Color.GOLD`, `GREEN`, `LIGHT_GRAY` trong `com.g.t.sqeb.k/m/n/a` [Đo code] |
| Khu vực: "Khu vực: N" | F0A000 | **ffa500** | `Color.ORANGE` trong `com.g.e.sqks.draw` [Đo code] |
| Khu vực: viền số khu | 4a3000 | **000000** | chelthmbd18 trong `com.g.t.sqgc.draw` [Đo code + Đo ảnh 16] |
| Thư: chữ "quà" | F0A000 | **ffa500** | `Color.ORANGE` trong `com.g.t.sqdf.e` [Đo code] |
| Bản thân: viền chữ thanh HP/EXP/thể lực | 202020 | **000000** | chelthmbd [Đo code font] |
| Nạp: nhãn "Lượng hiện có:", số | 5d2f16 / 5b2e16 | **5c2e16** | `sqag` clinit 0x3025a0c [Đo code] |
| Nạp: tên gói "Gói n" | 4b2c18 | **4a2c18** | như trên [Đo code] |
| Nạp: dòng ghi chú | 82331f | **82321e** | như trên [Đo code] |
| Nạp: viền tiêu đề, nút giá, HOT, Tặng thêm | 5a2a10 / 3a2408 / … | **000000** | chelthmbd [Đo code + Đo ảnh p16] |
| Tự động, Bạn bè (tên), Sứ quân (tên, nhãn chỉ số) | 0c1c5a / 0e1e5c / 192863 | **0b1b59** | `sqb.p` [Đo code giá trị] |
| Sứ quân: số liệu, cáo thị, "Cấp …", "Chủ soái" | 34405b / 38445e | **26324f** | `com.g.p.sqcj` [Đo code] |
| Sứ quân: dòng phụ | 727e95 | **5f6b85** | `com.g.p.sqcj` [Đo code] |
| Sứ quân: tên thành viên thường | d06b11 | **d06a10** | `com.g.p.sqcj` [Đo code] |
| Sứ quân: "Đã đạt" | 31934b | **1f8a3a** | `com.g.p.sqcj` [Đo code] |
| Sổ danh hiệu: "Chưa có", mô tả, "Cách lấy" | 767c87 / 3d4964 / d17b2e | **5f6b85 / 26324f / d06a10** | hex `com.g.r.sqa` [Đo code] |
| Bạn bè: "Lv n - Đang online" / offline | 2f9131 / 727e95 | **228b22 / bfbfbf** | `Color.FOREST`, `LIGHT_GRAY` trong `com.g.a.sqc.a` [Đo code] |
| Nhiệm vụ: tên / bước xong / bước đang làm / còn lại, mô tả | fd0d0e / c1c2c3 / 309232 / 0d0e0f | **fe0000 / bfbfbf / 228b22 / 000000** | `sqb.r`; `com.g.t.sqcn.draw` dùng `BLACK`; LIGHT_GRAY, FOREST [Đo code giá trị] |

### Đã đúng, hay còn theo ảnh

- **Đã khớp code, không đổi:**
  - Màu kênh chat (`com.g.t.sqba`: d6d6d6, ffb347, 9fd3ff, 8fe07a, ff9ac1, ff7a6e) [Đo code].
  - Chữ trắng của HUD, ô Khu, nhãn hàng sự kiện (`WHITE` trong `com.g.t.sqfq`) [Đo code].
  - Font của dòng danh hiệu: chelthm16 cho tên, regular14 cho trạng thái (`com.g.r.sqm.draw`). Chi tiết: chelthm18, regular14 [Đo code].
  - Bạn bè: regular18 (`com.g.a.sqc.a`). Nạp: chelthm14/16/18 (`com.g.g.sqag`) [Đo code].
- **Cỡ chữ:** cỡ trong code (14/16/18) là cỡ font msdf của game. Remake giữ cỡ Unity đã khớp bề rộng chữ trên ảnh.

### Màu đo lúc chạy (Frida, 30/11)

Đo trên máy thật, game 1.1.2, nhân vật ở Làng Thanh Khê. Dữ liệu thô của mọi cửa sổ (cả nhóm B) ở
`captures/ui2-2026-11-30/colors-runtime.json`. Ảnh và log từng lần chụp ở `captures/ui2-2026-11-30/frida/`.

**Cách đo:**
- Hook Java (`GlyphLayout.setText`, `Label.draw`, `com.a.sqd.*`) làm game thoát sau 10–20 s, có lẽ do bộ bảo vệ dò ArtMethod.
  Vì vậy chỉ dùng hai cách không sửa phương thức Java:
  - `scratchpad/hudart/frida/nativecolors.js`: `Interceptor` trên mã native của `com.a.sqd` (lớp font của game) trong
    `libgdx-flashds.so`: `setColor` 0x6c752c, các hàm vẽ `a9`…`a14` 0x6c98e0…0x6cbb00 và `b15` 0x6cc040. Ghi chữ, font (tra theo
    trường `com.mh.sqey`) và màu `BitmapFont` lúc vẽ.
  - `scratchpad/hudart/frida/stagewalk.js`: đi cây actor scene2d (chỉ đọc, chạy trên luồng vẽ). Ghi chữ, font, `style.fontColor`,
    màu actor và toạ độ của mọi `Label`.
- Mỗi lần gắn khoảng 5–8 s. Game không thoát lần nào.
- Script điều khiển máy: `scratchpad/hudart/frida/phone.sh` (khoá máy, chạm, kiểm tiêu điểm, `cap NAME`).
- Lưu ý khi chạm:
  - Thông báo Zalo hay hiện ở giữa phía trên màn; dùng `nobanner` để chờ nó tắt rồi mới chạm.
  - Chạm vào tab Hoạt động của Sứ quân luôn mở Zalo (có lẽ bong bóng chat Zalo nằm đúng chỗ đó), nên tab này chưa đo được.

**Kết quả** (giá trị dùng trong remake, nhãn [Đo Frida]). Chữ để trống màu là trắng; `bd` = viền đen, `sd` = bóng đen 75 %.

- **HUD:**
  - "1003/1003", "56,5%": chelthmbd14.
  - Số cấp: **azukibd16** (font azuki, trắng viền đen; trước đây vẽ chelthm).
  - Tên nhân vật: chelthmbd14.
  - Tên bản đồ: regular16 trắng (không phải EDEDED).
  - Nhãn hàng sự kiện: chelthmsd12, bóng 75 % đen.
  - "Khu 0", tab "Chính" / "Phụ": chelthmbd14.
  - Bảng nhiệm vụ: tên chelthm16 `ffd700`, mục tiêu chelthm14 `00ff00`, "Ấn để tìm đường" chelthm14 **`d1d1d1`** (không phải
    LIGHT_GRAY).
- **Menu:**
  - "Menu" regular18 `0b1b59`.
  - Tiêu đề nhóm regular14 `416cae`.
  - Nhãn mục regular14 `0b1b59` (trước đây 1E3C78).
- **Tự động:** mọi nhãn chelthm14 `0b1b59`. Dòng quái là CheckBox, cao 34.
- **Sổ danh hiệu:**
  - Tên dòng: chelthm16 `5f6b85` (chưa có).
  - Trạng thái: regular14 `5f6b85`.
  - Chi tiết: tên chelthm18 `5f6b85`, mô tả regular14 `26324f`, "Cách lấy" regular14 `d06a10`.
- **Nhiệm vụ:** tên regular18 **`ff0000`**. Các bước regular16: xong `bfbfbf`, đang làm `228b22`, còn lại và mô tả `000000`.
- **Bạn bè:** tên regular18 `0b1b59`, "Lv n - Đang online" regular16 `228b22`.
- **Sứ quân:**
  - Tên chelthm18 `0b1b59`; "Cấp …", "Chủ soái …" regular16 `26324f`.
  - Nhãn chỉ số regular16 `0b1b59`, số liệu regular16 `26324f`, cáo thị regular16 `26324f`.
  - Thành viên: đầu cột và tên Chủ soái chelthm16 `0b1b59`; cấp, chức, quân công regular16 `26324f`.
  - Nhật ký: giờ regular14 `5f6b85`, nội dung regular16 `26324f`.
- **Nạp:**
  - "Lượng hiện có:" chelthm16 `5c2e16`, số Lượng hiện có chelthm18 **`82321e`**.
  - Ghi chú chelthm16 `82321e`.
  - "Gói n" chelthm14 `4a2c18`, số Lượng của gói chelthm18 `5c2e16`, giá chelthmbd16 trắng, tiêu đề chelthmbd18 trắng.
- **Bản thân:**
  - Tên, "ID", "Ẩn Nón": chelthm14 `0b1b59`.
  - "+6" chelthmbd14 `ffd700`; chữ thanh thể lực chelthmbd14.
  - Tab Chỉ số: "ĐIỂM TIỀM NĂNG", "CHỈ SỐ" và số điểm regular16 `0b1b59`. Tên chỉ số regular16 **`000000`** (một dòng đỏ
    `ff0000`: Thân Pháp của nhân vật hệ Lôi; luật chưa rõ), số chỉ số chelthm16 `000000`.
  - Số tiền: regular16 `000000`.
  - Tab Kỹ năng: "Điểm kỹ năng", lời nhắc regular16 `000000`; số cấp kỹ năng chelthmbd14.
- **Kết quả Bạch Hổ:**
  - Trạng thái regular18 `0b1b59`.
  - Phiên và dòng "Cấp … Ngưỡng …" regular14 `3f3f3f` (DARK_GRAY).
  - Kết liễu regular16 `fe0000`.
  - Hạng chelthm18 `ff0000` / `0000ff` / `ffa500` / `000000`; tên, cấp, sát thương regular18 `000000`.
  - "Bạn: …" và số regular18 `0b1b59`.
- **Bảo Điển:** "Hiện chưa có mùa Bảo Điển nào" regular16 `666666` (bảng màu `a`).
- **Lật hình may mắn:** "Chọn vật phẩm để xem thông tin.", "Số lượt lật…" regular16 `000000`.
- **Khu vực:**
  - Tên bản đồ regular16 `0b1b59`; "Khu vực: N" regular16 `ffa500`.
  - "Dân số: n/20" regular16 `000000`. Khu đầy: số khu chelthmbd18 `ff0000` và "20/20" `ff0000`.
  - Đây là chỗ dùng `RED` của `com.g.t.sqgc.draw`. `ORANGE` chưa thấy; có lẽ cho khu gần đầy.
- **Hòm thư:**
  - Thư chưa đọc: tiêu đề chelthm14 `0b1b59`, người gửi regular14 `0b1b59`.
  - Thư đã đọc: cả hai `666666`.
  - Giờ regular14 `666666`; "quà" regular14 `ffa500`; "Chọn thư để xem nội dung.", "(Không có vật phẩm)" regular14 `666666`.
  - `FIREBRICK` của `com.g.t.sqdf.e` không hiện ở 4 thư hiện có (CÒN MỞ).
- **Cài đặt:**
  - Nhãn chelthm14 `0b1b59`.
  - Mốc thanh trượt ("50 %", "tối đa 120 %") regular14 `5a6a80`.
  - Chữ ô chọn chelthmbd16, nhưng ô đang chọn trông nâu đậm trên ảnh nên giữ 3a2400 [Đo ảnh].
  - Game 1.1.2 có thêm các dòng "Chữ thông báo", "Rung máy khi chí mạng" và mục "TỰ ĐỘNG"; remake có "Chữ thông báo", "Rung máy" (`SettingsWindow`, rà 03/12); mục "TỰ ĐỘNG" bỏ từ 04/12 theo ý người dùng; từ 10/12 chỗ đó là mục NHẶT ĐỒ (Tự nhặt rương + năm loại đồ, từ 17/12 thêm lọc trang bị theo giới và phẩm chất, [auto-fight-original](auto-fight-original.md#khác-với-bản-làm-lại) dòng 10), các dòng sau dời xuống 33. Bản làm lại thêm mục "TREO MÁY" trước TÀI KHOẢN (TÀI KHOẢN dời xuống 102, [auto-power-saver](auto-power-saver.md)).
- **Bản đồ thế giới:**
  - Bản 1.1.2 là màn scene2d mới (Dialog `com.g.e.sqkm` chứa `com.g.h.sqby`) có hình bản đồ; chi tiết ở mục
    [Bản đồ thế giới (đọc lúc chạy)](#bản-đồ-thế-giới-đọc-lúc-chạy-3011).
  - Tên thành azukibd24 trắng viền đen, thành đang đứng `ff0000`.
  - "(Lv.n)" regular14 `000000`, `ff7366` khi chưa đủ cấp.
  - Remake mới đổi màu, chưa đổi bố cục.
- **Chưa đo được:** tab Hoạt động của Sứ quân (lý do ở trên). Chữ do game vẽ thẳng bằng `BitmapFont` mà không qua `com.a.sqd` cũng
  không bắt được, ví dụ tên thành viên không phải Chủ soái; với những chữ này vẫn dùng giá trị code (`d06a10` của `com.g.p.sqcj`).
- **Bảng màu `sqb`** đã được agent khác sửa ở mục trên: `v` = `Color(0, 0, 0, 0.75)` là bóng của các font `sd`. Remake vẽ bóng này cho
  nhãn hàng sự kiện (`Shadow` 1 đơn vị). Không màu nào remake đang dùng dựa trên ánh xạ cũ của `w`/`x`/`v`.

## Bố cục đọc lúc chạy (treewalk.js, 30/11) — thay các số đo ảnh ở trên

Luật 30/11: số nào không đọc từ code hay từ game đang chạy thì là "Còn mở", không suy luận. Các mục nhóm A ở trên có số đo ảnh;
những số dưới đây thay chúng, và mã (các cửa sổ nhóm A trong `Hud/Windows/*Window.cs`, `Hud/Windows/SettingsWindow.cs`, `HudWindows.Dialog`) đã theo các số này.

**Cách đọc.** Có ba script, đều trong `.claude/skills/mock-ui/scripts/frida/`, đều chỉ đọc:
- `treewalk.js` đi cả cây scene2d. Mỗi actor ghi lớp, hộp trên stage, chữ, font và màu Label, drawable (lớp, inset 9 mảnh, cỡ vùng ảnh),
  pad của Table và trạng thái checked của Button.
- `heapfields.js` / `statfields.js` đọc trường của đối tượng đang sống và trường tĩnh.
- `treeshow.py LOG` in cây theo hộp y xuống như remake dùng.

Log và ảnh ở `captures/ui2-2026-11-30/tree/`. Toạ độ chữ lấy từ lệnh vẽ `com.a.sqd` (`nativecolors.js`). Ở `a13`/`a14`, tham số
là (rộng, x, y đỉnh tính từ dưới, căn): căn 8 trái, 1 giữa, 16 phải.

| Chỗ | Đọc được | Nguồn |
|---|---|---|
| Khung Dialog chung | NinePatch `panel_dialog_white` 20/20/44/20 (bảng nội dung lùi đúng chừng đó); góc `sqas` 36; tiêu đề `sqiu` 240 × 40, đỉnh cao hơn khung 5; nút đóng 36 × 36 sát góc trên-phải; tab `btn-tab` NinePatch 14 bốn phía, TextButton 116 × 32 | treewalk: 8 cửa sổ |
| Cửa sổ quá cao bị thu | Sổ danh hiệu 1068/1143 = 0,9344, Bản thân 1068/1079 (gốc Dialog lớn hơn stage) | treewalk |
| Bạn bè | khung 300,70 468 × 354; ScrollPane (20, 44) 428 × 290; danh sách lùi 14; tên regular18 (24, 14), dòng hai regular16 (24, 36); bước dòng 46 (hằng `com.g.a.sqc.a` = 46) | treewalk + sqd + statfields |
| Nhiệm vụ | khung 233,65 602 × 364; tab (183 / 301, 44); nội dung (20, 76) 562 × 268, chữ lùi 14; tên đỉnh 14, bước 36 + 20n, mô tả ngay sau | treewalk + sqd |
| Sổ danh hiệu | khung 700 × 518 (thu 0,9344 ở 207,4; 4,8); tab y 46, rộng 116 / 138 / 116 / 116 ở x 103 / 221 / 361 / 479; danh sách (20, 86) 340 × 400, dòng (50, 106 + 66n) 280 × 60, chữ (66, 11) / (66, 33); chi tiết hình (372, 86) 308 × 72, khung (372, 162) 308 × 272, tên đỉnh 14, trạng thái 42, mô tả 65 dòng 20; nút Đeo / Tháo y 442 (Java) | treewalk + sqd + jadx |
| Sứ quân | khung 274,16 520 × 462; tab x 24 + 118n, y 46; Tổng quan, Hoạt động, Thành viên, Nhật ký: mọi hộp và chữ như chú thích trong mã | treewalk + sqd |
| Tự động | khung 284,14 500 × 466 (nội dung 460 ở (20, 44), cuộn 348, nút 130 × 40 ở (185, 400)); mọi nhãn chelthm14, CheckBox 32, số thứ tự 1…7 dưới quân | stagewalk + jadx |
| Nạp Lượng | khung `sqf` (34, 42) 1000 × 454; ScrollPane `sqj` (58, 78) 952 × 400; `sqai`: đầu 48, ô thẻ 146 × 332, cách 8, lề 18; chữ đầu và thẻ theo lệnh vẽ | heapfields + treewalk + sqd |
| Cài đặt | khung 274,22 520 × 450; nội dung cuộn 480 × 1112 với đủ các mục của 1.1.2 (đã dựng lại: thêm Chữ thông báo, Rung máy, ÂM THANH, Âm lượng, THÔNG BÁO, TÀI KHOẢN; TỰ ĐỘNG bỏ 04/12 nên bản làm lại cao 899); ảnh thanh chọn `set_seg_track/on/press` (sqh cK/cL/cM) và thanh trượt `set_slider_*` (sqh fm/fn/fo/fp) đọc từ bảng chuỗi `sqeq`/`sqeu`; ô sửa đồ mờ 0,35 khi tắt "Tự sửa" (game gốc; bản làm lại bỏ mục này) | treewalk + bảng chuỗi |
| Khu vực | khung 314,78 440 × 339; màu đỏ của số khu và "n/20" theo trường `g` = 2 của `com.mh.squd` (không theo số người: 15/20 cũng đỏ); `HudState.zoneStatus` | heapfields + sqd |
| Thư / Sự kiện / Bạch Hổ | khung 166,23 736 × 448 / 286,79 495 × 337 / 233,13 602 × 469 | treewalk |
| Chỉ số Bản thân | `com.g.t.sqax`: a = Cường Lực, Nội Lực, Thân Pháp, Thể Lực; b = 6 chỉ số; c = byte [0, 2, 1, 0]; d 40, e 5, f 5, g 24 | statfields |

### Còn mở (nhóm A, phần chung, Cài đặt)

- **Phải trả lại cài đặt "Bảng ghép" trên máy.** Ngày 30/11, một lần vuốt để cuộn Cài đặt đã kéo nhầm thanh "Bảng ghép" từ 100 %
  xuống 50 % (dump `t-settings.log` trước lúc vuốt vẫn ghi 100 %). Lệnh chạm nút + để trả lại bị chặn. Người dùng cần chỉnh lại
  100 % trên máy.
- **Luật tô đỏ chỉ số Bản thân.** Byte `sqax.c` = [0, 2, 1, 0], và nhân vật hệ Lôi có Thân Pháp (c = 1) đỏ. Muốn biết luật (c so
  với hệ nào) cần đọc một nhân vật hệ khác hoặc đọc mã `sqax.draw` 0x36dc9f0. Remake chưa tô.
- **Màu chữ mục đang chọn của thanh chọn Cài đặt.** Label đọc là trắng, nhưng ảnh cho thấy nâu, nên màu đổi lúc vẽ. Remake giữ 3a2400.
- **Màu cam (ORANGE) của khu.** Trường `g` = 1 đã thấy ở một lần đọc, nhưng chưa đọc màu cùng lúc.
- **FIREBRICK của `sqdf.e` trong Hòm thư.** Bốn thư đều có i/j = true, nên chưa gặp trường hợp dùng màu này.
- **Hình vẽ tay của lớp tự vẽ** (không có trong cây actor):
  - nền dòng `com.g.p.sqce` / `sqcb` (`sqen.draw`) và nền ScrollPane "inventory";
  - thanh `com.g.p.sqat`;
  - rãnh, viên, núm trong `sqeq` / `sqeu`;
  - ảnh thẻ Nạp trong ô (lùi ~2, xuống 11,5 trên ảnh), tấm tiêu đề cam, nhãn vàng, hình `iap_pile`, nút giá của Nạp;
  - chấm online và popup của Bạn bè;
  - bước dải kỹ năng và ô tích con trong Tự động.

  Các chỗ này giữ số đo ảnh cũ. Cần hook native vẽ (NinePatch / SpriteBatch.draw trong `libgdx.so`), chưa làm.
- **Trạng thái chưa có trên máy:** chưa vào sứ quân, nút của Chủ soái, Đeo / Tháo khi đã có danh hiệu (chỗ nút lấy từ Java), bạn
  offline, thẻ HOT / đã mua / tặng thêm.
- **Bản đồ thế giới 1.1.2:** đã dump (mục [Bản đồ thế giới (đọc lúc chạy)](#bản-đồ-thế-giới-đọc-lúc-chạy-3011)); remake dựng lại ở daf54fa9 (`WorldMapWindow`, rà 03/12).
- ~~**Bản thân:** đã dump (`t-self*.log`, thu 0,9898). Khung khớp số cũ, nhưng chưa đổi từng phần tử bên trong theo dump.~~ Đã đổi 03/12: mục [Bản thân: bố cục theo dump và giả lập](#bản-thân-bố-cục-theo-dump-và-giả-lập).
- **Chuyển sang Còn mở (rà soát 30/11, chưa đọc được từ code hay Frida).** Mã giữ giá trị hiện có, có chú thích
  "CÒN MỞ" ở từng chỗ:
  - **Joystick:** núm đi tối đa 40 (cần hằng của `com.g.t.sqct`). Vùng chạm đã sửa theo Frida thành actor `sqct` 449 × 250 ở góc
    dưới-trái, thay 260 × 260.
  - **Ô nhập tf-18:** nền chưa đọc (`default`/`tf-14` dùng `khung-12`).
  - **Chữ thời hạn danh hiệu:** thứ tự ghép trong `com.mh.ae.sqe.a8` 0x2305760.
  - ~~**Bản đồ thế giới:** chữ đỏ theo vùng đang chọn hay vùng đang đứng.~~ Đã rõ (30/11): đỏ = vùng đang chọn (`sqby.u`), xem mục
    Bản đồ thế giới (đọc lúc chạy).
  - **Lật hình may mắn:** thẻ do `com.g.t.sqfs` tự vẽ. Lưới 172 × 172 ở (34, 58) và khung chi tiết (225, 44) 250 × 200 đã đọc
    (treewalk); ảnh thẻ thì chưa.
  - **Cụm góc phải (`com.g.t.sqfq` tự vẽ):** nền mờ sau tên map, ảnh chấm đỏ thư, cách lật nửa dưới của ô Khu.
  - **Bảng nhiệm vụ HUD:** trạng thái thu lại (khoảng trượt −290).
  - **Trò chuyện:** kênh mở đầu khi bấm nút mở rộng khung chat.
  - **Phúc lợi:** ảnh icon từng tab.
  - **Màn hẹp hơn 1068:** cách game thu nhỏ.

## Bản đồ thế giới (đọc lúc chạy, 30/11)

Game 1.1.2 không còn dùng màn J2ME cũ (`com.mh.sqlf`/`sqla`, remake đang dựng theo nó). Bấm nút bản đồ ở HUD mở Dialog
`com.g.e.sqkm`, trong đó có `com.g.h.sqby` (Group "WorldMap"); bảng toạ độ ở `com.g.h.sqbx`. Nguồn:
- jadx: `com/g/h/sqby.java` (hàm dựng còn Java), `sqbx.java`, `com/g/e/sqkm.java`, `sqkq.java`, `com/g/h/sqcb.java`.
- JNI trace từng hàm native (`scripts/jni/trace.sh`), log ở `captures/worldmap-2026-11-30/jni/`.
- Frida đọc một lần khi bản đồ mở, đứng ở Làng Thanh Khê khu 0, nhân vật cấp 121 (`captures/worldmap-2026-11-30/worldmap.js`, log
  `f1-*.json`), rồi một lần sau khi chạm Cổ Phong (`f2-*.json`). Ảnh máy: `s1-open.png`, `s2-select-cophong.png`.

Toạ độ: stage 1068 × 500 y lên (như scene2d). Cột "y xuống" trong bảng vùng tính từ góc trên-trái ảnh bản đồ 1080 × 720.

### Khung, nền, cuộn

| Phần | Giá trị | Nguồn |
|---|---|---|
| Dialog | `sqkm extends Dialog("", skin, sqe.M)`, modal, không kéo, xoá content table; đặt toàn stage `setBounds(0, 0, W, H)` | jadx sqkm; trace `km_a1` |
| Nút đóng | `new Button(skin, "btn-close")`, 36 × 36, ở `(W − 36 − 18, H − 36 − 18)` = (1014, 446); vùng ảnh 38 × 38 | trace `km_a4` (hằng 36, −18); Frida |
| Nền mờ | Image phủ cả `sqby` (1068 × 500), `Scaling.fill`, màu `(0.4, 0.4, 0.4, 1)` = 666666, không chạm. Ảnh là bản thu nhỏ của `mm.png` (texture 33 × 22, Pixmap RGB888 lọc BiLinear, `sqby.a(Pixmap)`). Chỉ lộ ra khi stage rộng hơn 1080 | jadx sqby; trace `a16_s`; Frida |
| Ảnh bản đồ | `mm.png` → texture lọc Linear 1080 × 720, Image (0, 0, 1080, 720) trong Group 1080 × 720 (`sqbx.b`, `sqbx.c`). File: `games/Assets/GameAssets/unclassified/mm.png` (1080 × 720, cùng cỡ texture đọc được) | jadx sqby; Frida |
| Cuộn | Group nằm trong `sqbz` (WidgetGroup + phím) trong `ScrollPane(skin, "scroll-pane-none")` (0, 0, W, H), cuộn cả hai chiều, không overscroll, thanh cuộn không mờ dần. Trên máy: maxX 12, maxY 220 | jadx sqby; Frida |
| Cuộn lúc mở | `sqby.a(boolean)` đưa tâm hộp chạm của vùng đang chọn vào giữa: scrollX = clamp(x + w/2 − W/2), scrollY (từ trên) = clamp(y + h/2 − H/2). Thanh Khê: (0, 220) tức thấy nửa dưới bản đồ | trace `a10_bool`; Frida sx 0, sy 220 |
| Ảnh `sqla.a` | Image `sqkm.e` ở (20, H − cao − 50), không chạm, chỉ hiện khi `sqla.b`; lần đọc không thấy | trace `km_a4`, `km_b3`, `km_a1` |

### 17 vùng

Tên: `sqbx.m`. Hộp chạm: Actor `sqbx.n` (x, y xuống, w, h), có `sqcb`. Tên: Label `sqe.c(tên, "lb-azuki-bd-24")` (azukibd24, font
scale 0.5, lineHeight 23, hộp cao 26), `setPosition(o.x, 716 − o.y, 2)` tức tâm-trên ở (o.x, y xuống o.y + 4); cũng nhận chạm.
Cấp: Label `"lb-regular-14"` (regular14, font scale 0.3, hộp cao 14,9), tâm-trên ở `sqbx.q`. Khoá: Image `lock` 26 × 31 (ảnh 52 × 63)
ở `sqbx.p` lệch (−4, −5). Bảng `r/s/t/u` của `sqbx` là các bảng gốc, `n/o/p/q` = gốc × 1,2 (`sqbx.a` = 1.2).

| # | Vùng | Hộp chạm (x, y xuống, w × h) | Tên: tâm-trên (rộng × cao) | Cấp: tâm-trên | Khoá: trái-trên | Cấp yêu cầu (máy) | Khoá (máy) |
|---|---|---|---|---|---|---|---|
| 0 | Thanh Khê | 386, 445, 74 × 60 | 424, 496 (98 × 26) | 424, 521 | 410, 458 | 0 | – |
| 1 | Vân Sơn | 701, 420, 74 × 60 | 738, 472 (76,5 × 26) | 738, 497 | 724, 433 | 10 | – |
| 2 | Cổ Phong | 209, 497, 77 × 60 | 247, 561 (86,5 × 26) | 247, 586 | 234, 510 | 130 | có |
| 3 | Hồng Giang | 746, 331, 77 × 60 | 785, 383 (108 × 26) | 785, 408 | 771, 344 | 20 | – |
| 4 | Lạc Cốc | 506, 350, 77 × 60 | 545, 402 (72 × 26) | 545, 427 | 531, 363 | 40 | – |
| 5 | Tân Trạch | 598, 312, 77 × 60 | 636, 304 (95 × 26) | 638, 374 | 622, 325 | 110 | có |
| 6 | Nguyệt Đàm | 655, 211, 77 × 60 | 694, 268 (115 × 26) | 733, 293 | 680, 212 | 100 | – |
| 7 | Bạch Nham | 437, 242, 77 × 60 | 475, 294 (106,5 × 26) | 475, 319 | 462, 255 | 50 | – |
| 8 | Lam Lĩnh | 310, 252, 77 × 60 | 348, 244 (86 × 26) | 348, 302 | 334, 265 | 120 | có |
| 9 | Cửu Phong | 533, 185, 77 × 60 | 571, 237 (98,5 × 26) | 571, 262 | 558, 199 | 30 | – |
| 10 | Tiên Cốc | 708, 120, 77 × 60 | 746, 112 (78 × 26) | 750, 91 | 733, 133 | 70 | – |
| 11 | Tam Khê | 521, 110, 77 × 60 | 559, 150 (82 × 26) | 559, 175 | 555, 105 | 80 | – |
| 12 | Phong Nguyên | 324, 125, 77 × 60 | 362, 177 (133,5 × 26) | 410, 202 | 358, 120 | 60 | – |
| 13 | Huyền Hồ | 233, 82, 77 × 60 | 271, 134 (90,5 × 26) | 271, 158 | 267, 77 | 90 | – |
| 14 | Luyện Ngục | 250, 336, 77 × 60 | 288, 388 (108,5 × 26) | 288, 413 | 284, 331 | 30 | – |
| 15 | Thiên Môn | 742, 182, 77 × 60 | 818, 244 (94 × 26) | 830, 269 | 790, 177 | 0 | có |
| 16 | Mẫu Sơn | 461, 48, 77 × 60 | 499, 76 (79 × 26) | 499, 101 | 495, 43 | 0 | có |

Hai cột cuối là dữ liệu server của lần đọc này, không phải hằng của client.

### Dữ liệu và luật

| Mục | Luật | Nguồn |
|---|---|---|
| Dữ liệu | Mở xong, `sqkm` xin `"M99"` (`sqne.a("M99", sqgg)` = `c2s/11 "M99"`). Khi `s2c/11 "M99"` về, `sqkq.run` gọi `sqby.a(boolean[])` (khoá = `sqjn.h`, byte khoá), `sqby.b(int)` (vùng đang đứng = chỉ số mapId hiện tại trong 17 mục đầu, `sqbx.a(sqjn[], String)`), `sqby.a(int[], int)` (cấp = `sqjn.k`, cấp nhân vật `sqcc.f.M`) | trace `km_a1`, `km_a5_stage`, `kq_run`, `bx_a12_locks`, `bx_b13_levels`, `bx_a8_find`; gói ở events/08-server-map-zone.md#world-map |
| Tên vùng | Actor color `RED` cho vùng đang chọn (`i == u`), `WHITE` cho vùng khác; màu font của style trắng. Font azukibd (bd = viền đen sẵn trong font) | trace `a5_i` (`cmp w23, w22`); Frida: mở `u = 0` Thanh Khê ff0000, chạm Cổ Phong → `u = 2`, Cổ Phong ff0000, Thanh Khê ffffff |
| Đỏ nghĩa là gì | **Vùng đang chọn**, không phải vùng đang đứng. Vùng đang đứng có dấu `map-hero` riêng | như trên (sau khi chạm, `y` vẫn 0, dấu nhân vật vẫn ở Thanh Khê) |
| Chữ cấp | `"(Lv." + cấp + ")"` (`sqbx.b(int)`). Ẩn khi vùng là vùng đang đứng (`i == y`) hoặc cấp ≤ 1 (`sqbx.a([I,I,I)`, `sqbx.b(I)`). Màu `sqby.e` = `Color(1, 0.45, 0.4, 1)` = ff7366 khi cấp yêu cầu > cấp nhân vật (`sqbx.c(II)Z`: `cmp; b.le`), không thì `BLACK` | trace `b4`, `bx_a15_text`, `bx_b14_str`, clinit sqby (hằng 0.45, 0.4 ở 0x5c7e28, 0x5c7b60), disasm 0x318705c; Frida: (Lv.130) ff7366 ở cấp 121, (Lv.120) đen |
| Khoá | Image `lock` của vùng hiện khi `v[i]` (byte khoá của server) = true. Không theo cấp: Lam Lĩnh 120 và Tân Trạch 110 khoá dù nhân vật cấp 121, Tam Khê 80 không khoá | trace `a2_bools`; Frida |
| Dấu đang chọn | Image `hand` (sqh.j, vẽ 22 × 27, ảnh 45 × 54) ở trái-dưới = (x + w/2, tâm-y hộp chạm − 27) y lên, tức trái-trên (x + w/2, y + h/2) y xuống | trace `a5_i`; Frida (423, 218) với Thanh Khê, (247,5; 166) với Cổ Phong |
| Dấu đang đứng | Image `map-hero` (sqh.bm qua `sqi`, 40 × 46) căn giữa hộp chạm, đáy ở mép trên hộp: (x + w/2 − 20, 720 − y + nhún) y lên. Nhún: `o = (o + dt) mod 1.2`, thêm `1 − cos(2π·o / 1.2)` (0…2 đơn vị, chu kỳ 1,2 s). Vùng ngoài 0…16 (`b(int)`, `cmp 0x11; b.hs`): `y = −1`, ẩn dấu | trace `b6_i`, `act7`, `bx_a11_f` (hằng 2π, 1.2); Frida y = 275,6 và 276,5 ở o = 0,98 / 0,40 |
| Chạm | `sqcb.clicked` bỏ qua khi ScrollPane đang kéo/lia/trượt, rồi gọi `sqby.c(i)`: `sqbx.a(i, u, v)` trả 1 khi chạm vùng khác (chọn: `a(i)`), 2 khi chạm lại vùng đang chọn mà vùng không khoá (vào thành: `sqaq.f(i)`) | trace `sqcb_clicked`, `a19_static`, `c13_i`, disasm `bx_a6_IIZ` |
| Nút "Vào thành" | `sqe.b("Vào thành", "blue-bd-2-16")`, `(round(W/2 − 70), 10, 140, 42)` = (464, 10). NinePatch lề 14 bốn phía: up 124 × 40, down 105 × 40, disabled 104 × 40. Chữ chelthmbd16 trắng, căn giữa. `setDisabled(!sqbx.a(u, v))`: tắt khi vùng đang chọn khoá (hoặc ngoài 0…16). Bấm → `sqby.a()` → `sqaq.f(u)` → `sqkm.f` gửi `c2s/13 ("M99", u)` | jadx sqby; trace `c12`, `a9`, `km_f7`, `bx_a5_IZ`; Frida dis = false với Thanh Khê, true với Cổ Phong |

### So với remake (`WorldMapWindow` ở `Hud/Windows/WorldMapWindow.cs` + hằng ở `Runtime/UI/Specs/HudWorldMapSpec.cs`)

Danh sách khác biệt cũ (11 mục, trước daf54fa9) đã sửa hết; rà lại code 03/12:

1. Nền `unclassified/mm` trong ScrollRect cuộn hai chiều, phía sau là bản thu nhỏ mờ `BlurW × BlurH` màu 666666 (`WorldMapBlur`).
2. 17 vùng theo bảng trên (`HudWorldMapSpec.Regions`), chỉ số = thứ tự `sqbx.m` (Thanh Khê 0).
3. Cấp lấy từ dữ liệu `"M99"` (`WorldMapRules.LevelOf`), ẩn ở vùng đang đứng và cấp ≤ 1 (`LevelVisible`), màu ff7366 / đen.
4. Ảnh `lock` theo byte khoá (`LockedOf`), dấu `map-hero` nhún (`WorldMapHeroBob`, `WorldMapRules.Bob`), hộp chạm 74/77 × 60 (`Hu.Hit`).
5. Bàn tay 22 × 27 ở (x + w/2, y + h/2) hộp chạm (`HandTopLeft`); chạm lại vùng đang chọn thì vào thành (`WorldMapTap.Enter`).
6. Nút "Vào thành" 140 × 42 đáy cách 10, tắt khi vùng khoá (`EnterEnabled`), bấm gửi qua `EnterRegion` (Online: gói EnterRegion 27 lên server, server kiểm khoá rồi trả Map hay Notice, xem [map-travel](map-travel.md#bản-làm-lại-so-với-game-gốc); cấp, khoá lấy từ gói WorldMap 28); nút đóng 36 × 36 cách mép 18.
7. Cuộn lúc mở đưa vùng đang chọn vào giữa (`WorldMapCentre`, `ScrollFor`); tên azuki 24 cao 26, cấp 14 cao 14,9.

### Còn mở (Bản đồ thế giới)

- **Vùng được chọn lúc mở khi đứng ngoài 17 vùng** (ví dụ Hang Bạch Hổ M24, Luyện Ngục 5–6). Lần đọc này đứng ở Thanh Khê nên
  `u = y = 0`. Giá trị truyền vào `sqby.a(int)` trong `sqkm.a(Stage, boolean)` (0x2e58274, chỗ `[sp, 0x30]`) chưa đọc hết.
- **Cấp yêu cầu bằng cấp nhân vật:** code là `cmp; b.le` (bằng thì đen), chưa gặp trên máy.
- **Có cuộn khi chạm chọn vùng không:** `c(i)` không gọi `a(boolean)` trong trace; lần đọc sau khi chạm vẫn (0, 220), nhưng Cổ Phong
  cũng kẹp về 220 nên không phân biệt được.
- **Ảnh `sqla.a` (`sqkm.e`)** và cờ `sqla.b`: chưa thấy hiện, chưa biết là ảnh gì.
- **Ảnh 9 mảnh của `blue-bd-2-16`** (tên vùng ảnh) và ảnh của `btn-close`: Frida chỉ đọc được cỡ texture (124/105/104 × 40 lề 14;
  38 × 38), chưa đọc tên.
- **Nửa trên bản đồ** (Tiên Cốc, Tam Khê, Phong Nguyên, Huyền Hồ, Mẫu Sơn) chưa chụp: không vuốt trên máy. Toạ độ đã đọc từ code.
- **Nội dung `mm.png`** chỉ so bằng mắt với ảnh máy (cùng nhà, núi, cây); cỡ khớp 1080 × 720. `sqj.a(pixmap, "mm")` chưa đọc.
- **Tham số căn của chữ cấp** (`setPosition(FFI)` trong `sqby.b()`): trace không in số căn. Cột "Cấp: tâm-trên" lấy từ hộp Frida (khớp cả 14 nhãn đang hiện), không từ hằng.

## Bản thân: thứ tự ảnh chờ ô trang bị

Đã kiểm ngày 30/11 trên `captures/ui1-2026-11-29/01-avatar.png`: so icon các món đang mặc với `data/icons` và `data/items.json`.

| Ô | Món đang mặc | Loại |
|---|---|---|
| Trái hàng 1 (trông như dây chuyền) | Vòng Anh Hùng (mã 130, icon 73) | 0 Nón |
| Phải hàng 2 (trông như mũ tím) | Nhẫn Quỷ (mã 366, icon 154) | 3 Nhẫn |
| Phải hàng 3 | Dây Chuyền Chữ Thập (mã 711, icon 311) | 9 Dây chuyền |

Thứ tự đúng là: trái Nón, Áo, Giày, Tóc, Huy hiệu; phải Vũ khí, Nhẫn, Dây chuyền, Cánh, Thú. Các ô trống thấy trên ảnh (tóc,
huy hiệu, cánh, thú) khớp ảnh chờ. Mã trong `Hud/Windows/SelfWindow.cs` (`HudSelfSpec.Equip.Left = {0, 1, 8, 2, 3}`, `Right = {4, 5, 9, 6, 7}`,
chỉ số ô của `equip_slot_placeholders`) đã đúng thứ tự này, nên không đổi mã. [Đo-ảnh + bảng vật phẩm] Chỉ còn ảnh chờ của các ô
đang có đồ là chưa thấy trên máy.

## Bản thân: bố cục theo dump và giả lập

Đọc 03/12 (nhóm ui-b), không dùng máy. Ba nguồn: dump treewalk 30/11 (`captures/ui2-2026-11-30/tree/t-self*.log`, hộp actor), lệnh vẽ
chữ Frida 30/11 (`captures/ui2-2026-11-30/frida/c8-self-n.log`, `com.a.sqd` a12/a14), và giả lập các hàm vẽ tay bằng `scripts/jni/emu`
(kịch bản `scratchpad/emu/mk_sqp.py`, `mk_sqdn.py`, `mk_plus.py`). Giả lập `sqp.draw` với phông thật (`sqd.b()`: regular16 20, chelthm14 /
chelthmbd14 17) cho lại đúng từng số Frida: tên (207, 155, 446), chữ ba thanh (259, 173 / 149 / 125), ô trang bị (132, 379). [Đo code + Frida]

Gốc Dialog 1079 × 505,2 thu K = 1068/1079 = 0,9898 quanh gốc (0, 0) của stage, nên toạ độ Batch (y lên, trước khi thu) đổi sang remake:
x = bx · K − 102, đỉnh = 500 − (by + h) · K − 7 (gốc nội dung `HudSelfSpec.BoxX/BoxY`). Mọi số trong `Specs/HudSelfSpec.cs` theo bảng này.

| Phần | Công thức (Batch, y lên) | Nguồn | Remake (nội dung, y xuống) |
|---|---|---|---|
| Khung trái `sqp` | NinePatch `panel_list` (`com.d.sqk.aB`, 14) ở hộp actor (122, 71) 250 × 385 | `sqp.draw` 0x30943d8 → `aB.draw` 0x3094df4; treewalk | `LeftPanel` (18,8; 41,6) 247,5 × 381,1 |
| Biểu tượng hệ | `sqds.a(Batch, 132, đáy, hệ)`, cỡ `sqds.b()` = `sqds.c()` = 23 (ô của `elementsicon` 184 × 46, nửa cỡ); tâm dọc trùng tâm dòng tên: đáy 426 | 0x3095bfc; giả lập (đổi b/c thì tên dời theo) | `ElementRect` (28,7; 48,6) 22,8 |
| Tên | `sqey.q` (chelthm14) màu `sqb.p`, `a(Batch, tên, 207, 155, 446, 8, "...")`: rộng 207, x = 132 + 23, đỉnh 446, căn trái, cắt "..." | 0x3097354; Frida a14 (207, 155, 446) | `Name` (51,4; 51,6) 204,9 × 16,8, cỡ 14·K, `Ellipsize` |
| "ID: …" + nút chép | Label chelthm14 0b1b59 (184,1; 80,4 stage) 95 × 16; Image `ic_copy` 20 × 20 (282,1; 78,4) | treewalk `sqav` | `Id`, `CopyRect` |
| Ẩn Nón | CheckBox: Image 26 × 26, Label chelthm14 0b1b59 47 × 16 | treewalk | `HideHat.Box` (26,7; 391,1), `Label` (56,4; 396) |
| Ẩn Cải Trang | CheckBox như Ẩn Nón, x = mép phải ô Ẩn Nón + 14, cùng y; chỉ hiện khi máy chủ bật cờ `s & 1` | 1.2.1 `com.g.i.sqp.g()` 0x335f2f8 (x), `l()` 0x336984c (`setVisible`) | `HideCostume.Box`, `Label`; hiện khi đã nhận gói Costume |
| Ẩn Chỉ Số (thẻ Chỉ số) | CheckBox ngay dưới bảng chỉ số, chỉ hiện khi máy chủ bật cờ `s & 4`; bấm gửi `c2s/7 u8 3; u8 ẩn` | 1.2.1 `com.g.f.sqbx.P`, `h()` 0x2c4b864, gửi `sqmz.d(Z)` 0x16e6c50 | `HideStats.Box`, `Label`; hiện khi đã nhận gói StatsHidden. Ngang: góc dưới trái khung thẻ, cùng hàng Ẩn Nón; dọc: cột phải, ngang dòng Danh Vọng [project đặt: bảng dài hơn game gốc một dòng] |
| Thanh HP / EXP / thể lực | rãnh `hud_bar_trough` (`sqk.M`) 202 × 22 ở (158, 152 − 24n); thanh `sqk.N/O/P` cao 20 ở (158, 153 − 24n), rộng = phần đầy; icon `sqh.x/y/w` ở (132, 152 − 24n) đáy trùng đáy rãnh, cỡ nửa ảnh CDN (24 × 22, 23 × 22, 23 × 22); chữ chelthmbd14 trắng căn giữa x 259, đỉnh = đỉnh thanh | `sqp.draw` 0x309a8b0…0x309f2f8; giả lập; Frida (259, 173/149/125) | `Bar.*`, `StatBar(row)`. Thanh thứ ba (`sqk.P` = `hud_bar_gold`, icon hạt đậu; trước đây tài liệu này gọi tạm là "thể lực") trong remake là **thanh vàng**: điểm và mức đầy do server gửi trong CharacterInfo (`HudState.Character.GoldBar` / `GoldBarCap`, `Bar.GoldBar*`), phần đầy kẹp ở đầy khi điểm lớn hơn mức đầy, chữ là số thật `điểm/mức đầy` ([games/README.md › Thanh vàng](../../games/README.md#thanh-vàng)) |
| Ô trang bị | `slot_empty` + `sqf.a` ở (132 / 314, 379 − 50n) | 0x3098670; Frida | `Equip.*` (không đổi) |
| Dấu chọn ô trang bị | `sqbv.a(Batch, x, y, 48, 48, parentAlpha)` trên ô `sqp.c` | 0x3099644; giả lập (c = 3 → (132, 229)) | `_equipFocus` |
| Ô tiền | `com.g.t.sqdn.a(Batch, x, y, w, Z)` 0x381c0c4 từ `sqca.draw`: ba ô `box_money` (`sqk.aV`, 12) rộng (w − 20) / 3, cao 32, cách 10; trên máy ô đầu (122, 30), rộng 160, bước 170 | giả lập `sqdn.a4/a12/a9`; khớp ba chữ Frida | `Money.X/Y/W/H/Step` |
| Icon tiền | `sqj.b(Batch, sqh.E/F/D, x + 6, y + (32 − h) / 2)`; cỡ `sqj.c/d` = nửa ảnh CDN, cắt số: Xu 24 × 23, Xu khóa 26 × 25, Lượng 33 × 19 (ba chữ Frida 155 / 327 / 504 chỉ khớp với 24, 26, 33) | giả lập + Frida | `Money.XuIcon…` |
| Số tiền | regular16 màu `sqdn.i` (Frida 000000), x = ô + 6 + rộng icon + 3, đỉnh = ô + 6 (giữa ô 32) | giả lập; Frida (155, 56) / (327, 56) / (504, 56) | `Money.ValueDx/Dy` |
| Nút + | actor `com.g.f.sqa` 40 × 40 ở (phải ô − 26, …) (`a(F,F,F)` 0x2e80f2c: x = round(a0 − 26), y = round(a1 + a2/2 − 20)); ảnh `btn_coin_plus` 24 × 24 ở actor + 8 (`a(Batch)` 0x2e8169c) | giả lập; treewalk (253,4 / 421,6; 428,3) | ảnh (phải ô − 28, đỉnh ô + 4), vùng chạm 40 cùng tâm: nằm gọn trong ô theo người dùng 04/12 (gốc: phải ô − 18 thò ra 6, ngang đỉnh ô − 2 cao hơn tâm 6); chỉ hiện khi bật nạp |
| Tab | TextButton 116 × 32 ở x 487 + 116,8n (stage), y 48,6; chữ chelthmbd16 | treewalk | `TabX` 385, `TabStep` 116,8, `TabY` 41,6 |
| Khung lưới / trang | ScrollPane (378,1; 80,3 stage) 575 × 353 | treewalk | `PagePanel` (276,1; 73,3) 569,1 × 349,4 |
| Nút Sắp xếp | `sqff` 140 × 42 (808,6; 433,7); chữ chelthmbd16 tâm 887 | treewalk + Frida | đã khớp (`Bag.SortButton`) |

Chỗ nhân vật đứng: [mục riêng](#chỗ-nhân-vật-trong-hồ-sơ) (giả lập 11/12). Tab Chỉ số và Kỹ năng: đã có mục riêng.

Tỉ lệ thu thật của Dialog là `sqat.a(FFFF)` (0x28f5640) = min(1, (W − m) / rộng, (H − 16) / cao), m = 16 khi ngang (W ≥ H), 0 khi dọc; ngang: min(1, 1052/875, 484/489) =
**484/489 = 0,989775** (giả lập `sqat.a(Window, Stage, Actor)` 0x28f6634 → `a(Window, FFFFI)` 0x28f8760: `setScale`, `setBounds(0, 0,
1068/K, 500/K)` = (0, 0, 1079,03, 505,165)). `BatchScale` = 1068/1079 = 0,989805 của remake lệch 3·10⁻⁵ (dưới 0,02 đơn vị), nên giữ.

<a id="chỗ-nhân-vật-trong-hồ-sơ"></a>

### Chỗ nhân vật trong hồ sơ (Bản thân, Xem thông tin)

Nhân vật **không** phải actor con của cột trái `sqp`: `draw` của Dialog tự vẽ nó bằng Batch riêng của `sql`. Giả lập 11/12 bằng
`scripts/jni/emu` (cả chuỗi `draw` → `com.mh.sqmw.a(Batch, Batch, Runnable)` 0x13c3a58 (end Batch stage, begin Batch `sql`, run) → Runnable →
`sqat.a(Window, sql, Runnable)` 0x28fa28c → Runnable vẽ; kịch bản `scratchpad/profilefoot/emu/win_full.py`, `info_full.py`, `sqca_h1.py`, `sqfa_b.py`):

1. `sqat.a(Window, Actor, Vector2)` (0x28f9730): `v.set(0, bảng.getHeight())`, `bảng.localToAscendantCoordinates(window, v)`,
   `v.y = window.getHeight() − v.y`. Vậy `v` = góc trên-trái bảng nền `draw-bg-dlg-white` trong Dialog, y xuống, **trước khi thu**.
2. `sqca.draw` (0x2a0da18) ghi `Q = (int)v.x + z + (n − 54) / 2` (0x2a10b94), `R = (int)v.y + h + 125` (0x2a11068); `(int)` cắt
   (giả lập v = (101,6; 5,7) → Q 219, R 174). `z`, `h` = `getLeftWidth`, `getTopHeight` của `draw-bg-dlg-white` (= 20, 44,
   `sqca.h` 0x29df3f4: 0x29f87a0, 0x29f8494); `n` = rộng cột trang bị: 250 khi ngang (hàm dựng), khi dọc
   `min(sqo.h, (int)(sqo.f() · 0,82)) − 20 − 20 − sqp.a()` (0x29e145c) = 500 − 40 − 246 = 214.
3. `com.g.e.sqci.run` (0x29db280) vẽ bóng rồi `sqci.a_(sql, Q, R + 5)` (0x29dcecc): góc trên-trái khung 84 × 81.
4. `sqat.a(Window, sql, Runnable)` (0x28fa28c): tỉ lệ Dialog `s` = 1 thì chạy thẳng; khác 1 thì đặt transform Batch `sql` =
   `translate(0, sqfr.f) · scale(s, s, 1) · translate(0, −sqfr.f)` (0x28fb3f8, 0x28fb590, 0x28fb728): thu quanh góc trên-trái stage, nên
   toạ độ trên stage (y xuống) = s · (Q, R + 5). Dialog nằm ở (0, 0) và cao 500/s, nên khớp đúng với phần còn lại của Dialog.

Xem thông tin (`com.g.e.sqfa` 1.1.2) y như vậy: `sqfa.draw` (0x2b531f0) tính `(int)l.x + u + (x − 54) / 2` và `(int)l.y + v + 125`
(`l` từ 0x28f9730 trên bảng `m`), đưa vào `new sqfd(this, R, nhân vật, Q)`; `sqfd.run` (0x2b36d44) → 0x28fa28c → `sqfe.run` (0x2b33b68) vẽ
bóng (0x2b358bc) rồi `a_(sql, Q, R + 5)` (0x2b3675c). `u`, `v` = lề trái, trên của `draw-bg-dlg-white` (`sqfa.b` 0x2b37d80); `x` = 250
khi ngang, `min(sqo.h, 680) − 40 − sqp.a()` = 214 khi dọc. Bản 1.2.0 (`com.g.e.sqcb.draw` 0x2b35658, `sqcj.run` 0x2b02ec0, `sqau`
0x2a21008 / 0x2a21b64) cho cùng số với cùng đầu vào.

Vậy so với góc trên-trái cột trang bị (đặt ở lề trái, lề trên của bảng nền) khung ở **((n − 54) / 2, 130)**; chân (điểm 101, 164 của khung
168 × 162 lật phải, nửa cỡ) ở thêm **(33,5; 82)**. Đầu vào lúc chạy:

| Cửa sổ | Bảng nền trong Dialog (y xuống) | Tỉ lệ | n | Khung (Q, R + 5) | Nguồn đầu vào |
|---|---|---|---|---|---|
| Bản thân ngang | (102, (int)(505,165 − 500) = 5) | 484/489 | 250 | (220, 179) → stage (217,76; 177,17) | treewalk `t-self.log`: bảng 875 × 489 ở (101; 10,9) stage, Dialog 1079 × 505,2; Table lấy sàn vị trí nên x 102, đỉnh 11 + 489 = 500 |
| Bản thân dọc | (0, 1068 − 141 − 792 = 135) | 1 | 214 | (100, 309) | treewalk `captures/portrait-2026-12-03/P-char.tw.log` (1.2.0) |
| Xem thông tin ngang | (⌊(1068 − 680)/2⌋, 500 − 6 − ⌊(494 − 425)/2⌋ − 425) = (194, 35) | 1 | 250 | (312, 209) | khung 680 × 425 và đặt giữa vùng 494 như [hộp chung](battle-ui.md#khung-hộp-kỹ-năng-và-túi-đồ); giả lập tỉ lệ 1 (`setBounds(0, 0, 1068, 500)`) |
| Xem thông tin dọc | (0, đỉnh khung) | 1 | 214 | (100, đỉnh + 174) | [Bố cục dọc](player-menu-ui.md#bố-cục-dọc) |

Remake (`HudSelfSpec.Figure.Foot(n)` = ((n − 54) / 2 + 33,5; 130 + 82)):

| Chỗ | Cũ | Mới |
|---|---|---|
| Bản thân ngang `HudSelfSpec.CharacterFoot` (nội dung Dialog) | (146, 253), đo ảnh | K · (122 + 98 + 33,5; 49 + 212) − (102, 7) = (148,92; 251,34), nút đứng thu K (`CharacterBoxScale`) như 0x28fa28c |
| Bản thân dọc `HudSelfSpec.Portrait.CharacterFoot` (khung) | (127; 257,6), x giữa cột, y còn mở | (20 + 113,5; 44 + 212) = (133,5; 256) |
| Xem thông tin ngang `HudPlayerMenuSpec.Sheet.CharacterFoot` (cột trái) | (125, 211), ước | `Figure.Foot(250)` = (131,5; 212) |
| Xem thông tin dọc (`PlayerInfoWindow.Layout`) | (s / 2, như Bản thân dọc) | `Figure.Foot(s)` = (113,5; 212) với s = 214 |

Còn mở: Xem thông tin chưa có dump treewalk lúc chạy (vị trí bảng lấy từ luật đặt hộp chung, chưa đọc trên máy); `sqcg`/`sqci.a_` coi
(Q, R + 5) là góc trên-trái khung theo REA 11/12 ở mục dưới.

<a id="bóng-dưới-chân-trong-hồ-sơ"></a>

### Bóng dưới chân trong hồ sơ (Bản thân, Xem thông tin)

Cả hai cửa sổ vẽ bóng `com.mh.sqcg` (ảnh `99099`, như bóng trong trận) **trước** nhân vật. REA tĩnh 11/12 (trace JNI + đọc lệnh):

- Bản thân: Runnable `com.g.e.sqci.run` (0x29db280). Với `Q = sqca.i(sqca)`, `R = sqca.g(sqca)`: bóng
  `sqcg.a(sql, sqci, Q + d_(), R + 5 + l() + n() − 2)` (cộng ở 0x29dc29c, 0x29dc42c, `sub 2` 0x29dc434; gọi 0x29dc514), rồi
  `sqci.a_(sql, Q, R + 5)` (0x29dcecc). Xem thông tin (`com.g.e.sqfa`, 1.1.2): `sqfe.run` gọi y như vậy (bóng 0x2b358bc, nhân vật 0x2b3675c).
- `d_()`, `l()`, `m()`, `n()` của `sqfk` đọc trường `A`, `B`, `C`, `D` (0xc61510, 0xc61b40, 0xc62170, 0xc627a0). `sqci(…, 168, 162, H)`
  đặt `C = 168/H`, `D = 162/H` qua `j`/`k` (0xc62498, 0xc62ac8), H = 2 → 84 × 81. `A`, `B` không được đặt (không có lệnh gán nào trong
  `sqca.a5`, `sqbr.a29`, `sqbr.a18`) nên là 0.
- `sqcg.a1` (0x9477d4): tâm ngang = x + `m()`/2, trừ lệch 6 khi `v()` = 2 (0x948488), cộng khi khác; đỉnh = y; vẽ `sqj.b(…, 17)` (giữa ngang + đỉnh,
  0x94863c). Hồ sơ quay `e(2)` nên trừ.
- Vậy so với góc trên-trái khung: bóng 38 × 8, tâm ngang 84/2 − 6 = 36, đỉnh 81 − 2 = 79. Chỗ khung (Q, R + 5): [mục trên](#chỗ-nhân-vật-trong-hồ-sơ).

Remake: `CharacterRig.AddFootShadow` (`BattleGeometry.FrameShadow`, cùng `BattleFighterSpec.Shadow`), gọi trong `SelfWindow` và
`PlayerInfoWindow`; bóng là nút anh em đứng ngay trước rig. Trước 11/12 hai cửa sổ không có bóng.

<!-- Nhóm B thêm các mục của mình (Thế Giới, Cộng đồng, Bảo Các, BXH, Cẩm nang, Phúc lợi) bên dưới. -->

## Nhóm B: Thế Giới, Cộng đồng, Bảo Các, BXH, Cẩm nang, các tab Phúc lợi

Làm ngày 30/11 trên game 1.1.2 (jadx `captures/apk-1.1.2-vc9/`, `lib/libgdx-flashds.so`). Có hai đợt:

1. **Đọc binary**, lúc điện thoại không chạy game. Chữ lấy từ bảng chuỗi riêng của từng lớp trong file `.so`: mỗi lớp native có một vùng chuỗi kết thúc bằng `special_clinit_<id>_…`, chuỗi đã gộp chung giữa các lớp nên có chữ nằm ở lớp khác. Cỡ lấy từ hằng Java và hằng float/int trong native.
2. **Ảnh máy** cùng ngày, `captures/ui2-2026-11-30/` (p04 Bảo Các, p06 Thế Giới, p07/p08-wel-* Phúc lợi, p15 Cộng đồng, p17 BXH, p20 Cẩm nang). Máy 2400 × 1080, **lỗ camera bên phải** ở các ảnh này, nên đơn vị stage = px × 500 / 1080 (không trừ 93 như ảnh UI1). Đo từng mép trên ảnh rồi chồng mock bằng `compare.py --crop 0,0,2307,1080`; mọi cửa sổ khớp mép trong khoảng ±2 đơn vị. Màu chữ lấy ở điểm tối nhất của vùng chữ.

Nhãn: **[Đo-bin]** đọc từ mã, **[Đo ảnh]** đo trên ảnh máy 30/11, **[Đo]** đo trên gói, **[Còn mở]** chưa đọc được từ code hay Frida (giữ số cũ, xem "Còn mở (nhóm B)").

Mã: trong `games/Assets/Games/Runtime/UI/Screens/World/Hud/Windows/`, `WorldChatWindow.cs` (Thế Giới), `CommunityWindow.cs` (Cộng đồng), `MarketWindow.cs` (Bảo Các), `RankingWindow.cs` (BXH), `GuideWindow.cs` + `GuideData.cs` (Cẩm nang), `WelfareWindow.cs` (tab Phúc lợi), `FirstChargeWindow.cs` (hộp Nạp đầu); dữ liệu theo hình gói ở `Hud/State/HudState.*.cs`. Mở bằng `WorldHud.Open`: `world`, `world-empty`, `chat-near`, `community`, `market`, `market-sell`, `market-selling`, `ranking`, `ranking-N`, `guide`, `guide-N`, `welfare-online`, `welfare-giftcode`, `welfare-firstcharge`, `firstcharge` (mock thêm `hud-welfare-notopup`: Phúc lợi khi chưa có nạp, tab Nạp đầu ẩn). Mock: `hud-<tên>` (`HudExtraScreens` trong `Editor/UiMock.Hud.cs`, số liệu xếp theo các ảnh). Thêm hình vào `Resources/HudArt.asset` bằng `scratchpad/hud-b/hud-art-add.py KEY…`.

Toạ độ dưới đây là đơn vị stage. Với cửa sổ có khung sqba ("Khung" = hộp truyền cho `Dialog`), toạ độ phần tử tính từ góc trên-trái khung.

### Thế Giới: cửa sổ "Trò chuyện"

Menu id 5 → `com.g.e.sqkb` (chuỗi lớp 1261), hằng 720 × 436 [Đo-bin]. Menu mở ở tab Thế giới [Đo ảnh p06]; nút mở rộng của khung chat nhỏ mở ở tab nào: [Còn mở], remake mở Lân cận.

| Phần | Giá trị | Nguồn |
|---|---|---|
| Khung | 157…911 × 14…477 (754 × 463), giữa màn | [Đo ảnh] |
| Tab | Chung, Lân cận, Thế giới, Sứ quân, Riêng, Hệ thống; 114 × 30, bước 117,8, từ (23,4; 46); hình kênh `ui/chat_ch_*` 18 bên trái chữ | [Đo ảnh] thứ tự, cỡ; [Đo-bin] chữ |
| Danh sách | `panel_list` xanh nhạt (deebf6) ở (17,8; 83), 718 × 280; rỗng: "Chưa có tin nhắn nào." đen 16, cao hơn tâm 10 | [Đo ảnh] |
| Lịch sử | giữ 200 dòng mới nhất mọi kênh (`HudChatSpec.HistoryLines`), quá thì bỏ dòng cũ; tin mới chỉ thêm dòng cuối, không dựng lại cả danh sách (12/12) | [project đặt], gốc chưa đo |
| Ô ẩn chat | ô 19 ở (18,4; 375); "Ẩn chat thế giới trên màn chơi" đậm 0c1c5a 14,5 | [Đo ảnh] |
| Ô nhập | (17,8; 407) 620,6 × 38; gợi ý Thế giới "Chat thế giới mất N lượng / tin" (404041, 16), N = 1 trên ảnh | [Đo ảnh] |
| Gửi | `btn_blue` (648,4; 408) 87 × 37 | [Đo ảnh] |
| Gợi ý kênh khác | "Tab Chung chỉ để xem; chọn một kênh để chat", "Nhập để chat lân cận", "Nhập để chat sứ quân", "Chọn một tin riêng để trả lời", "Kênh Hệ thống chỉ để xem; chọn một kênh để chat" | [Đo-bin], chưa chụp |
| Màu tin | màu kênh `sqba.a(kênh)`, số kênh của từng nguồn tin: [Kênh chat](#kênh-chat-đọc-tĩnh-0312) [Đo-bin + giả lập]; cách cửa sổ dùng màu đó cho nội dung tin (cả dòng hay chỉ nhãn kênh): chưa thấy tin thật | [Còn mở] phần cách dùng |
| Gói | nhận Lân cận `s2c/1174`, Thế giới `s2c/1205`, Riêng `s2c/1199`; gửi Thế giới chưa bắt (09-players-chat.md) | [Đo] |

Tên và chữ chat chèn ký tự rộng 0 sau `<` trước khi vào Text rich text (`NoTags`), nên tin server không thành thẻ được.

#### Kênh chat (đọc tĩnh 03/12)

Giả lập 03/12 (`captures/evidence-static-rea/ui-c/s/`: `chan.py`, `sqi.py`, `fsqa.py`, `clan.py`, `sqha.py`), thay phần "suy luận" cũ
[Đo-bin + giả lập]:

- Tên kênh `com.mh.d.sqf.a(int)` (0x1bc4414) đọc mảng `sqf.i` dựng ở clinit 0x1bcee6c: 0 Chung, 1 Lân cận, 2 Thế giới, 3 Sứ quân,
  4 Riêng, 5 Hệ thống; số ngoài 0…5 → "Chung".
- Màu kênh `com.g.t.sqba.a(int)` (0x3710d28): 2 → `q` ffb347, 3 → `r` 8fe07a, 4 → `s` ff9ac1, 5 → `t` ff7a6e, mọi số khác
  (0, 1, âm, ≥ 6) → `p` d6d6d6. Giá trị các field màu: Frida `chan2.log` (30/11).
- Dòng chat là `com.mh.d.sqh(kênh, mã, tên, chữ, của mình, tên người nhận)`. Chỉ bốn chỗ dựng nó, mỗi chỗ một kênh cố định:

| Nguồn | Hàm | Kênh |
|---|---|---|
| chat lân cận (tìm người nói theo mã, `sqjl.b(I)`) | `com.f.sqa.d(int, String)` 0x24e00d4 | 1 Lân cận |
| tin `com.mh.d.sqi` (thế giới / riêng) | `com.d.sqk.b(sqi)` 0x2469c84: `sqi.e` (riêng) → 4, không thì 2; tin riêng của mình ghi tên người nhận vào trường cuối | 2 Thế giới / 4 Riêng |
| lịch sử chat sứ quân `com.mh.ad.sqk` | `com.g.p.sqct.a(sqk)` 0x34a38b4 (mọi dòng, kể cả dòng hệ thống của sứ quân) | 3 Sứ quân |
| tin hệ thống | `com.mh.d.sqh.a(String)` 0x1bcfdcc, gọi từ `com.f.sqh.run()` và `com.g.m.sqr.a()` | 5 Hệ thống |

Remake (`ChatState.ChatChannels`, `ChatState.ChatChannelName`, `WorldChatWindow.ChannelColor`) khớp bảng trên; tin máy chủ remake
`ChatMessage.Map/World/Server` vào kênh 1/2/5 (`WorldScreen.OnChat`). Sửa 03/12: kênh ngoài 0…5 nay vẽ d6d6d6 và nhãn "Chung"
như game (trước vẽ ff7a6e, nhãn rỗng).

### Cộng đồng

Menu id 16 → `com.g.e.sqai extends sqba("Cộng đồng")`, lưới 3 cột, ô 124 [Đo-bin].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Khung | 305…763 × 147…347 (458 × 200), giữa màn | [Đo ảnh p15] |
| Ô | hình 63 × 63, tâm cột x 105 + 124·i, đỉnh 73,5; nhãn đậm 0c1c5a 14,5, tâm dưới đỉnh hình 74 | [Đo ảnh] |
| Link | `s2c/1271`: `u8 n; n × {u8 loại; i32 ?; string tên; string url}`; loại 1 Fanpage `icon_fb_page`, 2 Nhóm Facebook `icon_fb_group`, 3 Zalo `icon_zalo`, khác "Cộng đồng" `icon_social` | [Đo] byte, [Đo-bin] chữ/hình, [Đo ảnh] thứ tự |

Bản làm lại: server chưa gửi `s2c/1271`; link viết sẵn trong `HudState.Community.cs`, cùng link với trang web (`web/src/lib/game.ts`): Zalo trước, rồi Fanpage (trang Facebook). Chưa có nhóm Facebook nên bỏ ô loại 2 (05/12).

### Bảo Các: cửa sổ "Chợ trời"

Remake (khác game gốc, chủ game bảo 18/12): mục trong Menu ghi **"Chợ trời"** như tên cửa sổ, không còn chữ "Bảo Các".

Menu id 17 mở "Chợ trời" `com.g.e.sqdi` (lớp 1104, rộng `f2913a` 560) [Đo ảnh p04, Đo-bin].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Khung | 89…978 × 22…472 (889 × 450) | [Đo ảnh] |
| Tab | Mua / Bán / Đang bán 114 × 31, bước 117,8, từ (19,4; 43,6); hình `mk_tab_buy` / `mk_tab_sell` / `mk_tab_listing` 25 bên trái chữ | [Đo ảnh]; tên hình [Đo-bin sqh.aN/aO/aP] |
| Hàng mục | chip `ui/x1/btn_yellow` (đang chọn) / `btn_gray` 116 × 25,6, bước 122, từ (20,5; 83,6), chữ trắng đậm viền | [Đo ảnh] |
| Danh sách | `panel_list` (19,4; 115,8) 853 × 228; vùng cuộn hụt 12 ở đáy; món 2 cột, thẻ `row_card` 396 × 66,7 ở x 36 / 441,6, bước 76 | [Đo ảnh] |
| Thẻ món | ô hình 47 ở (9,4; 9,4); tên 0c1c5a 17 ở x 63,9 tâm y 16; "Giá: N" ff0101 17 tâm y 36 + hình Xu 22; thời gian còn ("23h:51m:25s") fe7f01 17 canh phải x 387. Game gốc không có tên người bán ở thẻ; remake thêm (chủ game chọn 13/12, khác gốc): tên người bán regular14 canh phải x 387 cùng hàng giá, từ sau đồng tiền + 8, dài quá cắt "…", tên mình màu `SqbTeal` như khung chi tiết; tab Đang bán không ghi (góc đó là nút Rút về) | [Đo ảnh] + project |
| Trang | "Trang n/N" fe0505 17 tâm (444; 373); mũi tên vàng `unclassified/arrow` 22 × 25 ở x 502,7 (trang trước: lật ngang, ẩn ở trang 1) | [Đo ảnh]; [Đo-bin] tên `sqh.t` |
| Làm mới | `btn_blue` (733; 353,6) 137 × 39 | [Đo ảnh] |
| Tiền | 3 ô `box_money` 159,5 × 31 ở x 18 / 187,7 / 358, y 407,5; hình 23, số 020202 17 | [Đo ảnh] |
| Tab Bán, Đang bán | "Chọn vật phẩm trong hành trang để rao bán", "Bạn chưa ký gửi vật phẩm nào.", dòng `com.g.a.sqi` "Rút về", "Hết hạn, sẽ về hộp thư" | [Đo-bin]; bố cục [Đo Frida walkall], xem mục Chợ trời dưới |
| Gói | mở: `c2s/116` → `s2c/116`; trang: `c2s/1192 (u8 0; i32 mục; i32 trang)` (14-npc.md) | [Đo CT1] |

Remake: Online nối server từ bước 6 (960a2c8d): `MarketWindow` → `RemoteMailMarket` → `RemoteMarket` (gói 90–96, luật ở [market.md](../../game-server/docs/rules/market.md)); Offline/mock dùng dữ liệu giả.

**Tab Bán chỉ hiện món không khoá (khác game gốc, chủ game chọn 18/12), cả ngang lẫn dọc:** xếp liền nhau theo thứ tự túi, ô trống lấp
kín khung, không vẽ ô túi chưa mở; không có món nào thì ghi "Không có món nào rao bán được" (`MarketWindow.SellableSlots`, cùng luật với
túi của tab Gửi thư). Game gốc hiện cả túi và báo "Vật phẩm không thể rao bán!" khi chọn món khoá; server vẫn kiểm như cũ.
Mock: `mock-market-sell`, `mock-market-sell-empty`.

#### Tìm và xếp (khác game gốc)

**Khác game gốc (yêu cầu người dùng 03/12).** Game gốc không có tìm theo tên, không có xếp theo giá ở Chợ trời. REA bản 1.1.2
(`captures/apk-1.1.2-vc9`):

- Gói xin trang chợ duy nhất là `c2s/1192`, dựng bằng `com.mh.sqnh.n(int,int)` (0x166b790): `u8` luôn 0 (`str wzr,[sp,0x20]` ở
  0x166bb8c), `i32` mục, `i32` trang; không có chuỗi tìm, không có trường xếp. Bản 1.2.0 `sqnj.n157(int,int)` giống hệt.
- Cửa sổ Chợ trời `com.g.e.sqdi`: trace JNI cả 67 hàm native, các lớp scene2d dùng là Actor, Stage, Button, Cell, Dialog, Label,
  ScrollPane, Skin, Table, TextButton, Window; không có TextField, SelectBox, CheckBox. Không chuỗi nào về tìm hay xếp. Cửa sổ chỉ
  gọi `sqnh.n(II)` và `sqnh.x()`.
- Chữ "Tìm" chỉ có ở `com.g.p.sqi` (Sứ quân), "Sắp xếp" chỉ có ở `com.g.e.sqca` (sắp túi).

Remake (vị trí, cỡ, chữ là của project, chỉ ở tab Mua, phần trống bên phải hàng tab; `HudMarketSpec.Search`):

| Phần | Vị trí (đơn vị stage, gốc trên trái khung) | Ghi chú |
|---|---|---|
| Ô tìm `SearchField` | (390; 46) 196 × 32 | ô nhập chung của HUD (`ui/x1/input_bg`, chữ 16), gợi ý "Tên vật phẩm", tối đa 32 ký tự |
| Nút "Tìm" `SearchFind` | (592; 46) 66 × 32 | `btn_blue`, chữ trắng đậm viền 15; xin trang 1 của mục đang chọn |
| Nút lọc tiền `SearchCurrency` (18/12) | (664; 46) 96 × 32 | xoay vòng "Xu + Kim" (`btn_gray`, không lọc) → "Chỉ Xu" → "Chỉ Kim" (`btn_yellow`); server lọc nên số trang đúng theo loại tiền |
| Nút xếp `SearchSort` | (766; 46) 108 × 32 | xoay vòng "Mới nhất" (`btn_gray`) → "Giá tăng" → "Giá giảm" (`btn_yellow`); mép phải 874 trùng danh sách |

Cùng hàng (y 46, cao 32) với tab; tab Đang bán hết ở x 381, hàng mục bắt đầu ở y 85, nên không chồng. Có từ khoá hay lọc tiền mà không món nào
khớp thì danh sách hiện "Không có vật phẩm nào khớp.". Từ khoá và cách xếp giữ trong `MarketState.Query`, `CurrencyFilter`, `Sort` (khi cửa
sổ vẽ lại vì gói server); mũi tên trang và "Làm mới" giữ lọc, xếp đang chọn. Online: `RemoteMarket.Search` gửi MarketSearch 96 khi có
từ khoá, lọc tiền hay xếp khác "Mới nhất", còn lại gửi MarketPage 91 như cũ. Offline: `OfflineMailMarket.Search` lọc, xếp trên danh sách giả
cùng luật (bỏ dấu, giá mỗi cái).

### BXH: "Bảng xếp hạng"

`com.g.e.sqfr` (lớp 1145), dòng `com.g.a.sqj` (lớp 925) [Đo-bin].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Khung | 288…779 × 44…447 (491 × 403) | [Đo ảnh p17] |
| Tab | 114 × 30,5, bước 117,8, từ (19,4; 45); hàng tab rộng 453,6, cuộn ngang (7 tab) | [Đo ảnh] |
| Panel | `panel_list` (18,4; 77) 455 × 308,5 | [Đo ảnh] |
| Đầu bảng | đậm 0c1c5a 16, tâm y 101: "Hạng" tâm x 63,7, "Tên nhân vật" 212, cột số (tên cột của tab) 383,7 | [Đo ảnh] |
| Dòng | thẻ `row_card` trắng 405,6 × 38 ở x 33, bước 43,9 từ y 117 | [Đo ảnh] |
| Hạng | top 3: `rank_medal_1..3` 51 × 30,6 ở (5,6; 3,5), số trắng đè giữa; hạng khác: số đậm đen 22 | [Đo ảnh] |
| Tên | ở giữa cột, 0c1c5a 17; "Đạt lúc dd/MM/yyyy HH:mm" 808080 14 bên dưới | [Đo ảnh] |
| Số | 18, tâm x 350,7 trong dòng | [Đo ảnh] |
| Dòng của mình | (33; 328,8) 405,6 × 38, nền vàng `row_card_selected`; chưa có hạng: "Bạn chưa có tên trong bảng" 18 giữa | [Đo ảnh] |
| Gói | `c2s/1254 00` → tab + tab 0; đổi tab `c2s/1254 01 <tab>` (11-panels.md) | [Đo] |

Ảnh có thanh cuộn dọc bên phải danh sách: remake vẽ bằng `HudWindows.VBar` (`scroll_track_v` / `scroll_knob_v`, rà 03/12).

Tab Danh vọng (remake, 09/12) [project đặt]: server gửi thêm tab mã 11 "Danh vọng" (cột "Danh vọng") sau Thủy; cửa sổ dựng lại hàng
tab khi danh sách tab của server tới (`RankingWindow`), bố cục dòng như các tab khác. Game gốc chỉ có chuỗi "Xếp hạng Danh vọng"
(`com.mh.sqcu`), chưa đo chỗ hiện ([ranking.md](../../game-server/docs/rules/ranking.md#tab-danh-vọng)).

#### Chạm dòng BXH

Đo trên máy 05/12 (Frida `com.g.h.sqbe` / `com.mh.p.sqq`, tap thử, `captures/bxh-info-0512/`) [Đo]:

- Chạm dòng người chơi mở popup `sqbe` hai nút **Xem thông tin**, **Kết bạn**; dòng được chạm đổi nền vàng tới khi popup đóng.
- Tab Sứ quân (1), 12 châu (2), dòng của mình (trong danh sách hay dòng vàng dưới cùng): không mở gì.
- Nền rộng 200, cao 26 + 50 × 2 = 126, x = tâm cột "Tên nhân vật" − 100 (stage 1068: luôn 400).
- Mũi nhọn lên: đỉnh nền = đáy dòng + 12,8 (dòng 1: 212,8; bước 44 theo dòng).
- Nền tràn đáy khung danh sách (`panel_list`, stage 430): popup lên trên dòng, mũi nhọn xuống (lật dọc), đáy nền = đỉnh dòng − 12,8.
  Đo được: dòng 3 → 300,8 lên; dòng 4 → 153,2 xuống; dòng 5 → 197,2 xuống; cuộn 28 rồi dòng 4 → 125,2 xuống.
- Xem thông tin gửi **`c2s/1255 i32 id`** (không phải `c2s/9` của menu bản đồ) và nhận `s2c/9` cả khi người đó offline (bot 05/12:
  13/13 dòng có trả lời, 5 người offline). Menu bản đồ (`c2s/9 tên 0x6b −1`) thì offline trả "Người chơi hiện tại không online".
- Đóng bảng Thông tin mở từ BXH thì về lại BXH.

Bản làm lại: `RankingWindow.TapRow`, `Core/Ranking/RankingMenu.cs` (luật mở, nút, cấp cho Kết bạn), `PlayerMenuPopup.ForRow` (chỗ đặt,
lật), `PlayerMenuPopup.StageRect` (toạ độ dòng sau khi cuộn, tính trong khung BXH); khung BXH neo giữa màn nên popup dựng trong bản chép
neo của khung (`frame` của `PlayerMenuPopup`), bám khung cả khi màn đổi cỡ. Mock `hud-ranking-tap-0`, `hud-ranking-tap-3` (ngang: dòng 4
lật lên, đáy nền ≈ 280 như máy; dọc: danh sách dài hơn nên vẫn ở dưới). Xem thông tin gửi PlayerInfo 230 với nguồn 1 (BXH), server
trả cả người offline ([social.md](../../game-server/docs/rules/social.md#xem-thông-tin)); nút đóng của bảng mở lại BXH ở tab đang xem
(chỗ cuộn về đầu). Client chưa có mã nhân vật của mình nên dòng của mình nhận bằng tên. Dòng remake cao 38 từ y 161 (đáy 199), máy đáy
200: popup remake cao hơn máy 1.

### Cẩm nang

`com.g.e.sqbw` (lớp 1048), danh sách `com.g.i.sqh`, nội dung `com.g.i.sqd`, dữ liệu `offline/cam-nang.json` (`com.g.i.sqa.f4317a`; bản CDN chép vào `Resources/CamNang.json`, 6 tab, 30 mục) [Đo-bin]. Bố cục Java (hàm dựng `sqbw`, màn ngang `sqo.g` false): toàn stage W × H (`sqo.f()`, `sqo.g()`), lề an toàn trái P = `squ.b()`; danh sách rộng min(330, ⌊0,42 × (W − P − 24)⌋), nội dung rộng (W − P − 24) − danh sách − 8, cách nhau 8, hai cột cao H − 100, cột trái ở x P + 12 (hàng dưới `padLeft(P)` rồi `pad(12)`); `sqd` nhận bề rộng nội dung − 58 [Đo-bin Java]. Ảnh p20 khớp: panel trái 12…342, panel phải 351…1056, cả hai từ y 86 tới y 485 [Đo-bin + Đo ảnh]. Theo Java, hai cột bắt đầu ở 86 = 2 + 40 (hàng tiêu đề) + 32 (hàng tab) + 12 (pad), khi rỗng ô `draw-detail-bg` ở (12, 54, W − 24, H − 68); remake vẫn đặt khung nền cột ở 84 vì ảnh nền cột (Còn mở) có mép trong 2 đơn vị, đặt ở 86 thì mép thấy ở 88 thay vì 86 của p20 (mock 02/12). Bảo Điển (`com.g.e.sqr`) dựng hàng tiêu đề y hệt: tấm 240 × 40 ở (414, 0), remake `HudBaoDienSpec.PlateRect` [Đo-bin Java].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Nền | `ui/bg_fullscreen` phủ màn | [Đo ảnh] |
| Tiêu đề | tấm `sqiu` **240 × 40 ở (414, 0)**: hàng tiêu đề `height(44).padTop(−4)` (nền `bg_fullscreen` không có lề) cao 40, cả bảng cao H − 4 nên dời xuống 2, tấm giữa ô 44 (sửa 02/12, đo lại p20: viền xanh 415,7…652,3 × 1,4…38); nút đóng `Button` 36 × 36 ở (W − 54, 18) (`sqbw.b()` 0x29d17fc `setPosition(x + W − 54, y + H − 54)` y lên, giả lập: W 1068 → 1014, W 960 → 906) | [Đo-bin Java + giả lập] |
| Tab | 113 × 29, bước 118, cả hàng giữa màn, y 44,4 | [Đo ảnh] |
| Dòng mục | thẻ `row_card` 268 × 44,4 cách mép panel 31, bước 52 từ y +23; đang chọn `row_card_selected` (vàng); icon 30 ở x 10,7, chữ đậm 0c1c5a 16 ở x 52,3 | [Đo ảnh] |
| Nội dung | tiêu đề đậm 0c1c5a 22,5 ở x 27, tâm y 32,7 | [Đo ảnh] |
| Đường kẻ | widget `com.g.i.sqe` cao max(9, 10) = 10 (`clinit` 0x31d1054); vẽ ảnh `guide_rule` (`sqh.ep`, 600 × 9) giãn đủ bề rộng ở y + (10 − 9)/2, rồi ảnh `guide_rule_gem` (`sqh.eq`, 12 × 10) cỡ thật ở x `Math.round(x + rộng/2 − 6)` = ⌊x + rộng/2 − 6 + 0,5⌋ (`draw` 0x31ce164, giả lập: x 27 rộng 650 → 346). Remake: widget đặt ở y 51 (tâm 56 như ảnh p20) | [Đo-bin + giả lập]; y [Đo ảnh] |
| Chữ | 3e3e3e 17, bước dòng ~26; phần `**…**` cam đậm c45d13; dòng "- **X:** …" in cam cả "- X:"; dòng xuống không thụt; ngắt ở bề rộng W − 46 | [Đo ảnh] |
| Lưới icon | luôn 4 cột chia đều bề rộng; icon 40; nhãn đậm 0c1c5a 14 dưới đỉnh icon 39; bước hàng 72 | [Đo ảnh] |
| Hình mã icon | xem [bảng mã icon](#mã-icon-cẩm-nang-comgisqb--commhnsqf) | [Đo-bin + giả lập] |

Remake đặt bố cục theo stage thật (`Bu.StageSize()`, lề `Bu.SafeInset()`, `HudGuideSpec.ContentW/ListW/BodyH/CloseRect/Empty`), như Java: màn 16:9 (960 × 540) cho danh sách 330, nội dung 594, hai cột cao 440. Khi rỗng: ô ở (P + 12, 54, W − P − 24, H − 68). Bố cục màn dọc (`sqo.g` true: danh sách trên cao 240, nội dung dưới cao H − 76 − lề trên − 272) remake chưa dựng vì HUD remake chưa có chế độ dọc. Bước dòng chữ nội dung còn lệch ảnh p20 (remake ~24, game ~26, mock 03/12): bố cục `sqd` (`a1` 0x31be32c, `b5`, hằng `1.2222222`, `0.7`, 42, 28) chưa đọc. Không gửi gói. Đổi tab giữ được dòng tô vàng: `Clear` tách con khỏi cha trước khi Destroy.

#### Mã icon Cẩm nang (`com.g.i.sqb` + `com.mh.n.sqf`)

`com.g.i.sqb(mã, d, e, true)` là widget icon của dòng mục (`sqk`: 30 × 30) và của nội dung. `com.mh.n.sqf.a(String)` (0x1c73dc8)
tách mã ở dấu `:` đầu tiên, số sau dấu `:` đọc bằng `sqf.c` (0x1c76b8c, chỉ chữ số, sai thì −1); mã lạ hay số ngoài khoảng → `null`,
không vẽ gì. Giả lập 03/12 (`captures/evidence-static-rea/ui-c/s/`: `sqf.py`, `sqb.py`, `chess.py`, `sqh.py`, `sqe.py`, `bw.py`), kết quả [Đo-bin + giả lập]:

| Mã | `sqf` (kiểu, số, ảnh) | Hợp lệ | Vẽ (`sqb.draw` 0x31a94a8) | Remake |
|---|---|---|---|---|
| `art:tên` | 2, 0, `sqc` tìm theo tên trong `sqh.es`, `sqh.bp`, `sqh.eh`, rồi {`m-xu`, `m-xu-lock`, `m-gold`} (`sqf.b` 0x1c75f48, mảng `sqf.i` dựng ở clinit 0x1c7748c) | tên có trong bốn bảng (bảng dưới) | `a7` 0x31b0adc: cả ảnh, co theo tỉ lệ min(d/w, e/h), giữa hộp | `HudGuideSpec.Icon.ArtNames`, `ArtKey`: `unclassified/tên`, riêng `i-wing` ở `pets-wings/i-wing` |
| `chess:n` | 1, n, `null` | 0…8 | `a5` 0x31ad53c: bậc tài nguyên `sqk.b()` ∈ {1, 2, 4} thì thử tấm `sqdw.a(9220 + n)` trước; không có tấm thì khung 0 của `chess_piece_n.png` (294 × 42, 7 khung 42 × 42, nạp ở `a6` 0x31af588) giãn đủ hộp. Có tấm (máy, bậc 2): `sqdx.a(Batch, 1, k[0], x, y, s)` với `s = sqb.a(d, 42)` = d/42 (giả lập 03/12 `captures/evidence-piece-art/chessfx.py`, hộp 30: `sqdw.a(9223)`, `(1, 0, 100, 230, 0,714)`); `sqdx.a11` 0xb13ea0 vẽ từng mảnh của bước ở góc trên-trái hộp + lệch × `s/c`, cỡ × `s/c` (c = 4), không dùng neo | từ 03/12 `PieceIcon`: bước 0 động tác 1 của tấm `9220 + n`, tỉ lệ `size/42/4` (`HudGuideSpec.Icon.ChessAction`); trước đó khung 0 `chess_piece_n` |
| `skill:n` | 3, n, `sqh.br` = `skill1` 378 × 42 | 0…8 | `a8` 0x31b1b30: ô n của 9 ô ngang (`sqh.b(n, 9, w)` = n·w/9), co theo tỉ lệ | ô n của `skills/skill1` (9 ô); trước 03/12 remake vẽ nhầm `battle_skill` |
| `element:n` | 4, n, `sqh.H` = `elementsicon` 60 × 15 | 0…3 | `a8`: ô n của 4 ô | ô n của `elementsicon` (4 ô) |

Bốn bảng tên của `art:` (giả lập clinit `com.mh.q.sqh` 0x1d65150):

- `es`: i-title-badge, i-pet, i-forge, i-transmute, i-wing, i-tiger, i-giftcode, guide_rule, guide_rule_gem, guide_fx_firesword.
- `bp`: i-char, i-task, i-map, i-mail-2, i-ctg, i-friend, i-rank, i-book, i-clan, i-tutorial, i-config, i-logout, i-social,
  i-chest-1, icon06, icon02, icon10, i-setting, i-loidai, i-market, iconmenu, iconchat, a10, a11, battle_skill(_disabled),
  battle_bag(_disabled), battle_surrender(_disabled), a04, a09, a00…a03, a05…a08, slot-focus, ic_action_friend, map-hero,
  quest-tab-active, quest-tab-inactive.
- `eh`: i-event, stamp_claimed, stamp_expired.
- `E`, `F`, `D`: m-xu, m-xu-lock, m-gold.

Mock 03/12: `captures/evidence-static-rea/ui-c/hud-guide*.png` (`hud-guide-2`: `skill:0`, `hud-guide-3-1`: `element:0…2` và `i-wing`;
`-720`: màn 1280 × 720, stage 960 × 540).

### Phúc lợi: các tab ngoài Điểm danh

Khung chung `com.g.g.sqc` (lớp 1291) dựng mảng tab `sqab`: 0 Online `sqv`, 1 Tri ân `sqae`, 2 Mua chung `sqs`, 3 Điểm danh `sql`, 4 Giftcode `sqn`, 5 Nạp đầu = `null` [Đo-bin]. **Tab Nạp đầu mở hộp riêng** `com.g.g.sqb` "Quà Nạp Đầu", không có cột tab [Đo ảnh p08-wel-napdau].

Toạ độ trong bảng là toạ độ của trang Phúc lợi (= stage − (18, 9)).

**Tấm tiêu đề** đo lại ở p07, dùng chung cho mọi tab: ảnh 600 × 160 vẽ giãn 352,4 × 77,8 ở stage (304,7; 5,1). Dải tím nằm ở 14,8…53,7, chữ ở giữa dải [Đo ảnh]. Bản trước vẽ 327,7 × 57,7, lệch. Ảnh tấm: Online `gift_title_orange`, Nạp đầu `gift_title_red`, các tab khác `gift_title_plum`. Tiêu đề: "Quà Online", "Quà Tri Ân", "Quà Mua Chung", "Điểm Danh", "Giftcode", "Quà Nạp Đầu" [Đo ảnh].

**Phần tử chung** [Đo ảnh]:

- Trang cuộn dọc ở (0, 46, 922, 428).
- Hàng đầu mỗi phần: nhãn `gift_label_gold` hay `gift_label_plum` 161 × 30 ở x 26,4; chữ tiến độ 82331f đậm 16 ở x 203; nút "Nhận quà" 140,5 × 35 ở x 762,6.
- Nút "Nhận quà" vẽ tối 50 % khi không còn mốc nhận được: nâu = `btn_red` × 0,5, tím = `btn_plum` × 0,5.
- Máng `gift_trough` 889 rộng ở x 19,8, hàng thẻ cuộn ngang.
- Thẻ mốc: `gift_card_done` (đã nhận, có dấu tích), `gift_card_on`, `gift_card_off`, `gift_card_lock` (gói chưa mở). Nhãn thẻ nâu đậm 17 ở 12 % chiều cao.
- Ô quà 47 cách nhau 52, hai ô một hàng; ô tối khi thẻ đã nhận hay bị khoá. Ổ khoá `lock2` ở góc trên-trái. Luôn ghi số lượng ở góc dưới-phải, kể cả "1"; ≥ 10.000 viết "10K", ≥ 1.000.000 viết "1.5M".

| Tab | Bố cục [Đo ảnh] | Chữ | Gói |
|---|---|---|---|
| Online (`sqv`) | "Quà thăng cấp:" nhãn vàng, "Cấp hiện tại: N", nút đỏ, thẻ 141 × 196 bước 150, nhãn "Lv.N", ô quà ở y +89. "Quà online:" nhãn tím, "Hôm nay đã online N phút", nút tím, thẻ 124 × 172 bước 134, nhãn "N'". Hàng cuộn tới thẻ đầu chưa nhận; hết thì cuộn tới cuối (ảnh: cuộn sát phải, thẻ đầu bị che); quy tắc cuộn [Còn mở] | [Đo-bin sqv] | `LEVEL_UP` (65), `ONLINE_DAILY` (21); Nhận quà `c2s/1233 i64 sự kiện` |
| Tri ân (`sqae`) | "Quà nạp:" và "Quà tiêu:" đều nhãn vàng, nút đỏ; "Đã nạp N" / "Đã tiêu N" + thỏi vàng; "Chưa đạt mốc" 96291f khi chưa đủ mốc nạp nào. Thẻ 126,7 × 174,4 bước 134, nhãn "N [thỏi vàng]", ô quà ở y +75. Hộp xám 87 % × 40 dưới quà, chữ trắng đậm hai dòng ("+10% EXP / +5% Xu khóa") | [Đo-bin sqae]; "Chưa đạt mốc" [Đo ảnh] | `RECHARGE_TOTAL`, `SPEND_TOTAL`; dòng thêm vào `Milestone.note` |
| Mua chung (`sqs`) | "Mở bán đến hết ngày dd-MM-yyyy" 5d2f17 đậm 16 bên trái; "Càng nhiều người mua, quà càng nhiều." 82331f 14 bên phải. Huy hiệu `gift_medal` 60 và thanh `gift_bar_track`/`gift_bar_fill` 583 × 24 ghi "n/N" (N = mốc lớn nhất). Mỗi gói: nhãn vàng "Tên:", máng có thẻ gói `gift_pack_gold` 164 × 157 (tên, 2 ô quà, nút vàng "Mở khoá"/"Mua thêm") rồi thẻ mốc 129 × 176,7 bước 136, nhãn số người mua; khối mỗi gói cao 249 | [Đo-bin sqs] | `com.mh.m.sqe` (chưa bắt gói); quà thẻ gói vào `GroupPack.rewards` |
| Giftcode (`sqn`) | Máng trái 378 × 393, có vé `gift_ic_ma_qua` 64, "Nhập mã quà tặng của bạn:" 5c2e16 đậm 18, ô `gift_input` 330,6 × 54 (gợi ý 826450 16), hai dòng "Lưu ý…" 82321e đậm 14, "Phần thưởng…" 826450 14, nút vàng "Xác nhận" 140,5 × 34. Máng phải 497 × 393, có nhãn vàng "Danh sách mã quà" và dòng `gift_row_dim` 472 × 72; mã đã nhập ghi xám 96877d, "Đã nhập" bên phải | [Đo-bin sqn] | `c2s/1278 u8 0` lúc mở Phúc lợi; gói này có phải danh sách mã không: [Còn mở] |
| Nạp đầu (`sqb`, hộp riêng) | khung `gift_frame` 996 × 450 ở (36, 44); nút đóng (1012, 28); mỗi mốc một cột `gift_column_red` 245,6 × 359, bước 290 từ x 121; nhãn `gift_price_tab` 188 × 43 ("20K", 5d2901 đậm 20); ô quà quanh giữa cột; nút vàng "Nạp" 140,5 × 34 | "Quà Nạp Đầu", "Nạp" [Đo-bin] | `FIRST_CHARGE` |

<a id="phúc-lợi-bản-làm-lại"></a>

#### Phúc lợi: bản làm lại khác game gốc (người dùng chọn 05/12)

Hai quyết định của dự án, không lấy từ binary (bảng trên vẫn ghi đúng game gốc):

- **Bỏ tab Tri ân và Mua chung.** Game không có nạp, nên client bỏ hẳn hai tab này: không còn trang, số đo (`HudWelfareSpec.Thanks`,
  `GroupBuy`, `HudWelfarePageSpec.Thanks`, `GroupBuy`), trường `HudState` (`Recharge*`, `Spend*`, `GroupPack*`, `GroupBuy*`,
  `Milestone.Note`), thẻ khoá `gift_card_lock`, chữ (`welfare.tab/title.thanks`, `group_buy`, `welfare.thanks.*`, `welfare.group_buy.*`).
  Thứ tự tab (`WelfareTab` trong `WelfareWindow.cs`): 0 Online, 1 Điểm danh, 2 Giftcode, 3 [Mốc nạp](#tab-mốc-nạp), 4 [Mốc tiêu](#tab-mốc-tiêu),
  5 [Giới thiệu](#tab-giới-thiệu), 6 Nạp đầu. Mốc nạp, Mốc tiêu ẩn khi server không có đợt, Giới thiệu khi server không mở, Nạp đầu khi `TopUp.Enabled`
  tắt (đang tắt); tab ẩn không giữ chỗ nên các tab hiện xếp liền: ngang chồng từ trên không hở, dọc lưới 3 cột chỉ giữ hàng cho số tab đang hiện
  (3 tab một hàng, trang bắt đầu ngay dưới). Cột tab ngang và chấm đỏ: [dưới đây](#cột-tab-phúc-lợi). Server không đổi.
- **Khung xanh `ui/x1` thay bộ `gift_*`** cho Phúc lợi, hộp Nạp đầu và Nạp Lượng, như cửa sổ Thợ rèn: `HudChrome.DialogFrame` dựng
  khung `panel_dialog_white` (9 mảnh 20/20/44/20) + 4 góc, tấm tên `title_plate` 240 × 40 giữa trên (đỉnh khung − 5), chữ trắng viền đen 18,
  nút đóng `btn_close` 36 ở góc trên phải của khung; tab `tab` / `tab_active` (chữ trắng viền đen như `HudChrome.Tab`); máng trong
  `panel_list`. Bỏ: `gift_frame`, `gift_title_orange/plum/red`, `gift_btn_close`, `gift_tab(_on)`, `gift_trough`. Ngang: khung Phúc lợi
  (−5, 10, 927, 470) trong ô 1045 × 480, dải xanh trên kết thúc ngay trên vùng cuộn y 46; khung Nạp đầu (36, 44, 996, 450), Nạp Lượng
  (34, 42, 1000, 454) giữ ô cũ. Dọc: khung ở ô `sqf` (6, 42, W − 12, H − 48) (Nạp Lượng co theo nội dung như cũ). Ảnh mock
  `captures/evidence-welfare-0512/`.
- **Khung trong trang vẽ lại** (05/12, người dùng: các khung `gift_*` / `iap_*` cũ vẽ bằng AI). Bản mới là Codex sửa từ chính ảnh
  `ui/x1` gốc (`design/ui-art/gift/`, `review/report.md`), PNG 2× cỡ vẽ (mật độ 2 như ảnh CDN) đè lên file cũ cùng tên (giữ GUID),
  tên mới có `.meta` riêng và dòng trong `Content/HudArt.asset`. Mỗi vai khung một dòng ở `HudWelfareSpec.Frames` (kiểu `GiftArt`:
  khoá, viền 9 mảnh theo đơn vị game = nửa px PNG, màu nhân), dựng bằng `HudChrome.GiftFrame` / `GiftRing` / `GiftHeader` /
  `GiftCardFrame` / `PlateText`; đổi ảnh một vai = sửa một dòng; khoá null = không vẽ. Chữ trên tấm và dải: trắng viền đen như tab.
  Giữ ảnh minh hoạ (rương `checkin_chest*`, đống Lượng `iap_pile_*`, icon đồ, dấu tích `cal_check`) và mọi ô, chỗ của spec.
- **Icon tab và ô quà** (05/12, người dùng: icon `gift_ic_*` nhìn AI, bản Codex hộp quà cũng bị chê; "vật phẩm không có khung"). Ảnh
  icon tab của game gốc chưa đọc được (mục còn mở ở trên), nên dùng nguyên nút gốc của HUD, không vẽ: Online và Nạp đầu
  `ui/x1/icon_quick_first_charge`, Điểm danh `ui/x1/icon_quick_welfare`, Giftcode (và vé 64 trong trang) phong thư
  `ui/x1/icon_mail_closed` (`HudCheckinSpec.Window.GiftIcon` / `CalendarIcon`, `HudWelfareSpec.Giftcode.Ticket`). Ô quà vẽ ô đồ gốc
  `ui/x1/slot_empty` rồi icon món như game vẽ ô đồ (`com.g.t.sqfs`, `HudWelfareSpec.Cell.Frame`); trước là `row_card` trắng, mất hẳn
  trên thân thẻ trắng. Không còn dùng: `gift_ic_tri_an` (bản Codex), `gift_ic_diem_danh`, `gift_ic_ma_qua`.

  | Vai (`HudWelfareSpec.Frames`) | Ảnh (PNG px) | Viền (đơn vị game) | Ghi chú |
  |---|---|---|---|
  | `CardBody` / `CardClaimable` / `CardDone` (thẻ Online, thăng cấp, "Ngày N") | `ui/gift_card` / `_on` / `_done` 282 × 392 | 22 | xanh / vàng / xám; đã nhận thêm `cal_check` 28 góc dưới phải (lùi 6); `CardClaimableRing` null |
  | `CardLabel` / `CardLabelClaimable` / `CardLabelDone` | `ui/gift_card_label` / `_on` / `_done` 240 × 52 | 20/20/0/0 | lùi 10 mỗi bên, cao 26, giữa dọc ở cao thẻ × 0,122 (ngang) / × 27/202 (dọc) |
  | `FirstChargeColumn`, `FirstChargePrice` | `ui/gift_column_red` 492 × 718, `ui/gift_price_tab` 376 × 86 | 28, 26/26/0/0 | chữ giá trắng viền 18 |
  | `TopUpPack` / `TopUpPackHot` / `TopUpPackBought` | `unclassified/iap_card` / `_hot` / `_off` 292 × 660 | 20/20/46/20 | dải đầu cho "Gói N" (giữa ở y 19 của thẻ, `HudTopUpSpec.Card.LabelMid`); `TopUpHotRing`, `TopUpLabel` null |
  | `TopUpRibbon`, `TopUpBonus` | `unclassified/iap_ribbon` 132 × 44, `unclassified/iap_bonus` 208 × 52 | 11/20/0/0, 14/14/0/0 | "HOT" (−6, −14, 66, 22,5) nhô trên thẻ |
  | `HeaderGold` / `HeaderBlue` | `ui/gift_label_gold` / `ui/gift_label_blue` 322 × 60 | 20/20/0/0 | "Quà hôm nay", "Quà thăng cấp:", tháng, "Danh sách mã quà", "Lượng hiện có:"/"Số dư:" vàng; "Quà online:" xanh (thay `gift_label_plum`) |
  | `CodeRow` / `CodeRowUsed`, `CodeInput` | `ui/gift_row` / `_dim` 944 × 144, `ui/gift_input` 660 × 108 | 18, 15 | |
  | `CalendarCell` / `CalendarMissed` / `CalendarToday` | `ui/gift_cal_cell` / `_missed` / `_today` 100 × 100 | 12 | `CalendarTodayRing` null |
  | `BarTrack` / `BarFill` | `ui/gift_bar_track` 600 × 52, `ui/gift_bar_fill` 600 × 40 | 13/13/0/0, 10/10/0/0 | máng xám nhạt, phần đầy vàng, chữ nâu (vẽ lại 14/12 cùng bộ thanh trượt Cài đặt: [sound-settings.md](sound-settings.md#màu-cửa-sổ-cài-đặt)) |

  Khung vàng quà hôm nay (`slot_frame_gold`) đã bỏ: game gốc đánh dấu ô quà vừa nhận bằng bốn góc chọn ([Điểm danh: xoay ô quà](#điểm-danh-xoay-ô-quà)).
  Thẻ mốc là một node chứa thân, tấm, chữ, dấu tích (số node không đổi theo trạng thái nên `HudRun` dựng lại đúng chỗ).
  Không còn dùng (để nguyên file): `gift_card_off`, `gift_label_plum`. Ảnh mock `captures/evidence-welfare-0512/cards/`.

G1 (01/11) đo được khoá 5 phút sau 10 lần nhập sai, khác dòng "quá 5 lần… 24h" của cửa sổ game gốc; từ 14/12 cửa sổ remake ghi theo server: "Nếu nhập sai 10 lần liền, bạn sẽ không thể nhập tiếp trong vòng 5 phút.". Offline không nút nào gửi gói: Nhận quà, Mở khoá, Xác nhận, Nạp chỉ báo trên máy. Online: Xác nhận (Giftcode), Điểm danh và Nhận quà (tab Online) gửi lên server ([Phúc lợi: nối máy chủ](#phúc-lợi-nối-máy-chủ)); Mở khoá, Nạp vẫn chỉ báo.

<a id="giftcode-nhập-mã"></a>

#### Giftcode: nhập mã (`com.g.g.sqn`, 1.1.2)

Đọc 02/12 bằng JNI trace (`scripts/jni/trace.sh`) và giả lập (`jni/emu`) các hàm native của `sqn` (lớp 1305); kịch bản và trace ở
`captures/evidence-gift-0212/` (`draw.py`, `a8.py`, `f10b.py`, `btn.py`, `gift_*.trace`). [Đo code + giả lập]

| Phần | Game gốc | Địa chỉ |
|---|---|---|
| Ô mã | `TextField` tối đa 32 ký tự, gợi ý "Nhập mã tại đây", căn giữa; chữ `sqd.a`, gợi ý `sqd.c` | hàm dựng `sqn` (jadx) |
| Chuẩn hoá | `trim()` rồi `toUpperCase(Locale.ROOT)` | `sqn.a(String)` 0x2f5bf38 |
| Xác nhận | Mã trống: `o` = "Bạn chưa nhập mã quà tặng.", `p` = 0 (chữ đỏ), không gửi. Có mã và không đang chờ (`sqn.a(String, Z, F)` 0x2f5c5b8 trả 1 khi mã khác rỗng và `m` = 0): `m` = 1 (đang chờ), `o` = "", tiếng bấm, `sqnh.v(mã)` gửi `c2s/1223` | `sqn.f` 0x2f613b0 |
| Kết quả | `m` = 0, `n` = 2,0 (khoá nút 2 s, `act` trừ dần), `o` = lời server, `p` = được; được thì xoá ô (`setText("")`) và gửi thêm gói 1277 (chưa rõ là gì) | `sqn.a(Z, String)` 0x2f5f2cc |
| Lời | `o` trống: vẽ "Phần thưởng sẽ được gửi vào hộp thư." (`sqey.q`, `sqd.c`) ở y + 222. `o` có chữ: vẽ `o` **thay dòng đó**, cùng chữ `sqey.q`, x + 12, rộng = máng − 24, căn giữa, xuống dòng; màu `sqb.t` 165526 khi được, `sqb.r` fe0000 khi không. Lời giữ tới lần bấm sau | `sqn.draw` 0x2f680b8 |
| Nút | `sqd.a(Batch, 0, "Xác nhận", −71, 240, 142, 36, Z)`: Z = 0 (mờ) khi `m` = 1 hay `n` > 0 | `sqn.draw` |

Bản làm lại: `Core/GiftCode/GiftCodeBox.cs` (luật trên), `Core/GiftCode/GiftCodeSpec.cs`, `GiftCodeView` trong
`Runtime/UI/Screens/World/Hud/Windows/WelfareWindow.cs` (vẽ mỗi khung hình, nút mờ bằng màu như `GiftBtn`); Online gửi qua
`WorldHud.GiftHandler` → `RemoteWelfare` (gói 123 của server), Offline báo "Chưa nối máy chủ" bằng lời đỏ. Server lỗi thì gửi
thêm Notice (như `s2c/1256`), màn chơi hiện thành toast. Gói 1277 sau khi nhập được chưa làm (server không có gói tương ứng).

<a id="phúc-lợi-nối-máy-chủ"></a>

#### Cột tab Phúc lợi

Khác game gốc, người dùng chọn 16/12 ("đơn giản hơn"; xem bản cách khung 12 rồi đổi lại sát khung): khi **ngang**, cột tab là các ô phẳng (`row_card`, đang chọn `row_card_selected`), liền mép phải của khung: ô vẽ dưới khung và luồn vào 12 nên bên trái không có viền, không bo góc, phần thấy được 110 × 44 cách nhau 52, icon trái, chữ nâu phải (`HudCheckinSpec.Window.Side`, `WelfareSideTab.cs`). Khi **dọc** giữ lưới tab của game gốc.

Mỗi tab một chấm đỏ theo phần quà của nó, nhận xong thì tắt, còn quà thì nhấp nháy (một nhịp 0,9 giây, `HudWelfareSpec.DotBlink`); khi ngang chấm nằm trong góc trên phải của ô. Online = quà thăng cấp, quà online; Điểm danh = chưa điểm danh, quà mốc tháng; Mốc nạp, Mốc tiêu = có mốc nhận được (mỗi tab chấm riêng). Trước đây chỉ có một chấm chung đặt ở Điểm danh, nên điểm danh xong mà còn quà online thì chấm vẫn nằm ở đó. Nút Phúc lợi trên HUD có chấm khi bất kỳ tab nào có (`HudState.WelfareButtonDot`).

Chạm một ô quà trên thẻ mốc (Online, Mốc nạp, Mốc tiêu, hộp Mốc tháng) mở bảng chi tiết món như trong túi; rương ghi mở ra được gì.

#### Tab Mốc tiêu

Tên cũ "Quà tri ân". Mốc tiêu Kim của bản làm lại ([spend.md](../../game-server/docs/rules/spend.md)); tab chỉ hiện khi server gửi đợt sắp mở hay đang diễn ra. Trang ghép từ khung của tab Online (`WelfareSpendTab.cs`, số ở `HudWelfareSpec.Spend`, `HudWelfarePageSpec.Spend`; chữ và tiến độ ở `Core/Spend/SpendBoard.cs`), từ trên xuống:

- nhãn "Mốc tiêu:", "Đã tiêu N Kim", nút **Nhận tất cả**; dòng "Kết thúc: giờ ngày (còn …)", hay "Bắt đầu: …" khi đợt chưa mở;
- hàng thẻ mốc cuộn ngang; chân thẻ có nút **Nhận** khi nhận được, chữ "Chưa đủ" hay "Đã nhận" khi không. Thẻ cao thêm khi có mốc hơn 4 món;
- thanh "Còn N Kim tới mốc M", hay "Đã đạt mọi mốc"; ghi chú của server (việc nào được tính).

Có SpendInfo mới thì cập nhật tại chỗ, giữ chỗ cuộn. Bấm nhận thì chờ trả lời (`WelfareBox.SpendPart`), không gửi trùng. Đợt mở hay hết lúc cửa sổ đang mở: tab hiện thêm hay mất ngay. Mock: `hud-welfare-spend`, `-upcoming`, `-done`, `-off`, `-item`.

#### Tab Mốc nạp

Mốc theo số tiền đã nạp trong đợt, tính bằng đồng; đứng ngay trước Mốc tiêu và chỉ hiện khi server gửi đợt sắp mở hay đang diễn ra. Gói 271 (S2C TopupInfo, C2S TopupClaim) giống hệt SpendInfo / SpendClaim, chỉ khác mã gói và đơn vị (`total`, `need` là đồng); server cũ không gửi thì tab không hiện và client không gửi TopupClaim. Cùng một trang với Mốc tiêu: `SpendKind` (`Core/Spend/SpendMessages.cs`) chọn mã gói, chữ riêng `spend.topup.*` (chữ chung ở `spend.text.*`), phần chờ `WelfareBox.TopupPart` và tên node (`TopupCards`, `TopupNote`…); `HudState.Topup`, `WorldHud.TopupHandler`, `Services.Topup`. Icon tab: `unclassified/i-topup-chest` (`CheckinWindowSpec.TopupIcon`), rương gốc `i-chest-1` vẽ lại đựng Kim (prompt ở `design/icon-art/jobs/ruong_kim_goc.txt`), khác viên Kim của tab Mốc tiêu. Trang từ trên xuống:

- nhãn "Mốc nạp:", "Đã nạp N đ" (số chấm hàng nghìn như cửa sổ Nạp Kim), nút **Nhận tất cả**; dòng giờ như Mốc tiêu;
- hàng thẻ mốc, nhãn thẻ "500.000 đ"; chân thẻ **Nhận** / "Chưa đủ" / "Đã nhận";
- thanh "Còn N đ tới mốc M đ", hay "Đã đạt mọi mốc"; ghi chú của server.

Chấm đỏ riêng ở tab Mốc nạp và góp vào chấm của nút Phúc lợi. Cập nhật tại chỗ, chờ trả lời, hiện / mất ngay như Mốc tiêu (mỗi tab chờ riêng: đang chờ Mốc nạp không chặn nút Mốc tiêu). Mock: `hud-welfare-topup`, `-upcoming`, `-done`, `-off` (chỉ còn Mốc tiêu), `-item`; các cảnh Mốc nạp bật cả Mốc tiêu để thấy thứ tự tab.

#### Tab Giới thiệu

[Mã giới thiệu](../../game-server/docs/rules/referral.md) của bản làm lại; tab chỉ hiện khi server gửi ReferralState bật, tắt thì mất ngay cả khi cửa sổ đang mở. Trang ghép từ nhãn, ô nhập, dòng của tab Giftcode (`WelfareReferralTab.cs`, số ở `HudReferralSpec`; gói ở `Core/Referral/`):

- **Mã của bạn**: 6 chữ cái in hoa, nút **Sao chép**, câu nói bạn nhận bao nhiêu % (không có câu này khi tỉ lệ là 0);
- **Người mời bạn**: ô nhập (chỉ nhận chữ cái, tự đổi thành in hoa) và **Xác nhận**; đã nhập thì hiện tên người mời và mình được tặng thêm bao nhiêu (còn mấy ngày, hay đã hết hạn), không nhập được thì hiện lý do server gửi;
- **Bạn bè đã nhập mã**: số người, tổng Kim đã nhận, danh sách cuộn (tên, cấp, Kim từ người đó).

Mở tab thì hỏi server một lần; bấm Xác nhận thì chờ trả lời, không gửi trùng. Màn ngang xếp hai cột, màn dọc xếp chồng. Mock: `hud-welfare-referral`, `-done`, `-late`, `-wait`.

#### Phúc lợi: nối máy chủ (Điểm danh, Online; 03/12)

Đọc 03/12 bằng JNI trace (`scripts/jni/trace.sh`) và giả lập (`jni/emu`, harness `captures/evidence-verify3-0105/harness/E.py`) trên
`libgdx-flashds.so` 1.1.2; kịch bản ở scratchpad phiên (`wel-rea/sql_a7.py`, `sql_a28.py`, `sqy_f.py`, `sqy_b.py`, `sqy_a13.py`).
Mỗi khoá sự kiện có một `com.g.g.sqy` (lớp 1314): `b` = định nghĩa (`sqbd`), `c` = tiến độ (`sqbe`), `d` = trạng thái từng mốc, `f` = đã
có tiến độ, `g` = đang chờ, `h` = người nghe kết quả (tab Điểm danh `sql` đặt `sqm`). [Đo code + giả lập]

| Việc | Game gốc | Địa chỉ | Bản làm lại |
|---|---|---|---|
| Hiện tab | `sqc.a(I, Z)` gọi `sqab.b()` của tab; `sql.b()` → `sqy.b()` → `sqa.d(khoá)` → `sqnh.x` = `c2s/1239` (tiến độ) | `sqc.a6` 0x2eca7d4, `sql.b2` 0x2f2ad94, `sqy.b2` 0x2fc133c, `sqa.d4` 0x2eaabe0 | mở cửa sổ và mỗi lần hiện tab Online / Điểm danh gửi WelfareOpen (server trả cả bảng); đang chờ bảng thì không gửi lại (`RemoteWelfare.Opening`, 15 s) |
| Nút Điểm danh | chạm nút 142 × 36 (`com.g.g.sqd.a(FFFFFF)Z`): `sqbe.i` (đã có tiến độ) và `sqbe.j` (hôm nay đã điểm danh) thì bỏ qua; `sqy.g` (đang chờ) thì bỏ qua; không thì `g` = 1, `sqnh.a(64, 0)` = `c2s/1232` | `sql.a28` 0x2f51244 | `WelfareBox.CheckIn` → WelfareCheckIn 121 |
| Nút Nhận quà | `sqy.f()`: `g` hay chưa có tiến độ (`f` = 0) thì bỏ qua; không mốc nào trạng thái 1 thì toast "Chưa có mốc nào nhận được."; đúng một mốc thì `sqy.b(i)` (`g` = 1, `c2s/1232 (sựKiện, mãMốc)`); từ hai mốc thì `g` = 1, `sqnh.f(sựKiện)` = `c2s/1233` | `sqv.a9` 0x2fb9424 gọi `sqy.f` 0x2fcdd4c, `sqy.b11` 0x2fcc498 | `WelfareBox.Claim` → WelfareClaim 122 `(phần, mã mốc)` hay `(phần, 0)` |
| Hết chờ | kết quả `sqy.a(J, Z, String, sqbf)` đặt `g` = 0; tiến độ mới `sqy.a(sqbe)` cũng đặt `g` = 0 | 0x2fcf1ec, 0x2fc50ec | WelfareResult, WelfareInfo; thêm Notice (server từ chối chỉ gửi Notice) và hạn 15 s (game gốc không có hạn) |
| Kết quả điểm danh | `sql.a(Z, String, sqbf)`: không được thì không làm gì (lời đến bằng `s2c/1256`); được thì chỉ số quà ngày `sqbf.b` nằm trong các ô: chạy hiệu ứng xoay ô (`com.mh.f.sqa.j(II)[I` → `f`), toast lời (`com.g.o.sqr.a` → `sqt`) khi xoay xong; ngoài các ô: toast ngay, `k` = chỉ số (đọc lại 13/12, [xoay ô quà](#điểm-danh-xoay-ô-quà)) | `sql.a7` 0x2f2d3c8 | WelfareResult việc 0 được: `CheckinSpin.Start` (xoay rồi mới toast, [Điểm danh: xoay ô quà](#điểm-danh-xoay-ô-quà)); không được: Notice của server đã báo |
| Kết quả nhận một mốc | `sqy.a(J…)` không có người nghe (tab Online) thì toast lời | 0x2fcf1ec | server gửi Notice cùng lời nên client không toast WelfareResult của phần 1–3 (khỏi báo hai lần) |
| Chạm mốc tháng | chỉ mở hộp "Mốc N ngày" (`sql.a(String, Array, Z, String)`): đã nhận (trạng thái 2) "Đã nhận", không thì "Tự nhận khi điểm danh đủ N ngày trong tháng"; **không gửi gói** | `sql.a28` | `WelfareWindow.OpenMilestone`, xem [Quà mốc tháng](#quà-mốc-tháng) |
| Chấm đỏ | `s2c/1279 i32` | | WelfareDots: khác 0 là có chấm HUD (`HudState.Welfare.Dots`); trong cửa sổ mỗi tab một chấm theo bit của nó ([cột tab](#cột-tab-phúc-lợi)) |

Mã: `Core/Welfare/WelfareMessages.cs` (gói), `Core/Welfare/RemoteWelfare.cs`, `Core/Welfare/WelfareBox.cs` (luật nút), `Runtime/App/WelfareView.cs`
(WelfareInfo → `HudState`: quà ngày một ô mỗi quà, Xu khóa là món #41 không ổ khoá, vật phẩm có ổ khoá), `WorldHud.Welfare.cs`
(`IWelfareHandler`), `WorldScreen.cs` (`AttachWelfare`, `ApplyWelfare`, `OnWelfareResult`), `WelfareWindow.cs` (vẽ lại đúng tab, giữ chỗ
cuộn dọc). Offline (`WelfareHandler` null) giữ như cũ. Mock: `hud-welfare-net`, `hud-welfare-net-checked`, `hud-welfare-net-calendar`,
`hud-welfare-net-online`, `hud-welfare-net-loading` (bảng giả lập như WelfareInfo của server). Test: `NetWelfareTests`, `NetVectorTests.Welfare_packets`.

<a id="điểm-danh-xoay-ô-quà"></a>

#### Điểm danh: xoay ô quà

Đọc bằng JNI trace và giả lập (`jni/emu`, harness `E.py` như trên) trên `libgdx-flashds.so` 1.1.2; kịch bản ở scratchpad phiên
(`wel/py/a7.py`, `act.py`, `k9.py`, `b26.py`, `a28.py`, `j16t.py`, `sqcact.py`). Trường của `com.g.g.sql` (tab Điểm danh): `f` = mảng thời
gian từng bước (ms, khác null = đang xoay), `g` = tổng các bước, `h` = thời gian đã chạy (ms), `i` = ô đích, `j` = lời báo giữ lại,
`k` = ô quà vừa nhận. Hàm dựng đặt `i` = `k` = −1. [Đo giả lập]

| Việc | Game gốc | Địa chỉ |
|---|---|---|
| Số ô | `sql.j()` = `min(10, số quà ngày)` (`i().size`) | 0x2f2cddc |
| Bắt đầu | `sql.a(Z, String, sqbf)` được, `idx` = `sqbf.b`: nếu `idx < 0` hay `idx ≥ j()` thì toast lời ngay, `k = idx`, và `k ≥ số quà` thì `com.g.g.sqa.c(khoá)` (hỏi lại bảng, `c2s/1236`); không thì `i = idx`, `f = sqa.j(j(), idx)`, `g = Σf`, `h = 0`, `j = lời` (**chưa toast**). `k` cũ không xoá (đang xoay thì `k()` không đọc nó) | `sql.a7` 0x2f2d3c8 |
| Số bước | `sqa.h(a, b)` = `2a + b + 1`: hai vòng đủ rồi thêm tới ô đích, bắt đầu ở ô 0 | `com.mh.f.sqa.h` 0x1c12960 |
| Thời gian bước | `sqa.j(a, b)`: n = `h(a, b)` bước; trọng số float `w = t·(t·4) + 1`, `t = s / (n − 1)` (n < 2 thì 1), cộng dồn float; bước `s` = `max(1, Math.round(w·2000 / Σw))` ms. Ví dụ 10 ô, đích 3: 24 bước 35, 36, 36, 38, 40, 42, 45, 48, 52, 57, 62, 68, 74, 80, 88, 95, 104, 112, 122, 132, 142, 153, 164, 176 (tổng 2001). Hằng 4,0 ở 0x1c12e68, 2000 ở 0x1c13358 (= `sqa.f`) | `com.mh.f.sqa.j` 0x1c12b48 |
| Mỗi khung | `sql.act(delta)`: `f` khác null thì `h += Math.round(delta·1000)`; `h ≥ g + 720` (0x2d0 ở 0x2f309dc) thì `f = null`, `k = i`, `j` không rỗng thì toast `j` (`com.g.o.sqr.a`), `j = null`. Phần sau của `act` là đếm giờ sang ngày (`sqbe.n`, `sqa.a(JJ)`, `sqa.d`), không dính hiệu ứng | `sql.act` 0x2f2f878 |
| Khi nào chạy | `sqc.act` chỉ gọi `act` của tab đang chọn (`s[t].act(delta)` khi `e()`): sang tab khác hay đóng cửa sổ thì hiệu ứng đứng, lời báo chờ tới khi quay lại | `sqc.act` 0x2ecd7f0 |
| Ô sáng | `sql.k()`: `f` null thì `k`; `h ≥ g` thì `((h − g) / 120) % 2 == 1 ? i : −1` (chia 120 ở 0x2f33fd8): ô đích tắt 120 ms, sáng 120 ms, ba lần; còn lại bước `s` đầu tiên có `h < Σ f[0..s]`, ô = `sqa.i(s, j())` = `s % j()` (`j() < 1` thì −1) | `sql.k` 0x2f32aa8, `sqa.i` 0x1c129e4 |
| Vẽ | `sql.b(Batch, sqbe)` vẽ từng ô quà (`sqd.a(Batch, sqf, x, y, Z)`, ô 48); ngay sau ô có chỉ số `== k()` gọi `com.g.t.sqbv.a(Batch, x, y, 48, 48, batch.getColor().a)`: **bốn góc `slot-focus` nhảy ra 3 mỗi 5 tick** ([Dấu chọn ô](#dấu-chọn-ô-comgtsqbv-đọc-tĩnh-một-phần)), không có khung hay ảnh riêng. Ô vừa nhận (`f` null, `k` ≥ 0) giữ bốn góc đó; `k` ngoài các ô thì không ô nào có | `sql.b` 0x2f4439c, `sqbv.a` gọi ở 0x2f4a438 |
| Nút | `sqd.a(Batch, I, String, FFFFZ)` cờ sáng = `!sqbe.j && !sqy.g && f == null`: đang chờ trả lời hay đang xoay thì nút mờ; chữ vẫn theo `sqbe.j` ("Điểm danh" / "Đã điểm danh") | 0x2f4bb24 |
| Chạm nút | `sql.a(FF)Z` đọc `f` sau `sqy.g`: đang xoay thì chạm bị nuốt (trả true), không gửi `c2s/1232` | `sql.a28` 0x2f51244 |
| Xoá | `sql.reset()`: `f = null`, `i = k = −1`, `j = null`; chỉ gọi từ `sqc.i()` (ẩn cửa sổ và reset mọi tab). Sang ngày mới `k` vẫn giữ | `sql.reset` 0x2f2b20c, `sqc.i` 0x2ed5db4 |
| Âm thanh | không có lệnh phát âm nào trong `a7`, `act`, `k`, `b` | trace |

Không có hiệu ứng riêng cho ô vừa nhận ngoài bốn góc chọn; khung `ui/x1/slot_frame_gold` cũ của remake không có nguồn, đã bỏ.

**Bản làm lại:** `Core/Welfare/CheckinSpin.cs` (luật: `Start` = `a7`, `Advance` = `act`, `Lit` = `k()`, `Steps` = `sqa.j`, `Reset`), hằng ở
`Core/Welfare/CheckinSpinSpec.cs`; giữ ở `HudState.Welfare.Spin`. `WorldScreen.OnWelfareResult` gọi `Start` (chỉ số `NoPick` coi như −1;
`NeedsTable` thì gửi lại WelfareOpen). `WelfareWindow.SpinFocus` dựng `BagDialog.FocusCorners` (bốn góc nhảy như túi đồ) trên ô sáng, ôm
cỡ ô của remake (ngang 46, dọc 48), và bộ chạy `CheckinSpinDriver` chỉ chạy khi trang Điểm danh đang hiện: bước thời gian lấy từ
`GameClock.UnscaledTime` (mock đóng băng thì đứng), xong thì toast lời giữ lại, mỗi khung hình vẽ lại nút theo cờ sáng trên. Chạm Điểm
danh khi đang xoay không gửi. `WelfareView.Apply` không có bảng (phiên mới) thì `Reset`, sang ngày mới giữ ô vừa nhận như gốc. Test
`CheckinSpinTests`; mock `hud-welfare-net-spin` (ms 900 của quà 6), `hud-welfare-net-spin-blink` (tổng + 130, ô đích sáng),
`hud-welfare-net-spin-done` (xong, toast), ngang và dọc (`CLLT_MOCK_SIZE=1080x2400`).

<a id="quà-mốc-tháng"></a>

#### Quà mốc tháng: chạm rương

Đọc từ Java (jadx) và JNI trace của `libgdx-flashds.so` 1.1.2. [Đo code]

| Phần | Game gốc | Nguồn |
|---|---|---|
| Vùng chạm | tâm rương − 36, đỉnh khối Mốc tháng (`sql.y` = đáy khối quà hôm nay + 10) + 42, 72 × 120: phủ cả rương, thanh và chữ "N ngày"; chưa có bảng (`sqy.f`) thì không mở | `sql.a28` 0x2f51244 (hằng ở 0x2f52fa0, 0x2f5313c), `sql.a10` 0x2f34330 |
| Hộp | `com.g.e.sqaa` trên khung `sqba`, tên "Mốc N ngày" | `sqaa.a2` 0x289a0c0 |
| Nội dung | dải quà `sqej` cao 48 padTop 20 (ô 48 cách 50, đã nhận thì mờ), chữ lb-regular-16 rộng 360 canh giữa padTop 12 padBottom 10, hàng trống 12 | constructor `sqaa`, `sqba` |
| Chữ | đã nhận: "Đã nhận" màu `sqb.t` 165526; chưa: "Tự nhận khi điểm danh đủ N ngày trong tháng" DARK_GRAY | `sqaa.a2` |
| Chạm ô quà | mở chi tiết món (`com.g.a.sqe.d.a(Stage, …)`) | `sqab.a1` 0x2897c54 |
| Đóng | nút đóng, chạm ngoài khung, phím | `sqbb.touchDown` 0x2919664, `sqbd.keyDown` 0x291ada4 |

**Bản làm lại:** `WelfareMilestone.cs` (`MilestoneHit`, `OpenMilestone`), số đo `HudCheckinSpec.Milestone`, dữ liệu `HudState.Welfare.MonthMilestones`
(phần 1 của WelfareInfo). Khác gốc: quá 7 món thì xuống hàng (admin cho tới 20 món một mốc, gốc một hàng sẽ tràn màn dọc). Test `WelfareWindowTests.Tapping_a_month_chest_shows_its_gifts`; mock `hud-welfare-net-milestone`,
`hud-welfare-net-milestone-claimed`, `hud-welfare-net-milestone-item`, ngang và dọc.

**Còn mở (Phúc lợi Online):**

- ~~Mốc tháng~~: server tự trao lúc điểm danh đủ ngày như game gốc, client xem quà bằng cách chạm rương ([Quà mốc tháng](#quà-mốc-tháng)).
- Rương mốc đứng cố định ở 7, 14, 21, 28 ngày; admin đổi `need` của `welfare.month` thì rương không khớp mốc sẽ không mở hộp.
- ~~Hiệu ứng xoay ô quà khi điểm danh và cách vẽ ô quà vừa nhận~~: đã đọc và dựng, xem [Điểm danh: xoay ô quà](#điểm-danh-xoay-ô-quà).
- Chạm một thẻ mốc ở tab Online (`sqv.a9` gọi `sqad.a(FF…)Z` rồi `sqy.b(I)`): thứ tự và điều kiện chưa giả lập xong, chưa làm.
- Nhận quà tab Online khi đang chờ có làm nút mờ không: chưa đọc nhánh vẽ.
- Trạng thái lúc chưa có tiến độ (`sqbe` null) của tab Điểm danh: remake vẽ ô trống, ngày theo `HudState` cũ.
- Ổ khoá ô Xu khóa: game gốc có byte khoá riêng từng ô (25.000 Xu khóa có ổ khoá, 5.000 / 10.000 không); WelfareInfo không có trường này,
  remake vẽ Xu khóa không ổ khoá.

**Trường mới trong `HudState`** (chỉ thêm, không đổi tên trường cũ):

- `Milestone.note`, `GroupPack.rewards`: đã bỏ cùng tab Tri ân, Mua chung (05/12, [bản làm lại](#phúc-lợi-bản-làm-lại));
- `worldChatPrice` mặc định 1 (theo ảnh).

### Bảng màu nhóm B

Rà lại ngày 30/11: mọi màu chữ và màu nền của các cửa sổ nhóm B lấy từ code nếu tìm được. Ba cách đọc, đều tĩnh trên `libgdx-flashds.so` 1.1.2:

1. **Đối số hằng của hàm dựng màu.** Theo dõi `mov`/`movk` và ô ngăn xếp tới lệnh gọi, rồi đọc ba đối số.
2. **Chuỗi `Color.valueOf`.** Mỗi lớp có bảng `cstrings`, dựng trong `register_methods` từ gốc chuỗi `0x3a1b300` cộng độ lệch. Theo dõi `ldr x?, [cstrings, i]` tới lệnh gọi `valueOf`.
3. **Mã Java.** Ví dụ `label.setColor(sqb.f12360p)` hay `textFieldStyle.messageFontColor = Color.LIGHT_GRAY`.

Script làm việc nằm trong scratchpad của phiên (`jt.py`, `track.py`, `nf.py`).

Thứ tự gán field trong clinit lấy theo thứ tự khai báo mà jadx in ra. Đó là thứ tự trình biên dịch Java sinh mã, và các cặp kiểm được đều khớp: `n = valueOf(m)` "416cae", `p = valueOf(o)` "0b1b59".

**com.tlgdx.twelvelord.sqb** (clinit 884):

| Field | Màu | Cách dựng |
|---|---|---|
| f12345a | 666666 | `new Color(0,4; 0,4; 0,4; 1)` |
| f12358n | 416cae | `valueOf` |
| f12360p | 0b1b59 | `valueOf` |
| r | fe0000 | `valueOf` |
| f12362s | ff7f00 | `valueOf` |
| f12363t | 165526 | `valueOf` |
| f12364u | b4cce0 | `valueOf` |
| f12365v | 000000, alpha 0,75 | `new Color(0, 0, 0, 0,75)` |
| f12366w | 0f7a24 | `valueOf` |
| f12367x | 1565c0 | `valueOf` |
| f12368y | 8e24aa | `valueOf` |

[Đo code]

**com.g.g.sqd**, màu của Phúc lợi (clinit 1292, 12 lần gọi `sqd.a(r, g, b)`) [Đo code]:

| Field | Màu |
|---|---|
| f3807a | 5c2e16 |
| f3808b | 82321e |
| f3809c | 826450 |
| f3810d | fff4d6 |
| f3811e | 5c2800 |
| f3812f | 4a2c18 |
| f3813g | ffd640 |
| f3814h | 96281e |
| f3815i | 6e503c |
| f3816j | 96877d |
| f3817k | 6e320a |
| f3818l | ffffff |

Java xác nhận hai chỗ dùng: ô Giftcode có `fontColor = sqd.f3807a` và `messageFontColor = sqd.f3809c`. Các chỗ dùng khác gán theo ảnh: mỗi màu đo trên ảnh trùng đúng một màu trong bảng.

**com.g.t.sqba**, khung chat nhỏ (clinit 1665, `valueOf` theo thứ tự) [Đo code]:

- o = 9fd3ff, màu tên.
- `sqba.a(kênh)` (native a19, bảng nhảy `kênh − 2`): 2 → q ffb347, 3 → r 8fe07a, 4 → s ff9ac1, 5 → t ff7a6e, kênh khác → p d6d6d6 (giả lập 03/12; bản cũ ghi lệch một kênh).
- Ô nhập: `fontColor = Color.WHITE`, `messageFontColor = Color.LIGHT_GRAY` (Java).

Số kênh ↔ tên và nguồn tin của từng kênh: [Kênh chat](#kênh-chat-đọc-tĩnh-0312) (3 = Sứ quân, ảnh 28 có "[Sứ quân]" màu 8fe07a).

**Lớp khác** [Đo code]:

- `com.g.i.sqf.f4350a = new Color(0x3c3c3cff)`: chữ nội dung Cẩm nang.
- `com.g.a.sqj` dùng `Color.GRAY`: chữ "Đạt lúc" của BXH.
- Skin `com.g.sqe`: TextField có `messageFontColor = DARK_GRAY`.
- `com.g.i.sqk`: nhãn mục Cẩm nang là `sqb.f12360p`.
- `com.g.e.sqbw`: chữ rỗng là `sqb.f12345a`.

| Chỗ | Trước | Sau | Nguồn |
|---|---|---|---|
| Chữ xanh đậm của cả nhóm B: nhãn, tên, đầu bảng, tên món, chữ tin chat | 1c2a5e / 0c1c5a (đo) | 0b1b59 | sqb.p [Đo code]; chữ nội dung tin chat [Còn mở] |
| Giá "Giá: N", "Trang n/N" (Chợ trời) | ff0101 / fe0505 (đo) | fe0000 | sqb.r [Đo code] |
| Thời gian còn (Chợ trời) | fe7f01 | ff7f00 | sqb.s [Đo code] |
| Tên món trong danh sách Chợ trời | 1f9a2e / 2a62d0 / 9a2fc8 theo phẩm chất | luôn 0b1b59 (Frida: "Lôi Kiếm", "Ma Kiếm", "Tiên Kiếm" đều 0b1b59) | [Đo Frida] |
| Số tiền (Chợ trời), số hạng ≥ 4 (BXH), "Chưa có tin nhắn nào." | 020202 / 101010 | 000000 | đo trên ảnh là đen tuyền; Color.BLACK [Đo ảnh] |
| "Đạt lúc …" (BXH) | 808080 | 7f7f7f | Color.GRAY trong com.g.a.sqj [Đo code] |
| Gợi ý ô nhập Trò chuyện | 404041 | 3f3f3f | Color.DARK_GRAY, skin tf [Đo code] |
| Gợi ý ô nhập chat nhỏ | 9a9a9a | bfbfbf | Color.LIGHT_GRAY (Java sqba) [Đo code] |
| Màu kênh trong Trò chuyện | bản đậm tự chọn | d6d6d6 / ffb347 / 8fe07a / ff9ac1 / ff7a6e, tên 9fd3ff | sqba [Đo code]. Ảnh p06 không có tin nào, nên chưa kiểm được chữ sáng này trên nền xanh nhạt |
| Chữ nội dung Cẩm nang | 3e3e3e | 3c3c3c | com.g.i.sqf [Đo code] |
| Chữ rỗng Cẩm nang | 1c2a5e | 666666 | sqb.a [Đo code] |
| Phần đậm (cam) Cẩm nang | c45d13 | giữ nguyên | chưa thấy trong code [Đo ảnh] |
| Phúc lợi: chữ chính (nhãn vàng, "Quà hôm nay", "Mốc tháng", "Mở bán…", lời nhắc Giftcode, chữ ô nhập) | 5d2f16 / 6a3a00 / 5a3a2a | 5c2e16 | sqd.a [Đo code] |
| Phúc lợi: chữ tiến độ, "Có thể nhận được", "Lưu ý…", "Càng nhiều người mua…" | 82331f / b04a2a | 82321e | sqd.b [Đo code] |
| Phúc lợi: gợi ý ô nhập, "Phần thưởng sẽ được gửi vào hộp thư." | 826450 | 826450 | sqd.c [Đo code] |
| Phúc lợi: chữ trên nhãn tím | fbeefa | fff4d6 | sqd.d [Đo code] |
| "Ngày n", nhãn giá Nạp đầu | 5a3a2a / 5d2901 | 5c2800 | sqd.e [Đo code] |
| Nhãn thẻ mốc | 4a2c18 | 4a2c18 | sqd.f [Đo code] |
| "Chưa đạt mốc" | 96291f | 96281e | sqd.h [Đo code] |
| Mã đã nhập (Giftcode) | 96877d | 96877d | sqd.j [Đo code] |

**Thay đổi khác cùng đợt:**

- **Tab Điểm danh** có đủ 10 ô quà ngày CHECKIN_MONTHLY (trường mới `HudState.checkinRewards`, `checkinRewardIndex`): hình, ổ khoá, số lượng như ảnh p07. Nút "Điểm danh" dùng `btn_yellow`, "Đã điểm danh" dùng `btn_yellow_disabled` [Đo ảnh p07, 20].
- **Hình tab Chợ trời**: `unclassified/mk_tab_buy`, `mk_tab_sell`, `mk_tab_listing` (`sqh.aN`/`aO`/`aP`, 28 × 28), vẽ 25 [Đo-bin + Đo ảnh p04].

**Cỡ chữ** chưa đọc được từ code. Skin chỉ cho tên kiểu (`lb-regular-14/16/18`, `tf-14/18`); chỗ gán kiểu cho từng chữ nằm trong native. Cỡ chữ vẫn là [Đo ảnh].

### Đối chiếu Frida (nhóm B)

Ngày 30/11 nhóm A chụp màu và phông chữ lúc chạy bằng Frida: `captures/ui2-2026-11-30/colors-runtime.json`, các mục `b1-thegioi` … `b6-napdau`. Tên phông theo bảng `com.mh.sqey` ([ui-colors.md](ui-colors.md)). Trong remake: `chelthm*` là `Hu.Txt(bold: true)` (HudArt.heading), `regular*` là `bold: false` (HudArt.body), `bd` là viền đen, `sd` là bóng đen 75 %, `azuki*` là HudArt.title. Số cuối tên phông là cỡ chữ theo stage.

Mọi dòng dưới đây là **[Đo Frida]**. Phần cỡ chữ đo ảnh và phần gán màu suy luận ở các đợt trước được thay bằng số này.

| Cửa sổ | Chữ | Phông, màu lúc chạy | Remake trước → sau |
|---|---|---|---|
| Trò chuyện | "Chưa có tin nhắn nào." | regular16 000000 | giữ |
| Trò chuyện | tab, "Gửi" | chelthmbd16 trắng | giữ (Tab/Btn chung) |
| Trò chuyện | " Ẩn chat thế giới…" | chelthm14 0b1b59 | 14,5 → 14 |
| Cộng đồng | Fanpage, Nhóm Facebook, Zalo | chelthm14 0b1b59 | 14,5 → 14 |
| Chợ trời | tên món | regular16 0b1b59 | 17 → 16 |
| Chợ trời | "Giá: N", "Trang n/N" | regular16 ff0000 | fe0000 (sqb.r) → ff0000; 17 → 16 |
| Chợ trời | thời gian còn | regular16 ff7f00 | 17 → 16 |
| Chợ trời | số tiền | regular16 000000 | 17 → 16 |
| Chợ trời | hàng mục (chip) | chelthmbd14 trắng | 15 viền 3a3a3a → 14 viền đen |
| BXH | đầu bảng | chelthm14 0b1b59 | 16 → 14 |
| BXH | tên, "Bạn chưa có tên trong bảng" | regular18 0b1b59 | 17 → 18 |
| BXH | "Đạt lúc …" | regular14 7f7f7f | giữ |
| BXH | cột số | regular16 3f3f3f | 18 0b1b59 → 16 3f3f3f |
| BXH | số hạng top 3 | azukibd16 trắng | chelthm 15 viền xanh → azuki 16 viền đen |
| BXH | số hạng ≥ 4 | azuki24 000000 | chelthm 22 → azuki 24 |
| Cẩm nang | tên mục | chelthm16 0b1b59 | giữ |
| Cẩm nang | tiêu đề mục | chelthm18 0b1b59, phóng 1,2222 (hằng `com.g.i.sqd.f4345h`) | 22,5 → 18 × 1,2222 |
| Cẩm nang | nội dung | regular16 3c3c3c | 17 → 16 |
| Cẩm nang | phần đậm "- X:" | chelthm16 c45c12 | c45d13 (đo ảnh) → c45c12 |
| Cẩm nang | nhãn icon | chelthm14 0b1b59 | giữ |
| Cẩm nang | tiêu đề tấm | chelthmbd18 trắng | viền 123a78 → viền đen |
| Phúc lợi | tiêu đề tấm | chelthmbd18 trắng | viền 4a1030 → viền đen |
| Phúc lợi | tab cột phải | chelthmsd14 trắng; tab đang chọn chelthm14 6e320a | viền 4a1030 → bóng 75 % / 6e320a không viền |
| Phúc lợi | nhãn phần ("Quà thăng cấp:", "Quà nạp:", "Tân thủ:") | chelthm16 5c2e16; nhãn tím ("Quà online:") fff4d6 | 17 (tím có viền) → 16, không viền |
| Phúc lợi | tiến độ ("Cấp hiện tại", "Đã nạp", "Hôm nay đã online") | chelthm16 82321e | giữ |
| Phúc lợi | "Chưa đạt mốc" | chelthm16 96281e | giữ |
| Phúc lợi | nhãn thẻ mốc | chelthm16 4a2c18; thẻ nhận được 5c2800 | 17 một màu → 16, theo trạng thái |
| Phúc lợi | số lượng ô quà | chelthmbd14 trắng; ô tối 737373 | 13 → 14, ô tối 737373 |
| Phúc lợi | số lượng ≥ 1.000.000 | "1.5Tr", "1Tr" | "1.5M" → "1.5Tr" |
| Phúc lợi | hộp thưởng thêm | chelthm14 trắng | giữ |
| Phúc lợi | nút ("Nhận quà", "Xác nhận", "Mở khoá", "Nạp", "Điểm danh") | chelthmbd16 trắng | 17 viền nâu → 16 viền đen |
| Mua chung | "Mở bán đến hết ngày…" | chelthm16 5c2e16 | giữ |
| Mua chung | "Càng nhiều người mua…" | chelthm14 82321e | giữ |
| Mua chung | "n/N" trên thanh | chelthmbd14 trắng | 15 → 14 viền đen |
| Mua chung | tên trên thẻ gói | chelthmbd16 fff4d6 | trắng 17 viền nâu → fff4d6 16 viền đen |
| Giftcode | "Nhập mã quà tặng của bạn:" | chelthm18 5c2e16 | giữ |
| Giftcode | "Lưu ý…" | chelthm14 82321e | giữ |
| Giftcode | "Phần thưởng sẽ được gửi vào hộp thư." | chelthm14 826450 | regular → chelthm |
| Giftcode | "Danh sách mã quà" | chelthm16 5c2e16 | giữ |
| Giftcode | mã | chelthm18 96877d | giữ |
| Giftcode | ghi chú mã, "Đã nhập" | chelthm14 96877d | regular 15 → chelthm 14 |
| Điểm danh | "Quà hôm nay", "Mốc tháng" | chelthm16 5c2e16 | 15 → 16 |
| Điểm danh | "Ngày n" | chelthm16 5c2800 | 15 → 16 |
| Điểm danh | "Có thể nhận được" | chelthm14 82321e | giữ |
| Nạp đầu | nhãn giá ("20K") | chelthm18 5c2800 | 20 → 18 |
| Nạp đầu | tiêu đề tấm | chelthmbd18 trắng | viền 5a1010 → viền đen |

Như vậy:

- Màu cam đậm của Cẩm nang đã có số lúc chạy.
- Màu Phúc lợi gán theo bảng `com.g.g.sqd` (đợt trước) khớp đúng mọi chữ Frida chụp được.
- Màu kênh của tin chat chưa so được trên ảnh: khi chụp, Trò chuyện không có tin nào. Số kênh ↔ tên ↔ màu ↔ nguồn tin đã đọc tĩnh 03/12: [Kênh chat](#kênh-chat-đọc-tĩnh-0312).

Frida còn chụp được hai phần (lúc đó remake chưa dựng; nay đã dựng chữ theo toạ độ Frida, xem bảng "Rà soát" dưới):

- Lịch tháng của Điểm danh nằm dưới phần cuộn: "Tháng 11 / 2026" chelthm16 5c2e16, thứ "T2"…"CN" chelthm14 6e503c, ngày đã qua chelthm14 96877d, ngày khác 5c2e16, "Đã điểm danh 9 / 30 ngày" chelthm14 5c2e16. Mốc tháng có "9 / 28 ngày" chelthmbd14 trắng, "7 ngày" chelthm14 6e503c.
- Thanh "52 / 180 phút" chelthmbd14 trắng của phần Quà online.

### Rà soát theo luật "phải confirm từ REA, không suy luận" (30/11)

**Đọc tĩnh:**

- **Skin `com.g.sqe.a()`**: trace bằng `jni/trace.sh 0x26513e0 309192`.
- **BXH `com.g.e.sqfr.c()`** (0x2b8ffcc). Các lệnh gọi:
  - `new ScrollPane(list, skin)` ở 0x2b99574;
  - `setScrollingDisabled(true, false)`;
  - `setFadeScrollBars`;
  - `setOverscroll`.
- **Chợ trời `com.g.e.sqdi`**: cs `inventory`.
- **Quà online `com.g.g.sqv.draw`** (0x2fb0f98). Chuỗi "n / N phút" được vẽ bằng `sqd.a(batch, x, y, w, h, text)` ở 0x2fb9238.

**Đọc lúc chạy**, Frida 17.2, chỉ gọi hàm tĩnh và đọc field, không hook. Script `scratchpad/hud-b/frida/chan.js`, log `captures/ui2-2026-11-30/frida-b/chan2.log`:

- `com.mh.d.sqf.a(int)` cho tên kênh;
- `com.g.t.sqba.a(int)` cho màu kênh;
- giá trị các field Color tĩnh.

Lần chạy này game đang mất kết nối, rồi về màn đăng nhập. Tôi không đăng nhập lại: skill quy định máy chỉ được đọc, không đăng nhập. Nên chưa có lần `stagewalk` mới. Bố cục dưới đây lấy từ các log stagewalk/nativecolors mà nhóm A đã chụp (`captures/ui2-2026-11-30/frida/b*-s.log`, `b*-n.log`).

| Mục | Trước | Kết quả | Nguồn |
|---|---|---|---|
| Số kênh của từng tab chat | thứ tự tab (cũ) | 0 Chung, 1 Lân cận, 2 Thế giới, 3 Sứ quân, 4 Riêng, 5 Hệ thống (`com.mh.d.sqf.a`), khớp `HudState.Chat*` | [Đo Frida] |
| Màu dòng chat theo kênh | gán theo bảng nhảy (cũ) | `sqba.a`: 0 d6d6d6, 1 d6d6d6, 2 ffb347, 3 8fe07a, 4 ff9ac1, 5 ff7a6e; tên 9fd3ff. Kênh Chung trước đây vẽ ff7a6e, nay d6d6d6 | [Đo Frida] |
| Màu thứ hai Cẩm nang | c45d13 [Đo ảnh] | `com.g.i.sqf.b` = c45c12 | [Đo Frida, field tĩnh] |
| Bảng `com.g.g.sqd`, `sqb`, `sqba`, `com.g.i.sqf.a` | thứ tự khai báo | đọc từng field lúc chạy, khớp hết (sqd.a…l, sqb.a…y) | [Đo Frida] |
| Thanh cuộn BXH | chưa vẽ | ScrollPane style `default`: vScroll `kscroll` = ui/scroll_track_v.png, knob `scroll` = ui/scroll_knob_v.png, sát mép phải vùng cuộn, mờ khi không cuộn (`setFadeScrollBars`); remake `HudWindows.VBar` | [Đo code]; đã dựng |
| Thanh cuộn Chợ trời | chưa vẽ | ScrollPane style `inventory`: cùng `kscroll`/`scroll`; remake `HudWindows.VBar` | [Đo code]; đã dựng |
| BXH cột Hạng / Tên / Cấp | đo ảnh | nhãn đầu bảng x 320 w 64, x 384 w 232, x 616 w 112, đỉnh 137 (stage, y xuống). Khớp remake (tâm 352 / 500 / 672) | [Đo Frida stagewalk b4] |
| Tab BXH, Cẩm nang | đo ảnh | nhãn tab rộng 88, bước 118 | [Đo Frida stagewalk b4, b5] |
| Hàng mục Chợ trời | đo ảnh | nhãn chip x 121 + 122·k, w 92, tâm y 118. Khớp remake (tâm 167,5, bước 122) | [Đo Frida stagewalk b3] |
| Tab Trò chuyện, nút Gửi, ô ẩn chat | đo ảnh | "Gửi" tâm (849; 440), ô ẩn chat (198; 390…406). Khớp remake | [Đo Frida stagewalk b1] |
| Ô Cộng đồng | đo ảnh | nhãn x 352 / 476 / 600, w 116 (bước 124), đỉnh 287 | [Đo Frida stagewalk b2] |
| Lưới icon Cẩm nang | 4 cột chia đều [Đo ảnh] | ô nhãn rộng 154, bước 162, ô đầu cách mép bảng 33 | [Đo Frida stagewalk b5]; đã sửa code |
| Lịch tháng Điểm danh | chưa dựng | "Tháng m / yyyy", T2…CN, số ngày (ngày đã điểm danh và hôm nay 5c2e16, ngày khác 96877d), "Đã điểm danh n / N ngày", "n / 28 ngày", "7…28 ngày"; mọi chữ đặt đúng toạ độ vẽ lúc chạy. Trang Điểm danh cuộn dọc, cao 1100 | [Đo Frida nativecolors b6-welfare]; đã dựng |
| Chữ "52 / 180 phút" của Quà online | chưa dựng | chelthmbd14 trắng, tâm trang (736; 477) | [Đo Frida nativecolors b6-online]; đã dựng chữ |
| Bảo Các mở "Chợ trời" | chưa chắc (cũ) | Frida walkall: Dialog đang mở là `com.g.e.sqdi` (30/11) | [Đo Frida] |

#### Chợ trời đọc bằng walkall (30/11, lượt 2)

Game đang ở Làng Thanh Khê. Một phiên Frida không hook (`scratchpad/hud-b/frida/walkall.js`), mở Menu → Bảo Các, rồi bấm tab Bán và tab Đang bán. Log nằm ở `captures/ui2-2026-11-30/frida-b/wa-market-*.log` và `nc-dangban.log`. Không mua, không rao bán. Toạ độ stage, gốc trên-trái. [Đo Frida]

| Phần | Giá trị |
|---|---|
| Dialog đang mở | `com.g.e.sqdi`, tức Bảo Các mở đúng Chợ trời |
| Khung (sqas) | (87, 19) 894 × 456; nút đóng 36 × 36 ở (945, 19); tiêu đề sqiu 240 × 40 ở (414, 14) |
| Tab (sqfj) | TextButton 116 × 32 ở (107, 65), (225, 65), (343, 65); tab cuối rộng 125; hình tab 26 × 26 |
| Hàng mục | ScrollPane (107, 99) 854 × 38, cuộn ngang (maxX 250); chip 120 × 28, bước 122, ở y 104; "Vật Phẩm Khác" rộng 126 |
| Danh sách Mua | ScrollPane (107, 137) 854 × 230, thanh cuộn rộng 15, knob tối thiểu 15 × 24, **luôn hiện** (fadeScrollBars false); nội dung sqar (121, 151), lề 14 |
| Hàng dưới | sqdt 260 × 30 ở (404, 380) ("Trang n/N"); nút Làm mới (sqff) 140 × 42 ở (821, 374) |
| Tab Bán | nhãn "Chọn vật phẩm trong hành trang để rao bán" regular14, màu actor 416cae, (107, 99) 267 × 26, canh trái; ScrollPane (107, 125) 854 × 290; lưới túi sqck (121, 139) 826 × 262: ô 48, cách 2, lề 14 (hằng sqck), 16 cột |
| Tab Đang bán | ScrollPane (107, 99) 854 × 268, sqar (121, 113); "Bạn chưa ký gửi vật phẩm nào." regular16 đen; hàng dưới như Mua |
| Tên món | regular16 0b1b59 cho mọi món, cả đồ có phẩm chất; thêm " +N" khi cường hoá ≥ 1 (`com.g.a.sqi.a3`, xem [Phẩm chất của món](#phẩm-chất-của-món)). Remake bỏ màu theo phẩm chất |

#### Bảng chi tiết món Chợ trời (`com.g.a.sqb`)

Chạm một món ở tab Mua hay Đang bán mở bảng `com.g.e.sqcl` với nội dung `com.g.a.sqb` (lớp 917, `implements com.g.t.sqcm`, như `sqe` của túi).
Đọc 03/12 bằng JNI trace từng hàm và giả lập (`scratchpad/emu/mk_a1.py`, `mk_b7.py`, `mk_a6.py`, `mk_ccy.py`, `mk_vsqb.py`). Toạ độ tính từ góc
trên-trái vùng nội dung (x, đỉnh) của bảng, y xuống, rộng w. [Đo code]

| Phần | Công thức | Địa chỉ | Remake (`HudMarketSpec.Detail`) |
|---|---|---|---|
| Ô món | `slot_empty` (`sqk.aM`) 48 × 48 ở (0, 0), rồi `sqq.a(Batch, x, y)` (icon, viền động, "+N") | `a1` 0x26b3b10, 0x26b3c48 | `EmptySlot` + `ItemSlot` |
| Biểu tượng hệ | khi `sqq.a()` ≥ 1: `sqds.a(Batch, 58, (48 − c)/2, hệ)`, cỡ `sqds.b/c` (23, xem Bản thân) | `d(sqq)` 0x26b8008, `a1` 0x26b4970 | `ElementSize` |
| Tên | regular18 (`sqey.J`), màu `sqm.b(sqr, sqq.y)` (phẩm chất), chữ `c(sqq)` = tên + " +" + x khi x ≥ 1; x = 58 (+ 23 khi có hệ), rộng w − x, xuống dòng, đỉnh = (48 − số dòng × 22)/2 | `a1` 0x26b5084, 0x26b53ec | `NameGap`, `NameLine` |
| Vạch | `sqb.u` (b4cce0), (0, 52) w × 1 | 0x26b5d6c | `SepGap`, `SepH` |
| Khung chợ | NinePatch `row_card` (`sqk.aW`, 14) ở (0, 57) w × (dòng × 22 + 10): 3 dòng có người bán, 2 dòng khi `sqq.u.trim()` rỗng (`sqb.a(sqq)` 0x26ca3a8) | `b7` 0x26c501c, `e9` | `BoxGap`, `BoxPad`, `BoxBottom` |
| Nhãn | `h[]` = {"Giá bán", "Thời gian còn", "Người bán"} (clinit 0x26cff00/0x26cff68/0x26cffd0, bảng chuỗi chỉ số 33/34/35), regular16 màu `sqb.a` (666666), (6, 57 + 6 + 22n) | `b7` 0x26c5c18, 0x26c7778, 0x26c9150 | `Labels`, `LabelW` 120 |
| Giá | `sqaa.a(sqq.d)` (dấu chấm) màu `RED`, x = 6 + 120; biểu tượng tiền `sqdn.b(Batch, sqq.c, x + rộng chữ + 4, đỉnh)`: icon theo loại tiền (0 Xu, 1 Xu khóa, 2 Lượng) đặt đáy (y lên) = đỉnh − (20 + cao)/2 | 0x26c665c, 0x26c6d30; `sqdn.b` 0x3822dc4 | `CoinGap`, `Coin` |
| Thời gian còn | `com.mh.v.sqb.b(sqq.v, now)` ("…h:…m:…s", hết hạn "Hết hạn"), màu `RED` khi `v.sqb.a(v, now)` (hết hạn), không thì `sqb.s` (ff7f00) | 0x26c84e8, 0x26c7bcc | `Expired` |
| Người bán | `sqq.u`, rộng w − 132, màu `sqb.t` (165526) khi `sqq.u.equals(sqin.f.b)` (của mình, `v.sqb.a(sqq, String)` 0x1f699b8), không thì `sqb.n` (416cae) | 0x26c9714, 0x26ca26c | `GroupInk` / `SqbTeal` |
| Dòng món | bắt đầu ở 57 + khung + 6, bước 20 (regular16): phẩm chất (`sqe.a` dùng chung), "Yêu cầu cấp: " (RED khi cấp < yêu cầu), "Độ bền: w/l" khi l ≥ 1 (RED dưới 30 %), chỉ số `BLUE`, mô tả `BLACK` (xuống dòng), giới tính `RED`, "Cần m búa để sửa chữa" / "Không thể sửa chữa" `RED`. **Không có dòng bộ đồ** (khác `sqe`) | `a6` 0x26b9248 | `Line`, `LineSize` |

Khác với bản trước của remake: bảng chi tiết Chợ trời dùng chung `ItemInfo` của túi (ô giữa, tên dưới ô, có dòng bộ đồ, không có giá, thời
gian, người bán). Sửa 03/12: `MarketWindow.MarketInfo` (`Hud/Windows/MarketWindow.cs`). Ảnh mock: `captures/evidence-static-rea/ui-b/crop-market-detail*.png`.
Không có ảnh máy của bảng này.

Còn mở: loại tiền `sqq.c` (remake chưa nhận, vẽ Xu); chuỗi thời gian còn của remake vẫn là `MailMarketText.TimeLeft` ("23 giờ 10 phút"), game
dùng "…h:…m:…s" của `v.sqb.b` (chung với dòng danh sách, ngoài phạm vi lần này).

#### Còn mở (nhóm B)

- **Khung và cỡ của các cửa sổ**:
  - Gồm: chỗ đặt, rộng, cao của khung, panel, thẻ dòng (BXH, Chợ trời), ô quà, thẻ mốc, ô nhập.
  - Hiện vẫn là số đo trên ảnh p04–p20. Các log stagewalk cũ chỉ có Label, không có khung, panel hay ảnh.
  - Đã thử: viết `scratchpad/hud-b/frida/walkall.js`, duyệt mọi actor của Dialog đang mở, có x/y/w/h, drawable và thông tin ScrollPane. Chưa chạy được vì game mất kết nối ở lượt này.
  - Cần: chạy `walkall.js` cho từng cửa sổ khi game đang ở trong bản đồ.
- **Cỡ chữ không có trong log Frida**: chữ trên nút ảnh của Phúc lợi, chữ trên huy hiệu BXH. Phông thì đã có.
- **Chợ trời, phần chưa đọc**:
  - Bố cục trong thẻ món (396 × 66,7: ô hình, chữ, nút "Rút về") vẫn là số đo trên ảnh: walkall không thấy actor con vì com.g.a.sqar tự vẽ.
  - Chỗ mũi tên trong sqdt.
  - Lề trên của lưới túi tab Bán (remake dùng 2).
  - Ô tiền: không phải actor.
- **Khung các cửa sổ khác** (Trò chuyện, Cộng đồng, BXH, Cẩm nang, Phúc lợi) vẫn đo trên ảnh; walkall chưa chạy cho chúng.
- **Tab mở khi bấm mở rộng khung chat nhỏ**: chưa đọc listener com.g.t.sqba (remake mở Lân cận).
- **Chạm ra ngoài khung chat nhỏ thì đóng**: chưa đọc listener.
- **Ảnh nền ô nhập của Trò chuyện** (remake dùng input_bg): style tf-18 có background, chưa đọc tên ảnh.
- **Cẩm nang**:
  - nền hai cột (remake dùng panel_list);
  - cỡ khối figure và bố cục chữ `sqd` (bước dòng);
  - ~~mã `element:`, `skill:`~~, ~~cách co khi màn hẹp~~: đọc 03/12, xem [Cẩm nang](#cẩm-nang).
- **`c2s/1278 u8 0` có phải danh sách mã quà không.**
- **Vị trí cuộn của hàng thẻ Phúc lợi**: log nativecolors b6-online có thẻ đầu "Lv.21" ở x 61 trong nội dung, tức hàng **không** cuộn tới cuối khi mọi mốc đã nhận. Quy tắc "cuộn tới thẻ đầu chưa nhận" vẫn chưa có nguồn, và chỗ cuộn khi có thẻ chưa nhận chưa đọc được. Cần đọc `ScrollPane.getScrollX()` lúc chạy (`walkall.js` có in sẵn).
- **Lịch Điểm danh**: chữ đã đúng toạ độ. Khung, ô ngày, dấu đã điểm danh, thanh và rương mốc của trang ngang chưa đọc được từ game gốc;
  bản làm lại (project đặt) dùng ảnh và khoảng cách của trang dọc, đặt theo chữ ngang đo Frida (`HudCheckinSpec.Landscape`: chữ ngang
  khớp đúng các khoảng của trang dọc, ra thanh x 48,5 rộng 836, ô đầu (257,5; 700)). Mock `hud-welfare-month`, `hud-welfare-calendar`.
  - Chúng được vẽ bằng `Batch` trong `com.g.g.sql.a25`/`b26`.
  - Tên ảnh `gift_cal_cell` / `gift_cal_today` / `gift_cal_missed` có trong GameAssets, nhưng chưa thấy lệnh vẽ nào gắn với chúng.
- **Thanh tiến độ phía sau "52 / 180 phút"**:
  - `sqd.a(batch, q, r, s, …)`, với q, r, s tính trong `sqv.a6` (0x2faaa38) từ float 24, 200, 360, 216.
  - Đã đọc: các hằng float và các field được gán. Chưa đọc: giá trị cuối cùng lúc chạy.
- **Màu chữ tin chat ngay trong cửa sổ Trò chuyện**: màu `sqba.a(kênh)` đã có, nhưng chưa thấy tin thật nào trên máy để xác nhận cách `com.g.e.sqkb` dùng màu đó.

### Còn thiếu (nhóm B)

- ~~Thanh cuộn dọc của BXH và Chợ trời~~: đã dựng (`HudWindows.VBar`).
- Bố cục tab Bán và Đang bán của Chợ trời: chưa chụp.
- Màu chữ tin chat: ảnh không có tin nào.
- Quy tắc cuộn hàng thẻ Phúc lợi: mới thấy một trường hợp (hết thẻ chưa nhận thì cuộn tới cuối).
- ~~Hình vật phẩm~~: `ItemArt` (`Content/ItemArt.asset`) nạp hình theo số icon cho mọi món (rà 03/12).
- Màu chữ tin trong Trò chuyện (Frida chụp lúc không có tin).
- Lịch tháng của Điểm danh và thanh "n / 180 phút" của Quà online: chữ đã dựng theo toạ độ Frida; ô nền ngày, dấu điểm danh, thanh mốc tháng của game gốc còn mở (bản làm lại vẽ như trang dọc, xem trên), thanh tiến độ online còn mở.

<a id="dữ-liệu-giả"></a>

## Dữ liệu giả (client chạy không có server)

Khi chưa nối server, client vẫn có đủ dữ liệu để xem mọi cửa sổ với **đồ thật của game**. Chạy cả trong game thật (Play, bản build), không chỉ trong UiMock.

| Phần | Ở đâu |
|---|---|
| Bảng vật phẩm | `Resources/ItemCatalog.txt`: 731 món của `data/items.json` (bảng `it1` bản 32: mã, loại, icon, hình trên người, cấp mặc, giới tính, xếp chồng, độ bền tối đa, tên, mô tả) và 31 mẫu chỉ số `it0` ("# phòng thủ"). Đọc bằng `Games.Core.Items.ItemCatalog` |
| Hình vật phẩm | `Resources/ItemArt.asset`: hình `GameAssets/items/i<N>.png` theo số icon (341 hình), tra bằng `ItemArt.Icon(n)`, `ItemArt.ForItem(mã)`. `Hu.Img` tự lấy khoá `items/i<N>` từ đây khi HudArt không có, nên mọi cửa sổ (Sổ danh hiệu, Chợ trời, Phúc lợi…) hiện đủ hình |
| Sinh lại hai file trên | `npm run export:items` (`src/cli/export-item-art.ts`) sau khi `data/items.json` hay bộ icon đổi |
| Bản ghi vật phẩm | `ItemStack`: mã, số lượng, độ bền, hệ, cường hoá (`field0`), khoá (`field1`), phẩm chất (`field4`), dòng chỉ số, như bản ghi `s2c/9`, `s2c/1187` ([12](events/12-skills-items.md#bản-ghi-vật-phẩm)) |
| Số liệu giả | `Dev/MockWorld.cs` (assembly `Games.Dev`, chỉ editor hoặc `CLLT_MOCK`): `MockWorld.Fill(HudState, CharacterRecord)`, qua `MockWorldSource` (`IWorldDataSource`); `WorldScreen.Open` gọi `WorldData.Source?.Fill` một lần cho mỗi HudState |
| Trường mới của HudState, cách vẽ | `Hud/State/HudState.Items.cs`: `bagItems` (ô túi), `equipped` (10 ô Bản thân); `Hud/State/HudState.Mail.cs`: `mailExtras` (nội dung, quà của thư); ô vật phẩm `HudWindows.ItemSlot` (`Hud/HudChrome.cs`), bảng chi tiết `Hud/Windows/ItemInfoWindow.cs`, phần chi tiết thư `Hud/Windows/MailWindow.cs` |

Nội dung giả:
- Nhân vật được nâng lên **cấp 55** (đủ mặc đồ cấp 51), thẻ sứ quân "SuQuanA". Mặc bộ Anh Hùng theo giới tính (Vòng Anh Hùng, Giáp/Áo Anh Hùng, Kiếm Anh Hùng +6, Nhẫn Quỷ, Giày Anh Hùng, Dây Chuyền Chữ Thập, Cánh Quỷ, Thú cưng Chồn nhỏ), như nhân vật trong ảnh 01. Nón, áo, vũ khí đổi luôn tấm đồ của `CharacterRecord` (`hat`, `clothing`, `weapon` = `graphic` trong bảng vật phẩm; `weaponLevel`, `weaponElement` theo vũ khí), nên nhân vật trên bản đồ mặc đúng đồ.
- Túi 42 ô mở (8 ô khoá như ảnh 01), 36 món: bình, búa, đá cấp 5–9, trứng, bùa, nguyên liệu bậc 2, linh châu, rương, đồ chưa mặc (có một món hỏng, một món cấp 101 chưa mặc được), cánh, thú cưng. Game chỉ có một lưới túi, không có tab.
- Nhiệm vụ chính 7 "Quét Sạch Sơn Trại" (`data/quests.json`), đang ở bước diệt Chỉ Huy Sơn Tặc 1/4; tab Phụ là nhiệm vụ hằng ngày.
- Hòm thư 5 thư, 3 thư có quà (Xu khóa, đá, Tăng Kinh Nghiệm, nón, bình, danh hiệu). Chạm thư hiện nội dung và quà; **Nhận**/**Nhận hết** đưa quà vào túi (Xu khóa vào ví).
- Chợ trời (vũ khí cấp 51/101 đủ ba phẩm chất), Sổ danh hiệu (10 danh hiệu thật), Phúc lợi, BXH (tên `NguoiChoiA`… là tên giữ chỗ), vài dòng chat.

**Bảng chi tiết vật phẩm** (chạm một ô trong Bản thân hay quà trong thư): làm theo code ngày 30/11, xem mục ngay dưới. Nút: đồ đang mặc **Cởi ra**, **Sửa chữa** (tốn 1 Búa Sửa Chữa); đồ trong túi **Trang bị** hay **Sử dụng** (bình, Tăng Kinh Nghiệm, trứng), **Vứt bỏ** (hỏi lại). Nút **Sắp xếp** dồn túi. Mọi nút chỉ đổi dữ liệu trên máy; thông báo sau mỗi nút là toast của game (`UiKit.Toast`, xem [Toast và hộp Thông báo](#toast-và-hộp-thông-báo)).

<a id="bảng-vật-phẩm-màu-theo-code"></a>

### Bảng vật phẩm: màu và bố cục theo code (30/11)

Đọc bằng `scratchpad/unity-npc/tools/ann.py` (gọi JNI kèm tên lớp, trường, hàm) trên `captures/apk-1.1.2-vc9/lib/libgdx-flashds.so`, rồi kiểm trên ảnh máy `captures/item1-2026-11-30/` (02-worn-weapon: Kiếm Anh Hùng +6 đang mặc; 03-potion: Hoàn Linh Dược trong túi; 01-self: túi đồ). Màu đo trên ảnh bằng `ink.py` khớp mã màu đọc từ code ở mọi dòng.

| Phần | Theo code | Nguồn |
|---|---|---|
| Khung bảng | `com.g.e.sqcl` (Dialog "Chi tiết vật phẩm", không modal, không làm tối nền): bảng 360 × 380 (dọc: min(360, 0,82 × rộng)), nền skin `draw-bg-5`, góc `sqas` 36, vùng cuộn `inventory-detail` 360 × (380 − 110), hàng nút `com.g.h.sqn` cao 42 cách trên 6, nút đóng `btn-close` 36. Chạm ra ngoài bảng thì đóng | jadx `com/g/e/sqcl.java` [Đo code] |
| Chỗ đặt | bảng có nền `draw-bg-5` (lề 9 mảnh 20 thành lề của Table) nên khung ngoài 400 × 358, giữa vùng nội dung Dialog (cao 494): góc (334, 68); vùng cuộn (354, 88) 360 × 270; nội dung `com.g.t.sqcn` (368, 102) 332 × 242 (lùi 14); hàng nút `sqn` (354, 364) 360 × 42; nút đóng `Button` 36 × 36 ở (710, 56), tức (rộng − 24, −12) so với khung | jadx `sqcl` + skin [Đo code]; đọc sống bằng `scripts/frida/skinprobe.js` khi bảng đang mở (30/11) [Đo Frida] |
| Ô vật phẩm | ô 48 giữa trên cùng (`com.d.sqk.aM` = `ui/slot_empty` rồi `sqf.a(Batch, x, y)`), ở đỉnh nội dung; nội dung lùi lề nền vùng cuộn 14 (`panel_list`) | `com.g.a.sqe.a` 0x26d997c [Đo code] |
| Tên | dòng tên cách đỉnh nội dung 54, cao `sqey.J.b()` = (int)(lineHeight × 1,2) = 22 (`com.a.sqd.b` 0x6c84fc; `chelthm_regular.fnt` lineHeight 50 ở cỡ 48); biểu tượng hệ `com.mh.sqds` 15 × 15 (`elementsicon` 60 × 15 chia 4) đáy ở dòng tên − (22 + 15)/2; tên + `" +"` + cấp cường hoá, font `sqey.J` (chelthm_regular 18), căn trái; màu `com.mh.s.sqm.b(món, phẩm chất)`. Các dòng sau: vạch ở dòng tên + 22 + 5, dòng đầu ở + 10, mỗi dòng `sqey.I.b()` = 20 | 0x26da21c…0x26ddae8 [Đo code] |
| Màu phẩm chất | `sqm.h` = {`sqb.p`, `sqb.w`, `sqb.x`, `sqb.y`}: Thường **0b1b59**, Hiếm **0f7a24**, Quý **1565c0**, Sử Thi **8e24aa**; tên phẩm `sqm.g` = {Thường, Hiếm, Quý, Sử Thi}. Món không có phẩm chất (bình…) dùng `sqb.p` | clinit `sqm` 0x1edbb98 [Đo code; ảnh: Hiếm 1b8030→0f7a24, bình 162661→0b1b59] |
| Vạch dưới tên | 1 điểm, `Batch.setColor(sqb.u)` **b4cce0**, dưới dòng tên 5 | 0x26dd91c [Đo code; ảnh b4cce0 đúng] |
| "Phẩm chất: X" | font `sqey.I` (chelthm_regular 16): nhãn `Color.BLACK`, tên phẩm màu phẩm chất; chỉ khi `sqm.a(sqr, E)`: loại 0, 1, 2, 3, 8, 9 và phẩm chất 0…3 | `com.g.a.sqe.a` static 0x26ec388 [Đo code] |
| "Yêu cầu cấp: N" | `Color.BLACK`, **`Color.RED`** khi cấp nhân vật (`sqcc.M`) thấp hơn cấp mặc (`sqr.i`) | 0x26df3f8 [Đo code] |
| "Độ bền: r/l" | `BLACK`, **`RED`** khi r × 100 / l < 30 | 0x26e1468 [Đo code] |
| Dòng chỉ số | `sqf.v[i].a()` màu **`Color.BLUE`** (0000ff); `com.mh.s.sqj.a()` (0x1ed4f60) thay "#" trong mẫu it0 bằng "+ " + số (âm: "- " + trị tuyệt đối), nên "+ 62 sức tấn công" | 0x26e3be0 [Đo code; ảnh 1011fe] |
| Dòng bộ đồ | `sqe.b(món)`: dòng đang có `sqb.t` **165526**, chưa có `sqb.a` **666666**. Món của ảnh 02 không có dòng nào. Chữ, điều kiện, món nào tính: [inventory](inventory.md#dòng-bộ-đồ-comgasqeb); remake vẽ từ 03/12 (`ItemSets`) | 0x26e580c [Đo code] |
| Mô tả | `sqr.c` màu `BLACK` | 0x26e6c34 [Đo code] |
| Khác giới tính | `RED`, chữ `sqf.n`: "Đồ giành cho NAM", "Đồ giành cho NỮ", "Giành cho cả NAM & NỮ" | 0x26e862c, clinit `sqf` [Đo code] |
| Sửa chữa | đồ có độ bền tối đa ≥ 1: "Cần " + `sqr.m` + " búa để sửa chữa" (hay "Không thể sửa chữa"), vẫn màu `RED` | 0x26ea478 [Đo code; ảnh fc1112] |
| Nút | hàng `com.g.h.sqn` cao 42, cách 8, lề 12; nút `btn_blue` NinePatch 14/14/14/14. Hàm dựng `com.g.c.sqa(chữ, font)` cho rộng max(140, chữ + 30), nhưng ảnh máy có nút rộng chữ + 30 (Cởi ra 77, Sửa chữa 89): **rộng nút còn mở** (cần đọc `Rectangle` của từng nút bằng Frida `skinprobe.js`) | jadx [Đo code] |

Ô vật phẩm (`com.mh.s.sqf.a(Batch, x, y)`, 0x1e94760; dùng cho túi, ô trang bị, quà thư, bảng chi tiết):
- ô 48; hình theo `sqr.e` (icon) qua `com.mh.q.sqg.a(Batch, icon, x, y, …)` ("SmallImage": đọc file `offline/` + "i" + số + ".dat" bằng `com.tlgdx.twelvelord.sqx.b`, tức thư mục asset tải về trên máy, không có trong APK) [Đo code `sqg.e` 0x1d5c444, `sqg.d` 0x1d5b958]; ổ khoá `sqh.h` (lock2) góc trên-trái cách 3 khi món bị khoá;
- chữ góc dưới-phải, căn phải (Align 16) cách phải 3, cách dưới 3, font `sqey.t` (chelthm 14, viền đen 1, bóng 1);
- đồ cường hoá (`field0` ≥ 1): "+N" màu **`Color.GOLD` ffd700** [Đo code; ảnh ffd701];
- món xếp chồng: số lượng màu trắng [Đo code; ảnh fefefe].
- Trong bảng chi tiết, ô hình vẽ `com.d.sqk.aM` = `ui/slot_empty` (khung xanh) trước rồi mới vẽ hình món [Đo code: nạp `aM` 0x241a9ac, vẽ trong `com.g.a.sqe.a` 0x26d9c28].

Thư: khung chi tiết `com.g.t.sqcy(rộng − 12, 14)` (jadx; trong `com.g.e.sqcx`) chứa hai ScrollPane: nội dung `com.g.t.sqda` (rộng − 28) và hàng quà `com.g.t.sqdc`; `sqcy.layout` (0x37ec870) đặt hai ScrollPane bằng `setBounds`. `sqda.draw` (0x37d9c44): tiêu đề font `sqey.r` (chelthm 16) màu `sqb.p` 0b1b59; người gửi, giờ font `sqey.y` (chelthm_regular 14) màu `sqb.a` 666666; nội dung đen; vạch `sqb.u`. `sqdc.draw` (0x37e41ac): quà là ô 48 bước 50, thư đã nhận vẽ tối (`Batch.setColor(0,45, 0,45, 0,45, alpha)` 0x37e6918, alpha giữ nguyên; chữ không đổi) [Đo code].

**Skin của bảng** (`com.g.sqe.a()` 0x26513e0, đọc bằng `scripts/jni/trace.sh`; tên trường `com.d.sqk` → file theo `com.d.sqk.b` 0x241991c) [Đo code]:

| Kiểu skin | Là gì | Lề 9 mảnh (trái, phải, trên, dưới) |
|---|---|---|
| `draw-bg-5` (nền bảng chi tiết) | NinePatchDrawable(`sqk.Y`) = `ui/panel_plain` | 20, 20, 20, 20 (nạp 0x2426144) |
| `draw-bg-dlg-white` | `sqk.X` = `ui/panel_dialog_white` | 20, 20, 44, 20 |
| `draw-title-bg` | NinePatch(TextureRegion(`sqk.W` = `ui/title_plate`), 24, 24, 20, 20) (0x2686dd0…0x2686f24, sửa 02/12; remake `HudFrameSpec.Dialog.PlateSlice` dùng cho mọi tấm tiêu đề) | 24, 24, 20, 20 |
| WindowStyle `default` (hộp Thông báo) | NinePatchDrawable(`sqk.aF`) = `ui/window_bg`, tiêu đề chelthmbd18 | 30, 30, 30, 30 |
| `inventory`, `inventory-no-bar`, `inventory-detail` (ScrollPane) | nền `sqk.aB` = `ui/panel_list` | 14, 14, 14, 14 (nạp 0x24355a0) |
| góc `sqas(S, T, U, V, 36)` | `ui/frame_corner_tl/tr/bl/br` | |
| `btn_blue` / `btn_gray` | `sqk.ab` / `sqk.ah` | 14, 14, 14, 14 |
| toast | `sqk.aa` = `ui/toast_bg` | 110, 110, 11, 11 |
| hộp nổi `com.g.o.sqi` | `sqk.Z` = `ui/notice_bg` | 110, 110, 0, 0 |

Ô trang bị của Bản thân (`com.g.h.sqp`, clinit 0x30a4538) [Đo code]: ô i (cột trái 0–4 trên xuống, cột phải 5–9) giữ món loại `a[i]` = {0, 1, 8, 6, 7, 2, 3, 9, 4, 5} và vẽ ảnh chờ `h[i]` = {0, 1, 8, 2, 3, 4, 5, 9, 6, 7}. Vậy danh hiệu (loại 7) nằm ô trái dưới cùng, ảnh chờ huy hiệu (3); loại 6 (không có món nào ở 1.1.2) là ô tóc. `ItemCatalog.EquipKind` theo đúng bảng này (test `Slots_follow_the_game_slot_tables`).

<a id="ô-cải-trang"></a>

**Ô Cải trang.** Ở 1.2.1 loại 6 là Cải trang (746–749, "Mặc vào ô Cải trang"); bảng `a` của `sqp` vẫn giữ ô 3 (cột trái, hàng 4) cho
`J[6]`, bảng chỉ thêm ô 10 Pháp tướng (`captures/apk-1.2.1-vc11/notes/costume-spirit.md` §2d). Vị trí ô cải
trang của gốc chưa thấy trên máy; remake đặt cải trang (loại 6, ô server 8) vào đúng ô này: `ItemSpec.EquipSlots[6] = 2`, cột trái
hàng 4 của Bản thân và Xem thông tin, ảnh chờ vẫn là ô tóc (chỉ số 2 của `equip_slot_placeholders`) [suy ra từ bảng `a` + lựa chọn
của bản làm lại]. Chạm ô mở bảng chi tiết, nút Tháo như ô khác.

**Hạn dùng (bản làm lại, 16/12;** [luật server](../../game-server/docs/rules/items.md#hạn-cải-trang)**).** Bảng chi tiết có dòng hạn dưới cấp
yêu cầu ("Hạn dùng: 7 ngày, tính từ lần mặc đầu", "Còn hạn: 6 ngày 05:12:33" đếm ngược từng giây, dưới một ngày thì chỉ còn giờ:phút:giây, "Đã hết hạn"); món đã hết hạn chỉ còn nút Vứt bỏ. Ô túi của món hết hạn mang dấu `ui/hud_broken_equip` như đồ hỏng (chủ game chọn). Giờ còn lại tính theo đồng hồ máy,
nhưng chỉ server mới báo hết hạn.

<a id="toast-và-hộp-thông-báo"></a>

#### Toast và hộp Thông báo

**Toast** (`UiKit.Toast`, dùng cho mọi màn): hệ `com.g.o.sqt` (Group, giữ danh sách), `sqy` (hàng đợi, hằng số), `sqz` (một toast), `squ` (Actor vẽ), `sqv` (bố cục) [Đo code]:
- `squ.draw` (0x32f9598): NinePatch `sqk.aa` (`toast_bg`, lề 110/110/11/11) phủ hộp actor, màu nhân alpha; chữ font `sqey.r` (chelthm 16) trắng, căn giữa (`sqg.a(…, align 1)`).
- Rộng (`sqv.a1`, `a3`, `b2`): tối đa max(220, min(600, rộng stage − 64)); rộng = max(220, min(tối đa, ceil(chữ) + 168)); chữ xuống dòng ở rộng − 168.
- Cao (`sqv.a4`): max(44, ceil(chữ) + 22).
- Chỗ (`sqv.a5` 0x3309024, giả lập `settle/toast.py`): toast mới nhất có tâm ở 0,58 × H (H = cao stage thật, `sqt.a` 0x33040d0) tính
  từ dưới; toast cũ hơn xếp lên trên, cách 6; tối đa 3 (`sqy.a`). Rồi `dời = min(đỉnh cũ nhất − (H − 146), đáy mới nhất − 8)`; dời > 0
  thì trừ khỏi mọi toast (`Math.min` 0x3309714–0x33099ec). Ví dụ (đáy, y-lên): H 500, [44] → 268; [44, 44] → 310, 260; [400] → 8;
  [150 × 3] → 320, 164, 8; H 540, 3 × 44 → 350, 300, 250. Unity: `UiKit.ToastBottoms`, `ToastSpec.TopMargin` 146 / `BottomMargin` 8,
  H = `StageSize.Current().h`.
- Toast hạ thấp (project đặt, không có trong game gốc): toast tới lúc bảng chi tiết vật phẩm đang mở (`HudToast` → `low`) và toast đang hiện
  khi bảng mở (`UiKit.LowerToasts`) xếp thành nhóm riêng, tâm ở 0,08 H từ dưới (`ToastSpec.LowFromBottom`) thay cho giữa màn, để
  không che bảng; nhóm này cao quá thì đẩy lên cho đáy không dưới 8. Toast đã hạ giữ chỗ tới khi tắt.
- Thời gian (`sqy.a(String)` 0x3313c68): max(2, min(min(8, 4,5 + 0,75 × (số dòng − 1)), 1,8 + 0,035 × số ký tự)) giây; số dòng theo ký tự xuống dòng (`sqy.b`).

<a id="toast-trùng-lời"></a>

**Toast trùng lời và lời tới dồn** (03/12, giả lập `com.g.o.sqy.c(String)` 0x3314b18 và `sqz.a(String)` 0x330cef8 bằng
`jni/emu`, script và kết quả ở `captures/evidence-challenge-range/emu/`) [Đo code]. `sqt.a(String)` (0x32fd344) đưa mọi lời
vào `sqy.c`; danh sách `sqy.m` xếp từ cũ tới mới, mỗi `sqz` giữ lời `b`, số dòng `c`, thời gian `d`, tuổi `f`, thời gian từ lần đổi
lời `g`, số lần `h` (bắt đầu 1), cờ đang tắt `i`:
1. Lời chỉ có ký tự ≤ khoảng trắng (`String.trim().isEmpty()`) thì bỏ, không hiện gì.
2. Xét trước **toast mới nhất** (chỉ con đó; `sqz.a(String)` gọi đầu tiên): chưa tắt, `g < 0,05` giây (hằng 0x3d4ccccd, `0,05` thì
   không) và số dòng cũ + số dòng lời mới ≤ 6 (`sqy.l`) thì **nối** vào nó, **kể cả khi cùng lời**: `b = b + "\n" + lời` (`sqz.b(String)`
   0x330d7bc), tính lại số dòng, `d` theo lời đã nối, `f = min(f, 0,15)`, `g = 0`; `h` giữ nguyên. Vậy các lời tới cùng một khung (ba
   toast liền nhau, hay ba lần cùng một lời) hiện thành một toast nhiều dòng.
3. Không nối được thì tìm toast **chưa tắt** (`i` = false) mà lời **đúng y** (`equals`, không cắt khoảng trắng) ở bất kỳ chỗ nào trong
   danh sách: không thêm toast; `h` + 1 và `f = min(f, 0,15)` (0x331680c, hằng 0x3e19999a), tức toast đó đếm lại thời gian từ lúc vừa
   hiện xong. Toast cùng lời đang tắt thì không tính (thêm toast mới). Lời nằm trong một toast đã nối không khớp.
4. Không thì thêm toast mới; đã có 3 toast chưa tắt thì con cũ nhất bắt đầu tắt.

Khi `h` đổi, `sqt.a(F)` (0x32ff908) đặt `squ.c = max(squ.c, 0,12)` rồi giảm dần; `squ.draw` (0x32f9598) phóng nền theo `c / 0,12`
(nảy nhẹ). Chữ không có số đếm: `squ.draw` chỉ vẽ `sqz.b()`. Hệ số phóng chưa đọc ra ([GD21](measure-todo.md#giao-diện-hud-và-cửa-sổ)).

Remake (`UiKit.JoinToast`, `UiToast.Repeat` / `Append`, `ToastSpec.Join`): đúng bốn bước trên; toast đang mờ ra (`_age ≥ seconds`)
tính là đang tắt; vì remake còn mờ vào 0,25 giây (đường mờ của game chưa đọc chỗ dùng, xem dưới) nên khi lặp hay nối tuổi kẹp về
`min(tuổi, ToastSpec.Fade)`: toast vẫn hiện rõ và đếm lại từ đầu như game. Nối giữ số giây người gọi đưa vào (`UiToast.FixedSeconds`);
không đưa thì tính lại theo lời đã nối. Chưa nảy. Thứ tự nối trước, đếm sau đã giả lập lại (`emu/order.py`, `order-trace.py`, kết quả
`.out`): cùng lời hai lần trong 0,05 giây ra "T\nT" với `h` = 1; [T cũ, "Khác" vừa hiện] + T nối vào "Khác"; dòng mới nhất đầy 6 dòng thì
T cũ đếm thêm. Ba lời "Hãy lại gần … để thách đấu" cùng một khung (lỗi PC 03/12) vì thế là một toast ba dòng như game; nhưng một nhát
chém nay chỉ thách đấu một lần ([06-map-mobs](events/06-map-mobs.md#một-lần-thách-đấu-mỗi-nhát-chém)), và bấm lại sau 0,05 giây thì
toast cũ đếm thêm, không thêm dòng. Ảnh `captures/evidence-challenge-range/mock-toast-repeat.png`: ba lần cùng lời cách nhau 0,15 giây,
còn một toast một dòng. Kịch bản `mock-toast3` (ba lời khác nhau cùng khung) ra một toast ba dòng, như game.

**Hộp Thông báo** (`UiKit.Notice`): xem [Hộp thông báo](#hộp-thông-báo-comgesqg).

**Còn mở** (đã thử, chưa đọc ra; giữ số cũ, không suy luận):
- **Rộng nút của bảng chi tiết.** `com.g.c.sqa(chữ, font)` cho rộng max(140, chữ + 30) nhưng ảnh máy có Cởi ra 77, Sửa chữa 89, nên nút này dùng hàm dựng khác. Lần Frida 30/11 đọc mảng nút của `com.g.h.sqn` lỗi (tên trường sai), script đã sửa (tìm trường theo kiểu `Array`/`Rectangle`). Coordinator dặn mỗi lần chỉ gắn Frida một lần (game rớt mạng sau một lần gắn), nên chưa đọc lại. Remake giữ rộng = chữ + 30.
- **Chỗ x của tên khi có biểu tượng hệ.** Code: x + `sqds.b()` (15) cộng một số đọc từ ô nhớ chưa rõ (0x26dabd4); ảnh máy cho 35 so với mép vùng cuộn. Remake giữ 35.
- **Nền ô của món trong túi và ô trang bị.** Hình icon trên máy (`files/dyncache2/offline-a2/i*.dat`, nạp qua `com.mh.q.sqg`) **giống từng byte** `GameAssets/items` (i0, i2, i128, i171, i175 kéo về và giải mã ngày 30/11). Vậy nền xanh của Kiếm Anh Hùng trên máy không phải do bộ icon mới, mà do code vẽ ô (`com.mh.s.sqf.a` gọi `com.mh.q.sqd.a(Batch, F, F, I, I)` khi đồ có cường hoá). **Đã đọc 30/11:** đó là viền động `slotfx_*` theo cấp cường hoá, xem [Ô vật phẩm](#ô-vật-phẩm-bản-thân-túi-đồ).
- **Chi tiết thư:** chỗ đặt hai ScrollPane trong `com.g.t.sqcy.layout` (0x37ec870, `setBounds` theo `max/min` của các hằng 54, 14, 96, 53) chưa đọc hết; chưa đọc sống vì chỉ được gắn Frida một lần (đã dùng cho bảng chi tiết). Remake giữ chỗ đặt cũ trong khung `MailWindow` (`Hud/Windows/MailWindow.cs`).
- **Toast:** đường mờ vào/ra (`sqy` 0,15 / 0,3 / 0,15) chưa đọc chỗ dùng; remake mờ 0,25 giây như trước. (Phần kẹp 146 / 8 đã đọc, xem trên.)

Cánh và thú cưng: nay đã vẽ (`CharacterRig` lớp cánh/hào quang, `PetView`; rà 03/12, xem [character-sprites](character-sprites.md#cánh-sau-lưng)). Mã nhân vật không có trong gói server của bản làm lại.

UiMock: kịch bản `mock-world`, `mock-world-male`, `mock-self`, `mock-self-quality` (hàng đầu túi: Kiếm Anh Hùng phẩm chất −1, 0, 1, 2, 3 ở +0 rồi ở +6; các ô giống nhau), `mock-item`, `mock-item-epic` (bảng chi tiết món Sử Thi +6), `mock-item-worn`, `mock-item-phone`, `mock-item-potion`, `mock-notice`, `mock-toast`, `mock-equip` (mặc ba món từ túi rồi về bản đồ), `mock-mail`, `mock-self-stats`, `mock-quests`, `mock-titles`, `mock-market`, `mock-welfare`, `mock-ranking` (khối `// ===== MOCK DATA` trong UiMock.cs). Các kịch bản khác của UiMock tắt dữ liệu giả (`MockWorld.Enabled = false`) để giữ số so ảnh của mình.

<a id="ô-vật-phẩm-bản-thân-túi-đồ"></a>

## Ô vật phẩm (Bản thân, túi đồ)

Hiển thị thêm của ô, tương tác, nút của bảng chi tiết theo loại món và cách dùng từng nút: [inventory.md](inventory.md).

Đọc ngày 30/11 trên game 1.1.2 (`captures/apk-1.1.2-vc9`). Hai nguồn: mã native (`scripts/jni/trace.sh` cho chuỗi gọi JNI, `r2 pdg` cho phần tính toán) và một lần đọc sống bằng Frida khi cửa sổ Bản thân đang mở (`captures/items-2026-11-30/slotprobe.js`: CModule ghi tham số của các hàm vẽ, không hook Java; log `probe1.log`, `probe1.json`; ảnh `p01.png`, `anim1…3.png`). Toạ độ Frida là toạ độ của Batch, y hướng lên, chưa nhân tỉ lệ thu của cửa sổ. Nhãn: **[Đo code]**, **[Đo Frida]**, **[Còn mở]**.

### Các lớp

| Lớp | Việc | Nguồn |
|---|---|---|
| `com.g.e.sqca` | cửa sổ Bản thân; gọi `sqck.a(sqcc.K, -1)` (túi = mảng `sqcc.K`) | trace `sqca.h`, `sqca.b` |
| `com.g.t.sqck` | lưới túi (Widget trong ScrollPane `inventory-detail`); ô 48 (`g`), cách 2 (`i`), trường `h` = 14 | jadx, trace `sqck.*` |
| `com.g.a.sqd` | bộ vẽ ô của lưới: `sqf.a(Batch, x, y)` | trace `com.g.a.sqd.a1` |
| `com.g.h.sqp` | 10 ô trang bị; bảng `a` (loại món), `h` (ảnh chờ), `i` | clinit 0x30a4538 |
| `com.mh.s.sqf.a(Batch, x, y)` (0x1e94760) | vẽ một ô vật phẩm (túi, trang bị, quà thư, bảng chi tiết) | trace + `pdg` |
| `com.mh.q.sqd` / `com.mh.q.sqe` | hiệu ứng viền ô theo cấp cường hoá (`slotfx_*`) | trace + `pdg` + Frida |
| `com.g.t.sqbv.draw` | dấu chọn ô (4 góc `slot-focus`, `sqh.bk` 28 × 28) | trace |

### Lưới túi (`sqck`)

| Mục | Giá trị | Nguồn |
|---|---|---|
| Cỡ ô, bước | ô 48 × 48, bước 50 cả ngang lẫn dọc | jadx `sqck.g` = 48, `i` = 2; Frida: ô (38 + 50c, 288 − 50r) [Đo code + Frida] |
| Số cột | `sqfe.a(rộng, 48, 2)`; trên máy 10 | `sqck.layout` 0x37823b0; Frida 10 cột [Đo code + Frida] |
| Số hàng | `f` = −1 (Bản thân) thì n = số phần tử của mảng túi; hàng = n / cột + 1 (chia nguyên), tổng ô = hàng × cột | `sqck.i` 0x3780450 (`sdiv` + 1 ở 0x378106c) [Đo code] |
| Ô mở trống | `ui/slot_empty.png` (`com.d.sqk.aM`) 48 × 48 | `sqck.a11` 0x3787034; Frida 42 lần [Đo code + Frida] |
| Ô có đồ | vẽ `slot_empty` trước, rồi `sqf.a` nếu phần tử khác null | `sqck.a11` [Đo code] |
| Ô khoá | chỉ số ≥ n: `ui/slot_locked.png` (`com.d.sqk.aN`) 48 × 48, không vẽ gì thêm | `sqck.a11` 0x3786a40 (`cmp i, size; b.ge`); Frida 8 ô (42…49) [Đo code + Frida] |
| Số ô khoá | luôn là phần còn lại của hàng cuối: n = 42 → 5 hàng, 8 ô khoá; n chia hết cho 10 → thêm cả một hàng khoá | suy từ công thức trên |
| Chỗ lưới | ScrollPane (378,1; 76,7) 575 × 353, `sqck` (392; 90,9) 547 × 325 (treewalk `t-self.log`). Ô (0, 0) ở (315,1; 93,6) tính từ góc trên-trái khung (875 × 489 tại 101; 0,1): lưới 498 rộng nằm giữa `sqck` (lề 24), ô cách đỉnh hàng 2 | treewalk + Frida [Đo] |
| Tỉ lệ thu | gốc Dialog Bản thân 1079 rộng, thu 1068/1079 = 0,9898 cho vừa stage; các số trên là số trước khi thu | treewalk (mục "Bố cục đọc lúc chạy") |
| Dấu chọn | ô đang chọn (`sqck.j` ≥ 0): `sqck.a12` gọi `sqbv.draw(Batch, …, 48, …)` vẽ 4 góc `slot-focus`, nhảy ra 3 rồi về mỗi 5 tick (xem "Dấu chọn ô" dưới mục viền động); remake `_bagFocus` | trace `sqck.a12`, `sqbv.draw`, `sqbz.a`; số nguồn ảnh giả lập `bv48.py` [Đo code] |

### Ô trang bị (`sqp`)

| Mục | Giá trị | Nguồn |
|---|---|---|
| Thứ tự | ô 0…4 cột trái trên xuống, 5…9 cột phải; loại món `a` = {0, 1, 8, 6, 7, 2, 3, 9, 4, 5}; ảnh chờ `h` = {0, 1, 8, 2, 3, 4, 5, 9, 6, 7}; `i` = {−1, −1, 270, −1, −1, −1, −1, 300, −1, −1} | clinit 0x30a4538 (đọc lại 30/11) [Đo code] |
| Ô trống | chỉ vẽ ảnh chờ: vùng 59 × 59 ở (h × 59, 0) của `ui/equip_slot_placeholders.png` (`com.d.sqk.aK`, dải 590 × 59), vẽ 48 × 48. Không có `slot_empty` dưới | `sqp.a17` 0x309f4f0; Frida ô 3, 4, 8, 9: nguồn x 118, 177, 354, 413 [Đo code + Frida] |
| Nhánh dự phòng | khi `h[ô]` < 0: `slot_empty` rồi icon `i[ô]` (270 giày, 300 dây chuyền) màu (1, 1, 1, alpha × 0,45). Với bảng hiện tại `h` không âm nên nhánh này không chạy | `pdg sqp.a17` [Đo code] |
| Ô có đồ | `slot_empty` 48 rồi `sqf.a(Batch, x, y)` | `sqp.draw` 0x3098674, 0x309882c; Frida 6 ô [Đo code + Frida] |
| Chỗ | cột trái x 132, cột phải x 314; đáy ô y 379, 329, 279, 229, 179 (Batch, y lên). Tính từ góc trên-trái khung: x 31 / 213, đỉnh 72,9 + 50n; cỡ 48, bước 50 | Frida + treewalk [Đo] |

### Một ô vật phẩm (`com.mh.s.sqf.a`, ô 48)

Thứ tự vẽ, (x, y) là góc dưới-trái ô, y lên:

| # | Lớp | Khi nào | Ảnh, chỗ, màu | Nguồn |
|---|---|---|---|---|
| 1 | icon | luôn | `com.mh.q.sqg.a(Batch, sqr.e, x, y, 0)` → `com.mh.q.sqf.a`: vẽ texture `offline/i<icon>.dat` cỡ (rộng ảnh / d, cao ảnh / d), d là hệ số của file. Nền màu của ô **nằm sẵn trong ảnh icon** và theo loại món, không theo phẩm chất (xem [Phẩm chất của món](#phẩm-chất-của-món)); code không vẽ nền theo phẩm chất hay hệ | trace `sqf.a11` 0x1e94cf0, `q.sqf.a5` 0x1d56970; Frida icon 73, 106, 289, 128, 154, 311 ở góc ô [Đo code + Frida] |
| 2 | viền động | `field0` (cường hoá, `sqf.q`) ≥ 1 | xem mục sau | `sqf.a11` → `sqd.a13` [Đo code + Frida] |
| 3 | tim vỡ | `sqf.r` = 0 **và** `sqr.l` > 0 (r, l là độ bền hiện tại và tối đa theo thứ tự bản ghi; xem Còn mở) | `broken_heart.png` (`com.d.sqk.aL`, 14 × 12) góc trên-phải cách 3: (x + 48 − rộng − 3, y + 48 − 12 − 3) | `pdg sqf.a11` (dòng `if (r == 0)`, `if (0 < l)`), trace 0x1e9724c [Đo code; chưa thấy trên máy] |
| 4 | ổ khoá | cờ `sqf.t` = false (Frida: đúng các ô có ổ khoá trên ảnh `p01.png`) | `lock2` (`sqh.h`, 10 × 12) ở (x + 3, y + 33): góc trên-trái cách 3 | `pdg` (`if (t == 0)`), Frida (135, 412) cho ô (132, 379) [Đo code + Frida] |
| 5 | "+N" | `field0` ≥ 1 (mọi loại món, không riêng trang bị) | chữ "+" + N (`sqw.a`), font `sqey.t` = chelthmbd14 (chelthm đậm 14, trắng, viền BLACK 0,1), màu `Color.GOLD` ffd700 × màu Batch; gọi `a(Batch, s, x + 45, y + 20, 16)`: căn phải, mép phải cách ô 3, đỉnh chữ cách đáy ô 20 (= 3 + `sqey.q.b()` 17), tức hộp chữ 17 cao, cách đáy 3 | trace 0x1e98d78, Frida (177, 399, 16) cho ô (132, 379) [Đo code + Frida] |
| 6 | số lượng | `sqr.b()` (= `sqr.k` > 1, 0x1eea730; k là số xếp chồng tối đa) **và** `sqf.s` > 0 (nên có "1") | `sqw.b(s)` (gọi một hàm tĩnh chưa đọc tên), cùng font chelthmbd14, màu trắng × màu Batch, cùng chỗ (x + 45, y + 20, căn phải). "+N" và số lượng là hai `if` riêng, có thể cùng vẽ | trace 0x1e9a238, Frida (83, 308, 16) cho ô (38, 288) [Đo code + Frida] |

Không có trong code ô: nền theo phẩm chất, dấu hệ, dấu "mới", dấu đang mặc. Phẩm chất chỉ dùng cho màu tên ở bảng chi tiết.

### Phẩm chất của món

Đọc lại tĩnh ngày 30/11 (JNI trace từng hàm, `scratchpad/q-out/*.trace`), vì người dùng thấy ô đồ Sử Thi trên máy khác ô thường. **Kết luận: phẩm chất không đổi gì trên ô vật phẩm** (nền, khung, viền, quầng, dấu góc, hình icon) ở túi, ô trang bị, bảng chi tiết, quà thư, Chợ trời, và không đổi hiệu ứng vũ khí trên người. Nó chỉ đổi màu chữ tên và dòng "Phẩm chất: X" ở hai bảng chi tiết. Ô trông khác nhau là do viền động theo cấp cường hoá (`plus`) và do nền vẽ sẵn trong icon theo loại món.

| Chỗ | Đọc gì | Nguồn |
|---|---|---|
| Phẩm chất nằm ở đâu | `sqf.E` (byte, mặc định −1 trong jadx). Bộ đọc `sqf.a(sqm, sqf)` (`a2` 0x1e8ab28): nếu `sqn.a().c()` thì đọc 1 byte, qua `sqm.a(I)B` rồi ghi `E`. Món Chợ trời: `sqq.y` (mặc định −1) | trace `sqf_a2` [Đo code] |
| `sqm.a(I)B` (0x1edaa1c) | trả v khi 0 ≤ v ≤ 3 (so sánh không dấu `cmp w19, 3; b.ls`), còn lại −1 | asm [Đo code] |
| `sqm.b(I)Z` (0x1edb040) | loại < 4 hoặc loại 8, 9 (`and w8, w20, ~1; cmp w8, 8`) | asm [Đo code] |
| `sqm.a(sqr, q)` (0x1edab68) | `sqm.b(sqr.d)` **và** q ≤ 3 không dấu (`cmp w20, 3; b.hi`): chỉ nón, áo, vũ khí, nhẫn, giày, dây chuyền có phẩm chất 0…3. Cánh (4), thú cưng (5), danh hiệu (7) và mọi món khác thì không | asm [Đo code] |
| `sqm.b(sqr, q)` (0x1edb544) | `sqm.a(sqr, q)` đúng thì `h[q]`, không thì `sqb.p` 0b1b59 | trace + asm [Đo code] |
| Ai đọc phẩm chất | chỉ: bảng chi tiết `com.g.a.sqe.a4` (0x26dad9c màu tên, 0x26de2d0 `sqm.a` cho dòng "Phẩm chất"), `sqe.a5` (dòng "Phẩm chất: " + `sqm.c(q)` màu `sqm.b`), `sqe.a7` (chiều cao), bảng chi tiết món Chợ trời `com.g.a.sqb.a1/a6/a12` (`sqq.y`), bảng J2ME `com.mh.s.sqh.b` (0x1eaeb3c). Đây là mọi hàm nạp chữ ký `(Lcom/mh/s/sqr;I)Lcom/badlogic/gdx/graphics/Color;` / `(Lcom/mh/s/sqr;I)Z` (`strref.py str`) | [Đo code] |
| Ô vật phẩm `com.mh.s.sqf.a11` (0x1e94760) | chỉ đọc `p`, `sqr.e` (icon), `q` (cường hoá), `o` (uuid), `r`, `t`, `sqr.l`, `s`, `sqr.b()`, `G`. Không đọc `E`, không gọi `sqm` | trace `sqf_a11` (37 lệnh JNI, không lệnh nào chưa giải) [Đo code] |
| Ô Chợ trời `com.mh.s.sqq.a4` (0x1ee2f54) | `h.e` (icon), `x` (cường hoá), `t` (uuid), `g`, `f`; không đọc `y` | trace `sqq_a4` [Đo code] |
| Icon `com.mh.q.sqg` | `a2(Batch, icon, x, y, neo)` → `b4(icon)` lấy `q.sqf` từ bảng đệm → `q.sqf.a5` vẽ texture cỡ ảnh / `d`. Tên file chỉ là `"i" + icon + ".dat"` (`sqg.e10`); không có số nào khác ghép vào | trace `sqg_*`, `qsqf_a5` [Đo code] |
| Lưới túi `sqck.a11`, ô trang bị `sqp.draw`/`a17`, quà thư `sqdc.draw`, `com.g.a.sqd.a1` | không đọc `E`, không gọi `sqm` | trace [Đo code] |
| Hàng Chợ trời `com.g.a.sqi.a3` (0x2712360) | `slot_empty` (`sqk.aM`) rồi `sqq.a`; tên = `sqr.b`, thêm `" +" + x` khi x ≥ 1 (`cmp w8, 1; b.lt` 0x27147ac), màu `sqb.p` **0b1b59 cho mọi món**; không đọc `y` | trace `sqi_a3` [Đo code; khớp walkall 30/11] |
| Hiệu ứng vũ khí `com.mh.af.sqi.a1` (0x235f1b0), `a6` | đọc `sqcc.J`, `U`, `aq`, `sqf.p`, `sqr.d`, `sqr.b`, `sqf.q`; không đọc `E` | trace `afsqi_*` [Đo code] |

**Icon theo phẩm chất: không có.** Icon là `sqr.e` của mẫu món (bảng it1), phẩm chất là của từng món (`sqf.E`), nên một mẫu chỉ có một ảnh. Nền ảnh (lấy trung bình vùng 8…16 px của 682 ảnh `GameAssets/items/i*.png`, nhóm theo `data/items.json`, bỏ "Ngừng dùng"):

| Loại món (giới tính) | Nền icon |
|---|---|
| Nón, áo, giày nam (giới tính 0) | xanh lá (16, 15, 15 món) |
| Nón, áo, giày nữ (giới tính 1) | hồng tím (14 + 1 be, 15, 15) |
| Vũ khí (33) | be |
| Nhẫn (20), dây chuyền (16), danh hiệu (44) | hồng tím |
| Cánh, đá, bình, búa, trứng, phần lớn nguyên liệu | xanh xám |

Ví dụ: Giày Quỷ (i286, nam) xanh lá, Giày Âu Cơ (i287, nữ) hồng tím, cả hai cấp 51. Vậy "nền xanh/tím" là theo giới tính và loại, không theo phẩm chất. [Đo file]

### Viền động theo cấp cường hoá

**Có.** Mọi ô có `field0` từ 1 đến 16 đều có viền động, ở mọi chỗ dùng `sqf.a` (túi, trang bị, bảng chi tiết, quà thư). Viền không phụ thuộc phẩm chất hay bộ đồ.

`sqf.a` gọi `sqd.a13(Batch, x, y, cấp, pha)` (0x1d41c48): bậc = `sqd.a1(cấp)` = `sqe.d[cấp]`, bằng 0 (không vẽ) khi cấp < 1 hay cấp ≥ 17; số sao chổi = `sqe.e[cấp]`; rồi `sqd.a15(Batch, x, y, bậc, số, pha)` (0x1d42810, chỉ chạy khi bậc 1…5 và số 1…4).

| Bảng (`com.mh.q.sqe`, clinit 0x1d4c700) | Giá trị | Nguồn |
|---|---|---|
| `d` bậc theo cấp 0…16 | 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5 | [Đo code] |
| `e` số sao chổi theo cấp 0…16 | 0, 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4, 3, 4, 3, 4 | [Đo code] |
| `f` quầng theo bậc 1…5 | `slotfx_glow_t1` … `slotfx_glow_t5` → `sqh.ag[bậc]`. Chuỗi bậc 5 (pool 0x3a37f17) nạp trong bảng chuỗi của `sqe` (`register_methods` 0x1d554e0), ngay sau `t4` | [Đo code] |
| `g` khung theo bậc 1…5 | `slotfx_frame_t1` … `slotfx_frame_t5` → `sqh.ah[bậc]` | [Đo code] |
| màu khung (ảnh) | bậc 1 xanh lá, 2 xanh dương, 3 tím, 4 cam, 5 đỏ (màu nằm trong ảnh) | ảnh `GameAssets/unclassified/slotfx_*` |
| `j` màu sao chổi (r, g, b, a) bậc 1…5 | (0,8863; 1; 0,8078; 0,85), (0,8078; 0,949; 1; 0,9), (0,9882; 0,8549; 1; 1), (1; 0,9647; 0,7843; 1), (1; 0,9333; 0,7608; 1) | clinit; Frida bậc 2 = (0,8078; 0,949; 1; 0,9) [Đo code + Frida] |
| `k` màu tia lấp lánh bậc 1…5 | (0,9412; 1; 0,902; 1), (0,902; 0,9725; 1; 1), (0,9961; 0,9255; 1; 1), (1; 0,9804; 0,8941; 1), (1; 0,9647; 0,8784; 1) | clinit; Frida bậc 2 [Đo code + Frida] |
| `l` nhịp quầng theo bậc 0…5 | F, F, F, F, T, T (chỉ bậc 4, 5) | [Đo code] |
| `m[48]` độ đục quầng | 0,85 0,8696 0,8888 0,9074 0,925 0,9413 0,9561 0,969 0,9799 0,9886 0,9949 0,9987 1 0,9987 0,9949 0,9886 0,9799 0,969 0,9561 0,9413 0,925 0,9074 0,8888 0,8696 0,85 0,8304 0,8112 0,7926 0,775 0,7587 0,7439 0,731 0,7201 0,7114 0,7051 0,7013 0,7 0,7013 0,7051 0,7114 0,7201 0,731 0,7439 0,7587 0,775 0,7926 0,8112 0,8304 | [Đo code] |
| `n[48]` độ đục tia | 1 0,9915 0,9665 0,9268 0,875 0,8147 0,75 0,6853 0,625 0,5732 0,5335 0,5085 0,5, rồi đối xứng lên 1 ở bước 24, lặp lại một lần nữa (chu kỳ 24) | [Đo code; Frida 0,6853 / 0,5732 / 0,625 / 0,8147] |
| `o[48]` x tia (tỉ lệ cạnh) | 0,1574 0,2245 0,2916 0,3587 0,4258 0,4929 0,56 0,6271 0,6942 0,7613 0,8284 0,8914, 0,919 × 11, 0,9014 0,8426 0,7755 0,7084 0,6413 0,5742 0,5071 0,44 0,3729 0,3058 0,2387 0,1716 0,1086, 0,081 × 11, 0,0986 | [Đo code] |
| `p[48]` y tia | 0,081 × 11, 0,0986, 0,1574 … 0,8284 (bước 0,0671), 0,8914, 0,919 × 11, 0,9014 0,8426 … 0,1716 0,1086 | [Đo code] |

Cách vẽ (`sqd.a15` 0x1d42810). S = `sqj.d` của TierImage quầng = **54** [Frida]. Vùng vẽ (gx, gy) = (x + (48 − S)/2, y + (48 − S)/2) = (x − 3, y − 3); `sqd.a10` 0x1d41594 = x + (48 − w) × 0,5 [Đo code]:

1. **Bước.** t = `?.b(sqfr.c + pha, 48)` (`sqd.a3` 0x1d4033c gọi một hàm tĩnh `b(JJ)J`, tên lớp bị giấu; `sqfr.c` là số dương nên ra như mod 48). `sqfr.c` tăng mỗi tick 40 ms (Frida 30/11, `character-sprites.md`), nên 25 bước/giây, một vòng 1,92 giây. Bản ghi Frida 30/11 thấy `sqfr.c` tăng 2 mỗi khung (189817, 189819 …) khi đang hook.
2. **Pha.** `sqd.a8(uuid, món)` 0x1d40d20: uuid null hay rỗng (`isEmpty`) thì h = `System.identityHashCode(món)` (chuỗi pool `identityHashCode` / `(Ljava/lang/Object;)I` tra lúc chạy ở 0x1d41388); không thì h = `uuid.hashCode()`. Rồi `sqd.e(h)` 0x1d41500 = (h & 0x7fffffff) mod 48. Frida: sáu món đang mặc có pha 30, 8, 15, 4, 16, 38. [Đo code + Frida]
3. **Quầng.** Lưu màu Batch vào `sqd.e` (`e.set(getColor())`); `setColor(r, g, b, a × nhịp)`, nhịp = `sqd.a7(bậc, t)` = `l[bậc]` ? `m[t]` : 1 (nhịp dùng t chung, không dùng bước riêng của sao chổi); `draw(Texture glow_t<bậc>, gx, gy, 54, 54)`, cả ảnh. Frida bậc 2: màu (1, 1, 1, 1). [Đo code + Frida]
4. **Khung.** `setColor(sqd.e)` (trả màu Batch); `draw(Texture frame_t<bậc>, gx, gy, 54, 54)`. [Đo code + Frida]
5. **Sao chổi**, một vòng riêng cho i = 0 … số − 1: bước riêng s = (t + i × 48 / số) mod 48 (`sqd.a4`). `setColor(r × j0, g × j1, b × j2, a × j3)` (màu Batch nhân `j[bậc]`). Vùng ảnh = `sqd.d.a(s mod 12)` (`sqd.c5` 0x1d406c8; `sqd.d` là `sqm` dựng từ `sqh.ai`). `draw(vùng, gx, gy, 27, 27, 54, 54, 1, 1, góc)`: gốc quay (27, 27) là tâm ô, tỉ lệ 1, góc = (s / 12, chia nguyên) × −90 (`sqd.d6` 0x1d40760, hằng 0xc2b40000). libGDX quay ngược chiều kim đồng hồ khi góc dương, y lên, nên mỗi 12 bước sao chổi sang cạnh kế theo **chiều kim đồng hồ** (trên → phải → dưới → trái). [Đo code + Frida]
6. **Cắt dải `slotfx_comet`** (`sqm.a3` 0x1e36ea8, chạy lần đầu): w = `getWidth()` của texture, số khung = `sqh.c(w, h)`; khung i = `new TextureRegion(tex, 0, i × w, w, w)` (vòng lặp 0x1e37ff0…0x1e38efc, y += w), tức **khung 0 ở trên cùng, đi xuống** (toạ độ texture libGDX tính từ đỉnh). `sqm` còn giữ một bộ lật ngang (`d[]`, `flip`) nhưng `sqd` chỉ gọi `a(int)` lấy bộ thường. Trong ảnh, đầu sao chổi chạy dọc cạnh trên từ góc trái (khung 0) sang góc phải (khung 11). [Đo code]
7. **Tia lấp lánh**, vòng thứ hai cho i = 0 … số − 1, cùng bước s: `setColor(r × k0, g × k1, b × k2, a × k3 × n[s])`; `draw(Texture slotfx_glint, gx + o[s] × 54 − g/2, gy + (1 − p[s]) × 54 − g/2, g, g)`, g = (float) `sqj.d` của TierImage glint (0x1d472d8) = **12** [Frida]. Tia chạy theo đầu sao chổi: s 0…11 cạnh trên trái → phải, 12…23 cạnh phải xuống, … [Đo code + Frida]
8. `setPackedColor(màu cũ)`.

**Thứ tự** (bản ghi Frida 30/11): quầng, khung, mọi sao chổi, rồi mọi tia; không xen kẽ. Cả viền vẽ **trên icon** và **dưới** tim vỡ, ổ khoá, "+N", số lượng (thứ tự trong `sqf.a11`, bảng trên).

**Hoà màu:** thường (`GL_SRC_ALPHA`, `GL_ONE_MINUS_SRC_ALPHA`), shader mặc định. `sqd.a13`, `sqd.a15`, `sqf.a11` không gọi `setBlendFunction` hay `setShader` (danh sách JNI đầy đủ). Trong cả thư viện chỉ có hai hàm gọi `setBlendFunction`: `com.mh.sqmw.a(Batch, ShapeRenderer)` 0x13c5d90, hàm này đặt lại Batch về `setColor(1,1,1,1)`, `setShader(null)`, `setBlendFunction(0x302, 0x303)`, và `com.mh.af.sqg` (không nằm trên đường vẽ ô). `SpriteBatch` của APK mặc định đúng cặp đó (jadx). Không có lớp cộng sáng (additive). Unity UI mặc định cũng hoà SrcAlpha/OneMinusSrcAlpha, dự án ở Gamma, nên không cần material riêng. [Đo code]

**Cỡ:** S và g là `sqj.d` của TierImage, `sqj.e2` 0x1e060dc chọn `sqh.a(cờ, sqc.b, số tính từ ảnh)` (`sqh.a(Z,I,I)` = cờ ? i2 : i3, 0x1d643c4). `sqc` gốc: `slotfx_comet` 36 × 432, `slotfx_glint` 8 × 8 (`images.js`), vẽ 54 và 12. Ảnh `GameAssets/unclassified/slotfx_*` là bản 108 px (glint 24 px), gấp 2 cỡ vẽ, dải sao chổi 108 × 1296 = 12 khung 108.

**Bậc 1…5, cấp 1…16:** cùng một đường vẽ. Bậc chỉ đổi ảnh quầng/khung, màu `j`, `k`, nhịp quầng (`l`: chỉ bậc 4, 5). Cấp chỉ đổi số sao chổi (`e`). Cấp 13…16 không có gì thêm: `sqd.a15` chỉ có bốn loại `draw` nói trên (danh sách JNI đầy đủ), `sqd.a13` không vẽ gì. Không có gì chạy theo thời gian ngoài vòng 48 bước. Cấp 0 hay ≥ 17 không vẽ.

**Đối chiếu lại bản ghi Frida 30/11** (`probe1.json`, 24 lần vẽ ô, 48 sao chổi, bậc 2): góc quay, chỗ sao chổi (gx, gy, 27, 27, 54, 54, 1, 1), chỗ và cỡ tia (12), quầng/khung (gx, gy, 54, 54) khớp công thức trên 48/48; độ đục tia khớp 46/48 (hai lệnh `setColor` bị rơi do giới hạn bộ đệm của probe). Test `Comets_and_glints_match_the_live_draw_calls_of_30_11` giữ 12 bản ghi.

**Nơi vẽ viền** (người gọi `sqd`) [Đo code, `strref.py`]:
- `com.mh.s.sqf.a(Batch, x, y)`: túi (`sqck`), ô trang bị (`sqp`), bảng chi tiết, quà thư (thư đã nhận vẽ với màu Batch RGB × 0,45, alpha giữ nguyên, nên viền cũng tối theo).
- `com.mh.s.sqq.a(Batch, I, I)` 0x1ee2f54: ô món trong **Chợ trời** (`com.g.e.sqdi`). Vẽ icon (`sqg.a`), rồi `sqd.a13(x, y, sqq.x, sqd.a8(sqq.t, sqq))`, rồi "+" + `sqq.x` màu GOLD.
- `sqd.a(Batch, x, y, cấp, tỉ lệ, alpha)` (`a16` 0x1d48b28), giả lập 03/12 (`scratchpad/emu/mk_a16.py`): cấp → bậc qua `sqd.a(I)` (bảng `sqe.d`); bậc 0 hay alpha ≤ 0 thì thoát; S = 54 × tỉ lệ; `setColor(r, g, b, a × min(1, alpha))` (màu Batch), vẽ `glow_t<bậc>` (`sqh.ag[bậc − 1]`) rồi `frame_t<bậc>` (`sqh.ah[bậc − 1]`) ở (x + (48 − S)/2, y + (48 − S)/2) cỡ S × S, cả hai cùng một màu, không nhịp `m[]`, không sao chổi/tia; `setPackedColor` trả màu. Ví dụ cấp 5, tỉ lệ 1,25, alpha 0,5 → (x − 9,75; y − 9,75) 67,5 × 67,5, alpha 0,5.
  Người gọi: `com.g.h.sqbn.a(Batch, x, y)` (0x314329c) và `sqbo.a` của tab Nâng cấp `com.g.h.sqbm`: khi `sqbl.a()` thì gọi `a16(Batch, x, y, sqbl.b(), sqbl.d(), sqbl.e())` **`sqbl.f()` lần** (giả lập `mk_sqbn.py`: f = 2 → hai lần). `com.g.h.sqbl` (giả lập `mk_sqbl.py`, hằng Java `b` 0,48, `c` 1,25, `d` 1,4): `a(từ, tới)` bật khi bậc của `tới` > 0 (cả khi `tới` ≤ `từ`), ghi `e` = tới, `f` = (bậc đổi); `act(dt)` cộng thời gian; `c()` = min(1, t / 0,48); `d()` = 1 + (bậc đổi ? 0,4 : 0,25) · c; `e()` = 1 − c; `f()` = bậc đổi ? 2 : 1; `a()` đúng khi t < 0,48. Remake `SmithFlashFx` (`HudSmithSpec.Flash`) khớp từng số: ✅.
- `sqd.a(sql, I, I, I, I)` (`a14` 0x1d42248, bản J2ME): gọi lại `a13`; chưa tra ai gọi.

<a id="viền-17-20-của-bản-làm-lại"></a>

#### Viền +17…+20 của bản làm lại

Game gốc không vẽ viền từ +17 (bậc 0). Bản làm lại có trang bị cấp 151 tới +20 nên tự thêm bốn viền, cùng kiểu với [hiệu ứng vũ khí +17…+20](character-sprites.md#vũ-khí-17-20):

| Cấp | Viền |
|---|---|
| +17 | viền đỏ cam, lửa quanh ô (cao ở cạnh trên), lửa thấp ở đáy trong ô, 3 vệt sáng nhỏ |
| +18 | như +17, lửa cao hơn, bốn góc bọc vàng, một vệt sáng lớn có ngôi sao chạy quanh |
| +19 | viền vàng kim, lửa vàng, vài tia sét tím trên viền |
| +20 | viền vàng kim, quầng tím, sét tím dày, bốn viên ngọc tím ở góc, hai vệt sáng chạy ngược chiều |

- **Ảnh:** mỗi cấp một tấm 8 × 6 khung 144 px trong `Resources/SlotBlaze/<cấp>.png`, dựng bằng `design/slot-fx/bake.py`. Một khung là cả viền (không ghép lớp), đúng nhịp 48 bước của viền gốc. Tấm nằm trong bản cài, chỉ nạp khi có ô dùng tới (`SlotBlazeArt`).
- **Cỡ:** vẽ 72 × 72 quanh ô 48 (tràn 12 mỗi bên cho lửa và sét, mờ hẳn ở mép), không nhận chạm. Các ô cách nhau 2 nên lửa và sét lấn nhẹ sang ô bên. Khung cuộn của lưới ô (túi, kho, Pháp sư, gửi thư, bán chợ) nới vùng cắt 10 mỗi bên (`HudChrome.SlotScroll`) để hàng ngoài cùng không bị xén.
- **Chữ "+N"** (`HudChrome.PlusCorner`, `Palette.Plus`): +17, +18 vàng → cam viền nâu đỏ; +19, +20 trắng → vàng viền tím (`TextStyle.Graded`).
- **Chớp lên cấp** ở Pháp sư (`SmithFlashFx`): dùng khung đầu của cấp mới; từ +17 mỗi cấp một viền nên lần nào cũng chớp mạnh (`SlotFx.ChangesLook`).
- Thiếu tấm ảnh thì lùi về viền +16.

#### Dấu chọn ô (`com.g.t.sqbv`, đọc tĩnh một phần)

`sqck.a12` gọi `sqbv.draw(Batch, x, y, 48, 48, alpha, kẹp trái, kẹp dưới, kẹp phải, kẹp trên)`, khung kẹp là hộp của widget lưới (`getX`, `getY`, `getX + getWidth`, `getY + getHeight`). Trong `draw` (0x37577c0) [Đo code]:
- lệch = `sqbz.a(−3)` = `sqbz.a(sqfr.c, −3)` (0x375a5b8): **−3 khi (sqfr.c / 5) lẻ, 0 khi chẵn**, tức 4 góc nhảy ra 3 rồi về chỗ cũ, đổi mỗi 5 tick (200 ms).
- trái = max((int) x + lệch, ceil(kẹp trái)) (`sqbv.a1`); phải = min((int)(x + w) − (12 + lệch), floor(kẹp phải) − 12) (`sqbv.a2`); dưới, trên tính như vậy theo y, h.
- `setColor(1, 1, 1, alpha)`; bốn lần `sql.b(Batch, tex slot-focus, srcX, srcY, 10, 10, 0, X, Y, 12, 12, 0)`: góc trên-trái nguồn (0, 0) ở (trái, trên), góc trên-phải nguồn (A − 10, 0) ở (phải, trên), dưới-trái (0, B − 10) ở (trái, dưới), dưới-phải (A − 10, B − 10) ở (phải, dưới); `setPackedColor`.
- Số nguồn ảnh đã giải bằng giả lập (`captures/evidence-fix789b/side/bv48.py`, `bv48.out`): góc 24 × 24 px của tệp `slot-focus` 56 px (= 12 đơn vị của `sqh.bk` 28), vẽ 12 × 12; alpha là `parentAlpha` (1). Remake dựng từ 03/12 cho túi và ô trang bị của Bản thân (mục dưới).
- **Túi Bản thân** (`sqck.a12` 0x3787bcc → `sqbv.draw` có kẹp theo hộp widget `sqck`): `sqck.j` đặt khi chạm ô (`sqck.b(int)` 0x378a31c, rồi `sqt.a(II)` = `sqca.a`), xoá bằng `sqck.b()` (0x3788b5c). **Ô trang bị** (`sqp.draw` 0x3099644 → `sqbv.a(Batch, x, y, 48, 48, parentAlpha)`, không kẹp) trên ô `sqp.c` (đặt `c(int)`/`d(int)`, xoá `c()` 0x30a0e58). `sqca.c(s, q)` (0x2a1a088) chỉ giữ một dấu: chọn túi thì xoá dấu trang bị (`sqp.c()` 0x2a1b66c), chọn trang bị thì xoá dấu túi (`sqck.b()` 0x2a1b824); `sqca.u()` xoá cả hai; `sqca.show` và `sqca.b()` (vẽ lại túi) xoá dấu túi. Remake: `SelfWindow._bagFocus` / `_equipFocus` (`SkillFocus`, `Corners(box, kẹp, lệch, 12·K)` theo công thức trên, kẹp túi = hộp nội dung lưới), mở lại cửa sổ thì không còn dấu.
- Còn mở: ai gọi `sqca.u()` (đóng bảng chi tiết có xoá dấu không), chạm ô trống có đặt dấu không (remake chỉ đặt dấu khi chạm ô có đồ), công thức `sqck.getPrefHeight` (chiều cao widget, chỉ đổi kẹp ở hàng cuối).
- Tab Kỹ năng (01/12, [checklist 09](checklist/09-skill-tab-layout.md#sửa-bước-4)): `sqfb.b` → `sqbv.a(Batch, x, y, 42, 42, 1)`, không kẹp. Remake `SelfWindow.SkillFocus`: ảnh `slot-focus` của `BattleArt` là bản 56 px của `sqh.bk` 28 × 28, nên 10 đơn vị nguồn = 20 px. `BagDialog.FocusCorners` (túi đồ trong trận): `sqco.draw` 0x37a3274 cũng gọi `sqbv.a(Batch, x, y, 48, …)` (trace `captures/evidence-fix789b/side/sqco_draw.trace` dòng 61; giả lập `bv48.out`: góc 24 × 24 px của tệp 56, vẽ 12 × 12), nên từ sửa vòng 2 cũng cắt `12 · 56 / 28` = 24 px (`BattleUiSpec.Bag.FocusSrc` 12, `FocusImage` 28).

### Khác với remake (ảnh UiMock 30/11)

| Chỗ | Remake | Game | Sửa ở |
|---|---|---|---|
| Ô mở trống trong túi | `HudCommonSpec.RowCard` (thẻ trắng bo góc) | `ui/slot_empty` 48 | `SelfWindow.BagPage` |
| Dưới icon trong túi và ô đang mặc | thẻ trắng (túi) / ảnh chờ (trang bị) | `slot_empty` 48 | `BagPage`, `EquipSlot`, `MockEquipment` |
| Ô trang bị đang có đồ | vẽ ảnh chờ rồi đè icon | không vẽ ảnh chờ; `slot_empty` + ô vật phẩm | `EquipSlot` / `MockEquipment` |
| Cỡ, bước | túi ô 46 bước 49,4 từ (314,4; 91,3); trang bị ô 47 bước 49,5, x 29 / 209, đỉnh 70 | ô 48 bước 50, túi từ (315,1; 93,6), trang bị x 31 / 213, đỉnh 72,9; cả cửa sổ thu 1068/1079 (nhân 0,9898 nếu giữ khung đã thu: ô 47,5, bước 49,49, túi (311,9; 92,6), trang bị 30,7 / 210,8, đỉnh 72,2) | `Specs/HudSelfSpec.cs` (`Bag`, `Equip`) |
| Số hàng túi | luôn 5 × 10 | n / 10 + 1 hàng, ô ≥ n khoá, thừa thì cuộn | `BagPage`, `HudSelfSpec.Bag.Rows` |
| Ổ khoá | `LockRect` (3, 1, 10, 12) | (3, 3, 10, 12): cách mép trên 3 | `Specs/HudItemInfoSpec.cs` `Slot.LockRect` |
| Chữ góc | "+N" chỉ cho trang bị; số lượng chỉ khi không có "+N"; số có dấu chấm (`Dots`); cách đáy 1 | "+N" khi `plus` ≥ 1 với mọi món; số lượng khi `stack` > 1 và số > 0, hai thứ độc lập; cách phải 3, cách đáy 3, hộp 17 | `HudWindows.ItemSlot`, `HudListSpec.ItemCell.QuantityInsetY` |
| Viền động | đã có (`ItemSlotFx`, `SlotFx`, `SlotFxSpec`) | quầng + khung + sao chổi + tia theo bậc của `plus` (bảng trên) | khớp; so ảnh máy +6 ngày 30/11 |
| Pha khi uuid rỗng | băm chuỗi mã món (đoán) | `System.identityHashCode(món)` | `SlotFx.Phase(uid, món)` dùng `RuntimeHelpers.GetHashCode` (đã sửa 30/11) |
| Chợ trời | ô món không có viền, không "+N" | viền + "+N" GOLD (`sqq.a`) | `MarketItem.Plus`, `ItemCell(..., plus, phase)` (đã sửa 30/11) |
| Cửa sổ nâng cấp (`sqbm`, `sqd.a16`) | `SmithFlashFx` ở tab Nâng cấp của Lò rèn | quầng + khung có tỉ lệ, alpha, `sqbl.f()` lớp | khớp (giả lập 03/12, mục `sqd.a16` trên) |
| Dấu chọn ô (`sqbv`) | túi, ô trang bị (Bản thân), tab Kỹ năng, túi trong trận, Cửa hàng, Lật hình | 4 góc `slot-focus` nhảy ±3 mỗi 200 ms | đã dựng 03/12 cho túi và ô trang bị (`SelfWindow`) |
| Tim vỡ | không có | `broken_heart` 14 × 12 góc trên-phải cách 3 khi `durability` = 0 và độ bền tối đa > 0 | `HudWindows.ItemSlot` |
| Nền ô theo phẩm chất | không vẽ | không vẽ (nền nằm trong icon, theo loại món) | không sửa |
| Dòng "Phẩm chất" và màu tên | hiện cho mọi món đặt được vào ô trang bị (cả cánh, thú cưng, danh hiệu); phẩm chất ngoài 0…3 vẫn ghi "Thường" | chỉ loại 0, 1, 2, 3, 8, 9 **và** phẩm chất 0…3 (`sqm.a`); không thì không có dòng, tên màu 0b1b59 | `ItemSlotRules.HasQuality`, `ItemSpec.Quality`, `ItemInfoWindow` (đã sửa 30/11) |
| Phẩm chất mặc định | 0 (Thường) | −1 (`sqf.E`, `sqq.y`) | `ItemStack.Quality`, `MarketItem.Quality` = `Quality.None` (đã sửa 30/11; enum `Games.Core.Common.Quality` từ 04/12) |
| Tên món ở hàng Chợ trời | không có " +N" | `sqr.b + " +" + x` khi x ≥ 1 | `ItemSlotRules.Title` trong `MarketWindow` (đã sửa 30/11) |
| Ô món ở hàng Chợ trời | thẻ trắng `RowCard`, icon thu 0,8 | `slot_empty` rồi icon cả ô (cùng `sqg.a` như túi) | `HudWindows.ItemCell` (đã sửa 30/11) |
| Bảng chi tiết món Chợ trời (`com.g.a.sqb`, tên màu theo `sqq.y`) | dùng chung bảng túi `ItemInfo` (ô giữa, tên dưới ô, có dòng bộ đồ, không có ô giá/thời gian/người bán) | ô trái, tên bên phải, khung `row_card` Giá bán / Thời gian còn / Người bán, không có dòng bộ đồ | đã sửa 03/12: `MarketInfo`, mục [Bảng chi tiết món Chợ trời](#bảng-chi-tiết-món-chợ-trời-comgasqb) |
| Thứ tự 10 ô | `Left` {0, 1, 8, 2, 3}, `Right` {4, 5, 9, 6, 7} (chỉ số ảnh chờ) | khớp `sqp.h` | không sửa |

### Còn mở (ô vật phẩm)

- **Phẩm chất, đọc tĩnh 30/11, chưa đọc sống**: không dùng máy. Cờ `sqn.a().c()` (khi nào bản ghi món có byte phẩm chất) chưa tra; remake nhận phẩm chất từ dữ liệu giả. Chưa có ảnh máy của cùng một món ở hai phẩm chất để so.
- **Ô Chợ trời `sqq.a4`**: một `setColor(r, g, b, a)` trước icon theo `sqq.b(sqq)` và một lần vẽ `sqc` có `RED` ở cuối hàm chưa đọc nghĩa (không liên quan phẩm chất). Remake vẽ số lượng như túi.
- **Đọc sống lần hai chưa làm** (30/11: game đang ở màn đánh với hộp "Mất kết nối với máy chủ!", rồi lead dừng mọi việc trên máy). Đã viết sẵn `captures/items-2026-11-30/fxprobe.js` + `fxdrive.py` (CModule, không Java): ghi `sqd.a3/a13/a15/a16`, các lệnh JNI vẽ từ `sqd`, `sqf.a11`, `sqbv.draw`, `sql.b`, và các lệnh GL ngay sau đó (`glBlendFuncSeparate`, `glUseProgram`, `glBindTexture`, `glDrawElements`, 1024 byte đầu của `glBufferData`: đỉnh, màu, UV của từng hình). Lần chạy đó sẽ xác nhận sống: hoà màu, UV khung sao chổi, và số của dấu chọn ô. Chưa quay `screenrecord`.
- **Bậc 1, 3, 4, 5 chưa thấy sống**: máy chỉ có đồ +6 (bậc 2). Các bậc khác theo bảng `sqe` đọc tĩnh.
- ~~**Dấu chọn ô** (`sqbv`): xem mục trên (A, B, `sql.b`, alpha).~~ Đã giải và dựng 03/12; phần còn mở ở mục Dấu chọn ô.
- ~~**`sqd.a16`**: thứ tự tham số và hàm kẹp alpha; chỗ vẽ.~~ Giải 03/12: hàm 2 tham số là `Math.min(1, alpha)`; xem mục `sqd.a16` trên.
- **`sqd.a14`** (bản `sql`): chưa tra ai gọi.
- **Lớp của hàm mod trong `sqd.a3`** (`b(JJ)J`, tên lớp bị giấu).
- **Hệ số d của icon** (`com.mh.q.sqf.d`, cỡ vẽ = cỡ ảnh / d): chưa đọc sống. Ảnh máy cho icon phủ kín ô 48 (ảnh 96 px).
- **Định dạng số lượng ≥ 1000**: `sqw.b` gọi một hàm tĩnh chưa tra tên (cclasses 16, cmethods 32 của `sqw`); máy chỉ có số ≤ 999. Remake đang viết dấu chấm.
- **Tên trường của bản ghi**: `sqf.q` = cường hoá đã chắc (Frida: sáu món +6 đều cho cấp 6, khớp `character-sprites.md`). `sqf.r` (độ bền), `sqf.s` (số lượng), `sqf.t` (cờ khoá: lock khi false), `sqr.k` (xếp chồng), `sqr.l` (độ bền tối đa) theo thứ tự bản ghi `s2c/9`; hàm đọc bản ghi chưa tìm ra để đối chiếu (`sqf.a(sqm, sqa)` 0x1e89ce0 chỉ đọc 4 byte + short).

## Cộng điểm tiềm năng (`com.g.e.sqa`)

Nút "+" của 4 điểm tiềm năng (`sqay.clicked` 0x36d611c → `com.g.e.sqcf.a(I)` → `com.g.e.sqa.a(Stage, chỉ số)` 0x282b700). Đọc 01/12 bằng
`jni/trace.sh` và giả lập (kịch bản `scratchpad/fix06/sqf_draw.py`, `sqa_more.py`, `sqax_c.py`) [Đo code]:

- **Khung:** giống bảng "Chi tiết vật phẩm" (`sqcl`): nền `draw-bg-5`, góc `sqas` 36, rộng 360 (điện thoại: `min(360, 0,82 × W)`), vùng cuộn
  `inventory-detail` cao `sqf.getPrefHeight() + 48`, hàng nút `com.g.h.sqn` cao 42 cách trên 6, nút đóng 36. Tấm tiêu đề `sqiu`
  ("Cộng điểm: " + tên) nằm trong một Table không gắn vào cây nên không hiện (cả ở `sqcl`).
- **Nội dung `com.g.e.sqf.draw`** (0x2822338), phông `sqey.I` (regular16, `b()` = 20), mỗi dòng cách `b() + 6` = 26 từ đỉnh, x = mép trái:
  "Điểm tiềm năng: " + `sqcc.Q` màu `sqb.p`; "Chỉ số: " + tên, **đỏ** khi là chỉ số chính, không thì đen; "Hiện tại: " + `sqcc.i/j/k/l`
  (`sqa.d(I)`) đen; mô tả `sqa.e(I)` màu BLUE, xuống dòng theo rộng widget. Cao nội dung `sqf.a()` = 5 × `b()` + 18 = 118.
- **Mô tả theo hệ** (`sqa.e(I)` 0x2834dc8 đọc `sqcc.h`): Hỏa (1) và Lôi (2): "Cường lực = Tấn công", "Không cần tăng nội lực";
  Thủy (4): "Không cần tăng cường lực", "Nội lực = Tấn công"; Thân pháp: Lôi "Thân pháp = Tấn công, phòng thủ, chính xác, né tránh, chí
  mạng", Hỏa/Thủy "Thân pháp = Phòng thủ, chính xác, né tránh, chí mạng"; mọi hệ "Thể lực = HP"; hệ khác: chuỗi rỗng.
- **Chỉ số chính:** `sqax.a(h)` (0x36d83e4) = `c[h / 2]`, `c` = {0, 2, 1, 0}, h < 0 → −1; `sqcc.h` là mã hệ 1/2/4. Hỏa → Cường Lực, Lôi →
  Thân Pháp (khớp ảnh máy), Thủy → Nội Lực. Cùng luật cho tên chỉ số ở tab Chỉ số Bản thân (`sqax.draw` 0x36defdc).
- **Nút** (`com.g.h.sqd`): "Cộng +1" (`sqa.h()` 0x2831c14: `sqcc.Q` < 1 → toast "Hết điểm tiềm năng!", không thì `sqnh.d(chỉ số, 1)`);
  "Cộng nhiều" (`sqa.i()` 0x2832640: như trên, rồi mở hộp nhập `com.g.e.sqbq` với nhãn "Cộng " + tên, OK chạy `com.g.e.sqe`).
- **Cộng nhiều, kiểm tra số** (`com.g.e.sqe.run` 0x281f360, trace 01/12): chuỗi rỗng → toast "Số lượng không chính xác!" (0x281fab0);
  `n = Integer.parseInt(chuỗi)` (0x281fcd8), `n < 1` hoặc `n > sqcc.Q` → cùng toast (0x28202b0); đúng thì `sqnh.d(chỉ số, n)`. Chữ không phải số: `parseInt` ném lỗi, lỗi bị bắt
  và `n = 0` → "Số lượng không chính xác!" (giả lập 01/12); "Thông tin không chính xác!" (0x2820954) chỉ khi gửi `sqnh` ném lỗi. Remake: `AttributeRules.ManyError` (`int.TryParse` chỉ cho dấu đứng
  đầu, như `parseInt`), `ChatDialog.Open(…, sendEmpty: true)`.

### Nút Tất cả của Cộng nhiều

[project đặt 14/12, game gốc không có] Hộp "Cộng nhiều" có nút vàng "Tất cả" bên phải ô nhập: bấm thì điền số điểm tiềm năng còn lại (đọc
lúc bấm, thay số đã gõ); chưa cộng cho tới khi bấm OK. Ô nhập hẹp lại đúng bằng nút (100) + khe 10. Hộp chat trong trận và hộp nhắn riêng
dùng chung `ChatDialog` nhưng không có nút này (`fill` null). Test: `SelfWindowBindTests.Add_many_all_button_fills_the_points_left_without_sending`;
ảnh: mock `hud-self-stats-many`.

## Hộp thông báo (`com.g.e.sqg`)

Hộp báo một nút của game: lời chào tân thủ, lỗi nối ở màn tải, câu server đẩy ra ở màn Đăng nhập ("Tài khoản hiện đang đăng nhập ở một
nơi khác"), "Bạn không đủ Xu khóa để đập trứng"… Ảnh máy 1.2.0: `captures/guild-2026-12-05/s1.png` (hai dòng), `s9.png` (một dòng).
Hàm dựng 1.2.0 giống 1.1.2 từng dòng (jadx `com/g/e/sqg.java`); địa chỉ dưới là 1.1.2.

**Dựng** (jadx `sqg.<init>`) [Đo code]: `Dialog("", skin, "default")` (nền `window_bg` 9 mảnh 30, không làm tối nền), modal, không kéo,
`keepWithinStage`, tiêu đề Window ẩn. Bảng trong: Label **"Thông báo"** `lb-white-18` (chelthm 18) tô `sqb.p` 0b1b59, giữa; lời
`lb-regular-16` tô BLACK, giữa, xuống dòng, ô `width(600).padTop(6)` (ô giữ ở `sqg.b`); nút TextButton "Đóng" `btn-gray-bd-16`
`height(36).width(100).padTop(10)`; `table.pad(5)`, Dialog `pad(10)`, `add(table)` vào hàng 1 cột 1 (cách 6 trái, 6 trên như `sqam`).

**Hàm** (trace 05/12, `scripts/jni/trace.sh`) [Đo code]:
- Một hộp dùng chung (`sqg.b()` 0x283ea94 tạo `sqg.a` lần đầu). `a(Stage, lời, Runnable)` (0x283fdec) = `a(Stage, lời, "Đóng", Runnable)`;
  bản bốn tham số (0x28400d0) đưa `new sqj(lời, nhãn, r, stage)` vào `com.d.sqar.b` (chạy trên luồng UI). `sqj.run` (0x283b518):
  `b(lời)` (0x2840678: `setText` của Label lời), `setText(nhãn)` của nút, `a(r)` (giữ Runnable), `show(stage)`.
  **Tham số thứ ba là nhãn nút, không phải tiêu đề**: không hàm nào của `sqg` ghi Label tiêu đề (`d`), nên tiêu đề luôn là "Thông báo".
- `show` (0x283ca4c): ô lời rộng `sqau.a(stage.getWidth())` = max(100, min(600, W − 60)) (như `sqam`; bảng chuỗi của `sqg` có
  `com.g.e.sqau`, gọi `(F)F` 0x283cfa4), `pack()`, `show(stage, null)`, `setPosition(round((W − w)·0,5), round((H − h)·0,5))`,
  `setKeyboardFocus`. `a(F,F)` (0x2840d3c, `sqt` khi đổi cỡ) đặt lại rộng ô lời và căn giữa lại.
- Phím (`sqh.keyDown` 0x28391c4): ENTER (66) hay NUMPAD_ENTER (160) → chạy Runnable rồi `hide`. Nút "Đóng" (`sqi`, nhả tay) cũng vậy.

**Cỡ.** Tiêu đề một dòng chelthm 18 cao **20** (`gdx_layout.py`, cùng số với `TimedWaitSpec.LabelH`); lời L = 17 / 34 / 51 (một / hai /
ba dòng, như [Hộp Đầu hàng](battle-screen.md#hộp-đầu-hàng)). Cột = max(rộng lời, 100). W = 10 + 6 + (5 + cột + 5) + 10,
H = max(100, 10 + 6 + (5 + 20 + 6 + L + 10 + 36 + 5) + 10) = L + 108.

Bảng vị trí, stage 1068 × 500, y tính từ trên, lời một dòng (L = 17):

| Phần | Công thức | Địa chỉ | Giá trị |
|---|---|---|---|
| Khung | `window_bg` 9 mảnh 30, không dim | WindowStyle `default` | (216, 187) 636 × 125 (hai dòng: y 179, cao 142) |
| x, y | round((1068 − W)·0,5), 500 − round((500 − H)·0,5) − H | `show` 0x283d718…0x283df98 | 216, 187 |
| Bảng trong | x + 10 + 6, y + 10 + 6 | Table + `Dialog.initialize` | (232, 203) 610 × 99 |
| Tiêu đề | bảng + 5, giữa cột | `table.add(d).center()` | (237, 208) 600 × 20, 0b1b59, giữa |
| Lời | tiêu đề + 20 + 6 | `add(c).width(600).padTop(6)` | (237, 234) 600 × 17, đen, giữa |
| Nút "Đóng" | lời + L + 10; x = bảng + 5 + (cột − 100)/2 | `add(nút).height(36).width(100).padTop(10)` | (487, 261) 100 × 36 |

Dọc (stage 500 × 889): lời 440, khung (12, 382) 476 × 125, nút (203, 456).

So ảnh máy `s9.png` (2,16 px/đơn vị, tai thỏ 93): khung x 559 px (đo 562), trên 404 (405); nút x 1145 (1148), trên 564 (567), dưới 641
(637); `s1.png` (hai dòng): khung trên 387 (390), nút trên 583 (586). Khớp trong phần mép mờ của ảnh nền.

Remake (05/12): `UiKit.Notice(parent, lời, nhãn = "Đóng", onClose)` + `AskLayout.Notice` (`UiKit.Dialogs.cs`), hằng `DialogSpec.Notice`;
tiêu đề cố định `common.title.notice` (bỏ tham số tiêu đề: trước đó hộp đập trứng có tiêu đề "Mở", hộp lỗi nối ở màn tải không có tiêu
đề). Trước đó khung rộng 630, thiếu 6 bên trái và 6 bên trên, cao tiêu đề đo bằng Unity; nay theo bảng trên, dọc dùng stage thật như
`UiKit.Ask`; ENTER đóng hộp (`UiNoticeKeys`). Test `SurrenderDialogTests.Notice*`. Mock `login-notice` (chữ của `s9.png`), `login-notice-2` (`s1.png`), `mock-notice` (một dòng trên bản đồ), `mock-notice-2` (hai
dòng, chữ của `s1.png`), dọc với `CLLT_MOCK_SIZE=1080x2307`.

### Màn Đăng nhập: Thoát game và Xóa dữ liệu

Trace `com.mh.sqht` 05/12 [Đo code]:
- **Thoát game** (`sqht.v` 0xe4e0d8): `sqam.a(stage, "Bạn có muốn thoát game không?", "Thoát", "Hủy", …)`.
- **Xóa dữ liệu** (`sqht.w` 0xe4e970): `sqam.a(stage, "Bạn có muốn xóa dữ liệu không?", new sqhw(this), null)` (nút mặc định OK / Hủy).
  OK (`sqhw.run` 0xe27b30): `com.c.sqf.b()` (xoá dữ liệu trên máy) rồi `sqg.a(stage, "Đã xóa dữ liệu. Vui lòng khởi động lại game!",
  new sqhx())`; Đóng (`sqhx.run` 0xe272bc) = `Gdx.app.exit()`.
- Lúc dựng (`sqht.l` 0xe51288): có câu chờ `com.f.sqa.n` thì `sqg.a(stage, câu)`.

Remake (05/12): `AuthChrome.AskQuit` / `AskClear` (màn có ảnh `AuthArtwork` / `LoginArtwork` và màn dự phòng `AuthChrome`) hiện hộp hỏi
trước khi thoát / xoá; trước đó bấm là thoát hay xoá ngay. Sau khi xoá, remake vẫn chỉ quên tài khoản ghi nhớ và báo dòng chữ "Đã xóa
tài khoản ghi nhớ trên máy." (màn dự phòng: hộp Thông báo), không thoát game: **khác game gốc, chờ người dùng chọn** (gốc xoá dữ liệu
bằng `com.c.sqf.b()`, chưa đọc xoá những gì, báo "…Vui lòng khởi động lại game!" rồi thoát). Mock `login-quit`, `login-clear`.

### Rà các hộp (05/12)

| Chỗ (remake) | Hộp gốc | Kết quả |
|---|---|---|
| Đầu hàng (`BattleScreen`) | `sqam` OK / Hủy | đúng từ trước |
| Đăng xuất (`WorldHud.AskLogout`) | `sqam` OK / Hủy (`sqbl.a2`) | sửa trên main 05/12 |
| Xóa bạn (`FriendsWindow`) | `sqam` Xóa / Hủy (`sqbe.b12`) | sửa 05/12 ([Bạn bè](#bạn-bè-comgesqbe)) |
| Thư: Xóa, Xóa hết (`MailWindow`) | `sqam.a(stage, lời, r)` = OK / Hủy (`com.g.e.sqcx.h` 0x2a8be44, `i` 0x2a8cb28) | đúng |
| Chợ trời: Mua, Thu hồi, Gia hạn (`MarketWindow`) | `sqam.a(stage, lời, r)` = OK / Hủy (`com.g.e.sqdi.a29` 0x2adde30, `a35` 0x2aea9f8) | kiểu và nút đúng; lời từng câu chưa so |
| Gửi thư (`MailSendWindow`) | `sqam` (ảnh máy, [18-players-checkin](events/18-players-checkin.md)) | kiểu đúng; nhãn nút chưa đọc |
| Chặn chat (`WorldHud.Social`) | `sqan` (1.2.0) Chặn / Hủy ([player-menu-ui](player-menu-ui.md#chặn-chat)) | đúng |
| Bảng vật phẩm: Mặc khoá, Sửa, Vứt (OK / Hủy), Đập (Có / Không) | `sqam` ([inventory](inventory.md)) | đúng |
| Đập: thiếu Xu khóa; thiếu Xu khi tắt nạp (chỉ remake) | `sqg` | sửa 05/12: tiêu đề "Mở" → "Thông báo" |
| Đổi hướng màn (`SettingsWindow`) | `sqam` Thoát / Hủy ([portrait-mode](../remake/portrait-mode.md)) | đúng |
| Màn tải: bản bắt buộc, dữ liệu mới, tải lỗi | `sqam` ([loading-screen](loading-screen.md)) | đúng; hộp "có bản mới không bắt buộc" chỉ remake có, cùng kiểu `sqam` |
| Màn tải: lỗi nối | `sqg` | sửa 05/12: thêm tiêu đề "Thông báo" |
| Lời chào tân thủ, câu ở màn Đăng nhập | `sqg` | khung sửa 05/12 |
| Thoát game, Xóa dữ liệu ở màn Đăng nhập | `sqam` | thêm 05/12 (trên) |
| Hỏi khi đóng cửa sổ lúc Tự động (`QuitPrompt`) | chỉ remake | `UiKit.Ask` như `sqam` |
| Hộp chờ "Vui lòng chờ..." (`UiWait`, `UiTimedWait`) | `sqjk`, `sqjk(sqjp)` | đúng từ trước ([loading-screen](loading-screen.md#hộp-chờ-comgesqjk)) |
| Hộp chờ Sửa chữa, Rèn, Chế tạo (`UiKit.Loading`) | `sqav` | sửa 07/12: cùng khung `sqjk` (`UiWait.Create`), ô là búa đập đe `sqz` ([dưới](#hình-búa-đập-đe-sqz)) |
| Gửi / nhận khiêu chiến, Báo cáo | `com.g.m.sqj`, `sqf`, `com.g.d.sql` (lớp gốc `sqbb`) | REA riêng ở [player-menu-ui](player-menu-ui.md), không đổi |
| Toast | `com.g.o.sqt` | đúng ([Toast](#toast-và-hộp-thông-báo)) |

**Còn mở:**
- Nút "Đóng" của `sqg` là TextButton `btn-gray-bd-16` thường (không phải `sqac` như nút của `sqam`): ảnh lúc nhấn của kiểu này chưa đọc
  từ skin; remake không đổi ảnh khi nhấn.

## Hình búa đập đe (`sqz`)

<a id="hình-búa-đập-đe-sqz"></a>Hộp chờ `com.g.e.sqav` (`com.f.sqa.q().a(lời, 15f)`: Sửa chữa, Rèn, Chế tạo) có khung như `sqjk`
(`Dialog default`, tiêu đề ẩn, lời `lb-white-18` tô 0b1b59, rộng 260, `padTop 12`, bảng `pad 6`, Dialog `pad 10`; jadx 1.1.2
`sqav.<init>`, 1.2.0 `sqaw`). Hàng 1 là `com.g.t.sqz` (1.2.0 `com.g.v.sqz`), không phải vòng sao `sqbt`. Đọc bằng giả lập 07/12
(`scripts/jni/emu`, chạy thật `sqbj` clinit 0x7fd888, `sqbj.b` 0x7f7b4c, `sqz.act` 0x366d9f4, `sqz.draw` 0x366faf0, 130 nhịp) [Giả lập]:

- `sqz.a()` 0x366ba90: `c = new com.mh.sqbj()`, `c.b()`, `e = 0`, `d = new sqdf()`. Hàm dựng Java `sqbj()` =
  `sqbj(sqdw.a(9205), sqdw.a(9208))`: **búa + đe tấm 9205**, **đốm lửa tấm 9208**. Thiếu tấm thì dùng `blacksmith.png` (4 ô 40 × 43)
  và `effblacksmith.png`, nên hằng 40 × 43 của `sqz` là cỡ lúc chưa có tấm.
- `sqbj.b()`: `x = true`, `w = null`, `v = 40`, `b_(1)` (động tác 1), `g(0)`, `h(2)` (mỗi vị trí bảng nhịp đứng 2 lần `a_()`), `a(true)`.
  Hai tấm không nằm trong `sqdw.d` nên chia 2.
- `sqz.act`: `sqdf.a(delta, 0.04)` đủ 0,04 s thì `c.a_()` một lần.
- Búa: bảng nhịp động tác 1 `[0, 1, 2, 3, 2, 3, 2, 1]` (đọc từ tấm), vòng 16 nhịp = 0,64 s; bước 3 (khung 3, búa chạm đe) ở vị trí 3 và 5.
- Đốm lửa `w`: `sqbj.b_()` tạo ở nhịp 7 của vòng (vị trí 3 lần 2), tấm 9208 động tác 0, bảng nhịp `[0, 3, 1, 2]`; chỉ vẽ ở nhịp
  10–15 (vị trí 0, 1, 2, mỗi vị trí 2 nhịp), nhịp 16 `c_()` xong thì `w = null`, vị trí 3 không vẽ.
- Cỡ: `getPrefWidth` = `sqbj.m()` = `C` = 60, `getPrefHeight` = `n()` = `D` = 65 (khung động tác 120 × 130 chia 2).
- Vẽ (`sqz.draw`): búa ở `x = getX + (getWidth − 60)/2`, đỉnh `floor(getY + (getHeight − 65)/2 + 65)` (y lên), tức góc trên trái ô;
  đốm lửa vẽ sau búa (đè lên) ở góc búa + (`sqbj.a(W, w)` = W − w − w/2, `sqbj.b(H, h)` = (H − h)/2 + 5) với W × H = 60 × 65,
  w × h = 32 × 32 (khung động tác 64 × 64 chia 2): **(12, 21)**; mỗi mảnh cộng dx/dy của tấm chia 2. Giả lập nhịp 12: búa (90, đáy 189)
  57 × 52, đốm lửa (106, đáy 205) 24 × 24 với ô ở (90, đỉnh 254), tức đốm lửa ở (16, 25) trong ô.

Remake: `UiWait.Create` dựng ô 60 × 65 (`SmithSpinner`, `SmithSpinnerSpec`), tấm 9205/9208 thêm vào `BattleArt.asset`; mock
`busy` (nhịp 0) và `busy-spark` (nhịp 12); test `WaitSpinnerTests.Smith_busy_box_hammers_every_two_ticks_and_sparks_on_the_second_hit`.
Trước 07/12 remake dùng nền tối + chấm trắng tự chế, rồi tạm vòng sao 9212.

## Hộp hỏi (`com.g.e.sqam`)

Dialog `default` (nền `window_bg`), modal, **tiêu đề ẩn**; lời `lb-regular-16` đen, giữa, xuống dòng, rộng 600; nút **OK** (`blue-bd-2-16`)
100 × 36 `padRight 10` bên trái, **Hủy** (`btn-gray-bd-16`) 100 × 36 `padLeft 10` bên phải, `padTop 10`; bảng `pad 5`, Dialog `pad 10`
(`sqam.java:56-81`) [Đo code]. Remake: `UiKit.Ask`. Bảng chi tiết vật phẩm đóng trước khi chạy nút (`com.g.l.sqe.a2` 0x3229230 → `sqcl.a`).

- **Cỡ lúc hiện** (`sqam.a`, Codex 01/12, chưa giả lập): nút rộng `max(100, rộng chữ + 24)` (0x28e3fdc–0x28e49e4); lời rộng
  `sqau.a(stage.getWidth())` = `max(100, min(600, W − 60))` (giả lập `sqau.a` 0x2900e04: 300 → 240, 660 → 600, 1068 → 600). Pref của
  nút gồm bề rộng ảnh nền (`btn_blue` 124, `btn_gray` 110), nên OK rộng **148**, Hủy **134**, không phải 100; hộp 636 × max(100, L + 82)
  tại x 216: bảng từng phần ở [battle-screen › Hộp Đầu hàng](battle-screen.md#hộp-đầu-hàng) (02/12, remake đã theo).
- **Các hộp hỏi khác cũng OK/Có bên trái** (đọc 01/12): đăng xuất = `sqam.a(stage, "Bạn có muốn đăng xuất không?", sqbn)` (`com.g.e.sqbl.a2`
  0x2954660, chuỗi cs[15] 0x29546ac); xoá bạn = `sqam.a(stage, "Xóa " + tên + " khỏi danh sách bạn bè?", …)` (`com.g.e.sqbe.b12` 0x2949a7c);
  thoát trận qua menu cũ (lệnh 11111, không phải nút HUD: nút HUD dùng `sqam` OK/Hủy, xem [Hộp Đầu hàng](battle-screen.md#hộp-đầu-hàng)) = hộp kiểu cũ `com.f.sqa.a57` (0x24e8aa8), nút [0] "Có" qua `sqag.a(sqd, Z)` = ô lệnh 0 (trái, 0x790128), nút [1] "Không" qua
  `sqag.b(sqd, Z)` = ô 2 (phải, 0x790d90). Nên `UiKit.Confirm` đặt nút đồng ý bên trái cho mọi chỗ gọi là đúng. Hộp đăng xuất của game là
  `sqam` (không tiêu đề, nút "OK"/"Hủy"); sau `sqam.a` (0x2955f70) nhánh chạy tiếp tới `hide` của menu `sqbl` (0x2954d44), nên menu đóng
  khi hộp hỏi hiện. Remake (05/12): `WorldHud.AskLogout` đóng cửa sổ rồi gọi `UiKit.Ask` (cùng hộp với Đầu hàng, ngang và dọc), mock
  `hud-logout`; bỏ tiêu đề "Đăng xuất" và nút "Đồng ý". Xoá bạn (`sqbe.b12`) cũng dùng `UiKit.Ask` (Xóa / Hủy) từ 05/12.
- **Sửa chữa** (`com.g.l.sqh.run` 0x322329c): `if (com.f.sqa.q().a("Đang sửa chữa...", 15f)) sqnh.b().c(a, b)`: hiện hộp chờ rồi **gửi
  ngay** (`cbz` 0x32236f0, gửi 0x3223c2c), không chờ 15 s. Hộp chờ là `com.g.e.sqav` (`sqav.a(Stage, String, float)` 0x2901b90): 15 là
  thời hạn, `sqav.act` (0x2906c90) cộng `g` mỗi khung, hỏi `sqax.a(int, float)` và `hide` khi trạng thái là TIMEOUT (enum `sqay`: CLOSE,
  TIMEOUT, WAIT, IDLE; `sqax.a(ZIFIF)` 0x2915d20 so `fcmp` thời gian với thời hạn). Cổng `bool`: `sqax.a(F)Z` (0x290ce80) trả `false`
  khi đã có hộp chờ đang chạy (trường `d` = true), lúc đó không gửi (giả lập 01/12). Remake: `UiKit.Loading` với `CloseAfter = 15`, đóng
  ngay khi có trả lời; không gửi khi `UiLoading.Active`. Hình hộp `sqav` (modal, không tiêu đề, `sqz` quay, chữ `lb-white-18` rộng 260, `padTop 12`, `pad 6`/`10`) remake
  dựng từ 07/12 bằng khung `sqjk` (`UiWait.Create`) với búa đập đe `sqz` ([Hình búa đập đe](#hình-búa-đập-đe-sqz)).

<a id="phím-enter-ở-bảng-chi-tiết"></a>
## Phím Enter ở bảng chi tiết (06/12, quy ước remake)

Bảng chi tiết nổi dựng bằng `HudChrome.ButtonRow` (Chi tiết món, Chi tiết Chợ trời, Cộng điểm): Enter hay Enter bàn phím số bấm **nút
đầu** của hàng nút như chạm chuột (một nút thì chính nút đó: Chọn, Mua, Lấy ra…). [Project đặt] người dùng chọn 06/12, game gốc chưa đọc.

- Nút đầu là Dùng / Đeo / Tháo / Mở hay nút riêng của cửa sổ gọi; Vứt luôn ở cuối (`ItemSlotRules.Actions`) nên Enter không vứt món.
- Chỉ bấm khi nút trên cùng: chạm vào giữa nút (`EventSystem.RaycastAll`) trúng chính nút. Hộp hỏi Đồng ý/Hủy, hộp thông báo hay bảng
  khác đè lên thì Enter là của hộp trên cùng (`UiAskKeys`, `UiNoticeKeys`).
- Đang chọn ô chữ (`GameInput.TextSelected`) thì Enter là của ô chữ.
- Ngoài bản đồ, Enter chém chỉ khi không mở cửa sổ HUD nào (`WorldScreen.LatchInput`, `busy`), nên mở bảng chi tiết thì không chém.
- Code: `UiEnterPress` (`UiKit.Dialogs.cs`), test `HudEnterPressTests`. Cửa sổ HUD khác (Túi, Chợ trời, Thư…) chưa nhận Enter
  khi không gõ ô chữ nào (form có ô chữ: mục dưới); Pháp sư: [Phím Enter ở Pháp sư](#phím-enter-ở-pháp-sư).

<a id="phím-enter-ở-pháp-sư"></a>
## Phím Enter ở Pháp sư (REA 07/12)

Cửa sổ `com.g.e.sqjf` gắn InputListener `com.g.e.sqjj` (`keyDown` 0x2d74c34). Bản 1.1.2, r2 (bảng nhảy 0x5ca5f8, mã 19–66) + JNI trace
[bin-native]:

- 19–22 (mũi tên) có nhánh riêng, remake chưa làm. Ngoài 19–66 chỉ xét thêm mã 136; còn lại trả false.
- **66 ENTER** → `sqjf.b(sqjf)` (static, 0x2da5208) → `sqjf.g()` (tên `g`, `()V`, bảng chuỗi +0x1488 / +0x6d7) = `g21` 0x2d9be18: đọc tab `j`,
  lấy món ở ô (`sqbs.d()` / `i()`) rồi gửi lệnh của tab (`c(II)` với cờ 0/1, `e(I)`): việc của nút **Bắt đầu**. Enter bàn phím số (160)
  không được nhận.
- Luyện đá (`com.g.e.sqad`) không có InputListener phím nào.

Remake: nút Bắt đầu của `SmithWindow` (`SmithStart`) gắn `UiEnterPress` với phím `GameInputSpec.SmithStart` (chỉ Enter chính), trừ Luyện đá
(`SmithBench.IsFuse`); các cửa sổ 2 ô của Chế tạo (Đổi hệ, Ghép Nhẫn, Linh thú) dùng chung nút nên cũng nhận [project đặt]. Enter chỉ bấm khi
nút bật (có món, đủ điều kiện), trên cùng và không có bảng Chi tiết món đang mở (`UiEnterPress.When`: bảng có hàng nút riêng nhận Enter,
ví dụ "Bỏ ra"). Đang có hộp chờ "Đang …" thì `SmithBegin` bỏ qua như chạm.

<a id="phím-enter-ở-form-và-hộp-thoại-npc"></a>
## Phím Enter ở form và hộp thoại NPC (06/12, quy ước remake)

[Project đặt] người dùng chọn 06/12 ("làm đủ, không cần REA gốc"), game gốc chưa đọc.

**Form có ô chữ.** Đang gõ ô chữ một dòng mà bấm Enter (hay Enter bàn phím số) thì bấm nút gửi của form như chạm chuột
(`UiKit.EnterSubmits`, gắn trên `onEndEdit` khi phím Enter vừa xuống; nút ẩn hay tắt thì không bấm):

| Form | Ô chữ | Nút |
|---|---|---|
| Đăng nhập, Đăng ký, Tạo nhân vật | mọi ô | Đăng nhập / Đăng ký / Tạo (`UiScreen.Keyboard`, có từ trước) |
| Ô chat dưới bản đồ | ô chat | gửi (`HudChat`, có từ trước) |
| Chat thế giới | ô chat | Gửi; gửi xong chọn lại ô để gõ tiếp |
| Chat riêng (ngang), hộp chat chung (trận, chat riêng màn dọc) | ô chat | OK |
| Hòm thư, Gửi thư | Người nhận, Tiêu đề | Gửi (rồi hộp hỏi như chạm) |
| Gửi thư, chọn số lượng món đính kèm | Số lượng | nút vàng (chốt số trước) |
| Chợ trời | ô Tìm | Tìm |
| Chợ trời, Rao bán | Số lượng, Giá | Bán |
| Cửa hàng NPC, hộp mua | Số lượng | Mua |
| Thợ rèn, hộp số lượng | Số lượng | nút đặt (`SmithSpec.Place`) |
| Phúc lợi, Giftcode (ngang và dọc) | Mã | Xác nhận |

- Ô nhiều dòng (thân thư) Enter vẫn xuống dòng. Ô số ở Tự động không có nút gửi (lưu ngay), Enter chỉ chốt số. Ô Tìm ở Bang chưa có
  việc (nút Tìm chưa nối) nên chưa gắn.
- Hộp hỏi, hộp thông báo và nút `UiEnterPress` bỏ qua Enter ở khung hình chúng vừa mở, để một lần Enter không vừa gửi form vừa trả lời
  luôn hộp hỏi hiện ra từ nút gửi.

**Hộp thoại NPC** (`NpcDialog`, `NpcDialogKeys`): mũi tên trái/phải đổi nút đang chọn (dừng ở hai đầu, nút đang chọn vẽ như đang bấm,
hàng dài hơn màn thì cuộn tới nút đó), Enter hay Enter bàn phím số chọn nút đó như chạm chuột; chưa bấm mũi tên thì Enter chọn nút
đầu. Không nhận phím ở khung vừa hiện hộp (chính lần Enter nói chuyện với NPC), khi đang gõ ô chữ, hay khi có hộp hỏi/thông báo/chờ đè
lên. Phím đọc trong `LateUpdate`, sau khi màn bản đồ đã đọc phím của khung (`WorldScreen.LatchInput` thấy hộp còn mở, `busy`), nên
Enter chọn dòng không thành Enter chém/nói chuyện lại. Phím: `GameInputSpec.NpcPrev/NpcNext`; test `HudEnterPressTests`.

## Biểu tượng hệ trong bảng vật phẩm

Hệ = hệ của món nếu ≥ 1, không thì hệ của mẫu `sqr.h` (`sqf.a6` 0x1e8cef4); vẽ khi ≥ 1 bằng `sqds.a(…, x, y, hệ)` (0xaf2f04): ô
`hệ >> 1` (`asr w5, w23, 1` 0xaf31d4) trong ảnh 4 ô (`mov w6, 4` 0xaf31e0). Hệ 1 → ô 0, 2 → 1, 4 → 2, 7 (cánh) → 3 [Đo code]. Remake:
`ItemSlotRules.Element`, `ItemSlotRules.ElementCell` (sửa 01/12, bước 5; trước đó 7 rơi vào ô 2).

## Rao bán (`com.g.e.sqee`)

`sqee extends sqba("Rao bán")`, bảng nội dung rộng 364 (`sqee.java:67-101`) [Đo code]:

- Hàng 1 (`padTop 14`): ô món `sqes` 48 `padRight 10`, nhãn `default` màu `sqb.p` rộng 306, chữ = tên + " +" + cấp cường hoá.
- Hàng 2 (`padTop 12`): "Số lượng" (giãn), "-" 40 × 36, ô `tf-18` "1" 80 × 36 (lề 6 hai bên, giữa), "+" 40 × 36, "Tối đa" 76 × 36 `padLeft 8`;
  nút tạo bằng `sqee.a(String, Runnable)` với style `blue-bd-2-16`. Hàng chỉ hiện khi số lượng món > 1 (`cmp w9, 1; b.gt` 0x2b1125c);
  ô nhập dài tối đa bằng số chữ số của số lượng.
- "Giá bán (Xu)" (`padTop 12`), ô `tf-18` rộng 364 cao 44 `padTop 4`, tối đa 13 ký tự, gợi ý "Nhập giá".
- Nhãn phí (`padTop 6`, màu `sqb.s` ff7f00): "Phí đăng bán " + phí + " Xu, bán trong " + giờ + " giờ" (cấu hình Chợ trời `com.mh.v.sqa`
  trường `b`, `d`); ẩn và cao 0 khi rỗng. Nhãn ghi chú `lb-regular-14` màu 666666 (`padTop 4`).
- Nút "Rao bán" (`btn-yellow-bd-16`) 120 × 40 `padRight 12`, "Hủy" (`btn-gray-bd-16`) 120 × 40, `padTop 14`.
- `sqee.a(int n)` (0x2b159c8): số lượng = `com.mh.v.sqb.a(n, 0, max)` = `max(1, min(max(1, max), n))`.
- `sqba` gọi `setModal(true)` (`sqba.java:54`): remake gắn `UiModal` cho hộp (sửa 01/12, bước 5).
- Lề khung 20 / 44 / 20 là quy ước đo ảnh của mọi cửa sổ `sqba` trong remake ([Khung chung](#khung-chung-nhóm-a)); dòng trống đáy 12 có
  trong `sqba.java`.
- **Còn mở:** chiều cao các nhãn (remake lấy cỡ chữ × 50/48, **đoán**), chiều cao nhãn phí/ghi chú khi xuống dòng, ảnh nền ô `tf-18`,
  ánh xạ `btn-yellow-bd-16`/`btn-gray-bd-16` sang ảnh remake, kiểm tra giá khi bấm "Rao bán" (`sqee.b5`/`h6`), nghĩa chuỗi ghi chú.

## Thanh tin chạy (`com.g.o.sqi`)

Đọc tĩnh + giả lập thân hàm arm64 thật bằng Unicorn, ngày 05/12, game 1.1.2. Script và vết JNI ở `captures/evidence-notice-0512/`
(`scripts/ticker.py` giả lập thanh, `t6_scen.out` kết quả kịch bản, `scripts/t10…t17` phần vẽ và chỗ gọi; `callers/`, `fsqa/`, `o/` vết JNI). [Đo-bin + giả lập]

**s2c/45** chỉ mang một chuỗi. Đường đi: `sqpv.c` → `com.f.sqa.a(String)` (0x24df9e4). Hàm này làm đúng hai việc:
- đưa chữ lên thanh tin chạy với loại SYSTEM;
- nếu chữ khác rỗng, thêm một dòng vào kênh chat 5 "Hệ thống" (`com.mh.d.sqh.a`).

Không có âm thanh, hộp thoại hay lọc chữ.

| Phần | Giá trị | Nguồn |
|---|---|---|
| Thanh | cao 32, rộng ≤ 560, không nhận chạm; con cuối của gốc màn chơi `sqlf.h` lúc create (trên HUD); hộp thoại trên stage nằm trên nó | `sqi.<init>`, `sqlf.create` 0x112d4c8 |
| Chỗ, ngang, trong trận | w = max(0, min(560, W − 266)); x = max(250, min((W − w) / 2, W − w − 16)); cách mép trên 4 | `sqi.d` 0x32dcd44 → `sqc.a(IZZI)` 0x32bfb48 |
| Chỗ, ngang, trên bản đồ | x 262; w = max(0, min(560, W − 496)); cách mép trên 108 | như trên |
| Chỗ, dọc | w = min(560, W − 16); x = max(8, (W − w) / 2); cách mép trên 48 (trận) / 298 (bản đồ) + lề an toàn `squ.d()` | như trên |
| Nền | chín ô `ui/notice_bg.png` 560 × 32, mép trái/phải 110; trắng; alpha = alpha nền | draw 0x32de658 |
| Alpha nền | có tin: tăng dt / 0,2; không có tin: giảm dt / 0,2; bằng 0 và không có tin thì không vẽ | `sqg.a(FF)` 0x32c9670 |
| Vùng chữ | cắt theo (x + 56, rộng w − 112) | `sqc.a(I)` 0x32c0f18, clip 0x32e1210 |
| Chữ | phông `sqey.p` chelthmsd14 (bóng đen 75 %), căn trái, một dòng; tiền tố ở x + 56 − offset, thân ngay sau tiền tố; đường chân chữ y + (32 + capHeight) / 2 | 0x32e0e14, 0x32e1c8c |
| Màu (tiền tố + thân) | SYSTEM ffe08a; WORLD 8fd3ff + trắng; PRIVATE ff9ad5 + trắng; ARENA ffa34d + ffe08a | `sqi` clinit 0x32e5950, `sqo.a` |
| Tràn j | max(0, rộng tiền tố + rộng thân − (w − 112)) | `sqp.a(FFZ)` 0x32ebfb8 |
| Các bước | mờ vào 0,2 s → giữ → (j > 0: chạy chữ j / 60 s, 60 px/s → giữ cuối 1,5 s) → mờ ra 0,25 s (offset đứng yên); phần giờ dư chuyển sang bước sau; tin sau bắt đầu ngay khung đó, nền không tắt | `sqp.b` 0x32f37f8, `sqp.c/f/g` |
| Giữ | 4,0 s; 2,5 s khi hàng đợi còn tin (xét lại mỗi khung, tin tới giữa chừng cắt ngắn); 1,5 s khi j > 0 | `sqp.c` 0x32f46ec |
| Hàng đợi | ưu tiên {SYSTEM, Sứ quân, ARENA}; thường {WORLD, PRIVATE, CLAN}; mỗi hàng tối đa 10, đầy thì bỏ tin cũ nhất; lấy hàng ưu tiên trước, không cắt tin đang hiện, không bỏ tin trùng | `sqe`, `sqa.a(kind)` 0x32b73a4 |
| Làm sạch | "\r\n" rồi \r \n \t → dấu cách, bỏ khoảng trắng hai đầu; thân rỗng thì bỏ | `sqa.d` 0x32bbad8 |
| Tắt tin | Cài đặt `notice_public` = "off" bỏ SYSTEM, WORLD, ARENA; chat thế giới lên thanh chỉ khi `chat_world_map` bật; người bị chặn không lên | `sqlr.j()` 0x12a71f8, `com.d.sqaj.run` 0x240f72c |
| Đặt lại | chỉ `com.f.sqa.v()` (dọn toàn bộ), không gọi khi đổi map | 0x24c0e8c |

Gọi tới thanh: s2c/45 (SYSTEM), chat thế giới / riêng đến (`com.d.sqaj.run`), sự kiện Đấu Trường (`com.g.m.sqr.a`, ARENA, tiền tố
"[Đấu Trường] "), hai ô Cài đặt (`sqla.a(Z)` chat_world_map, `sqhd.changed` notice_public), `sqa.v()`.

**Còn mở:** giá trị khởi đầu của `sqla.e` (chat_world_map); nhãn hai ô Cài đặt (`com.g.e.sqgn`); ai gọi `com.f.sqa.v()`; capHeight thật của chelthmsd14; số đo màn dọc cụ thể.

**Remake** (05/12):
- Luật ở `Core/Chat/NoticeTicker.cs`, số đo ở `NoticeTickerSpec`, test ở `Tests/EditMode/Chat/NoticeTickerTests.cs` (số khớp kịch
  bản giả lập).
- Phần vẽ là `Runtime/App/NoticeTickerOverlay.cs`, gắn vào màn bản đồ (con cuối của HUD lúc gắn: trên nút HUD, dưới cửa sổ mở
  sau đó). Gốc: `sqlf.create` thêm nhóm HUD `p` (0x11266cc) và nhóm trận `v` (0x112c07c) vào `h` trước thanh (0x112d4c8).
- **Khác gốc, chủ game chọn 05/12:**
  - trong trận không hiện thanh (gốc có): thanh ẩn và đứng yên, tin chờ tới khi về bản đồ;
  - tin boss bản đồ và boss lang thang ("BOSS … đang ở …", "Yêu Ma loạn thế! … đang tác oai tác quái tại …", "… vẫn đang tác oai tác quái tại …") chỉ vào khung chat,
    không lên thanh. Server gửi tin đó với tên người gửi `chat` (`ChatMessage.ChatOnly`, `Presence::announce_chat_only`);
    game cũ bỏ qua tên của tin server nên vẫn hiện dòng "Hệ thống" như trước.
  - Remake chưa có tin "đập +12 trở lên" của gốc, nên cũng không có trên thanh.
- Độ tràn `j` tính một lần lúc tin lên thanh (`sqg.a(F)` 0x32cb930 → `sqp.a(FFZ)` 0x32ebfb8), thanh đổi rộng giữa chừng không đổi.
- Tin server (`ChatMessage.Server`, kênh 2 của gói Chat = s2c/45) vào thanh qua `RemotePlayers.ServerNotice` ngay cả lúc đang
  đánh hay ở màn khác (`sqi.a(String)` luôn xếp hàng); ngoài bản đồ thanh ẩn và đứng yên. Dòng "Hệ thống" vẫn đi đường chat cũ.
- Bỏ hết tin khi sang phiên mới (đăng nhập lại) là **[Đoán]**: chưa rõ ai gọi `com.f.sqa.v()`.
- Cắt khoảng trắng như Java `trim()` (mọi ký tự ≤ U+0020); lề an toàn màn dọc làm tròn như `Math.round` (`squ.d` 0x25e7958).
- Kiểm bằng giả lập (05/12): bản port float32 của `Tick` chạy song song `sqi.act` 0x32dbfcc qua 17 kịch bản, 0 khung lệch; kịch bản
  thanh đổi rộng giữa chừng lệch vì `j`, đã sửa và có test (chưa chạy lại giả lập). Chưa đo: vị trí dọc của chữ (gốc canh theo capHeight, 0x32e1c8c), bóng chữ của thanh (gốc vẽ thẳng bằng phông).
- Chưa làm:
  - chat thế giới / riêng lên thanh (`chat_world_map` chưa rõ mặc định);
  - loại ARENA (server remake gửi tin xem trận Đấu Trường như tin hệ thống);
  - hai ô Cài đặt.

## Cửa hàng Lôi Đài, giới hạn tuần

Game 1.2.0 (`captures/apk-1.2.0-vc10`), REA 07/12 bằng vết JNI và giả lập Unicorn (`captures/evidence-shop-0212/ld-120/`,
không có điện thoại). Ảnh so sánh: `captures/arena-2026-12-04/cua-hang-loi-dai.png` (6 ô, chưa chọn, 0 Lệnh bài) và
`captures/phone-0212/shop5.png` (Vật Phẩm). Cửa sổ vẫn là `com.g.e.sqhw` (bản đồ lớp ở `captures/evidence-shop-0212/README.md`).
Dòng hàng 1.2.0 là `com.mh.t.sqt` (1.1.2 `com.mh.s.sqq`): `a` ô, `b` mã món, `c` loại tiền, `d` giá, `e` vật phẩm trả (−1 là không),
`f` số món một lần mua, `g` cờ món không khoá, `z` còn mua tuần này, `A` giới hạn tuần.

### Luật `com.mh.t.sqaa` [Code, giả lập]

| Hàm | Địa chỉ | Kết quả |
|---|---|---|
| tĩnh | clinit | `a` = 716, `b` = "Hết", `c` = "Đã hết lượt mua tuần này", `d` = "Làm mới lượt mua: sáng thứ Hai", `e` = 0,45f |
| `a(sqn, Array)` | 0x1f8bcf4 | đọc đuôi gói `s2c/1190` (`com.mh.sqpy.au` 0x1982ee4 gọi sau các dòng): còn byte thì `i32 n`, rồi mỗi dòng `z`, `A` |
| `a(sqt)` | 0x1f8d0fc | `A > 0` (dòng có giới hạn) |
| `b(sqt)` | 0x1f8d434 | `A > 0 && z ≤ 0` (hết lượt) |
| `c(sqt)` | 0x1f8d8ec | "z/A" khi z ≥ 1, "Hết" khi z ≤ 0, null khi `A = 0` |
| `d(sqt)` | 0x1f8e998 | "Còn mua tuần này: " + max(0, z) + "/" + A |
| `a(I, sqt)` | 0x1f8f960 | `min(n, max(1, z))` khi `A > 0`, không thì n |
| `a(Array)` | 0x1f900d8 | `e` chung của mọi dòng, khác nhau thì −1 |
| `a(Array bag, I id)` | 0x1f91154 | tổng `max(1, số lượng)` các ô túi cùng mã |

`com.g.e.sql` (`a(sqhw)` 0x29688a0, cờ tĩnh `a` = false) là bộ dữ liệu thử của client: 8 dòng `{413, 2, 10}`, `{414, 4, 6}`,
`{415, 8, 3}`, `{21, 2, 10}`, `{16, 3, 3}`, `{9, 3, 5}`, `{10, 5, 3}`, `{7, 10, 1}` (món, giá, giới hạn), ô 900000 + i, `e` = 716,
mở `sqhw.a(Array, "Cửa hàng Lôi Đài")`. Không dùng khi chơi; bảng hàng thật do server gửi.

### Ô hàng `com.mh.t.sqt.a(Batch, x, y)` 0x1f72660 [Code, giả lập]

| Phần | Luật | Vị trí (y lên, ô 48) |
|---|---|---|
| hình món | `sqaa.b(sqt)` đúng thì màu batch nhân 0,45 (r, g, b; giữ alpha) chỉ lúc vẽ hình, rồi trả màu cũ | `com.mh.r.sqg.a(Batch, icon, x, y, 0)` |
| ổ khoá | `sqh.h` = `lock2` (cỡ 12) khi `x == 0 && !g` | (x + 3, y + 33), neo 0: góc trên-trái cách 3 |
| chữ tuần | khi `A > 0`: `c(sqt)` bằng `sqez.t` (chelthmbd14 trắng viền đen), WHITE; "Hết" RED | `sqd.a(Batch, s, x + 45, y + 3 + sqez.q.b(), 16)`: Align.right ở x + 45; `q` = chelthm14, `b()` = 17 → y + 20, vẽ ở y − 4 nên đỉnh chữ cách đáy ô 16 (y xuống: 32) |

Ô có `A > 0` chỉ vẽ chữ tuần, không vẽ số lượng. Ảnh Vật Phẩm: các ô Xu khóa có ổ khoá, ô Xu không; ảnh Lôi Đài: mọi ô có ổ khoá.

### Hàng tiền `sqhw.draw` 0x2df6960 [Code, giả lập]

`p = sqaa.a(h)`; `p ≥ 0 && p == 716` (0x2df8e9c `cmp w8, 0x2cc`) thì chỉ vẽ một ô `sqdr.a(Batch, sqh.bZ, sqaa.a(túi, 716), x, y)` (a7
0x3a5e44c, ô như ô Xu: nền box_money 160 × 32, icon ở x + 6), ở cùng (x, y) với ô Xu (ngang `n.x + q`, `n.y + s`; dọc y + 48, không
có tham số rộng). Vật phẩm trả khác 716 hay không có thì vẽ ba ô tiền như cũ. `sqh.bZ` = `new sqc("ld_icon_token", …, 20, true)`
(ảnh 40 × 40, vẽ 20).

### Ô thông tin `com.g.a.sqm.a2` 0x28455bc [Code, giả lập]

Sau "Giá mua: N" (DARK_GRAY) là icon ở x + rộng chữ + 2: `sqdr.b(Batch, loại, …)` với tiền thường, `sqdr.a(Batch, sqh.bZ, …)` khi
`e` = 716 (vật phẩm trả khác: không icon). Dòng có `A > 0` thêm "Còn mua tuần này: z/A" màu `sqb.t` (165526) và "Làm mới lượt mua: sáng
thứ Hai" màu `sqb.a` (666666), bước 20, rồi các dòng chỉ số BLUE.

### Bấm Mua `sqhw.i17` 0x2dfffc4 [Code, giả lập]

1. `sqaa.b(dòng)` thì `com.g.o.sqr.a("Đã hết lượt mua tuần này")`, dừng.
2. Không chồng được (`sqid.a(ZI)`) thì mua 1.
3. Tối đa `sqid.a(chồng, f, d, e, tiền)` 0x2e07918: `e ≥ 0` (trả vật phẩm) thì `max(1, chồng / f)`, bỏ qua tiền; không thì
   `max(1, min(chồng / f, tiền ÷ giá))`. Tiền `sqid.a(IJJJ)` 0x2e075c8 trả −1 với loại tiền 3. Rồi `sqaa.a(I, dòng)` cắt theo lượt.

### Bản làm lại (07/12)

- Gói Shop: mỗi cửa hàng thêm `u32` vật phẩm trả và đuôi `u16 k` (0 hay n) × `(u16 còn lại, u16 giới hạn)`
  (`Core/Shop/ShopMessages.cs`, `ShopCurrency.Item` = 3; vector `s2c Shop`, `s2c ShopWeekly`).
- Luật `Core/Shop/ShopRules.cs`: `Weekly`, `SoldOut`, `CellText`, `WeeklyLine`, `CapWeekly`, `MaxQuantity(row, …)`, `PayCount`,
  `BuysLocked`; lời `shop.cell.sold_out`, `shop.info.weekly_left`, `shop.info.weekly_reset`.
- Cửa sổ `ShopWindow`: chữ tuần ở góc dưới-phải (cùng chỗ số lượng), ổ khoá, ô hết lượt tối 0,45; ô vật phẩm trả ở chỗ ô Xu rộng 160
  cả màn dọc; icon sau "Giá mua" cách 2 (mọi loại tiền); hộp số lượng dùng icon Lệnh bài. Gói Shop mới của cửa hàng đang mở giữ dòng
  đang chọn (theo ô).
- [project đặt] Vật phẩm trả khác 716: vẫn một ô với icon của vật phẩm (gốc vẽ ba ô tiền, không icon sau "Giá mua").
- [project đặt] Ổ khoá theo loại tiền (Xu khóa, vật phẩm) vì gói không có cờ `g`; khớp hai ảnh máy.
- Mock: `shop-14`, `shop-14-pick`, `shop-14-sold` (`Dev/MockShopSource.cs`, NPC 169).

### Còn mở

- Cỡ chữ "Tổng: N" và icon của hộp số lượng với dòng trả vật phẩm (`com.g.e.sqie` 1.2.0 chưa giả lập): bản làm lại dùng icon Lệnh bài
  20 × 20.
- Đỉnh chữ tuần: gốc đặt đỉnh chữ cách đỉnh ô 32 (đáy ≈ 42); bản làm lại dùng hộp góc của số lượng (inset 3, cao 17, neo dưới-phải),
  chưa so pixel với ảnh máy.
- `sqdr.a(Batch, sqc, J, x, y, c(y))` (hàm vẽ một ô) chưa giả lập hết: rộng 160 suy từ `sqdr.a` = 160 và ba ô cách 170.
- Ảnh máy có 6 dòng (mã chưa đối chiếu), bảng server đợt này 5 dòng; việc của server, không thuộc client.
## Hộp xác minh Gmail

[project đặt, chủ game 14/12] Server hỏi lúc đăng nhập (game-server/docs/rules/verify.md) thì `EmailVerifyDialog` hiện trên màn Đăng
nhập: khung, tấm tên, nút X của màn Đăng ký, nút xanh lá và cam của màn Đăng nhập (`EmailVerifySpec`, 500 × 388). Gmail lúc đăng ký
chỉ hiện bản đã che. GỬI MÃ đếm ngược "GỬI LẠI (42)"; sáu ô số, gõ đủ thì tự gửi, sai thì xoá để gõ lại. Không đổi được Gmail ở
đây: dòng cuối nhắc liên hệ quản trị viên; chỉ nhắc thì thêm Để sau. Xong thì màn Đăng nhập tự đăng nhập lại. Mock: `login-verify`,
`login-verify-remind`.

## Kho đồ

Cửa sổ của Ngọc Nga trong remake, theo `com.g.u.sqa` của game gốc 1.2.1 (hàm dựng còn là Java, đọc bằng jadx), khung
`com.g.f.sqax`, lưới `com.g.z.sqbt`. Luật và gói: [game-server/docs/rules/stash.md](../../game-server/docs/rules/stash.md).
Đơn vị là stage của game gốc.

| Phần | Ngang | Dọc | Nguồn |
|---|---|---|---|
| Lề trong khung | trên 4, trái phải 16, hàng cuối cao 12 | như ngang | `sqa`: `pad(4,16,0,16)`; `sqax`: khung 20/44/20 |
| Tên khung "Kho đồ", "Hành trang" | `lb-white-16`, màu `sqb.p` 0b1b59, cách khung 4 | như ngang | `sqa` |
| Số ô "16 / 30" | `lb-white-16`, màu `sqb.n` 416cae, neo phải, lùi 4 | như ngang | `sqa`; chữ: `sqa.b3` 0x373e118 |
| Khung Kho đồ | 328 × 270 | 428 × 214, ở trên | `sqa` |
| Khung Hành trang | 378 × 270, bên phải, cách 12 | 428 × 214, ở dưới, cách 8 | `sqa` |
| Ô | 48, cách 2, lề lưới 14, hàng đầu xuống 3 | như ngang | `sqbt`; `sqbt.a()` = 3 ở 0x3b1e0b4 |
| Số cột | (rộng − 28 + 2) / 50: kho 6, túi 7 | 8 và 8 | `sqbt` |
| Ô chưa mở | `slot_locked`, lấp hết hàng cuối | như ngang | `sqbt`: số hàng = n / cột + 1 |
| Nút Sắp xếp | 120 × 40, góc phải dưới, cách 8, `blue-bd-2-16` | như ngang | `sqa` |

Cách dùng:

- Chạm một món mở bảng vật phẩm với nút "Lấy ra" (món trong kho) hay "Cất vào" (món trong túi).
- Món xếp chồng được và có hơn 1 cái thì hỏi số lượng trước (`sqa.a6` 0x3741d80, hộp `com.g.f.sqif`). Remake dùng chung hộp số lượng
  với Gửi thư (`HudQuantityBox`).
- Ô đổi tại chỗ khi server trả lời, chỗ cuộn giữ nguyên.
- Sắp xếp chỉ xếp kho; túi xếp ở cửa sổ Bản thân.

Remake: `StashWindow`, `HudStashSpec`, `RemoteStash`. Mock: `hud-stash`, `hud-stash-withdraw`, `hud-stash-quantity`,
`hud-stash-empty`.

## Khoá đồ

Phần thêm của remake, không có trong game gốc. Luật, việc nào bị chặn và gói: [pin-lock.md](../../game-server/docs/rules/pin-lock.md).

- Nút nằm ngay trước nút Sắp xếp của Hành trang (Bản thân) và của cửa sổ Kho đồ: ổ khoá mở và "Khoá đồ", hay ổ khoá đóng và "Mở khoá" khi
  đang khoá. Server chưa có Khoá đồ thì ẩn. Ổ khoá đóng là `unclassified/lock` của game, hình mở `ui/lock_open` dựng từ nó
  (`design/icon-art/lock_open.py`).
- Đang xem các nút mà hết giờ mở thì hộp chuyển sang hỏi mã. Quản trị viên gỡ khoá thì hộp đang hỏi mã tự đóng. Trả lời muộn của một lệnh
  đã bỏ thì hộp bỏ qua, không đổi bước đang nhập.
- Server chặn một việc vì đồ đang khoá thì hộp nhập mã tự mở, phủ lên cửa sổ đang dùng. Mở xong người chơi bấm lại việc đó; riêng Lấy ra
  của Kho đồ thì hỏi mã trước khi gửi và tự làm tiếp.
- Hộp `PinLockBox`: bốn ô số (sáu ô cho mã trong thư) bên trái, bàn phím số của hộp bên phải (máy tính gõ được bằng phím số), gõ đủ số thì tự gửi. Số vừa gõ hiện 0,7 giây rồi thành
  chấm; mã trong thư không che. Sai thì xoá để gõ lại, báo số lần còn lại; bị chặn thì đếm ngược.
- Đồ đang mở thì hộp có thẻ trạng thái (giờ còn lại, nút Khoá ngay) và ba dòng Tự động khoá, Đổi mã, Bỏ mã. Tự động khoá: chọn Tắt, 15, 30 phút, 1, 2, 4, 8, 12 giờ hay 1 ngày (mức đang
  dùng màu vàng), rồi nhập mã. Đã tắt thì thẻ ghi "Không tự khoá". Nút mũi tên góc trái về bước đầu.
- Quên mã: nhập mã mới hai lần trước, rồi Gửi mã và gõ mã trong thư, để gõ sai mã trong thư không phải đặt lại từ đầu.
- Hộp 484 × 290 giữa màn hình, màn ngang và dọc dùng chung một bố cục; nền sau hộp tối đi.

Remake: `PinLockBox`, `PinLockRow`, `HudPinLockSpec`, `RemotePinLock`. Mock: `hud-pinlock` và `-wrong`, `-blocked`, `-set`, `-open`, `-auto`, `-auto-off`, `-mail`,
`-bag`, `-bag-open`, `-bag-kept`, `-bag-unset`, `-stash`, `-market`.

## Bảo mật

Phần thêm của remake, không có trong game gốc. Luật và gói: [security.md](../../game-server/docs/rules/security.md).

- Mục Bảo mật nằm ngay trước Đăng xuất trong nhóm Hệ thống của menu, icon `unclassified/i-security`. Server chưa có gói Security, hay chế độ
  Offline, thì ẩn.
- Phần Gmail: địa chỉ đã che, Đã xác minh hay Chưa xác minh. Nút Xác minh mở [hộp nhập mã](#hộp-xác-minh-gmail) của màn Đăng nhập, không có
  Để sau; chỉ hiện khi chưa xác minh và máy chủ đang bật xác minh. Nút Đổi Gmail mở trang Tài khoản trên web.
- Phần Đổi mật khẩu: ba ô che chữ, câu báo của server hiện ngay trên nút Lưu. Sai thì giữ chữ đã gõ, đổi xong thì xoá.
- Mất kết nối thì cửa sổ và hộp nhập mã ở lại: người chơi hay sang app Gmail lấy mã, quay lại thì game đã tự nối lại.
- Khung 460 × 384, màn ngang và dọc dùng chung một bố cục.

Remake: `SecurityWindow`, `HudSecuritySpec`, `RemoteSecurity`, `RemoteSecurityHandler`. Mock: `hud-security-menu`, `hud-security` và `-verified`,
`-off`, `-wrong`, `-saved`, `-code`.

## Sự kiện Noel

Phần thêm của remake, không có trong game gốc. Luật và gói: [game-server/docs/rules/snow.md](../../game-server/docs/rules/snow.md).
Khung, thẻ, nút, ô đồ, thanh tiến độ lấy từ các cửa sổ khác; mọi tên, số, công thức, quà do server gửi (SnowInfo), chủ game sửa trong
trang quản trị là cửa sổ đổi theo.

**NPC.** Cây Thông Noel không nằm trong gói Map: `WorldScreen.ApplySnow` đặt nó theo NPC trong SnowInfo khi đang đứng đúng bản đồ, và bỏ
khi sự kiện đóng. Quái cùng nền đất không đi trước NPC: [chừa chỗ](mob-paths.md#chừa-chỗ-cho-npc-sự-kiện). Sau khi chọn dòng của hộp thoại, server gửi SnowInfo có số thẻ thì cửa sổ mở ở thẻ đó.

| Thẻ | Có gì |
|---|---|
| Chế tạo | mỗi loại hộp một khung: số chế được, phí, "Đã chế 99/1.000" (giới hạn cả đợt từ gói SnowLimits, đủ thì đỏ; loại hộp không giới hạn thì không có dòng này), từng nguyên liệu "đang có/cần" (đủ thì xanh, thiếu thì đỏ). Dưới cùng là Hoa Tuyết: nhận một lần mỗi ngày, mua |
| Quà mốc | mỗi loại hộp một bảng "Mốc sử dụng <tên hộp>": hàng nút tên hộp ở trên (chấm đỏ khi bảng đó có quà nhận được; chỉ một bảng thì không có hàng nút), thanh số hộp loại đó đã dùng tới mốc kế, các mốc và quà, nhận từng mốc hay tất cả (Nhận tất cả nhận cả các bảng khác) |
| Người Tuyết | hình lớn dần theo số mốc đã đạt (`ui/snow_stage_0` tới `_4`, đạt hết mới ra hình cuối), số Khối Tuyết đang có, Đắp 1, Đắp hết, các mốc và quà |
| Xếp hạng | người đắp nhiều khối nhất trong đợt (100 người; top 3 có huy chương như BXH), dòng của mình ở đáy (vàng). Mở thẻ là hỏi lại server (SnowRanking); chạm dòng người khác mở Xem thông tin, Quay lại về thẻ này |

- Bốn thẻ trên một hàng (ngang rộng 116; dọc chia đều). Khung 780 × 444 khi ngang, 500 × 720 khi dọc (`HudSnowSpec`). Ngang: hai loại hộp một hàng; dọc: một loại một hàng. Ô quà của một mốc tự
  xuống dòng khi hết chỗ.
- Chế được hơn 1 thì hỏi số lượng, chọn sẵn mức cao nhất (tối đa 1000, và không quá số còn lại của cả đợt). Không đủ đồ vẫn gửi lên, server báo thiếu món nào. Mua Hoa Tuyết
  chọn sẵn 1 bông vì trả bằng Kim.
- Chấm đỏ trên thẻ: còn Hoa Tuyết chưa nhận hôm nay, còn quà mốc chưa nhận.
- Ngày thu dọn: dòng giờ đổi thành hạn dùng nốt đồ, Hoa Tuyết không nhận và không mua được.
- Túi, tiền hay SnowInfo đổi thì vẽ lại, giữ thẻ và chỗ cuộn; đang mở hộp số lượng hay Chi tiết món thì chờ đóng xong mới vẽ. Sự kiện đóng
  thì cửa sổ tự đóng.
- **Tự nhặt** luôn lấy nguyên liệu của sự kiện đang diễn ra, dù ô loại đồ trong Cài đặt đang bỏ (`SnowBoard.Collects`).

Remake: `SnowWindow`, `HudSnowSpec`, `RemoteSnow`, `SnowBoard`. Mock: `hud-snow-craft`, `hud-snow-craft-quantity`,
`hud-snow-craft-cleanup`, `hud-snow-boxes`, `hud-snow-boxes-blue`, `hud-snow-build`, `hud-snow-ranking`; cây thông trên bản đồ: `world:M1+snow=1+x=390+y=640` (thêm `+snowtalk=1` mở hộp thoại).

## Đổi tên, Ngoại hình (1.2.1, `com.g.r`)

Đọc từ `jadx` và code máy của bản 1.2.1 (`captures/apk-1.2.1-vc11`, phần lớn bằng cách chạy hàm trong bộ giả lập JNI). [bin-native]
Trong gốc, Đổi tên trả bằng Thẻ đổi tên (vật phẩm 735), Ngoại hình trả bằng Lượng hay Thẻ đổi ngoại hình; remake trả bằng loại tiền
quản trị chọn nên bỏ ô vật phẩm và nút chọn Lượng / Thẻ.

**Khung** (`com.g.f.sqax`, jadx): cùng khung với "Khung hộp Kỹ năng và Túi đồ" trong battle-ui.md: Dialog "dlg-no-bg", nền
"draw-bg-dlg-white", bốn góc `ui/frame_corner_*` cỡ 36, tấm tên "draw-title-bg" 240 × 24 chữ chelthmbd18, nút đóng "btn-close" 36 × 36.

**Kiểu chữ và màu** (skin 0x2875ccc, `sqb` clinit 0x2767744): `sqe.G` = "lb-regular-14"; `sqe.k` = "tf-18" (chelthm18, 0b1b59, gợi ý
regular16 DARK_GRAY); `sqe.u` / `sqe.v` = "btn-yellow-bd-16" / "btn-gray-bd-16" (chelthmbd16 trắng); `sqb.a` = 666666, `sqb.s` = ff7f00.

**Đổi tên** (`sqm`, rộng 420, nội dung 364): "Tên hiện tại: {tên}" (default, DARK_GRAY); ô nhập 364 × 40 "Nhập tên mới", chỉ nhận
a-z A-Z 0-9; luật "Tên dài {min} - {max} ký tự, chỉ gồm chữ không dấu (a-z, A-Z) và số. Mỗi lần đổi dùng 1 Thẻ đổi tên." (regular14,
`sqb.a`); ô vật phẩm `sqi` 364 × 52; dòng trạng thái (`sqb.s`) "Bạn chưa có Thẻ đổi tên."; nút "Đổi tên" vàng, "Hủy" xám, 120 × 40 cách
12. Hỏi: "Dùng 1 {tên vật phẩm} để đổi tên thành {tên}?". Báo: "Tên mới trùng tên hiện tại", "Tên nhân vật có độ dài từ {min}-{max}
kí tự và chỉ bao gồm a-zA-Z0-9".

**Ô vật phẩm** `sqi` (draw 0x366f680): không có tấm nền; `ui/slot_empty.png` 48 × 48 rồi icon vật phẩm; tên chelthm16 màu 0b1b59 ở
x + 58; "Đang có: N" regular16, DARK_GRAY khi N ≥ 1, fe0000 khi 0.

**Dòng tiền** `sqj` (draw 0x3675528): chữ regular16; nhãn bên trái DARK_GRAY ("Giá:", "Lượng đang có:"); icon `m-gold` ở mép phải;
số (dấu chấm ngăn nghìn) kết thúc cách icon 4, màu `sqb.s` ở dòng giá và DARK_GRAY ở dòng đang có; cao = max(chữ, icon) + 4.

**Ngoại hình** (`sqa`): hình `sqf` 170 × 200; bên phải (ngang, cột 360) hay bên dưới (dọc, cột 400) là bốn hàng nhãn 100 × 36: Kiểu tóc
(mũi tên `sqee`), Màu tóc (`squ`), Khuôn mặt (`sqee`), Màu da (`squ`); nhãn hàng màu có dòng thứ hai là tên màu đang chọn. Dưới là
câu giá từng phần, nút chọn Lượng / Thẻ (chỉ hiện khi có Thẻ), hai dòng `sqj`, nút "Mặc định" xám và "Lưu" vàng. Hỏi: "Lưu ngoại hình
mới với giá {n} Lượng?" hay "Lưu ngoại hình mới, dùng 1 Thẻ đổi ngoại hình?".

**Dãy ô màu** `squ` (draw 0x369e9cc): ô 36, cách 8, bước 44; số cột = max(1, (rộng + 8) / 44) (0x3699c34), ô thứ i ở x + 4 + (i mod
cột) × 44, hàng trên xuống. Có ảnh (`pe_swatch*`, chỉ có trên máy thật): đĩa màu ⌀30, vành `pe_swatch` 36, ô đang chọn `pe_swatch_sel`
44, màu đang lưu thêm `pe_swatch_lock` 16. Không có ảnh: ô đang chọn đĩa ⌀42 màu (1; 0,85; 0,3), rồi đĩa ⌀34 màu (0,17; 0,06; 0), rồi
đĩa màu ⌀28. Đĩa là ảnh tròn trắng 64 × 64 tự tạo (0x369c21c). Chạm: tính khi nhấc tay, lệch quá 4 thì bỏ.

**Màu của ô** (`com.mh.ad.sqf.a(sqeh, loại)` 0x22d9104): xếp bảng màu theo độ sáng (299R + 587G + 114B) / 1000; tóc (loại 0) lấy
trung bình từng kênh của (n + 1) / 2 màu tối nhất; da bỏ các màu sáng hơn 225 (giữ ít nhất một) rồi lấy trung bình; bảng rỗng 808080.

**Hình** `sqf` (draw 0x363897c): bệ `stone` 96 × 32 ở (x + 37, y + 162), bóng chân 99099, rồi nhân vật giữa x + 85, chân dưới đỉnh bệ 5.
Nhân vật là bản sao hồ sơ của chính người chơi (`sqa.a` 0x365d564), đặt cờ ẩn nón, thay tóc, mặt, da đang chọn; áo và vũ khí lấy từ đồ
đang mặc. Mỗi 0,04 s một bước hoạt hình, không đổi động tác, không nhận chạm.

**Còn mở:** ảnh `pe_swatch*` chưa lấy về; hình có vẽ cánh và cải trang hay không; lúc nào hiện "Giá đã đổi, hãy mở lại" (`sqk`);
chiều y của các lệnh vẽ trong `sqj`, `sqi` (giả định y lên); `sqee`, `sqed` chưa đọc.

Remake: `RenameWindow`, `LookWindow`, `ProfileParts`, `HudProfileSpec`, `LookSwatch` (games/README.md#đổi-tên-ngoại-hình).
