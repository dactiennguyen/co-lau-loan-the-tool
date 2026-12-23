import { useMutation } from '@tanstack/react-query'
import { AdminAuthService } from '@/services/adminAuth.service'

export function useAdminLogin() {
  return useMutation({
    mutationFn: ({ username, password }: { username: string; password: string }) =>
      AdminAuthService.login(username, password),
  })
}

export function useAdminLogout() {
  return useMutation({ mutationFn: () => AdminAuthService.logout() })
}
