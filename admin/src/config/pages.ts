import type { ComponentType, CSSProperties } from 'react'
import {
  AlertOutlined,
  AppstoreOutlined,
  BarChartOutlined,
  BuildOutlined,
  CalendarOutlined,
  ControlOutlined,
  CrownOutlined,
  DollarOutlined,
  EnvironmentOutlined,
  ExperimentOutlined,
  EyeOutlined,
  FileSearchOutlined,
  FireOutlined,
  GiftOutlined,
  GlobalOutlined,
  GoldOutlined,
  HeartOutlined,
  HistoryOutlined,
  MailOutlined,
  NotificationOutlined,
  ProfileOutlined,
  RiseOutlined,
  SafetyOutlined,
  ScheduleOutlined,
  SendOutlined,
  SettingOutlined,
  ShopOutlined,
  ShoppingCartOutlined,
  SkinOutlined,
  TagsOutlined,
  TeamOutlined,
  ThunderboltOutlined,
  ToolOutlined,
  TrophyOutlined,
} from '@ant-design/icons'
import type { ConfigKey } from '@/types'
import { DashboardPage } from '@/pages/dashboard/DashboardPage'
import { PlayersPage } from '@/pages/players/PlayersPage'
import { AlertsPage } from '@/pages/alerts/AlertsPage'
import { AlertRulesPage } from '@/pages/alerts/AlertRulesPage'
import { RankingPage } from '@/pages/ranking/RankingPage'
import { MailPage } from '@/pages/mail/MailPage'
import { AnnouncePage } from '@/pages/announce/AnnouncePage'
import { ScheduledAnnouncementsPage } from '@/pages/announce/ScheduledAnnouncementsPage'
import { MarketPage } from '@/pages/market/MarketPage'
import { MarketRulesPage } from '@/pages/market-rules/MarketRulesPage'
import { MarketPricesPage } from '@/pages/stats/MarketPricesPage'
import { ConfigOverviewPage } from '@/pages/config/ConfigOverviewPage'
import { SimPage } from '@/pages/sim/SimPage'
import { MapsPage } from '@/pages/world/MapsPage'
import { MobsDropsPage } from '@/pages/mobs/MobsDropsPage'
import { QuestsPage } from '@/pages/world/QuestsPage'
import { StuckQuestsPage } from '@/pages/quests/StuckQuestsPage'
import { ShopsPage } from '@/pages/shops/ShopsPage'
import { SmithPage } from '@/pages/smith/SmithPage'
import { CraftsPage } from '@/pages/crafts/CraftsPage'
import { OpenPage } from '@/pages/open/OpenPage'
import { GearPage } from '@/pages/gear/GearPage'
import { WelfarePage } from '@/pages/welfare/WelfarePage'
import { DailyPage } from '@/pages/daily/DailyPage'
import { LuckyFlipPage } from '@/pages/lucky/LuckyFlipPage'
import { GiftCodesPage } from '@/pages/gift-codes/GiftCodesPage'
import { LevelExpPage } from '@/pages/level-exp/LevelExpPage'
import { LevelMailPage } from '@/pages/level-mail/LevelMailPage'
import { EventsPage } from '@/pages/events/EventsPage'
import { BossesPage } from '@/pages/bosses/BossesPage'
import { MapBossesPage } from '@/pages/bosses/MapBossesPage'
import { OpsMetricsPage } from '@/pages/stats/OpsMetricsPage'
import { DropStatsPage } from '@/pages/stats/DropStatsPage'
import { EconomyPage } from '@/pages/stats/EconomyPage'
import { ActionLogPage } from '@/pages/stats/ActionLogPage'
import { LoginLogPage } from '@/pages/stats/LoginLogPage'
import { AuditLogsPage } from '@/pages/audit-logs/AuditLogsPage'
import { AdminAccountsPage } from '@/pages/admin-accounts/AdminAccountsPage'

