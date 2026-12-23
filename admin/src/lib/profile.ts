// Đổi tên, Ngoại hình (khoá `profile`, `[profile]` của world.toml): các hàm thuần của tab Đổi tên & ngoại hình (trang Cửa hàng & Đổi Kim) và
// của dữ liệu mẫu. Giới hạn chép theo server (`core::profile::config`).
import type { Currency } from '@/types'
import type { ProfileRules } from '@/types/rules'

/** Giá cao nhất của mỗi việc (`profile::PRICE_MAX`). */
export const PROFILE_PRICE_MAX = 1_000_000_000

export const PROFILE_DEFAULT: ProfileRules = {
  rename_enabled: false,
  rename_currency: 2,
  rename_price: 100,
  look_enabled: false,
  look_currency: 2,
  look_price: 50,
}

/** Loại tiền trả, như `wallet::Currency`. */
export const PROFILE_CURRENCIES: { value: Currency; label: string }[] = [
  { value: 0, label: 'Xu' },
  { value: 1, label: 'Xu khóa' },
  { value: 2, label: 'Kim' },
]

export const currencyName = (c: number): string => PROFILE_CURRENCIES.find((x) => x.value === c)?.label ?? `tiền ${c}`

/** Giá cho người đọc: "miễn phí", "100 Kim", "2.000.000 Xu". */
export function priceText(price: number, currency: number): string {
  return price === 0 ? 'miễn phí' : `${price.toLocaleString('vi-VN')} ${currencyName(currency)}`
}

/** Lỗi của một ô giá, hay `undefined` khi đúng. */
export function priceError(v: number): string | undefined {
  return Number.isInteger(v) && v >= 0 && v <= PROFILE_PRICE_MAX ? undefined : `Số nguyên 0–${PROFILE_PRICE_MAX.toLocaleString('vi-VN')}`
}

/** Danh sách lỗi như `problems` của server (dữ liệu mẫu). */
export function profileProblems(r: ProfileRules): string[] {
  const out: string[] = []
  for (const k of ['rename_price', 'look_price'] as const) {
    if (priceError(r[k])) out.push(`profile: ${k} tối đa ${PROFILE_PRICE_MAX}`)
  }
  for (const k of ['rename_currency', 'look_currency'] as const) {
    if (!PROFILE_CURRENCIES.some((c) => c.value === r[k])) out.push(`profile: ${k} phải là 0 (Xu), 1 (Xu khóa) hay 2 (Kim)`)
  }
  return out
}

/** Tên lựa chọn như `characters::options()` của server (màn tạo nhân vật); khuôn mặt, kiểu tóc đánh số "Kiểu N". */
const SKINS = ['Vàng', 'Trắng', 'Đen', 'Tái', 'Đỏ']
const HAIR_COLOURS = [
  'Đen', 'Bạc', 'Xám', 'Đỏ', 'Cam', 'Vàng', 'Hồng', 'Nâu', 'Xanh dương', 'Xanh da trời', 'Xanh xám', 'Xanh ngọc lam', 'Xanh lá',
  'Xanh neon', 'Tím',
]
/** Bốn hàng đổi được ở Ngoại hình: chỉ số trong khối lựa chọn, tên hàng, tên một lựa chọn. */
const LOOK_ROWS: [number, string, (v: number) => string][] = [
  [1, 'Khuôn mặt', (v) => `Kiểu ${v + 1}`],
  [2, 'Kiểu tóc', (v) => `Kiểu ${v + 1}`],
  [3, 'Màu da', (v) => SKINS[v] ?? `#${v}`],
  [4, 'Màu tóc', (v) => HAIR_COLOURS[v] ?? `#${v}`],
]

/** Dòng Nhật ký `look`: các hàng đã đổi, "Màu tóc Đen → Đỏ". */
export function lookChanges(from: number[], to: number[]): string[] {
  return LOOK_ROWS.filter(([i]) => from[i] !== to[i]).map(([i, row, name]) => `${row} ${name(from[i])} → ${name(to[i])}`)
}
