// Kiểu khớp JSON của API quản trị (game-server/crates/admin/src/*.rs, camelCase như ola).
// Tài liệu đầy đủ: game-server/docs/admin-openapi.json, Swagger UI ở /swagger của cổng quản trị.

import type { Restored } from "./alerts";
import type { CritMode } from "@/lib/crit";
import type { MissMode } from "@/lib/miss";
import type { AiWeights, CharacterRules, ElementDef } from "./rules";

/** Mọi response bọc dạng này; `api/http.ts` bóc `data` ra trước khi tới services. */
export interface ApiResponse<T> {
  success: boolean;
  status: number;
  traceId: string;
  timestamp: string;
  path: string;
  data?: T;
  error?: string;
}

export interface Page<T> {
  items: T[];
  total: number;
  limit: number;
  offset: number;
}

export interface Status {
  protocol: number;
  uptimeSecs: number;
  online: number;
  store: string;
  maps: number;
  npcs: number;
  quests: number;
  items: number;
  mobs: number;
  sessions: number;
  now: number;
}

export interface SessionInfo {
  /** Tên đăng nhập (như `actor` trong lịch sử thao tác). */
  actor: string;
  username: string;
  /** Hết hạn access token đang dùng, ms Unix. */
  expiresAt: number;
  /** Vai trò (`owner`, `operator`, `balance`, `viewer`) và tên hiện. */
  role: string;
  roleName: string;
  /** Quyền có hiệu lực (Super admin: mọi quyền; Admin thường: các quyền đã tích), lib/perms.ts. */
  perms: string[];
}

/** Access token từ POST /auth/login, /auth/refresh (refresh token nằm trong cookie HttpOnly). */
export interface TokenInfo {
  /** JWT, gửi bằng `Authorization: Bearer`. */
  accessToken: string;
  tokenType: 'Bearer';
  /** Số giây còn sống. */
  expiresIn: number;
  /** Hết hạn, ms Unix. */
  expiresAt: number;
  username: string;
}

/** Một tài khoản quản trị (GET /admin-accounts); không bao giờ có mật khẩu. */
export interface AdminAccountRow {
  id: number;
  username: string;
  locked: boolean;
  createdAt: number;
  lastLoginAt: number | null;
  passwordChangedAt: number;
  /** Số phiên đăng nhập đang mở. */
  sessions: number;
  /** Tài khoản của người đang xem. */
  me: boolean;
  /** `super` Super admin, `admin` Admin thường. */
  role: string;
  roleName: string;
  /** Quyền có hiệu lực (Admin thường: các quyền đã tích). */
  perms: string[];
}

/** GET /admin-accounts/roles: hai loại tài khoản, nhóm quyền, quyền riêng tích được. */
export interface RolesCatalog {
  roles: { id: string; name: string; description: string; perms: string[] }[];
  groups: { id: string; name: string; view: string; edit: string | null }[];
  special: { id: string; name: string; description: string }[];
}

export interface MapPlayer {
  id: number;
  name: string;
  level: number;
  x: number;
  y: number;
  battle: boolean;
}

export interface MapRow {
  id: number;
  name: string;
  width: number;
  height: number;
  players: MapPlayer[];
}

export interface PlayerRow {
  /** Mã nhân vật; `null`: tài khoản chưa tạo nhân vật (chỉ có khi lọc `character` là `without` hay `any`), lúc đó tên
   * và bản đồ trống, cấp, hệ, tiền là 0. */
  id: number | null;
  /** ID người chơi thấy trong game (Bản thân, Cài đặt) = 100000000 + mã; `null` khi chưa tạo nhân vật. */
  gameId: number | null;
  name: string;
  level: number;
  map: number;
  mapName: string;
  username: string;
  online: boolean;
  /** 1 Hỏa, 2 Lôi, 4 Thủy. */
  element: number;
  xu: number;
  kim: number;
  goldBar: number;
  /** Tài khoản đang bị khoá. */
  locked: boolean;
  /** Tài khoản đánh dấu clone. */
  clone: boolean;
  clanId: number | null;
  clanName: string | null;
  /** Nền tảng trong báo cáo thiết bị mới nhất (`unknown` khi chưa có), mã như `PLATFORM_LABELS`. */
  platform: string;
}

export interface Line {
  stat: string;
  base: number;
  plus: number;
  /** Dòng tính bằng % (thú cưng): hiện "Sinh lực 3%". */
  pct?: boolean;
  /** Dòng thêm của Khai Linh (thú cưng). */
  spirit?: boolean;
  /** Phần bảo thạch khảm và % sao thêm vào dòng; tổng = base + plus + gem. Server cũ không gửi. */
  gem?: number;
}

/** Một lỗ đã khảm của món (`GemOut`). */
export interface ItemGem {
  /** Lỗ, từ 0. */
  hole: number;
  /** Loại đá 1–10 (mã vật phẩm = 900 + loại − 1). */
  kind: number;
  /** Tên viên đá (tên vật phẩm). */
  kindName: string;
  level: number;
  /** Tên chỉ số viên đá cộng. */
  stat: string;
  /** Số cộng thẳng của viên đá (chưa nhân % sao). */
  value: number;
}

export interface Item {
  slot: number;
  itemId: number;
  name: string;
  qty: number;
  durability: number;
  maxDurability: number;
  locked: boolean;
  plus: number;
  element: number;
  elementName: string;
  quality: number;
  qualityName: string;
  roll: number;
  lines: Line[];
  /** Loại món như `GET /items`: Trang bị, Đá, Bùa, Dùng được, Khác. */
  kind: string;
  /** Ô mặc (`EQUIP_SLOTS`); `null` với món không phải trang bị. */
  equipSlot: number | null;
  /** Cấp cần để mặc; 0 với món không phải trang bị. */
  level: number;
  /** Chỉ cho nam (0) hay nữ (1); `null` là cả hai. */
  gender: number | null;
  /** Số lần Khai Linh của thú cưng; `null` với món khác. */
  spiritLevel: number | null;
  /** Hạn dùng của cải trang, đọc bằng `termOf` (`lib/term.ts`); server cũ không gửi. */
  term?: number;
  /** Trang bị cùng hệ với nhân vật (chỉ túi và đồ đang mặc của một nhân vật). */
  elementMatch: boolean;
  /** % thưởng đúng hệ theo phẩm chất; 0 khi không đúng hệ. */
  matchPercent: number;
  /** Món đang mặc nằm trong bộ cùng hệ đang chạy. */
  setActive: boolean;
  /** Số lỗ đã đục (0–6); server cũ không gửi. */
  holes?: number;
  /** Số sao (0–10), mỗi sao cộng % chỉ số theo `smith.gem.stars`. */
  stars?: number;
  /** Các lỗ đã khảm (lỗ trống không có trong danh sách). */
  gems?: ItemGem[];
}

export interface Character {
  id: number;
  /** ID người chơi thấy trong game = 100000000 + mã. */
  gameId: number;
  name: string;
  element: number;
  elementName: string;
  level: number;
  exp: number;
  expToNext: number;
  hp: number;
  xu: number;
  kim: number;
  map: number;
  mapName: string;
  x: number;
  y: number;
  points: number;
  skillPoints: number;
  expX2Until: number;
  /** Ẩn Binh Phù: không nhận EXP khi đánh tới lúc này (ms Unix), 0 là không khoá. */
  expLockUntil: number;
  /** Danh vọng (Đấu Trường: thưởng ngày, thưởng tuần). */
  fame: number;
  /** Điểm đang có trên Thanh vàng của nhân vật (khoá `gold_bar`); chỉ xem, không sửa ở đây. */
  goldBar: number;
  /** Danh hiệu đang đeo (mã vật phẩm danh hiệu, 0 = không đeo), tên; còn tác dụng khi `titleUntil` (ms Unix) chưa qua. */
  title: number;
  titleName: string;
  titleUntil: number;
  /** Sổ danh hiệu: mọi dòng đang lưu theo mã, kể cả dòng đã hết hạn mà server chưa bỏ. */
  titles: OwnedTitle[];
  /** Giờ máy chủ lúc trả lời (ms Unix): hạn còn lại tính theo giờ này, không theo đồng hồ của trình duyệt. */
  now: number;
}

/** Một danh hiệu trong Sổ danh hiệu của nhân vật. */
export interface OwnedTitle {
  /** Mã vật phẩm danh hiệu. */
  title: number;
  name: string;
  /** Hạn, ms Unix. */
  until: number;
  /** Đang đeo. */
  worn: boolean;
  /** Đã hết hạn lúc `now` (người chơi không còn thấy). */
  expired: boolean;
}

export interface Stats {
  potentials: number[];
  potentialNames: string[];
  alloc: number[];
  attack: number;
  defense: number;
  accuracy: number;
  evasion: number;
  crit: number;
  maxHp: number;
}

export interface Quest {
  id: number;
  name: string;
  step: number;
  steps: number;
  stepText: string;
  progress: number;
  need: number;
  done: boolean;
}

export interface Account {
  username: string;
  fullName: string;
  birthDate: string;
  /** Che; đầy đủ ở `GET /accounts/{username}/email-verify` (quyền Lệnh). */
  email: string;
  /** ms Unix; null: chưa xác minh Gmail. */
  emailVerifiedAt: number | null;
  lockedUntil: number | null;
  lockReason: string | null;
  locked: boolean;
  /** Quản trị đánh dấu là nick clone (`PUT /accounts/{username}/clone`); mã quà chặn clone từ chối tài khoản này. */
  clone: boolean;
}

export interface PlayerPinLock {
  /** Số phút tự khoá sau khi nhập đúng mã; 0: không tự khoá. */
  autoMinutes: number;
  /** Đang mở tới lúc này (ms Unix), chỉ trên máy đã nhập mã; số rất lớn khi không tự khoá. */
  openUntil: number;
  /** Số lần nhập sai liền nhau. */
  fails: number;
  /** Chưa được nhập mã tới lúc này (ms Unix). */
  blockedUntil: number;
}

/** Vì sao hết lượt leo Thập Nhị Ải. */
export type TrialEnd = "won" | "lost" | "quit" | "day" | "dropped";

/** Lượt leo Thập Nhị Ải của hôm nay. */
export interface PlayerTrial {
  started: number;
  /** Cấp lúc xuất trận. */
  level: number;
  cleared: number;
  gates: number;
  /** null: đang leo dở. */
  end: TrialEnd | null;
}

