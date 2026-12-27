// Kiểu của các khoá cấu hình thêm 08/12: `battle`, `character`, `auto`, `activity`, `arena`, `clan_camp`, `clan_raid`, `ground`,
// `clan_siege`
// (game-server/crates/core/src/tuning/, docs/rules/admin.md#trận-nhân-vật-tự-động-năng-động-đấu-trường-sứ-quân). Ô "chỉ sửa
// trong world.toml" (mã bản đồ, NPC, quái, chỗ đứng, chữ dòng menu NPC, số client Unity cũng giữ) vẫn có trong JSON: server
// từ chối bản sửa đổi các ô đó (`tuning::locked`), trang chỉ hiện để xem.
import type { Currency, DropBand, RewardItem, WelfareGift } from '.'
import type { CritMode } from '@/lib/crit'
import type { MissMode } from '@/lib/miss'
import type { PrizeRules } from '@/lib/duelPrize'
import type { FirstRules } from '@/lib/firstTurn'

/** `[battle]` (`core::data::BattleRules`). Tỉ lệ 0–1 (`*_chance`, `level_gap`, `exp_gap_*`). */
export interface BattleRules {
  turn_secs: number
  /** Chỉ sửa trong world.toml: client giữ `RemoteBattleSpec.RageFull` = 100. */
  rage_full: number
  level_gap: number
  defense_k: number
  miss_scale: number
  /** Công thức hụt: `logistic` như game gốc, `ratio` theo tỉ lệ (lib/miss.ts). Bản sửa cũ thiếu ô thì logistic. */
  miss_mode?: MissMode
  /** `ratio`: Chính xác nặng gấp bấy nhiêu Né tránh. */
  miss_k?: number
  /** % hụt tối thiểu, tối đa của mọi đòn (0–100). */
  miss_min?: number
  miss_max?: number
  /** % tỉ lệ hụt đòn kiếm áp cho kỹ năng có K, 0–100 (0 = game gốc: kỹ năng luôn trúng). */
  skill_miss_rate: number
  crit_multiplier: number
  /** Trần % chí mạng mọi đòn, 0–100. */
  crit_cap: number
  /** Công thức chí mạng: `flat` như game gốc, `ratio` giảm theo Chí mạng bên bị đánh (lib/crit.ts). Bản sửa cũ thiếu ô thì flat. */
  crit_mode?: CritMode
  /** `ratio`: bên bị đánh có bấy nhiêu Chí mạng thì Chí mạng bên đánh còn một nửa. */
  crit_k?: number
  /** % Chí mạng áp cho kỹ năng có K, 0–500 (0 = game gốc: kỹ năng không chí mạng). */
  skill_crit_rate: number
  skill_crit_multiplier: number
  /** Chí mạng nhân cả K (true) hay chỉ phần kiếm. */
  skill_crit_on_k: boolean
  exp_per_drop: number
  exp_per_star: number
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

/** Tiềm năng làm chỉ số tấn công của hệ (`core::data::Potential`; `vitality` server từ chối). */
export type AttackStat = 'power' | 'agility' | 'inner' | 'vitality'

/** Một `[[element]]` (`core::data::ElementDef`), khoá `elements`: chỉ sửa số; `id`, `name` theo world.toml. */
export interface ElementDef {
  id: number
  name: string
  /** Tiềm năng gốc: Cường Lực, Thân Pháp, Nội Lực, Thể Lực. */
  start: [number, number, number, number]
  attack_stat: AttackStat
  attack_mul: number
  attack_power_mul: number
  attack_add: number
  hp_per_vitality: number
  accuracy_per_agility: number
  evasion_per_agility: number
  crit_agility_divisor: number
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
  /** Trần điểm kiếm được mỗi tuần. */
  need: number
  quest_points: number
  quest_max: number
  win_steps: number[]
  win_points: number
  boss_points: number
  boss_level: number
  /** Đổi điểm lấy vật phẩm (`[[activity.items]]`): mỗi dòng một nút trong hộp thoại Hương Lão. */
  items: ActivityItem[]
}

/**
 * Một dòng Đổi vật phẩm (`core::activity::ActivityItem`): `qty` món `item` (khoá giao dịch nếu `locked`) giá `points` điểm cộng
 * `xu` Xu (thiếu hay 0: không tốn Xu, server không ghi); mỗi người `weekly` lần mỗi tuần, cả server `slots` lần mỗi tuần. Mã
 * món không trùng giữa các dòng.
 */
export interface ActivityItem {
  item: number
  qty: number
  locked: boolean
  points: number
  xu?: number
  weekly: number
  slots: number
}

/** Một mốc thưởng tuần: hạng từ sau mốc trước tới `to`; `xu`, `items` theo bậc 1–4; `fame` danh vọng cộng thẳng vào nhân vật. */
export interface WeeklyTier {
  to: number
  fame: number
  xu: number[]
  items: RewardItem[][]
}

/** Thẻ danh hiệu (`[[arena.titles]]`, `core::titles::TitleCard`): dùng món `item` thì đeo danh hiệu `title` (mã vật phẩm) `days` ngày. */
export interface TitleCard {
  item: number
  title: number
  days: number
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
  /** Danh vọng mỗi ngày đủ trận (cộng thẳng vào nhân vật khi gửi thư thưởng ngày). */
  daily_fame: number
  week_opponents: number
  weekly_rewards: WeeklyTier[]
  signup_label: string
  leave_label: string
  points_label: string
  board_label: string
}

/**
 * `[arena]` (`core::arena::ArenaRules`). Sửa được: `rules_text`, `reward_text`, `cooldown_secs`, `ranked` trừ chữ dòng menu, `titles`,
 * `first`, `prize`.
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
  /** Thẻ danh hiệu Đấu Trường (sửa được hết). */
  titles: TitleCard[]
  /** Ai đi trước trong trận hai người chơi (`[arena.first]`; bản lưu trước 12/12 không có thì server lấy theo world.toml). */
  first?: FirstRules
  /** Phần thưởng khiêu chiến (`[arena.prize]`; bản lưu trước 19/12 không có thì server lấy theo world.toml). */
  prize?: PrizeRules
}

