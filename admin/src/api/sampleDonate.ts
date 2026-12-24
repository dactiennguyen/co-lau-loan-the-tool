// Dữ liệu mẫu cho Donate (ủng hộ chuyển khoản; chế độ xem mẫu, không gọi server). Tên, số tài khoản đều giả.
import { ApiError } from "@/lib/apiError";
import { NOTE_MAX, quote } from "@/lib/donate";
import type {
  AssignRequest,
  DonateRules,
  DonationOut,
  DonationsPage,
  DonationStats,
  DonationStatus,
  DonationTotals,
  Donor,
  MilestoneOut,
  MilestonesPage,
  WebhookKey,
} from "@/types/donate";

const H = 3_600_000;
const DAY = 24 * H;
const VN = 7 * H;
const vnDay = (at: number) => new Date(at + VN).toISOString().slice(0, 10);
const startOfVnDay = (at: number) => Math.floor((at + VN) / DAY) * DAY - VN;
const noise = (i: number) => Math.abs(Math.sin(i * 12.9898) * 43758.5453) % 1;

/** `[donate]` của world.toml: tắt, chưa có ngân hàng. */
export const DONATE_DEFAULT: DonateRules = {
  enabled: false,
  bank: { name: "", bin: "", account_number: "", account_name: "" },
  memo_template: "TNSQ {username}",
  min_amount: 10_000,
  step_amount: 1_000,
  presets: [20_000, 50_000, 100_000, 200_000, 500_000, 1_000_000],
  kim_per_thousand: 1,
  bonus: [],
  promos: [],
  via_mail: false,
  game_button: { android: false, ios: false, pc: false },
};

/** Bản đã sửa ở trang quản trị (mẫu): đã mở, có ngân hàng, có bậc thưởng. */
export const DONATE_SAMPLE: DonateRules = {
  ...DONATE_DEFAULT,
  enabled: true,
  bank: { name: "MB Bank", bin: "970422", account_number: "0123456789", account_name: "NGUYEN VAN MAU" },
  kim_per_thousand: 2,
  bonus: [
    { min_amount: 200_000, percent: 10 },
    { min_amount: 500_000, percent: 20 },
  ],
  // Đợt đã hết, đợt đang chạy (quanh hôm nay), đợt chưa tới.
  promos: [
    { name: "Mừng khai mở", start: startOfVnDay(Date.now()) - 20 * DAY, end: startOfVnDay(Date.now()) - 13 * DAY, percent: 30, first_only: false },
    { name: "Cuối tuần vàng", start: startOfVnDay(Date.now()) - 2 * DAY, end: startOfVnDay(Date.now()) + 2 * DAY, percent: 15, first_only: false },
    { name: "Lần đầu x2", start: startOfVnDay(Date.now()) - 2 * DAY, end: startOfVnDay(Date.now()) + 2 * DAY, percent: 100, first_only: true },
    { name: "Tết Dương lịch", start: startOfVnDay(Date.now()) + 10 * DAY, end: startOfVnDay(Date.now()) + 13 * DAY, percent: 25, first_only: false },
  ],
};

const STATUS_NAMES: [DonationStatus, string][] = [
  ["processing", "Đang gửi quà"],
  ["credited", "Đã gửi quà"],
  ["no_match", "Không khớp tài khoản"],
  ["no_character", "Chưa có nhân vật"],
  ["below_min", "Dưới mức tối thiểu"],
  ["disabled", "Lúc đang tắt"],
  ["outgoing", "Tiền ra"],
  ["failed", "Lỗi"],
  ["ignored", "Đã bỏ qua"],
];
const statusName = (s: DonationStatus) => STATUS_NAMES.find(([c]) => c === s)?.[1] ?? s;
const ASSIGNABLE: DonationStatus[] = ["no_match", "no_character", "below_min", "disabled"];
const RETRYABLE: DonationStatus[] = ["processing", "failed"];

