// Dòng chỉ số gốc của thú cưng (khoá `pets`): giới hạn và câu lỗi chép theo server (`core::tuning::pets`); server mới là
// chốt chặn thật.
import type { PetStats, StatKey } from '@/types'

/** Giới hạn kiểm của server (`PET_LINES_MAX`, `PET_PERCENT_MAX`, `PET_VALUE_MAX`). */
export const PET_LIMITS = {
  linesMax: 3,
  percentMax: 100,
  valueMax: 1_000_000,
} as const

/**
 * Các chỉ số một dòng thú có thể có, theo thứ tự server gửi (`Stat::ALL`); `percent` như `Stat::percent`. Tên như người chơi
 * thấy (`names.stat` của server): "% Sinh lực" và "Sinh lực" chỉ khác dấu %.
 */
export const PET_STATS: { value: StatKey; label: string; percent: boolean }[] = [
  { value: 'power', label: 'Cường lực', percent: false },
  { value: 'agility', label: 'Thân pháp', percent: false },
  { value: 'inner', label: 'Nội lực', percent: false },
  { value: 'vitality', label: 'Thể lực', percent: false },
  { value: 'attack', label: 'Tấn công', percent: false },
  { value: 'defense', label: 'Phòng thủ', percent: false },
  { value: 'hp', label: 'Sinh lực', percent: false },
  { value: 'accuracy', label: 'Chính xác', percent: false },
  { value: 'evasion', label: 'Né tránh', percent: false },
  { value: 'crit', label: 'Chí mạng', percent: true },
  { value: 'absorb', label: 'Hấp thu sát thương', percent: true },
  { value: 'pierce', label: 'Đánh xuyên giáp', percent: true },
  { value: 'block', label: 'Cản đòn', percent: true },
  { value: 'attack_pct', label: 'Sức tấn công', percent: true },
  { value: 'hp_pct', label: 'Sinh lực', percent: true },
  { value: 'exp_pct', label: 'Kinh nghiệm', percent: true },
  { value: 'defense_pct', label: 'Phòng thủ', percent: true },
  { value: 'normal_vs_mob', label: 'Sát thương đánh thường lên quái', percent: true },
  { value: 'skill_vs_mob', label: 'Sát thương kỹ năng lên quái', percent: true },
  { value: 'revive', label: 'Hồi sinh', percent: true },
]

const BY_KEY = new Map(PET_STATS.map((s) => [s.value, s]))

export function isPercent(stat: StatKey): boolean {
  return BY_KEY.get(stat)?.percent ?? false
}

export function petStatLabel(stat: StatKey): string {
  return BY_KEY.get(stat)?.label ?? stat
}

/** Số lớn nhất của một dòng: dòng % tối đa 100, dòng số thẳng tối đa 1.000.000. */
export function lineMax(stat: StatKey): number {
  return isPercent(stat) ? PET_LIMITS.percentMax : PET_LIMITS.valueMax
}

/** "+3% Sinh lực (%)", "+12 Cường lực": một dòng như người chơi đọc. */
export function lineText(stat: StatKey, value: number): string {
  return isPercent(stat) ? `+${value}% ${petStatLabel(stat)}` : `+${value} ${petStatLabel(stat)}`
}

/** Lỗi của một thú, câu như server (`PetStats::problems`). */
export function petProblems(p: PetStats): string[] {
  const out: string[] = []
  if (p.lines.length === 0 || p.lines.length > PET_LIMITS.linesMax) out.push(`pets: thú ${p.id} cần 1–${PET_LIMITS.linesMax} dòng`)
  p.lines.forEach((l, i) => {
    if (p.lines.slice(0, i).some((x) => x.stat === l.stat)) out.push(`pets: thú ${p.id} có hai dòng ${l.stat}`)
    const max = lineMax(l.stat)
    if (!Number.isInteger(l.value) || l.value < 1 || l.value > max) out.push(`pets: thú ${p.id} dòng ${l.stat} cần 1–${max}`)
  })
  return out
}

/** Lỗi cả bản sửa: mã lặp, món không phải thú (của `defaults`), rồi lỗi từng thú. */
export function petsProblems(list: PetStats[], defaults: PetStats[]): string[] {
  const seen = new Set<number>()
  const dup = new Set<number>()
  for (const p of list) (seen.has(p.id) ? dup : seen).add(p.id)
  const known = new Set(defaults.map((p) => p.id))
  return [
    ...[...dup].sort((a, b) => a - b).map((id) => `pets: thú ${id} có hơn một dòng`),
    ...list.flatMap((p) => [...(known.has(p.id) ? [] : [`pets: món ${p.id} không phải thú cưng (không thêm được thú)`]), ...petProblems(p)]),
  ]
}

/** Hai bộ dòng giống nhau (không kể thứ tự). */
export function sameLines(a: PetStats | undefined, b: PetStats | undefined): boolean {
  if (!a || !b) return a === b
  const key = (p: PetStats) =>
    p.lines
      .map((l) => `${l.stat}=${l.value}`)
      .sort()
      .join(',')
  return key(a) === key(b)
}

/** Chỉ số chưa có trong thú: để thêm dòng mới. */
export function freeStats(p: PetStats): StatKey[] {
  const used = new Set(p.lines.map((l) => l.stat))
  return PET_STATS.map((s) => s.value).filter((s) => !used.has(s))
}

/** Dòng gốc của mười một thú trong world.toml (dữ liệu mẫu khi chạy không có server). */
export const PETS_DEFAULT: PetStats[] = [
  { id: 423, lines: [{ stat: 'absorb', value: 2 }, { stat: 'hp_pct', value: 3 }] },
  { id: 424, lines: [{ stat: 'pierce', value: 1 }, { stat: 'attack_pct', value: 2 }] },
  { id: 425, lines: [{ stat: 'crit', value: 2 }, { stat: 'block', value: 1 }] },
  { id: 733, lines: [{ stat: 'block', value: 1 }, { stat: 'hp_pct', value: 3 }, { stat: 'defense_pct', value: 2 }] },
  { id: 798, lines: [{ stat: 'crit', value: 2 }, { stat: 'attack_pct', value: 2 }, { stat: 'hp_pct', value: 2 }] },
  { id: 833, lines: [{ stat: 'block', value: 1 }, { stat: 'hp_pct', value: 2 }, { stat: 'exp_pct', value: 3 }] },
  { id: 834, lines: [{ stat: 'crit', value: 2 }, { stat: 'attack_pct', value: 3 }, { stat: 'hp_pct', value: 2 }] },
  { id: 835, lines: [{ stat: 'crit', value: 2 }, { stat: 'pierce', value: 2 }, { stat: 'attack_pct', value: 2 }] },
  { id: 836, lines: [{ stat: 'absorb', value: 2 }, { stat: 'hp_pct', value: 3 }, { stat: 'defense_pct', value: 2 }] },
  { id: 627, lines: [{ stat: 'attack_pct', value: 2 }, { stat: 'hp_pct', value: 2 }, { stat: 'exp_pct', value: 3 }] },
  { id: 630, lines: [{ stat: 'pierce', value: 2 }, { stat: 'attack_pct', value: 3 }, { stat: 'hp_pct', value: 2 }] },
]
