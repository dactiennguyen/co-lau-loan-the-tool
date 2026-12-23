import axios, { type AxiosInstance, type InternalAxiosRequestConfig } from 'axios'
import { env } from '@/config/env'
import { toApiError } from '@/lib/apiError'
import type { ApiResponse, TokenInfo } from '@/types'

declare module 'axios' {
  export interface AxiosRequestConfig {
    /** Không gắn access token, không tự làm mới khi 401 (đăng nhập, làm mới, đăng xuất). */
    skipAuth?: boolean
    /** Đã gửi lại một lần sau khi làm mới token. */
    retried?: boolean
  }
}

let onUnauthorized: (() => void) | null = null

export function setOnUnauthorized(handler: (() => void) | null): void {
  onUnauthorized = handler
}

let onForbidden: (() => void) | null = null

/** 403 `forbidden`: quyền vừa đổi (hay giao diện lệch server) — main.tsx đọc lại `/auth/me`. */
export function setOnForbidden(handler: (() => void) | null): void {
  onForbidden = handler
}

// Access token (JWT, 15 phút) chỉ nằm trong bộ nhớ của tab, không vào localStorage. Refresh token là cookie HttpOnly do
// server đặt (Path=/api/v1/admin/auth): tải lại trang thì lấy access token mới bằng POST /auth/refresh.
let access: { token: string; expiresAt: number } | null = null

export function setAccessToken(t: TokenInfo): void {
  access = { token: t.accessToken, expiresAt: t.expiresAt }
}

export function clearAccessToken(): void {
  access = null
}

const http: AxiosInstance = axios.create({
  baseURL: env.apiUrl,
  timeout: env.apiTimeout,
  withCredentials: true,
  headers: { 'Content-Type': 'application/json' },
})

// Một lần làm mới cho mọi request đang chờ (nhiều request 401 cùng lúc chỉ gọi /auth/refresh một lần).
let refreshing: Promise<boolean> | null = null

function refresh(): Promise<boolean> {
  refreshing ??= http
    .post<TokenInfo>('/auth/refresh', null, { skipAuth: true })
    .then(({ data }) => {
      setAccessToken(data)
      return true
    })
    .catch(() => {
      clearAccessToken()
      return false
    })
    .finally(() => {
      refreshing = null
    })
  return refreshing
}

/** Còn dưới chừng này thì làm mới trước khi gửi. */
const EARLY_MS = 30_000

http.interceptors.request.use(async (config) => {
  if (config.skipAuth || env.sample) return config
  // Làm mới không được thì vẫn gửi (server trả 401) nhưng không làm mới lần nữa.
  if ((!access || access.expiresAt - Date.now() < EARLY_MS) && !(await refresh())) config.retried = true
  if (access) config.headers.set('Authorization', `Bearer ${access.token}`)
  return config
})

if (env.sample) {
  http.defaults.adapter = async (config: InternalAxiosRequestConfig) => {
    const { sampleFetch } = await import('./sample')
    const url = http.getUri(config).replace(/^.*\/api\/v1\/admin/, '')
    const body = typeof config.data === 'string' && config.data ? JSON.parse(config.data) : config.data
    const data = await sampleFetch((config.method ?? 'get').toUpperCase(), url, body)
    const envelope: ApiResponse<unknown> = {
      success: true,
      status: 200,
      traceId: 'mau',
      timestamp: new Date().toISOString(),
      path: env.apiUrl + url,
      data,
    }
    return { data: envelope, status: 200, statusText: 'OK', headers: {}, config }
  }
}

// Server bọc mọi response `{success, status, traceId, timestamp, path, data}` như ola; services chỉ nhận `data`.
http.interceptors.response.use(
  (response) => {
    const body = response.data as ApiResponse<unknown> | undefined
    if (body && typeof body === 'object' && 'success' in body) {
      response.data = body.data
    }
    return response
  },
  async (error) => {
    const apiError = toApiError(error)
    const config = error.config as InternalAxiosRequestConfig | undefined
    if (apiError.status === 401 && config && !config.skipAuth) {
      // Access token hết hạn hay bị thu hồi: làm mới một lần rồi gửi lại; refresh token cũng hết thì về trang đăng nhập.
      if (!config.retried && (await refresh())) {
        config.retried = true
        return http(config)
      }
      onUnauthorized?.()
    }
    if (apiError.status === 403) onForbidden?.()
    return Promise.reject(apiError)
  },
)

export default http
