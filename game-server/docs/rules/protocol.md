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

- Khối chỉ số trong trận: "số nước còn tác dụng" của hiệu ứng gồm cả nước sắp tới, đếm nước của cả hai bên.
- BattleTurn, BattleCast: bảy số viên đã ăn theo thứ tự kiếm, tim, âm dương, đào, giọt, sao, vàng; với BattleCast gồm cả viên bị phá và viên rơi theo chuỗi.
- BattleTurn, BattleCast, BattleBlow: ô sát thương là sát thương đầy đủ của đòn, chưa chặn bằng máu còn lại (nhát kết liễu vẫn là cả đòn, như game gốc); máu thật sau đòn nằm trong khối chỉ số ([battle](battle.md#số-sát-thương-hiện)).
- Mobs: boss thế giới không ai giữ riêng, trạng thái 0 khi đang mở, 2 khi chưa xuất hiện, đã chết hay đã tẩu thoát.
- Move: trên bản đồ có lưới, client đứng ở đáy gửi y = cao bản đồ; server nhận và đổi thành cao − 1 (toạ độ hợp lệ là 0..cao).
- Titles: `giờ máy chủ` là đồng hồ của server lúc dựng gói. Client tính hạn còn lại = hạn − (giờ máy chủ + thời gian đã trôi trên máy từ lúc nhận gói), không so hạn với đồng hồ của máy; dòng quá hạn không có trong gói ([Sổ danh hiệu](arena.md#gói-sổ-danh-hiệu)).
- Effects: phần trăm như `"ef7"` (tỉ lệ 200000) trong đuôi `s2c/9` của game gốc; giờ trôi cả lúc offline. Hết giờ giữa phiên thì server gửi lại Effects rỗng ([items](items.md#hết-giờ-giữa-phiên)).

## Giữ byte

`crates/server/src/packets/snapshots.rs` chụp byte các gói chính từ dữ liệu cố định: gói đổi một byte thì test hỏng (gói dài hơn 600 byte so độ dài, 32 byte đầu và FNV-1a 64). Cố ý đổi gói thì chạy với `PRINT_SNAPSHOTS=1` để in byte mới, rồi sửa README và client Unity cùng lúc.
