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
export const EQUIP_SLOTS = ['Vũ khí', 'Áo', 'Nón', 'Giày', 'Nhẫn', 'Dây chuyền', 'Thú cưng', 'Cánh']

export const ELEMENTS: Record<number, { label: string; color: string }> = {
  1: { label: 'Hỏa', color: 'volcano' },
  2: { label: 'Lôi', color: 'purple' },
  4: { label: 'Thủy', color: 'blue' },
}

export const QUALITY_COLORS = ['default', 'cyan', 'purple', 'orange']

/** Số dòng mỗi trang của bảng có phân trang (`limit`; server cho tối đa 100). */
export const PAGE_SIZE = 50

export const QUALITY_NAMES = ['Thường', 'Hiếm', 'Quý', 'Sử Thi']

/** Mã vật phẩm của tiền (game-server `wallet`): rơi trên đất như một món. */
export const MONEY_ITEMS: Record<number, string> = { 40: 'Xu', 41: 'Xu khóa' }
