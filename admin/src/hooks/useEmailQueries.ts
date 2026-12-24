import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App } from 'antd'
import { AdminEmailService } from '@/services/adminEmail.service'
import { errorMessage } from '@/lib/apiError'
import type { EmailSettings, EmailSettingsRequest, MailProvider } from '@/types/email'

export const EMAIL_KEY = ['admin-email-settings']

/** Cấu hình gửi email đang dùng (không có key). Đọc lại mỗi phút để thấy dịch vụ vừa lỗi, hết bị xếp sau. */
export function useEmailSettings() {
  return useQuery({ queryKey: EMAIL_KEY, queryFn: () => AdminEmailService.get(), refetchInterval: 60_000 })
}

/** Lưu cấu hình (hay xoá key): xong thì thay bản đang hiện bằng bản server trả, tải lại lịch sử thao tác. */
export function useSaveEmailSettings() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (body: EmailSettingsRequest) => AdminEmailService.set(body),
    onSuccess: (s, body) => {
      qc.setQueryData<EmailSettings>(EMAIL_KEY, s)
      const cleared = body.providers?.find((p) => p.apiKey === '')
      const name = cleared && s.providers.find((p) => p.provider === cleared.provider)?.name
      message.success(name ? `Đã xoá key ${name}` : s.active ? 'Đã lưu, gửi thư đang chạy' : 'Đã lưu, gửi thư đang tắt')
    },
    onError: (e) => message.error(errorMessage(e, 'Không lưu được')),
    onSettled: () => {
      void qc.invalidateQueries({ queryKey: EMAIL_KEY })
      void qc.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
}

/**
 * Gửi thư thử qua một dịch vụ (`provider` null: đi như thư thật); lỗi (kèm lời dịch vụ ở `details.reply`) để trang hiện,
 * không bật thông báo. Xong thì đọc lại cấu hình: lần thử hỏng làm dịch vụ đó bị xếp sau.
 */
export function useSendTestEmail() {
  const qc = useQueryClient()
  return useMutation({
    mutationFn: (v: { to: string; provider: MailProvider | null }) => AdminEmailService.test(v.to, v.provider),
    onSettled: () => {
      void qc.invalidateQueries({ queryKey: EMAIL_KEY })
      void qc.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
}
