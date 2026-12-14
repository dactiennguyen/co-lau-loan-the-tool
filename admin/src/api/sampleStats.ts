// Dữ liệu mẫu cho Dòng tiền, Thu nhập người chơi, Giá Chợ trời và Thông báo hẹn giờ (chế độ xem mẫu, không gọi server).
import type {
  AnnouncementInput,
  CurrencyKey,
  EconomyStats,
  MarketSale,
  MarketStats,
  PlayerEarnings,
  ScheduledAnnouncement,
  ScheduledAnnouncements,
} from "@/types/stats";

const H = 3_600_000;
const DAY = 24 * H;
const VN = 7 * H;
const vnDay = (at: number) => new Date(at + VN).toISOString().slice(0, 10);
const noise = (i: number) => Math.abs(Math.sin(i * 12.9898) * 43758.5453) % 1;

const CURRENCY: Record<CurrencyKey, { item: number; name: string; scale: number }> = {
  xu: { item: 40, name: "Xu", scale: 400_000 },
  xuKhoa: { item: 41, name: "Xu khóa", scale: 250_000 },
  luong: { item: 42, name: "Ken", scale: 3_000 },
};
const FLOW_SOURCES: Record<CurrencyKey, [string, number][]> = {
  xu: [["battle", 1], ["sell", 0.4], ["market", -0.3], ["smith", -0.6], ["shop", -0.35], ["quest", 0.2], ["admin", 0.05]],
  xuKhoa: [["battle", 0.8], ["welfare", 0.3], ["smith", -0.7], ["daily", 0.25], ["mail", 0.1]],
  luong: [["admin", 0.6], ["giftcode", 0.3], ["shop", -0.5], ["smith", -0.2]],
};
const PEOPLE = ["Thử Một", "Thử Hai", "Kiếm Khách", "Lam Vũ", "Bạch Vân", "Hắc Long", "Mộc Lan", "Tiểu Hổ", "Thanh Y", "Hoàng Sa"];

function economy(q: URLSearchParams): EconomyStats {
  const days = Number(q.get("days")) || 14;
  const currency = (q.get("currency") ?? "xu") as CurrencyKey;
  const c = CURRENCY[currency] ?? CURRENCY.xu;
  const t = Date.now();
  const sources = FLOW_SOURCES[currency] ?? FLOW_SOURCES.xu;
  const dailyBySource: EconomyStats["dailyBySource"] = [];
  const daily: EconomyStats["daily"] = [];
  for (let i = days - 1; i >= 0; i--) {
    const day = vnDay(t - i * DAY);
    let created = 0;
    let destroyed = 0;
    sources.forEach(([source, w], k) => {
      const v = Math.round(c.scale * Math.abs(w) * (0.6 + 0.8 * noise(i * 7 + k)));
      const row = { day, source, created: w > 0 ? v : 0, destroyed: w < 0 ? v : 0 };
      created += row.created;
      destroyed += row.destroyed;
      dailyBySource.push(row);
    });
    const battle = dailyBySource.find((r) => r.day === day && r.source === "battle");
    daily.push({ day, created, destroyed, net: created - destroyed, battleXu: currency === "xu" ? (battle?.created ?? 0) : null });
  }
  const bySource = sources
    .map(([source]) => {
      const rows = dailyBySource.filter((r) => r.source === source);
      const created = rows.reduce((s, r) => s + r.created, 0);
      const destroyed = rows.reduce((s, r) => s + r.destroyed, 0);
      return { source, created, destroyed, net: created - destroyed };
    })
    .sort((a, b) => b.created + b.destroyed - (a.created + a.destroyed));
  const totals = daily.reduce((s, d) => ({ created: s.created + d.created, destroyed: s.destroyed + d.destroyed, net: 0 }), { created: 0, destroyed: 0, net: 0 });
  totals.net = totals.created - totals.destroyed;
  const holders = PEOPLE.map((name, i) => {
    const created = Math.round(c.scale * days * 0.08 * noise(i + 1));
    const destroyed = Math.round(c.scale * days * 0.08 * noise(i + 31));
    return { characterId: 101 + i, name, created, destroyed, net: created - destroyed };
  });
  return {
    days,
    since: t - days * DAY,
    currency,
    item: c.item,
    name: c.name,
    totals,
    daily,
    bySource,
    dailyBySource,
    gainers: holders.filter((h) => h.net > 0).sort((a, b) => b.net - a.net),
    losers: holders.filter((h) => h.net < 0).sort((a, b) => a.net - b.net),
    keepDays: 90,
  };
}

