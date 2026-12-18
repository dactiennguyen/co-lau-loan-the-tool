/**
 * Bảng rơi kiểu rương (`ground::DropChest`, docs/rules/drops.md#rương-rơi), hàm thuần (test: src/lib/dropChests.test.ts;
 * không import `@/` để chạy được trong `node --test`).
 *
 * Mỗi nhóm cấp có vài rương. Mỗi trận thắng mỗi rương bốc `chance` một lần; ra thì bốc đúng một nhóm theo `weight` (so
 * với tổng `weight` các nhóm của rương), rồi một món trong nhóm (đều, hay theo phần từng món khi có `entries`). Một
 * trận rơi tối đa bằng số rương.
 */

/** Dòng kiểu cũ (`DropRoll`), đủ để đổi sang rương. */
export type RollLike = {
  chance: number
  items: readonly number[]
  gear_level?: number
  min: number
  max: number
  quality: number
  unlocked?: number
}

/** Một món có phần, số lượng, phần không khóa riêng (`ChestEntry`). */
export type EntryLike = {
  item: number
  weight: number
  min: number
  max: number
  unlocked?: number
}

/** Nhóm trong rương (`ChestGroup`). */
export type GroupLike = {
  name?: string
  weight: number
  items: number[]
  gear_level?: number
  item_group?: string
  min: number
  max: number
  quality: number
  /** Phần Thường, Hiếm, Quý, Sử Thi riêng của nhóm; có thì thay `quality` và bảng phẩm chất theo cấp quái. */
  qualities?: number[]
  unlocked?: number
  /** Có thì không dùng `items`, `gear_level`, `item_group`, `min`, `max`, `unlocked` của nhóm. */
  entries?: EntryLike[]
}

export type ChestLike = { name?: string; chance: number; groups: GroupLike[] }

/** Nhóm vật phẩm đặt tên (`GET /items/groups`). */
export type ItemGroupLike = {
  key: string
  name: string
  items: readonly number[]
}

/** 40 Xu, 41 Xu khóa, 42 Ken. */
const MONEY = new Set([40, 41, 42])
const XU_KHOA = 41

const round = (v: number, digits: number) => Math.round(v * 10 ** digits) / 10 ** digits

/** Phần (cộng thành 1) của từng nhóm trong rương; phần âm tính 0. Tổng 0 thì rỗng: rương không ra gì (như server). */
export function groupShares(c: Pick<ChestLike, 'groups'>): number[] {
  const total = c.groups.reduce((a, g) => a + Math.max(0, g.weight), 0)
  return total > 0 ? c.groups.map((g) => Math.max(0, g.weight) / total) : []
}

/**
 * Phần mới (tính bằng %, cộng thành 100) khi kéo món `i` tới `share` (0..1), như `rebalanceWeights` của admin ola: kéo
 * lên thì lấy dần từ món đang lớn nhất (hết thì sang món lớn kế), kéo xuống thì phần thừa dồn cho món lớn nhất; các món
 * nhỏ (hiếm) không bị co giãn theo. Không đủ để lấy thì món kéo dừng ở mức lấy được. Một món thì luôn 100. Làm tròn 4 số
 * lẻ (món 0,001% vẫn giữ được), sai số dồn vào món đang kéo.
 */
export function setShare(weights: readonly number[], i: number, share: number): number[] {
  if (weights.length <= 1) return weights.map(() => 100)
  const total = weights.reduce((a, w) => a + Math.max(0, w), 0)
  const out = weights.map((w) => (total > 0 ? (Math.max(0, w) / total) * 100 : 100 / weights.length))
  const target = Math.min(100, Math.max(0, share * 100))
  const ranked = out
    .map((w, j) => ({ w, j }))
    .filter((x) => x.j !== i)
    .sort((a, b) => b.w - a.w || a.j - b.j)
  let diff = target - out[i]
  out[i] = target
  if (diff > 0) {
    for (const { j } of ranked) {
      if (diff <= 1e-9) break
      const take = Math.min(out[j], diff)
      out[j] -= take
      diff -= take
    }
    out[i] -= Math.max(0, diff)
  } else if (diff < 0) out[ranked[0].j] -= diff
  const r = out.map((w, j) => (j === i ? 0 : round(w, 4)))
  r[i] = round(100 - r.reduce((a, w) => a + w, 0), 4)
  return r.map((w) => Math.max(0, w))
}

