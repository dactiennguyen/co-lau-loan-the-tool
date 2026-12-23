# Người chơi khác trên bản đồ và hiệu ứng bản đồ

Đọc tĩnh ngày 30/11 (game 1.1.2), không dùng điện thoại hay Frida. Cách đọc giống [Cánh, hào quang và thú cưng](character-sprites.md#cánh-sau-lưng): `jni/trace.sh`, `native.py` và chạy thẳng hàm native trong bộ giả lập JNI. Gói mạng: [09-players-chat](events/09-players-chat.md).

**Unity chưa có kết nối server cho bản đồ** (yêu cầu ngày 30/11: chưa nối server, không thêm mã mạng hay bộ đọc gói). Người chơi khác chỉ đi qua `IWorldDataSource.Players(map)`. Bản offline trong `Games.Dev` sinh người chơi giả.

## Gói và trường

| Việc | Gói | Trường dùng để vẽ |
|---|---|---|
| Vào khu: danh sách | `s2c/1263` | mỗi mục = bản ghi người chơi + đuôi như `s2c/1212` |
| Một người vào / làm mới | `s2c/1167` | tên, id, cấp, x/y, `trangBị[0..2]` (mũ, áo, vũ khí), `trangBị[4]` cánh, `trangBị[5]` hào quang, khối ngoại hình, sứ quân |
| Rời khu | `s2c/1170` | id |
| Di chuyển | `s2c/1262` mỗi 100 ms | id, x, y (góc trên-trái hitbox, đơn vị server), trạng thái, cờ hướng |
| Đổi đồ | `s2c/1166` | 6 số `trangBị`, cường hoá và hệ vũ khí |
| Thú cưng | `s2c/1212` | 9300…9302: mã thú; `sqiw.run` gọi `sqlp.h(mã)` nên người khác thấy thú đi theo ([Thú cưng trên bản đồ](character-sprites.md#thú-cưng-trên-bản-đồ)) |

- Bộ đọc bản ghi: `sqpv.aa70` (0x18e9474). Thứ tự `trangBị` đọc lại bằng `trace.sh`: `al`, `am`, `an`, (bỏ một số), `ao`, `ap`. [Đo code]
- Toạ độ: x, y của gói là góc trên-trái hitbox ở đơn vị server ([Neo trên bản đồ](character-sprites.md#neo-trên-bản-đồ)). Chân ở client = (x·1,5 + 12,5, y·1,5 + 48) (`MapPlayer.FeetX/FeetY`).

## Dựng và vẽ

- Người khác cũng là `com.mh.sqlp`, dựng bằng `sqlp.b(sqcc)` (0x1228778). Nhân vật của mình dùng `sqlp.a(sqcc)` (0x121f800). Hai hàm giống nhau trừ hai chỗ:
  - Bộ dựng lớp: `sqbr.c(sqcc)` cho người khác, `sqbr.a(sqcc)` cho mình.
  - Cánh: `sqew.f(sqcc.ao)` cho người khác, `sqew.a(sqcc)` (đồ đang mặc) cho mình.
  - Hào quang: cả hai `sql.a(sqcc.ap)`.
- Động tác theo trạng thái: cùng `sqlp.f(trạng thái)` (0x124b1e0) cho mọi `sqlp`. Chạy hàm này với từng trạng thái:
  - 1: `sqci` chạy `U`, cánh động tác 1;
  - 4: chém (`f`, cánh động tác 2);
  - 2 và 8: thang (`sqcq g`);
  - 0: đứng.

  Trạng thái 5 (lên), 6 (rơi), 7 (chạm đất) theo bảng `c2s/1169` ([09](events/09-players-chat.md#own-move)). [Đo code; 5/6/7: Đo gói]
- **Tên:** đã đọc ở [Tên và thẻ](character-sprites.md#tên-và-thẻ). `sqlp.u` = true với người khác nên tên vẽ màu trắng; của mình xanh `CYAN`. Thẻ sứ quân vẽ như nhau.
- **Hiệu ứng vũ khí** của người khác chỉ bật khi cài đặt `sqlr.l()` bật (`af.sqi.a(sqcc)`, [Hiệu ứng vũ khí](character-sprites.md#hiệu-ứng-vũ-khí)), mặc định BẬT; game xét cài đặt **mỗi lần vẽ** (`sqci.a` 0x95fccc), nhân vật mình luôn bật. Unity: `HudPrefs.OtherWeaponFx` (khoá `weapon_fx_others`), `MapPlayerLayer.Update` đọc mỗi khung và `PlayerView.WeaponFx` đổi mã ngay, nên đổi cài đặt áp dụng liền cho người đang có trên bản đồ (test `MapPlayersTests`).

<a id="đồ-người-khác"></a>

## Đồ người khác

Client: `PlayerMessages` đọc khối đồ (`PlayerLook`: thú, nón, áo, vũ khí, cánh, hào quang, cường hoá, hệ vũ khí, Ẩn Nón) cuối mỗi
người của Players/PlayerEnter và gói PlayerLook (57, như `s2c/1166` + `s2c/1212`); `RemotePlayers` thay `PlayerInfo.Look`.
`RemotePlayerFeed.Look` đổi ra `CharacterRecord` (`hat`, `clothing`, `weapon`, `wing`, `aura`, `weaponLevel`, `weaponElement`, `hideHat`,
`pet`); đồ khác lần trước thì báo lại người đó trong danh sách vào (cùng `MapPlayer`), `MapPlayerLayer` gọi `PlayerView.Restyle`: dựng
lại lớp hình, cánh, hào quang, hiệu ứng vũ khí trên cùng rig, giữ chỗ đang đi; thú chỉ dựng lại khi mã thú đổi. Server: [Đồ người khác
thấy](../../game-server/docs/rules/multiplayer.md#đồ-người-khác-thấy): cánh theo ô cánh, hào quang theo cấp cường hoá, Ẩn Nón theo
ô của Bản thân ([Cánh, hào quang, Ẩn Nón](../../game-server/docs/rules/items.md#cánh)). Trận với người chơi chưa có
(`RemoteBattleSource`): bản ghi đối thủ cần cùng các trường khi làm.

<a id="nội-suy-vị-trí"></a>

## Nội suy vị trí

`sqlp.ar` là `com.mh.sqmu`. Mỗi cập nhật vị trí là một `sqkj(x, y, trạng thái, cờ[5], thời điểm, …)`.

- `sqmu.a(sqkj)` (0x13b3384) chỉ đưa cập nhật vào hàng đợi `ConcurrentLinkedQueue`.
- Mỗi khung hình, `sqmu.a(long now, x, y, w, h)` (0x13b52b0) chuyển hàng đợi sang `ArrayDeque`. Lúc chuyển, `sqmu.b(sqkj)` (0x13bd714) chỉnh lại thời điểm của từng cập nhật, có dùng `Math.max(−60, …)`. Rồi nó trả `sqmv{sqkj mới, đang đi, x, y, tới nơi}`.
- Chạy hàm này với 6 cập nhật cách nhau 100 ms, x tăng 12 mỗi lần: [Đo code]
  - Cập nhật có thời điểm t chỉ bắt đầu chạy lúc t + 200 ms. `sqmu.r` = 200 là hằng `sqmu.a` = 200 trong jadx.
  - Giữa hai cập nhật, x, y đi **thẳng đều**: 300 → 304 → 308 → 312 qua các bước 40 ms.
  - Trạng thái và hướng đổi khi tới cập nhật mới.
- Unity: `PlayerTrack` (Core/Players) giữ các cập nhật, vẽ ở `now − 200 ms`, nội suy thẳng x, y, lấy trạng thái và hướng của cập nhật trước (`PlayerTrackSpec.DelayMs`). Test: `MapPlayersTests`, `MapFix01Tests`.

<a id="chỉnh-thời-điểm"></a>

- **Cắt về số nguyên** (xác minh lần 2, 01/12): mỗi tick `sqmu.a11` tính `x = (int)(a.x + k·(b.x − a.x))`, y cũng vậy (`scvtf; fmul; fadd; fcvtzs` 0x13bb720–0x13bb730, 0x13bbcfc–0x13bbd04), cắt về 0, rồi `sqmu.a(IIII)` đặt `sqmv.c/d`. Unity: `PlayerTrack.Sample` trả `PlayerPose.X/Y` kiểu `int` đã cắt; `PlayerView` vẽ từ số nguyên đó. Toạ độ đó đã là toạ độ client, xem [Toạ độ client](#toạ-độ-client).
- <a id="toạ-độ-client"></a>**Toạ độ client** (xác minh lần 3, 01/12): `com.mh.sque.a` 0x19a9820 đọc x, y của gói rồi đổi qua
  `com.mh.sqjp.c` 0x10204d4 trước khi dựng `sqkj` (giả lập `captures/evidence-verify3-0105/claude/s/settle_que.py`: 404 → 606, 505 → 758).
  `sqjp.c(n)` = `sqev.a(3n + 1, 2)` khi `sqjp.a()` = `sqfe.n && sqk.b(sqk.b())`, không thì giữ n. `sqfe.n` = true ở clinit 0xc4d660;
  `sqk.b(int)` 0x6f507c đúng với bậc tài nguyên 1, 2, 4 (máy thử bậc 2). Đây là nhánh của bản đồ 1,5× mà remake dùng (`MapSpec.ClientTile` 48).
  `sqev.a` chia làm tròn xuống: −10 → −15, −2 → −3, −1 → −1, 1 → 2, 101 → 152 (giả lập `captures/evidence-fixv3/s/jpc.py`, `kb.py`,
  `fe_clinit.py`). Unity: `MapPlayer.Client` (hằng `PlayerTrackSpec.Client` 3, 1, 2); `PlayerView` đổi mọi `PlayerMove` lúc nhận
  (`PlayerTrack.ToClient`), nên `PlayerTrack` giữ, nội suy và cắt trên toạ độ client; `MapPlayer.FeetX/FeetY` chỉ cộng nửa bề rộng hộp
  (12,5) và chiều cao (48), không nhân 1,5 nữa. Test `VerifyFixV3Tests`.
- **Chỉnh thời điểm** (`sqmu.b(sqkj)` 0x13bd714, giả lập `mu.py`, `mu2.py`; checklist 01 #100): p = thời điểm (đã chỉnh) của cập nhật trước, gap = e − p. Trạng thái `c` = 0: `e' = max(e, p + 40)` (`Math.max(JJ)J` 0x13c0018). Trạng thái khác 0 và gap ≤ 180: `e' = p + 120 + kẹp(gap − 120, −60, 60) / 10` (chia cắt về 0, hằng −60 ở 0x13be7e4): gap ≤ 60 → +114, 100 → +118, 119–121 → +120, 150 → +123, 180 → +126. Gap > 180: giữ nguyên. Ví dụ 1000, 1100, …, 1500 (cái cuối đứng yên) thành 1000, 1118, 1235, 1350, 1464, 1504. Unity: `PlayerTrack.Retime` trong `Push`, hằng `PlayerTrackSpec.Retime`. **Giới hạn trễ (khác gốc, 12/12)**: công thức giả định gói cách ~120 ms (nhịp 114–126 ms thì trễ ổn định ≤ 54 ms); server bản làm lại gửi Move mỗi 100 ms (`MOVE_EVERY`, `RemoteWorld.MoveIntervalMs`) nên gap ≤ 60 sau vài gói, mỗi gói +114 → trễ thêm 14 ms/gói, 10 s chạy liền trễ 1,4 s. `Push` kẹp `e' = min(e', e + 200)` (`PlayerTrackSpec.Retime.MaxLag` = `DelayMs`): không đụng nhịp gốc, vẫn dàn đều hai gói về cùng lúc, người khác hiện chậm nhất 400 ms. Test `PlayerTrackTests.A_long_run_at_100_ms_keys_never_lags_more_than_max_lag`. **Phần tử đang chờ** (verify 01-100, giả lập `sqmu.b` có hook `ArrayDeque.size`/`peekLast`, `v0105/settle/t100s.py`): khi gap > 180 và hàng `ArrayDeque` còn đúng một phần tử chưa tới, phần tử đó đặt `e = max(e, t − X)` với t là thời điểm gốc của cập nhật mới, X = 40 nếu trạng thái **của phần tử chờ** ∈ {0, 2, 4, 7} (mặt nạ 0x95), không thì 120; không phụ thuộc trạng thái cập nhật mới (giả lập: chờ trạng thái 1, mới 0 hay 1, gap 300 → 1180; chờ 0/2/4/7 → 1260). Unity: `PlayerTrack.Push`, `PlayerTrack.Queued` (phần tử chưa tới so với lần lấy mẫu cuối), `QueueLead`, hằng `PlayerTrackSpec.Retime.QueueLead*`.
- **Lấy mẫu theo tick, làm mượt khi vẽ** (checklist 01 #104): `sqir.K` (0xf18388) ghi vị trí cũ của mọi `sqlp` đầu tick (`sqlp.a(J)` 0x123483c), `sqlp.a(sqt)` (0x1261110) lấy mẫu `sqmu` một lần mỗi tick bằng giờ hệ thống, vòng vẽ cộng `sqsp.a(cũ, mới, α, 96)` (0x1005480 / 0x1005678). Unity: `MapPlayerLayer.Update` đếm tick (tối đa 2 mỗi khung), `PlayerView.Tick` lấy mẫu, `PlayerView.Draw` vẽ ở `mới + rint((1 − α)(cũ − mới))`, bước > 96 vẽ ngay; độ lệch x tính từ góc trái hộp làm tròn (`PlayerView.SmoothedX`: chân − 12,5, verify 01-104) vì binary ghi `m.a` nguyên, còn y dùng chân (đỉnh + 48 nguyên); vị trí tick (`Feet`) dùng cho đổi mục tiêu và thú cưng.
- **Thang** (checklist 01 #101): trạng thái 2 và 8 dùng `sqcq` động tác 1 = {1,2,3,1,2,3} (`MotionSpec.LadderClimb`). Có lặp bảng này hay giữ bước cuối thì chưa đọc (cờ lặp của bảng `sqcq`); Unity giữ bước cuối như trước.

## Unity

- `MapPlayerLayer`, `PlayerView`, `PetView`: [MapPlayers.cs](../../games/Assets/Games/Runtime/UI/Screens/World/MapPlayers.cs).
  - Người chơi khác nằm dưới nhân vật của mình, trên lớp quái.
  - Mỗi người là một `CharacterRig` với neo bản đồ, nhãn không phải của mình, hiệu ứng vũ khí theo cài đặt, cánh, hào quang và thú cưng.
- `IWorldDataSource.Players(MapData)` trả `IPlayerFeed`. `Poll(now, vào, đi, ra)` dùng các kiểu `MapPlayer` và `PlayerMove` (Core/Players).
- <a id="người-trong-trận"></a>**Người trong trận** (game gốc ẩn họ, `game-server/docs/rules/multiplayer.md`): `RemotePlayerFeed` báo họ rời
  (danh sách `PlayerRoster` bỏ họ nên không chọn, không chạm được) và báo vào lại khi hết trận. Nguồn biết ai chỉ đang trong trận
  (`IPlayerAway.Away`) thì `MapPlayerLayer` không huỷ hình: `PlayerView.Hide` ẩn hình và thú cưng (không tick, không vẽ), giữ trong
  `Hidden`; hết trận `PlayerView.Return` hiện lại đúng hình đó ở chỗ, dáng server báo (đồ, tên, thẻ đổi thì mặc lại, thú đổi thì dựng thú
  mới). Người đang ẩn mà rời khu, hay bản đồ đổi, thì huỷ ở lần `Update` kế; bóng chat trên đầu họ bỏ lúc ẩn. Nguồn không có
  `IPlayerAway` (người giả của Dev) thì rời là huỷ như cũ. Test `MapPlayersTests`.

<a id="người-chơi-giả-trong-dev"></a>

### Người chơi giả trong Dev

- `Games.Dev.MockPlayers` (bảng `MockPlayersSpec`) sinh 3 người ở hai bên chỗ xuất hiện, đặt trên mặt đất của lưới.
- Tên giả: NguoiChoiA (Cánh Tiên, Slime, vũ khí +12 Lôi), NguoiChoiB (Cánh Quỷ, +5 Hỏa, chạy qua lại, gửi một cập nhật mỗi 100 ms như `s2c/1262`), NguoiChoiC (hào quang kiểu 4, Chồn nhỏ, +16 Thủy). Thú của họ và của nhân vật mình đi cùng một đường: `PetView` + `Pet` (Core/Pet), chạy theo tick ở `MapPlayerLayer`.
- Nhân vật mình ở Play mode có thú Chồn nhỏ (`MockPlayersSpec.HeroPet` = 9300, đặt trong `MockWorld`); mock UI tắt nó (`MockWorld.HeroPet` = 0) trừ khi cảnh có `pet=`.
- Mock UI tắt người giả, trừ khi cảnh có `players=N`.
- Cảnh mock:
  - `world:M1+cx=0+cy=604+x=400+y=672+gender=0+players=3`;
  - cánh, hào quang và thú của mình qua `wing=`, `aura=`, `pet=`;
  - thú đi theo: `petticks=N+petdir=1` (nhân vật chạy N tick 40 ms, thú chạy cùng), `petdir=-1` chạy sang trái (thú lật), `petmode=3` chạy tới khi thú vào emote (2 variant); `petjump=F` nhân vật nhảy tại chỗ rồi chụp sau F khung 1/60 s (dãy khung để xem thú nhảy có mượt không);
  - đang chạy `run=1`;
  - cửa sổ Bản thân `self=1`;
  - chém `attack:4:<cảnh>`.

## Bóng chat trên bản đồ

Đọc trong 1.1.2 (checklist [08](checklist/08-end-drops-npc-pet.md) #26–#34), giả lập `knd3.py` (bản sửa `fix07/knd3b.py` giả thêm
`sqd.setColor` để chạy tới lệnh vẽ chữ). [Đo code + giả lập]

| Phần | Code | Địa chỉ |
|---|---|---|
| Lớp | mỗi `sqlp` có `v` = `sqkq`, giữ `sqkn(0, 0, 200, 20)` (`sqkn extends sqch`); bóng trận là `sqch` gốc, ảnh khác (chưa làm, đi cùng khu 03) | `sqkq` jadx, `sqkn.a_8` 0x1087390 |
| Ảnh | NinePatch `bubble_chat` / `bubble_chat_me` / `bubble_chat_clan` (bảng ảnh 64 × 28; tệp trong `unclassified/` là bản ×2), lề 10; đuôi `bubble_chat_tail` / `_me_tail` / `_clan_tail` (20 × 12) theo `sqkn.h` | clinit `sqkn` 0x108a3a4, `com.mh.d.sqa.b3` 0x1bb5830 |
| Cỡ | rộng `e` = 200; xuống dòng ở `e − 16` = 184; cao = số dòng × `sqey.I.b()` + 12 (`sqey.I.b()` = 20, Frida) | `sqkn.a7` 0x1085998 |
| Chỗ | khung `(x − C/2, y − D + k, C, D)` với `(x, y)` điểm neo đáy-giữa; đuôi vẽ sau khung bằng `sql.a(Texture, x, y + k − 1, 0)`, neo 0 = **góc trên-trái** ([đuôi](#đuôi-bóng-chat)); chữ cũng `+ k`. `k = 1` chỉ khi `sqkn.c == 1` **và** `sqkn.g == 1`; người chơi khác có `c = 1` (`sqlp.u`) nhưng `g` luôn 0, vì `sqch.a(I)` 0x94ee28 chỉ ghi `g` khi `i ≤ 0` (giả lập `captures/evidence-fix789c/b10/sqch_a.out`: a(1), a(2), a(5) không ghi). Vậy **không ai bị hạ 1**. Neo `(x, y)` = đỉnh khung nhân vật (chân − 71, [neo](character-sprites.md#neo-trên-bản-đồ)), x = mép trái khung + 42 | `sqkn.a_8` 0x1087390; chuỗi thật `sqir.a(sqcc)` → `sqlp.a(String)` → `sqkq(1)` → `sqch.a(1)` → `sqkn.a_`: khung 268, đuôi 299 cho mình và người khác (`captures/evidence-fix789c/b10/chain.out`). Bản sửa vòng 2 ép `g = 1` (đầu vào tự đặt) nên ra 269. Unity: gốc bóng không dời theo loại bóng |
| Chữ | `sqey.I` (regular16), `Color.BLACK`, `sqd.a(sql, chữ, 184, trái + 8, đỉnh + 6, 1)` (rộng, x, y, căn giữa), rồi `WHITE` | 0x1088cdc, 0x1089e74, 0x108a2d8 |
| Thời gian | `sqkq` gọi `kn.a(chữ, d, 65)`: 65 tick (2,6 s), mỗi tick `a −= 1`, về 0 thì mất ngay, không mờ | `sqkq.a3` 0x1094c30, tick 0x1085020 |
| Hàng đợi | `sqkq.a(chữ)` thêm vào danh sách tối đa 5 câu (đầy thì bỏ câu đầu); câu kế hiện khi bóng trống | `sqkq.a1` 0x1092290, `a3` 0x109329c |
| Biến thể | mình (`sqlp.u`) 1 = `_me`; người khác 0; người khác cùng sứ quân (`sqcc.f.ag` và `p.ag` cùng mã dương) 2 = `_clan` | `sqlp.a38` 0x126cf6c, `sqlp.a_12` 0x123a410…0x123b8d0 |

Unity (bước 4, 01/12): `Core/Chat/ChatBubble.cs` (hàng đợi, 65 tick, `Wrap`, `Frame`, `Tail`, `TextBox`, `Variant`), hằng
`Core/Chat/ChatBubbleSpec.cs`; `Runtime/UI/Screens/World/ChatBubbleView.cs` (khung NinePatch 2 điểm ảnh tệp = 1 đơn vị, đuôi, mỗi dòng
một `Text` căn giữa); `MapView.Say(người, chữ)` (−1 = mình), tick theo bản đồ. Offline: gửi ở kênh Lân cận (`WorldHud.ChatSent`)
hiện bóng của mình, người chơi giả nói qua `IMapEventSource.Chat`. Kịch bản mock: `fix07:chat:M1+x=400+y=600+players=3+tag=0`
(`+clan=1` cho người nói cùng sứ quân).

<a id="bóng-chat-online"></a>**Online** (03/12). Đường của game gốc 1.1.2, đọc bằng giả lập (`scratchpad/bubble-rea/` b113, c143, d52,
run3, sqir_a; bộ chia gói `captures/evidence-ping-0212/sqpv_dispatch_emu.py 1174 1205`):

| Bước | Code | Địa chỉ |
|---|---|---|
| Đọc gói | `s2c/1174` → `sqpv.c` đọc `i32 id` + chuỗi → `com.f.sqa.b(int,String)` dựng `com.f.sqaf(sqa, id, chữ)` chạy trên luồng game | 0x1804f88, 0x2527e74 |
| Chặn | `sqaf.run`: id ≠ mình (`sqin.f.e`) thì hỏi `com.mh.d.sqb.b(id)`; bị chặn thì dừng: không dòng chat, không bóng | 0x24a2d1c |
| Dòng chat | `sqa.c` → `sqa.d(int,String)` dựng `sqh(1, id, tên, chữ, của mình, "")`, kênh 1 (Lân cận) | 0x25383e8, 0x24e00d4 |
| Chỉ ở bản đồ | lấy màn hiện tại `sqa.e(sqa).f_()`, chỉ đi tiếp khi `sqlf.a == 1`; rồi `sqa.f(sqa)` → `sqlf.m.p` (là `sqir`) | `sqlf.f_` 0x783440, 0x253892c, 0x2538bf8 |
| Bóng | `sqir.a(int,String)`: id == `sqin.f.e` thì `sqir.e` (nhân vật mình), không thì `sqjl.b(id)` (người khác), rồi `sqlp.a(String)` → hàng đợi bóng ở trên | 0xf9d0c0 |

Chỉ kênh Lân cận ra bóng: người dùng chốt 03/12 (REA kênh Thế giới chưa xong: `s2c/1205` đi `sqpv.ao` → `com.d.sqk.a(int,String,String,Z)`
→ `com.d.sqaj.run`, giả lập dừng ở NPE; tin riêng `s2c/1199` và tin hệ thống chưa đọc).

Unity: server gửi `Chat` (S2C 55, `u8 kênh, u64 mã người gửi, str tên, str chữ`) cho cả khu kể cả người gửi.
`WorldScreen.OnChat` → `MapView.SayFromServer(view, RemotePlayers, tên mình, tin)` → `MapView.ChatSpeaker`: kênh khác `ChatMessage.Map` hay
mã 0 → không bóng; mã có trong `RemotePlayers.Players` → bóng người đó (`(int)Id`, như `RemotePlayerFeed`); không có mà tên trùng tên
mình → `HeroSpeaker` (client không biết mã của mình; gói Players không có chính mình, server chặn trùng tên). Tin tới lúc màn chưa ở bản
đồ (`TakeBacklog`) chỉ vào HUD, không bóng (như `f_() == 1`). Online: bấm gửi không bật bóng (bóng của mình đúng một lần, lúc server
gửi lại chữ đã làm sạch) và người giả không nói (`PollChat` tắt khi có `RemotePlayers`). Remake chưa có danh sách chặn chat (server
[chat.md](../../game-server/docs/rules/chat.md) ghi "Còn"), nên chưa có luật bỏ bóng của người bị chặn; khi thêm thì bỏ cả dòng chat lẫn
bóng như `sqaf.run`. Test: `ChatBubbleOnlineTests`, ca live trong `NetPlayersTests.Two_players_see_each_other_chat_and_switch_zone`.

<a id="đuôi-bóng-chat"></a>**Đuôi** (sửa vòng 4, 02/12): `sqkn.a_` 0x1087390 tới 0x1089768 làm `sub w8, w28, 1` (y − 1), ghi x (`w21`), neo 0
(`str wzr`) và y − 1 làm đối số của `sql.a(Texture, III)`. Chạy lại chuỗi thật (`captures/evidence-fix789-r5/bubble/chain.py`, `chain.out`): neo
(500, 300) cho khung `(400, 268, 200, 32)` và đuôi `sql.a(Texture, 500, 299, 0)`, cả mình (`u` = 0) và người khác (`u` = 1). Chạy
`sql.a(Texture, III)` 0x2580be0 (`bubble/tail.py`, `tail.out`): neo 0 → `Batch.draw(t, 500, −(299 + 12))`, tức góc trên-trái ở (500, 299);
neo 17 mới trừ nửa rộng (490). Trước vòng 4 remake đặt đuôi ở (x − 10, y − 3). Unity: `ChatBubble.Tail(x, y)` = `(x, y − TailRaise)`,
`ChatBubbleSpec.TailRaise` = 1; `ChatBubbleView` ghim góc trên-trái đuôi ở đó. Neo y của bóng (chân − 71) không đổi.

**Điểm neo** (08 #35, sửa sau xác minh 07/08/09): giả lập `sqlp.a_(sql, II)` 0x1237ff4 (`captures/evidence-fix789/08-35-chat-anchor-native.out`)
cho cùng một `(x, y)` = góc trên-trái khung hình đi vào thân `sqlp.b(sql, x, y)` (0x123a0dc) và bóng `v.a(sql, x + sqci.C/2, y)` (0x123bf58);
`sqkq.a` 0x1092dcc chuyển nguyên. Neo = **giữa khung, đỉnh khung**, không nâng qua dòng tên hay hàng sứ quân. Unity:
`ChatBubbleView.AnchorAbove(rig)` = `rig.FrameTopAbove`, x = `FrameCenterX`.

## Hiệu ứng bản đồ

| Hiệu ứng | Có trong 1.1.2? | Đọc được |
|---|---|---|
| Lên cấp trên nhân vật | Không tìm thấy hình | Chuỗi `ui_level_up` là âm thanh, chỉ do `com.mh.sqkc.b()` phát (`sqkc.a` = `ui_item_use`). Chuỗi `LEVEL_UP` thuộc bảng sự kiện thưởng `com.g.g.sqa`. `player_level_up` là sự kiện làm thú cưng chơi emote "love" (`z.sqy`). Không có lớp hay `.fx` nào khác nhắc tới lên cấp trên bản đồ. Chưa dựng. |
| Vào/ra cổng | Chưa đọc | Vòng xoáy cổng 9206 đã có ([Cổng](map-entities.md)). Hiệu ứng lúc dịch chuyển chưa tìm. Chưa dựng. |
| Đồ rơi trên đất | Có | Hòm là `com.mh.sqhf` (`itemchest`), dựng ở `sqir.a71`/`a73` từ `s2c/1182`/`1184` (checklist 08 #9–#16; `sqck` là hòm thử của nhà phát triển). Đã dựng: [Đồ rơi trên bản đồ](map-entities.md#đồ-rơi-trên-bản-đồ). |
| Nhặt đồ | Có | `c2s/1188` → `s2c/1183`: hòm biến mất ngay, không bay, không âm. Đã dựng: [Đồ rơi trên bản đồ](map-entities.md#đồ-rơi-trên-bản-đồ). |

<a id="còn-mở"></a>

## Còn mở

- **Hàm đọc `s2c/1212`** (đã đọc 02/12): `sqpv.as` → `sqpv.a(int, sqm)` → `sqir.a(IBIBI)` → `sqiw.run` → `sqlp.h(mãThú)`. Ghi chú cũ "không gọi `sqlp.h(int)`" sai: lời gọi đi qua JNI. Không ghi `sqcc.au` (thú trong trận vẫn từ gói chuẩn bị trận). Xem [Thú cưng trên bản đồ](character-sprites.md#thú-cưng-trên-bản-đồ).
- **Thú cưng:** [Còn mở (thú cưng)](character-sprites.md#thú-cưng-còn-mở).
- **Cờ lặp** của bảng thang `sqcq` cho người khác (xem [Chỉnh thời điểm](#chỉnh-thời-điểm), mục Thang).
- **Hòm đồ rơi:** chạm đất và trôi ngang (`sqhg`), cỡ vẽ thật của `itemchest`: xem [Đồ rơi trên bản đồ](map-entities.md#đồ-rơi-trên-bản-đồ).
- **Hiệu ứng vào/ra cổng.**
- **Lớp vẽ:** người chơi khác nằm trên hay dưới quái. Unity: trên.
