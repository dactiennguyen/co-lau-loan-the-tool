import type { StatKey } from '@/types'

/** Giới hạn của API (game-server: core mail, admin/actions.rs). */
export const LIMITS = {
  titleMax: 100,
  bodyMax: 1000,
  itemsMax: 20,
  reasonMax: 200,
  announceMax: 120,
  simRunsMax: 10000,
  moneyMax: 1_000_000_000,
} as const

/** Thứ tự `EquipSlot::index` của game-server. */
export const EQUIP_SLOTS = ['Vũ khí', 'Áo', 'Nón', 'Giày', 'Nhẫn', 'Dây chuyền', 'Thú cưng', 'Cánh', 'Cải trang']

/** Hệ theo world.toml `[[element]]`; 0 là không hệ. Màu: `GAME.element` của theme (thẻ: `ElementTag`). */
export const ELEMENTS: Record<number, { label: string }> = {
  1: { label: 'Hỏa' },
  2: { label: 'Lôi' },
  4: { label: 'Thủy' },
}

/** Màu preset antd cho thẻ phẩm chất, cùng tông với `GAME.quality` (thẻ tô màu đầy đủ: `QualityTag`). */
export const QUALITY_COLORS = ['default', 'blue', 'purple', 'orange']

/** Số lần Khai Linh tối đa của thú cưng (game-server `smith::SPIRIT_LEVEL_MAX`). */
export const SPIRIT_LEVEL_MAX = 8

/** Số dòng mỗi trang của bảng có phân trang (`limit`; server cho tối đa 100). */
export const PAGE_SIZE = 50

export const QUALITY_NAMES = ['Thường', 'Hiếm', 'Quý', 'Sử Thi']

/** Mã vật phẩm của tiền (game-server `wallet`): rơi trên đất, nằm trong lịch sử đồ như một món, nhưng không có trong bảng vật phẩm. */
export const MONEY_ITEMS: Record<number, string> = { 40: 'Xu', 41: 'Xu khóa', 42: 'Kim' }

/** Tên một món theo mã: tiền (40–42) theo `MONEY_ITEMS`, rồi tên server gửi, cuối cùng "Vật phẩm #id". */
export function itemName(id: number, name?: string | null): string {
  return MONEY_ITEMS[id] ?? name ?? `Vật phẩm #${id}`
}

/** Tên chỉ số theo tên trường của server (`gear::Stat`). */
export const STAT_LABELS: Record<StatKey, string> = {
  power: 'Cường lực',
  agility: 'Thân pháp',
  inner: 'Nội lực',
  vitality: 'Thể lực',
  attack: 'Tấn công',
  defense: 'Phòng thủ',
  hp: 'Sinh lực',
  accuracy: 'Chính xác',
  evasion: 'Né tránh',
  crit: '% Chí mạng',
  absorb: '% Hấp thu',
  pierce: '% Xuyên giáp',
  block: '% Cản đòn',
  attack_pct: '% Tấn công',
  hp_pct: '% Sinh lực',
  exp_pct: '% Kinh nghiệm',
  defense_pct: '% Phòng thủ',
  normal_vs_mob: '% Đánh thường lên quái',
  skill_vs_mob: '% Kỹ năng lên quái',
  revive: '% Hồi sinh',
}
