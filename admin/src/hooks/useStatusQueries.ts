import { useQuery } from '@tanstack/react-query'
import { AdminStatusService } from '@/services/adminStatus.service'

/** Tổng quan và đầu trang tự làm mới mỗi 5 giây (React Query chỉ chạy khi tab đang mở). */
export const LIVE_MS = 5000

export function useStatus() {
  return useQuery({ queryKey: ['admin-status'], queryFn: AdminStatusService.status, refetchInterval: LIVE_MS })
}

export function useMaps(live = true) {
  return useQuery({ queryKey: ['admin-maps'], queryFn: AdminStatusService.maps, refetchInterval: live ? LIVE_MS : false })
}
