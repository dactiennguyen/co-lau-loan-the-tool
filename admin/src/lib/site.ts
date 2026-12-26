// Cài đặt trang web (khoá `site`, `[site]` của world.toml): các hàm thuần của trang Hệ thống › Trang web và của dữ liệu mẫu.
// Giới hạn chép theo server (`core::site::config`).
import type { SiteRules } from '@/types/site'

/** Số ký tự nhiều nhất của một link (`site::URL_MAX`). */
export const SITE_URL_MAX = 300
/** Số ký tự nhiều nhất của tiêu đề hộp thông báo (`site::NOTICE_TITLE_MAX`). */
export const SITE_NOTICE_TITLE_MAX = 60
/** Số ký tự nhiều nhất của lời trong hộp thông báo (`site::NOTICE_MAX`). */
export const SITE_NOTICE_MAX = 300
/** Số ký tự nhiều nhất của tên một mốc đếm ngược (`site::COUNTDOWN_TITLE_MAX`). */
export const SITE_COUNTDOWN_TITLE_MAX = 30

/** Trang web giữ bản đọc được chừng này giây (`game_public::SITE_CACHE_SECS`, `web/src/lib/siteServer.ts`). */
export const SITE_CACHE_SECS = 30

/** `[site]` của world.toml. */
export const SITE_DEFAULT: SiteRules = {
  login: true,
  register: true,
  downloads: true,
  android_url: '',
  ios_url: '',
  pc_url: '',
  mac_url: '',
  android_show: true,
  ios_show: true,
  pc_show: true,
  mac_show: true,
  zalo_show: true,
  zalo_url: 'https://zalo.me/g/5srpns85fsdwmrxpvw1m',
  facebook_show: true,
  facebook_url: 'https://www.facebook.com/profile.php?id=61597261376428',
  telegram_show: true,
  telegram_url: '',
  tiktok_show: false,
  tiktok_url: '',
  notice_show: true,
  notice_title: 'OPEN BETA',
  notice_text: 'Mở cửa lúc 12h ngày 27/12',
  notice_url: '',
  countdown1_show: false,
  countdown1_title: 'Open Test',
  countdown1_at: '',
  countdown2_show: false,
  countdown2_title: 'Open Alpha',
  countdown2_at: '',
}

export type SiteUrlKey = 'android_url' | 'ios_url' | 'pc_url' | 'mac_url' | 'zalo_url' | 'facebook_url' | 'telegram_url' | 'tiktok_url' | 'notice_url'
export const SITE_URL_KEYS: SiteUrlKey[] = ['android_url', 'ios_url', 'pc_url', 'mac_url', 'zalo_url', 'facebook_url', 'telegram_url', 'tiktok_url', 'notice_url']

const hasControl = (s: string) => [...s].some((c) => c.charCodeAt(0) < 32 || c.charCodeAt(0) === 127)

/**
 * Lỗi của một link, hay `undefined` khi dùng được (trống cũng được); như `site::url_problem` của server. Ô chưa có (server cũ
 * chưa biết TikTok) coi như trống.
 */
