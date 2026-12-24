import http from '@/api/http'
import type { EmailSettings, EmailSettingsRequest, EmailTestResult, MailProvider } from '@/types/email'

/**
 * Gửi email Quên mật khẩu và mã Gmail qua Resend, Brevo (docs/rules/admin.md#gửi-email): công tắc chung, địa chỉ gửi, công
 * tắc và key của từng dịch vụ, gửi thử. Chỉ Super admin (quyền `accounts`). Server không bao giờ trả key, chỉ vài ký tự cuối.
 */
export const AdminEmailService = {
  async get(): Promise<EmailSettings> {
    const { data } = await http.get<EmailSettings>('/email-settings')
    return data
  },
  /** Lưu, có hiệu lực ngay. `apiKey` của một dịch vụ bỏ trống hay null: giữ key cũ; "": xoá key. */
  async set(body: EmailSettingsRequest): Promise<EmailSettings> {
    const { data } = await http.put<EmailSettings>('/email-settings', body)
    return data
  },
  /**
   * Gửi một thư thử bằng key và địa chỉ gửi đã lưu (cả khi công tắc chung tắt): qua đúng `provider`, hay `null` thì đi
   * như thư thật. Dịch vụ từ chối: 400, `details.reply`.
   */
  async test(to: string, provider: MailProvider | null): Promise<EmailTestResult> {
    const { data } = await http.post<EmailTestResult>('/email-settings/test', { to, provider })
    return data
  },
}
