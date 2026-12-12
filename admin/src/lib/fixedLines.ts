import type { CraftOutput, FixedLine, LineSlot, StatKey } from '@/types'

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

/** Tắt bốc chỉ số (`roll`): bỏ luôn hệ theo nhân vật và chỉ số do công thức đặt, vì server chỉ nhận chúng khi có `roll`. */
export function withoutRoll(o: CraftOutput): CraftOutput {
  const { own_element: _own, lines: _lines, element_lines: _el, slots: _slots, ...rest } = o
  return { ...rest, roll: false }
}
