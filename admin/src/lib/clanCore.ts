// Luật chung sứ quân (khoá `clan_core`): các hàm thuần của trang Luật › Sứ quân › Luật chung và của dữ liệu mẫu. Giới hạn chép
// theo server (`core::clan::base`); server mới là chốt chặn thật (Kiểm tra, Áp dụng đều kiểm lại).
import type { ClanCore } from '@/types/rules'

/** Cấp tối đa của sứ quân (cố định ở server: Uy danh mở ở cấp 10). */
export const CLAN_MAX_LEVEL = 10

/** Giới hạn kiểm của server cho khoá `clan_core`. */
export const CLAN_CORE_LIMITS = {
  createFeeMax: 1_000_000,
  xuMax: 1_000_000_000_000,
  upkeepMax: 1_000_000_000,
  capacityMax: 255,
  donateXuMax: 1_000_000_000,
  roleMax: 50,
  weekMax: 1_000_000,
  goalMax: 1_000_000_000,
  applicationsPlayerMax: 20,
  applicationsClanMax: 200,
  inviteSecondsMin: 10,
  inviteSecondsMax: 600,
} as const

/** Mặc định của server (= world.toml): đúng các số trước khi có khoá này. */
export const CLAN_CORE_DEFAULT: ClanCore = {
  create_fee: 500,
  create_level: 30,
  prestige_need: [1000, 4000, 9500, 18000, 29500, 45000, 65000, 90000, 120000],
  upgrade_cost: [50000, 100000, 150000, 250000, 350000, 500000, 700000, 1000000, 1500000],
  upkeep: [0, 10000, 15000, 20000, 25000, 30000, 35000, 40000, 45000, 50000],
  capacity: [20, 25, 30, 35, 40, 45, 50, 55, 60, 65],
  donate_min: 1000,
  xu_per_merit: 200,
  donate_merit_week: 50,
  strategists_max: 2,
  commanders_max: 4,
  elite_merit: 30,
  win_prestige_week: 100,
  goal_wins: 500,
  goal_activity: 1000,
  goal_prestige: 300,
  applications_per_player: 5,
  applications_per_clan: 50,
  invite_seconds: 60,
}

/** Một dòng của bảng theo cấp: cấp `level`, quân số, duy trì; Thanh thế và Quân lương để lên cấp kế (cấp 10 thì không có). */
export interface LevelRow {
  level: number
  capacity: number
  upkeep: number
  prestige?: number
  cost?: number
}

/** Bốn bảng của `clan_core` thành một bảng, mỗi dòng một cấp 1…10. */
export function levelRows(r: ClanCore): LevelRow[] {
  return Array.from({ length: CLAN_MAX_LEVEL }, (_, i) => ({
    level: i + 1,
    capacity: r.capacity[i] ?? 0,
    upkeep: r.upkeep[i] ?? 0,
    prestige: i < CLAN_MAX_LEVEL - 1 ? (r.prestige_need[i] ?? 0) : undefined,
    cost: i < CLAN_MAX_LEVEL - 1 ? (r.upgrade_cost[i] ?? 0) : undefined,
  }))
}

const between = (v: unknown, lo: number, hi: number) => typeof v === 'number' && Number.isInteger(v) && v >= lo && v <= hi

/** Kiểm một bảng như server: đúng `len` ô, mỗi ô `min…max`, `rising` thì không giảm dần. */
function tableProblems(out: string[], what: string, v: number[], len: number, min: number, max: number, rising: boolean) {
  if (v.length !== len) {
    out.push(`clan_core: ${what} cần đúng ${len} số (đang có ${v.length})`)
    return
  }
  const i = v.findIndex((n) => !between(n, min, max))
  if (i >= 0) out.push(`clan_core: ${what} ô ${i + 1} phải từ ${min} đến ${max} (đang là ${v[i]})`)
  if (rising) {
    const j = v.findIndex((n, k) => k > 0 && n < v[k - 1])
    if (j > 0) out.push(`clan_core: ${what} không được giảm dần (ô ${j} là ${v[j - 1]}, ô ${j + 1} là ${v[j]})`)
  }
}

/** Như `clan::base::problems` của server (dạng câu giống hệt); `maxLevel` là cấp tối đa của nhân vật (bảng EXP). */
export function clanCoreProblems(r: ClanCore, maxLevel: number): string[] {
  const L = CLAN_CORE_LIMITS
  const out: string[] = []
  if (!between(r.create_fee, 0, L.createFeeMax)) out.push(`clan_core: create_fee tối đa ${L.createFeeMax} Ken`)
  if (!between(r.create_level, 1, maxLevel)) out.push(`clan_core: create_level phải từ 1 đến ${maxLevel} (cấp tối đa)`)
  tableProblems(out, 'prestige_need', r.prestige_need, CLAN_MAX_LEVEL - 1, 1, L.xuMax, true)
  tableProblems(out, 'upgrade_cost', r.upgrade_cost, CLAN_MAX_LEVEL - 1, 0, L.xuMax, false)
  tableProblems(out, 'upkeep', r.upkeep, CLAN_MAX_LEVEL, 0, L.upkeepMax, false)
  tableProblems(out, 'capacity', r.capacity, CLAN_MAX_LEVEL, 1, L.capacityMax, true)
  for (const k of ['donate_min', 'xu_per_merit'] as const) {
    if (!between(r[k], 1, L.donateXuMax)) out.push(`clan_core: ${k} phải từ 1 đến ${L.donateXuMax}`)
  }
  for (const k of ['strategists_max', 'commanders_max'] as const) {
    if (!between(r[k], 0, L.roleMax)) out.push(`clan_core: ${k} tối đa ${L.roleMax}`)
  }
  for (const k of ['elite_merit', 'win_prestige_week'] as const) {
    if (!between(r[k], 0, L.weekMax)) out.push(`clan_core: ${k} tối đa ${L.weekMax}`)
  }
  for (const k of ['goal_wins', 'goal_activity'] as const) {
    if (!between(r[k], 1, L.goalMax)) out.push(`clan_core: ${k} phải từ 1 đến ${L.goalMax}`)
  }
  if (!between(r.goal_prestige, 0, L.goalMax)) out.push(`clan_core: goal_prestige tối đa ${L.goalMax}`)
  if (!between(r.applications_per_player, 1, L.applicationsPlayerMax)) out.push(`clan_core: applications_per_player phải từ 1 đến ${L.applicationsPlayerMax}`)
  if (!between(r.applications_per_clan, 1, L.applicationsClanMax)) out.push(`clan_core: applications_per_clan phải từ 1 đến ${L.applicationsClanMax}`)
  if (!between(r.invite_seconds, L.inviteSecondsMin, L.inviteSecondsMax)) out.push(`clan_core: invite_seconds phải từ ${L.inviteSecondsMin} đến ${L.inviteSecondsMax}`)
  return out
}

/** Ô của bảng theo cấp đang sai (giảm dần so với cấp trước): để tô đỏ ô đó trên trang. */
export function fallsAt(v: number[], i: number): boolean {
  return i > 0 && v[i] < v[i - 1]
}

/** Xu góp để đủ quân công tối đa trong tuần; góp mỗi lần ít nhất `donate_min`. */
export function xuForWeeklyMerit(r: Pick<ClanCore, 'xu_per_merit' | 'donate_merit_week' | 'donate_min'>): number {
  return Math.max(r.donate_min, r.xu_per_merit * r.donate_merit_week)
}
