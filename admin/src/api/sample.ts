// Dữ liệu mẫu cho `npm run sample`: xem giao diện khi không có game-server. Tên đều là tên giả.

import type {
  AuditRow,
  Boss,
  Events,
  Item,
  ItemDef,
  Listing,
  MapRow,
  MobDef,
  Paged,
  PlayerDetail,
  PlayerRow,
  SimResult,
  Status,
  StuckRow,
} from "@/types";

const now = Date.now();
const H = 3_600_000;

const maps: MapRow[] = [
  { id: 1, name: "Làng Khởi Đầu", width: 1600, height: 800, players: [] },
  { id: 2, name: "Rừng Tre", width: 2400, height: 800, players: [] },
  { id: 3, name: "Bờ Sông", width: 2000, height: 900, players: [] },
  { id: 5, name: "Thung Lũng Gió", width: 2600, height: 900, players: [] },
  { id: 12, name: "Tam Khê", width: 3000, height: 1000, players: [] },
];

const names = ["Thử Một", "Thử Hai", "Kiếm Khách", "Lam Vũ", "Bạch Vân", "Hắc Long", "Mộc Lan", "Tiểu Hổ", "Thanh Y", "Hoàng Sa"];

const rows: PlayerRow[] = names.map((name, i) => ({
  id: 101 + i,
  name,
  level: 5 + i * 9,
  map: maps[i % maps.length].id,
  map_name: maps[i % maps.length].name,
  username: `nguoichoi${String(i + 1).padStart(2, "0")}`,
  online: i % 3 !== 2,
}));

for (const r of rows.filter((r) => r.online)) {
  maps.find((m) => m.id === r.map)!.players.push({
    id: r.id,
    name: r.name,
    level: r.level,
    x: 200 + r.id * 7,
    y: 400,
    battle: r.id % 4 === 0,
  });
}

const status: Status = {
  protocol: 1,
  uptime_secs: 3 * 3600 + 17 * 60,
  online: rows.filter((r) => r.online).length,
  store: "PostgreSQL",
  maps: 13,
  npcs: 41,
  quests: 58,
  items: 312,
  mobs: 96,
  sessions: 1,
  now,
};

function item(slot: number, item_id: number, name: string, extra: Partial<Item> = {}): Item {
  return {
    slot,
    item_id,
    name,
    qty: 1,
    durability: 0,
    max_durability: 0,
    locked: true,
    plus: 0,
    element: 0,
    element_name: "",
    quality: 0,
    quality_name: "Thường",
    roll: 0,
    lines: [],
    ...extra,
  };
}

const detail = (id: number): PlayerDetail => {
  const r = rows.find((x) => x.id === id) ?? rows[0];
  return {
    character: {
      id: r.id,
      name: r.name,
      element: 1,
      element_name: "Hỏa",
      level: r.level,
      exp: 12_340,
      exp_to_next: 40_000,
      hp: 2_150,
      xu: 1_250_000,
      xu_khoa: 48_200,
      luong: 120,
      map: r.map,
      map_name: r.map_name,
      x: 420,
      y: 512,
      points: 3,
      skill_points: 1,
      exp_x2_until: 0,
    },
    online: r.online,
    live: r.online ? { id: r.id, name: r.name, level: r.level, x: 431, y: 512, battle: false } : null,
    stats: {
      potentials: [48, 30, 22, 61],
      potential_names: ["Cường Lực", "Thân Pháp", "Nội Lực", "Thể Lực"],
      alloc: [20, 5, 0, 30],
      attack: 186,
      defense: 74,
      accuracy: 112,
      evasion: 38,
      crit: 6,
      max_hp: 2_480,
    },
    bag: [
      item(0, 2, "Bình nội lực nhỏ", { qty: 37, locked: false }),
      item(1, 41, "Đá Lam cấp 3", { qty: 12 }),
      item(2, 305, "Kiếm Băng", {
        durability: 48,
        max_durability: 60,
        plus: 4,
        quality: 2,
        quality_name: "Quý",
        element: 4,
        element_name: "Thủy",
        roll: 917_331,
        lines: [
          { stat: "Tấn công", base: 64, plus: 22 },
          { stat: "Chính xác", base: 18, plus: 6 },
        ],
      }),
    ],
    equipment: [
      item(0, 301, "Kiếm Đồng", {
        durability: 60,
        max_durability: 60,
        plus: 6,
        quality: 1,
        quality_name: "Hiếm",
        element: 1,
        element_name: "Hỏa",
        lines: [
          { stat: "Tấn công", base: 40, plus: 19 },
          { stat: "Cường lực", base: 6, plus: 3 },
        ],
      }),
      item(3, 331, "Giáp Da", {
        durability: 0,
        max_durability: 50,
        lines: [{ stat: "Phòng thủ", base: 22, plus: 0 }],
      }),
    ],
    skills: [
      { id: 1, name: "Hỏa Kiếm", level: 3 },
      { id: 4, name: "Hồi Xuân", level: 1 },
    ],
    quests: [
      { id: 19, name: "Đến Cửu Phong", step: 2, steps: 4, step_text: "Tiêu diệt 20 Sói Xám", progress: 13, need: 20, done: false },
      { id: 3, name: "Lời chào của trưởng làng", step: 3, steps: 3, step_text: "", progress: 0, need: 0, done: true },
    ],
    daily: { day: "2026-11-30", taken: 2, quest: { quest_id: 501, level: r.level, progress: 4, target: 10 } },
    welfare: {
      month: 202611,
      days_checked: 17,
      month_claimed: [1, 2],
      level_claimed: [10, 20],
      online_day: "2026-11-30",
      online_secs: 5_400,
      online_claimed: [1],
    },
    unread_mail: 2,
    account: {
      username: r.username,
      full_name: "Nguyễn Văn Mẫu",
      birth_date: "2000-01-15",
      phone: "*******456",
      locked_until: r.id === 103 ? now + 20 * H : null,
      lock_reason: r.id === 103 ? "Dùng phần mềm thứ ba" : null,
      locked: r.id === 103,
    },
  };
};

