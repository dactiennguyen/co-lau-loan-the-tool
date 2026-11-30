import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import { env } from '@/config/env'

export interface AdminSession {
  /** `session:<hash ngắn>` như trong lịch sử thao tác. */
  actor: string
  expiresAt: number | null
}

interface AuthState {
  session: AdminSession | null
  setSession: (session: AdminSession) => void
  clear: () => void
}

// Chỉ nhớ là đã đăng nhập để vẽ khung; quyền thật nằm ở cookie HttpOnly, hết hạn thì API trả 401 và store bị xoá.
export const useAuthStore = create<AuthState>()(
  persist(
    (set) => ({
      // Chế độ mẫu không có server để đăng nhập: vào thẳng bảng điều khiển.
      session: env.sample ? { actor: 'session:mau00000', expiresAt: null } : null,
      setSession: (session) => set({ session }),
      clear: () => set({ session: null }),
    }),
    { name: 'cllt.admin.auth', partialize: (state) => ({ session: state.session }) },
  ),
)
