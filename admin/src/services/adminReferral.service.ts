import http from '@/api/http'
import type { ReferralsPage, ReferralStats } from '@/types/referral'

/** Mã giới thiệu (docs/rules/referral.md#trang-quản-trị). Tỉ lệ, điều kiện là khoá cấu hình `referral`. */
export const AdminReferralService = {
  async list(search: string | undefined, limit: number, offset: number): Promise<ReferralsPage> {
    const { data } = await http.get<ReferralsPage>('/referrals', { params: { search: search || undefined, limit, offset } })
    return data
  },
  async stats(): Promise<ReferralStats> {
    const { data } = await http.get<ReferralStats>('/referrals/stats')
    return data
  },
  /** Gỡ người giới thiệu của một nhân vật (Kinh tế (Sửa)). */
  async remove(inviteeId: number): Promise<void> {
    await http.delete(`/referrals/${inviteeId}`)
  },
}
