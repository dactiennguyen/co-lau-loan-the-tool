// Kiểu của Ủng hộ (GET /donations, /donations/stats, POST /donations/{id}/assign|retry|ignore và khoá cấu hình `donate`):
// game-server/crates/admin/src/donate.rs, crates/core/src/donate/config.rs, docs/rules/donate.md.

import type { RewardItem } from '@/types'

/** Trạng thái một giao dịch (`DonationStatus::code`). */
export type DonationStatus =
  | 'processing'
  | 'credited'
  | 'no_match'
  | 'no_character'
  | 'below_min'
  | 'disabled'
  | 'outgoing'
  | 'failed'
  | 'ignored'

export interface DonationOut {
  id: number
  /** Mã giao dịch của ngân hàng (SieuThiCode). */
  txId: string
  /** Nội dung chuyển khoản ngân hàng gửi về. */
  description: string
  /** Đồng. */
  amount: number
  incoming: boolean
  status: DonationStatus
  /** Tên trạng thái tiếng Việt của server. */
  statusName: string
  username: string | null
  characterId: number | null
  /** Kim đã gửi (hay sẽ gửi), gồm thưởng. */
  kim: number
  bonusPercent: number
  /** Đợt khuyến mại cho `bonusPercent` (null: bậc thưởng hay không thưởng; server cũ không có). */
  promo?: string | null
  note: string | null
  /** Quản trị viên đã gửi tay hay bỏ qua. */
  actor: string | null
  createdAt: number
  updatedAt: number
  /** Chọn người nhận rồi gửi được (không khớp, chưa có nhân vật, dưới mức, lúc tắt). */
  assignable: boolean
  /** Gửi lại được (dở, lỗi, đã có nhân vật). */
  retryable: boolean
}

export interface DonationTotals {
  count: number
  amount: number
  kim: number
}

export interface DonationsPage {
  items: DonationOut[]
  total: number
  limit: number
  offset: number
  statuses: { code: DonationStatus; name: string }[]
  /** Tổng các giao dịch cần xem (cả bảng). */
  pending: DonationTotals
  /** Có khoá webhook SieuThiCode (đặt ở Cài đặt, hay biến môi trường `GAME_PUBLIC_DONATE_SECRET`). */
  webhook: boolean
  /** Đường dẫn webhook sau tên miền trang web. */
  webhookPath: string
  /** Giờ giao dịch mới nhất (ms). */
  lastAt: number | null
}

export interface DonationFilter {
  status?: DonationStatus
  /** Chỉ giao dịch cần xem. */
  pending?: boolean
  /** true: chỉ tiền vào; false: chỉ tiền ra. */
  incoming?: boolean
  /** Chỉ giao dịch đã gửi quà: true là quản trị viên gửi, false là server tự gửi. */
  manual?: boolean
  search?: string
  /** ms Unix, `from ≤ thời gian < to`. */
  from?: number
  to?: number
}

export interface DonationSeries extends DonationTotals {
  /** `yyyy-MM-dd` hay `yyyy-MM`, giờ Việt Nam. */
  date: string
}

export interface Donor extends DonationTotals {
  username: string
  /** Tên nhân vật hiện tại (trống khi không còn). */
  name: string
}

export interface DonationStats {
  bucket: 'day' | 'month'
  from: number
  to: number
  /** Đã gửi quà hôm nay, tháng này (giờ Việt Nam), trong khoảng. */
  today: DonationTotals
  thisMonth: DonationTotals
  range: DonationTotals
  pending: DonationTotals
  series: DonationSeries[]
  top: Donor[]
}

export interface AssignRequest {
  username: string
  /** Không có thì server tính theo cài đặt đang chạy. */
  kim?: number
  note?: string
}

/** Tài khoản ngân hàng nhận tiền (hiện trên trang Ủng hộ và trong mã VietQR). */
export interface DonateBank {
  name: string
  /** Mã BIN 6 số (VietQR/NAPAS). */
  bin: string
  account_number: string
  /** In hoa không dấu như ngân hàng ghi. */
  account_name: string
}

