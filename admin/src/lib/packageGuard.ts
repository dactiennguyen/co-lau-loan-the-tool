// App nguy hiểm trong máy (khoá `package_guard`): các hàm thuần. Giới hạn và luật chép theo server
// (`core::package_guard::config`, docs/rules/package-guard.md).
import type { PackageGroup, PackageGuardRules } from '@/types/rules'

export type GuardPlatform = 'android' | 'ios'

/** Số nhóm nhiều nhất của một nền tảng. */
export const PG_GROUPS_MAX = 20
/** Số gói nhiều nhất của một nhóm. */
export const PG_PACKAGES_MAX = 50
/** Số ký tự nhiều nhất của một tên gói Android. */
export const PG_PACKAGE_LEN = 100
/** Số ký tự nhiều nhất của một tên đường dẫn iOS. */
export const PG_SCHEME_LEN = 64
/** Số ký tự nhiều nhất của tên nhóm. */
export const PG_NAME_MAX = 40
/** Số ký tự nhiều nhất của lời nhắn (tính cả dấu xuống dòng). */
export const PG_MESSAGE_MAX = 200
/** Số dòng nhiều nhất của lời nhắn. */
export const PG_MESSAGE_LINES_MAX = 6
/** Số byte nhiều nhất của danh sách một nền tảng trong gói PackageCheck (`CHECK_BYTES_MAX`, khung gói tin tối đa 64 KiB). */
export const PG_CHECK_BYTES_MAX = 48 * 1024

/**
 * Đường dẫn iOS đang khai trong bản game (`LSApplicationQueriesSchemes`, `PackageGuardSpec.IosSchemes` trong games/): iOS chỉ
 * trả lời cho các đường dẫn này, đường dẫn khác luôn là "không có". Giữ đúng thứ tự trong bản game.
 */
export const IOS_SCHEMES: readonly string[] = [
  'cydia',
  'sileo',
  'zbra',
  'filza',
  'undecimus',
  'activator',
  'apple-magnifier',
  'santander',
  'icleaner',
  'newterm',
  'ifile',
  'igameguardian',
  'iosgods',
  'appvalley',
  'tutuapp',
  'panda',
  'tweakbox',
  'ignition',
  'scarlet',
  'esign',
]

/** `[package_guard]` như world.toml: tắt, sẵn vài nhóm để bật. */
export const PACKAGE_GUARD_DEFAULT: PackageGuardRules = {
  enabled: false,
  android: [
    {
      name: 'Hack bộ nhớ',
      allow: false,
      message: 'Máy của bạn có cài phần mềm sửa bộ nhớ game.\nHãy gỡ ra rồi mở lại game.',
      packages: [
        'catch_.me_.if_.you_.can_',
        'com.cih.game_cih',
        'cn.mc.sq',
        'com.sbtools.gamehack',
        'org.sbtools.gamehack',
        'com.xmodgame',
        'com.zune.gamekiller',
        'com.huluxia.gametools',
      ],
    },
    {
      name: 'Sửa app',
      allow: false,
      message: 'Máy của bạn có cài phần mềm sửa app.\nHãy gỡ ra rồi mở lại game.',
      packages: ['com.chelpus.lackypatch', 'com.dimonvideo.luckypatcher', 'com.android.vending.billing.InAppBillingService.LUCK', 'com.forpda.lp'],
    },
    {
      name: 'Nhân bản app',
      allow: true,
      message: 'Không nên chạy game trong app nhân bản: dễ mất kết nối và lỗi lưu dữ liệu.',
      packages: ['com.lbe.parallel.intl', 'com.parallel.space.lite', 'com.excelliance.dualaid', 'com.ludashi.dualspace', 'com.polestar.multiaccount', 'com.vmos.pro'],
    },
    {
      name: 'Hook, bắt gói tin',
      allow: true,
      message: 'Máy của bạn có công cụ can thiệp vào app.\nTài khoản có thể bị kiểm tra.',
      packages: [
        'de.robv.android.xposed.installer',
        'org.lsposed.manager',
        'org.meowcat.edxposed.manager',
        'com.guoshi.httpcanary',
        'app.greyshirts.sslcapture',
        'com.minhui.networkcapture',
      ],
    },
  ],
  ios: [
    {
      name: 'Jailbreak',
      allow: true,
      message: 'Máy của bạn đã jailbreak.\nTài khoản có thể bị kiểm tra.',
      packages: ['cydia', 'sileo', 'zbra', 'filza', 'undecimus', 'activator'],
    },
  ],
}

