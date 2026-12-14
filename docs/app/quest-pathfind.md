# Dấu hỏi trên NPC và "Ấn để tìm đường" (REA 03/12, REA lại 05/12)

Binary: APK 1.1.2 (`captures/apk-1.1.2-vc9`, cùng bản với mọi địa chỉ khác trong docs/app). Bản 1.2.0 đổi tên lớp
(`com.mh.sqpo` ở 1.2.0 là lớp khác), chưa đối chiếu. Bằng chứng: `captures/evidence-questpath-0312/` (trace JNI `jni/*.trace`,
giả lập `*.py` + `*.out`, chạy bằng harness `captures/evidence-verify3-0105/harness/E.py`). REA lại 05/12 (bốn phần độc lập, mỗi phần
có `REPORT.md`): `captures/evidence-questpath-0512/verify/` (kiểm lại toàn bộ 03/12), `targets/` (loại đích 2–4, cờ sẵn sàng, vào trận),
`map/` (đi qua cổng, gói s2c/1274), `algo/` (thuật toán tìm đường `sql`/`sqy`).

## Tóm tắt

| Câu hỏi | Trả lời |
|---|---|
| NPC của bước nhiệm vụ có dấu hỏi không? | Có. `sqkv.e()` 0x10ac52c (nháy 20 tick) khi mã chỗ của NPC (`sqjn.c`) = `sqmj.a()` = `sqpo.e` của bước đang làm ([map-entities](map-entities.md#npc-sqkv)). [Đo code] |
| `sqpo.e` lấy từ đâu? | `npcId` (i32 thứ năm của mỗi bước s2c/39): `sqpv.a(sqm, n, int, Z)` 0x18fad94 đọc `stt, chữ, thamSố, cần, npcId` rồi `sqpo.a(thamSố, cần, npcId)` 0x18fbea4, `sqpo.a(III)` 0x177c0d0 gán `c, d, e`. Bước không có NPC: −1. [Đo code] |
| Vì sao bản Online không thấy dấu hỏi? | Gói Quests của server bản làm lại chỉ có `chữ, cần` mỗi bước; `WorldScreen.ApplyQuests` để `Place` = −1. Đã thêm gói mới QuestGoals (S2C 27, ngay sau Quests) mang `u32 chỗ` (mã NPC, `ffffffff` khi không có) mỗi bước; Quests giữ nguyên để client cũ không hỏng. [Sửa 03/12] |
| Bấm "Ấn để tìm đường" làm gì? | Tự đi tới đích của bước đang làm: bấm phím ảo cho nhân vật như người chơi, tới nơi thì chọn và nói chuyện với NPC (quái: chọn và quay mặt về quái, không chém). Bấm lần nữa, chạm màn hình ngoài bảng, bấm phím hay mở cửa sổ là dừng. Bộ tìm đường `com.mh.b` không vẽ gì (không có `draw`/`act`, không nạp ảnh). [Đo code] |
| Có mũi tên chỉ hướng gắn với nhân vật không? | Có, nhưng **không thuộc tìm đường**: `com.mh.sqmk` ("QuestArrow") vẽ mỗi khung sau nhân vật, luôn luôn khi NPC của bước đang làm có trên bản đồ. NPC ngoài màn: mũi tên `pointer_arrow` (11 khung 0,08 s) trên elip quanh nhân vật, xoay về phía NPC, kẹp trong màn. NPC trong màn: mũi tên trên đầu NPC chỉ xuống. [Đo code + giả lập, [Mũi tên nhiệm vụ](#mũi-tên-nhiệm-vụ)] |
| Qua nhiều bản đồ? | Có. Đồ thị cổng `com.mh.b.sqf` từ gói s2c/1274, `sqh.a(sqf, bản đồ hiện tại, sqpo.h, cấp)` tìm BFS ít chặng nhất (bỏ cạnh tới bản đồ cấp cao hơn người chơi), đi tới cổng rồi tự bấm "Vào" (lệnh 101 như nút HUD), sang bản đồ mới thì đi tiếp. [Giả lập 05/12, [Qua cổng](#qua-cổng-sang-bản-đồ-khác)] |
| Vào trận thì sao? | Bỏ đường, không đi tiếp sau trận (`sqa.reset()` khi mở trận). Đổi bản đồ không phải do mình bấm "Vào" cũng bỏ đường. [Giả lập 05/12, [Vào trận và đổi bản đồ](#vào-trận-và-đổi-bản-đồ)] |

## Lớp

| Lớp | Là gì | Địa chỉ |
|---|---|---|
| `com.g.t.sqeb` | Bảng nhiệm vụ. `j()` = chạm bảng (tab Chính) | `j()` 0x387464c, `k()` (chữ) 0x38751d8 |
| `com.g.t.sqea` | `b(sqmj)` = bước đang làm `sqpo` | |
| `com.mh.b.sqa` | Bộ tìm đường (tĩnh). `i` đang chạy, `k` bước, `l, m` mã nhiệm vụ và chỉ số bước lúc bắt đầu, `q` số lần đi hỏng, `B`/`z` quái đích, `n` bộ đi theo `sqy`, `u` bản đồ kế | bảng dưới |
| `com.mh.b.sqd` | `InputAdapter`: phím hay chạm thì dừng | `keyDown` 0x1a6993c, `touchDown` 0x1a66930 |
| `com.mh.b.sqe` | Chuỗi và phép so | `a()` 0x1a6be40 = 48, `b()` 0x1a6beb0 = 34, `a(II)` = a + b/2, `b(II)` = a + b, `a(I)` 0x1a6bbe4 = (i > 3), `a(IIII)` 0x1a6aee0 = (c ≠ a ∨ d ≠ b), `b(IIII)` 0x1a6bf20 = (\|a − c\| ≤ 59 ∧ \|b − d\| < 40), `a(IIIIII)` 0x1a6b764 = (\|a − c\| ≤ e ∧ \|b − d\| ≤ f), `a(ZZ, sqj)` 0x1a6a83c (lời nhắn khi bắt đầu) |
| `com.mh.b.sqz` | `a(sqpo)` 0x1b52c5c = `f ∈ {1, 2, 3, 4}` và `h.length ≥ 1` | |
| `com.mh.b.sql`, `sqo`, `sqq`, `sqr`, `sqy`, `squ`, `sqv`, `sqw`, `sqx`, `sqt`, `sqs` | Tìm đường (Dijkstra trên ô 48 px, đống `sqo`), đường `sqq` gồm bước `sqr`, đi theo `sqy` + bộ chạy bước `squ`, thân mô phỏng `sqv`, ô `sqs` | `sql.a` 0x1a9dabc, `squ` 0x1ace4d8: [Thuật toán](#thuật-toán-tìm-đường) |
| `com.mh.b.sqf`, `sqg`, `sqh`, `sqi`, `sqj` | Đồ thị bản đồ (s2c/1274) và chặng | `sqg.a` 0x1a75264, `sqh.a` 0x1a78060 (BFS 0x1a79194): [Qua cổng](#qua-cổng-sang-bản-đồ-khác) |

`com.mh.b.sqa` (tên Java theo thứ tự đăng ký): `a()` 0x1a2ab54 đang chạy; `a(sqkf)` 0x1a2bae8 bắt đầu đi tới một quái;
`a(sqpo)` 0x1a2c978 bắt đầu theo bước; `b(sqpo)` 0x1a2f518 (khoá dev `colau.autopath.map/target`); `e()` 0x1a32ef4 = `a(null)`;
`a(String)` 0x1a33100 dừng; `j()` 0x1a34b40 xoá hết; `g()` 0x1a371d8 dừng (người chơi); `a(sqir)` 0x1a393fc tick;
`a(sqi, sqlp)` 0x1a40cbc chặng cổng; `a(sqkv, sqlp)` 0x1a4470c hộp NPC; `a(sqlp, sqs)` 0x1a4649c đích theo loại;
`a(sqkf, sqlp)` 0x1a48c0c hộp quái; `a(int)` 0x1a4be80 tìm chỗ theo mã; `a(int, sqlp)` 0x1a4cfa0 quái gần nhất theo loại;
`a(sqir, sqlp, sqs, sqc)` 0x1a50424 đi; `a(sqir, sqlp, sqc)` 0x1a5a9a4 tới nơi; `a(sqir, sqlp, int)` 0x1a63144 bấm phím.

<a id="dấu-hỏi-online"></a>

## Dấu hỏi (Online)

- Server (`game-server/crates/server/src/packets/quests.rs` `quest_goals_body`): gói **QuestGoals (S2C 27)** gửi ngay sau mỗi
  Quests (vào game, `quests_changed`), cùng thứ tự nhiệm vụ: `u16 n`, mỗi nhiệm vụ `u32 mã, u8 số bước`, mỗi bước `u32 chỗ, u8 loại
  đích, u32 đích`. Chỗ = mã NPC của bước nói chuyện, giao đồ, tỷ thí (`Step::npc()`), `ffffffff` khi không có, như `npcId = -1`.
- Tương thích ngược: Quests (S2C 10) giữ nguyên bố cục, `PROTOCOL_VERSION` giữ 2. Client cũ (game-v0.1.36 trở về trước) không đăng
  ký opcode 27 nên `PacketRouter` đưa vào `Unhandled`; client mới gộp theo mã nhiệm vụ (`WorldMessages.ApplyGoals`, trong
  `RemoteWorld`), goals tới trước hay sau Quests đều gộp được (đích chỉ phụ thuộc bản định nghĩa nhiệm vụ), thiếu thì Place = −1,
  Kind = 0.
- Client: `RemoteWorld` gộp QuestGoals vào `QuestStepInfo.Place/Kind/Target`; `WorldScreen.ApplyQuests` chép vào `QuestState.QuestStep.Place`;
  `HudState.Quest.Target` = `Place` của bước đang làm; `WorldScreen.SyncQuestTarget` đặt `MapEntityLayer.QuestTarget`; `NpcView`
  có `Place.id` = mã NPC của gói Map, nên Hương Lão (102) hiện dấu hỏi khi bước là "Nói chuyện với Hương Lão Trần Bá".
- Offline: nguồn giả không có gói nhiệm vụ, vẫn −1 (mock đặt bằng `quest=`).

<a id="loại-đích"></a>

## Loại đích của bước

Game gốc: `sqpv.a(…, Z)` khi cờ `Z` bật đọc thêm sau mỗi bước `u8 f, i32 g, i16 n, n × i32 h` (`sqpo.a(II[I)` 0x177c700 gán `f, g, h`).
`sqa.a(sqlp, sqs)` 0x1a4649c (giả lập `target.py`):

| `f` | Đích | Không thấy |
|---|---|---|
| 1 | chỗ có mã `g` (`sqa.a(int)`, NPC) | "Không tìm được đường tới đích" |
| 2 | quái gần nhất loại `c` (= thamSố) | "Không tìm được đường tới đích" |
| 3 | boss loại `c` (cùng hàm tìm quái gần nhất) | "Không thấy boss trên bản đồ" |
| 4 | bản đồ: đã ở đó thì `sqc.a()` (`f` = 1), tick gọi `e()` dừng im; chưa ở đó thì đi qua cổng | |
| khác | | "Bước này không tự tìm đường được" |

Nghĩa các trường (05/12, `targets/scan39.out` trên gói thật): `f` loại; `g` mã NPC cho loại 1, −1 cho loại khác; `c` loại quái (2/3)
hay chỉ số bản đồ tính từ 0 (4); `h` danh sách chỉ số bản đồ (từ 0) có đích. Ví dụ q59 bước 3 "Đánh bại Nguyễn Bá Dực" là loại 3; các
bước tỷ thí "Đánh bại <NPC>" là loại 1.

Cờ `Z` = `com.mh.s.sqn.a().f()` (đọc trong `sqpv.ad()` 0x18f8fbc, chỗ đọc 0x18fa3f0), cùng cờ với điều kiện bắt đầu: `f()` =
`(j & 0x10) != 0`, `j` = 0 lúc đầu, chỉ gói s2c/1259 gán (`com.mh.sqhm.a(sqm)` → `sqn.a(sqn)`, gọi ở 0x1824d28). Máy chủ thật hiện
gửi byte 0 = 0x7f (bật); một gói cũ có 0x03 (tắt). Đây là mặt nạ tính năng, không phải số phiên bản (`targets/brute_sqn.out`,
`sqn.out`). Các mẫu s2c/39 đã bắt dừng ngay sau `npcId`, nên **máy chủ thật có điền `h` không: còn mở** (NV15).

Bản làm lại gửi `u8 loại, u32 đích` sau `chỗ` trong QuestGoals: nói chuyện / giao đồ / tỷ thí → 1 + mã NPC, diệt quái → 2 + mã quái,
diệt boss (quái có `boss = true`) và gây sát thương boss → 3 + mã quái (05/12, như q59 bước 3), tới bản đồ → 4 + mã bản đồ, đạt cấp →
2 + mã quái gợi ý để lên cấp (khác gốc có chủ ý 08/12, [quests.md](../../game-server/docs/rules/quests.md#bước-đạt-cấp)),
còn lại 0 + `ffffffff` (`packets::quests::goal`, `level_goal`). Danh sách `h` đi trong gói riêng **QuestMaps (S2C 31)**, ngay sau mỗi QuestGoals: `u16 n`, mỗi
nhiệm vụ `u32 mã, u8 số bước`, mỗi bước `u8 m, m × u16 mã bản đồ` (`packets::quests::step_maps`: NPC → bản đồ của NPC; diệt quái,
sát thương → các bản đồ có ô sinh của quái, theo thứ tự `[[spawn]]`; tới bản đồ → chính nó; đạt cấp → các bản đồ vào được có quái gợi ý; còn lại rỗng). Bản làm lại dùng mã quái
và mã bản đồ của mình (từ 1), không dùng loại quái / chỉ số bản đồ từ 0 của game gốc.

## Bấm bảng nhiệm vụ

1. `sqeb.j()` 0x387464c (giả lập `arrive.py`): `sqa.a()` đúng thì `sqa.e()`; sai thì `msg = sqa.a(sqea.b(sqin.r))`, `msg` khác
   null thì toast (`com.g.o.sqr.a` 0x32f6070: bỏ chuỗi rỗng, `com.g.o.sqt`); rồi `k()` đổi chữ "Đang tìm đường..." / "Ấn để tìm đường".
2. `sqa.a(sqpo)` 0x1a2c978 (giả lập `start.py`, kiểm lại 05/12 `verify/v_start.out`): `po = sqa.b(sqpo)` (khoá dev), `sẵnSàng =
   com.mh.s.sqn.a().f() && !sqf.a().b()` (cờ máy chủ và đồ thị bản đồ có dữ liệu), `được = sqz.a(po)`, cảnh bản đồ `sqlf.s()`; chỉ khi
   sẵn sàng và có cảnh thì chặng = `sqh.a(sqf, squd.d, po.h, sqa.k())`; `sqe.a(sẵnSàng, được, chặng)` (giả lập `msgs.py`): chưa sẵn
   sàng → "Chức năng đang được cập nhật."; bước không được → "Bước này không tự tìm đường được"; không có chặng, hay `sqj.a` null và
   `b` = 0 → "Không tìm được đường tới đích" (rồi `sqa.a(po.h)` 0x1a4b0a0 chỉ thêm " [tuyến: map …]" khi `sqdk.a()`, mà `sqdk.a()`
   0xa572e0 luôn trả 0, nên bản phát hành hiện chuỗi trơn); `sqj.a` null và `b` = 1 → "Chưa đủ cấp để tới bản đồ này"; có chặng →
   null. Null thì `j()` (`u` = −1, `A.clear()`, `B` = null), `j` = 0, `i` = 1, `k` = `po`, `l` = mã nhiệm vụ, `m` = chỉ số bước, `q` = 0.
3. Mỗi tick `sqa.a(sqir)` 0x1a393fc (05/12 `verify/v_tick*.out`, `map/tick_*.out`), đúng thứ tự:
   1. `!i` → thoát.
   2. `j` (đã `reset()`, ví dụ vào trận) → `sqcf.b()`, `j()`.
   3. `t` (vừa qua cổng, [Qua cổng](#qua-cổng-sang-bản-đồ-khác)): cảnh cũ → `x++`, `x > 375` → `sqcf.b()`, `j()`; cảnh mới chưa sẵn
      sàng → `x++`; cảnh mới sẵn sàng và `squd.d == u` → `t = 0`, `v = n = z = null`, `q = 0`, `A.clear()`, đi tiếp ngay trong tick;
      `squd.d != u` → `j()` (dừng im).
   4. `sqir.d()` 0xf07e20 (= `P && !O`, cảnh sẵn sàng) sai → thoát, không dừng.
   5. `sqir.e()` 0xf08354 (= `aa`, đang chờ hộp "Vào") → `s = 1`, thoát. Vì đứng **trước** bước 6 nên hộp chờ cổng 10 s không làm
      dừng tìm đường.
   6. Có `Window` modal đang hiện (`com.g.e.sqex.a(Stage)` 0x2b2560c duyệt con của root, `isModal && isVisible`) → `e()`.
   7. `B` (đi tới quái của tự động đánh, `sqa.a(sqkf)`; ngoài phạm vi nhiệm vụ).
   8. Nhiệm vụ hay bước đổi (`sqe.a(l, m, sqmj.a, sqmj.h)`) → `e()`.
   9. Chặng `sqh` (khác bản đồ: hộp cổng; `u` = `sqi.c`) hay đích trên bản đồ `sqa.a(sqlp, sqs)` ([Loại đích](#loại-đích)). Đích lỗi
      `sqc.a(lời)` → `sqa.a(lời)` (toast, dừng); `sqc.a()` (`f` = 1) → `e()`; còn lại thì đi.

   **Không có** luật chung "bản đồ đổi → `q` = 0" (docs 03/12 sai): chỉ nhánh `t` ở trên.
4. Đi `sqa.a(sqir, sqlp, sqs, sqc)` 0x1a50424: mỗi tick `sqe.a(o, p, đích.a, đích.b, 0)` (đích dời ≥ 1 px theo Chebyshev, so chặt) thì
   `n` = null, tìm lại bằng `sql.a(I, sqs, sqx)` rồi `<sql>.a(sqw(hộp nhân vật), hộp đích)`, ghi `o, p` = đích mới
   (`targets/walk_retarget2.out`). Tìm **trong cùng tick** và bấm phím ngay, không đứng chờ. Phép so này (và cả lần tìm) **chỉ chạy khi
   nhân vật ở trạng thái 0**: đang chạy (1) hay rơi (6) thì giữ đường cũ dù đích dời, `o, p` không đổi; lần đầu đứng lại mới so với `o, p`
   cũ và tìm lại (`targets/walk_retarget3.out`, 06/12: trạng thái 0, 1, 1, 1, 0, 1, 0, 0 → tìm ở tick 0, 4, 6, 7). Tìm không ra: đích là NPC → toast
   "Không tìm được đường tới đích" ngay, dù `q` bao nhiêu (`verify/v_walk.out`); đích là quái → thêm quái vào danh sách đen `A`, `z` =
   null, không toast (`targets/walk_fail.out`). Thuật toán tìm: [Thuật toán](#thuật-toán-tìm-đường).
5. Bấm phím `sqa.a(sqir, sqlp, int)` 0x1a63144: bit `sqv.a` 1 → mã 99, 2 → 98, 4 → 97, 8 → 96; nhả `giữ & ~muốn` bằng `sqcf.a(I)`
   0x93d550 rồi bấm `muốn & ~giữ` bằng `sqcf.a(I, sqlp)` 0x938f14, mỗi lượt theo thứ tự bit 8, 4, 2, 1. Đây là **hàm phím bên trong**,
   không phải đường phím người chơi: phím người chơi đi `sqir.a(I)` → `sqcf.a(I, I, sqlp)` 0x9407cc, hàm ngoài này gọi `sqa.a(sqcf)`
   (dừng tìm đường) khi `sqcf.b(mã)` đúng (mã 96–99, 149–152, 154, 156) và nhả phím qua `sqcf.c(I)` 0x9415bc (thêm ô `sqfw`, `e()`).
   Tìm đường gọi thẳng hàm trong nên không tự huỷ và không có ô `sqfw` (`verify/v_keys.out`, `v_playerkeys.out`).
   Đi hỏng thì `q++`, `sqe.a(q)` (q > 3) → `a("Bị kẹt, đã dừng tìm đường")` (0x1a55b3c, 0x1a5e8d0, 0x1a5f8a4).
6. Hộp đích NPC `sqa.a(sqkv, sqlp)` 0x1a4470c (giả lập `npcbox.py`, `verify/v_npcbox.out`): `(jn.d + rộng/2, jn.e + cao) ± (48, 34)`
   với `rộng × cao` = hộp nhân vật `sqlp.m` 25 × 48 (`new sqno(A, B, sqjp.a(17), sqjp.b())`, cờ tỉ lệ `sqjp.a()` bật; tắt thì 17 × 32)
   và `a(II)` chia nguyên (−7 + 25/2 = 5); vào hộp khi `sqe.a(giữa nhân vật, đáy nhân vật, a, b, c, d)` (≤).
7. Tới nơi `sqa.a(sqir, sqlp, sqc)` 0x1a5a9a4 (`verify/v_arrive.out`, `v_select.out`):
   - NPC: nhả phím (`a(…, 0)`), `sqe.b(trái, đỉnh, jn.d, jn.e)` (\|dx\| ≤ 59, \|dy\| < 40) thì `sqlp.a(npc)` tĩnh (`H` = npc, `G` = null,
     `q()`, `r()`, `j()`, `K` = 1, `sqlp.b(npc)`), `sqir.h()` (`sqlp.b(H)`, `R()`: nói chuyện như chạm NPC đã chọn), `sqa.e()`
     (`sqcf.b()`, `j()`). `sqe.b` sai: `n` = null, `q++`, q > 3 → "Bị kẹt, đã dừng tìm đường" (với hitbox 25 × 48 thì vào hộp ±(48, 34)
     đã kéo theo \|dx\| ≤ 59, nên nhánh này không xảy ra).
   - Quái, boss: [Quái và boss](#quái-và-boss).
   - Cổng: [Qua cổng](#qua-cổng-sang-bản-đồ-khác).
8. `sqa.a(String)` 0x1a33100 (`verify/v_stop.out`): không chạy thì thôi; có cảnh thì `sqcf.b()` (xoá cờ phím và hai đệm), `j()`, toast
   lời nhắn nếu khác null (chuỗi rỗng vẫn chuyển cho `sqr.a`, hàm này bỏ chuỗi rỗng). `e()` = `a(null)`. Công khai: `a()` 0x1a2ab54 =
   `i && !j && B == null`; `b()` = `i && !j && B != null`; `c()` = `C`; `d()` gán `C` = 0.

<a id="huỷ-khi-người-chơi-chạm"></a>

## Huỷ khi người chơi chạm

`com.mh.b.sqd` (giả lập `sqd.py`, `sqd.out`, kiểm lại 05/12 `verify/v_sqd.out`; `com.mh.a.sqb` là tự động đánh):

- `keyDown(mã)`, mọi mã (đã thử 19, 4, 62): trước hết tự động đánh `sqb.a() && !sqb.d()` thì `sqb.h()`; rồi `sqa.a()` thì `sqa.g()`.
  Trả false.
- `touchDown`: phần tự động đánh `sqb.a() && !sqb.b() && !sqb.d()` và (không trúng vật nào hay `!com.g.b.sqj.a(vật)`) thì `sqb.h()`;
  phần tìm đường `sqa.a()` và (không trúng vật nào, tức chạm bản đồ, hay vật trên cùng ở điểm chạm (`stage.hit(…, true)`) **không**
  thuộc `sqlf.o` (bảng nhiệm vụ)) thì `sqa.g()`. Chạm trên bảng thì không huỷ (để `sqeb.j()` bật/tắt). Trả false.
- `sqa.g()` 0x1a371d8: đang chạy thì `sqlf.s()` rồi `sqa.a(sqcf)` 0x1a36c6c = `sqcf.b()` + `j()`; không có cảnh thì chỉ `j()`. Không toast.
- Chạm bảng: `sqeb.j()` chỉ được `sqec.clicked` 0x3849db4 gọi khi đang ở tab 0 (Chính) và chỗ bấm không nằm trong dải tab `sqeg`.
  `sqeb.k()` 0x38751d8 ghi `x = sqa.a()` và chữ "Đang tìm đường..." màu `Color.GOLD` hay "Ấn để tìm đường" màu `sqeb.v` = #D1D1D1;
  `sqeb.act` gọi lại `k()` mỗi khi `sqa.a()` khác `x` (nên chữ tự đổi khi tìm đường dừng vì bất cứ lý do gì).

<a id="quái-và-boss"></a>

## Quái và boss (loại 2, 3)

REA 05/12 (`captures/evidence-questpath-0512/targets/`):

| Phần | Công thức | Địa chỉ | Bằng chứng |
|---|---|---|---|
| Quái gần nhất `a(int, sqlp)` | Quái `sqkf` có `k.j == c` (loại quái của bước), không nằm trong danh sách đen `A` (0x1a4e4a8). Không lọc quái chết, ẩn hay chủ. Điểm quái = (j.a + j.c/2, j.b + j.d) (giữa đáy); điểm nhân vật = (m.a + m.c/2, m.b + m.d) | 0x1a4cfa0 | `a25_nearest.out` |
| So khoảng cách `sqe.a([I[IIII)I` | Chỉ số có dx² + 4·dy² nhỏ nhất (long), so chặt `<` nên bằng nhau giữ cái đầu; không có trả −1 → null | 0x1a6c59c | `a25_nearest.out` |
| Boss (loại 3) | Cùng hàm trên; chỉ khác lời khi không thấy: "Không thấy boss trên bản đồ" | 0x1a47d80 (trong 0x1a4649c) | `a21_real.out` |
| Hộp đích quái `a(sqkf, sqlp)` | `a` = j.a + j.c/2; `b` = j.b + j.d; `c` = max(1, n.c + m.c/2 + w/2 − 12) (`sqe.a(III)` 0x1a6c348); `d` = `sqjp.b()`/2 (asr) = 24 trên máy (`sqjp.b()` = 48). Quái rộng 40: `c` = 59 | 0x1a48c0c | `a22_mobbox.out`, `sqjp_b.out` |
| Chọn lại | Đích theo loại chạy lại mỗi tick (mọi loại 1–4), nên quái gần nhất được chọn lại mỗi tick; quái dời ≥ 1 px thì tìm đường lại | 0x1a4649c, 0x1a50424 | `tick_mob.out`, `walk_retarget2.out` |
| Tìm đường hỏng | Thêm quái vào `A`, `z` = null, không toast; `A` xoá khi qua cổng và trong `j()` | 0x1a50424 | `walk_fail.out` |
| Quái chết, biến mất | Tick sau chọn quái khác cùng loại; hết thì toast "Không tìm được đường tới đích" (loại 2) hay "Không thấy boss trên bản đồ" (loại 3) | 0x1a4649c | `tick_mob.out` |
| Tới nơi | \|giữa − a\| ≤ c và \|đáy − b\| ≤ d: nhả phím, `sqlp.a(quái)` (chọn), `sqlp.g(giữa > a ? 4 : 8)` (**quay mặt** về quái, gán `k`, không đánh), `e()` dừng; đang tự động đánh thì `C` = 1. Ngoài hộp: `n` = null | 0x1a5a9a4, `sqlp.g` 0x125b0d0 | `arrive_mob.out` |
| `sqa.a(sqkf)` | Chỉ tự động đánh `sqb.a(sqir, long)` gọi (0x19c5420): đặt `B`, `z` (đi tới quái của tự động đánh) | 0x1a2bae8 | `sweep_callers.txt` |

Docs 03/12 ghi "`sqlp.g(4)` (chém)" và hộp quái ±(48, 34): **sai**, đúng là quay mặt và hộp (c, 24) như bảng trên.

<a id="qua-cổng-sang-bản-đồ-khác"></a>

## Qua cổng sang bản đồ khác

REA 05/12 (`captures/evidence-questpath-0512/map/`, giả lập trên gói s2c/1274 thật của MT1: 884 byte, 54 cạnh, 29 cấp;
`results.txt` là mục lục):

| Phần | Công thức | Địa chỉ |
|---|---|---|
| `sqg.a` đọc s2c/1274 | `u16 n` rồi 3 × `int[n]`, `u16 m` rồi 2 × `int[m]` → `new sqf(c = map đi, d = cổng, e = map đến, f = map, g = cấp)`; đọc hết 884 byte ([map-travel](map-travel.md#gói-s2c1274-đồ-thị-cổng-và-cấp-của-từng-map)) | 0x1a75264 |
| `sqf` | `sqf.a` = đồ thị rỗng; `b()` = `c.length == 0`; `d(map)` = cấp của dòng đầu có `f[i] == map`, không có thì 0; `a(đi, cổng)` = `đến` của cạnh đầu khớp, không có −1 | clinit 0x1a745f4, `b()` 0x1a7209c, `d` 0x1a732f8 |
| `sqh.a(sqf, hiện tại, đích[], cấp)` | Hiện tại ∈ đích → `sqj(sqi.a, false)` (`sqi.a` = (−1, −1, −1)). Không thì BFS có lọc cấp; có → `sqj(r, false)`; không → `sqj(null, BFS bỏ lọc cấp != null)`. `sqi`: `b` = cổng của cạnh đầu, `c` = bản đồ kế, `d` = bản đồ đích tới được | 0x1a78060, chứa 0x1a7ad74 |
| BFS | Hàng đợi cỡ số cạnh + 1. Không xét nút đầu. Mỗi nút lấy ra duyệt mọi cạnh theo thứ tự trong gói, nút đã vào hàng bỏ qua; xét đích **lúc phát hiện** (gặp đích đầu tiên là trả). Kết quả: ít chặng nhất, bằng nhau thì theo thứ tự gói; nhiều đích thì đích phát hiện trước | 0x1a79194 |
| Lọc cấp | Bỏ cạnh khi `sqf.d(đến) > cấp` (chỉ xét cấp bản đồ đến; bằng cấp thì qua: M5 cần 40, cấp 40 qua, 39 chặn) | 0x1a79f7c |
| Cấp `sqa.k()` | `sqin.f.M` (cấp nhân vật), 0 khi chưa có | 0x1a38e34 |
| Hộp cổng `sqa.a(sqi, sqlp)` | `ii` = chỗ đầu tiên trong `sqjl.f` có `jn.c == sqi.b`; không có → `sqc.a("Không tìm được đường tới đích")`. `jn.a == 2` và là NPC → hộp NPC. Còn lại: `a` = jn.d + jn.f/2, `b` = jn.e + jn.g/2 + cao nhân vật/2, `c` = max(1, (jn.f + rộng nhân vật)/2 − 6), `d` = max(1, (jn.g + cao nhân vật)/2 − 6) | 0x1a40cbc |
| Tới cổng | Cùng phép vào hộp (≤) của bước đi, rồi `sqa.a(sqir, sqlp, sqc)`. Nhân vật chưa đứng trên chỗ cổng (`sqir.f()` = `N` khác chỗ đích): `w++`; khi `w ≤ 50` thì biển `sqfu` bấm `sqe.b(sqii.d)` (`d` = 0 → 4 trái, khác → 8 phải), xoáy bấm 8 nếu trái nhân vật + 12 < `a`, không thì 4; `w` lên 51: `n` = null, `q++`, q > 3 → "Bị kẹt, đã dừng tìm đường" | 0x1a5a9a4, `cmp w8, 0x33` 0x1a5d64c, `sqe.b` 0x1a6c914 |
| Đứng trên cổng (`N` == chỗ đích) | Nhả phím, `s` = 1, `sqir.g()` 0xf089a8: `N != null && N.e.a != 2 && !aa` → `d(0, 101)`, đúng lệnh "Vào" của nút HUD (hộp chờ, `sqcf.b()`, `f(0)`, c2s/13). Không phải bấm phím | 0xf089a8, gọi ở 0xf09420 |
| Chờ hộp "Vào" | Tick thấy `sqir.e()` (`aa`) → `s` = 1, thoát (trước bước modal nên hộp chờ 10 s không làm dừng) | 0x1a3b9ac |
| s2c/13 sang bản đồ (trừ "M99") | `sqlf.a(String, int, int)` 0x11474d4 đăng `sqlk`, `sqlk.run` 0x11206b8 → `sqk.e()` → `sqa.h()` 0x1a37aa4: `i && (s \|\| aa)` → `t` = 1, `x` = 0, `s` = 0, `v` = cảnh hiện tại; không thì `j()` (đổi bản đồ vì lý do khác: dừng) |
| Tick khi `t` | Xem bước 3.3 ở [Bấm bảng nhiệm vụ](#bấm-bảng-nhiệm-vụ): 375 tick (`cmp 0x178`, khoảng 15 s) không sang cảnh mới thì dừng; sang đúng `u` thì `q` = 0 và đi tiếp ngay tick đó; sang bản đồ khác `u` thì dừng im | 0x1a3a150 |
| `u` | Gán `sqi.c` (bản đồ kế) mỗi tick đi chặng cổng | 0x1a40950 |
| Bị từ chối (s2c/1256) hay hết 10 s | `sqir.z()` 0xf7abd0 → `sqa.i()` 0x1a38914: `i && s` → `j()`. Dừng im, chỉ có lời của máy chủ | |

Lời nhắn: tới được chỉ khi bỏ lọc cấp → "Chưa đủ cấp để tới bản đồ này" (lúc bắt đầu, và mỗi tick qua `a(String)`); không có đường kể cả
bỏ lọc cấp → "Không tìm được đường tới đích"; cổng không có trên bản đồ hiện tại → "Không tìm được đường tới đích". Các biến thể gỡ lỗi
"…[cổng X không có trên map Y]", "…[tuyến: map …]", "…[trong map …: từ (…) tới (…)]" không bao giờ hiện (`sqdk.a()` luôn 0).

<a id="thuật-toán-tìm-đường"></a>

## Thuật toán tìm đường (`sql`, `sqy`, `squ`)

REA 05/12 (`captures/evidence-questpath-0512/algo/REPORT.md`; chạy mã native thật trong harness `H.py`, bản đồ M1 từ
`game-server/data/maps/M1.bin`, tỉ lệ Android bật: một ô = `sqjp.b()` = 48 px).

**Tìm** (`sql.a(sqw, IIII)` 0x1a9dabc):

- **Dijkstra, không phải A\***: hàng mở `sqo` (đống nhỏ nhất, 256 ô, so chặt `<`, bằng nhau con trái thắng) xếp theo `g` (tổng chi phí),
  không có hàm ước lượng (`t8_astar.py`, `t13_astar2.py`, `t12_heap.py`).
- Nút = chỗ nghỉ, khoá `(đáy/48) << 16 | max(0, giữa)/48` (hàng chân, cột giữa; đeo cánh thì hàng lấy đáy − 1, chỉ đọc code)
  (`sql.a(sqw)` 0x1a9cae8). Thân đầu tiên tới một khoá được giữ (`sql.g`), nút kế luôn sinh từ thân đó.
- Nút kế (`sql.b12` 0x1ab9c08): (1) ĐI tới giữa cột bên cạnh, (cột ± 1)·48 + 24; (2) NHẢY(0, 0) và NHẢY(±1, h) giữ hướng h ∈ {2, 5,
  8, 12, 99} tick (99 = tới khi chạm đất; bảng ở clinit 0x1ac8dc8); (3) cùng các cú nhảy sau một đoạn chạy lấy đà tới chỗ nhún (chi phí
  đoạn chạy cộng vào, `sql.a(sqw, sqt)` 0x1aab6ac); (4) LEO khi chân có bit thang; (5) BAY khi đeo cánh. Bỏ nút kế rơi về khoá của nút
  cha; nhiều nút kế cùng khoá thì giữ cái rẻ nhất.
- Chi phí: ĐI = ceil(\|đích x − giữa\| / 13) (13 = tốc độ chạy px/tick, **không** phải số tick); NHẢY = số tick tới khi chạm đất + 10.
  LEO, BAY: **còn mở**. Ví dụ M1 từ (78, 480): ĐI → cột 0 tốn 6, ĐI → cột 2 tốn 3, NHẢY(1, 99) → (8, 7) tốn 35 (`costs_78_480.out`).
- Mỗi lần lấy nút: thân trong hộp đích (`sql.b(sqw, IIII)` 0x1aace20) là xong; gần đích (\|dx\| ≤ 96 + dung sai x, \|dy\| ≤ 96 +
  dung sai y) thì thử ĐI thẳng tới đích (`sql.a7` 0x1aa54c0), vào hộp là xong.
- Giới hạn: đếm số nút **đã mở rộng**, không phải số lần lấy. Nút vừa lấy được thử đích và thử ĐI thẳng gần đích **trước**, rồi mới so
  bộ đếm với 6000 (0x1770, 0x1aa21d8–0x1aa21ec), bằng thì trả null. Nên chỉ trả null khi nút lấy sau lần mở rộng thứ 6000 không ở trong
  hộp đích và cũng không ĐI thẳng tới được (`cap6001.out`: 5999 lần mở rộng, tìm ra; `cap6002.out`: 6000 lần mở rộng, nút thứ 6001
  ĐI thẳng 96 px tới đích, vẫn tìm ra).
  Hàng mở rỗng: null.
- Kết quả `sqq` gồm các bước `sqr` (thao tác, x bắt đầu, đáy bắt đầu, giữa cuối, đáy cuối, khoá chạm đất, chi phí); các bước ĐI liền nhau
  gộp làm một (`sql.a10` 0x1aad6b0). Đồ thị được giữ trong bảng tĩnh `sql.d` theo `"mã map|tốc độ/nhảy/cánh/rộng×cao/f"` để lần sau dùng lại.
- Tìm **trọn trong một tick** của bước đi, không chia nhỏ.

**Thân mô phỏng** (`sqv`, `sqx`): cho x, y, trạng thái trùng nhân vật thật từng tick (41/41 tick, `diff_jump_r99.out`). Chạy 13 px/tick,
đứng yên bấm hướng thì tick đầu chưa dời; nhảy (lên + hướng) dời ngay tick 0, lên mỗi tick 24, 22, 21, 20, 18, 16, 15, 14, 12, 10, 9,
8, 6, 4, 3, 2 px (đỉnh 204 px sau 16 tick); rơi (trạng thái 6) xuống 1, 4, 7, 10, 13… px (+3 px/tick²); chạm đất trạng thái 7 một tick.
Ô `sqs`: 0x08 đi qua được, 0x10 đất, 0x20 thang, dốc `(v & 0x41) == 0x41` và `(v & 0x42) == 0x42`.

**Đi theo** (`sqy.a(sqw)` 0x1b45c4c, `sqy.a(IIIII)` 0x1b47280, bộ chạy bước `squ` 0x1ace4d8), vòng kín trên thân thật mỗi tick:

| Thao tác | Phím mỗi tick | Xong khi | Hỏng khi |
|---|---|---|---|
| ĐI | giữ trái/phải tới khi giữa tới x đích | trạng thái 0 | 8 tick x, y không đổi |
| NHẢY(hướng, h) | chạy tới chỗ nhún (`sqr.b`), tick 0 lên \| hướng, rồi giữ hướng h tick (99 = tới khi chạm đất) | trạng thái 0 | lúc bắt đầu không đứng trên đất, hay 240 tick (`sqt.f`; bộ đi theo bỏ ở 242) |
| LEO | giữ xuống (2) hay lên (1) | bám thang / leo xong | 5 tick không bám |
| BAY | hướng về (x, y) | tới nơi | 8 tick không dời |

"Đứng" của bộ chạy bước = trạng thái ∈ {0, 1, 7} (`squ.a(int)` 0x1ad45d0).

Một tick của bước đi 0x1a50424: (1) chỉ khi trạng thái nhân vật là 0 mới so đích với `o, p` (dời thì bỏ đường) và tìm khi chưa có
đường; trạng thái khác thì đi tiếp đường đang có, chưa có đường thì phím 0 và chờ (phím đang giữ không quan trọng, `t18_gate.py`,
`targets/walk_retarget3.out`); (2) tìm (trên); null → "Không tìm được đường tới đích", dừng, không thử lại; (3) chụp thân nhân vật
(`sqv.a(x, y, sqx, j, k, l, q, phím giữ)` 0x1ae13ec), chạy bước hiện tại trên thân thật, ra mặt nạ phím, bấm qua 0x1a63144, trước khi
nhân vật bước; (4) hết một bước: so khoá chạm đất với `sqr.f` (cùng hàng, \|Δcột\| ≤ 1, `sqy.a(II)` 0x1b3f16c), khớp thì bước kế bắt đầu
ngay tick đó, không khớp là hỏng; (5) hỏng (luật hỏng của bộ chạy, hết giờ, chạm đất sai) → `q++`, bỏ đường, tick sau tìm lại; q > 3 →
"Bị kẹt, đã dừng tìm đường"; (6) đi hết đường mà chưa tới đích → tìm lại, **không** tăng `q`.

<a id="vào-trận-và-đổi-bản-đồ"></a>

## Vào trận và đổi bản đồ

REA 05/12 (`targets/lifecycle.out`, `sqlk_run.out`, `map/hfn.out`):

- Vào trận: `com.f.sqa.b(...)` (gọi ở 0x24dbe30) → `sqa.reset()` 0x1a364d0: đang chạy thì `j` = 1. Tick bản đồ kế tiếp thấy `j` →
  `sqcf.b()`, `j()`: **bỏ đường, không nhắn**. Về bản đồ sau trận cũng không đi tiếp. Reset phiên `v()` 0x24c11fc cũng gọi `reset()`.
- Đổi bản đồ: `sqa.h()` (trên) giữ đường chỉ khi đang qua cổng do mình bấm; còn lại `j()`.
- Máy chủ kéo nhân vật về: `com.f.sqa.f(int, int)` (gọi ở 0x252087c) → `sqa.f()` 0x251ea2c: chỉ `n` = null (tìm lại), **không** tính lần
  hỏng.
- `sqa.i()`: `i && s` → `j()`, gọi từ `sqir.z` khi hộp "Vào" hết giờ hay bị từ chối.

<a id="mũi-tên-nhiệm-vụ"></a>

## Mũi tên nhiệm vụ (`com.mh.sqmk`)

REA 03/12 (APK 1.1.2; bằng chứng `captures/evidence-questpath-0312/arrow/`: quét chuỗi `scan.py`, trace `jni/*.trace`, giả lập
`mkb.py` (vẽ), `mka.py` (khung), kết quả `results.txt`). Cách tìm: quét mọi hàm native nạp tên trường cùng kiểu `Lcom/mh/q/sqc;`
rồi trace lớp: `sqh.t` (`arrow` 24 × 27) chỉ được `com.g.t.sqdv.draw` (0x38394f0) và `com.g.t.sqfo.draw` (0x3909b70) đọc (mũi tên
của widget UI, không phải bản đồ); `sqh.i` (`marrow`) không hàm nào đọc; `sqh.s` (`pointer_arrow`) được `com.mh.sqmk.a()` (0x13546b8)
nạp. `sqmk` (jadx: `QuestArrow`, hằng 28, −90) là trường `k` của `com.mh.sqjl` (lớp vật bản đồ), vẽ bằng
`sqmk.a(sql, ox, oy, hx, hy, rộng, cao)` (0x134e828 → `b` 0x134f1b4) ở cuối `sqjl.a(sql, II, sqno)` (0x1007598), **ngay sau nhân vật**;
`ox, oy` = độ dời màn (−camera), `hx, hy` = độ dời vẽ mượt của nhân vật, `rộng, cao` = `sqno.c, d` của khung nhìn. Toán ở `com.mh.sqml`
(hằng jadx 0.08, 48, 16, 0.7, 0.62, 4, 2).

Mỗi lần vẽ (`sqmk.b`):

1. `d += min(sqfr.a, 0.1)` (Δt giây, `Math.min` 0x134f6e0), cả khi không vẽ.
2. Đích: `sqml.a(sqin.r)` (0x1358df8) = `f[h].e` của bước đang làm (cùng mã chỗ với dấu hỏi); `sqmk.a(int)` (0x1356860) tìm trong
   `sqjl.f` (NPC, biển) chỗ có `e.c` bằng mã đó. Đích khác lần trước thì ghi lại và `e = false`.
3. Không vẽ khi: không có đích; đích là NPC đang được chọn (`sqlp.H`); nhân vật ẩn (`sqfk.y()` = `F`, 0xc5fafc); nhóm HUD
   `sqlf.p` ẩn (`isVisible`, ẩn trong lúc chờ hộp đối đầu: [battle-transition](battle-transition.md)); không có khung ảnh. Giả lập: mỗi
   điều kiện bật/tắt riêng (`results.txt`).
4. Tâm NPC trên màn: `tx = A + C·0,5 + ox`, `ty = B + D·0,5 + 7 + oy` (`d_/l/m/n` của `sqfk` = A, B, C, D; 7 = `sqjp.a(5)`).
5. Trong màn: `e = sqml.a(e, tx, ty, rộng, cao, 48, 16)` (0x135a1f4): lề m = 16 nếu `e` đang đúng, 48 nếu sai; đúng khi
   m ≤ tx ≤ rộng − m và m ≤ ty ≤ cao − m.
6. NPC **trong màn**: x = tx, y = `sqml.a(B + 7 + oy, sqmk.a(npc), 28)` (0x135aeb4 = a − b − 2 − c·0,5), với `sqmk.a(sqii)`
   (0x13579d0) = 10 + `sqkv.d()` (cao dấu hỏi) cho NPC, 0 cho biển `sqfu`, `sqii.c` cho chỗ khác; góc −90 (chỉ xuống).
   Giả lập: NPC (1000, 600, 40, 60), camera (600, 300) → vẽ (420, 252) góc −90.
7. NPC **ngoài màn**: tâm nhân vật `hx' = d_() + C·0,5 + ox + hx`, `hy' = l() + D·0,5 + sqjp.a(x() == 10 ? 7 : 5) + oy + hy`, với
   `sqlp.d_()` (0x125f4ac) = m.a − (C − m.c)/2, `sqlp.l()` (0x125fe24) = m.b + ai, C × D = 84 × 81 (`sqci.m()/n()`, gán ở
   0x1225d78 / 0x12261d0), `x()` = 10 → +10. Tức tâm = (m.a + 13; m.b + 17,5) so với hitbox 25 × 48. Điểm vẽ = điểm trên elip quanh
   tâm đó theo hướng (dx, dy) = (tx − hx', ty − hy'), bán trục max(28, D·0,7) = 56,7 và max(28, D·0,62) = 50,22
   (`sqml.a(FFFFFF[F)V` 0x135a7a4: chuẩn hoá hướng, k = 1/√((ux/rx)² + (uy/ry)²); độ dài < 0,0001 thì (tâm x + rx, tâm y)); góc =
   `toDegrees(atan2(−dy, dx))` (0x135a3f4).
8. Kẹp: x vào [18, rộng − 18], y vào [18, cao − 18] (`sqml.b` 0x135af54).
9. Vẽ `sql.a(khung, x, y, 28, 28, góc)` (0x2589470): tâm ở (x, y), xoay quanh tâm, ngược kim đồng hồ (libGDX).
   Khung: `sqmk.a()` cắt `pointer_arrow` (56 × 616 ở bậc 2) thành `sqh.c(cao, rộng)` = 11 khung 56 × 56 dọc, khung =
   `floor(d / 0,08) mod 11` (`sqh.a(FFI)I` 0x1d63dd8), `d` quấn ở 0,88. Không nhấp nháy, không mờ dần.

Bản làm lại: `Core/Quest/QuestArrow.cs` (toán, trạng thái `e`, đồng hồ), `Core/Quest/QuestArrowSpec.cs` (hằng),
`Runtime/UI/Screens/World/MapView.QuestArrow.cs` (vẽ trong lớp `World`, sau nhân vật; gọi từ `MapView.Layout` mỗi khung), ảnh
`MapEntityArt.questArrow` = `GameAssets/unclassified/pointer_arrow.png`. `WorldScreen.LatchInput` chép `WorldHud.PlayVisible`
(`sqlf.p`) vào `MapView.QuestArrowHud`. Test `QuestArrowTests` (số mẫu từ giả lập: elip, góc, y trên đầu, lề 48/16, khung).
Ảnh mock: `world:M1+cx=900+cy=604+x=1000+y=672+gender=1+quest=102` (Hương Lão ngoài màn bên trái: mũi tên cạnh nhân vật chỉ trái).

Còn mở: thứ tự vẽ so với bóng chat, số nổi (game vẽ mũi tên ngay sau nhân vật trong `sqjl.a`; remake đặt cuối lớp `World`);
`sqjl.f` gồm cả biển `sqfu` (đích là mã NPC nên remake chỉ dò NPC); giá trị chạy thật chưa đo bằng Frida.

<a id="bộ-tìm-đường-của-remake"></a>

## Bản làm lại

Làm lại 05/12 theo bốn báo cáo REA `captures/evidence-questpath-0512/{algo,targets,map,verify}/REPORT.md`.

| Phần | File | Theo |
|---|---|---|
| Gói QuestGoals (S2C 27): chỗ, loại, đích; boss Giết → loại 3 | `packets/quests.rs` `quest_goals_body`, `goal`; `WorldMessages.QuestGoals/ApplyGoals`; `RemoteWorld`; `QuestStepInfo` | s2c/39 `npcId`; `sqpo.f/g` |
| Gói QuestMaps (S2C 31): bản đồ đích của từng bước | `packets/quests.rs` `step_maps`, `quest_maps_body`; `WorldMessages.QuestMaps/ApplyMaps`; `QuestStepInfo.Maps`, `HudState.QuestStep.Maps` | `sqpo.h` (`sqpl.c`) |
| Gói MapGraph (S2C 30): cạnh cổng + cấp bản đồ | `packets/map/mod.rs` `map_graph_body`; `Core/Map/MapGraph.cs`; `RemoteWorld.Graph` | s2c/1274 → `sqi.a` (`sqm`, `sqi.b`) |
| Tuyến bản đồ (BFS hai lần) | `Core/Map/MapGraph.cs` `MapRoute.Find/Bfs` | `sqh.a` 0x1a7e2f4 |
| Bắt đầu, dừng, tick, chặng cổng, đẩy cổng | `Core/Quest/QuestPath.cs` | `sqa.a(sqpo)`, `e()`, `a(sqir)`, `sqa.a(sqir, sqlp)` 0x1a42ea0 |
| Hằng, chuỗi | `Core/Quest/QuestPathSpec.cs`, `QuestPathError.cs`, `Resources/i18n/vi.json` (`quest.error.*`, `quest.path.*`) | `com.mh.b.sqe` |
| Tìm (Dijkstra, khoá ô, giới hạn) | `Core/Map/PathPlanner.cs` `PathPlanner.Find`, `MinHeap` | `sql.a(sqw, IIII)` 0x1a9dabc, `sqo` |
| Đồ thị đã thử, nút kế | `PathPlanner.cs` `PathGraphs`, `PathGraph.Successors` | `sql.d`, `sql.b12` 0x1ab9c08 |
| Bộ chạy bước, bộ đi theo | `PathPlanner.cs` `StepRunner`, `PathFollower`, `PathBody` | `squ` 0x1ace4d8, `sqy` 0x1b45c4c, `sqy.a(II)` 0x1b3f16c |
| Hằng tìm đường | `Core/Map/PathPlannerSpec.cs` | clinit 0x1ac8dc8, 0x1aa21d8 |
| Chạm bảng, huỷ, bấm phím mỗi tick, chọn quái, bấm "Vào" | `Runtime/UI/Screens/World/QuestPathDriver.cs`, `WorldScreen.Path.cs`, `MapView.SelectMob`, `WorldScreen.PressGate` | `sqeb.j()`, `sqd`, `sqa.a(sqir, sqlp, int)`, `sqlp.H` |
| Vào trận, đổi bản đồ, bị từ chối | `WorldScreen.EnterBattle` → `BattleStarted`; `ShowServerMap` → `MapLoaded`; `GateWait.Restored` → `GateRefused`; `OnPathMoved` → `Corrected` | `sqa.reset()`, `sqa.h()`, `sqa.i()`, `sqa.f()` |
| Tự đánh (không đổi) | `Core/AutoFarm/AutoSeekSearch.cs` (bộ tìm cũ chuyển sang đây) | không phải của game gốc |

- **Tìm**: Dijkstra theo `g` (không ước lượng), khoá `(đáy/48) << 16 | giữa/48`, thân đầu tiên tới một khoá được giữ. Mỗi nút lấy ra:
  bỏ nếu khoá đã đóng (`_seen`), thân trong hộp đích là xong, gần đích (\|dx\| ≤ 96 + dung sai, \|dy\| ≤ 96 + dung sai) thì ĐI thẳng
  tới đích, vào hộp là xong; rồi mới `++Expanded > 6000` → null. Hàng mở rỗng → null. Các bước ĐI liền nhau gộp làm một.
- **Nút kế** (`PathGraph.Successors`): ĐI tới giữa cột bên cạnh; NHẢY(0, 0), NHẢY(±1, h) với h ∈ {2, 5, 8, 12, 99}; cùng các cú nhảy
  theo hướng d sau đoạn chạy lùi về mép ô (nhảy phải: trái ô + 12; nhảy trái: trái ô + 35), chi phí chạy cộng vào, chỉ khi vẫn cùng
  khoá; LEO lên/xuống khi có thang. Bỏ nút kế về khoá cha, cùng khoá giữ cái rẻ nhất. Chi phí ĐI = ceil(\|dx\| / 13), NHẢY và LEO = số
  tick + 10; đoạn chạy lấy đà cộng **số tick** bộ chạy bước chạy (`sql.a(sqw, sqt)` 0x1aab6ac, kể cả tick nhả: `costs_78_480.out` đi
  tới 72 = 4 tick "4440"), không phải ceil(\|dx\| / 13). Bước 13 px chạy quá đích nên từ giữa 90 chạy lùi tới 51 trong 5 tick, + NHẢY
  35 = 40, khớp chỗ nhún 51 và chi phí 40 của báo cáo. Cả 7 nút kế tại (78, 480) khớp đúng `succ_78_480.out` khi thân đầu đã quay phải
  (giả lập dùng `sqw.f` = 8; thân chưa quay thì tick bay đầu chỉ quay mặt, không dời, như `PlatformBody.Turn`).
- **Đồ thị đã thử** (`PathGraphs`): giữ theo bản đồ và (tốc độ chạy, lực nhảy, cánh), trong một `QuestPath` (game gốc giữ tĩnh);
  lần tìm sau không thử lại nút kế đã thử.
- **Bộ chạy bước** (`StepRunner`), dùng chung cho thân thử và thân thật: ĐI hỏng khi 8 tick x, y không đổi, xong ở trạng thái 0; NHẢY
  hỏng khi lúc bắt đầu không đứng ({0, 1, 7}), tick 0 lên \| hướng rồi giữ hướng h tick; LEO hỏng khi 5 tick chưa bám; mọi bước hỏng
  ở 240 tick.
- **Đi theo** (`PathFollower`): vòng kín trên thân thật mỗi tick; bước NHẢY trước hết ĐI tới chỗ nhún (bản làm lại: nhảy sớm nếu cú
  nhảy thử từ chỗ đang đứng đáp đúng khoá, [nhún có thử trước](#nhún-có-thử-trước)); hết bước so khoá chạm đất
  (cùng hàng, \|Δcột\| ≤ 1), khớp thì bước kế bắt đầu ngay tick đó. Hỏng (luật bộ chạy, hết giờ, chạm đất sai) → `q++`, bỏ đường; q > 3
  → "Bị kẹt, đã dừng tìm đường". Hết đường chưa tới đích → tìm lại, không tăng `q`.
- **Một tick**: chỉ xét đích dời và tìm khi trạng thái nhân vật = 0; đang chạy, nhảy, rơi thì đi tiếp đường đang có (chưa có thì mặt
  nạ 0, chờ); tìm trọn trong tick đó, không chia nhỏ (bỏ `PathSearch` chia tick 03/12). Null → "Không tìm được đường tới đích", dừng.
  Sửa 06/12 ([dưới](#đích-dời-khi-đang-chạy)).
- **Thứ tự tick** (`QuestPath.Tick`, như `sqa.a(sqir)`): cảnh chưa sẵn sàng (chưa có bản đồ, đang có hộp VS) → chờ; đang chờ hộp
  "Vào" (`GateWaiting`) → ghi đã bấm (`s` = 1) và chờ (375 tick chỉ đếm sau khi đã qua cổng, chờ cảnh mới); modal (cửa sổ HUD, hộp thoại
  NPC) → dừng im như `sqa.e()`; rồi mới xét bước nhiệm vụ đổi, đích, chặng.
- **Loại đích**: 1 NPC (hộp `(trái + 12, đỉnh + 48) ± (48, 34)`, tới nơi \|dx\| < 60, \|dy\| < 40 thì mở hội thoại); 2 quái gần nhất
  cùng loại (hộp `(trái + rộng/2, đỉnh + cao) ± (max(1, 39 + rộng/2), 24)`, tới nơi thì chọn quái và quay mặt, không chém; không có
  quái → "Không tìm được đường tới đích"); 3 boss (như quái, không có → "Không thấy boss trên bản đồ"); 4 dừng im.
- **Qua cổng**: đích ở bản đồ khác thì `MapRoute.Find` (BFS lọc cấp; không tới thì BFS bỏ lọc chỉ để báo "Chưa đủ cấp để tới bản đồ
  này"); đồ thị rỗng → "Chức năng đang được cập nhật."; cổng không có trên bản đồ → "Không tìm được đường tới đích". Chặng tới cổng
  dùng hộp `(l + f/2, t + g/2 + 24) ± (max(1, (f + 25)/2 − 6), max(1, (g + 48)/2 − 6))`; tới hộp mà chưa chạm cổng thì đẩy cùng chiều
  tối đa 50 tick (cổng xoáy: phải nếu trái nhân vật + 12 < a, không thì trái; biển: theo hướng biển), w = 51 tính một lần hỏng rồi bắt đầu lại lượt đẩy (w = 0) [project đặt 05/12], quá 3 lần là "Bị kẹt, đã dừng tìm đường". Chạm
  cổng thì bấm đúng nút "Vào" của HUD; chờ tối đa 375 tick; sang bản đồ mới chỉ đi tiếp khi đó là bản đồ `u` (bản đồ kế của chặng).
- **Vòng đời**: vào trận → dừng im (không nhắn); đổi bản đồ không do mình bấm cổng → dừng; server kéo về (gói Position) → chỉ tìm
  lại, không tính lần hỏng; hộp "Vào" bị từ chối hay hết giờ → dừng.
- **Sẵn sàng**: client mới với server cũ không có MapGraph → đồ thị rỗng → "Chức năng đang được cập nhật." (`NotReady`).
- **Tương thích**: S2C 30, 31 là opcode mới, không đổi `PROTOCOL_VERSION`; client cũ không biết opcode thì bỏ (`PacketRouter` →
  Unhandled). QuestGoals giữ nguyên (bộ đọc gọi `End()` nên không thêm đuôi được). Server gửi QuestGoals → QuestMaps → MapGraph lúc
  vào game, và QuestMaps sau mỗi QuestGoals. Server và Game publish triển khai riêng được.
- **Đo** (`QuestPathBenchTests`, EditMode trên Mac, Unity 2022.3; số trên điện thoại sẽ lớn hơn). Một lần tìm = một tick:

  | Ca | Lần tìm đầu (đồ thị rỗng) = một tick | Lần sau (đồ thị đã giữ) | Nút mở rộng | Bước mô phỏng (lần đầu) |
  |---|---|---|---|---|
  | M1 (90, 672) → Hương Lão | 4,5–6,1 ms | 0,1–0,3 ms | 14 | 7 844 |
  | M1 → hộp đích giữa trời (không tới, hết nút) | 53–55 ms | 0,7 ms | 551 | 333 350 |
  | M1, như trên, qua `QuestPath.Tick` (một tick) | 49–54 ms | | 551 | |
  | M9 (157 × 30 ô) → hộp đích giữa trời (không tới, hết nút) | 62–67 ms | 0,8–0,9 ms | 633 | 401 019 |
  | M9 giữa → chỗ đứng xa nhất bên trái | 54–60 ms | 0,8–0,9 ms | 579 | 361 474 |
  | `Clone()` | 1,6–1,7 µs | | | |

  Tick nặng nhất là lần tìm đầu không tới trên bản đồ: **quá 30 ms** (M1 ~54 ms, M9 ~62–67 ms trên Mac; điện thoại sẽ chậm hơn), nên
  có thể giật một khung. Như game gốc, không chia tick lại; các lần sau trên cùng bản đồ dưới 1 ms vì nút kế đã thử được giữ
  (`PathGraphs`). Ba lần chạy 05/12 cho các khoảng trên.

- **Tự đánh**: `AutoSeek` vẫn dùng bộ tìm cũ (A* theo số tick, chia tick 4 ms), chuyển nguyên sang `AutoSeekSearch.cs`; từ 06/12
  bộ tìm cũ hỏng một lần, hay đeo cánh mà không bay thẳng được, thì dùng bộ tìm này ([auto-fight-original](auto-fight-original.md#đeo-cánh)).
- **Test**: `Tests/EditMode/QuestPathTests.cs` (số mẫu từ báo cáo: 36 ca BFS trên đồ thị MT1 thật, nút kế tại (78, 480) so đúng tập
  `succ_78_480.out`, chi phí ĐI, giới hạn với ĐI thẳng gần đích, luật hỏng bộ chạy, chạm đất sai, hộp NPC/quái/cổng, quái gần nhất,
  đi tới Hương Lão trong ngân sách server, chọn quái, không có quái/boss, loại 4, các lời nhắn lúc bắt đầu, chạm cần, bước đổi, thứ tự
  tick, vào trận, bản đồ lạ, server kéo về, qua cổng, bản đồ sai, bị từ chối, 375 tick, đẩy và w = 51, NPC không tới được xong trong một
  tick); `NetVectorTests` (QuestMaps, MapGraph); server `quests.rs`, `map/tests.rs`, `tests/tcp.rs`, vector `protocol.txt`.

<a id="bay-khi-đeo-cánh"></a>
### Bay khi đeo cánh và gộp bước ĐI (bản làm lại 06/12)

Người dùng báo 06/12 "đeo cánh không tìm tự động được", rồi "check lại hết logic phần auto tìm đường". Người dùng chọn tự làm, không
REA game gốc: nút kế BAY của `sql.b12` vẫn chưa đọc.

**Lỗi.** Thân đeo cánh không rơi (`PlatformBody.Fly`: thả cần là đứng giữa trời). ĐI, NHẢY, LEO của game gốc chỉ đưa thân sang ngang
hay lên, không xuống được. Tìm đường nhiệm vụ đeo cánh chỉ tìm ra 13/90 đường.

**Cách làm.** Đeo cánh thì nút kế chỉ gồm các bước sau (`PathGraph.FlightsFrom`, `StepRunner.Fly`, `PathAction.Fly`):

- **BAY sang 8 ô quanh khoá**, chi phí = số tick:
  - Bước ngang giữ trái/phải tới khi giữa thân cách giữa cột đích dưới một bước chạy (13 px). Độ cao không đổi; trên nền thì đi sát đất.
  - Bước có lên/xuống cũng đưa chân về giữa hàng đích (lệch dưới 13 px, nên luôn ở đúng hàng). Nhờ vậy thân thật dừng cùng chỗ với
    thân đã thử.
  - Xuống gặp nền thì giữ xuống để xuyên như người chơi: đang bay thì xuyên ngay, đứng trên nền thì sau
    `PhysicsSpec.FlyPassHoldTicks` tick ([cánh xuyên nền](events/06-map-mobs.md#cánh-xuyên-nền)).
- **ĐÁP**: giữ xuống, tới nền ngay dưới chân (`PlatformBody.GroundJustBelow`) thì nhả cần, nên đứng trên nền đầu tiên, không xuyên
  (từ 06/12 đang bay mà giữ chỉ xuống chạm nền là xuyên luôn, nên ĐÁP phải nhả đúng tick đó; vị trí và số tick đáp như trước).

Ngoài ra:

- **Khoá:** đeo cánh lấy đáy như đi bộ (game gốc: đáy − 1). Nhờ vậy đậu trên nền khác với lơ lửng ngay trên nền.
- **Xét đích ở mỗi bước vừa thử:** chỗ đã đáp trùng khoá với chỗ lơ lửng ngay dưới mặt nền, và thân giữ của khoá có thể là chỗ lơ lửng.
- **Gộp bước ĐI:** chỉ gộp các bước ĐI liền nhau trên cùng một mặt nền (game gốc gộp mọi bước ĐI liền nhau). Gộp qua chỗ rơi xuống
  tầng dưới thì thân thật đi một mạch tới đích gộp, bỏ qua chỗ rơi đã thử, rồi chạm đất sai.

**Đo 06/12** (6 bản đồ M1, M2, M3, M5, M8, M9; mỗi bản đồ 15 cặp điểm đứng ngẫu nhiên; một cặp = tìm rồi đi theo trên thân thật, thử lại
tối đa 4 lần như `q > 3`):

| | Tìm ra | Tới đích |
|---|---|---|
| Không cánh, trước sửa | 90/90 | 73/90 (một lần thử) |
| Không cánh, sau sửa | 90/90 | 89/90 |
| Đeo cánh, trước sửa | 13/90 | 13/90 |
| Đeo cánh, sau sửa | 79/90 | 78/90 |

**Thời gian.** Lần tìm đầu đeo cánh tốn tới khoảng 120 ms trên Mac (đồ thị ô trời lớn hơn). Từ 06/12 mỗi lần tìm đeo cánh dựng đồ
thị mới ([lỗi 3](#thử-mọi-bước-nhiệm-vụ)), nên lần nào cũng là "lần đầu".

**Còn hụt.** Đeo cánh còn hụt khoảng 12% ca đo, vì hộp đích trong ca đo chặt (±10 px theo chiều dọc; hộp NPC ±34, hộp quái ±24) và
đích nằm trên dốc (bay xuống không đáp lên dốc). Test: `QuestPathTests.Winged_hero_finds_and_flies_a_route_down_to_a_goal_on_the_floor`,
`Walks_merge_only_on_one_floor`.

<a id="bay-liền-không-khựng"></a>
#### Bay liền, không khựng ở mỗi ô (bản làm lại 06/12, chiều)

Người dùng gửi video 06/12 "tìm đường bị giật" (iPhone, TestFlight "v1.0.0"; có bước BAY chéo nên là bản từ f7452bc1, tức build 7 =
8fd5920c, đã có 8eecdfc4; đeo cánh, NV 33 "Tiêu
diệt Quái Điểu", M1 Làng Thanh Khê → M5 Lạc Cốc). Đo dời khung giữa các hình (30 hình/giây): camera dời 10–11 px mỗi hình trong 4
hình rồi đứng 2 hình, lặp suốt đường; tên nhân vật đứng yên trên màn nên camera bám đúng, chính nhân vật đi rồi dừng. Đường còn
lượn lên xuống.

**Lỗi 1, khựng.** Mỗi bước BAY sang một ô (48 px) chỉ xong khi thân đã đứng: tới ô thì thả cần một tick (chạy → đứng), bước kế bấm
lại thì tick đầu chỉ chuyển đứng → chạy, chưa dời (`PlatformBody.Fly`). Mỗi ô dời 3–4 tick rồi đứng 2 tick, đúng như video. Dựng lại
(harness dotnet, bước đó từ M1 trên bản đồ thật): 322 lần dừng trong 1856 tick, 647 tick đứng.

**Sửa.** `PathFollower`: bước BAY (không phải ĐÁP) mà bước kế là BAY hay ĐI thẳng tới đích thì chạy `StepRunner.Fly(..., glide: true)`:
xong ngay khi tới ô, không thả cần. Tick thả và tick bấm lại vốn không dời thân, nên thân thật lướt qua vẫn tới đúng chỗ thân thử đã
tới; tìm đường (thân thử, chi phí) không đổi.

**Lỗi 2, lượn.** BAY chéo tốn cùng số tick với BAY ngang, nên hai đường bằng chi phí (lên rồi xuống hay đi thẳng) chọn theo thứ tự
trong đống. Thân giữ của khoá là thân tới đầu tiên, nên khoá gần đích có thể giữ thân tới bằng đường lượn (lơ lửng giữa hàng, lệch
24 px) và không vào hộp đích hẹp: bay thẳng giữa trời tới hộp ±10 px cùng độ cao thì trước sửa không tìm ra đường ("hết nút sau 150
nút"). **Sửa:** bước BAY đổi hàng tốn thêm `PathPlannerSpec.FlyRiseExtraCost` = 1.

**Đo** (harness dotnet, mọi bước nhiệm vụ như `QuestJourneyTests`, đeo cánh):

| | Tới đích | Tick | Tick đứng giữa đường | Lần dừng rồi đi | Lần đổi chiều dọc | Lần tìm |
|---|---|---|---|---|---|---|
| Trước sửa | 269/269 | 160 994 | 56 020 | 27 241 | 6 817 | 1 772 |
| Sau sửa | 269/269 | 107 850 | 1 352 | 216 | 789 | 607 |

Bắt đầu mỗi bước ở chỗ NPC ngẫu nhiên (5 hạt giống): 269/269 cả trước và sau, số dừng từ khoảng 85 000 còn khoảng 500. Bước của video:
1856 → 1208 tick, 322 → 1 lần dừng, 100 → 7 lần đổi chiều dọc. Lần tìm ít hơn vì trước đây thân đứng ở mỗi ô nên đuổi quái thì xét
đích dời và tìm lại ở mỗi ô. Đi bộ không đổi. Test: `QuestPathTests.Winged_hero_flies_a_straight_line_without_stopping_at_each_cell`.

<a id="đi-dốc-không-khựng"></a>
#### Đi dốc không khựng (bản làm lại)

Người dùng báo "auto tìm đường cứ giật giật", "đi đường nào dốc ấy". Bước ĐI chỉ xong khi thân đã đứng: tới x đích thì thả cần một
tick (chạy → đứng), bước kế bấm lại thì tick đầu chỉ chuyển đứng → chạy, chưa dời. Các bước ĐI liền nhau chỉ gộp khi cùng một mặt nền
(đáy không đổi, [gộp bước ĐI](#bay-khi-đeo-cánh)); trên dốc hay nền gồ ghề đáy đổi theo từng ô 48 px nên mỗi ô là một bước, và thân
dừng khoảng 2 tick ở mỗi ô, như lỗi bay khi đeo cánh ở trên.

**Sửa.** `PathFollower`: bước ĐI mà bước kế cũng là ĐI cùng hướng thì chạy `StepRunner.WalkOn(dir, x)`: xong ngay khi giữa thân qua
x đích lúc đang chạy (trạng thái 1), không thả cần. Đang rơi (đi qua mép xuống tầng dưới) thì vẫn chờ đứng như cũ; bước kế quay đầu,
bước NHẢY, LEO hay chạy tới chỗ nhún không đổi. Tìm đường (thân thử, chi phí) không đổi.

**Đo** (mọi bước nhiệm vụ của world.toml như `QuestJourneyTests`, đi bộ, quái đi như Online, harness dotnet):

| | Tới đích | Tick | Lần dừng rồi đi | Dừng giữa hai bước ĐI |
|---|---|---|---|---|
| Trước sửa | 292/292 | 147 318 | 8 912 | 7 119 |
| Sau sửa | 292/292 | 136 190 | 3 245 | 1 486 |

Lần dừng còn lại chủ yếu là lúc chạm đất sau khi nhảy hay rơi (trạng thái 7), chạy tới chỗ nhún rồi nhảy, và bám thang; người chơi tự
đi cũng dừng như vậy. Đeo cánh không đổi. Test: `PathWalkSlopeTests.Walking_up_a_slope_runs_without_stopping_at_each_cell` (dốc 4 ô:
trước sửa 12 tick đứng, 91 tick; sau sửa 0 tick đứng, 79 tick).

<a id="nối-bước-không-khựng"></a>
#### Chạy, nhảy, rơi nối nhau không khựng (bản làm lại 14/12)

Người dùng báo "tìm đường nó cứ giật giật, đi 3 giây lại dừng". Sau lần sửa dốc ở trên, hết mỗi bước còn lại (chạy → nhảy, chạm đất → chạy,
rơi xuống tầng dưới → chạy) bộ đi theo vẫn nhả cần, chờ đứng hẳn rồi mới bấm bước kế: đứng 2 tick và hình chớp sang dáng đứng. Lấy đà trong ô thì
có khi chạy quá chỗ nhún rồi quay lùi. Server không phải nguyên nhân: cho chính các đường này qua `movement::check` và `Budget`,
khoảng 150 000 gói Move chỉ chừng 35 gói bị từ chối (nhảy sát trần), trước và sau sửa như nhau.

**Sửa** (`PathFollower`, `StepRunner`; tìm đường, thân thử, chi phí không đổi):

- Bước ĐI mà bước kế là ĐI hay NHẢY cùng hướng thì xong ngay khi tới x đích lúc đang chạy hay vừa chạm đất (`WalkOn`).
- Bước NHẢY mà bước kế là ĐI hay NHẢY thì xong ngay khi chạm đất (`Jump(..., glide: true)`), tick chạm đất đã bấm hướng của bước kế.
- Đang ĐI mà bước kế là NHẢY: mỗi tick thử cú nhảy từ đúng chỗ đang chạy (`LandsFromHere`, như [lúc tới chỗ nhún](#nhún-có-thử-trước)),
  đáp đúng khoá thì nhảy luôn, không đi hết bước rồi lùi lại lấy đà.
- Nối vào bước NHẢY lúc chưa đứng thì luôn qua đoạn "tới chỗ nhún": thử nhảy ngay không được thì dừng ở chỗ nhún như trước.

**Đo** (harness dotnet, 292 bước nhiệm vụ × 5 bộ chỗ bắt đầu ngẫu nhiên, đi bộ, quái đi như Online):

| | Tới đích | Tick | Lần đứng lại giữa đường (≥ 2 tick) | Lần đổi hướng |
|---|---|---|---|---|
| Trước sửa | 1460/1460 | 2 382 132 | 39 003 | 4 507 |
| Sau sửa | 1460/1460 | 2 329 741 | 2 200 | 2 820 |

Còn lại là lúc đổi bản đồ, quay đầu, bám thang. Tick nhún, tick chạm đất, tick rời mép (1 tick không dời thân) là của vật lý game gốc, người
chơi tự đi cũng có. Đeo cánh không đổi (vốn đã bay liền). Test: `PathWalkSlopeTests.Runs_jumps_and_drops_join_without_standing_still`.

<a id="thử-mọi-bước-nhiệm-vụ"></a>
### Thử mọi bước nhiệm vụ và các lỗi đã sửa (06/12)

Người dùng báo 06/12 "auto làm NV toàn lỗi", "fix hết bug cái tìm đường". `Tests/EditMode/QuestJourneyTests.cs` chạy "Ấn để tìm
đường" (`QuestPathDriver` + `QuestPath`) cho mọi bước talk/give/duel/kill/damage/reach của `game-server/data/world.toml` trên bản đồ
thật (`game-server/data/maps`), đi bộ và đeo cánh. Mỗi nhiệm vụ bắt đầu ở NPC giao, bước sau đi tiếp từ chỗ bước trước dừng; quái đi
như Online (`MapEntities.SetServerMobs`: hạt giống spawn, tốc độ × 0,75, hộp 40 × 40); qua cổng mở bản đồ đích ở `to_x, to_y`; đích
như server (`quests.rs` `goal`, `step_maps`); cấp 200; tối đa 12 000 tick một bước.

| | Đi bộ | Đeo cánh |
|---|---|---|
| Trước sửa | 151/265 | 157/269 |
| Sau sửa | 269/269 | 269/269 |

Ngoài test, đã chạy thêm 12 bộ hạt giống quái khác và 12 lần bắt đầu mỗi bước từ một chỗ ngẫu nhiên (NPC hay chỗ ra cổng) trên bản
đồ ngẫu nhiên: đều 269/269 cả hai cách. Lần tìm lâu nhất 57 ms (dotnet trên Mac). Hơn 200 ca trước sửa không đi được là vì lỗi thứ
nhất (gần như mọi bước diệt quái).

<a id="đích-dời-khi-đang-chạy"></a>
1. **Đuổi quái đang đi thì đứng im** (lỗi chính). Remake bỏ đường mỗi khi đích dời 1 px rồi chỉ tìm khi trạng thái 0. Quái đi mỗi tick
   nên: tick đứng thì tìm và bấm phím → thân sang chạy (trễ một tick mới dời) → tick sau đích dời, bỏ đường, không đứng nên nhả phím →
   đứng lại chỗ cũ. Bấm, nhả luân phiên mãi. Game gốc (`targets/walk_retarget3.out`) chỉ so đích khi trạng thái 0, đang chạy thì đi
   tiếp; sửa theo đúng vậy, và `o, p` chỉ ghi lúc tìm được đường. **Bản làm lại thêm**: lúc đứng mà đích dời nhưng chỗ cuối của đường
   cũ vẫn trong hộp đích mới thì giữ đường (`PathFollower.EndsIn`). Thân đứng một tick giữa hai bước, nên đuổi quái thì tìm lại ở mỗi
   bước: đeo cánh lượn mãi trên quái; đi bộ ở M2 lật qua lại giữa hai đường bằng chi phí (chạy lấy đà sang trái hay sang phải).
<a id="nhún-có-thử-trước"></a>
2. **Nhảy hụt vì không đứng đúng chỗ nhún** (bản làm lại thêm). Chạy 13 px/tick nên thân thật dừng lệch chỗ nhún đã thử vài px (M2: cần
   1602, chạy quá tới 1620, quay lại quá tới 1594), nhảy sớm 8 px thì đụng mép tường, rơi xuống đáy, bốn lần liền → "Bị kẹt" (8 nhiệm
   vụ đi M2 → M1 → M3). Nay khi đang tới chỗ nhún (còn cách dưới một ô), mỗi tick thử cú nhảy trên bản sao thân thật và phím đang giữ
   (`PathGraph.Simulate`); đáp đúng khoá của bước thì nhảy luôn (`PathFollower.LandsFromHere`). `PathFollower.Tick` nhận thêm `KeyFeed`.
3. **Đeo cánh: thân giữ sẵn khác thân thật** (bản làm lại thêm). Đồ thị giữ một thân cho mỗi khoá (thân đầu tiên tới, như `sql.d`).
   Thân bay ở cùng ô mà cao thấp vài px thì khác hẳn: chỗ sát nền bấm xuống là đứng trên đất (không ĐÁP được), chỗ lơ lửng 8 px không vào
   được hộp quái ±24. Đường tìm từ thân giữ sẵn nên thân thật hỏng bốn lần (M7) hay đi mãi (M12). Đeo cánh nay dựng đồ thị mới từ thân
   thật ở mỗi lần tìm (`QuestPath` và `AutoSeek.PlannedTick` khi hỏng), trừ lần tìm lại vì quái dời chỗ khi đang đuổi: lần đó giữ đồ
   thị cũ (dựng mới mỗi bước làm khựng tới ~120 ms một lần), đường ấy hỏng thì lần tìm sau mới dựng lại (06/12).
<a id="hết-đường-hai-lần"></a>
4. **Hết đường mà chưa tới, lặp mãi không nhắn** (bản làm lại thêm). Game gốc: hết đường chưa tới đích thì tìm lại, không tăng `q`.
   Đường tìm được mà không đưa tới thì cứ thế mãi. Nay hết đường lần thứ hai liền ở cùng khoá với cùng hộp đích thì tính một lần hỏng
   (`q++`, quá 3 → "Bị kẹt, đã dừng tìm đường").
5. **Treo yên giữa thang thì chờ mãi** (bản làm lại thêm). Trạng thái 2 (thang) không tự về 0, nên luật "chỉ tìm khi đứng" chờ mãi,
   không nhắn (gặp khi bước trước tới quái lúc đang leo, hay người chơi bấm lúc treo trên thang). Nay chưa có đường mà đang treo trên
   thang thì giữ xuống, leo hết thang rồi tìm.

**Không có đường từ bản đồ kín.** Cổng Luyện Ngục (M15), Luyện Ngục 1–4 (M18–M21), Hang Bạch Hổ (M24) và Đấu Trường (M29) không có cổng
đi bộ ra bản đồ thường (M15 ra bằng cổng `world_map`, M29 bằng NPC), nên bắt đầu ở đó báo "Không tìm được đường tới đích" như đồ thị
cổng của game gốc. Chưa đổi.

Test: `QuestJourneyTests.Every_quest_step_reaches_its_goal` (đi bộ, đeo cánh; bỏ qua khi không có world.toml hay bản đồ),
`QuestPathTests.Chases_a_walking_mob_without_dropping_the_path_every_tick`.

<a id="còn-mở"></a>

## Còn mở

Phần cần máy thật đã chép sang [measure-todo](measure-todo.md): NV14, NV15, NV16 (tìm đường), GD19 (mũi tên).

1. Thuật toán (REA 05/12, [Thuật toán](#thuật-toán-tìm-đường)): chi phí LEO và BAY; nút kế BAY và hàng khoá khi đeo cánh (chỉ đọc code);
   khoảng y của lối tắt gần đích (chỉ đọc code); luật chỗ nhún ở ô 48 px; đống quá 256 phần tử và nút cũ (đã thăm) có tính vào 6000 lần mở rộng không;
   `sqv.d18` (260 KB) chưa đọc từng dòng; thân trên thang có tính là tới đích không.
2. Máy chủ thật có điền `sqpo.h` (phần thêm của s2c/39) không: chưa bắt gói nào có phần này (NV15).
3. Boss sinh từ s2c/1177 có nằm trong `sqjl.g` (danh sách `a25` quét) không; nếu không thì loại 3 luôn báo "Không thấy boss".
4. Nhánh cổng là NPC (`jn.a == 2`) sau khi tới hộp NPC (giả lập dừng ở `sqk.d()`); chỗ `w` về 0.
5. `sqcf.h`: chỉ `sqcf.a(sqhj)`, `sqcf.d()` bật, `sqa` không bật; với mã 1/2/4/8/16 phím xuống như nhau dù `h` = 0 hay 1. Tác dụng còn mở.
6. `sqe.b(IIIII)` (`sqe.a` với 3r) được gọi ở đâu (không phải bước đi).
7. Giá trị chạy thật (Frida): `sqn.f()`, `sqf.b()`, thời điểm toast, đường đi thật so với remake (NV16).
8. **Mũi tên nhiệm vụ** ([mục trên](#mũi-tên-nhiệm-vụ)): thứ tự vẽ so với bóng chat/số nổi, biển `sqfu` trong `sqjl.f`, giá trị
   chạy thật (Frida) của `sqfr.a`, `sqkv.d()`, toạ độ `sqno.c/d` chưa đo. `marrow` (`sqh.i`) không thấy hàm nào đọc.
9. **Chọn của bản làm lại 05/12** ([Bản làm lại](#bộ-tìm-đường-của-remake)), giữ cách gần nhất đã chứng tới khi đọc được:
   - LEO tốn số tick + 10 như NHẢY; BAY là của bản làm lại ([Bay khi đeo cánh](#bay-khi-đeo-cánh)), nút kế BAY của game gốc chưa đọc.
   - Chỗ nhún sau đoạn chạy lấy đà: nhảy phải chạy về trái ô + 12, nhảy trái về trái ô + 35, và phải còn cùng khoá; chỉ khớp một điểm
     đo (giữa 90 → 51, chi phí 40).
   - Nút đầu dùng chính thân nhân vật (cờ hướng, phím đang giữ); game có lấy thân đã giữ của khoá đó không thì chưa rõ.
   - ĐI cũng hỏng ở 240 tick (báo cáo chỉ nêu NHẢY); LEO xong khi trạng thái 0 sau khi đã bám thang.
   - Nút cũ trong đống (khoá đã đóng) bị bỏ và không tính vào 6000 lần mở rộng.
   - Thân đang trên thang vẫn có thể là "tới đích" (không lọc trạng thái).
   - Hộp quái lấy theo khung vẽ của `MobWalker` (trái, đỉnh, rộng, cao); quái đang ẩn bị bỏ khỏi danh sách quét.
   - Loại quái so bằng mã quái của server; mã bản đồ trong QuestMaps và MapGraph là mã của remake.
   - "Cảnh chưa sẵn sàng" = chưa có bản đồ hay đang chuyển cảnh (hộp VS); việc dừng khi vào trận làm ở `EnterBattle`, không đợi tick
     bản đồ kế tiếp.
   - `w` (số tick đẩy cổng) về 0 khi bắt đầu, sang bản đồ mới và khi dừng; w lên 51 thì tính một lần hỏng và về 0 để đẩy lượt mới
     [project đặt 05/12, trước đó w > 51 trả mặt nạ 0 nên nhân vật đứng im mãi trong hộp cổng].
   - Cảnh chưa sẵn sàng chỉ chờ (không đếm 375 tick như hộp "Vào").
   - Cấp của bản đồ trong MapGraph lấy từ các vùng `world_map` không đóng của server.
   - <a id="khoá-nhiệm-vụ-trong-mapgraph"></a>**Khoá nhiệm vụ** (sửa 07/12, người dùng báo "trả nhiệm vụ cho tướng quân Lê Viễn bị
     lỗi map"): BFS của client chỉ xét cấp, nên nhân vật cấp 115 ở nhiệm vụ 37 đi Tiên Cốc → Rìa Hồng Giang theo lối ngắn nhất qua
     Nguyệt Đàm (vùng khoá tới nhiệm vụ 46) và bị chặn ở cổng "Bạn cần hoàn thành nhiệm vụ trước khi tới đây". Nay MapGraph riêng
     từng nhân vật: vùng còn khoá nhiệm vụ (`travel::has_quest` sai) gửi cấp 65535 (`QUEST_LOCKED_LEVEL`), BFS bỏ bản đồ đó nên đi
     Cửu Phong → Hồng Giang. Server gửi lại MapGraph sau mỗi lần nhiệm vụ đổi (cùng QuestMaps). Đích tự nó khoá nhiệm vụ thì client
     báo "Chưa đủ cấp để tới bản đồ này" (bộ tìm chỉ có lời cấp). Chỉ đổi server, không đổi giao thức. Test Rust
     `map_graph_marks_quest_locked_maps_unreachable_for_this_player`.
   - M16 Thiên Môn, M17 Mẫu Sơn (chuỗi nhiệm vụ 63–80 của project): có cổng thật M3 ↔ M16 ↔ M17 (102503, 101016, 102616,
     102517; project đặt 05/12), nên MapGraph có cạnh vào và tìm đường tới đích ở M16/M17 từ mọi bản đồ (đủ cấp; khoá nhiệm vụ
     67/74 server kiểm lúc qua cổng, và từ 07/12 có trong MapGraph: [trên](#khoá-nhiệm-vụ-trong-mapgraph)). Test: Rust `map_graph_has_the_map_portals_in_file_order_and_the_open_region_levels`,
     `the_thien_mon_mau_son_chain_has_maps_for_every_goal`; Unity `Map_route_reaches_thien_mon_and_mau_son_on_the_server_graph`
     (đọc world.toml, mirror cần `GAME_DATA`).
   - Quái di chuyển: hộp đích đổi theo quái nên có thể tìm lại nhiều lần (giật bước); chưa so với máy thật.
   - Nhiệm vụ 28 bước 3: loại đích chưa đối chiếu với gói thật.
   - Tự đánh với C = 1 (tự tìm quái theo nhiệm vụ) chưa nối vào bộ tìm đường mới; `AutoSeek` vẫn dùng bộ cũ.
