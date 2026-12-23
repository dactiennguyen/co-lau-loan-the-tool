// Nhóm vật phẩm (khoá `item_groups`, `[[item_group]]` của world.toml): giới hạn và chỗ dùng chép theo server
// (`core::ground::item_groups_problems`, `item_group_uses`); server mới là chốt chặn thật.
import type { DropBand, ItemGroup } from '@/types'

/** Giới hạn kiểm của server. */
export const ITEM_GROUP_LIMITS = {
  keyMax: 40,
  nameMax: 100,
  groupsMax: 200,
  itemsMax: 100,
} as const

const KEY_RE = /^[a-z0-9_]+$/

/** Lỗi của mã nhóm (chữ thường không dấu, số, `_`; không rỗng; không trùng `others`). */
export function keyError(key: string, others: readonly string[]): string | undefined {
  if (!key) return 'Mã không được để trống'
  if (key.length > ITEM_GROUP_LIMITS.keyMax || !KEY_RE.test(key)) return `Chỉ chữ thường không dấu, số, dấu _ (tối đa ${ITEM_GROUP_LIMITS.keyMax} ký tự)`
  if (others.includes(key)) return 'Mã đã có'
  return undefined
}

/** "Nguyên liệu Bậc 1" thành "nguyen_lieu_bac_1": gợi ý mã từ tên. */
export function keyFromName(name: string): string {
  return name
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'D')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '_')
    .replace(/^_+|_+$/g, '')
    .slice(0, ITEM_GROUP_LIMITS.keyMax)
}

/** Một bảng rơi theo cấp có tên để báo chỗ dùng (`drop_band`, `luyen_nguc.drop_bands`). */
export type NamedBands = { name: string; bands: readonly DropBand[] }

/** Mã nhóm → các chỗ trỏ tới (`drop_band 21–30 rương 1`), như `ground::item_group_uses`. */
export function itemGroupUses(tables: readonly NamedBands[]): Map<string, string[]> {
  const out = new Map<string, string[]>()
  for (const { name, bands } of tables)
    for (const b of bands)
      (b.chests ?? []).forEach((c, ci) => {
        for (const g of c.groups) {
          if (!g.item_group) continue
          const at = `${name} ${b.min_level}–${b.max_level} rương ${ci + 1}`
          const places = out.get(g.item_group) ?? []
          if (!places.includes(at)) places.push(at)
          out.set(g.item_group, places)
        }
      })
  return out
}

/** Lỗi như `problems` của server: từng nhóm (`item_group <mã>: …`) và nhóm đang được dùng mà danh sách mới không có. */
export function itemGroupsProblems(list: readonly ItemGroup[], known: (id: number) => boolean, uses: Map<string, string[]>): string[] {
  const L = ITEM_GROUP_LIMITS
  const out: string[] = []
  for (const [key, places] of uses)
    if (!list.some((g) => g.key === key)) out.push(`item_groups: nhóm ${key} đang được dùng ở ${places.join(', ')}; không bỏ hay đổi mã được (đổi bảng rơi sang nhóm khác trước)`)
  if (list.length > L.groupsMax) out.push(`item_group: tối đa ${L.groupsMax} nhóm`)
  const seen = new Set<string>()
  for (const g of list) {
    const at = `item_group ${g.key}`
    if (!g.key || seen.has(g.key)) out.push(`${at}: mã nhóm rỗng hay trùng`)
    seen.add(g.key)
    if (g.key.length > L.keyMax || !KEY_RE.test(g.key)) out.push(`${at}: mã chỉ gồm chữ thường không dấu, số, dấu _ (tối đa ${L.keyMax} ký tự)`)
    if (!g.name.trim()) out.push(`${at}: tên nhóm rỗng`)
    if ([...g.name].length > L.nameMax) out.push(`${at}: tên dài ${[...g.name].length} ký tự, tối đa ${L.nameMax}`)
    if (!g.items.length) out.push(`${at}: không có món nào`)
    if (g.items.length > L.itemsMax) out.push(`${at}: tối đa ${L.itemsMax} món`)
    for (const id of g.items) if (!known(id)) out.push(`${at}: vật phẩm ${id} không có`)
  }
  return out
}

/** Phần của từng món trong nhóm (mã lặp lại là nhiều phần hơn): `[{ id, n, share }]` theo thứ tự xuất hiện đầu tiên. */
export function itemShares(items: readonly number[]): { id: number; n: number; share: number }[] {
  const counts = new Map<number, number>()
  for (const id of items) counts.set(id, (counts.get(id) ?? 0) + 1)
  return [...counts].map(([id, n]) => ({ id, n, share: n / items.length }))
}