export interface SampleAccount {
  username: string;
  id: number;
  name: string;
}

/** Tài khoản có trong mẫu mà chưa tạo nhân vật. */
const NO_CHARACTER = "tieuho_99";

function row(d: Omit<DonationOut, "statusName" | "assignable" | "retryable">): DonationOut {
  return {
    ...d,
    statusName: statusName(d.status),
    assignable: ASSIGNABLE.includes(d.status),
    retryable: RETRYABLE.includes(d.status) && d.characterId != null,
  };
}

const AMOUNTS = [20_000, 50_000, 50_000, 100_000, 100_000, 200_000, 500_000, 30_000, 1_000_000, 150_000];
let donations: DonationOut[] | null = null;

/** Khoá webhook mẫu: chưa đặt ở Cài đặt, có khoá của biến môi trường (như server dev). */
let webhookKey: WebhookKey = {
  active: true,
  source: "env",
  hint: "7f3a",
  updatedAt: null,
  updatedBy: null,
  env: true,
  path: "/api/v1/donate/webhook/sieuthicode",
  keyMin: 16,
  keyMax: 200,
};

function setWebhookKey(body: unknown): WebhookKey {
  const secret = ((body as { secret?: string | null } | undefined)?.secret ?? "").trim();
  if (!secret) {
    webhookKey = {
      ...webhookKey,
      active: webhookKey.env,
      source: webhookKey.env ? "env" : null,
      hint: webhookKey.env ? "7f3a" : null,
      updatedAt: null,
      updatedBy: null,
    };
    return webhookKey;
  }
  if (secret.length < webhookKey.keyMin || secret.length > webhookKey.keyMax)
    throw new ApiError(400, `Khoá webhook dài từ ${webhookKey.keyMin} tới ${webhookKey.keyMax} ký tự`, undefined, "invalid");
  if (!/^[\x21-\x7e]+$/.test(secret))
    throw new ApiError(400, "Khoá webhook chỉ gồm chữ không dấu, số và ký hiệu, không có dấu cách", undefined, "invalid");
  webhookKey = { ...webhookKey, active: true, source: "admin", hint: secret.slice(-4), updatedAt: Date.now(), updatedBy: "quantri" };
  return webhookKey;
}

