import http from '@/api/http'
import type { Listing, Paged } from '@/types'

export const AdminMarketService = {
  async list(page: number): Promise<Paged<Listing>> {
    const { data } = await http.get<Paged<Listing>>('/market', { params: { page } })
    return data
  },
  async remove(id: number): Promise<{ listing: Listing; mailed: boolean }> {
    const { data } = await http.delete(`/market/${id}`)
    return data
  },
}
