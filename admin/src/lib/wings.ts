// Cánh, cải trang đặt riêng từng món (`[gear.wing] items`, `[gear.costume] items`, khoá `gear`): bảng riêng hay bảng chung, câu lỗi chép theo server
// (`core::gear::config::problems`); server mới là chốt chặn thật.
import type { StatKey, WingItem, WingLine, WingRules } from '@/types'

/** Số lớn nhất của một dòng % theo server (`PERCENT_MAX`). */
export const WING_CAP_MAX = 1000

/** Số lớn nhất của một dòng chỉ số thẳng theo server (`STAT_VALUE_MAX`). */
export const FLAT_MAX = 1_000_000

/** Chỉ số một dòng cánh riêng có thể có: mọi chỉ số % của server (`Stat::percent`). */
export const WING_STATS: StatKey[] = [
  'hp_pct',
  'attack_pct',
  'defense_pct',
  'crit',
  'absorb',
  'pierce',
  'block',
  'revive',
  'exp_pct',
  'normal_vs_mob',
  'skill_vs_mob',
]

/** Chỉ số thẳng (không phải %), chỉ đặt được khi bảng có `plus_percent`. */
const FLAT_STATS: StatKey[] = ['power', 'inner', 'agility', 'vitality', 'attack', 'defense', 'hp', 'accuracy', 'evasion']

/** Bảng theo cách mới: mỗi cấp + mọi dòng tăng `plus_percent` % gốc, nhận cả chỉ số thẳng, không có trần dòng. */
export const isFlat = (w: WingRules) => w.plus_percent != null

export const isPercentStat = (s: StatKey) => !FLAT_STATS.includes(s)

/** Số lớn nhất đặt được cho một dòng. */
export const lineMax = (s: StatKey) => (isPercentStat(s) ? WING_CAP_MAX : FLAT_MAX)

/** Dòng gốc `base` ở +`plus` khi mỗi cấp tăng `pct`% gốc, làm tròn như server (`gear::percent_add`). */
export const plusTotal = (base: number, pct: number, plus: number) => base + Math.floor((base * pct * plus + 50) / 100)

/** Bảng riêng của cánh `id`, không có thì `undefined` (cánh theo bảng chung). */
export function ownWing(w: WingRules, id: number): WingItem | undefined {
  return w.items?.find((i) => i.item === id)
}

/** Số dòng và bảng dòng đang áp cho cánh `id` (`WingRules::lines_of`). */
export function wingTable(w: WingRules, id: number): { lines: number; pool: WingLine[] } {
  return ownWing(w, id) ?? w
}

/** Cho cánh `id` bảng riêng, chép từ bảng chung: chưa sửa gì thì mọi cánh đã có giữ nguyên chỉ số. */
export function addOwnWing(w: WingRules, id: number) {
  if (ownWing(w, id)) return
  w.items = [...(w.items ?? []), { item: id, lines: w.lines, pool: structuredClone(w.pool) }].sort((a, b) => a.item - b.item)
}

/** Bỏ bảng riêng; không còn cánh nào riêng thì bỏ cả trường như server in ra. */
export function dropOwnWing(w: WingRules, id: number) {
  const left = (w.items ?? []).filter((i) => i.item !== id)
  if (left.length) w.items = left
  else delete w.items
}

/** Chỉ số chưa có trong bảng: để thêm dòng mới. `flat`: kể cả chỉ số thẳng. */
export function freeWingStats(pool: WingLine[], flat = false): StatKey[] {
  return (flat ? [...FLAT_STATS, ...WING_STATS] : WING_STATS).filter((s) => !pool.some((r) => r.stat === s))
}

/** Cánh luôn ra đúng một bộ dòng, đúng một số gốc: số dòng bằng cả bảng và gốc ít nhất = nhiều nhất. */
export function isFixed(t: { lines: number; pool: WingLine[] }): boolean {
  return t.pool.length > 0 && t.lines === t.pool.length && t.pool.every((r) => r.min === r.max)
}