export function urlProblem(url: string | undefined): string | undefined {
  if (!url) return undefined
  if ([...url].length > SITE_URL_MAX) return `dài quá ${SITE_URL_MAX} ký tự`
  if (/\s/.test(url) || hasControl(url)) return 'không được có khoảng trắng'
  if (!url.startsWith('https://')) return 'phải bắt đầu bằng https://'
  const host = url.slice('https://'.length).split(/[/?#]/)[0]
  if (host === '' || /["'<>\\@]/.test(host)) return 'thiếu tên trang sau https://'
  if (/["<>\\]/.test(url)) return 'có ký tự không dùng được trong link'
  return undefined
}

/** Lỗi của tiêu đề hộp thông báo, hay `undefined` khi dùng được. */
export function noticeTitleProblem(r: Pick<SiteRules, 'notice_show' | 'notice_title'>): string | undefined {
  if ([...r.notice_title].length > SITE_NOTICE_TITLE_MAX) return `tối đa ${SITE_NOTICE_TITLE_MAX} ký tự`
  if (hasControl(r.notice_title)) return 'không xuống dòng'
  if (r.notice_show && r.notice_title.trim() === '') return 'bật thông báo cần có tiêu đề'
  return undefined
}

/** Lỗi của lời trong hộp thông báo, hay `undefined` khi dùng được (trống cũng được). */
export function noticeTextProblem(r: Pick<SiteRules, 'notice_text'>): string | undefined {
  if ([...r.notice_text].length > SITE_NOTICE_MAX) return `tối đa ${SITE_NOTICE_MAX} ký tự`
  if (hasControl(r.notice_text)) return 'không xuống dòng'
  return undefined
}

/** Hai mốc đếm ngược, theo tiền tố tên ô. */
export type CountdownSlot = 'countdown1' | 'countdown2'
export const COUNTDOWN_SLOTS: CountdownSlot[] = ['countdown1', 'countdown2']

/** Một mốc đếm ngược; ô chưa có (server cũ) coi như tắt và trống. */
export function countdownOf(r: SiteRules, slot: CountdownSlot): { show: boolean; title: string; at: string } {
  return { show: r[`${slot}_show`] ?? false, title: r[`${slot}_title`] ?? '', at: r[`${slot}_at`] ?? '' }
}

/** Giờ Việt Nam `YYYY-MM-DDTHH:mm` đọc được (năm từ 2000, ngày có thật); như `site::vn_time_to_unix` của server. */
export function countdownAtOk(at: string): boolean {
  const m = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})$/.exec(at)
  if (!m) return false
  const [y, mo, d, h, mi] = m.slice(1).map(Number)
  const days = new Date(Date.UTC(y, mo, 0)).getUTCDate()
  return y >= 2000 && mo >= 1 && mo <= 12 && d >= 1 && d <= days && h <= 23 && mi <= 59
}

/** Câu báo lỗi (đủ câu, hiện thẳng dưới ô) của tên và giờ mở một mốc, hay `undefined` khi dùng được. */
export function countdownProblems(r: SiteRules, slot: CountdownSlot): { title?: string; at?: string } {
  const c = countdownOf(r, slot)
  let title: string | undefined
  if ([...c.title].length > SITE_COUNTDOWN_TITLE_MAX) title = `Tên mốc tối đa ${SITE_COUNTDOWN_TITLE_MAX} ký tự`
  else if (hasControl(c.title)) title = 'Tên mốc không xuống dòng'
  else if (c.show && c.title.trim() === '') title = 'Bật mốc thì phải có tên'
  let at: string | undefined
  if (c.at !== '' && !countdownAtOk(c.at)) at = 'Giờ mở phải có dạng 2026-12-27T12:00'
  else if (c.show && c.at === '') at = 'Bật mốc thì phải chọn giờ mở'
  return { title, at }
}

/** Năm tab của trang Hệ thống › Trang web. */
export type SiteTab = 'account' | 'downloads' | 'community' | 'notice' | 'countdown'

/** Tab chứa từng ô link. */
const URL_TAB: Record<SiteUrlKey, SiteTab> = {
  android_url: 'downloads',
  ios_url: 'downloads',
  pc_url: 'downloads',
  mac_url: 'downloads',
  zalo_url: 'community',
  facebook_url: 'community',
  telegram_url: 'community',
  tiktok_url: 'community',
  notice_url: 'notice',
}

/** Số ô lỗi của từng tab (con số cạnh tên tab). */
export function siteTabProblems(r: SiteRules): Record<SiteTab, number> {
  const out: Record<SiteTab, number> = { account: 0, downloads: 0, community: 0, notice: 0, countdown: 0 }
  for (const k of SITE_URL_KEYS) if (urlProblem(r[k])) out[URL_TAB[k]] += 1
  if (noticeTitleProblem(r)) out.notice += 1
  if (noticeTextProblem(r)) out.notice += 1
  for (const slot of COUNTDOWN_SLOTS) {
    const p = countdownProblems(r, slot)
    out.countdown += (p.title ? 1 : 0) + (p.at ? 1 : 0)
  }
  return out
}

/** Danh sách lỗi như `problems` của server (dữ liệu mẫu). */
export function siteProblems(r: SiteRules): string[] {
  const out: string[] = []
  for (const k of SITE_URL_KEYS) {
    const why = urlProblem(r[k])
    if (why) out.push(`site: ${k} ${why}`)
  }
  for (const [k, max] of [
    ['notice_title', SITE_NOTICE_TITLE_MAX],
    ['notice_text', SITE_NOTICE_MAX],
  ] as const) {
    if ([...r[k]].length > max) out.push(`site: ${k} tối đa ${max} ký tự`)
    if (hasControl(r[k])) out.push(`site: ${k} không xuống dòng`)
  }
  if (r.notice_show && r.notice_title.trim() === '') out.push('site: bật thông báo cần có notice_title')
  for (const slot of COUNTDOWN_SLOTS) {
    const c = countdownOf(r, slot)
    if ([...c.title].length > SITE_COUNTDOWN_TITLE_MAX) out.push(`site: ${slot}_title tối đa ${SITE_COUNTDOWN_TITLE_MAX} ký tự`)
    if (hasControl(c.title)) out.push(`site: ${slot}_title không xuống dòng`)
    if (c.at !== '' && !countdownAtOk(c.at)) out.push(`site: ${slot}_at phải có dạng 2026-12-27T12:00`)
    if (c.show && c.title.trim() === '') out.push(`site: bật ${slot} cần có ${slot}_title`)
    if (c.show && c.at === '') out.push(`site: bật ${slot} cần có ${slot}_at`)
  }
  return out
}

/** Hộp thông báo đang hiện trên web; `undefined` khi tắt hay chưa có tiêu đề. */
export function shownNotice(r: Pick<SiteRules, 'notice_show' | 'notice_title' | 'notice_text'>): { title: string; text: string } | undefined {
  const title = r.notice_title.trim()
  return r.notice_show && title !== '' ? { title, text: r.notice_text.trim() } : undefined
}
