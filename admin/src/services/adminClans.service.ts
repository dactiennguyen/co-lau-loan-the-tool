import http from '@/api/http'
import { PAGE_SIZE } from '@/lib/constants'
import type { Page } from '@/types'
import type { ClanAdjust, ClanDetail, ClanDisbanded, ClanRefund, ClanRow, ClanTacticSet } from '@/types/clans'

/** Màn Sứ quân (docs/rules/admin.md#sứ-quân). */
export const AdminClansService = {
  /** `limit`: số dòng một trang (mặc định `PAGE_SIZE`, server nhận tối đa 100). */
  async list(params: { q?: string; page?: number; limit?: number }): Promise<Page<ClanRow>> {
    const { page = 1, q, limit = PAGE_SIZE } = params
    const { data } = await http.get<Page<ClanRow>>('/clans', { params: { q, limit, offset: (page - 1) * limit } })
    return data
  },
  async get(id: number): Promise<ClanDetail> {
    const { data } = await http.get<ClanDetail>(`/clans/${id}`)
    return data
  },
  async notice(id: number, notice: string): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/notice`, { notice })
    return data
  },
  async rename(id: number, name: string): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/rename`, { name })
    return data
  },
  async kick(id: number, characterId: number): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/kick`, { characterId })
    return data
  },
  async leader(id: number, characterId: number): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/leader`, { characterId })
    return data
  },
  async adjust(id: number, body: ClanAdjust): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/adjust`, body)
    return data
  },
  async clearChat(id: number): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/clear-chat`, {})
    return data
  },
  async refundRaid(id: number, body: ClanRefund): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/refund-raid`, body)
    return data
  },
  async cancelDisband(id: number): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/cancel-disband`, {})
    return data
  },
  async setTactic(id: number, body: ClanTacticSet): Promise<ClanDetail> {
    const { data } = await http.post<ClanDetail>(`/clans/${id}/tactic`, body)
    return data
  },
  async disband(id: number): Promise<ClanDisbanded> {
    const { data } = await http.post<ClanDisbanded>(`/clans/${id}/disband`, {})
    return data
  },
}