/**
 * Món của nhóm danh sách (không phải nhóm vật phẩm hay trang bị theo cấp) dạng `entries`: `entries` nếu có, không thì
 * gộp `items` (mã lặp lại = nhiều phần) với số lượng, phần không khóa của nhóm (tiền không có không khóa). Cách bốc y như cũ.
 */
export function entriesOf(g: GroupLike): EntryLike[] {
  if (g.entries?.length) return g.entries
  const out: EntryLike[] = []
  for (const id of g.items) {
    const e = out.find((x) => x.item === id)
    if (e) e.weight += 1
    else
      out.push({
        item: id,
        weight: 1,
        min: g.min,
        max: g.max,
        ...(g.unlocked && !MONEY.has(id) ? { unlocked: g.unlocked } : {}),
      })
  }
  return out
}

/**
 * % không khóa chung của các món không phải tiền trong danh sách: số đó khi mọi món bằng nhau (không đặt = 0), `null` khi
 * các món khác nhau, `undefined` khi không có món nào ngoài tiền (tiền không có khóa hay không khóa).
 */
export function sharedUnlocked(entries: readonly EntryLike[]): number | null | undefined {
  const xs = entries.filter((e) => !MONEY.has(e.item)).map((e) => e.unlocked ?? 0)
  if (!xs.length) return undefined
  return xs.every((x) => x === xs[0]) ? xs[0] : null
}

/** Đặt cùng % không khóa (0..1) cho mọi món không phải tiền; 0 thì bỏ trường như server ghi, tiền luôn bỏ. */
export function setUnlockedAll(entries: EntryLike[], v: number): void {
  for (const e of entries) {
    if (v > 0 && !MONEY.has(e.item)) e.unlocked = v
    else delete e.unlocked
  }
}

/** Thang của phần phẩm chất `qualities` khi admin tạo mới: phần vạn (100% = 10 000), như các vòng tròn % khác. */
export const QUALITY_SCALE = 10_000

/** Bật "Theo %" cho nhóm: `qualities` bắt đầu 100% ở phẩm chất đang chọn (`quality`), nên tỉ lệ ra chưa đổi. */
export function startQualities(g: GroupLike): void {
  const q = Math.min(Math.max(g.quality, 0), 3)
  g.qualities = [0, 1, 2, 3].map((i) => (i === q ? QUALITY_SCALE : 0))
}

/** Tắt "Theo %": về một phẩm chất là phẩm chất có phần lớn nhất, bỏ `qualities`. */
export function stopQualities(g: GroupLike): void {
  if (g.qualities?.length) g.quality = g.qualities.indexOf(Math.max(...g.qualities))
  delete g.qualities
}

/** Đặt món của nhóm thành `entries` (bỏ `items`, `gear_level`, `item_group`, `unlocked` của nhóm). */
export function setEntries(g: GroupLike, entries: EntryLike[]): void {
  g.entries = entries
  g.items = []
  delete g.gear_level
  delete g.item_group
  delete g.unlocked
}

/** Từng món của nhóm và phần (cộng thành 1) của nó trong nhóm, như `ChestGroup::outcomes` của server. */
export function groupOutcomes(g: GroupLike, groups: readonly ItemGroupLike[], gearOf: (level: number) => number[]): { id: number; share: number }[] {
  if (g.entries?.length) {
    const total = g.entries.reduce((a, e) => a + Math.max(0, e.weight), 0)
    return total > 0 ? g.entries.filter((e) => e.weight > 0).map((e) => ({ id: e.item, share: e.weight / total })) : []
  }
  const pool = groupPool(g, groups, gearOf)
  const counts = new Map<number, number>()
  for (const id of pool) counts.set(id, (counts.get(id) ?? 0) + 1)
  return [...counts].map(([id, n]) => ({ id, share: n / pool.length }))
}

