// Bản sửa cấu hình đã lưu mà server không áp dụng được lúc khởi động (`invalid` của GET /config): server đang chạy giá trị
// mặc định của world.toml cho các mục đó. Băng đỏ trên mọi trang (components/config/InvalidConfigBanner.tsx) liệt kê từng
// mục kèm đường tới màn sửa.

/** Phần của `ConfigInfo` mà băng cần. */
export interface InvalidConfigSource {
  key: string
  label: string
  invalid: string[] | null
}

export interface InvalidConfigItem {
  key: string
  label: string
  /** Màn sửa mục này; khoá server có mà trang quản trị chưa có màn thì không có (dẫn về Tổng quan cấu hình). */
  path?: string
  problems: string[]
}

/** Trang Tổng quan cấu hình: nơi tới khi một khoá chưa có màn riêng. */
export const CONFIG_OVERVIEW_PATH = '/config'

/** Các mục có bản sửa lỗi, theo thứ tự server trả; `pathOf` cho đường tới màn sửa của một khoá (config/pages.ts). */
export function invalidConfigItems(
  list: readonly InvalidConfigSource[] | undefined,
  pathOf: (key: string) => string | undefined,
): InvalidConfigItem[] {
  return (list ?? [])
    .filter((c) => c.invalid != null)
    .map((c) => ({ key: c.key, label: c.label, path: pathOf(c.key), problems: c.invalid ?? [] }))
}

/** Dòng đầu của băng. */
export function invalidConfigTitle(count: number): string {
  return `Server đang chạy giá trị mặc định của world.toml cho ${count} mục cấu hình: bản sửa đã lưu của các mục này không còn hợp lệ nên bị bỏ qua lúc khởi động`
}

/** Lỗi của một mục, gọn trong băng: vài lỗi đầu, còn lại ghi số. */
export function invalidConfigProblems(problems: readonly string[], max = 2): string {
  if (!problems.length) return 'không rõ lỗi'
  const shown = problems.slice(0, max).join('; ')
  return problems.length > max ? `${shown}; và ${problems.length - max} lỗi khác` : shown
}