/** `[arena.first]` (`core::arena::FirstRules`): kiểu và tỉ lệ ở `@/lib/firstTurn`. */
export type { FirstBy, FirstRules } from '@/lib/firstTurn'
/** `[arena.prize]` (`core::arena::PrizeRules`). */
export type { PrizeRules } from '@/lib/duelPrize'

export type TacticEffect = 'none' | 'mob_exp' | 'map_xu' | 'raid_power' | 'raid_turns' | 'raid_merit' | 'warlord_merit' | 'renown'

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
  warlord_reward: RewardItem[]
  return_secs: number
  check_secs: number
  exp_permille: number
  stage_prestige: number
  chief_prestige: number
  chief_fund: number
  end_merit: number
  merit_every: number
  reward: RewardItem[]
}

/**
 * Một châu của `[clan_siege]` (`core::clan::siege::ChauDef`). Chỉ sửa trong world.toml: mã, tên, bản đồ, NPC châu.
 */
export interface ChauDef {
  /** Mã châu 1–12 theo thứ tự bảng của game gốc. */
  id: number
  name: string
  /** Bản đồ của châu (Công thành đánh ở khu riêng của bản đồ này). */
  map: number
  /** NPC châu (dòng "Vào Công thành" / "Rời Công thành") đứng ở `map`. */
  npc: number
  /** Cấp map: thuế châu và cấp quái thủ thành. */
  level: number
  /** +% Xu nhặt được của thành viên. */
  xu_percent: number
  /** Tỉ lệ ra dòng Đá của bảng rơi (%) cho thành viên; 0 là như thường (20%). */
  stone_percent: number
  /** Lượt Tiễu phỉ, Phỉ tướng thêm mỗi tuần của sứ quân giữ châu. */
  raid_turns: number
  warlord_turns: number
}

/**
 * `[clan_siege]` (`core::clan::siege::SiegeRules`): tranh hùng 12 châu (Công thành, đánh quái thủ thành). Chỉ sửa trong
 * world.toml: chữ hai dòng NPC châu, quái Lính / Tướng, mã, tên, bản đồ, NPC của từng châu (cấp, quyền lợi sửa được).
 */
