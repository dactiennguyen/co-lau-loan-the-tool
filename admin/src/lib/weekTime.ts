// Ngày trong tuần và giờ trong ngày của các khoá có lịch (`clan_siege`, `clan_war`): giờ Việt Nam, như server.

/** 0 = thứ Hai … 6 = Chủ nhật (như server). */
export const DAYS = ['Thứ Hai', 'Thứ Ba', 'Thứ Tư', 'Thứ Năm', 'Thứ Sáu', 'Thứ Bảy', 'Chủ nhật']

export const DAY_MINUTES = 24 * 60

/** Phút trong ngày → "HH:MM". */
export const hhmm = (m: number) => `${String(Math.floor(m / 60)).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`

/** "19:00" → 1140; sai dạng → null. Cho cả 24:00 (hết ngày). */
export const parseHhmm = (s: string) => {
  const r = /^(\d{1,2}):([0-5]\d)$/.exec(s.trim())
  if (!r) return null
  const m = Number(r[1]) * 60 + Number(r[2])
  return m <= DAY_MINUTES ? m : null
}

/** Hai khoảng `[a1, a2)` và `[b1, b2)` (phút trong ngày) cùng ngày có chồng nhau không. */
export const overlaps = (dayA: number, a1: number, a2: number, dayB: number, b1: number, b2: number) => dayA === dayB && a1 < b2 && b1 < a2
