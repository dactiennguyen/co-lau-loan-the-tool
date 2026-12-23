import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App } from 'antd'
import { AdminEmailService } from '@/services/adminEmail.service'
import { errorMessage } from '@/lib/apiError'
import type { EmailSettings, EmailSettingsRequest } from '@/types/email'

export const EMAIL_KEY = ['admin-email-settings']

/** Cấu hình gửi email đang dùng (không có key). */
export function useEmailSettings() {
  return useQuery({ queryKey: EMAIL_KEY, queryFn: () => AdminEmailService.get() })
}

/** Lưu cấu hình (hay xoá key): xong thì thay bản đang hiện bằng bản server trả, tải lại lịch sử thao tác. */
export function useSaveEmailSettings() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (body: EmailSettingsRequest) => AdminEmailService.set(body),
    onSuccess: (s, body) => {
      qc.setQueryData<EmailSettings>(EMAIL_KEY, s)
      message.success(
        body.apiKey === ''
          ? 'Đã xoá key Resend'
          : s.active
            ? 'Đã lưu, quên mật khẩu đang chạy'
            : 'Đã lưu, quên mật khẩu đang tắt',
      )
    },
    onError: (e) => message.error(errorMessage(e, 'Không lưu được')),
    onSettled: () => {
      void qc.invalidateQueries({ queryKey: EMAIL_KEY })
      void qc.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
}

/** Gửi thư thử; lỗi (kèm lời Resend ở `details.resend`) để trang hiện, không bật thông báo. */
export function useSendTestEmail() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (to: string) => AdminEmailService.test(to),
    onSuccess: (r) => message.success(`Đã gửi thư thử tới ${r.to}`),
    onSettled: () => void qc.invalidateQueries({ queryKey: ['admin-audit'] }),
  })
}
