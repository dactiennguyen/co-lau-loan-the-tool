# Bạn bè và chat riêng

Luật thuần ở `crates/core/src/friends/`; lưu danh sách ở `crates/storage` (`FriendStore`, migration 0020); gói ở
`crates/server/src/handlers/friends.rs` và `crates/server/src/presence/` (chat riêng).

Mẫu là game gốc, phiên PL1 ([18-players-checkin](../../../docs/app/events/18-players-checkin.md#bạn-bè-và-chat-riêng)):
`c2s/1196` danh sách, `c2s/1197` kết bạn, `c2s/1199` chat riêng. Giao thức (opcode 170–173, s2c 170–171) là của project.

## Luật

| Việc | Luật | Nguồn |
|---|---|---|
| Kết bạn | Một chiều: A thêm B thì B có trong danh sách của A, B không được hỏi và không nhận gì | [Đo PL1] |
| Câu khi thêm được | "Đã thêm X vào danh sách bạn bè." (Notice), rồi gói Friends | [Đo PL1, `s2c/1256`] |
| Danh sách | Mỗi người: mã, tên, cấp hiện tại, đang trong game hay không | [Đo PL1, `s2c/1196`] |
| Thứ tự danh sách | Người đang online trước, rồi theo tên (không phân biệt hoa thường), rồi mã | project |
| Số bạn tối đa | 100 (`FRIENDS_MAX`); đủ thì báo "Danh sách bạn bè đã đủ 100 người" | project: game gốc chưa đo |
| Thêm lại người đã có | "X đã có trong danh sách bạn bè", không gửi danh sách | project |
| Thêm chính mình | "Không thể kết bạn với chính mình" | project |
| Mã không có nhân vật | "Không tìm thấy nhân vật này" | project |
| Xóa bạn | "Đã xóa X khỏi danh sách bạn bè", rồi gói Friends. Không có trong danh sách: "Người này không có trong danh sách bạn bè" | nút "Xóa bạn" [Đo PL1]; câu và gói: project (`c2s/1198` của game gốc chưa đo) |
| Chat riêng | Gửi theo mã người nhận. Người nhận và người gửi cùng nhận gói Whisper (mã và tên hai bên, chữ). Không cần là bạn | gói [Đo PL1, `s2c/1199`]; gửi lại cho người gửi: project |
| Chữ chat riêng | Làm sạch và giới hạn 120 ký tự như [chat](chat.md#luật) | project |
| Tần suất chat riêng | Như kênh bản đồ: liền 3 tin rồi 1 tin mỗi 2 giây; quá thì "Bạn chat quá nhanh" | project |
| Người nhận không trong game | "Người này không trực tuyến", không lưu tin | project |
| Chat với chính mình | "Không thể chat riêng với chính mình" | project |
| Trong trận | Mọi gói bạn bè và chat riêng đều dùng được | project |

Xoá nhân vật thì xoá cả các dòng có nhân vật đó (khoá ngoại `ON DELETE CASCADE`). Thêm bạn chạy trong một transaction có
khoá dòng nhân vật của người thêm (`FOR NO KEY UPDATE`), nên hai lần thêm cùng lúc không vượt 100.

## Chưa có

Chặn chat và báo cáo (`c2s/1284`, `1285` của game gốc, mới đọc tĩnh), lọc từ cấm (game gốc che bằng `*`, chưa có
danh sách từ), tin chat riêng cho người offline, giới hạn số bạn đo trên game gốc.
