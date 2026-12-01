# syntax=docker/dockerfile:1.7
# Image game-server + trang quản trị (admin/ đã build, server tự phát ở cổng quản trị), build ở gốc repo vì cần cả
# game-server/ và admin/:  docker build -t cllt-game-server .
# Thường dùng qua docker-compose.yml cạnh file này (game-server/README.md, mục "Docker").

FROM node:22-bookworm-slim AS admin
WORKDIR /src/admin
COPY admin/package.json admin/package-lock.json ./
RUN --mount=type=cache,target=/root/.npm npm ci --no-audit --no-fund
COPY admin/ ./
RUN npm run build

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
COPY --from=admin /src/admin/dist ./admin
# Trong container nghe 0.0.0.0 (GAME_BIND_ANY=1); compose chỉ mở cổng ra 127.0.0.1 của máy vì chưa có TLS.
# Cổng quản trị chỉ mở khi đặt GAME_ADMIN_ADDR (compose đặt sẵn); database chưa có tài khoản quản trị thì cần
# GAME_ADMIN_USER + GAME_ADMIN_PASSWORD để tạo tài khoản đầu tiên.
ENV GAME_SERVER_ADDR=0.0.0.0:7777 \
    GAME_DATA=/app/data/world.toml \
    GAME_MAPS=/app/data/maps \
    GAME_ADMIN_UI=/app/admin \
    GAME_BIND_ANY=1
USER game
EXPOSE 7777 7780
# Server dừng gọn khi nhận Ctrl+C (SIGINT).
STOPSIGNAL SIGINT
CMD ["game-server"]
