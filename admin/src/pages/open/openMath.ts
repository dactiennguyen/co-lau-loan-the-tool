import type { ItemDef, OpenDef, OpenGift, ShopDef } from '@/types'
import { lockProblem } from '@/lib/lock'
import { TERM_DAYS_MAX } from '@/lib/term'

/** Giới hạn kiểm của server (`open/config.rs`). */
export const OPEN_LIMITS = {
  giftsMax: 50,
  qtyMax: 999,
  moneyMax: 1_000_000,
  feeMax: 1_000_000_000,
  levelMax: 1000,
  /** Trang bị cấp 151 tới +20; món khác ra +16 (`GearGift::plus_of`). */
  plusMax: 20,
  gearPlusMax: 16,
  poolsMax: 20,
  poolItemsMax: 200,
} as const

/** Tiền: 40 Xu, 42 Kim. */
export const MONEY = new Set([40, 42])
/** Tên loại tiền theo mã của gói tin (`wallet::Currency`): 0 Xu, 2 Kim. */
export const CURRENCIES: Record<number, string> = { 0: 'Xu', 2: 'Kim' }
/** Ô chọn loại tiền của phí. */
export const CURRENCY_OPTIONS = [
  { value: 0, label: 'Xu' },
  { value: 2, label: 'Kim' },
]
/** % ra của một quà tăng quá bấy nhiêu lần so với mặc định thì tô vàng (như cảnh báo của server). */
export const RARE_JUMP = 3

export const totalWeight = (o: OpenDef) => o.gifts.reduce((s, g) => s + g.weight, 0)

/** % ra của quà `g` trong hộp `o`. */
export const share = (o: OpenDef, g: OpenGift) => {
  const t = totalWeight(o)
  return t ? (g.weight * 100) / t : 0
}

/**
 * Giá dùng để tính kỳ vọng: Kim ra Xu theo Đổi Kim, giá rẻ nhất của mỗi món ở cửa hàng NPC (Xu), và giá trung vị
 * Chợ trời 30 ngày (Xu mỗi cái) cho món không có giá nào khác. Server (`open::unit_value`) không dùng giá Chợ trời: đó là
 * số tham khảo riêng của trang quản trị.
 */
export interface Prices {
  kim: number
  shop: Map<number, number>
  market?: Map<number, number>
}

/** Nguồn giá của một món (để ghi bên cạnh số). */
export type PriceSource = 'fixed' | 'sell' | 'shop' | 'market' | null

export function priceSource(item: number, names: Map<number, ItemDef>, p: Prices): PriceSource {
  if (item === 40 || item === 42) return 'fixed'
  if ((names.get(item)?.sell ?? 0) > 0) return 'sell'
  if (p.shop.has(item)) return 'shop'
  if (p.market?.has(item)) return 'market'
  return null
}

/** Giá rẻ nhất của mỗi món ở cửa hàng NPC, tính bằng Xu (Kim theo `kim`), như `open::unit_value` của server. */
export function shopPrices(shops: ShopDef[], kim: number): Map<number, number> {
  const m = new Map<number, number>()
  for (const s of shops)
    for (const r of s.rows) {
      const v = (r.currency ?? s.currency) === 2 ? r.price * kim : r.price
      if (v > 0 && (!m.has(r.item) || v < m.get(r.item)!)) m.set(r.item, v)
    }
  return m
}

/** Giá một đơn vị (Xu): Xu tính thẳng; Kim theo Đổi Kim; món theo giá mua lại, không có thì giá rẻ nhất ở
 * cửa hàng NPC, không có nữa thì giá trung vị Chợ trời; `null` là chưa có giá nào. */
export function unitValue(item: number, names: Map<number, ItemDef>, p: Prices): number | null {
  if (item === 40) return 1
  if (item === 42) return p.kim
  const sell = names.get(item)?.sell ?? 0
  if (sell > 0) return sell
  return p.shop.get(item) ?? p.market?.get(item) ?? null
}

/** Bảng trang bị của hộp cấp `level` (dòng cuối có `min_level` ≤ cấp), như server. */
export function gearPool(g: OpenGift, level: number) {
  const pools = g.gear?.pools ?? []
  return [...pools].reverse().find((p) => p.min_level <= Math.max(level, 1)) ?? pools[0]
}

/** Giá trị trung bình một lần ra quà `g` (Xu). `rough`: quà trang bị (giá trung bình của món mẫu) hay có món chưa có giá
 * (tính 0). */
export function giftValue(o: OpenDef, g: OpenGift, names: Map<number, ItemDef>, p: Prices): { value: number; rough: boolean; unpriced: boolean } {
  if (g.gear) {
    const pool = gearPool(g, o.level)
    if (!pool || pool.items.length === 0) return { value: 0, rough: true, unpriced: true }
    const vals = pool.items.map((id) => unitValue(id, names, p))
    return { value: vals.reduce<number>((s, v) => s + (v ?? 0), 0) / vals.length, rough: true, unpriced: vals.some((v) => v == null) }
  }
  if (g.item == null) return { value: 0, rough: false, unpriced: false }
  const v = unitValue(g.item, names, p)
  return { value: ((g.min + g.max) / 2) * (v ?? 0), rough: v == null, unpriced: v == null }
}

