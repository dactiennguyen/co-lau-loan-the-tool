import http, { clearAccessToken, setAccessToken } from '@/api/http'
import type { SessionInfo, TokenInfo } from '@/types'

export const AdminAuthService = {
  /** Đăng nhập: giữ access token trong bộ nhớ, refresh token là cookie HttpOnly do server đặt. */
  async login(username: string, password: string): Promise<TokenInfo> {
    const { data } = await http.post<TokenInfo>('/auth/login', { username, password }, { skipAuth: true })
    setAccessToken(data)
    return data
  },
  /** Huỷ lần đăng nhập (refresh token) trên server rồi bỏ access token. */
  async logout(): Promise<void> {
    try {
      await http.post('/auth/logout', null, { skipAuth: true })
    } finally {
      clearAccessToken()
    }
  },
  async session(): Promise<SessionInfo> {
    const { data } = await http.get<SessionInfo>('/auth/me')
    return data
  },
  /** Đổi mật khẩu của mình; các lần đăng nhập khác bị huỷ, server trả access token mới (token cũ hết dùng). */
  async changePassword(current: string, next: string): Promise<{ closedSessions: number }> {
    const { data } = await http.post<{ closedSessions: number; token: TokenInfo }>('/auth/password', {
      current,
      new: next,
    })
    setAccessToken(data.token)
    return { closedSessions: data.closedSessions }
  },
}
