// Ủng hộ (docs/rules/donate.md): các hàm thuần chép theo server (`game_core::donate`), để trang Donate tính trước Ken và
// kiểm mẫu nội dung ngay khi gõ. Server mới là chốt chặn thật: Áp dụng cấu hình, Gửi quà đều kiểm lại.
import type { DonateRules, MilestoneTier, Promo } from '@/types/donate'

/** Chỗ tên tài khoản trong mẫu nội dung chuyển khoản (`USERNAME_SLOT`). */
export const USERNAME_SLOT = '{username}'
/** Giới hạn của server (`core::donate::config`, `core::donate`). */
export const AMOUNT_MAX = 1_000_000_000
export const BONUS_PERCENT_MAX = 1_000
export const LUONG_PER_THOUSAND_MAX = 1_000_000
export const PRESETS_MAX = 12
export const BONUS_TIERS_MAX = 20
export const TEXT_MAX = 100
export const ACCOUNT_NUMBER_MAX = 19
/** Ken một thư cảm ơn, tối đa (`LUONG_MAIL_MAX`). */
export const LUONG_MAIL_MAX = 1_000_000_000
/** Ghi chú của quản trị viên, tối đa (`NOTE_MAX`). */
export const NOTE_MAX = 255
/** Đợt khuyến mại và mốc tích luỹ (`core::donate::config`). */
export const PROMOS_MAX = 50
export const PROMO_NAME_MAX = 60
export const MILESTONES_MAX = 30
export const MILESTONE_ITEMS_MAX = 20
export const MILESTONE_AMOUNT_MAX = 1_000_000_000_000
/** Tên mẫu cho ví dụ nội dung chuyển khoản. */
export const SAMPLE_USERNAME = 'tieuho_99'

export interface Quote {
  luong: number
  bonusPercent: number
  /** Đợt khuyến mại cho `bonusPercent`; `null` khi bậc thưởng cao hơn hay bằng. */
  promo: string | null
}

/** Đợt đang chạy lúc `at` (`Promo::active`): `start ≤ at < end`. */
export const promoActive = (p: Promo, at: number) => p.start <= at && at < p.end

/** Đợt chưa tới, đang chạy hay đã hết lúc `now`. */
export function promoState(p: Promo, now: number): 'upcoming' | 'running' | 'ended' {
  if (now < p.start) return 'upcoming'
  return now < p.end ? 'running' : 'ended'
}

/**
 * `amount` đồng tới lúc `at` ra Ken như `donate::quote`: `luong_per_thousand` mỗi 1.000 đồng (làm tròn xuống), cộng `percent`%
 * của mức cao hơn giữa bậc thưởng cao nhất đạt được và đợt khuyến mại cao nhất đang chạy (không cộng dồn; bằng nhau tính là
 * bậc), làm tròn xuống, tối đa `LUONG_MAIL_MAX`. `at` bỏ trống thì không xét đợt. `used(i)`: tài khoản đã ủng hộ trong đợt
 * `first_only` thứ `i`. Số đủ nhỏ để không tràn số JS (≤ 10^15).
 */
export function quote(
  r: Pick<DonateRules, 'luong_per_thousand' | 'bonus' | 'promos'>,
  amount: number,
  at?: number,
  used: (i: number) => boolean = () => false,
): Quote {
  const base = Math.floor((amount * r.luong_per_thousand) / 1000)
  let tier: { min_amount: number; percent: number } | undefined
  for (const t of r.bonus) if (amount >= t.min_amount && (!tier || t.min_amount > tier.min_amount)) tier = t
  const tierPercent = tier?.percent ?? 0
  let best: Promo | undefined
  if (at !== undefined)
    (r.promos ?? []).forEach((p, i) => {
      if (promoActive(p, at) && !(p.first_only && used(i)) && (!best || p.percent > best.percent)) best = p
    })
  const [bonusPercent, promo] = best && best.percent > tierPercent ? [best.percent, best.name] : [tierPercent, null]
  const total = base + Math.floor((base * bonusPercent) / 100)
  return { luong: Math.min(total, LUONG_MAIL_MAX), bonusPercent, promo }
}

/** Mốc vượt qua khi tổng trong kỳ đi từ `before` lên `after` (`before < amount ≤ after`), mốc nhỏ trước (`donate::crossed`). */
export function crossed(tiers: MilestoneTier[], before: number, after: number): MilestoneTier[] {
  return tiers.filter((t) => before < t.amount && t.amount <= after).sort((a, b) => a.amount - b.amount)
}

