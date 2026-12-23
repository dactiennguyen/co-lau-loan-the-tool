// Khoảng thời gian và nhãn của tab Thu nhập (trang người chơi, GET /players/{id}/earnings), giờ Việt Nam (UTC+7):
// docs/rules/admin.md#thu-nhập-người-chơi.

const H = 3_600_000
const DAY = 24 * H
const VN = 7 * H

export type QuickRange = 'today' | 'yesterday' | 'd7' | 'd30'

export const QUICK_RANGES: { value: QuickRange; label: string }[] = [
  { value: 'today', label: 'Hôm nay' },
  { value: 'yesterday', label: 'Hôm qua' },
  { value: 'd7', label: '7 ngày' },
  { value: 'd30', label: '30 ngày' },
]

/** Nửa đêm giờ Việt Nam của ngày chứa `ms`. */
export function vnMidnight(ms: number): number {
  return Math.floor((ms + VN) / DAY) * DAY - VN
}

/** `[from, to)` của khoảng nhanh: hôm nay, hôm qua, N ngày kết thúc hết hôm nay. */
export function quickRange(key: QuickRange, now: number): { from: number; to: number } {
  const today = vnMidnight(now)
  switch (key) {
    case 'today':
      return { from: today, to: today + DAY }
    case 'yesterday':
      return { from: today - DAY, to: today }
    case 'd7':
      return { from: today - 6 * DAY, to: today + DAY }
    case 'd30':
      return { from: today - 29 * DAY, to: today + DAY }
  }
}

/** Server chia theo giờ khi khoảng ≤ 2 ngày, không thì theo ngày. */
export function isHourly(from: number, to: number): boolean {
  return to - from <= 2 * DAY
}

/** Lý do khoảng tự chọn không gửi được (như server từ chối), hay `null`. */
export function rangeProblem(from: number, to: number, now: number, keepDays: number): string | null {
  if (from >= to) return 'Lúc bắt đầu phải trước lúc kết thúc'
  if (to - from > keepDays * DAY) return `Khoảng dài nhất ${keepDays} ngày`
  if (from < now - keepDays * DAY) return `Lịch sử chỉ giữ ${keepDays} ngày gần nhất`
  return null
}

/** Nhãn ô của server (`YYYY-MM-DD` hay `YYYY-MM-DD HH:00`) thành `DD/MM/YYYY` hay `HH:00 DD/MM`. */
export function bucketLabel(label: string): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})(?: (\d{2}):00)?$/.exec(label)
  if (!m) return label
  return m[4] != null ? `${m[4]}:00 ${m[3]}/${m[2]}` : `${m[3]}/${m[2]}/${m[1]}`
}