export interface PlayerDetail {
  character: Character;
  online: boolean;
  live: MapPlayer | null;
  stats: Stats;
  bag: Item[];
  /** Kho đồ ở NPC Ngọc Nga, chỉ đọc; server cũ không gửi. */
  stash?: Item[];
  /** Khoá đồ bằng mã 4 số (túi, kho, tiền); null khi chưa đặt mã, server cũ không gửi. */
  pinLock?: PlayerPinLock | null;
  /** null khi hôm nay chưa leo; server cũ không gửi. */
  trial?: PlayerTrial | null;
  equipment: Item[];
  skills: { id: number; name: string; level: number }[];
  quests: Quest[];
  daily: {
    day: string | null;
    taken: number;
    quest: { questId: number; level: number; progress: number; target: number } | null;
  };
  welfare: {
    month: number;
    daysChecked: number;
    monthClaimed: number[];
    levelClaimed: number[];
    onlineDay: string | null;
    onlineSecs: number;
    onlineClaimed: number[];
  };
  unreadMail: number;
  account: Account;
  /** Luật lên cấp, để form Sửa xem trước ô Cộng EXP (cùng phép tính `characters::gain_exp` của máy chủ). */
  leveling: Leveling;
  /** Báo cáo thiết bị mới nhất (game-server/docs/rules/device.md); null khi client chưa gửi (bản cũ). */
  device: DeviceInfo | null;
  /** Mọi máy tài khoản đã đăng nhập trong `devicesDays` ngày lịch sử còn giữ, lần cuối mới trước. */
  devices: AccountDevice[];
  /** Số ngày lịch sử đăng nhập còn giữ (`GAME_LOG_DAYS`). */
  devicesDays: number;
}

/** Một máy tài khoản đã đăng nhập (lịch sử đăng nhập, game-server/docs/rules/device.md#mã-máy). */
export interface AccountDevice {
  /** Mã máy đã băm (32 hex). */
  id: string;
  platform: string;
  platformName: string;
  /** Tên máy, hệ điều hành của lần mới nhất có tên máy; rỗng: chỉ có dòng cũ không ghi tên máy. */
  model: string;
  os: string;
  /** Số lần vào được (mật khẩu, mã ghi nhớ, đăng ký). */
  count: number;
  /** Số lần không vào được (sai mật khẩu, mã xác nhận, khoá…). */
  fails: number;
  firstAt: number;
  lastAt: number;
  /** Số tài khoản khác đã đăng nhập từ máy này trong cùng khoảng. */
  others: number;
}

export interface DeviceFlagName {
  code: string;
  name: string;
}

/** Ô "Thiết bị": DeviceReport mới nhất client gửi (client tự báo, không tin tuyệt đối). */
export interface DeviceInfo {
  platform: string;
  platformName: string;
  appVersion: string;
  model: string;
  os: string;
  /** Mã máy đã băm (32 hex); rỗng: client không đọc được. */
  deviceId: string;
  /** Cờ thấy; rỗng là không thấy gì trong các cờ đã kiểm. */
  flags: DeviceFlagName[];
  /** Cờ client kiểm được (cờ không có ở đây là chưa biết). */
  checked: DeviceFlagName[];
  evidence: string[];
  firstAt: number;
  at: number;
  reports: number;
}

export interface Leveling {
  /** `expToNext[i]` = EXP cần để từ cấp `i + 1` lên cấp sau; số dòng là cấp tối đa. */
  expToNext: number[];
  pointsPerLevel: number;
  skillPointsPerLevel: number;
}

export interface StuckRow {
  questId: number;
  name: string;
  step: number;
  stepText: string;
  players: number;
}

export interface AuditRow {
  id: number;
  at: number;
  actor: string;
  action: string;
  target: string | null;
  request: unknown;
  result: unknown;
  ok: boolean;
}

export interface ItemDef {
  id: number;
  name: string;
  kind: string;
  stack: number;
  level: number;
  rollable: boolean;
  /** Giá cửa hàng mua lại (Xu). */
  sell?: number;
  /** Trang bị chỉ cho nam (0) hay nữ (1). */
  gender?: number | null;
  /** Ô mặc của trang bị (`EquipSlot` của server: hat, armor, weapon, ring, shoes, necklace, wing, pet); null khi không phải trang bị. */
  slot?: string | null;
  /** Trang bị cố định: không ra ở rơi theo cấp, chế đồ ngẫu nhiên. */
  fixed?: boolean;
}

export interface MobDef {
  id: number;
  name: string;
  level: number;
  element: number;
  hp: number;
  boss: boolean;
}

export interface Listing {
  id: number;
  item: Item;
  price: number;
  /** Tiền của giá: `xu` hay `kim` (Kim). */
  currency: "xu" | "kim";
  sellerId: number;
  seller: string;
  listedAt: number;
  expiresAt: number;
  expired: boolean;
}

export interface Boss {
  spawn: number;
  name: string;
  map: number;
  mapName: string;
  phase: "waiting" | "open" | "killed" | "escaped";
  session: number;
  hp: number;
  maxHp: number;
  fighting: number;
  players: number;
  started: number;
  endsAt: number | null;
  nextOpen: number;
  daily: string | null;
  openMins: number;
}

/** Bảng sát thương của boss thế giới (GET /bosses/{spawn}/board): mỗi bậc tối đa 64 dòng. */
export interface BossBoard {
  spawn: number;
  phase: Boss["phase"];
  session: number;
  started: number;
  hp: number;
  maxHp: number;
  killer: { id: number; name: string; tier: number; damage: number } | null;
  tiers: BossBoardTier[];
}

export interface BossBoardTier {
  tier: number;
  minLevel: number;
  /** 0: không giới hạn trên. */
  maxLevel: number;
  /** Sát thương tối thiểu để có quà tham gia. */
  threshold: number;
  /** Số người đã gây sát thương trong bậc. */
  count: number;
  /** Số người đủ ngưỡng và tổng sát thương của cả bậc (không chỉ các dòng của `rows`). */
  reached: number;
  totalDamage: number;
  /** Tối đa 64 dòng đầu. */
  rows: { rank: number; id: number; name: string; level: number; damage: number }[];
}

/**
 * Một phiên boss thế giới đã xong (GET /bosses/history): server giữ mãi mọi phiên (khác game gốc, chủ game chọn 08/12).
 * `id` là mã lịch sử (duy nhất); `session` là số phiên của lần chạy server (đếm lại sau khi server khởi động lại).
 */
export interface BossSession {
  id: number;
  spawn: number;
  bossName: string;
  mapName: string;
  session: number;
  started: number;
  ended: number;
  outcome: "killed" | "escaped";
  /** Máu còn lúc hết phiên (0 khi bị hạ) và máu tối đa. */
  hp: number;
  maxHp: number;
  /** Mọi người đã vào (kể cả 0 sát thương). */
  participants: number;
  killer: { id: number; name: string; tier: number; damage: number } | null;
  /** Hạng 1 của mỗi bậc có người, bậc tăng dần. */
  leaders: BossSessionLeader[];
}

export interface BossSessionLeader {
  tier: number;
  minLevel: number;
  /** 0: không giới hạn trên. */
  maxLevel: number;
  id: number;
  name: string;
  level: number;
  damage: number;
}

/**
 * Một lần đổi Thanh vàng (GET /gold-bar/history): thanh của nhân vật đủ `cap` điểm thì server tự trừ `cap` và trả thưởng.
 * Lần đầu của tài khoản trong kỳ là `first`, các lần sau là `next` (khoá `gold_bar`).
 */
export interface GoldBarExchange {
  id: number;
  /** ms Unix. */
  at: number;
  /** Tài khoản. */
  username: string;
  characterId: number;
  /** Tên nhân vật; rỗng khi nhân vật đã bị xoá. */
  name: string;
  /** `YYYY-MM-DD`: ngày đầu của kỳ (tuần hay tháng, giờ Việt Nam) lần đổi này tính vào. */
  periodStart: string;
  tier: "first" | "next";
  currency: Currency;
  amount: number;
  /** Mức đầy dùng cho lần đổi này. */
  cap: number;
  /** Điểm trên thanh trước và sau lần đổi (`after` = `before` − `cap`). */
  before: number;
  after: number;
}

/** Bộ lọc của GET /gold-bar/history: `name`, `username` là tiền tố không phân biệt hoa thường; `from` ≤ lúc đổi < `to` (ms Unix). */
export interface GoldBarHistoryFilter {
  characterId?: number;
  name?: string;
  username?: string;
  from?: number;
  to?: number;
}

/** Chi tiết một phiên (GET /bosses/history/{id}): mọi bậc, mọi dòng (không cắt 64 như bảng đang mở). */
export interface BossSessionDetail extends BossSession {
  tiers: BossSessionTier[];
}

export interface BossSessionTier {
  tier: number;
  minLevel: number;
  /** 0: không giới hạn trên. */
  maxLevel: number;
  threshold: number;
  /** Số dòng có hạng. */
  count: number;
  reached: number;
  totalDamage: number;
  rows: { rank: number; id: number; name: string; level: number; damage: number; reached: boolean }[];
}

// ---- Boss bản đồ máu chung (GET /map-bosses, mục cấu hình `map_bosses`) ----

/** Một dòng `[[map_boss]]` (cùng dạng `/config/map_bosses`). */
export interface MapBossDef {
  spawn: number;
  enabled: boolean;
  /** `null`: máu của quái. */
  hp: number | null;
  zones: number[];
  /** 0: mọi khu của `zones`. */
  count: number;
  /** `null`: thời gian ra của spawn. */
  respawn_secs: number | null;
  /** Chỗ đứng (x, y) bốc mỗi lần một con ra; không có: x, y của spawn. Màn này không sửa, giữ nguyên khi lưu. */
  spots?: [number, number][];
  /** Boss lang thang: mọi boss cùng `roam` là một con của cả server (docs/rules/boss.md#boss-lang-thang). Màn này không
   * sửa, giữ nguyên khi lưu. */
  roam?: string;
  /** Yêu Ma Loạn Thế (`roam`): đánh theo lượt hay tính giờ; không có: theo lượt. */
  fight?: 'turns' | 'timed';
  /** Yêu Ma, trận theo lượt: mỗi đòn [ít, nhiều]% máu tối đa của người chơi; không có: [10, 15]. */
  turn_blow_pct?: [number, number] | null;
  /** Yêu Ma, trận theo lượt: % đòn đấm chết luôn; không có: 3. */
  turn_kill_pct?: number | null;
  /** Yêu Ma còn sống: số giây giữa hai lần nhắc cả server, 0 là không nhắc; không có: 600. */
  remind_secs?: number | null;
  /** Boss lang thang, trận tính giờ: mỗi đòn [ít, nhiều]% máu tối đa của người chơi; không có: [30, 50]. */
  blow_pct?: [number, number] | null;
  /** Boss lang thang, trận tính giờ: % đòn đấm chết luôn; không có: 10. */
  kill_pct?: number | null;
  /** Boss lang thang: sát thương tối thiểu để được chia quà; không có: 10.000. */
  loot_min?: number | null;
  /** Boss lang thang chết: các loại phần quà, mỗi người đủ sát thương được tối đa một phần; không có: không ai được gì. */
  prizes?: RoamPrize[];
  /** Boss lang thang chết: quà kết liễu, người hạ boss (đủ sát thương) được thêm một món; không có: không có quà này. */
  last_hit?: RoamPick[];
}

/** Một món có thể ra trong một phần quà của boss lang thang (mã 40, 42 là tiền). */
export interface RoamPick {
  item: number;
  qty: number;
  /** Trọng số bốc trong phần quà. */
  weight: number;
  locked: boolean;
}

