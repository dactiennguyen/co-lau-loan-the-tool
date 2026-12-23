import http from '@/api/http'
import type { AuditRow, Page } from '@/types'

export interface AuditFilters {
  /** Tiền tố tên lệnh (`player.`, `config.`…). */
  action?: string
  /** Tiền tố người làm (`token`, `session:`). */
  actor?: string
  /** Đúng đối tượng (`character:12`). */
  target?: string
  ok?: boolean
  from?: number
  to?: number
}

export const AdminAuditService = {
  async list(params: { limit: number; offset: number } & AuditFilters): Promise<Page<AuditRow>> {
    const { data } = await http.get<Page<AuditRow>>('/logs', { params })
    return data
  },
}
