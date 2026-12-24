import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App } from 'antd'
import { AdminRegisterGuardService } from '@/services/adminRegisterGuard.service'
import { useLeaveGuard } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { guardProblem, sameGuardRules } from '@/lib/registerGuard'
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
      message.success('Đã lưu, áp dụng cho lần đăng ký, đăng nhập sau')
    },
    onError: (e) => message.error(errorMessage(e, 'Không lưu được')),
    onSettled: () => void qc.invalidateQueries({ queryKey: ['admin-audit'] }),
  })
}

/**
 * Bản nháp của một tab (Đăng ký, Đăng nhập): hai tab sửa chung một bảng luật, mỗi tab vài ô. Nháp chỉ giữ các ô đã đổi,
 * nên lưu ở tab này không ghi đè ô vừa lưu ở tab kia. `alsoDirty`: tab còn bản nháp khác (tab Đăng nhập có thêm nháp xác
 * minh Gmail) thì truyền vào, vì router chỉ hỏi một lần khi rời trang.
 */
export function useGuardDraft(alsoDirty = false) {
  const q = useRegisterGuard()
  const save = useSaveRegisterGuard()
  const s = q.data
  const [patch, setPatch] = useState<Partial<RegisterGuardRules>>({})
  const rules = s ? { ...s.rules, ...patch } : undefined
  const dirty = !!s && !!rules && !sameGuardRules(rules, s.rules)
  useLeaveGuard(dirty || alsoDirty)
  return {
    error: q.error,
    s,
    rules,
    dirty,
    problem: s && rules ? guardProblem(rules, s) : null,
    saving: save.isPending,
    change: (p: Partial<RegisterGuardRules>) => setPatch((old) => ({ ...old, ...p })),
    reset: () => setPatch({}),
    submit: () => rules && save.mutate(rules, { onSuccess: () => setPatch({}) }),
  }
}

export type GuardDraft = ReturnType<typeof useGuardDraft>
