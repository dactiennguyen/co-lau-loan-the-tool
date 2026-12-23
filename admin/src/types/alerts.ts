// Kiểu của Hoàn đồ (POST /players/{id}/restore) và Cảnh báo bất thường (/alerts):
// docs/rules/admin.md#hoàn-đồ, #cảnh-báo-bất-thường, docs/admin-openapi.json.

export type RestoreSource = 'item' | 'action'

/** Đã hoàn: ai, lúc nào, lý do, thư nào (cột `restored` của lịch sử đồ và đập, mở). */
export interface Restored {
  at: number
  actor: string
  reason: string
  mailId: number | null
}

export interface RestoreRequest {
  source: RestoreSource
  rowId: number
  /** 1–200 ký tự; thử trước không cần. */
  reason?: string
  /** Dòng "Đập, mở": hoàn cả tiền đã trả. */
  refundCost?: boolean
  dryRun?: boolean
}

export interface RestoreItem {
  item: number
  name: string
  qty: number
  plus: number
  quality: number
  element: number
  roll: number
  locked: boolean
  durability: number
}

export interface RestoreResult {
  source: RestoreSource
  rowId: number
  characterId: number
  dryRun: boolean
  items: RestoreItem[]
  xu: number
  xuKhoa: number
  kim: number
  refundCost: boolean
  /** Có đủ hệ, cờ khoá như lúc mất (dòng ghi trước migration 0046 thì không). */
  exact: boolean
  /** Món tụt cấp còn trong túi hay đang mặc. */
  stillHeld: { place: 'bag' | 'stash' | 'worn'; slot: number; plus: number } | null
  /** Thư đã gửi (null khi thử trước). */
  mailId: number | null
  online: boolean
}

export type AlertRule =
  | 'money'
  | 'transfer'
  | 'exp_rate'
  | 'lucky'
  | 'same_ip'
  | 'fast_actions'
  | 'auto_fast'
  | 'too_early'
  | 'gap_regular'
  | 'no_device'
  | 'move_reject'
  | 'nonstop'
  | 'device_tamper'
  | 'device_rooted'
export type AlertSeverity = 'low' | 'medium' | 'high'
export type AlertStatus = 'new' | 'seen' | 'ignored'

export interface MoneyWindow {
  currency: string
  item: number
  hours: number
  net: number
  limit: number
}

export interface MoneySource {
  currency: string
  source: string
  hour: number
  day: number
}

export interface IpPartner {
  characterId: number
  name: string
  ips: string[]
  market: number
  marketXu: number
  /** Kim của các lần mua bán chợ bằng Kim (tính riêng, không cộng vào marketXu). */
  marketKim?: number
  mails: number
  mailItems: number
  lastAt: number
}

/** Số liệu theo luật; trường có hay không tuỳ luật (docs/rules/admin.md#cảnh-báo-bất-thường). */
export interface AlertEvidence {
  // money, transfer
  windows?: MoneyWindow[]
  sources?: MoneySource[]
  // exp_rate
  windowMinutes?: number
  exp?: number
  perHour?: number
  level?: number
  levelFrom?: number
  levelTo?: number
  percentile?: number
  percentileExp?: number
  ratio?: number
  multiple?: number
  sample?: number
  // lucky
  hours?: number
  rows?: number
  successes?: number
  expected?: number
  z?: number
  p?: number
  byKind?: { kind: string; rows: number; successes: number; expected: number }[]
  // same_ip
  trades?: number
  marketXu?: number
  marketKim?: number
  partners?: IpPartner[]
  // fast_actions, auto_fast (hours ở trên; auto_fast chỉ có battles, fast, fastMs, min…, lastAt)
  battles?: number
  fast?: number
  regular?: number
  auto?: number
  fastMs?: number
  regularSdMs?: number
  minBattles?: number
  minActions?: number
  bestMedianMs?: number
  avgMedianMs?: number
  minMs?: number
  lastAt?: number
  // too_early (hours, battles, lastAt ở trên)
  moves?: number
  early?: number
  minMoves?: number
  marginMs?: number
  maxGapMs?: number
  // gap_regular (hours, lastAt ở trên)
  gaps?: number
  p50Ms?: number
  p90Ms?: number
  maxP90Ms?: number
  minGaps?: number
  // no_device (hours, battles, minBattles, lastAt ở trên); 0 là chưa từng có báo cáo
  lastReportAt?: number
  // move_reject (hours, lastAt ở trên)
  count?: number
  min?: number
  outside?: number
  jump?: number
  physics?: number
  speed?: number
  // count = suspect + lag; cảnh báo cũ (trước khi tách lag) không có các số này
  suspect?: number
  lag?: number
  clock?: number
  clockPercent?: number
  minClock?: number
  maps?: number[]
  // nonstop (hours là số giờ đánh liền, battles ở trên)
  from?: number
  to?: number
  minHours?: number
  gapMinutes?: number
  // device_tamper, device_rooted (game-server/docs/rules/device.md): mã cờ (`frida`, `root`…), dòng bằng chứng client gửi
  platform?: string
  flags?: string[]
  checked?: string[]
  appVersion?: string
  model?: string
  os?: string
  /** Mã máy đã băm (32 hex); rỗng: client không đọc được. */
  deviceId?: string
  evidence?: string[]
  at?: number
}

