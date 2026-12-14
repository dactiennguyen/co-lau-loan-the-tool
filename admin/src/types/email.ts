/** `GET`, `PUT /email-settings` (game-server `admin::email::EmailSettingsOut`): gửi thư Quên mật khẩu qua Resend. */
export interface EmailSettings {
  /** Công tắc gửi thư. */
  enabled: boolean
  /** Quên mật khẩu đang chạy thật: công tắc bật và có đủ key, địa chỉ gửi đúng. */
  active: boolean
  /** `no-reply@tên-miền` hay `Tên <no-reply@tên-miền>`; rỗng khi chưa đặt. */
  sender: string
  hasKey: boolean
  /** Vài ký tự cuối của key (server không bao giờ trả key). */
  keyHint: string | null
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

/** `PUT /email-settings`. `apiKey` không gửi hay null: giữ key cũ; "": xoá key; chuỗi: key mới. */
export interface EmailSettingsRequest {
  enabled: boolean
  sender: string
  apiKey?: string | null
}

/** `POST /email-settings/test`. */
export interface EmailTestResult {
  to: string
}