/** `count` phần giống nhau; người nhận một phần được đúng một món trong `picks`. */
export interface RoamPrize {
  count: number;
  picks: RoamPick[];
}

export interface MapBossLive {
  zone: number;
  hp: number;
  maxHp: number;
  fighters: number;
  /** Chỗ đứng của lần xuất hiện này. */
  x: number;
  y: number;
}

export interface MapBossRow {
  spawn: number;
  name: string;
  mob: number;
  level: number;
  map: number;
  mapName: string;
  enabled: boolean;
  zones: number[];
  count: number;
  hp: number | null;
  respawnSecs: number | null;
  defaultHp: number;
  defaultRespawnSecs: number;
  wanted: number;
  overridden: boolean;
  live: MapBossLive[];
  pending: number;
  nextSpawn: number | null;
}

export interface MapBossesStatus {
  version: number;
  overridden: boolean;
  bosses: MapBossRow[];
}

// ---- Sự kiện cả server (GET /events, docs/rules/admin.md#sự-kiện) ----

export interface Percents {
  xuPercent: number;
  expPercent: number;
  dropPercent: number;
}

export interface ScheduledEvent {
  id: number;
  name: string;
  startMs: number;
  endMs: number;
  xuPercent: number | null;
  expPercent: number | null;
  dropPercent: number | null;
  status: "active" | "upcoming" | "past";
  summary: string;
}

export interface Events {
  base: Percents;
  /** Lớn nhất của mức gốc và các sự kiện đang trong giờ. */
  effective: Percents;
  schedule: ScheduledEvent[];
  xuDefault: number;
  min: number;
  max: number;
  version: number;
  now: number;
}

export interface ScheduleReq {
  name: string;
  startMs: number;
  endMs: number;
  xuPercent?: number | null;
  expPercent?: number | null;
  dropPercent?: number | null;
  version?: number;
}

export interface Validate {
  path: string;
  ok: boolean;
  problems: string[];
}

export interface MailItemReq {
  item: number;
  qty: number;
  locked: boolean;
  /** Cải trang: dùng được mấy ngày từ lần mặc đầu; 0 vĩnh viễn. */
  days?: number;
}

export interface MailReq {
  to: number[] | "all";
  title: string;
  body: string;
  xu: number;
  kim: number;
  items: MailItemReq[];
  dedupKey: string;
}

export interface MailResult {
  recipients: number;
  sent: number;
  duplicate: number;
  online: number;
  dedupKey: string;
}

export interface EditReq {
  level?: number;
  /** Cộng EXP sau khi đặt cấp (nếu có): tự lên cấp, cộng điểm như EXP của trận. */
  addExp?: number;
  map?: number;
  x?: number;
  y?: number;
  quest?: { id: number; step: number; progress: number };
  xu?: number;
  kim?: number;
  /** Danh vọng 0…2.000.000.000. */
  fame?: number;
  /**
   * Danh hiệu đang đeo: 0 là tháo (sổ giữ nguyên); khác 0 mà không có `titleUntil` thì đeo một danh hiệu đã có trong sổ
   * (sau `grantTitles`), có `titleUntil` thì đặt hạn của nó trong sổ rồi đeo.
   */
  title?: number;
  /** Hạn danh hiệu, ms Unix; gửi một mình là đổi hạn của danh hiệu đang đeo. */
  titleUntil?: number;
  /** Cấp hay đổi hạn các danh hiệu trong sổ (mã phải là `title` của một thẻ danh hiệu Đấu Trường). */
  grantTitles?: { title: number; until: number }[];
  /** Bỏ các danh hiệu khỏi sổ; đang đeo thì tháo. */
  removeTitles?: number[];
  kick?: boolean;
}

export interface SimPlayer {
  level: number;
  element: number;
  alloc: number[];
  equipment: { item: number; plus: number; quality: number; roll: number }[];
  skills: { id: number; level: number }[];
}

/** Một bên của `POST /sim/pvp`: đúng một trong `characterId` (nhân vật thật) hay `player` (nhân vật giả). */
export interface PvpSideReq {
  characterId?: number;
  player?: Partial<SimPlayer> & { level: number; element: number };
}

export interface PvpReq {
  a: PvpSideReq;
  b: PvpSideReq;
  /** Bản nháp khoá `character` (trang Chỉ số nhân vật), không lưu. */
  character?: CharacterRules;
  /** Bản nháp khoá `elements` (cùng trang), không lưu; tên hệ server giữ như đang chạy. */
  elements?: ElementDef[];
}

/** Bên này đánh bên kia (`battle::pvp::Preview`). Tỉ lệ 0..1. */
export interface PvpVs {
  miss: number;
  blocked: number;
  crit: number;
  hit3: number;
  crit3: number;
  expected3: number;
  strikes: number | null;
}

export interface PvpSide {
  name: string;
  characterId: number | null;
  level: number;
  element: number;
  elementName: string;
  potentials: number[];
  maxHp: number;
  attack: number;
  defense: number;
  accuracy: number;
  evasion: number;
  crit: number;
  heart: number;
  yin: number;
  peach: number;
  heartRow: number;
  yinRow: number;
  peachRow: number;
  mpRows: number | null;
  rageRows: number | null;
  absorb: number;
  pierce: number;
  block: number;
  revive: number;
  vs: PvpVs;
}

export interface PvpResult {
  rules: { mpMax: number; rageFull: number; critMultiplier: number; critCap: number; critMode: CritMode; critK: number; missMode: MissMode; missScale: number; missK: number; missMin: number; missMax: number; defenseK: number; levelGap: number; reviveHpPercent: number };
  a: PvpSide;
  b: PvpSide;
}

export interface SimReq {
  characterId?: number;
  player?: SimPlayer;
  mob: number;
  runs: number;
  seed: number;
  policy: "greedy" | "greedy_skill";
}

export interface SimResult {
  asked?: number;
  mob: string;
  mobLevel: number;
  playerLevel: number;
  playerHp: number;
  playerAttack: number;
  policy: string;
  seed: number;
  runs: number;
  wins: number;
  losses: number;
  timeouts: number;
  winRate: number;
  avgPlayerTurns: number;
  avgPlayerDamage: number;
  avgMobDamage: number;
  critRate: number;
  missRate: number;
  mobMissRate: number;
  avgHpLeftPercent: number;
  castsPerBattle: number;
  elapsedMs: number;
}

export interface SimRun extends SimResult {
  n: number
  label: string
}

export interface LockResult {
  account: Account | null
  kicked: boolean
}

export interface EditResult {
  before: Record<string, unknown>
  after: Record<string, unknown>
  kicked: boolean
}

/** `POST /players/{id}/items`: thêm đồ thẳng vào túi. */
export interface GiveReq {
  item: number
  qty: number
  locked: boolean
  /** Ba trường dưới chỉ cho trang bị; `plus` của bảo thạch rời là cấp đá (1–`smith.gem.max_level`). */
  plus?: number
  element?: number
  quality?: number
  /** Cải trang: dùng được mấy ngày từ lần mặc đầu; 0 vĩnh viễn. */
  days?: number
  kick?: boolean
}

export interface GiveResult {
  /** Các ô túi đã đổi, sau khi thêm. */
  slots: Item[]
  free: number
  kicked: boolean
}

/** `POST /players/{id}/items/remove`: `bag` ô túi (từ 0), `worn` ô trang bị đang mặc. */
export interface RemoveReq {
  place: 'bag' | 'worn'
  slot: number
  /** Mã vật phẩm đang thấy ở ô: khác thì server trả 409. */
  item: number
  /** Không có là bỏ cả ô. */
  qty?: number
  kick?: boolean
}

export interface RemoveResult {
  removed: Item
  left: number
  kicked: boolean
}

/** `POST /players/{id}/items/lock`: khoá hay mở khoá giao dịch một món (ô túi: cả chồng). */
export interface LockItemReq {
  place: 'bag' | 'worn'
  slot: number
  /** Mã vật phẩm đang thấy ở ô: khác thì server trả 409. */
  item: number
  locked: boolean
  kick?: boolean
}

export interface LockItemResult {
  /** Món sau khi đổi. */
  item: Item
  kicked: boolean
}

// ---- Cấu hình sửa lúc chạy (GET/PUT /config/{key}, docs/rules/admin.md#cấu-hình) ----

export type ConfigKey =
  | "maps"
  | "npcs"
  | "portals"
  | "mobs"
  | "spawns"
  | "quests"
  | "drop_bands"
  | "mob_drops"
  | "drop_quality"
  | "shops"
  | "kim_exchange"
  | "map_bosses"
  | "gift_codes"
  | "lucky_flip"
  | "smith"
  | "crafts"
  | "welfare"
  | "daily"
  | "world_bosses"
  | "open"
  | "gear"
  | "level_mail"
  | "level_exp"
  | "market"
  | "alerts"
  | "donate"
  | "battle"
  | "character"
  | "auto"
  | "activity"
  | "arena"
  | "clan_camp"
  | "clan_raid"
  | "clan_siege"
  | "ground"
  | "luyen_nguc"
  | "clan_rules"
  | "gold_bar"
  | "mob_ai"
  | "elements"
  | "item_groups"
  | "clan_core"
  | "pets"
  | "exp_potions"
  | "spend_event"
  | "topup_event"
  | "snow_event"
  | "pin_lock"
  | "referral"
  | "clan_war"
  | "profile"
  | "site"
  | "login_notice"
  | "package_guard"
  | "npc_menu"
  | "trials";

export interface ConfigInfo {
  key: ConfigKey;
  label: string;
  overridden: boolean;
  version: number;
  at: number | null;
  actor: string | null;
  note: string | null;
  invalid: string[] | null;
  /** Đang chạy bản sửa, và mục này trong world.toml đã đổi sau lúc lưu bản sửa (báo lệch world.toml). */
  defaultChanged: boolean;
  /** Đang chạy bản sửa lưu trước khi có dấu world.toml: không biết world.toml có đổi sau đó không. */
  baseUnknown: boolean;
}

export interface ConfigValue<T> extends ConfigInfo {
  value: T;
  default: T;
}

export interface ConfigChange {
  path: string;
  before?: unknown;
  after?: unknown;
}

export interface ApplyResult {
  key: ConfigKey;
  applied: boolean;
  version: number;
  problems: string[];
  /** Không chặn áp dụng, chỉ nhắc (ví dụ giá lệch xa mặc định). */
  warnings: string[];
  changes: ConfigChange[];
}

export interface ConfigVersionRow {
  id: number;
  at: number;
  actor: string;
  note: string | null;
  reset: boolean;
  value: unknown;
}

// Dạng JSON của world.toml (snake_case như file TOML, không đổi tên).
export interface DropRoll {
  chance: number;
  /** Rỗng khi dòng dùng `gear_level`. */
  items: number[];
  /**
   * Dòng "trang bị cấp L" tự cập nhật: server bốc trong mọi trang bị thường của cấp này (`ground::gear_of_level`, cùng luật
   * với `gearOfLevel`), thêm món cấp đó vào world.toml là món tự vào dòng. Không có = dòng danh sách `items` như cũ.
   */
  gear_level?: number;
  min: number;
  max: number;
  quality: number;
  /** Phần 0..1 số lần dòng ra mà món không khóa giao dịch (không có = 0, luôn khóa; tiền bỏ qua). */
  unlocked?: number;
}

