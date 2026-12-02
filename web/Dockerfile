# syntax=docker/dockerfile:1.7
# Image ahlt-web: trang giới thiệu (Next.js). Build trong web/, hai target (web/README.md, mục "Docker và deploy"):
#   docker build --target development -t ahlt-web:dev web   next dev (cổng 3000), sửa src/ là trang tự tải lại khi
#                                                           compose chép web/src vào container (up --watch)
#   docker build --target production  -t ahlt-web web       bản build chạy bằng server.js của output standalone (mặc
#                                                           định, CI đẩy bản này cho cả tag latest lẫn dev)
# NEXT_PUBLIC_* được nhúng lúc build: truyền bằng --build-arg (CI lấy từ biến của repo), đổi link phải build lại.

FROM node:22-bookworm-slim AS deps
WORKDIR /app
RUN chown node:node /app
USER node
COPY --chown=node:node package.json package-lock.json ./
RUN --mount=type=cache,target=/home/node/.npm,uid=1000,gid=1000 npm ci --no-audit --no-fund

FROM deps AS development
COPY --chown=node:node . .
ENV NEXT_TELEMETRY_DISABLED=1
EXPOSE 3000
CMD ["npm", "run", "dev", "--", "--hostname", "0.0.0.0", "--port", "3000"]

FROM deps AS build
COPY --chown=node:node . .
ARG NEXT_PUBLIC_SITE_URL=""
ARG NEXT_PUBLIC_IOS_URL=""
ARG NEXT_PUBLIC_ANDROID_URL=""
ARG NEXT_PUBLIC_DOWNLOAD_URL=""
ARG NEXT_PUBLIC_PC_URL=""
ARG NEXT_PUBLIC_MAC_URL=""
ARG NEXT_PUBLIC_FACEBOOK_URL=""
ARG NEXT_PUBLIC_GROUP_URL=""
ARG NEXT_PUBLIC_ZALO_URL=""
# next.config.ts bật output standalone khi NEXT_STANDALONE=1 (chạy tay `npm run build && npm start` thì không cần).
ENV NEXT_TELEMETRY_DISABLED=1 \
    NEXT_STANDALONE=1 \
    NEXT_PUBLIC_SITE_URL=$NEXT_PUBLIC_SITE_URL \
    NEXT_PUBLIC_IOS_URL=$NEXT_PUBLIC_IOS_URL \
    NEXT_PUBLIC_ANDROID_URL=$NEXT_PUBLIC_ANDROID_URL \
    NEXT_PUBLIC_DOWNLOAD_URL=$NEXT_PUBLIC_DOWNLOAD_URL \
    NEXT_PUBLIC_PC_URL=$NEXT_PUBLIC_PC_URL \
    NEXT_PUBLIC_MAC_URL=$NEXT_PUBLIC_MAC_URL \
    NEXT_PUBLIC_FACEBOOK_URL=$NEXT_PUBLIC_FACEBOOK_URL \
    NEXT_PUBLIC_GROUP_URL=$NEXT_PUBLIC_GROUP_URL \
    NEXT_PUBLIC_ZALO_URL=$NEXT_PUBLIC_ZALO_URL
RUN npm run build
# server.js của standalone không tự phát public/ và .next/static: chép vào cạnh nó.
RUN cp -r public .next/standalone/ && cp -r .next/static .next/standalone/.next/

# Target cuối là mặc định. Chỉ chép thư mục standalone (đã gồm node_modules cần thiết), chạy bằng user node.
FROM node:22-bookworm-slim AS production
WORKDIR /app
ENV NODE_ENV=production \
    NEXT_TELEMETRY_DISABLED=1 \
    HOSTNAME=0.0.0.0 \
    PORT=3000
COPY --from=build --chown=node:node /app/.next/standalone ./
USER node
EXPOSE 3000
STOPSIGNAL SIGTERM
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=6 \
  CMD ["node", "-e", "fetch('http://127.0.0.1:3000/').then(r=>process.exit(r.ok?0:1),()=>process.exit(1))"]
CMD ["node", "server.js"]