/** Nhóm mới khi bấm Thêm nhóm: chưa có tên, lời, gói (phải điền mới lưu được). */
export const newGroup = (): PackageGroup => ({ name: '', allow: true, message: '', packages: [] })

/** Đếm ký tự như server (`chars().count()`: mỗi chữ có dấu là một). */
const chars = (s: string) => [...s].length

/** Ký tự điều khiển như `char::is_control` của Rust (U+0000–U+001F, U+007F–U+009F). */
// eslint-disable-next-line no-control-regex
const CONTROL = /[\u0000-\u001f\u007f-\u009f]/
// eslint-disable-next-line no-control-regex
const CONTROL_BUT_NEWLINE = /[\u0000-\u0009\u000b-\u001f\u007f-\u009f]/

/** Lời nhắn như server gửi xuống game: xuống dòng kiểu Windows về `\n`, bỏ khoảng trắng hai đầu. */
export const messageOf = (s: string) => s.replace(/\r\n/g, '\n').trim()

/** Tên gói Android hợp lệ: ít nhất hai đoạn cách nhau bằng dấu chấm, mỗi đoạn có chữ cái, chữ số, gạch dưới (ASCII). */
export function validAndroid(p: string): boolean {
  const parts = p.split('.')
  return p.length <= PG_PACKAGE_LEN && parts.length >= 2 && parts.every((s) => /^[A-Za-z0-9_]+$/.test(s))
}

/** Tên đường dẫn iOS hợp lệ: chữ thường đầu, sau đó chữ thường, chữ số, `+`, `-`, `.`. */
export function validScheme(p: string): boolean {
  return p.length <= PG_SCHEME_LEN && /^[a-z][a-z0-9+\-.]*$/.test(p)
}

export const validPackage = (platform: GuardPlatform, p: string) => (platform === 'ios' ? validScheme(p) : validAndroid(p))

/**
 * Ô gói (mỗi dòng một gói) → danh sách: bỏ khoảng trắng hai đầu, bỏ dòng trống. iOS: đổi về chữ thường và bỏ `://` ở cuối
 * (dán cả `cydia://` cũng được). Không bỏ gói trùng (trang báo lỗi để người sửa thấy).
 */
export function parsePackages(platform: GuardPlatform, text: string): string[] {
  return text
    .split(/[\r\n]+/)
    .map((l) => {
      const t = l.trim()
      return platform === 'ios' ? t.toLowerCase().replace(/:\/\/$/, '') : t
    })
    .filter(Boolean)
}

/** Lỗi của tên nhóm, hay `undefined`. `before`: các nhóm đứng trước cùng nền tảng (tên trùng thì báo, như server). */
export function groupNameError(g: PackageGroup, before: PackageGroup[] = []): string | undefined {
  const name = g.name.trim()
  if (!name) return 'cần tên nhóm'
  if (chars(name) > PG_NAME_MAX || CONTROL.test(name)) return `tên nhóm tối đa ${PG_NAME_MAX} ký tự, một dòng`
  if (before.some((o) => o.name.trim() === name)) return `tên nhóm "${name}" trùng`
  return undefined
}

/** Lỗi của lời nhắn, hay `undefined`. */
export function groupMessageError(g: PackageGroup): string | undefined {
  const m = messageOf(g.message)
  if (!m) return 'cần lời nhắn'
  if (chars(m) > PG_MESSAGE_MAX) return `lời nhắn tối đa ${PG_MESSAGE_MAX} ký tự`
  if (m.split('\n').length > PG_MESSAGE_LINES_MAX) return `lời nhắn tối đa ${PG_MESSAGE_LINES_MAX} dòng`
  if (CONTROL_BUT_NEWLINE.test(m)) return 'lời nhắn có ký tự điều khiển'
  return undefined
}

