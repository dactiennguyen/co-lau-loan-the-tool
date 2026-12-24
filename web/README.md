# Web giới thiệu Thập Nhị Sứ Quân

Trang giới thiệu một trang (Next.js 16, App Router, Tailwind 4) của game Thập Nhị Sứ Quân. Ý tưởng,
giọng văn, bảng màu, cách vẽ khung và đặc tả tranh: [CONCEPT.md](CONCEPT.md). Tên miền `thapnhisuquan.com`; image Docker
là `tnsq-web`, các khoá lưu trên trình duyệt là `tnsq_*`.

Trang chủ chỉ giới thiệu game: hero (chỉ có tên game và một dòng khẩu hiệu), dải tải game, Giới thiệu, Sứ quân (kèm mười hai lá cờ mang tên mười hai châu), Ba hệ,
Tính năng, Hỏi đáp, Tải game. Không có số liệu, bản đồ, quái hay bàn chơi thử; không có nút nổi Zalo / Facebook, không có trang hay nút Donate và không có hộp mời vào nhóm Zalo
(link cộng đồng nằm ở phần Tải game và chân trang). Chữ trên trang viết mới, không dùng lại câu của web cũ.

Điều hướng (`src/components/SiteNav.tsx`, dùng ở mọi trang): màn từ 1100 px là một cột dọc cố định ở mép trái (tên game, mục
lục, Đăng nhập / Đăng ký hay Tài khoản, Tải game); màn hẹp hơn là một thanh cố định ở đáy (Trang chủ, Mục lục, Tải
game, Hỏi đáp, Đăng nhập hay Tài khoản), "Mục lục" mở bảng các phần, và một tấm tên game ở góc trên trái. Ở trang khác trang
chủ, các mục dẫn về `/#...`.

Kiểu dáng chia hai file: `src/app/globals.css` (bảng màu, nút, điều hướng, các phần của trang chủ, khung trang tài khoản và
pháp lý) và `src/app/components.css` (các khối chức năng: nút tải, ô mạng xã hội, form, thẻ tài khoản). Các
trang tài khoản và pháp lý (`AuthShell.tsx`, `LegalPage.tsx`) có một dải tranh mang tiêu đề, nội dung nằm trên nền giấy
(`.sheet-body`): ở đó `components.css` nhận bộ màu nền sáng qua các biến `--surface`, `--hair`, `--bad`, `--good`.

```bash
npm install
npm run dev        # http://localhost:3000
npm run build && npm start
```

Biến môi trường (đều không bắt buộc):

| Biến | Dùng cho |
|---|---|
| `NEXT_PUBLIC_IOS_URL` | link nút iOS; không đặt thì dùng `IOS_URL` trong `src/lib/game.ts` (đang trống: chưa có app iOS của bundle id mới); trống hay `none` thì nút ghi "Sắp ra mắt" |
| `NEXT_PUBLIC_ANDROID_URL` | link nút Google Play (trống thì dùng `NEXT_PUBLIC_DOWNLOAD_URL` nếu có) |
| `NEXT_PUBLIC_PC_URL` | link nút Windows PC |
| `NEXT_PUBLIC_MAC_URL` | link nút macOS |
| `NEXT_PUBLIC_ZALO_URL` | link nhóm Zalo (kênh cộng đồng chính); trống thì dùng link mặc định trong `src/lib/game.ts` |
| `NEXT_PUBLIC_FACEBOOK_URL` | link trang Facebook; trống thì dùng link mặc định trong `src/lib/game.ts` |
| `NEXT_PUBLIC_CONTACT_EMAIL` | email liên hệ trên trang `/chinh-sach-rieng-tu` và `/chinh-sach-rieng-tu/cam-nang` (chính sách của app Cẩm nang, link trên Google Play); trống thì trang chỉ ghi các kênh cộng đồng có link |
| `NEXT_PUBLIC_SITE_URL` | địa chỉ trang (ví dụ `https://thapnhisuquan.com`), để ảnh chia sẻ Open Graph có URL tuyệt đối |
| `PUBLIC_API_UPSTREAM` | nơi `next.config.ts` chuyển `/api/:path*` tới (API công khai của game-server). `npm run dev` mặc định `http://127.0.0.1:7781`; bản build chỉ chuyển khi đặt biến lúc build (trên máy chủ Caddy chuyển `/api/*` thẳng tới server, không qua Next) |

Nút tải chưa có link thì ghi "Sắp ra mắt" và không bấm được; kênh cộng đồng chưa có link thì không hiện. Biến `NEXT_PUBLIC_*` được nhúng lúc `npm run build`, đổi link phải build lại.

### Cài đặt từ trang quản trị

Quản trị đổi được lúc chạy, không build lại (trang quản trị › Hệ thống › Trang web, `game-server/docs/rules/site.md`): bật tắt Đăng nhập, Đăng ký, mục tải game; link tải Android, iOS, Windows, macOS; hiện hay ẩn và link của nhóm Zalo, trang Facebook; hộp thông báo nổi giữa màn hình khi vào trang chủ (`NoticeModal`, mỗi lần mở trang hiện một lần). Link đặt ở trang quản trị thay link `NEXT_PUBLIC_*`; để trống thì dùng link của bản build.

