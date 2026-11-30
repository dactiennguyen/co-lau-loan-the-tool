# Từ bản đồ vào trận và trở lại (game 1.1.2)

Chuỗi hình và tiếng từ lúc nhát chém trên bản đồ chạm quái tới bàn cờ, và từ lúc hết trận về lại bản đồ. Nguồn duy nhất là binary
1.1.2 (`captures/apk-1.1.2-vc9`): jadx, mã arm64 trong `libgdx-flashds.so` đọc bằng `scripts/jni/trace.sh` (chuỗi lời gọi JNI) và
`r2 pdg` (r2ghidra, phần tính toán và rẽ nhánh). Không vào trận nào trên máy (tài khoản thử bị cấm EXP), nên chưa có lần đọc Frida
nào trong lúc chuyển cảnh; mọi số dưới đây là đọc tĩnh. Thời gian tính bằng tick 40 ms (`com.mh.sqes`, xem
[battle-screen](battle-screen.md#máy-trạng-thái-sqnc)), bản đồ và trận chạy cùng nhịp.

Nhãn: **[bin-Java]** mã Java còn nguyên trong jadx; **[bin-native]** đọc từ mã arm64 (địa chỉ kèm theo); **[gói]** theo
`docs/app/events/`. Toạ độ của hộp thoại là kiểu J2ME (y xuống), stage 1068 × 500 trên máy thử (`sqfr.e`, `sqfr.f`).

Đính chính: "màn VS" có thật. Nó là **hộp thoại đối đầu `com.mh.sqdm`** (log khi lỗi: `"combat dialog"`), không phải một ảnh
`vs`. Ở giữa hộp có hiệu ứng lấp lánh `com.mh.sqeo` dùng `crystal_blue` và phát âm `atk_vs`. Ghi chú "không có VS" ở
[battle-screen](battle-screen.md#từ-cú-đánh-trên-bản-đồ-tới-bàn-cờ) mục 5 là do lúc đó chưa tìm ra lớp này.

## Dòng thời gian (quái thường, bấm nút chém)

| Lúc | Hình và tiếng | Nguồn |
|---|---|---|
| tick 0 | `touchDown` nút chém → `sqlp.f(4)`, nhân vật chém 9 tick ([06#tấn-công](events/06-map-mobs.md#tấn-công)) | đã có |
| tick 0…8 (tick đầu hộp đánh chạm quái) | **Âm `atk_hit`** (`sqnj.a("atk_hit")`), rồi `sqir.a(kf, z, 0, false)`: | `sqir.a28` 0xf5b6d0 [bin-native] |
| cùng tick | `sqir.N()`; log `fightingMonster`; `sqla.c().dispose()`; `sqir.O = true`; `sqir.X = 10` | `sqir.a27` 0xf54f0c (0xf55250, 0xf55410, 0xf55844, 0xf55ac4, 0xf561c4 giá trị 0xa) [bin-native] |
| cùng tick | **HUD bản đồ ẩn**: `sqlf.p.setVisible(false)` (`sqlf.p` là Group chứa bảng nhiệm vụ `com.g.t.sqeb`, cụm góc phải `sqfq`, chat `sqba`, `sqag`, `sqci`) | 0xf565dc, giá trị từ ô stack đặt `wzr` ở 0xf56268; Group dựng ở `sqlf.create` 0x11257ac [bin-native] |
| cùng tick | `sqir.w()` lưu chỗ đứng: `sqmh.b = new sqmh(m.a, m.b)`, `sqmh.c = sqlp.j`, `sqmh.d = sqlp.k` | `sqir.w29` 0xf5bb60 [bin-native] |
| cùng tick | `sqir.a(false)` → `sqlp.d(false)` → `sqfk.F = false` trên nhân vật (ý nghĩa với nhân vật bản đồ: Còn mở) | 0xf56974, `sqir.a36` 0xf7a744, `sqfk.d4` 0xc5fe24 [bin-native] |
| cùng tick | Tạo hộp đối đầu `t = new sqdm(hình nhân vật sqlp.e.g(), quái kf.d(), false, z, 99030, sqir.W)`; hàm dựng tạo `sqeo` → **âm `atk_vs`** | 0xf579dc (w6 = 0, w7 = z, `[sp]` = 0x182d6); `sqeo()` gọi `sqnj.a("atk_vs")` [bin-Java] |
| cùng tick | `t.a(sqiq)`; chọn gói theo `kf.k.h` qua `sqep.a(int, bool)`: `sqnh.a(id, z)` = `c2s/15`, `sqnh.b(id, z)` = `c2s/1178`, `sqnh.a(id, int, z)` = `c2s/1181`; `sqir.ab = true` | 0xf587fc, 0xf58f2c, 0xf5ab88…0xf5abcc, 0xf5afa8 [bin-native] |
| tick 1…10 | Bản đồ vẫn chạy và vẽ; quái đứng yên (`kf.b(1)`, [map-entities](map-entities.md#quái-sqkf-sqkg)); nhát chém kết thúc ở tick 9 | `sqir.e_` [bin-native] |
| **tick 10 (400 ms)** | `sqir.e_`: `X > 0` thì `X−−`; `X == 0` thì `sqla.c().a(t, false)`: **hộp đối đầu hiện** | `sqir.e_23` (đoạn đọc `X`, `t`, gọi `a(sqfg, Z)` quanh 0xf21988…0xf22234), `r2 pdg` [bin-native] |
| tick 11…13 | Hai tấm trượt vào: lệch ±40 → ±20 theo bước `w` = 8, 7, rồi 5 (kẹp) | `sqdm.h3` 0xa5f680 [bin-native] |
| tick 14…33 | Hộp đứng yên, chờ `A` = 20 tick; hai hình nhân vật và quái chạy hoạt ảnh (`a_()`), lấp lánh giữa chạy | `sqdm.h3` [bin-native] |
| ~2,5 s | `s2c/22` tới (`sqpv.k22` log `[processPrepareData]`) → `com.f.sqa.b47` → `sqlf.a24` (xoá bộ nhớ bản đồ `sqlf.j`, `sqlf.k`) → `sqiq.a18` → `t.i()` (`B = true`) | [gói]; 0x18af1b8, 0x24db140, 0x114b33c, 0xeba680, `sqdm.i7` 0xa7a2fc [bin-native] |
| tick sau đó | `A ≤ 0` và `B`: `L.d(id, 99030)` (L = `sqlf`) → `sqlf.d` nhánh 99030 → `sqiq.d(2)`; `sqla.c().e(id)` **đóng hộp**; `J = true` | `sqdm.h3`; `sqlf.d22` 0x113f2d4 (so 0x182d6) [bin-native] |
| tick kế | `sqiq.e_` thấy `t = 2` → `sqiq.e(2)`: `sqir.s()` (HUD ẩn), `p = null`, `sqir.w()`, `sqlf.k = sqlf.j = null`, **`sqir.dispose()`** (cảnh bản đồ bị huỷ, không giữ), log `[processChangeView]`, xếp `sqiq.m_()` vào luồng nạp `sqio` | `sqiq.e_2` 0xeabd64, `sqiq.e12` 0xeb0e38 [bin-native] |
| luồng nạp | `sqbr.clear()`; `p = new sqmb(2, sqiq, sqlf)` (log `Start init PlayingTabView` … `Finish init PlayingTabView`); `p.o = −9999`; `sqlf.a(sqmb)`; `p.a(sqfx)`; **`sqmb.r()` hiện `sqlf.v`** (Group chứa thanh nút trận `com.g.t.sqad`). Không ngủ (chỉ màn bản đồ có `Thread.sleep(100)`) | `sqiq.m_17` 0xeb512c; `sqmb.r15` 0x130dc6c; `sqlf.create` 0x112c94c [bin-native] |
| 1,1–1,6 s sau `s2c/22` | `c2s/18` → `s2c/18` | [gói] |

Hộp hiện sớm nhất 0,4 s sau cú chém và đứng tối thiểu 23 tick (0,92 s), nên đóng sớm nhất 1,32 s sau cú chém. Vì `s2c/22` thường
tới sau khoảng 2,5 s, hộp đứng đến tick đầu tiên sau `s2c/22`.

**Không thấy trong mã đã đọc** (`sqir.a27`, `sqir.a28`, `sqdm`, `sqiq.a18`, `sqiq.e12`, `sqiq.m_17`): dấu "!" hay kiếm chéo trên
đầu, quái nháy hay rung, đổi camera hay phóng to, lớp tối, vòng quay chờ, chữ chờ. `zoom_focus.png` thuộc kho hình bàn cờ
`com.mh.sqgp` (`sqgp.q`, dự phòng khi hiệu ứng `sqdw.a(ah)` không có), không dùng khi chuyển cảnh [bin-Java]. Nhánh `O = true` của
`sqir.e_` (210 KB) chưa đọc hết: Còn mở.

## Hộp đối đầu `com.mh.sqdm`

`sqdm extends sqfg implements sqfx`, `super(1)` (loại 1: `sqfg.i = −1`, không tự đóng theo giờ) [bin-Java]. Có hai hàm dựng:
`(sqfk, sqfk, bool z2, bool z3, int, sqfx)` cho quái và người trên bản đồ, và `(sqcc, sqcc, …)` cho nhánh `sqlf.a25`. Tham số
`int` (99030) không dùng trong hàm dựng; `M = 99030` là mã gửi lại cho `sqfx` khi đóng.

### Bố cục (hàm dựng Java)

`W, H` = `sqag.b, c` = `sqfr.e, f` (1068, 500 trên máy thử). `i3 = (W − 300)/2` = 384, `i4 = (H − 164)/2` = 168.

| Ô | Hộp `sqno` (x, y, rộng, cao) lúc tạo | Sau khi trượt (W = 1068) | Ghi chú |
|---|---|---|---|
| `j` tấm người chơi | (`i3 − 2v`, `i4`, 300, 100), `v` = 20 | (364, 168, 300, 100) | trên-trái |
| `l` tấm đối thủ | (`i3 + 2v`, `i4 + 128`, 300, 100) | (404, 296, 300, 100) | dưới-phải, lệch chéo |
| `k` ô giữa | ((`W` − 20)/2, `i4` + 104, 20, 20) = (524, 272, 20, 20) | không đổi | tâm của `sqeo`: (534, 282) |
| `o` khung hình người chơi | (`j.a` + 4, `j.b` + 4, 58, 92) | (368, 172) | `x = 4` |
| `p` khung hình đối thủ | (`l.a` + 238, `l.b` + 4, 58, 92) | (642, 300) | `y = l.c − 62 = 238` |

[bin-Java: `sqdm(sqfk, sqfk, …)`; `o.a`, `p.a` được tính lại mỗi tick trượt trong `sqdm.h3` 0xa64988]

### Vẽ (`sqdm.b` 0xa67740) [bin-native, `r2 pdg`]

1. `J` (đang đóng) thì không vẽ gì.
2. Hai tấm `j`, `l`: NinePatch `com.d.sqk.Y` = `ui/panel_plain` (lề 20, [hud-windows](hud-windows.md)).
3. Hoa văn rồng `com.mh.q.sqh.u` = `hdragon` 107 × 78, vẽ vùng (39, 0, 68, 48) bằng `com.mh.q.sqj.a(sql, sqc, 8 int)`:
   tấm `j` lật ngang (biến đổi 2) ở (`j.a + j.c − 9`, `j.b + j.d − 5`) neo 40 (dưới-phải); tấm `l` không lật ở
   (`l.a + 9`, `l.b + l.d − 5`) neo 36 (dưới-trái). Thứ tự tham số đọc theo kiểu `drawRegion` J2ME; chưa đối chiếu ảnh: Còn mở.
4. Hình hai bên (`h`, `i`, gọi `b(g, x, y)` rồi `a_(g, x, y)`): người chơi giữa khung `o`; đối thủ canh giữa ngang trong `p`, đáy
   cách đáy `p` 3 đơn vị. Có nhánh riêng khi hình là `sqkf` (quái).
5. Chữ (`sqdm.a5` 0xa73ab8): tên bằng `com.a.sqd.J` (chelthm_regular 18), dòng `"Cấp: " + cấp` bằng `sqd.I` (regular 16), mỗi
   chữ vẽ một lượt `BLACK` rồi một lượt `WHITE`, neo 8 và 16. Tấm người chơi: tên `D.H` (tên của `sqin.f`, cắt theo bề rộng 100
   bằng `com.f.sqa.a`), cấp `D.h`, thêm chuỗi `D.V`. Tấm quái: tên `I` (`kf.k.b`), cấp `n` (`kf.k.c`), dòng `"IQ: " + G`.
6. `G` theo `N = kf.k.e`: `< 3` "Siêu gà", `< 7` "Bờm", `< 10` "Ma lanh", `== 11` "Tốc chiến", còn lại "Tuyệt đỉnh" [bin-Java].
   Khi `N == 11` đoạn vẽ nạp màu 0xfdbdbd (0xa67b90…); màu đó dùng cho gì: Còn mở.
7. Cuối cùng vẽ `sqeo` (`F.a(g)`).

Hướng hai hình (hàm dựng, nhánh quái `z2 = false`): `z3` (cờ bấm nút) thì `player.e(2)`, `mob.e(2)`; không thì `player.e(0)`,
`mob.e(3)`. Nhánh người với người: `z3` thì `e(2)`/`e(0)`, không thì `e(0)`/`e(2)` [bin-Java]. `sqfa.e(n)` đặt `h` (0xc301b8),
`sqkf.e(n)` đặt `h` và hướng của hình (0x105b7b4) [bin-native]; số nào là trái/phải: Còn mở.

### Cập nhật mỗi tick (`sqdm.h3` 0xa5f680) [bin-native, `r2 pdg`]

```text
nếu J: thôi
nếu v > 0:                          // trượt vào, v = 20, w = 8 lúc tạo
    v −= w; j.a += w; l.a −= w; w −= 1 (tối thiểu 1)
    nếu v < 0: j.a += v; l.a −= v; v = 0
    o.a = j.a + 4; p.a = l.a + 238
không thì:
    A −= 1                           // A = 20 lúc tạo
    nếu A ≤ 0:
        nếu B:                       // B = true do sqdm.i() khi có s2c/22
            E = null
            nếu L != null: L.d(com.f.sqa.q().g_().f_(), M)     // M = 99030 → sqlf → sqiq.d(2)
            sqla.c().e(this.f_())    // đóng hộp
            B = false; J = true
        A = 0
mọi tick: h.a_(); i.a_(); F.a_()     // hoạt ảnh hai hình và lấp lánh
K −= 1                               // K = 2000 lúc tạo
nếu K < 0:                           // quá 2000 tick = 80 s không có s2c/22
    J = true; sqla.c().b(this, false)
    nếu E != null, không phải đấu người (z == false), E.p != null và E.p.i() == 1 (màn bản đồ): ((sqir) E.p).v()
```

### Lấp lánh giữa `com.mh.sqeo`

Ảnh `sqds.c` = `crystal_blue` (45 × 15, 3 khung 15 × 15; `sqds` clinit 0xaf6144) [bin-native]; hàm dựng: `c = rộng/3`, `d = cao`,
phát `atk_vs` [bin-Java]. `sqdm` đặt tâm `sqeo.a_(k.a + 10, k.b + 10)` rồi `reset()`. `reset()` (0xbc7730): `f = 15`, `b = 0`,
hai cờ `false`, một trường int khác = 0. `a_()` (0xbc805c): `b++`; tick lẻ thì `f −= 3` khi `f > 0` (15 → 0 trong 10 tick),
rồi khung `e` tăng tới 2 thì dừng và bật cờ xong [bin-native, `r2 pdg`]. Cách vẽ (`sqeo.a_(sql, x, y)` 0xbca16c, 41 KB): Còn mở.

## Màn bản đồ trong lúc chờ

- Cảnh bản đồ vẫn là màn hiện tại (`sqiq.p` = `sqir`) và vẫn cập nhật, vẽ; hộp đối đầu vẽ đè qua lớp hộp thoại `sqaf`
  (`sqla.c()`).
- HUD bản đồ ẩn từ tick của cú chém (trên). Actor scene2d ẩn thì không nhận chạm, nên cần gạt và các nút không bấm được.
- `sqdm.d(int, int)` (bộ nhận chạm, `sqdm.d6` 0xa7a18c, 368 byte) không làm gì [bin-native].
- Sau `s2c/22`, `sqiq.a18` còn làm: nếu màn là `sqmb` (đang trong trận) thì đưa dữ liệu thẳng cho `sqmb.a(...)` (`sqmb.a20`
  0x1311ae8 ghi các tĩnh `a…g`, bật `y`); nếu là bản đồ: `sqir.w()`, `sqla.c().dispose()`, cập nhật hình nhân vật theo khối của
  mình (`sqci.a(sql.a(cc.ap))`, `sqci.a(sqew.a(cc))`), `sqir.a(false)`, `com.f.sqa.q().w()` (đẩy một Runnable sang luồng GL), rồi
  `t.i()` [bin-native, `r2 pdg`].

## Bàn cờ hiện ra

- Không có hiệu ứng chuyển cảnh nào trong chuỗi trên: cảnh bản đồ bị huỷ trong `sqiq.e(2)`, `sqiq.p = null` cho tới khi luồng nạp
  gán `sqmb` (lúc đó `sqiq.a4` không có màn nào để vẽ), rồi `sqmb` vẽ luôn. Không thấy mờ dần, phóng, quét hay loé.
- `sqmb.a(sql, …)` (0x130c9f4) vẽ `sqmx` rồi `ui/age_banner.png` (`com.d.sqk.c`, 492 × 96 ở `x1`) ở (`squ.e()`, 246) neo 0x30
  [bin-native].
- Phần mở màn của bàn cờ (xoá ô, cả bàn rơi vào, câu thoại của quái, biển báo lượt) ở [battle-screen](battle-screen.md).

## Hết trận và về bản đồ

| Bước | Việc | Nguồn |
|---|---|---|
| `s2c/19` end = 1 | `sqnc.a4` gọi `sqmx.g(thắng/thua)` (0x14b4000) rồi ghi `sqnc.E` (0x14b476c) | [bin-native] |
| Banner | `sqmx.g` → `sqdt.a(text_win | text_lose)` (0xafa964): `sqfa.a(ảnh, 3)`, `F = true`, dãy 0, `o = 0`, `a = 45`, **trả `a + m[0].length` = 45 + 6 = 51**. `sqdt.b_` (0xafb780): chạy dãy `{0,0,0,2,1,2}` (6 tick), rồi giữ khung 2 trong dãy `{2}`, mỗi tick `a−−`, `a == 0` thì `i = null`, `F = false`. Banner hiện 51 tick = 2,04 s | [bin-native, `r2 pdg`] |
| Trạng thái 9 → 16 | Trạng thái 16 chờ 15 tick rồi `sqma.b()` → `sqnc.o()` ([máy trạng thái](battle-screen.md#máy-trạng-thái-sqnc)) | đã có |
| Rời trận | `sqnc.o()` (0x153367c): `sqnh.b().a(null)`, `sqmb.v()`. `sqmb.v()` (0x1313794): `sqne.b().a(sqin.o, sqlf)` (nạp lại bản đồ, cùng lệnh `sqiq` dùng khi chưa có dữ liệu bản đồ), `sqmb.x()` dọn tham chiếu | [bin-native] |
| Đổi màn | `sqiq.e(1)`: `sqmb.s()` ẩn `sqlf.v` (0x130e85c), `p = null`; luồng nạp: `sqbr.clear()`, `new sqir(1, …)`, `o = −9999`, `sqir.r()` **hiện lại HUD bản đồ** `sqlf.p` (0xee3530), `Thread.sleep(100)` | `sqiq.e12`, `sqiq.m_17` (`u == 1` thì `sleep(100)`), `sqir.r4` [bin-native] |
| Gói | `c2s/11` 2,4–4,7 s sau `s2c/19` end = 1, `s2c/11`, `c2s/43`, `s2c/43` ([05#sau-trận](events/05-battle.md#sau-trận)) | [gói] |

Nếu `sqnc.E` lấy đúng giá trị `sqmx.g` trả (51), thì 51 + 15 = 66 tick = 2,64 s từ end = 1 tới lúc rời trận, khớp mức thấp của
2,4–4,7 s đo được. Giữa hai lời gọi còn một `y()`, nên chưa chắc: Còn mở.

**Sau khi về.** Cảnh bản đồ là cảnh mới dựng từ `s2c/11` và `s2c/43`; con quái vừa đánh hiện lại hay không là do server gửi. Không
thấy hiệu ứng quái chết hay số EXP, xu bay lên trên bản đồ. Chuỗi `" EXP"` chỉ có trong `com.g.t.sqa` và `com.g.t.sqg` (Bảo Điển).
Trong trận chỉ có số sát thương nổi ([battle-screen](battle-screen.md#chữ-nổi-sát-thương-hồi-máu)).

**Hủy chờ.** Nếu không có `s2c/22` trong 2000 tick, `sqir.v()` (0xf52b64) đưa bản đồ về như cũ: `X = 0`, `sqla.c().a_(false)`,
`sqlp.f(0)` (đứng), `sqir.a(false)`, quái số `S` trong `sqjl.g` được `b(0)` (đi lại), `sqir.g.b()` (xoá phím), `sqlp.s = 30`,
`O = ab = false`, `S = −1`, `sqlf.p.setVisible(true)` [bin-native, `r2 pdg`]. `sqir.e_` cũng gọi `v()` khi `X < 0`.

## Boss và người với người

- **Boss** (`c2s/1178`) và loại `c2s/1181`: cùng `sqir.a27`, cùng hộp `sqdm` nhánh quái (tên, "Cấp", "IQ"). Chỉ khác lệnh gửi
  (`sqep.a(kf.k.h, …)` chọn) [bin-native].
- **Không có cú chém của mình** (đấu người, bị người khác thách): `sqiq.a18` thấy `sqir.t == null` thì tạo hộp ngay lúc có
  `s2c/22`: hai hình `sqbr.b(cc1)`, `sqbr.b(cc2)`, `new sqdm(…, z2 = true, z3 = cờ của s2c/22, 99030, sqlf)`, `t.a(sqiq)`,
  `t.a(cc2)` (tên và cấp đối thủ, bỏ dòng IQ), `sqla.c().a(t, false)`, rồi `t.i()` ngay. Hộp trượt 3 tick, đứng 20 tick rồi đóng:
  khoảng 0,92 s [bin-native, `r2 pdg`].
- `com.f.sqa.b47` còn một nhánh gọi `sqlf.a25(cc, cc, bool)` (không có mảng bàn cờ): đóng hộp đang mở theo mã, tạo
  `sqdm(sqcc, sqcc, …)`, hiện, `com.f.sqa.w()` (0x114bde4). Gói nào đi nhánh này: Còn mở.
- Trước khi chia nhánh, `com.f.sqa.b47` gọi các hàm dọn tĩnh `sqlf.r()`, `sqhr.a()`, `com.g.m.sqr.e()`, `com.g.p.sqct.e()`,
  `com.g.j.sqh.a()`, `com.mh.b.sqa.reset()`, `com.g.sqa.U()` [bin-native]; mỗi hàm làm gì: Còn mở.

## Bản đồ lớp

| Lớp (1.1.2) | Vai trò ở đây | Hàm chính |
|---|---|---|
| `com.mh.sqir` | Cảnh bản đồ | `a28` 0xf5b6d0 (trúng), `a27` 0xf54f0c (bắt đầu đánh), `e_23` 0xf19ea8 (đếm `X`, hiện hộp), `v26` 0xf52b64 (huỷ chờ), `w29` (lưu chỗ đứng), `r4`/`s5` (hiện/ẩn HUD) |
| `com.mh.sqdm` | Hộp đối đầu ("màn VS") | hàm dựng [bin-Java], `h3` 0xa5f680, `b4` 0xa67740, `a5` 0xa73ab8, `i7` (B = true), `a8` (gán `sqiq`), `a2` (gán đối thủ `sqcc`) |
| `com.mh.sqeo` | Lấp lánh giữa hộp, âm `atk_vs` | `reset` 0xbc7730, `a_()` 0xbc805c, vẽ 0xbca16c |
| `com.mh.sqpv` | Đọc `s2c/22` (`[processPrepareData]`), ghi `sqmb.q`, `sqmb.s` | `k22` 0x18af1b8 |
| `com.f.sqa` | Nhận `s2c/22` từ `sqgb`, dọn tĩnh, chia nhánh | `b47` 0x24db140 |
| `com.mh.sqlf` | Bộ điều khiển chung | `a24` 0x114b33c (s2c/22 có bàn), `a25` 0x114bde4, `d22` 0x113f2d4 (mã 99030 → `sqiq.d(2)`) |
| `com.mh.sqiq` | Chủ màn ("main tab"), đổi màn | `a18` 0xeba680 (nhận s2c/22), `e_2` (thấy `t` thì đổi), `e12` 0xeb0e38 (`[processChangeView]`), `m_17` 0xeb512c (luồng nạp: `new sqir(1)` / `new sqmb(2)`) |
| `com.mh.sqio` | Hàng đợi nạp màn ("MainScreen") | `a(sqgm)` |
| `com.mh.sqaf` (qua `sqla.c()`) | Lớp hộp thoại | `a(sqfg, Z)` hiện, `b(sqfg, Z)` gỡ, `e(int)` đóng theo mã |
| `com.mh.sqmb` | Màn trận | `r15` (hiện `sqlf.v`), `s16` (ẩn), `v21` (rời trận), `a20` (dữ liệu khi đang trong trận) |
| `com.mh.sqdt` | Banner thắng/thua | `a1` 0xafa964 (trả 51), `b_2` 0xafb780 |
| `com.mh.sqnc` / `sqma` | Bộ điều khiển trận | `sqnc.a4` (gọi `sqmx.g`), `sqma.b12` → `sqnc.o47` 0x153367c |

## Remake cần dựng

1. Lúc trúng: phát `atk_hit` rồi `atk_vs` cùng tick; gửi `c2s/15` (hay `1178`/`1181`); ẩn HUD bản đồ; quái đứng yên; lưu chỗ đứng.
2. Đếm 10 tick (400 ms) rồi hiện hộp đối đầu: hai tấm `ui/panel_plain` 300 × 100 lệch chéo (trên-trái người chơi, dưới-phải quái),
   trượt vào 20 đơn vị trong 3 tick (8, 7, 5), hoa văn `hdragon`, hình hai bên chạy hoạt ảnh, tên, "Cấp: N", "IQ: <nhãn>", lấp
   lánh `crystal_blue` ở giữa.
3. Giữ hộp ít nhất 20 tick sau khi trượt xong; khi có `s2c/22` thì đóng ở tick kế, bỏ cảnh bản đồ, dựng màn trận và hiện thanh nút
   trận. Không mờ, không phóng.
4. Quá 2000 tick (80 s) không có `s2c/22`: đóng hộp, hiện lại HUD, quái đi tiếp, nhân vật về đứng.
5. Đấu người hay bị thách: hộp hiện ngay khi có `s2c/22`, không có dòng IQ, đóng sau khoảng 23 tick.
6. Hết trận: banner 51 tick (6 tick vào, giữ 45), chờ thêm 15 tick, ẩn thanh nút trận, nạp lại bản đồ từ server, dựng cảnh mới, hiện
   HUD. Không có bảng thưởng hay số EXP.

Thay toast "Vào trận" ở `WorldScreen.Attack.cs` / `MapView.Attack.cs` bằng mục 1–4.

## Còn mở

| Việc | Đã thử | Cách tiếp |
|---|---|---|
| Dữ liệu bàn cờ tới `sqmb` mới dựng bằng đường nào | `sqmb.A3` đọc tĩnh `sqmb.a…e, g`; chỉ `sqmb.a20` và `sqmb.clear` ghi chúng (`strref.py` tìm `[Lcom/mh/sqcc;`); `sqiq.a18` chỉ gọi `sqmb.a(...)` khi màn đã là `sqmb`, không ghi tĩnh khi màn là bản đồ (`r2 pdg`, không có `SetStatic*`); jadx không có lớp Java nào ghi các trường này | Frida đọc `sqmb.a` lúc `sqmb` dựng (cần một trận), hoặc đọc nốt `com.f.sqa.q().w()` (Runnable) và `sqmb.d4` |
| `sqnc.E` ở trạng thái 9 có phải giá trị `sqmx.g` trả (51) | Thấy `CallInt g(I)I` 0x14b4000 rồi `SetIntField E` 0x14b476c, giữa có `y()`; bảng trạng thái ở battle-screen ghi `E` từ hàm tĩnh của `sqjr.i` | `r2 pdg` trên `sqnc.a4` (lớn), hoặc Frida |
| Ai gọi `sqiq.d(1)` khi bản đồ nạp xong | Thấy `sqmb.v()` gọi `sqne.b().a(sqin.o, sqlf)`; chưa đọc `sqne` và hàm nhận của `sqlf` | trace `sqne.a(String, sqgg)` và `sqlf` cài `sqgg` |
| `sqfk.F = false` trên nhân vật bản đồ nghĩa là gì (`sqir.v()` cũng gọi `a(false)`) | `sqfk.d4` chỉ ghi `F`; với `sqdt`, `F` là cờ hiện | đọc chỗ `sqlp`/`sqci` dùng `F` khi vẽ |
| Có lớp tối sau hộp thoại không | `sqdm.b` không tô nền; `sqfg.g7` chỉ đếm `i`; `sqag.a12` vẽ `sqfh` rồi `b(sql)`, chưa đọc hết | `r2 pdg` trên `sqag.a12`, `sqaf.a12` |
| Camera, rung, phóng khi đánh | Không có lời gọi nào trong `sqir.a27`, `sqdm`; nhánh `O = true` của `sqir.e_23` (210 KB) chưa đọc hết | đọc `pdg/sqir_e` nhánh `O` |
| Màn hình khi `sqiq.p == null` (đang nạp) | `sqiq.a4` chỉ vẽ `p` | đọc `com.f.sqa` vẽ khung (lớp `sqaf.a12`) |
| Vị trí, cỡ chữ và màu 0xfdbdbd trong hộp | Đã đọc thứ tự lời gọi và phông; neo 8/16 và các toạ độ chữ chưa gỡ | `r2 pdg` trên `sqdm.a5`, hoặc `drawprobe.js` dựng một `sqdm` giả (không gửi gói) |
| Cách vẽ `sqeo` (dùng `f` thế nào, mấy hạt) | Chỉ đọc `reset`, `a_()` | `r2 pdg` trên 0xbca16c |
| Hướng `e(0/2/3)` là trái hay phải | `sqfa.e` ghi `h`; `sqkf.e` ghi `h` rồi gọi `r.e(x)` | đối chiếu bảng hướng ở character-sprites |
| `sqir.N()`, `sqla.c().dispose()` lúc bắt đầu đánh làm gì | `N48` gọi `sqiq.e()`, xoá `am`, `al`, duyệt `sqfm aq` | `r2 pdg` |
| Gói nào đi nhánh `sqlf.a25` | `com.f.sqa.b47` chia nhánh theo một giá trị null | `r2 pdg` trên `b47` |

Công cụ dùng (trong scratchpad, không đưa lên git): `bin/flow.sh`, `bin/calls.py` (gọi JNI kèm tên lấy từ chỗ tra ID lười),
`bin/slow.py`, `bin/dec.sh` + `bin/simp.py` + `bin/fixf.py` (r2ghidra rồi thu gọn và đặt tên trường).
