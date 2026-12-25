# Mã quà tặng

Luật thuần ở `crates/core/src/giftcode/`; gói ở `crates/server/src/handlers/giftcode.rs`; lưu trữ ở
`crates/storage/src/gift.rs`. Có hai loại mã, quà đều gửi vào [hòm thư](mail.md):

- **Mã dùng chung** khai trong `data/world.toml` (`[[gift_code]]`; thêm, sửa, bỏ lúc chạy ở màn Mã quà tặng của trang quản
  trị, mục cấu hình `gift_codes`, [admin.md](admin.md#dữ-liệu-thế-giới)): một mã cho nhiều người.
- **[Lô mã](#lô-mã)** dùng một lần, trong database (migration 0028): tạo hàng loạt mã ngẫu nhiên cùng một phần quà.

Nhập ở tab Giftcode của cửa sổ Phúc lợi. Như game gốc, dòng "Mã quà tặng" của Hương Lão Trần Bá mở đúng tab đó: server trả
GiftCodeOpen (S2C 124, rỗng, như `s2c/1224`) rồi NpcClose ([npc-menu.md](npc-menu.md#dòng-server-tự-làm)). GiftCode không
cần đứng gần NPC.

Mỗi thư quà có khoá chống trùng theo nhân vật (cột `mails.dedup_key`, lưu mãi trong bảng `mail_keys`): `gift:<MÃ>` với mã
dùng chung, `gift-batch:<lô>` hay `gift-batch:<lô>:<MÃ>` với lô. Nên mỗi nhân vật nhận mỗi mã đúng một lần, kể cả khi hai
lần nhập chạy cùng lúc hay đã nhận quà rồi xoá thư. Mỗi tài khoản chỉ có một nhân vật, nên "mỗi nhân vật một lần" cũng là
"mỗi tài khoản một lần".

Mẫu là game gốc, phiên G1 ([14-npc](../../../docs/app/events/14-npc.md#mã-quà-tặng)): `c2s/1223 str mã` →
`s2c/1223 u8 ok; str lời`, lỗi thì thêm `s2c/1256` cùng lời. Giao thức (c2s 123 GiftCode, s2c 123 GiftCodeResult)
là của project; lời và luật đếm theo game gốc.

## Khai mã

```toml
[[gift_code]]
code = "TANTHU"             # chữ hoa, không dấu cách, tối đa 32 ký tự
title = "Quà Tân Thủ"       # tiêu đề thư quà
body = "Chào mừng..."       # nội dung thư (không bắt buộc)
xu = 5000
kim = 0
items = [[1, 3], [415, 2, false]]  # [mã vật phẩm, số lượng] là món khoá; thêm false là món không khoá (project)
until = "2026-12-31 22:30"  # lúc kết thúc (giờ Việt Nam); chỉ ghi ngày là dùng được hết ngày đó; bỏ trống là vĩnh viễn
from = "2026-12-01 20:00"   # lúc bắt đầu; chỉ ghi ngày là từ 00:00; bỏ trống là dùng được ngay (project)
min_level = 0               # cấp tối thiểu (project)
max_uses = 100              # tổng số lượt của cả server, ai nhập trước được trước; 0 hay bỏ trống là không giới hạn (project)
characters = [12, 15]       # chỉ các nhân vật này dùng được; bỏ trống là mọi người (project)
no_clone = true             # tài khoản quản trị đánh dấu clone không dùng được; bỏ trống là false (project)
```

Thời gian (14/12/2026, `giftcode::time_problems`, `GiftCode::{start_ms, end_ms, expired}`): `yyyy-MM-dd HH:mm` hay
`yyyy-MM-dd`, dùng được khi `bắt đầu ≤ bây giờ < kết thúc`. Mã cũ chỉ có ngày chạy như trước. Server trước 14/12 không hiểu
dạng có giờ: lùi về bản cũ thì mục cấu hình có mã dạng này bị bỏ qua, lô có giờ thành không giới hạn thời gian; khi đó ngừng lô.

Món quà: vật phẩm, trang bị (nhận +0, không hệ, phẩm chất thường) hay đá. `[mã, số lượng]` là món khoá như thư quà của game
gốc (không gửi thư, không rao bán Chợ trời được); `[mã, số lượng, false]` là món không khoá (project, 03/12/2026). Ghi lại
thì món khoá vẫn là hai số, nên world.toml và bản sửa cũ trong database giữ nguyên dạng.

Kiểm lúc khởi động: mã trùng, mã có chữ thường hay dấu cách, quá 32 ký tự, thiếu tiêu đề, thời gian sai dạng, `from` không trước `until`,
quá 200 nhân vật hay mã nhân vật ≤ 0, vật phẩm không có, số lượng 0, quá 20 món, tiền quá `XU_MAX`, mã không có quà.
Không kiểm nhân vật trong `characters` có thật không. `data/world.toml` hiện chưa có mã nào (nội dung do chủ
project đặt); `tests/sample-world.toml` có 3 mã mẫu cho test.

## Luật

| Việc | Luật | Nguồn |
|---|---|---|
| Chuẩn hoá | Bỏ dấu cách hai đầu, đổi chữ hoa ("  denbu " là "DENBU") | [Đo G1: client làm; Cẩm nang: không phân biệt hoa thường] |
| Mã trống | "Bạn chưa nhập mã quà tặng." (không tính là một lần nhập) | [Đo G1: câu của client] |
| Được | "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư"; rồi MailNew, MailUnread | [Đo G1] |
| Đã dùng | "Nhân vật này đã dùng mã rồi". Tính theo nhân vật | [Đo G1] |
| Mã không có (hay dài hơn 32 ký tự) | "Mã không tồn tại" | [Đo G1] |
| Hết hạn | "Mã đã hết hạn" | hạn dùng: Cẩm nang; câu: project |
| Chưa tới giờ bắt đầu (`from`) | "Mã chưa đến giờ dùng" | project |
| Không có trong `characters` | "Mã không dành cho nhân vật này" | project |
| Chưa đủ cấp | "Chưa đủ cấp để dùng mã này" | project |
| `no_clone` mà tài khoản đánh dấu clone ([admin.md](admin.md#tài-khoản-clone)) | "Tài khoản này không dùng được mã quà tặng này" (không nói chữ clone). Dấu clone đọc lại từ database mỗi lần nhập, chỉ khi mã bật `no_clone`, nên quản trị đổi dấu lúc người chơi đang online thì lần nhập sau theo ngay | project (25/12) |
| Đủ `max_uses` | "Mã đã hết lượt dùng". Đếm số nhân vật có khoá `gift:<MÃ>` (cả người đã nhận trước khi đặt giới hạn) | project |
| Thứ tự kiểm | Chặn clone (`clone_check`); hết hạn, chưa tới giờ, không dành cho mình, chưa đủ cấp (luật thuần `redeem`); rồi trong database: đã dùng, hết lượt, mã của lô đã có người dùng | project |
| Sai liền | 10 lần "Mã không tồn tại" liền thì chặn 5 phút: mọi mã (kể cả mã thật) nhận "Bạn nhập mã quá nhanh, vui lòng thử lại sau". Thử lúc bị chặn không kéo dài thời gian chặn | [Đo G1] |
| Đếm "liền" | Theo một lần đăng nhập (một kết nối). Một mã có thật (dùng được, đã dùng, hết hạn, chưa đủ cấp) đưa số đếm về 0 | theo lần đăng nhập [Đo G1]; về 0: project (G1 chưa phân biệt) |
| Khoảng tối thiểu | Hai lần nhập cách nhau dưới 3 giây: "Bạn nhập mã quá nhanh, vui lòng thử lại sau" | game gốc chặn ở 1,5 s, cho qua ở 8 s [Đo 1 lần]; 3 s là project |
| Lỗi | GiftCodeResult với `ok` 0, rồi Notice cùng lời | [Đo G1] |
| Trong trận | Dùng được | project |

## Lô mã

Tạo ở màn Mã quà tặng, tab Lô mã dùng một lần ([admin.md](admin.md#lô-mã-quà-tặng)). Một lô có tên, phần quà như một mã
dùng chung (tiêu đề, nội dung, tiền, vật phẩm, `from`, `until`, `min_level`, `characters`, `no_clone`; không có `max_uses`) và tới
10.000 mã.

- **Mã**: tiền tố (0–12 ký tự `A–Z 0–9 -`) rồi 6–20 chữ ngẫu nhiên (mặc định 10) của `ABCDEFGHJKMNPQRSTUVWXYZ23456789`
  (bỏ 0, O, 1, I, L cho khỏi nhầm), tối đa 32 ký tự như ô nhập của client. Không trùng mã nào đã có (mã của lô khác, mã
  dùng chung lúc tạo); trùng thì sinh lại. Mã dùng chung thêm sau mà trùng mã của lô thì mã dùng chung thắng.
- **Mỗi mã một lần cả server**: dùng rồi thì người khác nhận "Mã đã được sử dụng" (project). Nhân vật dùng mã bị xoá thì
  mã vẫn là đã dùng.
- **Mỗi nhân vật một mã của lô** (`per_character`, mặc định có): khoá thư `gift-batch:<lô>`, nên nhập mã thứ hai của cùng lô
  là "Nhân vật này đã dùng mã rồi". Bỏ chọn thì khoá là `gift-batch:<lô>:<MÃ>`, một người dùng được nhiều mã của lô.
- **Ngừng lô**: mã chưa dùng nhận "Mã đã ngừng sử dụng" (project); mở lại được. Không xoá lô hay mã.
- **Sửa thời gian**: đổi `from`, `until` của lô đã tạo (gia hạn, kết thúc sớm, bỏ kết thúc là vĩnh viễn), có hiệu lực ngay
  cho mã chưa dùng; mã đã phát và quà giữ nguyên.
- **Tìm mã**: server tìm trong mã dùng chung trước, không có mới hỏi database. Mã không có ở cả hai là "Mã không tồn tại"
  và tính một lần sai như trên; mã của lô (kể cả đã dùng, đã ngừng) đưa số lần sai về 0.
