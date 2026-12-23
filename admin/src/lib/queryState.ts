// Trang chi tiết đọc một bản ghi qua useQuery: lỗi khi đã có dữ liệu cũ (làm mới thất bại) không được thay cả trang bằng "không có".

/** Trang hiện gì: `missing` = chưa có dữ liệu (lỗi hay không có), `stale` = có dữ liệu cũ kèm cảnh báo lỗi, `ok` = dữ liệu. */
export type DetailView = 'missing' | 'stale' | 'ok'

export function detailView(data: unknown, error: unknown): DetailView {
  if (data === undefined || data === null) return 'missing'
  return error ? 'stale' : 'ok'
}
