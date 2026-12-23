// Dữ liệu mẫu cho Hoàn đồ và Cảnh báo bất thường (chế độ xem mẫu, không gọi server).
import type { ActionLog, ItemLog } from "@/types";
import type {
  AlertRow,
  AlertRule,
  AlertRules,
  AlertScan,
  AlertSeverity,
  AlertStatus,
  AlertsPage,
  RestoreItem,
  RestoreRequest,
  RestoreResult,
} from "@/types/alerts";

const H = 3_600_000;

const RULES: [AlertRule, string][] = [
  ["money", "Lãi tiền bất thường"],
  ["transfer", "Nhận tiền qua chợ, thư"],
  ["exp_rate", "EXP mỗi giờ quá cao"],
  ["lucky", "May mắn bất thường"],
  ["same_ip", "Cùng IP giao dịch"],
  ["fast_actions", "Đi nước nhanh như máy"],
  ["auto_fast", "Tự động nhanh hơn game cho phép"],
  ["too_early", "Đi nước trước khi game diễn xong"],
  ["gap_regular", "Nghỉ giữa trận đều như máy"],
  ["no_device", "Đánh tay rất nhiều, không báo thiết bị"],
  ["move_reject", "Đi quá tốc, sai luật đi"],
  ["nonstop", "Đánh liền nhiều giờ"],
  ["device_tamper", "Công cụ can thiệp vào game"],
  ["device_rooted", "Máy root, jailbreak, giả lập"],
];
const SEVERITIES: [AlertSeverity, string][] = [
  ["low", "Thấp"],
  ["medium", "Trung bình"],
  ["high", "Cao"],
];
const STATUSES: [AlertStatus, string][] = [
  ["new", "Mới"],
  ["seen", "Đã xem"],
  ["ignored", "Bỏ qua"],
];
const name = <T extends string>(list: [T, string][], code: T) => list.find(([c]) => c === code)?.[1] ?? code;

export const ALERT_RULES_DEFAULT: AlertRules = {
  enabled: true,
  scan_minutes: 10,
  high_multiple: 3,
  xu_hour: 5_000_000,
  xu_day: 30_000_000,
  xu_khoa_hour: 2_000_000,
  xu_khoa_day: 10_000_000,
  kim_hour: 1_000,
  kim_day: 5_000,
  transfer_xu_day: 20_000_000,
  transfer_xu_khoa_day: 10_000_000,
  transfer_kim_day: 5_000,
  exp_window_minutes: 60,
  exp_percentile: 95,
  exp_multiple: 3,
  exp_min_sample: 10,
  exp_level_band: 5,
  exp_min: 1_000,
  lucky_window_hours: 168,
  lucky_min_rows: 20,
  lucky_max_p: 0.0001,
  same_ip_window_hours: 72,
  same_ip_min_trades: 1,
  same_ip_ignore: [],
  fast_window_hours: 24,
  fast_react_ms: 300,
  regular_sd_ms: 25,
  fast_min_actions: 5,
  fast_min_battles: 10,
  auto_fast_ms: 900,
  auto_fast_min_actions: 3,
  auto_fast_min_battles: 10,
  too_early_min_moves: 300,
  too_early_margin_ms: 300,
  gap_min_battles: 500,
  gap_p90_ms: 11_000,
  no_device_min_battles: 1_000,
  move_window_hours: 1,
  move_min_rejects: 60,
  move_min_clock: 2,
  nonstop_hours: 8,
  nonstop_gap_minutes: 10,
  device_checks: true,
};

function row(
  id: number,
  rule: AlertRule,
  characterId: number,
  who: string,
  severity: AlertSeverity,
  status: AlertStatus,
  ago: number,
  evidence: AlertRow["evidence"],
  hits = 1,
  note = "",
): AlertRow {
  const t = Date.now();
  return {
    id,
    rule,
    ruleName: name(RULES, rule),
    characterId,
    name: who,
    severity,
    severityName: name(SEVERITIES, severity),
    status,
    statusName: name(STATUSES, status),
    evidence,
    firstSeen: t - ago - hits * 10 * 60_000,
    lastSeen: t - ago,
    hits,
    note,
    updatedBy: status === "new" ? null : "quantri",
    updatedAt: status === "new" ? null : t - ago / 2,
  };
}

