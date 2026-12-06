/**
 * Chữ để tìm không phân biệt dấu và hoa thường: "Áo Giáp" → "ao giap", "Đá" → "da". Ô chọn món, chọn quái dùng chung
 * (test: src/lib/rebalance.test.ts).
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
