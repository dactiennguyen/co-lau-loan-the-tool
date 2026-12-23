# Web giới thiệu Anh Hùng Loạn Thế

Trang giới thiệu một trang (Next.js 16, App Router, Tailwind 4). Ý tưởng, giọng văn, bảng màu và đặc tả ảnh: [CONCEPT.md](CONCEPT.md)
(do Codex viết từ assets của game).

```bash
npm install
npm run dev        # http://localhost:3000
npm run build && npm start
```

Biến môi trường (đều không bắt buộc):

| Biến | Dùng cho |
|---|---|
| `NEXT_PUBLIC_IOS_URL` | link nút iOS; không đặt thì dùng link TestFlight mặc định `IOS_URL` trong `src/lib/game.ts` (https://testflight.apple.com/join/CYZF2RXP); `none` thì nút ghi "Sắp ra mắt" |
| `NEXT_PUBLIC_ANDROID_URL` | link nút Google Play (trống thì dùng `NEXT_PUBLIC_DOWNLOAD_URL` nếu có) |
| `NEXT_PUBLIC_PC_URL` | link nút Windows PC |
| `NEXT_PUBLIC_MAC_URL` | link nút macOS |
| `NEXT_PUBLIC_ZALO_URL` | link nhóm Zalo (kênh cộng đồng chính); trống thì dùng link mặc định trong `src/lib/game.ts` |
| `NEXT_PUBLIC_FACEBOOK_URL` | link trang Facebook; trống thì dùng link mặc định trong `src/lib/game.ts` |
| `NEXT_PUBLIC_CONTACT_EMAIL` | email liên hệ trên trang `/chinh-sach-rieng-tu` và `/chinh-sach-rieng-tu/cam-nang` (chính sách của app Cẩm nang, link trên Google Play); trống thì trang chỉ ghi các kênh cộng đồng có link |
| `NEXT_PUBLIC_SITE_URL` | địa chỉ trang (ví dụ `https://anhhungloanthe.com`), để ảnh chia sẻ Open Graph có URL tuyệt đối |
| `PUBLIC_API_UPSTREAM` | nơi `next.config.ts` chuyển `/api/:path*` tới (API công khai của game-server). `npm run dev` mặc định `http://127.0.0.1:7781`; bản build chỉ chuyển khi đặt biến lúc build (trên máy chủ Caddy chuyển `/api/*` thẳng tới server, không qua Next) |

Nút "Nhận mã quà" ở hero dẫn tới nhóm Zalo, nếu chưa có thì tới link cộng đồng đầu tiên có, chưa có link nào thì tới câu hỏi về mã quà ở phần Hỏi đáp. Nút tải chưa có link thì ghi "Sắp ra mắt" và không bấm được; ô mạng xã hội chưa có link thì mờ đi. Biến `NEXT_PUBLIC_*` được nhúng lúc `npm run build`, đổi link phải build lại.

Zalo và Facebook còn có nút nổi cố định giữa mép phải (theo chiều cao màn hình) trên mọi trang (`FloatingSocial.tsx`, Zalo trên cùng, to hơn, có vòng sóng); thanh trên không còn ô Zalo. Trang chủ mời vào nhóm Zalo bằng một hộp (`ZaloInvite.tsx`) hiện sau 1,2 s: mỗi lần mở trang (tab) một lần (`sessionStorage`), đã bấm "Vào nhóm Zalo" thì không hiện nữa (`localStorage`); đóng bằng Để sau, X, Esc hay bấm ra ngoài.

## Đăng ký, đăng nhập, tài khoản

Các trang gọi API công khai của game-server cùng tên miền (`/api/v1/...`, chi tiết ở
[game-server/docs/rules/public-api.md](../game-server/docs/rules/public-api.md)):

| Trang | Làm gì |
|---|---|
| `/dang-ky` (`RegisterForm.tsx`) | 6 ô như form trong game; kiểm trước trên trình duyệt bằng `src/lib/account.ts` (cùng luật, cùng câu báo với `game-server/crates/core/src/rules/`, đổi luật thì đổi cả hai), lỗi server tô đúng ô (`details.field`); xong thì hiện nút tải game, Đăng nhập trên web và nhóm Zalo |
| `/dang-nhap` (`LoginForm.tsx`) | tên + mật khẩu như trong game; server đặt cookie phiên HttpOnly (`Path=/api`, 7 ngày), trang không đọc được; xong thì sang `/tai-khoan` |
| `/quen-mat-khau` (`ForgotForm.tsx`) | hỏi `GET /api/v1/account/forgot` (`enabled`), tắt hay không hỏi được thì chỉ báo "Chức năng quên mật khẩu đang tắt, hãy liên hệ quản trị viên" (kèm Thử lại khi lỗi mạng, nút Zalo, về Đăng nhập). Bước 1: tên đăng nhập → `POST /account/forgot`, server gửi mã 6 số tới Gmail của tài khoản nhưng trả lời như nhau dù tên có tài khoản hay không (không lộ tài khoản, Gmail), nên trang báo "Nếu tài khoản {tên} có Gmail đã đăng ký, mã 6 số đã được gửi tới Gmail đó. Mã có hạn 15 phút." Bước 2 (cùng trang): mã 6 số (bàn phím số, `one-time-code`), mật khẩu mới + nhập lại (cùng luật `checkPassword`/`checkConfirm` với form đăng ký) → `POST /account/reset`; lỗi có `details.field` (`code`/`password`/`confirm`) hiện dưới ô, còn lại ở trên nút. Nút Gửi lại mã khoá và đếm ngược theo `resendAfter` (429 thì theo header `Retry-After`: IP xin mã quá 5 lần mỗi giờ); 503 chuyển sang lời báo tắt. Xong thì báo đã đổi + nút Đăng nhập (mật khẩu cũ và phiên web cũ của tài khoản hết hiệu lực). Form Đăng nhập có link "Quên mật khẩu?" tới đây. Hàm gọi API ở `src/lib/session.ts` (`getForgotStatus`, `requestResetCode`, `resetPassword`) |
| `/tai-khoan` (`AccountView.tsx`, `noindex`) | đọc `/api/v1/account/me`: thông tin tài khoản, nhân vật (cấp, hệ, tiền, bản đồ, đang trong game); 401 thì sang `/dang-nhap`; nút Đăng xuất; dải Donate ở đầu trang (lời mời + nút tới `/donate`, ẩn khi donate tắt); thẻ Gmail (`GmailCard.tsx`): Gmail đầy đủ + nhãn Đã/Chưa xác minh, nút Gửi mã xác minh → nhập mã (`POST /account/verify/send`, `/account/verify`, chỉ khi `verifyOn`), nút Đổi Gmail → Gmail mới + mật khẩu hiện tại → mã gửi tới Gmail mới → xác nhận (`POST /account/email/send`, `/account/email`; ẩn khi `emailChangeOn` tắt, chờ `emailChangeWait` giờ sau lần xác minh hay đổi gần nhất). Luật: `game-server/docs/rules/verify.md#trên-web`; khung Đổi mật khẩu (`ChangePasswordForm.tsx`) |
| `/donate` (`DonateView.tsx`, `noindex`) | Donate: đọc `/api/v1/donate/config` và `/donate/mine`; chọn số tiền (mức gợi ý hay số khác), mã VietQR (`img.vietqr.io`, `.svg` vì `.png` chuyển hướng không có CORS) có sẵn số tiền + nội dung chuyển khoản của tài khoản, nút Chép, Lưu ảnh QR; hiện mã thì hỏi lại `/mine` mỗi 5 s trong 10 phút (thẻ ẩn thì dừng, mở lại thì hỏi ngay), lần mới hay lần đang chờ chuyển sang "Đã nhận" thì hiện lời cảm ơn (mở trang khi lần vừa nhận chưa quá 15 phút cũng cảm ơn; đã cảm ơn thì nhớ trong `sessionStorage`). Số tiền 1 tỉ trở xuống; mức gợi ý không cần là bội của bước. Không hiện lịch sử donate. Chưa đăng nhập thì sang `/dang-nhap?next=/donate`; tắt thì báo "Donate chưa mở". Trang chỉ gọi là donate, không nhắc tiền trong game |

Thanh trên cùng hiện "Đăng nhập" + "Đăng ký", đã đăng nhập thì "Donate" + "Tài khoản". Nút nổi mép phải có thêm
Donate (dưới Zalo, Facebook; không hiện ở chính `/donate`; chưa đăng nhập thì dẫn sang `/dang-nhap?next=/donate`). Nút Donate ở thanh trên, nút nổi và dải ở `/tai-khoan` chỉ hiện khi
donate đang mở (`useDonateOpen.ts`: `/donate/config` gọi một lần cho cả trang). Nút Donate (`DonateButton.tsx`) và nút nổi có tim
đập, vệt sáng lướt qua (tắt khi giảm chuyển động). `/dang-nhap?next=…` xong thì về `next` (chỉ đường tương đối cùng trang, kiểm cả
kết quả sau khi gộp `.`/`..`, `safeNext` trong
`src/lib/session.ts`), không có thì về `/tai-khoan`. Trang vẫn tĩnh: chỉ khi trình duyệt có cờ
`ahlt_logged_in` (localStorage, không bí mật, `src/lib/session.ts`) mới gọi `/me` sau khi tải.

Chạy thử trên máy: server có API công khai và khoá phiên (game-server/README.md mục "Server"), rồi `npm run dev`
(chuyển `/api/*` vào `127.0.0.1:7781`). Server không đặt `GAME_PUBLIC_SESSION_SECRET` thì đăng ký vẫn được, đăng nhập
báo "Đăng nhập trên web chưa được bật". Mở trang bằng `http://localhost` hay `http://127.0.0.1` (cookie có `Secure`);
địa chỉ khác bằng http thì server cần `GAME_PUBLIC_COOKIE_SECURE=0`.

## Docker và deploy

`web/Dockerfile` (Alpine; image chạy bỏ npm và các bản sharp không phải musl cho nhẹ) có hai target: `development` (`next dev`, cổng 3000) và `production` (mặc định: build với
`NEXT_STANDALONE=1` để `next.config.ts` bật `output: "standalone"`, chạy `node server.js`, có healthcheck). Biến
`NEXT_PUBLIC_*` ở trên truyền bằng `--build-arg`:

```bash
docker build --build-arg NEXT_PUBLIC_SITE_URL=https://anhhungloanthe.com -t ahlt-web web
docker compose --env-file .env.development up -d --build --watch web   # ở gốc repo: next dev, sửa src/ tự tải lại
```

CI (`.github/workflows/game-server.yml`, game-server/README.md mục "CI/CD") build image `ahlt-web` mỗi lần push `main`:
tag `latest` cho https://anhhungloanthe.com và `dev` cho https://dev.anhhungloanthe.com (cùng target production, khác
`NEXT_PUBLIC_SITE_URL` và nút tải), rồi deploy lên máy chủ. Web dev tải bản game `-Dev` ở release `game-dev` của repo này
(link cố định, [games/README.md](../games/README.md) mục "Build trên CI"), nút iOS ghi "Sắp ra mắt". Ở web production, các link nút tải và
mạng xã hội lấy từ biến của repo GitHub (Settings ›
Secrets and variables › Actions › Variables) cùng tên `NEXT_PUBLIC_*`; đổi biến thì chạy lại workflow (Run workflow).

