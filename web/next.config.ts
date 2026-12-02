import path from "node:path";
import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  // Image Docker (web/Dockerfile) đặt NEXT_STANDALONE=1: build ra .next/standalone chạy bằng `node server.js`, không cần
  // cả node_modules. Chạy tay `npm run build && npm start` thì giữ như cũ.
  output: process.env.NEXT_STANDALONE === "1" ? "standalone" : undefined,
  cacheComponents: true,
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