const stuck: StuckRow[] = [
  { quest_id: 19, name: "Đến Cửu Phong", step: 2, step_text: "Tiêu diệt 20 Sói Xám", players: 41 },
  { quest_id: 12, name: "Thư gửi Thanh Tâm", step: 0, step_text: "Gặp Thanh Tâm ở Bờ Sông", players: 17 },
  { quest_id: 25, name: "Bí mật hang đá", step: 4, step_text: "Xong các bước, chờ nhận thưởng", players: 6 },
];

const audit: AuditRow[] = Array.from({ length: 12 }, (_, i) => ({
  id: 120 - i,
  at: now - i * 17 * 60_000,
  actor: i % 2 ? "token" : "session:3fa9c2d1",
  action: ["mail.send", "player.kick", "account.lock", "player.edit", "server.announce", "events.set"][i % 6],
  target: i % 6 === 4 ? null : `character:${101 + (i % 10)}`,
  request: i % 6 === 0 ? { to: [101], title: "Quà bảo trì", xu_khoa: 500, dedup_key: "bao-tri" } : {},
  result: i % 5 === 3 ? { status: 409, error: "Người chơi đang online" } : { ok: true },
  ok: i % 5 !== 3,
}));

const itemDefs: ItemDef[] = [
  { id: 1, name: "Bình máu nhỏ", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 2, name: "Bình nội lực nhỏ", kind: "Dùng được", stack: 999, level: 0, rollable: false },
  { id: 41, name: "Đá Lam cấp 3", kind: "Đá", stack: 999, level: 0, rollable: false },
  { id: 90, name: "Bùa +5", kind: "Bùa", stack: 99, level: 0, rollable: false },
  { id: 301, name: "Kiếm Đồng", kind: "Trang bị", stack: 1, level: 10, rollable: true },
  { id: 305, name: "Kiếm Băng", kind: "Trang bị", stack: 1, level: 30, rollable: true },
  { id: 331, name: "Giáp Da", kind: "Trang bị", stack: 1, level: 5, rollable: true },
];

const mobs: MobDef[] = [
  { id: 1, name: "Thỏ Rừng", level: 1, element: 0, hp: 60, boss: false },
  { id: 7, name: "Sói Xám", level: 18, element: 2, hp: 820, boss: false },
  { id: 14, name: "Hổ Vằn", level: 42, element: 1, hp: 3_900, boss: false },
  { id: 800, name: "Bạch Hổ", level: 60, element: 4, hp: 1_000_000, boss: true },
];

const listings: Listing[] = itemDefs.slice(0, 6).map((d, i) => ({
  id: 900 + i,
  item: item(0, d.id, d.name, { qty: d.stack > 1 ? 10 * (i + 1) : 1, locked: false, plus: d.rollable ? i : 0 }),
  price: 25_000 * (i + 1),
  seller_id: rows[i].id,
  seller: rows[i].name,
  listed_at: now - (i + 1) * 3 * H,
  expires_at: now + (21 - i * 4) * H,
  expired: i === 5,
}));

