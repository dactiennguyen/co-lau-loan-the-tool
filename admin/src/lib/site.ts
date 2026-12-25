// Cài đặt trang web (khoá `site`, `[site]` của world.toml): các hàm thuần của trang Hệ thống › Trang web và của dữ liệu mẫu.
// Giới hạn chép theo server (`core::site::config`).
import type { SiteRules } from '@/types/site'

/** Số ký tự nhiều nhất của một link (`site::URL_MAX`). */
export const SITE_URL_MAX = 300
/** Số ký tự nhiều nhất của tiêu đề hộp thông báo (`site::NOTICE_TITLE_MAX`). */
export const SITE_NOTICE_TITLE_MAX = 60
/** Số ký tự nhiều nhất của lời trong hộp thông báo (`site::NOTICE_MAX`). */
export const SITE_NOTICE_MAX = 300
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

/** Bốn tab của trang Hệ thống › Trang web. */
export type SiteTab = 'account' | 'downloads' | 'community' | 'notice'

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
  const out: Record<SiteTab, number> = { account: 0, downloads: 0, community: 0, notice: 0 }
  for (const k of SITE_URL_KEYS) if (urlProblem(r[k])) out[URL_TAB[k]] += 1
  if (noticeTitleProblem(r)) out.notice += 1
  if (noticeTextProblem(r)) out.notice += 1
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
  return out
}

/** Hộp thông báo đang hiện trên web; `undefined` khi tắt hay chưa có tiêu đề. */
export function shownNotice(r: Pick<SiteRules, 'notice_show' | 'notice_title' | 'notice_text'>): { title: string; text: string } | undefined {
  const title = r.notice_title.trim()
  return r.notice_show && title !== '' ? { title, text: r.notice_text.trim() } : undefined
}
