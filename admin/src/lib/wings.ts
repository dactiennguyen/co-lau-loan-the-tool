// Cánh, cải trang đặt riêng từng món (`[gear.wing] items`, `[gear.costume] items`, khoá `gear`): bảng riêng hay bảng chung, câu lỗi chép theo server
// (`core::gear::config::problems`); server mới là chốt chặn thật.
import type { StatKey, WingItem, WingLine, WingRules } from '@/types'

/** Trần một dòng cánh theo server (`PERCENT_MAX`). */
export const WING_CAP_MAX = 1000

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

/** Chỉ số chưa có trong bảng: để thêm dòng mới. */
export function freeWingStats(pool: WingLine[]): StatKey[] {
  return WING_STATS.filter((s) => !pool.some((r) => r.stat === s))
}

/** Cánh luôn ra đúng một bộ dòng, đúng một số gốc: số dòng bằng cả bảng và gốc ít nhất = nhiều nhất. */
export function isFixed(t: { lines: number; pool: WingLine[] }): boolean {
  return t.pool.length > 0 && t.lines === t.pool.length && t.pool.every((r) => r.min === r.max)
}

/** Số dòng sai: 0 hay nhiều hơn bảng. */
export const badWingLines = (t: { lines: number; pool: WingLine[] }) => t.pool.length > 0 && (t.lines < 1 || t.lines > t.pool.length)

/** Lỗi các bảng riêng, câu như server. */
export function wingItemProblems(w: WingRules, key: 'wing' | 'costume' = 'wing', one = 'cánh'): string[] {
  const out: string[] = []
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
      if (r.min > r.max || r.max > r.cap || r.cap > WING_CAP_MAX || r.weight <= 0) out.push(`${at} ${r.stat}: cần min ≤ max ≤ cap ≤ ${WING_CAP_MAX}, weight > 0`)
      if (stats.has(r.stat)) out.push(`${at} ${r.stat}: khai hai lần`)
      stats.add(r.stat)
      if (!WING_STATS.includes(r.stat)) out.push(`${at} ${r.stat}: ${one} chỉ nhận chỉ số %`)
    }
  }
  return out
}
