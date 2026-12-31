// Quyền của tài khoản quản trị (docs/rules/admin.md#vai-trò-và-quyền). Server mới là chốt chặn thật: giao diện chỉ ẩn
// hay khoá nút cho đỡ bấm nhầm. Bảng ở đây chép theo server (`game_core::admin::perms`); lệch thì server vẫn từ chối 403.
import type { ConfigKey } from '@/types'

/** Nhóm quyền theo nhóm menu. `config` (Cấu hình game) và `logs` (Nhật ký) chỉ có Xem. */
export type PermGroup = 'watch' | 'commands' | 'config' | 'world' | 'economy' | 'rewards' | 'events' | 'logs'

export type Perm =
  | 'watch.view'
  | 'watch.edit'
  | 'commands.view'
  | 'commands.edit'
  | 'config.view'
  | 'world.view'
  | 'world.edit'
  | 'economy.view'
  | 'economy.edit'
  | 'rewards.view'
  | 'rewards.edit'
  | 'events.view'
  | 'events.edit'
  | 'logs.view'
  /** Tặng đồ/tiền: thư có đồ/tiền, thêm đồ, sửa tiền, hoàn đồ, lô mã quà tặng. */
  | 'gift'
  /** Quản lý tài khoản admin (menu Hệ thống): chỉ Super admin có. */
  | 'accounts'

/** Loại tài khoản: Super admin (mọi quyền) hay Admin thường (đúng các quyền được tích). */
export type RoleId = 'super' | 'admin'

/** Một quyền hay nhiều quyền (cần đủ cả). */
export type Need = Perm | readonly Perm[]

export const GROUPS: { id: PermGroup; name: string; view: Perm; edit: Perm | null }[] = [
  { id: 'watch', name: 'Theo dõi', view: 'watch.view', edit: 'watch.edit' },
  { id: 'commands', name: 'Lệnh', view: 'commands.view', edit: 'commands.edit' },
  { id: 'config', name: 'Cấu hình game', view: 'config.view', edit: null },
  { id: 'world', name: 'Thế giới', view: 'world.view', edit: 'world.edit' },
  { id: 'economy', name: 'Kinh tế', view: 'economy.view', edit: 'economy.edit' },
  { id: 'rewards', name: 'Phần thưởng', view: 'rewards.view', edit: 'rewards.edit' },
  { id: 'events', name: 'Sự kiện & Boss', view: 'events.view', edit: 'events.edit' },
  { id: 'logs', name: 'Nhật ký', view: 'logs.view', edit: null },
]

export const SPECIAL: { id: Perm; name: string; description: string }[] = [
  {
    id: 'gift',
    name: 'Tặng đồ/tiền',
    description:
      'Thư có đồ hay tiền, thêm đồ, sửa tiền, hoàn đồ cho người chơi; tạo, mở lại, xem mã của lô mã quà tặng. Bảng thưởng theo luật (Phúc lợi, Quà lên cấp, Lật hình) chỉ cần Phần thưởng (Sửa)',
  },
  { id: 'accounts', name: 'Quản lý tài khoản admin', description: 'Tạo, khoá, đặt lại mật khẩu, đổi quyền tài khoản quản trị' },
]

export const ALL_PERMS: Perm[] = [
  ...GROUPS.flatMap((g) => (g.edit ? [g.view, g.edit] : [g.view])),
  ...SPECIAL.map((s) => s.id),
]

export const VIEWS: Perm[] = GROUPS.map((g) => g.view)

/** Quyền Admin thường tích được: mọi quyền trừ Quản lý tài khoản admin. */
export const GRANTABLE: Perm[] = ALL_PERMS.filter((p) => p !== 'accounts')

export const ROLES: { id: RoleId; name: string; description: string; perms: Perm[] }[] = [
  {
    id: 'super',
    name: 'Super admin',
    description: 'Mọi quyền, kể cả Tặng đồ/tiền và Quản lý tài khoản admin; không bỏ được quyền nào',
    perms: ALL_PERMS,
  },
  {
    id: 'admin',
    name: 'Admin thường',
    description: 'Chỉ có các quyền được tích bên dưới; không bao giờ quản lý được tài khoản admin',
    perms: VIEWS,
  },
]

export function roleOf(id: string) {
  return ROLES.find((r) => r.id === id)
}

/** Nhóm của một quyền (`null` với quyền riêng). */
export function groupOf(p: Perm): (typeof GROUPS)[number] | undefined {
  return GROUPS.find((g) => g.view === p || g.edit === p)
}

/** Tên đọc được: "Thế giới (Sửa)", "Tặng đồ/tiền". */
export function permName(p: string): string {
  const g = GROUPS.find((x) => x.view === p || x.edit === p)
  if (g) return `${g.name} (${g.edit === p ? 'Sửa' : 'Xem'})`
  return SPECIAL.find((s) => s.id === p)?.name ?? p
}