const alerts: AlertRow[] = [
  row(18, "no_device", 108, "Xã Hội Đen", "high", "new", 60_000, {
    hours: 24, battles: 4606, minBattles: 1000, lastReportAt: 0, lastAt: Date.now() - 60_000,
  }),
  row(17, "gap_regular", 108, "Xã Hội Đen", "high", "new", 60_000, {
    hours: 24, gaps: 4588, p50Ms: 2469, p90Ms: 2921, maxP90Ms: 11_000, minGaps: 500, lastAt: Date.now() - 60_000,
  }),
  row(16, "too_early", 108, "Xã Hội Đen", "high", "new", 60_000, {
    hours: 24, battles: 2410, moves: 6820, early: 5930, minMoves: 300, marginMs: 300, maxGapMs: 1380,
    lastAt: Date.now() - 2 * 60_000,
  }),
  row(15, "auto_fast", 107, "Tốc Biến", "high", "new", 3 * 60_000, {
    hours: 24, battles: 1545, fast: 1267, fastMs: 900, minBattles: 10, minActions: 3,
    bestMedianMs: 323, avgMedianMs: 799, minMs: 290, lastAt: Date.now() - 5 * 60_000,
  }),
  row(14, "device_tamper", 105, "Bot Một", "high", "new", 2 * 60_000, {
    platform: "android", flags: ["root", "frida", "hook"], checked: ["root", "emulator", "frida", "hook", "debugger", "system_debuggable"],
    appVersion: "0.1.118", model: "Xiaomi Redmi Note 12",
    evidence: ["su:/sbin/su", "maps:frida-agent-64.so", "thread:gum-js-loop", "port:27042", "libc:open trampoline"],
    at: Date.now() - 2 * 60_000,
  }, 2),
  row(13, "device_rooted", 105, "Bot Một", "low", "new", 2 * 60_000, {
    platform: "android", flags: ["root", "frida", "hook"], checked: ["root", "emulator", "frida", "hook", "debugger", "system_debuggable"],
    appVersion: "0.1.118", model: "Xiaomi Redmi Note 12",
    evidence: ["su:/sbin/su", "maps:frida-agent-64.so", "thread:gum-js-loop", "port:27042", "libc:open trampoline"],
    at: Date.now() - 2 * 60_000,
  }, 2),
  row(12, "fast_actions", 105, "Bot Một", "high", "new", 3 * 60_000, {
    hours: 24, battles: 212, fast: 198, regular: 40, auto: 0, fastMs: 300, regularSdMs: 25, minBattles: 10, minActions: 5,
    bestMedianMs: 12, avgMedianMs: 31, minMs: 4, lastAt: Date.now() - 4 * 60_000,
  }, 4),
  row(11, "move_reject", 105, "Bot Một", "medium", "new", 8 * 60_000, {
    hours: 1, count: 140, suspect: 118, lag: 22, min: 60, clock: 3, clockPercent: 198, minClock: 2, outside: 0, jump: 6, physics: 22, speed: 112, maps: [3, 8], lastAt: Date.now() - 9 * 60_000,
  }),
  row(10, "nonstop", 106, "Thức Đêm", "low", "new", 12 * 60_000, {
    from: Date.now() - 11 * H, to: Date.now() - 12 * 60_000, hours: 10.8, battles: 640, minHours: 8, gapMinutes: 10,
  }),
  row(9, "money", 101, "Thử Một", "high", "new", 5 * 60_000, {
    windows: [
      { currency: "xu", item: 40, hours: 1, net: 18_400_000, limit: 5_000_000 },
      { currency: "xu", item: 40, hours: 24, net: 31_000_000, limit: 30_000_000 },
    ],
    sources: [
      { currency: "xu", source: "sell", hour: 17_900_000, day: 29_000_000 },
      { currency: "xu", source: "battle", hour: 500_000, day: 2_000_000 },
    ],
  }, 3),
  row(8, "same_ip", 102, "Thử Hai", "high", "new", 15 * 60_000, {
    hours: 72,
    trades: 6,
    marketXu: 42_000_000,
    marketKim: 300,
    partners: [
      { characterId: 103, name: "Kiếm Khách", ips: ["113.161.4.20"], market: 4, marketXu: 42_000_000, marketKim: 300, mails: 2, mailItems: 15, lastAt: Date.now() - H },
    ],
  }),
  row(7, "same_ip", 103, "Kiếm Khách", "high", "new", 15 * 60_000, {
    hours: 72,
    trades: 6,
    marketXu: 0,
    partners: [
      { characterId: 102, name: "Thử Hai", ips: ["113.161.4.20"], market: 4, marketXu: 0, mails: 2, mailItems: 0, lastAt: Date.now() - H },
    ],
  }),
  row(6, "exp_rate", 104, "Lam Vũ", "medium", "new", 25 * 60_000, {
    windowMinutes: 60, exp: 184_000, perHour: 184_000, level: 42, levelFrom: 37, levelTo: 47, percentile: 95, percentileExp: 48_500,
    ratio: 3.79, multiple: 3, sample: 37,
  }, 2),
  row(5, "lucky", 101, "Thử Một", "medium", "seen", 2 * H, {
    hours: 168, rows: 30, successes: 25, expected: 6, z: 8.66, p: 3.2e-12,
    byKind: [{ kind: "upgrade", rows: 30, successes: 25, expected: 6 }],
  }, 5, "Đã hỏi, đang theo dõi"),
  row(4, "transfer", 103, "Kiếm Khách", "low", "ignored", 6 * H, {
    windows: [{ currency: "xu", item: 40, hours: 24, net: 24_000_000, limit: 20_000_000 }],
    sources: [{ currency: "xu", source: "market", hour: 0, day: 24_000_000 }],
  }, 8, "Bán đồ hiếm thật, bỏ qua"),
];
let lastScan: AlertScan | null = null;

