# API và trang quản trị

API HTTP + JSON chạy cùng tiến trình với game, ở cổng riêng. Nó dùng chung database, danh sách người đang online, dữ liệu thế giới và lịch boss với game. Mọi lệnh sửa đi qua đúng luật và transaction mà game đang dùng. Cổng này cũng phát trang quản trị (`admin/` ở gốc repo, React), nên khi chạy thật chỉ có một tiến trình và một địa chỉ cho cả giao diện lẫn API.

Code: `crates/server/src/admin/` (router, xác thực, lệnh), `crates/storage/src/admin.rs` (trait `AdminStore`), `crates/core/src/sim/` (mô phỏng trận), migration `0018_admin.sql`. Kế hoạch gốc: [docs/remake/admin-api-plan.md](../../../docs/remake/admin-api-plan.md).

## Bật

| Biến | Ý nghĩa |
|---|---|
| `GAME_ADMIN_ADDR` | ví dụ `127.0.0.1:7780`. Không đặt thì **không mở** cổng quản trị. Địa chỉ không phải loopback thì server không chạy (chưa có TLS). |
| `GAME_ADMIN_TOKEN` | bắt buộc khi có `GAME_ADMIN_ADDR`, ít nhất 32 ký tự. Thiếu hay ngắn thì server không chạy và báo rõ. |
| `GAME_ADMIN_UI` | thư mục giao diện đã build, ví dụ `../admin/dist`. Không đặt thì chỉ có API. Đặt mà thư mục không có `index.html` thì server không chạy. |

```sh
cd admin && npm install && npm run build && cd ../game-server
GAME_ADMIN_ADDR=127.0.0.1:7780 GAME_ADMIN_TOKEN="$(openssl rand -hex 24)" GAME_ADMIN_UI=../admin/dist cargo run
# mở http://127.0.0.1:7780, dán token
```

Từ máy khác: cổng vẫn chỉ nghe loopback. Mở đường hầm SSH rồi vào `http://127.0.0.1:7780` trên máy mình:

```sh
ssh -L 7780:127.0.0.1:7780 <máy chủ>
```

Token chỉ dùng để đăng nhập và cho script. Không ghi token vào file trong repo, README hay ảnh chụp.

## Bảo mật

- **Hai cách xác thực**, middleware nhận một trong hai:
  - **Token** cho script và test: `Authorization: Bearer <token>`.
  - **Phiên cookie** cho trang quản trị: `POST /admin/v1/login {"token": "..."}`. Token đúng thì server tạo mã phiên ngẫu nhiên 32 byte (hex), giữ trong bộ nhớ (khởi động lại server thì phải đăng nhập lại) và trả `Set-Cookie: cllt_admin=<mã>; HttpOnly; SameSite=Strict; Path=/admin/v1; Max-Age=28800` (8 giờ; chưa có `Secure` vì chưa có TLS). Sau bước này trình duyệt không giữ token.
