# Chợ trời

Thay mục "Chợ trời" của README cũ. Luật thuần ở `crates/core/src/market/`, lưu trữ (transaction, khoá dòng) ở `crates/storage/src/market.rs`, `memory/market.rs`, `postgres/market.rs`, gói ở `crates/server/src/handlers/market.rs` và `crates/server/src/packets/market/` (gói 90–95), việc trả món hết hạn ở `crates/server/src/tasks/market.rs`.

Mẫu là Chợ trời của Ngọc Nga (NPC 104, M1) trong game gốc ([14-npc](../../../docs/app/events/14-npc.md#ngọc-nga-chợ-trời) và các mục sau: bố cục, Mua, Đăng bán, Thu hồi, Gia hạn). Tiền bán được và món hết hạn về [Hòm thư](mail.md).

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Mở chợ | Nút Chợ trời của thanh công cụ mở thẳng, ở bản đồ nào cũng được (Tiheo2 ở M2 xem, mua được); Ngọc Nga chỉ mở cùng cửa sổ [Đo CT1, NP1] | không cần đứng gần NPC nào, ở bản đồ nào cũng được, cả xem, đăng bán, mua, thu hồi, gia hạn. Đang trong trận thì chỉ xem |
| Luật bán | Chữ `s2c/1192` loại 0: "Phí đăng bán 1.000 Xu, bán trong 24 giờ, phí chợ 5% khi bán được. Tiền bán được và vật phẩm hết hạn gửi về hộp thư." | đúng chữ đó (`market::RULES`) |
| Đăng bán | Phí 1.000 Xu, bán 24 giờ, giá Xu cho cả lần đăng (không phải giá mỗi cái), tối đa 100.000.000; món đã khoá: "Vật phẩm không thể rao bán!"; "Rao bán vật phẩm thành công" [Đo CT1] | như vậy, cả số lượng (một phần chồng). Giá thấp nhất 1.000 Xu [Đoán: món rẻ nhất trong 592 món đúng 1.000; một trong hai số `a`, `b` của `s2c/116`]; mỗi người tối đa 20 món đang bán [Đoán]. Món rời túi và phí trừ trong cùng transaction |
| Mua | Túi đầy: "Rương đã đầy…", không mất Xu; mua được: Xu trừ, món vào túi **không khoá**, người mua đăng bán lại được ngay [Đo CT1, NP1] | như vậy, giữ độ bền, cấp cường hoá, hệ, phẩm chất. Không mua được món của chính mình [Đoán]. Món đã bán, thu hồi, hết hạn: "Vật phẩm không còn trên chợ" [Đoán chữ] |
| Tiền bán được | Thư Hệ Thống "Chợ trời: đã bán vật phẩm": "Thú cưng Slime x1 đã bán được 20.000 Xu. Phí chợ 5%: 1.000 Xu, thực nhận 19.000 Xu."; người bán online nhận thư mới ngay, Xu chỉ cộng khi nhận thư [Đo NP1] | đúng chữ đó; phí chợ làm tròn xuống [Đoán]. Thư gửi trong cùng transaction với lần mua |
| Thu hồi | Món về túi, "Đã nhận lại vật phẩm …", phí không hoàn [Đo CT1] | như vậy. Túi đầy thì món về hòm thư ("Chợ trời: thu hồi vật phẩm"), "Rương đã đầy, … đã gửi về hộp thư" [Đoán: game gốc chưa thử] |
| Gia hạn | 1.000 Xu, cộng 24 giờ vào hạn cũ, "Gia hạn vật phẩm thành công" [Đo NP1]; sau này bị đóng ("Chức năng gia hạn đang tạm đóng", 21/11) | có, như NP1; món đã hết hạn thì không gia hạn được |
| Hết hạn | Món hết hạn về hòm thư [luật bán của game gốc]; thư chưa đo | đồng hồ (mỗi 30 giây, chạy cùng `serve`) thôi bán món quá hạn và gửi thư "Chợ trời: vật phẩm hết hạn" mang món về [Đoán chữ]; món quá hạn không còn hiện ở các mục, vẫn hiện ở Đang bán tới khi về thư |
| Danh sách | 20 món mỗi trang, mới đăng trước; Đang bán là mục -1 [Đo CT1] | như vậy; Đang bán là mục 255 (`MINE`) |

## Mục

Game gốc có 9 mục theo loại đồ và giới tính: Vũ Khí, Nón Nam, Nón Nữ, Giáp Nam, Giáp Nữ, Nhẫn, Vật Phẩm Khác, Đá Quý, Vật Dụng. Dữ liệu vật phẩm của bản làm lại không có giới tính, nên mục tính từ vật phẩm lúc đăng (`market::category_of`): 0 Vũ Khí, 1 Nón, 2 Giày, 3 Giáp, 4 Dây Chuyền, 5 Nhẫn (theo ô trang bị), 6 Vật Phẩm Khác, 7 Đá Quý (`stone > 0`), 8 Vật Dụng (có `use` hay là búa). Vẫn 9 mục, các mục 0, 1, 3, 5–8 giữ số của game gốc; hai mục Nữ thành Giày, Dây Chuyền (game gốc không có mục riêng cho hai ô này).

## Không bán hai lần

Mọi việc đổi túi, tiền chạy trong một transaction: khoá dòng nhân vật (`FOR NO KEY UPDATE`) rồi khoá dòng món (`FOR UPDATE`), ở mọi đường cùng thứ tự. Hai người cùng mua một món: người sau chờ, rồi thấy món không còn `status = 0` và nhận "Vật phẩm không còn trên chợ" (có test trên PostgreSQL). Việc trả món hết hạn lấy món bằng `FOR UPDATE SKIP LOCKED` (món đang có người mua thì để lần sau). Khoá dòng nhân vật là `NO KEY UPDATE` để thư gửi cho người bán (khoá ngoại tới dòng người bán) không thành khoá vòng với người bán đang thu hồi chính món đó.

## Chưa có

Tìm món theo tên, xếp theo giá; mục theo giới tính; các gói `c2s/1193`–`1195` chưa rõ nghĩa của game gốc (`1196`, `1197`, `1199` là bạn bè, xem [Bạn bè](friends.md)); lịch sử mua bán cho người chơi (dòng đã bán vẫn giữ trong database, `status`).
