export const env = {
  /** Cùng gốc với trang (game-server phát cả hai); khi phát triển Vite chuyển tiếp sang GAME_ADMIN_ADDR. */
  apiUrl: '/api/v1/admin',
  apiTimeout: Number(import.meta.env.VITE_API_TIMEOUT ?? 15000),
  /** `npm run sample`: dữ liệu giả trong api/sample.ts, không gọi server. */
  sample: import.meta.env.MODE === 'sample',
} as const
