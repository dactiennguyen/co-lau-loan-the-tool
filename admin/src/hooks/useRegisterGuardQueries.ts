import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App } from 'antd'
import { AdminRegisterGuardService } from '@/services/adminRegisterGuard.service'
import { errorMessage } from '@/lib/apiError'
import type { RegisterGuardRules, RegisterGuardSettings } from '@/types/registerGuard'

const KEY = ['admin-register-guard']

/** Đọc lại mỗi phút để số nick lập trong 1 giờ qua không đứng yên. */
export function useRegisterGuard() {
  return useQuery({ queryKey: KEY, queryFn: () => AdminRegisterGuardService.get(), refetchInterval: 60_000 })
}

export function useSaveRegisterGuard() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (rules: RegisterGuardRules) => AdminRegisterGuardService.set(rules),
    onSuccess: (s) => {
      qc.setQueryData<RegisterGuardSettings>(KEY, s)
      message.success('Đã lưu, áp dụng cho lần đăng ký sau')
    },
    onError: (e) => message.error(errorMessage(e, 'Không lưu được')),
    onSettled: () => void qc.invalidateQueries({ queryKey: ['admin-audit'] }),
  })
}
