// Kiểu khớp JSON của API quản trị (game-server/crates/server/src/admin/*.rs), cùng tên trường với struct serde.

export interface Status {
  protocol: number;
  uptime_secs: number;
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
  ok: boolean;
  actor: string;
  expires_at: number | null;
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

export interface Paged<T> {
  rows: T[];
  total: number;
  page: number;
  page_size: number;
}

export interface PlayerRow {
  id: number;
  name: string;
  level: number;
  map: number;
  map_name: string;
  username: string;
  online: boolean;
}

export interface Line {
  stat: string;
  base: number;
  plus: number;
}

export interface Item {
  slot: number;
  item_id: number;
  name: string;
  qty: number;
  durability: number;
  max_durability: number;
  locked: boolean;
  plus: number;
  element: number;
  element_name: string;
  quality: number;
  quality_name: string;
  roll: number;
  lines: Line[];
}

export interface Character {
  id: number;
  name: string;
  element: number;
  element_name: string;
  level: number;
  exp: number;
  exp_to_next: number;
  hp: number;
  xu: number;
  xu_khoa: number;
  luong: number;
  map: number;
  map_name: string;
  x: number;
  y: number;
  points: number;
  skill_points: number;
  exp_x2_until: number;
}

export interface Stats {
  potentials: number[];
  potential_names: string[];
  alloc: number[];
  attack: number;
  defense: number;
  accuracy: number;
  evasion: number;
  crit: number;
  max_hp: number;
}

export interface Quest {
  id: number;
  name: string;
  step: number;
  steps: number;
  step_text: string;
  progress: number;
  need: number;
  done: boolean;
}

export interface Account {
  username: string;
  full_name: string;
  birth_date: string;
  phone: string;
  locked_until: number | null;
  lock_reason: string | null;
  locked: boolean;
}

export interface PlayerDetail {
  character: Character;
  online: boolean;
  live: MapPlayer | null;
  stats: Stats;
  bag: Item[];
  equipment: Item[];
  skills: { id: number; name: string; level: number }[];
  quests: Quest[];
  daily: {
    day: string | null;
    taken: number;
    quest: { quest_id: number; level: number; progress: number; target: number } | null;
  };
  welfare: {
    month: number;
    days_checked: number;
    month_claimed: number[];
    level_claimed: number[];
    online_day: string | null;
    online_secs: number;
    online_claimed: number[];
  };
  unread_mail: number;
  account: Account;
}

export interface StuckRow {
  quest_id: number;
  name: string;
  step: number;
  step_text: string;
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
  seller_id: number;
  seller: string;
  listed_at: number;
  expires_at: number;
  expired: boolean;
}

export interface Boss {
  spawn: number;
  name: string;
  map: number;
  map_name: string;
  phase: "waiting" | "open" | "killed" | "escaped";
  session: number;
  hp: number;
  max_hp: number;
  fighting: number;
  players: number;
  started: number;
  ends_at: number | null;
  next_open: number;
  daily: string | null;
  open_mins: number;
}

export interface Events {
  xu_khoa_percent: number;
  xu_khoa_default: number;
  xu_khoa_min: number;
  xu_khoa_max: number;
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
}

export interface MailReq {
  to: number[] | "all";
  title: string;
  body: string;
  xu: number;
  xu_khoa: number;
  luong: number;
  items: MailItemReq[];
  dedup_key: string;
}

export interface MailResult {
  recipients: number;
  sent: number;
  duplicate: number;
  online: number;
  dedup_key: string;
}

export interface EditReq {
  level?: number;
  map?: number;
  x?: number;
  y?: number;
  quest?: { id: number; step: number; progress: number };
  xu?: number;
  xu_khoa?: number;
  luong?: number;
  kick?: boolean;
}

export interface SimPlayer {
  level: number;
  element: number;
  alloc: number[];
  equipment: { item: number; plus: number; quality: number; roll: number }[];
  skills: { id: number; level: number }[];
}

export interface SimReq {
  character_id?: number;
  player?: SimPlayer;
  mob: number;
  runs: number;
  seed: number;
  policy: "greedy" | "greedy_skill";
}

export interface SimResult {
  asked?: number;
  mob: string;
  mob_level: number;
  player_level: number;
  player_hp: number;
  player_attack: number;
  policy: string;
  seed: number;
  runs: number;
  wins: number;
  losses: number;
  timeouts: number;
  win_rate: number;
  avg_player_turns: number;
  avg_player_damage: number;
  avg_mob_damage: number;
  crit_rate: number;
  miss_rate: number;
  mob_miss_rate: number;
  avg_hp_left_percent: number;
  casts_per_battle: number;
  elapsed_ms: number;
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