export interface SiegeRules {
  /** Ngày khởi binh được, 0 = thứ Hai … 6 = Chủ nhật; mọi ngày phải trước `siege_day`. */
  declare_days: number[]
  /** Ngày Công thành (0 = thứ Hai … 6 = Chủ nhật). */
  siege_day: number
  /** Giờ Công thành: phút trong ngày, giờ Việt Nam (1140 = 19:00). */
  start_minute: number
  end_minute: number
  /** Chỉ sửa trong world.toml. */
  enter_label: string
  leave_label: string
  /** Quái thủ thành Lính, Tướng (0: tắt): chỉ sửa trong world.toml. */
  soldier: number
  general: number
  /** Điểm mỗi trận thắng Lính, Tướng. */
  soldier_points: number
  general_points: number
  /** Điểm tối thiểu để chiếm châu. */
  min_points: number
  /** Quái mang cấp map của châu: chỉ số khai ở `base_level` nhân `(cấp / base_level)^…_pow`. */
  base_level: number
  hp_pow: number
  attack_pow: number
  defense_pow: number
  /** ‰ EXP trận thắng quái thủ thành so với quái thường cùng cấp. */
  exp_permille: number
  /** Thuế châu mỗi tuần vào quỹ: `tax_xu + tax_xu_per_level × cấp map` Xu quân lương và `tax_prestige` Thanh thế. */
  tax_xu: number
  tax_xu_per_level: number
  tax_prestige: number
  /** Quà Chủ soái mỗi tuần giữ châu (thư, khoá giao dịch). */
  leader_reward: RewardItem[]
  /** Ngày ở sứ quân tối thiểu để có quyền lợi. */
  stay_days: number
  /** Quân công cho mỗi người có điểm của sứ quân chiếm (giữ) được châu. */
  win_merit: number
  /** Server kiểm giờ mỗi bấy nhiêu giây. */
  check_secs: number
  chau: ChauDef[]
}

/**
 * `[ground]` (`core::ground::GroundRules`): đồ rơi trên đất. Server đọc lại mỗi lần dùng (`Ground::set_rules`), không cần
 * khởi động lại. `xu_percent` chỉ sửa trong world.toml: mức gốc Xu đang chạy do trang Sự kiện giữ.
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
  xu_percent: number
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
  /** % Xu thắng trận với quái ở tầng (Xu của quái) và điểm Thanh vàng của viên vàng. 0–10.000. */
  xu_percent: number
  /** % tỉ lệ ra của bảng rơi riêng với quái Luyện Ngục (sau % sự kiện, không quá 100 %); 0 = không bốc bảng cấp. */
  band_drop_percent: number
  /**
   * Bảng rơi theo cấp riêng của quái Luyện Ngục (cùng dạng `drop_bands`, mặc định kiểu rương trong world.toml). Quái Luyện
   * Ngục chỉ bốc bảng này, không bao giờ bốc Bảng rơi theo cấp chung. Không có hay rỗng khi lưu: server chạy bảng của
   * world.toml. Server không gửi trường khi rỗng, nên xoá hết thì bỏ trường.
   */
  drop_bands?: DropBand[]
}

/**
 * `[login_notice]` (`core::login_notice::LoginNoticeRules`, docs/rules/login-notice.md): hộp thông báo game hiện ở màn Đăng
 * nhập, một lần mỗi lần mở app (đổi lời thì hiện lại).
 */
export interface LoginNoticeRules {
  /** Bật: game hiện hộp. Bật mà trống lời thì server không gửi. */
  show: boolean
  /** Tiêu đề, tối đa 40 ký tự; trống: hộp ghi "Thông báo". */
  title: string
  /** Lời, tối đa 300 ký tự và 8 dòng. */
  text: string
}

/**
 * `[package_guard]` (`core::package_guard::PackageGuardRules`, docs/rules/package-guard.md): các nhóm app nguy hiểm riêng
 * cho Android và iOS. Game quét gói trong máy ở màn Đăng nhập; máy có gói của một nhóm thì game hiện lời nhắn của nhóm.
 */
export interface PackageGuardRules {
  /** Công tắc chung. Tắt: server không gửi danh sách, không chặn ai. */
  enabled: boolean
  /** Nhóm của Android: `packages` là tên gói (`com.example.app`). */
  android: PackageGroup[]
  /** Nhóm của iOS: `packages` là tên đường dẫn (`cydia` cho `cydia://`), chữ thường. */
  ios: PackageGroup[]
}

/** Một nhóm gói cùng lời nhắn (`core::package_guard::PackageGroup`). */
export interface PackageGroup {
  /** Tên nhóm, chỉ trang quản trị thấy; tối đa 40 ký tự, một dòng. */
  name: string
  /** Cho vào game: hộp cảnh báo có nút OK. Không: hộp không có nút, server từ chối đăng nhập. */
  allow: boolean
  /** Lời nhắn game hiện, tối đa 200 ký tự và 6 dòng. */
  message: string
  /** Tối đa 50 gói, không trùng; nhóm không có gói nào thì không gửi xuống game. */
  packages: string[]
}

