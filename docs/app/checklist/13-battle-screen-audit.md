# 13. Rà màn trận: vị trí, hoạt ảnh, hộp thoại (02/12/2026)

Đợt rà toàn màn trận, chỉ so với binary (`libgdx-flashds.so` 1.1.2 + jadx), không dùng ảnh chụp làm chuẩn.

- **Cách chạy:** Codex Terra rà 4 vùng:
  - A: bố cục tĩnh;
  - B: hoạt ảnh bàn cờ;
  - C: nhân vật, đòn, kỹ năng, số;
  - D: vào trận, VS, đồng hồ, hết trận, hộp thoại.
- **Đợt rà chưa xong:** Codex hết lượt và người dùng dừng giữa chừng. Mọi vùng đều còn mục chưa xét. Đề bài và báo cáo dở nằm trong `captures/evidence-audit-battle/cx/`.
- **Khi rà tiếp:** đọc `common.md`, `A.md`, `B.md`, `C.md`, `D1.md`, `D2.md` trong thư mục đó. Mục nào đã có ở đây thì không rà lại.

Cột "Ai đọc":
- **Codex:** chỉ Codex đọc. Phải REA lại trước khi sửa.
- **Claude:** đã tự đọc lại ở địa chỉ ghi kèm.

## Hết trận (REA hai bên 02/12, nhánh `fix-battle-result`)

