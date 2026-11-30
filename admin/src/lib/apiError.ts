import axios from 'axios'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

export function errorMessage(error: unknown, fallback: string): string {
  return error instanceof ApiError ? error.message : fallback
}

/** Lỗi của game-server: `{success: false, status, traceId, …, error: "câu tiếng Việt"}`. */
export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error
  if (axios.isAxiosError<{ error?: string }>(error)) {
    const status = error.response?.status ?? 0
    const message =
      error.response?.data?.error ||
      (status === 0 ? 'Không kết nối được game-server' : error.message) ||
      'Lỗi mạng'
    return new ApiError(status, message)
  }
  return new ApiError(0, error instanceof Error ? error.message : 'Lỗi không rõ')
}