/**
 * Menu bên trái, route (routes/router.tsx), tiêu đề đầu trang và màn "Tổng quan cấu hình" (/config) cùng đọc từ đây
 * (admin/README.md, docs/rules/admin.md#cấu-hình): thêm một màn là thêm **một dòng** vào `MENU`.
 *
 * Menu chia nhóm gập được (chỉ mở sẵn nhóm của trang đang xem). Màn cùng chủ đề gộp thành một mục có **tab**, mỗi tab một
 * đường dẫn con (`/market`, `/market/rules`, `/market/prices`): link, tải lại, nút Lùi giữ đúng tab; đường dẫn cũ chuyển sang
 * tab tương ứng (`REDIRECTS`).
 *
 * Nhóm cấu hình theo phần của game: Thế giới (bản đồ, quái và đồ rơi, nhiệm vụ), Kinh tế (những gì người chơi tiêu tiền vào
 * hay làm ra đồ), Phần thưởng (những gì người chơi nhận), Sự kiện & Boss.
 */
export type MenuGroupId = 'watch' | 'commands' | 'config' | 'world' | 'economy' | 'rewards' | 'events' | 'logs' | 'system'

type Icon = ComponentType<{ style?: CSSProperties }>

export interface PageTab {
  /** Đường dẫn đầy đủ của tab; tab đầu trùng đường dẫn của mục. */
  path: string
  label: string
  /** Tiêu đề đầu trang khi ở tab này (mặc định tiêu đề của mục). */
  title?: string
  /** Thành phần của tab; mục `shared` thì bỏ trống (một thành phần cho mọi tab). */
  page?: ComponentType
  /** Khoá `game_core::tuning::KEYS` tab này sửa (Tổng quan cấu hình dẫn tới đúng tab). */
  keys?: ConfigKey[]
}

export interface MenuPage {
  /** Đường dẫn của mục (khoá của menu). */
  path: string
  /** Tên trong menu. */
  label: string
  /** Tiêu đề trên thanh đầu trang (mặc định = `label`). */
  title?: string
  icon: Icon
  /** Trang một màn. */
  page?: ComponentType
  /** Các tab (mỗi tab một route con, thanh tab ở trên). */
  tabs?: PageTab[]
  /**
   * Một thành phần cho mọi tab (`page`), tự vẽ thanh tab (`components/PageTabs.tsx`): giữ bản nháp của các tab khi chuyển
   * tab (Quái & đồ rơi).
   */
  shared?: boolean
  /** Khoá cấu hình của trang một màn. Mỗi khoá thuộc đúng một màn hay một tab. */
  keys?: ConfigKey[]
}

export interface MenuGroup {
  id: MenuGroupId
  label: string
  icon: Icon
  pages: MenuPage[]
}

