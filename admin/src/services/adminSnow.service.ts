import http from '@/api/http'
import type { SnowStats } from '@/types'

export const AdminSnowService = {
  /** Thống kê Sự kiện Noel. Cấu hình (khoá `snow_event`) đọc, sửa qua `AdminConfigService`. */
  async stats(): Promise<SnowStats> {
    const { data } = await http.get<SnowStats>('/snow/stats')
    return data
  },
}
