import axios from 'axios'

export class ApiError extends Error {
  readonly status: number
  /** `details` của envelope lỗi (ví dụ `{problems: [...]}` khi bản sửa cấu hình không qua kiểm tra). */
  readonly details?: { problems?: string[]; need?: string[] } & Record<string, unknown>
  /** `code` của envelope lỗi (`forbidden`, `conflict`…: bảng mã ở docs/rules/admin.md#lỗi). */
  readonly code?: string

  constructor(status: number, message: string, details?: ApiError['details'], code?: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.details = details
    this.code = code
  }
}

/** 403 `forbidden`: tài khoản không có quyền cho lệnh này. */
export function isForbidden(error: unknown): boolean {
  return error instanceof ApiError && (error.code === 'forbidden' || error.status === 403)
}

/** Các lỗi kiểm tra trong `details.problems`, nếu có. */
export function errorProblems(error: unknown): string[] {
  return error instanceof ApiError ? (error.details?.problems ?? []) : []
}

export function errorMessage(error: unknown, fallback: string): string {
  return error instanceof ApiError ? error.message : fallback
}

/** Lỗi của game-server: `{success: false, status, traceId, …, error: "câu tiếng Việt"}`. */
export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error
  if (axios.isAxiosError<{ error?: string; code?: string; details?: ApiError['details'] }>(error)) {
    const status = error.response?.status ?? 0
    const message =
      error.response?.data?.error ||
      (status === 0 ? 'Không kết nối được game-server' : error.message) ||
      'Lỗi mạng'
    return new ApiError(status, message, error.response?.data?.details, error.response?.data?.code)
  }
  return new ApiError(0, error instanceof Error ? error.message : 'Lỗi không rõ')
}
