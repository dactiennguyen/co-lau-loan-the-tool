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
| Đổi đồ | `s2c/1166` | 6 số `trangBị` |
| Hiệu ứng | `s2c/1212` | 9300…9302: đúng dải mã thú cưng, nhưng client 1.1.2 không dùng cho thú trên bản đồ ([Thú cưng trên bản đồ](character-sprites.md#thú-cưng-trên-bản-đồ)) |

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
- **Hiệu ứng vũ khí** của người khác chỉ bật khi cài đặt `sqlr.l()` bật (`af.sqi.a(sqcc)`, [Hiệu ứng vũ khí](character-sprites.md#hiệu-ứng-vũ-khí)). Unity nối vào `HudPrefs.OtherWeaponFx` (khoá `weapon_fx_others`).

<a id="nội-suy-vị-trí"></a>

## Nội suy vị trí

`sqlp.ar` là `com.mh.sqmu`. Mỗi cập nhật vị trí là một `sqkj(x, y, trạng thái, cờ[5], thời điểm, …)`.

- `sqmu.a(sqkj)` (0x13b3384) chỉ đưa cập nhật vào hàng đợi `ConcurrentLinkedQueue`.
- Mỗi khung hình, `sqmu.a(long now, x, y, w, h)` (0x13b52b0) chuyển hàng đợi sang `ArrayDeque`. Lúc chuyển, `sqmu.b(sqkj)` (0x13bd714) chỉnh lại thời điểm của từng cập nhật, có dùng `Math.max(−60, …)`. Rồi nó trả `sqmv{sqkj mới, đang đi, x, y, tới nơi}`.
- Chạy hàm này với 6 cập nhật cách nhau 100 ms, x tăng 12 mỗi lần: [Đo code]
  - Cập nhật có thời điểm t chỉ bắt đầu chạy lúc t + 200 ms. `sqmu.r` = 200 là hằng `sqmu.a` = 200 trong jadx.
  - Giữa hai cập nhật, x, y đi **thẳng đều**: 300 → 304 → 308 → 312 qua các bước 40 ms.
  - Trạng thái và hướng đổi khi tới cập nhật mới.
- Unity: `PlayerTrack` (Core/World) giữ các cập nhật, vẽ ở `now − 200 ms`, nội suy thẳng x, y, lấy trạng thái và hướng của cập nhật trước (`PlayerTrackSpec.DelayMs`). Test: `MapPlayersTests`.
- **Còn mở:** cách `sqmu.b` chỉnh thời điểm (hằng 120, 60, 16, 40 trong jadx `sqmu`). Mô phỏng: thời điểm đến 1000, 1100, …, 1500 thành 1000, 1118, 1235, 1350, 1464, 1504. Unity dùng thẳng thời điểm của gói.

## Unity

- `MapPlayerLayer`, `PlayerView`, `PetView`: [MapPlayers.cs](../../games/Assets/Games/Runtime/UI/Screens/World/MapPlayers.cs).
  - Người chơi khác nằm dưới nhân vật của mình, trên lớp quái.
  - Mỗi người là một `CharacterRig` với neo bản đồ, nhãn không phải của mình, hiệu ứng vũ khí theo cài đặt, cánh, hào quang và thú cưng.
- `IWorldDataSource.Players(MapData)` trả `IPlayerFeed`. `Poll(now, vào, đi, ra)` dùng các kiểu `MapPlayer` và `PlayerMove` (Core/World).

<a id="người-chơi-giả-trong-dev"></a>

### Người chơi giả trong Dev

- `Games.Dev.MockPlayers` (bảng `MockPlayersSpec`) sinh 3 người ở hai bên chỗ xuất hiện, đặt trên mặt đất của lưới.
- Tên giả: NguoiChoiA (Cánh Tiên, Slime), NguoiChoiB (Cánh Quỷ, chạy qua lại, gửi một cập nhật mỗi 100 ms như `s2c/1262`), NguoiChoiC (hào quang kiểu 4, Chồn nhỏ). Thú của họ và của nhân vật mình đi cùng một đường: `PetView` + `Pet` (Core/World), chạy theo tick ở `MapPlayerLayer`.
- Nhân vật mình ở Play mode có thú Chồn nhỏ (`MockPlayersSpec.HeroPet` = 9300, đặt trong `MockWorld`); mock UI tắt nó (`MockWorld.HeroPet` = 0) trừ khi cảnh có `pet=`.
- Mock UI tắt người giả, trừ khi cảnh có `players=N`.
- Cảnh mock:
  - `world:M1+cx=0+cy=604+x=400+y=672+gender=0+players=3`;
  - cánh, hào quang và thú của mình qua `wing=`, `aura=`, `pet=`;
  - thú đi theo: `petticks=N+petdir=1` (nhân vật chạy N tick 40 ms, thú chạy cùng), `petdir=-1` chạy sang trái (thú lật), `petmode=3` chạy tới khi thú vào emote (2 variant); `petjump=F` nhân vật nhảy tại chỗ rồi chụp sau F khung 1/60 s (dãy khung để xem thú nhảy có mượt không);
  - đang chạy `run=1`;
  - cửa sổ Bản thân `self=1`;
  - chém `attack:4:<cảnh>`.

## Hiệu ứng bản đồ

| Hiệu ứng | Có trong 1.1.2? | Đọc được |
|---|---|---|
| Lên cấp trên nhân vật | Không tìm thấy hình | Chuỗi `ui_level_up` là âm thanh, chỉ do `com.mh.sqkc.b()` phát (`sqkc.a` = `ui_item_use`). Chuỗi `LEVEL_UP` thuộc bảng sự kiện thưởng `com.g.g.sqa`. `player_level_up` là sự kiện làm thú cưng chơi emote "love" (`z.sqy`). Không có lớp hay `.fx` nào khác nhắc tới lên cấp trên bản đồ. Chưa dựng. |
| Vào/ra cổng | Chưa đọc | Vòng xoáy cổng 9206 đã có ([Cổng](map-entities.md)). Hiệu ứng lúc dịch chuyển chưa tìm. Chưa dựng. |
| Đồ rơi trên đất | Có | Hòm trên đất là `com.mh.sqck` (con của `sqfa`). Ảnh lấy từ `sqgp.a().d` (`sqdx[]`), nếu không có thì từ `sqgp.a().c` (ảnh chia 7 khung). Bản ghi ở `s2c/1182/1183/1184` ([13](events/13-drops-items.md)). Chưa đọc `sqgp` nạp mã nào, nên chưa dựng. |
| Nhặt đồ | Có (gói) | `c2s/1188` → `s2c/1183`. Hình lúc nhặt chưa đọc. |

<a id="còn-mở"></a>

## Còn mở

- **Hàm đọc `s2c/1212`**: vẫn chưa biết nó ghi vào đâu. Đã chắc: nó không gọi `sqlp.h(int)` (chỉ `sqlp.h()` gọi, với hằng gỡ lỗi `sqq.c`/`sqq.d` = 0) và không ghi `sqcc.au` (chỉ `sqpv.e` 0x186012c ghi, trong gói chuẩn bị trận). Xem [Thú cưng trên bản đồ](character-sprites.md#thú-cưng-trên-bản-đồ). Lần sau: tìm bộ đọc `sqpv` có dạng `i32 id; u8 kiểu; …` của `1212`.
- **Thú cưng:** [Còn mở (thú cưng)](character-sprites.md#thú-cưng-còn-mở).
- **Chỉnh thời điểm** trong `sqmu.b(sqkj)` (0x13bd714), xem [Nội suy vị trí](#nội-suy-vị-trí).
- **Hòm đồ rơi:**
  - mã ảnh trong `com.mh.sqgp` (`d`, `c`);
  - cách `sqck.a_` (draw) đặt hình;
  - hiệu ứng nhặt.
- **Hiệu ứng vào/ra cổng.**
- **Lớp vẽ:** người chơi khác nằm trên hay dưới quái. Unity: trên.
