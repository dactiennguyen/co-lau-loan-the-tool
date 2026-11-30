import http from '@/api/http'
import { PAGE_SIZE } from '@/lib/constants'
import type { EditReq, EditResult, LockResult, Page, PlayerDetail, PlayerRow, StuckRow } from '@/types'

export const AdminPlayerService = {
  async list(params: { q?: string; page?: number }): Promise<Page<PlayerRow>> {
    const page = params.page ?? 1
    const { data } = await http.get<Page<PlayerRow>>('/players', {
      params: { q: params.q ?? '', limit: PAGE_SIZE, offset: (page - 1) * PAGE_SIZE },
    })
    return data
  },
  async get(id: number): Promise<PlayerDetail> {
    const { data } = await http.get<PlayerDetail>(`/players/${id}`)
    return data
  },
  async kick(id: number): Promise<{ kicked: boolean }> {
    const { data } = await http.post(`/players/${id}/kick`, {})
    return data
  },
  async edit(id: number, body: EditReq): Promise<EditResult> {
    const { data } = await http.patch<EditResult>(`/players/${id}`, body)
    return data
  },
  async lock(username: string, untilMs: number | null, reason: string): Promise<LockResult> {
    const { data } = await http.post<LockResult>(`/accounts/${encodeURIComponent(username)}/lock`, {
      untilMs: untilMs,
      reason,
    })
    return data
  },
  async unlock(username: string): Promise<{ unlocked: boolean }> {
    const { data } = await http.post(`/accounts/${encodeURIComponent(username)}/unlock`, {})
    return data
  },
  async stuckQuests(): Promise<StuckRow[]> {
    const { data } = await http.get<StuckRow[]>('/quests/stuck')
    return data
  },
}
