import { lazy, type ComponentType, type CSSProperties } from 'react'
import {
  AimOutlined,
  AlertOutlined,
  AppstoreOutlined,
  BankOutlined,
  BarChartOutlined,
  LineChartOutlined,
  CalendarOutlined,
  ControlOutlined,
  CrownOutlined,
  DesktopOutlined,
  DollarOutlined,
  EnvironmentOutlined,
  ExperimentOutlined,
  EyeOutlined,
  FieldTimeOutlined,
  FileSearchOutlined,
  FireOutlined,
  FlagOutlined,
  GiftOutlined,
  GlobalOutlined,
  GoldOutlined,
  HeartOutlined,
  HistoryOutlined,
  MailOutlined,
  MoneyCollectOutlined,
  NotificationOutlined,
  ProfileOutlined,
  RiseOutlined,
  SafetyCertificateOutlined,
  SafetyOutlined,
  ScheduleOutlined,
  SendOutlined,
  SettingOutlined,
  ShopOutlined,
  ShoppingCartOutlined,
  SkinOutlined,
  StarOutlined,
  TagsOutlined,
  TeamOutlined,
  ThunderboltOutlined,
  ToolOutlined,
  TrophyOutlined,
  WalletOutlined,
  WarningOutlined,
} from '@ant-design/icons'
import type { ConfigKey } from '@/types'
import { hasAll, type Perm } from '@/lib/perms'

/**
 * Mỗi trang tải khi mở lần đầu (chunk riêng, `React.lazy`): bản build chính chỉ còn khung, menu và đăng nhập. Chờ tải thì
 * `components/PageFallback.tsx` (Suspense ở `AdminLayout`, `TabbedLayout`, trang đăng nhập).
 */
function lazyPage<K extends string>(load: () => Promise<Record<K, ComponentType>>, name: K): ComponentType {
  return lazy(() => load().then((m): { default: ComponentType } => ({ default: m[name] })))
}

