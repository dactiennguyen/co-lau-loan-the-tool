import http from '@/api/http'
import type {
  AnnouncementInput,
  AnnouncementSent,
  CurrencyKey,
  EconomyStats,
  MarketStats,
  MarketStatsQuery,
  ScheduledAnnouncement,
  ScheduledAnnouncements,
} from '@/types/stats'

/** Dòng tiền server và giá Chợ trời (docs/rules/admin.md#dòng-tiền-server, #giá-chợ-trời). */
export const AdminStatsService = {
  async economy(days: number, currency: CurrencyKey, top = 20): Promise<EconomyStats> {
    const { data } = await http.get<EconomyStats>('/stats/economy', { params: { days, currency, top } })
    return data
  },
  async market(q: MarketStatsQuery): Promise<MarketStats> {
    const { data } = await http.get<MarketStats>('/stats/market', {
      params: { ...q, item: q.item ?? undefined },
    })
    return data
  },
}

const BASE = '/scheduled-announcements'

/** Thông báo hẹn giờ (docs/rules/admin.md#thông-báo-hẹn-giờ). */
export const AdminAnnouncementsService = {
  async list(): Promise<ScheduledAnnouncements> {
    const { data } = await http.get<ScheduledAnnouncements>(BASE)
    return data
  },
  async create(body: AnnouncementInput): Promise<ScheduledAnnouncement> {
    const { data } = await http.post<ScheduledAnnouncement>(BASE, body)
    return data
  },
  async edit(id: number, body: AnnouncementInput): Promise<ScheduledAnnouncement> {
    const { data } = await http.put<ScheduledAnnouncement>(`${BASE}/${id}`, body)
    return data
  },
  async remove(id: number): Promise<{ deleted: boolean }> {
    const { data } = await http.delete<{ deleted: boolean }>(`${BASE}/${id}`)
    return data
  },
  async setEnabled(id: number, on: boolean): Promise<ScheduledAnnouncement> {
    const { data } = await http.post<ScheduledAnnouncement>(`${BASE}/${id}/${on ? 'enable' : 'disable'}`, {})
    return data
  },
  async sendNow(id: number): Promise<AnnouncementSent> {
    const { data } = await http.post<AnnouncementSent>(`${BASE}/${id}/send`, {})
    return data
  },
}
