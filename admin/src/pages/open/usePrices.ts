import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import { useCan, useCanViewKey } from '@/hooks/usePerms'
import { AdminStatsService } from '@/services/adminStats.service'
import { AdminConfigService } from '@/services/adminConfig.service'
import type { ExchangeRules, ShopDef } from '@/types'
import { shopPrices, type Prices } from './openMath'

/** Số ngày lấy giá trung vị Chợ trời. */
export const MARKET_DAYS = 30

/**
 * Giá để tính kỳ vọng (như server, thêm giá Chợ trời): Lượng ra Xu theo Đổi Lượng đang chạy (không đọc được thì 0), món không có giá mua lại
 * theo giá rẻ nhất ở cửa hàng NPC đang chạy, không có nữa thì giá trung vị Chợ trời 30 ngày. Dùng ở Mở hộp và Lật hình.
 * Chỉ đọc khoá mình có quyền xem; thiếu quyền thì `missing` true để trang ghi rõ phần tính 0.
 */
export function usePrices(): { prices: Prices; luong: number; missing: boolean } {
  const canExchange = useCanViewKey('luong_exchange')
  const canShops = useCanViewKey('shops')
  const exchange = useQuery({
    queryKey: [CONFIG_KEY, 'luong_exchange'],
    queryFn: () => AdminConfigService.get<ExchangeRules>('luong_exchange'),
    staleTime: 60_000,
    enabled: canExchange,
    retry: false,
  })
  const shops = useQuery({
    queryKey: [CONFIG_KEY, 'shops'],
    queryFn: () => AdminConfigService.get<ShopDef[]>('shops'),
    staleTime: 60_000,
    enabled: canShops,
    retry: false,
  })
  // Giá Chợ trời (tab Chợ trời → Giá, cần quyền Lệnh): trung vị mỗi cái trong 30 ngày, cho món không có giá nào khác.
  const canMarket = useCan('commands.view')
  const market = useQuery({
    queryKey: ['admin-market-stats', MARKET_DAYS, null, {}],
    queryFn: () => AdminStatsService.market({ days: MARKET_DAYS }),
    staleTime: 5 * 60_000,
    enabled: canMarket,
    retry: false,
  })
  const ex = exchange.data?.value
  const luong = ex && ex.luong > 0 ? ex.xu / ex.luong : 0
  const prices = useMemo(
    () => ({
      luong,
      shop: shopPrices(shops.data?.value ?? [], luong),
      market: new Map((market.data?.items ?? []).flatMap((it) => (it.median != null && it.median > 0 ? [[it.item, it.median] as const] : []))),
    }),
    [luong, shops.data, market.data],
  )
  return { prices, luong, missing: !canExchange || !canShops || !canMarket }
}
