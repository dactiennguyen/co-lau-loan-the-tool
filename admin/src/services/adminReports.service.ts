import http from '@/api/http'
import type { Page } from '@/types'
import type { PlayerReport } from '@/types/reports'

/** Số dòng mỗi trang của trang Báo cáo (server: tối đa 100). */
export const REPORTS_PAGE = 50

export const AdminReportsService = {
  /** Báo cáo người chơi, lần báo gần nhất trước. Chỉ đọc. */
  async list(page = 1): Promise<Page<PlayerReport>> {
    const { data } = await http.get<Page<PlayerReport>>('/reports', { params: { limit: REPORTS_PAGE, offset: (page - 1) * REPORTS_PAGE } })
    return data
  },
}
