import http from '@/api/http'
import type { AdminAccountRow, RolesCatalog } from '@/types'

/** Tài khoản quản trị: Super admin hay Admin thường + quyền tích (docs/rules/admin.md#vai-trò-và-quyền). Chỉ Super admin gọi được. */
export const AdminAccountsService = {
  async list(): Promise<AdminAccountRow[]> {
    const { data } = await http.get<AdminAccountRow[]>('/admin-accounts')
    return data
  },
  /** Hai loại tài khoản, nhóm quyền, quyền riêng tích được (lưới quyền). */
  async roles(): Promise<RolesCatalog> {
    const { data } = await http.get<RolesCatalog>('/admin-accounts/roles')
    return data
  },
  async create(username: string, password: string, role: string): Promise<AdminAccountRow> {
    const { data } = await http.post<AdminAccountRow>('/admin-accounts', { username, password, role })
    return data
  },
  async setLocked(id: number, locked: boolean): Promise<AdminAccountRow> {
    const { data } = await http.patch<AdminAccountRow>(`/admin-accounts/${id}`, { locked })
    return data
  },
  /** Đổi loại tài khoản và quyền tích; `perms` null: Super admin, hay Admin thường Xem mọi nhóm. */
  async setPermissions(id: number, role: string, perms: string[] | null): Promise<AdminAccountRow> {
    const { data } = await http.put<AdminAccountRow>(`/admin-accounts/${id}/permissions`, { role, perms })
    return data
  },
  /** Đặt lại mật khẩu cho người khác; mọi phiên của người đó bị huỷ. */
  async resetPassword(id: number, password: string): Promise<{ id: number; closedSessions: number }> {
    const { data } = await http.post(`/admin-accounts/${id}/password`, { password })
    return data
  },
}
