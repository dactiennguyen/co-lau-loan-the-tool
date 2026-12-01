import http from '@/api/http'
import type { SessionInfo } from '@/types'

export const AdminAuthService = {
  async login(username: string, password: string): Promise<{ username: string; expiresAt: number }> {
    const { data } = await http.post('/auth/login', { username, password }, { skipAuth: true })
    return data
  },
  async logout(): Promise<void> {
    await http.post('/auth/logout', {}, { skipAuth: true })
  },
  async session(): Promise<SessionInfo> {
    const { data } = await http.get<SessionInfo>('/auth/me')
    return data
  },
  /** Đổi mật khẩu của mình; các phiên khác của tài khoản bị huỷ. */
  async changePassword(current: string, next: string): Promise<{ closedSessions: number }> {
    const { data } = await http.post('/auth/password', { current, new: next })
    return data
  },
}
