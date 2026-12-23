# Đổi tên, Ngoại hình

Hai dòng ở nhóm **Nhân vật** của menu ba gạch, như game gốc 1.2.0/1.2.1: **Đổi tên** (đổi tên nhân vật) và **Ngoại hình** (đổi
khuôn mặt, kiểu tóc, màu da, màu tóc). Game gốc trả bằng tiền trong game hay bằng **Thẻ** (thẻ nạp); bản làm lại **không có**
cách trả bằng Thẻ: mỗi việc trả bằng một loại tiền trong game (Kim, Xu hay Xu khóa), loại tiền và giá do quản trị đặt [project
đặt].

Luật thuần ở `crates/core/src/profile/` (`config.rs` khoá `[profile]`, `messages.rs` lời, `tests.rs`); gói ở
`crates/server/src/packets/profile.rs`, xử lý ở `crates/server/src/handlers/profile.rs`. Câu ở
`crates/i18n/locales/profile/vi.toml`. Test qua TCP: `tests/profile_tcp.rs` (cả PostgreSQL khi có `TEST_DATABASE_URL`).

## Cấu hình

`[profile]` của `data/world.toml`, sửa lúc chạy bằng khoá `profile` của trang quản trị (nhóm quyền Kinh tế):

| Khoá | Mặc định | Nghĩa |
|---|---|---|
| `rename_enabled` | `false` | Mặc định tắt, chủ game bật ở trang quản trị. Tắt: bấm Đổi tên bị báo "Chức năng đổi tên đang tạm đóng" [project đặt] |
| `rename_currency` | `2` | Tiền trả khi đổi tên: 0 Xu, 1 Xu khóa, 2 Kim (`wallet::Currency`) [project đặt] |
| `rename_price` | `100` | Giá mỗi lần đổi tên; 0 là miễn phí; tối đa 1.000.000.000 [project đặt] |
| `look_enabled` | `false` | Mặc định tắt. Tắt: bấm đổi ngoại hình bị báo "Chức năng đổi ngoại hình đang tạm đóng" [project đặt] |
| `look_currency` | `2` | Tiền trả khi đổi ngoại hình, như `rename_currency` [project đặt] |
| `look_price` | `50` | Giá mỗi lần đổi ngoại hình; 0 là miễn phí; tối đa 1.000.000.000 [project đặt] |

`problems` từ chối giá quá 1.000.000.000 và loại tiền khác 0, 1, 2. Đổi giá, loại tiền có hiệu lực từ lần bấm sau (client hỏi
lại ProfileInfo mỗi lần mở cửa sổ).

## Đổi tên

Từ chối theo thứ tự, mọi lời từ chối là Notice và không trừ tiền:

| Khi | Lời |
|---|---|
| Đồ đang khoá ([Khoá đồ](pin-lock.md)) | lời của Khoá đồ, như các việc mất tiền khác (kể cả khi giá là 0) |
| Đang trong trận (đánh quái, khiêu chiến, đang xem trận) | "Đang trong trận" (`CommonError::InBattle`) |
| `rename_enabled = false` | "Chức năng đổi tên đang tạm đóng" |
| Tên sai luật: cùng luật với màn tạo nhân vật (`characters::check_name`): sau khi bỏ khoảng trắng hai đầu và chuẩn hoá NFC, 5–15 ký tự, chỉ chữ ASCII và số | lời của tạo nhân vật ("Tên nhân vật từ 5 đến 15 ký tự!"…) |
| Tên mới **giống hệt** tên đang dùng | "Tên mới phải khác tên hiện tại". Chỉ đổi chữ hoa, thường ("abcde" thành "Abcde") vẫn là đổi, có trả tiền |
| Không đủ tiền | "Không đủ Kim để thực hiện" (tên tiền theo loại đang đặt: Xu, Xu khóa, Kim) |
| Tên đã có người khác dùng (không phân biệt hoa thường) | "Tên nhân vật đã có người dùng" |

Không bao giờ trừ tiền mà không đổi tên: trừ tiền và ghi tên chạy trong **một transaction** (`act`, khoá dòng nhân vật). Tên trùng
do chỉ mục `characters_name` (`lower(name)`, duy nhất) chặn ngay lúc ghi tên; database bỏ cả transaction, gồm phần tiền đã trừ, và
`act` báo "Tên nhân vật đã có người dùng" (không đóng kết nối). `MemoryStore` kiểm như vậy trước khi ghi. Hai người cùng lúc đổi sang
một tên thì chỉ một người được.

Đổi được: Notice "Đổi tên thành công: <tên mới>", CharacterInfo (tên, tiền mới), rồi ProfileDone. Tên mới vào mọi bản server giữ:

