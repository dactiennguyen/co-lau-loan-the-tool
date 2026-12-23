// Sự kiện Noel (khoá `snow_event`): các hàm thuần của trang. Giới hạn chép theo server (core::snow::config); server mới là chốt chặn
// thật (Kiểm tra, Áp dụng đều kiểm lại).
import type { OpenDef, SnowDropItem, SnowDropRule, SnowRecipe, SnowRules } from '@/types'
import { LOCK_SCALE, type LockMode } from './lock.ts'
import { SNOW_BOX_KIND, SNOW_BUILD_KIND, eventError, milestoneProblems } from './luckyMilestones.ts'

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

/** Số lượng một lần rơi của một món (thiếu là 1). */
export const dropQty = (x: SnowDropItem) => ({ min: x.min ?? 1, max: x.max ?? 1 })

/** Đặt số lượng; 1 thì bỏ trường như server ghi, để ô So sánh không báo khác. */
export function setDropQty(x: SnowDropItem, key: 'min' | 'max', v: number) {
  if (v === 1) delete x[key]
  else x[key] = v
}

/** Lỗi số lượng của một món (như server). */
export function dropQtyError(x: SnowDropItem): string | null {
  const { min, max } = dropQty(x)
  if (min < 1 || max < 1 || max > SNOW_LIMITS.qtyMax || min > SNOW_LIMITS.qtyMax) return `cần 1–${SNOW_LIMITS.qtyMax}`
  return min > max ? 'ít nhất lớn hơn nhiều nhất' : null
}

/** Tỉ lệ khóa của một món, phần vạn (ô Khóa dùng chung `LockCell`); server giữ phần không khóa `unlocked`. */
export const dropLock = (x: SnowDropItem) => Math.round((1 - (x.unlocked ?? 0)) * LOCK_SCALE)

export function dropLockMode(x: SnowDropItem): LockMode {
  const rate = dropLock(x)
  return rate >= LOCK_SCALE ? 'locked' : rate <= 0 ? 'free' : 'random'
}

export function setDropLock(x: SnowDropItem, rate: number) {
  const r = Math.max(0, Math.min(LOCK_SCALE, Math.round(rate)))
  if (r === LOCK_SCALE) delete x.unlocked
  else x.unlocked = (LOCK_SCALE - r) / LOCK_SCALE
}

/** Đổi kiểu khóa; Ngẫu nhiên bắt đầu ở 50% (hay giữ tỉ lệ đang có). */
export function setDropLockMode(x: SnowDropItem, mode: LockMode) {
  if (mode !== 'random') setDropLock(x, mode === 'free' ? 0 : LOCK_SCALE)
  else if (dropLockMode(x) !== 'random') setDropLock(x, LOCK_SCALE / 2)
}

/** % số trận thắng ra từng món (0..100), tính cả % trận không rớt gì. */
export function dropChances(d: SnowDropRule): number[] {
  const total = d.items.reduce((a, x) => a + x.weight, 0)
  return d.items.map((x) => (total > 0 ? (d.percent * x.weight) / total : 0))
}

/** Số trận thắng để một người nhặt hết phần của ngày (theo số lượng trung bình), `null` khi không rơi. */
export function fightsToCap(d: SnowDropRule): number | null {
  const chances = dropChances(d)
  const perFight = d.items.reduce((a, x, i) => a + (chances[i] * (dropQty(x).min + dropQty(x).max)) / 200, 0)
  if (perFight <= 0 || d.per_day <= 0) return null
  return Math.ceil(d.per_day / perFight - 1e-9)
}

/** Hoa Tuyết một người có được mỗi ngày: phần miễn phí (phát + nhiệm vụ) và phần mua thêm. */
export function tokensPerDay(t: SnowRules['token']): { free: number; bought: number } {
  if (t.item === 0) return { free: 0, bought: 0 }
  return { free: t.free + t.per_quest * t.quests_per_day, bought: t.buy_per_day }
}

/** Lỗi nguyên liệu thứ `k` của một hộp (như server). */
/** Mốc hộp cao nhất mà giới hạn chế của loại hộp này không cho ai chạm tới (như cảnh báo lúc lưu của server), `null` khi ổn. */
export function unreachableMilestone(r: Pick<SnowRecipe, 'item' | 'limit'>, milestones: SnowRules['box_milestones']): number | null {
  if (r.limit <= 0) return null
  const top = Math.max(0, ...milestones.filter((m) => m.item === r.item).map((m) => m.need))
  return top > r.limit ? top : null
}