/** Một món của nhóm trong rương có phần, số lượng, phần không khóa riêng (`ground::ChestEntry`). */
export interface ChestEntry {
  item: number;
  /** Phần của món trong nhóm, ≥ 0 (so với tổng phần các món). */
  weight: number;
  min: number;
  max: number;
  /** Phần ra không khóa (0..1); tiền luôn 0. */
  unlocked?: number;
}

/**
 * Một nhóm trong rương (`ground::ChestGroup`): rương ra thì bốc đúng một nhóm theo `weight` (so với tổng các nhóm của
 * rương), rồi một món trong nhóm. Món: `items`, `gear_level`, `item_group` (bốc đều) hay `entries` (theo phần từng món).
 */
export interface ChestGroup {
  /** Tên hiện ở admin ("Đá", "Thuốc"); không ảnh hưởng cách bốc. Rỗng thì không ghi. */
  name?: string;
  /** Phần của nhóm trong rương, ≥ 0 (không cần cộng thành 100). */
  weight: number;
  items: number[];
  gear_level?: number;
  /** Mã nhóm vật phẩm (`[[item_group]]`, `GET /items/groups`): server bốc trong món của nhóm đó lúc rơi. */
  item_group?: string;
  min: number;
  max: number;
  quality: number;
  /** Phần Thường, Hiếm, Quý, Sử Thi riêng của nhóm (4 số); có thì thay `quality` và bảng Phẩm chất đồ rơi theo cấp quái. */
  qualities?: number[];
  unlocked?: number;
  /** Món có phần, số lượng, phần không khóa riêng; có thì không dùng `items`, `gear_level`, `item_group`, `min`, `max`, `unlocked`. */
  entries?: ChestEntry[];
}

/** Một rương (`ground::DropChest`): mỗi trận thắng bốc `chance` một lần, ra thì đúng một món từ một nhóm. */
export interface DropChest {
  name?: string;
  chance: number;
  groups: ChestGroup[];
}

export interface DropBand {
  min_level: number;
  max_level: number;
  /** Kiểu cũ: mỗi dòng bốc độc lập. Rỗng khi nhóm dùng `chests`. */
  rolls: DropRoll[];
  /** Kiểu rương: có rương thì `rolls` rỗng (server từ chối dùng cả hai). Không có = kiểu dòng. */
  chests?: DropChest[];
}

/** Nhóm vật phẩm đặt tên (`[[item_group]]`): `GET /items/groups` (bản đang chạy), sửa qua khoá `item_groups`. */
export interface ItemGroup {
  key: string;
  name: string;
  items: number[];
}

export interface MobDrop {
  item: number;
  qty: number;
  chance: number;
  /** Phần 0..1 số lần ra mà món không khóa giao dịch (không có = 0, luôn khóa; tiền phải 0). */
  unlocked?: number;
}

/** Quái `drop_one` có trọng số "không rơi gì" (`none` > 0); server gửi dạng này chỉ khi `none` khác 0. */
export interface MobDropSet {
  drops: MobDrop[];
  none: number;
}

/** Đồ rơi riêng theo mã quái: danh sách (dạng cũ, `none` = 0) hay `{drops, none}` (lib/mobDrops.ts). */
export type MobDropsMap = Record<string, MobDrop[] | MobDropSet>;

export interface QualityBand {
  level: number;
  weights: [number, number, number, number];
}

export interface MobDropRow {
  item: number;
  name: string;
  qty: number;
  chance: number;
  unlocked: number;
}

export interface MobDrops {
  id: number;
  name: string;
  level: number;
  boss: boolean;
  drops: MobDropRow[];
  defaultDrops: MobDropRow[];
  overridden: boolean;
  /** Rớt đúng một món của `drops`, bốc theo trọng số `chance` (world.toml `drop_one`); không bốc bảng nhóm cấp. */
  dropOne: boolean;
  /** Trọng số "không rơi gì" đang chạy (`drop_none`) và của world.toml. */
  none: number;
  defaultNone: number;
  band: [number, number] | null;
}

export interface ExpectRow {
  source: "mob" | "band";
  chance: number;
  /** Dòng `gear_level`: trang bị thường của cấp đó lúc server tính. */
  items: { id: number; name: string }[];
  /** Dòng "trang bị cấp L" tự cập nhật. */
  gearLevel?: number;
  min: number;
  max: number;
  avgQty: number;
  quality: number;
  /** Phần món (không tính tiền) của dòng ra không khóa. */
  unlocked: number;
  /** Nhóm của rương thứ mấy (từ 0): dòng cùng rương loại trừ nhau. Không có = dòng bốc độc lập. */
  chest?: number;
}

export interface Expect {
  band: [number, number] | null;
  rows: ExpectRow[];
  xu: number;
  items: number;
  anyItem: number;
  /** Xác suất trận thắng không rơi gì cả, kể cả tiền. */
  nothing: number;
  /** Quái `drop_one`: xác suất ra dòng "không rơi gì". */
  none: number;
  /** Số món không khóa trung bình mỗi trận. */
  unlockedItems: number;
  gearByQuality: [number, number, number, number];
}

export interface DropPreview {
  mob: number;
  name: string;
  level: number;
  rates: { xuPercent: number; dropPercent: number };
  /** Người chơi cao hơn quái quá số cấp này thì trận thắng không rơi gì (`[battle] reward_max_gap`). */
  rewardMaxGap: number;
  current: Expect;
  draft: Expect | null;
}

// Cửa hàng (PUT /config/shops, /config/kim_exchange), dạng world.toml.
/** 0 Xu, 2 Kim. */
export type Currency = 0 | 2;

export interface ShopRowDef {
  slot: number;
  item: number;
  price: number;
  /** Không có thì theo cửa hàng (`pay_item` nếu có, không thì `currency`); có thì dòng trả bằng tiền này, kể cả ở cửa hàng trả bằng vật phẩm. */
  currency?: Currency;
  /** Số món mua được mỗi tuần (mỗi nhân vật, 0 giờ thứ Hai); không có hay 0 là không giới hạn. */
  week?: number;
  /** Phần vạn món mua về khoá (10 000 luôn khoá, 0 không khoá, ở giữa bốc từng món); không có: theo tiền trả. */
  lock_rate?: number;
}

export interface ShopDef {
  id: number;
  npc: number;
  name: string;
  currency: Currency;
  /** Mọi dòng trả bằng vật phẩm này (vd 716 Lệnh bài Lôi Đài); không có hay 0 thì theo `currency`. */
  pay_item?: number;
  /** Server gửi các dòng theo loại tiền rồi giá tăng dần, bỏ qua thứ tự của `rows`. */
  sort_price?: boolean;
  rows: ShopRowDef[];
}

export interface ExchangeRules {
  npc: number;
  kim: number;
  xu: number;
}

export interface ShopNpc {
  id: number;
  name: string;
  map: number;
  mapName: string;
  shops: number;
}

// Lịch sử trận, nhận mất đồ, thống kê rơi (GET /players/{id}/battles, /players/{id}/items, /stats/drops).
export interface BattleDrop {
  item: number;
  name: string;
  qty: number;
  quality: number;
  /** Khóa giao dịch (đồ nhặt lên khóa; tiền luôn `false`). Trận ghi trước 10/12/2026: đồ đều là khóa. */
  locked: boolean;
}

export interface BattleLog {
  id: number;
  at: number;
  mob: number;
  mobName: string;
  mobLevel: number;
  spawn: number;
  map: number;
  mapName: string;
  level: number;
  result: "won" | "lost" | "fled";
  turns: number;
  ms: number;
  /** Thua: số âm là EXP mất. */
  exp: number;
  xu: number;
  drops: BattleDrop[];
  rolled: boolean;
  dropPercent: number;
  xuPercent: number;
}

export interface ItemLog {
  id: number;
  at: number;
  item: number;
  name: string;
  /** Được (+) hay mất (-). */
  qty: number;
  source: string;
  roll: number;
  quality: number;
  plus: number;
  /** Hệ, cờ khoá của món; null ở dòng ghi trước migration 0046. */
  element: number | null;
  locked: boolean | null;
  /** Hạn dùng của cải trang, đọc bằng `termOf` (`lib/term.ts`); server cũ không gửi. */
  term?: number;
  balanceAfter: number;
  /** Dòng mất đồ đã hoàn (docs/rules/admin.md#hoàn-đồ). */
  restored: Restored | null;
}

export interface Recorder {
  written: number;
  dropped: number;
  queued: number;
  keepDays: number;
}

export interface HistorySources {
  sources: string[];
  recorder: Recorder;
}

export interface ItemCompare {
  item: number;
  name: string;
  actual: number;
  low: number;
  high: number;
  expected: number;
  hits: number;
  ok: boolean;
}

export interface GroupStats {
  levels: [number, number];
  mob: number | null;
  name: string;
  battles: number;
  items: ItemCompare[];
}

export interface DropStats {
  days: number;
  since: number;
  battles: number;
  byBand: GroupStats[];
  byMob: GroupStats[];
  recorder: Recorder;
}

// Lịch sử đập, mở (GET /players/{id}/actions, /actions, /stats/actions), đăng nhập (/logins, /players/{id}/logins,
// /logins/ips), Nhật ký nhân vật (/players/{id}/journal), nhãn (/history/labels).
export type ActionKind =
  | "upgrade"
  | "fuse"
  | "split"
  | "transmute"
  | "reelement"
  | "ring_merge"
  | "charm_merge"
  | "spirit_open"
  | "spirit_wash"
  | "spirit_release"
  | "gear_wash"
  | "open"
  | "craft"
  | "lucky"
  | "drill"
  | "star_up"
  | "inlay"
  | "unsocket"
  | "gem_craft"
  | "gem_fuse";

export type ActionResult = "success" | "fail" | "downgrade";

export interface ActionItem {
  item: number;
  name: string;
  qty: number;
  plus: number;
  quality: number;
  /** Hạn dùng của cải trang, đọc bằng `termOf` (`lib/term.ts`); server cũ không gửi. */
  term?: number;
}

export interface ActionLog {
  id: number;
  at: number;
  characterId: number;
  /** Rỗng khi nhân vật không còn. */
  characterName: string;
  kind: ActionKind;
  kindName: string;
  result: ActionResult;
  resultName: string;
  /** Món làm (0: công thức ra trang bị ngẫu nhiên mà thất bại). */
  item: number;
  itemName: string;
  slot: number | null;
  quality: number;
  elementBefore: number;
  elementAfter: number;
  plusBefore: number;
  plusAfter: number;
  /** % thành công thật đã dùng; null khi việc không bốc tỉ lệ (mở, Lật hình). */
  rate: number | null;
  /** Số đã bốc 0..100 (thành công khi nhỏ hơn `rate`). */
  roll: number | null;
  xu: number;
  kim: number;
  materials: ActionItem[];
  received: ActionItem[];
  recipe: number | null;
  recipeName: string | null;
  /** Dòng không thành công đã hoàn. */
  restored: Restored | null;
}

