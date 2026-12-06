import type { Leveling } from '@/types'

/** Cấp, EXP và điểm sau khi lưu form Sửa người chơi. */
export interface LevelPreview {
  level: number
  exp: number
  expToNext: number
  /** Điểm tiềm năng, điểm kỹ năng được cộng thêm. */
  points: number
  skillPoints: number
  /** Đã chạm cấp tối đa (EXP dư bị cắt ở thanh của cấp này). */
  capped: boolean
}

/**
 * Xem trước `PATCH /players/{id}` với `level` và/hoặc `addExp`, đúng như máy chủ (`actions::apply_edit` rồi
 * `characters::gain_exp`): đổi cấp thì EXP về 0 và chỉ tăng cấp mới cộng điểm; cộng EXP thì đủ thanh nào lên cấp đó,
 * phần dư ở lại, mỗi cấp lên cộng điểm; tới cấp tối đa thì dừng và EXP không vượt thanh (test: src/lib/leveling.test.ts).
 */
export function previewLevel(
  lv: Leveling,
  now: { level: number; exp: number },
  setLevel: number | undefined,
  addExp: number | undefined,
): LevelPreview {
  const max = lv.expToNext.length || 150
  const toNext = (l: number) => {
    const c = Math.min(Math.max(l, 1), max)
    return lv.expToNext[c - 1] ?? 100 * c * c
  }
  let { level, exp } = now
  let up = 0
  if (setLevel != null && setLevel !== level) {
    up += Math.max(0, setLevel - level)
    level = setLevel
    exp = 0
  }
  if (addExp) {
    exp += addExp
    while (level < max && exp >= toNext(level)) {
      exp -= toNext(level)
      level += 1
      up += 1
    }
    if (level >= max) exp = Math.min(exp, toNext(level))
  }
  return {
    level,
    exp,
    expToNext: toNext(level),
    points: up * lv.pointsPerLevel,
    skillPoints: up * lv.skillPointsPerLevel,
    capped: level >= max,
  }
}
