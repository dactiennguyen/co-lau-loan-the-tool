// Ai đi trước trong trận hai người chơi, như `game_core::arena::first_chance` (docs/rules/arena.md#ai-đi-trước).

export type FirstBy = 'agility' | 'level' | 'coin' | 'challenger'

export interface FirstRules {
  duel: FirstBy
  ranked: FirstBy
  cap: number
}

/** Giới hạn `cap` của server (`arena::FIRST_CAP_MIN`, `FIRST_CAP_MAX`). */
export const FIRST_CAP_MIN = 50
export const FIRST_CAP_MAX = 100

/** world.toml `[arena.first]`; bản lưu trước 12/12 không có `first` thì server lấy bảng này. */
export const FIRST_DEFAULT: FirstRules = { duel: 'agility', ranked: 'agility', cap: 80 }

export const FIRST_BY_LABEL: Record<FirstBy, string> = {
  agility: 'Bốc theo Thân Pháp',
  level: 'Cấp cao hơn đi trước',
  coin: 'Bốc 50/50',
  challenger: 'Người bấm khiêu chiến đi trước',
}

export interface Contender {
  level: number
  agility: number
}

/** Tỉ lệ (0..1) bên `a` đi trước. */
export function firstChance(by: FirstBy, cap: number, a: Contender, b: Contender): number {
  if (by === 'coin') return 0.5
  if (by === 'challenger') return 1
  if (by === 'level') return a.level > b.level ? 1 : a.level < b.level ? 0 : 0.5
  const sum = a.agility + b.agility
  const p = sum === 0 ? 0.5 : a.agility / sum
  const hi = Math.min(FIRST_CAP_MAX, Math.max(FIRST_CAP_MIN, Math.trunc(cap))) / 100
  return Math.min(hi, Math.max(1 - hi, p))
}
