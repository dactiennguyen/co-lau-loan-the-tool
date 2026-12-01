# syntax=docker/dockerfile:1.7
# Image ahlt-admin: trang quản trị (bản build của admin/) phát bằng nginx, chuyển /api và /swagger sang cổng API quản
# trị của game-server (ADMIN_API_UPSTREAM, mặc định http://game-server:7780 trong docker compose), nên trình duyệt chỉ
# thấy một địa chỉ, không cần CORS. Build trong admin/:  docker build -t ahlt-admin admin

FROM node:22-bookworm-slim AS build
WORKDIR /src
COPY package.json package-lock.json ./
RUN --mount=type=cache,target=/root/.npm npm ci --no-audit --no-fund
COPY . .
RUN npm run build

# nginx không chạy bằng root, nghe 8080.
FROM nginxinc/nginx-unprivileged:1.27-alpine
COPY docker/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /src/dist /usr/share/nginx/html
# ADMIN_DNS_RESOLVER: DNS nội bộ của Docker (mạng do compose tạo); chạy ngoài Docker thì đặt DNS của máy đó.
ENV ADMIN_API_UPSTREAM=http://game-server:7780 \
    ADMIN_DNS_RESOLVER=127.0.0.11
EXPOSE 8080
