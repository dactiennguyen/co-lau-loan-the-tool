// Sổ danh hiệu của một nhân vật ở trang quản trị (game-server/docs/rules/arena.md#danh-hiệu): phần đổi gửi lên
// `PATCH /players/{id}` và chữ "còn lại" tính theo giờ máy chủ.

/** Một dòng của sổ: mã vật phẩm danh hiệu và hạn (ms Unix). */
export interface BookRow {
  title: number
  until: number
}

/** Các trường Sổ danh hiệu của `EditReq`; trường nào không đổi thì không có. */
export interface TitleChange {
  removeTitles?: number[]
  grantTitles?: BookRow[]
  title?: number
}

/**
 * Phần đổi giữa sổ đang lưu (`before`, đang đeo `wornBefore`) và sổ trong form (`after`, đang đeo `wornAfter`, 0 = không
 * đeo). Server làm theo thứ tự bỏ → cấp hay đổi hạn → đeo, nên đeo một danh hiệu vừa thêm trong cùng lần sửa là được.
 */
export function titleChanges(before: BookRow[], wornBefore: number, after: BookRow[], wornAfter: number): TitleChange {
  const old = new Map(before.map((r) => [r.title, r.until]))
  const kept = new Set(after.map((r) => r.title))
  const out: TitleChange = {}
  const removed = before.map((r) => r.title).filter((t) => !kept.has(t))
  const granted = after.filter((r) => old.get(r.title) !== r.until)
  if (removed.length) out.removeTitles = removed
  if (granted.length) out.grantTitles = granted.map((r) => ({ title: r.title, until: r.until }))
  if (wornAfter !== wornBefore) out.title = wornAfter
  return out
}

/**
 * Danh hiệu đang đeo (0 = không đeo) sau khi bỏ dòng `index` của sổ trong form: bỏ dòng đang đeo thì tháo luôn như server,
 * trừ khi sổ còn dòng khác cùng danh hiệu (thêm nhầm một dòng trùng rồi bỏ): danh hiệu vẫn ở trong sổ nên giữ nguyên.
 */
export function wornAfterRemove(book: ({ title?: number } | undefined)[], index: number, worn: number): number {
  const title = book[index]?.title
  if (!title || title !== worn) return worn
  return book.some((r, i) => i !== index && r?.title === title) ? worn : 0
}

const MINUTE = 60_000
const HOUR = 60 * MINUTE
const DAY = 24 * HOUR

/** Thời gian còn lại tới `until` tính từ `now` (cùng là ms Unix): hai đơn vị lớn nhất, quá hạn thì "Hết hạn". */
export function timeLeft(until: number, now: number): string {
  const left = until - now
  if (left <= 0) return 'Hết hạn'
  const days = Math.floor(left / DAY)
  const hours = Math.floor((left % DAY) / HOUR)
  const minutes = Math.floor((left % HOUR) / MINUTE)
  if (days) return hours ? `${days} ngày ${hours} giờ` : `${days} ngày`
  if (hours) return minutes ? `${hours} giờ ${minutes} phút` : `${hours} giờ`
  return minutes ? `${minutes} phút` : 'Dưới 1 phút'
}
