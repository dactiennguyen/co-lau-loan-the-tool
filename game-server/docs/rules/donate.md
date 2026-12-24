# Nạp Kim (donate)

Người chơi nạp Kim bằng chuyển khoản VietQR trong cửa sổ **Nạp Kim** của game ([mục dưới](#nút-nạp-kim-trong-game)). Ngân hàng báo
giao dịch qua SieuThiCode (webhook), server ghi lại và cộng Kim thẳng vào nhân vật (mặc định), hay gửi thư kèm Kim vào
[hòm thư](mail.md) khi bật `via_mail`. Trong mã, database và đường webhook tính năng vẫn tên `donate` (bảng `donations`), chỉ chữ người
chơi và quản trị thấy là "Nạp Kim" [chủ game 24/12: bỏ Donate, đổi thành Nạp Kim; trước đó cửa sổ không nói Kim]. Trang web `/donate`
đã bỏ 23/12; hai API web của nó vẫn còn ([Trang web](#trang-web)). Luồng lấy mẫu từ phần nạp tiền của project ola
(`/Volumes/D/ola`), không có trong game gốc.

Luật thuần ở `crates/core/src/donate/` (cấu hình, nội dung chuyển khoản, quyết định, tính Kim, thư); ghi và gửi ở
`crates/server/src/donate.rs`; lưu trữ ở `crates/storage/src/donate.rs` (bảng `donations`, migration 0055; cột `promo` và
bảng `donate_milestones`, migration 0068); web ở
`crates/public/src/donate.rs`; quản trị ở `crates/admin/src/donate.rs`. Câu ở `crates/i18n/locales/donate/vi.toml`.

## Cấu hình

Khoá `donate` của [dữ liệu thế giới](admin.md#dữ-liệu-thế-giới) (`[donate]` trong `data/world.toml`), sửa lúc chạy ở tab
Cài đặt của trang Ủng hộ trong trang quản trị (nhóm quyền Kinh tế).

```toml
[donate]
enabled = false                  # tắt: trang web báo chưa mở, giao dịch về vẫn ghi (trạng thái disabled)
memo_template = "TNSQ {username}"  # nội dung chuyển khoản, đúng một chỗ {username}
min_amount = 10000               # dưới mức này: below_min, không gửi
step_amount = 1000               # bước nhập số tiền trên web
presets = [20000, 50000, 100000, 200000, 500000, 1000000]
kim_per_thousand = 1           # Kim cho mỗi 1.000 đồng
bonus = []                       # [{ min_amount = 500000, percent = 10 }]: cộng thêm % của mức cao nhất đạt được
promos = []                      # đợt khuyến mại, mục Khuyến mại theo ngày
via_mail = false                 # false: cộng Kim thẳng vào nhân vật; true: gửi thư cảm ơn kèm Kim (mục Ghi nhận)

[donate.game_button]             # mục Nút Donate trong game; mặc định tắt hết
android = false
ios = false
pc = false                       # Windows, macOS

[donate.bank]
name = "MB Bank"                 # tên hiện trên web
bin = "970422"                   # mã BIN 6 số của VietQR
account_number = "0123456789"    # chỉ chữ số, tối đa 19
account_name = "NGUYEN VAN A"

[donate.milestones]              # mục Mốc tích luỹ; không có mốc là tắt
period = "all"                   # all | week | month
tiers = []                       # [{ amount = 500000, kim = 100, items = [[301, 5]] }]
```

Kiểm khi lưu (`DonateRules::problems`): bật thì phải có đủ ngân hàng; BIN 6 chữ số; mẫu nội dung có đúng một
`{username}`, phần trước nó có ít nhất 2 chữ/số và không có chữ dính ngay sau nó (`TNSQ {username}UH` sai); số tiền 1 … 1.000.000.000; tối đa 12 mức gợi ý (mỗi mức ≥
`min_amount`), 20 mức thưởng (0–1000 %); `kim_per_thousand` tối đa 1.000.000; chữ tối đa 100 ký tự. Đợt khuyến mại:
tối đa 50, tên 1–60 ký tự (không chỉ dấu cách), `start` > 0 và `end` > `start`, `percent` 1–1000. Mốc: tối đa 30, số tiền
1 … 10^12 không trùng, Kim ≤ 1.000.000.000, tối đa 20 món mỗi mốc, món phải có và số lượng > 0, không để quà rỗng (Kim 0
và không có món). Cấu hình lưu trước 12/12 không có `promos`/`milestones` vẫn đọc được (coi như trống).

Kim = `số tiền × kim_per_thousand / 1000` (làm tròn xuống), cộng `percent` % của **mức cao hơn** giữa bậc thưởng cao
nhất có `min_amount ≤ số tiền` và đợt khuyến mại cao nhất đang chạy (mục dưới), làm tròn xuống, tối đa 1.000.000.000
(giới hạn Kim một thư). Bậc và đợt không cộng dồn.

### Khuyến mại theo ngày

```toml
[[donate.promos]]
name = "Mừng khai mở"            # tên đợt, ghi vào thư cảm ơn và cột promo của giao dịch
start = 1797008400000            # ms Unix, trang quản trị chọn theo giờ Việt Nam
end = 1797613200000              # đợt chạy khi start ≤ giờ < end
percent = 30                     # % Kim gốc thêm vào
first_only = false               # true: chỉ lần ủng hộ đầu tiên của tài khoản trong đợt
```

- Giờ xét là giờ server nhận giao dịch (webhook), cũng là `created_at` của dòng. Gán tay ở tab Giao dịch xét theo
  `created_at` của dòng (giờ giao dịch tới), không theo giờ bấm.
- Nhiều đợt cùng chạy: lấy đợt `percent` cao nhất (bằng nhau: đợt đứng trước trong danh sách). Đợt chỉ thắng khi
  `percent` của nó **lớn hơn** bậc thưởng; bằng nhau tính là bậc (giao dịch không ghi tên đợt).
- `first_only`: bỏ đợt này với tài khoản đã có giao dịch tiền vào `processing`/`credited`/`failed` (`GIFTED`) trong
  `start ≤ created_at ≤ giờ đang xét` (tính cả giao dịch cùng mili giây trong một lô webhook). Giao dịch chưa khớp tài
  khoản không đếm. Gán tay xét cả đợt (mọi giao dịch từ `start`, kể cả muộn hơn dòng đang gán): tài khoản đã nhận một
  giao dịch muộn hơn trong đợt thì giao dịch gán tay không được đợt lần đầu, nhưng giao dịch muộn hơn kia vẫn giữ mức đã
  tính.
- Dòng `donations` ghi `bonus_percent` và `promo` (tên đợt, NULL khi theo bậc hay không thưởng). Thư cảm ơn có đợt thì
  dùng câu `donate.mail.body_promo` (ghi tên đợt).
- Trang web không hiện đợt hay %; chỉ thư trong game và trang quản trị có.

### Mốc tích luỹ

Tổng tiền các giao dịch tiền vào đã gửi quà (`credited`) của một tài khoản trong kỳ vượt mốc thì server gửi thêm một thư
"Quà mốc ủng hộ" (Kim + vật phẩm của mốc; món có cờ khoá như [quà cấu hình](mail.md)). Kỳ (giờ Việt Nam):

| `period` | Kỳ | Khoá kỳ |
|---|---|---|
| `all` | từ trước tới nay | `all` |
| `week` | thứ Hai 00:00 tới thứ Hai sau | `w<ngày thứ Hai>` (`w2026-12-07`) |
| `month` | ngày 1 00:00 tới ngày 1 tháng sau | `m<năm-tháng>` (`m2026-12`) |

- Xét lúc gửi quà một giao dịch (webhook, gán tay, gửi lại), trước khi đổi dòng thành `credited`, theo kỳ chứa `created_at` của giao dịch:
  trước = tổng `credited` trong kỳ (chưa tính giao dịch này), sau = trước + số tiền. Mọi mốc có `trước < mốc ≤ sau` được
  gửi, mốc nhỏ trước, mỗi mốc một thư.
- Thư có khoá chống trùng `donate_ms:<khoá kỳ>:<mốc>` theo nhân vật ([mail.md](mail.md)): gửi lại, webhook báo lại hay
  hai giao dịch cùng vượt một mốc không trả hai lần, kể cả khi người chơi đã xoá thư. Mỗi lần gửi ghi một dòng
  `donate_milestones` (`username`, `character_id`, `period` = khoá kỳ, `amount`, `kim`, `items` JSON, `tx_id`,
  `created_at`; không trùng `(username, period, amount)`), chỉ để trang quản trị xem.
- Gửi thư mốc lỗi thì dòng giao dịch thành `failed` như lỗi thư cảm ơn; Gửi lại chạy lại cả hai (thư đã gửi không gửi
  lần hai, Kim đã cộng thẳng thì dòng đã `credited`).
- Tài khoản đã quá mốc trước khi thêm mốc thì không nhận mốc đó (không có giao dịch nào "vượt"). Đổi `period` thì khoá
  kỳ đổi: người đã nhận theo kỳ cũ có thể nhận lại theo kỳ mới.
- Mốc dùng cài đặt đang chạy lúc gửi quà, không phải lúc giao dịch tới.

### Một giao dịch một lúc

Tính Kim (đợt lần đầu đọc các giao dịch đã ghi) và mốc (đọc tổng đã gửi quà) cần thấy các giao dịch trước của cùng tài
khoản. `game_server::donate::gate()` là khoá chung trong process: webhook giữ từ lúc tính Kim tới khi gửi quà xong từng
giao dịch, Gán và Gửi lại của trang quản trị cũng vậy (`quote_for` và `credit` đòi có `Gate`). Hai giao dịch cùng tài
khoản tới cùng lúc vì thế không cùng ăn đợt lần đầu và không bỏ sót mốc.

## Nút Nạp Kim trong game

[chủ game 14/12, đổi 24/12] Nút tròn Nạp Kim cạnh nút Thư trên HUD (và mục Nạp Kim trong Menu); bấm thì mở cửa sổ Nạp Kim ngay trong
game: chọn số tiền (mỗi mức ghi số Kim nhận được, mức có tặng thêm mang nhãn "+N%") hay tự nhập (số Kim hiện ngay dưới ô), mã VietQR,
số tài khoản và nội dung chuyển khoản kèm nút Chép; dưới mã ghi "Nhận N Kim" (có % thêm thì ghi kèm), lời trên cùng ghi đợt khuyến mại
đang được hay tỉ lệ `1.000 đ = N Kim` và các bậc thưởng. Tiền tới thì webhook ghi nhận.

- `[donate.game_button]` bật riêng `android`, `ios`, `pc` (Windows, macOS), mặc định tắt. Sửa ở Donate › Cài đặt › Nhận tiền của
  trang quản trị. Cấu hình lưu trước 14/12 không có mục này vẫn đọc được (coi như tắt hết).
- Nút chỉ hiện khi donate đang mở (`DonateRules::open`: `enabled` và có ngân hàng, như `/donate/config`).
- Gói S2C 261 DonateButton: `u8 nền tảng đang hiện nút` (`DonateRules::button_mask`: bit 0 Android, 1 iOS, 2 máy tính). Server gửi
  lúc vào game khi khác 0, và cho mọi người online mỗi lần quản trị lưu khoá `donate` (0 là ẩn). Client chọn bit theo bản đang chạy;
  chưa nhận gói thì ẩn. Không đổi giao thức: client cũ bỏ qua gói, client mới với server cũ không có nút.
- Gói C2S 261 DonateInfo (rỗng) → S2C 262 DonateInfo: ngân hàng, nội dung đã điền tên tài khoản, mức tối thiểu, bước, tối đa, các mức
  gợi ý, rồi đuôi Kim: `u32 kim_per_thousand, u8 n × {u64 min_amount, u16 percent}` (bậc thưởng), `u16 %, str tên` của đợt khuyến mại
  tài khoản đang được lúc hỏi (`donate::best_promo`, bỏ đợt `first_only` đã nạp trong đợt; 0 và rỗng khi không có). Client tính Kim như
  `quote` (mức cao hơn giữa bậc và đợt, không cộng dồn); số thật vẫn tính lúc tiền tới. Đuôi thêm sau, không đổi giao thức: client cũ bỏ
  qua byte thừa, client mới gặp server cũ (không có đuôi) thì không ghi Kim. Donate đang đóng thì chỉ `u8 0`. Client hỏi mỗi lần mở cửa sổ, và hỏi lại khi nhận DonateButton lúc đang mở (quản trị vừa lưu),
  nên không giữ số tài khoản cũ. Chỉ hỏi sau khi nhận DonateButton khác 0, nên không gửi gói lạ tới server cũ.
- Lời trong cửa sổ: cách nạp (chuyển đúng số tiền và nội dung, Kim tự cộng sau ít phút), rồi đợt khuyến mại hay tỉ lệ, rồi các bậc
  thưởng có % cao hơn đợt khuyến mại (bậc thấp hơn không bao giờ thắng nên không ghi).
- Mã QR do client tự dựng (`Core/Donate/VietQr.cs`, `QrCode.cs`), không gọi dịch vụ ngoài. Nội dung trong mã bỏ dấu tiếng Việt; server so
  nội dung cũng bỏ dấu.
- Deploy: server, admin, rồi bản game mới. Icon: `ui/btn_donate` (nút tròn), `unclassified/i-donate` (Menu).

## Nội dung chuyển khoản

Mỗi tài khoản một nội dung: mẫu thay `{username}` bằng tên tài khoản (`TNSQ tester_01`). Ngân hàng hay đổi nội dung
(viết hoa, bỏ `_` và `@`, thêm mã giao dịch phía trước, như `MBVCB.123.TNSQ TESTER01.CT tu …`), nên khi đọc
(`memo::Template::capture`):

0. Chuyển từ MoMo (`momo_memo`): MoMo ghi mã giao dịch phía trước và `CHUYEN TIEN OQCH… MOMO<mã>` phía sau; từ 18/12/2026
   các phần này dính liền lời gõ (`162700000001DONATE tester01CHUYEN TIENOQCH…MOMO162700000001…`). Nhận ra đuôi đó bằng
   regex thì chỉ đọc phần nằm giữa mã đầu và đuôi; nội dung khác giữ nguyên.
1. Tách chữ: bỏ dấu (NFD), `đ` → `d`, chữ thường, chỉ giữ `[a-z0-9_]`, còn lại là dấu cách; rồi bỏ `_` trong từng chữ
   (cả mẫu lẫn nội dung, nên mẫu `TNSQ_{username}` vẫn khớp `TNSQTESTER01`).
2. Tìm các chữ phần trước `{username}` của mẫu (`tnsq`) liền nhau trong nội dung; chữ ngay sau là tên. Ngân hàng dính
   tên vào chữ cuối của mẫu (`TNSQTESTER01`) thì phần dính sau là tên.
3. Bỏ `_` khỏi tên rồi tìm tài khoản có `replace(username, '_', '')` trùng. Đúng một tài khoản thì nhận; không có hay
   nhiều tài khoản trùng (vd `ab_c` và `abc`) thì `no_match`, quản trị viên chọn tay.

## Ghi nhận

Mỗi giao dịch ngân hàng là một dòng `donations` (mã giao dịch `tx_id` không trùng). `decide` chọn trạng thái theo
thứ tự:

| Trạng thái | Khi | Người chơi thấy (`/donate/mine`) |
|---|---|---|
| `outgoing` | tiền ra (`type` khác `IN`) | `closed` |
| `failed` | số tiền 0 hay quá 1.000.000.000 (ghi chú `amount=…`, không giữ người nhận), hay gửi Kim/thư lỗi | `processing` |
| `no_match` | nội dung không khớp tài khoản nào | `review` |
| `no_character` | tài khoản chưa tạo nhân vật | `review` |
| `disabled` | ủng hộ đang tắt | `review` |
| `below_min` | dưới `min_amount` | `review` |
| `processing` | đủ điều kiện, đang gửi Kim | `processing` |
| `credited` | đã cộng Kim hay đã gửi thư | `done` |
| `ignored` | quản trị viên bỏ qua | `closed` |

Gửi Kim theo `via_mail` (chủ game chọn 13/12: mặc định `false`, cộng thẳng):

- **Cộng thẳng** (`via_mail = false`): ghi dòng → gửi thư các [mốc tích luỹ](#mốc-tích-luỹ) vừa vượt (trước khi đổi
  dòng, nên tổng trước chưa gồm giao dịch này) → một transaction (`DonateStore::donation_credit_wallet`): khoá dòng nhân
  vật, khoá dòng giao dịch còn `processing`/`failed`, cộng Kim, đổi dòng thành `credited`. Dòng đã đổi thì không cộng,
  nên gửi lại hay webhook báo lại không cộng hai lần. Ghi [lịch sử đồ](admin.md#lịch-sử-trận-và-đồ) nguồn `donate` (tab
  Thu nhập đếm được). Nhân vật đang online nhận Notice "Cảm ơn bạn đã ủng hộ … đồng …! Bạn nhận được N Kim." (có tên đợt
  nếu có) và gói nhân vật mới (`presence::Event::Refresh`, trong trận thì chờ hết trận); offline thì vào game thấy Kim
  đã cộng, không có thư. Ví Kim đầy (`wallet::fits`, tối đa `XU_MAX`) thì không cộng mà gửi thư cảm ơn như dưới, để
  không mất phần vượt.
- **Qua thư** (`via_mail = true`): ghi dòng → gửi thư hệ thống (tiêu đề "Cảm ơn bạn đã ủng hộ", kèm Kim, khoá chống
  trùng `donate:<tx_id>` theo nhân vật, [mail.md](mail.md)) → gửi thư các mốc vừa vượt → đổi dòng
  `processing`/`failed` thành `credited` (đổi có điều kiện, một câu SQL). Nhân vật đang online nhận thư ngay. Thư trùng
  khoá không cộng Kim lần hai.

Người ủng hộ đã nhập [mã giới thiệu](referral.md) thì trước cả hai cách trên, thưởng của người mời và của họ được trao (thư hay cộng thẳng, theo cài đặt của mã giới thiệu).

Quà mốc tích luỹ luôn đi qua thư (có món, túi có thể đầy). Dừng giữa chừng hay webhook báo lại cùng giao dịch thì không
ghi dòng mới; dòng còn `processing`/`failed` được gửi lại cho đúng nhân vật đã ghi. Tiền ra ghi số dương
(`incoming = false`).

## Webhook

`POST /api/v1/donate/webhook/sieuthicode`, ngoài envelope của API công khai (dịch vụ chờ `{status, msg}`):

- Header `signature` phải bằng khoá webhook (so SHA-256 thời gian hằng). Khoá đặt ở trang quản trị (Ủng hộ › Cài đặt ›
  SieuThiCode) dùng trước; chưa đặt thì khoá của biến môi trường `GAME_PUBLIC_DONATE_SECRET`. Không có khoá nào: 503,
  webhook tắt. Sai: 401.
- Khoá đặt ở trang quản trị: 16–200 ký tự ASCII thấy được (không dấu cách, không dấu tiếng Việt). Database chỉ giữ
  SHA-256 và 4 ký tự cuối (bảng `donate_webhook_key`, migration 0064), không giữ khoá gốc; không nằm trong khoá cấu hình
  `donate` (cấu hình có lịch sử, Xuất TOML, ai Xem kinh tế cũng đọc được). Lưu hay xoá có hiệu lực ngay cho webhook tới
  sau, không cần khởi động lại; lúc khởi động `apply_saved` nạp khoá đã lưu. Quên khoá thì đặt khoá mới rồi dán lại vào
  SieuThiCode.
- Thân JSON `{"transactions": [{"transactionID", "description", "amount", "type": "IN"|"OUT"}]}`, tối đa 256 KB,
  500 giao dịch một lần (quá: 413 cả lô, không bỏ ngầm phần sau). Đọc từng giao dịch dễ dãi: trường thiếu, `null` hay
  sai kiểu thành rỗng/0, mã giao dịch dạng số thành chữ. `amount` nhận số nguyên, số thực, chuỗi số hay chuỗi có dấu
  hàng nghìn (`100.000`, `100,000`); chuỗi khác là 0 (`failed`). Giao dịch không có mã thì bỏ qua.
- Trả 200 `{"status": true, "msg": "OK"}`; lỗi database khi ghi giao dịch nào thì 500 để dịch vụ báo lại (giao dịch đã
  ghi không ghi hai lần). Đã ghi mà gửi thư lỗi thì vẫn 200: dòng `failed` chờ quản trị viên gửi lại. Không tính vào
  giới hạn request mỗi phút của web.

Khoá của biến môi trường (dự phòng khi trang quản trị chưa đặt khoá): secret `GAME_PUBLIC_DONATE_SECRET` của GitHub
Actions → file `donate-secret` gửi kèm lần deploy →
`deploy-vps.sh` (`set_donate_secret`) ghi vào `.env` của môi trường (không in giá trị; secret trống thì giữ giá trị đang
có) → `docker-compose.yml` chuyển vào container. Đăng ký webhook ở SieuThiCode trỏ vào
`https://thapnhisuquan.com/api/v1/donate/webhook/sieuthicode`, header `signature` = khoá đang dùng.

## Trang web

Web đã bỏ trang và nút Donate (23/12, chủ game); hai API dưới vẫn còn trên server nhưng web không gọi. Phần mô tả trang bên dưới là
của bản cũ.

| Method, đường dẫn | `data` |
|---|---|
| `GET /api/v1/donate/config` | `{enabled, bank: {name, bin, accountNumber, accountName} \| null, memoTemplate, minAmount, stepAmount, presets}`; `enabled` chỉ đúng khi bật và có ngân hàng |
| `GET /api/v1/donate/mine` (cookie phiên) | `{username, memo, donations: [{id, amount, status, at}]}`, 20 lần gần nhất, chỉ tiền vào; `status` như cột "Người chơi thấy" |

Trang `/donate` dựng ảnh QR qua `img.vietqr.io` từ BIN, số tài khoản, số tiền và `memo`. Web không hiện lịch sử donate
(chủ game chọn 08/12): `donations` chỉ dùng để biết lần đã nhận mà hiện lời cảm ơn (lần mới, lần đang chờ chuyển sang
`done`, hay lần `done` chưa quá 15 phút lúc mở trang). Ô số tiền nhận tới 1.000.000.000 (trên mức đó server ghi `failed`).
Nút Donate (tim đập, vệt sáng): thanh đầu trang (khi đã đăng nhập), dải ở đầu `/tai-khoan`, nút nổi giữa mép phải, dưới Zalo và Facebook (không có ở
`/donate`; chưa đăng nhập thì dẫn sang Đăng nhập rồi quay lại); cả ba chỉ hiện khi `/donate/config` báo `enabled`.

## Trang quản trị

Trang Ủng hộ, ba tab: Giao dịch (cột Kim có thẻ tên đợt khuyến mại), Thống kê, Cài đặt (khoá cấu hình `donate`). Cài
đặt chia bốn tab dùng chung một bản nháp và nút Áp dụng (`?tab=` trên đường dẫn; tab có lỗi hiện số lỗi):

| Tab | Có gì |
|---|---|
| Nhận tiền | bật/tắt, tài khoản nhận tiền, khung SieuThiCode (đường dẫn webhook, khoá đang dùng, sinh và lưu khoá mới, xoá khoá; lưu riêng) |
| Trang web | mẫu nội dung chuyển khoản, số tiền tối thiểu, bước, mức chọn nhanh, khung "Người chơi thấy" |
| Kim & khuyến mại | Kim mỗi 1.000 đ, bậc thưởng, bảng Tính Kim (chọn giờ giao dịch, bật "đã ủng hộ trong đợt chỉ lần đầu" để xem đợt nào được tính), bảng đợt khuyến mại (tên, khoảng giờ Việt Nam, %, chỉ lần đầu, Chưa tới/Đang chạy/Đã hết) |
| Mốc tích luỹ | kỳ tính tổng, bảng mốc (số tiền, Kim, vật phẩm), danh sách quà mốc đã gửi |

| Method, đường dẫn | Quyền | |
|---|---|---|
| `GET /donations?limit&offset&status&pending&incoming&manual&search&from&to` | Xem kinh tế | danh sách mới trước; `pending=true` chỉ dòng cần xem; `incoming=true` chỉ tiền vào, `false` chỉ tiền ra; `manual` chỉ dòng đã gửi quà, `true` do quản trị viên gửi (có `actor`), `false` do server tự gửi; kèm tên trạng thái, số dòng cần xem, webhook bật chưa, đường dẫn webhook, giờ giao dịch cuối |
| `GET /donations/stats?from&to` | Xem kinh tế | hôm nay, tháng này, khoảng chọn (mặc định 30 ngày), cần xem, chuỗi theo ngày (theo tháng khi khoảng > 62 ngày, giờ Việt Nam), 20 người ủng hộ nhiều nhất; chỉ tính `credited` |
| `POST /donations/{id}/assign {username, kim?, note?}` | Sửa kinh tế + Gửi quà | gán dòng `no_match`/`no_character`/`below_min`/`disabled` cho tài khoản (đã có nhân vật) rồi gửi; `kim` bỏ trống thì tính theo cấu hình hiện tại ở giờ giao dịch tới (đợt khuyến mại theo `created_at`, ghi cả `bonusPercent` và `promo`); `kim` nhập tay thì không có thưởng tự tính (`bonusPercent` 0, `promo` null) |
| `POST /donations/{id}/retry` | Sửa kinh tế + Gửi quà | gửi lại dòng `processing`/`failed` có nhân vật và số tiền > 0 |
| `POST /donations/{id}/ignore {note?}` | Sửa kinh tế | bỏ qua dòng chọn người nhận được, hay dòng `failed` chưa có nhân vật; `failed` đã có nhân vật thì 409 (thư có thể đã tới, bấm Gửi lại) |
| `GET /donations/milestones?limit&offset` | Xem kinh tế | quà mốc đã gửi, mới trước: `{items: [{id, username, characterId, period, amount, kim, items, txId, at}], total, limit, offset}`; `limit` mặc định 20, tối đa 200 |
| `GET /donations/webhook-key` | Xem kinh tế | `{active, source: "admin"\|"env"\|null, hint, updatedAt, updatedBy, env, path, keyMin, keyMax}`; không có khoá gốc |
| `PUT /donations/webhook-key {secret}` | Sửa kinh tế + Gửi quà | đặt khoá (bỏ dấu cách hai đầu); `null` hay rỗng thì xoá, về khoá của biến môi trường nếu có; khoá sai 400. Ai có khoá là báo được tiền vào (gửi Kim), nên cần quyền Gửi quà |

Mỗi thao tác ghi nhật ký quản trị (`donation.assign`, `donation.retry`, `donation.ignore`, `donation.webhook_key`; khoá
webhook chỉ ghi 4 ký tự cuối). Hai người cùng gán một
dòng thì một người nhận 409.

## Test

- `crates/core/src/donate/tests.rs`: mẫu nội dung, tách tên qua nhiều kiểu ngân hàng, tính Kim và mức thưởng,
  `decide`, kiểm cấu hình, kiểm khoá webhook (độ dài, ký tự) và 4 ký tự cuối; lấy mức cao hơn giữa bậc và đợt (không
  cộng dồn, bằng nhau là bậc, biên giờ), đợt lần đầu, kỳ mốc theo tuần/tháng giờ Việt Nam, vượt nhiều mốc một lần, thư
  mốc (quà, khoá theo kỳ), thư cảm ơn ghi tên đợt, kiểm đợt/mốc sai, cấu hình cũ không có `promos`/`milestones`.
- `tests/donate_http.rs` (bộ nhớ và PostgreSQL với `TEST_DATABASE_URL`): sai chữ ký, nhận và gửi 100.000 đồng, nội
  dung kiểu MBVCB, dưới mức, tiền ra, không khớp, chưa có nhân vật, báo lại cùng lô, web không có chữ `kim`, gán, gửi
  lại, bỏ qua, thống kê; webhook tắt khi chưa có khoá; khoá đặt ở trang quản trị (khoá sai 400, dùng ngay thay khoá của
  biến môi trường, database chỉ có băm, nhật ký không có khoá, khởi động lại vẫn còn, xoá thì về khoá của biến môi
  trường); đợt khuyến mại và mốc (`promos_and_milestones_*`: đợt lần đầu rồi đợt thường, đợt đã hết không tính, vượt mốc
  gửi thư riêng, báo lại không gửi mốc lần hai, danh sách quà mốc, gán tay tính đợt theo giờ giao dịch, hai giao dịch
  cùng lô).
- `admin/src/lib/donate.test.ts`: `quote` có đợt (chép server), `crossed`, lỗi theo tab.
