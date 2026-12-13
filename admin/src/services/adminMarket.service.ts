import http from '@/api/http'
import { PAGE_SIZE } from '@/lib/constants'
import type { Listing, Page } from '@/types'

export interface MarketListParams {
  page?: number
  item?: number
  seller?: string
  minPrice?: number
  maxPrice?: number
  expired?: boolean
  /** `new` (mới nhất), `price` (rẻ trước), `-price` (đắt trước); theo giá thì tin Xu trước rồi tin Ken. */
  sort?: string
  /** `xu` hay `luong` (Ken); bỏ trống là mọi tin. */
  currency?: string
}

export const AdminMarketService = {
  async list(params: MarketListParams): Promise<Page<Listing>> {
    const { page = 1, ...filters } = params
    const { data } = await http.get<Page<Listing>>('/market/listings', {
      params: { ...filters, limit: PAGE_SIZE, offset: (page - 1) * PAGE_SIZE },
    })
    return data
  },
  async remove(id: number): Promise<{ listing: Listing; mailed: boolean }> {
    const { data } = await http.post(`/market/listings/${id}/remove`, {})
    return data
  },
}
