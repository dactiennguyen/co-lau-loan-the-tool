import type { CraftOutput, FixedLine, StatKey } from '@/types'

/** Trần một dòng chỉ số cố định của món chế (`craft::config::FIXED_LINE_MAX`). */
export const FIXED_LINE_MAX = 100_000

/** Có chỉ số cố định (như `CraftOutput::has_fixed_lines`). */
export function hasFixedLines(o: CraftOutput): boolean {
  return !!o.lines?.length || !!o.element_lines?.some((e) => e.lines.length > 0)
}

/** Các dòng của món hệ `element`: dòng chung rồi dòng của hệ (như `CraftOutput::fixed_lines`). */
export function fixedLinesOf(o: CraftOutput, element: number): FixedLine[] {
  return [...(o.lines ?? []), ...(o.element_lines?.find((e) => e.element === element)?.lines ?? [])]
}

export type FixedProblem = { stat: StatKey; kind: 'duplicate' | 'range' }

/** Lỗi các dòng của một hệ, như server kiểm: chỉ số trùng (kể cả với dòng chung), số ngoài 1–`FIXED_LINE_MAX`. */
export function fixedProblems(o: CraftOutput, element: number): FixedProblem[] {
  const out: FixedProblem[] = []
  const seen = new Set<StatKey>()
  for (const l of fixedLinesOf(o, element)) {
    if (seen.has(l.stat)) out.push({ stat: l.stat, kind: 'duplicate' })
    seen.add(l.stat)
    if (!Number.isInteger(l.value) || l.value < 1 || l.value > FIXED_LINE_MAX) out.push({ stat: l.stat, kind: 'range' })
  }
  return out
}

/** Đặt các dòng riêng của hệ `element` (danh sách trống: bỏ hệ đó), giữ thứ tự theo mã hệ. */
export function withElementLines(o: CraftOutput, element: number, lines: FixedLine[]): CraftOutput {
  const rest = (o.element_lines ?? []).filter((e) => e.element !== element)
  const next = lines.length ? [...rest, { element, lines }].sort((a, b) => a.element - b.element) : rest
  return { ...o, element_lines: next }
}

/** Tắt bốc chỉ số (`roll`): bỏ luôn hệ theo nhân vật và chỉ số cố định, vì server chỉ nhận chúng khi có `roll`. */
export function withoutRoll(o: CraftOutput): CraftOutput {
  const { own_element: _own, lines: _lines, element_lines: _el, ...rest } = o
  return { ...rest, roll: false }
}
