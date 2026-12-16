// Hạn dùng của cải trang (`core::model::Term`, game-server/docs/rules/items.md#hạn-cải-trang): server gửi một số.

/** Số ngày nhiều nhất của một hạn (`DAYS_MAX` của server). */
export const TERM_DAYS_MAX = 3650

/** Server gửi số ngày khi hạn chưa bắt đầu đếm, ms Unix khi đang đếm. */
const DAYS_LIMIT = 65_535

export type TermState = { kind: 'forever' } | { kind: 'ended' } | { kind: 'days'; days: number } | { kind: 'until'; at: number }

/** 0 hay không có: vĩnh viễn; −1 đã hết hạn; 1–65535 số ngày chưa bắt đầu; lớn hơn là ms Unix lúc hết. */
export function termOf(code: number | null | undefined): TermState {
  if (!code) return { kind: 'forever' }
  if (code < 0) return { kind: 'ended' }
  return code <= DAYS_LIMIT ? { kind: 'days', days: code } : { kind: 'until', at: code }
}

/** Chữ ngắn cho nhãn; `null` với món vĩnh viễn. */
export function termText(code: number | null | undefined, time: (ms: number) => string): string | null {
  const t = termOf(code)
  if (t.kind === 'forever') return null
  if (t.kind === 'ended') return 'Hết hạn'
  return t.kind === 'days' ? `${t.days} ngày` : `tới ${time(t.at)}`
}

/** Đang đếm hạn hay đã hết hạn: server không cho mở khoá (bán lại thì người mua không thấy hạn còn lại). */
export function termKeepsLock(code: number | null | undefined): boolean {
  const { kind } = termOf(code)
  return kind === 'until' || kind === 'ended'
}
