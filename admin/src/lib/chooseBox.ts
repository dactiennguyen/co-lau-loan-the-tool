// Hộp chọn loại đồ (`choose` của khoá `open`, docs/rules/open.md#hộp-chọn-loại-đồ): người chơi chọn loại, server bốc món của loại đó.
import type { OpenDef } from '@/types'
import { gearOfLevel, type GearInfo } from './dropGroups.ts'

/** Bật, tắt chọn loại; tắt thì bỏ hẳn khoá như bản mặc định. Bật thì tắt chọn món (server không cho bật cả hai). */
export function setChoose(o: OpenDef, on: boolean) {
  if (on) {
    o.choose = true
    delete o.pick
  } else delete o.choose
}

/** Số quà nhiều nhất của hộp chọn món (`PICK_MAX` của server): cửa sổ trong game 3 hàng 5 ô. */
export const PICK_MAX = 15

/** Mã tiền: quà vào ví, hộp chọn món không cho. */
const MONEY = new Set([40, 42])

/** Bật, tắt chọn món (docs/rules/open.md#hộp-chọn-món); tắt thì bỏ hẳn khoá. Bật thì tắt chọn loại đồ. */
export function setPick(o: OpenDef, on: boolean) {
  if (on) {
    o.pick = true
    delete o.choose
  } else delete o.pick
}

/** Lỗi của hộp chọn món, như `pick_problems` của server; hộp khác thì không có. */
export function pickProblem(o: OpenDef): string | null {
  if (!o.pick) return null
  if (o.choose) return 'chọn món và chọn loại đồ không bật cùng lúc'
  if (o.gifts.length > PICK_MAX) return `hộp chọn món tối đa ${PICK_MAX} quà`
  if (o.gifts.some((g) => g.gear || g.item == null)) return 'hộp chọn món chỉ có quà món, bỏ quà trang bị'
  if (o.gifts.some((g) => MONEY.has(g.item!))) return 'hộp chọn món không cho tiền'
  const ids = o.gifts.map((g) => g.item)
  const dup = ids.find((id, i) => ids.indexOf(id) !== i)
  return dup != null ? `hộp chọn món lặp quà #${dup}` : null
}

/** Lỗi của hộp chọn loại đồ, như `def_problems` của server; hộp thường thì không có. */
export const chooseProblem = (o: OpenDef): string | null =>
  o.choose && !(o.gifts.length === 1 && o.gifts[0].gear) ? 'hộp chọn loại đồ cần đúng một quà, là quà trang bị' : null

/** Loại đồ người chơi thấy trong menu, theo thứ tự nút của game; mã là ô mặc (`EquipSlot`) của server. */
export const GEAR_KINDS = [
  { value: 'hat', label: 'Nón' },
  { value: 'armor', label: 'Áo' },
  { value: 'weapon', label: 'Vũ khí' },
  { value: 'ring', label: 'Nhẫn' },
  { value: 'shoes', label: 'Giày' },
  { value: 'necklace', label: 'Dây chuyền' },
]

/** Hộp chọn loại viết được bằng form gọn: một bảng, mọi món là trang bị thường cùng một cấp. `kinds`: loại có trong bảng. */
export type SimpleBox = { level: number; kinds: string[]; items: number[] }

export function simpleBox(o: OpenDef, all: GearInfo[]): SimpleBox | null {
  const pools = o.choose && o.gifts.length === 1 ? o.gifts[0].gear?.pools : undefined
  if (pools?.length !== 1 || !pools[0].items.length) return null
  const items = pools[0].items
  const defs = items.map((id) => all.find((d) => d.id === id))
  const level = defs[0]?.level
  if (level == null || defs.some((d) => d?.level !== level || !GEAR_KINDS.some((k) => k.value === d.slot))) return null
  return { level, kinds: GEAR_KINDS.map((k) => k.value).filter((k) => defs.some((d) => d!.slot === k)), items }
}

/**
 * Đặt cấp đồ và các loại của hộp: loại đang có ở đúng cấp thì giữ món đã chọn, loại mới lấy mọi trang bị thường của cấp. Đổi cấp thì
 * cấp cần để mở hộp đổi theo.
 */
export function setSimple(o: OpenDef, all: GearInfo[], level: number, kinds: string[]) {
  const now = simpleBox(o, all)
  if (!now || !kinds.length) return
  const slot = new Map(all.map((d) => [d.id, d.slot ?? '']))
  const every = gearOfLevel(all, level)
  const kept = level === now.level ? now.items : []
  const items = GEAR_KINDS.filter((k) => kinds.includes(k.value)).flatMap((k) => {
    const old = kept.filter((id) => slot.get(id) === k.value)
    return old.length ? old : every.filter((id) => slot.get(id) === k.value)
  })
  if (!items.length) return
  o.gifts[0].gear!.pools = [{ min_level: level, items }]
  o.level = level
}
