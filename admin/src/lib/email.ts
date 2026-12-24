// Gửi email Quên mật khẩu (docs/rules/recover.md, docs/rules/admin.md#gửi-email): các hàm thuần chép theo server
// (`game_core::recover::{check_api_key, check_from, is_address}`) để báo lỗi ngay khi gõ. Server mới là chốt chặn thật.
import type { EmailProvider, EmailSettings, EmailSettingsRequest, MailProvider } from '@/types/email'

/** Địa chỉ gửi dài tối đa chừng này ký tự (`recover::FROM_MAX`). */
export const SENDER_MAX = 200

/** Ví dụ địa chỉ gửi (ô nhập, đoạn giải thích). */
export const SENDER_EXAMPLE = 'Thập Nhị Sứ Quân <no-reply@thapnhisuquan.com>'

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

/** Chỗ lấy key và dạng key của từng dịch vụ, để gợi ý trong ô nhập. */
export const PROVIDER_INFO: Record<MailProvider, { site: string; keyPrefix: string; domains: string }> = {
  resend: { site: 'https://resend.com', keyPrefix: 're_', domains: 'Domains' },
  brevo: { site: 'https://www.brevo.com', keyPrefix: 'xkeysib-', domains: 'Senders, Domains & Dedicated IPs' },
}

/** Lỗi của key gửi thư như server kiểm (`check_api_key`, sau khi bỏ khoảng trắng hai đầu); null khi đúng. */
export function keyProblem(key: string, min: number, max: number): string | null {
  const n = [...key].length
  if (n < min || n > max) return `Key từ ${min} đến ${max} ký tự (đang ${n})`
  if (!/^[\x21-\x7e]+$/.test(key)) return 'Key chỉ gồm chữ, số và ký hiệu, không dấu cách'
  return null
}

type ProviderState = Pick<EmailProvider, 'provider' | 'name' | 'enabled' | 'hasKey'>

/** Các dịch vụ dùng được: đang bật và có key. */
export function usableProviders<T extends Pick<EmailProvider, 'enabled' | 'hasKey'>>(providers: T[]): T[] {
  return providers.filter((p) => p.enabled && p.hasKey)
}

/** Vì sao công tắc chung bật mà gửi thư chưa chạy (`active` false); null khi không thiếu gì. */
export function inactiveReason(s: { enabled: boolean; sender: string; providers: ProviderState[] }): string | null {
  if (!s.enabled) return null
  if (usableProviders(s.providers).length === 0) return 'chưa bật dịch vụ gửi thư nào có key'
  if (senderProblem(s.sender)) return 'địa chỉ gửi trống hoặc sai dạng'
  return null
}

/** Thư đang đi thế nào, theo số dịch vụ dùng được. */
export function routeSummary(providers: ProviderState[]): string {
  const usable = usableProviders(providers)
  if (usable.length === 0) return 'Chưa có dịch vụ nào bật và có key: không gửi được thư.'
  if (usable.length === 1) return `Mọi thư gửi qua ${usable[0].name}.`
  const names = usable.map((p) => p.name).join(' và ')
  return `Thư chia lần lượt cho ${names}; bên nào lỗi thì thư đó chuyển sang bên kia.`
}

/**
 * Yêu cầu xoá key của một dịch vụ: server không cho dịch vụ bật mà thiếu key, nên dịch vụ đó tắt; không còn dịch vụ nào
 * dùng được thì công tắc chung cũng tắt. Giữ địa chỉ gửi đã lưu.
 */
export function clearKeyRequest(s: Pick<EmailSettings, 'enabled' | 'sender' | 'providers'>, provider: MailProvider): EmailSettingsRequest {
  const others = usableProviders(s.providers.filter((p) => p.provider !== provider))
  return {
    enabled: s.enabled && others.length > 0,
    sender: s.sender,
    providers: [{ provider, enabled: false, apiKey: '' }],
  }
}

/** Còn bị xếp sau bao lâu, làm tròn lên phút. */
export function pausedMinutes(secs: number): number {
  return Math.ceil(secs / 60)
}
