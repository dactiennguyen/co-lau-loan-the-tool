import http from '@/api/http'
import type { AuditRow } from '@/types'

export const AdminAuditService = {
  async list(params: { before?: number; limit?: number }): Promise<AuditRow[]> {
    const { data } = await http.get<AuditRow[]>('/audit', { params })
    return data
  },
}