## Hình ảnh

- `public/game/`: chép từ `game-assets/` (quyền sở hữu: `game-assets/LICENSE.txt`): hang băng (phần Boss), ảnh nữ hiệp (phần Tải game), viên kim cương `chess_piece_*` (bàn chơi thử), icon giao diện.
- `public/game/mobs/`: dải khung quái do `node scripts/sprite-strips.mjs` cắt từ `game-assets/mobs` (dò khung theo vùng
  trong suốt, đặt chân cùng một chỗ); số khung và kích thước ô ghi trong `src/lib/game.ts` (`MOBS`).
- `public/art/`: ảnh Codex vẽ theo phong cách assets. `hero-game.png` (ngang) và `hero-game-portrait.png` (dọc): bình minh
  nơi sơn môn với bảy nhân vật của game (ghép từ sprite thân, mặt, tóc/mũ, áo, vũ khí trong `game-assets/characters`
  rồi đưa Codex vẽ lại; mã từng lớp ghi ở CONCEPT.md mục 7), dùng cho hero. Các nền còn lại (đêm thành, ba miền Hỏa / Lôi / Thủy, làng ban
  ngày) không chữ, không nhân vật. Tiêu đề luôn là chữ HTML.
- `public/art/game-icon.png`: icon của game, 512 px đã bo góc (từ `design/app-icon/app-icon-1024.png`), dùng ở thanh trên và giữa hero.
- `scripts/compose-character.mjs`: ghép một nhân vật từ các lớp sprite trong `game-assets/characters` (ví dụ ở đầu file).
- Biểu tượng nút tải, mạng xã hội và nhãn tuổi là SVG tự vẽ trong `src/components/InfoIcons.tsx`.

## Nội dung

Game miễn phí, phi thương mại: nhãn ở hero, phần Cam kết (`PLEDGES`), cảnh báo lừa đảo và Hỏi đáp (`FAQ`) ở
`src/lib/game.ts`, giao diện ở `src/components/FreePlay.tsx`. Nội dung bám đúng server: không có cổng nạp, Kim chỉ đến qua
thư quà (mã quà tặng, thư ban quản trị), Phúc lợi tặng Xu khóa và vật phẩm.

Số liệu (13 vùng đất, 82 loại quái, 44 nhiệm vụ chính, 326 vật phẩm, 13 boss bản đồ) và mô tả ba hệ lấy từ
`game-server/data/world.toml` và `game-server/docs/rules/`; sửa ở `src/lib/game.ts`. Thẻ quái chỉ ghi vai trò tả theo hình
vì chưa nối được mã hình với tên quái.
