import http from '@/api/http'
import type { AssignRequest, DonationFilter, DonationOut, DonationStats, DonationsPage } from '@/types/donate'

/** Ủng hộ (docs/rules/donate.md#trang-quản-trị). Cài đặt là khoá cấu hình `donate` (`AdminConfigService`). */
export const AdminDonateService = {
  async list(f: DonationFilter, limit: number, offset: number): Promise<DonationsPage> {
    const { data } = await http.get<DonationsPage>('/donations', {
      params: { ...f, pending: f.pending || undefined, limit, offset },
    })
    return data
  },
  async stats(from?: number, to?: number): Promise<DonationStats> {
    const { data } = await http.get<DonationStats>('/donations/stats', { params: { from, to } })
    return data
  },
  /** Chọn người nhận cho giao dịch chưa khớp rồi gửi thư cảm ơn (Kinh tế (Sửa) + Tặng đồ/tiền). */
  async assign(id: number, body: AssignRequest): Promise<DonationOut> {
    const { data } = await http.post<DonationOut>(`/donations/${id}/assign`, body)
    return data
  },
  /** Gửi lại giao dịch dở hay lỗi (Kinh tế (Sửa) + Tặng đồ/tiền). */
  async retry(id: number): Promise<DonationOut> {
    const { data } = await http.post<DonationOut>(`/donations/${id}/retry`)
    return data
  },
  /** Bỏ qua giao dịch chưa gửi quà (Kinh tế (Sửa)). */
  async ignore(id: number, note?: string): Promise<DonationOut> {
    const { data } = await http.post<DonationOut>(`/donations/${id}/ignore`, { note: note || undefined })
    return data
  },
}
