import { climbFrom, type ClimbStep } from '@/lib/odds'
import type { SmithRules } from '@/types'
import { STONE_MAX, feeFor, failLevel, plusMaxOf, rateFor, stoneValue, stonesForCap, type GearKind } from './smithMath'

/** Bậc bùa bảo vệ trong world.toml (`charm = N`: dùng được cho lần nâng tới +N), nhỏ trước. */
export const CHARM_TIERS = [8, 12, 14, 16, 18, 20]

export type ClimbOpts = { kind: GearKind; stone: number; careful: boolean; protect: boolean }

/** Kỳ vọng tới một mức +: số lần nâng, số đá (quy ra Đá cấp `stone` của ClimbOpts), Xu khóa, Ken, bùa theo bậc (`CHARM_TIERS`). */
export type ClimbCost = { tries: number; stones: number; fee: number; luong: number; charms: number[] }

/** Đá cho một lần nâng: cấp thấp nhất mà không quá số viên được bỏ vẫn chạm tỉ lệ tối đa (ít dư nhất); không cấp nào đủ thì bỏ tối đa Đá cấp cao nhất. */
export function stonesForStep(s: SmithRules, st: SmithRules['steps'][number], kind: GearKind): { level: number; count: number } {
  for (let k = 1; k <= STONE_MAX; k++) {
    const n = Math.max(1, stonesForCap(s, st, kind, k))
    if (n <= s.upgrade_stones) return { level: k, count: n }
  }
  return { level: STONE_MAX, count: s.upgrade_stones }
}

/**
 * Cách nâng giả định cho mỗi lần: đá theo `stonesForStep` (chạm tỉ lệ tối đa), Cẩn thận nếu bật, bùa ở mọi lần nâng mà
 * thất bại sẽ tụt cấp (bùa tốn cả khi thành công, `smith::plan_upgrade`). Số đá quy ra Đá cấp `stone`.
 */
export function climbSteps(s: SmithRules, o: ClimbOpts): ClimbStep[] {
  return s.steps.slice(0, plusMaxOf(o.kind)).map((st, p) => {
    const use = stonesForStep(s, st, o.kind)
    const value = use.count * stoneValue(use.level)
    const n = value / stoneValue(o.stone)
    const rate = rateFor(s, st, o.kind, value, o.careful) / 100
    const drops = failLevel(p) < p
    const charm = o.protect && drops
    const charms = CHARM_TIERS.map(() => 0)
    if (charm) charms[Math.max(0, CHARM_TIERS.findIndex((t) => t >= p + 1))] = 1
    return {
      rate,
      fail: charm ? p : failLevel(p),
      cost: [1, n, feeFor(st, o.kind), o.careful ? st.luong : 0, ...charms],
    }
  })
}

/** Từ +`from` lên từng +t: chi phí trung bình (null: không lên được với cách nâng này). */
export function climbTable(s: SmithRules, o: ClimbOpts, from: number): { target: number; cost: ClimbCost | null }[] {
  return climbFrom(climbSteps(s, o), from).map((v, i) => ({
    target: from + i + 1,
    cost: v && { tries: v[0], stones: v[1], fee: v[2], luong: v[3], charms: v.slice(4) },
  }))
}
