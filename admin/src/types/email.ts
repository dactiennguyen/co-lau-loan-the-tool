/** Mã dịch vụ gửi thư (game-server `core::recover::MailProvider`). */
export type MailProvider = 'resend' | 'brevo' | 'mailtrap'

/**
 * Trạng thái một dịch vụ (game-server `email::ProviderState`): tắt, chưa có key, đủ giới hạn hôm nay / tháng này, vừa lỗi
 * (xếp sau), sẵn sàng.
 */
export type ProviderStateCode = 'off' | 'noKey' | 'dayFull' | 'monthFull' | 'paused' | 'ready'

/** Một dịch vụ gửi thư trong `GET /email-settings` (game-server `admin::email::EmailProviderOut`). */
export interface EmailProvider {
  provider: MailProvider
  /** Tên riêng: Resend, Brevo, Mailtrap. */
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
  /** Lúc gửi được thư gần nhất (ms), từ khi server chạy. */
  lastOkAt: number | null
  /** 1 gửi trước; cùng số thì chia lần lượt. */
  priority: number
  /** Thư mỗi ngày / mỗi tháng (giờ UTC) tối đa; 0: không giới hạn. */
  dayLimit: number
  monthLimit: number
  /** Thư đã gửi được hôm nay và tháng này (giờ UTC). */
  sentToday: number
  sentMonth: number
  state: ProviderStateCode
}

/**
 * `GET`, `PUT /email-settings` (game-server `admin::email::EmailSettingsOut`): gửi thư Quên mật khẩu và mã Gmail qua
 * Resend, Brevo, Mailtrap. Thư đi qua dịch vụ ưu tiên cao nhất còn dùng được (cùng ưu tiên thì chia lần lượt), dịch vụ
 * lỗi thì chuyển sang dịch vụ kế tiếp.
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
  /** Ưu tiên từ 1 tới số này. */
  priorityMax: number
  /** Giới hạn thư tối đa số này (0: không giới hạn). */
  sendLimitMax: number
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

/**
 * Một dịch vụ trong `PUT /email-settings`. `apiKey` không gửi hay null: giữ key cũ; "": xoá key; chuỗi: key mới.
 * `priority`, `dayLimit`, `monthLimit` không gửi: giữ như cũ.
 */
export interface EmailProviderRequest {
  provider: MailProvider
  enabled: boolean
  apiKey?: string | null
  priority?: number
  dayLimit?: number
  monthLimit?: number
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
