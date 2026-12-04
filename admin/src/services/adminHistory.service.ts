import http from '@/api/http'
import type { BattleLog, ConfigExport, CurveRow, DropBand, DropStats, HistorySources, ItemLog, MobDropsMap, Page, QualityBand } from '@/types'

export interface ItemLogFilter {
  source?: string
  item?: number
}

export const AdminHistoryService = {
  async battles(id: number, page: number, limit = 20): Promise<Page<BattleLog>> {
    const { data } = await http.get<Page<BattleLog>>(`/players/${id}/battles`, {
      params: { limit, offset: (page - 1) * limit },
    })
    return data
  },
  async items(id: number, page: number, f: ItemLogFilter, limit = 20): Promise<Page<ItemLog>> {
    const { data } = await http.get<Page<ItemLog>>(`/players/${id}/items`, {
      params: { limit, offset: (page - 1) * limit, source: f.source || undefined, item: f.item ?? undefined },
    })
    return data
  },
  async sources(): Promise<HistorySources> {
    const { data } = await http.get<HistorySources>('/history/sources')
    return data
  },
  async dropStats(days: number, mobs?: number[]): Promise<DropStats> {
    const { data } = await http.get<DropStats>('/stats/drops', {
      params: { days, mobs: mobs?.length ? mobs.join(',') : undefined },
    })
    return data
  },
  async curve(draft?: { drop_bands?: DropBand[]; mob_drops?: MobDropsMap; drop_quality?: QualityBand[] }): Promise<CurveRow[]> {
    const { data } = await http.post<CurveRow[]>('/config/drops/curve', { draft })
    return data
  },
  async exportToml(): Promise<ConfigExport> {
    const { data } = await http.get<ConfigExport>('/config/export')
    return data
  },
}

/** Tên tiếng Việt của nguồn lịch sử đồ (game_server::history::SOURCES). */
export const SOURCE_LABELS: Record<string, string> = {
  battle: 'Trận đánh',
  pickup: 'Nhặt đồ',
  shop: 'Mua cửa hàng',
  sell: 'Bán cho NPC',
  smith: 'Thợ rèn',
  exchange: 'Đổi Lượng',
  craft: 'Chế tạo',
  open: 'Mở vật phẩm',
  lucky: 'Lật hình may mắn',
  use: 'Dùng vật phẩm',
  repair: 'Sửa đồ',
  discard: 'Vứt đồ',
  mail: 'Nhận thư',
  mail_send: 'Gửi thư',
  market: 'Chợ trời',
  quest: 'Nhiệm vụ',
  daily: 'Hằng ngày',
  welfare: 'Phúc lợi',
  giftcode: 'Mã quà tặng',
  skill: 'Kỹ năng',
  equip: 'Mặc, tháo',
  zone: 'Đổi khu',
  login: 'Vào game',
  admin: 'Quản trị viên',
  other: 'Khác',
}