/** `[pin_lock]` (`core::pin_lock::PinLockRules`): khoá đồ bằng mã 4 số. */
export interface PinLockRules {
  /** Nhập đúng mã thì đồ mở khoá chừng này giờ rồi tự khoá lại, 1–168; người chơi tự chọn số khác được. */
  open_hours: number
}

/**
 * `[profile]` (`core::profile::ProfileRules`, docs/rules/profile.md): Đổi tên và Ngoại hình ở menu ba gạch của game. Loại
 * tiền theo `wallet::Currency` (0 Xu, 2 Kim); giá 0 là miễn phí, tối đa 1.000.000.000.
 */
export interface ProfileRules {
  rename_enabled: boolean
  rename_currency: Currency
  rename_price: number
  look_enabled: boolean
  look_currency: Currency
  look_price: number
}

/** Thưởng một lần đổi Thanh vàng: loại tiền (0 Xu, 2 Kim) và số, 1–1.000.000.000. */
export interface GoldBarReward {
  currency: Currency
  amount: number
}

/**
 * `[gold_bar]`: Thanh vàng. Thỏi vàng ăn được trong trận thắng quái cộng điểm vào thanh của nhân vật; đủ `cap` thì server
 * tự trừ `cap` và trả thưởng. Sửa hết được, có tác dụng từ trận thắng sau.
 */
export interface GoldBarRules {
  /** Điểm mỗi thỏi vàng, 0–1.000 (0 = thỏi vàng không cộng điểm). */
  points_per_gold: number
  /** Mức đầy, 100–1.000.000.000. */
  cap: number
  /** Kỳ tính "lần đầu": tuần (từ 00:00 thứ Hai) hay tháng (từ 00:00 ngày 1), giờ Việt Nam. Sang kỳ mới điểm giữ nguyên. */
  period: 'week' | 'month'
  /** Thưởng lần đổi đầu tiên của tài khoản trong kỳ. */
  first: GoldBarReward
  /** Thưởng các lần đổi sau trong cùng kỳ. */
  next: GoldBarReward
  /** `true` (mặc định): thưởng gửi vào Hòm thư, người chơi tự nhận; `false`: cộng thẳng vào ví. */
  via_mail: boolean
}

/**
 * `[clan_rules]` (`core::clan::ClanRules`, docs/rules/clan.md#lọc-từ-cấm): từ cấm của tên sứ quân, cáo thị, chat sứ quân và
 * thưởng sứ quân sau mỗi phiên boss thế giới. Sửa hết được; server đọc lại mỗi lần dùng.
 */
export interface ClanRules {
  filter: WordFilter
  boss: BossReward
}

/**
 * `[clan_core]` (`core::clan::ClanCore`, docs/rules/clan.md#số-và-luật): luật chung của sứ quân. Bảng lên cấp có đúng 9 ô
 * (ô 0 = cấp 1→2), bảng theo cấp đúng 10 ô (ô 0 = cấp 1); cấp tối đa giữ 10. Sửa hết được; lưu xong có tác dụng ngay.
 */
export interface ClanCore {
  /** Phí lập (Kim) và cấp nhân vật cần. */
  create_fee: number
  create_level: number
  /** Thanh thế cần (không tiêu) để lên cấp kế; không giảm dần. */
  prestige_need: number[]
  /** Quân lương (Xu) tiêu khi lên cấp kế. */
  upgrade_cost: number[]
  /** Duy trì mỗi tuần (Xu quân lương) theo cấp; 0 là miễn phí. */
  upkeep: number[]
  /** Quân số tối đa theo cấp; không giảm dần. */
  capacity: number[]
  donate_min: number
  xu_per_merit: number
  donate_merit_week: number
  strategists_max: number
  commanders_max: number
  /** Quân công tuần để lên / giữ Tinh binh lúc sang tuần. */
  elite_merit: number
  /** Thanh thế từ trận thắng quái tối đa mỗi người mỗi tuần. */
  win_prestige_week: number
  goal_wins: number
  goal_activity: number
  /** Thanh thế thưởng mỗi mục tiêu tuần (cả mục tiêu 3 Tiễu phỉ). */
  goal_prestige: number
  applications_per_player: number
  applications_per_clan: number
  invite_seconds: number
}

