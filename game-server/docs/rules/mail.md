# Hòm thư

Thay mục "Hòm thư" của README cũ. Luật thuần ở `crates/core/src/mail/` (gửi thư giữa người chơi ở `mail/send/`), lưu trữ (transaction, khoá dòng) ở `crates/storage/src/mail.rs`, `memory/mail/`, `postgres/mail.rs`, gói ở `crates/server/src/handlers/mail.rs`, `handlers/mailsend.rs` và `crates/server/src/packets/mail/`, `packets/mailsend.rs` (gói 80–87).

Mẫu là Hòm thư của game gốc ([14-npc](../../../docs/app/events/14-npc.md#hòm-thư), [11-panels](../../../docs/app/events/11-panels.md)). Server gửi thư của "Hệ Thống": quà boss thế giới, tiền Chợ trời, món Chợ trời hết hạn hay thu hồi lúc túi đầy, mã quà tặng, thưởng mốc Lật hình may mắn ([lucky.md](lucky.md#thưởng-mốc)), thưởng Thanh vàng ([gold-bar.md](gold-bar.md#đổi-thưởng)). Người chơi gửi thư kèm món cho nhau ([Gửi thư](#gửi-thư)). Thư gửi được cho nhân vật offline; người đang online nhận MailNew và MailUnread ngay.

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Một thư | Tiêu đề, nội dung, người gửi, giờ gửi, đã đọc, có quà, đã nhận; quà là vật phẩm, tiền là vật phẩm (`#40` Xu, `#42` Kim, và `#41` loại tiền khoá bản này đã bỏ) [Đo G1] | như vậy, tiền ở hai trường riêng (Xu, Kim); thêm hạn (không bắt buộc). Món giữ khoá, cấp cường hoá, hệ, phẩm chất, cả độ bền (đồ đã dùng gửi qua Chợ trời không bị đầy lại); quà mới thì đầy độ bền. Có quà là cờ `cóQuà` của `s2c/1215` |
| Nhận | Cả thư hoặc không gì; thư chỉ có tiền nhận được dù túi đầy; túi không đủ chỗ: "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa" (`s2c/1256`), không lấy gì kể cả tiền [Đo G1]. Nhận được một thư thì không có câu nào (game gốc chỉ trả `s2c/1217` ok 1) | như vậy. Món chồng được thì cộng vào chồng cùng khoá, cấp, hệ, phẩm chất (`items::add_grants`); món có độ bền mỗi món một ô trống thấp nhất. Tiền trong thư làm ví vượt `XU_MAX` thì không nhận thư đó (nhận thì mất phần vượt) |
| Nhận hết | Nhận từng thư còn chỗ, bỏ qua thư không đủ chỗ; "Đã nhận quà của N thư", "Đã nhận quà của N thư, rương đã đầy", "Rương đã đầy. …", "Không có quà nào để nhận"; thư nhận bằng Nhận hết vẫn chưa đọc [Đo G1] | **Khác game gốc, cố ý (chủ game chọn 16/12):** thư nhận được (Nhận hay Nhận hết) thành đã đọc, nên nhận xong thư xám đi và chấm đỏ tắt; thư không đủ chỗ vẫn chưa đọc. Còn lại như game gốc, đi từ thư mới nhất tới cũ nhất [Đoán: thứ tự game gốc chưa đo], trên mọi thư của nhân vật (kể cả ngoài 50 thư đang hiện) |
| Danh sách | 50 thư mới nhất [Cẩm nang] | 50 thư mới nhất, mới trước |
| Hết hạn | Thư hết hạn vẫn trong danh sách, không nhận được [Cẩm nang]; cờ trên dây chưa thấy | cờ "hết hạn" trong đầu thư; nhận thì "Thư đã hết hạn, không nhận quà được nữa" [Đoán chữ]. Thư hiện có (quà boss, Chợ trời) đều không hết hạn |
| Chấm đỏ | `s2c/1220` sau mỗi lần mở, nhận, xoá: còn thư chưa đọc [Đo G1] | MailUnread sau mở, nhận, xoá, thư mới; lúc vào game chỉ gửi khi còn thư chưa đọc |
| Xoá một thư | Xoá cả thư còn quà; client hỏi lại [Đo G1] | **Khác game gốc, cố ý:** thư còn quà nhận được (chưa nhận, chưa hết hạn) không xoá, báo "Thư còn quà chưa nhận, hãy nhận quà trước khi xoá" (project). Nhận quà phải đủ chỗ trong túi như dòng Nhận, nên muốn xoá thư thì dọn túi rồi nhận trước (`MailDelete`) |
| Xóa hết | **Xoá mọi thư, kể cả thư còn quà chưa nhận** (`c2s/1221`); người chơi đã mất quà như vậy (G1) | **Khác game gốc, cố ý:** `MailDeleteSpent` chỉ xoá thư không còn gì để nhận (không có quà, đã nhận, đã hết hạn); thư còn quà ở lại. Báo "Đã xoá N thư" như game gốc; không xoá được thư nào thì "Không có thư nào để xoá (thư còn quà không bị xoá)" [Đoán chữ] |
| Đang trong trận | [Chưa rõ] | xem, mở được; nhận, xoá thì "Đang trong trận" |

Chữ và số món của một thư có giới hạn (tiêu đề 100, nội dung 1.000, người gửi 50 ký tự, 20 món) để mỗi gói nằm gọn trong một khung 64 KB; dài hơn thì cắt.

## Không nhận hai lần

Nhận quà chạy trong một transaction: khoá dòng nhân vật (`FOR NO KEY UPDATE`, chặn cả `update_player` của cùng nhân vật), khoá các dòng thư (`FOR UPDATE`), cộng tiền, ghi túi, đánh dấu đã nhận, rồi commit. Hai lần nhận cùng một thư cùng lúc thì lần sau thấy thư đã nhận (có test trên PostgreSQL). Server không giữ túi trong bộ nhớ, nên sau khi nhận chỉ đọc lại nhân vật rồi gửi CharacterInfo, BagSlots.

## Gửi trùng

Thư có thể mang khoá chống trùng (`dedup_key`, duy nhất theo người nhận): gửi lại cùng khoá thì không thêm thư. Khoá được giữ cả khi thư đã xoá (bảng `mail_keys`, migration 0023), nên nhận quà mã rồi xoá thư cũng không nhập lại mã được. Quà boss dùng khoá này để thử lại sau lỗi database mà không thành hai thư ([boss.md](boss.md#thư-quà)).

## Gửi thư

Tab **Gửi thư** và **Thư đã gửi** của Hòm thư (game 1.1.1). Số đo ở [18-players-checkin](../../../docs/app/events/18-players-checkin.md#chuyển-đồ-gửi-thư) (ML1 23/11: một thư thật kèm 5 món, có Frida; PL1: màn hình), chữ của client ở [inventory](../../../docs/app/inventory.md) (bảng nút của cửa sổ Gửi thư). Chưa đo được trường hợp lỗi nào trên game gốc, nên mọi lời từ chối và giới hạn dưới đây là của project.

| Luật | Server | Nguồn |
|---|---|---|
| Người nhận | Tên nhân vật, không phân biệt hoa thường (`lower(name)`, chỉ mục `characters_name`); người offline cũng nhận được | tên nhân vật [Đo ML1]; không phân biệt hoa thường: project |
| Chủ đề, nội dung | Chủ đề bắt buộc, nội dung không bắt buộc. Bỏ ký tự ẩn, gộp khoảng trắng (nội dung giữ xuống dòng, mỗi dòng tối đa 500 ký tự); dài quá thì cắt như mọi thư (100, 1.000 ký tự) | nội dung không bắt buộc [Đo PL1]; chủ đề bắt buộc, cách làm sạch, độ dài: project |
| Đính kèm | 1–6 món, mỗi món một ô túi và số lượng (tới cả chồng); món giữ cấp cường hoá, hệ, phẩm chất, độ bền, chỉ số riêng | 6 ô, chọn từ túi kèm số lượng [Đo PL1, ML1]; phải có ít nhất 1 món: project (client gốc có chữ "Chưa chọn vật phẩm để gửi!") |
| Món khoá | Không gửi được: "Vật phẩm không thể gửi!"; một món khoá thì cả thư không gửi | chữ của client gốc khi chọn món khoá [Code, `com.g.l.sqk`]; server cũng chặn: project |
| Phí | 1.000 Xu mỗi thư, không đổi theo số món hay số lượng; chỉ Xu; thiếu thì "Không đủ Xu để thực hiện" | 1.000 Xu [Đo ML1, 1 món]; không tăng theo số món, chỉ Xu, câu báo: project |
| Hỏi lại | Client hỏi "Gửi thư cho X kèm N món, phí 1.000 Xu?" (N đếm số ô, không đếm số lượng) trước khi gửi (`send::confirm_text`) | [Đo ML1] |
| Gửi được | Tiền và túi (CharacterInfo, BagSlots) rồi MailSendResult 0 "Đã gửi thư cho X" (X là tên thật của người nhận); người nhận đang online có MailNew, MailUnread ngay | thứ tự gói, lời, thư tới ngay [Đo ML1] |
| Thư người nhận thấy | Người gửi là tên nhân vật; món không khoá; không hết hạn; nhận như mọi thư (cả hoặc không gì) | người gửi là tên nhân vật [Đo ML1, "Thư mới: <chủ đề> (từ <người gửi>)"]; không hết hạn: project |
| Thư đã gửi | 50 thư mới nhất, mới trước: mã thư, người nhận, chủ đề, nội dung, giờ gửi, trạng thái 0 "chưa nhận" / 2 "ĐÃ NHẬN", các món | các trường, mã trạng thái 0 và 2 [Đo ML1]; 50 thư: project |
| Người nhận xoá thư | Xoá thư đã nhận: Thư đã gửi vẫn "ĐÃ NHẬN". Thư chưa nhận không xoá được (xem Xoá một thư), nên món không mất | project |
| Lời từ chối | "Không tìm thấy nhân vật X", "Không thể gửi thư cho chính mình", "Chưa nhập tên người nhận", "Chưa nhập chủ đề", "Chỉ đính kèm được tối đa 6 vật phẩm", "Một ô túi chỉ đính kèm được một lần", "Ô túi không có vật phẩm", "Không đủ số lượng để gửi"; MailSendResult 1 và Notice cùng lời, không đổi gì | project (byte đầu khác 0 của `s2c/1280` chưa thấy) |
| Giới hạn | Mỗi nhân vật gửi tối đa 50 thư trong 24 giờ liền trước: "Mỗi 24 giờ chỉ gửi được 50 thư, hãy thử lại sau" | project |
| Đang trong trận | Gửi: "Đang trong trận" (chặn ở router); xem Thư đã gửi được | project |
| Tiền đính kèm | Không có, chỉ gửi món | như game gốc (`c2s/1280` chỉ có món) [Đo ML1] |

Gói của project khác game gốc ở chỗ ô túi là `u8`, số lượng `u16`, không có uuid của món (server chưa có uuid món).

### Một transaction

`send_player_mail` trên PostgreSQL: tìm người nhận theo `lower(name)` (không khoá), khoá dòng người gửi `FOR NO KEY UPDATE` (`lock_purse`), đọc túi, đếm thư đã gửi trong 24 giờ, chạy `send::take` (kiểm món, trừ phí, lấy món), thêm thư cho người nhận (`insert_mail`, chỉ lấy `KEY SHARE` trên dòng người nhận qua khoá ngoại), ghi `sent_mails` và `sent_mail_items`, lưu tiền và túi, rồi commit. Từ chối thì rollback, không đổi gì. Người gửi giữ `FOR NO KEY UPDATE` chứ không phải `FOR UPDATE`, nên hai người gửi cho nhau cùng lúc không thành khoá vòng; hai lần gửi cùng một ô cùng lúc thì lần sau chờ khoá rồi thấy ô đã trống (có test trên PostgreSQL). Nhận quà (`claim_mail`) đặt `sent_mails.claimed` trong cùng transaction, sau dòng thư.

## Thư quà đạt cấp

Luật ở `crates/core/src/mail/level.rs` (bảng `[[level_mail]]` của `data/world.toml`), gửi ở `handlers::mail::level_up`,
gọi từ `session::act` sau mỗi việc làm nhân vật lên cấp (thắng trận, trả nhiệm vụ, dùng vật phẩm…).

| Luật | Game gốc | Server |
|---|---|---|
| Mốc | Đạt cấp 20, 40, 60… tới 200 thì nhận quà qua Hòm thư [Đo, 12-skills-items.md "Quà cấp"] | mỗi `[[level_mail]]` một mốc `level`; bản đi kèm 20, 40… 200 |
| Thư | "Quà đạt cấp 20", "Chúc mừng bạn đạt cấp 20! Bấm nhận để lấy quà.", người gửi Hệ Thống [Đo G1, thư 5118 của Ttuananh] | như vậy, N là cấp của mốc |
| Quà | Mốc 20: 4.350 tiền khoá của game gốc, Tăng Kinh Nghiệm 1, Đá cấp 5, đã khoá [Đo G1]; các mốc khác chưa đo | `gift = { xu, items }` (tiền là Xu); món khoá, trừ món ghi `[mã, số lượng, false]` ([items.md](items.md#quà-cấu-hình-khoá-từng-món)). Mốc 20 như đo, các mốc khác project đặt (03/12/2026): Xu 4.350 mỗi 20 cấp, Tăng Kinh Nghiệm 1–3, đá cấp 5 tới 10 |
| Lúc gửi | lúc lên cấp | ngay sau khi lên qua mốc trong `act` (MailNew, MailUnread như mọi thư mới); lên nhiều mốc một lần thì một thư mỗi mốc, mốc thấp trước |
| Một lần | | khoá `level:<cấp>` (`mail_keys`): kéo cấp xuống rồi lên lại, hay nhận rồi xoá thư, cũng không có thư thứ hai |
| Gửi bù | | không (project chốt 03/12/2026): nhân vật đã quá mốc từ trước không nhận; cấp do trang quản trị sửa, sửa lúc đăng nhập (`gain_exp(c, 0)`) không gửi thư; bảng EXP đổi lúc chạy (khoá `level_exp`) làm người online lên cấp ngay cũng không gửi (`act_with(…, false)` trong `handlers::gear::refresh`) |
| Lỗi database | | ghi log, thư mốc đó không gửi lại |

Lúc khởi động và khi đọc dữ liệu, server kiểm (`level::problems`): `level` 2 tới cấp tối đa, không trùng mốc, quà không
rỗng, tối đa 20 món, vật phẩm có thật, số lượng > 0.

Số trong world.toml là mặc định, admin sửa được lúc chạy (04/12): khoá cấu hình `level_mail` thay cả `[[level_mail]]`,
màn **Quà lên cấp** (`/level-mail`), kiểm bằng `level::problems` như trên ([admin.md](admin.md#mở-hộp-trang-bị-quà-lên-cấp)).
Bản sửa chỉ đổi mốc và quà; tiêu đề, nội dung thư vẫn theo bản dịch. Lần lên mốc sau khi áp dụng gửi quà mới; người đã
qua mốc không được gửi bù, đã nhận mốc đó thì không nhận lại (khoá `level:<cấp>` vẫn giữ).

## Chưa có

Đo trên game gốc các trường hợp gửi thư bị từ chối (sai tên, thiếu Xu, món khoá) và giới hạn số thư mỗi ngày.
