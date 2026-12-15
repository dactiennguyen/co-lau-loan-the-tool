import http from '@/api/http'
import type { SpendStats } from '@/types'

export const AdminSpendService = {
  /** Thống kê đợt Mốc tiêu Ken. Cấu hình (khoá `spend_event`) đọc, sửa qua `AdminConfigService`. */
  async stats(): Promise<SpendStats> {
    const { data } = await http.get<SpendStats>('/spend/stats')
    return data
  },
}
