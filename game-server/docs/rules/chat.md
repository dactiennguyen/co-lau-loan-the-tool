# Chat

Thay phần **Chat** của mục "Nhiều người chơi" trong README cũ. Luật thuần (làm sạch chữ, độ dài, tần suất) ở `crates/core/src/chat/`; gửi chat cho người khác ở `crates/server/src/presence/` và `crates/server/src/handlers/chat.rs`.

Mẫu nội dung là game gốc ([09-players-chat](../../../docs/app/events/09-players-chat.md#chat)); giao thức (c2s Chat, s2c Chat) là của project.

## Luật

- **Kênh**: 0 bản đồ (tới người cùng bản đồ, cùng [khu](zones.md)), 1 thế giới (tới mọi người đang trong game); client chỉ gửi được hai kênh này. Tin tới ai, người gửi nhận lại tin của mình: [multiplayer.md](multiplayer.md#chat-tới-ai).
- **Làm sạch**: đưa về NFC, bỏ ký tự vô hình (zero-width, đảo chiều chữ, Hangul filler, chữ nổi trống…: để không giả được tin trống hay đảo tên người khác), xuống dòng, tab và mọi khoảng trắng, ký tự điều khiển thành một dấu cách, gộp dấu cách, bỏ hai đầu. Còn trống thì báo "Chưa nhập nội dung chat." (chữ game gốc, chuỗi trong .so); quá 120 ký tự (đếm ký tự, không đếm byte, sau khi làm sạch) thì báo "Tin nhắn dài quá, tối đa 120 ký tự".
- **Giới hạn tần suất** (`chat::RateLimit`, thùng token mỗi nhân vật): bản đồ liền 3 tin rồi 1 tin mỗi 2 giây; thế giới 1 tin mỗi 10 giây. Đứng lâu cũng chỉ dồn tới mức liền tối đa. Quá thì báo "Bạn chat quá nhanh" (chữ game gốc).
- **Tin của server** (kênh 2, mã người gửi 0, gõ ở terminal của server): làm sạch như trên nhưng không từ chối, dài quá 500 ký tự thì cắt.

## Chưa có

Chat trong trận khiêu chiến (BattleChat, chung giới hạn tần suất với kênh bản đồ) ở [arena.md](arena.md#chat-trong-trận). Chat riêng đã có ở [Bạn bè](friends.md), chặn chat và báo cáo ở [Người chơi khác](social.md) (server không lọc tin, client tự ẩn). Kênh sứ quân lọc từ cấm (mỗi ký tự thay bằng `*`, [clan.md](clan.md#lọc-từ-cấm)). Còn: lọc từ cấm ở kênh Thế giới, Bản đồ, chat riêng (game gốc che bằng `*`; bộ lọc `game_core::chat::WordFilter` dùng lại được), chat thế giới tốn 5 Ken như game gốc.
