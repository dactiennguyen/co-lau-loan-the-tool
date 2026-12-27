import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { AdminPackageGuardService } from '@/services/adminPackageGuard.service'
import type { PackageHitFilter } from '@/types'

export function usePackageHits(f: PackageHitFilter, limit: number, offset: number) {
  return useQuery({
    queryKey: ['admin-package-hits', f.blocked, f.search, limit, offset],
    queryFn: () => AdminPackageGuardService.hits(f, limit, offset),
    placeholderData: keepPreviousData,
  })
}
