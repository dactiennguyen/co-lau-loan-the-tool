import { useQuery } from '@tanstack/react-query'
import { AdminStatusService } from '@/services/adminStatus.service'
import { AdminMetricsService } from '@/services/adminMetrics.service'
import { useCan } from './usePerms'

/** Tổng quan và đầu trang tự làm mới mỗi 5 giây (React Query chỉ chạy khi tab đang mở). */
export const LIVE_MS = 5000

/** Đầu trang và Tổng quan: chỉ đọc khi có Theo dõi (Xem), không thì server trả 403 mỗi 5 giây. */
export function useStatus() {
  const enabled = useCan('watch.view')
  return useQuery({ queryKey: ['admin-status'], queryFn: AdminStatusService.status, refetchInterval: LIVE_MS, enabled })
}

export function useMaps(live = true) {
  const enabled = useCan('watch.view')
  return useQuery({ queryKey: ['admin-maps'], queryFn: AdminStatusService.maps, refetchInterval: live ? LIVE_MS : false, enabled })
}

/** Số liệu vận hành (`GET /metrics`), làm mới mỗi phút. */
export function useOpsMetrics(days: number) {
  const enabled = useCan('logs.view')
  return useQuery({
    enabled,
    queryKey: ['admin-metrics', days],
    queryFn: () => AdminMetricsService.ops(days),
    refetchInterval: 60_000,
    placeholderData: (prev) => prev,
  })
}
