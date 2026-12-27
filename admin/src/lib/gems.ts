// Bảo thạch (`smith.gem`, game-server crates/core/src/smith/gem.rs): mặc định, giới hạn và câu lỗi chép theo server; server
// mới là chốt chặn thật. Hàm thuần, không đụng React (test: src/lib/gems.test.ts).
import type { GemRules, Item, SmithRules } from '@/types'

/** Mười loại đá theo mã loại 1..10 (`GemKind`): tên loại như tên vật phẩm "Bảo Thạch …", chỉ số cộng như server gọi. */
export const GEM_KINDS = [
  { id: 1, name: 'Cường Lực', stat: 'Cường lực' },
  { id: 2, name: 'Thân Pháp', stat: 'Thân pháp' },
  { id: 3, name: 'Nội Lực', stat: 'Nội lực' },
  { id: 4, name: 'Thể Lực', stat: 'Thể lực' },
  { id: 5, name: 'Tấn Công', stat: 'Tấn công' },
  { id: 6, name: 'Phòng Thủ', stat: 'Phòng thủ' },
  { id: 7, name: 'Sinh Lực', stat: 'Sinh lực' },
  { id: 8, name: 'Chí Mạng', stat: 'Chí mạng' },
  { id: 9, name: 'Né Tránh', stat: 'Né tránh' },
  { id: 10, name: 'Chính Xác', stat: 'Chính xác' },
] as const

/**
 * Giới hạn của server: `GEM_KINDS`, `GEM_LEVEL_LIMIT` (4 bit), `HOLES_MAX`, `STARS_MAX`, `GEAR_STEP_SLOTS` (số búa / Đá Tăng Sao
 * một bước: app có 12 ô, phải đặt vào ô mới làm được), `FEE_MAX`, chỉ số đá tối đa.
 */
export const GEM_LIMITS = {
  kinds: 10,
  levelMax: 15,
  holesMax: 6,
  starsMax: 10,
  stepCountMax: 12,
  feeMax: 1_000_000_000,
  statMax: 100_000,
} as const

/** Mã bảo thạch loại 1 khi chưa đọc được cấu hình (`items.gem_first` mặc định). */
export const GEM_FIRST = 900

/** `GemRules::default()` của server, cũng là `[smith.gem]` của world.toml (docs/remake/bao-thach-impl.md mục 1). */
export const GEM_DEFAULT: GemRules = (() => {
  const potential = [1, 2, 4, 6, 9, 12]
  const flat = [2, 4, 6, 9, 13, 18]
  const rare = [1, 1, 2, 3, 4, 6]
  const craft = (n: number, fee: number) => ({ blood: n, gold: n, fee })
  const hole = (count: number, fee: number) => ({ item: 910, count, fee })
  const star = (count: number, fee: number) => ({ count, fee, pct: 1 })
  return {
    max_level: 6,
    allow_same_kind: true,
    stats: [potential, potential, potential, potential, flat, flat, [20, 40, 70, 110, 160, 220], rare, rare, rare].map((r) => [...r]),
    craft: [craft(1, 5_000), craft(4, 20_000), craft(16, 60_000), craft(64, 200_000), craft(256, 600_000), craft(1024, 1_500_000)],
    craft_weights: Array(10).fill(1),
    holes: [hole(1, 10_000), hole(2, 30_000), hole(3, 60_000), hole(4, 120_000), hole(5, 250_000), { item: 911, count: 1, fee: 500_000 }],
    inlay_fee: [2_000, 5_000, 15_000, 40_000, 100_000, 250_000],
    unsocket_kim: [1, 2, 3, 4, 5, 6],
    stars: [
      star(1, 10_000),
      star(1, 20_000),
      star(2, 40_000),
      star(2, 60_000),
      star(3, 90_000),
      star(3, 130_000),
      star(4, 180_000),
      star(5, 250_000),
      star(6, 350_000),
      star(8, 500_000),
    ],
    fuse_rates: [50, 75, 100],
    items: { gem_first: 900, hammer: 910, hammer_top: 911, star_stone: 912, blood: 10, gold: 9 },
  }
})()

/** Luật đang sửa: `smith.gem`, không có thì mặc định (server làm đúng như vậy, `SmithRules::gem`). */
export function gemOf(s: Pick<SmithRules, 'gem'>): GemRules {
  return s.gem ?? GEM_DEFAULT
}

/** Bản sao sâu của mặc định (để gán vào nháp rồi sửa). */
export function gemDefault(): GemRules {
  return structuredClone(GEM_DEFAULT)
}

/** Đổi số cấp đá: mọi bảng theo cấp (`stats` từng loại, `craft`, `inlay_fee`, `unsocket_kim`) cắt bớt hay thêm cột chép từ cột cuối. */
export function setMaxLevel(g: GemRules, n: number): GemRules {
  const lv = Math.max(1, Math.min(GEM_LIMITS.levelMax, Math.round(n)))
  const fit = <T>(row: T[], blank: T): T[] => {
    const out = row.slice(0, lv)
    while (out.length < lv) out.push(structuredClone(out[out.length - 1] ?? blank))
    return out
  }
  return {
    ...g,
    max_level: lv,
    stats: g.stats.map((r) => fit(r, 1)),
    craft: fit(g.craft, { blood: 1, gold: 1, fee: 0 }),
    inlay_fee: fit(g.inlay_fee, 0),
    unsocket_kim: fit(g.unsocket_kim, 0),
  }
}

