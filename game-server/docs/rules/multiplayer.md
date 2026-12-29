# Nhiều người chơi

Mọi chỗ ghi "cùng bản đồ" dưới đây là cùng bản đồ **và cùng khu** ([Khu](zones.md)).

Thay mục "Nhiều người chơi" của README cũ (trừ phần luật chat, nay ở [chat.md](chat.md)), cùng các dòng "nhân vật vào game ở kết nối khác" và "client không đọc kịp" của "Server đóng kết nối khi". Code ở `crates/server/src/presence/` (ai đang trong game, gửi chéo giữa các kết nối), `crates/server/src/router.rs` (vòng chính của kết nối), `crates/server/src/session.rs` (`leave_game`).

Mẫu nội dung là game gốc ([09-players-chat](../../../docs/app/events/09-players-chat.md)): danh sách người trong khu lúc vào (`s2c/1263`), vào/ra (`1167`/`1170`), vị trí (`1262`, mỗi 100 ms), cấp (`1253`), chat. Giao thức là của project (gói 50–57, README, bảng giao thức).

## Danh sách người chơi

`Shared::presence` giữ mỗi nhân vật đang trong game trong một `Mutex` chung cho cả server: bản đồ, khu, chỗ đứng, tên, cấp, hệ, ngoại hình, đang trong trận hay không, trạng thái di chuyển, hướng, thú cưng và đồ đang mặc.

Mỗi kết nối giữ một `Session` có hai kênh: kênh gói của người khác (`mpsc`, tối đa `QUEUE` = 256 gói) và kênh lệnh đẩy ra (`oneshot`). Vòng chính của kết nối (`router::run`) chờ cả gói từ client, hai kênh này, đồng hồ lượt và phiên boss, và là nơi duy nhất ghi ra socket, nên gói không chen nhau. Gói của người khác được ghi trước khi xử lý gói mới của client (`select!` có `biased`).

