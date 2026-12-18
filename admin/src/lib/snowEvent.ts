// Sự kiện Noel (khoá `snow_event`): các hàm thuần của trang. Giới hạn chép theo server (core::snow::config); server mới là chốt chặn
// thật (Kiểm tra, Áp dụng đều kiểm lại).
import type { OpenDef, SnowDropRule, SnowRecipe, SnowRules } from '@/types'

export const SNOW_LIMITS = {
  cleanupMax: 30,
  recipesMax: 6,
  materialsMax: 6,
  dropItemsMax: 20,
  qtyMax: 999,
  dailyMax: 100_000,
  craftLimitMax: 100_000,
  moneyMax: 100_000_000,
  labelMax: 100,
  textMax: 500,
  guideMax: 1_000,
  mobGapMax: 20,
} as const

const DAY_MS = 86_400_000

export type SnowPhase = 'off' | 'upcoming' | 'running' | 'cleanup' | 'ended'

export const PHASE_LABEL: Record<SnowPhase, string> = {
  off: 'Tắt',
  upcoming: 'Chưa bắt đầu',
  running: 'Đang diễn ra',
  cleanup: 'Đang thu dọn',
  ended: 'Đã kết thúc',
}

type Clock = Pick<SnowRules, 'enabled' | 'event_start' | 'event_end' | 'cleanup_days' | 'recipes'>

/** Lúc NPC biến mất và quà chưa nhận gửi qua thư. */
export const closeAt = (r: Pick<SnowRules, 'event_end' | 'cleanup_days'>) => r.event_end + r.cleanup_days * DAY_MS

/** Giai đoạn lúc `now` (ms Unix), như `SnowRules::phase` của server. */
export function snowPhase(r: Clock, now: number): SnowPhase {
  if (!(r.enabled && r.event_start > 0 && r.event_end > r.event_start && r.recipes.length > 0)) return 'off'
  if (now < r.event_start) return 'upcoming'
  if (now < r.event_end) return 'running'
  return now < closeAt(r) ? 'cleanup' : 'ended'
}

/** Số trận thắng để một người nhặt hết phần của ngày, `null` khi không rơi. */
export function fightsToCap(d: SnowDropRule): number | null {
  if (d.percent <= 0 || d.per_day <= 0 || d.items.length === 0) return null
  return Math.ceil((d.per_day * 100) / d.percent)
}

/** Hoa Tuyết một người có được mỗi ngày: phần miễn phí (phát + nhiệm vụ) và phần mua thêm. */
export function tokensPerDay(t: SnowRules['token']): { free: number; bought: number } {
  if (t.item === 0) return { free: 0, bought: 0 }
  return { free: t.free + t.per_quest * t.quests_per_day, bought: t.buy_per_day }
}

/** Lỗi nguyên liệu thứ `k` của một hộp (như server). */
export function materialError(r: SnowRecipe, k: number): string | null {
  const m = r.materials[k]
  if (m.item === r.item) return 'là chính hộp này'
  if (r.materials.some((o, j) => j < k && o.item === m.item)) return 'khai trùng'
  if (!Number.isInteger(m.qty) || m.qty < 1 || m.qty > SNOW_LIMITS.qtyMax) return `cần 1–${SNOW_LIMITS.qtyMax}`
  return null
}

/** Một loại hộp dưới dạng hộp của màn Mở hộp: mở không mất phí, không đòi cấp. */
export const recipeBox = (r: SnowRecipe): OpenDef => ({ item: r.item, fee: 0, currency: 1, level: 0, gifts: r.gifts })

/**
 * Các bảng mốc hộp, mỗi bảng một hộp (`item` của mốc): mọi hộp (0) trước nếu có mốc nào, rồi mọi hộp trong công thức (kể cả
 * hộp chưa có mốc, để thêm được), cuối cùng hộp lạ (công thức đã bỏ: server báo lỗi khi lưu).
 */
export function boxTables(r: Pick<SnowRules, 'recipes' | 'box_milestones'>): number[] {
  const used = r.box_milestones.map((m) => m.item ?? 0)
  const out: number[] = used.includes(0) ? [0] : []
  for (const item of [...r.recipes.map((x) => x.item), ...used]) if (!out.includes(item)) out.push(item)
  return out
}

/** Các mốc của bảng hộp `item`, ghi, đọc như một bảng riêng: `seq` là `box_seq` chung (mã mốc không trùng giữa các bảng). */
export function boxTrack(r: Pick<SnowRules, 'box_milestones' | 'box_seq'>, item: number) {
  const all = r.box_milestones
  return {
    milestones: all.filter((m) => (m.item ?? 0) === item),
    milestone_seq: all.reduce((a, m) => Math.max(a, m.id), r.box_seq ?? 0),
  }
}

/**
 * Sửa bảng hộp `item` qua `fn` rồi ghi lại vào `box_milestones`: mốc của bảng này đứng chỗ cũ, mốc mới thêm cuối và mang
 * `item` của bảng.
 */
export function setBoxTrack(
  d: Pick<SnowRules, 'box_milestones' | 'box_seq'>,
  item: number,
  fn: (f: { milestones: SnowRules['box_milestones']; milestone_seq?: number }) => void,
) {
  const f = boxTrack(d, item)
  fn(f)
  const mine = f.milestones.map((m) => ({ ...m, item }))
  const others = d.box_milestones.filter((m) => (m.item ?? 0) !== item)
  d.box_milestones = [...others, ...mine]
  d.box_seq = Math.max(d.box_seq ?? 0, f.milestone_seq ?? 0)
}
