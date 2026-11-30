# Hòm thư

Thay mục "Hòm thư" của README cũ. Luật thuần ở `crates/core/src/mail/`, lưu trữ (transaction, khoá dòng) ở `crates/storage/src/mail.rs`, `memory/mail/`, `postgres/mail.rs`, gói ở `crates/server/src/handlers/mail.rs` và `crates/server/src/packets/mail/` (gói 80–85).

Mẫu là Hòm thư của game gốc ([14-npc](../../../docs/app/events/14-npc.md#hòm-thư), [11-panels](../../../docs/app/events/11-panels.md)). Chỉ server gửi thư (người gửi "Hệ Thống"): quà boss thế giới, tiền Chợ trời, món Chợ trời hết hạn hay thu hồi lúc túi đầy. Thư gửi được cho nhân vật offline; người đang online nhận MailNew và MailUnread ngay.

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Một thư | Tiêu đề, nội dung, người gửi, giờ gửi, đã đọc, có quà, đã nhận; quà là vật phẩm, tiền là vật phẩm `#40` Xu, `#41` Xu khóa, `#42` Lượng [Đo G1] | như vậy, tiền ở ba trường riêng; thêm hạn (không bắt buộc). Món giữ khoá, cấp cường hoá, hệ, phẩm chất, cả độ bền (đồ đã dùng gửi qua Chợ trời không bị đầy lại); quà mới thì đầy độ bền. Có quà là cờ `cóQuà` của `s2c/1215` |
| Nhận | Cả thư hoặc không gì; thư chỉ có tiền nhận được dù túi đầy; túi không đủ chỗ: "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (`s2c/1256`), không lấy gì kể cả tiền [Đo G1]. Nhận được một thư thì không có câu nào (game gốc chỉ trả `s2c/1217` ok 1) | như vậy. Món chồng được thì cộng vào chồng cùng khoá, cấp, hệ, phẩm chất (`items::add_grants`); món có độ bền mỗi món một ô trống thấp nhất. Tiền trong thư làm ví vượt `XU_MAX` thì không nhận thư đó (nhận thì mất phần vượt) |
| Nhận hết | Nhận từng thư còn chỗ, bỏ qua thư không đủ chỗ; "Đã nhận quà của N thư", "Đã nhận quà của N thư, rương đã đầy", "Rương đã đầy. …", "Không có quà nào để nhận"; thư nhận bằng Nhận hết vẫn chưa đọc [Đo G1] | như vậy, đi từ thư mới nhất tới cũ nhất [Đoán: thứ tự game gốc chưa đo], trên mọi thư của nhân vật (kể cả ngoài 50 thư đang hiện) |
| Danh sách | 50 thư mới nhất [Cẩm nang] | 50 thư mới nhất, mới trước |
| Hết hạn | Thư hết hạn vẫn trong danh sách, không nhận được [Cẩm nang]; cờ trên dây chưa thấy | cờ "hết hạn" trong đầu thư; nhận thì "Thư đã hết hạn, không nhận quà được nữa" [Đoán chữ]. Thư hiện có (quà boss, Chợ trời) đều không hết hạn |
| Chấm đỏ | `s2c/1220` sau mỗi lần mở, nhận, xoá: còn thư chưa đọc [Đo G1] | MailUnread sau mở, nhận, xoá, thư mới; lúc vào game chỉ gửi khi còn thư chưa đọc |
| Xoá một thư | Xoá cả thư còn quà; client hỏi lại [Đo G1] | như vậy (`MailDelete`) |
| Xóa hết | **Xoá mọi thư, kể cả thư còn quà chưa nhận** (`c2s/1221`); người chơi đã mất quà như vậy (manina2, G1) | **Khác game gốc, cố ý:** `MailDeleteSpent` chỉ xoá thư không còn gì để nhận (không có quà, đã nhận, đã hết hạn); thư còn quà ở lại. Báo "Đã xoá N thư" như game gốc; không xoá được thư nào thì "Không có thư nào để xoá (thư còn quà không bị xoá)" [Đoán chữ] |
| Đang trong trận | [Chưa rõ] | xem, mở được; nhận, xoá thì "Đang trong trận" |

Chữ và số món của một thư có giới hạn (tiêu đề 100, nội dung 1.000, người gửi 50 ký tự, 20 món) để mỗi gói nằm gọn trong một khung 64 KB; dài hơn thì cắt.

## Không nhận hai lần

Nhận quà chạy trong một transaction: khoá dòng nhân vật (`FOR NO KEY UPDATE`, chặn cả `update_player` của cùng nhân vật), khoá các dòng thư (`FOR UPDATE`), cộng tiền, ghi túi, đánh dấu đã nhận, rồi commit. Hai lần nhận cùng một thư cùng lúc thì lần sau thấy thư đã nhận (có test trên PostgreSQL). Server không giữ túi trong bộ nhớ, nên sau khi nhận chỉ đọc lại nhân vật rồi gửi CharacterInfo, BagSlots.

## Gửi trùng

Thư có thể mang khoá chống trùng (`dedup_key`, duy nhất theo người nhận): gửi lại cùng khoá thì không thêm thư. Quà boss dùng khoá này để thử lại sau lỗi database mà không thành hai thư ([boss.md](boss.md#thư-quà)).

## Chưa có

Thư giữa người chơi; mã quà tặng (Hương Lão, `c2s/1223`, thư "Quà Alpha Test…"); thư quà đạt cấp; trang quản trị gửi thư.
