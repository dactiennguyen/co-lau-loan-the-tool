import { useQuery } from '@tanstack/react-query'
import { AdminAlertsService } from '@/services/adminAlerts.service'

/** Số cảnh báo theo trạng thái (menu bên trái, Tổng quan): đọc lại mỗi phút. */
export function useAlertCounts() {
  return useQuery({ queryKey: ['alerts', 'counts'], queryFn: AdminAlertsService.counts, refetchInterval: 60_000, staleTime: 30_000 })
}