/** Mọi món nhóm có thể ra như server (`ChestGroup::pool`): `entries`, nhóm vật phẩm, trang bị theo cấp (`gearOf`), hay `items`. */
export function groupPool(g: GroupLike, groups: readonly ItemGroupLike[], gearOf: (level: number) => number[]): number[] {
  if (g.entries?.length) return g.entries.map((e) => e.item)
  if (g.item_group != null) return [...(groups.find((x) => x.key === g.item_group)?.items ?? [])]
  if (g.gear_level != null) return gearOf(g.gear_level)
  return [...g.items]
}

/**
 * Tỉ lệ ra của rương và phần (cộng thành 1) của từng nhóm sau % sự kiện (`dropPercent`, chặn 100%) và % Luyện Ngục
 * (`floorPercent`), như `ground::chest_odds` (không tính quyền lợi "Đá rơi 25%"). Rương chỉ có Xu khóa không nhân % sự
 * kiện; rương có cả nhóm chỉ Xu khóa và nhóm khác thì % sự kiện chỉ nhân phần trận ra các nhóm khác (nhóm Xu khóa giữ
 * xác suất mỗi trận, chạm 100% thì các nhóm khác nhường). `pools`: món của từng nhóm (`groupPool`).
 */
export function chestOdds(c: ChestLike, pools: number[][], dropPercent = 100, floorPercent = 100): { chance: number; shares: number[] } {
  const shares = groupShares(c)
  if (!shares.length) return { chance: 0, shares }
  // Nhóm chỉ Xu khóa: có món và mọi món là Xu khóa (nhóm vật phẩm chưa tải món thì không tính).
  const xk = pools.map((p) => (p ?? []).length > 0 && p.every((id) => id === XU_KHOA))
  const xkOnly = shares.every((s, i) => !(s > 0) || xk[i])
  const xkShare = shares.reduce((a, s, i) => (xk[i] ? a + s : a), 0)
  let v = c.chance
  if (dropPercent !== 100 && !xkOnly && xkShare > 0 && c.chance > 0) {
    const pXk = c.chance * xkShare
    v = Math.min(1, pXk + Math.min(1, (c.chance * (1 - xkShare) * dropPercent) / 100))
    const other = (v - pXk) / (1 - xkShare)
    shares.forEach((s, i) => (shares[i] = (s * (xk[i] ? c.chance : other)) / v))
  } else if (dropPercent !== 100 && !xkOnly) v = Math.min(1, (v * dropPercent) / 100)
  if (floorPercent !== 100) v = Math.min(1, (v * floorPercent) / 100)
  return { chance: v, shares }
}

/** Tỉ lệ ra của rương sau % sự kiện và % Luyện Ngục (`chestOdds`). */
export const chestChance = (c: ChestLike, pools: number[][], dropPercent = 100, floorPercent = 100): number => chestOdds(c, pools, dropPercent, floorPercent).chance

/** Tóm tắt một nhóm cấp kiểu rương: trung bình số món mỗi trận và phần trận không ra món nào (đều không tính tiền), phần trận không ra gì. */
export type ChestSummary = {
  perFight: number
  noItem: number
  nothing: number
}

export function chestSummary(chests: { chance: number; shares: number[]; money: boolean[] }[]): ChestSummary {
  let perFight = 0
  let noItem = 1
  let nothing = 1
  for (const c of chests) {
    if (!c.shares.length) continue
    perFight += c.shares.reduce((a, s, i) => (c.money[i] ? a : a + c.chance * s), 0)
    nothing *= 1 - c.chance
    const item = c.shares.reduce((a, s, i) => (c.money[i] ? a : a + s), 0)
    noItem *= 1 - c.chance * item
  }
  return { perFight, noItem, nothing }
}

/** Dòng chỉ ra tiền (Xu, Xu khóa, Ken). */
export const moneyOnly = (items: readonly number[]) => items.length > 0 && items.every((id) => MONEY.has(id))

