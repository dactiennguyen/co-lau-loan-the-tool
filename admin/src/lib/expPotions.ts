// Số EXP của Bình Kinh Nghiệm (khoá `exp_potions`): giới hạn và câu lỗi chép theo server (`core::tuning::exp_potions`);
// server mới là chốt chặn thật.
import type { ExpPotion } from '@/types'

/** Số EXP một bình tối đa (`EXP_POTION_MAX` của server). */
export const EXP_POTION_MAX = 100_000_000_000

/** Mặc định của world.toml: món 919, 920. */
export const EXP_POTIONS_DEFAULT: ExpPotion[] = [
  { id: 919, exp: 1_000_000 },
  { id: 920, exp: 10_000_000 },
]

/** Lỗi của bản sửa như server báo: bình lặp, món không phải bình, số ngoài 1..=EXP_POTION_MAX. */
export function expPotionsProblems(list: ExpPotion[], defaults: ExpPotion[]): string[] {
  const seen = new Set<number>()
  const dup = new Set<number>()
  for (const p of list) (seen.has(p.id) ? dup : seen).add(p.id)
  const known = new Set(defaults.map((p) => p.id))
  return [
    ...[...dup].sort((a, b) => a - b).map((id) => `exp_potions: bình ${id} có hơn một dòng`),
    ...list.flatMap((p) => [
      ...(known.has(p.id) ? [] : [`exp_potions: món ${p.id} không phải Bình Kinh Nghiệm (không thêm được bình)`]),
      ...(Number.isInteger(p.exp) && p.exp >= 1 && p.exp <= EXP_POTION_MAX ? [] : [`exp_potions: bình ${p.id} cần 1–${EXP_POTION_MAX} EXP`]),
    ]),
  ]
}

/**
 * Một bình đủ cho bao nhiêu cấp, bắt đầu từ đầu cấp `level`. `levelExp[i]` là EXP từ cấp i lên i + 1 (ô 0 bỏ trống), ô cuối là
 * thanh EXP của cấp tối đa nên không lên thêm được.
 */
export function levelsFrom(levelExp: number[], level: number, exp: number): number {
  let left = exp
  let n = 0
  for (let l = level; l < levelExp.length - 1 && left >= levelExp[l]; l++) {
    left -= levelExp[l]
    n++
  }
  return n
}
