# syntax=docker/dockerfile:1.7
# Image ahlt-server: game-server (cổng game TCP 7777 + API quản trị 7780). Trang quản trị là image riêng ahlt-admin
# (admin/Dockerfile). Build ở gốc repo:  docker build -t ahlt-server .
# Thường dùng qua docker-compose.yml cạnh file này (game-server/README.md, mục "Docker").

FROM rust:1.90-slim-bookworm AS server
WORKDIR /src/game-server
COPY game-server/ ./
RUN --mount=type=cache,target=/usr/local/cargo/registry \
    --mount=type=cache,target=/usr/local/cargo/git \
    --mount=type=cache,target=/src/game-server/target \
    cargo build --release --locked -p game-bin \
    && cp target/release/game-server /usr/local/bin/game-server

FROM debian:bookworm-slim
RUN useradd --system --uid 10001 --home-dir /app --shell /usr/sbin/nologin game
WORKDIR /app
COPY --from=server /usr/local/bin/game-server /usr/local/bin/game-server
COPY game-server/data ./data
# Trong container nghe 0.0.0.0 (GAME_BIND_ANY=1); compose chỉ mở cổng ra 127.0.0.1 của máy vì chưa có TLS.
# Cổng API quản trị chỉ mở khi đặt GAME_ADMIN_ADDR (compose đặt sẵn); database chưa có tài khoản quản trị thì cần
# GAME_ADMIN_USER + GAME_ADMIN_PASSWORD để tạo tài khoản đầu tiên.
ENV GAME_SERVER_ADDR=0.0.0.0:7777 \
    GAME_DATA=/app/data/world.toml \
    GAME_MAPS=/app/data/maps \
    GAME_BIND_ANY=1
USER game
EXPOSE 7777 7780
# Server dừng gọn khi nhận Ctrl+C (SIGINT).
STOPSIGNAL SIGINT
CMD ["game-server"]
