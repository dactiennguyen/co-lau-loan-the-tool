// Tỉ lệ chí mạng, như `game_core::battle::crit_rate` và `skill_crit_chance` (docs/rules/battle.md#công-thức-chí-mạng).

export type CritMode = 'flat' | 'ratio'

/** Các ô chí mạng của khoá `battle`; bản sửa cũ thiếu ô thì như game gốc (flat, k 100). */
export interface CritRules {
  crit_cap: number
  crit_mode?: CritMode
  crit_k?: number
  skill_crit_rate?: number
}

/** Phần Chí mạng bên đánh còn lại trước Chí mạng `defCrit` của bên bị đánh (1 khi `flat`). */
function resist(b: CritRules, defCrit: number): number {
  if ((b.crit_mode ?? 'flat') !== 'ratio') return 1
  const k = b.crit_k ?? 100
  return k / (k + Math.max(defCrit, 0))
}

/** % chí mạng đòn kiếm của bên có Chí mạng `atkCrit` vào bên có Chí mạng `defCrit`. */
export function critRate(b: CritRules, atkCrit: number, defCrit: number): number {
  if ((b.crit_mode ?? 'flat') !== 'ratio') return Math.min(atkCrit, b.crit_cap)
  return Math.min(atkCrit * resist(b, defCrit), b.crit_cap)
}

/** % chí mạng đòn kỹ năng có K: `skill_crit_rate`% của [critRate] trước trần. */
export function skillCritRate(b: CritRules, atkCrit: number, defCrit: number): number {
  return Math.min((atkCrit * resist(b, defCrit) * (b.skill_crit_rate ?? 0)) / 100, b.crit_cap)
}
