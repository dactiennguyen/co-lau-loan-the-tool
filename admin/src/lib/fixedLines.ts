import type { CraftOutput, FixedLine, LineSlot, RandomStat, StatKey } from '@/types'

/** Trần một dòng chỉ số cố định của món chế (`craft::config::FIXED_LINE_MAX`). */
export const FIXED_LINE_MAX = 100_000

/** Số dòng tối đa (`craft::config::SLOTS_MAX`: gói chỉ số món gửi tối đa 10 dòng). */
export const SLOTS_MAX = 10

/** Có chỉ số do công thức đặt (như `CraftOutput::has_fixed_lines`). */
export function hasFixedLines(o: CraftOutput): boolean {
  return !!o.slots?.length || !!o.lines?.length || !!o.element_lines?.some((e) => e.lines.length > 0)
}

/**
 * Các dòng theo thứ tự (như `CraftOutput::line_slots`): `slots`, hay cách lưu cũ đổi ra dòng (mỗi dòng chung một dòng cố
 * định, rồi dòng thứ i của mọi hệ gộp thành một dòng theo hệ).
 */
export function slotsOf(o: CraftOutput): LineSlot[] {
  if (o.slots?.length) return o.slots
  const out: LineSlot[] = (o.lines ?? []).map((l) => ({ kind: 'fixed', stat: l.stat, value: l.value }))
  const rows = Math.max(0, ...(o.element_lines ?? []).map((e) => e.lines.length))
  for (let i = 0; i < rows; i++) {
    out.push({
      kind: 'element',
      lines: (o.element_lines ?? []).flatMap((e) => (e.lines[i] ? [{ element: e.element, stat: e.lines[i].stat, value: e.lines[i].value }] : [])),
    })
  }
  return out
}

/** Ghi các dòng theo cách lưu mới (`slots`), bỏ cách lưu cũ. Danh sách trống: không còn chỉ số do công thức đặt. */
export function withSlots(o: CraftOutput, slots: LineSlot[]): CraftOutput {
  const { lines: _lines, element_lines: _el, slots: _slots, ...rest } = o
  return slots.length ? { ...rest, slots } : rest
}

/** Dòng cố định và theo hệ của món hệ `element`, theo thứ tự (như `CraftOutput::fixed_lines`). */
export function fixedLinesOf(o: CraftOutput, element: number): FixedLine[] {
  return slotsOf(o).flatMap((s): FixedLine[] => {
    if (s.kind === 'fixed') return [{ stat: s.stat, value: s.value }]
    if (s.kind === 'element') return s.lines.filter((l) => l.element === element).map((l) => ({ stat: l.stat, value: l.value }))
    return []
  })
}

export type SlotProblem =
  | { kind: 'too_many' }
  | { kind: 'value'; slot: number }
  | { kind: 'empty_pool'; slot: number }
  | { kind: 'pool'; slot: number; stat: StatKey }
  | { kind: 'duplicate'; element: number; stat: StatKey }

const inRange = (v: number) => Number.isInteger(v) && v >= 1 && v <= FIXED_LINE_MAX

/**
 * Lỗi các dòng như server kiểm: quá `SLOTS_MAX` dòng; số ngoài 1–`FIXED_LINE_MAX`; dòng ngẫu nhiên trống, trùng chỉ số trong
 * bộ bốc hay từ > đến; dòng cố định và theo hệ của một hệ trùng chỉ số (`elements`: các hệ để kiểm). `slot` tính từ 0.
 */
export function slotProblems(o: CraftOutput, elements: number[]): SlotProblem[] {
  const out: SlotProblem[] = []
  const slots = slotsOf(o)
  if (slots.length > SLOTS_MAX) out.push({ kind: 'too_many' })
  slots.forEach((s, slot) => {
    if (s.kind === 'fixed' && !inRange(s.value)) out.push({ kind: 'value', slot })
    if (s.kind === 'element' && s.lines.some((l) => !inRange(l.value))) out.push({ kind: 'value', slot })
    if (s.kind === 'random') {
      if (!s.pool.length) out.push({ kind: 'empty_pool', slot })
      const seen = new Set<StatKey>()
      for (const r of s.pool) {
        if (seen.has(r.stat) || !inRange(r.min) || !inRange(r.max) || r.min > r.max) out.push({ kind: 'pool', slot, stat: r.stat })
        seen.add(r.stat)
      }
    }
  })
  for (const element of elements) {
    const seen = new Set<StatKey>()
    for (const l of fixedLinesOf(o, element)) {
      if (seen.has(l.stat)) out.push({ kind: 'duplicate', element, stat: l.stat })
      seen.add(l.stat)
    }
  }
  return out
}

/**
 * Dòng ngẫu nhiên có thể không bốc được ở hệ `element`: số chỉ số trong bộ chưa có ở dòng cố định hay theo hệ của hệ đó
 * không nhiều hơn số dòng ngẫu nhiên đứng trước có bộ chung chỉ số với nó (mỗi dòng đó có thể lấy mất một). Món hệ đó khi
 * ấy thiếu dòng này; server không chặn nên chỉ là cảnh báo.
 */
