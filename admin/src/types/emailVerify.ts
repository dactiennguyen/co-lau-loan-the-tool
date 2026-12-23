/** Luật xác minh Gmail (game-server `admin::verify::VerifyRulesDto`, docs/rules/verify.md). */
export interface EmailVerifyRules {
  enabled: boolean
  /** true: chưa xác minh thì không vào được game; false: chỉ nhắc, có nút Để sau. */
  required: boolean
  /** Một hòm Gmail xác minh được cho tối đa chừng này tài khoản; 0: không giới hạn. */
  accountsPerGmail: number
  resendSecs: number
  sendsPerHour: number
  /** 0: không giới hạn. */
  sendsPerIpHour: number
  wrongMax: number
  codeMinutes: number
}

export type VerifyNumber = Exclude<keyof EmailVerifyRules, 'enabled' | 'required'>

/** `GET`, `PUT /email-verify`. */
export interface EmailVerifySettings {
  rules: EmailVerifyRules
  /** Ngưỡng `[ít nhất, nhiều nhất]` của từng ô số. */
  bounds: Record<VerifyNumber, [number, number]>
  /** Đang hỏi người chơi thật: công tắc bật và Gửi email đang chạy. */
  active: boolean
  /** Gửi email đang chạy; chưa chạy thì không bật được. */
  emailActive: boolean
  verified: number
  accounts: number
  /** Chưa xác minh và không tự xác minh được: không có Gmail, hay chung Gmail với nick khác. */
  stuck: number
  updatedAt: number | null
  updatedBy: string | null
}

/** `GET`, `POST /accounts/{username}/email-verify`: có Gmail đầy đủ nên cần quyền Lệnh. */
export interface AccountVerify {
  username: string
  email: string
  emailVerifiedAt: number | null
  characterId: number | null
  characterName: string | null
}