/** Danh sách từ cấm và cách so (`core::chat::WordFilter`). */
export interface WordFilter {
  /** Một từ hay nhiều từ cách nhau bằng dấu cách; so cả từ, không phân biệt hoa thường. */
  words: string[]
  /** Bỏ dấu tiếng Việt trước khi so. */
  fold_tones: boolean
  /** So thêm sau khi bỏ mọi dấu cách, dấu chấm ("v.c.l"). */
  joined: boolean
}

/** Thưởng sứ quân sau một phiên boss thế giới (`core::clan::BossReward`). Max 0 là không chặn. */
export interface BossReward {
  prestige: number
  prestige_max: number
  fund: number
  fund_max: number
  merit: number
  lead_prestige: number
  reached_only: boolean
  on_escape: boolean
}

/**
 * Trọng số chọn nước của quái (`match3::AiWeights`, docs/rules/battle.md#quái-chọn-nước): mỗi nước có điểm = Σ `piece[k]` × số
 * viên loại k của đợt đầu + `cascade` × số viên các đợt sau + `extra_turn` nếu được thêm lượt + `first_found` nếu là nước đầu
 * tiên khi quét; quái bốc thăm theo e^điểm. `piece`: kiếm, tim, âm dương, đào, giọt, sao, vàng.
 */
export interface AiWeights {
  piece: [number, number, number, number, number, number, number]
  cascade: number
  extra_turn: number
  first_found: number
}

/** Một bậc độ khôn: quái thường cấp ≤ `max_level` (và lớn hơn bậc trước) chọn nước theo `ai`. */
export interface AiTier {
  max_level: number
  ai: AiWeights
}

/** Khoá `mob_ai` (`[[ai_tier]]` + `[ai_boss]` của world.toml): bậc cấp tăng dần và độ khôn của boss bản đồ. */
export interface MobAiRules {
  tiers: AiTier[]
  boss: AiWeights
}

// `clan_war`

/** Một bậc Liên Trảm: từ trận thắng liên tiếp thứ `from` trở đi cộng thêm `points`. */
export interface StreakStep {
  from: number
  points: number
}

/** Tấn công, P.Thủ của Đại Thú Vương trong trận của người từ cấp `min_level`. */
export interface WarTier {
  min_level: number
  attack: number
  defense: number
}

/** Quà các hạng `from`…`to` của một bảng: mỗi thành viên đủ điều kiện một thư. */
export interface RankPrize {
  from: number
  to: number
  xu: number
  items: RewardItem[]
}

/**
 * `[clan_war]` (`core::clan::war::WarRules`): Tranh Bá Sứ Quân. Chỉ sửa trong world.toml: bản đồ, NPC vào / rời và chữ
 * dòng, chỗ về, mã spawn Đại Thú Vương (`tuning::pinned::war`).
 */
export interface WarRules {
  enabled: boolean
  /** 0 = thứ Hai … 6 = Chủ nhật; các giờ là phút trong ngày, giờ Việt Nam. */
  day: number
  open_minute: number
  start_minute: number
  switch_minute: number
  entry_end_minute: number
  end_minute: number
  map: number
  enter_npc: number
  enter_label: string
  leave_npc: number
  leave_label: string
  leave_map: number
  leave_x: number
  leave_y: number
  spots: [number, number][]
  min_level: number
  zones: number
  zone_max: number
  clan_zone_max: number
  hold_secs: number
  boss_spawn: number
  boss_hp: number
  boss_respawn_secs: number
  boss_spots: [number, number][]
  boss_tiers: WarTier[]
  win_points: number
  streak_bonus: StreakStep[]
  end_streak_min: number
  end_streak_points: number
  protect_secs: number
  same_foe_max: number
  /** Người thua bỏ chạy / rớt mạng / treo máy trước khi hai bên cùng đi đủ ngần này lượt: người thắng không điểm, không chuỗi; 0 = tắt, tối đa 100. */
  min_turns_for_points: number
  same_device_points: boolean
  /** Cùng máy = đã vào game từ cùng máy trong ngần này ngày (đọc lúc vào chiến trường), 1–365. */
  same_device_days: number
  announce_every: number
  first: import('@/lib/firstTurn').FirstBy
  stay_days: number
  min_merit: number
  /** Quân công cho người tham gia buổi (đánh boss hay một trận Tàn Sát), mỗi tuần một lần; 0 = không cộng. */
  join_merit: number
  boss_prizes: RankPrize[]
  pk_prizes: RankPrize[]
  check_secs: number
  flush_secs: number
  settle_grace_secs: number
}
