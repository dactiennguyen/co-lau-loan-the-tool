# Giao thức: quy ước ngoài bảng gói

Bổ sung mục "Giao thức" của README (khung gói, bảng c2s/s2c, "Server đóng kết nối khi"); chỉ ghi những quy ước ở mức byte mà bảng không nói. Code ở `crates/protocol/` (`Reader`, `Writer`, khung, opcode) và `crates/server/src/packets/` (tạo gói s2c, `client` đọc lại).

## Kiểu dữ liệu

- Số nguyên big-endian, không dấu. Cờ `u8` là 0/1. Giờ là `u64` ms Unix.
- `str`: `u16 BE số byte` rồi UTF-8. `Writer::str` cắt chuỗi dài hơn 65.535 byte ở ranh giới ký tự gần nhất, không báo lỗi.
- Byte nguyên trạng (`Writer::raw`, `Reader::raw`) không có độ dài đứng trước; người đọc biết trước số byte: 64 byte bàn cờ, mỗi lớp lưới của Map là `hàng × cột` byte. Trong bàn, 255 là ô trống.
- `Reader` trả `None` với mọi lỗi (thiếu byte, chuỗi không phải UTF-8); server coi gói thiếu hay thừa byte (`Reader::done`) là sai bố cục và đóng kết nối. Gói `router` chặn trong trận (đi lại, NPC, cửa hàng, Pháp sư…) chỉ nhận Notice "Đang trong trận", không bị kiểm bố cục; gói Hòm thư, Chợ trời thì vẫn bị kiểm.

## Khung

- `read_frame` trả `Closed` khi kết nối đóng đúng chỗ giữa hai gói, `BadLength` khi N ngoài 2..=`MAX_FRAME`; cả hai đều đóng kết nối.
- `write_frame` từ chối gói lớn hơn `MAX_FRAME`. Gói có danh sách dài thì server chia: Players tối đa 400 người (phần sau bằng PlayerEnter), GroundList tối đa 100 món (phần sau bằng GroundAdd). Lưới bản đồ chừa chỗ cho phần đầu gói Map theo `game_core::layout::MAX_FRAME`, phải bằng `game_protocol::MAX_FRAME` (test `packets/map/tests.rs` kiểm).

## Chi tiết bố cục ngoài bảng

