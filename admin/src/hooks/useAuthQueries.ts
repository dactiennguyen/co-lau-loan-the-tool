import { useMutation } from '@tanstack/react-query'
import { AdminAuthService } from '@/services/adminAuth.service'

export function useAdminLogin() {
  return useMutation({
    mutationFn: async ({ username, password }: { username: string; password: string }) => {
      await AdminAuthService.login(username, password)
      return AdminAuthService.session()
    },
  })
}

export function useAdminLogout() {
  return useMutation({ mutationFn: () => AdminAuthService.logout() })
}
