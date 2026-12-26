// Thông báo ở màn Đăng nhập của game (khoá `login_notice`): các hàm thuần. Giới hạn chép theo server (`core::login_notice::config`).
import type { LoginNoticeRules } from '@/types/rules'

export const LOGIN_NOTICE_TITLE_MAX = 40
export const LOGIN_NOTICE_TEXT_MAX = 300
export const LOGIN_NOTICE_LINES_MAX = 8

/** `[login_notice]` như world.toml: tắt, chưa có lời. */
export const LOGIN_NOTICE_DEFAULT: LoginNoticeRules = { show: false, title: '', text: '' }

/** Đếm ký tự như server (`chars().count()`: mỗi chữ có dấu là một). */
const chars = (s: string) => [...s].length

/** Lời sau khi đổi xuống dòng kiểu Windows về `\n`, như server so. */
const normal = (s: string) => s.replace(/\r\n/g, '\n')

/** Lỗi của tiêu đề, hay `undefined`. */
export function loginNoticeTitleError(r: LoginNoticeRules): string | undefined {
  if (chars(r.title) > LOGIN_NOTICE_TITLE_MAX) return `tối đa ${LOGIN_NOTICE_TITLE_MAX} ký tự`
  // eslint-disable-next-line no-control-regex
  if (/[\u0000-\u001f\u007f]/.test(r.title)) return 'không xuống dòng'
  return undefined
}

/** Lỗi của lời, hay `undefined`. */
export function loginNoticeTextError(r: LoginNoticeRules): string | undefined {
  const text = normal(r.text)
  if (chars(text) > LOGIN_NOTICE_TEXT_MAX) return `tối đa ${LOGIN_NOTICE_TEXT_MAX} ký tự`
  // eslint-disable-next-line no-control-regex
  if (/[\u0000-\u0009\u000b-\u001f\u007f]/.test(text)) return 'có ký tự lạ'
  if (text.trim().split('\n').length > LOGIN_NOTICE_LINES_MAX) return `tối đa ${LOGIN_NOTICE_LINES_MAX} dòng`
  if (r.show && !text.trim()) return 'cần có lời khi bật thông báo'
  return undefined
}

/** Danh sách lỗi như `problems` của server (dữ liệu mẫu). */
export function loginNoticeProblems(r: LoginNoticeRules): string[] {
  const out: string[] = []
  const title = loginNoticeTitleError(r)
  if (title) out.push(`login_notice: title ${title}`)
  const text = loginNoticeTextError(r)
  if (text) out.push(`login_notice: text ${text}`)
  return out
}

/** Game có hiện hộp không: bật và có lời (như `LoginNoticeRules::notice` của server). */
export function loginNoticeShown(r: LoginNoticeRules): boolean {
  return r.show && normal(r.text).trim() !== ''
}
