/** Luật chống lập nick (game-server `admin::register_guard`): captcha khi đăng ký, khi đăng nhập và giới hạn nick mới mỗi giờ. */
export interface RegisterGuardRules {
  /** Captcha khi đăng ký trong game; bản game cũ không có hộp nhập mã nên không đăng ký được khi bật. */
  captchaGame: boolean
  /** Captcha khi đăng ký trên web (/dang-ky). */
  captchaWeb: boolean
  /** `always`: luôn hỏi; `suspicious`: chỉ hỏi khi dải IP /24 đã lập ≥ `suspiciousAfter` nick trong 1 giờ. */
  captchaWhen: CaptchaWhen
  suspiciousAfter: number
  /** Số ký tự của mã. */
  captchaLength: number
  /** Mã dùng được trong chừng này giây. */
  captchaSecs: number
  /** Nick mới mỗi IP mỗi giờ; 0: không giới hạn. */
  perIpHour: number
  /** Nick mới mỗi dải /24 (IPv6 /48) mỗi giờ; 0: không giới hạn. */
  perSubnetHour: number
  /** Tổng nick mới cả server mỗi giờ; 0: không giới hạn. */
  totalHour: number
  /** Captcha khi đăng nhập trong game; bản game chưa có ô mã đăng nhập thì không đăng nhập được lúc bị hỏi. */
  captchaLoginGame: boolean
  /** Captcha khi đăng nhập trên web (/dang-nhap). */
  captchaLoginWeb: boolean
  /** `always`: mọi lần đăng nhập; `afterFails`: chỉ khi tài khoản đó bị sai từ cùng IP ≥ `loginFailsAfter` lần trong 1 giờ (hay cả IP sai gấp 10). */
  loginWhen: LoginWhen
  loginFailsAfter: number
  /** Chặn dò mật khẩu (luôn chạy, không phụ thuộc captcha): lần sai mỗi IP trong `loginLockMinutes`; 0: không giới hạn. */
  loginIpFails: number
  /** Lần sai mỗi tài khoản (mọi IP cộng lại) trong `loginLockMinutes`; 0: không giới hạn. */
  loginAccountFails: number
  /** Khoảng đếm của hai giới hạn trên, phút. */
  loginLockMinutes: number
}

export type CaptchaWhen = 'always' | 'suspicious'

export type LoginWhen = 'always' | 'afterFails'

export type GuardNumber = Exclude<
  keyof RegisterGuardRules,
  'captchaGame' | 'captchaWeb' | 'captchaWhen' | 'captchaLoginGame' | 'captchaLoginWeb' | 'loginWhen'
>

/** `GET`, `PUT /register-guard`. */
export interface RegisterGuardSettings {
  rules: RegisterGuardRules
  /** Ngưỡng `[ít nhất, nhiều nhất]` của từng ô số. */
  bounds: Record<GuardNumber, [number, number]>
  /** Số nick lập trong 1 giờ qua (game + web). */
  signupsLastHour: number
  updatedAt: number | null
  updatedBy: string | null
}
