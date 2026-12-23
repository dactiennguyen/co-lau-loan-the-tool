/**
 * Chữ để tìm không phân biệt dấu và hoa thường: "Áo Giáp" → "ao giap", "Đá" → "da". Ô chọn món, chọn quái dùng chung
 * (test: src/lib/rebalance.test.ts, src/lib/text.test.ts).
 */
export function fold(s: string): string {
  return s
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'D')
    .toLowerCase()
    .trim()
}

/** `text` có chứa mọi từ của `query` (bỏ dấu), theo thứ tự bất kỳ: "giap ao" tìm ra "Áo Giáp". */
export function matchesFolded(text: string, query: string): boolean {
  const q = fold(query)
  if (!q) return true
  const t = fold(text)
  return q.split(/\s+/).every((w) => t.includes(w))
}

/** Chữ tìm được của một lựa chọn: `searchText` nếu có (nhãn là ReactNode), không thì `label` khi là chữ hay số. */
function optionText(o?: { label?: unknown; searchText?: unknown }): string {
  if (!o) return ''
  if (typeof o.searchText === 'string') return o.searchText
  return typeof o.label === 'string' || typeof o.label === 'number' ? String(o.label) : ''
}

/**
 * Lọc lựa chọn của ô chọn antd không phân biệt dấu và hoa thường (mọi ô chọn có tìm dùng chung):
 * `<Select showSearch={searchFilter} … />`. Nhãn là ReactNode thì thêm `searchText` vào lựa chọn.
 */
export const searchFilter = {
  filterOption: (input: string, o?: { label?: unknown; searchText?: unknown }) => matchesFolded(optionText(o), input),
}

/** Tìm theo tiền tố, bỏ dấu: "nguyen" khớp "Nguyễn Văn A" (dạng tìm tên của server). */
export function startsWithFolded(text: string, query: string): boolean {
  return fold(text).startsWith(fold(query))
}
