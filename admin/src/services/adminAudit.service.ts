import http from '@/api/http'
import type { AuditRow, Page } from '@/types'

export const AdminAuditService = {
  async list(params: { limit: number; offset: number }): Promise<Page<AuditRow>> {
    const { data } = await http.get<Page<AuditRow>>('/logs', { params })
    return data
  },
}
