// Sự kiện Noel của bản mẫu (`npm run sample`): chép từ `[snow_event]` của game-server/data/world.toml, đợt đặt giờ quanh
// hôm nay để thấy trang lúc đang chạy.
import type { SnowRules, SnowStats } from "@/types";

const RULES: Omit<SnowRules, "event_start" | "event_end"> = {
  name: "Sự kiện Noel",
  enabled: true,
  cleanup_days: 3,
  box_seq: 10,
  build_seq: 4,
  snow_item: 822,
  npc: { id: 900, name: "Cây Thông Noel", map: 1, x: 496, y: 640, text: "Giáng Sinh an lành! Đem nguyên liệu Noel tới đây chế hộp quà, rồi cùng đắp Người Tuyết nhé.", shop: [] },
  mob_gap: 3,
  labels: { craft: "Chế tạo hộp quà", boxes: "Quà mốc sử dụng hộp", build: "Đắp Người Tuyết", guide: "Hướng dẫn", guide_text: "Đánh quái để nhặt Khăn Choàng, Nón Giáng Sinh và Người Tuyết Đỏ; quái Luyện Ngục rơi Người Tuyết Xanh. Hoa Tuyết nhận mỗi ngày ở đây, khi trả nhiệm vụ hàng ngày, hoặc mua thêm.\nĐủ nguyên liệu thì chế hộp quà ở đây rồi mở trong Hành trang. Mỗi loại hộp có quà mốc riêng: dùng đủ số hộp loại nào thì nhận quà mốc của loại đó.\nMở hộp có thể ra Khối Tuyết: đem về đây đắp Người Tuyết để nhận thêm quà.\nHết sự kiện còn mấy ngày để dùng nốt đồ; quà mốc chưa nhận sẽ gửi vào Hòm thư." },
  map_drops: { percent: 20, per_day: 100, items: [{ item: 819, weight: 40 }, { item: 818, weight: 40 }, { item: 817, weight: 20 }] },
  ln_drops: { percent: 15, per_day: 20, items: [{ item: 820, weight: 1 }] },
  token: { item: 821, free: 5, per_quest: 1, quests_per_day: 3, price: 1, currency: 2, buy_per_day: 12 },
  recipes: [
    { item: 823, fee: 10000, currency: 1, snow_percent: 5, limit: 1000, materials: [{ item: 819, qty: 1 }, { item: 818, qty: 1 }, { item: 817, qty: 1 }],
      gifts: [
        { weight: 3500, item: 41, min: 8000, max: 15000 },
        { weight: 2000, item: 415, min: 1, max: 2 },
        { weight: 1300, item: 416, min: 1, max: 1 },
        { weight: 900, item: 0, min: 3, max: 3 },
        { weight: 800, item: 1, min: 3, max: 3 },
        { weight: 600, item: 39, min: 1, max: 1 },
        { weight: 300, item: 417, min: 1, max: 1 },
        { weight: 250, item: 9, min: 1, max: 1 },
        { weight: 250, item: 10, min: 1, max: 1 },
        { weight: 80, item: 744, min: 1, max: 1 },
        { weight: 20, item: 802, min: 1, max: 1 },
      ],
    },
    { item: 824, fee: 0, currency: 1, snow_percent: 20, limit: 1000, materials: [{ item: 819, qty: 1 }, { item: 818, qty: 1 }, { item: 820, qty: 1 }, { item: 821, qty: 1 }],
      gifts: [
        { weight: 2500, item: 41, min: 15000, max: 25000 },
        { weight: 2340, item: 416, min: 1, max: 2 },
        { weight: 1400, item: 417, min: 1, max: 1 },
        { weight: 1000, item: 39, min: 1, max: 1 },
        { weight: 600, item: 9, min: 1, max: 2 },
        { weight: 600, item: 10, min: 1, max: 2 },
        { weight: 500, item: 717, min: 1, max: 1 },
        { weight: 400, item: 35, min: 1, max: 1 },
        { weight: 350, item: 418, min: 1, max: 1 },
        { weight: 50, item: 18, min: 1, max: 1 },
        { weight: 50, item: 19, min: 1, max: 1 },
        { weight: 50, item: 20, min: 1, max: 1 },
        { weight: 100, item: 744, min: 1, max: 1 },
        { weight: 40, item: 802, min: 1, max: 1 },
        { weight: 20, item: 745, min: 1, max: 1 },
      ],
    },
  ],
  box_milestones: [823, 824].flatMap((item, b) =>
    [
      { need: 50, items: [{ item: 41, qty: 100000, locked: true }, { item: 416, qty: 5, locked: true }] },
      { need: 100, items: [{ item: 744, qty: 1, locked: true }, { item: 39, qty: 5, locked: true }] },
      { need: 200, items: [{ item: 802, qty: 1, locked: true }, { item: 417, qty: 5, locked: true }] },
      { need: 300, items: [{ item: 745, qty: 1, locked: true }, { item: 418, qty: 3, locked: true }] },
      { need: 500, items: [{ item: 803, qty: 1, locked: true }, { item: 419, qty: 2, locked: true }] },
    ].map((m, i) => ({ id: b * 5 + i + 1, item, ...m })),
  ),
  build_milestones: [
    { id: 1, need: 5, items: [{ item: 41, qty: 50000, locked: true }, { item: 39, qty: 3, locked: true }] },
    { id: 2, need: 15, items: [{ item: 417, qty: 3, locked: true }, { item: 717, qty: 3, locked: true }] },
    { id: 3, need: 30, items: [{ item: 746, qty: 1, locked: true }] },
    { id: 4, need: 50, items: [{ item: 747, qty: 1, locked: true }] },
  ],
  event_id: 0,
  closed: [],
};

export const snowSample = (today: number): SnowRules => ({
  ...RULES,
  event_start: today - 2 * 86_400_000,
  event_end: today + 12 * 86_400_000,
});

export const snowStatsSample = (today: number): SnowStats => ({
  eventId: today - 2 * 86_400_000,
  players: 38,
  boxes: 2_140,
  built: 171,
  boxMilestones: RULES.box_milestones.map((m, i) => ({ id: m.id, need: m.need, item: m.item ?? 0, reached: [12, 5, 1, 0, 0, 19, 8, 2, 0, 0][i] ?? 0, claimed: [10, 4, 1, 0, 0, 15, 6, 2, 0, 0][i] ?? 0 })),
  buildMilestones: RULES.build_milestones.map((m, i) => ({ id: m.id, need: m.need, item: 0, reached: [14, 3, 0, 0][i] ?? 0, claimed: [12, 3, 0, 0][i] ?? 0 })),
  top: [
    { characterId: 1001, name: "KiemKhach", boxes: 236, built: 21 },
    { characterId: 1002, name: "HoaMai", boxes: 204, built: 16 },
    { characterId: 1003, name: "LongVan", boxes: 158, built: 9 },
  ],
});
