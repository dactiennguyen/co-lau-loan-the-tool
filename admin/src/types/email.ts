/** Mã dịch vụ gửi thư (game-server `core::recover::MailProvider`). */
export type MailProvider = 'resend' | 'brevo'

/** Một dịch vụ gửi thư trong `GET /email-settings` (game-server `admin::email::EmailProviderOut`). */
export interface EmailProvider {
  provider: MailProvider
  /** Tên riêng: Resend, Brevo. */
  name: string
  /** Công tắc của dịch vụ. */
  enabled: boolean
  hasKey: boolean
  /** Vài ký tự cuối của key (server không bao giờ trả key). */
  keyHint: string | null
  /** Giây còn bị xếp sau dịch vụ kia vì vừa lỗi; 0: đang gửi bình thường. */
  pausedSecs: number
  /** Lời dịch vụ trả ở lần lỗi gần nhất; gửi được một thư thì hết. */
  lastError: string | null
}

/**
 * `GET`, `PUT /email-settings` (game-server `admin::email::EmailSettingsOut`): gửi thư Quên mật khẩu và mã Gmail qua
 * Resend, Brevo. Bật cả hai thì thư chia lần lượt, dịch vụ lỗi thì chuyển sang dịch vụ kia.
 */
export interface EmailSettings {
  /** Công tắc chung của gửi thư. */
  enabled: boolean
  /** Gửi thư đang chạy thật: công tắc chung bật, địa chỉ gửi đúng và ít nhất một dịch vụ bật có key. */
  active: boolean
  /** `no-reply@tên-miền` hay `Tên <no-reply@tên-miền>`; rỗng khi chưa đặt. Chung cho mọi dịch vụ. */
  sender: string
  /** Luôn đủ mọi dịch vụ, theo thứ tự cố định. */
  providers: EmailProvider[]
  /** Dịch vụ vừa lỗi bị xếp sau trong chừng này phút. */
  pauseMinutes: number
  updatedAt: number | null
  updatedBy: string | null
  keyMin: number
  keyMax: number
  /** Mã dùng được trong chừng này phút. */
  codeMinutes: number
  /** Gửi lại mã sau chừng này giây. */
  resendSecs: number
  /** Tối đa chừng này thư mỗi giờ mỗi tài khoản. */
  sendsPerHour: number
}

/** Một dịch vụ trong `PUT /email-settings`. `apiKey` không gửi hay null: giữ key cũ; "": xoá key; chuỗi: key mới. */
export interface EmailProviderRequest {
  provider: MailProvider
  enabled: boolean
  apiKey?: string | null
}

/** `PUT /email-settings`. Dịch vụ không có trong `providers` thì giữ nguyên. */
export interface EmailSettingsRequest {
  enabled: boolean
  sender: string
  providers?: EmailProviderRequest[]
}

/** `POST /email-settings/test`: `provider` là dịch vụ đã nhận thư. */
export interface EmailTestResult {
  to: string
  provider: MailProvider
}
