import http from '@/api/http'
import type { TrialStats } from '@/types/trials'

/** Thập Nhị Ải (docs/rules/admin.md#thập-nhị-ải). Ải, thẻ, quà là khoá cấu hình `trials`. */
export const AdminTrialsService = {
  /** Các lượt leo đã hết trong `days` ngày qua. */
  async stats(days: number): Promise<TrialStats> {
    const { data } = await http.get<TrialStats>('/trials/stats', { params: { days } })
    return data
  },
}