const GOODS: [number, string, number][] = [
  [101, "Đá Cường Hóa 1", 1_200],
  [102, "Đá Cường Hóa 2", 4_500],
  [301, "Kiếm Gỗ", 30_000],
  [507, "Bình Máu Lớn", 800],
  // Quà của Trứng Gà (Mở hộp): không có giá cửa hàng, nên Mở hộp lấy giá Chợ trời.
  [10002, "Búa Sửa Chữa", 2_000],
  [413, "Đá cấp 3", 900],
];

function market(q: URLSearchParams): MarketStats {
  const days = Number(q.get("days")) || 30;
  const item = Number(q.get("item")) || null;
  const low = Number(q.get("low")) || 20;
  const high = Number(q.get("high")) || 500;
  const minSales = Number(q.get("minSales")) || 3;
  const pairMin = Number(q.get("pairMin")) || 3;
  // Giá Ken mẫu: khoảng 1/500 giá Xu (ít nhất 1).
  const currency = q.get("currency") === "luong" ? "luong" : "xu";
  const scale = currency === "luong" ? 1 / 500 : 1;
  const t = Date.now();
  const sales: MarketSale[] = [];
  for (let i = 0; i < 80; i++) {
    const [id, name, base] = GOODS[i % GOODS.length];
    const at = t - Math.floor(noise(i + 5) * days * DAY);
    const qty = id >= 500 ? 1 + Math.floor(noise(i) * 20) : 1;
    // Hai món lệch giá rất xa và một cặp Thử Một → Hắc Long mua bán lặp lại để bảng nghi vấn có dòng.
    const odd = i === 7 ? 0.02 : i === 13 ? 12 : 1;
    const unit = Math.max(1, Math.round(base * (0.8 + 0.4 * noise(i + 9)) * odd * scale));
    const pair = i % 9 === 0;
    const seller = pair ? 0 : i % PEOPLE.length;
    const buyer = pair ? 5 : (i + 3) % PEOPLE.length;
    sales.push({
      id: 5000 + i,
      at,
      listedAt: at - H,
      item: id,
      name,
      qty,
      price: unit * qty,
      unit,
      plus: 0,
      quality: 0,
      element: 0,
      sellerId: 101 + seller,
      seller: PEOPLE[seller],
      buyerId: 101 + buyer,
      buyer: PEOPLE[buyer],
    });
  }
  sales.sort((a, b) => b.at - a.at);
  const median = (xs: number[]) => {
    const s = [...xs].sort((a, b) => a - b);
    return s.length ? s[Math.floor(s.length / 2)] : null;
  };
  const items = GOODS.map(([id, name]) => {
    const rows = sales.filter((s) => s.item === id);
    const units = rows.map((s) => s.unit);
    return {
      item: id,
      name,
      sales: rows.length,
      qty: rows.reduce((s, r) => s + r.qty, 0),
      listings: rows.length + 4,
      volume: rows.reduce((s, r) => s + r.price, 0),
      median: median(units),
      avg: units.length ? Math.round(units.reduce((a, b) => a + b, 0) / units.length) : null,
      min: units.length ? Math.min(...units) : null,
      max: units.length ? Math.max(...units) : null,
    };
  });
  const medians = new Map(items.map((i) => [i.item, i]));
  const suspicious = sales
    .map((s) => {
      const m = medians.get(s.item);
      return { ...s, median: m?.median ?? 0, ratio: m?.median ? s.unit / m.median : 1, groupSales: m?.sales ?? 0 };
    })
    .filter((s) => s.groupSales >= minSales && (s.ratio * 100 < low || s.ratio * 100 > high));
  const pairs = new Map<string, MarketStats["pairs"][number]>();
  for (const s of sales) {
    if (s.buyerId == null) continue;
    const k = `${s.sellerId}:${s.buyerId}`;
    const p = pairs.get(k) ?? { sellerId: s.sellerId, seller: s.seller, buyerId: s.buyerId, buyer: s.buyer, trades: 0, total: 0, items: [], lastAt: 0 };
    p.trades += 1;
    p.total += s.price;
    if (!p.items.includes(s.name)) p.items.push(s.name);
    p.lastAt = Math.max(p.lastAt, s.at);
    pairs.set(k, p);
  }
  let detail: MarketStats["detail"] = null;
  if (item) {
    const def = GOODS.find(([id]) => id === item);
    if (!def) throw new Error(`Không có món ${item}`);
    const rows = sales.filter((s) => s.item === item);
    const daily = [];
    for (let i = days - 1; i >= 0; i--) {
      const day = vnDay(t - i * DAY);
      const d = rows.filter((s) => vnDay(s.at) === day);
      const units = d.map((s) => s.unit);
      daily.push({
        day,
        sold: d.length,
        qty: d.reduce((s, r) => s + r.qty, 0),
        listings: d.length + (i % 3),
        avg: units.length ? Math.round(units.reduce((a, b) => a + b, 0) / units.length) : null,
        min: units.length ? Math.min(...units) : null,
        max: units.length ? Math.max(...units) : null,
      });
    }
    detail = { item, name: def[1], median: medians.get(item)?.median ?? null, daily, recent: rows.slice(0, 50) };
  }
  return {
    days,
    currency,
    since: t - days * DAY,
    low,
    high,
    minSales,
    pairMin,
    sales: sales.length,
    truncated: false,
    items: items.sort((a, b) => b.volume - a.volume),
    detail,
    suspicious,
    pairs: [...pairs.values()].filter((p) => p.trades >= pairMin).sort((a, b) => b.trades - a.trades),
  };
}