Đầu vào: `captures/evidence-battle-end/result/report.md` (Claude), `captures/evidence-battle-end/result-blind/out.md` (REA mù), giả lập
lại trong `captures/evidence-battle-end/fix-result/`. Bảng đầy đủ: [Hết trận: dòng thời gian](../battle-screen.md#hết-trận-dòng-thời-gian),
[Banner thắng/thua](../battle-screen.md#banner-thắngthua). Mục này thay dòng ❓ "Banner thắng/thua, màn kết quả, về bản đồ" ở dưới.

| # | Phần | Remake trước | Game | Ai đọc | Trạng thái |
|---|---|---|---|---|---|
| E1 | Chờ trước banner | banner ngay tick lấy kết quả cuối | `d(9)`: E = 30, banner ở T+31 | Claude + mù: 0x14c7c24, 0x14b4000 | **đã sửa** (`PauseTicks` 30) |
| E2 | Banner và rời trận | chờ 51 rồi 15 (rời ở tick 68) | 51 của `sqdt.a` bị `d(16)` đè, E = 15; rời ở T+47 | Claude + mù: 0x14c83a8 | **đã sửa** |
| E3 | Nhịp bước của hình | 1 bước mỗi tick (banner, người, thanh, tia, hiệu ứng) | `sqmx.j` gọi `A()` × `sqjv.a()` = 1, 2, 1, 2 | Claude + mù + giả lập lại `j37`, `jv.py` | **đã sửa** (`StepPacer`, `BattleStage.Advance`) |
| E4 | Tư thế người thua | `Die()` lúc áp kết quả cuối, theo máu | `sqll.h(won)` ở T+31, theo `won` | Claude + mù: 0x11fe9d0 | **đã sửa** (`ShowEnd`) |
| E5 | Chờ hai người rảnh | lấy kết quả cuối khi người còn chạy | `sqnc.w()` chờ `sqa.f()` cả hai: `r == 0 || r == 6` (Claude ghi `r == 0`: thiếu) | giả lập `fix-result/sqa_f.py`: chỉ 0 và 6 | **đã sửa** (`FighterMotion.Settled`) |
| E6 | Hộp đang mở | không đóng | `d(9)` ẩn `sqv` (Kỹ năng), `sqm` (Túi đồ); ẩn gợi ý, con trỏ | Claude + mù | **đã sửa** (hộp Chat, Cài đặt, Đầu hàng giữ nguyên) |
| E9 | Góc banner thắng | y 202,5 | (448, 203): nửa chia nguyên | Claude + mù: `sqdr.a8` 0xacfbbc | **đã sửa** |
| E10 | Hiệu ứng lúc hết trận | không xoá | `sqmx.c(true)` xoá G `sqdc`, F `sqel`, I `sqld`, H `sqc` | Claude: `c91` 0x149c2f4, `tst w21` 0x149cd54 | **đã sửa** (nổ `sqke` con của H chưa xoá theo) |
| E11 | Quái < 5 động tác | luôn vào Down | `sqea`/`sqed.d()`: `b(4)` khi ≥ 5 | Claude + mù: 0xb2d85c | **đã sửa** |
| Dữ liệu | Gói hết trận | chỉ `End`, `Won` | won, w (EXP), y (tiền), x, n, n cặp; `sqdn.k = won ? w − x : 0` | Claude: `sqpv.a53` 0x18cdac4, thanh ghi đọc → ô | **đã thêm** (`BattleMessages.Reward`, dùng chung với hộp thưởng) |
| E7 | Hộp thưởng `sqdn` | không có | trên bản đồ sau trận | — | có ở main (`ResultDialogView`), lấy số từ `Flow.Reward`; sửa theo REA hai bên ở [Hộp thưởng](#hộp-thưởng-rea-hai-bên-0212-nhánh-fix-reward) |
| E8 | Về bản đồ | dựng lại bản đồ tại chỗ | `c2s/11`, chờ dữ liệu bản đồ | — | giữ cách remake, rời ở T+47 |
| R1 | Hai mô hình gói hết trận | nhánh này có `BattleReward` riêng (`Exp`, `Money`, `X`, `A`, `B`) song song với `BattleReward` của hộp thưởng | một mô hình: `sqdn` đọc `k, l, m, n, o, p, q` từ `a48` | rebase 02/12 | **đã gộp** vào `BattleReward` của `BattleResult.cs` (`Bonus` = x, `Extra` = z, `From`/`To`), thêm `Read`, `Gain`; `BattleController.Reward` = `Flow.Reward` (lấy lúc T) |
| R2 | `z` của gói | REA mù: `z = sz.c` | `z = 0` (`stur wzr` 0x18cf330); `seq` vào `sqsz.c` qua hàm dựng | giả lập lại `pv.py` seq 0/55, `w69.py` | **khớp** (`Extra` = 0) |
| R3 | Hộp đóng ở T | đóng hộp theo tên | `sqaf.dispose` 0x7744f0 chỉ đóng hộp họ `sqfg` (`c` và ngăn `h`); `d(9)` ẩn `sqv`, `sqm` | trace `sqaf_dispose` | **đã sửa**: dùng `_pick` + `Ended`/`DialogsHidden` của main, bỏ so tên |
| R4 | Phần mới của main theo nhịp | — | `o.sqc`, `sqex`, `sqdp`, `sqel`, `sqch`, `o.sqd` mỗi tick; thú cưng `z.sqc` trong `sqeb.a_` (0xb59458) ← `A()` | trace `j37`, `A38`, `sqeb_a_14` | **khớp** ([bảng](../battle-screen.md#nhịp-bước-của-hình-sqjv)) |
| R5 | Đầu hàng lúc chờ rảnh | — | nút còn bật tới destroyall (q ≠ 0) | `sqdk.a(ZZI)` 0x3816390 | **khớp** (`Surrender` chỉ chặn khi `_left`) |
| R6 | Chờ của kỹ năng | `CastWait` = 20 cố định | `E = sqjv.a(max(a74, m) + 10)`; `a74` theo mã (bảng ở [battle-skills](../battle-skills.md#chờ-sau-kỹ-năng-sqnca46)); `m` = 16 chỉ với 1008 | `sqnc.a46` 0x1532b90, 0x1532f3c, 0x1533364; `m`: 0x1529a54, 0x152e2ec → 0x1530024; `a74` giả lập (`a74ret`) | **đã sửa** (`BattleFlow.CastWait`, `SkillPlan.Wait`, nhánh `fix-area-c`) |

## Vùng A: bố cục tĩnh và khung hộp (REA Claude r2 02/12, nhánh `fix-area-a`)

Đầu vào: `captures/evidence-audit-battle/r2/A-claude/report.md` (script `s/`, trace `jni/`). Mỗi giá trị đọc lại trước khi sửa
(trace JNI, disassembly, giả lập `panel.py`/`hpfill.py`, jadx `sqeu`/`sqbq`). Diff: `captures/evidence-audit-battle/r2/fix-area-a.diff`;
mock: `captures/evidence-audit-battle/r2/mock-a/`.

| # | Phần | Remake trước | Game | Kiểm lại | Trạng thái |
|---|---|---|---|---|---|
| A1 | Khung Kỹ năng/Túi đồ | cao ô + 64, ô từ +44, tấm từ −5 | REA đọc ô + 46, ô từ 26, tấm −14; **sai**: hàng `padTop(−58)` của tấm 40 cao `max(0, −18)` = 0 (`Table.computeSize`), tấm giữa chỗ 58 → **ô + 64, ô từ 44, tấm −5** (Frida treewalk trên `sqba` cùng code đo đúng vậy) | `fsub` 0x2854834, 0x28834e4; `sqiu` 0x2d29fac; jadx `Table.java:259–261`; [hàng padTop âm](../battle-ui.md#hàng-có-padtop-âm) | sửa ở 574bbb92 theo REA, **sửa lại** ở `fix-area-a2` về ô + 64 ([bảng](../battle-ui.md#khung-hộp-kỹ-năng-và-túi-đồ)) |
| A2 | Nền Chat | `panel_dialog_white` | `window_bg` (WindowStyle `default`, 30 mỗi phía) | jadx `super("", skin, "default")`, skin 0x2684898…0x2684fc4 | **đã sửa** |
| A3 | Cỡ Chat | 630 × 139 tại (219, 331), nhãn 22 giữa | **636 × 143 tại (216, 327)**, lề 21 / 15, nhãn 20 căn trái | jadx `add(table)`, `pad(10)`, `table.pad(5)`; `gdx_layout.py` chelthm 18 → 20 | **đã sửa** ([bảng](../battle-ui.md#vị-trí-từng-phần-chat-trong-trận)) |
| A4 | Đặt giữa theo dọc | `(500 − h)/2` | giữa vùng 494 cách đáy 6 (hàng `buttonTable` rỗng, `space(6)`), sàn y lên: Kỹ năng đỉnh 104, Túi đồ 115 (sau khi sửa lại A1) | `sqat.a12` `setBounds(0, 0, W, H)` 0x28f8db0, `padTop(squ.e())` | **đã sửa**; x cũng lấy sàn `⌊(W − w)/2⌋` |
| A5 | Cài đặt trận | lề 12, cột 272, nội dung từ 30, dưới 12 | lề **20/20/44/20**, cột **256**, ô rung `padBottom 8`, dưới **20**; hàng tiêu đề cao 0 nên nội dung từ **48** (không phải 34), tấm ở **−3** | jadx `sqeu.<init>`; [hàng padTop âm](../battle-ui.md#hàng-có-padtop-âm) | **đã sửa** (34 → 48, −10 → −3 ở `fix-area-a2`, [bảng](../battle-ui.md#vị-trí-từng-phần-cài-đặt-trận)) |
| A5b | Mốc min/max dưới thanh trượt | ở x hàng + 36, hai nửa 100, thấp hơn 6 | bảng mốc `width(200).padLeft(0).padTop(−6).padBottom(4)` ở x hàng: min căn trái ở 12, max căn phải ở 212; đỉnh = đáy thanh − 6 | `sqah.a1` 0x30cd428, giả lập `sqah_row.py` (verifier), chạy lại 02/12 | **đã sửa** (`fix-area-a2`) |
| A5c | Cao các hàng `sqah` | nhãn 22, mốc 15, +4 riêng | nhãn `default` = chelthm14 đậm 0b1b59 (skin 0x267ac0c…0x267b494) cao **16**; mốc `lb-regular-14` + màu 5a6a80 (`sqah.a(String)` 0x30d3acc, clinit 0x30db47c) cao **15**; 4 là `padBottom` của mốc: hàng = 16 + 44 + 13 = **73** | `gdx_layout.py font` chelthm / chelthm_regular 14 | **đã sửa** (`fix-area-a2`) |
| A9 | Tấm tiêu đề Cẩm nang / Bảo Điển (bản đồ) | 234 × 34 ở y 3 / 230 × 30 ở (418, 5,5) | 240 × 40 ở **(414, 0)**: `sqiu` luôn cao 40 (0x2d2a5f8), `sqbw`/`sqr` truyền 240; hàng `height(44).padTop(−4)` cao 40, bảng dời 2 | jadx `sqbw`, `sqr`; ảnh p20: viền 415,7…652,3 × 1,4…38 | **đã sửa** (mock: viền 415,7…652,3 × 1,4…38, trùng p20); hai cột Cẩm nang: Java 86, remake giữ 84 vì ảnh nền cột còn mở có mép 2 |
| A10 | Các chỗ khác dùng `draw-title-bg` | — | `sqba`, `sqdi` (Chợ trời), `sqcx` (Hòm thư): tấm −5; `sqfn`: như Cẩm nang; `sqa`, `sqcl`: tấm không được add | jadx, trace `sqdi.c1` 0x2aac12c | **khớp** remake ([bảng](../hud-windows.md#khung-chung-nhóm-a)); Đặc quyền chưa có cửa sổ |
| A6 | Thanh máu | ảnh giãn thẳng | 9 mảnh `sql(…, 6, 6, 0, 0)` tại `(x + 15, y + 32, w, 12)` | 0x1cbbc88, 0x1c9a960; giả lập `panel.py` | **đã sửa** ([bảng](../battle-screen.md#thanh-máu-và-lớp-thưởng)) |
| A7 | Lề tấm tiêu đề | (20, 20, 8, 8) | NinePatch **(24, 24, 20, 20)** | `mov w8, 0x18; mov w9, 0x14` 0x2686dd0, `NinePatch.<init>(TextureRegion;IIII)` 0x2686f24 | **đã sửa**; `HudFrameSpec.Dialog.PlateSlice` dùng chung nên các cửa sổ HUD bản đồ (Guide, BaoDien, Market, HudWindows) cũng đổi |
| A8 | Lớp máu thưởng | một lớp | `P ≥ 1`: `f[min(4, P) − 1]` 177 rồi `f[min(4, P)]` rộng w; lớp trên chỉ khi w > 0 | giả lập `hpfill.py` thêm w = 0; `P` = `sqoy.c` (0x11e3308), hàm dựng `sqll` gửi `sqce.d()` | **đã sửa** cách vẽ; remake chưa có nguồn `P` → `Fighter.HpBonus` = 0 |

## Vùng B: hoạt ảnh bàn (REA Claude r2 02/12, nhánh `fix-area-b`)

Đầu vào: `captures/evidence-audit-battle/r2/B-claude/report.md`; giả lập lại và trace trong `captures/evidence-audit-battle/r2/fix-area-b/`
(`d_all.py`, `ex4.py`…`ex7.py`, `swap.py`, `ckswap.py`, `st1.py`, `a25.py`, `a50*.py`, `w69.py`, `jni/`, mock `mock/b03-arrow*.png`).

| # | Phần | Remake trước | Game | Ai đọc | Trạng thái |
|---|---|---|---|---|---|
| B1 | Viên cờ trong trạng thái kỹ năng | `BoardView.Step` một lần mỗi tick, cùng con trỏ, chớp, gợi ý | `sqmx.N` đúng chỉ trong trạng thái 11 (`d(s)` gọi `sqmx.a(s == 11)` 0x14cb5e0 ở mọi nhánh; `a(Z)` 0x140d24c chỉ ghi `N`): `sqbl.a_` chạy n = `sqjv.a()` lần (một lần gọi `M.a()` 0x13fec1c cho cả viên và `A()`); con trỏ, chớp, gợi ý một lần | Claude: `mxj.py`, `d_all.py`, `a45` 0x1528258 | **đã sửa**: `BattleFlow.PacedPieces` (`State == Skill` = 11), `BattleStage.Step(paced)`, `BoardView.StepPieces`/`StepMarks`; [doc](../battle-screen.md#viên-cờ-trong-trạng-thái-kỹ-năng) |
| B2 | Mũi tên con trỏ (`sqex` trạng thái 1) | xoay lệch 90°, lệch 8/9 của gợi ý, bộ đếm chạy mỗi tick | khung 0 của `9241`/`9244`, lệch/phép/neo theo hướng (trái (−14/−15, +1) 6/10; phải (+15/+16, −2) 5/6; lên (0, −17/−18) 0/33; xuống (0, +18/+19) 3/17); `e` tăng ở trạng thái 1 và 3 (cả tick tới nơi), đứng ở 0, 2, 4; chỉ `d(x, y)` đặt lại (0xc003f0) | Claude: `ex4.py`…`ex7.py` | **đã sửa**: `BoardView.ArrowAt`, `BattleBoardSpec.Cursor.Arrow*`, vẽ bằng `DrawRegion.Place`; `Deselect` dừng lướt. Chế độ `sqmb.g == 1` (con trỏ giữ qua trạng thái) remake không có; [doc](../battle-screen.md#mũi-tên-con-trỏ-sqex) |
| B3 | Âm khi tráo | `board_swap` mỗi lần tráo | không âm: giả lập `a(IIIIZ)`, `d(1)`, `sqbl.a5`, `sqck.a5`/`b_`, tick trạng thái 1; chuỗi `board_swap` chỉ trong bảng `sqfp` | Claude | **đã sửa** (bỏ `SoundSwap`); [doc](../battle-screen.md#tráo-không-có-âm) |
| B4 | Con trỏ đầu lượt (`sqnc.u()`) | không có | loại `sqsz.d == 9` → `sqnc.f(sqsz)` → `u()` khi `sqsz.e`; `sqsz.e` = `flags[3]` của `s2c/19` khi chưa hết trận (0x18c8a68) | Claude: `w69.py`, `a50.py` | ✅ (REA tĩnh 03/12): loại 9 chỉ do `s2c/1261` dựng: `sqjt.a` 0x10371dc (u8, i32, u8, chuỗi) → `sqqf` 0x17c8f24 → `sqnc.a59` `new sqsz(seq, 9)` 0x15453c4, `e = sqjt.b(c)`. Không gói 1261 nào trong các bản bắt; remake không có gói này nên không vẽ (lúc server gửi: measure-todo TR6) |
| B5 | Thứ tự đối số `sqex.a(III)` | doc ghi `(x, y, f)` | `(bit hướng, x, y)` (`a10` 0xbff6d8) | Claude | **đã sửa** doc |

Kiểm: EditMode 791 (784 qua, 0 lỗi, 7 bỏ qua), thêm `Tests/EditMode/BoardPaceArrowTests.cs` (5 test) và 2 test trong `BattleFlowTests`. Mock `b03-arrow:150:0…3`, `b03-arrow-far:150:0`, `b03-arrow-theirs:150:3` trong `captures/evidence-audit-battle/r2/fix-area-b/mock/`.

## Lệch (❌)

| # | Phần | Remake trước | Game | Ai đọc | Trạng thái |
|---|---|---|---|---|---|
| 1 | Vị trí số trên đồng hồ | đỉnh số `B − 14` (theo tâm cả đĩa), đĩa `B − 39,5` | đĩa `round(B − 39,5)` = `B − 39`; đỉnh số `round(pT + 46,7 − 14)` = `B − 6`, tức số nằm giữa **vòng tròn** (thấp hơn tâm đĩa 7,2 vì mái) | Claude: 0xa0b6c4…0xa0b6ec, 0xa082c4…0xa082dc, 0xa0799c | **đã sửa** (`fix-battle-ui`) |
| 2 | Làm tròn số giây | `round(rem/1000)` | làm tròn **lên**: `rem/1000 + (rem mod 1000 ≠ 0)` | Claude: `sqcz.a_` 0xa0d14c…0xa0d29c | **đã sửa** |
| 3 | Lúc số chuyển đỏ | đỏ khi số (làm tròn gần) < 6, tức từ 5,5 s | `s < 6` trên số đã làm tròn lên, tức từ **≤ 5000 ms** | Claude: 0xa0ae88, `o.sqf.a(J)Z` 0x1cba590 | **đã sửa** (theo mục 2) |
| 4 | Panel bảng VS trượt vào | bước 8, 7, rồi kẹp 5: dừng ở x 364 / 404 | Codex ghi bước 8, 7, 6 → 365 / 403: **sai**. Giả lập `sqdm.h3` 0xa5f680: `v` 20 → 12 → 5 → 0, `w` 8 → 7 → 6, bước cuối kẹp còn 5, dừng 364 / 404 | Claude: `r2/C-claude/emu/vs5.py` | **khớp** (remake đúng, không sửa) |
| 5 | Mở ô chat trong trận | ô nhập không được chọn sẵn | `Stage.setKeyboardFocus(ô chat)` | Codex: 0x29bf858 | chờ REA |
| 6 | Kéo giãn viên rơi khi đúng nửa | `Math.Round` (làm tròn về số chẵn) | Java `Math.round` (nửa làm tròn lên), 0x97c258 | Codex: `sqck.c` 0x97c168…0x97c348 | chờ REA (lệch 0,06 điểm ảnh) |
| 7 | Khung đứng đầu của nhân vật | luôn khung 0 | `nextInt(18)` | Codex + Claude | **đã sửa** (da1d950d) |
| 8 | Rung máy khi đòn mạnh | một lần `Handheld.Vibrate()` | 4 nhịp (120, 255), (60, 179), (60, 115), (60, 64) | Codex + Claude | **đã sửa** (da1d950d) |
| 9 | Hộp Đầu hàng | `UiKit.Confirm`: "Chú ý", "Có"/"Không", nền tối 0,45, khung 758 × 167, nút 117 × 40 | `com.g.e.sqam`: không tiêu đề, không tối nền, "OK"/"Hủy", `window_bg` 636 × max(100, L + 82) tại (216, 200), lời regular16 đen 600 × 17, OK 148 × 36 tại 386, Hủy 134 × 36 tại 554, ←/→/ENTER | Claude + REA mù: 0x1512470, `sqam.a3` 0x28e30c0, [bảng](../battle-screen.md#hộp-đầu-hàng) | **đã sửa** (`fix-battle-end`) |
| 10 | Rộng nút OK/Hủy | 100 (cả hai REA trước suy ra) | `max(100, pref + 24)` với pref ≥ bề rộng ảnh nền (124 / 110) → 148 / 134 | Claude: `Button.getPrefWidth`, `NinePatchDrawable.setPatch`, Frida cỡ ảnh | **đã sửa** |
| 11 | Thứ tự khi bấm OK | `Surrender()` của nguồn trận rồi mới `Leave()` | dỡ trận (exitGame, `c2s/11`) rồi mới `c2s/40` | Claude + REA mù: `sqnd.run` 0x14a4484 | **đã sửa** |
| 12 | Lúc nút trong trận chạy | `Button.onClick` (nhả tay) | touchDown: `sqae.touchDown` → `sqad.a(sqad,I)` 0x367fc30 → `sqad.a1` | Claude: `a16` 0x36930c8 | **đã sửa** (`Hu.Down`) |
| 13 | Bật/tắt nút | Kỹ năng/Túi đồ bật cả lượt mình; Đầu hàng không bao giờ tắt, không chạy khi `Finished` | q mỗi khung (`sqdk.a(ZZI)` 0x3816390): Kỹ năng/Túi đồ chỉ bật ở q 2 (trạng thái 8, lượt mình, `!A`); Đầu hàng tắt chỉ ở q 0 (dỡ trận), vẫn bật lúc banner hết trận; toast chỉ khi q 1 | Claude: 0x38166d8, 0x36828b0, `sqnc.A` 0x154e394 / 0x152650c | **đã sửa** |

## Vùng C + D còn lại (REA Claude r2 02/12, nhánh `fix-area-c`)

Đầu vào: `captures/evidence-audit-battle/r2/C-claude/report.md` (giả lập trong `emu/`, `forkA/`, `forkB/`); phân xử thêm trong
`captures/evidence-audit-battle/r2/fix-c/`. Diff: `captures/evidence-audit-battle/r2/fix-area-c.diff`.

| # | Phần | Remake trước | Game | Ai đọc | Trạng thái |
|---|---|---|---|---|---|
| C1 | Chờ sau kỹ năng | 20 tick mọi mã | xem R6 | Claude + giả lập | **đã sửa** |
| C2 | Đời chữ Xí Hụt / Đỡ đòn / Hồi sinh | 10 bước | `p.a(20)`: hiện `e` = 0…20, bay lên 1 mỗi bước | Claude: `sqpr.a1` 0x17bd9fc, giả lập `forkA/nn.py` | **đã sửa** (`TextTicks` 20) |
| C3 | Nhịp đập đồng hồ | chỉ phóng số | phóng cả đĩa và số quanh `(A, B)` | Claude: `a10` 0xa09418…0xa0974c, giả lập `emu/clock.py` (≥ 6 s không ma trận) | **đã sửa** (`ClockView` phóng nút gốc) |
| C4 | Neo chữ ảnh | tính lại từ người mỗi khung | ghi một lần lúc đặt: `(G.d_ + G.m/2, G.l + 20)` | Claude: `sqpr.a5` 0x17be454, `sqnn.a3` 0x169cd38 | **đã sửa** (`FighterText`) |
| C5 | Neo số sát thương | cố định lúc tạo | tính lại mỗi lần vẽ từ người: `(d_ + m/2, l − e)` | Claude: `sqeu.a4` 0xbe8d38, giả lập `forkA/eu.py spr` | **đã sửa** (`EffectsLayer.Damage` nhận hàm, `BattleNumbers.Anchor`) |
| C6 | Chân dung trong hộp VS | `29 + 4 − C/2`, `46 − D/2` | `(58 − C)/2 + 4`, `(92 − D)/2` chia nguyên; quái + 3 sau | giả lập lại `emu/vsdraw.py` với C×D 84×81 → y 177 (remake cũ 178), 57×83 → x 372 (cũ 373) | **đã sửa** (`VsDialogModel.PortraitX/Y`) |
| C7 | Chữ chờ chữ cũ | luôn thay | Xí Hụt (người, quái), Đỡ đòn chỉ khi `!p.b()`; Hồi sinh (`sqa.a18` 0x6d9cc8) luôn thay | giả lập `fix-c/guard.py`; trace `fix-c/sqa_a18` | **đã sửa** |
| C8 | Tắt "Đang đợi đối thủ!" | mỗi lần đổi lượt | chỉ trong nhánh biển lượt (`Q ≠ j`, `g ∉ {1, 9}`) | Claude: `sqmx.f33` 0x13f6ad8 | **đã sửa** |
| C9 | Nửa neo hiệu ứng | `w / 2` số thực | chia nguyên (`sdiv` 0xb1159c, `asr` 0xb1162c/0xb11764); 1007 `A = x − C/2` | Claude: 0x16c5b70 | **đã sửa** (`SheetView.Origin`, `SkillEffect` Drop) |

## Chưa rõ (❓)

| Phần | Đã biết | Còn thiếu |
|---|---|---|
| Nguồn thời gian của đồng hồ | game: giờ hệ thống (`currentTimeMillis`); remake: đếm tick | Chỉ lệch khi khung hình bỏ bước. Chưa quyết định có đổi không |
| Độ dài lượt | `sqnc.g(n)` 0x1535000 gán `sqcz.a = n × 1000`; số 15000 trong hàm dựng chỉ là giá trị đầu. Codex ghi "15 s" là sai | ✅ (REA tĩnh 03/12): hai lời gọi `g(I)` ở 0x14afaec/0x1574954 là `sqce.g`; `n` = byte lượt của `s2c/22` → `sqmb.p` (`com.f.sqa.a46` 0x24d8be8) → hàm dựng `sqnc` gọi `g(sqmb.p)` (jadx `sqnc.java:197`); 9 gói đã bắt: 30. Remake `BattleStart.TurnSeconds` |
| Điểm A/B của viên cờ | remake: tâm ô; game: góc ô (0x809844…0x809850) | Neo vẽ của viên: chưa chắc có lệch trên màn |
| Banner thắng/thua, màn kết quả, về bản đồ | `text_win`/`text_lose` (`sqmx.java:159–169`) | ✅: đã giải ở [Hết trận](#hết-trận-rea-hai-bên-0212-nhánh-fix-battle-result) (bảng khung, vị trí, 16 tick) |
| Lưới hộp Kỹ năng căn ngang (`sqex.draw`), làm tròn hàng biểu tượng trạng thái nhiều ô, HP "hp/max" và nút `i-rank` (`sqmb.q`) | vùng A đã sửa khung ([trên](#vùng-a-bố-cục-tĩnh-và-khung-hộp-rea-claude-r2-0212-nhánh-fix-area-a)) | ❓ của báo cáo A-claude; riêng `i-rank` (03/12): `sqmb.q` = byte `q` sau byte lượt của `s2c/22` (0x18b14d8), 1 ở trận Bạch Hổ, remake chưa có nút ([03 #35](03-battle-board.md#còn-mở)) |
| Nghĩa `sqsz.d ∈ {3, 4, 5}` và `sqsz.H` trong `sqnc.A` | `A = e && d ∈ {3,4,5} && !H && g ∈ {0,2}`, `e` = cờ thắng của `s2c/19` | Đọc bộ dựng `sqsz` theo từng gói. 03/12: `d` 0/2 là tráo (gói lượt), 9 là `s2c/1261` (`sqnc.a59`); 3/4/5 chưa gỡ |
| Chế độ xem trận (q 3) | "Thoát", ẩn Kỹ năng/Túi đồ, `c2s/49` | Remake 05/12: WatchStart kiểu 9, Thoát gửi WatchLeave ([arena.md](../../../game-server/docs/rules/arena.md#xem-trận)); các nhánh `== 9` khác của `sqmx`/`sqnc` chưa so |
| Gói `c2s/40` qua mạng | remake chỉ có `OfflineBattleSource.Surrender` | Nguồn trận mạng |
| Vùng A, B, C | Codex mới rà một phần | Các mục còn lại trong `A.md`, `B.md`, `C.md` |

## Khớp (✅)

| Phần | Giá trị | Địa chỉ |
|---|---|---|
| Vị trí đĩa đồng hồ | như bảng bố cục ([battle-screen.md](../battle-screen.md#đồng-hồ-lượt)); mock so với `s0.png` khớp | `sqmx.z36` 0x13fc288 |
| Vùng cuộn hộp Kỹ năng | 300×222 | 0x2884e74, 0x2885000 |
| Vùng cuộn hộp Túi đồ | 323×200 | 0x2854e48…0x2854e54, 0x2854fd8 |
| Nút đóng hộp Kỹ năng/Túi đồ | đóng ngay, không hoạt ảnh (`hide(null)`) | 0x2890f34, 0x285ec40 |
| Chữ hộp Đầu hàng | "Bạn muốn thoát khỏi trận đấu", "OK", "Hủy" (hộp "Chú ý"/"Có"/"Không" ở 0x150ff54 là mã 11111 của menu cũ) | 0x1512470, 0x28e2fd0 |
| Trận chạy tiếp dưới hộp Đầu hàng | `sqmb.e_()` không xét hộp; remake `StepTicks` chạy tiếp | 0x1308dcc |
| Hủy / không hoạt ảnh / chạm ngoài | `hide(null)`; `show(stage, null)`; modal | 0x28e75b0, 0x28e5c44 |

## Hộp thưởng (REA hai bên 02/12, nhánh `fix-reward`)

Đầu vào: `captures/evidence-battle-end/reward/report.md` (Claude), `captures/evidence-battle-end/reward-blind/out.md` (REA mù); giả lập lại
và trace trong `captures/evidence-battle-end/fix-reward/` (`run_*.py`, `jni/`, `b_long.out`). Bảng đủ: [Hộp kết quả sau trận](../battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn).

| # | Phần | Remake trước | Game | Ai đọc | Trạng thái |
|---|---|---|---|---|---|
| T1 | Số ba dòng | luôn `"+" + n` | `n ≥ 1` "+N", 0 "   0" (3 dấu cách), âm "-N" | Claude + mù: `sqdn.d` 0xa9ee34 | **đã sửa** (`ResultText.Row`) |
| T2 | Nút "Đóng" | nút con của hộp, ảnh không đổi khi bấm | nút lệnh `com.g.t.sqag.a` của HUD bản đồ, đổi nhãn bởi `sqlf.D` (0x113b928, 0x113bfb0, 0x113c324); `btn_blue` / `btn_blue_pressed` lề 14, 140 × 42, `x = (int)((W − 140)·0,5)`, đáy 20 hay `272 + R` khi dọc; chữ chelthm16 trắng, bấm thấp 2; bắn khi nhả trong ô | Claude + mù; `Q`, `R` tự giải 02/12: `sqo.g` = chế độ dọc, `R = max(0, round(H·60/889) − 60)` (0x36a1db8, 0x36a2040) | **đã sửa** (`HudActionButton` trong `HudControls`, `WorldScreen.ShowResult`) |
| T3 | Đóng hộp | chỉ huỷ hộp | `sqlf.d(−1, 113)` 0x113f2d4: `sqir.s = false`, trả nút HUD, `sqaf.e(−241219)`, `v()` (xoá phím `sqcf.b()` + `sqfr.d()`, kiểm nhiệm vụ), `!B` → `E()` + `c2s/31` khi đổi cấp, `sqir.x()`, `sqdn.i()` | Claude + mù; `v`, `E`, `sqir.x` giả lập 02/12 | **đã sửa** phần làm được (trả nút, đóng hộp, `ReleaseKeys`); `c2s/31`, nhiệm vụ, "Bạn nhận được" còn mở |
| T4 | Thanh 3 quấn khi max ≤ 0 | không quấn (`PointsMax >= 1`) | Claude: quấn không chặn; mù: không quấn | **giả lập phân xử**: `cmp w8, 1; b.lt` 0xaa9660, `O` = 0 / −5 không quấn | **khớp** (giữ) |
| T5 | HP max = 0, thanh 3 max = 0 | thanh rỗng, chữ vẫn hiện | `ArithmeticException` 0xa830a4 / 0xa8ed40: chỉ vẽ tới rãnh HP / biểu tượng đậu | Claude + mù | **đã sửa**: ẩn phần sau chỗ ném (`ResultDialogView.Cut`), không chép lỗi |
| T6 | Thanh 3 max < 0 | chữ ẩn | chữ `ab/O` vẫn vẽ, bề rộng âm không kẹp | mù; `sql.b55` giả lập 02/12 | **đã sửa** chữ; dải âm còn mở (chế độ quấn ảnh) |

Kiểm: EditMode 764 (757 qua, 0 lỗi, 7 bỏ qua), thêm `Tests/EditMode/RewardDialogFixTests.cs` (8 test). Mock `fix08b:win:60`,
`fix08b:win:60:pressed`, `fix08b:lose:10`, `fix08b:up:40` trong `captures/evidence-battle-end/mock-reward/`.

