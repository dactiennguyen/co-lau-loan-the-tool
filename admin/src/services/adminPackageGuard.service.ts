import http from '@/api/http'
import type { PackageHitFilter, PackageHitsPage } from '@/types'

/** App nguy hiểm (docs/rules/package-guard.md#trang-quản-trị). Nhóm, lời nhắn, cho vào hay không là khoá cấu hình `package_guard`. */
export const AdminPackageGuardService = {
  /** Máy có gói khớp nhóm, mới thấy trước. */
  async hits(f: PackageHitFilter, limit: number, offset: number): Promise<PackageHitsPage> {
    const { data } = await http.get<PackageHitsPage>('/package-hits', {
      params: { blocked: f.blocked, search: f.search || undefined, limit, offset },
    })
    return data
  },
}
