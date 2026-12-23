import path from "node:path";
import type { NextConfig } from "next";

/**
 * Form đăng ký gọi `/api/v1/account/register` (đường tương đối). Trên máy chủ Caddy đưa `/api/*` thẳng vào API công khai
 * của game-server (deploy/Caddyfile), Next không đụng tới. Khi `next dev` (mặc định tới http://127.0.0.1:7781, tức
 * `GAME_PUBLIC_ADDR` của game-server chạy trên máy) hay khi đặt PUBLIC_API_UPSTREAM (next dev: lúc chạy; next build:
 * lúc build, nhúng vào bản build) thì Next chuyển `/api/*` tới đó.
 */
const apiUpstream =
  process.env.PUBLIC_API_UPSTREAM || (process.env.NODE_ENV === "development" ? "http://127.0.0.1:7781" : "");

const nextConfig: NextConfig = {
  // Image Docker (web/Dockerfile) đặt NEXT_STANDALONE=1: build ra .next/standalone chạy bằng `node server.js`, không cần
  // cả node_modules. Chạy tay `npm run build && npm start` thì giữ như cũ.
  output: process.env.NEXT_STANDALONE === "1" ? "standalone" : undefined,
  cacheComponents: true,
  async rewrites() {
    if (!apiUpstream) return [];
    return [{ source: "/api/:path*", destination: `${apiUpstream.replace(/\/+$/, "")}/api/:path*` }];
  },
  partialPrefetching: true,
  turbopack: {
    // Repo có package-lock.json ở thư mục cha: chỉ định gốc là web/ để Turbopack không quét cả repo.
    root: path.join(__dirname),
    rules: {
      "*.css": {
        loaders: ["@tailwindcss/turbopack"],
        as: "*.css",
      },
    },
  },
};

export default nextConfig;