export interface ActionFilter {
  kind?: string;
  result?: string;
  characterId?: number;
  name?: string;
  item?: number;
  minPlus?: number;
  from?: number;
  to?: number;
}

export interface ActionGroup {
  kind: ActionKind;
  kindName: string;
  /** Cấp + đích (Nâng cấp); null với việc khác. */
  plus: number | null;
  count: number;
  success: number;
  downgraded: number;
  /** % thành công thật trên mọi dòng. */
  actual: number;
  rated: number;
  ratedActual: number | null;
  /** Trung bình % đã dùng. */
  configured: number | null;
  low: number | null;
  high: number | null;
  ok: boolean;
  xu: number;
  kim: number;
}

export interface ActionStats {
  days: number;
  since: number;
  total: number;
  groups: ActionGroup[];
  recorder: Recorder;
}

export type LoginResult = "ok" | "token" | "bad_token" | "register" | "empty" | "wrong" | "locked" | "unverified" | "captcha" | "too_many_fails" | "server_error" | "old_client" | "bad_protocol" | "app_blocked";
export type SessionEnd = "quit" | "disconnected" | "timeout" | "idle" | "refused" | "kicked" | "relogin";

/** Một nhóm App nguy hiểm có gói khớp trên máy (`HitGroupOut`). */
export interface PackageHitGroup {
  name: string;
  /** Nhóm cho vào game. */
  allow: boolean;
  /** Các gói khớp, theo thứ tự trong nhóm. */
  packages: string[];
}

/** Một máy có gói khớp nhóm App nguy hiểm (GET /package-hits, `PackageHitOut`). */
export interface PackageHit {
  /** Mã máy đã băm, hay `ip:<IP>` khi client không có mã máy. */
  deviceKey: string;
  /** `android`, `ios`, … */
  platform: string;
  model: string;
  os: string;
  /** Mã máy đã băm; rỗng: client không có. */
  deviceId: string;
  /** IP của lần gần nhất. */
  ip: string;
  /** Tài khoản gần nhất đăng nhập trên máy khi có gói khớp; rỗng: chưa ai đăng nhập (bị chặn từ màn Đăng nhập). */
  username: string;
  /** Nhóm khớp ở lần gần nhất. */
  groups: PackageHitGroup[];
  /** Lần gần nhất có nhóm không cho vào game. */
  blocked: boolean;
  firstAt: number;
  at: number;
  /** Số lần vào game (kết nối) thấy gói khớp. */
  hits: number;
}

export interface PackageHitsPage {
  items: PackageHit[];
  total: number;
  limit: number;
  offset: number;
}

/** Lọc của GET /package-hits: `blocked` bỏ trống là mọi máy. */
export interface PackageHitFilter {
  blocked?: boolean;
  search?: string;
}

export interface LoginLog {
  id: number;
  at: number;
  /** Rỗng: Hello bị từ chối (chưa có tài khoản). */
  username: string;
  channel: "game" | "web";
  channelName: string;
  result: LoginResult;
  resultName: string;
  ip: string;
  protocol: number | null;
  characterId: number | null;
  characterName: string | null;
  enteredAt: number | null;
  endedAt: number | null;
  durationMs: number | null;
  endReason: SessionEnd | null;
  endReasonName: string | null;
  endNote: string | null;
  /** Máy đã vào game (client báo); null: client cũ, chưa vào nhân vật. */
  device: LoginDevice | null;
}

/** Máy của một lần vào game (client tự báo, không tin tuyệt đối). */
export interface LoginDevice {
  platform: string;
  platformName: string;
  model: string;
  os: string;
  /** Mã máy đã băm (32 hex); rỗng: client không đọc được. */
  id: string;
}

export interface LoginFilter {
  q?: string;
  username?: string;
  ip?: string;
  /** Mã máy đã băm. */
  device?: string;
  result?: string;
  channel?: string;
  from?: number;
  to?: number;
}

export interface SharedIps {
  username: string;
  days: number;
  since: number;
  ips: { ip: string; others: number; accounts: { username: string; count: number; lastAt: number }[] }[];
}

export interface SharedDevices {
  username: string;
  days: number;
  since: number;
  /** Các máy tài khoản đã đăng nhập, máy có tài khoản khác trước. model, os: của lần mới nhất có tên máy. */
  devices: {
    id: string;
    model: string;
    os: string;
    others: number;
    /** `count`: lần vào được; `fails`: lần không vào được. */
    accounts: { username: string; count: number; fails: number; lastAt: number }[];
  }[];
}

export type JournalKind =
  | "level"
  | "exp"
  | "quest_accept"
  | "quest_done"
  | "quest_remove"
  | "daily_accept"
  | "daily_done"
  | "daily_cancel"
  | "points"
  | "points_reset"
  | "skill"
  | "skill_reset"
  | "move_reject"
  | "clan_war_fight"
  | "clan_war_prize"
  | "rename"
  | "look"
  | "trial";

export interface JournalLog {
  id: number;
  at: number;
  kind: JournalKind;
  kindName: string;
  source: string;
  /** JSON theo `kind` (docs/rules/admin.md#nhật-ký-nhân-vật), thêm `questName`, `skillName`. */
  detail: Record<string, unknown>;
}

export interface Label {
  code: string;
  name: string;
}

export interface HistoryLabels {
  actionKinds: Label[];
  actionResults: Label[];
  loginResults: Label[];
  loginChannels: Label[];
  sessionEnds: Label[];
  journalKinds: Label[];
}

export interface CurveRow {
  mob: number;
  name: string;
  level: number;
  current: { xu: number; items: number };
  draft: { xu: number; items: number } | null;
}

export interface ConfigExport {
  toml: string;
  keys: ConfigKey[];
}

// ---- Dữ liệu thế giới sửa lúc chạy (/config/maps, npcs, portals, mobs, spawns, quests, gift_codes) ----

/** `[[map]]`: chỉ đổi được tên. */
export interface MapDef {
  id: number;
  name: string;
  width: number;
  height: number;
}

export interface NpcDef {
  id: number;
  name: string;
  map: number;
  x: number;
  y: number;
  shop: number[];
  /** Lời của hộp thoại (game-server/docs/rules/npc-menu.md); mặc định "Xin chào". */
  text?: string;
  /** Các nút của hộp thoại; không có là một nút OK. Màn Bản đồ giữ nguyên khi lưu. */
  menu?: NpcMenuRow[];
}

export interface NpcMenuRow {
  label: string;
  /** Lời của menu con; không có thì giữ lời của menu cha. */
  text?: string;
  menu?: NpcMenuRow[];
}

export interface PortalDef {
  id: number;
  name: string;
  map: number;
  x: number;
  y: number;
  to_map: number;
  to_x: number;
  to_y: number;
  min_level: number;
  /** Không có = 'map' (dẫn tới `to_map`). */
  kind?: 'map' | 'world_map' | 'closed';
  /** Hình trên bản đồ (gói Map, giao thức 4); không có = 'sign'. Vòng xoáy chỉ vào bằng nút Vào. */
  look?: 'sign' | 'vortex';
}

/** Chỉ số sửa được của một quái (không thêm, bớt quái). */
export interface MobStats {
  id: number;
  name: string;
  level: number;
  element: number;
  hp: number;
  attack: number;
  defense: number;
  accuracy: number;
  evasion: number;
  crit: number;
  heart: number;
  yin: number;
  peach: number;
  boss: boolean;
  /** `null`: theo công thức của `[battle]`. */
  exp: number | null;
  xu: number;
  /** `null`: mọi kỹ năng cùng hệ; `[]`: không dùng kỹ năng. */
  skills: number[] | null;
  /** Độ khôn riêng (trọng số chọn nước); không có hay `null` thì theo bậc cấp hay boss của khoá `mob_ai`. */
  ai?: AiWeights | null;
}

export interface SpawnDef {
  id: number;
  mob: number;
  map: number;
  x: number;
  y: number;
  respawn_secs: number;
}

export type StepKind = "level" | "talk" | "give" | "kill" | "reach" | "stat" | "skill" | "damage" | "duel" | "open";

export interface QuestStep {
  kind: StepKind;
  text: string;
  say?: string;
  level?: number;
  npc?: number;
  item?: number;
  count?: number;
  mob?: number;
  map?: number;
  amount?: number;
  /** Bước `open`: bảng của client (Nhiệm vụ tân thủ). */
  panel?: PanelKind;
}

export type PanelKind = "guide" | "character" | "stats" | "skills";

/** `[mã vật phẩm, số lượng]`. */
export type ItemQty = [number, number];

/**
 * Món quà cấu hình (Phúc lợi, thư mốc cấp, Boss thế giới, Đấu Trường, Sứ quân; core `items::RewardItem`): `[mã, số lượng]` là
 * món khoá giao dịch, `[mã, số lượng, false]` là món không khoá. Server ghi lại luôn dạng ngắn cho món khoá.
 */
export type RewardItem = [number, number, boolean?];

export interface QuestDef {
  id: number;
  name: string;
  description: string;
  giver: number;
  requires: { level: number; quest?: number };
  steps: QuestStep[];
  reward: { exp: number; xu: number; items: ItemQty[]; female?: ItemQty[]; one_of: ItemQty[] };
}

export interface GiftCode {
  code: string;
  title: string;
  body: string;
  xu: number;
  kim: number;
  items: GiftItem[];
  /** Kết thúc, giờ Việt Nam: `yyyy-MM-dd HH:mm`, hay `yyyy-MM-dd` (hết ngày đó); không có là vĩnh viễn. */
  until?: string;
  min_level: number;
  /** Bắt đầu, giờ Việt Nam: `yyyy-MM-dd HH:mm`, hay `yyyy-MM-dd` (từ 00:00); không có là dùng được ngay. */
  from?: string;
  /** Tổng số lượt của cả server; 0 hay không có là không giới hạn. */
  max_uses?: number;
  /** Chỉ các nhân vật này dùng được; trống là mọi người. */
  characters?: number[];
  /** Tài khoản đánh dấu clone không dùng được mã; không có là dùng được. */
  no_clone?: boolean;
}

/** Món quà của mã: `[mã, số lượng]` là món khoá, `[mã, số lượng, false]` là món không khoá. */
export type GiftItem = [number, number] | [number, number, boolean]

/** Phần quà của một lô mã: như `GiftCode`, không có `code`, `max_uses`. */
export type GiftTemplate = Omit<GiftCode, 'code' | 'max_uses'>

/** `GET /gift-batches`: lô mã dùng một lần. */
export interface GiftBatch {
  id: number
  name: string
  prefix: string
  /** Mỗi nhân vật chỉ một mã của lô. */
  perCharacter: boolean
  disabled: boolean
  createdBy: string
  createdAt: number
  total: number
  used: number
  template: GiftTemplate
}

