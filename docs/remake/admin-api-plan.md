# Plan: API và trang quản trị cho game-server

> Đã làm xong 30/11. Sau đó API đổi sang quy ước của ola (`/api/v1/admin`, envelope, camelCase, `limit`/`offset`, Swagger); đường dẫn và tên trường dưới đây là bản kế hoạch cũ. Bản đúng: [game-server/docs/rules/admin.md](../../game-server/docs/rules/admin.md).

Viết 30/11 cho một phiên làm việc khác. Đọc hết file này trước khi sửa code.

## Mục tiêu

Hai phần, làm cùng một plan:

1. **API HTTP + JSON nằm trong `game-server/`**: cùng tiến trình với game, cổng riêng. API dùng chung database, người
   đang online, dữ liệu thế giới và lịch boss với game, và mọi thao tác sửa đi qua đúng luật và transaction mà game
   đang dùng.
2. **Trang quản trị trong thư mục mới `admin/`** ở gốc repo: React + TypeScript + Vite. Bản build (`admin/dist`) do
   chính game-server phát ra ở cổng admin, nên khi chạy thật chỉ có **một tiến trình, một địa chỉ** cho cả giao diện
   và API.

Không thuộc plan này: nối client Unity (`games/`), TLS, chia server (game chỉ có **một máy chủ**, không có chọn
server; giữ nguyên). Nhiều tài khoản admin có phân quyền và bỏ token: mục [Tài khoản quản trị](#tài-khoản-quản-trị-làm-sau)
(người dùng chốt 01/12, đã làm 01/12).

## Đọc trước

- `game-server/README.md`: cấu trúc workspace, mục "Thêm một tính năng mới" (10 bước, làm theo đúng thứ tự đó), bảng
  giao thức, mục "Chạy".
- `docs/remake/roadmap.md` mục 9–10 (quản trị, khoá tài khoản, lệnh GM).
- Code sẽ dùng tới:
  - `crates/server/src/session.rs`: `Shared` (store, catalog, presence, bosses, ground, clock, seed), `Conn`,
    `leave_game` (lưu vị trí, HP lúc rời game).
  - `crates/server/src/presence/mod.rs`: `online()`, `on_map()`, `is_online()`, `announce()`, `send_to()`, cơ chế
    đẩy kết nối cũ ra (`KICK_OTHER`, `KICK_WAIT`).
  - `crates/server/src/net.rs` (`serve`, các việc chạy nền `tasks/`), `crates/server/src/main.rs` (biến môi trường
    `GAME_*`, chỉ cho nghe loopback).
  - `crates/storage/src/store.rs` (`Store`, `update_player` một transaction giữ khoá dòng nhân vật), `mail.rs`,
    `market.rs`, `memory/`, `postgres/`, migration mới nhất là `0017_item_rolls.sql`.
  - `crates/core/src/stats` (chỉ số tính từ cấp, điểm, đồ), `gear` (dòng chỉ số từng món), `quests`, `mail`, `market`,
    `battle` (luật trận, AI quái), `boss`.
  - `crates/server/src/tasks/boss.rs` (lịch boss, `Bosses`).
- Cho `admin/`: `app/desktop/` (`package.json`, `vite.config.ts`, `tsconfig*.json`, `src/`) làm mẫu về phiên bản thư
  viện, cấu trúc thư mục, màu và kiểu chữ.

## Thiết kế

### Chỗ đặt và cách chạy

- Module mới `crates/server/src/admin/` (cần các phần `pub(crate)` của `Shared`, `presence`, nên để trong crate
  server, không tách crate).
- Thư viện: `axum` 0.8 và `tower-http` 0.6 (feature `fs`, để phát `admin/dist`; app desktop đã dùng 0.6), thêm vào
  `[workspace.dependencies]` ở `game-server/Cargo.toml`; `serde_json` đã có. Không thêm thư viện client HTTP chỉ để
  test nếu tránh được (xem mục Test).
- Chạy cùng tiến trình, cổng riêng:
  - `GAME_ADMIN_ADDR` (ví dụ `127.0.0.1:7780`): không đặt thì **không mở** API. Địa chỉ không phải loopback thì
    thoát như `GAME_SERVER_ADDR` (chưa có TLS).
  - `GAME_ADMIN_TOKEN`: bắt buộc khi có `GAME_ADMIN_ADDR`, ít nhất 32 ký tự. Không có hay ngắn quá thì server
    không chạy và báo rõ.
  - `GAME_ADMIN_UI` (ví dụ `admin/dist`): thư mục giao diện đã build. Không đặt thì chỉ có API. Đặt mà thư mục không
    có `index.html` thì server không chạy và báo rõ.
- `main.rs` mở listener rồi `tokio::spawn(game_server::admin::serve(listener, shared.clone(), ui_dir))` cạnh `serve`
  của game.
- Mọi đường dẫn API dưới `/admin/v1/`. Trả JSON; lỗi là `{"error": "câu tiếng Việt"}` với mã 400, 401, 404, 409, 422,
  429, 500.
- Dùng từ máy khác: vẫn chỉ nghe loopback; mở bằng đường hầm SSH (`ssh -L 7780:127.0.0.1:7780 <máy chủ>`) rồi vào
  `http://127.0.0.1:7780` trên máy mình. Ghi vào `admin.md`.

### Phát giao diện từ game-server

- Router admin gồm hai phần, API được ưu tiên:
  - `/admin/v1/*`: API (mục dưới). Đường dẫn `/admin/v1/...` không có thì 404 JSON, **không** rơi xuống giao diện.
  - Mọi đường dẫn còn lại: `tower_http::services::ServeDir::new(ui_dir)` với
    `.not_found_service(ServeFile::new(ui_dir/index.html))`, để tải lại trang ở `#/...` hay đường dẫn con vẫn ra
    trang.
- Phát tĩnh không cần đăng nhập (chỉ là HTML/JS đã build, không có dữ liệu); mọi dữ liệu đi qua API có kiểm phiên.
- Header cho phần tĩnh: `Cache-Control: no-cache` cho `index.html`; file trong `assets/` (Vite gắn hash vào tên) cho
  phép cache lâu. Thêm `Content-Security-Policy: default-src 'self'; img-src 'self' data:; style-src 'self'
  'unsafe-inline'` và `X-Frame-Options: DENY` cho mọi phản hồi của cổng admin.
- Không nhúng `admin/dist` vào file chạy (không thêm `include_dir`/`rust-embed`): build giao diện là bước riêng, server
  chỉ đọc thư mục.

### Bảo mật

> Mục này là bản đã làm (một token chung). Người dùng đã chốt bỏ token, chuyển sang tên đăng nhập và mật khẩu cho từng
> admin: xem [Tài khoản quản trị](#tài-khoản-quản-trị-làm-sau). Đường dẫn thật hiện là `/api/v1/admin/...` (quy ước ola).

- Hai cách xác thực, middleware nhận một trong hai:
  - **Token** cho script và test: header `Authorization: Bearer <token>`.
  - **Phiên cookie** cho trang quản trị: `POST /admin/v1/login {"token": "..."}` đúng token thì server tạo mã phiên
    ngẫu nhiên 32 byte (hex), giữ trong bộ nhớ (`Mutex<HashMap<mã, hết hạn>>` trong state của router admin, không
    lưu database; khởi động lại server thì phải đăng nhập lại), và trả
    `Set-Cookie: cllt_admin=<mã>; HttpOnly; SameSite=Strict; Path=/admin/v1; Max-Age=28800` (8 giờ, chưa có `Secure`
    vì chưa có TLS; thêm khi có TLS). Token **không** nằm trong trình duyệt sau bước này.
  - `POST /admin/v1/logout` xoá phiên và cookie; `GET /admin/v1/session` trả `{ok: true, expires_at}` hay 401 (giao
    diện dùng để biết đã đăng nhập chưa).
  - Phiên hết hạn bị dọn khi kiểm (không cần việc chạy nền); tối đa 32 phiên, quá thì bỏ phiên cũ nhất.
- So token bằng `subtle::ConstantTimeEq` (đã có trong workspace). Sai hay thiếu thì 401, không nói lý do chi tiết.
  Đăng nhập sai 5 lần trong một phút thì `POST /login` trả 429 tới hết phút đó.
- Chống CSRF: ngoài `SameSite=Strict`, mọi request **ghi** (POST, PUT, DELETE) đi bằng cookie phải có header
  `X-Admin: 1` (form của trang lạ không gửi được header này); thiếu thì 403. Request dùng Bearer không cần.
- Không bao giờ ghi token, mã phiên, mật khẩu, hash mật khẩu vào log hay vào JSON trả về. Đọc tài khoản chỉ trả tên
  đăng nhập, họ tên, ngày sinh, số điện thoại **che bớt** (giữ 3 số cuối), cờ khoá.
- Giới hạn: thân request tối đa 64 KB (nay 256 KB: game-server/docs/rules/admin.md); tối đa ~20 request/giây cho cả API (dùng lại ý tưởng của `limits/` nếu tiện;
  phần tĩnh không tính).
- Không bật CORS: khi phát triển, Vite chuyển `/admin/v1` sang game-server (mục `admin/`), khi chạy thật cùng gốc.
- Mọi lệnh **ghi** đều vào bảng lịch sử (mục dưới), kể cả khi bị từ chối. `actor` là `"token"` hay
  `"session:<8 ký tự đầu của sha256(mã phiên)>"` (không ghi mã phiên thật).

### Lịch sử thao tác và khoá tài khoản (migration `0018_admin.sql`)

```sql
CREATE TABLE admin_audit (
    id      BIGSERIAL PRIMARY KEY,
    at      BIGINT NOT NULL,            -- ms Unix
    actor   TEXT   NOT NULL,            -- "token", "session:<hash ngắn>"; sau này tên admin
    action  TEXT   NOT NULL,            -- "mail.send", "player.kick", "player.lock", ...
    target  TEXT,                       -- "character:123", "account:abc", "listing:9"
    request JSONB  NOT NULL,            -- thân request đã bỏ trường nhạy cảm
    result  JSONB,                      -- trước / sau, hay lỗi
    ok      BOOLEAN NOT NULL
);
ALTER TABLE accounts
    ADD COLUMN locked_until BIGINT,     -- NULL: không khoá; ms Unix; i64::MAX: vĩnh viễn
    ADD COLUMN lock_reason  TEXT;
```

- `Account` (core `model`) thêm `locked_until: Option<u64>`, `lock_reason: Option<String>`.
- Đăng nhập: tài khoản đang khoá thì LoginResult `u8 0` với câu "Tài khoản đã bị khoá tới HH:mm dd/MM/yyyy. Lý do: …"
  (project đặt; giờ Việt Nam như `rules::Date`). Thêm test vào `tests/tcp.rs`.
- Trait mới `AdminStore` (`crates/storage/src/admin.rs`), cài cho `MemoryStore` và `PgStore`, thêm vào ràng buộc
  của `Store`:
  - `audit(entry)`, `audit_list(before_id, limit)`;
  - `search(query, page)`: tìm theo tên đăng nhập hay tên nhân vật (không phân biệt hoa thường, tiền tố), mỗi trang
    50, trả mã nhân vật, tên, cấp, bản đồ, tên đăng nhập;
  - `player(character_id) -> Option<(Account, Player)>`: đọc đủ (nhân vật, túi, trang bị, kỹ năng, nhiệm vụ,
    hằng ngày, Phúc lợi);
  - `lock(username, until, reason)`, `unlock(username)`;
  - `quest_steps()`: số nhân vật đang ở mỗi `(nhiệm vụ, bước)` chưa xong (để xem kẹt ở đâu).

### Sửa người đang online

Kết nối giữ vị trí, HP chưa lưu (`Conn.pos`, `leave_game`) và client không biết khi database đổi sau lưng nó. Quy
tắc:

- **Thư** (tặng đồ, tiền): luôn được, kể cả khi online. Dùng `insert_mail` với khoá chống trùng do admin gửi kèm
  (`dedup_key`, `NewMail::with_key`), rồi đẩy MailNew / MailUnread cho người online bằng
  `handlers::mail::push(shared, to, &mail)` (như thư Chợ trời, quà boss). Đây là cách mặc định để tặng đồ.
- **Sửa thẳng** nhân vật (cấp, vị trí, tiến độ nhiệm vụ, tiền): chỉ khi **offline**. Online thì 409 "Người chơi
  đang online", trừ khi request có `"kick": true`: khi đó đẩy ra bằng cơ chế của presence (Kicked "Bị quản trị
  viên đẩy ra khỏi game", project đặt), chờ kết nối rời game xong (`leave_game` đã lưu), rồi mới `update_player`.
- **Đẩy ra** và **khoá** tài khoản: khoá thì cũng đẩy ra nếu đang online.

### Trang quản trị (`admin/`)

- Thư mục mới ở gốc repo, ngang hàng `app/`, `game-server/`, `games/`. Phiên bản thư viện **giống `app/desktop`**:
  `react`/`react-dom` 19, `vite` 8, `typescript` 6, `@vitejs/plugin-react` 6. Không thêm thư viện router, state hay UI
  kit: điều hướng bằng hash (`#/players/123`), dữ liệu bằng `fetch` + `useState`/`useEffect`.
- Cấu trúc:

  ```
  admin/
    package.json        scripts: dev, build (tsc -b && vite build), preview, sample
    vite.config.ts      server.proxy: { '/admin/v1': 'http://127.0.0.1:7780' }, build.outDir: 'dist'
    tsconfig.json, tsconfig.node.json, index.html, README.md
    src/
      main.tsx, App.tsx          khung: thanh bên (các màn), đầu trang (trạng thái server, Đăng xuất), nội dung
      api/client.ts              fetch có credentials 'same-origin', thêm X-Admin: 1 cho request ghi, đọc {error},
                                 401 thì về màn Đăng nhập
      api/types.ts               kiểu TS khớp JSON của API (viết tay, cùng tên trường với struct serde bên Rust)
      api/sample.ts              dữ liệu mẫu cho `npm run sample` (xem mà không cần server)
      views/                     Login, Overview, Players, Player, Mail, Moderation, Market, Bosses, Events,
                                 Audit, Sim
      components/                bảng, ô tìm, hộp xác nhận, nhãn trạng thái, dòng chỉ số món
      styles.css                 biến màu và kiểu chữ chép từ app/desktop
  ```
- `.gitignore` thêm `admin/node_modules/` và `admin/dist/` (không commit bản build).
- Giao diện:
  - Tiếng Việt, có dấu, cùng tên gọi với game (Xu, Xu khóa, Lượng, Chợ trời, Pháp sư...).
  - Kiểu bảng điều khiển dày thông tin: bảng có sắp xếp, ô tìm, phân trang theo API; rộng 1280 trở lên hiện thanh bên,
    hẹp hơn thì thanh bên gập thành nút.
  - Lệnh nguy hiểm (đẩy ra, khoá, sửa nhân vật, gỡ tin Chợ trời, gửi thư cho "all", gọi boss) luôn có hộp xác nhận
    ghi rõ sẽ làm gì với ai; gửi thư cho "all" phải gõ lại số người nhận.
  - Mỗi lệnh xong thì hiện kết quả từ API (không đoán trước), lỗi hiện câu `error` cạnh nút.
  - Tự làm mới: Tổng quan và Bản đồ mỗi 5 giây khi tab đang mở; các màn khác chỉ làm mới khi bấm.
- `npm run sample`: chạy Vite với `VITE_SAMPLE=1`, `client.ts` trả dữ liệu trong `sample.ts` thay vì gọi server, để
  chụp xem giao diện khi không có game-server.

### Các nhóm API và màn hình

Giai đoạn theo thứ tự; mỗi giai đoạn chạy `cargo test` được và có tài liệu. Từ giai đoạn 3, mỗi giai đoạn làm cả API
lẫn màn hình của nó.

**Giai đoạn 1: khung API**
- `GET /admin/v1/status`: phiên bản giao thức, thời gian chạy, số người online, kiểu lưu (bộ nhớ hay PostgreSQL),
  số bản đồ, NPC, nhiệm vụ, vật phẩm.
- `POST /login`, `POST /logout`, `GET /session` (mục Bảo mật).
- Token, phiên cookie, `X-Admin`, lỗi JSON, giới hạn, lịch sử thao tác, `GAME_ADMIN_*` trong `main.rs` và README mục
  "Chạy".

**Giai đoạn 2: API xem**
- `GET /maps`: mỗi bản đồ tên, số người, danh sách người (mã, tên, cấp, đang đánh).
- `GET /players?q=&page=`: tìm.
- `GET /players/{id}`: nhân vật (cấp, EXP, HP, tiền ba loại, vị trí), chỉ số tính sẵn (`stats::of`), túi và trang
  bị kèm dòng chỉ số từng món (`gear::lines`), kỹ năng, nhiệm vụ (tên, bước, tiến độ), hằng ngày, Phúc lợi, số thư
  chưa đọc, đang online không, tài khoản (che như trên).
- `GET /quests/stuck`: `(nhiệm vụ, tên, bước, số người)`, sắp nhiều người trước.
- `GET /audit?before=&limit=`.

**Giai đoạn 3: khung `admin/` và các màn xem** (nối đầu tới cuối trước khi làm lệnh)
- Dựng `admin/` như mục trên; `GAME_ADMIN_UI` và `ServeDir` bên game-server.
- Màn hình:
  - **Đăng nhập**: một ô token (kiểu password) và nút Vào; sai thì câu lỗi, 429 thì "Thử lại sau 1 phút".
  - **Tổng quan**: thẻ số (online, thời gian chạy, kiểu lưu, số bản đồ/NPC/nhiệm vụ/vật phẩm) và bảng bản đồ (tên,
    số người); bấm một bản đồ thì mở danh sách người trên đó.
  - **Người chơi**: ô tìm (tên đăng nhập hay tên nhân vật), bảng kết quả, phân trang.
  - **Một người chơi**: đầu trang (tên, cấp, online hay không, bản đồ và toạ độ), các tab Chỉ số, Túi và trang bị
    (mỗi món kèm dòng chỉ số gốc + cường hoá, phẩm chất, hệ), Kỹ năng, Nhiệm vụ, Hằng ngày và Phúc lợi, Tài khoản
    (đã che).
  - **Nhiệm vụ kẹt**: bảng `(nhiệm vụ, bước, số người)`.
  - **Lịch sử thao tác**: bảng, tải thêm theo `before`.
- Từ giai đoạn này, chạy thật là: `npm run build` trong `admin/`, rồi chạy game-server với `GAME_ADMIN_ADDR`,
  `GAME_ADMIN_TOKEN`, `GAME_ADMIN_UI=../admin/dist`, mở `http://127.0.0.1:7780`.

**Giai đoạn 4: lệnh**
- `POST /players/{id}/kick`.
- `POST /accounts/{username}/lock` `{until_ms | null (vĩnh viễn), reason}`; `POST /accounts/{username}/unlock`.
- `POST /mail` `{to: [id] | "all", title, body, xu, xu_khoa, kim, items: [{item, qty, locked}], dedup_key}`:
  kiểm món có thật, số lượng 1–999, tối đa `mail::ITEMS_MAX` (20) món, tiêu đề ≤ `TITLE_MAX`, nội dung ≤ `BODY_MAX`
  (`crates/core/src/mail/mod.rs`). "all" gửi theo lô, mỗi người một khoá
  `dedup_key + ":" + id` để gửi lại không thành hai thư.
- `POST /announce` `{text}`: `presence.announce`.
- `POST /players/{id}/edit` `{level?, map?, x?, y?, quest?: {id, step, progress}, kick?}`: chỉ offline (xem trên);
  kiểm bản đồ, ô đứng được, cấp trong bảng EXP, nhiệm vụ và bước có thật.
- `GET /market?page=`, `DELETE /market/{listing}`: gỡ tin, trả món về hòm thư người bán như thu hồi
  (`market` của core và `MarketStore`).
- Màn hình:
  - **Gửi thư**: người nhận (chọn từ tìm kiếm, nhiều người, hay "Tất cả"), tiêu đề, nội dung, ba loại tiền, danh
    sách món (tìm vật phẩm theo tên trong dữ liệu thế giới, số lượng, khoá), `dedup_key` tự sinh và hiện ra để gửi
    lại an toàn. Đếm ký tự theo giới hạn của API.
  - **Thông báo**: một ô chữ và nút Gửi.
  - Trên màn **Một người chơi**: nút Đẩy ra, Khoá (thời hạn: 1 giờ, 1 ngày, 7 ngày, vĩnh viễn, tự chọn; lý do), Mở
    khoá, Sửa (cấp, bản đồ và toạ độ, nhiệm vụ; online thì hỏi có đẩy ra rồi sửa không).
  - **Chợ trời**: bảng tin đang bán (món, số lượng, giá, người bán, lúc đăng), nút Gỡ.
- Cần thêm cho màn Gửi thư: `GET /items?q=` (mã, tên, loại, xếp chồng) để tìm vật phẩm.

**Giai đoạn 5: boss và sự kiện**
- `GET /bosses`: lịch, trạng thái, máu, số người.
- `POST /bosses/{spawn}/start`: gọi boss ra ngay (đọc `tasks/boss.rs` để thêm hàm an toàn).
- Sự kiện chạy lúc server đang chạy: `Shared` thêm `events: Arc<Events>` với `AtomicU32 xu_khoa_percent` (mặc định
  lấy từ `[ground]`); `ground::roll` dùng giá trị này thay vì đọc thẳng catalog. `GET/PUT /events`.
- Nạp lại `world.toml`: giai đoạn này chỉ `POST /world/validate` (đọc file, chạy `Catalog::problems`, trả danh sách
  lỗi). Nạp nóng thật để sau (catalog đang là `Arc` dùng chung với quái, boss, đồ trên đất).
- Màn hình: **Boss** (bảng lịch, trạng thái, thanh máu, số người, nút Gọi ra ngay), **Sự kiện** (ô % Xu khóa rơi, nút
  Lưu), **Kiểm tra dữ liệu** (nút Kiểm `world.toml`, danh sách lỗi).

**Giai đoạn 6: mô phỏng trận** (phục vụ thuật toán đánh tốt nhất)
- `POST /sim/battle` `{player: {level, element, alloc, equipment: [{item, plus, quality, roll}], skills: [{id, level}]},
  mob: {id} | {level, element, ...}, runs (≤ 10.000), seed, policy}`: chạy đúng luật trận của core với AI người chơi
  đơn giản (`crates/core/src/battle/mod.rs` chỉ có luật trận và AI quái; AI cho bên người chơi phải viết mới, bắt
  đầu bằng nước ăn nhiều viên nhất, rồi so với thuật toán v3 của app ở `app/core/src/runner_v3.rs` nếu cần),
  trả tỉ lệ thắng, số lượt trung bình, sát thương trung bình mỗi lượt hai bên, tỉ lệ chí mạng, hụt.
- Chạy bằng `tokio::task::spawn_blocking`, có giới hạn thời gian (ví dụ 10 s) và giới hạn số lần chạy cùng lúc (1).
- Màn hình **Mô phỏng trận**: form người chơi (hay "Lấy từ nhân vật" theo mã), chọn quái, số lần, seed; kết quả là
  các thẻ số và bảng so sánh khi chạy nhiều cấu hình liên tiếp (giữ trong trang, không lưu).

## Test

- Unit test cho từng hàm luật mới (kiểm request, che số điện thoại, quy tắc online/offline) trong `tests.rs` cạnh
  module.
- Test router: dựng `Router` với `Shared` thật trên `MemoryStore`, gọi bằng `tower::ServiceExt::oneshot` (thêm `tower`
  vào dev-dependencies nếu cần) cho mọi endpoint: thiếu token 401, sai token 401, đúng thì kết quả.
- Test TCP `tests/admin_http.rs` (thêm `[[test]]` vào `tests/Cargo.toml`): mở cả cổng game và cổng admin, một người
  chơi thật vào game qua `common::`, rồi qua HTTP (viết HTTP/1.1 tối thiểu bằng `TcpStream` để khỏi thêm thư viện):
  - gửi thư cho người đang online thì người đó nhận MailNew ngay;
  - sửa khi online thì 409; với `kick: true` thì client nhận Kicked, database có giá trị mới;
  - khoá tài khoản thì bị đẩy ra và đăng nhập lại bị từ chối với câu khoá; mở khoá thì vào được;
  - lịch sử thao tác có đủ các dòng trên.
  - Có một luồng trên PostgreSQL (chạy khi có `TEST_DATABASE_URL`, xem `tests/mail_tcp.rs`).
- Tên nhân vật trong test tối đa 15 ký tự (`characters::NAME_MAX`): với `tag` 8 chữ số thì phần chữ tối đa 6 ký tự.
- Phiên và phát giao diện (router test bằng `oneshot`):
  - đăng nhập đúng thì có `Set-Cookie` HttpOnly, SameSite=Strict; dùng cookie gọi `GET /status` được; sai token 401;
    sai 5 lần thì 429;
  - request ghi bằng cookie thiếu `X-Admin` thì 403; bằng Bearer thì không cần;
  - đăng xuất rồi dùng lại cookie thì 401; phiên quá 8 giờ (đồng hồ giả) thì 401;
  - có `GAME_ADMIN_UI` (thư mục tạm có `index.html`): `/` và `/players/1` trả `index.html`, `/admin/v1/khong-co`
    trả 404 JSON; không có `GAME_ADMIN_UI` thì `/` là 404;
  - JSON trả về và log không chứa token hay mã phiên.
- `admin/`: `npm run build` (gồm `tsc -b`) phải qua; chạy `npm run sample` và chụp mỗi màn ở rộng 1280 và hẹp 800
  để xem; một lần chạy thật với game-server bộ nhớ: đăng nhập, xem Tổng quan, tìm một người chơi test, gửi thư.

## Tài liệu

- `game-server/docs/rules/admin.md`: cách bật, token, phiên cookie, `X-Admin`, đường hầm SSH, quy tắc
  online/offline, mỗi endpoint (request, response, lỗi), bảng `admin_audit`, câu báo khoá tài khoản.
- `game-server/README.md`: mục "Chạy" thêm `GAME_ADMIN_ADDR`, `GAME_ADMIN_TOKEN`, `GAME_ADMIN_UI`; bảng Luật thêm
  `admin.md`; Việc tiếp theo cập nhật.
- `admin/README.md`: cài (`npm install`), phát triển (`npm run dev` cùng game-server có `GAME_ADMIN_ADDR`), xem mẫu
  (`npm run sample`), build và chạy thật, danh sách màn và endpoint mỗi màn dùng.
- `docs/remake/roadmap.md` mục 9–10.

## Kiểm tra trước khi xong mỗi giai đoạn

```bash
cd game-server
export RUSTUP_HOME=/Volumes/D/dev/rustup CARGO_HOME=/Volumes/D/dev/cargo PATH=/Volumes/D/dev/cargo/bin:$PATH
cargo fmt --all --check
cargo clippy --workspace --all-targets -- -D warnings
cargo test -q
TEST_DATABASE_URL="$(sed -n 's/^DATABASE_URL=//p' .env)" cargo test -q | sed -E 's#postgres://[^@]*@#postgres://***@#g'
```

Từ giai đoạn 3, thêm:

```bash
cd admin && npm install && npm run build
```

Các test chụp byte cũ (`packets/snapshots.rs`) phải qua nguyên: API admin không được đổi gói game nào.

## Quy tắc làm việc trong repo này

- Trả lời người dùng bằng tiếng Việt.
- **Không in** giá trị trong `.env` (mật khẩu PostgreSQL), `accounts.json`, token GitHub trong URL `origin`, email
  tác giả git. Đọc `DATABASE_URL` chỉ bằng lệnh `sed` ở trên, che `postgres://[^@]*@` khi in.
- Chỉ commit khi người dùng bảo; "commit" không có nghĩa là push. Commit bằng index tạm để không lấy file của phiên
  khác (phiên khác đang làm `games/` và `docs/app/`):
  `GIT_INDEX_FILE=<file tạm> git read-tree HEAD; GIT_INDEX_FILE=… git add -A -- game-server admin <file của mình>;
  GIT_INDEX_FILE=… git commit …`, rồi `git reset -q -- <các đường dẫn đó>` trên index thật.
- Repo công khai: quét diff tìm mật khẩu, token, tên nick trước khi commit.
- Không đăng nhập game thật, không chạy bot, không dùng điện thoại cho plan này.
- Không commit `admin/node_modules/`, `admin/dist/`, hay token admin (kể cả trong `sample.ts`, README, ảnh chụp).

<a id="tài-khoản-quản-trị-làm-sau"></a>

## Tài khoản quản trị (đã làm 01/12)

Người dùng chốt 01/12: **bỏ token** (`GAME_ADMIN_TOKEN`, header `Authorization: Bearer`, kể cả cho script); mỗi admin
một tài khoản **tên đăng nhập + mật khẩu**, đăng nhập bằng phiên cookie như hiện nay. **Làm đơn giản: không chia vai
trò, mọi tài khoản admin đều toàn quyền** (người dùng chốt 01/12). **Đã làm 01/12**, khác kế hoạch ở hai chỗ: người dùng chốt
thêm HTTP Basic (tên + mật khẩu) cho script và Swagger thay vì chỉ cookie; `GET /auth/me` (không phải `/auth/session`)
trả thêm `username`. Luật đã làm ở `game-server/docs/rules/admin.md#tài-khoản-quản-trị`.

### Dữ liệu (migration mới, số kế tiếp sau migration lớn nhất trên dev DB lúc làm; hiện là `0027`)

```sql
CREATE TABLE admin_accounts (
    id            BIGSERIAL PRIMARY KEY,
    username      TEXT    NOT NULL UNIQUE,      -- chữ thường, 3–32 ký tự [a-z0-9_.-]
    password_hash TEXT    NOT NULL,             -- PBKDF2 như tài khoản người chơi (game_server::accounts), không bao giờ trả ra
    locked        BOOLEAN NOT NULL DEFAULT FALSE,
    created_at    BIGINT  NOT NULL,             -- ms Unix
    last_login_at BIGINT,
    password_changed_at BIGINT NOT NULL
);
```

- `AdminStore` thêm: tạo, đọc theo tên, liệt kê, đổi mật khẩu, khoá/mở, ghi lần đăng nhập. Có bản
  `MemoryStore` cho test như các bảng khác.
- Không xoá tài khoản (giữ tên trong lịch sử thao tác); khoá thay cho xoá.

### Tài khoản đầu tiên

- Biến `GAME_ADMIN_USER` + `GAME_ADMIN_PASSWORD`: lúc khởi động, nếu bảng `admin_accounts` **trống** thì tạo tài khoản
  đầu tiên từ hai biến này rồi ghi lịch sử `admin.bootstrap`; bảng đã có tài khoản thì bỏ qua hai biến (cảnh báo
  nếu vẫn đặt, để nhắc xoá mật khẩu khỏi `.env`).
- Có `GAME_ADMIN_ADDR` mà bảng trống và thiếu hai biến thì server không chạy, báo cách đặt.
- Kiểm trong `crates/bin/src/config.rs` cùng các biến khác: mật khẩu ≥ 12 ký tự, tên đúng dạng. `GAME_ADMIN_TOKEN`
  bị bỏ: còn đặt thì báo lỗi "đã bỏ, dùng GAME_ADMIN_USER/GAME_ADMIN_PASSWORD" (không im lặng bỏ qua).
- Docker: `docker-compose.yml` và `.env.example` ở gốc repo thay `GAME_ADMIN_TOKEN` bằng hai biến trên.

### Đăng nhập, phiên, mật khẩu

- `POST /api/v1/admin/auth/login {"username", "password"}`: đúng thì tạo phiên cookie như hiện nay (32 byte ngẫu nhiên,
  HttpOnly, SameSite=Strict, 8 giờ, giữ trong bộ nhớ), phiên gắn `account_id`. Sai tên hay sai mật khẩu đều
  trả cùng một câu 401 "Sai tên đăng nhập hoặc mật khẩu"; tài khoản khoá cũng 401 với câu "Tài khoản quản trị đã bị
  khoá".
- Chặn đoán mật khẩu: sai 5 lần trong 1 phút **theo tên đăng nhập** thì khoá đăng nhập tên đó 1 phút (429), cộng giới
  hạn chung hiện có. Băm mật khẩu chạy trong `spawn_blocking`, dùng chung semaphore `Shared.hashing` với server game.
- `GET /auth/session` trả thêm `{username}` để giao diện hiện tên người đang đăng nhập.
- `POST /auth/password {"current", "new"}`: đổi mật khẩu của mình; xong thì huỷ mọi phiên khác của tài khoản đó.
- Khoá tài khoản, đặt lại mật khẩu: huỷ ngay mọi phiên của tài khoản đó.
- Bỏ hẳn nhánh Bearer trong `auth::require`; vẫn giữ `X-Admin: 1` cho request ghi (chống CSRF).

### Quyền

- Không chia vai trò: đăng nhập được là làm được mọi thứ, kể cả màn Tài khoản quản trị.
- Không khoá được chính mình và luôn còn ít nhất một tài khoản đang mở (tránh khoá hết, không ai vào được).

### API tài khoản

- `GET /admin-accounts`: danh sách (tên, khoá, lần đăng nhập cuối), không bao giờ có hash.
- `POST /admin-accounts {"username", "password"}`.
- `PATCH /admin-accounts/{id} {"locked"}`.
- `POST /admin-accounts/{id}/password {"password"}`: đặt lại mật khẩu cho người khác.
- Mọi lệnh ghi vào `admin_audit` như các lệnh khác; `request` bỏ trường mật khẩu.

### Lịch sử thao tác

- `actor` là **tên đăng nhập** của admin (thay `"token"` / `"session:<hash>"`); dòng cũ giữ nguyên. Bộ lọc
  "Người làm" ở màn Lịch sử thao tác chọn theo tên.

### Giao diện (`admin/`)

- Màn đăng nhập: ô Tên đăng nhập + Mật khẩu (thay ô token), nút hiện/ẩn mật khẩu, câu lỗi dưới form.
- Góc trên: tên người đang đăng nhập, menu Đổi mật khẩu / Đăng xuất.
- Màn mới "Tài khoản quản trị": bảng, nút Tạo, Đặt lại mật khẩu, Khoá/Mở.
- `npm run sample`: dữ liệu mẫu có vài tài khoản.

### Test

- Bỏ test và helper dùng Bearer (`crates/admin/src/tests.rs`, `tests/admin_http.rs`, `tests/admin_config_http.rs`):
  helper mới tạo tài khoản trong store rồi đăng nhập lấy cookie.
- Đăng nhập đúng/sai/khoá, chặn sau 5 lần theo tên, đổi mật khẩu huỷ phiên khác, khoá huỷ phiên, không tự khoá mình,
  không khoá được tài khoản mở cuối cùng, bootstrap chỉ chạy khi bảng trống, cấu hình thiếu/sai biến, JSON trả về không
  bao giờ có `password`/`password_hash`, lịch sử ghi đúng tên.
- `docs/admin-openapi.json` cập nhật (bỏ security Bearer, thêm route tài khoản) và test so khớp vẫn qua.

### Tài liệu

- `game-server/docs/rules/admin.md` (mục xác thực), `game-server/README.md` (biến `GAME_ADMIN_USER`,
  `GAME_ADMIN_PASSWORD`, bỏ `GAME_ADMIN_TOKEN`, mục Docker), `admin/README.md`.

## Câu hỏi cho người dùng trước khi làm

- ~~Phân quyền~~: 01/12 người dùng chốt không chia vai trò, ai cũng toàn quyền.
- ~~Giai đoạn 1 dùng một token chung cho mọi admin~~: đã làm; 01/12 người dùng chốt bỏ token, chuyển sang tài khoản
  riêng (mục trên).
- Câu báo khi tài khoản bị khoá: dùng câu đề xuất ở trên hay theo mẫu "Xử lý vi phạm…" của game gốc?
