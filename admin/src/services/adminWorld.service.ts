import http from '@/api/http'
import type { CharacterRef, GiftUsage, Page, PlayerMails, Ranking, SkillRow } from '@/types'

/** Chỉ đọc: bạn bè, thư, bảng xếp hạng, mã quà đã nhận, kỹ năng. */
export const AdminWorldService = {
  async friends(id: number): Promise<CharacterRef[]> {
    const { data } = await http.get<CharacterRef[]>(`/players/${id}/friends`)
    return data
  },
  async mails(id: number): Promise<PlayerMails> {
    const { data } = await http.get<PlayerMails>(`/players/${id}/mails`)
    return data
  },
  async ranking(tab: number): Promise<Ranking> {
    const { data } = await http.get<Ranking>('/ranking', { params: { tab } })
    return data
  },
  async giftUsage(): Promise<GiftUsage[]> {
    const { data } = await http.get<GiftUsage[]>('/gift-codes/usage')
    return data
  },
  async giftPlayers(code: string, page: number, limit = 50): Promise<Page<CharacterRef>> {
    const { data } = await http.get<Page<CharacterRef>>(`/gift-codes/${encodeURIComponent(code)}/players`, {
      params: { limit, offset: (page - 1) * limit },
    })
    return data
  },
  async skills(): Promise<SkillRow[]> {
    const { data } = await http.get<SkillRow[]>('/skills')
    return data
  },
}