export interface GiftBatchCreate {
  name: string
  prefix: string
  length: number
  count: number
  perCharacter: boolean
  template: GiftTemplate
}

export interface GiftBatchCode {
  code: string
  usedBy: number | null
  usedName: string | null
  usedAt: number | null
}

export interface GiftUsage {
  code: string;
  used: number;
}

export interface CharacterRef {
  id: number;
  name: string;
  level: number;
  online: boolean;
}

export interface SkillRow {
  id: number;
  name: string;
  element: number;
}

export interface MailRow {
  id: number;
  title: string;
  body: string;
  sender: string;
  sentAt: number;
  expiresAt: number | null;
  read: boolean;
  claimed: boolean;
  xu: number;
  kim: number;
  items: Item[];
}

export interface SentMailRow {
  id: number;
  to: string;
  title: string;
  body: string;
  sentAt: number;
  claimed: boolean;
  items: Item[];
}

// ---- Pháp sư, Chế tạo, Lật hình, Phúc lợi, Nhiệm vụ ngày, Boss thế giới (PUT /config/{key}), dạng world.toml ----

/** `[tử, mẫu]`. */
export type Ratio = [number, number];

/** Một lần nâng +N→+N+1 (`smith::Step`). */
export interface SmithStep {
  /** R: giá trị đá (Đá cấp 1) cho 100% trước khi chặn trần, của nhẫn, dây chuyền. */
  need: number;
  /** R của vũ khí, áo, nón, giày nhân theo `typed_weapon`, `typed_armor`. */
  typed: boolean;
  /** R riêng của nón, áo, giày (0: theo `need` / `typed`). */
  need_armor: number;
  /** R riêng của vũ khí (0: theo `need` / `typed`). */
  need_weapon: number;
  /** R riêng của cánh (0 hay không có: như áo). */
  need_wing?: number;
  /** R riêng của cải trang (0 hay không có: như cánh). */
  need_costume?: number;
  cap: number;
  fee_ring: number;
  fee_armor: number;
  fee_weapon: number;
  /** Phí cánh (0 hay không có: như áo). */
  fee_wing?: number;
  /** Phí cải trang (0 hay không có: như cánh). */
  fee_costume?: number;
  /** Kim tốn thêm của Cẩn thận. */
  kim: number;
}

export interface PlusCap {
  max_level: number;
  plus: number;
}

/** Một bậc Ghép bùa: từ 2 bùa `from` ghép ra 1 bùa `to` (docs/rules/smith.md#ghép-bùa). */
export interface CharmStep {
  from: number;
  to: number;
  /** Tắt thì bùa `from` tạm không ghép được. */
  open: boolean;
  /** % thành công khi đặt 2, 3, 4… bùa (1–19 số); số dòng quyết định số bùa nhiều nhất. */
  rates: number[];
  /** Phí mỗi lần. */
  fee: number;
  /** Loại tiền của phí; không đặt là Xu. */
  fee_currency?: Currency;
  /** Số bùa trả lại khi thất bại, ít hơn số bùa nhiều nhất. */
  keep: number;
  /** Phần vạn bùa ra khoá giao dịch; không đặt thì theo bùa đặt vào. */
  lock_rate?: number;
}

export interface SmithRules {
  npc: number;
  /** Đúng 16 dòng: dòng N là lần nâng +N→+N+1. */
  steps: SmithStep[];
  typed_weapon: Ratio;
  typed_armor: Ratio;
  careful: Ratio;
  upgrade_stones: number;
  fuse_min: number;
  fuse_max: number;
  fuse_min_rate: number;
  plus_cap: PlusCap[];
  /** Trần riêng của vũ khí; server cũ không có, rỗng thì theo `plus_cap`. */
  weapon_plus_cap?: PlusCap[];
  /** `wing` trống hay không có: cánh tách như áo; `costume` trống: cải trang tách như cánh. */
  split: { ring: number[]; armor: number[]; weapon: number[]; wing?: number[]; costume?: number[] };
  /** Đổi hệ trang bị: món cấp ≥ `min_level` cần `stones` Linh Châu (dòng cuối khớp). */
  reelement: { min_level: number; stones: number }[];
  /** Linh Châu và hệ đổi ra (1 Hỏa, 2 Lôi, 4 Thủy). */
  linh_chau: { item: number; element: number }[];
  /** Nhẫn Luyện Ngục theo tầng: 2 nhẫn tầng N ghép ra 1 nhẫn tầng N + 1. */
  ring_tiers: number[];
  /** % thành công của Ghép Nhẫn Luyện Ngục. */
  ring_rate: number;
  /** Ghép bùa; server cũ không có. */
  charm_steps?: CharmStep[];
  /** Linh thú: Khai Linh, Tẩy Linh, Phóng sinh (project đặt). */
  spirit: SpiritRules;
  /** Tẩy cánh, cải trang: phù và số phù mỗi lần của từng loại; server cũ không có. */
  gear_wash?: { wing: WashCost; costume: WashCost };
  /**
   * Bảo thạch `[smith.gem]` (`core::smith::GemRules`, 25/12). Bản sửa lưu trước đó không có: server giữ bảng của world.toml;
   * thế giới không khai thì theo mặc định trong code (`GEM_DEFAULT` ở lib/gems.ts chép đúng số đó).
   */
  gem?: GemRules;
}

/** Một cấp của Chế Tạo Bảo Thạch: Huyết Thạch, Kim Thạch (mỗi loại) và Xu. */
export interface GemCraftCost {
  blood: number;
  gold: number;
  fee: number;
}

/** Một lỗ của Đục lỗ: búa (vật phẩm), số búa và Xu. */
export interface GemHoleCost {
  item: number;
  count: number;
  fee: number;
}

/** Một sao của Nâng sao: số Đá Tăng Sao, Xu và % chỉ số món sao này cộng thêm. */
export interface GemStarCost {
  count: number;
  fee: number;
  pct: number;
}

/** Vật phẩm của Bảo thạch; bảo thạch loại `k` là `gem_first + k − 1`. */
export interface GemItems {
  gem_first: number;
  hammer: number;
  hammer_top: number;
  star_stone: number;
  /** Huyết Thạch, Kim Thạch: nguyên liệu Chế Tạo Bảo Thạch. */
  blood: number;
  gold: number;
}

/** `[smith.gem]`: bảng theo cấp đá có đúng `max_level` dòng; bảng theo loại có 10 dòng (loại 1..10, `GEM_KINDS`). */
export interface GemRules {
  max_level: number;
  /** Cho khảm hai viên cùng loại trên một món. */
  allow_same_kind: boolean;
  /** 10 dòng theo loại, mỗi dòng `max_level` số (cấp 1..). */
  stats: number[][];
  craft: GemCraftCost[];
  /** Trọng số ra từng loại khi Chế Tạo Bảo Thạch, 10 số. */
  craft_weights: number[];
  /** Lỗ 1..: số dòng là số lỗ tối đa (1–6). */
  holes: GemHoleCost[];
  /** Xu khảm một viên theo cấp đá. */
  inlay_fee: number[];
  /** Kim tháo một viên theo cấp đá. */
  unsocket_kim: number[];
  /** Sao 1..: số dòng là số sao tối đa (1–10). */
  stars: GemStarCost[];
  /** % thành công Dung hợp 2, 3, 4 viên. */
  fuse_rates: [number, number, number];
  items: GemItems;
}

export interface WashCost {
  item: number;
  cost: number;
}

/** Chỉ số một món cộng được (tên trường của server): mười chỉ số số thẳng và các chỉ số % của thú cưng. */
export type StatKey =
  | "power" | "agility" | "inner" | "vitality" | "attack" | "defense" | "hp" | "accuracy" | "evasion" | "crit"
  | "absorb" | "pierce" | "block" | "attack_pct" | "hp_pct" | "exp_pct" | "defense_pct" | "normal_vs_mob" | "skill_vs_mob" | "revive";

/** Linh thú của Pháp sư: mỗi lần Khai Linh nâng thú +1 và thêm % một chỉ số ngẫu nhiên (docs/rules/smith.md#linh-thú). */
export interface SpiritRules {
  /** Khai Linh Đan, Tẩy Linh Phù, Định Linh Phù (Tẩy Linh giữ lại 1 dòng). */
  pill: number;
  wash: number;
  keep: number;
  /** Số Khai Linh Đan mỗi lần Khai Linh. */
  cost: number;
  /** Cấp + tối đa (1–8). */
  max_level: number;
  /** Số lần Khai Linh tối đa của một dòng (4 × 3% = 12%); dòng đủ thì các lần sau vào dòng khác. 3 × line_max ≥ max_level. */
  line_max: number;
  /** % mỗi lần Khai Linh, mọi thú như nhau (thú không có phẩm chất). */
  step: number;
  /** Bộ chỉ số của Khai Linh (tối đa 14): bốc theo `weight`; `pets` có thì chỉ các thú đó ra được. */
  pool: { stat: StatKey; weight: number; pets?: number[] }[];
  /** Phóng sinh trả lại bấy nhiêu Khai Linh Đan mỗi cấp +. */
  release_refund: number;
}

/** Một Bình Kinh Nghiệm (khoá `exp_potions`, món có `use.exp`): mã món và số EXP người chơi nhận khi dùng. */
export interface ExpPotion {
  id: number;
  exp: number;
}

/** Một dòng gốc của thú cưng (khoá `pets`): chỉ số và số (dòng % là số %). */
export interface PetLine {
  stat: StatKey;
  value: number;
}

/** Dòng gốc của một loài thú (`id` là mã món ô `pet`), không tăng theo +N; dòng Khai Linh cộng thêm ở Pháp sư › Linh thú. */
export interface PetStats {
  id: number;
  lines: PetLine[];
}

export type EquipSlotName = "weapon" | "armor" | "hat" | "shoes" | "ring" | "necklace" | "pet" | "wing" | "costume";

export interface CraftOutput {
  /** Món cố định; 0 khi ra trang bị ngẫu nhiên theo `slot`. */
  item: number;
  slot: EquipSlotName | null;
  level: number;
  qty: number;
  /** Món cố định là trang bị nhưng vẫn bốc hệ, chỉ số, phẩm chất như trang bị ngẫu nhiên (Băng Kiếm). */
  roll?: boolean;
  /** Trang bị ngẫu nhiên chỉ bốc trong các món này, `[mã, trọng số]` (mỗi giới tính cộng 10 000); trống: chia đều mọi món cùng ô, cùng cấp. */
  items?: [number, number][];
  /** Món ra lấy hệ của nhân vật chế thay cho hệ ngẫu nhiên (chỉ với `roll`). */
  own_element?: boolean;
  /** Chỉ số cố định thay cho chỉ số bốc (chỉ với `roll`): dòng mọi hệ có, rồi dòng của hệ món. Số đã tính phẩm chất. */
  lines?: FixedLine[];
  element_lines?: ElementLines[];
  /** Các dòng theo đúng thứ tự hiện, mỗi dòng một kiểu (`craft::LineSlot`); có `slots` thì không dùng `lines`, `element_lines`. */
  slots?: LineSlot[];
}

