import http from '@/api/http'
import type { AlertFilter, AlertRow, AlertScan, AlertStatus, AlertsPage, RestoreRequest, RestoreResult } from '@/types/alerts'

/** Cảnh báo bất thường (docs/rules/admin.md#cảnh-báo-bất-thường). */
export const AdminAlertsService = {
  async list(f: AlertFilter, limit: number, offset: number): Promise<AlertsPage> {
    const { rules, ...rest } = f
    const { data } = await http.get<AlertsPage>('/alerts', {
      params: { ...rest, rule: rules?.length ? rules.join(',') : undefined, limit, offset },
    })
    return data
  },
  /** Chỉ số đếm (menu, Tổng quan): một dòng là đủ. */
  async counts(): Promise<AlertsPage['counts']> {
    const { data } = await http.get<AlertsPage>('/alerts', { params: { limit: 1 } })
    return data.counts
  },
  async patch(id: number, body: { status?: AlertStatus; note?: string }): Promise<AlertRow> {
    const { data } = await http.patch<AlertRow>(`/alerts/${id}`, body)
    return data
  },
  /** Đã xem tất cả: mọi cảnh báo Mới khớp loại, mức, nhân vật đang lọc (bỏ qua lọc trạng thái). */
  async seenAll(f: AlertFilter): Promise<{ updated: number }> {
    const { data } = await http.post<{ updated: number }>('/alerts/seen', {
      rule: f.rules?.length ? f.rules.join(',') : undefined,
      severity: f.severity,
      characterId: f.characterId,
    })
    return data
  },
  async scan(): Promise<AlertScan> {
    const { data } = await http.post<AlertScan>('/alerts/scan', {})
    return data
  },
}

/** Hoàn đồ từ một dòng lịch sử (docs/rules/admin.md#hoàn-đồ). */
export const AdminRestoreService = {
  async restore(id: number, body: RestoreRequest): Promise<RestoreResult> {
    const { data } = await http.post<RestoreResult>(`/players/${id}/restore`, body)
    return data
  },
}
