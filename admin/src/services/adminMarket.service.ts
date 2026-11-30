import http from '@/api/http'
import { PAGE_SIZE } from '@/lib/constants'
import type { Listing, Page } from '@/types'

export const AdminMarketService = {
  async list(page: number): Promise<Page<Listing>> {
    const { data } = await http.get<Page<Listing>>('/market/listings', {
      params: { limit: PAGE_SIZE, offset: (page - 1) * PAGE_SIZE },
    })
    return data
  },
  async remove(id: number): Promise<{ listing: Listing; mailed: boolean }> {
    const { data } = await http.post(`/market/listings/${id}/remove`, {})
    return data
  },
}