const t0 = Date.now();
let nextId = 4;
const announcements: ScheduledAnnouncement[] = [
  {
    id: 1,
    text: "Bạch Hổ xuất hiện lúc 21:00 tại hang M24, các hiệp sĩ chuẩn bị!",
    startMs: t0 - 10 * DAY,
    endMs: null,
    repeat: "daily",
    everyMins: null,
    dailyAt: "20:55",
    mailTitle: null,
    enabled: true,
    status: "waiting",
    nextAt: t0 + 5 * H,
    lastSlot: t0 - 19 * H,
    sentAt: t0 - 19 * H,
    sentCount: 9,
    mailedAt: null,
    createdBy: "quantri",
    createdAt: t0 - 10 * DAY,
    updatedBy: "quantri",
    updatedAt: t0 - 10 * DAY,
  },
  {
    id: 2,
    text: "Bảo trì server lúc 23:00 tối nay khoảng 30 phút.",
    startMs: t0 + 3 * H,
    endMs: null,
    repeat: "once",
    everyMins: null,
    dailyAt: null,
    mailTitle: "Lịch bảo trì",
    enabled: true,
    status: "waiting",
    nextAt: t0 + 3 * H,
    lastSlot: null,
    sentAt: null,
    sentCount: 0,
    mailedAt: null,
    createdBy: "quantri",
    createdAt: t0 - H,
    updatedBy: "quantri",
    updatedAt: t0 - H,
  },
  {
    id: 3,
    text: "Nhớ điểm danh nhận quà Phúc lợi mỗi ngày nhé!",
    startMs: t0 - 2 * DAY,
    endMs: t0 + 5 * DAY,
    repeat: "every",
    everyMins: 120,
    dailyAt: null,
    mailTitle: null,
    enabled: false,
    status: "off",
    nextAt: null,
    lastSlot: t0 - DAY,
    sentAt: t0 - DAY,
    sentCount: 12,
    mailedAt: null,
    createdBy: "quantri",
    createdAt: t0 - 2 * DAY,
    updatedBy: "quantri",
    updatedAt: t0 - DAY,
  },
];

