import { useQuery } from '@tanstack/react-query'
import { AdminStatusService } from '@/services/adminStatus.service'
import { AdminMetricsService } from '@/services/adminMetrics.service'

/** Tổng quan và đầu trang tự làm mới mỗi 5 giây (React Query chỉ chạy khi tab đang mở). */
export const LIVE_MS = 5000

export function useStatus() {
  return useQuery({ queryKey: ['admin-status'], queryFn: AdminStatusService.status, refetchInterval: LIVE_MS })
}

export function useMaps(live = true) {
  return useQuery({ queryKey: ['admin-maps'], queryFn: AdminStatusService.maps, refetchInterval: live ? LIVE_MS : false })
}

/** Số liệu vận hành (`GET /metrics`), làm mới mỗi phút. */
export function useOpsMetrics(days: number) {
  return useQuery({
    queryKey: ['admin-metrics', days],
    queryFn: () => AdminMetricsService.ops(days),
    refetchInterval: 60_000,
    placeholderData: (prev) => prev,
  })
}
