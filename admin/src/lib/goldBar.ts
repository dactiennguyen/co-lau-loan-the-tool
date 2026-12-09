// Thanh vàng (khoá `gold_bar`, GET /gold-bar/history): các hàm thuần của trang Thanh vàng và của dữ liệu mẫu. Giới hạn chép
// theo server; server mới là chốt chặn thật (Kiểm tra, Áp dụng đều kiểm lại).
import type { GoldBarReward, GoldBarRules } from '@/types/rules'

/** Giới hạn kiểm của server cho khoá `gold_bar`. */
export const GOLD_BAR_LIMITS = {
  pointsMax: 1_000,
  capMin: 100,
  capMax: 1_000_000_000,
  amountMin: 1,
  amountMax: 1_000_000_000,
} as const

export type GoldBarPeriod = GoldBarRules['period']

/** Kỳ tính "lần đầu": tên, chữ trong câu ("trong tuần"), lúc bắt đầu (giờ Việt Nam). */
export const GOLD_BAR_PERIODS: Record<GoldBarPeriod, { label: string; word: string; starts: string }> = {
  week: { label: 'Tuần', word: 'tuần', starts: '00:00 thứ Hai' },
  month: { label: 'Tháng', word: 'tháng', starts: '00:00 ngày 1' },
}

/** Loại lần đổi (`tier` của GET /gold-bar/history): chữ và màu thẻ. */
export const GOLD_BAR_TIERS = {
  first: { label: 'Lần đầu', color: 'gold' },
  next: { label: 'Lần sau', color: 'default' },
} as const satisfies Record<string, { label: string; color: string }>

/** Thẻ của một loại lần đổi; giá trị lạ (server mới hơn) thì hiện nguyên chữ. */
export function tierTag(tier: string): { label: string; color: string } {
  return tier === 'first' || tier === 'next' ? GOLD_BAR_TIERS[tier] : { label: tier, color: 'default' }
}

/** Loại tiền 0 Xu, 1 Xu khóa, 2 Lượng thành khoá tiền của giao diện (`MONEY` ở GameCells); mã lạ thì `undefined`. */
export function moneyKind(currency: number): 'xu' | 'xuKhoa' | 'luong' | undefined {
  return (['xu', 'xuKhoa', 'luong'] as const)[currency]
}

export type GoldBarField = 'points_per_gold' | 'cap' | 'period' | 'first' | 'next'

const between = (v: unknown, lo: number, hi: number) => typeof v === 'number' && Number.isInteger(v) && v >= lo && v <= hi
const dots = (v: number) => v.toLocaleString('vi-VN')

function rewardError(r: GoldBarReward | undefined): string | undefined {
  const L = GOLD_BAR_LIMITS
  if (!r || ![0, 1, 2].includes(r.currency)) return 'Loại tiền phải là Xu, Xu khóa hay Lượng'
  if (!between(r.amount, L.amountMin, L.amountMax)) return `Số nguyên ${dots(L.amountMin)}–${dots(L.amountMax)}`
  return undefined
}

/** Lỗi từng ô của bản nháp (cùng giới hạn với server); ô đúng thì không có khoá. */
export function goldBarErrors(r: GoldBarRules): Partial<Record<GoldBarField, string>> {
  const L = GOLD_BAR_LIMITS
  const out: Partial<Record<GoldBarField, string>> = {}
  if (!between(r.points_per_gold, 0, L.pointsMax)) out.points_per_gold = `Số nguyên 0–${dots(L.pointsMax)}`
  if (!between(r.cap, L.capMin, L.capMax)) out.cap = `Số nguyên ${dots(L.capMin)}–${dots(L.capMax)}`
  if (r.period !== 'week' && r.period !== 'month') out.period = 'Kỳ phải là tuần hay tháng'
  const first = rewardError(r.first)
  if (first) out.first = first
  const next = rewardError(r.next)
  if (next) out.next = next
  return out
}

/** Danh sách lỗi dạng `gold_bar: ô: lỗi` (dữ liệu mẫu trả như `problems` của server). */
export function goldBarProblems(r: GoldBarRules): string[] {
  return Object.entries(goldBarErrors(r)).map(([field, text]) => `gold_bar: ${field}: ${text}`)
}

/** Số thỏi vàng để thanh trống lên đầy (làm tròn lên); thỏi vàng không cộng điểm thì `null` (không bao giờ đầy). */
export function goldToFill(r: Pick<GoldBarRules, 'points_per_gold' | 'cap'>): number | null {
  return r.points_per_gold > 0 ? Math.ceil(r.cap / r.points_per_gold) : null
}

/** Thanh đang có `points` điểm thì server đổi mấy lần và còn lại bao nhiêu (đổi tiếp khi còn đủ `cap`). */
export function settle(points: number, cap: number): { times: number; left: number } {
  if (!(cap > 0) || !(points > 0)) return { times: 0, left: Math.max(0, points) }
  const times = Math.floor(points / cap)
  return { times, left: points - times * cap }
}

const VN_OFFSET_MS = 7 * 3_600_000

/**
 * Ngày đầu của kỳ chứa `ms` (`YYYY-MM-DD`, giờ Việt Nam, UTC+7 không đổi giờ): thứ Hai của tuần đó hay ngày 1 của tháng đó.
 * Cùng dạng với `periodStart` của GET /gold-bar/history.
 */
export function periodStart(period: GoldBarPeriod, ms: number): string {
  const d = new Date(ms + VN_OFFSET_MS)
  if (period === 'month') d.setUTCDate(1)
  else d.setUTCDate(d.getUTCDate() - ((d.getUTCDay() + 6) % 7))
  return d.toISOString().slice(0, 10)
}
