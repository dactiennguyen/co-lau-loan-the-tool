# Cài đặt trang web

Những gì người chơi thấy trên trang web của game (`web/`) mà quản trị đổi được lúc chạy, không cần build lại web [project
đặt]: có Đăng nhập, Đăng ký không; có mục tải game không; link tải từng nền tảng; link Zalo, Facebook, Telegram, TikTok ở thanh Cộng đồng ghim trên đầu trang; một
hộp thông báo nổi giữa màn hình khi vào trang chủ (ví dụ "OPEN BETA", "Mở cửa lúc 12h ngày 27/12"); hai mốc đếm ngược ở đầu
trang chủ (ví dụ Open Test, Open Alpha).

Luật thuần ở `crates/core/src/site/` (`config.rs` khoá `[site]` và kiểm link, `tests.rs`); API cho web ở
`crates/public/src/site.rs`; câu báo khi đóng ở `crates/i18n/locales/accounts/vi.toml` (`web.login_closed`,
`web.register_closed`). Test qua HTTP thật: `tests/site_http.rs`.

## Cấu hình

`[site]` của `data/world.toml`, sửa lúc chạy bằng khoá `site` của trang quản trị (menu Hệ thống › Trang web; quyền theo nhóm Lệnh):

| Khoá | world.toml | Nghĩa |
|---|---|---|
| `login` | `false` | `false`: trang web ẩn Đăng nhập, `POST /account/login` trả 403 "Đăng nhập trên web đang tạm đóng". Phiên đã đăng nhập vẫn dùng tới khi hết hạn (xem tài khoản, đổi mật khẩu). Đăng nhập trong game không đổi |
| `register` | `false` | `false`: trang web ẩn Đăng ký, `POST /account/register` trả 403 "Đăng ký trên web đang tạm đóng". Đăng ký trong game không theo công tắc này (chặn đăng ký trong game: [register-guard.md](register-guard.md)) |
| `downloads` | `false` | `false`: trang web ẩn mọi nút tải game; phần Tải game cuối trang chủ chỉ còn lời báo tạm đóng |
| `android_url`, `ios_url`, `pc_url`, `mac_url` | trống | Link nút tải của từng nền tảng. Trống: nút đó ghi "Sắp ra mắt" và không bấm được. Trang web không còn lấy link tải từ biến `NEXT_PUBLIC_*` lúc build |
| `android_show`, `ios_show`, `pc_show`, `mac_show` | `true` | Công tắc riêng từng nền tảng (thêm 26/12). `false`: API trả link nền tảng đó trống nên nút ghi "Sắp ra mắt", link vẫn giữ trong cấu hình. Bản `site` lưu trước khi có ô này coi như bật. `downloads` tắt thì ẩn hết, bất kể bốn ô này |
| `zalo_show`, `facebook_show`, `telegram_show`, `tiktok_show` | `false` | `false`: trang web không hiện kênh đó ở đâu cả (thanh Cộng đồng ghim, chân trang, nút "Vào nhóm Zalo") |
| `zalo_url`, `facebook_url`, `telegram_url`, `tiktok_url` | link nhóm Zalo và trang Facebook của game; Telegram, TikTok trống | Trống: kênh vẫn hiện nhưng mờ đi, ghi "Sắp ra mắt", không bấm được (trên điện thoại bấm vào thì hiện dòng "… sắp ra mắt"). Nút "Vào nhóm Zalo" (hộp thông báo, sau khi đăng ký, trang quên mật khẩu) và danh sách liên hệ của trang chính sách chỉ dùng kênh đã có link |
| `notice_show` | `true` | Hiện hộp thông báo (modal) khi người chơi vào trang chủ |
| `notice_title` | `OPEN BETA` | Tiêu đề lớn của hộp, tối đa 60 ký tự. Trống hay chỉ có khoảng trắng thì hộp không hiện |
| `notice_text` | `Mở cửa lúc 12h ngày 27/12` | Lời dưới tiêu đề: một đoạn, tối đa 300 ký tự; trống được |
| `notice_url` | trống | Nút chính của hộp ("Xem chi tiết") mở link này ở tab mới. Trống: nút chính là "Vào nhóm Zalo" khi nhóm đang hiện và có link, không thì hộp chỉ có nút Đóng |
| `countdown1_show`, `countdown2_show` | `false` | Hiện mốc đếm ngược thứ nhất, thứ hai ở đầu trang chủ. Bật một hay cả hai |
| `countdown1_title`, `countdown2_title` | `Open Test`, `Open Alpha` | Tên mốc, tối đa 30 ký tự, một dòng. Bật mốc thì phải có tên |
| `countdown1_at`, `countdown2_at` | trống | Giờ mở **theo giờ Việt Nam**, dạng `2026-12-27T12:00` (năm từ 2000, ngày có thật). Bật mốc thì phải có giờ. API trả giây Unix |

