// Kiểu của các khoá cấu hình thêm 08/12: `battle`, `character`, `auto`, `activity`, `arena`, `clan_camp`, `clan_raid`, `ground`
// (game-server/crates/core/src/tuning/, docs/rules/admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân). Ô "chỉ sửa
// trong world.toml" (mã bản đồ, NPC, quái, chỗ đứng, chữ dòng menu NPC, số client Unity cũng giữ) vẫn có trong JSON: server
// từ chối bản sửa đổi các ô đó (`tuning::locked`), trang chỉ hiện để xem.
import type { ItemQty, WelfareGift } from '.'

/** `[battle]` (`core::data::BattleRules`). Tỉ lệ 0–1 (`*_chance`, `level_gap`, `exp_gap_*`). */
export interface BattleRules {
  turn_secs: number
  /** Chỉ sửa trong world.toml: client giữ `RemoteBattleSpec.RageFull` = 100. */
  rage_full: number
  level_gap: number
  defense_k: number
  miss_scale: number
  crit_multiplier: number
  exp_per_drop: number
  exp_per_star: number
  xu_per_gold: number
  mob_exp_mul: number
  mob_exp_pow: number
  exp_gap_penalty: number
  exp_gap_bonus: number
  exp_bonus_levels: number
  reward_max_gap: number
  lose_hp_percent: number
  lose_exp_mul: number
  lose_exp_pow: number
  mob_skill_chance: number
  /** Chỉ sửa trong world.toml: client giữ `RemoteBattleSpec.MobSkillLevel` = 1. */
  mob_skill_level: number
  wear_skill_chance: number
  wear_hit_chance: number
  timed_blow_secs: [number, number]
  revive_hp_percent: number
}

/** `[character]` (`core::data::CharacterRules`). */
export interface CharacterRules {
  points_per_level: number
  skill_points_per_level: number
  vitality_per_level: number
  defense_per_agility: number
  crit_base: number
  crit_base_max: number
  heart_per_vitality: number
  yin_per_sqrt_inner: number
  peach_base: number
  peach_per_power: number
  mp_max: number
}

/** `[auto]` (`core::auto::AutoRules`). */
export interface AutoRules {
  level: number
  free_minutes: number
  unlimited: boolean
}

/** `[activity]` (`core::activity::ActivityRules`). `npc`, `label` chỉ sửa trong world.toml. */
export interface ActivityRules {
  npc: number
  label: string
  need: number
  slots: number
  quest_points: number
  quest_max: number
  win_steps: number[]
  win_points: number
  boss_points: number
  boss_level: number
  xu_per_10_levels: number
  cost_percent: number
}

/** Một mốc thưởng tuần: hạng từ sau mốc trước tới `to`; `xu`, `items` theo bậc 1–4. */
export interface WeeklyTier {
  to: number
  xu: number[]
  items: ItemQty[][]
}

/** `[arena.ranked]` (`core::arena::ranked::RankedRules`). Bốn `*_label` chỉ sửa trong world.toml. */
export interface RankedRules {
  days: number[]
  start: string
  minutes: number
  start_points: number
  k: number
  gap: number
  gap_per_sec: number
  gap_max: number
  requeue_secs: number
  miss_limit: number
  daily_matches: number
  week_matches: number
  daily_rewards: WelfareGift[]
  week_opponents: number
  weekly_rewards: WeeklyTier[]
  signup_label: string
  leave_label: string
  points_label: string
  board_label: string
}

/**
 * `[arena]` (`core::arena::ArenaRules`). Sửa được: `rules_text`, `reward_text`, `cooldown_secs`, `ranked` trừ chữ dòng menu.
 * Còn lại chỉ sửa trong world.toml (bản đồ, NPC, chỗ đứng, chữ dòng menu; `duel_level`, `invite_secs` client cũng giữ).
 */
export interface ArenaRules {
  map: number
  enter_x: number
  enter_y: number
  enter_npc: number
  enter_label: string
  leave_npc: number
  leave_label: string
  leave_map: number
  leave_x: number
  leave_y: number
  judge_npc: number
  rules_label: string
  rules_text: string
  reward_label: string
  reward_text: string
  matches_label: string
  duel_level: number
  invite_secs: number
  cooldown_secs: number
  ranked: RankedRules
}

export type TacticEffect = 'none' | 'mob_exp' | 'map_xu_khoa' | 'raid_power' | 'raid_turns' | 'raid_merit' | 'warlord_merit' | 'renown'