/** Lỗi của danh sách gói (quá nhiều, sai dạng, trùng), theo thứ tự như server. */
export function groupPackageErrors(platform: GuardPlatform, g: PackageGroup): string[] {
  const out: string[] = []
  if (g.packages.length > PG_PACKAGES_MAX) out.push(`tối đa ${PG_PACKAGES_MAX} gói`)
  g.packages.forEach((p, k) => {
    if (!validPackage(platform, p)) out.push(`gói "${p}" sai dạng`)
    else if (g.packages.slice(0, k).includes(p)) out.push(`gói "${p}" trùng`)
  })
  return out
}

/** Mọi lỗi của một nhóm (không kèm tiền tố). */
export function groupErrors(platform: GuardPlatform, g: PackageGroup, before: PackageGroup[] = []): string[] {
  return [groupNameError(g, before), groupMessageError(g), ...groupPackageErrors(platform, g)].filter((x): x is string => !!x)
}

/** Gói iOS hợp lệ nhưng bản game chưa khai (`IOS_SCHEMES`): iOS luôn trả lời "không có". Chỉ cảnh báo, vẫn lưu được. */
export function unknownSchemes(g: PackageGroup): string[] {
  return g.packages.filter((p) => validScheme(p) && !IOS_SCHEMES.includes(p))
}

const utf8 = (s: string) => new TextEncoder().encode(s).length

/**
 * Số byte danh sách của nền tảng trong PackageCheck, như `check_bytes` của server: `u8 n, n × (u16 + lời nhắn, u8 cho vào, u8 m,
 * m × (u16 + gói))`, chỉ nhóm có gói.
 */
export function checkBytes(groups: PackageGroup[]): number {
  return groups
    .filter((g) => g.packages.length > 0)
    .reduce((n, g) => n + 2 + utf8(messageOf(g.message)) + 2 + g.packages.reduce((k, p) => k + 2 + utf8(p), 0), 1)
}

/** Lỗi cả danh sách của nền tảng (không thuộc nhóm nào): quá số nhóm, quá dài. */
export function platformListErrors(groups: PackageGroup[]): string[] {
  const out: string[] = []
  if (groups.length > PG_GROUPS_MAX) out.push(`tối đa ${PG_GROUPS_MAX} nhóm`)
  const bytes = checkBytes(groups)
  if (bytes > PG_CHECK_BYTES_MAX) out.push(`danh sách dài ${bytes} byte, tối đa ${PG_CHECK_BYTES_MAX}: bớt gói hay lời nhắn`)
  return out
}

/** Số lỗi của một nền tảng (con số cạnh tên thẻ Android / iOS). */
export function platformErrorCount(r: PackageGuardRules, platform: GuardPlatform): number {
  const groups = r[platform]
  return platformListErrors(groups).length + groups.reduce((n, g, i) => n + groupErrors(platform, g, groups.slice(0, i)).length, 0)
}

/** Danh sách lỗi như `problems` của server (dữ liệu mẫu, và để biết trước khi lưu). */
export function packageGuardProblems(r: PackageGuardRules): string[] {
  const out: string[] = []
  for (const platform of ['android', 'ios'] as const) {
    const groups = r[platform]
    for (const e of platformListErrors(groups)) out.push(`package_guard.${platform}: ${e}`)
    groups.forEach((g, i) => {
      for (const e of groupErrors(platform, g, groups.slice(0, i))) out.push(`package_guard.${platform}[${i + 1}]: ${e}`)
    })
  }
  return out
}

/** Nhóm game nhận được: có ít nhất một gói (nhóm không gói nào thì server không gửi). */
export const groupSent = (g: PackageGroup) => g.packages.length > 0
