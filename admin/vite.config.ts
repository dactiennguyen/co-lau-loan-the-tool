import { fileURLToPath, URL } from 'node:url'
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// Khi phát triển, /api/v1/admin và /swagger chuyển sang cổng admin của game-server (GAME_ADMIN_ADDR); khi chạy thật game-server phát
// luôn bản build này nên cùng gốc, không cần CORS. `npm run sample` (mode sample) dùng dữ liệu mẫu, không cần server.
export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) },
  },
  server: {
    port: 5180,
    proxy: { '/api/v1/admin': 'http://127.0.0.1:7780', '/swagger': 'http://127.0.0.1:7780' },
  },
  build: {
    outDir: 'dist',
    sourcemap: false,
    chunkSizeWarningLimit: 1500,
  },
})
