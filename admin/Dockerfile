# syntax=docker/dockerfile:1.7
# Image ahlt-admin: trang quản trị. Build trong admin/, hai target (game-server/README.md, mục "Docker"):
#   docker build --target development -t ahlt-admin:dev admin   vite dev server (cổng 5180), sửa src/ là trang tự tải lại
#                                                               khi compose gắn admin/src vào container
#   docker build --target production  -t ahlt-admin admin       bản build phát bằng nginx (mặc định, CI đẩy bản này)
# Cả hai chuyển /api và /swagger sang API quản trị của game-server (ADMIN_API_UPSTREAM, mặc định
# http://game-server:7780 trong docker compose), nên trình duyệt chỉ thấy một địa chỉ, không cần CORS.

# Icon vật phẩm và bảng món gốc (data/icons/i*.webp, data/items.json ở gốc repo; vite.config.ts `gameData`). Ngữ cảnh build
# là admin/, nên lấy bằng ngữ cảnh có tên: `docker build --build-context data=data …`, compose `additional_contexts`,
# CI `build-contexts`; ngữ cảnh đó thay stage `data` dưới đây. Không đưa thì stage này rỗng: trang vẫn build, ô chọn món
# hiện ô trống thay icon.
FROM node:22-bookworm-slim AS data
RUN mkdir /icons && echo '{"items":[]}' > /items.json

FROM node:22-bookworm-slim AS deps
COPY --from=data /icons /data/icons
COPY --from=data /items.json /data/items.json
ENV ADMIN_GAME_DATA=/data
WORKDIR /app
RUN chown node:node /app
USER node
COPY --chown=node:node package.json package-lock.json ./
RUN --mount=type=cache,target=/home/node/.npm,uid=1000,gid=1000 npm ci --no-audit --no-fund

FROM deps AS development
COPY --chown=node:node . .
ENV ADMIN_API_UPSTREAM=http://game-server:7780
EXPOSE 5180
CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0", "--port", "5180", "--strictPort"]

FROM deps AS build
COPY --chown=node:node . .
RUN npm run build

# Target cuối là mặc định. nginx không chạy bằng root, nghe 8080.
FROM nginxinc/nginx-unprivileged:1.27-alpine AS production
COPY docker/default.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html
# ADMIN_DNS_RESOLVER: DNS nội bộ của Docker (mạng do compose tạo); chạy ngoài Docker thì đặt DNS của máy đó.
ENV ADMIN_API_UPSTREAM=http://game-server:7780 \
    ADMIN_DNS_RESOLVER=127.0.0.11
EXPOSE 8080