/** Nhóm vật phẩm có đúng các mã này (cùng thứ tự, cùng số lần lặp), hay `null`. */
export function matchGroup(items: readonly number[], groups: readonly ItemGroupLike[]): ItemGroupLike | null {
  return groups.find((g) => g.items.length === items.length && g.items.every((id, i) => id === items[i])) ?? null
}

/**
 * Đổi các dòng kiểu cũ (bốc độc lập) sang hai rương: Rương đồ (mọi dòng có món không phải tiền) và Rương tiền (dòng chỉ
 * ra tiền). Mỗi rương: ra = 1 − tích (1 − tỉ lệ) các dòng gộp vào (phần trận rương không ra gì giữ y như cũ), mỗi dòng
 * thành một nhóm với `weight` = tỉ lệ cũ (%), nên dòng hay ra hơn vẫn ra nhiều hơn trong rương. Trận ra nhiều dòng cùng
 * lúc nay chỉ còn một món mỗi rương. Dòng có tỉ lệ 0 hay không có món thì bỏ. Dòng đúng một nhóm vật phẩm thì trỏ tới
 * nhóm đó (`item_group`). Cùng luật với `chest()` của `game-server/tools/items-from-data.py`.
 */
export function toChests(rolls: readonly RollLike[], nameOf: (r: RollLike) => string, groups: readonly ItemGroupLike[] = []): ChestLike[] {
  const used = rolls.filter((r) => r.chance > 0 && (r.items.length > 0 || r.gear_level != null))
  const make = (name: string, rows: RollLike[]): ChestLike | null => {
    if (!rows.length) return null
    const none = rows.reduce((p, r) => p * (1 - Math.min(1, r.chance)), 1)
    return {
      name,
      chance: round(1 - none, 4),
      groups: rows.map((r) => {
        const g: GroupLike = {
          name: nameOf(r),
          weight: round(Math.min(1, r.chance) * 100, 2),
          items: [...r.items],
          min: r.min,
          max: r.max,
          quality: r.quality,
        }
        const named = r.gear_level == null ? matchGroup(r.items, groups) : null
        if (r.gear_level != null) {
          g.items = []
          g.gear_level = r.gear_level
        } else if (named) {
          g.items = []
          g.item_group = named.key
        }
        if (r.unlocked) g.unlocked = r.unlocked
        return g
      }),
    }
  }
  const money = used.filter((r) => r.gear_level == null && moneyOnly(r.items))
  const things = used.filter((r) => !money.includes(r))
  return [make('Rương đồ', things), make('Rương tiền', money)].filter((c): c is ChestLike => c != null)
}

/** Một miếng của biểu đồ tròn. */
export type Slice = { key: string; name: string; value: number; group: number }

/**
 * Hai vòng của biểu đồ một rương (giá trị là xác suất mỗi trận, cộng thành 1): vòng trong "Tạch" rồi từng nhóm; vòng
 * ngoài "Tạch" rồi từng món của mỗi nhóm theo `groupOutcomes` (món nhiều phần to hơn). `group` = chỉ số nhóm, −1 là Tạch.
 */
export function donut(
  chance: number,
  shares: number[],
  outcomes: { id: number; share: number }[][],
  groupName: (i: number) => string,
  itemName: (id: number) => string,
): { inner: Slice[]; outer: Slice[] } {
  const miss = Math.max(0, 1 - chance)
  const inner: Slice[] = [{ key: 'miss', name: 'Tạch', value: miss, group: -1 }]
  const outer: Slice[] = [{ key: 'miss', name: 'Tạch', value: miss, group: -1 }]
  shares.forEach((s, i) => {
    const p = chance * s
    if (!(p > 0)) return
    inner.push({ key: `g${i}`, name: groupName(i), value: p, group: i })
    for (const o of outcomes[i] ?? [])
      outer.push({
        key: `g${i}-${o.id}`,
        name: itemName(o.id),
        value: p * o.share,
        group: i,
      })
  })
  return { inner, outer }
}
