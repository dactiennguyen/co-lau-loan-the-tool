import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { AdminAuthService } from '@/services/adminAuth.service'
import { useAuthStore } from '@/store/authStore'
import { hasAll, keyEditNeed, keyViewNeed, type Need } from '@/lib/perms'
import type { ConfigKey } from '@/types'

/** Khoá react-query của `GET /auth/me` (tên, vai trò, quyền). main.tsx đọc lại khi server trả 403. */
export const ME_KEY = ['auth-me'] as const

/**
 * Tài khoản đang đăng nhập và quyền của nó (`GET /auth/me`). Đọc khi vào trang, sau đăng nhập, mỗi 2 phút và sau mỗi 403,
 * để quyền bị đổi ở màn Tài khoản quản trị có hiệu lực trên giao diện mà không cần đăng nhập lại (server đã chặn ngay).
 */
export function useMe() {
  const session = useAuthStore((s) => s.session)
  return useQuery({
    queryKey: ME_KEY,
    queryFn: () => AdminAuthService.session(),
    enabled: !!session,
    staleTime: 60_000,
    refetchInterval: 120_000,
  })
}

/** Quyền có hiệu lực; `undefined` khi chưa tải xong. */
export function usePerms(): ReadonlySet<string> | undefined {
  const me = useMe()
  const perms = me.data?.perms
  return useMemo(() => (perms ? new Set(perms) : undefined), [perms])
}

/**
 * Có đủ quyền `need` không (mảng là cần đủ cả). Chưa tải quyền thì `false`: nút sửa khoá cho tới khi biết. Giao diện chỉ
 * ẩn, khoá cho đỡ bấm nhầm; server luôn kiểm lại (403).
 */
export function useCan(need: Need | undefined): boolean {
  return hasAll(usePerms(), need)
}

/** Xem được khoá cấu hình. */
export function useCanViewKey(key: ConfigKey): boolean {
  return useCan(keyViewNeed(key))
}

/** Sửa được khoá cấu hình (Kiểm tra, Áp dụng, Về mặc định, Giữ bản sửa, Quay lại). */
export function useCanEditKey(key: ConfigKey): boolean {
  return useCan(keyEditNeed(key))
}
