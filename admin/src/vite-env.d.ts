/// <reference types="vite/client" />

/** Mã món → mã icon, tên món → mã icon (vite.config.ts `gameData`, từ data/items.json gốc repo). */
declare module 'virtual:item-icons' {
  export const byId: Record<number, number>
  export const byName: Record<string, number>
}

/** Trang bị của bảng món gốc cho dữ liệu mẫu: `[mã, tên, ô mặc, cấp, giới tính 0/1 hay null]`. */
declare module 'virtual:game-items' {
  export const gear: [number, string, string, number, number | null][]
}
