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

/** Dòng trả bằng gì (core `shops::pay_of`): `currency` của dòng, không có thì `pay_item` của cửa hàng, rồi `currency` của cửa hàng. */
export type RowPay = { kind: 'item'; item: number } | { kind: 'wallet'; currency: number }

export function rowPay(s: ShopDef, r: ShopRowDef): RowPay {
  if (r.currency != null) return { kind: 'wallet', currency: r.currency }
  if (s.pay_item) return { kind: 'item', item: s.pay_item }
  return { kind: 'wallet', currency: s.currency }
}

/** Mã loại tiền trên gói Shop (core `Pay::wire_id`): 0 Xu, 1 Xu khóa, 2 Ken, 3 vật phẩm. */
const wireOf = (p: RowPay) => (p.kind === 'item' ? 3 : p.currency)

/** Thang của `lock_rate` (core `shops::LOCK_SCALE`): phần vạn. */
export const LOCK_SCALE = 10_000

/** Phần vạn món ra khoá khi dòng không đặt `lock_rate` (core `Pay::default_lock`): Xu khóa hay vật phẩm thì khoá. */
export const defaultLock = (s: ShopDef, r: ShopRowDef) => {
  const p = rowPay(s, r)
  return p.kind === 'item' || p.currency === 1 ? LOCK_SCALE : 0
}

/** Phần vạn món mua về khoá như server (`Row::lock`). */
export const rowLock = (s: ShopDef, r: ShopRowDef) => (r.lock_rate != null ? Math.min(r.lock_rate, LOCK_SCALE) : defaultLock(s, r))

/** Bốn kiểu khoá của ô "Khóa": theo tiền trả (không đặt), luôn, không, ngẫu nhiên (tỉ lệ lưng chừng). */
export type LockMode = 'auto' | 'locked' | 'free' | 'random'

export function lockMode(r: ShopRowDef): LockMode {
  if (r.lock_rate == null) return 'auto'
  if (r.lock_rate >= LOCK_SCALE) return 'locked'
  if (r.lock_rate <= 0) return 'free'
  return 'random'
}

/** Đổi kiểu khoá; Ngẫu nhiên bắt đầu ở 50% (hay giữ tỉ lệ đang có). */
export function setLockMode(r: ShopRowDef, mode: LockMode) {
  if (mode === 'auto') delete r.lock_rate
  else if (mode === 'locked') r.lock_rate = LOCK_SCALE
  else if (mode === 'free') r.lock_rate = 0
  else if (lockMode(r) !== 'random') r.lock_rate = LOCK_SCALE / 2
}

/** Đặt tỉ lệ khoá (phần vạn, làm tròn, trong 0..10 000). */
export function setLockRate(r: ShopRowDef, rate: number) {
  r.lock_rate = Math.max(0, Math.min(LOCK_SCALE, Math.round(rate)))
}

const pctOf = (rate: number) => `${(rate / 100).toLocaleString('vi-VN', { maximumFractionDigits: 2 })}%`

/** Câu ngắn của khoá: "Khóa", "Không khóa", "Khóa 30%". */
export function lockEffect(s: ShopDef, r: ShopRowDef): string {
  const v = rowLock(s, r)
  if (v >= LOCK_SCALE) return 'Khóa'
  if (v <= 0) return 'Không khóa'
  return `Khóa ${pctOf(v)}`
}

/** Dòng trả Xu khóa mà món ra có thể không khoá: đổi được Xu khóa ra đồ giao dịch (server cảnh báo khi Áp dụng). */
export const xuKhoaLeak = (s: ShopDef, r: ShopRowDef) => {
  const p = rowPay(s, r)
  return p.kind === 'wallet' && p.currency === 1 && rowLock(s, r) < LOCK_SCALE
}

/** Các dòng theo thứ tự người chơi thấy: `sort_price` thì theo loại tiền rồi giá tăng (ổn định), như core `of_npc`. */
export function gameOrder(s: ShopDef): ShopRowDef[] {
  if (!s.sort_price) return s.rows
  return s.rows
    .map((r, i) => ({ r, i }))
    .sort((a, b) => wireOf(rowPay(s, a.r)) - wireOf(rowPay(s, b.r)) || a.r.price - b.r.price || a.i - b.i)
    .map((x) => x.r)
}

/** Cách xếp lại các dòng của nút "Sắp xếp". */
export type RowSort = 'price-asc' | 'price-desc' | 'level' | 'name' | 'default'

/**
 * Các dòng xếp lại (bản mới, không đổi `s`): giá thì gom theo loại tiền trước (Xu, Xu khóa, Ken, vật phẩm) vì giá khác tiền không
 * so được; `default` theo thứ tự của world.toml (`defaults`, so theo ô), dòng mới đứng cuối; cùng khoá thì giữ thứ tự cũ.
 */