function upsert(body: AnnouncementInput, old?: ScheduledAnnouncement): ScheduledAnnouncement {
  const text = body.text.trim();
  if (!text) throw new Error("Nội dung thông báo trống");
  const now = Date.now();
  const base: ScheduledAnnouncement = old ?? {
    id: nextId++,
    text,
    startMs: body.startMs,
    endMs: null,
    repeat: body.repeat,
    everyMins: null,
    dailyAt: null,
    mailTitle: null,
    enabled: true,
    status: "waiting",
    nextAt: null,
    lastSlot: null,
    sentAt: null,
    sentCount: 0,
    mailedAt: null,
    createdBy: "quantri",
    createdAt: now,
    updatedBy: "quantri",
    updatedAt: now,
  };
  const a: ScheduledAnnouncement = {
    ...base,
    text,
    startMs: body.startMs,
    endMs: body.endMs ?? null,
    repeat: body.repeat,
    everyMins: body.everyMins ?? null,
    dailyAt: body.dailyAt ?? null,
    mailTitle: body.mailTitle ?? null,
    enabled: body.enabled,
    updatedBy: "quantri",
    updatedAt: now,
  };
  a.status = a.enabled ? "waiting" : "off";
  a.nextAt = a.enabled ? Math.max(a.startMs, now) : null;
  return a;
}

/** Nguồn mẫu của thu nhập: [nguồn, Xu, Xu khóa, Ken, món nhận, món mất] mỗi giờ (âm là mất). */
const EARN_SOURCES: [string, number, number, number, number, number][] = [
  ["battle", 4_000, 1_500, 0, 3, 0],
  ["pickup", 0, 600, 0, 2, 0],
  ["shop", -2_500, 0, -2, 1, 0],
  ["smith", -3_000, -800, 0, 1, 2],
  ["quest", 1_200, 0, 0, 0, 0],
  ["market", 900, 0, 0, 0, 1],
];
const EARN_ITEMS = ["Bình máu nhỏ", "Đá cường hoá cấp 1", "Da thú", "Bình năng lượng", "Lông vũ", "Kiếm sắt"];

function flow(v: number) {
  return { created: Math.max(v, 0), destroyed: Math.max(-v, 0), net: v };
}