/** Lỗi như server khi lưu (`gem_rule_problems`), cùng câu, cùng thứ tự. Vật phẩm có tồn tại không thì server kiểm. */
export function gemProblems(g: GemRules): string[] {
  const out: string[] = []
  const L = GEM_LIMITS
  const lv = g.max_level
  if (lv < 1 || lv > L.levelMax) out.push(`smith: gem.max_level cần 1–${L.levelMax}`)
  if (g.stats.length !== L.kinds || g.stats.some((r) => r.length !== lv))
    out.push(`smith: gem.stats cần ${L.kinds} dòng (loại 1..${L.kinds}), mỗi dòng ${lv} số (cấp 1..${lv})`)
  if (g.stats.flat().some((v) => v > L.statMax)) out.push(`smith: gem.stats mỗi số tối đa ${L.statMax}`)
  for (const [what, n] of [
    ['craft', g.craft.length],
    ['inlay_fee', g.inlay_fee.length],
    ['unsocket_kim', g.unsocket_kim.length],
  ] as const) {
    if (n !== lv) out.push(`smith: gem.${what} cần đúng ${lv} dòng (cấp 1..${lv})`)
  }
  if (g.craft.some((c) => c.blood === 0 || c.gold === 0)) out.push('smith: gem.craft cần blood, gold từ 1')
  if (g.craft_weights.length !== L.kinds || g.craft_weights.every((w) => w === 0))
    out.push(`smith: gem.craft_weights cần ${L.kinds} số, không được toàn 0`)
  if (g.holes.length === 0 || g.holes.length > L.holesMax) out.push(`smith: gem.holes cần 1–${L.holesMax} dòng`)
  if (g.holes.some((h) => h.count < 1 || h.count > L.stepCountMax))
    out.push(`smith: gem.holes cần count 1–${L.stepCountMax} (ô búa của client)`)
  if (g.holes.some((h) => h.item !== g.items.hammer && h.item !== g.items.hammer_top))
    out.push('smith: gem.holes.item chỉ được là Búa Đục Lỗ hay Búa Đục Lỗ Đặc Biệt')
  if (g.stars.length === 0 || g.stars.length > L.starsMax) out.push(`smith: gem.stars cần 1–${L.starsMax} dòng`)
  if (g.stars.some((s) => s.count < 1 || s.count > L.stepCountMax || s.pct > 100))
    out.push(`smith: gem.stars cần count 1–${L.stepCountMax} (ô đá của client), pct 0–100`)
  if (g.fuse_rates.some((r) => r < 1 || r > 100)) out.push('smith: gem.fuse_rates cần 1–100')
  const fees = [...g.craft.map((c) => c.fee), ...g.holes.map((h) => h.fee), ...g.stars.map((s) => s.fee), ...g.inlay_fee, ...g.unsocket_kim]
  if (fees.some((f) => f > L.feeMax)) out.push(`smith: gem phí, Kim tối đa ${L.feeMax}`)
  return out
}

/** Tổng % chỉ số của `stars` sao đầu. */
export function starPercent(g: GemRules, stars: number): number {
  return g.stars.slice(0, stars).reduce((a, s) => a + s.pct, 0)
}

/** Loại đá (1..10) của vật phẩm, hay `null` khi không phải bảo thạch rời. */
export function gemKindOf(itemId: number, gemFirst = GEM_FIRST): number | null {
  const k = itemId - gemFirst + 1
  return k >= 1 && k <= GEM_LIMITS.kinds ? k : null
}

export function isGemItem(itemId: number, gemFirst = GEM_FIRST): boolean {
  return gemKindOf(itemId, gemFirst) != null
}

/** " +5" sau tên món, hay " cấp 3" với bảo thạch rời (cấp đá nằm ở `plus`); 0 thì trống. */
export function plusText(itemId: number, plus: number): string {
  if (!plus) return ''
  return isGemItem(itemId) ? ` cấp ${plus}` : ` +${plus}`
}

/** "Lỗ 2/4": số lỗ đã khảm trên số lỗ đã đục; `null` khi món chưa đục lỗ. */
export function holesText(it: Pick<Item, 'holes' | 'gems'>): string | null {
  return it.holes ? `Lỗ ${it.gems?.length ?? 0}/${it.holes}` : null
}

/** "★3"; `null` khi chưa có sao. */
export function starsText(it: Pick<Item, 'stars'>): string | null {
  return it.stars ? `★${it.stars}` : null
}

/** Tên ngắn của viên đá trên món: "Tấn Công 3" (bỏ chữ "Bảo Thạch" của tên vật phẩm). */
export function gemShortName(g: { kind: number; kindName: string; level: number }): string {
  const name = g.kindName.replace(/^Bảo Thạch\s+/i, '') || GEM_KINDS[g.kind - 1]?.name || `Loại ${g.kind}`
  return `${name} ${g.level}`
}

/** Từng lỗ của món theo thứ tự, lỗ trống là `null` (cho chú thích). */
export function holeList(it: Pick<Item, 'holes' | 'gems'>): (NonNullable<Item['gems']>[number] | null)[] {
  const n = it.holes ?? 0
  return Array.from({ length: n }, (_, h) => it.gems?.find((g) => g.hole === h) ?? null)
}
