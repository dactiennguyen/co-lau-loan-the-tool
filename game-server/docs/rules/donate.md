# Ủng hộ (donate)

Người chơi chuyển khoản ủng hộ qua VietQR ở trang web `/ung-ho` (phải đăng nhập; trên web gọi là "Donate"). Ngân hàng báo giao dịch qua
SieuThiCode (webhook), server ghi lại và gửi thư cảm ơn kèm Lượng vào [hòm thư](mail.md) của nhân vật. **Trang web chỉ
nói "Donate", không nói Lượng và không hiện lịch sử donate**: `/donate/config` và `/donate/mine` không có tỉ lệ hay số Lượng, chỉ thư trong game và
trang quản trị có. Luồng lấy mẫu từ phần nạp tiền của project ola (`/Volumes/D/ola`), không có trong game gốc.

Luật thuần ở `crates/core/src/donate/` (cấu hình, nội dung chuyển khoản, quyết định, tính Lượng, thư); ghi và gửi ở
`crates/server/src/donate.rs`; lưu trữ ở `crates/storage/src/donate.rs` (bảng `donations`, migration 0055); web ở
`crates/public/src/donate.rs`; quản trị ở `crates/admin/src/donate.rs`. Câu ở `crates/i18n/locales/donate/vi.toml`.

## Cấu hình