- `src/lib/siteServer.ts` (`getSite`, `use cache`): server của Next gọi `GET /api/v1/site` tới `PUBLIC_API_UPSTREAM` **lúc chạy** (compose đặt `http://game-server:7781`), giữ bản đọc được 30 giây rồi làm mới ở nền. Không gọi được (lúc build, game-server tắt) thì dùng bản mặc định: mọi thứ mở, link của bản build, không thông báo.
- `src/lib/site.ts`: kiểu `Site`, `siteFrom` (đọc response, link chỉ nhận `https://`), dùng được ở cả server và trình duyệt.
- `src/app/layout.tsx` đưa bản đọc được vào `SiteProvider`; thành phần chạy trong trình duyệt đọc bằng `useSite()` (`SiteNav`, `StoreButtons`, `SocialLinks`, `NoticeModal`, các form), thành phần server gọi thẳng `getSite()` (`GetBar`, `Download`, `Faq`, trang `/dang-nhap`, `/dang-ky`).
- Đóng Đăng nhập hay Đăng ký: trang tương ứng thay form bằng lời báo, các nút dẫn tới đó biến mất; API cũng từ chối (403).


## Đăng ký, đăng nhập, tài khoản

Các trang gọi API công khai của game-server cùng tên miền (`/api/v1/...`, chi tiết ở
[game-server/docs/rules/public-api.md](../game-server/docs/rules/public-api.md)):

| Trang | Làm gì |
|---|---|
| `/dang-ky` (`RegisterForm.tsx`) | 6 ô như form trong game; kiểm trước trên trình duyệt bằng `src/lib/account.ts` (cùng luật, cùng câu báo với `game-server/crates/core/src/rules/`, đổi luật thì đổi cả hai), lỗi server tô đúng ô (`details.field`); xong thì hiện nút tải game, Đăng nhập trên web và nhóm Zalo |
| `/dang-nhap` (`LoginForm.tsx`) | tên + mật khẩu như trong game; server đặt cookie phiên HttpOnly (`Path=/api`, 7 ngày), trang không đọc được; xong thì sang `/tai-khoan` |
| `/quen-mat-khau` (`ForgotForm.tsx`) | hỏi `GET /api/v1/account/forgot` (`enabled`), tắt hay không hỏi được thì chỉ báo "Chức năng quên mật khẩu đang tắt, hãy liên hệ quản trị viên" (kèm Thử lại khi lỗi mạng, nút Zalo, về Đăng nhập). Bước 1: tên đăng nhập → `POST /account/forgot`, server gửi mã 6 số tới Gmail của tài khoản nhưng trả lời như nhau dù tên có tài khoản hay không (không lộ tài khoản, Gmail), nên trang báo "Nếu tài khoản {tên} có Gmail đã đăng ký, mã 6 số đã được gửi tới Gmail đó. Mã có hạn 15 phút." Bước 2 (cùng trang): mã 6 số (bàn phím số, `one-time-code`), mật khẩu mới + nhập lại (cùng luật `checkPassword`/`checkConfirm` với form đăng ký) → `POST /account/reset`; lỗi có `details.field` (`code`/`password`/`confirm`) hiện dưới ô, còn lại ở trên nút. Nút Gửi lại mã khoá và đếm ngược theo `resendAfter` (429 thì theo header `Retry-After`: IP xin mã quá 5 lần mỗi giờ); 503 chuyển sang lời báo tắt. Xong thì báo đã đổi + nút Đăng nhập (mật khẩu cũ và phiên web cũ của tài khoản hết hiệu lực). Form Đăng nhập có link "Quên mật khẩu?" tới đây. Hàm gọi API ở `src/lib/session.ts` (`getForgotStatus`, `requestResetCode`, `resetPassword`) |
| `/tai-khoan` (`AccountView.tsx`, `noindex`) | đọc `/api/v1/account/me`: thông tin tài khoản, nhân vật (cấp, hệ, tiền, bản đồ, đang trong game); 401 thì sang `/dang-nhap`; nút Đăng xuất; thẻ Gmail (`GmailCard.tsx`): Gmail đầy đủ + nhãn Đã/Chưa xác minh, nút Gửi mã xác minh → nhập mã (`POST /account/verify/send`, `/account/verify`, chỉ khi `verifyOn`), nút Đổi Gmail → Gmail mới + mật khẩu hiện tại → mã gửi tới Gmail mới → xác nhận (`POST /account/email/send`, `/account/email`; ẩn khi `emailChangeOn` tắt, chờ `emailChangeWait` giờ sau lần xác minh hay đổi gần nhất). Luật: `game-server/docs/rules/verify.md#trên-web`; khung Đổi mật khẩu (`ChangePasswordForm.tsx`) |
| đường dẫn không có (`src/app/not-found.tsx`) | trang 404 cùng khung với các trang tài khoản, một nút về trang chủ |

