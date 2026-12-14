// Luật trang Xác minh Gmail (game-server/docs/rules/verify.md).
import type { EmailVerifyRules, EmailVerifySettings, VerifyNumber } from '@/types/emailVerify'

/** Các ô số theo thứ tự trên trang. */
export const VERIFY_FIELDS: { key: VerifyNumber; label: string; unit: string; hint: string }[] = [
  { key: 'accountsPerGmail', label: 'Mỗi Gmail dùng cho tối đa', unit: 'tài khoản', hint: 'áp dụng cả khi đang tắt, 0 là không giới hạn' },
  { key: 'codeMinutes', label: 'Mã dùng được trong', unit: 'phút', hint: 'mỗi mã dùng một lần' },
  { key: 'wrongMax', label: 'Nhập sai tối đa', unit: 'lần', hint: 'quá thì mã bỏ, phải gửi mã mới' },
  { key: 'resendSecs', label: 'Gửi lại mã sau', unit: 'giây', hint: 'tính từ lần gửi trước' },
  { key: 'sendsPerHour', label: 'Mỗi nick, mỗi Gmail tối đa', unit: 'thư mỗi giờ', hint: 'chống bấm gửi liên tục' },
  { key: 'sendsPerIpHour', label: 'Mỗi địa chỉ mạng (IP) tối đa', unit: 'thư mỗi giờ', hint: 'nhiều máy 4G có thể chung một địa chỉ, 0 là không giới hạn' },
]

/** Câu báo của ô số ngoài ngưỡng; null khi đúng. */
export function numberProblem(value: number, [min, max]: [number, number]): string | null {
  return Number.isInteger(value) && value >= min && value <= max ? null : `Từ ${min} đến ${max}`
}

/** Lý do chưa lưu được; null khi lưu được. Như server (`game_server::verify::set_settings`). */
export function verifyProblem(rules: EmailVerifyRules, s: Pick<EmailVerifySettings, 'bounds' | 'emailActive'>): string | null {
  if (rules.enabled && !s.emailActive) return 'Hãy bật Gửi email trước rồi mới bật xác minh'
  const bad = VERIFY_FIELDS.find((f) => numberProblem(rules[f.key], s.bounds[f.key]))
  return bad ? `${bad.label}: ${numberProblem(rules[bad.key], s.bounds[bad.key])!.toLowerCase()}` : null
}

export function sameRules(a: EmailVerifyRules, b: EmailVerifyRules): boolean {
  return (Object.keys(a) as (keyof EmailVerifyRules)[]).every((k) => a[k] === b[k])
}