export function sortRows(
  s: ShopDef,
  how: RowSort,
  item: (id: number) => { name?: string; level?: number } | undefined,
  defaults?: ShopRowDef[],
): ShopRowDef[] {
  const wire = (r: ShopRowDef) => wireOf(rowPay(s, r))
  const at = (r: ShopRowDef) => {
    const i = defaults?.findIndex((d) => d.slot === r.slot) ?? -1
    return i < 0 ? Number.MAX_SAFE_INTEGER : i
  }
  const cmp: Record<RowSort, (a: ShopRowDef, b: ShopRowDef) => number> = {
    'price-asc': (a, b) => wire(a) - wire(b) || a.price - b.price,
    'price-desc': (a, b) => wire(a) - wire(b) || b.price - a.price,
    level: (a, b) => (item(a.item)?.level ?? 0) - (item(b.item)?.level ?? 0) || wire(a) - wire(b) || a.price - b.price,
    name: (a, b) => (item(a.item)?.name ?? '').localeCompare(item(b.item)?.name ?? '', 'vi'),
    default: (a, b) => at(a) - at(b),
  }
  return s.rows
    .map((r, i) => ({ r, i }))
    .sort((a, b) => cmp[how](a.r, b.r) || a.i - b.i)
    .map((x) => x.r)
}

/** Dời dòng `from` tới chỗ `to` (đổi tại chỗ). */
export function moveRow(s: ShopDef, from: number, to: number) {
  if (from === to || from < 0 || to < 0 || from >= s.rows.length || to >= s.rows.length) return
  const [row] = s.rows.splice(from, 1)
  s.rows.splice(to, 0, row)
}

/** Ô cho dòng mới: lớn hơn mọi ô đang có (ô là số gửi khi mua, không phải mã món). */
export const nextSlot = (s: ShopDef) => s.rows.reduce((m, r) => Math.max(m, r.slot), 0) + 1

/** Tên cửa hàng bỏ đuôi "[Xu]", "[Xu khóa]", "[Ken]" khi thẻ tiền bên cạnh đã ghi (chỉ để hiện, tên thật giữ nguyên). */
export const shortShopName = (name: string, currencyLabel: string) => {
  const tail = ` [${currencyLabel}]`
  return name.endsWith(tail) ? name.slice(0, -tail.length) : name
}

/** Thẻ khoá của cả cửa hàng: mọi dòng cùng kiểu thì ghi kiểu đó, khác nhau thì "Khóa tùy dòng". */
export function shopLockEffect(s: ShopDef): string {
  const all = new Set(s.rows.map((r) => lockEffect(s, r)))
  return all.size === 1 ? [...all][0] : 'Khóa tùy dòng'
}

/** Lỗi của một dòng (cùng câu, cùng luật với server). `exists` trả `false` khi đã tải bảng món mà không có món đó. */
export function rowProblems(s: ShopDef, r: ShopRowDef, lookup: Lookup, exists?: (item: number) => boolean): string[] {
  const out: string[] = []
  if (exists && !exists(r.item)) out.push(`vật phẩm ${r.item} không có`)
  if (r.price < 1 || r.price > PRICE_MAX) out.push(`giá phải trong 1..=${PRICE_MAX}`)
  if (r.lock_rate != null && (!Number.isInteger(r.lock_rate) || r.lock_rate < 0 || r.lock_rate > LOCK_SCALE))
    out.push(`lock_rate 0–${LOCK_SCALE}`)
  const pay = rowPay(s, r)
  if (pay.kind === 'item' && r.price > PAY_ITEM_PRICE_MAX) out.push(`giá bằng vật phẩm tối đa ${PAY_ITEM_PRICE_MAX}`)
  if (pay.kind === 'wallet' && pay.currency !== 0 && pay.currency !== 1 && pay.currency !== 2)
    out.push('currency phải là 0 (Xu), 1 (Xu khóa) hay 2 (Ken)')
  // Mua bằng Xu rẻ hơn giá NPC mua lại thì mua bán vòng sinh Xu mãi (không so khi trả bằng vật phẩm).
  const sell = lookup(r.item)?.sell ?? 0
  if (pay.kind === 'wallet' && pay.currency === 0 && r.price < sell) out.push(`giá ${r.price} thấp hơn giá cửa hàng mua lại (${sell})`)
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
  return rowPay(s, r).kind === 'item' ? `trả bằng ${fmt(r.price)} × ${payName}` : `trả ${fmt(r.price)} ${currencyLabel}`
}

/** Câu hiệu lực của giới hạn tuần: "tối đa 3/tuần" hay "không giới hạn". */
export function weekEffect(r: ShopRowDef): string {
  return r.week ? `tối đa ${fmt(r.week)}/tuần` : 'không giới hạn'
}