- Hello: server nhận mọi số từ `MIN_PROTOCOL_VERSION` tới `PROTOCOL_VERSION` (từ giao thức 21 cả hai đều là 21: bản ghi món có đuôi đá của [Bảo thạch](smith.md#bảo-thạch), SmithQuote việc 11–16 có lần hỏi; giao thức 20 bỏ loại tiền khoá của game gốc làm đổi byte của CharacterInfo, MailContent, CraftList, SmithFuse; client dưới số tối thiểu bị từ chối với Error "Phiên bản game đã cũ, vui lòng cập nhật bản mới") và Welcome nhắc lại đúng số client gửi; sau số giao thức client có thể gửi kèm máy (`u8 nền tảng, str tên máy, str hệ điều hành, str mã máy`, [device.md](device.md#mã-máy)) để server ghi máy vào mọi dòng lịch sử đăng nhập, đuôi sai bố cục bị từ chối như giao thức lạ; số lớn hơn `PROTOCOL_VERSION` thì Error "Phiên bản giao thức không hỗ trợ" rồi đóng (bản game mới hơn server chào lại bằng số cũ hơn mà nó còn chơi được). Gói chỉ có từ số mới (ClanWar 310, ClanWarState 310, ClanWarBoard 311, tab BXH 12, 13 của giao thức 18; Refused 254, LoginToken 330, RememberDevice 331, ForgetDevice 332 của giao thức 19, [remember.md](remember.md)) server chỉ gửi cho phiên đã chào bằng số đó (`Conn::protocol`); client cũ hơn bị từ chối việc cần gói mới bằng Notice ([Gói Tranh Bá](clan.md#gói-tranh-bá)). Đổi bố cục một gói cũ thì vẫn phải nâng cả `MIN_PROTOCOL_VERSION`.
- Khối chỉ số trong trận: "số nước còn tác dụng" của hiệu ứng gồm cả nước sắp tới, đếm nước của cả hai bên.
- BattleTurn, BattleCast: bảy số viên đã ăn theo thứ tự kiếm, tim, âm dương, đào, giọt, sao, vàng; với BattleCast gồm cả viên bị phá và viên rơi theo chuỗi.
- BattleTurn, BattleCast, BattleBlow: ô sát thương là sát thương đầy đủ của đòn, chưa chặn bằng máu còn lại (nhát kết liễu vẫn là cả đòn, như game gốc); máu thật sau đòn nằm trong khối chỉ số ([battle](battle.md#số-sát-thương-hiện)).
- Mobs: boss thế giới không ai giữ riêng, trạng thái 0 khi đang mở, 2 khi chưa xuất hiện, đã chết hay đã tẩu thoát.
- Move: trên bản đồ có lưới, client đứng ở đáy gửi y = cao bản đồ; server nhận và đổi thành cao − 1 (toạ độ hợp lệ là 0..cao).
- Titles: `giờ máy chủ` là đồng hồ của server lúc dựng gói. Client tính hạn còn lại = hạn − (giờ máy chủ + thời gian đã trôi trên máy từ lúc nhận gói), không so hạn với đồng hồ của máy; dòng quá hạn không có trong gói ([Sổ danh hiệu](arena.md#gói-sổ-danh-hiệu)).
- Effects: phần trăm như `"ef7"` (tỉ lệ 200000) trong đuôi `s2c/9` của game gốc; giờ trôi cả lúc offline. Hết giờ giữa phiên thì server gửi lại Effects rỗng ([items](items.md#hết-giờ-giữa-phiên)).

## Từ chối một yêu cầu

Một gói của client không được làm thì server gửi Notice mang lời từ chối. Notice cũng là gói của nhiều việc khác (thư thưởng boss, Hiệu triệu của sứ quân, báo toàn server), nên client không thể biết một Notice có phải lời từ chối của gói nó vừa gửi hay không: trước giao thức 19 client đoán theo thời gian, và khi kết quả thật về chậm thì đoán sai, người chơi bấm lại, việc (nâng cấp, chế tạo) được làm hai lần. Từ giao thức 19 (`REFUSED_PROTOCOL`) [project đặt]:

- Ngay sau Notice từ chối, server gửi **Refused** (s2c 254): `u16 opcode c2s của gói bị từ chối`. Phiên chào bằng số nhỏ hơn 19 không nhận gói này (từ giao thức 20 server không còn nhận các số đó).
- Refused nghĩa là: gói đó đã xử lý xong, bị từ chối, và **không có gói kết quả nào của nó tới nữa**. Nhiều nhất một Refused cho mỗi gói của client. Gói được làm không bao giờ có Refused, kể cả khi sau kết quả còn Notice khác.
- Opcode là của gói client đã gửi (Flee lúc đang xem trận vẫn là Flee, nút của hộp thoại NPC là NpcChoose).
- Server tự làm việc (hết giờ lượt, trận boss kết thúc, các gói đẩy tới theo đồng hồ) không gửi Refused: không có gói nào của client đang xử lý (`Conn::request` rỗng).

Code: `refuse_with(w, conn, &lỗi)` (`crates/server/src/session.rs`) = Notice rồi Refused. Nơi gọi:

| Nơi | Khi nào |
|---|---|
| `act()` | hàm luật trả `Err(GameError)`: mọi handler gọi luật qua `act`/`plain` (Pháp sư, Chế tạo, Mở hộp, túi đồ, cửa hàng, phúc lợi, nhiệm vụ ngày, NPC…) đều có Refused mà không phải viết gì |
| `router.rs` | gói bị chặn vì đang trong trận ("Đang trong trận") |
| `handlers/pin_lock.rs` | gói bị chặn vì đồ đang khoá (PinLock, Notice, rồi Refused) |
| `handlers/fight/`, `handlers/arena/mod.rs`, UseItem trong `handlers/items.rs` | handler tự từ chối trước khi gọi luật: Challenge, BattleMove, BattleSkill, UseItem trong trận, Flee, DuelInvite, DuelAnswer, BattleChat ngoài trận |
| `handlers/clan/war.rs` (`challenge`) | DuelInvite ở chiến trường Tranh Bá không mở được trận (chưa tới giờ Tàn Sát, cùng sứ quân, đối thủ bận hay đang được bảo vệ…): mọi nhánh từ chối của DuelInvite đều có Refused |

Handler đã gửi gói kết quả của gói đang xử lý mà còn làm tiếp việc có thể bị từ chối (trận: sau BattleTurn / BattleCast / BattleItem còn lượt quái, phần thưởng) thì đặt `conn.request = None` ngay sau gói kết quả, để lời từ chối về sau không thành Refused của gói đã có kết quả.

Không gửi Refused:

- Gói mà bị từ chối vẫn có gói trả lời riêng tới sau Notice, client hết chờ nhờ gói đó (`answers_itself` trong `session.rs`): LuckyFlip (LuckyResult mang lời từ chối), Stash (gói Stash), MailSend (MailSendResult), SpendClaim (SpendInfo), Snow (SnowInfo), Referral (ReferralInfo).
- Gói mà lời từ chối nằm ngay trong gói kết quả và không có Notice: Register, Login, EnterGame, CreateCharacter, Captcha, GiftCode, Auto, ChatBlock, Report, PinLock, Security, EmailVerify, BattleChat trong trận (BattleChat mã 0), hỏi giá Pháp sư (SmithQuote mang lời).
- Nước, kỹ năng, bình mang `seq` cũ: server bỏ, không trả lời gì ([battle](battle.md)); gói trận kế tiếp (BattleSkip, lượt của bên kia) làm client hết chờ.
- Lỗi đóng kết nối (gói sai bố cục, chưa vào game, lỗi database): gói Error.
- **Chưa chuyển**: handler tự gửi `notice_with(w, &lỗi)` trước khi gọi luật ở các nghiệp vụ khác (đi lại và hộp thoại NPC trong `world.rs`, `elder.rs`, Hòm thư, Chợ trời, bạn bè, khu, BXH, boss, nhặt đồ, sứ quân, Đấu Trường xếp hạng, xem trận, chat). Các gói này vẫn chỉ có Notice ở những lời từ chối đó. Code mới và chỗ sửa dùng `refuse_with`; client chỉ được dựa vào Refused cho gói mà mọi đường từ chối của nó đã ở bảng trên.

Test: `tests/refused_tcp.rs` (Pháp sư, Chế tạo, thách đấu, nước đi, chặn trong trận; giao thức 19 và 18; gói được làm không có Refused).

## Giữ byte

`crates/server/src/packets/snapshots.rs` chụp byte các gói chính từ dữ liệu cố định: gói đổi một byte thì test hỏng (gói dài hơn 600 byte so độ dài, 32 byte đầu và FNV-1a 64). Cố ý đổi gói thì chạy với `PRINT_SNAPSHOTS=1` để in byte mới, rồi sửa README và client Unity cùng lúc.
