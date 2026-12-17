import { MARKET_DAYS } from './usePrices'

// Chữ và hàm nhỏ chung của trang Mở hộp và phần sửa một hộp (`BoxEditor`).

export const pct = (v: number) => `${v.toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`
export const money = (v: number) => Math.round(v).toLocaleString('vi-VN')

/** Ghi chú khi kỳ vọng có món tính theo giá Chợ trời (server không dùng giá này). */
export const MARKET_NOTE = `Có món tính theo giá trung vị Chợ trời ${MARKET_DAYS} ngày. Server không dùng giá này (coi món đó chưa có giá, tính 0), nên cảnh báo "kỳ vọng cao hơn phí" của server lúc lưu có thể khác số ở đây.`

/** Thiếu quyền đọc giá (Cửa hàng, Đổi Ken): Ken và giá cửa hàng NPC tính 0, nên kỳ vọng chỉ là ước, không kết luận lời/thu. */
export const withMissing = <T extends { rough: boolean }>(ev: T, missing: boolean): T => (missing ? { ...ev, rough: true } : ev)

/**
 * Ô "Sửa từng món" đang mở có khoá "hộp-quà-bảng". Bỏ phần tử thứ `index` ở tầng ngay sau `prefix` (bỏ hộp: [], bỏ quà:
 * [hộp], bỏ bảng: [hộp, quà]) thì bỏ khoá của nó và lùi khoá các phần tử sau, để ô đang mở không nhảy sang dòng khác.
 */
export function dropKey(open: Set<string>, prefix: number[], index: number): Set<string> {
  const next = new Set<string>()
  for (const k of open) {
    const parts = k.split('-').map(Number)
    if (prefix.some((v, d) => parts[d] !== v)) next.add(k)
    else if (parts[prefix.length] !== index) {
      if (parts[prefix.length] > index) parts[prefix.length]--
      next.add(parts.join('-'))
    }
  }
  return next
}
