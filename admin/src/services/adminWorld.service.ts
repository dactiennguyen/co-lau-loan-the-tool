import http from '@/api/http'
import type {
  CharacterRef,
  GiftBatch,
  GiftStats,
  GiftBatchCode,
  GiftBatchCreate,
  GiftUsage,
  Page,
  PlayerMails,
  Ranking,
  SkillRow,
} from '@/types'
import type { GiftTimes } from '@/lib/giftTime'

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
  async giftStats(days: number): Promise<GiftStats> {
    const { data } = await http.get<GiftStats>('/gift-codes/stats', { params: { days } })
    return data
  },
  async giftBatches(): Promise<GiftBatch[]> {
    const { data } = await http.get<GiftBatch[]>('/gift-batches')
    return data
  },
  async createGiftBatch(body: GiftBatchCreate): Promise<GiftBatch> {
    const { data } = await http.post<GiftBatch>('/gift-batches', body)
    return data
  },
  async setGiftBatchDisabled(id: number, disabled: boolean): Promise<GiftBatch> {
    const { data } = await http.patch<GiftBatch>(`/gift-batches/${id}`, { disabled })
    return data
  },
  /** Đổi giờ bắt đầu, kết thúc của lô (thay cả hai); không có là dùng được ngay, vĩnh viễn. */
  async setGiftBatchTime(id: number, t: GiftTimes): Promise<GiftBatch> {
    const { data } = await http.put<GiftBatch>(`/gift-batches/${id}/time`, { from: t.from || null, until: t.until || null })
    return data
  },
  /** `used`: true chỉ mã đã dùng, false chỉ mã chưa dùng, undefined cả hai. */
  async giftBatchCodes(id: number, used: boolean | undefined, page: number, limit = 50): Promise<Page<GiftBatchCode>> {
    const { data } = await http.get<Page<GiftBatchCode>>(`/gift-batches/${id}/codes`, {
      params: { used, limit, offset: (page - 1) * limit },
    })
    return data
  },
  async exportGiftBatch(id: number, used?: boolean): Promise<string[]> {
    const { data } = await http.get<{ codes: string[] }>(`/gift-batches/${id}/export`, { params: { used } })
    return data.codes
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
