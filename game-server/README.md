# game-server

Backend Rust của bản Unity (`games/`): server TCP với giao thức riêng của project. Workspace Cargo riêng, không thuộc workspace `app/` (công cụ bot).

Có: tài khoản và nhân vật, thế giới thật của game gốc (13 bản đồ, NPC, cổng, quái, nhiệm vụ chính), di chuyển kiểm theo lưới ô, nhiều người cùng bản đồ và chat, trận match-3 do server tính, kỹ năng, boss nhiều người một thanh máu, đồ rơi trên đất, hai loại tiền (Xu, Kim), túi đồ và trang bị, Pháp sư (nâng cấp, luyện đá, tách đá, chuyển hoá), cửa hàng của game gốc, hòm thư, Chợ trời, nhiệm vụ hằng ngày, đập trứng, Phúc lợi (điểm danh tháng, quà thăng cấp, quà online), Bảng xếp hạng, Phúc lợi (điểm danh tháng, quà thăng cấp, quà online), giới hạn kết nối và tần suất gói, API và trang quản trị (`admin/`). Lưu vào **PostgreSQL** khi có `DATABASE_URL`, không có thì lưu trong bộ nhớ (mất khi tắt). Chưa có TLS, nên server chỉ chịu nghe trên `127.0.0.1` hoặc `::1`.

> **Quyết định (29/11): chỉ một máy chủ.** Mỗi tài khoản một nhân vật, tên nhân vật không trùng trên cả server.

## Chạy

Rust nằm ở `/Volumes/D/dev` (biến môi trường trong `~/.zshenv`). Mọi lệnh chạy trong `game-server/`.

### Docker: development và production

`Dockerfile` (image `tnsq-server`), `docker-compose.yml`, `docker-compose.production.yml` nằm ở **gốc repo**,
`admin/Dockerfile` (image `tnsq-admin`) trong `admin/`. Lệnh `docker compose` chạy ở gốc repo với file env của môi
trường; mẫu là `.env.development.example`, `.env.production.example` (chép bỏ đuôi `.example`, không lên git).

| | development (máy mình) | production (máy chủ) |
|---|---|---|
| Lệnh | `docker compose --env-file .env.development up -d --build` | `docker compose --env-file .env.production pull` rồi `... up -d` |
| File compose | `docker-compose.yml` | thêm `docker-compose.production.yml` (`COMPOSE_FILE` trong `.env.production`) |
| `tnsq-server` | build tại chỗ, target `development`: bản debug, `RUST_BACKTRACE=1` | image Docker Hub (`SERVER_IMAGE`), target `production`: bản release |
| `tnsq-admin` | build tại chỗ, target `development`: vite dev server (5180); `up --watch` chép `admin/src` vào nên sửa là trang tự tải lại | image Docker Hub (`ADMIN_IMAGE`), target `production`: nginx (8080) |
| Cổng game | `127.0.0.1:GAME_PORT` | `GAME_BIND_IP:GAME_PORT` (mặc định 127.0.0.1; 0.0.0.0 cho người chơi từ Internet, chưa có TLS) |
| Trang quản trị | `http://127.0.0.1:GAME_ADMIN_PORT` | như vậy nhưng trên máy chủ: `ssh -L 7780:127.0.0.1:7780 <máy chủ>` |
| API công khai (đăng ký, đăng nhập trên web) | `http://127.0.0.1:GAME_PUBLIC_PORT/api/v1` (7781) | `PUBLIC_BIND_IP:GAME_PUBLIC_PORT` (luôn 127.0.0.1), Caddy đưa `<tên miền>/api/*` vào ([public-api.md](docs/rules/public-api.md)) |
| PostgreSQL | mở `127.0.0.1:POSTGRES_PORT` (5434) cho `cargo run` / `cargo test` | không mở ra ngoài |
| Swagger | bật | tắt (`GAME_ADMIN_SWAGGER=0`) |
| Giới hạn theo IP | tắt (`0`): mọi kết nối từ máy vào container cùng IP cổng Docker | bật (8 kết nối, 3 đăng ký/giờ): từ ngoài vào Docker giữ IP thật |
| Khởi động lại | `unless-stopped` | `always`, log xoay vòng 20 MB × 5 |

Hai môi trường trên cùng một máy chủ: mỗi môi trường một thư mục, file env đặt tên `.env` trong thư mục đó (compose tự
đọc, không cần `--env-file`), `COMPOSE_PROJECT_NAME` / `CONTAINER_PREFIX` và cổng khác nhau nên project, mạng, volume
(database) và container tách hẳn:

```text
/opt/tnsq/production/   docker-compose.yml, docker-compose.production.yml, .env (từ .env.production.example;
                        COMPOSE_PROJECT_NAME=tnsq-prod, image :latest, cổng 39217 / 7780 / 7781)
/opt/tnsq/development/  docker-compose.yml, .env (từ .env.development.example, bỏ # các dòng máy chủ;
                        COMPOSE_PROJECT_NAME=tnsq-dev, image :dev, cổng 39218 / 17780 / 17781 / Postgres 15434)
```

Cập nhật một môi trường: vào thư mục đó, `docker compose pull && docker compose up -d` (development thêm `--no-build`).
Máy chủ là `linux/amd64`: CI build trên runner amd64 nên image CI chạy được trên máy chủ. Build tay trên Mac chip Apple
thì phải `docker buildx build --platform linux/amd64,linux/arm64 … --push`; build thường chỉ ra arm64, máy chủ không chạy
được. CI đẩy lên tag nào thì bản tay cùng tag bị thay.

Chỉ PostgreSQL cho `cargo run` / `cargo test`:

```sh
cp .env.development.example .env.development       # ở gốc repo, đổi POSTGRES_PASSWORD; GAME_ADMIN_USER/PASSWORD
docker compose --env-file .env.development up -d postgres
cp game-server/.env.example game-server/.env        # DATABASE_URL cùng mật khẩu
```

Cổng 5434 vì 5432, 5433 trên máy này đã có Postgres của project khác. Server tự chạy migration
(`crates/storage/migrations/`) lúc khởi động. Dừng: `docker compose --env-file .env.development stop`; xoá cả dữ liệu:
thêm `down -v`. Tên project compose là `game-server` (`name:` trong file), nên container `game-server-postgres` và volume
`game-server_game-server-pg` giữ tên cũ.