export const MENU: MenuGroup[] = [
  {
    id: 'watch',
    label: 'Theo dõi',
    icon: EyeOutlined,
    pages: [
      { path: '/', label: 'Tổng quan', icon: AppstoreOutlined, page: DashboardPage },
      { path: '/players', label: 'Người chơi', icon: TeamOutlined, page: PlayersPage },
      {
        path: '/alerts',
        label: 'Cảnh báo',
        title: 'Cảnh báo bất thường',
        icon: AlertOutlined,
        tabs: [
          { path: '/alerts', label: 'Cảnh báo', page: AlertsPage },
          { path: '/alerts/rules', label: 'Ngưỡng cảnh báo', title: 'Ngưỡng cảnh báo bất thường', page: AlertRulesPage, keys: ['alerts'] },
        ],
      },
      { path: '/ranking', label: 'Bảng xếp hạng', icon: TrophyOutlined, page: RankingPage },
    ],
  },
  {
    id: 'commands',
    label: 'Lệnh',
    icon: SendOutlined,
    pages: [
      { path: '/mail', label: 'Gửi thư', icon: MailOutlined, page: MailPage },
      {
        path: '/announce',
        label: 'Thông báo',
        title: 'Thông báo cả server',
        icon: NotificationOutlined,
        tabs: [
          { path: '/announce', label: 'Gửi ngay', page: AnnouncePage },
          { path: '/announce/scheduled', label: 'Hẹn giờ', title: 'Thông báo hẹn giờ', page: ScheduledAnnouncementsPage },
        ],
      },
      {
        path: '/market',
        label: 'Chợ trời',
        icon: ShopOutlined,
        tabs: [
          { path: '/market', label: 'Rao bán', page: MarketPage },
          { path: '/market/rules', label: 'Luật', title: 'Chợ trời: phí, thời gian bán, khoảng giá', page: MarketRulesPage, keys: ['market'] },
          { path: '/market/prices', label: 'Giá', title: 'Giá Chợ trời', page: MarketPricesPage },
        ],
      },
    ],
  },
  {
    id: 'config',
    label: 'Cấu hình game',
    icon: ControlOutlined,
    pages: [
      { path: '/config', label: 'Tổng quan cấu hình', icon: ControlOutlined, page: ConfigOverviewPage },
      { path: '/sim', label: 'Mô phỏng trận', icon: ExperimentOutlined, page: SimPage },
    ],
  },
  {
    id: 'world',
    label: 'Thế giới',
    icon: GlobalOutlined,
    pages: [
      { path: '/maps', label: 'Bản đồ', title: 'Bản đồ, NPC, cổng và quái', icon: EnvironmentOutlined, page: MapsPage, keys: ['maps', 'npcs', 'portals', 'spawns'] },
      {
        path: '/mobs',
        label: 'Quái & đồ rơi',
        icon: ThunderboltOutlined,
        page: MobsDropsPage,
        shared: true,
        tabs: [
          { path: '/mobs', label: 'Chỉ số quái', keys: ['mobs'] },
          { path: '/mobs/drops', label: 'Đồ rơi riêng của quái', keys: ['mob_drops'] },
          { path: '/mobs/bands', label: 'Bảng rơi theo cấp', keys: ['drop_bands'] },
          { path: '/mobs/quality', label: 'Phẩm chất đồ rơi', keys: ['drop_quality'] },
        ],
      },
      {
        path: '/quests',
        label: 'Nhiệm vụ',
        icon: ProfileOutlined,
        tabs: [
          { path: '/quests', label: 'Nhiệm vụ', page: QuestsPage, keys: ['quests'] },
          { path: '/quests/stuck', label: 'Nhiệm vụ kẹt', title: 'Nhiệm vụ kẹt', page: StuckQuestsPage },
        ],
      },
    ],
  },
  {
    id: 'economy',
    label: 'Kinh tế',
    icon: DollarOutlined,
    pages: [
      { path: '/shops', label: 'Cửa hàng & Đổi Lượng', icon: ShoppingCartOutlined, page: ShopsPage, keys: ['shops', 'luong_exchange'] },
      { path: '/smith', label: 'Pháp sư', title: 'Pháp sư: nâng cấp, luyện đá, tách đá', icon: ToolOutlined, page: SmithPage, keys: ['smith'] },
      { path: '/crafts', label: 'Chế tạo', icon: BuildOutlined, page: CraftsPage, keys: ['crafts'] },
      { path: '/open', label: 'Mở hộp', title: 'Mở hộp: trứng, rương', icon: GoldOutlined, page: OpenPage, keys: ['open'] },
      { path: '/gear', label: 'Trang bị', title: 'Trang bị: chỉ số, cường hoá', icon: SkinOutlined, page: GearPage, keys: ['gear'] },
    ],
  },
  {
    id: 'rewards',
    label: 'Phần thưởng',
    icon: GiftOutlined,
    pages: [
      { path: '/welfare', label: 'Phúc lợi', icon: HeartOutlined, page: WelfarePage, keys: ['welfare'] },
      { path: '/daily', label: 'Nhiệm vụ hằng ngày', icon: ScheduleOutlined, page: DailyPage, keys: ['daily'] },
      { path: '/lucky-flip', label: 'Lật hình may mắn', icon: CrownOutlined, page: LuckyFlipPage, keys: ['lucky_flip'] },
      { path: '/gift-codes', label: 'Mã quà tặng', icon: TagsOutlined, page: GiftCodesPage, keys: ['gift_codes'] },
      {
        path: '/level',
        label: 'Lên cấp',
        title: 'Bảng EXP lên cấp, cấp tối đa',
        icon: RiseOutlined,
        tabs: [
          { path: '/level', label: 'Bảng EXP', page: LevelExpPage, keys: ['level_exp'] },
          { path: '/level/mail', label: 'Quà lên cấp', title: 'Quà lên cấp', page: LevelMailPage, keys: ['level_mail'] },
        ],
      },
    ],
  },
  {
    id: 'events',
    label: 'Sự kiện & Boss',
    icon: CalendarOutlined,
    pages: [
      { path: '/events', label: 'Sự kiện', title: 'Sự kiện: Xu khóa, EXP, tỉ lệ rơi', icon: CalendarOutlined, page: EventsPage },
      {
        path: '/bosses',
        label: 'Boss',
        title: 'Boss thế giới',
        icon: FireOutlined,
        tabs: [
          { path: '/bosses', label: 'Boss thế giới', page: BossesPage, keys: ['world_bosses'] },
          { path: '/bosses/map', label: 'Boss bản đồ', title: 'Boss bản đồ', page: MapBossesPage, keys: ['map_bosses'] },
        ],
      },
    ],
  },
  {
    id: 'logs',
    label: 'Nhật ký',
    icon: FileSearchOutlined,
    pages: [
      {
        path: '/stats',
        label: 'Thống kê',
        title: 'Số liệu vận hành',
        icon: BarChartOutlined,
        tabs: [
          { path: '/stats', label: 'Vận hành', page: OpsMetricsPage },
          { path: '/stats/drops', label: 'Rơi đồ', title: 'Thống kê rơi', page: DropStatsPage },
          { path: '/stats/economy', label: 'Dòng tiền', title: 'Dòng tiền server', page: EconomyPage },
        ],
      },
      {
        path: '/history',
        label: 'Lịch sử',
        title: 'Lịch sử đập, mở',
        icon: HistoryOutlined,
        tabs: [
          { path: '/history', label: 'Đập, mở', page: ActionLogPage },
          { path: '/history/logins', label: 'Đăng nhập', title: 'Lịch sử đăng nhập', page: LoginLogPage },
          { path: '/history/admin', label: 'Thao tác quản trị', title: 'Lịch sử thao tác', page: AuditLogsPage },
        ],
      },
    ],
  },
  {
    id: 'system',
    label: 'Hệ thống',
    icon: SettingOutlined,
    pages: [{ path: '/admin-accounts', label: 'Tài khoản quản trị', icon: SafetyOutlined, page: AdminAccountsPage }],
  },
]