/** 75 ngày giao dịch: phần lớn đã gửi quà, vài giao dịch cần xem ở đầu danh sách. */
function seed(accounts: SampleAccount[]): DonationOut[] {
  const out: DonationOut[] = [];
  const now = Date.now();
  let n = 0;
  for (let day = 75; day >= 0; day--) {
    const count = Math.floor(noise(day + 3) * 4) + (day % 7 === 5 ? 3 : 0);
    for (let k = 0; k < count; k++) {
      n++;
      const at = now - day * DAY - Math.floor(noise(n * 7) * 20 * H) - H;
      if (at > now) continue;
      const acc = accounts[Math.floor(noise(n * 3) * accounts.length)];
      const amount = AMOUNTS[Math.floor(noise(n * 5) * AMOUNTS.length)];
      const q = quote(DONATE_SAMPLE, amount, at, (i) => {
        const p = DONATE_SAMPLE.promos![i];
        return out.some((o) => o.username === acc.username && o.createdAt >= p.start && o.createdAt < at);
      });
      grantMilestones(acc, amount, at, `FT${String(25_340_000 + n * 37)}`, out);
      out.push(
        row({
          id: n,
          txId: `FT${String(25_340_000 + n * 37)}`,
          description: `MBVCB.${9_100_000 + n}.TNSQ ${acc.username.toUpperCase()}.CT tu 0${900_000_000 + n * 13} NGUYEN VAN ${["AN", "BINH", "CUONG", "DUNG"][n % 4]}`,
          amount,
          incoming: true,
          status: "credited",
          username: acc.username,
          characterId: acc.id,
          kim: q.kim,
          bonusPercent: q.bonusPercent,
          promo: q.promo,
          note: null,
          actor: n % 9 === 0 ? "quantri" : null,
          createdAt: at,
          updatedAt: at + 2_000,
        }),
      );
    }
  }
  const t = (h: number) => now - h * H;
  const extra: Omit<DonationOut, "statusName" | "assignable" | "retryable">[] = [
    { id: 0, txId: "FT25349001", description: "MBVCB.9300001.ung ho game.CT tu 0901234567 TRAN THI B", amount: 100_000, incoming: true, status: "no_match", username: null, characterId: null, kim: 0, bonusPercent: 0, note: null, actor: null, createdAt: t(1.5), updatedAt: t(1.5) },
    { id: 0, txId: "FT25349002", description: `TNSQ ${NO_CHARACTER.replace("_", "")} chuyen tien`, amount: 50_000, incoming: true, status: "no_character", username: NO_CHARACTER, characterId: null, kim: 0, bonusPercent: 0, note: null, actor: null, createdAt: t(5), updatedAt: t(5) },
    { id: 0, txId: "FT25349003", description: `TNSQ ${accounts[1].username.toUpperCase()}`, amount: 5_000, incoming: true, status: "below_min", username: accounts[1].username, characterId: accounts[1].id, kim: 0, bonusPercent: 0, note: null, actor: null, createdAt: t(9), updatedAt: t(9) },
    { id: 0, txId: "FT25349004", description: `IBFT TNSQ ${accounts[2].username}`, amount: 200_000, incoming: true, status: "failed", username: accounts[2].username, characterId: accounts[2].id, kim: 440, bonusPercent: 10, note: "Gửi thư lỗi: hòm thư đầy", actor: null, createdAt: t(26), updatedAt: t(26) },
    { id: 0, txId: "FT25349005", description: "Chuyen tien phi dich vu SieuThiCode", amount: 99_000, incoming: false, status: "outgoing", username: null, characterId: null, kim: 0, bonusPercent: 0, note: null, actor: null, createdAt: t(30), updatedAt: t(30) },
    { id: 0, txId: "FT25349006", description: "chuyen nham", amount: 300_000, incoming: true, status: "ignored", username: null, characterId: null, kim: 0, bonusPercent: 0, note: "Chuyển nhầm, đã hoàn tiền", actor: "quantri", createdAt: t(50), updatedAt: t(48) },
    { id: 0, txId: "FT25349007", description: `TNSQ ${accounts[3].username}`, amount: 100_000, incoming: true, status: "disabled", username: accounts[3].username, characterId: accounts[3].id, kim: 0, bonusPercent: 0, note: null, actor: null, createdAt: t(70), updatedAt: t(70) },
  ];
  for (const e of extra) out.push(row({ ...e, id: ++n }));
  return out.sort((a, b) => b.createdAt - a.createdAt || b.id - a.id);
}

const milestones: MilestoneOut[] = [];

/** Mốc tích luỹ cũ theo tháng (đã thay bằng Mốc nạp): chỉ để bản mẫu có danh sách quà mốc đã gửi. */
const OLD_TIERS: Pick<MilestoneOut, "amount" | "kim" | "items">[] = [
  { amount: 200_000, kim: 50, items: [[301, 5]] },
  { amount: 500_000, kim: 150, items: [[301, 10], [331, 1, false]] },
  { amount: 1_000_000, kim: 400, items: [[331, 3]] },
];

/** Kỳ mốc (tháng, giờ Việt Nam). */
const monthKey = (at: number) => `m${vnDay(at).slice(0, 7)}`;

