// Luật hai tab Đăng ký và Đăng nhập (Hệ thống › Bảo vệ tài khoản), chung bảng luật `register-guard`.
import { numberProblem } from '@/lib/emailVerify'
import type { GuardNumber, RegisterGuardRules, RegisterGuardSettings } from '@/types/registerGuard'

export interface GuardField {
  key: GuardNumber
  label: string
  unit: string
  hint: string
}

/** Ô số của ảnh mã, dùng chung cho đăng ký và đăng nhập. */
export const CAPTCHA_FIELDS: GuardField[] = [
  { key: 'captchaLength', label: 'Số ký tự', unit: 'ký tự', hint: '' },
  { key: 'captchaSecs', label: 'Mã dùng được', unit: 'giây', hint: 'quá thì phải lấy mã mới' },
]

/** Ô số của phần giới hạn nick mới. */
export const LIMIT_FIELDS: GuardField[] = [
  { key: 'perIpHour', label: 'Nick mới / 1 IP / giờ', unit: 'nick', hint: 'máy 4G có thể chung IP, 0 là không giới hạn' },
  { key: 'perSubnetHour', label: 'Nick mới / dải IP /24 / giờ', unit: 'nick', hint: 'dải x.y.z.* (IPv6 /48), 0 là không giới hạn' },
  { key: 'totalHour', label: 'Tổng nick mới / giờ cả server', unit: 'nick', hint: 'game + web, 0 là không giới hạn' },
]

export const SUSPICIOUS_FIELD: GuardField = {
  key: 'suspiciousAfter',
  label: 'Hỏi khi dải IP /24 đã lập ≥',
  unit: 'nick trong 1 giờ',
  hint: '',
}

export const LOGIN_FAILS_FIELD: GuardField = {
  key: 'loginFailsAfter',
  label: 'Hỏi khi tài khoản bị sai ≥',
  unit: 'lần trong 1 giờ',
  hint: 'đếm theo từng tài khoản trên từng IP, cả game và web; cả IP sai gấp 10 số này thì IP đó cũng bị hỏi',
}

/** Ô số của phần chặn dò mật khẩu: luôn chạy, không phụ thuộc công tắc captcha. */
export const LOGIN_LOCK_FIELDS: GuardField[] = [
  {
    key: 'loginIpFails',
    label: 'Lần sai / 1 IP',
    unit: 'lần',
    hint: 'đủ số này thì IP đó không đăng nhập bằng mật khẩu được tới khi lần sai cũ hết hạn; máy 4G có thể chung IP nên mặc định 30; máy đang chơi vẫn tự nối lại được (có vé hay ghi nhớ máy); 0 là không giới hạn',
  },
  {
    key: 'loginAccountFails',
    label: 'Lần sai / 1 tài khoản',
    unit: 'lần',
    hint: 'mọi IP cộng lại; máy đang chơi vẫn tự nối lại được (có vé hay ghi nhớ máy); 0 là không giới hạn',
  },
  { key: 'loginLockMinutes', label: 'Đếm trong', unit: 'phút', hint: 'lần sai cũ hơn thì không tính nữa' },
]

const ALL_FIELDS = [SUSPICIOUS_FIELD, LOGIN_FAILS_FIELD, ...CAPTCHA_FIELDS, ...LIMIT_FIELDS, ...LOGIN_LOCK_FIELDS]

/** Lý do chưa lưu được; null khi lưu được. Như server: ô số ngoài ngưỡng thì 400. */
export function guardProblem(rules: RegisterGuardRules, s: Pick<RegisterGuardSettings, 'bounds'>): string | null {
  const bad = ALL_FIELDS.find((f) => numberProblem(rules[f.key], s.bounds[f.key]))
  return bad ? `${bad.label}: ${numberProblem(rules[bad.key], s.bounds[bad.key])!.toLowerCase()}` : null
}

export function sameGuardRules(a: RegisterGuardRules, b: RegisterGuardRules): boolean {
  return (Object.keys(a) as (keyof RegisterGuardRules)[]).every((k) => a[k] === b[k])
}