/** Đường dẫn cũ (trước khi gộp tab) → tab mới; giữ `?…` khi chuyển. */
export const REDIRECTS: Record<string, string> = {
  '/market-rules': '/market/rules',
  '/stats/market': '/market/prices',
  '/alert-rules': '/alerts/rules',
  '/drops': '/mobs/drops',
  '/map-bosses': '/bosses/map',
  '/level-exp': '/level',
  '/level-mail': '/level/mail',
  '/stats/ops': '/stats',
  '/stats/actions': '/history',
  '/stats/logins': '/history/logins',
  '/audit-logs': '/history/admin',
}

export interface PageMatch {
  group: MenuGroup
  page: MenuPage
  tab?: PageTab
  /** Đường dẫn mở đúng chỗ (tab nếu có). */
  path: string
  /** Thứ tự như menu (nhóm, mục, tab). */
  order: number
}

const ALL: PageMatch[] = MENU.flatMap((group, g) =>
  group.pages.flatMap((page, p) =>
    page.tabs?.length
      ? page.tabs.map((tab, t) => ({ group, page, tab, path: tab.path, order: g * 1e4 + p * 100 + t }))
      : [{ group, page, path: page.path, order: g * 1e4 + p * 100 }],
  ),
)

/** Mọi mục menu (một dòng mỗi màn hay mỗi tab), theo thứ tự menu. */
export const MENU_ENTRIES = ALL

/** Mục (và tab) của một đường dẫn: khớp dài nhất, `/players/12` thuộc `/players`; `/` chỉ khớp đúng `/`. */
export function findPage(pathname: string): PageMatch | undefined {
  let best: PageMatch | undefined
  for (const m of ALL) {
    const hit = m.path === '/' ? pathname === '/' : pathname === m.path || pathname.startsWith(`${m.path}/`)
    if (hit && (!best || m.path.length > best.path.length)) best = m
  }
  return best
}

/** Màn (và tab) sửa khoá `key`; khoá server có mà chưa có màn thì `undefined`. */
export function pageOfKey(key: string): PageMatch | undefined {
  return ALL.find((m) => ((m.tab?.keys ?? m.page.keys ?? []) as string[]).includes(key))
}

/** Tiêu đề đầu trang của một mục khớp. */
export const titleOf = (m: PageMatch) => m.tab?.title ?? m.page.title ?? m.page.label
