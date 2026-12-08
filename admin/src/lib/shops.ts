// Kiểm một cửa hàng ở trang quản trị, chép từ `shops::config::problems` (core): báo lỗi ngay trên trang, trước khi Kiểm tra /
// Áp dụng. Server vẫn là chỗ kiểm cuối (Áp dụng chạy `Catalog::problems`).
import type { ShopDef, ShopRowDef } from '@/types'

/** Tên cửa hàng tối đa (core `data::NAME_MAX`). */
export const SHOP_NAME_MAX = 100
/** Giá tối đa (core `data::XU_MAX`). */
export const PRICE_MAX = 1_000_000_000_000
/** Giá tối đa khi trả bằng vật phẩm: một chồng đầy (core `shops::PAY_ITEM_PRICE_MAX` = `inventory::TRADE_MAX`). */
export const PAY_ITEM_PRICE_MAX = 999
/** Giới hạn tuần là `u16` (core `ShopRowDef::week`). */
export const WEEK_MAX = 65_535
/** Số dòng tối đa (core: `rows.len() <= u16::MAX`). */
export const ROWS_MAX = 65_535

/** Giá NPC mua lại (`sell`) của món; `undefined` khi chưa tải hay món không có. */
type Lookup = (item: number) => { sell?: number } | undefined

/** Cửa hàng này trả bằng vật phẩm (`pay_item` khác 0). */
export const paysWithItem = (s: Pick<ShopDef, 'pay_item'>) => !!s.pay_item

/** Loại tiền thật của dòng khi không trả bằng vật phẩm. */
export const rowCurrency = (s: ShopDef, r: ShopRowDef) => r.currency ?? s.currency

/** Lỗi của một dòng (cùng câu, cùng luật với server). `exists` trả `false` khi đã tải bảng món mà không có món đó. */
export function rowProblems(s: ShopDef, r: ShopRowDef, lookup: Lookup, exists?: (item: number) => boolean): string[] {
  const out: string[] = []
  if (exists && !exists(r.item)) out.push(`vật phẩm ${r.item} không có`)
  if (r.price < 1 || r.price > PRICE_MAX) out.push(`giá phải trong 1..=${PRICE_MAX}`)
  if (paysWithItem(s) && r.price > PAY_ITEM_PRICE_MAX) out.push(`giá bằng vật phẩm tối đa ${PAY_ITEM_PRICE_MAX}`)
  const c = rowCurrency(s, r)
  if (c !== 0 && c !== 1 && c !== 2) out.push('currency phải là 0 (Xu), 1 (Xu khóa) hay 2 (Lượng)')
  // Mua bằng Xu rẻ hơn giá NPC mua lại thì mua bán vòng sinh Xu mãi (không so khi trả bằng vật phẩm).
  const sell = lookup(r.item)?.sell ?? 0
  if (!paysWithItem(s) && c === 0 && r.price < sell) out.push(`giá ${r.price} thấp hơn giá cửa hàng mua lại (${sell})`)
  const week = r.week ?? 0
  if (!Number.isInteger(week) || week < 0 || week > WEEK_MAX) out.push(`giới hạn tuần phải trong 0..=${WEEK_MAX}`)
  return out
}

/** Mọi lỗi của cửa hàng, câu như server: "ô N: …" cho lỗi của dòng. */
export function shopProblems(s: ShopDef, lookup: Lookup, exists?: (item: number) => boolean): string[] {
  const out: string[] = []
  if (!s.name.trim() || [...s.name].length > SHOP_NAME_MAX) out.push(`tên phải có, tối đa ${SHOP_NAME_MAX} ký tự`)
  if (!s.rows.length || s.rows.length > ROWS_MAX) out.push(`phải có từ 1 đến ${ROWS_MAX} dòng hàng`)
  if (s.pay_item && exists && !exists(s.pay_item)) out.push(`pay_item ${s.pay_item} không có`)
  const seen = new Set<number>()
  for (const r of s.rows) {
    if (seen.has(r.slot)) out.push(`ô ${r.slot}: ô trùng`)
    seen.add(r.slot)
    for (const p of rowProblems(s, r, lookup, exists)) out.push(`ô ${r.slot}: ${p}`)
  }
  return out
}

/** Đặt `pay_item` (0 là bỏ hẳn trường, như server ghi: `skip_serializing_if = is_zero`). */
export function setPayItem(s: ShopDef, item: number) {
  if (item) s.pay_item = item
  else delete s.pay_item
}

/** Đặt giới hạn tuần của dòng (0 là bỏ hẳn trường). */
export function setWeek(r: ShopRowDef, week: number) {
  if (week > 0) r.week = week
  else delete r.week
}

const fmt = (v: number) => v.toLocaleString('vi-VN')

/** Câu hiệu lực của giá: "trả bằng 30 × Lệnh bài Lôi Đài" hay "trả 1.500 Xu". */
export function priceEffect(s: ShopDef, r: ShopRowDef, payName: string, currencyLabel: string): string {
  return paysWithItem(s) ? `trả bằng ${fmt(r.price)} × ${payName}` : `trả ${fmt(r.price)} ${currencyLabel}`
}

/** Câu hiệu lực của giới hạn tuần: "tối đa 3/tuần" hay "không giới hạn". */
export function weekEffect(r: ShopRowDef): string {
  return r.week ? `tối đa ${fmt(r.week)}/tuần` : 'không giới hạn'
}