Khoá `donate` của [dữ liệu thế giới](admin.md#dữ-liệu-thế-giới) (`[donate]` trong `data/world.toml`), sửa lúc chạy ở tab
Cài đặt của trang Ủng hộ trong trang quản trị (nhóm quyền Kinh tế).

```toml
[donate]
enabled = false                  # tắt: trang web báo chưa mở, giao dịch về vẫn ghi (trạng thái disabled)
memo_template = "AHLT {username}"  # nội dung chuyển khoản, đúng một chỗ {username}
min_amount = 10000               # dưới mức này: below_min, không gửi
step_amount = 1000               # bước nhập số tiền trên web
presets = [20000, 50000, 100000, 200000, 500000, 1000000]
luong_per_thousand = 1           # Lượng cho mỗi 1.000 đồng
bonus = []                       # [{ min_amount = 500000, percent = 10 }]: cộng thêm % của mức cao nhất đạt được

[donate.bank]
name = "MB Bank"                 # tên hiện trên web
bin = "970422"                   # mã BIN 6 số của VietQR
account_number = "0123456789"    # chỉ chữ số, tối đa 19
account_name = "NGUYEN VAN A"
```

Kiểm khi lưu (`DonateRules::problems`): bật thì phải có đủ ngân hàng; BIN 6 chữ số; mẫu nội dung có đúng một
`{username}`, phần trước nó có ít nhất 2 chữ/số và không có chữ dính ngay sau nó (`AHLT {username}UH` sai); số tiền 1 … 1.000.000.000; tối đa 12 mức gợi ý (mỗi mức ≥
`min_amount`), 20 mức thưởng (0–1000 %); `luong_per_thousand` tối đa 1.000.000; chữ tối đa 100 ký tự.

Lượng = `số tiền × luong_per_thousand / 1000` (làm tròn xuống), cộng `percent` % của mức thưởng cao nhất có
`min_amount ≤ số tiền`, tối đa 1.000.000.000 (giới hạn Lượng một thư).

## Nội dung chuyển khoản

Mỗi tài khoản một nội dung: mẫu thay `{username}` bằng tên tài khoản (`AHLT tester_01`). Ngân hàng hay đổi nội dung
(viết hoa, bỏ `_` và `@`, thêm mã giao dịch phía trước, như `MBVCB.123.AHLT TESTER01.CT tu …`), nên khi đọc
(`memo::Template::capture`):

1. Tách chữ: bỏ dấu (NFD), `đ` → `d`, chữ thường, chỉ giữ `[a-z0-9_]`, còn lại là dấu cách; rồi bỏ `_` trong từng chữ
   (cả mẫu lẫn nội dung, nên mẫu `AHLT_{username}` vẫn khớp `AHLTTESTER01`).
2. Tìm các chữ phần trước `{username}` của mẫu (`ahlt`) liền nhau trong nội dung; chữ ngay sau là tên. Ngân hàng dính
   tên vào chữ cuối của mẫu (`AHLTTESTER01`) thì phần dính sau là tên.
3. Bỏ `_` khỏi tên rồi tìm tài khoản có `replace(username, '_', '')` trùng. Đúng một tài khoản thì nhận; không có hay
   nhiều tài khoản trùng (vd `ab_c` và `abc`) thì `no_match`, quản trị viên chọn tay.

## Ghi nhận

Mỗi giao dịch ngân hàng là một dòng `donations` (mã giao dịch `tx_id` không trùng). `decide` chọn trạng thái theo
thứ tự:

| Trạng thái | Khi | Người chơi thấy (`/donate/mine`) |
|---|---|---|
| `outgoing` | tiền ra (`type` khác `IN`) | `closed` |
| `failed` | số tiền 0 hay quá 1.000.000.000 (ghi chú `amount=…`, không giữ người nhận), hay gửi thư lỗi | `processing` |
| `no_match` | nội dung không khớp tài khoản nào | `review` |
| `no_character` | tài khoản chưa tạo nhân vật | `review` |
| `disabled` | ủng hộ đang tắt | `review` |
| `below_min` | dưới `min_amount` | `review` |
| `processing` | đủ điều kiện, đang gửi thư | `processing` |
| `credited` | đã gửi thư | `done` |
| `ignored` | quản trị viên bỏ qua | `closed` |

Gửi: ghi dòng → gửi thư hệ thống (tiêu đề "Cảm ơn bạn đã ủng hộ", kèm Lượng, khoá chống trùng `donate:<tx_id>` theo
nhân vật, [mail.md](mail.md)) → đổi dòng `processing`/`failed` thành `credited` (đổi có điều kiện, một câu SQL). Nhân
vật đang online nhận thư ngay. Dừng giữa chừng hay webhook báo lại cùng giao dịch thì không ghi dòng mới; dòng còn
`processing`/`failed` được gửi lại cho đúng nhân vật đã ghi, thư trùng khoá không cộng Lượng lần hai. Tiền ra ghi số
dương (`incoming = false`).

## Webhook

`POST /api/v1/donate/webhook/sieuthicode`, ngoài envelope của API công khai (dịch vụ chờ `{status, msg}`):

- Header `signature` phải bằng `GAME_PUBLIC_DONATE_SECRET` (so thời gian hằng). Chưa đặt biến: 503, webhook tắt.
  Sai: 401. Khoá chỉ ở biến môi trường, không ở database hay cấu hình (repo công khai, cấu hình có xuất và lịch sử).
- Thân JSON `{"transactions": [{"transactionID", "description", "amount", "type": "IN"|"OUT"}]}`, tối đa 256 KB,
  500 giao dịch một lần (quá: 413 cả lô, không bỏ ngầm phần sau). Đọc từng giao dịch dễ dãi: trường thiếu, `null` hay
  sai kiểu thành rỗng/0, mã giao dịch dạng số thành chữ. `amount` nhận số nguyên, số thực, chuỗi số hay chuỗi có dấu
  hàng nghìn (`100.000`, `100,000`); chuỗi khác là 0 (`failed`). Giao dịch không có mã thì bỏ qua.
- Trả 200 `{"status": true, "msg": "OK"}`; lỗi database khi ghi giao dịch nào thì 500 để dịch vụ báo lại (giao dịch đã
  ghi không ghi hai lần). Đã ghi mà gửi thư lỗi thì vẫn 200: dòng `failed` chờ quản trị viên gửi lại. Không tính vào
  giới hạn request mỗi phút của web.

Trên máy chủ: secret `GAME_PUBLIC_DONATE_SECRET` của GitHub Actions → file `donate-secret` gửi kèm lần deploy →
`deploy-vps.sh` (`set_donate_secret`) ghi vào `.env` của môi trường (không in giá trị; secret trống thì giữ giá trị đang
có) → `docker-compose.yml` chuyển vào container. Đăng ký webhook ở SieuThiCode trỏ vào
`https://anhhungloanthe.com/api/v1/donate/webhook/sieuthicode`, header `signature` = khoá đó.

## Trang web

| Method, đường dẫn | `data` |
|---|---|
| `GET /api/v1/donate/config` | `{enabled, bank: {name, bin, accountNumber, accountName} \| null, memoTemplate, minAmount, stepAmount, presets}`; `enabled` chỉ đúng khi bật và có ngân hàng |
| `GET /api/v1/donate/mine` (cookie phiên) | `{username, memo, donations: [{id, amount, status, at}]}`, 20 lần gần nhất, chỉ tiền vào; `status` như cột "Người chơi thấy" |

Trang `/ung-ho` dựng ảnh QR qua `img.vietqr.io` từ BIN, số tài khoản, số tiền và `memo`. Web không hiện lịch sử donate
(chủ game chọn 08/12): `donations` chỉ dùng để biết lần đã nhận mà hiện lời cảm ơn (lần mới, lần đang chờ chuyển sang
`done`, hay lần `done` chưa quá 15 phút lúc mở trang). Ô số tiền nhận tới 1.000.000.000 (trên mức đó server ghi `failed`).
Nút Donate (tim đập, vệt sáng): thanh đầu trang (khi đã đăng nhập), dải ở đầu `/tai-khoan`, nút nổi góc màn hình (không có ở
`/ung-ho`); cả ba chỉ hiện khi `/donate/config` báo `enabled`.

## Trang quản trị

Trang Ủng hộ, ba tab: Giao dịch, Thống kê, Cài đặt (khoá cấu hình `donate`).

| Method, đường dẫn | Quyền | |
|---|---|---|
| `GET /donations?limit&offset&status&pending&search&from&to` | Xem kinh tế | danh sách mới trước; `pending=true` chỉ dòng cần xem; kèm tên trạng thái, số dòng cần xem, webhook bật chưa, đường dẫn webhook, giờ giao dịch cuối |
| `GET /donations/stats?from&to` | Xem kinh tế | hôm nay, tháng này, khoảng chọn (mặc định 30 ngày), cần xem, chuỗi theo ngày (theo tháng khi khoảng > 62 ngày, giờ Việt Nam), 20 người ủng hộ nhiều nhất; chỉ tính `credited` |
| `POST /donations/{id}/assign {username, luong?, note?}` | Sửa kinh tế + Gửi quà | gán dòng `no_match`/`no_character`/`below_min`/`disabled` cho tài khoản (đã có nhân vật) rồi gửi; `luong` bỏ trống thì tính theo cấu hình hiện tại |
| `POST /donations/{id}/retry` | Sửa kinh tế + Gửi quà | gửi lại dòng `processing`/`failed` có nhân vật và số tiền > 0 |
| `POST /donations/{id}/ignore {note?}` | Sửa kinh tế | bỏ qua dòng chọn người nhận được, hay dòng `failed` chưa có nhân vật; `failed` đã có nhân vật thì 409 (thư có thể đã tới, bấm Gửi lại) |

Mỗi thao tác ghi nhật ký quản trị (`donation.assign`, `donation.retry`, `donation.ignore`). Hai người cùng gán một
dòng thì một người nhận 409.

## Test

- `crates/core/src/donate/tests.rs`: mẫu nội dung, tách tên qua nhiều kiểu ngân hàng, tính Lượng và mức thưởng,
  `decide`, kiểm cấu hình.
- `tests/donate_http.rs` (bộ nhớ và PostgreSQL với `TEST_DATABASE_URL`): sai chữ ký, nhận và gửi 100.000 đồng, nội
  dung kiểu MBVCB, dưới mức, tiền ra, không khớp, chưa có nhân vật, báo lại cùng lô, web không có chữ `luong`, gán, gửi
  lại, bỏ qua, thống kê; webhook tắt khi chưa có khoá.
