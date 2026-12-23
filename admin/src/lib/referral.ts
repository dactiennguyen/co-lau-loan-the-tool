// Mã giới thiệu (khoá `referral`): các hàm thuần. Giới hạn và phép tính chép theo server (`core::referral`).
import type { ReferralRules } from '@/types/referral'

export const REFERRAL_PERCENT_MAX = 100
export const REFERRAL_DAYS_MAX = 3_650
export const REFERRAL_CAP_MAX = 1_000_000_000

const LIMITS = { percent: REFERRAL_PERCENT_MAX, invitee_percent: REFERRAL_PERCENT_MAX, days: REFERRAL_DAYS_MAX, entry_days: REFERRAL_DAYS_MAX, cap: REFERRAL_CAP_MAX } as const

/** Danh sách lỗi như `problems` của server (dữ liệu mẫu). */
export function referralProblems(r: ReferralRules): string[] {
  return (Object.keys(LIMITS) as (keyof typeof LIMITS)[])
    .filter((k) => !Number.isInteger(r[k]) || r[k] < 0 || r[k] > LIMITS[k])
    .map((k) => `referral: ${k} tối đa ${LIMITS[k]}`)
}

/** Một lần donate `amount` đồng ra Kim gốc và Kim thưởng mỗi bên, làm tròn xuống, khi người giới thiệu chưa nhận gì từ người này. */
export function referralReward(r: ReferralRules, amount: number, kimPerThousand: number): { base: number; inviter: number; invitee: number } {
  const base = Math.floor((amount * kimPerThousand) / 1000)
  const inviter = Math.floor((base * r.percent) / 100)
  return { base, inviter: r.cap ? Math.min(inviter, r.cap) : inviter, invitee: Math.floor((base * r.invitee_percent) / 100) }
}

/** ID hiện trong game (`characters::code`). */
export const characterCode = (id: number) => 100_000_000 + id
