/**
 * Đọc một dòng của Bảng rơi theo cấp cho dễ hiểu (hàm thuần, test: src/lib/dropGroups.test.ts; không import `@/` để chạy
 * được trong `node --test`).
 *
 * Server lưu một dòng là danh sách mã `items` và bốc đều một mã: mã lặp lại là cách cho món đó ra nhiều hơn (`[411, 411,
 * 412]` = Đá cấp 1 hai phần, Đá cấp 2 một phần). Admin hiện thành "món: số phần = %" và ghi lại đúng dạng lặp mã đó.
 * Dòng trang bị (30–57 mã cùng một cấp) hiện gọn thành "Trang bị cấp 21".
 *
 * Dòng `gear_level` (08/12 tối) không lưu mã: server bốc trong mọi trang bị thường của cấp đó (`ground::gear_of_level`, cùng
 * luật với `gearOfLevel` dưới đây), nên thêm trang bị cấp đó vào world.toml là món đó tự vào dòng.
 */

/** Một món và số phần của nó trong dòng (số lần mã lặp lại). */
export type Share = { id: number; parts: number }

/** Các món khác nhau theo thứ tự xuất hiện, kèm số lần lặp. */
export function shares(items: number[]): Share[] {
  const out: Share[] = []
  for (const id of items) {
    const s = out.find((x) => x.id === id)
    if (s) s.parts++
    else out.push({ id, parts: 1 })
  }
  return out
}

/** Ngược lại của `shares`: mỗi mã lặp đúng số phần, giữ thứ tự (phần < 1 tính là 1). */
export function expand(list: Share[]): number[] {
  return list.flatMap((s) => Array.from({ length: Math.max(1, Math.floor(s.parts)) }, () => s.id))
}

/** Đổi danh sách món (đã bỏ trùng) mà vẫn giữ số phần của món còn lại; món mới 1 phần. */
export function withItems(items: number[], picked: number[]): number[] {
  const old = shares(items)
  return expand([...new Set(picked)].map((id) => ({ id, parts: old.find((s) => s.id === id)?.parts ?? 1 })))
}

/** Thông tin món cần để nhận nhóm (khớp `ItemDef` của admin). */
export type GearInfo = { id: number; kind: string; level: number; slot?: string | null; rollable: boolean }

const GEAR = 'Trang bị'
/** Ô mặc của trang bị rơi từ quái: cánh và thú cưng không rơi theo bảng này. */
const DROP_SLOTS = new Set(['hat', 'armor', 'weapon', 'ring', 'shoes', 'necklace'])

/** Trang bị thường (không cánh, thú; bốc được chỉ số, tức không phải Luyện Ngục) của một cấp, mã tăng dần. */
export function gearOfLevel(all: GearInfo[], level: number): number[] {
  return all
    .filter((d) => d.kind === GEAR && d.level === level && d.rollable && DROP_SLOTS.has(d.slot ?? ''))
    .map((d) => d.id)
    .sort((a, b) => a - b)
}

/** Các cấp có trang bị thường (1, 21, 51, 101…), tăng dần. */
export function gearLevels(all: GearInfo[]): number[] {
  return [...new Set(all.filter((d) => d.kind === GEAR && d.rollable && DROP_SLOTS.has(d.slot ?? '')).map((d) => d.level))].sort((a, b) => a - b)
}

/**
 * Dòng là "trang bị cấp L": từ 2 món, mọi món là trang bị thường (rơi được, ô mũ/áo/vũ khí/nhẫn/giày/dây chuyền) cùng một
 * cấp và không lặp. Luyện Ngục, cánh, thú không tính. `missing`: trang bị thường cùng cấp chưa có.
 */
export type GearGroup = { level: number; count: number; missing: number[] }

export function gearGroup(items: number[], defs: Map<number, GearInfo>, all: GearInfo[]): GearGroup | null {
  if (items.length < 2 || new Set(items).size !== items.length) return null
  const ds = items.map((id) => defs.get(id))
  if (ds.some((d) => !d || d.kind !== GEAR || !d.rollable || !DROP_SLOTS.has(d.slot ?? ''))) return null
  const level = ds[0]!.level
  if (ds.some((d) => d!.level !== level)) return null
  const have = new Set(items)
  return { level, count: items.length, missing: gearOfLevel(all, level).filter((id) => !have.has(id)) }
}

/** Dòng rơi tối thiểu để biết món bốc đều của nó (`DropRoll` của admin). */
export type PoolRow = { items: readonly number[]; gear_level?: number | null }

/** Món bốc đều của dòng như server (`DropRoll::pool`): `items`, hay trang bị thường cấp `gear_level`. */
export function rollPool(r: PoolRow, all: GearInfo[]): number[] {
  return r.gear_level != null ? gearOfLevel(all, r.gear_level) : [...r.items]
}

/**
 * Dòng danh sách đổi được sang `gear_level` mà server bốc y như cũ: là "trang bị cấp L" và không thiếu món nào cùng cấp
 * (dòng thiếu món mà đổi thì thêm món: vẫn ghi "thiếu N món", không cho đổi). Trả cấp, hay `null`.
 */
export function convertibleLevel(items: number[], defs: Map<number, GearInfo>, all: GearInfo[]): number | null {
  const g = gearGroup(items, defs, all)
  return g && g.missing.length === 0 ? g.level : null
}

/** Trung bình mỗi 100 trận thắng: số lần dòng ra và số cái nhận (số lượng bốc đều trong min..max). */
export function perHundred(chance: number, min: number, max: number): { times: number; qty: number } {
  const times = chance * 100
  return { times, qty: (times * (min + max)) / 2 }
}

/**
 * Phần trận không dòng nào ra: các dòng bốc độc lập nên = tích (1 − tỉ lệ từng dòng). `skip` bỏ dòng (ví dụ dòng tiền);
 * dòng chưa có món nào cũng bỏ, vì server bỏ qua dòng đó (`ground::roll_with`). Dòng `gear_level` (danh sách `items` rỗng)
 * vẫn tính: server kiểm lúc lưu rằng cấp đó có trang bị.
 */
export function noneChance<T extends { chance: number; items?: readonly unknown[]; gear_level?: number | null }>(
  rows: T[],
  skip: (r: T) => boolean = () => false,
): number {
  return rows.reduce((p, r) => (skip(r) || (r.items?.length === 0 && r.gear_level == null) ? p : p * (1 - Math.min(1, Math.max(0, r.chance)))), 1)
}
