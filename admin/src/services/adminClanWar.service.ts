import http from '@/api/http'
import type { WarLive, WarMail, WarWeek } from '@/types/clanWar'

/** Tranh Bá Sứ Quân (docs/rules/admin.md#tranh-bá-sứ-quân). Lịch, điểm, quà là khoá cấu hình `clan_war`. */
export const AdminClanWarService = {
  async live(): Promise<WarLive> {
    const { data } = await http.get<WarLive>('/clan-war/live')
    return data
  },
  async weeks(limit = 10): Promise<WarWeek[]> {
    const { data } = await http.get<WarWeek[]>('/clan-war/weeks', { params: { limit } })
    return data
  },
  async mails(week: number): Promise<WarMail[]> {
    const { data } = await http.get<WarMail[]>(`/clan-war/weeks/${week}/mails`)
    return data
  },
}