export function slotWarnings(o: CraftOutput, elements: number[]): { slot: number; element: number }[] {
  const out: { slot: number; element: number }[] = []
  const slots = slotsOf(o)
  for (const element of elements) {
    const taken = new Set(fixedLinesOf(o, element).map((l) => l.stat))
    slots.forEach((s, slot) => {
      if (s.kind !== 'random' || !s.pool.length) return
      const free = new Set(s.pool.map((r) => r.stat).filter((st) => !taken.has(st)))
      const rivals = slots
        .slice(0, slot)
        .filter((x) => x.kind === 'random' && x.pool.some((r) => free.has(r.stat))).length
      if (free.size <= rivals) out.push({ slot, element })
    })
  }
  return out
}

/** Bộ mặc định của dòng ngẫu nhiên mới: năm chỉ số gốc như Băng Kiếm trong world.toml. */
export const BASE_POOL: StatKey[] = ['power', 'agility', 'inner', 'vitality', 'defense']

/**
 * Khoảng số chung của một bộ bốc: khoảng của chỉ số đầu; `mixed` khi các chỉ số trong bộ có khoảng khác nhau (bản lưu từ
 * trước, sửa ô chung sẽ đặt lại cho mọi chỉ số).
 */
export function poolRange(pool: RandomStat[]): { min: number; max: number; mixed: boolean } {
  const first = pool[0] ?? { min: 1, max: 1 }
  return { min: first.min, max: first.max, mixed: pool.some((r) => r.min !== first.min || r.max !== first.max) }
}

/**
 * Bộ bốc mới từ các chỉ số được chọn: chỉ số đã có giữ chỗ cũ trong bộ (thứ tự bộ góp vào cách bốc, đổi chỗ sẽ đổi dòng
 * ngẫu nhiên của món đã chế), chỉ số mới thêm vào cuối theo `order`. Có `range` thì mọi chỉ số lấy khoảng đó; không thì chỉ
 * số đã có giữ khoảng cũ, chỉ số mới lấy khoảng chung ([`poolRange`]).
 */
export function poolOf(old: RandomStat[], stats: StatKey[], order: StatKey[], range?: { min: number; max: number }): RandomStat[] {
  const shared = range ?? poolRange(old)
  const kept = old.filter((r) => stats.includes(r.stat)).map((r) => (range ? { ...r, min: range.min, max: range.max } : r))
  const added = order
    .filter((st) => stats.includes(st) && !old.some((r) => r.stat === st))
    .map((stat) => ({ stat, min: shared.min, max: shared.max }))
  return [...kept, ...added]
}

/** Số đầu của một dòng (để dòng mới lấy cùng số). */
function valueOf(s: LineSlot): number {
  if (s.kind === 'fixed') return s.value
  if (s.kind === 'element') return s.lines[0]?.value ?? 1
  return s.pool[0]?.min ?? 1
}

/**
 * Dòng ngẫu nhiên thêm mới: chép bộ và số của dòng ngẫu nhiên cuối cùng; chưa có dòng ngẫu nhiên thì bộ năm chỉ số gốc với
 * số của dòng cuối (dòng ngẫu nhiên sau tự bỏ chỉ số dòng trước đã lấy, nên chép nguyên bộ là đúng ý "bốc trong chỉ số còn
 * lại").
 */
export function newRandomSlot(slots: LineSlot[]): LineSlot {
  const last = [...slots].reverse().find((s) => s.kind === 'random')
  if (last?.kind === 'random' && last.pool.length) return { kind: 'random', pool: last.pool.map((r) => ({ ...r })) }
  const v = slots.length ? valueOf(slots[slots.length - 1]) : 1
  return { kind: 'random', pool: BASE_POOL.map((stat) => ({ stat, min: v, max: v })) }
}

/**
 * Dòng ngẫu nhiên thứ `slot` ở món hệ `element`: các chỉ số có thể bốc (bộ trừ chỉ số dòng cố định, theo hệ của hệ đó), các
 * chỉ số bị bỏ vì đã có ở dòng khác (kèm số dòng, tính từ 1) và số dòng ngẫu nhiên đứng trước (mỗi dòng đó lấy thêm một chỉ
 * số trong bộ trước khi dòng này bốc).
 */
export function slotPreview(
  o: CraftOutput,
  slot: number,
  element: number,
): { pick: StatKey[]; skipped: { stat: StatKey; line: number }[]; randomBefore: number[] } {
  const slots = slotsOf(o)
  const s = slots[slot]
  if (s?.kind !== 'random') return { pick: [], skipped: [], randomBefore: [] }
  const taken = new Map<StatKey, number>()
  slots.forEach((x, i) => {
    const stat = x.kind === 'fixed' ? x.stat : x.kind === 'element' ? x.lines.find((l) => l.element === element)?.stat : undefined
    if (stat && !taken.has(stat)) taken.set(stat, i + 1)
  })
  const skipped = s.pool.flatMap((r) => (taken.has(r.stat) ? [{ stat: r.stat, line: taken.get(r.stat)! }] : []))
  const randomBefore = slots.slice(0, slot).flatMap((x, i) => (x.kind === 'random' ? [i + 1] : []))
  return { pick: s.pool.map((r) => r.stat).filter((st) => !taken.has(st)), skipped, randomBefore }
}

/** Tắt bốc chỉ số (`roll`): bỏ luôn hệ theo nhân vật và chỉ số do công thức đặt, vì server chỉ nhận chúng khi có `roll`. */
export function withoutRoll(o: CraftOutput): CraftOutput {
  const { own_element: _own, lines: _lines, element_lines: _el, slots: _slots, ...rest } = o
  return { ...rest, roll: false }
}
