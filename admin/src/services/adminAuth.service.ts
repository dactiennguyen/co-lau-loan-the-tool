import http from '@/api/http'
import type { SessionInfo } from '@/types'

export const AdminAuthService = {
  async login(token: string): Promise<{ expiresAt: number }> {
    const { data } = await http.post('/auth/login', { token }, { skipAuth: true })
    return data
  },
  async logout(): Promise<void> {
    await http.post('/auth/logout', {}, { skipAuth: true })
  },
  async session(): Promise<SessionInfo> {
    const { data } = await http.get<SessionInfo>('/auth/me')
    return data
  },
}
