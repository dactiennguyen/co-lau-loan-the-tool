import http from '@/api/http'
import type { GoldBarExchange, GoldBarHistoryFilter, Page } from '@/types'

/** Số lần đổi mỗi trang của tab Lịch sử đổi (server: mặc định 20, tối đa 200). */
export const GOLD_BAR_HISTORY_PAGE = 50

export const AdminGoldBarService = {
  /** Các lần đổi Thanh vàng, mới nhất trước. Luật (khoá `gold_bar`) đọc, sửa qua `AdminConfigService`. */
  async history(f: GoldBarHistoryFilter, page = 1): Promise<Page<GoldBarExchange>> {
    const params = Object.fromEntries(Object.entries(f).filter(([, v]) => v !== undefined && v !== null && v !== ''))
    const { data } = await http.get<Page<GoldBarExchange>>('/gold-bar/history', {
      params: { ...params, limit: GOLD_BAR_HISTORY_PAGE, offset: (page - 1) * GOLD_BAR_HISTORY_PAGE },
    })
    return data
  },
}