/**
 * Một Binh pháp. Sửa được: `desc`, `clan_level`, `costs`, `effects`, `bonus`, `warlord_turns` (giữ số cấp); còn lại theo
 * world.toml.
 */
export interface TacticDef {
  id: number
  name: string
  desc: string
  clan_level: number
  costs: number[]
  effects: string[]
  effect: TacticEffect
  bonus: number[]
  /** Lượt Phỉ tướng thêm mỗi tuần từng cấp (Hiệu triệu); không có ở Binh pháp khác. */
  warlord_turns?: number[]
}

/** Một mục Quân nhu. Sửa được: `price`, `week`, `clan_level`; `row`, `item` theo world.toml. */
export interface SupplyDef {
  row: number
  item: number
  price: number
  week: number
  clan_level: number
}

/** `[clan_camp]` (`core::clan::CampRules`). Sửa được: `stay_days`, Binh pháp, Quân nhu (như trên). */
export interface CampRules {
  map: number
  enter_x: number
  enter_y: number
  enter_npc: number
  enter_label: string
  leave_npc: number
  leave_label: string
  leave_map: number
  leave_x: number
  leave_y: number
  logistics_npc: number
  tactics_label: string
  supplies_label: string
  fixed_maps: number[]
  stay_days: number
  tactic: TacticDef[]
  supply: SupplyDef[]
}

/**
 * `[clan_raid]` (`core::clan::RaidRules`). Chỉ sửa trong world.toml: bản đồ, chỗ vào, NPC, chữ dòng menu, quái, Thủ lĩnh,
 * số ải (số quái mỗi ải sửa được).
 */
export interface RaidRules {
  map: number
  enter_x: number
  enter_y: number
  start_npc: number
  start_label: string
  gate_npc: number
  gate_label: string
  mob: number
  chief: number
  stages: number[]
  base_level: number
  hp_pow: number
  attack_pow: number
  defense_pow: number
  minutes: number
  battles: number
  weekly: number
  warlord_weekly: number
  warlord_clan_level: number
  /** Quái Phỉ tướng (0: tắt) và chữ dòng khởi binh: chỉ sửa trong world.toml. */
  warlord: number
  warlord_label: string
  warlord_hits: number
  warlord_minutes: number
  warlord_battles: number
  warlord_prestige: number
  warlord_fund: number
  warlord_merit: number
  warlord_reward: [number, number][]
  return_secs: number
  check_secs: number
  exp_permille: number
  stage_prestige: number
  chief_prestige: number
  chief_fund: number
  end_merit: number
  merit_every: number
  reward: ItemQty[]
}

/**
 * `[ground]` (`core::ground::GroundRules`): đồ rơi trên đất. Server đọc lại mỗi lần dùng (`Ground::set_rules`), không cần
 * khởi động lại. `xu_khoa_percent` chỉ sửa trong world.toml: mức gốc Xu khóa đang chạy do trang Sự kiện giữ.
 */
export interface GroundRules {
  /** Giây đồ chỉ người đánh thắng nhặt được (tính từ lúc rơi). */
  protect_secs: number
  /** Giây đồ nằm trên đất rồi mất (tính từ lúc rơi). */
  expire_secs: number
  /** Số đống tối đa mỗi khu của một bản đồ; đủ thì đống cũ nhất mất. */
  max_per_map: number
  /** Đồ của một trận nằm cách nhau chừng này điểm ảnh theo chiều ngang. */
  spacing: number
  /** Chỉ sửa trong world.toml (trang Sự kiện sửa mức đang chạy). */
  xu_khoa_percent: number
}

/**
 * `[luyen_nguc]` (`core::luyen_nguc::LuyenNgucRules`): Luyện Ngục 1–4. `floors` (bản đồ nào cần nhẫn tầng nào) chỉ sửa
 * trong world.toml; ba % sửa được, có tác dụng từ trận sau.
 */
export interface LuyenNgucRules {
  /** `[bản đồ, tầng]`. */
  floors: [number, number][]
  /** % EXP thắng trận với quái ở tầng (200 = x2), trước Tăng Kinh Nghiệm và sự kiện. 1–10.000. */
  exp_percent: number
  /** % Xu thắng trận với quái ở tầng (Xu của quái và viên vàng). 0–10.000. */
  xu_percent: number
  /** % tỉ lệ ra mỗi dòng của bảng rơi theo cấp với quái Luyện Ngục (sau % sự kiện, không quá 100 %); 0 = không bốc bảng cấp. */
  band_drop_percent: number
}
