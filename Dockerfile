# syntax=docker/dockerfile:1.7
# Image tnsq-server: game-server (cổng game TCP 7777 + API quản trị 7780 + API công khai 7781). Trang quản trị là image
# riêng tnsq-admin (admin/Dockerfile). Build ở gốc repo, hai target (game-server/README.md, mục "Docker"):
#   docker build --target development -t tnsq-server:dev .   bản debug, biên dịch nhanh, có RUST_BACKTRACE
#   docker build --target production  -t tnsq-server .       bản release (mặc định, CI đẩy bản này lên Docker Hub)
# Thường dùng qua docker compose với .env.development / .env.production.

FROM rust:1.90-slim-bookworm AS build-development
WORKDIR /src/game-server
COPY game-server/ ./
RUN --mount=type=cache,target=/usr/local/cargo/registry \
    --mount=type=cache,target=/usr/local/cargo/git \
    --mount=type=cache,target=/src/game-server/target,id=game-server-target-dev \
    cargo build --locked -p game-bin \
    && cp target/debug/game-server /usr/local/bin/game-server

FROM rust:1.90-slim-bookworm AS build-production
WORKDIR /src/game-server
COPY game-server/ ./
RUN --mount=type=cache,target=/usr/local/cargo/registry \
    --mount=type=cache,target=/usr/local/cargo/git \
    --mount=type=cache,target=/src/game-server/target,id=game-server-target-release \
    cargo build --release --locked -p game-bin \
    && cp target/release/game-server /usr/local/bin/game-server

FROM debian:bookworm-slim AS runtime
RUN useradd --system --uid 10001 --home-dir /app --shell /usr/sbin/nologin game
WORKDIR /app
COPY game-server/data ./data
# Trong container nghe 0.0.0.0 (GAME_BIND_ANY=1); compose quyết định cổng mở ra đâu.
# Cổng API quản trị chỉ mở khi đặt GAME_ADMIN_ADDR, API công khai (đăng ký từ web) khi đặt GAME_PUBLIC_ADDR (compose
# đặt sẵn cả hai).
ENV GAME_SERVER_ADDR=0.0.0.0:7777 \
    GAME_DATA=/app/data/world.toml \
    GAME_MAPS=/app/data/maps \
    GAME_BIND_ANY=1
EXPOSE 7777 7780 7781
# Server dừng có trật tự khi nhận SIGINT (Ctrl+C) hay SIGTERM: mọi người rời game và lưu, lịch sử ghi nốt rồi mới thoát
# (game-server/README.md, mục "Dừng server"; docker-compose.yml đặt stop_grace_period đủ dài).
STOPSIGNAL SIGINT
CMD ["game-server"]

FROM runtime AS development
COPY --from=build-development /usr/local/bin/game-server /usr/local/bin/game-server
ENV RUST_BACKTRACE=1
USER game

# Target cuối là mặc định: `docker build .` ra bản production.
FROM runtime AS production
COPY --from=build-production /usr/local/bin/game-server /usr/local/bin/game-server
USER game
