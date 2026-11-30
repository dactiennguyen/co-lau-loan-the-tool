import http from '@/api/http'
import type { EditReq, EditResult, LockResult, Paged, PlayerDetail, PlayerRow, StuckRow } from '@/types'

export const AdminPlayerService = {
  async list(params: { q?: string; page?: number }): Promise<Paged<PlayerRow>> {
    const { data } = await http.get<Paged<PlayerRow>>('/players', { params: { q: params.q ?? '', page: params.page ?? 1 } })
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
    const { data } = await http.post<EditResult>(`/players/${id}/edit`, body)
    return data
  },
  async lock(username: string, untilMs: number | null, reason: string): Promise<LockResult> {
    const { data } = await http.post<LockResult>(`/accounts/${encodeURIComponent(username)}/lock`, {
      until_ms: untilMs,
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
