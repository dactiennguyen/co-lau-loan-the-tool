import http from '@/api/http'
import type { SessionInfo } from '@/types'

export const AdminAuthService = {
  async login(token: string): Promise<{ ok: boolean; expires_at: number }> {
    const { data } = await http.post('/login', { token }, { skipAuth: true })
    return data
  },
  async logout(): Promise<void> {
    await http.post('/logout', {}, { skipAuth: true })
  },
  async session(): Promise<SessionInfo> {
    const { data } = await http.get<SessionInfo>('/session')
    return data
  },
}