const bosses: Boss[] = [
  {
    spawn: 6,
    name: "Bạch Hổ",
    map: 24,
    map_name: "Hang Bạch Hổ",
    phase: "open",
    session: 12,
    hp: 612_400,
    max_hp: 1_000_000,
    fighting: 9,
    players: 23,
    started: now - 18 * 60_000,
    ends_at: now + 42 * 60_000,
    next_open: now - 18 * 60_000,
    daily: "21:00",
    open_mins: 60,
  },
  {
    spawn: 7,
    name: "Hỏa Kỳ Lân",
    map: 18,
    map_name: "Núi Lửa",
    phase: "killed",
    session: 4,
    hp: 0,
    max_hp: 600_000,
    fighting: 0,
    players: 0,
    started: now - 26 * H,
    ends_at: null,
    next_open: now + 3 * H,
    daily: "12:00",
    open_mins: 30,
  },
];

let events: Events = { xu_khoa_percent: 100, xu_khoa_default: 100, xu_khoa_min: 1, xu_khoa_max: 1000 };

function page<T>(all: T[], p: number, size: number): Paged<T> {
  return { rows: all.slice((p - 1) * size, p * size), total: all.length, page: p, page_size: size };
}

const wait = (ms: number) => new Promise((r) => setTimeout(r, ms));

export async function sampleFetch(method: string, path: string, body?: unknown): Promise<unknown> {
  await wait(120);
  const url = new URL(path, "http://x");
  const p = url.pathname;
  const q = url.searchParams;
  const n = Number(q.get("page") ?? 1) || 1;
  if (method === "POST" && p === "/login") return { ok: true, expires_at: now + 8 * H };
  if (p === "/logout") return { ok: true };
  if (p === "/session") return { ok: true, actor: "session:3fa9c2d1", expires_at: now + 8 * H };
  if (p === "/status") return { ...status, now: Date.now() };
  if (p === "/maps") return maps;
  if (p === "/players") {
    const s = (q.get("q") ?? "").toLowerCase();
    return page(
      rows.filter((r) => r.name.toLowerCase().startsWith(s) || r.username.startsWith(s)),
      n,
      50,
    );
  }
  let m = p.match(/^\/players\/(\d+)$/);
  if (m) return detail(Number(m[1]));
  m = p.match(/^\/players\/(\d+)\/(kick|edit)$/);
  if (m && m[2] === "kick") return { kicked: true };
  if (m && m[2] === "edit") return { before: { level: 50 }, after: body, kicked: false };
  if (/^\/accounts\/[^/]+\/lock$/.test(p)) return { account: detail(103).account, kicked: true };
  if (/^\/accounts\/[^/]+\/unlock$/.test(p)) return { unlocked: true };
  if (p === "/quests/stuck") return stuck;
  if (p === "/audit") {
    const before = Number(q.get("before") ?? 0);
    return audit.filter((a) => !before || a.id < before).slice(0, Number(q.get("limit") ?? 50));
  }
  if (p === "/items") {
    const s = (q.get("q") ?? "").toLowerCase();
    return itemDefs.filter((i) => !s || i.name.toLowerCase().includes(s) || String(i.id) === s);
  }
  if (p === "/mobs") return mobs;
  if (p === "/mail") {
    const b = body as { to: number[] | "all"; dedup_key: string };
    const recipients = b.to === "all" ? 1_284 : b.to.length;
    return { recipients, sent: recipients, duplicate: 0, online: Math.min(recipients, 7), dedup_key: b.dedup_key };
  }
  if (p === "/announce") return { recipients: status.online, max_chars: 120 };
  if (p === "/market" && method === "GET") return page(listings, n, 50);
  if (p.startsWith("/market/")) return { listing: listings[0], mailed: true };
  if (p === "/bosses") return bosses;
  if (/^\/bosses\/\d+\/start$/.test(p)) return { spawn: 7, queued: true };
  if (p === "/events" && method === "GET") return events;
  if (p === "/events") {
    events = { ...events, ...(body as Partial<Events>) };
    return { before: 100, after: events };
  }
  if (p === "/world/validate")
    return { path: "data/world.toml", ok: false, problems: ["quest 19: bước 2 cần quái có trên bản đồ", "drop_band 40–60: thiếu vật phẩm 912"] };
  if (p === "/sim/battle") {
    const r: SimResult = {
      mob: "Sói Xám",
      mob_level: 18,
      player_level: 20,
      player_hp: 1_840,
      player_attack: 142,
      policy: "greedy_skill",
      seed: 1,
      runs: 1000,
      wins: 873,
      losses: 127,
      timeouts: 2,
      win_rate: 0.873,
      avg_player_turns: 14.2,
      avg_player_damage: 61.4,
      avg_mob_damage: 48.9,
      crit_rate: 0.071,
      miss_rate: 0.104,
      mob_miss_rate: 0.12,
      avg_hp_left_percent: 38.5,
      casts_per_battle: 1.9,
      elapsed_ms: 412,
    };
    return r;
  }
  throw new Error(`Mẫu chưa có ${method} ${p}`);
}
