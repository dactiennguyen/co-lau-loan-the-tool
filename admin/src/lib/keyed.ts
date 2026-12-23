/** Dòng của bảng sửa được không có mã riêng: gắn `_key` theo vị trí (antd bỏ `index` trong `rowKey`). Chỉ để hiển thị, không gửi đi. */
export type Keyed<T> = T & { _key: string }

export const keyed = <T extends object>(rows: T[], prefix = ''): Keyed<T>[] => rows.map((r, i) => ({ ...r, _key: `${prefix}${i}` }))