| Việc | Ai nhận gì |
|---|---|
| Vào game, qua cổng tới | mình: Players (những người đang ở đó, tối đa `PLAYERS_PER_PACKET` = 400 người một gói, còn lại bằng PlayerEnter); người ở bản đồ đó: PlayerEnter |
| Qua cổng đi, thoát, mất kết nối, bị đẩy ra | người ở bản đồ cũ: PlayerLeave |
| Đi (Move được nhận) | người cùng bản đồ: PlayerMove kèm trạng thái, hướng (xem dưới). Move bị từ chối thì không gửi |
| Vào trận, hết trận, lên cấp | người cùng bản đồ: PlayerUpdate. Người đang trong trận vẫn hiện trên bản đồ (game gốc thì ẩn đi) |
| Mặc, cởi đồ hay thú cưng, cường hoá vũ khí | người cùng bản đồ: PlayerLook ([dưới](#đồ-người-khác-thấy)) |
| Máu hay máu tối đa đổi (hết trận, uống bình, hồi sinh, lên cấp, đổi đồ, cộng điểm…) | người cùng bản đồ: PlayerHp ([dưới](#máu-người-khác-thấy)) |

Vị trí người khác thấy là vị trí server đã kiểm (như Position), không phải vị trí client khai.

**Bản đồ cũ.** Mỗi lần nhân vật hiện lên một bản đồ (vào game, qua cổng) thì `epoch` của nó tăng. Gói theo bản đồ mang `epoch` của người nhận lúc gửi; kết nối bỏ các gói có `epoch` cũ còn nằm trong kênh, để người ở bản đồ cũ không hiện lên bản đồ mới. Gói không theo bản đồ (chat thế giới, tin của server, boss, thư) không mang `epoch` và luôn tới.

<a id="đồ-người-khác-thấy"></a>

## Đồ người khác thấy

Game gốc gửi đồ trong bản ghi người chơi `s2c/1167` (6 i32 `graphic` nón, áo, vũ khí, ô 3 bỏ, cánh, loại hào quang; rồi cấp cường
hoá và hệ của **vũ khí**, Ẩn Nón), đổi đồ bằng `s2c/1166`, thú cưng riêng bằng `s2c/1212`
([09-players-chat](../../../docs/app/events/09-players-chat.md#s2c-1166)). Project gộp cả vào một khối đồ (`items::Look`): cuối mỗi
khối người chơi (Players, PlayerEnter) và trong PlayerLook. Mọi thao tác đổi đồ đi qua `session::act`, nên sau mỗi thao tác server
tính lại `items::look_of` từ đồ đang mặc và Ẩn Nón; khác bản đã báo thì gửi PlayerLook (`presence::update`). PlayerUpdate chỉ còn cấp và trận.

| Trường | Nguồn ở server |
|---|---|
| thú cưng | `equip.pet` của món ô thú (`items::worn_pet`) |
| nón, áo, vũ khí | `equip.graphic` của món đang mặc (bằng `graphic` trong `data/items.json`, test `items_are_the_original_games`); món mẫu, món không có trong dữ liệu: 0 |
| cánh | `equip.graphic` của món ô cánh ([items.md](items.md#cánh)) |
| hào quang | `items::aura`: món thứ 4 cao nhất đạt +8, +12, +14, +16 ([items.md](items.md#hào-quang)) |
| cường hoá, hệ vũ khí | `plus`, `element` của vũ khí đang cầm; không cầm thì 0 và −1 (game gốc gửi 255) |
| Ẩn Nón | `characters.hide_hat`, đổi bằng HideHat ([items.md](items.md#ẩn-nón)) |
| danh hiệu | `characters.title` khi `title_until` còn hạn (`titles::active`), đổi khi dùng thẻ danh hiệu ([arena.md](arena.md#danh-hiệu)); giao thức 13 |
| cải trang | `equip.graphic` của món ô cải trang (8), gửi thay mã tấm áo trong trường áo (tấm 140000–149999 là cải trang, [items.md](items.md#cải-trang)); gói không đổi byte |

Ô 3 của game gốc (−1 hay 0, mọi bộ đọc bỏ qua) không gửi. Game gốc chỉ có cấp cường hoá và hệ khi cờ tính năng bit 3 của `s2c/1259`
bật; project luôn gửi. **Trận với người chơi** (chưa có) cần cùng các trường này trong bản ghi đối thủ (`sqpv.e` của game gốc đọc
`al`…`ap`, `aq`/`ar` và thú `au`).

<a id="máu-người-khác-thấy"></a>

## Máu người khác thấy

Chọn một người chơi khác trên bản đồ, game gốc hiện thẻ mục tiêu `tên + " lv" + cấp + ": " + máu/máu tối đa` và thanh máu ở ô
chọn góc trên trái; máu và máu tối đa là `sqcc.t`, `sqcc.s` của bản ghi người chơi `s2c/1167` (byte 37 và 41,
[06-map-mobs](../../../docs/app/events/06-map-mobs.md)). Project gửi hai số `u32` ngay sau `u8 hướng` của khối người chơi
(Players, PlayerEnter, và người trong DuelStart, WatchStart, ArenaMatchFound), và gói PlayerHp khi số đổi. Giao thức 16.

| Trường | Nguồn ở server |
|---|---|
| máu tối đa | `stats::of(cat, p).max_hp`: sau đồ, chỉ số, đúng số của CharacterInfo của chính người đó (`presence::Hp::of`) |
| máu | `characters.hp`, không vượt máu tối đa (như PlayerInfo của "Xem thông tin") |

- Vào game, qua cổng tới: tính từ nhân vật vừa đọc (`handlers::auth`, `world::arrive`). Đổi khu: giữ số đã báo.
- Mọi thao tác đi qua `session::act` (hết trận thắng, thua, bỏ chạy; uống bình ngoài trận; hồi sinh; lên cấp; mặc, cởi đồ; cộng
  điểm; bảng `[gear]` đổi…): sau thao tác server tính lại `Hp::of`; khác số đã báo của phiên thì cả khu nhận PlayerHp
  (`presence::update`), không thì không gửi gì. Không có nhịp gửi theo giờ.
- Trong trận, máu đổi theo từng lượt nằm trong trận (`Battle`), không ghi vào nhân vật, nên người khác không nhận PlayerHp giữa
  trận; hết trận mới báo. Client ẩn người đang trong trận như game gốc.
- Người tới sau đọc số mới nhất trong Players (bản ghi đang hiện được sửa cùng lúc gửi PlayerHp).

## Nhịp PlayerMove

Mỗi người tối đa một PlayerMove mỗi `MOVE_EVERY` = 100 ms; các bước ở giữa gộp lại, vị trí và tư thế cuối luôn được gửi (cả khi chỉ đổi tư thế tại chỗ, như chạm đất rồi đứng). Đã đi trong lúc chờ thì vòng chính thức dậy đúng lúc phát (`presence::due`, `flush`); đứng yên thì không phát lại.

Game gốc: client gửi `c2s/1169` khoảng 100–145 ms một gói khi chạy, nhảy, rơi [Đo] ([06-map-mobs](../../../docs/app/events/06-map-mobs.md#toạ-độ-và-di-chuyển)); server gửi `s2c/1262` mỗi 100 ms, chỉ gồm những người vừa đổi vị trí [Đo] ([09-players-chat](../../../docs/app/events/09-players-chat.md#vị-trí-người-chơi-s2c1262)).

## Mỗi nhân vật một kết nối

EnterGame với nhân vật đang trong game ở kết nối khác (`Presence::claim`):

1. Kết nối cũ nhận Kicked "Nhân vật đã vào game ở nơi khác" (`KICK_OTHER`) rồi bị đóng.
2. Kết nối mới **chờ** kết nối cũ rời game xong: đang trong trận thì tính bỏ chạy, thả quái; lưu HP, vị trí; rồi bỏ `Session` (`leave_game`). Chỉ sau đó kết nối mới mới đọc nhân vật, nên vị trí và HP luôn là của kết nối cũ lúc bị đẩy ra.
3. Kết nối cũ không rời được trong `KICK_WAIT` = 15 giây (hiếm: kết nối cũ không đọc thì ghi một gói quá 10 giây là bị đóng) thì kết nối mới nhận Error "Nhân vật đang thoát ở nơi khác, hãy thử lại" (`BUSY`).

Người cùng bản đồ thấy PlayerLeave rồi PlayerEnter cùng mã nhân vật.

Mỗi lần vào game là một phiên (`token`); mục trong danh sách chỉ bị bỏ bởi đúng phiên đã tạo nó. Mục của một phiên đã chết mà không dọn được (task bị huỷ giữa chừng) thì `claim` dọn luôn.

**Thứ tự rời game** (`leave_game`): bỏ chạy nếu đang trong trận, lưu vị trí nếu đã đi mà chưa lưu, rồi mới bỏ `Session`. Bỏ `Session` trước khi lưu thì kết nối mới có thể đọc nhân vật cũ.

## Client không đọc kịp

Server đang dừng (README.md, mục "Dừng server"): vòng chính của mọi kết nối, kể cả chưa vào game, thấy công tắc dừng (`Shared::shutdown`), dừng phiên không gửi gói nào (lịch sử đăng nhập ghi câu `ProtocolError::Maintenance`), rời game như các lần bị đẩy ra khác (`leave_game`) rồi mới đóng socket: client coi là đứt mạng và tự nối lại.

Kênh 256 gói đầy thì kết nối đó bị đẩy ra ("Kết nối quá chậm, server đã ngắt", `KICK_SLOW`); ghi một gói quá 10 giây (`WRITE_TIMEOUT`) thì đóng. Một client chậm không làm chậm người khác: gửi chéo dùng `try_send`, không bao giờ chờ dưới khoá.

## Chat tới ai

Luật làm sạch, độ dài, tần suất ở [chat.md](chat.md). Đường đi:

- Kênh bản đồ tới người cùng bản đồ (có `epoch`); kênh thế giới tới mọi người đang hiện trên một bản đồ nào đó. Người gửi cũng nhận lại tin của mình (client hiện đúng chữ server đã làm sạch, như game gốc hiện chữ server trả).
- Kênh lạ là sai giao thức: đóng kết nối. Tin trống, dài quá, gửi quá nhanh: chỉ Notice.
- **Tin của server** (kênh 2, mã người gửi 0): `Presence::announce`, làm sạch như chat nhưng dài quá thì cắt chứ không bỏ. Khi chạy `cargo run`, gõ một dòng vào terminal của server là gửi tới mọi người đang trong game; chạy nền thì server bỏ qua `SIGTTIN` và thôi đọc stdin.

## Khiêu chiến giữa hai kết nối

Lời mời và trận Khiêu chiến ([arena.md](arena.md#server-làm-thế-nào)) không có task riêng: lời mời của cả server ở `Shared::duels`
(một khoá, không `.await` dưới khoá), trận là `Arc<Duel>` có khoá riêng mà cả hai kết nối cùng giữ. Mọi gói của trận đi qua
`presence.send_to` tới cả hai, nên người chơi ở kết nối nào cũng nhận theo cùng một thứ tự với cùng `seq`.

- Tìm người được mời theo tên: `Presence::find_by_name` (người đang trong game); cấp, bản đồ, khu, đang đánh lấy từ `PlayerInfo`.
- Người được mời gắn trận vào kết nối của mình lúc đồng ý; người mời gắn ở đầu vòng của `router` (`arena::adopt`) sau khi gói
  DuelStart đánh thức kết nối của họ. Trong lúc chờ đó tên người mời đã nằm trong `fighting`, nên không ai mời được họ.
- Trong trận cả hai có cờ trong trận (`PlayerUpdate`), như trận quái.
- Rời game, bị đẩy ra giữa trận: `leave_game` gọi `arena::abandon` (tính đầu hàng) sau `fight::abandon`.

## Khoá

- `Presence` là một khoá chung; dưới khoá không có `.await` và không chờ kênh nào.
- Khoá của boss thế giới có thể giữ khi đẩy gói vào kênh của `presence` (để các lần phát máu đúng thứ tự), không giữ qua `.await`. `presence` không bao giờ lấy khoá của boss, nên không có vòng khoá.
- Tìm người theo khu hiện là duyệt cả danh sách dưới khoá chung: đủ cho vài trăm người.