Điều hướng hiện "Đăng nhập" + "Đăng ký", đã đăng nhập thì "Tài khoản". Web không có trang Donate (bỏ 23/12 theo chủ game).
`/dang-nhap?next=…` xong thì về `next` (chỉ đường tương đối cùng trang, kiểm cả
kết quả sau khi gộp `.`/`..`, `safeNext` trong
`src/lib/session.ts`), không có thì về `/tai-khoan`. Trang vẫn tĩnh: chỉ khi trình duyệt có cờ
`tnsq_logged_in` (localStorage, không bí mật, `src/lib/session.ts`) mới gọi `/me` sau khi tải.

Chạy thử trên máy: server có API công khai và khoá phiên (game-server/README.md mục "Server"), rồi `npm run dev`
(chuyển `/api/*` vào `127.0.0.1:7781`). Server không đặt `GAME_PUBLIC_SESSION_SECRET` thì đăng ký vẫn được, đăng nhập
báo "Đăng nhập trên web chưa được bật". Mở trang bằng `http://localhost` hay `http://127.0.0.1` (cookie có `Secure`);
địa chỉ khác bằng http thì server cần `GAME_PUBLIC_COOKIE_SECURE=0`.

## Docker và deploy

`web/Dockerfile` (Alpine; image chạy bỏ npm và các bản sharp không phải musl cho nhẹ) có hai target: `development` (`next dev`, cổng 3000) và `production` (mặc định: build với
`NEXT_STANDALONE=1` để `next.config.ts` bật `output: "standalone"`, chạy `node server.js`, có healthcheck). Biến
`NEXT_PUBLIC_*` ở trên truyền bằng `--build-arg`:

```bash
docker build --build-arg NEXT_PUBLIC_SITE_URL=https://thapnhisuquan.com -t tnsq-web web
docker compose --env-file .env.development up -d --build --watch web   # ở gốc repo: next dev, sửa src/ tự tải lại
```

CI (`.github/workflows/game-server.yml`, game-server/README.md mục "CI/CD") build image `tnsq-web` mỗi lần push `main`:
tag `latest` cho https://thapnhisuquan.com và `dev` cho https://dev.thapnhisuquan.com (cùng target production, khác
`NEXT_PUBLIC_SITE_URL` và nút tải), rồi deploy lên máy chủ. Web dev tải bản game `-Dev` ở release `game-dev` của repo công khai
`songlonghatho/tnsq-release` (link cố định, [games/README.md](../games/README.md) mục "Build trên CI"), nút iOS ghi "Sắp ra mắt". Ở web production, các link nút tải và
mạng xã hội lấy từ biến của repo GitHub (Settings ›
Secrets and variables › Actions › Variables) cùng tên `NEXT_PUBLIC_*`; đổi biến thì chạy lại workflow (Run workflow).

## Hình ảnh

- `public/art/`: tranh do Codex (model astra) vẽ riêng cho trang, lưu WebP; đặc tả từng tấm ở [CONCEPT.md](CONCEPT.md) mục 4.
  `hero.webp` (ngang) và `hero-tall.webp` (dọc) có bảy nhân vật của game: ghép từ sprite thân, mặt, tóc/mũ, áo, vũ khí trong
  `game-assets/characters` bằng `scripts/compose-character.mjs` rồi đưa Codex làm mẫu (mã từng lớp ở CONCEPT.md mục 5). Các
  nền `camp`, `night`, `realm-*` không chữ, không nhân vật. `flags.webp` là 12 lá cờ xếp ngang (ô 152 × 260, nền trong
  suốt), `crest.webp` là huy hiệu mặt trống đồng. Tên game và mọi tiêu đề luôn là chữ HTML.
- `public/og.jpg`: ảnh chia sẻ 1200 × 630, ghép từ `hero.webp` và tên game.
- `public/art/game-icon.png`: icon của game, 512 px đã bo góc (từ `design/app-icon/app-icon-1024.png`), dùng ở điều hướng và chân trang.
- `public/game/icons/`: icon giao diện chép từ `game-assets/` (quyền sở hữu: `game-assets/LICENSE.txt`), dùng ở phần Tính
  năng.
- Biểu tượng nút tải, mạng xã hội, nhãn tuổi và thanh đáy là SVG tự vẽ (`src/components/InfoIcons.tsx`, `SiteNav.tsx`).

## Nội dung

Chữ của trang chủ nằm ở `src/lib/game.ts` và `src/components/Sections.tsx`. Trang không ghi lời "miễn phí" hay "phi thương
mại" và không ghi số liệu; cảnh báo lừa đảo (`ScamNotice`) và Hỏi đáp (`FAQ`) ở `src/components/Notes.tsx`, cảnh báo hiện cuối
phần Hỏi đáp và ở chân trang.

Tên 12 châu (`CHAU`, đúng thứ tự `[[clan_siege.chau]]` của `game-server/data/world.toml`), phần Sứ quân (`CLAN`, viết theo
`game-server/docs/rules/clan.md`, không ghi giờ, số lượt hay quà vì quản trị chỉnh được) và mô tả ba hệ bám theo server. Màu
và hình trên 12 lá cờ chỉ để trang trí: trong game châu không có màu riêng.