- Biến (mẫu ghi giải thích từng dòng):

  | Biến | Mặc định dev / prod | |
  |---|---|---|
  | `GAME_PORT` | `7777` | cổng TCP của game (client kết nối vào) |
  | `GAME_BIND_IP` | — / `127.0.0.1` | địa chỉ mở cổng game; trên máy chủ `deploy-vps.sh` đặt `0.0.0.0` (production 39217, dev 39218) |
  | `GAME_ADMIN_PORT` | `7780` | trang quản trị; `/api/`, `/swagger` chuyển sang API quản trị của server |
  | `GAME_ADMIN_USER`, `GAME_ADMIN_PASSWORD` | (lần đầu) | tài khoản quản trị đầu tiên, chỉ dùng khi database chưa có tài khoản quản trị nào; mật khẩu ≥ 12 ký tự. Tạo xong thì xoá mật khẩu khỏi file env |
  | `SERVER_IMAGE`, `ADMIN_IMAGE` | `tnsq-server:dev`, `tnsq-admin:dev` / (bắt buộc) | production: `<user Docker Hub>/tnsq-server:latest` (hay `:sha-<7 ký tự>` để ghim) |
  | `POSTGRES_PORT` | `5434` / — | chỉ dev mở ra máy |
  | `POSTGRES_USER`, `POSTGRES_DB` | `game`, `game` | chỉ có tác dụng khi volume còn trống (lần đầu tạo) |
  | `POSTGRES_PASSWORD` | (bắt buộc) | production dùng mật khẩu khác dev |
  | `GAME_ADMIN_SWAGGER`, `GAME_LOG_DAYS`, `GAME_CONNS_PER_IP`, `GAME_REGISTERS_PER_IP` | `1`, `60`, `0`, `0` / `0`, `60`, `8`, `3` | chuyển vào container (mục "Biến môi trường") |
  | `GAME_ADMIN_JWT_SECRET` | trống (khoá ngẫu nhiên mỗi lần chạy) | khoá ký access token của trang quản trị; trên máy chủ `deploy-vps.sh` tự sinh nếu chưa có |
  | `GAME_PUBLIC_PORT`, `PUBLIC_BIND_IP` | `7781`, `127.0.0.1` | API công khai cho trang web; trên máy chủ `deploy-vps.sh` đặt 7781 (production) / 17781 (dev) và giữ 127.0.0.1 (server tin `X-Forwarded-For` của Caddy) |
  | `GAME_PUBLIC_TRUST_PROXY`, `GAME_PUBLIC_REQUESTS_PER_MIN`, `GAME_PUBLIC_COOKIE_SECURE`, `GAME_PUBLIC_LOGIN_FAILS` | `1`, `10`, `1`, `10` | chuyển vào container ([public-api.md](docs/rules/public-api.md#biến-môi-trường)) |
  | `GAME_PUBLIC_SESSION_SECRET` | trống (đăng nhập web tắt, đăng ký vẫn chạy) | khoá ký phiên đăng nhập trên web, ≥ 32 ký tự; trên máy chủ `deploy-vps.sh` tự sinh nếu chưa có |

  `DATABASE_URL` trong `game-server/.env` (cho `cargo run` / `cargo test`) phải khớp bản dev:
  `postgres://POSTGRES_USER:POSTGRES_PASSWORD@127.0.0.1:POSTGRES_PORT/POSTGRES_DB`.
- Hai image, mỗi image hai target (target cuối, `production`, là mặc định của `docker build`):
  - `tnsq-server` (`Dockerfile`; `.dockerignore` chỉ gửi `game-server/`): `development` build debug, `production` build release; chạy trên `debian:bookworm-slim` với file chạy và `data/`, user thường. Cổng game 7777; cổng API quản trị 7780 chỉ trong mạng của compose; cổng API công khai 7781 (compose mở ra `127.0.0.1:GAME_PUBLIC_PORT`).
  - `tnsq-admin` (`admin/Dockerfile`): `development` chạy `npm run dev` (vite, proxy theo `ADMIN_API_UPSTREAM`); `production` build `admin/dist` rồi phát bằng nginx (không root, 8080); `/api/` và `/swagger` chuyển sang `ADMIN_API_UPSTREAM` (mặc định `http://game-server:7780`, tên dò lại qua `ADMIN_DNS_RESOLVER` mỗi 10 giây nên server khởi động lại không cần khởi động lại admin), đường dẫn khác trả `index.html`; trang tĩnh có CSP, `X-Frame-Options: DENY`, `nosniff` như khi server tự phát giao diện.
- Dev dùng chung database `game` với `cargo run` / `cargo test` trên máy (cùng container Postgres). Đang chạy `cargo test` với `TEST_DATABASE_URL` trỏ vào database này thì nên dừng container server trước.
- Trong container server nghe `0.0.0.0` nhờ `GAME_BIND_ANY=1`; compose quyết định cổng mở ra đâu (dev luôn `127.0.0.1`).
- `docker compose stop` dừng (gửi SIGINT, server dừng có trật tự: mục [Dừng server](#dừng-server); compose đặt `stop_grace_period: 45s` để Docker chờ đủ lâu); dev sửa code Rust thì `up -d --build game-server`. Tin của server gõ qua stdin không dùng được trong container.

### CI/CD

Workflow `.github/workflows/game-server.yml` ("Game Server" trong tab Actions) chạy khi push lên `main` hay mở pull
request có đổi `game-server/`, `admin/`, `web/`, `deploy/`, `Dockerfile`, `.dockerignore`, `docker-compose*.yml`; chạy
tay được.

**Push lên `main` chỉ lên môi trường development** (`dev.thapnhisuquan.com`, `admin-dev.`, cổng game 39218).
**Production** (`thapnhisuquan.com`, `admin.`, cổng game 39217) chỉ lên khi chạy tay: Actions › Game Server › Run
workflow, chọn nhánh `main`, `environment` = `production`. Thường làm: push, thử trên dev, rồi chạy production.

| Job | Làm gì |
|---|---|
| Backend | `cargo fmt --check`, `cargo clippy -D warnings`, `cargo test` (Rust 1.90.0; test PostgreSQL chạy với một Postgres dịch vụ của job qua `TEST_DATABASE_URL`) |
| Admin | `npm ci`, `npm run build` (tsc + vite) |
| Web | `npm ci`, `npm run lint`, `npm run build` (trang giới thiệu, Next.js) |
| Image | sau ba job trên, build `tnsq-server`, `tnsq-admin` (mỗi image hai target) và `tnsq-web` (target `production` cho cả hai môi trường, khác `NEXT_PUBLIC_SITE_URL`); trên `main` chỉ build bản của môi trường đang chạy và đẩy lên Docker Hub `<DOCKERHUB_USERNAME>/tnsq-*`: production tag `latest`, development tag `dev`, ghi đè bản trước (pull request build cả hai, không đẩy; chưa có secret thì chỉ build) |
| Docker Hub | sau Image, chỉ trên `main`: xoá mọi tag khác `latest`, `dev` của ba image (token cần quyền Delete; thiếu thì chỉ cảnh báo) |
| Deploy | sau Image, chỉ trên `main`, một môi trường (GitHub Environment `development` hay `production`, xem ở Code › Deployments): một kết nối SSH (mật khẩu) vào máy chủ, gửi `docker-compose*.yml`, `deploy/Caddyfile` và `.github/scripts/deploy-vps.sh` rồi chạy `deploy-vps.sh <môi trường>`; script chép compose vào `/opt/tnsq/<môi trường>`, `pull`, **sao lưu database** (dưới đây) rồi `up -d --wait` (dev thêm `--no-build`); deploy xong không lỗi thì xoá mọi image không container nào dùng (`docker image prune -af`, không đụng volume), **deploy lỗi thì giữ image cũ** để quay lại bản trước bằng tay. Chỉ lần production mới cập nhật Caddy ở `/opt/tnsq/proxy` (`caddy validate`, ghi đè, `caddy reload`; lỗi thì trả bản cũ): Caddyfile chung cho mọi tên miền, kể cả tên miền dev. Thư mục chưa có `.env` thì bỏ qua |

Cần trong Settings › Secrets and variables › Actions của repo GitHub: secret `DOCKERHUB_TOKEN` (Docker Hub › Account
settings › Personal access tokens, quyền Read & Write) và biến `DOCKERHUB_USERNAME`. Link trong trang giới thiệu: biến
(Variables) cùng tên `NEXT_PUBLIC_*` như trong [web/README.md](../web/README.md), nhúng lúc build; đổi biến thì chạy lại
workflow.

Muốn bấm duyệt trước mỗi lần lên production: Settings › Environments › `production` › Required reviewers.

Deploy cần thêm secret `VPS_HOST`, `VPS_USER`, `VPS_PASSWORD` và nên có `VPS_KNOWN_HOSTS` (dòng
`ssh-keyscan -t ed25519 <máy chủ>`; thiếu thì job tin khoá lấy lúc chạy). Thiếu ba secret đầu thì job bỏ qua, không lỗi.
File `.env` của từng thư mục chỉ tạo trên máy chủ, không đi qua CI; script chỉ thêm những biến còn thiếu:

- `.env` cũ còn `GAME_ADMIN_TOKEN`: bỏ dòng đó (bản cũ lưu `.env.bak-<giờ>`) và, nếu chưa có `GAME_ADMIN_USER`, thêm
  `GAME_ADMIN_USER=admin` với `GAME_ADMIN_PASSWORD` = secret `GAME_ADMIN_SEED_PASSWORD` (≥ 12 ký tự; không có thì ngẫu
  nhiên). Database đã có tài khoản quản trị thì sau mỗi lần deploy script xoá `GAME_ADMIN_USER` / `GAME_ADMIN_PASSWORD`.
- Chưa có `GAME_PUBLIC_SESSION_SECRET`: sinh 32 byte ngẫu nhiên ngay trên máy chủ (như `GAME_ADMIN_JWT_SECRET`, không
  in ra); xoá dòng đó rồi deploy là đổi khoá, mọi phiên đăng nhập trên web hết dùng. Mỗi lần deploy đặt lại
  `GAME_PUBLIC_PORT` (7781 production, 17781 development) và `PUBLIC_BIND_IP=127.0.0.1`.
- Chưa có `WEB_IMAGE` / `WEB_PORT`: thêm, image lấy theo `SERVER_IMAGE` (`tnsq-server` → `tnsq-web`), cổng 3000
  (production) và 13000 (development), khớp `deploy/Caddyfile`.

**Sao lưu database trước mỗi lần deploy** (`backup_db` trong `deploy-vps.sh`): sau khi `pull` được image mới và trước
khi đổi container, script chạy `pg_dump` trong container `postgres` đang chạy của môi trường đó, ghi ra
`/opt/tnsq/backups/<môi trường>-<ngày>-<giờ>.sql.gz` (thư mục 700, file 600; tên người dùng, mật khẩu lấy từ biến của
container, không in ra). Server mới tự chạy migration lúc khởi động, nên bản sao này là đường lui khi migration hay bản
mới làm hỏng dữ liệu.

- Giữ 7 bản mới nhất của mỗi môi trường, bản cũ hơn bị xoá. Mỗi bản là cả database (kể cả các bảng lịch sử): xem dung
  lượng đĩa của máy chủ khi database lớn dần.
- `pg_dump` lỗi, hay file không kết thúc bằng dòng `PostgreSQL database dump complete`, thì **deploy dừng** trước khi
  `up` (container cũ vẫn chạy) và job báo lỗi.
- Container `postgres` không chạy: môi trường **chưa có** container postgres nào và chưa có volume nào (lần deploy
  đầu) thì bỏ qua, có ghi một dòng trong log. Đã có container (đã dừng, đã chết) hay đã có volume thì database có dữ
  liệu: script khởi động riêng postgres (`docker compose up -d --wait postgres`) rồi sao lưu; không khởi động được, hay
  không hỏi được docker (`compose ps`, `compose config`, `volume ls` lỗi), thì **deploy dừng**.
- Bản dở `*.sql.gz.part` của lần chạy bị ngắt giữa chừng (cũ hơn một giờ) bị xoá ở lần deploy sau.
- Khôi phục (làm tay, server phải dừng trước): `docker compose stop game-server`, tạo lại database trống rồi
  `gunzip -c /opt/tnsq/backups/<file>.sql.gz | docker compose exec -T postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'`,
  đặt lại image của bản trước (`SERVER_IMAGE` trong `.env`, hay tag còn trên máy vì deploy lỗi không xoá image) rồi
  `docker compose up -d`.

Tên miền (`deploy/Caddyfile`; mỗi tên cần bản ghi A trỏ về máy chủ. Từ 24/12/2026 các tên web và quản trị bật proxy của
Cloudflare, Caddy chỉ tin `CF-Connecting-IP` từ dải địa chỉ của Cloudflare và tường lửa máy chủ chỉ nhận cổng 80/443 từ
các dải đó; `server.` và `server-dev.` trỏ thẳng, DNS only, vì cổng game là TCP thường):

| Tên miền | Môi trường | Vào |
|---|---|---|
| `thapnhisuquan.com` (`www.` chuyển hướng về đây) | production | web, cổng 3000; `/api/*` vào API công khai, cổng 7781 |
| `admin.thapnhisuquan.com` | production | trang quản trị, cổng 7780 |
| `dev.thapnhisuquan.com` | development | web, cổng 13000 (header `X-Robots-Tag: noindex`); `/api/*` vào cổng 17781 |
| `admin-dev.thapnhisuquan.com` | development | trang quản trị, cổng 17780 |

### Server

```sh
cargo run                                   # nghe 127.0.0.1:7777; đọc DATABASE_URL từ biến môi trường hoặc .env
cargo run -- --addr 127.0.0.1:9000          # cổng khác (hoặc GAME_SERVER_ADDR=127.0.0.1:9000)
cargo run -- --data duong/dan/world.toml    # dữ liệu thế giới khác (hoặc GAME_DATA=...); mặc định data/world.toml
cargo run -- --maps duong/dan/maps          # lưới bản đồ khác (hoặc GAME_MAPS=...); mặc định data/maps
```

Dòng đầu cho biết đang lưu ở đâu và đọc được gì: `game-server nghe TCP ở 127.0.0.1:7777 (lưu: PostgreSQL; 13 bản đồ, 42 NPC, 44 nhiệm vụ từ …/data/world.toml)`.

Trang quản trị và API quản trị (cùng tiến trình, cổng riêng, chỉ loopback; REST `/api/v1/admin` theo quy ước của ola, Swagger ở `/swagger/`; chi tiết ở [admin.md](docs/rules/admin.md)):

```sh
(cd ../admin && npm install && npm run build)                 # build giao diện một lần (admin/dist)
GAME_ADMIN_ADDR=127.0.0.1:7780 \
GAME_ADMIN_USER=quantri GAME_ADMIN_PASSWORD='mat-khau-cua-ban' \
GAME_ADMIN_UI=../admin/dist cargo run                        # mở http://127.0.0.1:7780, đăng nhập
```

| Biến | |
|---|---|
| `GAME_ADMIN_ADDR` | địa chỉ cổng quản trị; không đặt thì không mở. Chỉ nhận loopback (máy khác dùng `ssh -L 7780:127.0.0.1:7780 <máy chủ>`) |
| `GAME_ADMIN_USER`, `GAME_ADMIN_PASSWORD` | tài khoản quản trị đầu tiên: lúc khởi động, bảng tài khoản quản trị còn trống thì tạo từ hai biến này (tên 3–32 ký tự `a-z 0-9 _ . -`, mật khẩu ≥ 12 ký tự); đã có tài khoản thì bỏ qua và nhắc xoá mật khẩu. Bảng trống mà không đặt thì server không chạy. Người khác thêm ở màn Tài khoản quản trị; script gọi `POST /api/v1/admin/auth/login` lấy `accessToken` rồi gửi `Authorization: Bearer <accessToken>` (HTTP Basic đã bỏ). `GAME_ADMIN_TOKEN` đã bỏ, còn đặt thì server báo lỗi |
| `GAME_ADMIN_UI` | thư mục giao diện đã build; không đặt thì chỉ có API |
| `GAME_ADMIN_SWAGGER` | `0` tắt Swagger UI (`http://127.0.0.1:7780/swagger/`, mặc định bật) |
| `GAME_ADMIN_JWT_SECRET` | khoá ký access token (JWT) của trang quản trị, ≥ 32 ký tự (`openssl rand -hex 32`). Không đặt thì mỗi lần khởi động dùng khoá ngẫu nhiên (trang quản trị tự làm mới token bằng refresh token) |
| `GAME_LOG_DAYS` | số ngày giữ lịch sử trận và nhận, mất đồ, đập, mở, đăng nhập, nhật ký nhân vật (mặc định 60; docs/rules/admin.md#lịch-sử-trận-và-đồ) |
| `GAME_BIND_ANY` | `1` cho cổng game, cổng quản trị và cổng API công khai nghe ngoài loopback; chỉ dùng trong Docker (image đặt sẵn), nơi compose chỉ mở cổng ra `127.0.0.1` |

API công khai cho trang web (đăng ký, đăng nhập, xem tài khoản; cổng riêng, chỉ loopback, không dính gì tới API quản
trị; chi tiết ở [public-api.md](docs/rules/public-api.md)):

```sh
GAME_PUBLIC_ADDR=127.0.0.1:7781 \
GAME_PUBLIC_SESSION_SECRET="$(openssl rand -hex 32)" cargo run       # thêm GAME_PUBLIC_COOKIE_SECURE=0 nếu web không ở 127.0.0.1
(cd ../web && npm run dev)                                            # next dev chuyển /api/* vào 127.0.0.1:7781
```

### Dừng server

SIGINT (Ctrl+C, `docker compose stop`: image đặt `STOPSIGNAL SIGINT`) hay SIGTERM làm server dừng có trật tự
(`crates/server/src/shutdown.rs`, `net::serve`), theo thứ tự:

1. Thôi nhận kết nối mới (đóng cổng game).
2. Mọi kết nối, kể cả chưa đăng nhập, dừng phiên **không gửi gói nào** rồi tự rời game như mọi lần bị đẩy ra
   (`leave_game`): lưu vị trí, phút online của Phúc lợi, giờ tự động, rời trận đang đánh, ghi lúc và lý do kết thúc vào
   lịch sử đăng nhập (câu "Server bảo trì, vui lòng đăng nhập lại sau ít phút", `ProtocolError::Maintenance`), rồi mới
   đóng socket. Không gửi Kicked là cố ý (chủ game 29/12): client Unity coi Kicked là bị chặn và về màn Đăng nhập; đóng
   không kèm câu thì client coi là đứt mạng, hiện hộp "Mất kết nối, đang kết nối lại..." và tự vào lại khi server mới
   lên (thử trong 5 phút, games/README.md#kết-nối-lại), cả bản app cũ. **Trận khiêu chiến đang đánh dở thì huỷ**, không bên nào bị coi là bỏ
   trận (mọi kết nối cùng bị đẩy ra, kết nối nào rời trước là ngẫu nhiên): phần thưởng đang giữ hoàn đủ cho cả hai ngay
   lúc đó, không cộng thắng thua, trận xếp hạng không ghi điểm và không tính trận, trận Tàn Sát của Tranh Bá không ghi
   điểm (`arena::void`). Trận đã có kết quả trên bàn cờ trước lúc dừng thì khép như thường.
3. Chờ mọi kết nối xong, tối đa 15 giây (`shutdown::CONNECTIONS_WAIT`).
4. Ghi phần sổ sứ quân chỉ có trong bộ nhớ (một lần quét nền cuối: Thanh thế của các trận thắng, chat kênh, việc còn
   trong hàng việc) và, **cùng lúc** (sổ sứ quân kẹt vì database treo không làm thư quà boss mất lượt gửi), gửi nốt thư
   quà đang chờ trong bộ nhớ: phần quà boss thế giới còn trong bể (kể cả phần đang chờ thử lại; phiên boss vừa hết mà
   đồng hồ boss chưa kịp xử lý thì thưởng sứ quân và lịch sử phiên của nó cũng được giao ở đây), đống đồ của boss lang
   thang vừa chết; rồi chờ các việc gửi dở (thư quà chia boss lang thang, thưởng sứ quân và lịch sử phiên của boss, thư
   thưởng Tiễu phỉ của lượt vừa kết thúc, thư của thông báo hẹn giờ, ngày vào game). Cả bước tối đa 10 giây
   (`shutdown::FLUSH_WAIT`); quá hạn thì log ghi phần nào chưa xong.
5. Task ghi lịch sử ghi nốt mọi dòng đang chờ trong hàng đợi (trận, đồ, đập mở, đăng nhập, nhật ký), tối đa 10 giây.
6. Thoát mã 0.

Tín hiệu thứ hai trong lúc đang dừng thì thoát ngay (mã 130), bỏ phần chưa lưu. Docker mặc định chỉ chờ 10 giây rồi
SIGKILL, nên `docker-compose.yml` đặt `stop_grace_period: 45s` (lớn hơn 15 + 10 + 10).

| Lúc dừng | |
|---|---|
| Không mất | vị trí, phút online, giờ tự động của người đang chơi; mọi thao tác đã xong (mỗi thao tác một transaction); lịch sử trận, đồ, đập mở, đăng nhập, nhật ký đang chờ ghi; phần quà boss thế giới và boss lang thang đang chờ gửi, thay đổi sứ quân chỉ ở bộ nhớ (Thanh thế của các trận thắng gần nhất, chat kênh sứ quân) khi database còn chạy; thư quà Tranh Bá, Tiễu phỉ, 12 châu, Mốc tiêu Kim, Noel (danh sách chờ nằm trong database, lần khởi động sau gửi tiếp) |
| Mất, như trước | trận đánh quái đang dở (tính như bỏ trận); trận khiêu chiến, xếp hạng, Tàn Sát đang dở (huỷ: không ai thắng thua, không điểm; phần thưởng khiêu chiến hoàn đủ cả hai ngay lúc dừng, lần hoàn lỗi database thì lần khởi động sau hoàn bằng thư); đồ đang nằm trên đất; phiên boss thế giới đang mở và máu boss bản đồ (bảng sát thương của phiên chưa hết); sát thương Đại Thú Vương chưa tới lần ghi kế (`flush_secs`); lời mời sứ quân, khiêu chiến đang chờ trả lời; hàng chờ và phiên Đấu Trường xếp hạng đang ghép |
| Mất khi quá hạn | kết nối chưa rời game sau 15 giây (database treo): phần chưa lưu của kết nối đó; sổ sứ quân chưa ghi, thư quà boss gửi lỗi (database lỗi) hay việc gửi dở quá 10 giây: ghi `error!` (thư quà boss kèm nhân vật, phiên) |

**Việc nền chết thì server tự dừng.** Các việc chạy suốt đời server (đồng hồ boss, Chợ trời hết hạn, ghi lịch sử, việc
nền sứ quân, Tranh Bá, Đấu Trường xếp hạng… danh sách ở `net::start_tasks`) được trông bởi `shutdown::Supervisor`: việc
nào panic hay tự thoát thì server ghi `error!` có tên việc và câu panic, dừng có trật tự như trên rồi thoát mã 3; cổng
quản trị, cổng API công khai dừng, hay không nhận được kết nối game nữa, cũng vậy. Docker (`restart: unless-stopped`,
production `always`) chạy lại cả server. Trước đây server chạy tiếp mà thiếu việc đó mãi (ví dụ không ghi lịch sử nữa)
tới lần khởi động sau. Việc chỉ chạy một lần lúc khởi động (hoàn tiền khiêu chiến dở dang) panic thì chỉ ghi log.

### Biến môi trường

Server đọc tham số dòng lệnh, rồi biến môi trường, rồi file `.env` ở thư mục đang chạy (biến môi trường thắng `.env`). Lúc khởi động kiểm mọi biến một lượt (`crates/bin/src/config.rs`): sai thì in hết các lỗi cùng lúc và không chạy; biến `GAME_*` không biết tên (gõ sai) chỉ cảnh báo. Lỗi của `DATABASE_URL` không in giá trị (có mật khẩu).

| Biến | Mặc định | Hợp lệ |
|---|---|---|
| `GAME_SERVER_ADDR` (`--addr`) | `127.0.0.1:7777` | `ip:cổng`; ngoài loopback chỉ khi `GAME_BIND_ANY=1` |
| `GAME_DATA` (`--data`) | `data/world.toml` | file có thật (nội dung kiểm khi nạp) |
| `GAME_MAPS` (`--maps`) | `data/maps` | thư mục có `maps.toml` |
| `DATABASE_URL` | trống: lưu trong bộ nhớ | `postgres://người_dùng:mật_khẩu@máy:cổng/database` (hay `postgresql://`) |
| `GAME_DB_CONNECTIONS` | `10` | số nguyên 1–500: số kết nối tối đa tới PostgreSQL. Mỗi thao tác của người chơi giữ một kết nối suốt transaction, đông người thì các thao tác xếp hàng chờ kết nối; cộng với các kết nối khác phải dưới `max_connections` của PostgreSQL (mặc định 100) |
| `GAME_BIND_ANY` | `0` | `0/1`, `true/false`, `on/off`, `yes/no`; chỉ dùng trong Docker |
| `GAME_LOG_DAYS` | `60` | số nguyên 1–3650 |
| `RUST_LOG` | `info` | mức log (`tracing`), ví dụ `debug`, `warn`, `game_server=debug,info`; chỉ đọc từ biến môi trường, không đọc `.env` (docs/rules/code.md#log) |
| `GAME_ADMIN_ADDR`, `GAME_ADMIN_USER`, `GAME_ADMIN_PASSWORD`, `GAME_ADMIN_UI`, `GAME_ADMIN_SWAGGER`, `GAME_ADMIN_JWT_SECRET` | không mở cổng quản trị | bảng trên; tên và mật khẩu đặt cùng nhau, `GAME_ADMIN_UI` phải có `index.html`, `GAME_ADMIN_SWAGGER` như `GAME_BIND_ANY`, `GAME_ADMIN_JWT_SECRET` ≥ 32 ký tự |
| `GAME_PUBLIC_ADDR`, `GAME_PUBLIC_TRUST_PROXY`, `GAME_PUBLIC_REQUESTS_PER_MIN`, `GAME_PUBLIC_SESSION_SECRET`, `GAME_PUBLIC_COOKIE_SECURE`, `GAME_PUBLIC_LOGIN_FAILS` | không mở API công khai | [public-api.md](docs/rules/public-api.md#biến-môi-trường); `GAME_PUBLIC_ADDR` như `GAME_SERVER_ADDR`, cờ như `GAME_BIND_ANY`, số nguyên không âm, khoá ≥ 32 ký tự |
| `GAME_CONNS_PER_IP` … `GAME_LIMIT_LOOPBACK` | [limits.md](docs/rules/limits.md) | số nguyên không âm |
| `GAME_PORT`, `GAME_ADMIN_PORT`, `GAME_PUBLIC_PORT`, `PUBLIC_BIND_IP`, `SERVER_IMAGE`, `ADMIN_IMAGE` | `7777`, `7780`, `7781`, `127.0.0.1`, `tnsq-server`, `tnsq-admin` | chỉ `docker-compose.yml` ở gốc repo dùng (cổng mở ra máy, image) |

Client mẫu, trong terminal khác (đăng ký, đăng nhập, tạo nhân vật, vào game, đi bộ tới NPC, làm nhiệm vụ đầu):

```sh
cargo run --example try_client                                                      # tài khoản nguoichoi01 / matkhau1
cargo run --example try_client -- 127.0.0.1:7777 tenkhac01 matkhau2 "Trần Thủ Độ"   # tài khoản, mật khẩu, tên nhân vật
```

### Kiểm tra

```sh
cargo test                                                           # mọi crate, server thật qua TCP (bộ nhớ)
TEST_DATABASE_URL=$(sed -n 's/^DATABASE_URL=//p' .env) cargo test   # thêm các luồng trên PostgreSQL
cargo clippy --workspace --all-targets -- -D warnings
cargo fmt --all --check
```

`cargo test -p game-core` chỉ chạy luật (nhanh, không cần mạng hay database).

`tests/vectors/protocol.txt`: vector byte dùng chung với client Unity (giá trị mẫu → byte, sinh bởi
`crates/server/src/packets/vectors.rs`; test C# `NetVectorTests` trong `games/` đọc cùng file). `cargo test` kiểm file
khớp gói server đang gửi; đổi gói có chủ ý thì `WRITE_VECTORS=1 cargo test -p game-server vectors` rồi sửa client C#.

## Cấu trúc

```
game-server/
  Cargo.toml          workspace: 7 crate + crate test
  data/               world.toml (thế giới), maps/*.bin (lưới ô), maps.toml
  docs/rules/         luật và số đo của game gốc, mỗi tính năng một file (bảng ở mục Luật)
  crates/
    protocol/         game-protocol: Reader, Writer, opcode (opcodes.rs), khung gói; đọc/ghi khung qua tokio sau feature "io"
    core/             game-core: luật game thuần, không mạng, không database, không giao thức
      src/action/       Outcome (kết quả một thao tác), GameError, CommonError, Notice, trait Msg (khoá i18n của lời)
      src/common/       dùng chung: time (now_ms, HOUR_MS…), kinds (Element, Quality, ItemPlace)
      src/model/        Character, BagItem, Equipped, Player… (kiểu dữ liệu chung)
      src/data/         Catalog: đọc world.toml, mỗi phần tự kiểm dữ liệu (check_*)
      src/<tính năng>/  mod.rs (luật), messages.rs (enum lời), config.rs (phần của world.toml, nếu có), tests.rs
    i18n/             game-i18n: câu cho người chơi theo ngôn ngữ, locales/<tính năng>/vi.toml, hàm tr (docs/rules/i18n.md)
    storage/          game-storage: trait Store, MailStore, MarketStore, AdminStore, ConfigStore; memory/, postgres/; migrations/
    server/           game-server: thư viện cổng game TCP
      src/net.rs        nghe TCP, khung gói, gửi gói, đóng kết nối; `serve` khởi động các việc nền và dừng có trật tự
      src/shutdown.rs   công tắc dừng server, đếm kết nối và việc gửi dở, `Supervisor` trông các việc nền (mục "Dừng server")
      src/router.rs     vòng một kết nối: thứ tự Hello → đăng nhập → vào game, chặn trong trận, chọn handler theo opcode
      src/session.rs    Shared (dùng chung), Conn (một kết nối), act() chạy một thao tác trong transaction, send_outcome, notice_with
      src/text.rs       dịch enum lời sang câu (game_i18n)
      src/catalog_cell.rs  catalog đổi được lúc chạy (bản sửa của quản trị viên), `Shared::cat()`, shop_version
      src/handlers/     xử lý gói của client, mỗi tính năng một file
      src/packets/      tạo thân gói server gửi (và client::… đọc lại, cho test), mỗi tính năng một module; snapshots.rs
      src/tasks/        việc chạy nền: đồng hồ boss, dọn đồ trên đất, chợ hết hạn, báo sự kiện bắt đầu và kết thúc (thêm việc
                        chạy suốt đời server thì ghi vào `net::start_tasks`; việc ngắn phải xong trước khi tắt dùng `Shared::spawn_job`)
      src/presence/     ai đang ở bản đồ nào, gửi gói cho người khác
      src/accounts/, characters/, limits/   đăng ký, đăng nhập, tạo nhân vật, giới hạn theo IP
      src/events/       sự kiện cả server (% Xu, EXP, tỉ lệ rơi): mức gốc và lịch, lưu trong database
      src/lib.rs        `admin_support`: phần bên trong server mà crate admin được dùng
      examples/try_client.rs
    admin/            game-admin: API quản trị HTTP (axum) ở cổng riêng, REST /api/v1/admin, Swagger, phát trang admin/dist
      src/lib.rs        Config (GAME_ADMIN_*), router, bảng route và OpenAPI
      src/api.rs        envelope như ola, Page, phần chung của OpenAPI
      src/auth.rs       đăng nhập (tên + mật khẩu), access token JWT + refresh token xoay vòng, chặn đoán mật khẩu, giới hạn tần suất
      src/jwt.rs        ký và kiểm JWT HS256
      src/accounts.rs   tài khoản quản trị: băm PBKDF2, tài khoản đầu tiên, tạo, khoá, đặt lại mật khẩu
      src/view.rs, actions.rs, events.rs   API xem; lệnh ghi có lịch sử; boss, kiểm world.toml, mô phỏng
      src/config.rs, drops.rs, shops.rs, server_events.rs   cấu hình sửa lúc chạy; xem trước đồ rơi; NPC cho cửa hàng; sự kiện và lịch
    public/           game-public: API công khai cho trang web (axum) ở cổng riêng: đăng ký, đăng nhập (cookie JWT), /me; docs/rules/public-api.md
      src/lib.rs        Config (GAME_PUBLIC_*), router; api.rs envelope + lỗi JSON; ip.rs IP thật, request/phút, lần sai
      src/register.rs, account.rs, session.rs   đăng ký; đăng nhập, /me, đăng xuất; token và cookie
    bin/              game-bin: file chạy `game-server` (src/main.rs), mở cổng game, cổng quản trị và API công khai trong một tiến trình; src/config.rs đọc và kiểm biến môi trường, .env
  tests/              game-tests: mọi test TCP (server thật, client qua socket), common/, sample-world.toml
  tools/              script sinh dữ liệu (shops-from-docs.py, items-from-data.py, items-catalog.py, skills-to-toml.py…)
```

Hướng phụ thuộc: `core` không dùng crate nào của project; `i18n` và `storage` dùng `core`; `server` dùng cả bốn; `admin` dùng `server` (chỉ API công khai và `admin_support`), `server` không biết gì về `admin`; `public` dùng `server` (chỉ API công khai), không dùng `admin`; `bin` ghép `server`, `admin` và `public`; `tests` chỉ dùng API công khai. Compiler giữ ranh giới này: luật trong `core` không gọi được mạng hay database.

| Muốn sửa | Ở đâu |
|---|---|
| Luật, công thức của một tính năng | `crates/core/src/<tính năng>/mod.rs`, test ở `tests.rs` cạnh nó |
| Câu báo cho người chơi | enum ở `crates/core/src/<tính năng>/messages.rs`, câu ở `crates/i18n/locales/<tính năng>/vi.toml` ([i18n.md](docs/rules/i18n.md)) |
| Số liệu trong world.toml và cách kiểm | `crates/core/src/<tính năng>/config.rs` hay `crates/core/src/data/` |
| Bố cục một gói server gửi | `crates/server/src/packets/<tính năng>`; test chụp byte ở `packets/snapshots.rs` |
| Đọc gói client gửi, gọi luật, trả lời | `crates/server/src/handlers/<tính năng>.rs` |
| Bảng cơ sở dữ liệu | migration mới trong `crates/storage/migrations/`, code ở `crates/storage/src/postgres/` và bản bộ nhớ ở `memory/` |
| Thêm opcode | `crates/protocol/src/opcodes.rs` và bảng Giao thức dưới đây |
| Một endpoint quản trị | `crates/admin/src/` (`view.rs` xem, `actions.rs` lệnh ghi có lịch sử, `events.rs` boss, mô phỏng, `config.rs` cấu hình, `server_events.rs` sự kiện), handler có `#[utoipa::path]`, `routes!` trong `crates/admin/src/lib.rs`, rồi `UPDATE_OPENAPI=1 cargo test -p game-admin openapi` (cập nhật `docs/admin-openapi.json`); kiểu TS trong `../admin/src/types/index.ts`, bảng trong `docs/rules/admin.md` |

Unit test nằm trong file `tests.rs` riêng cạnh mỗi module (Rust chỉ cho unit test gọi hàm nội bộ khi cùng crate). Test qua TCP nằm ở crate `tests/`, mỗi tính năng lớn một file (`tcp.rs`, `boss_tcp.rs`, `ground_tcp.rs`, `mail_tcp.rs`, `smith_tcp.rs`, `daily_tcp.rs`, `limits_tcp.rs`, `ranking_tcp.rs`, `welfare_tcp.rs`, `open_tcp.rs`, `lucky_tcp.rs`, `auto_tcp.rs`, `elder_tcp.rs`, `activity_tcp.rs`, `gear_tcp.rs`, `craft_tcp.rs`, `bagitems_tcp.rs`, `admin_http.rs`, `admin_config_http.rs`, `metrics_tcp.rs`).

Comment trong code chỉ giữ điều code không tự nói được (thứ tự khoá, vì sao một bước phải trước bước khác, đơn vị). Luật và số đo của game gốc nằm ở `docs/rules/`, kèm nhãn [Đo] (đo trên game gốc), [Suy luận], [Đoán] và link tới tài liệu điều tra `docs/app/events/`.

## Thêm một tính năng mới

Quy tắc chung (tầng, enum lời, số là enum, hàm dùng chung, test): [docs/rules/code.md](docs/rules/code.md). Lời cho người
chơi: [docs/rules/i18n.md](docs/rules/i18n.md).

Ví dụ: tính năng **Bạn bè** (kết bạn, danh sách, xoá). Làm theo thứ tự này; mỗi bước chạy `cargo test` được.

1. **Luật và số đo.** Viết `docs/rules/friends.md`: luật của game gốc (giới hạn số bạn, câu báo…) với nhãn [Đo]/[Đoán] và link tới tài liệu điều tra.
2. **Opcode.** Chọn một dải 10 số còn trống (đã dùng: 1–32, 40–42, 50–56, 60–61, 70–74, 80–87, 90–95, 100–102, 110–119, 120–125, 130–131, 140–144, 150–151, 160–161, 170–173, 180–181, 200–201, 210, 220–225, 230–232, 240–244, 250–252, 254–255, 260–265, 270–271, 280–281, 290–292, 300–301, 310–312, 320–322, 330–332, 340–341, 350, 360) và thêm hằng vào `crates/protocol/src/opcodes.rs`, một khối cho `c2s`, một khối cho `s2c`, có một dòng doc ở đầu khối.
3. **Luật trong `core`.** Tạo `crates/core/src/friends/`:
   - `mod.rs`: kiểu dữ liệu và hàm luật thuần, nhận `&Catalog`, `&mut Player` (hay dữ liệu riêng), giờ `now` nếu cần và `&mut Outcome`; trả `Result<_, GameError>`. Không gọi mạng hay database, không ghép câu.
   - `messages.rs`: `FriendsError` (từ chối) và `FriendsNotice` (thông báo), cài `Msg` với khoá `friends.*`; thêm vào `GameError` / `Notice` (`crates/core/src/action/`). Câu ở `crates/i18n/locales/friends/vi.toml`; thêm enum vào `all_messages()` của `crates/i18n/src/tests.rs`. Mẫu: `inventory/messages.rs`.
   - Mã có nghĩa (loại, trạng thái…) là enum có `from_id`/`id`, không so số trần.
   - `config.rs` nếu có số trong world.toml: struct `serde` có `#[serde(default)]`, và hàm `problems(cat, &mut out)` kiểm dữ liệu.
   - `tests.rs`: test luật, gồm mọi số đo trong `docs/rules/friends.md`; so lỗi và thông báo bằng enum, không so câu.
   - Khai `pub mod friends;` trong `crates/core/src/lib.rs`. Có `config.rs` thì thêm trường vào `Catalog` (`crates/core/src/data/catalog.rs`) và gọi `crate::friends::problems` trong `Catalog::problems`.
4. **Lưu trữ** (nếu cần bảng mới). Thêm migration `crates/storage/migrations/00NN_friends.sql` (số tiếp theo sau `0001_init.sql`; không sửa migration đã có). Thêm trait `FriendStore` ở `crates/storage/src/friends.rs`, cài cho `MemoryStore` (`memory/`) và `PgStore` (`postgres/`), rồi thêm vào ràng buộc của `Store` trong `store.rs`. Thao tác đổi cả nhân vật lẫn bảng mới thì chạy trong một transaction và khoá dòng nhân vật trước (như `postgres/mail.rs`). Dữ liệu chỉ thuộc một nhân vật và đọc cùng nhân vật thì đưa vào `Player` và `update_player` thay vì trait mới.
5. **Gói server gửi.** Tạo `crates/server/src/packets/friends/mod.rs`: hàm `*_body(...) -> Vec<u8>` dùng `Writer`, và module `client` với hàm đọc lại từng gói (`Reader`) cho test; khai trong `packets/mod.rs` và cho `client.rs` re-export. Thêm một test chụp byte vào `packets/snapshots.rs`.
6. **Xử lý gói.** Tạo `crates/server/src/handlers/friends.rs`: đọc gói bằng `Reader` (`rd.list_u8`, `rd.flag()`; sai bố cục thì `bad_layout(w, "TênGói")`), thông báo riêng bằng `notice_with(w, &msg)`, từ chối gói đang xử lý bằng `refuse_with(w, conn, &msg)` (Notice rồi Refused, [docs/rules/protocol.md](docs/rules/protocol.md#từ-chối-một-yêu-cầu)), lỗi đóng kết nối bằng `fail_with(w, &msg)`, gọi luật qua `act(w, shared, conn, peer, |cat, p, out| friends::…)` để chạy trong transaction của nhân vật (luật trả lỗi thì `act` tự gửi Notice và Refused), rồi gửi gói và `send_outcome`. Khai trong `handlers/mod.rs`. Trong `crates/server/src/router.rs`: thêm opcode vào danh sách cần đã vào game, vào danh sách chặn khi đang trong trận nếu cần, và một nhánh trong `match` gọi handler. Gói cho người chơi khác đi qua `presence` (`send_to`, `send_on_map`).
7. **Việc chạy nền** (nếu có, như hết hạn): `crates/server/src/tasks/friends.rs`, chạy bằng `tokio::spawn` trong `serve` (`net.rs`). Không giữ `Mutex` qua `.await`.
8. **Test TCP.** `tests/friends_tcp.rs` (thêm `[[test]]` vào `tests/Cargo.toml`): hai người chơi thật qua socket, dùng `common::` để đăng ký và vào game; có một luồng trên PostgreSQL nếu tính năng ghi database (chạy khi có `TEST_DATABASE_URL`, xem `tests/mail_tcp.rs`).
9. **Tài liệu.** Thêm các dòng vào bảng Giao thức dưới đây, thêm `docs/rules/friends.md` vào bảng Luật, cập nhật Việc tiếp theo và `docs/remake/roadmap.md`.
10. **Kiểm tra trước khi xong.** `cargo fmt --all --check`, `cargo clippy --workspace --all-targets -- -D warnings`, `cargo test` cả với `TEST_DATABASE_URL`. Các test chụp byte cũ phải qua nguyên: gói cũ không được đổi một byte nào khi thêm tính năng mới.

## Giao thức (phiên bản 1)

Một gói trên TCP:

```text
[u32 BE  N        ]  độ dài, tính cả 2 byte opcode; 2 ≤ N ≤ 65.536
[u16 BE  opcode   ]
[N − 2 byte dữ liệu]
```

Trong dữ liệu: số nguyên big-endian; `str` là `u16 BE số byte` rồi các byte UTF-8. Gói thừa hoặc thiếu byte bị coi là sai.

**Khối nhân vật** (dùng trong CreateResult, CharacterInfo): `str tên, u8 mã hệ (1 Hỏa, 2 Lôi, 4 Thủy), u16 cấp, u8×6 lựa chọn (giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ)`.

### Client → Server

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Hello | `u16 phiên bản giao thức` (= 1; server chỉ nhận 1 (`MIN_PROTOCOL_VERSION` = `PROTOCOL_VERSION`), Welcome nhắc lại số của client; số đặt lại về 1 ngày 26/12/2026 trước khi mở game: mọi đổi bố cục của các số 2–21 lúc làm (các chỗ "giao thức N" trong bảng và docs/rules là lịch sử đó) đều nằm trong giao thức 1; rồi tuỳ chọn máy `u8 nền tảng, str tên máy, str hệ điều hành, str mã máy` ([device.md](docs/rules/device.md#mã-máy))). Phải là gói đầu tiên. Client chào bằng 0 hay một số cũ 2–21 (`RETIRED_PROTOCOLS`): Error "Phiên bản game đã cũ, vui lòng cập nhật bản mới (server dùng giao thức 1)"; số khác: Error "Phiên bản giao thức không hỗ trợ (server dùng 1)" |
| 2 | Register | `str tên đăng nhập, str mật khẩu, str nhập lại, str họ và tên, str ngày sinh (yyyy-MM-dd), str email (chỉ Gmail)` |
| 3 | Login | `str tên đăng nhập, str mật khẩu`; client có ô mã đăng nhập hay có vé thêm `u32 mã, str đáp án` ở cuối (mã 0: đáp án là vé). Xem [Mã xác nhận khi đăng nhập](docs/rules/register-guard.md#mã-xác-nhận-khi-đăng-nhập) |
| 4 | Ping | `u32 số bất kỳ` |
| 5 | EnterGame | rỗng. Cần đăng nhập |
| 6 | CharacterOptions | rỗng. Cần đăng nhập |
| 7 | CreateCharacter | `str tên nhân vật, u8×6 chỉ số lựa chọn`. Cần đăng nhập |
| 8 | TalkNpc | `u32 mã NPC`. Cần đã vào game (EnterGame có nhân vật). Phải đứng trong 3 ô quanh NPC. Trả NpcSay: lời nhiệm vụ với nút OK, hay lời và menu gốc của NPC ([Hộp thoại NPC](docs/rules/npc-menu.md)) |
| 9 | Move | `u16 x, u16 y, u8 trạng thái, u8 hướng`: chân ở vị trí mới, trạng thái như `c2s/1169` của game gốc (0 đứng, 1 chạy, 2 trên thang, 3 rời thang, 5 nhảy lên, 6 rơi, 7 chạm đất, 8 bám thang), hướng 0 trái, 1 phải. Bản cũ chỉ `u16 x, u16 y` vẫn nhận (đi ngang là chạy, không thì đứng). Trạng thái hay hướng lạ là sai giao thức. Cần đã vào game. Hợp lệ thì server không trả gì; không thì trả Position. Xem [Kiểm tra di chuyển](docs/rules/movement.md) |
| 10 | UsePortal | `u32 mã cổng`. Cần đã vào game. Phải đứng trong 2 ô quanh cổng. Cổng thường: bản đồ đến phải không "chưa mở", đủ cấp, đã nhận nhiệm vụ mở bản đồ đó (lời từ chối của game gốc, [Khoá bản đồ](docs/rules/movement.md#khoá-bản-đồ)). Biển "Bản đồ", "Trở Về", "Sơn Vi" (`kind = "world_map"`): trả WorldMap với mở = 1, không đổi chỗ. Cổng `kind = "closed"`: Notice "Không thể chuyển khu vực" |
| 11 | Challenge | `u32 mã spawn` (con quái trong gói Mobs). Phải đứng trong 3 ô quanh quái; quái sẵn sàng |
| 12 | BattleMove | `u8 r1, u8 c1, u8 r2, u8 c2, u32 seq`: đổi chỗ hai ô kề nhau (hàng 0 ở trên); `seq` = số thứ tự của gói trận mới nhất client đã nhận (0 sau BattleStart). `seq` khác số server gửi gần nhất: bỏ, không trả lời ([số thứ tự gói trận](../docs/app/battle-screen.md#số-thứ-tự-gói-trận)). Nước sai hay chưa tới lượt chỉ bị báo (Notice) |
| 13 | Flee | rỗng. Bỏ chạy: không thưởng |
| 14 | UseItem | `u8 ô túi`. Ngoài trận: hồi HP (bình chỉ có nội lực thì chỉ dùng trong trận), Tăng Kinh Nghiệm bật x2 EXP, Ẩn Binh Phù khoá EXP (rồi Effects), Túi vải mở thêm 6 ô (rồi CharacterInfo và cả Bag với sức chứa mới, [Túi vải](docs/rules/items.md#túi-vải)), Tẩy Tủy Đan trả điểm tiềm năng, Tẩy Kinh Đan trả điểm kỹ năng (rồi CharacterInfo, Skills, BagSlots; [Tẩy điểm](docs/rules/characters.md#tẩy-điểm)). Trong trận, ở lượt mình: `u8 ô túi, u32 seq` (như BattleMove; thiếu hay sai `seq` thì bỏ, không trả lời), chỉ bình, hồi HP/nội lực rồi mất lượt |
| 15 | Equip | `u8 ô túi`: mặc món đó (đồ cũ cùng ô trang bị về chỗ vừa trống) |
| 16 | Unequip | `u8 ô trang bị` (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền, 6 thú cưng, 7 cánh, 8 cải trang): cởi vào túi |
| 17 | AddPoints | `u8 tiềm năng (0 Cường Lực, 1 Thân Pháp, 2 Nội Lực, 3 Thể Lực), u16 số điểm` |
| 18 | OpenShop | `u32 mã NPC`. Phải đứng gần NPC có cửa hàng. Trả Shop (mọi cửa hàng của NPC) |
| 19 | Buy | `u32 mã NPC, u16 mã cửa hàng, u32 ô cửa hàng, u16 số lượng` (1–999; trang bị chỉ 1). Đứng gần, đủ tiền của dòng đó, túi đủ chỗ. Xem [Cửa hàng](docs/rules/shops.md) |
| 20 | Sell | `u32 mã NPC, u8 ô túi, u16 số lượng`. Đứng gần NPC có cửa hàng. Món khoá hay chưa khoá đều bán ra Xu. Game gốc không có bán cho NPC; đây là của bản làm lại |
| 21 | LearnSkill | `u32 mã kỹ năng`: học hoặc nâng một cấp (tốn điểm kỹ năng của cấp đó, 1–5) |
| 22 | BattleSkill | `u32 mã kỹ năng, u32 seq`: dùng trong trận ở lượt mình (`seq` như BattleMove) |
| 23 | NpcChoose | `u32 mã NPC, u8 mã dòng`: bấm một nút của hộp thoại NPC đang mở (NpcSay cuối). Mã 255: [quay lại](docs/rules/npc-menu.md#quay-lại) menu cha. Luôn có một gói tắt hộp chờ của client: nút có menu con thì NpcSay mới; Đổi Kim, Nhiệm vụ hàng ngày, Điểm năng động của Hương Lão thì menu con server dựng, chọn là làm ngay (Notice, rồi CharacterInfo khi đổi được; nhiệm vụ ngày thì Notice và DailyQuest, Hoàn thành thì DailyQuest, CharacterInfo rồi NpcClose); Mã quà tặng thì GiftCodeOpen rồi NpcClose ([Dòng server tự làm](docs/rules/npc-menu.md#dòng-server-tự-làm)); việc chưa có thì Notice; OK, sai NPC hay sai mã dòng thì NpcClose (không làm gì). Phải còn đứng gần NPC; không trong trận ([Hộp thoại NPC](docs/rules/npc-menu.md)) |
| 25 | HideHat | `u8 ẩn (0, 1)`: ô Ẩn Nón của Bản thân (như `c2s/7 u8 0; u8 ẩn` của game gốc). Lưu theo nhân vật, trả CharacterInfo, cả khu nhận PlayerLook. Dùng được trong trận. Xem [Ẩn Nón](docs/rules/items.md#ẩn-nón) |
| 26 | WorldMap | rỗng: xin Bản đồ thế giới (như `c2s/11 "M99"` lúc mở bảng). Trả WorldMap với mở = 0. Dùng được trong trận |
| 27 | EnterRegion | `u8 dòng` (0 là bản đồ 1, dòng = mã bản đồ − 1): Vào thành trên Bản đồ thế giới (như `c2s/13 ("M99", dòng)`), từ bất cứ đâu, kể cả bản đồ đang đứng. Không trong trận. Kiểm như cổng thường (chưa mở, cấp, nhiệm vụ); được thì như UsePortal: Map (chỗ đến chung `arrive_x`, `arrive_y` của `[world_map]`, thả xuống mặt đứng), Zone, Mobs… Dòng không có: "Không thể chuyển khu vực" |
| 28 | BattleChat | `str chữ`: chat trong trận khiêu chiến, cả xếp hạng ([Chat trong trận](docs/rules/arena.md#chat-trong-trận)). Làm sạch và giới hạn tần suất như kênh bản đồ (chung thùng với kênh bản đồ); đối thủ và người xem nhận s2c BattleChat, người nói không nhận lại. Câu bị từ chối (trống, quá dài, quá nhanh): người nói nhận s2c BattleChat mã 0 với lời từ chối, không phải Notice. Không trong trận khiêu chiến (trận quái, đang xem, ngoài trận): Notice "Không ở trong trận" |
| 29 | HideCostume | `u8 ẩn (0, 1)`: ô Ẩn Cải Trang của Bản thân (như `c2s/7 u8 2; u8 ẩn` của game gốc 1.2.1). Lưu theo nhân vật, trả CharacterInfo và Costume, cả khu nhận PlayerLook. Client chỉ gửi sau khi nhận Costume. Xem [Ẩn Cải Trang](docs/rules/items.md#ẩn-cải-trang) |
| 30 | EndEffect | `u8 loại` như gói Effects, hiện chỉ 2 (khoá EXP của Ẩn Binh Phù): gỡ sớm. Trả Effects và Notice; không còn hiệu ứng thì không trả lời. Dùng được trong trận. Client chỉ gửi khi đang thấy hiệu ứng đó. Xem [Khoá EXP](docs/rules/items.md#khoá-exp) |
| 31 | HideStats | `u8 ẩn (0, 1)`: ô Ẩn Chỉ Số ở tab Chỉ số của Bản thân (như `c2s/7 u8 3; u8 ẩn` của game gốc 1.2.1). Lưu theo nhân vật, trả StatsHidden của mình. Dùng được trong trận. Client chỉ gửi sau khi nhận StatsHidden. Xem [Ẩn Chỉ Số](docs/rules/social.md#ẩn-chỉ-số) |
| 32 | UseMany | `u8 ô túi, u16 số món` (≥ 1). App chỉ gửi khi SmithFeatures có bit 1. Dùng nhiều món cộng dồn được một lần (x2 EXP, Bình Kinh Nghiệm, Ẩn Binh Phù, Bùa Tự Động): hiệu ứng nhân N, trừ N món của chồng ở ô đó (xin hơn chồng thì dùng hết chồng), trả như UseItem với **một** Notice, tên món ghi "N Tên món" ("Đã dùng 3 Tăng Kinh Nghiệm: …"). Bình Kinh Nghiệm ở cấp tối đa chỉ lấy đủ bình cho đầy thanh EXP. Món khác xin hơn 1 thì Notice + Refused. Chỉ ngoài trận. App chỉ gửi khi chồng có từ 2 món. Xem [Dùng nhiều](docs/rules/items.md#dùng-nhiều) |
| 40 | Repair | `u8 nơi (0 đang mặc, 1 túi), u8 ô`: sửa món về đầy độ bền, tốn `equip.hammers` búa của món (như `c2s/48` của game gốc). Không trong trận |
| 41 | DropItem | `u8 ô túi`: vứt bỏ cả ô, món bị huỷ (như `c2s/1186` action 2). Không trong trận |
| 42 | SortBag | rỗng: dồn các món về đầu túi, giữ thứ tự (như `c2s/1257`); server gửi lại Bag, Durability. Không trong trận |
| 50 | Chat | `u8 kênh (0 bản đồ, 1 thế giới, 3 sứ quân), str nội dung`. Kênh khác là sai giao thức; kênh 3 khi chưa ở sứ quân: Notice "Bạn chưa ở sứ quân nào". Tin trống, dài quá, gửi quá nhanh: chỉ bị báo (Notice). Xem [Nhiều người chơi](docs/rules/multiplayer.md) |
| 60 | DailyMenu | `u32 mã NPC`: mở menu "Nhiệm vụ hàng ngày" của NPC giao nhiệm vụ ngày (Hương Lão, 102). Đứng gần (3 ô), không trong trận. Trả DailyMenu. Client Unity không dùng: nó mở menu qua NpcChoose (dòng 2 của Hương Lão), như `s2c/57` của game gốc |
| 61 | DailyAction | `u32 mã NPC, u8 việc` (0 Nhận nhiệm vụ, 1 Hoàn thành nhiệm vụ, 2 Hủy nhiệm vụ hiện tại). Không làm được thì chỉ bị báo (Notice) |
| 70 | BossBoard | `u32 mã spawn` của boss thế giới (0: boss thế giới đầu tiên, cho nút Bạch Hổ khi client chưa biết spawn): hỏi bảng công trạng (như `c2s/1275` của game gốc). Dùng được cả trong trận. Trả BossBoard; spawn không phải boss thế giới thì Notice. Xem [Boss nhiều người](docs/rules/boss.md) |
| 73 | BossHistory | `u32 mã spawn (0: boss thế giới đầu tiên), u16 trang (từ 1; 0 coi như 1)`: lịch sử phiên boss thế giới (khác game gốc, chủ game chọn 08/12). Dùng được cả trong trận. Trả BossHistory; spawn không phải boss thế giới thì Notice. Xem [Lịch sử phiên](docs/rules/boss.md#lịch-sử-phiên) |
| 74 | BossSession | `u64 mã phiên` (từ BossHistory): cả bảng của một phiên đã hết, chỉ đọc. Dùng được cả trong trận. Trả BossSession; không có thì Notice "Không tìm thấy phiên boss N" |
| 80 | MailList | rỗng: mở hòm thư (như `c2s/1215`). Trả MailList. Xem [Hòm thư](docs/rules/mail.md) |
| 81 | MailOpen | `u64 mã thư`: mở thư, đánh dấu đã đọc (như `c2s/1216`). Trả MailContent (không có thì Notice "Thư không tồn tại"), MailUnread |
| 82 | MailClaim | `u64 mã thư`: nhận quà một thư (như `c2s/1217`). Được: CharacterInfo, BagSlots/Bag, Durability, MailClaimed 1, MailUnread. Không: Notice (túi đầy, đã nhận, hết hạn, không có quà), MailClaimed 0, MailUnread. Không trong trận |
| 83 | MailClaimAll | rỗng: nhận hết (như `c2s/1218`): Notice tổng kết, CharacterInfo, BagSlots/Bag, Durability (khi có đổi), MailList, MailUnread. Không trong trận |
| 84 | MailDelete | `u64 mã thư`: xoá một thư (như `c2s/1219`; client hỏi lại trước), nhưng **thư còn quà chưa nhận thì không xoá** (khác game gốc): MailDeleted với đã xoá = 0 rồi Notice "Thư còn quà chưa nhận, hãy nhận quà trước khi xoá". Trả MailDeleted, MailUnread. Không trong trận |
| 85 | MailDeleteSpent | rỗng: Xóa hết, nhưng **chỉ thư không còn gì để nhận** (khác `c2s/1221` của game gốc). Trả MailList, MailUnread, Notice "Đã xoá N thư". Không trong trận |
| 86 | MailSend | `str tên người nhận, str chủ đề, str nội dung, u8 n, n × {u8 ô túi, u16 số lượng}`: gửi thư kèm 1–6 món cho người chơi khác, phí 1.000 Xu (như `c2s/1280`, không có uuid món). Được: CharacterInfo, BagSlots, Durability, MailSendResult 0 "Đã gửi thư cho X"; người nhận đang online có MailNew, MailUnread. Không: MailSendResult 1 và Notice cùng lời. Không trong trận. Xem [Gửi thư](docs/rules/mail.md#gửi-thư) |
| 87 | MailSentList | rỗng: tab Thư đã gửi (như `c2s/1281`). Trả MailSentList. Dùng được trong trận |
| 90 | MarketOpen | rỗng: mở Chợ trời (như `c2s/116`), ở bản đồ nào cũng được. Trả MarketInfo. Xem [Chợ trời](docs/rules/market.md) |
| 91 | MarketPage | `u8 mục (0–8; 255 Đang bán của mình), u16 trang (từ 1)` (như `c2s/1192`). Trả MarketPage (trang ngoài khoảng thì về trang gần nhất); mục lạ thì Notice |
| 92 | MarketSell | `u8 ô túi, u16 số lượng, u64 giá (cả lần đăng), u8 tiền (0 Xu, 2 Kim; từ giao thức 17)` (như `c2s/112` loại 1, byte tiền là của bản làm lại). Phí đăng bán luôn trừ Xu. Tiền khác 0, 2: Notice "Chỉ rao bán được bằng Xu hoặc Kim"; Kim khi `kim_enabled` tắt: Notice "Chợ trời đang tạm ngừng rao bán bằng Kim". Được: CharacterInfo, BagSlots, Durability, MarketListed, Notice "Rao bán vật phẩm thành công". Không: Notice. Không trong trận |
| 93 | MarketBuy | `u64 mã tin` (như `c2s/115`). Được: CharacterInfo, BagSlots/Bag, Durability, MarketBought; người bán nhận MailNew, MailUnread (đang online). Không: Notice. Không trong trận |
| 94 | MarketCancel | `u64 mã tin`: thu hồi (như `c2s/113`). Được: CharacterInfo, BagSlots, Durability, MarketCancelled, Notice "Đã nhận lại vật phẩm …" (túi đầy: MailNew, MailUnread, Notice "Rương đã đầy, … đã gửi về hộp thư"). Không trong trận |
| 95 | MarketExtend | `u64 mã tin`: gia hạn 24 giờ, 1.000 Xu (như `c2s/112` loại 2). Được: CharacterInfo, MarketPage (Đang bán, trang 1), Notice "Gia hạn vật phẩm thành công". Không trong trận |
| 96 | MarketSearch | `u8 mục (0–8; 255 Đang bán), u16 trang (từ 1), u8 xếp (0 mới đăng trước, 1 giá mỗi cái tăng, 2 giảm), str tên[, u8 tiền (0 chỉ tin Xu, 2 chỉ tin Kim; không có: mọi loại tiền)]` (game gốc không có; yêu cầu người dùng 03/12, lọc tiền 18/12). Trả MarketPage, lọc không dấu theo tên vật phẩm, 20 món/trang sau khi lọc; tên quá 32 ký tự, xếp lạ, mục lạ thì Notice. Xem [Chợ trời › Tìm và xếp](docs/rules/market.md#tìm-và-xếp) |
| 100 | PickUp | `u64 mã món trên đất` (như `c2s/1188` của game gốc): nhặt món đó trên bản đồ đang đứng, đứng đâu cũng được. Không trong trận. Được: Notice "Bạn vừa nhận được …", CharacterInfo (tiền) hoặc BagSlots, Durability (món), DailyQuest (Nhặt xu), GroundRemove. Không được thì chỉ Notice; riêng món không còn ở khu đang đứng ("Không thể thực hiện") thì người nhặt nhận thêm GroundRemove lý do 1 để client bỏ hòm đang vẽ (từ 09/12). Xem [Đồ rơi](docs/rules/drops.md) |
| 110 | SmithUpgrade | Nâng cấp ở Pháp sư: `u8 việc (0 hỏi giá, 1 bắt đầu), u8 chế độ (0 Thường, 1 Cẩn thận), u8 ô món, u8 ô bùa (255 không có), u8 n, n × {u8 ô đá, u16 số viên}`. Ô món 207, 208 = cánh, cải trang [đồ đang mặc](docs/rules/smith.md#đồ-đang-mặc) (khi có SmithFeatures bit 2). Cùng ô có thể gửi nhiều lần (cộng dồn). Xem [Pháp sư](docs/rules/smith.md) |
| 111 | SmithFuse | Luyện đá: `u8 việc, u8 n, n × {u8 ô đá, u16 số viên}` (byte cửa sổ bỏ từ giao thức 20) |
| 112 | SmithSplit | Tách đá: `u8 việc, u8 ô món` |
| 113 | SmithTransmute | Chuyển hoá: `u8 việc, u8 ô nguồn, u8 ô đích, u8 ô vật phẩm Chuyển hoá` |
| 114 | KimMenu | `u32 mã NPC`: menu Đổi Kim (Hương Lão, 102). Đứng gần. Trả KimMenu |
| 115 | KimExchange | `u32 mã NPC, u8 lựa chọn` (0 lấy Xu, lựa chọn duy nhất): đổi ngay, như game gốc |
| 116 | SmithReelement | Trang bị → Đổi hệ trang bị: `u8 việc (0 hỏi giá, 1 bắt đầu), u8 n, n × u8 ô túi` (1 trang bị, 1 chồng Linh Châu). Trả SmithQuote / SmithResult việc 4. Xem [Pháp sư](docs/rules/smith.md#đổi-hệ-trang-bị) |
| 117 | SmithRingMerge | Chế tạo → Ghép Nhẫn Luyện Ngục: `u8 việc, u8 n, n × u8 ô túi` (2 nhẫn cùng tầng). Trả SmithQuote / SmithResult việc 5 |
| 118 | SmithSpirit | Linh thú & cánh: `u8 việc, u8 loại (0 Khai Linh, 1 Tẩy Linh, 2 Phóng sinh), u8 n, n × u8 ô túi` (thú cưng và Khai Linh Đan / Tẩy Linh Phù). Trả SmithQuote / SmithResult việc 6, 7, 8. Xem [Linh thú](docs/rules/smith.md#linh-thú) |
| 119 | SmithCharm | Ghép bùa: `u8 việc, u8 n, n × {u8 ô túi, u16 số bùa}` (từ 2 bùa cùng loại, cùng cấp, tới số nhiều nhất của bậc). n = 0: hỏi lời lúc trống, trả thêm SmithCharmLimits. Trả SmithQuote / SmithResult việc 9. Xem [Ghép bùa](docs/rules/smith.md#ghép-bùa) |
| 120 | WelfareOpen | rỗng: mở bảng Phúc lợi, ở đâu cũng được, cả trong trận. Trả WelfareInfo. Xem [Phúc lợi](docs/rules/welfare.md) |
| 121 | WelfareCheckIn | rỗng: điểm danh hôm nay (như `c2s/1232 (64, 0)`), quà ngày bốc ngẫu nhiên vào thẳng túi hay ví, khoá. Được: CharacterInfo / BagSlots, Durability, WelfareResult, WelfareInfo, WelfareDots (nếu đổi). Không (đã điểm danh, túi đầy, Xu vượt trần): Notice, WelfareResult `được` 0, WelfareInfo. Không trong trận |
| 122 | WelfareClaim | `u8 phần (1 mốc tháng, 2 thăng cấp, 3 online), u32 mã mốc (0: mọi mốc nhận được, như `c2s/1233`)`: Notice "Đã nhận N phần thưởng" / "Không có phần thưởng nào để nhận", CharacterInfo / BagSlots, Durability (khi có quà), WelfareResult, WelfareInfo, WelfareDots (nếu đổi). Mốc bị từ chối (túi đầy, Xu vượt trần) giữ lại cho lần sau. Phần lạ, mã mốc không thuộc phần: chỉ Notice. Không trong trận |
| 123 | GiftCode | `str mã`: nhập mã quà tặng. Trả GiftCodeResult; được thì quà vào hòm thư (MailNew, MailUnread), không thì thêm Notice cùng lời. Dùng được trong trận. Xem [Mã quà tặng](docs/rules/giftcode.md) |
| 124 | SmithGearWash | Linh thú & cánh → Tẩy cánh, cải trang: `u8 việc, u8 n, n × u8 ô túi` (1 cánh hay cải trang, 1 chồng phù tẩy; ô 207, 208 = [đồ đang mặc](docs/rules/smith.md#đồ-đang-mặc) khi có SmithFeatures bit 2). Trả SmithQuote / SmithResult việc 10. Xem [Tẩy cánh, cải trang](docs/rules/smith.md#tẩy-cánh-cải-trang) |
| 125 | SmithGem | Bảo thạch (giao thức 21): `u8 việc (0 hỏi giá, 1 làm), u8 loại việc (11 Đục lỗ, 12 Nâng sao, 13 Khảm, 14 Tháo, 15 Chế Tạo Bảo Thạch, 16 Dung hợp), u16 lần hỏi, u8 ô món, u8 ô viên đá (Khảm), u8 lỗ (Tháo, từ 0), u8 cấp (Chế), u8 dùng nguyên liệu khoá (Chế), u8 n, n × {u8 ô, u16 số}` (búa / Đá Tăng Sao đặt vào, hay 2–4 viên đá của Dung hợp); ô, lỗ không dùng là 255. Làm thì thêm giá người chơi đã thấy `u64 phí, u64 Kim, u8 tỉ lệ, u8 n × {u32 mã vật phẩm, u8 cấp, u32 số}` (nguyên liệu bị lấy, gửi lại nguyên văn từ báo giá): khác giá theo luật hiện tại (admin vừa đổi số) là từ chối, không trừ gì. Hỏi giá trả SmithQuote có `u16 lần hỏi, u8 n × {u32 mã, u8 cấp, u32 số}` nguyên liệu ở cuối; làm trả SmithResult. Sai bố cục là đóng kết nối. Xem [Bảo thạch](docs/rules/smith.md#bảo-thạch) |
| 126 | SmithAutoStones | Nâng cấp → Tự chọn đá: `u8 ô món, u8 cẩn thận` (ô món 207, 208 = [đồ đang mặc](docs/rules/smith.md#đồ-đang-mặc)). Server chọn đá trong túi (ít giá trị nhất mà đạt tỉ lệ cao nhất, đá khoá trước), không lấy gì; trả s2c SmithAutoStones, hay Notice + Refused(126). Chỉ gửi sau khi nhận SmithFeatures bit 0. Xem [Tự chọn đá](docs/rules/smith.md#tự-chọn-đá) |
| 130 | RankingOpen | rỗng: mở Bảng xếp hạng (như `c2s/1254 00`). Trả RankingTabs rồi RankingList tab 0. Dùng được trong trận, ở bản đồ nào cũng được. Xem [Bảng xếp hạng](docs/rules/ranking.md) |
| 131 | RankingTab | `u8 tab` (0 Cao thủ, 1 Sứ quân, 2 12 châu, 3 Cường hoá, 4 Hỏa, 5 Lôi, 6 Thủy, 7–10 Đấu Trường bậc 30-50, 51-100, 101-150, 151+, 11 Danh vọng, 12 Tranh Bá: Boss, 13 Tranh Bá: PK (giao thức 18; [Tranh Bá](docs/rules/clan.md#tranh-bá-sứ-quân)); như `c2s/1254 01 <tab>`). Trả RankingList; tab lạ thì Notice "Không thể thực hiện" |
| 140 | OpenItem | `u8 ô` (như `c2s/51` của game gốc), hay `u8 ô, u16 số món` (mở nhiều, tối đa 100, trả OpenBatch thay OpenResult: [Mở nhiều](docs/rules/open.md#mở-nhiều)): đập trứng, mở rương ở ô đó. Cần 3 ô trống, đủ cấp của món (bảo rương), trả phí đúng loại tiền của bảng. Được: OpenResult, Notice "Bạn vừa nhận được …", Notice "Đập … thành công, trừ …" (món phí 0: "Mở … thành công"), CharacterInfo, BagSlots. Không (thiếu tiền, thiếu chỗ, thiếu cấp, món không mở được): chỉ Notice. Không trong trận. UseItem trên món có trong `[[open]]` (không có `use`) cũng đập, như game gốc nhận `c2s/84`. Xem [Đập trứng](docs/rules/open.md) |
| 141 | OpenFees | rỗng: hỏi bảng phí. Trả OpenFees (chỉ món có phí), rồi OpenChoosers, OpenPickers |
| 142 | OpenChoose | `u8 ô, u32 mã hộp, u8 loại` (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền): mở [hộp chọn loại đồ](docs/rules/open.md#hộp-chọn-loại-đồ) đó, nhận một món ngẫu nhiên của loại, trả như OpenItem một món (OpenResult, Notice, CharacterInfo, BagSlots). Ô đã thành hộp khác, hộp không có loại đó: chỉ Notice, không mất gì |
| 143 | OpenPick | `u8 ô, u32 mã hộp, u32 mã món`: mở [hộp chọn món](docs/rules/open.md#hộp-chọn-món) đó, nhận đúng món đã chọn, trả như OpenItem một món. Ô đã thành hộp khác, hộp không còn món đó: chỉ Notice, không mất gì |
| 150 | ItemDetail | `u8 nơi (0 đang mặc, 1 túi, 2 Kho đồ), u8 ô`: hỏi chỉ số một món. Trả ItemDetail; ô trống: Notice "Ô này không có đồ". Dùng được trong trận. Xem [Chỉ số riêng từng món](docs/rules/items.md#chỉ-số-riêng-từng-món) |
| 160 | CraftList | rỗng: bảng công thức Chế tạo. Phải đứng gần Pháp sư. Trả CraftList. Xem [Chế tạo](docs/rules/craft.md) |
| 161 | Craft | `u16 mã công thức, u16 số lần` (phải là 1; số khác: Notice "Không có công thức này"): chế. Được: CraftResult, Notice, CharacterInfo, BagSlots. Không (thiếu nguyên liệu, Xu, cấp, chỗ, xa Pháp sư): chỉ Notice. Không trong trận |
| 170 | FriendList | rỗng. Trả Friends. Dùng được trong trận. Xem [Bạn bè](docs/rules/friends.md) |
| 171 | FriendAdd | `u64 mã nhân vật`: kết bạn một chiều. Được: Notice "Đã thêm X vào danh sách bạn bè.", Friends. Không (đã có, chính mình, không có nhân vật, đủ 100): chỉ Notice |
| 172 | FriendRemove | `u64 mã nhân vật`. Trả Notice, Friends |
| 173 | Whisper | `u64 mã người nhận, str chữ`: chat riêng. Người nhận và người gửi cùng nhận Whisper. Tin trống, dài quá, gửi quá nhanh, người nhận không trong game, chính mình: chỉ Notice |
| 180 | ZoneList | rỗng: số người từng khu của bản đồ đang đứng. Trả Zones. Dùng được trong trận. Xem [Khu](docs/rules/zones.md) |
| 181 | ZoneSwitch | `u8 khu`: đổi khu trong cùng bản đồ. Được: Zone, Mobs, Players, GroundList (khi có đồ). Không (đầy, đang ở đó, không có khu): chỉ Notice. Không trong trận |
| 200 | LuckyFlip | `u8 chế độ (0 Chọn: 1 lượt, 1 Lật x10: 10 lượt), u8 ô (0–8)` (như `c2s/1189` của game gốc): lật hình may mắn, mỗi lượt trừ một Vé may mắn (món 39) trong túi. Được: LuckyResult, CharacterInfo, BagSlots (Notice "… Đã dừng sau N lượt" khi Lật x10 dừng sớm vì túi hay ví đầy). Không (thiếu vé, ô lạ, đủ lượt trong ngày, sự kiện tắt, túi đầy ở lượt đầu): Notice rồi LuckyResult không được, không mất gì. Được thì thêm LuckyMilestones sau LuckyResult, và MailNew từng thư rồi MailUnread khi lần lật vượt mốc thưởng (thư mốc vào Hòm thư cùng transaction). Không trong trận. Xem [Lật hình may mắn](docs/rules/lucky.md) |
| 201 | LuckyMilestones | rỗng (giao thức 16): thưởng mốc lượt lật, client gửi khi mở cửa sổ Lật hình. Trả LuckyMilestones; mốc đã đủ lượt mà chưa gửi (quản trị sửa mốc giữa đợt) thì gửi thư ngay: Notice mỗi mốc, LuckyMilestones mới, MailNew từng thư, MailUnread. Dùng được trong trận. Xem [Thưởng mốc](docs/rules/lucky.md#thưởng-mốc) |
| 210 | Auto | tự động đánh quái (như `c2s/1276` của game gốc): `u8 loại`; 0 mở cửa sổ (hết gói); 1 bắt đầu `u16 n, n × u32 mã loại quái, u8 cờ` (bit 0 có kỹ năng tự dùng, bit 1 dùng bình máu); 2 dừng `u8 lý do` (0 bấm Dừng hay tạm dừng, 1 dừng có lời báo, 2 bấm "Tự chơi" trong trận). Luôn trả AutoStatus cùng loại; bắt đầu bị từ chối (chưa chọn quái, thiếu cấp, quái không ở bản đồ này, hết giờ, đang trong trận) thì mã khác 0 và lời, không có Notice. Xem [Tự động](docs/rules/auto.md) |
| 220 | DuelInvite | khiêu chiến tự do (như `c2s/16` của game gốc): `str tên người được mời, u8 cho xem, u8 không dùng kỹ năng`. Chỉ trong Đấu Trường, cả hai từ cấp 10, cùng khu; mời lại cùng người phải cách 30 giây. Được thì người được mời nhận DuelInvited, người mời không nhận gì (client tự báo "Đã gửi lời mời khiêu chiến tới …"); không được thì Notice. Không trong trận. Xem [Đấu Trường](docs/rules/arena.md). Có phần thưởng thì thêm `u8 loại tiền (0 Xu, 2 Kim), u64 số mỗi bên góp`; chỉ gửi sau khi nhận DuelPrizeRules. Xem [Phần thưởng khiêu chiến](docs/rules/arena.md#phần-thưởng-khiêu-chiến) |
| 221 | DuelAnswer | trả lời lời mời (như `c2s/17`): `u64 mã lời mời, u8 đồng ý`. Từ chối: người mời nhận DuelRefused. Đồng ý: cả hai nhận DuelStart. Quá 20 giây hay không còn: Notice "Lời mời giao chiến đã hết hạn" |
| 222 | WatchList | cửa sổ "Trận đang diễn ra" (như `c2s/1269 08` / `09`): `u8 lệnh`, 0 làm mới (trả WatchList mở = 0), 1 đóng (thôi nhận WatchMatch). Cửa sổ mở bằng dòng "Danh sách trận đấu" của Lôi Đài Quan. Xem [Xem trận](docs/rules/arena.md#xem-trận) |
| 223 | WatchStart | xem một trận khiêu chiến cho xem (như `c2s/49 (tên, 1)`): `u64 mã trận`. Phải đứng ở Đấu Trường, không đánh, không xem trận khác. Được: WatchStart; không: Notice ("Chỉ xem trận được trong Đấu Trường", "Trận đấu đã kết thúc", "Đang trong trận") |
| 224 | WatchLeave | thôi xem (như `c2s/49 (tên mình, 0)`): rỗng, không trả gì. Flee lúc đang xem cũng là thôi xem |
| 230 | PlayerInfo | `u64 mã nhân vật, u8 nguồn` (0 menu người chơi trên bản đồ: chỉ người đang trong game, như `c2s/9` byte 0x6b; 1 dòng Bảng xếp hạng: cả người đã thoát, như `c2s/1255`): bảng "Thông tin" của người khác. Luôn trả PlayerInfo. Dùng được trong trận. Xem [Người chơi khác](docs/rules/social.md) |
| 231 | ChatBlock | `u8 lệnh` (0 danh sách, 1 chặn, 2 bỏ chặn), lệnh 1, 2 thêm `u64 mã nhân vật` (như `c2s/1284`). Luôn trả ChatBlocks; chặn lại, bỏ chặn người chưa chặn không lỗi. Dùng được trong trận |
| 232 | Report | `u64 mã nhân vật, u8 lý do` (0 Khác, 1 Spam, 2 Xúc phạm, 3 Lừa đảo; như `c2s/1285`). Được thì người đó vào danh sách chặn (không gửi ChatBlocks). Luôn trả ReportResult. Dùng được trong trận |
| 240 | ArenaStatus | rỗng: trạng thái Đấu Trường xếp hạng (như `c2s/1269 07` lúc vào M29). Trả ArenaStatus. Dùng được ở mọi bản đồ, cả trong trận. Xem [Đấu Trường xếp hạng](docs/rules/arena.md#đấu-trường-xếp-hạng) |
| 241 | ArenaLeaveQueue | rỗng: rời hàng chờ (như dòng "Rời hàng chờ" của Lôi Đài Quan, cho nút Rời hàng ở tab Đấu). Trả ArenaStatus rồi Notice "Đã rời hàng chờ Đấu trường", cả khi không đứng trong hàng |
| 242 | ArenaSignup | rỗng: báo danh (như dòng "Báo danh" của Lôi Đài Quan, cho nút Báo danh ở tab Đấu; game gốc gửi `c2s/57 (0, "M29", 168)` thẳng từ tab). Cùng điều kiện trừ khoảng cách tới NPC: ngoài M29 chỉ Notice "Chỉ báo danh được trong Đấu Trường" [Suy luận], trong trận "Đang trong trận". Trả ArenaStatus rồi Notice như dòng đó |
| 243 | Titles | rỗng: xin Sổ danh hiệu (game gốc đọc sổ lúc mở `com.g.r.sqa`, mã gói chưa rõ). Trả Titles. Dùng được cả trong trận. Xem [Danh hiệu](docs/rules/arena.md#danh-hiệu) |
| 244 | TitleWear | `u16 danh hiệu` (mã vật phẩm danh hiệu trong sổ; 0 = Tháo, danh hiệu ở lại sổ). Trả Notice ("Đã đeo danh hiệu …", "Đã tháo danh hiệu …", hay lý do từ chối); được thì thêm CharacterInfo, Titles, và PlayerLook cho người cùng khu. Không dùng được trong trận |
| 250 | Clan | Sứ quân (như `c2s/1265`, giữ số lệnh của game gốc): `u8 lệnh` + trường (0 Mine, 1 List, 2 Detail, 3 Create, 4 Apply, 5 Cancel, 6 Applications, 7 Approve, 8 Reject, 9 Invite, 10 InviteAnswer, 11 Members, 12 Kick, 13 SetRole, 14 Transfer, 15 Leave, 16 Disband, 17 CancelDisband, 18 Notice, 19 Admission, 20 Donate, 21 Upgrade, 22 Logs, 23 Activity, 25 vào ải (chỉ trả "Hãy vào ải qua doanh trại."), 26 Tactics, 27 Research, 28 Supplies, 29 Buy; 24, 30, 31 chưa làm: Notice "Chức năng đang được cập nhật."). Trả Clan và Notice; lập trừ Kim, góp trừ Xu (kèm CharacterInfo). Dùng được trong trận. Xem [Sứ quân](docs/rules/clan.md#giao-thức) |
| 260 | DeviceReport | `u8 nền tảng (0 khác, 1 Android, 2 iOS, 3 Windows, 4 macOS, 5 Linux), u32 cờ thấy, u32 cờ đã kiểm, str phiên bản app, str máy, u8 n (≤ 16), n × str bằng chứng`; cờ là bit của `core::device::DeviceFlag` (0 root, 1 jailbreak, 2 giả lập, 3 Frida, 4 hook, 5 debugger, 6 thư viện lạ, 7 công cụ gian lận, 8 tắt SIP, 9 hệ điều hành bản debug, 10 lần kiểm trước bị dừng giữa chừng: chỉ lưu, không cảnh báo); bit lạ bị bỏ. Chỉ gửi sau DeviceCheck bật; công tắc `[alerts] device_checks` tắt thì server bỏ gói; cần đã vào game; dùng được trong trận. Không trả lời; báo cáo đầu tiên có công cụ can thiệp trong phiên thì một Notice chung. Cách lần trước dưới 60 giây hay quá 30 lần mỗi phiên: bỏ. Sai bố cục hay quá 16 dòng bằng chứng: Error. Không đổi giao thức (client cũ không gửi). Xem [Kiểm tra thiết bị](docs/rules/device.md) |
| 261 | DonateInfo | rỗng: mở cửa sổ Nạp Kim; trả DonateInfo. Client chỉ gửi sau khi nhận DonateButton khác 0. Xem [Nút Nạp Kim trong game](docs/rules/donate.md#nút-nạp-kim-trong-game) |
| 263 | EmailVerifySend | rỗng: gửi mã xác minh tới Gmail lúc đăng ký. Chỉ sau EmailVerify trên kết nối này. Xem [Xác minh Gmail](docs/rules/verify.md#giao-thức) |
| 264 | EmailVerifyCode | `str mã`. Đúng thì đăng nhập lại là vào được |
| 265 | Security | `u8 việc`: 0 hỏi trạng thái; 1 đổi mật khẩu `str hiện tại, str mới, str nhập lại`; 2 gửi mã xác minh tới Gmail; 3 nhập mã `str mã`. Trả Security. Client chỉ gửi sau khi nhận Security lúc vào game. Xem [Bảo mật](docs/rules/security.md) |
| 270 | SpendClaim | `u32 mã mốc` (0 mọi mốc nhận được): nhận quà Mốc tiêu Kim; trả Notice, CharacterInfo / BagSlots khi có quà, rồi SpendInfo. Client chỉ gửi khi đang có đợt. Xem [Mốc tiêu Kim](docs/rules/spend.md#gói) |
| 271 | TopupClaim | `u32 mã mốc` (0 mọi mốc nhận được): nhận quà Mốc nạp; server đọc lại tổng tiền nạp trong đợt, trả Notice, CharacterInfo / BagSlots khi có quà, rồi TopupInfo. Client chỉ gửi khi đang có đợt. Xem [Mốc nạp](docs/rules/topup.md#gói) |
| 280 | Stash | `u8 việc`: 1 cất vào `u8 ô túi, u32 mã món, u16 số lượng`; 2 lấy ra `u8 ô kho, u32 mã món, u16 số lượng`; 3 sắp xếp (như `c2s/1294` của 1.2.1). Trả Stash, kể cả khi từ chối. Xem [Kho đồ](docs/rules/stash.md) |
| 281 | PinLock | `u8 việc`: 1 mở khoá `str mã`; 2 khoá ngay; 3 đặt mã `str mã`; 4 đổi mã `str cũ, str mới`; 5 bỏ mã `str mã`; 6 gửi mã tới Gmail; 7 đặt lại `str mã trong thư, str mã mới`; 8 chọn giờ tự khoá `str mã, u16 phút`. Trả PinLock. Xem [Khoá đồ](docs/rules/pin-lock.md) |
| 290 | Snow | `u8 việc`: 0 hỏi lại, 1 chế hộp `u32 mã, u16 số`, 2 nhận Hoa Tuyết phát, 3 mua `u16 số`, 4 đắp Người Tuyết `u16 số`, 5 nhận quà mốc `u8 bảng, u32 mã mốc`. Luôn trả SnowInfo. Client chỉ gửi khi đang có sự kiện. Xem [Sự kiện Noel](docs/rules/snow.md#gói) |
| 300 | Referral | `u8 việc`: 0 hỏi lại, 1 nhập mã `str mã`. Luôn trả ReferralInfo; nhập mã thì Notice đi trước. Client chỉ gửi sau khi nhận ReferralState bật. Xem [Mã giới thiệu](docs/rules/referral.md#gói) |
| 310 | ClanWar | `u8 việc`: 0 trạng thái (trả ClanWarState), 1 bảng xếp hạng (trả ClanWarBoard). Giao thức 18; dùng được trong trận. Xem [Gói Tranh Bá](docs/rules/clan.md#gói-tranh-bá) |
| 320 | Captcha | rỗng: xin ảnh mã xác nhận để đăng ký; `u8 1`: để đăng nhập (chỉ sau RegisterGuard có byte hai = 1); trả Captcha. Chỉ sau RegisterGuard; dùng được trước khi đăng nhập. Register (2) thêm `u32 mã, str đáp án` ở cuối khi có ô mã. Xem [Chống lập nick](docs/rules/register-guard.md#giao-thức) |
| 330 | LoginToken | `str tên, str mã ghi nhớ` (64 chữ số hex): đăng nhập bằng mã ghi nhớ máy thay Login, không gửi mật khẩu, không hỏi mã xác nhận. Trả LoginResult; mã không dùng được thì LoginToken rỗng tới trước LoginResult lỗi. Giao thức 19. Xem [Ghi nhớ máy](docs/rules/remember.md) |
| 331 | RememberDevice | `str mã máy đã băm` (rỗng khi không đọc được): xin mã ghi nhớ cho máy này, chỉ khi mật khẩu vừa được chứng minh trên kết nối (Login đúng, đăng ký xong, đổi mật khẩu trong game), mỗi lần một mã. Luôn trả LoginToken. Giao thức 19 |
| 332 | ForgetDevice | `str tên, str mã ghi nhớ`: xoá đúng mã đó trên server; dùng được trước khi đăng nhập. Không trả lời. Giao thức 19 |
| 360 | PackageReport | `u8 n (≤ 64), n × str gói`: các gói của PackageCheck mà máy có (n = 0: không có). Chỉ gửi sau PackageCheck, mỗi lần quét; dùng được trước khi đăng nhập. Không trả lời. Xem [App nguy hiểm](docs/rules/package-guard.md#gói) |
| 370 | Trials | `u8 việc, u8 a, u8 b`: 1 hỏi trạng thái; 2 xuất trận; 3 vào ải kế; 4 chọn thẻ (a thứ tự trong 3 thẻ, 255 không lấy; b thứ tự thẻ phải bỏ, 255 không bỏ); 5 Nghỉ quân (a 0) hay Liều (a 1); 6 dừng leo và nhận luôn quà; 7 trả Kim đánh tiếp ải vừa thua, thêm `u32 giá đã đồng ý`; 8 nhận hết quà khi hết lượt. Trả TrialInfo; vào ải (3, 7) thì TrialCharge rồi BattleStart. Trong trận chỉ nhận việc 1. Xem [Vượt Tháp](docs/rules/trials.md) |
| 340 | Profile | `u8 việc`: 0 hỏi giá (trả ProfileInfo); 1 đổi tên `str tên mới`; 2 đổi ngoại hình `u8 khuôn mặt, u8 kiểu tóc, u8 màu da, u8 màu tóc`. Việc lạ, thiếu hay thừa byte là gói sai. Được: Notice, CharacterInfo rồi ProfileDone, người cùng khu nhận PlayerLeave rồi PlayerEnter bản mới; từ chối (tắt, tên sai luật hay trùng, như cũ, thiếu tiền, trong trận, đồ đang khoá) chỉ Notice. Không tăng giao thức. Xem [Đổi tên, Ngoại hình](docs/rules/profile.md#gói) |

### Server → Client

| Opcode | Tên | Dữ liệu |
|---|---|---|
| 1 | Welcome | `u16 phiên bản giao thức, str tên server` |
| 2 | RegisterResult | thành công: `u8 1, str tên đăng nhập, str họ và tên`; không: `u8 0, str câu báo lỗi`. Thành công thì kết nối coi như đã đăng nhập |
| 3 | LoginResult | như RegisterResult |
| 4 | Pong | `u32` số của Ping |
| 5 | EnterResult | `u8 0`: chưa có nhân vật (client mở màn tạo nhân vật). `u8 1`: có, và server gửi tiếp CharacterInfo, Map, Mobs, Players, (GroundList nếu bản đồ có đồ rơi), Bag, Equipment, Skills, Quests, Effects, Durability, DeviceCheck (mời kiểm thiết bị, client cũ bỏ qua), Clan (Config, từ giao thức 9), ClanChat (lịch sử kênh sứ quân khi có dòng, từ giao thức 10); ClanTags (khi mình hay người cùng khu có sứ quân) sau cùng |
| 6 | CharacterOptions | `u8 số hàng` (6); mỗi hàng: `str tiêu đề, u8 số lựa chọn`; mỗi lựa chọn: `str tên, u8 số màu, u32×n màu ARGB` |
| 7 | CreateResult | thành công: `u8 1`, khối nhân vật; không: `u8 0, str câu báo lỗi`. Tạo xong thì client gửi EnterGame |
| 8 | CharacterInfo | khối nhân vật, rồi `u64 EXP, u64 EXP lên cấp, u32 HP, u32 HP tối đa, u64 Xu, u16 bản đồ, u16 x, u16 y, u32 điểm tiềm năng còn, u16×4 điểm đã cộng, u32 điểm kỹ năng, u32×4 tiềm năng, u32 tấn công, u32 P.Thủ, u32 chính xác, u32 né tránh, u32 chí mạng (%), u64 Kim, u8 hào quang (0–4), u8 Ẩn Nón, u32 danh vọng, u16 danh hiệu, u64 hạn danh hiệu, u64 điểm thanh vàng, u64 mức đầy của thanh vàng` (danh vọng, danh hiệu, hạn từ giao thức 13; danh hiệu 0 và hạn 0 khi không đeo hay đã hết hạn, hạn là ms Unix: [Danh hiệu](docs/rules/arena.md#danh-hiệu); hai số thanh vàng từ giao thức 15: [Thanh vàng](docs/rules/gold-bar.md#gói-tin)). Tiềm năng theo thứ tự Cường Lực, Thân Pháp, Nội Lực, Thể Lực, đã gồm khởi đầu của hệ, Thể Lực theo cấp và đồ. Các chỉ số đã tính cả đồ đang mặc. Nội lực không có ở đây vì không giữ qua trận |
| 9 | Bag | `u8 sức chứa` (42 + ô Túi vải đã mở, tối đa 90; như `sứcChứa` của `s2c/42`), `u8 số ô có đồ`; mỗi ô: `u8 ô (0..sức chứa − 1), u32 mã vật phẩm, str tên, u16 số lượng`, rồi **thuộc tính món**: `u8 khoá giao dịch (1 khoá), u8 cấp cường hoá (0..16), u8 hệ (1 Hỏa, 2 Lôi, 4 Thủy, 0 không), u8 phẩm chất (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi)`, rồi **đuôi đá** (giao thức 21): `u8 lỗ (0–6), u8 sao (0–10), lỗ × {u8 loại đá (0 lỗ trống, 1–10), u8 cấp}` (đá rời: 0, 0, cấp ở `cấp cường hoá`; [Bảo thạch](docs/rules/smith.md#bảo-thạch)), rồi **chỉ số món**: `u8 n, n × {u8 mã chỉ số (bảng it0: 1 cường lực, 2 nội lực, 3 thân pháp, 4 thể lực, 5 tấn công, 6 phòng thủ, 7 né tránh, 8 % chí mạng, 9 sinh lực, 16 chính xác), u32 tổng (gốc + cường hoá + bảo thạch, nhân % sao)}`, như cuối bản ghi món của game gốc; món không phải trang bị n = 0 ([Chỉ số trong bản ghi món](docs/rules/items.md#chỉ-số-trong-bản-ghi-món)) |
| 10 | Quests | nhiệm vụ đang làm. `u16 số nhiệm vụ`; mỗi nhiệm vụ: `u32 mã, str tên, str mô tả, u8 bước đang làm (từ 0), u32 tiến độ, u8 số bước`; mỗi bước: `str nội dung, u32 cần`. Bước đang làm bằng số bước là chờ nhận thưởng (túi đầy) |
| 11 | NpcSay | `u32 mã NPC, str tên NPC, str lời, u8 n, n × {u8 mã dòng, str chữ trên nút}` (như `s2c/57`); chữ có thể có `\n` |
| 12 | QuestDone | `u32 mã, str tên, u8 n, n × str phần thưởng` ("100 kinh nghiệm", "500 Xu", "5 Bình máu nhỏ") |
| 13 | Notice | `str thông báo` (lên cấp, túi đầy, chưa lại gần NPC, chưa đủ cấp qua cổng…). Là lời từ chối của một gói thì client giao thức 19 nhận Refused 254 ngay sau nó |
| 14 | Map | `u16 mã, str tên, u16 rộng, u16 cao, u16 x, u16 y` (vị trí nhân vật), `u16 số NPC`, mỗi NPC: `u32 mã, str tên, u16 x, u16 y`, rồi `u16 số cổng`, mỗi cổng: `u32 mã, str tên, u16 x, u16 y, u8 hình` (hình: 0 biển ở mép bản đồ, 1 vòng xoáy đặt đúng ô cổng, `look` của `[[portal]]`, như byte loại của bản ghi `s2c/11` game gốc; x, y của NPC và cổng là chỗ chân: giữa đáy ô của `world.toml`, `(x + 16, y + 32)`, như game gốc đặt NPC), rồi `u8 có lưới`. Có lưới (1): `u16 tileset, u16 nền xa, u16 nền gần, u16 số hàng, u16 số cột`, rồi ba lớp, mỗi lớp `hàng × cột` byte (hình ô, loại ô, lớp 3), ô 32 đơn vị (`crates/core/src/layout/`). Client vẽ bản đồ hoàn toàn từ gói này, chỉ giữ ảnh. Gửi lúc vào game và sau khi qua cổng |
| 15 | Position | `u16 x, u16 y`: vị trí server đang giữ, khi Move bị từ chối. Client phải đưa nhân vật về đây |
| 16 | Mobs | quái của bản đồ. `u16 n`; mỗi con: `u32 mã spawn, u32 mã quái, str tên, u16 cấp, u8 hệ, u32 tấm hình (`sprite` của quái: hình trận N, hình đi N + 8; 0 chưa biết), u16 x, u16 y, u8 trạng thái (0 sẵn sàng, 1 đang bị đánh, 2 chưa hồi sinh)`. Boss bản đồ máu chung ([boss.md](docs/rules/boss.md#boss-bản-đồ)): 0 khi có con ở khu này (nhiều người đánh cùng lúc), 2 khi không có. Quái nhỏ luôn 0 (mỗi người đánh bản riêng). Gửi sau Map, sau mỗi trận, cho cả khu khi boss bản đồ xuất hiện hay bị hạ, và khi quái to (`boss = true`) có người vào trận, hết trận hay hồi sinh ([battle.md](docs/rules/battle.md#quái-trên-bản-đồ)) |
| 17 | BattleStart | `u32 mã spawn, u32 mã quái, str tên, u16 cấp, u8 hệ, u32 tấm hình`, khối chỉ số người chơi, khối chỉ số quái, `u8 giây mỗi lượt, u8 ai đi trước (0 người chơi), u8×64 bàn, u8 kiểu trận` (0 quái thường, boss bản đồ, tỷ thí; 1 **trận tính giờ**: boss thế giới và quái Luyện Ngục, giây mỗi lượt là giây tới đòn đầu của quái ([Trận tính giờ](docs/rules/battle.md#trận-tính-giờ)); như byte thứ hai của `s2c/22` gốc, [hết giờ lượt](../docs/app/battle-screen.md#hết-giờ-lượt)). **Khối chỉ số** (cả trong gói 18, 23, 25): `u32 HP, u32 HP tối đa, u32 nội lực, u32 nội lực tối đa, u32 nộ, u8 n`, rồi n hiệu ứng đang có trên bên đó, mỗi cái `u32 mã kỹ năng, u8 chỉ số (0 Tấn công, 1 P.Thủ, 2 Né tránh), u8 hướng (0 tăng, 1 giảm), u32 Kim, u8 số nước còn tác dụng` ([Kỹ năng](docs/rules/battle.md)). Nội lực vào trận là 0/100 |
| 18 | BattleTurn | một lượt (của người chơi hoặc quái): `u8 bên (0/1), u8 r1, c1, r2, c2, u16 n, n × u8 viên mới rơi, u16×7 số viên đã ăn, u32 sát thương, u8 hụt (1 hụt, 2 cản đòn của thú cưng), u8 chí mạng, u8 gấp đôi, u32 hồi máu, u32 nội lực thêm, u8 số lượt thêm, u8 đối thủ của bên đi vừa hồi sinh`, khối người chơi, khối quái, `u8 lượt sau (0, 1; 255 hết trận), u8 có xếp lại [+ u8×64 bàn mới], u32 CRC của bàn, u32 seq` (seq: số thứ tự gói trận, +1 mỗi BattleTurn, BattleCast, BattleItem, BattleSkip; 0 lúc BattleStart) |
| 19 | BattleSkip | `u8 bên, u32 seq`: hết giờ, bên đó mất lượt |
| 20 | BattleEnd | `u8 kết quả (0 thua, 1 thắng, 2 bỏ chạy), u64 EXP, u64 Xu, u8 n, n × {u32 mã vật phẩm, str tên, u16 số lượng}, u64 điểm thanh vàng`: n món vừa **rơi xuống đất** (không vào túi; đống Xu là mã 40); `u64 Xu` chỉ là Xu gốc của quái, thỏi vàng ăn được thành điểm thanh vàng (số cuối, từ giao thức 15; 0 khi thua, bỏ chạy, trận với người: [Thanh vàng](docs/rules/gold-bar.md)); sau đó GroundAdd (có đồ rơi), Notice (lên cấp, "… sắp hỏng, hãy sửa"…, "Thanh vàng đã đầy, bạn nhận được …"), CharacterInfo, Quests, Durability, Mobs |
| 21 | Equipment | đồ đang mặc. `u8 n`; mỗi món: `u8 ô trang bị, u32 mã, str tên`, rồi thuộc tính món và chỉ số món như Bag |
| 22 | Shop | `u32 mã NPC, str tên NPC, u8 số cửa hàng`; mỗi cửa hàng: `u16 mã, str tên, u32 vật phẩm làm tiền (0 là không), u16 n`; mỗi dòng: `u32 ô cửa hàng, u32 mã vật phẩm, str tên, u8 loại tiền (0 Xu, 2 Kim, 3 vật phẩm làm tiền), u64 giá một món, u64 giá NPC mua lại (0 là không mua)`; sau các dòng `u16 k` (0, hay n khi cửa hàng có dòng giới hạn tuần) + k × `(u16 còn mua tuần này, u16 giới hạn tuần)`, dòng không giới hạn (0, 0) (giao thức 10, [shops.md](docs/rules/shops.md#giới-hạn-tuần)). NPC `shop = [...]` của bộ mẫu: một cửa hàng mã 65535, ô là mã vật phẩm. Sau khi mua ở cửa hàng có giới hạn tuần, server gửi lại Shop (túi, Shop, rồi Notice). Deploy: bản sửa Cửa hàng của admin thay cả danh sách cửa hàng, nên server đã có bản sửa không thấy cửa hàng mới của world.toml (Lôi Đài, mã 14) tới khi xoá hay sửa lại bản sửa ([arena.md](docs/rules/arena.md#cửa-hàng-lôi-đài)) |
| 23 | BattleItem | dùng bình trong trận: `u8 bên, u32 mã, str tên, u32 HP hồi, u32 nội lực hồi`, khối người chơi, `u32 seq` |
| 24 | Skills | cây kỹ năng của hệ nhân vật. `u16 n`; mỗi kỹ năng: `u32 mã, str tên, u32 kỹ năng phải học trước (0 không cần), u8 cấp đã học (0 chưa học), u8 cấp tối đa, u16 cấp nhân vật cần cho cấp sau, u8 điểm kỹ năng cho cấp sau (hai số 0 khi đã tối đa), u32 nội lực tốn, u32 sát thương K, u8 dùng được trong trận, str mô tả, str mô tả cấp sau (rỗng khi tối đa)`. Nội lực, K, mô tả ở cấp đã học (chưa học: cấp 1); mô tả đúng chữ game gốc |
| 25 | BattleCast | dùng kỹ năng trong trận (bên 0 người chơi, bên 1 quái): `u8 bên, u32 mã, str tên, u8 cấp, u32 nội lực tốn, u8 cách (0 không đụng bàn, 1 phá ô, 2 biến thành kiếm lửa), u16 n, n × u8 ô (hàng × 8 + cột), u16 m, m × u8 viên mới, u16 × 7 số viên đã ăn, u32 sát thương, u8 hụt, u8 chí mạng, u8 gấp đôi, u32 hồi máu, u32 nội lực thêm, u8 số lượt thêm, u32 HP hút được (không gồm trong hồi máu), u32 nội lực đối phương bị trừ, u8 đối phương bị giảm P.Thủ, u8 đối phương vừa hồi sinh`, khối người chơi, khối quái (đã có hiệu ứng vừa thêm), `u8 lượt sau (0, 1; 255 hết trận), u8 có xếp lại [+ 64 byte], u32 CRC, u32 seq`. Client chạy lại bằng `client::replay_cast` |
| 26 | NpcClose | rỗng: trả lời NpcChoose không mở menu con và không báo gì (nút OK, nút không còn trong menu). Client tắt hộp "Vui lòng chờ..." ([Hộp thoại NPC](docs/rules/npc-menu.md#client)) |
| 27 | QuestGoals | gửi ngay sau mỗi Quests, cùng thứ tự nhiệm vụ. `u16 số nhiệm vụ`; mỗi nhiệm vụ: `u32 mã, u8 số bước`; mỗi bước: `u32 chỗ, u8 loại đích, u32 đích`. Chỗ = mã NPC của bước nói chuyện, giao đồ, tỷ thí (như `npcId` của s2c/39 game gốc; `ffffffff` khi không có NPC): client vẽ dấu hỏi trên NPC đó. Loại đích như `com.mh.b.sqz` của game gốc: 0 không tự tìm đường, 1 NPC (đích = mã NPC), 2 quái (mã quái), 3 boss (mã quái), 4 bản đồ (mã bản đồ); client dùng khi bấm "Ấn để tìm đường" ([quest-pathfind](../docs/app/quest-pathfind.md)). Gói riêng để Quests giữ bố cục cũ: client cũ không đăng ký opcode này nên bỏ qua; client mới gộp theo mã nhiệm vụ, thiếu thì không dấu hỏi |
| 29 | BattleBlow | trận tính giờ: quái đánh một đòn theo đồng hồ (như `s2c/21` gốc): `u32 sát thương, u8 hụt (1 hụt, 2 cản đòn), u8 chí mạng`, khối chỉ số người chơi, khối chỉ số quái, `u8 lượt sau (0 người chơi, 255 hết trận), u16 giây tới đòn kế (0 khi hết trận), u8 người chơi vừa hồi sinh`. Không có `seq`: nước đang gửi vẫn hợp lệ. Hết HP thì BattleEnd theo sau ([Trận tính giờ](docs/rules/battle.md#trận-tính-giờ)) |
| 28 | WorldMap | Bản đồ thế giới của nhân vật (như `s2c/11 "M99"`): `u8 mở` (1: client mở bảng, sau UsePortal ở biển "Bản đồ"; 0: trả lời WorldMap), `u8 dòng đang đứng` (255: bản đồ không có trên Bản đồ thế giới), `u8 n`, mỗi dòng `u16 cấp, u8 khoá`. Khoá khi chưa mở, thiếu cấp hay chưa nhận nhiệm vụ mở bản đồ ([Khoá bản đồ](docs/rules/movement.md#khoá-bản-đồ)); client không gửi EnterRegion cho dòng khoá |
| 33 | BattleChat | `u64 mã người nói, u8 bên, str chữ`: một câu chat trong trận khiêu chiến. Bên theo phía người nhận: đối thủ luôn 1 (bên trên); người xem nhìn từ phía người mời (0 người mời, 1 người được mời). Client hiện bong bóng chat của trận ở bên đó, bỏ qua nếu đã chặn chat người nói. Mã người nói 0: câu của chính mình bị từ chối, chữ là lời từ chối (client hiện thành thông báo). Gói thêm, không tăng giao thức: client cũ không đăng ký nên bỏ qua |
| 35 | Costume | cải trang của mình: `u8 đang ẩn, u8 n`; mỗi món có hạn: `u8 nơi (0 đang mặc, 1 túi), u8 ô, u8 trạng thái (0 hết hạn, 1 chưa đếm, 2 đang đếm), u64 (số ngày, hay ms Unix lúc hết)`. Gửi trước Equipment, Bag lúc vào game và khi đồ hay túi đổi, chỉ khi có cải trang. Xem [Hạn cải trang](docs/rules/items.md#hạn-cải-trang) |
| 36 | StatsHidden | `u64 mã nhân vật, u8 ẩn (0, 1)`: Ẩn Chỉ Số. Của mình: sau SelfId lúc vào game và sau HideStats. Của người khác: ngay trước PlayerInfo, chỉ khi người đó đang ẩn; PlayerInfo giữ nguyên bố cục nhưng máu, tiềm năng, chỉ số, danh vọng là 0. Client cũ bỏ qua. Xem [Ẩn Chỉ Số](docs/rules/social.md#ẩn-chỉ-số) |
| 40 | Effects | hiệu ứng có hạn giờ đang có. `u8 n`; mỗi hiệu ứng: `u8 loại (1 x2 EXP, 2 khoá EXP của Ẩn Binh Phù), u16 phần trăm (200 là ×2; khoá EXP 0), u64 ms còn lại`. Gửi lúc vào game, khi dùng Tăng Kinh Nghiệm, Ẩn Binh Phù và khi một hiệu ứng hết giữa phiên (danh sách đã bỏ mục đó, [Hết giờ giữa phiên](docs/rules/items.md#hết-giờ-giữa-phiên)); client tự đếm lùi |
| 41 | Durability | độ bền mọi món có độ bền, đang mặc trước rồi trong túi. `u8 n`; mỗi món: `u8 nơi (0 đang mặc, 1 túi), u8 ô, u32 độ bền, u32 độ bền tối đa` (0 là hỏng). Gửi lúc vào game và sau mỗi lần túi, đồ đang mặc hay độ bền đổi (sau gói Quests) |
| 42 | BagSlots | chỉ các ô túi vừa đổi, thay cho Bag sau một thao tác: `u8 n`; mỗi ô: `u8 ô, u8 có đồ`, có đồ thì tiếp `u32 mã, str tên, u16 số lượng`, thuộc tính món và chỉ số món như Bag; `có đồ` 0 là ô vừa trống. Đổi quá 8 ô hay sức chứa đổi (Túi vải) thì server gửi lại cả Bag |
| 50 | Players | người chơi khác ở bản đồ vừa vào (không có mình). `u16 n`, n **khối người chơi**: `u64 mã nhân vật, str tên, u16 cấp, u8 hệ, u8×6 ngoại hình (như khối nhân vật), u16 x, u16 y, u8 đang trong trận, u8 trạng thái, u8 hướng, u32 máu, u32 máu tối đa`, rồi **khối đồ** `u16 thú cưng, i32 nón, i32 áo, i32 vũ khí, i32 cánh, i32 hào quang, u8 cường hoá vũ khí, i8 hệ vũ khí, u8 Ẩn Nón, u16 danh hiệu` (trạng thái, hướng như Move; khối đồ như PlayerLook; danh hiệu từ giao thức 13: mã vật phẩm danh hiệu đang đeo còn hạn, 0 không có; máu từ giao thức 16: máu tối đa sau đồ và chỉ số như CharacterInfo, máu không vượt máu tối đa, [Máu người khác thấy](docs/rules/multiplayer.md#máu-người-khác-thấy)). Gửi sau Mobs lúc vào game và sau khi qua cổng; thay cả danh sách. Quá 400 người thì phần còn lại đến bằng PlayerEnter |
| 51 | PlayerEnter | một khối người chơi: người đó vừa tới bản đồ (vào game, qua cổng tới) |
| 52 | PlayerLeave | `u64 mã nhân vật`: người đó rời bản đồ (qua cổng, thoát, mất kết nối, bị đẩy ra) |
| 53 | PlayerMove | `u64 mã nhân vật, u16 x, u16 y, u8 trạng thái, u8 hướng`: để client vẽ đúng tư thế (chạy, nhảy, rơi, leo thang). Mỗi người tối đa một gói mỗi 100 ms (game gốc gửi c2s/1169 khoảng 100–145 ms một gói), mang vị trí và tư thế mới nhất |
| 54 | PlayerUpdate | `u64 mã nhân vật, u16 cấp, u8 đang trong trận`: khi người đó lên cấp, vào trận, hết trận |
| 55 | Chat | `u8 kênh (0 bản đồ, 1 thế giới, 2 server, 3 sứ quân: chỉ thành viên nhận; dòng hệ thống của sứ quân có mã 0, tên rỗng), u64 mã người gửi (0 là server), str tên (rỗng với server; `chat` = tin server chỉ vào khung chat, không lên thanh tin chạy), str nội dung` (chữ đã làm sạch). Người gửi cũng nhận tin của mình |
| 56 | Kicked | `str lý do` ("Nhân vật đã vào game ở nơi khác", "Kết nối quá chậm, server đã ngắt", …). Server đóng kết nối ngay sau gói này. Lúc server dừng thì không gửi Kicked, chỉ đóng ([Dừng server](#dừng-server)): client tự nối lại |
| 57 | PlayerLook | `u64 mã nhân vật` rồi khối đồ như Players: khi người đó mặc, cởi đồ hay thú cưng, cường hoá vũ khí (như `s2c/1166` và `s2c/1212` của game gốc). Thú cưng là mã hình (0 không có); nón, áo, vũ khí, cánh là `graphic` (0 là không mặc); hào quang 0–4; hệ vũ khí 1/2/4 (0 không hệ), −1 khi không cầm vũ khí ([Đồ người khác thấy](docs/rules/multiplayer.md#đồ-người-khác-thấy)) |
| 58 | PlayerHp | `u64 mã nhân vật, u32 máu, u32 máu tối đa` (như đoạn máu của khối người chơi): khi máu hay máu tối đa của người đó đổi so với lần báo trước (hết trận, uống bình, hồi sinh, lên cấp, đổi đồ, cộng điểm…; giao thức 16). Người nhận sửa thẻ mục tiêu "tên lv cấp: máu/máu tối đa" ([Máu người khác thấy](docs/rules/multiplayer.md#máu-người-khác-thấy)) |
| 60 | DailyMenu | `u32 mã NPC, str tên NPC, str lời ("Hôm nay con đã nhận 1/3 nhiệm vụ hàng ngày."), u8 đã nhận hôm nay, u8 tối đa, u8 n, n × {u8 việc, str chữ}`. Việc như DailyAction, theo thứ tự hiện: chưa giữ nhiệm vụ thì Nhận; đang giữ thì Hủy, đã đủ tiến độ thì Hoàn thành đứng trước |
| 61 | DailyQuest | nhiệm vụ ngày, như `s2c/1195` của game gốc. `u8 loại`: 0 không giữ nhiệm vụ (vừa hủy); 1 nhiệm vụ đang giữ: `u32 mã, str tên, str mẫu ("Sử dụng %d vật phẩm trong trận đấu", `%d` là chỗ của tiến độ/mục tiêu), u32 tiến độ, u32 mục tiêu`; 2 vừa trả: `str tên, u8 n, n × str phần thưởng` (đã cộng, CharacterInfo theo sau); 3 tiến độ vừa đổi: `u32 tiến độ, u32 mục tiêu`. Gửi lúc vào game (chỉ khi đang giữ, ngay sau Quests), sau DailyAction hay dòng của menu Nhiệm vụ hàng ngày ở Hương Lão (NpcChoose), sau mỗi lần tiến độ đổi (dùng bình trong trận, hết trận thắng). Client Unity hiện nhiệm vụ đang giữ ở tab Phụ của khung nhiệm vụ |
| 70 | BossHp | máu chung của boss thế giới: `u32 mã spawn, u32 phiên, u32 HP, u32 HP tối đa, u16 số người đang đánh, u16 số người đã tham gia`. Gửi ngay sau BattleStart cho người vừa vào trận boss thế giới (client biết trận này là boss thế giới: nút Bảng công trạng), và cho mọi người đã vào đánh trong phiên, tối đa một gói mỗi 300 ms, máu cuối luôn tới, lúc boss chết gửi ngay HP 0 |
| 71 | BossBoard | bảng công trạng (như `s2c/1275` của game gốc): `u32 mã spawn, u8 trạng thái (0 đang diễn ra, 1 boss đã bị tiêu diệt, 2 boss đã tẩu thoát, 3 chưa có phiên nào), u32 phiên, u64 lúc bắt đầu, u64 lần xuất hiện sau (ms Unix, 0 khi không có), u32 HP, u32 HP tối đa, u64 mã người kết liễu (0 không có), str tên, u8 bậc, u64 sát thương, u8 n bậc`; mỗi bậc: `u8 bậc, u16 cấp từ, u16 cấp tới (0 không giới hạn), u64 ngưỡng, u32 số người, u8 m dòng` (tối đa 64); mỗi dòng: `u32 hạng, u64 mã nhân vật, str tên, u16 cấp, u64 sát thương`; rồi `u8 bậc của mình (0 chưa đánh), u32 hạng (0 chưa gây sát thương), u64 sát thương, u8 đạt ngưỡng`. Trả lời c2s BossBoard, và tự gửi cho mọi người đã đánh lúc phiên hết |
| 72 | BossReward | tóm tắt quà boss thế giới vừa gửi vào hòm thư (chỉ người đang online): `u32 mã spawn, str tên boss, u8 n, n × str danh hiệu ("Quà tham gia bậc 2 (cấp 51–100)", "Hạng 1 bậc 2", "Kết liễu"), u8 m, m × str phần thưởng ("5000 Xu", "1 Đá cấp 5")`; sau đó mỗi thư một MailNew, MailUnread và Notice "Quà tham gia … đã gửi vào hộp thư" |
| 73 | BossHistory | một trang lịch sử phiên, mới trước (20 phiên một trang): `u32 mã spawn, u16 trang, u16 số trang (0 khi chưa có phiên nào), u32 số phiên, u8 n`, mỗi phiên `u64 mã phiên, u64 lúc mở, u64 lúc hết (ms Unix), u8 kết quả (1 bị tiêu diệt, 2 tẩu thoát), str tên người kết liễu ("" không có), u8 bậc người kết liễu, u32 số người tham gia, u8 m`, mỗi người đứng đầu một bậc có người đánh (bậc thấp trước) `u8 bậc, u16 cấp từ, u16 cấp tới (0 không giới hạn), u64 mã nhân vật, str tên, u16 cấp, u64 sát thương` |
| 74 | BossSession | một phiên đã hết: `u64 mã phiên, u64 lúc hết` rồi đúng bố cục BossBoard (trạng thái 1 hay 2, lần xuất hiện sau 0, mỗi bậc tối đa 255 dòng và các dòng của gói ≤ 56.000 byte; số người vẫn là cả bậc; bậc, hạng của mình tính trên cả bảng) |
| 80 | MailList | `u8 n`, n **đầu thư**, mới trước, tối đa 50: `u64 mã, str tiêu đề, str người gửi, u8 đã đọc, u8 có quà, u8 đã nhận, u8 hết hạn, u64 giờ gửi (ms Unix), u64 hết hạn lúc (0 không hết hạn)` (như `s2c/1215`) |
| 81 | MailContent | `u64 mã, str tiêu đề, str nội dung, str người gửi, u8 đã nhận, u8 hết hạn, u64 Xu, u64 Kim, u8 n`, mỗi món như một món của Bag: `u32 mã, str tên, u16 số lượng, u8 khoá, u8 cấp cường hoá, u8 hệ, u8 phẩm chất`, chỉ số món (như `s2c/1216`; tiền ở hai trường riêng thay cho vật phẩm tiền của game gốc, vì `u16` không đủ) |
| 82 | MailClaimed | `u64 mã thư, u8 được (1) hay không (0)` (như `s2c/1217`) |
| 83 | MailNew | một đầu thư: thư vừa tới, đẩy tới người đang online lúc nào cũng được (như `s2c/1222`) |
| 84 | MailDeleted | `u64 mã thư, u8 đã xoá` (như `s2c/1219`) |
| 85 | MailUnread | `u8` 1 khi còn thư chưa đọc (chấm đỏ của nút Thư, như `s2c/1220`). Lúc vào game chỉ gửi khi có (sau mọi gói vào game) |
| 86 | MailSendResult | `u8 kết quả (0 đã gửi, 1 không gửi được), str lời` (như `s2c/1280`, byte 0 khi gửi được) |
| 87 | MailSentList | `u8 n` (tối đa 50, mới trước), mỗi thư: `u64 mã thư (bên người nhận), str người nhận, str chủ đề, str nội dung, u64 giờ gửi (ms Unix), u8 trạng thái (0 chưa nhận, 2 đã nhận), u8 k`, mỗi món như một món của MailContent (như `s2c/1281`) |
| 90 | MarketInfo | `u8 n (9), n × {u8 mục, str tên, u32 số món}, str luật, u64 phí đăng bán (1.000), u16 số giờ bán (24), u8 phí chợ % (5), u64 giá thấp nhất (1.000), u64 giá cao nhất (100.000.000), u8 số món đang bán tối đa (20), u8 cho bán bằng Kim (1), u64 giá Kim thấp nhất (1), u64 giá Kim cao nhất (100.000), u8 phí chợ Kim % (5)` (như `s2c/116`; 4 trường Kim từ giao thức 17, [Bán bằng Kim](docs/rules/market.md#bán-bằng-kim)) |
| 91 | MarketPage | `u8 mục, str tên mục ("Đang bán" với 255), u16 số trang, u16 trang, u8 n` (tối đa 20), mỗi món: `u64 mã tin, u32 mã vật phẩm, str tên, str người bán, u16 số lượng, u8 cấp cường hoá, u8 hệ, u8 phẩm chất, u32 độ bền, u32 độ bền tối đa (0 không có), u64 giá, u8 tiền của giá (0 Xu, 2 Kim; từ giao thức 17), u64 hết hạn lúc (ms Unix)`, chỉ số món như Bag, mới đăng trước (MarketSearch: theo cách xếp đã chọn; xếp theo giá thì tin Xu trước rồi tin Kim) (như `s2c/1192` loại 1, 2) |
| 92 | MarketListed | `u64 mã tin, u8 ô túi, u16 số lượng` (như `s2c/112`) |
| 93 | MarketBought | `u64 mã tin` (như `s2c/115`); client tự hiện "Mua vật phẩm thành công!" như game gốc |
| 94 | MarketCancelled | `u64 mã tin` (như `s2c/113`) |
| 100 | GroundList | đồ đang nằm trên bản đồ vừa vào (như `s2c/1184`): `u16 bản đồ, u16 n, n ×` **bản ghi đồ trên đất** `u64 mã, u32 mã vật phẩm, str tên, u32 số lượng, u16 x, u16 y, u8 hệ (1 Hỏa, 2 Lôi, 4 Thủy, 0 không), u8 phẩm chất (0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi), u64 mã nhân vật làm rơi, u32 ms còn giữ riêng cho người đó (0: ai cũng nhặt được), u32 ms còn tới khi mất`, chỉ số món như Bag (món +0). Gửi ngay sau Players lúc vào game và sau khi qua cổng, **chỉ khi có món**: client bỏ hết đồ trên đất mỗi khi nhận Map. Quá 100 món thì phần sau đến bằng GroundAdd |
| 101 | GroundAdd | đồ vừa rơi (như `s2c/1182`), cùng bố cục GroundList; các món của một trận chung một gói. Người làm rơi nhận ngay sau BattleEnd, người khác cùng bản đồ nhận qua kênh. Mã đã có thì client thay món cũ |
| 102 | GroundRemove | món rời khỏi đất (như `s2c/1183`): `u16 bản đồ, u64 mã, u8 lý do (0 có người nhặt, 1 hết hạn, 2 bản đồ quá nhiều món)`. Gửi cho mọi người trên bản đồ đó; nhặt món không còn thì gửi riêng người nhặt (lý do 1). Mã không có thì client bỏ qua |
| 110 | SmithQuote | trả lời "hỏi giá" (không đổi gì): `u8 việc (0 nâng cấp, 1 luyện đá, 2 tách đá, 3 chuyển hoá, 4 đổi hệ, 5 ghép nhẫn Luyện Ngục, 6 Khai Linh, 7 Tẩy Linh, 8 Phóng sinh, 9 Ghép bùa, 10 Tẩy cánh / cải trang, 11–16 Bảo thạch như SmithGem), u8 sẵn sàng, str chữ, u8 tỉ lệ %, u64 phí, u8 tiền phí (0 Xu, 2 Kim), u64 Kim, u8 n`, n món sẽ ra: `u32 mã, str tên, u16 số lượng`, rồi thuộc tính riêng và chỉ số món như Bag. Chữ như cửa sổ của game ("Cần: 19 Xu\nCần: 0 Kim\nTỉ lệ thành công: 16%"); chưa sẵn sàng thì là lời nhắc, hay thêm dòng lý do cuối (thiếu tiền, tỉ lệ ≤ 40%, túi đầy). Việc 11–16 (giao thức 21): luôn thêm `u8 0` (không lựa chọn), `u16 lần hỏi` của SmithGem và nguyên liệu bị lấy `u8 n × {u32 mã vật phẩm, u8 cấp, u32 số}` (gộp theo mã + cấp, xếp tăng dần); app bỏ trả lời có lần hỏi cũ |
| 111 | SmithResult | kết quả "bắt đầu": `u8 việc, u8 kết quả (1 thành công, 0 thất bại), str chữ, u8 n`, n món sau việc (món vừa nâng, đá nhận được, nguồn và đích; Luyện đá thất bại: 1 bản ghi là viên đá được trả lại): `u8 ô túi`, rồi như một món của Bag. Sau đó CharacterInfo (tiền), BagSlots, Durability, DailyQuest (tiến độ). Không làm được thì chỉ Notice |
| 113 | GemRules | luật Bảo thạch (giao thức 21), gửi lúc vào game (sau Durability) và khi admin lưu cấu hình `smith`: `u8 cấp tối đa, u8 cho khảm trùng loại, u8 số lỗ tối đa, u8 số sao tối đa, u32 bảo thạch loại 1 (loại k là mã + k − 1), u32 Búa Đục Lỗ, u32 Búa Đặc Biệt, u32 Đá Tăng Sao, u8 n, n × u32 Kim tháo đá cấp 1..n, u8 k, k × {u8 mã chỉ số (như Bag), u8 n, n × u32 chỉ số đá cấp 1..n}` (k = 10 loại theo thứ tự loại 1..10). Xem [Bảo thạch](docs/rules/smith.md#bảo-thạch) |
| 112 | SmithCharmLimits | số bùa nhiều nhất mỗi lần Ghép bùa: `u8 n, n × {u32 mã bùa, u8 số bùa}`, mọi bậc của `charm_steps`. Gửi ngay trước SmithQuote khi hỏi giá Ghép bùa lúc chưa đặt bùa; bản game cũ bỏ qua |
| 114 | KimMenu | `u32 mã NPC, str tên NPC, str lời ("Con muốn đổi gì."), u8 n`; mỗi lựa chọn: `u8 số chọn, str chữ ("10 Kim nhận 100.000 Xu"), u64 Kim, u8 loại tiền nhận, u64 số nhận` |
| 115 | GemStars | % chỉ số mỗi sao của Nâng sao, gửi ngay sau mỗi GemRules: `u8 n, n × u16 % của sao 1..n`. Gói mới (27/12), client cũ bỏ qua nên không tăng giao thức. App dùng để tách phần đá + sao khỏi tổng trong bảng chi tiết món. Xem [Bảo thạch](docs/rules/smith.md#bảo-thạch) |
| 116 | SmithAutoStones | trả c2s SmithAutoStones: `u8 ô món, u8 tỉ lệ, u8 đạt tỉ lệ cao nhất, u8 n, n × {u8 ô, u16 số}`. Gói mới (29/12), client cũ bỏ qua. Xem [Tự chọn đá](docs/rules/smith.md#tự-chọn-đá) |
| 117 | SmithFeatures | `u8 cờ` (bit 0: có Tự chọn đá; bit 1: nhận c2s 32 UseMany, [Dùng nhiều](docs/rules/items.md#dùng-nhiều); bit 2: Nâng cấp, Tự chọn đá, Tẩy nhận [đồ đang mặc](docs/rules/smith.md#đồ-đang-mặc) qua ô 207, 208), gửi lúc vào game ngay sau GemStars. Gói mới (29/12), client cũ bỏ qua; app chỉ gửi c2s 126 hay 32 khi có cờ tương ứng (server cũ cắt kết nối khi gặp mã lạ) |
| 120 | WelfareInfo | bảng Phúc lợi (như `s2c/1236` và `s2c/1239` của ba khoá gộp lại): `str kỳ tháng ("2026-11"), u8 hôm nay đã điểm danh, u8 ngày, u8 số ngày của tháng, u32 mặt nạ ngày đã điểm danh (bit ngày − 1), u64 giờ reset (00:00 hôm sau, ms Unix), u8 q, q ×` **quà** (quà ngày theo chỉ số), rồi `u8 n` (3) phần, mỗi phần: `u8 phần (1 Điểm danh tháng, 2 Quà thăng cấp, 3 Online mỗi ngày), str tên, str kỳ ("2026-11", "-", "2026-11-20"), u32 tiến độ (ngày đã điểm danh, cấp, phút online hôm nay), u8 m`, mỗi mốc: `u32 mã, u32 điều kiện, u8 trạng thái (0 chưa đủ, 1 nhận được, 2 đã nhận)`, quà. **Quà**: `u64 Xu, u8 k, k × {u32 mã vật phẩm, str tên, u16 số lượng}` (mọi món khoá) |
| 121 | WelfareResult | kết quả một lần bấm: `u8 việc (0 điểm danh, 1–3 phần như WelfareClaim), u8 được, str chữ ("Điểm danh ngày 20: nhận 1 Đá cấp 6", "Hôm nay bạn đã điểm danh", "Đã nhận 5 phần thưởng"), u8 chỉ số quà ngày (255 khi không phải điểm danh hay không được), u8 n, n × u32 mã mốc vừa nhận` (như `s2c/1232`) |
| 122 | WelfareDots | `u8 mặt nạ` chấm đỏ của nút Phúc lợi (như `s2c/1279`): bit 0 quà online nhận được, bit 1 quà thăng cấp, bit 2 mốc tháng, bit 3 hôm nay chưa điểm danh. Lúc vào game chỉ gửi khi khác 0 (sau mọi gói vào game); sau đó gửi lại mỗi khi đổi: nhận quà, lên cấp, đủ phút online, 00:00 |
| 123 | GiftCodeResult | `u8 được (1) / không (0), str lời` |
| 124 | GiftCodeOpen | rỗng: client đóng hộp thoại NPC, mở cửa sổ Phúc lợi ở tab Giftcode (như `s2c/1224` rỗng của game gốc, sau dòng "Mã quà tặng" của Hương Lão). Server gửi NpcClose ngay sau, nên client chưa biết gói này vẫn tắt hộp chờ |
| 130 | RankingTabs | `u8 n, n × {u8 tab, str tên ("Cao thủ"), str tên cột ("Cấp độ", "Cấp", "Tổng cấp")}` (như `s2c/1254` kiểu 0). BXH chung: n = 10, tab 0–6, 11 "Danh vọng" (cột "Danh vọng"; thêm 09/12, dạng gói không đổi, client cũ đọc được); rồi thêm 12 "TB: Boss" (cột "Sát thương"), 13 "TB: PK" (cột "Điểm"); BXH Đấu Trường: n = 4, tab 7–10 |
| 131 | RankingList | `u8 tab, u8 n` (tối đa 100), mỗi dòng: `u32 hạng (từ 1), u64 mã nhân vật, str tên, u32 giá trị (cấp, tổng cấp cường hoá, danh vọng), u64 đạt lúc (ms Unix)`; rồi dòng của mình: `u32 hạng (0: chưa có tên trong bảng), u32 giá trị, u64 đạt lúc` (như `s2c/1254` kiểu 1). Hạng của mình tính trên cả server, kể cả ngoài 100; top 100 có thể cũ tới 30 giây, dòng của mình luôn mới. Tab Sứ quân: một dòng là một sứ quân (mã sứ quân, tên, cấp, lúc đạt cấp), dòng của mình là sứ quân của người hỏi, đọc mới mỗi lần ([Sứ quân](docs/rules/clan.md#bảng-xếp-hạng)). 12 châu: rỗng |
| 140 | OpenFees | `u16 n, n × {u32 mã món, u64 phí, u8 loại tiền}` (như `s2c/1272`: chỉ món phí > 0, món khác client gửi ngay) |
| 141 | OpenResult | `u32 món đã đập, u32 quà (mã món hay tiền 40, 42; bảo rương: mã trang bị, cường hoá, hệ trong BagSlots), u32 số lượng, u64 phí, u8 loại tiền` |
| 142 | OpenBatch | trả OpenItem có số món: `u32 món đã mở, u16 số xin mở, u16 số đã mở (ít hơn khi túi đầy giữa chừng), u64 tổng phí, u8 loại tiền, u16 n, n × {u32 quà, u32 số lượng, u8 cường hoá}` (quà gộp theo món và cường hoá, theo thứ tự nhận) |
| 143 | OpenChoosers | `u16 n, n × {u32 mã hộp, u8 m, m × u8 loại}`: các hộp người chơi chọn loại đồ và loại có trong hộp (mã như OpenChoose). Gửi ngay sau OpenFees, cả khi admin đổi bảng |
| 144 | OpenPickers | `u16 n, n × {u32 mã hộp, u8 m, m × {u32 món, u16 ít nhất, u16 nhiều nhất, u16 số ngày}}`: các hộp người chơi chọn đúng một món và món chọn được (số ngày 0 là vĩnh viễn). Gửi ngay sau OpenChoosers, cả khi admin đổi bảng |
| 150 | ItemDetail | `u8 nơi, u8 ô, u32 mã, str tên, u8 phẩm chất, u8 cấp cường hoá, u8 hệ, u16 bậc (1, 21, 51, 101), u8 n, n × {u8 mã chỉ số (bảng it0 như chỉ số món của Bag), str tên, u32 gốc (đã nhân phẩm chất), u32 phần cường hoá (từ giao thức 21 gồm cả bảo thạch và % sao)}`. Món không phải trang bị: n = 0. Client không cần gói này (bản ghi món đã có chỉ số); giữ cho công cụ |
| 151 | UpgradePreview | như ItemDetail (nơi 1, ô túi của món hay 207, 208 cho [đồ đang mặc](docs/rules/smith.md#đồ-đang-mặc), cấp cường hoá = cấp sau): chỉ số món sau lần nâng kế tiếp. Gửi ngay sau SmithQuote của nâng cấp (gói 110 với `bắt đầu` = 0) khi đứng gần Pháp sư và ô có trang bị chưa tới trần cường hoá của bậc, như `s2c/1258` của game gốc |
| 152 | GearBonus | `u8 nơi, u8 ô, u8 hệ, u16 % đúng hệ, u8 đúng hệ nhân vật (0/1), u8 số món của bộ (0: món không tính vào bộ nào), u16 % tấn công của bộ, u16 % HP của bộ, u8 số món cùng hệ đang mặc, u8 bộ đang chạy (0/1)`. Gửi ngay sau ItemDetail: dòng "Đúng hệ nhân vật: +x%" và "Bộ cùng hệ (n/4)" của cửa sổ chi tiết. Xem [Thưởng hệ và bộ](docs/rules/items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ) |
| 160 | CraftList | `u16 n`, mỗi công thức: `u16 mã, u8 nhóm (0 trang bị, 1 cánh, 2 Băng Kiếm), str tên, u16 cấp cần, u8 tỉ lệ %, u64 phí mỗi lần (Xu), u8 k, k × {u32 mã, str tên, u16 số}, u32 món ra (0: trang bị ngẫu nhiên), u8 ô trang bị (255 không), u16 cấp món ra, u16 số món ra` |
| 161 | CraftResult | `u16 mã, u16 số lần (1), u16 số lần thành công (0, 1), u8 n, n × u32 món nhận` |
| 170 | Friends | `u16 n, n × {u64 mã, str tên, u16 cấp, u8 đang trong game}`: người online trước, rồi theo tên |
| 171 | Whisper | `u64 mã người gửi, str tên người gửi, u64 mã người nhận, str tên người nhận, str chữ` (chữ đã làm sạch) |
| 180 | Zones | `u8 n, n × {u8 khu, u8 độ đông (0 vắng, 1 vừa, 2 đông), u8 số người, u8 tối đa}` |
| 181 | Zone | `u16 bản đồ, u8 khu, u8 số khu`: khu đang đứng. Gửi ngay sau Map (vào game, qua cổng) và sau khi đổi khu; client bỏ người, quái, đồ trên đất của khu cũ |
| 200 | LuckyResult | trả lời LuckyFlip (như `s2c/1189`): `u8 được, u8 chế độ, u8 ô, u8 n, n ×` **thẻ** (9 thẻ của lưới lượt cuối; 0 khi không được), `u8 m, m ×` **thẻ** (quà đã nhận, mỗi lượt một), `str chữ` ("Bạn nhận được: Xu x1.500, Đá cấp 5 x2", rồi mỗi mốc thưởng vừa gửi một dòng sau `\n` "Đạt mốc 20 lượt: quà đã gửi vào Hòm thư"; không được thì là lời từ chối). **Thẻ**: `u32 mã món (tiền: 40 Xu, 42 Kim), str tên, u32 số lượng, u8 khoá` |
| 201 | LuckyMilestones | (giao thức 16) `u8 trạng thái (0 tắt, 1 chưa bắt đầu, 2 đang diễn ra, 3 đã kết thúc), u64 bắt đầu, u64 kết thúc (ms Unix; 0 khi tắt), u32 đã lật trong đợt, u8 n, n ×` **mốc** theo số lượt tăng dần; mốc = `u32 mã, u32 số lượt cần, u8 đã gửi, u8 m, m ×` **thẻ** (tiền luôn khoá 0). Trả LuckyMilestones (c2s); server tự gửi sau mỗi LuckyResult được, và lúc vào game khi có đợt (lúc đó mốc đến hạn mà chưa gửi cũng được gửi thư như c2s 201) |
| 210 | AutoStatus | giờ tự động (như `s2c/1276`): `u8 loại (0 mở, 1 bắt đầu, 2 dừng, 100 server tự gửi), u8 mã (0 được), str lời, u8 đang chạy, u64 còn lại ms, u64 đã dùng miễn phí hôm nay ms, u64 hạn miễn phí mỗi ngày ms, u16 cấp mở`. Server tự gửi (loại 100) khi hết giờ (lời "Đã hết giờ tự động, …", đang chạy 0), qua 0:00 lúc đang chạy, rời bản đồ lúc đang chạy (không lời), dùng Bùa Tự Động |
| 220 | DuelInvited | lời mời khiêu chiến (như `s2c/17`): `u64 mã lời mời, u64 mã người mời, str tên, u16 cấp, u32 thắng, u32 thua, u8 cho xem, u8 không dùng kỹ năng, u16 giây còn lại`. Client tự từ chối khi hết giờ |
| 221 | DuelRefused | người được mời từ chối (như `s2c/16`): `str tên`. Client báo "… từ chối lời mời khiêu chiến của bạn!" |
| 222 | DuelStart | trận khiêu chiến mở, gửi cả hai: `u64 mã trận`, đối thủ như một người của Players, `u8 không dùng kỹ năng, u8 cho xem`, rồi đúng bố cục BattleStart (mã spawn 0, mã quái 0, tên, cấp, hệ của đối thủ, hình 0) nhìn từ phía người nhận (mình là bên 0). Sau đó là gói trận thường (BattleTurn, BattleCast, BattleSkip, BattleEnd), cũng nhìn từ phía người nhận; nước, kỹ năng, Flee gửi như trận quái. BattleEnd: 0 EXP, 0 Xu; người đầu hàng nhận kết quả 2, người kia 1 |
| 223 | WatchList | danh sách trận đang đánh có "Cho xem" (như `s2c/1269` loại `0x67`): `u8 mở cửa sổ, u16 n`, n × trận `u64 mã, u64 mã người mời, str tên, u16 cấp, u64 mã người được mời, str tên, u16 cấp, u32 giây đã đánh, u16 số người xem, u8 không dùng kỹ năng, u8 xếp hạng, u8 bậc` (xếp hạng 1 và bậc 1–4 cho trận Đấu Trường xếp hạng, 0 0 cho khiêu chiến; từ giao thức 8). Trận xếp hạng luôn có trong danh sách |
| 224 | WatchMatch | gửi người đang mở cửa sổ và còn ở Đấu Trường: `u8 loại`, 0 thêm hay đổi + một trận (trận mở, số người xem đổi), 1 bỏ + `u64 mã trận` (trận hết) |
| 225 | WatchStart | bắt đầu xem: `u64 mã trận`, người mời rồi người được mời như hai người của Players, `u8 không dùng kỹ năng, u32 giây đã đánh, u8 giây còn lại của lượt`, rồi đúng bố cục BattleStart nhìn từ phía người mời (kiểu trận 9). Sau đó mọi gói trận của người mời; hết trận: BattleEnd 1 nếu người mời thắng, 0 nếu thua, 0 EXP, 0 Xu |
| 226 | DuelPrizeRules | luật phần thưởng khiêu chiến: `u8 loại tiền được chọn (bit 0 Xu, bit 1 Kim; 0 là ẩn), u8 phí %, u64 Xu ít nhất, u64 Xu nhiều nhất, u64 Kim ít nhất, u64 Kim nhiều nhất, u16 số trận mỗi ngày`. Gửi lúc vào game khi đang bật, và cho mọi người online khi quản trị lưu `arena`. Client cũ bỏ qua. Xem [Phần thưởng khiêu chiến](docs/rules/arena.md#phần-thưởng-khiêu-chiến) |
| 227 | DuelPrizeInvited | lời mời khiêu chiến có phần thưởng: bố cục DuelInvited rồi `u8 loại tiền, u64 số mỗi bên góp, u64 người thắng nhận, u8 phí %`. Client cũ bỏ qua, lời mời tự hết hạn |
| 230 | PlayerInfo | `u64 mã, u8 có`; 0: người đó không trong game, hết gói. 1: `str tên, u8 hệ, u16 cấp, 6 × u8 ngoại hình, u32 máu, u32 máu tối đa, u64 kinh nghiệm, u64 kinh nghiệm lên cấp, 4 × u32 tiềm năng gốc, 4 × u32 phần đồ cộng` (Cường Lực, Thân Pháp, Nội Lực, Thể Lực), `u32 tấn công, u32 phòng thủ, u32 chính xác, u32 né tránh, u32 chí mạng`, đuôi đồ của bản ghi người chơi trong Players (50), đồ đang mặc như Equipment, rồi `u8 n, n × {u8 ô, u32 độ bền, u32 độ bền tối đa}` của món đang mặc có độ bền tối đa > 0, rồi `u8 n, n ×` bố cục GearBonus (152, nơi 0) của món đang mặc có dòng đúng hệ hay bộ cùng hệ, tính theo người được xem (cả hai từ giao thức 6), rồi `u32 danh vọng` (giao thức 13) |
| 231 | ChatBlocks | `u8 lệnh (dội lại), u8 kết quả (0 được), str lời (rỗng khi được), u16 n, n × {u64 mã, str tên}`: cả danh sách chặn sau lệnh, theo tên |
| 232 | ReportResult | `u8 kết quả (0 được), str lời (rỗng khi được)` |
| 240 | ArenaStatus | trạng thái Đấu Trường xếp hạng (như `s2c/1269 0x07` / `0x69`): `u8 trong hàng chờ, u32 giây đã chờ (0 khi không trong hàng; tự vào lại hàng thì từ 0; client cộng thêm giây tự đếm cho đồng hồ "Tìm đối thủ... m:ss"), u8 bậc (0 dưới cấp 30, 1–4), u32 điểm, u32 hạng (0 chưa có), u16 trận hôm nay, u16 trận cần cho thưởng ngày, u16 trận tuần, u16 trận cần để xếp hạng tuần, u64 giờ mở, u64 giờ đóng (phiên đang mở, hay phiên kế; 0 0 khi không có lịch), u8 đang mở`. Trả lời ArenaStatus (c2s 240); server còn tự gửi lúc báo danh, rời hàng, ghép được trận, hết trận, tự vào lại hàng, mở và đóng phiên |
| 241 | ArenaMatchFound | ghép được trận xếp hạng (thẻ đối thủ), gửi ngay trước DuelStart: `u8 bậc`, đối thủ như một người của Players, `u32 điểm đối thủ, u32 điểm của mình` |
| 243 | Titles | Sổ danh hiệu: `u64 giờ máy chủ (ms Unix), u16 đang đeo (0 = không đeo), u16 n`, n × `u16 danh hiệu, u64 hạn (ms Unix)`, theo mã tăng dần, chỉ danh hiệu còn hạn. Trả lời Titles; server tự gửi mỗi khi sổ đổi (dùng thẻ, Đeo, Tháo, hết hạn: [Hết hạn báo ngay](docs/rules/arena.md#hết-hạn-báo-ngay)) |
| 250 | Clan | trả lời Sứ quân (như `s2c/1265`): `u8 loại` + thân (0 Mine, 1 List, 2 Detail, 6 Applications, 11 Members, 22 Logs, 23 Activity (mục tiêu tuần, lượt Tiễu phỉ / Phỉ tướng, lượt đang diễn ra), 26–29 Binh pháp / Quân nhu, 100 Config, 102 Invite, 103 Raid (lượt đang diễn ra), 104 mở Hậu cần). Xem [Sứ quân](docs/rules/clan.md#s2c-250-clan-u8-loại--thân) |
| 251 | ClanTags | thẻ sứ quân trên đầu (như `s2c/1267`, thêm byte Uy danh từ giao thức 12). Xem [Sứ quân](docs/rules/clan.md#s2c-251-clantags) |
| 252 | ClanChat | lịch sử kênh sứ quân (như `s2c/1266`): `u8 thay, u8 n, n × {u64 lúc, u64 mã người gửi, str tên, u8 chức, str chữ}`; lúc vào game và khi vào / rời sứ quân. Xem [Sứ quân](docs/rules/clan.md#s2c-252-clanchat-giao-thức-10) |
| 254 | Refused | `u16 opcode c2s của gói bị từ chối` (giao thức 19, project đặt). Ngay sau Notice mang lời từ chối: gói đó không được làm và không có gói kết quả nào của nó tới nữa; nhiều nhất một lần cho mỗi gói của client. Gói nào có, gói nào không: [Từ chối một yêu cầu](docs/rules/protocol.md#từ-chối-một-yêu-cầu) |
| 255 | Error | `str lý do`. Server đóng kết nối ngay sau gói này |
| 260 | DeviceCheck | `u8 bật (0: không kiểm, ngừng kiểm lại), u16 giây kiểm lại` (0: chỉ kiểm một lần; server gửi 300): mời client kiểm thiết bị; bật = `[alerts] device_checks` (công tắc từ xa, sửa được trong admin Cấu hình → Cảnh báo, không cần bản client mới), gửi lúc vào game ngay sau Durability. Client cũ không đăng ký nên bỏ qua; client mới chỉ gửi DeviceReport sau gói này, nên client mới không gửi gói lạ tới server cũ. Không đổi giao thức. Xem [Kiểm tra thiết bị](docs/rules/device.md) |
| 261 | DonateButton | `u8 nền tảng đang hiện nút Nạp Kim trên HUD` (bit 0 Android, 1 iOS, 2 máy tính): gửi cuối lúc vào game khi khác 0, và cho mọi người online khi quản trị lưu khoá `donate` (0 là ẩn). Client cũ bỏ qua; không đổi giao thức. Xem [Nút Nạp Kim trong game](docs/rules/donate.md#nút-nạp-kim-trong-game) |
| 262 | DonateInfo | `u8 đang mở` (0: hết gói), `str ngân hàng, str mã BIN, str số tài khoản, str chủ tài khoản, str nội dung chuyển khoản của tài khoản này, u64 tối thiểu, u64 bước, u64 tối đa, u8 n, n × u64 mức gợi ý` (đồng), rồi đuôi Kim `u32 Kim mỗi 1.000 đồng, u8 m, m × {u64 từ số tiền, u16 %}` (bậc thưởng), `u16 %, str tên` (đợt khuyến mại tài khoản đang được; 0 và rỗng khi không có). Client cũ bỏ qua đuôi |
| 263 | EmailVerify | `u8 bắt buộc, str Gmail lúc đăng ký đã che, u8 số chữ số của mã, u8 còn mã đã gửi, u16 giây chờ gửi lại`: tài khoản chưa xác minh, ngay trước LoginResult; bắt buộc thì LoginResult là lỗi. Client cũ bỏ qua; không đổi giao thức. Xem [Xác minh Gmail](docs/rules/verify.md#giao-thức) |
| 264 | EmailVerifyResult | `u8 việc (1 gửi mã, 2 nhập mã), u8 được, str câu báo, u16 giây chờ gửi lại` |
| 265 | Security | trạng thái Gmail của tài khoản và kết quả của việc vừa làm: lúc vào game, hay trả lời C2S 265. Client cũ bỏ qua; không đổi giao thức. Bố cục: [Gói](docs/rules/security.md#gói) |
| 270 | SpendInfo | `u8 trạng thái` (0: hết gói), giờ của đợt, Kim đã tiêu, ghi chú, các mốc và quà: gửi lúc vào game khi có đợt và mỗi khi đổi. Client cũ bỏ qua; không đổi giao thức. Xem [Mốc tiêu Kim](docs/rules/spend.md#gói) |
| 271 | TopupInfo | cùng bố cục với SpendInfo, tổng và mốc tính bằng đồng đã nạp: gửi lúc vào game khi có đợt, khi một giao dịch Nạp Kim vừa gửi Kim, và mỗi khi đổi. Client cũ bỏ qua; không đổi giao thức. Xem [Mốc nạp](docs/rules/topup.md#gói) |
| 280 | Stash | `u8 mở, u8 sức chứa, u8 n, n × {u8 ô, bản ghi món như Bag, u32 độ bền, u32 độ bền tối đa, u8 trạng thái hạn, u64 số}`: sau dòng "Kho đồ" của NPC (mở = 1) và sau mỗi gói Stash. Xem [Kho đồ](docs/rules/stash.md#gói) |
| 281 | PinLock | trạng thái khoá đồ và kết quả của việc vừa làm: lúc vào game, trả lời C2S 281, hay khi chặn một việc vì đồ đang khoá. Bố cục: [Gói](docs/rules/pin-lock.md#gói) |
| 290 | SnowInfo | `u8 trạng thái` (0: hết gói), thẻ cần mở, giờ, NPC, Hoa Tuyết, công thức, hai bảng mốc: gửi lúc vào game khi có sự kiện, mỗi khi đổi, và sau mỗi gói Snow. Client cũ bỏ qua; không đổi giao thức. Xem [Sự kiện Noel](docs/rules/snow.md#gói) |
| 300 | ReferralState | `u8 bật`: mã giới thiệu đang bật hay tắt; gửi lúc vào game khi bật, và cho mọi người online khi quản trị viên lưu khoá `referral`. Client cũ bỏ qua; không đổi giao thức. Xem [Mã giới thiệu](docs/rules/referral.md#gói) |
| 301 | ReferralInfo | trả Referral: `u8 bật` (0: hết gói), hai tỉ lệ, số ngày, mã của mình, người mời mình, lý do không nhập được, những người đã nhập mã. Xem [Mã giới thiệu](docs/rules/referral.md#gói) |
| 310 | ClanWarState | trạng thái Tranh Bá của mình: giai đoạn, các giờ, ở chiến trường và khu, điểm, chuỗi, sát thương, thắng / thua, bảo vệ tới, sứ quân và hai hạng. Lúc vào game, vào / rời, sau mỗi trận Tàn Sát, mỗi lần kiểm cho người ở chiến trường. Giao thức 18. Xem [Gói Tranh Bá](docs/rules/clan.md#gói-tranh-bá) |
| 312 | ClanWarClock | `u64 giờ server lúc gửi` (ms): ngay trước mỗi ClanWarState; client cũ bỏ qua. Xem [Gói Tranh Bá](docs/rules/clan.md#gói-tranh-bá) |
| 311 | ClanWarBoard | trả ClanWar việc 1: hai bảng sứ quân (Sát Thương Boss, Chiến PK), tối đa 50 dòng mỗi bảng, và dòng của sứ quân mình. Xem [Gói Tranh Bá](docs/rules/clan.md#gói-tranh-bá) |
| 320 | RegisterGuard | `u8 mã khi đăng ký, u8 mã khi đăng nhập` (0/1): ngay sau Welcome, chỉ khi có ít nhất một cái bật; tắt hết thì không gửi. Gửi lại ngay trước LoginResult khi Login bị chặn vì mã trên kết nối chưa xin ảnh đăng nhập. Client cũ bỏ qua; không đổi giao thức. Xem [Chống lập nick](docs/rules/register-guard.md#giao-thức) |
| 321 | Captcha | `u32 mã` (0: lúc này không cần nhập), `u8 số ký tự, u32 n, n byte PNG`; ảnh cho đăng nhập thêm `u8 1` ở cuối: trả C2S 320, và ảnh mới ngay trước RegisterResult / LoginResult lỗi trên kết nối đã xin ảnh cho việc đó |
| 322 | LoginTicket | `str vé`: ngay trước LoginResult khi mật khẩu đúng và trước RegisterResult khi đăng ký được, khi captcha đăng nhập trong game bật hay có giới hạn lần sai theo tài khoản, theo IP (mặc định có). Login sau kèm vé thì không bị hỏi mã và vẫn được kiểm mật khẩu lúc tài khoản hay IP đang bị chặn dò mật khẩu (tự nối lại). Client cũ bỏ qua. Xem [Vé đăng nhập](docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game) |
| 330 | LoginToken | `str mã ghi nhớ` (64 chữ số hex; rỗng: máy này không còn mã, xoá mã đang giữ): trả RememberDevice, và ngay trước LoginResult lỗi khi mã của LoginToken (c2s) sai, hết hạn hay đã thu hồi. Chỉ gửi cho client 19. Xem [Ghi nhớ máy](docs/rules/remember.md) |
| 340 | ProfileInfo | trả Profile việc 0: `u8 đổi tên bật, u8 tiền, u32 giá, u8 ngoại hình bật, u8 tiền, u32 giá` (tiền: 0 Xu, 2 Kim). Chỉ gửi khi hỏi. Xem [Đổi tên, Ngoại hình](docs/rules/profile.md#gói) |
| 341 | ProfileDone | sau Profile việc 1, 2 làm được: `u8 việc (1, 2), str tên, u8×6 lựa chọn` (tên và khối lựa chọn mới). Chỉ gửi sau khi client hỏi |
| 350 | LoginNotice | `str tiêu đề, str lời`: ngay sau Welcome (và RegisterGuard), chỉ khi trang quản trị bật thông báo và có lời. Client cũ bỏ qua; không đổi giao thức. Xem [Thông báo ở màn Đăng nhập](docs/rules/login-notice.md#gói) |
| 360 | PackageCheck | `u8 n (≤ 20), n × (str lời nhắn, u8 cho vào game, u8 m (≤ 50), m × str gói)`: ngay sau Welcome (và RegisterGuard), trước LoginNotice, chỉ khi trang quản trị bật và nền tảng máy (Hello) có nhóm có gói. Client cũ bỏ qua; không đổi giao thức. Xem [App nguy hiểm](docs/rules/package-guard.md#gói) |
| 370 | TrialInfo | cả cửa sổ Vượt Tháp: bước đang ở, máu, số ải đã qua, máu sứ quân còn lại, thẻ, các ải và chiêu, quà có thể ra, quà đang giữ, giây còn tới 0:00. Từng byte ở `crates/protocol/src/opcodes.rs`. Trả Trials, và sau BattleEnd của trận ải. Xem [Vượt Tháp](docs/rules/trials.md) |
| 371 | TrialCharge | tuyệt chiêu trong trận ải: đang tụ hay choáng, chuyện vừa xảy ra, chiêu, lượt còn, vùng ô trên bàn, hai thanh Đỡ và Phản, thẻ đang mang. Từng byte ở `crates/protocol/src/opcodes.rs`. Chỉ trong trận ải, ngay TRƯỚC gói BattleStart, BattleTurn, BattleCast, BattleSkip nó đi kèm. Xem [Vượt Tháp](docs/rules/trials.md) |

Như trong game, server giữ bảng lựa chọn tạo nhân vật và gửi cho client (gói 6); client vẽ các hàng ‹ › theo bảng đó.

Cũng như game, không có gói để client hỏi túi đồ hay nhiệm vụ: server **tự gửi** CharacterInfo, cả túi (Bag) và nhiệm vụ (Quests) lúc vào game, và gửi lại gói nào đổi sau mỗi thao tác. Sau TalkNpc, server gửi theo thứ tự: NpcSay, QuestDone, Notice, rồi CharacterInfo, Bag, Quests (gói nào không có gì thì bỏ). Sau UsePortal và EnterRegion: Map, Zone, Mobs, Players, GroundList (khi khu có đồ rơi), rồi như trên; sau UsePortal ở biển "Bản đồ" chỉ có WorldMap. Các gói 51–55 đến bất cứ lúc nào (do người khác), xen giữa các trả lời; client không được coi gói nào sau một thao tác là trả lời của nó chỉ vì đến sau. Sau một thao tác, túi đổi ít (tối đa 8 ô) thì server chỉ gửi các ô đổi (BagSlots), nhiều hơn thì gửi lại cả túi (Bag); chỗ nào trong bảng ghi "Bag" sau một thao tác là một trong hai gói này. Hết trận và khi nhận quà boss (qua hòm thư) cũng theo luật này.

### Server đóng kết nối khi

- gói đầu không phải Hello, hoặc sai phiên bản;
- gửi gói 5–22, 40–42, 50, 60–61, 70, 80–99, 100, 110–115, 120–123, 130–131, 140–141, 150, 160–161, 170–173, 180–181, 200–201, 210, 220–224, 230–232, 240–244, 250 khi chưa đăng nhập, hoặc gói 8–22, 40–42, 50, 60–61, 70, 80–99, 100, 110–115, 120–123, 130–131, 140–141, 150, 160–161, 170–173, 180–181, 200–201, 210, 220–224, 230–232, 240–244, 250 khi chưa vào game; riêng Move thì bỏ qua, không đóng ([Di chuyển](docs/rules/movement.md#move-tới-sai-lúc));
- độ dài N ngoài khoảng cho phép, opcode lạ, gói sai bố cục, kênh chat lạ;
- 120 giây không nhận gói nào (client Unity gửi Ping mỗi 2 giây ngoài bản đồ, mỗi 30 giây trên bản đồ, như game gốc; tắt màn hình lâu hơn thì client tự nối lại khi mở lại);
- sai mật khẩu (hay gửi mã ghi nhớ máy không dùng được) 5 lần trong một kết nối (tính cả lần Login bị từ chối vì IP hay tài khoản đang bị [chặn dò mật khẩu](docs/rules/register-guard.md#chặn-dò-mật-khẩu));
- nhân vật vào game ở kết nối khác (gói Kicked trước);
- server đang dừng để bảo trì: mọi kết nối bị đóng không kèm gói nào, client tự nối lại ([Dừng server](#dừng-server));
- client không đọc kịp: 256 gói của người khác đang chờ ghi (Kicked), hoặc ghi một gói quá 10 giây;
- gửi gói quá nhanh ("Gửi gói quá nhanh"; Move dồn về sau lúc mạng đứng thì chỉ bỏ gói thừa, [Giới hạn](docs/rules/limits.md#tần-suất-gói));
- IP đã có đủ số kết nối cùng lúc: kết nối mới nhận Error "Quá nhiều kết nối từ địa chỉ này" rồi bị đóng ngay.

## Luật

Luật của từng tính năng, số đo của game gốc và chỗ bản làm lại khác game gốc nằm ở `docs/rules/`:

| Tính năng | File |
|---|---|
| Tài khoản: form đăng ký, mật khẩu | [accounts.md](docs/rules/accounts.md) |
| API công khai cho trang web: đăng ký, đăng nhập (cookie phiên), xem tài khoản, giới hạn, IP thật sau Caddy | [public-api.md](docs/rules/public-api.md) |
| Nhân vật: tạo, cấp và EXP, tiềm năng, chỉ số theo hệ, học kỹ năng | [characters.md](docs/rules/characters.md) |
| Thế giới, di chuyển, lưới bản đồ | [movement.md](docs/rules/movement.md) |
| Định dạng `data/world.toml` và giới hạn kiểm lúc khởi động | [world-data.md](docs/rules/world-data.md) |
| Nhiều người chơi: danh sách, PlayerMove, mỗi nhân vật một kết nối | [multiplayer.md](docs/rules/multiplayer.md) |
| Chat | [chat.md](docs/rules/chat.md) |
| Bạn bè, chat riêng | [friends.md](docs/rules/friends.md) |
| Sứ quân (bang hội): lập, xin, duyệt, mời, chức và quyền, góp, nâng cấp, duy trì, giải tán, chat kênh 3, thẻ trên đầu, BXH Sứ quân | [clan.md](docs/rules/clan.md) |
| Xem thông tin, chặn chat, báo cáo người chơi khác | [social.md](docs/rules/social.md) |
| Khu của bản đồ: 100 khu, 20 người mỗi khu, quái và đồ riêng từng khu | [zones.md](docs/rules/zones.md) |
| Trận match-3, sát thương, kỹ năng trong trận, phần thưởng | [battle.md](docs/rules/battle.md) |
| Boss nhiều người | [boss.md](docs/rules/boss.md) |
| Túi đồ, tiền, thuộc tính món, trang bị, độ bền | [items.md](docs/rules/items.md) |
| Đồ rơi trên đất | [drops.md](docs/rules/drops.md) |
| Danh mục đủ 731 vật phẩm: ý nghĩa, cách dùng, server dùng được chưa | [item-catalog.md](docs/rules/item-catalog.md) |
| Chế tạo: trang bị 6 loại Bậc I–III, cánh, Băng Kiếm (theo CR1 03/12) | [craft.md](docs/rules/craft.md) |
| Cửa hàng, Đổi Kim | [shops.md](docs/rules/shops.md) |
| Pháp sư: nâng cấp, luyện đá, tách đá, chuyển hoá | [smith.md](docs/rules/smith.md) |
| Hòm thư, gửi thư giữa người chơi, Thư đã gửi, thư quà đạt cấp | [mail.md](docs/rules/mail.md) |
| Chợ trời | [market.md](docs/rules/market.md) |
| Kho đồ ở Ngọc Nga: 30 ô, cất vào, lấy ra, sắp xếp | [stash.md](docs/rules/stash.md) |
| Khoá đồ bằng mã 4 số, tự khoá lại sau 8 giờ hay giờ người chơi chọn | [pin-lock.md](docs/rules/pin-lock.md) |
| Bảo mật trong game: đổi mật khẩu, xác minh Gmail của tài khoản đang chơi | [security.md](docs/rules/security.md) |
| Ghi nhớ máy: mã ghi nhớ thay mật khẩu khi tự nối lại và Ghi nhớ đăng nhập (giao thức 19), thu hồi | [remember.md](docs/rules/remember.md) |
| Nhiệm vụ | [quests.md](docs/rules/quests.md) |
| Nhiệm vụ hằng ngày | [daily.md](docs/rules/daily.md) |
| Bảng xếp hạng: 7 tab của game gốc và tab Danh vọng, hoà điểm theo lúc đạt, bộ nhớ đệm | [ranking.md](docs/rules/ranking.md) |
| Phúc lợi: điểm danh tháng, quà thăng cấp, quà online, chấm đỏ | [welfare.md](docs/rules/welfare.md) |
| Mã quà tặng | [giftcode.md](docs/rules/giftcode.md) |
| Đập trứng, mở rương: phí, bảng quà đo | [open.md](docs/rules/open.md) |
| Lật hình may mắn: Vé may mắn, lưới 9 ô, Lật x10, bảng quà project chốt, thưởng mốc lượt lật trong đợt (thư Hệ Thống) | [lucky.md](docs/rules/lucky.md) |
| Mốc tiêu Kim: đợt có giờ, đếm Kim tiêu, nhận quà mốc, hết đợt gửi thư | [spend.md](docs/rules/spend.md) |
| Mốc nạp: đợt có giờ, đếm tiền Nạp Kim đã gửi Kim, nhận quà mốc, hết đợt gửi thư | [topup.md](docs/rules/topup.md) |
| Sự kiện Noel: nhặt nguyên liệu, chế hộp quà ở Cây Thông Noel, mở hộp, đắp Người Tuyết, quà mốc; mọi số sửa trong admin | [snow.md](docs/rules/snow.md) |
| Mã giới thiệu: nhập mã 6 chữ cái của người mời mình, mỗi lần ủng hộ hai bên nhận thêm Kim theo % | [referral.md](docs/rules/referral.md) |
| Đổi tên, Ngoại hình ở menu ba gạch: trả Kim hay Xu, luật tên như tạo nhân vật, người khác thấy ngay | [profile.md](docs/rules/profile.md) |
| Cài đặt trang web: bật tắt đăng nhập, đăng ký, tải game; link tải, Zalo, Facebook, Telegram (thanh Cộng đồng ghim); hộp thông báo khi vào trang chủ | [site.md](docs/rules/site.md) |
| Thông báo ở màn Đăng nhập của game (trang quản trị đặt tiêu đề, lời; mỗi nội dung hiện một lần mỗi lần mở app) | [login-notice.md](docs/rules/login-notice.md) |
| App nguy hiểm trong máy (nhóm gói Android, iOS; lời nhắn; cho vào game hay chặn; danh sách máy phát hiện) | [package-guard.md](docs/rules/package-guard.md) |
| Đấu Trường (M29, NPC 168–170) và Khiêu chiến: lời mời, hết hạn, chờ mời lại, trận người đánh người, thắng thua | [arena.md](docs/rules/arena.md) |
| Điểm năng động của Hương Lão: điểm tuần, Đổi vật phẩm trừ điểm (project đặt 12/12) | [activity.md](docs/rules/activity.md) |
| Thanh vàng: thỏi vàng của trận thắng quái cộng điểm, thanh đầy tự đổi thưởng (lần đầu của tài khoản trong tuần hay tháng, rồi các lần sau), lịch sử cho quản trị | [gold-bar.md](docs/rules/gold-bar.md) |
| Tự động đánh quái: giờ miễn phí mỗi ngày, Bùa Tự Động, cấp mở, đếm giờ khi chạy | [auto.md](docs/rules/auto.md) |
| Giới hạn kết nối, đăng ký, tần suất gói | [limits.md](docs/rules/limits.md) |
| Quên mật khẩu qua Gmail trên web: mã 6 số gửi qua Resend hoặc Brevo (bật cả hai thì chia lần lượt, bên lỗi thì chuyển bên kia), cấu hình (công tắc, địa chỉ gửi, key từng dịch vụ) trên trang quản trị | [recover.md](docs/rules/recover.md) |
| Kiểm tra thiết bị: root, jailbreak, giả lập, Frida, hook, debugger, công cụ gian lận; client báo, server lưu và mở cảnh báo, nhắc người chơi một lần mỗi phiên | [device.md](docs/rules/device.md) |
| Database, transaction, thứ tự khoá | [storage.md](docs/rules/storage.md) |
| Quy ước trên dây ngoài bảng Giao thức | [protocol.md](docs/rules/protocol.md) |
| Quy tắc viết code: tầng, enum lời, số là enum, hàm dùng chung, test | [code.md](docs/rules/code.md) |
| Lời theo ngôn ngữ: file locales, khoá, tham số, test, thêm ngôn ngữ | [i18n.md](docs/rules/i18n.md) |
| API và trang quản trị: bật, tài khoản quản trị, JWT + refresh token, sửa người online, khoá tài khoản, lịch sử thao tác, cấu hình sửa lúc chạy (đồ rơi, cửa hàng, Đổi Kim), sự kiện và lịch (Xu, EXP, tỉ lệ rơi), mô phỏng trận | [admin.md](docs/rules/admin.md) |

## Việc tiếp theo

Danh sách đầy đủ cho cả Unity và server, xếp theo thứ tự nên làm: [docs/remake/roadmap.md](../docs/remake/roadmap.md). Phần của server:

1. **Client Unity**: `RemoteAuthService : IAuthService` dùng `System.Net.Sockets.TcpClient`, gửi các gói trên; màn tạo nhân vật lấy bảng lựa chọn từ gói 6; bỏ màn Chọn máy chủ.
2. **Túi đồ**: gói cập nhật túi chỉ gửi phần đổi. Pháp sư và 8 cửa hàng thật đã có (30/11, [Pháp sư](docs/rules/smith.md)); Chế tạo đã có (30/11, theo bản CR1 03/12: 6 loại trang bị, phí Xu; Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục, Linh thú có từ 04/12 (Khai Linh +1 tới +8, 3% mỗi cấp; cửa sổ project đặt), [Chế tạo](docs/rules/craft.md)); còn: ô cánh và cánh nâng tới +16, thưởng hệ và thưởng bộ của đồ chế tạo, hào quang khi đủ 4 món +8/+12/+14/+16; Túi vải, Tẩy Tủy Đan, Tẩy Kinh Đan đã có (01/12, [Túi vải](docs/rules/items.md#túi-vải), [Tẩy điểm](docs/rules/characters.md#tẩy-điểm)), còn đo trên game gốc câu báo khi dùng và tẩy điểm có trả cả Thể Lực tự cộng không; đo R, trần, phí nâng cấp từ +7→+8 (và R theo loại món dưới +6) để thay các số đoán (+6→+7 và Luyện đá thất bại đã đo 30/11).
3. **Nhiệm vụ**: trang quản trị đã có (30/11, [Quản trị](docs/rules/admin.md): nhiệm vụ kẹt, sửa tay bước và tiến độ khi offline); còn sửa định nghĩa nhiệm vụ không cần khởi động lại. Nhiệm vụ hằng ngày đã có (29/11), cả Nâng cấp trang bị (30/11); điểm năng động đã có (03/12, [Điểm năng động](docs/rules/activity.md): còn đo trên game gốc luật quái quá thấp); còn mã thật của Tiêu diệt Boss và Nâng cấp trang bị.
4. **TLS** (`tokio-rustls`) để nghe được ngoài máy; khi đó bỏ giới hạn loopback, cookie refresh token quản trị đã thêm `Secure` khi đi qua HTTPS (Caddy). Từ giao thức 19 bản game chỉ gửi mật khẩu ở lần đăng nhập đầu trên mỗi máy, các lần sau gửi mã ghi nhớ thu hồi được ([Ghi nhớ máy](docs/rules/remember.md)); cổng game vẫn chưa mã hoá nên lần đầu đó và mã ghi nhớ vẫn cần TLS.
5. **Quản trị** (đã có 30/11, [Quản trị](docs/rules/admin.md)): đồ rơi, cửa hàng, sự kiện và lịch sửa lúc chạy, lưu trong database (30/11); còn nhiều tài khoản admin có phân quyền (chỉ xem, GM, quản trị), sửa lúc chạy các mục khác của world.toml (quái, nhiệm vụ), thống kê đồ rơi thật, mã quà tặng, AI mô phỏng trận mạnh hơn (so với v3 của app).
6. Giới hạn số kết nối, số lần đăng ký theo IP và tần suất gói: đã có (29/11, [Giới hạn](docs/rules/limits.md)). Còn: giới hạn số lần đăng nhập sai theo IP (hiện chỉ theo kết nối), chặn IP theo danh sách.
7. Thế giới: lưới M6 (chưa bắt được gói `s2c/11`); quái đi lại trên lưới như game gốc; bay bằng cánh.
8. Nhiều người chơi: bạn bè và chat riêng đã có ([Bạn bè](docs/rules/friends.md)); chặn chat, báo cáo, xem thông tin người khác đã có ([Người chơi khác](docs/rules/social.md)); sứ quân phần lõi đã có (06/12, [Sứ quân](docs/rules/clan.md); các số [project đặt] chờ duyệt; còn Doanh Trại, Hậu cần, Tiễu phỉ, Phỉ tướng, 12 châu); còn lọc từ cấm; báo người cùng khu khi quái bị đánh, chết, hồi sinh. Chia khu đã có ([Khu](docs/rules/zones.md)).
9. Vật phẩm, đồ rơi (đủ 320 món còn dùng của game, bảng rơi, đập trứng, chỉ số riêng từng món, giá cửa hàng và phí nâng cấp open beta từ 30/11: [Danh mục](docs/rules/item-catalog.md), [Đồ rơi](docs/rules/drops.md), [Đập trứng](docs/rules/open.md), [Chỉ số riêng](docs/rules/items.md#chỉ-số-riêng-từng-món)): đo cường hoá +9…+16 và bậc 1, 21, 101 để thay các ô đoán; quà cũng có mã bốc; hệ thống cho các món chưa dùng được: bảng quà Trứng Phượng Hoàng, Thần Long và các rương, Túi vải, Tẩy điểm, Linh Châu, cánh, thú cưng, danh hiệu, Bùa Tự Động, Ẩn Binh Phù; VIP +3% Xu nhặt được; 
10. Trận đấu: Bạch Hổ thật (Hang Bạch Hổ M24, Luyện Ngục M15, chỉ số trận của boss cấp 155; boss nhiều người đã có, [Boss nhiều người](docs/rules/boss.md)); P.Thủ tăng, giảm do kỹ năng tác dụng đúng mức game gốc (hiện mạnh hơn khoảng gấp đôi, [Kỹ năng](docs/rules/battle.md)). Client Unity cần chạy lại BattleCast (phá ô, kiếm lửa) như `client::replay_cast` và hiện các hiệu ứng trong khối chỉ số.
11. Hòm thư, gửi thư giữa người chơi, Chợ trời (đã có, [Hòm thư](docs/rules/mail.md), [Chợ trời](docs/rules/market.md)), mã quà tặng (đã có, [Mã quà tặng](docs/rules/giftcode.md)), thư quà đạt cấp (đã có, [Hòm thư](docs/rules/mail.md#thư-quà-đạt-cấp)): đo trên game gốc các lời từ chối khi gửi thư; tìm món, xếp theo giá ở Chợ trời; đo trên game gốc chữ thư món hết hạn, giá thấp nhất, số món đang bán tối đa.
12. Bảng xếp hạng (đã có, [Bảng xếp hạng](docs/rules/ranking.md)): tab Sứ quân đã có (06/12, [Sứ quân](docs/rules/clan.md#bảng-xếp-hạng)), tab 12 châu khi có châu; tab Danh vọng đã có (09/12, mã 11, [project đặt]); danh hiệu, quà theo hạng; đo trên game gốc "Xếp hạng Danh vọng" hiện ở đâu, mốc "Đạt lúc" của tab Cường hoá, thứ tự khi cùng mốc, người tổng cấp 0 có trong tab Cường hoá không, bảng làm mới bao lâu.
13. Phúc lợi (đã có: điểm danh tháng, quà thăng cấp, quà online, chấm đỏ, [Phúc lợi](docs/rules/welfare.md)): tab Tri ân của game gốc thành hai tab [Mốc nạp](docs/rules/topup.md) và [Mốc tiêu](docs/rules/spend.md); còn Mua chung, Nạp đầu; lật hình dùng Vé may mắn đã có ([Lật hình may mắn](docs/rules/lucky.md)) (bảng quà, Lật x10, câu báo và giới hạn ngày do project chốt 03/12/2026); đo trên game gốc câu báo khi túi đầy, gói nhận mốc tháng, trọng số bốc quà ngày, chấm đỏ cho quà thăng cấp.
