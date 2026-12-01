import { create } from 'zustand'
import { persist } from 'zustand/middleware'
import { env } from '@/config/env'

export interface AdminSession {
  /** Tên đăng nhập của admin (như `actor` trong lịch sử thao tác). */
  username: string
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
      session: env.sample ? { username: 'quantri', expiresAt: null } : null,
      setSession: (session) => set({ session }),
      clear: () => set({ session: null }),
    }),
    {
      // v2: phiên gắn tên đăng nhập (trước là token chung); bản cũ trong trình duyệt bị bỏ, đăng nhập lại.
      name: 'cllt.admin.auth.v2',
      partialize: (state) => ({ session: state.session }),
    },
  ),
)