/** Một dòng của món chế: cố định (mọi hệ), theo hệ (mỗi hệ một chỉ số), ngẫu nhiên (bốc một chỉ số trong `pool`). */
export type LineSlot =
  | { kind: 'fixed'; stat: StatKey; value: number }
  | { kind: 'element'; lines: ElementLine[] }
  | { kind: 'random'; pool: RandomStat[] };

/** Chỉ số của một hệ trong dòng theo hệ (`craft::ElementLine`). */
export interface ElementLine {
  element: number;
  stat: StatKey;
  value: number;
}

/** Một chỉ số bốc được của dòng ngẫu nhiên (`craft::RandomStat`), số đều trong `min..=max`. */
export interface RandomStat {
  stat: StatKey;
  min: number;
  max: number;
}

/** Một dòng chỉ số cố định của món chế (`craft::FixedLine`). */
export interface FixedLine {
  stat: StatKey;
  value: number;
}

/** Các dòng cố định thêm cho món ra hệ `element`. */
export interface ElementLines {
  element: number;
  lines: FixedLine[];
}

export interface CraftDef {
  id: number;
  /** 0 trang bị, 1 cánh, 2 Băng Kiếm. */
  group: number;
  name: string;
  inputs: ItemQty[];
  xu: number;
  level: number;
  rate: number;
  output: CraftOutput;
  /** Thất bại mất các món này thay cho `inputs` (rỗng: mất cả `inputs`). */
  fail_lose: ItemQty[];
  quality: number;
  /** Tỉ lệ % trang bị ngẫu nhiên ra Sử Thi thay cho `quality` (0: luôn `quality`). Bản cũ của `quality_weights`. */
  epic_rate: number;
  /** Trọng số ra [Thường, Hiếm, Quý, Sử Thi] của trang bị ngẫu nhiên (tỉ lệ = trọng số / tổng); toàn 0: dùng `quality` + `epic_rate`. */
  quality_weights: number[];
  /** Món ra luôn khoá (bản cũ của `lock_rate`). */
  locked: boolean;
  /** Tỉ lệ món ra khoá, phần vạn (10 000 = luôn khoá); trống thì theo `locked`. Dùng nguyên liệu khoá của `lock_from` vẫn luôn khoá. */
  lock_rate?: number | null;
  /** Lấy phải bản khoá của các nguyên liệu này thì món ra khoá (cánh, Băng Kiếm: Kim Thạch 9, Huyết Thạch 10). */
  lock_from: number[];
}

export interface LuckyPrize {
  weight: number;
  item: number;
  min: number;
  max: number;
  locked: boolean;
  /** Tỉ lệ khoá phần vạn (10 000 luôn khoá, 0 không): có thì thay `locked`, lưng chừng thì mỗi ô bốc một lần. Tiền không đặt. */
  lock_rate?: number;
}

/** Một món của mốc lượt lật; tiền (40, 42) bỏ qua `locked`. */
export interface LuckyMilestoneItem {
  item: number;
  qty: number;
  locked: boolean;
}

/** Mốc lượt lật trong đợt: đạt `need` lượt thì server gửi mọi món vào Hòm thư. `id` cố định (sửa `need` không phát lại). */
export interface LuckyMilestone {
  id: number;
  need: number;
  /** Chỉ mốc hộp của Sự kiện Noel: mốc đếm số hộp mã này đã mở (một hộp trong `recipes`); 0 hay không có là mọi hộp. */
  item?: number;
  items: LuckyMilestoneItem[];
}

export interface LuckyRules {
  ticket: number;
  batch: number;
  /** 0 là không giới hạn. */
  daily_max: number;
  prizes: LuckyPrize[];
  /** Đợt sự kiện của thưởng mốc, ms Unix; cả hai 0 là không đặt đợt (mốc tắt). Chỉ lượt lật trong [start, end) được đếm. */
  event_start: number;
  event_end: number;
  /** Mã đợt: server tự đặt khi lưu (sửa giờ đợt chưa kết thúc giữ mã, nên giữ tiến độ người chơi). Server cũ không có. */
  event_id?: number;
  /** Id mốc lớn nhất từng có (cả mốc đã xoá): mốc mới lấy số lớn hơn. Server giữ khi lưu. Server cũ không có. */
  milestone_seq?: number;
  milestones: LuckyMilestone[];
}

/**
 * Mốc tiêu (khoá `spend_event`, docs/rules/spend.md): trong đợt, tiêu đủ `need` Kim thì bấm Nhận ở Phúc lợi › Mốc tiêu; hết đợt
 * thì quà đã đạt mà chưa nhận được gửi qua thư. Đợt, mã mốc như `LuckyRules`.
 */
export interface SpendRules {
  event_start: number;
  event_end: number;
  event_id?: number;
  milestone_seq?: number;
  /** Việc nào được tính; mua ở Chợ trời không bao giờ tính. */
  shop: boolean;
  smith: boolean;
  open: boolean;
  craft: boolean;
  exchange: boolean;
  snow: boolean;
  milestones: LuckyMilestone[];
  /** Các đợt đã đóng; server đặt khi lưu, trang không sửa. */
  closed?: { event_id: number; milestones: LuckyMilestone[] }[];
}

/**
 * Mốc nạp (khoá `topup_event`): trong đợt, tổng tiền Nạp Kim (đồng, chỉ giao dịch đã gửi quà, tính theo giờ giao dịch) đủ `need`
 * thì bấm Nhận ở Phúc lợi › Mốc nạp; hết đợt thì quà đã đạt mà chưa nhận được gửi qua thư. Đợt, mã mốc như `LuckyRules`.
 */
export interface TopupRules {
  event_start: number;
  event_end: number;
  event_id?: number;
  milestone_seq?: number;
  milestones: LuckyMilestone[];
  /** Các đợt đã đóng; server đặt khi lưu, trang không sửa. */
  closed?: { event_id: number; start: number; end: number; milestones: LuckyMilestone[] }[];
}

/** GET /spend/stats: đợt đang đặt giờ, không có thì đợt đóng gần nhất (`eventId` 0: chưa có đợt nào). */
export interface SpendStats {
  eventId: number;
  players: number;
  total: number;
  milestones: { id: number; need: number; reached: number; claimed: number }[];
  top: { characterId: number; name: string; total: number; claimed: number }[];
}

/** Một món của bảng rơi Sự kiện Noel; thiếu `min`, `max` là 1, thiếu `unlocked` là luôn khóa (server bỏ khi ghi). */
export interface SnowDropItem {
  item: number;
  weight: number;
  /** Số lượng một lần rơi, bốc đều. */
  min?: number;
  max?: number;
  /** Phần 0..1 số lần rơi mà món không khóa giao dịch. */
  unlocked?: number;
}

/** Đồ rơi thêm của Sự kiện Noel ở một loại bản đồ: `percent` % số trận thắng ra một món, bốc theo `weight`; còn lại không ra gì. */
export interface SnowDropRule {
  percent: number;
  /** Số cái nhiều nhất mỗi nhân vật mỗi ngày. */
  per_day: number;
  items: SnowDropItem[];
}

/** Một loại hộp chế ở NPC; quà khi mở nằm ở khoá `open`. */
export interface SnowRecipe {
  item: number;
  fee: number;
  currency: number;
  /** % số lần mở ra thêm một Khối Tuyết. */
  snow_percent: number;
  /** Số hộp loại này mỗi người chế được trong cả đợt; 0 là không giới hạn. */
  limit: number;
  materials: { item: number; qty: number }[];
  /** Quà trong hộp, như `gifts` của Mở hộp. */
  gifts: OpenGift[];
}

/**
 * Sự kiện Noel (khoá `snow_event`, game-server/docs/rules/snow.md): mọi thứ của sự kiện. `event_id`, `box_seq`, `build_seq`, `closed`
 * do server đặt khi lưu.
 */
export interface SnowRules {
  name: string;
  /** Tắt thì không có gì của sự kiện trong game, kể cả khi đang trong giờ. */
  enabled: boolean;
  event_start: number;
  event_end: number;
  /** Số ngày NPC ở lại sau `event_end` để người chơi dùng nốt đồ. */
  cleanup_days: number;
  event_id?: number;
  box_seq: number;
  build_seq: number;
  /** Khối Tuyết. */
  snow_item: number;
  npc: NpcDef;
  /** Quái cùng nền đất không vào gần NPC hơn số ô này mỗi bên; 0 là quái đi như thường. */
  mob_gap: number;
  labels: { craft: string; boxes: string; build: string; guide: string; guide_text: string };
  map_drops: SnowDropRule;
  ln_drops: SnowDropRule;
  /** Hoa Tuyết. */
  token: { item: number; free: number; per_quest: number; quests_per_day: number; price: number; currency: number; buy_per_day: number };
  recipes: SnowRecipe[];
  box_milestones: LuckyMilestone[];
  build_milestones: LuckyMilestone[];
  closed?: { event_id: number; name: string; box_milestones: LuckyMilestone[]; build_milestones: LuckyMilestone[] }[];
}

/** GET /snow/stats: đợt đang đặt giờ, không có thì đợt đóng gần nhất (`eventId` 0: chưa có đợt nào). */
export interface SnowStats {
  eventId: number;
  players: number;
  boxes: number;
  built: number;
  /** Theo hộp (`item`, 0 mọi hộp) rồi số cần. */
  boxMilestones: { id: number; need: number; item: number; reached: number; claimed: number }[];
  buildMilestones: { id: number; need: number; item: number; reached: number; claimed: number }[];
  top: { characterId: number; name: string; boxes: number; built: number }[];
}

export interface WelfareGift {
  xu: number;
  items: RewardItem[];
}

export interface WelfareMilestone {
  id: number;
  need: number;
  gift: WelfareGift;
}

export interface WelfareRules {
  day: WelfareGift[];
  month: WelfareMilestone[];
  level: WelfareMilestone[];
  online: WelfareMilestone[];
}

export type DailyKind = "xu" | "use_item" | "boss" | "kill" | "upgrade";

export interface DailyDef {
  id: number;
  name: string;
  /** `%d` là chỗ của "tiến độ/mục tiêu". */
  text: string;
  kind: DailyKind;
  count: number;
  per_level: number;
  enabled: boolean;
}

export interface DailyReward {
  level: number;
  exp: number;
  xu: number;
}

export interface DailyRules {
  npc: number;
  per_day: number;
  reward_step: number;
  rewards: DailyReward[];
  /** Tên trường của server là `quest`. */
  quest: DailyDef[];
}

/** Một món của ô ngẫu nhiên (core `boss::PrizePick`): vật phẩm, hay tiền 40 Xu (Kim không nhận). */
export interface BossPrizePick {
  item: number;
  /** Số lượng bốc đều trong `min..=max`: vật phẩm tới 65.535, tiền tới 10^12. */
  min: number;
  max: number;
  /** Trọng số bốc trong ô. */
  weight: number;
  locked: boolean;
  /** Tỉ lệ khoá phần vạn: có thì thay `locked`, lưng chừng thì mỗi người nhận bốc một lần. Tiền không đặt. */
  lock_rate?: number;
}