/** Các từ chữ thường không dấu `[a-z0-9_]` (như `memo::words`): bỏ dấu, `đ` → `d`, ký tự khác là chỗ ngắt. */
export function words(s: string): string[] {
  const out: string[] = []
  let cur = ''
  for (const ch of s.normalize('NFD')) {
    if (/\p{M}/u.test(ch)) continue
    const c = ch === 'đ' || ch === 'Đ' ? 'd' : ch.toLowerCase()
    if (/^[a-z0-9_]$/.test(c)) cur += c
    else if (cur) {
      out.push(cur)
      cur = ''
    }
  }
  if (cur) out.push(cur)
  return out
}

/** Lỗi của mẫu nội dung (như `memo::Template::parse`), `null` khi dùng được. */
export function memoProblem(template: string): string | null {
  const parts = template.split(USERNAME_SLOT)
  if (parts.length !== 2) return `Cần đúng một ${USERNAME_SLOT}`
  const letters = words(parts[0])
    .join('')
    .replace(/[^a-z0-9]/g, '').length
  if (letters < 2) return `Cần ít nhất 2 chữ hay số đứng trước ${USERNAME_SLOT} (ví dụ "AHLT ${USERNAME_SLOT}")`
  if (/^[\p{L}\p{N}_]/u.test(parts[1])) return `Không để chữ dính ngay sau ${USERNAME_SLOT} (tên đọc ra sẽ sai)`
  if ([...template].length > TEXT_MAX) return `Dài tối đa ${TEXT_MAX} ký tự`
  return null
}

/** Nội dung chuyển khoản của `username` theo mẫu (`memo::fill`). */
export function fillMemo(template: string, username: string): string {
  return template.split(USERNAME_SLOT).join(username)
}

/** Tên chủ tài khoản như ngân hàng ghi: in hoa, bỏ dấu (`Nguyễn Văn Á` → `NGUYEN VAN A`). */
export function bankName(s: string): string {
  return s
    .normalize('NFD')
    .replace(/\p{M}/gu, '')
    .replace(/[đĐ]/g, 'D')
    .toUpperCase()
}

/** Tiền Việt: `50.000 đ`. */
export function vnd(v: number): string {
  return `${v.toLocaleString('vi-VN')} đ`
}

/** Tab của Donate › Cài đặt mà một lỗi cấu hình thuộc về. */
export type DonateTab = 'receive' | 'web' | 'ken' | 'milestones'

/**
 * Lỗi của cấu hình như `donate::config::problems`, theo tab (để báo ngay trên trang; Kiểm tra trên server vẫn chạy, kể cả
 * mã vật phẩm của quà mốc).
 */
