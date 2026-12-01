import { fileURLToPath, URL } from 'node:url'
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Khi phát triển, /api/v1/admin và /swagger chuyển sang cổng admin của game-server (GAME_ADMIN_ADDR; trong Docker là
// ADMIN_API_UPSTREAM, ví dụ http://game-server:7780); khi chạy thật nginx của image ahlt-admin (hay game-server với
// GAME_ADMIN_UI) phát bản build này cùng gốc với API, không cần CORS. `npm run sample` (mode sample) dùng dữ liệu mẫu,
// không cần server.
const api = process.env.ADMIN_API_UPSTREAM || 'http://127.0.0.1:7780'

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    port: 5180,
    proxy: { '/api/v1/admin': api, '/swagger': api },
  },
  build: {
    outDir: 'dist',
    sourcemap: false,
    chunkSizeWarningLimit: 1500,
  },
})