/** Tên của danh sách quyền: "Thế giới (Sửa), Tặng đồ/tiền". */
export function needName(need: Need): string {
  return (typeof need === 'string' ? [need] : need).map(permName).join(', ')
}

/**
 * Chuẩn hoá như server: Sửa kéo theo Xem. `dropped` là các quyền Xem vừa bỏ: Sửa của nhóm đó cũng bỏ theo (bỏ tích Xem
 * thì bỏ tích Sửa).
 */
export function normalize(perms: Iterable<string>, dropped: Iterable<string> = []): Perm[] {
  const set = new Set<string>(perms)
  const gone = new Set<string>(dropped)
  for (const p of gone) set.delete(p)
  for (const g of GROUPS) {
    if (!g.edit || !set.has(g.edit)) continue
    if (gone.has(g.view)) set.delete(g.edit)
    else set.add(g.view)
  }
  return ALL_PERMS.filter((p) => set.has(p))
}

/** Có đủ mọi quyền của `need` không; `need` trống là được. */
export function hasAll(have: ReadonlySet<string> | readonly string[] | undefined, need: Need | undefined): boolean {
  if (!need) return true
  const list = typeof need === 'string' ? [need] : need
  if (!list.length) return true
  if (!have) return false
  const set = have instanceof Set ? have : new Set(have as readonly string[])
  return list.every((p) => set.has(p))
}

/** Khoá cấu hình → nhóm quyền (bảng `config_key_group` của server). */
export const CONFIG_KEY_GROUP: Record<ConfigKey, PermGroup> = {
  maps: 'world',
  npcs: 'world',
  portals: 'world',
  mobs: 'world',
  spawns: 'world',
  quests: 'world',
  drop_bands: 'world',
  mob_drops: 'world',
  drop_quality: 'world',
  shops: 'economy',
  kim_exchange: 'economy',
  smith: 'economy',
  crafts: 'economy',
  open: 'economy',
  gear: 'economy',
  market: 'economy',
  donate: 'economy',
  welfare: 'rewards',
  daily: 'rewards',
  lucky_flip: 'rewards',
  level_exp: 'rewards',
  level_mail: 'rewards',
  gift_codes: 'rewards',
  world_bosses: 'events',
  map_bosses: 'events',
  alerts: 'watch',
  battle: 'world',
  character: 'world',
  auto: 'rewards',
  activity: 'rewards',
  arena: 'events',
  clan_camp: 'events',
  clan_raid: 'events',
  clan_siege: 'events',
  ground: 'world',
  luyen_nguc: 'world',
  clan_rules: 'events',
  gold_bar: 'rewards',
  mob_ai: 'world',
  elements: 'world',
  item_groups: 'world',
  clan_core: 'events',
  pets: 'economy',
  exp_potions: 'rewards',
  spend_event: 'rewards',
  topup_event: 'rewards',
  snow_event: 'rewards',
  pin_lock: 'world',
  referral: 'economy',
  clan_war: 'events',
  profile: 'economy',
  site: 'commands',
  login_notice: 'commands',
  package_guard: 'watch',
  npc_menu: 'world',
  trials: 'events',
}

/** Khoá cần thêm Tặng đồ/tiền cả khi xem (mã quà tặng đổi được ra đồ). */
const GIFT_KEYS: ReadonlySet<string> = new Set<ConfigKey>(['gift_codes'])

/** Quyền để xem một khoá cấu hình (`GET /config/{key}`, lịch sử). */
export function keyViewNeed(key: ConfigKey): Perm[] {
  const g = GROUPS.find((x) => x.id === CONFIG_KEY_GROUP[key])!
  return GIFT_KEYS.has(key) ? [g.view, 'gift'] : [g.view]
}

/** Quyền để sửa một khoá cấu hình (Kiểm tra, Áp dụng, Về mặc định, Giữ bản sửa, Quay lại). */
export function keyEditNeed(key: ConfigKey): Perm[] {
  const g = GROUPS.find((x) => x.id === CONFIG_KEY_GROUP[key])!
  return GIFT_KEYS.has(key) ? [g.edit ?? g.view, 'gift'] : [g.edit ?? g.view]
}

/** Thư có đồ hay tiền thì cần thêm Tặng đồ/tiền. */
export function mailNeed(m: { xu?: number; kim?: number; items?: readonly unknown[] }): Perm[] {
  const gift = (m.xu ?? 0) > 0 || (m.kim ?? 0) > 0 || (m.items?.length ?? 0) > 0
  return gift ? ['commands.edit', 'gift'] : ['commands.edit']
}

/** Quyền thật như server (`perms::effective`): Super admin mọi quyền; Admin thường các quyền tích, Sửa kéo theo Xem, không
 *  bao giờ có Quản lý tài khoản admin. */
export function effective(role: string, perms: readonly string[]): Perm[] {
  if (role === 'super') return ALL_PERMS
  return normalize(perms).filter((p) => p !== 'accounts')
}