function alertsPage(q: URLSearchParams): AlertsPage {
  const status = q.get("status");
  const rules = (q.get("rule") ?? "").split(",").filter(Boolean);
  const severity = q.get("severity");
  const ch = Number(q.get("characterId")) || 0;
  const rest = alerts.filter((a) => (!status || a.status === status) && (!severity || a.severity === severity) && (!ch || a.characterId === ch));
  const hit = rest.filter((a) => !rules.length || rules.includes(a.rule)).sort((a, b) => b.lastSeen - a.lastSeen);
  const limit = Number(q.get("limit") ?? 20) || 20;
  const offset = Number(q.get("offset") ?? 0) || 0;
  const count = (s: AlertStatus) => alerts.filter((a) => a.status === s).length;
  return {
    items: hit.slice(offset, offset + limit),
    total: hit.length,
    limit,
    offset,
    counts: { new: count("new"), seen: count("seen"), ignored: count("ignored") },
    lastScan,
    scanMinutes: 10,
    enabled: true,
    rules: RULES.map(([code, n]) => ({ code, name: n })),
    ruleCounts: RULES.map(([code]) => ({ rule: code, count: rest.filter((a) => a.rule === code).length })),
    severities: SEVERITIES.map(([code, n]) => ({ code, name: n })),
    statuses: STATUSES.map(([code, n]) => ({ code, name: n })),
  };
}