/** Thu nhập mẫu của một người chơi: số mỗi giờ theo nguồn (đêm ít), gộp theo giờ (≤ 2 ngày) hay ngày như server. */
function earnings(id: number, q: URLSearchParams): PlayerEarnings {
  const t = Date.now();
  const today = Math.floor((t + VN) / DAY) * DAY - VN;
  const from = Number(q.get("from")) || today;
  const to = Number(q.get("to")) || from + DAY;
  if (from >= to) throw new Error("from phải trước to");
  const bucketMs = to - from <= 2 * DAY ? H : DAY;
  const zero = () => ({ xu: flow(0), xuKhoa: flow(0), luong: flow(0), itemsIn: 0, itemsOut: 0, battles: 0, won: 0, expGained: 0, expLost: 0 });
  type Sum = ReturnType<typeof zero>;
  const add = (s: Sum, k: "xu" | "xuKhoa" | "luong", v: number) => {
    const c = s[k].created + Math.max(v, 0);
    const d = s[k].destroyed + Math.max(-v, 0);
    s[k] = { created: c, destroyed: d, net: c - d };
  };
  const totals = zero();
  const rows: PlayerEarnings["rows"] = [];
  const bySource = new Map<string, Sum>();
  const received = new Map<number, number>();
  for (let b = Math.floor((from + VN) / bucketMs); b <= Math.floor((to - 1 + VN) / bucketMs); b++) {
    const start = b * bucketMs - VN;
    const row = zero();
    for (let h = Math.max(start, from - (from % H)); h < Math.min(start + bucketMs, to, t); h += H) {
      const hour = new Date(h + VN).getUTCHours();
      const awake = hour >= 8 && hour <= 23 ? 1 : 0.1;
      EARN_SOURCES.forEach(([source, xu, xk, ken, inn, out], k) => {
        const n = noise((h / H) * 7 + k + id);
        if (n > awake) return;
        const f = 0.5 + n;
        const src = bySource.get(source) ?? zero();
        bySource.set(source, src);
        for (const s of [row, src, totals]) {
          add(s, "xu", Math.round(xu * f));
          add(s, "xuKhoa", Math.round(xk * f));
          add(s, "luong", Math.round(ken * f));
          s.itemsIn += Math.round(inn * f);
          s.itemsOut += Math.round(out * f);
        }
        if (inn) received.set(k, (received.get(k) ?? 0) + Math.round(inn * f));
      });
      if (noise(h / H + id) < awake) {
        const battles = Math.round(6 + 10 * noise(h / H + 3));
        const won = battles - Math.round(battles * 0.15);
        for (const s of [row, totals]) {
          s.battles += battles;
          s.won += won;
          s.expGained += won * 850;
          s.expLost += (battles - won) * 120;
        }
      }
    }
    const day = new Date(start + VN).toISOString().slice(0, 10);
    const label = bucketMs === H ? `${day} ${String(new Date(start + VN).getUTCHours()).padStart(2, "0")}:00` : day;
    rows.push({ start: Math.max(start, 0), label, ...row });
  }
  const vol = (s: Sum) => s.xu.created + s.xu.destroyed + s.xuKhoa.created + s.xuKhoa.destroyed;
  return {
    characterId: id,
    from,
    to,
    bucket: bucketMs === H ? "hour" : "day",
    bucketMs,
    totals,
    rows,
    bySource: [...bySource.entries()]
      .sort((a, b) => vol(b[1]) - vol(a[1]))
      .map(([source, s]) => ({ source, xu: s.xu, xuKhoa: s.xuKhoa, luong: s.luong, itemsIn: s.itemsIn, itemsOut: s.itemsOut })),
    topItems: [...received.entries()]
      .sort((a, b) => b[1] - a[1])
      .map(([k, qty]) => ({ item: 100 + k, name: EARN_ITEMS[k], qty })),
    keepDays: 90,
  };
}

/** Trả `undefined` khi đường dẫn không thuộc ba trang này để sampleFetch xử lý tiếp. */
export function sampleStatsFetch(method: string, p: string, q: URLSearchParams, body?: unknown): unknown {
  if (p === "/stats/economy") return economy(q);
  const earn = p.match(/^\/players\/(\d+)\/earnings$/);
  if (earn) return earnings(Number(earn[1]), q);
  if (p === "/stats/market") return market(q);
  if (p === "/scheduled-announcements" && method === "GET") {
    const list: ScheduledAnnouncements = { items: announcements, now: Date.now(), max: 100, textMax: 500, everyMin: 5, everyMax: 10080, lateMins: 10 };
    return list;
  }
  if (p === "/scheduled-announcements" && method === "POST") {
    const a = upsert(body as AnnouncementInput);
    announcements.push(a);
    return a;
  }
  const m = p.match(/^\/scheduled-announcements\/(\d+)(?:\/(enable|disable|send))?$/);
  if (!m) return undefined;
  const i = announcements.findIndex((a) => a.id === Number(m[1]));
  if (i < 0) throw new Error(`Không có thông báo #${m[1]}`);
  const a = announcements[i];
  if (method === "DELETE") {
    announcements.splice(i, 1);
    return { deleted: true };
  }
  if (method === "PUT") return (announcements[i] = upsert(body as AnnouncementInput, a));
  if (m[2] === "enable" || m[2] === "disable") {
    a.enabled = m[2] === "enable";
    a.status = a.enabled ? "waiting" : "off";
    a.nextAt = a.enabled ? Math.max(a.startMs, Date.now()) : null;
    return a;
  }
  if (m[2] === "send") {
    const mailing = a.mailTitle != null && a.mailedAt == null;
    a.sentAt = Date.now();
    a.sentCount += 1;
    if (mailing) a.mailedAt = a.sentAt;
    return { recipients: 4, mailing, announcement: a };
  }
  return undefined;
}
