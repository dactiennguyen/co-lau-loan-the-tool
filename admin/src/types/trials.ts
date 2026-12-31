// Thập Nhị Ải: khoá cấu hình `trials` (`core::trials::TrialRules`) và thống kê (`crates/admin/src/trials.rs`).
import type { BossPrizePick, TrialEnd } from '.'

export type Gem = 'sword' | 'heart' | 'yin_yang' | 'peach' | 'drop' | 'star' | 'gold'

/** Sứ quân đổi loại viên khi còn `left` lượt. */
export interface TrialSwap {
  left: number
  guard: Gem
  counter: Gem
}

/** Phần riêng của một chiêu; `trick_value` là số của nó (`core::trials::Trick`). */
export type Trick = 'none' | 'heal' | 'ward' | 'rally' | 'sap' | 'hurry' | 'backfire' | 'ebb' | 'crush'
  | 'opening' | 'volley' | 'decree' | 'steal' | 'cannon' | 'tide' | 'shift' | 'wall'

export interface TrialBlow {
  name: string
  /** Kỹ năng client dùng để diễn. */
  skill: number
  /** % máu tối đa mất khi không Đỡ viên nào. */
  percent: number
  guard: Gem
  counter: Gem
  swap: TrialSwap | null
  trick: Trick
  trick_value: number
}

/** Sức cố định, không theo cấp người leo. */
export interface TrialGate {
  name: string
  sprite: number
  /** Cấp của sứ quân, tính chênh cấp trong trận. */
  level: number
  /** Đồ cộng mà tầng được cân cho vừa: ghi chú, người chơi không thấy. */
  plus: number
  element: number
  hp: number
  attack: number
  defense: number
  accuracy: number
  evasion: number
  crit: number
  enraged: boolean
  /** null: như quái thường. */
  peach: number | null
  blow: TrialBlow
  /** Chiêu thêm, dùng lần lượt sau `blow` rồi quay lại. */
  more: TrialBlow[]
  /** Dưới bấy nhiêu % máu thì nổi giận, tụ chiêu nhanh hơn 1 lượt; 0: không có. */
  fury: number
  /** Thua ở ải này được trả Kim đánh tiếp mấy lần. */
  continues: number
  /** Kim mỗi lần đánh tiếp. */
  continue_kim: number
  /** Nhịp riêng của tầng; null: theo số chung của `TrialRules`. */
  charge_turns: number | null
  rest_turns: number | null
  guard_need: number | null
  counter_need: number | null
}

export interface TrialCards {
  fire_attack: number
  chain: number
  nourish: number
  last_stand: number
  last_stand_below: number
  vigor: number
  breaker: number
  /** Nộ thêm cho mỗi kiếm lửa nổ. */
  blaze: number
  /** Số kiếm lửa có sẵn trên bàn. */
  fire_board: number
  blood_shield: number
  /** Khiên của Huyết Thuẫn nhiều nhất bấy nhiêu % máu tối đa. */
  blood_shield_cap: number
  riposte: number
  /** Khiên có sẵn của Phản Kích, % máu tối đa. */
  riposte_shield: number
  thrift: number
  seize: number
  level2_percent: number
  level3_percent: number
  damage_cap: number
}

/** Qua ải `gate` thì bốc một món. */
export interface TrialGiftRow {
  gate: number
  picks: BossPrizePick[]
}

export interface TrialGiftBand {
  from: number
  to: number
  rows: TrialGiftRow[]
}

export interface TrialRules {
  enabled: boolean
  npc: number
  label: string
  min_level: number
  charge_turns: number
  rest_turns: number
  guard_need: number
  counter_need: number
  open_percent: number
  hand_max: number
  /** Ra thẻ sau tầng 1 rồi cứ bấy nhiêu tầng. */
  card_every: number
  /** % quay trúng sau mỗi tầng; 0: không quay. */
  spin_percent: number
  camps: number[]
  camp_heal: number
  risk_percent: number
  replays: number
  cards: TrialCards
  gates: TrialGate[]
  gifts: TrialGiftBand[]
}

/** Các lượt leo cùng cấp, cùng số ải đã qua, cùng lý do hết lượt. */
export interface TrialGroup {
  level: number
  cleared: number
  end: TrialEnd
  runs: number
  guarded: number
  partial: number
  countered: number
  hit: number
  /** Kim đã trả để đánh tiếp. */
  kim: number
}

export interface TrialStats {
  days: number
  players: number
  groups: TrialGroup[]
  cards: { card: number; runs: number }[]
}
