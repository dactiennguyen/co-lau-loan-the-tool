# NPC, cổng và quái trên bản đồ

Đọc trong game 1.1.2 (`captures/apk-1.1.2-vc9`, jadx + `libgdx-flashds.so` arm64) ngày 30/11/2026, đối chiếu ảnh chụp có sẵn
(`captures/a1-2026-10-31/screens/s0s.png`, `captures/g1-2026-11-01/c2.png`, `captures/ct1-2026-11-01/d3.png`), rồi đọc trên máy
bằng Frida 30/11 (M1, chỉ đọc/hook native rồi tháo; script trong `.claude/skills/mock-ui/scripts/frida/`: `mapentities.js`,
`focushook.js`, `camread.js`, `drawhook.js`; log trong `captures/frida/`). Địa chỉ là hàm native
`__ngen_com_mh_<lớp>_<n>::__ngen_native_<hàm>`. Nhãn **[Đo code]**, **[Đo Frida]**, **[Đo ảnh]**, **[Đo file]**; chỗ chưa đọc
được nằm ở [Còn mở](#còn-mở), không đoán.

Đơn vị: **client** = stage của game (ô 48, stage cao 500), x sang phải, y xuống dưới; **server** = đơn vị của gói (ô 32);
`d(n) = floor(3n/2)` (`sqjp.a`; Frida: tốc độ quái d(2), d(3), d(4) = 3, 4, 6). Tấm ảnh NPC/quái là bản ×2: `sqdx.c` = 2 (Frida, mọi
NPC, quái, cổng của M1), nên một điểm ảnh tấm là nửa đơn vị client và C × D của hình = hộp động tác ÷ 2.

**Lớp vật thấp hơn lớp ô 7.** Frida 30/11 (M1 khu 0): camera `sqt.d` = (2156, −10, 1068, 500); lớp ô dò trên ảnh chụp cùng lúc khớp
đúng camera đó (lệch 0, sai số 9,5); nhưng `sqkf.a_(g, x, y)` nhận y = **17** = 10 + 7 ở mọi lần vẽ trong 1 s và `sqdx.a` nhận
y = B + 3 + 17 (Heo Mọi B 131 → 151, Kẻ Gây Rối 302 → 322, Heo Mọi 419 → 439). Dò hình Heo Mọi trên ảnh chụp: đỉnh 428,9 và 141,4
= B + 3 + 6,9 / 7,4. Vậy NPC, biển, cổng, quái vẽ ở (A, B + 7) so với lớp ô; A, B của game vẫn là số trong code (Unity:
`MapEntityDraw.Drop`, dời cả hai nút "Places" và "Mobs"). Chỗ cộng 7 trong code: [Còn mở](#còn-mở). [Đo Frida]

## Tóm tắt

| Câu hỏi | Trả lời |
|---|---|
| NPC dùng tấm nào? | Gói **s2c/11** gửi luôn: bản ghi chỗ `{i32 id; string tên; u8 loại; i32 x, y, w, h; u8; i32 p; i32 q}` có `p` = tấm trên bản đồ (`110020` → `npcs/110020.png` + `110029.fx`) và `q` = chân dung trong hộp thoại (`110021.png`). Cổng có `p = q = 0`. Nhiều NPC dùng chung tấm (Lính … `110110`, tướng `110330`). [Đo gói: mọi s2c/11 đã bắt] |
| Tấm và khung? | File `.fx` (số tấm + 9), cùng định dạng tấm quái ([06-map-mobs](events/06-map-mobs.md#ảnh-quái)); byte "a" của mỗi động tác là **cờ neo J2ME** (0, 36 = đáy-trái, 33 = đáy-giữa, 3…). NPC có đúng 1 động tác, 2 khung. [Đo: đọc hết 39 tấm NPC, 172 tấm quái, 93 tấm hiệu ứng] |
| Nhịp thở? | Bảng nhịp của `.fx`: Hương Lão 10 nhịp bước 0 rồi 8 nhịp bước 1 (bước 1 nhích 2 đơn vị), như nhân vật đứng; nhịp 40 ms (`com.mh.sqes` 0.04 ở 0xbdbbe0; Frida: `sqfa.o` của quái tăng 21 trong 830 ms = 39,5 ms/nhịp, A đổi đúng `i` mỗi nhịp). [Đo file + code + Frida] |
| Neo NPC? | `A = jn.d + (48 − C)/2`, `B = jn.e + 16 + 48 − D` với C × D = hộp ÷ 2 và `jn.d = ceil(3x/2) − d(w)/2`, `jn.e = ceil(3y/2) − d(h)/2` từ bản ghi s2c/11 (x, y, w, h). Frida: 7/7 NPC M1 khớp (Hương Lão A 480, B 835, C 47, D 69). [Đo code + Frida] |
| Tên NPC? | Phông `sqey.p` = chelthmsd14 (bóng `sqb.v` = (0, 0, 0, 0,75), lệch (2, 2) ở cỡ 48), màu `Color.GOLD` = (1; 0,8431; 0; 1) = #FFD700, căn giữa hộp, đỉnh dòng cao hơn đỉnh hộp 20. [Đo code + ảnh] |
| Tên quái? | NinePatch `ui/dim_plate.png` (đen độ đục 77/255, lề 4) cao 17 + ô hệ (`elementsicon`) + tên chelthmsd12 căn trái, đỉnh hộp ở B − 16; màu `Color.RED` (1, 0, 0) boss, `GOLD` loại 1, `CYAN` (0, 1, 1) khi cấp quái ≥ cấp nhân vật + 5, còn lại `WHITE` (Frida: Chỉ Huy Sơn Tặc GOLD, Thủ Lĩnh Sơn Tặc RED, còn lại WHITE). [Đo code + Frida] Boss dùng chung hàm vẽ nhãn (`sqkf.a_` 0x104e4a0) nên cũng có ô hệ. Remake Online lấy hệ server gửi trước `MapEntities.json` (`MapEntityLayer.ElementOnline`): file đó không có hệ của boss, tới 14/12 nó đè hệ của server nên nhãn boss và hộp VS mất icon. |
| Dấu trên đầu? | Dấu hỏi `quest` (vẽ 21 × 29 ở bậc 2; bảng `sqh` ghi 25 × 25) khi `sqkv.e()` (NPC là đích bước nhiệm vụ), ảnh `i-npc-action-normal` (35 × 38 ở bậc 2; bảng ghi 36 × 36) trên NPC đang chọn (`sqlp.H`). [Đo code] |
| Cổng? | Cổng loại 0 là **biển gỗ** `com.mh.sqfu` (`gate.png`, nửa cỡ 96 × 48) sát mép trái (mũi tên chỉ trái) hay phải của bản đồ, tên trắng trên tấm biển ở `B + round(D·11/32) − 11` = B + 6; nút "Bản đồ" cũng là biển này. Frida M1: Cổ Phong (0, 480), Lạc Cốc (7392, 480), Vân Sơn (7392, 960), Bản đồ (0, 960). Vòng xoáy **9206** (`new sqii(new sqij(), sqjn)`, C × D = 41 × 41) là của loại 1 (Luyện Ngục). [Đo code + Frida] |
| Quái đặt ở đâu, đi thế nào? | Server (s2c/43 0.0.7) gửi ô (cột, hàng) của từng quái = các ô 2 của **lớp 3** (`sqir.M`). Hộp hình đặt ở `(cột·48 + 48 − C, hàng·48 + 48 − D)`, rồi mỗi tick 40 ms đi ngang `i = d(2…4)` = 3, 4, 6 đơn vị, **không nghỉ**, quay đầu khi mép hitbox sang ô đóng hay chạm mép bản đồ. Video: Gà Điên 4,0 đơn vị/tick, đi liền, qua cả ô 2. [Đo code + video] |
| Hộp thoại? | `s2c/57` → `sqlf.a(String, String, Array)` (0x1163eb0) → `com.g.e.sqey` (scene2d): hộp NinePatch `ui/npc_talk_box.png` (lề 8) ở `g = 0,2·W`, rộng `0,6·W`, cao `J.b() + I.b()·dòng + 40` = 22 + 20·dòng + 40, đáy `sqg.b() + 114` = 116 từ đáy; tên regular18 đen ở +20; lời regular16 đen căn giữa; chân dung +8, lún 6 (hộp vẽ đè lên chân dung); nút `ui/btn_blue.png` / `btn_blue_pressed.png` (lề 14) 114 × 114 bước 120. [Đo code + Frida] |

## Các lớp

| Lớp | Là gì | Đọc từ |
|---|---|---|
| `com.mh.sqjn` | Bản ghi chỗ của s2c/11: `a` loại, `b` tên, `c` mã chỗ, `d, e` góc trên-trái (client), `f, g` = d(w), d(h), `h` cờ, `i` = p, `j` = q. Frida + s2c/11 đã bắt: `d = ceil(3x/2) − f/2`, `e = ceil(3y/2) − g/2` (Vệ Binh x 1167 → 1727, Ngọc Nga 915 → 1349: làm tròn lên, không phải floor) | jadx; Frida `mapentities.js` |
| `com.mh.sqii` (cha `sqfk`) | Vật đặt trên bản đồ: `j` hình `sqfa`, `g` ảnh `sqp`, `f` cổng `sqij`, `e` bản ghi, `a` tên, `c` = 64 | constructor jadx; vẽ `sqii.a_` 0xe7a9e8 |
| `com.mh.sqkv` (cha `sqii`) | **NPC** | `a(sqjn)` 0x10a5754, `a_(sql, x, y)` 0x10a8698, `c` 0x10ab9bc, `d` 0x10ac160, `e` 0x10ac52c, `f` 0x10ad038, `g` 0x10ad6bc, `h` 0x10adb90 |
| `com.mh.sqij` (cha `sqfa`) | Cổng: `sqdw.a(9206)`, không có thì `magic_gate.png` 4 khung | jadx; `a_` 0xe819c0 |
| `com.mh.sqfu` (cha `sqii`) | Biển "Bản đồ" (nút bản đồ thế giới): `x/48 < số cột/2` thì sát mép trái (A = 0), không thì mép phải (A = rộng map − C); `B = e + (g − D)/2` | constructor jadx |
| `com.mh.sqfa` | Hình động: `a_(sql, x, y)` 0xc18cdc gọi `sqfa.a(sql, x, y, bước)` 0xc2af6c → `sqdx.a(sql, động tác l, bước, A + x, B + y, h, E)` | |
| `com.mh.sqdx` | Tấm + `.fx` đã nạp: `a` = `sqdu` (khung), `b` ảnh, `c` số chia (≥ 1), `d, e` tỉ lệ. Cỡ hộp trả về đều chia `c` (`a(int)` 0xb0d6ec, `b(int)` 0xb0de0c) | jadx, native |
| `com.mh.sqkf` (cha `sqfk`) | **Quái**: `h` hướng, `i` tốc độ, `j` hitbox `sqno`, `k` bản ghi s2c/43 (`sqkh`), `L` màu tên, `r` hình | init `a(sqkh, sqcc, Texture)` 0x10480a0, cập nhật `a_()` 0x10579dc, `d(dx, dy)` 0x105c880, `c(s, h)` 0x1057558, `e(h)` 0x105b7b4, `b(s)` 0x1055fc4 |
| `com.mh.sqkg` (cha `sqfl`) | Bộ não quái: `a(sqkf, byte[][], sqt)` 0x1065edc | |
| `com.mh.sqir` (cha `sqim`) | Cảnh bản đồ: sinh quái `a(x, y, sqkh, Texture, bool)` 0xf0fbf4, nhận danh sách quái `a(sqkh[], boolean)` 0xef66c4 (ô của server đặt ở `sqir.b(List)` 0xf027f4) | |

## `.fx`: neo và cách vẽ

`sqdx.a(sql g, động tác, bước, x, y, cờ, E)` (0xb1053c, 13,8 KB) lấy hộp động tác `sqdv.b × sqdv.c` chia `sqdx.c`, rồi theo cờ neo
(0xb115a4…0xb1176c): bit 1 (giữa ngang) `x −= w/2`, không thì bit 8 (phải) `x −= w`; bit 2 (giữa dọc) `y −= h/2`, không thì bit 32
(đáy) `y −= h`. Sau đó vẽ từng mảnh (`sqdv.g/h/i/j`) bằng `sql.a(sqp, sx, sy, sw, sh, …)`. [Đo code]

Cờ neo nằm ở byte thứ 6 của mỗi động tác (trước đây ghi là "a (36 hoặc 0)"): NPC 0 (trên-trái), quái 36 (đáy + trái), hiệu ứng
3, 6, 10, 33, 40. Byte "phụ" (u16) là 0 hoặc 512. [Đo file]

## NPC (`sqkv`)

**Đặt chỗ** `sqkv.a(sqjn)` (0x10a5754): `e = sqjn`; gọi `a_()`; `A = jn.d + (jn.f − C)/2` (0x10a608c); `B = jn.e + 16 + jn.g − D`
(0x10a63d4…0x10a6704); `b(jn.b)` gán tên. C, D là của `sqfa` = hộp động tác ÷ `sqdx.c` (2). [Đo code]

Frida 30/11 (M1, 7 NPC; `jn` = d, e, f, g; hộp tấm từ `.fx`):

| NPC | s2c/11 (x, y) | jn.d, jn.e | hộp tấm | C × D | A, B |
|---|---|---|---|---|---|
| Hương Lão Trần Bá | 336, 576 | 480, 840 | 94 × 138 | 47 × 69 | 480, 835 |
| Vệ Binh Lê Dũng | 1167, 672 | 1727, 984 | 94 × 202 | 47 × 101 | 1727, 947 |
| Thành Chủ Nguyễn Khang | 1472, 416 | 2184, 600 | 156 × 198 | 78 × 99 | 2169, 565 |
| Lái Buôn | 576, 416 | 840, 600 | 130 × 192 | 65 × 96 | 832, 568 |
| Ngọc Nga | 915, 544 | 1349, 792 | 96 × 154 | 48 × 77 | 1349, 779 |
| Bà Tư Hạnh | 700, 608 | 1026, 888 | 84 × 132 | 42 × 66 | 1029, 886 |
| Pháp sư | 712, 512 | 1044, 744 | 102 × 172 | 51 × 86 | 1043, 722 |

Mọi dòng khớp công thức trên (chia nguyên kiểu Java: Lái Buôn (48 − 65)/2 = −8). [Đo code + Frida]

**Vẽ** `sqkv.a_(g, x, y)` (0x10a8698), theo thứ tự:

1. `sqii.a_(g, x, y)`: vẽ hình `sqfa` ở `(A + x, B + y)` với cờ neo của động tác (NPC: 0, trên-trái).
2. Nếu có ảnh `sqii.b`: `g.a(texture, A + C/2 + x, B + y, 33)`.
3. Nếu có tên: `sqey.p.setColor(Color.GOLD)`, `sqey.p.a(g, tên, A + C/2 + x, B + y − 20, 1)` (0x10ab2c8; căn 1 = giữa), `setColor(WHITE)`.
4. Nếu `e()`: `sqj.b(g, sqh.r, A + C/2 + x, B + y − 10, 33)` = dấu hỏi `quest` đáy-giữa.
5. Nếu `f()`: `c(g, x, y)` = `sqj.b(g, sqh.p, g() + x, h() + y, 33)`, ảnh `i-npc-action-normal`.

- `f()` (0x10ad038) = `sqlp.H != null && sqlp.H.equals(this)`: NPC đang được chọn. [Đo code]
- `e()` (0x10ac52c) = `sqkv.o && sqin.r != null && sqkv.e.c == sqin.r.a()` (không có dấu phủ định: giả lập `kve.py`, checklist 08 #20): `sqin.r` là nhiệm vụ đang theo (`com.mh.sqmj(id, tên, mô tả, hạn)`), `sqmj.a()` (0x134af2c) = `f[h].e`, trường `e` của bước hiện tại `h` (`com.mh.sqpo`); so với mã chỗ `sqjn.c` của NPC. `o` đổi trong `sqkv.a_()` (0x10b0258): `n += 1`, `n ≥ 20` thì `n = 0`, `o = !o`; hàm dựng Java đặt `n = 0`, `o = false`, nên dấu hỏi tắt 20 tick đầu rồi hiện 20, tắt 20 (chu kỳ 1,6 s). Ảnh `quest` vẽ bằng `sqj.b(sql, sqh.r, …)` (0x10aae94) nên cỡ = `sqj.d × sqj.e` = 21 × 29 ở bậc 2 ([Cỡ vẽ theo bậc](#cỡ-vẽ-theo-bậc-tài-nguyên)). [Đo code + giả lập]
- Chạm ảnh chọn (`sqkv.c(x, y)` 0x10ae228, gọi từ `sqir.g` 0xfcf4a0 qua `sqlp.H.c`): chỉ khi NPC đang chọn, trúng trong ô
  `sqj.c(sqh.p) × sqj.d(sqh.p)` (0x10ae74c, 0x10ae950) = 35 × 38 ở bậc 2, đáy-giữa ở `(g(), h())`. Unity: `NpcView.SelectHitAt`
  chỉ trúng khi `Selected` (`MapEntitySpec.Npc.SelectHitWidth/SelectHitHeight`), gọi từ `MapView.TapAt` bước 1, trúng thì đi
  `TargetAct` (xét tầm, ngoài tầm thì đi tới), không mở thẳng hộp thoại ([chạm bản đồ](player-menu-ui.md#chạm-bản-đồ), 08/12). Ô thử tính cả bốn cạnh: x ∈ [g − 17, g − 17 + 35] =
  [g − 17, g + 18], y ∈ [h − 38, h] (giả lập `kv_c.py`, `captures/evidence-fix789b/rerun/kv_c.out`). Unity (sửa vòng 2): nút mép trái
  g − 17, rộng 36, cao 39 (`NpcPlacement.SelectHit`, `SelectHits`). Chạm thân NPC: hộp bản ghi, xem [chạm bản đồ](player-menu-ui.md#chạm-bản-đồ).
- Unity (bước 4, 01/12): `NpcView.Tick` đếm `n`, `o` theo tick của bản đồ; dấu `quest` 21 × 29 (`MapEntitySpec.Npc.QuestWidth/QuestHeight`, sửa sau xác minh 07/08/09) đáy-giữa ở `(A + C/2, B − 10)` khi `o` và NPC là `MapEntityLayer.QuestTarget`; ảnh chọn ở `NpcPlacement.BubbleBottom` = B − 39 / B − 15 tính lại mỗi khung. Bản offline chưa có nhiệm vụ nên `QuestTarget` = −1; mock đặt bằng `quest=<mã chỗ>+questticks=20` (`Games.Dev.MapPoses`). Từ 01/12 (checklist 02, bước 4): mỗi `QuestState.QuestStep` có `Place` (= `sqpo.e`), `HudState.Quest.Target` = `Place` của bước `QuestStepIndex` (−1 khi ngoài mảng, như `sqmj.a()`; giả lập `fix02/kve.py`: `sqmj.a()` 0x134af2c đọc `f[h].e`, −1 khi `h` ≥ số bước; `sqkv.e()` 0x10ac52c = `o && sqin.r != null && sqjn.c == sqin.r.a()`), `WorldScreen.SyncQuestTarget` đẩy nó vào `MapEntityLayer.QuestTarget` khi đổi giá trị hay đổi bản đồ (lớp mới chỉ nhận giá trị ≥ 0, để mock `quest=` không bị ghi đè). Bản offline chưa có gói nhiệm vụ nên `Place` vẫn −1 trừ khi nguồn dữ liệu đặt. Online (sửa 03/12): trước đó gói Quests của server bản làm lại không có trường chỗ và `WorldScreen.ApplyQuests` không đặt `Place`, nên không NPC nào có dấu hỏi; nay gói QuestGoals (S2C 27, ngay sau Quests, Quests giữ bố cục cũ) mang `u32 chỗ` = mã NPC mỗi bước (`ffffffff` khi không có, như `npcId` −1 của s2c/39) ([quest-pathfind](quest-pathfind.md#dấu-hỏi-online)).
- `g()` = `A + C/2`; `h()` = `B − (e() ? d() + 10 : 15)`, `d()` = `sqj.d(sqh.r)` = cao ảnh quest (0x10adb90, 0x10ac160). [Đo code]

**Đối chiếu ảnh s0s** (M1, camera (0, 604)): khung 0 của `110020` nửa cỡ ở **(480,5; 842)**; code cho A = 480, B + 7 (lớp vật) = 842,
mảnh của bước 0 lệch dy 2 điểm ảnh → 843 (lệch 1 trong sai số dò camera); tên vàng giữa 502, code `A + C/2` = 503. [Đo ảnh, khớp code]

Unity (`NpcPlacement`): đúng công thức A, B ở trên (`RecordLeft`, `RecordTop`, `Sprite`), tên ở `(A + C/2, B − 20)`, ảnh chọn đáy ở
B − 15; cả lớp dời xuống `MapEntityDraw.Drop` = 7. NPC, cổng, quái đều vẽ **sau lớp ô** (trên s0s Hương Lão đè lên cỏ, hoa hồng nằm sau
tay), trước nhân vật. [Đo ảnh; thứ tự vẽ trong code: Còn mở]

## Cổng: biển `sqfu` (loại 0) và vòng xoáy `sqij` (loại 1)

**Lớp nào cho loại nào** (`sqir.J()` 0xee3c40, vòng qua `sqlf.k.l` = `sqjn[]` của s2c/11, 0xeedadc…0xef0618): `sqjn.a` (loại) = 1 →
`new sqii(sqir.R (sqij), jn)`; = 0 → `new sqfu(ảnh biển, jn, rộng bản đồ)`; còn lại (2) → `new sqkv(sqdw.a(jn.i + 9), jn)`, thiếu
tấm thì `new sqkv(sqpt.a(jn.i, …), jn, 1)`. Vậy `sqjn.a` là loại, `sqjn.c` là mã chỗ (so với `sqmj.a()` trong `sqkv.e()`). [Đo code]

- **Biển** `new sqfu(ảnh, sqjn, rộng bản đồ)` (jadx): `sqjn.d / 48 < số cột / 2` thì `b(0)`, A = 0 (mép trái, ảnh lật: mũi tên chỉ
  trái), không thì `b(1)`, A = rộng bản đồ − C; `B = (sqjn.g − D)/2 + sqjn.e`. Ảnh `gate.png` 192 × 96 vẽ nửa cỡ 96 × 48. Vẽ
  `sqfu.a_` (0xce4360): ảnh, rồi tên bằng `sqey.p` màu mặc định (trắng, có bóng), căn giữa (1), ở `A + C/2` (0xce5cdc:
  `(… + C/2) + tx`) và y = `sqfu.c(B, D)` + ty. `sqfu.c(a, b)` (0xce70a0) = `a + Math.round(b·11.0·(1/32)) − 11` (hằng `fmov 11.0`,
  `0x3d000000` = 1/32, phương thức `round (F)I` giải từ pool 0x5c69/0x1999), D = 48 → B + 6. Frida M1: C = 96, D = 48, `k` = 96,
  `l` = 192 (rộng ảnh `gate.png`), `c` = 64, `d` = 0 trái / 1 phải. [Đo code + Frida]
- **Frida + ảnh điện thoại 30/11**: biển "Cổ Phong" (bản ghi (34, 336)) có `jn.d` = 27, `jn.e` = 480, A = 0, B = 480; ảnh
  `captures/mob1-2026-11-30/m1-signpost-cam0-230.png` (camera dò ra (0, 230)) có đỉnh 488 ≈ B + 7 (lớp vật), mũi tên chỉ trái; chữ giữa
  dòng ở đỉnh + 14 = 6 + 17/2 (`sqey.p.b()` = (int)(14,58·1,2) = 17). Mock `npc-phone` khớp. [Đo code + Frida + ảnh]
- **Vòng xoáy** `sqii(sqij, sqjn)`: `A = (jn.f − W)/2 + jn.d`, `B = (jn.g − H)/2 + jn.e` với W × H = C × D của `sqij` (Frida: 41 × 41,
  hộp 82 × 82 ÷ 2); tên vàng ở `A + sqij.C/2` (0xe7d51c), đỉnh `B − sqii.c` (64, 0xe7d840); tấm 9206 (4 bước × 2 nhịp) hay
  `magic_gate.png`. Dùng cho chỗ loại 1 (M15 Luyện Ngục), gói Map của bản Unity chưa gửi. [Đo code + Frida]
- Unity (bước 4, 01/12): gói Map của remake chỉ có hai danh sách (NPC, cổng), nên `npm run export:entities` ghi mã các chỗ loại 1 của mọi `s2c/11` đã bắt vào `maps[].vortices` của `MapEntities.json` (M15: 1000–1003, 1006; M18–M21: 17–20; M24: 23). `MapEntityLayer` dựng `VortexView` (tấm 9206, động tác 0, `PortalPlacement.Box`, tên vàng ở `B − 64`) cho chỗ có `type` = 1 hoặc có mã trong danh sách đó. Server remake cần gửi các chỗ này trong danh sách cổng.

## Quái (`sqkf`, `sqkg`)

Đối chiếu video điện thoại 30/11 (`captures/mob1-2026-11-30/mob1.mp4`, 10 s, M1 khu 1, camera (0, 230), không chạm quái): một Gà Điên
đi qua lại giữa cột ~2 và cột 7 của hàng 10, **liền một mạch** (không dừng), quay đầu ở hai đầu, 4,0 đơn vị/tick (213 điểm ảnh/giây
= 99 đơn vị/giây = d(3) ở 25 tick/giây). [Đo video]

**Sinh.** s2c/43 của giao thức 0.0.7 có thêm `u8 e; i32 f; i16 cột; i16 hàng` cho mỗi quái (`mobRecord` trong `src/protocol/world.ts`):
33 ô của M1 đúng là 33 ô 2 của lớp 3 (Gà Điên (5, 10), (15, 20), (19, 20)…). `sqir.a(sqkh[], boolean)` (0xef66c4) tách danh sách; `sqir.b(List)` (0xf027f4) gọi
`sqir.a(cột·48, hàng·48, sqkh, Texture)` (`mul` với `sqjp.b()` ở 0xefe224). Trong `sqir.a(x, y, sqkh, Texture, bool)` (0xf0fbf4):

- tấm: `sqdw.a(kh.i + 8)` (0xf10ea4); `kh.i` = `sqkh.a(e)` = `e·10 + 100000` (`madd` ở 0x1069828) với `e` là byte thứ hai sau ô hệ
  của s2c/43 0.0.7 (`f` là `kh.j`). Frida: Gà Điên e 0 → 100000, Heo Mọi 1 → 100010, Kẻ Gây Rối 2 → 100020, Sơn Tặc 3 → 100030, Chỉ
  Huy Sơn Tặc e 7 (f 86) → 100070, Thủ Lĩnh Sơn Tặc → 100070 (j 85). Trước đây xuất theo f (100860) là sai, đã sửa trong export;
  không có thì quả cầu `sqdw.a(9000 + kh.c >> 1)` (0xf10cec; 9000 lửa, 9001 sét, 9002 băng, như game 1.0.3 trên ảnh g1/c2), cuối cùng
  ảnh `monster`/`zap`/`ice` của `com.tlgdx.twelvelord.sqy`. [Đo code + Frida]
- hitbox `kf.b(A, B, C − d(12), d(20))` (0xf12ddc; 0x14 ở 0xf12b30 = cao 30); `kf.i = d(sqtf.a(2, 4))` (0xf13228); hộp `kf.a_(x + 48 − C, y + 48 − D)`
  (0xf13574…0xf139b8); `kf.c(0, sqtf.a(2, 3))` (0xf13cb4): trạng thái 0, hướng ngẫu nhiên; nhãn `g(d(2))`, `f(d(2))` → K = 3,
  J = K − (3 + O/2). Frida (12 quái): K 3, J −8, O 17, `y` = C/2, hitbox.c = C − 18, hitbox ở đáy hộp cao 30, `i` ∈ {3, 4, 6}. [Đo code + Frida]
- Frida: B của cả 34 quái M1 = `hàng·48 + 48 − D` đúng ô (`kh.k`, `kh.l`) (Gà Điên hàng 14 → 649, Heo Mọi hàng 21 → 995, Chỉ Huy hàng
  20 → 916). Video mob1 thấy hộp vẽ ở 466…537 (B + 3 = 460): 6…7 đơn vị là lớp vật (`MapEntityDraw.Drop` = 7, đo bằng drawhook.js), không
  phải B. Bỏ `SpawnSink` cũ. [Đo code + Frida]

**Đi.** `sqir.e_()` (0xf19ea8) mỗi tick gọi vật lý nhân vật `sqcf.a` và, cho mọi quái trừ con đang đánh (`sqir.S`), `sqkg.a(kf,
sqir.M, sqir.H)` (0xf24110). `sqir.M` = lớp 3 chép thành byte[][] (`sqir.a(byte[], int, int)` 0xf161e8 từ `sqlf.k.j`). `sqkg.a`
(0x1065edc): `kf.a_()` (hoạt ảnh); nếu `kf.b()` (= `sqkf.m`, trạng thái) khác 0 thì chỉ kẹp bản đồ; không thì
`kf.d(a[h]·i, b[h]·i)` (A += …, `sqkf.a` = {0, 0, −1, 1}, `sqkf.b` = {−1, 1, 0, 0}), hàng `(B + D − d(5))/48`, cột
`(A + (h == 3 ? hitbox.c : 0))/48`, ô khác 0 thì `kf.c(0, h')`; rồi `sqt.a(kf)` (0x7384b0) kẹp trong bản đồ, bị kẹp cũng quay đầu.
Trạng thái khác 0 chỉ khi đang đánh (`kf.b(1)` ở 0xf24870). Không có hẹn giờ nghỉ nào. [Đo code] Ô 2: video cho thấy Gà Điên đi qua
ô 2 (cột 5): đúng code, vì `sqir.J()` (0xee6680…0xee6e30) gom mọi ô 2 vào danh sách chỗ sinh `sqir.p` (`sqmh(cột, hàng)`) rồi ghi 0 vào ô đó (`bastore(M[hàng], cột, 0)`). [Đo code, video khớp]

**Vẽ** `sqkf.a_(g, x, y)` (0x104e4a0): `kf.b(g, x, y)` (0x1053374) vẽ hình ở `(A + x, B + e() + y)`, `e()` (0x1052ca8) = K = 3 khi có
tấm; rồi nhãn: hộp NinePatch `com.d.sqk.az` = **`ui/dim_plate.png`** (`com.d.sqk.b` 0x241991c: `sqk.a(cstrings[86])` ở 0x24340a8,
`cstrings[86]` tạo ở 0x247a820 từ pool + 0x2944a = "ui/dim_plate.png"; trường "az" pool 0xd86a; `new sqr(…, 4)`; Frida: 12 × 12, lề 4,
màu trắng; ảnh: đen 77/255, bo 2 điểm ảnh) ở
`(A + C/2 − (N + ô)/2, B + J − O/2)`, cao `O = sqey.o.b() + 2`; ô hệ `sqds.b(g, trái, đỉnh + (O − 15)/2, f())` với
`f()` (0x105fd6c) = `kh.c ≤ 5 ? kh.c >> 1 : −1`, rộng `sqds.f + 2` = 17; tên `sqey.o.a(g, tên, trái + 17, đỉnh, 8)` màu `sqkf.L`,
rồi `setColor(WHITE)`; con đang chọn (`sqlp.I`) có thêm `iconfocus` (`sqh.q`) trên nhãn. [Đo code]
O = `sqey.o.b()` + 2 = (int)(12,5·1,2) + 2 = 17 (Frida: getLineHeight() 12,5, `sqkf.O` 17); ảnh chụp 30/11: hộp cao 37 điểm ảnh
= 17,1 đơn vị. Hình lật khi đi sang phải: drawhook.js thấy cờ của `sqdx.a` = 2 khi A tăng, 0 khi A giảm. [Đo code + Frida]

**Màu tên** (init 0x10480a0, cố định cho cả đời quái; sửa 01/12 theo r2: nhánh `cmp w8, 1` 0x1049680 đọc `RED` ở 0x10497c8, nhánh `cmp w8, 2` 0x1049678 đọc `GOLD` ở 0x1049a20): `kh.g` = 1 → `Color.RED` (1, 0, 0, 1); = 2 → `Color.GOLD` (1; 0,8431; 0; 1);
không thì `kh.d − sqcc.M` ≥ 5 → `Color.CYAN` (0, 1, 1, 1), còn lại (cả ≤ −10 lẫn −9…4) `Color.WHITE`. Phông `sqey.o` = chelthmsd12,
bóng `sqb.v` (0, 0, 0, 0,75). [Đo code]
`kh.g` là byte `d` của bản ghi quái trong `s2c/43` / `s2c/1177` (`sqki.a` ghi a, b, d, c, e, f rồi `g` ở 0x106b3dc). Gói đã bắt: Chỉ Huy Sơn Tặc g 2 (vàng); Thủ Lĩnh Sơn Tặc, Tướng Xích Vũ, Tướng Thiết Kích, Tướng Vũ Kình, Tướng Nham Hổ, Thạch Khôi g 1 (đỏ); mọi quái thường g 0. Export lấy `kind` từ byte này; boss chưa bắt được gói nào (Tướng Thiết Hổ, Tướng Trấn Vũ, Đàm Xuyên, Hào Trưởng phía Bắc/Nam, Tướng Hùng Liệt) để `kind` 0. Unity `MobSpec.NameColor.RedKind = 1, GoldKind = 2`.

Unity: `MobWalker` (sinh, bước, quay đầu), `MobLabel` (nhãn, ô hệ, tấm quả cầu) trong `Core/Map/MapEntities.cs`; `MobView` trong
`Runtime/UI/Screens/World/MapEntities.cs`. Bản đồ có ô của server trong `MapEntities.json` (M1, M4, M7, M11, M12, M18–M21) dùng đúng
ô đó; bản đồ khác xáo các ô 2.

Ô sinh, đường đi (cột, x từ…tới) của từng quái trên 17 bản đồ đã bắt ô, đối chiếu video/Frida, sinh lại sau trận: [mob-paths](mob-paths.md).

## Hộp thoại NPC

Lời và dòng của từng NPC: [14-npc](events/14-npc.md#danh-sách-npc). Hộp là **`com.g.e.sqey`** (scene2d, cha `com.g.h.sqg`), không
phải `com.f.sqa`/`sqcs` như ghi trước: `sqlf.a(String, String, Array)` (0x1163eb0) lấy `com.g.sqa.j()` → `sqey`, gọi `a(tên)`, `b(lời)`,
`a(sqlf.F())` (chân dung = ảnh `q` của NPC) rồi `a(Group, Array)` (`sqg.a` 0x3048200: thêm vào stage, `validate`, `toFront`,
`setVisible(true)`). Toạ độ stage, y lên từ đáy (libGDX). [Đo code]

| Phần | Code | Địa chỉ |
|---|---|---|
| Bề ngang | `g = (int)(W·0,4·0,5)`, `h = (int)(W·0,6)`, `i = h − 40` (máy ngang: `sqo.g` false) | `sqey.layout` 0x2b2b678 (hằng 0,4 ở 0x5c7c68, 0,6 = 0x3fe3333333333333) |
| Cao hộp | `j = J.b() + I.b()·số dòng(lời, i) + 40` | `sqey.a()` 0x2b2a1ac |
| Đáy hộp | `sqg.c() = sqg.b() + 114`, `sqg.b() = com.g.t.sqag.a(sqo.g, 2)` = 2 khi máy ngang (trả tham số) | 0x304bb00, 0x304b780, 0x36a2158 |
| Khung | NinePatch `com.d.sqk.aC` = `ui/npc_talk_box.png` (cstrings[89] pool 0x28f56, trường "aC" pool 0x1ce90, `sqr(…, 8)` 0x2436034; Frida 24 × 24, lề 8) ở `(g, sqg.c(), h, j)`; vẽ sau `sqg.draw` (nút) và chân dung, trước tên và lời | `sqey.draw` 0x2b2c9cc (0x2b2cc3c, 0x2b2d470, 0x2b2dd70) |
| Tên | `sqey.J` (regular18), `Color.BLACK`, `(g + 20, đỉnh − 20)`, căn trái (8); rồi `Color.WHITE` | 0x2b2e208…0x2b2ed3c |
| Lời | `sqey.I` (regular16), BLACK, `(g + 20, đỉnh − 20 − J.b())`, rộng `i`, căn giữa (1) | 0x2b2f1bc…0x2b2fe50 |
| Chân dung | ảnh `p` chia `sqk.b()`, x = g + 8, đáy = đỉnh hộp − 6 (hằng `m` = 8, `o` = 6 của jadx) | `sqey.a(Batch, float)` 0x2b2ff2c |
| Hàng nút | ScrollPane `(0, sqg.b(), W, 114)` | `sqg.layout` 0x304ab80 (114.0 = 0x405c800000000000) |
| Nút | `com.g.c.sqa(nhãn, sqey.r (chelthm16), 114, 114)`; `f = 16 + 120·n + 16`; x đầu `(W − f)/2 + 16` (W &gt; f) hay 16; bước 120; `Rectangle(x, 0, 114, 114)`; vẽ NinePatch `sqk.ab` = `ui/btn_blue.png` (thường) / `sqk.ac` = `ui/btn_blue_pressed.png` (bấm), lề 14 (Frida: 124 × 40, 105 × 40) | `sqe.a` 0x3037728 (0x3038fd8, 0x3039844), `sqe.layout` 0x3039cd0 (0x303ae8c), `sqa.a` 0x27e5ccc |
| Chạm ngoài hộp | `com.g.h.sqh.clicked` → `sqg.a()` → `hide()` rồi `sqc.z()` của người nghe | 0x30451c0, 0x3047830 |
| Cao dòng | `com.a.sqd.b()` = `(int)(BitmapFont.getLineHeight()·1,2)` với phông msdf (`com.a.sqa`), không thì `(int)getLineHeight()`. Frida: J 18,75 → 22, I 16,67 → 20, o 12,5 → 15, p 14,58 → 17, r 16,67 → 20 | 0x6c84fc |

Ảnh `g1/c2.png`, `ct1/d3.png` khớp: hộp 213…853 (= 0,2·1068 … +640), đáy 384 (= 500 − 116), nút đầu ở 294,4 (= (1068 − 512)/2 + 16),
bước 120, chân dung lệch 8 và lún 6; cao hộp 82/102 cho J.b() + I.b() = 42, I.b() = 20. Phần xanh của nút trên ảnh hẹp hơn
`Rectangle` (113 × 107) vì ảnh `btn_blue.png` có viền trong suốt. [Đo code + Frida; ảnh để đối chiếu]

Bản làm lại (`NpcDialog.ButtonRow`): hàng nút là `ScrollRect` ngang rộng W ở đáy `sqg.b()`, nút đặt theo `NpcDialogLayout.ButtonX`;
hàng rộng hơn màn (màn dọc 500: menu Chế tạo của Pháp sư 6 nút, f = 752) thì vuốt ngang tới các nút sau. Trước 05/12 nút
vẽ thẳng lên màn nên màn dọc chỉ thấy 4 nút đầu.

## Đồ rơi trên bản đồ

Đọc trong 1.1.2, kiểm bằng giả lập (checklist [08](checklist/08-end-drops-npc-pet.md) #9–#16). [Đo code + giả lập]

| Phần | Code | Địa chỉ |
|---|---|---|
| Lớp, hình | `com.mh.sqhf extends sqhj`: ảnh `sqh.d` = `itemchest` (bảng ảnh: 25 × 18, nhưng cỡ vẽ ở bậc tài nguyên 2 = tệp 76 × 55 / 2 = **38 × 27**, xem [Cỡ vẽ theo bậc](#cỡ-vẽ-theo-bậc-tài-nguyên)), 1 khung, không vẽ chữ hay số lượng | `sqhf` jadx; `sqir.a71` 0xfa8160 |
| Tạo | `s2c/1182`/`1184` → `sqir.a71`/`a73` với bản ghi `sqhl(món, giây còn lại, x, y)`: `u` = giây còn lại, `a_(x, y − D)` (đáy hòm ở y), `f = ±1` ngẫu nhiên (`sqtf.a(2)`), thêm vào `sqjl.i` | 0xfa53ec, 0xfae9e0 |
| Nảy | mỗi tick `sqhg.a`: pha 1 `y −= b; b −= 1`, `b` về 0 thì sang pha 2 ngay tick đó; pha 2 `y += b` rồi `b += 1`, trần 4 (`b` đầu = `sqjp.a(3)` = 4). Đáy: −4, −7, −9, −10 (pha 2), −10, −9, −7, −4, rồi +4 mỗi tick | `sqhg.a4` 0xdb4b8c |
| Chạm đất | mỗi tick pha 2, chỉ ở **hàng `đáy mới / 48`**: ô cột mép phải `(A + C)/48` dốc lên (`(t & 0x41) == 0x41`) → dừng ở `đỉnh hàng + 48 − C − (A − mép ô)`; không thì ô cột mép trái `A/48` dốc xuống (`(t & 0x42) == 0x42`) → `đỉnh hàng + (A − mép ô)`; không thì đất `t & 0x10` ở cột giữa `(A + C/2)/48` → đỉnh hàng, **kể cả khi đáy đã nằm sâu trong hàng đất** (bật lên đỉnh hàng; M12 x 629 đáy 255 → 240). Ô ngoài lưới là 0. **Không có sàn ở đáy bản đồ**: hòm rơi mãi (`captures/evidence-fix789b/a4_bottom.out`) | `sqhg.a3` 0xdb3b9c, `sqt.d/e/f` 0x73794c / 0x737bec / 0x737d44 |
| Kẹp ngang | mỗi tick (pha 1 hai lần, pha 2 và 0 một lần) `sqhg.b` 0xdba67c: kẹp A vào [0, cột·48 − C]; nếu `f ≠ 0`, dò ô hàng `(B + D/2)/48`, cột `(A + C)/48` (f = 1) hoặc `A/48` (f = −1); `sqt.h(t)` = `(t & 0x42) == 0` thì A = (cột − 1)·48 (f = 1) hoặc (cột + 1)·48 (f = −1) và `f = 0`. M12 x 4300: A 4272 (f = 1) / 4282 (f = −1) | `sqhg.b` 0xdba67c, `sqt.h` 0x7381f0 |
| Thứ tự vẽ | `sqjl.i` vẽ sau NPC, trước quái và người chơi | 0xfffab4 |
| Hết hạn | `g.h()` = giây từ lúc tạo; `h ≥ u` thì đảo hiện/ẩn mỗi tick; `h ≥ u + 1` thì xoá, đóng hộp Nhặt của hòm đó, bỏ chọn | `sqhf.b_3` 0xdafd04, `sqir.L25` 0xf529a8 |
| Dấu chọn | hòm đang chọn (`sqlp.J`): `iconfocus` neo 33 (đáy-giữa) ở `(A + C/2, B − sqjp.a(4))` = B − 6, vẽ cả lúc nháy tắt | `sqhf.a_4` 0xdb0f2c |
| Nhặt | chọn hòm rồi chạm → `sqir.c(sqhj)`: hộp món với hai nút "Nhặt" / "Bỏ qua"; "Nhặt" gửi `c2s/1188 (uuid)`. `s2c/1183` xoá hòm ngay (không bay, không âm), đóng hộp nếu đang mở | `sqir.c81` 0xfca2d8, `sqir.b72` 0xfa9edc |
| Đổi mục tiêu | `sqlp.i()` duyệt người chơi → NPC → quái → đồ rơi (`sqjl.d, f, g, i`) | 0x126dcb8 |

Unity (bước 4, 01/12): `Core/Map/GroundDrop.cs` (nảy, hết hạn, nháy, `Focus`), hằng `Core/Map/DropSpec.cs`; vẽ ở
`MapView.Drops.cs` trong nút "Drops" của `MapEntityLayer` (giữa "Places" và "Mobs", cùng lớp vật +7); chạm hòm chưa chọn thì chọn, chạm
lần nữa mở hộp món (`PickupWindow`, `ItemInfo` với hai nút); "Nhặt" → `IMapEventSource.Pick` → `MapView.RemoveDrop`. `SwitchTarget`
xoay thêm qua đồ rơi sau quái. Còn mở (không đoán):

- **Trôi ngang:** không có (`c` = 0 sau hàm dựng, `A += c·f`); `f` chỉ dùng cho kẹp ngang ở bảng trên.
- Unity (sửa vòng 2, 02/12): `GroundDrop.Move` theo đúng bảng trên: chuyển pha cùng tick, dò một hàng `đáy / 48` (dốc phải, dốc trái,
  đất giữa) không loại hàng đã vào, không sàn đáy bản đồ, `Side` kẹp ngang + bật khỏi tường mỗi tick (`DropSpec.SideOpen` = 0x42),
  `Dir` về 0 sau khi bật. So từng tick 255 ca ngẫu nhiên (M1, M7, M12, M24; cạnh tường, trong hàng đất, ngoài bản đồ), 120 tick mỗi ca:
  trùng hết (`captures/evidence-fix789b/drop-native.out` = `drop-remake.out`; 54 ca có bật tường). `DropSpec.Width/Height` = 38 × 27.
- Unity (sửa sau xác minh vòng 3, 02/12): pha lên gọi `Side` **hai lần** như game (`sqhg.b` ở 0xdb7094 trong nhánh lên và 0xdb7204 chung),
  nên hòm sinh sát cột biên bị chặn được kẹp lại ngay tick đầu (M24 x 8 hướng +1: A = 0 chứ không −48; x 2112 hướng −1: 2122 chứ không
  2160). So lại 4 ca cạnh biên và 59 ca của vòng 3 với native: trùng hết (`captures/evidence-fix789c/a4/cmp.out`).
- Hộp món hiện ở giữa như cửa sổ thông tin vật phẩm; bố cục riêng của hộp Nhặt chưa đọc.

### Cỡ vẽ theo bậc tài nguyên

`com.mh.q.sqh` giữ cỡ “logic” của ảnh, nhưng `sqj.e2` 0x1e060dc dựng ảnh đã nạp với `d = sqh.a(Z, max(1, tệp / bậc), logic)`
(`sqh.a(II)` 0x1d633d0 chia nguyên, `sqh.a(ZII)` 0x1d643c4 = `Z ? số đo : logic`, `Z = sqk.b(bậc)` 0x6f507c đúng với bậc 1, 2, 4), và
`sqj.b(sql, sqc, x, y, neo)` 0x1e20a3c vẽ `sql.a(tex, x, y, sqj.d, sqj.e, neo)`. Ở bậc 2 (máy đo): `itemchest` 38 × 27, `iconfocus` 32 × 23,
`quest` 21 × 29, `i-npc-action-normal` 35 × 38 (giả lập `captures/evidence-fix789/qje2t.py`, `sqjb.py`).

### Đồ rơi Online

Từ 04/12 (trước đó Online không vẽ, không nhặt được đồ rơi): `WorldScreen.Ground.cs` dựng hòm theo `RemotePlayers.Ground` (GroundList,
GroundAdd, GroundRemove) mỗi lần màn bản đồ dựng xong và mỗi lần server đổi danh sách (`GroundChanged`): bản ghi `(món, giây còn lại =
ms còn tới khi mất / 1000, x · 1,5, y · 1,5)` như `sqir.a71` (A = x, đáy ở y, hướng ±1 ngẫu nhiên); món server đã xoá thì bỏ khỏi bản đồ.
"Nhặt" (tay hay tự động) gửi PickUp; hòm chỉ mất khi server trả GroundRemove (nhặt được, người khác nhặt, hết hạn; từ 09/12 cả khi
nhặt món server không còn). Hòm hết giờ trên client (`GroundDrop.Expired`, u + 1 giây) mà server chưa gửi GroundRemove thì
`WorldGround` nhớ mã, không vẽ lại ở lần `GroundChanged` sau cho tới khi món rời danh sách của server (sửa 12/12: trước đó hòm hiện lại
với giờ mới). Gói Zone (vào bản đồ, đổi khu) bỏ hết đồ trên đất của khu cũ, vì khu mới không có món thì server không gửi
GroundList (trước 09/12 hòm khu cũ nằm lại, nhặt không được). Server cho nhặt ở đâu cũng được ([drops.md](../../game-server/docs/rules/drops.md)), tự nhặt thì theo
[luật riêng](#tự-nhặt-sau-trận).

### Tự nhặt sau trận

`WorldPickup` (`WorldScreen.Pickup.cs`), phần thêm của bản làm lại. Chạy theo trận, không theo tự động: ra khỏi trận nào của mình cũng nhặt,
dù tự động đang chạy, tạm dừng, vừa dừng hay chưa bật. Trước 16/12 chạm màn hình, bấm Dừng hay hết giờ tự động ngay sau trận tự động là rương
còn lại nằm lại đất tới lúc mất.

- **Lúc nào**: từ lúc ra trận, mỗi tick xin nhặt tối đa một rương, cả khi hộp kết quả còn mở và khi tự động đã đi tìm quái; thôi sau 5 s
  (`Loop.PickMs`) không có rương nào để nhặt. Đang vào trận mới thì không xin (server từ chối nhặt trong trận). Vừa tự nối lại và vào lại
  game cũng nhặt một lượt như vừa ra trận (`GameApp.TakeRejoined`); server đưa vào khu khác thì rương ở khu cũ không thấy được.
- **Rương nào**: rương của mình ở bất kỳ đâu trên bản đồ (server cho nhặt ở đâu cũng được: trận rơi nhiều món, đứng lơ lửng lúc thách
  đấu), rương khác trong ±200 × ±120 quanh chân; chỉ các loại đang tích ở Cài đặt › NHẶT ĐỒ, trang bị thì phải đúng giới
  (đồ nam, đồ nữ) và phẩm chất đang tích ([lọc trang bị](auto-fight-original.md#khác-với-bản-làm-lại)). Nguyên liệu của
  [sự kiện Noel](hud-windows.md#sự-kiện-noel) đang diễn ra thì luôn nhặt, không theo ô nào.
- **Của mình hay của người khác**: `Owner` của GroundAdd là mã nhân vật, gói SelfId là 100000000 + mã đó (`ServerGround.DroppedBy`). Rương
  người khác còn giữ riêng (`ProtectMs`) thì bỏ qua, vì server từ chối "Không thể nhặt vật phẩm của người khác"; hết giữ riêng thì nhặt. Trước
  16/12 client đoán mã của mình từ rương rơi quanh chỗ đánh, nên có lúc thử rương người khác hay nhận nhầm người. Chưa nhận SelfId thì
  cứ thử các rương trong tầm.
- **Bị từ chối** (túi đầy, quá trần tiền): mỗi rương chỉ xin một lần, server báo một câu; túi có thêm ô trống thì xin lại. Tự động không chờ
  trả lời khi túi đã hết ô trống.

Test: `WorldPickupTests`.

### Đồ rơi trong bản offline

`Games.Dev.MockMapEvents` (`IMapEventSource`, đăng ký ở `MapEvents.Source`): sau mỗi trận đánh quái thả một hòm (món 415, 600 s) ở chỗ
con quái, `Pick` luôn nhận, thỉnh thoảng cho người chơi giả nói (bóng chat). Kịch bản mock: `fix07:drop:M1+x=400+y=600+dropticks=3+select=1`,
`fix07:pickup:M1+x=400+y=600`.

## Unity

| File | Việc |
|---|---|
| `games/Assets/Games/Core/Art/FxSheet.cs` | Đọc `.fx`, bước theo nhịp, gốc theo cờ neo |
| `games/Assets/Games/Core/Map/MapEntities.cs` | `MapEntityDraw`, `NpcPlacement`, `PortalPlacement`, `MobLanes`, `MobWalker`, `MobLabel`, `MobNameColor`, `NpcDialogLayout` |
| `games/Assets/Games/Runtime/UI/Screens/World/MapEntities.cs` | `MapEntityLayer`: vẽ NPC/cổng/quái trong `MapView`, chạm NPC |
| `games/Assets/Games/Runtime/UI/Screens/World/FxView.cs` | Vẽ một bước `.fx` bằng RawImage |
| `games/Assets/Games/Runtime/UI/Screens/World/NpcDialog.cs` | Hộp thoại (offline: chọn dòng chỉ đóng hộp) |
| `games/Assets/Games/Runtime/UI/Screens/World/MapEntityArt.cs` | ScriptableObject `Resources/MapEntityArt.asset` (cả 4 ảnh NinePatch `labelPlate`, `talkBox`, `button`, `buttonPressed`, cắt 9 mảnh bằng `NinePatch()`) |
| `src/cli/export-map-entities.ts` | `npm run export:entities`: sinh `MapEntities.json` (NPC id → p, q, lời s2c/57; quái, boss) và `MapEntityArt.asset` |
| `games/Assets/Games/Tests/EditMode/MapEntityTests.cs` | Test `.fx`, chỗ NPC/cổng theo số Frida, lớp 3 M1, quái sinh/đi lại, lớp vật +7, hộp thoại |

Gói Map của server Unity không có `p`, `q` của NPC, nên client tra theo id NPC trong `MapEntities.json`. Kịch bản mock: `npc-m1`,
`npc-mobs`, `npc-talk:102`, `npc-talk:104` (UiMock, khối `// NPC`).

## Còn mở

- **Chỗ cộng 7 của lớp vật.** Đo được (drawhook.js: y truyền vào `sqkf.a_` = −camera + 7), nhưng chưa thấy trong code. Đã xem:
  `sqt.a(sql)` 0x72e6bc (cập nhật camera `sqt.d` từ `sqt.n`), `sqt.b(sql)` 0x72b5d4 (nền `sqt.o[]` qua `sqsq.a/b`), `sqir.a(sql, x, y)`
  0xed3e9c (gọi `sqir.b(sql, II)` với hằng 88/78/4 — HUD). Chưa xem: vòng vẽ vật trong `sqt.c(sql, II)` 0x728c70 / `sqt.b(sql, II)`
  0x726218 (lift có, chưa đọc hết). NPC chưa hook trực tiếp (không có NPC trong khung lúc hook); ảnh s0s cho +6…7.
- **Bộ đọc s2c/11 → `sqjn`.** Công thức `ceil(3x/2) − d(w)/2` lấy từ Frida + gói (10/11 bản ghi M1). Bản ghi "Bản đồ" đã bắt có
  x = 32, w = 64 mà `jn.d` lúc chạy = −48. MT1 (03/12) bắt `s2c/11` cùng phiên: x = 0, w = 64, f = 96 → `ceil(0) − 96/2` = −48, khớp
  công thức ([map-travel](map-travel.md#hộp-cổng-và-hộp-npc-bd1-frida-mt1)). Hàm đọc
  chưa tìm thấy: `sqjo.a(sqm, sqjn[])` 0x101dcc4 chỉ gán `k`; `sqne`/`sqjh` không đụng `sqjn`.
- **Thứ tự vẽ** (vật sau lớp ô, trước nhân vật): đo trên ảnh, chưa đọc vòng vẽ của `sqt`.
- **Ngưỡng chọn đích** của `sqlp.o()` (0x127dea0) chưa đọc; Unity chọn NPC bằng chạm.
- **`iconfocus` (`sqh.q`)** (vị trí đã giải ở checklist 01 #83: đáy-giữa `(A + C/2, B + J − 15)`, không phụ thuộc O; Unity `MapView.FocusBottom`, vẽ theo vị trí đã làm mượt của quái): focushook.js (hook `sqj.b` 0x1e20a3c/0x1e21510 3 s) không bắt được lần vẽ nào vì lúc đó không quái nào
  được chọn (`sqlp.I` null); không chạm quái được (tài khoản bị cấm EXP), nên nhịp nhún của ảnh này chưa đo.
- **Hộp thoại trên máy** (npcdialog.js đọc `com.g.e.sqey` đang mở): chưa chạy vì phải chạm NPC; bố cục đã đọc đủ trong code.
- Quái sinh lại sau trận: gói đã rõ ([mob-paths](mob-paths.md#sinh-lại-sau-trận): sau trận game nạp lại `s2c/11` + `s2c/43`, con vừa
  đánh có mặt ngay ở đúng ô sinh cũ, 24/24 trận). Còn mở: `sqir.a(sqkh[], boolean)` dựng `sqkf` mới (về `A0`, bốc lại tốc độ, hướng) hay giữ con cũ.
- Ảnh chụp vòng xoáy 9206 (cổng loại 1).
- M24 Hang Bạch Hổ: tảng đá mắt đỏ, tượng sư tử vàng và lò lửa hiện trong mock `world:M24` từ lớp ô của bản đồ (không phải quái); boss Bạch Hổ Thống Lĩnh có ô (−1, −1) trong s2c/43, vẽ theo s2c/1275 chưa làm.
