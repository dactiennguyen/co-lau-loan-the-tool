// Tỉ lệ hụt của đòn kiếm, như `game_core::battle::miss_rate` (docs/rules/battle.md#công-thức-hụt).

export type MissMode = 'logistic' | 'ratio'

/** Các ô hụt của khoá `battle`; bản sửa cũ thiếu ô thì như game gốc (logistic, 0–100%). */
export interface MissRules {
  miss_mode?: MissMode
  miss_scale: number
  miss_k?: number
  miss_min?: number
  miss_max?: number
}

/** Xác suất 0..1 bên có Chính xác `accuracy` đánh hụt bên có Né tránh `evasion`. */
export function missRate(b: MissRules, accuracy: number, evasion: number): number {
  const max = Math.min(b.miss_max ?? 100, 100) / 100
  const min = Math.min((b.miss_min ?? 0) / 100, max)
  let p: number
  if ((b.miss_mode ?? 'logistic') === 'ratio') {
    const e = Math.max(evasion, 0)
    const a = Math.max(accuracy, 0)
    p = e <= 0 ? 0 : (max * e) / (e + (b.miss_k ?? 3) * a)
  } else {
    p = 1 / (1 + Math.exp(-(evasion - accuracy) / b.miss_scale))
  }
  return Math.min(Math.max(p, min), max)
}