const DashboardPage = lazyPage(() => import('@/pages/dashboard/DashboardPage'), 'DashboardPage')
const PlayersPage = lazyPage(() => import('@/pages/players/PlayersPage'), 'PlayersPage')
const AlertsPage = lazyPage(() => import('@/pages/alerts/AlertsPage'), 'AlertsPage')
const AlertRulesPage = lazyPage(() => import('@/pages/alerts/AlertRulesPage'), 'AlertRulesPage')
const PackageGuardDevicesPage = lazyPage(() => import('@/pages/package-guard/PackageGuardDevicesPage'), 'PackageGuardDevicesPage')
const PackageGuardRulesPage = lazyPage(() => import('@/pages/package-guard/PackageGuardRulesPage'), 'PackageGuardRulesPage')
const ReportsPage = lazyPage(() => import('@/pages/player-reports/ReportsPage'), 'ReportsPage')
const RankingPage = lazyPage(() => import('@/pages/ranking/RankingPage'), 'RankingPage')
const ClansPage = lazyPage(() => import('@/pages/clans/ClansPage'), 'ClansPage')
const MailPage = lazyPage(() => import('@/pages/mail/MailPage'), 'MailPage')
const AnnouncePage = lazyPage(() => import('@/pages/announce/AnnouncePage'), 'AnnouncePage')
const SitePage = lazyPage(() => import('@/pages/site/SitePage'), 'SitePage')
const ScheduledAnnouncementsPage = lazyPage(() => import('@/pages/announce/ScheduledAnnouncementsPage'), 'ScheduledAnnouncementsPage')
const LoginNoticePage = lazyPage(() => import('@/pages/announce/LoginNoticePage'), 'LoginNoticePage')
const MarketPage = lazyPage(() => import('@/pages/market/MarketPage'), 'MarketPage')
const MarketRulesPage = lazyPage(() => import('@/pages/market-rules/MarketRulesPage'), 'MarketRulesPage')
const MarketPricesPage = lazyPage(() => import('@/pages/stats/MarketPricesPage'), 'MarketPricesPage')
const ConfigOverviewPage = lazyPage(() => import('@/pages/config/ConfigOverviewPage'), 'ConfigOverviewPage')
const SimPage = lazyPage(() => import('@/pages/sim/SimPage'), 'SimPage')
const MapsPage = lazyPage(() => import('@/pages/world/MapsPage'), 'MapsPage')
const NpcMenuPage = lazyPage(() => import('@/pages/world/NpcMenuPage'), 'NpcMenuPage')
const MobsDropsPage = lazyPage(() => import('@/pages/mobs/MobsDropsPage'), 'MobsDropsPage')
const QuestsPage = lazyPage(() => import('@/pages/world/QuestsPage'), 'QuestsPage')
const StuckQuestsPage = lazyPage(() => import('@/pages/quests/StuckQuestsPage'), 'StuckQuestsPage')
const ShopsPage = lazyPage(() => import('@/pages/shops/ShopsPage'), 'ShopsPage')
const SmithPage = lazyPage(() => import('@/pages/smith/SmithPage'), 'SmithPage')
const OpenPage = lazyPage(() => import('@/pages/open/OpenPage'), 'OpenPage')
const GearPage = lazyPage(() => import('@/pages/gear/GearPage'), 'GearPage')
const WingsPage = lazyPage(() => import('@/pages/gear/WingsPage'), 'WingsPage')
const CostumesPage = lazyPage(() => import('@/pages/gear/WingsPage'), 'CostumesPage')
const PetsPage = lazyPage(() => import('@/pages/gear/PetsPage'), 'PetsPage')
const WelfarePage = lazyPage(() => import('@/pages/welfare/WelfarePage'), 'WelfarePage')
const DailyPage = lazyPage(() => import('@/pages/daily/DailyPage'), 'DailyPage')
const LuckyFlipPage = lazyPage(() => import('@/pages/lucky/LuckyFlipPage'), 'LuckyFlipPage')
const SpendEventPage = lazyPage(() => import('@/pages/spend/SpendEventPage'), 'SpendEventPage')
const TopupEventPage = lazyPage(() => import('@/pages/topup/TopupEventPage'), 'TopupEventPage')
const SnowEventPage = lazyPage(() => import('@/pages/snow/SnowEventPage'), 'SnowEventPage')
const GiftCodesPage = lazyPage(() => import('@/pages/gift-codes/GiftCodesPage'), 'GiftCodesPage')
const LevelExpPage = lazyPage(() => import('@/pages/level-exp/LevelExpPage'), 'LevelExpPage')
const ExpPotionsPage = lazyPage(() => import('@/pages/level-exp/ExpPotionsPage'), 'ExpPotionsPage')
const LevelMailPage = lazyPage(() => import('@/pages/level-mail/LevelMailPage'), 'LevelMailPage')
const EventsPage = lazyPage(() => import('@/pages/events/EventsPage'), 'EventsPage')
const BossesPage = lazyPage(() => import('@/pages/bosses/BossesPage'), 'BossesPage')
const WorldBossConfigPage = lazyPage(() => import('@/pages/bosses/BossesPage'), 'WorldBossConfigPage')
const MapBossesPage = lazyPage(() => import('@/pages/bosses/MapBossesPage'), 'MapBossesPage')
const RoamBossesPage = lazyPage(() => import('@/pages/bosses/RoamBossesPage'), 'RoamBossesPage')
const BossHistoryPage = lazyPage(() => import('@/pages/bosses/BossHistoryPage'), 'BossHistoryPage')
const OpsMetricsPage = lazyPage(() => import('@/pages/stats/OpsMetricsPage'), 'OpsMetricsPage')
const DropStatsPage = lazyPage(() => import('@/pages/stats/DropStatsPage'), 'DropStatsPage')
const EconomyPage = lazyPage(() => import('@/pages/stats/EconomyPage'), 'EconomyPage')
const ActionLogPage = lazyPage(() => import('@/pages/stats/ActionLogPage'), 'ActionLogPage')
const LoginLogPage = lazyPage(() => import('@/pages/stats/LoginLogPage'), 'LoginLogPage')
const AuditLogsPage = lazyPage(() => import('@/pages/audit-logs/AuditLogsPage'), 'AuditLogsPage')
const DonationsPage = lazyPage(() => import('@/pages/donate/DonationsPage'), 'DonationsPage')
const DonateStatsPage = lazyPage(() => import('@/pages/donate/DonateStatsPage'), 'DonateStatsPage')
const ReferralPage = lazyPage(() => import('@/pages/donate/ReferralPage'), 'ReferralPage')
const DonateSettingsPage = lazyPage(() => import('@/pages/donate/DonateSettingsPage'), 'DonateSettingsPage')
const PinLockRulesPage = lazyPage(() => import('@/pages/rules/PinLockRulesPage'), 'PinLockRulesPage')
const BattleRulesPage = lazyPage(() => import('@/pages/rules/BattleRulesPage'), 'BattleRulesPage')
const MobAiPage = lazyPage(() => import('@/pages/rules/MobAiPage'), 'MobAiPage')
const CharacterRulesPage = lazyPage(() => import('@/pages/rules/CharacterRulesPage'), 'CharacterRulesPage')
const ActivityRulesPage = lazyPage(() => import('@/pages/rules/ActivityRulesPage'), 'ActivityRulesPage')
const AutoRulesPage = lazyPage(() => import('@/pages/rules/AutoRulesPage'), 'AutoRulesPage')
const ArenaRulesPage = lazyPage(() => import('@/pages/rules/ArenaRulesPage'), 'ArenaRulesPage')
const GoldBarRulesPage = lazyPage(() => import('@/pages/gold-bar/GoldBarRulesPage'), 'GoldBarRulesPage')
const GoldBarHistoryPage = lazyPage(() => import('@/pages/gold-bar/GoldBarHistoryPage'), 'GoldBarHistoryPage')
const ClanCampPage = lazyPage(() => import('@/pages/rules/ClanCampPage'), 'ClanCampPage')
const ClanRaidPage = lazyPage(() => import('@/pages/rules/ClanRaidPage'), 'ClanRaidPage')
const ClanRulesPage = lazyPage(() => import('@/pages/rules/ClanRulesPage'), 'ClanRulesPage')
const ClanCorePage = lazyPage(() => import('@/pages/rules/ClanCorePage'), 'ClanCorePage')
const ClanSiegePage = lazyPage(() => import('@/pages/rules/ClanSiegePage'), 'ClanSiegePage')
const ClanWarPage = lazyPage(() => import('@/pages/rules/ClanWarPage'), 'ClanWarPage')
const TrialsPage = lazyPage(() => import('@/pages/trials/TrialsPage'), 'TrialsPage')
const ClanWarLivePage = lazyPage(() => import('@/pages/rules/ClanWarLivePage'), 'ClanWarLivePage')
const AdminAccountsPage = lazyPage(() => import('@/pages/admin-accounts/AdminAccountsPage'), 'AdminAccountsPage')
const EmailVerifyPage = lazyPage(() => import('@/pages/email/EmailVerifyPage'), 'EmailVerifyPage')
const RegisterGuardPage = lazyPage(() => import('@/pages/email/RegisterGuardPage'), 'RegisterGuardPage')
const LoginGuardPage = lazyPage(() => import('@/pages/email/LoginGuardPage'), 'LoginGuardPage')
const EmailSettingsPage = lazyPage(() => import('@/pages/email/EmailSettingsPage'), 'EmailSettingsPage')

