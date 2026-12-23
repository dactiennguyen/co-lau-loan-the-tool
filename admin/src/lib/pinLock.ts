// Khoá đồ bằng mã 4 số (khoá `pin_lock`, trang người chơi): các hàm thuần. Giới hạn chép theo server (`core::pin_lock::config`).
import type { PlayerPinLock } from '@/types'
import type { PinLockRules } from '@/types/rules'

export const PIN_LOCK_HOURS_MAX = 168

export function pinLockHoursError(r: PinLockRules): string | undefined {
  const h = r.open_hours
  return Number.isInteger(h) && h >= 1 && h <= PIN_LOCK_HOURS_MAX ? undefined : `Số nguyên 1–${PIN_LOCK_HOURS_MAX}`
}

/** Danh sách lỗi như `problems` của server (dữ liệu mẫu). */
export function pinLockProblems(r: PinLockRules): string[] {
  return pinLockHoursError(r) ? [`pin_lock: open_hours cần 1–${PIN_LOCK_HOURS_MAX}`] : []
}

/** Giờ tự khoá của người chơi: "không tự khoá", "tự khoá sau 30 phút", "tự khoá sau 8 giờ". */
export function autoLockText(minutes: number): string {
  if (minutes === 0) return 'không tự khoá'
  return `tự khoá sau ${minutes % 60 ? `${minutes} phút` : `${minutes / 60} giờ`}`
}

/** Lúc `now`: đồ đang mở trên máy đã nhập mã không, đang bị chặn nhập mã vì sai nhiều lần không. Hai việc riêng: nhập sai khi đổi mã thì đồ vẫn mở. */
export function pinLockState(l: PlayerPinLock, now: number): { open: boolean; blocked: boolean } {
  return { open: l.openUntil > now, blocked: l.blockedUntil > now }
}
