/**
 * JSON với tên ô xếp theo thứ tự cố định: hai giá trị chỉ khác thứ tự ô thì ra cùng một chuỗi. Bỏ một ô rồi nhập lại đúng số
 * cũ là ô đó xuống cuối, so bằng `JSON.stringify` thì trang báo còn nháp dù không đổi gì. Thứ tự trong mảng vẫn tính.
 */
export function stableJson(v: unknown): string {
  return JSON.stringify(v, (_, x: unknown) =>
    x && typeof x === 'object' && !Array.isArray(x)
      ? Object.fromEntries(Object.entries(x).sort(([a], [b]) => (a < b ? -1 : a > b ? 1 : 0)))
      : x,
  )
}

/** Hai giá trị cấu hình như nhau, không kể thứ tự ô; ô `undefined` như không có. */
export const sameValue = (a: unknown, b: unknown) => stableJson(a) === stableJson(b)
