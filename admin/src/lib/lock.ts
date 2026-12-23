import type { RewardItem } from '@/types'

/** Tỉ lệ khoá món nhận được (core `items::LOCK_SCALE`, `locked_count`): dòng Cửa hàng, quà Mở hộp, quà Lật hình may mắn. */

/** Thang của `lock_rate`: phần vạn (10 000 luôn khoá, 0 không khoá, ở giữa bốc riêng từng món). */
export const LOCK_SCALE = 10_000

/** Bốn kiểu khoá của ô "Khóa": mặc định (không đặt `lock_rate`), luôn, không, ngẫu nhiên (tỉ lệ lưng chừng). */
export type LockMode = 'auto' | 'locked' | 'free' | 'random'

type HasLock = { lock_rate?: number }

export function lockMode(r: HasLock): LockMode {
  if (r.lock_rate == null) return 'auto'
  if (r.lock_rate >= LOCK_SCALE) return 'locked'
  if (r.lock_rate <= 0) return 'free'
  return 'random'
}

/** Đổi kiểu khoá; Ngẫu nhiên bắt đầu ở 50% (hay giữ tỉ lệ đang có). */
export function setLockMode(r: HasLock, mode: LockMode) {
  if (mode === 'auto') delete r.lock_rate
  else if (mode === 'locked') r.lock_rate = LOCK_SCALE
  else if (mode === 'free') r.lock_rate = 0
  else if (lockMode(r) !== 'random') r.lock_rate = LOCK_SCALE / 2
}

/** Đặt tỉ lệ khoá (phần vạn, làm tròn, trong 0..10 000). */
export function setLockRate(r: HasLock, rate: number) {
  r.lock_rate = Math.max(0, Math.min(LOCK_SCALE, Math.round(rate)))
}

/** Tỉ lệ thật: `lock_rate` (cắt ở 10 000), không đặt thì `fallback`. */
export const lockOf = (r: HasLock, fallback: number) => (r.lock_rate != null ? Math.min(r.lock_rate, LOCK_SCALE) : fallback)

const pctOf = (rate: number) => `${(rate / 100).toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`

/** Câu ngắn của một tỉ lệ: "Khóa", "Không khóa", "Khóa 30%". */
export function lockText(rate: number): string {
  if (rate >= LOCK_SCALE) return 'Khóa'
  if (rate <= 0) return 'Không khóa'
  return `Khóa ${pctOf(rate)}`
}

/** Lỗi `lock_rate` (cùng câu với server). */
export const lockProblem = (r: HasLock) =>
  r.lock_rate != null && (!Number.isInteger(r.lock_rate) || r.lock_rate < 0 || r.lock_rate > LOCK_SCALE) ? `lock_rate 0–${LOCK_SCALE}` : null

/**
 * Quà Lật hình may mắn (`lucky::LuckyPrize`): `locked` (mặc định khoá) cộng `lock_rate` (có thì thay `locked`). Ô Khóa chỉ có
 * ba kiểu; Luôn khóa / Không khóa ghi vào `locked` và bỏ `lock_rate`, để bảng cũ giữ nguyên dạng.
 */
type LuckyLock = HasLock & { locked: boolean }

/** Tỉ lệ thật của quà Lật hình (như `LuckyPrize::lock`). */
export const luckyLock = (p: LuckyLock) => lockOf(p, p.locked ? LOCK_SCALE : 0)

export function luckyLockMode(p: LuckyLock): LockMode {
  const rate = luckyLock(p)
  return rate >= LOCK_SCALE ? 'locked' : rate <= 0 ? 'free' : 'random'
}

export function setLuckyLockMode(p: LuckyLock, mode: LockMode) {
  if (mode === 'random') {
    if (luckyLockMode(p) !== 'random') p.lock_rate = LOCK_SCALE / 2
    return
  }
  p.locked = mode !== 'free'
  delete p.lock_rate
}

/** Món của quà cấu hình `[mã, số lượng, khoá?]` (core `items::RewardItem`) khoá giao dịch không: thiếu cờ là khoá. */
export const rewardLocked = (r: RewardItem) => r[2] !== false

/**
 * Dòng với khoá `locked` (và mã, số lượng mới nếu đưa): khoá thì về dạng ngắn `[mã, số lượng]` (như server ghi), không khoá
 * thì `[mã, số lượng, false]`.
 */
export const withLock = <T extends RewardItem>(row: T, locked: boolean, item = row[0], qty = row[1]): T =>
  (locked ? [item, qty] : [item, qty, false]) as T