/**
 * Menu bên trái, route (routes/router.tsx), tiêu đề đầu trang và màn "Tổng quan cấu hình" (/config) cùng đọc từ đây
 * (admin/README.md, docs/rules/admin.md#cấu-hình): thêm một màn là thêm **một dòng** vào `MENU`.
 *
 * Menu chia nhóm gập được (chỉ mở sẵn nhóm của trang đang xem). Màn cùng chủ đề gộp thành một mục có **tab**, mỗi tab một
 * đường dẫn con (`/market`, `/market/rules`, `/market/prices`): link, tải lại, nút Lùi giữ đúng tab; đường dẫn cũ chuyển sang
 * tab tương ứng (`REDIRECTS`).
 *
 * Nhóm cấu hình theo phần của game: Thế giới (bản đồ, quái và đồ rơi, nhiệm vụ), Kinh tế (những gì người chơi tiêu tiền vào
 * hay làm ra đồ), Phần thưởng (những gì người chơi nhận), Sự kiện mùa lễ (mỗi dịp lễ một màn:
 * công tắc, giờ, mọi số của dịp đó), Sự kiện & Boss.
 */
export type MenuGroupId = 'watch' | 'commands' | 'config' | 'world' | 'economy' | 'rewards' | 'seasons' | 'events' | 'logs' | 'system'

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
  /** Quyền để xem tab (mặc định quyền của mục). Nút sửa trong tab tự kiểm quyền Sửa (`useCan`, `ConfigBar`). */
  perm?: Perm
  /**
   * Tab lớn chứa tab này. Mục có tab mang `group` hiện hai tầng: hàng tab lớn (mỗi nhóm một tab, theo thứ tự xuất hiện),
   * dưới là tab nhỏ của nhóm đang mở (nhóm chỉ một tab thì không có hàng tab nhỏ).
   */
  group?: string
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
  /**
   * Quyền để xem mục (docs/rules/admin.md#vai-trò-và-quyền): thiếu thì menu ẩn mục, mở thẳng đường dẫn ra "Không có
   * quyền". Mục có tab: mục hiện khi còn ít nhất một tab xem được.
   */
  perm: Perm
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
      { path: '/', perm: 'watch.view', label: 'Tổng quan', icon: AppstoreOutlined, page: DashboardPage },
      { path: '/players', perm: 'watch.view', label: 'Người chơi', icon: TeamOutlined, page: PlayersPage },
      {
        path: '/alerts',
        perm: 'watch.view',
        label: 'Cảnh báo',
        title: 'Cảnh báo bất thường',
        icon: AlertOutlined,
        tabs: [
          { path: '/alerts', label: 'Cảnh báo', page: AlertsPage },
          { path: '/alerts/rules', label: 'Ngưỡng cảnh báo', title: 'Ngưỡng cảnh báo bất thường', page: AlertRulesPage, keys: ['alerts'] },
          // Game quét app trong máy ở màn Đăng nhập (khoá `package_guard`, docs/rules/package-guard.md).
          { path: '/alerts/apps', label: 'App nguy hiểm', title: 'App nguy hiểm: máy phát hiện', page: PackageGuardDevicesPage },
          { path: '/alerts/apps/groups', label: 'Nhóm app', title: 'App nguy hiểm: nhóm app của Android, iOS', page: PackageGuardRulesPage, keys: ['package_guard'] },
        ],
      },
      { path: '/reports', perm: 'watch.view', label: 'Báo cáo', title: 'Báo cáo người chơi', icon: WarningOutlined, page: ReportsPage },
      { path: '/ranking', perm: 'watch.view', label: 'Bảng xếp hạng', icon: TrophyOutlined, page: RankingPage },
      { path: '/clans', perm: 'watch.view', label: 'Sứ quân', title: 'Sứ quân: danh sách, thành viên, nhật ký', icon: FlagOutlined, page: ClansPage },
    ],
  },
  {
    id: 'commands',
    label: 'Lệnh',
    icon: SendOutlined,
    pages: [
      { path: '/mail', perm: 'commands.view', label: 'Gửi thư', icon: MailOutlined, page: MailPage },
      {
        path: '/announce',
        perm: 'commands.view',
        label: 'Thông báo',
        title: 'Thông báo cả server',
        icon: NotificationOutlined,
        tabs: [
          { path: '/announce', label: 'Gửi ngay', page: AnnouncePage },
          { path: '/announce/scheduled', label: 'Hẹn giờ', title: 'Thông báo hẹn giờ', page: ScheduledAnnouncementsPage },
          { path: '/announce/login', label: 'Lúc vào game', title: 'Thông báo ở màn Đăng nhập của game', page: LoginNoticePage, keys: ['login_notice'] },
        ],
      },
    ],
  },
  {
    id: 'config',
    label: 'Cấu hình game',
    icon: ControlOutlined,
    pages: [
      { path: '/config', perm: 'config.view', label: 'Tổng quan cấu hình', icon: ControlOutlined, page: ConfigOverviewPage },
      { path: '/sim', perm: 'config.view', label: 'Mô phỏng trận', icon: ExperimentOutlined, page: SimPage },
    ],
  },
  {
    id: 'world',
    label: 'Thế giới',
    icon: GlobalOutlined,
    pages: [
      { path: '/maps', perm: 'world.view', label: 'Bản đồ', title: 'Bản đồ, NPC, cổng và quái', icon: EnvironmentOutlined, page: MapsPage, keys: ['maps', 'npcs', 'portals', 'spawns'] },
      { path: '/npc-menu', perm: 'world.view', label: 'Menu NPC', title: 'Menu NPC: tắt, bật từng nút', icon: AppstoreOutlined, page: NpcMenuPage, keys: ['npc_menu'] },
      {
        path: '/mobs',
        perm: 'world.view',
        label: 'Quái & đồ rơi',
        icon: ThunderboltOutlined,
        page: MobsDropsPage,
        shared: true,
        tabs: [
          { path: '/mobs', label: 'Chỉ số quái', keys: ['mobs'], group: 'Quái' },
          { path: '/mobs/drops', label: 'Đồ rơi riêng của quái', keys: ['mob_drops'], group: 'Đồ rơi' },
          { path: '/mobs/bands', label: 'Bảng rơi theo cấp', keys: ['drop_bands'], group: 'Đồ rơi' },
          { path: '/mobs/groups', label: 'Nhóm vật phẩm', title: 'Nhóm vật phẩm của rương rơi', keys: ['item_groups'], group: 'Đồ rơi' },
          { path: '/mobs/luyen-nguc', label: 'Luyện Ngục', title: 'Luyện Ngục: EXP, Xu, đồ rơi riêng', keys: ['luyen_nguc'], group: 'Đồ rơi' },
          { path: '/mobs/quality', label: 'Phẩm chất đồ rơi', keys: ['drop_quality'], group: 'Đồ rơi' },
          { path: '/mobs/ground', label: 'Trên đất', title: 'Đồ rơi trên đất: giữ, hạn, số đống', keys: ['ground'], group: 'Đồ rơi' },
        ],
      },
      {
        path: '/quests',
        perm: 'world.view',
        label: 'Nhiệm vụ',
        icon: ProfileOutlined,
        tabs: [
          { path: '/quests', label: 'Nhiệm vụ', page: QuestsPage, keys: ['quests'] },
          { path: '/quests/stuck', label: 'Nhiệm vụ kẹt', title: 'Nhiệm vụ kẹt', page: StuckQuestsPage },
        ],
      },
      // Bảng EXP là tiến trình nhân vật nên ở Thế giới; quyền vẫn là Phần thưởng như khoá `level_exp`, `exp_potions` của server.
      {
        path: '/level',
        perm: 'rewards.view',
        label: 'Bảng EXP',
        title: 'Bảng EXP lên cấp, cấp tối đa',
        icon: LineChartOutlined,
        tabs: [
          { path: '/level', label: 'Bảng EXP', page: LevelExpPage, keys: ['level_exp'] },
          { path: '/level/potions', label: 'Bình kinh nghiệm', title: 'Bình kinh nghiệm: EXP nhận khi dùng', page: ExpPotionsPage, keys: ['exp_potions'] },
        ],
      },
      {
        path: '/battle',
        perm: 'world.view',
        label: 'Trận & nhân vật',
        title: 'Luật trận',
        icon: AimOutlined,
        tabs: [
          { path: '/battle', label: 'Luật trận', page: BattleRulesPage, keys: ['battle'] },
          { path: '/battle/mob-ai', label: 'Độ khôn quái', title: 'Độ khôn quái', page: MobAiPage, keys: ['mob_ai'] },
          { path: '/battle/character', label: 'Chỉ số nhân vật', title: 'Chỉ số nhân vật', page: CharacterRulesPage, keys: ['character', 'elements'] },
          { path: '/battle/pin-lock', label: 'Khoá đồ', title: 'Khoá đồ bằng mã 4 số', page: PinLockRulesPage, keys: ['pin_lock'] },
        ],
      },
    ],
  },
  {
    id: 'economy',
    label: 'Kinh tế',
    icon: DollarOutlined,
    pages: [
      { path: '/shops', perm: 'economy.view', label: 'Cửa hàng & Đổi Kim', icon: ShoppingCartOutlined, page: ShopsPage, keys: ['shops', 'kim_exchange', 'profile'] },
      {
        path: '/market',
        perm: 'commands.view',
        label: 'Chợ trời',
        icon: ShopOutlined,
        tabs: [
          { path: '/market', label: 'Rao bán', page: MarketPage },
          { path: '/market/rules', perm: 'economy.view', label: 'Luật', title: 'Chợ trời: phí, thời gian bán, khoảng giá', page: MarketRulesPage, keys: ['market'] },
          { path: '/market/prices', label: 'Giá', title: 'Giá Chợ trời', page: MarketPricesPage },
        ],
      },
      {
        path: '/smith',
        perm: 'economy.view',
        label: 'Pháp sư',
        icon: ToolOutlined,
        page: SmithPage,
        shared: true,
        tabs: [
          { path: '/smith', label: 'Nâng cấp', title: 'Pháp sư: nâng cấp', keys: ['smith'] },
          { path: '/smith/fuse', label: 'Luyện đá', title: 'Pháp sư: luyện đá' },
          { path: '/smith/split', label: 'Tách đá', title: 'Pháp sư: tách đá' },
          { path: '/smith/reelement', label: 'Đổi hệ', title: 'Pháp sư: đổi hệ trang bị' },
          { path: '/smith/ring', label: 'Ghép Nhẫn', title: 'Pháp sư: ghép Nhẫn Luyện Ngục' },
          { path: '/smith/charm', label: 'Ghép bùa', title: 'Pháp sư: ghép bùa' },
          { path: '/smith/spirit', label: 'Linh thú', title: 'Pháp sư: Linh thú' },
          { path: '/smith/wash', label: 'Tẩy chỉ số', title: 'Pháp sư: tẩy cánh, cải trang' },
          { path: '/smith/gem', label: 'Bảo thạch', title: 'Pháp sư: bảo thạch (đục lỗ, khảm, nâng sao)' },
          { path: '/smith/crafts', label: 'Chế tạo', title: 'Pháp sư: chế tạo', keys: ['crafts'] },
        ],
      },
      { path: '/open', perm: 'economy.view', label: 'Mở hộp', title: 'Mở hộp: trứng, rương', icon: GoldOutlined, page: OpenPage, keys: ['open'] },
      {
        path: '/gear',
        perm: 'economy.view',
        label: 'Trang bị',
        title: 'Trang bị: chỉ số, cường hoá',
        icon: SkinOutlined,
        tabs: [
          { path: '/gear', label: 'Chỉ số, cường hoá', page: GearPage, keys: ['gear'] },
          { path: '/gear/wings', label: 'Cánh', title: 'Trang bị: dòng chỉ số của cánh', page: WingsPage },
          { path: '/gear/costumes', label: 'Cải trang', title: 'Trang bị: dòng chỉ số, hạn dùng của cải trang', page: CostumesPage },
          { path: '/gear/pets', label: 'Thú cưng', title: 'Trang bị: dòng gốc của thú cưng', page: PetsPage, keys: ['pets'] },
        ],
      },
      {
        path: '/donate',
        perm: 'economy.view',
        label: 'Nạp Kim',
        title: 'Nạp Kim: giao dịch chuyển khoản',
        icon: BankOutlined,
        tabs: [
          { path: '/donate', label: 'Giao dịch', page: DonationsPage },
          { path: '/donate/stats', label: 'Thống kê', title: 'Nạp Kim: thống kê', page: DonateStatsPage },
          { path: '/donate/settings', label: 'Cài đặt', title: 'Nạp Kim: ngân hàng, nội dung, Kim, khuyến mại', page: DonateSettingsPage, keys: ['donate'] },
          { path: '/donate/referral', label: 'Mã giới thiệu', title: 'Nạp Kim: mã giới thiệu', page: ReferralPage, keys: ['referral'] },
        ],
      },
    ],
  },
  {
    id: 'rewards',
    label: 'Phần thưởng',
    icon: GiftOutlined,
    pages: [
      { path: '/welfare', perm: 'rewards.view', label: 'Phúc lợi', icon: HeartOutlined, page: WelfarePage, keys: ['welfare'] },
      { path: '/daily', perm: 'rewards.view', label: 'Nhiệm vụ hằng ngày', icon: ScheduleOutlined, page: DailyPage, keys: ['daily'] },
      { path: '/lucky-flip', perm: 'rewards.view', label: 'Lật hình may mắn', icon: CrownOutlined, page: LuckyFlipPage, keys: ['lucky_flip'] },
      { path: '/spend-event', perm: 'rewards.view', label: 'Mốc tiêu', title: 'Mốc tiêu: đợt, mốc tiêu Kim và quà', icon: DollarOutlined, page: SpendEventPage, keys: ['spend_event'] },
      { path: '/topup-event', perm: 'rewards.view', label: 'Mốc nạp', title: 'Mốc nạp: đợt, mốc tiền nạp và quà', icon: WalletOutlined, page: TopupEventPage, keys: ['topup_event'] },
      { path: '/gift-codes', perm: 'rewards.view', label: 'Mã quà tặng', icon: TagsOutlined, page: GiftCodesPage, keys: ['gift_codes'] },
      { path: '/level/mail', perm: 'rewards.view', label: 'Quà lên cấp', icon: RiseOutlined, page: LevelMailPage, keys: ['level_mail'] },
      {
        path: '/activity',
        perm: 'rewards.view',
        label: 'Năng động & tự động',
        title: 'Điểm năng động',
        icon: FieldTimeOutlined,
        tabs: [
          { path: '/activity', label: 'Điểm năng động', page: ActivityRulesPage, keys: ['activity'] },
          { path: '/activity/auto', label: 'Giờ tự động', title: 'Giờ tự động đánh quái', page: AutoRulesPage, keys: ['auto'] },
        ],
      },
      {
        path: '/gold-bar',
        perm: 'rewards.view',
        label: 'Thanh vàng',
        title: 'Thanh vàng: điểm, mức đầy, thưởng',
        icon: MoneyCollectOutlined,
        tabs: [
          { path: '/gold-bar', label: 'Cài đặt', page: GoldBarRulesPage, keys: ['gold_bar'] },
          { path: '/gold-bar/history', label: 'Lịch sử đổi', title: 'Thanh vàng: lịch sử đổi thưởng', page: GoldBarHistoryPage },
        ],
      },
    ],
  },
  {
    id: 'seasons',
    label: 'Sự kiện mùa lễ',
    icon: GiftOutlined,
    pages: [
      { path: '/snow-event', perm: 'rewards.view', label: 'Noel', title: 'Sự kiện Noel', icon: StarOutlined, page: SnowEventPage, keys: ['snow_event'] },
    ],
  },
  {
    id: 'events',
    label: 'Sự kiện & Boss',
    icon: CalendarOutlined,
    pages: [
      { path: '/events', perm: 'events.view', label: 'Sự kiện', title: 'Sự kiện: Xu, EXP, tỉ lệ rơi', icon: CalendarOutlined, page: EventsPage },
      {
        path: '/bosses',
        perm: 'events.view',
        label: 'Boss',
        title: 'Boss thế giới',
        icon: FireOutlined,
        tabs: [
          { path: '/bosses', label: 'Boss thế giới', page: BossesPage },
          { path: '/bosses/world', label: 'Cấu hình boss thế giới', title: 'Boss thế giới: lịch, máu, thưởng', page: WorldBossConfigPage, keys: ['world_bosses'] },
          { path: '/bosses/map', label: 'Boss bản đồ', title: 'Boss bản đồ', page: MapBossesPage, keys: ['map_bosses'] },
          // Cùng khoá `map_bosses` với Boss bản đồ (như Cánh với `gear`): Tổng quan cấu hình dẫn tới tab trên.
          { path: '/bosses/roam', label: 'Yêu Ma Loạn Thế', title: 'Yêu Ma Loạn Thế: xuất hiện, cách đánh, phần thưởng', page: RoamBossesPage },
          { path: '/bosses/history', label: 'Lịch sử', title: 'Lịch sử boss thế giới', page: BossHistoryPage },
        ],
      },
      { path: '/arena', perm: 'events.view', label: 'Đấu Trường', title: 'Đấu Trường: lịch, điểm, thưởng', icon: TrophyOutlined, page: ArenaRulesPage, keys: ['arena'] },
      { path: '/trials', perm: 'events.view', label: 'Vượt Tháp', title: 'Vượt Tháp: các tầng, thẻ, quà, thống kê', icon: ThunderboltOutlined, page: TrialsPage, keys: ['trials'] },
      {
        path: '/clan-rules',
        perm: 'events.view',
        // Khác mục "Sứ quân" ở Theo dõi (`/clans`: danh sách, thành viên): đây là luật Doanh Trại, Tiễu phỉ, 12 châu, Tranh Bá, luật chung.
        label: 'Luật Sứ quân',
        title: 'Sứ quân: Doanh Trại',
        icon: FlagOutlined,
        tabs: [
          { path: '/clan-rules', label: 'Doanh Trại', page: ClanCampPage, keys: ['clan_camp'] },
          { path: '/clan-rules/raid', label: 'Tiễu phỉ', title: 'Sứ quân: Tiễu phỉ', page: ClanRaidPage, keys: ['clan_raid'] },
          { path: '/clan-rules/words-boss', label: 'Từ cấm, Bạch Hổ', title: 'Sứ quân: từ cấm, thưởng Bạch Hổ', page: ClanRulesPage, keys: ['clan_rules'] },
          { path: '/clan-rules/siege', label: '12 châu', title: 'Sứ quân: 12 châu', page: ClanSiegePage, keys: ['clan_siege'] },
          { path: '/clan-rules/war', label: 'Tranh Bá', title: 'Sứ quân: Tranh Bá Sứ Quân', page: ClanWarPage, keys: ['clan_war'] },
          { path: '/clan-rules/war-live', label: 'Tranh Bá: trực tiếp', title: 'Tranh Bá Sứ Quân: đang chạy, kết quả', page: ClanWarLivePage },
          { path: '/clan-rules/core', label: 'Luật chung', title: 'Sứ quân: luật chung', page: ClanCorePage, keys: ['clan_core'] },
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
        perm: 'logs.view',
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
        perm: 'logs.view',
        label: 'Lịch sử',
        title: 'Lịch sử Pháp sư, mở hộp, lật hình',
        icon: HistoryOutlined,
        tabs: [
          { path: '/history', label: 'Pháp sư, mở hộp', page: ActionLogPage },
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
    pages: [
      { path: '/admin-accounts', perm: 'accounts', label: 'Tài khoản quản trị', icon: SafetyOutlined, page: AdminAccountsPage },
      {
        // Mọi thứ người chơi gặp lúc lập nick và lúc đăng nhập, xếp theo bước; Gửi email đứng cuối vì là hạ tầng của hai tab trước.
        path: '/account-guard',
        perm: 'accounts',
        label: 'Bảo vệ tài khoản',
        title: 'Bảo vệ tài khoản người chơi',
        icon: SafetyCertificateOutlined,
        tabs: [
          { path: '/account-guard', label: 'Đăng ký', title: 'Đăng ký: captcha và giới hạn nick mới', page: RegisterGuardPage },
          { path: '/account-guard/login', label: 'Đăng nhập', title: 'Đăng nhập: xác minh Gmail, captcha, chặn dò mật khẩu', page: LoginGuardPage },
          { path: '/account-guard/gmail', label: 'Xác minh Gmail', title: 'Xác minh Gmail: giới hạn mã, tra tài khoản', page: EmailVerifyPage },
          { path: '/account-guard/email', label: 'Gửi email', title: 'Gửi email: quên mật khẩu, mã Gmail (Resend, Brevo, Mailtrap)', page: EmailSettingsPage },
        ],
      },
      {
        // Cài đặt trang web của game (khoá `site`). Quyền theo nhóm Lệnh như mọi khoá cấu hình (`CONFIG_KEY_GROUP`), không phải
        // quyền Tài khoản quản trị của hai mục trên: người vận hành có quyền Lệnh vẫn đổi được thông báo, link.
        path: '/site',
        perm: 'commands.view',
        label: 'Trang web',
        title: 'Trang web: đăng nhập, đăng ký, tải game, link, hộp thông báo',
        icon: DesktopOutlined,
        page: SitePage,
        keys: ['site'],
      },
    ],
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
  '/crafts': '/smith/crafts',
  '/level-mail': '/level/mail',
  '/stats/ops': '/stats',
  '/stats/actions': '/history',
  '/stats/logins': '/history/logins',
  '/audit-logs': '/history/admin',
  '/register-guard': '/account-guard',
  '/email-verify': '/account-guard/gmail',
  '/email': '/account-guard/email',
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

/** Quyền để xem một mục khớp: quyền của tab, không có thì của mục. */
export const needOf = (m: Pick<PageMatch, 'page' | 'tab'>): Perm => m.tab?.perm ?? m.page.perm

/** Tab xem được của một mục (mục không tab thì rỗng). */
export function visibleTabs(page: MenuPage, perms: ReadonlySet<string> | undefined): PageTab[] {
  return (page.tabs ?? []).filter((t) => hasAll(perms, t.perm ?? page.perm))
}

/** Mục xem được: không tab thì theo quyền của mục, có tab thì còn ít nhất một tab. */
export function pageVisible(page: MenuPage, perms: ReadonlySet<string> | undefined): boolean {
  return page.tabs?.length ? visibleTabs(page, perms).length > 0 : hasAll(perms, page.perm)
}

/** Menu chỉ còn nhóm, mục xem được (nhóm không còn mục nào thì ẩn). */
export function visibleMenu(perms: ReadonlySet<string> | undefined): MenuGroup[] {
  return MENU.map((g) => ({ ...g, pages: g.pages.filter((p) => pageVisible(p, perms)) })).filter((g) => g.pages.length > 0)
}

/** Đường dẫn đầu tiên xem được theo thứ tự menu (mục có tab: tab đầu xem được); không có thì `undefined`. */
export function firstAllowedPath(perms: ReadonlySet<string> | undefined): string | undefined {
  return ALL.find((m) => hasAll(perms, needOf(m)))?.path
}
