import http from '@/api/http'
import type { OpsMetrics } from '@/types'

export const AdminMetricsService = {
  /** `days` từ 1 tới 90. */
  async ops(days: number): Promise<OpsMetrics> {
    const { data } = await http.get<OpsMetrics>('/metrics', { params: { days } })
    return data
  },
}
