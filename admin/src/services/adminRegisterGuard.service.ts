import http from '@/api/http'
import type { RegisterGuardRules, RegisterGuardSettings } from '@/types/registerGuard'

/** Chống lập nick: captcha khi đăng ký và giới hạn nick mới mỗi giờ. */
export const AdminRegisterGuardService = {
  async get(): Promise<RegisterGuardSettings> {
    const { data } = await http.get<RegisterGuardSettings>('/register-guard')
    return data
  },
  async set(rules: RegisterGuardRules): Promise<RegisterGuardSettings> {
    const { data } = await http.put<RegisterGuardSettings>('/register-guard', rules)
    return data
  },
}
