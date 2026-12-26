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

/**
 * Chỗ lấy key, dạng key và hạn mức gói miễn phí của từng dịch vụ (theo trang giá của họ, 12/2026; họ có thể đổi), để gợi
 * ý trong ô nhập. `freeDay` / `freeMonth` 0: gói miễn phí không giới hạn theo kỳ đó.
 */
export const PROVIDER_INFO: Record<MailProvider, { site: string; keyPrefix: string | null; keyWhere: string; freeDay: number; freeMonth: number }> = {
  resend: { site: 'https://resend.com', keyPrefix: 're_', keyWhere: 'API Keys', freeDay: 100, freeMonth: 3000 },
  brevo: { site: 'https://www.brevo.com', keyPrefix: 'xkeysib-', keyWhere: 'SMTP & API › API Keys', freeDay: 300, freeMonth: 0 },
  mailtrap: { site: 'https://mailtrap.io', keyPrefix: null, keyWhere: 'Sending Domains › Integration › API (token gửi thư)', freeDay: 150, freeMonth: 4000 },
}

/** Lỗi của key gửi thư như server kiểm (`check_api_key`, sau khi bỏ khoảng trắng hai đầu); null khi đúng. */
export function keyProblem(key: string, min: number, max: number): string | null {
  const n = [...key].length
  if (n < min || n > max) return `Key từ ${min} đến ${max} ký tự (đang ${n})`
  if (!/^[\x21-\x7e]+$/.test(key)) return 'Key chỉ gồm chữ, số và ký hiệu, không dấu cách'
  return null
}

type ProviderState = Pick<EmailProvider, 'provider' | 'name' | 'enabled' | 'hasKey'> & Partial<Pick<EmailProvider, 'priority' | 'state'>>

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

/**
 * Các bậc gửi thư theo ưu tiên (1 trước) của các dịch vụ đang bật có key; dịch vụ cùng bậc chia lần lượt. Như
 * `game_core::recover::send_order`, chưa xét dịch vụ vừa lỗi hay đã đủ giới hạn.
 */
export function sendLevels<T extends ProviderState>(providers: T[]): T[][] {
  const usable = usableProviders(providers)
  const levels = [...new Set(usable.map((p) => p.priority ?? 1))].sort((a, b) => a - b)
  return levels.map((l) => usable.filter((p) => (p.priority ?? 1) === l))
}

/** Thư đang đi thế nào, theo ưu tiên của các dịch vụ dùng được. */
export function routeSummary(providers: ProviderState[]): string {
  const levels = sendLevels(providers)
  if (levels.length === 0) return 'Chưa có dịch vụ nào bật và có key: không gửi được thư.'
  const names = (g: ProviderState[]) => g.map((p) => p.name).join(' và ')
  if (levels.length === 1 && levels[0].length === 1) return `Mọi thư gửi qua ${levels[0][0].name}.`
  if (levels.length === 1) return `Thư chia lần lượt cho ${names(levels[0])}; bên nào lỗi thì thư đó chuyển sang bên kia.`
  const first = levels[0].length > 1 ? `chia lần lượt cho ${names(levels[0])}` : `gửi qua ${levels[0][0].name}`
  const rest = levels.slice(1).map((g) => (g.length > 1 ? `${names(g)} (chia lần lượt)` : g[0].name))
  return `Thư ${first}; lỗi hay hết lượt thì chuyển sang ${rest.join(', rồi ')}.`
}

/** Thứ tự gửi viết gọn: "Mailtrap → Resend = Brevo" (dấu = là cùng ưu tiên, chia lần lượt). */
export function routeLine(providers: ProviderState[]): string {
  return sendLevels(providers)
    .map((g) => g.map((p) => p.name).join(' = '))
    .join(' → ')
}

/** Một dòng của danh sách kéo thả Thứ tự gửi: dịch vụ và có cùng lượt với dòng trên không. */
export interface OrderRow {
  provider: MailProvider
  /** Cùng ưu tiên với dòng ngay trên (chia thư lần lượt); dòng đầu luôn false. */
  tied: boolean
}

/**
 * Danh sách Thứ tự gửi từ độ ưu tiên: ưu tiên nhỏ lên trước; bằng nhau thì theo `shown` (thứ tự đang hiện, để dòng không
 * nhảy chỗ khi gộp lượt), rồi theo thứ tự cố định của server.
 */
export function orderRows(providers: { provider: MailProvider; priority: number }[], shown: MailProvider[] = []): OrderRow[] {
  const rank = (p: MailProvider, i: number) => (shown.includes(p) ? shown.indexOf(p) : shown.length + i)
  const sorted = providers.map((p, i) => ({ ...p, i: rank(p.provider, i) })).sort((a, b) => a.priority - b.priority || a.i - b.i)
  return sorted.map((p, i) => ({ provider: p.provider, tied: i > 0 && p.priority === sorted[i - 1].priority }))
}

/** Độ ưu tiên từ danh sách: dòng đầu 1, mỗi dòng không cùng lượt với dòng trên thì thêm 1. */
export function orderPriorities(rows: OrderRow[]): Record<MailProvider, number> {
  const out = {} as Record<MailProvider, number>
  let level = 0
  rows.forEach((r, i) => {
    if (i === 0 || !r.tied) level += 1
    out[r.provider] = level
  })
  return out
}

/** Kéo dòng `from` tới chỗ `to`: dòng vừa kéo đứng riêng một lượt, các dòng khác giữ "cùng lượt với dòng trên" của mình. */
export function moveRow(rows: OrderRow[], from: number, to: number): OrderRow[] {
  const next = rows.slice()
  const [moved] = next.splice(from, 1)
  next.splice(to, 0, { ...moved, tied: false })
  return next.map((r, i) => (i === 0 ? { ...r, tied: false } : r))
}

/** Lỗi của ô độ ưu tiên; null khi đúng. */
export function priorityProblem(v: number | null, max: number): string | null {
  if (v == null || !Number.isInteger(v) || v < 1 || v > max) return `Từ 1 đến ${max}`
  return null
}

/** Lỗi của ô giới hạn thư; null khi đúng (0: không giới hạn). */
export function limitProblem(v: number | null, max: number): string | null {
  if (v == null || !Number.isInteger(v) || v < 0 || v > max) return `Từ 0 đến ${max.toLocaleString('vi-VN')}`
  return null
}

/** Phần đã dùng của một giới hạn, 0–100; giới hạn 0 (không giới hạn) thì null. */
export function usedPercent(sent: number, limit: number): number | null {
  if (limit <= 0) return null
  return Math.min(100, Math.round((sent / limit) * 100))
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