/**
 * Hộp có món tính theo giá Chợ trời. Server (`open::expected_value`, cảnh báo "kỳ vọng cao hơn phí" lúc lưu) coi món đó
 * chưa có giá (tính 0), nên kỳ vọng của hộp này ở admin khác số server dùng để cảnh báo.
 */
export function usesMarket(o: OpenDef, names: Map<number, ItemDef>, p: Prices): boolean {
  return o.gifts.some((g) => {
    const ids = g.gear ? (gearPool(g, o.level)?.items ?? []) : g.item != null ? [g.item] : []
    return ids.some((id) => priceSource(id, names, p) === 'market')
  })
}

/** Kỳ vọng mỗi lần mở (Xu): Σ % ra × giá trị trung bình, như `open::expected_value` của server, trừ giá Chợ trời
 * (server không có, xem `usesMarket`). Hộp chọn món: người chơi luôn lấy quà đáng giá nhất, nên là giá trị quà đó. */
export function expectedValue(o: OpenDef, names: Map<number, ItemDef>, p: Prices): { value: number; rough: boolean } {
  const t = totalWeight(o)
  let value = 0
  let rough = false
  if (!t) return { value, rough }
  for (const g of o.gifts) {
    const v = giftValue(o, g, names, p)
    value = o.pick ? Math.max(value, v.value) : value + (g.weight / t) * v.value
    rough ||= v.rough
  }
  return { value, rough }
}

/** Phí mở tính bằng Xu (Kim theo Đổi Kim). */
export const feeValue = (o: OpenDef, kim: number) => (o.currency === 2 ? o.fee * kim : o.fee)

/** Khoá so sánh một quà với mặc định: mã món (kèm số ngày khi có hạn), hay `gear:<+>:<phẩm chất>`. */
export const giftKey = (g: OpenGift) => (g.gear ? `gear:${g.gear.plus}:${g.gear.quality}` : `item:${g.item}${g.days ? `:${g.days}` : ''}`)

/** % ra của mỗi loại quà trong hộp (cộng các dòng cùng món). */
export function shares(o: OpenDef): Map<string, number> {
  const m = new Map<string, number>()
  for (const g of o.gifts) m.set(giftKey(g), (m.get(giftKey(g)) ?? 0) + share(o, g))
  return m
}

/** Trang bị cấp 151 trở lên: món duy nhất lên quá +16 (bảng `plus_cap`, `weapon_plus_cap` của Pháp sư). */
export const isGear151 = (d?: ItemDef) => !!d?.slot && !['pet', 'wing', 'costume'].includes(d.slot) && d.level > 150

/** Lỗi của một quà, như `open::problems` (để tô đỏ trước khi gửi). */
export function giftProblem(g: OpenGift, names: Map<number, ItemDef>): string | null {
  if (g.weight <= 0) return 'weight phải lớn hơn 0'
  const lock = lockProblem(g)
  if (lock) return lock
  if ((g.item == null) === (g.gear == null)) return 'cần đúng một trong món, trang bị'
  if (g.gear) {
    if (g.gear.pools.length === 0) return 'cần ít nhất một bảng trang bị'
    if (g.gear.pools.some((p, i) => i > 0 && p.min_level <= g.gear!.pools[i - 1].min_level)) return 'bảng xếp min_level tăng dần'
    if (g.gear.pools.some((p) => p.items.length === 0)) return 'bảng trang bị trống'
    if (g.gear.plus > OPEN_LIMITS.gearPlusMax && !g.gear.pools.some((p) => p.items.some((id) => isGear151(names.get(id)))))
      return `quá +${OPEN_LIMITS.gearPlusMax} chỉ trang bị cấp 151 lên được: bảng cần có trang bị cấp 151`
    return null
  }
  if (g.lock_rate != null && MONEY.has(g.item!)) return 'quà tiền vào ví, không có khóa'
  const most = MONEY.has(g.item!) ? OPEN_LIMITS.moneyMax : Math.min(OPEN_LIMITS.qtyMax, names.get(g.item!)?.stack ?? OPEN_LIMITS.qtyMax)
  if (g.days != null && (g.days < 0 || g.days > TERM_DAYS_MAX)) return `hạn dùng 0–${TERM_DAYS_MAX} ngày`
  if (g.days && names.get(g.item!) && names.get(g.item!)!.slot !== 'costume') return 'chỉ cải trang có hạn dùng'
  if (g.min < 1 || g.min > g.max || g.max > most) return `cần 1 ≤ ít nhất ≤ nhiều nhất ≤ ${most.toLocaleString('vi-VN')}`
  return null
}
