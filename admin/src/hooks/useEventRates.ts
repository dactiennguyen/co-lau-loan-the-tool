import { useQuery } from '@tanstack/react-query'
import { AdminEventsService } from '@/services/adminEvents.service'
import { useCan } from './usePerms'

/**
 * Hệ số sự kiện đang chạy (Xu khóa, EXP, tỉ lệ rơi; 100 = bình thường). Cùng khoá cache với trang Sự kiện. Chỉ đọc khi có
 * quyền xem Sự kiện; không có quyền (hay chưa đọc xong) thì `known` false: trang ghi "không đọc được", không giả 100%.
 */
export function useEventRates() {
  const can = useCan('events.view')
  const q = useQuery({ queryKey: ['admin-events'], queryFn: AdminEventsService.events, staleTime: 60_000, enabled: can, retry: false })
  return { drop: q.data?.effective.dropPercent ?? 100, xuKhoa: q.data?.effective.xuKhoaPercent ?? 100, known: !!q.data, can }
}