/** Quà mốc cũ của giao dịch `amount` lúc `at`, từ các giao dịch đã gửi quà trước nó: mốc `sum < amount ≤ sum + amount`. */
function grantMilestones(acc: SampleAccount, amount: number, at: number, txId: string, before: DonationOut[]) {
  const key = monthKey(at);
  const sum = before
    .filter((d) => d.username === acc.username && d.status === "credited" && monthKey(d.createdAt) === key)
    .reduce((s, d) => s + d.amount, 0);
  for (const t of OLD_TIERS.filter((t) => sum < t.amount && t.amount <= sum + amount))
    milestones.unshift({
      id: milestones.length + 1,
      username: acc.username,
      characterId: acc.id,
      period: key,
      amount: t.amount,
      kim: t.kim,
      items: t.items,
      txId,
      at: at + 2_000,
    });
}

function milestonePage(q: URLSearchParams): MilestonesPage {
  const limit = Math.min(Number(q.get("limit") ?? 20) || 20, 200);
  const offset = Number(q.get("offset") ?? 0) || 0;
  return { items: milestones.slice(offset, offset + limit), total: milestones.length, limit, offset };
}

const pending = (d: DonationOut) => d.assignable || d.retryable;

function totals(list: DonationOut[]): DonationTotals {
  return list.reduce((t, d) => ({ count: t.count + 1, amount: t.amount + d.amount, kim: t.kim + d.kim }), {
    count: 0,
    amount: 0,
    kim: 0,
  });
}

function list(all: DonationOut[], q: URLSearchParams): DonationsPage {
  const status = q.get("status") || undefined;
  if (status && !STATUS_NAMES.some(([c]) => c === status))
    throw new ApiError(400, `Không lọc được status = ${status}`, undefined, "invalid");
  const search = (q.get("search") ?? "").trim().toLowerCase();
  const from = q.get("from") ? Number(q.get("from")) : undefined;
  const to = q.get("to") ? Number(q.get("to")) : undefined;
  const items = all.filter(
    (d) =>
      (!status || d.status === status) &&
      (q.get("pending") !== "true" || pending(d)) &&
      (!q.get("incoming") || d.incoming === (q.get("incoming") === "true")) &&
      (!q.get("manual") || (d.status === "credited" && (d.actor != null) === (q.get("manual") === "true"))) &&
      (!search || [d.txId, d.description, d.username ?? ""].some((s) => s.toLowerCase().includes(search))) &&
      (from == null || d.createdAt >= from) &&
      (to == null || d.createdAt < to),
  );
  const limit = Math.min(200, Math.max(1, Number(q.get("limit") ?? 20)));
  const offset = Number(q.get("offset") ?? 0);
  return {
    items: items.slice(offset, offset + limit),
    total: items.length,
    limit,
    offset,
    statuses: STATUS_NAMES.map(([code, name]) => ({ code, name })),
    pending: totals(all.filter(pending)),
    webhook: webhookKey.active,
    webhookPath: "/api/v1/donate/webhook/sieuthicode",
    lastAt: all[0]?.createdAt ?? null,
  };
}

function stats(all: DonationOut[], q: URLSearchParams, accounts: SampleAccount[]): DonationStats {
  const now = Date.now();
  const to = q.get("to") ? Number(q.get("to")) : now;
  const from = Math.min(to, q.get("from") ? Number(q.get("from")) : to - 30 * DAY);
  const month = (to - from) / DAY > 62;
  const credited = all.filter((d) => d.status === "credited");
  const inRange = credited.filter((d) => d.createdAt >= from && d.createdAt < to);
  const today = vnDay(now);
  const series = new Map<string, { date: string; count: number; amount: number; kim: number }>();
  for (const d of [...inRange].sort((a, b) => a.createdAt - b.createdAt)) {
    const key = month ? vnDay(d.createdAt).slice(0, 7) : vnDay(d.createdAt);
    const s = series.get(key) ?? { date: key, count: 0, amount: 0, kim: 0 };
    s.count++;
    s.amount += d.amount;
    s.kim += d.kim;
    series.set(key, s);
  }
  const top = new Map<string, Donor>();
  for (const d of inRange) {
    const u = d.username ?? "";
    const x = top.get(u) ?? { username: u, name: accounts.find((a) => a.username === u)?.name ?? "", count: 0, amount: 0, kim: 0 };
    x.count++;
    x.amount += d.amount;
    x.kim += d.kim;
    top.set(u, x);
  }
  return {
    bucket: month ? "month" : "day",
    from,
    to,
    today: totals(credited.filter((d) => vnDay(d.createdAt) === today)),
    thisMonth: totals(credited.filter((d) => vnDay(d.createdAt).slice(0, 7) === today.slice(0, 7))),
    range: totals(inRange),
    pending: totals(all.filter(pending)),
    series: [...series.values()],
    top: [...top.values()].sort((a, b) => b.amount - a.amount).slice(0, 20),
  };
}

