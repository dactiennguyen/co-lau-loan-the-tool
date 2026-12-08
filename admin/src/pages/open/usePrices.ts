import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import { useCanViewKey } from '@/hooks/usePerms'
import { AdminConfigService } from '@/services/adminConfig.service'
import type { ExchangeRules, ShopDef } from '@/types'
import { shopPrices, type Prices } from './openMath'

/**
 * Giá để tính kỳ vọng (như server): Lượng ra Xu theo Đổi Lượng đang chạy (không đọc được thì 0), món không có giá mua lại
 * theo giá rẻ nhất ở cửa hàng NPC đang chạy. Dùng ở Mở hộp và Lật hình. Chỉ đọc khoá mình có quyền xem; thiếu quyền thì
 * `missing` true để trang ghi rõ phần tính 0.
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
  const ex = exchange.data?.value
  const luong = ex && ex.luong > 0 ? ex.xu / ex.luong : 0
  const prices = useMemo(() => ({ luong, shop: shopPrices(shops.data?.value ?? [], luong) }), [luong, shops.data])
  return { prices, luong, missing: !canExchange || !canShops }
}
