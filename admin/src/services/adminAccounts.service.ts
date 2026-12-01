import http from '@/api/http'
import type { AdminAccountRow } from '@/types'

/** Tài khoản quản trị (không chia quyền: ai đăng nhập được cũng toàn quyền). */
export const AdminAccountsService = {
  async list(): Promise<AdminAccountRow[]> {
    const { data } = await http.get<AdminAccountRow[]>('/admin-accounts')
    return data
  },
  async create(username: string, password: string): Promise<AdminAccountRow> {
    const { data } = await http.post<AdminAccountRow>('/admin-accounts', { username, password })
    return data
  },
  async setLocked(id: number, locked: boolean): Promise<AdminAccountRow> {
    const { data } = await http.patch<AdminAccountRow>(`/admin-accounts/${id}`, { locked })
    return data
  },
  /** Đặt lại mật khẩu cho người khác; mọi phiên của người đó bị huỷ. */
  async resetPassword(id: number, password: string): Promise<{ id: number; closedSessions: number }> {
    const { data } = await http.post(`/admin-accounts/${id}/password`, { password })
    return data
  },
}
