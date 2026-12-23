import http from '@/api/http'
import type { AccountVerify, EmailVerifyRules, EmailVerifySettings } from '@/types/emailVerify'

const accountUrl = (username: string) => `/accounts/${encodeURIComponent(username)}/email-verify`

/** Xác minh Gmail lúc đăng nhập game (docs/rules/admin.md#xác-minh-gmail). */
export const AdminEmailVerifyService = {
  async get(): Promise<EmailVerifySettings> {
    const { data } = await http.get<EmailVerifySettings>('/email-verify')
    return data
  },
  async set(rules: EmailVerifyRules): Promise<EmailVerifySettings> {
    const { data } = await http.put<EmailVerifySettings>('/email-verify', rules)
    return data
  },
  async account(username: string): Promise<AccountVerify> {
    const { data } = await http.get<AccountVerify>(accountUrl(username))
    return data
  },
  /** Đổi Gmail: bỏ dấu đã xác minh, mã đã gửi tới Gmail cũ hết dùng. */
  async changeEmail(username: string, email: string): Promise<AccountVerify> {
    const { data } = await http.post<AccountVerify>(`/accounts/${encodeURIComponent(username)}/email`, { email })
    return data
  },
  async mark(username: string, verified: boolean): Promise<AccountVerify> {
    const { data } = await http.post<AccountVerify>(accountUrl(username), { verified })
    return data
  },
}
