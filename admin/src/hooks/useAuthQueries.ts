import { useMutation } from '@tanstack/react-query'
import { AdminAuthService } from '@/services/adminAuth.service'

export function useAdminLogin() {
  return useMutation({
    mutationFn: async (token: string) => {
      await AdminAuthService.login(token)
      return AdminAuthService.session()
    },
  })
}

export function useAdminLogout() {
  return useMutation({ mutationFn: () => AdminAuthService.logout() })
}