function restore(id: number, req: RestoreRequest, itemLog: ItemLog[], actionLog: ActionLog[]): RestoreResult {
  const items: RestoreItem[] = [];
  const money = { xu: 0, xuKhoa: 0, kim: 0 };
  let exact = true;
  let still: RestoreResult["stillHeld"] = null;
  let target: { restored: ItemLog["restored"] } | undefined;
  const grant = (item: number, nm: string, qty: number, plus = 0, quality = 0, element = 0, locked = true, roll = 0) =>
    items.push({ item, name: nm, qty, plus, quality, element, roll, locked, durability: 60 });
  if (req.source === "item") {
    const r = itemLog.find((x) => x.id === req.rowId);
    if (!r) throw new Error(`Không có dòng #${req.rowId} trong lịch sử đồ của nhân vật này`);
    if (r.qty >= 0) throw new Error("Dòng này là nhận đồ, không có gì để hoàn");
    target = r;
    exact = r.element != null && r.locked != null;
    if (r.item === 40) money.xu = -r.qty;
    else if (r.item === 41) money.xuKhoa = -r.qty;
    else if (r.item === 42) money.kim = -r.qty;
    else grant(r.item, r.name, -r.qty, r.plus, r.quality, r.element ?? 0, r.locked ?? true, r.roll);
  } else if (req.source === "action") {
    const r = actionLog.find((x) => x.id === req.rowId);
    if (!r) throw new Error(`Không có dòng #${req.rowId} trong lịch sử đập, mở của nhân vật này`);
    if (r.result === "success") throw new Error("Việc này thành công, không có gì để hoàn");
    target = r;
    if (r.result === "downgrade") {
      grant(r.item, r.itemName, 1, r.plusBefore, r.quality, r.elementBefore, true, 4711);
      still = { place: "bag", slot: r.slot ?? 0, plus: r.plusAfter };
    }
    for (const m of r.materials) grant(m.item, m.name, m.qty, m.plus, m.quality);
    if (req.refundCost) Object.assign(money, { xu: r.xu, xuKhoa: r.xuKhoa, kim: r.kim });
  } else throw new Error(`source không có: ${req.source} (item, action)`);
  if (target?.restored) throw new Error(`Dòng này đã hoàn lúc ${new Date(target.restored.at).toLocaleString("vi-VN")} (${target.restored.actor})`);
  if (!req.dryRun && !(req.reason ?? "").trim()) throw new Error("Cần lý do hoàn");
  const mailId = req.dryRun ? null : 5000 + Math.floor(Math.random() * 1000);
  if (!req.dryRun && target) target.restored = { at: Date.now(), actor: "quantri", reason: (req.reason ?? "").trim(), mailId };
  return {
    source: req.source,
    rowId: req.rowId,
    characterId: id,
    dryRun: !!req.dryRun,
    items,
    ...money,
    refundCost: !!req.refundCost && req.source === "action",
    exact,
    stillHeld: still,
    mailId,
    online: id === 101,
  };
}

/** Trả `undefined` khi đường dẫn không thuộc hai phần này để sampleFetch xử lý tiếp. */
export function sampleAlertsFetch(
  method: string,
  p: string,
  q: URLSearchParams,
  body: unknown,
  logs: { itemLog: ItemLog[]; actionLog: ActionLog[] },
): unknown {
  const rm = p.match(/^\/players\/(\d+)\/restore$/);
  if (rm && method === "POST") return restore(Number(rm[1]), body as RestoreRequest, logs.itemLog, logs.actionLog);
  if (p === "/alerts" && method === "GET") return alertsPage(q);
  if (p === "/alerts/scan" && method === "POST") {
    const n = alerts.filter((a) => a.status !== "ignored").length;
    alerts.forEach((a) => {
      a.hits += 1;
      a.lastSeen = Date.now();
    });
    lastScan = {
      at: Date.now(),
      created: 0,
      updated: alerts.length,
      byRule: RULES.map(([code, nm]) => ({ rule: code, name: nm, found: alerts.filter((a) => a.rule === code).length })),
      pruned: 0,
      ms: 18 + n,
    };
    return lastScan;
  }
  if (p === "/alerts/seen" && method === "POST") {
    const b = (body ?? {}) as { rule?: string; severity?: string; characterId?: number };
    const rules = (b.rule ?? "").split(",").filter(Boolean);
    let updated = 0;
    for (const a of alerts) {
      if (a.status !== "new" || (rules.length && !rules.includes(a.rule))) continue;
      if ((b.severity && a.severity !== b.severity) || (b.characterId && a.characterId !== b.characterId)) continue;
      a.status = "seen";
      a.statusName = name(STATUSES, "seen");
      a.updatedBy = "quantri";
      a.updatedAt = Date.now();
      updated += 1;
    }
    return { updated };
  }
  const am = p.match(/^\/alerts\/(\d+)$/);
  if (am && method === "PATCH") {
    const a = alerts.find((x) => x.id === Number(am[1]));
    if (!a) throw new Error(`Không có cảnh báo #${am[1]}`);
    const b = body as { status?: AlertStatus; note?: string };
    if (b.status == null && b.note == null) throw new Error("Cần trạng thái hay ghi chú");
    if (b.status) {
      a.status = b.status;
      a.statusName = name(STATUSES, b.status);
    }
    if (b.note != null) a.note = b.note.trim();
    a.updatedBy = "quantri";
    a.updatedAt = Date.now();
    return a;
  }
  return undefined;
}