export function materialError(r: SnowRecipe, k: number): string | null {
  const m = r.materials[k]
  if (m.item === r.item) return 'là chính hộp này'
  if (r.materials.some((o, j) => j < k && o.item === m.item)) return 'khai trùng'
  if (!Number.isInteger(m.qty) || m.qty < 1 || m.qty > SNOW_LIMITS.qtyMax) return `cần 1–${SNOW_LIMITS.qtyMax}`
  return null
}

/** Một loại hộp dưới dạng hộp của màn Mở hộp: mở không mất phí, không đòi cấp. */
export const recipeBox = (r: SnowRecipe): OpenDef => ({ item: r.item, fee: 0, currency: 0, level: 0, gifts: r.gifts })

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

/** Các tab của trang, theo thứ tự. */
export const SNOW_TABS = [
  { key: 'general', label: 'Thời gian' },
  { key: 'npc', label: 'NPC và lời thoại' },
  { key: 'drops', label: 'Đồ rơi' },
  { key: 'token', label: 'Hoa Tuyết' },
  { key: 'recipes', label: 'Công thức hộp' },
  { key: 'gifts', label: 'Quà trong hộp' },
  { key: 'milestones', label: 'Quà mốc' },
  { key: 'stats', label: 'Thống kê' },
] as const

export type SnowTab = (typeof SNOW_TABS)[number]['key']

export const isSnowTab = (v: string | null): v is SnowTab => SNOW_TABS.some((t) => t.key === v)

/**
 * Lỗi nhìn ra được ngay trên trang, xếp theo tab, để tab đang đóng vẫn báo có lỗi. `name` đặt tên món. Server kiểm đủ hơn
 * (tab Quà trong hộp để `BoxEditor` và server báo).
 */
export function tabProblems(r: SnowRules, name: (item: number) => string): Record<SnowTab, string[]> {
  const out: Record<SnowTab, string[]> = { general: [], npc: [], drops: [], token: [], recipes: [], gifts: [], milestones: [], stats: [] }
  if (!r.name.trim()) out.general.push('Tên sự kiện trống')
  const ev = eventError(r.event_start, r.event_end)
  if (ev) out.general.push(ev)

  if (!r.npc.name.trim()) out.npc.push('Tên NPC trống')
  if (!r.npc.text?.trim()) out.npc.push('Lời chào của NPC trống')
  const { craft, boxes, build, guide, guide_text } = r.labels
  if ([craft, boxes, build].some((x) => !x.trim()) || (guide_text.trim() && !guide.trim())) out.npc.push('Chữ trên nút của NPC trống')

  for (const [at, d] of [['Bản đồ thường', r.map_drops], ['Luyện Ngục', r.ln_drops]] as const) {
    if (d.percent > 0 && d.per_day > 0 && !d.items.some((x) => x.weight > 0)) out.drops.push(`${at}: chưa có món nào để rơi`)
    for (const x of d.items) {
      const e = dropQtyError(x)
      if (e) out.drops.push(`${at}, ${name(x.item)}: số lượng ${e}`)
    }
  }

  if (r.token.item !== 0 && r.token.buy_per_day > 0 && r.token.price <= 0) out.token.push('Bán Hoa Tuyết thì giá phải lớn hơn 0')

  if (r.event_start > 0 && r.recipes.length === 0) out.recipes.push('Chưa có loại hộp nào')
  r.recipes.forEach((x, i) => {
    if (r.recipes.some((o, j) => j < i && o.item === x.item)) out.recipes.push(`${name(x.item)} khai hai lần`)
    if (x.materials.length === 0) out.recipes.push(`${name(x.item)}: chưa có nguyên liệu`)
    x.materials.forEach((m, k) => {
      const e = materialError(x, k)
      if (e) out.recipes.push(`${name(x.item)}, nguyên liệu ${name(m.item)}: ${e}`)
    })
  })

  const none = { event_start: 0, event_end: 0 }
  for (const item of boxTables(r)) {
    const at = item === 0 ? 'Mọi hộp' : name(item)
    if (item !== 0 && !r.recipes.some((x) => x.item === item)) out.milestones.push(`${at} không còn trong công thức mà vẫn có mốc`)
    out.milestones.push(...milestoneProblems({ ...none, ...boxTrack(r, item) }, undefined, SNOW_BOX_KIND).map((p) => `${at}: ${p}`))
  }
  out.milestones.push(...milestoneProblems({ ...none, milestones: r.build_milestones }, undefined, SNOW_BUILD_KIND).map((p) => `Đắp Người Tuyết: ${p}`))
  return out
}