export interface BonusTier {
  min_amount: number
  percent: number
}

/**
 * Đợt khuyến mại (`core::donate::Promo`): giao dịch tới trong `[start, end)` (ms) thêm `percent`% Kim khi cao hơn bậc thưởng
 * (lấy mức cao hơn, không cộng dồn). `first_only`: chỉ lần ủng hộ đầu tiên của tài khoản trong đợt.
 */
export interface Promo {
  name: string
  start: number
  end: number
  percent: number
  first_only: boolean
}

/** Kỳ tính tổng của mốc tích luỹ (giờ Việt Nam). */
export type MilestonePeriod = 'all' | 'week' | 'month'

/** Một mốc tích luỹ: tổng ủng hộ trong kỳ vượt `amount` đồng thì nhận thư quà riêng. */
export interface MilestoneTier {
  amount: number
  kim: number
  items: RewardItem[]
}

export interface Milestones {
  period: MilestonePeriod
  tiers: MilestoneTier[]
}

/** Một lần gửi quà mốc (`GET /donations/milestones`). */
export interface MilestoneOut {
  id: number
  username: string
  characterId: number
  /** `all`, `w2026-12-07` (tuần từ thứ Hai), `m2026-12`. */
  period: string
  amount: number
  kim: number
  items: RewardItem[]
  /** Giao dịch làm vượt mốc. */
  txId: string
  at: number
}

export interface MilestonesPage {
  items: MilestoneOut[]
  total: number
  limit: number
  offset: number
}

/** Nút Nạp Kim trong game, bật riêng từng nền tảng (`core::donate::GameButton`). */
export interface GameButton {
  android: boolean
  ios: boolean
  /** Bản máy tính: Windows, macOS. */
  pc: boolean
}

/** Luật Ủng hộ (khoá `donate`, `[donate]` của world.toml, `core::donate::DonateRules`). */
export interface DonateRules {
  enabled: boolean
  bank: DonateBank
  /** Có đúng một `{username}`, ví dụ "TNSQ {username}". */
  memo_template: string
  min_amount: number
  step_amount: number
  presets: number[]
  /** Kim mỗi 1.000 đồng (làm tròn xuống). Không hiện trên trang web. */
  kim_per_thousand: number
  /** Bậc thưởng thêm; lấy bậc cao nhất đạt được. Không hiện trên trang web. */
  bonus: BonusTier[]
  /** Đợt khuyến mại (server trước 12/12 không có: coi như trống). */
  promos?: Promo[]
  /** Mốc tích luỹ (server trước 12/12 không có: coi như tắt). */
  milestones?: Milestones
  /**
   * Kim gửi trong thư cảm ơn (`true`) hay cộng thẳng vào nhân vật (`false`, mặc định). Ví đầy thì vẫn gửi thư; quà mốc
   * luôn qua thư. Server trước 13/12 không có: luôn gửi thư.
   */
  via_mail?: boolean
  /** Nút Nạp Kim trong game (server trước 14/12 không có: ẩn hết). */
  game_button?: GameButton
}

/** Khoá webhook SieuThiCode đang dùng (`GET /donations/webhook-key`). Server không giữ khoá gốc, chỉ vài ký tự cuối. */
export interface WebhookKey {
  /** Có khoá: webhook nhận giao dịch. */
  active: boolean
  /** `admin`: đặt ở Cài đặt; `env`: biến môi trường `GAME_PUBLIC_DONATE_SECRET`; null: chưa có. */
  source: 'admin' | 'env' | null
  /** Vài ký tự cuối của khoá đang dùng. */
  hint: string | null
  updatedAt: number | null
  updatedBy: string | null
  /** Server có biến môi trường (dùng khi xoá khoá ở Cài đặt). */
  env: boolean
  /** Đường dẫn webhook sau tên miền trang web. */
  path: string
  keyMin: number
  keyMax: number
}
