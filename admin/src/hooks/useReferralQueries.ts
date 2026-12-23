import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { App } from 'antd'
import { errorMessage } from '@/lib/apiError'
import { AdminReferralService } from '@/services/adminReferral.service'

const REFERRALS_KEY = 'admin-referrals'

export function useReferrals(search: string | undefined, limit: number, offset: number) {
  return useQuery({
    queryKey: [REFERRALS_KEY, 'list', search, limit, offset],
    queryFn: () => AdminReferralService.list(search, limit, offset),
    placeholderData: keepPreviousData,
  })
}

export function useReferralStats() {
  return useQuery({ queryKey: [REFERRALS_KEY, 'stats'], queryFn: () => AdminReferralService.stats() })
}

export function useRemoveReferral() {
  const qc = useQueryClient()
  const { message } = App.useApp()
  return useMutation({
    mutationFn: (inviteeId: number) => AdminReferralService.remove(inviteeId),
    onSuccess: () => message.success('Đã gỡ'),
    onError: (e) => message.error(errorMessage(e, 'Không gỡ được')),
    onSettled: () => {
      void qc.invalidateQueries({ queryKey: [REFERRALS_KEY] })
      void qc.invalidateQueries({ queryKey: ['admin-audit'] })
    },
  })
}
