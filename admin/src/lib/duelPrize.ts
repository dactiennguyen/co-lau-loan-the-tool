// Phần thưởng khiêu chiến, như `game_core::arena::prize` (docs/rules/arena.md#phần-thưởng-khiêu-chiến).

export interface PrizeRules {
  enabled: boolean
  xu: boolean
  kim: boolean
  fee_percent: number
  xu_min: number
  xu_max: number
  kim_min: number
  kim_max: number
  per_day: number
}

/** Giới hạn của server (`prize::FEE_PERCENT_MAX`, `STAKE_MAX`, `per_day` u16). */
export const FEE_PERCENT_MAX = 50
export const STAKE_MAX = 1_000_000_000
export const PER_DAY_MAX = 65_535

/** world.toml `[arena.prize]`; bản lưu trước 19/12 không có `prize` thì server lấy bảng này. */
export const PRIZE_DEFAULT: PrizeRules = {
  enabled: false,
  xu: true,
  kim: true,
  fee_percent: 10,
  xu_min: 1_000,
  xu_max: 1_000_000,
  kim_min: 10,
  kim_max: 1_000,
  per_day: 10,
}

/** Phí của một trận: tính trên tổng hai bên góp, làm tròn xuống. */
export const prizeFee = (stake: number, feePercent: number) => Math.floor((stake * 2 * feePercent) / 100)

/** Số người thắng nhận. */
export const prizePayout = (stake: number, feePercent: number) => stake * 2 - prizeFee(stake, feePercent)

/** Khoảng số góp server nhận: 1 ≤ ít nhất ≤ nhiều nhất ≤ STAKE_MAX. */
export const rangeOk = (min: number, max: number) => min >= 1 && min <= max && max <= STAKE_MAX

/** Đang bật mà không cho chọn loại tiền nào: server từ chối lưu. */
export const noCurrency = (r: PrizeRules) => r.enabled && !r.xu && !r.kim
