// Kiểu khớp JSON của API quản trị (game-server/crates/server/src/admin/*.rs, camelCase như ola).
// Tài liệu đầy đủ: game-server/docs/admin-openapi.json, Swagger UI ở /swagger của cổng quản trị.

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
  actor: string;
  expiresAt: number | null;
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
  id: number;
  name: string;
  level: number;
  map: number;
  mapName: string;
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
}

export interface Character {
  id: number;
  name: string;
  element: number;
  elementName: string;
  level: number;
  exp: number;
  expToNext: number;
  hp: number;
  xu: number;
  xuKhoa: number;
  luong: number;
  map: number;
  mapName: string;
  x: number;
  y: number;
  points: number;
  skillPoints: number;
  expX2Until: number;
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
  phone: string;
  lockedUntil: number | null;
  lockReason: string | null;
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

export interface Events {
  xuKhoaPercent: number;
  xuKhoaDefault: number;
  xuKhoaMin: number;
  xuKhoaMax: number;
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
  xuKhoa: number;
  luong: number;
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
  map?: number;
  x?: number;
  y?: number;
  quest?: { id: number; step: number; progress: number };
  xu?: number;
  xuKhoa?: number;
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
