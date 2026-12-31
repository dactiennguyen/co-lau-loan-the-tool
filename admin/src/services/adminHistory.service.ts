import http from '@/api/http'
import type {
  ActionFilter,
  ActionLog,
  ActionStats,
  BattleLog,
  ConfigExport,
  CurveRow,
  DropBand,
  DropStats,
  HistoryLabels,
  HistorySources,
  ItemLog,
  JournalLog,
  LoginFilter,
  LoginLog,
  MobDropsMap,
  Page,
  QualityBand,
  SharedDevices,
  SharedIps,
} from '@/types'
import type { LuyenNgucRules } from '@/types/rules'
import type { PlayerEarnings } from '@/types/stats'

/** Bỏ giá trị rỗng để không gửi `?kind=` lên server (server coi rỗng là không lọc, nhưng URL gọn hơn). */
function clean<T extends object>(f: T): Partial<T> {
  return Object.fromEntries(Object.entries(f).filter(([, v]) => v !== undefined && v !== null && v !== '')) as Partial<T>
}

export interface ItemLogFilter {
  source?: string
  item?: number
}

export const AdminHistoryService = {
  async battles(id: number, page: number, limit = 20): Promise<Page<BattleLog>> {
    const { data } = await http.get<Page<BattleLog>>(`/players/${id}/battles`, {
      params: { limit, offset: (page - 1) * limit },
    })
    return data
  },
  async items(id: number, page: number, f: ItemLogFilter, limit = 20): Promise<Page<ItemLog>> {
    const { data } = await http.get<Page<ItemLog>>(`/players/${id}/items`, {
      params: { limit, offset: (page - 1) * limit, source: f.source || undefined, item: f.item ?? undefined },
    })
    return data
  },
  /** Thu nhập theo thời gian: tiền, đồ được mất và trận trong `[from, to)` (ms), không gửi thì hôm nay. */
  async earnings(id: number, from?: number, to?: number): Promise<PlayerEarnings> {
    const { data } = await http.get<PlayerEarnings>(`/players/${id}/earnings`, { params: { from, to } })
    return data
  },
  /** Lịch sử đập, mở của một người chơi (`kind`, `result`, `from`, `to`). */
  async playerActions(id: number, page: number, f: ActionFilter, limit = 20): Promise<Page<ActionLog>> {
    const { data } = await http.get<Page<ActionLog>>(`/players/${id}/actions`, {
      params: { limit, offset: (page - 1) * limit, ...clean(f) },
    })
    return data
  },
  /** Lịch sử đập, mở cả server. */
  async actions(f: ActionFilter, limit: number, offset: number): Promise<Page<ActionLog>> {
    const { data } = await http.get<Page<ActionLog>>('/actions', { params: { limit, offset, ...clean(f) } })
    return data
  },
  async actionStats(days: number): Promise<ActionStats> {
    const { data } = await http.get<ActionStats>('/stats/actions', { params: { days } })
    return data
  },
  async logins(f: LoginFilter, limit: number, offset: number): Promise<Page<LoginLog>> {
    const { data } = await http.get<Page<LoginLog>>('/logins', { params: { limit, offset, ...clean(f) } })
    return data
  },
  async playerLogins(id: number, page: number, f: LoginFilter, limit = 20): Promise<Page<LoginLog>> {
    const { data } = await http.get<Page<LoginLog>>(`/players/${id}/logins`, {
      params: { limit, offset: (page - 1) * limit, ...clean(f) },
    })
    return data
  },
  /** Cùng IP: các IP của tài khoản và tài khoản khác dùng chung. */
  async loginIps(username: string, days: number): Promise<SharedIps> {
    const { data } = await http.get<SharedIps>('/logins/ips', { params: { username, days } })
    return data
  },
  /** Cùng máy: các máy (mã máy đã băm) tài khoản đã vào game và tài khoản khác dùng chung. */
  async loginDevices(username: string, days: number): Promise<SharedDevices> {
    const { data } = await http.get<SharedDevices>('/logins/devices', { params: { username, days } })
    return data
  },
  async journal(id: number, page: number, f: { kind?: string; from?: number; to?: number }, limit = 20): Promise<Page<JournalLog>> {
    const { data } = await http.get<Page<JournalLog>>(`/players/${id}/journal`, {
      params: { limit, offset: (page - 1) * limit, ...clean(f) },
    })
    return data
  },
  async labels(): Promise<HistoryLabels> {
    const { data } = await http.get<HistoryLabels>('/history/labels')
    return data
  },
  async sources(): Promise<HistorySources> {
    const { data } = await http.get<HistorySources>('/history/sources')
    return data
  },
  async dropStats(days: number, mobs?: number[]): Promise<DropStats> {
    const { data } = await http.get<DropStats>('/stats/drops', {
      params: { days, mobs: mobs?.length ? mobs.join(',') : undefined },
    })
    return data
  },
  async curve(draft?: { drop_bands?: DropBand[]; mob_drops?: MobDropsMap; drop_quality?: QualityBand[]; luyen_nguc?: LuyenNgucRules }): Promise<CurveRow[]> {
    const { data } = await http.post<CurveRow[]>('/config/drops/curve', { draft })
    return data
  },
  async exportToml(): Promise<ConfigExport> {
    const { data } = await http.get<ConfigExport>('/config/export')
    return data
  },
}

/** Tên tiếng Việt của nguồn lịch sử đồ (game_server::history::SOURCES). */
export const SOURCE_LABELS: Record<string, string> = {
  battle: 'Trận đánh',
  pickup: 'Nhặt đồ',
  shop: 'Mua cửa hàng',
  sell: 'Bán cho NPC',
  smith: 'Pháp sư',
  exchange: 'Đổi Kim',
  craft: 'Chế tạo',
  open: 'Mở vật phẩm',
  lucky: 'Lật hình may mắn',
  use: 'Dùng vật phẩm',
  repair: 'Sửa đồ',
  discard: 'Vứt đồ',
  mail: 'Nhận thư',
  mail_send: 'Gửi thư',
  market: 'Chợ trời',
  stash: 'Kho đồ',
  snow: 'Sự kiện Noel',
  quest: 'Nhiệm vụ',
  daily: 'Hằng ngày',
  welfare: 'Phúc lợi',
  giftcode: 'Mã quà tặng',
  gold_bar: 'Thanh vàng',
  activity: 'Điểm năng động',
  donate: 'Nạp Kim',
  spend: 'Mốc tiêu',
  topup: 'Mốc nạp',
  referral: 'Mã giới thiệu',
  duel: 'Phần thưởng khiêu chiến',
  clan: 'Sứ quân',
  clan_war: 'Tranh Bá Sứ Quân',
  profile: 'Đổi tên, ngoại hình',
  trials: 'Vượt Tháp',
  skill: 'Kỹ năng',
  equip: 'Mặc, tháo',
  zone: 'Đổi khu',
  login: 'Vào game',
  admin: 'Quản trị viên',
  other: 'Khác',
}
