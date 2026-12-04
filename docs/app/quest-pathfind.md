# Dấu hỏi trên NPC và "Ấn để tìm đường" (REA 03/12)

Binary: APK 1.1.2 (`captures/apk-1.1.2-vc9`, cùng bản với mọi địa chỉ khác trong docs/app). Bản 1.2.0 đổi tên lớp
(`com.mh.sqpo` ở 1.2.0 là lớp khác), chưa đối chiếu. Bằng chứng: `captures/evidence-questpath-0312/` (trace JNI `jni/*.trace`,
giả lập `*.py` + `*.out`, chạy bằng harness `captures/evidence-verify3-0105/harness/E.py`).

## Tóm tắt

| Câu hỏi | Trả lời |
|---|---|
| NPC của bước nhiệm vụ có dấu hỏi không? | Có. `sqkv.e()` 0x10ac52c (nháy 20 tick) khi mã chỗ của NPC (`sqjn.c`) = `sqmj.a()` = `sqpo.e` của bước đang làm ([map-entities](map-entities.md#npc-sqkv)). [Đo code] |
| `sqpo.e` lấy từ đâu? | `npcId` (i32 thứ năm của mỗi bước s2c/39): `sqpv.a(sqm, n, int, Z)` 0x18fad94 đọc `stt, chữ, thamSố, cần, npcId` rồi `sqpo.a(thamSố, cần, npcId)` 0x18fbea4, `sqpo.a(III)` 0x177c0d0 gán `c, d, e`. Bước không có NPC: −1. [Đo code] |
| Vì sao bản Online không thấy dấu hỏi? | Gói Quests của server bản làm lại chỉ có `chữ, cần` mỗi bước; `WorldScreen.ApplyQuests` để `Place` = −1. Đã thêm gói mới QuestGoals (S2C 27, ngay sau Quests) mang `u32 chỗ` (mã NPC, `ffffffff` khi không có) mỗi bước; Quests giữ nguyên để client cũ không hỏng. [Sửa 03/12] |
| Bấm "Ấn để tìm đường" làm gì? | Tự đi tới đích của bước đang làm: bấm phím ảo cho nhân vật như người chơi, tới nơi thì chọn và nói chuyện với NPC (quái: chọn rồi chém). Bấm lần nữa, chạm màn hình ngoài bảng, bấm phím hay mở cửa sổ là dừng. Bộ tìm đường `com.mh.b` không vẽ gì (không có `draw`/`act`, không nạp ảnh). [Đo code] |
| Có mũi tên chỉ hướng gắn với nhân vật không? | Có, nhưng **không thuộc tìm đường**: `com.mh.sqmk` ("QuestArrow") vẽ mỗi khung sau nhân vật, luôn luôn khi NPC của bước đang làm có trên bản đồ. NPC ngoài màn: mũi tên `pointer_arrow` (11 khung 0,08 s) trên elip quanh nhân vật, xoay về phía NPC, kẹp trong màn. NPC trong màn: mũi tên trên đầu NPC chỉ xuống. [Đo code + giả lập, [Mũi tên nhiệm vụ](#mũi-tên-nhiệm-vụ)] |
| Qua nhiều bản đồ? | Game gốc có: đồ thị bản đồ `com.mh.b.sqf` từ gói s2c/1274 (`sqg.a` 1274), `sqh.a(sqf, cấp, sqpo.h, bản đồ hiện tại)` ra chặng kế (`sqi`: cổng `b`, bản đồ sau `c`). Bản làm lại chưa có gói đồ thị: **còn mở**. |

## Lớp

| Lớp | Là gì | Địa chỉ |
|---|---|---|
| `com.g.t.sqeb` | Bảng nhiệm vụ. `j()` = chạm bảng (tab Chính) | `j()` 0x387464c, `k()` (chữ) 0x38751d8 |
| `com.g.t.sqea` | `b(sqmj)` = bước đang làm `sqpo` | |
| `com.mh.b.sqa` | Bộ tìm đường (tĩnh). `i` đang chạy, `k` bước, `l, m` mã nhiệm vụ và chỉ số bước lúc bắt đầu, `q` số lần đi hỏng, `B`/`z` quái đích, `n` bộ đi theo `sqy`, `u` bản đồ kế | bảng dưới |
| `com.mh.b.sqd` | `InputAdapter`: phím hay chạm thì dừng | `keyDown` 0x1a6993c, `touchDown` 0x1a66930 |
| `com.mh.b.sqe` | Chuỗi và phép so | `a()` 0x1a6be40 = 48, `b()` 0x1a6beb0 = 34, `a(II)` = a + b/2, `b(II)` = a + b, `a(I)` 0x1a6bbe4 = (i > 3), `a(IIII)` 0x1a6aee0 = (c ≠ a ∨ d ≠ b), `b(IIII)` 0x1a6bf20 = (\|a − c\| ≤ 59 ∧ \|b − d\| < 40), `a(IIIIII)` 0x1a6b764 = (\|a − c\| ≤ e ∧ \|b − d\| ≤ f), `a(ZZ, sqj)` 0x1a6a83c (lời nhắn khi bắt đầu) |
| `com.mh.b.sqz` | `a(sqpo)` 0x1b52c5c = `f ∈ {1, 2, 3, 4}` và `h.length ≥ 1` | |
| `com.mh.b.sql`, `sqy`, `sqv`, `sqw`, `sqx`, `sqt`, `squ` | Tìm đường theo vật lý trên lưới (A*, trạng thái thân, thao tác) và đi theo | chưa đọc |
| `com.mh.b.sqf`, `sqg`, `sqh`, `sqi`, `sqj` | Đồ thị bản đồ (s2c/1274) và chặng | chưa đọc gói |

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
| 3 | boss loại `c` | "Không thấy boss trên bản đồ" |
| 4 | bản đồ: `sqc.a()` rỗng (đã ở đó) | |
| khác | | "Bước này không tự tìm đường được" |

Các mẫu s2c/39 đã bắt ([10-quests](events/10-quests.md#s2c-39)) dừng ngay sau `npcId`, tức máy chủ lúc đó không gửi phần thêm
(`f` = 0). Cờ `Z` lấy ở đâu: **còn mở**.

Bản làm lại gửi `u8 loại, u32 đích` sau `chỗ` trong QuestGoals: nói chuyện / giao đồ / tỷ thí → 1 + mã NPC, diệt quái → 2 + mã quái,
gây sát thương boss → 3 + mã quái, tới bản đồ → 4 + mã bản đồ, còn lại 0 + `ffffffff` (`packets::quests::goal`).

## Bấm bảng nhiệm vụ

1. `sqeb.j()` 0x387464c (giả lập `arrive.py`): `sqa.a()` đúng thì `sqa.e()`; sai thì `msg = sqa.a(sqea.b(sqin.r))`, `msg` khác
   null thì toast (`com.g.o.sqr.a` 0x32f6070: bỏ chuỗi rỗng, `com.g.o.sqt`); rồi `k()` đổi chữ "Đang tìm đường..." / "Ấn để tìm đường".
2. `sqa.a(sqpo)` 0x1a2c978 (giả lập `start.py`, `start_a6.out`): `sẵnSàng = com.mh.s.sqn.a().f() && !sqf.a().b()` (cờ máy chủ và
   đồ thị bản đồ có dữ liệu), `được = sqz.a(sqpo)`, chặng = `sqh.a(…)` khi sẵn sàng; `sqe.a(sẵnSàng, được, chặng)` (giả lập `msgs.py`):
   chưa sẵn sàng → "Chức năng đang được cập nhật."; bước không được → "Bước này không tự tìm đường được"; không có chặng →
   "Không tìm được đường tới đích"; chặng chặn vì cấp → "Chưa đủ cấp để tới bản đồ này"; có chặng → null. Null thì `j()`, `i` = true,
   `k` = bước, `l` = mã nhiệm vụ, `m` = chỉ số bước, `q` = 0.
3. Mỗi tick `sqa.a(sqir)` 0x1a393fc (trace `sqa_a18.trace`): có `Window` modal đang hiện (`com.g.e.sqex.a(Stage)` 0x2b2560c duyệt
   con của root, `isModal && isVisible`) → `e()`; `sqe.a(l, m, sqmj.a, sqmj.h)` (nhiệm vụ hay bước đổi) → `e()`; bản đồ đổi → bỏ
   đường, `q` = 0; rồi tìm đích (bảng trên) hay chặng cổng, đi.
4. Đi: `sqy` cho bit phím (1 lên, 2 xuống, 4 trái, 8 phải: `sqv` clinit), `sqa.a(sqir, sqlp, int)` 0x1a63144 so với phím đang giữ
   (`sqcf.a()`) và gửi `sqcf.a(mã)` (nhả) / `sqcf.a(mã, sqlp)` (bấm): **cùng đường phím của người chơi**. Đi hỏng thì `q++`,
   `sqe.a(q)` (q > 3) → `a("Bị kẹt, đã dừng tìm đường")` (0x1a55b3c, 0x1a5e8d0, 0x1a5f8a4).
5. Hộp đích NPC `sqa.a(sqkv, sqlp)` 0x1a4470c (giả lập `npcbox.py`): `(jn.d + rộng/2, jn.e + cao) ± (48, 34)` với `rộng × cao`
   = hộp nhân vật `sqlp.m` (25 × 48); vào hộp khi `sqe.a(giữa hộp, đáy hộp, a, b, c, d)` (≤).
6. Tới nơi `sqa.a(sqir, sqlp, sqc)` 0x1a5a9a4 (giả lập `arrive.py`, `mobarrive.py`):
   - NPC: nhả phím (`a(…, 0)`), `sqe.b(trái, đỉnh, jn.d, jn.e)` (\|dx\| ≤ 59, \|dy\| < 40) thì `sqlp.a(npc)` (chọn), `sqlp.q/r/j`,
     `sqlp.b(npc)`, `sqir.h()`, `sqir.R()` (nói chuyện như chạm NPC đã chọn), `sqcf.b()`.
   - Quái: `sqe.a(giữa, đáy, a, b, 48, 34)` thì nhả phím, `sqlp.a(quái)` (chọn, tên "X lvN"), `sqlp.g(4)` (chém), `sqa.e()`.
7. `sqa.a(String)` 0x1a33100 (giả lập `start.py a5`): `sqcf.b()` (xoá cờ phím và hai đệm), `j()`, toast lời nhắn nếu có.

<a id="huỷ-khi-người-chơi-chạm"></a>

## Huỷ khi người chơi chạm

`com.mh.b.sqd` (giả lập `sqd.py`, `sqd.out`; `com.mh.a.sqb` là tự động đánh):

- `keyDown(mã)`: `sqa.a()` thì `sqa.g()` (mọi mã đã thử: 19, 4). Tự động đánh `sqb.a() && !sqb.d()` thì `sqb.h()`. Trả false.
- `touchDown`: `sqa.a()` và vật trên cùng ở điểm chạm (`stage.hit(…, true)`) **không** thuộc `sqlf.o` (bảng nhiệm vụ) thì `sqa.g()`.
  Chạm trên bảng thì không huỷ (để `sqeb.j()` bật/tắt).
- `sqa.g()` 0x1a371d8: `j()` rồi `sqa.a(sqcf)` 0x1a36c6c → `sqcf.b()`. Không toast.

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

| Phần | File | Theo |
|---|---|---|
| Gói QuestGoals (S2C 27): chỗ, loại, đích | `packets/quests.rs` `quest_goals_body`, `goal`; `WorldMessages.QuestGoals/ApplyGoals`; `RemoteWorld`; `QuestStepInfo` | s2c/39 `npcId`; `sqpo.f/g` |
| Bắt đầu, dừng, tick | `Core/Quest/QuestPath.cs` | `sqa.a(sqpo)`, `e()`, `a(sqir)` |
| Hằng, chuỗi | `Core/Quest/QuestPathSpec.cs` | `com.mh.b.sqe` |
| Chạm bảng, huỷ, bấm phím mỗi tick | `Runtime/UI/Screens/World/QuestPathDriver.cs`, `WorldScreen.Path.cs`, `WorldScreen.LatchInput/StepHero` | `sqeb.j()`, `sqd`, `sqa.a(sqir, sqlp, int)` |
| Chạm có trên bảng không | `WorldHud.PointerOnQuestPanel` (EventSystem raycast, vật trên cùng là con của bảng) | `stage.hit` + `isDescendantOf(sqlf.o)` |
| Tìm chuỗi phím | `Core/Map/PathPlanner.cs` (+ `PlatformBody.Clone`, `KeyFeed.Copy`) | **không phải của game gốc** (xem dưới) |

- Phím ảo đi `KeyFeed.Stick(bit)` → `WorldScreen.PressKey` → `PlatformBody.KeyDown`, đúng đường cần ảo của người chơi; mỗi tick
  `QuestPathDriver.Tick` chạy trước `MapView.StepHero`, và `LatchInput` bỏ cần ảo của người chơi khi đang tìm đường.
- Bộ tìm chuỗi phím thử các thao tác (chạy 3/8/24 tick, nhảy chéo, nhảy rồi lượn, giữ lên/xuống) trên bản sao nhân vật và bản
  sao `KeyFeed`, A* không chặt theo số tick + khoảng ngang / 13, tối đa 6000 chỗ nghỉ (như bot `NetJourneyTests`). Chuỗi bấm thật
  ra đúng chỗ đã thử vì cùng vật lý, cùng phím.
- **Không đứng hình** (03/12): `PathSearch` giữ hàng đợi, tập đã thăm và chỗ nghỉ đang mở giữa các tick; `QuestPath.Tick` gọi
  `Step(PathPlannerSpec.SearchBudgetMs = 4)` mỗi tick và để nhân vật đứng yên (mask 0) tới khi tìm xong. Trước khi tìm nhả hết phím
  ảo (bản sao bắt đầu với bảng phím trống như bản thật); tìm xong mà nhân vật đã dời thì tìm lại. Hết chỗ thử hay quá 6000 chỗ nghỉ:
  "Không tìm được đường tới đích" ngay, không thử lại 4 lần. Chọn chia tick trên luồng chính thay vì luồng nền vì an toàn hơn (không
  chia sẻ trạng thái giữa luồng, huỷ chỉ là bỏ đối tượng). Chuỗi phím giữ dạng danh sách liên kết (không chép cả chuỗi mỗi thao
  tác); `PlatformBody.Clone` chỉ phản chiếu các trường mảng, `FrameTicks`, delegate (lọc theo kiểu một lần).
  Đo (`QuestPathBenchTests`, EditMode trên Mac, Unity 2022.3; số trên điện thoại sẽ lớn hơn):

  | Ca | Trước: một tick | Sau: tổng / số tick / tick nặng nhất | Chỗ nghỉ | Bước mô phỏng |
  |---|---|---|---|---|
  | M1 (90, 672) → Hương Lão | 7 ms | 4 ms / 2 / 4,06 ms | 49 | 15 058 |
  | M1 → hộp đích giữa trời (không tới) | 439 ms | 193 ms / 48 / 4,96 ms | 2 871 (hết chỗ) | 921 154 |
  | M9 (157 × 30 ô) → hộp đích giữa trời | 449 ms | 223 ms / 54 / 6,41 ms | 3 226 (hết chỗ) | 1 035 627 |
  | `Clone()` | 5,15 µs | 1,53 µs | | |

  "Trước" là bản đầu (tìm trọn trong một tick, bản sao phản chiếu mọi trường, chép chuỗi phím), giữ nguyên trong test để so; hai
  bản cho cùng kết quả và cùng chuỗi phím (test so). Tick nặng nhất vượt 4 ms một chút vì kiểm giờ sau mỗi thao tác thử.
- Sẵn sàng: bản làm lại coi như cờ máy chủ bật; chỉ đi trên bản đồ hiện tại. NPC không có trên bản đồ thì "Không tìm được đường
  tới đích" (như game gốc khi không có chặng).
- Server kéo về (gói Position) thì tính một lần hỏng và tìm lại.
- Test: `Tests/EditMode/QuestPathTests.cs` (đi từ (90, 672) tới Hương Lão trên M1 qua `KeyFeed` mà mỗi tick nằm trong ngân sách
  `movement::Budget` của server, chạm cần thì dừng, bấm lại thì dừng, bước đổi, cửa sổ modal, không có đích, NPC ngoài bản đồ, hộp
  đích/hộp tới nơi, NPC không tới được kết thúc bằng thông báo và không tick nào quá ngân sách).

<a id="còn-mở"></a>

## Còn mở

Phần cần máy thật đã chép sang [measure-todo](measure-todo.md): NV14, NV15, NV16 (tìm đường), GD19 (mũi tên).

1. **Thuật toán chọn đường của game gốc** (`sql` A* 6000 nút / 10 (`sql.b`, `sql.c`), `sqy`, `sqv` mô phỏng thân, `sqt` thao tác):
   chưa đọc. Đường remake chọn có thể khác đường game gốc chọn (đích, điều kiện tới nơi, lời nhắn thì theo binary).
2. **Đi qua cổng sang bản đồ khác**: cần gói s2c/1274 (đồ thị `sqf`: 5 mảng int) và `sqpo.h` (danh sách bản đồ của đích) cùng
   `sqh.a`. Chưa bắt gói 1274 lần nào. Cần đo: bắt s2c/1274 và một s2c/39 có phần thêm (`Z` bật) trên máy thật.
3. **Cờ `Z` của `sqpv.a(…, Z)`** và cờ máy chủ `com.mh.s.sqn.f()`: chưa đọc nguồn. Nếu máy chủ thật chưa bật thì game gốc luôn báo
   "Chức năng đang được cập nhật."; ảnh người dùng chụp chỉ thấy chữ "Ấn để tìm đường", chưa thấy bấm.
4. **Loại 2, 3 (quái, boss)**: hộp đích `sqa.a(sqkf, sqlp)` 0x48c0c mới đọc một phần (`b` = đáy hitbox quái; `a`, `c`, `d` qua
   `sqe.a(III)` và một lớp khác). Remake chưa đi tới quái: bước diệt quái báo "Bước này không tự tìm đường được". Loại 4 (bản đồ)
   cũng chưa làm.
5. **Trong trận**: `sqa.a(sqir)` chỉ chạy trên cảnh bản đồ; remake tạm dừng (không bấm) khi đang chuyển cảnh vào trận. Chưa đọc
   game gốc có bỏ đường khi vào trận không.
6. **`sqcf.h` (cờ đang tự đi)** khi tìm đường: chưa thấy `sqa` bật; remake để tắt (phím ảo vẫn bỏ chọn tay như phím người chơi).
7. Giá trị chạy thật (Frida) của `sqn.f()`, `sqf.b()`, thời điểm toast: cần điện thoại, chưa đo.
8. **Mũi tên nhiệm vụ** ([mục trên](#mũi-tên-nhiệm-vụ)): thứ tự vẽ so với bóng chat/số nổi, biển `sqfu` trong `sqjl.f`, giá trị
   chạy thật (Frida) của `sqfr.a`, `sqkv.d()`, toạ độ `sqno.c/d` chưa đo. `marrow` (`sqh.i`) không thấy hàm nào đọc.
