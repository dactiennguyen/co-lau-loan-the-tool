// Gửi email Quên mật khẩu (docs/rules/recover.md, docs/rules/admin.md#gửi-email): các hàm thuần chép theo server
// (`game_core::recover::{check_api_key, check_from, is_address}`) để báo lỗi ngay khi gõ. Server mới là chốt chặn thật.

/** Địa chỉ gửi dài tối đa chừng này ký tự (`recover::FROM_MAX`). */
export const SENDER_MAX = 200

/** Ví dụ địa chỉ gửi (ô nhập, đoạn giải thích). */
export const SENDER_EXAMPLE = 'Anh Hùng Loạn Thế <no-reply@anhhungloanthe.com>'

/** Một địa chỉ email đơn giản: `a@b.c`, ASCII thấy được, không dấu cách, không `<>",`. */
export function isAddress(s: string): boolean {
  const at = s.indexOf('@')
  if (at < 0) return false
  const local = s.slice(0, at)
  const domain = s.slice(at + 1)
  return (
    local.length > 0 &&
    domain.includes('.') &&
    !domain.startsWith('.') &&
    !domain.endsWith('.') &&
    !domain.includes('@') &&
    /^[\x21-\x7e]+$/.test(s) &&
    !/[<>",]/.test(s)
  )
}

/** Lỗi của địa chỉ gửi như server kiểm (`check_from`); null khi đúng. */
export function senderProblem(from: string): string | null {
  const f = from.trim()
  const bad = 'Phải dạng no-reply@tên-miền hoặc Tên <no-reply@tên-miền>'
  if (!f) return bad
  if ([...f].length > SENDER_MAX) return `Tối đa ${SENDER_MAX} ký tự`
  let address = f
  if (f.endsWith('>')) {
    const rest = f.slice(0, -1)
    const lt = rest.lastIndexOf('<')
    if (lt < 0) return bad
    const name = rest.slice(0, lt)
    if (!name.trim() || /[<>]/.test(name)) return bad
    address = rest.slice(lt + 1)
  }
  return isAddress(address) ? null : bad
}

/** Lỗi của key Resend như server kiểm (`check_api_key`, sau khi bỏ khoảng trắng hai đầu); null khi đúng. */
export function keyProblem(key: string, min: number, max: number): string | null {
  const n = [...key].length
  if (n < min || n > max) return `Key Resend từ ${min} đến ${max} ký tự (đang ${n})`
  if (!/^[\x21-\x7e]+$/.test(key)) return 'Key Resend chỉ gồm chữ, số và ký hiệu, không dấu cách'
  return null
}

/** Vì sao công tắc bật mà Quên mật khẩu chưa chạy (`active` false); null khi không thiếu gì. */
export function inactiveReason(s: { enabled: boolean; hasKey: boolean; sender: string }): string | null {
  if (!s.enabled) return null
  if (!s.hasKey) return 'chưa có key Resend'
  if (senderProblem(s.sender)) return 'địa chỉ gửi trống hoặc sai dạng'
  return null
}
