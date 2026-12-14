// Kiểu của Dòng tiền (GET /stats/economy), Thu nhập người chơi (GET /players/{id}/earnings), Giá Chợ trời (GET /stats/market) và Thông báo hẹn giờ
// (/scheduled-announcements): docs/rules/admin.md, docs/admin-openapi.json.

export type CurrencyKey = 'xu' | 'xuKhoa' | 'luong'

export interface FlowTotals {
  created: number
  destroyed: number
  net: number
}

export interface EconomyDay extends FlowTotals {
  /** `YYYY-MM-DD` giờ Việt Nam. */
  day: string
  /** Chỉ với Xu: Xu thưởng trận theo bảng trận. */
  battleXu: number | null
}

export interface SourceFlow extends FlowTotals {
  source: string
}

export interface DaySourceFlow {
  day: string
  source: string
  created: number
  destroyed: number
}

export interface MoneyHolder extends FlowTotals {
  characterId: number
  name: string
}

export interface EconomyStats {
  days: number
  since: number
  currency: CurrencyKey
  item: number
  name: string
  totals: FlowTotals
  daily: EconomyDay[]
  bySource: SourceFlow[]
  dailyBySource: DaySourceFlow[]
  gainers: MoneyHolder[]
  losers: MoneyHolder[]
  keepDays: number
}

/** Tiền, đồ, trận của một người chơi trong một khoảng (GET /players/{id}/earnings). */
export interface EarningsSum {
  xu: FlowTotals
  xuKhoa: FlowTotals
  /** Ken. */
  luong: FlowTotals
  /** Số món (không phải tiền) nhận, mất: cộng số lượng. */
  itemsIn: number
  itemsOut: number
  battles: number
  won: number
  expGained: number
  /** EXP mất khi thua, số dương. */
  expLost: number
}

export interface EarningsRow extends EarningsSum {
  /** ms Unix lúc bắt đầu ô (đầu giờ hay nửa đêm giờ Việt Nam). */
  start: number
  /** `YYYY-MM-DD` hay `YYYY-MM-DD HH:00` giờ Việt Nam. */
  label: string
}

export interface SourceEarnings {
  source: string
  xu: FlowTotals
  xuKhoa: FlowTotals
  luong: FlowTotals
  itemsIn: number
  itemsOut: number
}

export interface PlayerEarnings {
  characterId: number
  from: number
  to: number
  bucket: 'hour' | 'day'
  bucketMs: number
  totals: EarningsSum
  rows: EarningsRow[]
  bySource: SourceEarnings[]
  topItems: { item: number; name: string; qty: number }[]
  keepDays: number
}

export interface MarketSale {
  id: number
  at: number
  listedAt: number
  item: number
  name: string
  qty: number
  price: number
  unit: number
  plus: number
  quality: number
  element: number
  sellerId: number
  seller: string
  buyerId: number | null
  buyer: string | null
}

export interface ItemPrices {
  item: number
  name: string
  sales: number
  qty: number
  listings: number
  volume: number
  median: number | null
  avg: number | null
  min: number | null
  max: number | null
}

export interface PriceDay {
  day: string
  sold: number
  qty: number
  listings: number
  avg: number | null
  min: number | null
  max: number | null
}

export interface ItemPriceDetail {
  item: number
  name: string
  median: number | null
  daily: PriceDay[]
  recent: MarketSale[]
}

export interface SuspiciousSale extends MarketSale {
  median: number
  ratio: number
  groupSales: number
}

export interface TradePair {
  sellerId: number
  seller: string
  buyerId: number
  buyer: string | null
  trades: number
  total: number
  items: string[]
  lastAt: number
}

export interface MarketStats {
  days: number
  /** Tiền của mọi giá trong kết quả: `xu` hay `luong` (Ken). */
  currency: MarketCurrency
  since: number
  low: number
  high: number
  minSales: number
  pairMin: number
  sales: number
  truncated: boolean
  items: ItemPrices[]
  detail: ItemPriceDetail | null
  suspicious: SuspiciousSale[]
  pairs: TradePair[]
}

/** Tiền rao bán được trên Chợ trời. */
export type MarketCurrency = 'xu' | 'luong'

export interface MarketStatsQuery {
  days: number
  /** Mặc định `xu`; giá Xu và giá Ken không trộn. */
  currency?: MarketCurrency
  item?: number | null
  low?: number
  high?: number
  minSales?: number
  pairMin?: number
}

export type RepeatKind = 'once' | 'every' | 'daily'

export interface AnnouncementInput {
  text: string
  startMs: number
  endMs?: number | null
  repeat: RepeatKind
  everyMins?: number | null
  dailyAt?: string | null
  mailTitle?: string | null
  enabled: boolean
}

export interface ScheduledAnnouncement {
  id: number
  text: string
  startMs: number
  endMs: number | null
  repeat: RepeatKind
  everyMins: number | null
  dailyAt: string | null
  mailTitle: string | null
  enabled: boolean
  status: 'off' | 'waiting' | 'done'
  nextAt: number | null
  lastSlot: number | null
  sentAt: number | null
  sentCount: number
  mailedAt: number | null
  createdBy: string
  createdAt: number
  updatedBy: string
  updatedAt: number
}

export interface ScheduledAnnouncements {
  items: ScheduledAnnouncement[]
  now: number
  max: number
  textMax: number
  everyMin: number
  everyMax: number
  lateMins: number
}

export interface AnnouncementSent {
  recipients: number
  mailing: boolean
  announcement: ScheduledAnnouncement
}