export interface AlertRow {
  id: number
  rule: AlertRule
  ruleName: string
  characterId: number
  /** Rỗng khi nhân vật không còn. */
  name: string
  severity: AlertSeverity
  severityName: string
  status: AlertStatus
  statusName: string
  evidence: AlertEvidence
  firstSeen: number
  lastSeen: number
  hits: number
  note: string
  updatedBy: string | null
  updatedAt: number | null
}

export interface AlertScan {
  at: number
  created: number
  updated: number
  byRule: { rule: AlertRule; name: string; found: number }[]
  pruned: number
  ms: number
}

export interface CodeName<T extends string = string> {
  code: T
  name: string
}

export interface AlertsPage {
  items: AlertRow[]
  total: number
  limit: number
  offset: number
  counts: { new: number; seen: number; ignored: number }
  lastScan: AlertScan | null
  scanMinutes: number
  enabled: boolean
  rules: CodeName<AlertRule>[]
  /** Số cảnh báo từng luật theo trạng thái, mức đang lọc (không theo lọc luật). */
  ruleCounts: { rule: AlertRule; count: number }[]
  severities: CodeName<AlertSeverity>[]
  statuses: CodeName<AlertStatus>[]
}

export interface AlertFilter {
  status?: AlertStatus
  /** Một trong các luật này; rỗng là mọi luật. */
  rules?: AlertRule[]
  severity?: AlertSeverity
  characterId?: number
}

/** Mục `[alerts]` (khoá cấu hình `alerts`, `core::alerts::AlertRules`). */
export interface AlertRules {
  enabled: boolean
  scan_minutes: number
  high_multiple: number
  xu_hour: number
  xu_day: number
  xu_khoa_hour: number
  xu_khoa_day: number
  kim_hour: number
  kim_day: number
  transfer_xu_day: number
  transfer_xu_khoa_day: number
  transfer_kim_day: number
  exp_window_minutes: number
  exp_percentile: number
  exp_multiple: number
  exp_min_sample: number
  exp_level_band: number
  exp_min: number
  lucky_window_hours: number
  lucky_min_rows: number
  lucky_max_p: number
  same_ip_window_hours: number
  same_ip_min_trades: number
  same_ip_ignore: string[]
  fast_window_hours: number
  fast_react_ms: number
  regular_sd_ms: number
  fast_min_actions: number
  fast_min_battles: number
  auto_fast_ms: number
  auto_fast_min_actions: number
  auto_fast_min_battles: number
  too_early_min_moves: number
  too_early_margin_ms: number
  gap_min_battles: number
  gap_p90_ms: number
  no_device_min_battles: number
  move_window_hours: number
  move_min_rejects: number
  move_min_clock: number
  nonstop_hours: number
  nonstop_gap_minutes: number
  /** Kiểm tra thiết bị (DeviceCheck lúc vào game): tắt là công tắc từ xa, client không kiểm và server bỏ DeviceReport. */
  device_checks: boolean
}