Trước ngày mở cửa (24/12, chủ game) world.toml tắt đăng nhập, đăng ký, nút tải và cả bốn kênh cộng đồng: web production chạy lần đầu
chỉ hiện hộp thông báo. Mở lại ở trang quản trị. Dev đã lưu bản riêng của khoá `site` (vẫn mở hết).

Kênh TikTok thêm ngày 25/12. Khi `[site]` hay bản `site` đã lưu không có ô `tiktok_show`, kênh này **ẩn**. Ba kênh cũ thì
ngược lại, thiếu ô là hiện. Nhờ vậy bản đã lưu trước ngày đó (dev, production) không tự hiện thêm kênh TikTok "Sắp ra mắt".

Không khai `[site]` (bản test): mọi thứ mở, mọi link trống, không có thông báo, không đếm ngược.

`problems` từ chối:

- link không trống mà không bắt đầu bằng `https://`, không có tên trang, có khoảng trắng, ký tự điều khiển, dấu nháy kép,
  `<`, `>`, `\`, có `@` trong tên trang, hay dài quá 300 ký tự. Trang web đặt link vào `href`, nên `http:`, `javascript:`,
  `data:` đều không nhận; trang web kiểm lại một lần nữa (`safeUrl` của `web/src/lib/site.ts`);
- `notice_title` dài quá 60 ký tự, `notice_text` dài quá 300 ký tự, hay một trong hai có xuống dòng;
- `notice_show = true` mà `notice_title` trống;
- tên mốc đếm ngược dài quá 30 ký tự hay có xuống dòng; giờ mở không trống mà sai dạng; mốc bật mà thiếu tên hay giờ.

## API cho trang web

`GET /api/v1/site` (không cần đăng nhập, [public-api.md](public-api.md#cài-đặt-trang-web)):

```json
{
  "login": true, "register": true, "downloads": true,
  "androidUrl": "", "iosUrl": "", "pcUrl": "", "macUrl": "",
  "zalo": { "show": true, "url": "https://zalo.me/g/…" },
  "facebook": { "show": true, "url": "https://www.facebook.com/…" },
  "telegram": { "show": true, "url": "" },
  "tiktok": { "show": false, "url": "" },
  "notice": { "title": "OPEN BETA", "text": "Mở cửa lúc 12h ngày 27/12", "url": "" },
  "countdowns": [{ "title": "Open Test", "at": 1798347600 }, { "title": "Open Alpha", "at": 1798952400 }]
}
```

`notice` là `null` khi tắt hay chưa có tiêu đề. `countdowns` chỉ có mốc đang bật, giờ mở (`at`, giây Unix) tăng dần; mốc đã
qua giờ vẫn có trong danh sách (trang web so với giờ máy người xem rồi tự ẩn), để không phụ thuộc lúc Next làm mới cache. Handler đọc catalog đang chạy trong bộ nhớ (không hỏi database), nên bản sửa ở
trang quản trị có ngay ở lần gọi sau.

## Thanh Cộng đồng trên web

`web/src/components/CommunityPin.tsx`, ở mọi trang: thanh cố định góc trên phải, cuộn trang vẫn ở đó. Máy tính và máy tính
bảng: chữ "Cộng đồng" rồi từng kênh có biểu tượng và tên ("Zalo", "Facebook", "Telegram", "TikTok"; chưa có link thì "Sắp ra mắt").
Điện thoại: chỉ các ô biểu tượng 44 px (38 px khi màn hẹp hơn 340 px) (tấm tên game góc trái xếp hai dòng để không chạm thanh). Quản trị ẩn cả bốn kênh thì
không có thanh.

## Hộp thông báo trên web

`web/src/components/NoticeModal.tsx`, chỉ ở trang chủ: trang hiện xong chừng một giây thì hộp mở giữa màn hình (tranh trại
đêm, huy hiệu, chữ "Thông báo", tiêu đề, lời, nút chính, nút Đóng). Hộp hiện mỗi lần vào trang chủ: tải lại trang (F5), mở
tab mới hay từ trang khác quay về đều hiện lại (chủ game đổi 25/12; trước đó mỗi tab chỉ hiện một lần). Đóng bằng
nút Đóng, nút X, Esc hay bấm ra ngoài; khi hộp mở, trang phía sau không cuộn và phím Tab chỉ đi trong hộp.

## Đếm ngược trên web

`web/src/components/Countdown.tsx`, ở trang chủ, dưới tên game và khẩu hiệu: mỗi mốc một thẻ giấy viền mực (nhãn cờ tên mốc,
giờ mở theo giờ Việt Nam dạng `12:00 · 27/12/2026`, bốn ô Ngày / Giờ / Phút / Giây chạy từng giây). Mốc gần nhất thẻ to, cờ
đỏ; mốc sau thẻ nhỏ hơn, cờ xanh đậm. Tới giờ mở thì mốc tự biến mất (kể cả khi trang đang mở); không còn mốc nào thì không
có khối đếm ngược. Trang dựng ở server ghi "--" trong các ô, trình duyệt điền số ngay khi trang chạy (giờ lấy ở máy người xem).
Hộp thông báo vẫn hiện như cũ, nằm đè lên trên.

## Cache

- **API**: response mang `Cache-Control: public, max-age=30` (`SITE_CACHE_SECS`); mọi đường dẫn khác của API công khai vẫn
  `no-store`.
- **Trang web**: Next đọc API ở phía server (`getSite` của `web/src/lib/siteServer.ts`, `use cache`), mọi trang dùng chung một
  bản; quá 30 giây thì lượt xem kế tiếp vẫn nhận bản cũ ngay và Next làm mới ở nền. Vì vậy bản sửa lên web sau khoảng nửa
  phút, và game-server chỉ nhận vài lần hỏi mỗi phút dù trang có bao nhiêu lượt xem. Tab đang mở sẵn giữ trang cũ tối đa 5
  phút khi bấm chuyển trang trong web; tải lại trang thì thấy ngay.
- API tắt hay trả lỗi (kể cả lúc `next build`): trang web dùng bản mặc định (mọi thứ mở, nút tải nào cũng ghi "Sắp ra
  mắt", Zalo và Facebook dùng link dự phòng trong `web/src/lib/game.ts`, Telegram ghi "Sắp ra mắt", TikTok ẩn, không thông báo) và 30 giây sau thử lại.
- Mỗi trang được dựng sẵn lúc `next build` với bản mặc định (lúc đó chưa có game-server) và chỉ làm mới khi có lượt xem.
  Kiểm tra sức khoẻ của container web (`web/Dockerfile`) gọi mọi trang 10 giây một lần, nên sau khi container lên chừng nửa
  phút mọi trang đã theo cài đặt của quản trị, và trang ít người xem cũng không bị cũ.
- Công tắc `login`, `register` không phụ thuộc cache: API từ chối ngay sau khi quản trị bấm Áp dụng, kể cả khi trang web
  còn vẽ form cũ.

## Trang quản trị

**Hệ thống › Trang web** (`/site`, `admin/src/pages/site/SitePage.tsx`): năm tab Tài khoản, Tải game, Cộng đồng (Zalo, Facebook, Telegram, TikTok), Thông
báo (có xem trước), Đếm ngược (hai mốc: công tắc, tên, ô chọn giờ theo giờ Việt Nam; mốc bật mà đã qua giờ có nhãn "Đã qua giờ"); tab có ô lỗi hiện số lỗi, tab đang mở nằm trong link (`?tab=`); ô link báo lỗi ngay dưới ô theo đúng luật của server. Lưu, lịch sử, quay lại bản cũ, Xuất
TOML như mọi mục cấu hình ([admin.md](admin.md#cấu-hình)).

## Deploy

Server trước, web sau (web cũ không gọi API này; web mới gặp server cũ thì nhận 404 và dùng bản mặc định). Container web
cần `PUBLIC_API_UPSTREAM` lúc chạy (`docker-compose.yml` đã đặt `http://game-server:7781` cho cả dev và production).