- `POST /logout` xoá phiên và cookie. `GET /session` trả `{ok, actor, expires_at}` hay 401.
- Phiên hết hạn bị dọn khi kiểm. Tối đa 32 phiên; quá thì bỏ phiên sắp hết hạn nhất.
- So token trong thời gian hằng: băm SHA-256 hai bên rồi so bằng `subtle` (không lộ độ dài). Sai hay thiếu thì 401 `Chưa đăng nhập`. Đăng nhập sai 5 lần trong 60 giây thì `POST /login` trả 429 tới khi lần sai đầu tiên qua 60 giây. Bearer vẫn dùng được trong lúc đó.
- **Chống CSRF**: ngoài `SameSite=Strict`, mọi request ghi (POST, PUT, DELETE) đi bằng cookie phải có header `X-Admin: 1`; thiếu thì 403 `Thiếu header X-Admin`. Request dùng Bearer không cần.
- Không bao giờ ghi token, mã phiên, mật khẩu, băm mật khẩu vào log hay JSON trả về. Tài khoản chỉ trả tên đăng nhập, họ tên, ngày sinh, số điện thoại **che** (giữ 3 số cuối: `*******456`), cờ khoá.
- Giới hạn: thân request tối đa 64 KB; cả API khoảng 20 request/giây, dồn tối đa 40 (thùng token chung; phần tĩnh không tính). Quá thì 429.
- Không bật CORS. Khi phát triển, Vite chuyển `/admin/v1` sang game-server; khi chạy thật cùng gốc.
- Mọi phản hồi của cổng admin có `Content-Security-Policy: default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'`, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`. `Cache-Control: no-cache` cho mọi thứ trừ `/assets/*` (Vite gắn hash vào tên file): `public, max-age=31536000, immutable`.

## Phát giao diện

- `/admin/v1/*` là API. Đường dẫn API không có thì 404 JSON `Không có đường dẫn API này`, **không** rơi xuống giao diện.
- Mọi đường dẫn còn lại: file trong `GAME_ADMIN_UI`. Không có file thì trả `index.html` (mã 200), để tải lại ở đường dẫn con của giao diện (`/players/12`, `/audit-logs`) vẫn ra trang.
- Phần tĩnh không cần đăng nhập (chỉ là HTML/JS đã build, không có dữ liệu). Không có `GAME_ADMIN_UI` thì `/` là 404 JSON `Server chưa bật trang quản trị (GAME_ADMIN_UI)`.
- Bản build không nhúng vào file chạy: build giao diện là bước riêng, server chỉ đọc thư mục.

## Lỗi

Mọi lỗi là `{"error": "câu tiếng Việt"}` với mã:

| Mã | Khi nào |
|---|---|
| 400 | thân request, tham số hay đường dẫn sai kiểu (`Thân request sai: …`, `Tham số sai: …`, `Đường dẫn sai: …`) |
| 401 | thiếu hay sai token, phiên hết hạn |
| 403 | request ghi bằng cookie thiếu `X-Admin: 1` |
| 404 | không có nhân vật, tài khoản, tin Chợ trời, boss, đường dẫn API |
| 409 | người chơi đang online (sửa), không online (đẩy ra), boss đang mở, chưa rời game kịp |
| 422 | dữ liệu đúng kiểu nhưng sai luật (cấp ngoài bảng EXP, món không có, tiêu đề rỗng…) |
| 429 | quá tần suất, sai token quá nhiều, đang có mô phỏng khác |
| 500 | lỗi database (`Lỗi máy chủ, thử lại sau`; chi tiết chỉ ghi log) |

## Sửa người đang online

Kết nối giữ vị trí và HP chưa lưu (`Conn.pos`, `leave_game`), và client không biết khi database đổi sau lưng nó. Quy tắc:

- **Thư** (tặng đồ, tiền): luôn được, kể cả khi online. Gửi bằng `send_mail` với khoá chống trùng `admin:<dedup_key>` (mỗi nhân vật một khoá, nên gửi lại cùng `dedup_key` không thành hai thư), rồi đẩy MailNew, MailUnread cho người online (`handlers::mail::push`, như thư Chợ trời, quà boss). Đây là cách mặc định để tặng đồ.
- **Sửa thẳng** nhân vật (cấp, vị trí, tiền, tiến độ nhiệm vụ): chỉ khi **offline**. Online thì 409 `Người chơi đang online`, trừ khi request có `"kick": true`. Khi đó server đẩy người đó ra (Kicked `Bị quản trị viên đẩy ra khỏi game`), chờ kết nối rời game xong (`leave_game` đã lưu, tối đa 15 giây), rồi giữ chỗ của nhân vật trong `presence` (`claim`) suốt lúc chạy `update_player`. Người chơi vào game đúng lúc đó phải chờ sửa xong.
- **Đẩy ra** và **khoá**: khoá thì cũng đẩy ra nếu đang online, với câu báo khoá.

## Khoá tài khoản

Cột `accounts.locked_until` (ms Unix; `NULL` là không khoá; `i64::MAX` là vĩnh viễn) và `lock_reason`. `Account` có `locked_until: Option<u64>` (`u64::MAX` là vĩnh viễn), `lock_reason`.

Đăng nhập đúng mật khẩu mà tài khoản đang khoá thì LoginResult `u8 0` với câu (giờ Việt Nam):

- `Tài khoản đã bị khoá tới HH:mm dd/MM/yyyy. Lý do: …`
- `Tài khoản đã bị khoá vĩnh viễn. Lý do: …`

Lý do rỗng thì bỏ phần `Lý do`. Sai mật khẩu thì vẫn là `Sai tên tài khoản hoặc mật khẩu` (không lộ là đang khoá). Câu này do project đặt; câu "Xử lý vi phạm…" của game gốc chưa đo. Hết hạn thì tự mở, không cần lệnh.

Kết nối đã đăng nhập nhưng chưa vào game lúc bị khoá (không có gì để đẩy ra) bị từ chối ở EnterGame: gói Error với cùng câu, rồi đóng kết nối.

## Lịch sử thao tác

Bảng `admin_audit` (migration 0018):

| Cột | |
|---|---|
| `id` | BIGSERIAL |
| `at` | ms Unix |
| `actor` | `token`, `session:<8 ký tự đầu sha256(mã phiên)>` (không ghi mã phiên thật), `token?` cho lần đăng nhập sai |
| `action` | `admin.login`, `mail.send`, `player.kick`, `player.edit`, `account.lock`, `account.unlock`, `server.announce`, `market.remove`, `boss.start`, `events.set` |
| `target` | `character:123`, `characters:5`, `all`, `account:abc`, `listing:9`, `spawn:6` |
| `request` | thân request (JSONB); không có token |
| `result` | kết quả, hay `{status, error}` khi bị từ chối |
| `ok` | |

Mọi lệnh ghi đều có một dòng, kể cả khi bị từ chối theo luật (409, 422…). Request sai kiểu (400, đọc không được) không có dòng. Lệnh xem không ghi.

## Endpoint

Mọi đường dẫn dưới `/admin/v1`. Thời gian là ms Unix.

### Phiên

| | Request | Response |
|---|---|---|
| `POST /login` | `{token}` | `{ok, expires_at}` + `Set-Cookie`; 401 `Sai token`; 429 |
| `POST /logout` | | `{ok}`, cookie `Max-Age=0` |
| `GET /session` | | `{ok, actor, expires_at}` (`expires_at` null khi dùng Bearer) |

### Xem

| | Response |
|---|---|
| `GET /status` | `{protocol, uptime_secs, online, store ("bộ nhớ" hay "PostgreSQL"), maps, npcs, quests, items, mobs, sessions, now}` |
| `GET /maps` | mỗi bản đồ `{id, name, width, height, players: [{id, name, level, x, y, battle}]}` |
| `GET /players?q=&page=` | `{rows: [{id, name, level, map, map_name, username, online}], total, page, page_size (50)}`; tiền tố tên đăng nhập hay tên nhân vật, không phân biệt hoa thường; `q` rỗng là mọi người; `q` tối đa 50 ký tự |
| `GET /players/{id}` | `{character, online, live, stats, bag, equipment, skills, quests, daily, welfare, unread_mail, account}`. `stats` là `stats::of` (tiềm năng gồm đồ, tấn công, phòng thủ, chính xác, né, chí mạng, HP tối đa); mỗi món có `lines: [{stat, base, plus}]` (`gear::lines`: gốc theo mã bốc và phẩm chất, cộng cường hoá); `live` là vị trí đang đứng khi online (chưa lưu); `account` đã che. 404 khi không có |
| `GET /quests/stuck` | `[{quest_id, name, step, step_text, players}]`, nhiều người trước; chỉ các bước chưa xong; bước bằng số bước là `Xong các bước, chờ nhận thưởng` |
| `GET /audit?before=&limit=` | mới nhất trước; `limit` 1–200 (mặc định 50); `before` lấy các dòng có mã nhỏ hơn |
| `GET /items?q=` | tối đa 50 `{id, name, kind, stack, level, rollable}`; theo mã đúng hay tên có chứa (không phân biệt hoa thường) |
| `GET /mobs` | mọi quái `{id, name, level, element, hp, boss}` (cho Mô phỏng trận) |
| `GET /market?page=` | tin đang bán (cả tin hết hạn chưa trả về), mới nhất trước, mỗi trang 50: `{rows: [{id, item, price, seller_id, seller, listed_at, expires_at, expired}], total, page, page_size}` |
| `GET /bosses` | `[{spawn, name, map, map_name, phase (waiting, open, killed, escaped), session, hp, max_hp, fighting, players, started, ends_at, next_open, daily, open_mins}]` |
| `GET /events` | `{xu_khoa_percent, xu_khoa_default, xu_khoa_min, xu_khoa_max}` |

### Lệnh

| | Request | Luật, lỗi | Response |
|---|---|---|---|
| `POST /players/{id}/kick` | `{}` | 409 `Người chơi không online`; 409 khi chưa rời game kịp | `{kicked: true}` |
| `POST /accounts/{username}/lock` | `{until_ms: số hay null (vĩnh viễn), reason}` | `until_ms` sau bây giờ; lý do 1–200 ký tự; 404 khi không có tài khoản. Đang online thì đẩy ra với câu khoá | `{account, kicked}` |
| `POST /accounts/{username}/unlock` | `{}` | 404 khi không có | `{unlocked: true}` |
| `POST /mail` | `{to: [id] hay "all", title, body, xu, xu_khoa, luong, items: [{item, qty, locked (mặc định true)}], dedup_key}` | tiêu đề 1–100 ký tự, nội dung ≤ 1000 (`mail::TITLE_MAX`, `BODY_MAX`); ≤ 20 món (`ITEMS_MAX`); món có thật, số lượng 1–min(xếp chồng, 999); mỗi loại tiền ≤ 1.000.000.000; `dedup_key` 1–64 ký tự `A–Z a–z 0–9 - _ : .`; danh sách ≤ 200 người và mọi mã phải có thật; `"all"` là mọi nhân vật (đọc theo trang 50). Trang bị bốc chỉ số được thì mỗi người nhận một mã bốc riêng | `{recipients, sent, duplicate, online, dedup_key}` |
| `POST /announce` | `{text}` | rỗng thì 422; dài quá 120 ký tự thì game cắt | `{recipients, max_chars}` |
| `POST /players/{id}/edit` | `{level?, map?, x?, y?, quest?: {id, step, progress}, xu?, xu_khoa?, luong?, kick?}` | cần ít nhất một trường; cấp 1–cấp tối đa của bảng EXP; đổi bản đồ thì cần cả x, y trong bản đồ; toạ độ được thả xuống chỗ đứng được (`land`); nhiệm vụ có thật, bước 0–số bước, tiến độ ≤ số cần của bước. Tăng cấp cộng điểm tiềm năng và điểm kỹ năng như lên cấp thường, EXP về 0, hồi đầy HP; hạ cấp không trả lại điểm đã cộng. Online: xem trên | `{before, after, kicked}` (cấp, EXP, vị trí, tiền, nhiệm vụ đã sửa) |
| `DELETE /market/{id}` | | 404 `Tin không còn trên Chợ trời`. Tin chuyển trạng thái 4 (quản trị viên gỡ), món về hòm thư người bán (thư `Chợ trời: vật phẩm bị gỡ`, khoá `market-remove:<id>`), người bán online nhận MailNew | `{listing, mailed}` |
| `POST /bosses/{spawn}/start` | `{}` | 404 khi không có boss; 409 `Boss đang mở rồi`. Đặt lúc mở tới bây giờ; việc chạy nền boss (mỗi 100 ms) mở phiên và báo cả server như lúc tới giờ. Phiên kéo dài `open_mins`; sau đó lịch thường chạy lại | `{spawn, queued: true}` |
| `PUT /events` | `{xu_khoa_percent}` | 1–1000, như `ground: xu_khoa_percent`; có hiệu lực ngay cho đồ rơi sau đó; về giá trị world.toml khi server khởi động lại | `{before, after}` |
| `POST /world/validate` | `{}` | đọc lại file world.toml server đang chạy và chạy mọi phép kiểm như lúc khởi động; **không** nạp vào server. 409 khi server dùng dữ liệu đi kèm (không có đường dẫn) | `{path, ok, problems: [..]}` |

### Sự kiện

`Shared.events` (`crates/server/src/events.rs`) giữ % Xu khóa rơi đổi được lúc chạy, mặc định lấy từ `[ground]` của world.toml. Đồ rơi gọi `ground::roll_with(.., events.xu_khoa_percent())`. Chưa có: nạp nóng cả world.toml (catalog đang là `Arc` dùng chung với quái, boss, đồ trên đất), x2 EXP cả server.

### Mô phỏng trận

`POST /sim/battle`:

```json
{
  "character_id": 12,
  "player": { "level": 30, "element": 1, "alloc": [10, 0, 0, 20],
              "equipment": [{ "item": 301, "plus": 6, "quality": 1, "roll": 0 }],
              "skills": [{ "id": 1, "level": 3 }] },
  "mob": 7, "runs": 1000, "seed": 1, "policy": "greedy_skill"
}
```

- `character_id` (đọc nhân vật thật) hay `player` (tự nhập). Người chơi luôn bắt đầu đầy HP, nội lực 0 như trận thật.
- `runs` 1–10.000 (mặc định 1000), `seed` (mặc định 1): cùng seed, cùng cấu hình thì cùng kết quả.
- `policy`: `greedy` (nước ăn nhiều viên nhất, được thêm lượt thì cộng 8 điểm, không dùng kỹ năng) hay `greedy_skill` (mặc định: đủ nội lực thì dùng kỹ năng tốn nội lực nhất, không thì như `greedy`). Quái dùng AI thật của game (`Battle::mob_turn`).
- Một trận quá 400 lượt (cả hai bên) thì tính là thua (`timeouts`).
- Chạy bằng `spawn_blocking`, mỗi lúc một mô phỏng (đang chạy thì 429). Quá 10 giây thì dừng và báo phần đã chạy (`runs` < `asked`).

Response: `{mob, mob_level, player_level, player_hp, player_attack, policy, seed, runs, asked, wins, losses, timeouts, win_rate, avg_player_turns, avg_player_damage, avg_mob_damage, crit_rate, miss_rate, mob_miss_rate, avg_hp_left_percent, casts_per_battle, elapsed_ms}`. Sát thương trung bình tính trên mỗi lượt của bên đó; tỉ lệ chí mạng, hụt tính trên các lượt có đánh.

AI này còn đơn giản (không tính trước nước của quái, không giữ nội lực). Thuật toán v3 của app (`app/core/src/runner_v3.rs`) mạnh hơn; khi cần so, thêm policy mới vào `crates/core/src/sim/`.

## Test

- `crates/server/src/admin/tests.rs` (router qua `tower::ServiceExt::oneshot`, `MemoryStore`): thiếu, sai token 401; cookie HttpOnly, SameSite=Strict; ghi bằng cookie thiếu `X-Admin` 403, Bearer không cần; đăng xuất rồi dùng lại 401; phiên quá 8 giờ (đồng hồ giả) 401; sai 5 lần 429; giao diện `/`, `/players/1` trả `index.html`, `/admin/v1/khong-co` 404 JSON; cấu hình thiếu, ngắn token, địa chỉ ngoài loopback; tìm, đọc, gửi thư (cùng khoá không gửi hai lần), sửa, khoá, lịch sử; vật phẩm, Chợ trời, boss, sự kiện, kiểm world.toml, mô phỏng.
- `crates/server/src/accounts/tests.rs`: đăng nhập tài khoản khoá, câu báo, hết hạn thì vào được.
- `crates/core/src/sim/tests.rs`: cùng seed cùng kết quả, cấp cao thắng nhiều hơn, nước chọn hợp lệ, dừng sớm.
- `tests/admin_http.rs` (cổng game và cổng admin thật, HTTP/1.1 viết tay, cả PostgreSQL khi có `TEST_DATABASE_URL`): thư tới người online nhận MailNew ngay; sửa khi online 409, với `kick` thì client nhận Kicked và database có giá trị mới; khoá thì bị đẩy ra, đăng nhập lại bị từ chối với câu khoá, mở khoá thì vào được; khoá lúc đã đăng nhập mà chưa vào game thì EnterGame bị từ chối; tìm, nhiệm vụ kẹt, Chợ trời; lịch sử có đủ các dòng.