- `characters.name`;
- bản ghi của người đang online (`presence`): người cùng khu nhận PlayerLeave rồi PlayerEnter với tên mới; chat, chat riêng, tìm
  người theo tên dùng tên mới ngay;
- sổ sứ quân: tên thành viên (`Book::touch` như lúc vào game, lần quét nền ghi bằng `write::commit`; vào game lại cũng sửa);
- sổ Tranh Bá của buổi đang giữ, bảng công trạng của phiên boss thế giới đang chạy;
- Bảng xếp hạng: bỏ bảng đang giữ trong bộ nhớ, lần hỏi sau đọc lại database.

Bạn bè, hòm thư đọc tên từ `characters` theo mã nhân vật nên tự có tên mới; BXH Đấu Trường và Bảng xếp hạng bỏ bản đã đọc, lần hỏi sau đọc lại. Đơn xin vào sứ quân đang chờ cũng mang tên mới. Tên **chụp lúc đó** giữ nguyên: người bán
của tin Chợ trời (`seller_name`), người nhận của thư đã gửi (`sent_mails.recipient_name`), lịch sử phiên boss, các nhật ký.

## Ngoại hình

Khối lựa chọn (`Appearance`, 6 số: giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ). Người chơi chỉ đổi được **khuôn mặt,
kiểu tóc, màu da, màu tóc**; giới tính và hệ giữ nguyên. Từ chối theo thứ tự (Notice, không trừ tiền): đồ đang khoá; trong trận;
`look_enabled = false`; lựa chọn ngoài bảng của màn tạo nhân vật (`characters::check_appearance`, "Chưa chọn …"); cả bốn giống
hệt hiện tại ("Ngoại hình mới giống ngoại hình hiện tại"); không đủ tiền.

Đổi được: Notice "Đổi ngoại hình thành công", CharacterInfo, ProfileDone; người cùng khu nhận PlayerLeave rồi PlayerEnter với khối
lựa chọn mới để vẽ lại.

## Lịch sử

- Tiền đã trả: lịch sử đồ, nguồn `profile`. Không tính vào Mốc tiêu Kim (`spend`): mốc chỉ đếm cửa hàng, Pháp sư, mở hộp, chế tạo,
  Đổi Kim, Noel.
- Nhật ký nhân vật ([admin.md](admin.md#nhật-ký-nhân-vật)), nguồn `profile`: `rename` `{from, to, price, currency}`, `look` `{from:
  [6], to: [6], price, currency}`. Trang quản trị hiện ở tab Nhật ký của người chơi: "Cũ → **Mới** · 100 Kim", "Màu tóc Đen → Đỏ
  · 50 Kim".

## Gói

Không tăng giao thức (vẫn 19): chỉ thêm opcode. Client chỉ gửi Profile khi người chơi bấm menu; server không bao giờ tự gửi 340,
341.

| Chiều | Gói | Dữ liệu |
|---|---|---|
| C2S | 340 Profile | `u8 việc`: 0 hỏi giá (không thêm byte); 1 đổi tên `str tên mới`; 2 đổi ngoại hình `u8 khuôn mặt, u8 kiểu tóc, u8 màu da, u8 màu tóc`. Việc khác, thiếu hay thừa byte: gói sai bố cục (Error, đóng kết nối). Hỏi giá dùng được trong trận |
| S2C | 340 ProfileInfo | trả việc 0: `u8 đổi tên bật, u8 tiền, u32 giá, u8 ngoại hình bật, u8 tiền, u32 giá` (tiền: 0 Xu, 1 Xu khóa, 2 Kim) |
| S2C | 341 ProfileDone | sau việc 1, 2 làm được: `u8 việc (1, 2), str tên, u8×6 lựa chọn` (tên và khối lựa chọn mới của nhân vật) |

Thứ tự khi đổi được: Notice, CharacterInfo, ProfileDone. Từ chối chỉ có Notice, không có ProfileDone. Vector byte ở
`tests/vectors/protocol.txt` (`Profile(info)`, `Profile(rename)`, `Profile(look)`, `ProfileInfo`, `ProfileDone`).

## Trang quản trị

Kinh tế › Cửa hàng & Đổi Kim, tab "Đổi tên & ngoại hình" (`/shops`, khoá `profile`): hai thẻ "Đổi tên" và "Ngoại hình", mỗi thẻ có công tắc bật,
"Trả bằng" (Xu / Xu khóa / Kim) và "Giá", kèm một dòng luật.

## Deploy

Server và admin trước; bản Game cũ không có menu nên không gửi gói này. Không có migration. Hai việc mặc định tắt: sau khi có bản
Game mới thì bật ở trang quản trị. Tên cũ không được giữ lại (người khác lấy được ngay) và không có thời gian chờ giữa hai lần đổi
[chủ game chọn].
