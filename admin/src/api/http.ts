import axios, { type AxiosInstance, type InternalAxiosRequestConfig } from 'axios'
import { env } from '@/config/env'
import { toApiError } from '@/lib/apiError'
import type { ApiResponse } from '@/types'

declare module 'axios' {
  export interface AxiosRequestConfig {
    /** Không gọi `onUnauthorized` khi 401 (đăng nhập sai token). */
    skipAuth?: boolean
  }
}

let onUnauthorized: (() => void) | null = null

export function setOnUnauthorized(handler: (() => void) | null): void {
  onUnauthorized = handler
}

// Phiên là cookie HttpOnly do server đặt (POST /auth/login); trình duyệt không giữ token.
const http: AxiosInstance = axios.create({
  baseURL: env.apiUrl,
  timeout: env.apiTimeout,
  withCredentials: true,
  headers: { 'Content-Type': 'application/json' },
})

// Chống CSRF: server đòi X-Admin: 1 cho mọi request ghi đi bằng cookie.
http.interceptors.request.use((config) => {
  if ((config.method ?? 'get').toLowerCase() !== 'get') {
    config.headers.set('X-Admin', '1')
  }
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
  (error) => {
    const apiError = toApiError(error)
    if (apiError.status === 401 && !error.config?.skipAuth) {
      onUnauthorized?.()
    }
    return Promise.reject(apiError)
  },
)

export default http
