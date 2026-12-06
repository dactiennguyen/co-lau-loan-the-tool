import type { ReactNode } from 'react'
import { Navigate } from 'react-router-dom'
import { NoAccess } from '@/components/NoAccess'
import { PageFallback } from '@/components/PageFallback'
import { firstAllowedPath } from '@/config/pages'
import { usePerms } from '@/hooks/usePerms'
import { hasAll, type Need } from '@/lib/perms'

/**
 * Trang cần quyền xem `need` (config/pages.ts): chưa biết quyền thì vòng quay, thiếu quyền thì "Không có quyền" (trang
 * `/` thì chuyển sang trang đầu tiên xem được, để sau đăng nhập không gặp trang lỗi).
 */
export function RequirePerm({ need, home, children }: { need: Need; home?: boolean; children: ReactNode }) {
  const perms = usePerms()
  if (!perms) return <PageFallback />
  if (hasAll(perms, need)) return children
  const first = home ? firstAllowedPath(perms) : undefined
  if (first && first !== '/') return <Navigate to={first} replace />
  return <NoAccess need={need} />
}
