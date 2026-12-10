// Hệ số theo hệ (khoá `elements`, `[[element]]` của world.toml): giới hạn và công thức chỉ số chép theo server
// (`core::data::character`, `core::stats`); server mới là chốt chặn thật (Kiểm tra, Áp dụng đều kiểm lại).
import type { CharacterRules, ElementDef } from '@/types/rules'

/** Giới hạn kiểm của server (`element_range_problems`). */
export const ELEMENT_LIMITS = {
  startMax: 1_000,
  mulMax: 100,
  addMax: 10_000,
  hpMax: 1_000,
  critDivMin: 0.1,
  critDivMax: 1_000,
} as const

/** Tên bốn tiềm năng theo thứ tự `start` (Cường Lực, Thân Pháp, Nội Lực, Thể Lực). */
export const POTENTIAL_NAMES = ['Cường Lực', 'Thân Pháp', 'Nội Lực', 'Thể Lực'] as const

/** Tiềm năng chọn được làm chỉ số tấn công (server từ chối Thể Lực). */
export const ATTACK_STATS = [
  { value: 'power', label: 'Cường Lực', index: 0 },
  { value: 'agility', label: 'Thân Pháp', index: 1 },
  { value: 'inner', label: 'Nội Lực', index: 2 },
] as const

const STAT_INDEX: Record<ElementDef['attack_stat'], number> = { power: 0, agility: 1, inner: 2, vitality: 3 }

export type ElementField = keyof Omit<ElementDef, 'id' | 'name'>

const inRange = (v: unknown, lo: number, hi: number) => typeof v === 'number' && Number.isFinite(v) && v >= lo && v <= hi

/** Lỗi từng ô của một hệ (cùng câu với server, bỏ phần `hệ N: `); ô đúng thì không có khoá. */
export function elementErrors(e: ElementDef): Partial<Record<ElementField, string>> {
  const L = ELEMENT_LIMITS
  const out: Partial<Record<ElementField, string>> = {}
  if (!e.start.every((v) => Number.isInteger(v) && inRange(v, 0, L.startMax))) out.start = `start mỗi tiềm năng cần 0–${L.startMax}`
  if (!ATTACK_STATS.some((s) => s.value === e.attack_stat)) out.attack_stat = 'attack_stat chỉ là power, agility hay inner'
  const muls: [ElementField, number, number][] = [
    ['attack_mul', e.attack_mul, L.mulMax],
    ['attack_power_mul', e.attack_power_mul, L.mulMax],
    ['attack_add', e.attack_add, L.addMax],
    ['accuracy_per_agility', e.accuracy_per_agility, L.mulMax],
    ['evasion_per_agility', e.evasion_per_agility, L.mulMax],
  ]
  for (const [f, v, max] of muls) if (!inRange(v, 0, max)) out[f] = `${f} cần 0–${max}`
  if (!Number.isInteger(e.hp_per_vitality) || !inRange(e.hp_per_vitality, 1, L.hpMax)) out.hp_per_vitality = `hp_per_vitality cần 1–${L.hpMax}`
  if (!inRange(e.crit_agility_divisor, L.critDivMin, L.critDivMax)) out.crit_agility_divisor = `crit_agility_divisor cần ${L.critDivMin}–${L.critDivMax}`
  return out
}

/** Danh sách lỗi dạng `hệ N: …` (dữ liệu mẫu trả như `problems` của server); thêm, bỏ, trùng hệ so với `base`. */
export function elementsProblems(list: ElementDef[], base: ElementDef[]): string[] {
  const out: string[] = []
  const ids = list.map((e) => e.id)
  for (const id of new Set(ids)) if (ids.filter((x) => x === id).length > 1) out.push(`elements: hệ ${id} có hơn một dòng`)
  for (const e of list) if (!base.some((b) => b.id === e.id)) out.push(`elements: hệ ${e.id} không có (không thêm được hệ)`)
  for (const b of base) if (!ids.includes(b.id)) out.push(`elements: thiếu hệ ${b.id} ${b.name} (không bỏ được hệ)`)
  for (const e of list) {
    const b = base.find((x) => x.id === e.id)
    if (b && b.name !== e.name) out.push(`elements: [id=${e.id}].name chỉ sửa được trong world.toml (world.toml: "${b.name}")`)
    for (const text of Object.values(elementErrors(e))) out.push(`hệ ${e.id}: ${text}`)
  }
  return out
}

/** Chỉ số của nhân vật không đồ từ tiềm năng (đã gồm `start`), như `core::stats::of` khi không mặc gì. */
export function elementStats(e: ElementDef, c: Pick<CharacterRules, 'crit_base' | 'crit_base_max'>, pot: readonly number[]) {
  const [power, agility, , vitality] = pot
  return {
    attack: Math.floor(e.attack_mul * pot[STAT_INDEX[e.attack_stat]] + e.attack_power_mul * power + e.attack_add),
    maxHp: e.hp_per_vitality * vitality,
    accuracy: Math.floor(e.accuracy_per_agility * agility),
    evasion: Math.floor(e.evasion_per_agility * agility),
    crit: Math.floor(Math.min(c.crit_base + agility / e.crit_agility_divisor, c.crit_base_max)),
  }
}

/** Tiềm năng gốc (chưa đồ) ở `level` khi dồn hết điểm vào một ô `main` (−1: không cộng điểm): `start` + Thể Lực mỗi cấp. */
export function potentialsAt(e: ElementDef, c: Pick<CharacterRules, 'points_per_level' | 'vitality_per_level'>, level: number, main = -1): number[] {
  const up = Math.max(0, level - 1)
  return e.start.map((s, i) => s + (i === 3 ? c.vitality_per_level * up : 0) + (i === main ? c.points_per_level * up : 0))
}
