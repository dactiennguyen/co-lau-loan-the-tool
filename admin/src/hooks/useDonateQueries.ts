import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App } from 'antd'
import { AdminConfigService } from '@/services/adminConfig.service'
import { AdminDonateService } from '@/services/adminDonate.service'
import { CONFIG_KEY } from '@/hooks/useConfigDraft'
import { errorMessage } from '@/lib/apiError'
import { useCanViewKey } from '@/hooks/usePerms'
import type { AssignRequest, DonateRules, DonationFilter } from '@/types/donate'

export const DONATIONS_KEY = 'admin-donations'

/** Danh sách giao dịch Nạp Kim; tự tải lại mỗi phút (giao dịch mới tới qua webhook). */
export function useDonations(f: DonationFilter, limit: number, offset: number) {
  return useQuery({
    queryKey: [DONATIONS_KEY, 'list', f, limit, offset],
    queryFn: () => AdminDonateService.list(f, limit, offset),
    placeholderData: keepPreviousData,
    refetchInterval: 60_000,
  })
}

export function useDonationStats(from?: number, to?: number) {
  return useQuery({
    queryKey: [DONATIONS_KEY, 'stats', from, to],
    queryFn: () => AdminDonateService.stats(from, to),
    placeholderData: keepPreviousData,
    refetchInterval: 60_000,
  })
}

/** Quà mốc tích luỹ đã gửi; tự tải lại mỗi phút như danh sách giao dịch. */
export function useDonateMilestones(limit: number, offset: number) {
  return useQuery({
    queryKey: [DONATIONS_KEY, 'milestones', limit, offset],
    queryFn: () => AdminDonateService.milestones(limit, offset),
    placeholderData: keepPreviousData,
    refetchInterval: 60_000,
  })
}

/** Cài đặt đang chạy (khoá `donate`, cùng khoá react-query với `useConfigDraft`): tính Kim mặc định khi gửi tay. */
export function useDonateRules() {
  const can = useCanViewKey('donate')
  return useQuery({
    queryKey: [CONFIG_KEY, 'donate'],
    queryFn: () => AdminConfigService.get<DonateRules>('donate'),
    enabled: can,
    select: (d) => d.value,
  })
}

/** Gửi quà, gửi lại, bỏ qua: xong thì tải lại danh sách, thống kê và lịch sử thao tác. */
export function useDonationActions() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  const done = (text: string) => message.success(text)
  const fail = (e: unknown) => message.error(errorMessage(e, 'Không thực hiện được'))
  // Tải lại cả khi lỗi: gửi thư lỗi thì dòng đã sang `failed`, hai người cùng thao tác thì 409.
  const settled = () => {
    void qc.invalidateQueries({ queryKey: [DONATIONS_KEY] })
    void qc.invalidateQueries({ queryKey: ['admin-audit'] })
  }
  const assign = useMutation({
    mutationFn: ({ id, body }: { id: number; body: AssignRequest }) => AdminDonateService.assign(id, body),
    onSuccess: (d) =>
      done(d.status === 'credited' ? `Đã gửi quà cho ${d.username}` : `Giao dịch ${d.txId}: ${d.statusName}`),
    onError: fail,
    onSettled: settled,
  })
  const retry = useMutation({
    mutationFn: (id: number) => AdminDonateService.retry(id),
    onSuccess: (d) =>
      done(d.status === 'credited' ? `Đã gửi lại quà cho ${d.username}` : `Giao dịch ${d.txId}: ${d.statusName}`),
    onError: fail,
    onSettled: settled,
  })
  const ignore = useMutation({
    mutationFn: ({ id, note }: { id: number; note?: string }) => AdminDonateService.ignore(id, note),
    onSuccess: (d) => done(`Đã bỏ qua giao dịch ${d.txId}`),
    onError: fail,
    onSettled: settled,
  })
  return { assign, retry, ignore }
}

/** Khoá webhook SieuThiCode đang dùng. */
export function useWebhookKey() {
  return useQuery({ queryKey: [DONATIONS_KEY, 'webhook-key'], queryFn: () => AdminDonateService.webhookKey() })
}

/** Đặt hay xoá khoá webhook: xong thì tải lại trạng thái, danh sách (cờ webhook) và lịch sử thao tác. */
export function useSetWebhookKey() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (secret: string | null) => AdminDonateService.setWebhookKey(secret),
    onSuccess: (k, secret) =>
      message.success(secret ? 'Đã lưu khoá webhook, có hiệu lực ngay' : k.active ? 'Đã xoá khoá, về khoá của biến môi trường' : 'Đã xoá khoá, webhook tắt'),
    onError: (e) => message.error(errorMessage(e, 'Không lưu được khoá')),
    onSettled: () => {
      void qc.invalidateQueries({ queryKey: [DONATIONS_KEY] })
      void qc.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
}
