import http from '@/api/http'
import type { EmailSettings, EmailSettingsRequest, EmailTestResult } from '@/types/email'

/**
 * Gửi email Quên mật khẩu qua Resend (docs/rules/admin.md#gửi-email): công tắc, key, địa chỉ gửi, gửi thử. Chỉ Super admin
 * (quyền `accounts`). Server không bao giờ trả key, chỉ vài ký tự cuối.
 */
export const AdminEmailService = {
  async get(): Promise<EmailSettings> {
    const { data } = await http.get<EmailSettings>('/email-settings')
    return data
  },
  /** Lưu, có hiệu lực ngay. `apiKey` bỏ trống hay null: giữ key cũ; "": xoá key. */
  async set(body: EmailSettingsRequest): Promise<EmailSettings> {
    const { data } = await http.put<EmailSettings>('/email-settings', body)
    return data
  },
  /** Gửi một thư thử bằng key và địa chỉ gửi đã lưu (cả khi công tắc tắt). Resend từ chối: 400, `details.resend`. */
  async test(to: string): Promise<EmailTestResult> {
    const { data } = await http.post<EmailTestResult>('/email-settings/test', { to })
    return data
  },
}
