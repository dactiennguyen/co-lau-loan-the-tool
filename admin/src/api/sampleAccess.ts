// Chế độ mẫu: tài khoản mẫu bị từ chối 403 như server (docs/rules/admin.md#vai-trò-và-quyền) theo bộ quyền đang chọn ở ô
// "Xem như". Bảng chép theo bảng đường dẫn → quyền của server; chỉ để xem giao diện, server thật mới là chốt chặn.
import { ApiError } from '@/lib/apiError'
import { CONFIG_KEY_GROUP, hasAll, keyEditNeed, keyViewNeed, mailNeed, needName, type Perm } from '@/lib/perms'
import type { ConfigKey } from '@/types'

type Rule = [method: string, path: RegExp, need: Perm[] | ((m: RegExpMatchArray, body: Record<string, unknown>) => Perm[])]

const any = 'ANY'

const RULES: Rule[] = [
  ['ANY', /^\/auth\//, []],
  ['GET', /^\/(items|items\/all|mobs|skills)$/, []],
  [any, /^\/admin-accounts(\/.*)?$/, ['accounts']],
  [any, /^\/email-settings(\/test)?$/, ['accounts']],
  // Theo dõi
  ['GET', /^\/(dashboard\/overview|maps|players|ranking|reports|alerts)$/, ['watch.view']],
  ['GET', /^\/players\/\d+(\/(friends|mails))?$/, ['watch.view']],
  ['GET', /^\/clans(\/\d+)?$/, ['watch.view']],
  ['POST', /^\/clans\/\d+\/(notice|rename|disband|kick|leader|adjust|clear-chat|refund-raid|cancel-disband|tactic)$/, ['commands.edit']],
  // Nhật ký
  ['GET', /^\/players\/\d+\/(actions|battles|earnings|items|journal|logins)$/, ['logs.view']],
  ['GET', /^\/(actions|logs|logins|logins\/ips|history\/labels|history\/sources|stats\/actions|stats\/drops|stats\/economy|metrics)$/, ['logs.view']],
  // Lệnh
  ['GET', /^\/(market\/listings|scheduled-announcements|stats\/market)$/, ['commands.view']],
  ['POST', /^\/players\/\d+\/items$/, ['commands.edit', 'gift']],
  ['POST', /^\/players\/\d+\/restore$/, (_, b) => (b.dryRun ? ['commands.edit'] : ['commands.edit', 'gift'])],
  [
    'PATCH',
    /^\/players\/\d+$/,
    (_, b) => (b.xu != null || b.xuKhoa != null || b.kim != null ? ['commands.edit', 'gift'] : ['commands.edit']),
  ],
  ['POST', /^\/mails$/, (_, b) => mailNeed(b as Parameters<typeof mailNeed>[0])],
  [any, /^\/(players\/\d+\/(kick|items\/remove)|accounts\/.+|announcements|scheduled-announcements.*|market\/listings\/\d+\/remove)$/, ['commands.edit']],
  [any, /^\/alerts\/(\d+|seen|scan)$/, ['commands.edit']],
  // Cấu hình game
  ['GET', /^\/config$/, ['config.view']],
  ['GET', /^\/config\/export$/, ['config.view', 'gift']],
  ['POST', /^\/(world\/validate|sim\/battle)$/, ['config.view']],
  // Thế giới, Kinh tế (đường riêng của màn đồ rơi, cửa hàng)
  ['GET', /^\/(config\/drops\/mobs|config\/drops\/preview|quests\/stuck)$/, ['world.view']],
  ['POST', /^\/config\/drops\/(preview|curve)$/, ['world.view']],
  ['GET', /^\/config\/shops\/npcs$/, ['economy.view']],
  // Ủng hộ: xem là Kinh tế; gửi quà tay, gửi lại thêm Tặng đồ/tiền
  ['GET', /^\/donations(\/stats)?$/, ['economy.view']],
  ['POST', /^\/donations\/\d+\/(assign|retry)$/, ['economy.edit', 'gift']],
  ['POST', /^\/donations\/\d+\/ignore$/, ['economy.edit']],
  ['GET', /^\/referrals(\/stats)?$/, ['economy.view']],
  ['DELETE', /^\/referrals\/\d+$/, ['economy.edit']],
  ['GET', /^\/donations\/webhook-key$/, ['economy.view']],
  ['PUT', /^\/donations\/webhook-key$/, ['economy.edit', 'gift']],
  // Khoá cấu hình
  ['GET', /^\/config\/([a-z_]+)(\/history)?$/, (m) => (m[1] in CONFIG_KEY_GROUP ? keyViewNeed(m[1] as ConfigKey) : ['config.view'])],
  [any, /^\/config\/([a-z_]+)(\/keep|\/restore\/\d+)?$/, (m) => (m[1] in CONFIG_KEY_GROUP ? keyEditNeed(m[1] as ConfigKey) : ['config.view'])],
  // Phần thưởng
  ['GET', /^\/gift-batches\/\d+\/(codes|export)$/, ['rewards.view', 'gift']],
  ['GET', /^\/(gift-batches(\/\d+)?|gift-codes\/.+)$/, ['rewards.view']],
  ['GET', /^\/gold-bar\/history$/, ['rewards.view']],
  ['POST', /^\/gift-batches$/, ['rewards.edit', 'gift']],
  ['PATCH', /^\/gift-batches\/\d+$/, (_, b) => (b.disabled === false ? ['rewards.edit', 'gift'] : ['rewards.edit'])],
  // Sự kiện & Boss
  ['GET', /^\/(events|bosses|bosses\/\d+\/board|bosses\/history(\/\d+)?|map-bosses)$/, ['events.view']],
  ['GET', /^\/clan-war\/(live|weeks|weeks\/\d+\/mails)$/, ['events.view']],
  [any, /^\/(events.*|bosses\/\d+\/start|map-bosses\/\d+(\/respawn)?)$/, ['events.edit']],
]

/** Quyền đường dẫn cần; không có trong bảng thì `undefined` (mẫu cho qua). */
export function sampleNeed(method: string, path: string, body: unknown): Perm[] | undefined {
  const b = (body && typeof body === 'object' ? body : {}) as Record<string, unknown>
  for (const [m, re, need] of RULES) {
    if (m !== any && m !== method) continue
    const hit = path.match(re)
    if (hit) return typeof need === 'function' ? need(hit, b) : need
  }
  return undefined
}

/** Ném 403 `forbidden` như server khi bộ quyền mẫu thiếu quyền. */
export function sampleCheck(perms: readonly string[], method: string, path: string, body: unknown): void {
  const need = sampleNeed(method, path, body)
  if (!need || hasAll(perms, need)) return
  const missing = need.filter((p) => !perms.includes(p))
  throw new ApiError(403, `Không có quyền: ${needName(missing)}`, { need: missing }, 'forbidden')
}
