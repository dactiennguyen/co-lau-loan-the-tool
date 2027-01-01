# API và trang quản trị

API HTTP + JSON (REST, cùng quy ước với API của ola: tiền tố `/api/v1/admin`, envelope `{success, status, traceId, timestamp, path, data}`, camelCase, phân trang `limit`/`offset`, Swagger) chạy cùng tiến trình với game, ở cổng riêng. Nó dùng chung database, danh sách người đang online, dữ liệu thế giới và lịch boss với game. Mọi lệnh sửa đi qua đúng luật và transaction mà game đang dùng. Cổng này cũng phát trang quản trị (`admin/` ở gốc repo, React), nên khi chạy thật chỉ có một tiến trình và một địa chỉ cho cả giao diện lẫn API.

Code: crate riêng `crates/admin/` (`game-admin`: router, xác thực, lệnh; `api.rs` envelope và OpenAPI; chỉ dùng API công khai của `game-server` và `game_server::admin_support`), file chạy `crates/bin/` ghép cổng game và cổng quản trị, `crates/storage/src/admin.rs` (trait `AdminStore`), `crates/core/src/sim/` (mô phỏng trận), migration `0018_admin.sql`. Kế hoạch gốc: [docs/remake/admin-api-plan.md](../../../docs/remake/admin-api-plan.md).

## Bật

| Biến | Ý nghĩa |
|---|---|
| `GAME_ADMIN_ADDR` | ví dụ `127.0.0.1:7780`. Không đặt thì **không mở** cổng quản trị. Địa chỉ không phải loopback thì server không chạy (chưa có TLS), trừ khi `GAME_BIND_ANY=1` (chỉ trong Docker, compose chỉ mở cổng ra `127.0.0.1` của máy; README.md mục "Docker"). |
| `GAME_ADMIN_USER`, `GAME_ADMIN_PASSWORD` | [tài khoản quản trị](#tài-khoản-quản-trị) đầu tiên: bảng `admin_accounts` còn trống thì tạo từ hai biến này lúc khởi động; đã có tài khoản thì bỏ qua (in nhắc xoá mật khẩu khỏi `.env`). Bảng trống mà thiếu biến, đặt một biến, tên sai dạng hay mật khẩu dưới 12 ký tự thì server không chạy và báo rõ. `GAME_ADMIN_TOKEN` đã bỏ: còn đặt thì server báo lỗi. |
| `GAME_ADMIN_UI` | thư mục giao diện đã build, ví dụ `../admin/dist`. Không đặt thì chỉ có API. Đặt mà thư mục không có `index.html` thì server không chạy. |
| `GAME_ADMIN_SWAGGER` | `0` (hay `false`, `off`, `no`) tắt Swagger UI. Mặc định bật: cổng chỉ nghe loopback và tài liệu không có dữ liệu. |
| `GAME_ADMIN_JWT_SECRET` | khoá ký access token (JWT HS256), ít nhất 32 ký tự (`openssl rand -hex 32`); ngắn hơn thì server không chạy. Không đặt thì mỗi lần khởi động sinh khoá ngẫu nhiên: access token cũ hết dùng, trang quản trị tự lấy token mới bằng refresh token (không phải đăng nhập lại). Script deploy tự sinh khoá trong `.env` trên VPS nếu chưa có. |
| `GAME_LOG_DAYS` | số ngày giữ [lịch sử trận và đồ](#lịch-sử-trận-và-đồ), [lịch sử đập, mở](#lịch-sử-đập-mở), [lịch sử đăng nhập](#lịch-sử-đăng-nhập), [nhật ký nhân vật](#nhật-ký-nhân-vật), mặc định 60 (số sai hay 0 thì 60). |

```sh
cd admin && npm install && npm run build && cd ../game-server
GAME_ADMIN_ADDR=127.0.0.1:7780 GAME_ADMIN_USER=quantri GAME_ADMIN_PASSWORD='mat-khau-cua-ban' \
  GAME_ADMIN_UI=../admin/dist cargo run
# mở http://127.0.0.1:7780, đăng nhập quantri; lần sau bỏ GAME_ADMIN_PASSWORD (tài khoản đã nằm trong database)
```

Từ máy khác: cổng vẫn chỉ nghe loopback. Mở đường hầm SSH rồi vào `http://127.0.0.1:7780` trên máy mình:

```sh
ssh -L 7780:127.0.0.1:7780 <máy chủ>
```

Không ghi mật khẩu quản trị vào file trong repo, README hay ảnh chụp. Tạo xong tài khoản đầu tiên thì xoá `GAME_ADMIN_PASSWORD` khỏi `.env`.

## Bảo mật

- Mỗi admin một [tài khoản](#tài-khoản-quản-trị) (tên đăng nhập + mật khẩu). Đăng nhập kiểu **JWT có refresh token** (từ 03/12, `crates/admin/src/auth.rs`, `jwt.rs`; thay phiên cookie trong RAM và HTTP Basic):
  - `POST /api/v1/admin/auth/login {"username", "password"}` đúng thì trả **access token** trong thân (`{accessToken, tokenType: "Bearer", expiresIn: 900, expiresAt, username}`) và **refresh token** trong `Set-Cookie: cllt_refresh=<token>; HttpOnly; SameSite=Strict; Path=/api/v1/admin/auth; Max-Age=604800` (thêm `Secure` khi request đến qua HTTPS: Caddy đặt `X-Forwarded-Proto: https`, nginx của image tnsq-admin chuyển tiếp). Trình duyệt không giữ mật khẩu.
  - **Access token**: JWT HS256 (`{"alg":"HS256","typ":"JWT"}`; header khác, `alg: none`, sai chữ ký hay sai `iss` đều bị từ chối), sống **15 phút**. Nội dung `{iss: "cllt-admin", sub: <mã tài khoản>, name, sid: <lần đăng nhập>, pwd: <password_changed_at>, ep: <token_epoch>, iat, exp}` (giây Unix, `pwd` ms). Mọi đường dẫn có dữ liệu đòi `Authorization: Bearer <accessToken>` (tên cách xác thực không phân biệt hoa thường: `bearer`, `BEARER` cũng được). Mỗi request server kiểm chữ ký, hạn, rồi đọc tài khoản: không còn, bị khoá, khác mã, đã đổi mật khẩu sau lúc cấp (`pwd` khác) hay đã bị khoá sau lúc cấp (`ep` khác `admin_accounts.token_epoch`, migration 0040: mỗi lần khoá tăng 1; token cũ không có `ep` đọc là 0) thì 401 `Phiên đăng nhập đã hết hạn`. Nhờ vậy khoá tài khoản, đặt lại hay đổi mật khẩu có hiệu lực ngay với cả access token đang dùng, và mở khoá lại **không** làm access token cấp trước lúc khoá sống lại (phải đăng nhập lại).
  - **Refresh token**: 32 byte ngẫu nhiên (hex), sống **7 ngày** kể từ lần làm mới gần nhất, chỉ nằm trong cookie (JS của trang không đọc được); database chỉ giữ SHA-256 (migration 0036 `admin_refresh_tokens: id, account_id, family, token_hash, created_at, expires_at, used_at`, xoá tài khoản thì xoá theo). `POST /auth/refresh` (không cần access token) đổi cookie lấy access token mới **và** refresh token mới (cookie mới); token cũ đánh dấu đã dùng. Các token nối tiếp của một lần đăng nhập cùng `family` (= `sid`).
  - **Dùng lại token đã đổi**: trong 30 giây (hai tab làm mới cùng lúc) chỉ trả access token, không đổi cookie (trình duyệt đã có cookie mới). Quá 30 giây thì coi là bị lộ: xoá cả lần đăng nhập (mọi token cùng `family`), 401, lịch sử ghi `admin.refresh.reuse`.
  - Không có cookie, token lạ, hết hạn, đã huỷ, tài khoản bị khoá: 401 `Phiên đăng nhập đã hết, đăng nhập lại` và xoá cookie (`Max-Age=0`).
  - `Authorization: Basic …` (không phân biệt hoa thường) bị từ chối 401 `Đăng nhập bằng Basic đã bỏ: …`. Script gọi `POST /auth/login` lấy `accessToken` (hết hạn thì đăng nhập lại hay gọi `/auth/refresh` với cookie).
- `POST /auth/logout` (không cần access token) xoá lần đăng nhập của refresh token trong cookie và xoá cookie. Access token đang có còn dùng được tới hết hạn (tối đa 15 phút); trang quản trị bỏ nó ngay. `GET /auth/me` trả `{actor, username, expiresAt, role, roleName, perms}` (hết hạn access token, vai trò, quyền thật) hay 401.
- Mỗi tài khoản giữ tối đa 10 lần đăng nhập (`SESSIONS_PER_ACCOUNT`); đăng nhập thêm thì bỏ lần cũ nhất. Token hết hạn bị xoá mỗi lần tạo token mới.
- Trang quản trị (`admin/src/api/http.ts`) giữ access token trong bộ nhớ của tab (không localStorage), gắn vào mọi request; còn dưới 30 giây hay chưa có (vừa tải lại trang) thì gọi `/auth/refresh` trước; gặp 401 thì làm mới một lần rồi gửi lại; làm mới không được thì về trang đăng nhập. Nhiều request cùng lúc chỉ làm mới một lần.
- Mật khẩu băm PBKDF2-SHA256, muối 16 byte, 210.000 vòng (chuỗi `pbkdf2_sha256$<vòng>$<muối>$<băm>` giữ số vòng nên đổi số vòng sau này không làm hỏng mật khẩu cũ), băm trong `spawn_blocking` dùng chung semaphore với đăng nhập game, so trong thời gian hằng (`subtle`). Không có tài khoản thì vẫn băm một chuỗi giả cùng số vòng, để thời gian trả lời không lộ tên nào có thật.
- Sai tên hay sai mật khẩu đều 401 `Sai tên đăng nhập hoặc mật khẩu`; tài khoản bị khoá (mật khẩu đúng) 401 `Tài khoản quản trị đã bị khoá`. Sai 5 lần trong 60 giây **với cùng một tên từ cùng một IP** (đăng nhập hay mật khẩu cũ khi đổi mật khẩu; `LOGIN_FAILS`) thì tên đó bị chặn **từ IP đó** tới khi lần sai cũ qua 60 giây (429); tên khác, và chính tên đó từ IP khác, không bị ảnh hưởng, nên kẻ biết tên quản trị viên không khoá được quản trị viên đó. Thêm một mức cho kẻ dò bằng nhiều IP: một tên bị sai 30 lần trong 60 giây từ mọi IP cộng lại (`LOGIN_NAME_FAILS`) thì bị chặn từ mọi IP tới khi lần sai cũ qua 60 giây. Đăng nhập đúng xoá lần sai của tên đó từ IP đó; số đếm mọi IP tự hết hạn. Lượt của (tên, IP) được **giữ trước khi băm** mật khẩu (`Limits::begin`): lần kiểm đang băm tính như một lần sai của IP đó tới khi có kết quả (đúng thì trả lại, sai thì thành lần sai, bỏ dở vì lỗi thì trả lại), nên một IP gửi dồn nhiều lần cùng lúc cũng chỉ được kiểm 5 lần trong 60 giây và không tự mình đẩy tên đó tới mức 30 lần của mọi IP; lần vượt mức nhận 429 "thử lại sau 1 giây". Lần sai ghi mốc giờ lúc có kết quả, hàng lần sai luôn cũ trước (mốc không lùi), giây chờ tính bằng phép trừ không âm. Tên dài hơn 32 ký tự (`USERNAME_MAX`, không tên quản trị viên nào dài hơn) trả 401 như sai tên mà không băm và không vào bảng đếm (thân request tới 256 KB, không để "tên" cỡ đó làm khoá của bảng). Cộng giới hạn tần suất ở dưới. Lịch sử thao tác `admin.login` (đúng hay sai) ghi IP người gọi ở `request.ip`.
- **Chống CSRF**: request có dữ liệu đi bằng header `Authorization: Bearer` (trang khác không gửi kèm được), không còn header `X-Admin`. Cookie refresh token `SameSite=Strict` và chỉ gửi tới `/auth`; trang khác có làm trình duyệt gọi `/auth/refresh` cũng không đọc được token trả về (không bật CORS).
- Không bao giờ ghi access token, refresh token, mật khẩu, băm mật khẩu vào log, lịch sử thao tác hay JSON trả về. Tài khoản chỉ trả tên đăng nhập, họ tên, ngày sinh, email **che** (giữ 2 ký tự đầu và đuôi: `ng*********@gmail.com`; tài khoản cũ còn số điện thoại thì giữ 3 số cuối), lúc xác minh Gmail, cờ khoá. Gmail đầy đủ chỉ có ở `/accounts/{username}/email-verify`, cần quyền Lệnh ([Xác minh Gmail](#xác-minh-gmail)).
- Giới hạn: thân request tối đa 256 KB (quá thì 413 `Thân request quá lớn (tối đa 256 KB)`; bảng cấu hình gửi nguyên cả bảng, `quests` đã quá 64 KB); mỗi IP khoảng 20 request/giây, dồn tối đa 40 (mỗi IP một thùng token, tối đa 10 000 IP; phần tĩnh không tính), nên một người gọi dồn dập không làm quản trị viên khác bị 429. Quá thì 429.
- IP người gọi (`auth::client_ip`): kết nối tới từ chính máy này hay mạng riêng (loopback, 10/8, 172.16/12, 192.168/16, `fc00::/7`: Caddy trên máy chủ, cổng Docker, vite) thì lấy địa chỉ cuối của `X-Forwarded-For`, không có header thì IP của kết nối; kết nối từ địa chỉ khác thì bỏ qua header. Cùng hàm đọc header với API công khai (`game_server::limits::forwarded_ip`, [public-api.md](public-api.md#ip-thật)). IPv6 tính theo /64. Vào thẳng cổng bằng đường hầm SSH (không qua Caddy) thì mọi người chung IP loopback (production: IP của container admin). Production đi qua hai proxy: trình duyệt → Caddy (`deploy/Caddyfile`, bỏ `X-Forwarded-For` người gọi tự gửi và ghi IP thật) → nginx của image tnsq-admin (`admin/docker/default.conf.template`) → cổng quản trị. nginx **chuyển nguyên** header của Caddy (`$http_x_forwarded_for`), không nối thêm IP kết nối của nó (`$proxy_add_x_forwarded_for`): nối thêm thì địa chỉ cuối là cổng Docker với mọi người gọi, cả trang quản trị thành một IP (chung thùng request, chung số lần đăng nhập sai, lịch sử `admin.login` ghi sai IP). Vì nginx tin header đó, cổng của container admin chỉ được mở cho Caddy (`ADMIN_BIND_IP` mặc định 127.0.0.1); mở ra ngoài thì ai cũng tự đặt được IP của mình.
- Không bật CORS. Khi phát triển, Vite chuyển `/api/v1/admin` và `/swagger` sang game-server; khi chạy thật cùng gốc.
- Mọi phản hồi của cổng admin có `Content-Security-Policy: default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'`, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`. `Cache-Control: no-cache` cho mọi thứ trừ `/assets/*` (Vite gắn hash vào tên file): `public, max-age=31536000, immutable`.

## Tài khoản quản trị

Thay token chung từ 01/12 (`crates/admin/src/accounts.rs`, migration 0027 `admin_accounts`: `id, username, password_hash, locked, created_at, last_login_at, password_changed_at`). Mỗi tài khoản có một vai trò và quyền thêm, bớt riêng ([Vai trò và quyền](#vai-trò-và-quyền), từ 06/12); trước đó ai đăng nhập được cũng toàn quyền.

- Tên: 3–32 ký tự `a-z 0-9 _ . -`, gửi chữ hoa thì đổi thành chữ thường. Mật khẩu: 12–128 ký tự.
- **Tài khoản đầu tiên** từ `GAME_ADMIN_USER` / `GAME_ADMIN_PASSWORD` khi bảng còn trống (xem [Bật](#bật)), loại Super admin; lịch sử ghi `admin.bootstrap`, `actor` là `system`. Quên hết mật khẩu: người có quyền vào database xoá các dòng của bảng (`DELETE FROM admin_accounts`) rồi khởi động lại với hai biến này.
- Không xoá tài khoản (giữ tên trong lịch sử thao tác), chỉ khoá. Khoá thì mọi lần đăng nhập (refresh token) của tài khoản đó bị huỷ ngay và access token đang dùng bị từ chối từ request sau, kể cả sau khi mở khoá lại (`token_epoch` tăng mỗi lần khoá). Không khoá được chính mình, nên luôn còn ít nhất một tài khoản đang mở (lệnh khoá chạy lần lượt; vẫn kiểm thêm "còn tài khoản mở khác" cho chắc), và luôn còn một tài khoản đang mở có quyền Quản lý tài khoản admin (409 `Phải còn ít nhất một tài khoản đang mở có quyền Quản lý tài khoản admin`).
- Đặt lại mật khẩu cho **người khác** (mật khẩu của mình đổi ở `POST /auth/password`, cần mật khẩu cũ): mọi lần đăng nhập của người đó bị huỷ, access token cũ hết dùng (`pwd` khác).
- JSON trả về không bao giờ có mật khẩu hay chuỗi băm; lịch sử thao tác bỏ trường mật khẩu khỏi `request`.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /admin-accounts` | | | `[{id, username, locked, createdAt, lastLoginAt, passwordChangedAt, sessions, me, role, roleName, grant, revoke, perms}]` (`sessions` là số lần đăng nhập còn sống: có refresh token chưa dùng, chưa hết hạn; `me` là tài khoản của người gọi; `grant`, `revoke` là quyền thêm, bớt so với vai trò, `perms` quyền thật) |
| `POST /admin-accounts` | `{username, password, role?}` | `role` (`super`, `admin`) mặc định `admin` (Xem mọi nhóm); 400 tên, mật khẩu sai dạng hay loại lạ; 409 tên đã có | một dòng như trên |
| `PATCH /admin-accounts/{id}` | `{locked}` | 400 `Không khoá được chính mình`; 404; 409 khi là tài khoản đang mở cuối cùng, hay tài khoản đang mở cuối cùng có Quản lý tài khoản admin | một dòng như trên |
| `POST /admin-accounts/{id}/password` | `{password}` | 400 khi là tài khoản của mình hay mật khẩu sai dạng; 404 | `{id, closedSessions}` |
| `PUT /admin-accounts/{id}/permissions` | `{role, perms?: [mã]}` | `perms` là quyền thật muốn có (Sửa kéo theo Xem); không gửi hay `null` là về đúng mặc định của vai trò. Server lưu phần khác vai trò (`grant`, `revoke`). Đổi được cả của mình. 400 vai trò, mã quyền lạ; 404; 409 khi không còn tài khoản đang mở nào có Quản lý tài khoản admin. Lịch sử `admin.account.permissions`, `result` `{before, after}` mỗi bên `{role, grant, revoke, perms}` | một dòng như trên |
| `GET /admin-accounts/roles` | | | `{roles: [{id, name, description, perms}], groups: [{id, name, view, edit}], special: [{id, name, description}]}`: vai trò có sẵn và quyền mặc định, nhóm theo thứ tự menu (`edit` `null` khi nhóm chỉ có Xem), quyền riêng |

## Vai trò và quyền

Từ 06/12 (`game_core::admin::perms`, bảng đường dẫn `crates/admin/src/perms.rs`, migration 0049 `admin_accounts.role TEXT, perms TEXT[]`). **Server là chỗ chặn thật**; trang quản trị chỉ ẩn, khoá nút cho tiện.

- **Quyền** = (nhóm, mức). Nhóm theo nhóm của menu; mức Xem hay Sửa, **Sửa kéo theo Xem**. Cộng hai quyền riêng: **Tặng đồ/tiền** (`gift`, tích được) và **Quản lý tài khoản admin** (`accounts`, chính là menu Hệ thống; chỉ Super admin có). Mã quyền: `<nhóm>.view`, `<nhóm>.edit`, `gift`, `accounts`.

| Nhóm (`id`) | Xem | Sửa |
|---|---|---|
| Theo dõi (`watch`) | tổng quan, bản đồ (người đang đứng), người chơi và chi tiết, bạn bè, hòm thư, cảnh báo, máy có app nguy hiểm (`/package-hits`), bảng xếp hạng, báo cáo, sứ quân | ngưỡng cảnh báo (`config/alerts`), nhóm app nguy hiểm (`config/package_guard`) |
| Lệnh (`commands`) | tin Chợ trời, thông báo hẹn giờ, giá Chợ trời, mục `site` | đẩy ra, sửa nhân vật, thêm/bỏ đồ, hoàn đồ, khoá/mở khoá/đặt lại mật khẩu tài khoản game, thư, thông báo (ngay, hẹn giờ), gỡ tin Chợ trời, sửa cáo thị / đổi tên / giải tán sứ quân, xử lý cảnh báo (đổi trạng thái, Đã xem tất cả, quét), sửa mục `site` |
| Cấu hình game (`config`) | danh sách mục cấu hình (`GET /config`), Xuất TOML, kiểm world.toml, mô phỏng trận | (không có) |
| Thế giới (`world`) | mục `maps npcs npc_menu portals mobs spawns quests item_groups drop_bands mob_drops drop_quality battle mob_ai character elements ground luyen_nguc`, danh sách quái và xem trước đồ rơi, biểu đồ đồ rơi, tính độ khôn quái, nhiệm vụ kẹt | sửa các mục đó |
| Kinh tế (`economy`) | mục `shops kim_exchange smith crafts open gear pets market donate referral profile`, NPC cửa hàng | sửa các mục đó |
| Phần thưởng (`rewards`) | mục `welfare daily lucky_flip spend_event topup_event snow_event level_exp level_mail gift_codes activity auto gold_bar`, lô mã quà, thống kê mã quà, lịch sử đổi thưởng thanh vàng | sửa các mục đó, ngừng lô mã |
| Sự kiện & Boss (`events`) | mục `world_bosses map_bosses arena trials clan_camp clan_raid clan_siege clan_war clan_rules clan_core`, sự kiện, Tranh Bá Sứ Quân (xem buổi đang chạy, kết quả), thống kê Thập Nhị Ải, boss thế giới, boss bản đồ | sửa sự kiện và lịch, mở boss, sửa và cho ra boss bản đồ |
| Nhật ký (`logs`) | số liệu vận hành, lịch sử thao tác, lịch sử trận/đồ/đập/đăng nhập/nhật ký của nhân vật và cả server, thu nhập người chơi, thống kê rơi, dòng tiền | (không có) |

- **Tặng đồ/tiền** cần thêm (cùng quyền của nhóm) cho mọi lệnh làm người chơi có thêm món hay tiền: `POST /players/{id}/items`; `PATCH /players/{id}` có `xu` hay `kim` (đặt tiền, kể cả giảm); `POST /mails` có tiền hay món; `POST /players/{id}/restore` thật (`dryRun` thì không); `POST /gift-batches`; `PATCH /gift-batches/{id}` mở lại lô (`disabled: false`); `PUT /gift-batches/{id}/time` (gia hạn làm mã hết hạn lại đổi được ra quà); xem và tải mã của lô (`GET /gift-batches/{id}/codes`, `/export`: mã chưa dùng là quà); mục cấu hình `gift_codes` (đọc lẫn sửa: mã nằm trong giá trị); `GET /config/export` (TOML có mã quà). Thư hẹn giờ của thông báo chỉ có chữ, không cần. Bảng quà theo luật (Phúc lợi, Quà lên cấp, Lật hình, đồ rơi) là cân bằng game, chỉ cần Sửa của nhóm.
- **Chỉ cần đăng nhập**: `GET /auth/me`, `POST /auth/password`, `GET /items`, `/items/all`, `/items/groups`, `/mobs`, `/skills` (dữ liệu tham chiếu của ô chọn ở nhiều màn). Đăng nhập, làm mới, đăng xuất không cần access token.
- **Mục cấu hình** `/config/{key}`: `GET`, `/history` cần Xem của nhóm của khoá; `PUT`, `DELETE`, `/keep`, `/restore/{id}` cần Sửa (kể cả `dryRun`). Khoá lạ cần Xem Cấu hình game rồi handler trả 404.
- **Hai loại tài khoản** (`Role`, cột `role`):

| Loại (`role`) | Quyền |
|---|---|
| Super admin (`super`) | mọi quyền, kể cả Tặng đồ/tiền và Quản lý tài khoản admin; không bỏ được quyền nào. `perms` không dùng (lưu rỗng) |
| Admin thường (`admin`) | đúng các quyền đã tích trong `perms` (Xem/Sửa từng nhóm, Tặng đồ/tiền); **không bao giờ** có `accounts`. Mặc định của tài khoản tạo mới, lúc tạo được Xem mọi nhóm (`Role::defaults`) |

- **Quyền thật** (`perms::effective`): Super admin là mọi quyền; Admin thường là `perms`, Sửa kéo theo Xem, bỏ `accounts` nếu có. `PUT …/permissions` nhận `role` và `perms` (quyền tích; không gửi là Xem mọi nhóm), lưu quyền thật của Admin thường; mã `accounts` gửi lên bị bỏ, mã lạ 400. Không có mẫu quyền: muốn tài khoản nào làm gì thì tích cho tài khoản đó. Mã lạ còn trong database (quyền đã bỏ) bị bỏ qua lúc đọc, loại lạ đọc là Admin thường.
- **Chặn**: `auth::require` đọc lại tài khoản mỗi request (đã có để kiểm khoá, đổi mật khẩu) nên đổi quyền, khoá có hiệu lực ngay từ request sau, không cần đăng nhập lại. Nó tra `perms::ROUTES` theo method và mẫu đường dẫn đã khớp (`MatchedPath`, cần feature `matched-path` của axum); thiếu quyền thì 403 `forbidden` `Tài khoản của bạn không có quyền Thế giới (Sửa)` kèm `details.need` (mã các quyền còn thiếu). Lệnh cần Tặng đồ/tiền tuỳ thân request kiểm trong handler (`Caller::require`), bên trong phần được ghi nên lần bị từ chối cũng vào lịch sử thao tác; 403 của lớp chặn theo đường dẫn thì không ghi. `{key}` của mục cấu hình được giải mã `%XX` trước khi tra nhóm (như `Path` của handler), nên `/config/gift%5Fcodes` vẫn cần Phần thưởng (Sửa) và Tặng đồ/tiền. HEAD tra theo quyền của GET.
- **Mặc định là chặn**: đường dẫn có trong router mà chưa khai ở `perms::ROUTES` thì 403 (log `error!`); method khác của đường dẫn đã khai thì 405 như cũ. Test `every_route_declares_a_permission` đỏ khi thêm đường dẫn mà quên khai, hay khai dòng thừa, trùng. OpenAPI: mọi thao tác có 403 trừ loại chỉ cần đăng nhập.
- **Luôn còn Super admin**: khoá hay hạ loại làm không còn Super admin nào đang mở thì 409 (chạy lần lượt với khoá, mở bằng `account_lock`).
- **Migration 0049**: tài khoản đã có thành Super admin (cột `role` thêm với mặc định `super`, rồi đổi mặc định thành `admin`), nên không ai mất quyền.
- Trang quản trị: `GET /auth/me` trả `role`, `roleName`, `perms`; menu, tab, nút theo quyền (admin/README.md, mục "Quyền").

## Tìm không dấu

Ô tìm của trang quản trị không phân biệt hoa thường và dấu tiếng Việt (`đ` như `d`), từ 06/12: `ĐỖ`, `đỗh`, `do` đều ra `ĐỗHằng`.

- Rust: `game_core::common::text::fold` (hạ chữ thường, bỏ dấu theo bảng `FROM` → `TO`, bỏ dấu rời U+0300–U+036F). Dùng ở `GET /items?q=` (tên có chứa) và `MemoryStore`.
- PostgreSQL: hàm `admin_fold(text)` (migration 0050, `translate(lower(t), FROM, TO)`, IMMUTABLE; có cả chữ hoa có dấu vì `lower()` của locale C không hạ chữ ngoài ASCII). Truy vấn so `admin_fold(cột) LIKE like_folded(q)` (`game_storage::like_folded`: `fold` rồi thoát `%`, `_`). Dùng ở: tìm người chơi (`q`: tên đăng nhập, tên nhân vật), tin Chợ trời (`seller`), lịch sử đập, mở (`name`), lịch sử đăng nhập (`q`). Chỉ mục `characters_fold_username`, `characters_fold_name` (`text_pattern_ops`) thay `characters_lower_*` của 0018. Test `migration_uses_the_same_tables` so hai chuỗi của migration với `FROM`, `TO`.
- Không đổi: tiền tố `action`, `actor` của lịch sử thao tác (mã lệnh và tên quản trị viên luôn ASCII), tìm tên người nhận thư trong game.

## Phát giao diện

- `/api/v1/admin` và mọi đường dẫn dưới `/api/v1/admin/` là API. Đường dẫn API không có (kể cả `/api/v1/admin/` có dấu `/` cuối, `/players/`) thì 404 JSON `Không có đường dẫn API này` có envelope, **không** rơi xuống giao diện (`lib.rs`: `api_only` trả 404 cho response dưới tiền tố API mà router API không trả).
- `/swagger/` là Swagger UI, `/swagger/doc.json` là tài liệu OpenAPI 3.1 (như `/swagger/index.html`, `doc.json` của ola). Không cần đăng nhập để xem; muốn bấm "Try it out" thì gọi `POST /auth/login` trong Swagger, chép `accessToken`, bấm **Authorize** (`bearerAuth`) và dán vào. Giao diện Swagger được đóng gói sẵn trong file chạy (`utoipa-swagger-ui`, feature `vendored`), không tải từ mạng, chạy được dưới CSP ở trên.
- Mọi đường dẫn còn lại: file trong `GAME_ADMIN_UI`. Không có file thì trả `index.html` (mã 200), để tải lại ở đường dẫn con của giao diện (`/players/12`, `/history/admin`) vẫn ra trang.
- Phần tĩnh không cần đăng nhập (chỉ là HTML/JS đã build, không có dữ liệu). Không có `GAME_ADMIN_UI` thì `/` là 404 JSON `Server chưa bật trang quản trị (GAME_ADMIN_UI)`.
- Bản build không nhúng vào file chạy: build giao diện là bước riêng, server chỉ đọc thư mục.

## Dạng response

Giống `ApiResponse` của ola. Thành công:

```json
{
  "success": true,
  "status": 200,
  "traceId": "550e8400-e29b-41d4-a716-446655440000",
  "timestamp": "2026-11-30T10:00:00Z",
  "path": "/api/v1/admin/players",
  "data": { "items": [], "total": 0, "limit": 20, "offset": 0 }
}
```

Lỗi: cùng các trường, `success: false`, `code` (mã cho máy đọc, [bảng](#lỗi)) và `error` (câu hiện cho người dùng) thay cho `data`, có khi thêm `details` (`{"problems": [..]}` khi kiểm cấu hình không qua):

```json
{
  "success": false,
  "status": 400,
  "traceId": "550e8400-e29b-41d4-a716-446655440000",
  "timestamp": "2026-11-30T10:00:00Z",
  "path": "/api/v1/admin/accounts/tiheo/lock",
  "code": "invalid",
  "error": "Cần lý do khoá"
}
```

`traceId` là UUID v4 mới cho mỗi request, cũng có ở header `X-Trace-Id`; `timestamp` là giờ UTC (RFC 3339). Middleware `api::envelope` bọc mọi response dưới `/api/v1/admin`, kể cả lỗi không do handler (sai method 405, 429 của giới hạn tần suất; `code` khi đó theo mã HTTP, `ErrorCode::of_status`); handler chỉ trả `data` hay `{"error", "code"}`. Lịch sử thao tác ghi lệnh bị từ chối là `{status, code, error}`.

- Tên trường trong JSON (cả request và response) là **camelCase**: `xuPercent`, `dedupKey`, `untilMs`, `mapName`… Thời điểm trong `data` vẫn là ms Unix (số), như mọi nơi khác của game. Riêng `value` của cấu hình, bản nháp đồ rơi và phần quà của lô mã giữ dạng snake_case của world.toml.
- Thân request có **trường lạ** thì 400 `Thân request sai: unknown field …` (mọi lệnh ghi có `deny_unknown_fields`), không âm thầm bỏ qua: gõ `dedup_key` thay `dedupKey` trong thư sẽ bị từ chối thay vì gửi thư không có khoá chống trùng. Trường tiền thứ ba của các bản trước (loại tiền đã bỏ) cũng bị từ chối như vậy.
- Danh sách có trang nhận `limit` (mặc định 20, tối đa 100; lịch sử tối đa 200) và `offset` (mặc định 0), trả `{items, total, limit, offset}`.
- Danh sách không phân trang (bản đồ, boss, quái, vật phẩm, nhiệm vụ kẹt) trả mảng.

## Lỗi

`code` là mã cố định cho máy đọc (`ErrorCode` trong `crates/admin/src/error.rs`), quyết định mã HTTP; không đổi tên mã đã có.
`error` là câu cho người dùng, lấy từ i18n ([i18n.md](i18n.md)): `crates/i18n/locales/admin/vi.toml` (enum
`core::admin::AdminError`; chữ trong dữ liệu trả về như tên mục cấu hình, loại vật phẩm là `AdminText`), lỗi máy chủ là
`CommonError::ServerError` như game. Câu kiểm dữ liệu `{at}: …` của core (cấu hình, sự kiện, lô mã) và câu của server
(`presence::BUSY`) đi nguyên văn. Test `error_codes_are_documented` so bảng này với `ErrorCode::ALL`.

| `code` | HTTP | Khi nào |
|---|---|---|
| `bad_request` | 400 | thân request, tham số hay đường dẫn sai kiểu (`Thân request sai: …`, `Tham số sai: …`, `Đường dẫn sai: …`), trường lạ |
| `invalid` | 400 | đúng kiểu nhưng sai luật: cấp ngoài bảng EXP, món không có, tiêu đề rỗng, sort lạ… |
| `config_invalid` | 400 | bản sửa cấu hình, sự kiện, bản nháp đồ rơi, phần quà của lô mã không qua kiểm dữ liệu; cấu hình, sự kiện, bản nháp có thêm `details.problems`: mọi lỗi, mỗi lỗi một câu |
| `wrong_password` | 400 | đổi mật khẩu của mình: mật khẩu đang dùng gõ sai |
| `unauthorized` | 401 | không gửi access token (`Chưa đăng nhập`) |
| `wrong_login` | 401 | đăng nhập sai tên hay mật khẩu |
| `account_locked` | 401 | đăng nhập vào tài khoản quản trị đã khoá |
| `token_expired` | 401 | access token sai, hết hạn hay đã thu hồi (`Phiên đăng nhập đã hết hạn`): làm mới |
| `login_again` | 401 | refresh token không dùng được (`Phiên đăng nhập đã hết, đăng nhập lại`) |
| `basic_auth_removed` | 401 | còn gửi `Authorization: Basic` |
| `forbidden` | 403 | tài khoản không có quyền cần cho đường dẫn hay lệnh ([Vai trò và quyền](#vai-trò-và-quyền)): `Tài khoản của bạn không có quyền Thế giới (Sửa)`; `details.need` là mã các quyền còn thiếu (`["world.edit"]`) |
| `not_found` | 404 | không có nhân vật, dòng lịch sử của nhân vật, cảnh báo, tài khoản, tin Chợ trời, boss, lô, sự kiện, phiên bản cấu hình, ô túi trống |
| `route_not_found` | 404 | không có đường dẫn API (`Không có đường dẫn API này`), server chưa bật trang quản trị |
| `method_not_allowed` | 405 | sai method: `Đường dẫn này không nhận method đó` (header `Allow` có các method đúng) |
| `conflict` | 409 | trạng thái không cho làm: dòng lịch sử đã hoàn; boss đang mở, tắt, đủ con; tài khoản quản trị cuối cùng; tên đã có; túi không đủ ô; ô đã đổi từ lúc xem; server không chạy từ file world.toml |
| `player_online` | 409 | sửa thẳng nhân vật đang online mà không gửi `kick` |
| `player_offline` | 409 | đẩy ra người không online |
| `kick_pending` | 409 | đã đẩy ra nhưng kết nối chưa rời game kịp: thử lại |
| `player_busy` | 409 | nhân vật đang thoát ở nơi khác: thử lại |
| `stale_version` | 409 | `version` cũ khi sửa cấu hình, sự kiện (`Có người vừa sửa … ; tải lại rồi sửa`), boss bản đồ vừa bị bỏ khỏi bảng |
| `payload_too_large` | 413 | thân request quá 256 KB: `Thân request quá lớn (tối đa 256 KB)` |
| `unsupported_media_type` | 415 | thân request không phải JSON |
| `too_many_requests` | 429 | quá tần suất request của IP người gọi |
| `login_throttled` | 429 | sai mật khẩu quá nhiều lần với cùng tên (từ cùng IP, hay từ mọi IP cộng lại) |
| `sim_busy` | 429 | đang có mô phỏng khác |
| `server_error` | 500 | lỗi database hay lỗi trong server (`Lỗi máy chủ, thử lại sau`; chi tiết chỉ ghi log) |

## Sửa người đang online

Kết nối giữ vị trí và HP chưa lưu (`Conn.pos`, `leave_game`), và client không biết khi database đổi sau lưng nó. Quy tắc:

- **Thư** (tặng đồ, tiền): luôn được, kể cả khi online. Gửi bằng `send_mail` với khoá chống trùng `admin:<dedupKey>` (mỗi nhân vật một khoá, nên gửi lại cùng `dedupKey` không thành hai thư), rồi đẩy MailNew, MailUnread cho người online (`handlers::mail::push`, như thư Chợ trời, quà boss). Đây là cách mặc định để tặng đồ.
- **Sửa thẳng** nhân vật (cấp, vị trí, tiền, tiến độ nhiệm vụ, [thêm, xoá, khoá đồ](#túi-đồ)): chỉ khi **offline**. Online thì 409 `Người chơi đang online`, trừ khi request có `"kick": true`. Khi đó server **kiểm trước** cả lệnh trên bản đã lưu của nhân vật (toạ độ trong bản đồ, túi đủ ô, ô còn đúng món…): không qua thì trả lỗi (400, 404, 409) mà không đẩy ai ra. Qua thì server đẩy người đó ra (Kicked `Bị quản trị viên đẩy ra khỏi game`), chờ kết nối rời game xong (`leave_game` đã lưu, tối đa 15 giây), rồi giữ chỗ của nhân vật trong `presence` (`claim`) suốt lúc chạy `update_player`. Người chơi vào game đúng lúc đó phải chờ sửa xong. Còn một khe nhỏ: người chơi đổi túi đúng lúc bị đẩy ra (nhặt đồ, xếp túi giữa lúc kiểm và lúc kết nối rời game) thì lần chạy thật vẫn có thể lỗi sau khi đã đẩy ra; khi đó nhân vật giữ nguyên.
- **Đẩy ra** và **khoá**: khoá thì cũng đẩy ra nếu đang online, với câu báo khoá.

## Túi đồ

Thêm đồ thẳng vào túi; xoá, khoá, mở khoá đồ trong túi hay đang mặc (`crates/admin/src/bag.rs`). Đây là sửa thẳng nên theo luật [sửa người đang online](#sửa-người-đang-online) (online thì cần `kick`). Muốn tặng mà không đẩy người chơi ra thì vẫn dùng thư.

- **Thêm** cả hay không gì (`items::give`): dồn vào chồng cùng loại, cùng cờ khoá, cường hoá, hệ, phẩm chất trước, rồi ô trống nhỏ nhất; nhiều hơn một chồng thì sang ô khác. Túi không đủ ô thì 409 `Túi không đủ ô trống (còn N ô)` và không thêm gì. Độ bền đầy. Trang bị bốc chỉ số được thì mỗi cái một mã bốc riêng (như đồ rơi), phẩm chất theo request. Cường hoá, hệ, phẩm chất chỉ cho trang bị; không kiểm giới tính hay cấp của nhân vật (mặc được hay không là việc của game).
- **Xoá** theo ô: request kèm mã vật phẩm đang thấy ở ô đó, khác thì 409 (túi đã đổi từ lúc xem). Ô túi bớt được một phần; đồ đang mặc bỏ cả món, rồi HP giữ trong HP tối đa mới (`stats::clamp`).
- **Khoá, mở khoá** (16/12) theo ô, cũng kèm mã vật phẩm đang thấy: chỉ cờ khoá đổi, chỉ số, cường hoá, độ bền, hạn dùng giữ nguyên; ô túi đổi cả chồng. Món đã đúng cờ đó rồi thì 409 như ô đã đổi. Cải trang [đang đếm hạn hay đã hết hạn](items.md#hạn-cải-trang) không mở khoá được (400): bán lại được thì người mua không thấy hạn còn lại. Món không khoá bán được ở Chợ trời, gửi thư được; mặc vào là game khoá lại (`Equipped::worn`), nên mở khoá đồ đang mặc thì có tác dụng khi tháo ra và tới lần mặc kế tiếp.
- Mỗi lệnh ghi lịch sử thao tác (`player.items.add`, `player.items.remove`, `player.items.lock`); thêm, xoá ghi cả lịch sử đồ nguồn `admin` (dòng + khi thêm, - khi xoá). Đổi khoá không ghi lịch sử đồ: không có món nào thêm hay mất, và dòng mất sẽ [hoàn](#hoàn-đồ) được thành món thứ hai.

## Khoá tài khoản

Cột `accounts.locked_until` (ms Unix; `NULL` là không khoá; `i64::MAX` là vĩnh viễn) và `lock_reason`. `Account` có `locked_until: Option<u64>` (`u64::MAX` là vĩnh viễn), `lock_reason`.

Đăng nhập đúng mật khẩu mà tài khoản đang khoá thì LoginResult `u8 0` với câu (giờ Việt Nam):

- `Tài khoản đã bị khoá tới HH:mm dd/MM/yyyy. Lý do: …`
- `Tài khoản đã bị khoá vĩnh viễn. Lý do: …`

Lý do rỗng thì bỏ phần `Lý do`. Sai mật khẩu thì vẫn là `Sai tên tài khoản hoặc mật khẩu` (không lộ là đang khoá). Câu này do project đặt. Câu của game gốc khi cấm nhận kinh nghiệm (đo 01/12, `s2c/0` lúc vào game, hai nick bị phạt): "Xử lý vi phạm lần 1, tài khoản của bạn đang bị cấm nhận kinh nghiệm (đánh quái).\nLý do: Sử dụng phần mềm thứ 3 can thiệp trò chơi\nThời hạn: tới 12:59 03/12/2026\nTrường hợp vẫn tiếp tục vi phạm có thể kéo dài thời gian bị cấm hoặc khóa tài khoản vĩnh viễn.\nMọi thắc mắc vui lòng liên hệ hỗ trợ."; câu khi khoá hẳn tài khoản chưa đo. Hết hạn thì tự mở, không cần lệnh.

Kết nối đã đăng nhập nhưng chưa vào game lúc bị khoá (không có gì để đẩy ra) bị từ chối ở EnterGame: gói Error với cùng câu, rồi đóng kết nối.

Client Unity (project đặt 04/12): đang chơi mà bị đẩy ra hay bị từ chối (gói Kicked hay Error, `NetClient.ByServer`) thì về màn Đăng nhập và hiện **hộp thông báo** "Thông báo" với nguyên câu của server, không có tiền tố "Mất kết nối máy chủ:" như khi đứt mạng. Lúc bấm Đăng nhập, câu từ chối ngắn vẫn ở dòng chữ đỏ dưới ô nhập; câu dài hơn dòng đó (khoá kèm lý do, tối đa 200 ký tự) thì cũng hiện bằng hộp (`LoginScreen.Tell`).

## Tài khoản clone

Quản trị đánh dấu một tài khoản là **nick clone** (nick phụ của cùng một người) ở trang người chơi, nút "Đánh dấu clone" /
"Bỏ đánh dấu clone" (`PUT /accounts/{username}/clone` với `{clone: true|false}`, quyền Lệnh; lịch sử thao tác ghi
`account.clone`). Cột `accounts.clone` (migration `0003_account_clone.sql`, mặc định `false`), `Account::clone`.

- Người chơi không thấy dấu này. Hiện chỉ một chỗ dùng: mã quà tặng (dùng chung hay lô mã) bật "Không dùng cho tài khoản
  clone" (`no_clone`) thì tài khoản clone nhập mã bị từ chối ([giftcode.md](giftcode.md#luật)).
- Có hiệu lực ngay, không đẩy người chơi ra: mã quà đọc lại dấu từ database mỗi lần nhập.
- Danh sách người chơi có thẻ "Clone" và bộ lọc Clone (`GET /players?clone=true|false`); chi tiết người chơi có
  `account.clone`.

## Đặt lại mật khẩu người chơi

Người chơi có Gmail tự lấy lại mật khẩu trên web ([Quên mật khẩu](recover.md), bật ở [Gửi email](#gửi-email)); tài khoản cũ không có Gmail, hay khi Quên mật khẩu tắt, thì quản trị viên đặt lại ở trang người chơi (`POST /accounts/{username}/password`).

- Gửi `password` (6–50 ký tự, `rules::check_password`, không có khoảng trắng ở đầu hay cuối: dán thừa dấu cách thì người chơi không đăng nhập được) thì đặt đúng mật khẩu đó; bỏ trống hay `null` thì server tạo 10 ký tự ngẫu nhiên từ `abcdefghjkmnpqrstuvwxyz23456789` (bỏ i, l, o, 0, 1 cho dễ đọc khi gửi cho người chơi) và trả về **một lần** trong `password`; không lưu ở đâu khác.
- Băm như lúc đăng ký: muối mới 16 byte, PBKDF2-SHA256 `accounts::ITERATIONS` vòng (`accounts::new_password`, chung semaphore băm với đăng nhập), ghi đè `salt`, `hash`, `iterations` của `accounts`. Mật khẩu cũ hết dùng ngay. Mã [Quên mật khẩu](recover.md) đang chờ của tài khoản cũng bỏ (`Email::forget_codes`), để ai giữ Gmail không đặt lại lần nữa bằng mã gửi trước đó.
- Đang online thì bị đẩy ra với câu `Mật khẩu của tài khoản vừa được đổi, hãy đăng nhập lại` (`AccountError::PasswordChanged`; `kicked: true` chỉ khi kết nối đã rời hẳn). Kết nối đã đăng nhập nhưng chưa vào game (màn chọn, tạo nhân vật) không bị đẩy ra ngay: EnterGame so băm mật khẩu lúc đăng nhập (`Conn::login_hash`) với băm trong database, khác thì gửi Error cùng câu đó và đóng kết nối (như khoá tài khoản). Client đã ghi nhớ mật khẩu cũ thì lần đăng nhập sau báo sai mật khẩu, người chơi gõ mật khẩu mới.
- Lịch sử thao tác ghi `account.password` với `request = {generated}` và kết quả `{username, generated, kicked}`: **không** ghi mật khẩu (không dùng `done` như lệnh khác).

## Gửi email

Menu Hệ thống → Bảo vệ tài khoản → tab Gửi email (chỉ Super admin, quyền `accounts`): công tắc Quên mật khẩu, địa chỉ gửi, ba
dịch vụ gửi thư Resend, Brevo và Mailtrap (mỗi dịch vụ một công tắc, một key, độ ưu tiên, giới hạn thư mỗi ngày / tháng, số
thư đã gửi và trạng thái), gửi thư thử ([recover.md](recover.md#cấu-hình-trang-quản-trị)). Thư đi qua dịch vụ ưu tiên cao nhất
còn dùng được, cùng ưu tiên thì chia lần lượt, dịch vụ lỗi thì chuyển sang dịch vụ kế tiếp ([recover.md](recover.md#dịch-vụ-gửi-thư)). Trang chia tab Chung (công tắc, địa chỉ gửi), Thứ tự gửi và một tab mỗi dịch vụ (chấm màu là trạng thái, dấu • là chưa lưu, chữ đỏ là có ô sai); Lưu chung cho mọi tab. Tab Thứ tự gửi: kéo dòng để đổi thứ tự, nút Gộp với dòng trên cho hai dịch vụ cùng một lượt;
admin đổi thứ tự thành ưu tiên 1, 2, 3… khi lưu. Dòng mờ là dịch vụ server đang bỏ qua (tắt, chưa có key, hết lượt).

| | Request | `data` |
|---|---|---|
| `GET /email-settings` | | `{enabled, active, sender, providers, priorityMax, sendLimitMax, pauseMinutes, updatedAt, updatedBy, keyMin, keyMax, codeMinutes, resendSecs, sendsPerHour}`; `providers` luôn đủ ba dòng theo thứ tự Resend, Brevo, Mailtrap: `{provider, name, enabled, hasKey, keyHint, pausedSecs, lastError, lastOkAt, priority, dayLimit, monthLimit, sentToday, sentMonth, state}` (`provider` là `resend`, `brevo` hay `mailtrap`; `pausedSecs` > 0: vừa lỗi, đang bị xếp sau; `lastError`: lời dịch vụ trả ở lần lỗi gần nhất; `lastOkAt`: lúc gửi được thư gần nhất từ khi server chạy; `dayLimit`, `monthLimit` 0: không giới hạn; `sentToday`, `sentMonth`: thư đã gửi được hôm nay / tháng này theo giờ UTC; `state`: `off`, `noKey`, `dayFull`, `monthFull`, `paused`, `ready`); `active` = công tắc chung bật, có địa chỉ gửi và ít nhất một dịch vụ bật có key; key không bao giờ trả về, chỉ `keyHint` (4 ký tự cuối) |
| `PUT /email-settings` | `{enabled, sender, providers?: [{provider, enabled, apiKey?, priority?, dayLimit?, monthLimit?}]}` (`apiKey` không gửi hay null: giữ key cũ; `""`: xoá; `priority`, `dayLimit`, `monthLimit` không gửi: giữ như cũ; dịch vụ không có trong `providers` thì giữ nguyên) | như trên; 400 khi bật một dịch vụ chưa có key, ưu tiên ngoài 1..`priorityMax`, giới hạn quá `sendLimitMax`, bật công tắc chung mà chưa bật dịch vụ nào, địa chỉ gửi sai dạng, key sai độ dài hay có dấu cách. Có hiệu lực ngay |
| `POST /email-settings/test` | `{to, provider?}` (`provider` không gửi hay null: đi như thư thật) | `{to, provider}` (dịch vụ đã nhận thư); gửi thư thử bằng cấu hình đang lưu, cả khi công tắc chung tắt, và qua một dịch vụ đang tắt hay đã đủ giới hạn nếu nó có key (thư thử cũng được đếm); 400 khi chưa có key, chưa bật dịch vụ nào, địa chỉ sai, dịch vụ từ chối (`details.reply`: mã HTTP và lời dịch vụ trả) |

Lịch sử thao tác: `email.settings` (`request.providers[].apiKey` là `keep`, `clear`, `invalid` hay `{hint}`: không ghi
key; kèm `priority`, `dayLimit`, `monthLimit` đã gửi) và `email.test` (`{to, provider}`).

## Xác minh Gmail

Menu Hệ thống → Bảo vệ tài khoản (chỉ Super admin, quyền `accounts`), luật hỏi mã lúc đăng nhập game ([verify.md](verify.md))
chia hai tab, chung một bảng luật `email-verify` (nháp mỗi tab chỉ giữ ô vừa đổi, như hai tab của Chống lập nick):

- Tab **Đăng nhập**: công tắc "Bật xác minh Gmail khi đăng nhập" (`enabled`) và Chỉ nhắc / Bắt buộc (`required`), nằm cùng
  captcha đăng nhập và chặn dò mật khẩu. Nút Lưu của tab gửi bảng nào có ô đổi (`email-verify`, `register-guard`, hay cả hai).
- Tab **Xác minh Gmail**: các giới hạn (số nick mỗi Gmail, hạn mã, số lần sai, gửi lại, số thư mỗi giờ), tra và đánh dấu
  một tài khoản.

| | Request | `data` |
|---|---|---|
| `GET /email-verify` | | `{rules, bounds, active, emailActive, verified, accounts, stuck, updatedAt, updatedBy}`; `stuck` là số tài khoản không tự xác minh được ([verify.md](verify.md#gmail-nào-được-nhận)); `bounds` là ngưỡng `[ít nhất, nhiều nhất]` của từng ô số; `active` = công tắc bật và Gửi email đang chạy |
| `PUT /email-verify` | `rules` đủ ô | như trên; 400 khi số ngoài ngưỡng hay bật lúc Gửi email chưa chạy |
| `GET /accounts/{username}/email-verify` | | `{username, email, emailVerifiedAt, characterId, characterName}`: Gmail **đầy đủ**, nên cần quyền Lệnh (`commands.edit`) dù chỉ xem; tra được tài khoản chưa có nhân vật |
| `POST /accounts/{username}/email-verify` | `{verified}` | như trên; quyền Lệnh |
| `POST /accounts/{username}/email` | `{email}` | như trên; quyền Lệnh. Đổi Gmail, bỏ dấu đã xác minh; 400 khi không phải Gmail hợp lệ hay Gmail nick khác đang dùng |

## Chống lập nick

Menu Hệ thống → Bảo vệ tài khoản → hai tab Đăng ký và Đăng nhập (chỉ Super admin, quyền `accounts`): captcha khi đăng ký và khi đăng nhập (trong game, trên
web), giới hạn nick mới mỗi giờ và chặn dò mật khẩu ([register-guard.md](register-guard.md)). Hai tab sửa chung một bảng
luật: nháp của mỗi tab chỉ giữ các ô vừa đổi, lúc lưu ghép vào bảng luật mới nhất rồi gửi cả bảng, nên lưu tab này không
ghi đè ô vừa lưu ở tab kia. Tab Đăng ký: Captcha khi đăng ký, Ảnh mã,
Giới hạn nick mới; cột phải có số nick lập trong 1 giờ qua và số nick mỗi Gmail (sửa ở tab Xác minh Gmail). Tab Đăng nhập:
Captcha khi đăng nhập (`captchaLoginGame`, `captchaLoginWeb`, `loginWhen`, `loginFailsAfter`; mặc định tắt), Ảnh mã, Chặn dò
mật khẩu (`loginIpFails`, `loginAccountFails`, `loginLockMinutes`; mặc định 30 lần sai mỗi IP, 10 lần sai mỗi tài khoản
trong 15 phút, luôn chạy, 0 là tắt giới hạn đó: [register-guard.md](register-guard.md#chặn-dò-mật-khẩu)); đứng đầu tab là thẻ
Xác minh Gmail khi đăng nhập game (công tắc và Chỉ nhắc / Bắt buộc của [Xác minh Gmail](#xác-minh-gmail)), cột phải có
số tài khoản đã xác minh. Ảnh mã (số ký tự, hạn) dùng chung nên hiện ở cả hai tab. Lịch sử thao tác:
`register_guard.settings`.

| | Request | `data` |
|---|---|---|
| `GET /register-guard` | | `{rules, bounds, signupsLastHour, updatedAt, updatedBy}`; `bounds` là ngưỡng `[ít nhất, nhiều nhất]` của từng ô số; `signupsLastHour` là số nick lập trong 1 giờ qua (game và web) |
| `PUT /register-guard` | `rules` đủ ô | như trên; 400 khi số ngoài ngưỡng |

Tab Tài khoản của trang người chơi dùng ba lệnh sau: có quyền Lệnh thì thấy Gmail đầy đủ, nút đổi Gmail và nút đánh dấu, chỉ xem thì Gmail che.
Lịch sử thao tác: `email_verify.settings`, `account.email_verify` (không ghi Gmail), `account.email` (`{from, to}` đã che).

## Số liệu vận hành

`GET /metrics?days=` (trang **Số liệu vận hành**, thẻ trên Tổng quan) đọc từ hai bảng của migration 0038:

- `player_days (day, username, signup, active)`: mỗi tài khoản một dòng mỗi ngày giờ Việt Nam (`Shared::today`). Đăng ký trong game thì `signup` và `active`, đăng ký trên trang web ([public-api.md](public-api.md)) chỉ `signup` (đăng nhập trên web cũng không tính `active`); đăng nhập (Login đúng mật khẩu, không bị khoá) thì `active` (`tasks::metrics::mark`, ghi xong mới trả LoginResult; lỗi database chỉ ghi log, không chặn đăng nhập). Kết nối đã đăng nhập gửi gói sang ngày mới (chơi qua nửa đêm) cũng được đánh dấu `active` ngày mới (`tasks::metrics::still_active`, ở tác vụ riêng). Tài khoản có trước migration được thêm dòng `signup` theo ngày của `accounts.created_at`.
- `online_samples (at, online)`: task `tasks::metrics` ghi số người trong game (`Presence::online`) ở mỗi mốc bội số 5 phút theo giờ thật (`at` làm tròn tới mốc gần nhất). Mẫu đầu tiên ở mốc kế tiếp sau lúc khởi động, không lấy ngay (lúc đó người chơi chưa vào lại, mẫu 0 sẽ ghi đè mẫu thật); mỗi lần ghi xoá mẫu cũ hơn 90 ngày (`ONLINE_KEEP_MS`).

`days` mặc định 30, kẹp vào 1–90, tính cả hôm nay. `data`:

- `now`, `online` (đang online lúc hỏi).
- `hourly`: 48 giờ gần nhất, cũ trước, `{at (đầu giờ, ms), max, avg (1 chữ số thập phân)}` của các mẫu trong giờ; giờ không có mẫu (server tắt) thì không có dòng.
- `daily`: đúng `days` ngày kết thúc hôm nay, `{day (yyyy-MM-dd), active (số tài khoản vào game), signups, peakOnline (mẫu lớn nhất trong ngày, hôm nay tính cả `online` lúc hỏi; `null` khi không có mẫu)}`.
- `retention`: cùng các ngày, `{day, size (số đăng ký ngày đó), d1, d7, d30}`: bao nhiêu người trong số đó vào game **đúng** 1, 7, 30 ngày sau; `null` khi ngày đó chưa hết (hôm nay hay sau nữa), để không hiện số dở dang như số cuối. Tỉ lệ = `dN / size`.

## Lịch sử thao tác

Bảng `admin_audit` (migration 0018):

| Cột | |
|---|---|
| `id` | BIGSERIAL |
| `at` | ms Unix |
| `actor` | tên đăng nhập của admin (theo access token); lần đăng nhập sai ghi tên đã gõ (cắt 40 ký tự); `system` cho việc server tự làm (`admin.bootstrap`). Dòng cũ trước 01/12 có `token`, `session:<8 ký tự>` |
| `action` | `admin.login`, `admin.refresh.reuse` (refresh token đã đổi bị dùng lại sau 30 giây: cả lần đăng nhập bị huỷ), `admin.bootstrap`, `admin.password`, `admin.account.create`, `admin.account.lock`, `admin.account.unlock`, `admin.account.password`, `mail.send`, `player.kick`, `player.edit`, `player.items.add`, `player.items.remove`, `player.items.lock`, `gift_batch.create`, `gift_batch.edit`, `gift_batch.time` (giờ cũ ở `before`), `account.lock`, `account.unlock`, `server.announce`, `market.remove`, `clan.notice`, `clan.rename`, `clan.disband`, `clan.kick`, `clan.leader`, `clan.adjust`, `clan.chat_clear`, `clan.raid_refund`, `clan.disband_cancel`, `clan.tactic` ([Sứ quân](#sứ-quân), `target` `clan:<mã>`), `boss.start`, `map_boss.edit`, `map_boss.respawn`, `events.set`, `events.schedule.add`, `events.schedule.edit`, `events.schedule.delete`, `config.<mục>.set`, `config.<mục>.reset`, `config.<mục>.restore`, `config.<mục>.keep`, `announcement.create`, `announcement.edit`, `announcement.delete`, `announcement.enable`, `announcement.disable`, `announcement.send` (Gửi ngay), `announcement.fire` (server tự gửi tới giờ, `actor` `system`), `announcement.mail` (xong lượt thư, `actor` `system`), `player.restore` ([Hoàn đồ](#hoàn-đồ); thử trước không ghi), `alert.update`, `alerts.seen` (Đã xem tất cả), `alerts.scan` ([Cảnh báo bất thường](#cảnh-báo-bất-thường)) |
| `target` | `admin:phong`, `character:123`, `gift_batch:4`, `characters:5`, `all`, `account:abc`, `listing:9`, `spawn:6`, `config:shops`, `event:2`, `announcement:4` |
| `request` | thân request (JSONB); không bao giờ có mật khẩu |
| `result` | kết quả, hay `{status, error}` khi bị từ chối |
| `ok` | |

Mọi lệnh ghi đều có một dòng, kể cả khi bị từ chối theo luật (400, 409…); lần thử `dryRun=true` thì không. Request đọc không được (thân, tham số sai kiểu) không có dòng. Lệnh xem không ghi. Đọc bằng `GET /logs`.

## Cấu hình

Bản đồ, NPC, cổng, quái, chỗ quái đứng, nhiệm vụ, đồ rơi, cửa hàng, Đổi Kim, boss bản đồ, mã quà tặng, luật trận, độ khôn quái, chỉ số nhân vật, giờ tự động, Điểm năng động, thanh vàng, Đấu Trường, Doanh Trại, Tiễu phỉ, 12 châu, đồ rơi trên đất, dòng gốc của thú cưng, số EXP của Bình Kinh Nghiệm sửa được lúc chạy, không cần khởi động lại (`core::tuning`, `crates/admin/src/config.rs`).

Trên trang quản trị (`admin/src/config/pages.ts`): mỗi khoá thuộc đúng một màn hay một **tab** của màn; Tổng quan cấu hình dẫn tới đúng tab. Màn cùng chủ đề gộp thành tab, mỗi tab một đường dẫn con, đường dẫn cũ tự chuyển: Quái & đồ rơi, hai tầng tab (10/12; `group` của tab trong `pages.ts`): tab lớn **Quái** (`/mobs` chỉ số `mobs`) và tab lớn **Đồ rơi** với các tab nhỏ `/mobs/drops` `mob_drops`, `/mobs/bands` `drop_bands`, `/mobs/groups` `item_groups` ([Nhóm vật phẩm](#nhóm-vật-phẩm)), `/mobs/luyen-nguc` `luyen_nguc` (Luyện Ngục, 08/12, [luyen-nguc.md](luyen-nguc.md#cấu-hình)), `/mobs/quality` `drop_quality`, `/mobs/ground` `ground` (Trên đất, 08/12); tab lớn có thẻ "nháp" khi một tab nhỏ của nó có bản nháp chưa lưu; trước là `/mobs` và `/drops`, Chợ trời (nhóm Kinh tế từ 08/12; `/market` tin rao bán, `/market/rules` `market`, `/market/prices` giá; quyền như cũ: Rao bán, Giá cần Lệnh, Luật cần Kinh tế), Cảnh báo (`/alerts`, `/alerts/rules` `alerts`), Nhiệm vụ (`/quests`, `/quests/stuck`), Thông báo (`/announce`, `/announce/scheduled`), Bảng EXP (`/level` `level_exp`, `/level/potions` `exp_potions` [Bình kinh nghiệm](#bình-kinh-nghiệm) từ 28/12; nhóm Thế giới từ 08/12, quyền vẫn Phần thưởng) và Quà lên cấp (`/level/mail` `level_mail`, nhóm Phần thưởng) là hai màn riêng, Boss (`/bosses` trạng thái boss thế giới, `/bosses/world` `world_bosses`, `/bosses/map` `map_bosses`, `/bosses/roam` Yêu Ma Loạn Thế (cùng khoá `map_bosses`), `/bosses/history` lịch sử phiên boss thế giới, không có khoá cấu hình), Trận & nhân vật (`/battle` `battle`, `/battle/mob-ai` `mob_ai` ([Độ khôn quái](#độ-khôn-quái), 09/12), `/battle/character` `character` và `elements` (hai khung, mỗi khung một thanh cấu hình, [Hệ số theo hệ](#hệ-số-theo-hệ)); nhóm Thế giới), Năng động & tự động (`/activity` `activity`, `/activity/auto` `auto`; nhóm Phần thưởng), Đấu Trường (`/arena` `arena`, một màn, tab trong màn), Thập Nhị Ải (`/trials` `trials`, một màn, tab trong màn, [Thập Nhị Ải](#thập-nhị-ải)), Luật Sứ quân (`/clan-rules` `clan_camp`, `/clan-rules/raid` `clan_raid`, `/clan-rules/siege` `clan_siege`, `/clan-rules/war` `clan_war` (Tranh Bá), `/clan-rules/war-live` (Tranh Bá: trực tiếp, không có khoá), `/clan-rules/words-boss` `clan_rules`, `/clan-rules/core` `clan_core` (Luật chung); khác Sứ quân `/clans` của nhóm Theo dõi), Trang bị (`/gear` `gear`, `/gear/pets` `pets` Thú cưng, 11/12), Thống kê (`/stats`, `/stats/drops`, `/stats/economy`), Lịch sử (`/history` đập/mở, `/history/logins`, `/history/admin` thao tác quản trị). Mỗi tab cấu hình vẫn có thanh cấu hình riêng (mỗi khoá lưu riêng). Pháp sư (08/12) chia mỗi việc một tab nhưng cả sáu tab sửa **một** khoá `smith`, chung một bản nháp và thanh cấu hình: `/smith` Nâng cấp (bảng 16 lần nâng sửa bằng "% một viên Đá cấp N", admin tự đổi ra R; loại món có thêm Cánh (chưa đặt số riêng thì như áo); cột R và phí bốn loại ở "Nâng cao"; Thử nâng; giới hạn), `/smith/fuse` Luyện đá, `/smith/split` Tách đá, `/smith/reelement` Đổi hệ, `/smith/ring` Ghép Nhẫn, `/smith/charm` Ghép bùa, `/smith/spirit` Linh thú, `/smith/wash` Tẩy chỉ số (cánh, cải trang); tab cuối `/smith/crafts` Chế tạo là khoá riêng `crafts` với thanh cấu hình riêng (từ 08/12, trước là màn `/crafts`, đường cũ tự chuyển), trang Pháp sư giữ cả hai bản nháp nên chuyển tab không mất, tab nào có nháp thì nhãn có thẻ "nháp". Mỗi tab mở đầu bằng khung "Cách tính" nói bằng lời người chơi, số % tô màu theo độ cao (`theme.ts` `rateTone`).

**Bảng chọn theo trọng số** (ra đúng một dòng): quà Mở hộp (`open.gifts[].weight`), quà Lật hình (`lucky_flip.prizes[].weight`), phẩm chất đồ rơi (`drop_quality[].weights`), dòng phụ trang bị (`gear.kinds[].pool[].weight`, trừ dòng `always` và dòng trùng chỉ số chính), bộ chỉ số Khai Linh (`smith.spirit.pool[].weight`), đồ rơi của quái `drop_one` (`mob_drops`, `chance` là trọng số; dòng cuối "Không rơi gì" là `none`, [drops.md](drops.md#không-rơi-gì)). Trang quản trị sửa các bảng này bằng **%** luôn cộng đủ 100% (`admin/src/lib/rebalance.ts`): sửa một dòng thì các dòng chưa ghim co giãn theo tỉ lệ, thêm dòng lấy phần từ các dòng chưa ghim, bỏ dòng trả phần lại cho chúng; lưu thành trọng số nguyên theo phần vạn (100% = 10.000, mỗi dòng ≥ 1; phẩm chất và `drop_one` cho phép 0, để dòng "Không rơi gì" mặc định 0% không bị nâng lên 0,01% khi sửa dòng khác; `drop_one` lưu `chance` và `none` = phần vạn / 10.000). Server không đổi gì: vẫn chỉ đọc tỉ lệ trọng số / tổng. Dòng phụ trang bị và Khai Linh tính lại từ mã bốc của món mỗi lần, nên đổi trọng số (kể cả chỉ đổi tổng) là đổi dòng của mọi món đã có. Tỉ lệ độc lập (`drop_bands[].rolls[].chance`, `mob_drops` của quái thường) không phải bảng chọn: mỗi dòng bốc riêng, không cộng thành 100%. Bảng rơi theo cấp kiểu rương (`drop_bands[].chests`, [drops.md](drops.md#rương-rơi)) thì mỗi rương có thanh kéo **Ra** (tỉ lệ ra mỗi trận, còn lại là Tạch); mỗi nhóm có thanh kéo **% trong rương**, và nhóm danh sách món có thanh kéo **% trong nhóm** cho từng món, kèm số lượng min–max (mặc định 1; món không xếp chồng như trang bị luôn "× 1 cái", vì server gộp số lượng vào một món) và ô % không khóa riêng từng món (lưu `entries`). Dưới món, mỗi nhóm có khung **Rơi ra** (18/12): vòng tròn **Khóa / Không khóa** (hai phần cộng 100%, phần vạn; nhóm danh sách đặt cùng tỉ lệ cho mọi món, các món đang khác nhau thì ghi "Mỗi món một tỉ lệ" và nút "Đặt chung cho cả nhóm"; nhóm chỉ ra tiền thì không có) và, khi nhóm ra được trang bị, **Phẩm chất trang bị ra**: "Một phẩm chất" (ô `quality`; bảng Phẩm chất đồ rơi theo cấp, nếu có, thay ô này) hay "Theo %" (vòng 4 phần `qualities`, bắt đầu 100% ở phẩm chất đang chọn; tắt thì về phẩm chất có phần lớn nhất), [drops.md](drops.md#phẩm-chất-riêng-của-nhóm). Mỗi rương thu gọn được thành một dòng tóm tắt các nhóm; nhóm đang có món thêm được cả một nhóm vật phẩm hay trang bị một cấp (chép món vào danh sách, món đã có bỏ qua). Kéo một nhóm hay một món lên thì phần thêm lấy dần từ cái đang lớn nhất, kéo xuống thì phần bớt trả cho cái lớn nhất, cái nhỏ giữ nguyên (`setShare` trong `admin/src/lib/dropChests.ts`, cùng luật `rebalanceWeights` của admin ola); sau một lần kéo, `weight` các nhóm của rương (hay các món của nhóm) lưu thành % cộng đủ 100, làm tròn 4 số lẻ. Tag "% tổng" là phần trận thắng ra nhóm hay món đó, đã tính % sự kiện đang chọn; biểu đồ tròn hai vòng (trong: Tạch và các nhóm, ngoài: từng món), nút "Chuyển sang rương" từng nhóm cấp và "Chuyển mọi nhóm sang rương" đổi dòng cũ theo `toChests` (`admin/src/lib/dropChests.ts`), chỉ đổi bản nháp. Ô tỉ lệ % ghi dấu phẩy thập phân, không thêm số 0 thừa ("60", "3,9"; trước 09/12 là "60.000"). Cột "% không khóa" (`unlocked` của mỗi dòng rơi, [drops.md](drops.md#không-khóa)) cũng riêng từng dòng, không tính vào bảng chọn; dòng chỉ ra tiền thì tắt.

**Bảng rơi theo cấp dễ đọc** (08/12, `admin/src/lib/dropGroups.ts`; dạng lưu chỉ đổi khi dùng `gear_level`, xem dưới): dòng có từ 2 món, mọi món là trang bị thường (rơi được; không Luyện Ngục, cánh, thú) cùng một cấp và không lặp, hiện gọn "Trang bị cấp 21 (30 món)" (màu theo bậc), kèm "thiếu N món cùng cấp" khi trang bị thường cùng cấp (không cánh, thú, không phải món chỉ số cố định như Luyện Ngục) không có trong dòng; "Sửa từng món" mở ô chọn món. Ô "Trang bị theo cấp…" (dòng mới, dòng trang bị) ở Bảng rơi theo cấp ghi dòng tự cập nhật (dưới đây); ở quà Mở hộp (không có `gear_level`) vẫn chép đúng danh sách của dòng trang bị cùng cấp đang có trong bảng, không có thì lấy mọi trang bị thường của cấp đó. Mã lặp (`items` bốc đều nên mã lặp = nhiều phần) hiện thành số phần và % của từng món, sửa phần thì admin ghi lại đúng số lần lặp. Cột "Mỗi 100 trận": `chance` × 100 lần, × số lượng trung bình. Cột "Không ra món" của nhóm: tích (1 − `chance`) các dòng không chỉ ra tiền (dòng nhỏ: kể cả tiền); đồ rơi riêng của quái thường cũng hiện phần trận không ra dòng nào; ô Xem trước tính đủ cả hai nguồn.

**Dòng "Trang bị cấp L" tự cập nhật** (`gear_level`, 08/12, [drops.md](drops.md#trang-bị-theo-cấp)): ô "Trang bị theo cấp…" ghi `gear_level` = L và `items` rỗng (nhãn "(tự cập nhật)"), không chép danh sách món nữa; server bốc trong mọi trang bị thường cấp L, cả món thêm vào bảng vật phẩm sau này. Dòng hiện thẻ "Trang bị cấp L (tự cập nhật, N món)" (rê chuột xem danh sách), cấp không có trang bị thường thì ghi đỏ (server từ chối khi lưu). "Sửa từng món" chép danh sách hiện tại vào `items`, bỏ `gear_level`, rồi mở ô chọn món; sửa món là thành dòng danh sách. Dòng danh sách đủ mọi trang bị thường của cấp có nút "Chuyển thành tự cập nhật" (rơi y hệt); dòng thiếu món vẫn ghi "thiếu N món" và không có nút, vì đổi sẽ cho rơi thêm các món đó (world.toml 08/12: cấp 1 thiếu Kiếm gỗ, Áo vải; cấp 51 thiếu Băng Kiếm). Xem trước, Mỗi 100 trận, Không ra món, biểu đồ và [Thống kê rơi](#thống-kê-rơi) tính trên danh sách đã mở rộng (`rollPool` ở admin, `DropRoll::pool` ở server). Dòng kỳ vọng của Xem trước (`GET /config/drops/preview?mob=`, `POST /config/drops/preview`) có thêm `gearLevel` và `items` đã mở rộng.

**Tỉ lệ dễ đọc ở mọi trang kinh tế** (08/12, chỉ trang quản trị; hàm thuần `admin/src/lib/odds.ts`, test `odds.test.ts`):
- Ô nhập tỉ lệ % tô màu theo `rateTone` (xanh ≥ 50%, vàng chanh ≥ 20%, cam ≥ 5%, đỏ < 5%), kèm dòng chú thích màu; tỉ lệ hiếm ghi thêm "≈ 1 trong N trận/lần mở/lượt/món". "% không khóa" không tô (không phải độ hiếm).
- Bảng rơi, Đồ rơi riêng: ô "Tính theo tỉ lệ rơi sự kiện" (mặc định mức đang chạy, chỉ để xem) nhân tỉ lệ như `ground::Rates::chance` (chặn 100%, dòng chỉ Xu và quái rơi một món không nhân); Bảng rơi, Phẩm chất rộng hết màn, Xem trước xuống dưới.
- Phẩm chất đồ rơi: khoảng cấp "từ … tới …", màu phẩm chất, thanh chia phần, "Quý trở lên".
- Pháp sư → Nâng cấp: bảng "Trung bình từ +a lên +N" (lần nâng, đá quy ra Đá cấp đang chọn, Xu, Kim nếu Cẩn thận, bùa), tính đúng theo tỉ lệ và luật tụt cấp: X[p] = (c[p] + (1 − r)·Σ X[fail..p−1]) / r; mỗi lần bỏ đá cấp thấp nhất mà không quá số viên vẫn chạm tỉ lệ tối đa; "có bùa" = bùa ở mọi lần nâng tụt cấp (bùa mất cả khi thành công, `smith::plan_upgrade`). Cách nâng là [project đặt] để so, không phải đo người chơi.
- Mở hộp, Lật hình, quái rơi một món: thanh chia phần; Mở hộp ghi "người chơi lời / server thu", "chưa so được" khi có quà chưa có giá; quà trang bị dùng thẻ "Trang bị cấp L"; Lật hình có kỳ vọng mỗi lượt, x10, mỗi ngày.
- Chế tạo (10/12): "Trang bị theo bậc nguyên liệu" trên cùng, mỗi bậc (I–IV, theo cấp món ra; Bậc IV cấp 151 có đủ 6 loại, project đặt) một khối, đầu khối ghi bậc nguyên liệu đọc từ tên nguyên liệu đầu ("Quặng Bậc 4": Bậc IV dùng nguyên liệu bậc 4). Đầu khối là tỉ lệ của bậc: món chưa sửa riêng đi theo, món sửa riêng ở dòng của nó (thẻ "riêng", bấm ↶ để về theo bậc) giữ số riêng khi kéo ở đầu khối; giá trị của bậc là giá trị nhiều món có nhất, server không biết bậc (mỗi món vẫn lưu số của nó). Gồm tỉ lệ thành công, cấp cần (hai cái này đặt cho cả bậc), tỉ lệ Khóa / Không khóa (ghi `lock_rate`) và tỉ lệ 4 phẩm chất Thường / Hiếm / Quý / Sử Thi (ghi `quality_weights`); mỗi tỉ lệ là một vòng tròn % kèm thanh kéo cộng đủ 100% như rương rơi của quái (`ShareWheel`, quy tắc ở admin/README.md mục Tỉ lệ %); các món đang khác nhau thì báo. Bảng dưới mỗi khối: món, Món ra (bấm mở vòng chọn món và % từng món, mỗi giới tính một vòng; mặc định "chia đều N món", "Về chia đều" bỏ danh sách; ghi `output.items`, danh sách món lấy từ `GET /items/all` có thêm cờ `fixed`), Nguyên liệu 1, 2 (hai loại cùng bậc, sửa số), phí, tỉ lệ thành công (ô số), phẩm chất và khóa (bấm mở vòng tròn % riêng món đó); "Sửa đủ" lọc danh sách theo loại và mở đúng công thức (ở đó sửa riêng phẩm chất, khóa của một món). Danh sách bên dưới mặc định chỉ hiện công thức ngoài bảng (Cánh, Băng Kiếm, món cố định), "Tất cả" để xem đủ. "TB N lần/món", "Mỗi món ra, trung bình" (lần chế, phí trả mỗi lần, nguyên liệu + phần mất khi thất bại, Sử Thi 1 trong N món) như `craft::make`. Món cố định có "Bốc hệ, chỉ số, phẩm chất" (Băng Kiếm, 12/12) thêm hai công tắc: "Hệ theo nhân vật chế" (`output.own_element`) và "Chỉ số đặt từng dòng" (`output.slots`): danh sách Dòng 1, 2, … (tối đa 10, đưa lên/xuống, bỏ, "Thêm dòng"), mỗi dòng chọn kiểu Cố định (chỉ số + số, mọi hệ), Theo hệ (Hỏa / Lôi / Thủy mỗi hệ chỉ số + số; bỏ chọn chỉ số thì hệ đó không có dòng) hay Ngẫu nhiên (tích các chỉ số được bốc + một khoảng số chung "Số … đến …", hai ô bằng nhau là số cố định; bộ lưu từ trước có số khác nhau thì báo, sửa ô Số đặt chung; dưới dòng xem trước từng hệ bốc 1 trong chỉ số nào, bỏ chỉ số nào vì đã có ở dòng nào, và trừ chỉ số dòng ngẫu nhiên phía trên đã bốc); "Thêm dòng" chép bộ và số của dòng ngẫu nhiên cuối (chưa có thì 5 chỉ số gốc Cường lực, Thân pháp, Nội lực, Thể lực, Phòng thủ với số của dòng cuối), đổi sang Ngẫu nhiên cũng lấy 5 chỉ số gốc; đổi kiểu giữ số đang chọn. Báo đỏ như server: trùng chỉ số trong một hệ, số ngoài 1–100 000, dòng ngẫu nhiên trống, bộ bốc trùng hay từ > đến, quá 10 dòng. Cấu hình lưu theo cách cũ (`output.lines`, `output.element_lines`) hiện thành dòng Cố định rồi Theo hệ; sửa gì thì lưu lại bằng `slots`. Tắt "Bốc hệ…" thì bỏ hết ([craft.md](craft.md#cấu-hình)).
- Trang bị: cường hoá thành bảng +1…+20 (ô xám tự nối theo bước cuối, sửa thì lưu), "có trên X% món" cho dòng phụ (bốc không lặp như `gear::stats`), ví dụ chỉ số theo phẩm chất và đúng hệ.
- Sự kiện: ví dụ trước → sau dưới mỗi hệ số (đống Xu, EXP, vài dòng rơi có chặn 100%).
- Đợt 2 (08/12 chiều): Mở hộp, Lật hình lấy giá trung vị Chợ trời 30 ngày (`GET /stats/market`, cần quyền Lệnh) cho món không có giá mua lại hay giá cửa hàng, ghi "giá Chợ trời" bên cạnh; server (`open::unit_value`) không dùng giá này. Linh thú thành khung có nhãn + bảng chỉ số (% tô màu, "1 trong N"); Quà ngày Phúc lợi có cột % mỗi lần; Lật hình ghi "không giới hạn" khi tối đa mỗi ngày 0; Chế tạo lọc theo loại món (Nón, Áo…, Cánh, Băng Kiếm), cột "Phí mỗi lần" ghi Xu; Bảng EXP có biểu đồ EXP mỗi cấp (trục log) so world.toml, cột "So với world.toml" chỉ hiện dòng đã sửa; Ngưỡng cảnh báo: xác suất "May mắn" nhập theo % kèm "1 trong N", số thập phân dấu phẩy; Nhiệm vụ hằng ngày: bảng nhiệm vụ rộng hết màn.
- Trang khác đọc thêm dữ liệu chỉ khi có quyền xem: Bảng rơi đọc sự kiện cần `events.view` (thiếu thì ghi "không đọc được sự kiện đang chạy", tính 100%); Lật hình đọc Cửa hàng, Đổi Kim cần quyền kinh tế (thiếu thì ghi rõ phần tính 0).

- **Mặc định** là world.toml (hay dữ liệu đi kèm). **Bản sửa** thay cả một mục và lưu trong bảng `config_versions` (migration 0019: `id, key, value JSONB, at, actor, note`; `value` NULL là về mặc định; migration 0041 thêm `base_hash`, xem [Báo lệch world.toml](#báo-lệch-worldtoml)). Mỗi lần lưu là một dòng mới; dòng mới nhất của mỗi mục là bản đang chạy.
- Các mục (`key`): `drop_bands` (đồ rơi theo cấp quái, [drops.md](drops.md)), `mob_drops` (đồ rơi riêng từng quái, `{"<mã quái>": [{item, qty, chance, unlocked?}]}`, hay `{"<mã quái>": {"drops": [...], "none": 0.2}}` khi quái `drop_one` có trọng số "không rơi gì" (`drop_none`); server ghi lại dạng danh sách khi `none` = 0 và bỏ `unlocked` bằng 0, nên bản đã lưu và dấu mặc định không đổi; quái không có trong bản sửa giữ đồ rơi và `drop_none` của world.toml), `drop_quality` (phẩm chất đồ rơi), `shops`, `kim_exchange` ([shops.md](shops.md)), `lucky_flip` (cả `[lucky_flip]`, [lucky.md](lucky.md)), `smith`, `crafts`, `welfare`, `daily`, `world_bosses` ([dưới đây](#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)), `open`, `gear`, `level_mail` ([Mở hộp, Trang bị, Quà lên cấp](#mở-hộp-trang-bị-quà-lên-cấp)), `level_exp`, `market` ([Bảng EXP, Chợ trời](#bảng-exp-chợ-trời)), `map_bosses` (cả bảng `[[map_boss]]`, [Boss bản đồ](#boss-bản-đồ)), và các mục của [Dữ liệu thế giới](#dữ-liệu-thế-giới): `maps`, `npcs`, `portals`, `mobs`, `spawns`, `quests`, `gift_codes`; `alerts` (ngưỡng [Cảnh báo bất thường](#cảnh-báo-bất-thường)); `donate` ([donate.md](donate.md)); `battle`, `character`, `auto`, `activity`, `arena`, `clan_camp`, `clan_raid`, `clan_siege`, `clan_war`, `clan_rules` ([Trận, nhân vật, tự động, năng động, Đấu Trường, Sứ quân](#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)); `ground` ([Đồ rơi trên đất](#đồ-rơi-trên-đất)); `luyen_nguc` (% EXP, % Xu, % bảng rơi theo cấp và bảng rơi theo cấp riêng `drop_bands` của Luyện Ngục, [luyen-nguc.md](luyen-nguc.md#cấu-hình); xem trước đồ rơi nhận thêm `draft.luyen_nguc`); `gold_bar` ([Thanh vàng](#thanh-vàng)); `mob_ai` ([Độ khôn quái](#độ-khôn-quái)); `elements` ([Hệ số theo hệ](#hệ-số-theo-hệ)); `item_groups` ([Nhóm vật phẩm](#nhóm-vật-phẩm)); `pets` ([Thú cưng](#thú-cưng)); `spend_event` ([Mốc tiêu](#mốc-tiêu)); `snow_event` ([Sự kiện Noel](#sự-kiện-noel)); `pin_lock` (`open_hours`, [Khoá đồ](pin-lock.md)); `trials` ([Thập Nhị Ải](#thập-nhị-ải)). Dạng JSON giống world.toml (snake_case).
- **Áp dụng** = kiểm cả catalog như lúc khởi động (`Catalog::problems`) rồi đổi `CatalogCell` (một `RwLock<(Arc<Catalog>, shop_version)>`): trận và việc đang chạy giữ bản cũ tới khi xong, việc mới đọc bản mới (`Shared::cat()`). Sửa `shops` hay `kim_exchange` thì tăng `shop_version` cùng lúc thay bản (một khoá). Gói Shop, menu Đổi Kim lấy dữ liệu và phiên bản từ cùng một bản (`load_versioned`); Buy, Đổi Kim có phiên bản khác thì bị từ chối với câu `Cửa hàng vừa cập nhật, hãy mở lại` và nhận lại cửa hàng mới. Trong transaction mua còn so cửa hàng (hay tỉ giá) với đúng bản người chơi đã thấy, nên admin đổi xen giữa lúc kiểm và lúc mua cũng không bán theo giá chưa thấy.
- **Thử trước**: mọi lệnh ghi nhận `dryRun=true`: kiểm, trả khác biệt từng ô (`changes: [{path, before, after}]`, mảng so theo `id`, `slot`, `spawn`, `code`, `level`, `min_level`, `row`, `item`), không lưu, không ghi lịch sử. Bản thử **không qua kiểm vẫn trả 200** với `applied: false`, lỗi trong `problems` (mảng câu) và `changes: []`; chỉ khi áp dụng thật (không `dryRun`) mới là 400 kèm `details.problems`. `version` cũ thì 409 cả khi thử.
- **Cảnh báo** (`warnings`, không chặn): nhiệm vụ bị bỏ hay ít bước hơn world.toml (xem [Dữ liệu thế giới](#dữ-liệu-thế-giới)); dòng cửa hàng khác mặc định: giá dưới 50% hay trên 200% giá mặc định; Pháp sư tách đá trả nhiều hơn số đá đập lên cấp đó mà lãi hơn hay phí, Kim thấp hơn mặc định ([smith.md](smith.md#dữ-liệu)); hộp mở ra quà hiếm nhiều hơn hay kỳ vọng cao hơn phí, đổi khoảng chỉ số, % phẩm chất, cường hoá của trang bị ([dưới đây](#mở-hộp-trang-bị-quà-lên-cấp)); bảng EXP đổi cấp tối đa, cấp đổi quá 50%, mốc thấp hơn làm người chơi lên cấp ngay; luật Chợ trời khác mặc định ([Bảng EXP, Chợ trời](#bảng-exp-chợ-trời)); cánh khác mặc định, điểm mỗi cấp chỉ cho lần lên cấp sau, thanh nội lực nhỏ hơn kỹ năng, số Đấu Trường đổi mà lời Luật/Thưởng chưa đổi, quá 5 trận một phiên ([dưới đây](#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân)). Lỗi (`problems`, chặn): như lúc khởi động, ví dụ món không có, ô trùng, giá Xu thấp hơn giá cửa hàng mua lại (mua bán vòng sinh Xu).
- **Màn Cửa hàng** (`admin/src/pages/shops/ShopsPage.tsx`, `admin/src/lib/shops.ts`): ô **Trả bằng** chọn Xu, Kim (`currency`) hay **Vật phẩm** (`pay_item`, chọn món; chọn Vật phẩm lần đầu gợi ý món của world.toml, không có thì 716 Lệnh bài Lôi Đài; về Xu/Kim thì bỏ trường `pay_item`). Mỗi dòng có cột **Giới hạn tuần** (`week`, 0–65.535, 0 là bỏ trường = không giới hạn; dùng được cho mọi cửa hàng, server đếm theo nhân vật, làm mới 0 giờ thứ Hai, [shops.md](shops.md#giới-hạn-tuần)). Dưới ô giá ghi hiệu lực: "trả bằng 30 × Lệnh bài Lôi Đài" hay "trả 1.500 Xu"; dưới ô tuần "tối đa 3/tuần" hay "không giới hạn", kèm số mặc định khi khác world.toml. Trang kiểm ngay như `shops::config::problems` (tên 1–100 ký tự, 1–65.535 dòng, ô trùng, `pay_item` và món có thật khi đã tải bảng món, giá 1..=10¹², trả bằng vật phẩm giá tối đa 999 và không so với giá NPC mua lại, giá Xu không thấp hơn giá mua lại) và hiện "Server sẽ từ chối bản này"; Kiểm tra / Áp dụng vẫn do server kiểm. Không đổi API: `ShopDef.pay_item`, `ShopRowDef.week` đã có trong `PUT /config/shops` từ đợt 2 Đấu Trường.
- **Hai người sửa cùng lúc**: gửi `version` đọc được; khác dòng mới nhất thì 409. Mọi lệnh ghi cấu hình chạy lần lượt (`config_lock`).
- **Khởi động** (`Shared::apply_saved`): áp dụng dòng mới nhất của từng mục theo thứ tự `tuning::KEYS`: mục được nhắc tới đi trước (`level_exp` (cấp tối đa) trước mọi mục có cấp, rồi `maps`, `npcs`, `portals`, `mobs`, `spawns`, `quests`, `item_groups` (rương của `drop_bands`, `luyen_nguc` trỏ tới nhóm), rồi đồ rơi, cửa hàng, Đổi Kim, `map_bosses`, `gift_codes`, `lucky_flip`, `smith`, `crafts`, `welfare`, `daily`, `world_bosses`, `open`, `gear`, `pets`, `level_mail`, `market`, `alerts`, `donate`, `battle`, `character`, `elements`, `auto`, `activity`, `arena`, `clan_camp`, `clan_raid`, `clan_siege`, `ground`, `luyen_nguc`, `clan_rules`, `gold_bar`, `mob_ai`, `clan_core`, `pin_lock`, `referral`, `clan_war`, `profile`; mục mới không nhắc tới mục nào thì thêm ở cuối hay cạnh mục cùng chủ đề, mục được nhắc tới đi trước mục nhắc tới nó), để bản sửa nâng cấp tối đa, thêm NPC hay chỗ đứng mới mà nhiệm vụ, cửa hàng, boss nhắc tới vẫn áp dụng được. Bản nào lỗi thì **thử lại một lần** sau khi mọi mục khác đã áp dụng (bản hạ cấp tối đa chỉ hợp lệ khi bản sửa quái, nhiệm vụ đi sau đã bỏ nội dung cấp cao; test `a_lower_max_level_applies_after_the_keys_it_depends_on`). Vẫn lỗi (ví dụ món đã bị xoá khỏi world.toml) thì bỏ qua, chạy mặc định của mục đó, in `Cảnh báo cấu hình: Bỏ qua bản sửa …` và `GET /config` trả lỗi ở `invalid`; server vẫn chạy. Vì lúc đó server chạy số khác số quản trị viên đã đặt (giá, tỉ lệ về mặc định của world.toml), việc này không được để lẫn trong các dòng cảnh báo: lúc khởi động server ghi thêm **một dòng `error!`** liệt kê mọi mục bị bỏ qua (`Cấu hình: N bản sửa đã lưu không còn hợp lệ … server đang chạy giá trị mặc định của world.toml cho: shops, drop_bands`), và trang quản trị hiện **băng đỏ trên mọi trang** (`admin/src/components/config/InvalidConfigBanner.tsx` trong `AdminLayout`, đọc `GET /config` mỗi phút và sau mỗi lần Áp dụng; tài khoản có quyền Xem cấu hình mới thấy) ghi rõ server đang chạy mặc định cho các mục đó, mỗi mục một đường dẫn tới màn sửa và vài lỗi đầu. Băng không đóng được, mất khi mục đó được Áp dụng lại hay Về mặc định (`CatalogCell::replace` bỏ mục khỏi `invalid`). Bản áp dụng được mà làm trên world.toml cũ (`defaultChanged`) cũng in một dòng `Cảnh báo cấu hình: Bản sửa <key> (phiên bản N) làm trên world.toml cũ …`; server vẫn chạy bản sửa đó.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /config` | | | `[{key, label, overridden, version, at, actor, note, invalid, defaultChanged, baseUnknown}]` |
| `GET /config/{key}` | | 404 khi không có mục | như trên, thêm `value` (đang chạy), `default` (world.toml) |
| `PUT /config/{key}?dryRun=` | `{value, version?, note?}` | 400 với `details.problems` (thử trước: 200, lỗi ở `problems`); 409 `version` cũ; ghi chú ≤ 200 ký tự | `{key, applied, version, problems, warnings, changes}` |
| `DELETE /config/{key}?dryRun=&version=&note=` | | về mặc định (lưu dòng `value` NULL); kiểm như `PUT` (`tuning::reset` chạy `Catalog::problems`): mục khác đã sửa trỏ tới thứ chỉ bản sửa này có (bảng rơi trỏ tới nhóm vật phẩm mới, nhiệm vụ trỏ tới NPC mới…) thì 400 | như trên |
| `GET /config/{key}/history?limit=&offset=` | | `limit` tối đa 100 | trang `{id, at, actor, note, reset, value}`, mới nhất trước |
| `POST /config/{key}/restore/{id}?dryRun=&version=&note=` | `{}` | 404 khi không có dòng của mục đó; dòng về mặc định thì về mặc định; giữ `base_hash` của dòng cũ | như `PUT` |
| `POST /config/{key}/keep?dryRun=` | `{version?, note}` | Giữ bản sửa ([Báo lệch world.toml](#báo-lệch-worldtoml)): 400 khi mục đang chạy mặc định (chưa sửa, đã về mặc định, bản sửa lỗi) hay thiếu ghi chú (thử trước không cần); 409 `version` cũ (bỏ trống thì lấy bản đang chạy lúc gọi) | như `PUT`, `changes: []` |
| `GET /config/drops/mobs` | | | `[{id, name, level, boss, drops, defaultDrops, overridden, dropOne, none, defaultNone, band}]` (`drops` có tên món và `unlocked`; `dropOne` là cờ `drop_one` của world.toml: rớt nhiều nhất một món, `chance` là trọng số, chỉ đọc; `none`, `defaultNone` là trọng số "không rơi gì" đang chạy và của world.toml) |
| `GET /config/drops/preview?mob=` | | 404 khi không có quái | `{mob, name, level, rates, rewardMaxGap, current, draft: null}` |
| `POST /config/drops/preview` | `{mob, draft: {drop_bands?, mob_drops?, drop_quality?}}` | 400 khi bản nháp lỗi | như trên, `draft` tính theo bản nháp |
| `GET /config/shops/npcs` | | | `[{id, name, map, mapName, shops}]` |
| `POST /config/drops/curve` | `{draft?: {drop_bands?, mob_drops?, drop_quality?}}` | 400 khi bản nháp lỗi | mọi quái thường theo cấp: `[{mob, name, level, current: {xu, items}, draft}]` (biểu đồ ở các tab đồ rơi của màn Quái & đồ rơi) |
| `POST /config/mob-ai/smartness` | `{weights: [AiWeights]}` (1–64 bộ) | 400 khi rỗng hay quá 64 | `{smart: [%]}`: [Độ khôn quái](#độ-khôn-quái) |
| `POST /config/mob-ai/weights` | `{base: AiWeights, smart}` (% 0–100) | 400 khi `smart` ngoài 0–100 | `{ai, smart}`: bộ cùng tính cách có độ khôn gần `smart` nhất và độ khôn thật của nó |
| `GET /config/export` | | | `{toml, keys}`: [Xuất TOML](#xuất-toml) |

Xem trước đồ rơi (`ground::expect`) là kỳ vọng mỗi trận thắng, đã tính sự kiện đang chạy (`rates`): `{band, rows: [{source (mob, band), chance, items, min, max, avgQty, quality, unlocked}], xu, items, anyItem, nothing, none, unlockedItems, gearByQuality}`; `anyItem` là xác suất có ít nhất một món (không kể tiền), `nothing` xác suất trận không rơi gì cả kể cả tiền (dòng độc lập: tích phần không ra của mọi dòng; `drop_one`: phần "không rơi gì"), `none` phần dòng "không rơi gì" của quái `drop_one` (quái khác 0), `unlockedItems` số món không khóa trung bình, `gearByQuality` là số trang bị kỳ vọng theo Thường, Hiếm, Quý, Sử Thi. Mọi số là của một trận thắng **được rơi đồ**: chênh quá `rewardMaxGap` cấp (`[battle] reward_max_gap`), boss thế giới, tỷ thí không rơi gì; ô xem trước của trang quản trị ghi rõ điều này, có "% trận không ra món nào" (1 − `anyItem`, kèm `nothing`) và "Món không khóa".

### Báo lệch world.toml

Bản sửa là **bản chép cả mục** lúc lưu. world.toml đổi sau đó (commit mới, sinh lại cửa hàng, thêm trường mới) thì server vẫn chạy bản chép cũ; cờ này cho admin biết.

- **Dấu mặc định:** mỗi lần lưu một bản sửa (`PUT`, `PATCH /map-bosses/{spawn}`, Giữ bản sửa) ghi `config_versions.base_hash` = SHA-256 (hex, 64 ký tự) của JSON chuẩn mục đó trong world.toml đang nạp (`tuning::default_canonical`: khoá object xếp theo chữ, không khoảng trắng; `mob_drops` gồm đồ rơi của mọi quái, không chỉ quái khác mặc định). Hash tính một lần mỗi lần khởi động (`CatalogCell::default_hash`). Dòng về mặc định, dòng sự kiện (`events`) và dòng lưu trước migration 0041 có `base_hash` NULL. Quay lại bản cũ (`restore`) giữ `base_hash` của dòng cũ: bản làm trên world.toml cũ vẫn báo lệch. Sửa tiếp một bản sửa đang chạy (`PUT`, `PATCH /map-bosses/{spawn}`) cũng giữ `base_hash` của bản đó (cả NULL): các ô không đụng tới vẫn là số cũ, nên cờ chỉ tắt khi **Giữ bản sửa** hay **Về mặc định**; lưu khi đang chạy mặc định thì ghi hash hiện tại. `mob_drops` hash đồ rơi của mọi quái nên đổi đồ rơi một quái trong world.toml cũng bật cờ cho bản sửa không có quái đó (báo thừa, chấp nhận: so với mặc định cho thấy ô nào khác).
- **Cờ** trong `GET /config` và `GET /config/{key}`, chỉ khi đang chạy bản sửa (dòng mới nhất có `value` và không nằm trong `invalid`):
  - `defaultChanged`: `base_hash` có và khác hash world.toml hiện tại;
  - `baseUnknown`: `base_hash` NULL (không biết world.toml có đổi sau đó không).
  Về mặc định, chưa sửa lần nào, bản sửa lỗi lúc khởi động: cả hai `false`.
- **Khởi động** in `warn` cho mỗi mục có `defaultChanged` (xem Khởi động ở trên).
- **Trang quản trị** (`ConfigBar`): thẻ đỏ "world.toml đã đổi sau bản sửa này" (hay thẻ "không rõ gốc") và khung nhắc với ba nút:
  - **So với mặc định**: bản đang chạy so với world.toml hiện tại, là dry run của `DELETE /config/{key}` (không đổi gì; nút này cũng có ở hàng nút chính khi mục đang sửa). Về mặc định lúc này bị chặn (boss thế giới đang mở phiên, mục khác tham chiếu tới) thì `changes` vẫn là khác biệt thật, `problems` hiện thêm thành khung cảnh báo;
  - **Chép mặc định vào nháp**: nạp `default` vào nháp trên trình duyệt, chưa lưu; sửa tiếp rồi Áp dụng như thường (khác **Về mặc định**: lưu ngay dòng NULL);
  - **Giữ bản sửa**: `POST /config/{key}/keep`, lưu lại đúng bản đang chạy với dấu world.toml hiện tại (tắt cờ), ghi chú bắt buộc, qua thử trước và hộp xác nhận, lịch sử thao tác `config.<key>.keep`. Dùng được cả cho dòng không rõ gốc để ghi dấu.
- Màn **Tổng quan cấu hình** (`/config`) đếm và lọc các mục theo cờ này.

Test: `config_flags_a_world_toml_change_after_a_saved_override` (router: lưu, dựng lại server với world.toml khác thì cờ bật và có cảnh báo, đổi mục khác thì không; So với mặc định; Giữ bản sửa cần ghi chú, 409, tắt cờ; quay lại bản cũ bật lại; về mặc định tắt; dòng NULL là `baseUnknown`), `config_rows_keep_their_world_toml_hash_{in_memory,on_postgres}` (`base_hash` đọc lại đúng ở mọi hàm `ConfigStore`, `apply_saved` cảnh báo), core `default_canonical_is_stable_sorted_and_follows_world_toml`.

### Xuất TOML

`GET /config/export` (nút **Xuất TOML** ở mọi màn cấu hình) in các mục đang khác world.toml thành TOML (`core::tuning::export`), không đổi gì: mỗi mục có dòng chú thích `# ===== drop_bands: thay [[drop_band]] trong world.toml =====` rồi cả mục (`[[drop_band]]`, `[[gear.drop_quality]]`, `[[shop]]`, `[kim_exchange]`, `[lucky_flip]`, `[[map_boss]]`, `[[map]]`, `[[npc]]`, `[[portal]]`, `[[spawn]]`, `[[quest]]`, `[[gift_code]]`, `[smith]`, `[[craft]]`, `[welfare]`, `[daily]`, `[[world_boss]]`, `[[open]]`, `[gear]` trừ `[[gear.drop_quality]]` (gồm `[gear.wing]`), `[[level_mail]]`, `[battle]`, `[character]`, `[auto]`, `[activity]`, `[arena]` (gồm `[arena.ranked]`, `[[arena.ranked.weekly_rewards]]`), `[clan_camp]`, `[clan_raid]`, `[clan_siege]` (gồm `[[clan_siege.chau]]`), `[clan_war]`, `[ground]`, `[luyen_nguc]`, `[clan_rules]`); `mob_drops` in `# [[mob]] id = 7 (Sói Xám)` và dòng `drops = [...]` để thay trong `[[mob]]` đó; `mobs` cũng in `# [[mob]] id = …` rồi các dòng chỉ số đã đổi (`hp = …`), trường về mặc định (`exp`, `skills` theo công thức) in `# bỏ dòng exp`. Chép vào data/world.toml, commit, rồi Về mặc định trên trang. Test `exported_toml_reads_back` đọc lại từng mục ra đúng dữ liệu.

### Pháp sư, Chế tạo, Phúc lợi, nhiệm vụ ngày, boss thế giới

Năm mục thêm 03/12 ([plan đợt 2](../../../docs/remake/admin-config-plan.md#đợt-2-0312-các-mục-worldtoml-admin-chưa-sửa-được)), sửa qua `/config/{key}` như các mục khác; mỗi mục thay cả bảng của world.toml, kiểm bằng `Catalog::problems`:

| Khoá | Thay | Luật riêng | Màn |
|---|---|---|---|
| `smith` | cả `[smith]` | các số trong code có mặc định đúng số đo, world.toml chép đủ (sinh bằng `tools/smith-to-toml.py`, [smith.md](smith.md#dữ-liệu)); số mới hiện ở lần hỏi giá sau | Pháp sư |
| `crafts` | cả `[[craft]]` | giữ `id` (client gửi mã công thức); kiểm như lúc khởi động ([craft.md](craft.md#cấu-hình)); `CraftList` mở sau đó thấy bảng mới | Pháp sư › Chế tạo (`/smith/crafts`) |
| `lucky_flip` | cả `[lucky_flip]` | ([lucky.md](lucky.md#cấu-hình)) | Lật hình may mắn (gồm đợt sự kiện và thưởng mốc; cảnh báo mốc không đạt được vì giới hạn ngày) |
| `spend_event` | cả `[spend_event]` | ([spend.md](spend.md#cấu-hình)); server tự đặt `event_id`, `milestone_seq`, `closed` | [Mốc tiêu](#mốc-tiêu) |
| `topup_event` | cả `[topup_event]` | mốc là số tiền nạp (đồng); server tự đặt `event_id`, `milestone_seq`, `closed` | [Mốc nạp](#mốc-nạp) |
| `snow_event` | cả `[snow_event]` | ([snow.md](snow.md#cấu-hình)); server tự đặt `event_id`, `box_seq`, `build_seq`, `closed` | [Sự kiện Noel](#sự-kiện-noel) |
| `referral` | cả `[referral]` | ([referral.md](referral.md#cấu-hình)) | [Mã giới thiệu](referral.md#trang-quản-trị) |
| `profile` | cả `[profile]` | loại tiền 0 Xu, 2 Kim; giá 0–1.000.000.000 ([profile.md](profile.md#cấu-hình)) | Kinh tế › Cửa hàng & Đổi Kim, tab Đổi tên & ngoại hình (`/shops`): hai thẻ Đổi tên, Ngoại hình, mỗi thẻ công tắc bật, "Trả bằng" (Xu / Kim) và "Giá" |
| `site` | cả `[site]` | link trống hay `https://`, tối đa 300 ký tự; hộp thông báo: tiêu đề tối đa 60 ký tự, lời một đoạn tối đa 300 ký tự ([site.md](site.md#cấu-hình)) | Hệ thống › Trang web (`/site`): bốn thẻ Tài khoản trên web, Tải game, Cộng đồng, Hộp thông báo (có xem trước). Trang web nhận bản sửa sau khoảng 30 giây |
| `welfare` | cả `[welfare]` | ([welfare.md](welfare.md#cấu-hình)) | Phúc lợi |
| `daily` | cả `[daily]` kể cả `[[daily.quest]]` | ([daily.md](daily.md#cấu-hình)) | Nhiệm vụ hằng ngày |
| `world_bosses` | cả `[[world_boss]]` | không thêm, bớt, đổi `spawn` (đồng hồ boss dựng phiên lúc khởi động); boss **đang mở phiên** mà bản sửa đổi boss đó thì bị từ chối (`Boss đang mở phiên, chờ phiên kết thúc rồi sửa`, cả khi thử) | Boss › Cấu hình boss thế giới (`/bosses/world`); cột "Sát thương / bình" (`vial_damage` của bậc) và ô "Bình Huyết Linh tối đa" (`vial_max`), [boss.md](boss.md#bình-huyết-linh); "Quà top": nút "Quà riêng cho hạng N" (`rank_rewards`, từ hạng 1, không quá "Số người top"), các hạng còn lại nhận `top_reward`; mỗi quà có nút "Thêm ô ngẫu nhiên" (`random`: mỗi ô một món theo vòng %, số lượng từ–đến, Khóa luôn / không / theo %, [boss.md](boss.md#ô-ngẫu-nhiên)) |

Boss thế giới: mỗi phiên giữ bản cấu hình riêng (`Pool::def`). Áp dụng xong admin gọi `Bosses::reconfigure` ngay; đồng hồ boss (`tasks/boss.rs`, 0,1 s) cũng gọi mỗi nhịp, nên bản sửa nào chưa vào được (boss vừa mở xen giữa) thì vào khi phiên đó hết. Không mở phiên: phiên đã xong giữ máu cũ (boss chết không hiện lại đầy máu; phiên sau lấy máu mới), boss chưa mở phiên nào lấy máu mới. Chỉ khi đổi giờ mở hay số phút mới tính lại lần mở tới: giờ mới đang trong khung mà boss đang chờ thì mở luôn, không thì lần tới theo giờ mới; bỏ lịch hằng ngày thì mở ngay, hay sau `respawn_secs` nếu vừa xong phiên. Đổi giờ tới muộn hơn trong cùng ngày sau khi đã xong phiên thì hôm đó có thêm một phiên. Lúc khởi động (`Shared::apply_saved`) phiên đang mở mà chưa ai đánh (chưa ai vào game) thì tính lại từ đầu theo bản đã lưu, như lúc dựng.

### Mở hộp, Trang bị, Quà lên cấp

Ba mục thêm 04/12 ([plan đợt 3](../../../docs/remake/admin-config-plan.md)), sửa qua `/config/{key}` như các mục khác:

| Khoá | Thay | Luật riêng | Màn |
|---|---|---|---|
| `open` | cả `[[open]]` | kiểm như lúc khởi động ([open.md](open.md#cấu-hình)); lần mở sau dùng bảng mới; lưu xong mọi người online nhận lại OpenFees, OpenChoosers, OpenPickers (`admin_support::resend_open_fees`) | Mở hộp (`/open`) |
| `gear` | `[gear]` trừ `[[gear.drop_quality]]` (sửa ở `drop_quality`) và `active_quality` (chỉ world.toml): `quality_percent`, `shop_quality`, `element_match_percent`, `sets`, `plus`, `kinds`, `wing` (`[gear.wing]`, từ 08/12), `costume` (`[gear.costume]`, từ 16/12) | kiểm như lúc khởi động ([items.md](items.md#cấu-hình)); áp dụng, về mặc định, quay lại xong thì **mọi người đang online nhận lại** CharacterInfo, đồ đang mặc, túi, độ bền | Trang bị (`/gear`) |
| `pets` | dòng chỉ số của `equip` ở mỗi `[[item]]` ô `pet` (thêm 11/12, [Thú cưng](#thú-cưng)) | sửa số, thêm, bỏ dòng; không thêm, bớt loài thú; áp dụng xong mọi người đang online nhận lại như `gear` | Trang bị › Thú cưng (`/gear/pets`) |
| `level_mail` | cả `[[level_mail]]` | mốc ≥ 2 và không trùng, món có trong catalog, quà kiểm như quà thư ([mail.md](mail.md#thư-quà-đạt-cấp)); lần lên mốc sau gửi quà mới | Quà lên cấp (`/level/mail`) |

- **Hộp chọn loại đồ** (`choose`, [open.md](open.md#hộp-chọn-loại-đồ)): công tắc "Người chơi chọn loại đồ" ở từng hộp; cần đúng một quà trang bị. Form gọn (`ChooseBoxForm`) có ô Khóa ba kiểu như cột Khóa của bảng đầy đủ (Ngẫu nhiên mở vòng tròn kéo %); "Sửa chi tiết" mở bảng đầy đủ.
- **Hộp chọn món** (`pick`, [open.md](open.md#hộp-chọn-món)): công tắc "Người chơi chọn món" ở từng hộp, bật thì tắt chọn loại đồ; chỉ quà món, không tiền, không lặp, tối đa 15 quà (`pickProblem` như `pick_problems` của server). Hộp chọn món ẩn cột % ra, Giá trị TB, vòng %, tắt nút Thêm quà trang bị; ô kỳ vọng đổi thành "Quà đáng giá nhất người chơi chọn được" so với phí (người chơi luôn chọn quà đó), cảnh báo % ra quà hiếm không xét.
- **Mở hộp**: cảnh báo (không chặn) khi một hộp khác mặc định có quà hiếm (đá cấp ≥ 5, món đập được khác như trứng, trang bị Sử Thi) ra nhiều hơn 3 lần % mặc định hay mặc định không có, và khi kỳ vọng mỗi lần mở cao hơn phí. Kỳ vọng (`open::expected_value`) = Σ % ra × số lượng trung bình × giá một món: Xu tính 1; Kim theo Đổi Kim; món theo `sell`, không có thì giá rẻ nhất ở cửa hàng NPC; món chưa có giá nào tính 0 và quà trang bị lấy giá trung bình các món mẫu của bảng, khi đó số là "ước". Trang dùng cùng cách tính (`admin/src/pages/open/openMath.ts`).
- **Trang bị**: client Unity không tự tính số nào của `[gear]` (`ItemCatalog` không có chỉ số; chỉ số món đi trong bản ghi món, chỉ số nhân vật trong CharacterInfo, dòng "Đúng hệ", "Bộ cùng hệ" trong GearBonus), nên mọi ô sửa được; trang chỉ khoá vị trí, bậc, tên chỉ số của mỗi dòng `kinds`. Chỉ số trang bị tính lại từ mã bốc mỗi lần đọc, nên đổi `kinds`, `quality_percent`, `plus` là đổi chỉ số **mọi món đã có**: cảnh báo nói rõ điều này. Gửi lại cho người online: admin gọi `admin_support::resend_gear` → `Presence::refresh_all` xếp một sự kiện `Refresh` vào hàng đẩy của từng kết nối; vòng xử lý gói của kết nối đó (`handlers::gear::refresh`) đọc lại nhân vật và gửi CharacterInfo, Equipment, Bag, Durability theo catalog mới, nên không đè lên việc đang chạy dở. Kết nối chưa vào game hay đang chuyển bản đồ thì bỏ qua (lúc vào bản đồ đã đọc bản mới). Đang trong trận thì chờ trận xong mới gửi (`Conn::gear_stale`, vòng phiên ở `router.rs`): trận giữ chỉ số lúc vào trận. Lưu mà không số nào đổi (Giữ bản sửa, lưu lại y nguyên) thì không gửi lại gì (cả quái, boss).
- **Cánh** (`wing`, trang Trang bị › Cánh `/gear/wings` từ 14/12, trước là tab của `/gear`; thêm 08/12): `lines` (số dòng mỗi cánh), `step` (mỗi cấp + cộng `[nhỏ, lớn]`), `pool` (mỗi dòng: `stat` chỉ xem, khoảng gốc `min`–`max`, trần `cap`, `weight` sửa bằng % như bảng chọn theo trọng số), `plus_cap` (trần + theo **cấp nhân vật**, `max_level` tăng dần, `plus` không giảm, ≤ 16; rỗng thì theo trần của Pháp sư). Kiểm: `lines` 1…số dòng `pool` khi có `pool`, `min` ≤ `max` ≤ `cap` ≤ 1.000, `weight` > 0, không trùng chỉ số, `step[0]` ≤ `step[1]`. Chỉ số cánh tính lại từ mã bốc mỗi lần đọc, theo bảng lúc cánh được bốc (`gear::wing_lines`, `WingRules::table_of`; trần + ở `smith::item_plus_cap`): đổi `lines`, `pool`, `step` chỉ áp cho cánh mới và cánh tẩy lại, **cánh đã có giữ nguyên dòng** ([Sửa bảng dòng](items.md#sửa-bảng-dòng); cảnh báo `gear.wing khác mặc định`); đổi `plus_cap` chỉ chặn lần nâng sau, cánh đã quá trần giữ nguyên. **Hạ server về bản trước bản có số bảng dòng** sau khi đã sửa bảng: bản cũ không nhận `version`, `former` (`deny_unknown_fields`) nên bỏ cả bản sửa `gear` và chạy `[gear]` của world.toml, còn mã bốc có số bảng thì đọc sai. Gửi lại cho người online như các ô khác của `gear`. Bản sửa `gear` lưu trước 08/12 không có `wing`: server lấy cánh của world.toml (serde default), nên vẫn áp dụng được. Dấu mặc định của `gear` (`default_canonical`) nay gồm `wing`, nên bản sửa `gear` đã lưu sẽ báo **“world.toml đã đổi sau bản sửa này” một lần** sau khi cập nhật server; xem So với mặc định (chỉ khác ở `wing` nếu world.toml không đổi gì khác) rồi bấm Giữ bản sửa. **Hạ server về bản trước 08/12:** từ bản này mọi lần lưu `gear` (cả Giữ bản sửa) ghi thêm `wing`; bản server cũ có `deny_unknown_fields` nên báo bản sửa `gear` lỗi và chạy `[gear]` của world.toml (chỉ số mọi món đổi theo). Trước khi hạ bản, quay `gear` về một phiên bản lưu trước 08/12 (Lịch sử) hay về mặc định.
- **Cánh riêng** (`wing.items`, 14/12): `[{ item, lines, pool }]`, mỗi cánh một số dòng và bảng dòng thay bảng chung ([items.md](items.md#cánh)). Kiểm như bảng chung, thêm: món phải là cánh, không khai hai lần, `pool` có ít nhất một dòng, chỉ nhận chỉ số % (`Stat::percent`). Cảnh báo `gear.wing.items` nêu mã các cánh đổi dòng. Không cánh nào riêng thì không in trường này, nên dấu mặc định và bản sửa đã lưu không đổi. Trang Cánh dùng chung khoá `gear`: thay nút Về mặc định (áp cả khoá) bằng **Cánh về mặc định** (chỉ phần cánh, vào nháp); Lịch sử › Quay lại vẫn trả cả khoá. Hạ server về bản trước 14/12: bỏ hết cánh riêng trước, không thì bản cũ báo bản sửa `gear` lỗi (`deny_unknown_fields`).
- **Cải trang** (`costume`, trang Trang bị › Cải trang `/gear/costumes`, 16/12): `costume` cùng cấu trúc với `wing`,
  kể cả bảng riêng từng bộ, thêm `plus_percent` (18/12, 0–1.000): mỗi cấp + mọi dòng tăng ngần đó % gốc, thay `step`; khi có thì dòng nhận cả chỉ số
  thẳng (`min` ≤ `max` ≤ 1.000.000, dòng % ≤ 1.000) và không dùng `cap`; 0 thì không nâng cấp được ([items.md](items.md#cải-trang)). Bản sửa
  `gear` lưu từ 16/12 tới trước 18/12 có sẵn `costume` kiểu cũ (dòng %) và **vẫn chạy kiểu đó** sau khi cập nhật server: trang báo, bấm **Cải trang về mặc
  định** rồi Áp dụng để sang chỉ số thẳng. Hạ server về bản trước 18/12: bản cũ báo bản sửa `gear` có `plus_percent` lỗi
  (`deny_unknown_fields`), quay `gear` về phiên bản cũ trước. Bản sửa `gear` lưu trước 16/12 không có trường này thì lấy theo world.toml. Số ngày của từng món đặt ở nơi phát: Mở hộp, tặng đồ, gửi thư.
<a id="thú-cưng"></a>

- **Thú cưng** (`pets`, tab Thú cưng của màn Trang bị, thêm 11/12): `[{id, lines: [{stat, value}]}]`, mỗi loài thú (món có `equip.slot = "pet"`) một dòng, `lines` là các dòng chỉ số gốc như trường của `equip` (`hp_pct`, `absorb`…, [items.md](items.md#thú-cưng)); dòng gốc không tăng theo +N, dòng Khai Linh cộng thêm sửa ở `smith` (`spirit`). `GET` trả đủ mọi thú theo thứ tự món trong world.toml; thú không có trong bản sửa lấy dòng của world.toml (`tuning::pets::put`). Kiểm: mã là thú của world.toml (không thêm thú: client vẽ thú theo mã hình), không trùng mã, 1–3 dòng mỗi thú (bản ghi món gửi tối đa 10 dòng; Khai Linh thêm 3 dòng, thú Khai Linh kiểu cũ còn tới 7 dòng khác nhau, không gộp với dòng gốc: 3 + 7 = 10), không trùng chỉ số, dòng % (`Stat::percent`: chí mạng, hấp thu, cản đòn, % sinh lực…) 1–100, dòng số thẳng 1–1.000.000; câu lỗi có mã thú (`pets: thú 424 dòng pierce cần 1–100`). Dòng thú đọc từ `equip` mỗi lần tính (`gear::base_lines`, món `fixed`), nên đổi là đổi **mọi thú đã có**, kể cả thú đang đeo: cảnh báo mỗi thú khác mặc định. Lưu xong gửi lại cho người online như `gear` (`admin_support::resend_gear`). Xuất TOML in dòng `equip = { ... }` đầy đủ của từng thú đã đổi, thay cả dòng `equip` của `[[item]]` đó. Trang: mỗi thú một hàng (chọn chỉ số, ô số, bỏ dòng, Thêm dòng, Về mặc định từng thú), cột "Người chơi thấy" và dòng mặc định; câu lỗi chép theo server (`admin/src/lib/pets.ts`). Tab Linh thú lấy danh sách thú (ô "Chỉ cho thú") từ `GET /items/all` (món ô `pet`), không ghi sẵn.

<a id="bình-kinh-nghiệm"></a>

- **Bình kinh nghiệm** (`exp_potions`, tab Bình kinh nghiệm của màn Bảng EXP `/level/potions`, quyền Phần thưởng, thêm 28/12): `[{id, exp}]`, mỗi món có `use.exp` một dòng ([items.md](items.md#bình-kinh-nghiệm)); `exp` 1..=`EXP_POTION_MAX` (100 tỉ). Bình vắng mặt trong bản sửa lấy lại số của world.toml; không thêm bình (game vẽ món theo bảng vật phẩm của nó: món không có `use.exp` trong world.toml bị từ chối). Lưu xong lần dùng kế tiếp theo số mới, không cần gửi lại gói nào (client không giữ số EXP của bình). Trang cho biết một bình đủ lên mấy cấp ở vài cấp mẫu, tính theo `level_exp` đang chạy. Xuất world.toml: dòng `use = { exp = N }` của từng bình khác mặc định.
- **Quà lên cấp**: bản sửa chỉ có `level` và quà (`xu`, `items`); tiêu đề, nội dung thư theo bản dịch của server (`Quà đạt cấp N`), không sửa ở đây. Người đã qua mốc trước lúc sửa không được gửi bù; đã nhận mốc đó (khoá thư `level:<N>`) thì không nhận lại.

### Trận, nhân vật, tự động, năng động, Đấu Trường, Sứ quân

Bảy mục thêm 08/12 (`core::tuning`, ô chỉ world.toml ở `tuning/pinned.rs`), sửa qua `/config/{key}` như các mục khác. Không mục nào
cần khởi động lại server hay bản client mới: mọi số client cần đều đi trong gói của server, trừ các ô **chỉ sửa trong world.toml**
ở cột cuối.

**Ô chỉ sửa trong world.toml.** Mã bản đồ, NPC, quái, chỗ đứng, chữ dòng menu NPC (server so dòng người chơi chọn với chữ này),
số mà client Unity cũng giữ cố định, và các ô mà dữ liệu người chơi đã lưu theo mã (mã, số cấp Binh pháp; mục, món Quân nhu; số
ải Tiễu phỉ). Bản sửa vẫn mang các ô này trong JSON nhưng **luôn lấy theo world.toml** khi áp dụng (`Patch::apply`), nên bản đã
lưu vẫn chạy đúng khi world.toml đổi chúng. `PUT /config/{key}` gửi ô khác world.toml thì bị từ chối (400, mỗi ô một câu
`<key>: <đường dẫn> chỉ sửa được trong world.toml (world.toml: <số>)`, `tuning::locked`); quay lại bản cũ, Giữ bản sửa, khởi
động không kiểm (ô đó tự theo world.toml). Trang quản trị hiện các ô này ở khung "Chỉ sửa trong world.toml" kèm lý do.

| Khoá | Thay | Sửa được | Chỉ sửa trong world.toml | Lúc nào có tác dụng | Màn |
|---|---|---|---|---|---|
| `battle` | `[battle]` | lượt (`turn_secs`, gửi trong gói bắt đầu trận), sát thương (`level_gap`, `defense_k`, `miss_scale`, `crit_multiplier`), công thức hụt (`miss_mode`, `miss_k`, `miss_min`, `miss_max`; [battle.md](battle.md#công-thức-hụt)), né kỹ năng (`skill_miss_rate`; [battle.md](battle.md#né-kỹ-năng)), chí mạng (`crit_cap`, `crit_mode`, `crit_k` ([battle.md](battle.md#công-thức-chí-mạng)), `skill_crit_rate`, `skill_crit_multiplier`, `skill_crit_on_k`; [battle.md](battle.md#chí-mạng-kỹ-năng)), EXP/Xu thắng trận, thua trận, độ bền, `mob_skill_chance`, `timed_blow_secs`, `revive_hp_percent` | `rage_full` (client `RemoteBattleSpec.RageFull` = 100), `mob_skill_level` (client `RemoteBattleSpec.MobSkillLevel` = 1) | ngay từ lượt sau, kể cả trận đang đánh (server đọc mỗi lượt); riêng `turn_secs` client nhận lúc bắt đầu trận nên mỗi trận giữ số lúc vào trận (`Fight::turn`, `Live::turn_secs` của Khiêu chiến, cả gói Xem trận): trận mới theo số mới, trận đang đánh giữ số cũ, không mất lượt sớm hơn đồng hồ | Trận & nhân vật › Luật trận (`/battle`): thẻ Hụt cạnh thẻ Chí mạng, dưới là khung **Tính thử và so sánh** (`HitCalculator`, `lib/hitCalc.ts`): nhập Chính xác, Né tránh, Chí mạng hai bên (có mẫu nhanh, nút đổi chỗ), xem A đánh B và B đánh A: đòn kiếm hụt, kỹ năng bị né, chí mạng đòn kiếm và kỹ năng, sát thương trung bình mỗi đòn kiếm (tính cả hụt và chí mạng), theo cột Game gốc (world.toml), Đang chạy và Bản nháp (chênh so với đang chạy); hai bản giống nhau gộp một cột; đường cong hụt theo Né tránh B, chí mạng theo Chí mạng B |
| `character` | `[character]` (không gồm `[[element]]`, khoá `elements`) | mọi ô | (không có) | chỉ số tính lại mỗi lần đọc; lưu xong người online nhận lại CharacterInfo (`admin_support::resend_character` → `Presence::refresh_all`, đang trong trận thì chờ trận xong). `points_per_level`, `skill_points_per_level` chỉ cho **lần lên cấp sau** (điểm đã cộng không tính lại, kể cả Tẩy điểm); `vitality_per_level` tính theo cấp nên đổi cả nhân vật cũ; `mp_max` gửi trong gói trận | Trận & nhân vật › Chỉ số nhân vật (`/battle/character`) |
| `elements` | `[[element]]` ([Hệ số theo hệ](#hệ-số-theo-hệ)) | mỗi hệ đã có (theo `id`): `start`, `attack_stat` (power, agility, inner), `attack_mul`, `attack_power_mul`, `attack_add`, `hp_per_vitality`, `accuracy_per_agility`, `evasion_per_agility`, `crit_agility_divisor` | `id`, `name` (client Unity tự vẽ tên hệ theo mã, server chỉ dùng tên trong lời Pháp sư); thêm, bỏ hệ | như `character`: chỉ số tính lại mỗi lần đọc, lưu xong người online nhận lại CharacterInfo. `start` cộng vào **mọi** nhân vật của hệ (tiềm năng = `start` + điểm đã cộng, `stats::base`), không chỉ nhân vật mới | Trận & nhân vật › Chỉ số nhân vật (`/battle/character`), khung Hệ số theo hệ |
| `auto` | `[auto]` | `level` (gửi trong AutoStatus; số 10 trong client chỉ là số tạm), `free_minutes`, `unlimited` | (không có) | lần kiểm giờ sau (`handlers::auto::watch`); tắt `unlimited` lúc đang chạy chỉ tính giờ từ lúc tắt | Năng động & tự động › Giờ tự động (`/activity/auto`) |
| `activity` | `[activity]` | trần điểm tuần (`need`), điểm mỗi việc, mốc trận thắng; Đổi vật phẩm `items` (12/12: món, số lượng, khoá, điểm, Xu (0 = không tốn Xu, không ghi khi 0), lần mỗi người mỗi tuần, suất mỗi tuần cả server; tối đa 20 dòng, không trùng món, [activity.md](activity.md#đổi-vật-phẩm)). Bản sửa lưu trước 12/12 không có `items` (production: phiên bản 221) chạy dòng của world.toml, lưu lại không thêm khoá, không báo khác world.toml (như `first` của `arena`); có `items: []` là bỏ hết dòng | `npc`, `label` (dòng menu) | lần cộng điểm, mở menu sau; lời và Cách tính điểm ghép từ số; menu đang mở giữ dòng cũ, bấm dòng đã sửa thì báo mở lại | Năng động & tự động › Điểm năng động (`/activity`), thẻ "Đổi vật phẩm (trừ điểm, Xu)" ở cột phải |
| `arena` | `[arena]`, `[arena.ranked]`, `[[arena.ranked.weekly_rewards]]`, `[[arena.titles]]` | `cooldown_secs`, `rules_text`, `reward_text`; cả `ranked` trừ bốn chữ dòng (cả `daily_fame`, `fame` của mốc tuần); cả `titles` (thẻ, danh hiệu, số ngày; tab Danh hiệu); cả `first` (tab Ai đi trước); cả `prize` (tab Phần thưởng khiêu chiến: hiện ẩn, loại tiền, phí, khoảng số góp, số trận mỗi ngày, [arena.md](arena.md#phần-thưởng-khiêu-chiến); lưu xong mọi người online nhận lại DuelPrizeRules, `admin_support::resend_duel_prize`) | `map`, chỗ vào/ra, ba NPC, mọi `*_label` (cả bốn của `ranked`), `duel_level` (client `ArenaSpec.DuelLevel` = 10), `invite_secs` (client `ArenaSpec.InviteSeconds` = 20) | lịch: phiên đang chạy mà lịch mới vẫn phủ giờ này (cùng ngày) thì nhận giờ đóng mới, không thì đóng ngay; `start_points` chỉ cho bảng điểm tuần mới; thưởng, ghép theo số mới từ lần sau | Đấu Trường (`/arena`) |
| `trials` | cả `[trials]` ([trials.md](trials.md)) | mọi số của luật, thẻ (`cards`), các ải (`gates`: thêm, bỏ, sửa), quà từng ải (`gifts`) | `npc`, `label` | ải vào sau khi lưu; trận đang đánh giữ số cũ | [Thập Nhị Ải](#thập-nhị-ải) |
| `clan_camp` | `[clan_camp]` | `stay_days` (≤ 255, gửi một byte); mỗi Binh pháp (theo `id`): `desc`, `clan_level`, `costs`, `effects`, `bonus` (giữ đúng số cấp), `warlord_turns` (Hiệu triệu: rỗng hay đủ số cấp); mỗi Quân nhu (theo `row`): `price`, `week`, `clan_level` | bản đồ, chỗ, NPC, chữ dòng, `fixed_maps`; mã, tên, `effect`, **số cấp** của Binh pháp; `row`, `item` của Quân nhu; thêm, bớt mục | tác dụng Binh pháp tính lúc dùng nên theo ngay; cấp đã nghiên cứu, lượt đã mua giữ nguyên | Luật Sứ quân › Doanh Trại (`/clan-rules`) |
| `clan_raid` | `[clan_raid]` | số quái mỗi ải (giữ số ải), `base_level`, ba mũ, `minutes`, `battles`, `weekly`, Phỉ tướng (`warlord_weekly`, `warlord_clan_level`, `warlord_hits`, `warlord_minutes`, `warlord_battles`, `warlord_prestige`, `warlord_fund`, `warlord_merit`, `warlord_reward`), `return_secs`, `check_secs`, `exp_permille`, Thanh thế, quân lương, quân công, `reward` | bản đồ, chỗ vào, NPC, chữ dòng, `mob`, `chief`, `warlord` (mã quái Phỉ tướng), `warlord_label`, số ải | `minutes` cho lượt khởi binh sau (lượt đang đánh giữ giờ hết); số quái cho ải mở sau; `check_secs` ở vòng kiểm sau (`handlers::clan::raid::run` đọc lại catalog mỗi vòng) | Luật Sứ quân › Tiễu phỉ (`/clan-rules/raid`) |
| `clan_siege` | `[clan_siege]`, `[[clan_siege.chau]]` ([12 châu](clan.md#12-châu)) | lịch (`declare_days`, `siege_day`, `start_minute`, `end_minute`), điểm (`soldier_points`, `general_points`, `min_points`), sức quái (`base_level`, ba mũ), `exp_permille`, thuế (`tax_xu`, `tax_xu_per_level`, `tax_prestige`), `leader_reward`, `stay_days`, `win_merit`, `check_secs`; mỗi châu (theo `id`): `level`, `xu_percent`, `stone_percent`, `raid_turns`, `warlord_turns` | `enter_label`, `leave_label` (chữ dòng NPC châu), `soldier`, `general` (mã quái thủ thành, có `[[spawn]]` ở bản đồ châu); mã, tên, `map`, `npc` của châu; thêm, bớt châu | lịch, điểm, thuế ở lần kiểm sau (`handlers::clan::siege::run` đọc lại catalog mỗi vòng); đổi lịch giữa tuần có tác dụng ngay cho tuần này; quyền lợi tính lúc dùng | Luật Sứ quân › 12 châu (`/clan-rules/siege`) |
| `clan_war` | `[clan_war]` ([Tranh Bá Sứ Quân](clan.md#tranh-bá-sứ-quân)) | `enabled`; lịch (`day`, `open_minute`, `start_minute`, `switch_minute`, `entry_end_minute`, `end_minute`); khu (`zones`, `zone_max`, `clan_zone_max`, `min_level`, `hold_secs`); chỗ (`spots` 1–20 chỗ, `boss_spots` 0–20 chỗ: hai bảng X, Y ở tab Chỗ đứng, tô đỏ chỗ ngoài bản đồ); boss (`boss_hp`, `boss_respawn_secs`, `boss_tiers`); Tàn Sát (`win_points`, `streak_bonus`, `end_streak_min`, `end_streak_points`, `protect_secs`, `same_foe_max`, `min_turns_for_points` (người thua bỏ trận trước N lượt: người thắng không điểm, 0–100, 0 = tắt), `same_device_points`, `same_device_days` (cùng máy = vào game từ cùng máy trong N ngày, 1–365, đọc lúc vào chiến trường), `announce_every`, `first`); quà (`stay_days`, `min_merit`, `join_merit` ≤ 1.000, `boss_prizes`, `pk_prizes`); `check_secs`, `flush_secs`, `settle_grace_secs` | `map`, `enter_npc`, `enter_label`, `leave_npc`, `leave_label`, `leave_map`, `leave_x`, `leave_y`, `boss_spawn` (`tuning::pinned::war`) | lần kiểm sau (`handlers::clan::war::run` đọc lại catalog mỗi vòng): lịch cho tuần đang chạy, điểm cho trận sau, quà cho lần chốt sau; điểm, sát thương đã có giữ nguyên | Luật Sứ quân › Tranh Bá (`/clan-rules/war`) |
| `clan_rules` | `[clan_rules]` (`filter`, `boss`) | mọi ô: từ cấm (`words`, tối đa 500, mỗi từ 1–30 ký tự, không trùng), `fold_tones`, `joined`; thưởng Bạch Hổ của sứ quân (`prestige`, `prestige_max`, `fund`, `fund_max`, `merit`, `lead_prestige` ≤ trần Xu / quân công 1.000.000, `reached_only`, `on_escape`) | (không có) | server đọc lại mỗi lần dùng: lần lập, sửa cáo thị, lời chat, phiên boss hết sau khi lưu ([clan.md](clan.md#lọc-từ-cấm), [Thưởng Bạch Hổ](clan.md#thưởng-bạch-hổ)) | Luật Sứ quân › Từ cấm, Bạch Hổ (`/clan-rules/words-boss`): danh sách từ dạng thẻ, ô thử chữ, bảng "Một sứ quân nhận mỗi phiên" với 1 / 5 / 20 người |
| `clan_core` | `[clan_core]` ([Số và luật](clan.md#số-và-luật)) | mọi ô: phí lập (`create_fee`, Kim) và cấp lập (`create_level`); bảng lên cấp `prestige_need`, `upgrade_cost` (đúng 9 ô, ô 1 = cấp 1→2); bảng theo cấp `upkeep`, `capacity` (đúng 10 ô, ô 1 = cấp 1); góp (`donate_min`, `xu_per_merit`, `donate_merit_week`); `strategists_max`, `commanders_max`, `elite_merit`; `win_prestige_week`; mục tiêu tuần (`goal_wins`, `goal_activity`, `goal_prestige`); `applications_per_player`, `applications_per_clan`, `invite_seconds` | cấp tối đa 10 (Uy danh mở ở cấp 10); hạn đơn 48 giờ, chờ 24 giờ sau khi rời, giải tán 24 giờ, nhường cần 3 ngày (client ghi sẵn các số này trong câu hộp thoại); độ dài tên, cáo thị, số cờ, khoảng cấp tối thiểu, số dòng mỗi trang, số dòng nhật ký (giữ theo game gốc, trong code) | ngay: sổ sứ quân giữ một bản (`Book::set_core`), đặt lại khi lưu (`admin_support::clan_core_changed`), lúc nạp sổ và mỗi lần quét nền; người online nhận lại Config (phí, cấp lập, số góp) và tự xin lại Mine (quân số, duy trì, cấp kế). Hạ quân số dưới số người đang có chỉ chặn người mới vào (xin, duyệt, mời); bớt chỗ Quân sư, Thống lĩnh chỉ chặn phong thêm; không đuổi, không hạ chức ai. `elite_merit` xét lúc sang tuần (như trước); duy trì trừ theo bảng lúc sang tuần; quản trị đổi cấp vẫn kiểm đủ chỗ, bù Thanh thế / quân lương không đổi cấp thì không kiểm | Luật Sứ quân › Luật chung (`/clan-rules/core`): một bảng mỗi dòng một cấp (quân số, duy trì, Thanh thế và Quân lương lên cấp kế; ô giảm dần tô đỏ), các ô còn lại theo nhóm, nhãn "Game gốc" / "Gốc một phần" / "Project đặt" cạnh mỗi ô |

- **Kiểm thêm** (cả lúc khởi động): `battle`: mũ EXP ≤ 3, hệ số EXP ≤ 1.000, `crit_multiplier`, `skill_crit_multiplier` 1–100, `crit_cap`, `skill_miss_rate` ≤ 100, `miss_min` ≤ `miss_max` ≤ 100, `miss_k`, `crit_k` > 0, `skill_crit_rate` ≤ 500, `level_gap`, `exp_gap_*` ≤ 1, số cấp ≤ 1.000;
  `character`: `crit_base_max` ≤ 100, `mp_max` > 0; `elements`: đủ ba hệ 1, 2, 4, không trùng, `start` 0–1000 mỗi ô, `attack_stat` không là vitality, `attack_mul`, `attack_power_mul`, `accuracy_per_agility`, `evasion_per_agility` 0–100, `attack_add` 0–10.000, `hp_per_vitality` 1–1000, `crit_agility_divisor` 0,1–1000; `activity`: `boss_level` ≤ cấp tối đa; `arena.ranked`: mốc thưởng tuần tăng
  dần, tối đa hạng 100, danh vọng mỗi lần ≤ 1.000.000; `arena.titles`: thẻ, danh hiệu có trong bảng vật phẩm, 1–3650 ngày, không trùng thẻ; `arena.prize`: phí ≤ 50 %, 1 ≤ ít nhất ≤ nhiều nhất ≤ 1.000.000.000, đang hiện thì cho chọn ít nhất một loại tiền; `clan_camp`: `stay_days` ≤ 255; `clan_raid`: `base_level` ≤ 1.000, Thanh thế, quân lương ≤ `XU_MAX`,
  `warlord_clan_level` 1–10, quà tối đa 20 món (cả `warlord_reward`); `warlord_hits` 1–100.000, `warlord_minutes`, `warlord_battles` như `minutes`, `battles`; `warlord_prestige`, `warlord_fund` ≤ `XU_MAX`; quái `warlord` phải có ít nhất một spawn (bản sửa `spawns` thiếu spawn 49005 thì kiểm báo lỗi); `clan_core` (`clan::base::problems`): `create_fee` ≤ 1.000.000 Kim, `create_level` 1–cấp tối đa (bảng EXP), `prestige_need` 1–`XU_MAX` và không giảm dần, `upgrade_cost` 0–`XU_MAX`, `upkeep` 0–1.000.000.000 (Mine gửi `u32`), `capacity` 1–255 (gói gửi `u8`) và không giảm dần (lên cấp không bớt chỗ), `donate_min`, `xu_per_merit` 1–1.000.000.000 (không chia cho 0), `strategists_max`, `commanders_max` ≤ 50, `elite_merit`, `win_prestige_week` ≤ 1.000.000, `goal_wins`, `goal_activity` 1–1.000.000.000, `goal_prestige` ≤ 1.000.000.000, `applications_per_player` 1–20, `applications_per_clan` 1–200, `invite_seconds` 10–600; `upgrade_cost` và `upkeep` được giảm theo cấp; `clan_siege`: như `siege::problems` ([clan.md](clan.md#12-châu)): ngày khởi binh trước ngày Công thành, giờ bắt đầu < kết thúc, điểm 1–trần, mũ 0–3, % ≤ 100, thuế ≤ `XU_MAX`, `check_secs` 1–60, mỗi châu có spawn của Lính và Tướng; `clan_war`: như `clan::war::problems` ([clan.md](clan.md#tranh-bá-sứ-quân)): giờ mở cửa ≤ boss ra < Tàn Sát < kết thúc, hết vào giữa mở cửa và kết thúc, 1–20 khu, mỗi sứ quân ≤ người mỗi khu, bậc boss, Liên Trảm tăng dần, quà hạng 1–100 không chồng, khi bật thì bản đồ, NPC, chỗ, spawn boss đúng.
- **Cảnh báo** (không chặn): `character` đổi điểm mỗi cấp (chỉ lần lên cấp sau), `mp_max` nhỏ hơn nội lực cần của kỹ năng nào
  (liệt kê); `elements` đổi `start` của hệ nào (đổi cả nhân vật đã tạo); `arena` đổi lịch, số trận, thưởng, `cooldown_secs` mà `rules_text`, `reward_text` vẫn như world.toml (lời là chữ viết
  tay, không tự theo số), `daily_matches` > 5 (client `ArenaRankedSpec.MaxPips` chỉ vẽ 5 chấm "Hôm nay"); `clan_war` chồng giờ Công thành 12 châu cùng ngày, khi lưu `clan_war` (`clan::war::warnings`) và khi lưu `clan_siege` lúc Tranh Bá đang bật (`clan::war::siege_warnings`); trang Tranh Bá cũng hiện khung cảnh báo khi đọc `clan_siege`.
- **Quyền**: `battle`, `character`, `elements` nhóm Thế giới; `auto`, `activity` Phần thưởng; `arena`, `trials`, `clan_camp`, `clan_raid`, `clan_siege`, `clan_war`, `clan_rules`, `clan_core` Sự kiện &
  Boss (`perms::config_group`, chép ở `admin/src/lib/perms.ts`).
- **Hạ server về bản trước 12 châu (giao thức 12):** server cũ không biết khoá `clan_siege` (bản lưu bị bỏ qua, có cảnh báo), không
  biết khối `siege` của tài liệu sứ quân (không có `deny_unknown_fields`: bỏ qua, châu đang giữ mất khi server cũ ghi lại sứ quân)
  nhưng **không đọc được** dòng nhật ký / kênh mới (`SiegeDeclared`, `SiegeWon`, `SiegeTax`, …): chỉ hạ bản khi chưa sứ quân nào
  khởi binh, hay xoá các dòng đó trước. Client giao thức 12 không vào được server 13 (cần Game publish cùng lúc).
- **Hạ server về bản trước Phỉ tướng (giao thức 11, 08/12):** `clan_raid`, `clan_camp` có `deny_unknown_fields`. Bản lưu từ
  server mới có trường `warlord*` (và `warlord_turns`, `effect` `warlord_merit` / `renown` của Hiệu triệu, Uy danh) nên server cũ
  báo bản sửa lỗi và chạy `[clan_raid]`, `[clan_camp]` của world.toml (mọi số đã sửa mất tác dụng); trước khi hạ bản, quay hai
  khoá này về mặc định. Tài liệu sứ quân trong `clans.data` có dòng nhật ký, kênh mới (`WarlordDown`, `WarlordFailed`,
  `WarlordStarted`, …) và thư chờ gửi có `kind`: server cũ không biết các biến thể này, có thể không đọc được sứ quân đã
  đánh Phỉ tướng; chỉ hạ bản khi chưa sứ quân nào đánh Phỉ tướng, hay xoá các dòng đó trước. Client giao thức 11 không vào
  được server 12 ("Phiên bản game đã cũ").
- **Hạ server về bản trước danh hiệu, danh vọng (giao thức 12, 08/12):** `arena` và `arena.ranked` có `deny_unknown_fields`. Bản
  lưu từ server mới có `titles`, `daily_fame`, `fame` của mốc tuần nên server cũ báo bản sửa `arena` lỗi và chạy `[arena]` của
  world.toml; trước khi hạ bản, quay `arena` về một phiên bản lưu trước 08/12 (Lịch sử) hay về mặc định. Cột `fame`, `title`,
  `title_until` của `characters` (migration 0057) server cũ bỏ qua. Client giao thức 12 không vào được server 13.
- **Hạ server về bản trước Sổ danh hiệu (giao thức 13, 09/12):** server cũ không biết bảng `character_titles` (migration 0059) và
  bỏ qua nó; nó chỉ đọc, ghi `characters.title`, `title_until`, nên người chơi vẫn có danh hiệu đang đeo. Trong lúc chạy bản cũ, các
  danh hiệu không đeo nằm yên trong sổ và hạn vẫn trôi. Lên lại bản mới: dòng của danh hiệu đang đeo lấy theo `characters` (dùng
  thẻ, quản trị đặt trên bản cũ đều giữ); danh hiệu mà bản cũ đã **thay** hay quản trị đã **bỏ** vẫn còn dòng trong sổ, nên hiện
  lại (chưa đeo) nếu còn hạn. Muốn sạch thì xoá dòng thừa của `character_titles` trước khi lên lại. Client giao thức 14 không vào
  được server 13 và ngược lại. sqlx từ chối khởi động bản cũ khi database có migration nó không có (0059): hạ bản thì chạy bản cũ
  với bảng `_sqlx_migrations` đã bỏ dòng 0059 (và xoá bảng `character_titles` nếu không định lên lại).
- **Lên bản có danh hiệu, danh vọng (giao thức 13, 08/12) khi đã có bản sửa `arena`:** bản lưu cũ không có `titles`, `fame`
  của mốc tuần: server lấy các ô này (và thẻ danh hiệu của mốc tuần) theo world.toml, không coi là rỗng / 0
  ([arena.md](arena.md#danh-vọng)); không cần lưu lại. Lưu bản sửa trên trang mới thì các ô này thành số đã lưu (kể cả `[]`, 0).
- **Lên bản Phỉ tướng khi đã có bản sửa `spawns`:** bản sửa `spawns` thay cả danh sách; bản lưu trước bản này không có spawn
  49005 nên lúc khởi động kiểm báo "warlord 49005 cần ít nhất một spawn" và bỏ cả bản sửa đó (server chạy spawn của
  world.toml). Trước khi lên bản, xem Lịch sử của `spawns`: có bản sửa thì sau khi lên bản thêm spawn 49005 (M27, 352, 672)
  vào bản sửa rồi lưu lại.
- Test: `tuning::tests_world` (sửa được, ô khoá theo world.toml và `locked`, kiểm, cảnh báo, về mặc định, bản `gear` cũ không có
  `wing`), `exported_toml_reads_back` (cả bảy mục và `[gear.wing]`).

<a id="thanh-vàng"></a>

### Thanh vàng

Luật: [gold-bar.md](gold-bar.md). Trang quản trị: nhóm Phần thưởng, màn **Thanh vàng** (`/gold-bar` cấu hình, `/gold-bar/history`
lịch sử).

- **Khoá `gold_bar`** (thay `[gold_bar]`, nhóm quyền Phần thưởng), sửa qua `/config/{key}` như các mục khác:
  `{points_per_gold, cap, period ("week", "month"), first: {currency, amount}, next: {currency, amount}, via_mail}`; `currency` 0 Xu, 2 Kim; `via_mail` (mặc định `true`): thưởng gửi vào Hòm thư hay cộng thẳng vào ví. Kiểm lúc lưu: `points_per_gold` 0–1.000, `cap` 100–1.000.000.000, `amount` 1–1.000.000.000, loại tiền 0 hay 2; kỳ lạ
  hay trường lạ thì 400. Không ô nào chỉ sửa trong world.toml. Có tác dụng từ trận thắng sau; không cần khởi động lại hay bản
  client mới (mức đầy đi trong CharacterInfo; người đang online thấy mức đầy mới ở lần CharacterInfo kế tiếp).
- `[battle] xu_per_gold` đã bỏ (thỏi vàng không trả Xu nữa): bản sửa `battle` đã lưu còn ô này vẫn áp dụng được, ô bị bỏ qua và
  không còn trong giá trị đọc ra.
- **Lịch sử** `GET /gold-bar/history` (quyền Phần thưởng, Xem): mọi lần thanh đầy tự đổi thưởng của cả server, mới nhất trước, giữ
  mãi (không dọn theo `GAME_LOG_DAYS`). Lọc: `characterId`; `name` tiền tố tên nhân vật và `username` tiền tố tên tài khoản (không
  phân biệt hoa thường, dấu, tối đa 50 ký tự); `from ≤ at < to` (ms Unix). `limit` mặc định 20, tối đa 200. 400 khi `from ≥ to`
  hay chuỗi quá dài. Mỗi dòng: `id`, `at`, `username`, `characterId`, `name` (tên lúc đọc, rỗng nếu nhân vật không còn),
  `periodStart` (`YYYY-MM-DD`, ngày đầu kỳ giờ Việt Nam), `tier` (`first` lần đầu của tài khoản trong kỳ, `next` các lần sau),
  `currency`, `amount`, `cap` (mức đầy đã dùng), `before`, `after` (điểm của thanh trước và sau lần đổi).
- Cộng thẳng (`via_mail` tắt) thì tiền thưởng vào [lịch sử đồ](#lịch-sử-trận-và-đồ) của nhân vật với nguồn `gold_bar`, nên [Dòng tiền server](#dòng-tiền-server)
  có dòng riêng cho khoản này; gửi qua thư thì nguồn là `mail`, ghi lúc người chơi nhận.
- `GET /players/{id}`: `character.goldBar` là điểm đang có của thanh (chỉ đọc; `PATCH /players/{id}` không sửa).

### Mốc tiêu

Màn **Phần thưởng › Mốc tiêu** (`/spend-event`, trước 24/12 tên Quà tri ân; trong game tab Phúc lợi › Mốc tiêu), khoá `spend_event` ([spend.md](spend.md)): giờ của đợt và trạng thái, công tắc từng việc được tính, bảng mốc và quà (chung `components/config/MilestoneTable.tsx` với thưởng mốc Lật hình), tổng giá quà ước tính. "Về mặc định" vẫn lưu thành một bản sửa, như Lật hình, để giữ mã đợt và các đợt đã đóng.

`GET /spend/stats` (quyền xem Phần thưởng, `crates/admin/src/spend_stats.rs`): đợt đang đặt (chưa đặt thì đợt đóng gần nhất) có bao nhiêu người đã tiêu, tổng Kim, mỗi mốc bao nhiêu người đạt, đã nhận, chưa nhận, và 20 người tiêu nhiều nhất. Người đã tiêu sang đợt sau không còn trong số của đợt trước.

### Mốc nạp

Màn **Phần thưởng › Mốc nạp** (`/topup-event`, `admin/src/pages/topup/TopupEventPage.tsx`), khoá `topup_event`, sửa qua `/config/topup_event` như Mốc tiêu: trong đợt, tổng tiền một người Nạp Kim (chỉ giao dịch đã gửi quà, tính theo giờ giao dịch) đủ mốc thì bấm Nhận ở Phúc lợi › Mốc nạp; hết đợt quà đạt mà chưa nhận gửi qua thư; không đặt giờ hay không có mốc thì tab ẩn trong game. JSON `{event_start, event_end, event_id, milestone_seq, milestones: [{id, need, items: [{item, qty, locked?}]}], closed: [{event_id, start, end, milestones}]}`: giờ là ms Unix (0 = không có đợt); `need` là tiền (đồng) 1–1.000.000.000, không trùng; tối đa 20 mốc, mỗi mốc 1–10 món, tiền thưởng tối đa 100.000.000 (như Mốc tiêu); không có công tắc việc được tính. Màn chỉ có giờ đợt, bảng mốc và quà (chung `MilestoneTable`, đơn vị `đ`) và tổng giá quà ước tính; không có thống kê. Mốc tích luỹ cũ của Nạp Kim (`donate.milestones`) đã bỏ: admin không còn sửa, chỉ còn danh sách quà đã gửi (`GET /donations/milestones`) ở cuối Nạp Kim › Thống kê, tên "Quà mốc tích luỹ đã gửi (cũ)".

### Sự kiện Noel

Nhóm **Sự kiện mùa lễ** của menu: mỗi dịp lễ một màn, có công tắc và giờ riêng; dịp sau thêm một dòng vào nhóm `seasons` của `config/pages.ts`.

Màn **Sự kiện mùa lễ › Noel** (`/snow-event`), khoá `snow_event` ([snow.md](snow.md)): mọi thứ của sự kiện sửa ở một chỗ, chia tab (`?tab=`: Thời gian, NPC và lời thoại, Đồ rơi, Hoa Tuyết, Công thức hộp, Quà trong hộp, Quà mốc, Thống kê) nhưng chung một nháp và một nút Áp dụng; công tắc và trạng thái luôn hiện phía trên, tab có lỗi hiện số lỗi. Gồm công tắc, giờ của đợt và số ngày thu dọn, tên, NPC (tên, bản đồ, chỗ đứng, khoảng trống quái không vào, lời, chữ các dòng, hướng dẫn), đồ rơi ở bản đồ thường và Luyện Ngục (% trận ra đồ và % không rớt, % từng món trong các món và mỗi trận, số lượng một lần rơi, khóa / không khóa / ngẫu nhiên theo %), Hoa Tuyết, công thức từng loại hộp và số hộp mỗi người chế tối đa trong cả đợt, mốc sử dụng của từng loại hộp (mỗi hộp một khung "Mốc sử dụng <tên hộp>", mã mốc chung một dãy; mốc cũ không ghi hộp hiện ở khung "mọi hộp"), mốc đắp và quà. Quà **trong** hộp và tỉ lệ cũng nằm ở đây (`gifts` của từng công thức, sửa như một hộp ở màn [Mở hộp](#mở-hộp-trang-bị-quà-lên-cấp)), chung một nháp và một nút Áp dụng; hai hộp này không có ở màn Mở hộp. "Về mặc định" vẫn lưu thành một bản sửa, như Mốc tiêu Kim.

`GET /snow/stats` (quyền xem Phần thưởng, `crates/admin/src/snow_stats.rs`): đợt đang đặt (chưa đặt thì đợt đóng gần nhất) có bao nhiêu người tham gia, tổng hộp đã mở, khối đã đắp, và mỗi mốc (mốc hộp có `item`, xếp theo hộp rồi số cần; mỗi hộp một bảng) bao nhiêu người đạt, đã nhận, chưa nhận, và 20 người mở nhiều hộp nhất.

### Hệ số theo hệ

Công thức: [characters.md](characters.md#chỉ-số). Trang quản trị: Thế giới › Trận & nhân vật › **Chỉ số nhân vật**
(`/battle/character`), khung **Hệ số theo hệ** dưới khung `character` (`admin/src/pages/rules/ElementsCard.tsx`).

- **Khoá `elements`** (thay `[[element]]`, nhóm quyền Thế giới): danh sách ba hệ như world.toml (`{id, name, start, attack_stat,
  attack_mul, attack_power_mul, attack_add, hp_per_vitality, accuracy_per_agility, evasion_per_agility, crit_agility_divisor}`).
  Chỉ sửa hệ đã có: thêm hệ lạ, bỏ hệ, trùng `id` bị từ chối (`Patch::apply`). `name` chỉ sửa trong world.toml (`tuning::pinned`):
  client Unity vẽ tên hệ theo mã (`Games.Core.Common.Element`), server chỉ dùng tên trong lời Pháp sư và trang quản trị.
- Kiểm (cả lúc khởi động, `data::character::element_range_problems`): xem bảng trên. Cảnh báo khi đổi `start`.
- **Lúc nào có tác dụng**: chỉ số tính lại mỗi lần đọc nhân vật; lưu xong mọi người online nhận lại CharacterInfo
  (`admin_support::resend_character`, như `character`). `start` không chỉ cho nhân vật mới: tiềm năng = `start` + điểm đã cộng
  (+ Thể Lực mỗi cấp) nên đổi `start` là đổi cả nhân vật đã tạo; Tẩy điểm trả điểm đã cộng, không đụng `start`.
- **Màn**: mỗi hệ một cột, mỗi số một dòng (tên hệ khoá), dòng cuối tính thử chỉ số không đồ ở cấp 1 và cấp 60 dồn điểm theo
  `character` đang sửa; Thử trước khi PK dùng cả hai bản nháp (`POST /sim/pvp` nhận `elements`).

### Nhóm vật phẩm

Luật: [drops.md](drops.md#nhóm-vật-phẩm). Trang quản trị: Thế giới › Quái & đồ rơi › Đồ rơi › **Nhóm vật phẩm** (`/mobs/groups`,
`admin/src/pages/drops/ItemGroupsEditor.tsx`).

- **Khoá `item_groups`** (thay `[[item_group]]`, nhóm quyền Thế giới): `[{key, name, items}]`. Thêm, sửa, bỏ được. Áp dụng trước
  `drop_bands` và `luyen_nguc` lúc khởi động.
- **Không bỏ, không đổi mã nhóm đang dùng**: `PUT`, về mặc định và quay lại bản cũ mà bỏ mã một nhóm rương của bảng rơi đang chạy
  (`drop_bands` và bảng riêng của `luyen_nguc`, `ground::item_group_uses`) trỏ tới thì 400, mỗi nhóm một câu `item_groups: nhóm
  <mã> đang được dùng ở drop_band 21–30 rương 1, …` (`AdminError::ItemGroupInUse`). Đổi bảng rơi sang nhóm khác và lưu trước. Lúc
  khởi động `Catalog::problems` báo rương trỏ tới nhóm không có (`không có nhóm vật phẩm <mã>`).
- Kiểm (`ground::item_groups_problems`): mã 1–40 ký tự chữ thường không dấu, số, `_`, không trùng; tên không rỗng, tối đa 100 ký
  tự; 1–100 món, món có thật hay là tiền; tối đa 200 nhóm.
- **Lúc nào có tác dụng**: trận sau (rương đọc nhóm mỗi lần bốc). Ô chọn "Nhóm vật phẩm…" (`GET /items/groups`) dùng khoá query
  dưới `admin-config` nên lưu khoá nào cũng tải lại.
- **Màn**: mỗi nhóm một thẻ (tên, mã, món với số phần và %, thêm món bằng ô chọn món); thẻ có số chỗ dùng (di chuột xem từng chỗ,
  theo bảng rơi đang chạy), nhóm đang dùng khoá ô mã và nút bỏ. Nhóm mới gợi ý mã theo tên.
- **Đồ mẫu 1–4** (Bình máu nhỏ, Bình nội lực nhỏ, Kiếm gỗ, Áo vải; 16/12): mọi ô chọn món không liệt kê (`isSampleItem`,
  `lib/itemPicker.ts`), icon lấy món gần nghĩa (`SAMPLE_ICONS`, `admin/vite.config.ts`); nhóm `thuoc` mặc định chỉ còn hai bình thật.
- **Icon Kim** (42): `admin/src/assets/kim.webp` (đồng chữ K như trong game), không lấy `data/icons/i191.webp` (thỏi Lượng của game gốc).

### Độ khôn quái

Luật chọn nước: [battle.md](battle.md#quái-chọn-nước), độ khôn: [battle.md](battle.md#độ-khôn). Trang quản trị: Thế giới › Trận &
nhân vật › **Độ khôn quái** (`/battle/mob-ai`, `admin/src/pages/rules/MobAiPage.tsx`), thêm 09/12 theo yêu cầu chủ game.

- **Khoá `mob_ai`** (thay `[[ai_tier]]` và `[ai_boss]`, nhóm quyền Thế giới): `{tiers: [{max_level, ai}], boss}`, `ai` =
  `{piece: [7 số], cascade, extra_turn, first_found}`. Kiểm như lúc khởi động: ít nhất một bậc, `max_level` tăng dần, số hữu hạn.
  Áp dụng từ nước kế tiếp của quái, kể cả trận đang đánh (trận đọc catalog mỗi lượt quái); không cần khởi động lại hay bản client mới.
  Xuất TOML in cả `[[ai_tier]]` lẫn `[ai_boss]`.
- **Màn**: mỗi bậc một dòng "Cấp a–b" (từ = bậc trước + 1; ô "tới cấp"; bậc cuối là "trở lên"), một thanh **độ khôn 0–100%**,
  số quái thường đang theo bậc đó (không kể boss và quái tự đặt), nút tách đôi bậc và bỏ bậc (quái sang bậc sau); dòng Boss bản đồ.
  Kéo thanh hay gõ % thì trang gọi `POST /config/mob-ai/weights` với **tính cách mặc định** và % muốn: server nhân cả bộ một hệ
  số (giữ "tính cách": thích kiếm hơn tim bao nhiêu…) cho độ khôn gần nhất (`match3::with_smartness`); trên mức tính cách đó đạt
  được (bậc tới cấp 29 khoảng 80%) thì dùng bộ chấm đúng thước đo. Tính cách mặc định (`personalityOf`, `admin/src/lib/mobAi.ts`)
  là của world.toml: boss theo `[ai_boss]`, bậc theo bậc mặc định chứa cấp đầu của nó (bậc tách thêm cũng vậy). Không nhân từ bộ
  đang có: kéo về 0% thì bộ đó toàn 0 và kéo lên lại vẫn 0, kéo trên ~80% thì nó đã thành bộ chấm đều (lỗi đã sửa 09/12). Số % hiện trên trang lấy từ `POST /config/mob-ai/smartness`. "Trọng số chi
  tiết" chỉ xem; sửa tay trọng số trong world.toml.
- **Độ khôn riêng một quái**: màn Quái › Chỉ số quái, ngăn sửa quái, mục Độ khôn: "Theo bậc / dòng Boss (N%)" hay "Tự đặt" (chép
  bộ đang theo rồi kéo thanh như trên, nhân từ tính cách mặc định của bậc hay boss của quái). Lưu vào ô `ai` của khoá `mobs`; "Về mặc định" của quái bỏ ô này.
- **Mặc định world.toml** (09/12): bậc 1–9 khôn 20% (chủ game chọn cho người mới, khác game gốc), 10–29 40%, 30–46 48%, 47–83 60%,
  từ 84 75%, boss 78% (bốn bậc sau và boss fit trên quái game gốc, [battle.md](battle.md#quái-chọn-nước)).

### Đồ rơi trên đất

Khoá `ground` (08/12, `[ground]` của world.toml, quyền Thế giới; tab **Trên đất** của Quái & đồ rơi, `/mobs/ground`, `admin/src/pages/drops/GroundEditor.tsx`). Luật ở [drops.md](drops.md#luật).

| Ô | Trường | Người chơi thấy | Giới hạn |
|---|---|---|---|
| Giữ cho người đánh | `protect_secs` | 16: 16 giây đầu chỉ người đánh thắng nhặt được, người khác nhặt thì báo không nhặt được; 0 là ai cũng nhặt được ngay | không quá `expire_secs` |
| Đồ mất sau | `expire_secs` | 600: không ai nhặt thì 10 phút sau đồ biến mất | 1–86.400 giây (24 giờ) |
| Tối đa mỗi khu một bản đồ | `max_per_map` | 200: rơi đống thứ 201 trong một khu thì đống cũ nhất mất | 1–1.000 |
| Khoảng cách giữa các món | `spacing` | 32: các món của một trận xếp hàng ngang cách nhau 32 điểm ảnh | 0–1.000 |
| % Xu mỗi đống | `xu_percent` | chỉ hiện, không sửa | sửa ở trang Sự kiện |

- **Không trường nào cần khởi động lại server hay bản client mới.** Trước 08/12 kho đồ trên đất đọc `[ground]` một lần lúc dựng, nên dù có lưu cũng không bao giờ có tác dụng; nay `Ground` giữ luật trong `RwLock`, admin lưu thì `Ground::set_rules` ngay (`crates/admin/src/config.rs`), khởi động lại thì `Shared::apply_saved` gọi lại sau khi nạp bản sửa (test `ground_rules_apply_to_the_live_ground_and_after_a_restart`). Hạn và thời gian giữ tính từ lúc rơi theo số mới, nên cả đồ đang nằm trên đất cũng theo; hạ `max_per_map` thì khu đang nhiều hơn bỏ đống cũ nhất ở lần rơi kế tiếp.
- **`xu_percent`** là mức gốc khi server chưa lưu cấu hình sự kiện; mức đang chạy là `xuPercent` của [Sự kiện](#sự-kiện). Để khỏi có hai chỗ cùng một số, bản sửa `ground` luôn giữ số của world.toml (`tuning/pinned.rs`, PUT khác số đó bị từ chối như các ô chỉ sửa trong world.toml); tab hiện mức đang chạy và đường sang `/events`.
- **Cảnh báo khi lưu** (không chặn): `expire_secs` nhỏ hơn world.toml (đồ đã nằm lâu hơn hạn mới mất ngay sau khi lưu); `protect_secs` khác world.toml (client nhận số giây giữ của mỗi đống lúc thấy đống đó, nên đống đang hiện có thể tự nhặt theo số cũ; nhặt sớm thì server báo chưa nhặt được); `max_per_map` nhỏ hơn world.toml.
- **Hạ server về bản trước 18–19/12:** migration 0080 đã chạy thì bản cũ không khởi động (sqlx thấy migration lạ), nên phải trả lại
  bản sao lưu database; sao lưu trước khi cập nhật. Các bản sửa lưu từ trang quản trị mới có ô mà bản cũ không biết
  (`deny_unknown_fields`): `gear` (`plus_percent`), `gold_bar` (`via_mail`), `snow_event` (`limit`, `min`, `max`, `unlocked`), `map_bosses`
  (`fight`, `turn_blow_pct`, `turn_kill_pct`, `remind_secs`, `last_hit`); bản cũ bỏ qua cả mục đó và chạy world.toml của nó (`snow_event`: sự
  kiện tắt). Quay các mục này về phiên bản cũ ở Lịch sử trước khi hạ.
- **Hạ server về bản trước 22/12:** bản sửa `open` có hộp chọn loại đồ (`choose`) thì bản cũ không hiểu, bỏ cả mục và chạy `[[open]]` của
  world.toml của nó. Tắt "Người chơi chọn loại đồ" ở mọi hộp rồi lưu, hay quay `open` về phiên bản cũ trước khi hạ.
- **Hạ server về bản trước 27/12:** bản sửa `open` có hộp chọn món (`pick`) thì bản cũ không hiểu, bỏ cả mục và chạy `[[open]]` của world.toml
  của nó. Tắt "Người chơi chọn món" ở mọi hộp (hay xoá các hộp 915–918) rồi lưu, hay quay `open` về phiên bản cũ trước khi hạ.
- **Hạ server về bản trước 08/12:** bản cũ không có khoá `ground`, bỏ qua dòng `ground` đã lưu và chạy `[ground]` của world.toml, không lỗi. Bảng rơi thì khác: từ bản này dòng rơi có thể có `gear_level` ([Bảng rơi theo cấp dễ đọc](#cấu-hình)); bản server cũ có `deny_unknown_fields` trên dòng rơi nên báo bản sửa `drop_bands` lỗi và chạy `[[drop_band]]` của world.toml (mọi tỉ lệ đã sửa mất tác dụng). Trước khi hạ bản, quay `drop_bands` về một phiên bản không có dòng tự cập nhật (Lịch sử) hay về mặc định, hoặc bấm "Sửa từng món" ở mọi dòng tự cập nhật rồi lưu.

### Bảng EXP, Chợ trời

Hai mục thêm 05/12, sửa qua `/config/{key}` như các mục khác:

| Khoá | Thay | Luật riêng | Màn |
|---|---|---|---|
| `level_exp` | `level_exp` (cả bảng) | JSON là **EXP cần mỗi cấp**: `[{level, exp}]`, một dòng mỗi cấp 1, 2, 3… liền nhau, `exp ≥ 1`; dòng cuối là thanh EXP của cấp cao nhất; **số dòng là cấp tối đa** (1–1000), tổng EXP ≤ 10^12 (`tuning::levels`). world.toml vẫn lưu mốc tích luỹ (Xuất TOML in `level_exp = [0, …]`). Kiểm cả catalog: quái, nhiệm vụ, kỹ năng, NPC, bản đồ thế giới, Phúc lợi, nhiệm vụ ngày, quà lên cấp đòi cấp nào thì cấp tối đa phải ≥ cấp đó. **Không hạ cấp tối đa** xuống dưới cấp nhân vật cao nhất (`ranking_top`, cả về mặc định, quay lại bản cũ; lỗi `level_exp: cấp tối đa mới … thấp hơn cấp … của nhân vật …`) | Thế giới › Bảng EXP (`/level`) |
| `market` | cả `[market]` | `list_fee` ≤ 10^12, `list_hours` 1–720, `fee_percent` 0–100, 1 ≤ `price_min` ≤ `price_max` ≤ 10^12, `listings_max` 1–255; bán bằng Kim (13/12): `kim_enabled`, `kim_fee_percent` 0–100, 1 ≤ `kim_price_min` ≤ `kim_price_max` ≤ 10^12 ([market.md](market.md#bán-bằng-kim)); bản đã lưu thiếu 4 khoá Kim thì lấy mặc định | Chợ trời › Luật (`/market/rules`) |

- **Bảng EXP, người chơi không bị tính lại**: cấp, EXP trong cấp giữ nguyên. Lưu, về mặc định, quay lại xong admin gọi `admin_support::resend_level_exp` (= `Presence::refresh_all`, như `gear`): mỗi người online đọc lại nhân vật trong vòng phiên (`handlers::gear::refresh`) và nhận CharacterInfo với EXP cần lên cấp mới; ai có EXP ≥ mốc mới thì lên cấp ngay (`gain_exp(c, 0)`, như lúc vào game), có thể nhiều cấp một lần, cộng điểm tiềm năng, điểm kỹ năng, Notice lên cấp, nhiệm vụ mở theo cấp; **không** gửi thư Quà lên cấp của các mốc đó (luật của [mail.md](mail.md#thư-quà-đạt-cấp): lên cấp lúc đăng nhập không gửi thư). Đang trong trận thì khi trận xong. Người offline lên cấp lúc vào game. Nâng cấp tối đa: người đang ở cấp tối đa cũ với thanh EXP đầy lên cấp ngay. Nhân vật trên cấp tối đa (chỉ có khi world.toml hạ cấp tối đa) không vỡ gì: giữ cấp, EXP chặn ở thanh cấp cao nhất, không lên cấp nữa.
- **Bảng EXP, cảnh báo** (không chặn), so với world.toml và, khi bản đang chạy khác world.toml, so thêm với bản đang chạy: cấp tối đa đổi; cấp nào cần EXP khác quá 50% (liệt kê 8 cấp đầu); số cấp cần ít EXP hơn (người đang có EXP vượt mốc lên cấp ngay lúc lưu).
- **Bảng EXP, client**: Unity không có bảng EXP riêng (thanh EXP theo `Exp`/`ExpNext` của CharacterInfo), nên mọi ô sửa được.
- **Chợ trời**: client Unity không tự tính số nào của `[market]`: phí, số giờ, % và câu luật đi trong MarketInfo (`market::rules`), giá thấp/cao nhất và số món chỉ server kiểm (client đọc mà không dùng; ô giá nhập tối đa 13 chữ số = 10^12), nên mọi ô sửa được. Lưu xong mọi người online nhận lại MarketInfo (`admin_support::resend_market_info`, client cập nhật luật đang hiện). Món đang bán giữ hạn và giá đã đăng; phí chợ tính theo số đang chạy lúc bán được (cả món đăng trước lúc sửa); lần đăng, gia hạn sau theo phí, số giờ mới. Cảnh báo khi khác mặc định: phí chợ (và phí chợ > 50%), số giờ, khoảng giá hẹp hơn, số món ít hơn, phí đăng dưới 50% hay trên 200%; phí chợ Kim (và > 50%), tắt bán bằng Kim, khoảng giá Kim hẹp hơn. Bán bằng Kim (13/12): client dùng khoảng giá, phí chợ Kim và cờ bật để hiện ô chọn Xu/Kim, giới hạn ô giá, kiểm giá trước khi gửi.

Test: core `level_exp_patch_is_exp_per_level_and_sets_the_max_level`, `market_patch_replaces_the_rules_and_checks`, `market::tests::non_default_rules_are_used_everywhere`, `market_rules_are_checked`; router `level_exp_and_market_keys_are_editable_and_max_level_is_guarded`, `a_lower_max_level_applies_after_the_keys_it_depends_on`; qua TCP `a_level_exp_change_levels_up_online_and_offline_players`, `a_market_change_resends_the_rules_and_applies_to_the_next_listing` (`tests/admin_config_http.rs`).

### Boss bản đồ

Boss bản đồ máu chung (`[[map_boss]]`, luật ở [boss.md](boss.md#boss-bản-đồ)) là mục cấu hình `map_bosses`: cả bảng sửa qua `/config/map_bosses` như các mục khác (thử trước, lịch sử, về mặc định, quay lại bản cũ, Xuất TOML). Màn **Boss bản đồ** (`admin/src/pages/bosses/MapBossesPage.tsx`) sửa bảng nháp tại chỗ (bật/tắt, khu 0–99, số con, máu, thời gian ra) rồi Kiểm tra / Áp dụng như màn Cửa hàng, cột trạng thái tự làm mới mỗi 5 giây, nút **Ra ngay** cho từng boss.

- Áp dụng xong admin gọi `tasks::map_boss::refresh` ngay (không chờ nhịp 0,5 s): con thừa, con ở khu bị bỏ hay boss bị tắt biến mất, con thiếu ra luôn; người trong khu nhận gói Mobs mới, con mới ra thì cả server nhận `BOSS … đang ở …`.
- Tắt là `enabled = false` (vẫn là boss bản đồ, không đánh được, người đang đánh thắng không thưởng). Không có nút xoá dòng: bỏ hẳn một spawn khỏi bảng thì spawn đó thành quái thường đánh riêng có thưởng (chỉ làm được qua `PUT /config/map_bosses`).
- Boss lang thang (cùng `roam`, [boss.md](boss.md#boss-lang-thang); trên màn là **Yêu Ma Loạn Thế**) có tab riêng `/bosses/roam` (`RoamBossesPage.tsx`, 19/12), mỗi lần xem một con (`?boss=`): tình trạng sống và Ra ngay, rồi các khối Xuất hiện, Cách đánh, Bản đồ, Phần thưởng. Máu, ra lại, nhắc lại (`remind_secs`), cách đánh (`fight`: Theo lượt / Tính giờ), đòn của cách đang chọn (`turn_blow_pct`, `turn_kill_pct` hay `blow_pct`, `kill_pct`; số của cách kia giữ nguyên), `loot_min` và phần quà là của cả con: sửa là ghi cho mọi bản đồ của nhóm, các bản đồ đang khác nhau thì báo vàng; khu và bật/tắt theo từng bản đồ. Khối Phần thưởng (`RoamPrizes.tsx`) bày sẵn mọi phần quà: mỗi loại phần quà có Số phần và bảng món (Ô chọn món có tiền, số lượng, % trong phần bằng `ShareInput` + vòng `GiftWheel`, Khóa). Cuối khối là thẻ "Quà kết liễu" (`last_hit`, cùng bảng món, không có Số phần; bỏ hết món là không có). Ô để trống hay đúng số mặc định thì không ghi khoá (nháp không lệch với server). Hai tab chung một khoá: rời tab khi còn nháp thì hỏi trước; "Về mặc định" của mỗi tab chỉ nạp phần của tab đó vào nháp (`resetPart`, `lib/mapBoss.ts`; tab này giữ nguyên `prizes`, `last_hit` đã đặt vì world.toml không khai quà), còn Lịch sử › Quay lại trả cả hai.
- `PATCH /map-bosses/{spawn}` đọc bảng đang chạy **trong** khoá sửa cấu hình rồi đổi đúng một dòng, nên không ghi đè lần sửa khác vừa lưu dù không gửi `version`. Lỗi kiểm là câu của `map_problems` (khu ≥ 100, khu trùng, `count` lớn hơn số khu, máu 0, thời gian ra ngoài 1 – 604.800 giây, spawn không phải boss hay đã là `world_boss`).
- "Ra ngay" (`MapBosses::respawn_now`) cho mọi con đã chết đang chờ ra ở lần đồng bộ ngay sau đó, ở khu còn trống; đủ con thì 409.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /map-bosses` | | | `{version, overridden, bosses: [{spawn, name, mob, level, map, mapName, enabled, zones, count, hp, respawnSecs, defaultHp, defaultRespawnSecs, wanted, overridden, live: [{zone, hp, maxHp, fighters}], pending, nextSpawn}]}` (`hp`, `respawnSecs` null là theo quái, spawn; `wanted` là số con theo cấu hình) |
| `PATCH /map-bosses/{spawn}?dryRun=` | `{enabled?, zones?, count?, hp?, respawnSecs?, version?, note?}` (`hp`, `respawnSecs` gửi `null` là về của quái, spawn; trường lạ 400) | 404 khi spawn không phải boss bản đồ; 400 khi không có trường nào hay không qua kiểm (`details.problems`); 409 `version` cũ. Lưu thành phiên bản mới của `map_bosses`, lịch sử thao tác ghi `map_boss.edit` với `request.patch = {spawn, set}` | như `PUT /config/{key}` |
| `POST /map-bosses/{spawn}/respawn` | `{}` | 404 như trên; 409 `Boss đang tắt; bật lên trước`, `Đủ con rồi, không con nào đang chờ ra` | `{spawn, zones}` (khu vừa có con) |

### Dữ liệu thế giới

Các mục còn lại của world.toml mà vận hành hay sửa, cùng cơ chế với các mục trên (thử trước, lịch sử, về mặc định, quay lại bản cũ, Xuất TOML, lịch sử thao tác `config.<key>.set`):

| Mục | Thay | Luật riêng | Màn |
|---|---|---|---|
| `maps` | tên `[[map]]` | không thêm bản đồ, không đổi `width`/`height` (theo bản đồ vẽ sẵn của client): lỗi `chỉ đổi được tên`, `không thêm được bản đồ`. Bản đồ thiếu trong bản sửa giữ tên world.toml | Bản đồ |
| `npcs` | cả `[[npc]]` | bỏ NPC đang giao nhiệm vụ, mở cửa hàng hay Đổi Kim thì `Catalog::problems` từ chối; NPC mới có thể không có hình trong client | Bản đồ, tab NPC |
| `npc_menu` | `off`: các nút của hộp thoại NPC đang tắt, `[{npc, label}]`, tối đa 200 | nhận theo chữ trên nút; dòng không khớp nút nào thì bỏ qua ([npc-menu.md](npc-menu.md#tắt-một-nút)) | Menu NPC (`/npc-menu`) |
| `portals` | cả `[[portal]]` | chỗ đi và chỗ đến phải trong bản đồ | Bản đồ, tab Cổng (cột Hình: Biển hay Vòng xoáy = `look`; `kind` giữ nguyên, không sửa trên trang). Bản sửa đã lưu thay cả danh sách nên đè `to_x`, `to_y`, `look` mới của world.toml: đổi world.toml thì Về mặc định mục này |
| `mobs` | chỉ số `[[mob]]` (`tuning::MobStats`: tên, cấp, hệ, hp, attack, defense, accuracy, evasion, crit, heart, yin, peach, boss, exp, xu, skills, `ai` (09/12)) | không thêm, bớt quái (client vẽ quái theo mã): lỗi `không thêm được quái`. Quái thiếu trong bản sửa về chỉ số world.toml. `drops` sửa ở `mob_drops`. `ai` (độ khôn riêng, [Độ khôn quái](#độ-khôn-quái)) không có thì không ghi trong JSON, nên bản sửa đã lưu và dấu mặc định không đổi; bản sửa không có `ai` thì quái về theo bậc | Quái |
| `spawns` | cả `[[spawn]]` | bỏ chỗ đứng của boss bản đồ hay boss thế giới, hay đặt quái tỷ thí lên bản đồ thì bị từ chối | Bản đồ, tab Quái |
| `quests` | cả `[[quest]]` | như lúc khởi động (NPC, quái, món, bản đồ có thật; không vòng yêu cầu). Cảnh báo khi bỏ nhiệm vụ (người đang làm giữ tiến độ nhưng không làm tiếp được) hay bớt bước (tiến độ lưu theo số thứ tự bước: người đang ở bước bị bỏ được tính xong và nhận thưởng ngay) | Nhiệm vụ |
| `gift_codes` | cả `[[gift_code]]` ([giftcode.md](giftcode.md)), cả `from`, `max_uses`, `characters` | mã chữ hoa không dấu cách, tối đa 32 ký tự, không trùng; phải có quà; `from` trước `until` (`yyyy-MM-dd HH:mm` hay `yyyy-MM-dd`, giờ Việt Nam); ≤ 200 nhân vật | Mã quà tặng (tab Mã dùng chung) |

- Sửa `mobs` hay `spawns` xong, server gửi lại gói Mobs cho mọi khu đang có người (`admin_support::resend_mobs`), nên tên, cấp, chỗ quái đứng đổi ngay; trận đang đánh giữ chỉ số cũ. Tên bản đồ, NPC, cổng nằm trong gói Map: người chơi thấy khi vào lại bản đồ.
- Mã quà đã nhận không mất khi bỏ mã khỏi bản sửa: mỗi nhân vật giữ khoá `gift:<MÃ>` mãi (bảng `mail_keys`), nên thêm lại mã cũ cũng không ai nhận được hai lần.

## Bạn bè, thư, bảng xếp hạng

Chỉ đọc (`crates/admin/src/social.rs`).

| | `data` |
|---|---|
| `GET /players/{id}/friends` | `[{id, name, level, online}]` cấp cao trước (kết bạn một chiều, [friends.md](friends.md)); 404 khi không có nhân vật |
| `GET /players/{id}/mails` | `{inbox, sent}`: hòm thư `[{id, title, body, sender, sentAt, expiresAt, read, claimed, xu, kim, items}]` và Thư đã gửi `[{id, to, title, body, sentAt, claimed, items}]`, mỗi bên tối đa 50, mới trước ([mail.md](mail.md)); món như ở `GET /players/{id}` |
| `GET /ranking?tab=` | `{tabs: [{id, name, column, empty, clans}], tab, rows: [{rank, id, name, value, at, online}]}`: top 100 như trong game ([ranking.md](ranking.md)), 8 tab: 0–6 và 11 Danh vọng (`value` là danh vọng, `at` lúc danh vọng đổi lần cuối, 0 khi có từ trước migration 0058); tab Đấu Trường 7–10 không có ở đây; `empty` là tab server chưa có dữ liệu (12 châu); `clans` là tab Sứ quân: dòng là sứ quân (`id` mã sứ quân, `value` cấp, `at` lúc đạt cấp, `online` luôn `false`), lấy từ sổ sứ quân như người chơi thấy; 400 khi tab lạ |
| `GET /gift-codes/usage` | `[{code, used}]`: số nhân vật đã nhận mỗi mã (đếm khoá `gift:` trong `mail_keys`, cả mã đã bỏ và người đã xoá thư) |
| `GET /spend/stats` | thống kê đợt Mốc tiêu Kim, xem [Mốc tiêu](#mốc-tiêu) |
| `GET /snow/stats` | thống kê đợt Sự kiện Noel, xem [Sự kiện Noel](#sự-kiện-noel) |
| `GET /gift-codes/stats?days=` | `{totals, days, codes, batches}`, xem [Thống kê mã quà tặng](#thống-kê-mã-quà-tặng) |
| `GET /gift-codes/{code}/players?limit=&offset=` | trang `{id, name, level, online}` theo mã nhân vật; mã không phân biệt hoa thường, `limit` tối đa 200 |
| `GET /reports?limit=&offset=` | trang `{reporterId, reporter, targetId, target, reason, reasonName, count, at, targetOnline}`, lần báo gần nhất trước; một dòng mỗi cặp người báo, người bị báo (nút Báo cáo của menu người chơi, [social.md](social.md)); `limit` tối đa 100. Chỉ đọc. Trang Theo dõi › Báo cáo (`/reports`, `admin/src/pages/player-reports/ReportsPage.tsx`): bảng theo trang 50 dòng, bấm tên mở trang nhân vật để khoá, kick |
| `GET /skills` | `[{id, name, element}]` (ô chọn kỹ năng của quái) |

Trang nhân vật có thêm tab **Bạn bè** và **Thư** (Hòm thư, Thư đã gửi); menu có **Bảng xếp hạng** (tab Sứ quân mở màn Sứ quân; tab Danh vọng tô số bằng màu danh vọng `GAME.fame`, màu cúp hạng 1–3 là `GAME.medal` của `theme.ts`). Sửa danh vọng ở `PATCH /players/{id}` ghi luôn mốc "đạt lúc" của tab Danh vọng (đặt 0 thì nhân vật mất tên trong tab).

## Sứ quân

`crates/admin/src/clans.rs`, đọc và sửa sổ sứ quân của server đang chạy qua `admin_support::clan_*`
(`crates/server/src/handlers/clan/admin.rs`); luật ở [clan.md](clan.md), `game_core::clan::Book::admin_*`. Trang: menu Theo dõi ›
**Sứ quân** (`/clans`, `/clans/{id}`).

| | Quyền | Request | Luật, lỗi | `data` |
|---|---|---|---|---|
| `GET /clans?q=&limit=&offset=` | Theo dõi (Xem) | | cả sứ quân đang giải tán; `q` tên chứa chữ (không phân biệt hoa thường) hay đúng mã, tối đa 50 ký tự; xếp cấp giảm, Thanh thế giảm, mã tăng | trang `{id, name, flag, level, prestige, fund, members, capacity, leaderId, leaderName, applications, createdAt, disbandAt}` (`members`, `applications` là số; `disbandAt` 0 khi không giải tán) |
| `GET /clans/{id}` | Theo dõi (Xem) | | 404 `Không có sứ quân <mã>` | dòng trên + `{notice, admission (0 Tự duyệt, 1 Xét duyệt, 2 Đóng), minLevel, levelAt, prestigeNext, upgradeCost (0 ở cấp tối đa), upkeep, unpaidWeeks, rank (tab Sứ quân của BXH, 0 ngoài top), winsWeek, goalDone, activityWeek, activityDone, roster: [{id, name, level, role, roleName, joinedAt, meritWeek, meritTotal, winsWeek, activityWeek, meritLeft, raidWeek, online}], pending: [{id, name, level, at}], logs: [{at, text}], tactics: [{id, name, level, max, effect}], raid: {started, left, total, cleared, warlordStarted, warlordLeft, warlordTotal, unpaid, current}, chat: [{at, from, name, text}]}`; thành viên chức cao trước, nhật ký mới trước. `meritLeft` quân công còn dùng ở Quân nhu, `raidWeek` lượt Tiễu phỉ phá hết có người này đánh; `tactics` mọi Binh pháp của dữ liệu với cấp của sứ quân (`effect` chữ hiệu ứng cấp đang có); `raid` lượt tuần này (`total` có Binh pháp), thư thưởng chờ gửi, `warlordStarted/Left/Total` lượt Phỉ tướng tuần này (có Hiệu triệu; 0 / 0 khi sứ quân chưa đủ cấp), `current` lượt đang đánh `{kind (0 Tiễu phỉ, 1 Phỉ tướng), stage, stages (Phỉ tướng: 0), left, total (Phỉ tướng: khí lực), startedAt, endsAt, starter, fighters}` hay `null`; `chat` kênh sứ quân server giữ (cũ trước, tối đa 30, `from` 0 là dòng hệ thống). Đọc sổ như đang có (chưa sang tuần nếu việc nền chưa chạy) |
| `POST /clans/{id}/notice` | Lệnh (Sửa) | `{notice}` | làm sạch như cáo thị của Chủ soái, tối đa 150 ký tự (400 với câu của game); rỗng là xoá. Nhật ký sứ quân "Quản trị sửa cáo thị", kênh sứ quân "Sứ quân có cáo thị mới" | chi tiết như `GET` |
| `POST /clans/{id}/rename` | Lệnh (Sửa) | `{name}` | tên vi phạm: luật tên như lúc lập, không trùng sứ quân khác (400 `Tên sứ quân đã có người dùng`…). Nhật ký "Quản trị đổi tên sứ quân <cũ> thành <mới>"; thẻ trên đầu mọi thành viên online đổi ngay (ClanTags) | chi tiết như `GET` |
| `POST /clans/{id}/kick` | Lệnh (Sửa) | `{characterId}` | mời ra (vi phạm, nick bị khoá): rời ngay, vào sứ quân khác được ngay (không chờ 24 giờ); Chủ soái thì trao chức trước (400 `Không mời Chủ soái ra được: đổi Chủ soái trước`); không ở sứ quân 400. Nhật ký "Quản trị mời … ra khỏi sứ quân", kênh sứ quân báo rời; người đó online nhận thẻ mới và bị đưa khỏi Doanh Trại, ải Tiễu phỉ | chi tiết như `GET` |
| `POST /clans/{id}/leader` | Lệnh (Sửa) | `{characterId}` | trao chức Chủ soái (Chủ soái bỏ game): không cần ở đủ 3 ngày, Chủ soái cũ về Quân sĩ; đã là Chủ soái 400. Nhật ký "Quản trị trao chức Chủ soái từ … cho …" | chi tiết như `GET` |
| `POST /clans/{id}/adjust` | Lệnh (Sửa) | `{prestige?, fund?, level?, note?}` | bù hay phạt: cộng (âm là trừ) Thanh thế, quân lương, đặt cấp 1–10. Từ chối (400): xuống dưới 0, cấp ngoài 1–10, cấp không đủ chỗ cho số người đang có, không đổi gì, `note` quá 200 ký tự. Không trả tiền nâng cấp, không đổi Binh pháp đã nghiên cứu; đổi cấp thì `levelAt` là lúc chỉnh (xếp BXH). `note` chỉ ghi vào lịch sử thao tác. Nhật ký "Quản trị chỉnh Thanh thế +…, quân lương −… Xu", "Quản trị đổi cấp sứ quân từ … thành …" | chi tiết như `GET` |
| `POST /clans/{id}/clear-chat` | Lệnh (Sửa) | `{}` | xoá các dòng kênh sứ quân server giữ (lời vi phạm): thành viên đang online nhận lịch sử rỗng cờ thay (`ClanChat`, kênh sứ quân trên máy xoá ngay), người vào game sau thấy kênh rỗng. Kênh rỗng 400 `Không có gì thay đổi`. Nhật ký "Quản trị xoá lịch sử kênh sứ quân" | chi tiết như `GET` |
| `POST /clans/{id}/refund-raid` | Lệnh (Sửa) | `{kind: "bandits" \| "warlord", note?}` | trả lại một lượt Tiễu phỉ / Phỉ tướng đã khởi binh tuần này (lượt hỏng vì lỗi server): `raid.started` / `raid.warlord_started` giảm 1, lượt đang đánh (nếu có) vẫn đánh tiếp. Chưa khởi binh lượt nào 400 `Tuần này sứ quân chưa khởi binh lượt Tiễu phỉ nào` / `… Phỉ tướng nào`. Nhật ký "Quản trị trả lại một lượt Tiễu phỉ tuần này"; thành viên online nhận lại Mine và tab Hoạt động | chi tiết như `GET` |
| `POST /clans/{id}/cancel-disband` | Lệnh (Sửa) | `{}` | huỷ giải tán đang chờ (Chủ soái lỡ tay): như Chủ soái bấm huỷ. Không đang chờ 400 `Sứ quân không trong lúc giải tán`. Nhật ký "Quản trị huỷ giải tán sứ quân" | chi tiết như `GET` |
| `POST /clans/{id}/tactic` | Lệnh (Sửa) | `{tactic, level, note?}` | đặt cấp một Binh pháp (0 là bỏ; bù, phạt, sửa lỗi): không trừ hay trả quân lương, không cần cấp sứ quân; tác dụng ngay (trận, lần nhặt sau; Uy danh đổi thẻ trên đầu). Từ chối (400): không có Binh pháp, cấp quá tối đa (`Cấp Binh pháp từ 0 tới N`), không đổi gì, `note` quá 200 ký tự. Nhật ký "Quản trị đặt <Binh pháp> từ cấp a thành cấp b" | chi tiết như `GET` |
| `POST /clans/{id}/disband` | Lệnh (Sửa) | `{}` | giải tán **ngay** (không chờ 24 giờ, kể cả sứ quân đang chờ giải tán); thành viên vào sứ quân khác được ngay; đơn xin, quân lương mất theo; thành viên online nhận thẻ mới và kênh sứ quân rỗng. Không hoàn tác | `{name, members}` |

Mọi lệnh sửa ghi [lịch sử thao tác](#lịch-sử-thao-tác) (`clan.notice`, `clan.rename`, `clan.disband`, `clan.kick`, `clan.leader`, `clan.adjust`, `clan.chat_clear`, `clan.raid_refund`, `clan.disband_cancel`, `clan.tactic`, `target` `clan:<mã>`,
`request` là thân request), cả lần bị từ chối. Ghi như lệnh của người chơi: database trước (`clan_commit` qua `handlers/clan/write.rs`),
sổ trong bộ nhớ đổi khi ghi được, rồi báo người đang online; mất kết nối lúc ghi thì đọc lại database
([clan.md](clan.md#ghi-và-mất-kết-nối)): đã ghi thì trả kết quả như thường, chưa ghi hay chưa rõ thì 500, sứ quân chưa rõ thì 400
`Sứ quân đang đọc lại dữ liệu, thử lại sau ít phút`. Tên, cáo thị quản trị đặt cũng qua từ cấm (`clan_rules`, 400
`Tên sứ quân có từ không được dùng: …`). Trang chi tiết: nút **Huỷ giải tán** (chỉ khi đang chờ), tab Tiễu phỉ có **Trả lại 1 lượt
Tiễu phỉ / Phỉ tướng** (tắt khi tuần này chưa khởi binh), tab Binh pháp có **Đặt cấp** mỗi dòng (hộp chọn cấp 0–tối đa, lý do);
mỗi việc có hộp xác nhận.

## Tranh Bá Sứ Quân

`crates/admin/src/clan_war.rs`, đọc trạng thái của server đang chạy (`admin_support::clan_war_live`) và kết quả đã chốt
(`ClanWarStore`); luật ở [clan.md](clan.md#tranh-bá-sứ-quân). Lịch, điểm, quà là khoá cấu hình `clan_war`. Trang: Luật Sứ quân ›
**Tranh Bá** (`/clan-rules/war`, cấu hình) và **Tranh Bá: trực tiếp** (`/clan-rules/war-live`: buổi đang chạy tự tải lại mỗi 5 giây,
từng khu với số người, sứ quân, thanh máu Đại Thú Vương; hai bảng; kết quả các tuần, mở một tuần xem thư quà đã gửi). Chỉ đọc.

| | Quyền | Request | Luật, lỗi | `data` |
|---|---|---|---|---|
| `GET /clan-war/live` | Sự kiện & Boss (Xem) | | | `{enabled, phase (0 chưa mở, 1 mở cửa, 2 săn boss, 3 Tàn Sát, 4 đã hết), phaseEnd, week, openAt, startAt, switchAt, endAt, bookWeek (null: không giữ sổ), people, duels, zones: [{zone, people, clans: [{clan, name, people}], bossHp (null: không có con nào), bossMaxHp}], boss, pk}`; mỗi dòng bảng `{rank, clan, name, flag, value, at}` |
| `GET /clan-war/weeks?limit=` | Sự kiện & Boss (Xem) | `limit` 1–52 (mặc định 10) | | `[{week, settledAt, boss, pk, mailed, mails}]`, mới trước; `mails` là số thư quà đã gửi của tuần (đếm `clan_war_mails`): `mailed` mà `mails = 0` là tuần không đặt quà hay không ai đủ điều kiện (trang ghi "không có thư nào") |
| `GET /clan-war/weeks/{week}/mails` | Sự kiện & Boss (Xem) | | | `[{board (0 Sát Thương Boss, 1 Chiến PK), rank, clan, clanName, characterId, name, sentAt}]` theo bảng, hạng, tên |

## Thập Nhị Ải

Trên trang quản trị và trong game gọi là **Vượt Tháp**.

`crates/admin/src/trials.rs`, luật ở [trials.md](trials.md). Trang Sự kiện & Boss › **Thập Nhị Ải** (`/trials`, khoá `trials`), năm tab:

- **Các ải**: máu, tấn công, phòng thủ, chính xác, né, chí mạng của từng sứ quân; tên chiêu, % máu mất, loại viên để Đỡ và Phản, đổi loại viên giữa chừng, luật riêng của chiêu và số đi kèm, chiêu thêm; cấp sứ quân và đồ vừa sức (ghi chú để cân sức, người chơi không thấy, không chặn ai); vào trận đầy nộ, nổi giận dưới bao nhiêu % máu; số lần đánh tiếp và giá Kim mỗi lần; số lượt tụ, lượt nghỉ, viên Đỡ, viên Phản riêng của tầng (để trống: theo số chung); hình sứ quân (12 hình có sẵn) và hiệu ứng khi ra chiêu. Sức sứ quân cố định, không theo cấp người chơi: muốn tầng khó hơn thì tăng Máu, Tấn công. Thêm ải là chép ải cuối (tối đa 12). Nút **Đặt lại** ở góc mỗi tầng đưa riêng tầng đó (kèm quà của tầng ở các bậc cấp còn đúng khoảng cấp gốc) về số trong world.toml, chỉ vào bản nháp, Áp dụng mới lưu.
- **Luật và thẻ**: số chung của lượt tụ, lượt nghỉ, viên Đỡ và Phản; sát thương thêm lúc choáng, số lần đánh lại khi rớt mạng, Nghỉ quân, Liều; số của 12 thẻ ở bậc I, bậc II và III bằng bao nhiêu % bậc I (riêng Phá Trận gấp 2, gấp 3), mang tối đa mấy thẻ, cứ mấy tầng ra thẻ một lần (dưới ô hiện các tầng sẽ ra thẻ), % quay trúng sau mỗi tầng (0: không quay).
- **Quà**: theo bậc cấp, mỗi ải một danh sách ô ngẫu nhiên (qua ải bốc một ô), chỉ vật phẩm.
- **Thống kê**: 1, 7, 30 ngày, lọc theo bậc cấp của bảng quà: mỗi ải bao nhiêu lượt đã đánh (dừng hay hết ngày trước khi đánh thì không tính), qua, dừng vì sao; lượt bị bỏ bằng Cho leo lại không vào thống kê; kết quả khi sứ quân ra chiêu; thẻ còn mang lúc hết lượt; Kim đã trả để đánh tiếp.
- **Khác**: NPC (chỉ xem, sửa ở world.toml).

Công tắc bật tắt và cấp được vào nằm trên các tab. Trang một người chơi, tab Hằng ngày và Phúc lợi, có dòng lượt leo hôm nay với nút **Cho leo lại**
(`DELETE /players/{id}/trial`, quyền Lệnh (Sửa), nhật ký quản trị `player.trial_reset`): bỏ lượt của hôm nay, quà chưa nhận của lượt đó mất theo, lượt mới có quà riêng; nhật ký giữ số tầng, Kim đã trả và quà của lượt bị bỏ. `GET /players/{id}` có thêm `trial`: `{started, level, cleared, gates, end}` hay null khi hôm nay chưa leo.

| | Quyền | Request | Luật, lỗi | `data` |
|---|---|---|---|---|
| `GET /trials/stats?days=` | Sự kiện & Boss (Xem) | `days` 1–`GAME_LOG_DAYS` (mặc định 7) | chỉ lượt đã hết, đọc từ [Nhật ký nhân vật](#nhật-ký-nhân-vật) | `{days, players, groups: [{level, cleared, end, runs, guarded, partial, countered, hit, kim}], cards: [{card, runs}]}` |

## Lô mã quà tặng

Mã dùng một lần tạo hàng loạt ([giftcode.md](giftcode.md#lô-mã), `crates/admin/src/gift_batches.rs`), ở màn Mã quà tặng,
tab **Lô mã dùng một lần**. Lưu thẳng trong database (không qua nháp và Áp dụng như mã dùng chung). Mã dùng chung có thêm
`from`, `max_uses`, `characters` trong mục cấu hình `gift_codes`.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /gift-batches` | | | mỗi lô `{id, name, prefix, perCharacter, disabled, createdBy, createdAt, total, used, template}`, mới trước; `template` là phần quà snake_case như `[[gift_code]]` (`title, body, xu, kim, items, from, until, min_level, characters`) |
| `POST /gift-batches` | `{name, prefix, length?, count, perCharacter (mặc định true), template}` | tên 1–100 ký tự; tiền tố 0–12 ký tự A–Z 0–9 - (chữ thường đổi thành hoa); `length` 6–20 (mặc định 10); `count` 1–10.000; quà như mã dùng chung (`gift_problems`). Sinh lại tối đa 5 lượt khi trùng; vẫn thiếu thì 409 (lô đã tạo với số mã có được) | một lô như trên |
| `GET /gift-batches/{id}` | | 404 | một lô |
| `PATCH /gift-batches/{id}` | `{disabled}` | 404 | một lô |
| `PUT /gift-batches/{id}/time` | `{from, until}`: `yyyy-MM-dd HH:mm` hay `yyyy-MM-dd`, giờ Việt Nam; thay cả hai, không gửi, `null` hay trống là bỏ (dùng được ngay, vĩnh viễn) | 400 khi sai dạng hay `from` không trước `until`; 404 | một lô |
| `GET /gift-batches/{id}/codes?used=&limit=&offset=` | | `used` `true` chỉ mã đã dùng, `false` chưa dùng; `limit` tối đa 200; 404 | trang `{code, usedBy, usedName, usedAt}` theo thứ tự chữ |
| `GET /gift-batches/{id}/export?used=` | | 404 | `{codes}`: cả danh sách (nút tải `.txt` và nút sao chép mã chưa dùng) |

## Thống kê mã quà tặng

Tab **Thống kê** của màn Mã quà tặng (`crates/admin/src/gift_stats.rs`, `GiftStore::gift_stats`). Một lượt nhập là một
khoá thư `gift:<MÃ>` (mã dùng chung) hay `gift-batch:…` (mã của lô) trong `mail_keys`; khoá từng mã của lô
(`gift-batch:<lô>:<MÃ>`) gộp về lô.

| Mục | Cách tính |
|---|---|
| Lượt nhập hôm nay, 7 ngày | Theo `mail_keys.at` (migration 0034), ngày giờ Việt Nam; 7 ngày tính cả hôm nay |
| Tổng lượt mã dùng chung | Số khoá `gift:`, cả mã đã bỏ khỏi cấu hình và người đã xoá thư |
| Tổng mã lô đã dùng | `used` của các lô (mỗi mã một lần cả server) |
| Thư quà chưa bấm nhận | Thư có khoá đó còn trong hòm thư mà `claimed` sai |
| Mã dùng chung đang chạy | Mã trong cấu hình chưa hết hạn và chưa đủ `max_uses` |
| Quà đã phát | Lượt × quà **hiện tại** của mã hay lô (sửa quà sau khi đã phát thì số này theo quà mới); mã đã bỏ không tính |
| Theo ngày | `days` 1–90 (mặc định 30), mỗi ngày một dòng `{day, shared, batch}`, cả ngày không có lượt; khoá không có giờ (nhận trước migration 0034 mà thư đã xoá) không vào biểu đồ, vẫn đếm trong tổng |
| Từng mã | `{code, active, used, maxUses, unclaimed, lastAt, given}`, nhiều lượt trước; mã đã bỏ mà có người nhận có `active: false` |
| Từng lô | `{id, name, disabled, total, used, unclaimed, lastAt, given}`, mới trước |

`given` là `{xu, kim, items}` (`items` là tổng số lượng vật phẩm).

## Lịch sử trận và đồ

Server ghi mỗi trận và mỗi lần người chơi được, mất đồ hay tiền (migration 0026: bảng `battle_log`, `item_log`; `crates/server/src/history.rs`).

- **Ghi không làm chậm game**: việc xử lý gói chỉ đẩy dòng vào hàng đợi có hạn (20.000 dòng, `try_send`); task `tasks/history.rs` gom tối đa 200 dòng hay 1 giây rồi ghi một lần (`UNNEST`, một transaction). Hàng đợi đầy hay database lỗi thì bỏ dòng và đếm (`dropped`, hiện ở màn Thống kê rơi), không chặn game. Dòng mới trên trang quản trị trễ chừng 1 giây.
- **Giữ** `GAME_LOG_DAYS` ngày (mặc định 60, tối thiểu 1); task dọn mỗi ngày (lúc khởi động cũng dọn một lần), cả `action_log`, `login_log`, `journal_log`. Chỉ mục `(character_id, at DESC)` và `(at)`.
- **Trận** (`battle_log`): lúc kết thúc, nhân vật, quái, spawn, bản đồ, cấp người chơi lúc vào trận, cấp quái, kết quả (1 thắng, 2 thua, 3 bỏ chạy; mất kết nối giữa trận ghi là bỏ chạy), số lượt của quái, thời gian, EXP (thua: số âm là EXP mất), Xu thưởng, các món thả ra đất `[{item, qty, quality, unlocked}]` (`unlocked` chỉ ghi khi món không khóa, từ 10/12/2026), `rolled` (có bốc đồ rơi: không với boss, chênh cấp quá xa), % tỉ lệ rơi và % Xu của sự kiện lúc đó.
- **Đồ** (`item_log`): mỗi dòng một món được (+) hay mất (-), tiền là món 40 Xu, 42 Kim (`wallet::MONEY_*`; mọi chỗ admin hiện tên món, như lịch sử đồ, đồ rơi của trận, Thống kê rơi, xem trước đồ rơi, đều ghi `Xu`, `Kim`); `balance_after` là tổng món đó sau thao tác (tiền là số dư). So đồ đang có trước và sau (`core::history`): túi và đồ đang mặc tính chung (mặc, tháo không ra dòng); cùng món mà khác cấp cường hoá, phẩm chất, mã bốc, hệ hay cờ khoá là hai dòng (nâng +4 lên +5 ra một dòng mất +4, một dòng được +5; Đổi hệ ra một dòng mất hệ cũ, một dòng được hệ mới). Migration 0046 lưu thêm `element`, `locked` của dòng để [Hoàn đồ](#hoàn-đồ) gửi lại đúng món; dòng ghi trước đó để trống (`null`).
- **Nguồn** theo gói đang xử lý (`history::source`): `battle`, `pickup`, `shop`, `sell`, `smith`, `exchange` (Đổi Kim), `craft`, `open`, `use`, `repair`, `discard`, `mail`, `mail_send`, `market`, `stash` (cất, lấy không ra dòng nào, [stash.md](stash.md#lịch-sử-và-trang-quản-trị)), `quest` (nói chuyện NPC, đi qua cổng), `daily`, `welfare`, `giftcode`, `skill`, `equip`, `zone`, `login`, `clan` (lập sứ quân, góp quân lương), `gold_bar` (thưởng tự đổi khi [thanh vàng](gold-bar.md#đổi-thưởng) đầy; không gói nào của client có nguồn này, server ghi riêng sau kết quả trận), `activity` (Đổi vật phẩm ở menu [Điểm năng động](activity.md#đổi-vật-phẩm), từ 12/12; đi qua NpcChoose, server đặt nguồn riêng), `donate` (Kim ủng hộ cộng thẳng, [donate.md](donate.md#ghi-nhận), từ 13/12), `referral` (thưởng [mã giới thiệu](referral.md#thưởng) cộng thẳng), `duel` (góp, nhận, hoàn [phần thưởng khiêu chiến](arena.md#phần-thưởng-khiêu-chiến), từ 19/12; server ghi riêng, không qua `act`), `clan_war` (dòng Nhật ký của trận Tàn Sát, thư quà [Tranh Bá](clan.md#tranh-bá-sứ-quân); đồ trong thư vào lịch sử đồ lúc nhận thư, nguồn `mail`), `profile` (tiền trả và dòng Nhật ký của [Đổi tên, Ngoại hình](profile.md)), `admin` (quản trị viên sửa qua `PATCH /players/{id}`, thêm hay xoá đồ), `other`.
- Mọi thay đổi qua `act` (mọi việc trong game) được so trong transaction. Chợ trời, nhận thư, gửi thư đổi túi ngay trong database rồi mới gọi `act`: mỗi kết nối nhớ đồ sau lần `act` gần nhất, lần sau thấy khác thì ghi phần khác với nguồn của gói đang xử lý. Quà vào hòm thư chưa nhận thì chưa ghi; nhận thì ghi `mail`.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /players/{id}/battles?limit=&offset=` | | 404 khi không có nhân vật; `limit` tối đa 200 | trang `{id, at, mob, mobName, mobLevel, spawn, map, mapName, level, result (won, lost, fled), turns, ms, exp, xu, drops: [{item, name, qty, quality, locked}], rolled, dropPercent, xuPercent}`, mới nhất trước |
| `GET /players/{id}/items?limit=&offset=&source=&item=` | | 400 khi nguồn không có; 404 | trang `{id, at, item, name, qty, source, roll, quality, plus, element, locked, balanceAfter, restored}`, mới nhất trước; `element`, `locked` `null` ở dòng ghi trước migration 0046; `restored` `{at, actor, reason, mailId}` khi dòng mất đồ đã [hoàn](#hoàn-đồ), không thì `null` |
| `GET /players/{id}/earnings?from=&to=` | | ms Unix, `to` không tính; không gửi là hôm nay (giờ Việt Nam), gửi một là khoảng một ngày; `from ≥ to` 400 `from_before_to`; bắt đầu trước `GAME_LOG_DAYS` ngày gần nhất hay dài hơn chừng đó 400 `history_range`; 404 | [Thu nhập người chơi](#thu-nhập-người-chơi) |
| `GET /history/sources` | | | `{sources, recorder: {written, dropped, queued, keepDays}}` (số đếm từ lúc server chạy) |
| `GET /stats/drops?days=&mobs=` | | `days` 1–`GAME_LOG_DAYS` (mặc định 7); `mobs` mã quái cách nhau dấu phẩy | [Thống kê rơi](#thống-kê-rơi) |
| `GET /stats/economy?days=&currency=&top=` | | `days` 1–`GAME_LOG_DAYS` (mặc định 14), `currency` `xu` (mặc định), `kim` hay 40, 42, `top` 1–100 (mặc định 20); ngoài khoảng 400 `stat_range`, tiền lạ 400 `bad_currency` | [Dòng tiền server](#dòng-tiền-server) |
| `GET /stats/market?days=&item=&low=&high=&minSales=&pairMin=&currency=` | | `days` 1–90 (mặc định 30), `low` 1–99 (20), `high` 101–100000 (500), `minSales` 1–1000 (3), `pairMin` 2–1000 (3), `currency` `xu` (mặc định) hay `kim`; món không có, `currency` khác 400 | [Giá Chợ trời](#giá-chợ-trời) |

### Thống kê rơi

`GET /stats/drops` so số rơi thật trong N ngày với kỳ vọng của cấu hình đang chạy, theo nhóm cấp quái (`byBand`) và theo từng quái (`byMob`).

- Chỉ tính trận thắng có bốc đồ rơi (`rolled`). Database gom theo (quái, % tỉ lệ rơi, % Xu): số trận, mỗi món tổng số lượng, tổng bình phương số lượng mỗi trận, số trận có món (`drop_stats`).
- **Kỳ vọng** mỗi món mỗi trận (`ground::per_item`, cùng luật với `roll_with`; dòng `gear_level` tính trên mọi trang bị thường của cấp đó) tính với % sự kiện lúc trận diễn ra, rồi lấy trung bình theo số trận của từng nhóm. Đổi cấu hình giữa chừng thì so với bản đang chạy.
- **Thật** = tổng ÷ số trận; khoảng tin cậy 95% xấp xỉ chuẩn (`±1,96·√(phương sai/n)`). `ok` khi kỳ vọng nằm trong khoảng, hay dưới 30 trận (chưa đủ để kết luận), hay chưa trận nào ra món mà kỳ vọng cả kỳ ≤ 3 món. So nhiều món cùng lúc thì vài món lệch ngẫu nhiên là thường (mỗi món 5%): nhìn mức lệch và số trận trước khi sửa bảng.
- `data`: `{days, since, battles, byBand: [{levels, mob: null, name, battles, items: [{item, name, actual, low, high, expected, hits, ok}]}], byMob: [... mob: mã], recorder}`.

### Dòng tiền server

`GET /stats/economy` (trang **Dòng tiền**, nhóm Nhật ký) cho biết mỗi ngày server tạo ra và mất đi bao nhiêu của một loại tiền, từ nguồn nào, và ai lãi, lỗ nhiều nhất. Đọc `item_log` (món 40 Xu, 42 Kim) nên chỉ có `GAME_LOG_DAYS` ngày (`keepDays`); không có bảng mới.

- **Được** (`created`) là tổng các dòng `+`, **mất** (`destroyed`) là tổng các dòng `-` (số dương), `net = created − destroyed`. Ngày theo giờ Việt Nam (`(at + 7 giờ) / 1 ngày`), `days` ngày kết thúc hôm nay, ngày không có dòng là 0.
- **Nguồn** là `source` của lịch sử đồ ([danh sách](#lịch-sử-trận-và-đồ)): `battle`, `pickup`, `sell` là tiền vào game; `smith`, `shop`, `repair` là tiền ra khỏi game; `market`, `mail`, `mail_send` chỉ chuyển giữa người chơi (được ở người này, mất ở người kia, nên gần hoà); `admin` là quản trị viên thêm, bớt.
- Với Xu, `daily[].battleXu` là tổng `battle_log.xu` của ngày (Xu thưởng trận theo bảng trận) để đối chiếu với nguồn `battle`; tiền khác là `null`.
- **Lãi, lỗ nhiều nhất**: gom theo nhân vật trong cả khoảng, `gainers` chỉ người `net > 0` (lãi nhiều trước), `losers` chỉ người `net < 0` (lỗ nhiều trước), tối đa `top` người. Tên rỗng khi nhân vật đã bị xoá.
- `data`: `{days, since (ms đầu ngày đầu), currency, item, name, totals: {created, destroyed, net}, daily: [{day, created, destroyed, net, battleXu}], bySource: [{source, created, destroyed, net}] (nhiều nhất trước), dailyBySource: [{day, source, created, destroyed}] (chỉ nhóm có số), gainers, losers: [{characterId, name, created, destroyed, net}], keepDays}`.
- Trang: tổng ba số, biểu đồ theo ngày (tổng hay chồng theo nguồn, được trên trục 0, mất dưới), bảng theo nguồn, hai bảng lãi, lỗ (bấm tên mở người chơi).

### Thu nhập người chơi

`GET /players/{id}/earnings` (tab **Thu nhập** của trang người chơi, cần quyền Nhật ký như tab Lịch sử) cho biết một người chơi được, mất bao nhiêu Xu, Kim và bao nhiêu món trong một khoảng, theo từng ngày hay giờ. Đọc `item_log` và `battle_log` của nhân vật (chỉ mục `(character_id, at DESC)`) nên chỉ có `GAME_LOG_DAYS` ngày; không có bảng mới.

- **Ô thời gian**: `to − from` ≤ 2 ngày thì mỗi giờ một ô, dài hơn thì mỗi ngày; ô là `(at + 7 giờ) / độ dài ô` (database gom sẵn) nên ngày bắt đầu lúc nửa đêm giờ Việt Nam. Mọi ô có trong khoảng đều có dòng, ô trống là 0; ô đầu có thể bắt đầu trước `from` khi `from` không tròn giờ, tròn ngày (chỉ tính dòng từ `from`).
- **Tiền** là món 40, 42: `created` tổng dòng `+`, `destroyed` tổng dòng `-` (số dương), `net`. **Món** là mọi món khác, cộng số lượng: `itemsIn`, `itemsOut` (nâng cấp, đổi hệ ra một dòng mất món cũ và một dòng được món mới, [như lịch sử đồ](#lịch-sử-trận-và-đồ)).
- **Trận** từ `battle_log`: số trận, thắng, `expGained` (tổng EXP dương), `expLost` (tổng EXP âm khi thua, số dương).
- `bySource`: theo nguồn của lịch sử đồ, nhiều Xu nhất trước (rồi Kim, rồi số món). `topItems`: 20 món nhận nhiều nhất (tiền không tính).
- `data`: `{characterId, from, to, bucket (hour, day), bucketMs, totals, rows: [{start, label (yyyy-MM-dd hay yyyy-MM-dd HH:00), ...}], bySource: [{source, xu, kim, itemsIn, itemsOut}], topItems: [{item, name, qty}], keepDays}`; `totals` và mỗi dòng của `rows` có `{xu, kim: {created, destroyed, net}, itemsIn, itemsOut, battles, won, expGained, expLost}`.
- Trang: nút nhanh Hôm nay, Hôm qua, 7 ngày, 30 ngày, hay chọn từ giờ tới giờ (giờ Việt Nam); thẻ tổng, bảng theo ô có dòng Tổng, bảng theo nguồn, món nhận nhiều nhất.

### Giá Chợ trời

`GET /stats/market` (trang **Giá Chợ trời**, nhóm Nhật ký) đọc `market_listings` (không có bảng mới; migration 0045 thêm chỉ mục `market_sold_at` trên `closed_at` của tin đã bán).

- **Tiền** (`currency`, 13/12): mọi bảng chỉ tính tin bán bằng một loại tiền, `xu` (mặc định) hay `kim` (Kim); giá Xu và giá Kim không bao giờ trộn. Kết quả có `currency`; trang có nút Giá Xu / Giá Kim, tên cột theo tiền.
- **Lần bán** là tin trạng thái 1 (đã bán) có `closed_at` trong khoảng; lúc bán là `closed_at`, người mua là `buyer_id`. **Giá mỗi cái** `unit = price ÷ qty` (tin chồng nhiều cái). Tối đa 20.000 lần bán mới nhất (`truncated` khi có hơn).
- **Lần đăng** (`listings`) là mọi tin theo `listed_at` trong khoảng, mọi trạng thái (đang bán, đã bán, huỷ, hết hạn, bị gỡ).
- `items`: theo món, bán nhiều nhất trước (tối đa 100), `{item, name, sales, qty, listings, volume (tổng Xu), median, avg (tổng giá ÷ tổng số cái), min, max}`; giá `null` khi món chỉ được đăng mà chưa bán.
- `detail` (khi có `item`): `{item, name, median, daily: [{day, sold, qty, listings, avg, min, max}] (đúng days ngày), recent (50 lần bán mới nhất)}`. Có `item` thì mọi bảng chỉ tính món đó.
- **Đáng ngờ, lệch giá** (`suspicious`): so mỗi lần bán với trung vị giá mỗi cái của nhóm (món, cường hoá, phẩm chất) trong khoảng; nhóm cần ít nhất `minSales` lần bán. Rẻ hơn `low`% hay đắt hơn `high`% trung vị là đáng ngờ (`ratio = unit ÷ median`, số thập phân), lệch nhiều nhất trước (theo `|ln ratio|`), tối đa 100. Bán rẻ cho nick khác hay mua đắt của nick khác là cách chuyển đồ, tiền.
- **Đáng ngờ, cặp lặp lại** (`pairs`): cùng người bán cho cùng người mua từ `pairMin` lần trở lên, `{sellerId, seller, buyerId, buyer, trades, total, items (tối đa 5 tên), lastAt}`, nhiều lần nhất trước, tối đa 50.
- `data`: `{days, currency, since, low, high, minSales, pairMin, sales, truncated, items, detail, suspicious, pairs}`; mỗi lần bán `{id, at, listedAt, item, name, qty, price, unit, plus, quality, element, sellerId, seller, buyerId, buyer}`.
- Trang: chọn món (ô tìm món), số ngày, ngưỡng (nút Ngưỡng), biểu đồ giá theo ngày (thấp, trung bình, cao, số lần bán), các lần bán gần nhất, hai bảng đáng ngờ, bảng theo món (bấm để xem món).

## Thông báo hẹn giờ

Trang **Thông báo hẹn giờ** (nhóm Lệnh) hẹn một câu gửi cả server lúc nào đó, một lần hay lặp lại (`crates/core/src/announce`, task `crates/server/src/tasks/announce.rs`, bảng `announcements` của migration 0045).

- **Gói tin**: dùng đúng cách của `POST /announcements` và tin gõ ở terminal (`Presence::announce`): s2c Chat (55), kênh 2 (Hệ Thống), người gửi 0; client hiện ở khung chat như dòng `[Hệ thống]`. Không dùng s2c Notice (13): client coi Notice là câu trả lời của việc đang chờ (cổng, NPC, Phúc lợi, lò rèn, lời mời và nước đi của trận đấu người) nên gửi cho mọi người có thể làm hỏng việc người chơi đang làm.
- **Lặp** (`repeat`): `once` (một lần lúc `startMs`), `every` (mỗi `everyMins` phút từ `startMs`, 5–10080), `daily` (mỗi ngày lúc `dailyAt` `HH:MM` giờ Việt Nam, từ `startMs`). `endMs` (chỉ khi lặp, không có là không hết): không gửi mốc từ `endMs` trở đi.
- **Gửi**: task xem mỗi 10 giây. Mốc tới hạn là mốc gần nhất ≤ bây giờ chưa gửi (`last_slot < mốc`) và trễ không quá 10 phút (`LATE_MS`); trễ hơn (server tắt lúc tới giờ) thì bỏ mốc đó, không gửi bù, không gửi dồn. Trước khi gửi, task **giành mốc** trong database (`UPDATE … SET last_slot = mốc WHERE last_slot IS NULL OR last_slot < mốc`): chỉ một lần giành được, nên khởi động lại hay chạy hai server cũng không gửi hai lần; giành rồi mà server chết trước khi gửi thì mốc đó mất (thà thiếu còn hơn lặp). Mỗi lần gửi tăng `sent_count`, ghi `sent_at` và một dòng lịch sử thao tác `announcement.fire` (`actor` `system`, `result {slot, recipients, mailing}`).
- **Kèm thư** (`mailTitle`, tuỳ chọn, 1–100 ký tự): lần gửi đầu tiên (tự hay Gửi ngay) cũng gửi một thư hệ thống (tiêu đề đó, nội dung là câu thông báo, không quà) tới **mọi nhân vật**, một lần duy nhất trong đời thông báo: giành `mailed_at` trước rồi mới gửi (task nền, đọc theo trang 100), khoá trùng `announcement:<id>` (bảng `mail_keys`, không bao giờ hết) nên không ai nhận hai thư. Người online nhận MailNew. Xong ghi `announcement.mail` `{sent, duplicate, failed}`.
- **Sửa**: đổi `startMs` hay cách lặp thì tính như thông báo mới (`last_slot` về rỗng: mốc gần nhất còn trong 10 phút lại được gửi); chỉ đổi chữ, hạn, thư hay bật/tắt thì giữ mốc đã gửi. Tắt rồi bật lại không gửi bù các mốc lúc tắt (quá 10 phút).
- **Trạng thái** (`status`): `off` (tắt), `waiting` (còn mốc, `nextAt` là mốc kế), `done` (một lần đã gửi, hay đã qua `endMs`).
- **Luật** (`AnnounceError`, 400 trừ khi ghi): nội dung 1–500 ký tự sau khi gộp khoảng trắng (như `chat::ANNOUNCE_MAX_CHARS`; dài quá thì từ chối, không cắt); một lần thì không có `endMs` và lúc lưu (đang bật, chưa gửi) không được quá giờ hơn 10 phút; `endMs > startMs` và (đang bật) `endMs` sau bây giờ; `dailyAt` đúng `HH:MM`; `everyMins` 5–10080; `repeat` và trường đi kèm phải khớp (`once` không có `everyMins`, `dailyAt`); tối đa 100 thông báo (409); không có thông báo 404.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /scheduled-announcements` | | | `{items: [thông báo], now, max, textMax, everyMin, everyMax, lateMins}` |
| `POST /scheduled-announcements` | `{text, startMs, endMs?, repeat, everyMins?, dailyAt?, mailTitle?, enabled (mặc định true)}` (trường lạ 400) | như trên; 409 khi đủ 100 | thông báo |
| `PUT /scheduled-announcements/{id}` | như tạo | như trên; 404 | thông báo |
| `DELETE /scheduled-announcements/{id}` | | 404 | `{deleted: true}` |
| `POST /scheduled-announcements/{id}/enable` | `{}` | kiểm như lúc lưu (một lần đã quá giờ, đã qua `endMs` thì 400); 404 | thông báo |
| `POST /scheduled-announcements/{id}/disable` | `{}` | 404 | thông báo |
| `POST /scheduled-announcements/{id}/send` | `{}` | gửi ngay cho người đang online, kể cả khi đang tắt hay đã xong; không đổi mốc tự gửi; kèm thư như trên nếu chưa gửi thư; 404 | `{recipients, mailing, announcement}` |

Thông báo: `{id, text, startMs, endMs, repeat, everyMins, dailyAt, mailTitle, enabled, status, nextAt, lastSlot, sentAt, sentCount, mailedAt, createdBy, createdAt, updatedBy, updatedAt}`. Mọi lệnh ghi lịch sử thao tác với đối tượng `announcement:<id>`; nút Lịch sử gửi trên trang mở Lịch sử thao tác lọc đúng đối tượng đó.

## Lịch sử đập, mở

Mỗi việc làm xong ở Pháp sư, mỗi lần đập trứng / mở rương, Chế tạo, Lật hình là **một** dòng (migration 0044: bảng `action_log`; `core::history::Action`). Ghi qua cùng hàng đợi, cùng task gom lô, cùng hạn giữ `GAME_LOG_DAYS` với [lịch sử trận và đồ](#lịch-sử-trận-và-đồ). Lần bị từ chối (thiếu tiền, sai món, ở xa NPC) không có dòng.

- **Hàm luật dựng dòng** từ chính số nó đã tính (`smith::Done.log`, `craft::Crafted.log`, `open::Opened::action`, `lucky::Flipped::action`); server chỉ ghi khi `act` đã lưu xong (`handlers::log_action`), không tính lại.
- **Loại** (`kind`, chữ ngắn không đổi; tên ở `admin.text.action_kind`): `upgrade` Nâng cấp, `fuse` Luyện đá, `charm_merge` Ghép bùa, `split` Tách đá, `transmute` Chuyển hoá, `reelement` Đổi hệ, `ring_merge` Ghép Nhẫn Luyện Ngục, `spirit_open` Khai Linh, `spirit_wash` Tẩy Linh, `spirit_release` Phóng sinh, `gear_wash` Tẩy cánh, cải trang, `open` đập trứng / mở rương (gói OpenItem hay UseItem), `craft` Chế tạo, `lucky` Lật hình (một lần bấm; Lật x10 là một dòng).
- **Kết quả** chỉ có những gì luật có: `success`; `fail` (thất bại giữ cấp: có Bùa bảo vệ, dưới +4, đang ở mốc +4/+8/+12/+14; Luyện đá mất đá trừ một viên cấp cao nhất; Ghép bùa mất bùa trừ số trả lại; Ghép Nhẫn mất một nhẫn, nhẫn khoá trước; Chế tạo mất nguyên liệu); `downgrade` (Nâng cấp không Bùa từ trên mốc về mốc, `smith::fail_level`). Luật không có kết quả vỡ món.
- **Cột**: nhân vật, giờ; món làm (`item`: trang bị nâng / tách / đổi hệ, viên đá luyện ra, nhẫn, thú, trứng, món chế ra (công thức ra trang bị ngẫu nhiên mà thất bại: món của công thức), vé Lật hình), ô túi (`slot`; mọi việc ở đây chỉ nhận món trong túi, không có món đang mặc), phẩm chất, hệ trước / sau, cấp + trước / sau; `rate` % thành công thật đã dùng (sau Cẩn thận, Bùa…; việc chắc chắn như Tách đá, Chuyển hoá, Đổi hệ, Khai Linh, Tẩy Linh, Phóng sinh, công thức 100% ghi 100; `null` khi việc không bốc tỉ lệ: mở, Lật hình); `roll` số đã bốc 0..100 (thành công khi `roll < rate`; `null` khi không bốc); tiền đã trả `xu`, `kim`; `materials` món đã tốn và `received` món nhận được, JSONB `[{item, qty, plus, quality}]` (tiền nhận là món 40 Xu, 42 Kim); `recipe` mã công thức (Chế tạo).
- Chuyển hoá: món đích là `item` (cấp + trước → sau); món nguồn ghi ở `materials` với cấp + cũ và ở `received` với +0 (món vẫn còn, chỉ mất cấp). Phóng sinh: thú ở `materials`, món hoàn ở `received`.
- Thống kê `GET /stats/actions?days=`: theo loại (Nâng cấp theo từng cấp + đích), `count`, `success`, `downgraded`, `actual` % thành công trên mọi dòng; trên các dòng có `rate`: `ratedActual` % thật, `configured` trung bình `rate` đã dùng (min(rate, 100)), khoảng 95% `low`–`high` = `configured ± 1,96·√(Σp(1−p))/n`; `ok` khi % thật trong khoảng hay dưới 30 dòng. Cùng tiền đã trả.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /players/{id}/actions?limit=&offset=&kind=&result=&from=&to=` | | 400 khi `kind`, `result` lạ (câu liệt kê mã đúng) hay `from ≥ to`; 404 khi không có nhân vật; `limit` tối đa 200 | trang `{id, at, characterId, characterName, kind, kindName, result, resultName, item, itemName, slot, quality, elementBefore, elementAfter, plusBefore, plusAfter, rate, roll, xu, kim, materials: [{item, name, qty, plus, quality}], received, recipe, recipeName, restored}`, mới nhất trước; `restored` như lịch sử đồ (chỉ dòng không thành công) |
| `GET /actions?…&characterId=&name=&item=&minPlus=` | như trên | `name` tiền tố tên nhân vật (không phân biệt hoa thường, tối đa 50 ký tự); `item` mã món làm; `minPlus` cấp + sau ≥ (0–20, 400 khi lớn hơn) | cùng dạng, cả server. Ví dụ "ai đập lên +10 trở lên hôm nay": `kind=upgrade&result=success&minPlus=10&from=<0 giờ>` |
| `GET /stats/actions?days=` | | `days` 1–`GAME_LOG_DAYS` (mặc định 7) | `{days, since, total, groups: [{kind, kindName, plus, count, success, downgraded, actual, rated, ratedActual, configured, low, high, ok, xu, kim}], recorder}` |
| `GET /history/labels` | | | `{actionKinds, actionResults, loginResults, loginChannels, sessionEnds, journalKinds}`: mỗi bảng `[{code, name}]` cho bộ lọc |

## Lịch sử đăng nhập

Mỗi lần đăng nhập tới bước kiểm tài khoản là một dòng (migration 0044: bảng `login_log`; `core::history::LoginResult`), cùng hàng đợi, lô, hạn giữ như trên. **Không bao giờ ghi mật khẩu hay token.**

- **Nơi** (`channel`): `game` (gói Login của cổng game; đăng ký trong game thành công cũng là một dòng vì vào luôn), `web` (`POST /api/v1/account/login` của trang web; không có phiên, không có giờ ra).
- **Kết quả** đúng các loại của `accounts::login_checked` và gói Hello: `ok`, `token` (vào được bằng mã ghi nhớ máy, không gửi mật khẩu; [remember.md](remember.md)), `bad_token` (mã ghi nhớ máy sai, hết hạn hay đã thu hồi), `register` (đăng ký trong game), `empty` (thiếu tên hay mật khẩu), `wrong` (không có tài khoản hay sai mật khẩu: game không phân biệt), `locked`, `unverified` (chưa xác minh Gmail), `captcha` (bị hỏi mã xác nhận mà thiếu, sai hay hết hạn; cả bản game cũ chưa có ô mã; chưa kiểm mật khẩu), `too_many_fails` (IP hay tài khoản đang bị chặn dò mật khẩu, [register-guard.md](register-guard.md#chặn-dò-mật-khẩu); chưa kiểm mật khẩu), `server_error`, `old_client` (Hello với giao thức cũ hơn server), `bad_protocol` (giao thức mới hơn hay gói Hello sai). Hello bị từ chối chưa có tài khoản: dòng tên rỗng, để thấy IP nào còn dùng bản cũ.
- **Cột**: giờ, tên tài khoản (đã chuẩn hoá như lúc đăng nhập), IP của kết nối, `protocol` (số giao thức client gửi trong Hello). Tên của lần đăng nhập không được là chuỗi client gửi (gói Login, LoginToken, JSON của web: ký tự bất kỳ, dài tới cả gói), nên `history::login_row` bỏ ký tự điều khiển (byte 0…) và cắt còn 64 ký tự (`LOGIN_NAME_MAX`; tên thật dài nhất 50) trước khi ghi: PostgreSQL không nhận byte 0 trong TEXT và không lập chỉ mục được tên quá dài, một dòng như thế làm mất cả lô lịch sử đang ghi cùng (dòng của người khác). Tên thật không bị đổi.
- **Máy** (migration 0063): sau khi vào nhân vật, DeviceReport đầu tiên của phiên ghi `platform, device_model, device_os, device_id`
  (mã máy đã băm, [device.md](device.md#thông-tin-máy)); `device: null` với client cũ, bản Editor/Development, web, chưa vào nhân vật.
- **Phiên** (đăng nhập thành công ở cổng game): mã phiên riêng; lúc vào game ghi thêm nhân vật và giờ vào (`characterId`, `characterName`, `enteredAt`); lúc kết nối đóng ghi giờ ra `endedAt` (`durationMs = endedAt − at`) và lý do `endReason`: `quit` (client đóng), `disconnected` (socket lỗi), `timeout` (client không đọc gói), `idle` (không gửi gói quá lâu), `refused` (server gửi Error rồi đóng), `kicked` (đăng nhập nơi khác, quản trị viên đẩy ra…), `relogin` (đăng nhập lại trên cùng kết nối); `endNote` là câu đã gửi client khi từ chối hay đẩy ra. Phần cập nhật đi qua cùng task gom lô, ghi sau phần thêm trong cùng transaction.
- **Cùng IP** (`GET /logins/ips`): các IP một tài khoản đã đăng nhập (mọi kết quả) trong N ngày và mọi tài khoản khác đã đăng nhập từ các IP đó (bỏ dòng tên rỗng); IP có tài khoản khác lên trước.
- **Cùng máy** (`GET /logins/devices`): như Cùng IP nhưng theo mã máy đã băm của các lần vào game; tên máy, hệ điều hành là của lần vào mới nhất từ máy đó; dòng không có mã máy không tính.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /logins?limit=&offset=&q=&username=&ip=&device=&result=&channel=&from=&to=` | | `q` tiền tố tên tài khoản hay tên nhân vật đã vào (không phân biệt hoa thường), `username`, `ip` đúng nguyên văn, `device` mã máy (không phân biệt hoa thường); chuỗi tối đa 50 ký tự; 400 khi `result`, `channel` lạ hay `from ≥ to` | trang `{id, at, username, channel, channelName, result, resultName, ip, protocol, characterId, characterName, enteredAt, endedAt, durationMs, endReason, endReasonName, endNote, device: {platform, platformName, model, os, id} \| null}`, mới nhất trước |
| `GET /players/{id}/logins?…` | như trên | lọc theo tài khoản của nhân vật; 404 khi không có | cùng dạng |
| `GET /logins/ips?username=&days=` | | 400 khi thiếu `username`; `days` 1–`GAME_LOG_DAYS` (mặc định 7) | `{username, days, since, ips: [{ip, others, accounts: [{username, count, lastAt}]}]}` |
| `GET /logins/devices?username=&days=` | | như trên | `{username, days, since, devices: [{id, model, os, others, accounts: [{username, count, lastAt}]}]}`, máy có tài khoản khác trước |

## Nhật ký nhân vật

Những việc đổi nhân vật ngoài đồ và tiền (migration 0044: bảng `journal_log`; `core::history::journal`), cùng hàng đợi, lô, hạn giữ. So nhân vật trước và sau mỗi thao tác qua `act` (như lịch sử đồ), lúc vào game (nguồn `login`: bảng EXP hay nhiệm vụ đổi từ lần trước) và lúc quản trị viên sửa qua `PATCH /players/{id}` (nguồn `admin`). Nguồn như [lịch sử đồ](#lịch-sử-trận-và-đồ).

| `kind` | Khi | `detail` |
|---|---|---|
| `level` | cấp đổi (lên cấp, quản trị viên sửa) | `{from, to}` |
| `exp` | EXP đổi ngoài trận (EXP của trận đã ở lịch sử trận; thao tác của trận không ra dòng này) | `{exp, level, expAfter}`; `exp` là tổng EXP chênh (theo bảng EXP), âm là mất |
| `quest_accept`, `quest_done`, `quest_remove` | nhận, xong, mất nhiệm vụ (mất: quản trị viên xoá) | `{quest}` (+ `questName` ở API) |
| `daily_accept`, `daily_done`, `daily_cancel` | nhiệm vụ ngày: nhận, xong (theo kết quả của hàm luật; quản trị viên xoá thì đủ tiến độ là xong), huỷ | `{quest}` (+ `questName`) |
| `points` | cộng điểm tiềm năng | `{added: [Cường Lực, Thân Pháp, Nội Lực, Thể Lực], left}` |
| `points_reset` | điểm đã cộng giảm (Tẩy Tủy Đan, quản trị) | `{before: [4], after: [4], left}` |
| `skill` | học hay nâng kỹ năng | `{skill, from, to, left}` (+ `skillName`) |
| `skill_reset` | kỹ năng mất cấp (Tẩy Kinh Đan, quản trị) | `{skills: [{skill, from, to}], left}` (+ `skillName` từng dòng) |
| `move_reject` | server chặn bước đi (Move): mỗi 20 lần một dòng, phần còn lại lúc rời game; nguồn `other` | `{map, count, outside, jump, physics, speed, lag, clock, clockPercent}` (+ `mapName`): ra ngoài bản đồ, nhảy lên quá `JUMP_TIME`, sai luật đi (`movement::check`: đứng trên không, xuyên nền…), quá tốc (thùng quãng đi). Thêm `lag` (trong `count`, số bước do mạng lag), `clock` và `clockPercent` (số đoạn Ping cho thấy đồng hồ của máy chạy nhanh, đoạn nhanh nhất theo phần trăm giờ thật): [cách tách](movement.md#mạng-lag-hay-tăng-tốc). Đoạn đồng hồ nhanh thì ghi ngay, `count` có thể là 0. Dòng cũ không có ba số này |
| `clan_war_fight` | một trận Tàn Sát của Tranh Bá Sứ Quân, cả hai người; nguồn `clan_war` | `{week, foe, foeName, won, points, streak, void?}`; `void` (`same_foe`, `same_device`, `early_exit`) khi trận không tính điểm; dòng người thua: `points` là điểm đối thủ nhận, `streak` là chuỗi của mình sau trận |
| `clan_war_prize` | thư quà Tranh Bá đã gửi; nguồn `clan_war` | `{week, board, rank, clan, clanName}` |
| `rename` | [Đổi tên](profile.md) được; nguồn `profile` | `{from, to, price, currency}`: tên cũ, tên mới, số tiền đã trả, loại tiền (0 Xu, 2 Kim) |
| `look` | [Đổi ngoại hình](profile.md) được; nguồn `profile` | `{from: [6], to: [6], price, currency}`: khối lựa chọn cũ và mới (giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ) |
| `trial` | hết một lượt leo [Thập Nhị Ải](trials.md); nguồn `trials` (lượt của ngày cũ chốt ở lần mở Vượt Tháp kế tiếp, nên người bỏ hẳn thì không có dòng này) | `{day, level, cleared, gates, end, cards: [[thẻ, bậc]], guarded, partial, countered, hit, replays, kim}` (`kim`: đã trả để đánh tiếp); `end`: `won`, `lost`, `quit`, `day` (sang ngày), `dropped` (rớt mạng quá số lần) |

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /players/{id}/journal?limit=&offset=&kind=&from=&to=` | | 400 khi `kind` lạ hay `from ≥ to`; 404 | trang `{id, at, kind, kindName, source, detail}`, mới nhất trước |

## Hoàn đồ

Quản trị viên gửi lại đồ, tiền người chơi đã mất từ một dòng lịch sử (`crates/admin/src/restore.rs`, luật ở `core::admin::restore`). Nút **Hoàn** ở tab Lịch sử của người chơi: dòng mất đồ (số âm) của "Nhận, mất đồ" và dòng `fail`, `downgrade` của "Đập, mở". Bấm thì mở hộp xác nhận: xem trước (`dryRun`) những gì sẽ gửi, ô lý do (bắt buộc), ô Hoàn cả tiền đã trả (chỉ dòng "Đập, mở").

- **Gửi bằng thư Hệ Thống** (`Hoàn trả vật phẩm`, nội dung có giờ mất và lý do), cùng đường với `POST /mails`: người online nhận MailNew ngay, offline thấy lúc vào game; nhận vào túi theo luật hòm thư (túi đầy thì để trong thư), không bao giờ quá sức chứa túi. Thư hiện ở tab Thư của người chơi.
- **Mỗi dòng hoàn được một lần**: bảng `restores` (migration 0046, khoá chính `(source, row_id)`) và khoá thư `restore:item:<id>` / `restore:action:<id>` ghi cùng transaction với thư. Lần hai (kể cả hai người bấm cùng lúc) trả 409 `Dòng này đã hoàn lúc <giờ> (<người>)`; thử trước dòng đã hoàn cũng 409. Bảng lịch sử hiện "Đã hoàn" (`restored`: người, giờ, lý do, mã thư).
- **Đúng món đã mất**: cùng mã, số lượng, cấp +, phẩm chất, hệ, mã bốc (chỉ số), cờ khoá; độ bền đầy. Dòng ghi trước migration 0046 không có hệ và cờ khoá: hoàn không hệ, khoá, và `exact: false` (giao diện báo). Món chồng được chia theo xếp chồng (tối đa 999 một dòng thư); quá 20 dòng thư (`ITEMS_MAX`) thì 400.
- **Theo loại dòng**:

| Dòng | Gửi |
|---|---|
| "Nhận, mất đồ", số âm (vứt, bán, dùng, phí...) | đúng món hay đúng số tiền của dòng (40 Xu, 42 Kim thành tiền trong thư). Dòng số dương 400. Nguồn `smith`, `craft`, `open`, `lucky` (việc có dòng "Đập, mở") 400 `Mất đồ do đập, mở, chế tạo, lật thẻ: hoàn ở tab Đập, mở` và giao diện không hiện nút: hoàn ở dòng việc đó, để một lần đập hỏng không hoàn được hai lần (dòng mất đá và dòng việc) |
| `downgrade` (Nâng cấp không Bùa tụt cấp) | món ở cấp + trước (`plus_before`), cùng phẩm chất, hệ trước, mã bốc, cờ khoá (migration 0046 thêm `item_roll`, `item_locked` vào `action_log`); cùng nguyên liệu đã tốn (đá, Bùa) |
| `fail` (Nâng cấp có Bùa, Luyện đá, Ghép Nhẫn, Chế tạo hỏng...) | nguyên liệu đã tốn (`materials`, món giống nhau gộp lại) |
| `success` | 400 `Việc này thành công, không có gì để hoàn` |
| mọi dòng "Đập, mở" khi chọn Hoàn cả tiền | thêm `xu`, `kim` đã trả |

- **Món tụt cấp vẫn còn**: thư không lấy lại món + thấp trong túi (lấy món của người chơi và gửi thư không gộp được vào một transaction an toàn khi người đó đang online, và người chơi có thể đã nâng tiếp, bán, mặc món đó). Xem trước báo `stillHeld` `{place (bag, worn), slot, plus}` khi túi hay đồ đang mặc còn món cùng mã, mã bốc, cấp + sau; muốn bỏ thì quản trị viên xoá ở tab Túi đồ (`POST /players/{id}/items/remove`) sau khi gửi.
- Lịch sử thao tác: `player.restore`, đối tượng `character:<id>`, request `{source, rowId, reason, refundCost}`, kết quả là những gì đã gửi (cả lần bị từ chối, như mọi lệnh). Thử trước không ghi.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `POST /players/{id}/restore` | `{source: "item" hay "action", rowId, reason, refundCost?, dryRun?}` | `source` lạ 400; lý do 1–200 ký tự (thử trước không cần); 404 khi không có nhân vật hay dòng không phải của nhân vật đó; 400 dòng nhận đồ, việc thành công, món không còn trong dữ liệu, quá 20 món; 409 đã hoàn | `{source, rowId, characterId, dryRun, items: [{item, name, qty, plus, quality, element, roll, locked, durability}], xu, kim, refundCost, exact, stillHeld, mailId (null khi thử trước), online}` |

## Cảnh báo bất thường

Server tự quét lịch sử gần đây tìm người chơi bất thường (`core::alerts` tính, `game_server::alerts::scan` đọc số và ghi, task `tasks/alerts.rs`). Trang **Cảnh báo** của trang quản trị; số cảnh báo mới hiện trên menu và ở Tổng quan.

- **Quét** mỗi `scan_minutes` phút (lần đầu sau một vòng kể từ lúc khởi động), trong task riêng: lỗi chỉ ghi log, không chặn game; mỗi lúc một lần quét (`Scanner`). Nút Quét ngay (`POST /alerts/scan`) chạy cả khi `enabled = false`.
- **Rẻ**: mỗi luật một câu SQL gom theo nhân vật (`GROUP BY`), chỉ đọc khoảng gần nhất qua chỉ mục thời gian (`item_log (item_id, at)` và `sent_mails (created_at)` mới ở migration 0046, `battle_log (at)`, `action_log`, `login_log`, `journal_log`, `market_listings`); không quét cả bảng, không tải dòng về server. Test trên PostgreSQL với chừng 4.700 dòng mới: một lần quét chừng 20 ms.
- **Một cảnh báo đang mở mỗi (luật, nhân vật)**: quét lại thấy nữa thì cập nhật (`last_seen`, `hits`, mức, số liệu) chứ không thêm dòng. `Đã xem` mà mức tăng thì về `Mới`. `Bỏ qua` thì quét lại trong khoảng của luật vẫn chỉ cập nhật cảnh báo đó (giữ trạng thái, không báo lại); hết khoảng đó mà còn thấy thì mở cảnh báo mới. Cảnh báo không thấy lại quá `GAME_LOG_DAYS` ngày thì xoá (cùng lần quét).
- **Trạng thái**: `new` (Mới), `seen` (Đã xem), `ignored` (Bỏ qua), kèm ghi chú (≤ 500 ký tự); đổi qua `PATCH /alerts/{id}`, ghi lịch sử `alert.update` (đối tượng `alert:<id>`). Nút **Đã xem tất cả** (`POST /alerts/seen`) đổi một lần mọi cảnh báo Mới khớp loại, mức, nhân vật đang lọc thành Đã xem, ghi `alerts.seen`.
- **Mức**: `low`, `medium`, `high`; gấp `high_multiple` lần ngưỡng thì lên một mức.

| Luật (`rule`) | Bắt khi | Số liệu (`evidence`) |
|---|---|---|
| `money` Lãi tiền bất thường | tổng được trừ mất của Xu / Kim trong 1 giờ hay 24 giờ vượt ngưỡng, **không** tính nguồn `admin` và nguồn chuyển (`market`, `mail`). Mức Trung bình | `{windows: [{currency, item, hours, net, limit}], sources: [{currency, source, hour, day}]}` |
| `transfer` Nhận tiền qua chợ, thư | tiền nhận qua `market`, `mail` trong 24 giờ vượt ngưỡng chuyển (thư quản trị viên gửi cũng là nguồn `mail` lúc người chơi nhận). Mức Thấp | như trên |
| `exp_rate` EXP mỗi giờ quá cao | EXP (trận thắng và nhật ký `exp`, trừ admin sửa và Bình Kinh Nghiệm: nguồn `admin`, `use`) trong `exp_window_minutes`, quy ra mỗi giờ, ≥ `exp_min` và ≥ `exp_multiple` × phân vị `exp_percentile` của người cùng khoảng cấp (± `exp_level_band`, không tính chính người đó), cần ít nhất `exp_min_sample` người | `{windowMinutes, exp, perHour, level, levelFrom, levelTo, percentile, percentileExp, ratio, multiple, sample}` |
| `lucky` May mắn bất thường | các dòng "Đập, mở" có tỉ lệ 1–99% trong `lucky_window_hours`, ≥ `lucky_min_rows` dòng: xác suất được từng ấy lần trở lên (Poisson-nhị thức, chính xác tới 3.000 dòng, trên nữa xấp xỉ chuẩn) < `lucky_max_p` và lệch ≥ 3 độ lệch chuẩn. Mức Cao khi p < `lucky_max_p`/1000 | `{hours, rows, successes, expected, z, p, byKind}` |
| `same_ip` Cùng IP giao dịch | hai nhân vật của hai tài khoản từng đăng nhập cùng IP trong `same_ip_window_hours` mua bán Chợ trời hay gửi thư cho nhau ≥ `same_ip_min_trades` lần; một cảnh báo cho mỗi bên. Mức Cao khi ≥ 5 lần, Xu chợ ≥ `transfer_xu_day` hay Kim chợ ≥ `transfer_kim_day` (0 = bỏ ngưỡng đó) | `{hours, trades, marketXu, marketKim, partners: [{characterId, name, ips, market, marketXu, marketKim, mails, mailItems, lastAt}]}`; `marketXu` chỉ tin Xu, `marketKim` tin Kim (13/12) |
| `fast_actions` Đi nước nhanh như máy | trong `fast_window_hours`, chỉ trận có ≥ `fast_min_actions` lần đo nhịp tay: ≥ `fast_min_battles` trận có trung vị < `fast_react_ms` (nhanh), hay ≥ từng ấy trận **không bật tự động** có độ lệch chuẩn < `regular_sd_ms` (đều như máy). Mức Vừa | `{hours, battles, fast, regular, auto, fastMs, regularSdMs, minBattles, minActions, bestMedianMs, avgMedianMs, minMs, lastAt}` |
| `auto_fast` Tự động nhanh hơn game cho phép | trong `fast_window_hours`, chỉ trận **bật tự động** có ≥ `auto_fast_min_actions` lần đo: ≥ `auto_fast_min_battles` trận có trung vị < `auto_fast_ms`. Tự động của game không thể dưới 1 s nên đây là client sửa hay công cụ tăng tốc. Mức Cao | `{hours, battles, fast, fastMs, minBattles, minActions, bestMedianMs, avgMedianMs, minMs, lastAt}` (chỉ trận bật tự động; `lastAt` là trận nhanh gần nhất) |
| `too_early` Đi nước trước khi game diễn xong | trong `fast_window_hours`, tổng số nước, kỹ năng, bình tới **sớm hơn hoạt cảnh tối thiểu** client phải diễn (cột `early` của `battle_log`) ≥ `too_early_min_moves`. Game thật chưa mở lượt thì chưa gửi được nên đây là bot gửi gói thẳng hay client bỏ hoạt cảnh. Mức Cao | `{hours, battles, moves, early, minMoves, marginMs, maxGapMs, lastAt}` (`battles`: trận có nước sớm; `moves`: mọi lần đo trong khoảng; `maxGapMs`: lần sớm nhất; `lastAt`: trận có nước sớm gần nhất) |
| `gap_regular` Nghỉ giữa trận đều như máy | trong `fast_window_hours`, chỉ trận **không bật tự động**: nghỉ = bắt đầu trận sau (`at − ms`) − kết thúc trận liền trước, chỉ lần nghỉ 0–60 s (`GAP_MAX_MS`; lâu hơn là dừng chơi). ≥ `gap_min_battles` lần nghỉ và phân vị 90 (rời rạc, `core::alerts::gap_stats`, SQL `percentile_disc` cùng cách) < `gap_p90_ms`. Mức Vừa, Cao khi phân vị 90 ngắn hơn ngưỡng `high_multiple` lần | `{hours, gaps, p50Ms, p90Ms, maxP90Ms, minGaps, lastAt}` |
| `no_device` Đánh tay rất nhiều, không báo thiết bị | trong `fast_window_hours`, ≥ `no_device_min_battles` trận **không bật tự động** mà `device_reports` không có dòng hay báo cáo mới nhất trước đầu khoảng trừ 24 giờ (`NO_DEVICE_LOOKBACK_MS`). Game bản mới gửi DeviceReport mỗi lần vào game ([Kiểm tra thiết bị](device.md)); bot gửi gói thẳng thì không. Mức Vừa (client cũ cũng không gửi), Cao khi số trận gấp `high_multiple` lần ngưỡng | `{hours, battles, minBattles, lastReportAt, lastAt}` (`lastReportAt` 0: chưa từng có) |
| `move_reject` Đi quá tốc, sai luật đi | Nhật ký `move_reject` trong `move_window_hours` cộng lại: bước bị chặn **trừ bước do mạng lag** (`suspect` = `count` − `lag`) ≥ `move_min_rejects`, hay số đoạn đồng hồ của máy chạy nhanh (`clock`) ≥ `move_min_clock`. Mức Vừa; Cao khi một trong hai gấp `high_multiple` lần ngưỡng | `{hours, count, suspect, lag, min, clock, clockPercent, minClock, outside, jump, physics, speed, maps, lastAt}` |
| `nonstop` Đánh liền nhiều giờ | đoạn đánh tay dài nhất trong 24 giờ gần nhất ≥ `nonstop_hours`: các trận **không bật tự động**, trận sau bắt đầu (`at − ms`) không quá `nonstop_gap_minutes` sau lúc kết thúc muộn nhất của các trận trước (`core::alerts::play_runs`, SQL cùng cách). Mức Thấp (người thật cũng chơi lâu) | `{from, to, hours, battles, minHours, gapMinutes}` |
| `device_tamper` Công cụ can thiệp vào game | client báo Frida, hook, debugger, thư viện lạ, công cụ gian lận trong DeviceReport ([Kiểm tra thiết bị](device.md)). **Không qua lần quét**: ghi ngay khi nhận gói, mỗi phiên một lần mỗi cờ mới. Mức Cao (Frida, hook, thư viện lạ) hay Vừa (debugger, công cụ gian lận) | `{platform, flags, checked, appVersion, model, evidence, at}`: `flags`, `checked` là mã cờ (`frida`, `hook`…), `evidence` các dòng ngắn client gửi (`maps:frida-agent`, `port:27042`) |
| `device_rooted` Máy root, jailbreak, giả lập | như trên với root, jailbreak, giả lập, tắt SIP, hệ điều hành bản debug. Mức Thấp (nhiều người chơi thật dùng máy root, giả lập) | như trên |

**Dấu hiệu chơi bằng máy** (`fast_actions`, `auto_fast`, `too_early`, `gap_regular`, `no_device`, `move_reject`, `nonstop`, migration 0047 và 0065; chỉ cảnh báo, server không tự chặn: người dùng 05/12 chọn).

- **Nhịp tay** đo ở server, theo giờ server nhận gói nên client không sửa được: từ lúc tới lượt người chơi (BattleStart, hay server gửi xong các gói của lượt trước: cuối `fight::next`) tới lúc nhận nước, kỹ năng, bình đúng `seq` (`Fight::ready`, `Fight::acted`). Mỗi trận giữ tối đa 500 lần đo, lúc kết thúc ghi vào `battle_log`: `auto` (đang bật Tự động của game: `Conn::auto`), `actions`, `react_min_ms`, `react_med_ms`, `react_sd_ms` (`core::alerts::Pace`). Dòng trước migration để trống, không xét. Nước bị từ chối vẫn tính lần đo của nó; lần đi lại ngay sau đó không đo (chưa tới lượt mới).
- **Không bắt nhầm tự động của game**: tự động chờ ≥ `BattleFlowSpec.Auto.MoveMs` (1 s) sau khi bàn nhận nước (rơi xong, hiện xong chữ lượt), nên nhịp tay server thấy ≥ 1 s cộng thời gian hoạt ảnh, trên xa `fast_react_ms`. Riêng bản game 0.1.147 ở trận tính giờ (Luyện Ngục, Bạch Hổ) chờ 400 ms, cộng hoạt ảnh thì trung vị khoảng 1,2 s, vẫn trên `auto_fast_ms`; bản sau đó trở lại như mọi trận. Nhịp của tự động đều nên trận bật tự động không xét đều; `nonstop` bỏ trận bật tự động (`[auto] unlimited`: tự động không giới hạn giờ).
- **Tự động nhanh hơn game** (`auto_fast`, 10/12): cũng vì tự động của game chờ 1 s, trận bật tự động mà trung vị dưới `auto_fast_ms` (900 ms) là client đã sửa thời gian chờ hay công cụ tăng tốc. Số thật trên production 10/12: tự động của người chơi thường 2,7–3,5 s; một nhân vật 0,8 s, một nhân vật 0,33–0,46 s, đều trên `fast_react_ms` nên `fast_actions` không bắt. Cờ `auto` là trạng thái lúc kết thúc trận: người tắt tự động giữa trận rồi đánh tay nhanh có thể vào luật này, nên cần `auto_fast_min_battles` trận.
- **Đi nước trước khi game diễn xong** (`too_early`, chủ game 12/12, migration 0065): bot gửi gói thẳng chờ cố định khoảng 1 s thì `fast_actions` (300 ms) không bắt, nhưng vẫn gửi trước khi game thật diễn xong lượt quái. Mỗi gói trận gửi xuống, server cộng tick hoạt cảnh **tối thiểu** client phải diễn trước khi mở lượt (`core::alerts::shown`, theo tick 40 ms của `BattleFlowSpec`): nước của người chơi 8 (một đợt ăn quân `ClearWait`), mỗi nước quái 47 (`TurnWaitMob` 15 + `Mob.GlidePause` 20 + `SwapWait` 4 + `ClearWait` 8), mỗi kỹ năng quái 15, trả lượt sau lượt quái 5 (`TurnWaitPlayer`); một lượt có quái đi một nước là 2,4 s. Chỉ lấy phần chắc chắn có (bỏ thời gian rơi, chờ sau kỹ năng, bình, nhiều đợt ăn quân) nên luôn ngắn hơn thật. `Fight::ready` chuyển số đã cộng thành sàn của lượt, `Fight::acted` ghi sàn cạnh nhịp tay; lúc kết thúc trận, lần đo có `nhịp + too_early_margin_ms < sàn` là sớm (`Pace::with_early`), ghi `battle_log.early` (số lần) và `early_gap_ms` (lần sớm nhất). Không bắt nhầm: client đếm tick theo đồng hồ (`GameTicker.LogicTick`, tối đa 2 tick mỗi khung hình), máy yếu hay về nền thì bỏ tick chứ không diễn nhanh hơn; mạng chỉ làm nước tới muộn hơn. Lề 300 ms bù làm tròn tick. Trận tính giờ (Bạch Hổ, Luyện Ngục) không có sàn; lượt đầu trận sàn 0. Số thật trên production 11–12/12 trước luật này: XaHoiDen đánh tay trung vị 1,5–2,1 s, nhanh nhất 1,03–1,05 s mọi giờ, trong khi người chơi thường 3,4–4,4 s.
- **Nghỉ giữa trận, báo cáo thiết bị** (`gap_regular`, `no_device`, chủ game 12/12): không cần cột mới, tính từ `battle_log` và `device_reports` trong database lúc quét (chỉ trả nhân vật vượt ngưỡng, server không giữ gì thêm trong RAM). Số production 24 giờ tới 12/12 (trận tay): phân vị 90 lần nghỉ của 3 nhân vật nghi bot 2,9 s, 9,3 s, 9,7 s (3.200–4.600 trận); người chơi thường từ 12,8 s trở lên (nhiều nhất 636 trận). Cả 3 nhân vật nghi bot chưa từng gửi DeviceReport; nhưng 12/12 mới khoảng 60% phiên vào game có báo cáo (client cũ, bản Editor không gửi) nên `no_device_min_battles` để 1.000. Câu SQL nghỉ giữa trận đo trên production: khoảng 100 ms, sắp xếp khoảng 1 MB.
- **Bot giả nhịp người** (chờ ngẫu nhiên 1–2 s) thì `fast_actions` không bắt được; còn `too_early` (khi chờ ngắn hơn hoạt cảnh), `nonstop` (đánh tay liền nhiều giờ) và `exp_rate`.
- **Bước đi bị chặn**: Move bị từ chối (server gửi lại Position) được đếm theo lý do trên kết nối (`movement::Rejects`) rồi ghi Nhật ký `move_reject`. Bước do mạng lag được tách riêng và không tính vào ngưỡng; tăng tốc còn lộ qua nhịp Ping ([movement.md](movement.md#mạng-lag-hay-tăng-tốc)).

- **Ngưỡng** ở mục `[alerts]` của world.toml, sửa lúc chạy ở trang Cấu hình (mục `alerts`, có hiệu lực từ lần quét sau). Mặc định:

| Khoá | Mặc định | |
|---|---|---|
| `enabled`, `scan_minutes` | `true`, 10 | |
| `high_multiple` | 3 lần | gấp chừng này lần ngưỡng thì lên một mức |
| `xu_hour`, `xu_day` | 5.000.000, 30.000.000 | Lãi Xu 1 giờ, 24 giờ |
| `kim_hour`, `kim_day` | 1.000, 5.000 | |
| `transfer_xu_day`, `transfer_kim_day` | 20.000.000, 5.000 | nhận qua chợ, thư trong 24 giờ |
| `exp_window_minutes`, `exp_percentile`, `exp_multiple`, `exp_min_sample`, `exp_level_band`, `exp_min` | 60, 95, 3, 10, 5, 1.000 | |
| `lucky_window_hours`, `lucky_min_rows`, `lucky_max_p` | 168, 20, 0,0001 | |
| `same_ip_window_hours`, `same_ip_min_trades`, `same_ip_ignore` | 72, 1, `[]` | `same_ip_ignore`: IP không tính (IP của proxy, NAT, mạng nội bộ Docker) |
| `fast_window_hours`, `fast_react_ms`, `regular_sd_ms`, `fast_min_actions`, `fast_min_battles` | 24, 300, 25, 5, 10 | [project đặt 05/12]; ngưỡng ms 0 là tắt kiểm đó. Chưa có số đo người chơi thật: xem phân bố `react_med_ms` vài ngày rồi chỉnh |
| `auto_fast_ms`, `auto_fast_min_actions`, `auto_fast_min_battles` | 900, 3, 10 | [chủ game 10/12]; dùng chung `fast_window_hours`. `auto_fast_ms` 0–5000, 0 là tắt; dưới 1000 không bao giờ bắt nhầm (tự động của game chờ 1 s), trên 1000 bắt cả tăng tốc nhẹ (công cụ ×2 ra khoảng 1,4–1,7 s) nhưng có thể bắt nhầm máy, mạng rất nhanh: xem phân bố `react_med_ms` của trận bật tự động trước khi nâng |
| `too_early_min_moves`, `too_early_margin_ms` | 300, 300 | [chủ game 12/12]; dùng chung `fast_window_hours`. `too_early_min_moves` 0 là tắt; `too_early_margin_ms` 0–5000, đổi chỉ áp dụng cho trận kết thúc sau đó |
| `gap_min_battles`, `gap_p90_ms` | 500, 11.000 | [chủ game 12/12]; dùng chung `fast_window_hours`. `gap_min_battles` 0 là tắt; `gap_p90_ms` 1000–60000 |
| `no_device_min_battles` | 1.000 | [chủ game 12/12]; dùng chung `fast_window_hours`; 0 là tắt. Hạ xuống khi hầu hết người chơi đã lên bản client có Kiểm tra thiết bị |
| `move_window_hours`, `move_min_rejects`, `move_min_clock` | 1, 60, 2 | [project đặt 05/12, 21/12]; hai số sau 0 là tắt kiểm đó |
| `nonstop_hours`, `nonstop_gap_minutes` | 8, 10 | [project đặt 05/12]; `nonstop_hours` 0 là tắt |
| `device_checks` | true | [chủ game 09/12] công tắc [Kiểm tra thiết bị](device.md): false thì DeviceCheck lúc vào game báo client không kiểm và server bỏ DeviceReport. Người đang online giữ lệnh lúc vào game tới lần vào sau. Trang Ngưỡng cảnh báo có công tắc **Kiểm tra thiết bị** |

- **IP sau proxy**: `login_log.ip` là địa chỉ server thấy. Server chạy sau proxy hay NAT mà mọi người cùng một IP thì luật `same_ip` báo sai hàng loạt: thêm IP đó vào `same_ip_ignore`.
- Chỉ mục `journal_log (kind, at)` (migration 0047) cho luật `move_reject`.
- Bảng `alerts` (migration 0046): `id, rule, character_id, severity (1–3), status, evidence JSONB, first_seen, last_seen, hits, note, updated_by, updated_at`.
- `device_tamper`, `device_rooted` không có ngưỡng trong `[alerts]` và không theo `enabled` (client báo thì ghi). Khoảng của luật (`span_ms`, cho cảnh báo đã Bỏ qua) là 7 ngày (`device::ALERT_SPAN_MS`). `hits` đếm số phiên (hay số lần thêm cờ mới trong phiên) đã báo.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /alerts?status=&rule=&severity=&characterId=&limit=&offset=` | | `rule` một hay nhiều mã cách dấu phẩy (`rule=money,transfer`), trùng thì giữ một; mã lạ 400 (câu liệt kê mã đúng); `limit` mặc định 20, tối đa 200 | `{items: [{id, rule, ruleName, characterId, name, severity, severityName, status, statusName, evidence, firstSeen, lastSeen, hits, note, updatedBy, updatedAt}], total, limit, offset, counts: {new, seen, ignored}, lastScan, scanMinutes, enabled, rules, ruleCounts: [{rule, count}], severities, statuses}`; thấy lại gần nhất trước; `counts` của cả bảng; `ruleCounts` đủ mọi luật (0 khi không có), theo `status`, `severity`, `characterId` đang lọc nhưng không theo `rule` (số trên từng chip loại); `lastScan` như `POST /alerts/scan` (null khi chưa quét từ lúc server chạy) |
| `PATCH /alerts/{id}` | `{status?, note?}` | cần ít nhất một trường; ghi chú ≤ 500 ký tự (chuỗi rỗng là xoá); 404 khi không có | cảnh báo như trên |
| `POST /alerts/seen` | `{rule?, severity?, characterId?}` | `rule` như `GET /alerts`; mã lạ 400; chỉ đổi cảnh báo Mới (một câu UPDATE) | `{updated}` |
| `POST /alerts/scan` | `{}` | | `{at, created, updated, byRule: [{rule, name, found}], pruned, ms}` |

## App nguy hiểm

Game quét tên gói (Android) hay scheme (iOS) ở màn Đăng nhập theo các nhóm của khoá cấu hình `package_guard` (nhóm quyền Theo dõi), gửi lại gói khớp; nhóm không cho vào thì server từ chối Đăng nhập và Vào game. Hai tab cuối của trang **Cảnh báo**: App nguy hiểm (máy phát hiện, `GET /package-hits?blocked=&search=&limit=&offset=`, bảng `package_hits`, migration 0006) và Nhóm app (cấu hình). Luật đầy đủ ở [package-guard.md](package-guard.md).

## Endpoint

Mọi đường dẫn dưới `/api/v1/admin`; bảng dưới chỉ ghi phần `data`. Kiểu đầy đủ của từng trường: Swagger UI hay [admin-openapi.json](../admin-openapi.json) (sinh từ code, test `the_openapi_file_lists_every_route_and_is_up_to_date` báo khi file cũ; cập nhật bằng `UPDATE_OPENAPI=1 cargo test -p game-admin openapi`).

### Đăng nhập

| | Request | `data` |
|---|---|---|
| `POST /auth/login` | `{username, password}` (tên không phân biệt hoa thường) | `{accessToken, tokenType, expiresIn, expiresAt, username}` + `Set-Cookie: cllt_refresh=…`; 401 `Sai tên đăng nhập hoặc mật khẩu` hay `Tài khoản quản trị đã bị khoá`; 429 |
| `POST /auth/refresh` | cookie `cllt_refresh` | như đăng nhập (access token mới, cookie mới; trong 30 giây sau khi token đã đổi thì không có cookie); 401 `Phiên đăng nhập đã hết, đăng nhập lại` và cookie `Max-Age=0` |
| `POST /auth/logout` | cookie `cllt_refresh` | `{ok}`, huỷ lần đăng nhập, cookie `Max-Age=0` |
| `GET /auth/me` | | `{actor, username, expiresAt, role, roleName, perms}` (hết hạn access token; vai trò và quyền thật, [Vai trò và quyền](#vai-trò-và-quyền)) |
| `POST /auth/password` | `{current, new}` | đổi mật khẩu của mình: 400 khi sai mật khẩu đang dùng, mới trùng cũ hay sai dạng; 429 như đăng nhập. Xong thì huỷ mọi lần đăng nhập khác của tài khoản (giữ lần đang dùng) và trả access token mới (token cũ hết dùng vì `pwd` khác): `{closedSessions, token: {accessToken, …}}`. Lịch sử chỉ ghi `closedSessions` |

### Xem

| | `data` |
|---|---|
| `GET /metrics?days=` | [Số liệu vận hành](#số-liệu-vận-hành) |
| `GET /dashboard/overview` | `{protocol, uptimeSecs, online, store ("bộ nhớ" hay "PostgreSQL"), maps, npcs, quests, items, mobs, sessions, now}` |
| `GET /maps` | mỗi bản đồ `{id, name, width, height, players: [{id, name, level, x, y, battle}]}` |
| `GET /players?q=&minLevel=&maxLevel=&map=&online=&element=&minXu=&maxXu=&minKim=&maxKim=&minGoldBar=&maxGoldBar=&locked=&clone=&character=&clan=&platform=&ip=&sort=&limit=&offset=` | trang `{id, gameId, name, level, map, mapName, username, online, element, xu, kim, goldBar, locked, clone, clanId, clanName, platform}`; `character` `with` (mặc định: chỉ tài khoản đã tạo nhân vật, như ô chọn người chơi), `without` (chỉ tài khoản chưa tạo nhân vật), `any` (cả hai; trang Người chơi mặc định ô Nhân vật là Tất cả nên gửi `any`). Tài khoản chưa tạo nhân vật có `id`, `gameId` `null`, `name`, `mapName` trống, cấp, hệ, tiền 0, `online` `false`, `platform` `unknown`, xếp sau mọi nhân vật (theo tên đăng nhập) ở mọi kiểu `sort`; lọc theo cấp, bản đồ, online, hệ, tiền, sứ quân thì không khớp, lọc theo `q` (tên đăng nhập), `locked`, `clone`, `ip`, `platform=unknown` vẫn khớp. `q` tiền tố tên đăng nhập hay tên nhân vật, không phân biệt hoa thường (rỗng là mọi người, tối đa 50 ký tự); `map` là bản đồ đã lưu; `online` `true`/`false` (theo người đang trong game lúc hỏi); `element` 1 Hỏa, 2 Lôi, 4 Thủy; `minXu/maxXu` Xu, `minKim/maxKim` Kim, `minGoldBar/maxGoldBar` Thanh vàng, hai đầu đều tính; `locked` `true` tài khoản còn khoá lúc hỏi, `false` không khoá; `clan` `any` (có sứ quân), `none` (không ở sứ quân nào) hay mã sứ quân, theo sổ sứ quân của server, sứ quân đang chờ giải tán vẫn tính; `platform` theo báo cáo thiết bị mới nhất (`unknown` là chưa có báo cáo, `android`, `ios`, `windows`, `macos`, `linux`; như `GET /players/{id}/device`); `ip` tài khoản từng đăng nhập thành công (`login_log` kết quả `ok`) từ đúng IP này (tối đa 50 ký tự); `sort` `id` (mặc định), `level`, `xu`, `kim`, `goldBar` (lớn trước), thêm `-` phía trước là nhỏ trước. 400 khi cấp từ > cấp tới, khoảng tiền ngược, `element`, `platform`, `clan`, `character` hay `sort` lạ |
| `GET /players/{id}` | `{character, online, live, stats, bag, equipment, skills, quests, daily, welfare, unreadMail, account, leveling, device}` (`character.goldBar`: điểm [thanh vàng](#thanh-vàng), chỉ đọc). `leveling` = `{expToNext, pointsPerLevel, skillPointsPerLevel}` (`expToNext[i]` là thanh EXP của cấp `i + 1`, số dòng là cấp tối đa) để form Sửa xem trước ô Cộng EXP (`admin/src/lib/leveling.ts`, cùng phép tính `gain_exp`). `stats` là `stats::of` (tiềm năng gồm đồ, tấn công, phòng thủ, chính xác, né, chí mạng, HP tối đa); mỗi món có `lines: [{stat, base, plus}]` (`gear::lines`: gốc theo mã bốc và phẩm chất, cộng cường hoá); `live` là vị trí đang đứng khi online (chưa lưu); `account` đã che. `character` có `fame` (danh vọng), `title` (mã danh hiệu đang đeo còn hạn, 0 không đeo), `titleName`, `titleUntil` (ms Unix, 0 không đeo), `titles` (Sổ danh hiệu: `[{title, name, until, worn, expired}]` theo mã, mọi dòng đang lưu kể cả dòng đã quá hạn mà server chưa xoá, `expired` = quá hạn lúc `now`) và `now` (giờ máy chủ lúc trả lời, ms Unix: trang tính "còn lại" theo giờ này) ([Danh hiệu](arena.md#danh-hiệu)). Trang nhân vật có tab Sổ danh hiệu (tên, còn lại, hết hạn lúc, dòng đang đeo). `device`: báo cáo thiết bị mới nhất ([Kiểm tra thiết bị](device.md)) `{platform, platformName, appVersion, model, flags: [{code, name}], checked: [{code, name}], evidence, firstAt, at, reports}`, null khi client chưa gửi (bản cũ); trang nhân vật hiện ô **Thiết bị**. 404 khi không có |
| `GET /quests/stuck` | `[{questId, name, step, stepText, players}]`, nhiều người trước; chỉ các bước chưa xong; bước bằng số bước là `Xong các bước, chờ nhận thưởng` |
| `GET /logs?action=&actor=&target=&ok=&from=&to=&limit=&offset=` | trang lịch sử `{id, at, actor, action, target, request, result, ok}`, mới nhất trước; `limit` tối đa 200. `action`, `actor` là tiền tố (`player.`, `config.shops.`, `session:`), `target` đúng nguyên văn (`character:12`), `ok` `true`/`false`, `from ≤ at < to` (ms Unix). 400 khi chuỗi quá 100 ký tự hay `from ≥ to` |
| `GET /items/all` | cả bảng vật phẩm, hai loại tiền (40 Xu, 42 Kim, `kind` "Tiền") đầu: `[{id, name, kind, stack, level, rollable, sell, gender, slot}]` (`slot` ô mặc của trang bị: `weapon`, `armor`, `hat`, `shoes`, `ring`, `necklace`, `pet`, `wing`; `null` khi không phải trang bị). Ô chọn món của trang quản trị (`ItemSelect`) tải một lần (cache 10 phút), lọc theo loại (Trang bị, Đá, Bùa, Dùng được, Khác, Tiền) và tìm theo tên không dấu hay mã trong trình duyệt; tiền chỉ chọn được ở bảng server nhận tiền như món (đồ rơi, Mở hộp, Lật hình) |
| `GET /items/groups` | nhóm vật phẩm đặt tên `[[item_group]]` của world.toml: `[{key, name, items}]` (mã lặp lại là nhiều phần hơn). Ô "Nhóm vật phẩm…" của nhóm trong rương ở tab Bảng rơi theo cấp, Luyện Ngục ([drops.md](drops.md#nhóm-vật-phẩm)); sửa qua khoá `item_groups` (tab Nhóm vật phẩm), lưu một khoá cấu hình là ô chọn tải lại |
| `GET /items?q=` | tối đa 50 `{id, name, kind, stack, level, rollable, sell, gender}`; theo mã đúng hay tên có chứa (không phân biệt hoa thường, dấu: [Tìm không dấu](#tìm-không-dấu)). `sell` là giá cửa hàng mua lại (Xu), `gender` 0 nam, 1 nữ, null cho mọi người |
| `GET /items?ids=1,2` | các món theo mã (tối đa 200 mã, mã không có thì bỏ), cùng dạng; để hiện tên trong bảng cấu hình. Mã 40, 42 trả thêm dòng tiền `{id, name: "Xu" / "Kim", kind: "Tiền", stack: 1, level: 0, rollable: false, sell: 0, gender: null}` (chỉ khi hỏi theo `ids`; ô tìm `q` không ra tiền) |
| `GET /mobs` | mọi quái `{id, name, level, element, hp, boss}` (cho Mô phỏng trận) |
| `GET /market/listings?item=&seller=&minPrice=&maxPrice=&expired=&sort=&currency=&limit=&offset=` | trang tin đang bán (cả tin hết hạn chưa trả về): `{id, item, price, currency, sellerId, seller, listedAt, expiresAt, expired}`; `currency` `xu` hay `kim` (Kim, 13/12). `seller` tiền tố tên người bán, `expired` `true` chỉ tin đã hết hạn chưa trả về; `sort` `new` (mặc định, mới nhất trước), `price` (rẻ trước), `-price`, theo giá thì tin Xu trước rồi tin Kim; `currency` lọc theo tiền (bỏ trống là mọi tin). 400 khi giá từ > giá tới, `sort` hay `currency` lạ |
| `GET /bosses` | `[{spawn, name, map, mapName, phase (waiting, open, killed, escaped), session, hp, maxHp, fighting, players, started, endsAt, nextOpen, daily, openMins}]` |
| `GET /bosses/{spawn}/board` | bảng sát thương của phiên (như cửa sổ Bạch Hổ trong game, người xem là admin nên không có "của mình"): `{spawn, phase (waiting: chưa có phiên nào, open, killed, escaped), session, started, hp, maxHp, killer: {id, name, tier, damage} hay null, tiers: [{tier, minLevel, maxLevel (0 không giới hạn), threshold, count, reached, totalDamage, rows: [{rank, id, name, level, damage}]}]}`; mỗi bậc tối đa 64 dòng (`BOARD_ROWS`), `count` là số người đã gây sát thương trong bậc, `reached` số người đủ ngưỡng, `totalDamage` tổng sát thương, cả ba tính trên cả bậc (`Pool::tier_totals`), không chỉ 64 dòng. 404 khi không có boss. Trang Boss mở một dòng thì hiện bảng này, tự làm mới mỗi 5 giây |
| `GET /bosses/history?spawn=&limit=&offset=` | lịch sử phiên boss thế giới đã hết (khác game gốc, chủ game chọn 08/12; [boss.md](boss.md#lịch-sử-phiên)), mới trước (lúc mở giảm dần), `limit` mặc định 20, tối đa 100, lọc theo `spawn` nếu có: `{items: [{id, spawn, bossName, mapName, session (số phiên của lần chạy server, đếm lại sau khi khởi động lại; dùng `id`), started, ended, outcome (killed, escaped), hp (máu còn lúc hết), maxHp, participants (mọi người đã vào đánh, kể cả 0 sát thương), killer: {id, name, tier, damage} hay null, leaders: [{tier, minLevel, maxLevel, id, name, level, damage}] (hạng 1 của mỗi bậc có người đánh, bậc thấp trước)}], total, limit, offset}`. Quyền xem Sự kiện & Boss. Trang Boss → tab **Lịch sử** (`/bosses/history`) |
| `GET /bosses/history/{id}` | một phiên với **mọi** dòng (không cắt ở 64): các trường của dòng danh sách và `tiers: [{tier, minLevel, maxLevel, threshold, count, reached, totalDamage, rows: [{rank, id, name, level, damage, reached}]}]` (tên, cấp như lúc vào đánh). 404 `Không có phiên boss N` |
| `GET /gold-bar/history?characterId=&name=&username=&from=&to=&limit=&offset=` | [lịch sử đổi thưởng thanh vàng](#thanh-vàng), mới nhất trước: trang `{id, at, username, characterId, name, periodStart, tier (first, next), currency (0 Xu, 2 Kim), amount, cap, before, after}`. Quyền Phần thưởng (Xem) |
| `GET /events` | `{base, effective, schedule, xuDefault, min, max, version, now}`: xem [Sự kiện](#sự-kiện) |

### Lệnh

Đường dẫn theo cách của ola: sửa một phần là `PATCH`, việc không phải tạo/sửa/xoá là `POST /<tài nguyên>/{id}/<việc>` (như `POST /megaphones/:id/remove` của ola).

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `POST /players/{id}/kick` | `{}` | 409 `Người chơi không online`; 409 khi chưa rời game kịp | `{kicked: true}` |
| `PATCH /players/{id}` | `{level?, addExp?, map?, x?, y?, quest?: {id, step, progress}, xu?, kim?, fame?, title?, titleUntil?, grantTitles?: [{title, until}], removeTitles?: [mã], kick?}` | cần ít nhất một trường; cấp 1–cấp tối đa của bảng EXP; đổi bản đồ thì cần cả x, y trong bản đồ; toạ độ được thả xuống chỗ đứng được (`land`) và lần vào game kế tiếp đứng đúng chỗ đó, không rơi từ mép trên ([vào bản đồ](movement.md#đáy-bản-đồ-vào-bản-đồ)); nhiệm vụ có thật, bước 0–số bước, tiến độ ≤ số cần của bước. Tăng cấp cộng điểm tiềm năng và điểm kỹ năng như lên cấp thường, EXP về 0, hồi đầy HP; hạ cấp không trả lại điểm đã cộng. `addExp` (1 tới tổng EXP lên cấp tối đa, sai thì 400 `EXP cộng thêm cần 1–…`) cộng sau khi đặt `level`, qua cùng hàm EXP của trận (`characters::gain_exp`): đủ mốc thì lên cấp (nhiều cấp cũng được), phần dư ở lại cấp mới, cộng điểm mỗi cấp lên, HP không hồi đầy, không gửi thư quà mốc cấp (như đặt `level`). Cần cùng quyền như `level` (Lệnh (Sửa)). `fame` 0–2.000.000.000 (`Danh vọng từ 0 tới 2000000000`); Sổ danh hiệu ([arena.md](arena.md#danh-hiệu)) sửa theo thứ tự bỏ → cấp → đeo trong một transaction: `removeTitles` bỏ các danh hiệu khỏi sổ, đang đeo thì tháo (không có trong sổ: 400 `Sổ danh hiệu của nhân vật không có danh hiệu N`); `grantTitles` cấp hay đổi hạn (gia hạn, rút ngắn) từng danh hiệu, `title` phải là `title` của một dòng `[[arena.titles]]` hoặc đang có trong sổ của nhân vật (thẻ đã bị bỏ khỏi cấu hình thì danh hiệu đang có vẫn đổi hạn, đeo được; sai thì 400 `Không có danh hiệu N trong thẻ danh hiệu Đấu Trường`), `until` là ms Unix khác 0 (400 `Đặt danh hiệu thì cần hạn (ngày giờ hết hạn)`), đang đeo danh hiệu đó thì hạn đang đeo đổi theo; `title` đặt danh hiệu đang đeo: 0 là tháo (sổ giữ nguyên), khác 0 kèm `titleUntil` là đặt hạn của nó trong sổ rồi đeo (như trước giao thức 14, nhưng danh hiệu đang đeo trước đó ở lại sổ), khác 0 không kèm `titleUntil` là đeo một danh hiệu đã có trong sổ (chưa có: 400 `Đặt danh hiệu thì cần hạn (ngày giờ hết hạn)`); `titleUntil` gửi một mình là đổi hạn của danh hiệu đang đeo (không đeo: 400 `Nhân vật không đeo danh hiệu nào (gửi kèm mã danh hiệu)`). Cùng quyền như `level`. Người chơi offline lúc sửa nên không có gói nào gửi đi: hạn mới, đồng hồ hết hạn có hiệu lực từ lần vào game kế tiếp. Form Sửa của trang nhân vật có mục Đấu Trường: Danh vọng, Danh hiệu đang đeo, và Sổ danh hiệu (mỗi dòng danh hiệu + hết hạn lúc + còn lại theo giờ máy chủ, Thêm danh hiệu, bỏ dòng); form chỉ gửi phần đổi (`admin/src/lib/titleBook.ts`). Online: xem trên | `{before, after, kicked}` (cấp, EXP, vị trí, tiền, nhiệm vụ đã sửa) |
| `POST /players/{id}/items` | `{item, qty, locked (mặc định true), plus, element, quality, kick?}` | món có thật; số lượng 1–999; `plus` 0–16 (vũ khí 0–20), `element` 0, 1 Hỏa, 2 Lôi, 4 Thủy, `quality` 0–3, ba trường này chỉ cho trang bị; 409 khi túi không đủ ô. Xem [Túi đồ](#túi-đồ) | `{slots: [món như trong túi], free, kicked}` (`slots` là các ô đã đổi, `free` là ô trống còn lại) |
| `POST /players/{id}/items/remove` | `{place: "bag" hay "worn", slot, item, qty?, kick?}` | `slot` của túi tính từ 0; 404 khi ô trống; 409 khi mã ở ô khác `item`; `qty` 1–số đang có (không có là cả ô), đồ đang mặc chỉ bỏ cả món | `{removed, left, kicked}` (`removed` là phần đã bỏ, `left` số còn lại trong ô) |
| `POST /players/{id}/items/lock` | `{place: "bag" hay "worn", slot, item, locked, kick?}` | `locked` bắt buộc: true khoá, false mở khoá; 404 khi ô trống; 409 khi mã ở ô khác `item` hay món đã đúng cờ đó; 400 khi mở khoá cải trang đang đếm hạn hay đã hết hạn. Xem [Túi đồ](#túi-đồ) | `{item, kicked}` (`item` là món sau khi đổi) |
| `DELETE /players/{id}/pin-lock` |  | Gỡ mã [Khoá đồ](pin-lock.md#quên-mã), không đẩy người chơi ra; 404 khi chưa đặt mã | `{removed}` |
| `DELETE /players/{id}/trial` |  | Cho leo lại [Thập Nhị Ải](#thập-nhị-ải) trong ngày, không đẩy người chơi ra; 404 khi hôm nay chưa leo | `{cleared}` (số ải lượt vừa bỏ đã qua) |
| `POST /accounts/{username}/lock` | `{untilMs: số hay null (vĩnh viễn), reason}` | `untilMs` sau bây giờ; lý do 1–200 ký tự; 404 khi không có tài khoản. Đang online thì đẩy ra với câu khoá | `{account, kicked}` |
| `POST /accounts/{username}/unlock` | `{}` | 404 khi không có | `{unlocked: true}` |
| `POST /accounts/{username}/password` | `{password?: chuỗi hay null}` | 6–50 ký tự (400); bỏ trống là server tạo; 404 khi không có tài khoản. Đang online thì đẩy ra ([Đặt lại mật khẩu](#đặt-lại-mật-khẩu-người-chơi)) | `{username, password (chỉ khi server tạo), kicked}` |
| `POST /mails` | `{to: [id] hay "all", title, body, xu, kim, items: [{item, qty, locked (mặc định true)}], dedupKey}` | tiêu đề 1–100 ký tự, nội dung ≤ 1000 (`mail::TITLE_MAX`, `BODY_MAX`); ≤ 20 món (`ITEMS_MAX`); món có thật, số lượng 1–min(xếp chồng, 999); mỗi loại tiền ≤ 1.000.000.000; `dedupKey` 1–64 ký tự `A–Z a–z 0–9 - _ : .`; danh sách ≤ 200 người và mọi mã phải có thật; `"all"` là mọi nhân vật (đọc theo trang 100). Trang bị bốc chỉ số được thì mỗi người nhận một mã bốc riêng | `{recipients, sent, duplicate, online, dedupKey}` |
| `POST /announcements` | `{text}` | rỗng thì 400; dài quá 120 ký tự thì game cắt | `{recipients, maxChars}` |
| `POST /market/listings/{id}/remove` | `{}` | 404 `Tin không còn trên Chợ trời`. Tin chuyển trạng thái 4 (quản trị viên gỡ), món về hòm thư người bán (thư `Chợ trời: vật phẩm bị gỡ`, khoá `market-remove:<id>`), người bán online nhận MailNew | `{listing, mailed}` |
| `POST /bosses/{spawn}/start` | `{}` | 404 khi không có boss; 409 `Boss đang mở rồi`. Đặt lúc mở tới bây giờ; việc chạy nền boss (mỗi 100 ms) mở phiên và báo cả server như lúc tới giờ. Phiên kéo dài `openMins`; sau đó lịch thường chạy lại | `{spawn, queued: true}` |
| `POST /world/validate` | `{}` | đọc lại file world.toml server đang chạy và chạy mọi phép kiểm như lúc khởi động; **không** nạp vào server. 409 khi server dùng dữ liệu đi kèm (không có đường dẫn) | `{path, ok, problems: [..]}` |

### Sự kiện

Hệ số của cả server, lưu trong `config_versions` (mục `events`), còn sau khi khởi động lại:

- **Mức gốc** `{xuPercent, expPercent, dropPercent}`: dùng khi không có sự kiện nào trong giờ. Mặc định `xuPercent` là `[ground] xu_percent` của world.toml, hai cái kia 100.
- **Lịch**: tối đa 100 sự kiện `{id, name, startMs, endMs, xuPercent?, expPercent?, dropPercent?}`; tên 1–50 ký tự, kết thúc sau bắt đầu, dài tối đa 31 ngày, cần ít nhất một hệ số. Trống là không đổi mục đó.
- **Đang áp dụng** = lớn nhất của mức gốc và các sự kiện đang trong giờ, từng mục riêng (không cộng dồn: hai sự kiện Xu ×2 và ×3 chồng giờ là ×3).
- Mọi hệ số 1–1000 (%). `xuPercent` nhân mỗi đống Xu của bảng rơi theo cấp; `expPercent` nhân EXP thắng trận sau mọi luật khác, kể cả x2 của Tăng Kinh Nghiệm (`apply_result_with`); `dropPercent` nhân tỉ lệ của mỗi dòng rơi (chặn ở 100%), trừ dòng chỉ có Xu, không đổi số lần bốc ngẫu nhiên (`ground::Rates`).
- Việc chạy nền (`tasks/events.rs`) xem lịch mỗi 30 giây; sự kiện bắt đầu thì báo cả server `Sự kiện <tên>: Xu ×2, EXP ×1,5 tới HH:mm dd/MM/yyyy` (giờ Việt Nam), hết giờ thì `Sự kiện <tên> đã kết thúc`, bị xoá lúc đang chạy thì `Một sự kiện đã kết thúc`. Thêm, sửa, xoá qua API thì báo ngay.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /events` | | | `{base, effective, schedule: [{…, status (active, upcoming, past), summary ("Xu ×2, EXP ×1,5")}], xuDefault, min, max, version, now}`; lịch theo lúc bắt đầu |
| `PUT /events` | `{xuPercent?, expPercent?, dropPercent?, version?}` | trống thì giữ; 400 ngoài 1–1000; 409 `version` cũ | như `GET` |
| `POST /events/schedule` | `{name, startMs, endMs, xuPercent?, expPercent?, dropPercent?, version?}` | 400 với `details.problems` | như `GET` |
| `PUT /events/schedule/{id}` | như trên | 404 khi không có | như `GET` |
| `DELETE /events/schedule/{id}?version=` | | 404 khi không có | như `GET` |

`version` là mã dòng mới nhất của mục `events` trong `config_versions` (0 khi chưa lưu lần nào); không gửi thì không kiểm.

### Mô phỏng trận

`POST /sim/battle`:

```json
{
  "characterId": 12,
  "player": { "level": 30, "element": 1, "alloc": [10, 0, 0, 20],
              "equipment": [{ "item": 301, "plus": 6, "quality": 1, "roll": 0 }],
              "skills": [{ "id": 1, "level": 3 }] },
  "mob": 7, "runs": 1000, "seed": 1, "policy": "greedy_skill"
}
```

- Đúng một trong `characterId` (đọc nhân vật thật) hay `player` (tự nhập); gửi cả hai thì 400. Người chơi luôn bắt đầu đầy HP, nội lực 0 như trận thật.
- `runs` 1–10.000 (mặc định 1000), `seed` (mặc định 1): cùng seed, cùng cấu hình thì cùng kết quả.
- `policy`: `greedy` (nước ăn nhiều viên nhất, được thêm lượt thì cộng 8 điểm, không dùng kỹ năng) hay `greedy_skill` (mặc định: đủ nội lực thì dùng kỹ năng tốn nội lực nhất, không thì như `greedy`). Quái dùng AI thật của game (`Battle::mob_turn`).
- Một trận quá 400 lượt (cả hai bên) thì tính là thua (`timeouts`).
- Chạy bằng `spawn_blocking`, mỗi lúc một mô phỏng (đang chạy thì 429). Quá 10 giây thì dừng và báo phần đã chạy (`runs` < `asked`).

`data`: `{mob, mobLevel, playerLevel, playerHp, playerAttack, policy, seed, runs, asked, wins, losses, timeouts, winRate, avgPlayerTurns, avgPlayerDamage, avgMobDamage, critRate, missRate, mobMissRate, avgHpLeftPercent, castsPerBattle, elapsedMs}`. Sát thương trung bình tính trên mỗi lượt của bên đó; tỉ lệ chí mạng, hụt tính trên các lượt có đánh.

AI này còn đơn giản (không tính trước nước của quái, không giữ nội lực). Thuật toán v3 của app (`app/core/src/runner_v3.rs`) mạnh hơn; khi cần so, thêm policy mới vào `crates/core/src/sim/`.

### Trước khi PK

`POST /sim/pvp` (quyền Theo dõi): tính trước một trận Khiêu chiến giữa hai nhân vật, không chạy trận, không bốc số.

```json
{ "a": { "characterId": 12 }, "b": { "player": { "level": 60, "element": 2, "alloc": [0, 118, 0, 59] } }, "character": { "...": "bản nháp khoá character" } }
```

- Mỗi bên đúng một trong `characterId` (nhân vật thật, gồm đồ, thú, cánh đang mặc) hay `player` (nhân vật giả như Mô phỏng trận); thiếu hay thừa thì 400, nhân vật không có 404.
- `character` (không bắt buộc): bản nháp khoá `character` dùng thay bản đang chạy, không lưu (trang Chỉ số nhân vật thử hệ số trước khi lưu).
- `elements` (không bắt buộc): bản nháp khoá `elements` (cùng trang), không lưu; chỉ lấy số của hệ đã có theo `id`, tên hệ giữ như đang chạy.
- Hai bên vào trận như thật (`sim::fighter`): máu đầy, nội lực và nộ 0. Mọi số tính bằng hàm của trận hai người chơi (`battle::pvp::preview`, `rows_to_fill`): hụt theo `miss_chance`, đòn 3 kiếm theo `pvp_hit3`, rồi cản đòn, chí mạng, hấp thu như `sword_hit` và `Battle::turn`. Chưa tính nộ đầy, kỹ năng, tim hồi máu, hồi sinh.

`data`: `{rules: {mpMax, rageFull, critMultiplier, missScale, defenseK, levelGap, reviveHpPercent}, a, b}`; mỗi bên `{name (trống với nhân vật giả), characterId, level, element, elementName, potentials, maxHp, attack, defense, accuracy, evasion, crit, heart, yin, peach (mỗi viên), heartRow, yinRow, peachRow (một hàng 3 viên, trận làm tròn theo cả nước), mpRows, rageRows (số hàng 3 viên để thanh từ 0 tới đầy, null khi một hàng không thêm gì), absorb, pierce, block, revive, vs: {miss, blocked, crit (0..1), hit3, crit3 (một đòn 3 kiếm trúng, đã trừ hấp thu của bên kia), expected3 (trung bình một lần ăn 3 kiếm), strikes (số lần ăn 3 kiếm để hạ bên kia, null khi không gây được sát thương)}}`; `vs` là bên đó đánh bên kia.

Giao diện: trang người chơi, tab Chỉ số, khung **Trước khi PK** (đối thủ chọn trong ô tìm, để trống là đánh với bản sao của chính mình); trang **Chỉ số nhân vật** (`/battle/character`), khung **Thử trước khi PK** với hai nhân vật giả theo hệ số đang sửa.

## Test

- `crates/admin/src/tests.rs` (router qua `tower::ServiceExt::oneshot`, `MemoryStore`): thiếu đăng nhập, Basic, token rác, ký bằng khoá khác, `alg: none`, sai tên/mã/mốc mật khẩu, hết hạn, sai `iss` đều 401; ký và kiểm JWT (sửa một ký tự là hỏng); đăng nhập trả Bearer và cookie refresh HttpOnly, SameSite=Strict, Path `/auth`, 7 ngày, `Secure` sau HTTPS; ghi bằng Bearer không cần `X-Admin`; làm mới đổi cookie, token cũ trong 30 giây không ra cookie, quá 30 giây thì huỷ cả lần đăng nhập (đồng hồ giả); access token hết sau 15 phút, refresh token sau 7 ngày; đăng xuất huỷ cả lần đăng nhập; mỗi tài khoản 10 lần đăng nhập, bỏ lần cũ nhất; sai 5 lần với cùng tên từ cùng IP thì tên đó 429 từ IP đó, tên khác và IP khác không, 30 lần từ mọi IP thì tên đó 429 ở mọi IP, lần sai ghi lệch thứ tự giờ không làm hỏng giây chờ, 30 lần sai gửi cùng lúc từ một IP chỉ 5 lần được kiểm (quản trị viên thật từ IP khác vẫn vào), tên quá 32 ký tự bị từ chối mà không đếm; mỗi IP một thùng request, IP lấy từ `X-Forwarded-For` chỉ khi kết nối tới từ máy này hay mạng riêng (header một địa chỉ của Caddy qua nginx: đúng IP người gọi; nginx nối thêm thì ai cũng thành IP cổng Docker); lịch sử `admin.login` có IP; tài khoản quản trị (tạo, trùng 409, sai dạng 400, khoá làm hết dùng cả access lẫn refresh token, không tự khoá, mở lại, đặt lại mật khẩu huỷ lần đăng nhập và token cũ, không đặt lại cho mình, đổi mật khẩu của mình huỷ lần đăng nhập khác, trả token mới, token cũ hết dùng, lịch sử đúng tên và không có mật khẩu hay token), tài khoản đầu tiên chỉ tạo khi bảng trống, băm có muối; giao diện `/`, `/players/1` trả `index.html`, `/api/v1/admin/khong-co` 404 JSON; envelope (traceId UUID v4, header `X-Trace-Id`, lỗi 401 và 405 cũng bọc); Swagger UI và `doc.json` (tắt được); file OpenAPI có đủ 97 thao tác, mỗi thao tác có 200, 500, 401 (trừ đăng xuất), chỉ đăng nhập, làm mới, đăng xuất không cần access token và khớp `docs/admin-openapi.json`; cấu hình (tài khoản đầu tiên thiếu một biến, mật khẩu ngắn, tên sai dạng, không in mật khẩu; `GAME_ADMIN_JWT_SECRET` ngắn hơn 32 ký tự, không in khoá), địa chỉ ngoài loopback; tìm, đọc, gửi thư (cùng khoá không gửi hai lần), sửa, khoá, lịch sử; báo cáo người chơi (mới nhất trước, báo lại tăng số lần); đặt lại mật khẩu người chơi (server tạo 10 ký tự đúng bảng chữ, mỗi lần khác, tự nhập không trả lại, sai độ dài 400 không đổi, không có 404, lịch sử không có mật khẩu); số liệu vận hành (ngày vào game, đăng ký, đỉnh online cả mẫu ngoài 48 giờ, giờ max/avg, giữ chân D1/D7/D30 và `null` khi chưa tới, `days` kẹp 1–90); vật phẩm, Chợ trời, boss, sự kiện, kiểm world.toml, mô phỏng, trước khi PK (nhân vật thật và giả, bản nháp `character`, thiếu bên 400, không có 404); cấu hình (thử trước không lưu, lỗi có `details.problems`, `version` cũ 409, về mặc định, lịch sử, quay lại bản cũ, bản lưu lỗi thì khởi động bằng mặc định), xem trước đồ rơi (boss `drop_one` có dòng "không rơi gì" và % không khóa qua bản nháp, lưu, danh sách quái; tiền không khóa và `none` ở quái thường bị từ chối), cảnh báo giá cửa hàng; sự kiện (mức gốc lưu được, lịch trong giờ lấy số lớn nhất, giờ sai 400, khởi động lại vẫn còn); lịch sử trận và đồ (trang, lọc nguồn, nguồn sai 400, nhân vật không có 404), thống kê rơi (3.000 trận bốc bằng `roll_with` khớp kỳ vọng trong 4 sai số chuẩn, quái không bao giờ ra gì thì lệch, trận thua và trận cũ không tính, lọc quái, `days` sai 400), lịch sử đập, mở (theo người chơi và cả server, lọc loại, kết quả, tên, món, cấp + sau, khoảng giờ; thống kê: 20% đã dùng ra đúng 20% thì `ok`, 50% mà luôn hỏng thì lệch, dòng cũ hơn N ngày không tính, mở không có tỉ lệ), lịch sử đăng nhập (phiên có nhân vật, giờ vào, thời lượng, lý do và câu đẩy ra; lọc kết quả, IP, tiền tố tên; cùng IP bỏ dòng tên rỗng, IP có tài khoản khác trước), nhật ký (tên nhiệm vụ, lọc loại), nhãn, mọi tham số sai 400, biểu đồ theo cấp, Xuất TOML; lọc và sắp xếp người chơi, tin Chợ trời, lịch sử thao tác (khoảng sai 400, không phân biệt hoa thường); boss bản đồ (thử trước, khu ≥ 100, `count` lớn hơn số khu, trường lạ, spawn không có 404, lưu có hiệu lực ngay, `version` cũ 409, `hp: null`, Ra ngay khi đủ con 409 và sau khi hạ một con thì ra luôn, tắt thì biến mất, lịch sử, về mặc định).
- `crates/server/src/accounts/tests.rs`: đăng nhập tài khoản khoá, câu báo, hết hạn thì vào được.
- `crates/core/src/tuning/tests.rs`: áp bản sửa, khác biệt theo mã (boss bản đồ theo `spawn`), cảnh báo giá chỉ cho dòng đã sửa, boss bản đồ sai bị từ chối. `crates/core/src/boss/map/tests.rs`: `respawn_now` cho con đã chết ra ở lần đồng bộ sau. `crates/core/src/ground/tests.rs`: `dropPercent` không đổi số lần bốc, kỳ vọng khớp bảng. `crates/server/src/events/tests.rs`: lấy số lớn nhất, báo bắt đầu và kết thúc, luật lịch.
- `crates/admin/src/tests/roles.rs` (router, `MemoryStore`): mọi đường dẫn của router có dòng ở `perms::ROUTES`, không dòng thừa, trùng; mục cấu hình theo nhóm của khoá (`gift_codes` cần thêm Tặng đồ/tiền, khoá lạ cần Xem Cấu hình game, khoá viết `%XX` vẫn ra đúng nhóm), HEAD theo GET, thư có quà bị từ chối vẫn vào lịch sử thao tác; `/auth/me` trả loại và quyền, danh sách hai loại, quyền riêng tích được chỉ có `gift`; tài khoản mới là Admin thường Xem mọi nhóm, loại lạ 400; Admin thường mới tạo xem được mọi nhóm mà 403 khi sửa (`details.need`, câu), Admin tích kiểu Vận hành gửi thông báo, thư không quà, khoá được mà thư có Xu, sửa tiền, thêm đồ cần Tặng đồ/tiền, Admin tích kiểu Cân bằng game sửa sự kiện mà không đẩy ra, không tạo lô mã; sai method vẫn 405 kèm `Allow`; đổi quyền có hiệu lực ngay với cùng access token, tích `accounts` bị bỏ, không gửi `perms` là Xem mọi nhóm, lên Super admin có mọi quyền, mã lạ 400, lịch sử trước → sau; không hạ được Super admin cuối cùng, có Super admin khác thì được; tài khoản đầu tiên là Super admin; tìm người chơi, món không dấu, `slot` của `/items/all`. `crates/core/src/admin/perms.rs`: mã đọc lại được, mặc định của hai loại, Super admin mọi quyền, Admin thường đúng quyền tích (Sửa kéo theo Xem, không bao giờ `accounts`), mọi khoá cấu hình có nhóm. `crates/core/src/common/text.rs`: `fold` (đ/Đ, chữ hoa, NFD), bảng khớp migration 0050.
- `crates/admin/src/tests/stats.rs` (router, `MemoryStore`): Dòng tiền (được, mất theo nguồn, ngày giờ Việt Nam, Xu trận, lãi, lỗ, tiền lạ và tham số ngoài khoảng 400), Giá Chợ trời (giá mỗi cái, trung vị, lần bán lệch, cặp lặp lại, ngưỡng, nhóm ít lần bán không so, món không có 400), Thông báo hẹn giờ (tạo, luật, task gửi đúng một lần, dựng lại server không gửi lại mốc cũ mà gửi mốc sau, thư một lần, tắt, Gửi ngay, sửa, xoá, lịch sử thao tác). `crates/core/src/announce/tests.rs`: mốc một lần, mỗi N phút, hằng ngày giờ Việt Nam, trễ quá 10 phút bỏ, luật lưu.
- `tests/announce_tcp.rs` (cổng game và cổng admin thật, bộ nhớ và PostgreSQL khi có `TEST_DATABASE_URL`): thông báo tới giờ tới người đang online qua Chat kênh 2 và thư tới hòm thư (MailNew); dựng lại server cùng database thì không gửi lại, người vào sau cũng không nhận; lịch sử có `announcement.fire`, `announcement.mail`; Dòng tiền và Giá Chợ trời chạy SQL thật (đồng hồ giả năm 2039 để không lẫn dữ liệu thật).
- `crates/core/src/sim/tests.rs`: cùng seed cùng kết quả, cấp cao thắng nhiều hơn, nước chọn hợp lệ, dừng sớm.
- `tests/admin_http.rs` (cổng game và cổng admin thật, HTTP/1.1 viết tay, cả PostgreSQL khi có `TEST_DATABASE_URL`): thư tới người online nhận MailNew ngay; lọc người chơi (cấp, bản đồ, online, sắp xếp), lịch sử thao tác (lệnh, đối tượng, kết quả, thời gian), Chợ trời (mọi tham số) chạy SQL thật; sửa khi online 409; lệnh không qua kiểm (toạ độ ngoài bản đồ, túi đầy, ô trống) có `kick` thì lỗi mà người chơi vẫn online; với `kick` thì client nhận Kicked và database có giá trị mới; khoá thì bị đẩy ra, đăng nhập lại bị từ chối với câu khoá, mở khoá thì vào được; khoá lúc đã đăng nhập mà chưa vào game thì EnterGame bị từ chối; tìm, nhiệm vụ kẹt, Chợ trời; lịch sử có đủ các dòng.
- `tests/metrics_tcp.rs`: đăng ký và đăng nhập qua cổng game ghi ngày (một người một lần mỗi ngày); chơi qua nửa đêm tính cho ngày mới; đặt lại mật khẩu chặn EnterGame của phiên đăng nhập trước đó; ngày vào game, đăng ký, giữ chân D1/D7/D30, mẫu online (ghi đè cùng mốc, xoá mẫu cũ hơn 90 ngày) cùng một luồng trên `MemoryStore` và PostgreSQL (`TEST_DATABASE_URL`, ngày và mốc riêng mỗi lần chạy); `set_password` trên PostgreSQL.
- `tests/admin_jwt_http.rs` (cổng admin thật, HTTP/1.1 viết tay, bộ nhớ và PostgreSQL khi có `TEST_DATABASE_URL`): đăng nhập trả Bearer và cookie refresh, ghi bằng Bearer, Basic 401; làm mới đổi cookie, token cũ trong 30 giây chỉ ra access token; token đã đổi từ lâu bị dùng lại thì xoá cả lần đăng nhập (SQL thật); đăng xuất; tài khoản thứ 11 lần đăng nhập bỏ lần cũ nhất, đếm lần đăng nhập còn sống; khoá tài khoản thì access và refresh token hết dùng, mở khoá lại access token cũ vẫn hết dùng (`ep`); `bearer`/`BEARER` như `Bearer`; lỗi ngoài handler (`/api/v1/admin/`, `/players/` 404 JSON khi có giao diện, 405 và 413 câu tiếng Việt), trường lạ trong thân 400, mô phỏng gửi cả `characterId` lẫn `player` 400, `/items?ids=40,41,42` ra tên tiền; xoá tài khoản thì xoá refresh token.
- `tests/admin_config_http.rs` (cổng game và cổng admin thật, cả PostgreSQL): admin thêm dòng rơi thì trận sau rơi theo bảng mới, dựng lại server vẫn còn; đổi giá lúc người chơi đang mở cửa hàng thì lần mua đó bị từ chối kèm cửa hàng mới, mua lại theo giá mới; EXP ×2 ở mức gốc thì người chơi mới thắng cùng quái nhận gấp đôi EXP và Xu rơi; thắng một trận rồi nhặt Xu thì có dòng trận (món rơi, `rolled`, % sự kiện) và dòng đồ nguồn `pickup` với số dư đúng, admin sửa tiền thì có dòng `admin`, thống kê rơi có trận đó. Admin tắt Thủ Lĩnh Sơn Tặc qua `PATCH /map-bosses/34` thì người đứng trong khu nhận ngay gói Mobs báo boss không còn (trạng thái 2), dựng lại server vẫn tắt, về mặc định thì boss ra lại. Cuối mỗi test đưa cấu hình về mặc định (database dùng chung).
- `crates/core/src/history/tests.rs`: không đổi thì không có dòng; tiền và chồng món; mặc đồ không ra dòng; nâng cấp ra một dòng mất, một dòng được; kết quả tụt cấp chỉ khi thất bại làm giảm cấp +, mã loại đọc lại được; nhật ký: lên cấp kèm EXP (thao tác của trận thì không có EXP), nhận / xong / mất nhiệm vụ, cộng và tẩy điểm tiềm năng, học, nâng, tẩy kỹ năng, nhiệm vụ ngày xong hay huỷ theo kết quả của hàm luật. Dòng đập, mở của từng hàm luật: `smith/tests.rs` (Nâng cấp hỏng, thành công, Cẩn thận, Bùa giữ cấp là `fail` kèm Bùa trong nguyên liệu, không Bùa là `downgrade`; Luyện đá hỏng chỉ ghi các viên mất; Ghép Nhẫn), `craft/tests.rs` (món ra, phí đúng loại tiền, nguyên liệu; Cánh Tiên hỏng chỉ nửa đá), `lucky/tests.rs` (Lật x10 một dòng, 10 vé, quà gộp), `open/tests.rs`.
- `crates/core/src/alerts/tests.rs`: mã đọc lại được, cấu hình sai, Lãi tiền và Chuyển tiền (bỏ `admin`, lên mức), EXP mỗi giờ (phân vị không tính chính người đó, thiếu mẫu thì im, mọi người bằng nhau thì im), xác suất đuôi đúng với tính tay và xấp xỉ chuẩn, May mắn (20% mà 25/30 lần được thì báo, 6/30 thì im), Cùng IP (mỗi bên một cảnh báo, mức Cao), cảnh báo nào được cập nhật. `crates/core/src/admin/restore/tests.rs`: dòng mất món, tiền, dòng nhận đồ, tụt cấp ra món cấp cũ và nguyên liệu, thất bại chỉ nguyên liệu, việc thành công từ chối, hoàn tiền khi chọn, chia chồng, quá 20 món, dòng cũ thiếu hệ và khoá.
- `crates/admin/src/tests/restore_alerts.rs` (router, `MemoryStore`): Hoàn đồ (thử trước không gửi, không ghi lịch sử; thiếu lý do, dòng nhận đồ, dòng người khác 404, `source` lạ; thư đúng món: mã, cấp +, phẩm chất, hệ, mã bốc, khoá, độ bền; lần hai 409 kể cả thử trước; `restored` ở lịch sử đồ và đập, mở; hoàn tiền; tụt cấp có `stillHeld`, hoàn tiền đã trả; lịch sử thao tác). Cảnh báo (mỗi luật bắt đúng một người trong dữ liệu dựng sẵn, người thường và tiền `admin` im; lọc, lọc nhiều loại, mã lạ 400 kể cả lẫn trong danh sách; `ruleCounts` không theo lọc loại; quét lại chỉ cập nhật, `hits` tăng; đổi trạng thái, ghi chú, lịch sử `alert.update`; Đã xem tất cả theo loại, lần hai 0, mã lạ 400, lịch sử `alerts.seen`; Đã xem mà mức tăng về Mới; Bỏ qua thì quét lại giữ Bỏ qua, không thêm dòng).
- `crates/admin/src/tests.rs` `mob_ai_smartness_dials_and_saves`: độ khôn các bậc mặc định (bậc 1–9 khoảng 20%, tăng dần), 400 khi rỗng hay `smart` ngoài 0–100, tìm bộ cho 10%, lưu `mob_ai` thì quái theo bậc mới.
- `crates/core/src/tuning/tests_groups.rs`: `elements` (sửa số, tên theo world.toml và `locked` báo, cảnh báo `start`, hệ lạ, thiếu, trùng, trường lạ, từng giới hạn, Xuất TOML đọc lại, về mặc định); `item_groups` (thêm, sửa, bỏ, rương bốc theo danh sách mới, bỏ nhóm Luyện Ngục đang dùng báo lỗi, món lạ, rỗng, quá 100 món, tên rỗng, mã sai dạng, trùng, Xuất TOML); về mặc định kiểm như bản sửa (bảng rơi trỏ tới nhóm mới thì `item_groups` không về mặc định được, `drop_bands` về trước thì được).
- `crates/admin/src/tests/elements_groups.rs` (router, `MemoryStore`): khoá `elements` (tên 400, thử trước có cảnh báo `start` không lưu, lưu có hiệu lực ngay, ngoài khoảng 400); khoá `item_groups` (bỏ nhóm đang dùng: câu `ItemGroupInUse` cả khi thử trước, thêm nhóm thì `GET /items/groups` có ngay, bảng rơi trỏ tới nhóm mới thì về mặc định 400, món lạ, rỗng); `pvp_preview_reads_both_sides_and_a_draft_of_the_character_rules` thêm bản nháp `elements`.
- `crates/core/src/tuning/tests_pets.rs`: `pets` (mặc định đúng sáu thú và dòng của world.toml; sửa số, thêm, bỏ dòng, chỉ số tính theo số mới; thú vắng mặt về world.toml; cảnh báo thú khác mặc định; về mặc định; món không phải thú, trùng mã, 0 hay 5 dòng, chỉ số trùng, % quá 100, số 0, số quá 1.000.000, trường lạ, chỉ số lạ; Xuất TOML là dòng `equip` đọc lại được). `crates/admin/src/tests/pets.rs` (router, `MemoryStore`): nhãn, sáu thú, thử trước có cảnh báo không lưu, lưu có hiệu lực ngay, % quá 100 thì 400 `config_invalid`.
- `crates/admin/src/tests/gold_bar.rs` (router, `MemoryStore`): khoá `gold_bar` (mặc định, 4 lỗi luật cùng lúc, kỳ lạ và trường lạ 400, áp dụng có hiệu lực ngay, về mặc định); quyền (Admin thường xem được, sửa cần `rewards.edit`, tài khoản không có Phần thưởng 403 `rewards.view`); lịch sử đổi thưởng (mới trước, lần đầu rồi lần sau, lọc nhân vật, tiền tố tên, tiền tố tài khoản, khoảng giờ, trang, `limit` chặn 200, tham số sai 400), `character.goldBar`.
- `tests/restore_alerts_tcp.rs` (cổng game và cổng admin thật, bộ nhớ và PostgreSQL khi có `TEST_DATABASE_URL`): người chơi Nâng cấp Nhẫn Thái Cực +7 không Bùa, tụt về +4; quản trị viên xem trước (`stillHeld`), hoàn, lần hai 409; người chơi đang online nhận MailNew, thư có Nhẫn +7 và viên đá, nhận xong túi có cả +4 và +7 cùng mã bốc. Trên PostgreSQL: 45 nhân vật, chừng 4.700 dòng lịch sử, mỗi luật bắt đúng người, quét hai lần chỉ cập nhật, Bỏ qua giữ nguyên; in thời gian quét.
- `tests/action_log_http.rs` (cổng game và cổng admin thật, bộ nhớ và PostgreSQL khi có `TEST_DATABASE_URL`): Nâng cấp hỏng rồi Cẩn thận thành công (số bốc từ hạt giống cố định khớp `roll`), đập trứng (quà, phí), đọc lại bằng `/players/{id}/actions`, `/actions`, `/stats/actions`; đăng ký rồi thoát (`register`, nhân vật, giờ vào, `quit`), sai mật khẩu (`wrong`), đăng nhập lại, quản trị viên sửa cấp và đẩy ra (`kicked` kèm câu), cùng IP; nhật ký có dòng `level` 60 → 61 nguồn `admin`. `crates/server/src/history.rs`: hàng đợi đầy thì đếm dòng bỏ; mọi mã gói có nguồn trong danh sách.
