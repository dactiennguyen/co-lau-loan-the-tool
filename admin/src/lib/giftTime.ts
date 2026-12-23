// Lúc bắt đầu, kết thúc của mã quà tặng (`from`, `until`): chuỗi giờ Việt Nam `yyyy-MM-dd HH:mm`, hay `yyyy-MM-dd` (mã cũ).
// Luật như server (core::giftcode): dùng được khi `bắt đầu ≤ bây giờ < kết thúc`; `until` chỉ có ngày là dùng được hết ngày
// đó; không có `until` là vĩnh viễn.

const DAY_MS = 86_400_000

export interface GiftTimes {
  from?: string | null
  until?: string | null
}

export type GiftTimeState = 'upcoming' | 'running' | 'ended'

/** Chuỗi chỉ có ngày (không có giờ). */
export const dayOnly = (s: string) => /^\d{4}-\d{2}-\d{2}$/.test(s)

/** Giờ Việt Nam (UTC+7, không đổi giờ mùa hè) thành ms Unix; sai dạng thì `null`. */
function parse(s: string): number | null {
  const m = /^(\d{4}-\d{2}-\d{2})(?: (\d{2}:\d{2}))?$/.exec(s)
  const ms = m ? Date.parse(`${m[1]}T${m[2] ?? '00:00'}:00+07:00`) : NaN
  return Number.isNaN(ms) ? null : ms
}

export const startMs = (t: GiftTimes): number | null => (t.from ? parse(t.from) : null)

export function endMs(t: GiftTimes): number | null {
  if (!t.until) return null
  const ms = parse(t.until)
  return ms != null && dayOnly(t.until) ? ms + DAY_MS : ms
}

export function giftTimeState(t: GiftTimes, now: number): GiftTimeState {
  const [start, end] = [startMs(t), endMs(t)]
  if (end != null && now >= end) return 'ended'
  return start != null && now < start ? 'upcoming' : 'running'
}

/** Kết thúc không sau bắt đầu. */
export function giftTimeBad(t: GiftTimes): boolean {
  const [start, end] = [startMs(t), endMs(t)]
  return start != null && end != null && start >= end
}

const day = (s: string) => s.slice(0, 10).split('-').reverse().join('/')

/** `20:00 14/12/2026`; chỉ có ngày thì `00:00 14/12/2026`. */
export const startText = (s: string) => `${dayOnly(s) ? '00:00' : s.slice(11)} ${day(s)}`

/** `22:30 14/12/2026`; chỉ có ngày thì `hết ngày 14/12/2026`. */
export const endText = (s: string) => (dayOnly(s) ? `hết ngày ${day(s)}` : `${s.slice(11)} ${day(s)}`)
