import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App } from 'antd'
import { AdminEmailVerifyService } from '@/services/adminEmailVerify.service'
import { errorMessage } from '@/lib/apiError'
import { sameRules, verifyProblem } from '@/lib/emailVerify'
import type { AccountVerify, EmailVerifyRules, EmailVerifySettings } from '@/types/emailVerify'

const SETTINGS_KEY = ['admin-email-verify']
/** Server trả tên chữ thường: gõ hoa hay thường cùng một bản lưu. */
const accountKey = (username: string) => ['admin-account-verify', username.trim().toLowerCase()]

export function useEmailVerify() {
  return useQuery({ queryKey: SETTINGS_KEY, queryFn: () => AdminEmailVerifyService.get() })
}

export function useSaveEmailVerify() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (rules: EmailVerifyRules) => AdminEmailVerifyService.set(rules),
    onSuccess: (s) => {
      qc.setQueryData<EmailVerifySettings>(SETTINGS_KEY, s)
      message.success(s.active ? 'Đã lưu, đang hỏi xác minh lúc đăng nhập' : 'Đã lưu, xác minh đang tắt')
    },
    onError: (e) => message.error(errorMessage(e, 'Không lưu được')),
    onSettled: () => void qc.invalidateQueries({ queryKey: ['admin-audit'] }),
  })
}

/**
 * Bản nháp luật xác minh Gmail. Hai tab sửa chung bảng luật này: tab Đăng nhập sửa công tắc và Chỉ nhắc / Bắt buộc, tab
 * Xác minh Gmail sửa các giới hạn. Nháp chỉ giữ các ô đã đổi nên lưu ở tab này không ghi đè ô vừa lưu ở tab kia. Không tự
 * hỏi khi rời trang: tab gọi `useLeaveGuard` một lần cho mọi nháp của mình.
 */
export function useVerifyDraft() {
  const q = useEmailVerify()
  const save = useSaveEmailVerify()
  const s = q.data
  const [patch, setPatch] = useState<Partial<EmailVerifyRules>>({})
  const rules = s ? { ...s.rules, ...patch } : undefined
  return {
    error: q.error,
    s,
    rules,
    dirty: !!s && !!rules && !sameRules(rules, s.rules),
    problem: s && rules ? verifyProblem(rules, s) : null,
    saving: save.isPending,
    change: (p: Partial<EmailVerifyRules>) => setPatch((old) => ({ ...old, ...p })),
    reset: () => setPatch({}),
    submit: () => rules && save.mutate(rules, { onSuccess: () => setPatch({}) }),
  }
}

/** Gmail đầy đủ và dấu xác minh của một tài khoản; `username` null (chưa tra, hay thiếu quyền Lệnh) thì không gọi. */
export function useAccountVerify(username: string | null) {
  return useQuery({
    queryKey: accountKey(username ?? ''),
    queryFn: () => AdminEmailVerifyService.account(username as string),
    enabled: !!username,
    retry: false,
  })
}

export function useMarkVerified() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (v: { username: string; verified: boolean }) => AdminEmailVerifyService.mark(v.username, v.verified),
    onSuccess: (a, v) => {
      qc.setQueryData<AccountVerify>(accountKey(v.username), a)
      message.success(v.verified ? `Đã xác minh ${a.username}` : `${a.username} trở lại chưa xác minh`)
    },
    onError: (e) => message.error(errorMessage(e, 'Không đổi được')),
    onSettled: () => {
      void qc.invalidateQueries({ queryKey: SETTINGS_KEY })
      void qc.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
}

/** Lỗi (Gmail sai, đã dùng) để hộp đổi Gmail hiện, không bật thông báo. */
export function useChangeEmail() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (v: { username: string; email: string }) => AdminEmailVerifyService.changeEmail(v.username, v.email),
    onSuccess: (a, v) => {
      qc.setQueryData<AccountVerify>(accountKey(v.username), a)
      message.success(`Đã đổi Gmail của ${a.username}`)
    },
    onSettled: () => {
      void qc.invalidateQueries({ queryKey: SETTINGS_KEY })
      void qc.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
}
