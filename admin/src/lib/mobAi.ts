import type { AiWeights, MobAiRules } from '@/types/rules'

/** `max_level` của bậc cuối: "trở lên" (server: bậc cuối cũng nhận mọi quái cấp cao hơn). */
export const LEVEL_TOP = 65535
/**
 * Cấp quái tối đa nhập được ở màn Quái: server không chặn (cấp quái là u16), quái M30/M31 đã tới 228; 999 để chặn gõ nhầm thừa
 * chữ số.
 */
export const MOB_LEVEL_MAX = 999
/** Đầu trên giả định khi tách bậc cuối ("trở lên") của Độ khôn quái: tách đôi khoảng (từ, mốc này). */
const TIER_SPLIT_TOP = 150

/** Khoảng cấp của bậc `i`: từ (bậc trước + 1) tới `max_level`; bậc cuối là "trở lên". */
export function tierRange(r: MobAiRules, i: number): { from: number; to: number | null } {
  const from = i === 0 ? 1 : r.tiers[i - 1].max_level + 1
  const to = i === r.tiers.length - 1 ? null : r.tiers[i].max_level
  return { from, to }
}

export function tierLabel(r: MobAiRules, i: number): string {
  const { from, to } = tierRange(r, i)
  return to == null ? `Cấp ${from} trở lên` : from === to ? `Cấp ${from}` : `Cấp ${from}–${to}`
}

/** Bậc của một quái thường cấp `level`: bậc đầu có `max_level` ≥ cấp, không có thì bậc cuối (như `Catalog::mob_ai`). */
export function tierOf(r: MobAiRules, level: number): number {
  const i = r.tiers.findIndex((t) => level <= t.max_level)
  return i < 0 ? r.tiers.length - 1 : i
}

/**
 * Tính cách để thanh % nhân lên (`POST /config/mob-ai/weights`): luôn lấy từ bản mặc định world.toml (`def`), boss theo boss mặc
 * định, quái thường theo bậc mặc định chứa cấp `level`. Không lấy từ số đang có: kéo về 0% thì số đó toàn 0 (hết tính cách, kéo
 * lên lại vẫn 0), kéo trên ~80% thì server đã thay bằng bộ chấm đều (kéo về thấp không lấy lại tính cách cũ).
 */
export function personalityOf(def: MobAiRules, level: number | 'boss'): AiWeights {
  return level === 'boss' ? def.boss : def.tiers[tierOf(def, level)].ai
}

/** Lỗi theo bậc (chỉ số bậc → câu), như `check_battle` của server: phải có bậc, `max_level` tăng dần, ≥ 1. */
export function mobAiErrors(r: MobAiRules): Record<number, string> {
  const out: Record<number, string> = {}
  r.tiers.forEach((t, i) => {
    if (!Number.isInteger(t.max_level) || t.max_level < 1 || t.max_level > LEVEL_TOP) out[i] = `Tới cấp cần 1–${LEVEL_TOP}`
    else if (i > 0 && t.max_level <= r.tiers[i - 1].max_level) out[i] = `Tới cấp phải lớn hơn bậc trước (${r.tiers[i - 1].max_level})`
  })
  return out
}

export function mobAiProblems(r: MobAiRules): string[] {
  const bad = !r.tiers.length || Object.keys(mobAiErrors(r)).length > 0
  return bad ? ['ai_tier: phải có ít nhất một bậc, max_level tăng dần'] : []
}

/**
 * Thêm một bậc ngay trước bậc `i` (tách đôi khoảng cấp của nó), chép trọng số của bậc đó. Bậc chỉ còn một cấp thì không
 * tách được: trả `false`.
 */
export function splitTier(r: MobAiRules, i: number): boolean {
  const { from } = tierRange(r, i)
  const to = i === r.tiers.length - 1 ? Math.max(from + 1, TIER_SPLIT_TOP) : r.tiers[i].max_level
  if (to <= from) return false
  const mid = Math.floor((from + to) / 2)
  r.tiers.splice(i, 0, { max_level: mid, ai: structuredClone(r.tiers[i].ai) })
  return true
}

/** Bỏ bậc `i`: quái của nó sang bậc sau (bỏ bậc cuối thì bậc trước thành "trở lên"). Còn một bậc thì không bỏ. */
export function removeTier(r: MobAiRules, i: number): boolean {
  if (r.tiers.length <= 1) return false
  r.tiers.splice(i, 1)
  r.tiers[r.tiers.length - 1].max_level = LEVEL_TOP
  return true
}

/** Cùng một bộ trọng số (so số). */
export function sameAi(a?: AiWeights | null, b?: AiWeights | null): boolean {
  return JSON.stringify(a ?? null) === JSON.stringify(b ?? null)
}

// Dữ liệu mẫu (`npm run sample`, không có server): độ khôn ước theo `extra_turn`, khớp `match3::smartness` của các bậc mặc
// định trong vài điểm %. Server thật tính trên bàn mẫu.
const SAMPLE_SCALE = 2.92

export function sampleSmartness(w: AiWeights): number {
  const x = Math.max(0, w.extra_turn)
  return Math.round((1 - Math.exp(-x / SAMPLE_SCALE)) * 1000) / 10
}

export function sampleWeights(base: AiWeights, smart: number): { ai: AiWeights; smart: number } {
  const target = Math.min(Math.max(smart, 0), 99) / 100
  const want = -SAMPLE_SCALE * Math.log(1 - target)
  const k = base.extra_turn > 0 ? want / base.extra_turn : 0
  const r = (v: number) => Math.round(v * k * 1000) / 1000
  const ai: AiWeights = {
    piece: base.piece.map(r) as AiWeights['piece'],
    cascade: r(base.cascade),
    extra_turn: r(base.extra_turn),
    first_found: r(base.first_found),
  }
  return { ai, smart: sampleSmartness(ai) }
}
