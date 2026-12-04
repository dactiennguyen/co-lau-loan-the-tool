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
| `GAME_LOG_DAYS` | số ngày giữ [lịch sử trận và đồ](#lịch-sử-trận-và-đồ), mặc định 60 (số sai hay 0 thì 60). |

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
  - `POST /api/v1/admin/auth/login {"username", "password"}` đúng thì trả **access token** trong thân (`{accessToken, tokenType: "Bearer", expiresIn: 900, expiresAt, username}`) và **refresh token** trong `Set-Cookie: cllt_refresh=<token>; HttpOnly; SameSite=Strict; Path=/api/v1/admin/auth; Max-Age=604800` (thêm `Secure` khi request đến qua HTTPS: Caddy đặt `X-Forwarded-Proto: https`, nginx của image ahlt-admin chuyển tiếp). Trình duyệt không giữ mật khẩu.
  - **Access token**: JWT HS256 (`{"alg":"HS256","typ":"JWT"}`; header khác, `alg: none`, sai chữ ký hay sai `iss` đều bị từ chối), sống **15 phút**. Nội dung `{iss: "cllt-admin", sub: <mã tài khoản>, name, sid: <lần đăng nhập>, pwd: <password_changed_at>, ep: <token_epoch>, iat, exp}` (giây Unix, `pwd` ms). Mọi đường dẫn có dữ liệu đòi `Authorization: Bearer <accessToken>` (tên cách xác thực không phân biệt hoa thường: `bearer`, `BEARER` cũng được). Mỗi request server kiểm chữ ký, hạn, rồi đọc tài khoản: không còn, bị khoá, khác mã, đã đổi mật khẩu sau lúc cấp (`pwd` khác) hay đã bị khoá sau lúc cấp (`ep` khác `admin_accounts.token_epoch`, migration 0040: mỗi lần khoá tăng 1; token cũ không có `ep` đọc là 0) thì 401 `Phiên đăng nhập đã hết hạn`. Nhờ vậy khoá tài khoản, đặt lại hay đổi mật khẩu có hiệu lực ngay với cả access token đang dùng, và mở khoá lại **không** làm access token cấp trước lúc khoá sống lại (phải đăng nhập lại).
  - **Refresh token**: 32 byte ngẫu nhiên (hex), sống **7 ngày** kể từ lần làm mới gần nhất, chỉ nằm trong cookie (JS của trang không đọc được); database chỉ giữ SHA-256 (migration 0036 `admin_refresh_tokens: id, account_id, family, token_hash, created_at, expires_at, used_at`, xoá tài khoản thì xoá theo). `POST /auth/refresh` (không cần access token) đổi cookie lấy access token mới **và** refresh token mới (cookie mới); token cũ đánh dấu đã dùng. Các token nối tiếp của một lần đăng nhập cùng `family` (= `sid`).
  - **Dùng lại token đã đổi**: trong 30 giây (hai tab làm mới cùng lúc) chỉ trả access token, không đổi cookie (trình duyệt đã có cookie mới). Quá 30 giây thì coi là bị lộ: xoá cả lần đăng nhập (mọi token cùng `family`), 401, lịch sử ghi `admin.refresh.reuse`.
  - Không có cookie, token lạ, hết hạn, đã huỷ, tài khoản bị khoá: 401 `Phiên đăng nhập đã hết, đăng nhập lại` và xoá cookie (`Max-Age=0`).
  - `Authorization: Basic …` (không phân biệt hoa thường) bị từ chối 401 `Đăng nhập bằng Basic đã bỏ: …`. Script gọi `POST /auth/login` lấy `accessToken` (hết hạn thì đăng nhập lại hay gọi `/auth/refresh` với cookie).
- `POST /auth/logout` (không cần access token) xoá lần đăng nhập của refresh token trong cookie và xoá cookie. Access token đang có còn dùng được tới hết hạn (tối đa 15 phút); trang quản trị bỏ nó ngay. `GET /auth/me` trả `{actor, username, expiresAt}` (hết hạn access token) hay 401.
- Mỗi tài khoản giữ tối đa 10 lần đăng nhập (`SESSIONS_PER_ACCOUNT`); đăng nhập thêm thì bỏ lần cũ nhất. Token hết hạn bị xoá mỗi lần tạo token mới.
- Trang quản trị (`admin/src/api/http.ts`) giữ access token trong bộ nhớ của tab (không localStorage), gắn vào mọi request; còn dưới 30 giây hay chưa có (vừa tải lại trang) thì gọi `/auth/refresh` trước; gặp 401 thì làm mới một lần rồi gửi lại; làm mới không được thì về trang đăng nhập. Nhiều request cùng lúc chỉ làm mới một lần.
- Mật khẩu băm PBKDF2-SHA256, muối 16 byte, 210.000 vòng (chuỗi `pbkdf2_sha256$<vòng>$<muối>$<băm>` giữ số vòng nên đổi số vòng sau này không làm hỏng mật khẩu cũ), băm trong `spawn_blocking` dùng chung semaphore với đăng nhập game, so trong thời gian hằng (`subtle`). Không có tài khoản thì vẫn băm một chuỗi giả cùng số vòng, để thời gian trả lời không lộ tên nào có thật.
- Sai tên hay sai mật khẩu đều 401 `Sai tên đăng nhập hoặc mật khẩu`; tài khoản bị khoá (mật khẩu đúng) 401 `Tài khoản quản trị đã bị khoá`. Sai 5 lần trong 60 giây **với cùng một tên** (đăng nhập hay mật khẩu cũ khi đổi mật khẩu) thì tên đó bị chặn tới khi lần sai đầu tiên qua 60 giây (429); tên khác không bị ảnh hưởng. Cộng giới hạn tần suất chung ở dưới.
- **Chống CSRF**: request có dữ liệu đi bằng header `Authorization: Bearer` (trang khác không gửi kèm được), không còn header `X-Admin`. Cookie refresh token `SameSite=Strict` và chỉ gửi tới `/auth`; trang khác có làm trình duyệt gọi `/auth/refresh` cũng không đọc được token trả về (không bật CORS).
- Không bao giờ ghi access token, refresh token, mật khẩu, băm mật khẩu vào log, lịch sử thao tác hay JSON trả về. Tài khoản chỉ trả tên đăng nhập, họ tên, ngày sinh, email **che** (giữ 2 ký tự đầu và đuôi: `ng*********@gmail.com`; tài khoản cũ còn số điện thoại thì giữ 3 số cuối), cờ khoá.
- Giới hạn: thân request tối đa 64 KB (quá thì 413 `Thân request quá lớn (tối đa 64 KB)`); cả API khoảng 20 request/giây, dồn tối đa 40 (thùng token chung; phần tĩnh không tính). Quá thì 429.
- Không bật CORS. Khi phát triển, Vite chuyển `/api/v1/admin` và `/swagger` sang game-server; khi chạy thật cùng gốc.
- Mọi phản hồi của cổng admin có `Content-Security-Policy: default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'`, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`. `Cache-Control: no-cache` cho mọi thứ trừ `/assets/*` (Vite gắn hash vào tên file): `public, max-age=31536000, immutable`.

## Tài khoản quản trị

Thay token chung từ 01/12 (`crates/admin/src/accounts.rs`, migration 0027 `admin_accounts`: `id, username, password_hash, locked, created_at, last_login_at, password_changed_at`). **Không chia vai trò**: đăng nhập được là làm được mọi thứ, kể cả màn Tài khoản quản trị.

- Tên: 3–32 ký tự `a-z 0-9 _ . -`, gửi chữ hoa thì đổi thành chữ thường. Mật khẩu: 12–128 ký tự.
- **Tài khoản đầu tiên** từ `GAME_ADMIN_USER` / `GAME_ADMIN_PASSWORD` khi bảng còn trống (xem [Bật](#bật)); lịch sử ghi `admin.bootstrap`, `actor` là `system`. Quên hết mật khẩu: người có quyền vào database xoá các dòng của bảng (`DELETE FROM admin_accounts`) rồi khởi động lại với hai biến này.
- Không xoá tài khoản (giữ tên trong lịch sử thao tác), chỉ khoá. Khoá thì mọi lần đăng nhập (refresh token) của tài khoản đó bị huỷ ngay và access token đang dùng bị từ chối từ request sau, kể cả sau khi mở khoá lại (`token_epoch` tăng mỗi lần khoá). Không khoá được chính mình, nên luôn còn ít nhất một tài khoản đang mở (lệnh khoá chạy lần lượt; vẫn kiểm thêm "còn tài khoản mở khác" cho chắc).
- Đặt lại mật khẩu cho **người khác** (mật khẩu của mình đổi ở `POST /auth/password`, cần mật khẩu cũ): mọi lần đăng nhập của người đó bị huỷ, access token cũ hết dùng (`pwd` khác).
- JSON trả về không bao giờ có mật khẩu hay chuỗi băm; lịch sử thao tác bỏ trường mật khẩu khỏi `request`.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /admin-accounts` | | | `[{id, username, locked, createdAt, lastLoginAt, passwordChangedAt, sessions, me}]` (`sessions` là số lần đăng nhập còn sống: có refresh token chưa dùng, chưa hết hạn; `me` là tài khoản của người gọi) |
| `POST /admin-accounts` | `{username, password}` | 400 tên hay mật khẩu sai dạng; 409 tên đã có | một dòng như trên |
| `PATCH /admin-accounts/{id}` | `{locked}` | 400 `Không khoá được chính mình`; 404; 409 khi là tài khoản đang mở cuối cùng | một dòng như trên |
| `POST /admin-accounts/{id}/password` | `{password}` | 400 khi là tài khoản của mình hay mật khẩu sai dạng; 404 | `{id, closedSessions}` |

## Phát giao diện

- `/api/v1/admin` và mọi đường dẫn dưới `/api/v1/admin/` là API. Đường dẫn API không có (kể cả `/api/v1/admin/` có dấu `/` cuối, `/players/`) thì 404 JSON `Không có đường dẫn API này` có envelope, **không** rơi xuống giao diện (`lib.rs`: `api_only` trả 404 cho response dưới tiền tố API mà router API không trả).
- `/swagger/` là Swagger UI, `/swagger/doc.json` là tài liệu OpenAPI 3.1 (như `/swagger/index.html`, `doc.json` của ola). Không cần đăng nhập để xem; muốn bấm "Try it out" thì gọi `POST /auth/login` trong Swagger, chép `accessToken`, bấm **Authorize** (`bearerAuth`) và dán vào. Giao diện Swagger được đóng gói sẵn trong file chạy (`utoipa-swagger-ui`, feature `vendored`), không tải từ mạng, chạy được dưới CSP ở trên.
- Mọi đường dẫn còn lại: file trong `GAME_ADMIN_UI`. Không có file thì trả `index.html` (mã 200), để tải lại ở đường dẫn con của giao diện (`/players/12`, `/audit-logs`) vẫn ra trang.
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

- Tên trường trong JSON (cả request và response) là **camelCase**: `xuKhoa`, `dedupKey`, `untilMs`, `mapName`… Thời điểm trong `data` vẫn là ms Unix (số), như mọi nơi khác của game. Riêng `value` của cấu hình, bản nháp đồ rơi và phần quà của lô mã giữ dạng snake_case của world.toml.
- Thân request có **trường lạ** thì 400 `Thân request sai: unknown field …` (mọi lệnh ghi có `deny_unknown_fields`), không âm thầm bỏ qua: gõ `xu_khoa` thay `xuKhoa` trong thư sẽ bị từ chối thay vì gửi thư thiếu tiền.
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
| `not_found` | 404 | không có nhân vật, tài khoản, tin Chợ trời, boss, lô, sự kiện, phiên bản cấu hình, ô túi trống |
| `route_not_found` | 404 | không có đường dẫn API (`Không có đường dẫn API này`), server chưa bật trang quản trị |
| `method_not_allowed` | 405 | sai method: `Đường dẫn này không nhận method đó` (header `Allow` có các method đúng) |
| `conflict` | 409 | trạng thái không cho làm: boss đang mở, tắt, đủ con; tài khoản quản trị cuối cùng; tên đã có; túi không đủ ô; ô đã đổi từ lúc xem; server không chạy từ file world.toml |
| `player_online` | 409 | sửa thẳng nhân vật đang online mà không gửi `kick` |
| `player_offline` | 409 | đẩy ra người không online |
| `kick_pending` | 409 | đã đẩy ra nhưng kết nối chưa rời game kịp: thử lại |
| `player_busy` | 409 | nhân vật đang thoát ở nơi khác: thử lại |
| `stale_version` | 409 | `version` cũ khi sửa cấu hình, sự kiện (`Có người vừa sửa … ; tải lại rồi sửa`), boss bản đồ vừa bị bỏ khỏi bảng |
| `payload_too_large` | 413 | thân request quá 64 KB: `Thân request quá lớn (tối đa 64 KB)` |
| `unsupported_media_type` | 415 | thân request không phải JSON |
| `too_many_requests` | 429 | quá tần suất request của cả cổng |
| `login_throttled` | 429 | sai mật khẩu quá nhiều lần với cùng tên |
| `sim_busy` | 429 | đang có mô phỏng khác |
| `server_error` | 500 | lỗi database hay lỗi trong server (`Lỗi máy chủ, thử lại sau`; chi tiết chỉ ghi log) |

## Sửa người đang online

Kết nối giữ vị trí và HP chưa lưu (`Conn.pos`, `leave_game`), và client không biết khi database đổi sau lưng nó. Quy tắc:

- **Thư** (tặng đồ, tiền): luôn được, kể cả khi online. Gửi bằng `send_mail` với khoá chống trùng `admin:<dedupKey>` (mỗi nhân vật một khoá, nên gửi lại cùng `dedupKey` không thành hai thư), rồi đẩy MailNew, MailUnread cho người online (`handlers::mail::push`, như thư Chợ trời, quà boss). Đây là cách mặc định để tặng đồ.
- **Sửa thẳng** nhân vật (cấp, vị trí, tiền, tiến độ nhiệm vụ, [thêm, xoá đồ](#túi-đồ)): chỉ khi **offline**. Online thì 409 `Người chơi đang online`, trừ khi request có `"kick": true`. Khi đó server **kiểm trước** cả lệnh trên bản đã lưu của nhân vật (toạ độ trong bản đồ, túi đủ ô, ô còn đúng món…): không qua thì trả lỗi (400, 404, 409) mà không đẩy ai ra. Qua thì server đẩy người đó ra (Kicked `Bị quản trị viên đẩy ra khỏi game`), chờ kết nối rời game xong (`leave_game` đã lưu, tối đa 15 giây), rồi giữ chỗ của nhân vật trong `presence` (`claim`) suốt lúc chạy `update_player`. Người chơi vào game đúng lúc đó phải chờ sửa xong. Còn một khe nhỏ: người chơi đổi túi đúng lúc bị đẩy ra (nhặt đồ, xếp túi giữa lúc kiểm và lúc kết nối rời game) thì lần chạy thật vẫn có thể lỗi sau khi đã đẩy ra; khi đó nhân vật giữ nguyên.
- **Đẩy ra** và **khoá**: khoá thì cũng đẩy ra nếu đang online, với câu báo khoá.

## Túi đồ

Thêm đồ thẳng vào túi và xoá đồ trong túi hay đang mặc (`crates/admin/src/bag.rs`). Đây là sửa thẳng nên theo luật [sửa người đang online](#sửa-người-đang-online) (online thì cần `kick`). Muốn tặng mà không đẩy người chơi ra thì vẫn dùng thư.

- **Thêm** cả hay không gì (`items::give`): dồn vào chồng cùng loại, cùng cờ khoá, cường hoá, hệ, phẩm chất trước, rồi ô trống nhỏ nhất; nhiều hơn một chồng thì sang ô khác. Túi không đủ ô thì 409 `Túi không đủ ô trống (còn N ô)` và không thêm gì. Độ bền đầy. Trang bị bốc chỉ số được thì mỗi cái một mã bốc riêng (như đồ rơi), phẩm chất theo request. Cường hoá, hệ, phẩm chất chỉ cho trang bị; không kiểm giới tính hay cấp của nhân vật (mặc được hay không là việc của game).
- **Xoá** theo ô: request kèm mã vật phẩm đang thấy ở ô đó, khác thì 409 (túi đã đổi từ lúc xem). Ô túi bớt được một phần; đồ đang mặc bỏ cả món, rồi HP giữ trong HP tối đa mới (`stats::clamp`).
- Mỗi lệnh ghi lịch sử thao tác (`player.items.add`, `player.items.remove`) và lịch sử đồ nguồn `admin` (dòng + khi thêm, - khi xoá).

## Khoá tài khoản

Cột `accounts.locked_until` (ms Unix; `NULL` là không khoá; `i64::MAX` là vĩnh viễn) và `lock_reason`. `Account` có `locked_until: Option<u64>` (`u64::MAX` là vĩnh viễn), `lock_reason`.

Đăng nhập đúng mật khẩu mà tài khoản đang khoá thì LoginResult `u8 0` với câu (giờ Việt Nam):

- `Tài khoản đã bị khoá tới HH:mm dd/MM/yyyy. Lý do: …`
- `Tài khoản đã bị khoá vĩnh viễn. Lý do: …`

Lý do rỗng thì bỏ phần `Lý do`. Sai mật khẩu thì vẫn là `Sai tên tài khoản hoặc mật khẩu` (không lộ là đang khoá). Câu này do project đặt. Câu của game gốc khi cấm nhận kinh nghiệm (đo 01/12, `s2c/0` lúc vào game, hai nick bị phạt): "Xử lý vi phạm lần 1, tài khoản của bạn đang bị cấm nhận kinh nghiệm (đánh quái).\nLý do: Sử dụng phần mềm thứ 3 can thiệp trò chơi\nThời hạn: tới 12:59 03/12/2026\nTrường hợp vẫn tiếp tục vi phạm có thể kéo dài thời gian bị cấm hoặc khóa tài khoản vĩnh viễn.\nMọi thắc mắc vui lòng liên hệ hỗ trợ."; câu khi khoá hẳn tài khoản chưa đo. Hết hạn thì tự mở, không cần lệnh.

Kết nối đã đăng nhập nhưng chưa vào game lúc bị khoá (không có gì để đẩy ra) bị từ chối ở EnterGame: gói Error với cùng câu, rồi đóng kết nối.

Client Unity (project đặt 04/12): đang chơi mà bị đẩy ra hay bị từ chối (gói Kicked hay Error, `NetClient.ByServer`) thì về màn Đăng nhập và hiện **hộp thông báo** "Thông báo" với nguyên câu của server, không có tiền tố "Mất kết nối máy chủ:" như khi đứt mạng. Lúc bấm Đăng nhập, câu từ chối ngắn vẫn ở dòng chữ đỏ dưới ô nhập; câu dài hơn dòng đó (khoá kèm lý do, tối đa 200 ký tự) thì cũng hiện bằng hộp (`LoginScreen.Tell`).

## Đặt lại mật khẩu người chơi

Game không có "Quên mật khẩu" qua email: người chơi quên mật khẩu thì quản trị viên đặt lại ở trang người chơi (`POST /accounts/{username}/password`).

- Gửi `password` (6–50 ký tự, `rules::check_password`, không có khoảng trắng ở đầu hay cuối: dán thừa dấu cách thì người chơi không đăng nhập được) thì đặt đúng mật khẩu đó; bỏ trống hay `null` thì server tạo 10 ký tự ngẫu nhiên từ `abcdefghjkmnpqrstuvwxyz23456789` (bỏ i, l, o, 0, 1 cho dễ đọc khi gửi cho người chơi) và trả về **một lần** trong `password`; không lưu ở đâu khác.
- Băm như lúc đăng ký: muối mới 16 byte, PBKDF2-SHA256 `accounts::ITERATIONS` vòng (`accounts::new_password`, chung semaphore băm với đăng nhập), ghi đè `salt`, `hash`, `iterations` của `accounts`. Mật khẩu cũ hết dùng ngay.
- Đang online thì bị đẩy ra với câu `Mật khẩu của tài khoản vừa được đặt lại, hãy đăng nhập lại` (`AccountError::PasswordChanged`; `kicked: true` chỉ khi kết nối đã rời hẳn). Kết nối đã đăng nhập nhưng chưa vào game (màn chọn, tạo nhân vật) không bị đẩy ra ngay: EnterGame so băm mật khẩu lúc đăng nhập (`Conn::login_hash`) với băm trong database, khác thì gửi Error cùng câu đó và đóng kết nối (như khoá tài khoản). Client đã ghi nhớ mật khẩu cũ thì lần đăng nhập sau báo sai mật khẩu, người chơi gõ mật khẩu mới.
- Lịch sử thao tác ghi `account.password` với `request = {generated}` và kết quả `{username, generated, kicked}`: **không** ghi mật khẩu (không dùng `done` như lệnh khác).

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
| `action` | `admin.login`, `admin.refresh.reuse` (refresh token đã đổi bị dùng lại sau 30 giây: cả lần đăng nhập bị huỷ), `admin.bootstrap`, `admin.password`, `admin.account.create`, `admin.account.lock`, `admin.account.unlock`, `admin.account.password`, `mail.send`, `player.kick`, `player.edit`, `player.items.add`, `player.items.remove`, `gift_batch.create`, `gift_batch.edit`, `account.lock`, `account.unlock`, `server.announce`, `market.remove`, `boss.start`, `map_boss.edit`, `map_boss.respawn`, `events.set`, `events.schedule.add`, `events.schedule.edit`, `events.schedule.delete`, `config.<mục>.set`, `config.<mục>.reset`, `config.<mục>.restore`, `config.<mục>.keep` |
| `target` | `admin:phong`, `character:123`, `gift_batch:4`, `characters:5`, `all`, `account:abc`, `listing:9`, `spawn:6`, `config:shops`, `event:2` |
| `request` | thân request (JSONB); không bao giờ có mật khẩu |
| `result` | kết quả, hay `{status, error}` khi bị từ chối |
| `ok` | |

Mọi lệnh ghi đều có một dòng, kể cả khi bị từ chối theo luật (400, 409…); lần thử `dryRun=true` thì không. Request đọc không được (thân, tham số sai kiểu) không có dòng. Lệnh xem không ghi. Đọc bằng `GET /logs`.

## Cấu hình

Bản đồ, NPC, cổng, quái, chỗ quái đứng, nhiệm vụ, đồ rơi, cửa hàng, Đổi Lượng, boss bản đồ, mã quà tặng sửa được lúc chạy, không cần khởi động lại (`core::tuning`, `crates/admin/src/config.rs`).

- **Mặc định** là world.toml (hay dữ liệu đi kèm). **Bản sửa** thay cả một mục và lưu trong bảng `config_versions` (migration 0019: `id, key, value JSONB, at, actor, note`; `value` NULL là về mặc định; migration 0041 thêm `base_hash`, xem [Báo lệch world.toml](#báo-lệch-worldtoml)). Mỗi lần lưu là một dòng mới; dòng mới nhất của mỗi mục là bản đang chạy.
- Các mục (`key`): `drop_bands` (đồ rơi theo cấp quái, [drops.md](drops.md)), `mob_drops` (đồ rơi riêng từng quái, `{"<mã quái>": [{item, qty, chance}]}`; quái không có trong bản sửa giữ đồ rơi của world.toml), `drop_quality` (phẩm chất đồ rơi), `shops`, `luong_exchange` ([shops.md](shops.md)), `lucky_flip` (cả `[lucky_flip]`, [lucky.md](lucky.md)), `smith`, `crafts`, `welfare`, `daily`, `world_bosses` ([dưới đây](#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)), `open`, `gear`, `level_mail` ([Mở hộp, Trang bị, Quà lên cấp](#mở-hộp-trang-bị-quà-lên-cấp)), `level_exp`, `market` ([Bảng EXP, Chợ trời](#bảng-exp-chợ-trời)), `map_bosses` (cả bảng `[[map_boss]]`, [Boss bản đồ](#boss-bản-đồ)), và các mục của [Dữ liệu thế giới](#dữ-liệu-thế-giới): `maps`, `npcs`, `portals`, `mobs`, `spawns`, `quests`, `gift_codes`. Dạng JSON giống world.toml (snake_case).
- **Áp dụng** = kiểm cả catalog như lúc khởi động (`Catalog::problems`) rồi đổi `CatalogCell` (một `RwLock<(Arc<Catalog>, shop_version)>`): trận và việc đang chạy giữ bản cũ tới khi xong, việc mới đọc bản mới (`Shared::cat()`). Sửa `shops` hay `luong_exchange` thì tăng `shop_version` cùng lúc thay bản (một khoá). Gói Shop, menu Đổi Lượng lấy dữ liệu và phiên bản từ cùng một bản (`load_versioned`); Buy, Đổi Lượng có phiên bản khác thì bị từ chối với câu `Cửa hàng vừa cập nhật, hãy mở lại` và nhận lại cửa hàng mới. Trong transaction mua còn so cửa hàng (hay tỉ giá) với đúng bản người chơi đã thấy, nên admin đổi xen giữa lúc kiểm và lúc mua cũng không bán theo giá chưa thấy.
- **Thử trước**: mọi lệnh ghi nhận `dryRun=true`: kiểm, trả khác biệt từng ô (`changes: [{path, before, after}]`, mảng so theo `id`, `slot`, `spawn`, `code`, `level`, `min_level`, `item`), không lưu, không ghi lịch sử. Bản thử **không qua kiểm vẫn trả 200** với `applied: false`, lỗi trong `problems` (mảng câu) và `changes: []`; chỉ khi áp dụng thật (không `dryRun`) mới là 400 kèm `details.problems`. `version` cũ thì 409 cả khi thử.
- **Cảnh báo** (`warnings`, không chặn): nhiệm vụ bị bỏ hay ít bước hơn world.toml (xem [Dữ liệu thế giới](#dữ-liệu-thế-giới)); dòng cửa hàng khác mặc định: giá dưới 50% hay trên 200% giá mặc định; giá Xu khóa thấp hơn tỉ lệ Xu khóa/Xu thấp nhất đang có trong world.toml; Pháp sư tách đá trả nhiều hơn số đá đập lên cấp đó mà lãi hơn hay phí, Lượng thấp hơn mặc định ([smith.md](smith.md#dữ-liệu)); hộp mở ra quà hiếm nhiều hơn hay kỳ vọng cao hơn phí, đổi khoảng chỉ số, % phẩm chất, cường hoá của trang bị ([dưới đây](#mở-hộp-trang-bị-quà-lên-cấp)); bảng EXP đổi cấp tối đa, cấp đổi quá 50%, mốc thấp hơn làm người chơi lên cấp ngay; luật Chợ trời khác mặc định ([Bảng EXP, Chợ trời](#bảng-exp-chợ-trời)). Lỗi (`problems`, chặn): như lúc khởi động, ví dụ món không có, ô trùng, giá Xu thấp hơn giá cửa hàng mua lại (mua bán vòng sinh Xu).
- **Hai người sửa cùng lúc**: gửi `version` đọc được; khác dòng mới nhất thì 409. Mọi lệnh ghi cấu hình chạy lần lượt (`config_lock`).
- **Khởi động** (`Shared::apply_saved`): áp dụng dòng mới nhất của từng mục theo thứ tự `tuning::KEYS`: mục được nhắc tới đi trước (`level_exp` (cấp tối đa) trước mọi mục có cấp, rồi `maps`, `npcs`, `portals`, `mobs`, `spawns`, `quests`, rồi đồ rơi, cửa hàng, Đổi Lượng, `map_bosses`, `gift_codes`, `lucky_flip`, `smith`, `crafts`, `welfare`, `daily`, `world_bosses`, `open`, `gear`, `level_mail`, `market`), để bản sửa nâng cấp tối đa, thêm NPC hay chỗ đứng mới mà nhiệm vụ, cửa hàng, boss nhắc tới vẫn áp dụng được. Bản nào lỗi thì **thử lại một lần** sau khi mọi mục khác đã áp dụng (bản hạ cấp tối đa chỉ hợp lệ khi bản sửa quái, nhiệm vụ đi sau đã bỏ nội dung cấp cao; test `a_lower_max_level_applies_after_the_keys_it_depends_on`). Vẫn lỗi (ví dụ món đã bị xoá khỏi world.toml) thì bỏ qua, chạy mặc định của mục đó, in `Cảnh báo cấu hình: Bỏ qua bản sửa …` và `GET /config` trả lỗi ở `invalid`; server vẫn chạy. Bản áp dụng được mà làm trên world.toml cũ (`defaultChanged`) cũng in một dòng `Cảnh báo cấu hình: Bản sửa <key> (phiên bản N) làm trên world.toml cũ …`; server vẫn chạy bản sửa đó.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /config` | | | `[{key, label, overridden, version, at, actor, note, invalid, defaultChanged, baseUnknown}]` |
| `GET /config/{key}` | | 404 khi không có mục | như trên, thêm `value` (đang chạy), `default` (world.toml) |
| `PUT /config/{key}?dryRun=` | `{value, version?, note?}` | 400 với `details.problems` (thử trước: 200, lỗi ở `problems`); 409 `version` cũ; ghi chú ≤ 200 ký tự | `{key, applied, version, problems, warnings, changes}` |
| `DELETE /config/{key}?dryRun=&version=&note=` | | về mặc định (lưu dòng `value` NULL) | như trên |
| `GET /config/{key}/history?limit=&offset=` | | `limit` tối đa 100 | trang `{id, at, actor, note, reset, value}`, mới nhất trước |
| `POST /config/{key}/restore/{id}?dryRun=&version=&note=` | `{}` | 404 khi không có dòng của mục đó; dòng về mặc định thì về mặc định; giữ `base_hash` của dòng cũ | như `PUT` |
| `POST /config/{key}/keep?dryRun=` | `{version?, note}` | Giữ bản sửa ([Báo lệch world.toml](#báo-lệch-worldtoml)): 400 khi mục đang chạy mặc định (chưa sửa, đã về mặc định, bản sửa lỗi) hay thiếu ghi chú (thử trước không cần); 409 `version` cũ (bỏ trống thì lấy bản đang chạy lúc gọi) | như `PUT`, `changes: []` |
| `GET /config/drops/mobs` | | | `[{id, name, level, boss, drops, defaultDrops, overridden, band}]` (`drops` có tên món) |
| `GET /config/drops/preview?mob=` | | 404 khi không có quái | `{mob, name, level, rates, current, draft: null}` |
| `POST /config/drops/preview` | `{mob, draft: {drop_bands?, mob_drops?, drop_quality?}}` | 400 khi bản nháp lỗi | như trên, `draft` tính theo bản nháp |
| `GET /config/shops/npcs` | | | `[{id, name, map, mapName, shops}]` |
| `POST /config/drops/curve` | `{draft?: {drop_bands?, mob_drops?, drop_quality?}}` | 400 khi bản nháp lỗi | mọi quái thường theo cấp: `[{mob, name, level, current: {xuKhoa, items}, draft}]` (biểu đồ của màn Đồ rơi) |
| `GET /config/export` | | | `{toml, keys}`: [Xuất TOML](#xuất-toml) |

Xem trước đồ rơi (`ground::expect`) là kỳ vọng mỗi trận thắng, đã tính sự kiện đang chạy (`rates`): `{band, rows: [{source (mob, band), chance, items, min, max, avgQty, quality}], xuKhoa, xu, items, anyItem, gearByQuality}`; `anyItem` là xác suất có ít nhất một món (không kể tiền), `gearByQuality` là số trang bị kỳ vọng theo Thường, Hiếm, Quý, Sử Thi.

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

`GET /config/export` (nút **Xuất TOML** ở mọi màn cấu hình) in các mục đang khác world.toml thành TOML (`core::tuning::export`), không đổi gì: mỗi mục có dòng chú thích `# ===== drop_bands: thay [[drop_band]] trong world.toml =====` rồi cả mục (`[[drop_band]]`, `[[gear.drop_quality]]`, `[[shop]]`, `[luong_exchange]`, `[lucky_flip]`, `[[map_boss]]`, `[[map]]`, `[[npc]]`, `[[portal]]`, `[[spawn]]`, `[[quest]]`, `[[gift_code]]`, `[smith]`, `[[craft]]`, `[welfare]`, `[daily]`, `[[world_boss]]`, `[[open]]`, `[gear]` trừ `[[gear.drop_quality]]`, `[[level_mail]]`); `mob_drops` in `# [[mob]] id = 7 (Sói Xám)` và dòng `drops = [...]` để thay trong `[[mob]]` đó; `mobs` cũng in `# [[mob]] id = …` rồi các dòng chỉ số đã đổi (`hp = …`), trường về mặc định (`exp`, `skills` theo công thức) in `# bỏ dòng exp`. Chép vào data/world.toml, commit, rồi Về mặc định trên trang. Test `exported_toml_reads_back` đọc lại từng mục ra đúng dữ liệu.

### Pháp sư, Chế tạo, Phúc lợi, nhiệm vụ ngày, boss thế giới

Năm mục thêm 03/12 ([plan đợt 2](../../../docs/remake/admin-config-plan.md#đợt-2-0312-các-mục-worldtoml-admin-chưa-sửa-được)), sửa qua `/config/{key}` như các mục khác; mỗi mục thay cả bảng của world.toml, kiểm bằng `Catalog::problems`:

| Khoá | Thay | Luật riêng | Màn |
|---|---|---|---|
| `smith` | cả `[smith]` | các số trong code có mặc định đúng số đo, world.toml chép đủ (sinh bằng `tools/smith-to-toml.py`, [smith.md](smith.md#dữ-liệu)); số mới hiện ở lần hỏi giá sau | Pháp sư |
| `crafts` | cả `[[craft]]` | giữ `id` (client gửi mã công thức); kiểm như lúc khởi động ([craft.md](craft.md#cấu-hình)); `CraftList` mở sau đó thấy bảng mới | Chế tạo |
| `lucky_flip` | cả `[lucky_flip]` | ([lucky.md](lucky.md#cấu-hình)) | Lật hình may mắn |
| `welfare` | cả `[welfare]` | ([welfare.md](welfare.md#cấu-hình)) | Phúc lợi |
| `daily` | cả `[daily]` kể cả `[[daily.quest]]` | ([daily.md](daily.md#cấu-hình)) | Nhiệm vụ hằng ngày |
| `world_bosses` | cả `[[world_boss]]` | không thêm, bớt, đổi `spawn` (đồng hồ boss dựng phiên lúc khởi động); boss **đang mở phiên** mà bản sửa đổi boss đó thì bị từ chối (`Boss đang mở phiên, chờ phiên kết thúc rồi sửa`, cả khi thử) | Boss thế giới |

Boss thế giới: mỗi phiên giữ bản cấu hình riêng (`Pool::def`). Áp dụng xong admin gọi `Bosses::reconfigure` ngay; đồng hồ boss (`tasks/boss.rs`, 0,1 s) cũng gọi mỗi nhịp, nên bản sửa nào chưa vào được (boss vừa mở xen giữa) thì vào khi phiên đó hết. Không mở phiên: phiên đã xong giữ máu cũ (boss chết không hiện lại đầy máu; phiên sau lấy máu mới), boss chưa mở phiên nào lấy máu mới. Chỉ khi đổi giờ mở hay số phút mới tính lại lần mở tới: giờ mới đang trong khung mà boss đang chờ thì mở luôn, không thì lần tới theo giờ mới; bỏ lịch hằng ngày thì mở ngay, hay sau `respawn_secs` nếu vừa xong phiên. Đổi giờ tới muộn hơn trong cùng ngày sau khi đã xong phiên thì hôm đó có thêm một phiên. Lúc khởi động (`Shared::apply_saved`) phiên đang mở mà chưa ai đánh (chưa ai vào game) thì tính lại từ đầu theo bản đã lưu, như lúc dựng.

### Mở hộp, Trang bị, Quà lên cấp

Ba mục thêm 04/12 ([plan đợt 3](../../../docs/remake/admin-config-plan.md)), sửa qua `/config/{key}` như các mục khác:

| Khoá | Thay | Luật riêng | Màn |
|---|---|---|---|
| `open` | cả `[[open]]` | kiểm như lúc khởi động ([open.md](open.md#cấu-hình)); lần mở sau dùng bảng mới; lưu xong mọi người online nhận lại OpenFees (`admin_support::resend_open_fees`) | Mở hộp (`/open`) |
| `gear` | `[gear]` trừ `[[gear.drop_quality]]` (sửa ở `drop_quality`): `quality_percent`, `shop_quality`, `element_match_percent`, `sets`, `plus`, `kinds` | kiểm như lúc khởi động ([items.md](items.md#cấu-hình)); áp dụng, về mặc định, quay lại xong thì **mọi người đang online nhận lại** CharacterInfo, đồ đang mặc, túi, độ bền | Trang bị (`/gear`) |
| `level_mail` | cả `[[level_mail]]` | mốc ≥ 2 và không trùng, món có trong catalog, quà kiểm như quà thư ([mail.md](mail.md#thư-quà-đạt-cấp)); lần lên mốc sau gửi quà mới | Quà lên cấp (`/level-mail`) |

- **Mở hộp**: cảnh báo (không chặn) khi một hộp khác mặc định có quà hiếm (đá cấp ≥ 5, món đập được khác như trứng, trang bị Sử Thi) ra nhiều hơn 3 lần % mặc định hay mặc định không có, và khi kỳ vọng mỗi lần mở cao hơn phí. Kỳ vọng (`open::expected_value`) = Σ % ra × số lượng trung bình × giá một món: Xu, Xu khóa tính 1; Lượng theo Đổi Lượng; món theo `sell`, không có thì giá rẻ nhất ở cửa hàng NPC; món chưa có giá nào tính 0 và quà trang bị lấy giá trung bình các món mẫu của bảng, khi đó số là "ước". Trang dùng cùng cách tính (`admin/src/pages/open/openMath.ts`).
- **Trang bị**: client Unity không tự tính số nào của `[gear]` (`ItemCatalog` không có chỉ số; chỉ số món đi trong bản ghi món, chỉ số nhân vật trong CharacterInfo, dòng "Đúng hệ", "Bộ cùng hệ" trong GearBonus), nên mọi ô sửa được; trang chỉ khoá vị trí, bậc, tên chỉ số của mỗi dòng `kinds`. Chỉ số trang bị tính lại từ mã bốc mỗi lần đọc, nên đổi `kinds`, `quality_percent`, `plus` là đổi chỉ số **mọi món đã có**: cảnh báo nói rõ điều này. Gửi lại cho người online: admin gọi `admin_support::resend_gear` → `Presence::refresh_all` xếp một sự kiện `Refresh` vào hàng đẩy của từng kết nối; vòng xử lý gói của kết nối đó (`handlers::gear::refresh`) đọc lại nhân vật và gửi CharacterInfo, Equipment, Bag, Durability theo catalog mới, nên không đè lên việc đang chạy dở. Kết nối chưa vào game hay đang chuyển bản đồ thì bỏ qua (lúc vào bản đồ đã đọc bản mới). Đang trong trận thì chờ trận xong mới gửi (`Conn::gear_stale`, vòng phiên ở `router.rs`): trận giữ chỉ số lúc vào trận. Lưu mà không số nào đổi (Giữ bản sửa, lưu lại y nguyên) thì không gửi lại gì (cả quái, boss).
- **Quà lên cấp**: bản sửa chỉ có `level` và quà (`xu_khoa`, `items`); tiêu đề, nội dung thư theo bản dịch của server (`Quà đạt cấp N`), không sửa ở đây. Người đã qua mốc trước lúc sửa không được gửi bù; đã nhận mốc đó (khoá thư `level:<N>`) thì không nhận lại.

### Bảng EXP, Chợ trời

Hai mục thêm 05/12, sửa qua `/config/{key}` như các mục khác:

| Khoá | Thay | Luật riêng | Màn |
|---|---|---|---|
| `level_exp` | `level_exp` (cả bảng) | JSON là **EXP cần mỗi cấp**: `[{level, exp}]`, một dòng mỗi cấp 1, 2, 3… liền nhau, `exp ≥ 1`; dòng cuối là thanh EXP của cấp cao nhất; **số dòng là cấp tối đa** (1–1000), tổng EXP ≤ 10^12 (`tuning::levels`). world.toml vẫn lưu mốc tích luỹ (Xuất TOML in `level_exp = [0, …]`). Kiểm cả catalog: quái, nhiệm vụ, kỹ năng, NPC, bản đồ thế giới, Phúc lợi, nhiệm vụ ngày, quà lên cấp đòi cấp nào thì cấp tối đa phải ≥ cấp đó. **Không hạ cấp tối đa** xuống dưới cấp nhân vật cao nhất (`ranking_top`, cả về mặc định, quay lại bản cũ; lỗi `level_exp: cấp tối đa mới … thấp hơn cấp … của nhân vật …`) | Bảng EXP lên cấp (`/level-exp`) |
| `market` | cả `[market]` | `list_fee` ≤ 10^12, `list_hours` 1–720, `fee_percent` 0–100, 1 ≤ `price_min` ≤ `price_max` ≤ 10^12, `listings_max` 1–255 ([market.md](market.md#cấu-hình)) | Luật Chợ trời (`/market-rules`) |

- **Bảng EXP, người chơi không bị tính lại**: cấp, EXP trong cấp giữ nguyên. Lưu, về mặc định, quay lại xong admin gọi `admin_support::resend_level_exp` (= `Presence::refresh_all`, như `gear`): mỗi người online đọc lại nhân vật trong vòng phiên (`handlers::gear::refresh`) và nhận CharacterInfo với EXP cần lên cấp mới; ai có EXP ≥ mốc mới thì lên cấp ngay (`gain_exp(c, 0)`, như lúc vào game), có thể nhiều cấp một lần, cộng điểm tiềm năng, điểm kỹ năng, Notice lên cấp, nhiệm vụ mở theo cấp; **không** gửi thư Quà lên cấp của các mốc đó (luật của [mail.md](mail.md#thư-quà-đạt-cấp): lên cấp lúc đăng nhập không gửi thư). Đang trong trận thì khi trận xong. Người offline lên cấp lúc vào game. Nâng cấp tối đa: người đang ở cấp tối đa cũ với thanh EXP đầy lên cấp ngay. Nhân vật trên cấp tối đa (chỉ có khi world.toml hạ cấp tối đa) không vỡ gì: giữ cấp, EXP chặn ở thanh cấp cao nhất, không lên cấp nữa.
- **Bảng EXP, cảnh báo** (không chặn), so với world.toml và, khi bản đang chạy khác world.toml, so thêm với bản đang chạy: cấp tối đa đổi; cấp nào cần EXP khác quá 50% (liệt kê 8 cấp đầu); số cấp cần ít EXP hơn (người đang có EXP vượt mốc lên cấp ngay lúc lưu).
- **Bảng EXP, client**: Unity không có bảng EXP riêng (thanh EXP theo `Exp`/`ExpNext` của CharacterInfo), nên mọi ô sửa được.
- **Chợ trời**: client Unity không tự tính số nào của `[market]`: phí, số giờ, % và câu luật đi trong MarketInfo (`market::rules`), giá thấp/cao nhất và số món chỉ server kiểm (client đọc mà không dùng; ô giá nhập tối đa 13 chữ số = 10^12), nên mọi ô sửa được. Lưu xong mọi người online nhận lại MarketInfo (`admin_support::resend_market_info`, client cập nhật luật đang hiện). Món đang bán giữ hạn và giá đã đăng; phí chợ tính theo số đang chạy lúc bán được (cả món đăng trước lúc sửa); lần đăng, gia hạn sau theo phí, số giờ mới. Cảnh báo khi khác mặc định: phí chợ (và phí chợ > 50%), số giờ, khoảng giá hẹp hơn, số món ít hơn, phí đăng dưới 50% hay trên 200%.

Test: core `level_exp_patch_is_exp_per_level_and_sets_the_max_level`, `market_patch_replaces_the_rules_and_checks`, `market::tests::non_default_rules_are_used_everywhere`, `market_rules_are_checked`; router `level_exp_and_market_keys_are_editable_and_max_level_is_guarded`, `a_lower_max_level_applies_after_the_keys_it_depends_on`; qua TCP `a_level_exp_change_levels_up_online_and_offline_players`, `a_market_change_resends_the_rules_and_applies_to_the_next_listing` (`tests/admin_config_http.rs`).

### Boss bản đồ

Boss bản đồ máu chung (`[[map_boss]]`, luật ở [boss.md](boss.md#boss-bản-đồ)) là mục cấu hình `map_bosses`: cả bảng sửa qua `/config/map_bosses` như các mục khác (thử trước, lịch sử, về mặc định, quay lại bản cũ, Xuất TOML). Màn **Boss bản đồ** (`admin/src/pages/bosses/MapBossesPage.tsx`) sửa bảng nháp tại chỗ (bật/tắt, khu 0–99, số con, máu, thời gian ra) rồi Kiểm tra / Áp dụng như màn Cửa hàng, cột trạng thái tự làm mới mỗi 5 giây, nút **Ra ngay** cho từng boss.

- Áp dụng xong admin gọi `tasks::map_boss::refresh` ngay (không chờ nhịp 0,5 s): con thừa, con ở khu bị bỏ hay boss bị tắt biến mất, con thiếu ra luôn; người trong khu nhận gói Mobs mới, con mới ra thì cả server nhận `BOSS … đang ở …`.
- Tắt là `enabled = false` (vẫn là boss bản đồ, không đánh được, người đang đánh thắng không thưởng). Không có nút xoá dòng: bỏ hẳn một spawn khỏi bảng thì spawn đó thành quái thường đánh riêng có thưởng (chỉ làm được qua `PUT /config/map_bosses`).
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
| `npcs` | cả `[[npc]]` | bỏ NPC đang giao nhiệm vụ, mở cửa hàng hay Đổi Lượng thì `Catalog::problems` từ chối; NPC mới có thể không có hình trong client | Bản đồ, tab NPC |
| `portals` | cả `[[portal]]` | chỗ đi và chỗ đến phải trong bản đồ | Bản đồ, tab Cổng (cột Hình: Biển hay Vòng xoáy = `look`; `kind` giữ nguyên, không sửa trên trang). Bản sửa đã lưu thay cả danh sách nên đè `to_x`, `to_y`, `look` mới của world.toml: đổi world.toml thì Về mặc định mục này |
| `mobs` | chỉ số `[[mob]]` (`tuning::MobStats`: tên, cấp, hệ, hp, attack, defense, accuracy, evasion, crit, heart, yin, peach, boss, exp, xu, skills) | không thêm, bớt quái (client vẽ quái theo mã): lỗi `không thêm được quái`. Quái thiếu trong bản sửa về chỉ số world.toml. `drops` sửa ở `mob_drops`, `ai` không sửa được | Quái |
| `spawns` | cả `[[spawn]]` | bỏ chỗ đứng của boss bản đồ hay boss thế giới, hay đặt quái tỷ thí lên bản đồ thì bị từ chối | Bản đồ, tab Quái |
| `quests` | cả `[[quest]]` | như lúc khởi động (NPC, quái, món, bản đồ có thật; không vòng yêu cầu). Cảnh báo khi bỏ nhiệm vụ (người đang làm giữ tiến độ nhưng không làm tiếp được) hay bớt bước (tiến độ lưu theo số thứ tự bước: người đang ở bước bị bỏ được tính xong và nhận thưởng ngay) | Nhiệm vụ |
| `gift_codes` | cả `[[gift_code]]` ([giftcode.md](giftcode.md)), cả `from`, `max_uses`, `characters` | mã chữ hoa không dấu cách, tối đa 32 ký tự, không trùng; phải có quà; `from` ≤ `until`; ≤ 200 nhân vật | Mã quà tặng (tab Mã dùng chung) |

- Sửa `mobs` hay `spawns` xong, server gửi lại gói Mobs cho mọi khu đang có người (`admin_support::resend_mobs`), nên tên, cấp, chỗ quái đứng đổi ngay; trận đang đánh giữ chỉ số cũ. Tên bản đồ, NPC, cổng nằm trong gói Map: người chơi thấy khi vào lại bản đồ.
- Mã quà đã nhận không mất khi bỏ mã khỏi bản sửa: mỗi nhân vật giữ khoá `gift:<MÃ>` mãi (bảng `mail_keys`), nên thêm lại mã cũ cũng không ai nhận được hai lần.

## Bạn bè, thư, bảng xếp hạng

Chỉ đọc (`crates/admin/src/social.rs`).

| | `data` |
|---|---|
| `GET /players/{id}/friends` | `[{id, name, level, online}]` cấp cao trước (kết bạn một chiều, [friends.md](friends.md)); 404 khi không có nhân vật |
| `GET /players/{id}/mails` | `{inbox, sent}`: hòm thư `[{id, title, body, sender, sentAt, expiresAt, read, claimed, xu, xuKhoa, luong, items}]` và Thư đã gửi `[{id, to, title, body, sentAt, claimed, items}]`, mỗi bên tối đa 50, mới trước ([mail.md](mail.md)); món như ở `GET /players/{id}` |
| `GET /ranking?tab=` | `{tabs: [{id, name, column, empty}], tab, rows: [{rank, id, name, value, at, online}]}`: top 100 như trong game ([ranking.md](ranking.md)); `empty` là tab server chưa có dữ liệu (Sứ quân, 12 châu); 400 khi tab lạ |
| `GET /gift-codes/usage` | `[{code, used}]`: số nhân vật đã nhận mỗi mã (đếm khoá `gift:` trong `mail_keys`, cả mã đã bỏ và người đã xoá thư) |
| `GET /gift-codes/stats?days=` | `{totals, days, codes, batches}`, xem [Thống kê mã quà tặng](#thống-kê-mã-quà-tặng) |
| `GET /gift-codes/{code}/players?limit=&offset=` | trang `{id, name, level, online}` theo mã nhân vật; mã không phân biệt hoa thường, `limit` tối đa 200 |
| `GET /reports?limit=&offset=` | trang `{reporterId, reporter, targetId, target, reason, reasonName, count, at, targetOnline}`, lần báo gần nhất trước; một dòng mỗi cặp người báo, người bị báo (nút Báo cáo của menu người chơi, [social.md](social.md)); `limit` tối đa 100. Chỉ đọc, chưa có trang giao diện |
| `GET /skills` | `[{id, name, element}]` (ô chọn kỹ năng của quái) |

Trang nhân vật có thêm tab **Bạn bè** và **Thư** (Hòm thư, Thư đã gửi); menu có **Bảng xếp hạng**.

## Lô mã quà tặng

Mã dùng một lần tạo hàng loạt ([giftcode.md](giftcode.md#lô-mã), `crates/admin/src/gift_batches.rs`), ở màn Mã quà tặng,
tab **Lô mã dùng một lần**. Lưu thẳng trong database (không qua nháp và Áp dụng như mã dùng chung). Mã dùng chung có thêm
`from`, `max_uses`, `characters` trong mục cấu hình `gift_codes`.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /gift-batches` | | | mỗi lô `{id, name, prefix, perCharacter, disabled, createdBy, createdAt, total, used, template}`, mới trước; `template` là phần quà snake_case như `[[gift_code]]` (`title, body, xu, xu_khoa, luong, items, from, until, min_level, characters`) |
| `POST /gift-batches` | `{name, prefix, length?, count, perCharacter (mặc định true), template}` | tên 1–100 ký tự; tiền tố 0–12 ký tự A–Z 0–9 - (chữ thường đổi thành hoa); `length` 6–20 (mặc định 10); `count` 1–10.000; quà như mã dùng chung (`gift_problems`). Sinh lại tối đa 5 lượt khi trùng; vẫn thiếu thì 409 (lô đã tạo với số mã có được) | một lô như trên |
| `GET /gift-batches/{id}` | | 404 | một lô |
| `PATCH /gift-batches/{id}` | `{disabled}` | 404 | một lô |
| `GET /gift-batches/{id}/codes?used=&limit=&offset=` | | `used` `true` chỉ mã đã dùng, `false` chưa dùng; `limit` tối đa 200; 404 | trang `{code, usedBy, usedName, usedAt}` theo thứ tự chữ |
| `GET /gift-batches/{id}/export?used=` | | 404 | `{codes}`: cả danh sách (nút tải `.txt` mã chưa dùng) |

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

`given` là `{xu, xuKhoa, luong, items}` (`items` là tổng số lượng vật phẩm).

## Lịch sử trận và đồ

Server ghi mỗi trận và mỗi lần người chơi được, mất đồ hay tiền (migration 0026: bảng `battle_log`, `item_log`; `crates/server/src/history.rs`).

- **Ghi không làm chậm game**: việc xử lý gói chỉ đẩy dòng vào hàng đợi có hạn (20.000 dòng, `try_send`); task `tasks/history.rs` gom tối đa 200 dòng hay 1 giây rồi ghi một lần (`UNNEST`, một transaction). Hàng đợi đầy hay database lỗi thì bỏ dòng và đếm (`dropped`, hiện ở màn Thống kê rơi), không chặn game. Dòng mới trên trang quản trị trễ chừng 1 giây.
- **Giữ** `GAME_LOG_DAYS` ngày (mặc định 60, tối thiểu 1); task dọn mỗi ngày (lúc khởi động cũng dọn một lần). Chỉ mục `(character_id, at DESC)` và `(at)`.
- **Trận** (`battle_log`): lúc kết thúc, nhân vật, quái, spawn, bản đồ, cấp người chơi lúc vào trận, cấp quái, kết quả (1 thắng, 2 thua, 3 bỏ chạy; mất kết nối giữa trận ghi là bỏ chạy), số lượt của quái, thời gian, EXP (thua: số âm là EXP mất), Xu thưởng, các món thả ra đất `[{item, qty, quality}]`, `rolled` (có bốc đồ rơi: không với boss, chênh cấp quá xa), % tỉ lệ rơi và % Xu khóa của sự kiện lúc đó.
- **Đồ** (`item_log`): mỗi dòng một món được (+) hay mất (-), tiền là món 40 Xu, 41 Xu khóa, 42 Lượng (`wallet::MONEY_*`; mọi chỗ admin hiện tên món, như lịch sử đồ, đồ rơi của trận, Thống kê rơi, xem trước đồ rơi, đều ghi `Xu`, `Xu khóa`, `Lượng`); `balance_after` là tổng món đó sau thao tác (tiền là số dư). So đồ đang có trước và sau (`core::history`): túi và đồ đang mặc tính chung (mặc, tháo không ra dòng); cùng món mà khác cấp cường hoá, phẩm chất hay mã bốc là hai dòng (nâng +4 lên +5 ra một dòng mất +4, một dòng được +5).
- **Nguồn** theo gói đang xử lý (`history::source`): `battle`, `pickup`, `shop`, `sell`, `smith`, `exchange` (Đổi Lượng), `craft`, `open`, `use`, `repair`, `discard`, `mail`, `mail_send`, `market`, `quest` (nói chuyện NPC, đi qua cổng), `daily`, `welfare`, `giftcode`, `skill`, `equip`, `zone`, `login`, `admin` (quản trị viên sửa qua `PATCH /players/{id}`, thêm hay xoá đồ), `other`.
- Mọi thay đổi qua `act` (mọi việc trong game) được so trong transaction. Chợ trời, nhận thư, gửi thư đổi túi ngay trong database rồi mới gọi `act`: mỗi kết nối nhớ đồ sau lần `act` gần nhất, lần sau thấy khác thì ghi phần khác với nguồn của gói đang xử lý. Quà vào hòm thư chưa nhận thì chưa ghi; nhận thì ghi `mail`.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /players/{id}/battles?limit=&offset=` | | 404 khi không có nhân vật; `limit` tối đa 200 | trang `{id, at, mob, mobName, mobLevel, spawn, map, mapName, level, result (won, lost, fled), turns, ms, exp, xu, drops: [{item, name, qty, quality}], rolled, dropPercent, xuKhoaPercent}`, mới nhất trước |
| `GET /players/{id}/items?limit=&offset=&source=&item=` | | 400 khi nguồn không có; 404 | trang `{id, at, item, name, qty, source, roll, quality, plus, balanceAfter}`, mới nhất trước |
| `GET /history/sources` | | | `{sources, recorder: {written, dropped, queued, keepDays}}` (số đếm từ lúc server chạy) |
| `GET /stats/drops?days=&mobs=` | | `days` 1–`GAME_LOG_DAYS` (mặc định 7); `mobs` mã quái cách nhau dấu phẩy | [Thống kê rơi](#thống-kê-rơi) |

### Thống kê rơi

`GET /stats/drops` so số rơi thật trong N ngày với kỳ vọng của cấu hình đang chạy, theo nhóm cấp quái (`byBand`) và theo từng quái (`byMob`).

- Chỉ tính trận thắng có bốc đồ rơi (`rolled`). Database gom theo (quái, % tỉ lệ rơi, % Xu khóa): số trận, mỗi món tổng số lượng, tổng bình phương số lượng mỗi trận, số trận có món (`drop_stats`).
- **Kỳ vọng** mỗi món mỗi trận (`ground::per_item`, cùng luật với `roll_with`) tính với % sự kiện lúc trận diễn ra, rồi lấy trung bình theo số trận của từng nhóm. Đổi cấu hình giữa chừng thì so với bản đang chạy.
- **Thật** = tổng ÷ số trận; khoảng tin cậy 95% xấp xỉ chuẩn (`±1,96·√(phương sai/n)`). `ok` khi kỳ vọng nằm trong khoảng, hay dưới 30 trận (chưa đủ để kết luận), hay chưa trận nào ra món mà kỳ vọng cả kỳ ≤ 3 món. So nhiều món cùng lúc thì vài món lệch ngẫu nhiên là thường (mỗi món 5%): nhìn mức lệch và số trận trước khi sửa bảng.
- `data`: `{days, since, battles, byBand: [{levels, mob: null, name, battles, items: [{item, name, actual, low, high, expected, hits, ok}]}], byMob: [... mob: mã], recorder}`.

## Endpoint

Mọi đường dẫn dưới `/api/v1/admin`; bảng dưới chỉ ghi phần `data`. Kiểu đầy đủ của từng trường: Swagger UI hay [admin-openapi.json](../admin-openapi.json) (sinh từ code, test `the_openapi_file_lists_every_route_and_is_up_to_date` báo khi file cũ; cập nhật bằng `UPDATE_OPENAPI=1 cargo test -p game-admin openapi`).

### Đăng nhập

| | Request | `data` |
|---|---|---|
| `POST /auth/login` | `{username, password}` (tên không phân biệt hoa thường) | `{accessToken, tokenType, expiresIn, expiresAt, username}` + `Set-Cookie: cllt_refresh=…`; 401 `Sai tên đăng nhập hoặc mật khẩu` hay `Tài khoản quản trị đã bị khoá`; 429 |
| `POST /auth/refresh` | cookie `cllt_refresh` | như đăng nhập (access token mới, cookie mới; trong 30 giây sau khi token đã đổi thì không có cookie); 401 `Phiên đăng nhập đã hết, đăng nhập lại` và cookie `Max-Age=0` |
| `POST /auth/logout` | cookie `cllt_refresh` | `{ok}`, huỷ lần đăng nhập, cookie `Max-Age=0` |
| `GET /auth/me` | | `{actor, username, expiresAt}` (hết hạn access token) |
| `POST /auth/password` | `{current, new}` | đổi mật khẩu của mình: 400 khi sai mật khẩu đang dùng, mới trùng cũ hay sai dạng; 429 như đăng nhập. Xong thì huỷ mọi lần đăng nhập khác của tài khoản (giữ lần đang dùng) và trả access token mới (token cũ hết dùng vì `pwd` khác): `{closedSessions, token: {accessToken, …}}`. Lịch sử chỉ ghi `closedSessions` |

### Xem

| | `data` |
|---|---|
| `GET /metrics?days=` | [Số liệu vận hành](#số-liệu-vận-hành) |
| `GET /dashboard/overview` | `{protocol, uptimeSecs, online, store ("bộ nhớ" hay "PostgreSQL"), maps, npcs, quests, items, mobs, sessions, now}` |
| `GET /maps` | mỗi bản đồ `{id, name, width, height, players: [{id, name, level, x, y, battle}]}` |
| `GET /players?q=&minLevel=&maxLevel=&map=&online=&sort=&limit=&offset=` | trang `{id, name, level, map, mapName, username, online}`; `q` tiền tố tên đăng nhập hay tên nhân vật, không phân biệt hoa thường (rỗng là mọi người, tối đa 50 ký tự); `map` là bản đồ đã lưu; `online` `true`/`false` (theo người đang trong game lúc hỏi); `sort` `id` (mặc định), `level` (cấp cao trước), `-level`. 400 khi cấp từ > cấp tới hay `sort` lạ |
| `GET /players/{id}` | `{character, online, live, stats, bag, equipment, skills, quests, daily, welfare, unreadMail, account}`. `stats` là `stats::of` (tiềm năng gồm đồ, tấn công, phòng thủ, chính xác, né, chí mạng, HP tối đa); mỗi món có `lines: [{stat, base, plus}]` (`gear::lines`: gốc theo mã bốc và phẩm chất, cộng cường hoá); `live` là vị trí đang đứng khi online (chưa lưu); `account` đã che. 404 khi không có |
| `GET /quests/stuck` | `[{questId, name, step, stepText, players}]`, nhiều người trước; chỉ các bước chưa xong; bước bằng số bước là `Xong các bước, chờ nhận thưởng` |
| `GET /logs?action=&actor=&target=&ok=&from=&to=&limit=&offset=` | trang lịch sử `{id, at, actor, action, target, request, result, ok}`, mới nhất trước; `limit` tối đa 200. `action`, `actor` là tiền tố (`player.`, `config.shops.`, `session:`), `target` đúng nguyên văn (`character:12`), `ok` `true`/`false`, `from ≤ at < to` (ms Unix). 400 khi chuỗi quá 100 ký tự hay `from ≥ to` |
| `GET /items?q=` | tối đa 50 `{id, name, kind, stack, level, rollable, sell, gender}`; theo mã đúng hay tên có chứa (không phân biệt hoa thường). `sell` là giá cửa hàng mua lại (Xu), `gender` 0 nam, 1 nữ, null cho mọi người |
| `GET /items?ids=1,2` | các món theo mã (tối đa 200 mã, mã không có thì bỏ), cùng dạng; để hiện tên trong bảng cấu hình. Mã 40, 41, 42 trả thêm dòng tiền `{id, name: "Xu" / "Xu khóa" / "Lượng", kind: "Tiền", stack: 1, level: 0, rollable: false, sell: 0, gender: null}` (chỉ khi hỏi theo `ids`; ô tìm `q` không ra tiền) |
| `GET /mobs` | mọi quái `{id, name, level, element, hp, boss}` (cho Mô phỏng trận) |
| `GET /market/listings?item=&seller=&minPrice=&maxPrice=&expired=&sort=&limit=&offset=` | trang tin đang bán (cả tin hết hạn chưa trả về): `{id, item, price, sellerId, seller, listedAt, expiresAt, expired}`. `seller` tiền tố tên người bán, `expired` `true` chỉ tin đã hết hạn chưa trả về; `sort` `new` (mặc định, mới nhất trước), `price` (rẻ trước), `-price`. 400 khi giá từ > giá tới hay `sort` lạ |
| `GET /bosses` | `[{spawn, name, map, mapName, phase (waiting, open, killed, escaped), session, hp, maxHp, fighting, players, started, endsAt, nextOpen, daily, openMins}]` |
| `GET /events` | `{base, effective, schedule, xuKhoaDefault, min, max, version, now}`: xem [Sự kiện](#sự-kiện) |

### Lệnh

Đường dẫn theo cách của ola: sửa một phần là `PATCH`, việc không phải tạo/sửa/xoá là `POST /<tài nguyên>/{id}/<việc>` (như `POST /megaphones/:id/remove` của ola).

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `POST /players/{id}/kick` | `{}` | 409 `Người chơi không online`; 409 khi chưa rời game kịp | `{kicked: true}` |
| `PATCH /players/{id}` | `{level?, map?, x?, y?, quest?: {id, step, progress}, xu?, xuKhoa?, luong?, kick?}` | cần ít nhất một trường; cấp 1–cấp tối đa của bảng EXP; đổi bản đồ thì cần cả x, y trong bản đồ; toạ độ được thả xuống chỗ đứng được (`land`) và lần vào game kế tiếp đứng đúng chỗ đó, không rơi từ mép trên ([vào bản đồ](movement.md#đáy-bản-đồ-vào-bản-đồ)); nhiệm vụ có thật, bước 0–số bước, tiến độ ≤ số cần của bước. Tăng cấp cộng điểm tiềm năng và điểm kỹ năng như lên cấp thường, EXP về 0, hồi đầy HP; hạ cấp không trả lại điểm đã cộng. Online: xem trên | `{before, after, kicked}` (cấp, EXP, vị trí, tiền, nhiệm vụ đã sửa) |
| `POST /players/{id}/items` | `{item, qty, locked (mặc định true), plus, element, quality, kick?}` | món có thật; số lượng 1–999; `plus` 0–16, `element` 0, 1 Hỏa, 2 Lôi, 4 Thủy, `quality` 0–3, ba trường này chỉ cho trang bị; 409 khi túi không đủ ô. Xem [Túi đồ](#túi-đồ) | `{slots: [món như trong túi], free, kicked}` (`slots` là các ô đã đổi, `free` là ô trống còn lại) |
| `POST /players/{id}/items/remove` | `{place: "bag" hay "worn", slot, item, qty?, kick?}` | `slot` của túi tính từ 0; 404 khi ô trống; 409 khi mã ở ô khác `item`; `qty` 1–số đang có (không có là cả ô), đồ đang mặc chỉ bỏ cả món | `{removed, left, kicked}` (`removed` là phần đã bỏ, `left` số còn lại trong ô) |
| `POST /accounts/{username}/lock` | `{untilMs: số hay null (vĩnh viễn), reason}` | `untilMs` sau bây giờ; lý do 1–200 ký tự; 404 khi không có tài khoản. Đang online thì đẩy ra với câu khoá | `{account, kicked}` |
| `POST /accounts/{username}/unlock` | `{}` | 404 khi không có | `{unlocked: true}` |
| `POST /accounts/{username}/password` | `{password?: chuỗi hay null}` | 6–50 ký tự (400); bỏ trống là server tạo; 404 khi không có tài khoản. Đang online thì đẩy ra ([Đặt lại mật khẩu](#đặt-lại-mật-khẩu-người-chơi)) | `{username, password (chỉ khi server tạo), kicked}` |
| `POST /mails` | `{to: [id] hay "all", title, body, xu, xuKhoa, luong, items: [{item, qty, locked (mặc định true)}], dedupKey}` | tiêu đề 1–100 ký tự, nội dung ≤ 1000 (`mail::TITLE_MAX`, `BODY_MAX`); ≤ 20 món (`ITEMS_MAX`); món có thật, số lượng 1–min(xếp chồng, 999); mỗi loại tiền ≤ 1.000.000.000; `dedupKey` 1–64 ký tự `A–Z a–z 0–9 - _ : .`; danh sách ≤ 200 người và mọi mã phải có thật; `"all"` là mọi nhân vật (đọc theo trang 100). Trang bị bốc chỉ số được thì mỗi người nhận một mã bốc riêng | `{recipients, sent, duplicate, online, dedupKey}` |
| `POST /announcements` | `{text}` | rỗng thì 400; dài quá 120 ký tự thì game cắt | `{recipients, maxChars}` |
| `POST /market/listings/{id}/remove` | `{}` | 404 `Tin không còn trên Chợ trời`. Tin chuyển trạng thái 4 (quản trị viên gỡ), món về hòm thư người bán (thư `Chợ trời: vật phẩm bị gỡ`, khoá `market-remove:<id>`), người bán online nhận MailNew | `{listing, mailed}` |
| `POST /bosses/{spawn}/start` | `{}` | 404 khi không có boss; 409 `Boss đang mở rồi`. Đặt lúc mở tới bây giờ; việc chạy nền boss (mỗi 100 ms) mở phiên và báo cả server như lúc tới giờ. Phiên kéo dài `openMins`; sau đó lịch thường chạy lại | `{spawn, queued: true}` |
| `POST /world/validate` | `{}` | đọc lại file world.toml server đang chạy và chạy mọi phép kiểm như lúc khởi động; **không** nạp vào server. 409 khi server dùng dữ liệu đi kèm (không có đường dẫn) | `{path, ok, problems: [..]}` |

### Sự kiện

Hệ số của cả server, lưu trong `config_versions` (mục `events`), còn sau khi khởi động lại:

- **Mức gốc** `{xuKhoaPercent, expPercent, dropPercent}`: dùng khi không có sự kiện nào trong giờ. Mặc định Xu khóa là `[ground] xu_khoa_percent` của world.toml, hai cái kia 100.
- **Lịch**: tối đa 100 sự kiện `{id, name, startMs, endMs, xuKhoaPercent?, expPercent?, dropPercent?}`; tên 1–50 ký tự, kết thúc sau bắt đầu, dài tối đa 31 ngày, cần ít nhất một hệ số. Trống là không đổi mục đó.
- **Đang áp dụng** = lớn nhất của mức gốc và các sự kiện đang trong giờ, từng mục riêng (không cộng dồn: hai sự kiện Xu khóa ×2 và ×3 chồng giờ là ×3).
- Mọi hệ số 1–1000 (%). `xuKhoaPercent` nhân mỗi đống Xu khóa; `expPercent` nhân EXP thắng trận sau mọi luật khác, kể cả x2 của Tăng Kinh Nghiệm (`apply_result_with`); `dropPercent` nhân tỉ lệ của mỗi dòng rơi (chặn ở 100%), trừ dòng chỉ có Xu khóa, không đổi số lần bốc ngẫu nhiên (`ground::Rates`).
- Việc chạy nền (`tasks/events.rs`) xem lịch mỗi 30 giây; sự kiện bắt đầu thì báo cả server `Sự kiện <tên>: Xu khóa ×2, EXP ×1,5 tới HH:mm dd/MM/yyyy` (giờ Việt Nam), hết giờ thì `Sự kiện <tên> đã kết thúc`, bị xoá lúc đang chạy thì `Một sự kiện đã kết thúc`. Thêm, sửa, xoá qua API thì báo ngay.

| | Request | Luật, lỗi | `data` |
|---|---|---|---|
| `GET /events` | | | `{base, effective, schedule: [{…, status (active, upcoming, past), summary ("Xu khóa ×2, EXP ×1,5")}], xuKhoaDefault, min, max, version, now}`; lịch theo lúc bắt đầu |
| `PUT /events` | `{xuKhoaPercent?, expPercent?, dropPercent?, version?}` | trống thì giữ; 400 ngoài 1–1000; 409 `version` cũ | như `GET` |
| `POST /events/schedule` | `{name, startMs, endMs, xuKhoaPercent?, expPercent?, dropPercent?, version?}` | 400 với `details.problems` | như `GET` |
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

## Test

- `crates/admin/src/tests.rs` (router qua `tower::ServiceExt::oneshot`, `MemoryStore`): thiếu đăng nhập, Basic, token rác, ký bằng khoá khác, `alg: none`, sai tên/mã/mốc mật khẩu, hết hạn, sai `iss` đều 401; ký và kiểm JWT (sửa một ký tự là hỏng); đăng nhập trả Bearer và cookie refresh HttpOnly, SameSite=Strict, Path `/auth`, 7 ngày, `Secure` sau HTTPS; ghi bằng Bearer không cần `X-Admin`; làm mới đổi cookie, token cũ trong 30 giây không ra cookie, quá 30 giây thì huỷ cả lần đăng nhập (đồng hồ giả); access token hết sau 15 phút, refresh token sau 7 ngày; đăng xuất huỷ cả lần đăng nhập; mỗi tài khoản 10 lần đăng nhập, bỏ lần cũ nhất; sai 5 lần với cùng tên thì tên đó 429, tên khác không; tài khoản quản trị (tạo, trùng 409, sai dạng 400, khoá làm hết dùng cả access lẫn refresh token, không tự khoá, mở lại, đặt lại mật khẩu huỷ lần đăng nhập và token cũ, không đặt lại cho mình, đổi mật khẩu của mình huỷ lần đăng nhập khác, trả token mới, token cũ hết dùng, lịch sử đúng tên và không có mật khẩu hay token), tài khoản đầu tiên chỉ tạo khi bảng trống, băm có muối; giao diện `/`, `/players/1` trả `index.html`, `/api/v1/admin/khong-co` 404 JSON; envelope (traceId UUID v4, header `X-Trace-Id`, lỗi 401 và 405 cũng bọc); Swagger UI và `doc.json` (tắt được); file OpenAPI có đủ 72 thao tác, mỗi thao tác có 200, 500, 401 (trừ đăng xuất), chỉ đăng nhập, làm mới, đăng xuất không cần access token và khớp `docs/admin-openapi.json`; cấu hình (tài khoản đầu tiên thiếu một biến, mật khẩu ngắn, tên sai dạng, không in mật khẩu; `GAME_ADMIN_JWT_SECRET` ngắn hơn 32 ký tự, không in khoá), địa chỉ ngoài loopback; tìm, đọc, gửi thư (cùng khoá không gửi hai lần), sửa, khoá, lịch sử; báo cáo người chơi (mới nhất trước, báo lại tăng số lần); đặt lại mật khẩu người chơi (server tạo 10 ký tự đúng bảng chữ, mỗi lần khác, tự nhập không trả lại, sai độ dài 400 không đổi, không có 404, lịch sử không có mật khẩu); số liệu vận hành (ngày vào game, đăng ký, đỉnh online cả mẫu ngoài 48 giờ, giờ max/avg, giữ chân D1/D7/D30 và `null` khi chưa tới, `days` kẹp 1–90); vật phẩm, Chợ trời, boss, sự kiện, kiểm world.toml, mô phỏng; cấu hình (thử trước không lưu, lỗi có `details.problems`, `version` cũ 409, về mặc định, lịch sử, quay lại bản cũ, bản lưu lỗi thì khởi động bằng mặc định), xem trước đồ rơi, cảnh báo giá cửa hàng; sự kiện (mức gốc lưu được, lịch trong giờ lấy số lớn nhất, giờ sai 400, khởi động lại vẫn còn); lịch sử trận và đồ (trang, lọc nguồn, nguồn sai 400, nhân vật không có 404), thống kê rơi (3.000 trận bốc bằng `roll_with` khớp kỳ vọng trong 4 sai số chuẩn, quái không bao giờ ra gì thì lệch, trận thua và trận cũ không tính, lọc quái, `days` sai 400), biểu đồ theo cấp, Xuất TOML; lọc và sắp xếp người chơi, tin Chợ trời, lịch sử thao tác (khoảng sai 400, không phân biệt hoa thường); boss bản đồ (thử trước, khu ≥ 100, `count` lớn hơn số khu, trường lạ, spawn không có 404, lưu có hiệu lực ngay, `version` cũ 409, `hp: null`, Ra ngay khi đủ con 409 và sau khi hạ một con thì ra luôn, tắt thì biến mất, lịch sử, về mặc định).
- `crates/server/src/accounts/tests.rs`: đăng nhập tài khoản khoá, câu báo, hết hạn thì vào được.
- `crates/core/src/tuning/tests.rs`: áp bản sửa, khác biệt theo mã (boss bản đồ theo `spawn`), cảnh báo giá chỉ cho dòng đã sửa, boss bản đồ sai bị từ chối. `crates/core/src/boss/map/tests.rs`: `respawn_now` cho con đã chết ra ở lần đồng bộ sau. `crates/core/src/ground/tests.rs`: `dropPercent` không đổi số lần bốc, kỳ vọng khớp bảng. `crates/server/src/events/tests.rs`: lấy số lớn nhất, báo bắt đầu và kết thúc, luật lịch.
- `crates/core/src/sim/tests.rs`: cùng seed cùng kết quả, cấp cao thắng nhiều hơn, nước chọn hợp lệ, dừng sớm.
- `tests/admin_http.rs` (cổng game và cổng admin thật, HTTP/1.1 viết tay, cả PostgreSQL khi có `TEST_DATABASE_URL`): thư tới người online nhận MailNew ngay; lọc người chơi (cấp, bản đồ, online, sắp xếp), lịch sử thao tác (lệnh, đối tượng, kết quả, thời gian), Chợ trời (mọi tham số) chạy SQL thật; sửa khi online 409; lệnh không qua kiểm (toạ độ ngoài bản đồ, túi đầy, ô trống) có `kick` thì lỗi mà người chơi vẫn online; với `kick` thì client nhận Kicked và database có giá trị mới; khoá thì bị đẩy ra, đăng nhập lại bị từ chối với câu khoá, mở khoá thì vào được; khoá lúc đã đăng nhập mà chưa vào game thì EnterGame bị từ chối; tìm, nhiệm vụ kẹt, Chợ trời; lịch sử có đủ các dòng.
- `tests/metrics_tcp.rs`: đăng ký và đăng nhập qua cổng game ghi ngày (một người một lần mỗi ngày); chơi qua nửa đêm tính cho ngày mới; đặt lại mật khẩu chặn EnterGame của phiên đăng nhập trước đó; ngày vào game, đăng ký, giữ chân D1/D7/D30, mẫu online (ghi đè cùng mốc, xoá mẫu cũ hơn 90 ngày) cùng một luồng trên `MemoryStore` và PostgreSQL (`TEST_DATABASE_URL`, ngày và mốc riêng mỗi lần chạy); `set_password` trên PostgreSQL.
- `tests/admin_jwt_http.rs` (cổng admin thật, HTTP/1.1 viết tay, bộ nhớ và PostgreSQL khi có `TEST_DATABASE_URL`): đăng nhập trả Bearer và cookie refresh, ghi bằng Bearer, Basic 401; làm mới đổi cookie, token cũ trong 30 giây chỉ ra access token; token đã đổi từ lâu bị dùng lại thì xoá cả lần đăng nhập (SQL thật); đăng xuất; tài khoản thứ 11 lần đăng nhập bỏ lần cũ nhất, đếm lần đăng nhập còn sống; khoá tài khoản thì access và refresh token hết dùng, mở khoá lại access token cũ vẫn hết dùng (`ep`); `bearer`/`BEARER` như `Bearer`; lỗi ngoài handler (`/api/v1/admin/`, `/players/` 404 JSON khi có giao diện, 405 và 413 câu tiếng Việt), trường lạ trong thân 400, mô phỏng gửi cả `characterId` lẫn `player` 400, `/items?ids=40,41,42` ra tên tiền; xoá tài khoản thì xoá refresh token.
- `tests/admin_config_http.rs` (cổng game và cổng admin thật, cả PostgreSQL): admin thêm dòng rơi thì trận sau rơi theo bảng mới, dựng lại server vẫn còn; đổi giá lúc người chơi đang mở cửa hàng thì lần mua đó bị từ chối kèm cửa hàng mới, mua lại theo giá mới; EXP ×2 ở mức gốc thì người chơi mới thắng cùng quái nhận gấp đôi EXP và Xu khóa; thắng một trận rồi nhặt Xu khóa thì có dòng trận (món rơi, `rolled`, % sự kiện) và dòng đồ nguồn `pickup` với số dư đúng, admin sửa tiền thì có dòng `admin`, thống kê rơi có trận đó. Admin tắt Thủ Lĩnh Sơn Tặc qua `PATCH /map-bosses/34` thì người đứng trong khu nhận ngay gói Mobs báo boss không còn (trạng thái 2), dựng lại server vẫn tắt, về mặc định thì boss ra lại. Cuối mỗi test đưa cấu hình về mặc định (database dùng chung).
- `crates/core/src/history/tests.rs`: không đổi thì không có dòng; tiền và chồng món; mặc đồ không ra dòng; nâng cấp ra một dòng mất, một dòng được. `crates/server/src/history.rs`: hàng đợi đầy thì đếm dòng bỏ; mọi mã gói có nguồn trong danh sách.