/** Số dòng sai: 0 hay nhiều hơn bảng. */
export const badWingLines = (t: { lines: number; pool: WingLine[] }) => t.pool.length > 0 && (t.lines < 1 || t.lines > t.pool.length)

/** Dòng mới thêm vào bảng: số nhỏ, hợp loại chỉ số. */
export function newLine(stat: StatKey, flat: boolean): WingLine {
  if (!flat) return { stat, min: 1, max: 5, cap: 20, weight: 0 }
  if (isPercentStat(stat)) return { stat, min: 1, max: 3, cap: 0, weight: 0 }
  return stat === 'hp' ? { stat, min: 100, max: 200, cap: 0, weight: 0 } : { stat, min: 10, max: 20, cap: 0, weight: 0 }
}

/** Đổi chỉ số của một dòng. Bảng chỉ số thẳng: sang loại khác cỡ số (Sinh lực hàng trăm, % vài đơn vị) thì lấy khoảng của dòng mới, khỏi thành Cường lực 100–200. */
export function changeStat(r: WingLine, stat: StatKey, flat: boolean) {
  const from = newLine(r.stat, flat)
  const to = newLine(stat, flat)
  if (from.max !== to.max) Object.assign(r, { min: to.min, max: to.max })
  r.stat = stat
}

/** Khoảng gốc của một dòng sai. */
export const badRange = (r: WingLine, flat: boolean) => r.min > r.max || r.max > (flat ? lineMax(r.stat) : r.cap)

/** Lỗi các bảng riêng, câu như server. */
export function wingItemProblems(w: WingRules, key: 'wing' | 'costume' = 'wing', one = 'cánh'): string[] {
  const out: string[] = []
  const flat = isFlat(w)
  const seen = new Set<number>()
  for (const i of w.items ?? []) {
    const at = `gear.${key} ${one} ${i.item}`
    if (seen.has(i.item)) out.push(`${at}: khai hai lần`)
    seen.add(i.item)
    if (i.pool.length === 0) out.push(`${at}: cần ít nhất một dòng trong pool`)
    if (i.lines < 1 && i.pool.length > 0) out.push(`${at}: lines phải lớn hơn 0 khi có pool`)
    if (i.lines > i.pool.length) out.push(`${at}: lines ${i.lines} nhiều hơn pool ${i.pool.length}`)
    const stats = new Set<StatKey>()
    for (const r of i.pool) {
      if (flat) {
        if (badRange(r, true) || r.weight <= 0) out.push(`${at} ${r.stat}: cần min ≤ max ≤ ${lineMax(r.stat)}, weight > 0`)
      } else if (badRange(r, false) || r.cap > WING_CAP_MAX || r.weight <= 0) out.push(`${at} ${r.stat}: cần min ≤ max ≤ cap ≤ ${WING_CAP_MAX}, weight > 0`)
      if (stats.has(r.stat)) out.push(`${at} ${r.stat}: khai hai lần`)
      stats.add(r.stat)
      if (!flat && !WING_STATS.includes(r.stat)) out.push(`${at} ${r.stat}: ${one} chỉ nhận chỉ số %`)
    }
  }
  return out
}

/**
 * Bản `gear` gửi lên server, bỏ các bảng dòng cũ (`wing.former`, `costume.former`): server tự giữ chúng (docs/rules/items.md#sửa-bảng-dòng),
 * gửi lại thì thân request lớn dần qua mỗi lần sửa bảng tới khi chạm trần thân request (BODY_MAX của admin).
 */
export function withoutFormerTables(value: unknown): unknown {
  if (value == null || typeof value !== 'object') return value
  const out = { ...(value as Record<string, unknown>) }
  for (const k of ['wing', 'costume']) {
    const w = out[k]
    if (w != null && typeof w === 'object') {
      const { former: _former, ...rest } = w as Record<string, unknown>
      out[k] = rest
    }
  }
  return out
}