function find(all: DonationOut[], id: number): DonationOut {
  const d = all.find((x) => x.id === id);
  if (!d) throw new ApiError(404, `Không có giao dịch ${id}`, undefined, "not_found");
  return d;
}

function note(v?: string): string | null {
  const n = v?.trim();
  if (n && n.length > NOTE_MAX) throw new ApiError(400, `Ghi chú tối đa ${NOTE_MAX} ký tự`, undefined, "invalid");
  return n || null;
}

function set(d: DonationOut, patch: Partial<DonationOut>) {
  Object.assign(d, patch, { updatedAt: Date.now() });
  Object.assign(d, row(d));
}

export function sampleDonateFetch(
  method: string,
  p: string,
  q: URLSearchParams,
  body: unknown,
  ctx: { rules: () => DonateRules; accounts: SampleAccount[] },
): unknown {
  if (!p.startsWith("/donations")) return undefined;
  donations ??= seed(ctx.accounts);
  const all = donations;
  if (p === "/donations" && method === "GET") return list(all, q);
  if (p === "/donations/stats" && method === "GET") return stats(all, q, ctx.accounts);
  if (p === "/donations/milestones" && method === "GET") return milestonePage(q);
  if (p === "/donations/webhook-key" && method === "GET") return webhookKey;
  if (p === "/donations/webhook-key" && method === "PUT") return setWebhookKey(body);
  const m = p.match(/^\/donations\/(\d+)\/(assign|retry|ignore)$/);
  if (!m || method !== "POST") return undefined;
  const d = find(all, Number(m[1]));
  if (m[2] === "assign") {
    const b = body as AssignRequest;
    if (!d.assignable)
      throw new ApiError(409, `Giao dịch đang ở trạng thái ${d.statusName}: không chọn người nhận khác được`, undefined, "conflict");
    const username = b.username.trim().toLowerCase();
    const acc = ctx.accounts.find((a) => a.username === username);
    if (!acc && username !== NO_CHARACTER) throw new ApiError(422, `Không có tài khoản ${username}`, undefined, "invalid");
    if (!acc) throw new ApiError(422, `Tài khoản ${username} chưa tạo nhân vật`, undefined, "invalid");
    const auto = quote(ctx.rules(), d.amount, d.createdAt);
    set(d, {
      status: "credited",
      username,
      characterId: acc.id,
      kim: b.kim ?? auto.kim,
      // Kim nhập tay: không có thưởng tự tính, như server.
      bonusPercent: b.kim == null ? auto.bonusPercent : 0,
      promo: b.kim == null ? auto.promo : null,
      note: note(b.note),
      actor: "quantri",
    });
    return d;
  }
  if (m[2] === "retry") {
    if (!d.retryable) throw new ApiError(409, `Giao dịch đang ở trạng thái ${d.statusName}: không gửi lại được`, undefined, "conflict");
    set(d, { status: "credited", actor: "quantri" });
    return d;
  }
  if (!(d.assignable || d.status === "failed"))
    throw new ApiError(409, `Giao dịch đang ở trạng thái ${d.statusName}: không bỏ qua được`, undefined, "conflict");
  set(d, { status: "ignored", note: note((body as { note?: string } | undefined)?.note), actor: "quantri" });
  return d;
}
