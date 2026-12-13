# Bot Zalo trong game-server: kế hoạch (13/12/2026)

Trạng thái: **chưa làm**, mới chốt kế hoạch. Bot dùng một nick Zalo cá nhân (nick phụ) để tự trả lời người chơi, gửi
ảnh QR nạp tiền và báo khi đã cộng Ken. Luật nạp tiền hiện có: [donate.md](../../game-server/docs/rules/donate.md).

## Quyết định (người dùng chốt 12–13/12)

| Việc | Chốt |
|---|---|
| Thư viện | Không dùng Zalo Bot API chính thức (không tạo được bot). Port phần giao thức của [ctdozlite](https://github.com/ctdoteam1110/ctdozlite) (Rust, MIT OR Apache-2.0) sang crate của mình, không dùng Node |
| Chỗ chạy | Ngay trong tiến trình game-server (nối ở `crates/bin` như admin và public), dùng thẳng cấu hình và DB của server |
| Tính năng đợt 1 | Gửi QR nạp, báo đã cộng Ken, trả lời theo từ khoá |
| Nhận biết tài khoản | Người chơi tự gõ tên tài khoản trong tin nhắn. Gõ tên người khác thì là nạp hộ, Ken vào tài khoản đó, không ai mất gì |
| Ngân hàng | Số tài khoản, BIN, chủ tài khoản, mẫu nội dung lấy từ cấu hình donate trong admin (như trang `/donate`) |

## Giao thức Zalo (ctdozlite)

ctdozlite là client Zalo Desktop viết bằng Rust, nói chuyện với máy chủ của Zalo Web/PC (`zpw_type=30`,
`Origin: https://chat.zalo.me`). Với Zalo, bot là một phiên web/PC: app Zalo trên điện thoại vẫn chạy, nhưng có thể đá
phiên Zalo Web/PC khác của cùng nick. Không thư viện công khai nào đăng nhập như app điện thoại.

Không dùng thẳng ctdozlite làm thư viện được: crate kéo theo egui, âm thanh, SQLite, gọi video. Chỉ port các file
giao thức:

| File ctdozlite | Lấy gì |
|---|---|
| `auth.rs`, `login.rs`, `qr.rs` | Đăng nhập bằng QR (`/api/login/reqqr`, chờ quét, `getLoginInfo`, `getServerInfo`) |
| `crypto.rs`, `param_cipher.rs` | `zcid` (AES-256-CBC), mã hoá `params` / giải `data` bằng `zpw_enk` (AES-128-CBC) |
| `endpoints.rs`, phần cần của `session.rs` | Danh sách host, cookie `zpw_sek`, IMEI, lưu và khôi phục phiên, đổi host dự phòng |
| `socket.rs` | WebSocket nhận tin thời gian thực, tự nối lại |
| phần cần của `chat.rs`, `media.rs` | Đọc tin 1-1 đến, gửi chữ, tải ảnh lên và gửi ảnh |

Bỏ: giao diện, gọi điện, đồng bộ lịch sử, SQLite, sticker, nhóm. Giữ thông báo bản quyền MIT của ctdozlite trong crate.

## Cấu trúc

| Phần | Việc |
|---|---|
| `crates/zalo` (mới) | Giao thức: `login_qr` (trả ảnh QR để admin hiện), phiên (serde), `listen` (luồng tin đến), `send_text`, `send_image`. Không biết gì về game |
| `crates/zalo-bot` (mới) | Bot: đọc tin, hiểu lệnh, gọi donate, gửi trả; giới hạn tốc độ; chạy như một task trong game-server. Bot lỗi hay nick bị khoá chỉ dừng bot, server game vẫn chạy |
| `crates/storage` | Migration mới: bảng phiên Zalo (mã hoá) và bảng các lần xin QR; trait `Store` + MemoryStore + PgStore |
| `crates/admin` | API cho tab Zalo bot (trạng thái, đăng nhập QR, đăng xuất, lịch sử) + khoá cấu hình mới |
| `admin/` | Tab "Zalo bot" |
| `data/world.toml` | Khoá `[zalo_bot]` mặc định (tắt) |

## Luồng tin nhắn

Chỉ trả lời tin 1-1, bỏ qua tin trong nhóm. Mỗi người có giới hạn số tin trả lời mỗi phút để Zalo không coi là spam.

1. **"nạp <tài khoản> <số tiền>"** (chấp nhận viết không dấu, `100k`, `100.000`):
   - Kiểm donate đang bật và có ngân hàng, tài khoản tồn tại, số tiền ≥ tối thiểu và đúng bước tiền.
   - Nội dung chuyển khoản = `memo::fill(mẫu, tài khoản)` như `/donate/mine`.
   - Ảnh VietQR từ `img.vietqr.io` (BIN, số tài khoản, số tiền, nội dung), như `buildVietQrImageUrl` của web; gửi ảnh
     PNG kèm chú thích: số tiền, số Ken sẽ nhận (hàm `quote` của donate, có bậc và khuyến mại), nội dung chuyển khoản.
   - Ghi một dòng "người Zalo X xin QR cho tài khoản Y lúc T".
2. **Báo đã cộng Ken**: sau khi `credit` cộng Ken xong (webhook ngân hàng hay admin gán), nếu tài khoản có lần xin QR
   gần đây chưa báo thì nhắn cho người Zalo đó: số tiền, số Ken. Không cần hỏi định kỳ.
3. **Tin khác**: so với bảng từ khoá (không dấu, chữ thường) → câu trả lời. Không khớp thì trả câu mặc định (hay im,
   tuỳ cấu hình).
4. Sai tài khoản, sai số tiền, donate tắt: trả câu báo lỗi theo mẫu trong cấu hình.

## Admin: tab "Zalo bot"

- Trạng thái: đang chạy / chưa đăng nhập / phiên hết hạn / nick bị khoá; nick đang dùng.
- Nút **Đăng nhập**: hiện mã QR ngay trong admin để quét bằng app Zalo của nick phụ; nút **Đăng xuất**.
- Cấu hình `[zalo_bot]`: bật/tắt, bảng từ khoá → câu trả lời, các mẫu tin (hướng dẫn nạp, sai tài khoản, sai số tiền,
  đã cộng Ken, câu mặc định), giới hạn tin mỗi phút.
- Lịch sử: ai xin QR cho tài khoản nào, số tiền, đã báo cộng Ken chưa.
- Quyền: xem cần quyền kinh tế, đăng nhập/đăng xuất và sửa cấu hình cần quyền sửa cấu hình.

Phiên Zalo (`zpw_sek`, `zpw_enk`, IMEI) lưu trong DB, mã hoá; không ghi vào log, không trả về API.

## Kiểm tra

- Test giao thức bằng dữ liệu mẫu trong test của ctdozlite (mã hoá, giải tin), không đăng nhập thật.
- Test bot với một Zalo giả (trait gửi/nhận), chạy trên MemoryStore và Postgres: lệnh nạp, sai tài khoản, báo cộng Ken,
  từ khoá, giới hạn tốc độ, bỏ tin nhóm.
- `cargo fmt`, `clippy -D warnings`, `cargo test`; admin `npm run lint`, `npm test`, `npm run build`.
- Thử thật: người dùng quét QR trong admin bằng **nick phụ**. Claude không tự đăng nhập Zalo.

## Rủi ro và việc cần làm trước

- Dùng nick cá nhân trái điều khoản Zalo: nick có thể bị khoá, nhất là khi gửi QR thanh toán cho nhiều người. Dùng
  nick phụ; mất nick thì chỉ mất kênh bot.
- Zalo đổi giao thức Web (`zpw_ver`) thì phải sửa `crates/zalo` theo ctdozlite.
- Phiên chạy trên VPS (IP datacenter) có thể bị Zalo hỏi lại; khi đó đăng nhập lại bằng QR trong admin.
- Merge worktree `donate-promo` (khuyến mại theo ngày + mốc tích luỹ) trước, để bot dùng `quote` có khuyến mại.