export function tabProblems(r: DonateRules): Record<DonateTab, string[]> {
  const out: Record<DonateTab, string[]> = { receive: [], web: [], ken: [], milestones: [] }
  const b = r.bank
  if ([...b.name].length > TEXT_MAX) out.receive.push(`Tên ngân hàng dài tối đa ${TEXT_MAX} ký tự`)
  if ([...b.account_name].length > TEXT_MAX) out.receive.push(`Chủ tài khoản dài tối đa ${TEXT_MAX} ký tự`)
  if (b.bin && !/^\d{6}$/.test(b.bin)) out.receive.push('Mã BIN là 6 chữ số (ví dụ 970422)')
  if (b.account_number && (b.account_number.length > ACCOUNT_NUMBER_MAX || !/^\d+$/.test(b.account_number)))
    out.receive.push(`Số tài khoản chỉ gồm chữ số, tối đa ${ACCOUNT_NUMBER_MAX}`)
  if (r.enabled && (!b.bin || !b.account_number)) out.receive.push('Bật ủng hộ cần chọn ngân hàng (mã BIN) và số tài khoản')
  const memo = memoProblem(r.memo_template)
  if (memo) out.web.push(`Nội dung chuyển khoản: ${memo}`)
  if (r.min_amount < 1 || r.min_amount > AMOUNT_MAX) out.web.push(`Số tiền tối thiểu cần 1–${AMOUNT_MAX.toLocaleString('vi-VN')}`)
  if (r.step_amount < 1 || r.step_amount > AMOUNT_MAX) out.web.push(`Bước số tiền cần 1–${AMOUNT_MAX.toLocaleString('vi-VN')}`)
  if (r.presets.length > PRESETS_MAX) out.web.push(`Tối đa ${PRESETS_MAX} mức gợi ý`)
  if (r.presets.some((p) => p < r.min_amount || p > AMOUNT_MAX)) out.web.push('Mỗi mức gợi ý cần từ số tiền tối thiểu trở lên')
  if (r.luong_per_thousand > LUONG_PER_THOUSAND_MAX)
    out.ken.push(`Ken mỗi 1.000 đ tối đa ${LUONG_PER_THOUSAND_MAX.toLocaleString('vi-VN')}`)
  if (r.bonus.length > BONUS_TIERS_MAX) out.ken.push(`Tối đa ${BONUS_TIERS_MAX} bậc thưởng`)
  if (r.bonus.some((t) => t.percent > BONUS_PERCENT_MAX)) out.ken.push(`Thưởng mỗi bậc tối đa ${BONUS_PERCENT_MAX}%`)
  if (r.bonus.some((t) => t.min_amount < 1 || t.min_amount > AMOUNT_MAX)) out.ken.push('Mốc của bậc thưởng cần từ 1 đ')
  const mins = r.bonus.map((t) => t.min_amount)
  if (new Set(mins).size !== mins.length) out.ken.push('Hai bậc thưởng cùng mốc tiền')
  const promos = r.promos ?? []
  if (promos.length > PROMOS_MAX) out.ken.push(`Tối đa ${PROMOS_MAX} đợt khuyến mại`)
  promos.forEach((p, i) => {
    const at = `Đợt ${i + 1}${p.name.trim() ? ` (${p.name.trim()})` : ''}`
    if (!p.name.trim() || [...p.name].length > PROMO_NAME_MAX) out.ken.push(`${at}: tên cần 1–${PROMO_NAME_MAX} ký tự`)
    if (!p.start || p.end <= p.start) out.ken.push(`${at}: giờ kết thúc phải sau giờ bắt đầu`)
    if (p.percent < 1 || p.percent > BONUS_PERCENT_MAX) out.ken.push(`${at}: thưởng cần 1–${BONUS_PERCENT_MAX}%`)
  })
  const tiers = r.milestones?.tiers ?? []
  if (tiers.length > MILESTONES_MAX) out.milestones.push(`Tối đa ${MILESTONES_MAX} mốc`)
  const amounts = tiers.map((t) => t.amount)
  if (new Set(amounts).size !== amounts.length) out.milestones.push('Hai mốc cùng số tiền')
  tiers.forEach((t) => {
    const at = `Mốc ${vnd(t.amount)}`
    if (t.amount < 1 || t.amount > MILESTONE_AMOUNT_MAX) out.milestones.push(`${at}: số tiền cần từ 1 đ`)
    if (t.luong === 0 && t.items.length === 0) out.milestones.push(`${at}: chưa có quà (Ken hay vật phẩm)`)
    if (t.luong > LUONG_MAIL_MAX) out.milestones.push(`${at}: Ken tối đa ${LUONG_MAIL_MAX.toLocaleString('vi-VN')}`)
    if (t.items.length > MILESTONE_ITEMS_MAX) out.milestones.push(`${at}: tối đa ${MILESTONE_ITEMS_MAX} món`)
    if (t.items.some(([, qty]) => qty < 1)) out.milestones.push(`${at}: số lượng vật phẩm phải lớn hơn 0`)
  })
  return out
}

/** Mọi lỗi của cấu hình như `donate::config::problems`, theo thứ tự tab. */
export function rulesProblems(r: DonateRules): string[] {
  const t = tabProblems(r)
  return [...t.receive, ...t.web, ...t.ken, ...t.milestones]
}

/**
 * Gốc trang web (nơi có webhook) đoán từ tên miền trang quản trị: `admin.X` → `https://X`, `admin-dev.X` → `https://dev.X`
 * (deploy/Caddyfile). Tên miền khác (máy mình, mẫu) thì `null`.
 */
export function webOrigin(hostname: string): string | null {
  if (hostname.startsWith('admin-dev.')) return `https://dev.${hostname.slice('admin-dev.'.length)}`
  if (hostname.startsWith('admin.')) return `https://${hostname.slice('admin.'.length)}`
  return null
}