/** Một ô ngẫu nhiên của quà boss thế giới: người nhận được đúng một món trong `picks`. */
export interface BossPrizeDraw {
  picks: BossPrizePick[];
}

export interface BossPrize {
  xu: number;
  items: RewardItem[];
  /** Các ô ngẫu nhiên, bốc riêng từng người lúc boss chết; server không gửi khi trống. */
  random?: BossPrizeDraw[];
}

export interface BossTier {
  min_level: number;
  /** 65535: không giới hạn trên. */
  max_level: number;
  threshold: number;
  reward: BossPrize;
  /** Tấn công, P.Thủ của boss trong trận người bậc này (server điền mặc định theo cấp khi chưa khai). */
  attack: number;
  defense: number;
  /** Sát thương (trận mặc Băng Kiếm, mang bình rỗng) cho mỗi Bình Huyết Linh được làm đầy; 0: bậc này không làm đầy. */
  vial_damage: number;
}

export interface WorldBossDef {
  spawn: number;
  hp: number;
  /** "HH:MM" giờ Việt Nam; null là luôn mở, hồi sinh. */
  daily: string | null;
  open_mins: number;
  top: number;
  tier: BossTier[];
  /** Quà của các hạng trong `top` không có dòng riêng ở `rank_rewards`. */
  top_reward: BossPrize;
  /** Quà riêng từng hạng từ hạng 1, thay `top_reward`; server không gửi khi trống. */
  rank_rewards?: BossPrize[];
  killer_reward: BossPrize;
  /** Số Bình Huyết Linh tối đa một người làm đầy mỗi lần boss xuất hiện; 0: tắt. */
  vial_max: number;
}

export interface PlayerMails {
  inbox: MailRow[];
  sent: SentMailRow[];
}

export interface RankTab {
  id: number;
  name: string;
  column: string;
  empty: boolean;
  /** Dòng là sứ quân (mã dòng là mã sứ quân, mở màn Sứ quân). */
  clans?: boolean;
}

export interface RankRow {
  rank: number;
  id: number;
  name: string;
  value: number;
  at: number;
  online: boolean;
}

export interface Ranking {
  tabs: RankTab[];
  tab: number;
  rows: RankRow[];
}

// Thống kê mã quà tặng (GET /gift-codes/stats).
export interface GiftMoney {
  xu: number
  kim: number
  /** Tổng số lượng vật phẩm. */
  items: number
}

export interface GiftStats {
  totals: {
    shared: number
    batch: number
    today: number
    week: number
    unclaimed: number
    activeCodes: number
    given: GiftMoney
  }
  /** Mỗi ngày một dòng, cũ trước; `day` là `yyyy-MM-dd` giờ Việt Nam. */
  days: { day: string; shared: number; batch: number }[]
  codes: {
    code: string
    /** Còn trong cấu hình đang chạy. */
    active: boolean
    used: number
    maxUses: number
    unclaimed: number
    lastAt: number | null
    given: GiftMoney
  }[]
  batches: {
    id: number
    name: string
    disabled: boolean
    total: number
    used: number
    unclaimed: number
    lastAt: number | null
    given: GiftMoney
  }[]
}

/** `POST /accounts/{username}/password`: `password` chỉ có khi server tự tạo (hiện một lần). */
export interface ResetPasswordResult {
  username: string
  password: string | null
  /** Người chơi đang online bị đẩy ra khỏi game. */
  kicked: boolean
}

/** `GET /metrics?days=N`: số liệu vận hành. Giờ là ms Unix, `day` là `yyyy-MM-dd` giờ Việt Nam. */
export interface OpsMetrics {
  now: number
  online: number
  /** 48 giờ gần nhất, cũ trước; giờ không có mẫu thì không có dòng. */
  hourly: { at: number; max: number; avg: number }[]
  /** Đúng N ngày, kết thúc hôm nay, cũ trước. */
  daily: { day: string; active: number; signups: number; peakOnline: number | null }[]
  /** Cùng N ngày; `dK` = số người đăng ký ngày đó còn chơi sau K ngày, `null` khi chưa tới ngày đó. */
  retention: { day: string; size: number; d1: number | null; d7: number | null; d30: number | null }[]
}

/** Quà trang bị của hộp (`[[open]]`): bảng theo cấp nhân vật (dòng cuối có `min_level` ≤ cấp), lọc giới tính, bốc đều. */
export interface OpenGearPool {
  min_level: number;
  items: number[];
}

export interface OpenGearGift {
  plus: number;
  /** 0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi. */
  quality: number;
  pools: OpenGearPool[];
}

/** Một phần quà, chọn theo `weight`: đúng một trong `item` (hay tiền 40, 42, số lượng bốc đều `min..=max`) và `gear`. */
export interface OpenGift {
  weight: number;
  item?: number;
  min: number;
  max: number;
  gear?: OpenGearGift;
  /** Phần vạn quà ra khoá (10 000 luôn khoá, 0 không khoá, ở giữa bốc từng món); không có: luôn khoá. Quà tiền không có. */
  lock_rate?: number;
  /** Cải trang: dùng được mấy ngày từ lần mặc đầu; không có: vĩnh viễn. */
  days?: number;
}

/** Một hộp đập hay mở được (khoá `open`). */
export interface OpenDef {
  item: number;
  fee: number;
  /** 0 Xu, 2 Kim. */
  currency: number;
  /** Cấp nhân vật thấp nhất được mở; 0 là không đòi. */
  level: number;
  /** Hộp chọn loại đồ: người chơi chọn nón, áo, vũ khí… rồi server bốc một món của loại đó; hộp có đúng một quà trang bị. */
  choose?: boolean;
  /** Hộp chọn món: người chơi chọn đúng một quà trong bảng (thú cưng, cánh…); quà nào cũng là món, không tiền, không trang bị, không lặp; weight bỏ qua. */
  pick?: boolean;
  gifts: OpenGift[];
}

export interface StatRange {
  stat: StatKey;
  min: number;
  max: number;
  weight: number;
  always: boolean;
}

/** Một loại trang bị ở một bậc: chỉ số chính và bộ chỉ số phụ để bốc. */
export interface GearKind {
  slot: string;
  tier: number;
  main: StatRange;
  subs: number;
  pool: StatRange[];
}

/** Cường hoá cộng dồn của một chỉ số ở một bậc: `add[n − 1]` là tổng thêm ở +n. */
export interface GearPlusRow {
  tier: number;
  stat: StatKey;
  add: number[];
}

/** Bộ cùng hệ: mặc đủ `need` món cùng hệ (phẩm chất ≥ `min_quality`) thì thêm % tấn công, % HP. */
export interface GearSetTier {
  need: number;
  attack_percent: number;
  hp_percent: number;
  min_quality: number;
}

/** Một dòng cánh, cải trang có thể bốc: gốc bốc đều `min..=max` (không nhân phẩm chất), cường hoá cộng vào không quá `cap` (bảng có `plus_percent` không dùng `cap`). */
export interface WingLine {
  stat: StatKey;
  min: number;
  max: number;
  cap: number;
  /** Phần khi bốc dòng (bốc theo weight, không trùng chỉ số). */
  weight: number;
}

/** `[gear.wing]` (`core::gear::WingRules`): mỗi cánh `lines` dòng; mỗi cấp + cộng `step[0]..=step[1]` vào một dòng. */
export interface WingRules {
  lines: number;
  pool: WingLine[];
  step: [number, number];
  /** Có thì thay `step`: mỗi cấp + mọi dòng tăng ngần này % gốc, bảng nhận cả chỉ số thẳng; 0 là không nâng cấp được. Cải trang dùng cách này. */
  plus_percent?: number;
  /** Trần cường hoá cánh theo cấp NHÂN VẬT (`max_level` tăng dần); rỗng thì theo trần của Pháp sư. */
  plus_cap: { max_level: number; plus: number }[];
  /** Cánh có số dòng, bảng dòng riêng; không có (hay server cũ) thì mọi cánh theo `lines`, `pool` chung. */
  items?: WingItem[];
  /** Số của bảng đang chạy và các bảng cũ mà món đã có vẫn theo: server tự đặt khi lưu, gửi lên gì cũng bị thay. */
  version?: number;
  former?: unknown[];
}

/** Số dòng và bảng dòng riêng của một cánh (`core::gear::WingItem`); `step`, `plus_cap` vẫn chung. */
export interface WingItem {
  item: number;
  lines: number;
  pool: WingLine[];
}

/** Khoá `gear`: `[gear]` trừ `drop_quality` (khoá riêng) và `active_quality`; gồm `[gear.wing]`. */
export interface GearTuning {
  quality_percent: [number, number, number, number];
  shop_quality: number;
  element_match_percent: [number, number, number, number];
  sets: GearSetTier[];
  plus: GearPlusRow[];
  kinds: GearKind[];
  /** Bản sửa lưu trước 08/12 không có: server lấy cánh của world.toml. */
  wing?: WingRules;
  /** Dòng chỉ số cải trang (`[gear.costume]`), cùng kiểu với cánh. Không có: server lấy của world.toml. */
  costume?: WingRules;
}

/** Một mốc quà lên cấp (khoá `level_mail`): lên tới `level` lúc chơi thì Hệ Thống gửi thư quà, mỗi mốc một lần. */
export interface LevelMail {
  level: number;
  gift: WelfareGift;
}

/**
 * Một dòng của bảng EXP (khoá `level_exp`, `core::tuning::levels`): EXP cần để từ cấp `level` lên cấp sau; dòng cuối là
 * thanh EXP của cấp cao nhất. Các dòng là cấp 1, 2, 3… liền nhau; số dòng là cấp tối đa.
 */
export interface LevelExpRow {
  level: number;
  exp: number;
}

/** Luật Chợ trời (khoá `market`, `[market]` của world.toml, `core::market::MarketRules`). */
export interface MarketRules {
  /** Phí mỗi lần đăng bán và mỗi lần gia hạn, Xu. */
  list_fee: number;
  /** Thời gian bán mỗi lần đăng; gia hạn cộng thêm chừng này (1–720 giờ). */
  list_hours: number;
  /** % trừ vào tiền người bán nhận, làm tròn xuống (0–100). */
  fee_percent: number;
  /** Giá cả lần đăng, Xu. */
  price_min: number;
  price_max: number;
  /** Số món một người đang bán (1–255). */
  listings_max: number;
  /** Cho đăng bán bằng Kim (khác game gốc, chủ game chọn 13/12); tắt thì tin Kim đang có vẫn mua được. */
  kim_enabled: boolean;
  /** Giá cả lần đăng bằng Kim (1 ≤ min ≤ max ≤ XU_MAX). */
  kim_price_min: number;
  kim_price_max: number;
  /** % trừ vào Kim người bán nhận, làm tròn xuống (0–100). */
  kim_fee_percent: number;
}
