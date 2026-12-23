# Người chơi khác: Xem thông tin, Chặn chat, Báo cáo

Ba nút của menu người chơi (chạm khung mục tiêu, [player-menu-ui](../../../docs/app/player-menu-ui.md)). Luật thuần ở
`crates/core/src/social/`; danh sách chặn và báo cáo ở `crates/storage` (`SocialStore`, migration 0043); gói ở
`crates/server/src/handlers/social.rs`, `crates/server/src/packets/social.rs`. Trang quản trị đọc báo cáo bằng
`GET /reports` ([admin.md](admin.md)).

Mẫu là game gốc:
- Xem thông tin: `c2s/9 string tên; u8 0x6b; i32 −1`, trả `s2c/9` cùng bố cục với gói lúc đăng nhập
  ([18-players-checkin](../../../docs/app/events/18-players-checkin.md#chạm-vào-người-chơi-khác), PL1 và CS1). Dòng Bảng
  xếp hạng gửi gói khác: `c2s/1255 i32 mã` (Frida 05/12, nick test), cũng trả `s2c/9` 0x6b.
- Chặn chat: `c2s/1284`, `s2c/1284` ([09-players-chat](../../../docs/app/events/09-players-chat.md#chặn-chat-và-báo-cáo), MN2).
- Báo cáo: `c2s/1285`, `s2c/1285` (chỉ đọc code, chưa gửi lần nào: [player-menu-ui](../../../docs/app/player-menu-ui.md#hộp-báo-cáo-comgdsql)).

Giao thức (c2s 230–232, s2c 230–232, `PROTOCOL_VERSION` 5; byte nguồn, độ bền và thưởng đồ mặc từ 6) là của project: gửi mã nhân vật `u64` thay cho tên, chữ của
server giữ như gói gốc.

## Xem thông tin

| Việc | Luật | Nguồn |
|---|---|---|
| Ai xem được | Byte nguồn cuối gói (`InfoFrom`): 0 menu trên bản đồ, chỉ người đang trong game (`Presence`); 1 dòng Bảng xếp hạng, cả người đã thoát. Đọc từ database như trang quản trị (mọi thao tác đã ghi ngay trong transaction) | [Đo 05/12, nick test, bot TS hỏi 13 dòng Cao thủ]: `c2s/9` theo tên trả `s2c/1256` "Người chơi hiện tại không online" cho 5 người offline (và "Người chơi không ở gần bạn" cho người online ở bản đồ khác), còn `c2s/1255` theo mã trả đủ `s2c/9` cho cả 13 |
| Không có người đó | PlayerInfo `u8 có = 0`; client hiện ngay "Chưa lấy được thông tin. Hãy thử lại sau." | chữ: `com.g.e.sqfe` [REA]; trả lời ngay thay cho chờ 5 giây: project |
| Nội dung | Tên, hệ, cấp, ngoại hình, máu, kinh nghiệm, 4 tiềm năng gốc, 4 phần đồ cộng, Tấn công, P.Thủ, Chính xác, Né tránh, Chí mạng, Sinh lực = máu tối đa, hình đồ mặc, 8 ô đồ đang mặc với dòng chỉ số | [Đo PL1, CS1]: đủ 10 chỉ số của thẻ Chỉ số, gốc ở `stats[0..3]`, phần đồ ở `stats[4..7]` |
| Độ bền đồ đang mặc | Mỗi món mặc có độ bền tối đa > 0: ô, độ bền, độ bền tối đa (giao thức 6). Client hiện "Độ bền: còn/tối đa" khi chạm món trong bảng Thông tin | bản ghi món của `s2c/9` 0x6b có độ bền (`captures/arena-2026-12-04/info-probe.log`); `com.g.a.sqe.a(Batch, sqf, …)` 0x27e2e2c vẽ dòng độ bền theo `sqf.r` / `squ.l` [REA] |
| Thưởng đồ đang mặc | Mỗi món mặc có dòng đúng hệ hay bộ cùng hệ: bố cục GearBonus (152), tính theo hệ và đồ mặc của người được xem. Client hiện "Đúng hệ nhân vật: +x% chỉ số trang bị", "Bộ cùng hệ (n/k)", "Đủ k món: …" khi chạm món | [Đo 05/12, ảnh `captures/bxh-info-0512/13-item2-scroll.png`]: món của người khác có đủ các dòng này |
| Không gửi | Điểm tiềm năng, điểm kỹ năng, toạ độ, danh sách kỹ năng, tiền | [Đo CS1]: game gốc gửi 0 hay rỗng các trường này |
| Sứ quân | Không gửi (remake chưa có sứ quân; dòng sứ quân của bảng cao 0) | project |
| Xem chính mình | Được (cùng gói) | project |
| Trong trận | Dùng được | project |

Tiềm năng gốc = hệ + điểm đã cộng + Thể Lực theo cấp (`stats::base_potentials`); phần đồ cộng = tổng của `stats::of` trừ
gốc ([characters.md](characters.md#chỉ-số)).

<a id="ẩn-chỉ-số"></a>

## Ẩn Chỉ Số

| Việc | Luật | Nguồn |
|---|---|---|
| Bật, tắt | Ô "Ẩn Chỉ Số" ở tab Chỉ số của Bản thân, gửi `c2s/31 HideStats`, lưu `characters.hide_stats`, mặc định tắt; server trả StatsHidden của mình | game gốc 1.2.1: CheckBox `com.g.f.sqbx.P`, `c2s/7 u8 3; u8 ẩn` (`sqmz.c(Z)` 0x16e665c gọi `d(Z)` 0x16e6c50) [Đo code] |
| Người khác xem (menu bản đồ, Bảng xếp hạng) | Bảng chỉ số bên phải thay bằng "Người chơi đang ẩn chỉ số"; rãnh và số máu ở cột trái thay bằng đúng câu đó. Tên, cấp, hình, đồ đang mặc, thanh EXP vẫn hiện | `sqfc.b(sqbs)` 0x2dd6a88: `sqag.a(null)`, nhãn `r` hiện câu; `sqp.draw` 0x33703bc: cờ `au` @0x337698c, vẽ câu @0x3377ea4 rồi bỏ qua rãnh và phần đầy của máu [Đo code] |
| Số thật | Không rời server: PlayerInfo của người đang ẩn có máu, tiềm năng, chỉ số, danh vọng bằng 0 | project |
| Xem chính mình từ Bảng xếp hạng | Cũng bị ẩn, để người chơi thấy đúng thứ người khác thấy; Bản thân luôn đủ số | `sqp.draw` chỉ xét cờ "đang xem bảng" `w` và `au` [Đo code] |
| Thanh máu trên bản đồ, trong trận | Không đổi: gói Players, PlayerHp vẫn mang máu | project |

Cờ của người khác đi bằng gói riêng StatsHidden (36) ngay trước PlayerInfo, vì client cũ đọc PlayerInfo tới đúng byte cuối: thêm byte
thì bản cũ không mở được bảng của bất kỳ ai. Client cũ bỏ qua gói 36 và chỉ thấy các số 0. Server cũ không gửi 36 lúc vào game nên client
mới không hiện ô đánh dấu.

## Chặn chat

| Việc | Luật | Nguồn |
|---|---|---|
| Lệnh | 0 xin danh sách, 1 chặn, 2 bỏ chặn | [Đo MN2] (`c2s/1284 01 id`, `02 id`; `00` lúc vào game [Đo VG1]) |
| Trả lời | Luôn ChatBlocks: dội lại lệnh, kết quả 0 được, chữ rỗng khi được, rồi **cả** danh sách sau lệnh | [Đo MN2]: `01 00 "" 0001 {id "tên"}`, bỏ chặn `02 00 "" 0000` |
| Lọc tin | Server **không** lọc: tin của người bị chặn vẫn gửi như thường, client tự bỏ (bong bóng, dòng chat) | [Đo MN2] |
| Người bị chặn | Không nhận gì, không biết mình bị chặn | [Đo MN2] |
| Chặn lại người đã chặn, bỏ chặn người chưa chặn | Được, không lỗi | project |
| Chặn chính mình | Kết quả 1, "Không thể chặn chính mình" | project |
| Mã không có nhân vật | Kết quả 1, "Không tìm thấy nhân vật này" | project |
| Số người chặn tối đa | 100 (`BLOCKS_MAX`); đủ thì kết quả 1, "Danh sách chặn đã đủ 100 người" | project: game gốc chưa đo |
| Thứ tự danh sách | Theo tên (không phân biệt hoa thường), rồi mã | project |
| Chặn người offline | Được (chỉ cần nhân vật có thật) | project |
| Trong trận | Dùng được | project |

Chặn chạy trong một transaction có khoá dòng nhân vật của người chặn (`FOR NO KEY UPDATE`), nên hai lần chặn cùng lúc
không vượt 100. Xoá nhân vật thì xoá cả các dòng có nhân vật đó.

## Báo cáo

| Việc | Luật | Nguồn |
|---|---|---|
| Lý do | 0 Khác, 1 Spam, 2 Xúc phạm, 3 Lừa đảo; mã khác là gói sai bố cục | mã: clinit `com.g.d.sql` 0x293f994 [REA] |
| Trả lời | ReportResult: kết quả 0, chữ rỗng; client hiện "Đã gửi báo cáo, chúng tôi sẽ xem xét trong 24 giờ." | chữ client [REA]; chữ rỗng: project (như `s2c/1284`) |
| Sau khi báo | Người bị báo vào danh sách chặn của người báo (cùng transaction); server không gửi ChatBlocks. Client Unity nhận ReportResult được thì xin lại danh sách (ChatBlock 0) thay cho tự thêm, nên danh sách trên máy luôn khớp server, kể cả khi danh sách đầy | game gốc: client tự thêm và không gửi `c2s/1284` [REA `sqh.a(sqe)` 0x292a1e0]; server tự ghi chặn: project theo câu "Người này sẽ bị chặn chat sau khi báo cáo."; xin lại danh sách: project |
| Danh sách chặn đầy | Báo cáo vẫn ghi, chỉ không chặn thêm; danh sách client xin lại không có người bị báo | project |
| Báo lại cùng người | Một dòng mỗi cặp: đổi lý do và giờ, tăng số lần | project |
| Báo chính mình | Kết quả 1, "Không thể báo cáo chính mình" | project |
| Mã không có nhân vật | Kết quả 1, "Không tìm thấy nhân vật này" | project |
| Trang quản trị | `GET /reports`: mới nhất trước, tên hai bên, lý do, số lần, người bị báo có đang online | project |
| Trong trận | Dùng được | project |

## Tần suất

Không có giới hạn riêng: như Bạn bè, chỉ thùng token của kết nối ([limits.md](limits.md#tần-suất-gói)). Báo cáo không
sinh thêm dòng khi báo lại cùng người, nên spam báo cáo không làm phình bảng.

## Chưa có

- Hộp "Danh sách chặn" của game gốc (`com.g.d.sqa`): chưa thấy chỗ mở.
- Sứ quân trong bảng Thông tin, nút "Mời vào sứ quân", "Giao dịch" (remake chưa có sứ quân, giao dịch).
- Xử lý báo cáo trên trang quản trị (chỉ có API đọc).
